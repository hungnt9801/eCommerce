using System.Reflection;
using System.Text.Json;
using eCommerce.Address;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.SettingManagement;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `ADDR-003` lát **S6** — soát lại sau lô ánh xạ (§3.1 hàng 7), `ToThreeLevelAsync` (A3), job lô A4:
/// `TC-08` (vế A4), `TC-21`, `TC-36` (vế 2 cấp → 3 cấp), `TC-38`, `TC-41`, `TC-43` (vế job), `TC-44`…`TC-47`,
/// `TC-50`, `TC-51` và các ca của `D-452`, `D-453`, `D-476`…`D-478`.
/// <para>
/// Cờ soát lại **tắt** trong DB gốc ⇒ handler của Host không tự chạy. Ca cần job: chờ mọi sự kiện lô đã xử lý
/// xong, bật cờ, gọi job trong tiến trình test (DI của Host, cùng DB/Redis), rồi tắt lại.
/// </para>
/// </summary>
public partial class AddressNormalizationTests
{
    private const int MappingSuperseded = 5;

    private const string Loi0305 = "eCommerce:Address:0305";

    // ── Cờ, sự kiện, job ───────────────────────────────────────────────────────

    private async Task<T> TrongDiAsync<T>(Func<IServiceProvider, Task<T>> viec, Guid? tenant = null)
    {
        var di = await ha.DiAsync();
        using var pham = di.CreateScope();

        using (pham.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(tenant))
        {
            return await viec(pham.ServiceProvider);
        }
    }

    private Task<bool> DatCoAsync(string ten, bool bat)
        => TrongDiAsync(async sp =>
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
            await sp.GetRequiredService<ISettingManager>().SetGlobalAsync(ten, bat ? "true" : "false");
            await uow.CompleteAsync();

            return true;
        });

    /// <summary>
    /// Chờ Host xử lý xong mọi `AddressUnitMappingsImportedEto` (outbox rỗng, inbox đã xử lý). Không chờ thì
    /// handler của một lô cũ có thể đọc cờ **sau** khi ca bật nó và chạy song song với job của ca.
    /// </summary>
    private async Task ChoSuKienLoXongAsync()
    {
        const string mau = "%AddressUnitMappingsImportedEto";
        var han = DateTime.UtcNow.AddSeconds(90);

        while (await MotAsync<long>(
                   """
                   select (select count(*) from "AbpEventOutbox" where "EventName" like $1)
                        + (select count(*) from "AbpEventInbox" where "EventName" like $1 and "HandledTime" is null)
                   """,
                   mau) > 0)
        {
            Assert.True(DateTime.UtcNow < han, "Sự kiện lô ánh xạ chưa xử lý xong sau 90 giây:\n" + ha.Host.Duoi());
            await Task.Delay(200);
        }

        // Đối chứng: tên sự kiện đúng và đi qua inbox thật — nếu không phép chờ ở trên là rỗng.
        Assert.True(
            await MotAsync<long>("""select count(*) from "AbpEventInbox" where "EventName" like $1""", mau) > 0,
            "Không thấy sự kiện lô nào trong inbox.");
    }

    private async Task<T> VoiCoBatAsync<T>(string ten, Func<Task<T>> viec)
    {
        await ChoSuKienLoXongAsync();
        await DatCoAsync(ten, true);

        try
        {
            return await viec();
        }
        finally
        {
            await DatCoAsync(ten, false);
        }
    }

    private Task<int> SoatLaiAsync(Guid lo, ILogger<AddressRenormalizeJob>? log = null)
        => VoiCoBatAsync(
            AddressSettingNames.RenormalizeJobEnabled,
            () => TrongDiAsync(sp =>
            {
                var job = log is null
                    ? sp.GetRequiredService<AddressRenormalizeJob>()
                    : ActivatorUtilities.CreateInstance<AddressRenormalizeJob>(sp, log);

                return job.ChayChoLoAsync(lo);
            }));

    private Task<int> QuetAsync()
        => VoiCoBatAsync(
            AddressSettingNames.RenormalizeJobEnabled,
            () => TrongDiAsync(sp => sp.GetRequiredService<AddressRenormalizeJob>().QuetTatCaAsync()));

    private sealed class LogGhiLai<T> : ILogger<T>
    {
        public List<(LogLevel Muc, string Chu, Dictionary<string, object?> GiaTri)> Dong { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Dong.Add((
                logLevel,
                formatter(state, exception) + exception,
                (state as IReadOnlyList<KeyValuePair<string, object?>> ?? [])
                    .ToDictionary(x => x.Key, x => x.Value)));
    }

    // ── Dòng sổ ────────────────────────────────────────────────────────────────

    private sealed record DongSoat(
        Guid Id, Guid? TenantId, int Outcome, int? Reason, int? FromPb, string? FromTinh, string? FromXa, Guid? Lo,
        string? UngVien, string Key, Guid? SourceLedgerId, bool HasFreeText, string? InputHash, string Snapshot,
        Guid SourceEntityId);

    private async Task<List<DongSoat>> DocDongAsync(string dieuKien, params object[] thamSo)
    {
        await using var ketNoi = await ha.MoDbAsync();
        await using var lenh = new NpgsqlCommand(
            $"""
            select "Id", "TenantId", "Outcome"::int, "ReasonCode"::int, "FromSchemaVersion"::int, "FromProvinceCode"::text,
                   "FromWardCode"::text, "MappingImportId", "Candidates"::text, "IdempotencyKey", "SourceLedgerId",
                   "HasFreeText", "InputHash"::text, "InputSnapshot"::text, "SourceEntityId"
            from "AddrNormalizationLedger" where {dieuKien} order by "OccurredAtUtc", "Id"
            """,
            ketNoi);

        foreach (var x in thamSo)
        {
            lenh.Parameters.AddWithValue(x);
        }

        await using var doc = await lenh.ExecuteReaderAsync();
        var ra = new List<DongSoat>();

        while (await doc.ReadAsync())
        {
            ra.Add(new DongSoat(
                doc.GetGuid(0), doc.IsDBNull(1) ? null : doc.GetGuid(1), doc.GetInt32(2),
                doc.IsDBNull(3) ? null : doc.GetInt32(3), doc.IsDBNull(4) ? null : doc.GetInt32(4),
                doc.IsDBNull(5) ? null : doc.GetString(5), doc.IsDBNull(6) ? null : doc.GetString(6),
                doc.IsDBNull(7) ? null : doc.GetGuid(7), doc.IsDBNull(8) ? null : doc.GetString(8), doc.GetString(9),
                doc.IsDBNull(10) ? null : doc.GetGuid(10), doc.GetBoolean(11),
                doc.IsDBNull(12) ? null : doc.GetString(12), doc.GetString(13), doc.GetGuid(14)));
        }

        return ra;
    }

    /// <summary>Các dòng soát lại (`MappingSuperseded`) của một địa chỉ, cũ trước.</summary>
    private Task<List<DongSoat>> SoatAsync(Guid diaChi)
        => DocDongAsync($""" "SourceEntityId" = $1 and "ReasonCode" = {MappingSuperseded}""", diaChi);

    private async Task<DongSoat> DongAsync(Guid id) => Assert.Single(await DocDongAsync(""" "Id" = $1""", id));

    private async Task<Guid> DongRaDiaChiAsync(Guid diaChi, string xaCu)
        => Assert.Single(await DocDongAsync(""" "ResultAddressId" = $1 and "FromWardCode" = $2""", diaChi, xaCu)).Id;

    /// <summary>Đích của ứng viên: mã xã, hoặc mã tỉnh khi ứng viên chỉ cấp tỉnh.</summary>
    private static List<string> Dich(string? ungVien)
        => JsonDocument.Parse(ungVien!).RootElement.EnumerateArray()
            .Select(x => x.GetProperty("wardCode").GetString() ?? x.GetProperty("provinceCode").GetString()!)
            .ToList();

    private async Task<int> TrangThaiAsync(Guid id) => (await DiaChiAsync(id)).TrangThai;

    private Task<long> DemChuoiAsync(Guid ledgerId)
        => MotAsync<long>("""select count(*) from "AddrNormalizationInputTexts" where "LedgerId" = $1""", ledgerId);

    private async Task<int> TongChoXacNhanAsync()
        => Ok(await DocAsync(await ha.Admin.GetAsync(GocReview + "/review-queue?status=Pending&maxResultCount=1000")))
            .GetProperty("totalCount").GetInt32();

    // ── Dựng dữ liệu ───────────────────────────────────────────────────────────

    private static string DongV2(string tu, string den, int cap = 2, string coSo = "NQ-GIA-LAP")
        => $"2,2,{cap},{tu},{cap},{den},Exact,,{coSo}";

    private static string DongRut(int tuPhienBan, string tu) => $"{tuPhienBan},2,2,{tu},,,Withdrawn,,NQ-GIA-LAP";

    /// <summary>Dòng v1→v2 cùng đích nhưng khác căn cứ ⇒ nhóm bị **thay thế**.</summary>
    private static string DongCsvKhacCanCu(string tu, string den, string loai = "Exact")
        => $"1,2,2,{tu},2,{den},{loai},{(loai == "Partial" ? "mot phan" : "")},NQ-KHAC";

    private Task<long> ThemDonViAsync(int phienBan, int cap, string ma, string ten, string cha)
        => MotAsync<long>(
            """
            with x as (
                insert into "AddrAdministrativeUnits"
                    ("Id","TenantId","SchemaVersion","Level","Code","Name","ParentCode","IsActive","ExtraProperties",
                     "ConcurrencyStamp","CreationTime","IsDeleted")
                select gen_random_uuid(), null, $1, $2, $3, $4, nullif($5, ''), true, '{}', 's', now(), false
                where not exists (
                    select 1 from "AddrAdministrativeUnits" u
                    where u."SchemaVersion" = $1 and u."Level" = $2 and u."Code" = $3)
                returning 1)
            select count(*) from x
            """,
            phienBan, cap, ma, ten, cha);

    private async Task<Guid> ChuanTuDongAsync(
        string xa, string soNha, Guid? nguon = null, string? tinh = null, string? huyen = null)
    {
        var kq = await ChuanHoaOkAsync(Than(nguon ?? Guid.NewGuid(), xa, street: soNha, tinh: tinh, huyen: huyen));

        Assert.Equal("Normalized", kq.GetProperty("status").GetString());
        return kq.GetProperty("normalized").GetProperty("addressId").GetGuid();
    }

    /// <summary>Một địa chỉ đã chuẩn hoá `a → b` (địa chỉ 2 cấp mới tạo).</summary>
    private async Task<(Guid DiaChi, string A, string B, Guid Lo0, Guid DongGoc)> DaChuanHoaAsync()
    {
        var (a, b, lo0) = await AnhXaTuDongAsync();
        var diaChi = await ChuanTuDongAsync(a, "dc " + Dau());

        return (diaChi, a, b, lo0, await DongRaDiaChiAsync(diaChi, a));
    }

    private Task<DiaChiSnapshotDto> DocDiaChiDtoAsync(Guid id, Guid? tenant = null)
        => TrongDiAsync(async sp =>
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
            var d = await sp.GetRequiredService<IAddressDirectory>().TimTheoIdAsync(id);
            await uow.CompleteAsync();

            return d!;
        }, tenant);

    private Task<DiaChiSnapshotDto> VeBaCapAsync(DiaChiSnapshotDto diaChi, Guid? tenant = null)
        => TrongDiAsync(
            sp => sp.GetRequiredService<IAddressNormalizer>().ToThreeLevelAsync(diaChi), tenant);

    private async Task<DiaChiSnapshotDto> VeBaCapAsync(Guid id, Guid? tenant = null)
        => await VeBaCapAsync(await DocDiaChiDtoAsync(id, tenant), tenant);

    private static (int?, string?, string?, string?, string?, string?, string?) BoBaCap(DiaChiSnapshotDto d)
        => (d.SchemaVersion, d.TinhCode, d.TenTinh, d.HuyenCode, d.TenHuyen, d.XaCode, d.TenXa);

    private async Task<string> Loi0305Async(Guid diaChi)
        => (await Assert.ThrowsAsync<Volo.Abp.BusinessException>(() => VeBaCapAsync(diaChi))).Code!;

    // ══ D-457 — đường nhanh (handler), cờ tắt, lưới quét (`TC-50`) ═════════════

    [Fact]
    public async Task D457_BR007_handler_cua_Host_tu_soat_lai_ngay_sau_khi_nap_khi_co_bat()
    {
        var (diaChi, a, _, _, _) = await DaChuanHoaAsync();
        var moi = XaMoi();
        Guid lo = default;

        await VoiCoBatAsync(AddressSettingNames.RenormalizeJobEnabled, async () =>
        {
            lo = await NapAsync(DongCsv(a, moi));
            await ChoSuKienLoXongAsync();

            return true;
        });

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal((NeedsReview, (Guid?)lo), (dong.Outcome, dong.Lo));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));
    }

    [Fact]
    public async Task D457_co_tat_thi_khong_soat_lai_bat_lai_thi_bat_kip()
    {
        var (diaChi, a, _, _, _) = await DaChuanHoaAsync();
        var lo = await NapAsync(DongCsv(a, XaMoi()));
        await ChoSuKienLoXongAsync();

        var tat = await TrongDiAsync(sp => sp.GetRequiredService<AddressRenormalizeJob>().ChayChoLoAsync(lo));

        Assert.Equal(0, tat);
        Assert.Empty(await SoatAsync(diaChi));
        Assert.Equal(DaChuanHoa, await TrangThaiAsync(diaChi));

        Assert.Equal(1, await SoatLaiAsync(lo));
        Assert.Single(await SoatAsync(diaChi));
    }

    [Fact]
    public async Task TC50_BR007_BR010_luot_worker_bat_ca_lo_365_ngay_truoc_va_luot_hai_khong_them()
    {
        var (diaChi, a, _, _, _) = await DaChuanHoaAsync();
        var lo = await NapAsync(DongCsv(a, XaMoi()));
        await ChoSuKienLoXongAsync();   // handler đã chạy lúc cờ tắt ⇒ coi như sự kiện đã mất
        Assert.Equal(1L, await MotAsync<long>(
            """
            with x as (
                update "AddrUnitMappingImports" set "ImportedAtUtc" = now() - interval '365 days'
                where "Id" = $1 returning 1)
            select count(*) from x
            """,
            lo));
        Assert.Empty(await SoatAsync(diaChi));

        await MotLuotWorkerAsync();

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal((NeedsReview, $"Address:ReNormalize:{lo}:{diaChi}"), (dong.Outcome, dong.Key));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));

        await MotLuotWorkerAsync();

        Assert.Single(await SoatAsync(diaChi));
    }

    /// <summary>Đúng một lượt `DoWorkAsync` của worker thật (timer không khởi chạy trong DI của test).</summary>
    private Task<bool> MotLuotWorkerAsync()
        => VoiCoBatAsync(
            AddressSettingNames.RenormalizeJobEnabled,
            () => TrongDiAsync(async sp =>
            {
                var worker = sp.GetRequiredService<AddressNormalizationWorker>();
                var doWork = typeof(AddressNormalizationWorker).GetMethod(
                    "DoWorkAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

                await (Task)doWork.Invoke(worker, [new PeriodicBackgroundWorkerContext(sp)])!;

                return true;
            }));

    // ══ TC-38 — soát lại mở review `Pending`, nội dung chép từ dòng gốc ════════

    [Fact]
    public async Task TC38_BR007_ve1_dich_moi_duy_nhat_van_NeedsReview_hien_o_hang_doi_roi_xac_nhan_duoc()
    {
        var (a, b, _) = await AnhXaTuDongAsync();
        var nguon = await TaoDiaChiThoAsync();
        var street = "38 pho " + Dau();
        Assert.Equal(nguon, await ChuanTuDongAsync(a, street, nguon));
        var goc = await DongAsync(await DongRaDiaChiAsync(nguon, a));
        var c = XaMoi();
        var lo = await NapAsync(DongCsv(a, c));
        var truocSoat = await TongChoXacNhanAsync();

        Assert.Equal(1, await SoatLaiAsync(lo));

        Assert.NotEqual(b, c);
        var dong = Assert.Single(await SoatAsync(nguon));
        Assert.Equal(
            (NeedsReview, (int?)1, a, (Guid?)lo, (Guid?)goc.Id),
            (dong.Outcome, dong.FromPb, dong.FromXa, dong.Lo, dong.SourceLedgerId));
        Assert.Equal((goc.Snapshot, goc.InputHash, goc.HasFreeText), (dong.Snapshot, dong.InputHash, dong.HasFreeText));
        Assert.Equal([c], Dich(dong.UngVien));
        Assert.Equal(0L, await DemChuoiAsync(dong.Id));
        Assert.Equal(NghiNgo, await TrangThaiAsync(nguon));
        Assert.Equal(truocSoat + 1, await TongChoXacNhanAsync());
        Assert.NotNull(await TrongHangDoiAsync(dong.Id));
        var diaLy = await CotDiaLyAsync(nguon);

        var xong = Ok(await XacNhanAsync(dong.Id, c));

        var ketQua = xong.GetProperty("resultAddressId").GetGuid();
        Assert.NotEqual(nguon, ketQua);
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo), await BaCotAsync(dong.Id));
        Assert.Equal(diaLy, await CotDiaLyAsync(nguon));
        Assert.Equal(NghiNgo, await TrangThaiAsync(nguon));
        Assert.Equal((DaChuanHoa, c), (await TrangThaiAsync(ketQua), (await DiaChiAsync(ketQua)).XaCode));
        Assert.Null(await TrongHangDoiAsync(dong.Id));
        Assert.Equal(truocSoat, await TongChoXacNhanAsync());
    }

    [Fact]
    public async Task TC38_BR012_ve2_nguon_3_cap_noi_dung_chep_tu_dong_goc_va_ba_cap_khong_doi_qua_soat_lai_va_xac_nhan()
    {
        string a = XaCu(), b = XaMoi(), c = XaMoi();
        await NapAsync(DongCsv(a, b));
        var x = (await TaoDiaChiAsync(
                new { schemaVersion = 1, tinhCode = "01", huyenCode = "001", xaCode = a, soNhaDuong = "x " + Dau() }))
            .GetProperty("addressId").GetGuid();
        var diaChiB = await ChuanTuDongAsync(a, "ve2 " + Dau(), x, "01", "001");
        var goc = await DongAsync(await DongRaDiaChiAsync(diaChiB, a));
        var truoc = BoBaCap(await VeBaCapAsync(diaChiB));
        Assert.Equal((1, "01", "Tinh Cu", "001", "Huyen Cu 1", a, "Xa Cu " + int.Parse(a)), truoc);
        var lo = await NapAsync(DongV2(b, c));

        Assert.Equal(1, await SoatLaiAsync(lo));

        var dong = Assert.Single(await SoatAsync(diaChiB));
        // Vế (2): `From*` là mã **kết quả** của dòng gốc; đầu vào cũ vẫn là của dòng gốc.
        Assert.Equal(((int?)2, "01", b), (dong.FromPb, dong.FromTinh, dong.FromXa));
        Assert.Equal(
            (goc.Snapshot, goc.InputHash, goc.HasFreeText, (Guid?)goc.Id),
            (dong.Snapshot, dong.InputHash, dong.HasFreeText, dong.SourceLedgerId));
        Assert.Equal([c], Dich(dong.UngVien));
        Assert.Equal(0L, await DemChuoiAsync(dong.Id));
        Assert.Equal(truoc, BoBaCap(await VeBaCapAsync(diaChiB)));

        var diaChiC = Ok(await XacNhanAsync(dong.Id, c)).GetProperty("resultAddressId").GetGuid();

        Assert.NotEqual(diaChiB, diaChiC);
        var quyetDinh = Assert.Single(await DocDongAsync(""" "ReviewLedgerId" = $1""", dong.Id));
        Assert.Equal(
            (dong.Snapshot, dong.FromXa, dong.SourceLedgerId, dong.HasFreeText, (string?)null),
            (quyetDinh.Snapshot, quyetDinh.FromXa, quyetDinh.SourceLedgerId, quyetDinh.HasFreeText,
                quyetDinh.InputHash));
        Assert.Equal(truoc, BoBaCap(await VeBaCapAsync(diaChiC)));
    }

    [Fact]
    public async Task TC38_D453_hai_buoc_soat_lai_va_quyet_dinh_deu_tro_dong_dau_va_CHECK_chan_dong_hong()
    {
        var (diaChi, a, _, _, goc) = await DaChuanHoaAsync();
        var c = XaMoi();
        var d = XaMoi();
        var l1 = await NapAsync(DongCsv(a, c));
        Assert.Equal(1, await SoatLaiAsync(l1));
        var r1 = Assert.Single(await SoatAsync(diaChi));
        var l2 = await NapAsync(DongCsv(a, d));

        Assert.Equal(1, await SoatLaiAsync(l2));   // vế (3): review `Pending` r1

        var hai = await SoatAsync(diaChi);
        Assert.Equal(2, hai.Count);
        var r2 = hai[^1];
        var gocDong = await DongAsync(goc);
        Assert.True(gocDong.HasFreeText);
        Assert.Equal(((Guid?)goc, (Guid?)goc), (r1.SourceLedgerId, r2.SourceLedgerId));
        Assert.Equal(
            (gocDong.Snapshot, gocDong.InputHash, true, a, (Guid?)l2),
            (r2.Snapshot, r2.InputHash, r2.HasFreeText, r2.FromXa, r2.Lo));
        Assert.Equal([d], Dich(r2.UngVien));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));
        Assert.Equal(Loi0103, MaLoi(await XacNhanAsync(r1.Id, c)));

        Ok(await XacNhanAsync(r2.Id, d));

        var quyetDinh = Assert.Single(await DocDongAsync(""" "ReviewLedgerId" = $1""", r2.Id));
        Assert.Equal(((Guid?)goc, true), (quyetDinh.SourceLedgerId, quyetDinh.HasFreeText));

        // `Outcome = 4` đã bỏ (`D-103`); dòng soát lại mà không trỏ dòng đầu bị DB chặn (`D-453`).
        Assert.Equal(1, await ChenBanSaoRoiHuyAsync(goc, "'{}'::jsonb"));
        Assert.Equal(
            "CK_AddrNormalizationLedger_Outcome",
            await TenCheckAsync(goc, """jsonb_build_object('Outcome', 4)"""));
        Assert.Equal(1, await ChenBanSaoRoiHuyAsync(r2.Id, "'{}'::jsonb"));
        Assert.Equal(
            "CK_AddrNormalizationLedger_SourceLedgerId",
            await TenCheckAsync(r2.Id, """jsonb_build_object('SourceLedgerId', null)"""));
    }

    private async Task<int> ChenBanSaoRoiHuyAsync(Guid dong, string ghiDe)
    {
        await using var ketNoi = await ha.MoDbAsync();
        await using var giaoDich = await ketNoi.BeginTransactionAsync();
        await using var lenh = new NpgsqlCommand(
            $$"""
            insert into "AddrNormalizationLedger"
            select (jsonb_populate_record(null::"AddrNormalizationLedger", to_jsonb(l)
                        || jsonb_build_object('Id', gen_random_uuid(), 'IdempotencyKey', 'qa-ck-' || gen_random_uuid(),
                                              'ReviewLedgerId', null)
                        || {{ghiDe}})).*
            from "AddrNormalizationLedger" l where l."Id" = $1
            """,
            ketNoi, giaoDich);
        lenh.Parameters.AddWithValue(dong);

        var soDong = await lenh.ExecuteNonQueryAsync();
        await giaoDich.RollbackAsync();

        return soDong;
    }

    private async Task<string?> TenCheckAsync(Guid dong, string ghiDe)
    {
        var loi = await Assert.ThrowsAsync<PostgresException>(() => ChenBanSaoRoiHuyAsync(dong, ghiDe));

        Assert.Equal(PostgresErrorCodes.CheckViolation, loi.SqlState);
        return loi.ConstraintName;
    }

    // ══ D-452 — nhiều dòng gốc: đúng một dòng, mới nhất trong tập khớp vế ══════

    /// <summary>Hai đầu vào (`a1`, `a2` → `b`, cùng số nhà) gộp một địa chỉ; R2 (`a2`) mới hơn R1.</summary>
    private async Task<(Guid DiaChi, string A1, string A2, string B, DongSoat R1, DongSoat R2)> GopHaiNguonAsync(
        bool chenNguoc = false)
    {
        string a1 = XaCu(), a2 = XaCu(), b = XaMoi();
        await NapAsync(DongCsv(a1, b), DongCsv(a2, b));
        var soNha = "gop " + Dau();
        var dau = await ChuanTuDongAsync(chenNguoc ? a2 : a1, soNha);
        var sau = await ChuanTuDongAsync(chenNguoc ? a1 : a2, soNha);
        Assert.Equal(dau, sau);
        var r1 = await DongRaDiaChiAsync(dau, a1);
        var r2 = await DongRaDiaChiAsync(dau, a2);

        // Thứ tự chèn không được quyết định thứ tự: đặt `OccurredAtUtc` của R1 sớm hơn R2.
        await MotAsync<long>(
            """
            with x as (
                update "AddrNormalizationLedger" set "OccurredAtUtc" =
                    (select "OccurredAtUtc" - interval '1 minute' from "AddrNormalizationLedger" where "Id" = $2)
                where "Id" = $1 returning 1)
            select count(*) from x
            """,
            r1, r2);

        return (dau, a1, a2, b, await DongAsync(r1), await DongAsync(r2));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]    // R2 được chèn TRƯỚC R1
    public async Task TC38_D452_thay_ca_hai_nhom_thi_mot_dong_chep_R2_va_log_khong_co_chuoi(bool chenNguoc)
    {
        var (diaChi, a1, a2, _, r1, r2) = await GopHaiNguonAsync(chenNguoc);
        Assert.NotEqual(r1.InputHash, r2.InputHash);
        string c = XaMoi(), d = XaMoi();
        var lo = await NapAsync(DongCsv(a1, c), DongCsv(a2, d));
        var log = new LogGhiLai<AddressRenormalizeJob>();

        Assert.Equal(1, await SoatLaiAsync(lo, log));
        Assert.Equal(0, await SoatLaiAsync(lo));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal(
            (a2, r2.Snapshot, r2.InputHash, (Guid?)r2.Id),
            (dong.FromXa, dong.Snapshot, dong.InputHash, dong.SourceLedgerId));
        Assert.Equal([d], Dich(dong.UngVien));

        var ghi = Assert.Single(log.Dong, x => x.GiaTri.ContainsKey("soDongGoc"));
        Assert.Equal(
            (2, 2, (object)lo, (object)diaChi, (object)r2.Id),
            ((int)ghi.GiaTri["soDongGoc"]!, (int)ghi.GiaTri["soInputHashKhacNhau"]!,
                ghi.GiaTri["mappingImportId"]!, ghi.GiaTri["addressId"]!, ghi.GiaTri["ledgerIdDaChon"]!));
        var soNha = await SoNhaAsync(diaChi);
        Assert.All(log.Dong, x =>
        {
            Assert.DoesNotContain(soNha, x.Chu);
            Assert.DoesNotContain("LegacyWardCode", x.Chu);
        });
    }

    [Fact]
    public async Task TC38_D452_chi_thay_nhom_a1_thi_chep_R1_du_R2_moi_hon()
    {
        var (diaChi, a1, _, _, r1, _) = await GopHaiNguonAsync();
        var c = XaMoi();
        var lo = await NapAsync(DongCsv(a1, c));

        Assert.Equal(1, await SoatLaiAsync(lo));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal((a1, r1.Snapshot, (Guid?)r1.Id), (dong.FromXa, dong.Snapshot, dong.SourceLedgerId));
        Assert.Equal([c], Dich(dong.UngVien));
    }

    [Fact]
    public async Task TC38_D452_hoa_OccurredAtUtc_thi_lay_Id_lon_nhat()
    {
        var (diaChi, a1, a2, _, r1, r2) = await GopHaiNguonAsync();
        await MotAsync<long>(
            """
            with x as (
                update "AddrNormalizationLedger" set "OccurredAtUtc" =
                    (select "OccurredAtUtc" from "AddrNormalizationLedger" where "Id" = $2)
                where "Id" = $1 returning 1)
            select count(*) from x
            """,
            r1.Id, r2.Id);
        var lonNhat = await MotAsync<Guid>(
            """select "Id" from "AddrNormalizationLedger" where "Id" in ($1, $2) order by "Id" desc limit 1""",
            r1.Id, r2.Id);
        var lo = await NapAsync(DongCsv(a1, XaMoi()), DongCsv(a2, XaMoi()));

        Assert.Equal(1, await SoatLaiAsync(lo));

        Assert.Equal((Guid?)lonNhat, Assert.Single(await SoatAsync(diaChi)).SourceLedgerId);
    }

    [Fact]
    public async Task TC38_D452_ve2_nhieu_dong_goc_thi_From_la_ma_ket_qua_va_dau_vao_cua_dong_moi_nhat()
    {
        var (diaChi, _, _, b, _, r2) = await GopHaiNguonAsync();
        var c = XaMoi();
        var lo = await NapAsync(DongV2(b, c));

        Assert.Equal(1, await SoatLaiAsync(lo));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal(
            ((int?)2, b, r2.Snapshot, (Guid?)r2.Id),
            (dong.FromPb, dong.FromXa, dong.Snapshot, dong.SourceLedgerId));
        Assert.Equal([c], Dich(dong.UngVien));
    }

    // ══ TC-41 — chuỗi A→B rồi B→C đi từng bước có người ════════════════════════

    [Fact]
    public async Task TC41_BR007_BR006_lo_B_C_mo_review_khong_tu_di_chuoi()
    {
        var (diaChi, a, b, _, _) = await DaChuanHoaAsync();
        var c = XaMoi();
        var lo2 = await NapAsync(DongV2(b, c));

        Assert.Equal(1, await SoatLaiAsync(lo2));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal((NeedsReview, (int?)2, b, (Guid?)lo2), (dong.Outcome, dong.FromPb, dong.FromXa, dong.Lo));
        Assert.Equal([c], Dich(dong.UngVien));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));
        Assert.Equal(b, (await DiaChiAsync(diaChi)).XaCode);

        // Đầu vào mã A mới vẫn chỉ đi một bước, ra B.
        var khac = await ChuanTuDongAsync(a, "moi " + Dau());
        Assert.Equal(b, (await DiaChiAsync(khac)).XaCode);
        Assert.Equal(0L, await MotAsync<long>(
            """select count(*) from "AddrNormalizationLedger" where "FromWardCode" = $1 and "ToWardCode" = $2""",
            a, c));
    }

    // ══ TC-43 — review đang chờ gặp lô thay nhóm, dòng quyết định giữ lô ═══════

    [Fact]
    public async Task TC43_BR011_job_tu_mo_review_moi_khi_lo_thay_nhom_cua_review_dang_cho()
    {
        var (nguon, cuReview, cu, _, chon) = await ReviewNguonThoAsync();
        var lo2 = await NapAsync(DongCsv(cu, chon, "Partial"), DongCsv(cu, XaMoi(), "Partial"));
        Assert.Equal(Loi0312, MaLoi(await XacNhanAsync(cuReview, chon)));

        Assert.Equal(1, await SoatLaiAsync(lo2));

        var dong = Assert.Single(await SoatAsync(nguon));
        Assert.Equal((NeedsReview, (Guid?)lo2, (Guid?)cuReview), (dong.Outcome, dong.Lo, dong.SourceLedgerId));
        Assert.Equal(ChuaChuanHoa, await TrangThaiAsync(nguon));
        Assert.Equal(Loi0103, MaLoi(await XacNhanAsync(cuReview, chon)));
        Assert.Equal(Loi0103, MaLoi(await TuChoiAsync(cuReview)));
        Assert.Null(await TrongHangDoiAsync(cuReview));
        Assert.NotNull(await TrongHangDoiAsync(dong.Id));

        Assert.Equal("Confirmed", Ok(await XacNhanAsync(dong.Id, chon)).GetProperty("status").GetString());
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo2), await BaCotAsync(dong.Id));
    }

    [Fact]
    public async Task TC43_BR011_xac_nhan_C_tu_B_C_lo_sau_thay_nhom_B_thi_job_mo_review_cho_C()
    {
        string b = XaCu(), c = XaMoi(), d = XaMoi();
        var lo1 = await NapAsync(DongCsv(b, c, "Partial"), DongCsv(b, XaMoi(), "Partial"));
        var nguon = await TaoDiaChiThoAsync();
        var (review, _) = await MoReviewAsync(Than(nguon, b, street: "43 pho " + Dau()), nguon);
        var diaChiC = Ok(await XacNhanAsync(review, c)).GetProperty("resultAddressId").GetGuid();
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo1), await BaCotAsync(review));
        Assert.Equal((DaChuanHoa, c), (await TrangThaiAsync(diaChiC), (await DiaChiAsync(diaChiC)).XaCode));
        var lo2 = await NapAsync(DongCsv(b, d));

        Assert.Equal(1, await SoatLaiAsync(lo2));

        var dong = Assert.Single(await SoatAsync(diaChiC));
        Assert.Equal((NeedsReview, (Guid?)lo2, b), (dong.Outcome, dong.Lo, dong.FromXa));
        Assert.Equal([d], Dich(dong.UngVien));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChiC));
    }

    // ══ TC-44 / D-477 — review đang chờ: chỉ ghi khi kết quả khác ══════════════

    [Theory]
    [InlineData(true, 0)]    // nguồn thô: giữ `ChuaChuanHoa`
    [InlineData(false, 3)]   // nguồn 3 cấp: giữ `NghiNgo`
    public async Task TC44_BR007_NoMapping_gap_nhom_moi_thi_mot_dong_moi_co_ung_vien_va_xac_nhan_duoc(
        bool nguonTho, int trangThai)
    {
        string x = XaCu(), y = XaMoi();
        var nguon = nguonTho ? await TaoDiaChiThoAsync() : await TaoDiaChiBaCapAsync();
        var (review, kq) = await MoReviewAsync(Than(nguon, x, street: "44 pho " + Dau()), nguon);
        Assert.Equal("NoMapping", kq.GetProperty("reasonCode").GetString());
        var lo = await NapAsync(DongCsv(x, y));

        Assert.Equal(1, await SoatLaiAsync(lo));
        Assert.Equal(0, await SoatLaiAsync(lo));

        var dong = Assert.Single(await SoatAsync(nguon));
        Assert.Equal((NeedsReview, (Guid?)lo, x), (dong.Outcome, dong.Lo, dong.FromXa));
        Assert.Equal([y], Dich(dong.UngVien));
        Assert.Equal(trangThai, await TrangThaiAsync(nguon));
        Assert.Null(await TrongHangDoiAsync(review));

        Assert.Equal("Confirmed", Ok(await XacNhanAsync(dong.Id, y)).GetProperty("status").GetString());
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo), await BaCotAsync(dong.Id));
    }

    [Fact]
    public async Task D477_review_mo_sau_lo_khong_bi_thay_khi_luoi_quet_chay_lai()
    {
        var (nguon, review, _, lo, chon) = await ReviewNguonThoAsync();

        await QuetAsync();
        Assert.Equal(0, await SoatLaiAsync(lo));

        Assert.Empty(await SoatAsync(nguon));
        Assert.NotNull(await TrongHangDoiAsync(review));
        Assert.Equal("Confirmed", Ok(await XacNhanAsync(review, chon)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task D477_lo_thay_nhom_cung_tap_ma_thi_van_mot_dong_moi_vi_khac_lo()
    {
        string a = XaCu(), c1 = XaMoi(), c2 = XaMoi();
        await NapAsync(DongCsv(a, c1, "Partial"), DongCsv(a, c2, "Partial"));
        var nguon = await TaoDiaChiThoAsync();
        var (review, _) = await MoReviewAsync(Than(nguon, a), nguon);
        var cu = await DongAsync(review);
        var lo2 = await NapAsync(DongCsvKhacCanCu(a, c1, "Partial"), DongCsvKhacCanCu(a, c2, "Partial"));

        Assert.Equal(1, await SoatLaiAsync(lo2));

        var dong = Assert.Single(await SoatAsync(nguon));
        Assert.Equal((Guid?)lo2, dong.Lo);
        Assert.Equal(Dich(cu.UngVien).Order(), Dich(dong.UngVien).Order());
    }

    [Fact]
    public async Task D477_lo_rut_nhom_thi_mot_dong_moi_khong_ung_vien()
    {
        var (nguon, review, cu, _, _) = await ReviewNguonThoAsync();
        var rut = await NapAsync(DongRut(1, cu));

        Assert.Equal(1, await SoatLaiAsync(rut));
        Assert.Equal(0, await SoatLaiAsync(rut));

        var dong = Assert.Single(await SoatAsync(nguon));
        Assert.Empty(Dich(dong.UngVien));
        Assert.Equal((Guid?)review, dong.SourceLedgerId);
        Assert.Equal(ChuaChuanHoa, await TrangThaiAsync(nguon));
        Assert.Equal("Rejected", Ok(await TuChoiAsync(dong.Id)).GetProperty("status").GetString());
    }

    // ══ TC-45 — đối chứng: không kéo thừa địa chỉ vào soát lại ═════════════════

    [Fact]
    public async Task TC45_BR006_nhom_giu_nguyen_nhom_rut_va_nhom_V1_V2_khong_keo_dia_chi()
    {
        string a = XaCu(), b = XaMoi(), c = XaMoi(), e = XaCu();
        await NapAsync(DongV2(b, c));
        await NapAsync(DongCsv(a, b));
        var diaChi = await ChuanTuDongAsync(a, "45 pho " + Dau());

        // (a) nạp lại nhóm B→C y hệt, kèm một nhóm khác để lô có thay đổi.
        var loGiu = await NapAsync(DongV2(b, c), DongCsv(e, XaMoi()));
        Assert.Equal(1, await MotAsync<int>(
            """select "SoNhomGiuNguyen" from "AddrUnitMappingImports" where "Id" = $1""", loGiu));
        Assert.Equal(0, await SoatLaiAsync(loGiu));

        // (c) nhóm mới V1→V2 có mã nguồn trùng số với mã kết quả B.
        Assert.Equal(0, await SoatLaiAsync(await NapAsync(DongCsv(b, XaMoi()))));

        // (b) rút nhóm B→C: địa chỉ mã B không còn bước tiếp.
        Assert.Equal(0, await SoatLaiAsync(await NapAsync(DongRut(2, b))));

        Assert.Empty(await SoatAsync(diaChi));
        Assert.Equal(DaChuanHoa, await TrangThaiAsync(diaChi));
    }

    // ══ TC-46 — một dòng mỗi (lô, địa chỉ), vế (1) thắng vế (2) ════════════════

    [Fact]
    public async Task TC46_BR010_dia_chi_khop_ca_hai_ve_thi_dung_mot_dong_theo_ve1_va_chay_lai_khong_loi()
    {
        var (diaChi, a, b, _, _) = await DaChuanHoaAsync();
        var b2 = XaMoi();
        var lo = await NapAsync(DongCsv(a, b2), DongV2(b, XaMoi()));
        var log = new LogGhiLai<AddressRenormalizeJob>();

        Assert.Equal(1, await SoatLaiAsync(lo, log));
        Assert.Equal(0, await SoatLaiAsync(lo, log));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal(((int?)1, a, $"Address:ReNormalize:{lo}:{diaChi}"), (dong.FromPb, dong.FromXa, dong.Key));
        Assert.Equal([b2], Dich(dong.UngVien));
        Assert.DoesNotContain(log.Dong, x => x.Muc >= LogLevel.Warning);
    }

    // ══ TC-47 — nhóm cấp tỉnh khớp theo `ToProvinceCode` ═══════════════════════

    [Fact]
    public async Task TC47_BR007_nhom_doi_cap_tinh_keo_dia_chi_co_ToProvinceCode_do()
    {
        await ThemDonViAsync(2, 1, "07", "Vung QA Bay", "");
        await ThemDonViAsync(2, 1, "08", "Vung QA Tam", "");
        await ThemDonViAsync(2, 2, "70001", "Cum QA Bay", "07");
        var a = XaCu();
        await NapAsync(DongCsv(a, "70001"));
        var diaChi = await ChuanTuDongAsync(a, "47 pho " + Dau());
        var lo = await NapAsync(DongV2("07", "08", cap: 1));

        Assert.Equal(1, await SoatLaiAsync(lo));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal((NeedsReview, (int?)2, "07", (Guid?)lo), (dong.Outcome, dong.FromPb, dong.FromTinh, dong.Lo));
        Assert.Equal(["08"], Dich(dong.UngVien));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));
    }

    // ══ D-476 — `MappingImportId` của dòng soát lại = lô sinh ứng viên ═════════

    [Fact]
    public async Task D476_quet_lai_lo_cu_sau_khi_lo_moi_doi_nhom_thi_ghi_lo_moi_va_xac_nhan_duoc()
    {
        var (diaChi, a, _, _, _) = await DaChuanHoaAsync();
        var d = XaMoi();
        var l = await NapAsync(DongCsv(a, XaMoi()));
        var m = await NapAsync(DongCsv(a, d));

        Assert.Equal(1, await SoatLaiAsync(l));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal($"Address:ReNormalize:{l}:{diaChi}", dong.Key);
        Assert.Equal([d], Dich(dong.UngVien));
        Assert.Equal("Confirmed", Ok(await XacNhanAsync(dong.Id, d)).GetProperty("status").GetString());
        Assert.Equal((Guid?)m, dong.Lo);
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)m), await BaCotAsync(dong.Id));
    }

    [Fact]
    public async Task D476_rut_nhom_xa_lui_ve_nhom_tinh_thi_ghi_lo_nhom_tinh_va_lo_thay_tinh_sau_van_thay()
    {
        await ThemDonViAsync(1, 1, "06", "Tinh Cu QA Sau", "");
        await ThemDonViAsync(2, 1, "09", "Vung QA Chin", "");
        string a = XaCu(), y = XaMoi();
        var loTinh = await NapAsync(DongCsv("06", "01", tuCap: 1, denCap: 1));
        await NapAsync(DongCsv(a, XaMoi()));
        var diaChi = await ChuanTuDongAsync(a, "476 pho " + Dau(), tinh: "06");
        var rut = await NapAsync(DongRut(1, a));

        Assert.Equal(1, await SoatLaiAsync(rut));

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal($"Address:ReNormalize:{rut}:{diaChi}", dong.Key);
        Assert.Equal(["01"], Dich(dong.UngVien));
        var diaChiMoi = Ok(await XacNhanAsync(dong.Id, y, "01")).GetProperty("resultAddressId").GetGuid();
        Assert.Equal((Guid?)loTinh, dong.Lo);
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)loTinh), await BaCotAsync(dong.Id));

        var loSau = await NapAsync(DongCsv("06", "09", tuCap: 1, denCap: 1));

        Assert.Equal(1, await SoatLaiAsync(loSau));

        var sau = Assert.Single(await SoatAsync(diaChiMoi));
        Assert.Equal((Guid?)loSau, sau.Lo);
        Assert.Equal(["09"], Dich(sau.UngVien));
    }

    [Fact]
    public async Task D476_lo_giu_dich_roi_lo_sau_doi_dich_thi_luoi_quet_van_bat_qua_lo_cu()
    {
        var (diaChi, a, b, _, _) = await DaChuanHoaAsync();
        var c = XaMoi();
        var l = await NapAsync(DongCsvKhacCanCu(a, b));
        Assert.Equal(0, await SoatLaiAsync(l));       // tra ra đúng mã đang dùng ⇒ không ghi
        var n = await NapAsync(DongCsv(a, c));
        Assert.Equal(0, await SoatLaiAsync(n));       // sổ cái còn mang lô cũ hơn `l` ⇒ job của `n` không thấy
        Assert.Equal(DaChuanHoa, await TrangThaiAsync(diaChi));

        await QuetAsync();

        var dong = Assert.Single(await SoatAsync(diaChi));
        Assert.Equal(($"Address:ReNormalize:{l}:{diaChi}", (Guid?)n), (dong.Key, dong.Lo));
        Assert.Equal([c], Dich(dong.UngVien));
        Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));
    }

    // ══ TC-51 / TC-21 — hai tenant ═════════════════════════════════════════════

    private Task<Guid> ChuanTenantAsync(Guid tenant, string xa)
        => TrongDiAsync(async sp =>
        {
            var kq = await sp.GetRequiredService<IAddressNormalizer>().NormalizeAsync(
                new AddressInput(null, "01", "001", xa, "tn " + Dau(), "qa-s6", "QaSource", Guid.NewGuid()),
                AddressNormalizationMode.CreateReview);

            return kq.Normalized!.AddressId;
        }, tenant);

    [Fact]
    public async Task TC51_BR007_NFR007_job_lap_moi_tenant_co_so_cai_moi_tenant_dung_mot_dong()
    {
        Guid tenantA = Guid.NewGuid(), tenantB = Guid.NewGuid();
        var (a, _, _) = await AnhXaTuDongAsync();
        var diaChiA = await ChuanTenantAsync(tenantA, a);
        var diaChiB = await ChuanTenantAsync(tenantB, a);
        var lo = await NapAsync(DongCsv(a, XaMoi()));

        Assert.Equal(2, await SoatLaiAsync(lo));

        foreach (var (diaChi, tenant) in new[] { (diaChiA, tenantA), (diaChiB, tenantB) })
        {
            var dong = Assert.Single(await SoatAsync(diaChi));
            Assert.Equal(((Guid?)tenant, (Guid?)lo), (dong.TenantId, dong.Lo));
            Assert.Equal(NghiNgo, await TrangThaiAsync(diaChi));
        }
    }

    [Fact]
    public async Task TC21_NFR007_tenant_A_khong_thay_dia_chi_so_cai_review_va_ba_cap_cua_tenant_B()
    {
        Guid tenantA = Guid.NewGuid(), tenantB = Guid.NewGuid();
        var (a, _, _) = await AnhXaTuDongAsync();
        var diaChiA = await ChuanTenantAsync(tenantA, a);
        var diaChiB = await ChuanTenantAsync(tenantB, a);
        Assert.Equal(2, await SoatLaiAsync(await NapAsync(DongCsv(a, XaMoi()))));
        var reviewB = Assert.Single(await SoatAsync(diaChiB)).Id;
        var reviewA = Assert.Single(await SoatAsync(diaChiA)).Id;

        async Task<(int SoDong, bool CoDiaChi, List<Guid> HangDoi)> DocDuoiAsync(Guid tenant, Guid diaChi)
            => await TrongDiAsync(async sp =>
            {
                using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
                var dong = await sp.GetRequiredService<IRepository<AddressNormalizationLedgerEntry, Guid>>()
                    .GetListAsync(x => x.SourceEntityId == diaChi || x.ResultAddressId == diaChi);
                var timThay = await sp.GetRequiredService<IAddressDirectory>().TimTheoIdAsync(diaChi);
                var hang = await sp.GetRequiredService<AddressReviewService>()
                    .GetQueueAsync(new GetAddressReviewQueueInput { MaxResultCount = 1000 });
                await uow.CompleteAsync();

                return (dong.Count, timThay is not null, hang.Items.Select(x => x.ReviewLedgerId).ToList());
            }, tenant);

        var cuaB = await DocDuoiAsync(tenantB, diaChiB);   // đối chứng: chủ dữ liệu thấy
        Assert.Equal((true, true), (cuaB.SoDong > 0, cuaB.CoDiaChi));
        Assert.Equal([reviewB], cuaB.HangDoi);

        var quaA = await DocDuoiAsync(tenantA, diaChiB);
        Assert.Equal((0, false), (quaA.SoDong, quaA.CoDiaChi));
        Assert.Equal([reviewA], quaA.HangDoi);

        var dtoB = await DocDiaChiDtoAsync(diaChiB, tenantB);
        Assert.Equal(a, (await VeBaCapAsync(dtoB, tenantB)).XaCode);
        var loi = await Assert.ThrowsAsync<Volo.Abp.BusinessException>(() => VeBaCapAsync(dtoB, tenantA));
        Assert.Equal(Loi0305, loi.Code);
    }

    // ══ TC-09 (vế hành vi) / D-478 — 2 cấp → 3 cấp chỉ từ thứ đã lưu ══════════

    [Fact]
    public async Task D478_BR004_ket_qua_giu_AddressId_va_so_nha_cua_dia_chi_duoc_hoi_chi_lay_hanh_chinh_cua_nguon()
    {
        var (a, _, _) = await AnhXaTuDongAsync();
        var soNhaCu = "cu " + Dau();
        var nguon = (await TaoDiaChiAsync(
                new { schemaVersion = 1, tinhCode = "01", huyenCode = "001", xaCode = a, soNhaDuong = soNhaCu }))
            .GetProperty("addressId").GetGuid();
        var soNhaMoi = "moi " + Dau();
        var diaChi = await ChuanTuDongAsync(a, soNhaMoi, nguon);
        var hoi = await DocDiaChiDtoAsync(diaChi);

        var ba = await VeBaCapAsync(hoi);

        Assert.NotEqual(nguon, diaChi);
        Assert.Equal((diaChi, hoi.TrangThai, soNhaMoi), (ba.AddressId, ba.TrangThai, ba.SoNhaDuong));
        Assert.Equal((1, "01", "Tinh Cu", "001", "Huyen Cu 1", a, "Xa Cu " + int.Parse(a)), BoBaCap(ba));
        Assert.StartsWith(soNhaMoi + ", Xa Cu ", ba.DiaChiDayDu);
        Assert.DoesNotContain(soNhaCu, ba.DiaChiDayDu);
    }

    [Fact]
    public async Task D478_BR004_snapshot_thieu_ma_thi_0305_khong_suy_huyen()
    {
        // Chỉ có mã xã: danh mục biết huyện của xã đó nhưng không được suy.
        var (a, _, _) = await AnhXaTuDongAsync();
        var chiXa = await ChuanTuDongAsync(a, "x " + Dau());
        Assert.Equal(Loi0305, await Loi0305Async(chiXa));

        // Thiếu mã xã: ánh xạ cấp huyện chuẩn hoá được, nhưng không dựng lại được bộ 3 cấp.
        var huyen = HuyenCu();
        await NapAsync(DongCsv(huyen, XaMoi(), tuCap: 3));
        var kq = await ChuanHoaOkAsync(Than(Guid.NewGuid(), huyen: huyen, tinh: "01", street: "h " + Dau()));
        Assert.Equal("Normalized", kq.GetProperty("status").GetString());
        Assert.Equal(
            Loi0305, await Loi0305Async(kq.GetProperty("normalized").GetProperty("addressId").GetGuid()));

        // Địa chỉ không có dòng sổ nào.
        var thang = (await TaoDiaChiAsync(new { schemaVersion = 2, tinhCode = "01", xaCode = XaMoi() }))
            .GetProperty("addressId").GetGuid();
        Assert.Equal(Loi0305, await Loi0305Async(thang));
    }

    [Fact]
    public async Task D478_BR004_hai_bo_khac_nhau_thi_0305_mot_bo_du_va_mot_bo_thieu_thi_tra_bo_du()
    {
        string a1 = XaCu(), a2 = XaCu(), b = XaMoi();
        await NapAsync(DongCsv(a1, b), DongCsv(a2, b));
        var soNha = "hai " + Dau();
        var haiBo = await ChuanTuDongAsync(a1, soNha, tinh: "01", huyen: "001");
        Assert.Equal(haiBo, await ChuanTuDongAsync(a2, soNha, tinh: "01", huyen: "001"));
        Assert.Equal(Loi0305, await Loi0305Async(haiBo));

        string c1 = XaCu(), c2 = XaCu(), d = XaMoi();
        await NapAsync(DongCsv(c1, d), DongCsv(c2, d));
        var soNha2 = "mot " + Dau();
        var motBo = await ChuanTuDongAsync(c2, soNha2);   // thiếu tỉnh + huyện
        Assert.Equal(motBo, await ChuanTuDongAsync(c1, soNha2, tinh: "01", huyen: "001"));

        var ba = await VeBaCapAsync(motBo);

        Assert.Equal(("01", "001", c1), (ba.TinhCode, ba.HuyenCode, ba.XaCode));
    }

    // ══ TC-36 — chuỗi bị xoá không làm hỏng soát lại, 2 → 3 và xác nhận ════════

    [Fact]
    public async Task TC36_BR017_dong_soat_lai_tra_chuoi_cua_dong_dau_xoa_roi_ba_cap_va_xac_nhan_van_dung()
    {
        string a = XaCu(), b = XaMoi(), c = XaMoi();
        await NapAsync(DongCsv(a, b));
        var nguon = Guid.NewGuid();
        string raw = "tho " + Dau(), street = "so " + Dau();
        var tuDong = await ChuanHoaOkAsync(Than(nguon, a, raw: raw, street: street, tinh: "01", huyen: "001"));
        var diaChi = tuDong.GetProperty("normalized").GetProperty("addressId").GetGuid();
        var goc = await DongRaDiaChiAsync(diaChi, a);
        Assert.Equal(1L, await DemChuoiAsync(goc));
        Assert.Equal(1, await SoatLaiAsync(await NapAsync(DongV2(b, c))));
        var review = Assert.Single(await SoatAsync(diaChi)).Id;

        var truocXoa = (await TrongHangDoiAsync(review))!.Value;
        Assert.Equal(
            ("CoChuoi", raw, street),
            (truocXoa.GetProperty("trangThaiChuoiTuDo").GetString(), truocXoa.GetProperty("rawText").GetString(),
                truocXoa.GetProperty("streetLine").GetString()));
        var baTruoc = BoBaCap(await VeBaCapAsync(diaChi));
        const string soCai =
            """
            select jsonb_agg(to_jsonb(l) order by l."Id")::text from "AddrNormalizationLedger" l
            where l."SourceEntityId" = $1 or l."ResultAddressId" = $2
            """;
        var soCaiTruoc = await MotAsync<string>(soCai, nguon, diaChi);

        Assert.Equal(1L, await MotAsync<long>(
            """with x as (delete from "AddrNormalizationInputTexts" where "LedgerId" = $1 returning 1) select count(*) from x""",
            goc));

        var sauXoa = (await TrongHangDoiAsync(review))!.Value;
        Assert.Equal("DaXoa", sauXoa.GetProperty("trangThaiChuoiTuDo").GetString());
        Assert.DoesNotContain(raw, sauXoa.ToString());
        Assert.DoesNotContain(street, sauXoa.ToString());
        Assert.Equal(baTruoc, BoBaCap(await VeBaCapAsync(diaChi)));
        Assert.Equal(a, baTruoc.Item6);
        Assert.Equal(soCaiTruoc, await MotAsync<string>(soCai, nguon, diaChi));

        Assert.Equal("Confirmed", Ok(await XacNhanAsync(review, c)).GetProperty("status").GetString());
    }

    // ══ TC-08 (vế A4) — job lô không chọn địa chỉ đã vào hàng đợi ══════════════

    private Task<int> ChayLoAsync(string batchId)
        => TrongDiAsync(sp => sp.GetRequiredService<AddressBatchNormalizeJob>().ChayAsync(batchId));

    [Fact]
    public async Task TC08_BR007_job_lo_A4_chi_chon_dia_chi_tho_chua_co_review_va_mac_dinh_tat()
    {
        var (coReview, _, _, _, _) = await ReviewNguonThoAsync();
        var chua = await TaoDiaChiThoAsync();
        var bietLap = "lo-" + Dau();

        Assert.Equal(0, await ChayLoAsync(bietLap + "-tat"));
        Assert.Equal((1L, 0L), (await DemSoAsync(coReview), await DemSoAsync(chua)));

        await VoiCoBatAsync(AddressSettingNames.BatchJobEnabled, async () =>
        {
            Assert.True(await ChayLoAsync(bietLap + "-1") >= 1);
            Assert.Equal(0, await ChayLoAsync(bietLap + "-2"));

            return true;
        });

        Assert.Equal(1L, await DemSoAsync(coReview));
        var dong = Assert.Single(await DocDongAsync(""" "SourceEntityId" = $1""", chua));
        Assert.Equal((NeedsReview, $"Address:Batch:{bietLap}-1:{chua}"), (dong.Outcome, dong.Key));
        Assert.Equal(ChuaChuanHoa, await TrangThaiAsync(chua));
    }
}

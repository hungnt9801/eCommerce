using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eCommerce.Address;
using eCommerce.DbMigrator;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using DiaChi = eCommerce.Address.Address;

namespace eCommerce.IntegrationTests;

public sealed partial class ChuanHoaHostFixture
{
    private WebApplication? _di;
    private string? _thuMucDi;

    /// <summary>
    /// DI của Host thật **trong tiến trình test**, trỏ cùng DB/Redis (không khởi chạy, không worker). Dùng cho
    /// việc HTTP không làm được: đổi ngữ cảnh tenant (Host chưa có middleware multi-tenant), dựng dòng soát lại
    /// bằng factory và gọi job nền.
    /// </summary>
    public async Task<IServiceProvider> DiAsync()
    {
        if (_di is null)
        {
            _thuMucDi = Directory.CreateTempSubdirectory("qa-addr003-").FullName;
            var ketNoi = MoiTruong.ChuoiKetNoi(Db);
            Wp53MoiTruongFixture.ChepCauHinhHost(_thuMucDi, ketNoi, MoiTruong.ChuoiRedis);

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = _thuMucDi,
                EnvironmentName = Environments.Development,
            });
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = ketNoi,
                ["Redis:Configuration"] = MoiTruong.ChuoiRedis,
            });
            Assert.All(
                builder.Configuration.GetSection("ConnectionStrings").GetChildren(),
                x => Assert.Equal(ketNoi, x.Value));

            builder.Host.UseAutofac();
            await builder.AddApplicationAsync<eCommerceHttpApiHostModule>();
            _di = builder.Build();
        }

        return _di.Services;
    }

    private async Task DongDiAsync()
    {
        if (_di is not null)
        {
            await _di.DisposeAsync();
            Directory.Delete(_thuMucDi!, recursive: true);
        }
    }
}

/// <summary>
/// `ADDR-003` lát **S5** — hàng đợi xác nhận qua HTTP thật → PostgreSQL 17: `TC-15`, `TC-23`, `TC-36` (§10.1),
/// `TC-43`, `TC-48` và các ca bắt buộc của `D-467`…`D-475`. Dòng soát lại ở đây dựng bằng chính factory `GhiSoatLai`
/// qua repository thật; các ca chạy job thật ở `AddressRenormalizeTests.cs`.
/// </summary>
public partial class AddressNormalizationTests
{
    private const string GocReview = "/api/app/address-normalization";
    private const int Unresolvable = 3;
    private const int ManualConfirmed = 2;
    private const int ManualRejected = 4;

    private const string Loi0102 = "eCommerce:Address:0102";
    private const string Loi0103 = "eCommerce:Address:0103";
    private const string Loi0105 = "eCommerce:Address:0105";
    private const string Loi0308 = "eCommerce:Address:0308";
    private const string Loi0309 = "eCommerce:Address:0309";
    private const string Loi0312 = "eCommerce:Address:0312";

    // ── Gọi hàng đợi ───────────────────────────────────────────────────────────

    private async Task<(HttpStatusCode Status, JsonElement Body)> XacNhanAsync(
        Guid review, string xa, string? tinh = null, string? soNha = null, HttpClient? client = null)
        => await DocAsync(await (client ?? ha.Admin).PostAsJsonAsync(
            GocReview + "/confirm",
            new { reviewLedgerId = review, chosenWardCode = xa, chosenProvinceCode = tinh, streetLine = soNha }));

    private async Task<(HttpStatusCode Status, JsonElement Body)> TuChoiAsync(
        Guid review, string lyDo = "khong xac dinh duoc", HttpClient? client = null)
        => await DocAsync(await (client ?? ha.Admin).PostAsJsonAsync(
            GocReview + "/reject", new { reviewLedgerId = review, reason = lyDo }));

    private JsonElement Ok((HttpStatusCode Status, JsonElement Body) kq)
    {
        Assert.True(kq.Status == HttpStatusCode.OK, $"HTTP {(int)kq.Status} {kq.Body}\n{ha.Host.Duoi()}");
        return kq.Body;
    }

    private string MaLoi((HttpStatusCode Status, JsonElement Body) kq)
    {
        Assert.True((int)kq.Status is >= 400 and < 500, $"Chờ 4xx, HTTP {(int)kq.Status} {kq.Body}\n{ha.Host.Duoi()}");
        return kq.Body.GetProperty("error").GetProperty("code").GetString()!;
    }

    private async Task<List<JsonElement>> HangDoiAsync(string trangThai = "Pending", HttpClient? client = null)
    {
        var kq = Ok(await DocAsync(await (client ?? ha.Admin).GetAsync(
            $"{GocReview}/review-queue?status={trangThai}&maxResultCount=1000")));
        return kq.GetProperty("items").EnumerateArray().ToList();
    }

    private async Task<JsonElement?> TrongHangDoiAsync(Guid review, string trangThai = "Pending")
    {
        var thay = (await HangDoiAsync(trangThai))
            .Where(x => x.GetProperty("reviewLedgerId").GetGuid() == review)
            .ToList();

        return thay.Count == 0 ? null : Assert.Single(thay);
    }

    /// <summary>Đường dẫn ứng viên lấy từ swagger — không đoán quy ước route của ABP.</summary>
    private async Task<string> DuongUngVienAsync(Guid review)
    {
        var swagger = Ok(await DocAsync(await ha.Admin.GetAsync("/swagger/v1/swagger.json")));
        var mau = Assert.Single(
            swagger.GetProperty("paths").EnumerateObject().Select(x => x.Name),
            x => x.StartsWith(GocReview + "/candidates", StringComparison.Ordinal));

        return mau.Contains('{')
            ? mau[..mau.IndexOf('{')] + review
            : $"{mau}?reviewLedgerId={review}";
    }

    /// <summary>Chuẩn hoá ra ca mơ hồ rồi trả id dòng `NeedsReview`.</summary>
    private async Task<(Guid Review, JsonElement KetQua)> MoReviewAsync(object than, Guid source)
    {
        var kq = await ChuanHoaOkAsync(than);
        Assert.Equal("NeedsReview", kq.GetProperty("status").GetString());
        var id = await MotAsync<Guid>(
            """
            select "Id" from "AddrNormalizationLedger" where "SourceEntityId" = $1 and "Outcome" = 1
            order by "OccurredAtUtc" desc, "Id" desc limit 1
            """,
            source);

        return (id, kq);
    }

    private static List<string> MaUngVien(JsonElement ketQua)
        => ketQua.GetProperty("candidates").EnumerateArray()
            .Select(x => x.GetProperty("wardCode").GetString()!)
            .ToList();

    private async Task<(Guid Source, Guid Review, string Cu, Guid Lo, string Chon)> ReviewNguonThoAsync()
    {
        var (cu, lo) = await AnhXaMoHoAsync();
        var source = await TaoDiaChiThoAsync();
        var (review, kq) = await MoReviewAsync(Than(source, cu, street: "9 pho " + Dau()), source);

        return (source, review, cu, lo, MaUngVien(kq)[0]);
    }

    // ── Đọc thẳng DB ───────────────────────────────────────────────────────────

    private Task<long> DemSoAsync(Guid source)
        => MotAsync<long>("""select count(*) from "AddrNormalizationLedger" where "SourceEntityId" = $1""", source);

    private Task<long> DemQuyetDinhAsync(Guid review)
        => MotAsync<long>("""select count(*) from "AddrNormalizationLedger" where "ReviewLedgerId" = $1""", review);

    private Task<string> CotDiaLyAsync(Guid id)
        => MotAsync<string>(
            """
            select jsonb_build_array("SchemaVersion", "TinhCode", "HuyenCode", "XaCode", "SoNhaDuong", "DiaChiDayDu",
                                     "ContentHash", "NormalizedAtUtc")::text
            from "AddrAddresses" where "Id" = $1
            """,
            id);

    private Task<string> SoNhaAsync(Guid id)
        => MotAsync<string>("""select coalesce("SoNhaDuong", '') from "AddrAddresses" where "Id" = $1""", id);

    private async Task<(int Outcome, int Method, Guid? Lo, string? Tinh, string? Xa, Guid? KetQua)> QuyetDinhAsync(
        Guid review)
    {
        await using var ketNoi = await ha.MoDbAsync();
        await using var lenh = new NpgsqlCommand(
            """
            select "Outcome"::int, "Method"::int, "MappingImportId", "ToProvinceCode", "ToWardCode", "ResultAddressId"
            from "AddrNormalizationLedger" where "ReviewLedgerId" = $1
            """,
            ketNoi);
        lenh.Parameters.AddWithValue(review);
        await using var doc = await lenh.ExecuteReaderAsync();
        Assert.True(await doc.ReadAsync(), $"Review {review} chưa có dòng quyết định.");

        var ra = (
            doc.GetInt32(0), doc.GetInt32(1), doc.IsDBNull(2) ? (Guid?)null : doc.GetGuid(2),
            doc.IsDBNull(3) ? null : doc.GetString(3), doc.IsDBNull(4) ? null : doc.GetString(4),
            doc.IsDBNull(5) ? (Guid?)null : doc.GetGuid(5));
        Assert.False(await doc.ReadAsync(), "Hơn một dòng quyết định.");

        return ra;
    }

    /// <summary>Dựng trạng thái job soát lại để lại: dòng `MappingSuperseded` + địa chỉ đã chuẩn hoá ⇒ `NghiNgo`.</summary>
    private async Task<Guid> GiaLapSoatLaiAsync(Guid dongGoc, Guid diaChiId, Guid lo, string xaMoi)
    {
        var di = await ha.DiAsync();
        using var pham = di.CreateScope();
        var soCai = pham.ServiceProvider.GetRequiredService<IRepository<AddressNormalizationLedgerEntry, Guid>>();
        var diaChi = pham.ServiceProvider.GetRequiredService<IRepository<DiaChi, Guid>>();
        using var uow = pham.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
            .Begin(requiresNew: true, isTransactional: true);

        var ungVien = JsonSerializer.Serialize(
            new[]
            {
                new AddressCandidateDto("01", "Tinh Moi", xaMoi, "Phuong Moi " + xaMoi, "Partial", "mot phan",
                    "NQ-GIA-LAP", 2)
            },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var moi = AddressNormalizationLedgerEntry.GhiSoatLai(
            Guid.NewGuid(), await soCai.GetAsync(dongGoc), false, diaChiId, lo, ungVien, null, DateTime.UtcNow,
            "qa-soat-lai");
        await soCai.InsertAsync(moi);

        var nguon = await diaChi.GetAsync(diaChiId);

        if (nguon.TrangThai == TrangThaiDiaChi.DaChuanHoa)
        {
            nguon.DanhDauNghiNgo("ADDR-003:MappingSuperseded");
            await diaChi.UpdateAsync(nguon);
        }

        await uow.CompleteAsync();

        return moi.Id;
    }

    // ── Người dùng ─────────────────────────────────────────────────────────────

    /// <summary>Người dùng mới, không vai trò, chỉ có đúng các quyền nêu ra.</summary>
    private async Task<HttpClient> NguoiDungAsync(params string[] quyen)
    {
        var ten = "qa_s5_" + Guid.NewGuid().ToString("N")[..10];
        var id = await MotAsync<Guid>(
            """
            insert into "AbpUsers"
            select (jsonb_populate_record(null::"AbpUsers", to_jsonb(u) || jsonb_build_object(
                        'Id', gen_random_uuid(),
                        'UserName', $1, 'NormalizedUserName', upper($1),
                        'Email', $1 || '@thu.invalid', 'NormalizedEmail', upper($1 || '@thu.invalid')))).*
            from "AbpUsers" u
            where u."NormalizedUserName" = 'ADMIN'
            returning "Id"
            """,
            ten);

        // Cấp thẳng vào bảng trước lần đăng nhập đầu (người dùng mới ⇒ chưa có cache quyền). Host không mở API
        // quản trị quyền.
        foreach (var x in quyen)
        {
            await MotAsync<Guid>(
                """
                insert into "AbpPermissionGrants" ("Id", "TenantId", "Name", "ProviderName", "ProviderKey")
                values (gen_random_uuid(), null, $1, 'U', $2) returning "Id"
                """,
                x, id.ToString());
        }

        return await ha.TaoClientAsync(ten, eCommerceIdentityDataSeedContributor.AdminPassword);
    }

    // ══ TC-15 — quyết lại review đã kết thúc ⇒ `0103` (`D-96` (2), `D-474`) ════

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC15_BR011_D474_quyet_lai_tuan_tu_thi_0103_va_khong_them_dong(bool xacNhan)
    {
        var (source, review, _, _, chon) = await ReviewNguonThoAsync();
        var lan1 = Ok(xacNhan ? await XacNhanAsync(review, chon) : await TuChoiAsync(review));
        Assert.Equal(xacNhan ? "Confirmed" : "Rejected", lan1.GetProperty("status").GetString());
        var soDong = await DemSoAsync(source);
        var outbox = await MotAsync<long>("select count(*) from qa_outbox_log");

        Assert.Equal(Loi0103, MaLoi(await XacNhanAsync(review, chon)));
        Assert.Equal(Loi0103, MaLoi(await TuChoiAsync(review)));

        Assert.Equal(soDong, await DemSoAsync(source));
        Assert.Equal(1L, await DemQuyetDinhAsync(review));
        Assert.Equal(outbox, await MotAsync<long>("select count(*) from qa_outbox_log"));
        Assert.Null(await TrongHangDoiAsync(review));
        Assert.NotNull(await TrongHangDoiAsync(review, xacNhan ? "Confirmed" : "Rejected"));
    }

    // ══ TC-23 — quyết định đôi, ứng viên ngoài danh sách, quyền CSKH ═══════════

    [Fact]
    public async Task TC23_BR011_D474_ep_dua_voi_giao_dich_chua_commit_thi_0308_dung_mot_dong()
    {
        var (source, review, _, _, chon) = await ReviewNguonThoAsync();
        var diaChiTruoc = await CotDiaLyAsync(source);

        await using var giu = await ha.MoDbAsync();
        await using var giaoDich = await giu.BeginTransactionAsync();
        await using (var chen = new NpgsqlCommand(
            """
            insert into "AddrNormalizationLedger"
            select (jsonb_populate_record(null::"AddrNormalizationLedger", to_jsonb(l) || jsonb_build_object(
                        'Id', gen_random_uuid(), 'IdempotencyKey', 'Address:Review:' || l."Id" || ':Decision',
                        'Outcome', 3, 'Method', 4, 'ReviewLedgerId', l."Id", 'SourceLedgerId', l."Id",
                        'ReasonCode', null, 'Candidates', null, 'InputHash', null, 'ReviewDeadlineUtc', null,
                        'Note', 'qa ep dua'))).*
            from "AddrNormalizationLedger" l where l."Id" = $1
            """,
            giu, giaoDich))
        {
            chen.Parameters.AddWithValue(review);
            Assert.Equal(1, await chen.ExecuteNonQueryAsync());
        }

        var goi = XacNhanAsync(review, chon);
        var han = DateTime.UtcNow.AddSeconds(30);

        while (await MotAsync<long>(
                   """
                   select count(*) from pg_stat_activity
                   where datname = current_database() and wait_event_type = 'Lock'
                   """) < 1)
        {
            Assert.False(goi.IsCompleted, "ConfirmAsync xong trước khi bị chặn ở unique ⇒ không có cuộc đua.");
            Assert.True(DateTime.UtcNow < han, "ConfirmAsync không bị chặn sau 30 giây:\n" + ha.Host.Duoi());
            await Task.Delay(100);
        }

        await giaoDich.CommitAsync();

        Assert.Equal(Loi0308, MaLoi(await goi));
        Assert.Equal(1L, await DemQuyetDinhAsync(review));
        Assert.Equal(diaChiTruoc, await CotDiaLyAsync(source));
    }

    [Theory]
    [InlineData(true)]    // nguồn thô: đua cập nhật cùng địa chỉ
    [InlineData(false)]   // nguồn 3 cấp: đua chèn địa chỉ 2 cấp rồi unique sổ cái
    public async Task TC23_BR009_hai_ConfirmAsync_dong_thoi_chi_mot_dong_ket_thuc(bool nguonTho)
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = nguonTho ? await TaoDiaChiThoAsync() : await TaoDiaChiBaCapAsync();
        var (review, kq) = await MoReviewAsync(Than(source, cu, street: "3 pho " + Dau()), source);
        var chon = MaUngVien(kq)[0];
        var eto = await MotAsync<long>("select count(*) from qa_outbox_log where event_name like '%AddressNormalizedEto'");

        // Giữ khoá tư vấn mà trigger của sổ cái xin chia sẻ ⇒ cả hai qua guard đọc rồi mới có bên được commit.
        await using var giu = await ha.MoDbAsync();
        await using (var khoa = new NpgsqlCommand($"select pg_advisory_lock({ChuanHoaHostFixture.KhoaDua})", giu))
        {
            await khoa.ExecuteNonQueryAsync();
        }

        var a = XacNhanAsync(review, chon);
        var b = XacNhanAsync(review, chon);

        try
        {
            var han = DateTime.UtcNow.AddSeconds(30);

            while (await MotAsync<long>(
                       """
                       select count(*) from pg_stat_activity
                       where datname = current_database() and wait_event_type = 'Lock'
                       """) < 2)
            {
                Assert.False(a.IsCompleted || b.IsCompleted, "Request xong trước khi bị chặn ⇒ không có cuộc đua.");
                Assert.True(DateTime.UtcNow < han, "Không đủ hai request bị chặn:\n" + ha.Host.Duoi());
                await Task.Delay(100);
            }
        }
        finally
        {
            await using var nha = new NpgsqlCommand($"select pg_advisory_unlock({ChuanHoaHostFixture.KhoaDua})", giu);
            await nha.ExecuteNonQueryAsync();
        }

        var hai = new[] { await a, await b };

        var thang = Assert.Single(hai, x => x.Status == HttpStatusCode.OK);
        Assert.Equal(Loi0308, MaLoi(Assert.Single(hai, x => x.Status != HttpStatusCode.OK)));
        Assert.Equal("Confirmed", thang.Body.GetProperty("status").GetString());
        Assert.Equal(1L, await DemQuyetDinhAsync(review));
        Assert.Equal(
            eto + 1,
            await MotAsync<long>("select count(*) from qa_outbox_log where event_name like '%AddressNormalizedEto'"));
    }

    [Fact]
    public async Task TC23_BR011_nguon_3_cap_ban_cu_nguyen_ven_va_ung_vien_ngoai_danh_sach_0309()
    {
        var (cu, lo) = await AnhXaMoHoAsync();
        var source = await TaoDiaChiBaCapAsync();
        var (review, kq) = await MoReviewAsync(Than(source, cu), source);
        var truoc = await CotDiaLyAsync(source);
        var chon = MaUngVien(kq)[0];

        Assert.Equal(Loi0309, MaLoi(await XacNhanAsync(review, XaMoi())));
        Assert.Equal(Loi0309, MaLoi(await XacNhanAsync(review, chon, tinh: "02")));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));

        var xong = Ok(await XacNhanAsync(review, chon));

        Assert.Equal("Confirmed", xong.GetProperty("status").GetString());
        var ketQua = xong.GetProperty("resultAddressId").GetGuid();
        Assert.NotEqual(source, ketQua);
        Assert.Equal(truoc, await CotDiaLyAsync(source));
        Assert.Equal(NghiNgo, (await DiaChiAsync(source)).TrangThai);
        var moi = await DiaChiAsync(ketQua);
        Assert.Equal((DaChuanHoa, 2, chon), (moi.TrangThai, moi.SchemaVersion, moi.XaCode));
        Assert.Equal(await SoNhaAsync(source), await SoNhaAsync(ketQua));
        // `TC-43` vế `MappingImportId`: dòng quyết định chép lô của dòng `NeedsReview`.
        Assert.Equal(
            (Normalized, ManualConfirmed, (Guid?)lo, "01", chon, (Guid?)ketQua), await QuyetDinhAsync(review));
    }

    [Fact]
    public async Task TC23_D471_BR013_user_chi_co_Review_xac_nhan_duoc_nhung_khong_chuan_hoa_va_ma_tran_401_403()
    {
        var (source, review, cu, _, chon) = await ReviewNguonThoAsync();
        var (_, review2, _, _, _) = await ReviewNguonThoAsync();
        using var cskh = await NguoiDungAsync(eCommerceConsts.Permissions.Addresses.NormalizationReview);
        using var khongQuyen = await NguoiDungAsync();
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var ungVien = await DuongUngVienAsync(review);

        foreach (var (client, mong) in new[]
                 {
                     (anDanh, HttpStatusCode.Unauthorized), (khongQuyen, HttpStatusCode.Forbidden)
                 })
        {
            using var hangDoi = await client.GetAsync(GocReview + "/review-queue");
            using var danhSach = await client.GetAsync(ungVien);

            Assert.Equal(
                (mong, mong, mong, mong),
                (hangDoi.StatusCode, danhSach.StatusCode,
                    (await XacNhanAsync(review, chon, client: client)).Status,
                    (await TuChoiAsync(review, client: client)).Status));
        }

        Assert.Equal(0L, await DemQuyetDinhAsync(review));

        // User chỉ-Review: không chuẩn hoá, không gọi được cửa `ChuanHoaLaiAsync`.
        var (s403, _) = await ChuanHoaAsync(Than(Guid.NewGuid(), cu), client: cskh);
        using var chuanHoaLai = await cskh.PostAsJsonAsync(
            $"/api/app/address/chuan-hoa-lai/{source}", new { schemaVersion = 2, tinhCode = "01", xaCode = chon });
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (s403, chuanHoaLai.StatusCode));

        Assert.NotEmpty(await HangDoiAsync(client: cskh));
        var danh = Ok(await DocAsync(await cskh.GetAsync(ungVien)));
        Assert.Equal(2, danh.GetArrayLength());
        Assert.Equal("Confirmed", Ok(await XacNhanAsync(review, chon, client: cskh)).GetProperty("status").GetString());
        Assert.Equal("Rejected", Ok(await TuChoiAsync(review2, client: cskh)).GetProperty("status").GetString());
        Assert.Equal(DaChuanHoa, (await DiaChiAsync(source)).TrangThai);
    }

    [Fact]
    public async Task S5_hang_doi_tu_choi_khong_ly_do_va_Status_la_deu_400()
    {
        var (_, review, _, _, _) = await ReviewNguonThoAsync();

        var (sLyDo, _) = await TuChoiAsync(review, lyDo: "   ");
        var (sStatus, _) = await DocAsync(await ha.Admin.GetAsync(GocReview + "/review-queue?status=Xong"));

        Assert.Equal((HttpStatusCode.BadRequest, HttpStatusCode.BadRequest), (sLyDo, sStatus));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));
    }

    // ══ TC-36 — §10.1: chuỗi tự do trên hàng đợi, trước và sau khi xoá ═════════

    [Fact]
    public async Task TC36_BR017_hang_doi_tra_chuoi_xoa_roi_thi_DaXoa_va_so_cai_khong_doi()
    {
        var (cu, lo) = await AnhXaMoHoAsync();
        var source = await TaoDiaChiThoAsync();
        string raw = "tho " + Dau(), street = "so " + Dau();
        var (review, kq) = await MoReviewAsync(Than(source, cu, raw: raw, street: street), source);
        var soatLai = await GiaLapSoatLaiAsync(review, source, lo, MaUngVien(kq)[0]);

        // Dòng soát lại không có bản ghi chuỗi riêng ⇒ tra theo dòng gốc (`D-453`).
        var truoc = (await TrongHangDoiAsync(soatLai))!.Value;
        Assert.Equal(
            ("CoChuoi", raw, street),
            (truoc.GetProperty("trangThaiChuoiTuDo").GetString(), truoc.GetProperty("rawText").GetString(),
                truoc.GetProperty("streetLine").GetString()));
        Assert.Equal("MappingSuperseded", truoc.GetProperty("reasonCode").GetString());
        var soCai = await MotAsync<string>(
            """select jsonb_agg(to_jsonb(l) order by l."Id")::text from "AddrNormalizationLedger" l where "SourceEntityId" = $1""",
            source);

        Assert.Equal(1L, await MotAsync<long>(
            """with x as (delete from "AddrNormalizationInputTexts" where "LedgerId" = $1 returning 1) select count(*) from x""",
            review));

        var sau = (await TrongHangDoiAsync(soatLai))!.Value;
        Assert.Equal("DaXoa", sau.GetProperty("trangThaiChuoiTuDo").GetString());
        Assert.DoesNotContain(raw, sau.ToString());
        Assert.DoesNotContain(street, sau.ToString());
        Assert.Equal(soCai, await MotAsync<string>(
            """select jsonb_agg(to_jsonb(l) order by l."Id")::text from "AddrNormalizationLedger" l where "SourceEntityId" = $1""",
            source));

        // Nguồn thô, chuỗi đã xoá ⇒ người xác nhận phải nhập số nhà (`D-469`), rồi xác nhận được.
        Assert.Equal(Loi0105, MaLoi(await XacNhanAsync(soatLai, MaUngVien(kq)[0])));
        var xong = Ok(await XacNhanAsync(soatLai, MaUngVien(kq)[0], soNha: "11 pho nhap tay"));
        Assert.Equal("DaXoa", xong.GetProperty("trangThaiChuoiTuDo").GetString());
        Assert.Equal("11 pho nhap tay", await SoNhaAsync(source));

        // Đối chứng nhãn: đầu vào vốn không có chuỗi.
        var khac = await TaoDiaChiBaCapAsync();
        var (khongChuoi, _) = await MoReviewAsync(Than(khac, cu), khac);
        Assert.Equal(
            "KhongCo",
            (await TrongHangDoiAsync(khongChuoi))!.Value.GetProperty("trangThaiChuoiTuDo").GetString());
    }

    // ══ TC-43 — ánh xạ đổi sau khi mở review (`D-106` Q19) ═════════════════════

    [Fact]
    public async Task TC43_BR011_lo_thay_nhom_thi_0312_du_ung_vien_con_trong_nhom_moi_roi_soat_lai_xac_nhan_duoc()
    {
        var cu = XaCu();
        string giuLai = XaMoi(), boDi = XaMoi();
        await NapAsync(DongCsv(cu, giuLai, "Partial"), DongCsv(cu, boDi, "Partial"));
        var source = await TaoDiaChiThoAsync();
        var (review, _) = await MoReviewAsync(Than(source, cu, street: "4 pho " + Dau()), source);
        var truoc = await CotDiaLyAsync(source);

        // Nhóm mới vẫn chứa `giuLai` ⇒ chỉ vế `ImportId` bắt được.
        var lo2 = await NapAsync(DongCsv(cu, giuLai, "Partial"), DongCsv(cu, XaMoi(), "Partial"));

        Assert.Equal(Loi0312, MaLoi(await XacNhanAsync(review, giuLai)));
        Assert.Equal(Loi0312, MaLoi(await XacNhanAsync(review, boDi)));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));
        Assert.Equal(truoc, await CotDiaLyAsync(source));

        var moi = await GiaLapSoatLaiAsync(review, source, lo2, giuLai);

        Assert.Equal(Loi0103, MaLoi(await XacNhanAsync(review, giuLai)));
        Assert.Equal(Loi0103, MaLoi(await TuChoiAsync(review)));
        Assert.Null(await TrongHangDoiAsync(review));
        Assert.NotNull(await TrongHangDoiAsync(moi));
        Assert.Equal("Confirmed", Ok(await XacNhanAsync(moi, giuLai)).GetProperty("status").GetString());
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo2), await BaCotAsync(moi));
    }

    private async Task<(int, int, Guid?)> BaCotAsync(Guid review)
    {
        var d = await QuyetDinhAsync(review);
        return (d.Outcome, d.Method, d.Lo);
    }

    [Fact]
    public async Task TC43_doi_chung_lo_doi_nhom_khac_thi_review_cu_van_xac_nhan_duoc()
    {
        var (_, review, _, lo, chon) = await ReviewNguonThoAsync();
        await AnhXaTuDongAsync();

        Assert.Equal("Confirmed", Ok(await XacNhanAsync(review, chon)).GetProperty("status").GetString());
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo), await BaCotAsync(review));
    }

    [Fact]
    public async Task TC43_TargetClosed_ung_vien_rong_chi_tu_choi_duoc_va_dong_tu_choi_giu_MappingImportId()
    {
        string cu = XaCu(), dich = XaMoi();
        var lo = await NapAsync(DongCsv(cu, dich));
        await MotAsync<string>(
            """
            update "AddrAdministrativeUnits" set "IsActive" = false
            where "SchemaVersion" = 2 and "Code" = $1 returning "Code"
            """,
            dich);
        var source = await TaoDiaChiThoAsync();
        var (review, kq) = await MoReviewAsync(Than(source, cu), source);
        Assert.Equal("TargetClosed", kq.GetProperty("reasonCode").GetString());
        Assert.Empty(MaUngVien(kq));

        Assert.Equal(Loi0309, MaLoi(await XacNhanAsync(review, dich, soNha: "1 pho")));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));

        Assert.Equal("Rejected", Ok(await TuChoiAsync(review)).GetProperty("status").GetString());
        Assert.Equal((Unresolvable, ManualRejected, (Guid?)lo), await BaCotAsync(review));
        Assert.Equal(ChuaChuanHoa, (await DiaChiAsync(source)).TrangThai);
    }

    [Fact]
    public async Task TC43_D453_dia_chi_tho_chuan_hoa_tai_cho_roi_soat_lai_xac_nhan_tao_ban_moi_khong_0102()
    {
        var cu = XaCu();
        string moi1 = XaMoi(), moi2 = XaMoi();
        var lo1 = await NapAsync(DongCsv(cu, moi1));
        var source = await TaoDiaChiThoAsync();
        var street = "8 pho " + Dau();
        var tuDong = await ChuanHoaOkAsync(Than(source, cu, street: street));
        Assert.Equal("Normalized", tuDong.GetProperty("status").GetString());
        var dongGoc = (await SoCaiAsync(source)).Single().Id;
        var truoc = await CotDiaLyAsync(source);

        var lo2 = await NapAsync(DongCsv(cu, moi2));
        // Vế (1) của job: dòng `Normalized` nối được về nhóm bị lô sau thay qua `MappingImportId`.
        Assert.Equal(1L, await MotAsync<long>(
            """
            select count(distinct led."Id") from "AddrNormalizationLedger" led
            join "AddrUnitMappings" m on m."ImportId" = led."MappingImportId" and m."FromCode" = led."FromWardCode"
            where led."Id" = $1 and m."SupersededByImportId" = $2
            """,
            dongGoc, lo2));
        Assert.NotEqual(lo1, lo2);
        var soatLai = await GiaLapSoatLaiAsync(dongGoc, source, lo2, moi2);
        Assert.Equal(NghiNgo, (await DiaChiAsync(source)).TrangThai);

        var kq = await XacNhanAsync(soatLai, moi2);

        Assert.NotEqual(Loi0102, kq.Status == HttpStatusCode.OK ? "" : MaLoi(kq));
        var xong = Ok(kq);
        var ketQua = xong.GetProperty("resultAddressId").GetGuid();
        Assert.NotEqual(source, ketQua);
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo2), await BaCotAsync(soatLai));
        Assert.Equal(truoc, await CotDiaLyAsync(source));
        Assert.Equal(NghiNgo, (await DiaChiAsync(source)).TrangThai);
        var banMoi = await DiaChiAsync(ketQua);
        Assert.Equal((DaChuanHoa, 2, moi2), (banMoi.TrangThai, banMoi.SchemaVersion, banMoi.XaCode));
        Assert.Equal(street, await SoNhaAsync(ketQua));
    }

    // ══ TC-48 — ứng viên cấp tỉnh + xã người chọn (`D-458`) ════════════════════

    [Fact]
    public async Task TC48_BR006_ung_vien_cap_tinh_chi_nhan_xa_dang_mo_cua_dung_tinh()
    {
        await MotAsync<long>(
            $$"""
            with x as (
                insert into "AddrAdministrativeUnits"
                    ("Id","TenantId","SchemaVersion","Level","Code","Name","ParentCode","IsActive","ExtraProperties",
                     "ConcurrencyStamp","CreationTime","IsDeleted")
                select gen_random_uuid(), null, 2, l, c, n, p, true, '{}', 's', now(), false
                from (values (1, '02', 'Tinh Moi Hai', null), (2, '50001', 'Phuong Tinh Hai', '02')) v(l, c, n, p)
                where not exists (
                    select 1 from "AddrAdministrativeUnits" u where u."SchemaVersion" = 2 and u."Code" = v.c)
                returning 1)
            select count(*) from x
            """);
        var lo = await NapAsync(DongCsv("01", "01", tuCap: 1, denCap: 1));
        var source = await TaoDiaChiThoAsync();
        var (review, kq) = await MoReviewAsync(Than(source, tinh: "01"), source);
        var uv = Assert.Single(kq.GetProperty("candidates").EnumerateArray().ToList());
        Assert.Equal(1, uv.GetProperty("level").GetInt32());
        Assert.True(await MotAsync<bool>(
            """
            select jsonb_exists("Candidates" -> 0, 'wardCode') and ("Candidates" -> 0 ->> 'wardCode') is null
            from "AddrNormalizationLedger" where "Id" = $1
            """,
            review));
        var xa = XaMoi();
        var truoc = await CotDiaLyAsync(source);

        Assert.Equal(Loi0309, MaLoi(await XacNhanAsync(review, "50001", "01", "2 pho")));   // (b) xã tỉnh khác
        Assert.Equal(Loi0309, MaLoi(await XacNhanAsync(review, "40001", "01", "2 pho")));   // (c) xã đã đóng
        Assert.Equal(Loi0309, MaLoi(await XacNhanAsync(review, xa, null, "2 pho")));        // (d) thiếu tỉnh
        Assert.Equal(0L, await DemQuyetDinhAsync(review));
        Assert.Equal(truoc, await CotDiaLyAsync(source));

        Ok(await XacNhanAsync(review, xa, "01", "2 pho " + Dau()));                          // (a)

        var dong = await QuyetDinhAsync(review);
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)lo, "01", xa), (dong.Outcome, dong.Method, dong.Lo, dong.Tinh, dong.Xa));
    }

    // ══ D-467 / D-468 / D-475 — PII không vào audit log và kết quả idempotency ═

    private async Task<string> ThamSoAuditAsync(string method, string khoa)
    {
        Assert.Equal(1L, await MotAsync<long>(
            """
            select count(*) from "AbpAuditLogActions"
            where "MethodName" = $1 and position($2 in "Parameters") > 0
            """,
            method, khoa));

        return await MotAsync<string>(
            """select "Parameters" from "AbpAuditLogActions" where "MethodName" = $1 and position($2 in "Parameters") > 0""",
            method, khoa);
    }

    [Fact]
    public async Task D467_BR017_audit_log_co_dong_nhung_khong_chua_chuoi_tu_do()
    {
        var dau = "PII-MARK-" + Guid.NewGuid().ToString("N");
        var (cu, _) = await AnhXaMoHoAsync();
        var source = await TaoDiaChiThoAsync();
        var (review, kq) = await MoReviewAsync(Than(source, cu, raw: "raw " + dau, street: "street " + dau), source);

        var chuanHoa = await ThamSoAuditAsync("NormalizeAsync", source.ToString());
        Assert.Contains("sourceEntityId", chuanHoa, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(dau, chuanHoa);

        var dauXacNhan = "PII-MARK-" + Guid.NewGuid().ToString("N");
        Ok(await XacNhanAsync(review, MaUngVien(kq)[0], soNha: "so nha " + dauXacNhan));
        Assert.DoesNotContain(dauXacNhan, await ThamSoAuditAsync("ConfirmAsync", review.ToString()));

        var (_, review2, _, _, _) = await ReviewNguonThoAsync();
        Ok(await TuChoiAsync(review2, "ly do tu choi " + review2.ToString("N")));
        Assert.Contains("ly do tu choi " + review2.ToString("N"), await ThamSoAuditAsync("RejectAsync", review2.ToString()));

        Assert.Equal(0L, await MotAsync<long>(
            """
            select count(*) from "AbpAuditLogActions"
            where position($1 in "Parameters") > 0 or position($2 in "Parameters") > 0
            """,
            dau, dauXacNhan));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D468_BR017_ket_qua_idempotency_khong_chua_rawText(bool tuDong)
    {
        var cu = tuDong ? (await AnhXaTuDongAsync()).Cu : (await AnhXaMoHoAsync()).Cu;
        var source = await TaoDiaChiThoAsync();
        var dau = "PII-MARK-" + Guid.NewGuid().ToString("N");
        var header = "d468-" + Guid.NewGuid().ToString("N");

        await ChuanHoaOkAsync(Than(source, cu, raw: "raw " + dau, street: "6 pho " + Dau()), header);

        var ketQua = await MotAsync<string>(
            """select "Result" from "MsgIdempotencyRecords" where "KeyValue" = $1""", header);
        Assert.Contains(tuDong ? "Normalized" : "NeedsReview", ketQua);
        Assert.DoesNotContain(dau, ketQua);
        Assert.Equal(0L, await MotAsync<long>(
            """select count(*) from "MsgIdempotencyRecords" m where position($1 in to_jsonb(m)::text) > 0""", dau));
    }

    [Fact]
    public async Task D475_nap_anh_xa_ghi_dung_mot_dong_audit_khong_co_noi_dung_tep()
    {
        var noiDung = Encoding.UTF8.GetBytes(
            "FromSchemaVersion,ToSchemaVersion,FromLevel,FromCode,ToLevel,ToCode,MappingKind,CoverageNote,LegalBasis\n"
            + DongCsv(XaCu(), XaMoi()) + "\n");
        var sha = Convert.ToHexString(SHA256.HashData(noiDung)).ToLowerInvariant();
        var base64 = Convert.ToBase64String(noiDung);

        Ok(await DocAsync(await ha.Admin.PostAsJsonAsync(
            GocReview + "/import-unit-mappings",
            new
            {
                sourceName = "FIXTURE-QA-S5",
                legalBasis = "NQ-GIA-LAP",
                effectiveFrom = "2025-07-01",
                fileSha256 = sha,
                contentBase64 = base64
            })));

        var thamSo = await ThamSoAuditAsync("ImportUnitMappingsAsync", sha);
        Assert.DoesNotContain(base64[..40], thamSo);
    }

    // ══ D-469 — nguồn thô và số nhà ════════════════════════════════════════════

    [Fact]
    public async Task D469_BR001_nguon_tho_khong_streetLine_thi_0105_khong_ghi_gi_co_streetLine_thi_giu_so_nha()
    {
        var (cu, _, _) = await AnhXaTuDongAsync();
        var chu = "So 12 ngo 5, " + Dau();
        var source = await TaoDiaChiThoAsync(chu);
        var outbox = await MotAsync<long>("select count(*) from qa_outbox_log");

        Assert.Equal(Loi0105, await ChuanHoaLoiAsync(Than(source, cu)));

        var diaChi = await DiaChiAsync(source);
        Assert.Equal((ChuaChuanHoa, chu), (diaChi.TrangThai, diaChi.DiaChiDayDu));
        Assert.Equal(0L, await DemSoAsync(source));
        Assert.Equal(outbox, await MotAsync<long>("select count(*) from qa_outbox_log"));

        var street = "So 12 ngo 5 " + Dau();
        await ChuanHoaOkAsync(Than(source, cu, street: street));
        var sau = await DiaChiAsync(source);
        Assert.Equal(DaChuanHoa, sau.TrangThai);
        Assert.StartsWith(street, sau.DiaChiDayDu);
    }

    [Fact]
    public async Task D469_BR001_hai_dia_chi_tho_cung_xa_khac_so_nha_khong_bi_gop()
    {
        var (cu, _, _) = await AnhXaTuDongAsync();
        var a = await TaoDiaChiThoAsync();
        var b = await TaoDiaChiThoAsync();

        var kqA = await ChuanHoaOkAsync(Than(a, cu, street: "1 pho " + Dau()));
        var kqB = await ChuanHoaOkAsync(Than(b, cu, street: "2 pho " + Dau()));

        Assert.NotEqual(
            kqA.GetProperty("normalized").GetProperty("addressId").GetGuid(),
            kqB.GetProperty("normalized").GetProperty("addressId").GetGuid());
    }

    [Fact]
    public async Task D469_BR001_xac_nhan_NameOnlyInput_nguon_tho_bat_buoc_StreetLine()
    {
        var xa = XaMoi();
        await MotAsync<long>(
            $$"""
            with x as (
                update "AddrAdministrativeUnits" set "Name" = 'Phuong Ten Rieng ' || $1
                where "SchemaVersion" = 2 and "Code" = $1 returning 1)
            select count(*) from x
            """,
            xa);
        var source = await TaoDiaChiThoAsync();
        var (review, kq) = await MoReviewAsync(
            Than(source, raw: $"so 5, phuong ten rieng {xa}, tinh moi"), source);
        Assert.Equal("NameOnlyInput", kq.GetProperty("reasonCode").GetString());
        Assert.Contains(xa, kq.GetProperty("candidates").EnumerateArray()
            .Select(x => x.GetProperty("wardCode").GetString()));
        var truoc = await CotDiaLyAsync(source);

        Assert.Equal(Loi0105, MaLoi(await XacNhanAsync(review, xa)));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));
        Assert.Equal(truoc, await CotDiaLyAsync(source));

        var soNha = "5 ngo " + Dau();
        var xong = Ok(await XacNhanAsync(review, xa, soNha: soNha));

        var ketQua = xong.GetProperty("resultAddressId").GetGuid();
        Assert.Equal((Normalized, ManualConfirmed, (Guid?)null), await BaCotAsync(review));
        Assert.Equal(soNha, await SoNhaAsync(ketQua));
        Assert.Equal(DaChuanHoa, (await DiaChiAsync(ketQua)).TrangThai);
    }

    // ══ D-470 — `Legacy*` luôn là mã phiên bản 1 ═══════════════════════════════

    [Fact]
    public async Task D470_BR002_ma_chi_co_o_v2_gui_vao_LegacyWardCode_thi_0001_va_mot_dong_InvalidInput()
    {
        var source = Guid.NewGuid();

        Assert.Equal("eCommerce:Address:0001", await ChuanHoaLoiAsync(Than(source, XaMoi())));

        Assert.Equal(InvalidInput, Assert.Single(await SoCaiAsync(source)).Outcome);
        Assert.Equal(1L, await DemSoAsync(source));
    }

    // ══ D-473 — gọi lại sau khi review đã quyết ════════════════════════════════

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task D473_BR010_goi_lai_sau_khi_da_quyet_tra_trang_thai_hien_hanh_khong_ghi(bool xacNhan, bool nguon3Cap)
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = nguon3Cap ? await TaoDiaChiBaCapAsync() : await TaoDiaChiThoAsync();
        var than = Than(source, cu, street: "7 pho " + Dau());
        var h1 = "d473-" + Guid.NewGuid().ToString("N");
        var lan1 = await ChuanHoaOkAsync(than, h1);
        var review = (await SoCaiAsync(source)).Single().Id;
        var quyet = Ok(xacNhan ? await XacNhanAsync(review, MaUngVien(lan1)[0]) : await TuChoiAsync(review));
        var soDong = await DemSoAsync(source);
        var outbox = await MotAsync<long>("select count(*) from qa_outbox_log");

        var h2 = await ChuanHoaOkAsync(than);
        var cungHeader = await ChuanHoaOkAsync(than, h1);

        Assert.Equal(xacNhan ? "Normalized" : "Unresolvable", h2.GetProperty("status").GetString());

        if (xacNhan)
        {
            Assert.Equal(
                quyet.GetProperty("resultAddressId").GetGuid(),
                h2.GetProperty("normalized").GetProperty("addressId").GetGuid());
        }

        Assert.Equal(lan1.ToString(), cungHeader.ToString());
        Assert.Equal(soDong, await DemSoAsync(source));
        Assert.Equal(outbox, await MotAsync<long>("select count(*) from qa_outbox_log"));
    }

    // ══ D-472 — danh mục là dữ liệu host dưới ngữ cảnh tenant ══════════════════

    [Fact]
    public async Task D472_tenant_khac_null_chuan_hoa_tu_dong_va_tao_dia_chi_2_cap_duoc()
    {
        var (cu, moi, _) = await AnhXaTuDongAsync();
        var di = await ha.DiAsync();
        var tenant = Guid.NewGuid();
        var source = Guid.NewGuid();
        AddressNormalizationResult ketQua;
        DiaChiSnapshotDto taoThang;

        using (var pham = di.CreateScope())
        using (pham.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(tenant))
        {
            ketQua = await pham.ServiceProvider.GetRequiredService<IAddressNormalizer>().NormalizeAsync(
                new AddressInput(null, null, null, cu, "1 pho " + Dau(), "qa-d472", "QaSource", source),
                AddressNormalizationMode.CreateReview);

            using var uow = pham.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
                .Begin(requiresNew: true, isTransactional: true);
            taoThang = await pham.ServiceProvider.GetRequiredService<IAddressDirectory>().TaoHoacLayAsync(
                new TaoDiaChiInput { SchemaVersion = 2, TinhCode = "01", XaCode = moi, SoNhaDuong = "2 pho " + Dau() });
            await uow.CompleteAsync();
        }

        Assert.Equal(AddressNormalizationStatus.Normalized, ketQua.Status);
        Assert.Equal("Tinh Moi", ketQua.Normalized!.TenTinh);
        Assert.NotNull(ketQua.Normalized.TenXa);
        Assert.Equal("Tinh Moi", taoThang.TenTinh);
        Assert.NotNull(taoThang.TenXa);

        foreach (var id in new[] { ketQua.Normalized.AddressId, taoThang.AddressId })
        {
            Assert.Equal(tenant, await MotAsync<Guid>("""select "TenantId" from "AddrAddresses" where "Id" = $1""", id));
        }
    }

    // ══ D-483 — trạng thái nguồn và cờ bắt buộc số nhà trên hàng đợi ═══════════

    private static (string? TrangThai, bool CanNhap) CoD483(JsonElement dto)
        => (dto.GetProperty("trangThaiDiaChiNguon").GetString(), dto.GetProperty("canNhapSoNhaDuong").GetBoolean());

    /// <summary>Hai trường `D-483` đúng như chờ, và cờ `true` ⇔ xác nhận không gửi `streetLine` bị `0105`.</summary>
    private async Task<(HttpStatusCode Status, JsonElement Body)> KhangDinhD483Async(
        Guid review, string? trangThai, bool canNhap, string xa)
    {
        var dto = await TrongHangDoiAsync(review);
        Assert.True(dto is not null, $"Review {review} không có trong hàng `Pending`.");
        Assert.Equal((trangThai, canNhap), CoD483(dto!.Value));

        var kq = await XacNhanAsync(review, xa);
        var bi0105 = kq.Status != HttpStatusCode.OK && MaLoi(kq) == Loi0105;
        Assert.True(canNhap == bi0105, $"canNhapSoNhaDuong={canNhap} nhưng HTTP {(int)kq.Status} {kq.Body}");

        return kq;
    }

    [Fact]
    public async Task D483_BR001_nguon_tho_khong_co_so_nha_NameOnlyInput_hoac_khong_chuoi_thi_bat_buoc_nhap()
    {
        var xa = XaMoi();
        await MotAsync<long>(
            $$"""
            with x as (
                update "AddrAdministrativeUnits" set "Name" = 'Phuong Ten Rieng ' || $1
                where "SchemaVersion" = 2 and "Code" = $1 returning 1)
            select count(*) from x
            """,
            xa);
        var theoTen = await TaoDiaChiThoAsync();
        var (reviewTen, kqTen) = await MoReviewAsync(
            Than(theoTen, raw: $"so 5, phuong ten rieng {xa}, tinh moi"), theoTen);
        Assert.Equal("NameOnlyInput", kqTen.GetProperty("reasonCode").GetString());

        // Đầu vào không có chuỗi nào.
        var (cu, _) = await AnhXaMoHoAsync();
        var khongChuoi = await TaoDiaChiThoAsync();
        var (reviewKhong, kqKhong) = await MoReviewAsync(Than(khongChuoi, cu), khongChuoi);
        Assert.Equal(
            "KhongCo",
            (await TrongHangDoiAsync(reviewKhong))!.Value.GetProperty("trangThaiChuoiTuDo").GetString());

        await KhangDinhD483Async(reviewTen, "ChuaChuanHoa", true, xa);
        await KhangDinhD483Async(reviewKhong, "ChuaChuanHoa", true, MaUngVien(kqKhong)[0]);
        Assert.Equal(0L, await DemQuyetDinhAsync(reviewTen) + await DemQuyetDinhAsync(reviewKhong));
    }

    [Fact]
    public async Task D483_BR001_nguon_tho_chuoi_co_StreetLine_thi_khong_bat_buoc_va_xac_nhan_duoc()
    {
        var (source, review, _, _, chon) = await ReviewNguonThoAsync();
        var street = (await TrongHangDoiAsync(review))!.Value.GetProperty("streetLine").GetString();
        Assert.False(string.IsNullOrWhiteSpace(street));

        Ok(await KhangDinhD483Async(review, "ChuaChuanHoa", false, chon));
        Assert.Equal(street, await SoNhaAsync(source));
    }

    [Fact]
    public async Task D483_BR001_nguon_tho_chuoi_da_xoa_thi_bat_buoc_nhap()
    {
        var (_, review, _, _, chon) = await ReviewNguonThoAsync();
        Assert.Equal(1L, await MotAsync<long>(
            """with x as (delete from "AddrNormalizationInputTexts" where "LedgerId" = $1 returning 1) select count(*) from x""",
            review));

        await KhangDinhD483Async(review, "ChuaChuanHoa", true, chon);
        Assert.Equal(0L, await DemQuyetDinhAsync(review));
    }

    [Theory]
    [InlineData("DaChuanHoa")]
    [InlineData("NghiNgo")]
    public async Task D483_BR001_nguon_da_co_ma_khong_co_so_nha_thi_khong_bat_buoc(string trangThai)
    {
        Guid source, review;
        string chon;

        if (trangThai == "DaChuanHoa")
        {
            // Địa chỉ thô được chuẩn hoá tại chỗ bằng lượt khác trong lúc review còn chờ.
            (source, review, _, _, chon) = await ReviewNguonThoAsync();
            var (cuKhac, _, _) = await AnhXaTuDongAsync();
            await ChuanHoaOkAsync(Than(source, cuKhac, street: "3 pho " + Dau()));
            await MotAsync<long>(
                """with x as (delete from "AddrNormalizationInputTexts" where "LedgerId" = $1 returning 1) select count(*) from x""",
                review);
        }
        else
        {
            // Mở review trên địa chỉ đã có mã ⇒ đường chuẩn hoá đánh `NghiNgo`.
            var (cu, _) = await AnhXaMoHoAsync();
            source = await TaoDiaChiBaCapAsync();
            var (moi, kq) = await MoReviewAsync(Than(source, cu), source);
            (review, chon) = (moi, MaUngVien(kq)[0]);
        }

        // Bỏ số nhà sẵn có: chỉ còn vế trạng thái giữ cờ `false`.
        await MotAsync<long>(
            """with x as (update "AddrAddresses" set "SoNhaDuong" = null where "Id" = $1 returning 1) select count(*) from x""",
            source);

        if (trangThai == "NghiNgo")
        {
            Ok(await KhangDinhD483Async(review, trangThai, false, chon));
            return;
        }

        // Hàng `Pending` chỉ liệt kê nguồn thô / `NghiNgo` ⇒ đọc DTO từ phản hồi quyết định.
        Assert.Null(await TrongHangDoiAsync(review));
        Assert.Equal((trangThai, false), CoD483(Ok(await XacNhanAsync(review, chon))));
    }

    [Fact]
    public async Task D483_BR001_khong_doc_duoc_dia_chi_nguon_thi_null_false_va_xac_nhan_0101()
    {
        var (source, review, _, _, chon) = await ReviewNguonThoAsync();
        Assert.Equal(1L, await MotAsync<long>(
            """with x as (delete from "AddrAddresses" where "Id" = $1 returning 1) select count(*) from x""",
            source));

        Assert.Null(await TrongHangDoiAsync(review));
        Assert.Equal("eCommerce:Address:0101", MaLoi(await XacNhanAsync(review, chon)));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));

        // Từ chối không cần địa chỉ nguồn ⇒ phản hồi của nó mang DTO.
        Assert.Equal((null, false), CoD483(Ok(await TuChoiAsync(review))));
    }
}

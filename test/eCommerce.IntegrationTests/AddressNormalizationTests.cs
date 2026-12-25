using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using eCommerce.Address;
using eCommerce.DbMigrator;
using Npgsql;
using Xunit.Abstractions;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Host thật + PostgreSQL 17 + Redis cho `ADDR-003` lát S4. Danh mục giả lập **v1** (3 cấp) và **v2** (2 cấp)
/// được gieo thẳng vào DB; ánh xạ nạp qua HTTP thật.
/// <para>
/// Ba trigger **chỉ có ở DB test**: `qa_outbox_log` chép mọi dòng outbox (relay xoá dòng gốc ngay);
/// `qa_cho_dua` cho hai request đứng chờ nhau ngay trước khi chèn sổ cái; `qa_ep_loi` ném **lúc commit** cho
/// đúng đầu vào được đánh dấu (TC-26).
/// </para>
/// </summary>
public sealed partial class ChuanHoaHostFixture : IAsyncLifetime
{
    public const long KhoaDua = 7001;

    private HostThu? _host;

    public Wp53MoiTruongFixture MoiTruong { get; } = new();

    public string Db { get; private set; } = null!;

    public HttpClient Admin { get; private set; } = null!;

    public HostThu Host => _host!;

    public async Task InitializeAsync()
    {
        await MoiTruong.InitializeAsync();
        Db = await MoiTruong.TaoDbMoiAsync();

        var seed = await MoiTruong.ChayDbMigratorAsync(Db, "Development");
        Assert.True(seed.MaThoat == 0, $"DbMigrator exit {seed.MaThoat}:\n{seed.Stderr}");

        await using (var ketNoi = await MoDbAsync())
        {
            await using var lenh = new NpgsqlCommand(DuLieuGoc, ketNoi);
            await lenh.ExecuteNonQueryAsync();
        }

        _host = await MoiTruong.MoHostAsync(Db);
        Admin = await TaoClientAsync("admin", eCommerceIdentityDataSeedContributor.AdminPassword);
    }

    private const string CotDonVi =
        """("Id","TenantId","SchemaVersion","Level","Code","Name","ParentCode","IsActive","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")""";

    /// <summary>v1: tỉnh `01`, huyện `001`..`060`, xã `00001`..`00300`. v2: tỉnh `01`, xã `20001`..`20300`, `40001` đã đóng.</summary>
    private static readonly string DuLieuGoc =
        $$"""
        delete from "AddrAdministrativeUnits";
        insert into "AddrAdministrativeUnits" {{CotDonVi}}
        select gen_random_uuid(), null, v, l, c, n, p, a, '{}', 's', now(), false
        from (
            select 1 as v, 1 as l, '01' as c, 'Tinh Cu' as n, null::text as p, true as a
            union all select 1, 3, lpad(i::text, 3, '0'), 'Huyen Cu ' || i, '01', true from generate_series(1, 60) i
            union all select 1, 2, lpad(i::text, 5, '0'), 'Xa Cu ' || i, '001', true from generate_series(1, 300) i
            union all select 2, 1, '01', 'Tinh Moi', null, true
            union all select 2, 2, (20000 + i)::text, 'Phuong Moi ' || i, '01', true from generate_series(1, 300) i
            union all select 2, 2, '40001', 'Phuong Da Dong', '01', false
        ) x;

        -- Cờ soát lại mặc định BẬT: tắt ở DB test để handler của Host không tự chạy giữa các ca.
        insert into "AbpSettings" ("Id", "Name", "Value", "ProviderName", "ProviderKey")
        values (gen_random_uuid(), 'Address.Normalization.RenormalizeJob.Enabled', 'false', 'G', null);

        create table qa_outbox_log (id bigserial primary key, event_name text not null, data text not null);
        create function qa_log_outbox() returns trigger language plpgsql as $f$
        begin
            insert into qa_outbox_log(event_name, data) values (new."EventName", convert_from(new."EventData", 'UTF8'));
            return null;
        end $f$;
        create trigger qa_outbox after insert on "AbpEventOutbox" for each row execute function qa_log_outbox();

        create function qa_cho_dua() returns trigger language plpgsql as $f$
        begin
            perform pg_advisory_xact_lock_shared(7001);
            return new;
        end $f$;
        create trigger qa_cho before insert on "AddrNormalizationLedger" for each row execute function qa_cho_dua();

        create table qa_nguon_ep_loi (source_id uuid primary key);
        create function qa_ep_loi() returns trigger language plpgsql as $f$
        declare
            nguon uuid;
        begin
            select source_id into nguon from qa_nguon_ep_loi
            where position(source_id::text in new."IdempotencyKey") > 0;
            if found then
                raise exception 'QA ep loi sau khi ghi so cai, truoc commit, nguon=%', nguon;
            end if;
            return null;
        end $f$;
        create constraint trigger qa_ep_loi after insert on "AddrNormalizationLedger"
            deferrable initially deferred for each row execute function qa_ep_loi();
        """;

    public async Task<NpgsqlConnection> MoDbAsync()
    {
        var ketNoi = new NpgsqlConnection(MoiTruong.ChuoiKetNoi(Db));
        await ketNoi.OpenAsync();
        return ketNoi;
    }

    public async Task<HttpClient> TaoClientAsync(string ten, string matKhau)
    {
        var (status, body) = await _host!.DangNhapAsync(ten, matKhau);
        Assert.True(status == HttpStatusCode.OK, $"/connect/token: HTTP {(int)status} {body}");

        var client = new HttpClient { BaseAddress = _host.DiaChi, Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("access_token").GetString());
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");

        return client;
    }

    public async Task DisposeAsync()
    {
        Admin?.Dispose();
        await DongDiAsync();

        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        await MoiTruong.DisposeAsync();
    }
}

[CollectionDefinition("chuanhoa", DisableParallelization = true)]
public sealed class ChuanHoaCollection : ICollectionFixture<ChuanHoaHostFixture>
{
}

/// <summary>
/// `ADDR-003` lát **S4** — `POST normalize` qua HTTP thật → guard + Redis → `AddressNormalizer` → PostgreSQL 17:
/// `TC-08`, `TC-26`, `TC-29`, `TC-34`, `TC-35`, `TC-36`, `TC-37` (+ BR-01/02/07/08/10/11/12/13/17, `D-464`).
/// <para>
/// Mã HTTP của `eCommerce:Address:xxxx` được map ở lát **S7** ⇒ ở đây khẳng định **mã lỗi** và "không phải 500".
/// Vế `Confirm`/`Review-queue` của `TC-36` ở `AddressReviewTests.cs` (S5); `ToThreeLevel` ở `AddressRenormalizeTests.cs` (S6).
/// </para>
/// </summary>
[Collection("chuanhoa")]
public partial class AddressNormalizationTests(ChuanHoaHostFixture ha, ITestOutputHelper log)
{
    private const string DuongChuanHoa = "/api/app/address-normalization/normalize";

    private static int _maCu;
    private static int _maMoi = 20_000;
    private static int _maHuyen = 1;

    /// <summary>Mã xã cũ chưa dùng ⇒ các ca không đụng nhóm ánh xạ của nhau.</summary>
    private static string XaCu() => Interlocked.Increment(ref _maCu).ToString("D5");

    private static string XaMoi() => Interlocked.Increment(ref _maMoi).ToString("D5");

    private static string HuyenCu() => Interlocked.Increment(ref _maHuyen).ToString("D3");

    private static string Dau() => "QAMARK" + Guid.NewGuid().ToString("N")[..12];

    // ── Ánh xạ ─────────────────────────────────────────────────────────────────

    private static string DongCsv(string tu, string den, string loai = "Exact", int tuCap = 2, int denCap = 2)
        => $"1,2,{tuCap},{tu},{denCap},{den},{loai},{(loai == "Partial" ? "mot phan" : "")},NQ-GIA-LAP";

    private async Task<Guid> NapAsync(params string[] dong)
    {
        var noiDung = Encoding.UTF8.GetBytes(
            string.Join('\n', dong.Prepend(
                "FromSchemaVersion,ToSchemaVersion,FromLevel,FromCode,ToLevel,ToCode,MappingKind,CoverageNote,LegalBasis"))
            + "\n");
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync(
            "/api/app/address-normalization/import-unit-mappings",
            new
            {
                sourceName = "FIXTURE-QA-S4",
                legalBasis = "NQ-GIA-LAP",
                effectiveFrom = "2025-07-01",
                fileSha256 = Convert.ToHexString(SHA256.HashData(noiDung)).ToLowerInvariant(),
                contentBase64 = Convert.ToBase64String(noiDung)
            }));

        Assert.True(status == HttpStatusCode.OK, $"Nạp: HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        return body.GetProperty("id").GetGuid();
    }

    /// <summary>Một mã xã cũ → đúng một xã mới (đường tự động).</summary>
    private async Task<(string Cu, string Moi, Guid Lo)> AnhXaTuDongAsync()
    {
        string cu = XaCu(), moi = XaMoi();
        return (cu, moi, await NapAsync(DongCsv(cu, moi)));
    }

    /// <summary>Một mã xã cũ → hai xã mới `Partial` (đường cần người xác nhận).</summary>
    private async Task<(string Cu, Guid Lo)> AnhXaMoHoAsync()
    {
        var cu = XaCu();
        return (cu, await NapAsync(DongCsv(cu, XaMoi(), "Partial"), DongCsv(cu, XaMoi(), "Partial")));
    }

    // ── HTTP ───────────────────────────────────────────────────────────────────

    private static async Task<(HttpStatusCode Status, JsonElement Body)> DocAsync(HttpResponseMessage phanHoi)
    {
        using (phanHoi)
        {
            var chuoi = await phanHoi.Content.ReadAsStringAsync();

            return (phanHoi.StatusCode,
                chuoi.Length == 0 || chuoi[0] is not ('{' or '[')
                    ? default
                    : JsonDocument.Parse(chuoi).RootElement.Clone());
        }
    }

    private static object Than(
        Guid source, string? xa = null, string? raw = null, string? street = null, string? tinh = null,
        string? huyen = null)
        => new
        {
            rawText = raw,
            legacyProvinceCode = tinh,
            legacyDistrictCode = huyen,
            legacyWardCode = xa,
            streetLine = street,
            sourceEntityType = "QaSource",
            sourceEntityId = source
        };

    private async Task<(HttpStatusCode Status, JsonElement Body)> ChuanHoaAsync(
        object than, string? header = "", HttpClient? client = null)
    {
        using var yeuCau = new HttpRequestMessage(HttpMethod.Post, DuongChuanHoa)
        {
            Content = JsonContent.Create(than)
        };

        if (header is not null)
        {
            yeuCau.Headers.Add("Idempotency-Key", header.Length == 0 ? "qa-" + Guid.NewGuid().ToString("N") : header);
        }

        return await DocAsync(await (client ?? ha.Admin).SendAsync(yeuCau));
    }

    private async Task<JsonElement> ChuanHoaOkAsync(object than, string header = "")
    {
        var (status, body) = await ChuanHoaAsync(than, header);

        Assert.True(status == HttpStatusCode.OK, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        return body;
    }

    private async Task<string> ChuanHoaLoiAsync(object than, string header = "")
    {
        var (status, body) = await ChuanHoaAsync(than, header);

        Assert.True((int)status is >= 400 and < 500, $"Chờ lỗi 4xx, nhận HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        return body.GetProperty("error").GetProperty("code").GetString()!;
    }

    private async Task<JsonElement> TaoDiaChiAsync(object than)
    {
        var (status, body) = await DocAsync(
            await ha.Admin.PostAsJsonAsync("/api/app/address/tao-hoac-lay-dia-chi", than));

        Assert.True(status == HttpStatusCode.OK, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        return body;
    }

    private async Task<Guid> TaoDiaChiThoAsync(string? chu = null)
        => (await TaoDiaChiAsync(new { diaChiDayDuTho = chu ?? "dia chi tho " + Dau() }))
            .GetProperty("addressId").GetGuid();

    private async Task<Guid> TaoDiaChiBaCapAsync()
        => (await TaoDiaChiAsync(
                new { schemaVersion = 1, tinhCode = "01", huyenCode = "001", xaCode = "00300", soNhaDuong = Dau() }))
            .GetProperty("addressId").GetGuid();

    // ── Đọc thẳng DB ───────────────────────────────────────────────────────────

    private async Task<T> MotAsync<T>(string sql, params object[] thamSo)
    {
        await using var ketNoi = await ha.MoDbAsync();
        await using var lenh = new NpgsqlCommand(sql, ketNoi);

        foreach (var x in thamSo)
        {
            lenh.Parameters.AddWithValue(x);
        }

        return (T)(await lenh.ExecuteScalarAsync())!;
    }

    private sealed record DongSo(
        Guid Id, int Outcome, int? ReasonCode, Guid SourceEntityId, Guid? ResultAddressId, Guid? MappingImportId,
        bool HasFreeText, string? InputHash, string Key, int Method);

    /// <summary>Dòng sổ cái của một đầu vào — khoá server luôn chứa `sourceEntityId` **của request**.</summary>
    private async Task<List<DongSo>> SoCaiAsync(Guid source)
    {
        await using var ketNoi = await ha.MoDbAsync();
        await using var lenh = new NpgsqlCommand(
            """
            select "Id", "Outcome"::int, "ReasonCode"::int, "SourceEntityId", "ResultAddressId", "MappingImportId",
                   "HasFreeText", "InputHash"::text, "IdempotencyKey", "Method"::int
            from "AddrNormalizationLedger" where position($1 in "IdempotencyKey") > 0 order by "OccurredAtUtc"
            """,
            ketNoi);
        lenh.Parameters.AddWithValue(source.ToString());
        await using var doc = await lenh.ExecuteReaderAsync();

        var ra = new List<DongSo>();

        while (await doc.ReadAsync())
        {
            ra.Add(new DongSo(
                doc.GetGuid(0), doc.GetInt32(1), doc.IsDBNull(2) ? null : doc.GetInt32(2), doc.GetGuid(3),
                doc.IsDBNull(4) ? null : doc.GetGuid(4), doc.IsDBNull(5) ? null : doc.GetGuid(5), doc.GetBoolean(6),
                doc.IsDBNull(7) ? null : doc.GetString(7), doc.GetString(8), doc.GetInt32(9)));
        }

        return ra;
    }

    private Task<long> DemEtoAsync(string loai, Guid chua)
        => MotAsync<long>(
            "select count(*) from qa_outbox_log where event_name like '%' || $1 and position($2 in lower(data)) > 0",
            loai, chua.ToString());

    private async Task<(int TrangThai, int SchemaVersion, string? XaCode, string DiaChiDayDu)> DiaChiAsync(Guid id)
    {
        await using var ketNoi = await ha.MoDbAsync();
        await using var lenh = new NpgsqlCommand(
            """select "TrangThai"::int, "SchemaVersion"::int, "XaCode", "DiaChiDayDu" from "AddrAddresses" where "Id" = $1""",
            ketNoi);
        lenh.Parameters.AddWithValue(id);
        await using var doc = await lenh.ExecuteReaderAsync();
        Assert.True(await doc.ReadAsync(), $"Không có địa chỉ {id}.");

        return (doc.GetInt32(0), doc.GetInt32(1), doc.IsDBNull(2) ? null : doc.GetString(2), doc.GetString(3));
    }

    private Task<long> DemDiaChiChuaAsync(string dau)
        => MotAsync<long>("""select count(*) from "AddrAddresses" where position($1 in "DiaChiDayDu") > 0""", dau);

    private const int ChuaChuanHoa = 0;
    private const int DaChuanHoa = 1;
    private const int NghiNgo = 3;
    private const int Normalized = 0;
    private const int NeedsReview = 1;
    private const int InvalidInput = 2;

    // ══ Đường tự động — 200 (BR-01, BR-02, BR-12; K-06) ════════════════════════

    [Fact]
    public async Task Tu_dong_nguon_tho_chuan_hoa_tai_cho_mot_dong_so_va_mot_ETO()
    {
        var (cu, moi, lo) = await AnhXaTuDongAsync();
        var nguon = await TaoDiaChiThoAsync();

        var kq = await ChuanHoaOkAsync(Than(nguon, cu, street: "12 pho " + Dau()));

        Assert.Equal("Normalized", kq.GetProperty("status").GetString());
        Assert.Equal(lo, kq.GetProperty("mappingImportId").GetGuid());
        Assert.Equal(nguon, kq.GetProperty("normalized").GetProperty("addressId").GetGuid());
        var diaChi = await DiaChiAsync(nguon);
        Assert.Equal((DaChuanHoa, 2, moi), (diaChi.TrangThai, diaChi.SchemaVersion, diaChi.XaCode));
        var dong = Assert.Single(await SoCaiAsync(nguon));
        Assert.Equal((Normalized, (Guid?)nguon, (Guid?)lo, true), (dong.Outcome, dong.ResultAddressId, dong.MappingImportId, dong.HasFreeText));
        Assert.Equal(1, await DemEtoAsync("AddressNormalizedEto", dong.Id));

        // BR-02: không dòng sổ nào có mã mà thiếu phiên bản.
        Assert.Equal(0L, await MotAsync<long>(
            """
            select count(*) from "AddrNormalizationLedger"
            where (coalesce("FromProvinceCode", "FromDistrictCode", "FromWardCode") is not null and "FromSchemaVersion" is null)
               or (coalesce("ToProvinceCode", "ToWardCode") is not null and "ToSchemaVersion" is null)
            """));
    }

    [Fact]
    public async Task TC25_BR001_nguon_3_cap_da_chuan_hoa_thi_tao_ban_moi_ban_cu_nguyen_ven()
    {
        var (cu, moi, _) = await AnhXaTuDongAsync();
        var nguon = await TaoDiaChiBaCapAsync();
        var truoc = await DiaChiAsync(nguon);

        var kq = await ChuanHoaOkAsync(Than(nguon, cu, street: Dau()));

        var ketQua = kq.GetProperty("normalized").GetProperty("addressId").GetGuid();
        Assert.NotEqual(nguon, ketQua);
        Assert.Equal(truoc, await DiaChiAsync(nguon));
        var banMoi = await DiaChiAsync(ketQua);
        Assert.Equal((DaChuanHoa, 2, moi), (banMoi.TrangThai, banMoi.SchemaVersion, banMoi.XaCode));
        Assert.Equal((Guid?)ketQua, Assert.Single(await SoCaiAsync(nguon)).ResultAddressId);
    }

    [Fact]
    public async Task Nguon_tho_ma_noi_dung_2_cap_da_co_thi_tra_ban_do_va_ban_tho_giu_ChuaChuanHoa()
    {
        var (cu, moi, _) = await AnhXaTuDongAsync();
        var street = "7 pho " + Dau();
        var daCo = (await TaoDiaChiAsync(new { schemaVersion = 2, tinhCode = "01", xaCode = moi, soNhaDuong = street }))
            .GetProperty("addressId").GetGuid();
        var nguon = await TaoDiaChiThoAsync();

        var kq = await ChuanHoaOkAsync(Than(nguon, cu, street: street));

        Assert.Equal(daCo, kq.GetProperty("normalized").GetProperty("addressId").GetGuid());
        Assert.Equal(ChuaChuanHoa, (await DiaChiAsync(nguon)).TrangThai);
        Assert.Equal((Guid?)daCo, Assert.Single(await SoCaiAsync(nguon)).ResultAddressId);
        Assert.Equal(1L, await DemDiaChiChuaAsync(street));
    }

    [Fact]
    public async Task BR006_D464_chi_co_ma_tinh_anh_xa_cap_tinh_thi_NeedsReview_NoMapping_Level_1()
    {
        // Mã tỉnh cũ chỉ có một (`01`) ⇒ ca này là ca duy nhất nạp ánh xạ cấp tỉnh.
        var lo = await NapAsync(DongCsv("01", "01", tuCap: 1, denCap: 1));
        var nguon = await TaoDiaChiThoAsync();

        var kq = await ChuanHoaOkAsync(Than(nguon, tinh: "01"));

        Assert.Equal(("NeedsReview", "NoMapping"), (kq.GetProperty("status").GetString(), kq.GetProperty("reasonCode").GetString()));
        Assert.Equal(lo, kq.GetProperty("mappingImportId").GetGuid());
        var uv = Assert.Single(kq.GetProperty("candidates").EnumerateArray().ToList());
        Assert.Equal(1, uv.GetProperty("level").GetInt32());
        Assert.Equal(JsonValueKind.Null, uv.GetProperty("wardCode").ValueKind);
    }

    [Fact]
    public async Task BR006_D464_xa_chua_co_anh_xa_thi_lui_cap_huyen_va_khong_tu_dong()
    {
        var huyen = HuyenCu();
        var moi = XaMoi();
        var lo = await NapAsync(DongCsv(huyen, moi, tuCap: 3));
        var nguon = await TaoDiaChiThoAsync();

        var kq = await ChuanHoaOkAsync(Than(nguon, XaCu(), huyen: huyen));

        Assert.Equal(("NeedsReview", "NoMapping"), (kq.GetProperty("status").GetString(), kq.GetProperty("reasonCode").GetString()));
        Assert.Equal(lo, kq.GetProperty("mappingImportId").GetGuid());
        Assert.Equal(moi, Assert.Single(kq.GetProperty("candidates").EnumerateArray().ToList()).GetProperty("wardCode").GetString());
        Assert.Equal(ChuaChuanHoa, (await DiaChiAsync(nguon)).TrangThai);
    }

    // ══ TC-08 — `NeedsReview` luôn có địa chỉ trong hàng đợi + đúng 1 dòng (BR-07, BR-10) ══

    [Fact]
    public async Task TC08_BR007_gui_lai_mot_dong_nguon_tho_va_nguon_co_ma_deu_vao_hang_doi_NghiNgo_khong_mo_lai()
    {
        var (cu, lo) = await AnhXaMoHoAsync();
        var tho = await TaoDiaChiThoAsync();
        var coMa = await TaoDiaChiBaCapAsync();
        var hang = new[] { tho, coMa };

        foreach (var nguon in hang)
        {
            var header = "tc08-" + nguon;
            var lan1 = await ChuanHoaOkAsync(Than(nguon, cu), header);
            var lan2 = await ChuanHoaOkAsync(Than(nguon, cu), header);

            Assert.Equal("NeedsReview", lan1.GetProperty("status").GetString());
            Assert.Equal(lan1.ToString(), lan2.ToString());
            var dong = Assert.Single(await SoCaiAsync(nguon));
            Assert.Equal((NeedsReview, nguon, (Guid?)lo), (dong.Outcome, dong.SourceEntityId, dong.MappingImportId));
            Assert.Equal(1, await DemEtoAsync("AddressNormalizationFailedEto", dong.Id));
        }

        Assert.Equal(ChuaChuanHoa, (await DiaChiAsync(tho)).TrangThai);
        Assert.Equal(NghiNgo, (await DiaChiAsync(coMa)).TrangThai);

        var (status, hangDoi) = await DocAsync(await ha.Admin.GetAsync("/api/app/address/hang-doi-chuan-hoa?toiDa=500"));
        Assert.True(status == HttpStatusCode.OK, $"HTTP {(int)status} {hangDoi}");
        Assert.All(hang, id => Assert.Contains(id.ToString(), hangDoi.ToString()));

        // Nguồn đã `NghiNgo` gặp ca mơ hồ lần hai (đầu vào khác ⇒ khoá khác): không `0103`, không dòng mới.
        var lai = await ChuanHoaOkAsync(Than(coMa, cu, street: Dau()));

        Assert.Equal("NeedsReview", lai.GetProperty("status").GetString());
        Assert.Equal(NghiNgo, (await DiaChiAsync(coMa)).TrangThai);
        Assert.Equal(1L, await MotAsync<long>(
            """select count(*) from "AddrNormalizationLedger" where "SourceEntityId" = $1 and "Outcome" = 1""", coMa));
    }

    // ══ TC-26 — địa chỉ + sổ cái + outbox cùng một transaction (BR-12) ═════════

    [Theory]
    [InlineData(true)]    // đường tự động
    [InlineData(false)]   // đường cần xác nhận
    public async Task TC26_BR012_loi_sau_khi_ghi_so_cai_truoc_commit_thi_khong_con_gi(bool tuDong)
    {
        var cu = tuDong ? (await AnhXaTuDongAsync()).Cu : (await AnhXaMoHoAsync()).Cu;
        var source = Guid.NewGuid();
        var dau = Dau();
        var than = Than(source, cu, raw: "tho " + dau, street: dau);
        var header = "tc26-" + source;
        var diaChiTruoc = await MotAsync<long>("""select count(*) from "AddrAddresses" """);
        var outboxTruoc = await MotAsync<long>("select count(*) from qa_outbox_log");
        await MotAsync<Guid>("insert into qa_nguon_ep_loi values ($1) returning source_id", source);

        var (status, body) = await ChuanHoaAsync(than, header);

        Assert.True(status == HttpStatusCode.InternalServerError, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");

        // D-673: log Host tới qua ống stdout bất đồng bộ, có thể muộn hơn phản hồi 500 ⇒ chờ đúng dòng của ca này
        // (kèm `source`, vì log dùng chung cả lớp). Chuỗi mong đợi cố ý viết tách khỏi trigger.
        var dongMongDoi = $"QA ep loi sau khi ghi so cai, truoc commit, nguon={source}";
        var dongHo = System.Diagnostics.Stopwatch.StartNew();
        var log = ha.Host.ToanBo();

        while (!log.Contains(dongMongDoi, StringComparison.Ordinal) && dongHo.Elapsed < TimeSpan.FromSeconds(30))
        {
            await Task.Delay(150);
            log = ha.Host.ToanBo();
        }

        if (!log.Contains(dongMongDoi, StringComparison.Ordinal))
        {
            Assert.Fail($"Log Host không có \"{dongMongDoi}\" sau {dongHo.Elapsed.TotalSeconds:F1} s.\n"
                + $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        }

        Assert.Contains(dongMongDoi, log);
        Assert.Empty(await SoCaiAsync(source));
        Assert.Equal(diaChiTruoc, await MotAsync<long>("""select count(*) from "AddrAddresses" """));
        Assert.Equal(0L, await DemDiaChiChuaAsync(dau));
        Assert.Equal(0L, await MotAsync<long>(
            """select count(*) from "AddrNormalizationInputTexts" where "StreetLine" = $1""", dau));
        Assert.Equal(outboxTruoc, await MotAsync<long>("select count(*) from qa_outbox_log"));

        // Đối chứng: bỏ lỗi ép ⇒ cùng header + cùng thân chạy được và để lại đủ cả ba.
        await MotAsync<Guid>("delete from qa_nguon_ep_loi where source_id = $1 returning source_id", source);
        await ChuanHoaOkAsync(than, header);

        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.Equal(1L, await DemDiaChiChuaAsync(dau));
        Assert.Equal(1, await DemEtoAsync(tuDong ? "AddressNormalizedEto" : "AddressNormalizationFailedEto", dong.Id));
    }

    // ══ TC-29 — khoá sổ cái do server dựng từ nội dung (BR-10) ═════════════════

    /// <summary>So kết quả; `normalizedAtUtc` lượt đầu mang 100 ns, đọc lại từ DB là micro giây.</summary>
    private static void CungKetQua(JsonElement a, JsonElement b)
    {
        static (string Json, long? Micro) Tach(JsonElement e)
        {
            var goc = JsonNode.Parse(e.GetRawText())!.AsObject();
            long? micro = null;

            if (goc["normalized"] is JsonObject n && n["normalizedAtUtc"] is { } luc)
            {
                micro = DateTimeOffset.Parse(luc.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture)
                    .UtcTicks / 10;
                n.Remove("normalizedAtUtc");
            }

            return (goc.ToJsonString(), micro);
        }

        var (x, y) = (Tach(a), Tach(b));
        Assert.Equal(x.Json, y.Json);
        Assert.Equal(x.Micro is null, y.Micro is null);

        if (x.Micro is { } m)
        {
            Assert.InRange(y.Micro!.Value, m - 1, m + 1);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC29_BR010_hai_header_khac_nhau_tuan_tu_chi_mot_dong_so(bool tuDong)
    {
        var cu = tuDong ? (await AnhXaTuDongAsync()).Cu : (await AnhXaMoHoAsync()).Cu;
        var source = Guid.NewGuid();
        var than = Than(source, cu, street: Dau());

        var lan1 = await ChuanHoaOkAsync(than);
        var outbox = await MotAsync<long>("select count(*) from qa_outbox_log");
        var diaChi = await MotAsync<long>("""select count(*) from "AddrAddresses" """);
        var lan2 = await ChuanHoaOkAsync(than);

        CungKetQua(lan1, lan2);
        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.Equal(
            AddressNormalizationKeys.Normalize(null, source, dong.InputHash!), dong.Key);
        Assert.Equal(outbox, await MotAsync<long>("select count(*) from qa_outbox_log"));
        Assert.Equal(diaChi, await MotAsync<long>("""select count(*) from "AddrAddresses" """));
    }

    /// <summary>
    /// Giữ khoá tư vấn ⇒ lượt thắng đứng ở `INSERT` sổ cái, lượt kia đứng ở sổ cái hoặc ở dòng địa chỉ của lượt
    /// thắng; chỉ nhả khi **cả hai** đã chờ ⇒ cuộc đua chắc chắn xảy ra.
    /// </summary>
    private async Task<((HttpStatusCode Status, JsonElement Body) A, (HttpStatusCode Status, JsonElement Body) B)>
        DuaAsync(object than)
    {
        await using var giu = await ha.MoDbAsync();
        await using (var khoa = new NpgsqlCommand($"select pg_advisory_lock({ChuanHoaHostFixture.KhoaDua})", giu))
        {
            await khoa.ExecuteNonQueryAsync();
        }

        var a = ChuanHoaAsync(than);
        var b = ChuanHoaAsync(than);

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
                Assert.True(DateTime.UtcNow < han, "Không đủ hai request bị chặn sau 30 giây:\n" + ha.Host.Duoi());
                await Task.Delay(100);
            }
        }
        finally
        {
            await using var nha = new NpgsqlCommand($"select pg_advisory_unlock({ChuanHoaHostFixture.KhoaDua})", giu);
            await nha.ExecuteNonQueryAsync();
        }

        return (await a, await b);
    }

    [Theory]
    [InlineData(false, false)]   // đua unique sổ cái (cùng nguồn thô sẵn có)
    [InlineData(false, true)]    // đua cập nhật cùng địa chỉ thô (concurrency)
    [InlineData(true, false)]    // chưa có địa chỉ: đua INSERT địa chỉ rồi unique sổ cái
    [InlineData(true, true)]
    public async Task TC29_BR010_hai_request_dong_thoi_ca_hai_200_cung_ket_qua_mot_dong_so(bool chuaCoNguon, bool tuDong)
    {
        var cu = tuDong ? (await AnhXaTuDongAsync()).Cu : (await AnhXaMoHoAsync()).Cu;
        var dau = Dau();
        var source = chuaCoNguon ? Guid.NewGuid() : await TaoDiaChiThoAsync();

        var (a, b) = await DuaAsync(Than(source, cu, raw: "tho " + dau, street: dau));

        Assert.True(
            (a.Status, b.Status) == (HttpStatusCode.OK, HttpStatusCode.OK),
            $"HTTP {(int)a.Status} {a.Body} | HTTP {(int)b.Status} {b.Body}\n{ha.Host.Duoi()}");
        CungKetQua(a.Body, b.Body);
        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.Equal(1, await DemEtoAsync(tuDong ? "AddressNormalizedEto" : "AddressNormalizationFailedEto", dong.Id));
        Assert.Equal(1L, await MotAsync<long>(
            """select count(*) from "AddrNormalizationInputTexts" where "StreetLine" = $1""", dau));
    }

    // ══ TC-34 — HTTP luôn `CreateReview` + 401/403 (BR-07, BR-10, BR-13) ═══════

    [Fact]
    public async Task TC34_BR007_PartialMapping_qua_HTTP_la_200_NeedsReview_du_body_co_mode_Strict()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = Guid.NewGuid();

        var kq = await ChuanHoaOkAsync(new
        {
            mode = "Strict",
            legacyWardCode = cu,
            sourceEntityType = "QaSource",
            sourceEntityId = source
        });

        Assert.Equal(("NeedsReview", "PartialMapping"),
            (kq.GetProperty("status").GetString(), kq.GetProperty("reasonCode").GetString()));
        Assert.Equal(2, kq.GetProperty("candidates").GetArrayLength());
        Assert.Single(await SoCaiAsync(source));
    }

    [Fact]
    public async Task TC34_BR010_cung_header_khac_noi_dung_va_thieu_header_deu_NEM_khong_ghi()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        Guid source = Guid.NewGuid(), khac = Guid.NewGuid();
        var header = "tc34-" + source;
        await ChuanHoaOkAsync(Than(source, cu), header);

        var maXungDot = await ChuanHoaLoiAsync(Than(khac, cu), header);
        var (status, body) = await ChuanHoaAsync(Than(khac, cu), header: null);

        Assert.StartsWith("eCommerce:Messaging:", maXungDot);
        Assert.True((int)status is >= 400 and < 500, $"Thiếu header: HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        Assert.Empty(await SoCaiAsync(khac));
    }

    [Fact]
    public async Task TC34_BR013_khong_token_401_thieu_quyen_403_va_0_dong()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var ten = "qa_khongquyen_" + Guid.NewGuid().ToString("N")[..8];
        await MotAsync<string>(
            """
            insert into "AbpUsers"
            select (jsonb_populate_record(null::"AbpUsers", to_jsonb(u) || jsonb_build_object(
                        'Id', gen_random_uuid(),
                        'UserName', $1, 'NormalizedUserName', upper($1),
                        'Email', $1 || '@thu.invalid', 'NormalizedEmail', upper($1 || '@thu.invalid')))).*
            from "AbpUsers" u
            where u."NormalizedUserName" = 'ADMIN'
            returning "UserName"
            """,
            ten);
        using var khongQuyen = await ha.TaoClientAsync(ten, eCommerceIdentityDataSeedContributor.AdminPassword);
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var source = Guid.NewGuid();

        var (s401, _) = await ChuanHoaAsync(Than(source, cu), client: anDanh);
        var (s403, _) = await ChuanHoaAsync(Than(source, cu), client: khongQuyen);

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden), (s401, s403));
        Assert.Empty(await SoCaiAsync(source));
    }

    // ══ TC-35 — một cửa ghi, không sinh route (BR-13, BR-11; D-99) ═════════════

    [Fact]
    public async Task TC35_BR013_ChuanHoaLai_qua_HTTP_mot_ETO_lan_hai_0102_va_khong_co_route_cong_noi_bo()
    {
        var moi = XaMoi();
        var nguon = await TaoDiaChiThoAsync();
        var etoTruoc = await DemEtoAsync("AddressChangedEto", nguon);
        var duong = $"/api/app/address/chuan-hoa-lai/{nguon}";
        var than = new { schemaVersion = 2, tinhCode = "01", xaCode = moi };

        var (s1, b1) = await DocAsync(await ha.Admin.PostAsJsonAsync(duong, than));
        var (s2, b2) = await DocAsync(await ha.Admin.PostAsJsonAsync(duong, than));

        Assert.True(s1 == HttpStatusCode.OK, $"HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");
        Assert.Equal("eCommerce:Address:0102", b2.GetProperty("error").GetProperty("code").GetString());
        Assert.NotEqual(HttpStatusCode.OK, s2);
        Assert.Equal(DaChuanHoa, (await DiaChiAsync(nguon)).TrangThai);
        Assert.Equal(etoTruoc + 1, await DemEtoAsync("AddressChangedEto", nguon));

        var (s3, swagger) = await DocAsync(await ha.Admin.GetAsync("/swagger/v1/swagger.json"));
        Assert.Equal(HttpStatusCode.OK, s3);
        var route = swagger.GetProperty("paths").EnumerateObject().Select(x => x.Name).ToList();
        Assert.Contains(DuongChuanHoa, route);
        Assert.DoesNotContain(route, r => r.Contains("apply-normalization", StringComparison.OrdinalIgnoreCase)
            || r.Contains("gan-ket-qua", StringComparison.OrdinalIgnoreCase)
            || r.Contains("address-directory", StringComparison.OrdinalIgnoreCase));
    }

    // ══ TC-36 — chuỗi tự do chỉ ở bảng riêng xoá được (BR-17, BR-08) ═══════════

    [Fact]
    public async Task TC36_BR017_chuoi_tu_do_chi_o_bang_rieng_va_xoa_khong_lam_hong_doc_lai()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = Guid.NewGuid();
        string dauRaw = Dau(), dauStreet = Dau();
        var than = Than(source, cu, raw: "tho " + dauRaw, street: "so " + dauStreet);

        var lan1 = await ChuanHoaOkAsync(than);

        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.True(dong.HasFreeText);
        Assert.Equal(1L, await MotAsync<long>(
            """select count(*) from "AddrNormalizationInputTexts" where "LedgerId" = $1 and "RawText" = $2 and "StreetLine" = $3""",
            dong.Id, "tho " + dauRaw, "so " + dauStreet));

        foreach (var dau in new[] { dauRaw, dauStreet })
        {
            Assert.Equal(0L, await MotAsync<long>(
                """
                select count(*) from "AddrNormalizationLedger" l
                where position($1 in (to_jsonb(l) - 'Note')::text) > 0
                """,
                dau));
            Assert.Equal(0L, await MotAsync<long>(
                "select count(*) from qa_outbox_log where position($1 in data) > 0", dau));
            Assert.DoesNotContain(dau, ha.Host.ToanBo());
        }

        // Khoá cấp 1 của `InputSnapshot` đúng danh sách cố định.
        Assert.Equal(
            "LegacyDistrictCode,LegacyDistrictName,LegacyProvinceCode,LegacyProvinceName,LegacyWardCode,LegacyWardName",
            await MotAsync<string>(
                """
                select string_agg(k, ',' order by k collate "C")
                from "AddrNormalizationLedger" l, jsonb_object_keys(l."InputSnapshot"::jsonb) k where l."Id" = $1
                """,
                dong.Id));

        // Một dòng sổ chỉ có một bản ghi chuỗi.
        var trung = await Assert.ThrowsAsync<PostgresException>(() => MotAsync<Guid>(
            """
            insert into "AddrNormalizationInputTexts" ("Id","TenantId","LedgerId","RawText","StreetLine","CreatedAtUtc")
            values (gen_random_uuid(), null, $1, 'x', null, now()) returning "Id"
            """,
            dong.Id));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, trung.SqlState);

        // Quan sát (không phải khẳng định của TC-36): chuỗi có lọt sang bảng khác ngoài bảng riêng không.
        log.WriteLine("audit-log rows chua rawText: " + await MotAsync<long>(
            """select count(*) from "AbpAuditLogActions" where position($1 in "Parameters") > 0""", dauRaw));

        Assert.Equal(1L, await MotAsync<long>(
            """with x as (delete from "AddrNormalizationInputTexts" where "LedgerId" = $1 returning 1) select count(*) from x""",
            dong.Id));
        var soCai = await MotAsync<string>(
            """select to_jsonb(l)::text from "AddrNormalizationLedger" l where "Id" = $1""", dong.Id);

        var lan2 = await ChuanHoaOkAsync(than);

        Assert.Equal(lan1.ToString(), lan2.ToString());
        Assert.Equal(soCai, await MotAsync<string>(
            """select to_jsonb(l)::text from "AddrNormalizationLedger" l where "Id" = $1""", dong.Id));
        Assert.Single(await SoCaiAsync(source));
    }

    [Fact]
    public async Task TC36_BR017_chuoi_rong_cung_hash_voi_null_va_khong_co_ban_ghi_chuoi()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = await TaoDiaChiThoAsync();

        await ChuanHoaOkAsync(Than(source, cu, raw: "  ", street: ""));
        await ChuanHoaOkAsync(Than(source, cu));

        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.False(dong.HasFreeText);
        Assert.Equal(AddressInputNormalizer.TinhInputHash(null, null, cu, null, null), dong.InputHash);
        Assert.Equal(0L, await MotAsync<long>(
            """select count(*) from "AddrNormalizationInputTexts" where "LedgerId" = $1""", dong.Id));
    }

    // ══ TC-37 — gửi lại đầu vào sai không nổ unique (BR-10) ════════════════════

    [Theory]
    [InlineData("ABCDE", "eCommerce:Address:0002")]
    [InlineData("99999", "eCommerce:Address:0001")]
    public async Task TC37_BR010_dau_vao_sai_gui_lai_cung_ma_loi_va_dung_mot_dong_InvalidInput(string ma, string maLoi)
    {
        var source = Guid.NewGuid();
        var than = Than(source, ma);
        var header = "tc37-" + source;

        var loi = new[]
        {
            await ChuanHoaLoiAsync(than, header),
            await ChuanHoaLoiAsync(than, header),
            await ChuanHoaLoiAsync(than)
        };

        Assert.All(loi, x => Assert.Equal(maLoi, x));
        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.Equal(InvalidInput, dong.Outcome);
        Assert.Equal(AddressNormalizationKeys.NormalizeInvalid(null, source, dong.InputHash!), dong.Key);
        Assert.Equal(1, await DemEtoAsync("AddressNormalizationFailedEto", dong.Id));
    }

    [Fact]
    public async Task TC37_BR010_hai_request_sai_dong_thoi_deu_0002_mot_dong_khong_500()
    {
        var source = Guid.NewGuid();

        var (a, b) = await DuaAsync(Than(source, "ABCDE"));

        foreach (var (status, body) in new[] { a, b })
        {
            Assert.True((int)status is >= 400 and < 500, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
            Assert.Equal("eCommerce:Address:0002", body.GetProperty("error").GetProperty("code").GetString());
        }

        var dong = Assert.Single(await SoCaiAsync(source));
        Assert.Equal(1, await DemEtoAsync("AddressNormalizationFailedEto", dong.Id));
    }
}

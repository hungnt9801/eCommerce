using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eCommerce.Address;
using eCommerce.DbMigrator;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Một Host thật + DB seed bằng `DbMigrator` thật (PostgreSQL 17 + Redis container) cho các ca nạp ánh xạ.
/// Dùng lại hạ tầng tiến trình của `WP-53`; đăng nhập `admin` một lần.
/// </summary>
public sealed class AnhXaHostFixture : IAsyncLifetime
{
    private HostThu? _host;

    public Wp53MoiTruongFixture MoiTruong { get; } = new();

    public string Db { get; private set; } = null!;

    /// <summary>Client mang token `admin` (host).</summary>
    public HttpClient Admin { get; private set; } = null!;

    public Uri DiaChi { get; private set; } = null!;

    public HostThu Host => _host!;

    public async Task InitializeAsync()
    {
        await MoiTruong.InitializeAsync();
        Db = await MoiTruong.TaoDbMoiAsync();

        var seed = await MoiTruong.ChayDbMigratorAsync(Db, "Development");
        Assert.True(seed.MaThoat == 0, $"DbMigrator exit {seed.MaThoat}:\n{seed.Stderr}");
        await GieoDanhMucAsync();

        _host = await MoiTruong.MoHostAsync(Db);
        DiaChi = _host.DiaChi;
        Admin = await TaoClientAsync("admin", eCommerceIdentityDataSeedContributor.AdminPassword);
    }

    /// <summary>Xã đích đang đóng trong danh mục giả lập.</summary>
    public const string XaDaDong = "40001";

    /// <summary>
    /// Danh mục host phiên bản 2 (`DbMigrator` không seed): tỉnh `01` + các xã đích của test. Xoá rồi chèn lại
    /// ⇒ gọi lại được sau ca đã phá danh mục (kiểm đích — `D-95` ⑥(5), BR-16).
    /// </summary>
    public async Task GieoDanhMucAsync()
    {
        await using var ketNoi = new NpgsqlConnection(MoiTruong.ChuoiKetNoi(Db));
        await ketNoi.OpenAsync();
        await using var giaoDich = await ketNoi.BeginTransactionAsync();

        await using (var xoa = new NpgsqlCommand("""delete from "AddrAdministrativeUnits" """, ketNoi, giaoDich))
        {
            await xoa.ExecuteNonQueryAsync();
        }

        (int Cap, string Ma, string? Cha, bool HieuLuc)[] donVi =
        [
            (1, "01", null, true),
            (2, "20001", "01", true),
            (2, "20002", "01", true),
            (2, "20003", "01", true),
            (2, "20004", "01", true),
            (2, "30001", "01", true),
            (2, XaDaDong, "01", false)
        ];

        foreach (var (cap, ma, cha, hieuLuc) in donVi)
        {
            await using var chen = new NpgsqlCommand(
                """
                insert into "AddrAdministrativeUnits"
                    ("Id","TenantId","SchemaVersion","Level","Code","Name","ParentCode","IsActive",
                     "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
                values ($1, null, 2, $2, $3, $4, $5, $6, '{}', 's', now(), false)
                """,
                ketNoi,
                giaoDich);
            chen.Parameters.AddWithValue(Guid.NewGuid());
            chen.Parameters.AddWithValue(cap);
            chen.Parameters.AddWithValue(ma);
            chen.Parameters.AddWithValue("QA " + ma);
            chen.Parameters.AddWithValue((object?)cha ?? DBNull.Value);
            chen.Parameters.AddWithValue(hieuLuc);
            await chen.ExecuteNonQueryAsync();
        }

        await giaoDich.CommitAsync();
    }

    public async Task<HttpClient> TaoClientAsync(string ten, string matKhau)
    {
        var (status, body) = await _host!.DangNhapAsync(ten, matKhau);
        Assert.True(status == HttpStatusCode.OK, $"/connect/token: HTTP {(int)status} {body}");

        var client = new HttpClient { BaseAddress = DiaChi, Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("access_token").GetString());
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");

        return client;
    }

    public async Task DisposeAsync()
    {
        Admin?.Dispose();

        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        await MoiTruong.DisposeAsync();
    }
}

[CollectionDefinition("anhxa", DisableParallelization = true)]
public sealed class AnhXaCollection : ICollectionFixture<AnhXaHostFixture>
{
}

/// <summary>
/// `ADDR-003` lát **S3** — nạp ánh xạ qua **HTTP thật → app service thật → PostgreSQL 17 + khoá Redis thật**:
/// `TC-12` (BR-10/NFR-02), `TC-13` (BR-10), `TC-14` vế khoá (BR-14), `TC-31` (BR-10/BR-06), `TC-32`
/// (BR-11/BR-10), `TC-33` (BR-10), `TC-42` (BR-10/BR-06), đua `UX_AddrUnitMappingImports_..._Applied`, BR-13.
/// <para>
/// Phần "chuẩn hoá mã A" của `TC-31`/`TC-42` thuộc lát **S4**, phần job soát lại thuộc **S6** — chưa kiểm ở đây.
/// `INSERT MappingKind = 3 ⇒ 23514` của `TC-42` đã có ở <see cref="PostgreSqlAddressNormalizationSchemaTests"/>.
/// Mã HTTP của `eCommerce:Address:03xx` map ở **S7** ⇒ ở đây khẳng định **mã lỗi**, không khẳng định status.
/// </para>
/// </summary>
[Collection("anhxa")]
public class AddressUnitMappingImportTests(AnhXaHostFixture ha)
{
    private const string DuongNap = "/api/app/address-normalization/import-unit-mappings";
    private const string DuongDong = "/api/app/address-normalization/mappings";
    private const string DuongLo = "/api/app/address-normalization/unit-mapping-imports";

    private const int Applied = 0;
    private const int TuChoiFile = 1;
    private const int TuChoiHash = 2;

    private static int _maCuoi = 10_000;

    /// <summary>Mã xã 5 chữ số chưa dùng trong lượt chạy ⇒ các ca không đụng nhóm của nhau.</summary>
    private static string Ma() => Interlocked.Increment(ref _maCuoi).ToString("D5");

    private static string Dong(
        string tu, string den, string canCu = "NQ-GIA-LAP", string loai = "Exact", string ghiChu = "")
        => $"1,2,2,{tu},2,{den},{loai},{ghiChu},{canCu}";

    private static string Rut(string tu) => $"1,2,2,{tu},,,Withdrawn,,NQ-GIA-LAP";

    private static byte[] Csv(params string[] dong) => Encoding.UTF8.GetBytes(
        string.Join('\n', dong.Prepend(
            "FromSchemaVersion,ToSchemaVersion,FromLevel,FromCode,ToLevel,ToCode,MappingKind,CoverageNote,LegalBasis"))
        + "\n");

    private static string Sha(byte[] noiDung) => Convert.ToHexString(SHA256.HashData(noiDung)).ToLowerInvariant();

    private static object Body(
        byte[] noiDung, string hieuLuc = "2025-07-01", string nguon = "FIXTURE-QA", string? sha = null) => new
        {
            sourceName = nguon,
            legalBasis = "NQ-GIA-LAP-CUA-LO",
            effectiveFrom = hieuLuc,
            fileSha256 = sha ?? Sha(noiDung),
            contentBase64 = Convert.ToBase64String(noiDung)
        };

    private static async Task<(HttpStatusCode Status, JsonElement Body)> DocAsync(HttpResponseMessage phanHoi)
    {
        using (phanHoi)
        {
            var chuoi = await phanHoi.Content.ReadAsStringAsync();

            return (phanHoi.StatusCode,
                chuoi.Length == 0 ? default : JsonDocument.Parse(chuoi).RootElement.Clone());
        }
    }

    private async Task<JsonElement> NapOkAsync(byte[] noiDung, string hieuLuc = "2025-07-01")
    {
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync(DuongNap, Body(noiDung, hieuLuc)));

        Assert.True(status == HttpStatusCode.OK, $"Nạp: HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        Assert.Equal("Applied", body.GetProperty("outcome").GetString());
        return body;
    }

    private async Task NapLoiAsync(object than, string maLoi)
    {
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync(DuongNap, than));

        Assert.True((int)status is >= 400 and < 500, $"Chờ lỗi {maLoi}, nhận HTTP {(int)status} {body}");
        Assert.Equal(maLoi, body.GetProperty("error").GetProperty("code").GetString());
    }

    private static int So(JsonElement lo, string ten) => lo.GetProperty(ten).GetInt32();

    private static Guid Id(JsonElement lo) => lo.GetProperty("id").GetGuid();

    private static void KhangDinhSoDem(
        JsonElement lo, int moi, int thayThe, int giu, int them, int ngung)
        => Assert.Equal(
            (moi, thayThe, giu, them, ngung),
            (So(lo, "soNhomMoi"), So(lo, "soNhomThayThe"), So(lo, "soNhomGiuNguyen"),
                So(lo, "soDongThem"), So(lo, "soDongNgungHieuLuc")));

    // ── Đọc thẳng DB ───────────────────────────────────────────────────────────

    private async Task<NpgsqlConnection> MoDbAsync()
    {
        var ketNoi = new NpgsqlConnection(ha.MoiTruong.ChuoiKetNoi(ha.Db));
        await ketNoi.OpenAsync();
        return ketNoi;
    }

    private sealed record DongDb(
        Guid ImportId, string FromCode, string ToCode, bool IsActive, Guid? SupersededBy, string LegalBasis);

    private async Task<List<DongDb>> DongAsync(params string[] maNguon)
    {
        await using var ketNoi = await MoDbAsync();
        await using var lenh = new NpgsqlCommand(
            """
            select "ImportId", "FromCode", "ToCode", "IsActive", "SupersededByImportId", "LegalBasis"
            from "AddrUnitMappings" where "FromCode" = any($1)
            order by "FromCode", "ToCode", "IsActive"
            """,
            ketNoi);
        lenh.Parameters.AddWithValue(maNguon);
        await using var doc = await lenh.ExecuteReaderAsync();

        var ra = new List<DongDb>();

        while (await doc.ReadAsync())
        {
            ra.Add(new DongDb(
                doc.GetGuid(0), doc.GetString(1), doc.GetString(2), doc.GetBoolean(3),
                doc.IsDBNull(4) ? null : doc.GetGuid(4), doc.GetString(5)));
        }

        return ra;
    }

    private sealed record LoDb(Guid Id, int Outcome, string? ErrorCode, int TongSoDem);

    private async Task<List<LoDb>> LoTheoHashAsync(string hash)
    {
        await using var ketNoi = await MoDbAsync();
        await using var lenh = new NpgsqlCommand(
            """
            select "Id", "Outcome", "ErrorCode",
                   "SoNhomMoi" + "SoNhomThayThe" + "SoNhomGiuNguyen" + "SoDongThem" + "SoDongNgungHieuLuc"
            from "AddrUnitMappingImports" where "SourceHash" = $1 order by "ImportedAtUtc"
            """,
            ketNoi);
        lenh.Parameters.AddWithValue(hash);
        await using var doc = await lenh.ExecuteReaderAsync();

        var ra = new List<LoDb>();

        while (await doc.ReadAsync())
        {
            ra.Add(new LoDb(
                doc.GetGuid(0), doc.GetInt32(1), doc.IsDBNull(2) ? null : doc.GetString(2), doc.GetInt32(3)));
        }

        return ra;
    }

    private async Task<long> DemAsync(string sql)
    {
        await using var ketNoi = await MoDbAsync();
        await using var lenh = new NpgsqlCommand(sql, ketNoi);
        return (long)(await lenh.ExecuteScalarAsync())!;
    }

    private Task<long> DemDongAsync() => DemAsync("select count(*) from \"AddrUnitMappings\"");

    private Task<long> DemLoAsync() => DemAsync("select count(*) from \"AddrUnitMappingImports\"");

    private Task<long> NhomHaiLoCungHieuLucAsync() => DemAsync(
        """
        select count(*) from (
            select 1 from "AddrUnitMappings" where "IsActive"
            group by "FromSchemaVersion", "ToSchemaVersion", "FromLevel", "FromCode"
            having count(distinct "ImportId") > 1) as v
        """);

    private static string HashChuan(byte[] noiDung)
        => UnitMappingSourceHash.Tinh(UnitMappingFileParser.Doc(noiDung).Dong);

    // ══ TC-12 — nạp cùng file hai lần (BR-10, NFR-02) ═════════════════════════

    [Fact]
    public async Task TC12_BR010_nap_cung_file_lan_hai_tra_lo_cu_va_0_dong_them()
    {
        string a = Ma(), b = Ma();
        var f1 = Csv(Dong(a, "20001"), Dong(b, "20002"));

        var lan1 = await NapOkAsync(f1);
        KhangDinhSoDem(lan1, moi: 2, thayThe: 0, giu: 0, them: 2, ngung: 0);
        var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());

        var lan2 = await NapOkAsync(f1);
        // Cùng TẬP dòng, khác thứ tự dòng ⇒ vẫn là cùng lô (hash chuẩn hoá).
        var lan3 = await NapOkAsync(Csv(Dong(b, "20002"), Dong(a, "20001")));

        Assert.Equal(Id(lan1), Id(lan2));
        Assert.Equal(Id(lan1), Id(lan3));
        Assert.Equal(0, So(lan2, "soDongKhongConHieuLuc"));
        Assert.Equal((soDong, soLo), (await DemDongAsync(), await DemLoAsync()));
        var lo = Assert.Single(await LoTheoHashAsync(HashChuan(f1)));
        Assert.Equal((Id(lan1), Applied), (lo.Id, lo.Outcome));
    }

    // ══ TC-13 — cùng hash, metadata khác (BR-10) ══════════════════════════════

    [Fact]
    public async Task TC13_BR010_cung_hash_khac_EffectiveFrom_hai_lan_deu_0307_va_ghi_hai_lo_tu_choi()
    {
        var a = Ma();
        var f1 = Csv(Dong(a, "20001"));
        var lo1 = await NapOkAsync(f1);
        var soDong = await DemDongAsync();

        await NapLoiAsync(Body(f1, hieuLuc: "2025-08-01"), AddressErrorCodes.FileAnhXaTrungHashKhacMetadata);
        await NapLoiAsync(Body(f1, hieuLuc: "2025-08-01"), AddressErrorCodes.FileAnhXaTrungHashKhacMetadata);

        var cacLo = await LoTheoHashAsync(HashChuan(f1));
        Assert.Equal([Applied, TuChoiHash, TuChoiHash], cacLo.Select(x => x.Outcome).ToArray());
        Assert.Equal(Id(lo1), cacLo[0].Id);
        Assert.All(cacLo.Skip(1), x => Assert.Equal(
            (AddressErrorCodes.FileAnhXaTrungHashKhacMetadata, 0), (x.ErrorCode, x.TongSoDem)));
        Assert.Equal(soDong, await DemDongAsync());
        Assert.True(Assert.Single(await DongAsync(a)).IsActive);
    }

    // ══ TC-31 — nạp lại file đã sửa 1 dòng (BR-10, BR-06; D-100 ⑥(1)(2)(3)) ═══

    [Fact]
    public async Task TC31_BR010_F2_sua_mot_dong_chi_thay_nhom_do_va_truy_vet_duoc_lo()
    {
        string a = Ma(), b = Ma(), c = Ma();
        var lo1 = await NapOkAsync(Csv(Dong(a, "20001"), Dong(b, "20002"), Dong(c, "20003")));

        var lo2 = await NapOkAsync(Csv(Dong(a, "30001"), Dong(b, "20002"), Dong(c, "20003")));

        KhangDinhSoDem(lo2, moi: 0, thayThe: 1, giu: 2, them: 1, ngung: 1);
        var dong = await DongAsync(a, b, c);
        Assert.Equal(
            [
                new DongDb(Id(lo1), a, "20001", false, Id(lo2), "NQ-GIA-LAP"),
                new DongDb(Id(lo2), a, "30001", true, null, "NQ-GIA-LAP"),
                new DongDb(Id(lo1), b, "20002", true, null, "NQ-GIA-LAP"),
                new DongDb(Id(lo1), c, "20003", true, null, "NQ-GIA-LAP")
            ],
            dong);
        Assert.Equal(0, await NhomHaiLoCungHieuLucAsync());
    }

    [Fact]
    public async Task TC31_TC32_BR010_nhom_moi_chua_lai_cap_vua_tat_thi_khong_23505_va_dung_mot_dong_hieu_luc()
    {
        string a = Ma(), b = Ma();
        var lo1 = await NapOkAsync(Csv(Dong(a, "20001"), Dong(b, "20002")));

        // A: {A→20001} ⇒ {A→20001, A→20004}: cặp A→20001 bị tắt rồi chèn lại trong CÙNG lô.
        var lo2 = await NapOkAsync(Csv(Dong(a, "20001"), Dong(a, "20004"), Dong(b, "20002")));

        KhangDinhSoDem(lo2, moi: 0, thayThe: 1, giu: 1, them: 2, ngung: 1);
        Assert.Equal(
            [
                new DongDb(Id(lo1), a, "20001", false, Id(lo2), "NQ-GIA-LAP"),
                new DongDb(Id(lo2), a, "20001", true, null, "NQ-GIA-LAP"),
                new DongDb(Id(lo2), a, "20004", true, null, "NQ-GIA-LAP"),
                new DongDb(Id(lo1), b, "20002", true, null, "NQ-GIA-LAP")
            ],
            await DongAsync(a, b));
        Assert.Equal(0, await NhomHaiLoCungHieuLucAsync());
    }

    // ══ TC-32 — trùng dòng trong file / lô bị chặn (BR-11, BR-10) ═════════════

    [Fact]
    public async Task TC32_BR010_file_trung_dong_bi_0306_0_dong_them_tat_va_nap_lai_van_0306()
    {
        var a = Ma();
        await NapOkAsync(Csv(Dong(a, "20001")));
        var truoc = await DongAsync(a);
        var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());
        var hong = Csv(Dong(a, "30001"), Dong(a, " 30001 "));

        await NapLoiAsync(Body(hong), AddressErrorCodes.FileAnhXaKhongHopLe);
        await NapLoiAsync(Body(hong), AddressErrorCodes.FileAnhXaKhongHopLe);

        Assert.Equal(soDong, await DemDongAsync());
        Assert.Equal(truoc, await DongAsync(a));
        Assert.Equal(soLo + 2, await DemLoAsync());
        var cacLo = await LoTheoHashAsync(HashChuan(hong));
        Assert.Equal(2, cacLo.Count);
        Assert.All(cacLo, x => Assert.Equal(
            (TuChoiFile, AddressErrorCodes.FileAnhXaKhongHopLe, 0), (x.Outcome, x.ErrorCode!, x.TongSoDem)));

        // Sửa file rồi nạp ⇒ lô từ chối không tham gia idempotency.
        var lo = await NapOkAsync(Csv(Dong(a, "30001")));
        KhangDinhSoDem(lo, moi: 0, thayThe: 1, giu: 0, them: 1, ngung: 1);
    }

    [Theory]
    [InlineData("sha")]       // FileSha256 không khớp nội dung nhận được
    [InlineData("canCu")]     // BR-05: dòng thiếu LegalBasis
    public async Task TC32_BR005_file_sai_bi_0306_va_ghi_lo_tu_choi_0_dong(string kieu)
    {
        var a = Ma();
        var noiDung = kieu == "sha" ? Csv(Dong(a, "20001")) : Csv(Dong(a, "20001", canCu: ""));
        var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());

        await NapLoiAsync(
            Body(noiDung, sha: kieu == "sha" ? new string('0', 64) : null),
            AddressErrorCodes.FileAnhXaKhongHopLe);

        Assert.Equal(soDong, await DemDongAsync());
        Assert.Equal(soLo + 1, await DemLoAsync());
        Assert.Empty(await DongAsync(a));
    }

    // ══ TC-33 — nạp nguyên văn lô cũ sau khi bị thay (BR-10; D-100 ⑥(8)(9)) ═══

    [Fact]
    public async Task TC33_BR010_nap_lai_F1_sau_F2_tra_lo_F1_khong_hoi_sinh_dong_va_F3_chi_doi_LegalBasis_la_lo_moi()
    {
        string a = Ma(), b = Ma();
        var f1 = Csv(Dong(a, "20001"), Dong(b, "20002"));
        var f2 = Csv(Dong(a, "30001"), Dong(b, "20002"));
        var lo1 = await NapOkAsync(f1);
        var lo2 = await NapOkAsync(f2);
        var sauF2 = await DongAsync(a, b);
        var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());

        var lai = await NapOkAsync(f1);

        Assert.Equal(Id(lo1), Id(lai));
        Assert.Equal(1, So(lai, "soDongKhongConHieuLuc"));
        Assert.Equal(sauF2, await DongAsync(a, b));
        Assert.Equal((soDong, soLo), (await DemDongAsync(), await DemLoAsync()));

        // Cùng hash F1 nhưng metadata khác ⇒ 0307, KHÔNG tắt dòng nào của F2.
        await NapLoiAsync(Body(f1, hieuLuc: "2025-09-01"), AddressErrorCodes.FileAnhXaTrungHashKhacMetadata);
        Assert.Equal(sauF2, await DongAsync(a, b));

        // F3 = F1 chỉ đổi LegalBasis 1 dòng ⇒ hash khác ⇒ lô mới, thay thế theo nội dung.
        var f3 = Csv(Dong(a, "20001", canCu: "NQ-SUA"), Dong(b, "20002"));
        var lo3 = await NapOkAsync(f3);

        Assert.NotEqual(lo1.GetProperty("sourceHash").GetString(), lo3.GetProperty("sourceHash").GetString());
        KhangDinhSoDem(lo3, moi: 0, thayThe: 1, giu: 1, them: 1, ngung: 1);
        var cuaA = await DongAsync(a);
        Assert.Equal(3, cuaA.Count);
        var hieuLuc = Assert.Single(cuaA, x => x.IsActive);
        Assert.Equal((Id(lo3), "20001", "NQ-SUA"), (hieuLuc.ImportId, hieuLuc.ToCode, hieuLuc.LegalBasis));

        // Danh sách lô: gồm cả lô bị từ chối, mới nhất trước, đếm dòng đã tắt theo từng lô.
        var (status, body) = await DocAsync(await ha.Admin.GetAsync(DuongLo + "?MaxResultCount=1000"));
        Assert.True(status == HttpStatusCode.OK, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        var ds = body.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(await DemLoAsync(), body.GetProperty("totalCount").GetInt64());
        Assert.Equal(Id(lo3), Id(ds[0]));
        Assert.Equal("RejectedHashConflict", ds[1].GetProperty("outcome").GetString());
        Assert.Equal(1, So(ds.Single(x => Id(x) == Id(lo1)), "soDongKhongConHieuLuc"));
        Assert.Equal(1, So(ds.Single(x => Id(x) == Id(lo2)), "soDongKhongConHieuLuc"));
        Assert.Equal(0, So(ds.Single(x => Id(x) == Id(lo3)), "soDongKhongConHieuLuc"));
    }

    // ══ TC-42 — rút hẳn nhóm (BR-10, BR-06; D-106 Q18) ════════════════════════

    [Fact]
    public async Task TC42_BR010_Withdrawn_tat_ca_nhom_khong_chen_va_file_lan_dong_dich_bi_0306()
    {
        string a = Ma(), chuaCo = Ma();
        var lo1 = await NapOkAsync(Csv(Dong(a, "20001")));

        var f2 = Csv(Rut(a));
        var lo2 = await NapOkAsync(f2);

        KhangDinhSoDem(lo2, moi: 0, thayThe: 1, giu: 0, them: 0, ngung: 1);
        var tat = new DongDb(Id(lo1), a, "20001", false, Id(lo2), "NQ-GIA-LAP");
        Assert.Equal([tat], await DongAsync(a));

        // F3: Withdrawn lẫn dòng đích cùng nhóm ⇒ 0306, 0 thay đổi.
        await NapLoiAsync(Body(Csv(Rut(a), Dong(a, "30001"))), AddressErrorCodes.FileAnhXaKhongHopLe);
        Assert.Equal([tat], await DongAsync(a));

        // F4: rút nhóm chưa có dòng hiệu lực ⇒ giữ nguyên.
        var soDong = await DemDongAsync();
        var lo4 = await NapOkAsync(Csv(Rut(chuaCo)));
        KhangDinhSoDem(lo4, moi: 0, thayThe: 0, giu: 1, them: 0, ngung: 0);
        Assert.Equal(soDong, await DemDongAsync());

        // Nạp lại nguyên văn F2 ⇒ lô cũ, 0 thay đổi.
        var soLo = await DemLoAsync();
        Assert.Equal(Id(lo2), Id(await NapOkAsync(f2)));
        Assert.Equal((soDong, soLo), (await DemDongAsync(), await DemLoAsync()));

        // Đường đọc: mặc định chỉ dòng hiệu lực; `IncludeInactive` thấy lịch sử kèm lô đã tắt.
        var (s1, hienHanh) = await DocAsync(await ha.Admin.GetAsync($"{DuongDong}?FromCode={a}"));
        var (s2, lichSu) = await DocAsync(
            await ha.Admin.GetAsync($"{DuongDong}?FromCode={a}&IncludeInactive=true"));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (s1, s2));
        Assert.Equal(0, hienHanh.GetProperty("totalCount").GetInt32());
        var dong = Assert.Single(lichSu.GetProperty("items").EnumerateArray().ToList());
        Assert.False(dong.GetProperty("isActive").GetBoolean());
        Assert.Equal(Id(lo2), dong.GetProperty("supersededByImportId").GetGuid());

        // "Mở lại" = lô sau khai báo lại nhóm ⇒ dòng MỚI, dòng cũ không hồi sinh.
        var lo5 = await NapOkAsync(Csv(Dong(a, "20001", canCu: "NQ-MO-LAI")));
        KhangDinhSoDem(lo5, moi: 1, thayThe: 0, giu: 0, them: 1, ngung: 0);
        Assert.Equal([tat, new DongDb(Id(lo5), a, "20001", true, null, "NQ-MO-LAI")], await DongAsync(a));
    }

    // ══ TC-14 — khoá `address:sync-catalog` bị giữ ⇒ NÉM, 0 dòng (BR-14; D-95 ⑥(6)) ══

    [Fact]
    public async Task TC14_BR014_khoa_dong_bo_danh_muc_dang_bi_giu_thi_NEM_0_lo_0_dong()
    {
        const string khoa = "ecommerce:address:sync-catalog";
        var a = Ma();
        var f1 = Csv(Dong(a, "20001"));
        var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());

        Assert.Equal("OK", await ha.MoiTruong.RedisCliAsync("set", khoa, "tien-trinh-khac", "NX", "PX", "120000"));

        try
        {
            await NapLoiAsync(Body(f1), "eCommerce:Lock:0001");
            Assert.Equal((soDong, soLo), (await DemDongAsync(), await DemLoAsync()));
        }
        finally
        {
            await ha.MoiTruong.RedisCliAsync("del", khoa);
        }

        // Đối chứng: nhả khoá ⇒ cùng request áp được.
        KhangDinhSoDem(await NapOkAsync(f1), moi: 1, thayThe: 0, giu: 0, them: 1, ngung: 0);
    }

    // ══ Đua `UX_AddrUnitMappingImports_Tenant_SourceHash_Applied` (BR-10; SRS §8.1) ══

    /// <summary>
    /// "Khoá mất tác dụng": một giao dịch NGOÀI Host chèn lô `Applied` cùng hash và **chưa commit** ⇒ tiền kiểm
    /// của Host không thấy, `INSERT` của Host chờ trên unique index; commit ⇒ Host nhận `23505` đúng tên index.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BR010_dua_SourceHash_va_23505_thi_tra_dung_ket_qua_nhu_tien_kiem(bool cungMetadata)
    {
        var a = Ma();
        var f1 = Csv(Dong(a, "20001"));
        var hash = HashChuan(f1);
        var loThang = Guid.NewGuid();
        var soDong = await DemDongAsync();

        await using var ketNoi = await MoDbAsync();
        await using var giaoDich = await ketNoi.BeginTransactionAsync();
        await using (var chen = new NpgsqlCommand(
            """
            insert into "AddrUnitMappingImports"
                ("Id","TenantId","SourceName","SourceHash","LegalBasis","EffectiveFrom","ImportedAtUtc","ImportedBy",
                 "Outcome","ErrorCode","SoNhomMoi","SoNhomThayThe","SoNhomGiuNguyen","SoDongThem",
                 "SoDongNgungHieuLuc","ExtraProperties","ConcurrencyStamp","CreationTime")
            values ($1, null, 'FIXTURE-QA', $2, 'NQ-GIA-LAP-CUA-LO', $3, now(), 'user:qa-dua',
                    0, null, 0, 0, 0, 0, 0, '{}', 'qa', now())
            """,
            ketNoi,
            giaoDich))
        {
            chen.Parameters.AddWithValue(loThang);
            chen.Parameters.AddWithValue(hash);
            chen.Parameters.AddWithValue(new DateOnly(2025, cungMetadata ? 7 : 8, 1));
            Assert.Equal(1, await chen.ExecuteNonQueryAsync());
        }

        var dangNap = ha.Admin.PostAsJsonAsync(DuongNap, Body(f1));

        await ChoHostBiChanAsync(dangNap);
        await giaoDich.CommitAsync();

        var (status, body) = await DocAsync(await dangNap);

        if (cungMetadata)
        {
            Assert.True(status == HttpStatusCode.OK, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
            Assert.Equal(loThang, Id(body));
        }
        else
        {
            Assert.True((int)status is >= 400 and < 500, $"HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
            Assert.Equal(
                AddressErrorCodes.FileAnhXaTrungHashKhacMetadata,
                body.GetProperty("error").GetProperty("code").GetString());
        }

        var cacLo = await LoTheoHashAsync(hash);
        Assert.Equal(
            cungMetadata ? [Applied] : [Applied, TuChoiHash],
            cacLo.Select(x => x.Outcome).Order().ToArray());
        Assert.Equal(loThang, Assert.Single(cacLo, x => x.Outcome == Applied).Id);
        Assert.Equal(soDong, await DemDongAsync());
    }

    private async Task ChoHostBiChanAsync(Task dangNap)
    {
        var han = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < han)
        {
            Assert.False(dangNap.IsCompleted, "Request xong trước khi bị chặn ⇒ phép đua không xảy ra.");

            var soCho = await DemAsync(
                """
                select count(*) from pg_stat_activity
                where datname = current_database() and wait_event_type = 'Lock'
                  and query ilike '%insert into "AddrUnitMappingImports"%'
                """);

            if (soCho > 0)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail("Host không bị chặn ở INSERT lô trong 30 giây:\n" + ha.Host.Duoi());
    }

    // ══ Kiểm ĐÍCH theo danh mục trước mọi lượt ghi (BR-16; D-95 ⑥(5)) ═════════

    [Theory]
    [InlineData(AnhXaHostFixture.XaDaDong, AddressErrorCodes.MaDaDong)]          // đích đã đóng ⇒ 0006
    [InlineData("49999", AddressErrorCodes.KhongTimThayDonVi)]                   // đích không tồn tại ⇒ 0001
    public async Task BR016_dich_khong_dung_duoc_thi_0_dong_doi_va_dung_mot_lo_tu_choi(string maDich, string maLoi)
    {
        string a = Ma(), b = Ma();
        await NapOkAsync(Csv(Dong(a, "20001")));
        var truoc = await DongAsync(a, b);
        var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());
        // Dòng đầu hợp lệ (đổi nhóm A), dòng sau đích xấu ⇒ cả file bị chặn.
        var f = Csv(Dong(a, "30001"), Dong(b, maDich));

        await NapLoiAsync(Body(f), maLoi);

        Assert.Equal(truoc, await DongAsync(a, b));
        Assert.Equal((soDong, soLo + 1), (await DemDongAsync(), await DemLoAsync()));
        var lo = Assert.Single(await LoTheoHashAsync(HashChuan(f)));
        Assert.Equal((TuChoiFile, maLoi, 0), (lo.Outcome, lo.ErrorCode!, lo.TongSoDem));
    }

    [Theory]
    [InlineData("""delete from "AddrAdministrativeUnits" """)]                      // danh mục rỗng
    [InlineData("""update "AddrAdministrativeUnits" set "IsActive" = false""")]     // 0 đơn vị IsActive
    public async Task BR016_danh_muc_chua_nap_thi_0311_con_file_da_Applied_van_tra_lo_cu(string phaDanhMuc)
    {
        string a = Ma(), b = Ma();
        var f1 = Csv(Dong(a, "20001"));
        var lo1 = await NapOkAsync(f1);
        var f2 = Csv(Dong(a, "30001"), Dong(b, "20002"));

        try
        {
            await DemAsync($"with x as ({phaDanhMuc} returning 1) select count(*) from x");
            var truoc = await DongAsync(a, b);
            var (soDong, soLo) = (await DemDongAsync(), await DemLoAsync());

            await NapLoiAsync(Body(f2), AddressErrorCodes.DanhMucChuaNap);

            Assert.Equal(truoc, await DongAsync(a, b));
            Assert.Equal((soDong, soLo + 1), (await DemDongAsync(), await DemLoAsync()));
            var lo = Assert.Single(await LoTheoHashAsync(HashChuan(f2)));
            Assert.Equal(
                (TuChoiFile, AddressErrorCodes.DanhMucChuaNap, 0), (lo.Outcome, lo.ErrorCode!, lo.TongSoDem));

            // Nạp lại file đã Applied (metadata khớp) ⇒ lô cũ, không kiểm lại đích.
            Assert.Equal(Id(lo1), Id(await NapOkAsync(f1)));
        }
        finally
        {
            await ha.GieoDanhMucAsync();
        }
    }

    [Fact]
    public async Task BR016_file_chi_Withdrawn_van_ap_duoc_khi_danh_muc_rong()
    {
        var a = Ma();
        var lo1 = await NapOkAsync(Csv(Dong(a, "20001")));

        try
        {
            await DemAsync(
                """with x as (delete from "AddrAdministrativeUnits" returning 1) select count(*) from x""");

            var lo2 = await NapOkAsync(Csv(Rut(a)));

            KhangDinhSoDem(lo2, moi: 0, thayThe: 1, giu: 0, them: 0, ngung: 1);
            Assert.Equal(
                [new DongDb(Id(lo1), a, "20001", false, Id(lo2), "NQ-GIA-LAP")], await DongAsync(a));
        }
        finally
        {
            await ha.GieoDanhMucAsync();
        }
    }

    // ══ Phân quyền ba route của lát S3 (BR-13) — ma trận đầy đủ `TC-20` ở S7 ══

    [Fact]
    public async Task BR013_ba_route_nap_anh_xa_khong_token_401_thieu_quyen_403_va_0_lo()
    {
        var soLo = await DemLoAsync();
        // User thật của ABP, KHÔNG role/quyền nào: chép dòng `admin` (cùng mật khẩu băm), không chép `AbpUserRoles`.
        var ten = "qa_khongquyen_" + Guid.NewGuid().ToString("N")[..8];
        await using (var ketNoi = await MoDbAsync())
        await using (var lenh = new NpgsqlCommand(
            """
            insert into "AbpUsers"
            select (jsonb_populate_record(null::"AbpUsers", to_jsonb(u) || jsonb_build_object(
                        'Id', gen_random_uuid(),
                        'UserName', $1, 'NormalizedUserName', upper($1),
                        'Email', $1 || '@thu.invalid', 'NormalizedEmail', upper($1 || '@thu.invalid')))).*
            from "AbpUsers" u
            where u."NormalizedUserName" = 'ADMIN'
            """,
            ketNoi))
        {
            lenh.Parameters.Add(new NpgsqlParameter { Value = ten, NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text });
            Assert.Equal(1, await lenh.ExecuteNonQueryAsync());
        }

        using var khongQuyen = await ha.TaoClientAsync(ten, eCommerceIdentityDataSeedContributor.AdminPassword);
        using var anDanh = new HttpClient { BaseAddress = ha.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var than = Body(Csv(Dong(Ma(), "20001")));

        foreach (var (client, mongDoi) in new[]
                 {
                     (anDanh, HttpStatusCode.Unauthorized), (khongQuyen, HttpStatusCode.Forbidden)
                 })
        {
            using var nap = await client.PostAsJsonAsync(DuongNap, than);
            using var dong = await client.GetAsync(DuongDong);
            using var lo = await client.GetAsync(DuongLo);

            Assert.Equal((mongDoi, mongDoi, mongDoi), (nap.StatusCode, dong.StatusCode, lo.StatusCode));
        }

        Assert.Equal(soLo, await DemLoAsync());
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp.AspNetCore.ExceptionHandling;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `ADDR-003` lát **S7** — mặt HTTP trên Host thật: `TC-20` (ma trận `401`/`403`/`200` mọi route, `D-482`), bảng mã
/// lỗi → status (`D-461`), header `Idempotency-Key` (`D-480`), `0006` (`D-481`), `review-wards` ⊆ tập `confirm` nhận
/// (`D-458`, `D-482`) và việc controller `/api/v1` chuyển đúng bộ lọc + phân trang.
/// </summary>
public partial class AddressNormalizationTests
{
    private const string GocV1 = "/api/v1/address-normalization";

    private const string Loi0006 = "eCommerce:Address:0006";
    private const string Loi0306 = "eCommerce:Address:0306";
    private const string Loi0307 = "eCommerce:Address:0307";
    private const string Loi0311 = "eCommerce:Address:0311";
    private const string LoiKhoa = "eCommerce:Messaging:0003";

    // ── Gọi HTTP ───────────────────────────────────────────────────────────────

    private async Task<(HttpStatusCode Status, JsonElement Body)> GetV1Async(string duong)
        => await DocAsync(await ha.Admin.GetAsync($"{GocV1}/{duong}"));

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostV1Async(string duong, object than)
        => await DocAsync(await ha.Admin.PostAsJsonAsync($"{GocV1}/{duong}", than));

    private Task<(HttpStatusCode Status, JsonElement Body)> XacNhanV1Async(
        Guid review, string xa, string? tinh = null, string? soNha = null)
        => PostV1Async(
            "confirm",
            new { reviewLedgerId = review, chosenWardCode = xa, chosenProvinceCode = tinh, streetLine = soNha });

    /// <summary>`(status, mã lỗi)` của một phản hồi lỗi — sai khuôn thì in cả thân + đuôi log Host.</summary>
    private (int Status, string? Ma) Loi((HttpStatusCode Status, JsonElement Body) kq)
    {
        Assert.True(
            kq.Body.ValueKind == JsonValueKind.Object && kq.Body.TryGetProperty("error", out _),
            $"HTTP {(int)kq.Status} {kq.Body}\n{ha.Host.Duoi()}");

        return ((int)kq.Status, kq.Body.GetProperty("error").GetProperty("code").GetString());
    }

    private static object ThanNap(byte[] noiDung, string coSo = "NQ-GIA-LAP", string? sha = null)
        => new
        {
            sourceName = "FIXTURE-QA-S7",
            legalBasis = coSo,
            effectiveFrom = "2025-07-01",
            fileSha256 = sha ?? Convert.ToHexString(SHA256.HashData(noiDung)).ToLowerInvariant(),
            contentBase64 = Convert.ToBase64String(noiDung)
        };

    private static byte[] TepAnhXa(params string[] dong)
        => Encoding.UTF8.GetBytes(
            string.Join('\n', dong.Prepend(
                "FromSchemaVersion,ToSchemaVersion,FromLevel,FromCode,ToLevel,ToCode,MappingKind,CoverageNote,LegalBasis"))
            + "\n");

    // ══ TC-20 — ma trận 401 / 403 / 200 cho MỌI route (NFR-10, BR-13) ══════════

    private sealed record TuyenHttp(
        string Verb, string Duong, string Quyen, Func<Task<Func<HttpRequestMessage>>> Chuan);

    private static Func<HttpRequestMessage> Lay(string duong) => () => new HttpRequestMessage(HttpMethod.Get, duong);

    private static Func<HttpRequestMessage> Gui(string duong, object than)
        => () => new HttpRequestMessage(HttpMethod.Post, duong) { Content = JsonContent.Create(than) };

    private IEnumerable<TuyenHttp> TuyenCuaTienTo(string goc)
    {
        const string review = eCommerceConsts.Permissions.Addresses.NormalizationReview;
        const string xem = eCommerceConsts.Permissions.Addresses.MappingView;

        yield return new("GET", $"{goc}/review-queue", review,
            () => Task.FromResult(Lay($"{goc}/review-queue")));
        yield return new("GET", $"{goc}/candidates", review, async () =>
        {
            var (_, id, _, _, _) = await ReviewNguonThoAsync();

            return Lay(goc == GocV1 ? $"{goc}/candidates?reviewLedgerId={id}" : await DuongUngVienAsync(id));
        });
        yield return new("GET", $"{goc}/review-wards", review,
            () => Task.FromResult(Lay($"{goc}/review-wards?provinceCode=01")));
        yield return new("POST", $"{goc}/confirm", review, async () =>
        {
            var (_, id, _, _, chon) = await ReviewNguonThoAsync();

            return Gui($"{goc}/confirm", new { reviewLedgerId = id, chosenWardCode = chon });
        });
        yield return new("POST", $"{goc}/reject", review, async () =>
        {
            var (_, id, _, _, _) = await ReviewNguonThoAsync();

            return Gui($"{goc}/reject", new { reviewLedgerId = id, reason = "ma tran quyen" });
        });
        yield return new(
            "POST", $"{goc}/import-unit-mappings", eCommerceConsts.Permissions.Addresses.UnitMappingImport,
            () => Task.FromResult(
                Gui($"{goc}/import-unit-mappings", ThanNap(TepAnhXa(DongCsv(XaCu(), XaMoi()))))));
        yield return new("GET", $"{goc}/unit-mapping-imports", xem,
            () => Task.FromResult(Lay($"{goc}/unit-mapping-imports")));
        yield return new("GET", $"{goc}/mappings", xem,
            () => Task.FromResult(Lay($"{goc}/mappings")));
    }

    [Fact]
    public async Task TC20_NFR010_BR013_ma_tran_401_403_200_moi_route_v1_va_app()
    {
        const string app = GocReview;
        var normalize = new TuyenHttp(
            "POST", DuongChuanHoa, eCommerceConsts.Permissions.Addresses.NormalizationExecute, async () =>
            {
                var (cu, _) = await AnhXaMoHoAsync();
                var than = Than(Guid.NewGuid(), cu);

                return () =>
                {
                    var yeuCau = Gui(DuongChuanHoa, than)();
                    yeuCau.Headers.Add("Idempotency-Key", "tc20-" + Guid.NewGuid().ToString("N"));
                    return yeuCau;
                };
            });
        var tuyen = TuyenCuaTienTo(GocV1).Concat(TuyenCuaTienTo(app)).Append(normalize).ToList();

        // Route thật của Host phải trùng ma trận: thêm một route lạ (vd xem trước nạp ánh xạ) ⇒ đỏ.
        var swagger = Ok(await DocAsync(await ha.Admin.GetAsync("/swagger/v1/swagger.json")));
        var that = swagger.GetProperty("paths").EnumerateObject()
            .Where(x => x.Name.Contains("address-normalization", StringComparison.Ordinal))
            .SelectMany(p => p.Value.EnumerateObject().Select(op =>
                $"{op.Name.ToUpperInvariant()} {(p.Name.Contains('{') ? p.Name[..p.Name.IndexOf("/{", StringComparison.Ordinal)] : p.Name)}"))
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(tuyen.Select(x => $"{x.Verb} {x.Duong}").Order(StringComparer.Ordinal), that);
        Assert.Equal(17, that.Count);

        string[] quyen =
        [
            eCommerceConsts.Permissions.Addresses.NormalizationExecute,
            eCommerceConsts.Permissions.Addresses.NormalizationReview,
            eCommerceConsts.Permissions.Addresses.UnitMappingImport,
            eCommerceConsts.Permissions.Addresses.MappingView
        ];
        var chi = new Dictionary<string, HttpClient>();
        var thieu = new Dictionary<string, HttpClient>();

        foreach (var q in quyen)
        {
            chi[q] = await NguoiDungAsync(q);
            thieu[q] = await NguoiDungAsync(
            [
                .. quyen.Where(x => x != q),
                eCommerceConsts.Permissions.Addresses.Default,
                eCommerceConsts.Permissions.Addresses.Manage
            ]);
        }

        using var khongQuyen = await NguoiDungAsync();
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var thucTe = new List<string>();

        foreach (var t in tuyen)
        {
            var tao = await t.Chuan();
            var status = new List<int>();

            // Ba lượt bị chặn đi TRƯỚC lượt được phép: lượt bị chặn mà ghi được thì lượt cuối không còn `200`.
            foreach (var client in new[] { anDanh, khongQuyen, thieu[t.Quyen], chi[t.Quyen] })
            {
                using var phanHoi = await client.SendAsync(tao());
                status.Add((int)phanHoi.StatusCode);
            }

            thucTe.Add($"{t.Verb} {t.Duong} => {string.Join('/', status)}");
        }

        foreach (var client in chi.Values.Concat(thieu.Values))
        {
            client.Dispose();
        }

        Assert.Equal(tuyen.Select(t => $"{t.Verb} {t.Duong} => 401/403/403/200"), thucTe);
    }

    // ══ D-467 / D-475 qua v1 — PII và nội dung tệp không vào audit log ═════════

    [Fact]
    public async Task D467_D475_BR017_qua_v1_audit_log_khong_chua_so_nha_va_noi_dung_tep()
    {
        var (_, review, _, _, chon) = await ReviewNguonThoAsync();
        var dau = "PII-MARK-" + Guid.NewGuid().ToString("N");
        var noiDung = TepAnhXa(DongCsv(XaCu(), XaMoi()));
        var sha = Convert.ToHexString(SHA256.HashData(noiDung)).ToLowerInvariant();

        Ok(await XacNhanV1Async(review, chon, soNha: "so nha " + dau));
        Ok(await PostV1Async("import-unit-mappings", ThanNap(noiDung)));

        // Đối chứng: hai lượt ghi CÓ dòng audit — không thì khẳng định phía dưới là rỗng.
        foreach (var khoa in new[] { review.ToString(), sha })
        {
            Assert.True(
                await MotAsync<long>(
                    """select count(*) from "AbpAuditLogActions" where position($1 in "Parameters") > 0""", khoa) > 0,
                $"Không có dòng audit mang {khoa}.");
        }

        Assert.Equal(0L, await MotAsync<long>(
            """
            select count(*) from "AbpAuditLogActions"
            where position($1 in "Parameters") > 0 or position($2 in "Parameters") > 0
            """,
            dau, Convert.ToBase64String(noiDung)[..40]));
    }

    // ══ Bảng mã lỗi `03xx` → HTTP status (SRS §6.3, `D-461`) ═══════════════════

    [Fact]
    public async Task D461_ca_dai_03xx_duoc_map_tuong_minh_o_Host()
    {
        var di = await ha.DiAsync();
        var map = di.GetRequiredService<IOptions<AbpExceptionHttpStatusCodeOptions>>().Value
            .ErrorCodeToHttpStatusCodeMappings;

        // `0302`/`0305` chỉ ném in-process, `0313` là lỗi lập trình ⇒ không có đường HTTP để kích.
        Assert.Equal(
            [422, 422, 400, 409, 409, 400, 409, 409, 500],
            new[] { "0302", "0305", "0306", "0307", "0308", "0309", "0311", "0312", "0313" }
                .Select(x => map.TryGetValue("eCommerce:Address:" + x, out var s) ? (int)s : 0));
    }

    [Fact]
    public async Task D461_BR016_0306_400_va_0307_409_qua_v1()
    {
        var noiDung = TepAnhXa(DongCsv(XaCu(), XaMoi()));

        Assert.Equal(
            (400, Loi0306),
            Loi(await PostV1Async("import-unit-mappings", ThanNap(noiDung, sha: new string('0', 64)))));

        Ok(await PostV1Async("import-unit-mappings", ThanNap(noiDung)));

        Assert.Equal(
            (409, Loi0307), Loi(await PostV1Async("import-unit-mappings", ThanNap(noiDung, coSo: "NQ-KHAC"))));
    }

    [Fact]
    public async Task D461_BR011_0309_400_0312_409_va_0103_409_qua_v1()
    {
        var (source, review, cu, _, chon) = await ReviewNguonThoAsync();

        Assert.Equal((400, Loi0309), Loi(await XacNhanV1Async(review, XaMoi())));

        await NapAsync(DongCsv(cu, XaMoi(), "Partial"), DongCsv(cu, XaMoi(), "Partial"));

        Assert.Equal((409, Loi0312), Loi(await XacNhanV1Async(review, chon)));
        Assert.Equal(0L, await DemQuyetDinhAsync(review));

        Assert.Equal("Rejected", Ok(await PostV1Async("reject", new { reviewLedgerId = review, reason = "v1" }))
            .GetProperty("status").GetString());
        Assert.Equal((409, Loi0103), Loi(await XacNhanV1Async(review, chon)));
        Assert.Equal(1L, await DemQuyetDinhAsync(review));
        Assert.Equal(ChuaChuanHoa, (await DiaChiAsync(source)).TrangThai);
    }

    [Fact]
    public async Task D461_BR009_luot_thua_dua_ghi_nhan_0308_409_qua_v1()
    {
        var (_, review, _, _, chon) = await ReviewNguonThoAsync();

        await using var giu = await ha.MoDbAsync();
        await using var giaoDich = await giu.BeginTransactionAsync();
        await using (var chen = new NpgsqlCommand(
            """
            insert into "AddrNormalizationLedger"
            select (jsonb_populate_record(null::"AddrNormalizationLedger", to_jsonb(l) || jsonb_build_object(
                        'Id', gen_random_uuid(), 'IdempotencyKey', 'Address:Review:' || l."Id" || ':Decision',
                        'Outcome', 3, 'Method', 4, 'ReviewLedgerId', l."Id", 'SourceLedgerId', l."Id",
                        'ReasonCode', null, 'Candidates', null, 'InputHash', null, 'ReviewDeadlineUtc', null,
                        'Note', 'qa ep dua v1'))).*
            from "AddrNormalizationLedger" l where l."Id" = $1
            """,
            giu, giaoDich))
        {
            chen.Parameters.AddWithValue(review);
            Assert.Equal(1, await chen.ExecuteNonQueryAsync());
        }

        var goi = XacNhanV1Async(review, chon);
        var han = DateTime.UtcNow.AddSeconds(30);

        while (await MotAsync<long>(
                   """
                   select count(*) from pg_stat_activity
                   where datname = current_database() and wait_event_type = 'Lock'
                   """) < 1)
        {
            Assert.False(goi.IsCompleted, "Confirm xong trước khi bị chặn ở unique ⇒ không có cuộc đua.");
            Assert.True(DateTime.UtcNow < han, "Confirm không bị chặn sau 30 giây:\n" + ha.Host.Duoi());
            await Task.Delay(100);
        }

        await giaoDich.CommitAsync();

        Assert.Equal((409, Loi0308), Loi(await goi));
        Assert.Equal(1L, await DemQuyetDinhAsync(review));
    }

    [Fact]
    public async Task D461_BR014_danh_muc_hien_hanh_chua_nap_thi_0311_409()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = Guid.NewGuid();
        (int, string?) loi;

        await MotAsync<long>(
            """
            with x as (
                update "AddrAdministrativeUnits" set "IsActive" = false, "ConcurrencyStamp" = 'qa-0311'
                where "SchemaVersion" = 2 and "IsActive" returning 1)
            select count(*) from x
            """);

        try
        {
            loi = Loi(await ChuanHoaAsync(Than(source, cu)));
        }
        finally
        {
            await MotAsync<long>(
                """
                with x as (
                    update "AddrAdministrativeUnits" set "IsActive" = true, "ConcurrencyStamp" = 's'
                    where "ConcurrencyStamp" = 'qa-0311' returning 1)
                select count(*) from x
                """);
        }

        Assert.Equal((409, Loi0311), loi);
        Assert.Empty(await SoCaiAsync(source));
    }

    // ══ D-481 — đích đã đóng: `0006` = 400 ═════════════════════════════════════

    [Fact]
    public async Task D481_BR016_dich_dong_sau_khi_mo_review_hoac_trong_tep_nap_thi_0006_400()
    {
        var (source, review, _, _, chon) = await ReviewNguonThoAsync();
        Assert.Equal(1L, await MotAsync<long>(
            """
            with x as (
                update "AddrAdministrativeUnits" set "IsActive" = false
                where "SchemaVersion" = 2 and "Code" = $1 returning 1)
            select count(*) from x
            """,
            chon));
        var truoc = await CotDiaLyAsync(source);

        Assert.Equal((400, Loi0006), Loi(await XacNhanV1Async(review, chon)));

        Assert.Equal(0L, await DemQuyetDinhAsync(review));
        Assert.Equal(truoc, await CotDiaLyAsync(source));

        // `40001` là xã đã đóng của danh mục gốc.
        Assert.Equal(
            (400, Loi0006),
            Loi(await PostV1Async("import-unit-mappings", ThanNap(TepAnhXa(DongCsv(XaCu(), "40001"))))));
    }

    // ══ D-480 — header `Idempotency-Key` thiếu / quá dài ⇒ 400 + `Messaging:0003` ═

    [Theory]
    [InlineData(null)]
    [InlineData(257)]
    public async Task D480_BR010_thieu_header_hoac_257_ky_tu_thi_400_Messaging0003_va_0_dong_so(int? doDai)
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = Guid.NewGuid();
        var street = "480 pho " + Dau();
        var header = doDai is { } n ? Guid.NewGuid().ToString("N").PadRight(n, 'k') : null;

        var kq = await ChuanHoaAsync(Than(source, cu, street: street), header);

        Assert.Equal((400, LoiKhoa), Loi(kq));
        Assert.Empty(await SoCaiAsync(source));
        Assert.Equal(0L, await DemDiaChiChuaAsync(street));
    }

    [Fact]
    public async Task D480_header_dung_256_ky_tu_thi_van_chay()
    {
        var (cu, _) = await AnhXaMoHoAsync();
        var source = Guid.NewGuid();

        Ok(await ChuanHoaAsync(Than(source, cu), Guid.NewGuid().ToString("N").PadRight(256, 'k')));

        Assert.Single(await SoCaiAsync(source));
    }

    // ══ `review-wards` ⊆ tập `confirm` nhận (`D-458`, `D-482`) ═════════════════

    private async Task<(Guid Source, Guid Review)> ReviewCapTinhAsync(string tinh)
    {
        var source = await TaoDiaChiThoAsync();
        var (review, _) = await MoReviewAsync(Than(source, tinh: tinh), source);

        return (source, review);
    }

    [Fact]
    public async Task D458_D482_BR006_review_wards_chi_tra_xa_confirm_chap_nhan()
    {
        await ThemDonViAsync(1, 1, "31", "Tinh Cu QA Ba Mot", "");
        await ThemDonViAsync(2, 1, "31", "Vung QA Ba Mot", "");
        await ThemDonViAsync(2, 1, "32", "Vung QA Ba Hai", "");
        await ThemDonViAsync(2, 2, "31001", "Cum QA B", "31");
        await ThemDonViAsync(2, 2, "31002", "Cum QA A", "31");
        await ThemDonViAsync(2, 2, "31003", "Cum QA Dong", "31");
        await ThemDonViAsync(2, 2, "32001", "Cum QA Tinh Khac", "32");
        // Đơn vị danh mục CŨ mang cùng mã cha: bộ lọc phiên bản phải loại.
        await ThemDonViAsync(1, 2, "31901", "Xa Cu QA Ba Mot", "31");
        await MotAsync<long>(
            """
            with x as (
                update "AddrAdministrativeUnits" set "IsActive" = false
                where "SchemaVersion" = 2 and "Code" = '31003' returning 1)
            select count(*) from x
            """);
        await NapAsync(DongCsv("31", "31", tuCap: 1, denCap: 1));

        var danhSach = Ok(await GetV1Async("review-wards?provinceCode=%2031%20")).EnumerateArray().ToList();

        // Đúng hai xã đang mở của tỉnh, sắp theo tên.
        Assert.Equal(
            [("31002", "Cum QA A", "31"), ("31001", "Cum QA B", "31")],
            danhSach.Select(x => (
                x.GetProperty("code").GetString()!, x.GetProperty("name").GetString()!,
                x.GetProperty("parentCode").GetString()!)));

        var (_, review) = await ReviewCapTinhAsync("31");

        foreach (var ngoai in new[] { "31003", "32001", "31901" })
        {
            Assert.Equal((400, Loi0309), Loi(await XacNhanV1Async(review, ngoai, "31", "1 pho " + Dau())));
        }

        Assert.Equal(0L, await DemQuyetDinhAsync(review));

        foreach (var xa in danhSach.Select(x => x.GetProperty("code").GetString()!))
        {
            var (_, moi) = await ReviewCapTinhAsync("31");
            Assert.Equal(
                "Confirmed",
                Ok(await XacNhanV1Async(moi, xa, "31", "2 pho " + Dau())).GetProperty("status").GetString());
        }

        Assert.Empty(Ok(await GetV1Async("review-wards?provinceCode=99")).EnumerateArray().ToList());
        Assert.Equal(HttpStatusCode.BadRequest, (await GetV1Async("review-wards")).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetV1Async("review-wards?provinceCode=%20%20")).Status);
    }

    // ══ D-482 — controller `/api/v1` chuyển đúng bộ lọc và phân trang ══════════

    private async Task<(List<JsonElement> Items, long Total, int Page, int PageSize)> TrangV1Async(string duong)
    {
        var kq = Ok(await GetV1Async(duong));

        return (
            kq.GetProperty("items").EnumerateArray().ToList(), kq.GetProperty("total").GetInt64(),
            kq.GetProperty("page").GetInt32(), kq.GetProperty("pageSize").GetInt32());
    }

    private static List<Guid> Cot(List<JsonElement> dong, string ten)
        => dong.Select(x => x.GetProperty(ten).GetGuid()).ToList();

    [Fact]
    public async Task D482_review_queue_v1_chuyen_du_bo_loc_va_phan_trang()
    {
        var (_, dau, _, _, _) = await ReviewNguonThoAsync();
        var (_, cu, _, _, _) = await ReviewNguonThoAsync();
        var (_, moi, _, _, _) = await ReviewNguonThoAsync();

        var tatCa = await TrangV1Async("review-queue?pageSize=200");
        var haiDau = await TrangV1Async("review-queue?pageSize=2");
        var trangHai = await TrangV1Async("review-queue?page=2&pageSize=1");

        Assert.Equal([moi, cu], Cot(haiDau.Items, "reviewLedgerId"));
        Assert.Equal([cu], Cot(trangHai.Items, "reviewLedgerId"));
        Assert.Equal((tatCa.Total, 2, 1), (trangHai.Total, trangHai.Page, trangHai.PageSize));

        // Cỡ trang > 1: số dòng bỏ qua phải là (trang - 1) × cỡ trang, không phải (trang - 1).
        var haiSau = await TrangV1Async("review-queue?page=2&pageSize=2");
        Assert.Equal(dau, Cot(haiSau.Items, "reviewLedgerId")[0]);

        var macDinh = await TrangV1Async("review-queue?page=0&pageSize=201");
        Assert.Equal((1, 50), (macDinh.Page, macDinh.PageSize));

        var lyDo = await TrangV1Async("review-queue?reasonCode=PartialMapping&pageSize=200");
        Assert.Contains(moi, Cot(lyDo.Items, "reviewLedgerId"));
        Assert.All(lyDo.Items, x => Assert.Equal("PartialMapping", x.GetProperty("reasonCode").GetString()));

        Assert.Equal(0L, (await TrangV1Async("review-queue?sourceEntityType=KhongCoLoaiNay")).Total);
        // Hàng đợi dùng chung có cả review của loại nguồn khác (job A4) ⇒ so từng dòng, không so tổng.
        var theoLoai = await TrangV1Async("review-queue?sourceEntityType=QaSource&pageSize=200");
        Assert.Contains(moi, Cot(theoLoai.Items, "reviewLedgerId"));
        Assert.All(theoLoai.Items, x => Assert.Equal("QaSource", x.GetProperty("sourceEntityType").GetString()));
        Assert.True(theoLoai.Total <= tatCa.Total);
        Assert.Equal(0L, (await TrangV1Async("review-queue?tuNgayUtc=2099-01-01T00:00:00Z")).Total);
        Assert.Equal(0L, (await TrangV1Async("review-queue?denNgayUtc=2000-01-01T00:00:00Z")).Total);

        Ok(await PostV1Async("reject", new { reviewLedgerId = cu, reason = "loc trang thai" }));
        var tuChoi = await TrangV1Async("review-queue?status=Rejected&pageSize=1");
        Assert.Equal([cu], Cot(tuChoi.Items, "reviewLedgerId"));
        Assert.Equal(HttpStatusCode.BadRequest, (await GetV1Async("review-queue?status=Xong")).Status);
    }

    [Fact]
    public async Task D482_mappings_va_lo_nap_v1_chuyen_du_bo_loc_va_phan_trang()
    {
        var cu = XaCu();
        var lo1 = await NapAsync(DongCsv(cu, XaMoi(), "Partial"), DongCsv(cu, XaMoi(), "Partial"));
        var lo2 = await NapAsync(DongCsv(cu, XaMoi()));
        var goc = $"mappings?fromCode={cu}";

        var hienHanh = await TrangV1Async(goc);
        var caLichSu = await TrangV1Async(goc + "&includeInactive=true");

        Assert.Equal((1L, lo2), (hienHanh.Total, Assert.Single(hienHanh.Items).GetProperty("importId").GetGuid()));
        Assert.Equal(3L, caLichSu.Total);
        var trangHai = await TrangV1Async(goc + "&includeInactive=true&page=2&pageSize=2");
        Assert.Equal((3L, 2, 2), (trangHai.Total, trangHai.Page, trangHai.PageSize));
        Assert.Equal(Cot(caLichSu.Items, "id").Skip(2), Cot(trangHai.Items, "id"));

        foreach (var loc in new[] { "fromSchemaVersion=2", "toSchemaVersion=1", "fromLevel=3" })
        {
            Assert.Equal(0L, (await TrangV1Async($"{goc}&{loc}")).Total);
        }

        Assert.Equal(1L, (await TrangV1Async(goc + "&fromSchemaVersion=1&toSchemaVersion=2&fromLevel=2")).Total);

        var moiNhat = await TrangV1Async("unit-mapping-imports?pageSize=1");
        var keTiep = await TrangV1Async("unit-mapping-imports?page=2&pageSize=1");
        Assert.Equal([lo2], Cot(moiNhat.Items, "id"));
        Assert.Equal([lo1], Cot(keTiep.Items, "id"));
        Assert.Equal((moiNhat.Total, 2, 1), (keTiep.Total, keTiep.Page, keTiep.PageSize));
    }
}

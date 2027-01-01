using System.Net;
using System.Net.Http.Json;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `10` — hai `POST export` qua HTTP thật: quyền (TC-44, `D-766` ⑥ (ii)(iii)), TC-12 phần tệp, TC-39 (iv),
/// TC-59 phần tệp. TC-24 (ảnh đọc, `RunId` sau khi tính lại): `ReportingCongKyChotHostTests.XuatTep.cs`. Tên kho và danh sách
/// kho (lát `11`): `Rep003XuatTepHttpTests.Kho.cs`.
/// </summary>
[Collection("loyalty-host")]
public partial class Rep003XuatTepHttpTests : IClassFixture<TraHangHttpFixture>
{
    private const string Kenh = "/api/v1/reports/channel-performance/export";
    private const string TonKho = "/api/v1/reports/inventory-turnover/export";
    private const string Xem = "eCommerce.Reports";
    private const string XemKenh = "eCommerce.Reports.ChannelPerformance";
    private const string XemTon = "eCommerce.Reports.InventoryTurnover";
    private const string Xuat = "eCommerce.Reports.Export";
    private const string Lai = "eCommerce.Reports.GrossMargin";

    private static readonly string[] CotKenh =
    [
        "Ngày", "Kênh", "Shop", "Đơn tạo trong ngày", "Đơn huỷ phát sinh trong ngày", "Đơn hoàn phát sinh trong ngày", "SL bán",
        "Doanh thu gộp", "Giảm giá", "Thuế", "Phí sàn dự kiến", "Phí sàn thực tế", "Doanh thu ròng", "Tiền đã hoàn trong ngày",
        "Số đơn tính doanh thu", "AOV", "Phí ship thu"
    ];

    private static readonly string[] CotTon =
    [
        "Mã kho", "Tên kho", "SKU", "Tồn đầu kỳ", "Tồn cuối kỳ", "Tồn bình quân", "Vòng quay", "Ngày tồn kho", "Phân loại",
        "Số ngày có số"
    ];

    private static readonly string[] CotCuoi = ["Ghi chú", "Mã lượt tổng hợp (RunId)"];

    private readonly TraHangHttpFixture _fx;

    public Rep003XuatTepHttpTests(TraHangHttpFixture fx)
    {
        _fx = fx;
        // Host này chạy worker: làn tổng hợp thấy dòng gieo thẳng không có nguồn thì xoá, nên tắt làn trước khi gieo.
        fx.Ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value.BaoCaoTonKhoKenh = false;
    }

    private static DateOnly Ngay(int ngay) => new(2025, 4, ngay);

    private static RptChannelDailyPerformance O(
        Guid? tenant, DateOnly ngay, string kenh, decimal rong, decimal hoan, decimal? lg2, Guid runId)
        => new(
            Guid.NewGuid(), tenant, ngay,
            new SoOKenh(
                kenh, null, 2, 0, 0, 3m, 2, rong + 20m, 15m, 8m, 30m, null, rong, hoan, rong / 2m, lg2 + 11m, lg2, 0, 0,
                lg2 is null, false, false, 0),
            DateTime.UtcNow, runId);

    private async Task TrongUowAsync(Func<IServiceProvider, Task> viec, Guid? tenant = null)
    {
        using var scope = _fx.Ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await viec(sp);
        await uow.CompleteAsync();
    }

    private Task GieoOAsync(Guid? tenant, params RptChannelDailyPerformance[] o)
        => TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().InsertManyAsync(o), tenant);

    private static async Task<DocTepXlsx> DocTepAsync(HttpResponseMessage phanHoi)
    {
        var noiDung = await phanHoi.Content.ReadAsByteArrayAsync();
        Assert.True(phanHoi.StatusCode == HttpStatusCode.OK, $"HTTP {(int)phanHoi.StatusCode} {System.Text.Encoding.UTF8.GetString(noiDung)}");
        Assert.Equal(ReportingConsts.XlsxContentType, phanHoi.Content.Headers.ContentType!.MediaType);
        Assert.EndsWith(".xlsx", phanHoi.Content.Headers.ContentDisposition!.FileName!.Trim('"'), StringComparison.Ordinal);

        return new DocTepXlsx(noiDung);
    }

    private async Task<HttpStatusCode> MaAsync(string duong, params string[] quyen)
    {
        var client = await _fx.NguoiDungAsync(quyen);
        return (await client.PostAsJsonAsync(duong, new { })).StatusCode;
    }

    [Fact]
    public async Task TC44_D766_ii_xuat_tep_qua_HTTP__401__thieu_mot_trong_ba_quyen_403__du_200()
    {
        foreach (var (duong, xemDung, xemKhac) in new[] { (Kenh, XemKenh, XemTon), (TonKho, XemTon, XemKenh) })
        {
            Assert.Equal((duong, HttpStatusCode.Unauthorized), (duong, (await _fx.AnDanh().PostAsJsonAsync(duong, new { })).StatusCode));

            string[][] thieu =
            [
                [Xem, Xuat],                    // chỉ có quyền xuất
                [Xem, xemDung],                 // chỉ có quyền xem
                [Xem, xemDung, Lai],
                [xemDung, Xuat],                // thiếu quyền của class
                [Xem, xemKhac, Xuat]            // quyền xem của báo cáo kia
            ];

            foreach (var quyen in thieu)
            {
                Assert.Equal((duong, string.Join(",", quyen), HttpStatusCode.Forbidden),
                    (duong, string.Join(",", quyen), await MaAsync(duong, quyen)));
            }

            Assert.Equal((duong, HttpStatusCode.OK), (duong, await MaAsync(duong, Xem, xemDung, Xuat)));
        }
    }

    [Fact]
    public async Task Tep_kenh__cot_lai_gop_theo_quyen__tien_hoan_va_tong__thieu_gia_von_la_chu__khong_lo_tenant_khac()
    {
        var than = new { tuNgay = "2025-04-01", denNgay = "2025-04-02" };
        var luot = Guid.NewGuid();
        await GieoOAsync(null, O(null, Ngay(1), "web", 100000m, 50000m, 7m, luot), O(null, Ngay(2), "web", 200000m, 0m, null, luot));
        var tenantKhac = Guid.NewGuid();
        await GieoOAsync(tenantKhac, O(tenantKhac, Ngay(1), "kenh-tenant-khac", 999m, 999m, 1m, Guid.NewGuid()));

        // TC-59 phần tệp: người không có `GrossMargin`.
        var khongLai = await _fx.NguoiDungAsync(Xem, XemKenh, Xuat);
        var tep = await DocTepAsync(await khongLai.PostAsJsonAsync(Kenh, than));

        Assert.Equal([.. CotKenh, .. CotCuoi], tep.TieuDe);
        Assert.Equal(3, tep.Bang.Count);
        Assert.Equal("Tổng", tep.Bang[2]["Ngày"].GiaTri);
        Assert.Equal([50000m, 0m, 50000m], tep.Bang.Select(x => DocTepXlsx.So(x["Tiền đã hoàn trong ngày"])));
        Assert.Equal([100000m, 200000m, 300000m], tep.Bang.Select(x => DocTepXlsx.So(x["Doanh thu ròng"])));
        Assert.Contains(tep.MoiO, x => x.Contains("đã gồm thuế; chưa trừ vào doanh thu ròng và lãi gộp; có thể là của đơn bán ngày trước", StringComparison.Ordinal));
        Assert.DoesNotContain(tep.MoiO, x => x.Contains("sau hoàn", StringComparison.OrdinalIgnoreCase) || x.Contains('%'));
        Assert.DoesNotContain(tep.MoiO, x => x.StartsWith("Lãi gộp", StringComparison.Ordinal));
        Assert.Equal((true, "—"), tep.Bang[0]["Phí sàn thực tế"]);
        Assert.DoesNotContain(tep.MoiO, x => x.Contains("kenh-tenant-khac", StringComparison.Ordinal));
        Assert.Equal([luot.ToString(), luot.ToString()], tep.Bang.Take(2).Select(x => x["Mã lượt tổng hợp (RunId)"].GiaTri));

        // Có quyền lãi gộp; một ngày thiếu giá vốn thì ô và tổng là chữ (TC-39 (iv)).
        var coLai = await DocTepAsync(await (await _fx.AdminAsync()).PostAsJsonAsync(Kenh, than));
        Assert.Equal([.. CotKenh, "Lãi gộp 1 (trước phí)", "Lãi gộp 2 (sau phí)", .. CotCuoi], coLai.TieuDe);
        Assert.Equal(7m, DocTepXlsx.So(coLai.Bang[0]["Lãi gộp 2 (sau phí)"]));
        Assert.Equal((true, "—"), coLai.Bang[1]["Lãi gộp 2 (sau phí)"]);
        Assert.Equal((true, "—"), coLai.Bang[2]["Lãi gộp 2 (sau phí)"]);
        Assert.Contains("thiếu giá vốn ở 1 ô", coLai.Bang[2]["Ghi chú"].GiaTri, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.BadRequest, (await khongLai.PostAsJsonAsync(Kenh, new { tuNgay = "2999-01-01" })).StatusCode);
    }

    [Fact]
    public async Task Tep_ton_kho__cot_gia_von_theo_quyen__o_thieu_la_chu__chuoi_giong_cong_thuc_la_chu__khong_lo_tenant_khac()
    {
        var ky = new KyVongQuay(LoaiKyVongQuay.Thang, new(2025, 3, 1), new(2025, 3, 31));
        var kho = Guid.NewGuid();
        var luot = Guid.NewGuid();
        const string skuLa = "=HYPERLINK(\"http://x\")<&>";

        RptInventoryTurnover Dong(Guid? tenant, string sku, decimal? giaTri) => new(
            Guid.NewGuid(), tenant, ky,
            new DongVongQuay(
                kho, sku, 7m, 5m, 6m, giaTri is null ? null : 7m, giaTri is null ? null : giaTri + 3m, giaTri,
                giaTri is null ? null : 0.5m, giaTri is null ? null : 62, MovementClass.Unclassified, 31),
            luot);

        await TrongUowAsync(sp => sp.GetRequiredService<ICongGhiVongQuay>().ChenAsync([Dong(null, skuLa, 10m), Dong(null, "ZZ-THIEU", null)]));
        var tenantKhac = Guid.NewGuid();
        await TrongUowAsync(sp => sp.GetRequiredService<ICongGhiVongQuay>().ChenAsync([Dong(tenantKhac, "SKU-TENANT-KHAC", 10m)]), tenantKhac);
        var than = new { loaiKy = (int)LoaiKyVongQuay.Thang, ngay = "2025-03-10" };

        var khongGiaVon = await _fx.NguoiDungAsync(Xem, XemTon, Xuat);
        var tep = await DocTepAsync(await khongGiaVon.PostAsJsonAsync(TonKho, than));

        Assert.Equal([.. CotTon, .. CotCuoi], tep.TieuDe);
        Assert.Equal(3, tep.Bang.Count);
        Assert.Equal((true, skuLa), tep.Bang[0]["SKU"]);
        Assert.Equal((true, "—"), tep.Bang[1]["Vòng quay"]);
        Assert.Equal((true, "—"), tep.Bang[1]["Ngày tồn kho"]);
        Assert.DoesNotContain(tep.MoiO, x => x.Contains("TENANT-KHAC", StringComparison.Ordinal));

        var coGiaVon = await DocTepAsync(await (await _fx.AdminAsync()).PostAsJsonAsync(TonKho, than));
        string[] cotTien = ["Giá vốn hàng bán (VND)", "Giá trị tồn đầu kỳ (VND)", "Giá trị tồn cuối kỳ (VND)"];
        Assert.Equal([.. CotTon, .. cotTien, .. CotCuoi], coGiaVon.TieuDe);
        Assert.Equal(10m, DocTepXlsx.So(coGiaVon.Bang[0]["Giá trị tồn cuối kỳ (VND)"]));

        foreach (var cot in cotTien)
        {
            Assert.Equal((true, "—"), coGiaVon.Bang[1][cot]);
            Assert.Equal((true, "—"), coGiaVon.Bang[2][cot]);
        }

        Assert.Contains("chưa có giá vốn", coGiaVon.Bang[1]["Ghi chú"].GiaTri, StringComparison.Ordinal);
        Assert.Contains("Thiếu giá vốn ở 1 dòng", coGiaVon.Bang[2]["Ghi chú"].GiaTri, StringComparison.Ordinal);
        Assert.Equal(luot.ToString(), coGiaVon.Bang[0]["Mã lượt tổng hợp (RunId)"].GiaTri);
    }
}

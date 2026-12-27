using eCommerce.Pos;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` (`WP-32` lát 2e) — đường đọc lãi gộp trên PostgreSQL thật: job ghi fact và ô, `GetGrossMarginAsync` /
/// `GetDataQualityAsync` đọc lại (câu `GroupBy` chạy ở DB, quyền `Reports.GrossMargin` của `admin` do seed cấp).
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static int _soNgayLaiGop;

    /// <summary>Vùng ngày riêng của các ca đọc: đọc theo khoảng nên không được lẫn dữ liệu của ca khác.</summary>
    private static DateOnly NgayLaiGop() => new DateOnly(2023, 1, 10).AddDays(3 * Interlocked.Increment(ref _soNgayLaiGop));

    private async Task HoaDonLeAsync(DateOnly ngay, params (string Sku, decimal SoLuong, decimal DonGia)[] dong)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var hoaDon = new RetailBill(id, "R2E-" + id.ToString("N")[..16], Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            hoaDon.HoanTat(
                [.. dong.Select(x => new RetailBillLine(Guid.NewGuid(), id, x.Sku, x.SoLuong, x.DonGia))],
                [new RetailBillPayment(Guid.NewGuid(), id, RetailPaymentMethod.Cash, dong.Sum(x => x.SoLuong * x.DonGia))]);

            await sp.GetRequiredService<IRepository<RetailBill, Guid>>().InsertAsync(hoaDon);
            await sp.GetRequiredService<IRepository<RetailBillLine, Guid>>().InsertManyAsync(hoaDon.Lines);
            return true;
        });

        await SuaAsync("""update "PosRetailBills" set "CreationTime" = $2 where "Id" = $1""",
            id, ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));
    }

    private Task<GrossMarginReportDto> LaiGopAsync(GrossMarginInput input)
        => TrongUowAsync(sp => sp.GetRequiredService<IReportAppService>().GetGrossMarginAsync(input));

    private static GrossMarginInput Khoang(DateOnly tu, DateOnly? den = null) => new() { TuNgay = tu, DenNgay = den ?? tu };

    private Task<DataQualityReportDto> ChatLuongAsync(DateOnly tu, DateOnly den)
        => TrongUowAsync(sp => sp.GetRequiredService<IReportAppService>()
            .GetDataQualityAsync(new DataQualityInput { TuNgay = tu, DenNgay = den }));

    /// <summary>Đưa ô và fact của ngày về dạng trước `WP-32`: năm cột phí trống, giá vốn trống với `CostMissing` mặc định.</summary>
    private async Task GiaLapOCuAsync(DateOnly ngay)
    {
        await SuaAsync(
            """
            update "RptAggDailySales" set "ChannelFeeAmount" = null, "ShippingFeeActualAmount" = null,
                "SettlementPendingCount" = null, "ShippingFeeMissingCount" = null, "ChannelFeeMissingCount" = null
            where "BusinessDate" = $1
            """, ngay);
        await SuaAsync(
            """update "RptFactSalesLines" set "CostUnitAmount" = null, "CostMissing" = true where "BusinessDate" = $1""", ngay);
    }

    /// <summary>`D-714` ⑥ (ii): thành tiền dòng `0,333 × 10.001` có ba số lẻ lúc bán, cột DB giữ hai.</summary>
    [Fact]
    public async Task D714_ii_ba_hoa_don_0_333_x_10001__RevenueNet_9990_99_bang_tong_SKU__cau_noi_lech_0()
    {
        var ngay = NgayLaiGop();

        for (var i = 0; i < 3; i++)
        {
            await HoaDonLeAsync(ngay, ("R2E-LE", 0.333m, 10_001m));
        }

        await GieoGiaVonAsync(ngay, "R2E-LE", 1_001m);
        Assert.Equal(3, await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay)));

        var kq = await LaiGopAsync(Khoang(ngay));

        Assert.Equal(9_990.99m, kq.RevenueNet);
        var hang = Assert.Single(kq.HangSku);
        Assert.Equal((9_990.99m, 0.999m), (hang.LineAmountTotal, hang.Quantity));
        Assert.Equal(999m, kq.CostAmount);   // 3 × tròn(0,333 × 1.001 = 333,333)
        Assert.Equal(8_991.99m, kq.GrossProfitAmount);
        var cau = kq.CauNoi!;
        Assert.Equal(
            cau.GrossProfitAmount,
            cau.TongLineGrossMarginAmount - cau.DocumentDiscountTotal - cau.ChannelFeeAmount - cau.ShippingFeeActualAmount);
        Assert.Equal(kq.GrossProfitAmount, cau.GrossProfitAmount);
    }

    /// <summary>Nhóm `GroupBy` ở DB: đơn giá trống, số lượng khác nhau, hai nguồn; phân trang không đổi tổng.</summary>
    [Fact]
    public async Task TC50_TC87_GroupBy_that__phan_trang_va_loc_nguon__tong_khong_doi()
    {
        var ngay = NgayLaiGop();
        await HoaDonLeAsync(ngay, ("R2E-A", 0.5m, 4_000m), ("R2E-B", 1m, 9_000m));
        await HoaDonLeAsync(ngay, ("R2E-A", 0.5m, 4_000m), ("R2E-C", 2m, 1_000m));
        await HoaDonLeAsync(ngay, ("R2E-A", 0.5m, 4_000m));
        await GieoDonAsync(ngay, soDong: 1);
        await GieoGiaVonAsync(ngay, "R2E-A", 1_001m);
        await GieoGiaVonAsync(ngay, "R2E-B", 5_000m);
        await GieoGiaVonAsync(ngay, "R2E-C", 100m);
        await GieoGiaVonAsync(ngay, "R2B-0", 70_000m);
        await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay));

        var tatCa = await LaiGopAsync(Khoang(ngay));

        // Giá vốn A: ba dòng 0,5 × 1.001, mỗi dòng tròn 501 (làm tròn ở tổng ra 1.502).
        Assert.Equal(1_503m + 5_000m + 200m + 70_000m, tatCa.CostAmount);
        Assert.Equal(["R2B-0", "R2E-B", "R2E-A", "R2E-C"], tatCa.HangSku.Select(x => x.Sku));
        Assert.Equal((4, false), (tatCa.TongSoSku, tatCa.CostMissing));
        Assert.Equal(tatCa.RevenueNet - tatCa.CostAmount!.Value, tatCa.GrossProfitAmount);
        Assert.Equal(tatCa.GrossProfitAmount, tatCa.CauNoi!.TongLineGrossMarginAmount);

        var ghep = new List<string>();

        for (var skip = 0; skip < 4; skip += 3)
        {
            var input = Khoang(ngay);
            (input.SkipCount, input.MaxResultCount) = (skip, 3);
            var trang = await LaiGopAsync(input);
            ghep.AddRange(trang.HangSku.Select(x => x.Sku));

            Assert.Equal((tatCa.RevenueNet, tatCa.CostAmount, tatCa.GrossProfitAmount, 4),
                (trang.RevenueNet, trang.CostAmount, trang.GrossProfitAmount, trang.TongSoSku));
            Assert.Equal(tatCa.CauNoi.GrossProfitAmount, trang.CauNoi!.GrossProfitAmount);
        }

        Assert.Equal(tatCa.HangSku.Select(x => x.Sku), ghep);

        var banLe = Khoang(ngay);
        (banLe.Nguon, banLe.TheoThang) = (NguonBaoCao.BanLe, true);
        var kq = await LaiGopAsync(banLe);
        Assert.Equal((17_000m, 6_703m, 0), (kq.RevenueNet, kq.CostAmount!.Value, kq.OrderDocumentCount));
        Assert.Equal(10_297m, Assert.Single(kq.Diem).GrossProfitAmount);
    }

    [Fact]
    public async Task TC86_thieu_gia_von__khong_bat_buoc_tra_so_trong__bat_buoc_0018()
    {
        var ngay = NgayLaiGop();
        await HoaDonLeAsync(ngay, ("R2E-CO", 1m, 9_000m), ("R2E-THIEU", 1m, 1_000m));
        await GieoGiaVonAsync(ngay, "R2E-CO", 5_000m);
        await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay));

        var kq = await LaiGopAsync(Khoang(ngay));
        Assert.Equal((true, null, null, 10_000m), (kq.CostMissing, kq.CostAmount, kq.GrossProfitAmount, kq.RevenueNet));
        Assert.Equal(1, (await ChatLuongAsync(ngay, ngay)).CostMissingCount);

        var input = Khoang(ngay);
        input.BatBuocCoGiaVon = true;
        Assert.Equal("eCommerce:Reports:0018", (await Assert.ThrowsAsync<BusinessException>(() => LaiGopAsync(input))).Code);
    }

    /// <summary>TC-79 và vế `BatBuocCoGiaVon` của TC-86 với ô phí `NULL` trong DB thật.</summary>
    [Fact]
    public async Task TC79_o_cu_ky_chot_va_ky_mo_va_dong_thieu_gia_that__ba_co__dem_1__aggregate_ky_chot_0011()
    {
        var (d, e, f) = (NgayLaiGop(), NgayLaiGop(), NgayLaiGop());

        foreach (var (ngay, sku) in new[] { (d, "R2E-D"), (e, "R2E-E"), (f, "R2E-F") })
        {
            await HoaDonLeAsync(ngay, (sku, 1m, 10_000m));
            await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay));
        }

        await TrongUowAsync(sp => ChotAsync(sp, d));
        await GiaLapOCuAsync(d);
        await GiaLapOCuAsync(e);

        var chiD = Khoang(d);
        chiD.BatBuocCoGiaVon = true;
        var kqD = await LaiGopAsync(chiD);
        Assert.Equal((true, false, false), (kqD.ReadModelBeforeGrossMargin, kqD.FeesNotAggregated, kqD.CostMissing));
        Assert.Equal((null, null, 10_000m), (kqD.GrossProfitAmount, kqD.CostAmount, kqD.RevenueNet));
        var hang = Assert.Single(kqD.HangSku);
        Assert.Equal((null, null, false), (hang.CostAmount, hang.LineGrossMarginAmount, hang.CostMissing));

        var chiE = Khoang(e);
        chiE.BatBuocCoGiaVon = true;
        var kqE = await LaiGopAsync(chiE);
        Assert.Equal((false, true, false), (kqE.ReadModelBeforeGrossMargin, kqE.FeesNotAggregated, kqE.CostMissing));

        var ca3 = await LaiGopAsync(Khoang(d, f));
        Assert.Equal((true, true, true), (ca3.ReadModelBeforeGrossMargin, ca3.FeesNotAggregated, ca3.CostMissing));
        Assert.Equal((30_000m, null), (ca3.RevenueNet, ca3.ShippingFeeMissingCount));

        var chatLuong = await ChatLuongAsync(d, f);
        Assert.Equal((1, 0), (chatLuong.CostMissingCount, chatLuong.ShippingFeeMissingCount));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(sp => sp
            .GetRequiredService<IReportAppService>()
            .ChayTongHopAsync(new ChayTongHopInput { TuNgay = d, DenNgay = d, GhiAnhTonKho = false })));
        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(10_000m, (await LaiGopAsync(Khoang(d))).RevenueNet);
    }

    [Fact]
    public async Task TC77_tong_hop_lai_cung_khoang__phi_tung_o_va_lai_gop_khong_doi__dong_thue_trong_va_phi_thieu_duoc_dem()
    {
        var ngay = NgayLaiGop();
        var donSan = await GieoDonAsync(ngay, soDong: 1);
        await GieoDonAsync(ngay, soDong: 1);
        await SuaAsync(
            """
            update "OrdOrders" set "ChannelFeeAmount" = 20000, "ShippingFeeActual" = 15000, "ChannelShopId" = gen_random_uuid()
            where "Id" = $1
            """, donSan);
        await GieoGiaVonAsync(ngay, "R2B-0", 60_000m);
        await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.Rebuild, ngay));
        var lan1 = await LaiGopAsync(Khoang(ngay));

        await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay));
        var lan2 = await LaiGopAsync(Khoang(ngay));

        Assert.Equal((20_000m, 15_000m, 45_000m), (lan1.ChannelFeeAmount!.Value, lan1.ShippingFeeActualAmount!.Value, lan1.GrossProfitAmount!.Value));
        Assert.Equal(
            (lan1.ChannelFeeAmount, lan1.ShippingFeeActualAmount, lan1.GrossProfitAmount, lan1.RevenueNet, lan1.CostAmount),
            (lan2.ChannelFeeAmount, lan2.ShippingFeeActualAmount, lan2.GrossProfitAmount, lan2.RevenueNet, lan2.CostAmount));
        Assert.Equal((true, 1, 0, 2), (lan2.SettlementPending, lan2.ShippingFeeMissingCount, lan2.ChannelFeeMissingCount, lan2.OrderDocumentCount));

        var chatLuong = await ChatLuongAsync(ngay, ngay);
        Assert.Equal((0, 2, 1, 1, 0),
            (chatLuong.CostMissingCount, chatLuong.TaxSnapshotMissingCount, chatLuong.SettlementPendingCount,
                chatLuong.ShippingFeeMissingCount, chatLuong.ChannelFeeMissingCount));
    }
}

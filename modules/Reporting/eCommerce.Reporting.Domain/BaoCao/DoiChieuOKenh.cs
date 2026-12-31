namespace eCommerce.Reporting;

/// <summary>
/// **ĐỐI CHIẾU Ô HIỆU SUẤT KÊNH CỦA MỘT NGÀY** (`REP-003-arch` §5.6): hàm thuần, hai phép so.
///
/// 1. Ô tính lại so với ô đang lưu, mọi cột số và cờ, TRỪ `CodUnreconciled` (`D-726` (2)) và `UnclassifiedTaxSkuCount`
///    (`D-747` (4)): hai cột là nhãn, đổi sau khi chốt kỳ là việc thường ngày.
/// 2. Σ kênh so với ô doanh thu nguồn `DonHang` (`RptAggDailySales`): doanh thu, số đơn, hai phí, hai số đếm.
///
/// `ExpectedValue` là số nguồn (ô tính lại, hoặc ô doanh thu), `ActualValue` là số của bảng kênh.
/// </summary>
public static class DoiChieuOKenh
{
    private const RepProjection PhepChieu = RepProjection.HieuSuatKenh;

    private const string KhongShop = "-";

    private sealed record Cot(string Ten, RepMismatchKind Loai, Func<SoOKenh, decimal?> Doc);

    private static readonly Cot[] CacCot =
    [
        new(nameof(SoOKenh.GrossOrders), RepMismatchKind.SoChungTu, x => x.GrossOrders),
        new(nameof(SoOKenh.CancelledOrders), RepMismatchKind.SoChungTu, x => x.CancelledOrders),
        new(nameof(SoOKenh.ReturnedOrders), RepMismatchKind.SoChungTu, x => x.ReturnedOrders),
        new(nameof(SoOKenh.RevenueOrderCount), RepMismatchKind.SoChungTu, x => x.RevenueOrderCount),
        new(nameof(SoOKenh.ShippingFeeMissingCount), RepMismatchKind.SoChungTu, x => x.ShippingFeeMissingCount),
        new(nameof(SoOKenh.ChannelFeeMissingCount), RepMismatchKind.SoChungTu, x => x.ChannelFeeMissingCount),
        new(nameof(SoOKenh.UnitsSold), RepMismatchKind.SoLuong, x => x.UnitsSold),
        new(nameof(SoOKenh.GrossRevenueAmount), RepMismatchKind.DoanhThu, x => x.GrossRevenueAmount),
        new(nameof(SoOKenh.DiscountAmount), RepMismatchKind.DoanhThu, x => x.DiscountAmount),
        new(nameof(SoOKenh.NetRevenueAmount), RepMismatchKind.DoanhThu, x => x.NetRevenueAmount),
        new(nameof(SoOKenh.TaxAmount), RepMismatchKind.GiaTri, x => x.TaxAmount),
        new(nameof(SoOKenh.ShippingCollectedAmount), RepMismatchKind.GiaTri, x => x.ShippingCollectedAmount),
        new(nameof(SoOKenh.ChannelFeeEstimatedAmount), RepMismatchKind.GiaTri, x => x.ChannelFeeEstimatedAmount),
        new(nameof(SoOKenh.RefundAmount), RepMismatchKind.GiaTri, x => x.RefundAmount),
        new(nameof(SoOKenh.AovAmount), RepMismatchKind.GiaTri, x => x.AovAmount),
        new(nameof(SoOKenh.GrossMargin1Amount), RepMismatchKind.GiaTri, x => x.GrossMargin1Amount),
        new(nameof(SoOKenh.GrossMargin2Amount), RepMismatchKind.GiaTri, x => x.GrossMargin2Amount),
        new(nameof(SoOKenh.CostMissing), RepMismatchKind.GiaTri, x => x.CostMissing ? 1m : 0m),
        new(nameof(SoOKenh.SettlementPending), RepMismatchKind.GiaTri, x => x.SettlementPending ? 1m : 0m)
    ];

    /// <param name="nguon">Ô tính lại bằng đúng hàm của bộ ghi.</param>
    /// <param name="phiShipTra">Σ phí ship thực trả của các đơn có fact trong ngày.</param>
    /// <param name="dangLuu">Mọi ô kênh đang lưu của ngày.</param>
    /// <param name="doanhThu">Ô doanh thu nguồn `DonHang` của ngày; trống = ngày không có đơn nào ghi nhận.</param>
    public static IReadOnlyList<LechSo> So(
        IReadOnlyList<SoOKenh> nguon, decimal phiShipTra, IReadOnlyList<RptChannelDailyPerformance> dangLuu,
        RptAggDailySales? doanhThu)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(dangLuu);

        var lech = new List<LechSo>();
        var tinhLai = nguon.Select(SoSanhOKenh.TronTheoCot).ToDictionary(x => (x.ChannelCode, x.ChannelShopId));
        var dangCo = dangLuu.ToDictionary(x => (x.ChannelCode, x.ChannelShopId));

        foreach (var khoa in tinhLai.Keys.Union(dangCo.Keys)
                     .OrderBy(x => x.ChannelCode, StringComparer.Ordinal).ThenBy(x => x.ChannelShopId))
        {
            var o = dangCo.GetValueOrDefault(khoa);
            var moi = tinhLai.GetValueOrDefault(khoa) ?? ORong(khoa.ChannelCode, khoa.ChannelShopId);
            var cu = o is null ? ORong(khoa.ChannelCode, khoa.ChannelShopId) : SoSanhOKenh.TronTheoCot(SoSanhOKenh.Doc(o));
            var dau = $"{khoa.ChannelCode}:{khoa.ChannelShopId?.ToString("N") ?? KhongShop}:";

            foreach (var cot in CacCot)
            {
                Them(cot.Loai, dau + cot.Ten, cot.Doc(moi), cot.Doc(cu));
            }

            // Chưa có nguồn đối soát sàn nên bộ ghi luôn để trống cột này.
            Them(
                RepMismatchKind.GiaTri, dau + nameof(RptChannelDailyPerformance.ChannelFeeActualAmount), null,
                o?.ChannelFeeActualAmount);
        }

        SoTongKenh();

        return lech;

        void SoTongKenh()
        {
            ThemTong(
                RepMismatchKind.DoanhThu, nameof(SoOKenh.NetRevenueAmount), doanhThu?.Revenue ?? 0m,
                Tron(dangLuu.Sum(x => x.NetRevenueAmount)));
            ThemTong(
                RepMismatchKind.SoChungTu, nameof(SoOKenh.RevenueOrderCount), doanhThu?.DocumentCount ?? 0,
                dangLuu.Sum(x => x.RevenueOrderCount));

            // Ô doanh thu có từ trước khi có cột phí mang `null`: chưa biết, không phải `0`, nên không so.
            if (doanhThu is null || doanhThu.ChannelFeeAmount is not null)
            {
                ThemTong(
                    RepMismatchKind.GiaTri, nameof(SoOKenh.ChannelFeeEstimatedAmount), doanhThu?.ChannelFeeAmount ?? 0m,
                    Tron(dangLuu.Sum(x => x.ChannelFeeEstimatedAmount ?? 0m)));
            }

            if (doanhThu is null || doanhThu.ShippingFeeActualAmount is not null)
            {
                ThemTong(
                    RepMismatchKind.GiaTri, nameof(RptAggDailySales.ShippingFeeActualAmount),
                    doanhThu?.ShippingFeeActualAmount ?? 0m, Tron(phiShipTra));
            }

            if (doanhThu is null || doanhThu.ShippingFeeMissingCount is not null)
            {
                ThemTong(
                    RepMismatchKind.SoChungTu, nameof(SoOKenh.ShippingFeeMissingCount), doanhThu?.ShippingFeeMissingCount ?? 0,
                    dangLuu.Sum(x => x.ShippingFeeMissingCount));
            }

            if (doanhThu is null || doanhThu.ChannelFeeMissingCount is not null)
            {
                ThemTong(
                    RepMismatchKind.SoChungTu, nameof(SoOKenh.ChannelFeeMissingCount), doanhThu?.ChannelFeeMissingCount ?? 0,
                    dangLuu.Sum(x => x.ChannelFeeMissingCount));
            }
        }

        void ThemTong(RepMismatchKind loai, string cot, decimal soNguon, decimal soKenh)
            => Them(loai, "agg:" + cot, soNguon, soKenh);

        void Them(RepMismatchKind loai, string factKey, decimal? soNguon, decimal? soKenh)
        {
            // Hai vế cùng trống là khớp; đúng một vế trống là lệch.
            if (Nullable.Compare(soNguon, soKenh) != 0)
            {
                lech.Add(new LechSo(PhepChieu, loai, factKey, soNguon, soKenh));
            }
        }
    }

    /// <summary>Thang của cột `numeric(18,2)` bên ô doanh thu.</summary>
    private static decimal Tron(decimal so) => Math.Round(so, 2, MidpointRounding.AwayFromZero);

    /// <summary>Vế không có ô: số đếm và tiền bằng `0`, cột cho trống thì trống.</summary>
    private static SoOKenh ORong(string kenh, Guid? shop) => new(
        kenh, shop, 0, 0, 0, 0m, 0, 0m, 0m, 0m, 0m, null, 0m, 0m, null, null, null, 0, 0, false, false, false, 0);
}

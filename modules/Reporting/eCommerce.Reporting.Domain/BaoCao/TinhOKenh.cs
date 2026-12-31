using eCommerce.Kernel.Money;
using Volo.Abp;

namespace eCommerce.Reporting;

/// <summary>Một dòng fact `DonHang` của ngày.</summary>
public sealed record DongFactKenh(Guid OrderId, string Sku, decimal SoLuong, decimal ThanhTien, decimal Thue, decimal? DonGiaVon);

/// <summary>Số cấp đơn của một đơn có fact trong ngày.</summary>
public sealed record DonKenh(
    Guid OrderId,
    string ChannelCode,
    Guid? ChannelShopId,
    decimal ChietKhau,
    decimal PhiShipThu,
    decimal? PhiSan,
    decimal? PhiShipTra,
    decimal? Cod,
    ReconciliationStatus DoiSoat);

public enum LoaiSuKienKenh
{
    Tao = 0,
    Huy = 1,
    Hoan = 2
}

/// <summary>Một sự kiện đếm đơn đã được xếp vào ngày đang tính (<see cref="NgayDemSuKien"/>).</summary>
public sealed record SuKienKenh(string ChannelCode, Guid? ChannelShopId, LoaiSuKienKenh Loai);

/// <summary>Một khoản hoàn thành công đã được xếp vào ngày đang tính.</summary>
public sealed record TienHoanKenh(string ChannelCode, Guid? ChannelShopId, decimal SoTien);

/// <summary>
/// Mọi cột số và cờ của một ô (ngày, kênh, shop). Phí sàn thực tế không có mặt: chưa có nguồn đối soát sàn nên luôn trống.
/// So bằng giá trị: hai ô bằng nhau là hai ô ghi ra cùng số.
/// </summary>
public sealed record SoOKenh(
    string ChannelCode,
    Guid? ChannelShopId,
    int GrossOrders,
    int CancelledOrders,
    int ReturnedOrders,
    decimal UnitsSold,
    int RevenueOrderCount,
    decimal GrossRevenueAmount,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingCollectedAmount,
    decimal? ChannelFeeEstimatedAmount,
    decimal NetRevenueAmount,
    decimal RefundAmount,
    decimal? AovAmount,
    decimal? GrossMargin1Amount,
    decimal? GrossMargin2Amount,
    int ShippingFeeMissingCount,
    int ChannelFeeMissingCount,
    bool CostMissing,
    bool SettlementPending,
    bool CodUnreconciled,
    int UnclassifiedTaxSkuCount);

/// <summary>
/// **TÍNH Ô HIỆU SUẤT KÊNH CỦA MỘT NGÀY** (`REP-003-arch` §5.5): hàm thuần. Nhóm tiền theo fact đã commit (`D-720`), nhóm đếm và
/// tiền hoàn theo sự kiện đã xếp ngày; một ô có thể chỉ có một trong hai nhóm.
/// </summary>
public static class TinhOKenh
{
    /// <summary>Số chữ số lẻ của cột `AovAmount`: làm tròn ở đây để số trong bộ nhớ bằng số DB giữ.</summary>
    private const int SoLeAov = 4;

    /// <param name="loaiKenh">Mã kênh → loại, từ danh mục kênh.</param>
    /// <param name="skuChuaPhanLoai">SKU của nhóm tiền chưa phân loại thuế tại ngày của ô (`D-747`).</param>
    /// <exception cref="BusinessException">`0005` đơn có fact mà không đọc được; `0001` kênh không có trong danh mục.</exception>
    public static IReadOnlyList<SoOKenh> Tinh(
        IReadOnlyList<DongFactKenh> dong,
        IReadOnlyDictionary<Guid, DonKenh> don,
        IReadOnlyList<SuKienKenh> suKien,
        IReadOnlyList<TienHoanKenh> tienHoan,
        IReadOnlyDictionary<string, ChannelType> loaiKenh,
        IReadOnlySet<string> skuChuaPhanLoai,
        IRoundingPolicy lamTron)
    {
        ArgumentNullException.ThrowIfNull(dong);
        ArgumentNullException.ThrowIfNull(don);
        ArgumentNullException.ThrowIfNull(suKien);
        ArgumentNullException.ThrowIfNull(tienHoan);
        ArgumentNullException.ThrowIfNull(loaiKenh);
        ArgumentNullException.ThrowIfNull(skuChuaPhanLoai);
        ArgumentNullException.ThrowIfNull(lamTron);

        var dongCoDon = dong
            .Select(x => don.TryGetValue(x.OrderId, out var d)
                ? (Dong: x, Don: d)
                : throw new BusinessException(ReportingErrorCodes.DongMoCoi)
                    .WithData("chungTuId", x.OrderId)
                    .WithData("lyDo", "Dòng doanh thu của đơn không đọc được."))
            .ToList();

        var tien = dongCoDon.ToLookup(x => (x.Don.ChannelCode, x.Don.ChannelShopId));
        var dem = suKien.ToLookup(x => (x.ChannelCode, x.ChannelShopId));
        var hoan = tienHoan.ToLookup(x => (x.ChannelCode, x.ChannelShopId));

        return tien.Select(x => x.Key)
            .Union(dem.Select(x => x.Key))
            .Union(hoan.Select(x => x.Key))
            .OrderBy(x => x.ChannelCode, StringComparer.Ordinal)
            .ThenBy(x => x.ChannelShopId)
            .Select(khoa => TinhO(
                khoa.ChannelCode, khoa.ChannelShopId, tien[khoa].ToList(), dem[khoa].ToList(), hoan[khoa].Sum(x => x.SoTien),
                LoaiCua(loaiKenh, khoa.ChannelCode), skuChuaPhanLoai, lamTron))
            .ToList();
    }

    private static ChannelType LoaiCua(IReadOnlyDictionary<string, ChannelType> loaiKenh, string kenh)
        => loaiKenh.TryGetValue(kenh, out var loai)
            ? loai
            : throw new BusinessException(ReportingErrorCodes.NguonKhongHopLe)
                .WithData("kenh", kenh)
                .WithData("lyDo", "Kênh không có trong danh mục kênh.");

    private static SoOKenh TinhO(
        string kenh,
        Guid? shop,
        IReadOnlyList<(DongFactKenh Dong, DonKenh Don)> dong,
        IReadOnlyList<SuKienKenh> suKien,
        decimal tienHoan,
        ChannelType loai,
        IReadOnlySet<string> skuChuaPhanLoai,
        IRoundingPolicy lamTron)
    {
        var don = dong.Select(x => x.Don).DistinctBy(x => x.OrderId).ToList();

        var gop = Money.Vnd(dong.Sum(x => x.Dong.ThanhTien));
        var chietKhau = Money.Vnd(don.Sum(x => x.ChietKhau));
        var rong = gop - chietKhau;
        var giaVon = TinhLaiGop.GiaVon(dong.Select(x => new NhomGiaVon(x.Dong.SoLuong, x.Dong.DonGiaVon, 1)), lamTron);
        var phiSan = Tong(don, x => x.PhiSan);
        var laiGop1 = TinhLaiGop.LaiGop1(rong, giaVon);
        var laiGop2 = TinhLaiGop.LaiGop2(laiGop1, phiSan, Tong(don, x => x.PhiShipTra));

        return new SoOKenh(
            kenh,
            shop,
            suKien.Count(x => x.Loai == LoaiSuKienKenh.Tao),
            suKien.Count(x => x.Loai == LoaiSuKienKenh.Huy),
            suKien.Count(x => x.Loai == LoaiSuKienKenh.Hoan),
            dong.Sum(x => x.Dong.SoLuong),
            don.Count,
            gop.Amount,
            chietKhau.Amount,
            Money.Vnd(dong.Sum(x => x.Dong.Thue)).Amount,
            Money.Vnd(don.Sum(x => x.PhiShipThu)).Amount,
            phiSan?.Amount,
            rong.Amount,
            Money.Vnd(tienHoan).Amount,
            Aov(rong, don.Count),
            laiGop1?.Amount,
            laiGop2?.Amount,
            don.Count(x => x.PhiShipTra is null),
            don.Count(x => x.ChannelShopId is not null && x.PhiSan is null),
            giaVon is null,
            // Chưa có đối soát sàn: mọi ô có tiền của kênh sàn đều là tạm tính (`D-179`).
            loai == ChannelType.Marketplace && don.Count > 0,
            // Trống là CHƯA BIẾT, nên cũng tính là có thể còn tiền thu hộ (`D-726`).
            don.Any(x => x.Cod is not 0m
                && x.DoiSoat is ReconciliationStatus.AwaitingReconcile or ReconciliationStatus.Mismatched),
            dong.Select(x => x.Dong.Sku).Distinct(StringComparer.Ordinal).Count(skuChuaPhanLoai.Contains));
    }

    /// <summary>Một cài đặt cho AOV của ô và của số gộp (`D-574` (3)); không có đơn ⇒ trống.</summary>
    public static decimal? Aov(Money doanhThuRong, int soDon)
    {
        ArgumentNullException.ThrowIfNull(doanhThuRong);

        return soDon == 0 ? null : decimal.Round((doanhThuRong / soDon).Amount, SoLeAov, MidpointRounding.AwayFromZero);
    }

    /// <summary>Σ phí đã biết; không đơn nào có số ⇒ `null`, không ghi `0` thay "chưa biết".</summary>
    private static Money? Tong(IReadOnlyList<DonKenh> don, Func<DonKenh, decimal?> phi)
    {
        var daBiet = don.Select(phi).OfType<decimal>().ToList();

        return daBiet.Count == 0 ? null : Money.Vnd(daBiet.Sum());
    }
}

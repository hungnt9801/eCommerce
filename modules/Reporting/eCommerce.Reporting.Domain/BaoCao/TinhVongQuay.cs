using eCommerce.Kernel.Money;

namespace eCommerce.Reporting;

/// <summary>
/// Ba ngưỡng ngày tồn, cận trên tính cả: tới <see cref="Nhanh"/> là `Fast`, tới <see cref="TrungBinh"/> là `Moving`, tới
/// <see cref="Cham"/> là `Slow`, hơn nữa là `Dead`.
/// </summary>
public readonly record struct NguongLuanChuyen(int Nhanh, int TrungBinh, int Cham)
{
    public static readonly NguongLuanChuyen MacDinh = new(30, 90, 180);
}

/// <summary>Số cuối ngày của một dòng ảnh tồn.</summary>
public sealed record SoCuoiNgayKy(decimal SoLuong, decimal? GiaTri);

/// <summary>Phần ảnh tồn của một (kho, SKU) trong một kỳ.</summary>
/// <param name="SoNgayCoAnh">Số ngày trong kỳ có ảnh (BR-013).</param>
/// <param name="SaleQty">Σ `SaleQty` các ảnh trong kỳ (`D-185`).</param>
/// <param name="TruocKy">Ảnh cuối ngày `Tu − 1`; trống ⇒ không có.</param>
/// <param name="CuoiKy">Ảnh cuối ngày `Den`; trống ⇒ không có.</param>
/// <param name="TonDauNgayDau">`OpeningQty` của ngày đầu có ảnh trong kỳ; bắt buộc khi <paramref name="TruocKy"/> trống.</param>
/// <param name="TonCuoiNgayCuoi">`ClosingOnHand` của ngày cuối có ảnh trong kỳ; bắt buộc khi <paramref name="CuoiKy"/> trống.</param>
/// <param name="DauKyChuaBiet">Giá trị đầu kỳ chưa biết vì ảnh tồn bắt đầu giữa kỳ, kể cả khi tồn đầu bằng `0` (`D-753`).</param>
public sealed record TonTrongKy(
    Guid KhoId,
    string Sku,
    int SoNgayCoAnh,
    decimal SaleQty,
    SoCuoiNgayKy? TruocKy,
    SoCuoiNgayKy? CuoiKy,
    decimal? TonDauNgayDau = null,
    decimal? TonCuoiNgayCuoi = null,
    bool DauKyChuaBiet = false);

/// <summary>Một nhóm dòng bán của kỳ giống hệt nhau về kho, SKU, số lượng và đơn giá vốn. `KhoId` trống ⇒ chưa biết kho xuất.</summary>
public sealed record NhomBanKy(Guid? KhoId, string Sku, decimal SoLuong, decimal? DonGiaVon, int SoDong);

/// <summary>Số của một (kho, SKU) trong một kỳ, đã làm tròn theo thang cột.</summary>
public sealed record DongVongQuay(
    Guid KhoId,
    string Sku,
    decimal OpeningQty,
    decimal ClosingQty,
    decimal AverageQty,
    decimal? CogsAmount,
    decimal? OpeningValueAmount,
    decimal? ClosingValueAmount,
    decimal? TurnoverRatio,
    int? DaysOfInventory,
    MovementClass MovementClass,
    int CoveredDays)
{
    /// <summary>Một cờ, tất cả hoặc không (`D-576` (3)): ba số tiền cùng có hoặc cùng trống.</summary>
    public bool CostMissing => CogsAmount is null;
}

/// <summary>
/// **VÒNG QUAY VÀ NGÀY TỒN** (`rep-003` §5.2, `D-576`, `D-724`), hàm thuần. Bộ ghi và bộ so dùng chung đúng hàm này, nên cùng
/// một tập dòng.
/// </summary>
public static class TinhVongQuay
{
    /// <summary>Mọi (kho, SKU) có ít nhất một ảnh trong kỳ, xếp theo kho rồi SKU.</summary>
    public static IReadOnlyList<DongVongQuay> Tinh(
        KyVongQuay ky,
        IReadOnlyList<TonTrongKy> ton,
        IReadOnlyList<NhomBanKy> ban,
        NguongLuanChuyen nguong,
        IRoundingPolicy lamTron)
    {
        ArgumentNullException.ThrowIfNull(ky);
        ArgumentNullException.ThrowIfNull(ton);
        ArgumentNullException.ThrowIfNull(ban);
        ArgumentNullException.ThrowIfNull(lamTron);

        // Một dòng bán trống kho ⇒ không biết phần đó thuộc kho nào: mọi kho của SKU thiếu giá vốn (`D-724`).
        var skuThieuKho = ban.Where(x => x.KhoId is null).Select(x => x.Sku.Trim()).ToHashSet(StringComparer.Ordinal);
        var banTheoKho = ban.Where(x => x.KhoId is not null).ToLookup(x => (x.KhoId!.Value, x.Sku.Trim()));

        return ton
            .Where(x => x.SoNgayCoAnh > 0)
            .OrderBy(x => x.KhoId)
            .ThenBy(x => x.Sku, StringComparer.Ordinal)
            .Select(x =>
            {
                var sku = x.Sku.Trim();
                var openingQty = x.TruocKy?.SoLuong ?? x.TonDauNgayDau
                    ?? throw new InvalidOperationException($"Thiếu tồn đầu kỳ của SKU {sku}.");
                var closingQty = x.CuoiKy?.SoLuong ?? x.TonCuoiNgayCuoi
                    ?? throw new InvalidOperationException($"Thiếu tồn cuối kỳ của SKU {sku}.");

                // Không có ảnh ngày cuối kỳ thì không biết giá trị cuối kỳ, kể cả khi số lượng thấy lần cuối là `0`.
                var thieu = skuThieuKho.Contains(sku) || x.CuoiKy is null || x.DauKyChuaBiet;
                var cogs = thieu
                    ? null
                    : TinhLaiGop.GiaVon(
                        banTheoKho[(x.KhoId, sku)].Select(b => new NhomGiaVon(b.SoLuong, b.DonGiaVon, b.SoDong)), lamTron)?.Amount;

                return TinhDong(
                    x.KhoId, x.Sku, ky.SoNgay, x.SoNgayCoAnh, openingQty, x.TruocKy?.GiaTri, closingQty, x.CuoiKy?.GiaTri,
                    cogs, x.SaleQty, nguong);
            })
            .ToList();
    }

    /// <summary>Công thức của một dòng.</summary>
    /// <param name="soNgayKy">Số ngày của kỳ, mẫu của ngày tồn (không phải số ngày có ảnh, BR-013).</param>
    /// <param name="openingValue">Giá trị tồn đầu kỳ; trống mà số lượng khác `0` ⇒ thiếu giá vốn.</param>
    /// <param name="cogs">Giá vốn hàng bán của kỳ; trống ⇒ thiếu giá vốn.</param>
    public static DongVongQuay TinhDong(
        Guid khoId,
        string sku,
        int soNgayKy,
        int coveredDays,
        decimal openingQty,
        decimal? openingValue,
        decimal closingQty,
        decimal? closingValue,
        decimal? cogs,
        decimal saleQty,
        NguongLuanChuyen nguong)
    {
        // Không có hàng thì giá trị là `0` xác định, dù chưa có giá vốn (`D-576` (2)).
        var dau = decimal.Compare(openingQty, 0m) == 0 ? 0m : openingValue;
        var cuoi = decimal.Compare(closingQty, 0m) == 0 ? 0m : closingValue;
        var thieu = cogs is null || dau is null || cuoi is null;

        decimal? vongQuay = null;

        if (!thieu && decimal.Compare(dau!.Value + cuoi!.Value, 0m) != 0)
        {
            vongQuay = decimal.Round(2m * cogs!.Value / (dau.Value + cuoi.Value), 6, MidpointRounding.AwayFromZero);
        }

        int? ngayTon = vongQuay is { } v && decimal.Compare(v, 0m) != 0
            ? (int)decimal.Round(soNgayKy / v, 0, MidpointRounding.AwayFromZero)
            : null;

        return new DongVongQuay(
            khoId,
            sku,
            openingQty,
            closingQty,
            decimal.Round((openingQty + closingQty) / 2m, 3, MidpointRounding.AwayFromZero),
            thieu ? null : cogs,
            thieu ? null : dau,
            thieu ? null : cuoi,
            vongQuay,
            ngayTon,
            PhanLoai(closingQty, saleQty, ngayTon, nguong),
            coveredDays);
    }

    /// <summary>Thứ tự của `D-576` (4): `Dead` theo số lượng trước, rồi ngưỡng ngày tồn, còn lại `Unclassified`.</summary>
    private static MovementClass PhanLoai(decimal closingQty, decimal saleQty, int? ngayTon, NguongLuanChuyen nguong)
    {
        if (closingQty > 0m && decimal.Compare(saleQty, 0m) == 0)
        {
            return MovementClass.Dead;
        }

        return ngayTon switch
        {
            null => MovementClass.Unclassified,
            { } n when n <= nguong.Nhanh => MovementClass.Fast,
            { } n when n <= nguong.TrungBinh => MovementClass.Moving,
            { } n when n <= nguong.Cham => MovementClass.Slow,
            _ => MovementClass.Dead
        };
    }
}

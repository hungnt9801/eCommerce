using eCommerce.Inventory.Reporting;

namespace eCommerce.Reporting;

/// <summary>DTO sổ cái → đầu vào của <see cref="TinhTonNgay"/>. Bộ ghi và bộ so tồn ngày dùng chung.</summary>
internal static class AnhXaSoCai
{
    public static IReadOnlyList<SoDuKho> SoDu(IReadOnlyList<StockBalanceDto> soDu)
        => soDu.Select(x => new SoDuKho(x.WarehouseId, x.Sku, x.OnHand, x.Reserved, x.Holding, x.Damaged)).ToList();

    public static IReadOnlyList<PhatSinhKho> PhatSinh(IReadOnlyList<StockMovementTotalDto> phatSinh)
        => phatSinh
            .Select(x => new PhatSinhKho(
                x.WarehouseId, x.Sku, x.MovementType, x.Quantity,
                x.OnHandDelta, x.ReservedDelta, x.HoldingDelta, x.DamagedDelta))
            .ToList();
}

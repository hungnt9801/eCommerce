using eCommerce.Inventory.Reporting;

namespace eCommerce.Reporting;

/// <summary>DTO sổ cái → đầu vào của <see cref="TinhTonNgay"/>. Bộ ghi và bộ so tồn ngày dùng chung.</summary>
internal static class AnhXaSoCai
{
    // Vòng lặp trên mảng cấp sẵn: chốt kỳ ánh xạ gần hai triệu dòng phát sinh (`D-744`).
    public static IReadOnlyList<SoDuKho> SoDu(IReadOnlyList<StockBalanceDto> soDu)
    {
        var ketQua = new SoDuKho[soDu.Count];

        for (var i = 0; i < ketQua.Length; i++)
        {
            var x = soDu[i];
            ketQua[i] = new SoDuKho(x.WarehouseId, x.Sku, x.OnHand, x.Reserved, x.Holding, x.Damaged);
        }

        return ketQua;
    }

    public static IReadOnlyList<PhatSinhKho> PhatSinh(IReadOnlyList<StockMovementTotalDto> phatSinh)
    {
        var ketQua = new PhatSinhKho[phatSinh.Count];

        for (var i = 0; i < ketQua.Length; i++)
        {
            var x = phatSinh[i];
            ketQua[i] = new PhatSinhKho(
                x.WarehouseId, x.Sku, x.MovementType, x.Quantity,
                x.OnHandDelta, x.ReservedDelta, x.HoldingDelta, x.DamagedDelta);
        }

        return ketQua;
    }
}

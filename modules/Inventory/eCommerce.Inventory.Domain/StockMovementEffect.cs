namespace eCommerce.Inventory;

/// <summary>Dấu (<c>-1</c>, <c>0</c>, <c>+1</c>) của một loại bút toán lên từng chiều tồn của <see cref="InventoryItem"/>.</summary>
public readonly record struct StockDimensionEffect(int OnHand, int Reserved, int Transferring, int Shipping, int Holding, int Damaged, int Warranty);

/// <summary>
/// Dấu của mọi loại bút toán, để cộng dồn sổ cái thành số dư từng chiều (<c>D-721</c> (2), <c>REP-003-arch</c> §6.2).
/// <para>
/// PHẢI khớp <see cref="InventoryItem.ApplyMovement"/>; hàm đó KHÔNG gọi sang đây. Thêm loại mới thì sửa cả hai.
/// Khác <c>DoiSoatTonKho.Dau</c>: hàm ấy chỉ có dấu của <c>OnHand</c>.
/// </para>
/// </summary>
public static class StockMovementEffect
{
    /// <summary>Loại lạ ⇒ <see cref="ArgumentOutOfRangeException"/>, không coi là <c>0</c>.</summary>
    public static StockDimensionEffect Of(StockMovementType type) => type switch
    {
        StockMovementType.Receipt
            or StockMovementType.CustomerReturn
            or StockMovementType.Adjustment
            or StockMovementType.Transfer
            or StockMovementType.StocktakeGain
            or StockMovementType.TransferIn => new(OnHand: 1, 0, 0, 0, 0, 0, 0),

        StockMovementType.Sale
            or StockMovementType.StocktakeLoss
            or StockMovementType.TransferOut
            or StockMovementType.RetailSaleOut
            or StockMovementType.SupplierReturnOut
            or StockMovementType.OtherOut => new(OnHand: -1, 0, 0, 0, 0, 0, 0),

        StockMovementType.Reservation => new(0, Reserved: 1, 0, 0, 0, 0, 0),
        StockMovementType.ReservationRelease => new(0, Reserved: -1, 0, 0, 0, 0, 0),
        StockMovementType.ShippingOut => new(OnHand: -1, 0, 0, Shipping: 1, 0, 0, 0),
        StockMovementType.ShippingReturn => new(OnHand: 1, 0, 0, Shipping: -1, 0, 0, 0),
        StockMovementType.DamagedIn => new(0, 0, 0, 0, 0, Damaged: 1, 0),
        StockMovementType.DamagedOut => new(OnHand: -1, 0, 0, 0, 0, Damaged: -1, 0),
        StockMovementType.WarrantyHold => new(OnHand: -1, 0, 0, 0, 0, 0, Warranty: 1),
        StockMovementType.WarrantyRelease => new(OnHand: 1, 0, 0, 0, 0, 0, Warranty: -1),
        StockMovementType.Hold => new(0, 0, 0, 0, Holding: 1, 0, 0),
        StockMovementType.HoldRelease => new(0, 0, 0, 0, Holding: -1, 0, 0),

        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Loại biến động kho không hỗ trợ.")
    };
}

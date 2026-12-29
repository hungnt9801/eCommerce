namespace eCommerce.Inventory.Reporting;

/// <summary>
/// Đọc sổ cái kho cho báo cáo tồn (<c>REP-003-arch</c> §6.2, <c>D-721</c>). Nguồn là sổ cái, không phải <c>InvItems</c>.
/// KHÔNG kế thừa <c>IApplicationService</c> ⇒ không route, không permission: gọi in-process trong UoW của bên gọi, quyền kiểm ở
/// bên gọi; 0 ghi, 0 khoá. Tenant = <c>ICurrentTenant</c> qua data filter <c>IMultiTenant</c> (cấm tắt filter).
/// Đầu vào sai ⇒ NÉM <see cref="ArgumentException"/> (hoặc lớp con) trước mọi truy vấn; mọi mốc giờ phải có <c>Kind = Utc</c>.
/// </summary>
public interface IStockLedgerReportReader
{
    /// <summary>
    /// Số dư mọi (kho, SKU) từ các bút toán <c>OccurredAtUtc &lt; beforeUtc</c>, kể cả cặp đã về 0. Số âm trả nguyên, không kẹp.
    /// Quét gần hết sổ cái: gọi một lần cho cả lượt.
    /// </summary>
    Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default);

    /// <summary>Phát sinh <c>[fromUtc, toUtc)</c>, nhóm (kho, SKU, loại). <c>fromUtc &lt; toUtc</c>, khoảng tối đa 24 giờ.</summary>
    Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>
    /// <c>OccurredAtUtc</c> nhỏ nhất của các bút toán <c>CreationTime &gt;= recordedFromUtc</c> (và
    /// <c>OccurredAtUtc &lt; occurredBeforeUtc</c> nếu có). Không có ⇒ <c>null</c>.
    /// </summary>
    Task<DateTime?> GetEarliestOccurredAsync(DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default);
}

/// <summary>Số dư các chiều của một (kho, SKU). Không có chiều <c>Transferring</c>: chưa bút toán nào đổi nó (<c>D-721</c> (1)).</summary>
public sealed class StockBalanceDto
{
    public required Guid WarehouseId { get; init; }
    public required string Sku { get; init; }
    public required decimal OnHand { get; init; }
    public required decimal Reserved { get; init; }
    public required decimal Holding { get; init; }
    public required decimal Damaged { get; init; }
}

/// <summary>Tổng phát sinh của một (kho, SKU, loại). <c>*Delta</c> = <see cref="Quantity"/> đã nhân dấu của loại.</summary>
public sealed class StockMovementTotalDto
{
    public required Guid WarehouseId { get; init; }
    public required string Sku { get; init; }
    public required StockMovementType MovementType { get; init; }

    /// <summary>Σ <c>QuantityDelta</c> như ghi trên sổ cái, chưa nhân dấu.</summary>
    public required decimal Quantity { get; init; }

    public required decimal OnHandDelta { get; init; }
    public required decimal ReservedDelta { get; init; }
    public required decimal HoldingDelta { get; init; }
    public required decimal DamagedDelta { get; init; }
}

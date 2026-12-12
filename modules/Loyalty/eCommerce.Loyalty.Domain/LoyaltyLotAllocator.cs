using Volo.Abp;

namespace eCommerce.Loyalty;

/// <summary>Một phần phân bổ lên **một lô** (để tầng app tạo `LoyaltyPointConsumption` / bút toán).</summary>
public sealed record LotAllocation(Guid LotId, decimal Amount);

/// <summary>
/// Kết quả **giảm lô** (trả hàng/`Adjust (−)`/`Expire`, `D-167` (3)): `Reduced` = Σ `Items`; `Shortfall` > 0 khi
/// `Σ RemainingAmount &lt; số cần giảm` (lô về `0`, **KHÔNG NÉM** — tầng app log `Critical` + gauge + ticket).
/// </summary>
public sealed record LotReductionResult(IReadOnlyList<LotAllocation> Items, decimal Reduced, decimal Shortfall);

/// <summary>
/// **Hàm tiêu / giảm / hoàn lô** (thuần — chỉ đổi `RemainingAmount` của các lô được truyền vào). Sổ lô là **hàm tất định**
/// của chuỗi bút toán + thuật toán này (`§8.1 #11/#12`).
/// </summary>
public static class LoyaltyLotAllocator
{
    /// <summary>Số dư khả dụng = Σ `RemainingAmount` của lô **chưa hết hạn** (`ExpiresAtUtc IS NULL` hoặc `> now`) — SRS §5.2.</summary>
    public static decimal AvailableBalance(IEnumerable<LoyaltyPointCreditLot> lots, DateTime nowUtc)
        => lots.Where(l => !l.IsExpiredAt(nowUtc) && l.RemainingAmount > 0m).Sum(l => l.RemainingAmount);

    /// <summary>
    /// **TIÊU** (`BR-006`): chỉ lô chưa hết hạn, **FIFO theo hạn gần nhất trước** (lô không hạn xếp **cuối**), hoà theo
    /// `EarnedAtUtc`, `Id`. `amount &lt;= 0` ⇒ `0003`; `amount &gt; khả dụng` ⇒ **NÉM** `0001` **trước khi đổi bất kỳ lô nào**
    /// (0 phân bổ, không ghi thiếu — `TC-05`/`TC-06`/`TC-07`).
    /// </summary>
    public static IReadOnlyList<LotAllocation> AllocateRedeem(IEnumerable<LoyaltyPointCreditLot> lots, decimal amount, DateTime nowUtc)
    {
        if (amount <= 0m)
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("amount", amount);

        var khaDung = lots.Where(l => !l.IsExpiredAt(nowUtc) && l.RemainingAmount > 0m).ToList();
        var available = khaDung.Sum(l => l.RemainingAmount);
        if (amount > available)
            throw new BusinessException(LoyaltyErrorCodes.InsufficientPoints)
                .WithData("available", available)
                .WithData("amount", amount);

        return Consume(OrderFifo(khaDung), amount).Items;
    }

    /// <summary>
    /// **GIẢM LÔ** (`D-167` (3), `§8.1 #11`): **lô gốc** (`SourceLedgerEntryId == originEarnEntryId`, tối đa 1) **trước**, rồi FIFO
    /// `ExpiresAtUtc NULLS LAST, ExpiresAtUtc, EarnedAtUtc, Id`; mỗi lô lấy `min(còn lại, còn phải giảm)`, **không âm**; lô **đã hết hạn
    /// chưa quét vẫn được lấy** (đảo ≠ tiêu — `BR-006`). `Σ RemainingAmount &lt; amount` ⇒ về `0`, **KHÔNG NÉM**, `Shortfall > 0`.
    /// `amount = 0` (ca kẹp `0`) ⇒ 0 giảm. `amount &lt; 0` ⇒ lỗi lập trình.
    /// </summary>
    public static LotReductionResult ReduceForReversal(IEnumerable<LoyaltyPointCreditLot> lots, decimal amount, Guid? originEarnEntryId)
    {
        if (amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), "Số điểm giảm lô không được âm.");

        var danhSach = lots.Where(l => l.RemainingAmount > 0m).ToList();
        var goc = originEarnEntryId is { } id
            ? danhSach.Where(l => l.SourceLedgerEntryId == id).Take(1).ToList()
            : new List<LoyaltyPointCreditLot>();
        var conLai = OrderFifo(danhSach.Except(goc));

        return Consume(goc.Concat(conLai), amount);
    }

    /// <summary>
    /// **HOÀN LÔ TIÊU** (`VoidRedeem`, `BR-016`): trả mỗi `Consumption` về **đúng lô** đã tiêu (giữ `ExpiresAtUtc` gốc), không
    /// xoá lịch sử. Thiếu lô cho một dòng ⇒ lỗi lập trình.
    /// </summary>
    public static void RestoreRedeem(IEnumerable<LoyaltyPointCreditLot> lots, IEnumerable<LoyaltyPointConsumption> consumptions)
    {
        var theoId = lots.ToDictionary(l => l.Id);
        foreach (var c in consumptions)
        {
            if (!theoId.TryGetValue(c.CreditLotId, out var lot))
                throw new InvalidOperationException($"Thiếu lô {c.CreditLotId} để hoàn Consumption {c.Id}.");
            lot.Restore(c.Amount);
        }
    }

    /// <summary>Thứ tự FIFO tất định: hạn gần nhất trước, không hạn **cuối**, hoà `EarnedAtUtc`, `Id`.</summary>
    private static IEnumerable<LoyaltyPointCreditLot> OrderFifo(IEnumerable<LoyaltyPointCreditLot> lots)
        => lots.OrderBy(l => l.ExpiresAtUtc is null ? 1 : 0)
               .ThenBy(l => l.ExpiresAtUtc)
               .ThenBy(l => l.EarnedAtUtc)
               .ThenBy(l => l.Id);

    private static LotReductionResult Consume(IEnumerable<LoyaltyPointCreditLot> ordered, decimal amount)
    {
        var items = new List<LotAllocation>();
        var conPhaiGiam = amount;
        foreach (var lot in ordered)
        {
            if (conPhaiGiam <= 0m)
                break;
            var lay = Math.Min(lot.RemainingAmount, conPhaiGiam);
            if (lay <= 0m)
                continue;
            lot.Reduce(lay);
            items.Add(new LotAllocation(lot.Id, lay));
            conPhaiGiam -= lay;
        }

        var reduced = amount - conPhaiGiam;
        return new LotReductionResult(items, reduced, conPhaiGiam);
    }
}

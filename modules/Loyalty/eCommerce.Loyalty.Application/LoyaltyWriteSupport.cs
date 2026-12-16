using eCommerce.Customers;
using Volo.Abp;

namespace eCommerce.Loyalty;

/// <summary>
/// Hàm dùng chung của các đường GHI của app service (`W31-2c` lượt ②): ánh xạ DTO + đọc điểm khách + làm tròn. Tách khỏi cổng
/// (`LoyaltyEarnGateway`) để **không** đổi ctor cổng; cùng quy tắc làm tròn `NghiepVuKhach.LamTron` (2 chữ số, `AwayFromZero`).
/// </summary>
internal static class LoyaltyWriteSupport
{
    /// <summary>Cùng quy tắc `NghiepVuKhach.LamTron` của sổ khách để so `Points` đúng chuẩn.</summary>
    public static decimal LamTron(decimal so) => Math.Round(so, 2, MidpointRounding.AwayFromZero);

    /// <summary>Đọc `Customer.Points` qua directory; khách không tồn tại ⇒ NÉM `0008` (đọc lại SAU khi ghi sổ khách).</summary>
    public static async Task<decimal> DocDiemSauGhiAsync(ICustomerDirectory khach, Guid customerId)
    {
        var dto = await khach.TimTheoIdAsync(customerId)
            ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("lyDo", "Khách biến mất sau khi ghi sổ khách.");
        return dto.Points;
    }

    /// <summary>`AbpDbConcurrencyException` (ConcurrencyStamp/xmin lệch — `D-498`) ⇒ `0005` để bên gọi thử lại (giữ `ex` làm `InnerException`).</summary>
    public static BusinessException XungDot(Exception ex, Guid customerId)
        => new BusinessException(LoyaltyErrorCodes.ConcurrencyConflict, innerException: ex)
            .WithData("customerId", customerId);

    public static LoyaltyRedemptionDto ToDto(this LoyaltyRedemption r) => new()
    {
        Id = r.Id,
        AccountId = r.AccountId,
        CustomerId = r.CustomerId,
        OrderId = r.OrderId,
        RetailBillId = r.RetailBillId,
        Amount = r.Amount,
        Status = r.Status.ToString(),
        IdempotencyKey = r.IdempotencyKey,
        AppliedAtUtc = r.AppliedAtUtc,
        VoidedAtUtc = r.VoidedAtUtc,
        VoidReason = r.VoidReason,
        BalanceAfter = r.BalanceAfter
    };

    public static LoyaltyAdjustmentRequestDto ToDto(this LoyaltyAdjustmentRequest a) => new()
    {
        Id = a.Id,
        AccountId = a.AccountId,
        CustomerId = a.CustomerId,
        Amount = a.Amount,
        Reason = a.Reason,
        TicketId = a.TicketId,
        Status = a.Status.ToString(),
        RequestedBy = a.RequestedBy,
        DecidedBy = a.DecidedBy,
        CreatedAtUtc = a.CreationTime,
        DecidedAtUtc = a.DecidedAtUtc,
        AppliedAtUtc = a.AppliedAtUtc
    };
}

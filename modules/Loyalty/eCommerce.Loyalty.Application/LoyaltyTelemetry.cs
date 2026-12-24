using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Events;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **ĐIỂM PHÁT METRIC + ETO THÔNG BÁO CỦA ĐIỂM THƯỞNG** (`LOY-001` §7.1/§13, `LOY-001-arch` §3.7/§6.3; `W31-2c` lượt ③b). Một chỗ để các đường ghi
/// (cổng POS, `redeem`/`void`, `adjust`/`approve`, job) gọi — **không** rải `Meter`/`PublishAsync` khắp nơi.
///
/// 🔒 **AN TOÀN TUYỆT ĐỐI cho nghiệp vụ**: mọi hàm ở đây **không bao giờ ném** (nuốt + log `Warning`). Mất metric/ETO **không** được làm hỏng bút toán (luật E1:
/// mất sự kiện này không mất thông tin mà DB không có — bút toán append-only cùng transaction mới là nguồn).
/// 🔒 **Nhãn metric chỉ `module`/`channel`/`result`/`reason`** — CẤM `customerId`/`orderId` (cardinality; truy vết bằng log).
/// 🔒 Counter ghi nhận **sau commit** (`UoW.OnCompleted`) — không đếm một giao dịch có thể rollback; riêng nhánh bị từ chối/chặn (UoW sẽ rollback) đếm ngay.
/// 🚨 **ETO KHÔNG đổi số dư** (`D-45`/`D-168`); phát qua outbox cùng transaction (`onUnitOfWorkComplete: true, useOutbox: true`); 0 consumer hôm nay ⇒ không fail-closed.
///
/// 📌 Các lớp ghi nhận telemetry qua tham số ctor **tuỳ chọn** (`= null`) — bỏ trống ⇒ im lặng (khuôn `_metrics?.` của repo), test cũ không phải đổi.
/// </summary>
public class LoyaltyTelemetry : ITransientDependency
{
    /// <summary>Giá trị nhãn `module` của mọi metric điểm thưởng.</summary>
    public const string Module = "loyalty";

    /// <summary>Nhãn `channel` của `loyalty_points_earned_total`.</summary>
    public const string KenhPos = "pos";
    public const string KenhDonHang = "sales";
    public const string KenhDieuChinh = "adjust";

    /// <summary>
    /// Mã `Customers:0018` (khách không đủ điểm) — hằng chuỗi vì Loyalty KHÔNG tham chiếu `Customers.Domain` (`LOY-001-arch` §2);
    /// khớp `CustomerErrorCodes.DiemKhongDu` (`Nhom + "0018"`).
    /// </summary>
    public const string MaKhachKhongDuDiem = "eCommerce:Customers:0018";

    private readonly eCommerceMetrics _metrics;
    private readonly IDistributedEventBus _bus;
    private readonly IRepository<LoyaltyPointLedgerEntry, Guid> _entries;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly ILogger<LoyaltyTelemetry> _logger;

    public LoyaltyTelemetry(
        eCommerceMetrics metrics,
        IDistributedEventBus bus,
        IRepository<LoyaltyPointLedgerEntry, Guid> entries,
        IUnitOfWorkManager uowManager,
        ILogger<LoyaltyTelemetry> logger)
    {
        _metrics = metrics;
        _bus = bus;
        _entries = entries;
        _uowManager = uowManager;
        _logger = logger;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // METRIC
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>`loyalty_points_earned_total{module, channel}` — sau commit.</summary>
    public void DiemCong(string kenh)
        => SauCommit(() => _metrics.LoyaltyPointsEarned.Add(1, Nhan(eCommerceMetricTags.Module, Module), Nhan(eCommerceMetricTags.Channel, kenh)));

    /// <summary>`loyalty_points_redeemed_total{module, result=applied}` — sau commit.</summary>
    public void TieuDiemThanhCong()
        => SauCommit(() => _metrics.LoyaltyPointsRedeemed.Add(1, Nhan(eCommerceMetricTags.Module, Module), Nhan(eCommerceMetricTags.Result, "applied")));

    /// <summary>`BusinessException` của đường **tiêu** điểm cần ghi nhận (thiếu điểm `0001` / `Customers:0018`).</summary>
    public static bool LaLoiTieuDiem(BusinessException ex)
        => ex.Code == LoyaltyErrorCodes.InsufficientPoints || ex.Code == MaKhachKhongDuDiem;

    /// <summary>
    /// Đường tiêu bị từ chối (UoW sẽ rollback ⇒ đếm **ngay**): `loyalty_points_redeemed_total{result=rejected}`; riêng `Customers:0018` (lưới an toàn của sổ khách bị chạm)
    /// thêm `loyalty_negative_balance_blocked_total` + log `Critical` (`SRS §12`). Mã lỗi **không** đổi — bên gọi `throw;` tiếp.
    /// </summary>
    public void TieuDiemBiTuChoi(BusinessException ex, Guid customerId)
    {
        An(() =>
        {
            _metrics.LoyaltyPointsRedeemed.Add(1, Nhan(eCommerceMetricTags.Module, Module), Nhan(eCommerceMetricTags.Result, "rejected"));

            if (ex.Code == MaKhachKhongDuDiem)
            {
                _metrics.LoyaltyNegativeBalanceBlocked.Add(1, Nhan(eCommerceMetricTags.Module, Module));
                _logger.LogCritical(
                    "ĐIỂM THƯỞNG: sổ khách CHẶN tiêu vượt số dư ({Ma}) — khách {KhachId}; lô điểm cho phép nhưng Customer.Points không đủ ⇒ sổ lệch hoặc 2 luồng tiêu song song. [LOY-NEG-BLOCKED]",
                    ex.Code, customerId);
            }
        });
    }

    /// <summary>`loyalty_reconciliation_difference{module}` — chênh lệch đối soát điểm (`!= 0` ⇒ cảnh báo). Giá trị là **điểm**.</summary>
    public void ChenhLechDoiSoat(decimal chenhLech)
        => An(() => _metrics.SetLoyaltyReconciliationDifference(chenhLech));

    /// <summary>`loyalty_orphan_redemption_total{result}` — `detected`/`voided`/`void_failed`/`probe_failed`/`skipped`.</summary>
    public void LoMoCoi(string ketQua)
        => An(() => _metrics.LoyaltyOrphanRedemption.Add(1, Nhan(eCommerceMetricTags.Result, ketQua)));

    /// <summary>Không lấy được khoá giữ-tới-hết-UoW ⇒ sắp NÉM `0005`: `lock_timeout_total{module}` (`XC-003`).</summary>
    public void KhoaQuaHan()
        => An(() => _metrics.LockTimeout.Add(1, Nhan(eCommerceMetricTags.Module, Module)));

    /// <summary>
    /// Job bỏ nhịp vì khoá `SkipIfBusy` đang bận: `lock_skipped_total{module}` (`XC-003` D10) + metric riêng của job
    /// (hết hạn ⇒ `loyalty_expiry_job_skipped_total{reason=lock_busy}`; mồ côi ⇒ `loyalty_orphan_redemption_total{result=skipped}`).
    /// </summary>
    public void JobBoQuaKhoaBan(string tenJob)
    {
        An(() =>
        {
            _metrics.LockSkipped.Add(1, Nhan(eCommerceMetricTags.Module, Module));

            if (tenJob == LoyaltyExpiryJob.TenJob)
            {
                _metrics.LoyaltyExpiryJobSkipped.Add(1, Nhan(eCommerceMetricTags.Reason, "lock_busy"));
            }
            else if (tenJob == LoyaltyOrphanRedemptionJob.TenJob)
            {
                _metrics.LoyaltyOrphanRedemption.Add(1, Nhan(eCommerceMetricTags.Result, "skipped"));
            }
        });
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // ETO THÔNG BÁO — gọi SAU KHI bút toán đã `SaveChanges` trong UoW (để đếm đúng `AggregateVersion`)
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>`LoyaltyPointsEarnedEto` cho bút toán `Earn`/`Adjust (+)` (<paramref name="orderId"/> = hoá đơn POS; `null` khi điều chỉnh).</summary>
    public Task PhatDaCongAsync(LoyaltyPointLedgerEntry entry, Guid? orderId, DateTime? hanLoUtc)
        => PhatAsync(entry, phienBan => new LoyaltyPointsEarnedEto
        {
            OccurredOn = entry.OccurredAtUtc,
            AggregateId = entry.AccountId,
            AggregateVersion = phienBan,
            TenantId = entry.TenantId,
            CustomerId = entry.CustomerId,
            OrderId = orderId,
            Points = entry.AmountDelta,
            ExpiresAtUtc = hanLoUtc,
            RuleId = entry.RuleId
        });

    /// <summary>`LoyaltyPointsRedeemedEto` cho bút toán `Redeem` của lô tiêu <paramref name="redemptionId"/> (`Points` = độ lớn dương).</summary>
    public Task PhatDaTieuAsync(LoyaltyPointLedgerEntry entry, Guid redemptionId, Guid? orderId)
        => PhatAsync(entry, phienBan => new LoyaltyPointsRedeemedEto
        {
            OccurredOn = entry.OccurredAtUtc,
            AggregateId = entry.AccountId,
            AggregateVersion = phienBan,
            TenantId = entry.TenantId,
            CustomerId = entry.CustomerId,
            RedemptionId = redemptionId,
            OrderId = orderId,
            Points = -entry.AmountDelta,
            BalanceAfter = entry.BalanceAfter,
            RuleId = entry.RuleId
        });

    /// <summary>`LoyaltyPointsReversedEto` cho bút toán `Reversal`/`VoidRedeem`/`Adjust (−)` (<c>Reason</c> = loại bút toán; `Points` có dấu theo bút toán).</summary>
    public Task PhatDaDaoAsync(LoyaltyPointLedgerEntry entry, Guid? orderId, Guid? originRedemptionId)
        => PhatAsync(entry, phienBan => new LoyaltyPointsReversedEto
        {
            OccurredOn = entry.OccurredAtUtc,
            AggregateId = entry.AccountId,
            AggregateVersion = phienBan,
            TenantId = entry.TenantId,
            CustomerId = entry.CustomerId,
            OrderId = orderId,
            Points = entry.AmountDelta,
            BalanceAfter = entry.BalanceAfter,
            RuleId = entry.RuleId,
            Reason = entry.EntryType.ToString(),
            OriginRedemptionId = originRedemptionId
        });

    /// <summary>
    /// `AggregateVersion` = số bút toán của tài khoản (đọc trong UoW hiện tại, sau `SaveChanges`) → `PublishAsync(onUnitOfWorkComplete: true, useOutbox: true)`.
    /// 🔒 Mọi lỗi (đếm/serialize/publish) bị nuốt + log `Warning` — mất ETO không làm hỏng bút toán (E1).
    /// </summary>
    private async Task PhatAsync<TEto>(LoyaltyPointLedgerEntry entry, Func<long, TEto> dung)
        where TEto : class
    {
        try
        {
            var phienBan = await _entries.LongCountAsync(e => e.AccountId == entry.AccountId);
            await _bus.PublishAsync(dung(phienBan), onUnitOfWorkComplete: true, useOutbox: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "ĐIỂM THƯỞNG: KHÔNG phát được {Eto} (bút toán {EntryId} giữ nguyên — ETO chỉ là thông báo, E1). [LOY-ETO-LOI]",
                typeof(TEto).Name, entry.Id);
        }
    }

    // ── helper ─────────────────────────────────────────────────────────────────────────────────────

    private static KeyValuePair<string, object?> Nhan(string ten, string giaTri) => new(ten, giaTri);

    /// <summary>Chạy <paramref name="phat"/> **sau commit** của UoW hiện tại (không có UoW ⇒ chạy ngay); không bao giờ ném.</summary>
    private void SauCommit(Action phat)
    {
        try
        {
            if (_uowManager.Current is { } uow)
            {
                uow.OnCompleted(() =>
                {
                    An(phat);
                    return Task.CompletedTask;
                });
            }
            else
            {
                An(phat);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ĐIỂM THƯỞNG: không đăng ký được việc phát metric sau commit — bỏ qua. [LOY-METRIC-LOI]");
        }
    }

    private void An(Action phat)
    {
        try
        {
            phat();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ĐIỂM THƯỞNG: phát metric lỗi — bỏ qua, không ảnh hưởng nghiệp vụ. [LOY-METRIC-LOI]");
        }
    }
}

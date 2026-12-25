using System.Diagnostics.Metrics;
using Volo.Abp.DependencyInjection;

namespace eCommerce.Kernel.Observability;

/// <summary>
/// **BẢNG ĐĂNG KÝ TÊN METRIC** — hợp đồng dùng chung, khớp 1-1 với `docs/features/cross-cutting/XC-005-observability-log-metric.md` §5.1.
///
/// 🎯 VÌ SAO CHỈ LÀ HẰNG SỐ CHUỖI MÀ KHÔNG PHẢI ENUM:
///   có test tự động (`TC-06`) đối chiếu **tên phát ra thật** với danh sách này ⇒ không thể lệch.
///   Nếu tên nằm rải rác ở nơi gọi thì không kiểm được (đây chính là bài học từ bảng đăng ký khoá ở `XC-003`).
/// </summary>
public static class eCommerceMetricNames
{
    // ---- Messaging (XC-002) ----
    public const string MessagingOutboxPending = "messaging_outbox_pending";
    public const string MessagingInboxFailedTotal = "messaging_inbox_failed_total";
    public const string MessagingDlqSize = "messaging_dlq_size";
    public const string MessagingDlqReplayedTotal = "messaging_dlq_replayed_total";

    // ---- Distributed lock (XC-003) ----
    public const string LockTimeoutTotal = "lock_timeout_total";
    public const string LockSkippedTotal = "lock_skipped_total";
    public const string LockTtlExceededTotal = "lock_ttl_exceeded_total";

    // ---- HTTP / tích hợp ----
    public const string HttpRequestDurationSeconds = "http_request_duration_seconds";
    public const string PaymentWebhookRejectedTotal = "payment_webhook_rejected_total";
    public const string ChannelSyncFailedTotal = "channel_sync_failed_total";

    // ---- Nghiệp vụ KHO (INV-001 ADR-10) ---- 🚨 trước 15/10/2026 KHÔNG có metric nào cho kho
    /// <summary>Số cặp `(kho, SKU)` có `OnHand` **LỆCH** với `SUM(sổ cái)` — đối soát định kỳ (INV-001 ADR-10).</summary>
    public const string InventoryReconMismatchSkus = "inventory_recon_mismatch_skus";

    // ---- Nghiệp vụ thuế (XC-006) ----
    public const string TaxUnclassifiedSkus = "tax_unclassified_skus";

    // ---- Nghiệp vụ ĐƠN HÀNG (`SAL-003` NFR-012, 24/10/2026) ----    /// <summary>
    /// **SỐ LẦN CHUYỂN TRẠNG THÁI ĐƠN** — nhãn `axis`/`from`/`to` (giá trị **hữu hạn**: 4 trục × ~10 giá trị).
    ///
    /// 🔑 **VÌ SAO PHẢI CÓ:** `SAL-003` NFR-012 yêu cầu *"mọi chuyển trạng thái có metric"*. 📌 Không có nó thì
    /// câu hỏi vận hành *"đơn bị kẹt ở bước nào"* chỉ trả lời được bằng cách quét `OrdStatusHistory` — chậm và
    /// không vẽ được biểu đồ. 🚨 **CẤM** gắn nhãn `orderId` (`XC-005` BR-009 — cardinality cao).
    /// </summary>
    public const string SalesOrderTransitionTotal = "sales_order_transition_total";

    /// <summary>`SAL-006` §8.5 — số yêu cầu tạo phiếu trả, nhãn `channel` và `result` (`created`/`duplicate`/`rejected`).</summary>
    public const string SalesReturnRequestedTotal = "sales_return_requested_total";

    /// <summary>`SAL-006` §8.5 — số lần đóng phiếu trả, nhãn `channel` và `result` (`closed`/`blocked_goods`/`blocked_refund`).</summary>
    public const string SalesReturnClosedTotal = "sales_return_closed_total";

    /// <summary>
    /// `SAL-006` §8.5 — tổng tiền hoàn theo **đơn vị nhỏ nhất** của loại tiền (VND: đồng), nhãn `channel` và `result`
    /// (`succeeded`/`failed`/`unknown`).
    /// </summary>
    public const string SalesRefundedMinorUnitsTotal = "sales_refunded_minor_units_total";

    /// <summary>
    /// `SAL-006` §8.5 — lần hoàn qua cổng **chưa có kết luận**, nhãn `channel` và `result`, bình thường cả hai là 0. `unknown`: +1
    /// đúng một lần khi lần hoàn sang `Unknown`, đọc số khoản ở đây. `overdue`: +1 mỗi nhịp job cho mỗi lần hoàn quá 24 giờ chưa kết
    /// luận, chỉ dùng để cảnh báo, **không** phải số khoản (`D-671`).
    /// </summary>
    public const string SalesRefundUnknownTotal = "sales_refund_unknown_total";

    // ---- Nghiệp vụ ĐỊA CHỈ / danh mục ĐVHC (`ADDR-001` NFR-008/009, WP-18) ----
    /// <summary>
    /// Số lượt nạp danh mục ĐVHC — nhãn <c>trigger</c> (`job`/`import`) và <c>outcome</c>
    /// (`applied`/`blocked`/`error`/`skipped`). Cardinality ≤ 8 (`D-78` §5.1).
    /// 🚨 **CẤM** gắn nhãn mã lỗi/tỉnh (`XC-005` BR-009).
    /// </summary>
    public const string AddressCatalogSyncTotal = "address_catalog_sync_total";

    /// <summary>Số lần đọc cache danh mục **trúng** — chỉ để chẩn đoán cache có tác dụng (NFR-008).</summary>
    public const string AddressCatalogCacheHitsTotal = "address_catalog_cache_hits_total";

    /// <summary>Số lần đọc cache danh mục **trượt** — đi kèm ca trúng để suy ra tỉ lệ.</summary>
    public const string AddressCatalogCacheMissesTotal = "address_catalog_cache_misses_total";

    /// <summary>
    /// `ADDR-003` — số dòng `NeedsReview`/`MappingSuperseded` mà lượt soát lại sau lô ánh xạ mới ghi (`D-103`).
    /// Không nhãn.
    /// </summary>
    public const string AddressRenormalizeRequiredTotal = "address_renormalize_required_total";

    // ---- Nghiệp vụ THANH TOÁN / đối soát (`REC-001` mục 7, 17/10/2026) ----
    /// <summary>
    /// 🚨 **SỐ GIAO DỊCH ĐỐI SOÁT MÀ CỔNG KHÔNG XÁC NHẬN ĐƯỢC** — `Pending`/lỗi hạ tầng/**cổng chưa cấu hình**.
    ///
    /// 🔑 **VÌ SAO CẦN METRIC NÀY (không đủ log):** job đối soát đã **phát hiện** và **log** ca này
    /// (`[PAY-JOB-KHONG-XAC-DINH]`), ⚠️ nhưng 📌 *"job phát hiện"* **KHÔNG PHẢI** *"có người biết"* —
    /// log nằm trong tệp, còn metric mới **vẽ được biểu đồ** và **gắn được cảnh báo**.
    ///
    /// ⚠️ **VÀ ĐỌC CON SỐ NÀY CHO ĐÚNG — đây là lý do nó là GAUGE chứ không phải counter:**
    /// 📌 Hậu tố `_total` là **quy ước đặt tên của dự án** (giống `payment_webhook_rejected_total` — cũng là
    /// counter/gauge đếm sự kiện), **không** phải lời khai rằng nó là counter. 🔑 Công cụ thật là **kiểu
    /// instrument** (`ObservableGauge`), không phải cái tên.
    /// giá trị **BẰNG** số giao dịch cần đối soát nghĩa là lượt quét **KHÔNG mang lại thông tin nào**
    /// ⇒ 🔑 **cấu hình sai hoặc cổng chết**, **KHÔNG PHẢI** *"hệ thống khoẻ"*.
    /// 📌 Nếu để nó thành counter thì con số **tăng đều** trông như *"hoạt động bình thường"*
    /// ⇒ đúng loại nói dối mà dự án đang chống.
    /// </summary>
    public const string PaymentReconUnresolved = "payment_recon_unresolved_total";

    /// <summary>
    /// Số lần lượt đối soát **ĐỔI trạng thái** một giao dịch — nhãn <c>result</c> cho biết **đổi thành gì**
    /// (<c>succeeded</c> = tiền **đã vào** mà sổ chưa biết ⇒ 🔑 **lưới an toàn cho IPN mất**).
    ///
    /// 🔑 **VÌ SAO CẦN TÁCH KHỎI GAUGE TRÊN:** gauge trả lời *"còn bao nhiêu ca chưa ngã ngũ"*, còn counter
    /// này trả lời *"đã **phát hiện và sửa** bao nhiêu ca"*. 📌 Hai câu hỏi **khác nhau**; gộp lại thì
    /// *"không kiểm được"* và *"đã kiểm và sửa"* trông **giống hệt nhau**.
    /// </summary>
    public const string PaymentReconChangedTotal = "payment_recon_changed_total";

    // ---- Tự quan sát ----
    public const string LoggingFailuresTotal = "logging_failures_total";

    // ---- Nghiệp vụ THÔNG BÁO (`NOT-001`, WP-22) ----
    /// <summary>Số tin được xếp hàng — nhãn `channel` (`email`/`sms`/`zalo_oa`).</summary>
    public const string NotificationQueuedTotal = "notification_queued_total";

    /// <summary>Số tin đã bàn giao — nhãn `channel`, `result` (`accepted`/`already_sent`).</summary>
    public const string NotificationDispatchedTotal = "notification_dispatched_total";

    /// <summary>Số tin lỗi/hết hạn — nhãn `channel`, `reason` (mã lỗi hữu hạn).</summary>
    public const string NotificationQueueFailedTotal = "notification_queue_failed_total";

    /// <summary>Số lần render thất bại — nhãn `reason` (mã lỗi).</summary>
    public const string NotificationRenderFailedTotal = "notification_render_failed_total";

    /// <summary>Tồn đọng hàng đợi (`ChoGui`) — gauge, không nhãn.</summary>
    public const string NotificationQueueBacklog = "notification_queue_backlog";

    /// <summary>Số lần lease bàn giao hết hạn được khôi phục — không nhãn.</summary>
    public const string NotificationDispatchLeaseExpiredTotal = "notification_dispatch_lease_expired_total";

    /// <summary>Số tin bị khử trùng cửa sổ — nhãn `channel`.</summary>
    public const string NotificationWindowSuppressedTotal = "notification_window_suppressed_total";

    // ---- Read-model BÁO CÁO (`REP-001` / `WP-26`) ----
    /// <summary>Tuổi dữ liệu tổng hợp (`now − LastRunAtUtc`) — Gauge, nhãn `projection` (NFR-003).</summary>
    public const string ReportingWatermarkLagSeconds = "reporting_watermark_lag_seconds";

    /// <summary>Số lần cửa sổ lỗi / đối chiếu phát hiện lệch — nhãn `projection`, `reason`.</summary>
    public const string ReportingProjectionFailedTotal = "reporting_projection_failed_total";

    /// <summary>Số dòng **đã ghi** (thay thế) mỗi cửa sổ — nhãn `projection`.</summary>
    public const string ReportingRowsWrittenTotal = "reporting_rows_written_total";

    /// <summary>Số lần chạm thay thế (mỗi cửa sổ ghi lại) — nhãn `projection`.</summary>
    public const string ReportingReplaceConflictTotal = "reporting_replace_conflict_total";

    // ---- KHUYẾN MÃI (`PRO-002` §8 — 9 metric = 6 của PRO-002 + 3 của PRO-001) ----
    /// <summary>Độ trễ một lượt đánh giá — Histogram, nhãn `kind`.</summary>
    public const string PromotionEvalDurationSeconds = "promotion_eval_duration_seconds";

    /// <summary>Vượt ngân sách chạy — Counter, nhãn `kind`.</summary>
    public const string PromotionEvalBudgetExceededTotal = "promotion_eval_budget_exceeded_total";

    /// <summary>Candidate bị loại — Counter, nhãn `kind`, `reason` (12 giá trị enum).</summary>
    public const string PromotionConditionRejectedTotal = "promotion_condition_rejected_total";

    /// <summary>Khuyến mãi được áp (sau commit) — Counter, nhãn `kind`, `channel`.</summary>
    public const string PromotionAppliedTotal = "promotion_applied_total";

    /// <summary>Chạm trần lượt — Counter, nhãn `kind`.</summary>
    public const string PromotionUsageLimitHitTotal = "promotion_usage_limit_hit_total";

    /// <summary>Cắt candidate vượt `MaxCandidatesPerCart` — Counter, nhãn `kind`.</summary>
    public const string PromotionCandidatesTruncatedTotal = "promotion_candidates_truncated_total";

    /// <summary>Giữ lượt voucher (`PRO-001`) — Counter, nhãn `kind`, `result`.</summary>
    public const string PromotionVoucherReservedTotal = "promotion_voucher_reserved_total";

    /// <summary>Nhả lượt voucher (`PRO-001`) — Counter, nhãn `reason`.</summary>
    public const string PromotionVoucherReleasedTotal = "promotion_voucher_released_total";

    /// <summary>Lượt giữ voucher hết TTL (`PRO-001`) — Counter, nhãn `kind`.</summary>
    public const string PromotionVoucherReservationExpiredTotal = "promotion_voucher_reservation_expired_total";

    // ---- ĐIỂM THƯỞNG (`LOY-001` §13 — 7 metric, `W31-2c` lượt ③b). Nhãn CHỈ `module`/`channel`/`result`/`reason`; CẤM `customerId` (xem `Forbidden`). ----
    /// <summary>Số bút toán **cộng** điểm (`Earn` từ cổng POS và đơn `Sales`, `Adjust (+)`) — Counter, nhãn `module`, `channel` (`pos`/`sales`/`adjust`). Đếm **bút toán**, không cộng số điểm.</summary>
    public const string LoyaltyPointsEarnedTotal = "loyalty_points_earned_total";

    /// <summary>Số lần **tiêu** điểm — Counter, nhãn `module`, `result` (`applied`/`rejected`); chỉ tăng SAU commit.</summary>
    public const string LoyaltyPointsRedeemedTotal = "loyalty_points_redeemed_total";

    /// <summary>Số nhịp job hết hạn điểm bị bỏ qua (khoá `SkipIfBusy` đang bận) — Counter, nhãn `reason` (`lock_busy`). `> 3` nhịp liên tiếp ⇒ cảnh báo.</summary>
    public const string LoyaltyExpiryJobSkippedTotal = "loyalty_expiry_job_skipped_total";

    /// <summary>`Customers:0018` chặn tiêu vượt số dư (lưới an toàn bị chạm) — Counter, nhãn `module`. `> 0` ⇒ cảnh báo NGAY.</summary>
    public const string LoyaltyNegativeBalanceBlockedTotal = "loyalty_negative_balance_blocked_total";

    /// <summary>Chênh lệch đối soát điểm (`Σ|Customer.Points − Σ lô|` lượt quét tenant gần nhất, hoặc phần thiếu khi `Σ lô &lt; DiemDaDao`) — Gauge, nhãn `module`. `!= 0` ⇒ cảnh báo.</summary>
    public const string LoyaltyReconciliationDifference = "loyalty_reconciliation_difference";

    /// <summary>Điểm sắp hết hạn (nhắc khách) — Gauge, nhãn `module`. ⚠️ Chưa có điểm phát: SRS §7.1 chưa định job/`N` ngày (xem `ChuaCoNoiPhat`).</summary>
    public const string LoyaltyPointsExpiringSoon = "loyalty_points_expiring_soon";

    /// <summary>Lô tiêu mồ côi (`D-164`) — Counter, nhãn `result` ∈ {`detected`,`voided`,`void_failed`,`probe_failed`,`skipped`}.</summary>
    public const string LoyaltyOrphanRedemptionTotal = "loyalty_orphan_redemption_total";

    // ---- VẬN CHUYỂN (`SHP-001` §13, `D-523` (11), lát `W20-2g`) ----
    /// <summary>Số lời gọi hãng vận chuyển thất bại — Counter, nhãn `provider`, `reason` (`transient`/`business`/`not_configured`/`invalid_address`; hữu hạn). CẤM nhãn mã đơn/vận đơn.</summary>
    public const string ShippingCarrierCallFailedTotal = "shipping_carrier_call_failed_total";

    /// <summary>Số lần hãng báo trùng `ClientOrderCode` mà ta coi là thành công (`DuplicateIgnored`, S17) — Counter, nhãn `provider`.</summary>
    public const string ShippingShipmentDuplicateIgnoredTotal = "shipping_shipment_duplicate_ignored_total";

    /// <summary>Số lần phí hãng báo LỆCH phí ước tính (E8) — Counter, nhãn `provider`. `> 0` liên tục ⇒ bảng giá/ước tính đã lỗi thời.</summary>
    public const string ShippingFeeDiscrepancyTotal = "shipping_fee_discrepancy_total";

    /// <summary>
    /// 🚨 GAUGE (không phải counter): số vận đơn đang chờ job thử lại — `SubmitFailed` còn trong diện job (`ShipmentAttempts.JobDuocNhat`) + `Submitting` (đang/đã mồ côi). KHÔNG nhãn
    /// (tổng mọi tenant ở nhịp gần nhất; CẤM nhãn mã đơn/vận đơn/tenant — BR-009). `> 0` kéo dài ⇒ hãng lỗi hoặc job không chạy; `0` chỉ đáng tin khi worker còn nhịp.
    /// </summary>
    public const string ShippingShipmentsPendingSubmit = "shipping_shipments_pending_submit";

    // ---- VẬN CHUYỂN — webhook & đối soát (`SHP-002` §13, `SHP-002-arch` §3.5, lát `W21-2c1`) — 7 metric; nhãn dùng lại tập đã có (`provider`/`result`/`reason`/`kind`/`from`/`to`), 0 nhãn mới. ----
    /// <summary>Số webhook ĐÃ XÁC THỰC theo kết quả xử lý — Counter, nhãn `provider`, `result` (`applied`/`duplicate`/`stale`/`rejected`/`unmatched`/`pending_confirmation`/`payload_conflict`). B1 (`W21-2c1`) phát `duplicate`/`payload_conflict`; phần còn lại thuộc B2 (`W21-2c2`).</summary>
    public const string ShippingWebhookReceivedTotal = "shipping_webhook_received_total";

    /// <summary>🚨 Webhook BỊ TỪ CHỐI — Counter, nhãn `provider` (mã hãng đã đăng ký hoặc `unknown`), `reason` (6 nhãn: `ip_not_allowed`/`bad_token`/`too_large`/`malformed`/`not_configured`/`unknown_tenant`). Tăng đột biến ⇒ điều tra tấn công.</summary>
    public const string ShippingWebhookRejectedTotal = "shipping_webhook_rejected_total";

    /// <summary>Số lần gọi API hãng thất bại khi đối soát — Counter, nhãn `provider`. ⏳ Điểm phát ở `W21-2d`.</summary>
    public const string ShippingReconcileFailedTotal = "shipping_reconcile_failed_total";

    /// <summary>Số lệch phát hiện khi đối soát/xử lý — Counter, nhãn `provider`, `kind` (`status_mismatch`/`stuck`/`webhook_only`/`amount_mismatch`/`unmapped_status`/`unmatched_event` — giá trị cuối GIỮ CHỖ). ⏳ Điểm phát ở `W21-2c2`/`W21-2d`.</summary>
    public const string ShippingReconcileDiscrepancyTotal = "shipping_reconcile_discrepancy_total";

    /// <summary>Số vận đơn đối soát PHẢI SỬA LẠI vì webhook bị mất — Counter, nhãn `provider` (đo chất lượng webhook của hãng). ⏳ Điểm phát ở `W21-2d`.</summary>
    public const string ShippingWebhookMissingTotal = "shipping_webhook_missing_total";

    /// <summary>🚨 GAUGE (không phải counter): số vận đơn quá hạn SLA chưa kết thúc; không nhãn. `> 0` liên tục ⇒ cảnh báo. ⏳ Điểm phát ở `W21-2d` (job đối soát).</summary>
    public const string ShippingShipmentsStuck = "shipping_shipments_stuck";

    /// <summary>Số lần chuyển tiến NHIỀU BƯỚC (`#16`, `D-119`) — Counter, nhãn `provider`, `from`, `to` (số enum `ShipmentStatus`, hữu hạn). Chỉ quan sát (BR-014). ⏳ Điểm phát ở `W21-2c2` (B2).</summary>
    public const string ShippingStatusSkippedTotal = "shipping_status_skipped_total";

    // ---- VẬN CHUYỂN — đổi COD (`SHP-003` §13, lát `W28-2c`) — 6 metric, 0 nhãn mới. CẤM nhãn mã vận đơn/yêu cầu/OTP. ----
    /// <summary>Số yêu cầu đổi COD đã ghi (mỗi yêu cầu đếm đúng một lần, sau commit) — Counter, nhãn `provider`, `result` (`otp_sent`/`no_otp`/`pending_approval`).</summary>
    public const string ShippingCodAdjustRequestedTotal = "shipping_cod_adjust_requested_total";

    /// <summary>Số lần đổi COD đã xác nhận bằng đọc lại từ hãng — Counter, nhãn `provider`.</summary>
    public const string ShippingCodAdjustConfirmedTotal = "shipping_cod_adjust_confirmed_total";

    /// <summary>Số lần đổi COD không thành — Counter, nhãn `provider`, `reason` (`otp_invalid`/`otp_expired`/`permission_denied`/`status_not_allowed`/`amount_invalid`/`not_found`/`unknown`). `unknown` = chưa biết hãng đã áp chưa, phải đối soát.</summary>
    public const string ShippingCodAdjustFailedTotal = "shipping_cod_adjust_failed_total";

    /// <summary>Số lệch tiền COD mới phát hiện (đổi COD lẫn đối soát vận đơn) — Counter, nhãn `provider`.</summary>
    public const string ShippingCodAmountMismatchTotal = "shipping_cod_amount_mismatch_total";

    /// <summary>Tổng tiền COD đã thu, đơn vị ĐỒNG — Counter, nhãn `provider`.</summary>
    public const string ShippingCodCollectedAmountTotal = "shipping_cod_collected_amount_total";

    /// <summary>🚨 GAUGE: tổng tiền COD chưa thu, đơn vị ĐỒNG; không nhãn.</summary>
    public const string ShippingCodPendingAmount = "shipping_cod_pending_amount";

    /// <summary>Toàn bộ tên metric — nguồn sự thật duy nhất cho test `TC-06`.</summary>
    public static readonly IReadOnlyList<string> All =    [
        MessagingOutboxPending,
        MessagingInboxFailedTotal,
        MessagingDlqSize,
        MessagingDlqReplayedTotal,
        LockTimeoutTotal,
        LockSkippedTotal,
        LockTtlExceededTotal,
        HttpRequestDurationSeconds,
        PaymentWebhookRejectedTotal,
        ChannelSyncFailedTotal,

        // 🚨 **ĐÃ TỪNG THIẾU Ở ĐÂY** (phát hiện 17/10/2026): hằng số `InventoryReconMismatchSkus` **có**
        // nhưng **không** nằm trong danh sách ⇒ 🔒 danh sách này **không còn** là *"nguồn sự thật duy nhất"*
        // như chú thích của nó nói. ⚠️ Và **không có test nào bắt** điều đó (test chỉ kiểm chiều
        // *"mọi tên trong `All` đều hợp lệ"*, **không** kiểm chiều *"mọi hằng số đều có trong `All`"*).
        // 📌 Đây là **nợ thật** đã ghi ở §26.
        InventoryReconMismatchSkus,

        TaxUnclassifiedSkus,
        PaymentReconUnresolved,
        PaymentReconChangedTotal,
        LoggingFailuresTotal,
        // 🆕 `SAL-003` NFR-012 (24/10/2026)
        SalesOrderTransitionTotal,
        SalesReturnRequestedTotal,
        SalesReturnClosedTotal,
        SalesRefundedMinorUnitsTotal,
        SalesRefundUnknownTotal,
        // 🆕 `WP-18` — `ADDR-001` NFR-008/009 (26/11/2026)
        AddressCatalogSyncTotal,
        AddressCatalogCacheHitsTotal,
        AddressCatalogCacheMissesTotal,
        AddressRenormalizeRequiredTotal,
        // 🆕 `WP-22` — `NOT-001` (26/11/2026): 7 metric thông báo → 19→26.
        NotificationQueuedTotal,
        NotificationDispatchedTotal,
        NotificationQueueFailedTotal,
        NotificationRenderFailedTotal,
        NotificationQueueBacklog,
        NotificationDispatchLeaseExpiredTotal,
        NotificationWindowSuppressedTotal,
        // 🆕 `REP-001` / `WP-26` (27/11/2026): 4 metric read-model → 26→30.
        ReportingWatermarkLagSeconds,
        ReportingProjectionFailedTotal,
        ReportingRowsWrittenTotal,
        ReportingReplaceConflictTotal,
        // 🆕 `PRO-002` (`WP-24`) — 9 metric khuyến mãi.
        PromotionEvalDurationSeconds,
        PromotionEvalBudgetExceededTotal,
        PromotionConditionRejectedTotal,
        PromotionAppliedTotal,
        PromotionUsageLimitHitTotal,
        PromotionCandidatesTruncatedTotal,
        PromotionVoucherReservedTotal,
        PromotionVoucherReleasedTotal,
        PromotionVoucherReservationExpiredTotal,
        // 🆕 `LOY-001` (`WP-31`, `W31-2c` ③b) — 7 metric điểm thưởng.
        LoyaltyPointsEarnedTotal,
        LoyaltyPointsRedeemedTotal,
        LoyaltyExpiryJobSkippedTotal,
        LoyaltyNegativeBalanceBlockedTotal,
        LoyaltyReconciliationDifference,
        LoyaltyPointsExpiringSoon,
        LoyaltyOrphanRedemptionTotal,
        // 🆕 `SHP-001` (`WP-20`, `W20-2g`) — 3 counter vận chuyển (gauge `shipping_shipments_pending_submit` thuộc lát `2h`).
        ShippingCarrierCallFailedTotal,
        ShippingShipmentDuplicateIgnoredTotal,
        ShippingFeeDiscrepancyTotal,
        // 🆕 `W20-2h` — gauge thứ 4 (D-523 (11)): vận đơn chờ job thử lại.
        ShippingShipmentsPendingSubmit,
        // 🆕 `SHP-002` (`WP-21`, `W21-2c1`) — 7 metric webhook/đối soát (51 → 58).
        ShippingWebhookReceivedTotal,
        ShippingWebhookRejectedTotal,
        ShippingReconcileFailedTotal,
        ShippingReconcileDiscrepancyTotal,
        ShippingWebhookMissingTotal,
        ShippingShipmentsStuck,
        ShippingStatusSkippedTotal,
        // `SHP-003` (`W28-2c`) — 6 metric đổi COD.
        ShippingCodAdjustRequestedTotal,
        ShippingCodAdjustConfirmedTotal,
        ShippingCodAdjustFailedTotal,
        ShippingCodAmountMismatchTotal,
        ShippingCodCollectedAmountTotal,
        ShippingCodPendingAmount
    ];

    /// <summary>
    /// 🚨 **BẢNG "KÝ HIỆU NÀO ĐƯỢC GỌI Ở NƠI PHÁT" — có đủ cho MỌI tên đã đăng ký, kể cả tên CHƯA có nơi phát.**
    ///
    /// 🔑 **VÌ SAO CẦN (đo được, `S10` 21/10/2026):** từ 13/10/2026 tài liệu nói *"12 metric ĐÃ CÓ NƠI PHÁT"*,
    /// ⚠️ nhưng **chưa bao giờ** có phép kiểm nào đối chiếu *"đã đăng ký"* với *"có chỗ gọi thật"*.
    /// 📌 Đo lại bằng cách quét `src/` + `modules/` + `shared/` (`S16`, 29/10/2026): **15/16** tên có điểm phát,
    /// **1/16 KHÔNG** (`messaging_dlq_replayed_total` — chưa có luồng phát lại thật). ⇒ 🔒 Con số *"12/12"*
    /// trong tài liệu cũ là **nói quá**, và nó tồn tại được **chính vì** không có phép kiểm nào.
    /// ✅ **`S16b` (29/10/2026): 16/16** — `DeadLetterAppService.PhatLaiAsync` phát lại event thật lên bus
    /// (qua outbox) và **chỉ** tăng counter **sau khi** commit; `ChuaCoNoiPhat` nay **rỗng**.
    ///
    /// ✅ **CÁCH ĐÓNG NỢ (không phải bằng cách thêm chữ vào tài liệu):** mỗi tên metric có **ký hiệu** để tìm,
    /// và `MetricEmitterTests` khẳng định **CẢ HAI CHIỀU** bằng cách quét mã nguồn:
    /// <list type="number">
    ///   <item>tên **KHÔNG** nằm trong <see cref="ChuaCoNoiPhat"/> ⇒ **phải** tìm thấy lời gọi thật
    ///     (`.<ký hiệu>.Add(`, `.<ký hiệu>.Record(`, hoặc `.<ký hiệu>(`) ở `src`/`modules`/`shared`;</item>
    ///   <item>tên **nằm trong** <see cref="ChuaCoNoiPhat"/> ⇒ **KHÔNG** được có lời gọi nào (nếu có ⇒ khai báo
    ///     **đã cũ** ⇒ phải xoá khỏi danh sách nợ);</item>
    ///   <item>bảng này phủ **đúng** `All` — không thiếu, không thừa.</item>
    /// </list>
    /// 🔑 Nhờ vậy con số *"có nơi phát"* **không thể trôi** nữa: nó là **kết quả của một phép đo trong CI**,
    /// không phải một câu trong tài liệu.
    ///
    /// ⚠️ **Ký hiệu dùng `nameof(...)`** ⇒ 🔒 đổi tên thành viên trong `eCommerceMetrics` là **lỗi build**,
    /// không phải một bảng lặng lẽ sai (bảng viết bằng chuỗi thì `nameof` mới là nguồn sự thật).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> KyHieuMetric =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [MessagingOutboxPending] = nameof(eCommerceMetrics.SetMessagingOutboxPending),
            [MessagingInboxFailedTotal] = nameof(eCommerceMetrics.MessagingInboxFailed),
            [MessagingDlqSize] = nameof(eCommerceMetrics.SetMessagingDlqSize),
            [MessagingDlqReplayedTotal] = nameof(eCommerceMetrics.MessagingDlqReplayed),
            [LockTimeoutTotal] = nameof(eCommerceMetrics.LockTimeout),
            [LockSkippedTotal] = nameof(eCommerceMetrics.LockSkipped),
            [LockTtlExceededTotal] = nameof(eCommerceMetrics.LockTtlExceeded),
            [HttpRequestDurationSeconds] = nameof(eCommerceMetrics.HttpRequestDurationSeconds),
            [PaymentWebhookRejectedTotal] = nameof(eCommerceMetrics.PaymentWebhookRejected),
            [ChannelSyncFailedTotal] = nameof(eCommerceMetrics.ChannelSyncFailed),
            [InventoryReconMismatchSkus] = nameof(eCommerceMetrics.SetInventoryReconMismatchSkus),
            [TaxUnclassifiedSkus] = nameof(eCommerceMetrics.SetTaxUnclassifiedSkus),
            [PaymentReconUnresolved] = nameof(eCommerceMetrics.SetPaymentReconUnresolved),
            [PaymentReconChangedTotal] = nameof(eCommerceMetrics.PaymentReconChanged),
            [LoggingFailuresTotal] = nameof(eCommerceMetrics.LoggingFailures),
            [SalesOrderTransitionTotal] = nameof(eCommerceMetrics.SalesOrderTransition),
            [SalesReturnRequestedTotal] = nameof(eCommerceMetrics.SalesReturnRequested),
            [SalesReturnClosedTotal] = nameof(eCommerceMetrics.SalesReturnClosed),
            [SalesRefundedMinorUnitsTotal] = nameof(eCommerceMetrics.SalesRefundedMinorUnits),
            [SalesRefundUnknownTotal] = nameof(eCommerceMetrics.SalesRefundUnknown),
            [AddressCatalogSyncTotal] = nameof(eCommerceMetrics.AddressCatalogSync),
            [AddressCatalogCacheHitsTotal] = nameof(eCommerceMetrics.AddressCatalogCacheHits),
            [AddressCatalogCacheMissesTotal] = nameof(eCommerceMetrics.AddressCatalogCacheMisses),
            [AddressRenormalizeRequiredTotal] = nameof(eCommerceMetrics.AddressRenormalizeRequired),
            // 🆕 `WP-22` (`NOT-001`)
            [NotificationQueuedTotal] = nameof(eCommerceMetrics.NotificationQueued),
            [NotificationDispatchedTotal] = nameof(eCommerceMetrics.NotificationDispatched),
            [NotificationQueueFailedTotal] = nameof(eCommerceMetrics.NotificationQueueFailed),
            [NotificationRenderFailedTotal] = nameof(eCommerceMetrics.NotificationRenderFailed),
            [NotificationQueueBacklog] = nameof(eCommerceMetrics.SetNotificationQueueBacklog),
            [NotificationDispatchLeaseExpiredTotal] = nameof(eCommerceMetrics.NotificationDispatchLeaseExpired),
            [NotificationWindowSuppressedTotal] = nameof(eCommerceMetrics.NotificationWindowSuppressed),
            // 🆕 `REP-001` / `WP-26`
            [ReportingWatermarkLagSeconds] = nameof(eCommerceMetrics.SetReportingWatermarkLagSeconds),
            [ReportingProjectionFailedTotal] = nameof(eCommerceMetrics.ReportingProjectionFailed),
            [ReportingRowsWrittenTotal] = nameof(eCommerceMetrics.ReportingRowsWritten),
            [ReportingReplaceConflictTotal] = nameof(eCommerceMetrics.ReportingReplaceConflict),
            // 🆕 `PRO-002` (`WP-24`)
            [PromotionEvalDurationSeconds] = nameof(eCommerceMetrics.PromotionEvalDurationSeconds),
            [PromotionEvalBudgetExceededTotal] = nameof(eCommerceMetrics.PromotionEvalBudgetExceeded),
            [PromotionConditionRejectedTotal] = nameof(eCommerceMetrics.PromotionConditionRejected),
            [PromotionAppliedTotal] = nameof(eCommerceMetrics.PromotionApplied),
            [PromotionUsageLimitHitTotal] = nameof(eCommerceMetrics.PromotionUsageLimitHit),
            [PromotionCandidatesTruncatedTotal] = nameof(eCommerceMetrics.PromotionCandidatesTruncated),
            [PromotionVoucherReservedTotal] = nameof(eCommerceMetrics.PromotionVoucherReserved),
            [PromotionVoucherReleasedTotal] = nameof(eCommerceMetrics.PromotionVoucherReleased),
            [PromotionVoucherReservationExpiredTotal] = nameof(eCommerceMetrics.PromotionVoucherReservationExpired),
            // 🆕 `LOY-001` (`WP-31`)
            [LoyaltyPointsEarnedTotal] = nameof(eCommerceMetrics.LoyaltyPointsEarned),
            [LoyaltyPointsRedeemedTotal] = nameof(eCommerceMetrics.LoyaltyPointsRedeemed),
            [LoyaltyExpiryJobSkippedTotal] = nameof(eCommerceMetrics.LoyaltyExpiryJobSkipped),
            [LoyaltyNegativeBalanceBlockedTotal] = nameof(eCommerceMetrics.LoyaltyNegativeBalanceBlocked),
            [LoyaltyReconciliationDifference] = nameof(eCommerceMetrics.SetLoyaltyReconciliationDifference),
            [LoyaltyPointsExpiringSoon] = nameof(eCommerceMetrics.SetLoyaltyPointsExpiringSoon),
            [LoyaltyOrphanRedemptionTotal] = nameof(eCommerceMetrics.LoyaltyOrphanRedemption),
            // 🆕 `SHP-001` (`WP-20`)
            [ShippingCarrierCallFailedTotal] = nameof(eCommerceMetrics.ShippingCarrierCallFailed),
            [ShippingShipmentDuplicateIgnoredTotal] = nameof(eCommerceMetrics.ShippingShipmentDuplicateIgnored),
            [ShippingFeeDiscrepancyTotal] = nameof(eCommerceMetrics.ShippingFeeDiscrepancy),
            [ShippingShipmentsPendingSubmit] = nameof(eCommerceMetrics.SetShippingShipmentsPendingSubmit),
            // 🆕 `SHP-002` (`WP-21`)
            [ShippingWebhookReceivedTotal] = nameof(eCommerceMetrics.ShippingWebhookReceived),
            [ShippingWebhookRejectedTotal] = nameof(eCommerceMetrics.ShippingWebhookRejected),
            [ShippingReconcileFailedTotal] = nameof(eCommerceMetrics.ShippingReconcileFailed),
            [ShippingReconcileDiscrepancyTotal] = nameof(eCommerceMetrics.ShippingReconcileDiscrepancy),
            [ShippingWebhookMissingTotal] = nameof(eCommerceMetrics.ShippingWebhookMissing),
            [ShippingShipmentsStuck] = nameof(eCommerceMetrics.SetShippingShipmentsStuck),
            [ShippingStatusSkippedTotal] = nameof(eCommerceMetrics.ShippingStatusSkipped),
            // `SHP-003` (`W28-2c`)
            [ShippingCodAdjustRequestedTotal] = nameof(eCommerceMetrics.ShippingCodAdjustRequested),
            [ShippingCodAdjustConfirmedTotal] = nameof(eCommerceMetrics.ShippingCodAdjustConfirmed),
            [ShippingCodAdjustFailedTotal] = nameof(eCommerceMetrics.ShippingCodAdjustFailed),
            [ShippingCodAmountMismatchTotal] = nameof(eCommerceMetrics.ShippingCodAmountMismatch),
            [ShippingCodCollectedAmountTotal] = nameof(eCommerceMetrics.ShippingCodCollectedAmount),
            [ShippingCodPendingAmount] = nameof(eCommerceMetrics.SetShippingCodPendingAmount)
        };

    /// <summary>
    /// 🚨 **CÁC METRIC ĐÃ ĐĂNG KÝ NHƯNG CHƯA CÓ ĐIỂM PHÁT** — mỗi dòng ghi **vì sao** và **cần gì** để đóng.
    ///
    /// 📌 **Đây là nợ THẬT, không phải danh sách cho vui:** metric đã khai báo mà không ai phát là
    /// **nói dối** (`coding-conventions`: *"Mọi metric phải có nơi phát"*). 🔑 Danh sách này tồn tại
    /// **để con số không bị nói quá** — và `MetricEmitterTests` khoá nó **hai chiều**.
    ///
    /// 🔒 **Đây là TẬP CON của <see cref="KyHieuMetric"/>** (bảng ký hiệu phủ **mọi** tên, kể cả tên chưa
    /// có nơi phát — vì vẫn cần ký hiệu để **chứng minh** là chúng chưa hề được gọi).
    ///
    /// ⚠️ **KHÔNG thêm tên vào đây để làm test xanh** khi lẽ ra chỉ cần thêm **một dòng gọi**:
    /// mỗi mục ở đây phải có **hạ tầng còn thiếu** nêu rõ (nếu không có lý do đó, hãy **phát metric**).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> ChuaCoNoiPhat =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // ✅ **RỖNG TỪ 29/10/2026 (`S16b`)** — không còn metric nào đã đăng ký mà chưa có điểm phát.
            // 📌 `MessagingDlqReplayedTotal` **ĐÃ ĐÓNG NỢ**: `DeadLetterAppService.PhatLaiAsync` **publish lại
            // event gốc** lên `IDistributedEventBus` (`useOutbox: true`, cùng UoW với dấu `ReplayedAtUtc`) rồi
            // mới tăng counter. 🔑 Điều kiện để xoá khỏi danh sách này **không** phải "đã có luồng đánh dấu" —
            // mà là **đã có luồng PHÁT LẠI THẬT**; đếm *"đánh dấu đã xử lý"* thành *"đã phát lại"* là **nói dối**
            // (`XC-005` §19.3/§20.3).
            // 🔒 KHÔNG được thêm lại tên nào vào đây để làm test xanh — `MetricEmitterTests` kiểm **hai chiều**
            // và sẽ ĐỎ nếu khai "chưa có" trong khi mã đã có lời gọi.
            //
            // 🆕 `PRO-002` (`WP-24`) — 3 metric GIỮ/NHẢ LƯỢT VOUCHER thuộc đường ghi của **`PRO-001`**.
            // ✅ `W25-2` (N101): cả 3 **ĐÃ CÓ ĐIỂM PHÁT** ⇒ đã gỡ khỏi danh sách nợ:
            //    `promotion_voucher_reserved_total` (ReserveAsync) · `promotion_voucher_released_total`
            //    (ReleaseAsync + job) · `promotion_voucher_reservation_expired_total` (job `voucher-expiry`, `D-306`).
            // `promotion_applied_total` phát **sau commit** ở `Sales` khi TẠO ĐƠN (`SAL-001`); WP-24 chỉ giữ chỗ,
            // chưa tạo `Order` ⇒ chưa có điểm phát thật. Đóng khi `Sales` tạo đơn + áp khuyến mãi.
            [PromotionAppliedTotal] = "Sales chưa tạo Order ở WP-24 (SAL-001) — chưa có mốc 'sau commit'.",
            // 🆕 `LOY-001` (`WP-31`): SRS §7.1 gắn `LoyaltyPointsExpiringSoonEto` là "đề xuất" và chưa định job/`N` ngày ⇒ chưa có điểm phát thật.
            // Đóng khi `ba` chốt job nhắc hết hạn (số `N`, chu kỳ) — KHÔNG bịa job ở lượt ③b.
            [LoyaltyPointsExpiringSoon] = "SRS LOY-001 §7.1 chưa định job/số ngày N cho 'sắp hết hạn' (ETO ExpiringSoon ở trạng thái đề xuất).",
            // 🆕 `SHP-002` (`WP-21`, `W21-2c1`): B1 (receiver) chỉ phát `shipping_webhook_received_total` + `shipping_webhook_rejected_total`. 5 metric còn lại thuộc hạ tầng CHƯA dựng — nợ có chủ, đóng ở lát nêu:
            // ✅ `W21-2c2` (N251): `shipping_status_skipped_total` ĐÃ CÓ ĐIỂM PHÁT (`ShipmentEventProcessor` → `ShippingWebhookTelemetry.StatusSkipped`, sau commit) ⇒ đã gỡ khỏi danh sách nợ.
            // ✅ `W21-2c2` (N251): `shipping_reconcile_discrepancy_total` ĐÃ CÓ ĐIỂM PHÁT (`ShipmentDiscrepancyWriter` → `ShippingWebhookTelemetry.DiscrepancyDetected`, sau commit) ⇒ đã gỡ khỏi danh sách nợ.
            // ✅ `W21-2d` lượt 2 (N253): `shipping_reconcile_failed_total` + `shipping_webhook_missing_total` ĐÃ CÓ ĐIỂM PHÁT (`ShipmentReconciler` → `ShippingWebhookTelemetry.ReconcileFailed`/`WebhookMissing`, sau commit) ⇒ đã gỡ khỏi danh sách nợ.
            // ✅ `W21-2d` lượt 3 (N253): `shipping_shipments_stuck` ĐÃ CÓ ĐIỂM PHÁT (`ShipmentReconcileJob` → `SetShippingShipmentsStuck` mỗi nhịp) ⇒ gỡ khỏi danh sách nợ — `ChuaCoNoiPhat` nay RỖNG lần nữa (chỉ còn `PromotionAppliedTotal`, `LoyaltyPointsExpiringSoon`).
            // ✅ `SHP-003` (`W28-2d2`): `shipping_cod_collected_amount_total` (handler ShipmentDeliveredEto + quét bù) và `shipping_cod_pending_amount` (`CodReconcileJob`) ĐÃ CÓ ĐIỂM PHÁT ⇒ đã gỡ khỏi danh sách nợ.
        };
}

/// <summary>
/// Tên **nhãn (tag)** được phép — mọi nhãn phải nằm ở đây.
///
/// 🚨 `XC-005` BR-009: **CẤM** nhãn có cardinality cao. Mỗi giá trị nhãn tạo **một chuỗi thời gian riêng**
/// trong hệ thống metric ⇒ gắn `orderId`/`sku`/`userId`/`correlationId` sẽ **nổ** bộ nhớ hệ thống metric.
/// Cần truy vết theo các giá trị đó ⇒ dùng **log** (đã có `CorrelationId`).
/// </summary>
public static class eCommerceMetricTags
{
    public const string Channel = "channel";
    public const string Provider = "provider";
    public const string EventName = "eventName";
    public const string Status = "status";
    public const string Reason = "reason";
    public const string Kind = "kind";
    public const string Module = "module";
    public const string Result = "result";
    public const string Method = "method";
    public const string Route = "route";

    /// <summary>`SAL-003` NFR-012 — nhãn **trục** (`Fulfillment`/`Payment`/`Reconciliation`/`Closure`).</summary>
    public const string Axis = "axis";

    /// <summary>`SAL-003` NFR-012 — trạng thái **trước** (số enum của trục; hữu hạn).</summary>
    public const string FromStatus = "from";

    /// <summary>`SAL-003` NFR-012 — trạng thái **sau** (số enum của trục; hữu hạn).</summary>
    public const string ToStatus = "to";

    /// <summary>`ADDR-001` — đường nạp danh mục: `job` / `import` (hữu hạn).</summary>
    public const string Trigger = "trigger";

    /// <summary>`ADDR-001` — kết cục lượt nạp: `applied` / `blocked` / `error` / `skipped` (hữu hạn).</summary>
    public const string Outcome = "outcome";

    /// <summary>`REP-001` / `WP-26` — phép chiếu read-model: `ban-hang` / `ton-kho` (hữu hạn).</summary>
    public const string Projection = "projection";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Channel, Provider, EventName, Status, Reason, Kind, Module, Result, Method, Route,
        Axis, FromStatus, ToStatus, Trigger, Outcome, Projection
    ];

    /// <summary>Nhãn **BỊ CẤM** vì cardinality cao — test `TC-07` chặn nếu chúng lọt vào danh sách cho phép.</summary>
    public static readonly IReadOnlyList<string> Forbidden =
    [
        "orderId", "orderNumber", "sku", "userId", "correlationId", "email", "phone", "lockKey",
        // 🆕 `PRO-002` §8 — nhãn định danh cardinality cao, chỉ dùng ở log.
        "promotionId", "voucherCode", "customerId"
    ];
}

/// <summary>
/// Phát **16 metric** bằng `System.Diagnostics.Metrics` **có sẵn trong .NET** — **KHÔNG thêm gói NuGet nào**.
///
/// 🎯 VÌ SAO CÁCH NÀY (chốt Q1 của `XC-005` theo hướng thực dụng):
///   `Meter`/`Counter`/`Histogram`/`ObservableGauge` nằm trong BCL (.NET 6+). Chọn công cụ thu thập
///   (OpenTelemetry → Prometheus/Grafana…) là việc của **tầng xuất**, có thể thêm **sau** mà **không phải
///   sửa nơi phát metric**. 📌 `S16` (29/10/2026): **15/16** metric có điểm phát thật; `S16b` (cùng ngày):
///   **16/16** — `messaging_dlq_replayed_total` có điểm phát ở `DeadLetterAppService.PhatLaiAsync`
///   (xem `ChuaCoNoiPhat`, nay rỗng).
///
/// 📌 Gauge dùng cơ chế "giá trị do nơi phát cập nhật" (`Set…`), vì ta không có nguồn pull định kỳ.
/// </summary>
public sealed class eCommerceMetrics : ISingletonDependency
{
    public const string MeterName = "eCommerce";
    public const string MeterVersion = "1.0.0";

    private readonly Meter _meter;

    // ---- Counter ----
    public Counter<long> MessagingInboxFailed { get; }

    /// <summary>
    /// 🚨 **SỐ LẦN PHÁT LẠI DLQ THÀNH CÔNG** (`XC-002` NFR-009).
    /// 🔒 Chỉ tăng **sau khi** UoW (dấu `ReplayedAtUtc` + dòng outbox) đã **commit** ⇒ không đếm một lần
    /// phát lại có thể bị rollback. 📌 Không tăng khi: dòng đã phát lại trước đó (idempotent), `TenSuKien`
    /// không ánh xạ được (fail-closed), payload không deserialize được, hoặc publish/commit ném.
    /// Nhãn: `eventName` (hữu hạn — số loại sự kiện) · `result` = `ok` (`XC-005` §5.1).
    /// </summary>
    public Counter<long> MessagingDlqReplayed { get; }

    public Counter<long> LockTimeout { get; }
    public Counter<long> LockSkipped { get; }
    public Counter<long> LockTtlExceeded { get; }
    public Counter<long> PaymentWebhookRejected { get; }
    public Counter<long> ChannelSyncFailed { get; }
    public Counter<long> LoggingFailures { get; }

    /// <summary>`REC-001` mục 7 — số lần lượt đối soát **đổi** trạng thái giao dịch (nhãn `result`).</summary>
    public Counter<long> PaymentReconChanged { get; }

    /// <summary>`SAL-003` NFR-012 — số lần chuyển trạng thái đơn, nhãn `axis`/`from`/`to`.</summary>
    public Counter<long> SalesOrderTransition { get; }

    /// <summary>`SAL-006` §8.5 — số yêu cầu tạo phiếu trả, nhãn `channel`/`result`.</summary>
    public Counter<long> SalesReturnRequested { get; }

    /// <summary>`SAL-006` §8.5 — số lần đóng phiếu trả, nhãn `channel`/`result`.</summary>
    public Counter<long> SalesReturnClosed { get; }

    /// <summary>`SAL-006` §8.5 — tổng tiền hoàn theo đơn vị nhỏ nhất, nhãn `channel`/`result`.</summary>
    public Counter<long> SalesRefundedMinorUnits { get; }

    /// <summary>`SAL-006` §8.5 — lần hoàn qua cổng chưa có kết luận, nhãn `channel`/`result` (`unknown`/`overdue`).</summary>
    public Counter<long> SalesRefundUnknown { get; }

    /// <summary>`ADDR-001` NFR-008 — số lượt nạp danh mục ĐVHC, nhãn `trigger`/`outcome`.</summary>
    public Counter<long> AddressCatalogSync { get; }

    /// <summary>`ADDR-001` NFR-008 — số lần cache danh mục **trúng** (chẩn đoán cache có tác dụng).</summary>
    public Counter<long> AddressCatalogCacheHits { get; }

    /// <summary>`ADDR-001` NFR-008 — số lần cache danh mục **trượt**.</summary>
    public Counter<long> AddressCatalogCacheMisses { get; }

    /// <summary>`ADDR-003` — số địa chỉ job soát lại đưa vào hàng đợi xác nhận.</summary>
    public Counter<long> AddressRenormalizeRequired { get; }

    // ---- Nghiệp vụ THÔNG BÁO (`NOT-001`) ----
    public Counter<long> NotificationQueued { get; }
    public Counter<long> NotificationDispatched { get; }
    public Counter<long> NotificationQueueFailed { get; }
    public Counter<long> NotificationRenderFailed { get; }
    public Counter<long> NotificationDispatchLeaseExpired { get; }
    public Counter<long> NotificationWindowSuppressed { get; }

    // ---- Read-model BÁO CÁO (`REP-001` / `WP-26`) ----
    /// <summary>Cửa sổ lỗi / đối chiếu phát hiện lệch — nhãn `projection`, `reason`.</summary>
    public Counter<long> ReportingProjectionFailed { get; }

    /// <summary>Số dòng đã ghi (thay thế) mỗi cửa sổ — nhãn `projection`.</summary>
    public Counter<long> ReportingRowsWritten { get; }

    /// <summary>Số lần chạm thay thế (mỗi cửa sổ ghi lại) — nhãn `projection`.</summary>
    public Counter<long> ReportingReplaceConflict { get; }

    // ---- KHUYẾN MÃI (`PRO-002`) ----
    public Counter<long> PromotionEvalBudgetExceeded { get; }
    public Counter<long> PromotionConditionRejected { get; }
    public Counter<long> PromotionApplied { get; }
    public Counter<long> PromotionUsageLimitHit { get; }
    public Counter<long> PromotionCandidatesTruncated { get; }
    public Counter<long> PromotionVoucherReserved { get; }
    public Counter<long> PromotionVoucherReleased { get; }
    public Counter<long> PromotionVoucherReservationExpired { get; }

    // ---- ĐIỂM THƯỞNG (`LOY-001`) ----
    public Counter<long> LoyaltyPointsEarned { get; }
    public Counter<long> LoyaltyPointsRedeemed { get; }
    public Counter<long> LoyaltyExpiryJobSkipped { get; }
    public Counter<long> LoyaltyNegativeBalanceBlocked { get; }
    public Counter<long> LoyaltyOrphanRedemption { get; }

    // ---- VẬN CHUYỂN (`SHP-001`) ----
    public Counter<long> ShippingCarrierCallFailed { get; }
    public Counter<long> ShippingShipmentDuplicateIgnored { get; }
    public Counter<long> ShippingFeeDiscrepancy { get; }

    // ---- VẬN CHUYỂN — webhook & đối soát (`SHP-002`) ----
    public Counter<long> ShippingWebhookReceived { get; }
    public Counter<long> ShippingWebhookRejected { get; }
    public Counter<long> ShippingReconcileFailed { get; }
    public Counter<long> ShippingReconcileDiscrepancy { get; }
    public Counter<long> ShippingWebhookMissing { get; }
    public Counter<long> ShippingStatusSkipped { get; }

    // ---- VẬN CHUYỂN — đổi COD (`SHP-003`) ----
    public Counter<long> ShippingCodAdjustRequested { get; }
    public Counter<long> ShippingCodAdjustConfirmed { get; }
    public Counter<long> ShippingCodAdjustFailed { get; }
    public Counter<long> ShippingCodAmountMismatch { get; }
    public Counter<long> ShippingCodCollectedAmount { get; }

    // ---- Histogram ----
    public Histogram<double> HttpRequestDurationSeconds { get; }

    /// <summary>`PRO-002` — độ trễ một lượt đánh giá khuyến mãi, nhãn `kind`.</summary>
    public Histogram<double> PromotionEvalDurationSeconds { get; }

    // ---- Gauge (giá trị do nơi phát cập nhật) ----
    private long _messagingOutboxPending;
    private long _messagingDlqSize;
    private long _inventoryReconMismatchSkus;
    private long _taxUnclassifiedSkus;

    /// <summary>`REC-001` mục 7 — số giao dịch đối soát **cổng không xác nhận được** ở lượt gần nhất.</summary>
    private long _paymentReconUnresolved;

    /// <summary>`NOT-001` — tồn đọng hàng đợi (`ChoGui`) ở lượt gần nhất.</summary>
    private long _notificationQueueBacklog;

    /// <summary>`WP-26` — tuổi dữ liệu (giây) theo `projection`; Gauge đa nhãn cập nhật qua dictionary.</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> _reportingWatermarkLag =
        new(StringComparer.Ordinal);

    /// <summary>`LOY-001` — chênh lệch đối soát điểm (đơn vị **điểm**, 2 chữ số thập phân ⇒ lưu `double` chỉ để đo, không phải tiền).</summary>
    private double _loyaltyReconciliationDifference;

    /// <summary>`LOY-001` — điểm sắp hết hạn (chưa có điểm phát: xem `ChuaCoNoiPhat`).</summary>
    private double _loyaltyPointsExpiringSoon;

    /// <summary>`SHP-001` (`W20-2h`) — số vận đơn chờ job thử lại ở nhịp gần nhất (tổng mọi tenant).</summary>
    private long _shippingShipmentsPendingSubmit;

    /// <summary>`SHP-002` §13 — số vận đơn quá hạn SLA chưa kết thúc ở nhịp đối soát gần nhất.</summary>
    private long _shippingShipmentsStuck;

    /// <summary>`SHP-003` §13 — tổng COD chưa thu (đồng) ở nhịp đối soát gần nhất.</summary>
    private long _shippingCodPendingAmount;

    public void SetMessagingOutboxPending(long value) => Interlocked.Exchange(ref _messagingOutboxPending, value);
    public void SetMessagingDlqSize(long value) => Interlocked.Exchange(ref _messagingDlqSize, value);
    public void SetTaxUnclassifiedSkus(long value) => Interlocked.Exchange(ref _taxUnclassifiedSkus, value);

    /// <summary>
    /// Ghi số giao dịch đối soát **cổng không xác nhận được** (`REC-001` mục 7).
    /// 🚨 **ĐỌC CHO ĐÚNG:** bằng **số giao dịch cần đối soát** ⇒ lượt quét **không mang lại thông tin nào**
    /// ⇒ 🔑 **cấu hình sai hoặc cổng chết**, **KHÔNG PHẢI** *"hệ thống khoẻ"*.
    /// </summary>
    public void SetPaymentReconUnresolved(long value) => Interlocked.Exchange(ref _paymentReconUnresolved, value);

    /// <summary>Ghi số cặp `(kho, SKU)` đang LỆCH khi đối soát kho (`INV-001` ADR-10).</summary>
    public void SetInventoryReconMismatchSkus(long value) => Interlocked.Exchange(ref _inventoryReconMismatchSkus, value);

    /// <summary>`NOT-001` — ghi tồn đọng hàng đợi (`ChoGui`).</summary>
    public void SetNotificationQueueBacklog(long value) => Interlocked.Exchange(ref _notificationQueueBacklog, value);

    /// <summary>
    /// `WP-26` — ghi tuổi dữ liệu (giây) cho một `projection` (`ban-hang`/`ton-kho`). Gauge đa nhãn: mỗi
    /// giá trị là một chuỗi thời gian riêng, tập nhãn **hữu hạn** (2 giá trị) — không vi phạm `XC-005` BR-009.
    /// </summary>
    public void SetReportingWatermarkLagSeconds(long value, string projection)
        => _reportingWatermarkLag[projection] = value;

    /// <summary>`LOY-001` §13 — đặt chênh lệch đối soát điểm (`!= 0` ⇒ cảnh báo). Giá trị là **điểm**, không phải tiền.</summary>
    public void SetLoyaltyReconciliationDifference(decimal value)
        => Volatile.Write(ref _loyaltyReconciliationDifference, (double)value);

    /// <summary>`LOY-001` §13 — đặt số điểm sắp hết hạn (nhắc khách). Chưa có nơi gọi (SRS §7.1 chưa định job).</summary>
    public void SetLoyaltyPointsExpiringSoon(decimal value)
        => Volatile.Write(ref _loyaltyPointsExpiringSoon, (double)value);

    /// <summary>`SHP-001` §13 (`W20-2h`) — ghi số vận đơn chờ job thử lại (worker `ShipmentSubmitRetryWorker` cập nhật mỗi nhịp).</summary>
    public void SetShippingShipmentsPendingSubmit(long value) => Interlocked.Exchange(ref _shippingShipmentsPendingSubmit, value);

    /// <summary>`SHP-002` §13 (`W21-2c1`) — ghi số vận đơn quá hạn SLA chưa kết thúc (job đối soát `W21-2d` cập nhật mỗi nhịp). Chưa có nơi gọi (xem `ChuaCoNoiPhat`).</summary>
    public void SetShippingShipmentsStuck(long value) => Interlocked.Exchange(ref _shippingShipmentsStuck, value);

    /// <summary>`SHP-003` §13 — ghi tổng COD chưa thu, số nguyên đồng.</summary>
    public void SetShippingCodPendingAmount(long value) => Interlocked.Exchange(ref _shippingCodPendingAmount, value);

    public eCommerceMetrics()
        : this(new Meter(MeterName, MeterVersion))
    {
    }

    /// <summary>Dùng cho test: cho phép truyền <see cref="Meter"/> riêng để không đụng meter toàn cục.</summary>
    public eCommerceMetrics(Meter meter)
    {
        _meter = meter;

        MessagingInboxFailed = _meter.CreateCounter<long>(eCommerceMetricNames.MessagingInboxFailedTotal,
            unit: "{event}", description: "Số lần xử lý inbox thất bại (XC-002).");
        MessagingDlqReplayed = _meter.CreateCounter<long>(eCommerceMetricNames.MessagingDlqReplayedTotal,
            unit: "{event}", description: "Số lần phát lại DLQ (XC-002).");
        LockTimeout = _meter.CreateCounter<long>(eCommerceMetricNames.LockTimeoutTotal,
            unit: "{attempt}", description: "Số lần không giành được khoá phân tán (XC-003).");
        LockSkipped = _meter.CreateCounter<long>(eCommerceMetricNames.LockSkippedTotal,
            unit: "{attempt}", description: "Job định kỳ bỏ qua lượt vì khoá đang bận (XC-003).");
        LockTtlExceeded = _meter.CreateCounter<long>(eCommerceMetricNames.LockTtlExceededTotal,
            unit: "{occurrence}",
            description: "Số lần LEASE khoá phân tán bị MẤT (HandleLostToken) — tức vượt TTL, kỳ vọng 0 (XC-003).");
        PaymentWebhookRejected = _meter.CreateCounter<long>(eCommerceMetricNames.PaymentWebhookRejectedTotal,
            unit: "{webhook}", description: "Webhook thanh toán bị từ chối (sai chữ ký, sai số tiền).");
        ChannelSyncFailed = _meter.CreateCounter<long>(eCommerceMetricNames.ChannelSyncFailedTotal,
            unit: "{sync}", description: "Đồng bộ sàn thất bại.");
        LoggingFailures = _meter.CreateCounter<long>(eCommerceMetricNames.LoggingFailuresTotal,
            unit: "{failure}", description: "Ghi log thất bại (logger/sink hỏng) — log là best-effort.");
        PaymentReconChanged = _meter.CreateCounter<long>(eCommerceMetricNames.PaymentReconChangedTotal,
            unit: "{transaction}", description: "Số lần đối soát thanh toán ĐỔI trạng thái giao dịch (REC-001).");
        SalesOrderTransition = _meter.CreateCounter<long>(eCommerceMetricNames.SalesOrderTransitionTotal,
            unit: "{transition}",
            description: "Số lần chuyển trạng thái đơn (SAL-003 NFR-012) — nhãn axis/from/to, CẤM orderId.");
        SalesReturnRequested = _meter.CreateCounter<long>(eCommerceMetricNames.SalesReturnRequestedTotal,
            unit: "{request}",
            description: "Số yêu cầu tạo phiếu trả (SAL-006 §8.5) — nhãn channel/result, CẤM orderId/returnId.");
        SalesReturnClosed = _meter.CreateCounter<long>(eCommerceMetricNames.SalesReturnClosedTotal,
            unit: "{return}",
            description: "Số lần đóng phiếu trả, kể cả bị chặn (SAL-006 §8.5) — nhãn channel/result, CẤM orderId/returnId.");
        SalesRefundedMinorUnits = _meter.CreateCounter<long>(eCommerceMetricNames.SalesRefundedMinorUnitsTotal,
            unit: "{minor_unit}",
            description: "Tổng tiền hoàn theo đơn vị nhỏ nhất (SAL-006 §8.5) — nhãn channel/result, CẤM orderId/returnId.");
        SalesRefundUnknown = _meter.CreateCounter<long>(eCommerceMetricNames.SalesRefundUnknownTotal,
            unit: "{refund}",
            description: "Lần hoàn qua cổng chưa có kết luận (SAL-006 §8.5) — nhãn channel/result (unknown/overdue), CẤM orderId/returnId.");

        AddressCatalogSync = _meter.CreateCounter<long>(eCommerceMetricNames.AddressCatalogSyncTotal,
            unit: "{run}",
            description: "Số lượt nạp danh mục ĐVHC (ADDR-001) — nhãn trigger/outcome, CẤM mã/tỉnh.");
        AddressCatalogCacheHits = _meter.CreateCounter<long>(eCommerceMetricNames.AddressCatalogCacheHitsTotal,
            unit: "{hit}", description: "Số lần cache danh mục ĐVHC trúng (ADDR-001).");
        AddressCatalogCacheMisses = _meter.CreateCounter<long>(eCommerceMetricNames.AddressCatalogCacheMissesTotal,
            unit: "{miss}", description: "Số lần cache danh mục ĐVHC trượt (ADDR-001).");
        AddressRenormalizeRequired = _meter.CreateCounter<long>(eCommerceMetricNames.AddressRenormalizeRequiredTotal,
            unit: "{address}", description: "Số dòng cần xác nhận lại do lô ánh xạ mới (ADDR-003).");

        // 🆕 `NOT-001` (WP-22)
        NotificationQueued = _meter.CreateCounter<long>(eCommerceMetricNames.NotificationQueuedTotal,
            unit: "{item}", description: "Số tin được xếp hàng (NOT-001) — nhãn channel, CẤM email/phone.");
        NotificationDispatched = _meter.CreateCounter<long>(eCommerceMetricNames.NotificationDispatchedTotal,
            unit: "{item}", description: "Số tin đã bàn giao (NOT-001) — nhãn channel/result.");
        NotificationQueueFailed = _meter.CreateCounter<long>(eCommerceMetricNames.NotificationQueueFailedTotal,
            unit: "{item}", description: "Số tin lỗi/hết hạn (NOT-001) — nhãn channel/reason.");
        NotificationRenderFailed = _meter.CreateCounter<long>(eCommerceMetricNames.NotificationRenderFailedTotal,
            unit: "{failure}", description: "Số lần render mẫu tin thất bại (NOT-001) — nhãn reason.");
        NotificationDispatchLeaseExpired = _meter.CreateCounter<long>(eCommerceMetricNames.NotificationDispatchLeaseExpiredTotal,
            unit: "{occurrence}", description: "Số lần lease bàn giao hết hạn được khôi phục (NOT-001).");
        NotificationWindowSuppressed = _meter.CreateCounter<long>(eCommerceMetricNames.NotificationWindowSuppressedTotal,
            unit: "{item}", description: "Số tin bị khử trùng cửa sổ (NOT-001) — nhãn channel.");

        // 🆕 `REP-001` / `WP-26`
        ReportingProjectionFailed = _meter.CreateCounter<long>(eCommerceMetricNames.ReportingProjectionFailedTotal,
            unit: "{failure}",
            description: "Cửa sổ tổng hợp lỗi / đối chiếu phát hiện lệch (REP-001) — nhãn projection, reason.");
        ReportingRowsWritten = _meter.CreateCounter<long>(eCommerceMetricNames.ReportingRowsWrittenTotal,
            unit: "{row}", description: "Số dòng đã ghi (thay thế) mỗi cửa sổ (REP-001) — nhãn projection.");
        ReportingReplaceConflict = _meter.CreateCounter<long>(eCommerceMetricNames.ReportingReplaceConflictTotal,
            unit: "{replace}", description: "Số lần chạm thay thế mỗi cửa sổ (REP-001) — nhãn projection.");

        // 🆕 `PRO-002` (`WP-24`) — 9 metric khuyến mãi.
        PromotionEvalBudgetExceeded = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionEvalBudgetExceededTotal,
            unit: "{eval}", description: "Số lượt đánh giá vượt ngân sách chạy (PRO-002) — nhãn kind.");
        PromotionConditionRejected = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionConditionRejectedTotal,
            unit: "{candidate}", description: "Số candidate bị loại (PRO-002) — nhãn kind, reason (hữu hạn).");
        PromotionApplied = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionAppliedTotal,
            unit: "{order}", description: "Số lượt khuyến mãi được áp (PRO-002) — nhãn kind, channel.");
        PromotionUsageLimitHit = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionUsageLimitHitTotal,
            unit: "{candidate}", description: "Số candidate chạm trần lượt (PRO-002) — nhãn kind.");
        PromotionCandidatesTruncated = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionCandidatesTruncatedTotal,
            unit: "{candidate}", description: "Số candidate bị cắt do MaxCandidatesPerCart (PRO-002) — nhãn kind.");
        PromotionVoucherReserved = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionVoucherReservedTotal,
            unit: "{reservation}", description: "Số lượt giữ voucher (PRO-001) — nhãn kind, result.");
        PromotionVoucherReleased = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionVoucherReleasedTotal,
            unit: "{reservation}", description: "Số lượt nhả voucher (PRO-001) — nhãn reason.");
        PromotionVoucherReservationExpired = _meter.CreateCounter<long>(eCommerceMetricNames.PromotionVoucherReservationExpiredTotal,
            unit: "{reservation}", description: "Số lượt giữ voucher hết TTL (PRO-001) — nhãn kind.");

        // 🆕 `LOY-001` (`WP-31`) — 5 counter điểm thưởng (2 gauge ở dưới). Nhãn hữu hạn; CẤM `customerId`/`orderId`.
        LoyaltyPointsEarned = _meter.CreateCounter<long>(eCommerceMetricNames.LoyaltyPointsEarnedTotal,
            unit: "{entry}", description: "Số bút toán cộng điểm (LOY-001) — nhãn module, channel.");
        LoyaltyPointsRedeemed = _meter.CreateCounter<long>(eCommerceMetricNames.LoyaltyPointsRedeemedTotal,
            unit: "{redemption}", description: "Số lần tiêu điểm (LOY-001) — nhãn module, result.");
        LoyaltyExpiryJobSkipped = _meter.CreateCounter<long>(eCommerceMetricNames.LoyaltyExpiryJobSkippedTotal,
            unit: "{run}", description: "Số nhịp job hết hạn điểm bị bỏ qua vì khoá bận (LOY-001) — nhãn reason.");
        LoyaltyNegativeBalanceBlocked = _meter.CreateCounter<long>(eCommerceMetricNames.LoyaltyNegativeBalanceBlockedTotal,
            unit: "{attempt}", description: "Số lần Customers:0018 chặn tiêu vượt số dư — lưới an toàn bị chạm, kỳ vọng 0 (LOY-001) — nhãn module.");
        LoyaltyOrphanRedemption = _meter.CreateCounter<long>(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal,
            unit: "{redemption}", description: "Lô tiêu điểm mồ côi (LOY-001, D-164) — nhãn result.");

        // 🆕 `SHP-001` (`WP-20`, `W20-2g`) — 3 counter vận chuyển. Nhãn hữu hạn `provider`/`reason`; CẤM mã đơn/vận đơn (truy vết bằng log + CorrelationId).
        ShippingCarrierCallFailed = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingCarrierCallFailedTotal,
            unit: "{call}", description: "Số lời gọi hãng vận chuyển thất bại (SHP-001) — nhãn provider, reason.");
        ShippingShipmentDuplicateIgnored = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal,
            unit: "{shipment}", description: "Số lần hãng báo trùng mã đơn và ta coi là thành công (SHP-001) — nhãn provider.");
        ShippingFeeDiscrepancy = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingFeeDiscrepancyTotal,
            unit: "{shipment}", description: "Số lần phí hãng báo lệch phí ước tính (SHP-001) — nhãn provider.");

        // 🆕 `SHP-002` (`WP-21`, `W21-2c1`) — 6 counter webhook/đối soát (gauge `shipping_shipments_stuck` ở dưới). Nhãn hữu hạn; CẤM mã vận đơn/tenant/IP.
        ShippingWebhookReceived = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingWebhookReceivedTotal,
            unit: "{webhook}", description: "Số webhook vận đơn đã xác thực theo kết quả xử lý (SHP-002) — nhãn provider, result.");
        ShippingWebhookRejected = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingWebhookRejectedTotal,
            unit: "{webhook}", description: "Số webhook vận đơn bị từ chối (SHP-002) — nhãn provider, reason; tăng đột biến ⇒ điều tra tấn công.");
        ShippingReconcileFailed = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingReconcileFailedTotal,
            unit: "{call}", description: "Số lần gọi API hãng thất bại khi đối soát (SHP-002) — nhãn provider.");
        ShippingReconcileDiscrepancy = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingReconcileDiscrepancyTotal,
            unit: "{discrepancy}", description: "Số lệch phát hiện (SHP-002) — nhãn provider, kind.");
        ShippingWebhookMissing = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingWebhookMissingTotal,
            unit: "{shipment}", description: "Số vận đơn đối soát phải sửa lại vì webhook bị mất (SHP-002) — nhãn provider.");
        ShippingStatusSkipped = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingStatusSkippedTotal,
            unit: "{transition}", description: "Số lần chuyển tiến nhiều bước #16 (SHP-002, D-119) — nhãn provider, from, to; chỉ quan sát.");

        // `SHP-003` (`W28-2c`) — 5 counter đổi COD.
        ShippingCodAdjustRequested = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingCodAdjustRequestedTotal,
            unit: "{adjustment}", description: "Số yêu cầu đổi COD đã ghi nhận (SHP-003) — nhãn provider, result.");
        ShippingCodAdjustConfirmed = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingCodAdjustConfirmedTotal,
            unit: "{adjustment}", description: "Số lần đổi COD đã xác nhận bằng đọc lại (SHP-003) — nhãn provider.");
        ShippingCodAdjustFailed = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingCodAdjustFailedTotal,
            unit: "{attempt}", description: "Số lần đổi COD không thành (SHP-003) — nhãn provider, reason; unknown ⇒ phải đối soát.");
        ShippingCodAmountMismatch = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingCodAmountMismatchTotal,
            unit: "{discrepancy}", description: "Số lệch tiền COD mới phát hiện (SHP-003) — nhãn provider.");
        ShippingCodCollectedAmount = _meter.CreateCounter<long>(eCommerceMetricNames.ShippingCodCollectedAmountTotal,
            unit: "{VND}", description: "Tổng tiền COD đã thu, đơn vị đồng (SHP-003) — nhãn provider.");

        HttpRequestDurationSeconds = _meter.CreateHistogram<double>(eCommerceMetricNames.HttpRequestDurationSeconds,
            unit: "s", description: "Độ trễ xử lý request HTTP.");
        PromotionEvalDurationSeconds = _meter.CreateHistogram<double>(eCommerceMetricNames.PromotionEvalDurationSeconds,
            unit: "s", description: "Độ trễ một lượt đánh giá khuyến mãi (PRO-002) — nhãn kind.");

        _meter.CreateObservableGauge(eCommerceMetricNames.MessagingOutboxPending,
            () => Interlocked.Read(ref _messagingOutboxPending),
            unit: "{event}", description: "Số bản ghi outbox đang tồn đọng (XC-002 NFR-003).");
        _meter.CreateObservableGauge(eCommerceMetricNames.MessagingDlqSize,
            () => Interlocked.Read(ref _messagingDlqSize),
            unit: "{event}", description: "Kích thước DLQ — > 0 thì phải cảnh báo (XC-002).");
        // 🚨 **GAUGE NÀY ĐÃ TỪNG BỊ THIẾU HOÀN TOÀN** (phát hiện 17/10/2026 khi rà bảng đăng ký).
        // 📌 Triệu chứng: `SetInventoryReconMismatchSkus(value)` **CÓ** `Interlocked.Exchange` vào biến
        // `_inventoryReconMismatchSkus`, ⚠️ nhưng **KHÔNG có** `CreateObservableGauge` nào đọc biến đó
        // ⇒ 🔒 giá trị ghi vào **MẤT**, và metric `inventory_recon_mismatch_skus` **KHÔNG BAO GIỜ phát**.
        // 🚨 **Và đây là loại hỏng TỆ NHẤT:** job đối soát kho **vẫn chạy**, **vẫn ghi** giá trị, **không có
        // lỗi nào** — chỉ là **không ai** nhận được con số. 🔑 Một gauge *"0 lệch"* trên biểu đồ khi ấy là
        // **LỜI NÓI DỐI**: `0` vì **chưa ai ĐO**, không phải vì **không có lệch** — đúng cái mà chú thích
        // `InventoryReconciliationWorker` nói nó sinh ra để chống.
        // 📌 `TC06_phat_ra_DUNG_..._metric_da_dang_ky` **BẮT ĐƯỢC** điều này ngay khi tôi thêm hằng số vào
        // `All` ⇒ lưới an toàn cũ **có** tác dụng, ⚠️ chỉ là trước đó **không ai** đưa hằng số vào `All`
        // nên **cả hai** chiều đều không được kiểm (xem ca `MOI_hang_so_metric_PHAI_co_trong_All`).
        _meter.CreateObservableGauge(eCommerceMetricNames.InventoryReconMismatchSkus,
            () => Interlocked.Read(ref _inventoryReconMismatchSkus),
            unit: "{pair}",
            description: "Số cặp (kho, SKU) có OnHand LỆCH với SUM(sổ cái) — đối soát định kỳ (INV-001 ADR-10).");
        _meter.CreateObservableGauge(eCommerceMetricNames.TaxUnclassifiedSkus,
            () => Interlocked.Read(ref _taxUnclassifiedSkus),
            unit: "{sku}", description: "Số SKU chưa phân loại thuế — kế toán phải xử lý (XC-006).");
        _meter.CreateObservableGauge(eCommerceMetricNames.PaymentReconUnresolved,
            () => Interlocked.Read(ref _paymentReconUnresolved),
            unit: "{transaction}",
            description: "Số giao dịch đối soát CỔNG KHÔNG XÁC NHẬN ĐƯỢC. Bằng số giao dịch cần đối soát " +
                "nghĩa là lượt quét KHÔNG mang lại thông tin (cấu hình sai / cổng chết) — KHÔNG PHẢI 'khoẻ' (REC-001).");

        _meter.CreateObservableGauge(eCommerceMetricNames.NotificationQueueBacklog,
            () => Interlocked.Read(ref _notificationQueueBacklog),
            unit: "{item}", description: "Số tin tồn đọng ở trạng thái ChoGui (NOT-001).");

        // 🆕 `LOY-001` (`WP-31`) — 2 gauge điểm thưởng, nhãn `module = loyalty`.
        _meter.CreateObservableGauge(eCommerceMetricNames.LoyaltyReconciliationDifference,
            () => new Measurement<double>(
                Volatile.Read(ref _loyaltyReconciliationDifference),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "loyalty")),
            unit: "{point}", description: "Chênh lệch đối soát điểm — != 0 ⇒ cảnh báo (LOY-001 §13).");
        _meter.CreateObservableGauge(eCommerceMetricNames.LoyaltyPointsExpiringSoon,
            () => new Measurement<double>(
                Volatile.Read(ref _loyaltyPointsExpiringSoon),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "loyalty")),
            unit: "{point}", description: "Điểm sắp hết hạn, phục vụ nhắc khách (LOY-001 §13).");

        // 🆕 `SHP-001` (`WP-20`, `W20-2h`) — gauge vận đơn chờ job thử lại (không nhãn).
        _meter.CreateObservableGauge(eCommerceMetricNames.ShippingShipmentsPendingSubmit,
            () => Interlocked.Read(ref _shippingShipmentsPendingSubmit),
            unit: "{shipment}", description: "Số vận đơn SubmitFailed (còn trong diện job) + Submitting chờ job thử lại (SHP-001 §13).");

        // 🆕 `SHP-002` (`WP-21`, `W21-2c1`) — gauge vận đơn quá hạn SLA chưa kết thúc (không nhãn).
        _meter.CreateObservableGauge(eCommerceMetricNames.ShippingShipmentsStuck,
            () => Interlocked.Read(ref _shippingShipmentsStuck),
            unit: "{shipment}", description: "Số vận đơn quá hạn SLA chưa kết thúc — > 0 liên tục ⇒ cảnh báo (SHP-002 §13).");

        // `SHP-003` (`W28-2c`) — gauge tổng COD chưa thu (không nhãn).
        _meter.CreateObservableGauge(eCommerceMetricNames.ShippingCodPendingAmount,
            () => Interlocked.Read(ref _shippingCodPendingAmount),
            unit: "{VND}", description: "Tổng tiền COD chưa thu, đơn vị đồng (SHP-003 §13).");

        // 🆕 `REP-001` / `WP-26` — Gauge đa nhãn theo `projection` (tập hữu hạn: ban-hang/ton-kho).
        _meter.CreateObservableGauge(eCommerceMetricNames.ReportingWatermarkLagSeconds,
            () => _reportingWatermarkLag.Select(kv => new Measurement<long>(
                kv.Value,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, kv.Key))),
            unit: "s", description: "Tuổi dữ liệu tổng hợp (now − LastRunAtUtc) theo projection (REP-001 NFR-003).");
    }
}

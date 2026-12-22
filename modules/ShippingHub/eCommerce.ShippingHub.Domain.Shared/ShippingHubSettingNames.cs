namespace eCommerce.ShippingHub;

/// <summary>
/// <b>TÊN KHOÁ SETTING</b> của module <c>ShippingHub</c> (<c>SHP-001-arch</c> §3.7, <c>D-114</c> P8). MỘT chỗ gõ chuỗi: app service/job/adapter đọc qua
/// <c>ISettingProvider</c> bằng các hằng này, khai mặc định ở <c>ShippingHubSettingDefinitionProvider</c> (Domain).
/// 🔒 Ngưỡng vận hành CHỈ đọc từ Setting; <c>ShippingHubOptions</c> chỉ chứa cấu hình hãng (docreview SRS #44).
/// 🚫 KHÔNG có <c>ShipmentCreateLockTtlSeconds</c> — chưa có cơ chế TTL khoá (§3.7, đo ở <c>W20-2f</c>).
/// </summary>
public static class ShippingHubSettingNames
{
    public const string SubmitRetryPeriodSeconds = "ShippingHub.SubmitRetryPeriodSeconds";
    public const string MaxSubmitAttempts = "ShippingHub.MaxSubmitAttempts";
    public const string StuckSubmittingMinutes = "ShippingHub.StuckSubmittingMinutes";
    public const string RateSyncPeriodSeconds = "ShippingHub.RateSyncPeriodSeconds";
    public const string CallTimeoutSeconds = "ShippingHub.CallTimeoutSeconds";
    public const string MaxRetries = "ShippingHub.MaxRetries";
    public const string LockWaitSeconds = "ShippingHub.LockWaitSeconds";
    public const string FeeEstimateCacheTtlSeconds = "ShippingHub.FeeEstimateCacheTtlSeconds";

    // ── SHP-002 (shp-002 §6.3 (b), SHP-002-arch §3.5 — lát W21-2a): 8 ngưỡng + allowlist IP webhook theo hãng ──
    public const string ReconcilePeriodSeconds = "ShippingHub.ReconcilePeriodSeconds";
    public const string ReconcileBatchSize = "ShippingHub.ReconcileBatchSize";
    public const string MaxReconcileAttempts = "ShippingHub.MaxReconcileAttempts";
    public const string StuckInTransitHours = "ShippingHub.StuckInTransitHours";
    public const string UnprocessedEventRetryMinutes = "ShippingHub.UnprocessedEventRetryMinutes";
    public const string MaxEventProcessAttempts = "ShippingHub.MaxEventProcessAttempts";
    public const string UnmatchedEventWarnMinutes = "ShippingHub.UnmatchedEventWarnMinutes";
    public const string MaxWebhookBodyBytes = "ShippingHub.MaxWebhookBodyBytes";

    // ── SHP-003 (shp-003 §6.3, SHP-003-arch §3.7 — lát W28-2a): 5 Setting theo tenant (trống/tắt ⇒ fail-closed) + 2 ngưỡng vận hành ──
    /// <summary>Ngưỡng duyệt đổi COD (VND); trống ⇒ MỌI lần đổi vào <c>PendingApproval</c>. Giá trị go-live KHÔNG seed (<c>D-597</c>).</summary>
    public const string CodApprovalThresholdAmount = "ShippingHub.Cod.ApprovalThresholdAmount";
    /// <summary>Trần số lần đổi mỗi vận đơn/ngày; trống ⇒ không so trần nhưng MỌI lần đổi vào <c>PendingApproval</c> (<c>D-600</c>).</summary>
    public const string CodMaxAdjustmentsPerShipmentPerDay = "ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay";
    /// <summary>Bật ⇒ người duyệt phải khác người yêu cầu (<c>D-601</c>); mặc định tắt.</summary>
    public const string CodRequireDistinctApprover = "ShippingHub.Cod.RequireDistinctApprover";
    /// <summary>Hạn OTP (giây); trống mà hãng cần OTP ⇒ <c>0101</c> (<c>D-602</c>).</summary>
    public const string CodOtpTtlSeconds = "ShippingHub.Cod.OtpTtlSeconds";
    /// <summary>Trần số lần thử OTP; trống mà hãng cần OTP ⇒ <c>0101</c> (<c>D-603</c>).</summary>
    public const string CodOtpMaxAttempts = "ShippingHub.Cod.OtpMaxAttempts";
    public const string CodStaleRequestMinutes = "ShippingHub.Cod.StaleRequestMinutes";
    public const string CodReconcilePeriodSeconds = "ShippingHub.Cod.ReconcilePeriodSeconds";

    /// <summary>Allowlist CIDR (phân cách dấu phẩy) của GHN — mặc định RỖNG ⇒ từ chối mọi webhook (<c>0207</c>, fail-closed).</summary>
    public const string WebhookIpAllowlistGhn = WebhookIpAllowlistPrefix + ShippingHubConsts.GhnProviderCode;

    /// <summary>Allowlist CIDR của GHTK — mặc định RỖNG (GHTK chưa có verifier ⇒ <c>0207</c> trước bước IP).</summary>
    public const string WebhookIpAllowlistGhtk = WebhookIpAllowlistPrefix + ShippingHubConsts.GhtkProviderCode;

    /// <summary>Tiền tố khoá allowlist — <c>private</c> để không lọt phép đếm hằng công khai (= tập định nghĩa, test S37).</summary>
    private const string WebhookIpAllowlistPrefix = "ShippingHub.WebhookIpAllowlist.";

    /// <summary>
    /// Tên khoá allowlist IP của <paramref name="providerCode"/> (<c>ShippingHub.WebhookIpAllowlist.{providerCode}</c>, chữ thường). Hãng KHÔNG có định nghĩa
    /// (ngoài <c>ghn</c>/<c>ghtk</c>) ⇒ khoá này không tồn tại ở <c>ShippingHubSettingDefinitionProvider</c> ⇒ bên đọc phải fail-closed <c>0207</c> (shp-002 §6.3).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="providerCode"/> rỗng.</exception>
    public static string WebhookIpAllowlist(string providerCode)
    {
        if (string.IsNullOrWhiteSpace(providerCode))
            throw new ArgumentException("providerCode bắt buộc.", nameof(providerCode));
        return WebhookIpAllowlistPrefix + providerCode.Trim().ToLowerInvariant();
    }

    /// <summary>Giá trị mặc định (chuỗi — ABP lưu setting dạng chuỗi), mặc định đề xuất CHƯA ĐO (SRS §6.4).</summary>
    public static class Defaults
    {
        // SHP-002 (shp-002 §6.3 (b)) — CHƯA ĐO, đo lại sau pilot (D-114 P8).
        public const int ReconcilePeriodSeconds = 900;
        public const int ReconcileBatchSize = 200;
        public const int MaxReconcileAttempts = 10;
        public const int StuckInTransitHours = 72;
        public const int UnprocessedEventRetryMinutes = 10;
        public const int MaxEventProcessAttempts = 5;
        public const int UnmatchedEventWarnMinutes = 60;
        public const int MaxWebhookBodyBytes = 65536;

        /// <summary>Allowlist mặc định RỖNG ⇒ fail-closed (<c>D-114</c> R2 <c>SHP-002-Q2</c>).</summary>
        public const string WebhookIpAllowlist = "";

        // SHP-003 (shp-003 §6.3) — trống/tắt là chủ ý (D-114 P1/P12, D-597); 15/900 theo D-604/D-605.
        public const string CodApprovalThresholdAmount = "";
        public const string CodMaxAdjustmentsPerShipmentPerDay = "";
        public const string CodRequireDistinctApprover = "false";
        public const string CodOtpTtlSeconds = "";
        public const string CodOtpMaxAttempts = "";
        public const int CodStaleRequestMinutes = 15;
        public const int CodReconcilePeriodSeconds = 900;

        public const int SubmitRetryPeriodSeconds = 300;
        public const int MaxSubmitAttempts = 5;
        public const int StuckSubmittingMinutes = 15;
        public const int RateSyncPeriodSeconds = 86400;
        public const int CallTimeoutSeconds = 10;
        public const int MaxRetries = 3;
        public const int LockWaitSeconds = 10;
        public const int FeeEstimateCacheTtlSeconds = 300;
    }
}

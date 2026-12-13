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

    /// <summary>Giá trị mặc định (chuỗi — ABP lưu setting dạng chuỗi), mặc định đề xuất CHƯA ĐO (SRS §6.4).</summary>
    public static class Defaults
    {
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

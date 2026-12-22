using eCommerce.ShippingHub.Carriers;

namespace eCommerce.ShippingHub;

/// <summary>
/// Cấu hình ShippingHub — bind section <c>"ShippingHub"</c> ở Host (<c>SHP-001-arch</c> §3.7). 🔒 <b>CHỈ cấu hình hãng</b> (<c>Providers:{code}:…</c>);
/// ngưỡng vận hành (timeout, retry, chu kỳ job, TTL cache…) CHỈ đọc từ ABP Setting <c>ShippingHub.*</c> (<see cref="ShippingHubSettingNames"/>), KHÔNG nằm ở đây.
/// 🔐 <c>appsettings.json</c> chỉ có khoá RỖNG; token/URL thật từ secret ngoài (BR-015) — CẤM commit.
/// </summary>
public class ShippingHubOptions
{
    /// <summary>Cấu hình theo <c>ProviderCode</c> (không phân biệt hoa/thường).</summary>
    public Dictionary<string, ShippingHubProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Cấu hình của một hãng; <c>null</c> khi chưa khai.</summary>
    public ShippingHubProviderOptions? GetProvider(string providerCode)
        => Providers is not null && providerCode is not null && Providers.TryGetValue(providerCode, out var o) ? o : null;
}

/// <summary>Cấu hình MỘT hãng (SRS §6.4). Mọi chuỗi mặc định rỗng ⇒ "chưa cấu hình" (fail-closed — <c>0101</c>).</summary>
public class ShippingHubProviderOptions
{
    public bool Enabled { get; set; }

    /// <summary>🔴 CHƯA có nguồn xác minh (R3-2) — CẤM commit giá trị thật.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>🔒 đọc từ secret ngoài; CẤM commit (BR-015, XC-004 BR-012).</summary>
    public string ApiToken { get; set; } = string.Empty;

    public string ShopId { get; set; } = string.Empty;

    /// <summary>Mô hình địa chỉ hãng chấp nhận (GHN có cờ địa chỉ mới) — mặc định 2 cấp.</summary>
    public CarrierAddressModel AddressModel { get; set; } = CarrierAddressModel.TwoLevel;

    /// <summary>Kho gửi — mã đơn vị CỦA TA theo <c>SchemaVersion</c>, dịch sang mã hãng qua cửa mã <c>D-110</c> (§3.8).</summary>
    public ShippingHubFromAddressOptions FromAddress { get; set; } = new();

    public string DefaultServiceId { get; set; } = string.Empty;

    /// <summary><c>false</c> (mặc định) ⇒ adapter MÔ PHỎNG tất định, luồng lock/UoW/outbox vẫn chạy đủ (A3) — khuôn <c>ShopeeOptions.EnableLiveCalls</c>.</summary>
    public bool EnableLiveCalls { get; set; }

    /// <summary>
    /// ⭐ <c>D-532</c> #4 — mô phỏng phải BẬT RÕ: chỉ khi <c>EnableLiveCalls = false</c> VÀ <c>AllowSimulation = true</c> adapter mới mô phỏng (A3).
    /// Mặc định <c>false</c> ⇒ cả hai cờ tắt ⇒ <c>Failure(Configuration, 0101)</c>, 0 HTTP (quên bật đường thật ở production không âm thầm "tạo vận đơn giả"). Chỉ <c>appsettings.Development.json</c> bật.
    /// </summary>
    public bool AllowSimulation { get; set; }

    /// <summary>Path (sau <c>BaseUrl</c>) tính phí — cấu hình, KHÔNG hard-code (BR-011).</summary>
    public string FeePath { get; set; } = string.Empty;

    public string CreatePath { get; set; } = string.Empty;

    public string CancelPath { get; set; } = string.Empty;

    /// <summary>Cấu hình đổi COD của hãng (<c>shp-003</c> §6.3).</summary>
    public ShippingHubCodProviderOptions Cod { get; set; } = new();
}

/// <summary>
/// Mục <c>ShippingHub:Providers:{code}:Cod</c> (<c>shp-003</c> §6.3). Mặc định của mọi trường là "chưa cấu hình" ⇒ <c>0101</c> (kiểm ở <c>CodProviderGate</c>).
/// KHÔNG có cờ mô phỏng, và <see cref="ShippingHubProviderOptions.AllowSimulation"/> KHÔNG áp sang COD (<c>D-630</c>). Ngưỡng duyệt, trần/ngày, hạn và số lần OTP là Setting theo tenant.
/// </summary>
public class ShippingHubCodProviderOptions
{
    /// <summary>Bật đổi COD ở hãng này. Độc lập với <see cref="ShippingHubProviderOptions.Enabled"/>: tắt hãng (ngừng tạo vận đơn mới) KHÔNG chặn đổi COD của vận đơn đã có (<c>D-636</c>).</summary>
    public bool Enabled { get; set; }

    /// <summary>Hãng có bắt OTP không; <c>null</c> = chưa biết ⇒ <c>0101</c>, không coi là <c>false</c>.</summary>
    public bool? RequiresOtpToChangeCod { get; set; }

    /// <summary>Trần COD của hãng (VND nguyên); trống ⇒ <c>0101</c>. Chỉ là trần hãng, không có trần nội bộ (<c>D-596</c>).</summary>
    public decimal? MaxCodAmount { get; set; }

    /// <summary>Path đổi COD; rỗng ⇒ <c>0101</c>. Chưa xác minh với hãng (Q1/Q2) — CẤM điền suy đoán.</summary>
    public string? CodChangeApiPath { get; set; }

    /// <summary>Path đọc lại COD; rỗng ⇒ <c>0101</c> (không đọc lại được thì không xác nhận được — BR-10).</summary>
    public string? CodReadApiPath { get; set; }
}

/// <summary>Địa chỉ kho gửi (SRS §6.4 + <c>SchemaVersion</c> — §3.8, SRS-delta S12).</summary>
public class ShippingHubFromAddressOptions
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;

    /// <summary>Phiên bản danh mục hành chính của mã bên dưới — BẮT BUỘC; thiếu ⇒ <c>Configuration</c> + <c>0101</c>.</summary>
    public int? SchemaVersion { get; set; }

    public string ProvinceCode { get; set; } = string.Empty;
    public string DistrictCode { get; set; } = string.Empty;
    public string WardCode { get; set; } = string.Empty;
}

using System.Globalization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub.Carriers.Cod;

/// <summary>5 Setting <c>ShippingHub.Cod.*</c> theo tenant đã parse; <c>null</c> = chưa đặt.</summary>
public sealed record CodSettings(
    long? ApprovalThresholdMinorUnits,
    int? MaxAdjustmentsPerShipmentPerDay,
    bool RequireDistinctApprover,
    int? OtpTtlSeconds,
    int? OtpMaxAttempts);

/// <summary>Hãng đã đủ điều kiện đổi COD: client, có cần OTP không, trần COD của hãng (đồng), và Setting của tenant. <c>RequiresOtp = true</c> ⇒ hai Setting OTP chắc chắn có giá trị.</summary>
public sealed record CodProviderContext(ICodProviderClient Client, bool RequiresOtp, long MaxCodAmountMinorUnits, CodSettings Settings);

/// <summary>
/// MỘT chỗ kiểm "hãng đã cấu hình đủ để đổi COD" (<c>SHP-003-arch</c> §3.4, §5.1 bước 3). Thiếu hoặc sai bất kỳ điều kiện nào ⇒ NÉM <c>0101</c> trước mọi lời gọi hãng (BR-02);
/// không thay giá trị thiếu bằng mặc định. Tên khoá thiếu nằm ở <c>Data["missing"]</c>, không kèm giá trị cấu hình.
/// </summary>
public class CodProviderGate : ITransientDependency
{
    private readonly ICodProviderClientFactory _clients;
    private readonly IOptionsMonitor<ShippingHubOptions> _options;
    private readonly ISettingProvider _settings;

    public CodProviderGate(ICodProviderClientFactory clients, IOptionsMonitor<ShippingHubOptions> options, ISettingProvider settings)
    {
        _clients = clients;
        _options = options;
        _settings = settings;
    }

    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0101</c>.</exception>
    public async Task<CodProviderContext> EnsureReadyAsync(string providerCode)
    {
        var client = _clients.TryGet(providerCode) ?? throw NotConfigured(providerCode, nameof(ICodProviderClient));

        var cod = _options.CurrentValue.GetProvider(providerCode)?.Cod;
        if (cod is not { Enabled: true })
            throw NotConfigured(providerCode, "Cod.Enabled");
        // Cấu hình và client phải nói cùng một điều: lệch nhau mà đi tiếp thì có thể bỏ qua bước OTP.
        if (cod.RequiresOtpToChangeCod is not { } requiresOtp || client.RequiresOtpToChangeCod != requiresOtp)
            throw NotConfigured(providerCode, "Cod.RequiresOtpToChangeCod");
        // Trần cũng vậy: thiếu một bên hoặc hai bên khác số ⇒ dừng. So với số nguyên của client nên trần có phần lẻ luôn bị coi là sai cấu hình.
        if (cod.MaxCodAmount is not { } maxCod || client.MaxCodAmountMinorUnits is not (>= 0 and var maxMinorUnits) || maxCod.CompareTo(maxMinorUnits) != 0)
            throw NotConfigured(providerCode, "Cod.MaxCodAmount");
        if (string.IsNullOrWhiteSpace(cod.CodChangeApiPath))
            throw NotConfigured(providerCode, "Cod.CodChangeApiPath");
        if (string.IsNullOrWhiteSpace(cod.CodReadApiPath))
            throw NotConfigured(providerCode, "Cod.CodReadApiPath");
        if (client.SupportsReadBackCod != true)
            throw NotConfigured(providerCode, nameof(ICodProviderClient.SupportsReadBackCod));

        var settings = await ReadSettingsAsync(providerCode);
        if (requiresOtp && settings.OtpTtlSeconds is null)
            throw NotConfigured(providerCode, ShippingHubSettingNames.CodOtpTtlSeconds);
        if (requiresOtp && settings.OtpMaxAttempts is null)
            throw NotConfigured(providerCode, ShippingHubSettingNames.CodOtpMaxAttempts);

        return new CodProviderContext(client, requiresOtp, maxMinorUnits, settings);
    }

    private async Task<CodSettings> ReadSettingsAsync(string providerCode)
        => new(
            await ReadIntegerAsync<long>(providerCode, ShippingHubSettingNames.CodApprovalThresholdAmount, min: 0),
            await ReadIntegerAsync<int>(providerCode, ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay, min: 0),
            await ReadFlagAsync(providerCode, ShippingHubSettingNames.CodRequireDistinctApprover),
            await ReadIntegerAsync<int>(providerCode, ShippingHubSettingNames.CodOtpTtlSeconds, min: 1),
            await ReadIntegerAsync<int>(providerCode, ShippingHubSettingNames.CodOtpMaxAttempts, min: 1));

    /// <summary>
    /// Trống ⇒ <c>null</c>; có giá trị mà không phải số nguyên ≥ <paramref name="min"/> ⇒ <c>0101</c>. Chỉ nhận chữ số liền nhau: <c>2.000</c>/<c>2,000</c> bị từ chối
    /// thay vì đoán dấu phân cách (đoán sai thì ngưỡng tiền lệch 1000 lần).
    /// </summary>
    private async Task<T?> ReadIntegerAsync<T>(string providerCode, string name, T min) where T : struct, System.Numerics.IBinaryInteger<T>
    {
        var raw = await _settings.GetOrNullAsync(name);
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        return T.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= min
            ? value
            : throw NotConfigured(providerCode, name);
    }

    private async Task<bool> ReadFlagAsync(string providerCode, string name)
    {
        var raw = await _settings.GetOrNullAsync(name);
        if (string.IsNullOrWhiteSpace(raw))
            return false; // chưa đặt = tắt, đúng mặc định đã chốt (D-601)

        return bool.TryParse(raw, out var value) ? value : throw NotConfigured(providerCode, name);
    }

    internal static BusinessException NotConfigured(string providerCode, string missing)
        => new BusinessException(ShippingHubErrorCodes.CarrierNotConfigured).WithData("provider", providerCode).WithData("missing", missing);
}

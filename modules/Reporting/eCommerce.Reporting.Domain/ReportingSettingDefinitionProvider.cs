using System.Globalization;
using Volo.Abp.Settings;

namespace eCommerce.Reporting;

/// <summary>Tên, mặc định và cách đọc các Setting của miền báo cáo (`REP-002` §4.2).</summary>
public static class ReportingSettingNames
{
    /// <summary>Số ngày gần nhất (tính cả hôm nay) mà mỗi lượt tổng hợp tự động đọc lại (`D-686`).</summary>
    public const string LookbackNgay = "Reporting.LookbackNgay";

    public const int LookbackNgayMacDinh = 3;

    /// <summary>
    /// Trống, không phải số nguyên, &lt; 1 hoặc quá trần một lượt ⇒ mặc định. Quá trần mà dùng nguyên thì mọi lượt tự động ném
    /// `Reports:0003`, báo cáo đứng im vì một ô cấu hình sai.
    /// </summary>
    public static int DocLookbackNgay(string? giaTri)
        => int.TryParse(giaTri, NumberStyles.Integer, CultureInfo.InvariantCulture, out var soNgay)
           && soNgay is >= 1 and <= KhoangTongHop.SoNgayToiDa
            ? soNgay
            : LookbackNgayMacDinh;
}

/// <summary>
/// Khai Setting của `Reporting`. ABP tự đăng ký mọi <see cref="SettingDefinitionProvider"/>; bảng `AbpSettings` đã có nên không cần
/// migration. Phạm vi loại trừ người dùng: số ngày đọc lại là chính sách của tenant.
/// </summary>
public class ReportingSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
        => context.Add(
            new SettingDefinition(
                    ReportingSettingNames.LookbackNgay,
                    ReportingSettingNames.LookbackNgayMacDinh.ToString(CultureInfo.InvariantCulture))
                .WithProviders(
                    DefaultValueSettingValueProvider.ProviderName,
                    ConfigurationSettingValueProvider.ProviderName,
                    GlobalSettingValueProvider.ProviderName,
                    TenantSettingValueProvider.ProviderName));
}

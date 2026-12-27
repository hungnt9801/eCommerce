using System.Globalization;
using Volo.Abp.Settings;

namespace eCommerce.Reporting;

/// <summary>Tên, mặc định và cách đọc các Setting của miền báo cáo (`REP-002` §4.2).</summary>
public static class ReportingSettingNames
{
    /// <summary>Số ngày gần nhất (tính cả hôm nay) mà mỗi lượt tổng hợp tự động đọc lại (`D-686`).</summary>
    public const string LookbackNgay = "Reporting.LookbackNgay";

    public const int LookbackNgayMacDinh = 3;

    /// <summary>Nhịp của job tổng hợp, tính bằng phút (`D-172`, `D-686`). Một timer cho mọi tenant ⇒ chỉ đặt ở phạm vi toàn hệ thống.</summary>
    public const string NhipJobPhut = "Reporting.NhipJobPhut";

    public const int NhipJobPhutMacDinh = 5;

    /// <summary>Trần của <see cref="NhipJobPhut"/> (một ngày). Số lớn hơn nhiều làm tràn `Timer.Period` (mili giây, `int`).</summary>
    public const int NhipJobPhutToiDa = 1440;

    /// <summary>Số liệu quá số giây này kể từ lượt tổng hợp gần nhất thì báo cáo mang `IsStale` (`D-686`).</summary>
    public const string StaleSeconds = "Reporting.StaleSeconds";

    public const int StaleSecondsMacDinh = 900;

    /// <summary>
    /// Trống, không phải số nguyên, &lt; 1 hoặc quá trần một lượt ⇒ mặc định. Quá trần mà dùng nguyên thì mọi lượt tự động ném
    /// `Reports:0003`, báo cáo đứng im vì một ô cấu hình sai.
    /// </summary>
    public static int DocLookbackNgay(string? giaTri)
        => int.TryParse(giaTri, NumberStyles.Integer, CultureInfo.InvariantCulture, out var soNgay)
           && soNgay is >= 1 and <= KhoangTongHop.SoNgayToiDa
            ? soNgay
            : LookbackNgayMacDinh;

    /// <summary>Trống, không phải số nguyên, &lt; 1 hoặc quá <see cref="NhipJobPhutToiDa"/> ⇒ mặc định.</summary>
    public static int DocNhipJobPhut(string? giaTri)
        => int.TryParse(giaTri, NumberStyles.Integer, CultureInfo.InvariantCulture, out var soPhut)
           && soPhut is >= 1 and <= NhipJobPhutToiDa
            ? soPhut
            : NhipJobPhutMacDinh;

    /// <summary>Trống, không phải số nguyên hoặc &lt; 1 ⇒ mặc định: cấu hình sai không được tắt cảnh báo số cũ.</summary>
    public static int DocStaleSeconds(string? giaTri)
        => int.TryParse(giaTri, NumberStyles.Integer, CultureInfo.InvariantCulture, out var soGiay) && soGiay >= 1
            ? soGiay
            : StaleSecondsMacDinh;
}

/// <summary>
/// Khai Setting của `Reporting`. ABP tự đăng ký mọi <see cref="SettingDefinitionProvider"/>; bảng `AbpSettings` đã có nên không cần
/// migration. Phạm vi loại trừ người dùng: đây là chính sách của tenant, riêng nhịp job là của cả hệ thống (không có phạm vi tenant).
/// </summary>
public class ReportingSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var toanHeThong = new[]
        {
            DefaultValueSettingValueProvider.ProviderName,
            ConfigurationSettingValueProvider.ProviderName,
            GlobalSettingValueProvider.ProviderName
        };

        string[] theoTenant = [.. toanHeThong, TenantSettingValueProvider.ProviderName];

        context.Add(
            Dinh(ReportingSettingNames.LookbackNgay, ReportingSettingNames.LookbackNgayMacDinh, theoTenant),
            Dinh(ReportingSettingNames.StaleSeconds, ReportingSettingNames.StaleSecondsMacDinh, theoTenant),
            Dinh(ReportingSettingNames.NhipJobPhut, ReportingSettingNames.NhipJobPhutMacDinh, toanHeThong));
    }

    private static SettingDefinition Dinh(string ten, int macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh.ToString(CultureInfo.InvariantCulture)).WithProviders(phamVi);
}

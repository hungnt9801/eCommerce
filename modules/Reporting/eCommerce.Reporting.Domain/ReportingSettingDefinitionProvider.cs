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

    /// <summary>Ba ngưỡng ngày tồn của phân loại luân chuyển (`rep-003` §9, `REP-003-arch` §8).</summary>
    public const string MovementClassThresholds = "Reporting.MovementClassThresholds";

    public const string MovementClassThresholdsMacDinh = "30,90,180";

    /// <summary>
    /// Số tháng giữ chi tiết ngày của read-model `REP-003` (`D-182`). `0` = TẮT, giữ vô hạn.
    /// </summary>
    public const string DetailRetentionMonths = "Reporting.DetailRetentionMonths";

    public const int DetailRetentionMonthsMacDinh = 0;

    /// <summary>
    /// Chưa đặt (`null`) ⇒ mặc định `0`. Âm hoặc không đọc được ⇒ NÉM (`D-182`): không đoán một số cho việc xoá dữ liệu.
    /// </summary>
    public static int DocThangLuuChiTiet(string? giaTri)
    {
        if (giaTri is null)
        {
            return DetailRetentionMonthsMacDinh;
        }

        if (int.TryParse(giaTri, NumberStyles.Integer, CultureInfo.InvariantCulture, out var soThang) && soThang >= 0)
        {
            return soThang;
        }

        throw new InvalidOperationException(
            $"Setting {DetailRetentionMonths} = '{giaTri}' không hợp lệ: phải là số nguyên từ 0 trở lên.");
    }

    /// <summary>Công tắc làn trong ngày của hiệu suất kênh (`D-178`, `REP-003-arch` §5.5).</summary>
    public const string KenhTrongNgay = "Reporting.KenhTrongNgay";

    /// <summary>Nhịp job từ mức này trở lên thì không còn gọi là "trong ngày": làn kênh chạy cùng làn đêm.</summary>
    public const int NhipToiDaCuaLanTrongNgayPhut = 15;

    /// <summary>Làn kênh chạy trong ngày ⇔ công tắc không tắt (sai giá trị ⇒ bật) VÀ nhịp job dưới trần.</summary>
    public static bool DocKenhTrongNgay(string? congTac, string? nhipJobPhut)
        => !(bool.TryParse(congTac, out var bat) && !bat) && DocNhipJobPhut(nhipJobPhut) < NhipToiDaCuaLanTrongNgayPhut;

    /// <summary>
    /// Ba số nguyên dương tăng dần, cách nhau bằng dấu phẩy. Sai ⇒ mặc định và <paramref name="sai"/> bật để bên gọi log
    /// `Warning`. Chưa đặt (`null`) ⇒ mặc định, không coi là sai.
    /// </summary>
    public static NguongLuanChuyen DocNguongLuanChuyen(string? giaTri, out bool sai)
    {
        sai = false;

        if (giaTri is null)
        {
            return NguongLuanChuyen.MacDinh;
        }

        var phan = giaTri.Split(',', StringSplitOptions.TrimEntries);
        var so = new int[3];

        if (phan.Length == 3
            && phan.Select((x, i) => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out so[i])).All(x => x)
            && so[0] > 0 && so[1] > so[0] && so[2] > so[1])
        {
            return new NguongLuanChuyen(so[0], so[1], so[2]);
        }

        sai = true;
        return NguongLuanChuyen.MacDinh;
    }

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
            Dinh(ReportingSettingNames.NhipJobPhut, ReportingSettingNames.NhipJobPhutMacDinh, toanHeThong),
            Dinh(ReportingSettingNames.DetailRetentionMonths, ReportingSettingNames.DetailRetentionMonthsMacDinh, theoTenant),
            new SettingDefinition(ReportingSettingNames.KenhTrongNgay, "true").WithProviders(theoTenant),
            new SettingDefinition(
                    ReportingSettingNames.MovementClassThresholds, ReportingSettingNames.MovementClassThresholdsMacDinh)
                .WithProviders(theoTenant));
    }

    private static SettingDefinition Dinh(string ten, int macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh.ToString(CultureInfo.InvariantCulture)).WithProviders(phamVi);
}

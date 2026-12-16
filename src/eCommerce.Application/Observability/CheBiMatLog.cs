using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace eCommerce.Observability;

/// <summary>
/// Che giá trị bí mật trong thông điệp log theo **tên tham số** (`D-439`, `WEB-001` BR-020, §10.4.2).
/// Hàm thuần; danh sách tên là hằng trong mã (không phải Setting/cấu hình — cấu hình sẽ cho phép tắt BR).
///
/// Tầng 1: khoá dạng JSON <c>"tên": giá trị</c> của <c>ChangePasswordToken</c>, <c>NewPassword</c>,
/// <c>password</c> ⇒ thay giá trị bằng <see cref="DauChe"/>.
/// Tầng 2 (fail-closed): sau tầng 1 mà <c>ChangePasswordToken</c>/<c>NewPassword</c> còn xuất hiện ngoài
/// dạng đã che ⇒ thay **cả** thông điệp bằng <see cref="CauCheToanBo"/>.
/// </summary>
public static partial class CheBiMatLog
{
    public const string DauChe = "[DA-CHE]";
    public const string TienToCheToanBo = "[CHE-TOAN-BO]";

    private const string TenToken = "ChangePasswordToken";
    private const string TenMatKhauMoi = "NewPassword";

    // Cả ba tên nhạy cảm đều chứa từ này ⇒ thông điệp không có nó thì không phải làm gì thêm.
    private const string TuSoLoai = "password";

    private const int HanKhopMs = 1000;

    // Chỉ khớp khi sau giá trị là dấu kết thúc phần tử JSON; giá trị bị cắt/ghép tay ⇒ rơi xuống tầng 2.
    [GeneratedRegex(
        """(?<khoa>"(?:ChangePasswordToken|NewPassword|password)"\s*:\s*)(?:"[^"\\]*(?:\\.[^"\\]*)*"|null|true|false|-?\d+(?:\.\d+)?)(?=\s*(?:[,}\]]|$))""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        HanKhopMs)]
    private static partial Regex MauKhoaGiaTri();

    [GeneratedRegex(
        @"""(?:ChangePasswordToken|NewPassword)""\s*:\s*""\[DA-CHE\]""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        HanKhopMs)]
    private static partial Regex MauDaChe();

    /// <summary>Tên bắt buộc che ở cả hai tầng (không gồm <c>password</c> — nó chỉ che ở dạng khoá).</summary>
    public static bool LaTenBatBuocChe(string? ten) =>
        string.Equals(ten, TenToken, StringComparison.OrdinalIgnoreCase)
        || string.Equals(ten, TenMatKhauMoi, StringComparison.OrdinalIgnoreCase);

    /// <summary>Câu cố định thay cả thông điệp (tầng 2): chỉ nêu category và EventId, không kèm giá trị.</summary>
    public static string CauCheToanBo(string categoryName, EventId eventId) =>
        $"{TienToCheToanBo} Thong diep co tham so nhay cam o dang chua biet, da bo noi dung. " +
        $"category={categoryName} eventId={eventId.Id}";

    /// <summary>Trả **đúng** chuỗi đầu vào khi không có gì phải che; ngược lại trả bản đã che.</summary>
    public static string Che(string thongDiep, string categoryName, EventId eventId)
    {
        if (!thongDiep.Contains(TuSoLoai, StringComparison.OrdinalIgnoreCase))
        {
            return thongDiep;
        }

        var daChe = MauKhoaGiaTri().Replace(thongDiep, "${khoa}\"" + DauChe + "\"");
        var conLai = MauDaChe().Replace(daChe, string.Empty);

        if (conLai.Contains(TenToken, StringComparison.OrdinalIgnoreCase)
            || conLai.Contains(TenMatKhauMoi, StringComparison.OrdinalIgnoreCase))
        {
            return CauCheToanBo(categoryName, eventId);
        }

        return string.Equals(daChe, thongDiep, StringComparison.Ordinal) ? thongDiep : daChe;
    }
}

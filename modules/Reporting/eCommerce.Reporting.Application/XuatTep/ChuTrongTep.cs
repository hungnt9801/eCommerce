using System.Globalization;

namespace eCommerce.Reporting;

/// <summary>Chữ dùng chung của hai tệp xuất `REP-003`; nhãn theo `REP-003` §10.</summary>
internal static class ChuTrongTep
{
    /// <summary>Ô số chưa biết: chữ, không để trống và không ghi `0` (`REP-003` §6.2).</summary>
    public const string ChuaBiet = "—";

    public const string CotRunId = "Mã lượt tổng hợp (RunId)";

    public const string KyChotTruocLaiGop =
        "Kỳ đã chốt trước khi có lãi gộp — không có số lãi gộp. Mở lại kỳ để tổng hợp lại sẽ tính lại cả doanh thu kỳ.";

    public const string PhiChuaTongHop = "Cần tổng hợp lại khoảng này";

    public const string KyChotTruocBaoCao = "Kỳ đã chốt trước khi có báo cáo này";

    public const string TongThieuNgayChot =
        "Tổng chỉ gồm các ngày có số; có ngày thuộc kỳ đã chốt chưa có báo cáo kênh";

    public const string ConLech = "Ngày có lệch với dữ liệu gốc đang mở — số có thể sai, xem Vận hành";

    public static object So(decimal? so) => so is { } v ? v : ChuaBiet;

    public static object So(int? so) => so is { } v ? v : ChuaBiet;

    public static string Ngay(DateOnly ngay) => ngay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static IReadOnlyList<object?> Dong(params object?[] o) => o;
}

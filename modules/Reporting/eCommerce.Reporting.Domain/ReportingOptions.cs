namespace eCommerce.Reporting;

/// <summary>
/// **CẤU HÌNH CỦA MIỀN BÁO CÁO** (`WP-08`) — đọc từ section `Reporting` trong `appsettings.json`.
/// 📌 Mọi giá trị có **mặc định đúng** để chạy được mà không cần cấu hình; cấu hình chỉ để đổi hành vi
/// (múi giờ, ngưỡng "sắp hết"). Nhịp job là Setting `Reporting.NhipJobPhut`.
/// 📌 Nằm ở tầng Domain vì cả Application lẫn EntityFrameworkCore (`CongKyChot`) đều đọc.
/// </summary>
public class ReportingOptions
{
    public const int ChoKhoaGhiMacDinhGiay = 30;

    public const int ChoKhoaChotMacDinhGiay = 2;

    /// <summary>
    /// Giờ lệch của **ngày kinh doanh** so với UTC. Mặc định **7** (Việt Nam — không có DST).
    /// 🚨 Đổi giá trị này sau khi đã có dữ liệu sẽ làm **ngày đã tổng hợp** và **ngày kinh doanh mới** lệch
    /// nhau ⇒ phải chạy lại (backfill) khoảng bị ảnh hưởng.
    /// </summary>
    public int GioLechUtc { get; set; } = NgayKinhDoanh.GioLechMacDinh;

    /// <summary>Ngưỡng "sắp hết" theo **khả dụng** (mặc định 5) — dùng cho Dashboard + báo cáo tồn kho.</summary>
    public decimal NguongSapHet { get; set; } = 5m;

    /// <summary>Số mặt hàng sắp hết trả về tối đa (chống trả cả nghìn dòng làm nặng trang).</summary>
    public int SoMatHangSapHetToiDa { get; set; } = 20;

    /// <summary>Lượt ghi `Rpt*` chờ khoá giao dịch tối đa bao nhiêu giây (`REP-002-arch` §4.2). `&lt;= 0` ⇒ mặc định.</summary>
    public int ChoKhoaGhiGiay { get; set; } = ChoKhoaGhiMacDinhGiay;

    /// <summary>Chốt/mở kỳ và đối chiếu chờ khoá giao dịch tối đa bao nhiêu giây; hết hạn ⇒ `409`. `&lt;= 0` ⇒ mặc định.</summary>
    public int ChoKhoaChotGiay { get; set; } = ChoKhoaChotMacDinhGiay;

    /// <summary>
    /// Nguồn `DonHang` ghi doanh thu theo mốc giao đã đối soát (`true`) hay theo ngày tạo đơn (`false`), chung cho mọi tenant (`D-700`).
    /// Không cấu hình ⇒ **bật**, nên môi trường chưa được bật phải ghi rõ `false`. Tắt ⇒ không chốt kỳ được (`Reports:0021`).
    /// Đổi giá trị xong phải rebuild `DoanhThu` khoảng mở.
    /// </summary>
    public bool DonHangTheoMocGiao { get; set; } = true;

    /// <summary>
    /// Công tắc lùi của cả `REP-003`, cấu hình host (`REP-003-arch` §10). Tắt ⇒ rebuild phép chiếu `REP-003` nhận `Reports:0013`
    /// và lượt đã xếp hàng không chạy; dữ liệu đã ghi để nguyên. Không chi phối bước dọn lượt chết.
    /// </summary>
    public bool BaoCaoTonKhoKenh { get; set; } = true;

    /// <summary>
    /// Job dọn chi tiết ngày chỉ ĐẾM (`D-182` (4)). Mặc định `true`: đặt Setting `Reporting.DetailRetentionMonths` thôi chưa
    /// xoá gì, phải tắt thêm khoá này.
    /// </summary>
    public bool DonChiTietChiDem { get; set; } = true;
}

namespace eCommerce.Reporting;

/// <summary>Hằng dùng chung của miền báo cáo.</summary>
public static class ReportingConsts
{
    /// <summary>Kiểu nội dung của hai tệp xuất `REP-003`.</summary>
    public const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// **ĐỊNH NGHĨA TIỀN của báo cáo** — phần chung; câu đầy đủ mà mọi DTO doanh thu trả về và UI in thẳng là <see cref="DinhNghiaTien"/>.
    ///
    /// 🔑 VÌ SAO LÀ HẰNG Ở SERVER (không viết lại ở FE): báo cáo có ba nơi hiển thị (API, Dashboard, màn
    /// doanh thu). Nếu mỗi nơi tự viết một câu, sớm muộn chúng nói **ba định nghĩa khác nhau** — và người
    /// dùng sẽ tin con số nào tuỳ màn hình họ mở (`D-45` đã trả giá đúng kiểu này: hai công thức, lệch 3.000).
    /// </summary>
    public const string DinhNghiaDoanhThu =
        "Doanh thu = Σ thành tiền dòng (CHƯA gồm VAT) − chiết khấu chứng từ. " +
        "CHƯA trừ hàng trả lại; hoá đơn đã huỷ và đơn đã huỷ KHÔNG được tính.";

    /// <summary>Câu nối khi nguồn `DonHang` theo mốc giao (`D-708`).</summary>
    public const string DinhNghiaDonHangTheoNgayGiao =
        "Đơn hàng tính theo ngày giao, chỉ gồm đơn có vận đơn đã được đối soát xác nhận giao thành công; " +
        "ngày giao thuộc kỳ đã chốt thì tính vào ngày xác nhận. Kỳ đã chốt giữ nguyên số và cách tính lúc chốt.";

    /// <summary>Câu nối khi nguồn `DonHang` theo ngày tạo đơn (`D-708`).</summary>
    public const string DinhNghiaDonHangTheoNgayTao =
        "Đơn hàng tính theo ngày tạo đơn, gồm cả đơn chưa giao. Kỳ đã chốt giữ nguyên số và cách tính lúc chốt; " +
        "đơn tạo trong kỳ đã chốt mà đã tính vào kỳ sau thì giữ ở kỳ sau.";

    /// <summary>Câu `DinhNghiaTien` của mọi DTO doanh thu. Nói sai cách tính đang chạy là người đọc hiểu sai con số.</summary>
    /// <param name="donHangTheoMocGiao">Giá trị `Reporting:DonHangTheoMocGiao` đang có hiệu lực.</param>
    public static string DinhNghiaTien(bool donHangTheoMocGiao)
        => $"{DinhNghiaDoanhThu} {(donHangTheoMocGiao ? DinhNghiaDonHangTheoNgayGiao : DinhNghiaDonHangTheoNgayTao)}";
}

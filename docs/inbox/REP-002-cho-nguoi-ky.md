# `REP-002` — bốn câu chờ người và kế toán (hàng `W32-n`)

Ngày 26/12/2026, phiên N311, `WP-32`. Tài liệu: [`rep-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.12 (gọi là SRS).
Bốn câu này đổi nghĩa doanh thu hoặc phạm vi đã ký ngày 22/12, nên SRS **chưa** sửa theo khuyến nghị. Trả lời bằng chữ cái là đủ.

| Câu | Hỏi | Khuyến nghị | Cần trước |
|---|---|---|---|
| 1 | Có đòi trạng thái giao hàng trên đơn là "đã giao" không? | (a) không đòi | lát 2d1, 2d2 |
| 2 | Đơn không có vận đơn (lấy tại quầy, tự giao) tính doanh thu thế nào? | (a) chưa tính, có đếm và báo | bật ở production |
| 3 | Có dựng bảng lãi gộp theo kỳ ở `WP-32` không? | (a) hoãn | lát 2f |
| 4 | Production bật cách tính doanh thu mới lúc nào? | (b) có cờ, tắt tới khi nối hãng đầu tiên | lát 2d2 |

Các lát 2a, 2b, 2c, 2c2, 2e, 2g không chờ câu nào ở đây (nhưng cả `W32-2` chờ chữ ký `SHP-002`).

## 1. Điều kiện "đã giao" trên đơn — `D-684` (`REP-002-AQ2`)

- **Chữ hiện tại** (§4.2, BR-REP-002-017): "chỉ ghi doanh thu khi `FulfillmentStatus = Delivered` **và** đối soát vận đơn đã xác nhận (`Source = Reconciliation`, `ConfirmedAtUtc <> null`)".
- **Sẽ thay bằng, nếu chọn (a):** "chỉ ghi doanh thu khi vận đơn của đơn đã `Delivered` và được đối soát xác nhận (`Source = Reconciliation`, `ConfirmedAtUtc <> null`), và đơn chưa huỷ. Mỗi lượt log một `Warning` ghi số đơn đã vào doanh thu mà trạng thái giao hàng trên đơn chưa là `Delivered`."
- **Vì sao:** trạng thái trên đơn hôm nay chỉ đổi khi nhân viên bấm tay; hãng báo đã giao không tự đổi nó.
- **Nếu giữ chữ cũ (b):** nhân viên quên bấm thì doanh thu không vào báo cáo và không có lỗi nào báo; bấm muộn thì vào muộn, có thể sau khi chốt kỳ. Phải thiết kế thêm phần đọc lịch sử trạng thái đơn.
- **Lát bị chặn:** 2d1, 2d2.

## 2. Đơn không có vận đơn — `D-685` (`REP-002-AQ3`)

- **Chữ hiện tại:** SRS không nói riêng nhóm này. Theo BR-017, không có vận đơn đã đối soát thì không có doanh thu. Báo cáo đang chạy hôm nay **có** tính nhóm này (mọi đơn chưa huỷ, theo ngày tạo).
- **Sẽ thêm vào BR-017, nếu chọn (a):** "Đơn không có vận đơn: `WP-32` **không** ghi doanh thu. Mỗi lượt log một `Warning` ghi số đơn chưa huỷ, đã `Delivered`, không có vận đơn được xác nhận trong khoảng đọc lại. Mốc ghi nhận của nhóm này do kế toán chọn trước khi bật nguồn mới ở production."
- **Hệ quả của (a):** doanh thu nhóm này biến mất khỏi báo cáo từ lúc bật nguồn mới, cho tới khi kế toán chọn mốc.
- **Nếu chọn (b)** ghi theo ngày nhân viên chuyển đơn sang "đã giao": sửa BR-017, thêm một lát sau 2d2, và cần luật riêng cho đơn bấm muộn sau khi chốt kỳ.
- **Lát bị chặn:** không lát nào của `W32-2`; chặn việc bật ở production (câu 4) và release.

## 3. Bảng lãi gộp theo kỳ `RptGrossMarginSnapshot` — `D-687` (`REP-002-AQ5`)

- **Chữ hiện tại:** §5.2.4 định nghĩa bảng ở trạng thái kế hoạch `WP-32`; §14.3 đòi chạy thử ràng buộc `EXCLUDE` của bảng trước khi tạo migration.
- **Sẽ thay bằng, nếu chọn (a):** §5.2.4 thêm "**Hoãn khỏi `WP-32`** tới khi có bên đọc; `W33-1` và `W34-1` kiểm lại nhu cầu. Lãi gộp tính lúc đọc từ `RptFactSalesLines`." Các ca TC-22, 37, 56–62, 64, 65 và phần TC-46 nói về bảng này chuyển sang WP dựng bảng.
- **Vì sao:** không màn hình hay API nào đọc bảng; dữ liệu của kỳ đã chốt không đổi nên tính lại ra cùng số.
- **Nếu giữ bảng (b):** thêm khoảng 450 dòng và một migration; phải bổ sung ai ghi, ghi lúc nào, và sửa ràng buộc `EXCLUDE` đang thiếu hai vế (`REP-002-arch` §7.3). Số hiển thị không khác (a).
- **Lát bị chặn:** chỉ 2f.

## 4. Bật nguồn doanh thu mới ở production — `D-690` (`REP-002-AQ8`)

- **Chữ hiện tại:** SRS không có cờ; §11 viết rằng triển khai xong là tính theo ngày giao, dữ liệu cũ được tính lại trong lượt.
- **Thực tế:** chưa hãng vận chuyển nào có phần đọc trạng thái thật, nên chưa vận đơn nào được đối soát xác nhận.
- **Sẽ thêm vào §11, nếu chọn (b):** "Cờ triển khai `Reporting:DonHangTheoMocGiao`, cho toàn hệ thống, không theo tenant. Không cấu hình ⇒ **bật**. Production ghi rõ giá trị **tắt** cho tới khi nối hãng đầu tiên. Cờ tắt ⇒ câu `DinhNghiaTien` in trên báo cáo nói đơn hàng tính theo ngày tạo, gồm cả đơn chưa giao, và **không chốt kỳ**. Bật cờ kèm một lượt rebuild `DoanhThu` cho khoảng mở, sau khi câu 2 đã có trả lời. Gỡ cờ khi production chạy ổn định."
- **Điểm cần kế toán đồng ý:** không chốt kỳ ở production trong lúc cờ tắt. Chốt lúc đó sẽ khoá luôn doanh thu của đơn chưa giao, và bật cờ sau cũng không sửa được nếu không mở lại kỳ.
- **Nếu chọn (a)** bật ngay, không cờ: doanh thu đơn hàng ở production bằng 0 cho tới khi nối hãng; bán lẻ không đổi.
- **Nếu hoãn** phát hành cả chuỗi `gd3-3` tới khi nối hãng: không cần cờ, nhưng các WP khác phải chờ theo.
- **Lát bị chặn:** 2d2.

## Ký cùng lượt

SRS v0.12 có ba chỗ đổi nội dung đã ký và năm chỗ bổ sung, liệt kê ở §15.3 dòng v0.12 (`D-683`, `D-686`, `D-688`, `D-689`, `D-572` (3)). `SHP-002` v0.4.20 ký cùng lượt.
Sau khi có trả lời: BA chép đúng chữ "sẽ thay" vào SRS, DOCREV kiểm phần đổi.

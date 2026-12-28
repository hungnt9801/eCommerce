# `REP-002` — việc của người và kế toán ở `W32-n`

Ngày 26/12/2026, phiên N311, `WP-32`. SRS trong tệp này = [`rep-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.15.
Chưa xong việc 1–4 dưới đây thì `W32-2` không bắt đầu.

## Việc phải làm

1. Ký lại [`SHP-002`](../features/shipping/shp-002-webhook-trang-thai-van-don.md) v0.4.23 (`D-610`).
2. Ký G2 bản thiết kế [`REP-002-arch`](../features/reporting/REP-002-arch.md), theo cách `D-631` đã áp cho mã đỏ cứng.
3. Ký SRS v0.15. Phần khác bản đã ký 22/12: §15.3, dòng v0.12 đến v0.15.
4. Ký [`REP-001`](../features/reporting/rep-001-read-model-job-tong-hop.md) v0.7. Phần khác bản đã ký 06/12: §15.4, dòng v0.5, v0.6, v0.7. v0.5 và v0.6 (cổng đọc cho `ACC-001`, bảng doanh thu cấp chứng từ của `WP-34`) hẹn ký ở đợt 22/12 nhưng biên bản đó không có dòng `REP-001`. v0.7 thêm hai câu vào BR-012: lệch thấy lúc chốt kỳ phải được đếm trước khi chốt (`D-695`); dòng lệch tự đóng khi đối chiếu lại khớp (`D-696`).
5. Trả lời sáu câu dưới đây, ghi bằng chữ cái là đủ.

Ghi vào biên bản mới `docs/bien-ban-duyet-gd3-3-<ngày>.md`: bảng có cột `MÃ` · `Kết luận` · `Người ký`, kèm SHA của bản được ký, và câu trả lời cho từng `D-xx`.

| Câu | Dòng | Hỏi | Khuyến nghị | Cần trước |
|---|---|---|---|---|
| 1 | `D-684` | Có đòi trạng thái giao hàng trên đơn là "đã giao" không? | (a) không đòi | lát 2d1, 2d2 |
| 2 | `D-685` | Đơn không có vận đơn (lấy tại quầy, tự giao) tính doanh thu thế nào? | (a) chưa tính, có đếm và báo | bật ở production và release |
| 3 | `D-687` | Có dựng bảng lãi gộp theo kỳ ở `WP-32` không? | (a) hoãn | lát 2f |
| 4 | `D-690`, `D-694` | Production bật cách tính doanh thu mới lúc nào? | (b) có cờ, tắt tới khi một đơn thật đi hết đường | lát 2d2 |
| 5 | `D-693` | Có phát hành lãi gộp khi đơn chưa có số phí không? | (A) có, kèm cảnh báo | release |
| 6 | `D-694` | Có mở một WP nối "đơn → vận đơn" ở GĐ3 không? | (a) có | bật ở production |

Các lát 2a, 2b, 2b2, 2c, 2c2, 2e, 2g không chờ câu nào, chỉ chờ chữ ký ở việc 1–4.

## 1. Điều kiện "đã giao" trên đơn — `D-684`

- **Chữ hiện tại** (§4.2, BR-REP-002-017): "chỉ ghi doanh thu khi `FulfillmentStatus = Delivered` **và** đối soát vận đơn đã xác nhận (`Source = Reconciliation`, `ConfirmedAtUtc <> null`)".
- **Sẽ thay bằng, nếu chọn (a):** "chỉ ghi doanh thu khi vận đơn của đơn đã `Delivered` và được đối soát xác nhận (`Source = Reconciliation`, `ConfirmedAtUtc <> null`), và đơn chưa huỷ. Mỗi lượt log một `Warning` ghi số đơn đã vào doanh thu mà trạng thái giao hàng trên đơn chưa là `Delivered`."
- **Vì sao:** trạng thái trên đơn hôm nay chỉ đổi khi nhân viên bấm tay; hãng báo đã giao không tự đổi nó.
- **Nếu giữ chữ cũ (b):** nhân viên quên bấm thì doanh thu không vào báo cáo và không có lỗi nào báo; bấm muộn thì vào muộn, có thể sau khi chốt kỳ. Phải thiết kế thêm phần đọc lịch sử trạng thái đơn.

## 2. Đơn không có vận đơn — `D-685`

- **Chữ hiện tại:** SRS không nói riêng nhóm này. Theo BR-017, không có vận đơn đã đối soát thì không có doanh thu. Báo cáo đang chạy hôm nay **có** tính nhóm này (mọi đơn chưa huỷ, theo ngày tạo).
- **Sẽ thêm vào BR-017, nếu chọn (a):** "Đơn không có vận đơn: `WP-32` **không** ghi doanh thu. Mỗi lượt log một `Warning` ghi số đơn chưa huỷ, đã `Delivered`, không có vận đơn được xác nhận trong khoảng đọc lại. Mốc ghi nhận của nhóm này do kế toán chọn trước khi bật nguồn mới ở production."
- **Hệ quả của (a):** từ lúc bật nguồn mới, doanh thu nhóm này rời khỏi báo cáo cho tới khi kế toán chọn mốc. Kể cả đơn **cũ** ở kỳ chưa chốt: hôm nay chưa đơn thật nào có vận đơn, nên mọi đơn cũ đều thuộc nhóm này (`D-694`).
- **Nếu chọn (b)** ghi theo ngày nhân viên chuyển đơn sang "đã giao": sửa BR-017, thêm một lát sau 2d2, và cần luật riêng cho đơn bấm muộn sau khi chốt kỳ.

## 3. Bảng lãi gộp theo kỳ `RptGrossMarginSnapshot` — `D-687`

- **Chữ hiện tại:** §5.2.4 định nghĩa bảng ở trạng thái kế hoạch `WP-32`; §14.3 đòi chạy thử ràng buộc `EXCLUDE` của bảng trước khi tạo migration.
- **Sẽ thay bằng, nếu chọn (a):** §5.2.4 thêm "**Hoãn khỏi `WP-32`** tới khi có bên đọc; `W33-1` và `W34-1` kiểm lại nhu cầu. Lãi gộp tính lúc đọc từ `RptFactSalesLines`." Các ca TC-37, 56–62, 64, 65 và phần TC-46 nói về bảng này chuyển sang WP dựng bảng. TC-22: chỉ hoãn phần snapshot kỳ, **giữ** phần kiểm cờ `CostMissing` ở DTO kỳ/điểm trong `WP-32`.
- **Phải đánh dấu hoãn cùng lúc**, nếu không SRS vẫn đòi dựng bảng ở `WP-32`: §0 (dòng "Tầng ngày × SKU + read-model lãi gộp"), §0.1 D4, sơ đồ §4.3, §5.1 (sơ đồ và ghi chú), §6.3 (hàng "Giá vốn đơn vị của kỳ" và chữ "lúc dựng snapshot kỳ"), §8.1 (phần nói về bảng này ở BR-002, BR-004, BR-005, BR-006), §11 (hàng "Migration kế hoạch" và hàng "Ràng buộc `EXCLUDE`"), §14.3 (dòng `EXCLUDE`).
- **Vì sao:** không màn hình hay API nào đọc bảng; dữ liệu của kỳ đã chốt không đổi nên tính lại ra cùng số.
- **Nếu giữ bảng (b):** thêm khoảng 450 dòng và một migration; phải bổ sung ai ghi, ghi lúc nào, và sửa ràng buộc `EXCLUDE` đang thiếu hai vế (`REP-002-arch` §7.3). Số hiển thị không khác (a).

## 4. Bật nguồn doanh thu mới ở production — `D-690`, làm rõ ở `D-694`

- **Chữ hiện tại:** SRS không có cờ; §11 viết rằng triển khai xong là tính theo ngày giao, dữ liệu cũ được tính lại trong lượt.
- **Thực tế:** nối hãng vận chuyển **chưa đủ** để có doanh thu. Chưa đường nào ghi địa chỉ giao, tiền thu hộ (`CodAmount`) và cân nặng (`WeightGram`) cho đơn thật, nên tạo vận đơn bị từ chối lần lượt ở `0107`, `0109`, `0110`. Ngoài ra chưa hãng nào có phần đọc trạng thái thật.
- **Sẽ thêm vào §11, nếu chọn (b):** "Cờ triển khai `Reporting:DonHangTheoMocGiao`, cho toàn hệ thống, không theo tenant. Không cấu hình ⇒ **bật**. Production ghi rõ giá trị **tắt** cho tới khi một đơn do checkout tạo đi hết: tạo vận đơn → đối soát → `Delivered` → vào ô doanh thu đúng ngày giao, không nhập tay trường nào của đơn. Cờ tắt ⇒ câu `DinhNghiaTien` in trên báo cáo nói đơn hàng tính theo ngày tạo, gồm cả đơn chưa giao, và **không chốt kỳ**. Bật cờ kèm một lượt rebuild `DoanhThu` cho khoảng mở, sau khi câu 2 đã có trả lời. Gỡ cờ khi production chạy ổn định."
- **Điểm cần kế toán đồng ý:** không chốt kỳ ở production trong lúc cờ tắt, và thời gian này dài hơn "chờ nối hãng" vì còn phải làm xong câu 6. Chốt lúc đó sẽ khoá luôn doanh thu của đơn chưa giao; bật cờ sau cũng không sửa được nếu không mở lại kỳ.
- **Nếu chọn (a)** bật ngay, không cờ: doanh thu đơn hàng ở production bằng 0 cho tới khi có đơn thật đi hết đường; bán lẻ không đổi.
- **Nếu hoãn** phát hành cả chuỗi `gd3-3` tới lúc đó: không cần cờ, nhưng các WP khác phải chờ theo.

## 5. Phát hành lãi gộp khi đơn chưa có số phí — `D-693`

- **Thực tế:** chưa phần nào của hệ thống ghi phí ship và phí sàn lên đơn thật, nên lãi gộp sau phí đang bằng lãi gộp trước phí. SRS v0.13 đã thêm số đếm và nhãn *"n/m đơn chưa có số phí ship"*, *"n đơn sàn chưa có số phí sàn"* (`D-692`).
- **(A) Phát hành kèm cảnh báo** (khuyến nghị): kế toán chấp nhận đây là "lãi gộp chưa đủ phí". Đường ghi phí ship phải có trước khi nối hãng đầu tiên; phí sàn trước khi nối sàn đầu tiên (GĐ5), không chặn release GĐ3.
- **(B) Không hiện lãi gộp ở production** tới khi đủ phí: không cấp quyền `eCommerce.Reports.GrossMargin` cho vai nào; doanh thu vẫn dùng bình thường.
- **(C) Thiếu phí thì để trống:** phải sửa và ký lại SRS (TC-72, BR-002); mọi kỳ có đơn hàng sẽ trống lãi gộp.

## 6. Mở WP nối "đơn → vận đơn" — `D-694`

- **Việc:** đơn lưu địa chỉ giao; ghi `CodAmount` lúc chốt đơn (trả trước thì ghi `0`); có cân nặng đơn hoặc sản phẩm; chép phí ship từ vận đơn về đơn. Chưa WP nào trong lộ trình nhận.
- **(a) Mở một WP ở GĐ3** (khuyến nghị; chủ `SAL-002`/`SAL-003`, viết SRS trước): người chọn thứ tự trong chuỗi.
- **(b) Chưa mở:** cờ ở câu 4 tắt và production không chốt kỳ cho tới khi có WP này.

Sau khi có trả lời: BA chép đúng chữ "sẽ thay"/"sẽ thêm" vào SRS, DOCREV kiểm phần đổi.

## Bổ sung 28/12/2026 — ký lại `REP-001` v0.9 và phần đổi của `REP-002` v0.21, v0.22, v0.23

Việc 1–5 ở trên đã xong ngày 26/12 ([biên bản](../bien-ban-duyet-gd3-3-wp32-2026-12-26.md), `REP-001` ký ở v0.7). Còn chờ ký phần đổi sau đó: [`REP-001`](../features/reporting/rep-001-read-model-job-tong-hop.md) §15.4, dòng v0.8 và v0.9. Cần trước khi bật cờ `Reporting:DonHangTheoMocGiao` ở production.

- **Điểm cần ký, `D-712`:** không cho chốt kỳ chưa kết thúc. Ngày cuối của kỳ muộn nhất là hôm qua (giờ VN); chọn hôm nay hoặc ngày sau thì phần mềm báo lỗi `Reports:0002`. Vì sao: chốt tới ngày ở tương lai làm báo cáo ngừng cập nhật, chốt tới hôm nay làm mất phần bán còn lại của hôm nay. Kỳ lỡ chốt sai vẫn mở lại được.
- **Đi kèm, `D-705` (v0.8):** phần mềm tự chặn chốt kỳ khi cờ tắt, theo câu 4 đã trả lời.
- **Đi kèm, `D-711`:** lượt tổng hợp tự động đọc lại cả ngày cuối cùng job đã chạy, để job nghỉ dài không làm thiếu doanh thu ngày đó. Quyết định này cũng đổi chữ đã ký ở [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) §4.2 và TC-94 (b), xem §15.3 dòng v0.21.
- **Điểm cần ký, `D-714` (`REP-002` v0.22, §6.1, §10, BR-013):** khi lọc một mã hàng ở báo cáo lãi gộp, tổng của kỳ vẫn là tổng của **mọi** mã hàng; chỉ bảng hàng thu hẹp. Màn hình phải ghi rõ *"tổng của mọi SKU trong kỳ, không riêng SKU đang lọc"*. Nếu yêu cầu bắt buộc có giá vốn thì một mã khác thiếu giá vốn cũng làm báo cáo bị từ chối (`Reports:0018`). Vì sao: chiết khấu và phí không chia theo mã hàng, nên không có tổng đúng cho riêng một mã.
- **Đi kèm, `D-714`:** phản hồi lãi gộp báo được "chưa tổng hợp" thay vì hiện 0, nhưng không lặp lại ngày tổng hợp mới nhất và câu giải thích doanh thu; hai thứ đó lấy từ báo cáo doanh thu trên cùng trang (ngoại lệ mới của BR-013). Tổng lãi gộp vẫn phải khớp 0 đồng với các mã hàng, không nới.
- **Điểm cần ký (kế toán), `D-717` (`REP-002` v0.23, §5.2.2):**
  - **Chữ cũ:** giá vốn duyệt muộn "vẫn vào được khi kỳ còn mở".
  - **Chữ mới:** giá vốn duyệt muộn chỉ vào khi ngày đó được tính lại, tức ngày còn trong khoảng tự đọc lại (mặc định 3 ngày) hoặc có người chạy tính lại khoảng đó. Ngày cũ hơn không tự cập nhật.
  - **Hệ quả:** phần mềm **không** chặn chốt kỳ khi còn dòng thiếu giá vốn; doanh thu vẫn đúng, lãi gộp để trống kèm cờ. Duyệt xong giá vốn của một kỳ thì phải chạy tính lại kỳ đó và xem số dòng còn thiếu, rồi mới chốt. Các bước: [`REP-002-arch`](../features/reporting/REP-002-arch.md) §7.4.
  - **Vì sao không chặn:** tính giá vốn tự động mặc định tắt, nên nơi không dùng giá vốn, hoặc có một mã hàng không bao giờ có giá vốn, sẽ không chốt được kỳ nào.
- **Đi kèm (`REP-002` v0.23, §4.2), chỉ áp khi cờ bật:** khi chạy tính lại một khoảng ngày, phần mềm có thể ghi lại cả ngày giao nằm **ngoài** khoảng đó, nếu trong khoảng có đơn được đối soát mà giao ở ngày khác. Bỏ phần này thì doanh thu của đơn đó có thể không bao giờ vào báo cáo. Ngày thuộc kỳ đã chốt không bị ghi.
- **Đi kèm (`REP-002` v0.23, §10):** khoảng chưa tổng hợp thì màn doanh thu không hiện bảng, biểu đồ để trống, nút xuất CSV bị khoá. Câu hướng dẫn chạy tổng hợp hiện cho **mọi** người xem; chữ cũ là "nếu có quyền". Chạy tổng hợp vẫn cần quyền.

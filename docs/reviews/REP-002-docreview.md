# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.18**, 1322 dòng), `docs/features/reporting/REP-002-arch.md` (**v0.6**, 923 dòng), `docs/features/reporting/rep-001-read-model-job-tong-hop.md` (**v0.8**, 1226 dòng). v0.18 và v0.6 là bản làm việc chưa commit |
| Ngày · vòng | 27/12/2026 · **vòng 11** — kiểm phần đổi SRS v0.16 → v0.18, `rep-001` v0.7 → v0.8, `REP-002-arch` v0.5 → v0.6, trước lát 2d1, 2d2a, 2d2b của WP-32 (`W32-2`, phiên N314) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ diff của ba tệp. SRS nguyên văn: 280–330, 912–935, 1024–1093 (các ca liên quan). Arch nguyên văn: 150–512, 560–764. `rep-001`: 222–245, 1075–1095. `D-697`…`D-706` nguyên văn. Phần không đổi còn lại chỉ `Grep` |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-002` và `rep-001` → ĐẠT cả hai (16/16 heading, mọi BR có test) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` → 215 khối, 0 lỗi |

Kết quả: **0 P1 · 1 P2 · 3 P3**. `rep-001` v0.8 không có phát hiện riêng.

- **2d1:** code được ngay.
- **2d2a, 2d2b:** trả lời #1 trước. Câu trả lời quyết định nhánh "cờ tắt" của `XepDon`, mà 2d2a là lát viết nhánh đó.

## Trả lời các điểm được hỏi

| Điểm | Kết luận |
|---|---|
| Nhánh (i) áp cả khi cờ tắt (câu mở đầu BR-017) | **Đúng, phải giữ.** Sau bật → tắt, đơn tạo ở ngày mở có thể đang có fact ở ngày `DaChot`. Bỏ nhánh (i) thì lượt ghi chèn thêm một bản ở ngày tạo ⇒ `23505`. Với dữ liệu chưa từng bật cờ, ngày fact luôn bằng ngày tạo nên nhánh này không đổi số nào. Còn thiếu một ca khác: #1 |
| Bảng cờ ở arch §5.4 | Ba điểm đủ và khớp code `2c2`: ứng viên theo `CreationTime`, bỏ ngày đọc lại `DaChot` (`ChonNgayDuocGhi`). Câu "không làm lượt ném `0011`" chỉ đúng với đơn chưa có fact: #1 |
| 2d2a có dừng được ở điểm xanh không | **Có.** Mọi fact đang ở đúng ngày tạo nên bao đóng S không lan, số bằng `2c2`. Đối chiếu cũng ra kết quả như cũ, kể cả đơn tạo trong ngày `DaChot` chưa có fact |
| 2d2b có dừng được ở điểm xanh không | **Có.** Lý do không cắt nhỏ hơn là đúng: có cờ mà chưa có `0021` thì chốt được kỳ theo ngày tạo |
| TC nào không có lát nhận | **Không có.** Soi đủ 99 ca: mọi ca ⬜ có lát, có hàng `W32-3`/`W32-4`, hoặc ghi rõ ngoài `WP-32`. TC-97…TC-99 ở 2d2b |
| `D-705`, `0021` | Vị trí chèn đúng với code: sau `ReportAdminAppService.cs:225-228`, trước `:248`. SRS §6.4, §11, `rep-001` §3.3 và bảng mã lỗi nói giống nhau |
| `D-706` | Phần chung bằng đúng hằng `ReportingConsts.DinhNghiaDoanhThu`; hai câu nối chép đúng nguyên văn; đúng ba chỗ dùng (`ReportAppService.cs:74`, `:103`, `:249`). Hai chuỗi TC-99 ① ② tìm có thật trong câu và loại trừ nhau |
| Số đếm bằng 0 vẫn log | SRS (BR-017, §13, TC-98 ②) và arch (§5.2, 2d2b) nói giống nhau. Cách này khác gợi ý ở vòng 10 #5 nhưng đúng chữ đã ký "mỗi lượt log một `Warning`" |
| Trạng thái theo `D-697`…`D-702` | Đã đổi đủ ở đầu tệp, §5.2, §7.3, §9.1, §10, §12, §13. `Grep` "chờ người" chỉ còn `D-703`, đúng |
| Runbook §7.4 | Thứ tự đúng: ghi giá trị tắt trước khi triển khai Host. Thiếu hàng cho việc **tắt** cờ: #1 |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So bảng cờ §5.4 với bảng §5.1, khối `XepDon`, câu "Lùi" và BR-017; so BR-017 với §11, §13, TC-97…TC-99; `Grep` `2f`, `2d2`, `D-684`/`685`/`687`/`690`, `v0.15` trong arch | 1 P2 (#1), 1 P3 (#4) |
| D2 chéo tài liệu / code / D-xx | `D-697`…`D-706` so từng ý với ba tệp; code job, đối chiếu, chốt kỳ, cổng giao hàng, mã lỗi ở Host | 1 P3 (#3) |
| D3 cơ chế thực thi | Mô phỏng: cờ tắt từ đầu; tắt → bật; bật → tắt khi mọi kỳ mở; bật → chốt tháng → tắt; chốt kỳ ở từng trạng thái; mốc trống + gọi tay khoảng cũ (K9) | #1; 1 P3 (#2) |
| D4 SQL chạy được | Ba tệp không có khối `sql`/`powershell`/`bash` trong phần đổi. Không chạy SQL vòng này; `23505` đã đo ở vòng 10 | 0 phát hiện |
| D5 test/probe/tệp có thật | Mở `RepBatBienTests.cs:395-425` (khuôn thêm dòng `0021` dùng được), `probe-bao-cao-wp08.ps1:362-385`, `AggDailySales.cs:179`, `KhoangTongHop.cs:34-35`, sáu commit của các lát đã xong | 0 phát hiện |
| D6 nhãn tin cậy | Số dòng thật ở §9.1 đếm lại bằng `git show --numstat`: khớp, chênh vài dòng do tệp không phải `.cs`. K9 ghi "chưa đo", đúng. Tổng 99 TC đếm lại đúng | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 trên phần đổi: guard sai thì làm gì, mã lỗi, đường lùi. Mục đối chiếu Nhanh còn ở :1215 | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | Arch §5.4 :455, :463, §7.4 :653-662; SRS BR-017 :793, §11 :891, §12, TC-99 ⑤ :1093 | **Tắt cờ sau khi đã chốt một kỳ thì cả lượt tổng hợp ném `0011`, gồm cả doanh thu bán lẻ.** Đường tới lỗi: cờ bật; đơn tạo 28/11, giao 05/12, fact ở 05/12; chốt tháng 11; ngày 06/12 tắt cờ. Lượt tự động xét ô 05/12, đơn này là ứng viên vì có fact ở đó. `Tinh` nhận (28/11, 28/11), fact không ở kỳ chốt, cả hai ngày `DaChot` ⇒ `BiKyChotChan` ⇒ ném `0011`, một UoW nên `BanLe` cũng lùi. Mọi lượt hỏng khoảng ba ngày, tới khi ô đó ra khỏi cửa sổ. Rebuild khoảng mở dừng ở 05/12, các ngày sau không chạy (`ReportRebuildWorker.cs`, lỗi thì `break`). Đơn tạo cuối tháng, giao đầu tháng sau có ở gần như mọi lần chốt tháng, và đây là đường lùi chính thức của `D-700`. Tài liệu chỉ có câu "kỳ đã chốt phải mở lại mới lùi được", không nói quên thì hỏng gì; bảng cờ :455 lại nói lượt không ném `0011`; TC-99 ⑤ chỉ thử khi mọi kỳ còn mở. P2, không P1: chỉ gặp khi lùi, có báo lỗi, gỡ được bằng mở lại kỳ. Suy từ thiết kế, chưa có code để đo. | Hỏi `decider` chọn một. **(a) Giữ `0011`**, đúng `D-700` ④ và không đổi thiết kế: thêm hàng runbook "Trước khi tắt cờ: mở lại mọi kỳ `DaChot` có đơn tạo trong kỳ mà fact đang ở ô mở; các kỳ này không chốt lại được tới khi bật cờ (`0021`)", thêm một hàng ở SRS §12, sửa :455 thành "đơn **chưa có fact** tạo trong ngày đã chốt". **(b) Khi cờ tắt**, đơn như vậy giữ nguyên fact ở ô mở, có log; tắt cờ không cần mở kỳ, nhưng đơn đó vẫn nằm ở ngày giao. Cả hai: thêm TC-99 ⑫ = ca trên, kiểm luôn ô `BanLe`. |
| 2 | P3 | Arch §9.1 hàng 2d2b, §10 K5 :748 | **Sau 2d2b, chế độ production sẽ chạy gần như mất test.** Không cấu hình ⇒ bật, nên mọi test sẵn có chuyển sang nhánh bật. K5 bảo thêm vận đơn giả cho test cũ. Các ca riêng của 2d2a (lan S từ 28/11 sang 30/11, đơn tạo trong ngày `DaChot` không ném, qua worker) dựng cho nhánh tắt, làm theo K5 thì mất nghĩa. Nhánh tắt khi đó chỉ còn TC-99 ①, ⑤–⑨, không ca nào chạy đọc lại, ngày `DaChot` hay worker. | Thêm vào hàng 2d2b và K5: các ca của 2d2a, cùng TC-82, 88, 89 ghim cờ `false` và giữ nguyên dữ liệu; bản cờ bật là ca thêm, không thay. |
| 3 | P3 | SRS §11 :892 (`D-706`), arch §5.4 :441 | Câu cờ bật nói "chỉ gồm đơn có vận đơn đã được đối soát". Kỳ đã chốt từ `WP-08` giữ fact theo ngày tạo, gồm cả đơn chưa giao (nhánh i), và câu này in cho mọi khoảng ngày. Mở báo cáo của kỳ cũ sau khi bật cờ thì câu nói sai. Chỉ xảy ra khi có kỳ chốt trước lát 2d2b. | Hỏi `decider`: thêm một vế "kỳ đã chốt trước khi đổi cách tính giữ số cũ", hoặc ghi ở §11 là chấp nhận. Đổi chữ thì đổi trước khi `qa` viết ca so nguyên văn. |
| 4 | P3 | SRS §13 :981-982 ↔ arch §5.2 :332 | SRS ghi "một dòng mỗi lượt"; arch ghi rebuild log theo **từng ngày**. Rebuild 30 ngày ra 60 `Warning`, trong khi "lượt" rebuild ở SRS là cả khoảng. | Thêm vào hai hàng §13: "rebuild: mỗi ngày một dòng (`REP-002-arch` §5.2)". |

## Việc ngoài phần đổi (không tính phát hiện)

- SRS §4.2, §11 còn mô tả code trước `2b2`, `2c`, `2c2` là "as-built" (xoá cả hai nguồn, chưa đọc lại, `0014` chưa đếm lệch vừa thấy), và TC-80…TC-96 còn ⬜. Cập nhật khi đóng `W32-2`.
- V24 của arch (mốc trống + khoảng rất cũ) cần một câu ở SRS §4.2 và một mã ca trước lát 2g. Đã kiểm code: `GhiNhanKhoang` không xét `denNgay`, đúng như arch nêu.

## Vòng trước (vòng 10, 26/12/2026: 0 P1, 2 P2, 5 P3)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 10 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (không chốt kỳ khi cờ tắt: không có gì chặn) | **đã đóng** — `D-705`, `0021`, §11, §6.4, `rep-001` §3.3, TC-99 ⑥–⑪ | P2 |
| 2 (tắt cờ sau khi bật thì rebuild `23505`) | **đã đóng** — câu mở đầu BR-017, §4.2, TC-99 ⑤. Ca có kỳ đã chốt là lỗi khác, xem #1 | P2 |
| 3 (§4.2, BR-018 không nhắc cờ) | **đã đóng** — :288-289, :794 | P3 |
| 4 (`DinhNghiaTien` ba chỗ, câu khi bật) | **đã đóng** — `D-706`, §11, TC-99 ① ② | P3 |
| 5 (số đếm 0, đếm theo ô nào) | **đã đóng** — đếm mọi đơn đã tính; số 0 vẫn log | P3 |
| 6 (thiếu ca có vận đơn chưa đối soát) | **đã đóng** — TC-98 ③ | P3 |
| 7 (DoD thiếu nguồn `DonHang`) | **đã đóng** — §14.3 :1120 | P3 |

Nguyên văn vòng 8, 9, 10: `git show c993fd31:docs/reviews/REP-002-docreview.md`.

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "TongHopBaoCaoService ChayLuotAsync ChayKhoangAsync TinhNgayNguonAsync XoaONguonAsync KhoangTongHop ReportAdminAppService ClosePeriodAsync"` → `ClosePeriodAsync` trả `alreadyClosed` ở `:225-228`, tạo kỳ ở `:248-252`, đối chiếu ở `:256-257`; job và rebuild cùng qua `TinhVaGhiAsync`, một UoW cho cả hai nguồn.
- `graph: mcp__codegraph__codegraph_explore "IDeliveredShipmentReader DeliveredShipmentReader GetPageAsync GetByOrderIdsAsync AnhXaNguonBanHang TuDonHang OrderStatusHistory CongKyChot"` → hai method của cổng giao hàng đã có từ 2a, đúng hợp đồng arch §5.4; danh sách đơn rỗng, trùng hoặc quá 1000 thì ném; `TuDonHang` còn lấy `CreationTime`.
- `graph: mcp__codegraph__codegraph_explore "XepNgayGhiNhan NapDon ReportingAggregationWorker DoWorkAsync DoiChieuMotNgayAsync DoiChieuKhoangAsync RunReconciliationAsync LuatKyChot ChanNeuDaChot"` → `XepNgayGhiNhan`, `NapDon` chưa có, đúng nhãn kế hoạch; worker chạy một lượt trong một UoW transactional.

## Không kiểm được

- 2d1, 2d2a, 2d2b chưa có code: #1 và #2 suy từ thiết kế cộng code hiện tại, chưa chạy. Không chạy `dotnet test`.
- Không đọc toàn văn ba tệp; phạm vi được giao là phần đổi.

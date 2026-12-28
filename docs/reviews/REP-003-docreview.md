# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.10** (1165 dòng), tại `cd11fae3`. Kèm phần đổi v0.10, v0.11 của `rep-001-read-model-job-tong-hop.md` |
| Ngày · vòng | 28/12/2026 · **vòng 8** (trọng tâm: phần đổi so với v0.8, danh sách ở §15.4) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–1165 (toàn văn); `rep-001`: `git diff 223b0e03 HEAD` và mọi chỗ nhắc `resume`; `REP-003-arch` v0.2 toàn văn; `D-719`…`D-727`, `D-577`, `D-578`, `D-717` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (`rep-003`: 14/14 BR có test; `rep-001`: đạt). `kiem-link-tai-lieu.ps1` → PASS |

Kết quả: **1 P1 · 2 P2 · 6 P3**. Phần đổi của `rep-001`: 0 phát hiện.
V1–V25 của arch §12 đã vào thân tài liệu, 58 TC đúng số đếm, `D-719`…`D-726` áp đúng. Các lỗi còn lại nằm ở ngày của tiền hoàn, luật dời ngày và BR-008.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §15.4 với §5.2, §12; BR-011 với `RefundAmount`; §4.2 (1)(3)(4) với §8.2 #12, §12, TC-45; grep `PeriodStart`: không còn chỗ nào định danh ô theo cột này | #1, #6 |
| D2 chéo tài liệu / code / D-xx | So từng hàng §15.4 với dòng `D-xx`; so SRS với arch §5.5, §5.6, §6.4; đọc code hoàn tiền, đối chiếu, chốt kỳ | #1, #2, #5 |
| D3 cơ chế thực thi | Mô phỏng: hoàn tiền qua cổng vắt qua lúc chốt; hai kỳ ngắn liền nhau rồi L2 đọc lại; giá vốn duyệt muộn; hai `POST /rebuild` cùng lúc | #1, #2, #3, #4 |
| D4 SQL chạy được | Không có khối `sql`. Đã đo trong `BEGIN … ROLLBACK`: 440/440 đơn và 413/413 fact `DonHang` trống kho, đúng như §12 ghi | 0 phát hiện |
| D5 test/probe/tệp có thật | Mở các dòng code được trích ở phần đổi: `ReportAdminAppService.cs`, `ReportRebuildWorker.cs`, `RepRunLog.cs`, `KhoangChot.cs`, `OrderStateMachine.cs:275-319`, `RepBatBienTests.cs:236`, `:352` | #7, #8 |
| D6 nhãn tin cậy | Phần mới mang ⬜; chỗ suy từ code ghi "chưa đo" (Redis lỗi) | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Đủ hàng `D-719`…`D-726`; NFR có ngưỡng; khoá có tên và hạn | #4 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "OrderRefund GhiKetQuaCong OrderReturnService GhiKetQuaHoanQuaCongAsync … RepPeriodClose"` | `OccurredAtUtc` là lúc gửi lệnh và không đổi khi có kết quả (`OrderRefund.cs:112-118`); trạng thái: `Processing`, `Succeeded`, `Failed`, `Unknown` |
| G2 | `graph: codegraph_explore "ReportAdminAppService ClosePeriodAsync DoiChieuKhoangAsync … ChonDongDong"` | `ClosePeriodAsync` chỉ đếm `FactDate` trong khoảng (`:277-278`): câu ở `D-722` đúng |
| G3 | `graph: codegraph_explore "ReportRebuildWorker … RepRunLog … ReportingLockKeys"` | Nhánh "không còn ai chạy" và guard `JobName` khớp máy trạng thái |
| G4 | `graph: codegraph_explore "InventoryItem ApplyMovement StockLedgerEntry …"` | Công thức `Reserved`, `Holding`, `Damaged`, `Transferring = 0` đúng |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P1 | §5.2 `RefundAmount` `:326`; §15.4 A#7 `:1075`; BR-011 `:90` | **Người ký đọc "tiền hoàn tính vào ngày hoàn thành công", nhưng §5.2 tính theo ngày gửi lệnh, và có ca khoản hoàn mất hẳn.** `OrdRefunds.OccurredAtUtc` và `CreationTime` là lúc gửi lệnh qua cổng, không đổi khi cổng báo thành công. Đường lỗi: gửi 30/11 23:50, chốt tháng 11 ngày 02/12 09:00, cổng báo thành công 02/12 10:00 ⇒ ngày gốc đã chốt, mốc nhỏ hơn `ClosedAtUtc` ⇒ §4.2 (4) bỏ sự kiện ⇒ không ngày nào có khoản này nếu không mở lại kỳ | §5.2: ngày và mốc hệ thống đều là lúc có kết quả thành công (dòng `OrdReturnHistory` trục `Refund`, `OrderReturnService.cs:873-874`); hoàn tay thì là giờ ghi phiếu. TC-16 thêm ca gửi ngày D, thành công D+1, và ca vắt qua lúc chốt. `arch` §5.5 sửa cùng |
| 2 | P2 | BR-008 `:90`, NFR-004 `:91`, `:741`; §5.2 `InventoryValueAmount` `:277` | **SRS hứa lệch tiền 0 đồng ở mọi ngày, còn thiết kế không so giá trị tồn kho** (`REP-003-arch` §5.6). Người ký không được báo. Hệ quả: duyệt giá vốn muộn thì `InventoryValueAmount` và vòng quay giữ số cũ hoặc trống mà không có dòng lệch; SRS cũng không nói phải rebuild | Chờ `D-xx` (arch #4), rồi ghi vào BR-008, NFR-004: giá trị tồn có được so không, có chặn chốt kỳ không. §12 "Thiếu giá vốn": duyệt xong thì rebuild `TonKhoNgay` rồi `VongQuay`. Thêm một dòng ở §15.4 cho người ký |
| 3 | P2 | §4.2 (3)(4) `:236-237`; §12 "Sự kiện L2 đến muộn" `:719` | **"Ngày dời mà cũng `DaChot` ⇒ `0011`" không xét mốc so với lần chốt của kỳ chứa ngày dời.** Đường lỗi: tuần 22–28/12 chốt 29/12 09:00; đơn huỷ lúc 28/12 ghi 29/12 10:00 được đếm vào 29/12; kỳ 29–31/12 chốt 01/01 09:00; nhịp L2 09:05 đọc lại sự kiện này ⇒ `0011` ở 29/12, lượt dừng, hôm nay không được ghi. Mốc của làn không tiến nên cửa sổ dài ra mãi, sự kiện không bao giờ rời cửa sổ ⇒ L2 đứng tới khi mở lại kỳ. Kỳ chốt theo tháng thì hiếm gặp | Thêm: ngày dời thuộc kỳ K2 đã chốt và mốc nhỏ hơn hoặc bằng `K2.ClosedAtUtc` ⇒ đã nằm trong ảnh chốt K2, bỏ khỏi tập; chỉ mốc lớn hơn mới ném `0011`. Thêm ca vào TC-45 |
| 4 | P3 | §6.2 `Lock:0001` `:487` | "Hai `POST /rebuild` cùng lúc thì không lỗi" chưa có ca test nào canh; TC-07 (d) chỉ canh `resume` | Thêm vế (e) vào TC-07: hai lời gọi đồng thời ⇒ một lượt mới, bên kia `alreadyRequested = true` |
| 5 | P3 | BR-008 `:90`; §12 "Đối chiếu lệch" `:707` | Không nói trần 200 dòng lệch mới mỗi loại mỗi ngày (`REP-003-arch` §5.6). Người vận hành thấy 200 dòng sẽ tưởng chỉ lệch 200 SKU | Thêm một câu: ghi tối đa 200 dòng mới mỗi loại, tổng thật ở log `Warning`; vẫn chặn chốt kỳ |
| 6 | P3 | §0.1 D5 `:63`, BR-003 `:90` | Còn ghi ô của mọi bảng là `(TenantId, BusinessDate)`; bảng vòng quay không có cột này | Thêm: riêng vòng quay ô là `(TenantId, PeriodEnd)` (`D-723`) |
| 7 | P3 | TC-16 `:802` | Trạng thái "`Pending`" của lần hoàn không có trong code; đúng là `Processing` (`OrderRefund.cs:8-14`) | Sửa tên |
| 8 | P3 | §0 `:32`, §5.2 `:313-329`, §15.2 F3 `:1035` | Số dòng `Order.cs` trôi: `OrderLine` nay ở `:870-902`, `ChannelCode` `:22`, `ChannelShopId` `:25`, `ShippingFeeActual` `:133`, `DiscountTotal` `:164`, `ChannelFeeAmount` `:173` | Cập nhật số dòng |
| 9 | P3 | §6.1 `:380`; §15.2 F9 `:1044` | Chú thích code còn ghi `XC-001` "CHƯA có trong code (xem §15.2 F5b)": trái F8, và F5b không tồn tại. F9 "chỉ có 1 app service trong toàn bộ solution" cũng đã cũ | Bỏ chú thích; sửa hoặc xoá F9 |

## Không kiểm được

- `check:mermaid`: hook của vai chặn `npm`. Đọc tay §3, §4.1: không có `;` trong nhãn, không có `<...>` làm chỗ trống.
- Đường lỗi #1, #3 là suy từ code và luật trong tài liệu; `REP-003` chưa có code, DB dev có 0 dòng `OrdRefunds`.
- `rep-001` chỉ kiểm phần đổi, không đọc lại toàn văn.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 7 (20/12/2026, v0.8 — DOC-OK: 0 P1, 1 P2, 5 P3)

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (lượt `Aggregate` bị "chạy tiếp" nhận, làm kẹt `Running`) | đã đóng — §3 R8, E2, §12, TC-07 (b)(c) | P2 |
| 2 (pha 3 tự lỗi để lại dòng `Running`) | đã đóng — `D-719`, §12, TC-48 (vi) | P3 |
| 3 (lệch chữ `D-275` (2) không ghi) | đã đóng — mục Đối chiếu, hàng `D-275` (2) | P3 |
| 4 (TC-42 (vi) băm gồm ô D1) | đã đóng — băm không gồm bảng `REP-003` | P3 |
| 5 (gauge độ trễ đứng yên khi job lỗi) | đã đóng — §13, TC-22 (ii), `RptLaneMarks` | P3 |
| 6 (NFR-013 chưa có số đo khả thi) | đã đóng về thiết kế — §13 nêu hai chỗ đo; chưa đo | P3 |

### Vòng 6 (20/12/2026, v0.7 — DOC-OK: 0 P1, 2 P2, 3 P3)

| # vòng 6 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (TC-08 (vii) sai kết quả sau `0014`) | đã đóng | P2 |
| 2 (vòng đời `RepRunLog` job L1/L2) | đã đóng | P2 |
| 3–5 | đã đóng ở v0.10 (xem vòng 7 #4–#6) | P3 |

### Vòng 5 (20/12/2026, v0.6 — DOC-CHANGES: 0 P1, 3 P2, 10 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–3 | đã đóng (v0.7) | P2 |
| 4–13 | đã đóng (v0.7) | P3 |

### Vòng 4 (20/12/2026, v0.5 — DOC-CHANGES: 2 P1, 5 P2, 14 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–2 | đã đóng — `D-578`, §3 R1–R7 | P1 |
| 3–7 | đã đóng | P2 |
| 8–21 | đã đóng | P3 |

### Vòng 1–3 (24/11/2026)

Vòng 1: 13 phát hiện (2 P1, 7 P2, 4 P3); vòng 2: 1 P2 + 2 P3; vòng 3: 2 P3 — **tất cả đã đóng** trước v0.5.

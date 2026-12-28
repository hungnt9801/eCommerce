# Doc review — REP-003-arch Kiến trúc liên module: tồn kho luân chuyển + hiệu suất kênh

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/REP-003-arch.md` **v0.2** (685 dòng), tại `cd11fae3` |
| Ngày · vòng | 28/12/2026 · vòng 1 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–685 (toàn văn); `rep-003` v0.10 dòng 1–1165; `D-719`…`D-727`, `D-271`, `D-572`, `D-577`, `D-578`, `D-686`, `D-711`, `D-713`, `D-717` |
| Máy | `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết. `check-feature-doc.ps1` không áp cho tệp arch |

Kết quả: **2 P1 · 4 P2 · 9 P3**. Cả hai P1 nằm ở §5.5 (nhóm đếm và tiền hoàn).

## Trả lời các câu ORCH hỏi

| Câu | Kết luận |
|---|---|
| §5.5 "tất cả chỉ lấy ngày mở" | **Sai.** Trái chú thích của `NgayDemSuKien` ngay bên dưới, trái `D-720` (7), `D-577` (3)(5) và TC-45 (v-b). SRS §4.2 (1) đúng ở điểm này. Xem #3 |
| §5.6 không so giá trị tồn | **Chưa được phép.** `D-717` nói về giá vốn hàng bán của `REP-002`, có runbook rebuild kèm theo; không nói bỏ so. BR-008 đang đòi lệch tiền 0 đồng. Xem #4 |
| §5.6 trần 200 dòng lệch | Thiết kế **đúng**: cắt ở chỗ chèn, danh sách vào `ChonDongDong` vẫn đủ (`SoDoiChieu.cs:99-113`), chốt kỳ vẫn bị chặn. Chỉ thiếu dòng sửa SRS. Xem #8 |
| Mã lỗi khi drift quá 31 ngày | `0003` (`KhoangQuaDai`), đúng như SRS §6.2 và TC-36. Arch không ghi mã. Xem #7 |
| Khoá, UoW, `AttemptNo` khi chủ cũ mất Redis | **Đúng.** Đã thử: mất Redis giữa hai ngày; mất Redis đang ghi; lượt bị kết thúc rồi `resume`; hai worker cùng nhặt một dòng `Queued`; pha 3 của chủ cũ. Ca nào cũng ném `0015` hoặc chờ khoá 3205. Còn hai chỗ chưa ghi rõ: #11, #12 |
| Ô `VongQuay` còn định danh theo `PeriodStart`? | **Không còn** ở arch và SRS. Mọi chỗ nhắc `PeriodStart` là cột, khoá UNIQUE, lấy tồn đầu kỳ, hoặc ca đối chứng âm |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §5.5 bảng ngày đích với chữ ký hàm; §3.2 với §4, §5.4, §7.2, §9.3; grep `PeriodStart`; tính lại độ dài `FactKey` (114 và 128) | #3 |
| D2 chéo tài liệu / code / D-xx | So từng ý với `D-719`…`D-726`, `D-577`, `D-717`; đọc code nguồn hoàn tiền, đối chiếu, chốt kỳ, khoá | #1, #2, #4, #6 |
| D3 cơ chế thực thi | Mô phỏng tay: L3 đêm sau chốt tháng; hoàn tiền qua cổng vắt qua lúc chốt; L3 lúc 01:30 khi shop đang bán; giá vốn duyệt muộn; hai `POST /rebuild` cùng lúc | #1, #2, #4, #5, #6 |
| D4 SQL chạy được | Không có khối `sql`. Đã chạy trong `BEGIN … ROLLBACK` trên PostgreSQL 17: khoá `(3204, projection, ngày)` hợp lệ, `DayNumber` = 739.977 < 2^20; đọc sau `23505` trong cùng giao dịch ⇒ "current transaction is aborted"; số đo 440/440 đơn, 413/413 fact trống kho, 0/977 bút toán lệch giờ đều đúng | #6 |
| D5 test/probe/tệp có thật | Mở `RepBatBienTests.cs:113`, `:227`, `:236`, `:302`, `:352`; `CongKyChot.cs:88-124`; `RepRunLog.cs`; `ReportRebuildWorker.cs`; `StockLedger.cs:87-234`; `Order.cs:379`: đúng như trích | 0 phát hiện |
| D6 nhãn tin cậy | Ba chỗ suy luận đã ghi rõ ở §14. Số đo 5 triệu dòng ở §5.3 không đo lại | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Khoá có tên, hạn, mã lỗi; đường lùi có công tắc; migration chỉ thêm. Mục đối chiếu Nhanh nằm ở SRS | #7, #9, #12 |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "ReportRebuildWorker XuLyMotLuotAsync RepRunLog GhiCuaSo BatDau MotPhan … ReportingLockKeys"` | `BatDau` chỉ nhận `Queued` (`RepRunLog.cs:140-150`); ba pha `ReportRebuildWorker.cs:114-190` |
| G2 | `graph: codegraph_explore "ReportAdminAppService ClosePeriodAsync DoiChieuKhoangAsync … LaTrungDuyNhat SoDoiChieu ChonDongDong"` | Đếm dòng mở `:277-278`; `ChonDongDong` cần danh sách lệch đủ |
| G3 | `graph: codegraph_explore "CongKyChot KhoaAsync … KhoangChot KiemDaKetThuc KhoangTongHop"` | Khoá đòi UoW transactional `CongKyChot.cs:91-94` |
| G4 | `graph: codegraph_explore "TongHopBaoCaoService … ThayTheCacOAsync … SoMotNgayAsync"` | Bộ so `REP-002` chỉ so số dòng, số chứng từ, doanh thu (`ReportAdminAppService.cs:579-589`), không so phí hay giá vốn |
| G5 | `graph: codegraph_explore "InventoryItem ApplyMovement StockLedgerEntry StockMovementType …"` | Không loại nào đổi `Transferring`; công thức `D-721` khớp |
| G6 | `graph: codegraph_explore "OrderRefund GhiKetQuaCong OrderReturnService GhiKetQuaHoanQuaCongAsync … RepPeriodClose"` | Kết quả cổng không đổi `OccurredAtUtc` (`OrderRefund.cs:116-151`); lịch sử trục `Refund` ghi giờ có kết quả (`OrderReturnService.cs:873-874`) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P1 | §5.5 `:298-303`, `:308`; §5.6 `:335` | **`NgayDemSuKien.Tinh` trả `null` cho sự kiện thuộc ảnh chốt, mà hàm này dùng cả lúc tính ô, nên bộ so tính ô của ngày đã chốt ra 0 đơn.** `D-577` (3) và SRS §4.2 (3) nói ngày đích vẫn là `d`; chỉ lúc lập tập ngày mới bỏ. Đường lỗi: chốt tháng 12 ngày 02/01, đêm 03/01 L3 so 31/12 (nằm trong `LookbackNgay`, lại là ngày cuối kỳ chốt) ⇒ ô lưu N đơn, tính lại ra 0 ⇒ dòng lệch giả, cảnh báo nổ, `HasOpenMismatch` bật trên kỳ vừa chốt và không tự hết. Sự kiện commit trễ mà `D-577` (4) muốn L3 bắt cũng lẫn vào đó | Hàm trả ngày đích `d` kèm cờ "đã thuộc ảnh chốt". Lập tập ngày: bỏ sự kiện có cờ. Tính ô và bộ so: vẫn đếm vào `d`. Thêm ca: chốt kỳ xong, chạy L3 ⇒ 0 dòng lệch ở `GrossOrders`, `CancelledOrders` |
| 2 | P1 | §5.5 `:323`; §6.3 `OrderRefundReportDto` `:426` | **Tiền hoàn qua cổng có thể mất khỏi mọi ô.** `OccurredAtUtc` và `CreationTime` của `OrdRefunds` là lúc **gửi lệnh**, không đổi khi cổng báo thành công (`OrderRefund.cs:112-118`). Đường lỗi: gửi lệnh 30/11 23:50, chốt tháng 11 ngày 02/12 09:00, cổng báo thành công 02/12 10:00 ⇒ ngày gốc đã chốt, mốc nhỏ hơn `ClosedAtUtc` ⇒ sự kiện bị bỏ; khoản hoàn không vào ngày nào nếu không mở lại kỳ. Khi không chốt kỳ thì khoản hoàn vẫn vào ngày gửi, trái BR-011 ("ngày hoàn tiền thành công") | Lấy giờ có kết quả làm cả ngày gốc lẫn mốc hệ thống: dòng `OrdReturnHistory` trục `Refund` của lần đó (`OrderReturnService.cs:873-874`); hoàn tay thì là giờ ghi phiếu. Sửa DTO và câu ở `:323`. Thêm ca vắt qua lúc chốt |
| 3 | P2 | §5.5 `:285` so với `:300`; SRS §4.2 (1), TC-45 (v-b) | **"Tất cả chỉ lấy ngày mở" làm mất ca phải ném `0011`.** Lọc hết ngày đã chốt thì sự kiện đếm có ngày dời cũng đã chốt bị bỏ im lặng, trong khi `D-720` (7) và `D-577` (5) đòi lượt phải ném | Viết: chỉ ngày mở, **trừ** ngày dời của sự kiện đếm có mốc lớn hơn `ClosedAtUtc` của kỳ chứa ngày dời đó ⇒ vẫn vào tập để cổng ném `0011`. Mốc nhỏ hơn hoặc bằng ⇒ bỏ (xem `REP-003-docreview` #3) |
| 4 | P2 | §5.6 `:334`; §5.3 `:247`; §7.3 (4) `:506` | **Giá vốn duyệt muộn làm giá trị tồn cũ hoặc trống mãi, không ai báo.** Tập ngày của L1 chỉ dựa vào bút toán kho nên duyệt giá vốn không kích hoạt tính lại; bộ so không so giá trị; runbook không nhắc. Đường lỗi: duyệt giá vốn tháng 12 ngày 05/01 ⇒ ô 31/12 giữ giá cũ hoặc `NULL`, vòng quay chép lại số đó, màn vẫn bảo "chưa có giá vốn" dù đã nhập. `D-717` trích ở đây chỉ nói không chặn chốt kỳ khi thiếu giá vốn, và bắt rebuild kèm theo | (1) §7.3: duyệt giá vốn cho kỳ ⇒ rebuild `TonKhoNgay` từ ngày trước kỳ rồi `VongQuay`, trước khi chốt. (2) Việc bỏ so giá trị thu hẹp BR-008 đã ký: hỏi DEC lấy dòng `D-xx`, hoặc so và báo mà không chặn. (3) Thêm hàng ở §12 cho BR-008, NFR-004 |
| 5 | P2 | §5.6 `:335`, `:341` | **L3 đêm so cả hôm nay cho `HieuSuatKenh` nên sinh lệch giả.** "Các ngày ba làn vừa ghi trong 24 giờ" gồm hôm nay, vì L2 ghi hôm nay mỗi 5 phút, và cột "ngày không so được" ghi "Không có". Đường lỗi: L2 ghi lúc 01:30, khách đặt đơn 01:32, L3 so lúc 01:33 ⇒ lệch `SoChungTu`, cảnh báo nổ, cả ngày hôm đó màn báo "số có thể sai" tới đêm sau | L3 chỉ so tới hôm qua cho mọi phép chiếu; hôm nay là `KhongSoDuoc` với cả `HieuSuatKenh` (kỳ cũng không chốt được tới hôm nay, `D-712`) |
| 6 | P2 | §4.3 `:170`, `:172` | **Hai `POST /rebuild` cùng lúc: làm theo thì bên thua vẫn lỗi.** Sau `23505`, giao dịch PostgreSQL đã hỏng (đã đo), nên "đọc lại lượt kia" trong cùng UoW ném tiếp; nếu EF có savepoint thì entity vẫn ở trạng thái chờ chèn và `23505` lặp lại lúc đóng UoW. Repo đã ghi bài học này ở `LoyaltyAccountResolver.cs:17-19` và `ReportAdminAppService.cs:530`. Hợp đồng này cũng chưa có ca test | Chèn lượt trong UoW `requiresNew` riêng, bắt `23505` ngoài UoW đó rồi đọc lại (khuôn `LoyaltyAccountResolver.cs:69-78`). Thêm vào lát 1b một ca hai lời gọi đồng thời |
| 7 | P3 | §6.4 hàng `drift` `:463` | Ghi "tối đa 31 ngày" mà không ghi mã lỗi | Thêm: quá 31 ngày ⇒ `0003` (SRS §6.2, TC-36) |
| 8 | P3 | §5.6 `:342`; §12 | Trần 200 dòng lệch không có hàng nào ở §12 nên SRS không biết | Thêm hàng cho BR-008, §12 "Đối chiếu lệch" và §13 log |
| 9 | P3 | §5.3 `:222`; §7.2 CHECK `Projection IN (2, 3, 4)` | L3 không có mốc riêng. "Chỉ chạy khi làn chưa thành công" không nói gì về L3: L1 xong mà L3 lỗi hoặc Host dừng thì đêm đó hoặc không chạy lại L3, hoặc chạy lại mỗi 5 phút | Nêu điều kiện của L3, ví dụ dựa vào lượt `Reconcile` `Succeeded` trong ngày |
| 10 | P3 | §5.3 `:262` | "Số cuối ngày trước" không nói phải liền kề. Kỳ mở – kỳ chốt – kỳ mở thì tập ngày có khoảng trống, ngày 01/12 sẽ nhận tồn cuối 31/10. Đối chiếu bắt được, không im lặng | Ghi: chỉ dùng lại khi đúng là D−1, không thì quét lại |
| 11 | P3 | §4.1 `:124`, `:133` | L1/L2 không giành được khoá 3205 trong 2 giây thì để nguyên dòng cũ, nhưng không nói bước tiếp. Đi tiếp pha 1 sẽ gặp `23505` vì dòng cũ còn `Running` | Ghi: bỏ nhịp này, log `Warning`, nhịp sau thử lại |
| 12 | P3 | §3.2 `:91`, `:103` | Có hạn 2 giây cho bước dọn, không có hạn cho chủ lượt khi xin 3205 | Ghi hạn (đề nghị `ChoKhoaGhiGiay`) và hết hạn thì xử lý thế nào |
| 13 | P3 | Dòng 4, 6; tiêu đề §12 | Còn ghi "SRS v0.9 chưa áp `D-720`…`D-726`"; SRS đã là v0.10 và đã áp V1–V25 | Đổi thành v0.10, §12 ghi "đã áp" |
| 14 | P3 | §9.1 lát 7b `:545` | TC-58 (i) đòi Host nghỉ 5 ngày cho cả L1 và L2; bảng lát chỉ giao phần L1 (4b). TC-50…TC-58 cũng chưa được gọi tên | Thêm TC-58 (i) phần đơn huỷ vào 7b; ghi mã TC-50…TC-58 cạnh các vế ⑥ |
| 15 | P3 | §5.5 phần (a) `:289`; §5.6 `:335` | (a) Cửa sổ 3 ngày nên tenant có đơn thì nhịp 5 phút nào cũng ghi lại các ô và thêm một dòng `RepRunLog`, 288 dòng mỗi ngày, đúng thứ `D-271` và `D-686` tránh. (b) Phí ship về muộn làm ô lệch lúc chốt kỳ (`0014`) mà runbook không nhắc; `REP-002` không so phí | (a) Bỏ ô giống hệt trước pha 1, hoặc ghi rõ chấp nhận. (b) Thêm hàng runbook: rebuild `BanHang` rồi `HieuSuatKenh` |

## Không kiểm được

- Số đo 5 triệu dòng sổ cái (§5.3) và tốc độ ghi 50.000 dòng/ngày (K4): không đo lại.
- Hành vi khi mất Redis thật: kết luận từ đọc code, chưa chạy.
- Ánh xạ huỷ/hoàn trên dữ liệu thật: DB dev có 0 dòng lịch sử huỷ/hoàn và 0 dòng `OrdRefunds`.
- `check:mermaid`: hook của vai chặn `npm`; tệp này không có sơ đồ Mermaid.

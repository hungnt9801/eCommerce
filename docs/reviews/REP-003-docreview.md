# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` **v0.12** (1193 dòng), tại `3c10723a` |
| Ngày · vòng | 29/12/2026 · **vòng 9** (trọng tâm: đóng vòng 8, `D-728`…`D-731`, §15.4) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–1193 (toàn văn); bản đã ký v0.8 ở `origin/tich-hop/gd3-3` (§0.1, BR, §4.2, §5.2, §6, §9–§12, §15.1); `REP-003-arch` v0.3 toàn văn; dòng gốc `D-717`, `D-727`…`D-731` |
| Máy | `check-feature-doc.ps1 -WP14` → DAT (16/16 mục, 14/14 BR có test). `kiem-link-tai-lieu.ps1` → PASS |

Kết quả: **0 P1 · 2 P2 · 6 P3**. 1 P1, 2 P2 và 6 P3 của vòng 8 đã đóng.
Mười hai dòng ở §15.4 khớp thân tài liệu và nêu đúng bản v0.8 ghi gì, trừ dòng 10 cần bổ sung (#1, #2). Nên sửa hai chỗ này trước khi đưa người ký.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So từng dòng §15.4 với BR, §4.2, §5.2, §10–§12, TC; bảng năm ca §4.2 (4) với §5.2, §8.2, §12, TC-45; đếm TC: 59 | #1, #5, #6 |
| D2 chéo tài liệu / code / D-xx | So §15.4 với bản đã ký; so `D-728`…`D-731` với thân; đọc code chụp giá vốn, hoàn tiền, đối chiếu, map HTTP | #1, #2, #3, #4, #7 |
| D3 cơ chế thực thi | Mô phỏng: duyệt muộn rồi chỉ rebuild một phần; đổi giá đã duyệt; hoàn vắt lúc chốt; mở lại kỳ; 500 dòng lệch | #1, #2 |
| D4 SQL chạy được | Không có khối `sql` | 0 phát hiện |
| D5 test/probe/tệp có thật | `OrderRefund.cs:117-118`, `OrderReturnService.cs:868-874`, `Order.cs:870-902`, `eCommerceHttpApiHostModule.cs:441-460`: đúng. Ca mới đều mang ⬜ hoặc giao `qa` | #8 |
| D6 nhãn tin cậy | Phần mới ghi "chờ ký", "TẠM CHỐT"; NFR-013 ghi chưa đo; `D-727` ghi đúng là đề xuất | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Có hàng `D-719`…`D-729`; `D-730`, `D-731` có ở §15.4 và lịch sử | 0 phát hiện |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "ChupGiaVonAsync TraGiaVonAsync RptFactSalesLine CostMissing … TongHopBaoCaoService"` | Rebuild doanh thu chỉ tra lại dòng đang thiếu; dòng đã chụp giữ giá cũ (`TongHopBaoCaoService.cs:547-563`) |
| G2 | `graph: codegraph_explore "RepConsistencyCheck GhiNhan Delta … ReportAdminAppService DoiChieuKhoangAsync SoMotNgayAsync SoDoiChieu"` | Bộ so doanh thu không có vế giá vốn; `Delta` trống khi một vế trống |
| G3 | `graph: codegraph_explore "OrderRefund GhiKetQuaCong … GhiKetQuaHoanQuaCongAsync OrderReturnHistory"` | Mốc và cách ghép ở §5.2 `RefundAmount` khớp code |
| G4 | `graph: codegraph_explore "OrderReturnService GhiNhanHoanTienAsync OrderRefund.HoanTay …"` | Hoàn tay ghi giờ máy chủ lúc ghi nhận: §15.4 A#7 đúng |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §11 Runbook `:688`; §15.4 A#10 `:1099` | **"Quên bước này thì chốt kỳ ném `0014`, không mất số" không đúng với bước rebuild `BanHang`.** Không bộ so nào kiểm giá vốn của dòng bán (`D-717`, `D-728` (6)). Đường lỗi: duyệt giá vốn muộn ⇒ `0014` ⇒ chỉ rebuild `TonKhoNgay` rồi `VongQuay` (đúng chuỗi TC-08 (viii)) ⇒ chốt được, còn giá vốn hàng bán, lãi gộp, vòng quay của kỳ trống luôn. Người ký đọc A#10 sẽ tưởng hệ thống chặn cả ca này | §11: tách phần nào gặp `0014`, phần nào không; thêm bước xem `costMissingCount` trước khi chốt (`REP-002-arch` §7.4). A#10 thêm: hệ thống chỉ chặn khi **giá trị tồn** cũ; hàng bán thiếu giá vốn thì vẫn chốt được, số để trống |
| 2 | P2 | §11 Runbook `:688`; §12 `:709`; §15.4 A#10 `:1099` | **Đổi giá vốn đã duyệt rồi chạy lại đủ chuỗi thì giá vốn hàng bán và lãi gộp vẫn theo giá cũ**, vì rebuild chỉ điền dòng đang thiếu (`TongHopBaoCaoService.cs:547-563`, `D-717` (1), TC-84). Đổi 100 thành 120 ⇒ giá trị tồn theo 120, giá vốn hàng bán vẫn 100, vòng quay chia hai số khác giá, không có cờ nào. Tài liệu gộp "duyệt hoặc đổi" làm một nên kế toán tưởng chạy lại là lãi gộp đổi theo | Tách "duyệt lần đầu" và "đổi giá đã duyệt". Ghi ở §12 và A#10: đổi giá chỉ đổi giá trị tồn; giá vốn hàng bán, lãi gộp giữ giá đã chụp lúc bán |
| 3 | P3 | §15.4 B#12 `:1106` | "Chưa từng được ký" đúng với công thức, nhưng bản v0.8 đã ký có API tuổi tồn năm nhóm. "Không ký thì bỏ" tức là bỏ một phần đã ký, dòng này không nói | Thêm: bản đã ký có màn năm nhóm mà không có cách tính; không ký thì bỏ cả màn đó |
| 4 | P3 | §15.4 `:1084` và bảng A | Câu đầu nói chỉ đổi ngày của tiền hoàn (dòng 7), trong khi dòng 1 cũng đổi ngày doanh thu ở đơn xác nhận quanh lúc chốt. Bảng còn thiếu hai thay đổi người dùng thấy được: tồn theo ngày nay bắt chọn SKU hoặc đúng một ngày; mở lại kỳ mà khoản đã dời sang kỳ khác đã chốt thì kỳ kia dư số tới khi mở lại cả hai | Sửa "dòng 1 và 7"; thêm hai ý vào phần C |
| 5 | P3 | §5.2 `BusinessDate` bảng kênh `:323` | "Nhóm tiền (mọi cột tiền, …)" lấy từ fact, nhưng `RefundAmount` cũng là cột tiền và theo ngày hoàn | Ghi: mọi cột tiền **trừ `RefundAmount`** |
| 6 | P3 | §1 A5 `:88` | "Xem cảnh báo ở §7.2" trỏ nhầm; cảnh báo nằm ở §7.4 | Đổi thành §7.4 |
| 7 | P3 | §6.2 hàng `0001`/`0005`/`0006` `:501`; §12 `:705`, `:717` | Ghi "không phải phản hồi API", nhưng đối chiếu tay, drift và chốt kỳ gọi cùng hàm tính nên sẽ trả các mã này; Host đã map `400`/`409` (`eCommerceHttpApiHostModule.cs:443-446`). Hệ quả chưa nói: một SKU có sổ cái âm thì kỳ đó cũng không chốt được | Sửa cột HTTP; §12 thêm "kỳ chứa ngày đó không chốt được tới khi sửa nguồn" |
| 8 | P3 | TC-16 `:820`; §12 "Đối chiếu lệch" `:723` | TC-16 thiếu ca `D-730` ⑥ (phiếu lập ngày D, hoàn thành công D+4 ⇒ ô D bằng `0`), là ca duy nhất đỏ đích danh khi code theo chữ đã ký cũ. Câu "thấy đúng 200 dòng" chỉ đúng ở lượt đầu, vì trần tính trên dòng **mới** (`REP-003-arch-docreview` #7) | Thêm ca vào TC-16; sửa câu 200 dòng theo cách `arch` chọn |

## Không kiểm được

- `check:mermaid`: hook của vai chặn `npm`. Phần đổi từ v0.10 không chạm sơ đồ.
- Đường lỗi #1, #2 suy từ code `REP-002` đang chạy và luật trong tài liệu; `REP-003` chưa có code.
- DB dev có 0 dòng `OrdRefunds` nên luật tiền hoàn chưa thử trên dữ liệu thật.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 8 (28/12/2026, v0.10 — DOC-CHANGES: 1 P1, 2 P2, 6 P3)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (tiền hoàn tính theo ngày gửi lệnh, có ca mất hẳn) | đã đóng — `D-729`, `D-730`: BR-011, §5.2, §12, TC-16 (i)–(v), §15.4 A#7 | P1 |
| 2 (SRS hứa 0 đồng mà không so giá trị tồn) | đã đóng — `D-728`: BR-008, NFR-004, §12, TC-08 (viii)–(xi), A#10. Chỗ mới của runbook: #1, #2 | P2 |
| 3 (ngày dời thuộc kỳ khác đã chốt làm L2 đứng) | đã đóng — bảng năm ca §4.2 (4), TC-45 (viii)(ix) | P2 |
| 4 (hai `POST /rebuild` chưa có ca) | đã đóng — TC-07 (e) | P3 |
| 5 (không nói trần 200 dòng) | đã đóng — BR-008, §12, §13, TC-08 (xii) | P3 |
| 6 (ô vòng quay ở D5, BR-003) | đã đóng | P3 |
| 7 (tên trạng thái `Pending`) | đã đóng — `Processing` | P3 |
| 8 (số dòng `Order.cs` trôi) | đã đóng | P3 |
| 9 (chú thích `XC-001`, F9 cũ) | đã đóng | P3 |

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

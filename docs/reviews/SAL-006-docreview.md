# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2734 dòng, v1.8) |
| Ngày · vòng | 18/12/2026 · vòng 4 (kiểm nhanh: chỉ các hunk BA đổi từ v1.7 sang v1.8) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `git diff -U0` v1.7 → v1.8 (24 hunk: :11, :113, :117, :381, :549, :553, :555-556, :558, :563, :566, :663, :834-838, :840, :846, :848, :907, :1033-1045, :2701, :2714, :2716, :2721, :2726-2727, :2730); đọc nguyên văn bản mới ở các dòng 111-118, 379-382, 545-568, 663, 828-851, 905-907, 1030-1046, 2699-2734; `decisions.md` :137 (`D-123`), :150-154 (`D-136`…`D-140`), :589 (`D-561`); báo cáo vòng 3 (toàn văn) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 23/23 BR có test, mục đối chiếu ở dòng 2705; INFO 15 câu `Open` — thêm Q19 —, 0 TODO) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đơn vị đếm bút toán: so Post-Condition (:113), BR-012 (:117), §8.1 #8 (:663), TC-20 (:907) với NFR-005 (:118), TC-45 (ii), mục đối chiếu hàng `D-132`/`D-139`/`D-08…` (:2714, :2721, :2726): cả bốn chỗ cùng ghi `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)` kèm câu "mỗi dòng phiếu trả nhận > 0 thuộc đúng một dòng chứng từ của nhánh mình"; TC-20 ghi rõ "hai dòng phiếu trả cùng SKU cùng nhánh ⇒ 1 bút toán". HTTP: Grep regex `(Sales:001[01]\|Order:000x\|PhieuTra\|TraVuot)` cách ≤ 200 ký tự với `400\|409\|422` → chỉ 2 chỗ: :840 (`0013` kế hoạch, mã khác) và :1034 (phương án (a) của Q19), không còn `400`/`409` cạnh `Sales:0010/0011`/`Order:*` trong cột HTTP. Grep `Q17` (27 chỗ) so với Q17 mới: mọi chỗ nhắc "nợ Q17"/"`r0 > 0` chỉ khi Q17 mở" vẫn đúng với cả ba phương án | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | `graph: codegraph_explore "eCommerceHttpApiHostModule ConfigureExceptionHttpStatusCodes options.Map SalesErrorCodes OrderErrorCodes"` → `SalesErrorCodes.cs:14`/`:20` (`PhieuTraKhongHopLe`/`TraVuotSoDaMua`), `:27`/`:33` (`Sales:0004`/`0005`); `OrderErrorCodes.cs:18-62` (12 mã `Order:*`). Sau đó Grep `\.Map\(` trong `eCommerceHttpApiHostModule.cs`: mã Sales chỉ ở `:571` (`KhongNhanGiamGiaNhapTay`) và `:573` (`VoucherKhongCoGiam`). Grep toàn repo `Map(...SalesErrorCodes\|OrderErrorCodes\|PhieuTra\|TraVuot\|eCommerce:Order:\|eCommerce:Sales:)` → đúng 2 dòng đó. `graph: codegraph_explore "HttpExceptionStatusCodeFinder GetStatusCode BusinessException"` → không có ký hiệu; Grep `IHttpExceptionStatusCodeFinder` toàn repo = 0 ⇒ không có bộ tìm mã HTTP tự viết, ABP mặc định trả `403` cho `BusinessException` chưa map. `ReportingErrorCodes.cs:8-9` (`modules/Reporting/eCommerce.Reporting.Domain/`) đúng nội dung được dẫn. ⇒ Ô `403` ở §6.2 hàng `0001/0003/0004/0006/0011/0014` và §12 :834-838, :840, :846, :848 khớp code; sửa 409→403 cho `Order:*` ở :835, :836, :838 đúng. Q17: `graph: codegraph_explore "Order.cs:595-625 Order.Chuyen guard hấp thụ trục Payment"` → `Order.cs:612-622` (guard chéo trục, miễn `Payment`, ném `Order:0006` = `TrangThaiHapThu`), `:608-611` (lý do miễn trục tài chính). `graph: codegraph_explore "OrderStateMachine LaHapThu …"` → `OrderStateMachine.cs:243-245` (`Closure` hấp thụ `Returned`/`ReturnRejected`/`Cancelled`); Read `:349` → `Delivered => ketThuc == Open ? "Thành công" : "Đang hoàn"`. `nhanh-pos-module-map.md:465` đúng ("1 HĐ bán lẻ có thể sinh nhiều HĐ trả hàng"). `sal-003` :281 hàng 30 có `(D10)`. §15.1a: so K1 với `D-136` (1)(2), ②T2/T3, ④ (lùi thấp/vừa), ⑥ (ví dụ `98.000`/`294.000`): khớp; so K2 với `D-138` (1)-(4), loại (2) và trọng số `UnitPrice × Quantity`, ④, ⑥ (`319.000`/`29.000`/`290.000`): khớp. Cả hai đều có nhãn "chưa duyệt kế toán" ở tiêu đề cột và câu dẫn `TẠM CHỐT (DEC) theo M4`. `D-561` (:589) khớp "đỏ cứng, không tạm duyệt, ký ở `T-n`" | 1 phát hiện (#3) |
| D3 cơ chế thực thi | Phần đổi không thêm BR mới. BR-012 vẫn dựa trên unique `:240` / `:166-168` / `:110` + TC-20/TC-45. Q19 đề xuất "TC kiểm bản đồ Host" cho phương án (a): có cơ chế đỏ nếu chọn (a) | 0 phát hiện |
| D4 SQL chạy được | Grep fence `sql`/`powershell`/`bash`/`sh`/`pwsh` = 0 khối; phần đổi không thêm SQL | 0 phát hiện (không có khối sql) |
| D5 test/probe/tệp có thật | `S14-E8` (`tools/kiem-e2e.ps1:1788-1790`) và `S14-E19` (`:2047-2048`) khẳng định `$ma -eq '200'` và HTML chứa `eCommerce:Sales:0010` ⇒ câu ":549 S14-E8/S14-E19 đo trang MVC (200), không đo API" đúng. `eCommerceHttpApiHostModule.cs:571`, `:573` đúng. `CodLine*Eto` trong `modules/**` = 0 tệp; `graph: codegraph_explore "ChuyenDoiSoat callers CodLine Eto handler Sales"` → `ChuyenDoiSoat` chỉ có caller `OrderStatusAppService.ChangeReconciliationStatusAsync` ⇒ hệ quả (1) của Q17 là kế hoạch `D-123` → #3 | 1 phát hiện (#3, chung với D2) |
| D6 nhãn tin cậy | :549 ghi "🔶 Chưa gọi API thật để đo" cho con số `403`: đúng mức (dựa vào bản đồ Host + hành vi mặc định ABP, chưa probe). Q17 ghi "Bối cảnh đo 18/12/2026" nhưng (1) là hệ quả của thiết kế chưa code → #3 | 0 phát hiện mới ngoài #3 |
| D7 14 quy tắc + đối chiếu Nhanh | `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi (exit 0). `pwsh -File tools/kiem-link-tai-lieu.ps1` → 645 tệp, 1709 link + 4151 backtick, 0 chết (exit 0). Q17 có (a)/(b)/(c) loại trừ nhau, khuyến nghị + lý do + chi phí lùi từng phương án + cách trả lời; Q19 chọn-một có khuyến nghị, `needs` = DEC, ghi "không chặn". Mục đối chiếu: hàng `D-132`, `D-134`, `D-08/D-17/D-43/D-132`, `D-139`, `D-140` đã cập nhật đúng thân | 2 phát hiện (#2, #4) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `decisions.md:150`, `D-136` (1) (chuyển tiếp vòng 3 #7) | Vẫn chưa có dòng `D-xx` đính chính `Σ RefundAmount (dòng) == OrdReturns.RefundedAmount` (Grep "đính chính `D-136`"/"`D-136` (1)" trong `decisions.md` = 0). Tài liệu đã đính chính ở §5.1 :380, K1 :1043 và mục đối chiếu :2723 | Việc của **ORCH**: thêm một dòng `D-xx` đính chính `D-136` (1), hoặc ghi vào handover. Không chặn tài liệu |
| 2 | P3 | §15.1, dòng 1034 (Q19) so với dòng 1035 (Q18) | Q19 được chèn **trước** Q18. Người đọc tìm câu theo số sẽ thấy thứ tự Q17 → Q19 → Q18 | Chuyển hàng Q19 xuống sau Q18 |
| 3 | P3 | §15.1 Q17 (dòng 1033), hệ quả (1) | Câu mở đầu ghi "Bối cảnh đo 18/12/2026". Nhưng hệ quả (1) ("`CodLine*Eto` … đến sau sẽ NÉM `Order:0006` → DLQ") nói về handler **chưa có code**: `CodLine*Eto` trong `modules/**` = 0, và `ChuyenDoiSoat` chỉ có caller là `OrderStatusAppService` (đo bằng đồ thị). Guard `Order.cs:612` là đo thật; handler là thiết kế `D-123` | Thêm "(kế hoạch `D-123`, chưa có code)" sau "`D-123`" ở hệ quả (1) |
| 4 | P3 | §15.1 Q19 (dòng 1034), so với §12 dòng 835, 836, 838 | Q19 chỉ hỏi map `Sales:0010`/`0011`. Nhưng §12 :835/:836/:838 cũng ghi `Order:*` ra `403` vì chưa map (mã thuộc `SAL-003`). Nếu chọn Q19 (a), :835 và :838 sẽ có hai mã với hai HTTP khác nhau (`Sales:0010` ⇒ `409`, `Order:*` ⇒ `403`), và Q19 không nói ai xử lý phần `Order:*` | Thêm một câu vào Q19: "`Order:*` (`SAL-003`) ngoài phạm vi câu này; chọn (a) thì §12 :835/:836/:838 ghi tách HTTP theo từng mã" |
| 5 | P3 | Mục đối chiếu, heading dòng 2705 | Heading vẫn ghi `(21/11/2026)`, trong khi các hàng `D-132`, `D-134`, `D-139`, `D-140` đã sửa ở v1.8 (18/12/2026) | Đổi thành `(21/11/2026, cập nhật 18/12/2026)`, hoặc ghi ngày v1.8 vào câu mở đầu |

## Không kiểm được

- D4: tài liệu không có khối `sql`/shell. CHECK nội tuyến `OrdRefunds` từ vòng 2 vẫn **chưa chạy**: vai này không có shell để chạy `docker`/`psql` ngoài dạng `BEGIN…ROLLBACK`, và phần đổi không chạm SQL.
- Con số `403` là kết luận từ đo tĩnh: bản đồ Host chỉ có `Sales:0004`/`0005`, 0 `IHttpExceptionStatusCodeFinder` tự viết, cộng với hành vi mặc định của ABP. **Chưa** gọi API thật. Tài liệu đã gắn đúng nhãn 🔶 và giao probe cho `S14b`.
- Không đọc lại phần không đổi từ v1.7. Kết luận vòng 3 cho phần đó vẫn giữ.
- Không chạy `dotnet test` (phiên chỉ sửa tài liệu).

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 3 (21/11/2026, v1.7 — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 5 P3)

| # vòng 3 | Trạng thái | Mức lúc đó | Ghi chú kiểm vòng 4 |
|---|---|---|---|
| 1 | đã đóng — Post-Condition :113, BR-012 :117, §8.1 #8 :663, TC-20 :907 cùng một đơn vị `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)` + câu "mỗi dòng phiếu trả > 0 thuộc đúng một dòng chứng từ"; TC-20 ghi kỳ vọng hai dòng cùng SKU ⇒ 1 bút toán (khớp TC-45 (ii), unique `:166-168`) | P2 |
| 2 | đã đóng — mọi hàng `Sales:0010`/`0011` ở §6.2 (:553, :555, :556, :558, :563, :566) và §12 (:834, :835, :837, :838, :840, :846, :848) ghi cùng một cách `403 (mặc định ABP, chưa map)`; `Order:*` ở :835/:836/:838 sửa 409→403 đúng (đo: 0 `options.Map` cho `Order:*`). Việc map tách thành Q19 (DEC, không chặn); phạm vi `Order:*` → #4 (P3) | P2 |
| 3 | đã đóng — BR-012 :117 thêm "trong các chứng từ của phiếu này (`TH-{ReturnNumber}` … và `TH-{ReturnNumber}-*`)" | P3 |
| 4 | đã đóng — §5.1 :381 thêm `TH-{ReturnNumber}` (phiếu trước `D-137`, §11 Migration 6) | P3 |
| 5 | đã đóng — §6.2 :556, :566 gạch nhãn, ghi mã thật + "không khai `Return:0004`/`0014`"; ghi chú :549 thêm `0004`/`0014` vào danh sách `D-140` | P3 |
| 6 | đã đóng — mục đối chiếu :2716 "§11: bỏ mục đổi kiểu `numeric(18,3)` (không còn migration riêng — `D-134`)" | P3 |
| 7 | còn — việc của ORCH, chưa có dòng `D-xx` đính chính → #1 | P3 |

### Vòng 2 (21/11/2026, v1.6 — kết luận lúc đó DOC-CHANGES, 1 P1 · 3 P2 · 9 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 3 (`D-139`); phần đơn vị đếm → vòng 3 #1 (đã đóng ở vòng 4) | P1 |
| 2 | đã đóng ở vòng 3 phần mã (`D-140`); phần HTTP → vòng 3 #2 (đã đóng ở vòng 4) | P2 |
| 3 | đã đóng ở vòng 3 | P2 |
| 4 | đã đóng ở vòng 3 phần tài liệu; dòng `D-xx` đính chính → #1 | P2 |
| 5 | đã đóng ở vòng 3 | P3 |
| 6 | đã đóng ở vòng 3; chỗ dẫn cũ → vòng 3 #6 (đã đóng ở vòng 4) | P3 |
| 7 | đã đóng ở vòng 3 | P3 |
| 8 | đã đóng ở vòng 3 | P3 |
| 9 | đã đóng ở vòng 3 | P3 |
| 10 | đã đóng ở vòng 3 | P3 |
| 11 | đã đóng ở vòng 3 | P3 |
| 12 | đã đóng ở vòng 3 | P3 |
| 13 | đã đóng ở vòng 3 | P3 |

### Vòng 1 (v1.3 — trạng thái chốt ở vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 2 | P1 |
| 2 | đã đóng ở vòng 2 | P1 |
| 3 | đã đóng ở vòng 2 | P1 |
| 4 | đóng ở vòng 3 phần mã; phần HTTP đóng ở vòng 4 | P2 |
| 5 | đã đóng ở vòng 2 | P2 |
| 6 | đã đóng ở vòng 2 | P2 |
| 7 | đã đóng ở vòng 2 | P2 |
| 8 | đã đóng ở vòng 2 | P2 |
| 9 | đã đóng ở vòng 2 | P2 |
| 10 | đã đóng ở vòng 2 | P2 |
| 11 | đã đóng ở vòng 2 | P2 |
| 12 | đã đóng ở vòng 2 | P2 |
| 13 | đã đóng ở vòng 2 | P2 |
| 14 | đã đóng ở vòng 2 | P3 |
| 15 | đã đóng ở vòng 2 | P3 |
| 16 | đã đóng ở vòng 2 | P3 |
| 17 | đã đóng ở vòng 2 | P3 |
| 18 | đã đóng ở vòng 2 | P3 |
| 19 | đã đóng ở vòng 2 | P3 |
| 20 | đã đóng ở vòng 2 | P3 |
| 21 | đã đóng ở vòng 2 | P3 |
| 22 | đã đóng ở vòng 2 | P3 |
| 23 | đã đóng ở vòng 2 | P3 |
| 24 | đã đóng ở vòng 2 | P3 |

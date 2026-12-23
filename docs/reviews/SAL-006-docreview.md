# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-CHANGES** (vòng 5: 0 P1 · 7 P2 · 6 P3)

> Phần đổi v1.8 → v1.9 áp đúng `SAL-006-arch` §9 S1–S19, `D-609`, `D-650`…`D-654`; sáu câu `AQ` có nhãn "chờ người ký G2". Chưa trình ký được vì:
> bốn chỗ tài liệu nói hai điều khác nhau về tiền (#1, #2, #6, #7), hai chỗ chặn hoàn tiền mới không có mã lỗi và test (#3, #5),
> và bảng "Thay đổi v1.9" bỏ sót hai thay đổi hành vi mà người ký cần thấy (#4).

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2823 dòng, v1.9) |
| Ngày · vòng | 23/12/2026 · vòng 5 (chỉ phần đổi so với `origin/tich-hop/gd3-3` = v1.8 người ký 22/12/2026) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `git diff -U0 origin/tich-hop/gd3-3` (mọi hunk) + quanh hunk: dòng 76–96, 111–118, 145–262, 340–535, 635–752, 762–812, 845–905, 930–990, 1036–1052, 1074–1174, 2783–2819; `SAL-006-arch.md` toàn văn (519 dòng); `decisions.md` `D-135`, `D-609`, `D-650`…`D-655`, `D-565`; `bien-ban-duyet-gd3-3-2026-12-22.md` toàn văn; `shp-002` :753–758, :775–783, `TC-32` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 23/23 BR có test, mục đối chiếu dòng 2789) · `check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → 1847 link + 4521 backtick, 0 chết |

graph: `codegraph_explore "Order.Chuyen Order.ChuyenKetThuc Order.ChuyenDoiSoat OrderStateMachine NhanHienThi TaoBangCanh LaHapThu TinhTrangThaiSuyRa OrderReturnService HuyAsync NhanHangAsync ChuyenDonAsync"` → guard chéo trục `Order.cs:651-661`; `HuyAsync` không đổi trục 4 (`OrderReturnService.cs:188-204`); nhận đủ ⇒ đơn `Returned` ngay (`:265-268`).
graph: `codegraph_explore "DonHangAppService.TraHangAsync DonHangController.TraHang OrderStatusAppService.RequestReturnAsync ApproveReturnAsync OrderReturn.GhiNhanHoanTien OrderReturn.Dong"` → `TraHangAsync` một nơi gọi (nút MVC), không đụng `ReturnedQuantity`; `GhiNhanHoanTien` chỉ kiểm `> 0` và gán `RefundMethod` (`OrderReturn.cs:303-318`); `Dong` cho đóng cả khi `NotReturned` (`:291`).
graph: `codegraph_explore "OrderReturnService.TaoPhieuAsync OrderReturnService.NhanHangAsync DonHangAppService.TraHangAsync ChuyenKetThuc ReturnRequested ReturnApproved Returned"` → tạo phiếu chỉ chặn đơn `Cancelled` (`:95-98`), không so `PayloadHash` (`:82-91`).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So từng cạnh §3.1–§3.3 mới với BR-009/010/015, §1 bước 9–11, §5.1, §8, §12, TC-13…TC-22, TC-43, TC-50…TC-53. Grep chữ cũ `RowVersion`, `Messaging:0002`, `/api/app/returns`, `RawResponseMasked`, `Q17 mở`: chỗ còn lại là lịch sử hoặc đã có câu dẫn (:369) | 3 phát hiện (#1, #2, #6) |
| D2 chéo tài liệu / code / D-xx | Đối chiếu §9 S1–S19 của arch từng dòng; bảng `ShipmentReturnedEto` §7.2 ↔ `D-651` (2)(4) ↔ `shp-002` §7.1 :753–:780 ↔ cạnh `OrderStateMachine.cs:119`, `:123`, `:158-160`: khớp. HTTP §6.2/§12 ↔ `D-654`, `eCommerceHttpApiHostModule.cs:584-591`: khớp. `Messaging:0001` = `PayloadConflict` (`MessagingErrorCodes.cs:14`): đúng. CHECK trần `S5` (`PaymentHubDbContextModelCreatingExtensions.cs:50-59`): có thật. `B1`/`B2` ↔ `LOY-001-arch` §3.1 :133–:134: khớp. `Status = 5` là `Closed` (`OrderReturn.cs:9-17`): đúng. CR-3 dẫn sang `sal-003` §3.2: khớp | 3 phát hiện (#7, #9, #11) |
| D3 cơ chế thực thi | Với mỗi luật mới: tìm mã lỗi + TC. Có đủ: cạnh #6/#9/#10/#11 (TC-50), cờ cổng (TC-51), `AttemptNo` (TC-52), index/CHECK (TC-53), map HTTP (TC-49), DLQ (TC-47), A7 (TC-48), lệch chéo (TC-42 xii). Thiếu: guard "hàng đã về", chặn phiếu cũ | 2 phát hiện (#3, #5) |
| D4 SQL chạy được | Không có khối `sql`; đã chạy các biểu thức CHECK/index nội tuyến của §5.1 trên PostgreSQL 17 bằng bảng tạm trong `BEGIN … ROLLBACK`: 4 CHECK và index `NULLS NOT DISTINCT WHERE "Status" IN (0,3)` tạo được; dòng mở thứ hai cùng phiếu với `TenantId NULL` bị chặn; chứng từ toàn dấu cách bị chặn, **ký tự tab lọt qua** | 1 phát hiện (#10) |
| D5 test/probe/tệp có thật | `ShipmentDeliveryEtos.cs:70-91`, `INotificationEvent.cs:31`, `20261222161346_Added_ShippingHub_Cod.cs:113`, `OrderReturnAppService.cs:124`, `:128`, `DonHangAppService.cs:198`, `:273-447`, `OrderStatusAppService.cs:76`: đúng dòng. Số ca §14.1 đếm được 53, khớp §14.3 | 1 phát hiện (#12) |
| D6 nhãn tin cậy | Phần chưa có code đều ghi "kế hoạch" + lát; CHECK mới ghi "chưa chạy" (nay đã chạy, xem D4); `[x]` ở §14.4 cho `ShipmentReturnedEto` đúng với code | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mục đối chiếu có hàng cho `D-168`/`D-490`, `D-609`, `D-651`…`D-654`. Rà nhãn chờ ký: mọi dòng ghi "Có" ở bảng §15.4 đều có `AQ`, `D-xx` hoặc mã S của arch; so thêm cột "Ai" và guard của bản v1.8 để tìm thay đổi không ghi | 3 phát hiện (#4, #8, #13) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | BR-010 (dòng 117) ↔ §3.3 #9, TC-16, TC-50 (i) | BR-010: "chỉ được tạo **lần thử mới** khi lần trước kết luận `Failed`". Nhưng cạnh mới #9 cho hoàn một phần `Succeeded` rồi về `Pending`, và TC-16 hoàn tiếp 40 % sau 60 %, tức `AttemptNo + 1` sau một lần **`Succeeded`**. Code theo đúng chữ BR-010 thì phiếu hoàn một phần không hoàn nốt được | Sửa BR-010: lần mới được tạo khi lần trước `Failed` (và còn lượt qua cổng) **hoặc** `Succeeded` mà tổng còn thiếu; **cấm** khi lần trước `Processing`/`Unknown` |
| 2 | P2 | §5.1 `OrdRefunds.Method` (dòng 407), `EvidenceReference` (dòng 412) ↔ TC-19, arch §5.5 | `Method` ghi "**copy từ `OrdReturns.RefundMethod`**". v1.9 cho một phiếu có cả lần tay lẫn lần qua cổng (TC-19: "hoàn tay 3 lần rồi hoàn qua cổng lần đầu"). Copy từ phiếu thì: phiếu `Original` hoàn tay ⇒ `Method = 0`, CHECK `CK_OrdRefunds_HoanTay_CoChungTu` không chặn; phiếu đã là `Manual` rồi hoàn qua cổng ⇒ CHECK chặn nhầm; và không đếm được "`Failed` qua cổng" | Đổi thành: `Method` đặt theo **thao tác** (hoàn tay = `Manual`, qua cổng = `Original`), không copy từ phiếu; dòng 412 ghi "bắt buộc khi `Method = Manual`" |
| 3 | P2 | §3.3 #2 (dòng 242), dẫn lại ở #7 | Guard mới "`GoodsStatus = Received` khi `RequireGoodsReceipt`" không có mã lỗi: cột "Nếu guard sai" chỉ có `0015`/`0008`/`0007`, §6.2 và §12 cũng không có hàng "hoàn tiền khi hàng chưa về". Không TC nào kiểm; TC-21 chỉ kiểm **đóng** phiếu | Ghi mã (đề nghị nhãn `0011` = `Sales:0010` + `lyDo`), thêm hàng §12, thêm một ca (vd TC-50 (vii)): hoàn tay khi `Awaiting`/`PartiallyReceived` ⇒ NÉM, 0 `OrdRefunds` |
| 4 | P2 | §15.4 bảng "Thay đổi v1.9" (dòng 1150–1174) ↔ §3.3 #2/#7, §3.1 #6 | Bảng này là chỗ người ký đọc, nhưng thiếu hai thay đổi so với v1.8, cũng không có nhãn hay `D-xx`: (a) hoàn tiền phải chờ hàng về (guard ở #3; v1.8 #2 chỉ đòi đã thu tiền + trần); (b) **bỏ Job** khỏi cột "Ai" ở §3.1 #6 (v1.8 "Nhân viên · **Job**"), §3.3 #2 và #7 (v1.8 "Kế toán · Job"), tức hệ thống không còn tự đóng phiếu, tự hoàn hay tự thử lại | Thêm hai dòng "Có — chờ ký cùng G2" vào bảng, hoặc gộp rõ vào dòng 6 và dòng 9 với đủ số mục |
| 5 | P2 | §11 "Backfill trong `Up()`" (dòng 851), `AQ7` | "phiếu cũ còn mở (2 cột phân bổ `NULL`) **bị chặn hoàn tiền và đóng**" chỉ có ở §11. Guard §3.1 #6, §3.3 #2/#11, bảng mã §6.2, §12 đều không nhắc; không TC. Code theo §3 thì phiếu có số tiền tính sai (F18) vẫn hoàn được | Thêm điều kiện này vào guard §3.1 #6, §3.3 #2 và #11 (nhãn chờ `AQ7`), chọn mã lỗi, thêm hàng §12 và một TC |
| 6 | P2 | Ghi chú §3.2 (dòng 233) ↔ §3.3 #10/#11, §3.1 #6 | Ghi chú: job `NotReturned` "chuyển `RefundStatus` sang `NotRequired` **và** để con người quyết định **đóng**/huỷ". Bảng v1.9 chỉ cho `Pending → NotRequired` khi **từ chối/huỷ phiếu** (#10) hoặc khi kế toán chốt có lý do (#11); #6 không cho đóng khi `NotReturned`; arch §5.5 ghi "`NotReturned` không đóng được, chỉ huỷ". Lát `W30-2h` làm job theo ghi chú sẽ NÉM ở bảng cạnh | Sửa ghi chú: job chỉ đổi `GoodsStatus`; `RefundStatus` giữ `Pending`; người chỉ **huỷ** được, và huỷ mới đưa về `NotRequired` (#10) |
| 7 | P2 | §11 "Ảnh hưởng dữ liệu cũ" (dòng 860) ↔ arch §10.1 `AQ7` nhóm 3, `D-653` (5) | Dòng này còn ghi "`ReturnedQuantity` backfill = `0` (**an toàn: chưa có RMA**)". Arch và `D-653` nói ngược: đơn từng trả một phần bằng `TraHangAsync` có `ReturnedQuantity = 0` nên phiếu mới cho trả lại phần đó, "có thể **hoàn tiền thừa**", và "không có gì chặn". Tài liệu người ký không nhắc nhóm này ở đâu (grep "nhóm 3" = 0) | Bỏ chữ "an toàn"; ghi ba nhóm dữ liệu cũ của `AQ7`, nêu nhóm 3 phải xử lý xong trước phát hành |
| 8 | P3 | A7 (dòng 115), TC-48 ↔ `D-653` (1) | Thiếu nhánh "đơn đã `Returned` gọi lại ⇒ 0 ghi, giữ nguyên". Đơn `Delivered` + `Returned` khớp cả "đã giao ⇒ NÉM" lẫn nhánh này | Thêm một câu vào A7 và một ca vào TC-48 |
| 9 | P3 | §7.2 bảng `ShipmentReturnedEto` (dòng 642–648), TC-47 | Một đơn có thể khớp hai hàng: trục 1 còn `AwaitingPickup`/`OutForDelivery` nhưng trục 4 đã `Returned` (trả hết bằng đường cũ, A7) hoặc đã huỷ. Xét hàng 1 trước thì `Order.Chuyen` NÉM `0006` và bị hiểu là "thử lại" | Ghi "xét `IsCancelled`/trục 4 **trước**"; thêm ca này vào TC-47 |
| 10 | P3 | §5.1 `CK_OrdRefunds_HoanTay_CoChungTu`, `CK_OrdRefunds_ThanhCong_CoBangChung`; §15.4 dòng 8 | "chứng từ toàn khoảng trắng bị chặn" chưa đúng hẳn: `btrim` mặc định chỉ cắt dấu cách, giá trị là một ký tự tab chèn được (đã chạy). CHECK thứ hai nhận `EvidenceReference` toàn dấu cách khi `Method = 0` | Ghi "toàn dấu cách"; hoặc dùng `"EvidenceReference" ~ '\S'` ở cả hai CHECK |
| 11 | P3 | §5.1 bảng ràng buộc ("liệt kê hết") ↔ arch §4 | Thiếu `CK_OrdReturnLines_Snapshot_HopLe` (`ReturnedBeforeQuantity + Quantity <= OrderLineQuantitySnapshot`) mà arch đưa vào cùng migration; TC-53 cũng không kiểm | Thêm một hàng ở §5.1 và một ca ở TC-53 |
| 12 | P3 | ADR-11 (`Order.cs:632`), F16 (`Order.cs:612-638`), §8.3 #3 | Số dòng cũ; Q17 cùng tài liệu đã dùng `Order.cs:651-661`. Nhánh `tu == den` nay ở `Order.cs:671` | Cập nhật số dòng |
| 13 | P3 | TC-50 (iii) | Một ô gộp bốn kết quả "lần lượt …"; không nói `Failed → NotRequired` và `Failed → Succeeded` của #11 có được kiểm không | Tách hoặc ghi thêm hai ca từ `Failed` |

## Không kiểm được

- Không đọc phần không đổi từ v1.8 (theo lời gọi); kết luận vòng 4 cho phần đó giữ nguyên.
- `CK_OrdReturns_Dong_TienDaXong` và các CHECK khác chạy trên bảng tạm, chưa chạy trên bảng thật cùng backfill.
- Số lượng dữ liệu cũ của ba nhóm `AQ7`: chưa đếm (cũng ghi rõ ở arch §10.1).
- Hành vi inbox khi handler NÉM mãi (`D-639`): dẫn lại, không đo ở vòng này.
- Không chạy `dotnet test` (phần đổi chỉ là tài liệu).

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–4 nằm ở bản trước của tệp này trong git (bản trên `origin/tich-hop/gd3-3`); ở đây chỉ giữ trạng thái từng mục.

### Vòng 4 (18/12/2026, v1.8 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 5 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — `D-565` đính chính `D-136` (1) (`decisions.md:593`) | P3 |
| 2 | đã đóng — Q19 (dòng 1091) đứng sau Q18 (dòng 1090) | P3 |
| 3 | đã đóng — Q17 hệ quả (1) ghi "kế hoạch `D-123`, chưa có code" | P3 |
| 4 | đã đóng — Q19 ghi `Order:*` ngoài phạm vi; §12 tách HTTP theo từng mã (`D-654`) | P3 |
| 5 | đã đóng — heading ghi "cập nhật 23/12/2026" | P3 |

### Vòng 3 (21/11/2026, v1.7 — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 5 P3)

| # vòng 3 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 4 (đơn vị đếm bút toán) | P2 |
| 2 | đã đóng ở vòng 4 (HTTP `Sales:0010`/`0011`) | P2 |
| 3 | đã đóng ở vòng 4 | P3 |
| 4 | đã đóng ở vòng 4 | P3 |
| 5 | đã đóng ở vòng 4 | P3 |
| 6 | đã đóng ở vòng 4 | P3 |
| 7 | đã đóng ở vòng 5 — `D-565` | P3 |

### Vòng 2 (21/11/2026, v1.6 — kết luận lúc đó DOC-CHANGES, 1 P1 · 3 P2 · 9 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 3 (`D-139`); phần đơn vị đếm đóng ở vòng 4 | P1 |
| 2 | đã đóng ở vòng 3 phần mã (`D-140`); phần HTTP đóng ở vòng 4 | P2 |
| 3 | đã đóng ở vòng 3 | P2 |
| 4 | đã đóng ở vòng 3 phần tài liệu; dòng đính chính đóng ở vòng 5 (`D-565`) | P2 |
| 5–13 | đã đóng ở vòng 3 (chỗ dẫn cũ của #6 đóng ở vòng 4) | P3 |

### Vòng 1 (v1.3 — trạng thái chốt ở vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–3 | đã đóng ở vòng 2 | P1 |
| 4 | đóng ở vòng 3 phần mã; phần HTTP đóng ở vòng 4 | P2 |
| 5–13 | đã đóng ở vòng 2 | P2 |
| 14–24 | đã đóng ở vòng 2 | P3 |

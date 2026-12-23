# Doc review — SAL-003 CR-2 (`D-609`) và CR-3 (`D-135`, `D-652`)

**VERDICT: DOC-OK** (vòng 1 của CR-2/CR-3: 0 P1 · 2 P2 · 4 P3)

> CR-2 đúng hai điểm người đã ký ở `D-609`, không vượt. CR-3 khớp `D-135`, `D-652`, arch S18 và code; mọi chỗ đổi hành vi có nhãn "chờ ký (`AQ1`)".
> Hai P2 nên sửa trước khi trình ký: cột HTTP của `Order:0001`/`0006` trái `D-654` (#1), và ngoại lệ còn lại của BR-016 chưa ghi (#2).

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-003-state-machine-4-truc.md` (1197 dòng) — chỉ CR-2 (§3.1), CR-3 (§3.2) và các chỗ kèm (Q8, Q9, Q11, mục đối chiếu) |
| Ngày · vòng | 23/12/2026 · vòng 1 (nhánh `feat/gd3-wp30-rma`, `W30-1`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `git diff -U0 origin/tich-hop/gd3-3` (mọi hunk) + quanh hunk: dòng 101, 198–339, 585–586, 640–660, 824–832, 885–895, 946–977, 1045, 1082–1085, 1119–1120, 1146–1173, 1185–1197; `SAL-006-arch.md` toàn văn; `decisions.md` `D-135`, `D-609`, `D-650`, `D-652`, `D-653`, `D-654`, `D-655`; biên bản 22/12/2026 |
| Máy | `check-feature-doc.ps1 -WP14` → **exit 0** (22/22 BR có test, mục đối chiếu dòng 1185) ⇒ nợ `SAL-003-Q8` đã trả đúng `D-633` · `check:mermaid` → 215 khối, 0 lỗi · link → 0 chết |

graph: `codegraph_explore "Order.Chuyen Order.ChuyenKetThuc Order.ChuyenDoiSoat OrderStateMachine NhanHienThi TaoBangCanh LaHapThu TinhTrangThaiSuyRa OrderReturnService HuyAsync NhanHangAsync ChuyenDonAsync"` → guard chéo trục `Order.cs:651-661` chỉ miễn `Payment`; trục 4 có đúng 7 cạnh; `LaHapThu` `:243-245`; `ChuyenDonAsync` bỏ qua khi trùng đích `OrderReturnService.cs:358-361`.
graph: `codegraph_explore "DonHangAppService.TraHangAsync DonHangController.TraHang OrderStatusAppService.RequestReturnAsync ApproveReturnAsync OrderReturn.GhiNhanHoanTien OrderReturn.Dong"` → hai method cũ đổi trục 4 không kiểm phiếu (`OrderStatusAppService.cs:149-220`), chỉ `OrderStatusApiHopDongTests` phụ thuộc; `TraHangAsync` tự đi 3 cạnh, không qua `OrderReturnService` (`DonHangAppService.cs:411-440`).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | CR-2 so với D10, L6, BR-012, hàng 19/24/30, TC-07: BR-012 chỉ nói trục kết thúc nên không bị trái; hàng 30 giữ. CR-3 so với sơ đồ trục 4, hàng 25–34, §6.1, §6.2, §16.2 #4, TC-24, TC-34…TC-37: cùng một nội dung. TC-35 `Open → Open` ⇒ `0001`: đúng (`tu == den`, `Order.cs:671`) | 2 phát hiện (#2, #4) |
| D2 chéo tài liệu / code / D-xx | `D-609`: đúng hai điểm. `D-135`: đủ 2 cạnh, ánh xạ chặt, cấm `PartiallyReturned → Open`, `HUY_TRA`; lệch chéo do `HuyAsync` tự so — khớp `sal-006` §3.1 #4/#5 và TC-42 (xii). `D-652` (1)(2): ném sau kiểm quyền, trước khi đọc đơn, cùng commit với cửa sổ. Hàng 28 khớp `OrderReturnService.cs:265-268` và `sal-006` §1 bước 9, §3.1 #6. `D-650` (3)(4) ở TC-29/Q9; `D-655` (1) ở Q11 + câu dẫn. `Order:0010` = `TrangThaiCanDuongKhac` (`OrderErrorCodes.cs:52`) | 1 phát hiện (#1) |
| D3 cơ chế thực thi | CR-2 (a) TC-31/TC-32, (b) TC-33; CR-3 (a) TC-34/TC-35 + `sal-006` TC-42, (b) TC-37, (c) TC-36; cửa sổ sau khi dời: `sal-006` TC-02/TC-44 | 0 phát hiện |
| D4 SQL chạy được | Phần đổi không có SQL hay lệnh | không có khối sql — 0 phát hiện |
| D5 test/probe/tệp có thật | Có thật: `OrderRowVersionModelTests.RowVersion_PHAI_la_concurrency_token`, `Wp05DonHangNhanhTests.Nhan_hien_thi__mot_nhan_tu_4_truc`, `OrderStateMachineTests.Tra_toan_bo__Open_sang_Returned__Status_Returned`, `OrderStatusApiHopDongTests`. Tab "Thành công" gồm `ReturnRejected` (`OrderAppService.cs:83-89`): đúng. Số ca §14.1 đếm được 37, khớp §14.3 | 0 phát hiện |
| D6 nhãn tin cậy | Phần chưa code ghi ⬜ + "kế hoạch WP-30"; ca chưa có ghi "qa viết ở `W30-4`"; BR-019 ghi rõ "chưa đạt" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mỗi cạnh mới có guard, actor, mã lỗi; mục đối chiếu có `D-08`, `D-17`, `D-31`, `D-609`, `D-135`, `D-652`; Mermaid không `;` | 3 phát hiện (#3, #5, #6) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §6.2 hàng `Order:0001`, `Order:0006` và §12 (dòng 640–660, 885–895) ↔ `D-654` (4), `sal-006` §6.2/§12 | Bảng còn ghi HTTP `409` cho `0001`/`0006`, trong khi hàng `0010` vừa thêm ngay dưới ghi `403` "không map". Host chỉ map `Order:0013` (`eCommerceHttpApiHostModule.cs:584-591`) nên `0001`/`0006` thật ra `403`; `sal-006` ghi `403`. Hai tài liệu trình ký cùng lúc nói ngược nhau; `qa`/FE theo `sal-003` sẽ viết sai. Lệch có từ trước, CR làm lộ ra | Thêm một ghi chú dưới bảng §6.2 và ở §12: "đích `409`; hôm nay `403` vì Host chưa map, không map ở WP-30 — `D-654` (4); đọc `error.code`" |
| 2 | P2 | §3 hàng 25, 26; BR-016; §3.2 "Còn ngoài CR-3" ↔ `sal-006` A7, `D-653` (2) | Sau CR-3, hàng 25 đòi đơn `Delivered` và hàng 26/BR-016 đòi có phiếu trả. Nhưng `AQ10` (a) **giữ** `TraHangAsync` cho đơn **chưa giao**, và đường đó đi cả ba cạnh không có phiếu. §3.2 chỉ nói "việc chặn đường này chờ `AQ10`", nên đọc như sẽ chặn hết. Ai đưa guard hàng 25 vào máy trạng thái sẽ làm mất lối duy nhất đưa hàng về kho của đơn chưa giao | Ghi ngoại lệ vào §3.2: nếu ký `AQ10` (a), `TraHangAsync` còn được đi 25 → 26 → 28 cho đơn chưa giao, trả hết, không phiếu; nêu ở ghi chú hàng 25/26 |
| 3 | P3 | §16 bảng as-built, hàng "Setting" (dòng 1148) | Còn ghi `ReturnWindowDays` "cưỡng chế ở `RequestReturnAsync`", trong khi §16.2 #4 đã có câu CR-3 | Thêm "CR-3 (⬜ chờ ký): dời sang tạo phiếu" |
| 4 | P3 | §3 hàng 32 ↔ hàng 28 | Hàng 28 bỏ actor "Job" theo code; hàng 32 (cùng thao tác nhận hàng) vẫn ghi "Nhân viên kho · Job". Code chỉ có `NhanHangAsync` do nhân viên gọi | Bỏ "Job" ở hàng 32, hoặc ghi lý do khác nhau |
| 5 | P3 | §9 (dòng 828–829) | Hai quyền `Return.Request`/`Return.Approve` còn nhãn "⬜ đề xuất" và chỉ gắn với hai method cũ; code đã có quyền (`OrderStatusAppService.cs:149`, `:202`) và `sal-006` §9 ghi "đã có" | Đổi nhãn; ghi "sau CR-3 dùng thật ở API phiếu trả" |
| 6 | P3 | TC-34 (ii), hàng 34 | Hàng 34 đòi "chưa có lần hoàn tiền **nào**"; `sal-006` §3.1 #5 đòi "chưa có lần hoàn tiền `Succeeded`" và chặn `Processing`/`Unknown`/`Failed` bằng `0012` | Dùng cùng một câu, hoặc chỉ dẫn sang `sal-006` §3.1 #5 |

## Không kiểm được

- Phần `sal-003` ngoài hunk: không đọc toàn văn theo lời gọi.
- §3 trục 1 còn 9 giá trị: nợ `Q11` (`D-655`), không tính vào CR.
- Bên gọi ngoài repo của `/api/app/order-status/request-return` và `approve-return`: chưa đo (`D-652` cũng ghi vậy).
- HTTP `403` suy từ bảng `options.Map` của Host, chưa gọi API thật.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

| # | Trạng thái | Ghi chú |
|---|---|---|
| — | không có | Bản đầu cho CR-2/CR-3. CR-1 ở `docs/reviews/SAL-003-cr1-docreview.md`; phát hiện nợ có sẵn của CR-1 (`Q8`) đã đóng: lệnh exit 0 |

# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 14: 0 P1 · 0 P2 · 18 P3)

> Phần thêm ở `W30-3` khớp code `4672fdf3`…`2ace0bac` và khớp `D-676`…`D-680`. §3.3 (luật tiền đã ký) không có dòng nào đổi. §10 của SRS và §7 của arch không mâu thuẫn. Ba P3 mới (#1–#3), 15 P3 còn từ vòng trước; không mục nào chặn đóng `W30-3`.
> `SAL-006-arch.md` có verdict riêng ở [SAL-006-arch-docreview.md](SAL-006-arch-docreview.md).

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (v1.12, bổ sung sau khi ký, đồng bộ N306) |
| Ngày · vòng | 26/12/2026 · vòng 14 (chỉ phần đổi chưa commit: `git diff -- docs/features/sales/`, HEAD `2ace0bac`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk (so theo từ) + dòng 1–30, 225–275, 355–392, 540–690, 880–960, 1240–1290, 2930–3076. `decisions.md`: `D-675`…`D-680` nguyên văn |
| Máy | `check-feature-doc.ps1 -WP14`: đạt, 16/16 mục, 23/23 BR có test · `check:mermaid`: 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1`: đạt (1903 link + 4541 backtick, 0 chết) |

graph: `codegraph_explore "OrderReturnAppService TaoPhieuAsync LaySoDonAsync ToDtoAsync OrderReturn NhanHang"` → mọi đường trả `OrderReturnDto` đi qua `ToDtoAsync`, số đơn một truy vấn cho cả trang; `NhanHang` NÉM khi `NotReturned`/`Waived`, sau nhánh gửi lại đợt cũ; `TaoPhieuAsync` không kiểm danh mục lý do: khớp §5.1, §6.1, §15.3 #11, §36.
graph: `codegraph_explore "OrderReturn ChotTienHoan availableReturnActions returnCreateBlock warehouseChoices collectionState isPartiallyRefunded"` → `ChotTienHoan` không đòi hàng về; điều kiện hiện nút, nhãn hoàn một phần, chọn kho và cảnh báo thu tiền khớp §10.
graph: `codegraph_explore "WarehouseAppService GetListAsync DoiSoatAppService DanhDauDaXuLy Inventory.Default Authorize"` → route kho đòi `Inventory.Default` ở `WarehouseAppService.cs:30`: khớp §9, §10.
graph: `gitnexus context WarehouseAppService` → có trong chỉ mục nhưng trễ 907 commit; kết luận dựa trên codegraph và đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §10 với §3.3 #2/#7/#11, §5.1, §6.1, §9, §15.3, §15.4, §36; so §10 với arch §7 theo từng màn. Tìm mọi chỗ nhắc `W30-3` để bắt chữ "kế hoạch" còn sót | 2 phát hiện (#2, #3) |
| D2 chéo tài liệu / code / D-xx | Từng khoản "Tài liệu" của `D-676` (3), `D-677` (1), `D-678` (1), `D-679` (3), `D-680` (4): đủ. Đọc `order-return.ts`, `order-return-actions.ts`, `order-return-create.ts`, năm component, trang chi tiết, câu chữ trong `vi.json`, `PaymentStatus` | 9 phát hiện (#1, #4, #5, #8, #10, #11, #12, #14, #15) |
| D3 cơ chế thực thi | `D-676`, `D-677`, `D-678` (vế FE), `D-679`, `D-680`: đều có ca vitest hoặc xUnit. Vế server của `D-678` chưa có gì chặn, tài liệu ghi đúng là nợ trước release | 3 phát hiện (#6, #9, #16) |
| D4 SQL chạy được | Phần đổi không có khối `sql`, `bash`, `powershell` | 0 phát hiện |
| D5 test/probe/tệp có thật | `OrderReturnSoDonNgayTaoTests`, ca `NotReturned` ở `OrderReturnNhanHangTests`, số đơn qua HTTP và giữa hai tenant ở `SalesOrderReturnHostTests.Http.cs`, ba tệp vitest: có thật, đúng như §36 ghi; `order-return.ts:31` đúng dòng | 1 phát hiện (#7) |
| D6 nhãn tin cậy | §36 ghi đúng phần chưa có: ca trình duyệt, so ảnh, ca vai không có quyền kho | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Chống trùng khi tạo phiếu, đọc hỏng thì báo rõ, đếm khác dòng hiển thị: đạt. Bảng đối chiếu thiếu dòng | 3 phát hiện (#13, #17, #18) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | Dòng 11 "Phiên bản / ngày"; mục đối chiếu Nhanh, dòng 3033, 3035 và bảng | **Mới một phần** (gộp #8 của vòng 13). Danh sách `D-xx` dừng ở `D-675`, thiếu `D-672` và `D-676`…`D-680`; tiêu đề ghi cập nhật 25/12; dòng 11 không nói có năm quyết định mới chờ xác nhận. §15.4 thì đủ | Thêm `D-672`, `D-676`…`D-680` vào danh sách và bảng, đổi ngày thành 26/12/2026; dòng 11 thêm một vế dẫn §15.4 |
| 2 | P3 | Bảng đối chiếu, hàng `D-669` (dòng 3068) | **Mới.** Ghi "Web Admin — kế hoạch `W30-3`", trong khi ô số chứng từ đã có ở `ReturnActionForms.tsx` và §36 ghi đã làm | Đổi sang "✅ code `W30-3`" |
| 3 | P3 | §6.1 dòng cuối đoạn hai trường mới; §10 | **Mới.** §6.1 nói tên kho "FE đọc từ API có sẵn (§10)", nhưng §10 chỉ nhắc kho ở form tạo phiếu. Kho trên chi tiết phiếu đọc ở đâu và hiện gì khi đọc hỏng thì chỉ arch §7 ghi | Thêm ở §10: chi tiết phiếu hiện tên kho từ `GET /api/app/warehouse`; đọc hỏng hoặc không thấy kho ⇒ 8 ký tự đầu của mã |
| 4 | P3 | §6.2 dòng 637 và hàng `Sales:0010` thay `0004` (dòng 651) | Còn từ vòng 13 #2. Hàng `0004` nói thiếu `Disposition` ⇒ `409` có mã; bỏ trống trường này qua API v1 thì `[ApiController]` chặn trước bằng `400` không mã (suy từ khai báo kiểu, **chưa đo**). Danh sách "Gồm" thiếu độ dài tối đa của `reasonCode` 64, `reasonText` 512, `idempotencyKey` 256 | `qa` đo một `POST …/receipt` không có `disposition`. BA ghi rõ hai ca và thêm ba giới hạn độ dài |
| 5 | P3 | `XC-005` §5.1 (dòng 193) và bảng nơi phát (dòng 574) | Còn từ vòng 13 #4. `messaging_inbox_failed_total` có nơi phát thứ hai (`OrderShipmentReturnedHandler`, nhãn `module`, `reason`); registry vẫn ghi nhãn `eventName` và một nơi phát | Sửa hàng này: nhãn `module`, `reason`; thêm nơi phát ở Sales |
| 6 | P3 | TC-57 (dòng 1090), §36 "Chưa làm" | Còn từ vòng 13 #5. `D-674` ⑥ giao `qa` `W30-4` một ca `InboxProcessor` thật trên PostgreSQL. Arch §11 có ghi, SRS thì không | Thêm vế "Chưa có: `W30-4`" vào TC-57 hoặc một gạch đầu dòng ở §36 |
| 7 | P3 | §0 dòng 49; §8.5 dòng 863, 868; §14.3 dòng 1154, 1155 | Còn từ vòng 13 #7. Số dòng của `eCommerceMetrics.cs` đã lệch; §14.3 ghi `[Authorize]` ở `:15` (nay `:25`) và `DbSet` ở `:217-225`, trong khi §11 ghi `:270-278` | Dẫn theo tên thay cho số dòng |
| 8 | P3 | §15.1 Q17 (dòng 1198) | Còn từ vòng 13 #9: CR-2 vẫn ghi "kế hoạch code `W30-2a`" trong khi đã có code | Đổi sang "✅ `W30-2a`" |
| 9 | P3 | §11 nhóm 4 (dòng 953) | Còn từ vòng 13 #10: 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`"; ca đổi từ `Restock` sang `Damaged` thì `OnHand` đã đủ, bù cả hai là thừa | Thêm một câu cho ca này; danh sách hiện cả ba số: đã nhận, `CustomerReturn`, `DamagedIn` |
| 10 | P3 | §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) | Còn từ vòng 13 #11: luật "dòng `0` + `Unset` hoặc không gửi vẫn là khớp" ghi nguồn `D-661`, nhưng `D-661` chỉ nói về form và controller | Ghi nguồn là "cách hiểu `D-137` (5) theo code" |
| 11 | P3 | §8.3 #1 (dòng 820), TC-08 (ii) (dòng 1041) | Còn từ vòng 13 #12: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 12 | P3 | §1 BR-022 (dòng 117) | Còn từ vòng 13 #13: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 13 | P3 | `sal-003` cạnh 5 | Còn từ vòng 13 #14, ngoài phần sửa: chưa nói đơn có khách bị chặn khi ghi sổ hỏng hoặc khác `VND`, chưa nói phải đi qua `OrderFulfillmentTransition` | Thêm một câu dẫn về BR-023 của `sal-006` |
| 14 | P3 | §7.1 (dòng 686), §36 (dòng 2986) | Còn từ vòng 13 #15: `EventId` "trùng dòng `OrdReturnHistory`" thiếu ngoại lệ. Đợt nhận tiếp mà vẫn chưa đủ thì phát ETO nhưng không có dòng lịch sử | Thêm "khi lần đổi có dòng lịch sử" |
| 15 | P3 | §6.2 `Money:0001` (dòng 676) | Còn từ vòng 13 #16: phiếu và giao dịch khác tiền tệ ⇒ `Money:0001` cho **cả** hoàn tay lẫn qua cổng, SRS chỉ ghi hoàn tay | Ghi "hoàn tay (`W30-2e`) hoặc qua cổng (`W30-2f`)" |
| 16 | P3 | §11, §36 (dòng 2938) | Còn từ vòng 13 #17: hai việc `ops` trước phát hành (đếm đơn có từ 2 giao dịch đã thu; liệt kê dòng `PayRefunds` chưa rõ) chưa có hàng ở §11. Câu "Còn chờ" vừa viết lại vẫn thiếu việc đếm đơn khác `VND` (§15.3 #6) và nợ `SAL-003-Q9` | Thêm hai hàng ở §11; bổ sung hai mục vào câu ở §36 |
| 17 | P3 | §3.3 #6 (dòng 250) | Còn từ vòng 13 #18: cột "guard sai" ghi `0009`, nhưng job chưa có kết quả thì bỏ qua, 0 ghi, không ném | Đổi thành "chưa có kết quả ⇒ job bỏ qua, 0 ghi" |
| 18 | P3 | §11 hàng "Seed" (dòng 949) | Còn từ vòng 13 #19, nay rộng hơn: vai khác `admin` cần được cấp `Return.View` và tuỳ vai `Inventory.Default` trước phát hành. R11 của arch đã đủ, §11 chưa dẫn tới | Thêm một câu dẫn R11 của arch |

## Không kiểm được

- Không chạy được `dotnet test`, `pnpm test` (hook của vai này chỉ cho đọc): đã đọc tên và thân test, chưa thấy exit code. ORCH xác nhận bằng log.
- #4: thân lỗi khi bỏ trống `disposition` chưa đo qua HTTP.
- Vai không có quyền xem kho: chưa có ca chạy thật (`D-679` giao `W30-4`); đã đọc nhánh code đọc hỏng.
- Phần không đổi giữ kết luận của các vòng trước, không đọc lại toàn văn theo lời gọi.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–13 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục. "Nay là #n" là số của vòng ngay sau đó.

### Vòng 13 (25/12/2026, đồng bộ `W30-2g`, `W30-2h` — kết luận lúc đó DOC-OK, 0 P1 · 1 P2 · 18 P3)

| # vòng 13 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — dòng 11, §15.4 và bảng đối chiếu đã trỏ `D-675` | P2 |
| 2 | còn — nay là #4 | P3 |
| 3 | đã đóng — `shp-002` dòng 758 và 1369 ghi consumer `ShipmentReturnedEto` đã có | P3 |
| 4 | còn — nay là #5 | P3 |
| 5 | còn — nay là #6 | P3 |
| 6 | đã đóng — §36 "Chưa làm" có lớp bọc DLQ chung (`D-639` (2)), ghi chặn release | P3 |
| 7 | còn — nay là #7 | P3 |
| 8 | còn — nay là #1 | P3 |
| 9 | còn — nay là #8 | P3 |
| 10 | còn — nay là #9 | P3 |
| 11 | còn — nay là #10 | P3 |
| 12 | còn — nay là #11 | P3 |
| 13 | còn — nay là #12 | P3 |
| 14 | còn — nay là #13 | P3 |
| 15 | còn — nay là #14 | P3 |
| 16 | còn — nay là #15 | P3 |
| 17 | còn — nay là #16 | P3 |
| 18 | còn — nay là #17 | P3 |
| 19 | còn — nay là #18 | P3 |

### Vòng 12 (25/12/2026, đồng bộ `W30-2f` — kết luận lúc đó DOC-OK, 0 P1 · 1 P2 · 14 P3)

| # vòng 12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — arch §5.8 có câu mã tương quan mỗi lượt, §11 có hàng `D-666`; code và test đã có | P2 |
| 2 | đã đóng — DTO có `gatewayRefundAttemptsExhausted`, §6.1 và §10 dùng nó | P3 |
| 3 | còn — nay là #8 | P3 |
| 4 | còn — nay là #7 | P3 |
| 5 | còn — nay là #9 | P3 |
| 6 | còn — nay là #11 | P3 |
| 7 | còn — nay là #10 | P3 |
| 8 | còn — nay là #12 | P3 |
| 9 | còn — nay là #13 | P3 |
| 10 | còn — nay là #14 | P3 |
| 11 | còn — nay là #15 | P3 |
| 12 | đã đóng — §6.2 ghi `400` không mã cho chứng từ và lý do quá dài | P3 |
| 13 | còn — nay là #16 | P3 |
| 14 | còn — nay là #17 | P3 |
| 15 | còn — nay là #18 | P3 |

### Vòng 11 (25/12/2026, đồng bộ `W30-2e` — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 14 P3)

Bảng này đã ghi lại số theo vòng 13.

| # vòng 11 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — nay là #9 | P3 |
| 2 | còn — nay là #11 | P3 |
| 3 | còn — nay là #10 | P3 |
| 4 | còn — nay là #12 | P3 |
| 5 | còn — nay là #13 | P3 |
| 6 | đã đóng ở vòng 12 | P3 |
| 7 | còn — nay là #14 | P3 |
| 8 | còn — nay là #15 | P3 |
| 9 | đã đóng ở vòng 12 | P3 |
| 10 | đã đóng ở vòng 13 | P3 |
| 11 | còn — nay là #16 | P3 |
| 12 | đã đóng ở vòng 12 | P3 |
| 13 | còn — nay là #17 | P3 |
| 14 | còn — nay là #7 | P3 |

### Vòng 1–10

Mọi P1 và P2 của vòng 1–10 đã đóng. Các P3 còn mở của những vòng này đều nằm trong bảng vòng 11 ở trên.

| Vòng | Ngày, bản | Kết luận lúc đó |
|---|---|---|
| 10 | 25/12/2026, đồng bộ `W30-2d` | DOC-OK, 0 P1 · 0 P2 · 13 P3 |
| 9 | 25/12/2026, v1.12 làm rõ chữ | DOC-OK, 0 P1 · 0 P2 · 8 P3 |
| 8 | 24/12/2026, v1.12 làm rõ chữ | DOC-OK, 0 P1 · 2 P2 · 6 P3 |
| 7 | 23/12/2026, v1.12 | DOC-OK, 0 P1 · 0 P2 · 2 P3 |
| 6 | 23/12/2026, v1.11 | DOC-CHANGES, 0 P1 · 3 P2 · 5 P3 |
| 5 | 23/12/2026, v1.9 | DOC-CHANGES, 0 P1 · 7 P2 · 6 P3 |
| 4 | 18/12/2026, v1.8 | DOC-OK, 0 P1 · 0 P2 · 5 P3 |
| 3 | 21/11/2026, v1.7 | DOC-OK, 0 P1 · 2 P2 · 5 P3 |
| 2 | 21/11/2026, v1.6 | DOC-CHANGES, 1 P1 · 3 P2 · 9 P3 |
| 1 | v1.3 | có 3 P1, đã đóng ở vòng 2 |

# Review code `SAL-006` lát b/3 (Application, Contracts, PaymentHub, Loyalty, Inventory, Customers) — 26/12/2026

- Nhánh: `feat/gd3-wp30-rma` · gốc `origin/tich-hop/gd3-3` · head `bd16d6c7`
- Phạm vi: `modules/Sales/eCommerce.Sales.Application`, `modules/Sales/eCommerce.Sales.Application.Contracts`, `modules/PaymentHub`, `modules/Loyalty`, `modules/Inventory`, `modules/Customers`. 36 tệp, 2.531 dòng thêm và 271 dòng bớt, 0 migration.
- SRS: [sal-006](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) §1, §3.2, §7, §8, §9, §15 · [SAL-006-arch](../features/sales/SAL-006-arch.md) §1.2, §2, §5.8, §8 · [testplan](../tests/SAL-006-testplan.md) · [lát a](SAL-006-a-review.md)
- Cách làm: đọc code và test. **Không** chạy build hay test ở lượt này; số đo trong testplan là của `qa`.
- Ngoài lát này chỉ đọc `OrderReturnService.cs`, `OrderReturn.cs`, `Order.cs` và form tạo phiếu của Web Admin để xác nhận phát hiện.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Ranh giới module | Không có tham chiếu ngược về app; Sales gọi `Inventory`, `PaymentHub`, `Loyalty` chỉ qua Contracts; `Customers` đọc Sales chỉ qua `ISalesCustomerTurnoverReader`. Cổng nội bộ đều `[RemoteService(IsEnabled = false)]`, gồm `CustomerReturnGateway` và `PosStockGateway` vừa bịt |
| A. Đường cũ | `RequestReturnAsync`, `ApproveReturnAsync` luôn ném `Order:0010`; `TraHangAsync` chặn đơn đã giao và chặn trả một phần (`D-652`, `D-653`). Nhập kho hai lần cho đơn `ReturnConfirmed` (đường cũ rồi `HOAN-…`, hoặc ngược lại) bị `Order:0006` và nhánh `Returned` chặn |
| B. Hoàn qua cổng | Chuẩn bị và commit, gọi cổng ngoài transaction đúng một lần, rồi mới ghi kết quả. Hết giờ, cổng ném, hoặc từ chối không kèm mã đều ra `Unknown`; người dùng ngắt kết nối không huỷ được việc ghi kết quả; ghi hỏng thì giữ `Processing`, không gửi lại |
| B. Hoàn tay | Giữ khoá `payments:refund:*` tới hết UoW, đọc giao dịch sau khi có khoá, kiểm tiền tệ, dòng chưa rõ và trần. Lỗi ở `PaymentHub` làm cả lần hoàn rollback |
| B. Nhập kho | Mỗi đợt tối đa hai chứng từ, cùng UoW với phiếu; gửi lại đợt thì 0 lời gọi cổng; hàng lỗi ghi cặp `CustomerReturn` + `DamagedIn` trong một lần ghi sổ, dùng lại dòng tồn vừa tạo. Khoá SKU nhả sau mỗi lần ghi sổ nên hai nhánh cùng SKU không tự khoá nhau |
| B. Sổ khách | Mọi lần vào `Delivered` qua `OrderFulfillmentTransition`; dấu đã ghi sổ nằm trên đơn và lưu cùng UoW; đảo sổ cùng UoW với đóng phiếu. Khách bị chặn không làm hỏng bước đảo |
| B. Handler vận đơn | UoW mới có transaction; guard và đơn commit cùng nhau; đổi đúng tenant khi đọc đơn; lỗi tất định ra một dòng DLQ, ghi DLQ hỏng thì ném. Đơn ở các trạng thái handler nhận đều đã xuất kho từ bước xác nhận nên không thiếu bút toán |
| B. Job | Đối soát chỉ hỏi, không gửi lệnh hoàn; mỗi dòng một UoW; khoá và guard theo tenant; lỗi một dòng không chặn dòng khác. Lưu ý #2 |
| B. Sự kiện | 6 ETO là thông báo, phát qua outbox trong UoW, mang tenant, phiên bản và mã tương quan đã cắt |
| C. Quyền | `[Authorize]` cấp class và từng method khớp SRS §9; truy vấn giữ tenant filter, chỉ hai hàm liệt kê tenant của job tắt filter và chỉ lấy `TenantId`. DTO không trả con trỏ nội bộ `PayRefunds:…` |
| D. Test | Handler, hai job, port, cổng kho và sổ khách đều có ca; negative control `2h-NC-1`…`9`, `4x-NC-11`, `12`, `15` đột biến đúng code của lát này, có dòng đỏ rồi xanh. Thiếu ca của #1 và #2 |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:154-160`; chỗ ném: `modules/Inventory/eCommerce.Inventory.Application/CustomerReturnGateway.cs:95-99` | **Tạo và duyệt phiếu không kiểm kho nhận, tới lúc nhận hàng mới biết kho đã ngừng dùng, và lúc đó không có lối ra.** Phiếu không đổi được kho. Kho không mở lại được: `Warehouse.KichHoatLai` (`StockDocument.cs:52`) chỉ có test gọi, API chỉ có tạo, liệt kê và ngừng dùng | **Kịch bản A (qua màn hình):** kho của đơn đã ngừng dùng; CSKH không có quyền `Inventory.Default` nên form không đọc được danh sách kho và lấy thẳng kho của đơn (`OrderReturnPanel.tsx:48-51`, `D-679`). Phiếu tạo được, duyệt được, khách gửi hàng. Ngày thứ 10 kho bấm nhận ⇒ lỗi "Kho đã NGỪNG dùng". Huỷ phiếu để tạo lại thì bị `Return:0005` vì cửa sổ đổi trả 7 ngày đã qua ⇒ hàng ở shop mà không ghi được kho, cũng không hoàn được tiền. **Kịch bản B:** đã nhận đợt 1, kho bị ngừng dùng, đợt 2 bị chặn; phiếu `PartiallyReceived` không huỷ được (`OrderReturn.cs:266`), không đóng được, không hoàn được. Gọi thẳng API với GUID bất kỳ cũng tạo được phiếu. **Mức:** không sai số tiền hay tồn, nhưng chặn vĩnh viễn việc nhập kho và hoàn tiền của phiếu | (a) Kiểm kho tồn tại và đang hoạt động ở `TaoPhieuAsync` và `DuyetAsync`, qua một method đọc thêm ở Contracts của `Inventory` (Sales không có quyền `Inventory.Default`), dùng lại mã `KhoNgungHoatDong`; thêm ca kho ngừng dùng và kho không có. (b) Cho kịch bản B: mở API gọi `KichHoatLai`, hoặc chặn ngừng dùng kho còn phiếu trả chưa nhận đủ. Nếu chưa làm (b) thì ghi nợ trước release kèm chủ và câu đếm cho `ops` |
| 2 | P3 | `modules/Sales/eCommerce.Sales.Application/ReturnOverdueJob.cs:131-141` | Job quá hạn bỏ qua kết quả của guard, nên lượt bị ngắt giữa chừng thì mất cả ngày mà không có log | **Kịch bản:** máy chủ khởi động lại khi job đang quét. Bản ghi `ReturnExpire:{tenant}:{ngày}` đã commit ở `DangXuLy` và còn hiệu lực 7 ngày (`IdempotencyGuard.cs:119-122`). Mọi nhịp giờ còn lại trong ngày trả `DangXuLy`; job không đọc kết quả, ghi "xong nhịp, 0 lỗi". Hôm sau khoá mới nên tự chạy lại, chỉ trễ. `ReturnRefundReconcileJob.cs:157-162` có log ca này, job quá hạn thì không | Đọc kết quả guard, log `Warning` khi `LaLoi`, như job đối soát |
| 3 | P3 | `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:59-67` | `GetListAsync(orderId)` lọc phiếu theo đơn nhưng vẫn tải **mọi** dòng trả và **mọi** lần hoàn của shop; phần lần hoàn là mới thêm | **Kịch bản:** shop có 50.000 dòng trả; mở màn `/TraHang` của một đơn có 1 phiếu (`TraHangController.cs:62`) ⇒ đọc hết hai bảng vào bộ nhớ mỗi lần mở. Kết quả đúng, chỉ chậm dần | Lọc theo `ids` của phiếu như `GetPagedAsync` ở `:115-122` |
| 4 | P3 | `modules/Sales/eCommerce.Sales.Application/SalesWorkersOptions.cs:8-12` | Cờ `Sales:Workers:Enabled` mặc định tắt, không có trong tệp `appsettings*.json` nào và `docs/ops` chưa nhắc tới, trong khi arch R12 dựa vào danh sách phát hành của `ops` | **Kịch bản:** triển khai theo tài liệu hiện có ⇒ worker không chạy ⇒ phiếu quá hạn không bao giờ thành `NotReturned`; dấu hiệu duy nhất là một dòng `Warning` lúc khởi động. Môi trường dev cũng chưa từng chạy hai worker này | Thêm mục bật cờ vào tài liệu triển khai `SAL-006` ở `dong-wp`; cân nhắc bật ở `appsettings.Development.json` như `ShippingHub:Workers` |

`graph: codegraph_explore "Warehouse YeuCauDangHoatDong IsActive WarehouseAppService SetActive ngừng hoạt động kho"` → `YeuCauDangHoatDong` chỉ được gọi ở `StockPostingService`, `PosStockGateway`, `StockDocumentAppService`, `CustomerReturnGateway` và một nơi nữa trong `Inventory`, không có đường nào từ tạo hay duyệt phiếu trả; `WarehouseAppService` chỉ có `GetListAsync`, `CreateAsync`, `NgungSuDungAsync`. Đối chiếu bằng `git grep KichHoatLai`: với kho, ngoài định nghĩa chỉ có `StockDocumentTests.cs:36`. Đã đọc `OrderReturnService.TaoTrongUowAsync` (`:157-222`) và `OrderReturn` (`:191`): chỉ kiểm `WarehouseId` khác rỗng.

Không nêu lại các nợ đã ghi: `HoanTienAsync` gọi thẳng có thể hoàn lần hai và nhả khoá trước commit (AQ11, R9); dòng hoàn chưa rõ không có lối ra (AQ12); đơn có hai giao dịch đã thu (AQ13); đơn có khách mà thiếu luật điểm hoặc khác `VND` không giao được (R1, `D-664`); khách chỉ gửi về một phần (AQ8, Q22); lỗi lạ ở handler chặn đầu inbox (R14); mất `ShipmentReturnedEto` (R6). P2 #1 của lát a cũng không nêu lại.

Phạm vi: diff của hàng vượt trần PR 600 dòng, đã ghi ở `handover-n306` §5 #11.

## Kết luận

0 P1 · 1 P2 · 3 P3. Phải sửa #1: phần (a) nhỏ và nên làm trong `W30-4`; phần (b) sửa ngay hoặc ghi nợ trước release. #2 đến #4 không chặn merge.

VERDICT: CHANGES

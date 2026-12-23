# `SAL-006` — Kiến trúc phần code còn lại (WP-30 / `W30-1`)

> Vai **ARCH**, phiên N296, chuỗi `gd3-3`, hàng `W30-1` (bước F2), nhánh `feat/gd3-wp30-rma`. **Vòng 1.**
> Gắn SRS [`sal-006-tra-hang-rma-hoan-tien.md`](./sal-006-tra-hang-rma-hoan-tien.md) **v1.8** (sau đây gọi **SRS**; chữ ký người: [biên bản 22/12](../../bien-ban-duyet-gd3-3-2026-12-22.md) dòng 11, Q17 = (a)).
> Mã **đỏ cứng**: thiết kế này do **người ký** (G2), không tạm duyệt. Chỗ lệch SRS liệt kê đích danh ở **§9**, việc cần người chọn ở **§10**. Tài liệu chỉ thiết kế: không code, không sinh migration, không sửa SRS.
> Quyết định áp dụng: `D-17`, `D-45`, `D-132`…`D-140`, `D-164`, `D-167`, `D-168`, `D-490`, `D-500`, `D-538`, `D-565`, `D-609` ([decisions](../../nhanh/decisions.md)). `D-136`/`D-138`/`D-565` là **TẠM CHỐT, chờ kế toán duyệt lô M4 trước release**; code theo giá trị đề xuất.
> Mọi `file:dòng` đọc trong phiên N296 bằng đồ thị + `Read`. Ghi **"chưa đối chiếu"** = chưa mở code hoặc chưa đo.
> 📄 `-arch` là tài liệu bổ trợ, ngoài mẫu 16 mục của `check-feature-doc.ps1 -WP14`.

graph: `codegraph_explore "OrdReturn OrderReturnAppService OrderReturnService ReturnStatus"` -> phiếu trả đã có 3 bảng + 9 method, chưa có trục tiền; `codegraph_explore "PaymentAppService RefundAsync PaymentTransaction RegisterRefund"` -> `HoanTienAsync` gọi cổng trong UoW, dòng `ChoXacNhan` không có đường sang `DaHoan`; `codegraph_explore "ILoyaltyEarnGateway ICustomerLedger …"` -> cổng chỉ có 3 method của Pos, Sales 0 lời gọi; `codegraph_explore "ICustomerReturnGateway StockPostingService DamagedIn"` -> cổng chỉ ghi `CustomerReturn`.

---

## 1. Tóm tắt cho người ký

1. **Phần đã có:** phiếu trả, 2 trục (vòng đời, hàng), giữ chỗ `ReturnedQuantity`, nhập kho `Restock`, màn MVC cũ. **Phần WP-30 làm:** sửa 5 lỗi F16–F20 + F7, thêm trục tiền và chứng từ hoàn, ghi/đảo sổ khách, API `v1` cho Web Admin.
2. **Tiền ra thật:** WP-30 chỉ mở **hoàn tay có chứng từ**. Hoàn **qua cổng** được dựng đủ máy trạng thái và test, nhưng **tắt mặc định**: hôm nay hệ thống chưa có đường nào xác nhận cổng đã trả tiền (§5.6).
3. **Một migration**, chỉ thêm (1 bảng, 8 cột). Không có việc phá huỷ.
4. **Ba chỗ code có sẵn mà SRS chưa nêu**, cần xử lý cùng WP: hai đường cũ đổi trục trả hàng **không qua phiếu** (§1.2 N1, N2) và khoá phân tán **nhả trước khi commit** (N3).
5. Người ký cần chọn **5 câu**: `AQ1`, `AQ3`, `AQ4`, `AQ7`, `AQ8` (§10). Bốn câu còn lại `decider` quyết được.

### 1.1 Còn thiếu gì — đo trên code N296

| Mã | Hiện trạng code | Bằng chứng | Lát |
|---|---|---|---|
| F7 | `PayloadHash` lưu nhưng không so; chỉ `TaoPhieuAsync` lấy khoá; 0 ETO | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:75-91` | 2b |
| F16 | Huỷ phiếu không đưa trục 4 về `Open`; chưa có 2 cạnh | `OrderReturnService.cs:188-204`; `modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs:184-203` | 2a |
| F17 | Đợt nhận 2 không nhập kho; gửi luỹ kế thay vì phần tăng; không gộp SKU | `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:102-119`; `modules/Inventory/eCommerce.Inventory.Application/CustomerReturnGateway.cs:45-54` | 2c |
| `D-132` | Hàng lỗi/trả NCC không ghi sổ kho | `OrderReturnAppService.cs:105-107` | 2c |
| F18 | `RefundAmount = (UnitPrice − Discount) × q` | `modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:382` | 2b |
| F19 | Tạo phiếu không kiểm "đã giao", "cửa sổ" (chỉ chặn `Cancelled`) | `OrderReturnService.cs:95-98` | 2b |
| F20 | Hoàn tay không trần, không chứng từ | `OrderReturn.cs:303-318` | 2e |
| Trục tiền | Không có `OrdRefunds`, `RefundStatus`, `TaxRefundedAmount` | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:270-275` (3 `DbSet`) | 2a, 2e |
| Port hoàn tiền | Chưa có `IPaymentRefundPort` | `modules/PaymentHub/eCommerce.PaymentHub.Application.Contracts/` | 2e, 2f |
| Sổ khách | Sales 0 lời gọi; chưa có cột dấu; cổng Loyalty chưa có B1/B2 | `modules/Loyalty/eCommerce.Loyalty.Application.Contracts/ILoyaltyEarnGateway.cs:15-47`; `modules/Sales/eCommerce.Sales.Application/OrderStatusAppService.cs:76-90` | 2d |
| `ShipmentReturnedEto` | Đã phát, Sales chưa nghe | `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentDeliveryEtos.cs:70` | 2h |
| Metric RMA | 0 tên | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:45` (Sales chỉ có 1 tên) | 2b, 2e, 2f |
| Job đối soát hoàn tiền | Chưa có | — | 2f |
| CR-2 `SAL-003` (`D-609`) | Chưa có trong code | `modules/Sales/eCommerce.Sales.Domain/Order.cs:651-661`; `OrderStateMachine.cs:349` | 2a |
| API `v1` | Không có route phiếu trả trong `schema.d.ts` | `src/eCommerce.HttpApi/Controllers/OrdersController.cs:43-101` | 2g |
| F2 | **Đã đóng:** CHECK trần `RefundedAmount <= Amount` có từ migration `S5` | `modules/PaymentHub/eCommerce.PaymentHub.EntityFrameworkCore/PaymentHubDbContextModelCreatingExtensions.cs:50-59` | — |

### 1.2 Phát hiện mới (SRS chưa có)

| # | Phát hiện | Hậu quả nếu bỏ qua | Xử lý |
|---|---|---|---|
| N1 | `RequestReturnAsync`/`ApproveReturnAsync` đổi trục 4 **không cần phiếu trả** (`OrderStatusAppService.cs:150-220`) | Đơn thành `ReturnRequested`, sau đó không tạo phiếu được nữa (`Order:0001`) | `AQ6` |
| N2 | `DonHangAppService.TraHangAsync` (đường cũ, màn MVC đang gọi) nhập kho và đưa đơn sang `Returned`, **không** đụng `ReturnedQuantity`, tiền hay sổ khách (`modules/Sales/eCommerce.Sales.Application/DonHangAppService.cs:273-447`) | Sau khi có sổ khách, đơn trả bằng đường này không đảo doanh số khách, không báo lỗi | `AQ6` |
| N3 | Khoá tạo phiếu nhả khi hàm trả về, còn transaction commit sau đó (`OrderReturnService.cs:77`) | Khoá không tuần tự hoá được; chỉ còn hàng rào DB | Giữ khoá tới hết UoW, khuôn `modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyUowLockHolder.cs:45-77` — lát 2b |
| N4 | Hoàn tiền qua VNPay luôn dừng ở `ChoXacNhan`; `GhiKetQua` chỉ có **một** nơi gọi, ngay sau lời gọi cổng (`modules/PaymentHub/eCommerce.PaymentHub.Application/PaymentAppService.cs:382`) | Phiếu hoàn qua cổng kẹt "chưa rõ" vĩnh viễn | `AQ4`, §5.6 |
| N5 | `HoanTienAsync` gọi cổng **trước** khi ghi dòng `PayRefunds`, trong UoW có transaction (`PaymentAppService.cs:332`, `:374-388`) | Tiến trình chết giữa chừng ⇒ không còn dấu vết yêu cầu đã gửi | Port ghi dòng trước (§3.1) |
| N6 | `CustomerReturnGateway` kế thừa `ApplicationService` và không tắt remote ⇒ có thể lộ route nhập kho không kiểm quyền (**chưa đo** bằng `tools/route-check.ps1`) | Người đăng nhập bất kỳ nhập kho khống | Gắn `[RemoteService(IsEnabled = false)]` + test, lát 2c |
| N7 | `ReturnNumber` sinh bằng `COUNT` phiếu trong ngày (`OrderReturnService.cs:106`) ⇒ hai đơn cùng lúc trùng số | `23505` ra `500` | Bắt theo tên `IX_OrdReturns_TenantId_ReturnNumber`, thử lại cả UoW một lần, lát 2b |
| N8 | `GhiNguoiDung` ghi đè người yêu cầu bằng người thao tác sau cùng (`OrderReturn.cs:320-324`) | Mất dấu "ai yêu cầu" | Bỏ ghi đè; người thao tác nằm ở `OrdReturnHistory` — lát 2b |

### 1.3 Phạm vi giao thêm từ `LOY-001` (`D-490`…`D-495`) — kiểm từng mục

| Mục | Thuộc WP-30? | Căn cứ |
|---|---|---|
| Hook `→ Delivered` + cột `CustomerLedgerPostedAtUtc` | **Có** (2d) | `D-490` (1)(a), `D-133` |
| Cổng `B1`, `B2` trên `ILoyaltyEarnGateway` | **Có** (2d) | `D-490` (1)(a); chữ ký ở [`LOY-001-arch.md`](../loyalty/LOY-001-arch.md) §3.1 |
| Đảo điểm khi đóng phiếu (`D-167`) | **Có** (2d) | như trên |
| `TC-14` (dấu Sales), `TC-51` của `LOY-001` | **Có** (2d + `W30-4`) | như trên |
| `BR-LOY-001-022`, `TC-32`, `TC-33` (Sales tự `void` lần tiêu điểm khi tạo đơn hỏng) | **Không làm được ở WP-30** | Sales không gọi `/redeem`; `LOY-001-arch` §8.2 #7 (a) cấm nối khi chưa có dòng `D-xx` (`D-500`). Không có bên gọi thì không có gì để bù ⇒ **giữ là nợ có chủ**, `qa` ghi vào testplan |
| `D-491`, `D-493`, `D-494`, `D-495` | **Không** | việc của Pos/Loyalty, đã xong ở WP-31 |

Hệ quả: SRS BR-023, §4.2, §7.4 đang ghi Sales gọi thẳng `ICustomerLedger`. `D-168`/`D-490` (mới hơn) **cấm** ⇒ thiết kế đi qua `B1`/`B2` (§9 S1).

### 1.4 Ngoài phạm vi

- Trả hàng tại quầy (`Pos`, `D-42`); hoá đơn điều chỉnh (`EINV-003`, Q5); báo cáo sau trả hàng (`REP-001`); đổi số lượng sang số lẻ (`D-134`).
- Webhook yêu cầu trả của sàn (A1, `TC-11`): **chưa có sự kiện nguồn** nào trong `ChannelHub`. WP-30 chỉ bảo đảm đường tạo phiếu nhận được `ActorType = MarketplaceWebhook` với khoá ổn định; `TC-11` kiểm ở tầng dịch vụ.
- Tự đưa đơn sang `Delivered` từ `ShipmentDeliveredEto`: việc của `SAL-003`. Khi làm, bắt buộc đi qua hàm ở §3.3.
- Điểm/nợ/tiêu điểm trên đơn Sales: `diemSuDung = noTang = 0` (`D-133`). Điểm **tích** do `B1` tính theo rule.

---

## 2. Ranh giới module

```
Sales.Application ──▶ Inventory / PaymentHub / Customers / ShippingHub .Application.Contracts   (đã có)
Sales.Application ──▶ Loyalty.Application.Contracts          (MỚI — chỉ ILoyaltyEarnGateway + record kết quả)
Customers.Application ──▶ Sales.Application.Contracts        (MỚI — chỉ ISalesCustomerTurnoverReader)
Loyalty.Application ──▶ Customers.Application.Contracts, Sales.Application.Contracts   (đã có)
src/eCommerce.HttpApi ──▶ Sales.Application.Contracts        (đã có)
```

**Đúng 2** `ProjectReference` mới. **Không vòng** (đọc csproj N296): `Loyalty.Application.Contracts` chỉ tham chiếu `Kernel`; `Sales.Application.Contracts` chỉ tham chiếu `Sales.Domain` + `Pricing.Application.Contracts`, không chạm `Customers`. Chiều ngược luôn là project `Application`, không phải `Contracts`.

| # | Luật | Cách giữ |
|---|---|---|
| B1 | Chủ bảng: `Sales` = `Ord*`; `PaymentHub` = `PayTransactions`, `PayRefunds`; `Inventory` = `Inv*`; `Loyalty` = `Loy*`; `Customers` = `Cus*`. **0** FK chéo module; `OrdRefunds.PaymentTransactionId`/`PaymentRefundId` là tham chiếu mềm | test reflection `HasOne` ngoài module = 0 |
| B2 | `modules/Sales/**`: **0** lời gọi `ICustomerLedger` (`D-168`, `TC-51` của `LOY-001`); **0** kiểu `PaymentTransaction`/`PaymentRefund` | test quét mã mới, khuôn `test/eCommerce.Tests/CrossCutting/SalesModuleKienTrucTests.cs:92-122` |
| B3 | Sales dùng Loyalty chỉ qua `ILoyaltyEarnGateway`; `Customers` dùng Sales chỉ qua `ISalesCustomerTurnoverReader` | test liệt kê đích danh, cùng khuôn |
| B4 | `modules/Sales/**` chỉ dùng namespace `ShippingHub.Events` (test có sẵn, `D-626`) ⇒ handler §5.7 so `StatusSource` bằng tên chuỗi, không `using` namespace enum | test có sẵn |
| B5 | Cổng/port **không** kế thừa `ApplicationService`, có `[RemoteService(IsEnabled = false)]` ⇒ 0 route | test kiến trúc + `route-check.ps1` |

Hai bảng hoàn tiền **không** trùng nghĩa (trả lời Q7 của SRS): `OrdRefunds` = chứng từ nghiệp vụ của phiếu trả, gồm cả hoàn tay cho đơn COD; `PayRefunds` = một lần hoàn trên một giao dịch cổng. Số "đã hoàn trên giao dịch" chỉ có ở `PayTransactions.RefundedAmount`.

---

## 3. Hợp đồng

### 3.1 `IPaymentRefundPort` — `PaymentHub.Application.Contracts`; bên gọi: `Sales`

| Method | Việc | UoW | Bên gọi |
|---|---|---|---|
| `Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId)` | Giao dịch **đã thu** của đơn: `PaymentTransactionId`, `ProviderCode`, `Currency`, `CollectedAmount`, `RefundedAmount`, `RefundableAmount`. Không có ⇒ `null`; nhiều hơn một giao dịch đã thu ⇒ NÉM (không đoán) | của bên gọi | 2e, 2f |
| `Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request)` | Thêm dòng `PayRefunds` `DaHoan` + `RegisterRefund` + `PaymentRefundedEto`. 0 lời gọi cổng | của bên gọi | 2e |
| `Task<Guid> PrepareAsync(GatewayRefundRequest request)` | Kiểm số dư, thêm dòng `PayRefunds` `ChoXacNhan`, trả `PaymentRefundId`. 0 lời gọi cổng | của bên gọi | 2f |
| `Task<PaymentRefundOutcomeDto> ExecuteAsync(Guid paymentRefundId)` | Gọi cổng **một** lần, ghi kết quả ở UoW riêng | ngoài transaction | 2f |
| `Task<PaymentRefundOutcomeDto> QueryAsync(Guid paymentRefundId)` | Đọc kết quả từ cổng; không xác định được ⇒ `Unknown` | ngoài transaction | 2f |

- `PaymentRefundOutcomeDto`: `PaymentRefundId`, `Status` (`Succeeded` · `Failed` · `Unknown`), `ProviderRefundId`, `FailureCode`. Ánh xạ: `DaHoan` ⇒ `Succeeded`; `TuChoi` ⇒ `Failed`; `ChoXacNhan` **và** `KhongXacDinh` ⇒ `Unknown`.
- Vì sao hoàn tay cũng qua port: số "còn hoàn được" phải trừ cả phần hoàn tay, nếu không lần hoàn qua cổng sau đó sẽ trả hai lần. Trục 2 của đơn vẫn chỉ đổi ở `OrderPaymentStatusHandler` (`modules/Sales/eCommerce.Sales.Application/OrderPaymentStatusHandler.cs:106-126`).
- Lõi hoàn tiền tách khỏi `PaymentAppService` thành lớp nội bộ không `[Authorize]`; `HoanTienAsync` gọi lại lõi đó (một luật, giữ `LuatGhiNhanHoanTien`). `PaymentHub`: **0** migration.

### 3.2 `ICustomerReturnGateway` — thêm 1 method (chủ `Inventory`)

`Task<Guid> NhapHangLoiKhachTraAsync(Guid warehouseId, string number, IReadOnlyCollection<(string Sku, int Quantity)> lines, DateTime atUtc, string? note = null)`

- Tạo **một** chứng từ `CustomerReturn` + ghi sổ ngay. Mỗi dòng sinh cặp `CustomerReturn` + `DamagedIn` trong **một** lần `GhiSoAsync`. Idempotent theo `number`; chứng từ đã có mà **không** thuộc nhánh hàng lỗi ⇒ NÉM. `number` phải kết thúc `-L`.
- Cách báo cho `StockPostingService` (`D-132`: 0 enum, 0 migration): thêm tham số tuỳ chọn cho `StockPostingService.GhiSoAsync` (`modules/Inventory/eCommerce.Inventory.Domain/StockPostingService.cs:58`), kế hoạch bút toán lấy từ hàm thuần mới trong `TinhButToanChungTu`. Tham số chỉ hợp lệ với `Type = CustomerReturn`, khác ⇒ NÉM. An toàn vì cổng tạo và ghi sổ trong cùng lời gọi, không có bản nháp chờ.
- `NhapHangKhachTraAsync` **không đổi** chữ ký.

### 3.3 Sổ khách: `B1`, `B2` và một hàm chuyển `Delivered`

- Thêm vào `ILoyaltyEarnGateway` đúng chữ ký `LOY-001-arch` §3.1: `GhiNhanDiemDonHangAsync(customerId, orderId, tienHang, diemSuDung, noTang, nguon)` và `GhiNhanDaoDiemTraHangAsync(customerId, orderId, returnId, T, V, vTruoc, noGiam, nguon)`. Hiện thực trong `LoyaltyEarnGateway`, dùng lại khuôn `A1`/`A3`.
- `Sales.Application`: lớp nội bộ `OrderFulfillmentTransition` là **cửa duy nhất** gọi `Order.ChuyenThucHien`. Vào `Delivered` + có khách + dấu `null` ⇒ gọi `B1` (`tienHang = Subtotal − DiscountTotal`, `nguon = "ORD:{Number}"`) rồi đặt `CustomerLedgerPostedAtUtc`, cùng UoW; `B1` ném ⇒ rollback. Hai nơi gọi hiện có đổi sang cửa này: `OrderStatusAppService.cs:76`, `DonHangAppService.cs:198`.
- Đóng phiếu: đơn có khách và dấu ≠ `null` ⇒ gọi `B2` với `T = Subtotal − DiscountTotal`, `V` = Σ tiền hàng của các phiếu **đã đóng** kể cả phiếu này, `vTruoc` = `V` không tính phiếu này, `noGiam = 0`, `nguon = "RMA:{ReturnNumber}"`. Tiền hàng của phiếu = Σ `RefundAmount` − `TaxRefundedAmount`. Chống trùng: `Closed` là hấp thụ + unique `LoyLedgerEntries`.
- `ISalesCustomerTurnoverReader.GetAsync(Guid customerId)` → `(decimal PostedAmount, decimal ReversedAmount)`, khai ở `Sales.Application.Contracts`, chỉ đọc, 0 kiểm quyền. Bên gọi: `CustomerAppService.GetDoiChieuSoDuAsync` (`modules/Customers/eCommerce.Customers.Application/CustomerAppService.cs:1092-1124`), thêm hai vế đơn Sales (`D-133` (6)); công thức POS giữ nguyên.

### 3.4 Sự kiện (`Sales.Application.Contracts/Events`)

6 ETO của SRS §7.1: `OrderReturnRequestedEto`, `OrderReturnApprovedEto`, `OrderReturnRejectedEto`, `OrderReturnReceivedEto`, `OrderReturnedEto`, `RefundIssuedEto`.

- Tất cả là **thông báo** (`INotificationEvent`): mọi trường là cột ghi cùng transaction, mất sự kiện không mất dữ liệu (khuôn `D-628`). Test reflection giữ danh sách trường đóng. Bên nhận ra quyết định tiền (`REP-001`, `ACC-001`, `EINV-003`) phải có đường đọc lại — nợ có chủ của từng bên (`D-538`).
- Phát trong UoW đổi trạng thái, `useOutbox: true`. Mỗi ETO có `EventId`, `ReturnId`, `AggregateVersion`, `CorrelationId`, `TenantId`. `OrderReturnReceivedEto` ghi rõ trong chú thích: **cấm** ghi kho từ sự kiện này.
- WP-30 không có bên nhận nào cho 6 ETO. SRS đã ký danh sách này nên vẫn phát; không thêm trường ngoài §7.1.

### 3.5 API, quyền, Setting, metric

**API:** controller mới `OrderReturnsController`, `[Route("api/v1/order-returns")]`, `[Authorize]` cấp class, uỷ quyền 1:1 cho `IOrderReturnAppService` (giữ tên method tiếng Việt có sẵn). App service gắn `[RemoteService(IsEnabled = false)]` để không còn route quy ước thứ hai.

| Route | Method app service | Quyền |
|---|---|---|
| `GET /` (phân trang + lọc 3 trục, đơn, khoảng ngày) | `GetPagedAsync` (mới) | `Orders.Return.View` |
| `GET /{id}` · `GET /{id}/history` | `GetAsync` · `GetHistoryAsync` (mới) | `Orders.Return.View` |
| `POST /` · `POST /{id}/cancel` | `TaoPhieuAsync` · `HuyAsync` | `Orders.Return.Request` |
| `POST /{id}/approve` · `/reject` | `DuyetAsync` · `TuChoiAsync` | `Orders.Return.Approve` |
| `POST /{id}/receipt` | `NhanHangAsync` + `ReceiptRevision` bắt buộc | `Orders.Return.Receive` |
| `POST /{id}/refund/manual` | `GhiNhanHoanTienAsync` + `AttemptNo`, `EvidenceReference` | `Orders.Return.RefundManual` |
| `POST /{id}/refund/settle` | `ChotTienHoanAsync` (mới, chờ `AQ3`) | `Orders.Return.RefundManual` |
| `POST /{id}/refund` | `HoanQuaCongAsync` (mới, tắt mặc định) | `Payments.Refund` |
| `POST /{id}/close` | `DongAsync` | `Orders.Return.Approve` |

- Quyền mới: 3 (`Return.Receive`, `Return.View`, `Return.RefundManual`), khai ở **cả** hằng `src/eCommerce.Domain.Shared/eCommerceConsts.cs:99` và provider. Đóng phiếu hôm nay dùng `Orders.Manage`; SRS §9 không gán quyền cho việc này (§9 S9).
- Setting mới, khai cạnh `Orders.ReturnWindowDays` (`shared/eCommerce.Kernel/Settings/ChinhSach.cs:55`): `Orders.ReturnDeadlineDays` = 14, `Returns.RequireGoodsReceipt` = `true`, `Returns.MaxRefundAttempts` = 3, `Returns.GatewayRefundEnabled` = **`false`**. Chuỗi không đọc được ⇒ dùng mặc định + log `Warning`; riêng `GatewayRefundEnabled` ⇒ coi là tắt.
- Metric: 4 tên của SRS §8.5 vào `eCommerceMetricNames` + instrument + cập nhật `XC-005` §5.1 (BA).

### 3.6 Mã lỗi

| Mã | HTTP | Ném khi |
|---|---|---|
| `eCommerce:Return:0002` | `409` | xung đột phiên bản phiếu (`AbpDbConcurrencyException` lúc lưu) |
| `0005` | `409` | đơn chưa giao, thiếu mốc giao, quá cửa sổ |
| `0007` | `409` | vượt số đề nghị còn lại của phiếu **hoặc** số còn hoàn được của giao dịch |
| `0008` | `409` | hoàn qua cổng khi không có giao dịch đã thu |
| `0009` | `502` | cổng không rõ kết quả: **commit `Unknown` rồi mới ném** |
| `0010` | `400` | đủ `MaxRefundAttempts` lần `Failed` qua cổng |
| `0012` | `409` | đóng/huỷ phiếu khi tiền chưa ngã ngũ |
| `0013` | `400` | hoàn tay thiếu chứng từ |
| `0015` *(mới, ngoài SRS)* | `409` | hoàn qua cổng khi `GatewayRefundEnabled = false` |
| `eCommerce:Sales:0010`/`0011` | theo `AQ9` | giữ `D-140`; các nhánh sai `ReceiptRevision`/`AttemptNo`, đợt rỗng cũng dùng `0010` + `lyDo` |
| `eCommerce:Messaging:0001` | `409` (đã map) | cùng `IdempotencyKey` khác nội dung. SRS ghi `0002` là **sai mã**: `0002` = đang xử lý (`modules/Messaging/eCommerce.Messaging.Domain/Idempotency/MessagingErrorCodes.cs:14-17`) |

Map ở Host cạnh `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:587-591`. Tên unique/CHECK mới khai ở bộ lọc vi phạm ràng buộc để không ra `500` (chỗ khai — chưa đối chiếu).

---

## 4. Schema và migration

**Một** migration `Added_Sales_ReturnRefunds`, EF sinh, ở lát `W30-2a`. **Một chủ migration**; các lát sau 0 migration.

| Bảng (chủ `Sales`) | Thay đổi | Chi tiết |
|---|---|---|
| `OrdRefunds` | **bảng mới** | `Id`, `TenantId`, `ReturnId` (FK trong module, `Restrict`), `AttemptNo int`, `Amount numeric(18,4)`, `Currency varchar(8)`, `Status int`, `Method int`, `ProviderCode varchar(32) NULL`, `MerchantReference varchar(64)`, `ProviderRefundId varchar(128) NULL`, `PaymentTransactionId uuid NULL`, `PaymentRefundId uuid NULL`, `IdempotencyKey varchar(256)`, `EvidenceReference varchar(128) NULL`, `FailureCode varchar(64) NULL`, `FailureReason varchar(2048) NULL`, `OccurredAtUtc timestamptz`, `CorrelationId varchar(64)`, cột tạo (`CreationTime`, `CreatorId`), `RowVersion` = `xmin` |
| | 4 UNIQUE `NULLS NOT DISTINCT` | `IX_OrdRefunds_TenantId_ReturnId_AttemptNo` · `IX_OrdRefunds_TenantId_IdempotencyKey` · `IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId` `WHERE "ProviderRefundId" IS NOT NULL` · `IX_OrdRefunds_TenantId_ReturnId_Open` = `(TenantId, ReturnId) WHERE "Status" IN (0,3)` (đang chạy/chưa rõ) |
| | 3 CHECK | `CK_OrdRefunds_Amount_Duong` (`"Amount" > 0`) · `CK_OrdRefunds_HoanTay_CoChungTu` (`"Method" <> 1 OR length(btrim(coalesce("EvidenceReference",''))) > 0`) · `CK_OrdRefunds_ThanhCong_CoBangChung` (`"Status" <> 1 OR "ProviderRefundId" IS NOT NULL OR "EvidenceReference" IS NOT NULL`) |
| | 1 INDEX | `(TenantId, Status, OccurredAtUtc)` cho job |
| `OrdReturns` | +3 cột | `RefundStatus int NOT NULL DEFAULT 0` · `TaxRefundedAmount numeric(18,4) NOT NULL DEFAULT 0` · `LastReceiptRevision int NULL` |
| | 1 CHECK, 1 INDEX | `CK_OrdReturns_Dong_TienDaXong` (`"Status" <> 5 OR "RefundStatus" IN (0,3)`) · `(TenantId, Status, GoodsStatus, RefundStatus)`; index 3 cột cũ giữ nguyên |
| `OrdReturnLines` | +4 cột | `OrderLineQuantitySnapshot int NOT NULL DEFAULT 0` · `ReturnedBeforeQuantity int NOT NULL DEFAULT 0` · `OrderDiscountAllocatedSnapshot numeric(18,4) NULL` · `OrderTaxAllocatedSnapshot numeric(18,4) NULL` |
| | 1 CHECK | `CK_OrdReturnLines_Snapshot_HopLe` (`"ReturnedBeforeQuantity" >= 0 AND "ReturnedBeforeQuantity" + "Quantity" <= "OrderLineQuantitySnapshot"`) |
| `OrdOrders` | +1 cột | `CustomerLedgerPostedAtUtc timestamptz NULL` |

- Enum lưu DB mới: `ReturnRefundStatus` = `NotRequired 0, Pending 1, Processing 2, Succeeded 3, Failed 4, Unknown 5`; `OrderRefundStatus` = `Processing 0, Succeeded 1, Failed 2, Unknown 3`. Số trong bộ lọc index/CHECK dựng từ enum, không gõ tay.
- `NULLS NOT DISTINCT` khai trong model bằng annotation `Npgsql:NullsDistinct` như migration `20261222161346_Added_ShippingHub_Cod.cs:113`; không cần SQL thô (SRS §11 Migration 2 đã cũ).
- Phiếu trả **không** thêm cột `RowVersion`: aggregate đã có `ConcurrencyStamp` của ABP.
- Hàng rào mới so với SRS §8.2: index `…_Open` khiến DB tự chặn lần hoàn thứ hai khi lần trước **chưa rõ kết quả**, kể cả khi mất Redis và bỏ qua tầng ứng dụng (ADR-08).

**Backfill trong `Up()`** (SQL, sau `AddColumn`, trước khi thêm CHECK, chạy lại được):

1. `OrderLineQuantitySnapshot = COALESCE(OrdOrderLines.Quantity, OrdReturnLines.Quantity)`; `ReturnedBeforeQuantity = 0`.
2. `RefundStatus`: phiếu `Rejected`/`Cancelled` ⇒ `NotRequired`; `Closed` ⇒ `Succeeded` nếu `RefundedAmount > 0`, ngược lại `NotRequired`; phiếu còn mở ⇒ `Pending`.
3. **Không** sửa `RefundAmount` cũ (F18) và **không** đặt dấu sổ khách cho đơn cũ. Phiếu cũ nhận ra bằng 2 cột phân bổ `NULL` (`AQ7`).

| Bước | Việc | Đường lùi |
|---|---|---|
| Expand | migration trên | `Down()` do EF sinh; chỉ dùng **trước** khi có dòng `OrdRefunds` thật |
| Migrate | backfill 1–2; đếm dòng trước/sau | chạy lại an toàn |
| Contract | **không có** trong WP-30 | — |
| Tắt không lùi schema | `Returns.GatewayRefundEnabled = false`; `Sales:Workers:Enabled = false`; gỡ route `refund*` | đổi cấu hình / revert lát, cột mới để nguyên |

🚨 `pg_dump` trước khi áp lên DB có dữ liệu, ghi đường dẫn vào handover. Áp bằng `DbMigrator` bản mới build rồi kiểm `__EFMigrationsHistory` và `indnullsnotdistinct` của 4 index. Test đếm phải đổi: `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs:261` `143L → 147L` + tên index đích danh; chạy **cả bộ** integration. Câu `INSERT` phiếu trả của `tools/kiem-e2e.ps1:1691` thiếu cột snapshot ⇒ vướng CHECK mới, phải sửa **cùng lát** (ORCH phân vai).

---

## 5. Luồng

### 5.1 Tạo phiếu (2b)

Thứ tự trong khoá `sales:return:{tenant}:{orderId}`, giữ tới hết UoW:

1. Tra `IdempotencyKey`: có ⇒ `PayloadHash` khác thì `Messaging:0001`, giống thì trả phiếu cũ với `AlreadyExists = true`. Mã băm thêm `WarehouseId` + `ReasonCode`; phiếu cũ băm theo công thức cũ ⇒ so cả hai công thức.
2. Đơn `Cancelled` ⇒ `Sales:0010`; đơn chưa `Delivered`, thiếu mốc giao hoặc quá cửa sổ ⇒ `0005`. Mốc giao lấy như `OrderStatusAppService.cs:169-186`. Kiểm trạng thái trục 4 để máy trạng thái ném `Order:0001`/`0006`.
3. Tính tiền bằng **hàm thuần** `ReturnRefundCalculator` ở `Sales.Domain`: phân bổ giảm/thuế cấp đơn trên **mọi** dòng (`MoneyAllocator`, thứ tự `OrderLine.Id`), rồi khuôn luỹ kế của BR-005. `RefundAmount = TienHang + Thue`; `TaxRefundedAmount = Σ Thue`. Dòng có `r0 > 0` mà snapshot cũ khác số vừa tính ⇒ NÉM.
4. `RefundStatus` ban đầu: Σ `RefundAmount` = 0 ⇒ `NotRequired`, còn lại ⇒ `Pending` (chờ `AQ3`).
5. Ghi phiếu, dòng, lịch sử, `ReturnedQuantity`, trục 4, ETO — một UoW.

### 5.2 Duyệt, từ chối, huỷ (2a, 2b)

- Khoá theo phiếu `sales:return:{tenant}:{returnId}` cho mọi thao tác sau khi tạo. Không lồng hai khoá của Sales (ADR-12). Khoá của module khác lấy bên trong theo thứ tự cố định `sales → inventory | payments | loyalty`.
- **Huỷ** (`D-135`, chờ `AQ1`): kiểm chưa nhận hàng, chưa có tiền hoàn/đang hoàn (`0012`) → `phieu.Huy` → nhả `ReturnedQuantity` → `Order.ChuyenKetThuc(Open, "HUY_TRA")`. Phiếu `Requested` đòi đơn `ReturnRequested`, phiếu `Approved` đòi đơn `ReturnApproved`; lệch ⇒ NÉM, rollback hết.
- Từ chối/huỷ khi `Pending` ⇒ `RefundStatus` về `NotRequired` trong cùng UoW, để danh sách "chờ hoàn" không còn phiếu chết.

### 5.3 Nhận hàng nhiều đợt (2c)

1. `ReceiptRevision == Last + 1` ⇒ áp; `== Last` và cùng số luỹ kế ⇒ trả DTO, 0 ghi, 0 gọi cổng; còn lại ⇒ NÉM.
2. Domain trả danh sách `(dòng, delta)`. Số luỹ kế giảm, đổi `Disposition`, mọi `delta = 0` ⇒ NÉM.
3. Gộp delta theo SKU trong từng nhánh. Có `Restock` ⇒ chứng từ `TH-{ReturnNumber}-{rev}`; có hàng lỗi ⇒ `TH-{ReturnNumber}-{rev}-L`. Thứ tự cố định `Restock` trước. Số dài hơn 64 ⇒ NÉM.
4. Gắn chứng từ vào dòng: `GanChungTuKho` giữ nguyên (chỉ `Restock`); thêm hàm riêng cho nhánh hàng lỗi.
5. Hai lời gọi cổng + gắn chứng từ + `LastReceiptRevision` cùng một UoW; lời gọi sau ném ⇒ cả đợt rollback.
6. Đơn sang `PartiallyReturned`/`Returned` **khi nhận hàng**, giữ `S14H` (§9 S4).

### 5.4 Máy trạng thái tiền (`OrderReturn.RefundStatus`)

| Từ → Sang | Ai | Điều kiện |
|---|---|---|
| `Pending`/`Failed` → `Processing` | kế toán | `GoodsStatus = Received` (khi `RequireGoodsReceipt`); trong trần |
| `Processing` → `Succeeded` | kế toán (hoàn tay) hoặc cổng | tổng đã hoàn = Σ `RefundAmount` (so `ToMinorUnits`) |
| `Processing` → `Pending` | như trên | lần này xong nhưng **còn thiếu** — cạnh mới, §9 S5 |
| `Processing` → `Failed` / `Unknown` | cổng | từ chối rõ / không rõ |
| `Unknown` → `Succeeded` / `Failed` / `Pending` | **chỉ** job, theo kết quả cổng | cấm suy đoán |
| `Pending`/`Failed` → `NotRequired` (chưa hoàn đồng nào) hoặc `Succeeded` (đã hoàn một phần) | kế toán "chốt tiền hoàn", bắt buộc lý do | cạnh mới, chờ `AQ3` |

`NotRequired`, `Succeeded` hấp thụ. Một chỗ khai cạnh, sai ⇒ NÉM. Mỗi lần đổi ⇒ 1 dòng `OrdReturnHistory` trục `Refund`.

### 5.5 Hoàn tay và đóng phiếu (2e, 2d)

**Hoàn tay**, một UoW: khoá phiếu → `AttemptNo` client gửi phải đúng `last + 1` (gửi lại cùng số, cùng nội dung ⇒ trả kết quả cũ; khác ⇒ NÉM) → thiếu chứng từ `0013` → trần phiếu `0007` → `GetRefundableAsync`:

- có giao dịch đã thu ⇒ trần thêm theo `RefundableAmount`, gọi `RecordManualAsync` (trục 2 của đơn đổi qua đường có sẵn);
- không có ⇒ chỉ trần phiếu, trục 2 **không** đổi, log `Warning`.

→ thêm `OrdRefunds` (`Manual`, `Succeeded`) → cập nhật `RefundedAmount`, `RefundStatus` → `RefundIssuedEto`.

**Đóng phiếu**, một UoW: `GoodsStatus = Received` (nếu không `Sales:0010`) và `RefundStatus ∈ {Succeeded, NotRequired}` (nếu không `0012`) → `B2` khi đủ điều kiện §3.3 → `Closed` → `OrderReturnedEto`. `NotReturned` **không** đóng được (code hiện cho đóng, `OrderReturn.cs:291`), chỉ huỷ. Phiếu cũ thiếu snapshot phân bổ ⇒ theo `AQ7`.

### 5.6 Hoàn qua cổng và job đối soát (2f) — tắt mặc định

1. `GatewayRefundEnabled = false` ⇒ `0015`, 0 ghi, 0 gọi.
2. UoW 1: `PrepareAsync` + `OrdRefunds` `Processing` + `RefundStatus Processing`, commit.
3. Ngoài transaction: `ExecuteAsync` đúng **một** lần, 0 retry. App service và action đều `[UnitOfWork(isTransactional: false)]`.
4. UoW 2: ghi kết quả. `Unknown` ⇒ commit rồi ném `0009`. Lần ghi lỗi ⇒ để `Processing`, job xử lý; **không** gọi cổng lại.
5. `ReturnRefundReconcileJob` + worker (sau cờ `Sales:Workers:Enabled`, nhịp 15 phút, khoá job + `SkipIfBusy`, từng tenant, mỗi dòng một UoW — khuôn `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitRetryJob.cs:39`): `Processing` quá 15 phút ⇒ `Unknown`; `Unknown` ⇒ `QueryAsync`; quá 24 giờ ⇒ log `Error` + `sales_refund_unknown_total`. Job **không bao giờ** gọi `ExecuteAsync`.

**Cấm bật cờ ở production** tới khi đủ ba điều kiện: (i) có tài liệu/sandbox VNPay xác nhận tham số `refund` và cách `querydr` trả kết quả hoàn; (ii) `QueryAsync` phân biệt được "đã trả tiền" (hôm nay luôn trả `Unknown`, vì chưa xác minh nên **không** suy từ `vnp_TransactionType`); (iii) người duyệt lối ra bằng tay cho `Unknown` quá hạn. Bằng chứng trong WP-30 là cổng giả ở `test/` (`TC-17`, `TC-19`).

### 5.7 `ShipmentReturnedEto` (2h, chờ `AQ5`)

Hàng hoàn do giao thất bại đã có đường riêng: trục 1 `Returning → … → Returned`, nhập kho bằng chứng từ `HOAN-{Number}` (`OrderStatusAppService.cs:345-376`). Tạo thêm phiếu RMA cho cùng lô hàng sẽ **nhập kho hai lần**. Vì vậy handler Sales:

- thiếu `ConfirmedAtUtc` hoặc `StatusSource` khác `Reconciliation`/`Manual` ⇒ từ chối, log `Warning` + metric, 0 ghi (`TC-12`);
- đơn `OutForDelivery`/`DeliveryFailed` ⇒ chuyển sang `Returning` (tác nhân `SystemJob`); kho vẫn xác nhận bằng tay để nhập hàng;
- đơn đã ở `Returning` trở đi ⇒ bỏ qua có log; trạng thái khác ⇒ log `Warning`, 0 ghi;
- 0 phiếu trả, 0 bút toán kho, 0 tiền. Guard + ghi trong một UoW, khuôn `modules/Sales/eCommerce.Sales.Application/OrderCodAdjustmentHandler.cs:51-85`. Mất sự kiện ⇒ nhân viên đổi trạng thái bằng tay (đường bắt kịp theo `D-538`).

---

## 6. Chia lát (mỗi lát ≤ ~600 dòng diff, không tính migration và test)

| Lát | Nội dung | Module chạm | TC chính (SRS) | Cỡ (ước đoán) |
|---|---|---|---|---|
| **`W30-2a`** nền + **migration** | `OrdRefunds`, 2 enum, 8 cột, CHECK/index/backfill, `DbSet`; bảng cạnh `RefundStatus`; mã lỗi + map Host; 3 quyền, 4 Setting; **CR-2** `SAL-003`; 2 cạnh + `HuyAsync` (sau `AQ1`); sửa `INSERT` E2E | Sales, `src/`, Kernel | 05, 06, 27, 30, 33 (DB), 42; `sal-003` 31–33 | ~550 |
| **`W30-2b`** tạo phiếu đúng | F18 (hàm thuần), F19, F7, giữ khoá tới hết UoW, khoá theo phiếu, `Return:0002`, N7, N8, chặn đường cũ N1/N2 (sau `AQ6`), 1 metric | Sales | 02–04, 08–10, 15, 23, 24, 29, 35, 40, 44 | ~500 |
| **`W30-2c`** nhận hàng | §3.2, §5.3, N6; sửa màn MVC cho `ReceiptRevision` | Inventory, Sales, `eCommerce.Web` | 20, 34, 41, 45 | ~500 |
| **`W30-2d`** sổ khách | `B1`/`B2`, cửa chuyển `Delivered`, `B2` khi đóng phiếu, `ISalesCustomerTurnoverReader`, đối chiếu số dư, 2 `ProjectReference` + test ranh giới | Loyalty, Sales, Customers | 38; `LOY-001` 14, 51 | ~550 |
| **`W30-2e`** hoàn tay + đóng phiếu | port 2 method đầu, `GhiNhanHoanTienAsync`, `ChotTienHoanAsync` (sau `AQ3`), guard đóng phiếu, 6 ETO, metric | PaymentHub, Sales | 01, 13, 16, 18, 21, 22, 25, 33, 43 | ~600 |
| **`W30-2f`** cổng + job | port 3 method sau, tách lõi `HoanTienAsync`, `HoanQuaCongAsync`, job + worker | PaymentHub, Sales, `src/` | 14, 17, 19, 36 | ~600 |
| **`W30-2g`** API | controller, `GetPagedAsync`, `GetHistoryAsync`, ma trận `200/401/403`, `pnpm gen:api` | `src/eCommerce.HttpApi`, Sales | 26, 28, 32, 37, 39 | ~400 |
| **`W30-2h`** vận đơn hoàn + quá hạn | §5.7; job chuyển phiếu `Approved` quá `ReturnDeadlineDays`, chưa nhận gì, sang `NotReturned` | Sales | 11 (tầng dịch vụ), 12 | ~300 |

Thứ tự bắt buộc: 2a trước; 2b → 2c; 2d và 2e sau 2b; 2f sau 2e; 2g sau 2f; 2h cuối. Lát có DI mới (2c–2f, 2h) ⇒ khởi động Host thật. 0 sửa `eCommerce.slnx`/`Directory.Packages.props`. Đường `TC-31` (metric) kiểm ở mọi lát thêm metric.

## 7. FE cần gì ở `W30-3`

| Màn | Dữ liệu | Quy tắc bắt buộc |
|---|---|---|
| DS phiếu trả `/{business}/order/returns` | `GET /api/v1/order-returns` | Lọc theo 3 trục; hiện **3 nhãn riêng** |
| Chi tiết phiếu | `GET /{id}`, `/{id}/history` | Nút theo trạng thái + quyền; server vẫn kiểm |
| Nhận hàng | `POST /{id}/receipt` | Gửi **số luỹ kế** + `receiptRevision = last + 1`; khoá ô "cách xử lý" sau đợt đầu |
| Hoàn tay / chốt tiền | `POST /{id}/refund/manual`, `/settle` | Hiện đã hoàn / đề nghị / còn lại; bắt buộc chứng từ hoặc lý do; gửi `attemptNo = last + 1` |
| Hoàn qua cổng | — | **Ẩn** khi cờ tắt (DTO trả `gatewayRefundEnabled`) |
| Chi tiết đơn (màn #11) | `GET ?orderId=` | Thêm khối "Phiếu trả" + nút tạo; `IdempotencyKey` sinh **một lần khi mở form** |

`OrderReturnDto` thêm (additive): `RefundStatus`, `TaxRefundedAmount`, `RefundProposedAmount`, `LastReceiptRevision`, `LastRefundAttemptNo`, `GatewayRefundEnabled`, `AlreadyExists`, `Refunds[]`; dòng thêm `TaxAmount`, `OrderLineQuantity`. Lỗi phân loại theo `error.code`, không theo HTTP. Màn MVC `/TraHang` giữ, chỉ sửa cho chạy được.

## 8. Phần fail-closed và rủi ro

| Chờ ai | Phần bị khoá | Hành vi trong lúc chờ |
|---|---|---|
| VNPay (tài liệu/sandbox) | hoàn qua cổng | cờ tắt ⇒ `0015`; `QueryAsync` luôn `Unknown` |
| Kế toán M4 | `D-136`, `D-138`, `D-565` | code theo đề xuất; **chặn release**, không chặn code. Lùi: sửa một hàm thuần + `TC-40` |
| Kế toán Q3 (phí ship) | hoàn phí vận chuyển | không cộng vào `RefundAmount`, không có ô nhập |
| Kế toán Q2 (hoàn trước khi hàng về) | trạng thái `Waived` | không mở endpoint; hoàn tiền đòi `GoodsStatus = Received` (`AQ8`) |
| Kế toán Q6 (COD) | đơn chưa thu tiền | `AQ3` |
| `EINV-003` Q5 | hoá đơn điều chỉnh | chỉ phát `OrderReturnedEto` có `TaxRefundedAmount` |
| Sàn TMĐT | webhook yêu cầu trả | 0 handler |

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | Tenant **chưa có rule điểm** hoặc tài khoản điểm bị khoá ⇒ `B1` ném ⇒ đơn có khách **không chuyển được sang `Delivered`** (`modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyEarnGateway.cs:142-147`) | Đúng fail-closed `D-133` (5). **Điều kiện release:** mỗi tenant có rule hiệu lực (`LOY-001-arch` §8.2 #5); `ops` kiểm trước khi bật |
| R2 | Chạm tiền, kho, điểm trong một UoW dài | thứ tự khoá cố định; lời gọi cổng thanh toán luôn ngoài transaction |
| R3 | Lát 2d sửa cửa chuyển trạng thái của **mọi** đơn | chạy cả bộ test đơn hàng + E2E; dấu `null` ⇒ hành vi như cũ khi đơn không có khách |
| R4 | Hoàn tay ghi vào `PayRefunds` làm đối soát `REC-001` thấy số hoàn mà cổng không có (**chưa đối chiếu** luật phân loại lệch) | `be` đọc luật ở 2e; `Reason` mang tiền tố `MANUAL:` để phân biệt |
| R5 | Đơn cũ đang kẹt `ReturnRequested`/`ReturnApproved` do F16, phiếu đã huỷ | không tự sửa; `ops` liệt kê bằng truy vấn, người quyết cùng `AQ7` |

---

## 9. SRS-delta — chỗ thiết kế lệch SRS (BA sửa, arch không sửa)

| # | Chỗ SRS | Sửa thành | Loại |
|---|---|---|---|
| S1 | BR-023, §1 bước 11, §4.2 #8, §7.4 hàng 1–2, F15 | Sales gọi `ILoyaltyEarnGateway` `B1`/`B2`, **không** gọi `ICustomerLedger`; điểm tích do cổng tính, không còn `diemTich = 0` | theo `D-168`, `D-490` |
| S2 | §1 E15, §5.1, §6.2, `TC-10`, `TC-44` | `Messaging:0002` → `Messaging:0001` | sai mã |
| S3 | §8.2, §8.1 #4, §11 Migration 3, F2, §14.4 | CHECK trần ở `PayTransactions` **đã có** từ `S5`; bỏ yêu cầu bổ sung | tài liệu cũ |
| S4 | §1 bước 11, §3.1 #6 | Đơn sang `Returned` khi **nhận đủ hàng** (đúng §35 `S14H`, `TC-41`), không phải khi đóng phiếu | mâu thuẫn nội bộ |
| S5 | §3.3 | Thêm `Processing → Pending` (hoàn một phần xong, còn thiếu — `TC-16` cần), `Unknown → Pending`; `Pending → NotRequired` khi từ chối/huỷ; 2 cạnh "chốt tiền hoàn" (`AQ3`) | **đổi hành vi — cần ký** |
| S6 | §3.3 #2, E8 | Điều kiện "đã thu tiền" chỉ áp cho hoàn **qua cổng**; hoàn tay cho đơn chưa thu theo `AQ3` | **cần ký** |
| S7 | §12 "gọi cổng nằm trong UoW" | Gọi cổng **ngoài** transaction, 2 UoW | an toàn tiền |
| S8 | §5.1 `OrdRefunds` | Bỏ `RawResponseMasked` (phản hồi cổng thuộc `PaymentHub`); thêm `PaymentTransactionId`, `PaymentRefundId`, `CorrelationId`; thêm index `…_Open`, 2 CHECK | schema |
| S9 | §5.1, §11 bảng cột | `OrdReturns` +`TaxRefundedAmount` (§11 bỏ sót), +CHECK đóng phiếu; `RowVersion xid` → `ConcurrencyStamp` có sẵn; đóng phiếu dùng quyền `Return.Approve` | schema/quyền |
| S10 | §6.2, §10 | Route `/api/app/returns` → `/api/v1/order-returns` + `[RemoteService(IsEnabled = false)]`; thêm `/close`, `/refund/settle` | khuôn `D-525` |
| S11 | §6.1 hoàn tay, §7.3 | `ManualRefundDto` thêm `AttemptNo` bắt buộc = `last + 1`; `MaxRefundAttempts` chỉ đếm lần `Failed` qua cổng | chống ghi trùng |
| S12 | §6.2 | Thêm `Return:0015`; nhánh sai revision/đợt rỗng = `Sales:0010` + `lyDo` | mã lỗi |
| S13 | §1 Pre-Condition, A2, §7.2 hàng 2, §4 | `ShipmentReturnedEto` **không** tạo phiếu RMA; chỉ đưa đơn sang `Returning` (`AQ5`) | **đổi hành vi** |
| S14 | §3.2 #3, A4, §8.5, §9, `GetAsync` | `Waived` không mở ở WP-30 (chờ Q2) | hoãn |
| S15 | §11 Migration 1/2/5/6 | Gộp **một** migration; NND bằng annotation, không SQL thô | kỹ thuật |
| S16 | §7.1 | Phân loại 6 ETO là `INotificationEvent` + nợ đường đọc lại của bên nhận | khuôn `D-628` |
| S17 | §15.1 Q17 | `Closed — D-609`; sửa câu "trạng thái `Open`" | biên bản |
| S18 | `sal-003` §3 | **CR-3** (đề xuất): 2 cạnh `ReturnRequested → Open`, `ReturnApproved → Open`; hàng 28 ghi theo as-built (đơn `Returned` khi nhận đủ hàng, không đòi đã hoàn tiền) | **cần ký** (`AQ1`) |

## 10. Câu hỏi mở

### 10.1 Cần **người** ký cùng G2

| Id | Câu | Phương án | Khuyến nghị và lý do |
|---|---|---|---|
| **AQ1** | `D-135` đòi 2 cạnh trục 4 khi huỷ phiếu; `SAL-003` đã duyệt chưa có, và `D-609` ghi "CR vượt hai điểm ⇒ chuyển người" | **(a)** duyệt CR-3 (S18), code ở 2a · (b) không thêm | **(a)**. Hai cạnh đã nằm trong SRS `SAL-006` người ký 22/12 (ADR-11, §3.1 #4/#5). Không có chúng, huỷ phiếu để lại đơn kẹt "Đang hoàn" và khách không trả lại được. Lùi: xoá 2 bộ ba + 1 lời gọi, 0 migration |
| **AQ3** | Đơn **COD chưa có dấu thu tiền** mà khách trả hàng (Q6), và khi shop hoàn ít hơn đề nghị | **(a)** phiếu ở `Pending`; kế toán phải ghi hoàn tay có chứng từ **hoặc** bấm "chốt tiền hoàn" kèm lý do thì mới đóng được · (b) theo đề xuất Q6: tự đặt `NotRequired`, đóng không cần ai xem | **(a)**. Trục tài chính của đơn COD hôm nay luôn `Unpaid` kể cả khi hãng đã thu, nên (b) đóng phiếu im lặng trong khi khách có thể chưa được trả tiền. (a) không tự chi tiền. Lùi: đổi giá trị khởi tạo ở một hàm |
| **AQ4** | Hoàn tiền **qua cổng** làm tới đâu | **(a)** dựng đủ, tắt mặc định, bật khi đủ 3 điều kiện §5.6 · (b) hoãn cả lát 2f | **(a)**. BR-010 và `TC-17` đã ký; dựng với cổng giả là kiểm chứng được. (b) rẻ hơn một lát nhưng để BR-010 không có test |
| **AQ7** | Phiếu trả **cũ** có `RefundAmount` sai (F18) | **(a)** không tự sửa; phiếu còn mở thiếu snapshot ⇒ hoàn tiền/đóng NÉM, người duyệt script tính lại sau `pg_dump` · (b) tính lại trong migration | **(a)**. Đếm trước: bằng 0 thì không cần script. (b) sửa số tiền đã ghi mà không ai xem |
| **AQ8** | Khách trả **thiếu** rồi không gửi nốt: đơn `PartiallyReturned`, phiếu không đóng và không huỷ được. Kèm Q2 (`Waived`) | **(a)** ghi nợ có chủ BA, hạn trước release; WP-30 không mở `Waived` · (b) thêm thao tác "chốt số đã nhận" (nhả phần chưa về, tính lại tiền) ngay WP-30 | **(a)** cho WP-30. (b) đổi công thức tiền và máy trạng thái đã ký, cần SRS trước. Người ký nên biết: tới khi xong, phiếu loại này **treo** |

### 10.2 `decider` quyết được

| Id | Câu | Phương án | Khuyến nghị và lý do |
|---|---|---|---|
| **AQ2** | `BR-SAL-003-019` đòi khoá phân tán theo đơn cho mọi chuyển trạng thái (`sal-003` Q9) | (a) thêm ở `W30-2` · **(b)** ghi nợ có mã, `TC-29` của `sal-003` viết cùng lúc với khoá | **(b)**. Hàng rào thật là `RowVersion` (`modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:131`): luồng thua nhận `0002`, dữ liệu không sai. Thêm khoá đơn bây giờ sẽ **lồng** với khoá phiếu trả, trái ADR-12 và `TC-29` của `SAL-006`. Đề nghị BA viết lại BR-019 ở lần rà sau |
| **AQ5** | Nhận `ShipmentReturnedEto` | **(a)** chỉ đưa đơn sang `Returning` (§5.7) · (b) tạo phiếu RMA · (c) không nghe ở WP-30 | **(a)**. (b) nhập kho hai lần với đường `HOAN-`. (c) để `TC-12` không có code |
| **AQ6** | Hai đường cũ N1, N2 | **(a)** `RequestReturnAsync`/`ApproveReturnAsync` ném `Order:0010` (đi đường phiếu trả); `TraHangAsync` ném khi đơn đã `Delivered` · (b) giữ nguyên | **(a)**. Giữ chữ ký, không phá hợp đồng. Màn MVC cũ hiện lỗi rõ. (b) để hai đường trả hàng không ghi tiền/sổ khách. Bên gọi ngoài repo: chưa đo |
| **AQ9** | Q19: map HTTP cho `Sales:0010`/`0011` | **(a)** `0011` ⇒ `400`, `0010` ⇒ `409` · (b) giữ `403` | **(a)**. `403` khiến FE báo "không có quyền". Lùi: xoá 2 dòng |

---

## 11. Bảng BR → lát → test

| BR | Lát | TC |
|---|---|---|
| 001, 002, 014, 015, 022 | 2a, 2b, 2e | 06, 07, 08, 21, 22, 27, 42 |
| 003, 004 | 2b (hàng rào DB có sẵn) | 04, 05, 09, 10, 11, 44 |
| 005, 006, 007, 008 | 2b | 15, 16, 23, 24, 30, 40 |
| 009, 010 | 2e, 2f | 13, 14, 17, 18, 19, 33, 43 |
| 011, 012 | 2c | 20, 34, 41, 45 |
| 013 | 2g | 26 |
| 016, 017 | 2b, 2f | 29, 35, 36 |
| 018, 019, 020 | 2g | 28, 32, 37 |
| 021 | 2b, 2e, 2f | 31 |
| 023 | 2d | 38 |

Negative control bắt buộc ở `W30-4`: bỏ trần hoàn; bỏ so `PayloadHash`; gửi luỹ kế thay delta; bỏ `DamagedIn`; bỏ `B2`; cho `Unknown → Processing`.

## 12. Tự kiểm

- Mọi bảng ghi chủ `Sales`; bảng mới có `TenantId` + unique `NULLS NOT DISTINCT`. `PaymentHub`, `Inventory`, `Loyalty`, `Customers`: 0 migration.
- Mỗi hợp đồng có chữ ký và bên gọi; mỗi thay đổi schema có đường lùi (§4). 0 endpoint/trường nhà cung cấp được đoán.
- Chưa đo trong phiên này: route của `CustomerReturnGateway` (N6), luật phân loại lệch của `REC-001` với hoàn tay (R4), chỗ khai tên ràng buộc ở bộ lọc lỗi DB (§3.6), biểu thức CHECK trên PostgreSQL thật (`be` chạy trong `BEGIN … ROLLBACK` trước khi sinh migration).

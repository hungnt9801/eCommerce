# `SAL-006` — Kiến trúc phần code còn lại (WP-30 / `W30-1`)

> Vai **ARCH**, phiên N296, chuỗi `gd3-3`, hàng `W30-1` (bước F2), nhánh `feat/gd3-wp30-rma`. **Vòng 2** (23/12/2026: áp `D-650`…`D-654`; đổi §1.2, §3.6, §5.7, §6, §8, §9, §10, §11).
> Gắn SRS [`sal-006-tra-hang-rma-hoan-tien.md`](./sal-006-tra-hang-rma-hoan-tien.md) **v1.8** (sau đây gọi **SRS**; chữ ký người: [biên bản 22/12](../../bien-ban-duyet-gd3-3-2026-12-22.md) dòng 11, Q17 = (a)).
> Mã **đỏ cứng**: thiết kế này do **người ký** (G2), không tạm duyệt. Chỗ lệch SRS liệt kê đích danh ở **§9**, việc cần người chọn ở **§10**. Tài liệu chỉ thiết kế: không code, không sinh migration, không sửa SRS.
> Quyết định áp dụng: `D-17`, `D-45`, `D-132`…`D-140`, `D-164`, `D-167`, `D-168`, `D-490`, `D-500`, `D-538`, `D-565`, `D-609`, `D-650`, `D-651`, `D-652`, `D-654` ([decisions](../../nhanh/decisions.md)). `D-653` mới là **đề xuất**, chờ người ký ở `AQ10`. `D-136`/`D-138`/`D-565` là **TẠM CHỐT, chờ kế toán duyệt lô M4 trước release**; code theo giá trị đề xuất.
> Mọi `file:dòng` đọc trong phiên N296 bằng đồ thị + `Read`. Ghi **"chưa đối chiếu"** = chưa mở code hoặc chưa đo.
> 📄 `-arch` là tài liệu bổ trợ, ngoài mẫu 16 mục của `check-feature-doc.ps1 -WP14`.

graph: `codegraph_explore "OrdReturn OrderReturnAppService OrderReturnService ReturnStatus"` -> phiếu trả đã có 3 bảng + 9 method, chưa có trục tiền; `codegraph_explore "PaymentAppService RefundAsync PaymentTransaction RegisterRefund"` -> `HoanTienAsync` gọi cổng trong UoW, dòng `ChoXacNhan` không có đường sang `DaHoan`; `codegraph_explore "ILoyaltyEarnGateway ICustomerLedger …"` -> cổng chỉ có 3 method của Pos, Sales 0 lời gọi; `codegraph_explore "ICustomerReturnGateway StockPostingService DamagedIn"` -> cổng chỉ ghi `CustomerReturn`.

---

## 1. Tóm tắt cho người ký

1. **Phần đã có:** phiếu trả, 2 trục (vòng đời, hàng), giữ chỗ `ReturnedQuantity`, nhập kho `Restock`, màn MVC cũ. **Phần WP-30 làm:** sửa 5 lỗi F16–F20 + F7, thêm trục tiền và chứng từ hoàn, ghi/đảo sổ khách, API `v1` cho Web Admin.
2. **Tiền ra thật:** WP-30 chỉ mở **hoàn tay có chứng từ**. Hoàn **qua cổng** được dựng đủ máy trạng thái và test, nhưng **tắt mặc định**: hôm nay hệ thống chưa có đường nào xác nhận cổng đã trả tiền (§5.6).
3. **Một migration**, chỉ thêm (1 bảng, 8 cột). Không có việc phá huỷ.
4. **Ba chỗ code có sẵn mà SRS chưa nêu**, cần xử lý cùng WP: hai đường cũ đổi trục trả hàng **không qua phiếu** (§1.2 N1, N2) và khoá phân tán **nhả trước khi commit** (N3).
5. Người ký cần chọn **6 câu**: `AQ1`, `AQ3`, `AQ4`, `AQ7`, `AQ8`, `AQ10` (§10.1, đọc riêng được). Bốn câu còn lại `decider` đã trả lời (§10.2).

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
| N1 | `RequestReturnAsync`/`ApproveReturnAsync` đổi trục 4 **không cần phiếu trả** (`OrderStatusAppService.cs:150-220`) | Đơn thành `ReturnRequested`, sau đó không tạo phiếu được nữa (`Order:0001`) | `D-652`: hai method ném `Order:0010`, lát 2b, cùng commit với F19 (guard "đã giao" + cửa sổ hôm nay chỉ có ở `RequestReturnAsync`) |
| N2 | `DonHangAppService.TraHangAsync` (đường cũ, màn MVC đang gọi) nhập kho và đưa đơn sang `Returned`, **không** đụng `ReturnedQuantity`, tiền hay sổ khách (`modules/Sales/eCommerce.Sales.Application/DonHangAppService.cs:273-447`) | Sau khi có sổ khách, đơn trả bằng đường này không đảo doanh số khách, không báo lỗi. Đơn trả **một phần** bằng đường này có `ReturnedQuantity = 0` ⇒ phiếu mới cho trả lại phần đó | `AQ10` (`D-653`, chờ ký); đơn đã lỡ trả kiểu này: `AQ7` nhóm 3 |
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
- `Sales.Application`: lớp nội bộ `OrderFulfillmentTransition` là **cửa duy nhất** gọi `Order.ChuyenThucHien`. Vào `Delivered` + có khách + dấu `null` ⇒ gọi `B1` (`tienHang = Subtotal − DiscountTotal`, `nguon = "ORD:{Number}"`) rồi đặt `CustomerLedgerPostedAtUtc`, cùng UoW; `B1` ném ⇒ rollback. Hai nơi gọi hiện có đổi sang cửa này: `OrderStatusAppService.cs:76`, `DonHangAppService.cs:198`. Handler §5.7 (lát 2h) cũng đi qua cửa này.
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
| `eCommerce:Sales:0010` | `409` (`D-654`) | giữ mã theo `D-140`; các nhánh sai `ReceiptRevision`/`AttemptNo`, đợt rỗng cũng dùng `0010` + `lyDo` |
| `eCommerce:Sales:0011` | `400` (`D-654`) | trả vượt số đã mua |
| `eCommerce:Order:0010` | `403` (giữ nguyên, **không** map ở WP-30 — `D-654` (4)) | gọi đường cũ: `RequestReturnAsync`/`ApproveReturnAsync` (`D-652`); `TraHangAsync` (chờ `AQ10`). `Order:0001`/`0006` cũng vẫn `403` ⇒ FE đọc `error.code` |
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

### 5.7 `ShipmentReturnedEto` ⇒ đơn tới `ReturnConfirmed` (2h, `D-651`)

Hãng báo hàng hoàn đã về và đối soát đã xác nhận ⇒ handler Sales đưa **đơn** tới `ReturnConfirmed`, đúng `SHP-002` §7.1 và `TC-32` đã ký. Handler **không** nhập kho, không tạo phiếu trả, không đụng tiền. Nhân viên đếm hàng rồi tự chuyển `ReturnConfirmed → Returned`; chỉ bước đó sinh chứng từ `HOAN-{Number}` (`D-39`, `OrderStatusAppService.cs:345-376`). Tạo thêm phiếu RMA cho cùng lô hàng sẽ nhập kho hai lần.

**Điều kiện nhận:** `StatusSource` là `Reconciliation`/`Manual` **và** có `ConfirmedAtUtc`. Thiếu ⇒ từ chối, log `Warning` + metric, 0 ghi (`TC-12`).

**Đường đi** tính từ trạng thái hiện tại của **đơn**, cấm dùng `FromStatus` của sự kiện. Mọi bước nằm trong **một** UoW, dùng cạnh có sẵn (`OrderStateMachine.cs:119`, `:123`, `:158-159`), 0 cạnh mới:

| Đơn đang ở | Handler làm |
|---|---|
| `AwaitingPickup` | `→ OutForDelivery → Returning → ReturnConfirmed` (3 dòng lịch sử) |
| `OutForDelivery`, `DeliveryFailed` | `→ Returning → ReturnConfirmed` (2 dòng) |
| `Returning` | `→ ReturnConfirmed` (1 dòng) |
| `ReturnConfirmed`, `Returned` | bỏ qua, log `Information`, 0 ghi |
| Trạng thái khác (chưa `AwaitingPickup`, `Delivered`, đơn đã kết thúc) hoặc không thấy đơn | **không có đường đi** ⇒ một dòng DLQ, đơn không đổi |

- Tác nhân `SystemJob`, mang `CorrelationId` của sự kiện, đi qua cửa `OrderFulfillmentTransition` (§3.3). Không bước nào ở trên có tác động kho (`OrderStateMachine.cs:104-109`).
- **DLQ:** không có đường đi là lỗi tất định, thử lại không khỏi. Handler bỏ UoW đang mở (đơn và bản ghi guard không ghi gì, nên phát lại từ DLQ vẫn chạy được), mở UoW `requiresNew`, gọi `DeadLetterWriter.DayVaoDlqAsync`, commit rồi kết thúc thành công để inbox đi tiếp. **Không** dùng `DayVaoDlqUoWRiengAsync`: hàm này nuốt lỗi ghi (`modules/Sales/eCommerce.Sales.Application/DeadLetterWriter.cs:80-108`). Ghi DLQ hỏng ⇒ NÉM.
- Lỗi DB, xung đột phiên bản, guard báo "đang xử lý" ⇒ NÉM để inbox thử lại.
- Khoá guard theo SRS §7.2: `SHP:{providerCode}:{trackingNumber}:Returned`. Khuôn guard + ghi một UoW: `modules/Sales/eCommerce.Sales.Application/OrderCodAdjustmentHandler.cs:51-85`. Giao lại cùng sự kiện ⇒ 0 dòng lịch sử mới.
- **Mất sự kiện (`D-538`):** hôm nay **chưa có** đường bắt kịp. Nhân viên vẫn chuyển tay được, nhưng chỉ cứu đơn nào có người nhận ra, nên không tính là đường bắt kịp. Hậu quả giới hạn ở đơn đứng trạng thái cũ, không sai kho hay tiền ⇒ được code ở lát 2h. Nợ **chặn release**, chủ BA `SAL-003` + ARCH, làm chung cổng đọc lại vận đơn với nợ `D-626` (4).

---

## 6. Chia lát (mỗi lát ≤ ~600 dòng diff, không tính migration và test)

| Lát | Nội dung | Module chạm | TC chính (SRS) | Cỡ (ước đoán) |
|---|---|---|---|---|
| **`W30-2a`** nền + **migration** | `OrdRefunds`, 2 enum, 8 cột, CHECK/index/backfill, `DbSet`; bảng cạnh `RefundStatus`; mã lỗi + map Host (gồm `Sales:0010` ⇒ `409`, `Sales:0011` ⇒ `400`, `D-654`); 3 quyền, 4 Setting; **CR-2** `SAL-003`; 2 cạnh + `HuyAsync` (sau `AQ1`); sửa `INSERT` E2E | Sales, `src/`, Kernel | 05, 06, 27, 30, 33 (DB), 42; `sal-003` 31–33 | ~550 |
| **`W30-2b`** tạo phiếu đúng | F18 (hàm thuần), F19, F7, giữ khoá tới hết UoW, khoá theo phiếu, `Return:0002`, N7, N8, 1 metric. **N1** (`D-652`): hai method ném `Order:0010`, cùng commit với F19. **N2** (`D-653`, chỉ khi `AQ10` ký (a)): guard ở `TraHangAsync`, ẩn form cũ ở `Views/DonHang/ChiTiet.cshtml`, `DonHangController.TraHang` bắt `BusinessException`; **commit riêng** để lùi được một mình | Sales, `eCommerce.Web` | 02–04, 08–10, 15, 23, 24, 29, 35, 40, 44; ca mới N1, N2 (§11) | ~580 |
| **`W30-2c`** nhận hàng | §3.2, §5.3, N6; sửa màn MVC cho `ReceiptRevision` | Inventory, Sales, `eCommerce.Web` | 20, 34, 41, 45 | ~500 |
| **`W30-2d`** sổ khách | `B1`/`B2`, cửa chuyển `Delivered`, `B2` khi đóng phiếu, `ISalesCustomerTurnoverReader`, đối chiếu số dư, 2 `ProjectReference` + test ranh giới | Loyalty, Sales, Customers | 38; `LOY-001` 14, 51 | ~550 |
| **`W30-2e`** hoàn tay + đóng phiếu | port 2 method đầu, `GhiNhanHoanTienAsync`, `ChotTienHoanAsync` (sau `AQ3`), guard đóng phiếu, 6 ETO, metric | PaymentHub, Sales | 01, 13, 16, 18, 21, 22, 25, 33, 43 | ~600 |
| **`W30-2f`** cổng + job | port 3 method sau, tách lõi `HoanTienAsync`, `HoanQuaCongAsync`, job + worker | PaymentHub, Sales, `src/` | 14, 17, 19, 36 | ~600 |
| **`W30-2g`** API | controller, `GetPagedAsync`, `GetHistoryAsync`, ma trận `200/401/403`, `pnpm gen:api` | `src/eCommerce.HttpApi`, Sales | 26, 28, 32, 37, 39 | ~400 |
| **`W30-2h`** vận đơn hoàn + quá hạn | §5.7 (đơn tới `ReturnConfirmed`, nhánh DLQ); job chuyển phiếu `Approved` quá `ReturnDeadlineDays`, chưa nhận gì, sang `NotReturned` | Sales | 11 (tầng dịch vụ), 12; `shp-002` 32 (vế Sales); ca mới §11 | ~350 |

Thứ tự bắt buộc: 2a trước; 2b → 2c; 2d và 2e sau 2b; 2f sau 2e; 2g sau 2f; 2h cuối (cần cửa chuyển trạng thái của 2d). Phần N2 của 2b **không** vào `main` hay bản phát hành nào thiếu nút tạo phiếu của `W30-3` (R7). Khoá theo đơn của `BR-SAL-003-019` không nằm trong lát nào (`D-650`). Lát có DI mới (2c–2f, 2h) ⇒ khởi động Host thật. 0 sửa `eCommerce.slnx`/`Directory.Packages.props`. Đường `TC-31` (metric) kiểm ở mọi lát thêm metric.

## 7. FE cần gì ở `W30-3`

| Màn | Dữ liệu | Quy tắc bắt buộc |
|---|---|---|
| DS phiếu trả `/{business}/order/returns` | `GET /api/v1/order-returns` | Lọc theo 3 trục; hiện **3 nhãn riêng** |
| Chi tiết phiếu | `GET /{id}`, `/{id}/history` | Nút theo trạng thái + quyền; server vẫn kiểm |
| Nhận hàng | `POST /{id}/receipt` | Gửi **số luỹ kế** + `receiptRevision = last + 1`; khoá ô "cách xử lý" sau đợt đầu |
| Hoàn tay / chốt tiền | `POST /{id}/refund/manual`, `/settle` | Hiện đã hoàn / đề nghị / còn lại; bắt buộc chứng từ hoặc lý do; gửi `attemptNo = last + 1` |
| Hoàn qua cổng | — | **Ẩn** khi cờ tắt (DTO trả `gatewayRefundEnabled`) |
| Chi tiết đơn (màn #11) | `GET ?orderId=` | Thêm khối "Phiếu trả" + **nút tạo phiếu** (điều kiện phát hành của `AQ10`: hôm nay chưa màn nào tạo được phiếu); `IdempotencyKey` sinh **một lần khi mở form**; `Order:0001`/`0006`/`0010` vẫn trả `403` nên màn phải đọc `error.code` |

`OrderReturnDto` thêm (additive): `RefundStatus`, `TaxRefundedAmount`, `RefundProposedAmount`, `LastReceiptRevision`, `LastRefundAttemptNo`, `GatewayRefundEnabled`, `AlreadyExists`, `Refunds[]`; dòng thêm `TaxAmount`, `OrderLineQuantity`. Lỗi phân loại theo `error.code`, không theo HTTP. Màn MVC `/TraHang` giữ, chỉ sửa cho chạy được; màn này có duyệt/nhận/đóng/huỷ/ghi hoàn tiền nhưng **không có** nút tạo phiếu, và WP-30 không thêm vào đó.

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
| R5 | Đơn cũ đang kẹt `ReturnRequested`/`ReturnApproved`: phiếu đã huỷ (F16), **hoặc chưa từng có phiếu** (N1). Sau `D-652` không còn API nào đưa nhóm thứ hai đi tiếp | không tự sửa; `ops` liệt kê **cả hai nhóm** bằng truy vấn (đơn ở hai trạng thái đó mà không có phiếu còn mở), người quyết cùng `AQ7` |
| R6 | Mất `ShipmentReturnedEto` ⇒ đơn đứng ở trạng thái cũ, không ai báo | nợ **chặn release** (`D-651` (5)), xem §5.7 |
| R7 | Chặn đường trả hàng cũ trong khi chưa màn nào tạo được phiếu ⇒ nhân viên không trả hàng được cho đơn đã giao | phần N2 của lát 2b chỉ phát hành cùng nút tạo phiếu của `W30-3` |
| R8 | Khoá theo đơn (`BR-SAL-003-019`) chưa có | nợ `SAL-003-Q9`, **chặn release** (`D-650`). Dữ liệu không sai: `Order.RowVersion` chặn, luồng thua nhận `Order:0002` |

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
| S12 | §6.2 | Thêm `Return:0015`; nhánh sai revision/đợt rỗng = `Sales:0010` + `lyDo`. Cột HTTP ở §6.2 và §12: mọi hàng `Sales:0010` `403` → `409`, `Sales:0011` `403` → `400`; Q19 ⇒ `Closed — D-654` | mã lỗi |
| S13 | §1 Trigger (c), Pre-Condition, A2, §7.2 hàng 2, §4 | `ShipmentReturnedEto` **không** tạo phiếu RMA, không nhập kho; đưa đơn tới `ReturnConfirmed` (gồm cả đơn `AwaitingPickup`) theo bảng §5.7. Không có đường đi ⇒ một dòng DLQ rồi kết thúc. Khớp `SHP-002` §7.1/`TC-32` đã ký (`D-651`) | **đổi hành vi — cần ký** |
| S14 | §3.2 #3, A4, §8.5, §9, `GetAsync` | `Waived` không mở ở WP-30 (chờ Q2) | hoãn |
| S15 | §11 Migration 1/2/5/6 | Gộp **một** migration; NND bằng annotation, không SQL thô | kỹ thuật |
| S16 | §7.1 | Phân loại 6 ETO là `INotificationEvent` + nợ đường đọc lại của bên nhận | khuôn `D-628` |
| S17 | §15.1 Q17 | `Closed — D-609`; sửa câu "trạng thái `Open`" | biên bản |
| S18 | `sal-003` §3, §6.1, §6.2, §16.2 #4 | **CR-3** (đề xuất): 2 cạnh `ReturnRequested → Open`, `ReturnApproved → Open`; hàng 28 ghi theo as-built (đơn `Returned` khi nhận đủ hàng, không đòi đã hoàn tiền); `RequestReturnAsync`/`ApproveReturnAsync` luôn ném `Order:0010`, trả hàng đi qua phiếu trả (`D-652`) | **cần ký** (`AQ1`) |
| S19 | §1, §4 (đường cũ `TraHangAsync`) | Đơn đã giao không trả bằng đường cũ; đơn chưa giao chỉ trả hết bằng đường cũ (`D-653`) | **đổi hành vi — cần ký** (`AQ10`) |

## 10. Câu hỏi mở

> **Chữ ký G2 gồm ba phần, ký cùng một lần:** (1) tài liệu này (vòng 2) kèm lựa chọn cho **sáu câu** ở §10.1; (2) phần sửa SRS `SAL-006` liệt kê ở §9; (3) hai lần sửa `SAL-003`: CR-2 (theo `D-609`) và CR-3 (S18). Thiếu một phần thì chưa code WP-30.

### 10.1 Cần **người** ký cùng G2

Phần này đọc riêng được. Mỗi câu: phương án khuyến nghị đứng đầu, kèm hệ quả và chi phí lùi. Ba từ dùng chung:

- **Phiếu trả**: chứng từ trả hàng của một đơn, đi qua các bước tạo, duyệt, nhận hàng, hoàn tiền, đóng.
- **Đường trả hàng cũ**: nút "Trả hàng" trên màn chi tiết đơn nội bộ. Bấm là nhập kho ngay, không có phiếu, không ghi tiền hoàn.
- **WP-30**: đợt làm việc này, gồm phiếu trả, tiền hoàn và sổ khách.

#### AQ1. Huỷ phiếu trả thì đơn có trở lại bình thường không?

Hôm nay huỷ phiếu xong, đơn vẫn mang trạng thái "đang yêu cầu trả" và không tạo được phiếu khác. Ngoài ra còn hai API cũ đổi đơn sang trạng thái trả hàng mà không cần phiếu, cũng làm đơn kẹt như vậy. Sửa cả hai chỗ là sửa tài liệu trạng thái đơn `SAL-003` đã duyệt, nên cần người ký.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: duyệt CR-3** | Huỷ phiếu trước khi nhận hàng và trước khi hoàn tiền ⇒ đơn trở về trạng thái chưa yêu cầu trả, tạo lại phiếu được nếu còn trong hạn. Hai API cũ báo lỗi và chỉ sang phiếu trả; không màn hình nào trong hệ thống gọi hai API này, phần mềm bên ngoài thì chưa đo |
| (b) Không duyệt | Khách đổi ý một lần là mất quyền trả hàng cho đơn đó. Trái tài liệu `SAL-006` người đã ký 22/12/2026 |

**Chi phí lùi:** thấp. Gỡ hai bước chuyển trạng thái và hai lệnh chặn; không đổi cơ sở dữ liệu.

#### AQ3. Đơn chưa ghi nhận đã thu tiền (thường là COD) mà khách trả hàng: ai xác nhận chuyện tiền?

Đơn COD hôm nay luôn hiện "chưa thanh toán", kể cả khi hãng vận chuyển đã thu tiền của khách. Hệ thống không tự biết có phải trả lại tiền hay không. Câu này cũng áp cho trường hợp shop thoả thuận hoàn ít hơn số đề nghị.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: kế toán phải xác nhận** | Phiếu ở trạng thái "chờ hoàn tiền". Muốn đóng, kế toán ghi khoản đã hoàn kèm chứng từ, **hoặc** bấm "chốt tiền hoàn" kèm lý do. Thêm một thao tác cho mỗi phiếu COD; hệ thống không tự chi tiền |
| (b) Tự coi là không cần hoàn | Đỡ một thao tác, nhưng phiếu đóng được mà không ai xem, trong khi khách có thể đã trả tiền cho hãng và chưa được trả lại |

**Chi phí lùi:** thấp. Đổi trạng thái khởi đầu của phiếu ở một chỗ; phiếu đã tạo giữ nguyên.

#### AQ4. Hoàn tiền tự động qua cổng thanh toán (VNPay) làm tới đâu?

Hệ thống chưa có cách xác nhận cổng đã thật sự trả tiền cho khách. Bật lên bây giờ thì phiếu sẽ kẹt ở "chưa rõ kết quả". Trong lúc đó kế toán hoàn tay (chuyển khoản, tiền mặt) có chứng từ, dùng được ở cả hai phương án.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: làm đủ, để tắt** | Kiểm được bằng cổng giả. Chỉ bật khi đủ ba điều kiện: có tài liệu hoặc môi trường thử của VNPay; hệ thống đọc được kết quả "đã trả tiền" từ cổng; người duyệt cách xử lý tay cho khoản quá 24 giờ chưa rõ |
| (b) Hoãn, không làm ở WP-30 | Bớt một phần việc (khoảng 600 dòng code), nhưng luật chống trả tiền hai lần đã ký chưa có gì để kiểm |

**Chi phí lùi:** thấp. Đang tắt sẵn; muốn bỏ thì gỡ phần code, không đổi cơ sở dữ liệu. Sau khi bật mà đã trả tiền thật thì không lùi được khoản đó.

#### AQ7. Dữ liệu trả hàng cũ bị sai: để người xem hay tự sửa?

Có ba nhóm. **Chưa đếm** trên dữ liệu thật; nhóm nào bằng 0 thì bỏ qua.

1. Phiếu cũ có số tiền đề nghị hoàn tính theo công thức sai.
2. Đơn kẹt ở "yêu cầu trả" hoặc "đã duyệt trả" mà phiếu đã huỷ, hoặc chưa từng có phiếu.
3. Đơn đã trả **một phần** bằng đường trả hàng cũ. Hệ thống ghi số đã trả là 0, nên phiếu mới cho trả lại đúng phần đó và có thể **hoàn tiền thừa**.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: không tự sửa** | Vận hành chạy truy vấn liệt kê cả ba nhóm, người quyết từng nhóm, sửa bằng script được duyệt sau khi sao lưu. Phiếu nhóm 1 còn mở thì hệ thống chặn hoàn tiền và chặn đóng tới khi sửa. Nhóm 2 đứng yên. Nhóm 3 **không có gì chặn**, nên phải xử lý xong trước khi phát hành |
| (b) Tự tính lại khi nâng cấp cơ sở dữ liệu | Không phải làm tay, nhưng số tiền đã ghi bị đổi mà không ai xem; nhóm 2 và 3 vẫn cần người |

**Chi phí lùi:** (a) không có gì để lùi; script lùi bằng bản sao lưu. (b) cao, chỉ lùi được bằng bản sao lưu.

#### AQ8. Khách hứa trả đủ nhưng chỉ gửi về một phần: phiếu kết thúc thế nào?

Ví dụ phiếu ghi trả 3 món, kho chỉ nhận 2. Theo thiết kế hiện nay phiếu này không đóng được (chưa đủ hàng) và cũng không huỷ được (đã nhận hàng). Cùng loại là yêu cầu hoàn tiền **trước** khi hàng về cho khách quen.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: ghi nợ, làm sau WP-30, trước khi phát hành** | Tới khi làm xong, phiếu loại này **bị treo** và kế toán chưa hoàn được tiền trên phiếu; hoàn tiền trước khi hàng về cũng chưa có |
| (b) Thêm ngay thao tác "chốt số đã nhận" | Giải quyết được phiếu treo, nhưng đổi công thức tiền và các bước của phiếu đã ký ⇒ phải sửa và ký lại tài liệu nghiệp vụ trước, WP-30 chậm lại |

**Chi phí lùi:** (a) bằng 0. (b) trung bình, vì số tiền của phiếu đã chốt phải giữ theo công thức mới.

#### AQ10. Có bỏ đường trả hàng cũ cho đơn đã giao không? (`D-653`)

Sau WP-30, đơn trả bằng đường cũ vẫn nhập kho nhưng **không** trừ doanh số và điểm của khách, không ghi tiền hoàn, và không báo gì. Đây là một nút nhân viên đang dùng được, nên bỏ hay giữ là việc của người.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: chặn cho đơn đã giao** | Đơn **đã giao**: nút cũ ẩn đi, gọi thẳng thì báo lỗi; trả hàng bằng phiếu trả. Đơn **chưa giao**: vẫn trả **hết** bằng đường cũ, vì đó là lối duy nhất đưa hàng về kho; trả **một phần** thì chặn, vì sau đó kho có thể nhập lại đủ số lượng và thừa hàng |
| (b) Giữ nguyên | Không ai phải đổi thói quen, nhưng doanh số, điểm và tiền hoàn của khách sai mà không có cảnh báo |
| (c) Chặn mọi đơn | Đơn đã xác nhận mà chưa giao không còn cách nào đưa hàng về kho |

Người ký (a) cần biết ba điều:

- **Có hạn trả.** Đường cũ không giới hạn ngày. Phiếu trả từ chối đơn đã giao quá **7 ngày** (mặc định, chỉnh được ở thiết lập `Orders.ReturnWindowDays`). Shop đang nhận trả muộn hơn thì phải nâng số này trước khi phát hành.
- **Đơn từng trả một phần bằng đường cũ** có số đã trả bằng 0 trong hệ thống mới, nên phiếu mới cho trả lại phần đó lần nữa. Xử lý ở câu AQ7, nhóm 3.
- **Phải phát hành cùng nút tạo phiếu.** Hôm nay chưa màn hình nào tạo được phiếu trả: màn phiếu trả nội bộ chỉ có duyệt, từ chối, nhận hàng, đóng, huỷ, ghi hoàn tiền. Nút tạo có ở bước `W30-3` trên Web Admin; chặn trước khi có nút này thì nhân viên không trả hàng được cho đơn đã giao.

**Chi phí lùi:** thấp. Bỏ lệnh chặn và hiện lại nút; không đổi cơ sở dữ liệu. Đơn đã trả bằng phiếu giữ nguyên.

*Ghi chú cho người code:* màn cũ hôm nay **không** hiện lỗi tử tế. `DonHangController.TraHang` không bắt `BusinessException` (`src/eCommerce.Web/Controllers/DonHangController.cs:72-78`), khác `TraHangController`; vì vậy lát 2b phải sửa controller này cùng lúc với lệnh chặn.

### 10.2 `decider` đã trả lời

`TẠM CHỐT` (DEC). Người ký không cần chọn lại; phần nào đổi SRS thì đã nằm trong §9.

| Id | Câu | Kết quả |
|---|---|---|
| **AQ2** | `BR-SAL-003-019` đòi khoá phân tán theo đơn cho mọi chuyển trạng thái (`sal-003` Q9) | **Closed — `D-650`.** Không thêm ở `W30-2`; nợ `SAL-003-Q9`, chặn release. `TC-29` của `sal-003` **không** viết ở `W30-4`, cấm ca bỏ qua hoặc xanh giả; `TC-09` vẫn phải xanh. Hàng rào thật là `RowVersion` (`modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:131`) |
| **AQ5** | Nhận `ShipmentReturnedEto` | **Closed — `D-651`**, khác khuyến nghị vòng 1: đích là `ReturnConfirmed`, không dừng ở `Returning`; không có đường đi ⇒ DLQ. Thiết kế ở §5.7; phần đổi SRS (S13) người ký cùng G2 |
| **AQ6** phần 1 | Hai method cũ `RequestReturnAsync`/`ApproveReturnAsync` (N1) | **Closed — `D-652`.** Ném `Order:0010` ngay sau kiểm quyền, trước khi đọc đơn, cho cả duyệt lẫn từ chối; giữ chữ ký, route, quyền. Chữ `SAL-003` gộp vào CR-3 (`AQ1`) |
| **AQ6** phần 2 | Đường cũ `TraHangAsync` (N2) | **Chuyển người** — `D-653` mới là đề xuất ⇒ thành `AQ10` ở §10.1 |
| **AQ9** | Q19: map HTTP cho `Sales:0010`/`0011` | **Closed — `D-654`.** `0010` ⇒ `409`, `0011` ⇒ `400` (§3.6); không map `Order:0001`/`0006`/`0010` ở WP-30 |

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

Phần thêm ở vòng 2 (ca **chưa có**, `qa` viết ở `W30-4`; mã TC do BA cấp):

| Luật | Lát | Ca phải có |
|---|---|---|
| `SHP-002` §7.1, `D-651` | 2h | `TC-12`; `shp-002` `TC-32` (vế Sales); `AwaitingPickup`/`OutForDelivery`/`DeliveryFailed`/`Returning` ⇒ `ReturnConfirmed`, 0 chứng từ kho, 0 phiếu; `Delivered` ⇒ đúng một dòng DLQ, sự kiện kế tiếp vẫn chạy; giao lại ⇒ 0 lịch sử mới; ghi DLQ hỏng ⇒ NÉM |
| `BR-SAL-003-016`, `D-652` (N1) | 2b | gọi hai method ⇒ `Order:0010`, trục 4 và lịch sử không đổi; tạo phiếu khi quá cửa sổ ⇒ `Return:0005`; `OrderStatusApiHopDongTests` vẫn xanh |
| `D-653` (N2, khi `AQ10` = (a)) | 2b | đơn đã giao ⇒ `Order:0010`, 0 chứng từ `TH-*`; chưa giao + trả một phần ⇒ `0010`; chưa giao + trả hết ⇒ như cũ; màn chi tiết đơn đã giao không có `nut-tra-hang` |
| `D-654` | 2a | bản đồ mã của Host cho hai mã; qua HTTP: trả vượt ⇒ `400` + `Sales:0011`, duyệt lần hai ⇒ `409` + `Sales:0010` |
| `BR-SAL-003-019`, `D-650` | — | **nợ**, không viết ở `W30-4`; `sal-003` `TC-09` phải xanh |

Negative control bắt buộc ở `W30-4`: bỏ trần hoàn; bỏ so `PayloadHash`; gửi luỹ kế thay delta; bỏ `DamagedIn`; bỏ `B2`; cho `Unknown → Processing`; bỏ lệnh ném ở `RequestReturnAsync`; handler §5.7 dừng ở `Returning`.

## 12. Tự kiểm

- Mọi bảng ghi chủ `Sales`; bảng mới có `TenantId` + unique `NULLS NOT DISTINCT`. `PaymentHub`, `Inventory`, `Loyalty`, `Customers`: 0 migration.
- Mỗi hợp đồng có chữ ký và bên gọi; mỗi thay đổi schema có đường lùi (§4). 0 endpoint/trường nhà cung cấp được đoán.
- Chưa đo trong phiên này: route của `CustomerReturnGateway` (N6), luật phân loại lệch của `REC-001` với hoàn tay (R4), chỗ khai tên ràng buộc ở bộ lọc lỗi DB (§3.6), biểu thức CHECK trên PostgreSQL thật (`be` chạy trong `BEGIN … ROLLBACK` trước khi sinh migration).

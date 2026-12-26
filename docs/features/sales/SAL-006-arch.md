# `SAL-006` — Kiến trúc phần code còn lại (WP-30 / `W30-1`)

> Vai **ARCH**, phiên N296, chuỗi `gd3-3`, hàng `W30-1` (bước F2), nhánh `feat/gd3-wp30-rma`. **Vòng 4** (23/12/2026: đóng 7 P2 + 9 P3 của [DOCREV](../../reviews/SAL-006-arch-docreview.md); đổi §1.2, §2, §3.1, §4, §5.1, §5.4–§5.6, §5.8 mới, §6, §8–§12), khớp SRS v1.12. Vòng 3 áp `sal-003` CR-3, `D-656`, `D-657`. Vòng 2 áp `D-650`…`D-654`.
> Gắn SRS [`sal-006-tra-hang-rma-hoan-tien.md`](./sal-006-tra-hang-rma-hoan-tien.md) **v1.12** (sau đây gọi **SRS**). Bản người đã ký là v1.8 ([biên bản 22/12](../../bien-ban-duyet-gd3-3-2026-12-22.md) dòng 11, Q17 = (a)); phần đổi từ v1.9 đến v1.12 chờ ký cùng tài liệu này.
> Mã **đỏ cứng**: thiết kế này do **người ký** (G2), không tạm duyệt. Chỗ lệch SRS liệt kê đích danh ở **§9**, việc cần người chọn ở **§10**. Tài liệu chỉ thiết kế: không code, không sinh migration, không sửa SRS.
> Quyết định áp dụng: `D-17`, `D-45`, `D-132`…`D-140`, `D-164`, `D-167`, `D-168`, `D-490`, `D-500`, `D-538`, `D-565`, `D-609`, `D-650`, `D-651`, `D-652`, `D-654`, `D-656`, `D-657` ([decisions](../../nhanh/decisions.md)). `D-653` mới là **đề xuất**, chờ người ký ở `AQ10`. `D-136`/`D-138`/`D-565` là **TẠM CHỐT, chờ kế toán duyệt lô M4 trước release**; code theo giá trị đề xuất.
> **Đồng bộ sau khi ký, N301 (25/12/2026, lát `W30-2d`):** áp `D-663` (§2) và `D-664` (§3.3, §3.6, R1); ghi hiện trạng guard đóng phiếu ở §5.5. Hai quyết định này là `TẠM CHỐT`, người xác nhận khi duyệt lô.
> **Đồng bộ N302 (25/12/2026, lát `W30-2e`):** áp `D-665` (§3.1, §3.6, §5.5, `AQ13`), cũng `TẠM CHỐT`; ghi as-built ở §2 B5, §3.1, §3.4–§3.6, §5.5, §6.
> **Đồng bộ N303 (25/12/2026, lát `W30-2f`):** áp `D-667` (§3.1, §3.6, §5.5), `D-670` (§3.1, §3.5, §3.6, §5.6, §7), `D-671` (§3.5, §5.4, §5.6), `D-672` (§5.6), đều `TẠM CHỐT`; điều kiện bật cờ cổng ở §5.6 nhiều hơn bản đã ký (`AQ4`). Ghi as-built ở §6, §7, §11.
> **Đồng bộ N304 (25/12/2026, lát `W30-2g`):** không có quyết định mới, chỉ ghi as-built của API `v1` ở §3.5, §3.6, §6, §7 (`953f6747`).
> **Đồng bộ N305 (25/12/2026, lát `W30-2h`):** áp `D-674` (`TẠM CHỐT`, `AQ14`; §5.7, §6, §10.2, §11, `8a5138f7`); ghi as-built ở §1.1, §5.7, §5.8, §6, §11 (`6d764d4f`). Hai điểm ở §5.7 khác bản ký 24/12/2026, người duyệt xem trước release: khoá guard thêm phần tenant; cùng vận đơn mà khác `OrderId` thì ghi một dòng DLQ.
> **Đồng bộ N306 (26/12/2026, `W30-3`):** áp `D-676`, `D-679`, `D-680` (§7, R11), dẫn thêm `D-675` ở §5.7 (khoá guard, nội dung không đổi), đều `TẠM CHỐT`. Ghi as-built màn Web Admin ở §7, R7, `AQ10` (`4672fdf3`…`2ace0bac`).
> **Bổ sung N307 (26/12/2026, `W30-4`):** áp `D-681` (§3.6, §5.4, §5.5) và `D-682` (§3.2, §3.6, §5.1, §5.2), đều `TẠM CHỐT`, thêm sau khi ký, người xác nhận khi duyệt lô. Đã code ở `f460564e`: các phần đó mang nhãn ✅ `W30-4`.
> Mọi `file:dòng` đọc trong phiên N296 bằng đồ thị + `Read`. Ghi **"chưa đối chiếu"** = chưa mở code hoặc chưa đo.
> 📄 `-arch` là tài liệu bổ trợ, ngoài mẫu 16 mục của `check-feature-doc.ps1 -WP14`.

graph: `codegraph_explore "OrdReturn OrderReturnAppService OrderReturnService ReturnStatus"` -> phiếu trả đã có 3 bảng + 9 method, chưa có trục tiền; `codegraph_explore "PaymentAppService RefundAsync PaymentTransaction RegisterRefund"` -> `HoanTienAsync` gọi cổng trong UoW, dòng `ChoXacNhan` không có đường sang `DaHoan`; `codegraph_explore "ILoyaltyEarnGateway ICustomerLedger …"` -> cổng chỉ có 3 method của Pos, Sales 0 lời gọi; `codegraph_explore "ICustomerReturnGateway StockPostingService DamagedIn"` -> cổng chỉ ghi `CustomerReturn`; vòng 3: `codegraph_explore "PaymentAppService HoanTienAsync PaymentRefund ChoXacNhan KhongXacDinh PaymentErrorCodes"` -> số còn hoàn được không trừ dòng chưa rõ kết quả, dải mã `Payment` mới tới `0010`; vòng 4: `codegraph_explore "LoyaltyEarnGateway … LoyaltyProgramRule OrderStatusAppService ChuyenThucHien"` -> thiếu luật điểm thì NÉM, `EarningRate = 0` hợp lệ, vẫn đúng 2 nơi gọi `ChuyenThucHien`; `codegraph_explore "PaymentRefund constructor GhiKetQua …"` -> bắt buộc `Reason`, `PerformedBy`; dòng đã `DaHoan`/`TuChoi` không đổi nữa.

---

## 1. Tóm tắt cho người ký

1. **Phần đã có:** phiếu trả, 2 trục (vòng đời, hàng), giữ chỗ `ReturnedQuantity`, nhập kho `Restock`, màn MVC cũ. **Phần WP-30 làm:** sửa 5 lỗi F16–F20 + F7, thêm trục tiền và chứng từ hoàn, ghi/đảo sổ khách, API `v1` cho Web Admin.
2. **Tiền ra thật:** WP-30 chỉ mở **hoàn tay có chứng từ**. Hoàn **qua cổng** được dựng đủ máy trạng thái và test, nhưng **tắt mặc định**: hôm nay hệ thống chưa có đường nào xác nhận cổng đã trả tiền (§5.6).
3. **Một migration**, chỉ thêm (1 bảng, 8 cột). Không có việc phá huỷ.
4. **Ba chỗ code có sẵn mà SRS chưa nêu**, cần xử lý cùng WP: hai đường cũ đổi trục trả hàng **không qua phiếu** (§1.2 N1, N2) và khoá phân tán **nhả trước khi commit** (N3).
5. Người ký cần chọn **6 câu**: `AQ1`, `AQ3`, `AQ4`, `AQ7`, `AQ8`, `AQ10`, và xem **sáu thay đổi không có phương án chọn** (§10.1, đọc riêng được). Hai thay đổi nặng nhất: đơn online có khách chỉ sang được "đã giao" khi ghi được điểm cho khách; hàng hoàn do giao thất bại không sinh phiếu trả nữa. Các câu `decider` đã trả lời ở §10.2.

### 1.1 Còn thiếu gì — đo trên code N296

Bảng là số đo **trước khi code**. Các lát `W30-2a`…`W30-2h` đã code; hiện trạng và phần còn nợ xem SRS §36.

| Mã | Hiện trạng code | Bằng chứng | Lát |
|---|---|---|---|
| F7 | `PayloadHash` lưu nhưng không so; chỉ `TaoPhieuAsync` lấy khoá; 0 ETO | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:75-91` | 2b |
| F16 | Huỷ phiếu không đưa trục 4 về `Open`; chưa có 2 cạnh | `OrderReturnService.cs:188-204`; `modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs:184-203` | 2a |
| F17 | Đợt nhận 2 không nhập kho; gửi luỹ kế thay vì phần tăng; không gộp SKU | `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:102-119`; `modules/Inventory/eCommerce.Inventory.Application/CustomerReturnGateway.cs:45-54` | 2c |
| `D-132` | Hàng lỗi/trả NCC không ghi sổ kho | `OrderReturnAppService.cs:105-107` | 2c |
| F18 | `RefundAmount = (UnitPrice − Discount) × q` | `modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:382` | 2b |
| F19 | Tạo phiếu không kiểm "đã giao", "cửa sổ" (chỉ chặn `Cancelled`) | `OrderReturnService.cs:95-98` | 2b |
| F20 | Hoàn tay không trần, không chứng từ | `OrderReturn.cs:303-318` | 2a (trần phiếu), 2e (chứng từ, trần giao dịch) |
| Trục tiền | Không có `OrdRefunds`, `RefundStatus`, `TaxRefundedAmount` | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:270-275` (3 `DbSet`) | 2a, 2e |
| Port hoàn tiền | Chưa có `IPaymentRefundPort` | `modules/PaymentHub/eCommerce.PaymentHub.Application.Contracts/` | 2e, 2f |
| Sổ khách | Sales 0 lời gọi; chưa có cột dấu; cổng Loyalty chưa có B1/B2 | `modules/Loyalty/eCommerce.Loyalty.Application.Contracts/ILoyaltyEarnGateway.cs:15-47`; `modules/Sales/eCommerce.Sales.Application/OrderStatusAppService.cs:76-90` | 2d |
| `ShipmentReturnedEto` | Đã phát; lúc đo Sales chưa nghe. **Đã làm ở `W30-2h`:** `OrderShipmentReturnedHandler` (§5.7) | `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentDeliveryEtos.cs:70`; `modules/Sales/eCommerce.Sales.Application/OrderShipmentReturnedHandler.cs:28` | 2h |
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
| N6 | `CustomerReturnGateway` và `PosStockGateway` kế thừa `ApplicationService` mà không tắt remote ⇒ lộ route nhập/xuất kho không kiểm quyền; `api/app/pos-stock-gateway` đo thấy trên HTTP thật ở N300 | Người đăng nhập bất kỳ nhập, xuất kho khống | **Đã làm ở `W30-2c`:** cả hai gắn `[RemoteService(IsEnabled = false)]`; test HTTP `N6_cong_kho_noi_bo_KHONG_co_route` (`test/eCommerce.IntegrationTests/InventoryCongNoiBoHttpTests.cs:13`). Hai lớp vẫn kế thừa `ApplicationService`: ngoại lệ đích danh của luật B5 (§2) |
| N7 | `ReturnNumber` sinh bằng `COUNT` phiếu trong ngày (`OrderReturnService.cs:106`) ⇒ hai đơn cùng lúc trùng số | `23505` ra `500` | Bắt theo tên `IX_OrdReturns_TenantId_ReturnNumber`, thử lại một lần bằng UoW mới (khuôn ở §5.1), lát 2b |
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
src/eCommerce.Web ──▶ Loyalty.Application (+ DependsOn)      (MỚI, D-663 — lắp ráp tiến trình; Host đã có)
```

**Đúng 2** `ProjectReference` mới **giữa các module** (hai dòng "MỚI" đầu). Dòng `src/eCommerce.Web` không tính vào số này: Web chạy app service của Sales ngay trong tiến trình, nên phải nạp `LoyaltyApplicationModule` thì `/TraHang`, `/DonHang` mới dựng được `ILoyaltyEarnGateway` (`D-663`, cùng khuôn `D-293`).

**Khoá ở Web chỉ có tác dụng trong tiến trình Web** (`LocalAbpDistributedLock`, `D-294`): khoá `Redeem` của khách, lấy khi đóng phiếu ở Web (`B2`), **không** loại trừ với Host. Giao đơn không lấy khoá này, vì `B1` nhận `diemSuDung = 0`. Chấp nhận, vì DB vẫn chặn sai số: lệch phiên bản (`xmin` của `LoyCreditLots`, `ConcurrencyStamp` của `Customer`) ⇒ bên thua nhận `Loyalty:0005` rồi thao tác lại; trùng bút toán ⇒ unique của `LoyLedgerEntries` làm rollback cả UoW. Không thêm Redis vào Web.

**Không vòng** (đọc csproj N296): `Loyalty.Application.Contracts` chỉ tham chiếu `Kernel`; `Sales.Application.Contracts` chỉ tham chiếu `Sales.Domain` + `Pricing.Application.Contracts`, không chạm `Customers`. Chiều ngược luôn là project `Application`, không phải `Contracts`.

| # | Luật | Cách giữ |
|---|---|---|
| B1 | Chủ bảng: `Sales` = `Ord*`; `PaymentHub` = `PayTransactions`, `PayRefunds`; `Inventory` = `Inv*`; `Loyalty` = `Loy*`; `Customers` = `Cus*`. **0** FK chéo module; `OrdRefunds.PaymentTransactionId`/`PaymentRefundId` là tham chiếu mềm | test reflection `HasOne` ngoài module = 0 |
| B2 | `modules/Sales/**`: **0** lời gọi `ICustomerLedger` (`D-168`, `TC-51` của `LOY-001`); **0** kiểu `PaymentTransaction`/`PaymentRefund` | test quét mã mới, khuôn `test/eCommerce.Tests/CrossCutting/SalesModuleKienTrucTests.cs:92-122` |
| B3 | Sales dùng Loyalty chỉ qua `ILoyaltyEarnGateway`; `Customers` dùng Sales chỉ qua `ISalesCustomerTurnoverReader` | test liệt kê đích danh, cùng khuôn |
| B4 | `modules/Sales/**` chỉ dùng namespace `ShippingHub.Events` (test có sẵn, `D-626`) ⇒ handler §5.7 so `StatusSource` bằng tên chuỗi, không `using` namespace enum | test có sẵn |
| B5 | Mọi cổng/port có `[RemoteService(IsEnabled = false)]` ⇒ 0 route. Cổng/port **mới** không kế thừa `ApplicationService`. Hai ngoại lệ đích danh, đã kế thừa từ trước nên chỉ gắn thêm attribute: `CustomerReturnGateway` (`CustomerReturnGateway.cs:15-16`), `PosStockGateway` (`PosStockGateway.cs:13-14`) | `InventoryModuleKienTrucTests.Cong_noi_bo_KHONG_thanh_route__ngoai_le_dich_danh` (`test/eCommerce.Tests/CrossCutting/InventoryModuleKienTrucTests.cs:76`): liệt kê ngoại lệ bằng tên lớp, quét `*Gateway` và `*Port` ở `Application` của `Inventory`, `Loyalty`, `PaymentHub`, `Sales`; test HTTP của N6; `route-check.ps1` |

Hai bảng hoàn tiền **không** trùng nghĩa (trả lời Q7 của SRS): `OrdRefunds` = chứng từ nghiệp vụ của phiếu trả, gồm cả hoàn tay cho đơn COD; `PayRefunds` = một lần hoàn trên một giao dịch cổng. Số "đã hoàn trên giao dịch" chỉ có ở `PayTransactions.RefundedAmount`.

---

## 3. Hợp đồng

### 3.1 `IPaymentRefundPort` — `PaymentHub.Application.Contracts`; bên gọi: `Sales`

| Method | Việc | UoW | Bên gọi |
|---|---|---|---|
| `Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId)` | Giao dịch **đã thu** của đơn: `PaymentTransactionId`, `ProviderCode`, `Currency`, `CollectedAmount`, `RefundedAmount`, `RefundableAmount`. Không có ⇒ `null`; nhiều hơn một giao dịch đã thu ⇒ NÉM `eCommerce:Payment:0012` (`D-665`), không đoán. "Đã thu" gồm cả giao dịch đã hoàn hết | của bên gọi | 2e, 2f |
| `Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request)` | Thêm dòng `PayRefunds` `DaHoan` + `RegisterRefund` + `PaymentRefundedEto`. 0 lời gọi cổng | của bên gọi | 2e |
| `Task<Guid> PrepareAsync(GatewayRefundRequest request)` | Giữ khoá giao dịch, kiểm tiền tệ, lần hoàn chưa rõ (`Payment:0011`), số còn hoàn được (`Payment:0002`), giao dịch đã thu (`Payment:0003`); thêm dòng `PayRefunds` `ChoXacNhan`, trả `PaymentRefundId`. 0 lời gọi cổng, không đổi số đã hoàn | của bên gọi | 2f |
| `Task<PaymentRefundOutcomeDto> ExecuteAsync(Guid paymentRefundId)` | Gọi cổng **một** lần, chờ tối đa 10 giây, ghi kết quả ở UoW riêng. Đã gửi lệnh thì không NÉM nữa: cổng lỗi, hết giờ hoặc không ghi được DB ⇒ `Unknown` | ngoài transaction | 2f |
| `Task<PaymentRefundOutcomeDto> QueryAsync(Guid paymentRefundId)` | **Đọc dòng `PayRefunds` trước.** Đã `DaHoan`/`TuChoi` ⇒ trả ngay `Succeeded`/`Failed`, 0 lời gọi cổng. Dòng `ChoXacNhan`/`KhongXacDinh` thì hỏi cổng một lần, nhưng hôm nay câu trả lời **chỉ vào log** và luôn trả `Unknown` (§5.6 (ii)) | ngoài transaction | 2f |

- `ManualRefundRequest`: `PaymentTransactionId`, `Amount`, `Currency`, `Reason`, `PerformedBy`, `CorrelationId`. `Reason` do Sales ghép `MANUAL:{ReturnNumber}:{EvidenceReference}`; `PerformedBy` là người đang đăng nhập. `GatewayRefundRequest`: cùng sáu trường, `Reason` = `RMA:{ReturnNumber}`. Thiếu `Reason`/`PerformedBy` thì `PaymentRefund` NÉM (`PaymentRefund.cs:138-148`). `Currency` khác giao dịch gốc ⇒ NÉM. Mã `RF001`… do `PaymentHub` tự sinh. `CorrelationId` chỉ dùng cho sự kiện và log (`PayRefunds` không có cột này).
- `PaymentRefundOutcomeDto`: `PaymentRefundId`, `Status` (`Succeeded` · `Failed` · `Unknown`), `ProviderRefundId`, `FailureCode`. Ánh xạ: `DaHoan` ⇒ `Succeeded`; `TuChoi` ⇒ `Failed`; `ChoXacNhan` **và** `KhongXacDinh` ⇒ `Unknown`.
- **Từ chối phải có mã** (`D-670` (4)): `ExecuteAsync` thấy cổng "từ chối" mà mã phản hồi trống ⇒ ghi `KhongXacDinh`, không ghi `TuChoi`. Ví dụ cổng trả phản hồi rỗng: có thể nó đã trả tiền. Kết luận `Failed` vì vậy luôn kèm `FailureCode`; `OrderRefund.GhiKetQuaCong` NÉM `Sales:0010` nếu thiếu. Luật này nằm ở port, `LuatGhiNhanHoanTien` và `HoanTienAsync` không đổi.
- **`Payment:0002` không ra khỏi Sales** (`D-667`): lần hoàn khác chen giữa lúc Sales đọc số dư và lúc port giữ khoá ⇒ port NÉM `Payment:0002`, Sales đổi thành `Return:0007` (`409`), giữ lỗi gốc, 0 ghi. Một hàm dịch dùng chung cho `RecordManualAsync` và `PrepareAsync`: `OrderReturnAppService.DichLoiVuotTranGiaoDichAsync`. Mã khác để nổi lên nguyên vẹn. `Payment:0002` không map ở Host, API của `PAY-001` không đổi.
- **Vì sao `QueryAsync` đọc bảng trước:** `ExecuteAsync` ghi kết quả ở UoW của `PaymentHub`, rồi Sales mới ghi UoW 2 (§5.6). UoW 2 hỏng thì `PayRefunds` đã biết kết quả mà phiếu còn `Processing`. Nếu chỉ hỏi cổng, phiếu kẹt "chưa rõ" dù hệ thống đã có câu trả lời.
- **"Đúng một lần" là trách nhiệm của bên gọi.** Dòng đã chuẩn bị mà chưa gửi và dòng cổng đã nhận đều là `ChoXacNhan`, nên `ExecuteAsync` không tự phân biệt được. Nó chỉ chặn được dòng đã có dấu trả lời của cổng (khác `ChoXacNhan`, hoặc đã có mã phản hồi): log `Error`, trả kết quả cũ, không gửi lại. Chỉ `HoanQuaCongAsync` được gọi, ngay sau khi UoW 1 commit. Test quét mã giữ đúng **một** nơi gọi `ExecuteAsync` của port: `OrderReturnHoanQuaCongTests.Dung_mot_noi_gui_lenh_hoan__job_doi_soat_khong_bao_gio_gui`.
- **Giao dịch còn lần hoàn chưa rõ** (`D-657` (4)): `RecordManualAsync` và `PrepareAsync` giành khoá `payments:refund:{paymentTransactionId}` (cùng tên với `PaymentAppService.cs:298`, giữ tới hết UoW), rồi NÉM `eCommerce:Payment:0011` nếu giao dịch còn dòng `PayRefunds` `ChoXacNhan`/`KhongXacDinh`, kể cả dòng không thuộc phiếu trả nào. 0 ghi. Lý do: `RefundableAmount` không trừ các dòng đó, còn Sales thì không nhìn thấy chúng.
- Vì sao hoàn tay cũng qua port: số "còn hoàn được" phải trừ cả phần hoàn tay, nếu không lần hoàn qua cổng sau đó sẽ trả hai lần. Trục 2 của đơn vẫn chỉ đổi ở `OrderPaymentStatusHandler` (`modules/Sales/eCommerce.Sales.Application/OrderPaymentStatusHandler.cs:106-126`).
- Lõi ghi một lần hoàn đã tách khỏi `PaymentAppService` ở 2e: `PaymentRefundRecorder` (`modules/PaymentHub/eCommerce.PaymentHub.Application/PaymentRefundRecorder.cs:15`), không kiểm quyền, không giành khoá, không gọi cổng. `HoanTienAsync` và port dùng chung (một luật, giữ `LuatGhiNhanHoanTien`). `PaymentHub`: **0** migration.

### 3.2 `ICustomerReturnGateway` — thêm 2 method (chủ `Inventory`)

**Nhập hàng lỗi (có từ 2c):** `Task<Guid> NhapHangLoiKhachTraAsync(Guid warehouseId, string number, IReadOnlyCollection<(string Sku, int Quantity)> lines, DateTime atUtc, string? note = null)`

- Tạo **một** chứng từ `CustomerReturn` + ghi sổ ngay. Mỗi dòng sinh cặp `CustomerReturn` + `DamagedIn` trong **một** lần `GhiSoAsync`. Idempotent theo `number`; chứng từ đã có mà **không** thuộc nhánh hàng lỗi ⇒ NÉM. `number` phải kết thúc `-L`.
- Cách báo cho `StockPostingService` (`D-132`: 0 enum, 0 migration): thêm tham số tuỳ chọn cho `StockPostingService.GhiSoAsync` (`modules/Inventory/eCommerce.Inventory.Domain/StockPostingService.cs:58`), kế hoạch bút toán lấy từ hàm thuần mới trong `TinhButToanChungTu`. Tham số chỉ hợp lệ với `Type = CustomerReturn`, khác ⇒ NÉM. An toàn vì cổng tạo và ghi sổ trong cùng lời gọi, không có bản nháp chờ.
- `NhapHangKhachTraAsync` **không đổi** chữ ký.

**Kiểm kho nhận (✅ `W30-4`, `D-682`):** `Task KiemKhoNhanAsync(Guid warehouseId)`

- Chỉ đọc: 0 ghi, không giành khoá. Kho không có (kể cả đã xoá hoặc của tenant khác) hoặc đã ngừng dùng ⇒ NÉM `eCommerce:Inventory:0002` + `lyDo`. Kho dùng được ⇒ trả về, không kèm dữ liệu kho.
- Phép kiểm tách từ `CustomerReturnGateway.NhapAsync` (`modules/Inventory/eCommerce.Inventory.Application/CustomerReturnGateway.cs`) thành **một** hàm dùng chung. `NhapAsync` gọi nó ở đúng chỗ kiểm cũ, sau nhánh trả chứng từ cũ theo `number`.
- 0 route, không kiểm quyền, như hai method kia: quyền do app service của Sales kiểm. Bên gọi: `OrderReturnAppService.TaoPhieuAsync` và `DuyetAsync`, qua delegate (§5.1, §5.2).
- `OrderReturnApiTests.TC39_so_luong_cung_mot_kieu_tren_chuoi_don_tra_kho` đòi mỗi method của cổng có đúng một danh sách số lượng, nên đã loại đúng method này **theo tên** (`nameof(ICustomerReturnGateway.KiemKhoNhanAsync)`) và ghim chữ ký của nó chỉ có mã kho; không loại theo hình dạng tham số, không bỏ phép so.
- Đường lùi: bỏ hai lời gọi và method; 0 migration, 0 dữ liệu.

### 3.3 Sổ khách: `B1`, `B2` và một hàm chuyển `Delivered`

- Thêm vào `ILoyaltyEarnGateway` đúng chữ ký `LOY-001-arch` §3.1: `GhiNhanDiemDonHangAsync(customerId, orderId, tienHang, diemSuDung, noTang, nguon)` và `GhiNhanDaoDiemTraHangAsync(customerId, orderId, returnId, T, V, vTruoc, noGiam, nguon)`. Hiện thực trong `LoyaltyEarnGateway`, dùng lại khuôn `A1`/`A3`.
- `Sales.Application`: lớp nội bộ `OrderFulfillmentTransition` là **cửa duy nhất** gọi `Order.ChuyenThucHien`. Vào `Delivered` + có khách + dấu `null` ⇒ gọi `B1` (`tienHang = Subtotal − DiscountTotal`, `nguon = "ORD:{Number}"`) rồi đặt `CustomerLedgerPostedAtUtc`, cùng UoW; `B1` ném ⇒ rollback. Hai nơi gọi hiện có đổi sang cửa này: `OrderStatusAppService.cs:76`, `DonHangAppService.cs:198`. Handler §5.7 (lát 2h) cũng đi qua cửa này.
- **Tiền tệ khác VND** (`D-664`): cũng trong nhánh đó, sau `ChuyenThucHien` và trước `B1`, `Order.Currency` không phải `VND` (mã lạ cũng tính là khác) ⇒ NÉM `eCommerce:Money:0001`, UoW rollback: đơn giữ trạng thái cũ, 0 bút toán, 0 dấu. Không bỏ qua, không quy đổi. Đơn không có khách không bị chặn. `B2` không cần kiểm lại vì đơn có dấu chắc chắn là VND. Chữ ký `B1`/`B2` không đổi.
- Đóng phiếu: đơn có khách và dấu ≠ `null` ⇒ gọi `B2` với `T = Subtotal − DiscountTotal`, `V` = Σ tiền hàng của các phiếu **đã đóng** kể cả phiếu này, `vTruoc` = `V` không tính phiếu này, `noGiam = 0`, `nguon = "RMA:{ReturnNumber}"`. Tiền hàng của phiếu = Σ `RefundAmount` − `TaxRefundedAmount`. Chống trùng: `Closed` là hấp thụ + unique `LoyLedgerEntries`.
- `ISalesCustomerTurnoverReader.GetAsync(Guid customerId)` → `(decimal PostedAmount, decimal ReversedAmount)`, khai ở `Sales.Application.Contracts`, chỉ đọc, 0 kiểm quyền. Bên gọi: `CustomerAppService.GetDoiChieuSoDuAsync` (`modules/Customers/eCommerce.Customers.Application/CustomerAppService.cs:1092-1124`), thêm hai vế đơn Sales (`D-133` (6)); công thức POS giữ nguyên.

### 3.4 Sự kiện (`Sales.Application.Contracts/Events`)

6 ETO của SRS §7.1: `OrderReturnRequestedEto`, `OrderReturnApprovedEto`, `OrderReturnRejectedEto`, `OrderReturnReceivedEto`, `OrderReturnedEto`, `RefundIssuedEto`.

- Tất cả là **thông báo** (`INotificationEvent`): mọi trường là cột ghi cùng transaction, mất sự kiện không mất dữ liệu (khuôn `D-628`). Test reflection giữ danh sách trường đóng. Bên nhận ra quyết định tiền (`REP-001`, `ACC-001`, `EINV-003`) phải có đường đọc lại — nợ có chủ của từng bên (`D-538`).
- Phát trong UoW đổi trạng thái, `useOutbox: true`. Trường chung khai ở `OrderReturnEtoBase` (`modules/Sales/eCommerce.Sales.Application.Contracts/Events/OrderReturnEtos.cs:10`): `EventId`, `OccurredOn`, `ReturnId`, `OrderId`, `TenantId`, `ChannelCode`, `AggregateVersion`, `CorrelationId` (`BR-XC-002-020`). `EventId` trùng dòng `OrdReturnHistory` của lần đổi đó; `AggregateVersion` = `OrdReturns.Version`. Domain phát qua `IOrderReturnEventPublisher`, hiện thực ở `Sales.Application`. `OrderReturnReceivedEto` mang **mọi** dòng của phiếu với số luỹ kế và ghi rõ trong chú thích: **cấm** ghi kho từ sự kiện này.
- WP-30 không có bên nhận nào cho 6 ETO. SRS đã ký danh sách này nên vẫn phát; ngoài các trường chung ở trên, không thêm trường nào ngoài §7.1. "Chốt tiền hoàn" và huỷ phiếu không có ETO riêng.

### 3.5 API, quyền, Setting, metric

**API (có từ 2g):** `OrderReturnsController` (`src/eCommerce.HttpApi/Controllers/OrderReturnsController.cs:15-18`), `[Route("api/v1/order-returns")]`, 12 route, uỷ quyền 1:1 cho `IOrderReturnAppService` (giữ tên method tiếng Việt có sẵn). Cấp class đòi `Orders.Default`, nên mỗi route cần **cả** `Orders.Default` **và** quyền ở bảng dưới. App service gắn `[RemoteService(IsEnabled = false)]` nên không có route quy ước thứ hai.

| Route | Method app service | Quyền |
|---|---|---|
| `GET /` (phân trang + lọc 3 trục, đơn, khoảng ngày) | `GetPagedAsync` | `Orders.Return.View` |
| `GET /{id}` · `GET /{id}/history` | `GetAsync` · `GetHistoryAsync` | `Orders.Return.View` |
| `POST /` · `POST /{id}/cancel` | `TaoPhieuAsync` · `HuyAsync` | `Orders.Return.Request` |
| `POST /{id}/approve` · `/reject` | `DuyetAsync` · `TuChoiAsync` | `Orders.Return.Approve` |
| `POST /{id}/receipt` | `NhanHangAsync` + `ReceiptRevision` bắt buộc | `Orders.Return.Receive` |
| `POST /{id}/refund/manual` | `GhiNhanHoanTienAsync` + `AttemptNo`, `EvidenceReference` | `Orders.Return.RefundManual` |
| `POST /{id}/refund/settle` | `ChotTienHoanAsync(id, ChotTienHoanInput)`. DTO riêng, không dùng `LyDoTraHangInput`: `LyDo` không gắn `[Required]` nên thiếu lý do ra `Sales:0010` của domain, không phải lỗi validation | `Orders.Return.RefundManual` |
| `POST /{id}/refund` | `HoanQuaCongAsync(id, HoanQuaCongInput)`, input `{ AttemptNo, SoTien }` (tắt mặc định). `AttemptNo` không gắn `[Range]`: thiếu hoặc sai ra `Sales:0010` của domain. Trả `200` **chỉ khi tiền đã ra**, mọi kết quả khác đều NÉM (`D-670`, §5.6) | `Payments.Refund` |
| `POST /{id}/close` | `DongAsync` | `Orders.Return.Approve` |

- Quyền mới: 3 (`Return.Receive`, `Return.View`, `Return.RefundManual`), khai ở **cả** hằng `src/eCommerce.Domain.Shared/eCommerceConsts.cs:99` và provider. Trước WP-30, nhận hàng và đóng phiếu cùng dùng `Orders.Manage`, hoàn tay dùng `Return.Approve`, xem phiếu dùng `Orders.Default`. Đổi quyền ở lát sửa chính thao tác đó (2c nhận, 2d đóng, 2e hoàn tay, 2g xem), kèm điều kiện hiện nút của `TraHangController`. Từ 2g, màn `/TraHang` cũng đòi `Return.View`, vì trang này đọc phiếu qua `GetListAsync`. Vai trò tự tạo không tự có quyền mới: `ops` phải gán trước phát hành (R11). Đóng phiếu: §9 S9.
- Setting mới, khai cạnh `Orders.ReturnWindowDays` (`shared/eCommerce.Kernel/Settings/ChinhSach.cs:55`): `Orders.ReturnDeadlineDays` = 14, `Returns.RequireGoodsReceipt` = `true`, `Returns.MaxRefundAttempts` = 3, `Returns.GatewayRefundEnabled` = **`false`**. Chuỗi không đọc được ⇒ dùng mặc định + log `Warning`; riêng `GatewayRefundEnabled` ⇒ coi là tắt.
- Metric: 4 tên của SRS §8.5 vào `eCommerceMetricNames` + instrument + cập nhật `XC-005` §5.1 (BA). Khai tên ở lát **có nơi phát**: `sales_return_requested_total` ở 2b; `sales_return_closed_total`, `sales_refunded_minor_units_total` ở 2e; `sales_refund_unknown_total` ở 2f. Đóng phiếu thành công và tiền hoàn đếm **sau commit**. Tiền hoàn có nhãn `succeeded` từ 2e, thêm `failed`/`unknown` từ 2f: một lần hoàn có thể đếm ở `unknown` rồi đếm tiếp ở nhãn kết luận, nên tiền **đã ra** chỉ đọc ở `succeeded`.
- `sales_refund_unknown_total` có nhãn `channel` và `result` (`D-671` (3)): `unknown` = +1 đúng một lần khi lần hoàn sang `Unknown`, đọc **số khoản** ở đây; `overdue` = +1 **mỗi nhịp job** cho mỗi lần hoàn quá 24 giờ chưa kết luận, chỉ để cảnh báo, không phải số khoản. Cả hai bình thường bằng 0.

### 3.6 Mã lỗi

| Mã | HTTP | Ném khi |
|---|---|---|
| `eCommerce:Return:0002` | `409` | xung đột phiên bản lúc lưu: `AbpDbConcurrencyException`, trùng unique của dòng lịch sử, hoặc trùng một trong ba unique của `OrdRefunds` (đoạn cuối mục này) |
| `0005` | `409` | đơn chưa giao, thiếu mốc giao, quá cửa sổ |
| `0007` | `409` | vượt số đề nghị còn lại của phiếu **hoặc** số còn hoàn được của giao dịch, kể cả khi vượt vì lần hoàn khác vừa chen vào (`D-667`) |
| `0008` | `409` | hoàn qua cổng khi không có giao dịch đã thu |
| `0009` | `502` | **chưa rõ hoặc chưa ghi được** kết quả (`D-670` (3)). Chưa rõ, gồm cả cổng từ chối không kèm mã: commit `Unknown` rồi mới ném. Không ghi được UoW 2: lần hoàn giữ `Processing`. Cả hai để job xử lý, người dùng **không** được hoàn lại |
| `0010` | `400` | hoàn **qua cổng** khi phiếu đã đủ `MaxRefundAttempts` lần `Failed` qua cổng (`Method = 0 AND Status = 2`, đếm cả đời phiếu). Hoàn tay không ra mã này (`D-657`) |
| `0012` | `409` | đóng/huỷ phiếu khi tiền chưa ngã ngũ |
| `0013` | `400` | hoàn tay thiếu chứng từ |
| `0015` *(mới, ngoài SRS)* | `409` | hoàn qua cổng khi `GatewayRefundEnabled = false` |
| `0016` *(mới, `D-670` (2))* | `409` | cổng **từ chối rõ**, có mã: commit `Failed` + `FailureCode` rồi mới ném, kèm `returnId`, `attemptNo`, `failureCode`. Tiền chưa ra, được thử lại hoặc hoàn tay. Không chép nguyên văn phản hồi của cổng. Job ghi `Failed` thì không ném |
| `eCommerce:Sales:0010` | `409` (`D-654`) | giữ mã theo `D-140`; các nhánh sai `ReceiptRevision`/`AttemptNo`, đợt rỗng cũng dùng `0010` + `lyDo`. Thêm: (a) hoàn tiền khi `GoodsStatus ≠ Received` mà `RequireGoodsReceipt = true`, hoặc khi `NotReturned` bất kể cờ; (b) hoàn tiền, chốt tiền hoàn hoặc đóng **phiếu cũ sai tiền** (cột phân bổ `NULL`, `AQ7`); (c) hoàn hoặc chốt khi lần hoàn trước còn `Processing`/`Unknown`; (d) đóng phiếu `NotReturned`; (e) hoàn tiền, tay hoặc qua cổng, khi phiếu còn `Requested`, bất kể cờ (`D-681`, ✅ `W30-4`) |
| `eCommerce:Payment:0002` *(có sẵn, chủ `PaymentHub`)* | không map | **không ra tới client của phiếu trả**: Sales đổi thành `Return:0007` (`D-667`, §3.1). API hoàn tiền của `PAY-001` vẫn ra `403` |
| `eCommerce:Payment:0011` *(mới, chủ `PaymentHub`)* | `409` | hoàn tay hoặc qua cổng khi giao dịch gốc còn lần hoàn chưa rõ kết quả (§3.1). Hằng số `ConLanHoanChuaRo` (`modules/PaymentHub/eCommerce.PaymentHub.Domain/Payments/PaymentErrorCodes.cs:86`) |
| `eCommerce:Payment:0012` *(mới, chủ `PaymentHub`)* | `409` (`D-665`) | hoàn tay hoặc qua cổng khi đơn có nhiều hơn một giao dịch đã thu (§3.1). Hằng số `NhieuGiaoDichDaThu` (`PaymentErrorCodes.cs:92`). Tải lại hay thử lại không giúp: người phải đối chiếu các giao dịch của đơn; thông điệp **không** gợi ý "chốt tiền hoàn". Chưa có lối ra ⇒ `AQ13`. `Payment:0010` giữ nghĩa cũ, không map |
| `eCommerce:Sales:0011` | `400` (`D-654`) | trả vượt số đã mua |
| `eCommerce:Order:0010` | `403` (giữ nguyên, **không** map ở WP-30 — `D-654` (4)) | gọi đường cũ: `RequestReturnAsync`/`ApproveReturnAsync` (`D-652`); `TraHangAsync` (chờ `AQ10`). `Order:0001`/`0006` cũng vẫn `403` ⇒ FE đọc `error.code` |
| `eCommerce:Inventory:0002` *(có sẵn, chủ `Inventory`)* | `403` (không map, `D-682`) | kho nhận không có hoặc đã ngừng dùng, kèm `lyDo`. Kiểm khi nhận hàng, tạo phiếu và duyệt phiếu (hai chỗ sau: ✅ `W30-4`, §5.1, §5.2) |
| `eCommerce:Money:0001` | `400` (đã map) | đơn có khách, tiền tệ khác `VND`, chuyển sang `Delivered` (`D-664`, §3.3) |
| `eCommerce:Messaging:0001` | `409` (đã map) | cùng `IdempotencyKey` khác nội dung. SRS ghi `0002` là **sai mã**: `0002` = đang xử lý (`modules/Messaging/eCommerce.Messaging.Domain/Idempotency/MessagingErrorCodes.cs:14-17`) |

Map ở Host tại `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:586-601`, gồm cả `Payment:0011`, `Payment:0012`; mã không map thì ra `403`.

**Phiếu không có hoặc thuộc tenant khác ⇒ `404`, không có `error.code`**, ở cả đường đọc lẫn đường ghi: `OrderReturnService.KhoaVaLayAsync` ném `EntityNotFoundException` (`modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:973`), trước 2g đường ghi ra `Sales:0010`. Màn MVC `/TraHang` bắt lỗi này, rollback rồi hiện "không tìm thấy phiếu trả".

**Giá trị enum từ ngoài vào chỉ nhận đúng một tên**, không phân biệt hoa thường; số (`99`) và danh sách phẩy (`Approved,Rejected`) đều bị từ chối. `disposition` sai ⇒ `Sales:0010`. Bộ lọc `status`/`goodsStatus`/`refundStatus` sai ⇒ `400` validation, không có `error.code`, không lặng lẽ bỏ bộ lọc.

**Lỗi ràng buộc DB có hai lớp:**

1. **Đường lưu của Sales** (`OrderReturnService.LuuAsync`): trùng `IX_OrdRefunds_TenantId_ReturnId_AttemptNo`, `…_IdempotencyKey` hoặc `…_ReturnId_Open` nghĩa là người khác vừa ghi lần hoàn của chính phiếu này ⇒ `Return:0002` (`409`), như lệch phiên bản. Danh sách: `SalesConsts.IndexLanHoanTien` (`modules/Sales/eCommerce.Sales.Domain/SalesConsts.cs:22`).
2. **Bộ lọc chung** (`shared/eCommerce.Kernel/Data/ViPhamRangBuocDb.cs:396-418`): khai đủ 4 unique, 3 CHECK của `OrdRefunds` và 2 CHECK của phiếu/dòng trả. Lớp này chỉ gặp khi ghi ngoài `LuuAsync`; ở đó ba unique trên ra `Sales:0010`. Unique `…_ProviderCode_ProviderRefundId` không nằm trong lớp 1 nên luôn ra `Sales:0010`: trùng mã hoàn của cổng không phải xung đột phiên bản.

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

- **Chứng từ hoàn tay:** `btrim` trong CHECK chỉ cắt dấu cách. Chuỗi toàn tab hoặc xuống dòng lọt qua DB, nên tầng ứng dụng phải tự chặn bằng `0013`.
- **`OrdRefunds.Method`** đặt theo thao tác: hoàn tay = `Manual` (1), qua cổng = `Original` (0). **Không** copy `OrdReturns.RefundMethod`: một phiếu có thể có cả hai loại, copy sẽ làm sai CHECK chứng từ lẫn phép đếm `0010`.
- **Hai cột phân bổ:** phiếu mới luôn ghi số, tổng cấp đơn bằng 0 thì ghi `0`. `NULL` chỉ có nghĩa là phiếu cũ sai tiền (`AQ7`); để `NULL` ở phiếu mới là tự chặn phiếu đó.
- **Hai cột số lượng phải có code ghi ngay trong lát migration (2a).** `DEFAULT 0` chỉ để thêm cột được trên bảng có dữ liệu; để nguyên `0` thì `CK_OrdReturnLines_Snapshot_HopLe` chặn **mọi** dòng trả mới. Constructor của `OrderReturnLine` nhận hai tham số bắt buộc, không có giá trị mặc định; `OrderReturnService` đọc `ReturnedQuantity` **trước** `TangTra`.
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

**`Sales:Workers:Enabled` là cờ mới** (`appsettings`, khuôn `ShippingHub:Workers:Enabled`, `D-534`), khai ở lát 2f, mặc định **`false`**: tắt thì không đăng ký worker và log một dòng `Warning` lúc khởi động. Sau cờ có đúng hai job: đối soát hoàn tiền (2f, §5.6) và phiếu quá hạn (2h, §5.8), cả hai đã có code. `OrderDerivedStatusScanWorker` có sẵn **không** nằm sau cờ này. Production phải bật cờ, nếu không phiếu quá hạn đứng yên (§8, việc của `ops`).

🚨 `pg_dump` trước khi áp lên DB có dữ liệu, ghi đường dẫn vào handover. Áp bằng `DbMigrator` bản mới build rồi kiểm `__EFMigrationsHistory` và `indnullsnotdistinct` của 4 index. Test đếm phải đổi: `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs:261` `143L → 147L` + tên index đích danh; sinh lại `Assets/schema.sql` rồi chạy **cả bộ** integration. `tools/kiem-e2e.ps1` có **hai** câu chèn dòng trả thiếu cột snapshot (`:1691`, `:1967`) ⇒ vướng CHECK mới, phải sửa **cùng lát** (bảng thứ hai của §6).

---

## 5. Luồng

### 5.1 Tạo phiếu (2b)

Thứ tự trong khoá `sales:return:{tenant}:{orderId}`, giữ tới hết UoW:

1. Tra `IdempotencyKey`: có ⇒ `PayloadHash` khác thì `Messaging:0001`, giống thì trả phiếu cũ với `AlreadyExists = true`. Mã băm thêm `WarehouseId` + `ReasonCode`; phiếu cũ băm theo công thức cũ ⇒ so cả hai công thức.
2. Đơn `Cancelled` ⇒ `Sales:0010`; đơn chưa `Delivered`, thiếu mốc giao hoặc quá cửa sổ ⇒ `0005`. Mốc giao lấy như `OrderStatusAppService.cs:169-186`. Kiểm trạng thái trục 4 để máy trạng thái ném `Order:0001`/`0006`. ✅ `W30-4` (`D-682`): cuối bước này kiểm kho nhận, hỏng ⇒ `Inventory:0002`, 0 ghi. Phải đứng **sau** bước 1, để gửi lại đúng yêu cầu cũ vẫn trả phiếu đã có dù kho vừa ngừng, và **trước** bước 3, vì `TaoDongTraAsync` ở bước đó đã giữ chỗ `ReturnedQuantity`.
3. Tính tiền bằng **hàm thuần** `ReturnRefundCalculator` ở `Sales.Domain`: phân bổ giảm/thuế cấp đơn trên **mọi** dòng (`MoneyAllocator`, thứ tự `OrderLine.Id`), rồi khuôn luỹ kế của BR-005. `RefundAmount = TienHang + Thue`; `TaxRefundedAmount = Σ Thue`. Dòng có `r0 > 0` mà snapshot cũ khác số vừa tính ⇒ NÉM. Mọi dòng ghi số vào cả hai cột phân bổ (`0` khi đơn không có giảm/thuế cấp đơn), không để `NULL`.
4. `RefundStatus` ban đầu: Σ `RefundAmount` = 0 ⇒ `NotRequired`, còn lại ⇒ `Pending` (chờ `AQ3`). Phần này và hai cột số lượng làm **ở 2a**, cùng migration.
5. Ghi phiếu, dòng, lịch sử, `ReturnedQuantity`, trục 4, ETO — một UoW. ETO phát từ lát 2e.

**Trùng số phiếu (N7):** `23505` làm hỏng transaction đang chạy nên không thử lại bên trong được. Khuôn: method và action đều `[UnitOfWork(isTransactional: false)]`; `TaoPhieuAsync` giành khoá theo đơn, rồi mỗi lần thử mở một UoW `requiresNew: true, isTransactional: true` chạy bước 1–5. Chỉ bắt `23505` của `IX_OrdReturns_TenantId_ReturnNumber`, thử lại đúng một lần; index khác hoặc hỏng lần hai ⇒ NÉM. Khoá giữ ngoài cả hai lần thử, nhả sau khi commit, nên cũng đóng luôn N3 cho thao tác tạo.

### 5.2 Duyệt, từ chối, huỷ (2a, 2b)

- Khoá theo phiếu `sales:return:{tenant}:{returnId}` cho mọi thao tác sau khi tạo. Giữ tới hết UoW (N3). Chỉ cấm lồng hai khoá **của Sales** (ADR-12, BR-016). Khoá của module khác lấy bên trong, thứ tự cố định `sales → inventory | payments | loyalty`; hoàn tiền vì vậy giữ khoá phiếu rồi mới giành `payments:refund:{paymentTransactionId}`.
- **Huỷ** (`D-135`, chờ `AQ1`): kiểm chưa nhận hàng, chưa có tiền hoàn/đang hoàn (`0012`) → `phieu.Huy` → nhả `ReturnedQuantity` → `Order.ChuyenKetThuc(Open, "HUY_TRA")`. Phiếu `Requested` đòi đơn `ReturnRequested`, phiếu `Approved` đòi đơn `ReturnApproved`; lệch ⇒ NÉM, rollback hết.
- **Duyệt kiểm kho nhận** (✅ `W30-4`, `D-682`): giành khoá phiếu → xét trạng thái phiếu → kiểm kho → mới đổi đơn và ghi. Phiếu không còn `Requested` ⇒ `Sales:0010`, dù kho cũng hỏng. Kho hỏng ⇒ `Inventory:0002`, cả UoW rollback: phiếu giữ `Requested`, đơn và lịch sử không đổi. **Từ chối và huỷ không kiểm kho**: đó là lối ra của phiếu có kho hỏng.
- **Cách truyền phép kiểm** (✅ `W30-4`): `Sales.Domain` không tham chiếu `Inventory`, nên `OrderReturnService.TaoPhieuAsync` và `DuyetAsync` nhận delegate `Func<Guid, Task> kiemKhoNhan`, cùng khuôn `ghiVaoGiaoDich` của `GhiNhanHoanTienAsync` (`modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs`). Tham số **bắt buộc**: không giá trị mặc định, không nhận `null`, để không bên gọi nào lặng lẽ bỏ qua. `OrderReturnAppService` truyền `KiemKhoNhanAsync`. Tạo phiếu gọi delegate bên trong UoW của từng lần thử (§5.1, trùng số phiếu); gọi lại ở lần thử hai là vô hại vì chỉ đọc.
- Kho ngừng **sau khi** duyệt thì phép kiểm này không cứu được: nhận hàng vẫn NÉM, phiếu kẹt tới khi mở lại được kho. Nợ trước release ở SRS §15.3 #14.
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
| `Pending`/`Failed` → `Processing`, **cả hai đường** | kế toán | phiếu đã duyệt (`Status ≠ Requested`), bất kể cờ (`D-681`, ✅ `W30-4`); `GoodsStatus = Received` khi `RequireGoodsReceipt`; `NotReturned` ⇒ cấm bất kể cờ (`D-656`); không phải phiếu cũ sai tiền (`AQ7`); giao dịch gốc không còn lần hoàn chưa rõ (`Payment:0011`); trong trần tiền |
| như trên, **qua cổng** đòi thêm | kế toán | cờ bật (`0015`); giao dịch đã thu (`0008`); số lần `Failed` qua cổng `< MaxRefundAttempts` (`0010`). Kiểm từ cả `Pending` lẫn `Failed`: hoàn tay một phần đưa phiếu `Failed` về `Pending`, chỉ kiểm ở `Failed` thì lần thứ tư lọt |
| như trên, **hoàn tay** đòi thêm | kế toán | chứng từ (`0013`) và `AttemptNo`; **không** có trần số lần |
| `Processing` → `Succeeded` | kế toán (hoàn tay), cổng (UoW 2), hoặc job khi `PayRefunds` đã biết kết quả (`D-671` (1)) | tổng đã hoàn = Σ `RefundAmount` (so `ToMinorUnits`) |
| `Processing` → `Pending` | như trên | lần này xong nhưng **còn thiếu** — cạnh mới, §9 S5 |
| `Processing` → `Failed` | cổng, hoặc job như trên | từ chối rõ, **có mã** (`D-670` (4)) |
| `Processing` → `Unknown` | cổng, hoặc job sau 15 phút | không rõ, gồm cả từ chối không kèm mã; job chỉ đi cạnh này **sau khi đã hỏi** mà vẫn chưa rõ |
| `Unknown` → `Succeeded` / `Failed` / `Pending` | **chỉ** job, theo kết quả đã ghi ở `PayRefunds` | cấm suy đoán |
| `Pending`/`Failed` → `NotRequired` (chưa hoàn đồng nào) hoặc `Succeeded` (đã hoàn một phần) | kế toán "chốt tiền hoàn", bắt buộc lý do | cạnh mới, chờ `AQ3`; không phải phiếu cũ sai tiền (`AQ7`) |

`NotRequired`, `Succeeded` hấp thụ. Từ `Unknown` không có cạnh nào do người đi. Một chỗ khai cạnh, sai ⇒ NÉM. Mỗi lần đổi ⇒ 1 dòng `OrdReturnHistory` trục `Refund`. Hoàn tay đi hai cạnh trong một lời gọi (`→ Processing → Succeeded | Pending`), mỗi cạnh tăng `Version` một lần, nếu không hai dòng lịch sử trùng `IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter`.

**Bằng chứng của lần hoàn qua cổng** (`D-671` (5)): cổng báo đã trả mà không kèm mã hoàn ⇒ vẫn `Succeeded`, `ProviderRefundId` để `NULL`, `EvidenceReference = "PayRefunds:{PaymentRefundId}"` để thoả `CK_OrdRefunds_ThanhCong_CoBangChung`. Chuỗi này là con trỏ nội bộ, **không** phải số chứng từ kế toán.

**Trục tiền chạy được ngay từ lát 2a**, vì CHECK `CK_OrdReturns_Dong_TienDaXong` có hiệu lực từ đó:

| Có ở 2a | Để lại lát sau |
|---|---|
| `RefundStatus` khởi đầu khi tạo phiếu; từ chối/huỷ ⇒ `NotRequired`. Từ chối/huỷ đổi hai trục nhưng chỉ tăng `Version` **một** lần (`S14-E17`); hai dòng lịch sử khác `Axis` dùng chung số đó | — |
| `GhiNhanHoanTienAsync` hiện có (nút trên màn MVC) đi trục tiền: chưa đủ ⇒ `Pending`, đủ ⇒ `Succeeded`, vượt Σ `RefundAmount` ⇒ `Return:0007` | chứng từ, `AttemptNo`, dòng `OrdRefunds`, trần giao dịch, "nhận đủ hàng mới hoàn", phiếu cũ sai tiền: 2e |
| `DongAsync` ném `Return:0012` khi tiền chưa ngã ngũ, trước khi chạm CHECK | cấm đóng `NotReturned`, cấm đóng phiếu cũ sai tiền, `B2`: 2d |

`OrderReturn` không giữ dòng trả, nên Σ `RefundAmount` do `OrderReturnService` tính rồi truyền vào.

### 5.5 Hoàn tay và đóng phiếu (2a, 2d, 2e)

**Hoàn tay**, một UoW. Thứ tự kiểm cố định, sai ở bước nào thì NÉM ở bước đó, 0 ghi:

| Bước | Kiểm | Mã khi sai |
|---|---|---|
| 1 | giành khoá phiếu | `Lock:0001` |
| 2 | `AttemptNo` = `last + 1`. Gửi lại cùng số, cùng nội dung ⇒ trả kết quả cũ | `Sales:0010` |
| 3 | không còn lần hoàn `Processing`/`Unknown` (`D-657`); `RefundStatus` chưa hấp thụ | `Sales:0010` |
| 4 | không phải phiếu cũ sai tiền (`AQ7`) | `Sales:0010` |
| 5 | theo thứ tự: phiếu đã duyệt (`Status ≠ Requested`), bất kể cờ (`D-681`, ✅ `W30-4`); không `NotReturned`, bất kể cờ (`D-656`); hàng đã nhận đủ khi `RequireGoodsReceipt` | `Sales:0010` |
| 6 | có chứng từ, sau khi cắt mọi khoảng trắng hai đầu; dài quá 128 ký tự cũng NÉM, không cắt bớt | `0013`; quá dài ⇒ `Sales:0010` |
| 7a | số tiền sau làm tròn > 0 và trong trần phiếu | `Sales:0010`; vượt trần ⇒ `0007` |
| 7b | `GetRefundableAsync`: đơn không có quá một giao dịch đã thu (`D-665`) | `Payment:0012` |
| 7c | trong trần giao dịch. Bước này đọc trước khi giữ khoá giao dịch; lần hoàn khác chen vào giữa thì port chặn, Sales đổi `Payment:0002` thành cùng mã (`D-667`) | `0007` |

**Chỗ đặt điều kiện "đã duyệt" của bước 5** (✅ `W30-4`, `D-681`): trong `OrderReturn.KiemHangTruocKhiHoan` (`modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs`). Dịch vụ gọi hàm này ở cả hoàn tay lẫn qua cổng (`OrderReturnService.GhiNhanHoanTienAsync`, `BatDauHoanQuaCongAsync`), entity gọi lại khi ghi (`OrderReturn.GhiNhanHoanTien`, `BatDauHoanQuaCong`), nên một điều kiện chặn đủ hai đường. **Không** đặt vào `KiemTienConMo` (bước 3): "chốt tiền hoàn" dùng chung hàm đó, mà thao tác này không chi tiền nên không đòi duyệt. Có điều kiện này rồi vẫn chưa được cho shop tắt `RequireGoodsReceipt` trước khi xong `AQ8`. Lùi: bỏ điều kiện đó.

Qua bước 7 rồi thì:

- có giao dịch đã thu ⇒ gọi `RecordManualAsync` (có thể NÉM `Payment:0011`, §3.1; trục 2 của đơn đổi qua đường có sẵn);
- không có ⇒ chỉ trần phiếu, trục 2 **không** đổi, log `Warning`.

→ thêm `OrdRefunds` (`Manual`, `Succeeded`) → cập nhật `RefundedAmount`, `RefundStatus` → `RefundIssuedEto`.

**Chốt tiền hoàn** (`ChotTienHoanAsync`): cùng bước 1, 3, 4, rồi bắt buộc lý do (`Sales:0010`). Không có bước 5: SRS §3.3 #11 không đòi phiếu đã duyệt hay hàng đã nhận đủ, vì thao tác này không chi tiền và phiếu vẫn không đóng được khi hàng chưa về.

**Đóng phiếu**, một UoW: không phải phiếu cũ sai tiền (nếu không `Sales:0010`), `GoodsStatus ∈ {Received, Waived}` (nếu không `Sales:0010`) và `RefundStatus ∈ {Succeeded, NotRequired}` (nếu không `0012`) → `B2` khi đủ điều kiện §3.3 → `Closed` → `OrderReturnedEto`.

Hàng chưa về thì **không đóng được, bất kể `RequireGoodsReceipt`**: thiết lập đó chỉ quyết việc hoàn tiền sớm. Đóng sớm sẽ trừ doanh số và điểm của khách cho lô hàng chưa về. `NotReturned` cũng không đóng được, chỉ huỷ (`D-656`): `OrderReturn.Dong` đã chặn từ lát 2d. Hàm này cho đóng khi `Waived`, đúng SRS §3.1 #6, nhưng WP-30 không có thao tác nào đưa phiếu tới `Waived` (chờ Q2), nên hôm nay chỉ phiếu `Received` đóng được.

### 5.6 Hoàn qua cổng và job đối soát (2f) — tắt mặc định

**`HoanQuaCongAsync` trả về nghĩa là tiền đã ra; mọi kết quả khác đều NÉM** (`D-670`). Code: `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:178`.

1. `GatewayRefundEnabled` tắt hoặc không đọc được ⇒ `0015`, 0 ghi, 0 gọi.
2. **UoW 1**, sai ở đâu NÉM ở đó, 0 ghi, 0 gọi:
   1. giành khoá phiếu, rồi kiểm `AttemptNo` đúng `last + 1`, khác ⇒ `Sales:0010`. **Không có nhánh trả kết quả cũ:** gửi lại đúng số vừa dùng cũng NÉM, khác hoàn tay. Hoàn tay có số chứng từ để biết hai lời gọi là một; ở đây hai lần bấm cùng số tiền không phân biệt được với hai lần hoàn thật;
   2. bước 3, 4, 5 của §5.5, rồi `Payment:0012`, `0008`, `0010`, rồi số tiền (bước 7a, 7c). Tất cả **trước** `PrepareAsync`. Hết lượt (`0010`) chỉ log `Warning`, không đẩy DLQ (`D-672`);
   3. `PrepareAsync` (có thể NÉM `Payment:0011`; vượt trần vì chen nhau ⇒ `0007`, §3.1), thêm `OrdRefunds` `Processing` với `Method = Original`, đưa `RefundStatus` sang `Processing`, commit.
3. **Ngoài transaction:** `ExecuteAsync` đúng **một** lần, 0 retry. App service và action đều `[UnitOfWork(isTransactional: false)]`. Từ bước này, người dùng ngắt kết nối không huỷ được việc ghi kết quả.
4. **UoW 2** ghi kết quả, commit, rồi mới trả lời theo bảng dưới. **Không** gọi cổng lại ở nhánh nào.
5. **`ReturnRefundReconcileJob`** + worker, sau cờ `Sales:Workers:Enabled`, nhịp 15 phút, từng tenant. Khoá `messaging:job:return-refund-reconcile:{tenant}` đang bận ⇒ bỏ nhịp; `IIdempotencyGuard` theo cửa sổ 15 phút. Mỗi dòng một UoW, lỗi ở một dòng không chặn dòng khác. Job **không bao giờ** gọi `ExecuteAsync`. Với mỗi lần hoàn `Unknown`, hoặc `Processing` quá 15 phút (`D-671`):
   1. **hỏi trước**, ngoài transaction: `QueryAsync` một lần mỗi nhịp, không thử lại trong nhịp. Hỏi lỗi ⇒ coi là chưa rõ;
   2. **rồi mới ghi**, một UoW, thẳng tới `Succeeded`/`Failed`; chưa rõ thì `Processing → Unknown`, dòng đã `Unknown` thì 0 ghi. Không ghi `Unknown` trước khi hỏi: khi `PayRefunds` đã biết kết quả, bước đó chỉ thêm một dòng lịch sử sai và một báo động giả;
   3. quá 24 giờ kể từ `OccurredAtUtc` của lần hoàn mà chưa kết luận, **kể cả vì bước ghi hỏng** ⇒ log `Error` + `sales_refund_unknown_total{result="overdue"}` mỗi nhịp. 24 giờ là mốc báo người, không phải mốc dừng: job hỏi tiếp tới khi có kết luận, không trần số lần (`D-672`).

| Kết quả của bước 3, 4 | Lần hoàn trong DB | Trả lời |
|---|---|---|
| cổng đã trả tiền | `Succeeded`; phiếu `Succeeded`, hoặc `Pending` khi còn thiếu | DTO phiếu, `200` |
| cổng từ chối, **có mã** | `Failed` + `FailureCode` | NÉM `0016`; được thử lại với `AttemptNo` mới, hoặc hoàn tay |
| chưa rõ: lỗi, hết giờ, cổng mới nhận lệnh, **từ chối không kèm mã** | `Unknown` | NÉM `0009`; cấm hoàn lại |
| UoW 2 hỏng | giữ `Processing` | NÉM `0009`; job xử lý |

**Phiếu có tự ra khỏi trạng thái treo không:**

- UoW 2 hỏng sau khi `PayRefunds` đã ghi `DaHoan`/`TuChoi`: **có**. Nhịp job đầu tiên sau 15 phút đưa phiếu thẳng về kết quả đó, đúng một dòng lịch sử, 0 lời gọi cổng (`TC-51` (iv)).
- `ExecuteAsync` không ghi được `PayRefunds` sau khi cổng đã trả lời: **không**. Câu trả lời chỉ còn trong log `[PAY-HOAN-KET-QUA]`, phiếu `Unknown`, chờ người (điều kiện (iii)).
- Tiến trình chết hoặc lỗi **trước** khi gửi: **không**. Dòng `PayRefunds` vẫn `ChoXacNhan`, không ai biết đã gửi hay chưa, nên giữ `Unknown` và chờ người (điều kiện (iii)).

**Cấm bật cờ ở production** tới khi đủ **tất cả** điều kiện sau. (i)–(v) có trong bản đã ký; phần ghi `D-670`, `D-671` thêm sau khi ký, người xác nhận khi duyệt lô.

| # | Điều kiện | Vì sao |
|---|---|---|
| (i) | Có tài liệu hoặc sandbox VNPay xác nhận: tham số `refund`; cách `querydr` trả kết quả hoàn; **mã phản hồi nào chắc chắn là chưa trả tiền** (`D-670` (5)); **mã hoàn khác nhau giữa hai lần hoàn của cùng giao dịch** (`D-671` (6)) | Chưa xác minh mục nào. Mã "từ chối" hiểu sai ⇒ người dùng hoàn lại khoản đã trả. Mã hoàn trùng ⇒ lần sau vướng `IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId`, kẹt `Processing`, hiện ở `overdue` |
| (ii) | `QueryAsync` phân biệt được "đã trả tiền" cho dòng còn chưa rõ | Hôm nay luôn trả `Unknown`, **không** suy từ `vnp_TransactionType` vì chưa xác minh. VNPay nhận lệnh chỉ là "đã nhận", nên mọi lần hoàn thành công cũng dừng ở `0009` |
| (iii) | Người duyệt lối ra bằng tay cho khoản treo (`AQ12`) | Job hỏi mãi vẫn không có câu trả lời. `D-672` đóng Q8 **không** thay điều kiện này |
| (iv) | Đã đóng `AQ11` | Gọi thẳng `HoanTienAsync` khi phiếu đang `Unknown` có thể hoàn hai lần (R9) |
| (v) | `Sales:Workers:Enabled` đã bật | Tắt thì không có job đối soát, phiếu `Unknown` treo mãi |
| (vi) | Phản hồi **sai chữ ký** hoặc thiếu `HashSecret` thành "chưa rõ", không phải "từ chối" (`D-670` (5)). Sửa ở `VnPayRequestBuilder.DocPhanHoi`, chủ BA `PAY-001`, cùng lượt `AQ11` | Hôm nay ra "từ chối", và có thể kèm mã nên luật "không mã ⇒ chưa rõ" không bắt được: phiếu thành `Failed`, người dùng hoàn lại, cổng có thể trả hai lần (R13) |

Bằng chứng trong WP-30 chỉ là cổng giả ở `test/` (`TC-17`, `TC-19`, `TC-51`).

### 5.7 `ShipmentReturnedEto` ⇒ đơn tới `ReturnConfirmed` (2h, `D-651`)

**Đã làm ở `W30-2h`:** `modules/Sales/eCommerce.Sales.Application/OrderShipmentReturnedHandler.cs:67-192`. Handler **không** nằm sau cờ `Sales:Workers:Enabled`: có trong bản phát hành là chạy.

Hãng báo hàng hoàn đã về và đối soát đã xác nhận ⇒ handler Sales đưa **đơn** tới `ReturnConfirmed`, đúng `SHP-002` §7.1 và `TC-32` đã ký. Handler **không** nhập kho, không tạo phiếu trả, không đụng tiền. Nhân viên đếm hàng rồi tự chuyển `ReturnConfirmed → Returned`; chỉ bước đó sinh chứng từ `HOAN-{Number}` (`D-39`, `OrderStatusAppService.cs:285-316`). Tạo thêm phiếu RMA cho cùng lô hàng sẽ nhập kho hai lần.

**Điều kiện nhận:** `StatusSource` là `Reconciliation`/`Manual` **và** có `ConfirmedAtUtc`. Thiếu ⇒ từ chối, log `Warning` + `messaging_inbox_failed_total{module="sales",reason="shipment_return_unconfirmed"}`, 0 ghi, 0 DLQ (`TC-12`).

**Thứ tự xét** (một đơn có thể khớp nhiều hàng):

1. Trục 1 đã `ReturnConfirmed`/`Returned` ⇒ bỏ qua.
2. Đơn đã kết thúc (`IsCancelled`, hoặc trục 4 là `Returned`/`ReturnRejected`/`Cancelled`) ⇒ DLQ, dù trục 1 còn `AwaitingPickup`/`OutForDelivery` (ví dụ đã trả hết bằng đường cũ).
3. Còn lại mới tính đường đi. Đảo bước 2 và 3 thì `Order.Chuyen` NÉM `Order:0006` và inbox thử lại vô ích.

**Đường đi** tính từ trạng thái hiện tại của **đơn**, cấm dùng `FromStatus` của sự kiện. Mọi bước nằm trong **một** UoW, dùng cạnh có sẵn (`OrderStateMachine.cs:119`, `:123`, `:158-159`), 0 cạnh mới:

| Đơn đang ở | Handler làm |
|---|---|
| `AwaitingPickup` | `→ OutForDelivery → Returning → ReturnConfirmed` (3 dòng lịch sử) |
| `OutForDelivery`, `DeliveryFailed` | `→ Returning → ReturnConfirmed` (2 dòng) |
| `Returning` | `→ ReturnConfirmed` (1 dòng) |
| `ReturnConfirmed`, `Returned` | bỏ qua, log `Information`, 0 ghi |
| Trạng thái khác (chưa `AwaitingPickup`, `Delivered`), đơn đã kết thúc (bước 2), hoặc không thấy đơn | **không có đường đi** ⇒ một dòng DLQ, đơn không đổi |

- Tác nhân `SystemJob`, mang `CorrelationId` của sự kiện, đi qua cửa `OrderFulfillmentTransition` (§3.3). Không bước nào ở trên có tác động kho (`OrderStateMachine.cs:104-109`).
- **DLQ:** không có đường đi (lý do `Khac`) và cùng vận đơn mà khác `OrderId` (lý do `XungDotPayload`, gạch đầu dòng bên dưới) là hai lỗi tất định, thử lại không khỏi. Handler bỏ UoW đang mở (đơn và bản ghi guard không ghi gì, nên dòng "không có đường đi" phát lại từ DLQ vẫn chạy được), mở UoW `requiresNew`, gọi `DeadLetterWriter.DayVaoDlqAsync`, commit rồi kết thúc thành công để inbox đi tiếp. **Không** dùng `DayVaoDlqUoWRiengAsync`: hàm này nuốt lỗi ghi (`modules/Sales/eCommerce.Sales.Application/DeadLetterWriter.cs:80-107`). Ghi DLQ hỏng ⇒ NÉM. Khoá của dòng DLQ là `SHP:{providerCode}:{trackingCode}:Returned`, không có phần tenant; tenant nằm ở cột `TenantId`.
- Lỗi DB, xung đột phiên bản, guard báo "đang xử lý" ⇒ NÉM để inbox thử lại. Lỗi chưa lường trước cũng NÉM và làm đứng inbox, vì chưa có lớp bọc DLQ chung: nợ **chặn release** `D-639` (2), R14.
- **Khoá guard** (SRS §7.3, `D-675`): `SHP:{tenantId|host}:{providerCode}:{trackingCode}:Returned`. Guard chạy ở ngữ cảnh host nên bản ghi có `TenantId` null; khoá phải mang tenant, nếu không hai shop trùng mã vận đơn sẽ chặn nhau. Bản ghi guard và đơn ghi cùng một UoW, khuôn `modules/Sales/eCommerce.Sales.Application/OrderCodAdjustmentHandler.cs:51-85`. Giao lại cùng sự kiện ⇒ 0 dòng lịch sử mới.
- **Cùng vận đơn, khác `OrderId`:** guard so trùng theo `OrderId` và báo `XungDotPayload` ⇒ **một dòng DLQ `XungDotPayload`, không NÉM**. Dòng DLQ mang payload của sự kiện tới sau, mô tả nêu `eCommerce:Messaging:0001`. Đơn không đổi, 0 lịch sử mới, sự kiện kế tiếp vẫn chạy (`D-674`, `AQ14`; `TC-57`). NÉM ở đây sẽ làm đứng cả inbox. Ca này khó xảy ra: `UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode` không cho một mã thuộc hai vận đơn trong cùng shop. Handler COD không theo cách này: vẫn NÉM, chờ ký `D-640`.
- 🚨 **Vận hành, trước khi phát lại dòng DLQ `XungDotPayload` này:** tra vận đơn thật sự thuộc đơn nào. Phát lại trong 7 ngày kể từ khi vận đơn được xử lý lần đầu (`IdempotencyGuard.cs:53`) chỉ sinh thêm một dòng DLQ. Sau 7 ngày bản ghi guard hết hạn, sự kiện được **áp thẳng vào đơn ghi trong payload**, không còn gì chặn nếu đơn đó sai. Tra xong thì làm theo một trong hai ca, rồi đánh dấu dòng DLQ đã xử lý kèm lý do (`DeadLetterAppService.PostDanhDauDaXuLyAsync`), **không** phát lại:
  - **Vận đơn không thuộc đơn trong payload:** đơn không phải sửa gì.
  - **Vận đơn đúng là của đơn trong payload**, tức sự kiện đầu mới sai đơn. Có hai đơn phải xem:
    1. *Đơn trong payload* đang đứng ở trạng thái cũ. Nhân viên có `Orders.StatusChange` chuyển tay từng bước tới `ReturnConfirmed`, theo các bước mà màn chi tiết đơn cho đi. Đếm hàng xong mới bấm `Returned` như thường lệ. Không có bước nào đi được (ví dụ đơn `Delivered`) ⇒ báo người quyết.
    2. *Đơn của sự kiện đầu* có thể đã bị chuyển sai sang `ReturnConfirmed`. Tìm bằng `SELECT` ở `OrdStatusHistory`: `ReasonCode = 'VAN_DON_HOAN'`, `ReasonText = '{providerCode}:{trackingCode}'`. **Cấm bấm `Returned`** cho đơn này: bước đó nhập kho lô hàng không có thật. Hệ thống **chưa có** thao tác đưa đơn về trạng thái trước, vì từ `ReturnConfirmed` chỉ có cạnh sang `Returned` (`OrderStateMachine.cs:160`) ⇒ để nguyên và báo người quyết.
- **Mất sự kiện (`D-538`):** hôm nay **chưa có** đường bắt kịp. Nhân viên vẫn chuyển tay được, nhưng chỉ cứu đơn nào có người nhận ra, nên không tính là đường bắt kịp. Hậu quả giới hạn ở đơn đứng trạng thái cũ, không sai kho hay tiền, nên lát 2h được code trước khi có đường này. Nợ **chặn release**, chủ BA `SAL-003` + ARCH, làm chung cổng đọc lại vận đơn với nợ `D-626` (4).

### 5.8 Phiếu quá hạn gửi hàng (2h, `D-656`)

**Đã làm ở `W30-2h`:** `ReturnOverdueJob` + `ReturnOverdueWorker` (`modules/Sales/eCommerce.Sales.Application/`), gọi `OrderReturnService.DanhDauQuaHanGuiHangAsync` (`modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:472`). Worker chạy mỗi giờ, nhưng khoá guard `ReturnExpire:{tenantId|host}:{ngày UTC}` cho mỗi tenant **một lượt quét mỗi ngày UTC**. Phiếu quá hạn sau lượt đó, hoặc lỗi trong lượt đó, chờ lượt của ngày sau.

**Mốc tính hạn là lúc phiếu được duyệt**: `OccurredAtUtc` của dòng `OrdReturnHistory` có `Axis = Lifecycle`, `ToStatus = Approved`. Mỗi phiếu có đúng một dòng như vậy (`DuyetAsync` ghi, `OrderReturnService.cs:405`), không cần cột mới. Quá hạn khi `UtcNow > OccurredAtUtc + ReturnDeadlineDays × 24 giờ`. Không dùng `CreationTime`: phiếu duyệt muộn sẽ bị đánh dấu gần như ngay, mà `NotReturned` không quay lại được nên hàng khách gửi về không nhận vào phiếu nữa.

Job (sau cờ `Sales:Workers:Enabled`, từng tenant, mỗi phiếu một UoW; khoá job `messaging:job:return-expire:{tenant}` đang bận ⇒ bỏ nhịp) lấy khoá phiếu, đọc lại, rồi chuyển `Awaiting → NotReturned` khi đủ cả bốn:

1. phiếu `Approved` và quá hạn;
2. chưa nhận gì (`GoodsStatus = Awaiting`);
3. `RefundStatus ∈ {Pending, NotRequired}`;
4. `RefundedAmount = 0`.

Không đạt 3 hoặc 4, hoặc **không thấy dòng lịch sử duyệt** ⇒ bỏ qua, 0 ghi, log `Warning`. Job không đụng `RefundStatus`.

Ngoài HTTP không ai đặt mã tương quan, nên mỗi lượt job, ở từng tenant, tự mở `ICorrelationIdProvider.Change(<mã mới>)` (`D-666` (3)), theo khuôn `ReturnRefundReconcileJob.ChayAsync`; thiếu thì dòng lịch sử `NotReturned` có mã rỗng mà không lỗi nào báo.

---

## 6. Chia lát (mỗi lát ≤ ~600 dòng diff, không tính migration và test)

| Lát | Nội dung | Module chạm | TC chính (SRS) | Cỡ (ước đoán) |
|---|---|---|---|---|
| **`W30-2a`** nền + **migration** + trục tiền chạy được | `OrdRefunds`, 2 enum, 8 cột, CHECK/index/backfill, `DbSet`; bảng cạnh `RefundStatus`. **Cùng commit với migration, không dời:** ghi hai cột số lượng của dòng trả (§4), trục tiền chạy được với nút hoàn tay đang có và guard `0012` khi đóng (§5.4). Mã lỗi + map Host (gồm `Sales:0010` ⇒ `409`, `Sales:0011` ⇒ `400`, `D-654`); 3 quyền, 4 Setting; **CR-2** `SAL-003`; 2 cạnh + `HuyAsync` (khi `AQ1` = (a)) | Sales, `src/`, Kernel | 05, 06, 07, 21, 22, 27, 30, 33 (DB), 42, 49 (i), 50 (cạnh, ii, v), 53; `sal-003` 31–35 | ~600, sát trần |
| **`W30-2b`** tạo phiếu đúng | F18 (hàm thuần, ghi hai cột phân bổ), F19, F7, giữ khoá tới hết UoW, khoá theo phiếu, `Return:0002`, N7, N8, 1 metric. **N1** (`D-652`, chỉ khi `AQ1` = (a)): hai method ném `Order:0010`, cùng commit với F19. **N2** (`D-653`, chỉ khi `AQ10` ký (a)): guard ở `TraHangAsync`, ẩn form cũ ở `Views/DonHang/ChiTiet.cshtml`, `DonHangController.TraHang` bắt `BusinessException`; **commit riêng** để lùi được một mình | Sales, `eCommerce.Web` | 02–04, 08–10, 15, 23, 24, 29, 35, 40, 44, 48 (khi `AQ10` = (a)); `sal-003` 36 | ~580 |
| **`W30-2c`** nhận hàng | §3.2, §5.3, N6; quyền `Return.Receive`; `LastReceiptRevision` vào DTO; màn MVC gửi `receiptRevision` | Inventory, Sales, `eCommerce.Web` | 20, 34, 41, 45; `sal-003` 37 | ~500 |
| **`W30-2d`** sổ khách + guard đóng phiếu | `B1`/`B2`, cửa chuyển `Delivered`, `ISalesCustomerTurnoverReader`, đối chiếu số dư, 2 `ProjectReference` + test ranh giới. Đóng phiếu: gọi `B2`, cấm `NotReturned`, cấm phiếu cũ sai tiền, quyền `Return.Approve` (cả nút MVC) | Loyalty, Sales, Customers, `eCommerce.Web` | 38, 54 (iv), 55 (ii); `LOY-001` 14, 51 | ~580 |
| **`W30-2e`** hoàn tay có chứng từ | port 2 method đầu + `Payment:0011`, `Payment:0012` (mã, map Host), tách `PaymentRefundRecorder`, `GhiNhanHoanTienAsync` theo §5.5, `ChotTienHoanAsync` (sau `AQ3`), quyền `Return.RefundManual`, form MVC thêm ô chứng từ và `attemptNo`, 6 ETO, 2 metric (`sales_return_closed_total`, `sales_refunded_minor_units_total`) | PaymentHub, Sales, `src/`, `eCommerce.Web` | 01, 13, 16, 18, 25, 33, 43, 50 (i, iii, iv, vii), 52, 54 (trừ ii, iv), 55 (iii, vi), 56 (i) | **thực tế ~1.080, vượt trần 600** (`4c7ee1f2` + `4111962e`) |
| **`W30-2f`** cổng + job | port 3 method sau, `HoanQuaCongAsync`, `Return:0016`, cờ `Sales:Workers:Enabled`, job + worker đối soát, metric `sales_refund_unknown_total` | PaymentHub, Sales, `src/`, Kernel | 14, 17, 19, 36, 50 (vi), 51, 54 (ii), 56 (ii) | **thực tế ~980 ròng** (thêm 1.024, bỏ 50), **vượt trần 600** (`980fcf97`) |
| **`W30-2g`** API | controller, `GetPagedAsync`, `GetHistoryAsync`, ma trận `200/401/403`, `pnpm gen:api`. `[UnitOfWork(isTransactional: false)]` lặp lại ở action tạo phiếu và hoàn qua cổng. Thêm khi code: `404` ở đường ghi và đọc enum đúng một tên (§3.6) | `src/eCommerce.HttpApi`, Sales, `eCommerce.Web` | 26, 28, 32, 37, 39, 49 (ii, iii) | **thực tế +407/−27** ở `modules`, `src`, `shared` (`953f6747`), 0 migration |
| **`W30-2h`** vận đơn hoàn + quá hạn | §5.7 (thứ tự xét, đơn tới `ReturnConfirmed`, nhánh DLQ); job quá hạn theo §5.8 | Sales | 11 (tầng dịch vụ), 12, 46, 47 (gồm v), 55 (i, iv, v, vii, viii), 57; `shp-002` 32 (vế Sales) | **thực tế +477/−2** ở `modules` (`src`, `shared` không đổi) (`6d764d4f`), thêm +20/−6 cho `D-674` (`8a5138f7`); ước ban đầu ~380; 0 migration |

**Sau mỗi lát**, build, unit, integration và `tools/kiem-e2e.ps1` phải xanh, đường tạo → duyệt → nhận → đóng phiếu không đứt. ORCH phân vai cho phần sửa `kiem-e2e.ps1`; nó đi **cùng commit** với code của lát.

| Lát | Đóng một phiếu có tiền bằng cách nào | Test đỏ có chủ đích, phải sửa cùng lát | `tools/kiem-e2e.ps1` |
|---|---|---|---|
| 2a | bấm "ghi nhận hoàn tiền" (nút có sẵn) cho đủ số, rồi đóng. Thiếu tiền ⇒ `Return:0012`, không ra lỗi CHECK | constructor `OrderReturnLine` có thêm hai tham số (6 chỗ gọi ở `OrderReturnTests.cs`); `GhiNhanHoanTien__cong_don…` (`:239`) phải đặt phiếu ở `Pending` trước; số unique `143 → 147` | **Sửa.** `:1691`, `:1967` thêm `OrderLineQuantitySnapshot = 2`, `ReturnedBeforeQuantity = 0`, hai cột phân bổ `= 0`; `:1684`, `:1960` thêm `RefundStatus = 1` |
| 2b | như 2a | `Dong_tra__tinh_tien_hoan…` (`:254`): công thức tiền mới | không chạm |
| 2c | như 2a | — | **Sửa.** `S14-E11` gửi `receiptRevision=1`, `S14-E22` gửi `2`; sửa lời giải thích "không chạm kho" (`:1808-1810`, dòng ghi chú của `S14-E22`); thêm ca kiểm mỗi đợt có một cặp bút toán `CustomerReturn` + `DamagedIn`. Dọn **cả đầu lượt lẫn cuối lượt**: `InvStockLedger` và `InvItems` theo SKU `K97E2E-SKU-RT` + kho probe, dòng chứng từ rồi `InvStockDocuments` có số `TH-K97E2E-RT-001-%`. Không dọn đầu lượt thì cổng thấy số chứng từ đã có, bỏ qua ghi kho và ca kiểm xanh giả. `kiem-db.ps1` không bắt được rác này vì `Id` ngẫu nhiên |
| 2d | như 2a, thêm `B2` khi đóng | `LoyaltyEarnGatewayKienTrucTests.cs:84-94` khoá cổng đúng 3 method ⇒ **5**; cổng giả `CongDiemGia` thêm hai method | không chạm: không ca nào đưa đơn sang `Delivered` qua API, hai đơn mẫu chèn bằng SQL có `CustomerId` `NULL`. DB của CI **không có luật điểm** (`D-505`), nên ca mới nào đưa đơn có khách sang "đã giao" phải tự chèn luật |
| 2e | hoàn tay đủ số **kèm chứng từ**, hoặc "chốt tiền hoàn", rồi đóng | `GhiNhanHoanTien__…` theo chữ ký mới | **Sửa.** Form hoàn tay chỉ hiện khi hoàn được, nên `S14-E4` đảo vế `soTien` thành "chưa có" ở `Requested`; thêm ca sau `S14-E22`: form có ô chứng từ |
| 2f, 2g | như 2e (cổng tắt, job tắt) | 2g: `schema.d.ts` sinh lại | không chạm: màn MVC gọi thẳng app service, không qua route |
| 2h | như 2e (cổng tắt, hai job tắt) | `OrderReturnTaoPhieuTests.TC29_khong_long_hai_khoa_cua_Sales`: tệp được giữ khoá job `2 → 3`, thao tác xin khoá phiếu `9 → 10`; `ReturnRefundReconcileJobTests`: ca đăng ký worker khi bật cờ `1 → 2` worker, đổi tên thành `Co_worker_bat__dang_ky_dung_hai_worker__khong_canh_bao` | không chạm |

Từ 2a tới trước 2e **không phát hành**: hoàn tay trong khoảng đó chưa đòi chứng từ và chưa sinh dòng `OrdRefunds`.

Thứ tự bắt buộc: `2a → 2b → 2c → 2d → 2e → 2f → 2g → 2h`. 2d cần công thức tiền của 2b (`V` của `B2`); 2f cần port của 2e; 2h cần cửa chuyển trạng thái của 2d và cờ worker của 2f. Phần N2 của 2b **không** vào `main` hay bản phát hành nào thiếu nút tạo phiếu của `W30-3` (R7). Khoá theo đơn của `BR-SAL-003-019` không nằm trong lát nào (`D-650`). Lát có DI mới (2c–2f, 2h) ⇒ khởi động Host thật. 0 sửa `eCommerce.slnx`/`Directory.Packages.props`. Đường `TC-31` (metric) kiểm ở mọi lát thêm metric. Lát 2a vượt 600 dòng thì dời CR-2 và 4 Setting sang 2b, **không** dời phần "cùng commit với migration". Lát 2e đã vượt trần (~1.080 dòng thêm, không tính test và tệp sinh) mà 6 ETO **không** tách lát riêng như bản trước của mục này dặn: tất cả nằm trong commit `4c7ee1f2`, nên lùi ETO thì phải lùi cả lát. Không guard nào bị bỏ. Lát 2f cũng vượt trần (`980fcf97`, số đo ở bảng đầu mục, không tính test): port, thao tác hoàn và job nằm chung một commit, vì thiếu job thì phiếu chưa rõ không có đường ra. Hai sửa lỗi đi kèm là commit riêng, lùi được một mình: `471c9457` (`D-666`), `28dfcc3a` (`D-667`). Lùi 2f mà không cần revert: để cờ `GatewayRefundEnabled` tắt như mặc định. Lát 2g nằm trong trần (số đo không tính test và tệp sinh); không có migration nên lùi bằng revert `953f6747`. Khi `W30-3` đã có màn gọi route thì phải lùi các màn đó trước. Lát 2h nằm trong trần, không có migration, lùi bằng revert `8a5138f7` (lùi riêng được, chỉ bỏ `D-674`) rồi `6d764d4f`: đơn và phiếu đã đổi trạng thái giữ nguyên, sự kiện hàng hoàn tới sau đó không còn ai nhận (hậu quả như R6). Riêng job quá hạn dừng được bằng cờ `Sales:Workers:Enabled`, nhưng cờ này tắt cả job đối soát hoàn tiền.

## 7. FE cần gì ở `W30-3`

**Đã làm ở `W30-3`** trên Web Admin (`apps/admin-web`): cả sáu hàng dưới đây, 0 migration. Quy tắc hiển thị chi tiết ở SRS §10.

| Màn | Dữ liệu | Quy tắc bắt buộc |
|---|---|---|
| DS phiếu trả `/{business}/order/returns` | `GET /api/v1/order-returns` | Lọc theo 3 trục; hiện **3 nhãn riêng**, số đơn và ngày tạo (`D-680`) |
| Chi tiết phiếu `/{business}/order/returns/{id}` | `GET /{id}`, `/{id}/history`; đọc thêm `GET /api/v1/orders/{id}` (trạng thái thu tiền) và `GET /api/app/warehouse` (tên kho) | Nút theo trạng thái + quyền; server vẫn kiểm. Đọc đơn hoặc kho hỏng thì màn vẫn mở: ghi "không đọc được trạng thái thu tiền", kho hiện 8 ký tự đầu của mã (`D-680`) |
| Nhận hàng | `POST /{id}/receipt` | Gửi **số luỹ kế** + `receiptRevision = last + 1`; khoá ô "cách xử lý" sau đợt đầu |
| Hoàn tay / chốt tiền | `POST /{id}/refund/manual`, `/settle` | Hiện đã hoàn / đề nghị / còn lại; bắt buộc chứng từ (hoàn tay) hoặc lý do (chốt tiền). Hoàn tay gửi `attemptNo = last + 1`; đơn chưa ghi nhận đã thu, hoặc không đọc được, thì form **cảnh báo, không chặn** (`D-680`). Nút "Chốt tiền hoàn" chỉ hiện khi hàng `Received`/`Waived`: **màn hình hẹp hơn API có chủ ý** (`D-676`). API không đòi hàng về, nhưng chốt sớm thì hàng về sau đó không hoàn được trên phiếu này nữa. Xét lại khi trả nợ `AQ8` |
| Hoàn qua cổng | `POST /{id}/refund` | **Ẩn** khi `gatewayRefundEnabled = false` hoặc `gatewayRefundAttemptsExhausted = true` (hết lượt qua cổng, chỉ còn hoàn tay). Gửi `attemptNo = last + 1` và `soTien`. Chỉ `200` mới báo "đã hoàn". Gặp `409`, `502` hoặc mất mạng ⇒ **tải lại phiếu**, **cấm** tự tăng `attemptNo` rồi gửi lại (`D-670`). `Return:0016` ⇒ tiền chưa ra, mời thử lại hoặc hoàn tay; `Return:0009` ⇒ chờ đối soát, không mời hoàn lại. Dòng `refunds[]` có `method = Original`, `status = Succeeded` mà `providerRefundId` trống ⇒ hiện "Cổng không trả mã hoàn"; `evidenceReference` của lần qua cổng luôn `null`, chuỗi `PayRefunds:…` không ra tới client (`D-671`) |
| Chi tiết đơn (màn #11) `/{business}/order/manage/{id}` | `GET ?orderId=`; `POST /`; kho từ `GET /api/app/warehouse` có sẵn | Khối "Phiếu trả" + **nút tạo phiếu** (có từ `245e9e43`; vẫn là điều kiện phát hành của `AQ10`, R7); `IdempotencyKey` sinh **một lần khi mở form**; `Order:0001`/`0006`/`0010` vẫn trả `403` nên màn phải đọc `error.code`. **Kho nhận** (`D-679`): route kho đòi `Inventory.Default` (`modules/Inventory/eCommerce.Inventory.Application/WarehouseAppService.cs:30`), không thêm endpoint v1, không nới quyền. Đọc được ⇒ chọn trong kho đang hoạt động, không có kho nào thì không mở form. Đọc hỏng, thường do thiếu quyền ⇒ chỉ có kho của đơn; đơn chưa gán kho thì không mở form |

`OrderReturnDto` thêm (additive): `RefundStatus`, `TaxRefundedAmount`, `RefundProposedAmount`, `LastReceiptRevision`, `LastRefundAttemptNo`, `GatewayRefundEnabled`, `GatewayRefundAttemptsExhausted`, `AlreadyExists`, `Refunds[]`; dòng thêm `TaxAmount`, `OrderLineQuantity`. Có đủ từ 2g. `W30-3` thêm `OrderNumber` (`null` khi không đọc được đơn; nạp một truy vấn cho cả trang) và `CreationTime` (`D-680`, `2ace0bac`). Trạng thái thu tiền và tên kho **không** vào DTO, FE đọc từ API có sẵn. Còn nợ: `requireGoodsReceipt`, làm cùng `AQ8`, trước release (tới lúc đó FE coi cờ luôn bật); hạn đổi trả, sau release (đơn quá hạn vẫn hiện nút tạo, server trả `Return:0005`).

Lỗi nghiệp vụ phân loại theo `error.code`, không theo HTTP. Ba loại lỗi **không có** `error.code`, FE phải đọc theo HTTP: `400` do model binding, `400` do bộ lọc trạng thái lạ, `404` không thấy phiếu (§3.6). Màn MVC `/TraHang` giữ, chỉ sửa cho chạy được; màn này có duyệt/nhận/đóng/huỷ/ghi hoàn tiền nhưng **không có** nút tạo phiếu, và WP-30 không thêm vào đó.

## 8. Phần fail-closed và rủi ro

| Chờ ai | Phần bị khoá | Hành vi trong lúc chờ |
|---|---|---|
| VNPay (tài liệu/sandbox) | hoàn qua cổng | cờ tắt ⇒ `0015`; `QueryAsync` luôn `Unknown` cho dòng `PayRefunds` chưa kết luận |
| Kế toán M4 | `D-136`, `D-138`, `D-565` | code theo đề xuất; **chặn release**, không chặn code. Lùi: sửa một hàm thuần + `TC-40` |
| Kế toán Q3 (phí ship) | hoàn phí vận chuyển | không cộng vào `RefundAmount`, không có ô nhập |
| Kế toán Q2 (hoàn trước khi hàng về) | trạng thái `Waived` | không mở endpoint; hoàn tiền đòi `GoodsStatus = Received` (`AQ8`) |
| Kế toán Q6 (COD) | đơn chưa thu tiền | `AQ3` |
| `EINV-003` Q5 | hoá đơn điều chỉnh | chỉ phát `OrderReturnedEto` có `TaxRefundedAmount` |
| Sàn TMĐT | webhook yêu cầu trả | 0 handler |

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | Ghi sổ khách không được ⇒ đơn có khách **không chuyển được sang `Delivered`**. Bốn nguyên nhân; ba cái đầu do `B1` ném: tenant chưa có luật điểm (`Loyalty:0002`, Host trả `500`); tài khoản điểm không `Active` (`Loyalty:0009`, `409`) (`modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyEarnGateway.cs:142-147`); khách đang bị chặn (`Customers:0005`, `modules/Customers/eCommerce.Customers.Domain/Customer.cs:461`). Nguyên nhân thứ tư (`D-664`, thêm sau khi ký, người xác nhận khi duyệt lô): đơn có tiền tệ khác `VND` (`Money:0001`, `400`). Đơn này chưa có lối ra: không có thao tác đổi tiền tệ, mà hàng có thể đã tới tay khách | Đúng fail-closed `D-133` (5). Với tiền tệ: chặn hoặc cảnh báo ngay lúc tạo đơn là nợ **trước release**, chủ BA `PRC-001` + `SAL-002`/`SAL-005`; `ops` đếm đơn khác VND, có khách, chưa giao, khác 0 thì người quyết từng ca. **Điều kiện release:** mỗi tenant có rule hiệu lực (`LOY-001-arch` §8.2 #5), seed bằng `Loyalty:SeedRule:*`; tỉ lệ `0` hợp lệ nếu shop không tích điểm. `ops` kiểm trước khi bật và liệt kê tài khoản điểm không `Active`, khách bị chặn còn đơn đang giao. Hôm nay **chưa có** màn hay API tạo luật hoặc mở khoá tài khoản điểm. Người ký xem ở §10.1 |
| R2 | Chạm tiền, kho, điểm trong một UoW dài | thứ tự khoá cố định; lời gọi cổng thanh toán luôn ngoài transaction |
| R3 | Lát 2d sửa cửa chuyển trạng thái của **mọi** đơn | chạy cả bộ test đơn hàng + E2E; dấu `null` ⇒ hành vi như cũ khi đơn không có khách |
| R4 | Hoàn tay ghi vào `PayRefunds` làm đối soát `REC-001` thấy số hoàn mà cổng không có (**chưa đối chiếu** luật phân loại lệch) | `be` đọc luật ở 2e; `Reason` mang tiền tố `MANUAL:` để phân biệt |
| R5 | Đơn cũ đang kẹt `ReturnRequested`/`ReturnApproved`: phiếu đã huỷ (F16), **hoặc chưa từng có phiếu** (N1). Sau `D-652` không còn API nào đưa nhóm thứ hai đi tiếp | không tự sửa; `ops` liệt kê **cả hai nhóm** bằng truy vấn (đơn ở hai trạng thái đó mà không có phiếu còn mở), người quyết cùng `AQ7` |
| R6 | Mất `ShipmentReturnedEto` ⇒ đơn đứng ở trạng thái cũ, không ai báo | nợ **chặn release** (`D-651` (5)), xem §5.7 |
| R7 | Phát hành phần chặn đường trả hàng cũ mà thiếu nút tạo phiếu ⇒ nhân viên không trả hàng được cho đơn đã giao | Nút tạo phiếu đã có trên Web Admin (`W30-3`, `245e9e43`). Điều kiện giữ nguyên: phần N2 của lát 2b chỉ phát hành **cùng** Web Admin có nút này; lùi nút thì lùi cả N2 |
| R8 | Khoá theo đơn (`BR-SAL-003-019`) chưa có | nợ `SAL-003-Q9`, **chặn release** (`D-650`). Dữ liệu không sai: `Order.RowVersion` chặn, luồng thua nhận `Order:0002` |
| R9 | **Hoàn hai lần qua đường gọi thẳng.** `HoanTienAsync` (`PAY-001`) không xem `GatewayRefundEnabled`, không kiểm dòng `PayRefunds` chưa rõ, và số còn hoàn được không trừ dòng đó (`PaymentAppService.cs:314`). Phiếu đang `Unknown` mà có người gọi thẳng ⇒ cổng có thể trả tiền lần hai. Method này còn nhả khoá trước khi UoW commit (`:297`, cùng họ N3), nên port có thể chưa thấy dòng vừa ghi | `D-657` (5) chưa cho đổi method này ⇒ `AQ11` (§10.3), **phải đóng trước khi bật cờ** (§5.6 (iv), cạnh điều kiện (iii) của `AQ4`). Khi cờ tắt, phiếu không vào `Unknown` được, nhưng khe nhả khoá sớm **vẫn còn**: hoàn tay chen đúng lúc đó có thể trả hai lần. Vì vậy phần giữ khoá của `AQ11` phải xong **trước phát hành** |
| R10 | Cờ tắt vẫn có thể kẹt hoàn tay: một lần gọi thẳng `HoanTienAsync` qua VNPay để lại dòng `ChoXacNhan` không bao giờ đổi (N4) ⇒ mọi lần hoàn tay trên giao dịch đó NÉM `Payment:0011` | đúng fail-closed `D-657` (4). **Chưa có lối ra trong hệ thống**: `querydr` không đụng `PayRefunds`. Lối ra đề xuất ở `AQ12` (§10.3), người ký xem ở §10.1. Trước phát hành `ops` liệt kê dòng `PayRefunds` `ChoXacNhan`/`KhongXacDinh` để người đối chiếu với cổng |
| R11 | Đổi quyền xem, nhận hàng, đóng phiếu, hoàn tay (§3.5). Seeder chỉ cấp quyền mới cho role `admin` (`src/eCommerce.DbMigrator/IdentityDataSeedContributor.cs`), nên vai trò tự tạo mất việc đang làm: chỉ có `Orders.Default` thì không mở được `/TraHang` và API đọc phiếu; chỉ có `Orders.Manage` thì mất nút nhận và đóng; chỉ có `Return.Approve` thì mất hoàn tay. Gán quyền nhận, duyệt hay hoàn tay mà quên `Return.View` thì vẫn không mở được màn để bấm nút | Trước phát hành, `ops` liệt kê vai trò có `Orders.Default`, `Orders.Manage`, `Return.*`, rồi gán, và ghi vào ghi chú phát hành: (a) `Return.View` cho **mọi** vai đang xem phiếu bằng `Orders.Default`, gồm vai yêu cầu, duyệt, nhận hàng, hoàn tiền; (b) `Return.Receive` cho vai nhận hàng, `Return.Approve` cho vai đóng phiếu; (c) `Return.RefundManual` cho vai kế toán (SRS §9: kế toán trưởng). Không tự gán (c) cho mọi vai đang có `Return.Approve`: quyền này tách ra để người duyệt không tự ghi hoàn tiền. Vai nào cũng phải giữ `Orders.Default` (cấp class). (d) **Cân nhắc** gán `Inventory.Default` cho vai tạo phiếu (`Return.Request`) trên Web Admin (`D-679`): thiếu thì chỉ chọn được kho của đơn, đơn chưa gán kho thì không tạo được phiếu. Quyền này rộng hơn việc chọn kho: mở cả xem tồn, chứng từ kho, đối soát, và thao tác **ghi** "đánh dấu đã xử lý" dòng lệch đối soát (`modules/Reconciliation/eCommerce.Reconciliation.Application/DoiSoatAppService.cs:266-267`), nên quyết theo từng vai. Kiểm lại: đăng nhập bằng từng vai, mở `/TraHang` và màn phiếu trả, chi tiết đơn trên Web Admin, thấy đúng nút |
| R12 | Quên bật `Sales:Workers:Enabled` ở production ⇒ phiếu quá hạn không bao giờ bị đánh dấu | mục bật cờ trong danh sách phát hành của `ops`; log lúc khởi động ghi rõ worker đang tắt |
| R13 | Bật cờ khi phản hồi sai chữ ký của cổng còn được hiểu là "từ chối" (`VnPayRequestBuilder.DocPhanHoi`, `modules/PaymentHub/eCommerce.PaymentHub.Application/Providers/VnPayRequestBuilder.cs:210-222`) ⇒ phiếu `Failed`, người dùng hoàn lại, tiền có thể ra hai lần | điều kiện (vi) của §5.6, chủ BA `PAY-001`; cờ tắt nên chưa xảy ra qua phiếu trả. `HoanTienAsync` gọi thẳng đọc cùng hàm này, nên sửa cùng lượt `AQ11` |
| R14 | Lỗi tất định **chưa lường trước** ở `OrderShipmentReturnedHandler` hay handler khác vẫn NÉM ⇒ sự kiện đó đứng đầu inbox, mọi sự kiện tới sau của mọi shop phải chờ, và không tự vào DLQ. `D-674` chỉ gỡ hai lỗi đã biết của một handler (§5.7) | nợ **chặn release** `D-639` (2), `D-674` (4) giữ nguyên: lớp bọc DLQ chung + CR `XC-002`, chủ ARCH + BA `XC-002`. Không thuộc lát nào của WP-30 |

---

## 9. SRS-delta — chỗ thiết kế đổi SRS v1.8 đã ký

> BA đã áp vào SRS v1.9–v1.12 (bảng thay đổi ở SRS §15.4) và `sal-003` §3.1, §3.2. Bảng này giữ để người ký đối chiếu.

| # | Chỗ SRS | Sửa thành | Loại |
|---|---|---|---|
| S1 | BR-023, §1 bước 11, §4.2 #8, §7.4 hàng 1–2, F15 | Sales gọi `ILoyaltyEarnGateway` `B1`/`B2`, **không** gọi `ICustomerLedger`; điểm tích do cổng tính, không còn `diemTich = 0`. Hệ quả: đơn có khách chỉ sang được `Delivered` khi `B1` ghi được (R1); bản v1.8 không có điều kiện này | **đổi hành vi — cần ký** (§10.1); theo `D-168`, `D-490` |
| S2 | §1 E15, §5.1, §6.2, `TC-10`, `TC-44` | `Messaging:0002` → `Messaging:0001` | sai mã |
| S3 | §8.2, §8.1 #4, §11 Migration 3, F2, §14.4 | CHECK trần ở `PayTransactions` **đã có** từ `S5`; bỏ yêu cầu bổ sung | tài liệu cũ |
| S4 | §1 bước 11, §3.1 #6 | Đơn sang `Returned` khi **nhận đủ hàng** (đúng §35 `S14H`, `TC-41`), không phải khi đóng phiếu | mâu thuẫn nội bộ |
| S5 | §3.3 | Thêm `Processing → Pending` (hoàn một phần xong, còn thiếu — `TC-16` cần), `Unknown → Pending`; `Pending → NotRequired` khi từ chối/huỷ; 2 cạnh "chốt tiền hoàn" (`AQ3`) | **đổi hành vi — cần ký** |
| S6 | §3.3 #2, E8 | Điều kiện "đã thu tiền" chỉ áp cho hoàn **qua cổng**; hoàn tay cho đơn chưa thu theo `AQ3` | **cần ký** |
| S7 | §12 "gọi cổng nằm trong UoW" | Gọi cổng **ngoài** transaction, 2 UoW | an toàn tiền |
| S8 | §5.1 `OrdRefunds` | Bỏ `RawResponseMasked` (phản hồi cổng thuộc `PaymentHub`); thêm `PaymentTransactionId`, `PaymentRefundId`, `CorrelationId`; thêm index `…_Open`, 2 CHECK | schema |
| S9 | §5.1, §11 bảng cột | `OrdReturns` +`TaxRefundedAmount` (§11 bỏ sót), +CHECK đóng phiếu; `RowVersion xid` → `ConcurrencyStamp` có sẵn; đóng phiếu dùng quyền `Return.Approve` | schema/quyền |
| S10 | §6.2, §10 | Route `/api/app/returns` → `/api/v1/order-returns` + `[RemoteService(IsEnabled = false)]`; thêm `/close`, `/refund/settle` | khuôn `D-525` |
| S11 | §6.1 hoàn tay, §7.3 | `ManualRefundDto` thêm `AttemptNo` bắt buộc = `last + 1`; `MaxRefundAttempts` chỉ đếm lần `Failed` qua cổng, và `Return:0010` **chỉ chặn đường qua cổng**: hoàn tay có chứng từ vẫn được. Còn lần chưa rõ kết quả thì cấm cả hai đường (`D-657`) | **đổi hành vi — cần ký** |
| S12 | §6.2 | Thêm `Return:0015`, `Payment:0011`; nhánh sai revision/đợt rỗng = `Sales:0010` + `lyDo`. Cột HTTP ở §6.2 và §12: mọi hàng `Sales:0010` `403` → `409`, `Sales:0011` `403` → `400`; Q19 ⇒ `Closed — D-654` | mã lỗi |
| S13 | §1 Trigger (c), Pre-Condition, A2, §7.2 hàng 2, §4 | `ShipmentReturnedEto` **không** tạo phiếu RMA, không nhập kho; đưa đơn tới `ReturnConfirmed` (gồm cả đơn `AwaitingPickup`) theo bảng §5.7. Không có đường đi ⇒ một dòng DLQ rồi kết thúc. Khớp `SHP-002` §7.1/`TC-32` đã ký (`D-651`) | **đổi hành vi — cần ký** (§10.1) |
| S14 | §3.2 #3, A4, §8.5, §9, `GetAsync` | `Waived` không mở ở WP-30 (chờ Q2) | hoãn |
| S15 | §11 Migration 1/2/5/6 | Gộp **một** migration; NND bằng annotation, không SQL thô | kỹ thuật |
| S16 | §7.1 | Phân loại 6 ETO là `INotificationEvent` + nợ đường đọc lại của bên nhận | khuôn `D-628` |
| S17 | §15.1 Q17 | `Closed — D-609`; sửa câu "trạng thái `Open`" | biên bản |
| S18 | `sal-003` §3, §6.1, §6.2, §16.2 #4 | **CR-3** (đề xuất): 2 cạnh `ReturnRequested → Open`, `ReturnApproved → Open`; hàng 28 ghi theo as-built (đơn `Returned` khi nhận đủ hàng, không đòi đã hoàn tiền); `RequestReturnAsync`/`ApproveReturnAsync` luôn ném `Order:0010`, trả hàng đi qua phiếu trả (`D-652`) | **cần ký** (`AQ1`) |
| S19 | §1, §4 (đường cũ `TraHangAsync`) | Đơn đã giao không trả bằng đường cũ; đơn chưa giao chỉ trả hết bằng đường cũ (`D-653`) | **đổi hành vi — cần ký** (`AQ10`) |
| S20 | §1 A5/E11, §3.3 #2/#7, §6.2, §12 (§15.4 dòng 22) | Hoàn tiền phải chờ nhận **đủ** hàng khi `RequireGoodsReceipt = true` (mặc định) | **đổi hành vi — cần ký** (`AQ8`) |
| S21 | §3.1 #6, §3.3 #2/#7 (§15.4 dòng 23) | Bỏ Job tự đóng phiếu, tự hoàn, tự thử lại. Job chỉ đối soát kết quả cổng và đánh dấu quá hạn | **đổi hành vi — cần ký** (§10.1) |
| S22 | §3.1 #6, §3.2 #4, §3.3 #2, §6.2 (§15.4 dòng 24, 27) | Phiếu `NotReturned` chỉ huỷ được, cấm hoàn tiền bất kể `RequireGoodsReceipt`; job bỏ qua phiếu đã có tiền ra, không đụng `RefundStatus` (`D-656`) | **đổi hành vi — cần ký** (§10.1) |
| S23 | §5.1 (§15.4 dòng 25) | `OrdRefunds.Method` đặt theo thao tác, không copy từ phiếu | **đổi hành vi — cần ký** (§10.1) |
| S24 | BR-010, §3.3 #2, §6.2, §12 (§15.4 dòng 28) | Giao dịch còn lần hoàn chưa rõ ⇒ cấm hoàn tiếp, kể cả hoàn tay (`Payment:0011`, `D-657`) | **đổi hành vi — cần ký** (§10.1) |
| S25 | §3.2 #4, §11 Setting, TC-55 (vii)(viii) (§15.4 dòng 29) | Hạn gửi hàng tính từ **giờ duyệt phiếu** (§5.8); bản v1.8 không ghi mốc | **đổi hành vi — cần ký** (§10.1) |

## 10. Câu hỏi mở

> **Chữ ký G2 gồm ba phần, ký cùng một lần:** (1) tài liệu này (vòng 4) kèm lựa chọn cho **sáu câu** và **sáu thay đổi không có phương án chọn** ở §10.1; (2) SRS `SAL-006` v1.12, phần đổi so với bản đã ký nằm ở SRS §15.4 (đối chiếu §9); (3) hai lần sửa `SAL-003`: CR-2 (theo `D-609`) và CR-3 (S18). Thiếu một phần thì chưa code WP-30.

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

Hệ thống chưa có cách xác nhận cổng đã thật sự trả tiền cho khách. Bật lên bây giờ thì phiếu sẽ kẹt ở "chưa rõ kết quả". Trong lúc đó kế toán hoàn tay (chuyển khoản, tiền mặt) có chứng từ, dùng được ở cả hai phương án, **trừ** giao dịch còn một khoản hoàn chưa rõ kết quả: khoản đó phải có người đối chiếu với cổng trước (xem dòng cuối bảng "Sáu thay đổi" bên dưới).

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: làm đủ, để tắt** | Kiểm được bằng cổng giả. Chỉ bật khi đủ năm điều kiện: có tài liệu hoặc môi trường thử của VNPay; hệ thống đọc được kết quả "đã trả tiền" từ cổng; người duyệt cách xử lý tay cho khoản quá 24 giờ chưa rõ; API hoàn tiền sẵn có không còn gửi được lệnh hoàn thứ hai trong lúc phiếu chưa rõ kết quả; việc chạy nền của Sales đã bật (`Sales:Workers:Enabled`) để hỏi lại cổng các khoản chưa rõ |
| (b) Hoãn, không làm ở WP-30 | Bớt một phần việc (khoảng 600 dòng code), nhưng luật chống trả tiền hai lần đã ký chưa có gì để kiểm |

**Chi phí lùi:** thấp. Đang tắt sẵn; muốn bỏ thì gỡ phần code, không đổi cơ sở dữ liệu. Sau khi bật mà đã trả tiền thật thì không lùi được khoản đó.

*Thêm sau khi ký (25/12/2026, `D-670`, `D-671`, người xác nhận khi duyệt lô):* ngoài năm điều kiện ở (a), còn phải sửa cách đọc phản hồi sai chữ ký của cổng, và xác minh thêm hai điều với VNPay. Danh sách đủ ở §5.6.

#### AQ7. Dữ liệu trả hàng cũ bị sai: để người xem hay tự sửa?

Có ba nhóm. **Chưa đếm** trên dữ liệu thật; nhóm nào bằng 0 thì bỏ qua.

1. Phiếu cũ có số tiền đề nghị hoàn tính theo công thức sai.
2. Đơn kẹt ở "yêu cầu trả" hoặc "đã duyệt trả" mà phiếu đã huỷ, hoặc chưa từng có phiếu.
3. Đơn đã trả **một phần** bằng đường trả hàng cũ. Hệ thống ghi số đã trả là 0, nên phiếu mới cho trả lại đúng phần đó và có thể **hoàn tiền thừa**.

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: không tự sửa** | Vận hành chạy truy vấn liệt kê cả ba nhóm, người quyết từng nhóm, sửa bằng script được duyệt sau khi sao lưu. Phiếu nhóm 1 còn mở thì hệ thống chặn hoàn tiền, chốt tiền hoàn và đóng tới khi sửa. Nhóm 2 đứng yên. Nhóm 3 **không có gì chặn**, nên phải xử lý xong trước khi phát hành |
| (b) Tự tính lại khi nâng cấp cơ sở dữ liệu | Không phải làm tay, nhưng số tiền đã ghi bị đổi mà không ai xem; nhóm 2 và 3 vẫn cần người |

**Chi phí lùi:** (a) không có gì để lùi; script lùi bằng bản sao lưu. (b) cao, chỉ lùi được bằng bản sao lưu.

#### AQ8. Khách hứa trả đủ nhưng chỉ gửi về một phần: phiếu kết thúc thế nào?

Ví dụ phiếu ghi trả 3 món, kho chỉ nhận 2. Theo thiết kế hiện nay phiếu này không đóng được (chưa đủ hàng), không huỷ được (đã nhận hàng), và **không hoàn tiền được**: hệ thống chỉ cho hoàn khi kho đã nhận đủ hàng của phiếu. Cùng loại là yêu cầu hoàn tiền **trước** khi hàng về cho khách quen.

Shop có thể tắt điều kiện "nhận đủ hàng mới hoàn" bằng thiết lập `Returns.RequireGoodsReceipt` (mặc định đang bật). Tắt rồi thì có thêm một ca treo: đã hoàn một phần hoặc hoàn đủ mà hàng không bao giờ về. Phiếu đó không đóng được (hàng chưa về), không huỷ được (tiền đã ra); hệ thống chỉ ghi một dòng cảnh báo vào nhật ký (log `Warning`).

| Phương án | Hệ quả |
|---|---|
| **(a) Khuyến nghị: ghi nợ, làm sau WP-30, trước khi phát hành** | Tới khi làm xong, phiếu loại này **bị treo** và kế toán chưa hoàn được tiền trên phiếu; hoàn tiền trước khi hàng về cũng chưa có. Phải xử lý cả hai ca treo ở trên **trước khi cho bất kỳ shop nào tắt** `Returns.RequireGoodsReceipt` |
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
- **Phải phát hành cùng nút tạo phiếu.** Hôm nay chưa màn hình nào tạo được phiếu trả: màn phiếu trả nội bộ chỉ có duyệt, từ chối, nhận hàng, đóng, huỷ, ghi hoàn tiền. Nút tạo có ở bước `W30-3` trên Web Admin; chặn trước khi có nút này thì nhân viên không trả hàng được cho đơn đã giao. *Thêm sau khi ký (26/12/2026):* "hôm nay" ở trên là lúc ký. Nút tạo nay đã có trên Web Admin (`W30-3`), chưa phát hành; hai phần vẫn phải phát hành cùng nhau.

**Chi phí lùi:** thấp. Bỏ lệnh chặn và hiện lại nút; không đổi cơ sở dữ liệu. Đơn đã trả bằng phiếu giữ nguyên.

*Ghi chú cho người code:* màn cũ hôm nay **không** hiện lỗi tử tế. `DonHangController.TraHang` không bắt `BusinessException` (`src/eCommerce.Web/Controllers/DonHangController.cs:72-78`), khác `TraHangController`; vì vậy lát 2b phải sửa controller này cùng lúc với lệnh chặn.

#### Sáu thay đổi không có phương án chọn

Ký G2 là đồng ý cả sáu, khuyến nghị kèm theo cũng thành việc phải làm. Không đồng ý mục nào thì ghi vào biên bản; mục đó quay lại sửa tài liệu trước khi code.

| Thay đổi so với bản đã ký 22/12/2026 | Hệ quả | Khuyến nghị | Chi phí lùi |
|---|---|---|---|
| **Khách mua online bắt đầu được tích điểm, và đơn có khách chỉ sang được "đã giao" khi ghi được điểm.** Bản đã ký ghi điểm bằng 0 nên không có điều kiện này | Đơn có khách **không giao thành công được** nếu shop chưa có luật tích điểm, tài khoản điểm của khách bị khoá, hoặc khách đang bị chặn. Đơn đứng ở "đang giao" tới khi xử lý xong. Đơn không gắn khách không bị ảnh hưởng | Đồng ý, để doanh số và điểm của khách không bao giờ thiếu. **Trước khi phát hành**, mỗi shop phải có luật điểm; shop không tích điểm thì đặt tỉ lệ 0. Vận hành rà trước tài khoản điểm bị khoá và khách bị chặn còn đơn đang giao. Hôm nay chưa có màn hình tạo luật hay mở khoá: luật đặt bằng cấu hình `Loyalty:SeedRule:*`, mở khoá bằng script được duyệt. Đặt tỉ lệ 0 qua `Loyalty:SeedRule:*` chỉ có tác dụng khi cơ sở dữ liệu **chưa có** luật điểm; đã có luật thì seed bỏ qua và chưa có màn sửa | Trung bình: bỏ lời gọi ghi điểm thì đơn giao được, nhưng doanh số và điểm của các đơn đó phải bù lại sau |
| **Hàng hoàn do giao thất bại không tạo phiếu trả nữa** (`D-651`). Bản đã ký nói tạo phiếu | Đơn chỉ chuyển tới "xác nhận hoàn". Nhân viên phải đếm hàng rồi tự bấm bước tiếp theo, kho mới nhập. Hệ thống lỡ mất tin báo của hãng thì đơn đứng ở trạng thái cũ, không ai được báo | Đồng ý: đúng với tài liệu vận đơn `SHP-002` đã ký, và tạo thêm phiếu sẽ nhập kho hai lần cùng lô hàng. Việc bắt kịp tin báo bị mất phải xong **trước khi phát hành** | Thấp: đổi một chỗ nhận tin; đơn đã chuyển giữ nguyên |
| **Hệ thống không tự đóng phiếu, không tự hoàn tiền, không tự thử hoàn lại** | Người phải bấm từng bước. Việc chạy nền chỉ còn hai: hỏi cổng kết quả các khoản chưa rõ, và đánh dấu phiếu quá hạn gửi hàng | Đồng ý | Thấp: thêm lại việc chạy nền |
| **Loại hoàn tiền ghi theo việc đã làm**: kế toán tự hoàn thì khoản đó là "hoàn tay", dù phiếu ghi phương thức khác | Khoản hoàn tay luôn phải có chứng từ. Một phiếu có thể có cả khoản tay lẫn khoản qua cổng | Đồng ý | Thấp khi chưa có khoản hoàn thật; đã có thì giữ nguyên loại của khoản cũ |
| **Phiếu quá hạn gửi hàng chỉ huỷ được** (`D-656`), không đóng, không hoàn tiền. Hạn mặc định 14 ngày, tính **từ lúc phiếu được duyệt** | Phiếu đã hoàn tiền thì không bị đánh dấu quá hạn. Huỷ xong, đơn chỉ trở lại bình thường nếu chọn `AQ1` (a). Hàng về **sau** khi phiếu bị đánh dấu thì không nhận vào phiếu đó được, và phiếu mới thường bị từ chối vì hạn đổi trả (7 ngày) ngắn hơn | Đồng ý. Shop hay nhận hàng muộn thì nâng `Orders.ReturnDeadlineDays` | Thấp: gỡ lệnh chặn, không đổi cơ sở dữ liệu |
| **Giao dịch còn một khoản hoàn chưa rõ kết quả thì không hoàn thêm được, kể cả hoàn tay** (`D-657`) | Có thể gặp **ngay cả khi hoàn qua cổng đang tắt**. Hệ thống có sẵn một API hoàn tiền (`HoanTienAsync`); gọi API đó cho giao dịch VNPay, chỉ cần cổng nhận yêu cầu một lần là để lại khoản "chờ xác nhận" không bao giờ tự đổi. Từ đó mọi lần hoàn tay trên giao dịch này báo lỗi `Payment:0011`, và **hệ thống chưa có lối ra** | Đồng ý chặn: cho hoàn tiếp có thể trả tiền hai lần. Trước khi phát hành: (1) làm thao tác "ghi kết quả đối chiếu với cổng" có chứng từ (`AQ12`); (2) vận hành liệt kê các khoản chưa rõ đang có; (3) tới khi có (1), không ai gọi API hoàn tiền sẵn có cho giao dịch VNPay | Thấp: bỏ lệnh chặn, nhưng mất lớp bảo vệ chống trả hai lần |

Các thay đổi nhỏ hơn cũng nằm trong chữ ký, xem SRS §15.4 dòng 5 (hoàn nhiều lần), 7–11, 13, 31 và 32: gọi cổng ngoài giao dịch dữ liệu, thêm cột và ràng buộc, đổi quyền đóng phiếu, đổi địa chỉ API, đánh số lần hoàn tay, đổi mã HTTP của hai lỗi, chỉ cấm lồng hai khoá của Sales (dòng 31), và cờ chạy nền `Sales:Workers:Enabled` mặc định tắt (dòng 32): phiếu quá hạn gửi hàng **không** được đánh dấu tới khi vận hành bật cờ.

Kế toán xem thêm dòng **Q21** ở §10.2: cổng từ chối đủ 3 lần thì vẫn hoàn tay được.

### 10.2 `decider` đã trả lời

`TẠM CHỐT` (DEC). Người ký không cần chọn lại; phần nào đổi SRS thì đã nằm trong §9.

| Id | Câu | Kết quả |
|---|---|---|
| **AQ2** | `BR-SAL-003-019` đòi khoá phân tán theo đơn cho mọi chuyển trạng thái (`sal-003` Q9) | **Closed — `D-650`.** Không thêm ở `W30-2`; nợ `SAL-003-Q9`, chặn release. `TC-29` của `sal-003` **không** viết ở `W30-4`, cấm ca bỏ qua hoặc xanh giả; `TC-09` vẫn phải xanh. Hàng rào thật là `RowVersion` (`modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:131`) |
| **AQ5** | Nhận `ShipmentReturnedEto` | **Closed — `D-651`**, khác khuyến nghị vòng 1: đích là `ReturnConfirmed`, không dừng ở `Returning`; không có đường đi ⇒ DLQ. Thiết kế ở §5.7; phần đổi SRS (S13) người ký cùng G2 |
| **AQ6** phần 1 | Hai method cũ `RequestReturnAsync`/`ApproveReturnAsync` (N1) | **Closed — `D-652`.** Ném `Order:0010` ngay sau kiểm quyền, trước khi đọc đơn, cho cả duyệt lẫn từ chối; giữ chữ ký, route, quyền. Chữ `SAL-003` gộp vào CR-3 (`AQ1`) |
| **AQ6** phần 2 | Đường cũ `TraHangAsync` (N2) | **Chuyển người** — `D-653` mới là đề xuất ⇒ thành `AQ10` ở §10.1 |
| **AQ9** | Q19: map HTTP cho `Sales:0010`/`0011` | **Closed — `D-654`.** `0010` ⇒ `409`, `0011` ⇒ `400` (§3.6); không map `Order:0001`/`0006`/`0010` ở WP-30 |
| **Q20** (SRS) | Phiếu quá hạn gửi hàng (`NotReturned`) kết thúc thế nào | **Closed — `D-656`**, người ký cùng G2. Chỉ huỷ, không đóng, cấm hoàn tiền bất kể `RequireGoodsReceipt`. Job chỉ đánh dấu phiếu chưa hoàn đồng nào, giữ nguyên `RefundStatus` |
| **Q21** (SRS) | Đủ `MaxRefundAttempts` lần cổng từ chối thì chặn gì | **Closed — `D-657`**, người ký cùng G2. `Return:0010` chỉ chặn đường qua cổng, hoàn tay có chứng từ vẫn được. Còn lần chưa rõ kết quả thì cấm cả hai đường: trong phiếu ⇒ `Sales:0010`, ngoài phiếu ⇒ `Payment:0011` |
| **AQ14** | `ShipmentReturnedEto` cùng vận đơn đã xử lý nhưng `OrderId` khác: NÉM hay vào DLQ? | **Closed — `D-674`**, chốt sau khi ký G2, đã code (`8a5138f7`). Một dòng DLQ `XungDotPayload` rồi kết thúc, không NÉM; chỉ áp cho handler này. Thiết kế và lưu ý khi phát lại ở §5.7. Người duyệt xem trước release |

### 10.3 Còn mở, không chặn G2

**AQ11** (`D-657` (5); chặn việc **bật** `GatewayRefundEnabled`): làm sao để gọi thẳng `HoanTienAsync` không hoàn lần hai khi phiếu đang chưa rõ kết quả (R9)?

- **(a) Khuyến nghị:** `HoanTienAsync` cũng NÉM `Payment:0011` khi giao dịch còn dòng chưa rõ, và giữ khoá tới hết UoW. Một luật cho mọi đường, nằm trọn trong `PaymentHub`. Phải sửa tài liệu `PAY-001` đã duyệt trước.
- (b) Cấm `HoanTienAsync` với giao dịch của đơn có phiếu trả. `PaymentHub` không biết phiếu trả của `Sales`, nên phải thêm phụ thuộc ngược.

Riêng phần "giữ khoá tới hết UoW" phải xong **trước phát hành**, vì khe đó có cả khi cờ tắt (R9). Chủ: BA `PAY-001` + DEC.

**AQ12** (chặn **phát hành** nếu người ký theo khuyến nghị ở §10.1; R10): khoản hoàn đã gửi cổng mà không rõ kết quả thì ai kết luận, bằng thao tác nào?

- **(a) Khuyến nghị:** thêm vào `PaymentHub` thao tác "ghi kết quả đối chiếu" cho dòng `ChoXacNhan`/`KhongXacDinh`: quyền riêng, bắt buộc mã chứng từ của cổng, chuyển sang `DaHoan` (kèm `RegisterRefund` cùng UoW) hoặc `TuChoi`, dòng đã kết luận thì NÉM. Làm chung lượt sửa `PAY-001` với `AQ11`. Đây cũng là lối ra cho phiếu `Unknown` quá 24 giờ (điều kiện (iii), §5.6): `QueryAsync` đọc bảng trước nên phiếu tự theo kết quả đã ghi.
- (b) Mỗi ca một script được duyệt sau khi sao lưu. Không phải code, nhưng tiền thật sửa bằng tay ngoài audit của hệ thống.

Chủ: BA `PAY-001` + người ký.

**AQ13** (`D-665` (4); chặn **phát hành**): đơn có hai giao dịch đã thu (khách trả cả hai lần thử) thì hoàn vào giao dịch nào? Hôm nay phiếu của đơn này báo `Payment:0012` và **không có lối hoàn tiền**. Hoàn thẳng giao dịch thừa bằng `HoanTienAsync` cũng không mở được, vì giao dịch đã hoàn hết vẫn tính là đã thu. "Chốt tiền hoàn" không phải lối ra: shop vẫn nợ khách.

- **(a) Khuyến nghị:** kế toán chọn giao dịch gốc khi hoàn; port nhận mã giao dịch và kiểm nó thuộc đơn. Dùng được cả khi cả hai giao dịch còn tiền.
- (b) Bỏ qua giao dịch đã hoàn hết khi đếm. Sửa một chỗ, nhưng phải hoàn xong giao dịch thừa trước, mà hoàn qua VNPay còn kẹt "chưa rõ" (N4).

Trước phát hành `ops` đếm (chỉ `SELECT`) đơn có từ 2 giao dịch đã thu; khác 0 thì người quyết từng ca. Chủ: BA `SAL-006` + người ký.

---

## 11. Bảng BR → lát → test

| BR | Lát | TC |
|---|---|---|
| 001, 002, 014, 015, 022 | 2a, 2b, 2d, 2e, 2h | 06, 07, 08, 21, 22, 27, 42, 46, 48, 49, 50, 53, 54, 55 |
| 003, 004 | 2a, 2b, 2e, 2h (hàng rào DB có sẵn) | 04, 05, 09, 10, 11, 44, 46, 47, 49, 52, 57 |
| 005, 006, 007, 008 | 2a, 2b, 2e | 15, 16, 23, 24, 30, 40, 53, 54 |
| 009, 010 | 2a, 2e, 2f | 13, 14, 17, 18, 19, 33, 43, 50, 51, 52, 53, 54, 56 |
| 011, 012 | 2c | 20, 34, 41, 45 |
| 013 | 2g | 26 |
| 016, 017 | 2b, 2f | 29, 35, 36 |
| 018, 019, 020 | 2g | 28, 32, 37 |
| 021 | 2b, 2e, 2f | 31 |
| 023 | 2d | 38 |

Phần thêm ở vòng 2 và 3 (lập trước khi code; ca nào đã có test thì ghi "đã có" hoặc xem SRS §14.1, ca còn lại `qa` viết ở `W30-4`; `TC-xx` là mã của SRS §14.1 trừ khi ghi khác). Ca hoàn tiền phải dựng phiếu **đã nhận đủ hàng**, nếu không sẽ đỏ vì guard hàng chứ không vì điều đang kiểm.

| Luật | Lát | Ca phải có |
|---|---|---|
| `SHP-002` §7.1, `D-651`, `D-674` | 2h | `TC-12`, `TC-46`, `TC-47`; `shp-002` `TC-32` (vế Sales); `AwaitingPickup`/`OutForDelivery`/`DeliveryFailed`/`Returning` ⇒ `ReturnConfirmed`, 0 chứng từ kho, 0 phiếu; `Delivered` ⇒ đúng một dòng DLQ, sự kiện kế tiếp vẫn chạy; đơn đã kết thúc mà trục 1 còn `AwaitingPickup` ⇒ DLQ, không ra `Order:0006`; giao lại ⇒ 0 lịch sử mới; ghi DLQ hỏng ⇒ NÉM; cùng vận đơn khác `OrderId` ⇒ không NÉM, đúng một dòng DLQ `XungDotPayload`, đơn không đổi, 0 lịch sử mới (`TC-57`). **Đã có:** `OrderShipmentReturnedTests` (đơn vị), `SalesReturnShipmentHostTests` (PostgreSQL; `TC-12`, `TC-57` chỉ ở tầng đơn vị). **Chưa có**, `qa` viết ở `W30-4` (`D-674`): `InboxProcessor` thật trên PostgreSQL, sự kiện xung đột rồi sự kiện của đơn khác ⇒ cả hai `Processed`, đúng một dòng DLQ |
| `BR-SAL-003-016`, `D-652` (N1) | 2b | `sal-003` `TC-36`: gọi hai method ⇒ `Order:0010`, trục 4 và lịch sử không đổi; `TC-02`, `TC-44`: tạo phiếu khi quá cửa sổ ⇒ `Return:0005`; `OrderStatusApiHopDongTests` vẫn xanh |
| `D-653` (N2, khi `AQ10` = (a)) | 2b | `TC-48`: đơn đã giao ⇒ `Order:0010`, 0 chứng từ `TH-*`; chưa giao + trả một phần ⇒ `0010`; chưa giao + trả hết ⇒ như cũ; màn chi tiết đơn đã giao không có `nut-tra-hang` |
| `D-654` | 2a, 2g | `TC-49`: (i) bản đồ mã của Host cho hai mã, ở 2a; (ii)(iii) qua HTTP, ở 2g khi route `v1` ra đời: trả vượt ⇒ `400` + `Sales:0011`, duyệt lần hai ⇒ `409` + `Sales:0010` |
| Không đứt giữa lát (§6) | 2a | Integration qua app service, ngay sau migration: tạo → duyệt → nhận đủ → đóng khi chưa hoàn ⇒ `Return:0012` (không phải `23514`); hoàn đủ rồi đóng ⇒ `Closed`; dòng trả lưu đúng `OrderLineQuantitySnapshot`, `ReturnedBeforeQuantity`. Ca này chạy lại ở mọi lát sau; từ 2e bước hoàn kèm chứng từ |
| CR-3 (`AQ1`) | 2a, 2c | `sal-003` `TC-34`, `TC-35` ở 2a (hai cạnh về `Open`, không thêm cạnh nào khác); `sal-003` `TC-37` ở 2c (nhận đủ hàng ⇒ đơn `Returned`, không chờ tiền) |
| Trục tiền, `AQ3`, `AQ8` | 2a, 2e, 2f | `TC-50`; (vii): hoàn khi `Awaiting`/`PartiallyReceived` ⇒ `Sales:0010`, 0 dòng `OrdRefunds` |
| Hoàn qua cổng, `AQ4` | 2f | `TC-51`; (iv): UoW 2 hỏng khi cổng đã trả kết quả rõ ⇒ dòng giữ `Processing`; chạy job ⇒ phiếu theo đúng kết quả đã ghi ở `PayRefunds`, cổng vẫn chỉ bị gọi 1 lần; (v): hoàn tay một phần rồi hoàn nốt qua cổng ⇒ dòng mới `Method = 0`, dòng cũ giữ `Method = 1`. Test quét mã: một nơi gọi `ExecuteAsync` |
| `AttemptNo`, `Method` theo thao tác | 2e | `TC-52` |
| Hàng rào DB mới | 2a | `TC-53`: năm ca chèn thẳng SQL, đúng tên index/CHECK |
| Phiếu cũ sai tiền, `AQ7` | 2d, 2e, 2f | `TC-54`; (iv) đóng phiếu ở 2d; (ii) qua cổng ở 2f; (vi) phiếu mới có hai cột phân bổ `= 0`, hoàn được |
| `D-656` | 2d (guard đóng), 2e (guard hoàn), 2h (job) | `TC-55`: đóng, hoàn ⇒ `Sales:0010`; huỷ được; phiếu đã có tiền ra ⇒ job bỏ qua, log `Warning`. Mốc hạn (§5.8): phiếu tạo 20 ngày trước, duyệt 1 ngày trước ⇒ job **không** đánh dấu; thiếu dòng lịch sử duyệt ⇒ bỏ qua, log `Warning`. **Đã có** cho phần job: `ReturnOverdueJobTests`, `SalesReturnShipmentHostTests.TC55_*` |
| Đóng khi hàng chưa về | 2a | `TC-21`, thêm ca `RequireGoodsReceipt = false`: phiếu `Awaiting` đã hoàn đủ tiền vẫn NÉM `Sales:0010` |
| Hai tầng khoá (ADR-12) | 2b, 2e | `TC-29`: quét `modules/Sales`, 0 chỗ giành hai khoá **của Sales**; khoá của module khác bên trong không tính |
| `D-657` | 2e, 2f | `TC-17` (ii), `TC-19` (ii)–(iv); `TC-56` (i) hoàn tay ở 2e, (ii) qua cổng ở 2f |
| `D-665` | 2e, 2g | `PaymentRefundPortTests.Hai_giao_dich_da_thu__NEM__khong_doan` + bản đồ mã của Host (đã có); 2g, HTTP (đã có): `SalesOrderReturnHostTestsHttp.D665_don_hai_giao_dich_da_thu__POST_hoan_tay_va_qua_cong__409_Payment_0012__0_dong` — hoàn tay và qua cổng đều `409` + `Payment:0012`, 0 dòng `OrdRefunds`, 0 dòng `PayRefunds`, 0 lời gọi cổng |
| `D-666` | 2f, 2h | `OrderReturnCorrelationTests` (phiếu, lịch sử, ETO), `ReturnRefundReconcileJobTests.Moi_nhip_dat_ma_tuong_quan_moi__ghi_vao_lich_su__tra_lai_sau_khi_xong` (job đối soát) (đã có); 2h (đã có): `ReturnOverdueJobTests.TC55_i_qua_han__chi_GoodsStatus_NotReturned__mot_lich_su_Goods__tien_va_don_khong_doi` (dòng `NotReturned` có mã 32 ký tự), `OrderShipmentReturnedTests.D666_ma_tuong_quan_cua_su_kien_dai__cat_con_64__tra_lai_ma_cu` |
| `D-667` | 2f, 2g | `OrderReturnHoanChenNhauTests` (hoàn tay), `OrderReturnHoanQuaCongTests.Chen_nhau_vuot_tran_giao_dich_luc_chuan_bi__NEM_Return_0007` (đã có); 2g, HTTP (đã có): `SalesOrderReturnHostTestsHttp.D667_hai_POST_hoan_tay_chen_nhau__mot_200__ben_thua_409_Return_0007` — đúng một dòng `PayRefunds` và một dòng `OrdRefunds` |
| `D-670`, `D-671`, `D-672` | 2f | `TC-51` (vi)–(x); `OrderReturnHoanQuaCongTests`, `PaymentRefundPortQuaCongTests`, `ReturnRefundReconcileJobTests` (đã có). Log hết lượt cổng `[SAL-006-HET-LUOT-CONG]`: assert giao `qa` (`D-672`) |
| `D-681` | `W30-4` | ✅ `TC-58` (đã có): `OrderReturnHoanQuaCongTests.TC58_*`, `OrderReturnTienHoanTests.TC58_*`; negative control bỏ điều kiện ⇒ đỏ (`NC-58`). Ca entity từng hoàn tiền trên phiếu `Requested` (`OrderReturnTests.GhiNhanHoanTien__cong_don…`, nhóm `Hoan_*` ở `OrderReturnTienHoanTests`) đã sửa: duyệt phiếu trước rồi mới hoàn, `Version` mong đợi đổi theo; không nới guard |
| `D-682` | `W30-4` | ✅ `TC-59` (đã có): `OrderReturnTaoPhieuTests.TC59_*`, `SalesOrderReturnHostTests.TC59_i`…`TC59_iv` (PostgreSQL); `TC-39` đã sửa theo §3.2; negative control bỏ từng lời gọi kiểm kho (tạo, duyệt) ⇒ đỏ (`NC-59a`, `NC-59b`) |
| `BR-SAL-003-019`, `D-650` | — | **nợ**, không viết ở `W30-4`; `sal-003` `TC-09` phải xanh |

Negative control bắt buộc ở `W30-4`: bỏ trần hoàn; bỏ so `PayloadHash`; gửi luỹ kế thay delta; bỏ `DamagedIn`; bỏ `B2`; cho `Unknown → Processing`; bỏ lệnh ném ở `RequestReturnAsync`; handler §5.7 dừng ở `Returning`; bỏ guard hàng đã nhận đủ (`TC-50` (vii) đỏ); bỏ guard phiếu cũ sai tiền (`TC-54` đỏ); bỏ kiểm lần hoàn chưa rõ, trong phiếu (`TC-17` (ii) đỏ) và trên giao dịch (`TC-56` đỏ); job quá hạn dùng `CreationTime` thay giờ duyệt (`TC-55` đỏ); `QueryAsync` bỏ bước đọc `PayRefunds` (`TC-51` (iv) đỏ).

## 12. Tự kiểm

- Mọi bảng ghi chủ `Sales`; bảng mới có `TenantId` + unique `NULLS NOT DISTINCT`. `PaymentHub`, `Inventory`, `Loyalty`, `Customers`: 0 migration.
- Mỗi hợp đồng có chữ ký và bên gọi; mỗi thay đổi schema có đường lùi (§4). 0 endpoint/trường nhà cung cấp được đoán.
- Chưa đo trong phiên này: luật phân loại lệch của `REC-001` với hoàn tay (R4), backfill trên dữ liệu thật (DB dev có 0 phiếu trả).
- DOCREV đã dựng toàn bộ §4 (8 cột, 5 CHECK, 4 unique, backfill) trên bảng thật PostgreSQL 17 trong `BEGIN … ROLLBACK`: tạo được, số unique `143 → 147`. Migration do EF sinh thì chưa có để kiểm.
- Số dòng code và E2E ở §6 đọc lại trong vòng 4; cỡ từng lát vẫn là ước đoán.

# `SAL-006` — Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `SAL-006` |
| **Module** | **Sales** — `modules/Sales/` đã tách (`eCommerce.Sales.Domain/Order.cs`, `OrderReturn.cs:57`; `docs/structure-and-techstack.md:68` ghi rõ `RMA`). Phạm vi theo `D-70`: RMA cho **đơn giao vận**; trả hàng **tại quầy** đã xong ở `Pos` (`RetailReturn`, `D-42`) — không làm lại |
| **Giai đoạn** | **GĐ2 — Vận hành VN** (`docs/implementation-plan.md:113` liệt kê `SAL-006` trong GĐ2; `:430` mô tả *"Trả hàng / **RMA** & hoàn tiền (một phần / toàn bộ)"*) |
| **Ưu tiên** | **Must have** — là mắt xích bắt buộc của TMĐT VN (`docs/business-modules-proposal.md:360`: *"không chấp nhận được với TMĐT. Ta **phải** có compensation hoàn tiền + huỷ/trả một phần"*) |
| **Trạng thái** | 🟡 `Draft` — chờ review |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + BA vận hành + Kế toán** |
| **Phiên bản / ngày** | `v1.12 — 23/12/2026` (v1.9 áp thiết kế [SAL-006-arch](SAL-006-arch.md) §9 và `D-609`, `D-650`…`D-654`; v1.10 sửa theo DOCREV vòng 5; v1.11 áp `D-656`, `D-657`; v1.12 sửa theo DOCREV vòng 6 và SAL-006-arch vòng 4; bảng thay đổi ở §15.4, **người đã ký 24/12/2026 — `D-658`**. Bản ký 22/12/2026 là v1.8; v0.1 — 14/10/2026; lịch sử §15.4 + §35.9). Nhãn **"chờ người ký G2 (AQx)"** còn trong thân là chữ lúc trình: `D-658` chọn (a) cả sáu câu `AQ1`/`3`/`4`/`7`/`8`/`10` và đồng ý sáu thay đổi §10.1 của arch, đúng phương án thân đang viết. Thêm **sau khi ký** (25/12/2026): câu tiền tệ ở BR-023 (`D-664`) và mã `Payment:0012` cho đơn có hơn một giao dịch đã thu ở §3.3 #2, §6.2, §12 (`D-665`); mã `Return:0016` khi cổng từ chối (`D-670`); bên nhận không đẩy DLQ vì khoảng trống phiên bản (`D-668`); hoàn tay chỉ nhập số chứng từ (`D-669`); job đối soát hỏi cổng một lần mỗi nhịp, metric chưa rõ thêm nhãn `result` (`D-671`); hàng hoàn cùng vận đơn nhưng khác đơn vào DLQ thay vì ném lỗi (`D-674`; §7.2); khoá chống trùng của sự kiện này mang thêm shop (`D-675`; §7.2, §7.3). Tất cả TẠM CHỐT, người xác nhận khi duyệt lô. Phần nào đã có code: xem §36 |
| **Tài liệu liên quan** | `SAL-003` (state machine 4 trục — **trục 4** là `ReturnStatus`; `docs/features/sales/sal-003-state-machine-4-truc.md:218-279`, `:987`) · `XC-001` (Money/làm tròn — đã có code, `shared/eCommerce.Kernel`) · `XC-002` (outbox/inbox & idempotency — đã có code) · `XC-003` (khoá phân tán) · `XC-004` (`[Authorize]` cấp class, permission, tenant) · `XC-005` (log/metric — registry metric) · `XC-006` (thuế GTGT — snapshot thuế trên dòng đơn) · `SHP-002` (`ShipmentReturnedEto` → Sales RMA; `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:634`) · `INV-001`/`INV-002` (sổ cái kho append-only) · `PaymentHub` (`IPaymentProvider.RefundAsync`) · `REP-001`/`REP-002` (read-model) · `LOY-001` (`OrderReturnedEto`, khoá đảo điểm có `returnId`; `docs/features/loyalty/loy-001-diem-thuong.md:406,430,444`) · `ACC-001`/**`EINV-003`** (đã có tài liệu — `docs/features/`) · `docs/templates/feature-design-template.md` |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `SAL-006` chốt **vòng đời phiếu trả hàng (RMA)**, **hai trục con của phiếu** (hàng hoá · tiền), **quy tắc tính số tiền hoàn một phần/toàn bộ bảo toàn tổng**, **đường nhập lại kho** (qua cổng đồng bộ `ICustomerReturnGateway` của `Inventory`, không tự ghi kho — `D-132`), và **đường hoàn tiền qua cổng** với nguyên tắc sống còn: *hoàn tiền là giao dịch **không đồng bộ** ⇒ **cấm retry mù** sau timeout* — phải đối soát trước.

**Vì sao phải có tài liệu này (liên kết chéo đã có sẵn, không phải suy đoán):**

| Hệ quả nếu KHÔNG có `SAL-006` | Bằng chứng |
|---|---|
| Trục 4 của `SAL-003` **đứng im**: `ReturnRequested → ReturnApproved` đòi guard *"có phiếu trả của `SAL-006` tham chiếu đơn này"* | `docs/features/sales/sal-003-state-machine-4-truc.md:275` (dòng 26 của bảng guard trục 4) + `:987` (giả định #3: *"`SAL-006` (RMA) sẽ gọi `ExecuteTransition` cho trục 4"*) |
| Điểm/tiền tích luỹ/công nợ khách **không được đảo** khi trả hàng. `D-45`: **một cửa ghi** sổ khách, **cùng UoW** với phiếu trả. Sales đi qua cổng `ILoyaltyEarnGateway` (method `B2`), **không** gọi `ICustomerLedger` (`D-168`, `D-490`, BR-023) | ✅ có code từ `W30-2d` (§36): `modules/Loyalty/eCommerce.Loyalty.Application.Contracts/ILoyaltyEarnGateway.cs`, `GhiNhanDaoDiemTraHangAsync`; `docs/features/loyalty/loy-001-diem-thuong.md` (`BR-LOY-001-009`, `BR-LOY-001-021`) |
| Read-model doanh thu **chưa trừ trả hàng**: `D-48` chốt báo cáo `Σ thành tiền dòng − chiết khấu chứng từ`, loại chứng từ huỷ, **chưa** trừ trả hàng; ghi âm từ `OrderReturnedEto` là **kế hoạch** của `REP-001` (grain = dòng chứng từ, `D-47`) | `docs/features/reporting/rep-001-read-model-job-tong-hop.md:714`; `docs/nhanh/decisions.md` `D-47`/`D-48` |
| Vận đơn hoàn về (`SHP-002`) **không có ai tiêu thụ** ⇒ đơn đứng ở trạng thái cũ (A2, `D-651`) | `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md:634` (`ShipmentReturnedEto` → **Sales (RMA)** · Inventory · ACC-001) |

### Hiện trạng code (đã kiểm bằng `read`/`grep` trong phiên này — **không** viết theo trí nhớ)

| Hạng mục | Hiện trạng | Bằng chứng (đường dẫn thật) |
|---|---|---|
| Module `Sales` | ✅ **có** (4 project: `Domain` · `Application` · `Application.Contracts` · `EntityFrameworkCore`) | liệt kê `modules/Sales/` (đo 21/11/2026) |
| `Order` / `OrderLine` | ✅ **có** ở `modules/Sales`; **4 trục** (`D-08`), `Status` là giá trị **suy ra**; ghi trạng thái qua `Chuyen*`/`ChuyenKetThuc`, **không** setter công khai | `modules/Sales/eCommerce.Sales.Domain/Order.cs:45`, `:419`; `OrderStateMachine.cs` |
| Trục 4 (`ReturnStatus`) | ✅ **có** 7 giá trị (`Open`…`Cancelled`, `PartiallyReturned = 6` thêm ở cuối — `D-17`); `FulfillmentStatus` mở rộng theo `D-08` | `src/eCommerce.Domain.Shared/Enums.cs:435`, `:151` |
| Entity RMA | ✅ `OrderReturn` · `OrderReturnLine` · `OrderReturnHistory` (migration `Gd1S14_OrderReturn`); ✅ bảng `OrdRefunds` + trục `RefundStatus` từ `W30-2a` (migration `Added_Sales_ReturnRefunds`, §36); ✅ hoàn tay sinh dòng `OrdRefunds` từ `W30-2e`, hoàn qua cổng từ `W30-2f` | `modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs`; `src/eCommerce.EntityFrameworkCore/Migrations/20261028041254_Gd1S14_OrderReturn.cs`; `src/eCommerce.EntityFrameworkCore/Migrations/20261223233950_Added_Sales_ReturnRefunds.cs` |
| Cột `ReturnedQuantity` trên dòng đơn | ✅ **có** + `CHECK` DB; kiểu **`int`** cùng `OrderLine.Quantity` — **giữ** tới khi đơn Sales cho phép số lẻ (F14, `D-134`) | `modules/Sales/eCommerce.Sales.Domain/Order.cs:847` |
| Cột tiền đã thu / đã hoàn trên đơn | ❌ **chưa có** (`Order` chỉ có `Subtotal`/`DiscountTotal`/`TaxTotal`/`ShippingTotal`/`GrandTotal`) | `modules/Sales/eCommerce.Sales.Domain/Order.cs:156-164` |
| Ghi trạng thái đơn | ✅ máy trạng thái có guard + `OrdStatusHistory` + ETO outbox (`SAL-003` đã xong); `Order.SetStatus` gán trần đã bị gỡ | `Order.cs:361` (ghi chú), `:419` |
| Loại biến động kho | ✅ tồn kho **vector** (`D-27`): `CustomerReturn` + `DamagedIn = 13`/`DamagedOut = 14` (`OnHand` giữ nguyên khi `DamagedIn`); RMA nhập kho cả `Restock` lẫn hàng lỗi từ `W30-2c` (§36) | `src/eCommerce.Domain.Shared/Enums.cs:41`, `:82-86`; `modules/Inventory/eCommerce.Inventory.Domain/StockLedger.cs:23`, `:33`; `OrderReturnAppService.cs:112-121` |
| Sổ cái kho | ✅ append-only; cổng Sales→Inventory `ICustomerReturnGateway` (idempotent theo số chứng từ; tham số số lượng `int` cùng `OrderLine.Quantity` — F14, `D-134`; nhánh hàng lỗi là method riêng `NhapHangLoiKhachTraAsync`, chứng từ riêng `TH-{ReturnNumber}-{rev}-L` — `D-132`, `D-139`). ✅ Nhận nhiều đợt (F17) đã sửa ở `W30-2c`, xem §36: mỗi đợt một số chứng từ, chỉ nhập phần tăng thêm | `modules/Inventory/eCommerce.Inventory.Application.Contracts/ICustomerReturnGateway.cs:17-43`; `modules/Sales/eCommerce.Sales.Domain/KeHoachNhapHangTra.cs` |
| `PaymentTransaction.RefundedAmount` + `RegisterRefund` | ✅ đã vá ở **lát cắt 1** (§16): ném khi hoàn vượt/chưa thu/`amount ≤ 0` (`PaymentErrorCodes` `0002`–`0004`); ✅ `CHECK` trần `RefundedAmount <= Amount` **đã có** ở DB từ migration `S5` | `modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs`; `modules/PaymentHub/eCommerce.PaymentHub.EntityFrameworkCore/PaymentHubDbContextModelCreatingExtensions.cs:50-59`; §16 |
| `IPaymentProvider.RefundAsync` | ✅ VNPay đã cài đặt ở **lát cắt 2** (§17): trả `ChoXacNhan = true` khi timeout, **cấm** retry mù; đường đối soát `querydr` ở §20–§22 | `modules/PaymentHub/eCommerce.PaymentHub.Application/Providers/VnPayPaymentProvider.cs:235` |
| Project `.Contracts` của PaymentHub | ✅ `eCommerce.PaymentHub.Application.Contracts` có ETO và, từ `W30-2e`, port hoàn tiền cho Sales `IPaymentRefundPort` (ADR-07): đọc số còn hoàn được, ghi hoàn tay; ba method hoàn qua cổng (`PrepareAsync`, `ExecuteAsync`, `QueryAsync`) từ `W30-2f` | `modules/PaymentHub/eCommerce.PaymentHub.Application.Contracts/IPaymentRefundPort.cs:10-44`; `modules/PaymentHub/eCommerce.PaymentHub.Application/PaymentRefundPort.cs` |
| `shared/eCommerce.Kernel` (Money/Currency/làm tròn) | ✅ **có** `Money`, `MoneyAllocator`, `RoundingPolicy` | `shared/eCommerce.Kernel/Money/MoneyAllocator.cs:21` |
| Nền `XC-002` (`IIdempotencyGuard`, inbox, outbox) | ✅ **có** `IIdempotencyGuard` (module `Messaging`); Sales dùng ở `MarketplaceOrderIntakeHandler`; ⚠️ phiếu trả **chưa** dùng guard — chống trùng bằng unique `(TenantId, IdempotencyKey)` (F7); so `PayloadHash` khi trùng khoá: ✅ đã sửa ở `W30-2b`, cùng khoá khác nội dung ⇒ `Messaging:0001` (`OrderReturnService.TaoTrongUowAsync`; xem §36) | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27`; `modules/Sales/eCommerce.Sales.Application/MarketplaceOrderIntakeHandler.cs:47` |
| Audit/permission hạ tầng | ✅ **có**: `eCommerce.Orders.Default/.Manage`, `Orders.Return.Request`/`Approve`/`Receive`/`View`/`RefundManual`, `eCommerce.Payments.Refund`. Nhận hàng dùng `Return.Receive` từ `W30-2c`, đóng phiếu dùng `Return.Approve` từ `W30-2d`, hoàn tay và chốt tiền hoàn dùng `Return.RefundManual` từ `W30-2e`, hoàn qua cổng dùng `Payments.Refund` từ `W30-2f`. Còn khác §9: xem phiếu dùng `Orders.Default`; `View` mới khai, chưa method nào dùng | `eCommerceConsts.cs:90`, `:99-104`, `:112`; provider `:94-98`, `:104`; `OrderReturnAppService.NhanHangAsync`, `DongAsync`, `GhiNhanHoanTienAsync` |
| Khoá phân tán | ✅ **có** hạ tầng thật; `KeyPrefix = "ecommerce:"` (đã sửa bằng `redis-cli MONITOR`) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:222`, `:237` (`options.KeyPrefix`) |
| Registry metric | ✅ **có** `System.Diagnostics.Metrics`, **68 tên** (đo 25/12/2026); RMA có đủ bốn tên của §8.5: `sales_return_requested_total` từ `W30-2b`, `sales_return_closed_total` và `sales_refunded_minor_units_total` từ `W30-2e`, `sales_refund_unknown_total` từ `W30-2f` | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:16-78` (tên), `:190-210` (tag), `:212` (cho phép), `:219` (cấm) |
| Tài liệu `SAL-004`, `SAL-005`, `REP-002`, `ACC-001`, `EINV-003` | ✅ **đã có** trong `docs/features/` (`sales/sal-004-…`, `sal-005-…`; `reporting/rep-002-…`; `accounting/acc-001-…`; `einvoice/einv-003-…`) — các điểm nối ở §4.2/§7 còn phải đối chiếu chéo khi duyệt | liệt kê `docs/features/` (đo 21/11/2026) |
| ✅ Huỷ phiếu rồi tạo phiếu mới (F16) | **Đã sửa ở `W30-2a`, xem §36**: `HuyAsync` đưa trục 4 về `Open` nên đơn tạo được phiếu khác. Phiếu thứ hai khi phiếu trước chưa huỷ vẫn NÉM `Order:0001`/`0006`, đúng `D-135`. Trước đó huỷ phiếu làm đơn kẹt `ReturnRequested` | `OrderReturnService.HuyAsync`; `OrderStateMachine.cs:184-207` |
| ✅ Số tiền hoàn dòng (F18) | **Đã sửa ở `W30-2b`, xem §36**: phiếu mới tính theo BR-005. Trước đó `RefundAmount = (UnitPrice − DiscountAmount) × q`, trong khi `DiscountAmount`/`TaxAmount` là số **của cả dòng**: 3 × 100.000, giảm cả dòng 30.000, trả 1 ra 70.000 thay vì 90.000 | `ReturnRefundCalculator.TinhDong`; `OrderReturnLine.TinhTienHoan` |
| ✅ Guard tạo phiếu (F19) | **Đã sửa ở `W30-2b`, xem §36**: đơn chưa giao, không có mốc giao hoặc quá cửa sổ đổi trả ⇒ `Return:0005` (E5, TC-02/03). Trước đó `TaoPhieuAsync` chỉ chặn đơn `Cancelled` | `OrderReturnService.KiemCuaSoDoiTraAsync` |
| ✅ Hoàn tiền tay (F20) | **Đã sửa ở `W30-2a` (trần phiếu) và `W30-2e`, xem §36**: thêm trần theo số đã thu (BR-009), chứng từ bắt buộc (A5), mỗi lần hoàn một dòng `OrdRefunds` | `OrderReturnService.GhiNhanHoanTienAsync`; `OrderRefund.HoanTay`; `OrderReturnAppService.GhiVaoGiaoDichAsync` |

⇒ 🔴 **Kết luận (cập nhật 25/12/2026):** `SAL-006` chạm cả 3 tài nguyên có tiền thật (kho · tiền · thuế). Các nền `XC-001` (`Money`), `XC-002` (`IIdempotencyGuard`/outbox) và `SAL-003` (trục 4) **đã có code**; phần RMA đã dựng ở các lát `S14` A–H (§28–§35). Handler nhận `ShipmentReturnedEto` (`D-651`) và job phiếu quá hạn (`D-656`, sau cờ `Sales:Workers:Enabled`, **tắt mặc định**) có từ `W30-2h`. **Còn thiếu:** đường bắt kịp khi mất `ShipmentReturnedEto` (`D-651` (5)), chặn release; các nợ khác ở §36. Ghi và đảo sổ khách qua `ILoyaltyEarnGateway` có từ `W30-2d`; hoàn tay có chứng từ, port của PaymentHub và 6 ETO có từ `W30-2e`; hoàn qua cổng và job đối soát có từ `W30-2f`, **tắt mặc định**; API `/api/v1/order-returns` có từ `W30-2g` (§36). **Trong các lệch F16–F20 và F7 (§15.2) còn:** nối `IIdempotencyGuard` (F7). F16 đã sửa ở `W30-2a`; F18, F19 và phần so `PayloadHash` của F7 ở `W30-2b`; F17 ở `W30-2c`; F20 và phần ETO của F7 ở `W30-2e` (§36). Mọi BR tiền/idempotency của phần chưa dựng **chưa kiểm chứng được** (xem §14.4, §15.3).

**Phạm vi:**
- ✅ **Phiếu trả hàng (RMA)**: entity + vòng đời + bảng chuyển trạng thái **có guard, guard sai NÉM LỖI**.
- ✅ **Hai trục con của phiếu**: `GoodsStatus` (hàng) và `RefundStatus` (tiền) — tách rời, vì *"trả hàng nhưng **chưa** thu được tiền"* (COD) là ca phổ biến ở VN.
- ✅ **Tính số tiền hoàn một phần/toàn bộ** trên **snapshot** của dòng đơn (giá · giảm giá · **thuế**), bảo toàn tổng.
- ✅ **Nhập lại kho** theo **disposition** (nhập lại được / hàng hỏng / trả NCC) — qua **cổng đồng bộ** `ICustomerReturnGateway` (`D-132`, `D-43`), không tự ghi kho.
- ✅ **Hoàn tiền qua cổng** (port của PaymentHub) + **đối soát hoàn tiền chưa rõ kết quả**.
- ✅ **Nhật ký RMA append-only**, khoá phân tán, idempotency ở **mọi** biên vào, mã lỗi, permission, migration, test case.

**Không nằm trong phạm vi:**
- ❌ **State machine 4 trục của đơn** — thuộc `SAL-003`; ở đây chỉ **gọi** `Order.ChuyenKetThuc` (trục 4, `Order.cs:419`).
- ❌ **Huỷ đơn & compensation khi chưa giao** — thuộc `SAL-004`.
- ❌ **Webhook đơn từ sàn** (tạo đơn) — thuộc `SAL-005`; ở đây chỉ **nhận** sự kiện trả hàng của sàn.
- ❌ **Sửa `PaymentTransaction`/`IPaymentProvider`** — module **PaymentHub** sở hữu; ở đây chỉ **gọi qua port** và **ghi nhận phát hiện** (§15.2 F2/F3/F4).
- ❌ **Sửa `StockMovementType` / sổ cái kho** — module **Inventory** sở hữu (`XC-003` D3: *"module sở hữu hằng số của mình"*). Hàng hỏng **không** cần enum mới (`DamagedIn` đã có — `D-132`); Sales chỉ **gọi** cổng, `Inventory` mở rộng hợp đồng additive (§15.2 F6).
- ❌ **Điều chỉnh/thay thế hoá đơn điện tử** — thuộc **`EINV-003`** (được `XC-006` §12 nhắc tới); ở đây chỉ **phát sự kiện** để `EInvoiceHub` xử lý.
- ❌ **Báo cáo doanh thu/lãi gộp sau trả hàng** — thuộc `REP-001`/`REP-002` (**read-model**); `SAL-006` **cấm** query báo cáo trên DB giao dịch (§8.4).
- ❌ **Xuất liệu kế toán** — thuộc `ACC-001`.
- ❌ **Đối soát COD/settlement sàn** — thuộc `REC-002`/`REC-003`/`SHP-003`.

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **ADR-01** | **Phiếu trả là aggregate riêng (`OrderReturn`)**, không nhồi vào `Order`; trạng thái RMA **gọi** `Order.ChuyenKetThuc` (trục 4) thay vì tự ghi | (a) thêm cột vào `Order` · (b) entity riêng + gọi trục 4 · (c) tự ghi `Order.ReturnStatus` | (a)/(c) **phá** bất biến `BR-SAL-003-004` (mỗi chuyển trạng thái phải có **đúng 1** `OrderStatusHistory`, ghi trong **cùng** phương thức domain — `sal-003:101`) và **mất lịch sử**; `SAL-003:987` **đã giả định** `SAL-006` gọi hàm chuyển trục 4 (code: `Order.ChuyenKetThuc`) | 4 bảng đã có (3 từ `Gd1S14_OrderReturn`, `OrdRefunds` từ `W30-2a`); `SAL-003` đã xong (không còn blocker) |
| **ADR-02** | **Hai trục con `GoodsStatus` + `RefundStatus` tách khỏi `Status` của phiếu** | (a) 1 enum `OrderReturnStatus` gộp hết · (b) 3 trục | (a) **không biểu diễn được** ca *"hàng đã về nhưng tiền chưa hoàn"* và *"hoàn tiền trước khi hàng về"* — **đúng bài học** `SAL-003` D1 (ca COD *"đã giao nhưng chưa thu tiền"* không biểu diễn được bằng 1 trục — `sal-003:67`) | Mọi truy vấn/UI phải nói rõ **trục nào**; đóng phiếu phải kiểm **cả hai** trục (§3) |
| **ADR-03** | **Số tiền hoàn tính trên SNAPSHOT của dòng đơn** (giảm giá/thuế là số **của cả dòng**, chia theo `q/Quantity` — công thức ở BR-005), **không** tính lại từ giá/thuế hiện hành | (a) lấy giá hiện tại · (b) snapshot dòng đơn | (a) làm số hoàn **lệch** chứng từ đã phát hành ⇒ phá `XC-006` **BR-002** (*"thay đổi cấu hình **không** làm đổi chứng từ cũ"*, `XC-006:77`) và bất biến hoá đơn `XC-001` **BR-010/011** (`XC-001:64`) | Số hoàn **không đổi** khi giá/thuế suất đổi; cần cột snapshot (đã có `OrderLine.DiscountAmount`/`TaxAmount` ở `Order.cs:135-137`) |
| **ADR-04** | **Hoàn tiền một phần chia theo trọng số dòng bằng `MoneyAllocator`** (phương pháp phần dư lớn nhất), **bảo toàn tổng tuyệt đối** | (a) chia đều rồi làm tròn từng phần · (b) phân bổ phần dư lớn nhất | (a) **mất/thừa 1–2 đồng** ⇒ hoàn tiền không khớp sao kê. `XC-001` **BR-006** **đã ghi đích danh** *"hoàn tiền từng phần"* là ca phải bảo toàn tổng (`XC-001:64`, D7 ở `:45`) | `Money`/`MoneyAllocator` **đã có** (`MoneyAllocator.cs:21`, F5 đóng); RMA dùng `MoneyAllocator` để phân bổ giảm/thuế cấp đơn từ `W30-2b` (F18, §36) |
| **ADR-05** | **So sánh tiền bằng `ToMinorUnits()`**, tuyệt đối **không** `==` trên `decimal` | (a) `refundAmount == paidAmount` · (b) minor units | (a) là **đúng lỗi đã được ghi là bài học** của dự án (`XC-001` **BR-003**/D3 — *"Bài học: EShop so `ActualTotalPrice == OriginalPaymentAmount` ⇒ vỡ ngay với VND/payOS"*, `XC-001:41,64`) | Mọi guard tiền của RMA (trần hoàn, xác định `PartiallyRefunded`/`Refunded`) dùng minor units |
| **ADR-06** | **RMA KHÔNG tự ghi kho** — gọi **cổng đồng bộ** `ICustomerReturnGateway` của `Inventory` **trong cùng UoW** (`D-132`, `D-43` một cửa ghi); `Inventory` ghi `StockLedgerEntry` | (a) Sales ghi thẳng `InventoryItem`/`StockLedgerEntry` · (b) qua cổng đồng bộ · (c) qua sự kiện ETO | (a) **vi phạm** quy ước *"module sở hữu entity của mình"* + `XC-003` D3; (c) tạo **đường ghi sổ thứ hai** — chứng từ mới ⇒ id dòng mới ⇒ unique `(TenantId, ReferenceLineId, MovementType)` không chặn được trùng. Quy ước `.Contracts`: `docs/structure-and-techstack.md:94` | Cổng có hai method: `Restock` và hàng lỗi (`D-132`, từ `W30-2c`); phiếu trả gọi cả hai ở `OrderReturnAppService.NhanHangAsync`. `OrderReturnReceivedEto` **chỉ để thông báo**, `Inventory` **không** ghi sổ từ nó |
| **ADR-07** | **Hoàn tiền gọi qua port `IPaymentRefundPort`** (đặt ở `eCommerce.PaymentHub.Application.Contracts`), **không** để Sales chạm `PaymentTransaction` | (a) Sales đọc/ghi `PayTransactions` · (b) qua port đồng bộ · (c) qua sự kiện | (a) **vi phạm** ranh giới module; (c) **sai** vì hoàn tiền cần **kết quả ngay để quyết định** và `XC-002` ghi rõ *"Nếu có nghiệp vụ cần tức thời ⇒ phải gọi **đồng bộ** trong cùng transaction, **không** dựa vào sự kiện"* (`XC-002:1202`). Port nằm ở project `.Contracts` của PaymentHub: phần hoàn tay có từ `W30-2e`, phần qua cổng từ `W30-2f` (F4) | Sales **chờ** kết quả gọi cổng ⇒ cần timeout + trạng thái `Unknown` (§3.3) |
| **ADR-08** | 🚨 **`Unknown` (timeout) KHÔNG được retry mù** — phải **đối soát (`querydr`) trước** | (a) retry ngay sau timeout · (b) đánh dấu `Unknown` + job đối soát xác nhận rồi mới quyết | (a) có thể **hoàn tiền 2 lần** cho khách (mất tiền thật, không thu hồi được). `VnPayPaymentProvider.cs:161` **đã cảnh báo** *"hoàn tiền là giao dịch KHÔNG đồng bộ — phải gọi `querydr` để xác nhận kết quả"*; cùng bài học `EINV-002` D9 (*"vì sao KHÔNG được retry mù sau timeout"*) | Cần job đối soát + `InboxRecords` chống trùng; phiếu trả **không đóng** khi hoàn tiền còn `Unknown` |
| **ADR-09** | **Idempotency key ổn định, lưu DB** cho **mọi** biên vào và cho **mỗi lần gọi cổng** | (a) `Guid.NewGuid()` mỗi lần gọi · (b) khoá sinh từ dữ liệu nghiệp vụ, lưu lại | (a) **biến mỗi retry thành một giao dịch mới** — đúng lỗi `XC-002` BR-007 cấm (`XC-002:92`, `:786`) | `OrdReturns.IdempotencyKey`, `OrdRefunds.IdempotencyKey` **NOT NULL** + unique index |
| **ADR-10** | **Tiền tố mã lỗi `eCommerce:Return:*`**, **mã lỗi trục 4 vẫn thuộc `SAL-003`** (`eCommerce:Order:*`) | (a) dùng tiếp `eCommerce:Order:0009+` · (b) tiền tố riêng cho miền RMA | (a) trộn **2 miền** (vòng đời đơn vs vòng đời phiếu trả) vào một dải mã ⇒ khó tra cứu và dễ đụng số. `XC-003` F1 **đã dạy**: hai nguồn cho cùng một khái niệm ⇒ **lỗi im lặng** (`XC-003:534`) | Bảng lỗi §6.2 ghi rõ **mã nào của ai**; **cấm** khai trùng. 🔴 **Khái niệm đã có mã `Sales:*` thì DÙNG LẠI, không khai `Return:*` thứ hai**: "trả vượt số đã mua" = `eCommerce:Sales:0011` (`SalesErrorCodes.cs:20`), phiếu/dòng không hợp lệ = `eCommerce:Sales:0010` (`SalesErrorCodes.cs:14`). Số `000n` viết tắt trong tài liệu là **nhãn nghiệp vụ** — tra mã thật ở bảng §6.2 |
| **ADR-11** *(Q14 `Closed — D-135`)* | **Một đơn có tối đa MỘT phiếu đang mở; trả một phần = nhiều đợt nhận trong một phiếu (`S14H`) + phiếu mới chỉ sau khi phiếu trước `Cancelled`**; huỷ phiếu đưa trục 4 về `Open` qua đúng 2 cạnh mới của `SAL-003` (§3.1 #4/#5); hàng rào DB là **cột `ReturnedQuantity` trên dòng đơn + CHECK** | (a) chỉ 1 phiếu/đơn · (b) nhiều phiếu song song · (c) tuần tự: phiếu mới sau khi phiếu trước huỷ | (b) **không chạy được trên máy trạng thái hiện có**: phiếu 2 gọi `ChuyenKetThuc(ReturnRequested)` khi đơn đã `ReturnRequested` ⇒ `tu == den` ⇒ NÉM `Order:0001` (`Order.cs:671`); đơn `ReturnApproved`/`PartiallyReturned` không có cạnh sang `ReturnRequested` (`OrderStateMachine.cs:184-203`). (c) chỉ cần thêm cạnh `ReturnRequested → Open` / `ReturnApproved → Open` ở `SAL-003` — ✅ đã có từ `W30-2a` (F16, §36) | `Rejected`/`Returned` của đơn là hấp thụ: phiếu bị **từ chối** thì đơn **không** trả lại được và **không có phiếu thứ hai** (guard sai ⇒ `Order:0006`, luôn NÉM — `D-135`). `ReturnedQuantity` + CHECK giữ — là câu trả lời cho *"bỏ tầng ứng dụng đi, DB có chặn không?"* (`XC-003` D2, `:45`). **Đã chốt `D-135`:** thêm đúng 2 cạnh `ReturnRequested → Open` và `ReturnApproved → Open` (✅ code ở `W30-2a` — CR-3 của `SAL-003`, xem [sal-003 §3.2](sal-003-state-machine-4-truc.md), đã ký `D-658`; F16), cấm `PartiallyReturned → Open`; `LaHapThu` (`OrderStateMachine.cs:243-245`) không đổi. Phiếu `Rejected`/nhận đủ các dòng của nó ⇒ đơn hấp thụ, **không có lần trả thứ hai** (người đã chốt — Q17, `D-609`) |
| **ADR-12** | **Khoá phân tán: tạo phiếu lấy khoá THEO ĐƠN `sales:return:{tenantId}:{orderId}`** (`OrderReturnService.TaoPhieuAsync`; tiền tố `ecommerce:` do `AbpDistributedLockOptions.KeyPrefix` tự thêm — `eCommerceConsts.cs:827`) — lúc tạo **chưa có** `returnId` nên không thể khoá theo phiếu. Thao tác sau (duyệt/từ chối/huỷ/nhận/đóng/hoàn) khoá theo phiếu `sales:return:{tenantId}:{returnId}` — ✅ đã sửa ở `W30-2b`, xem §36 (`OrderReturnService.KhoaVaLayAsync`; **không** thêm khoá này ở lớp gọi: khoá không vào lại được). **Không** lồng hai khoá **của Sales**; khoá của module khác lấy **bên trong**, thứ tự cố định `sales → inventory \| payments \| loyalty` | (a) chỉ khoá đơn · (b) chỉ khoá phiếu · (c) cả hai lồng, thứ tự cố định `return → order` | Khoá `ecommerce:order:…` của `SAL-003` **không có** trong code Sales (grep `TryAcquireAsync` trong `modules/Sales`: chỉ `SalesUowLockHolder.cs:22` của phiếu trả và `OrderDerivedStatusScanWorker.cs:55`); trục 4 của đơn được bảo vệ bằng `RowVersion` + unique `(…, Axis, VersionAfter)`. Mỗi thao tác một khoá Sales, cộng một thứ tự duy nhất giữa các module ⇒ không có deadlock vòng | Ghi thành BR-016 + test `TC-29` (**không có chỗ nào acquire hai khoá của Sales lồng nhau**). Hàm sinh khoá đưa vào consts của Sales (§8.3) |
| **ADR-13** | **Metric RMA tái dùng metric tiền ở dạng MINOR UNITS**, nhãn chỉ `{channel,result}` | (a) counter `decimal` số tiền · (b) counter `long` minor units · (c) histogram | (a) hệ thống metric **không** hỗ trợ `decimal` cho counter; (b) khớp `XC-001` BR-007 (*"tiền truyền dưới dạng **minor units**"*, `XC-001:64`). **Nhãn `currency` bị loại**: `eCommerceMetricTags.Allowed` (`eCommerceMetrics.cs:212`) **chưa có** `currency` và `XC-001` BR-009 ghi **đa tiền tệ chưa hoạt động** (`XC-001:64`) | Nếu bật đa tiền tệ ⇒ **phải** sửa registry + tài liệu `XC-005` §5.1 **trước** (§8.5, F8) |

> 📌 **Ghi lại 3 phương án BỊ LOẠI để 6 tháng sau không hỏi lại:**
> 1. *"Chỉ 1 enum trạng thái cho phiếu trả"* — loại vì **không** biểu diễn được ca COD/hàng-về-tiền-chưa-về (ADR-02).
> 2. *"Sales tự ghi `PaymentTransaction` để hoàn tiền nhanh"* — loại vì **phá** ranh giới module và tạo **hai nguồn sự thật** cho số tiền đã hoàn (ADR-07).
> 3. *"Retry hoàn tiền tối đa N lần cho tới khi thành công"* — loại vì **rủi ro hoàn 2 lần**; thay bằng `Unknown` + đối soát (ADR-08).

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `SAL-006` |
| **Use Case Name** | Nhận trả hàng, nhập lại kho và hoàn tiền **đúng số, đúng một lần** |
| **Description** | *"Là hệ thống bán hàng đa kênh, tôi muốn khách trả hàng thì hàng về kho **có sổ sách**, tiền hoàn khách **đúng số và không hoàn hai lần**, còn chứng từ (hoá đơn/điểm thưởng/báo cáo) **điều chỉnh được** — để không mất hàng, không mất tiền và giải trình được với kế toán."* |
| **Actor(s)** | **Khách hàng** (yêu cầu trả) · **Nhân viên CSKH** (tạo/duyệt yêu cầu) · **Nhân viên kho** (xác nhận hàng về + disposition) · **Kế toán** (hoàn tiền, hoàn tiền tay, đối soát) · **Webhook sàn/vận đơn** (`SAL-005`/`SHP-002`) · **Job hệ thống** (đối soát hoàn tiền, hết hạn phiếu) |
| **Priority** | **Must have** |
| **Trigger** | (a) CSKH nhập yêu cầu đổi/trả thay khách (storefront **không** làm lại — `D-06`/`D-70`); (b) sàn báo yêu cầu trả (`SAL-005`); (c) `ShipmentReturnedEto` từ `SHP-002` (hàng hoàn về, **đã đối soát**) — chỉ đưa **đơn** tới `ReturnConfirmed`, **không** tạo phiếu trả (A2, `D-651`); (d) kế toán bấm hoàn tiền; (e) job đối soát hoàn tiền `Unknown`/hết hạn phiếu |
| **Pre-Condition(s)** | • **Tenant hiện tại** (`TenantId` từ `ICurrentTenant`) — mọi bảng của feature đều `IMultiTenant` (`XC-004` BR-009).<br>• **Kênh bán** (`ChannelCode`) — **bắt buộc lấy từ `Order.ChannelCode`** (`Order.cs:17-18`); RMA **không** nhận `ChannelCode` từ client (chống giả mạo đối soát).<br>• Đơn **tồn tại**, **chưa** ở trạng thái hấp thụ của trục 4, **không có phiếu đang mở** (trục 4 = `Open` — ADR-11, `D-135`), và **đã giao** (`FulfillmentStatus = Delivered`). Hàng hoàn do giao thất bại **không** đi qua phiếu trả (A2). *Hiện trạng:* guard "đã giao" và cửa sổ đổi trả (F19) đã sửa ở `W30-2b`, xem §36 (`OrderReturnService.KiemCuaSoDoiTraAsync`).<br>• Trong **cửa sổ đổi trả** (`eCommerce.Orders.ReturnWindowDays`, đề xuất mặc định `7` theo `SAL-003:774`).<br>• Nếu là webhook/sự kiện: **đã qua** `IIdempotencyGuard` (`XC-002` BR-004) — ✅ nền có code (`IdempotencyGuard.cs:27`); phiếu trả hiện chống trùng bằng unique `(TenantId, IdempotencyKey)`; so `PayloadHash` đã sửa ở `W30-2b`, xem §36 (cùng khoá khác nội dung ⇒ `Messaging:0001`); nối guard vẫn là kế hoạch (§15.2 F7).<br>• `SAL-003` đã xong — ✅ `Order.ChuyenKetThuc` (`Order.cs:419`) là hàm chuyển trục 4; trục 4 `ReturnStatus` (`Enums.cs:435`).<br>• Để **hoàn tiền qua cổng**: `PaymentStatus ∈ {Paid, PartiallyRefunded}` **và** có `PaymentTransaction` gốc. Có code từ `W30-2f`, route từ `W30-2g` (§36). Đường này **tắt mặc định** (`Returns.GatewayRefundEnabled = false`) — chờ người ký G2 (AQ4). |
| **Post-Condition(s)** | • **Đúng một** phiếu trả mới (hoặc bản ghi trùng được nhận diện là trùng, **không** side effect).<br>• Mọi chuyển trạng thái phiếu ⇒ **đúng một** bản ghi `OrdReturnHistory` (append-only) trong **cùng** transaction.<br>• Chuyển trạng thái **trục 4** của đơn ⇒ **đúng một** `OrdStatusHistory` + `OrderStatusChangedEto` (**qua** `Order.ChuyenKetThuc`, không tự ghi).<br>• Hàng đã nhận ⇒ **đúng một** bút toán **mỗi `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)`**; mỗi dòng phiếu trả nhận `> 0` thuộc đúng một dòng chứng từ của nhánh mình (`D-139` (3)): `CustomerReturn` cho **mọi** dòng chứng từ, **thêm** `DamagedIn` cho dòng chứng từ nhánh hàng lỗi `-L` (hai bút toán ghi nguyên tử — `D-132`; chống trùng bằng khoá nghiệp vụ ở **phía Inventory**).<br>• Tiền hoàn: `Σ hoàn ≤ Σ RefundAmount` của phiếu, **và** `≤ số đã thu` khi đơn có giao dịch đã thu (so **minor units**; BR-009); trạng thái trục tài chính của đơn đi tới `PartiallyRefunded`/`Refunded` **chỉ** khi cổng xác nhận **hoặc** kế toán ghi nhận hoàn tay có chứng từ.<br>• **Không** dòng nào của `OrdReturnHistory` bị sửa/xoá.<br>• Mọi chuyển dịch sai ⇒ **không** thay đổi DB (rollback) + **exception có mã**. |
| **Basic Flow** | 1. `ReturnAppService` mở **Unit of Work**; `[Authorize]` cấp class + permission cụ thể.<br>2. **Idempotency** *(kế hoạch — code dùng unique key + khoá theo đơn, F7)*: gọi `IIdempotencyGuard.AcquireAsync(key = Return:Request:{tenantId}:{orderId}:{idempotencyKey})` **trước mọi side effect**; lấy khoá `sales:return:{tenantId}:{orderId}` (ADR-12).<br>3. Nạp `Order` **kèm dòng**; kiểm: đơn đã giao, trong cửa sổ đổi trả (F19), đơn **không** có phiếu đang mở, `Σ (quantity yêu cầu) ≤ (Quantity − ReturnedQuantity)` **từng dòng**.<br>4. Sinh `ReturnNumber`; tạo `OrderReturn` (`Status = Requested`) + các `OrderReturnLine` (snapshot giá/giảm giá/thuế/`Quantity` dòng đơn/`ReturnedQuantity` trước khi giữ chỗ → `RefundAmount` theo BR-005); **tăng `OrderLine.ReturnedQuantity`** (hàng rào DB — ADR-11).<br>5. Ghi `OrdReturnHistory` (`SystemJob`→`Requested` là bản ghi **đầu tiên**, `FromStatus = None`).<br>6. Gọi `Order.ChuyenKetThuc(ReturnStatus.ReturnRequested, actorType = Customer/Staff/MarketplaceWebhook, reasonCode)` (`OrderReturnService.TaoTrongUowAsync`; cạnh `Open → ReturnRequested`).<br>7. Phát `OrderReturnRequestedEto` (**outbox, cùng UoW**) — `XC-002` BR-001.<br>8. Nếu người duyệt bấm **Duyệt**: `Requested → Approved` (permission `eCommerce.Orders.Return.Approve`) ⇒ `Order.ChuyenKetThuc(ReturnApproved)` + phát `OrderReturnApprovedEto`.<br>9. Khi hàng về: nhân viên kho `ConfirmReceiptAsync` (permission `.Receive`; ✅ cả bước này có code từ `W30-2c`, xem §36) ⇒ ghi **disposition từng dòng**, `GoodsStatus` đi `Awaiting → Received`/`PartiallyReceived`; **gọi cổng đồng bộ `ICustomerReturnGateway` của `Inventory` trong cùng UoW** (`D-132`, `D-43`) — **không** qua ETO. **Đơn đổi trục 4 ở bước này**, cùng UoW: nhận một phần ⇒ `PartiallyReturned`, nhận đủ ⇒ `Returned` (`S14H`, §35.3; TC-41), không chờ hoàn tiền hay đóng phiếu. **Nhận nhiều đợt** (`D-137`): `ReceivedQuantity` gửi lên là **luỹ kế** (giá trị sau đợt này, giảm ⇒ NÉM `eCommerce:Sales:0010` + `lyDo` — `D-140`); `receiptRevision` **bắt buộc**, đúng `LastReceiptRevision + 1` (null ⇒ 1); app chỉ gửi cổng các dòng `delta > 0` với **số lượng = delta** (`ReceivedQuantity` mới − cũ); đợt mà mọi `delta = 0` ⇒ NÉM; `Disposition` cố định từ đợt đầu có `n > 0` (đổi ⇒ NÉM); cùng `receiptRevision` gọi lại với **cùng** số luỹ kế ⇒ trả DTO hiện tại, 0 ghi (dòng vắng mặt hoặc `0` + `Unset` = "không có trong đợt", vẫn khớp — §5.1); **khác** số luỹ kế ⇒ NÉM; `rev` lùi hoặc nhảy ⇒ NÉM. Dòng `Restock` ⇒ chỉ `CustomerReturn` (`Available` tăng). **Nhánh hàng lỗi** (dòng `Damaged`/`ReturnToSupplier`, `ReceivedQuantity > 0`, `D-132`): `Inventory` ghi `CustomerReturn` (`OnHand` ↑) **và** `DamagedIn` (`Damaged` ↑) cho cùng SKU/kho/số lượng trong **một** lần ghi sổ + **một** UoW qua cổng của `Inventory` — một bút toán thất bại ⇒ cả hai rollback + **NÉM**; `Available` **không đổi**. **Chứng từ kho của một đợt (`D-139`, thay `D-137` (4)):** một đợt = **một chứng từ mỗi nhánh (tối đa hai)**, mỗi chứng từ **một** lần `GhiSoAsync`, không bao giờ tạo chứng từ rỗng: nhánh `Restock` (có dòng `delta > 0`) ⇒ chứng từ `TH-{ReturnNumber}-{receiptRevision}` qua `NhapHangKhachTraAsync` có sẵn (**không đổi hợp đồng**); nhánh hàng lỗi (`Damaged`/`ReturnToSupplier`, `delta > 0`) ⇒ chứng từ `TH-{ReturnNumber}-{receiptRevision}-L` qua method additive của `D-132` (khoá idempotent riêng — mỗi số chỉ thuộc một nhánh nên không lời gọi hợp lệ nào bị nuốt); số dài > 64 ⇒ NÉM, không cắt. Trong **mỗi** chứng từ app **gộp** delta các dòng phiếu trả cùng SKU cùng nhánh thành một dòng chứng từ (Σ delta; unique `(TenantId, StockDocumentId, Sku)` — `InventoryDbContextModelCreatingExtensions.cs:166-168`), mọi dòng phiếu trả của nhóm gắn cùng chứng từ. Thứ tự cố định: `Restock` trước, `-L` sau. Hai lời gọi cổng + `GanChungTuKho` + guard riêng + ghi `LastReceiptRevision` nằm trong **cùng** UoW transactional của `NhanHangAsync` (**cấm** `requiresNew`/`isTransactional: false` ở cổng và ở app service này): lời gọi sau NÉM ⇒ cả đợt rollback (chứng từ trước, bút toán, `ReceivedQuantity`, `LastReceiptRevision`) và NÉM ra ngoài.<br>10. Khi hoàn tiền: kế toán hoàn tay có chứng từ (A5) trong một UoW, **hoặc** hoàn qua cổng (tắt mặc định — chờ người ký G2 (AQ4)): UoW 1 ghi `OrdRefunds` + `RefundStatus Pending → Processing` rồi commit ⇒ gọi port **ngoài** transaction, đúng một lần ⇒ UoW 2 ghi `Succeeded`/`Failed`/`Unknown` (§12). Hoàn xong mà tổng còn thiếu ⇒ `RefundStatus` về `Pending` (§3.3 #9). Mỗi lần hoàn `Succeeded` ⇒ `RefundIssuedEto`.<br>11. Guard **đóng phiếu** (quyền `.Return.Approve`): `GoodsStatus ∈ {Received, Waived}` **và** `RefundStatus ∈ {Succeeded, NotRequired}` ⇒ phiếu `Closed` (đơn đã `Returned` từ bước 9, bước này **không** đổi trục 4); nếu đơn có khách **và** `CustomerLedgerPostedAtUtc ≠ null` ⇒ gọi `ILoyaltyEarnGateway` method `B2` cùng UoW (BR-023, `D-133`, `D-490`); phát `OrderReturnedEto`.<br>12. Commit; nhả khoá; ghi metric `sales_return_requested_total{channel,result}` và `sales_refunded_minor_units_total{channel,result}`. |
| **Alternative Flow** | **A1: Sàn báo yêu cầu trả** — đi qua `IIdempotencyGuard` **trước**; `ActorType = MarketplaceWebhook`; `ReasonCode` = mã lý do của sàn; **không** tin thứ tự ⇒ dùng `AggregateVersion`.<br>**A2: `ShipmentReturnedEto` (hàng hoàn do giao thất bại)** (`D-651`, chờ người ký G2) — **chỉ** chấp nhận khi `StatusSource ∈ {Reconciliation, Manual}` và có `ConfirmedAtUtc`; nếu thiếu ⇒ **từ chối + log + metric** (**kế thừa** `SHP-002` D1/BR-004). Handler đưa **đơn** tới `ReturnConfirmed`; **không** tạo phiếu trả, **không** nhập kho, **không** đụng tiền. Nhân viên đếm hàng rồi tự chuyển `ReturnConfirmed → Returned`, bước đó mới sinh chứng từ `HOAN-{Number}` (`D-39`). Đường đi và nhánh DLQ: §7.2.<br>**A3: Trả một phần (một số dòng / một phần số lượng)** — một phiếu chỉ gồm các dòng/số lượng khách trả; `ReturnedQuantity` tăng theo phần trả; tiền hoàn mỗi dòng theo BR-005 (giảm giá/thuế của cả dòng chia theo `q/Quantity`); số tiền cấp phiếu cần chia xuống dòng thì dùng `MoneyAllocator` (ADR-04). Tạo **thêm** phiếu khi đơn khác `Open` (phiếu trước còn mở/đã duyệt/đã nhận một phần) **không hỗ trợ** (ADR-11, `D-135`) ⇒ NÉM `Order:0001` (`ReturnRequested`/`ReturnApproved`/`PartiallyReturned`) hoặc `Order:0006` (`ReturnRejected`/`Returned`), hoặc `eCommerce:Sales:0010` + `lyDo` (đơn `Cancelled` — code chặn trước `ChuyenKetThuc`, `OrderReturnService.TaoTrongUowAsync`, `D-140`), 0 phiếu mới; phiếu trước **huỷ** (chưa nhập kho) ⇒ đơn về `Open` ⇒ tạo phiếu mới được; trả nhiều lần = nhiều đợt nhận trong **một** phiếu (§3.2).<br>**A4: Hoàn tiền **trước** khi hàng về** — **chỉ** khi người duyệt có quyền `.Approve` **và** đặt `GoodsStatus = Waived` + `ReasonCode` bắt buộc; `RefundStatus` chạy bình thường; **cấm** `Waived` cho đơn từ sàn (sàn yêu cầu hàng hoàn về). **Không mở ở WP-30** (0 endpoint, 0 nút) — chờ Q2; chờ người ký G2 (AQ8).<br>**A5: Hoàn tiền tay (chuyển khoản)** — `OrdRefunds.Method = Manual`, chỉ khi hàng đã nhận đủ (§3.3 #2), **bắt buộc** `EvidenceReference` (mã uỷ nhiệm chi/biên nhận) + `AttemptNo` đúng `last + 1` + permission riêng; ghi audit. Đơn **chưa ghi nhận đã thu** (thường là COD): kế toán ghi khoản đã hoàn kèm chứng từ, hoặc "chốt tiền hoàn" kèm lý do (§3.3 #11) — chờ người ký G2 (AQ3). ✅ Có code từ `W30-2e`, xem §36; đỏ khi vi phạm: TC-33, TC-43.<br>**A6: Yêu cầu trùng (cùng `IdempotencyKey` + cùng `PayloadHash`)** — **thành công idempotent**: trả lại **chính** phiếu cũ (`200` + `AlreadyExists = true`), **không** ghi thêm; metric `duplicate`.<br>**A7: Đường trả hàng cũ** (`DonHangAppService.TraHangAsync`, `modules/Sales/eCommerce.Sales.Application/DonHangAppService.cs`) — đã ký `D-658` (AQ10, `D-653`), code ở `W30-2b`: đơn **đã `Returned`** gọi lại ⇒ trả trạng thái hiện tại, 0 ghi, như code hôm nay (xét **trước** hai nhánh sau); đơn **đã giao** ⇒ NÉM `eCommerce:Order:0010`, trả hàng bằng phiếu trả; đơn **chưa giao** ⇒ chỉ trả **hết** bằng đường cũ, trả một phần ⇒ NÉM `Order:0010`. Phần chặn này chỉ phát hành cùng nút tạo phiếu của `W30-3` (TC-48). |
| **Exception Flow** | **Quy ước mã (ADR-10, `D-140`):** `eCommerce:Return:000n` dưới đây là **nhãn nghiệp vụ**; mã đã có trong code (`Sales:0010`/`0011`) được **dùng lại**, không khai thêm — bảng §6.2. Nhãn `0001`/`0006`/`0011` = mã thật `eCommerce:Sales:0010` + `lyDo` (`lyDo` là dữ liệu chẩn đoán, không phải hợp đồng).<br>**E1:** chuyển trạng thái phiếu không có trong bảng §3 ⇒ nhãn `0001` = `eCommerce:Sales:0010` + `lyDo` (guard đầu các hàm `Duyet`, `TuChoi`, `Huy`, `NhanHang`, `Dong`, `GhiNhanHoanTien` của `OrderReturn`).<br>**E2:** `UPDATE … WHERE` ảnh hưởng **0 dòng** (BR-022) ⇒ `eCommerce:Return:0002` (**không** coi là thành công).<br>**E3:** số lượng trả vượt số đã bán ⇒ nhãn `0003` = mã thật `eCommerce:Sales:0011` (và DB **cũng** chặn — ADR-11).<br>**E4:** thiếu `ReasonCode`/actor/chứng từ bắt buộc ⇒ nhãn `0004` (code hiện dùng `eCommerce:Sales:0010` + `lyDo`).<br>**E5:** ngoài cửa sổ đổi trả **hoặc** đơn chưa giao ⇒ `eCommerce:Return:0005`.<br>**E6:** phiếu ở trạng thái **hấp thụ** mà cố chuyển tiếp ⇒ nhãn `0006` = `eCommerce:Sales:0010` + `lyDo` (cùng các guard ở E1).<br>**E7:** số tiền hoàn vượt số đã thu (so **minor units**) ⇒ `eCommerce:Return:0007`.<br>**E8:** chưa thu được tiền (`PaymentStatus = Unpaid`) mà cố hoàn **qua cổng** ⇒ `eCommerce:Return:0008`. Điều kiện "đã thu tiền" **chỉ** áp cho hoàn qua cổng; đơn COD chưa đối soát khởi đầu `RefundStatus = Pending` và đi đường A5 — chờ người ký G2 (AQ3).<br>**E9:** cổng hoàn tiền lỗi/timeout, hoặc từ chối mà không kèm mã phản hồi ⇒ **commit** `RefundStatus = Unknown` rồi mới NÉM `eCommerce:Return:0009` + **job đối soát**; không ghi được kết quả ⇒ giữ `Processing`, cũng NÉM `0009` (`D-670`); **cấm** retry mù (ADR-08).<br>**E10:** phiếu đã đủ `MaxRefundAttempts` lần `Failed` **qua cổng** mà lại hoàn **qua cổng** ⇒ `eCommerce:Return:0010`, 0 ghi, 0 lời gọi cổng, log `Warning` (`D-672`); hoàn tay vẫn được, trừ khi giao dịch còn lần hoàn chưa rõ (`Payment:0011`, `D-657`).<br>**E11:** nhãn `0011` = `eCommerce:Sales:0010` + `lyDo`: **đóng** phiếu khi hàng chưa `Received`/`Waived`, **bất kể** `RequireGoodsReceipt`; **hoàn tiền** khi hàng chưa nhận đủ mà `RequireGoodsReceipt = true`; phiếu `NotReturned` ⇒ cấm cả hai, bất kể cờ (`D-656`). *Hiện trạng:* phần **đóng** đã chặn đủ từ `W30-2d`, kể cả `NotReturned` (`OrderReturn.Dong`); phần **hoàn tiền** chặn đủ từ `W30-2e` (tay) và `W30-2f` (qua cổng), cùng hàm `OrderReturn.KiemHangTruocKhiHoan`.<br>**E12:** đóng phiếu khi `RefundStatus ∉ {Succeeded, NotRequired}` ⇒ `eCommerce:Return:0012`.<br>**E13:** hoàn tiền tay thiếu chứng từ ⇒ `eCommerce:Return:0013`.<br>**E14:** `Disposition` không hợp lệ cho dòng ⇒ nhãn `0014` (code hiện dùng `eCommerce:Sales:0010`).<br>**E15** *(F7 phần `PayloadHash` — đã sửa ở `W30-2b`, xem §36)*: cùng `IdempotencyKey` nhưng **`PayloadHash` khác** ⇒ `BusinessException` **`eCommerce:Messaging:0001`** (`PayloadConflict`, `MessagingErrorCodes.cs:14`; `0002` là "đang xử lý"; **dùng lại** mã của `XC-002` BR-006 — **cấm** định nghĩa mã thứ hai cho cùng khái niệm, bài học `XC-003` F1). Đỏ khi vi phạm: TC-10.<br>**E16:** trục 4 chuyển sai ⇒ mã của **`SAL-003`** (`eCommerce:Order:0001/0002/0004/0006`) — RMA **không** tự dịch lại.<br>**E17:** hoàn qua cổng khi `Returns.GatewayRefundEnabled = false` ⇒ `eCommerce:Return:0015`, 0 ghi, 0 lời gọi cổng — chờ người ký G2 (AQ4).<br>**E18:** cổng **từ chối rõ**, có mã phản hồi ⇒ **commit** `Failed` + `FailureCode` rồi mới NÉM `eCommerce:Return:0016`; tiền chưa ra, được hoàn lại (`D-670`). |
| **Business Rules** | • **BR-SAL-006-001**: Mọi chuyển trạng thái phiếu trả **CHỈ** qua phương thức domain có guard; **cấm** setter công khai trên `Status`/`GoodsStatus`/`RefundStatus`; guard sai ⇒ **NÉM LỖI có mã** (`eCommerce:Return:*`).<br>• **BR-SAL-006-002**: **Cấm** RMA tự ghi `Order.Status`/`Order.ReturnStatus`/`Order.PaymentStatus`; **bắt buộc** gọi `Order.ChuyenKetThuc` (`Order.cs:419` — hàm chuyển trục 4 của `SAL-003`; giữ bất biến `BR-SAL-003-004/008`). Đỏ khi vi phạm: TC-27.<br>• **BR-SAL-006-003**: **Mọi** biên vào (API tạo/duyệt/nhận hàng/hoàn tiền, webhook sàn, `ShipmentReturnedEto`, job) **phải** idempotent qua `IIdempotencyGuard` + unique index ở DB; khoá **ổn định** qua các lần retry; **cấm** `Guid.NewGuid()` mỗi lần gọi.<br>• **BR-SAL-006-004**: `Σ Quantity` trả của một dòng đơn **không** vượt `OrderLine.Quantity`; bất biến này **phải** có hàng rào DB: `CHECK (ReturnedQuantity >= 0 AND ReturnedQuantity <= Quantity)`.<br>• **BR-SAL-006-005**: Số tiền hoàn **tính trên snapshot** của dòng đơn (giá · giảm giá · **thuế đã chốt**); **cấm** tính lại theo giá/thuế suất hiện hành (`XC-006` BR-002). **Công thức** (`DiscountAmountSnapshot`/`TaxAmountSnapshot` là số **của cả dòng**, tính cho toàn bộ `Quantity` — `Order.cs:840`): với `q` trả, `Quantity` dòng đơn, `r0` = `ReturnedQuantity` **trước** khi giữ chỗ, `P(x, k) = Làm tròn(x × k / Quantity)` (`RoundingPolicy` của `XC-001`) ⇒ `Deff = DiscountAmountSnapshot + Dc`, `Teff = TaxAmountSnapshot + Tc` (`Dc`/`Tc` = phần `DiscountTotal`/`TaxTotal` **cấp đơn** phân bổ cho dòng — đoạn **Phân bổ cấp đơn** dưới, `D-138`); `TienHang = UnitPriceSnapshot × q − (P(Deff, r0 + q) − P(Deff, r0))`; `Thue = P(Teff, r0 + q) − P(Teff, r0)`; **`RefundAmount = TienHang + Thue`** (thuế cộng vào vì `LineTotal` cộng thuế — `D-136`, Q15 đã chốt); `TaxRefundedAmount` = Σ `Thue` các dòng (số đã tính, không tính lại); `tienHangTra` của BR-023 = Σ `TienHang` (**không** gồm thuế; đã trừ giảm cấp đơn — `D-138`). Tính luỹ kế nên tổng các lần trả của một dòng = `UnitPrice × Quantity − Deff + Teff` đúng từng đồng (= `LineTotal` snapshot khi `Dc = Tc = 0` — `Order.cs:840`). **`r0 > 0` không xảy ra ở luồng thật**: không có lần trả thứ hai (Q17 đã đóng — `D-609`); dưới `D-135`, mỗi phiếu tạo thành công luôn có `r0 = 0` (huỷ/từ chối nhả `ReturnedQuantity` — `OrderReturnService.TraLaiDaGiuAsync`, gọi từ `HuyAsync` và `TuChoiAsync`; phiếu thứ hai khi phiếu trước chưa huỷ thì NÉM), nên công thức luỹ kế là hàm thuần (TC-40) chứ không phải luồng nghiệp vụ hôm nay. **Phân bổ cấp đơn (`D-138`, Q18 đã chốt — có code từ `W30-2b`, `ReturnRefundCalculator.PhanBo`):** `DiscountTotal`/`TaxTotal` cấp đơn phân bổ xuống **mọi** dòng đơn (không chỉ dòng đang trả) bằng hàm thuần ở Domain `Sales`: dòng sắp theo `OrderLine.Id` tăng dần, trọng số `w_i = LineTotal_i` (`Order.cs:840`), `MoneyAllocator.PhanBo(DiscountTotal, w)` và `PhanBo(TaxTotal, w)` (`MoneyAllocator.cs:31`, phần dư lớn nhất) ⇒ `Dc_i`, `Tc_i`; `Σ Dc = DiscountTotal`, `Σ Tc = TaxTotal` tuyệt đối (`XC-001` BR-006). Tổng cấp đơn `= 0` ⇒ `Dc`/`Tc = 0`, **không** gọi allocator (đơn tặng 0 đồng không NÉM vô cớ); tổng `≠ 0` mà `Σ w ≤ 0` hoặc có `w < 0` ⇒ allocator NÉM `InvalidAllocationRatio` (`MoneyAllocator.cs:41-53`), không đoán; danh sách dòng rỗng mà tổng `≠ 0` ⇒ hàm gọi NÉM (allocator trả `[]` im lặng — `:36-39`). `Dc_i`/`Tc_i` (của **cả dòng đơn**) lưu ở `OrderDiscountAllocatedSnapshot`/`OrderTaxAllocatedSnapshot` của dòng trả (§5.1); `DiscountAmountSnapshot`/`TaxAmountSnapshot` giữ nghĩa copy `OrderLine` (TC-23 không đổi). **Hàng rào luỹ kế** (chốt chặn của hàm thuần; ở luồng thật `r0 = 0` — `D-135`, `D-609`): dòng đơn đã có dòng trả trước (`r0 > 0`) mang snapshot phân bổ **khác** số vừa tính (tổng đơn đổi sau lần trả đầu) ⇒ NÉM, 0 phiếu mới — khuôn luỹ kế không còn khớp từng đồng. Trả hết đơn ⇒ `Σ RefundAmount = GrandTotal − ShippingTotal` từng đồng; trần BR-009 là chốt chặn **thêm**, không thay phép phân bổ. Phí vận chuyển = Q3. Hiện trạng (đo 21/11/2026): checkout dồn toàn bộ thuế/giảm vào cấp đơn (`DonHangAppService.cs:101-107`), `MarketplaceOrderFactory.cs:106-114` không gán `OrderLine.TaxAmount ≠ 0` ⇒ hôm nay `Thue` đến hoàn toàn từ `Tc`. Nợ ngoài phạm vi, có chủ: §15.3 #10. Ví dụ (các phép "trả 1/1/1", "trả 1 rồi 2" là gọi hàm thuần `(r0, q)` tuần tự — không phải luồng thật, `D-609`): 3 × 100.000, giảm cả dòng 30.000, thuế cả dòng 24.000 ⇒ trả 1: `TienHang = 90.000`, `Thue = 8.000`, **`RefundAmount = 98.000`**, `tienHangTra = 90.000`; trả 1/1/1: `Σ RefundAmount = 294.000 = LineTotal`, `Σ Thue = 24.000`; không thuế: trả 1: `100.000 − 10.000 = 90.000`; trả 3: `270.000`; trả 1 rồi 2: `90.000 + 180.000`; đơn checkout 2 dòng `LineTotal` 200.000/100.000, `DiscountTotal = 10.000`, `TaxTotal = 29.000`, thuế/giảm dòng = 0: `Dc = 6.667/3.333`, `Tc = 19.333/9.667`, trả hết trong một phiếu ⇒ `Σ RefundAmount = 319.000 = GrandTotal − ShippingTotal`, `TaxRefundedAmount = 29.000`, `Σ tienHangTra = 290.000 = Subtotal − DiscountTotal`. Công thức cũ `(UnitPrice − Discount) × q` cho 70.000/210.000 là **sai** (F18) — đã sửa ở `W30-2b`, xem §36. Đỏ khi vi phạm: TC-40.<br>• **BR-SAL-006-006**: Số tiền hoàn cấp **phiếu** chia xuống dòng (vd hoàn tay một tổng) phân bổ bằng `MoneyAllocator` theo trọng số giá trị dòng; bất biến `Σ phần == tổng hoàn` (tuyệt đối, `XC-001` BR-006). Đỏ khi vi phạm: TC-15.<br>• **BR-SAL-006-007**: **Cấm** so sánh tiền bằng `==`; mọi guard tiền **phải** dùng `ToMinorUnits()` (`XC-001` BR-003).<br>• **BR-SAL-006-008**: Tiền là `decimal` (+ `Money`); **cấm** `double`/`float` ở entity/DTO/ETO/metric (`XC-001` BR-008).<br>• **BR-SAL-006-009**: Tổng tiền hoàn của một đơn **không** vượt **số tiền đã thu thực tế** và **không** vượt `Σ RefundAmount` của phiếu; mọi lần hoàn phải để lại **bản ghi `OrdRefunds`** (append-only) làm chứng từ. Đơn **không có** giao dịch đã thu trong `PaymentHub` (thường là COD): hoàn tay chỉ còn trần phiếu + chứng từ, trục tài chính của đơn **không** đổi, log `Warning` — chờ người ký G2 (AQ3), TC-50. ✅ Hoàn tay có đủ hai trần và ghi `OrdRefunds` từ `W30-2e`, xem §36; đỏ khi vi phạm: TC-13, TC-43.<br>• **BR-SAL-006-010**: 🚨 **Cấm retry mù** khi kết quả hoàn tiền **không rõ** (`Unknown`); **bắt buộc** đối soát (`querydr`) xác nhận **trước** khi quyết định. Chỉ được tạo **lần hoàn mới** (`AttemptNo + 1`) khi lần trước đã kết luận: `Failed`, **hoặc** `Succeeded` mà tổng đã hoàn còn thiếu (§3.3 #9, TC-16). Các luật sau theo `D-657`, người ký cùng G2. **Qua cổng** còn đòi số lần `Failed` **qua cổng** của phiếu `< MaxRefundAttempts`, đủ ⇒ `eCommerce:Return:0010` (TC-19). **Hoàn tay** không bị trần số lần, vẫn chịu BR-009 và chứng từ. Lần trước còn `Processing`/`Unknown` ⇒ **cấm** hoàn qua cổng, hoàn tay và chốt tiền hoàn: NÉM `eCommerce:Sales:0010` + `lyDo`, 0 ghi (TC-17, TC-50 (iii)). Giao dịch gốc còn dòng `PayRefunds` `ChoXacNhan`/`KhongXacDinh` (kể cả dòng không thuộc phiếu) ⇒ hoàn tay lẫn qua cổng NÉM `eCommerce:Payment:0011`, 0 dòng `OrdRefunds` (TC-56); hệ thống chưa có lối ra cho dòng đó (§12, AQ12). DB tự chặn lần hoàn thứ hai khi còn lần đang chạy/chưa rõ (`IX_OrdRefunds_TenantId_ReturnId_Open`, §5.1; TC-53).<br>• **BR-SAL-006-011**: Hàng **chỉ** làm tăng `Available` (`OnHand − Reserved − Transferring − Holding − Damaged`, `D-27`) khi `Disposition = Restock`; hàng hỏng/trả NCC ⇒ **không** làm tăng `Available`; **cấm** nhập kho bán được cho hàng kém chất lượng. Dòng `Damaged`/`ReturnToSupplier` nhận `> 0` ⇒ ghi **cặp** `CustomerReturn` (`OnHand += q`) + `DamagedIn` (`Damaged += q`) **nguyên tử** qua cổng của `Inventory` (`D-132`, `Q11` đã chốt): `Available` không đổi; một bút toán thất bại ⇒ cả hai rollback + **NÉM** (cấm "`CustomerReturn` đã ghi, `DamagedIn` chưa"). Đỏ khi vi phạm: TC-34. ✅ Có code từ `W30-2c`, xem §36 (`CustomerReturnGateway.NhapHangLoiKhachTraAsync`).<br>• **BR-SAL-006-012**: **Đúng một** bút toán **mỗi `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)`**; mỗi dòng phiếu trả nhận `> 0` thuộc đúng một dòng chứng từ của nhánh mình (`D-139` (3)): `CustomerReturn` cho mọi dòng chứng từ, thêm `DamagedIn` cho dòng chứng từ nhánh hàng lỗi `-L` (`D-132`). Mỗi đợt nhận có **tối đa hai** chứng từ kho — nhánh `Restock`: `TH-{ReturnNumber}-{receiptRevision}`; nhánh hàng lỗi: `TH-{ReturnNumber}-{receiptRevision}-L` — mỗi chứng từ một lần `GhiSoAsync`, cùng một UoW, thứ tự `Restock` trước `-L` sau, đợt chỉ một nhánh thì chỉ một chứng từ (`D-139`, thay `D-137` (4)); chỉ nhập **phần tăng thêm** (`delta`); dòng phiếu trả cùng SKU cùng nhánh gộp thành một dòng chứng từ (Σ delta — unique `(TenantId, StockDocumentId, Sku)`), nên trong các chứng từ của phiếu này (`TH-{ReturnNumber}` của phiếu trước `D-137` và `TH-{ReturnNumber}-*`), Σ số lượng bút toán `CustomerReturn` của một SKU = Σ `ReceivedQuantity` luỹ kế của các dòng phiếu trả SKU đó (`D-137`, Q16 đã chốt). Trong một đợt **không** có hai lời gọi cổng cùng số chứng từ (đỏ khi vi phạm: TC-45 (vi)). `receiptRevision` **bắt buộc**, đúng `LastReceiptRevision + 1` (cột nullable `OrdReturns.LastReceiptRevision` + `RowVersion` phiếu, §5.1); phát lại cùng `rev` + cùng số luỹ kế ⇒ 0 ghi, khác số luỹ kế ⇒ NÉM; `ReceivedQuantity` giảm ⇒ NÉM `eCommerce:Sales:0010` + `lyDo` (`D-140`); `Disposition` cố định từ đợt đầu có `n > 0`. Hàng rào phía Inventory: unique `(TenantId, ReferenceLineId, MovementType)` (`InventoryDbContextModelCreatingExtensions.cs:240`, cho phép đúng 2 bút toán khác loại trên một dòng chứng từ) + unique `(TenantId, Number)` (`:110`) + idempotent theo số chứng từ ở cổng; gọi lại cùng `receiptRevision` ⇒ **không** thêm bút toán (TC-20, TC-34 (v), TC-45 (iv)); lời gọi cổng thứ hai NÉM ⇒ cả đợt rollback (TC-45 (iii)); nhận đợt 2 ⇒ `OnHand` tăng đúng phần tăng thêm (TC-41; F17 đã sửa ở `W30-2c`, xem §36); bút toán chỉ được **thêm**, **cấm** sửa/xoá (kế thừa `StockLedger.cs:80-83`).<br>• **BR-SAL-006-013**: `OrdReturnHistory` là **APPEND-ONLY**: **cấm** UPDATE/DELETE ở tầng ứng dụng; sửa sai bằng **bản ghi mới**.<br>• **BR-SAL-006-014**: Mọi chuyển trạng thái **phải** có `ActorType` + `ActorId` (hoặc định danh nguồn với `SystemJob`/`MarketplaceWebhook`) + `ReasonCode` + `CorrelationId`.<br>• **BR-SAL-006-015**: Đóng phiếu **chỉ** khi **cả hai** trục con đã ngã ngũ (`GoodsStatus ∈ {Received, Waived}` **và** `RefundStatus ∈ {Succeeded, NotRequired}`); `Closed`/`Rejected`/`Cancelled` là **hấp thụ**.<br>• **BR-SAL-006-016**: Khoá phân tán **bắt buộc** cho mọi thao tác ghi: tạo phiếu `sales:return:{tenantId}:{orderId}` (`OrderReturnService.TaoPhieuAsync`), thao tác sau (duyệt/từ chối/huỷ/nhận/đóng/hoàn) theo phiếu `sales:return:{tenantId}:{returnId}` (F7 phần khoá — đã sửa ở `W30-2b`, xem §36: `OrderReturnService.KhoaVaLayAsync` giành khoá trước khi đọc phiếu, giữ tới hết UoW); tiền tố `ecommerce:` do `KeyPrefix` tự thêm; **không** lồng hai khoá **của Sales**; khoá của module khác lấy bên trong, thứ tự cố định `sales → inventory \| payments \| loyalty` (ADR-12); **cấm** chờ vô hạn (`XC-003` BR-004). Đỏ khi vi phạm: TC-29, TC-35.<br>• **BR-SAL-006-017**: Không giành được khoá ⇒ **mặc định NÉM** `eCommerce:Lock:0001`; **chỉ** job định kỳ được bỏ qua **kèm log + metric** (`XC-003` D10, `:53`).<br>• **BR-SAL-006-018**: `[Authorize]` ở **cấp class** + permission cụ thể từng method; permission dùng trong `[Authorize]` **phải** được định nghĩa trong provider **trước** khi viết app service (`XC-004` BR-001/002).<br>• **BR-SAL-006-019**: **Cách ly tenant**: mọi entity `IMultiTenant` + query filter; phiếu của tenant khác ⇒ **`404`** (không tiết lộ sự tồn tại — `XC-004` BR-008).<br>• **BR-SAL-006-020**: **Cấm** `SAL-006` expose bất kỳ endpoint báo cáo nào truy vấn bảng giao dịch; số liệu sau trả hàng **chỉ** đi qua read-model của `REP-001`/`REP-002` (ràng buộc `REP-002` dùng read-model).<br>• **BR-SAL-006-021**: Mọi metric phát ra **phải** nằm trong **bảng đăng ký** (`eCommerceMetricNames`) và nhãn **chỉ** thuộc `eCommerceMetricTags.Allowed`; **cấm** nhãn cardinality cao (`XC-005` BR-008/BR-009).<br>• **BR-SAL-006-022**: Mọi chuyển trạng thái **phải** có guard ở **tầng DB**: `UPDATE … WHERE Id = @id AND ConcurrencyStamp = @cu` (`ConcurrencyStamp` có sẵn của ABP trên phiếu, đổi mỗi lần lưu nên bao luôn điều kiện `Status = @from`); số dòng `0` ⇒ **NÉM** `eCommerce:Return:0002`. Trong thao tác trên phiếu, `23505` ở unique `VersionAfter` của `OrdReturnHistory` hoặc `OrdStatusHistory` cũng là xung đột phiên bản ⇒ cùng mã `eCommerce:Return:0002`.<br>• **BR-SAL-006-023** *(✅ có code từ `W30-2d`, xem §36 — `D-45`, `D-133`, `D-168`, `D-490`, `D-664`)*: Sales ghi/đảo sổ khách **chỉ** qua `ILoyaltyEarnGateway` (`B1` = `GhiNhanDiemDonHangAsync`, `B2` = `GhiNhanDaoDiemTraHangAsync`; chữ ký ở [LOY-001-arch](../loyalty/LOY-001-arch.md) §3.1); **0** lời gọi `ICustomerLedger` trong `modules/Sales`. **Mốc ghi sổ khách** = lần chuyển trục thực hiện `→ FulfillmentStatus.Delivered` (không neo vào `OrderStatus.Completed`, vốn suy ra từ `Delivered` — `OrderStateMachine.cs:304`): đơn **có khách** gọi `B1` **đúng một lần**, **cùng UoW** với lần chuyển (`tienHang = Subtotal − DiscountTotal`; `diemSuDung = noTang = 0`; điểm **tích** do cổng tính theo rule, Sales không truyền; `nguon = "ORD:{Number}"`), rồi đặt `OrdOrders.CustomerLedgerPostedAtUtc`; dấu đã có ⇒ không gọi lại; ghi sổ ném ⇒ chuyển `Delivered` rollback (fail-closed). **Tiền tệ** (`D-664`, TẠM CHỐT): đơn có khách mà tiền tệ khác `VND` (mã lạ cũng tính là khác) ⇒ bước giao **NÉM** `eCommerce:Money:0001` và rollback, không bỏ qua, không quy đổi; đơn không có khách vẫn giao được. **Điều kiện đảo:** **đóng** phiếu trả của đơn có khách (`CustomerId ≠ null`) **và** `CustomerLedgerPostedAtUtc ≠ null` ⇒ gọi `B2` **cùng UoW** với phiếu trả: `T = Subtotal − DiscountTotal`; `V` = Σ `tienHangTra` của các phiếu đã đóng của đơn, kể cả phiếu này (`tienHangTra` = giá trị **hàng** theo `D-45` ②, không gồm VAT/tiền điểm); `vTruoc` = `V` không tính phiếu này; `noGiam = 0`; `nguon = "RMA:{ReturnNumber}"`; điểm thu hồi do cổng tính (`D-167`); dấu null (đơn nhập từ Nhanh, đơn hoàn do giao thất bại) ⇒ **không** đảo. **Cấm** module khác (kể cả `LOY-001`) tự cộng/trừ điểm, tiền tích luỹ, công nợ khách. Vi phạm ⇒ `DoiChieuSoDu` của khách báo lệch (`D-45` ②) + TC-38. Đảo kẹp ở `0`, **không** ném (`D-45` ④); chống trùng: `Closed` hấp thụ + unique `LoyLedgerEntries` ở `Loyalty`. *Nợ có chủ:* (1) tiêu điểm/ghi nợ cho đơn Sales (`diemSuDung`/`noTang ≠ 0`) chờ `LOY-001` (BA `LOY-001`, §15.2 F15); (2) chặn hoặc cảnh báo tiền tệ khác `VND` **từ lúc tạo đơn**: BA `PRC-001` + `SAL-002`/`SAL-005`, hạn **trước release** (§15.3 #6). |
| **Non-Functional Requirement** | • **NFR-SAL-006-001**: `CreateReturnRequestAsync` (khoá + đọc + ghi + lịch sử + outbox) p95 **< 150 ms**, p99 **< 400 ms** trên máy dev.<br>• **NFR-SAL-006-002**: Tính số tiền hoàn cho **1.000 dòng** < **5 ms** p95 (hàm thuần, không chạm DB).<br>• **NFR-SAL-006-003**: Property-based **10.000** bộ ngẫu nhiên: `Σ phần hoàn == tổng hoàn` **100 %** (`XC-001` NFR-002).<br>• **NFR-SAL-006-004**: Gửi lại **cùng** yêu cầu tạo phiếu **100 lần** ⇒ **đúng 1** phiếu, **0** exception (nhánh A6).<br>• **NFR-SAL-006-005**: Webhook/sự kiện gửi trùng **100 lần** ⇒ **đúng 1** `StockLedgerEntry` cho mỗi `(dòng chứng từ, MovementType)` (kiểm bằng TC-20 qua `NhanHangAsync`, không qua sự kiện) và **đúng 1** lần hoàn tiền (kiểm bằng TC-17/NFR-007).<br>• **NFR-SAL-006-006**: **0** trường hợp `UPDATE … WHERE` ảnh hưởng `0` dòng mà bị coi là thành công (test + review).<br>• **NFR-SAL-006-007**: **0** lần gọi cổng hoàn tiền **hai lần** cho cùng một khoá idempotency (test + log/metric).<br>• **NFR-SAL-006-008**: **100 %** chuyển trạng thái có `CorrelationId` trong log + ETO (`XC-005` BR-002/BR-003).<br>• **NFR-SAL-006-009**: Truy vấn danh sách phiếu trả theo tenant/trạng thái p95 **< 100 ms** với **1 triệu** phiếu.<br>• **NFR-SAL-006-010**: **0** property trục trạng thái có setter công khai; **0** `double`/`float` trong entity/DTO/ETO (test reflection).<br>• **NFR-SAL-006-011**: Cách ly tenant: tenant A **không** đọc/ghi được phiếu của tenant B (integration test 2 tenant).<br>• **NFR-SAL-006-012**: **0** mã lỗi `eCommerce:Return:*` được khai ở **hai** nơi (test quét mã nguồn — kế thừa `XC-003` NFR-006). |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    KH(("👤<br/>Khách hàng"))
    NV(("👤<br/>Nhân viên CSKH"))
    KHO(("👤<br/>Nhân viên kho"))
    KT(("👤<br/>Kế toán"))
    WH(("🌐<br/>Webhook sàn"))
    JOB(("⚙️<br/>Job đối soát"))

    subgraph RMA["📦 «Trả hàng · RMA · hoàn tiền — Sales»"]
        direction TB
        UC1(["«tạo yêu cầu trả hàng»"])
        UC2(["«duyệt hoặc từ chối»"])
        UC3(["«xác nhận hàng về và phân loại hàng»"])
        UC4(["«tính số tiền hoàn theo snapshot»"])
        UC5(["«thực hiện hoàn tiền qua cổng»"])
        UC6(["«đối soát hoàn tiền chưa rõ kết quả»"])
        UC7(["«đóng phiếu trả»"])
        UC8(["«ghi lịch sử append-only»"])
        class UC1,UC2,UC3,UC4,UC5,UC6,UC7,UC8 usecase;
    end

    N1["<b>Bất biến:</b><br/>«chuyển sai PHẢI ném lỗi»<br/>«không hoàn quá số đã thu»"]
    N2["<b>Cấm:</b><br/>«tự ghi trạng thái đơn»<br/>«retry mù khi kết quả Unknown»"]
    class N1,N2 note;

    KH --- UC1
    NV --- UC1
    NV --- UC2
    KHO --- UC3
    KT --- UC5
    WH --- UC1
    JOB --- UC6

    UC2 -. "«include»" .-> UC8
    UC3 -. "«include»" .-> UC8
    UC5 -. "«include»" .-> UC4
    UC6 -. "«extend»" .-> UC5
    UC7 -. "«include»" .-> UC8
    UC4 -.- N1
    UC5 -.- N2
```

### Chú giải

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor (người dùng · hệ thống · hệ thống ngoài) |
| 🟦 Bầu dục xanh dương | Use Case |
| 🟨 Khung vàng | Note (bất biến / điều cấm) |
| `───` | Liên kết Actor ↔ Use Case |
| `-.«include».->` | Quan hệ bao hàm — mọi thay đổi **đều** phải ghi lịch sử |
| `-.«extend».->` | Quan hệ mở rộng — đối soát **chỉ** xảy ra khi kết quả không rõ |

---

## 3. Sơ đồ trạng thái (state machine)

Phiếu trả có **một trạng thái vòng đời** + **hai trục con** (ADR-02). Mọi chuyển dịch **không có cạnh** ⇒ **NÉM LỖI** (nhãn `0001`); mọi chuyển dịch **rời** trạng thái hấp thụ ⇒ **NÉM** (nhãn `0006`). Theo `D-140`, nhãn `0001`/`0006`/`0011` trong **mọi bảng dưới đây** đều là mã thật `eCommerce:Sales:0010` (`PhieuTraKhongHopLe`, `SalesErrorCodes.cs:14`) + `lyDo` — không khai `Return:0001`/`0006`/`0011`; test khẳng định mã + trạng thái không đổi + 0 ghi, không khẳng định chuỗi `lyDo`.

### 3.1 Vòng đời phiếu — `OrderReturn.Status`

```mermaid
stateDiagram-v2
    [*] --> Requested : «khach · nhan vien · webhook san tao yeu cau»
    Requested --> Approved : «duyet · can quyen Orders.Return.Approve»
    Requested --> Rejected : «tu choi · bat buoc ReasonCode»
    Requested --> Cancelled : «huy khi chua duyet»
    Approved --> Closed : «guard dong phieu · hang da xu ly VA tien da xu ly»
    Approved --> Cancelled : «huy sau duyet · bat buoc ReasonCode»
    Rejected --> [*]
    Cancelled --> [*]
    Closed --> [*]
```

**Bảng chuyển trạng thái & guard (mọi guard sai **phải ném lỗi**, không im lặng):**

| # | Từ → Sang | Ai được chuyển | Guard (điều kiện cho phép) | Hành động kèm theo | Nếu guard sai |
|---|---|---|---|---|---|
| 1 | *(chưa có)* → `Requested` | Khách · Nhân viên · Webhook sàn | Qua `IIdempotencyGuard`; đơn đã giao; trong `ReturnWindowDays`; đơn **không** có phiếu đang mở (trục 4 = `Open`); `Σ qty ≤ Quantity − ReturnedQuantity`; có ≥ 1 dòng; kho nhận tồn tại và đang hoạt động (`D-682`; ✅ từ `W30-4`) | tạo phiếu + dòng · tăng `ReturnedQuantity` · `OrdReturnHistory` · `Order.ChuyenKetThuc(Open → ReturnRequested)` · `OrderReturnRequestedEto` | **`0003`** (vượt số lượng) · **`0005`** (ngoài cửa sổ/chưa giao) · **`0004`** (thiếu lý do) · `Order:0001` (đơn đã `ReturnRequested`/`ReturnApproved`/`PartiallyReturned`) · `Order:0006` (đơn `ReturnRejected`/`Returned`) · `eCommerce:Sales:0010` + `lyDo` (đơn `Cancelled` — `OrderReturnService.TaoTrongUowAsync` chặn trước `ChuyenKetThuc`, `D-140`) · `eCommerce:Inventory:0002` (kho không có hoặc đã ngừng) |
| 2 | `Requested` → `Approved` | CSKH · Quản lý (`.Approve`) | Có ≥ 1 dòng **chưa** bị từ chối; kho nhận tồn tại và đang hoạt động (`D-682`; ✅ từ `W30-4`; từ chối và huỷ **không** kiểm kho); `RefundStatus` đã khởi tạo lúc tạo phiếu: `Σ RefundAmount = 0` ⇒ `NotRequired`, còn lại ⇒ `Pending` (kể cả đơn COD chưa thu — chờ người ký G2 (AQ3)) | `OrdReturnHistory` · `Order.ChuyenKetThuc(ReturnApproved)` · `OrderReturnApprovedEto` | **`0001`** · `eCommerce:Inventory:0002` (kho không có hoặc đã ngừng; phiếu giữ `Requested`) |
| 3 | `Requested` → `Rejected` | CSKH · Quản lý (`.Approve`) | **Bắt buộc** `ReasonCode` + `ReasonText` | `OrdReturnHistory` · **hoàn `ReturnedQuantity`** (nhả chỗ đã giữ) · `RefundStatus Pending → NotRequired` (§3.3 #10) · `Order.ChuyenKetThuc(ReturnRejected)` (đơn **hấp thụ** — không tạo phiếu khác, ADR-11) · `OrderReturnRejectedEto` | **`0004`** (thiếu lý do) |
| 4 | `Requested` → `Cancelled` | Khách · Nhân viên | Phiếu **chưa** duyệt; đơn **đang** `ReturnRequested` (ánh xạ chặt — `D-135`; `HuyAsync` **tự so** trước khi chuyển, vì bảng cạnh không bắt được ca phiếu `Requested` mà đơn `ReturnApproved`) | `OrdReturnHistory` · **hoàn `ReturnedQuantity`** · `RefundStatus Pending → NotRequired` (§3.3 #10) · `Order.ChuyenKetThuc(Open, reasonCode = "HUY_TRA")` trong **cùng UoW** (đúng 1 `OrdStatusHistory` trục `Closure` + ETO) qua cạnh `ReturnRequested → Open` — ✅ code ở `W30-2a` (CR-3, [sal-003 §3.2](sal-003-state-machine-4-truc.md), đã ký `D-658`; F16) | **`0001`** (phiếu) · `Order:0001` (đơn không ở `ReturnRequested` ⇒ NÉM, cả phiếu lẫn đơn rollback — **không** dùng nhánh "trùng đích thì return" của `ChuyenDonAsync`) |
| 5 | `Approved` → `Cancelled` | Quản lý · Kế toán | **Chưa** phát sinh bút toán kho **và** chưa có lần hoàn tiền `Succeeded` (kiểm **trước** khi chuyển trục); đơn **đang** `ReturnApproved` (ánh xạ chặt — `D-135`); đơn `PartiallyReturned` ⇒ **cấm** (đã nhận hàng) | `OrdReturnHistory` · hoàn `ReturnedQuantity` · `RefundStatus Pending → NotRequired` (§3.3 #10; `Processing`/`Unknown`/`Failed` không có cạnh này ⇒ `0012`) · `Order.ChuyenKetThuc(Open, "HUY_TRA")` cùng UoW qua cạnh `ReturnApproved → Open` — ✅ như cạnh 4 | **`0001`** / **`0012`** · `Order:0001` (đơn `PartiallyReturned`, `ReturnRequested` hoặc `Open` sẵn) |
| 6 | `Approved` → `Closed` (code: `Received → Closed`) | Quản lý (`.Return.Approve`); **không** có Job tự đóng — chờ người ký G2 | `GoodsStatus ∈ {Received, Waived}`, **bất kể** `RequireGoodsReceipt` (`NotReturned` ⇒ chỉ huỷ được, Q20) **VÀ** `RefundStatus ∈ {Succeeded, NotRequired}` **VÀ** không phải **phiếu cũ sai tiền** (định nghĩa dưới bảng) | `OrdReturnHistory` · `B2` khi đủ điều kiện (BR-023) · `OrderReturnedEto`. **Không** đổi trục 4: đơn đã `Returned` lúc **nhận đủ hàng** (§1 bước 9, `S14H` §35.3, TC-41) | **`0011`** (hàng chưa xử lý hoặc `NotReturned`) · **`0012`** (tiền chưa ngã ngũ) · `eCommerce:Sales:0010` + `lyDo` (phiếu cũ sai tiền) |
| 7 | `Rejected` · `Cancelled` · `Closed` → *bất kỳ* | — | **KHÔNG** — **hấp thụ** | — | **`0006`** |

> 📌 **Code (21/11/2026):** vòng đời đã dựng có thêm `Received` giữa `Approved` và `Closed` (`OrderReturn.cs:9-17`; chuyển đơn qua `Order.ChuyenKetThuc` — `PartiallyReturned`/`Returned`, §35.3); các cạnh bảng trên là đích — chưa đối chiếu từng cạnh với `OrderReturn.cs` (việc của `S14b`).
>
> ⚠️ **Trạng thái hấp thụ của phiếu:** `Rejected`, `Cancelled`, `Closed`. **Phiếu mới** cho cùng đơn chỉ tạo được khi **trục 4 của đơn là `Open`** (ADR-11, `D-135`): sau phiếu `Cancelled` — nhờ 2 cạnh `→ Open` có từ `W30-2a` (cạnh 4/5, F16; **chỉ** hai cạnh đó, **không** có `PartiallyReturned → Open`; `ReturnRejected`/`Returned`/`Cancelled` giữ hấp thụ, `LaHapThu` không đổi); sau phiếu `Rejected`/`Closed` đơn ở trạng thái hấp thụ ⇒ `Order:0006` (người đã chốt — Q17, `D-609`).
>
> 📌 Ghi rõ **ai nhả `ReturnedQuantity`**: chỉ hai cạnh **3** và **4** (từ chối/huỷ khi chưa duyệt). Cạnh **5** (huỷ sau duyệt) nhả **chỉ khi** chưa có bút toán kho — nếu đã có ⇒ **`0001`** + phải làm phiếu nhập lại/điều chỉnh (thuộc `INV-001`).
>
> 📌 **Phiếu cũ sai tiền** (chờ người ký G2 (AQ7)): phiếu tạo trước `Added_Sales_ReturnRefunds`, nhận ra bằng ít nhất một dòng có `OrderDiscountAllocatedSnapshot` hoặc `OrderTaxAllocatedSnapshot` là `NULL`; `RefundAmount` của nó tính theo công thức sai F18. Phiếu này **không** hoàn tiền (§3.3 #2, #7), **không** chốt tiền hoàn (§3.3 #11) và **không** đóng được (cạnh 6) ⇒ NÉM `eCommerce:Sales:0010` + `lyDo`, 0 ghi, cho tới khi script được duyệt sửa số tiền và điền hai cột. Từ chối, huỷ, nhận hàng không bị chặn. *Hiện trạng:* đã chặn **đóng** từ `W30-2d` (`OrderReturnService.DongAsync`, `OrderReturnLine.SaiTienKieuCu`), chặn hoàn tay và chốt tiền từ `W30-2e`, hoàn qua cổng từ `W30-2f`. Kiểm: TC-54.

### 3.2 Trục con 1 — `OrderReturn.GoodsStatus` (hàng)

| # | Từ → Sang | Ai | Guard | Nếu guard sai |
|---|---|---|---|---|
| 1 | `Awaiting` → `PartiallyReceived` | Nhân viên kho (`.Receive`) | `0 < Σ ReceivedQuantity < Σ Quantity` | **`0004`** |
| 2 | `Awaiting`/`PartiallyReceived` → `Received` | Nhân viên kho (`.Receive`) | `Σ ReceivedQuantity == Σ Quantity` (so số lượng **cùng kiểu dòng đơn** — `D-134`; không phải tiền nên không cần minor units) | **`0004`** |
| 3 | `Awaiting` → `Waived` | Quản lý (`.Approve`) **+** lý do | **Chỉ** đơn **không** từ sàn; `ReasonCode` bắt buộc; đã có `RefundStatus` tương ứng (A4). ⬜ **Không mở ở WP-30**: 0 endpoint — chờ Q2; chờ người ký G2 (AQ8) | **`0001`** + **`0004`** |
| 4 | `Awaiting` → `NotReturned` | **Job** (quá `ReturnDeadlineDays`) | Quá hạn gửi hàng: đã qua `ReturnDeadlineDays × 24 giờ` kể từ **giờ duyệt phiếu** (`OccurredAtUtc` của dòng `OrdReturnHistory` trục `Lifecycle` sang `Approved`), **không** tính từ `CreationTime` — chờ người ký G2; **và** chưa nhận được gì **và** `RefundStatus ∈ {Pending, NotRequired}` **và** `RefundedAmount = 0`; job lấy khoá theo phiếu (BR-016), cùng khoá với thao tác hoàn tiền (`D-656`) | Chưa quá hạn hoặc đã nhận hàng ⇒ không xét. Quá hạn mà sai điều kiện tiền, hoặc **thiếu dòng lịch sử duyệt** ⇒ job **bỏ qua**, 0 ghi, log `Warning`. Không đánh dấu phiếu đã có tiền ra vì `NotReturned` là hấp thụ: hàng về muộn sẽ không nhận được nữa. Trong lúc hàng chưa về, phiếu đó **vẫn treo** (Q22, ghi chú dưới) |
| 5 | `Received` · `Waived` · `NotReturned` → *bất kỳ* | — | **KHÔNG** — **hấp thụ** | **`0006`** |

> 📌 **Nhận nhiều đợt** (`D-137`; ✅ có code từ `W30-2c`, xem §36): `ReceivedQuantity` mỗi dòng là **luỹ kế**, **không được giảm** (giảm ⇒ NÉM `eCommerce:Sales:0010` + `lyDo` — `D-140`); `NhanHang` trả danh sách `(dòng, delta)`, chỉ `delta > 0` đi xuống cổng kho với số lượng = delta; đợt mà mọi `delta = 0` ⇒ NÉM (không tiêu một revision rỗng); `Disposition` cố định từ đợt đầu có `n > 0` (đợt sau đổi ⇒ NÉM `PhieuTraKhongHopLe`); mỗi đợt có `receiptRevision` **bắt buộc**, đúng `LastReceiptRevision + 1`, và chứng từ kho riêng mỗi nhánh (`Restock`: `TH-{ReturnNumber}-{rev}`; hàng lỗi: `…-{rev}-L` — BR-012, `D-139`; luật revision ở §7.3); đợt giữ nguyên `PartiallyReceived` thì **không** đổi trạng thái đơn (`ChuyenDonAsync` tự bỏ qua — `S14H`).
>
> 📌 `NotReturned` **không** tự đóng phiếu (Q20 — `D-656`, người ký cùng G2): job **chỉ** đổi `GoodsStatus`; `RefundStatus` giữ nguyên, phiếu giữ `Approved`. Người **chỉ huỷ** được (§3.1 #5), và lúc huỷ `RefundStatus` mới về `NotRequired` (§3.3 #10); đóng hoặc hoàn tiền ⇒ nhãn `0011`. Guard **đóng** đã có từ `W30-2d`: `OrderReturn.Dong` chỉ nhận hàng `Received`/`Waived`. Guard hoàn tay có từ `W30-2e` (`OrderReturn.KiemHangTruocKhiHoan`); job đánh dấu quá hạn có từ `W30-2h` (`ReturnOverdueJob` → `OrderReturnService.DanhDauQuaHanGuiHangAsync`), là đường duy nhất đưa phiếu tới `NotReturned` và chỉ chạy khi bật `Sales:Workers:Enabled` (§11). Kiểm: TC-55.
>
> 📌 **Người ký cần biết** (`D-656` (4)): huỷ phiếu thì đơn về `Open` (`AQ1` = (a), đã ký `D-658`). Hàng về **sau** khi phiếu đã bị đánh dấu thì không nhận vào phiếu này được, và phiếu mới thường bị từ chối `0005` vì `ReturnWindowDays` (7) ngắn hơn `ReturnDeadlineDays` (14). Shop hay gặp ca này thì nâng `ReturnDeadlineDays`.
>
> 📌 **Khách chỉ gửi về một phần** (phiếu kẹt `PartiallyReceived`): WP-30 chưa có thao tác "chốt số đã nhận", phiếu bị treo — nợ làm sau WP-30, trước khi phát hành; chờ người ký G2 (AQ8). Cùng nợ này (Q22): shop đặt `RequireGoodsReceipt = false`, đã hoàn tiền mà hàng **không bao giờ về** ⇒ phiếu không đóng được (`0011`), không huỷ được (`0012`), chỉ có log `Warning`. Vì vậy **không** cho shop tắt cờ trước khi trả nợ AQ8.

### 3.3 Trục con 2 — `OrderReturn.RefundStatus` (tiền)

| # | Từ → Sang | Ai | Guard | Nếu guard sai |
|---|---|---|---|---|
| 1 | `NotRequired` → *bất kỳ* | — | **KHÔNG** — **hấp thụ** (phiếu 0 đồng, phiếu bị từ chối/huỷ, hoặc kế toán đã chốt không phải hoàn — #11). COD chưa thu **không** vào đây lúc tạo phiếu — chờ người ký G2 (AQ3) | **`0001`** |
| 2 | `Pending` → `Processing` | Kế toán (qua cổng: `Payments.Refund`; hoàn tay: `.RefundManual`); **không** có Job tự hoàn — chờ người ký G2 | Phiếu đã được duyệt: `Status ≠ Requested`, **bất kể** `RequireGoodsReceipt`, kiểm trước hai điều kiện hàng (`D-681`; ✅ từ `W30-4`); `GoodsStatus = Received` khi `RequireGoodsReceipt` (chờ người ký G2 (AQ8)); `GoodsStatus ≠ NotReturned` **bất kể** `RequireGoodsReceipt` (`D-656`); đơn không có quá một giao dịch đã thu (`D-665`); giao dịch gốc không còn dòng `PayRefunds` chưa rõ kết quả (BR-010, `D-657`); không phải **phiếu cũ sai tiền** (§3.1, chờ người ký G2 (AQ7)); `Σ (đã hoàn + lần này) ≤ Σ RefundAmount` của phiếu và `≤` số còn hoàn được của giao dịch đã thu (minor units); giành được khoá. **Chỉ khi qua cổng:** `GatewayRefundEnabled = true` (AQ4), `PaymentStatus ∈ {Paid, PartiallyRefunded}` và số lần `Failed` qua cổng của phiếu `< MaxRefundAttempts` (`D-657`). Hoàn tay cho đơn chưa thu: chỉ trần phiếu — chờ người ký G2 (AQ3) | **`0015`** (cờ tắt) · `eCommerce:Sales:0010` + `lyDo` (phiếu chưa duyệt) · **`0011`** (hàng chưa về đủ hoặc `NotReturned`) · `eCommerce:Payment:0012` (đơn có hơn một giao dịch đã thu) · `eCommerce:Payment:0011` (giao dịch còn lần hoàn chưa rõ) · `eCommerce:Sales:0010` + `lyDo` (phiếu cũ sai tiền) · **`0008`** (qua cổng, chưa thu tiền) · **`0010`** (qua cổng, hết lượt) · **`0007`** (vượt trần) |
| 3 | `Processing` → `Succeeded` | Cổng trả kết quả (ghi ngay, hoặc job đối soát ghi thẳng khi `PayRefunds` đã biết — `D-671`) **hoặc** kế toán ghi nhận hoàn tay (A5) | Có `ProviderRefundId` **hoặc** `EvidenceReference`. Cổng báo đã trả mà không kèm mã hoàn ⇒ `EvidenceReference = "PayRefunds:{PaymentRefundId}"`: con trỏ nội bộ, **không** phải chứng từ kế toán (`D-671`). Tổng đã hoàn = `Σ RefundAmount` (minor units) — còn thiếu thì đi #9 | **`0013`** (thiếu chứng từ) · **`0007`** |
| 4 | `Processing` → `Failed` | Cổng trả lỗi **xác định** (không phải timeout), ghi ngay hoặc do job đối soát | Có `FailureCode`; cổng từ chối mà **không** kèm mã ⇒ coi là chưa rõ, đi #5 (`D-670`) | **`0004`** |
| 5 | `Processing` → `Unknown` | Gọi cổng **timeout**/mất kết nối/từ chối không kèm mã; hoặc job thấy `Processing` quá 15 phút mà `PayRefunds` cũng chưa rõ | **Bắt buộc** log `Warning` + `sales_refund_unknown_total{result="unknown"}` **+1 đúng một lần**, sau commit. Quá 24 giờ chưa kết luận: mỗi nhịp job thêm log `Error` và `result="overdue"` +1 (`D-671`) | — (không phải lỗi nghiệp vụ) |
| 6 | `Unknown` → `Succeeded`/`Failed`/`Pending` (`Pending` = lần này đã trả nhưng tổng còn thiếu) | **Chỉ** job đối soát (`querydr`) | Đã có kết quả **từ cổng**; **cấm** suy đoán | **`0009`** |
| 7 | `Failed` → `Processing` | Kế toán; **không** có Job tự thử lại — chờ người ký G2 | Tay lẫn cổng: tạo **lần thử mới** với `AttemptNo + 1`; các guard của #2. **Chỉ khi qua cổng:** số lần `Failed` qua cổng `< MaxRefundAttempts` (mặc định **3**, đếm cả đời phiếu); hoàn tay **không** áp trần này (`D-657`, người ký cùng G2) | **`0010`** (chỉ qua cổng) · các mã của #2 |
| 8 | `Succeeded` → *bất kỳ* | — | **KHÔNG** — **hấp thụ**; **không** có phiếu thứ hai sau phiếu đã kết thúc (ADR-11, `D-135`, Q17 đã chốt — `D-609`) — hoàn thêm ngoài phiếu này chưa có luồng | **`0006`** |
| 9 | `Processing` → `Pending` | Cổng trả kết quả hoặc kế toán hoàn tay | Lần này `Succeeded` nhưng tổng đã hoàn `< Σ RefundAmount` (hoàn một phần, TC-16) | **`0007`** (vượt trần) |
| 10 | `Pending` → `NotRequired` | Người từ chối/huỷ phiếu | Phiếu đang chuyển `Rejected`/`Cancelled` (§3.1 #3–#5), cùng UoW; chưa hoàn đồng nào | **`0012`** |
| 11 | `Pending`/`Failed` → `NotRequired` (chưa hoàn đồng nào) hoặc `Succeeded` (đã hoàn một phần) | Kế toán (`.RefundManual`), thao tác "chốt tiền hoàn" | **Bắt buộc** lý do — chờ người ký G2 (AQ3); không phải **phiếu cũ sai tiền** (§3.1, AQ7). Không đòi phiếu đã duyệt hay hàng đã về, vì thao tác này không chi tiền (`D-681` (2)) | **`0004`** (thiếu lý do) · **`0001`** (từ trạng thái khác) · `eCommerce:Sales:0010` + `lyDo` (phiếu cũ sai tiền) |

Mỗi lần đổi trục này ⇒ đúng 1 dòng `OrdReturnHistory` trục `Refund`. #6 (`→ Pending`), #9, #10, #11 là cạnh **mới ở v1.9**, chờ người ký G2 (TC-50). ✅ Có code từ `W30-2e`: vế hoàn tay của #2, #3, #7, #9 (một lần hoàn tay đi hai cạnh liền nhau, thứ tự kiểm ở [SAL-006-arch](SAL-006-arch.md) §5.5) và #11. ✅ Từ `W30-2f`: #4–#6 và vế qua cổng của #2, #3, #7, #9 (`OrderReturn.BatDauHoanQuaCong`, `GhiKetQuaHoanQuaCong`), tắt mặc định; route từ `W30-2g`. ✅ Từ `W30-4`: điều kiện "phiếu đã được duyệt" của #2 (#7 dùng chung), trong `OrderReturn.KiemHangTruocKhiHoan` (TC-58). Dù đã có điều kiện này, vẫn **không** cho shop tắt cờ `RequireGoodsReceipt` trước khi trả nợ AQ8 (`D-681` (3)).

> 🚨 **Vì sao `Unknown` là trạng thái bắt buộc phải có:** hoàn tiền qua cổng VN **không đồng bộ**
> (`VnPayPaymentProvider.cs:161`). Nếu coi timeout là `Failed` và thử lại, hệ thống có thể **hoàn tiền hai lần** —
> mất tiền thật, không thu hồi được. Đây **cũng** là bài học đã được ghi ở `EINV-002` D9
> (*"vì sao **KHÔNG** được retry mù sau timeout"*) và ở `SHP-002` E7.

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Sequence — tạo phiếu trả, xác nhận hàng về, hoàn tiền

```mermaid
sequenceDiagram
    actor NV as Nhan vien CSKH / Kho
    participant API as HttpApi.Host
    participant LOCK as IAbpDistributedLock
    participant APP as ReturnAppService
    participant DOM as OrderReturn aggregate
    participant DB as PostgreSQL
    participant SAL3 as Order ChuyenKetThuc
    participant INV as Inventory qua ICustomerReturnGateway
    participant PAY as PaymentHub qua IPaymentRefundPort
    participant BUS as Outbox

    NV->>API: «POST /api/v1/order-returns»
    Note over API: xac thuc · permission cap class · mo Unit of Work
    API->>APP: «CreateReturnRequestAsync + DTO»
    APP->>LOCK: «TryAcquire khoa theo don sales return tenantId orderId»
    LOCK-->>APP: «handle hoac null theo XC-003»
    APP->>DB: «doc Order + OrderLines + ReturnedQuantity»
    APP->>DOM: «them dong + guard cua so doi tra va so luong»
    Note over DOM: «vuot so da ban thi NEM Sales 0011»
    DOM->>DB: «ghi OrdReturns + OrdReturnLines + OrdReturnHistory»
    APP->>SAL3: «ChuyenKetThuc Open sang ReturnRequested»
    Note over SAL3: «SAL-003 ghi OrdStatusHistory va phat ETO cua no»
    APP->>BUS: «phat OrderReturnRequestedEto CUNG transaction»
    APP-->>API: «OrderReturnDto»
    API-->>NV: «201 + ma phieu tra»

    NV->>API: «POST /api/v1/order-returns/returnId/receipt»
    APP->>DB: «ghi ReceivedQuantity luy ke theo tung dong + disposition»
    APP->>INV: «ICustomerReturnGateway dong bo cung UoW · toi da hai chung tu moi dot: TH-ReturnNumber-receiptRevision cho Restock va TH-ReturnNumber-receiptRevision-L cho hang loi»
    APP->>SAL3: «ChuyenKetThuc PartiallyReturned hoac Returned · cung UoW nhan hang»

    Note over API: Hoan qua cong TAT mac dinh · hoan tay co chung tu di refund/manual
    NV->>API: «POST /api/v1/order-returns/returnId/refund»
    APP->>DB: «UoW 1 · tao OrdRefunds Processing voi IdempotencyKey on dinh · COMMIT»
    APP->>PAY: «goi cong dung mot lan NGOAI transaction»
    alt «cong xac nhan thanh cong»
        PAY-->>APP: «Succeeded + ProviderRefundId»
    else «cong bao loi xac dinh»
        PAY-->>APP: «Failed + FailureCode»
    else «timeout hoac mat ket noi»
        PAY-->>APP: «Unknown»
        Note over APP: «CAM retry mu · cho job doi soat querydr»
    end
    APP->>DB: «UoW 2 · ghi ket qua lan hoan · Succeeded thi phat RefundIssuedEto»
    NV->>API: «POST /api/v1/order-returns/returnId/close»
    APP->>APP: «guard dong phieu · hang VA tien da xu ly»
    APP->>BUS: «phat OrderReturnedEto»
    Note over DB: «RowVersion va UPDATE WHERE la hang rao cuoi neu Redis chet»
```

### 4.2 DFD — đường đi của một lần trả hàng (mô tả bằng bảng, giữ ngân sách 3 sơ đồ Mermaid)

| Bước | Nguồn → Đích | Dữ liệu | Cơ chế / ràng buộc |
|---|---|---|---|
| 1 | Khách/CSKH/sàn → `Sales` | `orderId`, danh sách `(orderLineId, quantity)`, `ReasonCode`, `IdempotencyKey` | API + `[Authorize]` + `IIdempotencyGuard` |
| 2 | `Sales` → `OrdReturns`/`OrdReturnLines`/`OrdReturnHistory` (**cùng UoW**) | phiếu + dòng + lịch sử | 3 bảng ghi trong **một** transaction |
| 3 | `Sales` → trục 4 của `Order` | `to`, actor, reason (`Order.ChuyenKetThuc`) | **Không** tự ghi; `Order` giữ bất biến lịch sử/ETO (`SAL-003`) |
| 4 | `Sales` → `Inventory` (**cổng đồng bộ** `ICustomerReturnGateway`, cùng UoW — `D-132`, `D-43`) | `warehouseId`, số chứng từ `TH-{ReturnNumber}-{receiptRevision}` (nhánh `Restock`) và `…-L` (nhánh hàng lỗi) — tối đa hai chứng từ mỗi đợt (`D-139`), `(sku, qty)` phần tăng thêm của đợt, gộp theo SKU trong mỗi chứng từ | Inventory ghi `StockLedgerEntry(CustomerReturn)` + `InventoryItem` (chứng từ `-L`: thêm `DamagedIn`, nguyên tử — `D-132`); **chống trùng** theo số chứng từ ở cổng + unique `(TenantId, ReferenceLineId, MovementType)` |
| 5 | `Sales` → `PaymentHub` (port) | số tiền hoàn (minor units), `IdempotencyKey`, `MerchantReference` | Hoàn tay: PaymentHub ghi `PaymentTransaction.RefundedAmount`, 0 lời gọi cổng. Qua cổng: gọi **ngoài** transaction, 2 UoW (§12) |
| 6 | `Sales` → `REP-001` (qua `OrderReturnedEto`/`RefundIssuedEto`) | `orderId`, `returnId`, tiền hoàn, `AggregateVersion`, `CorrelationId` | Read-model ghi **âm** doanh thu (`rep-001:714`); `REP-002` **chỉ đọc** read-model — **cấm** query `OrdReturns`/`OrdOrders` |
| 7 | `Sales` → `EInvoiceHub` (qua `OrderReturnedEto`) | `orderId`, `returnId`, số tiền/loại điều chỉnh | Điều chỉnh/thay thế hoá đơn thuộc **`EINV-003`** |
| 8 | `Sales` → `Loyalty` (qua `ILoyaltyEarnGateway` method `B2`, **đồng bộ cùng UoW** đóng phiếu, `D-490`); cổng ghi tiếp sổ khách của `Customers` | `customerId`, `orderId`, `returnId`, `T`, `V`, `vTruoc`, `noGiam = 0`, `nguon = "RMA:{ReturnNumber}"` | **Một cửa ghi** (`D-45`), Sales **không** gọi `ICustomerLedger` (`D-168`); **chỉ** khi `CustomerLedgerPostedAtUtc ≠ null` (BR-023, `D-133`); `LOY-001` **không** tự đảo điểm bằng ETO |
| 9 | `Sales` → `ACC-001` | số hoàn tiền + thuế đảo | Xuất liệu kế toán **chỉ** từ read-model (`not-002:663` cùng nguyên tắc); GĐ3 = công nợ + xuất Excel/MISA, **không** sổ cái kép (`D-03`) |
| 10 | `ShippingHub` → `Sales` (`ShipmentReturnedEto`) | `OrderId`, `StatusSource`, `ConfirmedAtUtc`, `CorrelationId` | Chỉ đổi trạng thái **đơn** tới `ReturnConfirmed`; 0 phiếu trả, 0 kho, 0 tiền (§7.2, `D-651`) |
| 11 | Nhân viên → `Sales` (**đường cũ** `TraHangAsync`) | đơn, dòng, số lượng | Đơn đã giao ⇒ NÉM `Order:0010`; đơn chưa giao chỉ trả hết (§1 A7) — đã ký `D-658` (AQ10), code ở `W30-2b` |

> 📌 **Ghi rõ chênh lệch (thói quen tốt của tài liệu gốc):** khi trả **một phần**, `OrderRefundedAmount` **không** bằng
> `GrandTotal` của đơn, và `DerivedStatus` của đơn **có thể** vẫn là `Completed` trong khi `ReturnStatus = ReturnRequested`
> (`SAL-003` §4.2 quy tắc suy ra chỉ đổi khi `ReturnStatus = Returned`). UI **phải** hiển thị **cả** trục 4 **và** số tiền đã hoàn,
> **không** suy ra "đã trả hàng" từ `DerivedStatus`.

---

## 5. Mô hình dữ liệu

### 5.1 Bảng & cột (Data Dictionary)

**Bảng `OrdReturns`** — *phiếu trả hàng (aggregate root của RMA)*

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | `IGuidGenerator` | khoá chính (`FullAuditedAggregateRoot<Guid>`) |
| `TenantId` | `uuid` | ✔ | `ICurrentTenant` | **bắt buộc** — `IMultiTenant` (`XC-004` BR-009) |
| `OrderId` | `uuid` | ✖ | `OrdOrders.Id` | FK **trong cùng module Sales** |
| `ReturnNumber` | `varchar(64)` | ✖ | sinh theo cấu hình (`RT-{yyyyMMdd}-{seq}`) | **UNIQUE** theo tenant |
| `ChannelCode` | `varchar(32)` | ✖ | **copy từ `Order.ChannelCode`** | ⚠️ **không** nhận từ client (chống giả mạo đối soát) |
| `Status` | `int` | ✖ | `Requested · Approved · Rejected · Cancelled · Received · Closed` — code đã có **6** giá trị (`ReturnLifecycleStatus`, `OrderReturn.cs:9-17`; `Received = 4` và `Closed = 5` cùng có từ migration đầu `Gd1S14`; thiết kế gốc chưa có `Received`; giá trị mới sau này chỉ thêm ở **cuối** dải — `D-17`) | **không** setter công khai (BR-001) |
| `GoodsStatus` | `int` | ✖ | `Awaiting · PartiallyReceived · Received · Waived · NotReturned` | mặc định `Awaiting` |
| `RefundStatus` | `int` | ✖ | `NotRequired · Pending · Processing · Succeeded · Failed · Unknown` — ✅ có cột từ `W30-2a` (§36) | khởi đầu: `Σ RefundAmount = 0` ⇒ `NotRequired`, còn lại `Pending` — **không** suy từ `PaymentStatus` (AQ3). CHECK đóng phiếu ở bảng ràng buộc dưới |
| `ReasonCode` | `varchar(64)` | ✖ | phiếu do nhân viên tạo: một trong năm mã ở danh mục dưới bảng; phiếu từ sàn: giữ nguyên mã của sàn (§1 A1) | BR-014; **không** nhận văn bản tự do. ⬜ Server mới kiểm không rỗng và ≤ 64 ký tự, chưa đối chiếu danh mục (§15.3 #11) |
| `ReasonText` | `varchar(512)` | ✔ | mô tả ngắn; **bắt buộc** khi `ReasonCode = KHAC` (`D-678`) | ⚠️ **cấm** PII (`XC-005` BR-005) |
| `WarehouseId` | `uuid` | ✖ | kho nhận hàng hoàn | kiểm tồn/đối soát theo kho |
| `RefundMethod` | `int` | ✖ | `Original · Manual · None` | code gán theo lần ghi hoàn gần nhất (`OrderReturn.GhiNhanHoanTien`). Luật chứng từ và đếm số lần xét theo `OrdRefunds.Method`, **không** theo cột này |
| `RefundedAmount` | `numeric(18,4)` | ✖ | **Σ tiền đã hoàn** của phiếu này | ⚠️ `decimal`, **cấm** `double`; mọi so sánh qua minor units |
| `RefundCurrency` | `varchar(8)` | ✖ | copy từ `Order.Currency` (`Order.cs:36`) | `XC-001` §5.2 |
| `TaxRefundedAmount` | `numeric(18,4)` | ✖ | **Σ thuế đảo** = Σ `Thue` các dòng (BR-005, `D-136`; số đã tính, không tính lại) — ✅ cột từ `W30-2a`, ghi giá trị từ `W30-2b` (§36) | phục vụ điều chỉnh hoá đơn (`EINV-003`) + `ACC-001` |
| `RequestedByActorType` | `varchar(24)` | ✖ | `Customer · Staff · MarketplaceWebhook · SystemJob` | BR-014 |
| `RequestedByActorId` | `uuid` | ✔ | user id (nullable **chỉ** với `SystemJob`/`MarketplaceWebhook`) | không FK tới `AbpUsers` (sống được khi user bị xoá) |
| `IdempotencyKey` | `varchar(256)` | ✖ | khoá **ổn định** của yêu cầu tạo phiếu | **UNIQUE** `(TenantId, IdempotencyKey)` — ADR-09 |
| `PayloadHash` | `char(64)` | ✖ | SHA-256 payload **canonical** | phát hiện **xung đột khoá** ⇒ `eCommerce:Messaging:0001` — so sánh đã sửa ở `W30-2b`, xem §36 (F7) |
| `Version` | `bigint` | ✖ | bộ đếm của **phiếu** (mỗi chuyển trạng thái **+1**) | dùng cho `AggregateVersion` của ETO |
| `ConcurrencyStamp` | *(ABP)* | ✖ | optimistic concurrency — **đã có** theo `FullAuditedAggregateRoot` (`OrderReturn.cs:57`) | **không** thêm cột `RowVersion`; xung đột lúc lưu ⇒ `Return:0002`. Chỗ nào trong tài liệu nói "`RowVersion` phiếu" là nói cột này |
| `LastReceiptRevision` | `int` | ✔ | ✅ đã ghi từ `W30-2c` (`D-137`, §36): `receiptRevision` của đợt nhận gần nhất đã áp; `null` = chưa đợt nào | hàng rào đợt nhận: `rev == last + 1` (null ⇒ 1) ⇒ áp + ghi `last = rev` cùng UoW; `rev == last` ⇒ phát lại (cùng số luỹ kế ⇒ 0 ghi, khác ⇒ NÉM); còn lại ⇒ NÉM. **Phát lại khớp** khi có ít nhất một dòng số `> 0` và mọi dòng gửi lên hoặc đúng số luỹ kế + `Disposition` đang lưu, hoặc là `0` + `Unset`; dòng `0` + `Unset` và dòng không gửi nghĩa là "không có trong đợt", không làm lệch (`D-661`, `OrderReturn.NhanHang`). Cột nullable, expand-only, EF sinh; cùng `RowVersion` phiếu. **Không** thay khoá `Return:Receipt:…` của §7.3 |
| `CorrelationId` | `varchar(64)` | ✖ | `XC-005` | nối log/ETO |
| `CreationTime`/`CreatorId`/… | *(ABP)* | ✔ | `FullAuditedAggregateRoot` | |

**Danh mục `ReasonCode` cho nhân viên (`D-678`)**

| Mã | Nhãn |
|---|---|
| `HANG_LOI` | Hàng lỗi, hư hỏng |
| `GIAO_SAI` | Giao sai hàng |
| `KHONG_DUNG_MO_TA` | Không đúng mô tả |
| `DOI_Y` | Khách đổi ý |
| `KHAC` | Lý do khác, bắt buộc có `ReasonText` |

Chỉ thêm mã ở cuối, không đổi nghĩa mã đã dùng. Mã của sàn không thuộc danh mục này và hiện nguyên mã. Không dùng lại `OrderReasonCode` vì đó là lý do của **đơn**. Danh mục hiện chỉ nằm ở Web Admin (`RETURN_REASONS`, `apps/admin-web/lib/order-return.ts:31`).

**Bảng `OrdReturnLines`** — *dòng trả (bám đúng **một** dòng đơn)*

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | | `FullAuditedEntity<Guid>` |
| `TenantId` | `uuid` | ✔ | | |
| `ReturnId` | `uuid` | ✖ | FK → `OrdReturns.Id` | cascade theo aggregate |
| `OrderLineId` | `uuid` | ✖ | FK → `OrdOrderLines.Id` | **một dòng đơn chỉ xuất hiện một lần** trong một phiếu |
| `Sku` | `varchar(64)` | ✖ | copy từ `OrderLine.Sku` (snapshot) | khớp cột `Sku` của `OrdOrderLines` |
| `OrderLineQuantitySnapshot` | `int` — cùng kiểu `OrderLine.Quantity` (`D-134`) | ✖ | ✅ đã ghi từ `W30-2a` (F18, §36): `OrderLine.Quantity` tại lúc tạo phiếu | mẫu số `Quantity` của `P(x, k)` (BR-005); `> 0` |
| `ReturnedBeforeQuantity` | `int` — cùng kiểu (`D-134`) | ✖ | ✅ đã ghi từ `W30-2a` (F18, §36): `OrderLine.ReturnedQuantity` **trước** khi giữ chỗ | `r0` của BR-005; `0 ≤ r0 ≤ OrderLineQuantitySnapshot − Quantity` |
| `Quantity` | `int` — cùng kiểu `OrderLine.Quantity` (`OrderReturnLine.Quantity`); đổi `decimal(18,3)` **cùng gói đơn số lẻ** (`D-134`) | ✖ | số lượng yêu cầu trả | `> 0` |
| `ReceivedQuantity` | `int` — cùng kiểu `OrderLine.Quantity` (`OrderReturnLine.ReceivedQuantity`); đổi cùng gói (`D-134`) | ✖ | số lượng đã nhận thực tế | `0 ≤ ≤ Quantity` |
| `Disposition` | `int` | ✖ | `Unset · Restock · Damaged · ReturnToSupplier` | `Unset` = dòng chưa nhận (`ReceivedQuantity = 0`), kể cả khi phiếu đã `PartiallyReceived` |
| `UnitPriceSnapshot` | `numeric(18,4)` | ✖ | **copy** `OrderLine.UnitPrice` tại thời điểm tạo phiếu | ADR-03 |
| `DiscountAmountSnapshot` | `numeric(18,4)` | ✖ | copy `OrderLine.DiscountAmount` — số **của cả dòng** (toàn bộ `Quantity`), **không** phải của `q` | ADR-03; chia theo BR-005 |
| `TaxAmountSnapshot` | `numeric(18,4)` | ✖ | copy `OrderLine.TaxAmount` — số **của cả dòng** | ADR-03 + `XC-006` BR-002; chia theo BR-005 |
| `OrderDiscountAllocatedSnapshot` | `numeric(18,4)` | ✔ | ✅ đã ghi từ `W30-2b` (F18, `D-138`, §36): `Dc_i` — phần `Order.DiscountTotal` phân bổ cho **cả dòng đơn** (không phải của `q`) bằng `MoneyAllocator` (BR-005) | cộng vào `DiscountAmountSnapshot` thành `Deff`; `NULL` = phiếu trước `D-138`, **không** backfill (phiếu cũ sai tiền, §3.1); phiếu mới **luôn** ghi số cho cả hai cột phân bổ (`0` khi tổng cấp đơn `= 0`); khác số tính lại ở dòng đã có `r0 > 0` ⇒ NÉM (BR-005) |
| `OrderTaxAllocatedSnapshot` | `numeric(18,4)` | ✔ | ✅ đã ghi từ `W30-2b` (F18, `D-138`, §36): `Tc_i` — phần `Order.TaxTotal` phân bổ cho **cả dòng đơn** | cộng vào `TaxAmountSnapshot` thành `Teff`; `NULL` = phiếu trước `D-138`, **không** backfill; như trên |
| `RefundAmount` | `numeric(18,4)` | ✖ | tiền hoàn của **dòng này** = `TienHang + Thue` (**gồm thuế cấp dòng + phần thuế/giảm cấp đơn phân bổ** — BR-005, `D-136`, `D-138`; công thức cũ sai (F18) đã sửa ở `W30-2b`, xem §36) | `RefundedAmount ≤ Σ RefundAmount` (trần cấp phiếu — TC-43); bằng nhau **khi đã hoàn đủ** (`RefundedAmount` là Σ tiền **đã hoàn**, `Σ RefundAmount` là số **đề nghị**; hoàn một phần là luồng hợp lệ — TC-16). BR-006 chỉ nói phân bổ tổng xuống dòng |
| `LedgerEntryId` | `uuid` | ✔ | id **chứng từ kho** (`InvStockDocuments.Id`) do cổng trả về — chứng từ **của nhánh của dòng** (`Restock`: `TH-{ReturnNumber}-{rev}`; `Damaged`/`ReturnToSupplier`: `TH-{ReturnNumber}-{rev}-L`) ở **đợt gần nhất có `delta > 0`** cho dòng này (`GanChungTuKho` cho `Restock`, `GanChungTuHangLoi` cho hàng lỗi, chỉ gọi cho dòng có delta trong đợt; `D-137` (6), `D-139` (6)); truy vết đủ mọi đợt qua chứng từ Inventory `TH-{ReturnNumber}` (phiếu đã nhận một đợt trước `D-137`, §11) và `TH-{ReturnNumber}-*` (hậu tố `-L` giữ tiền tố); **không** có bảng đợt nhận riêng (cần báo cáo từng đợt ⇒ câu mới) | `null` = **chưa** ghi sổ (không được đóng phiếu) |

**Bảng `OrdRefunds`** — *từng lần hoàn tiền (append-only, là **chứng từ**)*

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | | |
| `TenantId` | `uuid` | ✔ | | |
| `ReturnId` | `uuid` | ✖ | FK → `OrdReturns.Id` | |
| `AttemptNo` | `int` | ✖ | số thứ tự lần hoàn của phiếu (cả tay lẫn qua cổng), đúng `last + 1` | **UNIQUE** `(TenantId, ReturnId, AttemptNo)` |
| `Amount` | `numeric(18,4)` | ✖ | số tiền của **lần này** | `> 0` |
| `Currency` | `varchar(8)` | ✖ | | |
| `Status` | `int` | ✖ | `Processing · Succeeded · Failed · Unknown` | **không** setter công khai |
| `Method` | `int` | ✖ | `Original 0 · Manual 1` — đặt theo **thao tác**: hoàn tay = `Manual`, qua cổng = `Original`; **không** copy từ `OrdReturns.RefundMethod` (một phiếu có thể có cả hai loại lần hoàn) | đếm lần `Failed` qua cổng = `Method = 0 AND Status = 2`; để CHECK hoàn tay có chứng từ nằm **trong cùng bảng** (ở dưới) |
| `ProviderCode` | `varchar(32)` | ✔ | `vnpay`/`momo`/… | lấy từ giao dịch gốc |
| `MerchantReference` | `varchar(64)` | ✖ | mã ta gửi cổng (ổn định) | ví dụ `{ReturnNumber}-R{AttemptNo}` |
| `ProviderRefundId` | `varchar(128)` | ✔ | mã cổng cấp | **UNIQUE có filter** — chống xử lý callback trùng |
| `IdempotencyKey` | `varchar(256)` | ✖ | **ổn định** cho **lần thử này** | ADR-09 |
| `EvidenceReference` | `varchar(128)` | ✔ | số chứng từ hoàn tay (A5); hoàn qua cổng chỉ có khi cổng không trả mã hoàn: `PayRefunds:{PaymentRefundId}` (`D-671`) | **bắt buộc** khi `Method = Manual` |
| `FailureCode`/`FailureReason` | `varchar(64)`/`varchar(2048)` | ✔ | lỗi **xác định** từ cổng | ⚠️ **cấm** log payload thô (`XC-005` BR-005) |
| `PaymentTransactionId` · `PaymentRefundId` | `uuid` | ✔ | giao dịch gốc và dòng `PayRefunds` tương ứng | tham chiếu mềm, **không** FK (`PaymentHub` sở hữu); `null` khi đơn không có giao dịch đã thu |
| `CorrelationId` | `varchar(64)` | ✖ | `XC-005` | nối log/ETO |
| `OccurredAtUtc` | `timestamptz` | ✖ | thời điểm nghiệp vụ | **không** dùng `CreationTime` ABP làm nguồn sự thật |

Phản hồi thô của cổng **không** lưu ở Sales (thuộc `PaymentHub`). `Status` lưu số: `Processing 0 · Succeeded 1 · Failed 2 · Unknown 3`.

**Bảng `OrdReturnHistory`** — *nhật ký chuyển trạng thái RMA, **APPEND-ONLY***

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | | |
| `TenantId` | `uuid` | ✔ | | |
| `ReturnId` | `uuid` | ✖ | FK → `OrdReturns.Id` | |
| `Axis` | `varchar(24)` | ✖ | `Lifecycle · Goods · Refund` | **lưu chuỗi** cho dễ đọc log/SQL |
| `FromStatus` · `ToStatus` | `int` | ✖ | giá trị trục trước/sau | CHECK `FromStatus <> ToStatus` |
| `ActorType` · `ActorId` | `varchar(24)` · `uuid` | ✖ / ✔ | BR-014 | không FK tới `AbpUsers` |
| `ReasonCode` · `ReasonText` | `varchar(64)` · `varchar(512)` | ✖ / ✔ | | `ReasonText` **cấm** PII |
| `CorrelationId` | `varchar(64)` | ✖ | `XC-005` | |
| `EventId` | `uuid` | ✖ | khớp `EventId` của ETO tương ứng | tra chéo outbox ↔ lịch sử |
| `VersionAfter` | `bigint` | ✖ | `OrdReturns.Version` sau khi đổi | |
| `OccurredAtUtc` | `timestamptz` | ✖ | thời điểm nghiệp vụ | |

**Bảng `OrdOrderLines`** — cột `ReturnedQuantity` **đã có** (migration `Gd1S14_OrderReturn`, §11; `Order.cs:847`) — không còn cột nào phải thêm

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `ReturnedQuantity` | `int` — cùng kiểu `OrderLine.Quantity` (`Order.cs:847` và `Order.cs:832`); đổi `decimal(18,3)` cùng gói đơn số lẻ (`D-134`) | ✖ | Σ số lượng đã trả/đang giữ chỗ trả của dòng này | mặc định `0`; **đây là hàng rào DB** của BR-004 (ADR-11) |

**Bảng `OrdOrders`** — **bổ sung 1 cột** do `SAL-006`/`D-133` (các cột trục 1–4 + `RowVersion` vẫn do **`SAL-003` §5.2.1** sở hữu: `sal-003:423-456`); module chủ: **Sales**.

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `CustomerLedgerPostedAtUtc` | `timestamptz` | ✔ | thời điểm Sales đã ghi sổ khách (`B1` của `ILoyaltyEarnGateway`) cho đơn này; `null` = chưa ghi | đặt **cùng UoW** sau khi `B1` trả về không ném (BR-023; `Order.DanhDauDaGhiSoKhach`, từ `W30-2d`); điều kiện đảo của phiếu trả; additive, EF sinh, expand-only (`D-133`). **Không** suy từ `OrdStatusHistory`: sai im lặng với đơn nhập từ Nhanh |

⚠️ Về **tiền đã thu** (không phải cột trên): lý do **quan trọng**: cột *số tiền đã thu* **không tồn tại** trên `Order` (`Order.cs:39-50`) ⇒ **trần hoàn tiền KHÔNG thể** diễn đạt bằng CHECK trên bảng đơn (xem §8.2 và F11).

**Index & ràng buộc** *(phần hay bị bỏ sót nhất — liệt kê hết)*

| Bảng | Loại | Cột | Mục đích |
|---|---|---|---|
| `OrdReturns` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ReturnNumber)` | chống trùng mã phiếu **kể cả khi `TenantId` NULL** (`XC-004` BR-009) |
| `OrdReturns` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, IdempotencyKey)` | ⭐ **hàng rào chống trùng yêu cầu tạo phiếu** (BR-003) |
| `OrdReturns` | INDEX | `(TenantId, OrderId, CreationTime)` | màn hình chi tiết đơn (mọi phiếu trả của đơn) |
| `OrdReturns` | INDEX | `(TenantId, Status, GoodsStatus, RefundStatus)` | màn hình vận hành RMA (`SAL-003:449` đã dự kiến index này theo trục 4) |
| `OrdReturns` | CHECK | `CK_OrdReturns_Dong_TienDaXong`: `"Status" <> 5 OR "RefundStatus" IN (0,3)` | phiếu `Closed` **phải** có tiền `NotRequired`/`Succeeded` — **DB chặn** (BR-015, TC-53) |
| `OrdReturnLines` | **UNIQUE** | `(TenantId, ReturnId, OrderLineId)` | một dòng đơn **một lần** trong một phiếu |
| `OrdReturnLines` | CHECK | `Quantity > 0` · `ReceivedQuantity >= 0` · `ReceivedQuantity <= Quantity` | dữ liệu hợp lệ |
| `OrdReturnLines` | CHECK | `"Disposition" = 0 OR "ReceivedQuantity" > 0` (**đã có**: `Gd1S14_OrderReturn.cs:130`) | **cấm** chọn disposition khi chưa nhận dòng này (`GoodsStatus` nằm ở bảng khác nên CHECK không tham chiếu được) |
| `OrdReturnLines` | CHECK | `CK_OrdReturnLines_Snapshot_HopLe` (có từ `W30-2a`): `"ReturnedBeforeQuantity" >= 0 AND "ReturnedBeforeQuantity" + "Quantity" <= "OrderLineQuantitySnapshot"` | mẫu số và `r0` của BR-005 hợp lệ; backfill §11 chạy trước khi thêm (TC-53) |
| `OrdOrderLines` | **CHECK** | `ReturnedQuantity >= 0 AND ReturnedQuantity <= Quantity` | 🚨 **hàng rào cuối** chống trả vượt số đã bán (ADR-11) |
| `OrdRefunds` | **UNIQUE** | `(TenantId, ReturnId, AttemptNo)` | một lần thử = một bản ghi (đếm & chặn trùng) |
| `OrdRefunds` | **UNIQUE có filter** | `(TenantId, ProviderCode, ProviderRefundId) WHERE ProviderRefundId IS NOT NULL` | callback/`querydr` gửi trùng **không** tạo bản ghi thứ hai |
| `OrdRefunds` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, IdempotencyKey)` | ⭐ gọi cổng **một lần** cho một khoá |
| `OrdRefunds` | **UNIQUE có filter** `NULLS NOT DISTINCT` | `IX_OrdRefunds_TenantId_ReturnId_Open`: `(TenantId, ReturnId) WHERE "Status" IN (0,3)` | 🚨 còn một lần hoàn đang chạy/chưa rõ thì DB **chặn** lần thứ hai, kể cả khi mất Redis và bỏ qua tầng ứng dụng (ADR-08, TC-53) |
| `OrdRefunds` | INDEX | `(TenantId, Status, OccurredAtUtc)` | job đối soát |
| `OrdRefunds` | CHECK | `CK_OrdRefunds_Amount_Duong`: `"Amount" > 0` | **cấm** bản ghi hoàn 0 đồng (đó **không** phải hoàn tiền) |
| `OrdRefunds` | CHECK | `CK_OrdRefunds_HoanTay_CoChungTu`: `"Method" <> 1 OR length(btrim(coalesce("EvidenceReference",''))) > 0` (`Manual = 1`; cột `Method` của chính `OrdRefunds`; chuỗi toàn **dấu cách** cũng bị chặn, còn tab/xuống dòng thì `btrim` không cắt nên do tầng ứng dụng chặn bằng `0013`) | 🚨 BR: hoàn tay **bắt buộc** có chứng từ — **DB chặn** (TC-33) |
| `OrdRefunds` | CHECK | `CK_OrdRefunds_ThanhCong_CoBangChung`: `"Status" <> 1 OR "ProviderRefundId" IS NOT NULL OR "EvidenceReference" IS NOT NULL` | lần hoàn `Succeeded` phải có bằng chứng (§3.3 #3, TC-53); chỉ chặn `NULL`, không chặn chuỗi trắng khi `Method = 0`. Cả năm CHECK đã có trong migration `Added_Sales_ReturnRefunds` (`W30-2a`) |
| `OrdReturnHistory` | **UNIQUE** `NULLS NOT DISTINCT` | `(TenantId, ReturnId, Axis, VersionAfter)` | 🚨 chặn ghi **hai** lịch sử cho **cùng** phiên bản trục (kế thừa `sal-003:485`) |
| `OrdReturnHistory` | CHECK | `FromStatus <> ToStatus` | một chuyển dịch **phải** đổi giá trị |
| `OrdReturnHistory` | INDEX | `(TenantId, ReturnId, OccurredAtUtc)` | timeline phiếu (mới nhất trước) |
| — | — | **KHÔNG** FK tới `AbpUsers` | lịch sử **sống được** khi user bị xoá |

> 🚨 **`NULLS NOT DISTINCT` cho mọi UNIQUE có `TenantId`**: khai trong model bằng annotation `Npgsql:NullsDistinct`, EF tự sinh
> (khuôn `src/eCommerce.EntityFrameworkCore/Migrations/20261222161346_Added_ShippingHub_Cod.cs:113`), **không** viết SQL thô.
> Thiếu thì index **mất tác dụng** khi `TenantId = NULL` (`XC-004` BR-009). `OrdOrderLines.ReturnedQuantity` + CHECK đã có từ `Gd1S14_OrderReturn` (§11).

> 📌 **Bất biến DB không thể diễn đạt:** *"`OrdReturns.RefundedAmount` ≤ số tiền **thực thu**"* **không** viết được bằng CHECK
> trên bảng Sales, vì số tiền thực thu **không nằm** trên `Order` (F11) mà nằm ở `PayTransactions.Amount` (module PaymentHub).
> ⇒ Hàng rào tiền nằm ở bảng của **PaymentHub** và **đã có** từ migration `S5`: `RefundedAmount >= 0` và `RefundedAmount <= Amount`
> (`PaymentHubDbContextModelCreatingExtensions.cs:50-59`; F2 đã đóng). Vì vậy hoàn tay của đơn có giao dịch đã thu cũng phải đi qua port.

### 5.2 ERD (mô tả bằng bảng — giữ đúng ngân sách 3 sơ đồ Mermaid)

| Quan hệ | Kiểu | Ghi chú |
|---|---|---|
| `OrdOrders` ||--o{ `OrdReturns` | 1 đơn — **n** phiếu trả theo thời gian, nhưng tối đa **một** phiếu đang mở; các phiếu cũ là phiếu `Cancelled` (ADR-11, `D-135`). Trả một phần nhiều lần = nhiều đợt nhận **trong một** phiếu, không phải nhiều phiếu |
| `OrdReturns` ||--|{ `OrdReturnLines` | 1 phiếu — ≥ 1 dòng |
| `OrdReturnLines` }o--|| `OrdOrderLines` | mỗi dòng trả bám **đúng** 1 dòng đơn (FK **trong cùng** module Sales) |
| `OrdReturns` ||--o{ `OrdRefunds` | 1 phiếu — **n** lần hoàn tiền; `MaxRefundAttempts` chỉ giới hạn số lần `Failed` qua cổng |
| `OrdReturns` ||--o{ `OrdReturnHistory` | 1 phiếu — nhật ký append-only |
| `OrdReturns` — — `InvStockDocuments` | **tham chiếu mềm** | `OrdReturnLines.LedgerEntryId`; **không** FK (kho thuộc module Inventory sau GĐ1) |
| `OrdReturns` — — `PayTransactions` | **tham chiếu mềm** | `OrdRefunds.PaymentTransactionId`/`PaymentRefundId`; **không** FK (PaymentHub sở hữu) |

---

## 6. Hợp đồng API

### 6.1 Application Service

| Mục | Giá trị |
|---|---|
| Interface | **đã có**: `IOrderReturnAppService` — `modules/Sales/eCommerce.Sales.Application.Contracts/IOrderReturnAppService.cs` (tên method tiếng Việt, **giữ nguyên**; cột Method ghi tên nghiệp vụ, trong ngoặc là tên trong code) |
| Implementation | **đã có**: `OrderReturnAppService` — `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs` |
| `[Authorize]` | **cấp CLASS** (`XC-004` BR-001) — mẫu: `src/eCommerce.Application/Channels/ChannelAppService.cs:27-28` |
| Vị trí | `modules/Sales/eCommerce.Sales.Application` (`docs/structure-and-techstack.md:68,93`) |

| Method | Input (DTO) | Output (DTO) | Permission | Ghi chú |
|---|---|---|---|---|
| `CreateReturnRequestAsync` (`TaoPhieuAsync`) | `CreateOrderReturnInput` | `OrderReturnDto` | `eCommerce.Orders.Return.Request` | ✅ **đã có**. Gửi lại cùng khoá, cùng nội dung ⇒ trả phiếu cũ với `AlreadyExists = true`, kể cả khi kho vừa ngừng. ✅ Từ `W30-4`: phiếu mới mà kho không có hoặc đã ngừng ⇒ NÉM `Inventory:0002`, 0 ghi (`D-682`) |
| `ApproveReturnAsync` (`DuyetAsync`) | `Guid id` | `OrderReturnDto` | `eCommerce.Orders.Return.Approve` | ✅ **đã có**. ✅ Từ `W30-4`: kho không có hoặc đã ngừng ⇒ NÉM `Inventory:0002`, phiếu giữ `Requested`, 0 ghi (`D-682`) |
| `RejectReturnAsync` (`TuChoiAsync`) | `Guid id`, `LyDoTraHangInput { LyDo }` — **bắt buộc**, 3–512 ký tự | `OrderReturnDto` | `eCommerce.Orders.Return.Approve` | ✅ **đã có** |
| `CancelReturnAsync` (`HuyAsync`) | như trên | `OrderReturnDto` | `eCommerce.Orders.Return.Request` | ✅ **đã có**; chỉ khi **chưa** phát sinh bút toán kho |
| `ConfirmReceiptAsync` (`NhanHangAsync`) | `Guid id`, `ReceiveOrderReturnInput` (`ReceiptRevision` **bắt buộc**, `int ≥ 1`, đúng `LastReceiptRevision + 1` — `D-137`; thiếu/sai ⇒ NÉM; mỗi dòng `ReturnLineId`, `ReceivedQuantity` luỹ kế, `Disposition`) | `OrderReturnDto` | `eCommerce.Orders.Return.Receive` | ✅ **đã có** từ `W30-2c` (§36) |
| `CloseReturnAsync` (`DongAsync`) | `Guid id` | `OrderReturnDto` | `eCommerce.Orders.Return.Approve` | ✅ **đã có** từ `W30-2d` (§36) |
| `RequestRefundAsync` (`HoanQuaCongAsync`) | `Guid id`, `HoanQuaCongInput { AttemptNo, SoTien }` — `AttemptNo` **bắt buộc**, đúng `last + 1`; `SoTien` ≥ 0,01 | `OrderReturnDto` | `eCommerce.Payments.Refund` | ✅ **đã có** từ `W30-2f` (§36). Tắt mặc định ⇒ `Return:0015`, chờ người ký G2 (AQ4). **Trả về nghĩa là tiền đã ra**, mọi kết quả khác đều NÉM: `Return:0016` hoặc `Return:0009` (§6.2). `AttemptNo` thiếu hoặc sai ⇒ NÉM `Sales:0010`, 0 ghi, 0 lời gọi cổng; gửi lại đúng số vừa dùng **cũng NÉM**, không trả kết quả cũ như hoàn tay, vì không có số chứng từ để biết hai lời gọi là một (`D-670`) |
| `RecordManualRefundAsync` (`GhiNhanHoanTienAsync`) | `Guid id`, `GhiNhanHoanTienInput` (`AttemptNo` **bắt buộc**, đúng `last + 1`; gửi lại cùng số cùng nội dung ⇒ trả kết quả cũ, 0 ghi; khác ⇒ NÉM `Sales:0010` + `lyDo`) | `OrderReturnDto` | `eCommerce.Orders.Return.RefundManual` | ✅ **đã có** từ `W30-2e` (§36). Input: `attemptNo` (thiếu hoặc sai ⇒ `Sales:0010`), `soTien` (≥ 0,01), `evidenceReference` **bắt buộc**, ≤ 128 ký tự (thiếu hoặc toàn khoảng trắng ⇒ `Return:0013`). Chỉ gửi lại **lần cuối** mới được trả kết quả cũ |
| `SettleRefundAsync` (`ChotTienHoanAsync`) | `Guid id`, `ChotTienHoanInput { LyDo }` — **bắt buộc**, ≤ 512 ký tự (thiếu ⇒ `Sales:0010`) | `OrderReturnDto` | `eCommerce.Orders.Return.RefundManual` | ✅ **đã có** từ `W30-2e` (§36), "chốt tiền hoàn" (§3.3 #11; AQ3 đã ký `D-658`) |
| `GetAsync` | `Guid id` | `OrderReturnDto` | `eCommerce.Orders.Return.View` | ✅ **đã có** |
| `GetPagedAsync` | `OrderReturnListInput` | `PagedResultDto<OrderReturnDto>` | `eCommerce.Orders.Return.View` | ✅ từ `W30-2g`; mới nhất trước |
| `GetHistoryAsync` | `Guid id`, `PagedResultRequestDto` | `PagedResultDto<OrderReturnHistoryDto>` | `eCommerce.Orders.Return.View` | ✅ từ `W30-2g`; mới nhất trước |
| `GetListAsync` | `Guid? orderId` | `List<OrderReturnDto>` (không phân trang) | `eCommerce.Orders.Return.View` | ✅ chỉ màn MVC `/TraHang` dùng, không có route; vai chỉ có `Orders.Default` không mở được màn này |
| ~~`ChangeOrderStatusAsync`~~ | — | — | — | 🚫 **KHÔNG TỒN TẠI** — trục 4 do `SAL-003` sở hữu, RMA chỉ gọi `Order.ChuyenKetThuc` (BR-002) |
| ~~`GetRevenueReportAsync`~~ | — | — | — | 🚫 **KHÔNG TỒN TẠI** — báo cáo thuộc `REP-001`/`REP-002` (BR-020) |

**DTO chính** (rút gọn; đủ ở `modules/Sales/eCommerce.Sales.Application.Contracts/OrderReturnDtos.cs`). Mọi trạng thái trả bằng **tên**, không phải số.

```csharp
public class CreateOrderReturnInput
{
    public Guid OrderId { get; set; }
    public Guid WarehouseId { get; set; }                                // kho nhận hàng hoàn
    public string ReasonCode { get; set; } = default!;                   // bắt buộc, ≤ 64; một trong năm mã ở §5.1 (server chưa kiểm danh mục, §15.3 #11)
    public string? ReasonText { get; set; }                              // ≤ 512; bắt buộc khi ReasonCode = KHAC (hôm nay chỉ Web Admin chặn)
    public string IdempotencyKey { get; set; } = default!;               // bắt buộc, ≤ 256; client sinh, giữ nguyên khi gửi lại (BR-003)
    public List<CreateOrderReturnLineInput> Lines { get; set; } = new(); // ≥ 1 dòng (OrderLineId, Quantity ≥ 1)
}

public class OrderReturnListInput
{
    public int Page { get; set; }              // từ 1, mặc định 1
    public int PageSize { get; set; }          // mặc định 20, trần 200, ngoài khoảng ⇒ 20
    public Guid? OrderId { get; set; }
    public string? Status { get; set; }        // ba bộ lọc trạng thái: mỗi cái đúng một tên
    public string? GoodsStatus { get; set; }
    public string? RefundStatus { get; set; }
    public DateTime? FromUtc { get; set; }     // theo CreationTime của phiếu (UTC), tính cả hai đầu
    public DateTime? ToUtc { get; set; }
}

public class OrderRefundDto                    // một phần tử của OrderReturnDto.Refunds, theo AttemptNo tăng dần
{
    public Guid Id { get; set; }
    public int AttemptNo { get; set; }
    public decimal Amount { get; set; }        // decimal — KHÔNG double
    public string Currency { get; set; }
    public string Status { get; set; }         // Processing | Succeeded | Failed | Unknown
    public string Method { get; set; }         // Manual = hoàn tay | Original = qua cổng
    public string? ProviderCode { get; set; }
    public string? ProviderRefundId { get; set; }   // null ở lần qua cổng Succeeded = cổng không trả mã hoàn
    public string? EvidenceReference { get; set; }  // chỉ có ở lần hoàn tay, lần qua cổng luôn null (D-671)
    public string? FailureCode { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}

public class OrderReturnHistoryDto
{
    public Guid Id { get; set; }
    public string Axis { get; set; }           // Lifecycle | Goods | Refund
    public string FromStatus { get; set; }
    public string ToStatus { get; set; }
    public string ActorType { get; set; }
    public Guid? ActorId { get; set; }
    public string ReasonCode { get; set; }
    public string? ReasonText { get; set; }
    public string CorrelationId { get; set; }
    public long VersionAfter { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
```

**`OrderReturnDto` thêm hai trường ở `W30-3` (`D-680`), có ở mọi đường trả DTO này:**

- `OrderNumber` (`string?`): số của đơn gốc; `null` khi không đọc được đơn. Cả trang chỉ tốn một truy vấn (`OrderReturnService.LaySoDonAsync`).
- `CreationTime` (`DateTime`): lúc tạo phiếu, cùng mốc với bộ lọc `fromUtc`/`toUtc`.

DTO **không** mang tên kho, trạng thái thu tiền của đơn, cờ `RequireGoodsReceipt` hay hạn đổi trả. Hai mục đầu FE đọc từ API có sẵn (§10), hai mục sau là nợ (§15.3 #12, #13).

**Hai cờ hoàn qua cổng của `OrderReturnDto`, độc lập với nhau:**

- `GatewayRefundEnabled`: cờ `Returns.GatewayRefundEnabled` của shop.
- `GatewayRefundAttemptsExhausted`: cổng đã từ chối phiếu này đủ `Returns.MaxRefundAttempts` lần. Tắt cờ của shop hay hoàn tay xen giữa không đổi giá trị này.

FE ẩn nút hoàn qua cổng khi cờ đầu là `false` **hoặc** cờ sau là `true`. Hai cờ không nói gì về trạng thái tiền của phiếu; các điều kiện còn lại ở §10.

### 6.2 REST endpoint

| Method | Route | Permission | Mô tả |
|---|---|---|---|
| `POST` | `/api/v1/order-returns` | `.Return.Request` | tạo yêu cầu trả (idempotent theo `IdempotencyKey`) |
| `POST` | `/api/v1/order-returns/{id}/approve` | `.Return.Approve` | duyệt |
| `POST` | `/api/v1/order-returns/{id}/reject` | `.Return.Approve` | từ chối (**bắt buộc** lý do) |
| `POST` | `/api/v1/order-returns/{id}/cancel` | `.Return.Request` | huỷ phiếu |
| `POST` | `/api/v1/order-returns/{id}/receipt` | `.Return.Receive` | xác nhận **một đợt** hàng về: `receiptRevision` + số luỹ kế + disposition từng dòng |
| `POST` | `/api/v1/order-returns/{id}/refund` | `eCommerce.Payments.Refund` | hoàn tiền qua cổng — tắt mặc định (AQ4). `200` chỉ khi tiền đã ra (`D-670`) |
| `POST` | `/api/v1/order-returns/{id}/refund/manual` | `.Return.RefundManual` | ghi nhận hoàn tay (**bắt buộc** chứng từ + `AttemptNo`) |
| `POST` | `/api/v1/order-returns/{id}/refund/settle` | `.Return.RefundManual` | chốt tiền hoàn, **bắt buộc** lý do |
| `POST` | `/api/v1/order-returns/{id}/close` | `.Return.Approve` | đóng phiếu |
| `GET` | `/api/v1/order-returns/{id}` | `.Return.View` | chi tiết phiếu |
| `GET` | `/api/v1/order-returns` | `.Return.View` | danh sách, tham số query của `OrderReturnListInput` (§6.1): `page`, `pageSize` (mặc định 20, trần 200), `orderId`, `status`, `goodsStatus`, `refundStatus`, `fromUtc`, `toUtc` |
| `GET` | `/api/v1/order-returns/{id}/history` | `.Return.View` | nhật ký (mới nhất trước): `skipCount` (mặc định 0), `maxResultCount` (mặc định 50, trần 200, ngoài khoảng ⇒ 50) |

✅ Cả 12 route có từ `W30-2g`: `src/eCommerce.HttpApi/Controllers/OrderReturnsController.cs`, uỷ quyền 1:1 cho `IOrderReturnAppService`. Mỗi route đòi quyền ở cột trên **và** `eCommerce.Orders.Default` (cấp class). App service gắn `[RemoteService(IsEnabled = false)]` nên không có route quy ước `/api/app/*` thứ hai.

**Lỗi không mang mã nghiệp vụ** (FE không được giả định luôn có `error.code`):

- **`404`:** phiếu không có hoặc thuộc tenant khác, ở cả đường đọc lẫn đường ghi (BR-019). `error.code` rỗng.
- **`400` do dữ liệu gửi lên sai ràng buộc của input:** `[ApiController]` trả `ValidationProblemDetails` (`errors` theo tên trường), **không** có khối `error`. Gồm: thiếu `reasonCode` hoặc `idempotencyKey`, `lines` rỗng, số lượng trả `< 1`, số đã nhận âm, `lyDo` từ chối/huỷ thiếu hoặc ngoài 3–512 ký tự, `lyDo` chốt tiền quá 512, `evidenceReference` quá 128, `soTien` dưới 0,01. Thiếu `receiptRevision`, `attemptNo`, `evidenceReference` hoặc `lyDo` chốt tiền vẫn ra mã nghiệp vụ ở bảng dưới.
- **`400` do bộ lọc trạng thái lạ:** `status`, `goodsStatus`, `refundStatus` chỉ nhận đúng một tên, không phân biệt hoa thường; số (`99`) hoặc danh sách phẩy (`Approved,Rejected`) bị từ chối chứ không bị bỏ qua. Thân lỗi kiểu ABP: `error.validationErrors`, `error.code` rỗng.

`docLoiApi` (`apps/admin-web/lib/api-error.ts`) đọc được cả ba dạng thân lỗi.

**Mã lỗi nghiệp vụ — `eCommerce:Return:*` (do **module Sales** sở hữu — ADR-10)**

> ⚠️ **Hai dải mã (ADR-10):** code đang dùng `eCommerce:Sales:0010` (`PhieuTraKhongHopLe`) và `:0011` (`TraVuotSoDaMua`) (`SalesErrorCodes.cs:14`, `:20`; §32/§34 cũng dẫn `Sales:0010`). **Khái niệm đã có mã `Sales:*` thì dùng lại — cấm khai `Return:*` cho cùng khái niệm** (NFR-012). Mã thật (nếu đã có trong code) ghi ngay trong ô "Mã" (gạch nhãn `Return:*`); nhãn không gạch = mã `Return:*` khai mới, đã khai và map từ `W30-2a` (`0002`, `0005`, `0007`–`0010`, `0012`, `0013`, `0015`) và `W30-2f` (`0016`). **`D-140`:** `0001`/`0004`/`0006`/`0011`/`0014` **không** khai `Return:*` — dùng `eCommerce:Sales:0010` + `lyDo` đúng như code đang ném (guard trong các hàm của `OrderReturn` và `OrderReturnLine.TinhPhanTang`), có E2E khoá (`S14-E8` §32.2, `S14-E19` §34.2). `lyDo` là dữ liệu chẩn đoán, **không** phải hợp đồng. **HTTP (`D-654`):** Host map `Sales:0010` ⇒ **`409`**, `Sales:0011` ⇒ **`400`** từ `W30-2a` (`eCommerceHttpApiHostModule.cs:588-589`). `Order:0001`/`0006`/`0010` **không** map ở WP-30, vẫn ra `403`. Vì vậy FE phân loại lỗi theo `error.code`, **không** theo HTTP. Mã `Return:*` mới phải được map đúng HTTP ghi trong bảng; không map ⇒ ra `403`. Kiểm: TC-49. Tách mã về sau (nếu FE cần phân biệt) ⇒ dòng `D-xx` mới, mã mới thêm cuối dải, đổi `S14-E8`/`S14-E19` + TC-06/TC-21 trong **cùng** PR.

| Mã | HTTP | Khi nào | Thông điệp |
|---|---|---|---|
| ~~`eCommerce:Return:0001`~~ → **`eCommerce:Sales:0010`** *(mã trong code — không khai `Return:0001`)* | `409` (`D-654`) | Chuyển trạng thái **không có** trong bảng §3 | `lyDo` là câu nêu trạng thái cần có; trạng thái hiện tại nằm ở khoá dữ liệu riêng tuỳ guard: `status` (vòng đời), `goods` (hàng), `refundStatus` hoặc `from`/`to` (tiền) — các hàm của `OrderReturn` ở §1 E1 và `OrderReturn.ChuyenTienHoan`; thông điệp người dùng theo code đang trả |
| `eCommerce:Return:0002` | `409` | `UPDATE … WHERE` ảnh hưởng **0 dòng** (`ConcurrencyStamp` lệch), hoặc `23505` ở unique `VersionAfter` của lịch sử (BR-022) hay ở unique `AttemptNo`/`IdempotencyKey`/"một lần đang mở" của `OrdRefunds` (từ `W30-2e`, `SalesConsts.IndexLanHoanTien`) | `Phiếu trả vừa bị thay đổi bởi người khác, vui lòng tải lại.` |
| ~~`eCommerce:Return:0003`~~ → **`eCommerce:Sales:0011`** *(mã trong code)* | `400` (`D-654`) | Số lượng trả **vượt** số đã bán của dòng đơn — **không khai `Return:0003`** | `Số lượng trả vượt số lượng đã mua của SKU {sku}.` |
| ~~`eCommerce:Return:0004`~~ → **`eCommerce:Sales:0010`** + `lyDo` *(mã trong code — không khai `Return:0004`)* | `409` (`D-654`) | Thiếu `ReasonCode` lúc tạo phiếu (hàm dựng `OrderReturn`) hoặc lý do lúc từ chối/huỷ (`TuChoi`, `Huy`); thiếu `Disposition` (`OrderReturnLine.TinhPhanTang`); `ReceiptRevision` sai, đợt nhận mà mọi `delta = 0` (`OrderReturn.NhanHang`); `AttemptNo` sai (`OrderReturnService.LaGuiLaiLanHoan`), chứng từ dài quá 128 ký tự (`OrderRefund.ChuanHoaChungTu`), thiếu lý do chốt tiền hoàn (`OrderReturn.ChotTienHoan`). Qua API v1, thiếu `reasonCode`, thiếu lý do từ chối/huỷ và chứng từ quá dài bị chặn trước đó bằng `400` không có mã (đầu §6.2). Thiếu actor: phiếu chưa có guard riêng, thao tác nào chuyển trục 4 của đơn thì `Order.Chuyen` NÉM `eCommerce:Order:0004` khi nhân viên không có `ActorId` | `Thao tác này cần lý do và người thực hiện hợp lệ.` |
| `eCommerce:Return:0005` | `409` | Ngoài cửa sổ đổi trả **hoặc** đơn chưa giao | `Đơn hàng không còn trong thời hạn đổi trả.` |
| ~~`eCommerce:Return:0006`~~ → **`eCommerce:Sales:0010`** *(mã trong code — không khai `Return:0006`)* | `409` (`D-654`) | Phiếu ở trạng thái **hấp thụ** (các hàm của `OrderReturn` ở §1 E1). Ngoại lệ: gửi lại đúng đợt nhận cuối cùng nội dung ⇒ `NhanHang` trả kết quả cũ, 0 ghi (§5.1) | `lyDo` nêu phiếu đã kết thúc (`Huy`, `Dong`, `GhiNhanHoanTien`) hoặc trạng thái cần có (`Duyet`, `TuChoi`, `NhanHang`); **không** gợi ý tạo phiếu mới (đơn hấp thụ ⇒ tạo phiếu luôn NÉM — `D-135`, `D-609`) |
| `eCommerce:Return:0007` | `409` | Số tiền hoàn **vượt** phần còn lại của phiếu hoặc của số đã thu (so **minor units**), kể cả khi vượt vì lần hoàn khác vừa chen vào (`D-667`) | `Số tiền hoàn vượt số tiền đã thu của đơn.` Ca chen nhau: `Có lần hoàn khác vừa ghi vào giao dịch này, tải lại để xem số còn hoàn được.` |
| `eCommerce:Return:0008` | `409` | Chưa thu được tiền (`PaymentStatus = Unpaid`) mà hoàn **qua cổng** | `Đơn chưa thu tiền, không thể hoàn qua cổng thanh toán.` |
| `eCommerce:Return:0009` | `502` | **Chưa rõ hoặc chưa ghi được** kết quả (`D-670`). Cổng lỗi/timeout, hoặc từ chối không kèm mã ⇒ **commit** `Unknown` rồi mới ném; ghi kết quả hỏng ⇒ lần hoàn giữ `Processing`, không gọi lại cổng (§12) | `Chưa xác định được kết quả hoàn tiền, hệ thống sẽ đối soát. Không hoàn lại.` |
| `eCommerce:Return:0010` | `400` | Hoàn **qua cổng** khi phiếu đã đủ `MaxRefundAttempts` lần `Failed` qua cổng; hoàn tay không ra mã này (`D-657`) | `Đã vượt số lần thử hoàn tiền qua cổng, hãy ghi nhận hoàn tay có chứng từ.` |
| ~~`eCommerce:Return:0011`~~ → **`eCommerce:Sales:0010`** *(mã trong code — không khai `Return:0011`)* | `409` (`D-654`) | **Đóng** phiếu khi hàng chưa `Received`/`Waived`, **bất kể** `RequireGoodsReceipt` (kể cả `NotReturned`, Q20; code đã chặn đủ từ `W30-2d`, `OrderReturn.Dong`); **hoàn tiền** khi hàng chưa nhận đủ mà `RequireGoodsReceipt = true`, hoặc khi `NotReturned` bất kể cờ (§3.3 #2, `D-656`; hoàn tay chặn đủ từ `W30-2e`, `OrderReturn.KiemHangTruocKhiHoan`) | `lyDo`: hàng chưa được xử lý tại kho |
| **`eCommerce:Sales:0010`** + `lyDo` *(dùng lại; ✅ từ `W30-4`, `D-681`)* | `409` | Hoàn tay hoặc qua cổng khi phiếu còn `Requested`, **bất kể** `RequireGoodsReceipt` (§3.3 #2, #7) | `lyDo`: phiếu chưa được duyệt |
| **`eCommerce:Sales:0010`** + `lyDo` *(dùng lại; đóng: có từ `W30-2d`; hoàn tay và chốt tiền: từ `W30-2e`; hoàn qua cổng: từ `W30-2f`)* | `409` (`D-654`) | Hoàn tiền, chốt tiền hoàn hoặc đóng **phiếu cũ sai tiền** (§3.1) — chờ người ký G2 (AQ7) | `lyDo`: số tiền của phiếu cũ chưa được duyệt lại |
| `eCommerce:Return:0012` | `409` | Đóng phiếu khi `RefundStatus ∉ {Succeeded, NotRequired}`; huỷ phiếu khi đang hoàn/đã hoàn | `Hoàn tiền chưa ngã ngũ, chưa thể đóng phiếu.` |
| `eCommerce:Return:0013` | `400` | Hoàn tiền tay **thiếu** chứng từ | `Hoàn tiền thủ công bắt buộc có chứng từ.` |
| ~~`eCommerce:Return:0014`~~ → **`eCommerce:Sales:0010`** + `lyDo` *(mã trong code, `OrderReturnAppService.NhanHangAsync` — không khai `Return:0014`)* | `409` (`D-654`) | `Disposition` không hợp lệ cho dòng. Chỉ nhận đúng một tên, không phân biệt hoa thường; số hoặc danh sách phẩy cũng ra mã này | `Phân loại hàng hoàn không hợp lệ cho dòng {lineId}.` |
| `eCommerce:Return:0015` *(mới)* | `409` | Hoàn qua cổng khi `Returns.GatewayRefundEnabled = false` — chờ người ký G2 (AQ4) | `Chưa bật hoàn tiền qua cổng, hãy ghi nhận hoàn tay có chứng từ.` |
| `eCommerce:Return:0016` *(`D-670`; ✅ từ `W30-2f`, `eCommerceHttpApiHostModule.cs:599`)* | `409` | Cổng **từ chối rõ**, có mã phản hồi: **commit** `Failed` + `FailureCode` rồi mới ném, kèm `returnId`, `attemptNo`, `failureCode`. Job đối soát ghi `Failed` thì không ném | `Cổng thanh toán từ chối, tiền chưa ra. Tải lại phiếu để thử lại hoặc ghi nhận hoàn tay có chứng từ.` |
| `eCommerce:Payment:0011` *(module chủ `PaymentHub`; ✅ từ `W30-2e`, `PaymentErrorCodes.cs:86`)* | `409` | Hoàn tay hoặc qua cổng khi giao dịch gốc còn dòng `PayRefunds` `ChoXacNhan`/`KhongXacDinh` (`PaymentRefund.cs:23-37`), kiểm sau khi giành khoá `payments:refund:{paymentTransactionId}` (`D-657` (4)) | `Giao dịch còn một khoản hoàn chưa rõ kết quả. Cần người đối chiếu với cổng thanh toán trước khi hoàn tiếp.` |
| `eCommerce:Payment:0012` *(`D-665`; module chủ `PaymentHub`; ✅ từ `W30-2e`, `PaymentErrorCodes.cs:92`)* | `409` | Hoàn tay hoặc qua cổng khi đơn có **hơn một** giao dịch đã thu, kể cả khi một giao dịch đã hoàn hết (`PaymentRefundPort.GetRefundableAsync`); 0 ghi. `Payment:0010` giữ nghĩa cũ, không map | `Đơn có nhiều hơn một giao dịch đã thu, không xác định được hoàn vào giao dịch nào. Cần người đối chiếu các giao dịch của đơn.` **Không** gợi ý "chốt tiền hoàn": shop vẫn nợ khách |

**Mã lỗi dùng LẠI (cấm định nghĩa bản thứ hai — bài học `XC-003` F1):**

| Mã | Thuộc | Dùng ở đây khi |
|---|---|---|
| `eCommerce:Order:0001/0002/0004/0006` | **`SAL-003`** (`sal-003:596-601`) | trục 4 chuyển sai / 0 dòng / thiếu actor / trạng thái hấp thụ. RMA **không** bọc lại thành mã riêng. HTTP `403` (không map ở WP-30 — `D-654` (4)) |
| `eCommerce:Order:0010` | **`SAL-003`** (`sal-003` §6.2) | gọi đường trả hàng cũ: `RequestReturnAsync`/`ApproveReturnAsync` (`D-652`, CR-3 — [sal-003 §3.2](sal-003-state-machine-4-truc.md)); `TraHangAsync` (§1 A7, `D-653`). Cả hai đã ký `D-658`, code ở `W30-2b`. HTTP `403` |
| `eCommerce:Messaging:0001` | **`XC-002`** (`MessagingErrorCodes.cs:14`; Host đã map `409`) | cùng `IdempotencyKey` nhưng **khác** `PayloadHash` (E15) |
| `eCommerce:Lock:0001` | **`XC-003`** (`XC-003:314`) | không giành được khoá (BR-017) |
| `eCommerce:Money:0001…0005` | **`XC-001`** (`XC-001:243-247`) | lỗi tính tiền/phân bổ khi lộ ra qua app service. `0001` (Host map `400`): giao đơn có khách mà tiền tệ khác `VND` (BR-023, `D-664`); hoàn tay mà phiếu và giao dịch đã thu khác tiền tệ (từ `W30-2e`) |
| `eCommerce:Payment:0002` | **`PaymentHub`** (`PaymentErrorCodes.cs:25`) | **không ra tới client của phiếu trả** (`D-667`). Lần hoàn khác chen vào giữa lúc Sales đọc số còn hoàn được và lúc port giữ khoá giao dịch ⇒ port ném mã này, Sales đổi thành `Return:0007` `409`, 0 ghi, cho cả hoàn tay lẫn qua cổng (`OrderReturnAppService.DichLoiVuotTranGiaoDichAsync`). Mã gốc không map, API hoàn tiền của `PAY-001` vẫn ra `403` |
| `eCommerce:Inventory:0002` | **`Inventory`** (`InventoryErrorCodes.cs:18`) | kho nhận không có hoặc đã ngừng dùng, kèm `lyDo`. Nhận hàng: ✅ đã có (`CustomerReturnGateway.cs:95-99`). Tạo và duyệt phiếu: ✅ từ `W30-4` (`D-682`). HTTP `403` (không map, như `Order:*`) |
| `eCommerce:Payment:0001` | app (`eCommerceConsts.cs:85`) | chữ ký callback hoàn tiền **không hợp lệ** |

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

✅ Có code từ `W30-2e`: khai ở `modules/Sales/eCommerce.Sales.Application.Contracts/Events/OrderReturnEtos.cs`, phát ở `OrderReturnEventPublisher`. **Trường chung của cả 6 ETO do RMA phát** (`OrderReturnEtoBase`, `BR-XC-002-020`): `EventId` (trùng dòng `OrdReturnHistory` của lần đổi đó), `OccurredOn`, `ReturnId`, `OrderId`, `TenantId`, `ChannelCode`, `AggregateVersion` (= `OrdReturns.Version`), `CorrelationId` (cắt 64 ký tự, cùng giá trị đã ghi ở phiếu, lịch sử phiếu và lịch sử đơn — `D-666`). Cột "Trường riêng" chỉ ghi phần thêm. `Lines[]`, trừ ở `OrderReturnReceivedEto`, gồm `OrderLineId`, `Sku`, `Quantity`, `RefundAmount` (đã gồm thuế).

| ETO | Khi nào phát | Trường riêng | Ai tiêu thụ | Ordering | Handler idempotent? |
|---|---|---|---|---|---|
| `OrderReturnRequestedEto` | `→ Requested` | `Lines[]`, `ReasonCode` (mã lý do trả hàng; không mang lý do tự do vì có thể chứa PII) | `Notifications` (`NOT-*`), `EInvoiceHub` (thông báo), `SAL-003`-consumer (nếu cần) | **ảnh trạng thái** theo `(ReturnId, Lifecycle)`: phiên bản không lớn hơn bản đã áp ⇒ bỏ qua | ✅ khoá `Return:{returnId}:Requested` |
| `OrderReturnApprovedEto` | `→ Approved` | như trên + `ApprovedBy`, `RefundExpectedAmount` | `Notifications`, `Inventory` (chuẩn bị nhận), `ACC-001` | ảnh trạng thái, như trên | ✅ khoá `Return:{returnId}:Approved` |
| `OrderReturnRejectedEto` | `→ Rejected` | `Lines[]`, `ReasonCode` = `TU_CHOI_TRA` (mã của thao tác từ chối, **không** phải lý do trả hàng) | `Notifications`, `REP-001` | ảnh trạng thái, như trên | ✅ |
| `OrderReturnReceivedEto` *(**thông báo**)* | `Goods → Received` **hoặc** `PartiallyReceived` (mỗi đợt nhận) | `WarehouseId`, `ReceiptRevision`, `Lines[]` = **mọi** dòng của phiếu (`OrderLineId`, `Sku`, `ReceivedQuantity` luỹ kế, `Disposition`) | `Notifications`, `REP-001`. **`Inventory` KHÔNG ghi sổ từ ETO này** — nhập kho đi qua cổng đồng bộ `ICustomerReturnGateway` (ADR-06, `D-132`, §7.4); một đường ghi sổ thứ hai sẽ vượt qua unique `(TenantId, ReferenceLineId, MovementType)` | **ảnh trạng thái** (số luỹ kế) theo `(ReturnId, Goods)`, cùng luật | ✅ khoá `Return:{returnId}:Received:{receiptRevision}` |
| `OrderReturnedEto` ⭐ | `→ Closed` (trục 4 đã `Returned` từ lúc nhận đủ hàng) | `ClosureKind = Returned`, `RefundedAmount`, `RefundCurrency`, `TaxRefundedAmount`, `Lines[]` | **`REP-001`** (ghi **âm** — kế hoạch; `D-48`: báo cáo hiện **chưa** trừ trả hàng), `EInvoiceHub` (điều chỉnh hoá đơn — `EINV-003`), `ACC-001`, `REC-002`. *Đảo điểm/công nợ khách **không** đi bằng ETO*: Sales gọi `ILoyaltyEarnGateway` cùng UoW (`D-490`, BR-023) | **khoản phát sinh**: chỉ chống trùng theo khoá, **cấm** bỏ qua vì phiên bản nhỏ hơn | ✅ **bắt buộc**: `ReturnId` **KHÔNG được thiếu** (khoá chống trùng của mọi consumer) |
| `RefundIssuedEto` | mỗi lần hoàn (`OrdRefunds`) `→ Succeeded` | `RefundId` (= `OrdRefunds.Id`), `Amount`, `Currency`, `Method` (`Manual`/`Original`), `ProviderRefundId` (`null` khi hoàn tay) | `REP-001`, `ACC-001`, `REC-001`, `Notifications` | **khoản phát sinh**, cùng luật: mỗi sự kiện mang tiền của **một** lần hoàn | ✅ khoá `Refund:{refundId}:Succeeded` |
| `OrderStatusChangedEto` | mỗi lần đổi **trục 4** | *(do **`SAL-003`** phát — RMA **không** phát trực tiếp)* | `REP-001`, `Notifications`, `REC-001` | ✅ | ✅ |

> 📌 **Kế thừa bắt buộc từ `XC-002`:** ETO **phải** mang `AggregateId` + `AggregateVersion` + `CorrelationId` (`XC-002` D6, `:58`;
> BR-003 ở `XC-003` §7) và **phải** phát qua `IDistributedEventBus` với `useOutbox: true` **trong** UoW (`XC-002` BR-001).
> 📌 **Loại sự kiện (khuôn `D-628`):** 6 ETO do RMA phát đều là **thông báo** — implement `INotificationEvent`
> (`shared/eCommerce.Kernel/Events/INotificationEvent.cs:31`), mọi trường là cột ghi cùng transaction, mất sự kiện không mất dữ liệu. Bên nhận nào ra
> quyết định tiền (`REP-001`, `ACC-001`, `EINV-003`) phải tự có đường đọc lại: nợ có chủ của từng bên (`D-538`).
> 📌 Huỷ phiếu và chốt tiền hoàn **không** có ETO riêng. Chưa có bên nhận nào cho 6 ETO; thao tác trên phiếu trả vẫn chưa nối `IIdempotencyGuard` (F7).
> 📌 **Luật cho bên nhận (`D-668`):** `AggregateVersion` là bộ đếm **chung mọi trục** của phiếu, chỉ tăng nhưng **có khoảng trống** (một lần hoàn tăng 2; huỷ, chốt tiền
> tăng mà không phát). Khoảng trống không có nghĩa là mất sự kiện, **cấm** đẩy DLQ vì nó; phát hiện mất sự kiện dựa vào đường đọc lại của từng bên nhận (`D-538`).
> Luật liền mạch của `OrderStatusChangedEto` (trục của đơn) giữ nguyên. Kiểm hành vi bên nhận là việc của WP có bên nhận đầu tiên.
> ⚠️ **Ghi nhận chéo:** `ChannelOrderPulledEto` (`modules/ChannelHub/eCommerce.ChannelHub.Application.Contracts/Events/ChannelEvents.cs:17-30`)
> **thiếu** `CorrelationId`/`AggregateVersion` — cùng loại nợ đã ghi ở `chn-004` F3 (F9); `SAL-006` **không** lặp lại lỗi này.

### 7.2 Sự kiện / webhook nhận vào (đều là **biên vào phải idempotent**)

| Nguồn | Loại | Xác thực | Chống trùng bằng | Nếu xử lý lỗi | Thứ tự đến |
|---|---|---|---|---|---|
| **Sàn TMĐT** (yêu cầu trả của sàn — `SAL-005`) | `webhook` | chữ ký HMAC **nếu sàn có** (`XC-002` §7.2) | `InboxRecords` khoá `Webhook:{channelCode}:{shopId}:{partnerReturnId}` | vào **DLQ** + retry nhịp sau; **KHÔNG** rollback dữ liệu đã ghi | ✅ có thể sai ⇒ `AggregateVersion` |
| **Vận đơn hoàn về** — `ShipmentReturnedEto` (`SHP-002`) | `distributed event` | nội bộ (đã qua outbox) | `IIdempotencyGuard` khoá `SHP:{tenantId\|host}:{providerCode}:{trackingCode}:Returned` (bản ghi ở host, §7.3) — ✅ có code từ `W30-2h` (`OrderShipmentReturnedHandler`) | Lỗi tất định ⇒ **một dòng DLQ** rồi kết thúc, đơn không đổi, sự kiện sau vẫn chạy: không có đường đi (lý do `Khac`), hoặc cùng khoá mà `OrderId` khác (lý do `XungDotPayload`, mô tả nêu `eCommerce:Messaging:0001`, `D-674`). Ghi DLQ hỏng, lỗi DB, xung đột phiên bản, guard báo đang xử lý (`Messaging:0002`) ⇒ NÉM để thử lại; **không** nuốt lỗi | ✅ tính theo trạng thái **đơn** (bảng dưới) |
| **Kết quả hoàn tiền** (callback cổng, nếu cổng có) | `webhook`/`IPN` | **chữ ký** (`IPaymentProvider.VerifyWebhookAsync`, `IPaymentProvider.cs:76`) | `OrdRefunds` UNIQUE `(TenantId, ProviderCode, ProviderRefundId)` | DLQ + **đối soát** `querydr` | ✅ |
| **Job đối soát hoàn tiền** | `schedule` | nội bộ | `InboxRecords` khoá `RefundReconcile:{tenantId}:{windowEndUtc:O}` — ✅ có code từ `W30-2f` (`ReturnRefundReconcileJob`) | Lỗi ở một dòng ⇒ log `Error`, các dòng khác chạy tiếp, nhịp sau làm lại dòng đó; không DLQ | ❌ (job tự xác định cửa sổ) |
| **Consumer nội bộ** | `distributed event` | không (đã qua outbox) | `InboxRecords` khoá `{EventType}:{AggregateId}:{Axis}:{Version}` | DLQ + retry | ✅ dùng `AggregateVersion` |

**`ShipmentReturnedEto` ⇒ đơn tới `ReturnConfirmed`** (`D-651`, khớp `SHP-002` §7.1/`TC-32`; chờ người ký G2). Đường đi tính từ trạng thái hiện tại của **đơn**, cấm dùng `FromStatus` của sự kiện; mọi bước trong **một** UoW, mỗi bước 1 dòng lịch sử, tác nhân `SystemJob`; 0 cạnh mới (`OrderStateMachine.cs:119`, `:123`, `:158-159`); 0 phiếu trả, 0 chứng từ kho, 0 tiền.

**Thứ tự xét** (một đơn có thể khớp nhiều hàng): (1) trục 1 đã `ReturnConfirmed`/`Returned` ⇒ bỏ qua; (2) đơn đã kết thúc (`IsCancelled`, hoặc trục 4 ∈ `Returned`/`ReturnRejected`/`Cancelled`) ⇒ DLQ, dù trục 1 còn `AwaitingPickup`/`OutForDelivery` (vd đã trả hết bằng đường cũ A7); (3) mới tính đường đi. Xét (3) trước thì `Order.Chuyen` NÉM `Order:0006` và bị hiểu nhầm là lỗi thử lại được.

| Đơn đang ở | Handler làm |
|---|---|
| `AwaitingPickup` | `→ OutForDelivery → Returning → ReturnConfirmed` |
| `OutForDelivery`, `DeliveryFailed` | `→ Returning → ReturnConfirmed` |
| `Returning` | `→ ReturnConfirmed` |
| `ReturnConfirmed`, `Returned` | bỏ qua, log `Information`, 0 ghi |
| trạng thái khác (chưa `AwaitingPickup`, `Delivered`, đơn đã kết thúc) hoặc không thấy đơn | không có đường đi ⇒ một dòng DLQ, đơn không đổi |

Mất sự kiện này thì đơn đứng ở trạng thái cũ, không sai kho hay tiền; đường bắt kịp chưa có — nợ **chặn release**, chủ BA `SAL-003` + ARCH (`D-651` (5)).

**Vận hành — dòng DLQ `XungDotPayload` của `ShipmentReturnedEto`** (`D-674` (3)): phải tra vận đơn đó thuộc đơn nào **trước khi** phát lại. Phát lại khi bản ghi guard của đơn đầu còn hiệu lực (7 ngày, `IdempotencyGuard.cs:53`) chỉ sinh thêm một dòng DLQ. Quá 7 ngày, guard coi như sự kiện mới và áp thẳng vào đơn ghi trong sự kiện: nếu vận đơn không thuộc đơn đó, đơn bị chuyển sai sang `ReturnConfirmed`.

> 🚨 **Ràng buộc cứng kế thừa `SHP-002`:** `ShipmentReturnedEto` **chỉ** được coi là "hàng đã về" khi
> `StatusSource ∈ {Reconciliation, Manual}` **và** có `ConfirmedAtUtc` (`ShipmentDeliveryEtos.cs:83-84`; `shp-002:634`, D1 ở `:66`, CHECK ở `:400`).
> Webhook đơn thuần **không đủ** — GHTK **không có HMAC** (`rep-001:733-735`). Nếu thiếu `ConfirmedAtUtc` ⇒
> **từ chối có ghi vết** (không im lặng, không tự đoán).

### 7.3 Gọi API ra ngoài

| NCC | Endpoint (base URL) | Auth | Timeout | Retry | Nếu thất bại |
|---|---|---|---|---|---|
| Cổng thanh toán (VNPay/MoMo/payOS…) — **qua** `IPaymentRefundPort`, **không** gọi trực tiếp từ Sales | ✅ `VnPayPaymentProvider.RefundAsync` **đã cài đặt** (`VnPayPaymentProvider.cs:235`, §17/§20); ✅ phần qua cổng của port cho Sales từ `W30-2f` (`PaymentRefundPort.ExecuteAsync`). Endpoint thật lấy từ cấu hình + tài liệu NCC — **chưa xác minh** | chữ ký theo từng cổng (đã có thuật toán cho VNPay ở `VnPayPaymentProvider.cs:126-128`) | **10 s** (hằng số trong port) | ❌ **CẤM** retry tự động khi timeout (ADR-08) — chỉ **đối soát** | Chưa rõ, gồm cả từ chối **không kèm mã** ⇒ commit `RefundStatus = Unknown`, NÉM `eCommerce:Return:0009` + job đối soát. Từ chối **có mã** ⇒ commit `Failed`, NÉM `eCommerce:Return:0016` (`D-670`). Đường này tắt mặc định — chờ người ký G2 (AQ4) |
| Tra cứu trạng thái hoàn tiền (`querydr`) | như trên | như trên | 10 s | **Một lần mỗi nhịp** job (15 phút), không thử lại trong nhịp: nhịp sau chính là lần thử lại, lặp tới khi có kết luận (`D-671`) | giữ `Unknown`; quá 24 giờ ⇒ cảnh báo vận hành (§3.3 #5). `PayRefunds` đã có kết luận ⇒ 0 lời gọi cổng. Hôm nay câu trả lời của cổng **chỉ vào log**, chưa suy ra kết quả: chưa xác minh cổng báo "đã trả tiền hoàn" bằng trường nào |

> 📌 **`SAL-006` KHÔNG gọi NCC nào trực tiếp.** Mọi tương tác cổng nằm sau port của PaymentHub (ADR-07) — vì vậy bảng trên
> **cố ý ngắn**: các cổng cụ thể thuộc tài liệu của `PaymentHub`. ⚠️ **Chưa kiểm chứng:** đặc tả endpoint/`vnp_Command=refund`
> của VNPay: code đã cài đặt (`VnPayPaymentProvider.cs:235`) nhưng **chưa** có tài liệu NCC trong repo để đối chiếu ⇒ phải xác minh **trước** khi bật production (câu `NCC`, §14.4).

**Idempotency key (bảng hợp nhất — nguồn sự thật duy nhất)**

| Đối tượng | Cách sinh khoá | ⚠️ Lưu ý |
|---|---|---|
| Tạo phiếu trả (API) | `Return:Request:{tenantId}:{orderId}:{idempotencyKey}` (`idempotencyKey` do **client** cấp, **bắt buộc**) | **Cấm** `Guid.NewGuid()` mỗi lần gọi. Client retry **phải** dùng **cùng** khoá |
| Webhook yêu cầu trả của sàn | `Webhook:{channelCode}:{shopId}:{partnerReturnId}` | Nếu sàn **không** có id ⇒ dùng `(returnSn, eventType, occurredOn)` + ghi rõ rủi ro (kế thừa `XC-002` §7.3) |
| `ShipmentReturnedEto` | `SHP:{tenantId\|host}:{providerCode}:{trackingCode}:Returned` | Khuôn `OrderCodAdjustmentHandler`: bản ghi `MsgIdempotencyRecords` nằm ở host (`TenantId` null) nên khoá phải mang tenant; ghi cùng transaction với đơn; nội dung so trùng chỉ gồm `OrderId`. ETO **không có** `EventId`. Inbox ABP chỉ so message id, mà id này đổi mỗi lần phát lại (`XC-002` D3), nên khoá này là hàng rào chống trùng |
| Nhận hàng về (API) | `Return:Receipt:{tenantId}:{returnId}:{receiptRevision}`; số chứng từ kho `TH-{ReturnNumber}-{receiptRevision}` (nhánh `Restock`) và `TH-{ReturnNumber}-{receiptRevision}-L` (nhánh hàng lỗi) — `D-139` | `receiptRevision` client cấp, **bắt buộc**, đúng `LastReceiptRevision + 1` (null ⇒ 1), lưu ở cột nullable `OrdReturns.LastReceiptRevision` + `RowVersion` phiếu (`D-137`, §5.1): `rev == last + 1` ⇒ áp; `rev == last` ⇒ phát lại — số luỹ kế gửi lên == số đang lưu ⇒ trả DTO hiện tại, 0 ghi, khác ⇒ NÉM (không trả "thành công" khi kho đã bỏ qua); `rev < last` hoặc `rev > last + 1` ⇒ NÉM. Mỗi đợt tối đa hai chứng từ (một mỗi nhánh, cùng một UoW, `Restock` trước `-L` sau — BR-012, `D-139`); phát lại `rev == last` cùng nội dung ⇒ 0 lời gọi cổng, và idempotent theo số ở cổng là hàng rào thứ hai (mỗi số chỉ thuộc một nhánh). ✅ Có code từ `W30-2c` (F17 đã sửa, §36); thế nào là "phát lại khớp" ở §5.1. Riêng khoá `Return:Receipt:…` vẫn là kế hoạch (F7), cột này **không** thay nó |
| **Gọi cổng hoàn tiền** | `Refund:{tenantId}:{returnId}:{attemptNo}` — sinh **một lần** ở lần thử đầu, **lưu** vào `OrdRefunds.IdempotencyKey` | ⭐ **Khoá phải ổn định qua retry** (`XC-002` BR-007, `:786`). Lần thử mới ⇒ `attemptNo + 1` ⇒ **khoá mới** (có **chủ ý**, vì là giao dịch **khác**). `attemptNo` do **client** gửi, đúng `last + 1`; gửi lại số cũ ⇒ NÉM `Sales:0010`, 0 lời gọi cổng (`D-670`). ✅ Có code từ `W30-2f` |
| Hoàn tay (API) | cùng khuôn `Refund:{tenantId}:{returnId}:{attemptNo}`, `attemptNo` do **client** gửi | Đúng `last + 1` ⇒ ghi; đúng số `last`, cùng nội dung (số tiền sau làm tròn + chứng từ) ⇒ trả kết quả cũ, 0 ghi; còn lại ⇒ NÉM `Sales:0010` + `lyDo` (TC-52). ✅ Có code từ `W30-2e`. Lần hoàn tay **không** tính vào `MaxRefundAttempts` |
| Job đối soát | `RefundReconcile:{tenantId}:{windowEndUtc:O}` | **Cấm** dùng `DateTime.Now` làm khoá (`XC-002` §7.3) |
| Job hết hạn phiếu trả | `ReturnExpire:{tenantId\|host}:{ngày UTC, yyyy-MM-dd}` — ✅ có code từ `W30-2h` (`ReturnOverdueJob`) | Mỗi tenant **một lượt mỗi ngày UTC**, dù worker chạy mỗi giờ. Phiếu quá hạn sau lượt đó, hoặc bị lỗi trong lượt đó, chờ lượt của ngày sau: trễ tối đa khoảng 24 giờ |

### 7.4 Lời gọi đồng bộ chéo module (hợp đồng `*.Application.Contracts`, cùng UoW — không qua ETO)

| Hướng (module chủ lời gọi → module chủ dữ liệu) | Hợp đồng | Mốc / điều kiện | Chống trùng | Nếu ném |
|---|---|---|---|---|
| `Sales` → `Loyalty` | `ILoyaltyEarnGateway.GhiNhanDiemDonHangAsync` (`B1`) — ✅ có từ `W30-2d` (§36) | lần chuyển trục thực hiện `→ Delivered` của đơn có `CustomerId`; `tienHang = Subtotal − DiscountTotal`, `diemSuDung = noTang = 0`, `nguon = "ORD:{Number}"` (`D-133`, `D-490`) | dấu `OrdOrders.CustomerLedgerPostedAtUtc` do Sales giữ; unique `LoyLedgerEntries` là lớp hai | chuyển `Delivered` rollback (fail-closed); qua inbox ⇒ retry → DLQ |
| `Sales` → `Loyalty` | `ILoyaltyEarnGateway.GhiNhanDaoDiemTraHangAsync` (`B2`) — ✅ có từ `W30-2d` (§36) | đóng phiếu trả, `CustomerLedgerPostedAtUtc ≠ null`; tham số ở BR-023 | `Closed` hấp thụ + unique `LoyLedgerEntries` | đóng phiếu rollback |
| `Sales` → `Inventory` | ✅ **đã có** từ `W30-2c` (§36). `ICustomerReturnGateway.NhapHangKhachTraAsync` (nhánh `Restock`, chữ ký không đổi) và `NhapHangLoiKhachTraAsync` (nhánh hàng lỗi, cùng tham số, số chứng từ phải kết thúc bằng `-L`; 0 enum mới, 0 migration — `D-132`) — `ICustomerReturnGateway.cs:24-42`. Sales truyền số chứng từ theo revision, số lượng = delta, gộp theo SKU (`KeHoachNhapHangTra.Lap`). Hai lời gọi **cùng UoW**, `Restock` trước, hàng lỗi sau (`D-139`) | mỗi đợt nhận hàng (phần tăng thêm): lời gọi `Restock` khi có dòng `Restock` `delta > 0`; lời gọi hàng lỗi khi có dòng `Damaged`/`ReturnToSupplier` `delta > 0`; không bao giờ gọi với chứng từ rỗng | **mỗi nhánh một số chứng từ**: `TH-{ReturnNumber}-{receiptRevision}` (`Restock`) và `TH-{ReturnNumber}-{receiptRevision}-L` (hàng lỗi), mỗi chứng từ một lần `GhiSoAsync` (`D-139`; dài > 64 ⇒ NÉM); chứng từ `-L` giữ nguyên tử `D-132` (cặp `CustomerReturn` + `DamagedIn` mỗi dòng); trong mỗi chứng từ gộp delta cùng SKU (unique `(TenantId, StockDocumentId, Sku)`, `InventoryDbContextModelCreatingExtensions.cs:166-168`); + unique `(TenantId, Number)` (`:110`) + `(TenantId, ReferenceLineId, MovementType)`. Cổng coi chứng từ đã có là gọi lại, nên **cấm** hai lời gọi cùng số trong một đợt (TC-45 (vi)); riêng số `-L` đã thuộc chứng từ **không** phải hàng lỗi ⇒ NÉM `eCommerce:Inventory:0024` (`CustomerReturnGateway.cs:79-86`) | lời gọi nào NÉM ⇒ **cả đợt** rollback (chứng từ trước, bút toán, `ReceivedQuantity`, `LastReceiptRevision`) và NÉM ra ngoài; **cấm** `requiresNew`/`isTransactional: false` ở cổng và `NhanHangAsync` |
| `Sales` → `Inventory` (chỉ đọc) | ✅ từ `W30-4` (`D-682`): `ICustomerReturnGateway.KiemKhoNhanAsync(warehouseId)`, dùng chung phép kiểm với hai method nhập kho; 0 route, 0 quyền mới ([SAL-006-arch](SAL-006-arch.md) §3.2) | tạo phiếu: sau nhánh trả phiếu cũ theo khoá chống trùng và các phép kiểm đơn, trước mọi lệnh ghi; duyệt phiếu | không cần, chỉ đọc | kho không có hoặc đã ngừng ⇒ `Inventory:0002` ra nguyên mã, 0 ghi |
| `Sales` → `PaymentHub` | ✅ `IPaymentRefundPort` (§36). Hoàn tay, từ `W30-2e`: `GetRefundableAsync` + `RecordManualAsync`. Qua cổng, từ `W30-2f`: `GetRefundableAsync` + `PrepareAsync` (UoW 1), `ExecuteAsync` (ngoài transaction, đúng một lần), `QueryAsync` (chỉ job đối soát) | mỗi lần hoàn, sau mọi phép kiểm của phiếu; đơn không có giao dịch đã thu ⇒ hoàn tay không ghi gì ở `PaymentHub`, log `Warning`; qua cổng NÉM `Return:0008` | khoá `payments:refund:{paymentTransactionId}` giữ tới hết UoW; `AttemptNo` của phiếu | `Payment:0012`, `Payment:0011`, `Money:0001` (§6.2) ra nguyên mã; `Payment:0002` ⇒ Sales đổi thành `Return:0007` `409` (`D-667`). Mọi ca ⇒ cả lần hoàn rollback. `ExecuteAsync` không ném sau khi đã gửi lệnh: không chắc kết quả ⇒ trả `Unknown` |

> 📌 Mọi đường đưa đơn vào `Delivered` đi qua **một** hàm gọi chuyển trục rồi `B1` (`D-133`): `OrderFulfillmentTransition.ChuyenAsync`, từ `W30-2d`. Hai nơi gọi: `OrderStatusAppService.ChangeFulfillmentStatusAsync`, `DonHangAppService.XacNhanAsync`; TC-38 (vii) quét mã chống lời gọi thứ hai.

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | Mọi chuyển trạng thái phiếu **có** trong bảng §3; chuyển sai ⇒ **NÉM LỖI** | Bảng chuyển trong domain + NÉM `eCommerce:Sales:0010` + `lyDo` (nhãn `0001`, `D-140`) (**TC-06**) |
| 2 | Trục 4 của đơn **chỉ** được ghi qua `Order.ChuyenKetThuc` | BR-002 + **test** chặn setter công khai (**TC-27**) |
| 3 | `Σ Quantity` trả **≤** `OrderLine.Quantity` | `OrdOrderLines.ReturnedQuantity` + **CHECK** (ADR-11) + guard domain ⇒ **TC-04/TC-05** |
| 4 | Số tiền hoàn **≤** số đã thu; `Σ hoàn` khớp `OrdReturns.RefundedAmount` | Guard **minor units** + `OrdRefunds` append-only + **CHECK ở PaymentHub** (đã có từ `S5` — F2). Đơn không có giao dịch đã thu: trần phiếu + chứng từ (BR-009, AQ3) |
| 5 | Hoàn tiền **một phần** bảo toàn tổng | `MoneyAllocator` (ADR-04) + property-based test **TC-15** |
| 6 | Mỗi chuyển trạng thái ⇒ **đúng 1** `OrdReturnHistory` | Ghi trong **cùng** phương thức domain + UNIQUE `(TenantId, ReturnId, Axis, VersionAfter)` |
| 7 | `OrdReturnHistory` **append-only** | Không có phương thức sửa/xoá + review + **test** (**TC-26**) |
| 8 | Hàng trả ⇒ **đúng 1** bút toán kho cho mỗi `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)`; mỗi dòng phiếu trả nhận `> 0` thuộc đúng một dòng chứng từ của nhánh mình (`D-139` (3); `D-132`: dòng chứng từ hàng lỗi `-L` có **hai** bút toán — `CustomerReturn` + `DamagedIn`) | Unique `(TenantId, ReferenceLineId, MovementType)` ở **phía Inventory** (`InventoryDbContextModelCreatingExtensions.cs:240`) + idempotent theo số chứng từ (`TH-{ReturnNumber}-{receiptRevision}` cho `Restock`, `…-{receiptRevision}-L` cho hàng lỗi — mỗi số một nhánh, `D-139`) + **test** (**TC-20**, **TC-34**, **TC-41**, **TC-45**) |
| 9 | Số tiền hoàn **không** tính lại theo cấu hình hiện hành | Snapshot trên `OrdReturnLines` (ADR-03) + **test** (**TC-23**) |
| 10 | Hoàn tiền **không** xảy ra **hai lần** cho một lần thử | `OrdRefunds` UNIQUE `(TenantId, IdempotencyKey)` + UNIQUE `(TenantId, ReturnId, AttemptNo)` |
| 11 | `Succeeded`/`NotRequired`/`Rejected`/`Cancelled`/`Closed` là **hấp thụ** | Guard + NÉM `eCommerce:Sales:0010` + `lyDo` (nhãn `0006`, `D-140`) (**TC-06**) |
| 12 | `Closed` **chỉ** khi **cả hai** trục con ngã ngũ | Guard cạnh 6 (§3.1) + `0011`/`0012` (**TC-21/TC-22**); riêng vế tiền có CHECK `CK_OrdReturns_Dong_TienDaXong` (**TC-53**) |
| 13 | Trạng thái phiếu **cách ly tenant** | `IMultiTenant` + query filter; tenant khác ⇒ `404` (**TC-28**) |
| 14 | Mọi thao tác ghi nằm trong **một** Unit of Work (dữ liệu + lịch sử + outbox) | `XC-002` BR-001 + review + **test** (**TC-25**) |
| 15 | Không có `double`/`float` trong biểu thức tiền | Test reflection (**TC-30**) |
| 16 | Tiền so bằng **minor units**, không `==` | Test + review (**TC-13/TC-16**) |

### 8.2 🚨 Trả lời câu hỏi của `XC-003` D2: *"bỏ khoá đi, DB có chặn không?"*

| Bất biến | Nếu **bỏ Redis lock** | Nếu **bỏ cả tầng ứng dụng** | Kết luận |
|---|---|---|---|
| Trả vượt số đã bán | ❌ không chặn | ✅ **DB chặn**: `CHECK (ReturnedQuantity <= Quantity)` | ✅ **Đạt** |
| Hai lịch sử cho cùng một phiên bản | ❌ | ✅ UNIQUE `(TenantId, ReturnId, Axis, VersionAfter)` | ✅ **Đạt** |
| Tạo 2 phiếu từ 1 yêu cầu | ❌ | ✅ UNIQUE `(TenantId, IdempotencyKey)` | ✅ **Đạt** |
| Gọi cổng hoàn tiền 2 lần cho 1 lần thử | ❌ | ✅ UNIQUE `(TenantId, IdempotencyKey)` trên `OrdRefunds` | ✅ **Đạt** |
| Hoàn lần thứ hai khi lần trước chưa rõ kết quả | ❌ | ✅ UNIQUE có filter `IX_OrdRefunds_TenantId_ReturnId_Open` (§5.1, có từ `W30-2a`) | ✅ **Đạt** |
| **Hoàn tiền vượt số đã thu** | ❌ | ✅ **DB chặn** ở `PayTransactions`: CHECK `RefundedAmount <= Amount` (đã có từ `S5`, F2) khi đơn có giao dịch đã thu. ⚠️ Đơn không có giao dịch đã thu: chỉ có guard tầng ứng dụng (trần phiếu) | ✅ **Đạt ở PaymentHub** cho đơn có giao dịch |
| Nhập kho 2 lần cho 1 `(dòng chứng từ, MovementType)` | ❌ | ⚠️ **KHÔNG** trên bảng Sales — hàng rào ở phía Inventory: **đã có** unique `(TenantId, ReferenceLineId, MovementType)` (`InventoryDbContextModelCreatingExtensions.cs:240`) | ✅ **Đạt ở Inventory** cho cùng chứng từ; chống trùng giữa các chứng từ (đợt nhận) là idempotent theo số chứng từ (§14.4) |

> 📌 Đây là **kết quả trung thực**, không phải "đạt hết": trần hoàn của đơn **không có** giao dịch đã thu (thường là COD) không có hàng rào DB,
> vì `PaymentHub` không có dòng nào để so. Hàng rào trần hoàn và hàng rào kho còn lại nằm ở `PaymentHub` và `Inventory`, cả hai đã có.

### 8.3 Xử lý đồng thời — các tình huống thật

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | 2 nhân viên cùng duyệt 1 phiếu | Khoá theo phiếu `sales:return:{tenantId}:{returnId}` (giữ tới hết UoW) + `ConcurrencyStamp` của phiếu (BR-022) ⇒ 1 thắng. Luồng kia chờ khoá rồi đọc sau commit ⇒ `eCommerce:Sales:0010`; nếu đã nạp phiếu trước lúc bên thắng commit (khoá không che được) ⇒ `eCommerce:Return:0002` (TC-08) |
| 2 | Khách bấm "Gửi yêu cầu trả" 2 lần (double-click) | `IdempotencyKey` + UNIQUE `(TenantId, IdempotencyKey)` ⇒ lần 2 nhánh **A6** (`200` + `AlreadyExists`) |
| 3 | Trả một phần **và** tạo phiếu thứ hai trong lúc phiếu trước còn mở | **KHÔNG được phép** (ADR-11, `D-135`): đơn đã `ReturnRequested`/`ReturnApproved`/`PartiallyReturned` ⇒ phiếu 2 NÉM `Order:0001` (`Order.cs:671`; TC-42). Trả thêm phần còn lại = nhận thêm đợt trong phiếu đang mở (BR-012). `Σ qty ≤ Quantity` (CHECK ở DB) vẫn là hàng rào cuối |
| 4 | Webhook sàn **và** nhân viên cùng tạo phiếu cho cùng đơn | Cùng khoá theo đơn `sales:return:{tenantId}:{orderId}` (ADR-12) ⇒ tuần tự; luồng đến sau thấy đơn đã `ReturnRequested` ⇒ NÉM `Order:0001` (đúng, không im lặng; TC-42); nếu Redis chết thì `RowVersion` của đơn + CHECK `ReturnedQuantity` chặn |
| 5 | 2 lần gọi cổng hoàn tiền song song cho cùng lần thử | Khoá theo phiếu `sales:return:{tenantId}:{returnId}` + UNIQUE `(TenantId, IdempotencyKey)` ⇒ 1 thắng, bên kia NÉM `Sales:0010` và không gửi lệnh nào. ⚠️ **Nếu Redis chết**: UNIQUE **vẫn** chặn ⇒ **không** hoàn 2 lần |
| 6 | Timeout gọi cổng **rồi** có người bấm "hoàn tiền lại" | **BỊ CHẶN**: `RefundStatus = Unknown` **không** có cạnh nào tới `Processing` (chỉ `Failed` mới đi tiếp — §3.3 cạnh 7) |
| 7 | Job đối soát chạy chồng trên 2 instance | Khoá `ecommerce:messaging:job:{jobName}:{tenantId}` (`XC-003` §5) + `InboxRecords` khoá theo cửa sổ; job định kỳ dùng **`SkipIfBusy` + log + metric** (BR-017) |
| 8 | Sự kiện thông báo `OrderReturnReceivedEto` đến **sai thứ tự** (gửi lại bản cũ) — consumer **không** ghi kho | `AggregateVersion` theo `(ReturnId, Goods)`: `version <= AppliedVersion` ⇒ **bỏ qua có log + metric**; lớn hơn ⇒ nhận, kể cả khi có khoảng trống, **không** đẩy DLQ (`D-668`, `BR-XC-002-015`). Riêng `RefundIssuedEto`, `OrderReturnedEto` chỉ chống trùng theo khoá, **cấm** bỏ qua vì phiên bản nhỏ hơn: bỏ là báo cáo thiếu một khoản hoàn mà không ai biết (§7.1) |
| 9 | Redis chết | Khoá **vô hiệu**; `RowVersion` + UNIQUE + CHECK vẫn chặn ⇒ dữ liệu **vẫn đúng** (§8.2) |
| 10 | Phiếu `Closed` rồi có webhook trả hàng đến muộn | `Closed` **hấp thụ** ⇒ NÉM `eCommerce:Sales:0010` + `lyDo` (nhãn `0006`, `D-140`); webhook **được ACK** + ghi vết; **không** có phiếu thứ hai (đơn `Returned` hấp thụ ⇒ tạo phiếu NÉM `Order:0006` — `D-135`, `D-609`); kế toán xử lý ngoài hệ thống |

**Khoá phân tán dùng trong feature** *(theo quy ước `XC-003` — **đủ tiền tố**, sinh từ hàm trong consts của module sở hữu)*

| Tên khoá | Phạm vi | Vì sao cần | Trạng thái trong code |
|---|---|---|---|
| `ecommerce:sales:return:{tenantId}:{orderId}` (viết đầy đủ tiền tố; trong code tên **không** chứa `ecommerce:` — `KeyPrefix` tự thêm, `eCommerceConsts.cs:827`) | theo **đơn**, khi **tạo** phiếu | chống 2 luồng cùng tạo phiếu cho một đơn (lúc đó chưa có `returnId`) | ✅ **đã có** — `OrderReturnService.cs:103`, tên sinh từ `SalesConsts.LockKeys.Return` (`SalesConsts.cs:41`); giữ qua cả hai lần thử, nhả sau commit (`W30-2b`) |
| `ecommerce:sales:return:{tenantId}:{returnId}` | theo **phiếu**, các thao tác sau (duyệt/từ chối/huỷ/nhận/đóng/hoàn tiền/chốt tiền hoàn) | chống 2 luồng cùng thao tác trên một phiếu | ✅ **đã có** (`W30-2b`; chốt tiền hoàn từ `W30-2e`) — cả bảy thao tác giành khoá **trước** khi đọc phiếu, giữ tới hết UoW (`OrderReturnService.KhoaVaLayAsync`, `OrderReturnService.cs:786`) |
| `ecommerce:payments:refund:{paymentTransactionId}` (chủ: `PaymentHub`) | theo giao dịch gốc, giành **khi đang giữ** khoá phiếu | để phép kiểm `Payment:0011` và trần giao dịch không bị hai lời gọi song song vượt qua (`D-657` (4)) | ✅ port giữ tới hết UoW: hoàn tay từ `W30-2e`; lúc chuẩn bị và lúc ghi kết quả qua cổng từ `W30-2f` (`PaymentRefundPort.GiuKhoaDenHetUowAsync`); ⚠️ `HoanTienAsync` dùng cùng tên khoá nhưng nhả trước commit (AQ11) |
| ~~`ecommerce:order:{tenantId}:{orderId}`~~ | — | — | 🚫 `SAL-003` **không** đăng ký khoá này trong code Sales (grep `modules/Sales`) ⇒ BR-016 **không** đòi; trục 4 chặn bằng `RowVersion` |
| `ecommerce:messaging:job:{jobName}:{tenantId}` | theo job + tenant | job đối soát hoàn tiền/hết hạn phiếu không chạy chồng | ✅ job đối soát từ `W30-2f` (`SalesConsts.LockKeys.Job`, tên job `return-refund-reconcile`); ✅ job hết hạn phiếu từ `W30-2h` (tên job `return-expire`) |

> ⚠️ **Không lồng hai khoá của Sales** trong một thao tác (ADR-12): tạo phiếu chỉ giữ khoá theo đơn, thao tác sau chỉ giữ khoá theo phiếu.
> Khoá của module khác lấy **bên trong** khoá Sales, thứ tự cố định `sales → inventory | payments | loyalty`; hoàn tiền giữ khoá phiếu rồi mới giành `payments:refund:*`.
> Lý do: `XC-003` D6 cấm lồng **cùng tên**; lồng **khác tên** có thể **deadlock vòng** nếu thứ tự không nhất quán — tránh bằng một khoá Sales mỗi thao tác và một thứ tự duy nhất giữa các module.
> Test `TC-29` quét `modules/Sales`: **0** chỗ acquire khoá Sales thứ hai khi đang giữ khoá Sales đầu; khoá của module khác không tính.

### 8.4 ⚠️ `REP-002` **KHÔNG** được query DB giao dịch (ràng buộc bắt buộc)

| Quy tắc | Nội dung | Bằng chứng / liên kết |
|---|---|---|
| R1 | Mọi số liệu doanh thu/lãi gộp sau trả hàng **chỉ** đọc từ **read-model** (`RepSalesDailyFact`), **cấm** query `OrdOrders`/`OrdOrderLines`/`OrdReturns`/`OrdRefunds` | `rep-001:430-461` (bảng fact) · `rep-003` BR-REP-003-001 (cùng nguyên tắc: *"**cấm** app service của Reporting truy vấn bảng giao dịch"*) |
| R2 | `SAL-006` **phải** phát `OrderReturnedEto`/`RefundIssuedEto` (✅ phát từ `W30-2e`; `REP-001` chưa nghe) để read-model ghi **âm**; ⚠️ `D-48` chốt báo cáo hiện **chưa** trừ trả hàng, nên đến khi `REP-001` nhận ETO, số doanh thu **không** phản ánh trả hàng | `rep-001:714`; `D-47` (grain = dòng chứng từ, thay thế theo `(ngày, nguồn)`) / `D-48` |
| R3 | `SAL-006` **cấm** expose endpoint báo cáo; nếu `REP-002` cần chi tiết chứng từ ⇒ gọi **API của Sales** (`GetAsync`) theo `rep-001:425-426` (*"muốn xem chi tiết chứng từ thì gọi API của module nguồn"*) | `rep-001:425-426` |
| R4 | Số liệu phải dùng **số đã chốt** trên dòng (không làm tròn lại) ⇒ trường `TaxRefundedAmount`/`RefundedAmount` mang **số đã tính**, không mang công thức | `XC-001` BR-005 (`XC-001:64`) · `rep-003` BR-REP-003-007 |

### 8.5 Metric & log (liên kết `XC-005`)

| Metric | Loại | Nhãn (hữu hạn) | Ý nghĩa | Trạng thái |
|---|---|---|---|---|
| `sales_return_requested_total` | Counter | `channel`, `result` (`created`/`duplicate`/`rejected`) | số yêu cầu trả theo kênh & kết quả | ✅ **đã có** (`W30-2b`) — tên ở `eCommerceMetrics.cs:48`, phát ở `OrderReturnService.cs:120`, `:125`; đã đăng ký ở `XC-005` §5.1 |
| `sales_return_closed_total` | Counter | `channel`, `result` (`closed`/`blocked_goods`/`blocked_refund`) | phiếu đóng / bị chặn đóng | ✅ **đã có** (`W30-2e`) — `eCommerceMetrics.cs:51`, phát ở `OrderReturnService.DongAsync`: `closed` đếm sau commit, `blocked_*` đếm lúc guard ném; đã đăng ký ở `XC-005` §5.1 |
| `sales_refunded_minor_units_total` | Counter | `channel`, `result` (`succeeded`/`failed`/`unknown`) | **tổng tiền hoàn tính bằng MINOR UNITS**. Tiền **đã ra** chỉ đọc ở `succeeded`: một lần hoàn có thể đếm ở `unknown` rồi đếm tiếp ở nhãn kết luận, cộng các nhãn là đếm trùng | ✅ **đã có** (ADR-13) — `eCommerceMetrics.cs:57`, phát sau commit ở `OrderReturnService`: `GhiNhanHoanTienAsync` (hoàn tay, `succeeded`, từ `W30-2e`) và `GhiKetQuaHoanQuaCongAsync` (qua cổng, cả ba nhãn, từ `W30-2f`). Đã đăng ký ở `XC-005` §5.1 |
| `sales_refund_unknown_total` | Counter | `channel`, `result` (`unknown`/`overdue`) | 🚨 cả hai nhãn kỳ vọng **0**. `unknown`: +1 đúng một lần khi lần hoàn sang `Unknown`, đọc **số khoản** ở đây. `overdue`: +1 **mỗi nhịp job** cho mỗi lần hoàn quá 24 giờ chưa kết luận, gồm cả khoản kẹt vì không ghi được kết quả; chỉ để cảnh báo, **không** phải số khoản (`D-671`) | ✅ **đã có** (`W30-2f`) — `eCommerceMetrics.cs:64`, phát ở `OrderReturnService.GhiKetQuaHoanQuaCongAsync` (`unknown`, sau commit) và `ReturnRefundReconcileJob.BaoNeuQuaHan` (`overdue`). Đã đăng ký ở `XC-005` §5.1 |
| `lock_timeout_total` · `lock_skipped_total` | Counter | `module` (`sales`) | tranh chấp khoá | ✅ **đã có** (`eCommerceMetrics.cs:22-23`; tag `module` ở `:198`) — chỉ cần truyền tag `module = "sales"` |
| `messaging_inbox_failed_total` | Counter | `module` (`sales`), `reason` (`shipment_return_unconfirmed`) | +1 mỗi `ShipmentReturnedEto` bị từ chối vì chưa đối soát (§7.2, TC-12) | ✅ **đã có** (`W30-2h`) — tên dùng chung ở `eCommerceMetrics.cs:17`, phát ở `OrderShipmentReturnedHandler.cs:78` |
| *(log)* `ReturnId`, `OrderId`, `Axis`, `FromStatus`, `ToStatus`, `IdempotencyKey`, `LockKey`, `ErrorCode` | trường log | — | theo bảng trường log của `XC-005` §5.2 (`:201-216`) | ✅ tên trường **đã có** trong hợp đồng; chi tiết theo `ReturnId` đi vào **log**, **không** vào nhãn metric (`XC-005` BR-009) |

> 🚨 **Quy tắc cardinality:** **cấm** dùng `returnId`/`orderId`/`sku`/`correlationId` làm **nhãn metric**
> (`eCommerceMetrics.cs:219` — `Forbidden` — liệt kê đúng danh sách cấm). Cần truy vết theo các giá trị đó ⇒ **dùng log**.
> 📌 **Việc phải làm TRƯỚC khi phát metric:** sửa `eCommerceMetricNames` **và** cập nhật `XC-005` §5.1 —
> vì `TC-06` của `XC-005` **fail** nếu tên metric phát ra **không** nằm trong registry (F8).

**Idempotency key** — xem §7.3 (không lặp lại).

---

## 9. Phân quyền

**Hiện trạng code (đã đọc trong phiên này):**

| Sự thật | Bằng chứng |
|---|---|
| Hằng số permission **đã có**: `eCommerce.Orders.Default`, `.Manage`, `.Return.Request`, `.Return.Approve`, `eCommerce.Payments.Refund`; từ `W30-2a` thêm `.Return.Receive`, `.Return.View`, `.Return.RefundManual` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:90`, `:99-104`, `:112` |
| Provider **đã định nghĩa** cả năm quyền `Return.*` (cùng `Orders.Default/Manage`, `Payments.Refund`) — **khai lại ⇒ ABP ném lỗi trùng tên khi khởi động** | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:94-98`, `:104` |
| Phân quyền app service: tạo/huỷ = `ReturnRequest`; duyệt/từ chối = `ReturnApprove`; đóng = `ReturnApprove` (từ `W30-2d`); nhận hàng = `ReturnReceive` (từ `W30-2c`); hoàn tay và chốt tiền hoàn = `ReturnRefundManual` (từ `W30-2e`); hoàn qua cổng = `Payments.Refund` (từ `W30-2f`); xem phiếu = `ReturnView` (từ `W30-2g`). Khớp bảng dưới; controller khai lại đúng các quyền này | thuộc tính `[Authorize]` trên lớp và từng method của `OrderReturnAppService` |
| Seed **tự động** cấp **mọi** permission đã định nghĩa cho role `admin` ⇒ thêm permission **không** phải sửa seeder | `src/eCommerce.DbMigrator/IdentityDataSeedContributor.cs:92-106` (theo `sal-003:715,773`) |
| App service của Sales **đã có**: `OrderReturnAppService` (`[Authorize(Orders.Default)]` cấp class `:25` + permission theo method) | `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs` |

| Permission | Nhóm | Method được gán | Vai trò mặc định | Trạng thái |
|---|---|---|---|---|
| `eCommerce.Orders.Default` | `Orders` | `[Authorize]` cấp class | admin | ✅ **đã có** |
| `eCommerce.Orders.Return.Request` | `Orders` | `CreateReturnRequestAsync` · `CancelReturnAsync` | khách (đăng nhập) + nhân viên CSKH | ✅ **đã có** (`eCommerceConsts.cs:99`, provider `:94`). Trên Web Admin, chọn kho nhận khác kho của đơn cần thêm quyền `Inventory.Default`, vì danh sách kho đọc từ `/api/app/warehouse` (`WarehouseAppService.cs:30`); thiếu quyền này thì chỉ dùng được kho của đơn (`D-679`, §10 "Tạo phiếu") |
| `eCommerce.Orders.Return.Approve` | `Orders` | `ApproveReturnAsync` · `RejectReturnAsync` · `CloseReturnAsync` (từ `W30-2d`; vai chỉ có `Orders.Manage` không đóng được nữa) | quản lý vận hành | ✅ **đã có** (`eCommerceConsts.cs:100`, provider `:95`) |
| `eCommerce.Orders.Return.Receive` | `Orders` | `ConfirmReceiptAsync` (code `NhanHangAsync`) + nút nhận hàng trên màn `/TraHang` | nhân viên kho | ✅ **đang dùng** từ `W30-2c`, thay `Orders.Manage` (`eCommerceConsts.cs:102`, provider `:96`); vai chỉ có `Orders.Manage` không nhận hàng được nữa |
| `eCommerce.Orders.Return.View` | `Orders` | `GetAsync` · `GetPagedAsync` · `GetHistoryAsync` · `GetListAsync` (màn `/TraHang`) | nhân viên CSKH · kế toán | ✅ **đang dùng** từ `W30-2g`, thay `Orders.Default` (`eCommerceConsts.cs:103`, provider `:97`); vai chỉ có `Orders.Default` không xem được phiếu và không mở được `/TraHang` nữa. Vai duyệt, nhận hàng hay hoàn tiền trên màn này phải có thêm quyền này |
| `eCommerce.Orders.Return.RefundManual` | `Orders` | `RecordManualRefundAsync` · `SettleRefundAsync` (code `GhiNhanHoanTienAsync`, `ChotTienHoanAsync`) + hai nút trên màn `/TraHang` | **kế toán trưởng** (không phải nhân viên) | ✅ **đang dùng** từ `W30-2e`, thay `ReturnApprove`; vai chỉ có `Return.Approve` không ghi hoàn tay được nữa. Lý do siết: hoàn tiền tay **không** qua cổng ⇒ rủi ro gian lận |
| `eCommerce.Payments.Refund` | `Payments` | `RequestRefundAsync` (code `HoanQuaCongAsync`) | kế toán | ✅ **đang dùng** từ `W30-2f` (`eCommerceConsts.cs:112`, provider `:104`) |
| `eCommerce.Orders.StatusChange` | `Orders` | *(thuộc `SAL-003`)* | nhân viên vận hành | ⬜ đề xuất ở `sal-003:724` — **không** thuộc `SAL-006` |

> ⚠️ **Bắt buộc theo `XC-004`:** permission dùng trong `[Authorize]` **phải** được định nghĩa trong provider **trước** khi viết
> app service — nếu không ⇒ **`403` cho MỌI người**, kể cả admin (`XC-004` D2/E3; chính file provider ghi rõ ở `:8-11`).
> ⇒ Cả năm quyền `Return.*` đã khai ở hai nơi (`W30-2a`); các lát sau chỉ đổi `[Authorize]`, **không** khai lại.
>
> 🔒 **Cấm** dùng permission để biểu diễn **vai trò** (`XC-004` D9): tên permission theo **hành động/đối tượng**.
> 🚨 `[Authorize]` ở **CẤP CLASS** là bắt buộc (`XC-004` BR-001) — mẫu có sẵn: `ChannelAppService.cs:27-28`.

---

## 10. UI Mockup & mapping dữ liệu

**Có UI** cho CSKH, kho và kế toán. Web Admin (`apps/admin-web`) đã làm ở `W30-3`, gồm ba chỗ: danh sách phiếu (`/{business}/order/returns`), chi tiết phiếu (`/{business}/order/returns/{id}`), khối "Phiếu trả" kèm nút tạo phiếu ở chi tiết đơn (`/{business}/order/manage/{id}`). Mục này là hợp đồng dữ liệu và quy tắc hiển thị của ba chỗ đó. Màn MVC `/TraHang` vẫn dùng được, không có nút tạo phiếu.

| Vùng UI | Dữ liệu hiển thị | Nguồn (DTO / trường) | Quy tắc |
|---|---|---|---|
| **Danh sách phiếu** | số phiếu, ngày tạo, số đơn, kênh, ba trạng thái, số đề nghị, số đã hoàn, lý do | `GetPagedAsync`: `returnNumber`, `creationTime`, `orderNumber`, `channelCode`, … | Lọc và phân trang ở server. `orderNumber = null` ⇒ hiện 8 ký tự đầu của `orderId`. Lý do hiện nhãn ở §5.1, mã ngoài danh mục hiện nguyên mã. Khối ở chi tiết đơn bỏ cột đơn và kênh |
| **Tạo phiếu** (chi tiết đơn) | dòng đơn còn trả được + số lượng, kho nhận, lý do, mô tả | `OrderDetailDto`, `GET /api/app/warehouse`, `CreateOrderReturnInput` | Nút hiện khi đơn đã giao, chưa huỷ, trục trả còn `Open`, còn hàng trả được, và người dùng có cả `.Return.Request` lẫn `.Return.View`.<br>**Kho (`D-679`):** đọc được danh sách ⇒ chọn trong các kho đang hoạt động, chọn sẵn kho của đơn; đọc được mà không có kho hoạt động ⇒ không mở form, báo chưa có kho hoạt động. Đọc hỏng (thường do thiếu `Inventory.Default`) ⇒ chỉ có kho của đơn; đơn chưa gán kho ⇒ không mở form, báo nhờ quản lý cấp quyền xem kho hoặc gán kho cho đơn. Kho đó đã ngừng thì server từ chối ngay lúc tạo (`Inventory:0002`, `D-682`, ✅ từ `W30-4`).<br>**Lý do (`D-678`):** năm mã ở §5.1; chọn `KHAC` mà bỏ trống mô tả ⇒ không gửi, báo ngay trên form; có gợi ý không nhập số điện thoại, địa chỉ của khách.<br>**Đơn quá hạn đổi trả:** nút vẫn hiện, server trả `Return:0005`, form giải thích (§15.3 #13) |
| **Thanh trạng thái phiếu trả** | `status`, `goodsStatus`, `refundStatus` — **3 nhãn riêng** | `OrderReturnDto` | ⚠️ **Phải** hiển thị **cả 3**, **không** gộp thành 1 nhãn (ADR-02). Ca "hàng đã về, tiền chưa hoàn" là **bình thường**, không phải lỗi |
| **Danh sách dòng trả** | `sku`, `quantity`, `orderLineQuantity`, `receivedQuantity`, `disposition`, `refundAmount`, `taxAmount` (`null` ở phiếu cũ sai tiền) | `OrderReturnDto.lines` (`OrderReturnLineDto`) | Tiền format theo locale (`vi-VN`, VND 0 chữ số — `XC-001` §10) |
| **Tổng tiền hoàn** | `refundProposedAmount`, `taxRefundedAmount`, `refundedAmount`, `refundCurrency`, `refundMethod` | `OrderReturnDto` | 🚨 Hiển thị **tổng = tổng các dòng** (kế thừa `XC-001` BR-005) — **không** tính lại từ tổng đơn; mỗi dòng theo công thức BR-005 (F18 đã sửa ở `W30-2b`, xem §36; phiếu tạo trước đó vẫn hiện số tính theo công thức cũ). Ghi "đã hoàn **một phần**" khi `0 < refundedAmount < refundProposedAmount`, **không** so với số đã thu của đơn (`D-677`); phiếu đã chốt thiếu (`Succeeded` mà chưa đủ số đề nghị) vẫn hiện nhãn này. Trần theo số đã thu do server giữ (BR-009) |
| **Nút hành động** | theo 3 trục + permission | `status`/`goodsStatus`/`refundStatus` + quyền user | Ẩn nút khi thiếu quyền — **nhưng** server **vẫn** kiểm tra (`XC-004` BR-005) |
| **Nhập hàng về** | danh sách dòng + ô `receivedQuantity` + chọn `disposition` | `ReceiveOrderReturnInput` | Số nhập là **luỹ kế**, gửi kèm `receiptRevision = lastReceiptRevision + 1`. Mặc định = **số đã nhận** (`0` nếu chưa về), không phải `quantity`; dòng chưa về gửi `0` + `Unset`, không bắt chọn disposition (`D-661`). **Bắt buộc** chọn disposition cho dòng có số lượng nhận `> 0`; dòng đã nhận khoá disposition. Màn MVC `/TraHang` (`W30-2c`) và Web Admin (`W30-3`) đều đã theo |
| **Hoàn tiền** | số tiền đề xuất (đã tính) + nút "Hoàn qua cổng" | `OrderReturnDto` (`refunds[]` là `OrderRefundDto`) | Nút **ẩn** khi `gatewayRefundEnabled = false` (mặc định — AQ4), khi `gatewayRefundAttemptsExhausted = true` (hết lượt qua cổng, chỉ còn hoàn tay), hoặc khi guard §3.3 #2/#7 không cho: `refundStatus ∉ {Pending, Failed}`, phiếu `NotReturned`, hàng chưa nhận đủ khi `RequireGoodsReceipt`. DTO không có cờ này nên Web Admin coi như luôn bật, cho cả hoàn tay lẫn qua cổng (`D-680`, §15.3 #12). Hiện cảnh báo **"giao dịch không đồng bộ"**. Gửi `attemptNo = last + 1`; gặp `409`, `502` hoặc mất mạng ⇒ **tải lại phiếu**, **cấm** tự tăng `attemptNo` rồi gửi lại (`D-670`). Lần qua cổng đã `Succeeded` mà `providerRefundId = null` ⇒ hiện "Cổng không trả mã hoàn"; `evidenceReference` của lần qua cổng luôn `null` (`D-671`) |
| **Hoàn tiền tay** | ô "Số chứng từ (uỷ nhiệm chi, biên nhận)" (`evidenceReference`) **bắt buộc**, ≤ 128 ký tự; gửi `attemptNo = last + 1` | `GhiNhanHoanTienInput` | **Không** có nút tải tệp, kể cả dạng mờ (`D-669`). Gợi ý dưới ô: chỉ nhập số chứng từ, không nhập số tài khoản hay tên khách; bản gốc kế toán lưu ở nơi đang lưu. Chỉ hiện với người có `.RefundManual` và khi guard §3.3 #2 cho phép (ẩn khi phiếu `NotReturned`, khi lần trước còn `Processing`/`Unknown`, khi hàng chưa nhận đủ mà `RequireGoodsReceipt`); ghi rõ "thao tác này được ghi audit".<br>**Trạng thái thu tiền (`D-680`):** chi tiết phiếu đọc thêm `GET /api/v1/orders/{id}` và hiện `paymentStatus`. Đơn không ở `Paid`, `PartiallyRefunded`, `Refunded` ⇒ form cảnh báo "Đơn chưa ghi nhận đã thu tiền, chỉ hoàn khi đã xác minh khách đã trả". Đọc đơn hỏng ⇒ nói rõ không đọc được trạng thái thu tiền. Chỉ cảnh báo, không chặn: đơn COD chưa ghi nhận thu vẫn hoàn tay được trong trần phiếu (BR-009) |
| **Timeline nhật ký** | `occurredAtUtc`, `axis`, `fromStatus → toStatus`, `actorType`, `reasonCode`, `reasonText` | `GetHistoryAsync` | Mới nhất trước; **không** hiển thị `actorId` thô khi người xem không có quyền xem user; **không** hiển thị với khách |
| **Đóng phiếu · chốt tiền hoàn** | nút "Đóng" (`POST …/close`), nút "Chốt tiền hoàn" + ô lý do **bắt buộc**, ≤ 512 ký tự (`POST …/refund/settle`) | `OrderReturnDto` | "Đóng" chỉ bật khi hàng và tiền đã ngã ngũ (§3.1 #6). "Chốt tiền hoàn" hiện khi có quyền `.RefundManual`, `refundStatus` là `Pending`/`Failed`, không còn lần hoàn `Processing`/`Unknown`, không phải phiếu cũ sai tiền, **và** `goodsStatus` là `Received`/`Waived`. Màn hình hẹp hơn API có chủ ý (`D-676`): API không đòi hàng về (§3.3 #11), nhưng chốt sớm thì hàng về sau đó không hoàn được cho khách trên phiếu này nữa. Xét lại khi trả nợ AQ8 |
| Khi nhận mã `0001/0002/0006/0007/0011/0012/0016`, `Payment:0011`/`0012` (`409`) hoặc `Order:0001/0006/0010` (`403`) | mã lỗi | response | Đọc `error.code`, **không** suy từ HTTP (`D-654`). `Payment:0011`: tải lại không giúp, chỉ rõ việc cần người đối chiếu với cổng (§12). `Payment:0012`: cũng vậy, người đối chiếu các giao dịch của đơn, **không** gợi ý "chốt tiền hoàn". `0016`: hiện "cổng từ chối, tiền chưa ra", cho hoàn lại sau khi tải lại phiếu. Hiển thị **thông điệp thân thiện** + nút **tải lại**; **không** hiện "lỗi hệ thống" — đây là **xung đột/vi phạm nghiệp vụ bình thường** |
| **Câu hiện cho lỗi nghiệp vụ** — mọi thao tác ghi, cả Web Admin lẫn màn MVC *(✅ từ `W30-4`)* | mã lỗi, `lyDo` | response; màn MVC: `Data["lyDo"]` của lỗi | Người dùng phải đọc được lý do thật; **cấm** hiện `error.message`/`ex.Message` của lỗi có mã `eCommerce:*`, vì server không đặt câu ở đó.<br>**Web Admin:** mỗi mã một câu của màn. Mã chưa có câu riêng, và `Sales:0010`, ⇒ câu chung của màn + mã lỗi. Hai mã có câu riêng từ `W30-4`:<br>• `Order:0002`: đơn vừa bị người khác thay đổi, tải lại rồi thử lại. Câu này là dự phòng: phiếu hoặc đơn lệch phiên bản lúc lưu thì API phiếu trả ném `Return:0002` (đã có câu riêng); `Order:0002` chỉ được ném ở đường đổi trạng thái đơn.<br>• `Inventory:0002` (`D-682` (4)), nêu kho nhận đã ngừng dùng hoặc không còn, và việc cần làm: *tạo phiếu* ⇒ giữ form, chọn kho khác hoặc nhờ quản lý; *duyệt* ⇒ **huỷ** phiếu rồi tạo phiếu với kho đang hoạt động, **không** gợi ý từ chối vì đơn bị từ chối không tạo được phiếu khác (§3.1 #3); *nhận hàng* ⇒ báo quản lý kho (§15.3 #14).<br>**Màn MVC `/TraHang`:** hiện mã + `lyDo`; lỗi không kèm `lyDo` ⇒ câu hướng dẫn chung |
| Khi nhận `400`/`404` **không có** `error.code` | `errors`, `error.validationErrors` hoặc `error.message` | response | `400`: hiện thông điệp của trường sai, giữ nguyên form. `404`: hiện "không tìm thấy phiếu trả". Hai dạng thân lỗi `400` ở §6.2 |
| Khi nhận `502` mã `0009` | mã lỗi | response | Hiện **"chưa xác định được kết quả hoàn tiền — hệ thống sẽ đối soát"**; **cấm** hiện "hoàn tiền thất bại" (sai bản chất — ADR-08) |

> 📌 **Ghi rõ chênh lệch (thói quen tốt của tài liệu gốc):**
> 1. **Đếm ≠ số dòng:** danh sách phiếu lọc theo `RefundStatus = Unknown` sẽ **không** khớp tổng "tiền chờ hoàn" nếu người dùng cũng lọc theo kênh — UI **phải** ghi rõ bộ lọc đang áp dụng và **không** tính tổng từ danh sách đã lọc.
> 2. **Trạng thái ≠ tiền:** `derivedStatus` của đơn **không** phản ánh việc trả một phần (xem §4.2 ghi chú) ⇒ UI **phải** hiển thị riêng "đã hoàn bao nhiêu".
> 3. **Trạng thái rỗng:** đơn **chưa** có phiếu trả ⇒ hiện **hướng dẫn** ("đơn này chưa có yêu cầu trả nào"), **không** hiện bảng trống vô nghĩa — và **không** coi là lỗi.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration đã có | **`Gd1S14_OrderReturn`** (`src/eCommerce.EntityFrameworkCore/Migrations/20261028041254_Gd1S14_OrderReturn.cs`): `OrdReturns`, `OrdReturnLines`, `OrdReturnHistory` + CHECK + cột `OrdOrderLines.ReturnedQuantity` (`int`, `NOT NULL DEFAULT 0`, CHECK `ReturnedQuantity >= 0 AND ReturnedQuantity <= Quantity` — F14, `D-134`) |
| Migration 1 (WP-30) | **Một migration duy nhất `Added_Sales_ReturnRefunds`** *(✅ đã có từ `W30-2a`, `20261223233950_Added_Sales_ReturnRefunds.cs`, EF sinh, expand-only; thay các mục Migration 1/2/5/6 của v1.8)*: tạo `OrdRefunds` + index/CHECK ở §5.1; `OrdReturns` thêm `RefundStatus`, `TaxRefundedAmount`, `LastReceiptRevision` (`D-137`) + CHECK đóng phiếu; `OrdReturnLines` thêm 4 cột snapshot (F18, `D-138`) + CHECK snapshot; `OrdOrders` thêm `CustomerLedgerPostedAtUtc` (`D-133`). `NULLS NOT DISTINCT` bằng annotation, không SQL thô (§5.1) |
| Backfill trong `Up()` | Trước khi thêm CHECK, chạy lại được: `OrderLineQuantitySnapshot` = `OrdOrderLines.Quantity` (dòng đơn không còn ⇒ `OrdReturnLines.Quantity`), `ReturnedBeforeQuantity` = 0; `RefundStatus`: phiếu `Rejected`/`Cancelled` ⇒ `NotRequired`, `Closed` ⇒ `Succeeded` nếu `RefundedAmount > 0`, ngược lại `NotRequired`, phiếu còn mở ⇒ `Pending`. **Không** backfill 2 cột phân bổ, `CustomerLedgerPostedAtUtc` (`null` = chưa ghi sổ khách ⇒ không đảo), `LastReceiptRevision`. **Không** sửa `RefundAmount` cũ (F18): phiếu cũ còn mở (2 cột phân bổ `NULL`) bị chặn hoàn tiền, chốt tiền và đóng tới khi người quyết, guard và mã lỗi ở §3.1 "Phiếu cũ sai tiền" — chờ người ký G2 (AQ7). `pg_dump` trước khi áp lên DB có dữ liệu |
| Migration 3 (**module khác**) | **`PaymentHub`**: **không** cần migration — CHECK trần `RefundedAmount` đã có từ `S5` (F2). ✅ Port `IPaymentRefundPort` ở project `.Contracts`: `W30-2e` và `W30-2f`, 0 migration (F4) |
| Migration 4 (**module khác**) | **`Inventory`**: **không** cần migration cho hàng hỏng — `DamagedIn = 13` + cột `Damaged` + unique `(TenantId, ReferenceLineId, MovementType)` + unique `(TenantId, StockDocumentId, Sku)` + unique `(TenantId, Number)` đã có (`D-132`, `D-139`, F6); ✅ hợp đồng `ICustomerReturnGateway` đã có thêm method hàng lỗi từ `W30-2c` (§36), 0 cột, 0 enum mới |
| Phiếu đã nhận một đợt kiểu cũ | `LastReceiptRevision` `null` ⇒ đợt kế tiếp gửi `rev = 1`; chứng từ `TH-{ReturnNumber}-1` (và `-1-L`) khác `TH-{ReturnNumber}` cũ ⇒ không va |
| **Bảng tạo mới ở Migration 1** | `OrdRefunds` *(3 bảng còn lại đã có ở `Gd1S14_OrderReturn`)* |
| **Bảng có thêm cột ở Migration 1** | `OrdReturns` (+`RefundStatus`, +`TaxRefundedAmount`, +`LastReceiptRevision` nullable) · `OrdReturnLines` (+4 cột: 2 snapshot số lượng F18 `OrderLineQuantitySnapshot`/`ReturnedBeforeQuantity` + 2 snapshot phân bổ `D-138` nullable) · `OrdOrders` (+`CustomerLedgerPostedAtUtc`, nullable) |
| **DbSet bắt buộc** | `OrdRefunds` **phải** được khai báo `DbSet<>` trên **DbContext hợp nhất** — nếu không, `IRepository<T, Guid>` **không** được đăng ký (`AddDefaultRepositories(includeAllEntities: true)` chỉ tạo repository cho entity **có `DbSet`**). ✅ Cả 4 `DbSet` RMA đã có: `eCommerceDbContext.cs:270-278` |
| **Seed** | **Không** có dữ liệu nghiệp vụ. 3 permission mới ở §9 (`Return.Receive`, `Return.View`, `Return.RefundManual`) ✅ đã khai ở `W30-2a` — seeder hiện có (`IdentityDataSeedContributor.cs:92-106`) **tự** cấp cho role `admin` ⇒ **không** sửa seeder |
| **Cấu hình cần thêm (ABP Setting)** | `eCommerce.Orders.ReturnWindowDays` (**đã đề xuất** ở `sal-003:774`, mặc định `7`) · `eCommerce.Orders.ReturnDeadlineDays` (mặc định `14`, tính từ **giờ duyệt phiếu** — §3.2 #4) · `eCommerce.Returns.RequireGoodsReceipt` (mặc định `true`; **không** cho shop tắt trước khi trả nợ AQ8 — Q22) · `eCommerce.Returns.MaxRefundAttempts` (mặc định `3`, chỉ đếm lần `Failed` qua cổng) · `eCommerce.Returns.GatewayRefundEnabled` (mặc định **`false`** — chờ người ký G2 (AQ4); **cấm** bật ở production tới khi đủ các điều kiện ở [SAL-006-arch](SAL-006-arch.md) §5.6, gồm AQ11, cờ `Sales:Workers:Enabled` phải bật, và phản hồi sai chữ ký của cổng phải thành "chưa rõ" thay vì "từ chối" (`D-670` (5))) — **có audit** khi đổi |
| **Cờ `appsettings` mới** | `Sales:Workers:Enabled`, mặc định **`false`** (✅ từ `W30-2f`; tắt ⇒ một dòng log `Warning` lúc khởi động) — chờ người ký G2. Sau cờ có đúng hai job: đối soát hoàn tiền (§3.3 #6, từ `W30-2f`) và phiếu quá hạn (§3.2 #4, `W30-2h`). Production phải bật, nếu không phiếu quá hạn đứng yên; bật `GatewayRefundEnabled` thì phải bật luôn cờ này |
| **Ảnh hưởng dữ liệu cũ** | `ReturnedQuantity` đã backfill = `0` ở `Gd1S14_OrderReturn`; số này **sai** với đơn từng trả một phần bằng đường cũ. **Bốn nhóm phải liệt kê, người quyết từng nhóm** (nhóm 1–3: AQ7, người đã ký `D-658` (4), `D-653` (5); nhóm 4: `D-662`, TẠM CHỐT, thêm sau khi ký; **chưa đếm** trên dữ liệu thật): (1) phiếu cũ sai tiền ⇒ bị chặn (§3.1); (2) đơn kẹt `ReturnRequested`/`ReturnApproved` mà phiếu đã huỷ hoặc chưa từng có phiếu ⇒ đứng yên; (3) 🚨 đơn đã trả **một phần** bằng `TraHangAsync` (nhận ra bằng chứng từ `TH-{Number}-*`) có `ReturnedQuantity = 0` ⇒ phiếu mới cho trả lại đúng phần đó, có thể **hoàn tiền thừa**, và **không có gì chặn** ⇒ nhóm 3 phải xử lý xong **trước phát hành**; (4) 🚨 phiếu nhận hàng trước `W30-2c` có tồn kho lệch, cũng **không có gì báo hay chặn** ⇒ liệt kê và quyết từng ca **trước phát hành**, chi tiết ở hàng dưới. ⚠️ Nếu DB đã có dữ liệu và có đơn `OrderStatus.Returned = 6` cũ ⇒ phải backfill phiếu trả tương ứng **và** sinh `OrdReturnHistory` với `ReasonCode = BackfillMigration`; nếu không, bất biến *"mọi lần trả đều có phiếu"* bị vi phạm **ngay từ đầu** |
| **Nhóm 4: phiếu nhận hàng trước `W30-2c` lệch kho** (`D-662`, Q23) | **4a:** dòng `Restock` có số đã nhận khác số đã nhập kho: thiếu khi nhận nhiều đợt (F17), thừa khi lần ghi sau nhỏ hơn lần đầu. **4b:** dòng `Damaged`/`ReturnToSupplier`, **kể cả phiếu chỉ nhận một đợt**: code cũ không tạo chứng từ cho hàng lỗi ⇒ thiếu cả `OnHand` lẫn `Damaged`.<br>**Truy vấn (chỉ `SELECT`; ⬜ chưa viết, `ops` viết, `qa` kiểm):** gộp theo (tenant, phiếu trả, SKU), trên chứng từ đã ghi sổ có số bằng `TH-{ReturnNumber}` hoặc bắt đầu bằng `TH-{ReturnNumber}-`, nối bút toán qua `InvStockLedger.ReferenceLineId`. Liệt kê khi Σ `ReceivedQuantity` ≠ Σ `CustomerReturn`, **hoặc** Σ `ReceivedQuantity` của dòng hàng lỗi ≠ Σ `DamagedIn` (đẳng thức của BR-012, nên phiếu cũ nhận tiếp bằng code mới vẫn kiểm đúng). Mỗi ca kèm kho, ngày nhận, và phiếu kiểm kê đã ghi sổ của kho + SKU đó **sau** ngày nhận: đã kiểm kê thì `OnHand` có thể đã đúng, bù nữa là thừa hàng.<br>**Không tự sửa:** không backfill, không `UPDATE`/`INSERT` thẳng vào sổ cái hay `OnHand`, không đổi `ReceivedQuantity`. Người chọn sửa ca 4a thì lập phiếu kiểm kê cho đúng kho + SKU. Ca 4b **không** sửa bằng kiểm kê: kiểm kê chỉ chỉnh `OnHand`, không ghi `Damaged` ⇒ hàng lỗi thành bán được; chưa có thao tác người dùng nào ghi `DamagedIn`, nên cách sửa hỏi người khi đã có số đếm.<br>**Mốc:** mỗi ca có quyết định **trước phát hành**, cùng đợt với nhóm 1–3; "để đợt kiểm kê sau" là quyết định hợp lệ; đếm ra 0 thì bỏ qua |
| **Đơn khác `VND`, có khách, chưa giao** (`D-664` (6)) | `ops` đếm **trước release**, chỉ `SELECT`; ⬜ chưa đếm. Các đơn này sẽ không giao được (BR-023). Khác 0 thì người quyết từng ca; lý do và nợ chặn từ lúc tạo đơn ở §15.3 #6 |
| **Rollback** | `Down()` xoá cột + bảng của migration đó. ⚠️ Mất **chứng từ** (phiếu trả + lịch sử + số tiền đã hoàn) ⇒ chỉ rollback **ngay sau** migration, khi chưa phát sinh nghiệp vụ thật |
| **Không cần** | ❌ Không thêm gói NuGet nào — chỉ dùng `System.Diagnostics.Metrics` (BCL) như `XC-005` Q1 đã chốt (`XC-005:447`); **giữ một phiên bản ABP duy nhất** `10.7.0` trong `Directory.Packages.props:21-76` |

---

## 12. Xử lý lỗi & trường hợp biên

> Giữ đúng tinh thần tài liệu gốc: phân biệt **(a) không có dữ liệu — KHÔNG phải lỗi** với **(b) lỗi thật**.

| Tình huống | Nguyên nhân | Hành vi hệ thống | Phản hồi tới client |
|---|---|---|---|
| Đơn **chưa có** phiếu trả nào | đơn bình thường | Trả **mảng rỗng** + `totalCount = 0`, **không** ném lỗi | `200` — **không phải lỗi** |
| Phiếu trả **không tồn tại** | gõ sai/đã xoá | NÉM "không tìm thấy" ở cả đường đọc lẫn đường ghi, 0 ghi | `404`, không có `error.code`; màn `/TraHang` hiện "không tìm thấy phiếu trả", không ra `500` |
| Phiếu **thuộc tenant khác** | cố truy cập, đọc hoặc ghi | Trả lời y như phiếu không tồn tại (cố ý — **không** tiết lộ sự tồn tại, `XC-004` BR-008) | `404`, như trên |
| **Ngoài cửa sổ đổi trả** | khách gửi muộn | **NÉM** `0005` + rollback | `409` + nêu số ngày cho phép |
| **Đơn chưa giao** (`FulfillmentStatus ≠ Delivered`) | gửi sai trạng thái | **NÉM** `0005`. Hàng hoàn do giao thất bại không đi qua phiếu trả (A2) | `409` |
| **Trả vượt số đã bán** | nhập sai/dữ liệu sàn sai | **NÉM** `0003` (= `Sales:0011`); DB **cũng** chặn (CHECK) | `400` (`D-654`) |
| **Tạo phiếu thứ hai khi đơn đã có phiếu đang mở / đã bị từ chối / đã trả** | double-submit khác khoá, webhook + nhân viên, khách đòi trả tiếp | **NÉM** `Order:0001` (đơn đã `ReturnRequested`/`ReturnApproved`/`PartiallyReturned`) hoặc `Order:0006` (`ReturnRejected`/`Returned` hấp thụ — **không** có phiếu thứ hai, `D-609`), hoặc `eCommerce:Sales:0010` + `lyDo` (đơn `Cancelled` — chặn trước `ChuyenKetThuc`, `OrderReturnService.TaoTrongUowAsync`, `D-140`) — không im lặng (ADR-11, `D-135`, TC-42); phiếu trước đã **huỷ** (chưa nhập kho) ⇒ đơn về `Open` ⇒ tạo được | `Order:*`: `403` (không map — `D-654` (4)); `Sales:0010`: `409` |
| **Huỷ phiếu khi đơn không khớp** (phiếu `Requested` nhưng đơn `Open`/`ReturnApproved`/`PartiallyReturned`; phiếu `Approved` nhưng đơn `ReturnRequested`, hoặc đã nhận một phần) | lệch trục 4 / đã có hàng về | **NÉM** `Order:0001` (ánh xạ chặt, `D-135`; `HuyAsync` tự so), phiếu + đơn + `ReturnedQuantity` rollback, 0 ghi (TC-42 (ix)/(x)/(xii)) | `403` (`Order:*` không map, §6.2) |
| **Nhận đợt sai revision / luỹ kế giảm / đổi `Disposition` / đợt rỗng** | client lỗi, mạng chập, khoá dùng lại khác nội dung | **NÉM** (`rev` ≠ `last + 1` và không phải phát lại đúng nội dung · `ReceivedQuantity` giảm `eCommerce:Sales:0010` + `lyDo` (`D-140`) · `Disposition` đổi `PhieuTraKhongHopLe` · mọi `delta = 0`), 0 ghi (`D-137`, TC-41) | `409` — mọi nhánh cùng mã `Sales:0010` + `lyDo` (`D-654`) |
| **Chuyển trạng thái không hợp lệ** | bấm sai bước | **NÉM** nhãn `0001` = `eCommerce:Sales:0010` + `lyDo` (`D-140`; + `Order.ChuyenKetThuc` ném `eCommerce:Order:*` nếu trục 4 sai) | `Sales:0010`: `409`; `Order:*`: `403` (`D-654`) |
| **Xung đột đồng thời** | người khác vừa đổi phiếu | `UPDATE … WHERE` **0 dòng** ⇒ **NÉM** `0002` (**không** coi là thành công) | `409` + "tải lại" |
| **Thiếu lý do / actor / chứng từ** | form thiếu | **NÉM** `0004` (= `Sales:0010` + `lyDo`) / `0013` | `0004`: `409` (`D-654`); `0013`: `400`. Qua API v1, thiếu lý do lúc tạo, từ chối hay huỷ ra `400` không có mã (§6.2) |
| **Hoàn tiền vượt số đã thu** | tính sai/lặp; lần hoàn khác vừa chen vào (`D-667`) | **NÉM** `0007` (so **minor units**), 0 ghi; không tự hạ số tiền rồi hoàn | `409` |
| **Đơn chưa thu tiền (COD) mà hoàn qua cổng** | hiểu sai luồng | **NÉM** `0008`; hướng dẫn ghi hoàn tay có chứng từ hoặc "chốt tiền hoàn" kèm lý do (A5, §3.3 #11) — chờ người ký G2 (AQ3) | `409` |
| **Hoàn qua cổng khi cờ tắt** | mặc định `GatewayRefundEnabled = false` | **NÉM** `0015`, 0 ghi, 0 lời gọi cổng — chờ người ký G2 (AQ4) | `409` |
| **Bấm nút trả hàng cũ** cho đơn đã giao, hoặc trả một phần đơn chưa giao | đường cũ `TraHangAsync` | **NÉM** `Order:0010` trước khi tạo chứng từ kho (§1 A7) — đã ký `D-658` (AQ10), code ở `W30-2b` | `403` (không map) |
| **Cổng hoàn tiền timeout** hoặc từ chối **không kèm mã** | mạng/cổng chậm, phản hồi rỗng | commit `RefundStatus = Unknown` rồi NÉM `0009` + **job đối soát**; **cấm** retry mù | `502` + thông điệp "sẽ đối soát" |
| **Không ghi được kết quả** sau khi cổng trả lời | lỗi DB | Lần hoàn giữ `Processing`, NÉM `0009`, **không** gọi lại cổng; quá 15 phút job đưa phiếu về đúng kết quả đã ghi ở `PayRefunds` (TC-51 (iv)) | `502`, như trên |
| **Cổng báo lỗi xác định** (có mã phản hồi) | sai tham số/số dư | commit `Failed` + `FailureCode` rồi NÉM `0016` (`D-670`); thử lại qua cổng nếu còn lượt (số lần `Failed` qua cổng `< MaxRefundAttempts`); hoàn tay được, trừ khi giao dịch còn lần hoàn chưa rõ (`Payment:0011`, `D-657`) | `409` + "tiền chưa ra" |
| **Giao dịch gốc còn lần hoàn chưa rõ** (dòng `PayRefunds` `ChoXacNhan`/`KhongXacDinh`) | cổng chưa xác nhận; kể cả do gọi thẳng `HoanTienAsync` khi cờ cổng **tắt** | Hoàn tay hoặc qua cổng ⇒ **NÉM** `eCommerce:Payment:0011`, 0 ghi (TC-56). Hệ thống **chưa có lối ra**: `querydr` không đụng `PayRefunds` (`PaymentAppService.cs:469-553`), phải có người đối chiếu với cổng. Lối ra đề xuất: AQ12; `ops` liệt kê các dòng này trước phát hành | `409` + thông điệp ở §6.2 |
| **Đơn có hơn một giao dịch đã thu** (`D-665`) | số tiền đổi thì hệ thống tạo lần thử mới trong khi giao dịch cũ còn mở (`PaymentAppService.cs:168-192`), khách trả cả hai | Hoàn tay hoặc qua cổng ⇒ **NÉM** `eCommerce:Payment:0012`, 0 dòng `OrdRefunds`, 0 dòng `PayRefunds`; không đoán giao dịch. Hệ thống **chưa có lối ra**: hoàn hết giao dịch thừa cũng không mở được. Lối ra đề xuất: AQ13; `ops` đếm các đơn này trước phát hành | `409` + thông điệp ở §6.2 |
| **Vượt số lần thử qua cổng** | cổng hỏng kéo dài | Hoàn **qua cổng** ⇒ **NÉM** `0010`, 0 lời gọi cổng, log `Warning`; **không** DLQ vì không có sự kiện để phát lại. Vận hành theo dõi cổng hỏng kéo dài ở `sales_refunded_minor_units_total{result="failed"}` (`D-672`). Hoàn tay có chứng từ vẫn được, trừ ca `Payment:0011` (`D-657`) | `400` + "Đã vượt số lần thử hoàn tiền qua cổng, hãy ghi nhận hoàn tay có chứng từ." |
| **Hoàn tiền khi hàng chưa về đủ** (`GoodsStatus ≠ Received`, `RequireGoodsReceipt = true`), hoặc phiếu `NotReturned` **bất kể** `RequireGoodsReceipt` (`D-656`, TC-55 (vi)) | kế toán bấm sớm; khách quá hạn gửi hàng | **NÉM** nhãn `0011` = `eCommerce:Sales:0010` + `lyDo` trước khi ghi `OrdRefunds`; 0 ghi, 0 lời gọi cổng (§3.3 #2, TC-50 (vii)) — chờ người ký G2 (AQ8) | `409` (`D-654`) |
| **Hoàn tiền khi phiếu chưa duyệt** (`Requested`), **bất kể** `RequireGoodsReceipt` *(✅ từ `W30-4`, `D-681`)* | shop tắt cờ, kế toán bấm trước khi duyệt | Hoàn tay hoặc qua cổng ⇒ **NÉM** `eCommerce:Sales:0010` + `lyDo`; 0 ghi, 0 lời gọi cổng (§3.3 #2, TC-58). Hoàn trước rồi thì phiếu không từ chối, không huỷ được nữa (`0012`). "Chốt tiền hoàn" không bị chặn | `409` |
| **Kho nhận không có hoặc đã ngừng dùng** *(`D-682`; nhận hàng ✅ đã chặn, tạo và duyệt ✅ từ `W30-4`)* | kho ngừng trước hoặc trong lúc chờ duyệt; gọi thẳng API với mã kho sai | **NÉM** `eCommerce:Inventory:0002` + `lyDo` (TC-59). *Tạo:* 0 phiếu, 0 giữ chỗ; gửi lại đúng yêu cầu đã thành công vẫn trả phiếu cũ, kể cả khi kho vừa ngừng. *Duyệt:* phiếu giữ `Requested`, đơn không đổi; từ chối và huỷ vẫn được. *Nhận hàng:* cả đợt rollback. Kho ngừng **sau khi** duyệt thì phiếu còn kẹt (§15.3 #14) | `403` (không map) |
| **Hoàn tiền, chốt tiền hoặc đóng phiếu cũ sai tiền** | phiếu tạo trước `Added_Sales_ReturnRefunds`, số tiền theo công thức F18 | **NÉM** `eCommerce:Sales:0010` + `lyDo`, 0 ghi, 0 lời gọi cổng (§3.1, TC-54) — chờ người ký G2 (AQ7) | `409` (`D-654`) |
| **Đóng phiếu khi hàng chưa về** (**bất kể** `RequireGoodsReceipt`), hoặc phiếu `NotReturned` (chỉ huỷ được — Q20 — `D-656`, người ký cùng G2) | bấm sớm; khách quá hạn gửi hàng | **NÉM** nhãn `0011` = `eCommerce:Sales:0010` + `lyDo` (`D-140`; **trừ** khi `GoodsStatus = Waived` hợp lệ — chưa mở ở WP-30) | `409` (`D-654`) |
| **Đóng phiếu khi hoàn tiền chưa ngã ngũ** | bấm sớm | **NÉM** `0012` | `409` |
| **Hàng hỏng nhưng chọn `Restock`** | nhập liệu sai | **NÉM** `0014` (= `Sales:0010` + `lyDo`) + yêu cầu chọn lại; **cấm** im lặng nhập kho bán được (BR-011) | `409` (`D-654`) |
| **Webhook/sự kiện gửi trùng** | at-least-once | Nhánh **A6**: **thành công idempotent**, **không** side effect thứ hai, metric `duplicate` | `200` |
| **Sự kiện đến sai thứ tự** | webhook cũ về sau | Ảnh trạng thái: `version <= AppliedVersion` ⇒ **bỏ qua + log + metric** (không phải lỗi), lớn hơn ⇒ nhận, **không** DLQ vì khoảng trống. `RefundIssuedEto`/`OrderReturnedEto`: chỉ chống trùng theo khoá (§7.1, `D-668`) | `200` |
| **`ShipmentReturnedEto` thiếu `ConfirmedAtUtc`**, hoặc `StatusSource` không phải `Reconciliation`/`Manual` | webhook chưa đối soát | **Từ chối** + log `Warning` + metric `messaging_inbox_failed_total{module="sales",reason="shipment_return_unconfirmed"}`; 0 ghi, 0 DLQ, **không** đổi đơn (kế thừa `SHP-002` BR-004) | *(nội bộ)* |
| **`ShipmentReturnedEto` mà đơn không có đường đi** | đơn đã `Delivered`, đã kết thúc (xét trước đường đi, §7.2), chưa `AwaitingPickup`, hoặc không thấy đơn | Một dòng DLQ rồi kết thúc, đơn không đổi, sự kiện sau vẫn chạy; ghi DLQ hỏng ⇒ NÉM (§7.2, `D-651`) | *(nội bộ)* |
| **`ShipmentReturnedEto` cùng vận đơn nhưng khác đơn** | dữ liệu vận đơn sai; sự kiện trước đã áp cho đơn khác | Một dòng DLQ lý do `XungDotPayload` rồi kết thúc, cả hai đơn không đổi; ghi DLQ hỏng ⇒ NÉM. Tra vận đơn thuộc đơn nào trước khi phát lại (§7.2, `D-674`, TC-57) | *(nội bộ)* |
| **Không ghi được lịch sử** | lỗi DB/unique | **NÉM** + **rollback toàn bộ** (không có trạng thái "đã đổi mà không có lịch sử") | `500` + chi tiết **chỉ ở log** |
| **Redis chết** | sự cố hạ tầng | Fail-open theo `XC-003` D2/E2; khoá vô hiệu nhưng `RowVersion` + UNIQUE + CHECK vẫn chặn | bình thường / `409` |

**Chiến lược transaction (Unit of Work):**
Một **UoW** cho **mỗi** thao tác ghi, bao gồm: *(a)* ghi/cập nhật `OrdReturns` + `OrdReturnLines` (+ `ReturnedQuantity` trên dòng đơn),
*(b)* **thêm** `OrdReturnHistory`, *(c)* ghi `OrdRefunds` khi hoàn tiền, *(d)* phát ETO qua **outbox** ⇒ **tất cả cùng một transaction**
(`XC-002` BR-001). **Phạm vi khoá phân tán bao NGOÀI UoW** (`await using` ở tầng app service — `XC-003` §12, `:412`), để khoá được nhả **sau** khi transaction kết thúc.
🚨 **Ngoại lệ — hoàn qua cổng: gọi cổng NGOÀI transaction, hai UoW.** UoW 1 ghi `OrdRefunds` `Processing` (kèm dòng `PayRefunds`) và **commit** trước ⇒ tiến trình chết giữa chừng vẫn còn dấu vết ⇒ gọi cổng đúng **một** lần, timeout 10 s, 0 retry ⇒ UoW 2 ghi kết quả. Chỉ trả về bình thường khi tiền đã ra (`D-670`): cổng từ chối có mã ⇒ commit `Failed` rồi ném `0016`; không rõ ⇒ commit `Unknown` rồi ném `0009`; ghi UoW 2 lỗi ⇒ để `Processing` cho job đối soát, ném `0009`, **không** gọi cổng lại (TC-51). Người dùng ngắt kết nối giữa chừng không huỷ việc ghi kết quả.

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| NFR-SAL-006-001 | Độ trễ tạo phiếu trả | p95 **< 150 ms**, p99 **< 400 ms** (máy dev) | integration test + log `DurationMs` |
| NFR-SAL-006-002 | Tính tiền hoàn (hàm thuần) | 1.000 dòng **< 5 ms** p95 | micro-benchmark |
| NFR-SAL-006-003 | Bảo toàn tổng khi phân bổ | **10.000** bộ ngẫu nhiên ⇒ `Σ == total` **100 %** | property-based test (**TC-15**) |
| NFR-SAL-006-004 | Idempotent khi gửi trùng | **100** lần cùng `IdempotencyKey` ⇒ **1** phiếu, **0** exception | integration test (**TC-09**) |
| NFR-SAL-006-005 | Chống trùng bút toán kho & hoàn tiền | **100** lần gọi lại cùng yêu cầu ⇒ **1** bút toán mỗi `(dòng chứng từ, MovementType)`; **1** lần hoàn tiền | integration test: kho **TC-20** (gọi `NhanHangAsync`); hoàn tiền **TC-17** + NFR-007 |
| NFR-SAL-006-006 | Không "thành công giả" | **0** lần `UPDATE … WHERE` 0 dòng bị coi là thành công | test + review (**TC-08**) |
| NFR-SAL-006-007 | Không hoàn tiền hai lần | **0** lần gọi cổng 2 lần cho cùng khoá | test + metric `sales_refunded_minor_units_total` (**TC-17**) |
| NFR-SAL-006-008 | Log/ETO có `CorrelationId` | **100 %** chuyển trạng thái | integration (**TC-25**) |
| NFR-SAL-006-009 | Truy vấn danh sách phiếu | p95 **< 100 ms** với **1 triệu** phiếu | test tải + index §5.1 |
| NFR-SAL-006-010 | Không setter công khai / không `double`-`float` | **0** xuất hiện | test reflection (**TC-27**, **TC-30**) |
| NFR-SAL-006-011 | Cách ly tenant | A **không** đọc/ghi được phiếu của B | integration (**TC-28**) |
| NFR-SAL-006-012 | Không trùng mã lỗi ở 2 nơi | **0** `eCommerce:Return:*` khai ngoài consts của Sales | test quét mã nguồn |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | Happy path đầy đủ | **Integration** | tạo → duyệt → nhận hàng (`Restock`) → hoàn tiền → đóng | phiếu `Closed`; 1 bút toán kho; 1 lần hoàn; trục 4 `Returned` | BR-001/002/015 |
| **TC-02** | Ngoài cửa sổ đổi trả | Unit | đơn giao cách đây `ReturnWindowDays + 1` | `BusinessException` `eCommerce:Return:0005` | BR-001 |
| **TC-03** | Đơn chưa giao | Unit | `FulfillmentStatus = OutForDelivery` | `0005` | BR-001 |
| **TC-04** | Trả vượt số đã bán (guard domain) | Unit | dòng đơn `Quantity = 2`, yêu cầu trả `3` | `eCommerce:Sales:0011` (nhãn `0003`, ADR-10); 0 phiếu mới | **BR-004** |
| **TC-05** | Trả vượt số đã bán (hàng rào **DB**) | **Integration** | chèn thẳng SQL `ReturnedQuantity = Quantity + 1` | DB **chặn** (CHECK) | ⭐ **BR-004**, ADR-11 |
| **TC-06** | Mọi cạnh **sai** của 3 bảng §3 | Unit (lý thuyết hoá) | `Closed → Requested`, `Rejected → Approved`, `Succeeded → Processing`, `NotRequired → Pending`; thêm (`D-140`): tạo phiếu cho đơn `Cancelled`, nhận đợt có `ReceivedQuantity` luỹ kế **giảm** | NÉM `eCommerce:Sales:0010` (nhãn `0001`/`0006`, `D-140`), trạng thái phiếu không đổi, 0 ghi (đơn `Cancelled`: 0 phiếu mới, không đi tới `ChuyenKetThuc`); không khẳng định chuỗi `lyDo` | **BR-001/015** |
| **TC-07** | Thiếu `ReasonCode`/actor | Unit | `RejectReturn` không lý do | `0004` | BR-014 |
| **TC-08** | `UPDATE … WHERE` 0 dòng | **Integration** | 2 luồng cùng duyệt 1 phiếu: (i) luồng kia chờ khoá theo phiếu rồi mới đọc; (ii) luồng kia đã nạp phiếu **trước** lúc bên thắng commit (khoá không che được) | 1 thắng; luồng kia không được coi là thành công, 0 ghi: (i) đọc sau commit nên thấy phiếu đã duyệt ⇒ `eCommerce:Sales:0010` (khớp TC-49 (iii)); (ii) ⇒ **`eCommerce:Return:0002`** | **BR-022**, NFR-006 |
| **TC-09** | Tạo phiếu gửi trùng | **Integration** | 2 request cùng `IdempotencyKey`, cùng payload | **1** phiếu; lần 2 `AlreadyExists = true`; 0 exception | **BR-003**, NFR-004 |
| **TC-10** | Cùng khoá + **khác** payload *(F7 phần `PayloadHash` — đã sửa ở `W30-2b`, xem §36)* | Unit — đã có: `OrderReturnTaoPhieuTests.TC10_cung_khoa_khac_noi_dung__NEM_Messaging_0001` | sửa 1 ký tự trong payload | `eCommerce:Messaging:0001` | **BR-003** (E15) |
| **TC-11** | Webhook sàn gửi trùng | **Integration** | cùng `partnerReturnId` 2 lần | **1** phiếu | BR-003 |
| **TC-12** | `ShipmentReturnedEto` chưa đối soát | Unit — đã có: `OrderShipmentReturnedTests.TC12_chua_doi_soat__tu_choi__Warning_va_metric__0_ghi__khong_dau_doc_guard` | `StatusSource` = `Webhook`/`Pull`/`Command`, hoặc `ConfirmedAtUtc = null` với mọi nguồn; rồi gửi bản đã đối soát của cùng vận đơn | **từ chối** + log `Warning` + `messaging_inbox_failed_total{module="sales",reason="shipment_return_unconfirmed"}` +1; đơn không đổi, **không** nhập kho; bản đã đối soát tới sau vẫn áp được | kế thừa `SHP-002` BR-004 |
| **TC-13** | Hoàn vượt số đã thu | Unit | đã thu `100.000`, hoàn `150.000` | `0007` (**so minor units**) | **BR-007/009** |
| **TC-14** | Hoàn qua cổng khi chưa thu tiền | Unit — đã có: `OrderReturnHoanQuaCongTests.TC14_don_chua_thu_tien__NEM_Return_0008__0_ghi` | `PaymentStatus = Unpaid` | `0008` | **BR-009** |
| **TC-15** | Phân bổ hoàn một phần bảo toàn tổng | Unit (property) | 10.000 bộ ngẫu nhiên (trọng số = giá trị dòng) | `Σ phần == tổng` **100 %** | **BR-006**, NFR-003 |
| **TC-16** | `PartiallyRefunded` vs `Refunded` | Unit | hoàn 60 % rồi 40 % | trạng thái trục tài chính đổi **đúng**; so bằng minor units | **BR-007** |
| **TC-17** | 🚨 Timeout cổng ⇒ **không** retry mù *(✅ từ `W30-2f`)* | **Integration** + Unit — đã có: `OrderReturnHoanQuaCongTests.TC17_lan_truoc_chua_ro__hoan_lai_qua_cong_va_hoan_tay_deu_NEM_Sales_0010`; `ReturnRefundReconcileJobTests` các ca `TC17_*`, `*overdue*`; phần port ở `PaymentRefundPortQuaCongTests` | (i) cổng giả timeout; sau đó người bấm "hoàn lại"; (ii) lần trước đang `Processing`, rồi `Unknown`, mà hoàn tay đủ chứng từ (`D-657`); (iii) dòng chưa rõ, chạy job nhiều nhịp (`D-671`); (iv) dòng `Unknown` 25 giờ, chạy hai nhịp; (v) dòng 25 giờ mà bước ghi kết quả hỏng | (i) `RefundStatus = Unknown`; **không** có cạnh `Unknown → Processing`; chỉ job đối soát đưa ra khỏi `Unknown`; (ii) cả hai NÉM `eCommerce:Sales:0010`, 0 ghi; (iii) mỗi nhịp hỏi cổng đúng 1 lần, 0 lệnh hoàn, nhãn `unknown` chỉ +1; (iv) `overdue` = 2, `unknown` không tăng; (v) `overdue` vẫn +1 | ⭐ **BR-010**, NFR-007 |
| **TC-18** | `Succeeded` là **hấp thụ** | Unit | gọi hoàn lần nữa khi đã `Succeeded` | `0006` | BR-015 |
| **TC-19** | Vượt `MaxRefundAttempts` *(✅ từ `W30-2f`)* | Unit + **Integration** ((iii), (iv): cổng giả, bật cờ) — đã có: `OrderReturnHoanQuaCongTests` các ca `TC19_*`; `SalesOrderReturnHostTests.W302f_TC19_iii_iv_TC51_v_het_luot_cong__hoan_tay_mot_phan_roi_qua_cong_NEM_Return_0010__hoan_tay_du` | (i) `Failed` **qua cổng** 3 lần (cổng từ chối có mã, mỗi lần API NÉM `Return:0016` — `D-670`), thử qua cổng lần 4; (ii) hoàn tay 3 lần rồi hoàn qua cổng lần đầu; (iii) `Failed` qua cổng 3 lần rồi hoàn tay đủ tiền, đủ chứng từ; (iv) như (iii) nhưng hoàn tay **một phần**, rồi hoàn qua cổng (`D-657`) | (i) NÉM `eCommerce:Return:0010`; (ii) **không** ra `Return:0010` (lần hoàn tay không đếm); (iii) `RefundStatus = Succeeded`, đúng 1 dòng `Method = 1`; (iv) NÉM `eCommerce:Return:0010`, 0 lời gọi cổng ở lần này | **BR-010** |
| **TC-20** | Nhập kho **đúng một** bút toán | **Integration** — đã có: `SalesOrderReturnHostTests.TC20_goi_lai_cung_dot_100_lan__mot_but_toan__phieu_khong_doi`, `TC20_cung_dot_song_song__mot_ben_ghi__ben_kia_phat_lai` | gọi `NhanHangAsync` 100 lần cùng `receiptRevision` (cổng đồng bộ — không qua ETO) | **1** bút toán mỗi `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)`: `CustomerReturn` cho mỗi dòng chứng từ (+ `DamagedIn` cho dòng chứng từ nhánh `-L`); hai dòng phiếu trả cùng SKU cùng nhánh ⇒ **1** bút toán, không phải 2 (TC-45 (ii)) | ⭐ **BR-012**, NFR-005 |
| **TC-21** | Đóng phiếu khi hàng chưa xử lý | Unit + **Integration** | (i) `GoodsStatus = Awaiting`, `RequireGoodsReceipt = true`; (ii) `RequireGoodsReceipt = false`, phiếu `Awaiting` đã hoàn **đủ** tiền | cả hai NÉM `eCommerce:Sales:0010` (nhãn `0011`, `D-140`), phiếu không đổi trạng thái, 0 ghi; không khẳng định chuỗi `lyDo` | **BR-015** |
| **TC-22** | Đóng phiếu khi tiền chưa ngã ngũ | Unit | `RefundStatus = Unknown` | `0012` | **BR-015** |
| **TC-23** | Thuế hoàn theo **snapshot**, không tính lại | Unit | đặt hàng ở mức 8 %, sau đó đổi phân loại sang 10 %, rồi trả hàng | `TaxAmountSnapshot` của dòng trả **bằng** `OrderLine.TaxAmount` lúc đặt (mức 8 %), thuế hoàn dựa trên số này — không đổi theo phân loại mới (`OrdReturnLines` chỉ có `TaxAmountSnapshot`, không có cột thuế suất — §15.3 #7) | ⭐ **BR-005**, `XC-006` BR-002 |
| **TC-24** | `Σ thuế hoàn theo dòng == tổng thuế hoàn` | Unit | nhiều dòng khác mức thuế | khớp | `XC-001` BR-010 |
| **TC-25** | ETO phát **cùng** UoW + đủ trường + một mã tương quan | **Integration** + Unit — đã có: (i) `SalesOrderReturnHostTests.TC25_su_kien_cung_UoW__rollback_thi_0_dong_outbox`; (ii) `OrderReturnCorrelationTests` các ca `D666_*`. Kế hoạch: (iii) `W30-4` | (i) rollback sau khi phát; (ii) đặt mã tương quan, chạy tạo → duyệt → nhận → hoàn → đóng, và nhánh từ chối, huỷ; rồi mã dài 100 ký tự (`D-666`); (iii) hoàn tay hai lần (`D-668`) | (i) **0** ETO trong outbox; ETO có `EventId`/`AggregateVersion`/`CorrelationId`/`ReturnId`; (ii) phiếu, mọi dòng lịch sử phiếu và lịch sử đơn, dòng `OrdRefunds` và ETO cùng một mã; mã dài được cắt còn 64 ký tự, thao tác vẫn thành công; (iii) `AggregateVersion` tăng nghiêm ngặt, có ít nhất một bước nhảy > 1 | **BR-014**, NFR-008 |
| **TC-26** | `OrdReturnHistory` **append-only** | **Integration** | cố `UPDATE`/`DELETE` bản ghi lịch sử | **không** có đường ở tầng ứng dụng; test SQL trực tiếp phải thấy lịch sử **không** bị đổi qua app service | **BR-013** |
| **TC-27** | Không setter công khai trên trục | Unit (reflection) | quét `OrderReturn` | **0** property `Status`/`GoodsStatus`/`RefundStatus` có setter công khai | **BR-001**, NFR-010 |
| **TC-28** | Cách ly tenant | **Integration** | tenant B đọc phiếu của tenant A | **`404`** (không `403`) | **BR-019**, NFR-011 |
| **TC-29** | **Không lồng hai khoá của Sales** trong một thao tác (ADR-12) | Unit (quét mã nguồn) | danh sách lời gọi `TryAcquireAsync`, **chỉ** trong `modules/Sales`, chỉ tính khoá `sales:*` (khoá module khác lấy bên trong không tính) | **0** chỗ acquire khoá Sales thứ hai khi đang giữ khoá Sales đầu; tên khoá đúng khuôn `sales:return:{tenant}:{id}` | **ADR-12**, BR-016 |
| **TC-30** | Không `double`/`float` trong Sales | Unit (reflection) | entity/DTO/ETO | **0** xuất hiện | **BR-008**, NFR-010 |
| **TC-31** | Metric nằm trong registry + nhãn hữu hạn | Unit | so tên metric phát ra với `eCommerceMetricNames.All` | **0** tên ngoài registry; **0** nhãn cấm | **BR-021**, `XC-005` TC-06/TC-07 |
| **TC-32** | `[Authorize]` cấp class + permission đã định nghĩa | **Integration** | gọi API không token / thiếu quyền | `401` / `403`; **0** app service thiếu `[Authorize]` | **BR-018** |
| **TC-33** | Hoàn tiền tay thiếu chứng từ | Unit + **Integration** | `RecordManualRefundAsync` không `EvidenceReference`, rồi `EvidenceReference` = một ký tự tab; chèn thẳng SQL `OrdRefunds` với `Method = 1` + `EvidenceReference` = `NULL` rồi = chuỗi toàn dấu cách | cả hai lời gọi `0013`; **DB CHECK** `CK_OrdRefunds_HoanTay_CoChungTu` (§5.1) chặn cả hai lần chèn | **BR-009** (A5) |
| **TC-34** | Hàng hỏng ⇒ cặp `CustomerReturn` + `DamagedIn` nguyên tử, `Available` **không** tăng (`D-132`) *(✅ có code từ `W30-2c`, xem §36)* | Unit + **Integration** — đã có: `HangLoiKhachTraTests`; `OrderReturnNhanHangTests.TC34_vii_gan_chung_tu_dung_nhanh`; `SalesOrderReturnHostTests.TC34_hang_loi_vao_kho_nhung_khong_ban_duoc`, `TC34_iv_DamagedIn_hong__rollback_ca_dot`; (vi) ở TC-45 (i) | (i) nhận 2 `Damaged`; (ii) như (i) cho `ReturnToSupplier`; (iii) `Restock`; (iv) gateway giả làm `DamagedIn` ném; (v) gọi lại cùng khoá; (vi) một lần nhận trộn `Restock` SKU A (q1) + `Damaged` SKU B (q2) (`D-139`); (vii) `GanChungTuKho` cho dòng `Damaged` | (i) `OnHand +2`, `Damaged +2`, `Available` không đổi, đúng 1 `CustomerReturn` + 1 `DamagedIn` cùng `ReferenceLineId`; (ii) như (i); (iii) chỉ `CustomerReturn`, `Available +q`; (iv) **0** bút toán, `InvItems` không đổi, **NÉM**; (v) không thêm bút toán; (vi) đúng **2** chứng từ `TH-{ReturnNumber}-1` (`Restock`) và `TH-{ReturnNumber}-1-L` (hàng lỗi) — A: 1 `CustomerReturn`; B: 1 `CustomerReturn` + 1 `DamagedIn` (`D-139`), không nhánh nào bị nuốt; (vii) vẫn **NÉM** (không nới — ca cũ giữ nguyên). Có sẵn: `Wp04TonKhoChieuTests` (`DamagedIn` không đổi `OnHand`) | ⭐ **BR-011**, **BR-012** |
| **TC-35** | Không giành được khoá ⇒ **NÉM** | Unit | lock busy, gọi từ API | `eCommerce:Lock:0001` (không im lặng) | **BR-017** |
| **TC-36** | Job định kỳ bỏ qua có log + metric | Unit — đã có: `ReturnRefundReconcileJobTests.TC36_khoa_job_ban__khong_NEM__log_va_metric_lock_skipped__khong_hoi` | lock busy, gọi từ job | **không** ném; có log **và** metric `lock_skipped_total{module="sales"}` | **BR-017** |
| **TC-37** | Không có endpoint báo cáo trên bảng giao dịch | Unit (reflection) | quét `IOrderReturnAppService`/`OrderReturnAppService` và controller RMA | **0** method trả số liệu tổng hợp (doanh thu/lãi gộp/Σ hoàn theo kỳ); chỉ có `GetAsync`/`GetListAsync` chi tiết chứng từ. Đỏ ⇒ ai thêm endpoint báo cáo vào Sales | **BR-020** |
| **TC-38** | Ghi sổ khách ở mốc `Delivered` + đảo qua một cửa, cùng UoW *(`D-133`, `D-168`, `D-490`, `D-664` — ✅ có code từ `W30-2d`, xem §36)* | **Integration** + Unit — đã có: `SalesSoKhachHostTests` và `DonHangSoKhachTests`, các ca `TC38_*`, `D664_*`, `B2_NEM__*`; (iv) ở `TC14_gui_lai_va_giao_lai_100_lan__mot_lan_ghi_so`; (vii) `SalesModuleKienTrucTests.Sales_khong_goi_ICustomerLedger`, `Mot_cho_goi_duy_nhat` | (i) `OutForDelivery → Delivered`, có khách; (ii) không khách; (iii) cổng giả ném khi ghi sổ; (iv) dấu đã có; (v) đơn `Returned` do giao thất bại, hoặc đơn `Delivered` mà dấu null (giả lập nhập Nhanh) rồi đóng phiếu trả; (vi) khách có hoá đơn POS + đơn Sales đã giao + một phiếu trả; (vii) quét mã `modules/Sales`; (viii) giao đơn tiền tệ `USD` có khách, `USD` không khách, `vnd` chữ thường có khách (`D-664`); thêm: đóng phiếu trả đơn có dấu, lần 2 ném giữa chừng | (i) `B1` gọi **đúng 1** lần, `tienHang = Subtotal − DiscountTotal`, `diemSuDung = noTang = 0`, `nguon = ORD:{Number}`, dấu ≠ null; (ii) 0 lời gọi, dấu null; (iii) trục thực hiện **không** đổi, 0 `OrdStatusHistory` mới, dấu null; (iv) không gọi lại; (v) **không** gọi `B2`; (vi) `DoiChieuSoDu.TienTichLuyKhop = true`; (vii) **0** lời gọi `ICustomerLedger`, **0** lời gọi `B1` ngoài hàm chuyển `Delivered`; (viii) `USD` có khách NÉM `eCommerce:Money:0001` (`400`), đơn, sổ khách và bút toán điểm không đổi; `USD` không khách giao được, 0 ghi sổ; `vnd` ghi sổ như (i); đóng phiếu: `B2` gọi **1** lần đúng tham số BR-023, rollback ⇒ sổ khách **không** đổi | **BR-023** |
| **TC-39** | Số lượng cùng một kiểu trên chuỗi đơn → trả → kho (`D-134`) *(✅ từ `W30-2g`)* | Unit (kiến trúc, reflection) — đã có: `OrderReturnApiTests.TC39_so_luong_cung_mot_kieu_tren_chuoi_don_tra_kho` | so CLR type của `OrderLine.Quantity`, `OrderLine.ReturnedQuantity`, `OrderReturnLine.Quantity`, `OrderReturnLine.ReceivedQuantity`, phần tử `Quantity` trong tham số mọi method `ICustomerReturnGateway` (từ `W30-4` trừ đúng method chỉ đọc `KiemKhoNhanAsync`, loại **theo tên** — `D-682`), `StockReservation.Quantity` và DTO tương ứng | **cùng một** CLR type; đổi lẻ một chỗ ⇒ đỏ | **BR-004**, F14 |
| **TC-40** | 🚨 Tiền hoàn dòng có giảm giá cả dòng, `Quantity > 1`, trả một phần *(F18 — đã sửa ở `W30-2b`, xem §36)* | Unit — đã có: `OrderReturnTaoPhieuTests`, các ca `TC40_*` | dòng 3 × 100.000, `DiscountAmount` cả dòng 30.000, thuế 0 (các ca **(iii)(iv)(xi)** là test **hàm thuần** — luồng thật luôn có `r0 = 0`, `D-135`, `D-609`): (i) trả 1; (ii) trả 3; (iii) hàm thuần gọi `(r0 = 0, q = 1)` rồi `(r0 = 1, q = 2)`; (iv) hàm thuần: giảm 10.000 chia 3 (không chia hết) trả 1/1/1; (v) có thuế 24.000 cả dòng (`D-136`); (vi) thuế cả dòng 10.000, `N = 3`, trả 1/1/1; (vii) `TaxRefundedAmount` của phiếu; (viii) đơn checkout 2 dòng `LineTotal` 200.000/100.000, `DiscountTotal = 10.000`, `TaxTotal = 29.000`, thuế/giảm dòng = 0, trả hết trong một phiếu (`D-138`); (ix) `Σ LineTotal = 0` mà `TaxTotal > 0`; (x) đơn tặng, tổng cấp đơn = 0; (xi) hàm thuần: tổng đơn đổi giữa hai lần tính của một dòng đã có `r0 > 0`; (xii) đảo thứ tự dòng trong bộ nhớ | (i) `RefundAmount = 90.000`; (ii) `270.000`; (iii) tổng `270.000`; (iv) 3 lần cộng lại đúng `Σ` = `3 × UnitPrice − 10.000` từng đồng; (v) trả 1 ⇒ `TienHang = 90.000`, `Thue = 8.000`, **`RefundAmount = 98.000`**, `tienHangTra = 90.000`; trả 1/1/1 ⇒ `Σ RefundAmount = 294.000 = LineTotal`, `Σ Thue = 24.000`; (vi) `Σ Thue = 10.000` từng đồng; (vii) `TaxRefundedAmount == Σ Thue` các dòng; (viii) `Dc = 6.667/3.333`, `Tc = 19.333/9.667`, `Σ RefundAmount = 319.000 = GrandTotal − ShippingTotal`, `TaxRefundedAmount = 29.000`, `Σ tienHangTra = 290.000 = Subtotal − DiscountTotal`; (ix) NÉM `InvalidAllocationRatio`, 0 phiếu; (x) không NÉM, `Dc = Tc = 0`; (xi) NÉM (hàng rào luỹ kế), 0 phiếu mới; (xii) cùng `Dc_i`/`Tc_i` theo `OrderLine.Id`. Công thức cũ cho (i) = 70.000, (ii) = 210.000 | ⭐ **BR-005**, **BR-006** |
| **TC-41** | 🚨 Nhận hàng **nhiều đợt** *(F17, `D-137` — ✅ đã sửa ở `W30-2c`, xem §36)* | **Integration** + Unit — đã có: `SalesOrderReturnHostTests.TC41_hai_dot__kho_tang_dung_phan_them__TC37_don_Returned_khong_cho_tien`, `TC41_dot_sai__NEM_Sales_0010__khong_ghi_gi`; `OrderReturnNhanHangTests` các ca `TC41_*`, `D661_*` | phiếu 1 dòng `Quantity = 2`, `Restock`: nhận 1 (`receiptRevision = 1`) rồi nhận luỹ kế 2 (`receiptRevision = 2`); thêm: (i) phát lại `rev = 2` với số luỹ kế **khác**; (ii) `rev` nhảy (`last + 2`) hoặc lùi; (iii) đợt 2 đổi `Disposition` của dòng đã nhận; (iv) đợt mới mọi `delta = 0`; (v) đợt có dòng `Restock` + dòng hàng lỗi; (vi) unit: cổng nhận **delta**, không nhận luỹ kế; (vii) gọi lại `rev = 2` cùng số luỹ kế, kể cả khi kèm dòng `0` + `Unset` hoặc bỏ bớt dòng (`D-661`); (viii) gửi `ReceivedQuantity` giảm | `OnHand` +1 rồi +1 (tổng +2), 2 chứng từ `TH-{ReturnNumber}-1`/`-2` (số lượng `1`/`1` = delta); (vii) 0 nhập, trả DTO hiện tại; (viii) NÉM `eCommerce:Sales:0010` + `lyDo` (`D-140`; mọi nhánh NÉM khác của ca này cùng mã), 0 ghi; (i) NÉM, `OnHand`/`ReceivedQuantity`/`LastReceiptRevision` không đổi; (ii) NÉM, 0 ghi; (iii) NÉM `PhieuTraKhongHopLe`; (iv) NÉM, không tiêu revision; (v) đúng **một chứng từ mỗi nhánh** (`D-139`, chi tiết TC-45): `TH-{ReturnNumber}-{rev}` cho `Restock`, `TH-{ReturnNumber}-{rev}-L` cho hàng lỗi, không chứng từ rỗng; (vi) tham số gửi cổng = delta; phiếu `Received`, đơn `Returned` chỉ khi mọi dòng đã nhận đủ **và** kho đã nhận đủ delta | ⭐ **BR-012** |
| **TC-42** | 🚨 Phiếu thứ hai trên cùng đơn *(F16, `D-135` — ✅ code ở `W30-2a`, xem §36)* | **Integration** + Unit — đã có: (iv)(vii)(viii) và (xii) chiều phiếu `Requested` ở `SalesOrderReturnHostTests`, các ca `CR3_*`; (vi) ở `OrderReturnTienHoanTests.TC34_huy_tra_ve_Open__tao_lai_duoc`, `TC35_*`. Ca còn lại rà ở `W30-4` | (i) phiếu 1 `Requested`, tạo phiếu 2; (ii) phiếu 1 `Approved`; (iii) phiếu 1 `Rejected`; (iv) phiếu 1 `Cancelled`, tạo phiếu 2; (v) phiếu 1 `Closed`; (vi) unit `OrderStateMachine`: `CoCanh(Closure, ReturnRequested, Open)` và `(ReturnApproved, Open)` = true, `(PartiallyReturned, Open)` = false, từ `ReturnRejected`/`Returned`/`Cancelled` sang `Open` ⇒ `0006`, tập cạnh `Closure` đúng 9 phần tử; (vii) huỷ phiếu `Requested`; (viii) huỷ phiếu `Approved` chưa có bút toán kho; (ix) huỷ phiếu `Approved` đã nhận một phần (đơn `PartiallyReturned`); (x) huỷ lệch (phiếu `Requested`, đơn `Open`); (xi) phiếu 1 `Rejected`/`Received`, tạo phiếu 2; (xii) huỷ **lệch chéo**: phiếu `Requested` mà đơn `ReturnApproved`, và chiều ngược lại (phiếu `Approved`, đơn `ReturnRequested`) | (i)(ii) NÉM `Order:0001`, `ReturnedQuantity` không đổi, 0 phiếu mới; (iii)(v) NÉM `Order:0006`; (iv) trục 4 về `Open` (đúng 1 `OrdStatusHistory` `Closure` 1→0 reasonCode `HUY_TRA`, nhãn "Thành công"), `ReturnedQuantity` nhả, phiếu 2 tạo được; (vi) 2 cạnh mới có, `PartiallyReturned → Open` không có, 9 cạnh `Closure` (thêm cạnh lẻ là đỏ); (vii)(viii) đơn `Open`, đúng 1 `OrdStatusHistory` `Closure` reasonCode `HUY_TRA`; (ix) huỷ NÉM, phiếu + đơn + `ReturnedQuantity` không đổi; (x) huỷ NÉM `Order:0001`, 0 ghi; (xi) tạo phiếu 2 NÉM `Order:0006`, 0 phiếu mới; (xii) cả hai chiều NÉM `Order:0001`, phiếu + đơn + `ReturnedQuantity` + lịch sử không đổi. `HuyAsync` phải **tự so** trước khi chuyển: cả hai cạnh `→ Open` đều hợp lệ trong bảng cạnh nên máy trạng thái **không** bắt được ca này; bỏ phép so ⇒ đỏ | **BR-001**, **BR-004** |
| **TC-43** | Hoàn tay vượt trần / thiếu chứng từ trên đường đã dựng *(F20 — ✅ đã sửa ở `W30-2e`, xem §36)* | Unit + **Integration** — đã có: `OrderReturnHoanTayTests` các ca `TC43_*`, `TC33_TC43_*`; `SalesOrderReturnHostTests.TC33_TC43_thieu_chung_tu_hoac_vuot_tran__NEM__0_ghi`; ca chen nhau: `OrderReturnHoanChenNhauTests`, `OrderReturnHoanQuaCongTests.Chen_nhau_vuot_tran_giao_dich_luc_chuan_bi__NEM_Return_0007` | `GhiNhanHoanTienAsync` với `soTien` lớn hơn Σ `RefundAmount` của phiếu; không `EvidenceReference`; hai lần cộng dồn vượt trần; lần hoàn khác chen vào làm port ném `Payment:0002`, rồi port ném mã khác (`D-667`) | NÉM (`0007` vượt trần / `0013` thiếu chứng từ), `RefundedAmount` không đổi; `Payment:0002` ⇒ ra `0007`, 0 dòng `OrdRefunds`; mã khác giữ nguyên | ⭐ **BR-009** (A5) |
| **TC-44** | Guard tạo phiếu: đơn chưa giao / ngoài cửa sổ / cùng khoá khác nội dung *(F19, F7 phần `PayloadHash` — đã sửa ở `W30-2b`, xem §36)* | **Integration** — đã có: `SalesOrderReturnHostTests.TC44_guard_tao_phieu__khong_phieu_moi__khong_giu_cho` | đơn `FulfillmentStatus ≠ Delivered` tạo phiếu; đơn giao quá `ReturnWindowDays`; cùng `IdempotencyKey` + `PayloadHash` khác | `0005` (không tạo phiếu, không giữ chỗ `ReturnedQuantity`); `Messaging:0001` thay vì trả phiếu cũ | **BR-001**, **BR-003** |
| **TC-45** | 🚨 Đợt nhận trộn `Restock` + hàng lỗi: tối đa hai chứng từ mỗi đợt, gộp theo SKU, cùng một UoW *(`D-139` — ✅ có code từ `W30-2c`, xem §36)* | **Integration** + Unit — đã có: `SalesOrderReturnHostTests.TC45_i_dot_tron_cung_SKU__hai_chung_tu__hai_dong_phieu_gan_dung_nhanh`, `TC45_ii_hai_dong_cung_SKU_cung_nhanh__gop_mot_dong_chung_tu`, `TC45_iii_nhanh_hang_loi_NEM__chung_tu_Restock_cung_rollback`; (iv) ở TC-20, (v) ở TC-34; (vi) `OrderReturnNhanHangTests.TC41_vi_cong_nhan_phan_tang_them__TC45_vi_khong_hai_loi_goi_cung_so` | (i) một đợt, hai dòng phiếu trả **cùng SKU** khác nhánh (`Restock` q1, `Damaged` q2); (ii) một đợt, hai dòng `Restock` **cùng SKU**; (iii) cổng giả làm lời gọi nhánh `-L` NÉM (lời gọi `Restock` đã chạy trước); (iv) phát lại cùng `rev` cùng số luỹ kế; (v) đợt chỉ có dòng hàng lỗi; (vi) unit: ghi lại mọi lời gọi cổng của một đợt | (i) **2** chứng từ `TH-{ReturnNumber}-{rev}` và `…-{rev}-L`, mỗi chứng từ **1** dòng SKU đó; `OnHand +q1+q2`, `Damaged +q2`, `Available +q1`; (ii) **1** dòng chứng từ = Σ delta, cả hai dòng phiếu trả gắn cùng `LedgerEntryId`/`chungTuId` (không va unique `(TenantId, StockDocumentId, Sku)`); (iii) **0** chứng từ, **0** bút toán, `ReceivedQuantity`/`LastReceiptRevision` không đổi, NÉM ra ngoài (cả đợt rollback, kể cả chứng từ `Restock` đã tạo); (iv) 0 chứng từ mới, 0 lời gọi cổng, trả DTO hiện tại; (v) chỉ `TH-{ReturnNumber}-{rev}-L`, **không** có `TH-{ReturnNumber}-{rev}` (không chứng từ rỗng); (vi) không có hai lời gọi cổng cùng `number`; thứ tự `Restock` trước, `-L` sau | ⭐ **BR-011**, **BR-012** |
| **TC-46** | `ShipmentReturnedEto` đã xác nhận ⇒ đơn tới `ReturnConfirmed` *(✅ từ `W30-2h`, `D-651`)* | **Integration** + Unit — đã có: `SalesReturnShipmentHostTests.TC46_i_vi__AwaitingPickup_toi_ReturnConfirmed__3_dong__giao_lai_0_dong__0_chung_tu_kho`, `TC46_ii_toi_v__so_dong_lich_su_theo_trang_thai_cua_don`; `OrderShipmentReturnedTests.TC46_i_iv_vi__toi_ReturnConfirmed__SystemJob__giao_lai_0_lich_su`, `TC46_v__da_ve_hang__bo_qua__log_Information__0_ghi` | `StatusSource = Reconciliation` + có `ConfirmedAtUtc`; đơn đang (i) `AwaitingPickup`, (ii) `OutForDelivery`, (iii) `DeliveryFailed`, (iv) `Returning`, (v) `ReturnConfirmed`; (vi) giao lại đúng sự kiện của (i) | (i)–(iv) đơn `ReturnConfirmed`, số dòng lịch sử mới = 3 / 2 / 2 / 1, tác nhân `SystemJob`, 0 chứng từ kho, 0 phiếu trả, 0 đổi trục tiền; (v) 0 ghi; (vi) 0 lịch sử mới. Handler dừng ở `Returning` ⇒ đỏ | **BR-002**, **BR-003**, `SHP-002` §7.1/`TC-32` |
| **TC-47** | `ShipmentReturnedEto` mà đơn không có đường đi ⇒ DLQ *(✅ từ `W30-2h`, `D-651` (4))* | **Integration** ((i)(iv)(v)) + Unit (cả năm vế) — đã có: `SalesReturnShipmentHostTests.TC47_i__Delivered__mot_dong_DLQ__don_khong_doi__khong_de_ban_ghi_guard`, `TC47_iv__ghi_DLQ_hong_o_DB__NEM__0_ghi__phat_lai_duoc`, `TC47_v__don_da_ket_thuc_con_AwaitingPickup__mot_dong_DLQ__khong_NEM`; `OrderShipmentReturnedTests.TC47_i__khong_co_duong_di__mot_dong_DLQ__don_khong_doi__khong_NEM`, `TC47_ii__khong_thay_don__mot_dong_DLQ`, `TC47_iii__sau_mot_dong_DLQ__su_kien_don_khac_van_chay`, `TC47_iv__ghi_DLQ_hong__NEM__0_ghi__phat_lai_duoc`, `TC47_v__don_da_ket_thuc_ma_truc_1_con_do_dang__DLQ__khong_NEM_Order_0006` | (i) đơn `Delivered`; (ii) không thấy đơn; (iii) sau (i) gửi sự kiện kế tiếp của đơn khác; (iv) làm việc ghi DLQ hỏng; (v) đơn trục 1 còn `AwaitingPickup` mà trục 4 đã `Returned` (đường cũ A7), rồi đơn `IsCancelled` | (i)(ii)(v) đúng **một** dòng DLQ, đơn không đổi, 0 lịch sử ((v): **không** NÉM `Order:0006`); (iii) sự kiện kế tiếp chạy bình thường; (iv) NÉM, 0 ghi, phát lại được | **BR-003** |
| **TC-48** | Đường trả hàng cũ bị chặn *(`D-653`, đã ký `D-658` — ✅ code ở `W30-2b`)* | **Integration** — đã có: `DonHangTraHangCuHostTests`; (iv) `DonHangControllerTraHangTests` | `TraHangAsync`: (i) đơn đã giao; (ii) đơn chưa giao, trả một phần; (iii) đơn chưa giao, trả hết; (iv) mở màn chi tiết đơn đã giao; (v) đơn `Delivered` đã `Returned`, gọi lại | (i)(ii) NÉM `eCommerce:Order:0010`, 0 chứng từ `TH-*`, đơn không đổi; (iii) như cũ; (iv) trang không có `nut-tra-hang`; (v) **không** NÉM, trả trạng thái hiện tại, 0 ghi | **BR-002**, A7 |
| **TC-49** | Bản đồ mã của Host cho các mã ở §6.2 *(✅ (i) từ `W30-2a`, (ii)(iii) từ `W30-2g`; `D-654`; khuôn `TC-68` của `shp-003`)* | **Integration** (HTTP host) — đã có (i): `SalesOrderReturnHostTests.TC49_i_ban_do_ma_loi_cua_Host`; (ii)(iii): `SalesOrderReturnHostTestsHttp`, các ca `TC49_*` | (i) đọc bản đồ mã của Host; (ii) `POST /api/v1/order-returns` trả vượt số đã mua; (iii) duyệt lần hai một phiếu đã duyệt | (i) `Sales:0010` ⇒ `409`, `Sales:0011` ⇒ `400`, `Return:0016` ⇒ `409` (`D-670`), `Payment:0002` vẫn `403` (`D-667`), các mã khác đúng §6.2; (ii) HTTP `400`, thân lỗi mang `eCommerce:Sales:0011`, 0 phiếu mới; (iii) HTTP `409`, thân lỗi mang `eCommerce:Sales:0010`, phiếu không đổi. Xoá một dòng `options.Map` ⇒ ra `403` ⇒ đỏ | **BR-001**, **BR-004** |
| **TC-50** | Cạnh mới của trục tiền + đơn chưa thu tiền *(✅ bảng cạnh, (ii), (v) từ `W30-2a`; (i)(iii)(iv)(vii) từ `W30-2e`; (vi) từ `W30-2f`; AQ3 đã ký `D-658`)* | Unit + **Integration** — đã có: `OrderReturnHoanTayTests` và `SalesOrderReturnHostTests`, các ca `TC50_*`, `TC16_*`; (vi): `ReturnRefundReconcileJobTests.TC50_vi_lan_Unknown_da_tra_ma_tong_con_thieu__Pending` | (i) hoàn tay một phần (`Processing → Pending`); (ii) từ chối/huỷ phiếu đang `Pending`; (iii) "chốt tiền hoàn": (a) chưa hoàn đồng nào, từ `Pending`; (b) như (a) từ `Failed`; (c) đã hoàn một phần, từ `Pending`; (d) như (c) từ `Failed`; (e) thiếu lý do; (f) đang `Unknown`; (iv) đơn COD chưa thu: tạo phiếu, nhận đủ hàng, hoàn tay đủ chứng từ; (v) đóng phiếu khi `RefundStatus = Pending`; (vi) job đối soát: lần `Unknown` đã trả nhưng tổng còn thiếu; (vii) `RequireGoodsReceipt = true`, hoàn tay khi `GoodsStatus` là `Awaiting`, rồi `PartiallyReceived` (**AQ8, chờ người ký G2**) | (i) `RefundStatus = Pending`, `RefundedAmount` tăng đúng phần đã hoàn, 1 `RefundIssuedEto`; (ii) `NotRequired` cùng UoW; (iii) (a)(b) `NotRequired`; (c)(d) `Succeeded`; (e)(f) NÉM `eCommerce:Sales:0010`, 0 ghi; (iv) khởi đầu `Pending`, hoàn được tới trần phiếu, trục tài chính của đơn **không** đổi, có log `Warning`; (v) NÉM `0012`; (vi) `Pending`; (vii) cả hai NÉM `eCommerce:Sales:0010`, **0** dòng `OrdRefunds`, `RefundedAmount` không đổi. Mỗi lần đổi ⇒ đúng 1 `OrdReturnHistory` trục `Refund` | **BR-001**, **BR-009**, **BR-015** |
| **TC-51** | Hoàn qua cổng: cờ tắt mặc định, gọi cổng ngoài transaction, trả về nghĩa là tiền đã ra *(✅ từ `W30-2f`; AQ4 đã ký `D-658`)* | **Integration** (cổng giả) + Unit — đã có: `SalesOrderReturnHostTests` các ca `W302f_*`; `OrderReturnHoanQuaCongTests`; `ReturnRefundReconcileJobTests`; `PaymentRefundPortQuaCongTests` | (i) không đặt Setting; (ii) bật cờ, cổng giả đọc `OrdRefunds` bằng kết nối khác lúc bị gọi; (iii) bật cờ, cổng trả không rõ; (iv) làm UoW 2 hỏng khi cổng đã trả kết quả rõ, rồi chạy job đối soát (đồng hồ đẩy quá 15 phút); (v) phiếu đã hoàn tay một phần, bật cờ, hoàn nốt qua cổng; (vi) cổng từ chối có mã; (vii) cổng từ chối không kèm mã; (viii) gửi lại đúng `attemptNo` vừa dùng, hoặc hai lần bấm song song; (ix) cổng báo đã trả mà không kèm mã hoàn; (x) người dùng ngắt kết nối lúc đang gọi cổng | (i) NÉM `0015`, 0 ghi, 0 lời gọi cổng; (ii) thấy dòng `Processing` **đã commit**; (iii) DB giữ `Unknown` **và** API trả `502` `0009`; (iv) NÉM `0009`, dòng giữ `Processing`; sau job, phiếu theo đúng kết quả đã ghi ở `PayRefunds`, đúng một dòng lịch sử mới, `unknown` = 0, cổng vẫn chỉ bị gọi 1 lần; (v) dòng mới `Method = 0`, không vướng CHECK chứng từ, dòng hoàn tay cũ giữ `Method = 1`; (vi) NÉM `0016`, DB đã có `Failed` + mã; (vii) NÉM `0009`, dòng `PayRefunds` `KhongXacDinh`, hoàn tay sau đó bị chặn; (viii) NÉM `Sales:0010`, cổng bị gọi đúng 1 lần; (ix) `Succeeded`, `EvidenceReference = "PayRefunds:{id}"`; (x) kết quả vẫn được ghi | **BR-010**, NFR-007 |
| **TC-52** | Hoàn tay chống ghi trùng bằng `AttemptNo` *(✅ từ `W30-2e`, xem §36)* | **Integration** + Unit — đã có: `SalesOrderReturnHostTests` và `OrderReturnHoanTayTests`, các ca `TC52_*`, `TC01_TC52_*` | (i) `AttemptNo = last + 1`; (ii) gửi lại cùng số cùng nội dung; (iii) cùng số khác nội dung; (iv) nhảy số | (i) 1 dòng `OrdRefunds`, `Method = 1` kể cả khi `OrdReturns.RefundMethod = Original`; (ii) trả kết quả cũ, 0 ghi; (iii)(iv) NÉM `eCommerce:Sales:0010`, `RefundedAmount` không đổi | **BR-003**, **BR-009** |
| **TC-53** | Hàng rào DB mới của tiền hoàn *(✅ `W30-2a`)* | **Integration** (chèn thẳng SQL) — đã có: `PostgreSqlSal006HangRaoTienHoanTests`, các ca `TC53_*` | (i) dòng `OrdRefunds` thứ hai của cùng phiếu (khác `AttemptNo`, khác khoá) khi dòng trước `Processing` hoặc `Unknown`; (ii) `Method = 0`, `Status = 1` mà `ProviderRefundId` và `EvidenceReference` đều `NULL`; (iii) `OrdReturns` `Status = 5` với `RefundStatus = 1`; (iv) như (i) với `TenantId = NULL`; (v) `OrdReturnLines` có `ReturnedBeforeQuantity + Quantity > OrderLineQuantitySnapshot` | cả năm bị DB chặn, đúng tên `IX_OrdRefunds_TenantId_ReturnId_Open` ((i)(iv)), `CK_OrdRefunds_ThanhCong_CoBangChung`, `CK_OrdReturns_Dong_TienDaXong`, `CK_OrdReturnLines_Snapshot_HopLe` | **BR-005**, **BR-010**, **BR-015** |
| **TC-54** | Phiếu cũ sai tiền bị chặn *(✅ (iv) có từ `W30-2d`, (i)(iii)(v) từ `W30-2e`, (ii) từ `W30-2f`, xem §36; (vi) rà ở `W30-4`; AQ7 đã ký `D-658`)* | **Integration** + Unit — đã có (ii): `SalesOrderReturnHostTests.W302f_TC54_ii_phieu_cu_sai_tien__NEM_Sales_0010__0_lenh_hoan`, `OrderReturnHoanQuaCongTests.TC54_ii_phieu_cu_sai_tien__NEM_Sales_0010__0_ghi__0_loi_goi_cong`; (i)(iii)(v): `SalesOrderReturnHostTests` và `OrderReturnHoanTayTests`, các ca `TC54_*`; (iv): `SalesSoKhachHostTests.TC54_iv_TC55_ii_khong_dong_duoc__0_ghi`, `DonHangSoKhachTests.TC54_iv_phieu_cu_sai_tien__khong_dong_duoc__0_ghi` | phiếu dựng bằng SQL, hai cột phân bổ `NULL`, đã nhận đủ hàng: (i) hoàn tay đủ chứng từ; (ii) bật cờ, hoàn qua cổng giả; (iii) "chốt tiền hoàn" có lý do; (iv) đóng khi `RefundStatus = NotRequired`; (v) phiếu cũ chưa nhận hàng: từ chối hoặc huỷ; (vi) phiếu **mới** của đơn không có thuế/giảm cấp đơn: hoàn tay | (i)–(iv) NÉM `eCommerce:Sales:0010`, 0 dòng `OrdRefunds`, 0 lời gọi cổng, trạng thái không đổi; (v) được, `RefundStatus = NotRequired`; (vi) hai cột phân bổ `= 0` (không `NULL`), hoàn được | **BR-005**, **BR-009**, **BR-015** |
| **TC-55** | Phiếu quá hạn gửi hàng chỉ huỷ được *(✅ (ii) có từ `W30-2d`, (iii)(vi) từ `W30-2e`, (i)(iv)(v)(vii)(viii) từ `W30-2h`, xem §36; Q20 — `D-656`; AQ1 và mốc giờ duyệt đã ký `D-658`)* | **Integration** + Unit — đã có (i)(iv): `SalesReturnShipmentHostTests.TC55_i_iv__job_danh_dau_phieu_qua_han_dung_tenant__roi_huy_duoc`, `ReturnOverdueJobTests.TC55_i_qua_han__chi_GoodsStatus_NotReturned__mot_lich_su_Goods__tien_va_don_khong_doi`, `ReturnOverdueJobTests.TC55_iv_sau_khi_job_danh_dau__huy_duoc__don_ve_Open__nha_so_luong`; (v): `SalesReturnShipmentHostTests.TC55_v__da_hoan_tay_mot_phan__job_bo_qua__0_ghi`, `ReturnOverdueJobTests.TC55_v_da_chi_tien_hoac_dang_hoan__bo_qua__0_ghi__co_Warning`; (vii): `ReturnOverdueJobTests.TC55_vii_tao_20_ngay_truoc__duyet_1_ngay_truoc__chua_qua_han`; (viii): `ReturnOverdueJobTests.TC55_viii_Approved_khong_co_dong_lich_su_duyet__bo_qua__co_Warning`; (iii): `SalesOrderReturnHostTests.TC54_TC55_iii_TC50_vii__NEM_Sales_0010__0_ghi`, (iii)(vi): `OrderReturnHoanTayTests.TC50_vii_TC55_hang_chua_ve_du__NEM_Sales_0010__0_ghi`; (ii): `SalesSoKhachHostTests.TC54_iv_TC55_ii_khong_dong_duoc__0_ghi`, `DonHangSoKhachTests.TC55_ii_NotReturned__khong_dong_duoc__0_ghi__van_huy_duoc` | phiếu `Approved`, **giờ duyệt** đã qua quá `ReturnDeadlineDays × 24 giờ`, chưa nhận gì: (i) chạy job; rồi (ii) đóng; (iii) hoàn tay; (iv) huỷ. Phiếu khác, `RequireGoodsReceipt = false`: (v) đã hoàn tay một phần, quá hạn, chạy job; (vi) đã `NotReturned`, hoàn tay đủ chứng từ. Mốc hạn, chạy job: (vii) phiếu tạo 20 ngày trước, duyệt 1 ngày trước; (viii) phiếu `Approved` không có dòng lịch sử duyệt | (i) chỉ `GoodsStatus = NotReturned`; `RefundStatus` vẫn `Pending`, phiếu vẫn `Approved`, đơn không đổi, 1 lịch sử trục `Goods`, 0 lịch sử trục `Refund`; (ii)(iii) NÉM `eCommerce:Sales:0010`, 0 ghi; (iv) phiếu `Cancelled`, `RefundStatus = NotRequired`, đơn về `Open`, `ReturnedQuantity` nhả; (v) job bỏ qua, `GoodsStatus` vẫn `Awaiting`, 0 lịch sử mới, có log `Warning`; (vi) NÉM `eCommerce:Sales:0010`, 0 ghi; (vii) `GoodsStatus` vẫn `Awaiting`, 0 lịch sử mới; (viii) bỏ qua, 0 ghi, có log `Warning` | **BR-001**, **BR-015** |
| **TC-56** | Giao dịch còn lần hoàn chưa rõ nằm **ngoài** phiếu *(✅ (i) từ `W30-2e`, (ii) từ `W30-2f`; `D-657` (4), đã ký `D-658`)* | **Integration** — đã có (i): `SalesOrderReturnHostTests.TC56_i_giao_dich_con_lan_hoan_chua_ro__NEM_Payment_0011__0_ghi`; (ii): `SalesOrderReturnHostTests.W302f_TC56_ii_giao_dich_con_lan_hoan_chua_ro__NEM_Payment_0011__0_ghi__0_lenh_hoan`. Cùng khuôn cho đơn hai giao dịch đã thu ⇒ `Payment:0012` (`D-665`): `PaymentRefundPortTests.Hai_giao_dich_da_thu__NEM__khong_doan`, ca HTTP ở `W30-2g` | giao dịch gốc có một dòng `PayRefunds` không thuộc phiếu nào (dựng như lời gọi thẳng `HoanTienAsync`), trạng thái (a) `ChoXacNhan`, (b) `KhongXacDinh`: (i) hoàn tay đủ chứng từ; (ii) bật cờ, hoàn qua cổng giả | cả bốn tổ hợp NÉM `eCommerce:Payment:0011`, 0 dòng `OrdRefunds`, `RefundedAmount` không đổi; (ii) 0 lời gọi cổng | **BR-009**, **BR-010** |
| **TC-57** | Cùng vận đơn trỏ sang đơn khác ⇒ DLQ *(✅ từ `W30-2h`, `D-674`; khoá ở §7.3)* | Unit — đã có: `OrderShipmentReturnedTests.TC57_cung_van_don_tro_sang_don_khac__mot_dong_DLQ_XungDotPayload__khong_NEM__khong_doi`, `TC57_cung_van_don_khac_don__ghi_DLQ_hong__NEM__0_ghi__phat_lai_duoc` | hai đơn A, B cùng tenant, cùng `Returning`; gửi `ShipmentReturnedEto` đã đối soát của A, rồi gửi sự kiện cùng `ProviderCode` + `TrackingCode` nhưng `OrderId` = B; (i) sau đó gửi sự kiện của đơn C, mã vận đơn khác; (ii) làm việc ghi DLQ hỏng ở lần gửi của B, rồi gửi lại khi DLQ đã chạy | (i) sự kiện của B **không** NÉM, đúng **một** dòng DLQ lý do `XungDotPayload` mang nội dung của B, mô tả nêu `eCommerce:Messaging:0001`; A và B không đổi thêm, 0 lịch sử mới (B vẫn `Returning`); C tới `ReturnConfirmed`; (ii) NÉM, 0 ghi, gửi lại ra đúng một dòng DLQ. Handler NÉM ở (i) ⇒ đỏ | **BR-003** |
| **TC-58** | Phiếu chưa duyệt không hoàn tiền *(✅ từ `W30-4`, `D-681`)* | Unit — đã có: `OrderReturnHoanQuaCongTests`, các ca `TC58_*` (đủ (i)–(iv)); `OrderReturnTienHoanTests.TC58_phieu_chua_duyet__khong_hoan__NEM_Sales_0010` | `RequireGoodsReceipt = false`, phiếu `Requested`, đơn đã thu tiền: (i) hoàn tay đủ chứng từ; (ii) bật cờ cổng, hoàn qua cổng giả; (iii) chốt tiền hoàn có lý do; (iv) duyệt phiếu rồi hoàn tay | (i)(ii) NÉM `eCommerce:Sales:0010`, 0 dòng `OrdRefunds`, 0 lời gọi cổng, phiếu không đổi; (iii) được; (iv) được. Bỏ điều kiện ⇒ (i)(ii) đỏ | **BR-001**, **BR-009** |
| **TC-59** | Tạo và duyệt phiếu kiểm kho nhận *(✅ từ `W30-4`, `D-682`)* | Unit + **Integration** — đã có: `OrderReturnTaoPhieuTests`, các ca `TC59_*`; `SalesOrderReturnHostTests`, các ca `TC59_i_*`…`TC59_iv_*` | kho (a) đã ngừng, (b) không có: (i) tạo phiếu; (ii) duyệt phiếu; (iii) tạo xong, ngừng kho, gửi lại cùng khoá cùng nội dung; (iv) kho đã ngừng, từ chối một phiếu và huỷ một phiếu khác | (i) NÉM `eCommerce:Inventory:0002`, 0 phiếu, `ReturnedQuantity` và trục 4 không đổi; (ii) cùng mã, phiếu giữ `Requested`, đơn và lịch sử không đổi; (iii) trả phiếu cũ, `AlreadyExists = true`; (iv) cả hai được. Bỏ từng lời gọi kiểm kho ⇒ đỏ | **BR-001**, **BR-003** |
| **TC-60** | Màn hiện lý do thật của lỗi nghiệp vụ *(✅ từ `W30-4`)* | Unit (FE + màn MVC) + E2E — đã có: (i)–(iv) nhóm `thân lỗi thật của Host (TC-60)` ở `order-return-actions.test.ts` và `order-return-create.test.ts`; (i) thêm E2E `12-phieu-tra.spec.ts`, ca `D-682 · TC-60`; (v) `WebTraHangRollbackTests.TC60_v_man_MVC_hien_ma_va_lyDo__khong_hien_Message` | thân lỗi **thật** của Host (`error.message` là câu tiếng Anh chung của ABP), không dùng câu giả: (i) `Inventory:0002` ở tạo, duyệt, nhận hàng; (ii) `Order:0002` (dự phòng, §10); (iii) mã `eCommerce:*` không có câu riêng; (iv) `Sales:0010` ở form tạo; (v) màn MVC: lỗi có `lyDo`, rồi lỗi không có `lyDo` | (i)(ii) đúng câu ở §10; (iii)(iv) câu chung của màn + mã; (v) mã + `lyDo`, rồi mã + câu hướng dẫn chung. Mọi ca: không hiện `error.message`/`ex.Message` | §10, **BR-001** |

> **Dựng dữ liệu:** mọi ca hoàn tiền (TC-13, TC-14, TC-16…TC-19, TC-33, TC-43, TC-50…TC-52, TC-56) dựng phiếu **đã nhận đủ hàng**, trừ khi ca nói khác; nếu không sẽ đỏ vì guard §3.3 #2 chứ không vì điều đang kiểm.
>
> **Ca khác mà [SAL-006-arch](SAL-006-arch.md) §11 đòi, không cấp mã mới ở đây:** hai API cũ `RequestReturnAsync`/`ApproveReturnAsync` ném `Order:0010` (`D-652`) ⇒ `TC-36` của `sal-003`; tạo phiếu quá cửa sổ ⇒ TC-02, TC-44; nhận đủ hàng ⇒ đơn `Returned` ⇒ TC-41 và `TC-37` của `sal-003`. Khoá phân tán theo đơn (`BR-SAL-003-019`) là **nợ** `SAL-003-Q9` (`D-650`), không viết ở `W30-4`.

### 14.2 Fixture skeleton (xUnit)

```csharp
public class ReturnRmaTests
{
    /// TC-05 — hang rao DB: tra vuot so da ban thi CHECK chan (khong chi guard domain).
    [Fact]
    public async Task TC05_tra_vuot_so_da_ban_thi_DB_chan()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => ChenThangReturnedQuantityVuotSoLuong());
    }

    /// TC-17 — ADR-08: timeout KHONG duoc retry mu (neu khong se hoan tien 2 lan).
    [Fact]
    public async Task TC17_timeout_cong_thi_Unknown_va_KHONG_co_canh_retry()
    {
        var phieu = await TaoPhieuDaNhanDuHang();   // guard §3.3 #2
        CongGia.LapTrinhTimeout();

        // D-670: chua ro ket qua thi NEM, nhung Unknown da commit
        var loi = await Assert.ThrowsAsync<BusinessException>(() =>
            _sut.HoanQuaCongAsync(phieu.Id, new HoanQuaCongInput { AttemptNo = 1, SoTien = phieu.TongDeNghi }));

        Assert.Equal("eCommerce:Return:0009", loi.Code);
        Assert.Equal(ReturnRefundStatus.Unknown, await DocTrangThaiTien(phieu.Id));
        // Khong duoc co duong chuyen Unknown -> Processing
        await Assert.ThrowsAsync<BusinessException>(() =>
            _sut.HoanQuaCongAsync(phieu.Id, new HoanQuaCongInput { AttemptNo = 2, SoTien = phieu.TongDeNghi }));
    }

    /// TC-23 — thue hoan tinh tren SNAPSHOT, khong tinh lai theo cau hinh hien hanh.
    [Fact]
    public async Task TC23_thue_hoan_theo_snapshot_khong_tinh_lai()
    {
        var phieu = await DatHangVoiThue8PhanTram_RoiDoiPhanLoaiSang10();

        Assert.Equal(DongDonLucDat.TaxAmount, phieu.Lines.Single().TaxAmountSnapshot);
    }

    /// TC-29 — khong long hai khoa CUA SALES trong mot thao tac (tranh deadlock vong).
    [Fact]
    public void TC29_khong_co_cho_acquire_khoa_thu_hai_khi_dang_giu_khoa()
    {
        var viPham = QuetThuTuAcquireKhoa();
        Assert.True(viPham.Count == 0, "Thu tu khoa sai:\n" + string.Join("\n", viPham));
    }
}
```

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] **57 test case** ở §14.1 pass, phủ **hết 23 BR** và **12 NFR** (F16–F20 và phần so `PayloadHash` của F7 đã sửa — §36; trong TC-46…TC-57 đã có test: tất cả, trừ TC-54 (vi))
- [ ] **Mọi nhánh của 3 state machine (§3)** đều có test — **kể cả nhánh guard sai và trạng thái hấp thụ**
- [ ] **Hàng rào DB thực sự chặn**: `CHECK (ReturnedQuantity <= Quantity)` (TC-05) và UNIQUE `(TenantId, IdempotencyKey)` (TC-09) — kiểm bằng **chèn SQL trực tiếp**
- [ ] **Timeout cổng ⇒ `Unknown`, KHÔNG retry mù** (TC-17) — kèm job đối soát chạy được
- [ ] **`Σ thuế hoàn theo dòng == tổng thuế hoàn`** và thuế tính trên **snapshot** (TC-23/TC-24)
- [ ] **Hoàn tiền không xảy ra hai lần** (TC-17 + metric `sales_refund_unknown_total` = 0 ở cả hai nhãn, trong môi trường bình thường)
- [ ] **3 permission mới** (`Return.Receive`/`View`/`RefundManual`) đã thêm vào `eCommerceConsts` + provider **trước** khi đổi `[Authorize]` của app service (§9, §11); `Return.Request`/`Approve` **đã có**, không khai lại
- [ ] **`[Authorize]` cấp class** trên `OrderReturnAppService` (đã có `:15`) + test 401/403
- [ ] **`DbSet` `OrdRefunds`** khai báo trên `eCommerceDbContext` (nếu thiếu ⇒ `IRepository` không được đăng ký); 3 `DbSet` RMA đã có (`eCommerceDbContext.cs:217-225`)
- [ ] **`NULLS NOT DISTINCT`** cho mọi UNIQUE có `TenantId` (annotation, §5.1) — kiểm `indnullsnotdistinct` của 4 index mới trên DB thật
- [ ] **Metric mới** đã thêm vào `eCommerceMetricNames` **và** `XC-005` §5.1 đã cập nhật (F8)
- [ ] ⚠️ **Việc còn nợ ở module KHÁC được ghi rõ**: điều kiện bật hoàn qua cổng ở `PaymentHub` (AQ11, xác minh VNPay, phản hồi sai chữ ký — §11) · hợp đồng gateway hàng lỗi additive + xuất trả NCC/huỷ từ tồn Lỗi giảm `Damaged` ở Inventory (F6, `D-132`)
- [ ] Migration chạy được từ DB trống **và** trên DB đã có dữ liệu; seed idempotent
- [ ] Tài liệu này cập nhật khớp code

### 14.4 Definition of Ready (trước khi bắt đầu code)

- [ ] Tài liệu đã **Approved** (Kiến trúc trưởng + BA vận hành + Kế toán)
- [x] **`XC-001` (`Money`) có code** — ✅ `MoneyAllocator.cs:21` (F5 đã đóng)
- [x] **`XC-002` (`IIdempotencyGuard`, outbox) có code** — ✅ `IdempotencyGuard.cs:27`; ⚠️ phiếu trả chưa nối guard (F7)
- [x] **`SAL-003` xong** (trục 4 + `Order.ChuyenKetThuc` + `OrdStatusHistory`) — ✅ `Order.cs:419`
- [x] **PaymentHub có port hoàn tiền cho Sales + CHECK trần hoàn** — ✅ `RefundAsync` thật (`VnPayPaymentProvider.cs:235`); ✅ CHECK trần từ `S5` (F2); ✅ port phần hoàn tay từ `W30-2e`, phần qua cổng từ `W30-2f` (F4)
- [x] **Inventory có hợp đồng gateway hàng lỗi (additive) + UNIQUE chống trùng bút toán** — ✅ unique `(TenantId, ReferenceLineId, MovementType)` (`InventoryDbContextModelCreatingExtensions.cs:240`); ✅ `ICustomerReturnGateway.NhapHangLoiKhachTraAsync`, RMA đã gọi từ `W30-2c` (F6, `D-132`; TC-34; §36)
- [x] **`SHP-002` phát `ShipmentReturnedEto` có `ConfirmedAtUtc`** — ✅ `ShipmentDeliveryEtos.cs:70-91`; ✅ Sales nghe từ `W30-2h` (`OrderShipmentReturnedHandler`, §7.2)
- [ ] Mọi **câu hỏi mở (§15.1)** đã trả lời (đặc biệt **Q1** cửa sổ đổi trả, **Q3** phí vận chuyển, **Q5** hoá đơn điều chỉnh; **Q14**…**Q21** đã `Closed` — `D-135`…`D-138`, `D-609`, `D-654`, `D-656`, `D-657`); sáu câu `AQ1`, `AQ3`, `AQ4`, `AQ7`, `AQ8`, `AQ10` ([SAL-006-arch](SAL-006-arch.md) §10.1) đã ký `D-658`; `Q24`, `Q25` đã `Closed` (`D-668`, `D-669`); `Q8`, `Q26` đã `Closed` (`D-672`). `Q22`, `AQ11`, `AQ12`, `AQ13` không chặn code, nhưng chặn những việc ghi ở §15.1
- [ ] Đã xác minh **đặc tả API hoàn tiền của cổng** (chưa có tài liệu NCC trong repo — §7.3)

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai trả lời | Trạng thái | Ảnh hưởng nếu chưa trả lời |
|---|---|---|---|---|
| **Q1** | Cửa sổ đổi trả: **7 ngày** (đề xuất của `SAL-003:961`) có đúng thực tế? Có **khác theo kênh** (sàn thường 7–15 ngày) không? | BA + Vận hành | `Open` — đề xuất: **cấu hình theo tenant, mặc định 7**, có ngoại lệ theo kênh | Quá ngắn ⇒ từ chối oan; quá dài ⇒ rủi ro |
| **Q2** | Có cho phép **hoàn tiền TRƯỚC khi hàng về** (khách quen/uy tín) không? | BA + Kế toán trưởng | `Open` — đề xuất: **CÓ nhưng phải có quyền `.Approve`** (A4) + `GoodsStatus = Waived` + lý do. WP-30 **không** mở (chờ người ký G2 (AQ8)) | Nếu không cho phép ⇒ khách phải chờ hàng về mới có tiền (chậm, mất trải nghiệm) |
| **Q3** | **Phí vận chuyển** có được hoàn khi trả hàng? (toàn bộ / một phần / không) | BA + Kế toán trưởng | `Open` — đề xuất: **không hoàn** với "đổi ý", **hoàn toàn bộ** với "lỗi người bán/hàng lỗi" (theo `ReasonCode`) | Ảnh hưởng trực tiếp `RefundAmount` và `ShippingRevenue` trong `RepSalesDailyFact` (`rep-001:444`) |
| **Q4** | Hàng hỏng/không bán được: **ai chịu chi phí**, và **có cần** movement type mới ở Inventory? | BA + Kế toán + Kiến trúc trưởng | `Open` (phần **ai chịu chi phí** — kế toán, R3-3). Phần "có cần movement type mới" **đã trả lời**: **không** — dùng `DamagedIn` có sẵn (`D-132`) | Chi phí hàng lỗi chưa có chủ ⇒ chưa hạch toán được (không chặn ghi sổ kho) |
| **Q5** | Trả hàng **sau khi đã phát hành hoá đơn**: **điều chỉnh** hay **thay thế** hoá đơn, và ai làm? | Kế toán trưởng + (EInvoiceHub) | `Open` — **thuộc `EINV-003`**; `SAL-006` **chỉ phát** `OrderReturnedEto` + `TaxRefundedAmount` | Nếu không chốt ⇒ hoá đơn đã phát hành **lệch** doanh thu sau trả hàng ⇒ rủi ro thuế |
| **Q6** | Đơn **COD chưa đối soát** mà khách trả hàng: hoàn tiền thế nào? | Kế toán trưởng + `REC-003` | `Open` — chờ người ký G2 (AQ3). Đề xuất **mới**, thay đề xuất `NotRequired` của v1.8: khởi đầu `Pending`, kế toán ghi hoàn tay có chứng từ **hoặc** "chốt tiền hoàn" kèm lý do; không hoàn qua cổng | Nếu chốt sai ⇒ hoàn tiền cho khoản **chưa** thu ⇒ mất tiền |
| **Q7** | `Refund` là entity của **Sales** hay của **PaymentHub**? | Kiến trúc trưởng | `Open` — đề xuất: **Sales** sở hữu `OrdRefunds` (**chứng từ nghiệp vụ trả hàng**); **PaymentHub** sở hữu `PaymentTransaction` (**giao dịch tiền với cổng**) | Nếu để lẫn ⇒ **hai nguồn sự thật** cho "đã hoàn bao nhiêu" (đúng lỗi F1 `XC-003`) |
| **Q8** | Sau `Unknown`, chờ bao lâu thì job đối soát chạy, và chạy bao nhiêu lần? | Vận hành + Kiến trúc trưởng | **Closed (`D-672`)** — Đã chốt (TẠM CHỐT, DEC): job chạy mỗi 15 phút, không giới hạn số lần; quá 24 giờ chưa kết luận thì cảnh báo mỗi nhịp và vẫn hỏi tiếp (`D-671`) | Đã áp vào §3.3 #5, §7.3, §8.5. Vận hành xác nhận hai con số khi duyệt lô. Lối ra bằng tay cho khoản treo ([SAL-006-arch](SAL-006-arch.md) §5.6 (iii)) vẫn mở và vẫn chặn bật `GatewayRefundEnabled` |
| **Q9** | `ReturnNumber` theo khuôn nào (`RT-{yyyyMMdd}-{seq}`)? Có cần theo **kênh** không? | BA vận hành | `Open` — đề xuất `RT-{yyyyMMdd}-{seq}` **theo tenant**, không theo kênh | Ảnh hưởng tra cứu/đối soát thủ công |
| **Q10** | `ACC-001` (**GĐ3**) lấy dữ liệu hoàn tiền **từ read-model** hay **từ API Sales**? | Kiến trúc trưởng + Kế toán trưởng | `Open` — đề xuất: **từ read-model** (`IReportFactReader`, `rep-001:613`), giống `REP-002` | Nếu cho `ACC-001` query bảng giao dịch ⇒ **phá** ràng buộc read-model (§8.4) |
| **Q11** | Hàng hỏng/trả NCC về kho: **không ghi sổ** (hiện trạng) hay ghi `CustomerReturn` rồi `DamagedIn` (hàng nằm trong kho nhưng không bán được)? | Kiến trúc trưởng + Kế toán | **Closed (`D-132`)** — Đã chốt (TẠM CHỐT, DEC): ghi `CustomerReturn` + `DamagedIn` nguyên tử, `Available` không đổi; kế toán duyệt lô trước release | Đã áp vào BR-011/BR-012, Basic Flow bước 9, TC-34, F6 |
| **Q12** | Đơn giao vận **có khách** ghi sổ khách (`ICustomerLedger.GhiNhanBanHangAsync`) vào lúc nào (đặt, giao, hay hoàn tất)? Cần để biết có gì để đảo khi trả (BR-023) | BA + Kiến trúc trưởng | **Closed (`D-133`)** — Đã chốt (TẠM CHỐT, DEC): ghi sổ khi chuyển `→ Delivered`, dấu `CustomerLedgerPostedAtUtc`, đảo chỉ khi dấu ≠ null | Đã áp vào BR-023, §5, §7.4, TC-38, F15; ✅ code từ `W30-2d`, đi qua `ILoyaltyEarnGateway` (`D-490`, §36) |
| **Q13** | Đổi số lượng `Order`/RMA/cổng kho từ `int` sang `decimal(18,3)` (`D-31`) làm ở WP nào? | Kiến trúc trưởng | **Closed (`D-134`)** — Đã chốt (TẠM CHỐT, DEC): đổi một lần cùng WP đơn Sales số lẻ, không tách WP cho RMA; tới lúc đó RMA giữ `int` | Đã áp vào §3.2, §5, §11, TC-39, F14 |
| **Q14** | Một đơn có **nhiều phiếu trả** biểu diễn trên trục 4 của đơn thế nào? (a) **tuần tự**: mỗi đơn tối đa một phiếu đang mở; thêm cạnh `ReturnRequested → Open` và `ReturnApproved → Open` ở `SAL-003` để huỷ phiếu trả đơn về `Open`; `ReturnRejected`/`Returned` vẫn hấp thụ; trả nhiều lần = nhiều đợt nhận trong một phiếu · (b) giữ **một** phiếu/đơn, huỷ phiếu cũng không mở lại · (c) bỏ tính hấp thụ của `ReturnRejected` + suy trục 4 từ tập phiếu đang mở | Kiến trúc trưởng (`SAL-003`) + BA | **Closed (`D-135`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**: tối đa một phiếu đang mở/đơn; `SAL-003` thêm đúng 2 cạnh `ReturnRequested → Open`, `ReturnApproved → Open` (chỉ đi khi huỷ phiếu, ánh xạ chặt, NÉM khi lệch); cấm `PartiallyReturned → Open`; `ReturnRejected`/`Returned`/`Cancelled` giữ hấp thụ; chủ dự án duyệt trước release (P13) | Đã áp vào ADR-11, §3.1 #4/#5, §8.3 #3/#4, §12, TC-42, F16. Không có lần trả thứ hai → Q17 (`D-609`) |
| **Q15** | `RefundAmount` của dòng có **gồm thuế** phân bổ (`TienHang + Thue`) hay chỉ tiền hàng? Phí vận chuyển xem Q3 | Kế toán trưởng | **Closed (`D-136`)** — Đã chốt (TẠM CHỐT, DEC): `RefundAmount = TienHang + Thue` (thuế **cấp dòng**); `tienHangTra` không gồm thuế (`D-45` ②); kế toán (= chủ dự án, M4) duyệt lô trước release. Phạm vi: thuế/giảm **cấp đơn** không quyết ở đây → Q18 | Đã áp vào BR-005, §5.1, TC-40, F18 |
| **Q16** | Nhận hàng **nhiều đợt**: (a) mỗi đợt một chứng từ kho mỗi nhánh (`TH-{ReturnNumber}-{receiptRevision}`, hàng lỗi `…-L` — `D-139`), `ReceivedQuantity` là luỹ kế, chỉ nhập phần tăng thêm · (b) chỉ cho nhận **một lần** | BA + Kiến trúc trưởng (`Inventory`) | **Closed (`D-137`, phần chứng từ đợt trộn thay bằng `D-139`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**: chứng từ `TH-{ReturnNumber}-{receiptRevision}` (+ `-L` cho nhánh hàng lỗi) mỗi đợt, luỹ kế không giảm, chỉ nhập delta; `receiptRevision` bắt buộc, đúng `last + 1`, lưu cột nullable `OrdReturns.LastReceiptRevision`; `Disposition` cố định từ đợt đầu; **không** đổi chữ ký `ICustomerReturnGateway.NhapHangKhachTraAsync` | Đã áp vào BR-012, §3.2, §5.1, §6.1, §7.3/§7.4, §11, TC-41, TC-45, F17 |
| **Q17** | Trục 4 `ReturnRejected`/`Returned`/`Cancelled` hấp thụ, và guard chéo trục (`Order.cs:651-661`) chặn mọi trục trừ `Payment`. Hệ quả: (1) `CodLine*Eto` của `REC-003` đến sau (kế hoạch `D-123`, chưa có code) sẽ NÉM `Order:0006` → DLQ; (2) `Delivered` + `ReturnRejected` hiện nhãn "Đang hoàn" vĩnh viễn (`OrderStateMachine.cs:349`); (3) không có lần trả thứ hai. Chọn: (a) giữ hấp thụ + CR hẹp `SAL-003` · (b) giữ nguyên hoàn toàn · (c) (a) cộng mở trả lần hai | Người (chủ dự án) | **Closed (`D-609`)** — người chọn **(a)**, [biên bản 22/12/2026](../../bien-ban-duyet-gd3-3-2026-12-22.md): giữ hấp thụ trục 4, **không** trả lần hai, hàng 30 của `SAL-003` không đổi; `SAL-003` nhận CR-2 (miễn trục `Reconciliation` khỏi guard; nhãn `Delivered` + `ReturnRejected` ⇒ "Thành công") | CR-2 ở [sal-003 §3.1](sal-003-state-machine-4-truc.md) (kế hoạch code `W30-2a`, `TC-31`…`TC-33` của `sal-003`). Ở đây đã sửa ADR-11, BR-005, §3.1, §3.3 #8, §6.2, §8.3 #10, §12, TC-40 |
| **Q18** | *(mới — phạm vi `D-136`)* `TaxTotal`/`DiscountTotal` **cấp đơn** (checkout, đơn sàn) có phân bổ xuống dòng phiếu trả không? Khuyến nghị: `MoneyAllocator` theo trọng số `LineTotal`, cùng khuôn luỹ kế BR-005. Kèm quan sát: POS trả hàng tính `UnitPrice × qty` không chiết khấu/VAT (`RetailReturn.cs:258`); khi dòng có `TaxAmount ≠ 0`, `tienHang = Subtotal − DiscountTotal` của `D-133` gồm thuế dòng còn `tienHangTra` không ⇒ `DoiChieuSoDu` lệch; `GrandTotal` (`Order.cs:243`) cộng thuế hai lần nếu cả thuế dòng lẫn `TaxTotal` ≠ 0 | BA `SAL-006`/`SAL-002` + arch `Sales` + Kế toán trưởng | **Closed (`D-138`)** — Đã chốt (TẠM CHỐT, DEC): **có** phân bổ — `MoneyAllocator.PhanBo` theo trọng số `LineTotal` trên **mọi** dòng đơn, cộng vào giảm/thuế cả dòng rồi đi khuôn luỹ kế BR-005 (`Deff`/`Teff`); 2 cột snapshot nullable ở `OrdReturnLines`; trả hết ⇒ `Σ RefundAmount = GrandTotal − ShippingTotal`; trần BR-009 giữ là chốt chặn thêm; kế toán (= chủ dự án, M4) duyệt lô trước release (cùng `D-136`, Q5) | Đã áp vào BR-005, §5.1, §11, TC-40 (viii)–(xii), F18. Phần "kèm quan sát" (`GrandTotal` cộng thuế hai lần, POS) ngoài phạm vi → nợ có chủ §15.3 #10 |
| **Q19** | `S14b` có thêm `options.Map` ở Host cho `Sales:0010`/`0011` không? (a) `0010` ⇒ `409`, `0011` ⇒ `400` · (b) giữ `403` · (c) cả hai ⇒ `400`. `Order:*` (`SAL-003`) ngoài phạm vi câu này | DEC | **Closed (`D-654`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**. `Order:0001`/`0006`/`0010` **không** map ở WP-30, vẫn `403`, nên §12 ghi tách HTTP theo từng mã | Đã áp vào §6.2, §10, §12, TC-49 |
| **Q20** | Phiếu quá hạn gửi hàng (`GoodsStatus = NotReturned`) kết thúc thế nào? (a) **chỉ huỷ**: job giữ `RefundStatus = Pending`, huỷ mới đưa về `NotRequired`, đơn về `Open` · (b) đóng được, job tự đặt `NotRequired` (chữ của v1.8, §3.2) | DEC; người ký cùng G2 | **Closed (`D-656`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**, thêm hai rào: job chỉ đánh dấu phiếu chưa hoàn đồng nào; phiếu `NotReturned` cấm hoàn tiền bất kể `RequireGoodsReceipt` | Đã áp vào §3.1 #6, §3.2, §3.3 #2, §6.2, §12, TC-55 |
| **Q21** | Đủ `MaxRefundAttempts` lần `Failed` qua cổng thì `Return:0010` chặn gì? (a) **chỉ đường qua cổng**, hoàn tay vẫn được · (b) chặn cả hai đường | DEC; người ký cùng G2 | **Closed (`D-657`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**; còn lần chưa rõ kết quả thì cấm cả hai đường (trong phiếu ⇒ `Sales:0010`, ngoài phiếu ⇒ `Payment:0011`) | Đã áp vào BR-010, E10, §3.3 #2/#7, §6.2, §12, TC-17, TC-19, TC-56 |
| **Q22** | *(ghi nhận)* `RequireGoodsReceipt = false`, đã hoàn tiền mà hàng không bao giờ về: phiếu kết thúc thế nào? | BA, cùng AQ8 | `Open` — làm cùng nợ AQ8 | Phiếu treo: không đóng được, không huỷ được, chỉ có log `Warning` ⇒ chưa cho shop nào tắt `RequireGoodsReceipt` |
| **Q23** | Phiếu trả nhận hàng trước `W30-2c` có thể lệch kho, xử lý thế nào? (a) thêm nhóm dữ liệu cũ thứ tư ở §11, liệt kê rồi người quyết từng ca · (b) để kiểm kê kho phát hiện · (c) tự bù trong migration hoặc ở đợt nhận kế tiếp | DEC | **Closed (`D-662`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**, gồm cả hàng lỗi (4b); chỉ đọc, không tự sửa | Đã áp vào §11 (nhóm 4), F17. Chặn **phát hành** tới khi mỗi ca có quyết định; truy vấn và test chưa có (`ops` + `qa`) |
| **Q24** | `AggregateVersion` của 6 ETO là bộ đếm chung mọi trục nên có khoảng trống, trong khi bản cũ của §8.3 #8 và §12 bảo bên nhận đẩy sự kiện vào DLQ khi `version > AppliedVersion + 1`. Chọn: (a) giữ bộ đếm, sửa luật cho ETO phiếu trả: `<=` thì bỏ qua, lớn hơn thì nhận, không DLQ vì khoảng trống · (b) mỗi trục một bộ đếm liền mạch riêng cho ETO | DEC (kiến trúc) | **Closed (`D-668`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**, siết thêm: `RefundIssuedEto`/`OrderReturnedEto` chỉ chống trùng theo khoá, cấm bỏ qua vì phiên bản nhỏ hơn | Đã áp vào §7.1, §8.3 #8, §12, TC-25 (iii). Test hành vi bên nhận là nợ của WP có bên nhận **đầu tiên**, chặn WP đó |
| **Q25** | Bản cũ của §10 vẽ "upload chứng từ" cho hoàn tay, nhưng thiết kế và code chỉ có **số** chứng từ (`evidenceReference`). (a) WP-30 chỉ nhập số chứng từ, tải tệp để sau · (b) thêm lưu tệp chứng từ | DEC | **Closed (`D-669`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**; đính kèm tệp là việc sau, cần nơi lưu tệp + `D-xx` riêng | Đã áp vào §10. Kế toán xác nhận trước release: giữ số chứng từ trong hệ thống là đủ |
| **Q26** | Phiếu đã hết lượt hoàn qua cổng mà lại hoàn qua cổng (`Return:0010`) thì báo vận hành bằng gì? (a) chỉ log `Warning` · (b) thêm một dòng DLQ | DEC | **Closed (`D-672`)** — Đã chốt (TẠM CHỐT, DEC) **(a)**: DLQ dành cho sự kiện xử lý hỏng để phát lại, ở đây không có sự kiện nào | Đã áp vào E10 và §12 |
| **AQ11** | Gọi thẳng `HoanTienAsync` khi phiếu đang chưa rõ kết quả có thể hoàn **lần hai** (`D-657` (5)): (a) `HoanTienAsync` cũng NÉM `Payment:0011` và giữ khoá tới hết UoW · (b) cấm `HoanTienAsync` với giao dịch của đơn có phiếu trả ([SAL-006-arch](SAL-006-arch.md) §10.3) | BA `PAY-001` + DEC | `Open` — khuyến nghị (a) | Chặn **bật** `GatewayRefundEnabled`. Riêng phần giữ khoá tới hết UoW chặn **phát hành**, vì khe nhả khoá sớm (`PaymentAppService.cs:297`) có cả khi cờ tắt |
| **AQ12** | Dòng `PayRefunds` chưa rõ kết quả thì ai kết luận, bằng thao tác nào? (a) thêm ở `PaymentHub` thao tác "ghi kết quả đối chiếu" có quyền riêng và mã chứng từ của cổng · (b) mỗi ca một script được duyệt | Người ký + BA `PAY-001` | `Open` — khuyến nghị (a), chờ người | Chặn **phát hành** nếu người ký theo khuyến nghị: mọi lần hoàn trên giao dịch đó NÉM `Payment:0011`, không có lối ra |
| **AQ13** | Đơn có **hai giao dịch đã thu** (khách trả cả hai lần thử) thì hoàn vào giao dịch nào (`D-665` (4))? (a) kế toán chọn giao dịch gốc khi hoàn, port kiểm giao dịch thuộc đơn · (b) bỏ qua giao dịch đã hoàn hết khi đếm ([SAL-006-arch](SAL-006-arch.md) §10.3) | Người ký + BA `SAL-006` | `Open` — khuyến nghị (a), chờ người | Chặn **phát hành**: phiếu của đơn này NÉM `Payment:0012`, hiện **không có lối hoàn tiền**; hoàn thẳng giao dịch thừa cũng không mở được. "Chốt tiền hoàn" không phải lối ra vì shop vẫn nợ khách. Trước phát hành `ops` đếm (chỉ `SELECT`) đơn có từ 2 giao dịch đã thu, khác 0 thì người quyết từng ca |

### 15.1a Chờ người + kế toán ký ở hàng `T-n` (`D-561`; kế toán = chủ dự án, `D-114` M4/R3-3)

> `SAL-006` là mã **đỏ cứng**: **không** tạm duyệt. Người đã ký v1.8 ngày 22/12/2026 ([biên bản](../../bien-ban-duyet-gd3-3-2026-12-22.md)): Q17 = (a) (`D-609`), được code; **K1** và **K2** dưới đây (`D-136`, `D-138`) còn chờ kế toán duyệt lô M4 — chặn **release**, không chặn code. Phần đổi của v1.9 đến v1.12 (§15.4) đã ký 24/12/2026 (`D-658`). Thân tài liệu (BR-005, §5.1, §11, TC-40) đang viết theo giá trị đề xuất; code từ `W30-2b` cũng tính theo giá trị đó (F18, §36). BA **không** chốt; câu trả lời sẽ thành dòng `D-xx`. Các câu kế toán còn lại (Q2, Q3, phần chi phí của Q4, Q5, Q6) vẫn `Open` ở §15.1 và không thuộc lượt này.

| # | Câu hỏi (chọn một) | Giá trị đề xuất — **chưa duyệt kế toán** | Lý do | Hệ quả nếu chọn khác | Chi phí lùi | Mục bị ảnh hưởng |
|---|---|---|---|---|---|---|
| **K1** (`D-136`) | `RefundAmount` của dòng phiếu trả: (a) **gồm thuế cấp dòng** phân bổ luỹ kế · (b) chỉ tiền hàng | (a): `RefundAmount = TienHang + Thue` (`P(x, k)` luỹ kế, `RoundingPolicy`); `TaxRefundedAmount = Σ Thue`; `tienHangTra` (BR-023, `D-45` ②) = `Σ TienHang`, **không** gồm thuế. Ví dụ: 3 × 100.000, giảm 30.000, thuế 24.000 cả dòng, trả 1 ⇒ `98.000`; trả cả 3 lần ⇒ `294.000 = LineTotal` | Phương án duy nhất làm "Σ hoàn = Σ khách đã trả" khi trả hết (`Order.cs:840` — `LineTotal` có thuế). Hoá đơn điều chỉnh thuộc `EINV-003` (Q5), **không** kết luận tuân thủ ở đây | (b): trả hết vẫn giữ lại đúng phần VAT, sai tiền **im lặng**; Σ các lần trả ≠ số đã thu của dòng | Lúc này **thấp** (chỉ tài liệu); **vừa** sau code `S14b` (bỏ một số hạng trong hàm thuần + sửa TC-40 (v)) | BR-005, §5.1 `RefundAmount`/`TaxRefundedAmount`, TC-40 (v)–(vii), F18. Ghi chú: phần "`Σ RefundAmount == RefundedAmount`" trong `D-136` (1) đã được đính chính ở §5.1 thành `RefundedAmount ≤ Σ RefundAmount`; dòng `D-xx` đính chính là việc của ORCH (DOCREV vòng 3 #7) |
| **K2** (`D-138`) | `DiscountTotal`/`TaxTotal` **cấp đơn** khi trả hàng: (a) phân bổ xuống mọi dòng đơn theo trọng số `LineTotal` · (b) không phân bổ, chỉ dựa trần BR-009 | (a): `MoneyAllocator.PhanBo` (phần dư lớn nhất, dòng xếp theo `OrderLine.Id`) ⇒ `Dc_i`/`Tc_i` cộng vào giảm/thuế cả dòng, rồi đi khuôn luỹ kế BR-005. Lưu 2 cột snapshot nullable ở `OrdReturnLines`. Trả hết đơn ⇒ `Σ RefundAmount = GrandTotal − ShippingTotal` từng đồng. Trần BR-009 vẫn là chốt chặn **thêm**. Ví dụ (TC-40 (viii)): `319.000`; `TaxRefundedAmount = 29.000`; `Σ tienHangTra = 290.000` | Checkout dồn toàn bộ thuế/giảm vào cấp đơn (`DonHangAppService.cs:101-107`), nên hôm nay mọi tiền thuế hoàn đều đến từ `Tc`. Không phân bổ ⇒ hoàn thiếu VAT | (b): hoàn thiếu toàn bộ VAT và hoàn **thừa** phần giảm giá đơn, **im lặng**. Trọng số `UnitPrice × Quantity` thay `LineTotal`: hôm nay cho cùng kết quả vì thuế/giảm dòng = 0 | Lúc này **thấp** (chỉ tài liệu); **vừa** sau code (bỏ số hạng `Dc`/`Tc`; 2 cột nullable để nguyên — expand-only) | BR-005 (phân bổ cấp đơn), §5.1 2 cột snapshot, §11 Migration 1, TC-40 (viii)–(xii), F18, §15.3 #10 |

### 15.2 🚨 Sai lệch & vấn đề phát hiện được (đối chiếu code thật trong phiên này)

| # | Vấn đề | Bằng chứng (đã đọc/`grep`) | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | **Không có state machine**: `Order.SetStatus(OrderStatus status) => Status = status;` **không** guard; `PaymentStatus` có **setter công khai**; `OrderLine.DiscountAmount`/`TaxAmount` cũng có **setter công khai** | `Order.cs:111`, `:33`, `:135`, `:137` | 🔴 **Cao** — `SAL-006` **phụ thuộc** `ExecuteTransition` (**chưa tồn tại**) | ✅ **Đã đóng (21/11/2026)** — `SAL-003` xong: `Order.SetStatus` gán trần đã gỡ, ghi qua `Order.ChuyenKetThuc` (`Order.cs:361`, `:419`); `PaymentStatus` `private set` (`Order.cs:45`) |
| **F2** | **`RegisterRefund` không có guard nào**: cộng dồn **không** kiểm `amount > 0`, **không** chặn vượt `Amount`; trạng thái tính bằng `RefundedAmount >= Amount` trên `decimal`; bảng **chỉ** cấu hình precision, **không** CHECK | `modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs:124-130`; `modules/PaymentHub/eCommerce.PaymentHub.EntityFrameworkCore/PaymentHubDbContextModelCreatingExtensions.cs:28` | 🔴 **Cao** — hoàn **vượt** số đã thu **âm thầm**; test hiện tại **chỉ** khẳng định cộng dồn (`test/eCommerce.Tests/Domain/OrderAndInventoryTests.cs:136-140`) | 🔶 **Guard domain đã vá** ở §16 (`PaymentErrorCodes` `0002`–`0004`); ✅ CHECK `RefundedAmount <= Amount` đã có từ migration `S5` (`PaymentHubDbContextModelCreatingExtensions.cs:50-59`) ⇒ **đã đóng** |
| **F3** | **Không có đường hoàn tiền thật**: `IPaymentProvider.RefundAsync` **đã khai báo** nhưng VNPay **ném** `NotImplementedException`; comment trong code **đã** cảnh báo hoàn tiền **không đồng bộ** ⇒ phải `querydr`; `QueryStatusAsync` cũng `NotImplementedException` | `modules/PaymentHub/eCommerce.PaymentHub.Domain/Payments/IPaymentProvider.cs:78`; `modules/PaymentHub/eCommerce.PaymentHub.Application/Providers/VnPayPaymentProvider.cs:158-163`, `:165-170` | 🔴 **Cao** — `SAL-006` **không thể** hoàn tiền cho tới khi PaymentHub cài đặt | ✅ **Đã làm** — `RefundAsync` VNPay cài đặt ở §17 (`VnPayPaymentProvider.cs:235`), đối soát `querydr` ở §20–§22; ADR-08 vẫn áp dụng |
| **F4** | **PaymentHub không có project `.Contracts`** ⇒ Sales **không có port** để gọi hoàn tiền theo quy ước *"module khác cần dùng trực tiếp ⇒ tạo `.Contracts`"* | liệt kê `modules/PaymentHub/` (chỉ `Application`, `Domain`, `EntityFrameworkCore`); `docs/structure-and-techstack.md:94` | 🟠 **Trung bình** — ảnh hưởng **ranh giới module** (ADR-07) | ✅ **Đã đóng**: project `eCommerce.PaymentHub.Application.Contracts` đã có; port `IPaymentRefundPort` phần hoàn tay từ `W30-2e`, phần hoàn qua cổng từ `W30-2f` (§36) |
| **F5** | **`shared/eCommerce.Kernel` chưa tồn tại** ⇒ **không có** `Money`/`Currency`/`MoneyAllocator`/`IRoundingPolicy`; `grep` `Money`/`MoneyAllocator`/`ToMinorUnits` toàn repo = **0** | `XC-001` §0/§6.1 (thư viện **chưa có code**); kết quả `grep` trong phiên này | 🔴 **Cao** — mọi BR tiền của `SAL-006` (BR-005/006/007/008) **chưa kiểm chứng được** | ✅ **Đã đóng (21/11/2026)** — `shared/eCommerce.Kernel/Money/` có `Money`, `MoneyAllocator` (`MoneyAllocator.cs:21`); RMA dùng chúng ở phần tính hoàn tiền từ `W30-2b` (§36) |
| **F6** | **`StockMovementType` không có giá trị cho hàng hỏng/không nhập lại kho** (7 giá trị, `CustomerReturn = 4` tăng `OnHand` **vô điều kiện**) | `src/eCommerce.Domain.Shared/Enums.cs:26-48`; `modules/Inventory/eCommerce.Inventory.Domain/StockLedger.cs` (đường cũ `src/eCommerce.Domain/Entities/Inventory/StockLedger.cs:45-47` đã chuyển — bằng chứng lịch sử) | 🟠 **Trung bình** — nếu **không** bổ sung ⇒ *"hàng hỏng vẫn nhập kho bán được"* ⇒ **sai tồn** (vi phạm BR-011) | 🔶 Inventory đã có `DamagedIn = 13`/`DamagedOut = 14` và vector 9 chiều (`D-27`, `Enums.cs:82-86`); `Q11` đã chốt (`D-132`): cặp `CustomerReturn` + `DamagedIn` nguyên tử, không enum/migration mới. ✅ **Phần của RMA đã xong ở `W30-2c`, xem §36:** `NhapHangLoiKhachTraAsync` ghi cặp bút toán trong một lần `GhiSoAsync`, dòng hàng lỗi gắn chứng từ `-L` bằng `GanChungTuHangLoi` (`GanChungTuKho` vẫn chỉ nhận `Restock`); TC-34, TC-45. **Nợ có chủ (BA `INV-001` / arch `Inventory`):** xuất trả NCC / xuất huỷ **từ tồn Lỗi** phải giảm `Damaged` (`DamagedOut`; hiện `SupplierReturnOut` chỉ giảm `OnHand`) — câu mới cho `Inventory`, chưa quyết |
| **F7** | **Nền `XC-002` chưa có trong code**: `grep` `IIdempotencyGuard`/`InboxRecords`/`IntegrationEventBase`/`DeadLetterEvents` = **0**; DbContext **không** implement `IHasEventOutbox`/`IHasEventInbox` và **không** gọi `ConfigureEventOutbox()` | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:33`, `:71-91` | 🔴 **Cao** — BR-003 (idempotency **mọi biên vào**) **phụ thuộc** nền này | 🔶 Nền `XC-002` đã có (`IdempotencyGuard.cs:27`); ✅ so `PayloadHash` khi trùng khoá (E15/TC-10) và khoá theo phiếu cho sáu thao tác sau (BR-016): đã sửa ở `W30-2b`, xem §36; ✅ 6 ETO phát qua outbox từ `W30-2e`; ⬜ phiếu trả chưa nối guard — kế hoạch |
| **F8** | **Registry metric chưa có metric RMA/hoàn tiền**: `eCommerceMetricNames` có **16** tên (đo 21/11/2026); danh sách **nhãn cho phép** **không có** `currency`; `XC-005` §5.1 cũng **chưa** liệt kê metric hoàn tiền | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:16-78`, `:190-212`; `XC-005:183-196` | 🟠 **Trung bình** — phát metric ngoài registry ⇒ test `TC-06` của `XC-005` **fail** | ✅ **Đã đóng**: cả bốn metric của §8.5 đã đăng ký (`eCommerceMetricNames` + `XC-005` §5.1) và phát: một từ `W30-2b`, hai từ `W30-2e`, `sales_refund_unknown_total` từ `W30-2f` (cột 2 là hiện trạng cũ) |
| **F9** | **`ChannelOrderPulledEto` thiếu `CorrelationId` và `AggregateVersion`** — cùng loại nợ đã ghi ở `chn-004` F3 | `modules/ChannelHub/eCommerce.ChannelHub.Application.Contracts/Events/ChannelEvents.cs:17-30` | 🟡 **Thấp** với `SAL-006` (RMA không tạo đơn) nhưng **cùng đường ống sự kiện** | ⬜ **Ghi nhận** — `SAL-006` **không** lặp lại: mọi ETO của RMA **có** cả hai trường (§7.1) |
| **F10** | **`OrdOrderLines` không có cột `ReturnedQuantity`** ⇒ hiện **không có hàng rào DB nào** chặn trả vượt số đã bán | `eCommerceDbContext.cs` (đo gốc; nay DbSet RMA ở `:217-225`) | 🔴 **Cao** (nếu phát hành không có cột này thì bất biến BR-004 **chỉ** dựa vào lock/app ⇒ vi phạm `XC-003` BR-007) | ✅ **Đã làm (`S14` A)** — cột + `CHECK` ở migration `Gd1S14_OrderReturn` (§28.1); kiểu `int` còn lệch `D-31` (F14) |
| **F11** | **`OrdOrders` không có cột số tiền **đã thu**/**đã hoàn**** (`Order.cs:39-50` chỉ có tổng đơn) ⇒ **trần hoàn tiền không thể** diễn đạt bằng CHECK trên bảng Sales; hàng rào tiền **phải** nằm ở `PayTransactions` | `Order.cs:39-50`; `PaymentTransaction.cs:53,62` | 🟠 **Trung bình** — ảnh hưởng câu trả lời *"DB có chặn không?"* (§8.2) | ✅ Hàng rào đã có ở PaymentHub (F2); `SAL-006` **không** tự thêm cột tiền đã thu (tránh **hai nguồn sự thật** với `PayTransactions`) |
| **F12** | **`SAL-004`, `SAL-005`, `REP-002`, `ACC-001`, `EINV-003` chưa có tài liệu** lúc viết (14/10/2026; chỉ có `sal-002`, `sal-003`) | liệt kê `docs/features/` | 🟠 **Trung bình** — các điểm nối trong §4.2/§7 **là giả định** theo `implementation-plan.md`, **chưa** có hợp đồng chi tiết | 🔶 Các tài liệu `SAL-004`/`SAL-005`/`REP-002`/`ACC-001`/`EINV-003` nay **đã có** (21/11/2026) — còn **review chéo** các điểm nối §4.2/§7 (đặc biệt `EINV-003` cho Q5) |
| **F13** | **`SAL-003` §15.3 giả định #3** (`SAL-006` gọi hàm chuyển trục 4 — code `Order.ChuyenKetThuc`) — tài liệu này **xác nhận** giả định đó **đúng**; khoá: không lồng hai khoá **của Sales**, khoá module khác lấy bên trong theo thứ tự cố định (ADR-12) | `sal-003:987` so với ADR-12 ở đây | ✅ **Khớp** — không có xung đột tài liệu | ✅ Đã ghi thành BR-016 + TC-29 |
| **F14** | **Số lượng `Order`/RMA/cổng kho còn `int`**: `OrderLine.Quantity`/`ReturnedQuantity`, `OrderReturnLine.Quantity`/`ReceivedQuantity`, tham số `ICustomerReturnGateway.NhapHangKhachTraAsync`; đích `decimal(18,3)` (`D-31`) | `modules/Sales/eCommerce.Sales.Domain/Order.cs:832`, `:847`; `OrderReturn.cs:339`, `:341`; `ICustomerReturnGateway.cs:26`; `D-31` (đơn còn `int`, đổi khi đơn cho phép số lẻ) | 🟠 **Trung bình** — nhập kho hàng trả số lẻ (gram/ml) chưa biểu diễn được | **Hoãn có lý do (`D-134`)**: đổi **một gói, một migration EF sinh**, cùng WP đơn Sales cho phép số lẻ; tới lúc đó giữ `int`, **cấm** đổi riêng RMA/gateway (TC-39). `07` §4 chưa có WP ca cân đo cho đơn. Chủ: arch `Sales` + BA `SAL-002`. Đổi cột có dữ liệu thật ⇒ `pg_dump` + người duyệt |
| **F16** | **Nhiều phiếu trên một đơn không chạy được; huỷ phiếu làm đơn kẹt**: phiếu mới gọi `ChuyenKetThuc(ReturnRequested)` ⇒ `tu == den` ⇒ NÉM `Order:0001` khi đơn đã `ReturnRequested`; không có cạnh từ `ReturnApproved`/`PartiallyReturned` sang `ReturnRequested`; `ReturnRejected`/`Returned` hấp thụ; không có cạnh `ReturnRequested/ReturnApproved → Open`; `HuyAsync` không đổi trục 4 | `OrderReturnService.cs:135`, `:188-204`; `Order.cs:651-677`; `OrderStateMachine.cs:184-203`, `:243-245` | 🔴 **Cao** — phiếu bị từ chối ⇒ khách không trả được nữa; phiếu bị huỷ ⇒ trạng thái đơn sai vĩnh viễn, không ai báo | ✅ **Đã sửa ở `W30-2a`, xem §36** (cột 2, 3 là hiện trạng cũ): 2 cạnh `→ Open`, `HuyAsync` tự so phiếu với đơn rồi đưa trục 4 về `Open`. `D-135`, CR-3 ([sal-003 §3.2](sal-003-state-machine-4-truc.md)) đã ký `D-658`; TC-42. Đơn đã kẹt từ trước không tự sửa (§11 nhóm 2) |
| **F17** | **Nhận hàng nhiều đợt chỉ nhập kho ở đợt đầu**: mỗi lần gọi cổng với cùng `TH-{ReturnNumber}`; cổng thấy chứng từ có rồi thì trả id cũ không nhập; `GanChungTuKho` gắn chứng từ cũ ⇒ phiếu `Received` nhưng `OnHand` thiếu; `ReceivedQuantity` ghi đè không có luật luỹ kế/không giảm | `OrderReturnAppService.cs:111-118`; `CustomerReturnGateway.cs:45-54`; `OrderReturn.cs:420` | 🔴 **Cao** — tồn kho sai im lặng | ✅ **Đã sửa ở `W30-2c`, xem §36** (cột 2, 3 là hiện trạng cũ) theo `D-137` + `D-139`; TC-20, TC-41, TC-45. Tồn đã lệch từ các đợt nhận trước `W30-2c` **không** tự bù: liệt kê, người quyết từng ca trước phát hành (§11 nhóm 4, Q23, `D-662`) |
| **F18** | **`RefundAmount` tính sai khi dòng có giảm giá và `Quantity > 1`**: `(UnitPrice − DiscountAmount) × q` trong khi `DiscountAmount` là số cả dòng; chưa có quy tắc chia theo tỷ lệ cho thuế/giảm giá, chưa có cột `OrderLineQuantitySnapshot`/`ReturnedBeforeQuantity`/`OrderDiscountAllocatedSnapshot`/`OrderTaxAllocatedSnapshot`; checkout dồn thuế/giảm vào cấp đơn (`DonHangAppService.cs:101-107`) ⇒ không phân bổ thì hoàn thiếu VAT và hoàn thừa giảm đơn im lặng | `OrderReturn.cs:382`; `Order.cs:840`; `MarketplaceOrderFactory.cs:20`, `:103`; hiển thị ở `Views/TraHang/Index.cshtml:160` | 🔴 **Cao** — tiền hoàn đề nghị và `tienHangTra` (BR-023) sai, không báo lỗi | ✅ **Đã sửa ở `W30-2b`, xem §36** (cột 2, 3 là hiện trạng cũ). Công thức chốt ở BR-005 (`D-136`: `RefundAmount = TienHang + Thue`; `D-138`: thêm phân bổ cấp đơn `Dc`/`Tc` bằng `MoneyAllocator`, 2 cột snapshot nullable cùng migration F18); TC-40 (i)–(xii). Phiếu tạo trước `W30-2b` giữ số cũ; sửa dữ liệu cũ cần người duyệt |
| **F19** | **Tạo phiếu không kiểm "đã giao" và "cửa sổ đổi trả"**: chỉ chặn đơn `Cancelled` *(hiện trạng cũ)* | `OrderReturnService.TaoPhieuAsync` trước `W30-2b` | 🟠 **Trung bình** — đơn chưa giao vẫn tạo/duyệt/nhận `Restock` được | ✅ **Đã sửa ở `W30-2b`, xem §36** (`OrderReturnService.KiemCuaSoDoiTraAsync`); TC-02/03/44 |
| **F20** | **Hoàn tiền tay không có trần và không bắt chứng từ**: `GhiNhanHoanTien` chỉ kiểm `> 0`; input không có `EvidenceReference`; comment nói "tầng dịch vụ kiểm" nhưng dịch vụ không kiểm | `OrderReturn.cs:55`, `:303-318`; `OrderReturnService.cs:300-314`; `OrderReturnDtos.cs:97-101` | 🟠 **Trung bình** — hoàn vượt số đã thu không bị chặn | ✅ **Đã sửa, xem §36** (cột 2, 3 là hiện trạng cũ): trần của phiếu ở `W30-2a`; trần theo số đã thu, chứng từ bắt buộc và dòng `OrdRefunds` ở `W30-2e`; TC-13/33/43 |
| **F15** | **Điểm/nợ cho đơn Sales chưa có**: `Order` chưa có cột điểm/nợ (`Order.cs:30` chỉ có `CustomerId`) ⇒ ghi sổ ở `Delivered` dùng `diemSuDung = noTang = 0` (`D-133`); điểm **tích** do `B1` tính theo rule của `LOY-001` (`D-490`) | `modules/Sales/eCommerce.Sales.Domain/Order.cs:30`; `D-133`; `loy-001-diem-thuong.md:83` (D11, cộng khi hoàn tất) | 🟡 **Thấp** — chưa tiêu điểm/ghi nợ được trên đơn Sales | ⬜ Tiêu điểm/ghi nợ chờ `LOY-001` (`D-500`); `SAL-006` **không** tự chế luật |

### 15.3 Giả định

| # | Giả định | Nếu giả định SAI thì sao |
|---|---|---|
| 1 | `XC-001` (`Money`/`MoneyAllocator`) **có code** trước GĐ2 — ✅ **đã đúng** (`MoneyAllocator.cs:21`; F5 đóng) | Không có ⇒ BR-005/006/007/008 **không** kiểm chứng được; phải hoãn `SAL-006` hoặc viết tạm logic tiền (tạo **nợ kỹ thuật** nghiêm trọng — **không** khuyến nghị) |
| 2 | `XC-002` (`IIdempotencyGuard` + `InboxRecords` + outbox) **có code** trước GĐ2 — ✅ nền **đã có** (`IdempotencyGuard.cs:27`); ⬜ phiếu trả chưa nối (F7) | Không có ⇒ **mọi** biên vào của RMA **không** chống trùng được ở tầng nghiệp vụ ⇒ **rủi ro hoàn tiền 2 lần** ⇒ **blocker tuyệt đối** |
| 3 | `SAL-003` xong (trục 4 + `OrdStatusHistory` + `Order.ChuyenKetThuc`) — ✅ **đã đúng** (`Order.cs:419`); **2 cạnh `→ Open`** cho huỷ phiếu có từ `W30-2a` (F16) | Không có ⇒ `SAL-006` phải tự ghi trạng thái ⇒ **phá** bất biến `BR-SAL-003-004/008` (đúng cảnh báo `sal-003:987`) |
| 4 | `SHP-002` phát `ShipmentReturnedEto` **có** `ConfirmedAtUtc` và `StatusSource ∈ {Reconciliation, Manual}` — ✅ **đã đúng** (`ShipmentDeliveryEtos.cs:70-91`) | Không có ⇒ `SAL-006` phải **tự** đối soát vận đơn (ngoài phạm vi) hoặc **chấp nhận** webhook chưa xác nhận (rủi ro **mất hàng, mất tiền** — `shp-002:35`) |
| 5 | `PaymentHub` bổ sung `.Contracts` + `RefundAsync` thật + CHECK trần hoàn — ✅ `.Contracts`, `RefundAsync` VNPay, CHECK trần và port (hoàn tay từ `W30-2e`, qua cổng từ `W30-2f`) **đã có** (F4); ⚠️ cách VNPay báo kết quả hoàn **chưa xác minh** (§7.3) | Không có ⇒ hoàn tiền **không** thực hiện được (F3/F4) |
| 6 | Chỉ **một** tiền tệ hoạt động (`VND`) — `XC-001` BR-009. ⚠️ Code **chưa** ép điều này lúc tạo đơn: bảng giá nhận `USD` và giá đó đi vào `Order.Currency` (`D-664` (6)) | Đơn khác `VND` có khách bị chặn ở **bước giao** (BR-023), là chỗ muộn: hàng có thể đã tới tay khách mà đơn không đóng được, và chưa có thao tác đổi tiền tệ của đơn. Vì vậy **trước release** phải: chặn hoặc cảnh báo từ lúc tạo đơn (chủ BA `PRC-001` + `SAL-002`/`SAL-005`); `ops` đếm đơn khác `VND`, có khách, chưa giao, khác 0 thì người quyết từng ca. Nếu bật đa tiền tệ ⇒ phải thêm nhãn `currency` vào registry metric + sửa `XC-005` §5.1 (ADR-13) và kiểm lại mọi phép so minor units |
| 7 | Thuế **đã snapshot** trên dòng đơn (`XC-006` D3) trước GĐ2 | ⚠️ `XC-006` §14.5 ghi **application service chưa có** và dòng đơn hiện **chỉ** có `TaxAmount` (`Order.cs:137`), **chưa** có `TaxRate`/`TaxClassificationId` ⇒ nếu chưa bổ sung, `OrdReturnLines` **chỉ** snapshot được `TaxAmount` (`TaxAmountSnapshot`; **không** có cột thuế suất) (đủ cho hoàn tiền, **thiếu** cho điều chỉnh hoá đơn chi tiết) |
| 8 | Số lượng bán của một dòng **không** bị sửa sau khi đặt (`OrderLine.Quantity` **protected set**, `Order.cs:131`) | Nếu có nghiệp vụ sửa số lượng ⇒ CHECK `ReturnedQuantity <= Quantity` có thể **chặn oan** |
| 9 | Job đối soát hoàn tiền chạy **định kỳ**, chấp nhận trễ **15 phút** | Nếu cần tức thời ⇒ phải có worker nhịp ngắn + khoá riêng; và **không** được gọi cổng lại mù (ADR-08) |
| 10 | *(nợ ngoài phạm vi `D-138`, có chủ — không chặn Q nào)* Hôm nay mọi đường tạo đơn để `OrderLine.TaxAmount = 0` (đo ở `D-136`), nên (a) `GrandTotal = Subtotal − DiscountTotal + TaxTotal + ShippingTotal` (`Order.cs:243`) không cộng thuế hai lần và `tienHang = Subtotal − DiscountTotal` của `D-133` khớp `tienHangTra`; (b) POS trả hàng tính `quantity × unitPriceSnapshot` không chiết khấu/VAT (`RetailReturn.cs:258`); (c) phí ship hoàn hay không = Q3 | (a) Khi cả thuế dòng lẫn `TaxTotal ≠ 0`: `GrandTotal` cộng thuế hai lần và `Σ RefundAmount` lệch `GrandTotal − ShippingTotal`, `DoiChieuSoDu` lệch (`D-133`) — chủ: BA `SAL-002` + arch `Sales`, phải sửa **trước** khi bật thuế cấp dòng cho đơn Sales; (b) chủ: BA `POS` (RMA quầy ngoài `SAL-006`, `D-42`); (c) chủ: kế toán (Q3). Chi tiết `D-138` (4) chưa nêu: dòng trả trước mang snapshot `NULL` (phiếu trước `D-138`) mà số vừa tính `≠ 0` — BA hiểu là "khác" ⇒ NÉM (không xảy ra ở luồng thật: `D-135`/`D-609` ⇒ mỗi phiếu có `r0 = 0`, hàng rào luỹ kế không chạy); BE/QA xác nhận khi viết `S14b`, không chặn |
| 11 | *(nợ **trước release**, chủ `be` Sales + `qa`, `D-678` (3))* Lý do trả luôn đến từ danh mục §5.1. Server chưa kiểm: gọi thẳng API vẫn lưu được mã ngoài danh mục, hoặc `KHAC` không có mô tả | Lý do không thống kê được, và chữ tự do có thể mang thông tin cá nhân vào `OrderReturnRequestedEto`. Cách trả nợ: năm mã thành hằng số của Sales; `OrderReturnAppService.TaoPhieuAsync` từ chối hai ca trên bằng `Sales:0010` + `lyDo`, kèm test; 0 mã lỗi mới, 0 migration. **Không** kiểm trong hàm dựng `OrderReturn`, vì phiếu từ sàn cũng đi qua đó |
| 12 | *(nợ **trước release**, làm cùng AQ8, `D-680` (2))* Mọi shop đều bật `RequireGoodsReceipt`; chưa shop nào được tắt trước khi xong AQ8 (`D-658` (5)). `OrderReturnDto` không có trường này | Shop tắt cờ mà DTO chưa có trường `requireGoodsReceipt` ⇒ API cho hoàn sớm nhưng Web Admin vẫn ẩn nút hoàn |
| 13 | *(nợ **sau release**, `D-680` (3))* Màn tạo phiếu không biết hạn đổi trả của đơn | Nhân viên điền xong form mới biết đơn quá hạn (`Return:0005`). Không sai dữ liệu |
| 14 | *(nợ **trước release**, chủ `be` module `Inventory`, `D-682` (5))* Kho không bị ngừng dùng sau khi phiếu đã duyệt. Hôm nay không mở lại được kho đã ngừng: `Warehouse.KichHoatLai` có sẵn (`StockDocument.cs:52`) nhưng không API nào gọi | Phiếu đã duyệt mà kho bị ngừng thì không nhận tiếp được hàng, nên cũng không hoàn tiền, không đóng được. Chưa nhận gì thì còn huỷ được, nhưng tạo phiếu mới có thể đã quá hạn đổi trả (`Return:0005`); đã nhận một phần thì huỷ cũng không được. Cách trả nợ: thêm thao tác kích hoạt lại kho vào `WarehouseAppService`, cùng quyền `Inventory.Adjust` với ngừng dùng, có log, kèm sửa `INV-001`. Khi đó lối ra là mở lại kho, nhận hàng, ngừng lại. **Không** chặn việc ngừng dùng kho. Trước release `ops` đếm (chỉ đọc) phiếu `Requested`/`Approved`, hàng `Awaiting`/`PartiallyReceived`, kho nhận đã ngừng hoặc không còn |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.1 | 14/10/2026 | *(điền)* | Bản nháp đầu — chốt **phiếu trả RMA + 2 trục con** + bảng chuyển trạng thái **ném lỗi**; chốt **3 ADR tiền/kho/tiền-hoàn** (snapshot · `MoneyAllocator` · **cấm retry mù** khi `Unknown`); lập **bảng ép DB** §8.2 trả lời câu hỏi *"bỏ lock/ bỏ app đi, DB có chặn không?"* (2 bất biến **chưa đạt** — thuộc PaymentHub/Inventory); ghi nhận **F1–F13** từ code thật (`Order.SetStatus`, `RegisterRefund`, `RefundAsync` chưa cài đặt, thiếu `.Contracts`, thiếu `Money`, thiếu movement type hàng hỏng, thiếu nền `XC-002`, registry metric chưa có metric hoàn tiền, thiếu cột `ReturnedQuantity`) |
| v0.2 | 16/10/2026 | *(agent, session GĐ1)* | **LÁT CẮT 1 — BẤT BIẾN HOÀN TIỀN Ở TẦNG DOMAIN (`§16`)**: vá **`F1`** của chính tài liệu này — `RegisterRefund` **không kiểm gì** ⇒ nay **NÉM** ở 3 ca (hoàn vượt số đã thu · chưa thu được tiền · số tiền `≤ 0`), mỗi ca **một mã lỗi riêng** (`PaymentErrorCodes` `0002`/`0003`/`0004`); phát hiện **2 bug thật** ở trạng thái CUỐI (`MarkSucceeded`/`MarkFailed` **"hồi sinh"** giao dịch đã hoàn tiền); **+12 unit test**. ⏳ **CÒN** *(đúng tại 16/10/2026 — nay đã làm, xem §17)*: `RefundAsync` của VNPay **vẫn `NotImplementedException`** (F2) · chưa có app service/API hoàn tiền · chưa có phiếu RMA · chưa nối `SAL-004` ↔ hoàn tiền |
| v1.9 | 23/12/2026 | *(BA, N296, chuỗi `gd3-3` hàng `W30-1`)* | Áp SAL-006-arch §9 (S1–S19) + `D-609`, `D-650`…`D-654` + DOCREV vòng 4 #2–#5; bảng dưới. v1.1–v1.8 ở §35.9 |
| v1.10 | 23/12/2026 | *(BA, N296, chuỗi `gd3-3` hàng `W30-1`)* | Sửa theo DOCREV vòng 5 (7 P2, 6 P3): dòng 5, 8, 14, 16, 20 và 22–26 của bảng dưới; mọi dòng "Có" mang `D-xx` hoặc nhãn "chờ người ký G2" |
| v1.11 | 23/12/2026 | *(BA, N296, chuỗi `gd3-3` hàng `W30-1`)* | Áp `D-656` (Q20) và `D-657` (Q21): dòng 24, 27, 28 của bảng dưới; TC-56 mới |
| v1.12 | 23/12/2026 | *(BA, N296, chuỗi `gd3-3` hàng `W30-1`)* | Sửa theo DOCREV vòng 6 (3 P2, 5 P3) và SAL-006-arch vòng 4: dòng 1, 29–34 của bảng dưới |
| v1.12 (làm rõ chữ) | 24/12/2026 | *(BA, N299, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2b`)* | Không đổi luật nghiệp vụ của bản đã ký (`D-658`). TC-04 ghi mã thật `Sales:0011` thay nhãn `0003`; TC-08 tách ca có khoá (`Sales:0010`) và ca đọc trước commit (`Return:0002`); BR-022 nói rõ `23505` ở unique `VersionAfter` cũng ra `Return:0002` |
| v1.12 (làm rõ chữ) | 24/12/2026 | *(BA, N300, chuỗi `gd3-3` hàng `W30-2`)* | Theo DOCREV vòng 8 #1: chỉ đổi nhãn hiện trạng của F7 (khoá, `PayloadHash`), F18, F19 sang "đã sửa ở `W30-2b`". Không đổi luật nghiệp vụ |
| v1.12 (làm rõ chữ) | 25/12/2026 | *(BA, N300, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2c`)* | Đồng bộ với code, không đổi luật nghiệp vụ. Nhận hàng nhiều đợt, chứng từ hàng lỗi, quyền `Return.Receive` (F6, F17) sang "đã có ở `W30-2c`"; F16 và Migration 1 sang "đã có ở `W30-2a`"; nhãn chờ ký dẫn `D-658`. §5.1 ghi khi nào một lần gửi lại đợt được coi là khớp, §10 đổi số mặc định của ô nhận hàng, cả hai theo `D-661` |
| v1.12 (bổ sung sau khi ký) | 25/12/2026 | *(BA, N301, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2d`)* | **Đổi luật ở một chỗ, chưa ký:** BR-023 thêm câu đơn có khách mà tiền tệ khác `VND` thì không giao được (`D-664`, TẠM CHỐT, người xác nhận khi duyệt lô); kéo theo §6.2, TC-38 (viii), §15.3 #6. Còn lại chỉ đổi nhãn hiện trạng theo code `W30-2d` (§0, E11, §3, §6, §7.4, §9, TC-38, TC-54 (iv), TC-55 (ii), §36) |
| v1.12 (bổ sung sau khi ký) | 25/12/2026 | *(BA, N302, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2e`)* | **Thêm một mã lỗi, chưa ký:** đơn có hơn một giao dịch đã thu ⇒ `Payment:0012` `409` (`D-665`, TẠM CHỐT, người xác nhận khi duyệt lô) ở §3.3 #2, §6.2, §10, §12; câu mới AQ13 chặn phát hành. Q24, Q25 mới, còn mở. Còn lại chỉ đồng bộ hiện trạng theo code `W30-2e` (§0, §1, §3, §6–§12, §14, §15.2, §36), gồm trường chung của 6 ETO và giới hạn độ dài hai input |
| v1.12 (bổ sung sau khi ký) | 25/12/2026 | *(BA, N303, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2f`)* | **Bốn chỗ đổi, chưa ký** (TẠM CHỐT, người xác nhận khi duyệt lô): cổng từ chối ⇒ mã mới `Return:0016` `409`, và hoàn qua cổng chỉ trả về khi tiền đã ra (`D-670`; E9, E18, §3.3, §6, §12); bên nhận 6 ETO không đẩy DLQ vì khoảng trống phiên bản (`D-668`, Q24); hoàn tay chỉ nhập số chứng từ (`D-669`, Q25); hỏi cổng một lần mỗi nhịp thay cho 2 lần, metric chưa rõ thêm nhãn `result` (`D-671`; §3.3, §7.3, §8.5). `D-667`: hoàn chen nhau vượt trần ra `Return:0007`, đúng BR-009. `D-672` (TẠM CHỐT, không đổi code): đóng Q8 theo `D-671`; hết lượt hoàn qua cổng chỉ log `Warning`, không đẩy DLQ (Q26; E10, §12). Còn lại đồng bộ hiện trạng theo code `W30-2f` (§0, §7–§11, §14, §15.2, §36) |
| v1.12 (làm rõ chữ) | 25/12/2026 | *(BA, N304, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2g`)* | Đồng bộ với code, không đổi luật nghiệp vụ: 12 route, tên DTO và quyền xem thật (§6.1, §6.2, §9, §10); ghi rõ lỗi `400`/`404` không có `error.code` (§6.2, §12); nhãn hiện trạng ở §0, §1, §3.3, §14, §36 |
| v1.12 (bổ sung sau khi ký) | 25/12/2026 | *(BA, N305, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2h`)* | **Hai chỗ khác chữ bản đã ký, chưa ký** (người xem trước phát hành): (1) §7.2 thêm ca cùng vận đơn nhưng khác `OrderId` ⇒ một dòng DLQ lý do `XungDotPayload`, không NÉM, kèm lưu ý trước khi phát lại (`D-674`, TẠM CHỐT); đây là áp luật "lỗi tất định ⇒ một dòng DLQ" đã ký cho ca bản ký không nêu (§12, TC-57 mới); (2) §7.2, §7.3: khoá chống trùng của `ShipmentReturnedEto` thêm shop, bỏ `(TenantId, EventId)` vì sự kiện không có `EventId`; không thêm shop thì hai shop trùng mã vận đơn chặn nhau (`D-675`, TẠM CHỐT). Còn lại đồng bộ hiện trạng theo code `W30-2h` (§0, §3.2, §7.3, §8.3, §8.5, §12, §14, §36) |
| v1.12 (bổ sung sau khi ký) | 26/12/2026 | *(BA, N306, chuỗi `gd3-3` hàng `W30-3`)* | **Năm quyết định cho màn Web Admin, chưa ký** (TẠM CHỐT, người xác nhận khi duyệt lô), không đổi luật tiền ở §3.3: nút "Chốt tiền hoàn" hẹp hơn API (`D-676`; §10); nhãn "đã hoàn một phần" so với số đề nghị của phiếu (`D-677`; §10); danh mục năm lý do trả, `KHAC` bắt buộc mô tả (`D-678`; §5.1, §6.1, §10); nguồn kho khi tạo phiếu (`D-679`; §9, §10); DTO thêm số đơn và ngày tạo, cảnh báo đơn chưa ghi nhận thu (`D-680`; §6.1, §10). Ba nợ mới ở §15.3 #11–#13, hai nợ đầu phải trả trước release. §10, §36 ghi Web Admin đã làm ở `W30-3` |
| v1.12 (bổ sung sau khi ký) | 26/12/2026 | *(BA, N307, chuỗi `gd3-3` hàng `W30-4`)* | **Hai điều kiện mới, chưa ký** (TẠM CHỐT, người xác nhận khi duyệt lô), từ review code; viết **trước** khi code, nay đã có code (§36): (1) phiếu chưa duyệt không hoàn tiền, bất kể `RequireGoodsReceipt` (`D-681`; §3.3 #2, §6.2, §12, TC-58); (2) tạo và duyệt phiếu đòi kho nhận tồn tại và đang hoạt động (`D-682`; §3.1 #1/#2, §6, §7.4, §12, TC-39, TC-59), kèm nợ trước release về mở lại kho (§15.3 #14). Làm rõ §10: màn hiện lý do thật của lỗi nghiệp vụ, không hiện câu chung của ABP (TC-60) |

**Thay đổi v1.9 đến v1.12 — người đã ký 24/12/2026 (`D-658`).** So với v1.8 (bản đã ký 22/12/2026); chữ "chờ người ký G2" trong bảng là trạng thái lúc trình. "Có" = hệ thống sẽ chạy khác chữ của v1.8.

| # | Chỗ sửa | Nguồn | Đổi hành vi? |
|---|---|---|---|
| 1 | BR-023, §1 bước 11, §4.2 #8, §7.1, §7.4, TC-38, F15: ghi/đảo sổ khách qua `ILoyaltyEarnGateway`, không gọi `ICustomerLedger` | S1, `D-168`, `D-490` | **Có** (`D-490`) — điểm tích của đơn Sales do cổng tính, không còn bằng 0. Đơn có khách **chỉ sang được `Delivered` khi ghi được điểm**: thiếu luật điểm, tài khoản điểm bị khoá hoặc khách bị chặn ⇒ đơn không sang được; shop không tích điểm đặt tỉ lệ 0 qua `Loyalty:SeedRule:*`, chỉ có tác dụng khi DB chưa có luật điểm; đã có luật thì seed bỏ qua và chưa có màn sửa |
| 2 | §1 E15, §5.1, §6.2, TC-10, TC-44: `Messaging:0002` → `Messaging:0001` | S2 | Không — sửa mã ghi sai |
| 3 | §0, §5.1, §8.1 #4, §8.2, §11, §14, F2, F11: CHECK trần hoàn ở `PaymentHub` đã có | S3 | Không |
| 4 | §1 bước 9/11, §3.1 #6, §4.1, §7.1: đơn sang `Returned` khi **nhận đủ hàng**, không phải khi đóng phiếu | S4, `S14H` | Không — đúng code và TC-41 |
| 5 | BR-010, §3.3 #6, #9, #10, #11, §3.1 #3–#5, §7.1 `RefundIssuedEto`, TC-50: hoàn một phần rồi còn thiếu ⇒ `Pending`, được tạo lần hoàn tiếp; từ chối/huỷ ⇒ `NotRequired`; thao tác "chốt tiền hoàn" | S5, AQ3 | **Có** — chờ người ký G2 (phần chốt tiền: AQ3) |
| 6 | BR-009, E8, A5, §3.3 #1/#2, §12, Q6, TC-50: đơn chưa thu tiền khởi đầu `Pending`, hoàn tay chỉ còn trần phiếu | S6, AQ3 | **Có** — chờ người ký G2 (AQ3); trái đề xuất `NotRequired` của v1.8 |
| 7 | §1 bước 10, §4.1, §12, TC-51: gọi cổng **ngoài** transaction, hai UoW; commit `Unknown` rồi mới ném `0009` | S7 | **Có** — chờ người ký G2; để an toàn tiền |
| 8 | §5.1, §8.2, TC-33, TC-53: `OrdRefunds` bỏ `RawResponseMasked`, thêm 3 cột, index "một lần hoàn đang mở", CHECK bằng chứng, CHECK snapshot của dòng trả; chứng từ toàn dấu cách bị DB chặn, khoảng trắng khác do ứng dụng chặn | S8, SAL-006-arch §4 | **Có** — chờ người ký G2; DB chặt hơn |
| 9 | §5.1, BR-022, §11, §6.1, §9: CHECK đóng phiếu; `ConcurrencyStamp` thay cột `RowVersion`; đóng phiếu dùng quyền `.Return.Approve` | S9 | **Có** — chờ người ký G2; đổi quyền đóng phiếu |
| 10 | §4.1, §6.2, §10: route `/api/v1/order-returns`, thêm `/close`, `/refund/settle` | S10, `D-525` | **Có** — chờ người ký G2; đổi địa chỉ API (chưa ai gọi), theo khuôn `D-525` |
| 11 | BR-010, E10, §3.3 #7, §6.1, §7.3, §11, TC-19, TC-52: hoàn tay phải gửi `AttemptNo`; trần 3 lần chỉ đếm lần `Failed` qua cổng | S11 | **Có** — chờ người ký G2 |
| 12 | E17, §6.2, §11, §12, TC-51: cờ hoàn qua cổng **tắt mặc định** ⇒ `Return:0015` | S12, AQ4 | **Có** — chờ người ký G2 (AQ4) |
| 13 | §6.2, §10, §12, Q19, TC-49: `Sales:0010` ⇒ `409`, `Sales:0011` ⇒ `400`; nhánh sai revision/đợt rỗng dùng `Sales:0010` | S12, `D-654` | **Có** (`D-654`) — trước là `403` |
| 14 | §1 Trigger/Pre-Condition/A2, §4.2 #10, §7.2, §12, TC-12, TC-46, TC-47: `ShipmentReturnedEto` chỉ đưa đơn tới `ReturnConfirmed`, không tạo phiếu; xét "đơn đã kết thúc" trước đường đi | S13, `D-651` | **Có** — chờ người ký G2 (`D-651`) |
| 15 | A4, §3.2, §12, Q2: `Waived` chưa mở; phiếu khách gửi thiếu hàng bị treo | S14, AQ8 | **Có** — hoãn, chờ người ký G2 (AQ8) |
| 16 | §3.1 (#6 và "Phiếu cũ sai tiền"), §3.3 #2/#7/#11, §5.1, §6.2, §11, §12, §14.3, TC-54: gộp một migration, `NULLS NOT DISTINCT` bằng annotation; phiếu cũ sai tiền không hoàn, không chốt, không đóng được tới khi người quyết; §11 liệt kê ba nhóm dữ liệu cũ, nhóm 3 xử lý trước phát hành | S15, AQ7, `D-653` (5) | Phần dữ liệu cũ: **Có** — chờ người ký G2 (AQ7) |
| 17 | §7.1: 6 ETO là sự kiện thông báo | S16, `D-628` | Không |
| 18 | ADR-11, BR-005, §3.1, §3.3 #8, §6.2, §8.3, §12, §15.1 Q17, §15.1a, §15.3, TC-40: Q17 đã đóng = (a), không có lần trả thứ hai | S17, `D-609` | Không |
| 19 | ADR-11, §3.1 #4/#5, §12, F16, TC-42 (xii): dẫn CR-3 ở [sal-003 §3.2](sal-003-state-machine-4-truc.md); `HuyAsync` tự so phiếu với đơn và NÉM khi lệch chéo | S18, AQ1 | **Có** (2 cạnh `→ Open`) — chờ người ký G2 (AQ1); phép so: làm rõ `D-135` |
| 20 | A7, §4.2 #11, §6.2, §12, TC-48: chặn đường trả hàng cũ cho đơn đã giao; đơn đã `Returned` gọi lại vẫn 0 ghi như cũ | S19, AQ10, `D-653` | **Có** — chờ người ký G2 (AQ10) |
| 21 | Thứ tự Q18/Q19, chữ Q17/Q19, ngày ở mục Đối chiếu | DOCREV vòng 4 #2–#5 | Không |
| 22 | §1 A5/E11, §3.3 #2/#7, §6.2, §12, TC-50 (vii): **không hoàn tiền khi hàng chưa nhận đủ** (v1.8 #2 chỉ đòi đã thu tiền và trong trần) | SAL-006-arch §5.4, §8; AQ8 | **Có** — chờ người ký G2 (AQ8) |
| 23 | §3.1 #6, §3.3 #2/#7: **bỏ Job** khỏi cột "Ai": hệ thống không tự đóng phiếu, không tự hoàn, không tự thử lại; job chỉ đối soát kết quả (§3.3 #6) và đánh dấu quá hạn (§3.2 #4) | SAL-006-arch §5.4–§5.6 | **Có** — chờ người ký G2 |
| 24 | §3.1 #6, §3.2, §6.2, §12, Q20, TC-55: phiếu `NotReturned` chỉ huỷ được, job không đụng `RefundStatus` (v1.8: job đặt `NotRequired`, người đóng hoặc huỷ) | SAL-006-arch §5.5, Q20, `D-656` | **Có** (`D-656`) — người ký cùng G2 |
| 25 | §5.1 `RefundMethod`/`Method`/`EvidenceReference`, TC-51 (v), TC-52: `OrdRefunds.Method` đặt theo thao tác, không copy từ phiếu | DOCREV vòng 5 #2 | **Có** — chờ người ký G2 |
| 26 | §0, ADR-11, §8.3 #3, F16: số dòng `Order.cs`; TC-50 (iii) tách ca | DOCREV vòng 5 #12, #13 | Không |
| 27 | E11, §3.2 #4, §3.3 #2, §6.2, §12, TC-55 (v)(vi): job quá hạn bỏ qua phiếu đã có tiền ra; phiếu `NotReturned` cấm hoàn tiền bất kể `RequireGoodsReceipt` | Q20, `D-656` | **Có** (`D-656`) — người ký cùng G2 |
| 28 | BR-010, E10, §3.3 #2/#7, §6.2, §12, TC-17, TC-19, TC-56: trần số lần chỉ chặn đường qua cổng, hoàn tay vẫn được; còn lần chưa rõ kết quả thì cấm cả hai đường, mã mới `Payment:0011` | Q21, `D-657` | **Có** (`D-657`) — người ký cùng G2 |
| 29 | §3.2 #4, §11, TC-55 (vii)(viii): hạn gửi hàng tính từ **giờ duyệt phiếu**, đủ `ReturnDeadlineDays × 24 giờ`; thiếu dòng lịch sử duyệt ⇒ job bỏ qua, log `Warning` (v1.8 không ghi mốc) | S25, SAL-006-arch §5.8 | **Có** — chờ người ký G2 |
| 30 | E11, §3.1 #6, §6.2, §12, TC-21 (ii): đóng phiếu đòi hàng đã `Received`/`Waived` **bất kể** `RequireGoodsReceipt`; cờ chỉ quyết việc hoàn tiền sớm | DOCREV vòng 6 #1, `D-656` | Không — khớp BR-015 và code |
| 31 | ADR-12, BR-016, §8.3, F13, TC-29: chỉ cấm lồng hai khoá **của Sales**; hoàn tiền giành thêm `payments:refund:*` khi đang giữ khoá phiếu | DOCREV vòng 6 #2, `D-657` (4) | **Có** (`D-657`) — người ký cùng G2; v1.8 cấm mọi khoá lồng |
| 32 | §11: cờ mới `Sales:Workers:Enabled` mặc định tắt; điều kiện bật `GatewayRefundEnabled`; chưa cho shop tắt `RequireGoodsReceipt` (Q22) | SAL-006-arch §4, §5.6, AQ8 | **Có** — chờ người ký G2; hai job không chạy tới khi bật cờ |
| 33 | BR-010, E10, §6.2, §10, §12, §15.1 AQ11/AQ12: ghi rõ `Payment:0011` chưa có lối ra, kể cả khi cờ cổng tắt; đổi thông điệp | DOCREV vòng 6 #3, #4, #6; SAL-006-arch R9, R10 | Không — nói rõ hệ quả của dòng 28 |
| 34 | §3.2, TC-49, TC-50, TC-51 (iv), TC-54, TC-55: nhãn lát, thêm vế chạy job | SAL-006-arch §6, §11 | Không |

---

## 16. ✅ **LÁT CẮT 1 — BẤT BIẾN HOÀN TIỀN Ở TẦNG DOMAIN** (16/10/2026)

> ⚠️ **PHẠM VI NÓI RÕ:** lát cắt này **chỉ** làm **tầng domain của `PaymentHub`** — nơi `SAL-006` §15.2 **F1**
> đã chỉ ra: *"`RegisterRefund` không kiểm gì"*. **Chưa** làm: phiếu RMA, app service/API hoàn tiền,
> và `RefundAsync` của VnPay (vẫn `NotImplementedException` — **F2**). Nợ ghi ở **§16.5**.

### 16.1 Vấn đề: **mã hoàn tiền KHÔNG có gì chặn** (đã đọc mã, không suy đoán)

Phiên bản `RegisterRefund` trước lát cắt này **nguyên văn** là:

```csharp
public void RegisterRefund(decimal amount)
{
    RefundedAmount += amount;
    Status = RefundedAmount >= Amount ? Refunded : PartiallyRefunded;
}
```

⇒ **Không** kiểm trạng thái, **không** kiểm số tiền, **không** kiểm tổng đã hoàn. Ba hệ quả **đọc được từ mã**:

| # | Hệ quả | Vì sao nghiêm trọng |
|---|---|---|
| **1** | Hoàn **vượt** số đã thu **LỌT** | Sổ ghi *"đã hoàn nhiều hơn đã thu"* mà **không lỗi nào**; status nhảy `Refunded` ⇒ **kế toán tin là xong** |
| **2** | Hoàn cho giao dịch **CHƯA THU ĐƯỢC** (`Initiated`/`Failed`) **LỌT** | **Chi tiền chưa từng nhận** — mất tiền thật |
| **3** | `amount ≤ 0` **LỌT** | Số âm **GIẢM** `RefundedAmount` ⇒ **che mất** một lần hoàn đã xảy ra |

📌 **Vì sao DB KHÔNG cứu được (đối chiếu §8.2 của tài liệu này):** bất biến *"hoàn ≤ thu"* là bất biến
**liên cột theo THỜI GIAN** (tổng của nhiều lần), **không** phải một hàng ⇒ **không** viết được `CHECK`.
⇒ **Tầng domain là chốt DUY NHẤT** cho tới khi có bảng dòng hoàn tiền + ràng buộc tổng.

### 16.2 Đã làm gì

| # | Thành phần | Nội dung |
|---|---|---|
| **1** | `RegisterRefund` **kiểm TRƯỚC khi gán** | 🔒 **Tính → kiểm → mới gán** (bài học `InventoryItem.ApplyMovement`, 15/10/2026): gán trước rồi kiểm ⇒ entity **ở lại trạng thái SAI trong bộ nhớ**, EF vẫn theo dõi ⇒ một `SaveChanges` **vì việc khác** ghi số sai xuống DB. *"Ném lỗi mà để lại rác là gieo bug."* |
| **2** | Ba mã lỗi **RIÊNG** (`PaymentErrorCodes`) | `0002` hoàn vượt số đã thu · `0003` chưa thu được tiền · `0004` số tiền `≤ 0`. 📌 **Vì sao không gộp một mã:** mỗi ca cần **một hành động khác nhau** của CSKH (kiểm **số tiền** vs kiểm **trạng thái** vs sửa **tham số**) — gộp là **chỉ dẫn sai**, đúng bài học `INV-003` `0042` |
| **3** | 📍 `PaymentErrorCodes` đặt **TRONG MODULE** (`modules/PaymentHub/.../Payments/`) | ⚠️ `PaymentHub.Domain` **không** tham chiếu `eCommerce.Domain.Shared` (module tự chứa — quy ước #2). Khai thêm bản ở `eCommerceConsts` sẽ thành **HAI nguồn sự thật** cho cùng mã (đúng họ lỗi `XC-003` **F2** đã xảy ra với mã miền KÊNH) |
| **4** | `ConHoanDuoc` (`Amount − RefundedAmount`, kẹp `≥ 0`) | Client cần biết **còn bao nhiêu** trước khi gửi, thay vì gửi rồi nhận lỗi |
| **5** | 🚨 **Vá 2 bug THẬT về trạng thái CUỐI** | `MarkSucceeded` **chỉ** chặn `Succeeded` ⇒ webhook gửi lại (IPN **at-least-once**) sau khi hoàn tiền **"hồi sinh"** giao dịch về `Succeeded` ⇒ **sổ sách tự mâu thuẫn** (*"Succeeded, đã thu tiền — mà đã hoàn 100 %"*). `MarkFailed` **cùng lỗi** (ghi `Failed` lên giao dịch đã hoàn ⇒ **xoá dấu vết dòng tiền**). Nay **cả hai** coi `Succeeded`/`PartiallyRefunded`/`Refunded` là **trạng thái CUỐI** |

### 16.3 🚨 Bài học: **hai hàm trạng thái phải NHẤT QUÁN về "trạng thái nào là CUỐI"**

`MarkSucceeded` và `MarkFailed` **cùng** phải trả lời một câu: *"trạng thái nào là cuối?"*.
Phiên bản trước: **cả hai** đều chỉ chặn `Succeeded` — **cả hai đều quên** `PartiallyRefunded`/`Refunded`
vì hai giá trị đó **được thêm sau** (khi làm hoàn tiền) mà **không** rà lại hai hàm này.
📌 Đây là dạng lỗi *"thêm giá trị enum mới ⇒ phải rà MỌI chỗ chuyển trạng thái"* — **không** có lỗi biên dịch nào chỉ ra.

🔒 **Và cả hai bug đều do TEST bắt, không do đọc mã:** test
`Webhook_gui_lai_sau_khi_da_Refunded__KHONG_doi_trang_thai_ve_Succeeded` **ĐỎ** ngay lần chạy đầu.
⇒ Bài học Phụ lục C lặp lại: **cơ chế (test) bắt được thứ mà đọc mã bỏ sót**.

### 16.4 ✅ Kiểm chứng

| Nhóm | Số ca | Nội dung |
|---|---|---|
| Hoàn vượt / cộng dồn | 3 | vượt ⇒ NÉM + **entity nguyên vẹn** · cộng dồn vượt ⇒ NÉM ở lần vượt, các lần trước giữ nguyên · hoàn đúng bằng ⇒ `Refunded` |
| Trạng thái chưa thu | 3 | `Initiated` · `Pending` · `Failed` ⇒ **đều NÉM** `0003` |
| Số tiền không hợp lệ | 3 | `0` · `-1` · `-500000` ⇒ **đều NÉM** `0004` |
| Ba mã phải **khác nhau** + không mượn `0001` | 1 | chống "một mã cho mọi ca" |
| Trạng thái cuối (bug vừa vá) | 1 | webhook gửi lại sau `Refunded` ⇒ **không** hồi sinh |
| Hoàn một phần | 1 | `PartiallyRefunded` + `ConHoanDuoc` giảm đúng |
| **Tổng** | **+12** | `846 unit` (toàn bộ xanh) · build **0 lỗi / 0 cảnh báo** |

📌 **Chưa có kiểm chứng HTTP** cho lát cắt này — **vì chưa có API/endpoint hoàn tiền** (mới có tầng domain).
Ghi rõ để **không** ai đọc *"846 test xanh"* thành *"hoàn tiền đã chạy được"*.

### 16.5 ⏳ NỢ (KHÔNG phải tính năng đã có)

| # | Nợ | Ghi chú |
|---|---|---|
| **1** | 🚨 **`RefundAsync` của VNPay vẫn `NotImplementedException`** (**F2** của tài liệu này) | Chưa gọi được cổng ⇒ **chưa hoàn tiền thật được**. 📌 Đây vẫn là **cổng kiểm soát GĐ1 còn trống** (*"không mất tiền"*) |
| **2** | **Chưa có app service/API hoàn tiền** | Chưa có đường nào gọi `RegisterRefund` từ bên ngoài (grep: **0** chỗ gọi) ⇒ bất biến mới **chưa được dùng ở đường thật** |
| **3** | **Chưa có phiếu RMA** (`ReturnRequest` + 2 trục con, `§0` của tài liệu này) | Toàn bộ luồng trả hàng theo RMA **chưa có code** |
| **4** | **Chưa nối `SAL-004` ↔ hoàn tiền** | `SAL-004` đã làm **trả hàng kho** (`CustomerReturn`); **hoàn TIỀN** cho khách vẫn tách rời |
| **5** | **Chưa có metric/bảng dòng hoàn tiền** | `RefundedAmount` là **tổng trên entity** ⇒ không truy vấn được *"hoàn lúc nào, vì sao, ai duyệt"*. Cần bảng dòng + ràng buộc tổng **ở DB** (§8.2) |
| **6** | **Chưa dùng `Money`** (`eCommerce.Kernel`) cho số tiền hoàn | Hiện `decimal` trần; `RegisterRefund` **chỉ** dùng `>`/`<=` nên an toàn trước `XC-001` BR-003, nhưng chưa theo `XC-001` |

### 16.6 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.2 | 16/10/2026 | *(agent, session GĐ1)* | **§16 — LÁT CẮT 1: BẤT BIẾN HOÀN TIỀN Ở TẦNG DOMAIN**: `RegisterRefund` nay **kiểm trước khi gán** (3 ca ⇒ 3 mã riêng `0002`/`0003`/`0004` trong `PaymentErrorCodes` **của module**) · `ConHoanDuoc` · 🚨 **vá 2 bug trạng thái CUỐI** (`MarkSucceeded`/`MarkFailed` hồi sinh giao dịch đã hoàn tiền) · **+12 unit test** (846 tổng). Ghi **§16.3** (hai hàm trạng thái phải nhất quán) · **§16.5** (nợ: `RefundAsync` **vẫn chưa cài**, chưa có API, chưa có RMA) |

---

## 17. ✅ **LÁT CẮT 2 — `RefundAsync` VNPAY + API HOÀN TIỀN** (16/10/2026)

> ⚠️ **PHẠM VI NÓI RÕ:** lát cắt này **cài thật** `RefundAsync`/`QueryStatusAsync` của VNPay và dựng
> **app service + 4 endpoint** cho vận hành — tức đóng **F2** (§15.2) và **nợ #1/#2** của §16.5.
> 🚫 **CHƯA** có phiếu RMA (`ReturnRequest`, §0), **chưa** nối `SAL-004` ↔ hoàn tiền, **chưa** có bảng
> dòng hoàn tiền + metric, và **chưa** kiểm chứng được **tiền thật ra** (không có credential sandbox).
> Nợ ghi ở **§17.7**.

### 17.1 Vì sao phải sửa **KIỂU TRẢ VỀ** trước khi cài (bài học thiết kế)

`IPaymentProvider.RefundAsync` cũ trả `Task<bool>` — và đó là **sai kiểu**, không phải *"chưa đẹp"*:

| Vấn đề của `bool` | Hậu quả **cụ thể** |
|---|---|
| Không phân biệt **"cổng đã nhận"** với **"tiền đã ra"** | Hoàn tiền VN là **BẤT ĐỒNG BỘ**: cổng nhận (mã `00`) rồi xử lý sau, **có thể thất bại** ⇒ `true` bị đọc là *"đã hoàn xong"* ⇒ **không ai** theo dõi bước xác nhận |
| Không có chỗ ghi **mã phản hồi** | Khi sai thì **không điều tra được** (cổng chỉ nói *"Invalid Checksum"*, không nói sai ở đâu) |
| Không phân biệt **lỗi hạ tầng** với **cổng từ chối** | Timeout nghĩa là **KHÔNG BIẾT** cổng có nhận hay không ⇒ `false` bị đọc là *"chắc chắn chưa hoàn"* ⇒ **thử lại** ⇒ **hoàn HAI LẦN** |

⇒ Thay bằng **`RefundResult`** với **ba** trạng thái **tách biệt**:
`DaNhanYeuCau` (cổng đã nhận) · `DaHoanThat` (tiền **đã ra**, đã ghi sổ) · `ChoXacNhan` (**phải** đối soát tiếp).
📌 Cùng họ lỗi *"báo thành công trong khi chưa làm xong"* đã gây **mất đơn vĩnh viễn** ở `ChannelShopSyncer`.

### 17.2 Đã làm gì

| # | Thành phần | Nội dung |
|---|---|---|
| **1** | **`VnPayRequestBuilder`** (**MỚI**, lõi thuần) | `ThamSoHoanTien` (`vnp_Command=refund`, `vnp_TransactionType` `02`/`03`) · `ThamSoTruyVan` (`querydr`) · `DungChuoiKy` · `Ky` (HMAC-SHA512 hex thường) · `TinhSoTien` (**×100**, `AwayFromZero`) · `KiemChuKy` · `DocPhanHoi` · `DocJsonPhang` |
| **2** | **`VnPayPaymentProvider.RefundAsync`** | **CÀI THẬT**: ký + POST JSON + đọc phản hồi. ⚠️ **Luôn** `DaHoanThat = false` + `ChoXacNhan = true` khi cổng nhận (`00` — xem §17.3) |
| **3** | **`QueryStatusAsync`** | **CÀI THẬT** (`querydr`) + **ánh xạ mã có chủ ý** (§17.4) |
| **4** | **`IPaymentProvider.RefundAsync`** thêm `providerTransactionId` | `vnp_TransactionNo` (từ **IPN đã xác thực**) ⇒ tra giao dịch gốc **tất định**, không để cổng tự đoán |
| **5** | **`eCommerce.PaymentHub.Application.Contracts`** (**PROJECT MỚI**) | `PaymentTransactionDto` · `HoanTienInput` · `HoanTienKetQuaDto` · `IPaymentAppService`. 📌 Trước đó module **không có** project Contracts ⇒ không có hợp đồng nào cho tầng ngoài |
| **6** | **`PaymentAppService`** (**MỚI**) | 4 endpoint + **4 bất biến** cưỡng chế (§17.5) |
| **7** | **`PaymentErrorCodes.KhongTimThayGiaoDich`** (`0005`) | Mã riêng cho *"không có giao dịch"* — chỉ dẫn khác hẳn *"sửa số tiền"* |
| **8** | **`PaymentTransaction.DungDuocDeHoan`** | Gộp **một chỗ** điều kiện *"đã thu được tiền"* (được kiểm ở **2** nơi) |
| **9** | **DI**: `IPaymentProvider` + `AddHttpClient<VnPayPaymentProvider>` (ở **Host**) | §17.6 |
| **10** | **4 endpoint** (đo bằng swagger thật) | `GET theo-ma` · `GET danh-sach` · `POST hoan-tien/{id}` · `POST truy-van-trang-thai/{id}` |

### 17.3 🚨 **`00` = "CỔNG ĐÃ NHẬN", KHÔNG PHẢI "TIỀN ĐÃ RA"** — bất biến trung tâm

`DocPhanHoi` **cố ý** đặt:

```csharp
kq.DaNhanYeuCau = true;    // cổng nhận yêu cầu
kq.DaHoanThat   = false;   // ⇐ LUÔN false khi chỉ có mã `00`
kq.ChoXacNhan   = true;    // ⇒ PHẢI đối soát `querydr`
```

📌 Nếu đổi `DaHoanThat = true` ở đây thì `PaymentAppService` sẽ gọi `RegisterRefund` ⇒ **ghi sổ "đã hoàn"**
trong khi tiền **chưa** ra ⇒ **sổ sách nói dối**, khách khiếu nại, và **không ai** theo dõi bước xác nhận.
🔒 Test `DocPhanHoi__ma_00__DA_NHAN_yeu_cau_NHUNG_CHUA_xac_nhan_tien_ra` khoá bất biến này.

### 17.4 Ánh xạ mã `querydr` — chỗ **KHÔNG ĐƯỢC ĐOÁN**

| Mã | Trạng thái nội bộ | Vì sao |
|---|---|---|
| `00` | `Succeeded` | đã thu tiền |
| `24` | `Cancelled` | khách **cố ý** huỷ — **khác** `Failed` (không phải lỗi) |
| `01`/`02`/`04`/`07` | `Failed` | giao dịch không thành công |
| **khác** | **`Pending`** | 🚨 **KHÔNG ĐOÁN**: mã lạ ⇒ *"vẫn chưa biết"* ⇒ để job gọi lại. Ánh xạ bừa sang `Failed` sẽ **chôn** một giao dịch **đã thu tiền** ⇒ **mất tiền im lặng** |

⚠️ Và lỗi hạ tầng/cấu hình ⇒ **`Pending`** (không phải `Failed`): *"chưa biết"* **khác** *"không thành công"*.

### 17.5 Bốn bất biến cưỡng chế trong `PaymentAppService`

| # | Bất biến | Vì sao |
|---|---|---|
| **1** | **Chỉ ghi sổ khi `DaHoanThat`** | §17.3 |
| **2** | **Lỗi hạ tầng ⇒ `ChoXacNhan = true`** (buộc đối soát) | 🚨 **Phát hiện ĐO ĐƯỢC** — xem §17.6 |
| **3** | **Khoá phân tán `payments:refund:{id}`** | ⚠️ Entity **không** đủ: `RegisterRefund` chặn ở tầng **ghi sổ**, nhưng hai request cùng qua kiểm tra rồi **cả hai gọi cổng** ⇒ hoàn **gấp đôi** — và bất biến chỉ *phát hiện* **SAU KHI** tiền đã ra |
| **4** | **Lý do + `NguoiThucHien` BẮT BUỘC** | Hoàn tiền không lý do thì 6 tháng sau **không ai** giải thích được vì sao tiền ra (và đó cũng là `vnp_OrderInfo` cổng yêu cầu) |

➕ **`TruyVanTrangThaiAsync` CHỈ TIẾN, KHÔNG LÙI**: nếu cổng nói *"chưa biết"* (`Pending`) mà ta **đã** có tiền thì **KHÔNG** hạ trạng thái — hạ sẽ mở đường cho việc **thu lại** hoặc **huỷ đơn oan**.
📌 Cùng họ lỗi đã vá ở nhánh trạng thái CUỐI của `MarkSucceeded` (§16.3).

### 17.6 🚨 **Phép đo bắt được LỖ HỔNG THẬT trong hợp đồng** (giá trị lớn nhất của lát cắt)

Probe gọi cổng **THẬT** (không có credential sandbox) ⇒ VNPay trả nội dung **không phải JSON**
⇒ `DocPhanHoi` ném `FormatException` ⇒ `loiHaTang = "FormatException"`.

**Kết quả ĐO ĐƯỢC ở lần chạy đầu: `choXacNhan = false`** ❌ — tức tầng gọi **được phép hiểu**
*"chắc chắn chưa hoàn"* ⇒ có thể **thử lại** ⇒ **hoàn HAI LẦN**.

🔑 **Vì sao đây là lỗ hổng THẬT, không phải chi tiết nhỏ:** *"**KHÔNG đọc được phản hồi**"* **KHÁC HẲN**
*"**cổng TỪ CHỐI**"*:

| Ca | Cổng đã xử lý? | `ChoXacNhan` **đúng** |
|---|---|---|
| Cổng từ chối (đọc được phản hồi, mã ≠ `00`) | **Có, đã xử lý và không hoàn** | `false` ✅ |
| **Không đọc được phản hồi** (HTML 502, JSON méo, timeout) | **KHÔNG BIẾT** | **`true`** ⬅ **đã sửa** |

⇒ Sửa: đặt `ChoXacNhan = true` **ngay trong nhánh không-đọc-được**, và `PaymentAppService` **phân nhánh** theo
`LoiHaTang` (nó **không** chỉ để ghi log — nó là **cờ phân biệt**), thêm neo log riêng **`[PAY-KHONG-XAC-DINH]`**.

📌 **Bài học:** nếu chỉ đọc mã thì cả hai ca **trông giống nhau** (đều `DaNhanYeuCau = false`).
**Chỉ phép đo với một phản hồi THẬT (dù lỗi) mới lộ ra** rằng hai ca cần **hai kết luận khác nhau**.

### 17.7 ✅ Kiểm chứng

**Unit test `VnPayRefundTests` — 27 ca:**

| Nhóm | Nội dung |
|---|---|
| Tham số `refund` | đủ trường bắt buộc · `02` (toàn phần) vs `03` (một phần) · **KHÔNG thêm `vnp_TransactionNo` rỗng** (rỗng làm **lệch chữ ký**) |
| `TinhSoTien` | ×100 + `AwayFromZero` (5 ca) · **không dùng `double`** (số tiền lớn 10^15) |
| **Chữ ký** | khớp **HMAC-SHA512 tính ĐỘC LẬP bằng .NET** · khoá sắp xếp `Ordinal` + URL-encode · **bỏ** `vnp_SecureHash{Type}` khi ký · **bỏ tham số RỖNG** cho khớp quy tắc VNPay · thiếu chữ ký ⇒ `false` (không ném) · sai khoá ⇒ `false` |
| **`DocPhanHoi`** | 🚨 **mã `00` ⇒ `DaHoanThat = FALSE` + `ChoXacNhan = TRUE`** · **chữ ký sai ⇒ KHÔNG tin dù nội dung nói thành công** (chống giả mạo) · thiếu `HashSecret` ⇒ **fail-closed** · mã khác `00` ⇒ từ chối + lý do · thân rỗng ⇒ không ném · **không phải JSON ⇒ `FormatException` được BẮT** |
| `DocJsonPhang` | giữ **nguyên văn** giá trị · `null` ⇒ **rỗng** (không phải chuỗi `"null"`) · JSON hỏng ⇒ `FormatException` |
| `querydr` | đúng `vnp_Command` + đủ trường |
| **`RefundResult` mặc định** | 🔒 **tất cả `false`** (**fail-closed**): không chắc thì **không** ghi sổ |

**Probe HTTP thật (`tools\_tam-pay\sal-006-kiem.ps1`) — 12/12 ca ĐẠT:**

| # | Ca | Kỳ vọng | **Đo được** |
|---|---|---|---|
| C1 | `GET /api/app/payment/theo-ma` | `200` + đúng giao dịch + `conHoanDuoc=199000` | **`200`** ✅ |
| C2 | `GET /api/app/payment/danh-sach` | `200` + thấy 3 giao dịch thử | **`200`** ✅ |
| **D1** | Hoàn **vượt** số đã thu (`250000` / đã thu `199000`) | **`403`** · `Payment:0002` · **KHÔNG gọi cổng** | **`403` · `eCommerce:Payment:0002`** ✅ |
| D2 | Số tiền `= 0` | `403` · `Payment:0004` | **`403` · `0004`** ✅ |
| D3 | Giao dịch **CHƯA THU** (`Initiated`) | `403` · `Payment:0003` | **`403` · `0003`** ✅ |
| D4 | **Thiếu lý do** | `403` (audit bắt buộc) | **`403`** ✅ |
| **E1** | 🚨 Gọi cổng **THẬT** (không credential) | **`RefundedAmount` VẪN `= 0`** | **`0.0000`** trong DB ✅ — **KHÔNG ghi sổ nhầm** |
| E2 | Không có trường `success` trần | có `choXacNhan` + `daHoanThat` | ✅ |
| **E3** | 🚨 Cổng chưa xác nhận ⇒ `daHoanThat=false` + **`choXacNhan=true`** | đúng | **`false` / `true`** ✅ (sau khi vá §17.6) |
| E4 | Lỗi hạ tầng **được ghi rõ** | `loiHaTang` có giá trị | **`FormatException`** ✅ |
| F1 | `POST truy-van-trang-thai` | `200` + **không hạ** trạng thái giao dịch đã thu tiền | **`200`** ✅ |
| F2 | Tra mã **không tồn tại** | **`204`** (ABP: `null` ⇒ No Content), **không ném** | **`204`** ✅ |

**Neo log (đo được):** `PAY-KHONG-XAC-DINH` = **1** — và đó là neo **đúng** cho ca này;
`PAY-DA-HOAN`/`PAY-CHO-XAC-NHAN`/`PAY-TU-CHOI-HOAN` = **0** (vì cổng chưa từng xác nhận và chưa từng từ chối
— ta **không đọc được** phản hồi). 📌 Ba neo **phải khác nhau**: gộp lại thì không phân biệt được
*"đã hoàn"* với *"chưa biết"* — đúng thứ §17.6 vừa vá.

### 17.8 ⏳ NỢ (KHÔNG phải tính năng đã có)

| # | Nợ | Ghi chú |
|---|---|---|
| **1** | 🚨 **CHƯA kiểm chứng được TIỀN THẬT RA** | Không có credential sandbox VNPay ⇒ `RefundAsync` mới được kiểm ở **lõi thuần** (chữ ký, tham số, đọc phản hồi) + **nhánh lỗi hạ tầng**. ⚠️ Đọc *"12/12 ca ĐẠT"* **KHÔNG** có nghĩa *"đã hoàn được tiền"* |
| **2** | **Chưa có phiếu RMA** (`ReturnRequest` + 2 trục con, §0) | Luồng trả hàng theo RMA **chưa có code** |
| **3** | **Chưa nối đường GHI giao dịch:** không có app service tạo `PaymentTransaction` | ⇒ giao dịch chỉ vào DB qua **webhook**/ghi thẳng ⇒ **chưa có luồng đặt hàng → thanh toán → hoàn** khép kín |
| **4** | **Chưa có webhook controller** (`POST /api/webhooks/vnpay`) | ⇒ `MarkSucceeded` **chưa** được gọi ở đường thật; `querydr` là **lưới an toàn duy nhất** hiện có |
| **5** | **Chưa nối `SAL-004` ↔ hoàn tiền** | Trả hàng kho (`CustomerReturn`) và hoàn tiền vẫn **tách rời** |
| **6** | **Chưa có bảng dòng hoàn tiền + metric** | `RefundedAmount` là **tổng trên entity** ⇒ không truy vấn *"hoàn lúc nào, vì sao, ai duyệt"*. Cần bảng dòng + ràng buộc tổng **ở DB** (§8.2) |
| **7** | **Chưa có job đối soát `querydr`** | Hàm **đã cài** và **đã kiểm**, nhưng **chưa** có worker chạy định kỳ ⇒ các yêu cầu `ChoXacNhan` **chưa ai xác nhận tự động** |
| **8** | **`Reason`/`CreateBy` đang** là `"eCommerce"` | Chưa truyền người dùng thật xuống cổng (audit phía VNPay) |

### 17.9 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.3 | 16/10/2026 | *(agent, session GĐ1)* | **§17 — LÁT CẮT 2: `RefundAsync` VNPAY + API HOÀN TIỀN (đóng F2)**: `VnPayRequestBuilder` (lõi thuần: ký HMAC-SHA512, tham số `refund`/`querydr`, đọc phản hồi) · `RefundAsync` + `QueryStatusAsync` **CÀI THẬT** (hết `NotImplementedException`) · **`RefundResult`** thay `bool` (**3** trạng thái tách biệt) · `providerTransactionId` (`vnp_TransactionNo`) · **project `Application.Contracts` MỚI** + `PaymentAppService` + **4 endpoint** (swagger thật) · mã `Payment:0005` · **+27 unit test** (955 tổng) · **12/12 ca HTTP thật**. 🚨 **Phép đo bắt được LỖ HỔNG THẬT** (§17.6): phản hồi **không đọc được** bị trả `ChoXacNhan=false` ⇒ client có thể **retry mù** ⇒ **hoàn HAI LẦN**; đã vá + tách neo log `[PAY-KHONG-XAC-DINH]`. Ghi **§17.8** (nợ: **chưa kiểm chứng tiền thật ra**, chưa có RMA, chưa có webhook controller, chưa có job đối soát) |

---

## 20. ✅ **LÁT CẮT 3 — ĐƯỜNG GỌI ĐỐI SOÁT THANH TOÁN HÀNG LOẠT (`querydr`)** (17/10/2026) — *mục 7 của gói bàn giao*

### 20.1 🔑 **Vì sao cần hàm LÔ, không đủ hàm MỘT — và vì sao đây là lỗ hổng thật**

Đã có `PostTruyVanTrangThaiAsync(id)` (§trước): nó gọi cổng `querydr` cho **một** giao dịch, và 🔒 bảo đảm
bất biến **CHỈ TIẾN, KHÔNG LÙI** (không hạ trạng thái khi cổng nói *"chưa biết"*).

🚨 **Nhưng hàm một có một lỗ hổng về VẬN HÀNH:** nó buộc người vận hành **biết trước** giao dịch nào cần kiểm —
📌 mà đó **chính là** thứ họ **KHÔNG** biết (nếu biết thì đã không cần đối soát).
⚠️ Hệ quả: **IPN mất** ⇒ giao dịch kẹt ở `Pending` ⇒ **không ai** phát hiện ⇒ 🔒 **tiền đã vào nhưng hệ thống
không biết**, và **không có lỗi nào**.

### 20.2 ✅ **Hai bất biến của hàm lô**

| # | Bất biến | Vì sao |
|---|---|---|
**1** | **CHỈ xét giao dịch CHƯA ở trạng thái CUỐI** (`Initiated`/`Pending`/`Failed`) | ⚠️ Gọi cổng cho giao dịch `Succeeded`/`Refunded` là **lãng phí quota** — mà quota là tài nguyên **có giới hạn** của cổng |
**2** | 🔑 **GỌI LẠI CHÍNH HÀM MỘT — KHÔNG tự cập nhật DB** | 📌 Hàm một đã bảo đảm **CHỈ TIẾN, KHÔNG LÙI**. ⚠️ Nếu hàm lô tự viết lại việc cập nhật thì bất biến đó có **HAI** chỗ phải đúng — và chỗ thứ hai sẽ **lệch** khi ai đó sửa chỗ thứ nhất |

➕ **Có trần `toiDa`** (`Clamp(1, 100)`): mỗi giao dịch là **một lời gọi HTTP ra ngoài** ⇒ quét vô hạn sẽ **treo**
request và **tiêu quota**. 🔒 Trần là hằng số **hữu hạn cứng**, không nhận số client gửi thẳng.

### 20.3 🚨 **Quyết định thiết kế quan trọng nhất: TÁCH BA CON SỐ, KHÔNG GỘP**

`KetQuaDoiSoatThanhToanDto` trả **`SoDaXet`** · **`SoDoiTrangThai`** · **`SoKhongXacDinh`** · **`SoThuDuoc`** ·
**`MaDaDoi`** — 🔑 **không** gộp thành *"đã đối soát N giao dịch"*.

📌 **VÌ SAO:** nếu chỉ trả một con số thì **ba tình huống rất khác nhau** trông **giống hệt nhau**:
| Tình huống | Ý nghĩa thật |
|---|---|
**đã kiểm, không có gì đổi** | ✅ tốt |
🚨 **cổng CHƯA cấu hình** ⇒ không kiểm được gì | ⚠️ **KHÔNG PHẢI** "tốt" |
**tiền đã vào** mà hệ thống chưa biết | 🔑 **vừa phát hiện và sửa** ⇒ cần người xem log |

🔒 Gộp ba ca đó lại là biến *"KHÔNG KIỂM ĐƯỢC"* thành *"đã kiểm, không sao"* — **đúng loại nói dối mà cả dự án
đang chống**.

### 20.4 🚨 **Một phát hiện về NHÀ CUNG CẤP (không phải lỗi, nhưng phải ghi)**

`VnPayPaymentProvider.QueryStatusAsync` trả **`Pending`** khi `HttpClient` **rỗng** (cổng **chưa cấu hình**) —
nó **KHÔNG ném** (cố ý, để tránh `NullReferenceException` bị nuốt thành *"hoàn tiền thất bại"* chung chung).

🔒 **Hệ quả:** ở tầng HTTP, *"cổng chưa cấu hình"* và *"cổng nói chưa biết"* **giống hệt nhau**.
📌 Đó **không phải** bug — bất biến **CHỈ TIẾN** vẫn được giữ. 🔑 **Nhưng** nó có nghĩa: **không thể** phân biệt
hai ca đó chỉ bằng mã trạng thái ⇒ 📌 vì vậy hàm lô **đếm** `SoKhongXacDinh` và **log `Warning`** khi con số đó
**bằng** `SoDaXet` — neo `[PAY-DOISOAT-KHONG-XAC-DINH]`.

### 20.5 ✅ **KIỂM CHỨNG — 7/7 CA TRÊN DB + HTTP + LOG THẬT**

| Ca | Đo được |
|---|---|
**A1** tiền đề | Gieo **1 giao dịch `Pending`** + **1 giao dịch `Succeeded`** (kiểm bằng `select`) |
**C1** | `POST /api/app/payment/doi-soat-loat` ⇒ **`200`** |
**C2** | 🔒 **`soDaXet = 1`** — giao dịch `Succeeded` **KHÔNG** bị xét (bất biến ①) |
**C3** | 🚨 **`soKhongXacDinh = 1`** — cổng chưa cấu hình ⇒ **KHÔNG** trả *"0 thay đổi = mọi thứ ổn"* |
**C4** | **`soDoiTrangThai = 0`** — **không** bịa ra thay đổi |
**D1** | 🚨 **log CÓ neo `[PAY-DOISOAT-KHONG-XAC-DINH]`** (`Warning`) — **không im lặng** |
**E1** | **DB vẫn `Status = 1`** — trạng thái **không** bị hạ/đổi khi cổng nói *"chưa biết"* (🔑 bất biến **CHỈ TIẾN, KHÔNG LÙI** giữ được **qua cả hàm lô**) |

➕ **Route thật đo được** (`tools\route-check.ps1`): `/api/app/payment/doi-soat-loat` **POST** `toiDa(query)` —
📌 nằm cạnh 4 route cũ, không đè.

### 20.6 🐞 **Ba lỗi của tôi trong lượt này — và một trong đó suýt làm tôi kết luận sai về sản phẩm**

| # | Lỗi | Bài học |
|---|---|---|
🚨 **1** | **Sai CHỮ HOA mật khẩu** (`1q2w3e*` thay vì **`1q2w3E*`**) ⇒ token `401` ⇒ **5/7 ca đỏ** | 🔑 **`401` là lỗi ĐĂNG NHẬP, không phải lỗi sản phẩm.** 📌 Nếu tôi không kiểm *"token có lấy được không"* trước thì đã **kết luận sai** rằng hàm lô hỏng. ✅ **Luật mới: kiểm TOKEN trước khi tin mọi ca đỏ sau nó** |
🚨 **2** | **Sửa mã theo CHỈ SỐ DÒNG** ⇒ **phá cấu trúc tệp** (`CS1519: Invalid token 'if'`) — phải `git checkout` khôi phục | 🔒 **Chỉ số dòng đổi khi tôi thêm/xoá dòng ở trên.** 📌 Dùng `edit` với ngữ cảnh, **không** dùng chỉ số |
**3** | **Suy kiểu từ DTO**: viết `canDoiSoat` là **mảng chuỗi** nhưng `x.Status` (entity) là **ENUM** ⇒ `CS1503`; rồi so `sau == truoc` với hai kiểu khác nhau ⇒ `CS0019` | 🔑 **DTO và ENTITY có thể đặt CÙNG tên trường với KIỂU KHÁC NHAU** (`PaymentTransactionDto.Status` là **chuỗi** — `ChuyenDto` làm `.ToString()` — còn `PaymentTransaction.Status` là **enum**). 📌 **Đọc kiểu TỪ ENTITY, không suy từ DTO** |

### 20.7 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Chưa có JOB ĐỊNH KỲ gọi đối soát lô** | 📌 Hàm lô đã có **đường gọi**, nhưng **chưa ai gọi nó theo lịch** ⇒ đối soát vẫn **phải bấm tay**. 🔑 Cần `AsyncPeriodicBackgroundWorkerBase` (khuôn đã có: `MarketplaceReconciliationWorker` của `SAL-005`) |
**2** | 🚨 **Chưa có UI đối soát lô** | `/DoiSoatThanhToan` hiện chỉ có nút **truy vấn từng giao dịch** |
**3** | 🚨 **`SoKhongXacDinh` KHÔNG phân biệt được "chưa cấu hình" với "cổng chậm"** | ⚠️ Xem §20.4 — 📌 muốn phân biệt thì nhà cung cấp phải trả **lý do**, không chỉ `Pending` |
**4** | **Chưa kiểm luồng THU ĐƯỢC TIỀN thật** (`SoThuDuoc > 0`) | 🔒 Cần **credential sandbox** VNPay ⇒ **nợ chặn** (giống `HoanTienAsync`) |
**5** | **Chưa có metric** cho `SoDoiTrangThai`/`SoKhongXacDinh` | 📌 Hiện chỉ **log**; `eCommerceMetrics` đã có sẵn khuôn |

### 20.8 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.1 | 17/10/2026 | *(agent, session GĐ1)* | **§20 — LÁT CẮT 3: ĐƯỜNG GỌI ĐỐI SOÁT THANH TOÁN HÀNG LOẠT (`querydr`)**: thêm **`IPaymentAppService.PostDoiSoatLoatAsync(toiDa)`** + **`KetQuaDoiSoatThanhToanDto`** (🔑 **tách BA con số `SoDaXet`/`SoDoiTrangThai`/`SoKhongXacDinh` — gộp lại là biến *"KHÔNG KIỂM ĐƯỢC"* thành *"đã kiểm, không sao"*). 🔑 **VÌ SAO CẦN HÀM LÔ:** hàm một buộc người vận hành **biết trước** giao dịch nào cần kiểm — mà đó **chính là** thứ họ **không** biết; ⚠️ **IPN mất** ⇒ giao dịch kẹt `Pending` ⇒ **không ai phát hiện** ⇒ **tiền đã vào mà hệ thống không biết**, **không lỗi nào**. 🔒 **HAI BẤT BIẾN:** ① **chỉ xét giao dịch CHƯA ở trạng thái cuối** (gọi cổng cho `Succeeded`/`Refunded` là **lãng phí quota**); ② **GỌI LẠI CHÍNH HÀM MỘT, không tự cập nhật DB** (nếu không thì bất biến **CHỈ TIẾN, KHÔNG LÙI** có **hai** chỗ phải đúng và chỗ thứ hai sẽ **lệch**). 🚨 **PHÁT HIỆN VỀ NHÀ CUNG CẤP:** `QueryStatusAsync` trả `Pending` khi `HttpClient` **rỗng** và **không ném** (cố ý) ⇒ ở tầng HTTP *"cổng chưa cấu hình"* và *"cổng nói chưa biết"* **giống hệt nhau** ⇒ 📌 hàm lô **đếm** `SoKhongXacDinh` và **log `Warning`** `[PAY-DOISOAT-KHONG-XAC-DINH]` khi nó **bằng** `SoDaXet`. ✅ **7/7 ca DB + HTTP + LOG thật**: `A1` tiền đề · `C1` `200` · `C2` **`soDaXet=1`** (bỏ qua `Succeeded`) · `C3` **`soKhongXacDinh=1`** · `C4` `soDoiTrangThai=0` · `D1` **log có neo** · `E1` **DB không đổi** (bất biến CHỈ TIẾN giữ **qua cả hàm lô**). ➕ route thật: `/api/app/payment/doi-soat-loat` **POST**. 🐞 **Ba lỗi của tôi:** (1) 🚨 **sai CHỮ HOA mật khẩu** (`1q2w3e*` vs **`1q2w3E*`**) ⇒ token `401` ⇒ **5/7 ca đỏ** — 🔑 **`401` là lỗi ĐĂNG NHẬP, không phải lỗi sản phẩm**; nếu không kiểm token trước thì đã **kết luận sai** rằng hàm lô hỏng (**luật mới: kiểm TOKEN trước khi tin mọi ca đỏ sau nó**); (2) 🚨 **sửa mã theo CHỈ SỐ DÒNG** ⇒ **phá cấu trúc tệp** (`CS1519`) — 🔒 chỉ số dòng **đổi** khi thêm/xoá dòng ở trên ⇒ dùng `edit` với **ngữ cảnh**; (3) **suy kiểu từ DTO** — `canDoiSoat` là mảng **chuỗi** nhưng `x.Status` (entity) là **ENUM** ⇒ `CS1503`, rồi `sau == truoc` hai kiểu khác nhau ⇒ `CS0019` — 🔑 **DTO và ENTITY có thể đặt CÙNG tên trường với KIỂU KHÁC NHAU** (`ChuyenDto` làm `.ToString()`), **đọc kiểu TỪ ENTITY**. Ghi **§20.7** (nợ: 🚨 **chưa có JOB ĐỊNH KỲ** gọi đối soát lô ⇒ vẫn phải bấm tay · chưa có UI đối soát lô · 🚨 `SoKhongXacDinh` **không phân biệt** *"chưa cấu hình"* với *"cổng chậm"* · chưa kiểm luồng **THU ĐƯỢC TIỀN** thật (🔒 **cần credential sandbox** — **nợ chặn**) · chưa có **metric**) |

---

## 21. ✅ **LÁT CẮT 4 — JOB ĐỐI SOÁT THANH TOÁN ĐỊNH KỲ** (17/10/2026) — *đóng nợ §20.7 #1*

### 21.1 🔑 **Vấn đề: endpoint đã có, nhưng vẫn phải có NGƯỜI BẤM**

Ở §20 tôi đã thêm `PostDoiSoatLoatAsync` ⇒ **đường gọi** đã có. ⚠️ Nhưng **vẫn phải có người bấm**.
📌 Và đối soát là công việc **ĐỊNH KỲ**, không phải việc ai đó **nhớ ra**.
🚨 Hệ quả nếu chỉ có endpoint: **IPN mất** ⇒ giao dịch kẹt `Pending` ⇒ 🔑 **tiền đã vào mà hệ thống không
biết** — cho tới khi **tình cờ** có người mở trang và bấm. **Không có lỗi nào** để nhắc họ.

### 21.2 🚨 **BÀI HỌC QUYẾT ĐỊNH — HAI LỐI SAI, VÀ CẢ HAI ĐỀU TỆ**

Lớp `PaymentAppService` mang **`[Authorize]` ở cấp class** (quy ước #4 **bắt buộc** cho mọi app service) ⇒
interceptor của ABP kiểm quyền **NGAY CẢ KHI GỌI TRONG TIẾN TRÌNH**, mà worker **KHÔNG có principal**
⇒ **`AbpAuthorizationException`**.
📌 **Lỗi này ĐÃ XẢY RA THẬT** ở `SAL-005`: `MarketplaceReconciliationWorker` gọi `IDeadLetterAppService` ⇒ job
**chết giữa đường**, log chỉ có neo **mở đầu** và **không** có neo kết thúc — 🔒 và tệ hơn: các ca kiểm
*"job không ghi gì"* **vẫn XANH** vì job **chết**, không phải vì job **cố ý** không ghi.

| Lối | Vì sao **sai** |
|---|---|
**Chép luật sang worker** | ⚠️ Luật *"CHỈ TIẾN, KHÔNG LÙI"* có **HAI** định nghĩa ⇒ 🔒 chúng sẽ **lệch** khi ai đó sửa một chỗ |
**Cho worker gọi app service** | 🚨 **`AbpAuthorizationException`** ⇒ job **chết im lặng** |

✅ **LỐI ĐÚNG (lượt này):** đặt luật ở **một hàm THUẦN trong tầng Domain** —
`LuatDoiSoatThanhToan.Quyet(hienTai, tuCong)` — 🔑 **không** `[Authorize]`, **không** DI, **không** I/O
⇒ **cả** app service **và** worker gọi **cùng một** định nghĩa. 📌 **Một định nghĩa, hai chỗ gọi.**
➕ Worker đọc **thẳng** `IRepository<PaymentTransaction, Guid>` + `IPaymentProvider` (cùng khuôn
`MarketplaceReconciliationWorker`).

### 21.3 ✅ **Luật — BỐN NHÁNH, và THỨ TỰ NHÁNH quan trọng**

| # | Nhánh | Quyết định |
|---|---|---|
**①** | Đã ở **trạng thái cuối** (`Succeeded`/`PartiallyRefunded`/`Refunded`) | `KhongDoi` — 🔒 **kể cả khi** cổng nói `Failed`/`Cancelled` |
**②** | Cổng xác nhận `Succeeded` | `GhiDaThuTien` — 🔑 **kể cả khi** đang là `Failed` |
**③** | Cổng xác nhận `Failed`/`Cancelled` | `GhiThatBai` |
**④** | Còn lại (`Pending`/`Initiated`) | `KhongDoi` — ⚠️ **KHÔNG** hạ trạng thái |

🚨 **VÌ SAO NHÁNH ① PHẢI ĐỨNG TRƯỚC:** ghi `Failed` lên một giao dịch **đã hoàn tiền** sẽ **xoá dấu vết dòng
tiền** (`RefundedAmount` vẫn còn nhưng `Status` nói *"chưa từng thu"*) ⇒ **kế toán không đối chiếu được**.

🔑 **VÌ SAO `Failed` KHÔNG phải trạng thái cuối — CỐ Ý:** một giao dịch `Failed` **vẫn được** đối soát lại
(IPN đến muộn, hoặc lần trước cổng trả lỗi tạm thời) ⇒ cần cơ hội **sửa thành `Succeeded`** khi cổng xác nhận
tiền **đã** vào. 📌 **Đó chính là lưới an toàn cho IPN mất.**

🔑 **VÀ `DaKetThuc` PHẢI KHỚP CHÍNH XÁC** danh sách mà `PaymentTransaction.MarkSucceeded`/`MarkFailed` dùng.
⚠️ Nếu lệch thì sinh ca **vô nghĩa**: hàm quyết định nói *"cứ ghi"*, rồi entity **im lặng** `return`
⇒ 📌 chỗ gọi **đếm** là *"đã đổi trạng thái"* trong khi **DB không đổi** ⇒ **báo cáo đối soát SAI**.

### 21.4 ✅ **Job — ba quyết định vận hành**

| Quyết định | Vì sao |
|---|---|
**Nhịp 15 phút** ⚠️ | Đối soát **gọi HTTP ra cổng** cho **từng** giao dịch ⇒ 🔒 **không** được dày như `MarketplaceReconciliationWorker` (10 phút, chỉ **đọc** DB). Nhịp dày hơn **không** làm cảnh báo tốt hơn — 📌 điều quyết định là **con người có đọc log hay không** — mà lại **tiêu quota** của cổng (tài nguyên **có hạn**) |
**Trần 50 giao dịch/lượt** | Mỗi giao dịch là **một lời gọi HTTP**: trần để một tồn đọng lớn **không** làm lượt quét chạy hàng giờ |
🔑 **CŨ NHẤT TRƯỚC** rồi mới cắt trần | Giao dịch kẹt **lâu nhất** là **đáng lo nhất**. ⚠️ Nếu lấy **mới nhất** trước thì một tồn đọng lớn khiến giao dịch cũ **không bao giờ** được xét — 🔒 đó là *"đói"* (starvation) và nó **im lặng**. ➕ Và khi chạm trần, log **NÓI RÕ** đã cắt bớt (`[PAY-JOB-CAT-BOT]`) |

➕ **`isTransactional: true`** — ⚠️ **khác** `MarketplaceReconciliationWorker` (chỉ **đọc**): job này **GHI**
trạng thái ⇒ 🔒 phải nguyên tử, không để nửa lượt quét được ghi.

### 21.5 ✅ **KIỂM CHỨNG — 20 UNIT TEST + JOB CHẠY THẬT**

**`LuatDoiSoatThanhToanTests` (20 ca)** — hàm thuần:
| Nhóm | Bất biến |
|---|---|
`DaKetThuc` đúng cho **3** trạng thái cuối · **không** đúng cho **4** trạng thái chưa cuối | 🔑 **`Failed` KHÔNG phải cuối** — cố ý |
🚨 **Trạng thái cuối ⇒ `KhongDoi` với MỌI câu trả lời của cổng** | Quét **mọi** giá trị enum — bắt được cả nhánh `default` **sai** |
🔑 **`Failed` + cổng nói `Succeeded` ⇒ `GhiDaThuTien`** | **Lưới an toàn IPN mất** |
Cổng nói `Failed`/`Cancelled` ⇒ `GhiThatBai` · cổng nói *"chưa biết"* ⇒ **không lùi** | |
🔒 **Quét LƯỚI BAO PHỦ: mọi cặp `(hiện tại, từ cổng)`** | Bắt hai loại lỗi mà ca cụ thể **không** bắt: ① giá trị enum **mới** rơi vào `default` sai; ② 🔑 **hạ trạng thái** |

**JOB CHẠY THẬT (đo trên Host + log + DB):**
| Neo | Đo được |
|---|---|
`[PAY-JOB-BAT-DAU]` | ✅ job **chạy** (📌 không có neo này thì *"im lặng"* **không phân biệt được** với *"không chạy"*) |
`[PAY-JOB-XONG]` | ✅ job chạy **XONG** — 🔑 phân biệt với *"chạy rồi NÉM"* |
cảnh báo **KHÔNG XÁC ĐỊNH** | ✅ phát hiện **1 giao dịch** nhưng cổng chưa cấu hình ⇒ **NÓI RÕ** *"lượt quét KHÔNG mang lại thông tin"* thay vì *"0 thay đổi = mọi thứ ổn"* |
**DB `Status` vẫn `1`** | ✅ bất biến **CHỈ TIẾN, KHÔNG LÙI** giữ được **qua CẢ JOB** |
➕ tên worker xuất hiện trong danh sách worker đã chạy: **`eCommerce.Application.PaymentHub.PaymentReconciliationWorker`** |

### 21.6 🐞 **Lỗi của tôi — và lần này là BẪY CŨ TÁI DIỄN**

| # | Lỗi | Bài học |
|---|---|---|
🚨 **1** | **Lượt probe đầu: job KHÔNG có neo nào** (3/6 ca đỏ). Tôi tưởng đăng ký hỏng ⇒ **kiểm mã nguồn, kiểm chuỗi trong DLL: đều ĐÚNG**. 🔑 Nguyên nhân thật: **`eCommerce.Application.dll` trong thư mục Host là bản CŨ** (Host đang chạy giữ tệp ⇒ build ghi hụt) | 🚨 **Đây là LẦN THỨ BA** gặp bẫy *"build `exit 0` mà nhị phân không đổi"* (`web-001` §97.6 #2, §98.6 #1, và lượt này). 🔒 **Luật đã có từ §97.6 nhưng tôi vẫn suýt kết luận SAI về SẢN PHẨM** — 📌 vì tôi **kiểm mốc DLL của tệp khác** (`PaymentHub.Application`) mà **không** kiểm tệp mà Host **thực sự nạp** (bản copy trong `bin` của Host). ✅ **Luật siết lại: kiểm mốc của BẢN COPY trong `bin` của tiến trình sẽ chạy — không phải bản trong thư mục dự án** |
**2** | Tôi **grep tên lớp trong DLL bằng `Encoding.Unicode`** và kết luận "DLL không có worker" | ⚠️ File .NET dùng **UTF-8** cho siêu dữ liệu chuỗi. 📌 Kết luận từ **phép đo sai công cụ** — phải thử **cả hai** bảng mã trước khi tin |
**3** | Log console **làm hỏng dấu tiếng Việt** (`b?t d?u`) | 📌 Bài học đã ghi nhiều lần — **chỉ dùng neo ASCII** khi so khớp |

### 21.7 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | **Chưa có metric** cho `SoDoiTrangThai`/`SoKhongXacDinh` | 📌 Hiện chỉ **log**; `eCommerceMetrics` đã có sẵn khuôn (xem `MarketplaceReconciliationWorker` dùng `metric.SetMessagingDlqSize`) |
**2** | 🚨 **Cảnh báo vẫn chỉ là LOG** — chưa có **alert rule** | 🔑 Cùng nợ với `SAL-005` §19.6: *"job phát hiện"* **≠** *"có người biết"* |
**3** | **Chưa kiểm luồng THU ĐƯỢC TIỀN thật** (`SoThuDuoc > 0`) | 🔒 Cần **credential sandbox VNPay** ⇒ **nợ chặn** (giống `HoanTienAsync`) |
**4** | **Ngưỡng/nhịp là hằng số**, chưa thành setting | ⚠️ Muốn đổi nhịp phải **deploy lại** |
**5** | **Chưa có UI** hiển thị kết quả lượt đối soát gần nhất | 📌 Người vận hành phải đọc **log** |
**6** | **Chưa có test tích hợp cho worker** | ⚠️ Lượt này kiểm bằng **probe** (script tay) — 📌 cùng nợ `web-001` §98.7 #1 |

### 21.8 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.2 | 17/10/2026 | *(agent, session GĐ1)* | **§21 — LÁT CẮT 4: JOB ĐỐI SOÁT THANH TOÁN ĐỊNH KỲ** (đóng nợ §20.7 #1): thêm **`LuatDoiSoatThanhToan`** (**hàm THUẦN tầng Domain** — 🔑 **vì sao ở Domain, không ở app service:** `PaymentAppService` mang `[Authorize]` cấp class (quy ước #4) ⇒ interceptor ABP kiểm quyền **ngay cả khi gọi trong tiến trình**, mà worker **không có principal** ⇒ **`AbpAuthorizationException`** — 📌 **lỗi ĐÃ XẢY RA THẬT** ở `SAL-005`; ⚠️ **hai lối sai:** *chép luật sang worker* ⇒ luật có **HAI** định nghĩa và sẽ **lệch**, *cho worker gọi app service* ⇒ **chết im lặng**; ✅ **lối đúng: một định nghĩa, hai chỗ gọi**) + **`PaymentReconciliationWorker`** (nhịp **15 phút** vì mỗi giao dịch là **một lời gọi HTTP ra cổng** — ⚠️ khác `MarketplaceReconciliationWorker` 10 phút chỉ **đọc**; trần **50/lượt**; 🔑 **CŨ NHẤT TRƯỚC** rồi mới cắt trần — nếu lấy **mới nhất** trước thì tồn đọng lớn khiến giao dịch cũ **không bao giờ** được xét ⇒ *"đói"* **im lặng**; ➕ chạm trần thì log **NÓI RÕ**; `isTransactional: true` vì job **GHI**) + đăng ký trong `OnPostApplicationInitializationAsync` + `ProjectReference` → `PaymentHub.Domain` + `PaymentReconciliationWorker` vào **danh sách BẮT BUỘC** của `BackgroundWorkerCoCheTests` (`>= 8`). 🔒 **LUẬT BỐN NHÁNH, THỨ TỰ QUAN TRỌNG:** ① trạng thái **cuối** ⇒ `KhongDoi` (**kể cả** khi cổng nói `Failed` — ghi `Failed` lên giao dịch **đã hoàn tiền** sẽ **xoá dấu vết dòng tiền**, kế toán **không đối chiếu được**); ② cổng nói `Succeeded` ⇒ `GhiDaThuTien` (**kể cả** khi đang `Failed` — 🔑 **lưới an toàn IPN mất**); ③ cổng nói `Failed`/`Cancelled` ⇒ `GhiThatBai`; ④ còn lại ⇒ **KHÔNG LÙI**. 🔑 **`Failed` KHÔNG phải trạng thái cuối — CỐ Ý.** 🔑 **`DaKetThuc` PHẢI KHỚP** danh sách của `MarkSucceeded`/`MarkFailed` — ⚠️ lệch thì hàm quyết định nói *"cứ ghi"*, entity **im lặng** `return`, chỗ gọi **đếm** là *"đã đổi"* mà **DB không đổi** ⇒ **báo cáo SAI**. ✅ **20 unit test** (gồm 🔒 **quét LƯỚI BAO PHỦ mọi cặp trạng thái** — bắt giá trị enum **mới** rơi vào `default` sai **và** bắt **hạ trạng thái**) + **JOB CHẠY THẬT**: `[PAY-JOB-BAT-DAU]` → cảnh báo **KHÔNG XÁC ĐỊNH** → `[PAY-JOB-XONG]`, và **DB `Status` vẫn `1`** (bất biến CHỈ TIẾN giữ **qua cả job**). 🐞 **Ba lỗi:** (1) 🚨 **BẪY CŨ TÁI DIỄN — LẦN THỨ BA**: lượt probe đầu job **không có neo nào** (3/6 đỏ); tôi tưởng **đăng ký hỏng** nhưng mã nguồn **và** DLL đều **đúng** — nguyên nhân thật là **`eCommerce.Application.dll` trong thư mục Host là bản CŨ** (Host đang chạy giữ tệp ⇒ build ghi hụt). 🔒 **Luật §97.6 đã có mà tôi vẫn suýt kết luận SAI về SẢN PHẨM** vì tôi kiểm mốc **tệp khác** (`PaymentHub.Application`) chứ **không** kiểm **bản copy trong `bin` của tiến trình sẽ chạy** ⇒ ✅ **siết luật: kiểm mốc của CHÍNH bản copy đó**; (2) tôi grep tên lớp trong DLL bằng **`Encoding.Unicode`** rồi kết luận *"DLL không có worker"* — ⚠️ .NET dùng **UTF-8** cho siêu dữ liệu chuỗi ⇒ 📌 **kết luận từ phép đo sai công cụ**; (3) log console **làm hỏng dấu tiếng Việt** ⇒ chỉ dùng **neo ASCII**. Ghi **§21.7** (nợ: chưa có **metric** · 🚨 cảnh báo vẫn **chỉ là LOG**, chưa có **alert rule** — *"job phát hiện"* **≠** *"có người biết"* · chưa kiểm luồng **THU ĐƯỢC TIỀN** thật (🔒 **cần credential sandbox** — **nợ chặn**) · nhịp/ngưỡng là **hằng số** chưa thành setting · chưa có **UI** kết quả lượt gần nhất · chưa có **test tích hợp cho worker**) |

---

## 22. ✅ **LÁT CẮT 5 — METRIC CHO ĐỐI SOÁT THANH TOÁN** (17/10/2026) — *đóng nợ §21.7 #1*

### 22.1 🔑 **Vì sao cần metric khi ĐÃ có log — và câu trả lời không phải "cho đẹp"**

Ở §21 job **đã** phát hiện và **đã** log ca *"cổng không xác nhận được"* (`[PAY-JOB-KHONG-XAC-DINH]`).
⚠️ Nhưng 📌 **`"job phát hiện"` KHÔNG PHẢI `"có người biết"`** — log nằm trong **tệp**, và **không ai**
mở tệp log của một job **không báo lỗi**.
🔒 Metric mới **vẽ được biểu đồ** và **gắn được cảnh báo** ⇒ đó là khác biệt giữa *"có ghi lại"* và *"có người biết"*.

### 22.2 ✅ **Hai metric, và vì sao là HAI (không gộp)**

| Metric | Loại | Trả lời câu hỏi |
|---|---|---|
`payment_recon_changed_total` (nhãn `result` = `succeeded`/`failed`) | **Counter** | *"đã **phát hiện và sửa** bao nhiêu ca"* |
`payment_recon_unresolved_total` | **Gauge** | *"còn bao nhiêu ca **chưa ngã ngũ**"* |

🔑 **VÌ SAO PHẢI LÀ HAI:** hai câu hỏi **khác nhau**; gộp lại thì *"KHÔNG KIỂM ĐƯỢC"* và *"đã kiểm và sửa"*
trông **giống hệt nhau** — đúng loại nói dối mà dự án đang chống.

➕ **Và nhãn `result` phải TÁCH `succeeded` khỏi `failed`:** 🔑 *"phát hiện **TIỀN ĐÃ VÀO**"* (IPN mất —
**đáng lo**) **khác hẳn** *"phát hiện giao dịch hỏng"* (bình thường). 📌 Gộp hai nhãn là mất khả năng phân biệt.

🚨 **VÀ ĐỌC GAUGE CHO ĐÚNG:** giá trị **BẰNG** số giao dịch cần đối soát nghĩa là lượt quét **KHÔNG mang lại
thông tin nào** ⇒ 🔑 **cấu hình sai hoặc cổng chết**, **KHÔNG PHẢI** *"hệ thống khoẻ"*.
📌 Đó là lý do nó là **gauge** (trạng thái hiện tại) chứ **không** phải counter: counter **tăng đều** trông như
*"hoạt động bình thường"*.

### 22.3 ✅ **Nơi đặt hàm phát metric — ba quyết định, mỗi cái có lý do**

**① VÌ SAO HÀM DÙNG CHUNG (không chép hai chỗ):** hàm được gọi từ **cả** `PaymentAppService`
(`PaymentHub.Application`) **và** `PaymentReconciliationWorker` (`eCommerce.Application`).
⚠️ Chép hai bản ⇒ chúng **lệch** khi ai đó sửa một chỗ — 🔒 và lệch ở **metric** thì **ÂM THẦM**:
biểu đồ vẫn vẽ, chỉ **sai số**, và **không có lỗi nào**.

**② VÌ SAO Ở TẦNG DOMAIN:** `eCommerce.Application` **KHÔNG** tham chiếu `PaymentHub.Application`
(và **không nên** — đó là tham chiếu **ngược tầng**). 🔑 Còn `PaymentHub.Domain` thì **cả hai** đều thấy.
📌 ➕ Nên phải thêm `ProjectReference` → `eCommerce.Kernel` cho `PaymentHub.Domain`.

**③ VÌ SAO KHÔNG ĐẶT TRONG `LuatDoiSoatThanhToan`:** lớp đó là **hàm THUẦN** — không I/O, không side effect.
🔒 Nhét metric vào sẽ **phá** đúng tính chất làm cho nó **test được** và **gọi được từ mọi nơi**.
✅ Tách thành `MetricDoiSoatThanhToan` giữ được **cả hai**.

### 22.4 🚨 **HAI LỖI THẬT TRONG BẢNG ĐĂNG KÝ METRIC — phát hiện khi làm lát cắt này**

| # | Lỗi | Hậu quả thật |
|---|---|---|
🚨 **1** | `InventoryReconMismatchSkus` **có** hằng số nhưng **THIẾU** trong `eCommerceMetricNames.All` | 🔒 Chú thích của `All` (*"nguồn sự thật duy nhất"*) **SAI**, và công cụ/kiểm toán đọc bảng đó **không biết** metric tồn tại |
🚨 **2** | **`SetInventoryReconMismatchSkus` ghi vào biến NHƯNG CHƯA BAO GIỜ CÓ GAUGE đọc nó** | 🚨 Giá trị ghi vào **MẤT**; metric `inventory_recon_mismatch_skus` **KHÔNG BAO GIỜ PHÁT**. 🔑 Và đây là loại hỏng **TỆ NHẤT**: job đối soát kho **vẫn chạy**, **vẫn ghi**, **không lỗi nào** — chỉ là **không ai** nhận được con số. 📌 Một gauge *"0 lệch"* trên biểu đồ khi ấy là **LỜI NÓI DỐI**: `0` vì **chưa ai ĐO**, không phải vì **không có lệch** — đúng cái mà `InventoryReconciliationWorker` nói nó sinh ra để chống |

🔑 **VÌ SAO LỌT:** test cũ chỉ kiểm **MỘT CHIỀU** (*"mọi tên trong `All` đều hợp lệ"*).
📌 Một hằng số **bị bỏ sót** không bao giờ lộ ra — vì chiều **ngược** (*"mọi hằng số phải có trong `All"`*)
**không ai kiểm**.

✅ **Đã sửa cả hai:** thêm hằng số vào `All`, thêm `CreateObservableGauge` cho `inventory_recon_mismatch_skus`,
và thêm ca kiểm **chiều ngược** `MOI_hang_so_metric_PHAI_co_trong_All__chieu_NGUOC` (dùng **phản chiếu** để
liệt kê mọi hằng số `string` của lớp tên).
🚨 **Và ca đó BẮT ĐƯỢC lỗi #2 ngay lập tức:** vừa thêm hằng số vào `All` thì
`TC06_phat_ra_DUNG_..._metric_da_dang_ky` **ĐỎ** ⇒ 🔑 lưới an toàn cũ **có** tác dụng, chỉ là trước đó
**không ai** đưa hằng số vào `All` nên **cả hai** chiều đều không được kiểm.

### 22.5 ✅ **Bỏ con số cứng `Assert.Equal(12, …)` — vì nó là RÀO CẢN, không phải lưới**

🔑 **VÌ SAO:** nó biến **mỗi** lần thêm metric **hợp lệ** thành một ca **ĐỎ** ⇒ 📌 người sửa sẽ **đổi số**
mà **không** suy nghĩ gì. 🔒 Một con số cứng chỉ có giá trị **một lần** (lúc viết), sau đó nó **cản** công việc
đúng mà **không** bắt được lỗi nào.
✅ Thay bằng **bất biến thật**: **không trùng** · **không rỗng** · **đối chiếu CHIỀU NGƯỢC**.
📌 Tên ca `TC06_phat_ra_DUNG_12_metric_da_dang_ky` cũng đã bỏ số `12`.

### 22.6 ✅ **KIỂM CHỨNG**

**7 unit test mới (`MetricDoiSoatThanhToanTests`):**
| Ca | Bất biến |
|---|---|
🚨 **`QuyetDinh_KHONG_DOI__KHONG_phat_counter`** | **Ca quan trọng nhất.** ⚠️ Phát counter cho `KhongDoi` ⇒ biểu đồ tăng đều dù **không có gì đổi** ⇒ trông như *"hoạt động bình thường"* |
`QuyetDinh_CO_DOI__phat_counter_DUNG_nhan` (×2) | 🔑 Nhãn `result` **tách** `succeeded`/`failed` |
**`MOI_quyet_dinh__deu_xu_ly_duoc`** | 🔒 Quét **mọi** giá trị enum — bắt giá trị **mới** rơi vào `default` |
**`Moi_nhan_phat_ra__deu_nam_trong_danh_sach_CHO_PHEP`** | ⚠️ Nhãn ngoài `Allowed` vi phạm `XC-005` BR-009 |
**`Gauge_KHONG_KIEM_DUOC__phat_DUNG_gia_tri`** | Kiểm **dây dẫn** gauge |
**`Metrics_NULL__khong_nem`** | ⚠️ Nếu ném thì job nền **NỔ lúc khởi động** ⇒ **không bao giờ chạy** |

**➕ Chuỗi lưới an toàn metric (`MetricsTests`):** sửa `Bang_dang_ky_co_du_12_ten` → `Bang_dang_ky_KHONG_trung_ten_va_KHONG_rong`,
➕ **thêm ca CHIỀU NGƯỢC mới**, ➕ đổi tên `TC06_..._12_metric` → `TC06_phat_ra_DUNG_bang_metric_da_dang_ky`.

**➕ JOB CHẠY THẬT với mã metric mới:** `[PAY-JOB-BAT-DAU]` → cảnh báo **KHÔNG XÁC ĐỊNH** → `[PAY-JOB-XONG]`,
**DB `Status` vẫn `1`**.

🚨 **VÀ ĐÃ TIÊM LẠI ĐÚNG LỖI** (bài học `CAT-003` §25.3 / `web-001` §98.5): bỏ `PaymentReconChangedTotal`
khỏi `All` ⇒ ✅ **3 ca ĐỎ**, gồm ca **chiều ngược** mới. ✅ Khôi phục ⇒ **1155 unit test xanh** (+7).

### 22.7 🐞 **Lỗi của tôi trong lượt này**

| # | Lỗi | Bài học |
|---|---|---|
**1** | 🚨 **BẪY CŨ LẦN THỨ TƯ:** khôi phục mã xong, test **vẫn 3 ca đỏ** ⇒ tôi suýt kết luận *"khôi phục không sạch"*. 🔑 Sự thật: **binary cũ** — phải `--no-incremental` mới hết | 📌 **§97.6 đã ghi luật, §98.6/§21.6 đã ghi lại — và nó VẪN cắn.** 🔒 Đến lúc **đưa việc kiểm mốc DLL vào một script dùng chung** thay vì dựa vào trí nhớ (📌 xem §22.8 #3) |
**2** | Tôi viết **overload `Quyet(_, hienTai, tuCong) => throw new NotSupportedException()`** — rác thuần tuý, phải xoá | 🔒 Mã **ném vô điều kiện** lọt vào commit là **bẫy cho người sau** |
**3** | **Sửa mã theo CHỈ SỐ DÒNG** ⇒ xoá nhầm dòng phân cách `// ── CHUYỂN ĐỔI ──` | ⚠️ **Lần thứ hai** trong hai lượt (§20.6 #2). 🔒 Chỉ số dòng **đổi** khi thêm/xoá dòng ở trên ⇒ **luôn dùng `edit` với ngữ cảnh** |
**4** | Tôi **chú thích sai kiểu** (`// ENUM` trong khi là **chuỗi**) ⇒ mất một vòng sửa | 🔑 Lại là bài học §20.6 #3: **DTO và ENTITY cùng tên trường, KHÁC kiểu** |

### 22.8 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Cảnh báo VẪN CHƯA có alert rule** | 📌 Nay đã có **số** để gắn cảnh báo, nhưng **chưa ai** gắn. 🔑 `"có metric"` **≠** `"có cảnh báo"` — đúng khoảng cách mà §22.1 nói |
**2** | **Chưa có tầng XUẤT metric** (OpenTelemetry → Prometheus) | ⚠️ `Meter` chỉ **phát**; không có collector thì **không ai đọc**. 📌 Chú thích `eCommerceMetrics` nói việc này *"có thể thêm sau mà không phải sửa nơi phát"* — ✅ đúng, nhưng **chưa làm** |
**3** | 🚨 **Việc kiểm mốc DLL vẫn là QUY TẮC TRONG ĐẦU, không phải script** | 🔑 Đã cắn **bốn lần** (`§97.6`, `§98.6`, `§21.6`, **§22.7**). 📌 Nên có `tools\build-va-kiem-moc.ps1` làm việc đó **một lần cho tất cả** |
**4** | **Chưa có test tích hợp cho worker** | ⚠️ Vẫn kiểm bằng **probe** (script tay) — cùng nợ `web-001` §98.7 #1 |
**5** | **Chưa kiểm luồng THU ĐƯỢC TIỀN thật** (`result="succeeded"` trên dữ liệu thật) | 🔒 Cần **credential sandbox VNPay** ⇒ **nợ chặn** |

### 22.9 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.3 | 17/10/2026 | *(agent, session GĐ1)* | **§22 — LÁT CẮT 5: METRIC CHO ĐỐI SOÁT THANH TOÁN** (đóng nợ §21.7 #1): thêm **`payment_recon_changed_total`** (counter, nhãn `result`=`succeeded`/`failed`) + **`payment_recon_unresolved_total`** (gauge) + **`MetricDoiSoatThanhToan`** (🔑 **hàm phát metric DÙNG CHUNG** ở **tầng Domain** — ⚠️ *chép hai chỗ* ⇒ hai bản **lệch** khi ai đó sửa một chỗ, và 🔒 lệch ở **metric** thì **ÂM THẦM**: biểu đồ vẫn vẽ, chỉ **sai số**; ⚠️ *đặt ở `PaymentHub.Application`* ⇒ `eCommerce.Application` **không** thấy nó (tham chiếu **ngược tầng**); 🔒 *đặt trong `LuatDoiSoatThanhToan`* ⇒ **phá** tính **thuần** của luật — tách ra giữ được **cả hai**) + `ProjectReference` → `eCommerce.Kernel` cho `PaymentHub.Domain` + gọi từ **cả** app service **và** job. 🔑 **HAI metric vì HAI câu hỏi khác nhau:** counter = *"đã phát hiện và sửa bao nhiêu"*, gauge = *"còn bao nhiêu ca chưa ngã ngũ"*; 📌 gộp lại thì *"KHÔNG KIỂM ĐƯỢC"* và *"đã kiểm và sửa"* trông **giống hệt nhau**. 🚨 **PHÁT HIỆN HAI LỖI THẬT trong bảng đăng ký metric:** (①) `InventoryReconMismatchSkus` **có** hằng số nhưng **thiếu** trong `All` ⇒ chú thích *"nguồn sự thật duy nhất"* **SAI**; (②) **`SetInventoryReconMismatchSkus` ghi vào biến NHƯNG CHƯA BAO GIỜ CÓ GAUGE đọc nó** ⇒ 🚨 giá trị **MẤT**, metric **không bao giờ phát** — 🔑 và đây là loại hỏng **TỆ NHẤT**: job đối soát kho **vẫn chạy**, **vẫn ghi**, **không lỗi nào**, chỉ là **không ai** nhận được con số ⇒ một gauge *"0 lệch"* khi ấy là **LỜI NÓI DỐI** (`0` vì **chưa ai ĐO**). 🔑 **Vì sao lọt:** test cũ chỉ kiểm **MỘT CHIỀU** — ✅ nay thêm ca **chiều NGƯỢC** dùng **phản chiếu** (🚨 và nó **BẮT ĐƯỢC lỗi #2 ngay lập tức**). ✅ **Bỏ `Assert.Equal(12, …)`** — 🔑 con số cứng chỉ có giá trị **một lần** rồi thành **RÀO CẢN**: mỗi metric **hợp lệ** mới làm nó **ĐỎ** ⇒ người sửa **đổi số** mà **không suy nghĩ**; thay bằng bất biến thật (**không trùng** · **không rỗng** · **đối chiếu chiều ngược**). ✅ **7 unit test mới** + sửa bộ test metric **⇒ 1155 unit** (+7) · **38 integration** · mermaid **197/0**; ➕ **job chạy THẬT** với mã mới (`[PAY-JOB-BAT-DAU]` → cảnh báo → `[PAY-JOB-XONG]`, **DB không đổi**). 🚨 **ĐÃ TIÊM LẠI ĐÚNG LỖI:** bỏ `PaymentReconChangedTotal` khỏi `All` ⇒ **3 ca ĐỎ** (gồm ca **chiều ngược** mới). 🐞 **Bốn lỗi của tôi:** (1) 🚨 **BẪY CŨ LẦN THỨ TƯ** — khôi phục mã xong test **vẫn đỏ**, tôi suýt kết luận *"khôi phục không sạch"* nhưng sự thật là **binary cũ** ⇒ 🔒 **§97.6/§98.6/§21.6 đã ghi luật mà nó VẪN cắn** ⇒ 📌 phải đưa việc kiểm mốc DLL vào **script dùng chung**, không dựa vào trí nhớ; (2) viết **overload ném vô điều kiện** (`=> throw new NotSupportedException()`) — **rác**, 🔒 lọt vào commit là **bẫy cho người sau**; (3) **sửa mã theo CHỈ SỐ DÒNG** ⇒ xoá nhầm dòng phân cách — ⚠️ **lần thứ hai** trong hai lượt; (4) **chú thích sai kiểu** (`// ENUM` trong khi là **chuỗi**) ⇒ mất một vòng sửa. Ghi **§22.8** (nợ: 🚨 **cảnh báo vẫn CHƯA có alert rule** — *"có metric"* **≠** *"có cảnh báo"* · **chưa có tầng XUẤT metric** (OpenTelemetry → Prometheus) ⇒ `Meter` chỉ **phát**, không collector thì **không ai đọc** · 🚨 **việc kiểm mốc DLL vẫn là QUY TẮC TRONG ĐẦU** — đã cắn **bốn lần** ⇒ nên có `tools\build-va-kiem-moc.ps1` · chưa có **test tích hợp cho worker** · chưa kiểm luồng **THU ĐƯỢC TIỀN** thật (🔒 **cần credential sandbox** — **nợ chặn**)) |

---

## 23. ✅ **LÁT CẮT 6 — MỘT LỆNH CHẠY TẤT CẢ PHÉP KIỂM** (17/10/2026) — *đóng nợ §22.8 #3*

### 23.1 🔑 **Vấn đề: năm bước chạy TAY, và bước nào cũng có bẫy riêng**

Trước lát cắt này, **mỗi vòng làm việc** phải chạy **năm bước bằng tay**. ⚠️ Ba bẫy đã cắn **nhiều lần**:

| Bẫy | Hậu quả |
|---|---|
🚨 **`dotnet build … \| Select-String`** | 🔒 **CHE MẤT exit code** — `$LASTEXITCODE` khi đó là của `Select-String` (**luôn 0**) ⇒ *"build 0 lỗi"* có thể **SAI** |
🚨 **`build exit 0` mà binary KHÔNG ĐỔI** | Test **ĐỎ vì LÝ DO SAI** ⇒ **kết luận sai về SẢN PHẨM** (**BỐN LẦN**: §97.6 · §98.6 · §21.6 · §22.7) |
⚠️ **Quên một bước** | 📌 *"tất cả xanh"* nhưng thực ra **chưa chạy** bước đó — và **không ai** biết |

### 23.2 ✅ **`tools\kiem-tat-ca.ps1` — một lệnh, năm bước, exit code THẬT**

**Năm bước:** ① dọn tiến trình + chờ cổng `5000`/`5100` **TRỐNG** → ② build **+ kiểm mốc nhi phân** →
③ unit test → ④ integration test → ⑤ mermaid.

🔒 **Hai quy tắc mà chính script THI HÀNH (không phải lời khuyên):**
1. **Không bao giờ ống dẫn output của lệnh mà ta cần exit code** — mỗi lệnh ghi ra **tệp tạm** rồi đọc
   tệp đó (hàm `ChayLenh` dùng `*>` chứ **không** dùng `|`);
2. 🚨 **Build xong PHẢI kiểm mốc nhi phân** — `exit 1` ⇒ **bản build KHÔNG VÀO** ⇒ 🔒 **DỪNG NGAY**,
   **không** chạy test.

➕ **Bước ① cũng là một cổng:** nó dừng tiến trình eCommerce cũ và **chờ cổng trống** — 📌 vì một tiến trình
đang chạy **giữ tệp** là **nguyên nhân gốc** của cả **bốn lần** trả giá ở §23.1.

➕ **Bước E2E (`-DayDu`) BÁO LỖI thay vì im lặng bỏ qua** — 🔑 một bước *"im lặng bỏ qua"* nguy hiểm hơn một
bước **báo lỗi**: 📌 nó khiến người ta tin rằng **đã** kiểm.

### 23.3 ✅ **KIỂM CHỨNG — và tôi đã TIÊM LỖI để chắc các cổng BẮT**

| Ca | Kết quả đo |
|---|---|
**Chạy đầy đủ** | ✅ **`exit 0` · 56.7s** — build (68 tệp, mọi mốc đều đổi) · **1155 unit** · **38 integration** · mermaid **197/0** |
🚨 **Tiêm LỖI BUILD** (thêm mã sai) | ✅ **`exit 1`**, in **dòng lỗi có tệp + số dòng**, 🔒 **KHÔNG chạy unit test** |
🚨 **Cổng "binary không đổi"** | ✅ **`exit 1`** kèm *"🚨 2 TEP **KHONG DOI** sau build ⇒ BAN BUILD KHONG VAO"* + hướng dẫn sửa |
**Bước E2E** (`-DayDu`) | ✅ **`exit 1`** kèm *"Chua co script E2E … 🔒 NỢ ĐÃ GHI"* — 🔑 **báo rõ** thay vì bỏ qua im lặng |

### 23.4 🚨 **TÔI ĐÃ VIẾT NGƯỢC ĐIỀU KIỆN CỦA CỔNG — và đó là bài học lớn nhất của lượt này**

**Triệu chứng đo được:** cổng báo *"🚨 2 TEP **KHONG DOI** ⇒ BAN BUILD KHONG VAO"* **ngay cả khi mọi tệp
ĐỀU ĐỔI** — tức cổng **LUÔN ĐỎ**.

**Nguyên nhân:** bản đầu tôi đặt tên `$khongDoi` cho nhánh **SO KHỚP** (`-eq`) rồi **BÁO ĐỘNG** trên nhánh đó.
📌 Nghĩa là tên biến nói *"không đổi"* nhưng nhánh lại chạy khi **mốc khớp = tệp KHÔNG đổi** — và tôi đã
**gán kết quả vào nhầm biến**, rồi báo động trên **chính** nhánh đó.

🚨 **VÌ SAO ĐÂY LÀ LỖI NGHIÊM TRỌNG, KHÔNG PHẢI CHUYỆN ĐẶT TÊN:** một cổng **luôn đỏ** thì 🔒
**người ta học cách bỏ qua nó** ⇒ 📌 nó **vô dụng đúng lúc cần nhất**. Và cổng này sinh ra để chống **bốn
lần trả giá** — hỏng nó nghĩa là **quay lại** đúng cái bẫy đó.

🔑 **Cách chữa KHÔNG chỉ là đảo `if`:** tôi đặt lại tên theo **ĐIỀU KIỆN ĐANG KIỂM** (*"tệp có **ĐỔI**
không?"* — `$coDoi`) thay vì theo **kết quả** (*"không đổi"*) ⇒ như vậy `if ($coDoi)` đọc lên là
**hiển nhiên đúng**, 🔒 **không còn chỗ cho việc đảo nhầm**.

📌 **BÀI HỌC CHUNG (áp dụng cho mọi mã trong dự án):** điều kiện **PHỦ ĐỊNH** (`$khongDoi`, `$khongLoi`,
`$chuaXong`) là nơi **dễ đảo nhầm nhất** — vì cả *"đúng"* lẫn *"sai"* đều đọc ra **có lý**.
🔒 **Dùng tên KHẲNG ĐỊNH.**

### 23.5 🐞 **Bốn lỗi của tôi trong lượt này — và một trong đó là "đo bằng công cụ sai"**

| # | Lỗi | Bài học |
|---|---|---|
🚨 **1** | **Viết ngược điều kiện của cổng** (xem §23.4) | 🔒 Điều kiện **phủ định** dễ đảo nhầm ⇒ **dùng tên khẳng định** |
🚨 **2** | **Đo bằng công cụ sai:** tôi grep tên lớp trong DLL bằng **`Encoding.Unicode`** rồi kết luận *"DLL không có worker"* | ⚠️ .NET dùng **UTF-8** cho siêu dữ liệu chuỗi ⇒ 📌 **kết luận từ phép đo sai công cụ** (đã vấp ở §21.6 #2) |
**3** | **`ConvertFrom-Json` TỰ ĐỔI KIỂU:** nó chuyển chuỗi ISO-8601 thành **`[datetime]`**, và `[datetime] -eq [string]` trả **False** trong khi `[datetime] -eq [datetime]` trả **True** | 🔑 **Phép so sánh phụ thuộc KIỂU, không phụ thuộc GIÁ TRỊ** ⇒ 🔒 **không đáng tin**. ✅ Chữa: lưu **số tick UTC** (số nguyên) ⇒ **không có chuyển đổi ngầm nào chen vào giữa**. 📌 Bài học chung: `ConvertFrom-Json` **không** trả *"dữ liệu thô"* — nó **suy kiểu** |
**4** | **`Write-Error` của PowerShell ép `exit 1`** ⇒ hai nguyên nhân **KHÁC NHAU** (*"binary không đổi"* và *"phép kiểm vô nghĩa"*) có **cùng** mã thoát | 🔒 Hai nguyên nhân khác nhau **phải** có hai mã khác nhau — nếu không thì người đọc log **không phân biệt được** và sẽ đi **sửa sai chỗ**. ✅ Chữa: `Write-Output` + `exit 2` |

➕ **Và một điều đáng ghi về PHÉP ĐO:** trong lượt này tôi **nhiều lần** đọc `$LASTEXITCODE` **sau một ống
dẫn** (`… | Select-Object`) ⇒ nhận **giá trị cũ** ⇒ suýt kết luận *"script sai"* trong khi script **đúng**.
📌 Đúng bài học mà chính script này được viết ra để thi hành.
➕ ➕ **Và một lần `bin\` RỖNG** (0 tệp `.dll`) làm cổng báo *"không thấy tệp nào"* — 🔑 phép kiểm **đúng**;
📌 cái **sai** là tôi suy luận *"cổng hỏng"* trước khi **kiểm điều kiện tiên quyết**.

### 23.6 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Chưa có CI** (không `.github`, không `azure-pipelines`, không `Jenkinsfile`) | 📌 Nay **đã có nền**: khi thêm CI thì **chỉ cần gọi** `tools\kiem-tat-ca.ps1` |
**2** | 🚨 **Probe E2E vẫn là SCRIPT TAY** | 🔒 `-DayDu` **báo lỗi** thay vì bỏ qua (tốt), nhưng **chưa có** script trong `_tam-kiem` ⇒ `web-001` §98.7 #1 **vẫn mở** |
**3** | **Thời gian chạy ~57s** | ⚠️ `--no-incremental` là **có chủ ý** (chống bẫy binary không đổi) ⇒ **chậm hơn** nhưng **đúng hơn**. 📌 Có `-BoQuaIntegration` cho vòng lặp nhanh |
**4** | **Integration test cần Docker** | 📌 Nếu Docker không chạy, bước ④ đỏ vì **MÔI TRƯỜNG** — script **nói rõ** điều đó thay vì để người đọc tưởng **mã nguồn** hỏng |
**5** | **Chưa kiểm DB sau khi chạy** | 📌 Các vòng trước tôi kiểm `AbpSettings`/`PayTransactions`… **bằng tay** — 🔑 nên thành **bước ⑥** |

### 23.7 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.4 | 17/10/2026 | *(agent, session GĐ1)* | **§23 — LÁT CẮT 6: MỘT LỆNH CHẠY TẤT CẢ PHÉP KIỂM** (đóng nợ §22.8 #3): thêm **`tools\kiem-tat-ca.ps1`** — **một lệnh, năm bước, exit code THẬT**: ① **dọn tiến trình + chờ cổng `5000`/`5100` TRỐNG** (📌 đây là **nguyên nhân gốc** của cả **bốn lần** trả giá) · ② **build + KIỂM MỐC nhi phân** · ③ unit test · ④ integration test · ⑤ mermaid. 🔒 **Hai quy tắc mà chính script THI HÀNH:** **① KHÔNG BAO GIỜ ống dẫn output của lệnh mà ta cần exit code** (mỗi lệnh ghi ra **tệp tạm** rồi đọc — hàm `ChayLenh` dùng `*>` **không** dùng `|`) — 📌 vì `dotnet build … \| Select-String` 🔒 **CHE MẤT exit code**; **② build xong PHẢI kiểm mốc** ⇒ 🚨 `exit 1` ⇒ **DỪNG NGAY, KHÔNG chạy test** (test trên binary cũ đỏ vì **LÝ DO SAI** ⇒ **kết luận sai về SẢN PHẨM**). ➕ **Bước E2E (`-DayDu`) BÁO LỖI thay vì im lặng bỏ qua** — 🔑 *"im lặng bỏ qua"* nguy hiểm hơn *"báo lỗi"*: 📌 nó khiến người ta tin rằng **đã** kiểm. ✅ **KIỂM CHỨNG + ĐÃ TIÊM LỖI:** chạy đầy đủ **`exit 0` · 56.7s · 68 tệp mọi mốc đều đổi · 1155 unit · 38 integration · mermaid 197/0**; 🚨 **tiêm LỖI BUILD** ⇒ **`exit 1`** + in **dòng lỗi có tệp/số dòng** + 🔒 **KHÔNG chạy unit test**; 🚨 **cổng binary-không-đổi** ⇒ **`exit 1`** + hướng dẫn sửa. 🚨🚨 **VÀ TÔI ĐÃ VIẾT NGƯỢC ĐIỀU KIỆN CỦA CỔNG — bài học lớn nhất của lượt:** cổng báo *"2 TEP KHONG DOI ⇒ BAN BUILD KHONG VAO"* **ngay cả khi mọi tệp ĐỀU ĐỔI** ⇒ 🔒 **cổng LUÔN ĐỎ**, và 📌 **một cổng luôn đỏ thì người ta học cách BỎ QUA nó** ⇒ nó **vô dụng đúng lúc cần nhất** (mà nó sinh ra để chống **bốn lần** trả giá!). 🔑 **Cách chữa KHÔNG chỉ là đảo `if`:** đặt tên theo **ĐIỀU KIỆN ĐANG KIỂM** (`$coDoi` = *"tệp có ĐỔI không?"*) thay vì theo **KẾT QUẢ** (`$khongDoi`) ⇒ `if ($coDoi)` đọc lên **hiển nhiên đúng** ⇒ 🔒 **không còn chỗ cho việc đảo nhầm**. 📌 **BÀI HỌC CHUNG:** điều kiện **PHỦ ĐỊNH** (`$khongDoi`/`$khongLoi`/`$chuaXong`) là nơi **dễ đảo nhầm nhất** vì cả *"đúng"* lẫn *"sai"* đều đọc ra **có lý** ⇒ 🔒 **dùng tên KHẲNG ĐỊNH**. 🐞 **Bốn lỗi:** (1) 🚨 **viết ngược điều kiện cổng**; (2) 🚨 **đo bằng công cụ sai** — grep tên lớp trong DLL bằng **`Encoding.Unicode`** rồi kết luận *"DLL không có worker"* (⚠️ .NET dùng **UTF-8**) — 📌 **lần thứ hai** (§21.6 #2); (3) **`ConvertFrom-Json` TỰ ĐỔI KIỂU** — nó chuyển ISO-8601 thành **`[datetime]`** và `[datetime] -eq [string]` trả **False** còn `[datetime] -eq [datetime]` trả **True** ⇒ 🔑 **phép so sánh phụ thuộc KIỂU, không phụ thuộc GIÁ TRỊ** ⇒ 🔒 **không đáng tin**; ✅ chữa bằng **số tick UTC** (số nguyên) ⇒ **không có chuyển đổi ngầm nào chen vào** (📌 `ConvertFrom-Json` **không** trả *"dữ liệu thô"* — nó **suy kiểu**); (4) **`Write-Error` ép `exit 1`** ⇒ hai nguyên nhân **KHÁC NHAU** (*"binary không đổi"* vs *"phép kiểm vô nghĩa"*) có **cùng** mã ⇒ 🔒 người đọc log **không phân biệt được** và sẽ **sửa sai chỗ**; ✅ chữa: `Write-Output` + `exit 2`. ➕ **Hai điều về PHÉP ĐO:** tôi **nhiều lần** đọc `$LASTEXITCODE` **sau một ống dẫn** ⇒ nhận **giá trị CŨ** ⇒ suýt kết luận *"script sai"* khi script **đúng** (📌 đúng bài học mà script này thi hành); và một lần **`bin\` RỖNG** (0 `.dll`) làm cổng báo *"không thấy tệp nào"* — 🔑 phép kiểm **đúng**, 📌 cái sai là tôi suy luận *"cổng hỏng"* trước khi **kiểm điều kiện tiên quyết**. Ghi **§23.6** (nợ: 🚨 **CHƯA CÓ CI** — không `.github`/`azure-pipelines`/`Jenkinsfile`; 📌 nay **đã có nền**, thêm CI thì **chỉ cần gọi** script này · 🚨 **probe E2E vẫn là SCRIPT TAY** ⇒ `web-001` §98.7 #1 **vẫn mở** · ~57s vì `--no-incremental` **có chủ ý** (chống bẫy) · integration test **cần Docker** — script **nói rõ** để không ai tưởng **mã nguồn** hỏng · **chưa kiểm DB sau khi chạy** (nên thành **bước ⑥**)) |

---

## 24. ✅ **LÁT CẮT 7 — BƯỚC ⑥: CỔNG BẤT BIẾN DB** (17/10/2026) — *đóng nợ §23.6 #5*

### 24.1 🔑 **Vấn đề: bước dễ quên nhất, và là bước DUY NHẤT chạm TRẠNG THÁI THẬT**

Mỗi vòng làm việc tôi vẫn kiểm DB **bằng tay** (5–6 câu `psql`) trước khi commit. ⚠️ Và đó là bước **dễ
quên nhất** — 📌 quên nó thì *"tất cả xanh"* nhưng **dữ liệu thử nghiệm còn nằm trong DB**, và lần sau một
phép đo sẽ **đọc phải chúng** rồi **kết luận sai**.

➕ **Và nó KHÁC HẲN năm bước kia:** mermaid kiểm **tài liệu**, test kiểm **mã**, còn bước này kiểm
**cái đang nằm trong database**. 🔒 Không bước nào khác trong `kiem-tat-ca.ps1` chạm vào **trạng thái thật**.

### 24.2 🚨🚨 **RANH GIỚI BẤT BIẾN — BÀI HỌC QUAN TRỌNG NHẤT CỦA LƯỢT NÀY**

Khi khảo sát DB, tôi thấy **`ReconRuns` = 55 dòng**. 📌 Phản xạ đầu tiên là *"rác, phải xoá"* — ⚠️ **SAI**:
`ReconRuns` là **nhật ký lượt quét đối soát**, do `InventoryReconciliationWorker` ghi **một dòng mỗi nhịp**
⇒ 🔑 **con số TĂNG DẦN là ĐÚNG**.

| Nhóm | Bảng | Kỳ vọng |
|---|---|---|
**① PHẢI RỖNG** (dấu vết thử nghiệm) | `AbpSettings` · `CusCustomers` · `CusGroups` · `CatProductMedia` · `CatProductChannelVisibilities` · `MsgDeadLetters` · `SalMarketplaceOrderIntakes` · `InvChannelLimits` · `PayTransactions` · `ReconRunMismatches` | **0 dòng** |
**② GIỮ LỊCH SỬ** (🚨 **KHÔNG** được coi là rác) | **`ReconRuns`** | 🔑 **tăng dần là ĐÚNG** |

🔒 **Vì sao nhóm ② phải được ghi rõ:** đặt một phép kiểm *"phải rỗng"* lên nó sẽ **ĐỎ** sau vài giờ chạy job,
rồi người ta sẽ **vô hiệu hoá phép kiểm** — hoặc **tệ hơn**: **xoá dữ liệu thật** để cho nó xanh.
🔑 Xoá `ReconRuns` là **xoá bằng chứng kiểm toán**.

🔑 **BÀI HỌC CHUNG (áp dụng cho mọi phép kiểm "phải rỗng" sau này):** một phép kiểm *"bảng phải rỗng"* chỉ
đúng với bảng **không có ý nghĩa nghiệp vụ**. ⚠️ Áp nó lên bảng **có lịch sử** là **tự tạo ra một cổng luôn
đỏ** — 📌 và **cổng luôn đỏ thì người ta học cách bỏ qua nó** (đúng bài học **§23.4** của chính tôi).

### 24.3 ✅ **Năm nhóm bất biến của `tools\kiem-db.ps1`**

| Nhóm | Kiểm gì |
|---|---|
**①** | Bảng phải rỗng — ⚠️ đếm **CẢ** bản ghi **XOÁ MỀM** (`IsDeleted`). 📌 Một dòng xoá mềm **không** hiện trong truy vấn thường nhưng **vẫn chiếm** unique index `NULLS NOT DISTINCT` ⇒ lần gieo sau **thất bại vì lý do khó hiểu** |
**②** | `ADMIN.ShouldChangePasswordOnNextLogin = true`. 🚨 Probe **tắt** cờ này để đăng nhập ⇒ 🔒 quên bật lại = commit một **admin không bị buộc đổi mật khẩu** |
**③** | Số unique index `NULLS NOT DISTINCT` — 🔑 đọc **từ chính test** (`F1_du_48…`), **KHÔNG** viết cứng. ⚠️ Một con số cứng trong script sẽ **lệch** với con số trong test ⇒ **hai nguồn sự thật** |
**④** | **9 quyền bắt buộc** phải còn (gồm `eCommerce.Pricing`, `eCommerce.Operations`, `eCommerce.ChannelLimits`…) — 🔑 **cơ sở** cho `WEB-001` (menu theo quyền): 📌 thiếu **một** quyền thì **cả một nhóm menu biến mất**, và nó biến mất **im lặng** |
**⑤** | Dấu vết thử nghiệm: **MỌI** tiền tố probe (`K9`, `k9`, `K97`) — 🔑 phép kiểm **MẠNH NHẤT** vì bắt rác ở **mọi** bảng có cột mã, không chỉ 10 bảng ở nhóm ① |

🔒 **Mã thoát tách hai nguyên nhân** (bài học §23.5 #4): **0** = mọi bất biến đạt · **1** = có bất biến
**hỏng** · **2** = ⚠️ **phép kiểm VÔ NGHĨA** (không kết nối được PostgreSQL, hoặc đọc được **0 quyền**)
⇒ **KHÔNG** được coi là *"DB sạch"*.

### 24.4 ✅ **KIỂM CHỨNG — ĐÃ TIÊM LỖI Ở CẢ BA NHÓM**

| Tiêm | Kết quả đo |
|---|---|
Dòng **XOÁ MỀM** trong `InvChannelLimits` | ✅ **ĐỎ** — `TONG=1 · conSong=0 · xoaMem=1` ⇒ 🔑 **một phép đếm thường sẽ BỎ SÓT ca này** |
`ShouldChangePasswordOnNextLogin = false` | ✅ **ĐỎ** + nhắc rõ *"Probe TẮT cờ này để đăng nhập"* |
Dòng `K97TIEM1` trong `PayTransactions` | ✅ **HAI** bất biến đỏ (nhóm ① **và** nhóm ⑤) — 🔑 đúng: một dòng rác vi phạm **hai** luật độc lập |
➕ **Tiêm rác rồi chạy `kiem-tat-ca.ps1`** | ✅ **`exit 1`** — 🚨 **cả lượt bị chặn**, không chỉ script con |

**➕ Chạy trên DB sạch:** ✅ **20/20 bất biến ĐẠT** · **`exit 0`** · **6 bước, 62–64s**.

### 24.5 🐞 **Ba lỗi của tôi trong lượt này**

| # | Lỗi | Bài học |
|---|---|---|
**1** | **Đoán tên cột** (`MsgDeadLetters.EventName`) ⇒ **lỗi SQL** | 🚨 Tên thật là **`TenSuKien`**. 🔒 **Đây là lần thứ BA** của cùng một lỗi (`CAT-003` §16.6 #2 · `REC-001` #14 · lượt này) ⇒ 📌 luôn tra `information_schema.columns` **trước** khi viết SQL |
**2** | **Đọc số `NND` từ test bằng cách lọc theo từ khoá `NND`** ⇒ **không khớp** (dòng số nằm cách xa dòng tên ca) ⇒ script **im lặng** chuyển sang chế độ *"chỉ in số, không kết luận"* | 🚨 **Đây là loại hỏng TỆ NHẤT:** ⚠️ phép kiểm **tự yếu đi mà không ai biết**. 🔑 Và nó **nguy hiểm hơn một ca ĐỎ**, vì một ca đỏ **buộc** người ta xem. ✅ Chữa: đọc số từ **dòng `Assert.Equal`** trong **cùng ca kiểm**, và **in rõ** `thucTe=48 · tuTest=48` |
**3** | **`-Db` trùng alias của `-Debug`** ⇒ PowerShell từ chối chạy cả script | 📌 `-Debug` có alias `db`; ✅ đổi thành **`-TenDb`**. 🔑 Bài học: **tên tham số cũng có thể trùng** — không chỉ tên biến |

➕ **Và một quan sát về chính phép đo:** tôi **nhiều lần** viết `@(Select-String … | Measure-Object).Count`
rồi nhận **1** dù có nhiều kết quả ⇒ 📌 lại là **bài học về ống dẫn** (`sal-006` §23.5, lần thứ **hai**).
🔒 Kiểm bằng `$h.Count` sau khi **gán vào biến** thì luôn đúng.

### 24.6 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Chưa có CI** | 📌 Nay `kiem-tat-ca.ps1` (6 bước) là **nền**: thêm CI thì **chỉ cần gọi nó** |
**2** | 🚨 **Probe E2E vẫn là SCRIPT TAY** | 🔒 bước này **báo lỗi** thay vì bỏ qua, nhưng `web-001` §98.7 #1 **vẫn mở** |
**3** | **Danh sách "phải rỗng" phải cập nhật tay** khi thêm bảng có dấu vết thử nghiệm | ⚠️ 📌 Nhóm ⑤ (tiền tố probe) bắt được phần lớn, nhưng **không** bắt bảng **không có cột mã** — 🔑 nợ thật |
**4** | **Chưa kiểm `AbpPermissionGrants` có dòng lạ** | 📌 Hiện chỉ kiểm **thiếu**, **không** kiểm **thừa** |
**5** | **Chưa kiểm số dòng `ReconRuns` có TĂNG** | 🔑 Có thể kiểm: chạy `kiem-db` hai lần và xác nhận con số **không giảm**. 📌 Nhưng cần cẩn thận: nó **phải** tăng chỉ khi job chạy ⇒ 🔒 kiểm *"không giảm"* là bất biến **đúng**, kiểm *"phải tăng"* là **sai** |

### 24.7 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.5 | 17/10/2026 | *(agent, session GĐ1)* | **§24 — LÁT CẮT 7: BƯỚC ⑥ CỔNG BẤT BIẾN DB** (đóng nợ §23.6 #5): thêm **`tools\kiem-db.ps1`** + tích hợp thành **bước ⑥** của `kiem-tat-ca.ps1`. 🔑 **VÌ SAO CẦN:** đây là bước **dễ quên nhất** (tôi vẫn làm **bằng tay** mỗi vòng) — ⚠️ quên nó thì *"tất cả xanh"* nhưng **dữ liệu thử nghiệm còn trong DB** ⇒ lần sau một phép đo **đọc phải chúng** rồi **kết luận sai**; ➕ và nó là bước **DUY NHẤT** chạm **TRẠNG THÁI THẬT** (mermaid kiểm **tài liệu**, test kiểm **mã**). 🚨🚨 **RANH GIỚI BẤT BIẾN — BÀI HỌC LỚN NHẤT:** khảo sát thấy **`ReconRuns` = 55 dòng** và phản xạ đầu là *"rác, phải xoá"* — ⚠️ **SAI**: đó là **nhật ký lượt quét** do `InventoryReconciliationWorker` ghi **mỗi nhịp** ⇒ 🔑 **tăng dần là ĐÚNG**. 📌 Đặt phép kiểm *"phải rỗng"* lên nó sẽ **ĐỎ** sau vài giờ, rồi người ta **vô hiệu hoá phép kiểm** — hoặc **tệ hơn**: **xoá dữ liệu thật** để nó xanh (🔒 **xoá bằng chứng kiểm toán**). 🔑 **BÀI HỌC CHUNG:** phép kiểm *"bảng phải rỗng"* chỉ đúng với bảng **không có ý nghĩa nghiệp vụ**; áp lên bảng **có lịch sử** là **tự tạo cổng luôn đỏ** — và **cổng luôn đỏ thì người ta học cách bỏ qua** (đúng bài học **§23.4**!). ✅ **NĂM NHÓM:** ① **10 bảng phải rỗng** — ⚠️ đếm **CẢ bản ghi XOÁ MỀM** (📌 dòng xoá mềm **không** hiện trong truy vấn thường nhưng **vẫn chiếm** unique index `NULLS NOT DISTINCT` ⇒ lần gieo sau that bai **vì lý do khó hiểu**); ② **`ADMIN.ShouldChangePasswordOnNextLogin = true`** (🚨 probe tắt cờ này để đăng nhập ⇒ quên bật lại = commit một **admin không bị buộc đổi mật khẩu**); ③ số `NULLS NOT DISTINCT` — 🔑 đọc **TỪ CHÍNH TEST** (`F1_du_48…`), **không** viết cứng (⚠️ con số cứng sẽ **lệch** với test ⇒ **hai nguồn sự thật**); ④ **9 quyền bắt buộc** phải còn (🔑 cơ sở cho `WEB-001`: thiếu một quyền thì **cả một nhóm menu biến mất**, và biến mất **im lặng**); ⑤ 🔑 **MỌI tiền tố probe** (`K9`/`k9`/`K97`) — phép kiểm **MẠNH NHẤT** vì bắt rác ở **mọi** bảng có cột mã. 🔒 **Mã thoát tách hai nguyên nhân** (bài học §23.5 #4): **0** đạt · **1** hỏng · **2** ⚠️ **VÔ NGHĨA** (không kết nối được PostgreSQL, hoặc đọc được **0 quyền**) ⇒ **KHÔNG** coi là *"DB sạch"*. ✅ **ĐÃ TIÊM LỖI Ở CẢ BA NHÓM:** dòng **XOÁ MỀM** ⇒ **ĐỎ** (`TONG=1 · conSong=0 · xoaMem=1` — 🔑 một phép **đếm thường sẽ BỎ SÓT** ca này); `ShouldChangePasswordOnNextLogin=false` ⇒ **ĐỎ**; dòng `K97TIEM1` ⇒ **HAI** bất biến đỏ (nhóm ① **và** ⑤ — 🔑 đúng: một dòng rác vi phạm **hai** luật độc lập); ➕ **tiêm rác rồi chạy `kiem-tat-ca.ps1`** ⇒ **`exit 1`** — 🚨 **cả lượt bị chặn**, không chỉ script con. ✅ Trên DB sạch: **20/20 ĐẠT · `exit 0` · 6 bước 62–64s**. 🐞 **BA LỖI:** (1) 🚨 **đoán tên cột** (`MsgDeadLetters.EventName`) ⇒ **lỗi SQL**; tên thật là **`TenSuKien`** — 🔒 **lần thứ BA** của cùng lỗi (`CAT-003` §16.6 #2 · `REC-001` #14 · lượt này) ⇒ 📌 luôn tra `information_schema.columns` **trước** khi viết SQL; (2) 🚨 **đọc số `NND` từ test bằng lọc theo từ khoá `NND`** ⇒ **không khớp** (dòng số nằm cách xa dòng tên ca) ⇒ script **im lặng** chuyển sang chế độ *"chỉ in số, không kết luận"* — ⚠️ **đây là loại hỏng TỆ NHẤT: phép kiểm tự yếu đi mà không ai biết**, và nó **nguy hiểm hơn một ca ĐỎ** vì ca đỏ **buộc** người ta xem; ✅ chữa: đọc từ **dòng `Assert.Equal`** trong **cùng ca kiểm** + in rõ `thucTe=48 · tuTest=48`; (3) **`-Db` trùng alias của `-Debug`** ⇒ PowerShell **từ chối chạy cả script**; ✅ đổi thành **`-TenDb`** — 🔑 **tên tham số cũng có thể trùng**, không chỉ tên biến. ➕ **Và một quan sát về phép đo:** tôi nhiều lần viết `@(Select-String … \| Measure-Object).Count` rồi nhận **1** dù có nhiều kết quả ⇒ 📌 lại là **bài học về ống dẫn** (§23.5, lần thứ **hai**). Ghi **§24.6** (nợ: 🚨 **chưa có CI** — nay 6 bước là **nền** · 🚨 **probe E2E vẫn là SCRIPT TAY** ⇒ `web-001` §98.7 #1 **vẫn mở** · **danh sách "phải rỗng" phải cập nhật TAY** khi thêm bảng (⚠️ nhóm ⑤ không bắt được bảng **không có cột mã** — 🔑 nợ thật) · chưa kiểm `AbpPermissionGrants` có dòng **THỪA** · chưa kiểm `ReconRuns` **không giảm** (🔑 *"không giảm"* là bất biến **đúng**, *"phải tăng"* là **sai**)) |

---

## 25. ✅ **LÁT CẮT 8 — NHÓM ⑥: TỰ DÒ DẤU VẾT PROBE** (17/10/2026) — *đóng nợ §24.6 #3*

### 25.1 🔑 **Vấn đề: danh sách VIẾT TAY sẽ lệch, và lệch thì IM LẶNG**

Nhóm ⑤ ở §24 quét một **danh sách viết tay** (7 cặp bảng/cột). ⚠️ Danh sách đó **lệch** khi schema đổi:
🔑 bảng **mới** thêm sẽ **không** được quét, 📌 và **không ai biết** — phép kiểm vẫn **XANH**.

📌 **Cùng một họ nợ** như con số `48` viết cứng (đã sửa ở nhóm ③) và danh sách *"phải rỗng"* (nhóm ①):
🔒 **danh sách thủ công sẽ lệch, và lệch thì IM LẶNG.** — đúng họ hỏng mà cả dự án đang chống.

### 25.2 ✅ **Cách sửa — TỰ DÒ thay vì LIỆT KÊ**

🔑 **Dấu hiệu chung tìm được:** mọi dòng probe đều được gieo bằng một **GUID trong khối dành riêng**
`e0000000-0000-0000-0000-0000000000XX` ⇒ 📌 đó là dấu hiệu **KHÔNG phụ thuộc tên bảng/cột**.
✅ Nên: **đọc metadata** để lấy **MỌI** cột khoá chính kiểu `uuid`, rồi ghép **MỘT** câu `UNION ALL`
⇒ 📌 **một** lần đi-vòng qua DB thay vì 80 lần.

➕ **Và in ra số chỗ đã quét** (`daQuet=81 cho`) — 🔑 một phép kiểm mà **không nói nó quét bao nhiêu** thì
không ai biết nó có **thật sự chạy** hay không.

### 25.3 🔒 **Vì sao quét CỘT KHOÁ CHÍNH (không phải mọi cột `uuid`)**

| Lý do | Giải thích |
|---|---|
**Rẻ** | Mọi bảng có PK `uuid` ⇒ một lần quét **index** |
**Đúng** | Dòng probe **luôn** được gieo bằng `Id` **tường minh** (xem mọi probe PowerShell) ⇒ PK là dấu hiệu **đúng** |
**Không nhiễu** | Quét **mọi** cột `uuid` (FK, `CreatorId`, `TenantId`…) sẽ bắt cả dòng **thật** trỏ tới dòng probe ⇒ ⚠️ nhiễu và chậm |

⚠️ **Đánh đổi đã biết:** một dòng probe gieo **không** có `Id` tường minh (để DB sinh) sẽ **không** bị bắt bởi
nhóm này — 📌 nhưng nhóm ⑤ (tiền tố mã) vẫn bắt nó **nếu** bảng đó có cột mã.

### 25.4 ✅ **KIỂM CHỨNG — VÀ ĐÃ KIỂM GIÁ TRỊ THẬT CỦA NÓ**

| Ca | Kết quả đo |
|---|---|
🚨 Tiêm dòng probe GUID vào **`AbpAuditLogs`** — bảng **KHÔNG có** trong danh sách viết tay | ✅ **BẮT** — *"🚨 AbpAuditLogs.Id = 1 dong ⇒ RAC TU PROBE (phat hien TU DONG, khong co trong danh sach viet tay)"* ⇒ 🔑 **đúng thứ mà danh sách viết tay SẼ BỎ SÓT** |
🚨 Tiêm *"metadata trả về 0 dòng"* (sửa câu metadata thành `and 1 = 0`) | ✅ **BẮT** — *"🚨 Phep do metadata tra ve 0 cot ⇒ PHEP KIEM VO NGHIA"* ⇒ 🔒 *"0 tìm thấy"* **KHÔNG** bị coi là *"sạch"* |
➕ DB sạch | ✅ *"Khong bang nao con dong mang GUID probe (da quet **81** cho)"* · **21/21 bất biến ĐẠT** · `exit 0` · **6 bước 62.5s** |

### 25.5 🐞 **Lỗi của tôi — và lần này là bài học quan trọng nhất về CÁCH KẾT LUẬN**

🚨 **Lần chạy đầu của ca tiêm BÁO `exit 0` (KHÔNG bắt).** 📌 Phản xạ **suýt** là *"cơ chế tự dò không hoạt
động"*. ⚠️ **Nhưng tôi đã ĐO trạng thái thật trước khi kết luận** — và sự thật là:

> **Dòng tiêm KHÔNG HỀ TỒN TẠI trong DB** (`so dong = 0`).

🔑 **Nguyên nhân:** tôi viết `INSERT` với **thoát nháy** (`''...''`) **bên trong một chuỗi có nháy** ⇒ câu SQL
bị **sai cú pháp**, `psql` báo lỗi, và ⚠️ **tôi đã bỏ qua output của `INSERT`**.
📌 Tức: **"cổng không bắt"** thực ra là **"tôi không hề tiêm"**.

✅ **Chữa:** dùng **here-string** (`@' … '@`) cho SQL — 🔑 **không thoát nháy nào cả**.

🔒 **BÀI HỌC (áp dụng cho MỌI lần tiêm lỗi từ nay):**
1. **Sau khi tiêm, PHẢI KHUẲNG ĐỊNH dòng đã vào** bằng một `SELECT` **độc lập** — 📌 nếu không thì
   *"cổng không bắt"* và *"tiêm không thành"* **trông GIỐNG HỆT NHAU**;
2. **Và phải KIỂM exit code / output của chính lệnh tiêm** — ⚠️ tôi đã bỏ qua nó.

📌 **Đây cùng một họ với bài học ở `web-001` §97:** *"một ca đỏ có thể đỏ vì TẦNG KHÁC từ chối trước"* —
🔑 và ở đây là mặt **ngược lại**: *"một ca XANH có thể xanh vì **PHÉP TIÊM không xảy ra**"*.

### 25.6 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Chưa có CI** | 📌 Nay **6 bước** là nền: thêm CI thì **chỉ cần gọi** `kiem-tat-ca.ps1` |
**2** | 🚨 **Probe E2E vẫn là SCRIPT TAY** | 🔒 `-DayDu` **báo lỗi** thay vì bỏ qua, nhưng `web-001` §98.7 #1 **vẫn mở** |
**3** | **Danh sách "phải rỗng" (nhóm ①) VẪN viết tay** | 🔑 Nhóm ⑥ **không** thay thế được nó: 📌 nhóm ⑥ bắt dòng **do probe gieo**, còn nhóm ① bắt bảng **lẽ ra phải trống** kể cả khi dòng đó do **đường khác** tạo ra. 🔒 Hai phép kiểm **bổ sung**, không thay thế |
**4** | **Chưa kiểm `AbpPermissionGrants` có dòng THỪA** | 📌 Hiện chỉ kiểm **thiếu** |
**5** | **Chưa kiểm `ReconRuns` không GIẢM** | 🔑 *"không giảm"* là bất biến **đúng**; *"phải tăng"* là **SAI** |
**6** | 🚨 **Chính tôi vẫn viết SQL tiêm bằng cách thoát nháy** | 📌 §25.5 — 🔑 nên có **ghi chú trong `README-probe.md`**: *"dùng here-string cho SQL"* |

### 25.7 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.6 | 17/10/2026 | *(agent, session GĐ1)* | **§25 — LÁT CẮT 8: NHÓM ⑥ TỰ DÒ DẤU VẾT PROBE** (đóng nợ §24.6 #3): thay **danh sách viết tay** (7 cặp bảng/cột) bằng **TỰ DÒ**. 🔑 **VẤN ĐỀ:** danh sách viết tay **lệch** khi schema đổi — bảng **mới** thêm **không** được quét và 📌 **không ai biết** (phép kiểm vẫn **XANH**); 📌 **cùng một họ nợ** như con số `48` viết cứng (đã sửa ở nhóm ③) và danh sách *"phải rỗng"* (nhóm ①) ⇒ 🔒 **danh sách thủ công sẽ lệch, và lệch thì IM LẶNG**. ✅ **CÁCH SỬA:** 🔑 **dấu hiệu chung** — mọi dòng probe đều dùng **GUID trong khối dành riêng** `e0000000-0000-0000-0000-0000000000XX` ⇒ **KHÔNG phụ thuộc tên bảng/cột**; đọc **metadata** lấy **MỌI** cột khoá chính kiểu `uuid` (`information_schema` + `table_constraints` + `key_column_usage`) rồi ghép **MỘT** câu `UNION ALL` ⇒ 📌 **một** lần đi-vòng qua DB thay vì 80 lần; ➕ **in số chỗ đã quét** (`daQuet=81 cho`) — 🔑 phép kiểm **không nói nó quét bao nhiêu** thì không ai biết nó có **thật sự chạy**. 🔒 **VÌ SAO QUÉT CỘT KHOÁ CHÍNH** (không phải mọi cột `uuid`): **rẻ** (một lần quét index) · **đúng** (dòng probe **luôn** gieo bằng `Id` **tường minh**) · **không nhiễu** (quét mọi cột `uuid` sẽ bắt cả dòng **thật** trỏ tới dòng probe); ⚠️ **đánh đổi:** dòng probe gieo **không** có `Id` tường minh sẽ **không** bị bắt ở đây — 📌 nhưng nhóm ⑤ vẫn bắt **nếu** bảng có cột mã. ✅ **KIỂM CHỨNG GIÁ TRỊ THẬT:** tiêm dòng probe GUID vào **`AbpAuditLogs`** — bảng **KHÔNG có** trong danh sách viết tay ⇒ ✅ **BẮT** (*"phat hien TU DONG, khong co trong danh sach viet tay"*) ⇒ 🔑 **đúng thứ danh sách viết tay SẼ BỎ SÓT**; tiêm *"metadata trả 0 dòng"* ⇒ ✅ **BẮT** (*"PHEP KIEM VO NGHIA"*) ⇒ 🔒 *"0 tìm thấy"* **KHÔNG** bị coi là *"sạch"*; DB sạch ⇒ **21/21 ĐẠT · `exit 0` · 6 bước 62.5s**. 🐞 **LỖI CỦA TÔI — VÀ LÀ BÀI HỌC QUAN TRỌNG NHẤT VỀ CÁCH KẾT LUẬN:** lần chạy đầu của ca tiêm báo **`exit 0`** (không bắt) ⇒ 📌 phản xạ **suýt** là *"cơ chế tự dò không hoạt động"*; ⚠️ **nhưng tôi đã ĐO trạng thái thật trước khi kết luận** và sự thật là **dòng tiêm KHÔNG HỀ TỒN TẠI** (`so dong = 0`) — 🔑 nguyên nhân: tôi viết `INSERT` với **thoát nháy** (`''...''`) **bên trong một chuỗi có nháy** ⇒ **sai cú pháp SQL**, `psql` báo lỗi, và ⚠️ **tôi đã bỏ qua output của `INSERT`** ⇒ *"cổng không bắt"* thực ra là *"tôi không hề tiêm"*; ✅ chữa: dùng **here-string** (`@' … '@`) — **không thoát nháy nào**. 🔒 **BÀI HỌC (cho MỌI lần tiêm lỗi từ nay):** ① sau khi tiêm **PHẢI KHUẲNG ĐỊNH** dòng đã vào bằng một `SELECT` **độc lập** (📌 nếu không thì *"cổng không bắt"* và *"tiêm không thành"* **trông GIỐNG HỆT NHAU**); ② **phải kiểm exit code/output của chính lệnh tiêm**. 📌 **Cùng họ với `web-001` §97** (*"một ca đỏ có thể đỏ vì TẦNG KHÁC từ chối trước"*) — 🔑 và đây là mặt **ngược lại**: *"một ca XANH có thể xanh vì **PHÉP TIÊM không xảy ra**"*. Ghi **§25.6** (nợ: 🚨 **chưa có CI** · 🚨 **probe E2E vẫn SCRIPT TAY** · **danh sách "phải rỗng" VẪN viết tay** — 🔑 nhóm ⑥ **không thay thế** được: nhóm ⑥ bắt dòng **do probe gieo**, nhóm ① bắt bảng **lẽ ra phải trống** kể cả khi dòng do **đường khác** tạo (🔒 hai phép kiểm **bổ sung**) · chưa kiểm quyền **THỪA** · chưa kiểm `ReconRuns` **không giảm** · 🚨 **chính tôi vẫn viết SQL tiêm bằng thoát nháy** ⇒ nên có ghi chú trong `README-probe.md`) |

---

## 26. ✅ **LÁT CẮT 9 — TEST CHO CHÍNH CÁC CỔNG KIỂM CHỨNG** (17/10/2026)

### 26.1 🔑 **Vì sao: HAI lỗi thật, và CẢ HAI tìm ra nhờ MAY MẮN**

| Lỗi | Chuyện gì xảy ra | Phát hiện nhờ |
|---|---|---|
🚨 **§23.4** | `kiem-moc-build.ps1` bị **VIẾT NGƯỢC ĐIỀU KIỆN** ⇒ 🔒 **cổng LUÔN ĐỎ** | ⚠️ Tôi **tình cờ** chạy nó trên một bản build **vừa xong** |
🚨 **§25.5** | Phép **tiêm lỗi KHÔNG hề xảy ra** (sai cú pháp SQL) ⇒ cổng báo **XANH** | ⚠️ Tôi **tình cờ** đo lại trạng thái thật |

🔒 **Và một cổng LUÔN ĐỎ thì người ta học cách BỎ QUA nó** ⇒ hỏng nó nghĩa là **quay lại** đúng cái bẫy mà nó
sinh ra để chống. 📌 Dựa vào **may mắn** để phát hiện lỗi trong **cổng chống lỗi** là **không chấp nhận được**.

### 26.2 ✅ **`tools\test-cong-kiem.ps1` — 12 ca, hai nhóm**

🔒 **HAI QUY TẮC THIẾT KẾ:**
1. **KHÔNG THÊM PHỤ THUỘC.** Máy này chỉ có **Pester 3.4.0** (API **khác** Pester 5) ⇒ viết theo Pester 5
   sẽ **không chạy**; và cả toolchain trong `tools\` là **script thuần + exit code**. ✅ Nên file này cũng
   thế: `Describe`/`It` **tự viết**. 🔑 Thêm một framework ở đây là đổi **công cụ**, không thêm **giá trị**;
2. **MỌI CA PHẢI TỰ DỌN DẸP.** ⚠️ Các ca "tiêm" tạo **dữ liệu thật**; nếu một ca **ném giữa đường** mà
   không dọn thì lần chạy sau **hỏng vì dữ liệu ca trước còn lại** ⇒ 🔑 một test **tự làm hỏng chính nó**.
   ✅ `try/finally` cho **mọi** ca có side effect, ➕ **ca K** kiểm DB **sạch lại** (🔒 ca này **bảo vệ
   chính bộ test**).

**Nhóm `kiem-moc-build.ps1` (7 ca)** — 📌 không chạm DB:
| Ca | Bất biến |
|---|---|
🚨 **A** | `-GhiNho` → **BUILD** → `-Kiem` ⇒ mốc **ĐỔI** ⇒ **`exit 0`** ⇒ 🛡️ chống **cổng luôn đỏ** |
🚨 **A2** | `-GhiNho` → **KHÔNG** build → `-Kiem` ⇒ mốc **không đổi** ⇒ **`exit 1`** ⇒ 🛡️ chiều **đối xứng** (chống **cổng luôn xanh**) |
**B** | Mốc **cũ** ⇒ tệp đổi ⇒ `exit 0`, không báo động |
**C** | Mốc **rỗng** ⇒ `exit 2` — ⚠️ **KHÔNG** coi là *"ĐÃ VÀO"* |
🚨 **D** | Mốc **sai định dạng** (object đơn) ⇒ `exit 2` — 🔑 khóa đúng bẫy *"`foreach` duyệt **thuộc tính** ⇒ bảng tra cứu **rỗng** ⇒ mọi tệp thành **MỚI** ⇒ cổng **XANH** dù binary không đổi"* |
**E** | **Chưa có** mốc ⇒ `exit 2` |
**F** | **Lọc rỗng** ⇒ `exit 2` — 🛡️ *"không tìm thấy tệp nào"* **KHÔNG** là *"mọi tệp đều đổi"* |

**Nhóm `kiem-db.ps1` (5 ca)** — ⚠️ cần Docker + PostgreSQL:
| Ca | Bất biến |
|---|---|
**G** | DB sạch ⇒ `exit 0` |
🚨 **H** | Dòng **XOÁ MỀM** trong bảng *"phải rỗng"* ⇒ `exit 1` — 🔑 **đáng giá nhất**: phép **đếm thường BỎ SÓT** |
**I** | Cờ bảo mật admin `= false` ⇒ `exit 1` |
🚨 **J** | Probe GUID trong **`AbpAuditLogs`** (ngoài danh sách viết tay) ⇒ **nhóm ⑥ TỰ DÒ bắt** |
**K** | Sau **mọi** ca tiêm ⇒ DB **sạch lại** ⇒ `exit 0` |

➕ 🔒 **Mọi câu SQL là HERE-STRING** ⇒ **không có phép thoát nháy nào** (bài học §25.5).
➕ 🚨 **Mỗi ca tiêm phải KHUẲNG ĐỊNH dòng đã vào** bằng `SELECT` **độc lập**.

### 26.3 ✅ **Tích hợp thành BƯỚC ⑦ — và phạm vi chạy có chủ ý**

🔑 **Nhóm nhanh LUÔN chạy** (chỉ chạm tệp). ⚠️ **Nhóm DB chạm DB THẬT** (tiêm rồi dọn) ⇒ 🔒 chỉ chạy khi
buộc Integration test **cũng** chạy; ➕ và khi `-BoQuaIntegration` thì nó **NÓI RÕ** đã bỏ qua —
📌 *"im lặng bỏ qua"* nguy hiểm hơn *"báo rõ"*.

### 26.4 ✅ **KIỂM CHỨNG — ĐÃ TIÊM LẠI ĐÚNG LỖI §23.4**

| Ca | Kết quả đo |
|---|---|
**Chạy đầy đủ (7 bước)** | ✅ **12/12 test ĐẠT** · **1155 unit** · **38 integration** · mermaid **197/0** · **DB 21/21** · `exit 0` · **130.8s** |
**Chạy nhanh** (`-BoQuaIntegration`) | ✅ **7/7 test** (chỉ nhóm không chạm DB) · `exit 0` · **98.4s** · ➕ **báo rõ** nhóm DB bị bỏ qua |
🚨 **Tiêm lại đúng lỗi §23.4** (đảo điều kiện trong `kiem-moc-build.ps1`) | ✅ **3 ca ĐỎ** (A, A2, B) ⇒ 🔑 **bộ test THẬT SỰ BẮT** |

### 26.5 🐞 **Lỗi của tôi — và nó lặp lại bài học §25.5 sau ĐÚNG MỘT VÒNG**

| # | Lỗi | Bài học |
|---|---|---|
🚨 **1** | **Phép TIÊM LẠI lỗi §23.4 KHÔNG XẢY RA** (phép `String.Replace` không khớp vì tôi viết lại khối mã ở lượt trước) ⇒ bộ test báo **`exit 0`** ⇒ 📌 tôi **suýt kết luận** *"bộ test không bắt được gì"* | 🔒 **Đây là lần thứ HAI của §25.5** — cách nhau **đúng một vòng**! ✅ Chữa bằng cách **ĐO NGAY sau khi tiêm** (`K97TIEM` count) thay vì tin phép thay chuỗi; ➕ và dùng **chỉ số** (`IndexOf`) thay vì khớp cả khối |
**2** | **Kỳ vọng của ca A SAI:** tôi viết `-GhiNho` → `-Kiem` **ngay** và kỳ vọng `exit 0` — ⚠️ nhưng `-GhiNho` ghi mốc **hiện tại** ⇒ mốc **khớp** ⇒ 🔑 `exit 1` mới là **ĐÚNG** | 🔒 **§23.4 lặp lại ở dạng khác** — nhưng lần này **cổng ĐÚNG**, chỉ **kỳ vọng của tôi SAI**. ✅ Bài học: **kiểm lại KỲ VỌNG trước khi sửa CỔNG** (`web-001` §97) |
**3** | **Ca A không TẤT ĐỊNH:** build **tăng dần** không ghi lại binary nào ⇒ mốc **không đổi** ⇒ ca đỏ **ngẫu nhiên** | 🔑 Một ca **không tất định** thì **KHÔNG phải lưới an toàn** (📌 nó đỏ ngẫu nhiên ⇒ người ta **bỏ qua** nó). ✅ Chữa: **`--no-incremental`** ⇒ tất định; ⚠️ đổi lại chậm hơn (~40s) — 🔒 **trả giá thời gian ở MỘT chỗ** để biết chắc cổng **còn đúng** |

### 26.6 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Chưa có CI** | 📌 Nay **7 bước** là nền: thêm CI thì **chỉ cần gọi** `kiem-tat-ca.ps1` |
**2** | 🚨 **Probe E2E vẫn là SCRIPT TAY** | 🔒 `-DayDu` **báo lỗi** thay vì bỏ qua, nhưng `web-001` §98.7 #1 **vẫn mở** |
**3** | **Chưa test `route-check.ps1` / `wait-host.ps1`** | ⚠️ Hai script này cũng là **cổng** (dùng trong probe) |
**4** | **Bộ test chạy ~45s** (nhóm nhanh) vì có `--no-incremental` | 📌 Có thể tách: ca A dùng **một dự án nhỏ** thay vì cả solution |
**5** | 🚨 **Phép tiêm vẫn dựa vào `String.Replace`/chỉ số** | 🔒 §26.5 #1 — đã vấp **hai lần**; 📌 nên có **hàm tiêm dùng chung** luôn **kiểm lại sau khi tiêm** |

### 26.7 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.7 | 17/10/2026 | *(agent, session GĐ1)* | **§26 — LÁT CẮT 9: TEST CHO CHÍNH CÁC CỔNG KIỂM CHỨNG** (tích hợp thành **bước ⑦**): thêm **`tools\test-cong-kiem.ps1`** — **12 ca**, hai nhóm. 🔑 **VÌ SAO:** **HAI lỗi thật** trong **cổng chống lỗi** đều tìm ra nhờ **MAY MẮN** — **§23.4** (`kiem-moc-build.ps1` **viết ngược điều kiện** ⇒ 🔒 **cổng LUÔN ĐỎ**; ⚠️ phát hiện vì tôi **tình cờ** chạy nó trên bản build **vừa xong**) và **§25.5** (phép **tiêm không xảy ra** ⇒ cổng báo **XANH**; ⚠️ phát hiện vì tôi **tình cờ** đo lại). 🔒 Và **một cổng LUÔN ĐỎ thì người ta học cách BỎ QUA nó** ⇒ 📌 dựa vào **may mắn** để phát hiện lỗi trong **cổng chống lỗi** là **không chấp nhận được**. 🔒 **HAI QUY TẮC THIẾT KẾ:** ① **KHÔNG THÊM PHỤ THUỘC** (máy chỉ có **Pester 3.4.0** — API **khác** Pester 5; cả toolchain là **script thuần + exit code** ⇒ `Describe`/`It` **tự viết**; 🔑 thêm framework là đổi **công cụ**, không thêm **giá trị**); ② **MỌI CA PHẢI TỰ DỌN DẸP** (⚠️ ca "tiêm" tạo **dữ liệu thật**; ném giữa đường mà không dọn thì lần sau **hỏng vì dữ liệu ca trước** ⇒ 🔑 test **tự làm hỏng chính nó**; ✅ `try/finally` + **ca K** kiểm DB **sạch lại**). **NHÓM `kiem-moc-build.ps1` (7 ca):** 🚨 **A** `-GhiNho`→**BUILD**→`-Kiem` ⇒ mốc **ĐỔI** ⇒ `exit 0` (chống **cổng luôn đỏ**) · 🚨 **A2** `-GhiNho`→**KHÔNG** build→`-Kiem` ⇒ `exit 1` (chiều **đối xứng**) · **B** mốc **cũ** ⇒ `exit 0` · **C** mốc **rỗng** ⇒ `exit 2` · 🚨 **D** mốc **sai định dạng** (object đơn) ⇒ `exit 2` (🔑 khóa bẫy *"`foreach` duyệt thuộc tính ⇒ bảng tra cứu **rỗng** ⇒ mọi tệp thành **MỚI**"*) · **E** **chưa có** mốc ⇒ `exit 2` · **F** **lọc rỗng** ⇒ `exit 2`. **NHÓM `kiem-db.ps1` (5 ca, ⚠️ cần Docker):** **G** DB sạch ⇒ `exit 0` · 🚨 **H** dòng **XOÁ MỀM** ⇒ `exit 1` (🔑 **đáng giá nhất** — phép **đếm thường BỎ SÓT**) · **I** cờ bảo mật `false` ⇒ `exit 1` · 🚨 **J** probe GUID trong **`AbpAuditLogs`** ⇒ **nhóm ⑥ TỰ DÒ bắt** · **K** DB **sạch lại** ⇒ `exit 0`. ➕ 🔒 **mọi SQL là HERE-STRING** (không thoát nháy) và **mỗi ca tiêm phải KHUẲNG ĐỊNH dòng đã vào** bằng `SELECT` **độc lập**. ✅ **TÍCH HỢP:** nhóm nhanh **luôn** chạy; ⚠️ nhóm DB **chạm DB thật** ⇒ chỉ chạy khi Integration test **cũng** chạy, và khi `-BoQuaIntegration` thì **NÓI RÕ** đã bỏ qua (📌 *"im lặng bỏ qua"* nguy hiểm hơn *"báo rõ"*). ✅ **KIỂM CHỨNG:** chạy đầy đủ **7 bước** ⇒ **12/12 test** · **1155 unit** · **38 integration** · mermaid **197/0** · **DB 21/21** · `exit 0` · **130.8s**; chạy nhanh ⇒ **7/7** · **98.4s**; 🚨 **tiêm lại đúng lỗi §23.4** ⇒ ✅ **3 ca ĐỎ** ⇒ 🔑 **bộ test THẬT SỰ BẮT**. 🐞 **BA LỖI:** (1) 🚨 **phép TIÊM LẠI lỗi §23.4 KHÔNG XẢY RA** (phép `String.Replace` không khớp) ⇒ bộ test báo `exit 0` ⇒ 📌 **suýt kết luận** *"bộ test không bắt được gì"* — 🔒 **lần thứ HAI của §25.5, cách nhau ĐÚNG MỘT VÒNG**!! ✅ chữa: **ĐO NGAY sau khi tiêm** (`K97TIEM` count) + dùng **chỉ số** (`IndexOf`) thay vì khớp cả khối; (2) **kỳ vọng ca A SAI** — tôi viết `-GhiNho`→`-Kiem` **ngay** và kỳ vọng `exit 0`, ⚠️ nhưng `-GhiNho` ghi mốc **hiện tại** ⇒ **khớp** ⇒ 🔑 `exit 1` mới **ĐÚNG** ⇒ 📌 **§23.4 lặp lại ở dạng khác, nhưng lần này CỔNG ĐÚNG, chỉ KỲ VỌNG của tôi SAI** ⇒ 🔑 **kiểm lại KỲ VỌNG trước khi sửa CỔNG**; (3) **ca A không TẤT ĐỊNH** — build **tăng dần** không ghi lại binary ⇒ mốc **không đổi** ⇒ ca đỏ **ngẫu nhiên** ⇒ 🔒 một ca **không tất định** thì **KHÔNG phải lưới an toàn** (📌 nó đỏ ngẫu nhiên ⇒ người ta **bỏ qua** nó); ✅ chữa bằng **`--no-incremental`** ⇒ tất định, ⚠️ đổi lại chậm hơn (~40s) — 🔒 **trả giá thời gian ở MỘT chỗ** để biết chắc cổng **còn đúng**. Ghi **§26.6** (nợ: 🚨 **chưa có CI** — nay **7 bước** là nền · 🚨 **probe E2E vẫn SCRIPT TAY** ⇒ `web-001` §98.7 #1 **vẫn mở** · chưa test `route-check.ps1`/`wait-host.ps1` (⚠️ cũng là **cổng**) · bộ test **~45s** vì `--no-incremental` · 🚨 **phép tiêm vẫn dựa vào `String.Replace`/chỉ số** — đã vấp **hai lần** ⇒ nên có **hàm tiêm dùng chung luôn KIỂM LẠI sau khi tiêm**)) |

---

## 27. ✅ **LÁT CẮT 10 — THƯ VIỆN TIÊM TỰ KHẲNG ĐỊNH** (17/10/2026) — *đóng nợ §26.6 #5*

### 27.1 🔑 **CÙNG MỘT LỖI, HAI VÒNG LIÊN TIẾP — nên không thể để nó là "kỷ luật cá nhân"**

| Vòng | Chuyện gì xảy ra | Hậu quả |
|---|---|---|
**§25.5** | Tiêm dòng probe bằng `INSERT` có **thoát nháy** ⇒ **sai cú pháp SQL** | ⚠️ Dòng **KHÔNG hề tồn tại** ⇒ suýt **kết luận sai về sản phẩm** |
**§26.5 #1** | Tiêm lại lỗi bằng `String.Replace` và **phép thay KHÔNG khớp** | ⚠️ Bộ test báo `exit 0` ⇒ suýt kết luận *"bộ test không bắt được gì"* |

🔒 **ĐIỂM CHUNG:** phép tiêm **KHÔNG XẢY RA**, nhưng **không ai kiểm** ⇒ và *"cổng không bắt"* **trông GIỐNG HỆT
NHAU** với *"tiêm không thành"*. 📌 Vì vậy một ca **XANH** có thể xanh **vì lý do sai**.

🔑 **Và tôi đã ghi bài học này HAI LẦN rồi vẫn vấp lại** ⇒ 🔒 kết luận: **kỷ luật cá nhân không đủ.**
✅ Phải là **cơ chế**: mọi hàm tiêm **TỰ KHẲNG ĐỊNH** rằng phép tiêm **đã xảy ra**, và **NÉM** nếu không.

### 27.2 ✅ **`tools\ham-tiem.ps1` — năm hàm, mỗi hàm khẳng định một điều**

| Hàm | Tự khẳng định |
|---|---|
**`TiemVaoTep`** | 🔑 Khối cũ **phải khớp ĐÚNG MỘT LẦN** — ⚠️ khớp **0** lần = *phép tiêm không xảy ra*; khớp **>1** lần = `Replace` thay **hết** ⇒ **vượt ý định**. ➕ Nội dung **phải đổi**. ➕ Có `-NeoXacNhan` thì neo **phải có**. ➕ **Đọc lại từ đĩa** — ⚠️ tệp bị **khoá** có thể **ghi hụt im lặng** (📌 cùng họ bẫy *"build `exit 0` mà binary không đổi"*) |
**`KhoiPhucTep`** | Nội dung **phải về đúng bản gốc** và `-NeoDaTiem` **phải mất** — 🔒 nếu không thì một phép khôi phục hỏng làm **các ca sau** đỏ vì **lý do vô hình** |
**`TiemVaoDb`** | 🚨 Câu SQL **phải có ít nhất một nháy đơn** ⇒ ⚠️ không có ⇒ gần như chắc chắn chuỗi đã bị **lớp gọi ăn mất** ⇒ **NÉM trước khi chạm DB**. ➕ Sau khi ghi **đọc lại** (`-KiemSql` + `-SoDongMongDoi`) và **NÉM** nếu lệch |
**`Invoke-Psql`** | 🔒 Ghi ra **tệp tạm rồi đọc**, **KHÔNG** ống dẫn — ⚠️ ống dẫn **che mất exit code** ⇒ 📌 `docker` thất bại bị hiểu nhầm là *"0 dòng"*, và *"0 dòng"* lại bị hiểu nhầm là *"sạch"* |
**`TrongKhiDonDep`** | Dọn dẹp **luôn** chạy, kể cả khi ca kiểm **NÉM** |

🔒 **VÀ KHÔNG ĐẶT `param` Ở CẤP TỆP:** ⚠️ một tệp có `[CmdletBinding()]` ở cấp cao nhất sẽ **đòi tham số** khi bị
dot-source ⇒ 📌 **treo** hoặc **lỗi** tuỳ ngữ cảnh gọi. ✅ Tệp này **chỉ có hàm**.

### 27.3 🚨 **Một lỗi của tôi NGAY KHI VIẾT thư viện này**

Bản đầu tôi chặn câu SQL chứa **`''`**. ⚠️ **SAI:** `''` là **cú pháp HỢP LỆ** (một nháy đơn **bị thoát** trong
literal) ⇒ phép chặn đó **cấm luôn** những câu **đúng** như `where "Id" = ''x''`.

🔑 **BÀI HỌC:** một phép kiểm *"trông có vẻ chặt"* mà **sai ngữ nghĩa** thì sẽ **chặn việc ĐÚNG** — 📌 và người
ta sẽ **gỡ nó ra** thay vì **sửa nó** (🔒 đúng số phận của một *"cổng luôn đỏ"*, §23.4).
✅ **Chữa:** kiểm **sự VẮNG MẶT của nháy đơn** (dấu hiệu chuỗi bị ăn mất) — thay vì kiểm sự **có mặt của `''`**.

### 27.4 ✅ **KIỂM CHỨNG — 5 CA MỚI (L, M, N, O, P) VÀ ĐÃ SO SÁNH TRỰC TIẾP**

| Ca | Bất biến |
|---|---|
🚨 **L** | Khối cũ **không khớp** ⇒ **NÉM** — 🔑 **chính là §26.5 #1** |
**M** | Khối cũ khớp **>1 lần** ⇒ **NÉM** |
**N** | Neo không có trong khối mới ⇒ **NÉM** |
**O** | Tiêm **được** ⇒ neo **có** ⇒ khôi phục ⇒ neo **mất** — 🔒 vòng tròn **khép kín, cả hai chiều** |
🚨 **P** | SQL **không có nháy đơn** ⇒ **NÉM** kèm thông điệp trỏ tới **§25.5** — 🔑 **chính là lỗi §25.5** |

➕ **SO SÁNH TRỰC TIẾP (đo được):**
| Cách | Kết quả đo |
|---|---|
**Cũ** (`String.Replace`, khối không khớp) | ⚠️ Nội dung **KHÔNG đổi** và **KHÔNG ném** ⇒ 📌 **IM LẶNG** |
**Mới** (`TiemVaoTep`) | ✅ **NÉM**: *"TiemVaoTep: khoi cu KHONG khop trong [...] ⇒ PHEP TIEM KHONG XAY RA."* |

➕ **Tổng bộ test cổng:** **17/17 ĐẠT** (12 cũ + 5 mới) · **7 bước** · `exit 0` · **132s** · **1155 unit** ·
**38 integration** · mermaid **197/0** · **DB 21/21**.

### 27.5 ⏳ NỢ

| # | Nợ | Ghi chú |
|---|---|---|
**1** | 🚨 **Chưa có CI** | 📌 Nay **7 bước** là nền: thêm CI thì **chỉ cần gọi** `kiem-tat-ca.ps1` |
**2** | 🚨 **Probe E2E vẫn là SCRIPT TAY** | 🔒 `-DayDu` **báo lỗi** thay vì bỏ qua, nhưng `web-001` §98.7 #1 **vẫn mở** |
**3** | **Thư viện chưa được dùng ở các probe cũ** | ⚠️ `test-cong-kiem.ps1` đã dùng; 📌 các probe khác **chưa** — 🔑 nên chuyển dần |
**4** | **Chưa test `route-check.ps1` / `wait-host.ps1`** | ⚠️ Hai script này cũng là **cổng** |
**5** | **`TiemVaoDb` chưa có ca kiểm "đọc lại THẤY LỆCH thì ném"** | 📌 Hiện mới kiểm ca **chặn nháy đơn** (P); 🔑 ca *"ghi được nhưng đọc lại lệch"* **chưa** có |

### 27.6 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.8 | 17/10/2026 | *(agent, session GĐ1)* | **§27 — LÁT CẮT 10: THƯ VIỆN TIÊM TỰ KHẲNG ĐỊNH** (đóng nợ §26.6 #5): thêm **`tools\ham-tiem.ps1`** (**dot-source**, 🔒 **không có `param` cấp tệp** — ⚠️ tệp có `[CmdletBinding()]` cấp cao nhất sẽ **đòi tham số** khi bị dot-source ⇒ treo/lỗi) gồm **5 hàm**. 🔑 **VÌ SAO:** **CÙNG MỘT LỖI, HAI VÒNG LIÊN TIẾP** — **§25.5** (tiêm có **thoát nháy** ⇒ **sai cú pháp SQL** ⇒ dòng probe **KHÔNG hề tồn tại** ⇒ suýt **kết luận sai về sản phẩm**) và **§26.5 #1** (tiêm lại bằng `String.Replace` và **phép thay KHÔNG khớp** ⇒ bộ test báo `exit 0` ⇒ suýt kết luận *"bộ test không bắt được gì"*); 🔒 **điểm chung: phép tiêm KHÔNG XẢY RA nhưng KHÔNG AI KIỂM** ⇒ *"cổng không bắt"* **trông giống hệt** *"tiêm không thành"* ⇒ 📌 một ca **XANH** có thể xanh **vì lý do sai**; 🔑 **và tôi đã ghi bài học này HAI LẦN rồi vẫn vấp lại** ⇒ **kỷ luật cá nhân không đủ, phải là CƠ CHẾ**. **`TiemVaoTep`** khẳng định: khối cũ khớp **ĐÚNG MỘT LẦN** (⚠️ **0** lần = tiêm không xảy ra; **>1** lần = `Replace` thay **hết** ⇒ vượt ý định) · nội dung **phải đổi** · `-NeoXacNhan` **phải có** · **đọc lại từ đĩa** (⚠️ tệp bị **khoá** có thể **ghi hụt im lặng** — cùng họ bẫy *"build `exit 0` mà binary không đổi"*). **`KhoiPhucTep`** khẳng định nội dung **về đúng bản gốc** và `-NeoDaTiem` **phải mất** (🔒 nếu không thì một phép khôi phục hỏng làm **các ca sau** đỏ vì **lý do vô hình**). **`TiemVaoDb`** 🚨 chặn câu SQL **không có nháy đơn nào** (dấu hiệu chuỗi đã bị **lớp gọi ăn mất**) **TRƯỚC** khi chạm DB, ➕ sau khi ghi **đọc lại** (`-KiemSql` + `-SoDongMongDoi`) và **NÉM** nếu lệch. **`Invoke-Psql`** ghi ra **tệp tạm rồi đọc**, **KHÔNG** ống dẫn (⚠️ ống dẫn **che mất exit code** ⇒ `docker` thất bại bị hiểu nhầm là *"0 dòng"*, và *"0 dòng"* lại bị hiểu nhầm là *"sạch"*). **`TrongKhiDonDep`** dọn dẹp **luôn** chạy kể cả khi ca kiểm **NÉM**. 🚨 **MỘT LỖI CỦA TÔI NGAY KHI VIẾT thư viện:** bản đầu chặn câu SQL chứa **`''`** — ⚠️ **SAI**, vì `''` là **cú pháp HỢP LỆ** (nháy đơn **bị thoát** trong literal) ⇒ phép chặn đó **cấm luôn** câu **đúng** như `where "Id" = ''x''`; 🔑 **bài học: một phép kiểm *"trông có vẻ chặt"* mà SAI NGỮ NGHĨA thì sẽ CHẶN VIỆC ĐÚNG — và người ta sẽ GỠ NÓ RA thay vì SỬA NÓ** (🔒 đúng số phận của một *"cổng luôn đỏ"*, §23.4); ✅ chữa: kiểm **sự VẮNG MẶT của nháy đơn** thay vì sự **có mặt của `''`**. ✅ **KIỂM CHỨNG — 5 ca mới:** 🚨 **L** khối cũ **không khớp** ⇒ **NÉM** (🔑 **chính là §26.5 #1**) · **M** khớp **>1 lần** ⇒ **NÉM** · **N** neo không có trong khối mới ⇒ **NÉM** · **O** tiêm **được** ⇒ neo **có** ⇒ khôi phục ⇒ neo **mất** (🔒 khép kín **cả hai chiều**) · 🚨 **P** SQL **không có nháy đơn** ⇒ **NÉM** kèm thông điệp trỏ tới **§25.5** (🔑 **chính là lỗi §25.5**). ➕ **SO SÁNH TRỰC TIẾP (đo được):** cách **cũ** (`String.Replace`, khối không khớp) ⇒ nội dung **KHÔNG đổi** và **KHÔNG ném** = 📌 **IM LẶNG**; cách **mới** ⇒ ✅ **NÉM** *"PHEP TIEM KHONG XAY RA"*. ➕ **Tổng bộ test cổng: 17/17 ĐẠT** (12 cũ + 5 mới) · **7 bước** · `exit 0` · **132s** · **1155 unit** · **38 integration** · mermaid **197/0** · **DB 21/21**. Ghi **§27.5** (nợ: 🚨 **chưa có CI** — nay **7 bước** là nền · 🚨 **probe E2E vẫn SCRIPT TAY** ⇒ `web-001` §98.7 #1 **vẫn mở** · **thư viện chưa được dùng ở các probe CŨ** (🔑 nên chuyển dần) · chưa test `route-check.ps1`/`wait-host.ps1` (⚠️ cũng là **cổng**) · **`TiemVaoDb` chưa có ca kiểm "đọc lại THẤY LỆCH thì ném"** — mới kiểm ca **chặn nháy đơn**)) |

---

## 28. TRẠNG THÁI TRIỂN KHAI — **`S14` PHẦN A: MÔ HÌNH DỮ LIỆU + BẤT BIẾN PHIẾU TRẢ** (28/10/2026)

> 🎯 **Phạm vi phần A (cố ý hẹp):** dựng **đúng lược đồ** + **đúng bất biến** cho RMA để phần B (service/API +
> chứng từ kho + ETO) **không phải sửa lược đồ lần hai**. 📌 Phần B **chưa** làm — ghi rõ ở §28.3.

### 28.1 Đã làm

| # | Thành phần | Nội dung |
|---|---|---|
| 1 | **`OrderReturn`** (`OrdReturns`) | `OrderId` · `ReturnNumber` · `ChannelCode` (copy từ đơn) · **hai trục**: `Lifecycle` (`Requested/Approved/Rejected/Cancelled/Received/Closed`) và `Goods` (`Awaiting/PartiallyReceived/Received/Waived/NotReturned`) · `ReasonCode` (mã đóng) · `WarehouseId` · `RefundMethod`/`RefundedAmount`/`RefundCurrency` · actor · `IdempotencyKey` + `PayloadHash` · `Version` · mốc `ReceivedAtUtc`/`ClosedAtUtc` |
| 2 | **`OrderReturnLine`** (`OrdReturnLines`) | `OrderLineId` · `Sku` (snapshot) · `Quantity`/`ReceivedQuantity` · `Disposition` (`Unset/Restock/Damaged/ReturnToSupplier`) · **3 snapshot tiền** (giá/giảm/thuế) · `RefundAmount` · `LedgerEntryId` |
| 3 | **`OrderReturnHistory`** (`OrdReturnHistory`) | **APPEND-ONLY**: `Axis` (`Lifecycle`/`Goods`) · `FromStatus`/`ToStatus` (CHECK **phải đổi**) · actor · `EventId` · `VersionAfter` · `OccurredAtUtc` |
| 4 | **`OrderLine.ReturnedQuantity`** + `TangTra`/`GiamTra` | 🚨 **HÀNG RÀO NGHIỆP VỤ chống trả vượt số đã mua** (`ADR-11`): giữ chỗ trả **ngay khi tạo phiếu**; NÉM `Sales:0011` khi vượt; DB có `CHECK "ReturnedQuantity" BETWEEN 0 AND "Quantity"` |
| 5 | **Migration 49** `Gd1S14_OrderReturn` | 3 bảng + cột `ReturnedQuantity` + **8 `CHECK`** + **4 unique `NULLS NOT DISTINCT`** (sửa tay: mã phiếu · idempotency · một dòng-đơn-một-lần · một lịch sử/phiên bản). **NND 60 → 64** |

### 28.2 Quyết định `Q4` — hoàn tiền **tự động** hay **chỉ ghi nhận**?

**Chốt: `Q4` = CHỈ GHI NHẬN (không tự gọi cổng trong `S14`).**

| Lý do | Chi tiết |
|---|---|
| Tiền ra khỏi tài khoản là hành vi **không sửa được** | Gọi cổng hoàn tiền sai số/hoàn hai lần = **mất tiền thật**. 📌 `PAY-001` đã có đường `RefundAsync` **có duyệt + idempotency**; `S14` **không** được mở đường thứ hai tự động từ RMA |
| Bảng `OrdRefunds` (append-only, từng lần thử) cần **thiết kế đối soát riêng** | Đó là lát cắt **`S14b`** cùng với `PaymentHub`; thêm bảng khi chưa có đường ghi là tạo **bảng rỗng** trông như đã xong |
| Kế toán vẫn cần ghi nhận | `OrderReturn.GhiNhanHoanTien(soTien, Manual)` cộng dồn `RefundedAmount` + `RefundMethod`; mọi so sánh tiền qua `decimal`/`Money` (`BR-006`) |

📌 **Hệ quả:** `RefundStatus` (đặc tả §5.1) **chưa** có cột — thay bằng `RefundMethod` + `RefundedAmount` (đủ cho
*"đã ghi nhận bao nhiêu"*). Khi `S14b` mở đường gọi cổng, thêm cột/bảng **trong migration riêng**.

### 28.3 🚨 Chưa làm — và **không** được nói là đã có

| # | Thiếu | Hệ quả hiện tại |
|---|---|---|
| 1 | **Service + API** (`TaoPhieu/Duyet/NhanHang/Dong`) | Chưa có đường tạo phiếu; entity + guard đã sẵn sàng cho phần B |
| 2 | **Sinh `ReturnNumber`** + idempotency theo `PayloadHash` | Cần service (phần B); unique index đã là hàng rào cuối |
| 3 | **Chứng từ kho `CustomerReturn`** + ghi sổ | Hàng hoàn **chưa** nhập kho tự động; `LedgerEntryId` để trống |
| 4 | **Ghi `OrderReturnHistory`** trong mọi chuyển trạng thái | Entity + unique + CHECK đã có; **chưa** có nơi ghi |
| 5 | **ETO** (`OrderReturnRequestedEto`…) + outbox | Chưa phát sự kiện |
| 6 | **Cạnh tắt `Open → Returned` trên trục kết thúc** | Vẫn còn (có ghi chú ngay trong `OrderStateMachine`): `TraHangAsync` cũ còn dùng; **phần B sẽ xoá** kèm cập nhật test |
| 7 | **UI** | Không có màn hình RMA |

### 28.4 ✅ Bằng chứng đo được

| Phép đo | Kết quả |
|---|---|
| Unit | **1571 → 1585** (+14: `OrderReturnTests` — guard tạo phiếu, duyệt/từ chối/huỷ, hai trục nhận hàng, đóng phiếu, ghi nhận hoàn tiền, `ReturnedQuantity` hai chiều) |
| Integration | **83 → 87** (+4: unique NND mã phiếu + idempotency · khác tenant được phép · lịch sử `from = to` bị chặn · `ReturnedQuantity` vượt bị chặn và **bằng đúng** thì lọt) |
| Bất biến DB | **NND 60 → 64** · quyền **71** (không đổi — chưa có API) |
| Migration | **48 → 49** |
| Cổng đầy đủ | **exit 0 · 363.7s · 15/15 bước** (E2E **140/140**) |

### 28.5 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.4 | 28/10/2026 | *(agent, session GĐ1 — `S14` phần A)* | **Mô hình RMA**: 3 bảng + cột `ReturnedQuantity` trên dòng đơn + 8 `CHECK` + 4 unique NND (**NND 64**), migration **49**. Chốt **`Q4` = chỉ ghi nhận hoàn tiền** (§28.2). **+14 unit · +4 integration**. Ghi rõ **7 việc chưa làm** (§28.3) — phần B mới là service/API/chứng từ kho/ETO |


---

## 29. TRẠNG THÁI TRIỂN KHAI — **`S14` PHẦN B: DỊCH VỤ + API PHIẾU TRẢ** (28/10/2026)

> 🎯 **Phạm vi phần B:** biến mô hình của phần A thành **đường chạy thật** — tạo phiếu, duyệt/từ chối/huỷ,
> nhận hàng, đóng phiếu, ghi nhận hoàn tiền — với **máy trạng thái đơn** làm nguồn sự thật duy nhất.

### 29.1 Đã làm

| # | Thành phần | Nội dung |
|---|---|---|
| 1 | **`OrderReturnService`** (Domain) | `TaoPhieuAsync` · `DuyetAsync` · `TuChoiAsync` · `HuyAsync` · `NhanHangAsync` · `DongAsync` · `GhiNhanHoanTienAsync`. 🔒 **Cùng khoá** `sales:return:{tenant}:{orderId}` cho mọi thao tác tạo phiếu của một đơn |
| 2 | **Idempotency** | `IdempotencyKey` tìm trước khi tạo; gọi lại **cùng khoá** ⇒ trả phiếu cũ, **không** ghi thêm. `PayloadHash` = SHA-256 của `(orderId + các dòng đã sắp xếp)` — sẵn cho bước kiểm *"dùng lại khoá với nội dung khác"* |
| 3 | **Giữ chỗ trả** | `OrderLine.TangTra` khi tạo phiếu; **`GiamTra` khi phiếu bị từ chối/huỷ** ⇒ không khoá hàng vĩnh viễn |
| 4 | **Trạng thái đơn** | Mọi chuyển dịch đi qua `Order.ChuyenKetThuc` (`SAL-003`): tạo ⇒ `ReturnRequested`; duyệt ⇒ `ReturnApproved`; từ chối ⇒ `ReturnRejected`; nhận **đủ** hàng ⇒ `Returned`. 🔑 **Không** gán `ReturnStatus` trực tiếp ở bất kỳ đâu |
| 5 | **Nhật ký phiếu** | `OrderReturnHistory` ghi **mỗi** chuyển dịch (`Axis = Lifecycle/Goods`), `VersionAfter` = `phieu.Version`; **bỏ qua** khi `from = to` (không tạo dòng vô nghĩa) |
| 6 | **API** `IOrderReturnAppService` | `GetListAsync` · `GetAsync` · `TaoPhieuAsync` · `DuyetAsync` · `TuChoiAsync` · `HuyAsync` · `NhanHangAsync` · `DongAsync` · `GhiNhanHoanTienAsync`. 🔐 Quyền: yêu cầu = `Orders.ReturnRequest`; duyệt/từ chối/hoàn tiền = `Orders.ReturnApprove`; nhận/đóng = `Orders.Manage` (tách **người yêu cầu ≠ người duyệt**) |
| 7 | **Sinh mã phiếu** | `SinhSoPhieuTra.Sinh(at, seq)` → `RT-yyyyMMdd-N` (hàm thuần, test). ⚠️ Số thứ tự đếm theo **ngày tạo**; unique index `NULLS NOT DISTINCT` là hàng rào cuối khi hai phiếu cùng ngày tạo đồng thời |

### 29.2 ✅ Bằng chứng đo được

| Phép đo | Kết quả |
|---|---|
| Unit | **1585 → 1586** (+1: `SinhSoPhieuTra` — định dạng + không sinh `-0`) |
| Integration | **87** (không đổi — phần B **không** đổi lược đồ) |
| Migration / NND / quyền | **49 · 64 · 71** — **không đổi** (phần B dùng lược đồ + quyền đã có từ phần A) |
| Cổng đầy đủ | **exit 0 · 356.4s · 15/15 bước** (E2E **140/140** — chưa có ca RMA vì API chưa có UI) |

### 29.3 ⚠️ Vẫn còn (phần C — ghi rõ, **không** nói là đã xong)

| # | Thiếu | Vì sao chưa làm |
|---|---|---|
| 1 | **Chứng từ kho `CustomerReturn` + ghi sổ** | Cần hợp đồng liên module (`ICustomerReturnGateway` — cùng khuôn `IStockReservationGateway`). 📌 Không dùng thẳng `IStockDocumentAppService` vì nó có `[Authorize(Inventory.Default)]` ⇒ Sales gọi trong tiến trình sẽ **403** (lỗi đã đo ở `SAL-005`) |
| 2 | **ETO** (`OrderReturnRequestedEto`…) + outbox | Chưa có consumer nào; thêm sự kiện không có người nghe là tăng bề mặt mà **không** có giá trị |
| 3 | **Xoá cạnh tắt `Open → Returned`** | `TraHangAsync` (đường cũ) còn dùng; phải chuyển nó sang quy trình RMA **trước** khi xoá |
| 4 | **UI RMA** (trang đơn có nút “Yêu cầu trả”, màn hình duyệt/nhận) | Thuộc `S18` |
| 5 | **Trả **một phần** rồi đóng, rồi trả tiếp** | Hiện phiếu đóng khi hàng về đủ; nhiều phiếu trên cùng đơn **được** phép (chưa chặn) — cần kiểm thêm nếu BA yêu cầu. 📌 *Ảnh chụp `S14` B, **lỗi thời** theo `D-135`: tối đa một phiếu đang mở/đơn, phiếu thứ hai sau phiếu đã kết thúc luôn NÉM (ADR-11, F16).* |
| 6 | **Chưa có probe/E2E cho API RMA** | API chưa có UI nên chưa đi qua HTTP thật; hiện chỉ có test entity + hợp đồng (chính vì vậy **không** được nói là đã kiểm chứng end-to-end) |

### 29.4 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.5 | 28/10/2026 | *(agent, session GĐ1 — `S14` phần B)* | **Service + API RMA**: tạo/duyệt/từ chối/huỷ/nhận/đóng/ghi nhận hoàn tiền; idempotency + `PayloadHash`; **giữ chỗ trả** có đối xứng; **máy trạng thái đơn** là nguồn sự thật duy nhất; nhật ký phiếu append-only; sinh mã phiếu thuần có test. **+1 unit**; **không** đổi migration/NND/quyền. Ghi rõ **5 việc còn lại** (§29.3) — phần C mới là chứng từ kho + ETO + UI |


---

## 30. TRẠNG THÁI TRIỂN KHAI — **`S14` PHẦN C: NHẬP LẠI KHO HÀNG HOÀN** (28/10/2026)

> 🎯 **Phạm vi phần C:** hàng khách trả **về kho thật** qua **chứng từ `CustomerReturn` + ghi sổ**, và **chỉ** cho
> dòng `Restock` — hàng hỏng/trả NCC **không** được nhập kho.

### 30.1 Đã làm

| # | Thành phần | Nội dung |
|---|---|---|
| 1 | **`ICustomerReturnGateway`** (`Inventory.Application.Contracts`) | Hợp đồng **liên module** *"nhập kho hàng khách trả"* — cùng khuôn `IStockReservationGateway`. 🔑 **Không** dùng `IStockDocumentAppService` vì nó có `[Authorize(Inventory.Default)]` cấp class ⇒ Sales gọi trong tiến trình sẽ **403** (lỗi đã đo ở `SAL-005`) |
| 2 | **`CustomerReturnGateway`** (`Inventory.Application`) | Tạo `StockDocument(Type = CustomerReturn)` + dòng + **ghi sổ NGAY** bằng chính `StockPostingService` ⇒ **không** có đường ghi sổ thứ hai. 🔒 **Idempotent theo số chứng từ** (`TH-{ReturnNumber}`): gọi lại **không** nhập kho lần hai. Đo 21/11/2026: cùng số cho mọi đợt nhận ⇒ đợt 2 bị bỏ qua (F17); đích `TH-{ReturnNumber}-{receiptRevision}` (nhánh `Restock`) + `…-L` (nhánh hàng lỗi) + delta — `D-137`, `D-139` (§7.3), **không** đổi chữ ký `NhapHangKhachTraAsync` |
| 3 | **Nối vào `NhanHangAsync`** (Sales) | Sau khi ghi nhận hàng về: các dòng `Disposition = Restock` & `ReceivedQuantity > 0` ⇒ gọi gateway ⇒ `OrderReturnLine.GanChungTuKho(id)` (guard: **chỉ** dòng `Restock`) |
| 4 | **Bất biến mới** | `GanChungTuKho` **NÉM** nếu dòng chưa nhận hàng hoặc không phải `Restock` — 📌 ngăn *"đánh dấu đã nhập kho"* cho hàng hỏng (tồn kho ảo) |

### 30.2 ✅ Bằng chứng

| Phép đo | Kết quả |
|---|---|
| Unit | **1586 → 1587** (+1: `GanChungTuKho` chỉ cho `Restock`, cấm khi `Unset`/`Damaged`) |
| Integration | **87** (không đổi — không đổi lược đồ; `CustomerReturn` + cột `LedgerEntryId` đã có) |
| Migration / NND / quyền | **49 · 64 · 71** — **không đổi** |
| Cổng đầy đủ | **exit 0 · 357.3s · 15/15 bước** (E2E **140/140**) |

### 30.3 ⚠️ Còn lại

| # | Thiếu | Ghi chú |
|---|---|---|
| 1 | **ETO** (`OrderReturnRequestedEto`…) + outbox | Chưa có consumer; thêm sự kiện không người nghe là tăng bề mặt vô ích |
| 2 | **Xoá cạnh tắt `Open → Returned`** | `TraHangAsync` (đường cũ) còn dùng; phải chuyển nó sang quy trình RMA **trước** |
| 3 | **UI RMA** | Thuộc `S18` |
| 4 | **Probe/E2E cho API RMA** | Chưa có UI ⇒ chưa đi qua HTTP thật; hiện chỉ test entity + hợp đồng |
| 5 | **Hoàn tiền tự động** | Cố ý **không** làm (`Q4` = chỉ ghi nhận) — `OrdRefunds` để dành cho lát cắt có duyệt |

### 30.4 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.6 | 28/10/2026 | *(agent, session GĐ1 — `S14` phần C)* | **Nhập lại kho hàng hoàn**: gateway liên module + chứng từ `CustomerReturn` + ghi sổ ngay + idempotent theo số chứng từ; chỉ dòng `Restock`; gắn `LedgerEntryId` có guard. **+1 unit**; không đổi migration/NND/quyền. Ghi rõ 5 việc còn lại (§30.3) |


---

## 31. TRẠNG THÁI — **`S14` PHẦN D: XOÁ CẠNH TẮT `Open → Returned`** (28/10/2026)

> 🎯 **Mục tiêu:** đóng **nợ `sal-003` §16** — *"khi `SAL-006` vào, đường `Open → Returned` phải đi qua
> `ReturnRequested → ReturnApproved → Returned`"*.

### 31.1 Đã làm

| # | Việc | Chi tiết |
|---|---|---|
| 1 | **Xoá cạnh** `(Closure, Open → Returned)` | `OrderStateMachine` không còn cho phép *"đã trả"* mà **không có** phiếu trả/duyệt |
| 2 | **Migrate `TraHangAsync`** (đường cũ) | Đi **đủ ba cạnh** trong cùng request: `ReturnRequested → ReturnApproved → Returned`. 🔑 Nhờ vậy `OrdStatusHistory` có **đủ** dấu vết cho **mọi** lần trả, kể cả đường cũ — không có ngoại lệ *"ghi tắt"* |
| 3 | **Test hai chiều** | `OrderStateMachineTests`: (a) gọi thẳng `Open → Returned` ⇒ **NÉM** `Order:0002`; (b) đi đủ ba cạnh ⇒ `ClosureVersion = 3` (không còn `= 1`) |

### 31.2 ✅ Bằng chứng

| Phép đo | Kết quả |
|---|---|
| Unit | **1587** (số ca không đổi — sửa ca cũ thành **chặt hơn**: thêm khẳng định cạnh tắt bị chặn) |
| Migration / NND / quyền | **49 · 64 · 71** — **không đổi** |
| Cổng đầy đủ | **exit 0 · 347.4s · 15/15 bước** (E2E **145/145**) |

### 31.3 ⚠️ Còn lại (S14)

1. **ETO** (`OrderReturnRequestedEto`…) + outbox — **chưa** có consumer.
2. **UI RMA** (trang đơn có nút yêu cầu trả; màn hình duyệt/nhận) — thuộc `S18`.
3. **Probe/E2E cho API RMA** — API chưa có UI nên chưa đi qua HTTP thật.
4. **Trạng thái `PartiallyReturned`** cho đơn trả một phần — nợ đã ghi ở `SAL-003`/§16, cần BA chốt hợp đồng API.

### 31.4 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.7 | 28/10/2026 | *(agent, session GĐ1 — `S14` phần D)* | **Xoá cạnh tắt `Open → Returned`** + migrate `TraHangAsync` đi đủ ba cạnh; test khẳng định **hai chiều** (gọi tắt bị chặn · đi đủ ⇒ `ClosureVersion = 3`). Không đổi migration/NND/quyền |

---

## 32. TRẠNG THÁI — **`S14` PHẦN E: UI RMA + ĐO HTTP THẬT** (29/10/2026)

> 🎯 **Phạm vi phần E:** biến API của phần B/C thành **đường chạy có người bấm** — màn hình `/TraHang`,
> lối vào từ trang đơn, mục menu — rồi **đo bằng HTTP + DB thật**, không bằng lời khai.
>
> 🔒 **Không đổi:** lược đồ · migration (**49**) · NND (**64**) · quyền (**71**) · route/DTO của API RMA.
> 🚫 **Không** thêm trạng thái `PartiallyReturned` (cần BA chốt hợp đồng — xem §32.5).

### 32.1 Đã làm

| # | Thành phần | Nội dung |
|---|---|---|
| 1 | **`TraHangController`** (`src/eCommerce.Web/Controllers/`) | `GET /TraHang?donId=` qua `IOrderReturnAppService.GetListAsync`; 5 hành động `POST` (`Duyet`, `TuChoi`, `NhanHang`, `Dong`, `GhiNhanHoanTien`) đều có `[ValidateAntiForgeryToken]`. 🚨 **Bắt `BusinessException`** và hiện **đúng mã** (`eCommerce:Sales:0010/0011`, `eCommerce:Lock:0001`) — **không** để thành `500`, và **không** có nhánh bắt-rồi-ghi-tiếp (không nuốt guard) |
| 2 | **`Views/TraHang/Index.cshtml`** | Danh sách: mã phiếu · **số đơn** (đọc qua `IDonHangAppService`, không phải GUID) · kênh · `Status` · `GoodsStatus` · tiền đã hoàn · số dòng. ➕ khối "Xử lý phiếu" theo **đúng trạng thái**: `Requested` ⇒ Duyệt/Từ chối (lý do **bắt buộc**); `Approved` ⇒ **Nhận hàng** (mỗi dòng: số nhận + `Restock\|Damaged\|ReturnToSupplier`); `Received` ⇒ Đóng; còn mở ⇒ Ghi nhận hoàn tiền. 🔒 Nút ẩn theo quyền (`IAuthorizationService`) — **không** phải lớp bảo vệ, app service vẫn cưỡng chế |
| 3 | **Lối vào từ trang đơn** | `Views/DonHang/ChiTiet.cshtml`: link "Trả hàng" ⇒ `@Url.Action("Index", "TraHang", new { donId = Model.Id })` (**không** viết cứng `href` — `MenuDieuHuongTests` cấm URL menu viết cứng trong view) |
| 4 | **Mục menu** "Phiếu trả hàng" trong nhóm **Vận hành** | `QuyenCanCo = eCommerceConsts.Permissions.Orders.Default` (quyền **đọc** đã có từ `SAL-003`) — **không** thêm quyền |
| 5 | **Neo ASCII + lưới test** | `[TRAHANG-MAN-HINH]` nằm **ngoài** chú thích Razor; thêm vào `ViewAnchorTests.BangNeo` ⇒ thiếu neo là test **ĐỎ** |
| 6 | **`S14` trong `tools/kiem-e2e.ps1`** | **14 ca** `S14-E1…E14` (xem §32.2), dựng dữ liệu probe **bằng SQL** (`e0000000-…-f9/fa/fd/fe`, `ReturnNumber = K97E2E-RT-001`) và dọn **đầy đủ** trong `finally` (dòng trả → phiếu trả → dòng đơn → đơn, ➕ nhật ký phiếu & outbox/inbox của đơn probe) |

📌 **Vì sao UI là điều kiện để `S14` có nghĩa:** phần B/C đã có service + chứng từ kho, nhưng **chưa có màn hình nào gọi** ⇒
không ai duyệt/nhận/đóng phiếu ⇒ *"trả hàng"* trên sản phẩm vẫn chỉ là **một nút POST cũ**. Cùng loại nợ đã gặp ở
`INV-003` §16.6, `REC-001` §18 và `S13` — **đường ghi đúng mà không có lối vào thì không giải quyết được vấn đề
mà nó sinh ra để giải quyết.**

### 32.2 ✅ Bằng chứng đo được (HTTP thật + DB thật, không tin HTML)

Chạy `pwsh -File tools\kiem-e2e.ps1` (admin `$jar` + token thật từ chính trang):

| Ca | Đo cái gì | Kết quả |
|---|---|---|
| `S14-E1` | `GET /TraHang` (admin) | **`200`** + neo `[TRAHANG-MAN-HINH]` |
| `S14-E2` | Danh sách đọc **DB thật** (mã phiếu + **số đơn** qua app service) | có `K97E2E-RT-001` · `K97E2E-RT-DON` |
| `S14-E3` | **Hai trục hiện riêng** | `Status = Requested` · hàng `Awaiting` |
| `S14-E4` | **Chiều ngược**: `Requested` **chưa** có form Nhận hàng (chỉ `lyDo`/`soTien`) | đúng — không mời bấm sai |
| `S14-E5` | Token chống giả mạo đọc từ **chính trang** | có |
| `S14-E6` | **`POST /TraHang/Duyet`** ⇒ `200` sau redirect **và DB** | `OrdReturns.Status = 1` · `Version = 1` |
| `S14-E7` | **Máy trạng thái đơn** chạy thật (không gán tay) | `OrdOrders.ReturnStatus = 2` · `ClosureVersion = 2` |
| `S14-E8` | **Duyệt lần hai** ⇒ hiện **đúng mã** thay vì `500` | HTML có `eCommerce:Sales:0010` |
| `S14-E9` | 🚨 Guard **không bị nuốt**: lần hai **không ghi gì** | DB vẫn `1\|1` |
| `S14-E10` | Sau duyệt: form Nhận hàng hiện **3 cách xử lý** | `Restock` · `Damaged` · `ReturnToSupplier` |
| `S14-E11` | **`POST /TraHang/NhanHang`** (1/2, `Damaged`) ⇒ DB dòng trả | `ReceivedQuantity = 1` · `Disposition = 2` |
| `S14-E12` | 🚨 Hàng **chưa về đủ** ⇒ phiếu `Approved\|PartiallyReceived`, đơn **vẫn** `ReturnApproved` | `1\|1` · đơn `2` |
| `S14-E13` | Lối vào từ **trang đơn** | HTML có `/TraHang?donId=<guid>` (sinh từ `Url.Action`) |
| `S14-E14` | **Mục menu** trên trang chủ | khối menu có `/TraHang` |

| Phép đo | Kết quả |
|---|---|
| E2E (HTML thật) | **145 → 159** (+14 ca `S14-E*`) |
| Unit | **1612** (không đổi — `ViewAnchorTests` thêm **một dòng** vào bảng neo, không thêm ca) |
| Integration | **87** (không đổi — không chạm lược đồ) |
| Bất biến DB | **25/25** · **NND 64** · **71** quyền · **99** chỗ quét — **không đổi** |
| Migration | **49** (không đổi) |
| Cổng đầy đủ | **exit 0 · 15/15 bước · 360.1s** |
| Dọn dẹp probe | `OrdReturns/OrdReturnLines/OrdReturnHistory/OrdOrders` của probe = **0** · outbox/inbox của đơn probe = **0/0** |

🔑 **Vì sao phải đo DB (không tin `200`):** một controller **nuốt** `BusinessException` vẫn trả `200` + thông báo;
một controller **bỏ qua** app service vẫn trả `200`. Chỉ cột `Status`/`Version` trong `OrdReturns` và
`ReturnStatus`/`ClosureVersion` trong `OrdOrders` mới trả lời *"lệnh bấm có tác dụng thật không"*.

### 32.3 Quyết định **ETO**: **KHÔNG thêm** (`OrderReturnRequestedEto` …)

| Câu hỏi | Trả lời đo được |
|---|---|
| Có ai **nghe** sự kiện của phiếu trả chưa? | **Không.** `grep` toàn repo: **0** khai báo `OrderReturn*Eto`, **0** handler cho phiếu trả. Consumer **duy nhất** liên quan trong `Sales` là `OrderStatusMetricHandler` — nó nghe `OrderStatusChangedEto` |
| Vậy thay đổi trạng thái RMA có **được phát** đi không? | **Có, rồi.** Mọi chuyển dịch của phiếu đều đi qua `Order.ChuyenKetThuc` ⇒ `OrderStatusChangedEto` đã được phát **trong cùng transaction** (qua outbox), kèm `Axis = Closure`, `from/to` và `OrderId`. 📌 Thêm ETO riêng cho phiếu trả là **bản sao thứ hai** của cùng sự thật |
| Thêm bây giờ thì được gì? | **Không gì.** Đúng lập luận đã ghi ở §29.3 #2/§30.3 #1: *sự kiện không có người nghe là tăng bề mặt vô ích* — nó còn **đánh lừa** người đọc tài liệu rằng đã có tích hợp |
| Khi nào **phải** thêm? | Khi có **consumer thật** đầu tiên (email/thông báo khách, WMS, kế toán, `PaymentHub` hoàn tiền tự động). Lúc đó thêm ETO + outbox + inbox idempotent **trong cùng lát cắt với consumer** — không thêm trước |

### 32.4 🐞 Hai phát hiện khi làm phần E — **đã sửa ở §33** (`S14F`, 29/10/2026)

> ✅ **TRẠNG THÁI: ĐÃ ĐÓNG.** Cả hai phát hiện dưới đây (ghi lúc làm phần E, **chưa** sửa khi đó) đã được
> sửa trong lát cắt `S14F` — xem **§33** (§33.1 cho #1, §33.2 cho #2, §33.3 cho test hai chiều, §33.5 cho
> bảng đối chiếu). Cột cuối giữ lại **lý do lọt** của lát cắt E để phiên sau hiểu vì sao 14 ca `S14-E*` không bắt được.

| # | Phát hiện | Hệ quả | Vì sao lọt ở lát cắt E (chưa sửa khi đó) |
|---|---|---|---|
| 1 | `OrderReturnService.NhanHangAsync` tính `GoodsStatus` **chỉ trên các dòng có trong lần gọi** (`ketQua.All(...)`), không so với **toàn bộ** dòng của phiếu | Gọi **lẻ từng dòng** (đủ số cho dòng đó) có thể kết luận `Received` ⇒ phiếu `Received` ⇒ **đơn sang `Returned`** trong khi dòng khác **chưa về**. 📌 UI đã **gửi cả phiếu trong một lần** để không chạm lỗi này, nhưng **API** vẫn mở | UI gửi **cả phiếu** + 14 ca E2E chỉ đi đường đó ⇒ lỗi không lộ; không test nào gọi tập con. Sửa phải đổi hợp đồng entity (`daNhanDuTatCaDong`) + test hai chiều ⇒ tách lát cắt riêng, **không** gộp vào UI |
| 2 | `OrderReturnLine.GhiNhanHang` cho phép `ReceivedQuantity = 0` **kèm** `Disposition` khác `Unset`, nhưng DB có `CHECK CK_OrdReturnLines_Disposition_ChiSauKhiNhan ("Disposition" = 0 OR "ReceivedQuantity" > 0)` | Gọi API với `0` + `Restock` ⇒ entity **nhận**, DB **từ chối** ⇒ `DbUpdateException` → **`500`** (không phải mã nghiệp vụ) | UI đã **chặn ở biên** (`min=1` + pre-check) ⇒ không lộ ra qua màn hình; sửa gốc là guard `Sales:0010` ở domain — quyết định nghiệp vụ, không phải sửa UI |

📌 **Bài học giữ nguyên giá trị:** *"UI chặn"* **không** phải *"hệ thống chặn"* — API vẫn mở, và cả hai lỗi chỉ
lộ khi đi **thẳng API**. Đó là lý do §33 sửa ở **tầng domain** (guard + cờ toàn phiếu) chứ không thêm kiểm ở controller.

### 32.5 ⏳ Còn nợ

| # | Thiếu | Ghi chú |
|---|---|---|
| ~~1~~ | ~~**Trạng thái `PartiallyReturned`** ở cấp đơn~~ ✅ **ĐÃ ĐÓNG 29/10/2026 — `S14H`, xem §35** | BA **đã chốt** (29/10/2026): thêm `ReturnStatus.PartiallyReturned = 6` (**append ở cuối dải**), đúng **2 cạnh** `ReturnApproved → PartiallyReturned → Returned`; **không** thêm `OrderStatus` mới. ✅ Đo hai chiều ở **§35.5/§35.6** (`S14-E12` đổi kỳ vọng + `S14-E21/E22` mới) |
| 2 | **ETO phiếu trả** | Cố ý **không** làm (§32.3) — thêm khi có consumer thật |
| 3 | ~~**Nút HUỶ phiếu trên UI**~~ ✅ **ĐÃ ĐÓNG 29/10/2026 — `S14G`, xem §34** | `HuyAsync` **đã có** trong API/service nhưng màn hình phần E chỉ có **5 hành động theo phạm vi** (duyệt/từ chối/nhận/đóng/hoàn tiền) ⇒ huỷ phiếu **không có lối vào**. ✅ Nay có `POST /TraHang/Huy` + nút **Huỷ phiếu** (ô lý do **bắt buộc**) — **không** đổi API/DTO/quyền |
| 4 | **Hoàn tiền TỰ ĐỘNG** | Vẫn **`Q4` = chỉ ghi nhận** (§28.2); đường gọi cổng là `PAY-001` + lát cắt `S14b` |
| ~~5~~ | ~~**Hai phát hiện §32.4**~~ ✅ **đã sửa 29/10/2026** | `S14F` — xem **§33**: cờ `daNhanDuTatCaDong` tính trên toàn phiếu + guard `Sales:0010` cho `0` + disposition. **Không** đổi schema/`CHECK` |
| 6 | **Replay DLQ** | **Không liên quan** `S14`: replay là nợ của `Messaging`/`XC-005` (`messaging_dlq_replayed_total`), không có luồng RMA nào cần replay riêng |

### 32.6 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.8 | 29/10/2026 | *(agent, session GĐ1 — `S14` phần E)* | **UI RMA**: `/TraHang` (danh sách + 5 hành động theo trạng thái), link từ trang đơn (`Url.Action`), mục menu nhóm Vận hành (`Orders` đọc), neo `[TRAHANG-MAN-HINH]` + `ViewAnchorTests`. **+14 ca E2E** (`S14-E1…E14`) đo HTTP + **DB**: duyệt ⇒ `OrdReturns.Status = 1`/`Version = 1` + đơn `ReturnStatus = 2`/`ClosureVersion = 2`; duyệt lần hai ⇒ `eCommerce:Sales:0010` + DB **không đổi**; nhận hàng 1/2 `Damaged` ⇒ dòng trả `1\|2`, đơn **vẫn** `ReturnApproved`. **ETO: KHÔNG thêm** (không có consumer — chuyển trạng thái RMA đã phát qua `OrderStatusChangedEto`). **0** schema/migration/quyền. Ghi **2 phát hiện** + **5 nợ** (§32.4/§32.5) |

---

## 33. `S14F` — SỬA HAI LỖI NHẬN HÀNG HOÀN (29/10/2026) — *đóng §32.4*

> 🎯 **Phạm vi:** đúng **hai** phát hiện đã ghi ở §32.4. **Không** thêm tính năng, **không** đổi lược đồ,
> migration (**49**), NND (**64**), quyền (**71**), route/DTO, và **không** nới `CHECK` DB.
> 🚫 **Không** sửa test để "cho xanh": ca cũ nào đi qua hành vi nay bị chặn đều được **sửa dữ liệu cho đúng
> hợp đồng mới** (dòng chưa về dùng `0` + `Unset`), và hành vi mới có **ca hai chiều** riêng (§33.3).

### 33.1 Lỗi 1 — `GoodsStatus` chỉ tính trên **tập con** của lần gọi

**Hiện tượng (đọc mã, đúng như §32.4 #1):** `OrderReturn.NhanHang` kết luận
`GoodsStatus = ketQua.All(x => x.SoLuongNhan >= x.Dong.Quantity)`. `ketQua` là **các dòng có trong lần gọi**,
không phải toàn phiếu. ⇒ Gọi API **lẻ từng dòng** (dòng đó đủ số) ⇒ `Received` ⇒ `Status = Received`
⇒ tầng dịch vụ cho **đơn sang `Returned`** trong khi **dòng khác chưa về**.

**Vì sao lọt (đo bằng đọc mã, không suy đoán):**

| Lý do | Bằng chứng |
|---|---|
| UI luôn gửi **cả phiếu trong một lần** | `Views/TraHang/Index.cshtml` render form cho **mọi** dòng; 14 ca `S14-E*` chỉ đi đường đó ⇒ `ketQua` = toàn phiếu ⇒ lỗi **không lộ** |
| Không có test nào gọi **tập con** | `OrderReturnTests` trước `S14F` truyền **mọi** dòng của phiếu trong **một** lần gọi |
| Kết luận nằm **trong entity** nên trông như bất biến | `GoodsStatus` được suy ngay tại chỗ cập nhật dòng ⇒ không ai thấy nó phụ thuộc **tham số đầu vào** |

**Cách sửa — đẩy "sự thật toàn phiếu" về phía có đủ dữ liệu, giữ bất biến ở entity:**

1. **Đổi chữ ký entity** (`OrderReturn.cs`):

   ```csharp
   public void NhanHang(
       string actorType, Guid? actorId,
       IReadOnlyCollection<(OrderReturnLine Dong, int SoLuongNhan, ReturnDisposition XuLy)> ketQua,
       bool daNhanDuTatCaDong,          // 🆕 người gọi PHẢI tính trên TOÀN BỘ dòng của phiếu
       DateTime atUtc)
   ```

2. **Entity KHÔNG tự suy từ `ketQua` nữa:**
   - `daNhanDuTatCaDong = true` ⇒ `GoodsStatus = Received` + `Status = Received` + `ReceivedAtUtc = atUtc`.
   - `false` ⇒ `PartiallyReceived` khi lần gọi có dòng nhận `> 0` **hoặc** phiếu đã `PartiallyReceived`;
     còn lại **giữ `Awaiting`**. 📌 Giữ **đơn điệu**: một lần gọi toàn số `0` (no-op hợp lệ) **không** kéo
     phiếu từ `PartiallyReceived` về `Awaiting`.
   - `Status`/`ReceivedAtUtc` **chỉ** đổi khi `daNhanDuTatCaDong` — nên đơn chỉ có thể sang `Returned` khi
     phiếu thật sự `Received`.

3. **`OrderReturnService.NhanHangAsync` tính cờ trên toàn phiếu:**

   ```csharp
   var dong = await _dongTra.GetListAsync(x => x.ReturnId == id);   // TOÀN BỘ dòng
   // số nhận hiệu lực sau lần gọi = giá trị GhiNhanHang sẽ để lại trên dòng
   var soNhanSau = dong.ToDictionary(x => x.Id, x => x.ReceivedQuantity);
   foreach (var (d, soLuong, _) in capNhat)
       if (soLuong > 0) soNhanSau[d.Id] = soLuong;      // 0 + Unset = no-op ⇒ giữ số đã có
   var daNhanDuTatCaDong = dong.Count > 0 && dong.All(x => soNhanSau[x.Id] >= x.Quantity);
   phieu.NhanHang(..., capNhat, daNhanDuTatCaDong, at);
   ```

   🔒 **Giữ nguyên:** chỉ `Status == Approved` mới nhận; chỉ chuyển đơn sang `Returned` khi phiếu `Received`;
   `OrdReturnHistory` ghi `Goods`/`Lifecycle` khi trạng thái **đổi** (không ghi dòng `from = to`).

### 33.2 Lỗi 2 — `ReceivedQuantity = 0` + `Disposition ≠ Unset` ⇒ `CHECK` DB ném ⇒ API `500`

**Hiện tượng (đọc mã + `CHECK`):** `OrderReturnLine.GhiNhanHang` chỉ chặn `xuLy == Unset`; nó **nhận**
`(0, Restock)`, gán `ReceivedQuantity = 0`, `Disposition = Restock`. DB có
`CK_OrdReturnLines_Disposition_ChiSauKhiNhan ("Disposition" = 0 OR "ReceivedQuantity" > 0)` ⇒
`DbUpdateException` ⇒ API trả **`500`** thay vì mã nghiệp vụ `eCommerce:Sales:0010`.

**Vì sao lọt:** UI đã chặn ở biên (`min=1` + pre-check) nên **không lộ qua màn hình**; 14 ca `S14-E*` đều gửi
số nhận `≥ 1`; test entity cũ chỉ kiểm `Unset` với số `> 0`. Lỗi chỉ xuất hiện khi gọi **thẳng API** với `0` +
disposition — đúng đường mà §32.4 #2 đã chỉ ra.

**Cách sửa — guard ở tầng domain, TRƯỚC khi chạm DB:**

| Đầu vào | Hành vi mới |
|---|---|
| `soLuongNhan == 0` + `xuLy != Unset` | **NÉM** `BusinessException(Sales:0010)` với `lyDo = "Nhận 0 thì KHÔNG được chọn cách xử lý (bỏ trống = không nhận dòng này)."` |
| `soLuongNhan == 0` + `xuLy == Unset` | **No-op hợp lệ**: không ném, **giữ nguyên** `ReceivedQuantity`/`Disposition` hiện tại (không xoá số đã nhận ở lần trước) |
| `soLuongNhan > 0` + `xuLy == Unset` | Vẫn **NÉM** như cũ ("Đã nhận hàng ⇒ phải chọn cách xử lý") |
| ngoài `[0, Quantity]` | Vẫn **NÉM** như cũ |

🔒 **Không** nới `CHECK` DB: ràng buộc `CK_OrdReturnLines_Disposition_ChiSauKhiNhan` **giữ nguyên** (migration
vẫn **49**) — nó là hàng rào cuối, và từ nay domain **không** tạo ra dữ liệu vi phạm nó nữa.

### 33.3 Test hai chiều

**Ca mới** (`OrderReturnTests`, 4 ca):

| Ca | Chiều | Khẳng định |
|---|---|---|
| `NhanHang__tung_dong__chi_Received_khi_TOAN_BO_dong_da_ve` | ✅ dương tính | phiếu 2 dòng × 2: nhận dòng 1 (2) với `daNhanDuTatCaDong = false` ⇒ `PartiallyReceived` · `Approved` · `ReceivedAtUtc = null`; nhận dòng 2 với `true` ⇒ `Received` · `Status = Received` · có mốc |
| `NhanHang__KHONG_duoc_ket_luan_Received_khi_chi_nhan_lai_dong_da_du` | 🚫 âm tính (đúng lỗi cũ) | sau lần 1, lần 2 **chỉ gửi dòng đã đủ 2/2** với `false` ⇒ **vẫn** `PartiallyReceived`/`Approved`, **không** `Received` |
| `GhiNhanHang__nhan_0__kem_disposition_NEM_0010__truoc_khi_cham_DB` | 🚫 âm tính | `0` + `Restock`/`Damaged`/`ReturnToSupplier` ⇒ **NÉM** `Sales:0010`; dòng **không** đổi (`0`/`Unset`) |
| `GhiNhanHang__nhan_0_va_Unset__no_op_hop_le__giu_nguyen_so_da_nhan` | ✅ dương tính | `0` + `Unset` không ném; sau khi đã nhận `1/Restock` thì no-op **không** xoá `1`/`Restock` |

**Ca cũ:** giữ nguyên hành vi, cập nhật chữ ký `NhanHang` (thêm cờ) — riêng ca "nhận một phần" đổi dòng
chưa về từ `0 + Damaged` sang `0 + Unset` (đúng hợp đồng mới: `0` + disposition **phải** ném). Đây **không**
phải nới lỏng: chính ca âm tính mới khẳng định `0 + Damaged` bị chặn.

### 33.4 ✅ Bằng chứng đo được

| Phép đo | Kết quả |
|---|---|
| Unit | **1612 → 1616** (+4 ca `S14F`) · riêng `OrderReturnTests`: **20/20** |
| Integration | **87** (không đổi — không chạm lược đồ) |
| E2E (HTML thật) | **159/159** (không đổi — `S14-E12` vẫn `Approved\|PartiallyReceived`, nay đúng vì cờ tính trên toàn phiếu) |
| Migration / NND / quyền | **49 · 64 · 71** — **không đổi**; `CHECK` **không** bị nới |
| Cổng đầy đủ | **exit 0 · 483.6s · 15/15 bước** (đo trên cây có 2 lỗi đã sửa; hai cổng tài liệu chạy lại sau khi điền số: mermaid **0 lỗi**, link **0 chết**) |

### 33.5 ✅ §32.4 đã đóng

| # | Phát hiện §32.4 | Trạng thái |
|---|---|---|
| 1 | `GoodsStatus` tính trên tập con của lần gọi | ✅ **ĐÃ SỬA** — cờ `daNhanDuTatCaDong` tính trên **toàn bộ** dòng; entity không suy từ `ketQua` (§33.1) |
| 2 | `0` + disposition ⇒ `CHECK` DB ⇒ `500` | ✅ **ĐÃ SỬA** — guard `Sales:0010` **trước** DB; `0` + `Unset` là no-op (§33.2) |

📌 **Không** còn phát hiện nào trong §32.4 ở trạng thái "chưa sửa". Nợ **khác** của `S14` vẫn nguyên và
**không** bị lát cắt này đóng: `PartiallyReturned` cấp đơn (`§32.5 #1`, cần BA) · ETO (`§32.5 #2`, cố ý không
thêm) · nút huỷ phiếu trên UI (`§32.5 #3` — ✅ **đóng ở §34**, `S14G`, 29/10/2026) · hoàn tiền tự động (`§32.5 #4`).

### 33.6 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.9 | 29/10/2026 | *(agent, session GĐ1 — `S14F`)* | **Sửa 2 lỗi nhận hàng** đã ghi ở §32.4: (1) `NhanHang` nhận cờ `daNhanDuTatCaDong` do service tính trên **toàn bộ** dòng của phiếu — `Status`/`ReceivedAtUtc` chỉ đổi khi đủ, đơn chỉ sang `Returned` khi phiếu `Received`; (2) `GhiNhanHang` **NÉM** `Sales:0010` khi `0` + disposition (trước DB), `0` + `Unset` là no-op. **+4 unit** (hai chiều); **0** schema/migration/NND/quyền; `CHECK` **không** nới. §32.4 **đã đóng** (§33.5) |

---

## 34. `S14G` — NÚT HUỶ PHIẾU TRẢ TRÊN UI (29/10/2026) — *đóng §32.5 #3*

> 🎯 **Phạm vi — ĐÚNG MỘT VIỆC:** thêm **lối vào UI** cho hành động **HUỶ phiếu trả** (`HuyAsync` đã có trong
> hợp đồng từ `S14B`, §29.1 #6) và **đo hai chiều bằng HTTP + DB**.
>
> 🔒 **Không đổi:** lược đồ · migration (**50**) · NND (**64**) · quyền (**72**) · route/DTO của API RMA ·
> `HuyAsync`/`OrderReturn.Huy`. 🚫 **Không** thêm `PartiallyReturned` (vẫn là nợ cần BA — §32.5 #1).

### 34.1 Đã làm

| # | Thành phần | Nội dung |
|---|---|---|
| 1 | **`TraHangController.Huy`** (`src/eCommerce.Web/Controllers/`) | `POST /TraHang/Huy` với `[ValidateAntiForgeryToken]` ⇒ `IOrderReturnAppService.HuyAsync(id, LyDoTraHangInput)`. 🚨 Bắt `BusinessException` và hiện **đúng mã** (`eCommerce:Sales:0010` khi sai guard, `eCommerce:Lock:0001` khi quá hạn giành khoá) — **không** để thành `500`, và **không** có nhánh bắt-rồi-ghi-tiếp. 📌 Lý do kiểm **cùng ngưỡng** với DTO (`3…512`) ở biên UI để người dùng nhận câu giải thích, **không** nhận `500` từ validation interceptor |
| 2 | **`Views/TraHang/Index.cshtml`** | Nút **Huỷ phiếu** + ô **lý do (bắt buộc, `minlength=3`)**. 🔒 Điều kiện hiện nút **chép đúng guard của entity**: `Status ∈ {Requested, Approved}` **và** `GoodsStatus ∉ {Received, PartiallyReceived}` — phiếu đã nhận hàng **không** huỷ được (phải nhận đủ rồi đóng). 📌 Nút ẩn theo `IAuthorizationService` với **đúng quyền của `HuyAsync`** (`Orders.ReturnRequest` — *rút yêu cầu của mình*, không phải quyền duyệt); **app service vẫn là nơi cưỡng chế**, ẩn nút không phải bảo vệ |
| 3 | **Neo & lưới test** | `[TRAHANG-MAN-HINH]` **giữ nguyên** (không đổi anchor); view vẫn dùng `asp-action` (không `href` viết cứng — `MenuDieuHuongTests` cấm) |
| 4 | **`S14` trong `tools/kiem-e2e.ps1`** | **+6 ca** `S14-E15…E20` + **bộ dữ liệu probe riêng** (`b0…b3`, `ReturnNumber = K97E2E-RT-HUY-001`) để **không** đụng 14 ca cũ (phiếu `fd` phải giữ `Approved|PartiallyReceived` cho `S14-E12`). 🔑 Gieo **đúng trạng thái sau khi tạo phiếu**: dòng đơn `ReturnedQuantity = 2` (**đã giữ chỗ** — `TaoPhieuAsync` gọi `OrderLine.TangTra`) ⇒ phép đo `GiamTra` mới có nghĩa. 🔒 Dọn trong `finally`: history → dòng trả → phiếu → dòng đơn → đơn, **đếm lại = 0** |

### 34.2 ✅ Bằng chứng đo được — HAI CHIỀU (HTTP thật + DB thật)

| Ca | Chiều | Đo cái gì | Kết quả |
|---|---|---|---|
| `S14-E15` | ✅ dương tính | Phiếu `Requested` ⇒ HTML có **nút Huỷ** + ô **lý do bắt buộc**; DB dòng đơn **đang giữ chỗ** | `HTTP 200` · `ReturnedQuantity = 2` |
| `S14-E16` | 🚫 âm tính (guard UI) | Phiếu **đã nhận hàng** (`Approved\|PartiallyReceived`) ⇒ **KHÔNG** có nút Huỷ | nút vắng mặt — *không mời bấm vào chỗ chắc chắn lỗi* |
| `S14-E17` | ✅ dương tính | `POST /TraHang/Huy` (token thật + lý do) ⇒ **DB** `OrdReturns.Status` | `3` (**Cancelled**) · `Version = 1` |
| `S14-E18` | ✅ dương tính (đối xứng `GiamTra`) | Cùng lệnh ⇒ **DB dòng đơn** `OrdOrderLines.ReturnedQuantity` | `2 → 0` (**trả lại chỗ đã giữ**) |
| `S14-E19` | 🚫 âm tính | Huỷ **lần hai** ⇒ trang hiện **đúng mã**, không `500` | HTML có `eCommerce:Sales:0010` · `HTTP 200` |
| `S14-E20` | 🚫 âm tính | 🚨 Guard **không bị nuốt**: sau lần hai **không ghi gì** | `Status = 3` · `ReturnedQuantity = 0` (vẫn vậy) |

### 34.3 🔑 Vì sao phải đo **cột dòng đơn**, không chỉ cột phiếu

`HuyAsync` không chỉ đổi trạng thái: nó gọi `OrderReturnService.TraLaiDaGiuAsync` ⇒ `OrderLine.GiamTra(số lượng)`
— **đối xứng** với `TangTra` lúc tạo phiếu (§29.1 #3). 🔒 Nếu controller (hoặc một bản sửa sau này) chỉ
`UPDATE OrdReturns SET Status = 3` mà **bỏ qua** đường dịch vụ thì:

- cột `Status` **vẫn đúng** ⇒ mọi ca chỉ đọc phiếu đều **XANH**;
- nhưng `ReturnedQuantity` **vẫn = 2** ⇒ số hàng đó bị **khoá vĩnh viễn** khỏi mọi phiếu trả sau (trả vượt bị
  chặn bởi `ADR-11` dù thực tế **chưa** trả) — một lỗi **im lặng** đúng loại đã gặp ở `SAL-005`/`S13`.

📌 Vì vậy `S14-E18` khẳng định **cột dòng đơn** = `0`, và `S14-E20` khẳng định nó **không bị trừ hai lần** (nếu
`GiamTra` chạy lại, `ReturnedQuantity` sẽ **âm** — `CHECK` của DB cũng chặn, nhưng ta không để chạm tới `500`).

### 34.4 ✅ Đo cổng cuối (cây đã sửa)

| Phép đo | Kết quả | Ghi chú |
|---|---|---|
| E2E (HTML thật) | **159 → 165** (+6 ca `S14-E15…E20`) | `tools/kiem-e2e.ps1` |
| Unit | **1627** (không đổi) | view/controller **không** thêm unit — hành vi đo bằng HTTP như phần E |
| Integration | **90** (không đổi) | không chạm lược đồ |
| Migration / NND / quyền | **50 · 64 · 72** — **không đổi** | không thêm bảng/cột/quyền |
| Cổng đầy đủ | **exit 0 · 397.2s · 15/15 bước** | `pwsh -File tools\kiem-tat-ca.ps1 -DayDu` |
| Hai cổng tài liệu | mermaid **0 lỗi** · link **0 chết** | chạy lại sau khi điền số |
| Dọn dẹp probe | `OrdReturns/OrdReturnLines/OrdReturnHistory/OrdOrders` của **cả hai** bộ GUID (`f9…fe` và `b0…b3`) = **0** | in ra ở `DON DEP (S14)` + `DON DEP (S14G)` |

### 34.5 Quyết định & giới hạn (ghi rõ, **không** nói là đã xong)

| # | Nội dung | Trạng thái |
|---|---|---|
| 1 | **Quyền của nút huỷ** | `Orders.ReturnRequest` — **không** thêm quyền mới, **không** dùng nhầm `ReturnApprove` (huỷ là *rút yêu cầu*, không phải *quyết định thay khách*). 📌 Hệ quả: người **duyệt** mà thiếu `ReturnRequest` sẽ **không** thấy nút — đúng ý đồ tách nhiệm (`BR-013`) |
| 2 | **Huỷ khi đã duyệt** | **Cho phép** (`Huy` nhận `Requested` **và** `Approved`) — UI cũng hiện ở cả hai trạng thái, nhưng **chặn** khi đã nhận hàng (kể cả một phần) |
| 3 | **Đơn hàng có đổi trục kết thúc không** | **Không** — `HuyAsync` không gọi `Order.ChuyenKetThuc` (chưa có cạnh `ReturnRequested → Open`); phiếu huỷ nghĩa là *"yêu cầu này không hiệu lực"*, đơn vẫn tạo được phiếu trả khác (§29 ghi rõ). 📌 *Ảnh chụp `S14G`, **lỗi thời** theo `D-135`/F16: code hiện không đưa trục 4 về `Open` nên đơn kẹt `ReturnRequested` và phiếu thứ hai NÉM `Order:0001`; đích là 2 cạnh `→ Open` (ADR-11, §3.1 #4/#5).* |
| 4 | **`PartiallyReturned`** | 🚫 **Vẫn nợ** — cần BA chốt hợp đồng API (§32.5 #1, `SAL-003` §16) |
| 5 | **Hoàn tiền tự động** | 🚫 **Vẫn nợ** — `Q4` = chỉ ghi nhận (§32.5 #4) |

> 🆕 **Cập nhật 29/10/2026 — `S14H`, xem §35:** dòng **4** ở trên **ĐÃ ĐÓNG**. `ReturnStatus.PartiallyReturned = 6`
> đã có (append ở cuối dải · **đúng 2 cạnh** `ReturnApproved → PartiallyReturned → Returned` · **không** `OrderStatus`
> mới). 📌 Bảng này là **ảnh chụp `S14G`** — **giữ nguyên** để truy vết, không viết lại lịch sử; nguồn chuẩn là **§35**.

### 34.6 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.0 | 29/10/2026 | *(agent, session GĐ1 — `S14G`)* | **Nút HUỶ phiếu trên UI** (đóng **§32.5 #3**): `POST /TraHang/Huy` (token chống giả mạo, bắt `BusinessException` ⇒ hiện **đúng mã**, không `500`, không ghi tiếp) + nút **Huỷ phiếu** chỉ hiện ở `Requested\|Approved` **và chưa nhận hàng**, kèm **ô lý do bắt buộc**; ẩn/hiện theo `Orders.ReturnRequest` nhưng **app service cưỡng chế**. **+6 ca E2E** (`S14-E15…E20`) đo **hai chiều**: huỷ ⇒ `OrdReturns.Status = 3` **và** `OrdOrderLines.ReturnedQuantity 2 → 0` (đối xứng `GiamTra`); huỷ lần hai ⇒ `eCommerce:Sales:0010` + DB **không đổi**; phiếu đã nhận hàng **không** có nút. **0** schema/migration/NND/quyền. |

---

## 35. `S14H` — TRẠNG THÁI `PartiallyReturned` (chốt BA 29/10/2026) — *đóng §32.5 #1*

> 🎯 **Phạm vi — ĐÚNG MỘT VIỆC:** thêm trạng thái **trả một phần** cho **trục kết thúc của ĐƠN**
> (`OrderStatus`? **không** — xem §35.4) khi phiếu trả mới nhận **một phần** hàng hoàn.
>
> 🔒 **Không đổi:** lược đồ · migration (**50**) · NND (**64**) · quyền (**72**) · route/DTO · ETO ·
> bảng `OrderReturn`/`OrderReturnLine`/`GoodsStatus`. 🚫 **Không** thêm `OrderStatus` mới, **không** thêm cạnh
> tắt, **không** nới `CHECK` DB.

### 35.1 Quyết định của BA (29/10/2026)

| # | Quyết định | Lý do (ghi để phiên sau không mở lại) |
|---|---|---|
| 1 | **Thêm** trạng thái `PartiallyReturned` cho trục kết thúc của đơn | Trước lát cắt này, **nhận một phần** để đơn đứng nguyên `ReturnApproved` ⇒ *"đã trả một phần"* **không đọc được ở đâu**; báo cáo và UI đều nói *"chưa trả gì"* — sai sự thật vận hành (nợ đã ghi ở `SAL-003`/`INV-001`) |
| 2 | **Append ở CUỐI dải** (giá trị `6`), **không** đổi số giá trị cũ | `OrdOrders.ReturnStatus` lưu **số** (`int`). Đổi số của `Returned`/`Cancelled` = **diễn giải lại toàn bộ lịch sử** (đơn *"đã trả xong"* đọc thành *"trả một phần"*) — **sai dữ liệu không có lỗi nào**. Đây là luật đã có cho `StockMovementType` (`INV-001` ADR-04) |
| 3 | **Không** thêm `OrderStatus` tổng thể | `OrderStatus` là **giá trị SUY RA** (`SAL-003` D2). Thêm một giá trị cho *mức trả hàng* là **trục thứ 5 trá hình** (BR-003 cấm). Chi tiết + hệ quả đọc: **§35.4** |
| 4 | **Không** đổi `OrderReturn.GoodsStatus` | Nó **đã** có `PartiallyReceived` từ `S14` — hai trục khác nhau: `GoodsStatus` = *phiếu trả*, `ReturnStatus` = *đơn*. Gộp lại là lặp lỗi "một enum hai nghĩa" (`SAL-003` D3) |
| 5 | **Không** migration | Cột đã là `int`; enum thêm giá trị **không** đổi kiểu, **không** đổi `CHECK` (DB không ràng buộc dải `ReturnStatus`) |

**Giá trị enum sau `S14H`** (`src/eCommerce.Domain.Shared/Enums.cs`) — **cột số là bất biến:**

| Tên | Số | Hấp thụ? | Ghi chú |
|---|---|---|---|
| `Open` | 0 | ✖ | chưa có yêu cầu trả |
| `ReturnRequested` | 1 | ✖ | khách/sàn yêu cầu trả |
| `ReturnApproved` | 2 | ✖ | đã duyệt trả |
| `ReturnRejected` | 3 | ✅ | từ chối trả |
| `Returned` | 4 | ✅ | **đã trả xong** |
| `Cancelled` | 5 | ✅ | đã huỷ đơn |
| 🆕 `PartiallyReturned` | **6** | ✖ | **đã nhận một phần** — còn đi tiếp được `→ Returned` |

### 35.2 Hai cạnh thêm vào máy trạng thái — **đúng 2, không cạnh tắt**

`OrderStateMachine.Canh` (`modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs`):

| # | Từ → Sang | Ai được chuyển | Guard (điều kiện cho phép) | Nếu sai |
|---|---|---|---|---|
| 31 | `ReturnApproved` → `PartiallyReturned` | Nhân viên kho (nhận hàng hoàn, qua `OrderReturnService`) | Phiếu `Approved` **và** `GoodsStatus = PartiallyReceived` **và** đơn đang `ReturnApproved` | **`0001`** |
| 32 | `PartiallyReturned` → `Returned` | Nhân viên kho · Job | Phiếu `Received` (**đã nhận đủ toàn bộ dòng** của phiếu) | **`0001`** / **`0006`** nếu đơn đã kết thúc khác |

**Cạnh CỐ Ý KHÔNG thêm (và vì sao):**

| Cạnh bị loại | Vì sao |
|---|---|
| `Open` / `ReturnRequested` → `PartiallyReturned` | Chưa duyệt trả thì **chưa thể** có hàng về. Hàng về trước khi duyệt là **sai quy trình** ⇒ phải chặn, không hợp thức hoá bằng một cạnh |
| `PartiallyReturned` → `Cancelled` | **Đã nhận hàng** thì không huỷ (hàng đã ra khỏi kho ⇒ phải TRẢ HÀNG bằng chứng từ, cấm xoá bút toán). `Order.HuyDon` cũng chặn vì `FulfillmentStatus ≠ Pending` |
| `PartiallyReturned` → `PartiallyReturned` | **Cạnh tự thân là vô nghĩa** (`from = to`): `Order.Chuyen` ném **`0001`**; nhận thêm một phần nữa **không** làm trạng thái đơn đổi ⇒ chỗ gọi phải **bỏ qua**, không gọi |
| `PartiallyReturned` → `Open`/`ReturnRequested` | **Chỉ tiến, không lùi** (`SAL-003` §3): lùi nghĩa là *"hàng đã về lại thành chưa về"* |

### 35.3 `OrderReturnService.NhanHangAsync` — **một chỗ quyết định**

Sau khi entity xác định `Status`/`GoodsStatus` của **phiếu**, tầng dịch vụ đồng bộ **trục kết thúc của đơn**
qua `Order.ChuyenKetThuc` (máy trạng thái, **không** gán tay):

| Phiếu sau khi nhận | Đơn trước | Hành vi (mã `ReasonCode`) |
|---|---|---|
| `Status = Received` (nhận **đủ**) | `ReturnApproved` | `ChuyenKetThuc(Returned)` — `DA_TRA` · `ClosureVersion +1` |
| `Status = Received` (nhận **đủ**) | `PartiallyReturned` | `ChuyenKetThuc(Returned)` — `DA_TRA` (cạnh `S14H` thứ hai) |
| `Status = Received` (nhận **đủ**) | đã `Returned` | **không gọi** — trạng thái **không đổi** (không có cạnh tự thân) |
| `Status = Approved`, `GoodsStatus = PartiallyReceived` | `ReturnApproved` | `ChuyenKetThuc(PartiallyReturned)` — `NHAN_MOT_PHAN` · `ClosureVersion +1` |
| `Status = Approved`, `GoodsStatus = PartiallyReceived` | `PartiallyReturned` | **không gọi** — nhận **thêm** một phần nữa **không** đổi trạng thái đơn |
| bất kỳ | `Open`/`ReturnRequested`/`ReturnRejected`/`Cancelled` | **NÉM** `0001`/`0006` — dữ liệu lệch, **không nuốt** |

🔒 **Không viết tay lịch sử:** `Order.ChuyenKetThuc` tự thêm **đúng một** `OrdStatusHistory` (`Axis = Closure`,
`VersionAfter` của trục) **và** phát `OrderStatusChangedEto` qua **outbox cùng transaction** — lát cắt này
**không** tạo bản ghi thứ hai, không thêm ETO mới.
📌 **Chỉ chuyển khi trạng thái THỰC SỰ đổi:** hàm nội bộ `ChuyenDonAsync` trả về ngay khi `don.ReturnStatus`
đã bằng trạng thái đích — nếu không, lần *"nhận thêm một phần"* thứ hai sẽ gọi cạnh tự thân và **NÉM `0001`**
dù nghiệp vụ **hợp lệ**.

### 35.4 Vì sao **KHÔNG** có `OrderStatus` mới — người đọc phải hiểu đúng

`Order.Status` **không phải** nguồn sự thật: nó được **suy ra** từ 4 trục (`SAL-003` D2/§4.2,
`OrderStateMachine.TinhTrangThaiSuyRa`). Với `S14H`:

- Hàm suy ra **không đổi một dòng nào**; `PartiallyReturned` **không** phải nhánh mới.
- Đơn đã `Delivered` + `ReturnStatus = PartiallyReturned` ⇒ `Status = Completed`.
- 🔑 Câu đúng để đọc: **"đơn vẫn `Completed` nhưng trục kết thúc đã `PartiallyReturned`"** — *"đã trả một
  phần"* **chỉ** đọc được ở `ReturnStatus` (và ở `OrderReturn.GoodsStatus` nếu nhìn phiếu), **không** đọc ở
  `Status`.
- 📌 Vì sao **không** thêm `OrderStatus.PartiallyReturned`: (a) nó phá luật *"`Status` là giá trị suy ra"*;
  (b) `OrderStatus` gộp 4 trục ⇒ thêm giá trị là **trục thứ 5 trá hình** (BR-003); (c) client cũ đang so
  `Status == Completed` để biết *"đơn đã giao"* sẽ **đỏ** nếu ta đổi nó.

Bất biến này được khoá **hai chỗ**: unit test (bảng `InlineData` + ca `S14H` khẳng định `OrderStatus.Completed`)
và **E2E đo cột `OrdOrders.Status` = `4`** ngay lúc `ReturnStatus = 6` (§35.6).

### 35.5 Test hai chiều

**`test/eCommerce.Tests/Domain/OrderStateMachineTests.cs` — +7 ca** (gồm 2 ca `[Theory]`):

| Ca | Chiều | Khẳng định |
|---|---|---|
| `Tra_mot_phan__ReturnApproved_sang_PartiallyReturned__hop_le__va_KHONG_doi_OrderStatus_tong_the` | ✅ dương tính | đi đúng đường `Delivered → ReturnRequested → ReturnApproved → PartiallyReturned`; `ToStatus = 6`; `ClosureVersion = 3`; **đúng MỘT** dòng lịch sử `Closure`; `OrderStatus` **vẫn `Completed`**; `LaHapThu = false` |
| `Tra_mot_phan__PartiallyReturned_sang_Returned__hop_le__roi_MOI_hap_thu` | ✅ dương tính | `PartiallyReturned → Returned` hợp lệ ⇒ `OrderStatus.Returned`, `ClosureVersion = 4`; **`Returned` mới hấp thụ** — lùi về `PartiallyReturned` ⇒ **`0006`** |
| `Tra_mot_phan__KHONG_mo_tu_truoc_khi_duyet__NEM_0001` (2 ca: `Open`, `ReturnRequested`) | 🚫 âm tính | `Open`/`ReturnRequested → PartiallyReturned` **NÉM `0001`**; trạng thái + lịch sử **không đổi** |
| `Tra_mot_phan__tu_chuyen_sang_chinh_minh__NEM_0001` | 🚫 âm tính | `PartiallyReturned → PartiallyReturned` **NÉM `0001`** (`from = to`); `ClosureVersion` + số dòng lịch sử **không đổi** |
| `Tra_mot_phan__KHONG_huy_duoc__va_KHONG_phai_trang_thai_hap_thu` | 🚫 âm tính + phân biệt | `PartiallyReturned → Cancelled` **NÉM `0001`**, `IsCancelled = false`; `LaHapThu` = **false** cho `PartiallyReturned` và **true** cho `Returned`/`Cancelled` |
| `Ham_suy_ra_DerivedStatus__dung_cho_moi_to_hop` **+1 `InlineData`** | ✅ dương tính | `(Delivered, PartiallyReturned, false) ⇒ OrderStatus.Completed` — khoá luật *"không có `OrderStatus` mới"* |

**`test/eCommerce.Tests/Sales/OrderReturnTests.cs`** — **không đổi ca nào**; các ca **đã có** khoá đúng tầng entity
(tầng này **không** biết `Order`):
`NhanHang__chi_tu_Approved__va_hai_trang_thai_dung_dan` (nhận một phần ⇒ `GoodsStatus = PartiallyReceived`,
phiếu **vẫn** `Approved`) · `NhanHang__du_hang__Received_va_co_moc` (nhận đủ ⇒ `Received` + `ReceivedAtUtc`) ·
`NhanHang__tung_dong__chi_Received_khi_TOAN_BO_dong_da_ve` (`S14F`). 🔒 Việc **đơn chuyển `PartiallyReturned`**
là hành vi **tầng dịch vụ** ⇒ đo ở **E2E** (§35.6), đúng chỗ nó xảy ra.

### 35.6 E2E — đo **DB thật** (`tools/kiem-e2e.ps1`, khối `S14`)

| Ca | Chiều | Đo cái gì | Kết quả |
|---|---|---|---|
| `S14-E11` | ✅ (giữ nguyên) | POST nhận 1/2 qua form thật ⇒ `OrdReturnLines` | `1\|2` |
| `S14-E12` | ✅ **ĐỔI KỲ VỌNG** | Nhận **một phần** ⇒ `OrdReturns.Status\|GoodsStatus` **và** `OrdOrders.ReturnStatus\|ClosureVersion\|Status` | `1\|1` · đơn **`6\|3\|4`** — trước đây ca này khẳng định `2` (đơn đứng yên) |
| `S14-E21` 🆕 | ✅ dương tính | **HTML thật** `/DonHang/ChiTiet/<đơn>` phải in **chuỗi** `PartiallyReturned` (không phải số `6`) | khớp |
| `S14-E22` 🆕 | ✅ dương tính (nhận nốt) | POST nhận **nốt** 2/2 ⇒ phiếu `Status\|GoodsStatus` **và** đơn `ReturnStatus\|ClosureVersion\|Status` | phiếu `4\|2` · đơn **`4\|4\|6`** |

🔒 **Đo bằng `Invoke-Psql`, KHÔNG tin HTML** cho các khẳng định trạng thái (HTML chỉ dùng cho ca `E21` về **cách
in** giá trị). 📌 `S14-E22` khẳng định **cả hai** đầu: phiếu `Received` **và** đơn `Returned` — nếu ai sửa
`NhanHangAsync` chỉ đổi phiếu mà quên đơn (hoặc ngược lại) thì ca này **đỏ**.
📌 Dọn trong `finally`: `OrdReturnHistory` → `OrdReturnLines` → `OrdReturns` → outbox/inbox theo GUID đơn →
`OrdOrderLines` → `OrdOrders`; **đếm lại = 0** (`DON DEP (S14)`) — gồm cả sự kiện outbox do hai chuyển dịch mới.

### 35.7 Ảnh hưởng API/UI — **thêm ở cuối ⇒ tương thích ngược**

| Bề mặt | Ảnh hưởng |
|---|---|
| `OrdOrders.ReturnStatus` (cột `int`) | Thêm **một** giá trị `6`. **Không** đổi số của `0…5` ⇒ dữ liệu lịch sử **đọc y hệt** trước |
| Client cũ đọc **số** | Vẫn hiểu đủ `0…5`; gặp `6` thì rơi vào nhánh mặc định của họ — **không** có giá trị nào **đổi nghĩa**, nên không diễn giải sai dữ liệu cũ. Client mới thấy thêm **một** giá trị |
| Client đọc **tên** (JSON enum-as-string / HTML) | Thấy thêm `PartiallyReturned`; không tên nào bị đổi |
| `OrderReturnDto.Status`/`GoodsStatus` | **Không đổi** — là **chuỗi** của trạng thái **phiếu** (`Requested…Closed` / `Awaiting…NotReturned`), không phải trục đơn |
| `OrderStatusDto` / `Order.Status` | **Không đổi** — xem §35.4: không có `OrderStatus` mới |
| `/TraHang` (UI RMA) | In `Status`/`GoodsStatus` **dạng chuỗi** ⇒ **không** phải sửa mã. 🔒 Nút **Huỷ phiếu** giữ **đúng guard của entity** `OrderReturn.Huy`: `Status ∈ {Requested, Approved}` **và** `GoodsStatus ∉ {Received, PartiallyReceived}` ⇒ **không** mời bấm huỷ khi đã nhận một phần (đã kiểm ở `S14-E16`) |
| `/DonHang/ChiTiet` | In `@Model.ReturnStatus` **dạng chuỗi** ⇒ giá trị mới **tự hiện** (đo ở `S14-E21`) |
| Route / DTO / quyền / ETO | **0 thay đổi** |

### 35.8 Đo cổng cuối (cây đã sửa)

| Phép đo | Kết quả | Ghi chú |
|---|---|---|
| Unit | **1627 → 1634** (+7 ca `S14H`) | `OrderStateMachineTests`; `OrderReturnTests` **không đổi** |
| Integration | **90** (không đổi) | không chạm lược đồ |
| E2E (HTML thật) | **165 → 167** (`S14-E12` đổi kỳ vọng + `S14-E21/E22` mới) | `tools/kiem-e2e.ps1` |
| Migration / NND / quyền / chỗ quét | **50 · 64 · 72 · 99** — **không đổi** | enum thêm giá trị, **không** migration |
| Cổng đầy đủ | **exit 0 · 389.7s · 15/15 bước** | `pwsh -File tools\kiem-tat-ca.ps1 -DayDu` |
| Hai cổng tài liệu | mermaid **0 lỗi** · link **0 chết** | chạy lại sau khi điền số |
| Dọn dẹp probe | `DON DEP (S14)` + `DON DEP (S14G)` = **0** — gồm **outbox/inbox** của đơn probe | in ra ở cuối bước ⑧ |

### 35.9 Lịch sử thay đổi (bổ sung)

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v1.1 | 29/10/2026 | *(agent, session GĐ1 — `S14H`)* | **Trạng thái `PartiallyReturned`** cho trục kết thúc của ĐƠN (đóng **§32.5 #1**, BA chốt 29/10/2026): `ReturnStatus.PartiallyReturned = 6` (**append ở cuối dải**, số cũ **không** đổi) · **đúng 2 cạnh** `ReturnApproved → PartiallyReturned` và `PartiallyReturned → Returned` (không cạnh tắt, không cạnh tự thân, **không** hấp thụ) · `NhanHangAsync` chuyển đơn **chỉ khi trạng thái thực sự đổi** (nhận thêm một phần ⇒ không gọi; nhận đủ ⇒ `Returned`) · **KHÔNG** thêm `OrderStatus` (đơn vẫn `Completed` — ghi rõ trong mã + §35.4) · **+7 unit** (hai chiều) · **+2 E2E** (`S14-E21/E22`) + **đổi kỳ vọng `S14-E12`** ⇒ **167 ca** · **0** schema/migration/NND/quyền/route/DTO/ETO. |
| v1.2 | 21/11/2026 | *(BA, WP-14)* | Đối chiếu mô hình Nhanh (bảng ngay dưới); thêm BR-023, TC-37/38, F14, Q11–Q13; sửa hiện trạng §0 và `F1–F12` theo code đo 21/11/2026 |
| v1.3 | 21/11/2026 | *(BA, WP-14)* | Áp `D-132`/`D-133`/`D-134`: `Q11` — hàng lỗi ghi cặp `CustomerReturn` + `DamagedIn` nguyên tử (BR-011/012, Post-Condition, Basic Flow bước 9, TC-34, F6); `Q12` — ghi sổ khách ở `→ Delivered` + cột `CustomerLedgerPostedAtUtc` (BR-023, §5, §7.4, §11, TC-38, F15); `Q13` — số lượng giữ `int` tới gói đơn số lẻ (§3.2, §5, §11, TC-39, F14). Q11–Q13 → Closed |
| v1.4 | 21/11/2026 | *(BA, WP-14)* | Sửa theo DOCREV vòng 1 (`docs/reviews/SAL-006-docreview.md`): ADR-11/§3.1/§8.3 — một đơn tối đa một phiếu đang mở (Q14); BR-005 công thức `RefundAmount` (F18, Q15); BR-012/§7.3 nhận nhiều đợt (F17, Q16); ADR-06/§7.1 nhập kho qua cổng đồng bộ; §8.1 #8; mã lỗi `Sales:0010/0011` dùng lại (ADR-10); §6.1/§9/§11 quyền + migration theo code; `OrdRefunds.Method`; ADR-12/BR-016 tên khoá thật; F16–F20, TC-40…TC-44 |
| v1.5 | 21/11/2026 | *(BA, WP-14)* | Áp `D-135`/`D-136`/`D-137` (TẠM CHỐT, DEC): Q14 — 2 cạnh `→ Open` + ánh xạ chặt khi huỷ (ADR-11, §3.1, §12, TC-42, F16); Q15 — `RefundAmount` gồm thuế cấp dòng (BR-005, §5.1, TC-40, F18); Q16 — nhận nhiều đợt, `LastReceiptRevision`, không đổi hợp đồng cổng (BR-012, §3.2, §5.1, §6.1, §7.3/§7.4, §11, TC-41, F17). Q14–Q16 → Closed; thêm Q17 (nợ hấp thụ `SAL-003`), Q18 (thuế/giảm cấp đơn) |
| v1.6 | 21/11/2026 | *(BA, WP-14)* | Áp `D-138` (TẠM CHỐT, DEC): Q18 → Closed — phân bổ `DiscountTotal`/`TaxTotal` cấp đơn xuống mọi dòng đơn bằng `MoneyAllocator`, công thức `Deff`/`Teff`, hàng rào luỹ kế, 2 cột snapshot nullable `OrderDiscountAllocatedSnapshot`/`OrderTaxAllocatedSnapshot` (BR-005, §5.1, §11 Migration 1 / F18, TC-40 (viii)–(xii), F18); nợ ngoài phạm vi (`GrandTotal` cộng thuế hai lần, POS, phí ship) ghi §15.3 #10 |
| v1.7 | 21/11/2026 | *(BA, WP-14)* | Sửa theo DOCREV vòng 2 (`docs/reviews/SAL-006-docreview.md`) + `D-139`/`D-140` (TẠM CHỐT, DEC): đợt nhận trộn = tối đa hai chứng từ (`TH-{ReturnNumber}-{rev}` `Restock`, `…-{rev}-L` hàng lỗi), gộp SKU, cùng UoW, thay `D-137` (4) (Basic Flow 9, BR-012, §4, §5.1, §6, §7.3/§7.4, §8.1 #8, §11, F6/F17, Q16, TC-34 (vi), TC-41 (v), TC-45 mới); mã lỗi phiếu theo code = `Sales:0010` + `lyDo` cho nhãn `0001`/`0006`/`0011`, luỹ kế nhận giảm, đơn `Cancelled` (§1 E1/E6/E11/A3, §3, §6.2, §8.1, §12, TC-06/TC-21); bỏ hướng dẫn "tạo phiếu mới" sau phiếu đã kết thúc (§3.3, §5.2, §6.2, §8.3 #10; D-135); `RefundedAmount ≤ Σ RefundAmount` (§5.1); P3 #5–#8, #11–#13 (đánh số lại Migration, +4 cột `OrdReturnLines`, `OrdOrderLines` đã có cột, ví dụ `r0 > 0` chỉ khi Q17 mở, ghi chú lỗi thời §29/§34.5, dòng dẫn `KeyPrefix`, thẻ `<list>` §23/§25/§26, NFR-005) |
| v1.8 | 18/12/2026 | *(BA, N268/`T-30`, `D-561`)* | Sửa theo DOCREV vòng 3 (`docs/reviews/SAL-006-docreview.md`). **P2 #1:** một đơn vị đếm `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)` ở Post-Condition, BR-012, §8.1 #8, TC-20 (`D-139` (3)). **P2 #2:** đo lại code — Host chỉ map `Sales:0004`/`0005` (`eCommerceHttpApiHostModule.cs:571`, `:573`), nên mọi hàng `Sales:0010`/`0011` ở §6.2/§12 ghi `403 (mặc định ABP, chưa map)`. Lý do chọn: đúng `D-140` (1) (HTTP theo code), lùi = 0 code. Việc thêm `options.Map` ở `S14b` tách thành Q19 cho DEC, không chặn. **P3 #3–#6:** phạm vi đẳng thức BR-012, `LedgerEntryId` thêm `TH-{ReturnNumber}` cũ, gạch nhãn `0004`/`0014`, hàng `D-134`. **Q17** viết lại thành câu chọn-một (a)/(b)/(c) có khuyến nghị cho `T-n`; thêm **§15.1a** (K1 `D-136`, K2 `D-138`, chưa duyệt kế toán). P3 #7 là việc của ORCH |
| v1.9…v1.12 | 23/12/2026 | *(BA, N296)* | Xem §15.4 (bảng "Thay đổi v1.9 đến v1.12") |

---

## 36. TRẠNG THÁI TRIỂN KHAI — `WP-30` lát `W30-2a`…`W30-2h`, `W30-3` (cập nhật 26/12/2026)

Thiết kế: [SAL-006-arch](SAL-006-arch.md) §6 hàng `W30-2a`…`W30-2h`, §7 cho `W30-3`. **Chưa phát hành.** Hai lý do cũ đã hết: hoàn tay chưa đòi chứng từ (`W30-2e`), chưa có nút tạo phiếu (`W30-3`). Còn chờ bốn nhóm dữ liệu cũ ở §11; Q22 (nợ AQ8), AQ11 (phần giữ khoá), AQ12, AQ13 ở §15.1; ba nợ §15.3 #11, #12, #14; và các mục ghi "chặn release" ở "Chưa làm" bên dưới.

**Đã làm — `W30-2a`**

- Migration `Added_Sales_ReturnRefunds` (một migration của cả WP): bảng `OrdRefunds` (4 unique `NULLS NOT DISTINCT`, 3 CHECK), 8 cột, `CK_OrdReturns_Dong_TienDaXong`, `CK_OrdReturnLines_Snapshot_HopLe`, backfill số lượng và `RefundStatus`.
- Trục tiền chạy được với nút hoàn tay đang có: khởi tạo `NotRequired`/`Pending` khi tạo phiếu; từ chối/huỷ ⇒ `NotRequired` (hoặc `Return:0012` khi đã có tiền ra); hoàn tay ⇒ `Pending`/`Succeeded`, vượt Σ `RefundAmount` ⇒ `Return:0007`; đóng khi tiền chưa ngã ngũ ⇒ `Return:0012`; mỗi cạnh một dòng `OrdReturnHistory` trục `Refund`.
- Ghi `OrderLineQuantitySnapshot`, `ReturnedBeforeQuantity` cho dòng trả mới.
- `SAL-003` CR-3 (hai cạnh về `Open`, `HuyAsync` ánh xạ chặt) và CR-2.
- Mã lỗi `eCommerce:Return:*` + map Host (`Sales:0010` ⇒ `409`, `Sales:0011` ⇒ `400`); 3 quyền `Orders.Return.Receive`/`View`/`RefundManual`; 4 Setting.
- Sửa hai lỗi có sẵn làm đứt đường tạo → đóng: app service lưu phiếu (cùng UoW) trước khi đọc lại; số `RT-yyyyMMdd-N` = số phiếu mang tiền tố của ngày + 1 (kể cả huỷ/từ chối/xoá mềm).
- Số tiền hoàn tay được làm tròn theo loại tiền (nửa lên, VND 0 chữ số) rồi mới so trần **và ghi** `RefundedAmount`; làm tròn ra 0 ⇒ NÉM `Sales:0010`.

**Đã làm — `W30-2b`** (0 migration)

- **F18:** `ReturnRefundCalculator` (hàm thuần) tính `RefundAmount = TienHang + Thue` theo BR-005; phiếu mới luôn ghi hai cột phân bổ (0 khi đơn không có giảm/thuế cấp đơn) và `TaxRefundedAmount`.
- **F19:** đơn chưa giao, không có mốc giao, hoặc quá `Orders.ReturnWindowDays` ⇒ `Return:0005`. Phiếu thứ hai trên cùng đơn ra `Order:0001`/`0006`, không ra `Sales:0011`.
- **F7:** cùng khoá khác nội dung ⇒ `Messaging:0001`; mã băm thêm kho và lý do, vẫn nhận phiếu băm theo công thức cũ. Gửi trùng ⇒ `AlreadyExists = true`.
- **Khoá:** tạo phiếu giữ khoá theo đơn qua cả hai lần thử, sáu thao tác sau giữ khoá theo phiếu; đều nhả sau commit (N3).
- **`Return:0002`:** cả khi `ConcurrencyStamp` lệch lẫn khi dòng lịch sử vướng unique `VersionAfter`.
- **N7:** trùng số phiếu với giao dịch khác ⇒ thử lại một lần bằng UoW mới. **N8:** người yêu cầu không bị ghi đè. **N1** (`D-652`): hai API trả hàng cũ luôn ném `Order:0010`.
- Metric `sales_return_requested_total` (`channel`, `result`).
- Sửa lỗi có sẵn ở màn `/TraHang`: controller bắt lỗi nghiệp vụ mà không rollback nên phần ghi dở vẫn được commit (đo được: huỷ phiếu lệch với đơn ⇒ báo lỗi nhưng phiếu vẫn thành `Cancelled`).
- **N2** (`D-653`): `TraHangAsync` ném `Order:0010` khi đơn đã giao hoặc trả một phần; màn chi tiết đơn đã giao ẩn form trả hàng cũ và hiện mã lỗi. **Không** phát hành tách khỏi nút tạo phiếu trên Web Admin (có từ `W30-3`).

**Đã làm — `W30-2c`** (0 migration, 0 enum)

- **F17:** `NhanHangAsync` nhận `ReceiptRevision` và số **luỹ kế**, chỉ gửi kho phần tăng thêm. Gửi lại đúng đợt vừa ghi ⇒ trả phiếu hiện tại, 0 ghi, 0 gọi cổng (kể cả khi phiếu đã `Received`; dòng `0` + `Unset` hoặc không gửi vẫn tính là khớp — §5.1); số đợt sai, số giảm, đổi `Disposition`, đợt không tăng, một dòng gửi hai lần ⇒ `Sales:0010`. DTO thêm `LastReceiptRevision`.
- **Chứng từ mỗi đợt:** `KeHoachNhapHangTra` (hàm thuần) lập tối đa hai chứng từ `TH-{ReturnNumber}-{rev}` và `…-L`, gộp theo SKU, `Restock` trước; số dài hơn 64 ⇒ `Sales:0010`.
- **`D-132`:** `ICustomerReturnGateway.NhapHangLoiKhachTraAsync` ghi cặp `CustomerReturn` + `DamagedIn` trong một lần ghi sổ. Số `-L` đã thuộc chứng từ không phải hàng lỗi ⇒ `Inventory:0024`, cả đợt rollback.
- Nhận hàng dùng quyền `Orders.Return.Receive` (cả app service lẫn nút trên màn `/TraHang`).
- **N6:** `CustomerReturnGateway` tắt remote. Đo trên HTTP thật thấy `PosStockGateway` cũng đang có route `api/app/pos-stock-gateway` không kiểm quyền ⇒ tắt cùng lát.
- Màn `/TraHang` gửi `receiptRevision`, ô số lượng là tổng đã nhận sau đợt này.
- `D-661`: màn `/TraHang` ghi được đợt nhận còn dòng chưa về. Ô số lượng mặc định = số đã nhận; dòng chưa nhận chọn sẵn "Chưa về đợt này" (`Unset`), gửi nguyên `0` + `Unset`. Controller không gửi gì khi có số âm hoặc ba danh sách dòng/số lượng/cách xử lý lệch số phần tử. Web Admin theo cùng hai quy tắc mặc định này từ `W30-3`.

**Đã làm — `W30-2d`** (0 migration, 0 mã lỗi mới)

- **Ghi sổ khách khi giao (`B1`):** `OrderFulfillmentTransition.ChuyenAsync` là cửa duy nhất chuyển trục thực hiện (trừ huỷ đơn, vốn không tới `Delivered`). Đơn có khách sang `Delivered` ⇒ ghi doanh số và điểm đúng một lần, đặt `CustomerLedgerPostedAtUtc`, cùng UoW; ghi sổ hỏng ⇒ đơn không sang được `Delivered`.
- **Tiền tệ (`D-664`):** đơn có khách khác `VND` ⇒ `Money:0001`, 0 ghi. Chặn từ lúc tạo đơn là nợ trước release (§15.3 #6).
- **Đảo khi đóng phiếu (`B2`):** `OrderReturnAppService.DongAsync` trừ doanh số và điểm theo tiền hàng của phiếu, cùng UoW; đơn không có dấu ⇒ không đảo.
- **Guard đóng phiếu:** chỉ hàng `Received`/`Waived` (`NotReturned` ⇒ chỉ huỷ được), và phiếu cũ sai tiền không đóng được; cả hai ra `Sales:0010`, 0 ghi. Quyền đóng đổi sang `Orders.Return.Approve`, gồm cả nút trên màn `/TraHang`.
- **Đối chiếu số dư khách:** `CustomerAppService.GetDoiChieuSoDuAsync` so tiền tích luỹ với (Σ hoá đơn − Σ trả hàng quầy) + (Σ đơn đã ghi sổ − Σ phiếu trả đã đóng). Hai số hạng sau đọc qua `ISalesCustomerTurnoverReader`, DTO thêm `TongDonHang`, `TongTraDonHang`. Tab "Công nợ" của khách trên Web Admin hiện đủ bốn số hạng; khách chưa phát sinh đơn giao vận thì vẫn hiện hai số hạng như cũ.
- **`D-663`:** `src/eCommerce.Web` nạp `LoyaltyApplicationModule`, nếu không `/TraHang` và `/DonHang` trả `500`.

**Đã làm — `W30-2e`** (0 migration, 0 enum DB)

- **`IPaymentRefundPort`** (`PaymentHub`, hai method đầu): đọc số còn hoàn được của giao dịch đã thu; ghi hoàn tay vào giao dịch dưới khoá `payments:refund:{id}` giữ tới hết UoW. Giao dịch còn lần hoàn chưa rõ ⇒ `Payment:0011` (`409`); đơn có hơn một giao dịch đã thu ⇒ `Payment:0012` (`409`, `D-665`), chưa có lối ra (AQ13). Lõi ghi tiền nằm ở `PaymentRefundRecorder`, `HoanTienAsync` dùng chung.
- **Hoàn tay:** `GhiNhanHoanTienAsync` nhận `AttemptNo` + chứng từ (≤ 128 ký tự), kiểm theo đúng thứ tự `SAL-006-arch` §5.5, mỗi lần một dòng `OrdRefunds`. Đơn có giao dịch đã thu ⇒ ghi cả sổ giao dịch; không có ⇒ chỉ trần phiếu và log `Warning`. Gửi lại đúng lần cuối ⇒ 0 ghi.
- **Chốt tiền hoàn:** `ChotTienHoanAsync`, bắt buộc lý do (≤ 512 ký tự). Không đòi hàng đã về, vì không chi tiền; phiếu vẫn không đóng được khi hàng chưa về. Cả hai thao tác tiền dùng quyền `Orders.Return.RefundManual`, gồm cả nút trên màn `/TraHang`; form chỉ hiện khi hoàn được.
- **6 sự kiện** §7.1 phát qua outbox trong UoW đổi trạng thái, `EventId` trùng dòng `OrdReturnHistory`.
- **Metric** `sales_return_closed_total`, `sales_refunded_minor_units_total` (đếm sau commit).
- DTO phiếu thêm `RefundStatus`, `RefundProposedAmount`, `LastRefundAttemptNo`.

**Đã làm — `W30-2f`** (0 migration, 0 enum DB; ✅ đã có test, bộ đơn vị 6056 ca)

- **Mã tương quan (`D-666`):** phiếu, lịch sử phiếu, lịch sử đơn do phiếu trả gây ra và 6 ETO mang cùng một mã, cắt 64 ký tự, đọc ở một chỗ `OrderReturnService.MaTuongQuan`. Trước đó cột rỗng; dòng cũ không điền lại. Nợ trước release, chủ `be` Sales + `ba` `SAL-003`: `OrderStatusAppService` và `DonHangAppService` còn chỗ chưa truyền mã.
- **Hoàn chen nhau (`D-667`):** lần hoàn khác chen vào làm vượt trần giao dịch ⇒ `Return:0007` (`409`), không còn lộ `Payment:0002` (`403`); dùng chung cho hoàn tay và qua cổng.
- **Hoàn qua cổng, tắt mặc định:** `OrderReturnAppService.HoanQuaCongAsync(id, HoanQuaCongInput)`, quyền `Payments.Refund`, route có từ `W30-2g`. Cờ `Returns.GatewayRefundEnabled` tắt hoặc không đọc được ⇒ `Return:0015`, 0 ghi. Input: `attemptNo` (đúng `last + 1`, khác ⇒ `Sales:0010`), `soTien`.
- **Hai UoW:** UoW 1 kiểm theo thứ tự `SAL-006-arch` §5.6 rồi commit dòng `OrdRefunds` `Processing` (`Method = 0`) và dòng `PayRefunds` `ChoXacNhan`; gọi cổng đúng một lần ngoài transaction, tối đa 10 giây; UoW 2 ghi kết quả. Trả về nghĩa là tiền đã ra (`D-670`): cổng từ chối ⇒ commit `Failed` + mã rồi NÉM `Return:0016` (`409`); chưa rõ, hoặc không ghi được UoW 2 ⇒ `Return:0009`. Cổng từ chối mà không kèm mã phản hồi ⇒ coi là chưa rõ. Người dùng ngắt kết nối không huỷ việc ghi kết quả.
- **`IPaymentRefundPort`** đủ 5 method. `QueryAsync` đọc `PayRefunds` trước; dòng chưa rõ thì hỏi cổng, ghi trả lời vào log và luôn trả `Unknown` (chưa xác minh cách VNPay báo kết quả hoàn).
- **Job `return-refund-reconcile`:** nhịp 15 phút, sau cờ `Sales:Workers:Enabled` (mặc định tắt, có log `Warning` lúc khởi động). Không gửi lệnh hoàn. Lần hoàn quá 24 giờ chưa kết luận, kể cả do bước ghi kết quả hỏng ⇒ log `Error` mỗi nhịp.
- **Metric** `sales_refund_unknown_total`, nhãn `result`: `unknown` (một lần khi sang `Unknown`), `overdue` (mỗi nhịp, quá 24 giờ) (`D-671`); `sales_refunded_minor_units_total` có thêm nhãn `failed`, `unknown`.
- **Test:** đơn vị `OrderReturnHoanQuaCongTests`, `ReturnRefundReconcileJobTests`, `PaymentRefundPortQuaCongTests`, `OrderReturnCorrelationTests`, `OrderReturnHoanChenNhauTests`; tích hợp `SalesOrderReturnHostTests.HoanQuaCong.cs` (cổng giả, DB thật). Bằng chứng chỉ ở mức cổng giả: **chưa** thử với VNPay thật hay sandbox.

**Đã làm — `W30-2g`** (0 migration, 0 enum, 0 mã lỗi mới)

- **Route `/api/v1/order-returns`:** `OrderReturnsController` (`src/eCommerce.HttpApi`), 12 route đúng §6.2, uỷ quyền 1:1 cho `IOrderReturnAppService`; action tạo phiếu và hoàn qua cổng không mở transaction ở UoW ngoài. App service tắt remote nên không còn route `/api/app/*`.
- **Quyền xem:** `GetPagedAsync`, `GetAsync`, `GetHistoryAsync`, `GetListAsync` đòi `Orders.Return.View` (kèm `Orders.Default` cấp class), nên màn `/TraHang` cũng đòi quyền này.
- **Danh sách:** `page`, `pageSize` (mặc định 20, trần 200), lọc `orderId`, `status`, `goodsStatus`, `refundStatus` (tên trạng thái, tên lạ ⇒ `400`), `fromUtc`/`toUtc` theo ngày tạo phiếu; mới nhất trước.
- **Lịch sử:** `skipCount`, `maxResultCount` (mặc định 50, trần 200), mới nhất trước; trạng thái trả bằng tên. Phiếu không có trong tenant ⇒ `404`.
- **DTO phiếu thêm:** `TaxRefundedAmount`, `GatewayRefundEnabled`, `GatewayRefundAttemptsExhausted` (cổng đã từ chối đủ `Returns.MaxRefundAttempts` lần), `Refunds[]`; dòng thêm `TaxAmount` (`null` với phiếu cũ sai tiền), `OrderLineQuantity`. `Refunds[].EvidenceReference` chỉ có ở lần hoàn tay (`D-671`).
- **Đường ghi trên phiếu không thấy hoặc của tenant khác** ra `404` như đường đọc (`OrderReturnService.KhoaVaLayAsync`); màn `/TraHang` hiện thông báo, không `500`. `disposition` và bộ lọc trạng thái chỉ nhận đúng một tên.
- **Test:** HTTP thật `SalesOrderReturnHostTests.Http.cs` (ma trận `200/401/403`, TC-26, 28, 32, 49 (ii)(iii), lọc và phân trang), đơn vị `OrderReturnApiTests` (TC-26, 32, 37, 39). `openapi.v1.json` và `schema.d.ts` đã sinh lại.

**Đã làm — `W30-2h`** (0 migration, 0 enum, 0 mã lỗi mới)

- **Hàng hoàn về (`D-651`):** `OrderShipmentReturnedHandler` nghe `ShipmentReturnedEto` đã đối soát, đưa đơn tới `ReturnConfirmed` theo bảng ở §7.2, một UoW cùng bản ghi guard (khoá ở §7.3). Đơn không có đường đi, hoặc vận đơn đã xử lý cho đơn khác (`D-674`) ⇒ một dòng DLQ, không NÉM. Sự kiện chưa đối soát ⇒ log `Warning` + `messaging_inbox_failed_total{module="sales",reason="shipment_return_unconfirmed"}`, 0 ghi.
- **Phiếu quá hạn gửi hàng (`D-656`):** job `return-expire` (worker nhịp 1 giờ, mỗi tenant một lượt mỗi ngày UTC, §7.3), sau cờ `Sales:Workers:Enabled`. Đọc `Orders.ReturnDeadlineDays`, tính từ giờ duyệt, chỉ đổi `Awaiting → NotReturned` khi chưa chi đồng nào.
- **Test:** đơn vị `OrderShipmentReturnedTests` (TC-12, 46, 47, 57), `ReturnOverdueJobTests` (TC-55); PostgreSQL thật `SalesReturnShipmentHostTests` (TC-46, 47, 55).

**Đã làm — `W30-3`** (0 migration, 0 enum, 0 mã lỗi mới)

- **Web Admin** (`apps/admin-web`, quy tắc ở §10): danh sách và chi tiết phiếu; đủ tám thao tác (duyệt, từ chối, nhận hàng, hoàn tay, hoàn qua cổng, chốt tiền hoàn, đóng, huỷ), mỗi nút theo trạng thái và quyền; khối "Phiếu trả" và tạo phiếu ở chi tiết đơn. Theo `D-676`…`D-680`. Mỗi lần bấm chỉ gửi một request, không tự gửi lại.
- **Hàng hấp thụ (§3.2 #5):** `OrderReturn.NhanHang` NÉM `eCommerce:Sales:0010` khi `GoodsStatus` là `NotReturned`/`Waived`, trước khi ghi. Trước đó phiếu đã bị job đánh dấu quá hạn vẫn nhận được hàng và ghi kho. Gửi lại đúng đợt đã áp vẫn trả phiếu hiện tại.
- **Số đơn + ngày tạo (`D-680` (1)ⓐ):** `OrderReturnDto` thêm `OrderNumber` (nullable) và `CreationTime` ở mọi đường trả DTO; số đơn đọc bằng một truy vấn cho cả trang, qua tenant filter; đã sinh lại `openapi.v1.json` và `schema.d.ts`. Web Admin đã hiện cả hai.
- **Test đã có:** đơn vị `OrderReturnSoDonNgayTaoTests`, `OrderReturnNhanHangTests` (ca `NotReturned`); số đơn qua HTTP và giữa hai tenant ở `SalesOrderReturnHostTests.Http.cs`; FE `order-return.test.ts`, `order-return-actions.test.ts`, `order-return-create.test.ts` (chỉ hàm thuần). **Chưa có:** ca trình duyệt hay so ảnh cho ba chỗ ở §10, và ca vai không có quyền xem kho (`D-679`, `qa` làm ở `W30-4`).

**Đã làm — `W30-4`** (0 migration, 0 enum, 0 mã lỗi mới)

- **Phiếu chưa duyệt không hoàn (`D-681`):** `OrderReturn.KiemHangTruocKhiHoan` NÉM `Sales:0010` khi `Requested`, bất kể cờ; chốt tiền hoàn không đổi.
- **Kiểm kho nhận (`D-682`):** `ICustomerReturnGateway.KiemKhoNhanAsync`, dùng chung với hai method nhập kho; `OrderReturnService.TaoPhieuAsync` và `DuyetAsync` nhận delegate bắt buộc.
- **Màn MVC `/TraHang` (§10):** hiện mã + `lyDo`, không hiện `ex.Message`.
- **Setting quá lớn:** `Orders.ReturnWindowDays` kẹp ở 36.500 ngày, `Returns.MaxRefundAttempts` kẹp ở `int.MaxValue`, ghi `Warning`; trước đó ra `500`.
- **Câu lỗi của Web Admin (§10, TC-60):** câu riêng cho `Inventory:0002` theo từng thao tác (tạo, duyệt, nhận hàng) và cho `Order:0002`; mã chưa có câu riêng hiện câu chung + mã, không hiện `error.message`.

**Chưa làm**

- Hai cột phân bổ của dòng trả còn `NULL` ở phiếu tạo trước `W30-2b` (công thức F18 chưa sửa) ⇒ các phiếu đó là "phiếu cũ sai tiền": không hoàn, không chốt, không đóng được cho tới khi có người duyệt sửa số tiền.
- Đường bắt kịp khi mất `ShipmentReturnedEto` (`D-651` (5)): chưa có, **chặn release**.
- Lớp bọc DLQ chung của `XC-002` (`D-639` (2)): chưa có, vẫn **chặn release** (`D-674` (4)). `OrderShipmentReturnedHandler` chỉ tự đẩy DLQ các lỗi tất định đã biết; lỗi chưa lường trước vẫn NÉM và làm đứng cả inbox.
- Bật hoàn qua cổng: cờ giữ tắt tới khi đủ điều kiện ở §11.

---

## Đối chiếu mô hình Nhanh (21/11/2026, cập nhật 25/12/2026)

Hàng `D-xx` cũ giữ như lúc ghi; chỗ v1.9 đổi tiếp có hàng riêng ở cuối bảng. Đã đối chiếu với `D-07`, `D-08`, `D-17`, `D-18`/`D-42`, `D-27`, `D-31`, `D-45`, `D-47`/`D-48`, `D-03`, `D-06`/`D-70`, `D-132`, `D-133`, `D-134`, `D-135`, `D-136`, `D-137`, `D-138`, `D-139`, `D-140`, `D-168`, `D-490`, `D-609`, `D-650`…`D-654`, `D-656`…`D-658`, `D-661`…`D-671`, `D-674`, `D-675`. `D-07` (`ProductVariant`) và `D-18`/`D-42` (POS) không lệch: tài liệu không nhắc `ProductVariant`, dòng trả khoá theo `Sku`; trả hàng quầy thuộc `Pos`.

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| D-08 / D-17 | §0 hiện trạng: `OrderStatus` 7 giá trị, chưa có trục 4; `Status` phiếu 5 giá trị | §0: 4 trục, trục 4 `ReturnStatus` 7 giá trị (`PartiallyReturned = 6` append); §5: `Status` phiếu 6 giá trị (có `Received`) | `Enums.cs:151`, `:435`; `OrderReturn.cs:9-17` |
| D-27 | BR-011/TC-34: hàng hỏng ⇒ không tăng `OnHand`; F6 thiếu movement type | BR-011/TC-34: không tăng `Available`; F6 🔶 (`DamagedIn/Out` đã có); thêm Q11 | `Enums.cs:82-86` — ✅ code `W30-2c` (§36) |
| D-31 | §5: `Quantity`/`ReceivedQuantity`/`ReturnedQuantity` `int` | §5: `int` cùng `OrderLine.Quantity`; đích `decimal(18,3)` đổi cùng gói đơn số lẻ (`D-134`); F14 | `Order.cs:832`, `:847`; `OrderReturn.cs:339`, `:341`; `ICustomerReturnGateway.cs:26` — kế hoạch |
| D-132 | BR-011 "chờ `Q11`"; BR-012/Post-Condition "đúng một `StockLedgerEntry` mỗi dòng"; Migration 5 "thêm `StockMovementType`"; TC-34 một ca | BR-011/012, Post-Condition, Basic Flow bước 9: cặp `CustomerReturn` + `DamagedIn` nguyên tử, đúng một bút toán mỗi `(chứng từ của đợt, dòng chứng từ, MovementType)` (đơn vị chốt ở v1.8 theo `D-139` (3)); §11 Migration 4 (Inventory) không cần; TC-34 (i)–(vii); F6, Q11 Closed | `CustomerReturnGateway.NhapHangLoiKhachTraAsync`; `InventoryDbContextModelCreatingExtensions.cs:240` — ✅ code `W30-2c` (§36) |
| D-133 | BR-023 "đã ghi sổ khách lúc bán"; §5 `OrdOrders` không thêm cột; TC-38 một ca | BR-023: mốc `→ Delivered` + điều kiện `CustomerLedgerPostedAtUtc ≠ null`; §5 + §11 Migration 5 cột nullable; §7.4 hàng `Sales → Customers`; TC-38 (i)–(vii); F15, Q12 Closed | `OrderFulfillmentTransition.ChuyenAsync`; `OrderReturnService.TinhDaoSoKhachAsync`; `CustomerAppService.GetDoiChieuSoDuAsync` — ✅ code `W30-2d` (§36) |
| D-134 | §3.2 hàng 2 dẫn `D-31` `decimal(18,3)`; Migration 2 "đích `numeric(18,3)`"; F14 chờ Q13 | §3.2: "cùng kiểu dòng đơn"; §11: bỏ mục đổi kiểu `numeric(18,3)` (không còn migration riêng — `D-134`); TC-39 (kiến trúc); F14 Hoãn có lý do; Q13 Closed | `Order.cs:832`, `:847`; `OrderReturn.cs:339`, `:341` — kế hoạch |
| D-45 | §0/§4.2/§7.1: `LOY-001` tự đảo điểm qua `OrderReturnedEto` | §4.2 bước 8, §7.1, Basic Flow bước 11: Sales gọi `ICustomerLedger.GhiNhanTraHangAsync` cùng UoW; thêm BR-023, TC-38, Q12 | Lời gọi thẳng đã thay bằng `ILoyaltyEarnGateway` (hàng `D-168`/`D-490`) — ✅ code `W30-2d` (§36) |
| D-47 / D-48 | §0/§8.4 R2: `OrderReturnedEto` ghi âm `RepSalesDailyFact` | §0, §8.4 R2: báo cáo hiện **chưa** trừ trả hàng; ghi âm là kế hoạch của `REP-001` | `D-48`; ✅ ETO phát từ `W30-2e` (§36); `REP-001` nghe — kế hoạch |
| D-03 | §4.2 bước 9: `ACC-001` không nêu phạm vi | §4.2 bước 9: GĐ3 = công nợ + xuất Excel/MISA, không sổ cái kép | `acc-001-…` (tài liệu); không có code liên quan |
| D-06 / D-70 | §1 Trigger (a): khách gửi yêu cầu trên storefront | §1 Trigger (a): CSKH nhập thay khách; phạm vi = RMA đơn giao vận, quầy do `Pos` | `modules/Pos/eCommerce.Pos.Application/RetailReturnAppService.cs` (đã xong, `D-42`) |
| D-08 / D-17 / D-43 / D-132 (DOCREV vòng 1) | ADR-11/§3.1 hứa nhiều phiếu + cạnh `→ Open`; ADR-06/§7.1 nhập kho qua ETO; §8.1 #8 "1 bút toán/dòng"; §6.2 dải `Return:*` tách khỏi `Sales:*`; §9 "4 permission mới" | ADR-11/§3.1/§8.3: tối đa một phiếu đang mở, cạnh `→ Open` là kế hoạch (Q14); ADR-06/§7.1: cổng đồng bộ; §8.1 #8: mỗi `(chứng từ của đợt, dòng chứng từ, MovementType)` (v1.8); ADR-10/§6.2: dùng lại `Sales:0010/0011`; §9: 3 permission mới | `OrderStateMachine.cs:184-203`; `OrderReturnService.cs:135`, `:198-201`; `OrderReturnAppService.cs:111`; `SalesErrorCodes.cs:14`, `:20`; `eCommerceConsts.cs:99-100` |
| D-135 | ADR-11/§3.1 #4/#5/§8.3: "áp tạm (Q14)", ghi chú "cạnh `→ Open` chưa có" không nêu ánh xạ; TC-42 (iv) "hiện NÉM" | ADR-11, §3.1 #4/#5, §8.3, §12, TC-42 (i)–(xi), F16, Q14 Closed: 2 cạnh `ReturnRequested/ReturnApproved → Open` chỉ khi huỷ phiếu, ánh xạ chặt, NÉM khi lệch, cấm `PartiallyReturned → Open`; nợ hấp thụ → Q17 (không sửa `SAL-003` ở phiên này — ORCH đưa vào handover) | `OrderStateMachine.cs:184-207`; `OrderReturnService.HuyAsync` — ✅ code `W30-2a` (§36) |
| D-136 | BR-005/§5.1/TC-40 (v): "thuế cộng vào — Q15", `RefundAmount` chưa nêu số ở ca thuế | BR-005 (phạm vi chỉ thuế cấp dòng + ví dụ `98.000`), §5.1 `TaxRefundedAmount`/`RefundAmount`, TC-40 (v)–(viii), F18, Q15 Closed, Q18 mới. **Đính chính vòng 2 (#4):** `D-136` (1) ghi `Σ RefundAmount == RefundedAmount` sai khi hoàn một phần; §5.1 ghi `RefundedAmount ≤ Σ RefundAmount`, bằng khi hoàn đủ (khớp TC-16/TC-43) | `Order.cs:840`; `DonHangAppService.cs:101-107`; `MarketplaceOrderFactory.cs:106-114` (hôm nay `Thue = 0`) — ✅ code `W30-2b` (§36) |
| D-137 | BR-012/§3.2/§7.3 "áp tạm (Q16)"; `receiptRevision` do client cấp nhưng chưa có hàng rào lưu; Basic Flow bước 9 khoá hàng lỗi riêng | BR-012, §3.2, §5.1 cột `LastReceiptRevision int NULL`, §6.1 `ReceiptRevision` bắt buộc, §7.3/§7.4, §11 Migration 6, TC-41 (i)–(viii), F6/F17, Q16 Closed. Phần (4) "một đợt = một chứng từ" bị `D-139` thay (hàng dưới); `ReceivedQuantity` giảm ⇒ `Sales:0010` + `lyDo` (`D-140`), không phải `0004` | `OrderReturn.NhanHang` (`OrderReturn.cs:348`); `OrderReturnAppService.cs:92-124` — ✅ code `W30-2c` (§36) |
| D-138 | BR-005 "cấp đơn không đi vào `RefundAmount`", Q18 Open; TC-40 (viii) ghim `Thue = 0`; §5.1/§11 chưa có cột phân bổ | BR-005 (phân bổ cấp đơn `Dc`/`Tc`, `Deff`/`Teff`, hàng rào luỹ kế, ví dụ `319.000`), §5.1 + §11 Migration 1 (2 cột `numeric(18,4) NULL`), TC-40 (viii)–(xii), F18, §15.3 #10 (nợ có chủ), Q18 Closed | `Order.cs:243`, `:840`; `MoneyAllocator.cs:31-53`; `ReturnRefundCalculator.PhanBo`; `RetailReturn.cs:258` (POS) — ✅ code `W30-2b` (§36) |
| D-139 | Basic Flow 9, BR-012, §7.4, F6, TC-34 (vi), TC-41 (v): đợt trộn `Restock` + hàng lỗi đi hai lời gọi cổng cùng số `TH-{ReturnNumber}-{rev}` (`D-137` (4)) — lời gọi thứ hai bị cổng nuốt im lặng | Basic Flow 9, BR-012, §0, §3.2, §4, §4.1 + §4.2 hàng 4, §5.1 `LedgerEntryId`, §7.3, §7.4, §8.1 #8, §11 Migration 4/6, F6/F17, Q16, TC-34 (vi), TC-41 (v), TC-45 mới (i)–(vi): tối đa hai chứng từ mỗi đợt (`TH-{ReturnNumber}-{rev}` `Restock`, `…-{rev}-L` hàng lỗi), gộp SKU, cùng UoW, `Restock` trước `-L` sau. v1.8 (DOCREV vòng 3 #1): một đơn vị đếm `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)` ở Post-Condition, BR-012, §8.1 #8, TC-20 | `KeHoachNhapHangTra.Lap`; `CustomerReturnGateway.cs:62-121`; `InventoryDbContextModelCreatingExtensions.cs:110`, `:166-168` — ✅ code `W30-2c` (§36) |
| D-140 | §3 câu mở đầu, §1 E1/E6/E11, §6.2 hàng `0001`/`0006`/`0011` ("không ghi = chưa có code"), §8.1 #1/#11, TC-06/TC-21: `Return:0001/0006/0011`; BR-012/Basic Flow 9/§3.2/§12: luỹ kế giảm ⇒ `0004`; A3/§3.1 #1/§12: đơn `Cancelled` ⇒ `Order:0006` | Các chỗ trên ghi mã thật `eCommerce:Sales:0010` + `lyDo` (nhãn `0001`/`0006`/`0011`, luỹ kế giảm, đơn `Cancelled`); §6.2 gạch nhãn `Return:*` (v1.8: cả `0004`/`0014`); HTTP đo lại v1.8 = `403` (mặc định ABP, chưa map) ở mọi hàng `Sales:0010`/`0011` của §6.2 + §12, map hay không = Q19; TC-06/TC-21 khẳng định mã + trạng thái không đổi + 0 ghi; không tách mã ở `S14b` | `OrderReturn.cs:172-213`, `:286-293`; `OrderReturnService.cs:95-98`; `SalesErrorCodes.cs:14`; `eCommerceHttpApiHostModule.cs:571`, `:573` (chỉ map `Sales:0004`/`0005`); `S14-E8`/`S14-E19` (§32.2, §34.2) |
| D-168 / D-490 | BR-023, §4.2 #8, §7.4: Sales gọi thẳng `ICustomerLedger` | Đi qua `ILoyaltyEarnGateway` (`B1`/`B2`), Sales 0 lời gọi `ICustomerLedger` | `ILoyaltyEarnGateway` (`GhiNhanDiemDonHangAsync`, `GhiNhanDaoDiemTraHangAsync`) — ✅ code `W30-2d` (§36) |
| D-609 | Q17 `Open`, thân viết "khi Q17 mở" | Q17 Closed = (a); không có lần trả thứ hai. CR-2 nằm ở `sal-003` §3.1 | `Order.cs:656`; `OrderStateMachine.cs:354` — ✅ code `W30-2a` (§36) |
| D-651 | §1 Trigger (c), A2: vận đơn hoàn mở phiếu trả | A2, §7.2, TC-46/47: chỉ đưa đơn tới `ReturnConfirmed`; không có đường đi ⇒ DLQ | `ShipmentDeliveryEtos.cs:70-91`; `OrderStateMachine.cs:119-159`; `OrderShipmentReturnedHandler.cs:70-173` — ✅ code `W30-2h` |
| D-652 / D-653 | Chưa nêu hai API cũ và đường `TraHangAsync` | §6.2 mã `Order:0010`, A7, TC-48; `D-653` người đã ký ở `D-658` (AQ10) | `OrderStatusAppService.cs:144-157`; `DonHangAppService.TraHangAsync` — ✅ code `W30-2b` (§36) |
| D-654 | §6.2/§12: `Sales:0010`/`0011` ra `403` | `409`/`400`; `Order:*` vẫn `403`; TC-49 | `eCommerceHttpApiHostModule.cs:588-589` — ✅ code `W30-2a` (§36) |
| D-656 / D-657 | §3.2 #4 không xét tiền đã hoàn; §3.3 #2 cho hoàn phiếu `NotReturned` khi `RequireGoodsReceipt = false`; BR-010 áp trần số lần cho cả hoàn tay | §3.2 #4, §3.3 #2/#7, BR-010, §6.2 `Payment:0011`, TC-17/19/55/56 | Guard đóng: `OrderReturn.Dong` — ✅ code `W30-2d`. Hoàn tay: `OrderReturn.KiemHangTruocKhiHoan`, `PaymentRefundPort.RecordManualAsync` — ✅ code `W30-2e`. Qua cổng: `OrderReturnService.KiemConLuotQuaCongAsync` — ✅ code `W30-2f` (§36). Job quá hạn: `ReturnOverdueJob`, `OrderReturnService.DanhDauQuaHanGuiHangAsync` — ✅ code `W30-2h` |
| D-661 | §10: ô nhận hàng mặc định = số trả đủ; §5.1 không nói dòng `0` + `Unset` khi gửi lại đợt; `Unset` chỉ hợp lệ khi `Awaiting` | §10: mặc định = số đã nhận, dòng chưa về gửi `0` + `Unset`; §5.1 `LastReceiptRevision`, `Disposition`; §1 bước 9; TC-41 (vii) | `OrderReturn.cs:357-365`, `:655`; `TraHangController.NhanHang` — ✅ code `W30-2c` (§36); Web Admin: `W30-3` |
| D-662 | §11 liệt kê ba nhóm dữ liệu cũ; F17 chỉ nói tồn cũ không tự bù | §11 bốn nhóm (thêm 4a, 4b), Q23 Closed, F17 | Truy vấn liệt kê + test: kế hoạch, `ops` + `qa`, trước phát hành |
| D-663 / D-664 | Không nói đơn có khách khác `VND` thì giao thế nào; không nói Web phải nạp Loyalty | BR-023, §6.2, TC-38 (viii), §15.3 #6 (nợ chặn lúc tạo đơn); §36 (Web nạp Loyalty) | `OrderFulfillmentTransition.KiemTienVnd`; `eCommerceWebModule` — ✅ code `W30-2d` (§36) |
| D-665 | Không nói đơn có hơn một giao dịch đã thu thì hoàn thế nào | §3.3 #2, §6.2, §10, §12, TC-56, §15.1 AQ13 (nợ chặn phát hành) | `PaymentRefundPort.cs:61-65`; `PaymentErrorCodes.cs:92`; `eCommerceHttpApiHostModule.cs:600` — ✅ code `W30-2e` (§36) |
| D-666 / D-667 | Mã tương quan của phiếu và lịch sử rỗng trong code, trái BR-014; hoàn chen nhau vượt trần ra `Payment:0002` `403` | §7.1, TC-25; §6.2, §7.4, §12, TC-43: ra `Return:0007` `409` | `OrderReturnService.MaTuongQuan`; `OrderReturnAppService.DichLoiVuotTranGiaoDichAsync` — ✅ code `W30-2f` (§36) |
| D-668 | §7.1, §8.3 #8, §12: thiếu một phiên bản ⇒ DLQ | Không DLQ vì khoảng trống; khoản phát sinh chỉ chống trùng theo khoá; Q24 Closed | `OrderReturnEtoBase` (chú thích); bên nhận — kế hoạch, WP có bên nhận đầu tiên |
| D-669 | §10: "+ upload chứng từ" | §10: chỉ ô số chứng từ; Q25 Closed | `GhiNhanHoanTienInput.EvidenceReference`; Web Admin — kế hoạch `W30-3` |
| D-674 | §7.2 không nói ca cùng vận đơn nhưng khác đơn | §7.2, §12, TC-57: một dòng DLQ `XungDotPayload`, không NÉM; lưu ý trước khi phát lại | `OrderShipmentReturnedHandler.cs:88-102`, `:120-123` — ✅ code `W30-2h` |
| D-675 | §7.2, §7.3: khoá chống trùng của `ShipmentReturnedEto` không mang shop, kèm `(TenantId, EventId)` | §7.2, §7.3: `SHP:{tenantId\|host}:{providerCode}:{trackingCode}:Returned`, bản ghi guard ở host; bỏ `EventId` vì sự kiện không có trường này | `OrderShipmentReturnedHandler.cs:31`, `:88`, `:108-109` — ✅ code `W30-2h` |
| D-670 / D-671 | §12: cổng từ chối ra `409`/`400` không có mã; §7.3: hỏi cổng 2 lần có backoff; §8.5: metric chưa rõ không có nhãn kết quả | §1 E9/E18, §3.3 #3–#5, §6.1, §6.2 `Return:0016`, §7.3, §8.5, §12, TC-17, TC-19, TC-51 | `OrderReturnAppService.HoanQuaCongAsync`; `PaymentRefundPort.ExecuteAsync`; `ReturnRefundReconcileJob` — ✅ code `W30-2f`, tắt mặc định, route từ `W30-2g` (§36) |
| (hiện trạng) | §0, §14.4, §15.2: `Sales`/`Money`/`XC-002`/`SAL-003`/`.Contracts`/`RefundAsync` "chưa có" | Cập nhật ✅/🔶 theo code: Sales, `Money`, `IIdempotencyGuard`, trục 4, `RefundAsync` thật đã có; `OrdRefunds`, `RefundStatus` có từ `W30-2a`; port phần hoàn tay và ETO từ `W30-2e`, phần hoàn qua cổng từ `W30-2f` | `MoneyAllocator.cs:21`; `IdempotencyGuard.cs:27`; `VnPayPaymentProvider.cs:235` |

§6 API đã đối chiếu với code ở `W30-2g`. Việc chưa sửa (có chủ ý): §3 bảng cạnh chưa đối chiếu từng cạnh với `OrderReturn.cs`; câu hỏi `Q1`–`Q7`, `Q9`, `Q10` giữ `Open` vì chưa có `D-xx` trả lời; `Q8`, `Q26` đã `Closed` (`D-672`); `Q11`–`Q21` đã `Closed` (`D-132`…`D-138`, `D-609`, `D-654`, `D-656`, `D-657`), `Q23`…`Q25` cũng vậy (`D-662`, `D-668`, `D-669`); `Q22`, `AQ11`, `AQ12`, `AQ13` còn `Open` (§15.1).





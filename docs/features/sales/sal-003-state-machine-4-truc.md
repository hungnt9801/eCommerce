# `SAL-003` — State machine 4 trục và lịch sử trạng thái

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `SAL-003` |
| **Module** | **Sales** — hiện entity `Order`/`OrderLine` nằm ở app (`src/eCommerce.Domain/Entities/Orders/Order.cs`); kế hoạch tách sang `modules/Sales/eCommerce.Sales.Domain` ở GĐ1 |
| **Giai đoạn** | **GĐ1 — Bán được trên website** (theo `docs/implementation-plan.md` Phụ lục A.3, dòng `SAL-003`) |
| **Ưu tiên** | **Must have** — mọi thao tác đổi trạng thái đơn đều đi qua đây |
| **Trạng thái** | 🟡 **ĐANG TRIỂN KHAI** — **lát cắt 1 + ETO xong 24/10/2026** (§16: 4 trục + guard + lịch sử + ETO/outbox + migration 42/43) · 🚧 **còn 6 nợ** ở §16.2 (`RowVersion`, ETO/outbox, API, setting, job, metric, UI) ⇒ **CHƯA** đủ DoD §14.3, **không** được nói "đã xong" |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + BA vận hành** |
| **Phiên bản / ngày** | `v0.1 — 14/10/2026` · **CR-1.1 — 22/12/2026** (additive, `D-626`: hàm `Order.CapNhatCodTheoVanDon` + mã `eCommerce:Order:0013` cho consumer `CodAdjustmentConfirmedEto` của `SHP-003` — §7.5; CR-1.1 sửa DOCREV `SAL-003-cr1` P3 #2–#5 + nợ `SAL-003-Q8` (`D-633`); tạm duyệt M2 theo `D-632`, **chưa** duyệt người) · **CR-2 — 23/12/2026** (`D-609`: ngoại lệ chéo trục cho trục 3 + nhãn `Delivered` + `ReturnRejected` — §3.1, ✅ đã ký `D-658`, code ở `W30-2a`; trả nợ `SAL-003-Q8` — `D-633`) · **CR-3 — 23/12/2026** (`D-135`, `D-652`: huỷ phiếu trả đưa đơn về `Open`, hai API trả hàng cũ chỉ báo lỗi, hàng 28 theo code — §3.2, ✅ đã ký `D-658`; a ở `W30-2a`, c ở `W30-2b`) |
| **Tài liệu liên quan** | `XC-001` (tiền, cấm `==` — §0.1 D3) · `XC-002` (`OrderStatusChangedEto`, `AggregateVersion`, idempotency 4 biên vào) · `XC-003` (khoá phân tán) · `XC-004` (`[Authorize]` cấp class, permission) · `XC-005` (metric/log) · `SAL-002` (đặt hàng) · `SAL-004` (huỷ đơn & compensation) · `SAL-005` (webhook đơn từ sàn) · `SAL-006` (RMA) · `REC-001`/`REC-002` (đối soát) · `SHP-003` (COD) · `docs/business-modules-proposal.md` §6.4 · `docs/templates/feature-design-template.md` |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `SAL-003` chốt **vòng đời trạng thái của đơn hàng** thành **4 trục trực giao** — *(1) thực hiện*,
*(2) tài chính*, *(3) đối soát*, *(4) kết thúc (trả hàng / huỷ)* — cộng một trường **`DerivedStatus` suy ra**
(chỉ để hiển thị và tương thích ngược), một **bảng chuyển trạng thái có guard** ném lỗi khi sai, và một
**nhật ký trạng thái append-only** (`OrderStatusHistory`) để trả lời được câu hỏi *"ai đổi, lúc nào, từ đâu sang đâu,
vì sao"*.

**Vì sao không dùng 1 trục như code hiện tại:** trong repo hiện chỉ có **một** enum trạng thái đơn
(`src/eCommerce.Domain.Shared/Enums.cs:50-59`, 7 giá trị) + một `PaymentStatus` (`:61-69`). Với một trục duy nhất,
ca **phổ biến nhất ở Việt Nam** — *"đã giao hàng nhưng CHƯA thu tiền"* (COD) — **không biểu diễn được**: không có
giá trị nào vừa nghĩa "đã giao" vừa nghĩa "chưa thu tiền". nopCommerce phải tách 3 trục trực giao vì đúng lý do này
(`docs/business-modules-proposal.md:214-231`); ta giữ 3 trục của họ và **thêm trục thứ 4 `ReconciliationStatus`**
mà nopCommerce **hoàn toàn không có** (cùng nguồn, dòng 229).

**🚨 Vấn đề nghiêm trọng nhất phát hiện được trong code hiện tại:** state machine **chưa tồn tại** — trạng thái đơn
được đặt bằng một setter **không có guard nào**:

| Hiện trạng | Bằng chứng (đã đọc) | Hệ quả |
|---|---|---|
| `Order.SetStatus(OrderStatus status) => Status = status;` — gán thẳng, **không kiểm tra** chuyển trạng thái hợp lệ | `src/eCommerce.Domain/Entities/Orders/Order.cs:111` | `Completed → Pending`, `Cancelled → Shipped`, … **đều được chấp nhận im lặng** ⇒ vi phạm quy ước #11 (state machine phải ném lỗi) |
| `Order.PaymentStatus` là property **công khai có setter công khai** | `src/eCommerce.Domain/Entities/Orders/Order.cs:33` | Bất kỳ tầng nào cũng ghi đè trạng thái tiền mà **không** qua guard, **không** để lại lịch sử |
| `Order.ExternalOrderId` / `ChannelShopId` / `CustomerId` setter công khai | `Order.cs:21,27,29` | Webhook sàn có thể sửa khoá idempotency của đơn |
| **Không có** entity `OrderStatusHistory`; **không có** DbSet tương ứng | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:43-45` (chỉ có `Orders`, `OrderLines`); `grep OrderStatusHistory` toàn repo = **0** kết quả trong `src/` | **Không trả lời được** "ai đổi trạng thái lúc nào" — trong khi `docs/implementation-plan.md:180` đã liệt kê `OrderStatusHistory` là entity của module Sales |
| **Không có** `RowVersion`/concurrency token trên `Order` | `eCommerceDbContext.cs:162-192` không cấu hình `.IsRowVersion()`; migration `20261013024226_Fix_NullableTenantId_UniqueIndexes.cs` không tạo cột nào như vậy | Hai người cùng đổi trạng thái ⇒ **last-write-wins im lặng** |
| Trạng thái sai **không** ném lỗi ở tiền thanh toán: `PaymentTransaction.MarkSucceeded` **trả `false`** khi giao dịch đã `Succeeded` | `modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs:96-99` | Đây là ca "guard im lặng" mà `XC-002` §0 bài học #4 và `XC-002` BR-009 **cấm**; test hiện tại còn **khẳng định** hành vi này (`test/eCommerce.Tests/Domain/OrderAndInventoryTests.cs:105-117`) ⇒ xem §15.2 **F2** |

⇒ Tài liệu này biến các phát hiện trên thành **BR có mã + test tự động** (§1, §14) và **kế hoạch sửa** (§11, §15.2).

**Phạm vi:**
- ✅ Định nghĩa **4 trục trạng thái** + giá trị hợp lệ + quy tắc suy ra `DerivedStatus`.
- ✅ **Bảng chuyển trạng thái có guard** cho cả 4 trục; **mọi chuyển sai ⇒ NÉM LỖI có mã**.
- ✅ **Ai được phép chuyển** (khách / nhân viên / webhook sàn / job hệ thống) + permission tương ứng.
- ✅ **Nhật ký trạng thái append-only** (`OrderStatusHistory`): cột, index, quy tắc ghi, quy tắc cấm sửa/xoá.
- ✅ **`AggregateVersion`** đơn điệu theo từng trục + **`RowVersion`** + `UPDATE … WHERE` để chống 2 luồng ghi đè nhau.
- ✅ **`OrderStatusChangedEto`** phát trong cùng Unit of Work (outbox) — khớp `XC-002` §7.1.
- ✅ Khoá phân tán theo đơn + mã lỗi + migration + test case.

**Không nằm trong phạm vi:**
- ❌ **Tạo đơn / tính lại giá / giữ chỗ tồn kho** — thuộc `SAL-002`.
- ❌ **Nghiệp vụ huỷ đơn & bù trừ (compensation)** — thuộc `SAL-004`; ở đây chỉ định nghĩa **trạng thái** huỷ và guard.
- ❌ **Luồng RMA đầy đủ** (tạo phiếu trả, nhập lại kho, hoàn tiền từng phần) — thuộc `SAL-006`; ở đây chỉ định nghĩa **trục kết thúc**.
- ❌ **Đối soát thật** (khớp sao kê, settlement sàn, đối soát COD) — thuộc `REC-001`/`REC-002`/`SHP-003`; ở đây chỉ định nghĩa **các trạng thái đối soát** mà `REC-*` sẽ ghi vào.
- ❌ **Hạ tầng outbox/inbox, DLQ, `IIdempotencyGuard`** — thuộc `XC-002`.
- ❌ **Sơ đồ bảng `Discrepancy`** (chi tiết lệch) — thuộc `REC-001`.
- ❌ **Sửa `PaymentTransaction` của PaymentHub** — chỉ **ghi nhận** phát hiện F2 và chuyển cho module sở hữu (§15.2).

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **D1** | **4 trục trực giao**, không dùng 1 enum trạng thái đơn | (a) giữ 1 trục như code hiện tại · (b) 3 trục theo nopCommerce · (c) **4 trục** (3 của nopCommerce + `ReconciliationStatus`) | Ca COD *"đã giao nhưng chưa thu tiền"* **không biểu diễn được** với 1 trục. Trục thứ 4 là **bắt buộc** cho VN: tiền từ sàn/COD về **sau** khi giao, và **có thể lệch** (`docs/business-modules-proposal.md:229,275-278`) | Mọi truy vấn/báo cáo phải nói rõ **trục nào**; UI phải hiển thị nhiều trục; thêm 4 cột + 1 bảng lịch sử |
| **D2** | **`DerivedStatus` là giá trị SUY RA**, không phải cột người dùng sửa | (a) cho phép sửa tay · (b) suy ra thuần trong domain · (c) cột lưu sẵn + suy ra lại mỗi lần ghi | Cho sửa tay ⇒ **hai nguồn sự thật** ⇒ lệch với 4 trục (đúng loại lỗi F1 của `XC-003`). Lưu sẵn để **truy vấn danh sách** nhanh, nhưng **chỉ** domain được ghi | `DerivedStatus` **không** có setter công khai; có **test** khẳng định nó luôn khớp 4 trục (**TC-21**) |
| **D3** | Tách **`FulfillmentStatus`** khỏi `OrderStatus` hiện tại (không tái dùng enum cũ) | (a) mở rộng `OrderStatus` thêm giá trị · (b) enum mới `FulfillmentStatus` + giữ `OrderStatus` làm `DerivedStatus` | Enum `OrderStatus` hiện có **7 giá trị trộn 2 nghĩa** (`Cancelled`/`Returned` là trục kết thúc, `Shipped` là trục thực hiện). Mở rộng nó ⇒ mỗi lần thêm giá trị phải tự hỏi "giá trị này thuộc trục nào" | Giữ tên `OrderStatus` làm **derived** (không phá code/tests hiện có); thêm `FulfillmentStatus`, `ReconciliationStatus`, `ReturnStatus`, `IsCancelled` |
| **D4** | Chuyển trạng thái **CHỈ** qua phương thức domain có guard; `SetStatus` **bị xoá** | (a) giữ `SetStatus` cho tiện · (b) `ExecuteTransition(...)` duy nhất + xoá setter | Giữ `SetStatus` ⇒ đường vòng **không guard** tồn tại mãi. Đây **chính là** bất biến #11 của dự án | Mọi chỗ gọi `SetStatus` phải sửa; có **test reflection** chặn setter công khai trên trục (**TC-20**) |
| **D5** | **Guard ở 2 tầng**: domain (đọc bảng chuyển) + **DB** (`RowVersion` + `UPDATE … WHERE`) | (a) chỉ domain · (b) chỉ DB · (c) cả hai | Kiểm tra trong bộ nhớ **không** chống được 2 luồng song song (bài học thật ở Phase 0 và D8 của `XC-002`). DB là hàng rào cuối | Mọi bảng trạng thái có `RowVersion`; `ExecuteUpdateAsync` có điều kiện và **kiểm số dòng bị ảnh hưởng**, `0` dòng ⇒ **NÉM** |
| **D6** | **`AggregateVersion` theo TỪNG TRỤC**, không theo cả đơn | (a) một version cho cả đơn · (b) version riêng mỗi trục · (c) không dùng version (tin vào `RowVersion`) | `XC-002` §7.4 yêu cầu `version > AppliedVersion + 1` ⇒ DLQ `OutOfOrder`. Nếu **một** version cho 4 trục thì hai sự kiện **khác trục** (không hề xung đột) sẽ bị coi là **thiếu bản trung gian** ⇒ DLQ giả | `OrderStatusHistory` phải ghi `Axis`; mỗi trục có bộ đếm riêng; ETO mang cả `Axis` + `AggregateVersion` |
| **D7** | **Lịch sử trạng thái là APPEND-ONLY** trong tầng domain + ràng buộc DB | (a) cho sửa `Reason`/`Note` sau · (b) cấm sửa/xoá | Lịch sử trạng thái là **chứng từ** (dùng khi tranh chấp với khách/sàn). Sửa được ⇒ **mất giá trị chứng cứ**. Cùng nguyên tắc với sổ cái kho (`src/eCommerce.Domain/Entities/Inventory/StockLedger.cs:80-83`) | Bổ sung tại chỗ: `Note` trên lịch sử **cũng** chỉ ghi một lần |
| **D8** | Ghi lịch sử **trong cùng transaction** với đổi trạng thái; phát ETO **cùng UoW** (outbox) | (a) ghi lịch sử sau, qua job · (b) cùng transaction | Ghi sau ⇒ có cửa sổ **trạng thái đã đổi mà chưa có lịch sử** ⇒ vi phạm bất biến "mọi chuyển trạng thái đều có lịch sử" | Không thể "quên" ghi lịch sử: nó nằm trong chính phương thức chuyển trạng thái |
| **D9** | Mã lỗi **`eCommerce:Order:*`** đặt tại `eCommerceConsts.ErrorCodes` (app) | (a) đặt trong module · (b) app | **Hiện tại** entity Order ở `src/` ⇒ app sở hữu; khi tách module Sales (GĐ1) **chuyển mã lỗi về** `SalesErrorCodes` của module — đúng quy ước "module sở hữu hằng số của mình" (`XC-003` D3, `eCommerceConsts.cs:80-84`) | Ghi rõ nợ di chuyển ở §11; **cấm** định nghĩa trùng ở 2 nơi (bài học F1 `XC-003`) |
| **D10** | **`Cancelled` là trạng thái hấp thụ** (absorbing) | (a) cho phép mở lại đơn đã huỷ · (b) hấp thụ | Mở lại đơn đã huỷ ⇒ tồn kho/tiền đã bù trừ (`SAL-004`) mà đơn sống lại ⇒ **sai dữ liệu**. Muốn bán lại ⇒ **tạo đơn mới** | Mọi chuyển dịch từ `Cancelled`/`Returned` ⇒ **NÉM** `eCommerce:Order:0006`. **Ngoại lệ chéo trục:** trục 2 (đã có — §16.3 L6) và trục 3 (CR-2, `D-609`, từ `W30-2a` — §3.1); cạnh trục 4 (hàng 30) **không** có ngoại lệ |
| **D11** | Trạng thái `PaymentStatus` của `Order` **chỉ** được ghi bởi consumer của `PaymentSucceededEto` (PaymentHub) hoặc IPN **đã xác thực chữ ký** | (a) cho UI/nhân viên đặt "đã thanh toán" tay · (b) chỉ hệ thống | Đặt tay "đã thu tiền" mà **không** có giao dịch ⇒ lệch sổ quỹ, và `REC-001` sẽ báo lệch vĩnh viễn. Quy ước #10 đã có: *"ReturnUrl KHÔNG phải bằng chứng thanh toán"* (`PaymentTransaction.cs:28-31`) | Nhân viên **không** có đường đặt `Paid` tay; ngoại lệ phải qua permission riêng + ghi `Reason` (**chưa mở ở GĐ1**) |
| **D12** | Khoá phân tán theo đơn: **`ecommerce:order:{tenantId}:{orderId}`** (có tiền tố) | (a) `order:{tenantId}:{orderId}` (đang ghi ở `XC-002` §8.2) · (b) `ecommerce:order:…` | `XC-003` §5.4 **đã kiểm chứng bằng `redis-cli MONITOR`** rằng tiền tố thật do `KeyPrefix = "ecommerce:"` sinh ra ⇒ khoá **phải** viết **đủ** tiền tố trong tài liệu để `grep "ecommerce:"` liệt kê được **toàn bộ** khoá (NFR-006 của `XC-003`) | SAL-003 (module sở hữu miền đơn) **đăng ký** hàm sinh khoá; `XC-002` §8.2 cần sửa `order:…` → `ecommerce:order:…` — xem §15.2 **F3** |

> 📌 **Ghi lại phương án BỊ LOẠI:** *"dùng 1 enum + `OrderStatusHistory` để suy ra trạng thái hiện tại"* — bị loại vì
> mỗi lần đọc trạng thái phải quét toàn bộ lịch sử (không dùng được index theo trạng thái), và **không** trả lời được
> câu hỏi vận hành phổ biến nhất: *"đơn nào chưa thu tiền?"*.

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `SAL-003` |
| **Use Case Name** | Chuyển trạng thái đơn hàng trên 4 trục **có guard, có lịch sử, không mất dữ liệu** |
| **Description** | *"Là hệ thống bán hàng đa kênh, tôi muốn mọi thay đổi trạng thái đơn đi qua **một** cửa có kiểm tra, để không bao giờ có đơn 'giao hàng rồi mà quay lại chờ xử lý', và luôn trả lời được **ai đổi, lúc nào, vì sao**."* |
| **Actor(s)** | **Khách hàng** (chỉ huỷ/yêu cầu trả khi đủ điều kiện) · **Nhân viên vận hành** (đóng gói, giao, giao thất bại) · **Kế toán** (đánh dấu đối soát) · **Webhook sàn** (`SAL-005`) · **IPN cổng thanh toán** (PaymentHub) · **Job hệ thống** (quá hạn, đối soát) |
| **Priority** | **Must have** |
| **Trigger** | (a) nhân viên bấm hành động trên UI đơn; (b) webhook sàn báo `shipped`/`delivered`/`cancelled`; (c) IPN cổng thanh toán xác nhận tiền; (d) job đối soát/COD cập nhật trục đối soát; (e) khách yêu cầu huỷ |
| **Pre-Condition(s)** | • **Tenant hiện tại** (`TenantId` từ `ICurrentTenant`) — bắt buộc; `Order` là `IMultiTenant` (`Order.cs:10-12`).<br>• **Kênh bán** (`ChannelCode`) — bắt buộc với đơn từ sàn; **có** trên `Order` (`Order.cs:17-18`).<br>• Đơn **đang tồn tại** và **chưa ở trạng thái hấp thụ** trên trục sắp đổi (`Cancelled`, `Returned`, `ReturnApproved`).<br>• Người gọi có **permission** tương ứng (§9) — `[Authorize]` ở **cấp class** (`XC-004` D3).<br>• Nếu là webhook/IPN: **đã qua** `IIdempotencyGuard` của `XC-002` (BR-004 của `XC-002`).<br>• `ExpectedVersion` (phiên bản phiên bản của trục) đã được đọc ở request trước — nếu client gửi. |
| **Post-Condition(s)** | • Đúng **một** trục đổi giá trị; 3 trục còn lại **không đổi**.<br>• Có **đúng một** bản ghi `OrderStatusHistory` mới, **append-only**, mang `FromStatus`, `ToStatus`, `Axis`, `ActorType`, `ActorId`, `ReasonCode`, `CorrelationId`, `OccurredAtUtc`, `VersionAfter`.<br>• `AggregateVersion` **của trục đó** tăng **đúng 1**.<br>• `DerivedStatus` được tính lại và **khớp** 4 trục.<br>• Phát **đúng một** `OrderStatusChangedEto` **trong cùng Unit of Work** (ghi outbox cùng transaction — `XC-002` BR-001).<br>• Mọi chuyển dịch **sai** ⇒ **không** có thay đổi nào trong DB (rollback) và **có** exception mang mã `eCommerce:Order:*`. |
| **Basic Flow** | 1. App service (`Sales`) mở **Unit of Work**; kiểm tra permission cấp class (`[Authorize]`).<br>2. Giành **khoá phân tán** `eCommerceConsts.LockKeys.Order(TenantId, orderId)` (timeout theo `XC-003` D8).<br>3. Nạp `Order` **kèm lịch sử** nếu cần; đọc `RowVersion` hiện tại.<br>4. Gọi **một** phương thức domain: `order.ExecuteTransition(new OrderTransitionRequest(axis, toStatus, actorType, actorId, reasonCode, correlationId, expectedAxisVersion))`.<br>5. Domain tra **bảng chuyển trạng thái** (§3): không có cạnh hợp lệ ⇒ **NÉM** `eCommerce:Order:0001` (thông điệp có `axis`, `from`, `to`).<br>6. Kiểm tra guard riêng của cạnh (ví dụ `Paid` yêu cầu có `PaymentTransaction` đã `Succeeded`).<br>7. `expectedAxisVersion` lệch ⇒ **NÉM** `eCommerce:Order:0003`.<br>8. Ghi trạng thái mới + `AggregateVersion[axis]++` + `DerivedStatus` mới; **thêm** một `OrderStatusHistory` (**append-only**).<br>9. Phát `OrderStatusChangedEto` (outbox, cùng transaction) — `XC-002` §7.1.<br>10. Lưu bằng `UPDATE … WHERE Id = @id AND RowVersion = @rv AND <Axis> = @from`; **số dòng ảnh hưởng `0`** ⇒ **NÉM** `eCommerce:Order:0002`.<br>11. Commit; nhả khoá; ghi metric `sales_order_transition_total{axis,from,to}`. |
| **Alternative Flow** | **A1: Chuyển do **webhook sàn** (`SAL-005`)** — đi qua `IIdempotencyGuard` **trước**; `actorType = MarketplaceWebhook`; `ReasonCode = <mã sự kiện sàn>`; **không** tin thứ tự ⇒ dùng `AggregateVersion` (D6).<br>**A2: Chuyển do **IPN thanh toán**** — chỉ PaymentHub gọi; `actorType = PaymentGateway`; guard bắt buộc: `PaymentTransaction.Status == Succeeded` **và** `ToMinorUnits()` khớp số tiền đơn (`XC-001` D3 — **cấm** so `==` trên `decimal`).<br>**A3: Chuyển do **job** (quá hạn không giao)** — `actorType = SystemJob`; job **phải** idempotent theo `{JobName}:{tenantId}:{kỳ}` (`XC-002` §7.3).<br>**A4: Chuyển **trùng** (cùng `Axis` + cùng `ToStatus` + cùng `VersionAfter` đã áp dụng)** — coi là **thành công idempotent**, ghi metric `sales_order_transition_duplicate_total`, **không** ghi lịch sử thứ hai, **không** ném lỗi (xem BR-011). |
| **Exception Flow** | **E1:** cạnh **không** có trong bảng chuyển ⇒ `BusinessException` **`eCommerce:Order:0001`** (kèm `axis`/`from`/`to`).<br>**E2:** `UPDATE … WHERE` ảnh hưởng **0 dòng** (RowVersion lệch) ⇒ **`eCommerce:Order:0002`** (không coi là thành công).<br>**E3:** `AggregateVersion` của trục lệch ⇒ **`eCommerce:Order:0003`**.<br>**E4:** thiếu `ActorId`/`ReasonCode` **hoặc** `actorType` không được phép trên cạnh ⇒ **`eCommerce:Order:0004`**.<br>**E5:** `axis` không nằm trong 4 trục (ví dụ `DerivedStatus`) ⇒ **`eCommerce:Order:0005`** — **cấm** ghi đè `DerivedStatus` trực tiếp.<br>**E6:** đơn đang ở trạng thái **hấp thụ** và cố chuyển tiếp ⇒ **`eCommerce:Order:0006`**.<br>**E7:** tiền không khớp (`PaymentSucceededEto` lệch số tiền đơn) ⇒ **`eCommerce:Order:0008`** — **không** đánh dấu `Paid`.<br>**E8:** Redis chết ⇒ khoá **vô hiệu** nhưng `RowVersion` + `UPDATE … WHERE` **vẫn** chặn (D5); hành vi fail-open theo `XC-003` D2/E2. |
| **Business Rules** | • **BR-SAL-003-001**: Mọi thay đổi trạng thái đơn **CHỈ** được thực hiện qua phương thức chuyển trạng thái của domain có guard; **cấm** setter công khai trên bất kỳ trục trạng thái nào; **cấm** tồn tại `Order.SetStatus(...)`.<br>• **BR-SAL-003-002**: **Mọi** chuyển trạng thái không có trong bảng chuyển (§3) **PHẢI NÉM LỖI** `eCommerce:Order:0001` — **cấm** no-op im lặng, **cấm** "bỏ qua nếu đã ở trạng thái đó" **trừ** ca A4 (trùng hợp lệ).<br>• **BR-SAL-003-003**: Đơn hàng có **đúng 4 trục** trạng thái: `FulfillmentStatus`, `PaymentStatus`, `ReconciliationStatus`, `ReturnStatus` (+ `IsCancelled`). **Cấm** thêm trục thứ 5 mà không sửa tài liệu này.<br>• **BR-SAL-003-004**: **Mỗi** lần chuyển trạng thái **PHẢI** sinh **đúng một** bản ghi `OrderStatusHistory` **trong cùng transaction**; `0` bản ghi ⇒ vi phạm; `2` bản ghi cho một chuyển dịch ⇒ vi phạm.<br>• **BR-SAL-003-005**: `OrderStatusHistory` là **APPEND-ONLY**: **cấm** UPDATE/DELETE ở tầng ứng dụng; **cấm** sửa `ReasonCode`/`Note` sau khi ghi.<br>• **BR-SAL-003-006**: Mọi chuyển trạng thái **PHẢI** có `ActorType` + `ActorId` (hoặc `SystemJob`/`MarketplaceWebhook` có định danh nguồn) + `ReasonCode`; thiếu ⇒ **NÉM** `eCommerce:Order:0004`.<br>• **BR-SAL-003-007**: Mọi chuyển trạng thái **PHẢI** đi kèm `CorrelationId` (từ `XC-005`) — để nối trạng thái với log/ETO.<br>• **BR-SAL-003-008**: `DerivedStatus` **CHỈ** do domain suy ra từ 4 trục; **cấm** mọi nguồn khác ghi vào (kể cả SQL tay, trừ migration backfill).<br>• **BR-SAL-003-009**: `AggregateVersion` **theo từng trục**, **tăng đúng 1** mỗi lần chuyển trạng thái của trục đó; **cấm** giảm, **cấm** nhảy cách.<br>• **BR-SAL-003-010**: Mọi chuyển trạng thái **PHẢI** có guard ở **tầng DB**: `UPDATE … WHERE RowVersion = @expected AND <Axis> = @fromStatus`; số dòng `0` ⇒ **NÉM** `eCommerce:Order:0002`.<br>• **BR-SAL-003-011**: Chuyển trạng thái **trùng hợp lệ** (A4: cùng trục, cùng đích, cùng phiên bản đã áp dụng) ⇒ **thành công idempotent**: **không** ghi lịch sử thứ hai, **không** ném lỗi, **có** metric.<br>• **BR-SAL-003-012**: `Cancelled` và `Returned` là trạng thái **hấp thụ** trên trục kết thúc; cố chuyển tiếp ⇒ **NÉM** `eCommerce:Order:0006`. Mở lại đơn ⇒ **tạo đơn mới**.<br>• **BR-SAL-003-013**: `PaymentStatus` của đơn **CHỈ** được ghi bởi PaymentHub/IPN **đã xác thực chữ ký** (`actorType = PaymentGateway`); **cấm** API người dùng đặt `Paid` — **kể cả** `eCommerce.Orders.Manage`.<br>• **BR-SAL-003-014**: `PaymentStatus → Paid` **PHẢI** kiểm tra số tiền khớp theo **minor units** (`XC-001` BR-003: **cấm** so sánh tiền bằng `==` trên `decimal`); lệch ⇒ **NÉM** `eCommerce:Order:0008`.<br>• **BR-SAL-003-015**: `ReconciliationStatus` **CHỈ** được ghi bởi job/module đối soát (`REC-001`/`REC-002`/`SHP-003`); **cấm** UI ghi tay.<br>• **BR-SAL-003-016**: `ReturnStatus → ReturnApproved` **PHẢI** có permission `Orders.Return.Approve` **và** tham chiếu tới phiếu trả của `SAL-006` (guard "có phiếu" — kiểm ở tầng app service).<br>• **BR-SAL-003-017**: Mọi chuyển trạng thái **PHẢI** phát `OrderStatusChangedEto` **trong cùng Unit of Work** (outbox — `XC-002` BR-001) mang `Axis`, `From`, `To`, `AggregateVersion`.<br>• **BR-SAL-003-018**: `AggregateVersion` trong ETO là **của trục** (`Axis`); consumer so theo `(OrderId, Axis)`; **cấm** so version giữa hai trục khác nhau.<br>• **BR-SAL-003-019**: Mọi chuyển trạng thái **PHẢI** nằm trong phạm vi khoá phân tán `ecommerce:order:{tenantId}:{orderId}` (D12) để giảm tranh chấp; **cấm** dựa **duy nhất** vào khoá (phải có D5).<br>• **BR-SAL-003-020**: `OrderStatusHistory` **PHẢI** có `TenantId` + là `IMultiTenant`; truy vấn lịch sử **luôn** lọc theo tenant.<br>• **BR-SAL-003-021**: Tiền trong ETO và trong lịch sử (nếu có) là `decimal` + mã tiền tệ; **cấm** `double`/`float` (`XC-001` BR-008).<br>• **BR-SAL-003-022**: **Cấm** đổi trạng thái đơn của **tenant khác** — kể cả khi biết `orderId`; trả **`404`** (không `403`) theo `XC-004` BR-008. |
| **Non-Functional Requirement** | • **NFR-SAL-003-001**: Kiểm tra guard trong domain (thuần bộ nhớ) p95 **< 1 ms**.<br>• **NFR-SAL-003-002**: Một lần chuyển trạng thái (khoá + đọc + ghi + lịch sử + outbox) p95 **< 100 ms**, p99 **< 300 ms** trên máy dev.<br>• **NFR-SAL-003-003**: **100 %** chuyển trạng thái thành công có **đúng 1** bản ghi lịch sử (kiểm bằng test đếm).<br>• **NFR-SAL-003-004**: Gửi lại **cùng một** yêu cầu chuyển trạng thái **100 lần** ⇒ **đúng 1** bản ghi lịch sử và **0** exception (idempotent — A4).<br>• **NFR-SAL-003-005**: Cách ly tenant: tenant A **không** đọc/ghi được lịch sử của tenant B (integration test 2 tenant).<br>• **NFR-SAL-003-006**: **100 %** chuyển trạng thái có `CorrelationId` trong log + ETO (`XC-005` BR-002/BR-003).<br>• **NFR-SAL-003-007**: **0** lần `UPDATE … WHERE` ảnh hưởng `0` dòng bị **coi là thành công** (kiểm bằng test + review).<br>• **NFR-SAL-003-008**: **0** property trục trạng thái có setter công khai (test reflection).<br>• **NFR-SAL-003-009**: **0** `double`/`float` trong entity/DTO/ETO của Sales (test reflection).<br>• **NFR-SAL-003-010**: Truy vấn lịch sử một đơn (mới nhất trước, 100 dòng) p95 **< 50 ms** với 1 triệu bản ghi lịch sử.<br>• **NFR-SAL-003-011**: **0** chuyển trạng thái vào `Cancelled`/`Returned` mà **sau đó** có chuyển dịch khác (bất biến hấp thụ, kiểm bằng job quét + test).<br>• **NFR-SAL-003-012**: Metric `sales_order_transition_total{axis,from,to}` **và** `sales_order_transition_rejected_total{axis,from,to,code}` tồn tại với nhãn **hữu hạn** (`XC-005` BR-009: **cấm** nhãn `orderId`). |

> ⚠️ **Quy ước #11 của dự án — nhắc lại vì đây là feature dễ vi phạm nhất:**
> *guard trạng thái sai **PHẢI NÉM LỖI** (hoặc ghi log có cấu trúc), **KHÔNG** im lặng.*
> Bằng chứng code hiện tại **vi phạm** quy ước này: `PaymentTransaction.MarkSucceeded` trả `false` và
> `Order.SetStatus` không kiểm tra gì (xem §0 và §15.2 F1/F2).

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    KH(("👤<br/>Khách hàng"))
    NV(("👤<br/>Nhân viên<br/>vận hành"))
    KT(("👤<br/>Kế toán"))
    WH(("🌐<br/>Webhook sàn"))
    IPN(("🌐<br/>IPN cổng TT"))
    JOB(("⚙️<br/>Job hệ thống"))

    subgraph SAL["📦 «State machine 4 trục — Sales»"]
        direction TB
        UC1(["«đổi trục thực hiện»"])
        UC2(["«đổi trục tài chính»"])
        UC3(["«đổi trục đối soát»"])
        UC4(["«đổi trục kết thúc»"])
        UC5(["«suy ra DerivedStatus»"])
        UC6(["«ghi lịch sử append-only»"])
        UC7(["«chặn chuyển sai & báo lỗi»"])
        UC8(["«phát OrderStatusChangedEto»"])
        class UC1,UC2,UC3,UC4,UC5,UC6,UC7,UC8 usecase;
    end

    N1["<b>Bất biến:</b><br/>«chuyển sai PHẢI ném lỗi»<br/>«lịch sử append-only, không sửa»"]
    N2["<b>Cấm:</b><br/>«setter công khai trên trục»<br/>«đặt Paid bằng tay»"]
    class N1,N2 note;

    NV --- UC1
    NV --- UC4
    KT --- UC3
    IPN --- UC2
    WH --- UC1
    KH --- UC1
    JOB --- UC3

    UC1 -. "«include»" .-> UC7
    UC2 -. "«include»" .-> UC7
    UC3 -. "«include»" .-> UC7
    UC4 -. "«include»" .-> UC7
    UC7 -. "«include»" .-> UC6
    UC6 -. "«include»" .-> UC5
    UC7 -. "«include»" .-> UC8
    UC6 -.- N1
    UC2 -.- N2
```

### Chú giải

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor (người dùng + hệ thống + hệ thống ngoài) |
| 🟦 Bầu dục xanh dương | Use Case |
| 🟨 Khung vàng | Note (bất biến / điều cấm) |
| `───` | Liên kết Actor ↔ Use Case |
| `-.«include».->` | Quan hệ bao hàm — **mọi** chuyển trạng thái đều **buộc** đi qua guard, lịch sử và ETO |

---

## 3. Sơ đồ trạng thái (state machine)

**Bốn trục trực giao — mỗi trục là MỘT state machine độc lập.** Chỉ được đổi **một** trục trong một giao dịch;
mọi chuyển dịch **không có cạnh** trong sơ đồ dưới đây ⇒ **NÉM LỖI** (`eCommerce:Order:0001`).

```mermaid
stateDiagram-v2
    state "TRỤC 1 - THỰC HIỆN (FulfillmentStatus)" as T1 {
        [*] --> F_Pending
        F_Pending --> F_Confirmed : guard co quyen Orders.StatusChange
        F_Confirmed --> F_Packing : guard co quyen Orders.StatusChange
        F_Packing --> F_AwaitingPickup : guard da tao van don SHP
        F_AwaitingPickup --> F_OutForDelivery : guard van don da lay
        F_OutForDelivery --> F_Delivered : guard SHP bao giao thanh cong
        F_OutForDelivery --> F_DeliveryFailed : guard SHP bao giao that bai
        F_DeliveryFailed --> F_OutForDelivery : guard giao lai
        F_DeliveryFailed --> F_Returning : guard qua so lan giao hoac khach tu choi
        F_Returning --> F_Returned : guard hang da ve kho
        F_Returned --> [*]
    }

    state "TRỤC 2 - TÀI CHÍNH (PaymentStatus)" as T2 {
        [*] --> P_Unpaid
        P_Unpaid --> P_PendingPayment : guard da tao yeu cau thanh toan
        P_PendingPayment --> P_Paid : guard IPN da xac thuc chu ky va khop minor units
        P_PendingPayment --> P_FailedPayment : guard IPN bao that bai
        P_FailedPayment --> P_PendingPayment : guard khach thu lai
        P_Paid --> P_PartiallyRefunded : guard SAL-006 hoan mot phan
        P_Paid --> P_Refunded : guard SAL-006 hoan toan bo
        P_PartiallyRefunded --> P_Refunded : guard hoan not phan con lai
    }

    state "TRỤC 3 - ĐỐI SOÁT (ReconciliationStatus)" as T3 {
        [*] --> R_NotRequired
        [*] --> R_AwaitingReconcile
        R_AwaitingReconcile --> R_Matched : guard REC khop so tien va phi
        R_AwaitingReconcile --> R_Mismatched : guard REC phat hien lech
        R_Mismatched --> R_Resolved : guard da xu ly lech
        R_Mismatched --> R_AwaitingReconcile : guard doi soat lai ky sau
        R_Matched --> [*]
        R_Resolved --> [*]
        R_NotRequired --> [*]
    }

    state "TRỤC 4 - KẾT THÚC (Return và Cancel)" as T4 {
        [*] --> E_Open
        E_Open --> E_ReturnRequested : guard khach hoac san yeu cau tra
        E_ReturnRequested --> E_ReturnApproved : guard co quyen Orders.Return.Approve
        E_ReturnRequested --> E_ReturnRejected : guard khong du dieu kien tra
        E_ReturnApproved --> E_Returned : guard nhan DU hang hoan - SAL-006 35
        E_ReturnRequested --> E_Open : guard huy phieu tra - CR-3 da ky D-658
        E_ReturnApproved --> E_Open : guard huy phieu tra chua nhan hang - CR-3 da ky D-658
        E_ReturnApproved --> E_PartiallyReturned : guard nhan MOT PHAN hang hoan - SAL-006 35
        E_PartiallyReturned --> E_Returned : guard nhan DU hang hoan - SAL-006 35
        E_Open --> E_Cancelled : guard duoc phep huy theo SAL-004
        E_ReturnRejected --> [*]
        E_Returned --> [*]
        E_Cancelled --> [*]
    }
```

**Bảng chuyển trạng thái & guard — TRỤC 1 (thực hiện).** Cột *"Nếu guard sai"*: **NÉM LỖI**, không im lặng.

> Bảng này là bản GĐ1, 9 giá trị; danh sách 18 giá trị và cạnh đang dùng xem mục [Đối chiếu mô hình Nhanh](#đối-chiếu-mô-hình-nhanh-23122026) (nợ `Q11`, `D-655`).

| # | Từ → Sang | Ai được chuyển | Guard (điều kiện cho phép) | Hành động kèm theo | Nếu guard sai |
|---|---|---|---|---|---|
| 1 | `Pending` → `Confirmed` | Nhân viên · Job | Đơn đã có tồn kho giữ chỗ (`INV-002`) và tổng tiền đã chốt | ghi lịch sử · ETO · `AggregateVersion[Fulfillment]++` | **`eCommerce:Order:0001`** |
| 2 | `Confirmed` → `Packing` | Nhân viên | Không có yêu cầu huỷ đang mở (`ReturnStatus = Open`) | như trên | **`0001`** |
| 3 | `Packing` → `AwaitingPickup` | Nhân viên · Job | Có vận đơn từ `SHP-001` (mã vận đơn không rỗng) | như trên | **`0004`** (thiếu tham chiếu vận đơn) |
| 4 | `AwaitingPickup` → `OutForDelivery` | Webhook (`SHP-002`) | Sự kiện vận đơn thuộc **đúng** tenant + đúng mã vận đơn | như trên | **`0001`** |
| 5 | `OutForDelivery` → `Delivered` | Webhook (`SHP-002`) | Sự kiện `delivered` đã xác thực nguồn | như trên | **`0001`** |
| 6 | `OutForDelivery` → `DeliveryFailed` | Webhook (`SHP-002`) | Sự kiện giao thất bại lần thứ `n` | như trên + `ReasonCode = GiaoThatBai` | **`0001`** |
| 7 | `DeliveryFailed` → `OutForDelivery` | Nhân viên · Job | `n < MaxDeliveryAttempts` (cấu hình tenant) | như trên | **`0004`** |
| 8 | `DeliveryFailed` → `Returning` | Nhân viên · Job | `n >= MaxDeliveryAttempts` **hoặc** khách từ chối nhận | như trên | **`0004`** |
| 9 | `Returning` → `Returned` | Job · Nhân viên | Hàng đã nhập lại kho (`INV-001` có bút toán `CustomerReturn`) | như trên | **`0001`** |
| 10 | `Returned` → *bất kỳ* | — | **KHÔNG** có guard nào cho phép | — | **`0006`** (hấp thụ) |

**Bảng chuyển trạng thái & guard — TRỤC 2 (tài chính).**

| # | Từ → Sang | Ai được chuyển | Guard | Hành động kèm theo | Nếu guard sai |
|---|---|---|---|---|---|
| 11 | `Unpaid` → `PendingPayment` | Hệ thống (`PaymentHub`) | Đã tạo `PaymentTransaction` với `IdempotencyKey` **ổn định** (`XC-002` BR-007) | lịch sử · ETO · `AggregateVersion[Payment]++` | **`0001`** |
| 12 | `PendingPayment` → `Paid` | **CHỈ** `PaymentGateway` (IPN đã xác thực chữ ký) | `PaymentTransaction.Status == Succeeded` **VÀ** `Amount.ToMinorUnits()` khớp tổng đơn **VÀ** cùng `Currency` | lịch sử · ETO · tăng version | **`0008`** nếu lệch tiền; **`0004`** nếu actor sai |
| 13 | `PendingPayment` → `FailedPayment` | `PaymentGateway` | IPN báo thất bại/huỷ | lịch sử · ETO | **`0001`** |
| 14 | `FailedPayment` → `PendingPayment` | Khách · Hệ thống | Số lần thử `< MaxPaymentAttempts` | lịch sử · ETO | **`0004`** |
| 15 | `Paid` → `PartiallyRefunded` | `eCommerce.Payments.Refund` | `0 < RefundedAmount < Amount` (so theo **minor units**) | lịch sử · ETO | **`0001`** |
| 16 | `Paid` → `Refunded` | `eCommerce.Payments.Refund` | `RefundedAmount == Amount` theo **minor units** | lịch sử · ETO | **`0001`** |
| 17 | `PartiallyRefunded` → `Refunded` | `eCommerce.Payments.Refund` | hoàn nốt phần còn lại | lịch sử · ETO | **`0001`** |
| 18 | `Refunded` → *bất kỳ* | — | **KHÔNG** cho phép (trừ khi `SAL-006` định nghĩa lại có tài liệu) | — | **`0006`** |

**Bảng chuyển trạng thái & guard — TRỤC 3 (đối soát).**

| # | Từ → Sang | Ai được chuyển | Guard | Ghi chú | Nếu guard sai |
|---|---|---|---|---|---|
| 19 | `NotRequired` → *bất kỳ* | — | **KHÔNG** — `NotRequired` là **hấp thụ** | dùng cho đơn không có tiền cần đối soát (đơn 0 đồng, huỷ trước khi thu) | **`0006`** |
| 20 | `AwaitingReconcile` → `Matched` | Job `REC-001`/`REC-002` | Số tiền + phí khớp sao kê/settlement theo **minor units** | `AggregateVersion[Reconciliation]++` | **`0001`** |
| 21 | `AwaitingReconcile` → `Mismatched` | Job `REC-001`/`REC-002` | Phát hiện lệch ⇒ **bắt buộc** tạo bản ghi `Discrepancy` (thuộc `REC-001`) | có `ReasonCode` = mã loại lệch | **`0004`** (thiếu `ReasonCode`) |
| 22 | `Mismatched` → `Resolved` | Kế toán · Job | Có `Discrepancy` đã đóng | — | **`0001`** |
| 23 | `Mismatched` → `AwaitingReconcile` | Job | Kỳ đối soát mới | — | **`0001`** |
| 24 | `Matched` / `Resolved` → *bất kỳ* | — | **KHÔNG** — **hấp thụ** | muốn đối soát lại ⇒ tạo **kỳ mới** | **`0006`** |

**Bảng chuyển trạng thái & guard — TRỤC 4 (kết thúc).**

| # | Từ → Sang | Ai được chuyển | Guard | Ghi chú | Nếu guard sai |
|---|---|---|---|---|---|
| 25 | `Open` → `ReturnRequested` | Khách · Webhook sàn · Nhân viên | Trong cửa sổ đổi trả (`ReturnWindowDays` theo tenant) **và** `FulfillmentStatus = Delivered` | CR-3 (§3.2 c, đã ký `D-658`, ✅ `W30-2b`): điều kiện không đổi, kiểm khi **tạo phiếu trả**, sai ⇒ `eCommerce:Return:0005`; **không** đặt guard này trong máy trạng thái (ngoại lệ đơn chưa giao — §3.2 "Còn ngoài CR-3") | **`0001`** |
| 26 | `ReturnRequested` → `ReturnApproved` | `eCommerce.Orders.Return.Approve` | Có phiếu trả của `SAL-006` tham chiếu đơn này | BR-016. CR-3 (§3.2 c, đã ký `D-658`, ✅ `W30-2b`): chỉ duyệt **trên phiếu**; gọi API cũ ⇒ `0010`; cùng ngoại lệ với hàng 25 | **`0004`** |
| 27 | `ReturnRequested` → `ReturnRejected` | `eCommerce.Orders.Return.Approve` | Không đủ điều kiện trả | có `ReasonCode` bắt buộc | **`0004`** |
| 28 | `ReturnApproved` → `Returned` | Nhân viên kho (nhận hàng hoàn, qua `OrderReturnService`) | Phiếu trả đã nhận đủ **toàn bộ** dòng trong một lần (phiếu `Received`); **không** đòi đã hoàn tiền | Ghi theo code ở CR-3 (§3.2 b, đã ký `D-658`) | **`0001`** |
| 29 | `Open` → `Cancelled` | Khách (đơn chưa giao) · Nhân viên | Theo `SAL-004` (chưa giao được, đã bù trừ giữ chỗ kho) | **hấp thụ** từ đây | **`0001`** |
| 30 | `Cancelled` / `Returned` / `ReturnRejected` → *bất kỳ* | — | **KHÔNG** — **hấp thụ** | **Bắt buộc** tạo đơn mới nếu bán lại (D10) | **`0006`** |
| 🆕 31 | `ReturnApproved` → `PartiallyReturned` | Nhân viên kho (nhận hàng hoàn, qua `OrderReturnService`) | Phiếu trả `Approved` **và** `GoodsStatus = PartiallyReceived` (**dòng nhận một phần**) **và** đơn đang `ReturnApproved` | 🆕 `PartiallyReturned = 6` — **append ở CUỐI dải**, số `0…5` **không** đổi (`SAL-006` §35, 29/10/2026) | **`0001`** |
| 🆕 32 | `PartiallyReturned` → `Returned` | Nhân viên kho (nhận hàng hoàn, qua `OrderReturnService` — như hàng 28, code không có Job) | Phiếu trả `Received` (**dòng nhận đủ** — đã nhận đủ **toàn bộ** dòng của phiếu) | `Returned` **mới** hấp thụ · `PartiallyReturned` **KHÔNG** hấp thụ · ❌ **không** huỷ được sau khi đã nhận hàng (`→ Cancelled` ⇒ `0001`) | **`0001`** / **`0006`** nếu đơn đã kết thúc khác |
| ✅ 33 | `ReturnRequested` → `Open` | Người huỷ phiếu trả, **chỉ** qua `OrderReturnService.HuyAsync` | Đang huỷ phiếu `Requested` của đơn này | CR-3 (§3.2 a, `D-135`), đã ký `D-658`, code ở `W30-2a` | **`0001`** |
| ✅ 34 | `ReturnApproved` → `Open` | như 33 | Đang huỷ phiếu `Approved` **chưa** nhận hàng, và phần tiền hoàn của phiếu cho phép huỷ — guard và mã lỗi của phiếu theo [SAL-006](sal-006-tra-hang-rma-hoan-tien.md) §3.1 #5 | như 33. `PartiallyReturned → Open` **vẫn cấm** (đã nhận hàng) | **`0001`** |

> ⚠️ **Trạng thái hấp thụ (absorbing):** `FulfillmentStatus.Returned`, `PaymentStatus.Refunded`,
> `ReconciliationStatus.{Matched,Resolved,NotRequired}`, `ReturnStatus.{Returned,ReturnRejected}`,
> `IsCancelled = true`. **Mọi** chuyển dịch **rời** khỏi trạng thái hấp thụ ⇒ **NÉM** `eCommerce:Order:0006`.
>
> **Quy tắc bất di bất dịch #11:** guard sai **phải NÉM LỖI có mã**, **không** no-op im lặng.
> Ngoại lệ **duy nhất** được phép "không lỗi" là **A4** (yêu cầu trùng hợp lệ, cùng trục + cùng đích + cùng phiên bản)
> — và khi đó **bắt buộc** có metric `sales_order_transition_duplicate_total`.

> 🆕 **`S14H` (29/10/2026) — trục 4 có thêm `PartiallyReturned` (nguồn chuẩn: `SAL-006` §35).**
> Enum `ReturnStatus.PartiallyReturned = 6` **append ở CUỐI dải** (`0…5` **không** đổi số — cột `OrdOrders.ReturnStatus`
> lưu `int`, đổi số là **diễn giải lại lịch sử**), thêm **đúng 2 cạnh** (31, 32 ở bảng trên): **không** cạnh tắt,
> **không** cạnh tự thân. `PartiallyReturned` **KHÔNG** phải trạng thái hấp thụ (còn đi tiếp được `→ Returned`)
> và **không** huỷ được sau khi đã nhận hàng (đã nhận hàng thì phải TRẢ HÀNG bằng chứng từ).
>
> 🔑 **`OrderStatus` tổng thể KHÔNG có giá trị mới.** `Status` là **giá trị SUY RA** (D2/§4.2) ⇒ đơn đã `Delivered`
> + `ReturnStatus = PartiallyReturned` **vẫn `Status = Completed`**. Vì vậy câu *"đã trả một phần?"* **phải** đọc ở
> **`ReturnStatus`** (hoặc `OrderReturn.GoodsStatus` nếu nhìn phiếu) — **không** đọc ở `Status`; thêm một giá trị cho
> *mức trả hàng* vào `OrderStatus` là **trục thứ 5 trá hình** (BR-003 cấm).

### 3.1 CR-2 (23/12/2026) — trục 3 ghi được sau khi đơn kết thúc, nhãn đơn bị từ chối trả (`D-609`)

> **Trạng thái:** ✅ **đã có code ở `W30-2a`** (`Order.cs:656`, `OrderStateMachine.cs:354`); cột "Code hôm nay" dưới đây là code trước CR-2. Người đã ký `SAL-006` Q17 = (a) ở [biên bản 22/12/2026](../../bien-ban-duyet-gd3-3-2026-12-22.md).
> CR gồm **đúng hai điểm** dưới đây. Bảng cạnh ở trên (kể cả hàng 30), `LaHapThu`, `DerivedStatus` (§4.2) và mọi BR **không đổi**.

| # | Chỗ sửa | Code hôm nay | Sau CR-2 |
|---|---|---|---|
| a | Guard chéo trục trong `Order.Chuyen` (`modules/Sales/eCommerce.Sales.Domain/Order.cs:651-661`; `D-609` ghi `:612` theo số dòng cũ) | Đơn `IsCancelled` hoặc `ReturnStatus ∈ {Returned, Cancelled, ReturnRejected}` ⇒ mọi trục trừ `Payment` NÉM `eCommerce:Order:0006` | Miễn thêm `Reconciliation`, cùng cách và cùng phạm vi với `Payment`. Trục 1 và trục 4 **vẫn** NÉM `0006` |
| b | Nhánh `Delivered` của `OrderStateMachine.NhanHienThi` (`modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs:349`) | `ReturnStatus = Open` ⇒ "Thành công"; mọi giá trị khác ⇒ "Đang hoàn" | `Open` **hoặc** `ReturnRejected` ⇒ "Thành công"; `ReturnRequested`, `ReturnApproved`, `PartiallyReturned` vẫn "Đang hoàn" |

- **Vì sao (a):** trục 3 là sự thật về tiền COD, cùng lý do đã miễn trục 2. Nếu chặn, `CodLine*Eto` của `REC-003` (`D-123`) đến sau khi đơn đã trả hoặc bị từ chối trả sẽ NÉM `0006` rồi vào DLQ.
- **Chỉ miễn guard chéo trục.** Luật riêng của trục 3 giữ nguyên: rời `Matched`/`Resolved`/`NotRequired` ⇒ `0006` (hàng 19, 24); không có cạnh ⇒ `0001`. Một lần chuyển hợp lệ vẫn sinh đúng 1 `OrderStatusHistory` + 1 `OrderStatusChangedEto` và **không** đổi `ReturnStatus`, `IsCancelled`, `Status`. `NFR-SAL-003-011` không đổi: ngưỡng đo chuyển dịch **rời** `Cancelled`/`Returned` (§13), không tính bản ghi trục 2/3.
- **Vì sao (b):** phiếu trả đã bị từ chối thì không còn việc hoàn nào đang chạy; tab "Thành công" của `OrderAppService` (`modules/Sales/eCommerce.Sales.Application/OrderAppService.cs:83-89`) đã xếp đơn này vào nhóm thành công.
- **Test:** `TC-31`, `TC-32`, `TC-33` đã có (§14.1).

### 3.2 CR-3 (23/12/2026) — huỷ phiếu trả đưa đơn về `Open`, hai API trả hàng cũ chỉ báo lỗi (`D-135`, `D-652`)

> **Trạng thái:** ✅ **đã ký `D-658`** ([biên bản 24/12/2026](../../bien-ban-duyet-gd3-3-wp30-2026-12-24.md)); **a ở `W30-2a`, c ở `W30-2b`**; b chỉ sửa tài liệu.
> **Không đổi:** BR, `LaHapThu`, hàng 30, `DerivedStatus` (§4.2), enum, cơ sở dữ liệu.

| # | Chỗ sửa | Trước CR-3 | Sau CR-3 |
|---|---|---|---|
| a | Hai cạnh 33, 34 trong `OrderStateMachine.TaoBangCanh` và lời gọi trong `OrderReturnService.HuyAsync` | Trục 4 có 7 cạnh, không cạnh nào về `Open`. Huỷ phiếu không đụng tới đơn ⇒ đơn kẹt `ReturnRequested`/`ReturnApproved`, không tạo được phiếu khác | 9 cạnh (`modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs:184-207`). Huỷ phiếu gọi `ChuyenKetThuc(Open, …, "HUY_TRA")` trong **cùng UoW** với phiếu (`modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:362-394`) |
| b | Hàng 28 | `NhanHangAsync` đưa đơn sang `Returned` ngay khi phiếu `Received`, không xem tiền; tài liệu lại đòi "đã hoàn tiền" | Code không đổi; tài liệu bỏ điều kiện "đã hoàn tiền". Tiền hoàn theo dõi ở trục 2 và ở phiếu trả |
| c | `RequestReturnAsync`, `ApproveReturnAsync` | Đổi trục 4 mà **không cần** phiếu trả, trái BR-016 | Luôn NÉM `eCommerce:Order:0010` ngay sau kiểm quyền, **trước** khi đọc đơn, kèm `lyDo` chỉ sang API phiếu trả (`modules/Sales/eCommerce.Sales.Application/OrderStatusAppService.cs:144-157`); áp cho cả duyệt lẫn từ chối. Giữ chữ ký, route, quyền |

- **Ánh xạ chặt (a):** phiếu `Requested` đòi đơn đang `ReturnRequested`; phiếu `Approved` đòi đơn đang `ReturnApproved`. Lệch ⇒ NÉM `eCommerce:Order:0001`, phiếu và đơn cùng rollback. Bảng cạnh không tự bắt được ca lệch chéo (phiếu `Requested`, đơn `ReturnApproved`) nên `HuyAsync` phải tự so trước khi chuyển, và không dùng nhánh "trùng đích thì bỏ qua" của `ChuyenDonAsync`.
- **Thứ tự làm (c):** điều kiện của hàng 25 ("đã giao" và cửa sổ `Orders.ReturnWindowDays`) trước CR-3 chỉ được kiểm trong `RequestReturnAsync`. `W30-2b` đã chuyển sang bước tạo phiếu (`OrderReturnService.KiemCuaSoDoiTraAsync`) trong **cùng commit** với lệnh ném; nếu không, không còn chỗ nào kiểm cửa sổ.
- **Còn ngoài CR-3:** `DonHangAppService.TraHangAsync` (đường cũ) vẫn đi `ReturnRequested → ReturnApproved → Returned` khi trả hết mà không có phiếu (`modules/Sales/eCommerce.Sales.Application/DonHangAppService.cs:417-421`). Theo `AQ10` (a) đã ký ở `D-658` (`D-653`, code ở `W30-2b`), đường này chỉ chặn **đơn đã giao** và **trả một phần**; đơn **chưa giao** trả hết vẫn đi 25 → 26 → 28 bằng đường này, vì đó là lối duy nhất đưa hàng về kho. Đây là **ngoại lệ** của hàng 25 (đòi `Delivered`), hàng 26, hàng 28 và BR-016 (đòi có phiếu), đã ký cùng `AQ10`. Vì vậy điều kiện "đã giao", cửa sổ và "có phiếu" phải kiểm ở `OrderReturnService`, **không** ở `Order.ChuyenKetThuc` hay bảng cạnh; đặt ở đó thì đơn chưa giao mất lối về kho (kiểm: `TC-48` (iii) của `SAL-006`).
- **Test:** `TC-34`…`TC-37` đã có (§14.1); ánh xạ chặt và rollback khi huỷ phiếu ở `TC-42` của [SAL-006](sal-006-tra-hang-rma-hoan-tien.md) §14.

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Sequence — chuyển trạng thái có guard, lịch sử append-only, outbox

```mermaid
sequenceDiagram
    actor NV as Nhan vien / Webhook / IPN
    participant API as HttpApi.Host
    participant LOCK as IAbpDistributedLock
    participant APP as Sales AppService
    participant DOM as Order aggregate
    participant DB as PostgreSQL
    participant OUT as AbpEventOutbox
    participant CON as Consumer

    NV->>API: yeu cau doi trang thai + token
    Note over API: xac thuc · permission cap class · mo Unit of Work
    API->>APP: goi app service
    APP->>LOCK: TryAcquire ecommerce order tenantId orderId
    LOCK-->>APP: handle hoac null theo XC-003
    APP->>DB: nap Order kem phien ban truc
    APP->>DOM: ExecuteTransition(axis, to, actor, reason, version)
    Note over DOM: tra bang chuyen trang thai, thieu canh thi NEM 0001
    Note over DOM: guard rieng cua canh, vi du Paid can PaymentTransaction Succeeded
    alt phien ban truc lech
        DOM-->>APP: nem eCommerce Order 0003
    else guard sai
        DOM-->>APP: nem eCommerce Order 0001 hoac 0004
    else hop le
        DOM->>DOM: dat trang thai moi, AggregateVersion cong 1, suy ra DerivedStatus
        DOM->>DB: them OrderStatusHistory APPEND-ONLY
        DOM->>OUT: phat OrderStatusChangedEto CUNG transaction
        APP->>DB: UPDATE WHERE RowVersion va truc cu
        alt 0 dong bi anh huong
            APP-->>API: nem eCommerce Order 0002
        else thanh cong
            APP-->>API: ket qua
            API-->>NV: 200
            OUT->>CON: relay phat theo nhip 2 giay
        end
    end
    Note over DB: RowVersion va UPDATE WHERE la hang rao cuoi neu Redis chet
```

### 4.2 Quyết định suy ra `DerivedStatus` (thứ tự ưu tiên — dừng ở nhánh đầu tiên đúng)

```mermaid
flowchart TD
    A["«đọc 4 trục»"] --> B{"«IsCancelled?»"}
    B -- "co" --> B1["«DerivedStatus = Cancelled»"]
    B -- "khong" --> C{"«ReturnStatus = Returned?»"}
    C -- "co" --> C1["«DerivedStatus = Returned»"]
    C -- "khong" --> D{"«Fulfillment = Returned?»"}
    D -- "co" --> D1["«DerivedStatus = Returned»"]
    D -- "khong" --> E{"«Fulfillment = Delivered hoac Returned»<br/>«va Payment = Paid hoac Refunded»"}
    E -- "co" --> E1["«DerivedStatus = Completed»"]
    E -- "khong" --> F{"«Fulfillment ∈ {AwaitingPickup, OutForDelivery, DeliveryFailed}»"}
    F -- "co" --> F1["«DerivedStatus = Shipped»"]
    F -- "khong" --> G{"«Fulfillment ∈ {Confirmed, Packing}»<br/>«hoac Payment ∈ {PendingPayment, Paid}»"}
    G -- "co" --> G1["«DerivedStatus = Processing»"]
    G -- "khong" --> H{"«Fulfillment = Pending va Payment = Unpaid»"}
    H -- "co" --> H1["«DerivedStatus = Pending»"]
    H -- "khong" --> I1["«DerivedStatus = Processing»<br/>«nhanh du phong, co log Warning»"]
```

> 📌 **Ghi rõ chênh lệch (thói quen tốt của tài liệu gốc):** `DerivedStatus` **không** phải nguồn sự thật.
> Khi UI hiển thị "Trạng thái" mà không hiển thị 4 trục, người dùng sẽ thấy **mâu thuẫn** ở ca COD:
> `DerivedStatus = Shipped` cùng lúc `PaymentStatus = Unpaid`. UI **phải** hiển thị trục tài chính **riêng**
> (xem §10) — nếu không sẽ bị báo là lỗi.
>
> 📌 **Nhánh dự phòng `I1` là "không rơi vào trường hợp nào"** — vẫn **phải** trả một giá trị (không ném lỗi, vì
> đây là hàm **thuần đọc**) nhưng **bắt buộc** ghi log `Warning` + metric `sales_order_derived_fallback_total`
> để phát hiện tổ hợp trạng thái chưa được thiết kế. Đây là **"log có cấu trúc thay vì im lặng"** — đúng tinh thần #11.

---

## 5. Mô hình dữ liệu

### 5.1 ERD

```mermaid
erDiagram
    OrdOrders {
        uuid Id PK
        uuid TenantId "tenant"
        varchar Number "so don, unique theo tenant"
        varchar ChannelCode "kenh ban"
        varchar ExternalOrderId "ma don phia san"
        int FulfillmentStatus "TRUC 1 - moi"
        int PaymentStatus "TRUC 2 - da co, mo rong"
        int ReconciliationStatus "TRUC 3 - moi"
        int ReturnStatus "TRUC 4 - moi"
        bool IsCancelled "TRUC 4 - moi"
        int Status "DerivedStatus - suy ra, khong sua tay"
        bigint FulfillmentVersion "moi"
        bigint PaymentVersion "moi"
        bigint ReconciliationVersion "moi"
        bigint ClosureVersion "moi"
        uint RowVersion "moi - optimistic concurrency"
        varchar Currency "ISO-4217"
        decimal GrandTotal "numeric 18,4"
    }
    OrdStatusHistory {
        uuid Id PK
        uuid TenantId "tenant"
        uuid OrderId FK "tro toi OrdOrders"
        varchar Axis "Fulfillment Payment Reconciliation Closure"
        int FromStatus "gia tri cu"
        int ToStatus "gia tri moi"
        varchar ActorType "Customer Staff SystemJob MarketplaceWebhook PaymentGateway Reconciliation"
        uuid ActorId "user id hoac guid job"
        varchar ReasonCode "ma ly do, bat buoc"
        varchar ReasonText "mo ta ngan, khong PII"
        varchar CorrelationId "XC-005"
        uuid EventId "khop OrderStatusChangedEto EventId"
        bigint VersionAfter "AggregateVersion cua truc sau khi doi"
        timestamptz OccurredAtUtc
        uint RowVersion "chong ghi de"
    }
    OrdOrderLines {
        uuid Id PK
        uuid OrderId FK
        varchar Sku
        int Quantity
        decimal UnitPrice "numeric 18,4"
    }
    OrdOrders ||--|{ OrdOrderLines : "co dong"
    OrdOrders ||--o{ OrdStatusHistory : "co lich su trang thai"
```

### 5.2 Bảng & cột (Data Dictionary)

#### 5.2.1 Bảng `OrdOrders` — **bổ sung cột** (bảng đã tồn tại)

Bảng đã có trong code: `eCommerceDbContext.cs:162-192` (`b.ToTable("OrdOrders")`), migration `20261009070214_Initial.cs:188-220`.
Dưới đây chỉ liệt kê **cột phải thêm**; các cột tiền/hệ thống hiện có **không đổi**.

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `FulfillmentStatus` | `int` | ✖ | **mới** — trục 1 | mặc định `Pending = 0`; enum `FulfillmentStatus` |
| `PaymentStatus` | `int` | ✖ | **đã có** (`Order.cs:33`) — trục 2 | **giữ nguyên tên**; chỉ mở rộng enum (thêm `FailedPayment`, xem §5.3 mapping) |
| `ReconciliationStatus` | `int` | ✖ | **mới** — trục 3 | mặc định `AwaitingReconcile` cho đơn có tiền; `NotRequired` cho đơn 0 đồng |
| `ReturnStatus` | `int` | ✖ | **mới** — trục 4 | mặc định `Open = 0` |
| `IsCancelled` | `bool` | ✖ | **mới** — trục 4 | mặc định `false`; `true` là **hấp thụ** |
| `Status` | `int` | ✖ | **đã có** (`Order.cs:31`) — nay là **`DerivedStatus`** | ⚠️ **không** có setter công khai; chỉ domain ghi (BR-008) |
| `FulfillmentVersion` | `bigint` | ✖ | **mới** — bộ đếm trục 1 | mặc định `0`; **+1** mỗi lần chuyển trạng thái trục 1 |
| `PaymentVersion` | `bigint` | ✖ | **mới** — bộ đếm trục 2 | như trên |
| `ReconciliationVersion` | `bigint` | ✖ | **mới** — bộ đếm trục 3 | như trên |
| `ClosureVersion` | `bigint` | ✖ | **mới** — bộ đếm trục 4 | như trên |
| `RowVersion` | `xid` *(PostgreSQL)* | ✖ | **mới** — optimistic concurrency | Npgsql map `uint RowVersion` + `.IsRowVersion()` ⇒ cột hệ thống `xid` (⚠️ **chưa kiểm chứng** trên Npgsql 10.0.3 — xem §15.1 Q3) |

**Index & ràng buộc** (bổ sung — index hiện có **giữ nguyên**)

| Loại | Cột | Mục đích |
|---|---|---|
| INDEX | `(TenantId, FulfillmentStatus, CreationTime)` | màn hình vận hành: "đơn cần đóng gói/giao" |
| INDEX | `(TenantId, PaymentStatus, CreationTime)` | màn hình kế toán: "đơn chưa thu tiền" (ca COD) |
| INDEX | `(TenantId, ReconciliationStatus, CreationTime)` | job đối soát quét đơn chờ đối soát |
| INDEX | `(TenantId, ReturnStatus, CreationTime)` | màn hình RMA (`SAL-006`) |
| CHECK | `FulfillmentVersion >= 0 AND PaymentVersion >= 0 AND ReconciliationVersion >= 0 AND ClosureVersion >= 0` | bộ đếm **không** âm |
| UNIQUE *(đã có)* | `(TenantId, Number)` **`NULLS NOT DISTINCT`** | ✅ **đã có trong migration** `20261013024226_Fix_NullableTenantId_UniqueIndexes.cs:52-54` |
| UNIQUE *(đã có)* | `(TenantId, ChannelCode, ExternalOrderId)` **có filter** + `NULLS NOT DISTINCT` | ✅ **đã có** — `eCommerceDbContext.cs:184-186` + migration dòng `56-59`; đây là hàng rào idempotency webhook |

> ⚠️ **Bất biến DB không thể diễn đạt bằng EF Core:** việc *"`Status` (derived) phải khớp 4 trục"* **không** viết được
> bằng CHECK constraint (hàm suy ra nằm trong code). Vì vậy nó được bảo vệ bằng **test** (`TC-21`) + **job quét đối
> chiếu hằng ngày** (`NFR-011`) — ghi rõ ở đây để không ai tưởng DB đang bảo vệ.

#### 5.2.2 Bảng `OrdStatusHistory` — **bảng MỚI** (nhật ký trạng thái, append-only)

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính (`FullAuditedEntity<Guid>`) | |
| `TenantId` | `uuid` | ✔ | tenant sở hữu | **bắt buộc** — entity `IMultiTenant` (`XC-004` BR-009) |
| `OrderId` | `uuid` | ✖ | FK → `OrdOrders.Id` | `DeleteBehavior.Cascade` theo aggregate |
| `Axis` | `varchar(24)` | ✖ | `Fulfillment` · `Payment` · `Reconciliation` · `Closure` | **lưu chuỗi** để đọc log/SQL dễ; enum trong C# |
| `FromStatus` | `int` | ✖ | giá trị trục **trước** | |
| `ToStatus` | `int` | ✖ | giá trị trục **sau** | |
| `ActorType` | `varchar(24)` | ✖ | `Customer` · `Staff` · `SystemJob` · `MarketplaceWebhook` · `PaymentGateway` · `Reconciliation` | BR-006 |
| `ActorId` | `uuid` | ✔ | user id, hoặc id job/lần chạy | nullable **chỉ** với `SystemJob` |
| `ReasonCode` | `varchar(64)` | ✖ | mã lý do (enum chuỗi; ví dụ `GiaoThatBai`, `KhachYeuCauHuy`, `IPNXacNhan`) | BR-006 |
| `ReasonText` | `varchar(512)` | ✔ | mô tả ngắn | ⚠️ **cấm** PII (`XC-005` BR-005); không nhận từ client tự do |
| `CorrelationId` | `varchar(64)` | ✖ | `XC-005` | để nối với log/ETO |
| `EventId` | `uuid` | ✖ | trùng `OrderStatusChangedEto.EventId` | cho phép tra chéo outbox ↔ lịch sử |
| `VersionAfter` | `bigint` | ✖ | `AggregateVersion` **của trục** sau khi đổi | BR-009 |
| `OccurredAtUtc` | `timestamptz` | ✖ | thời điểm **nghiệp vụ** | **không** dùng `CreationTime` của ABP làm nguồn sự thật |
| `RowVersion` | `xid` | ✖ | chống ghi đè | append-only ⇒ thực tế không bao giờ đổi |

**Index & ràng buộc**

| Loại | Cột | Mục đích |
|---|---|---|
| INDEX | `(TenantId, OrderId, OccurredAtUtc)` | truy vấn lịch sử một đơn, mới nhất trước (**NFR-010**) |
| INDEX | `(TenantId, Axis, OccurredAtUtc)` | báo cáo vận hành theo trục |
| INDEX | `(TenantId, ActorType, OccurredAtUtc)` | truy vết "ai làm gì" |
| UNIQUE | `(TenantId, OrderId, Axis, VersionAfter)` **`NULLS NOT DISTINCT`** | 🚨 **hàng rào cuối** chống ghi **hai** lịch sử cho cùng một phiên bản trục — nếu tầng ứng dụng sai (race), DB **chặn**, không tạo lịch sử trùng |
| CHECK | `FromStatus <> ToStatus` | một chuyển dịch **phải** đổi giá trị (không có "tự chuyển sang chính nó") |
| — | **Không** FK tới `AbpUsers` | lịch sử phải **sống được** khi user bị xoá (giữ `ActorId` thô) |

> 📌 **Vì sao `(TenantId, OrderId, Axis, VersionAfter)` là UNIQUE:** đây là **hàng rào DB** cho bất biến
> *"mỗi phiên bản của một trục chỉ có đúng một lịch sử"* — đúng tinh thần `XC-003` D2
> (*"bỏ lock đi, DB có chặn không?"*). Trả lời: **có**.

### 5.3 Ánh xạ enum: hiện tại → 4 trục (bắt buộc để migration không mất dữ liệu)

| Giá trị hiện có (`Enums.cs:50-59`) | Trục | Giá trị mới |
|---|---|---|
| `Pending = 0` | Trục 1 | `FulfillmentStatus.Pending` + `IsCancelled = false` + `ReturnStatus.Open` |
| `Confirmed = 1` | Trục 1 | `FulfillmentStatus.Confirmed` |
| `Processing = 2` | Trục 1 | `FulfillmentStatus.Packing` |
| `Shipped = 3` | Trục 1 | `FulfillmentStatus.OutForDelivery` *(gộp `AwaitingPickup` + `OutForDelivery` khi backfill)* |
| `Completed = 4` | Trục 1 + 2 | `FulfillmentStatus.Delivered` + giữ nguyên `PaymentStatus` hiện có |
| `Cancelled = 5` | Trục 4 | `IsCancelled = true` + `FulfillmentStatus.Pending` (trục 1 **đóng băng**) |
| `Returned = 6` | Trục 1 + 4 | `FulfillmentStatus.Returned` + `ReturnStatus.Returned` |

| Giá trị `PaymentStatus` hiện có (`Enums.cs:61-69`) | Giữ / đổi |
|---|---|
| `Unpaid = 0` | giữ |
| `Pending = 1` | **đổi tên** thành `PendingPayment = 1` (giá trị số **giữ nguyên**) |
| `Paid = 2` | giữ |
| `PartiallyRefunded = 3` | giữ |
| `Refunded = 4` | giữ |
| `Failed = 5` | **đổi tên** thành `FailedPayment = 5` (giá trị số **giữ nguyên**) |

> ⚠️ **Đổi tên thành viên enum nhưng GIỮ giá trị số** ⇒ dữ liệu cũ **không** phải backfill cho trục 2.
> Tuyệt đối **không** đánh số lại enum (bài học nopCommerce: *"enum có lỗ"* — `business-modules-proposal.md:261`).

---

## 6. Hợp đồng API

### 6.1 Application Service

| Mục | Giá trị |
|---|---|
| Interface | `IOrderStatusAppService` (đặt tại `eCommerce.Application.Contracts/Sales/`) — **hiện chưa có file nào** trong `src/eCommerce.Application.Contracts/` ngoài `Channels/` |
| Implementation | `OrderStatusAppService` (đặt tại `eCommerce.Application/Sales/`) — **chưa có** |
| `[Authorize]` | **cấp CLASS** (`XC-004` D3 / BR-001) + permission cụ thể ở từng method |

| Method | Input (DTO) | Output (DTO) | Permission | Ghi chú |
|---|---|---|---|---|
| `ChangeFulfillmentStatusAsync` | `ChangeFulfillmentStatusDto` | `OrderStatusDto` | `eCommerce.Orders.StatusChange` | nhân viên vận hành |
| `ChangeReconciliationStatusAsync` | `ChangeReconciliationStatusDto` | `OrderStatusDto` | `eCommerce.Orders.Reconciliation.Manage` | **chỉ** job/kế toán |
| `RequestReturnAsync` | `RequestReturnDto` | `OrderStatusDto` | `eCommerce.Orders.Return.Request` | CR-3 (§3.2 c, `D-652`, ký ở `D-658`; ✅ code `W30-2b`): **luôn NÉM `eCommerce:Order:0010`** kèm `lyDo`, ngay sau kiểm quyền, không đọc đơn (`modules/Sales/eCommerce.Sales.Application/OrderStatusAppService.cs:144-157`); trả hàng đi qua `IOrderReturnAppService.TaoPhieuAsync` |
| `ApproveReturnAsync` | `ApproveReturnDto` | `OrderStatusDto` | `eCommerce.Orders.Return.Approve` | như trên, cả duyệt lẫn từ chối; thay bằng `DuyetAsync`/`TuChoiAsync` của phiếu trả |
| `CancelOrderAsync` | `CancelOrderDto` | `OrderStatusDto` | `eCommerce.Orders.Cancel` | nghiệp vụ bù trừ thuộc `SAL-004` |
| `GetStatusHistoryAsync` | `Guid orderId` + `PagedResultRequestDto` | `PagedResultDto<OrderStatusHistoryDto>` | `eCommerce.Orders.History.View` | mới nhất trước |
| ~~`ChangePaymentStatusAsync`~~ | — | — | — | 🚫 **KHÔNG TỒN TẠI** — BR-013: trục tài chính **chỉ** PaymentHub/IPN ghi |

**DTO chung có `expectedVersion` (bắt buộc khi thao tác từ UI):**

```csharp
public class ChangeFulfillmentStatusDto
{
    public Guid OrderId { get; set; }
    public FulfillmentStatus ToStatus { get; set; }
    public long ExpectedVersion { get; set; }   // AggregateVersion của trục 1 đã đọc ở UI
    public string ReasonCode { get; set; } = default!;
    public string? ReasonText { get; set; }
}
```

### 6.2 REST endpoint

| Mục | Giá trị |
|---|---|
| Method / Route | ✅ **ĐÃ TRIỂN KHAI 24/10/2026** (route thật do conventional controller sinh): `POST /api/app/order-status/change-fulfillment-status` · `.../change-reconciliation-status` · `.../request-return` · `.../approve-return` · `.../cancel-order` · `GET /api/app/order-status/status-history/{orderId}`. 📌 **L7**: route khác §6.2 dự thảo (`/{orderId}/fulfillment`) vì ABP conventional đặt tên theo **method**, không theo path tuỳ ý — chấp nhận để **không** tự viết controller (mất auto-API). CR-3 (`D-658`, ✅ `W30-2b`): `.../request-return` và `.../approve-return` **giữ route** nhưng luôn trả lỗi `eCommerce:Order:0010`. |
| Authentication | `Bearer` (OpenIddict — `XC-004` D1) |
| Permission | xem bảng §6.1 |
| Content-Type | `application/json` |

**Request mẫu**

```json
{
  "orderId": "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
  "toStatus": 2,
  "expectedVersion": 3,
  "reasonCode": "DaDongGoiXong",
  "reasonText": "Đóng gói lúc 14:20, 2 kiện"
}
```

**Response mẫu**

```json
{
  "orderId": "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
  "fulfillmentStatus": 2,
  "paymentStatus": 1,
  "reconciliationStatus": 1,
  "returnStatus": 0,
  "isCancelled": false,
  "derivedStatus": 2,
  "fulfillmentVersion": 4,
  "paymentVersion": 1,
  "reconciliationVersion": 0,
  "closureVersion": 0,
  "historyEntryId": "9c8f1b7a-1a2b-4c3d-8e9f-0a1b2c3d4e5f"
}
```

**Mã lỗi nghiệp vụ** (đặt tại `eCommerceConsts.ErrorCodes` — hiện **chưa có**, xem §11)

| Mã | HTTP | Khi nào | Thông điệp |
|---|---|---|---|
| `eCommerce:Order:0001` | `409` | Chuyển trạng thái **không có** trong bảng chuyển (BR-002) | `Không thể chuyển trạng thái {axis} từ {from} sang {to}.` |
| `eCommerce:Order:0002` | `409` | `UPDATE … WHERE` ảnh hưởng **0 dòng** (RowVersion lệch — BR-010) | `Đơn hàng vừa bị thay đổi bởi người khác, vui lòng tải lại.` |
| `eCommerce:Order:0003` | `409` | `AggregateVersion` của trục lệch (BR-009) | `Phiên bản trạng thái không khớp, vui lòng tải lại.` |
| `eCommerce:Order:0004` | `400` | Thiếu `ActorId`/`ReasonCode` **hoặc** actor không được phép trên cạnh (BR-006) | `Thao tác này cần lý do và người thực hiện hợp lệ.` |
| `eCommerce:Order:0005` | `400` | Cố ghi vào `DerivedStatus` hoặc trục không tồn tại (BR-003/BR-008) | `Trục trạng thái không hợp lệ: {axis}.` |
| `eCommerce:Order:0006` | `409` | Đơn ở trạng thái **hấp thụ**, không chuyển tiếp (BR-012) | `Đơn hàng đã ở trạng thái kết thúc, không thể thay đổi. Hãy tạo đơn mới.` |
| `eCommerce:Order:0007` | `500` | Không ghi được lịch sử trạng thái (BR-004) | `Không ghi được lịch sử trạng thái.` *(chi tiết chỉ ở log)* |
| `eCommerce:Order:0008` | `409` | Số tiền IPN lệch số tiền đơn theo minor units (BR-014) | `Số tiền thanh toán không khớp đơn hàng.` |
| `eCommerce:Order:0010` | `403` (mặc định ABP, không map ở WP-30 — `D-654`) | Thao tác phải đi đường khác. Dùng cho: **(1)** đích huỷ của trục 1; **(2)** `RequestReturnAsync`/`ApproveReturnAsync`, mọi lời gọi (CR-3 §3.2 c, `D-652`); **(3)** đường trả hàng cũ `DonHangAppService.TraHangAsync` (`D-653`, ký ở `D-658`): đơn `Delivered`, hoặc đơn chưa giao mà chỉ trả **một phần** ⇒ NÉM trước khi tạo chứng từ kho; đơn chưa giao trả **hết** phần còn lại vẫn như cũ; đơn đã `Returned` gọi lại ⇒ trả trạng thái hiện tại, 0 ghi (`modules/Sales/eCommerce.Sales.Application/DonHangAppService.cs:281-292`, `:381-387`) | theo `lyDo` (với (2), (3): tạo hoặc duyệt ở phiếu trả; đơn chưa giao thì trả toàn bộ) |
| 🆕 `eCommerce:Order:0013` | `409` | **CR-1 (§7.5, `D-626`)**: so-và-đặt COD theo vận đơn lệch (`CodAmount ≠ codCu`, `CodAmount = null`, tiền tệ lệch); COD âm dùng lại `0011` | `Tiền thu hộ của đơn không khớp số trước khi đổi ở vận đơn.` |

> ⚠️ **Cột HTTP là đích, chưa phải hiện trạng.** Host mới map `eCommerce:Order:0013` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:591`); mã `Order:*` chưa map ra **`403`** mặc định của ABP (đã đo với `0001`, `0003` ở §16.1). WP-30 **không** map `0001`/`0006`/`0010` (`D-654` (4)), nên client đọc `error.code`, không suy từ HTTP. Áp cho cả bảng §12.
>
> 📌 Tiền tố `eCommerce:Order:*` theo **tên miền nghiệp vụ** (không theo tên project), đúng tiền lệ
> `eCommerce:Money:*` (`XC-001` §6.2) và `eCommerce:Channel:*` (đã chuẩn hoá ở `XC-004` §15.5 **F5**).
> ⚠️ **Chưa kiểm chứng:** việc `eCommerce:Channel:*` đã được chuẩn hoá **chỉ** đọc trong tài liệu
> (`XC-004` §15.5), **chưa** đọc lại `modules/ChannelHub/.../ChannelHubConsts.cs` trong phiên này ⇒ **chưa xác minh**.

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

| ETO | Khi nào phát | Trường dữ liệu | Ai tiêu thụ | Cần ordering? | Handler idempotent? |
|---|---|---|---|---|---|
| `OrderStatusChangedEto` | **mỗi** lần đổi **một** trục (§3) | `EventId`, `OccurredOn`, `OrderId` (= `AggregateId`), `Axis`, `From`, `To`, `AggregateVersion` (của trục đó), `TenantId`, `ChannelCode`, `CorrelationId`, `ActorType`, `ReasonCode` | `Notifications` (`NOT-001`) · `Reconciliation` (`REC-001`) · `Reporting` (`REP-001`) · `AccountingHub` (`ACC-001`) | ✅ **CÓ** — theo `(AggregateId, Axis)` (`XC-002` §7.4) | ✅ **BẮT BUỘC** — khoá `OrderStatus:{orderId}:{axis}:{versionAfter}` |
| `OrderClosedEto` *(đề xuất)* | khi `IsCancelled = true` hoặc `ReturnStatus = Returned` | `OrderId`, `ClosureKind` (`Cancelled`/`Returned`), `AggregateVersion[Closure]`, tiền đã hoàn | `Inventory` (nhả/hoàn kho — `INV-002`), `Reconciliation` | ✅ | ✅ khoá `OrderClosed:{orderId}:{closureVersion}` |

> 📌 **Kế thừa bắt buộc từ `XC-002`:** ETO **phải** theo khuôn `IntegrationEventBase`
> (`XC-002` §7.1, dòng 743-753) và **phải** phát qua `IDistributedEventBus` với `useOutbox: true` **trong** UoW
> (`XC-002` BR-001). Allowlist phát ngoài outbox (`XC-002` BR-002) **không** bao gồm bất kỳ ETO trạng thái đơn nào —
> vì chúng **chạm trạng thái đơn**.
>
> ⚠️ **Chưa kiểm chứng trong phiên này:** `IntegrationEventBase`, `IIdempotencyGuard`, `InboxRecords`,
> `DeadLetterEvents` **chưa** tồn tại trong code — `grep` trong `src/` **không** tìm thấy
> (xem §15.2 **F4**). Chúng là **điều kiện tiên quyết** của `XC-002` (nền, phải xong **trước** GĐ1).

### 7.2 Sự kiện / webhook nhận vào (đều là **biên vào phải idempotent**)

| Nguồn | Loại | Xác thực | Chống trùng bằng | Nếu xử lý lỗi | Thứ tự đến |
|---|---|---|---|---|---|
| Sàn TMĐT (`SAL-005`) | `webhook` | chữ ký HMAC **nếu sàn có** (`XC-002` §7.2 — GHTK chỉ có `hash` ⇒ cần IP allowlist) | `InboxRecords` unique `(TenantId, EventType, IdempotencyKey)` với `Key = Webhook:{channelCode}:{shopId}:{partnerEventId}` | vào **DLQ** + retry nhịp sau; **KHÔNG** rollback dữ liệu đã ghi | ✅ **có thể sai** ⇒ dùng `AggregateVersion` **theo trục** (D6) |
| Cổng thanh toán | `IPN` / `callback` | **chữ ký** (VNPay/payOS/MoMo); **cấm** tin `ReturnUrl` (`PaymentTransaction.cs:28-31`) | khoá **ổn định** `Pay:{tenantId}:{orderId}:{paymentAttemptNo}` lưu DB (`XC-002` BR-007) | DLQ + đối soát `querydr` định kỳ (`REC-001`) | ✅ có thể sai thứ tự |
| Job đối soát (`REC-001`/`REC-002`) | `schedule` | nội bộ | `InboxRecords` khoá `{JobName}:{tenantId}:{kỳ}` | DLQ + retry; job **phải** chạy lại được | ❌ không cần (job tự xác định kỳ) |
| Consumer nội bộ | `distributed event` | không (đã qua outbox) | `InboxRecords` khoá `{EventType}:{AggregateId}:{axis}:{version}` | DLQ + retry; **không** nuốt lỗi | ✅ |

### 7.3 Gọi API ra ngoài

**Không áp dụng — lý do:** `SAL-003` **không gọi** NCC nào. Việc tạo vận đơn/gửi thông báo thuộc `SHP-*`/`NOT-*`;
việc xác nhận tiền thuộc `PaymentHub`. Ở đây chỉ **tiêu thụ kết quả** của họ (qua guard ở §3 và ETO ở §7.1).

### 7.4 Quy tắc idempotency của feature này

| Đối tượng | Cách sinh khoá | ⚠️ Lưu ý |
|---|---|---|
| Webhook đổi trạng thái đơn | `Webhook:{channelCode}:{shopId}:{partnerEventId}` | Nếu sàn **không** có event id ⇒ dùng `(orderSn, eventType, occurredOn)` + ghi rõ rủi ro vào tài liệu connector (`XC-002` §7.3) |
| IPN thanh toán | `Pay:{tenantId}:{orderId}:{paymentAttemptNo}` — **lưu DB ở lần thử đầu** | **Cấm** `Guid.NewGuid()` mỗi lần gọi (`XC-002` BR-007) |
| Yêu cầu chuyển trạng thái từ UI | không dùng khoá ngoài; dựa vào **`ExpectedVersion`** + **A4** (trùng hợp lệ) | Đây là idempotency **tự nhiên** theo `AggregateVersion` |
| Job đối soát | `{JobName}:{tenantId}:{kỳ}` | Kỳ phải xác định được — **cấm** dùng `DateTime.Now` làm khoá |
| ETO COD `CodAdjustmentConfirmedEto` (CR §7.5) | `CodAdjustConfirmed:{tenantId}:{adjustmentId}` (inbox + `IIdempotencyGuard`) | Khoá theo `AdjustmentId` của ShippingHub, **không** `Guid.NewGuid()` |

### 7.5 CR-1 (22/12/2026) — Sales tiêu thụ `CodAdjustmentConfirmedEto` của `SHP-003` (`D-117`, `D-626`) — **additive**

> **Loại thay đổi:** CR **additive** do BA `SHP-003` soạn ở `W28-1` theo `D-626` (2) — chép **nguyên nghĩa** `shp-003` §7.1 khối `D-117` mục 1–5 ([`shp-003-cod-thu-ho-doi-cod.md`](../shipping/shp-003-cod-thu-ho-doi-cod.md)); **không** đổi cạnh/trục/BR nào đã có của `SAL-003`. Trạng thái CR: **chờ DOCREV** và tạm duyệt theo M2 trước lát `W28-2f` (`D-626` (2)) — **chưa** duyệt. Code: WP-28 lát `W28-2f` (⬜ kế hoạch, chưa có trong code).

**Hàm mới trên `Order`** — cửa **duy nhất** đổi `Order.CodAmount` theo vận đơn sau lần tạo:

```csharp
/// Đặt COD của đơn theo COD đã đổi ở vận đơn (SHP-003, D-117). So-và-đặt: CodAmount hiện tại PHẢI bằng codCu.
/// Không ghi OrderStatusHistory, không đổi trạng thái đơn, không phát ETO.
/// adjustmentId: chỉ cho dấu vết/log (hàng #5), không lưu cột mới.
public void CapNhatCodTheoVanDon(Money codCu, Money codMoi, Guid adjustmentId);
```

| # | Kiểm (đúng thứ tự) | Vi phạm ⇒ | Ghi chú |
|---|---|---|---|
| 1 | `codMoi` **âm** | NÉM `eCommerce:Order:0011` (`DuLieuDonKhongHopLe`) | **dùng lại** mã của `DatVanChuyen` (`modules/Sales/eCommerce.Sales.Domain/Order.cs:300-305`) — cùng luật "COD không âm" |
| 2 | Tiền tệ của đơn: `Currency.TryFromCode(Order.Currency, out var tienDon)` trả `false` (mã rỗng/lạ), **hoặc** `codCu.Currency.Code` / `codMoi.Currency.Code` ≠ `tienDon.Code` | NÉM `eCommerce:Order:0013` (mã **mới**) | `Order.Currency` là `string` (`modules/Sales/eCommerce.Sales.Domain/Order.cs:153`) ⇒ **cấm** `Currency.FromCode` (mã lạ NÉM `eCommerce:Money:*` — `shared/eCommerce.Kernel/Money/Currency.cs:67-76` — thay vì `0013` mà `TC-35` (c) kỳ vọng); khuôn có sẵn: `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentCodComparer.cs:30`. So tiền tệ **trước** khi so số (`Money.CompareTo` NÉM `CurrencyMismatch` khi khác loại — `Money.cs:112-121`) |
| 3 | `Order.CodAmount = null` | NÉM `eCommerce:Order:0013` | **không** quy `null` về `0` (cùng cách `SHP-001` NÉM `0109` khi COD `null`) |
| 4 | `Money.Cua(Order.CodAmount.Value, tienDon).CompareTo(codCu) ≠ 0` (`CodAmount` là `decimal?` — `Order.cs:121`; **không** `==` trên `decimal`) | NÉM `eCommerce:Order:0013` | so-và-đặt: hai lần đổi đến sai thứ tự tự lành khi inbox thử lại |
| 5 | Qua cả bốn | `CodAmount` = `codMoi.Amount` | **0** dòng `OrderStatusHistory` (bảng là trục trạng thái — `OrderStatusHistory.cs:24-31`), **không** đổi trục nào, **không** phát ETO COD mới (ACC-001/REC-003 đã nghe thẳng ETO của ShippingHub). **Dấu vết** (`shp-003` §7.1 khối `D-117` mục 4): handler ghi log `Information` có `AdjustmentId`, `OrderId`, COD cũ/mới + audit ABP của `Order`; `adjustmentId` **chỉ** dùng cho dấu vết/log, **không** lưu cột mới (0 cột mới ở `Orders` — `shp-003` §5); bản ghi gốc là `ShpCodAdjustments` append-only của ShippingHub |

**Mã lỗi mới** (cuối dải `OrderErrorCodes` — dải hiện có `0001`…`0012`, `src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs:18-62`; kế tiếp `0013`):

| Mã | Hằng (đề xuất) | HTTP | Khi nào | Thông điệp |
|---|---|---|---|---|
| `eCommerce:Order:0013` | `CodKhongKhopVanDon` | `409` (cùng nhóm "lệch số" với `0008`) | so-và-đặt COD theo vận đơn lệch: `CodAmount ≠ codCu`, `CodAmount = null`, hoặc tiền tệ lệch | `Tiền thu hộ của đơn không khớp số trước khi đổi ở vận đơn.` |

> 📌 **Map HTTP (`D-626` (3), `D-632`):** lát `W28-2f` **thêm** `options.Map(OrderErrorCodes.CodKhongKhopVanDon, HttpStatusCode.Conflict)` (`0013` ⇒ `409`) vào khối map của `eCommerceHttpApiHostModule` (cạnh map `SalesErrorCodes` có sẵn), kèm **`TC-28`** (§14.1). Hiện trạng: host **0** `options.Map` cho `OrderErrorCodes` (DOCREV `SAL-003-cr1` đo 22/12/2026) — `0013` là mã `Order` **đầu tiên** được map. Mã chỉ ném trong handler sự kiện (chưa có route gọi hàm này); map trước để route sau này không ra HTTP mặc định của ABP.
> 📌 **Không thấy đơn** ⇒ NÉM `eCommerce:Order:0012` (`KhongTimThayDon`, có sẵn) — outbox bên phát đã commit, NÉM không rollback chứng cứ nào.

**Handler** `IDistributedEventHandler<CodAdjustmentConfirmedEto>` ở `eCommerce.Sales.Application`. `OrderPaymentStatusHandler` **chỉ** là khuôn cấu trúc lớp/đăng ký handler (`shp-003` §7.1 khối `D-117` mục 1) — **khác** nó: lớp đó nuốt lỗi (`Log` + `return`), không `Begin(requiresNew)`, không guard; handler COD mở UoW `requiresNew`, qua inbox + `IIdempotencyGuard` khoá `CodAdjustConfirmed:{tenantId}:{adjustmentId}`, và **NÉM** khi không thấy đơn hoặc lệch số. `ProjectReference` `Sales.Application → ShippingHub.Application.Contracts` (Contracts này 0 tham chiếu Sales ⇒ không vòng), giữ bằng **test kiến trúc mới** (`SHP-003-arch.md` §2.1 — `SalesModuleKienTrucTests` hiện không có danh sách ngoại lệ): `ProjectReference` của `modules/Sales/**` tới ShippingHub ⊆ {`eCommerce.ShippingHub.Application.Contracts`}, `using eCommerce.ShippingHub*` ⊆ {`eCommerce.ShippingHub.Events`}. NÉM ⇒ inbox thử lại → DLQ (consumer fail-closed, không nuốt lỗi; ETO là **thông báo** — `D-628`). Sau khi đổi, vận đơn `Generation` mới (`D-109`) đọc COD mới từ đơn.

**Ánh xạ test** (ca nằm ở `shp-003` §14.1, BR `BR-SHP-003-021`; `SAL-003` chỉ thêm **`TC-28`** — map Host, §14.1):

| TC `shp-003` | Kiểm | Bên CR |
|---|---|---|
| `TC-35` | hàm so-và-đặt: lệch / âm / tiền tệ / `null` / ca thuận | hàng #1–#5 bảng trên; `0011` (âm), `0013` (còn lại) |
| `TC-36` | handler idempotent + sai thứ tự + không thấy đơn | khoá inbox; `0013` rồi tự lành; `0012` |
| `TC-37` | vận đơn `Generation = 2` đọc COD mới | hàng #5 |
| `TC-38` | `CodAdjustmentConfirmedEto` có ≥ 1 handler Sales | handler trên |
| `TC-39` | Sales không phát lại ETO COD, không đổi trạng thái đơn | hàng #5 |
| `TC-28` (`sal-003`) | Host map `eCommerce:Order:0013` ⇒ HTTP `409` (`D-626` (3); `SHP-003-arch.md` §6 hàng `W28-2f`, §7.2 hàng "Endpoint/Host HTTP") | ghi chú "Map HTTP" trên |

**Nợ còn lại:**
- 🔶 **Chặn release** (chủ: BA `SAL-003` + ARCH, `D-626` (4)): đặc tả **đường bắt kịp** cho consumer Sales của `CodAdjustmentConfirmedEto` (ETO là thông báo — mất ETO thì `Order.CodAmount` cũ). Khuyến nghị: đọc lại COD hiện hành qua `ICodLedgerReader.GetByTrackingCodesAsync` của ShippingHub (`D-563`) — **chưa đối chiếu đủ cho Sales** (hợp đồng được thiết kế cho `REC-003`); lệch ⇒ ghi qua **cùng** hàm so-và-đặt hoặc ghi lệch, **không** sửa im lặng.
- ⬜ **N1** (`D-117` ①, `D-626` (5)): `DatVanChuyen` (`Order.cs:292-334`, dòng 330 `CodAmount = codAmount`) vẫn ghi đè `CodAmount` tự do — chặn khi đơn đã có vận đơn đang hoạt động hay không: **chưa** đặc tả, giữ cho BA `SAL-003`.

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | Mọi chuyển trạng thái **có** trong bảng chuyển (§3); chuyển sai ⇒ **NÉM LỖI** | Bảng chuyển trong domain + `eCommerce:Order:0001` (**TC-01…TC-06**) |
| 2 | **Không** tồn tại đường vòng ghi trạng thái **không guard** | Xoá `Order.SetStatus` (`Order.cs:111`); **test reflection** chặn setter công khai (**TC-20**) |
| 3 | Mỗi chuyển trạng thái thành công ⇒ **đúng 1** bản ghi lịch sử | Ghi trong **cùng** phương thức domain + UNIQUE `(TenantId, OrderId, Axis, VersionAfter)` |
| 4 | `OrderStatusHistory` **append-only** | Không có phương thức sửa/xoá trong domain + review + **test** (TC-22); tương tự sổ cái kho (`StockLedger.cs:80-83`) |
| 5 | `AggregateVersion` **của trục** tăng **đúng 1** | Gán trong cùng phương thức; `eCommerce:Order:0003` khi lệch; **test** (TC-08) |
| 6 | Hai luồng cùng đổi **một** trục ⇒ **tối đa một** thành công | `RowVersion` + `UPDATE … WHERE` (BR-010) ⇒ luồng thua nhận **`0002`** (**TC-09**) |
| 7 | `Cancelled` / `Returned` là **hấp thụ** | Guard + `eCommerce:Order:0006` (**TC-07**) + job quét (NFR-011) |
| 8 | `DerivedStatus` **luôn** khớp 4 trục | Suy ra trong domain + **test** (TC-21) + job quét hằng ngày |
| 9 | Trục tài chính **chỉ** PaymentHub/IPN ghi | **Không** có method API nào cho `PaymentStatus` (BR-013) + `actorType` bắt buộc |
| 10 | Trạng thái đơn **cách ly tenant** | `Order`/`OrderStatusHistory` là `IMultiTenant`; lọc theo tenant; tenant khác ⇒ `404` (**TC-17**) |
| 11 | Mọi ETO trạng thái **đi qua outbox** trong cùng transaction | `XC-002` BR-001 + **test** (TC-12) |
| 12 | Không có `double`/`float` trong biểu thức tiền | Test reflection (NFR-009) |
| 13 | Tiền so sánh theo **minor units**, không `==` | `XC-001` BR-003 + guard `Paid` (**TC-11**) |

### 8.2 Xử lý đồng thời

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | 2 nhân viên cùng bấm "Đóng gói" cho cùng đơn | Khoá `ecommerce:order:{tenantId}:{orderId}` **+** `RowVersion` + `UPDATE … WHERE` ⇒ 1 thắng, luồng kia **`0002`** |
| 2 | Webhook sàn + nhân viên đổi **cùng** trạng thái cùng lúc | Như trên; webhook còn qua `IIdempotencyGuard` (`XC-002`) ⇒ chống trùng tầng nghiệp vụ |
| 3 | IPN đến **trùng** (at-least-once) | `IIdempotencyGuard` + khoá `Pay:…` ổn định; lần thứ hai vào nhánh **A4** (không ghi lịch sử mới) |
| 4 | Hai webhook **khác trục** đến cùng lúc (giao hàng + thanh toán) | **Được phép song song** vì version **theo từng trục** (D6) — đây chính là lý do chọn D6 |
| 5 | Redis chết | Khoá **vô hiệu**; `RowVersion` + `UPDATE … WHERE` vẫn chặn ⇒ dữ liệu **vẫn đúng** (`XC-003` D2) |
| 6 | Job đối soát chạy chồng trên 2 instance | Khoá `ecommerce:messaging:job:{jobName}:{tenantId}` (`XC-003` §5) + `InboxRecords` khoá theo kỳ |
| 7 | Sự kiện đến **sai thứ tự** (webhook cũ về sau) | `AggregateVersion` theo `(OrderId, Axis)`: `version <= AppliedVersion` ⇒ bỏ qua **có log + metric**; `version > AppliedVersion + 1` ⇒ DLQ `OutOfOrder` (`XC-002` §7.4) |

**Khoá phân tán dùng trong feature** *(theo quy ước `XC-003` — **đủ tiền tố**)*

| Tên khoá | Phạm vi | Vì sao cần | Trạng thái |
|---|---|---|---|
| `ecommerce:order:{tenantId}:{orderId}` | theo đơn | chống 2 luồng cùng đổi trạng thái/ghi nhận thanh toán cho cùng đơn | **MỚI** — hàm sinh khoá phải thêm vào `eCommerceConsts.LockKeys` (D9) |
| `ecommerce:order:overdue-scan:{tenantId}` *(đề xuất)* | theo tenant | chỉ 1 instance chạy job quét đơn quá hạn | **MỚI** — đề xuất |
| `ecommerce:messaging:job:{jobName}:{tenantId}` | theo job + tenant | job đối soát/quét không chạy chồng | đã có quy ước (`XC-003` §5) |

> 🚨 **Chú ý tiền tố:** `XC-002` §8.2 (dòng 849-851) ghi khoá là `order:{tenantId}:{orderId}` /
> `payment:{tenantId}:{orderId}` — **thiếu** tiền tố `ecommerce:`. Theo `XC-003` §5.4 (đã kiểm chứng bằng
> `redis-cli MONITOR`) khoá thật **luôn** có tiền tố do `KeyPrefix` sinh. SAL-003 **đăng ký** dạng đủ tiền tố;
> đây là **F3** ở §15.2 cần sửa ở `XC-002`.

**Idempotency key** — xem §7.4 (không lặp lại).

---

## 9. Phân quyền

**Có áp dụng** — feature này **có** endpoint (khác `XC-001`/`XC-003`/`XC-005`).

**Hiện trạng code (đã đọc):**

| Sự thật | Bằng chứng |
|---|---|
| Permission **đã định nghĩa**: `eCommerce.Orders.Default` + `eCommerce.Orders.Manage` | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:42-44` |
| Hằng số đã có: `eCommerceConsts.Permissions.Orders.Default` / `.Manage` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:42-46` |
| Permission thanh toán đã có: `eCommerce.Payments.Refund` | `eCommerceConsts.cs:48-52`; định nghĩa ở provider dòng `46-48` |
| Seed **tự động** cấp **mọi** permission đã định nghĩa cho role `admin` | `src/eCommerce.DbMigrator/IdentityDataSeedContributor.cs:92-106` |
| **Chưa có** `IOrderStatusAppService` / `OrderStatusAppService` | `src/eCommerce.Application.Contracts/` chỉ có `Channels/`; `src/eCommerce.Application/` chỉ có `Channels/` |

**Permission cần cho SAL-003:**

| Permission | Nhóm | Method được gán | Vai trò mặc định | Trạng thái |
|---|---|---|---|---|
| `eCommerce.Orders.Default` | `Orders` | `[Authorize]` cấp class | admin | ✅ **đã có** |
| `eCommerce.Orders.Manage` | `Orders` | *(giữ cho nghiệp vụ đơn khác — `SAL-002`/`SAL-004`)* | admin | ✅ **đã có** |
| `eCommerce.Orders.StatusChange` | `Orders` | `ChangeFulfillmentStatusAsync` | nhân viên vận hành | ⬜ **đề xuất — chưa có trong code** (Kế hoạch GĐ1) |
| `eCommerce.Orders.Cancel` | `Orders` | `CancelOrderAsync` | nhân viên + (khách, có điều kiện) | ⬜ **đề xuất** |
| `eCommerce.Orders.Return.Request` | `Orders` | `RequestReturnAsync` (luôn NÉM `0010` từ CR-3, đã ký `D-658`); dùng thật ở API phiếu trả (`SAL-006` §9) | khách + nhân viên | ✅ **đã có** (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:99`) |
| `eCommerce.Orders.Return.Approve` | `Orders` | `ApproveReturnAsync`; từ CR-3 như dòng trên | quản lý/kế toán | ✅ **đã có** (`src/eCommerce.Domain.Shared/eCommerceConsts.cs:100`) |
| `eCommerce.Orders.Reconciliation.Manage` | `Orders` | `ChangeReconciliationStatusAsync` | kế toán · job | ⬜ **đề xuất** |
| `eCommerce.Orders.History.View` | `Orders` | `GetStatusHistoryAsync` | nhân viên/kế toán | ⬜ **đề xuất** |
| `eCommerce.Payments.Refund` | `Payments` | `PaymentStatus → Refunded` (do `SAL-006` gọi) | kế toán | ✅ **đã có** |

> ⚠️ **Bắt buộc theo `XC-004`:** mọi permission **dùng trong `[Authorize]`** **phải** được định nghĩa trong
> `eCommercePermissionDefinitionProvider` — nếu không ⇒ **`403` cho MỌI người** kể cả admin (`XC-004` D2, E3, `TC-02`).
> ⇒ 6 permission đề xuất **phải** được thêm vào provider **trước** khi viết app service (ghi ở §11).
>
> 🔒 **Không** dùng permission để biểu diễn **vai trò** (`XC-004` D9). Tên permission theo **hành động/đối tượng**.
>
> 🚨 **`[Authorize]` ở CẤP CLASS là bắt buộc** (`XC-004` BR-001) — mẫu đã có trong repo:
> `src/eCommerce.Application/Channels/ChannelAppService.cs:27-28` (`[Authorize]` + `ApplicationService`).

---

## 10. UI Mockup & mapping dữ liệu

**Có UI** (màn hình chi tiết đơn + màn hình vận hành) — nhưng **UI không thuộc phạm vi `SAL-003`**;
phần này chỉ chốt **hợp đồng dữ liệu và quy tắc hiển thị** để `WEB-001`/`WEB-003` làm đúng.

| Vùng UI | Dữ liệu hiển thị | Nguồn (DTO / trường) | Quy tắc |
|---|---|---|---|
| **Header đơn** | `Number`, `ChannelCode`, `ExternalOrderId` | `OrderStatusDto` | Đơn từ sàn phải hiển thị **cả** mã đơn sàn lẫn mã nội bộ (đối soát) |
| **Thanh 4 trạng thái** | 4 trục **riêng biệt** | `fulfillmentStatus`, `paymentStatus`, `reconciliationStatus`, `returnStatus`, `isCancelled` | ⚠️ **Phải** hiển thị **đủ 4 trục**, **không** gộp thành 1 nhãn. Ca COD sẽ hiển thị `Đã giao` + `Chưa thu tiền` cùng lúc — đây là **bình thường**, không phải lỗi (§4.2) |
| **Nhãn tổng hợp** | `derivedStatus` | `derivedStatus` | Chỉ hiển thị kèm ghi chú "trạng thái tổng hợp"; **không** cho sửa |
| **Nút hành động** | theo trục + permission | 4 trục + permission của user | Ẩn nút khi thiếu quyền — **nhưng** server **vẫn** kiểm tra (`XC-004` BR-005) |
| **Timeline lịch sử** | `OccurredAtUtc`, `Axis`, `FromStatus → ToStatus`, `ActorType`, `ReasonCode`, `ReasonText` | `GetStatusHistoryAsync` | Mới nhất trước; **không** hiển thị `ActorId` dạng thô nếu không có quyền xem user; **không** hiển thị với khách |
| **Cột "Đã đối soát"** | `reconciliationStatus` | như trên | Với đơn COD: `Chờ đối soát` sau khi giao — kế toán cần thấy **ngay** |
| Khi nhận `409` mã `0001`/`0002`/`0006` | mã lỗi | response | Hiển thị **thông điệp thân thiện** + nút **tải lại**; **không** hiển thị là lỗi hệ thống (đây là tranh chấp/xung đột bình thường) |
| Khi nhận `400` mã `0004` | mã lỗi | response | Nhắc nhập **lý do** (form bắt buộc) |

> 📌 **Ghi rõ chênh lệch (thói quen tốt của tài liệu gốc):** màn hình **danh sách** đơn lọc theo
> `DerivedStatus` sẽ **không** khớp với số dòng hiển thị nếu người dùng cũng lọc theo một trục cụ thể
> (ví dụ lọc `PaymentStatus = Unpaid` **và** `DerivedStatus = Completed`). UI **phải** ghi rõ bộ lọc đang áp dụng
> và **không** tính lại tổng từ danh sách đã lọc.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration 1 | **`Add_Order_StatusAxes_And_History`** *(chưa viết — kế hoạch GĐ1)*: thêm 9 cột vào `OrdOrders` (§5.2.1), tạo bảng `OrdStatusHistory` (§5.2.2), tạo 4 index tra cứu + UNIQUE `(TenantId, OrderId, Axis, VersionAfter)` + CHECK |
| Migration 2 (SQL thô) | **Bắt buộc:** `UNIQUE INDEX … NULLS NOT DISTINCT` cho index mới của `OrdStatusHistory` — **EF Core không khai báo được** ⇒ phải SQL thô trong migration, đúng khuôn đã dùng ở `src/eCommerce.EntityFrameworkCore/Migrations/20261013024226_Fix_NullableTenantId_UniqueIndexes.cs:42-85` (⚠️ rủi ro đã ghi ở dòng `23-25`: migration do EF sinh sau này có thể **ghi đè** và làm **mất** `NULLS NOT DISTINCT`) |
| Backfill | **Chỉ cần nếu DB đã có đơn thật.** Ánh xạ **bắt buộc** theo §5.3: `Cancelled → IsCancelled = true`; `Returned → FulfillmentStatus.Returned` + `ReturnStatus.Returned`; `Shipped → OutOfDelivery`; các giá trị khác theo bảng §5.3. `ReconciliationStatus` backfill = `NotRequired` cho đơn 0 đồng, `AwaitingReconcile` cho đơn còn lại. ⚠️ **Mọi bản ghi backfill phải sinh `OrdStatusHistory`** với `ActorType = SystemJob`, `ReasonCode = BackfillMigration` — **nếu không**, bất biến *"mọi trạng thái đều có lịch sử"* bị vi phạm ngay từ đầu |
| Seed | **Không có seed dữ liệu.** Việc cần seed là **permission**: thêm 6 permission ở §9 vào `eCommercePermissionDefinitionProvider` — seeder hiện có (`IdentityDataSeedContributor.cs:92-106`) **tự động** cấp mọi permission đã định nghĩa cho role `admin` ⇒ **không** phải sửa seeder |
| Cấu hình cần thêm (ABP Setting) | `eCommerce.Orders.MaxDeliveryAttempts` (mặc định `3`) · `eCommerce.Orders.ReturnWindowDays` (mặc định `7`) · `eCommerce.Orders.MaxPaymentAttempts` (mặc định `3`) — **có audit** khi đổi |
| Rollback | Có — xoá 9 cột + `DROP TABLE "OrdStatusHistory"`. ⚠️ **Mất lịch sử** (không thể phục hồi) ⇒ chỉ rollback ngay sau migration, trước khi phát sinh lịch sử thật |

---

## 12. Xử lý lỗi & trường hợp biên

> HTTP `4xx` của các mã `Order:*` dưới đây là **đích**; hôm nay ra `403` vì Host chưa map (trừ `0013`), và WP-30 không map `0001`/`0006` (`D-654` (4)) — xem ghi chú ở §6.2.

| Tình huống | Nguyên nhân | Hành vi hệ thống | Phản hồi tới client |
|---|---|---|---|
| Đơn **không tồn tại** | gõ sai/đã xoá | Trả `404` — **không phải lỗi hệ thống** | `404` |
| Đơn **thuộc tenant khác** | cố truy cập | **`404`** (cố ý — **không** tiết lộ sự tồn tại, `XC-004` BR-008) | `404` |
| **Không có** chuyển dịch hợp lệ | người dùng bấm sai bước (ví dụ "Giao hàng" khi đơn chưa đóng gói) | **NÉM** `BusinessException` `eCommerce:Order:0001` + rollback | `409` + thông điệp có `axis/from/to` |
| **Thiếu lý do / sai actor** | form thiếu `ReasonCode`, hoặc cố đặt `Paid` bằng tay | **NÉM** `eCommerce:Order:0004` | `400` |
| **Xung đột đồng thời** | người khác vừa đổi trạng thái | `UPDATE … WHERE` ảnh hưởng **0 dòng** ⇒ **NÉM** `eCommerce:Order:0002` (**không** coi là thành công) | `409` + "tải lại" |
| **Phiên bản lệch** | UI cầm version cũ | **NÉM** `eCommerce:Order:0003` | `409` |
| **Đơn đã kết thúc** | cố đổi `Cancelled`/`Returned` | **NÉM** `eCommerce:Order:0006` — gợi ý **tạo đơn mới** | `409` |
| **Tiền IPN lệch đơn** | phí/số tiền sai, hoặc webhook giả | **KHÔNG** đánh dấu `Paid`; **NÉM** `eCommerce:Order:0008`; job đối soát `REC-001` xử lý | `409` *(chi tiết chỉ ở log)* |
| **Webhook gửi trùng** | at-least-once | Vào nhánh **A4** ⇒ **thành công idempotent**, **không** ghi lịch sử thứ hai, metric `…_duplicate_total` | `200` |
| **Sự kiện đến sai thứ tự** | webhook cũ về sau | `version <= AppliedVersion` ⇒ **bỏ qua + log + metric** (không phải lỗi); `version > AppliedVersion + 1` ⇒ DLQ `OutOfOrder` + cảnh báo (`XC-002` §7.4) | `200` |
| **Không ghi được lịch sử** | lỗi DB/unique | **NÉM** `eCommerce:Order:0007` + **rollback toàn bộ** (không có trạng thái "đã đổi mà không có lịch sử") | `500` |
| **Redis chết** | sự cố hạ tầng | Fail-open theo `XC-003` D2/E2; khoá vô hiệu nhưng `RowVersion` vẫn chặn | bình thường / `409` |
| **`OrderStatusHistory` bị sửa/xoá** | migration lỗi hoặc thao tác tay | **Bất biến bị vi phạm** — job quét đối chiếu phát hiện (đếm lịch sử vs `AggregateVersion`); **NFR-011** | cảnh báo vận hành |
| **(a) Không có dữ liệu — KHÔNG phải lỗi** | đơn mới chưa có lịch sử | Trả **mảng rỗng** với `totalCount = 0`, **không** ném lỗi | `200` |

**Chiến lược transaction:**
một **Unit of Work** cho **mỗi** lần chuyển trạng thái, bao gồm: đọc đơn → kiểm guard → ghi trạng thái →
**thêm** lịch sử → ghi outbox → `UPDATE … WHERE` → commit.
**Phạm vi khoá phân tán bao NGOÀI UoW** (`await using` ở tầng app service/job) — đúng `XC-003` §12:
khoá được nhả **sau** khi transaction kết thúc.
**Rollback** khi: guard sai, RowVersion lệch, ghi lịch sử thất bại, hoặc bất kỳ exception nào —
trong mọi ca đó **không** được để lại trạng thái đã đổi mà thiếu lịch sử.

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| NFR-SAL-003-001 | Độ trễ kiểm guard trong domain | p95 **< 1 ms** | benchmark đơn vị |
| NFR-SAL-003-002 | Độ trễ một lần chuyển trạng thái (end-to-end trong app) | p95 **< 100 ms**, p99 **< 300 ms** (máy dev, PostgreSQL local) | integration test có đo |
| NFR-SAL-003-003 | Lịch sử được ghi | **100 %** chuyển trạng thái thành công có **đúng 1** bản ghi | test đếm sau **1.000** chuyển dịch |
| NFR-SAL-003-004 | Idempotent khi gửi trùng | gửi **100 lần** cùng yêu cầu ⇒ **1** lịch sử, **0** exception | integration test |
| NFR-SAL-003-005 | Cách ly tenant | tenant A **không** đọc/ghi được lịch sử tenant B | integration test 2 tenant (**cần PostgreSQL**) |
| NFR-SAL-003-006 | Truy vết | **100 %** chuyển trạng thái có `CorrelationId` trong log + ETO | kiểm log (JSON) + đọc ETO |
| NFR-SAL-003-007 | Không "thành công giả" | **0** trường hợp `UPDATE` ảnh hưởng `0` dòng mà **không** ném lỗi | test + review |
| NFR-SAL-003-008 | Không setter công khai trên trục | **0** property trục có setter công khai | test reflection (**TC-20**) |
| NFR-SAL-003-009 | Không `double`/`float` | **0** xuất hiện trong entity/DTO/ETO của Sales | test reflection |
| NFR-SAL-003-010 | Truy vấn lịch sử | p95 **< 50 ms** cho 100 dòng, với **1.000.000** bản ghi lịch sử | benchmark với dữ liệu sinh |
| NFR-SAL-003-011 | Bất biến hấp thụ | **0** chuyển dịch rời `Cancelled`/`Returned` | job quét hằng ngày + test (**TC-07**) |
| NFR-SAL-003-012 | Metric | tồn tại `sales_order_transition_total{axis,from,to}` và `sales_order_transition_rejected_total{axis,from,to,code}`; nhãn **hữu hạn** (**cấm** `orderId`) | kiểm bảng đăng ký metric (`XC-005` §5.1) + test cấu hình |

> ⚠️ **`XC-005` §15.2 F1 (đã đọc):** hạ tầng metric **hiện gần như trống** — **0** gói Serilog/OpenTelemetry,
> `CorrelationId` **chưa** wire middleware. ⇒ **12 NFR trên chưa kiểm chứng được** cho tới khi `XC-005` triển khai.

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | Mọi cạnh hợp lệ của **trục 1** | Unit | 10 cạnh trong §3 (trục 1) | trạng thái đổi, `Version +1`, có lịch sử | BR-001, BR-009 |
| **TC-02** | Mọi cạnh hợp lệ của **trục 2** | Unit | 8 cạnh §3 (trục 2) | như trên | BR-001, BR-013 |
| **TC-03** | Mọi cạnh hợp lệ của **trục 3** | Unit | các cạnh §3 (trục 3) | như trên | BR-001, BR-015 |
| **TC-04** | Mọi cạnh hợp lệ của **trục 4** | Unit | các cạnh §3 (trục 4) | như trên | BR-001, BR-016 |
| **TC-05** | **Cạnh KHÔNG có trong bảng ⇒ NÉM `0001`** | Unit | `Completed → Pending`, `Paid → Unpaid`, `Matched → Mismatched` | `BusinessException` `eCommerce:Order:0001` | **BR-002** |
| **TC-06** | Mọi **cặp** trạng thái (bảng chuyển vét cạn) | Unit (theory) | 4 trục × mọi cặp giá trị | hợp lệ ⇔ có cạnh; còn lại **ném `0001`** | **BR-002** |
| **TC-07** | Trạng thái **hấp thụ** | Unit | `Cancelled → Confirmed`, `Returned → Delivered`, `Matched → AwaitingReconcile` | **`eCommerce:Order:0006`** | **BR-012**, NFR-011 |
| **TC-08** | `AggregateVersion` **của trục** +1; trục khác không đổi | Unit | đổi trục 1 hai lần, đọc 4 version | `FulfillmentVersion = 2`, các version khác `= 0` | **BR-009**, D6 |
| **TC-09** | Hai luồng cùng đổi **một** trục | **Integration** (PostgreSQL + 2 Task song song) | cùng `OrderId`, cùng `RowVersion` dự kiến | **đúng 1** thành công; luồng kia **`eCommerce:Order:0002`** (phần model đã có: `OrderRowVersionModelTests.RowVersion_PHAI_la_concurrency_token`) | **BR-010**, **BR-019** (vế "cấm dựa duy nhất vào khoá"), NFR-007 |
| **TC-10** | Mọi chuyển dịch ghi **đúng 1** lịch sử | Unit + Integration | 1.000 chuyển dịch | số lịch sử `== 1.000`, không có bản ghi mồ côi | **BR-004**, NFR-003 |
| **TC-11** | `Paid` khi IPN **lệch tiền** | Unit | đơn `100.000 VND`, IPN `99.999 VND` | **`eCommerce:Order:0008`**, trạng thái **không** đổi | **BR-014**, `XC-001` BR-003 |
| **TC-12** | `OrderStatusChangedEto` phát **cùng transaction** | **Integration** | đổi trạng thái rồi kill tiến trình trước relay | outbox **có** bản ghi; sau khi bật lại ⇒ consumer nhận **đúng 1** | **BR-017**, `XC-002` BR-001 |
| **TC-13** | ETO mang đúng `Axis` + `AggregateVersion` của trục | Unit | đổi trục 3 | ETO có `Axis = Reconciliation`, version = `ReconciliationVersion` | **BR-018** |
| **TC-14** | Consumer **từ chối** bản cũ (`version <= AppliedVersion`) | Unit | phát lại cùng version | **bỏ qua** + log + metric, **không** DLQ | `XC-002` §7.4 |
| **TC-15** | Consumer **cảnh báo** khi thiếu bản trung gian | Unit | `version = Applied+2` | DLQ `FailureKind = OutOfOrder` | `XC-002` §7.4 |
| **TC-16** | **Trùng hợp lệ** (A4) | Unit | gọi 2 lần cùng `(axis, to, versionAfter)` | lần 2 **không** ném lỗi, **không** thêm lịch sử, metric `duplicate` tăng | **BR-011**, NFR-004 |
| **TC-17** | Cách ly tenant trên lịch sử | **Integration** — ⬜ chưa có trong `test/`, qa viết ở `W30-4` | tenant B đọc lịch sử đơn tenant A | **`404`**, không lộ dữ liệu | **BR-020**, **BR-022**, NFR-005 |
| **TC-18** | Đổi trạng thái **không** dùng `eCommerce.Orders.StatusChange` | **Integration** | token chỉ có `Orders.Default` | `403` | §9, `XC-004` BR-007 |
| **TC-19** | **Không** có API đặt `Paid` bằng tay | Unit (reflection) | quét mọi app service của Sales | **0** method nhận `PaymentStatus` làm tham số đầu vào | **BR-013** |
| **TC-20** | Không setter công khai trên trục | Unit (**reflection**) | `Order` + mọi entity trạng thái | **0** setter công khai; **không** tồn tại `SetStatus` | **BR-001**, NFR-008 |
| **TC-21** | `DerivedStatus` **luôn** khớp 4 trục | Unit (property-based, sinh tổ hợp) | mọi tổ hợp 4 trục | `DerivedStatus == TinhDerived(...)` **100 %** | **BR-008**, §4.2 |
| **TC-22** | Lịch sử **append-only** | Unit (reflection + API) | tìm mọi method sửa/xoá trên `OrderStatusHistory` | **0** method; `IRepository.DeleteAsync` **không** được gọi trong module Sales | **BR-005** |
| **TC-23** | Thiếu `ReasonCode`/`ActorId` | Unit | `ReasonCode = null` | **`eCommerce:Order:0004`** | **BR-006** |
| **TC-24** | Guard riêng: `ReturnApproved` **không** có phiếu trả | Unit | gọi duyệt khi chưa có phiếu `SAL-006` | **`0010`** từ CR-3 (đã ký `D-658`, code `W30-2b`), đo bằng `TC-36`; trước CR-3 ghi `0004` nhưng code chưa chặn | **BR-016** |
| **TC-25** | `UNIQUE (TenantId, OrderId, Axis, VersionAfter)` chặn ghi trùng lịch sử | **Integration** | chèn 2 lịch sử cùng version | DB **từ chối** | **BR-004** (hàng rào DB) |
| **TC-26** | Không có `double`/`float` ở tầng Sales | Unit (reflection) — ⬜ chưa có trong `test/`, qa viết ở `W30-4` | duyệt kiểu property/field của các assembly Sales, gồm `OrderStatusChangedEto` và `OrderStatusHistory` | **0** xuất hiện | **BR-021**, NFR-009, `XC-001` BR-008 |
| **TC-27** | `DerivedStatus` **không** ghi được từ ngoài | Unit (reflection) | tìm setter/`SetStatus` | **0** | **BR-008** |
| **TC-28** | 🆕 CR-1: Host map mã so-và-đặt COD | **Integration** (Host) — ⬜ kế hoạch lát `W28-2f` | ném `BusinessException(OrderErrorCodes.CodKhongKhopVanDon)` qua pipeline lỗi của host | HTTP **`409`**, body `error.code = eCommerce:Order:0013`; thiếu map ⇒ ca đỏ (HTTP mặc định của ABP cho `BusinessException` chưa map, ≠ `409`) | CR-1 §7.5, `D-626` (3) |
| **TC-29** | Chuyển trạng thái nằm trong khoá phân tán theo đơn | Unit (`IAbpDistributedLock` giả) — ⬜ nợ `SAL-003-Q9` (`D-650`): viết **cùng commit** với khoá, cấm ca skip hoặc xanh giả | gọi từng method ghi của `OrderStatusAppService` | giành khoá `order:{tenantId}:{orderId}` (tiền tố `ecommerce:` do `KeyPrefix` thêm) **trước** khi nạp đơn, giữ tới **hết UoW** (cách giữ: `Q9`, §15.1) | **BR-019** |
| **TC-30** | Đổi trạng thái đơn của tenant khác | **Integration** (Host) — ⬜ qa viết ở `W30-4` | tenant B gọi `ChangeFulfillmentStatusAsync` với `orderId` của tenant A | HTTP **`404`** (không `403`); trạng thái, version và số dòng lịch sử của đơn A không đổi | **BR-022** |
| **TC-31** | 🆕 CR-2 (a): trục 3 ghi được sau khi đơn kết thúc | Unit — đã có ở `W30-2a`: `OrderReturnTienHoanTests.TC31_CR2_don_da_ket_thuc__truc_doi_soat_van_ghi_duoc` | (i) đơn `Returned`; (ii) đơn `Delivered` + `ReturnRejected`; (iii) đơn `IsCancelled`; mỗi đơn đang `AwaitingReconcile`, gọi `ChuyenDoiSoat(Matched, StatusActorType.Reconciliation, …)`; (iv) gọi tiếp `ChuyenDoiSoat(Mismatched, …)` | (i)–(iii) **không** ném `0006`: `ReconciliationStatus = Matched`, `ReconciliationVersion = 1`, thêm đúng 1 lịch sử trục `Reconciliation`; `ReturnStatus`/`IsCancelled`/`Status` không đổi. (iv) **`0006`** (hấp thụ riêng của trục 3) | CR-2 §3.1 a, D10, **BR-012**, `D-609` |
| **TC-32** | 🆕 CR-2 (a): trục khác (ngoài `Payment`) vẫn bị chặn | Unit — đã có ở `W30-2a`: `OrderReturnTienHoanTests.TC32_CR2_truc_khac_van_bi_chan__truc_tai_chinh_van_ghi_duoc` | cùng ba đơn của `TC-31`: `ChuyenThucHien(Returning, …)` và `ChuyenKetThuc(ReturnRequested, …)` | cả hai trục NÉM **`0006`**, 0 lịch sử mới; `DatTrangThaiThanhToan(Paid)` vẫn ghi được (L6) | CR-2 §3.1 a, **BR-012** |
| **TC-33** | 🆕 CR-2 (b): nhãn đơn bị từ chối trả | Unit (theory) — đã có ở `W30-2a`: `OrderReturnTienHoanTests.TC33_CR2_nhan_don_da_giao` | `NhanHienThi(Delivered, X, false)` với `X` = `ReturnRejected` · `ReturnRequested` · `ReturnApproved` · `PartiallyReturned` | `ReturnRejected` ⇒ **"Thành công"**; ba giá trị còn lại ⇒ "Đang hoàn" | CR-2 §3.1 b, `D-609` |
| **TC-34** | CR-3 (a): hai cạnh về `Open` | Unit — đã có ở `W30-2a`: `OrderReturnTienHoanTests.TC34_huy_tra_ve_Open__tao_lai_duoc` | đơn `Delivered`, trục 4 đang (i) `ReturnRequested`, (ii) `ReturnApproved`; gọi `ChuyenKetThuc(Open, …, "HUY_TRA")`; (iii) gọi tiếp `ChuyenKetThuc(ReturnRequested, …)` | (i)(ii) `ReturnStatus = Open`, `ClosureVersion` tăng đúng 1, thêm đúng 1 lịch sử trục `Closure` lý do `HUY_TRA`, `Status = Completed`, nhãn "Thành công". (iii) chuyển được | CR-3 §3.2 a, `D-135`, **BR-002**, **BR-004** |
| **TC-35** | CR-3 (a): không mở thêm cạnh nào khác về `Open` | Unit — đã có ở `W30-2a`: `OrderReturnTienHoanTests.TC35_ve_Open_tu_trang_thai_khac__NEM__khong_them_lich_su` và `TC35_truc_ket_thuc_dung_9_canh__chi_hai_canh_ve_Open` | `ChuyenKetThuc(Open, …)` từ `Open` · `PartiallyReturned` · `ReturnRejected` · `Returned` · `Cancelled` | `Open`, `PartiallyReturned` ⇒ **`0001`**; ba giá trị hấp thụ ⇒ **`0006`**; 0 lịch sử mới; tập cạnh trục 4 đúng 9 phần tử | CR-3 §3.2 a, **BR-002**, **BR-012** |
| **TC-36** | CR-3 (c): hai API trả hàng cũ luôn báo lỗi | Unit — đã có ở `W30-2b`: `OrderReturnTaoPhieuTests.TC36_hai_API_tra_hang_cu__luon_NEM_Order_0010__khong_doc_don` | người có quyền gọi `RequestReturnAsync` và `ApproveReturnAsync` (`Approve = true` và `false`), đơn có và không có phiếu trả | **`eCommerce:Order:0010`** kèm `lyDo`; **0** lần đọc đơn; trục 4, `ClosureVersion`, lịch sử không đổi. `OrderStatusApiHopDongTests` (chữ ký, quyền) vẫn xanh. Quá cửa sổ khi tạo phiếu: `TC-02` của `SAL-006` | CR-3 §3.2 c, `D-652`, **BR-016** |
| **TC-37** | CR-3 (b): nhận đủ hàng thì đơn `Returned`, không chờ hoàn tiền | **Integration** — đã có ở `W30-2c`: `SalesOrderReturnHostTests.TC41_hai_dot__kho_tang_dung_phan_them__TC37_don_Returned_khong_cho_tien` | phiếu `Approved`, chưa có lần hoàn tiền nào; gọi `NhanHangAsync` tới khi đủ mọi dòng (test đi hai đợt) | phiếu `Received`, đơn `ReturnStatus = Returned`; `PaymentStatus` không đổi | CR-3 §3.2 b, **BR-001** |

> 📌 **CR-2 không lật ca nào đang có** (rà 23/12/2026). `TC-07` chỉ có trục 1 trên đơn đã kết thúc và hấp thụ riêng của trục 3, cả hai vẫn NÉM `0006`. `OrderStateMachineTests` không gọi `ChuyenDoiSoat` trên đơn đã kết thúc; `Wp05DonHangNhanhTests` không có dòng `Delivered` + `ReturnRejected`.
> CR-3 cũng không lật ca nào (rà 23/12/2026): không test nào chuyển trục 4 về `Open`, và hai method cũ chỉ xuất hiện ở `OrderStatusApiHopDongTests` (chữ ký, quyền).

### 14.2 Fixture skeleton (xUnit) — **ba test quan trọng nhất**

```csharp
public class OrderStateMachineTests
{
    /// TC-05/TC-06 — cạnh KHÔNG có trong bảng chuyển ⇒ PHẢI ném lỗi (quy ước #11).
    /// Đây là test chặn đúng lỗi hiện tại của `Order.SetStatus` (Order.cs:111).
    [Theory]
    [InlineData(OrderAxis.Fulfillment, FulfillmentStatus.Delivered, FulfillmentStatus.Pending)]
    [InlineData(OrderAxis.Payment,     PaymentStatus.Paid,          PaymentStatus.Unpaid)]
    [InlineData(OrderAxis.Reconciliation, ReconciliationStatus.Matched, ReconciliationStatus.Mismatched)]
    public void TC05_chuyen_trang_thai_khong_co_trong_bang_thi_nem_0001(
        OrderAxis axis, int from, int to)
    {
        var order = TaoDonVoiTrangThai(axis, from);

        var ex = Assert.Throws<BusinessException>(() =>
            order.ExecuteTransition(new OrderTransitionRequest(
                axis, to, ActorType.Staff, Guid.NewGuid(), "LyDoBatKy", "corr-1", expectedAxisVersion: 0)));

        Assert.Equal("eCommerce:Order:0001", ex.Code);
    }

    /// TC-07 — trạng thái hấp thụ: đơn đã huỷ KHÔNG được sống lại (D10).
    [Fact]
    public void TC07_don_da_huy_thi_khong_chuyen_tiep_duoc()
    {
        var order = TaoDonDaHuy();

        var ex = Assert.Throws<BusinessException>(() =>
            order.ExecuteTransition(new OrderTransitionRequest(
                OrderAxis.Fulfillment, FulfillmentStatus.Confirmed,
                ActorType.Staff, Guid.NewGuid(), "ThuMoLai", "corr-2", expectedAxisVersion: 0)));

        Assert.Equal("eCommerce:Order:0006", ex.Code);
    }

    /// TC-20 — không có đường vòng không guard: cấm setter công khai trên mọi trục.
    [Fact]
    public void TC20_khong_co_setter_cong_khai_tren_truc_trang_thai()
    {
        var truc = new[]
        {
            typeof(Order).GetProperty(nameof(Order.FulfillmentStatus)),
            typeof(Order).GetProperty(nameof(Order.PaymentStatus)),
            typeof(Order).GetProperty(nameof(Order.ReconciliationStatus)),
            typeof(Order).GetProperty(nameof(Order.ReturnStatus)),
            typeof(Order).GetProperty(nameof(Order.Status)),   // DerivedStatus
        };

        var coSetterCongKhai = truc
            .Where(p => p is not null && p.GetSetMethod(nonPublic: false) is not null)
            .Select(p => p!.Name)
            .ToList();

        Assert.True(coSetterCongKhai.Count == 0,
            "Trục trạng thái có setter công khai (vi phạm BR-001):\n" + string.Join("\n", coSetterCongKhai));

        // và KHÔNG được tồn tại SetStatus không guard
        Assert.Null(typeof(Order).GetMethod("SetStatus"));
    }
}
```

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] **37 test case** ở §14.1 pass, phủ **hết 22 BR** và **12 NFR** (`TC-29` là nợ `Q9`, hạn trước release — không chặn WP-30)
- [ ] **Mọi nhánh của bảng chuyển (§3) đều có test** — kể cả **nhánh guard sai** (TC-05/06/07)
- [ ] `Order.SetStatus` **đã bị xoá**; `Order.PaymentStatus` **không** còn setter công khai (TC-20)
- [ ] `OrdStatusHistory` tồn tại, có UNIQUE `(TenantId, OrderId, Axis, VersionAfter) NULLS NOT DISTINCT`, và **TC-25** chứng minh DB chặn
- [ ] **TC-09** (2 luồng song song) chạy trên **PostgreSQL thật** và chỉ 1 luồng thành công
- [ ] **TC-12** chứng minh ETO ghi **cùng transaction** (kill tiến trình ⇒ không mất sự kiện)
- [ ] 6 permission mới ở §9 **đã định nghĩa** trong `eCommercePermissionDefinitionProvider` (nếu không ⇒ 403 cho mọi người — `XC-004` E3)
- [ ] `[Authorize]` ở **cấp class** trên mọi app service của Sales (`XC-004` BR-001)
- [ ] **F1** (§15.2) `Order.SetStatus` **đã sửa**; **F3** (tiền tố khoá ở `XC-002`) **đã sửa hoặc ghi nhận**; **F2** (guard im lặng của PaymentHub) đã **chuyển** cho module sở hữu
- [ ] Migration chạy được từ DB trống **và** trên DB đã có dữ liệu (backfill §11 có sinh lịch sử)
- [ ] Tài liệu này cập nhật khớp code

### 14.4 Definition of Ready (trước khi bắt đầu code)

- [ ] Tài liệu đã **review và Approved**
- [ ] **Q1** (§15.1) — chốt danh sách **cạnh** của trục 1 (có cần `AwaitingPickup` tách khỏi `OutForDelivery` không)
- [ ] **Q2** — chốt **`ReturnWindowDays`** và `MaxDeliveryAttempts` mặc định
- [ ] **Q3** — xác nhận **cách map `RowVersion`** trên Npgsql 10.0.3 (cột `xid`) — **chưa kiểm chứng**
- [ ] **Q4** — có mở đường cho **nhân viên đặt `Paid` bằng tay** (có permission riêng + lý do + audit) không
- [ ] **Q5** — trục 3 `NotRequired` có thật cần không (hay gộp vào `Matched`)
- [ ] **Phụ thuộc nền đã xong:** `XC-002` (khoá `IntegrationEventBase`, `IIdempotencyGuard`, outbox/inbox) **và** `XC-005` (CorrelationId middleware + metric) — **cả hai chưa có trong code** (§15.2 F4)

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng |
|---|---|---|---|---|
| **Q1** | Trục 1 có cần **tách** `AwaitingPickup` (chờ lấy hàng) khỏi `OutForDelivery` (đang giao) không? Hay gộp một? | BA vận hành | `Open` | Gộp ⇒ báo cáo không phân biệt được "hàng còn ở kho" và "hàng đang trên xe"; tách ⇒ thêm 1 trạng thái + 1 cạnh |
| **Q2** | `ReturnWindowDays` (mặc định **7**) và `MaxDeliveryAttempts` (**3**) có đúng thực tế VN? | BA + Vận hành | `Open` | Cửa sổ quá ngắn ⇒ từ chối oan; quá dài ⇒ rủi ro |
| **Q3** | Npgsql 10.0.3 map `uint RowVersion` + `.IsRowVersion()` thành cột gì (kỳ vọng `xid`)? Có cần dùng `Npgsql:UseXminAsConcurrencyToken` không? | Dev | `Open` — ⚠️ **chưa kiểm chứng** | Sai cách map ⇒ **mất** hàng rào DB (BR-010) mà **không** có lỗi biên dịch |
| **Q4** | Có cho phép **nhân viên/kế toán** đặt `Paid` **bằng tay** (đơn CK/chuyển khoản ngoài cổng) không? | BA + Kế toán | `Open` — D11 **tạm đóng** = KHÔNG (GĐ1) | Nếu cần ⇒ phải có permission riêng + `ReasonCode` bắt buộc + bắt buộc tham chiếu chứng từ; nếu không ⇒ đơn chuyển khoản tay **không** đánh dấu được |
| **Q5** | `ReconciliationStatus.NotRequired` có thật cần, hay gộp vào `Matched`? | Kế toán | `Open` | Bỏ ⇒ mất khả năng phân biệt "không cần đối soát" với "đã khớp" trong báo cáo |
| **Q6** | Trục 4 có cần tách **`ReturnStatus`** (RMA) khỏi **`IsCancelled`** thành 2 trục (thành 5 trục)? | Kiến trúc trưởng | `Open` — đề xuất **giữ 4 trục** | Tách ⇒ thêm cột + phức tạp UI, nhưng mô hình "trực giao" sạch hơn |
| **Q7** | Ai được **xoá** đơn đã huỷ (nếu có yêu cầu pháp lý về lưu trữ)? | Kiến trúc trưởng + Kế toán | `Open` | Xoá ⇒ mất lịch sử trạng thái (chứng từ); đề xuất **soft-delete** (đã có `FullAuditedAggregateRoot` ⇒ `ISoftDelete`) |
| **Q8** | Nợ: `check-feature-doc -WP14` exit 1 — BR-019/021/022 thiếu test ở §14, thiếu mục "Đối chiếu mô hình Nhanh"; có từ trước khuôn WP-14; trả ở `W30-1` — `D-633` | BA `SAL-003` | **Closed** — `D-633`, trả 23/12/2026 (`W30-1`): lệnh exit 0 | BR-019 ⇒ `TC-09`/`TC-29`; BR-021 ⇒ `TC-26`; BR-022 ⇒ `TC-17`/`TC-30`; mục "Đối chiếu mô hình Nhanh" ở cuối tài liệu |
| **Q9** | BR-019 đòi khoá `ecommerce:order:{tenantId}:{orderId}` cho **mọi** chuyển trạng thái, nhưng code chưa có (`OrderStatusAppService` không dùng `IAbpDistributedLock`; hàng rào thật là `RowVersion`). (a) Thêm khoá ở `W30-2` · (b) Ghi nợ có mã, `TC-29` viết cùng lúc với khoá, hạn trước release | BA `SAL-003` (thiết kế) + `be` Sales (code) | **Đã chốt — `D-650`: (b)**. **Nợ còn mở**, hạn trước release; BR-019 giữ nguyên chữ và **chưa đạt** | Dữ liệu không sai (D5 vẫn chặn, luồng thua nhận `0002`), chỉ tăng tranh chấp. Khi trả nợ, thiết kế phải trả lời: **(1)** thứ tự so với khoá `sales:return:*` — trả hàng cũng đổi trục 4 của đơn, mà ADR-12 của `SAL-006` cấm lồng hai khoá; **(2)** giữ khoá tới **hết UoW** — nhả ngay sau khi lưu là nhả trước khi transaction commit, không tuần tự hoá được |
| **Q11** | Thân §3 trục 1 ghi 9 giá trị, code có 18 (`D-08`). Trả nợ: sửa §3 (sơ đồ, bảng trục 1), §5.3 và ca bảng cạnh ở §14 theo `OrderStateMachine.TaoBangCanh`; code khác `D-xx` ở đâu thì hỏi DEC, không chép vào tài liệu | BA `SAL-003` | `Open` — **`D-655`**: nợ có chủ, một lượt BA riêng sau `W30-5` và trước release; nên gộp với Q9 | API và FE lấy enum từ code nên không chạy sai; chỉ người đọc §3 bị nhầm |

### 15.2 🚨 Sai lệch & vấn đề phát hiện được (đối chiếu code thật)

| # | Vấn đề | Bằng chứng (đã đọc trong phiên này) | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | **State machine chưa tồn tại**: `Order.SetStatus(OrderStatus status) => Status = status;` — **không** guard, **không** lịch sử, **không** ETO ⇒ mọi chuyển dịch sai **được chấp nhận im lặng**; `Order.PaymentStatus` có **setter công khai** | `src/eCommerce.Domain/Entities/Orders/Order.cs:111` và `:33` | 🔴 **Cao** — vi phạm trực tiếp quy ước #11 (state machine phải ném lỗi) | ⬜ **Chưa sửa** — thiết kế ở §3/§6; có test chặn tái phát **TC-20**; kế hoạch GĐ1 (§11) |
| **F2** | **Guard im lặng ở PaymentHub**: `PaymentTransaction.MarkSucceeded` **trả `false`** khi giao dịch đã `Succeeded`; `MarkFailed` **trả về** (không ném) khi đã `Succeeded`; test hiện tại **khẳng định** hành vi này | `modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs:96-99`, `:114-118`; `test/eCommerce.Tests/Domain/OrderAndInventoryTests.cs:105-117`, `:120-128` | 🔴 **Cao** (theo `XC-002` §0 bài học #4 + BR-009: *"cấm no-op im lặng"*) | ⬜ **Chưa sửa** — **module PaymentHub sở hữu** entity ⇒ việc sửa thuộc tài liệu/PR của PaymentHub, **không** thuộc SAL-003. Ghi nhận để **không** lặp lại ở SAL-003 (dùng `BusinessException` có mã) |
| **F3** | **Tên khoá phân tán thiếu tiền tố** ở tài liệu `XC-002` §8.2: ghi `order:{tenantId}:{orderId}`, `payment:{tenantId}:{orderId}` — trong khi `XC-003` §5.4 đã kiểm chứng khoá thật **luôn** có `ecommerce:` | `docs/features/cross-cutting/XC-002-outbox-inbox-chong-trung-su-kien.md:849-851` so với `docs/features/cross-cutting/XC-003-khoa-phan-tan-quy-uoc.md:230-261` | 🟠 **Trung bình** (khoá vẫn một nguồn nếu hàm sinh khoá dùng chung; nhưng **grep** `"ecommerce:"` sẽ **thiếu** 2 khoá ⇒ vi phạm NFR-006 của `XC-003`) | ⬜ **Chưa sửa** — SAL-003 **đăng ký** dạng đủ tiền tố `ecommerce:order:{tenantId}:{orderId}` (D12); cần sửa `XC-002` |
| **F4** | **Nền `XC-002` chưa có trong code**: không tìm thấy `IntegrationEventBase`, `IIdempotencyGuard`, `InboxRecords`, `DeadLetterEvents`, outbox/inbox configuration | `glob`/`grep` trong `src/` và `modules/`: **0** kết quả; `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` **không** implement `IHasEventOutbox`/`IHasEventInbox` và **không** gọi `ConfigureEventOutbox()` | 🔴 **Cao** — BR-011/BR-017/BR-018 của SAL-003 **phụ thuộc** vào nền này | ⬜ **Chưa làm** — thuộc `XC-002` (nền, phải xong **trước** GĐ1). SAL-003 **chặn** cho tới khi có |
| **F5** | **Nền `XC-005` chưa có**: `CorrelationId` chỉ tồn tại như **cột** trong bảng ABP, **chưa** wire middleware; **0** gói metric | Đọc trong `docs/features/cross-cutting/XC-005-observability-log-metric.md:23-33` (tự khai của tài liệu đó); **chưa** tự kiểm lại trong phiên này ⇒ **chưa xác minh độc lập** | 🟠 **Trung bình** | ⬜ Thuộc `XC-005`. BR-007/NFR-006/NFR-012 của SAL-003 **chưa kiểm chứng được** |
| **F6** | **Chưa có tầng Application cho Sales**: chỉ có `Channels/` | `src/eCommerce.Application/` = `Channels/ChannelAppService.cs` + module; `src/eCommerce.Application.Contracts/` = `Channels/` + `Permissions/` | 🟡 **Thấp** (đúng kế hoạch — GĐ1 mới làm) | ⬜ Ghi nhận: SAL-003 là tài liệu **đầu tiên** định nghĩa app service của Sales |
| **F7** | **Kiểm kê trạng thái hiện có** (để không tưởng nhầm là đã có): enum `OrderStatus` 7 giá trị **1 trục**; `PaymentStatus` 6 giá trị; **không** có `FulfillmentStatus`, `ReconciliationStatus`, `ReturnStatus`; **không** có `OrderStatusHistory` | `src/eCommerce.Domain.Shared/Enums.cs:50-69`; `grep OrderStatusHistory` toàn repo = **0** | 🟡 **Thấp** (đúng kế hoạch) | ✅ Đã lập bảng ánh xạ §5.3 để migration không mất dữ liệu |
| **F8** | `docs/implementation-plan.md:180` **đã liệt kê** `OrderStatusHistory` là entity của module Sales, nhưng **chưa** có trong code | `docs/implementation-plan.md:180` vs `eCommerceDbContext.cs:43-45` | 🟡 **Thấp** | ✅ Chính là phần việc của SAL-003 (§11) |

### 15.3 Giả định

| # | Giả định | Nếu SAI thì sao |
|---|---|---|
| 1 | **Không** có đơn thật trong DB khi chạy migration (GĐ1 mới bán) ⇒ backfill chỉ là hình thức | Nếu **có** đơn thật ⇒ **bắt buộc** backfill theo §5.3 **và** sinh lịch sử `ReasonCode = BackfillMigration`, nếu không bất biến BR-004 bị vi phạm từ đầu |
| 2 | `SAL-002` (đặt hàng) sẽ **tạo** đơn ở `FulfillmentStatus.Pending` + `PaymentStatus.Unpaid` + `ReconciliationStatus` theo giá trị 0 đồng hay không | Nếu `SAL-002` chọn giá trị khác ⇒ **phải** sửa bảng chuyển (§3) **trước** khi code (quy trình A.1 bước 6) |
| 3 | `SAL-006` (RMA) sẽ gọi `ExecuteTransition` cho trục 4 thay vì tự ghi trạng thái | Nếu `SAL-006` tự ghi ⇒ **phá** bất biến BR-004/BR-008 ⇒ phải review chéo hai tài liệu |
| 4 | `REC-001`/`REC-002` sẽ ghi trục 3 **qua** phương thức domain (không UPDATE SQL trực tiếp) | Nếu UPDATE SQL trực tiếp ⇒ **mất** lịch sử + **mất** ETO ⇒ vi phạm BR-004/BR-017 |
| 5 | `RowVersion` (`xid`) đủ để chống mất cập nhật cho **mọi** trường hợp trong phạm vi một đơn | Nếu không (ví dụ ghi theo lô) ⇒ cần `ExecuteUpdateAsync` có điều kiện + kiểm số dòng (§12) — đã có |
| 6 | Một đơn **không** bị đổi trạng thái quá **100 lần** trong vòng đời | Nếu vượt (đơn bị đổi đi đổi lại nhiều) ⇒ lịch sử phình to; vẫn đúng về logic, chỉ ảnh hưởng NFR-010 (cần index đúng — đã có) |
| 7 | `XC-002` và `XC-005` sẽ xong **trước** khi SAL-003 code | Nếu **không** ⇒ SAL-003 **không** thể đạt BR-017/BR-018/NFR-006/NFR-012 (xem **F4/F5**) ⇒ **chặn** (blocker phụ thuộc, ghi ở §14.4) |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.1 | 14/10/2026 | *(điền)* | Bản nháp đầu — chốt **4 trục** + bảng chuyển + lịch sử append-only; phát hiện **F1** (`Order.SetStatus` không guard, `PaymentStatus` setter công khai), **F2** (guard im lặng ở `PaymentTransaction`), **F3** (tiền tố khoá ở `XC-002`), **F4/F5** (nền `XC-002`/`XC-005` chưa có trong code), **F6–F8** (chưa có tầng Application Sales, chưa có entity lịch sử) |
| CR-1 | 22/12/2026 | BA `SHP-003` (N285, chuỗi `gd3-3` hàng `W28-1`, theo `D-626` TẠM CHỐT) | **Additive**: §7.5 đặc tả `Order.CapNhatCodTheoVanDon(Money codCu, Money codMoi, Guid adjustmentId)` chép nguyên nghĩa `shp-003` §7.1 khối `D-117` mục 1–5; mã mới `eCommerce:Order:0013` (cuối dải `0001`–`0012`) cho lệch so-và-đặt, âm dùng lại `0011`, không thấy đơn `0012`; §6.2 thêm dòng mã; §7.4 thêm khoá idempotency; ánh xạ `shp-003` `TC-35`…`TC-39`; nợ chặn release "đường bắt kịp" (`D-626` (4)) + N1 giữ. Không đổi BR/cạnh/TC hiện có. Chờ DOCREV + tạm duyệt M2 — **chưa** duyệt |
| CR-1.1 | 22/12/2026 | BA (N286, chuỗi `gd3-3` hàng `W28-1`) | Sửa DOCREV `SAL-003-cr1` P3: **#2** map Host `0013` ⇒ `409` ở `W28-2f` + `TC-28` mới (`D-626` (3), `D-632`); **#3** khuôn `OrderPaymentStatusHandler` chỉ ở cấu trúc lớp + "test kiến trúc mới" (arch §2.1); **#4** dấu vết (log `Information`, audit), `adjustmentId` không lưu cột; **#5** dựng tiền tệ đơn bằng `Currency.TryFromCode` ⇒ `0013`. §15.1 thêm dòng nợ **Q8** (`D-633`). Không đổi BR, hành vi tiền, mã lỗi |
| CR-1.1 (sửa chữ) | 22/12/2026 | BA (N287, chuỗi `gd3-3` lát `W28-2a`) | Chỉ sửa chữ theo [biên bản 22/12 WP-28](../../bien-ban-duyet-gd3-3-wp28-2026-12-22.md), DOCREV N286 P3 #6: §14.3 "27" → "28 test case" (đã có `TC-28`). Không đổi hành vi, BR, mã lỗi |
| CR-2 | 23/12/2026 | BA (N296, chuỗi `gd3-3` hàng `W30-1`) | **`D-609`** (người ký Q17 = (a)): §3.1 mới — miễn trục 3 khỏi guard chéo trục, nhãn `Delivered` + `ReturnRejected` ⇒ "Thành công"; D10 và §16.3 L6 ghi ngoại lệ trục 3; `TC-31`–`TC-33`. **`D-633`**: Q8 Closed — "Phủ" BR-019/021/022 (`TC-09`, `TC-17`, `TC-26`, `TC-29` và `TC-30` mới), mục "Đối chiếu mô hình Nhanh". Q9 mới. Không đổi BR, bảng cạnh (kể cả hàng 30), mã lỗi. Code: kế hoạch WP-30 |
| CR-3 | 23/12/2026 | BA (N296, chuỗi `gd3-3` hàng `W30-1`) | **Đã ký 24/12/2026, `D-658`** (`AQ1`). §3.2 mới: cạnh 33/34 về `Open` khi huỷ phiếu trả (`D-135`); hàng 28 theo code, bỏ điều kiện đã hoàn tiền; `RequestReturnAsync`/`ApproveReturnAsync` luôn ném `0010` (`D-652`) — §6.1, §6.2, §16.2 #4; `TC-34`–`TC-37`, `TC-24` ghi mã sau CR-3. Kèm, không cần ký: Q9 chốt thành nợ, `TC-29` (`D-650`); Q11 và câu dẫn đầu bảng trục 1 (`D-655`). Không đổi BR, `LaHapThu`, hàng 30. Code: a ở `W30-2a`, c ở `W30-2b` (sửa nhãn N300, DOCREV `SAL-006` vòng 8 #2) |
| CR-3 (sửa DOCREV) | 23/12/2026 | BA (N296, chuỗi `gd3-3` hàng `W30-1`) | Theo DOCREV `SAL-003-cr3` #1–#6: ghi chú HTTP đích/hôm nay ở §6.2 và §12; §3.2 ghi ngoại lệ đơn chưa giao trả hết bằng đường cũ (`AQ10`, đã ký `D-658`) + ghi chú hàng 25, 26; hàng 32 bỏ Job theo code; hàng 34 dẫn `SAL-006` §3.1 #5; §9, §16.1 cập nhật nhãn. Không đổi cạnh, mã lỗi, TC |
| CR-2, CR-3 (sửa nhãn) | 25/12/2026 | BA (N300, chuỗi `gd3-3` hàng `W30-2`, lát `W30-2c`) | Chỉ đổi nhãn hiện trạng: `TC-37` đã có test ở `W30-2c`; CR-2 đã có code và `TC-31`…`TC-33` ở `W30-2a` (header, D10, §3.1, §14.1, §16.3 L6). Không đổi cạnh, BR, mã lỗi |

---

## 16. ĐÃ TRIỂN KHAI — **lát cắt 1** (24/10/2026)

> **Trạng thái:** 🟡 **ĐANG TRIỂN KHAI** — **không** còn là `Draft` thuần, nhưng **chưa** đủ DoD §14.3.
> **Bối cảnh:** phiên kiểm toán GĐ1 (`docs/audit-gd1.md`) phát hiện tài liệu `implementation-plan.md` ghi
> `SAL-003` **"✅ XONG"** trong khi `Order.SetStatus` chỉ là **phép gán trần** và **không có** `OrderStatusHistory`.
> Lát cắt này đóng đúng khoảng trống đó; các mục còn lại ghi rõ ở §16.2.

### 16.1 Đã có trong code (đo được)

| Hạng mục | Bằng chứng |
|---|---|
| **4 enum trục** + `OrderAxis` + `StatusActorType` | `src/eCommerce.Domain.Shared/Enums.cs` (`FulfillmentStatus`, `ReconciliationStatus`, `ReturnStatus`, `OrderAxis`, `StatusActorType`) |
| **Bảng chuyển trạng thái** (dữ liệu, không `if` rải rác) | `src/eCommerce.Domain/Entities/Orders/OrderStateMachine.cs` — 30 cạnh; `CoCanh`/`LaHapThu`/`LaTrucHopLe` |
| **`SetStatus` ĐÃ XOÁ**; 4 phương thức có guard + `HuyDon` | `src/eCommerce.Domain/Entities/Orders/Order.cs` — `ChuyenThucHien`/`ChuyenDoiSoat`/`ChuyenKetThuc`/`HuyDon`/`DatTrangThaiThanhToan` |
| **`OrderStatusHistory`** (append-only, 15 cột) | `src/eCommerce.Domain/Entities/Orders/OrderStatusHistory.cs` + bảng `OrdStatusHistory` |
| **Mã lỗi** `eCommerce:Order:0001…0008` | `src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs` (khai một nơi; `0007` ánh xạ `ViPhamRangBuocDb`) |
| **Migration 42** + backfill + `NULLS NOT DISTINCT` | `src/eCommerce.EntityFrameworkCore/Migrations/20261024021355_Sal003_OrderStateMachine_History.cs` — 9 cột + 1 bảng + 4 index tra cứu + 1 `CHECK` + backfill sinh lịch sử `BackfillMigration` |
| **`schema.sql`** + `NND 53 → 54` | `test/eCommerce.IntegrationTests/Assets/schema.sql` (thêm 116 dòng) · `PostgreSqlSchemaTests.F1_du_54_...` |
| **Nối vào đường đang chạy** | `DonHangAppService`: `XacNhanAsync` → `ChuyenThucHien(Confirmed)`; `HuyDonAsync` → `HuyDon`; `TraHangAsync` → `ChuyenKetThuc(Returned)` khi trả hết · `DatTrangThaiThanhToan` ghi lịch sử trục 2 |
| **ETO trong cùng UoW** | `OrderStatusChangedEto` (Domain, gắn `INotificationEvent`) + `AddDistributedEvent` trong `Order.Chuyen` ⇒ outbox `XC-002` §17; test `Moi_lan_chuyen__dang_ky_DUNG_MOT_ETO_trong_cung_transaction` |
| **API + 6 permission** | `IOrderStatusAppService`/`OrderStatusAppService` — 6 method, mỗi method **một permission** (`StatusChange`/`Reconciliation.Manage`/`Return.Request`/`Return.Approve`/`Cancel`/`History.View`); **KHÔNG** có `ChangePaymentStatus` (BR-013). 🚨 Đo HTTP thật: chuyển `Pending→Confirmed` **200** · version lệch **403 `0003`** · nhảy cóc **403 `0001`** · history `totalCount = 1` · quyền seed **62 → 68** |
| **Chống ghi đè** | `Order.RowVersion` (`bigint`, concurrency token) + `LuuAsync`/`LuuDonAsync` map `DbUpdateConcurrencyException` ⇒ `0002`; test `OrderRowVersionModelTests` + ca tăng/không-tăng trong `OrderStateMachineTests` |
| **UI 4 trục** | `/DonHang/ChiTiet`: bảng 4 trục + `RowVersion` + lịch sử; E2E `SAL-U1`/`SAL-U2` |
| **Job quét + metric** | `OrderDerivedStatusScanWorker` (NFR-011) · `OrderStatusMetricHandler` (NFR-012) — đều đăng ký trong `eCommerceApplicationModule`; worker có log vô điều kiện + `RunOnStart` |
| **Setting** | 3 setting trong `ChinhSachSettingDefinitionProvider`; `Orders.ReturnWindowDays` cưỡng chế ở bước tạo phiếu trả, `OrderReturnService.TaoPhieuAsync` (`modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:206-248`; `ChinhSach.DocSo` — giá trị lạ ⇒ mặc định 7 + Warning); dời từ `RequestReturnAsync` ở `W30-2b` (CR-3) |
| **Test** | `test/eCommerce.Tests/Domain/OrderStateMachineTests.cs` — **36 ca** · `OrderStatusApiHopDongTests` — **8 ca** (cặp method ↔ permission, class `[Authorize]`, không có API ghi trục tài chính): mọi nhánh hợp lệ, **chiều ngược** (nhảy cốc/self/absorbing/thiếu lý do/thiếu `ActorId`), reflection chặn setter, payment giữ luật cũ |
| **Đo lại** | unit **1422 → 1471** · E2E **133 → 135** · integration **71/71** · migration **41 → 44** (42 = state machine · 43 = outbox · 44 = RowVersion) · NND **53 → 54** · 2 `CHECK` mới vào danh sách trắng **có lý do** |

### 16.2 CHƯA có (nợ có mã — đừng nói "SAL-003 xong")

| # | Nợ | Vì sao chưa làm | Việc phải làm |
|---|---|---|---|
| 1 | **`RowVersion` + `UPDATE … WHERE`** (D5/BR-010) | ✅ **XONG 24/10/2026** | `Order.RowVersion` (`bigint`, tăng trong `Chuyen`) + `.IsConcurrencyToken()` ⇒ EF đưa **giá trị GỐC** vào `WHERE`; xung đột map **`eCommerce:Order:0002`** (cả `OrderStatusAppService` và `DonHangAppService`). Migration **44**. 📌 **L8**: dùng cột `bigint` do app quản lý thay `xid`/`xmin` — Npgsql 10 không còn helper `UseXminAsConcurrencyToken`, và shadow `xmin` sinh cột thật đụng cột hệ thống |
| 2 | **`OrderStatusChangedEto` + outbox** (BR-017) | ✅ **XONG 24/10/2026** | `Order.Chuyen` gọi `AddDistributedEvent` ⇒ ABP ghi **cùng UoW** xuống `AbpEventOutbox` (`XC-002` §17), relay phát sau commit ≤2 s. Gắn `INotificationEvent` (dữ liệu đã ở `OrdStatusHistory`). Test `Moi_lan_chuyen__dang_ky_DUNG_MOT_ETO_trong_cung_transaction`. ⏳ **Còn**: **người nhận** (`NOT-*`/`CHN-*`) — hiện chưa ai consume |
| 3 | **6 permission + API chuyển trạng thái** (§9) | ✅ **XONG 24/10/2026** | 6 permission + 6 method (`OrderStatusAppService`), seed **62 → 68**; route thật ghi ở §6.2 (**L7**) |
| 4 | **3 setting** `Orders.MaxDeliveryAttempts` / `Orders.ReturnWindowDays` / `Orders.MaxPaymentAttempts` | ✅ **XONG 24/10/2026** | Khai trong `ChinhSachSettingDefinitionProvider` (mặc định 3 / 7 / 3). 🔒 `ReturnWindowDays` **đang cưỡng chế thật** ở bước tạo phiếu trả, `OrderReturnService.TaoPhieuAsync` (chuyển từ `RequestReturnAsync` ở `W30-2b`, CR-3 §3.2 c, `D-652`). Guard: đơn đã `Delivered` và còn trong cửa sổ tính từ lần giao gần nhất; sai ⇒ `eCommerce:Return:0005` (`modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:206-232`). `RequestReturnAsync`/`ApproveReturnAsync` nay luôn ném `eCommerce:Order:0010`; đường cũ `TraHangAsync` ném `0010` khi đơn `Delivered` (`D-653`, §6.2). 📌 Hai setting còn lại **mới khai báo** — bộ đếm số lần giao/thanh toán thuộc `SHP-002`/`PAY-001` (GĐ2) |
| 5 | **Job quét `DerivedStatus`** (NFR-011) | ✅ **XONG 24/10/2026** | `OrderDerivedStatusScanWorker` — 24 h, `RunOnStart`, khoá phân tán, **chỉ ĐỌC**; dùng **chung** hàm thuần `OrderStateMachine.TinhTrangThaiSuyRa`. 7 ca theory cho hàm suy ra |
| 6 | **Metric** `sales_order_transition_total` (NFR-012) | ✅ **XONG 24/10/2026** | `OrderStatusMetricHandler` nghe `OrderStatusChangedEto` ⇒ phủ **mọi** đường chuyển (API/IPN/webhook/job); nhãn `axis`/`from`/`to` hữu hạn; `XC-005` §5.1 nay **12/16** có nơi phát |
| 7 | **UI 4 trục** (§10) | ✅ **XONG 24/10/2026** | `/DonHang/ChiTiet` thêm **bảng 4 trục** (giá trị + version theo trục + `RowVersion`) và **lịch sử trạng thái** (bảng, mới nhất trước); kiểm quyền `History.View` **trước** khi gọi (không có quyền ⇒ trang vẫn xem được, chỉ ẩn khối lịch sử). Đo HTML thật: `SAL-U1`/`SAL-U2` (E2E **133 → 135**) |

### 16.3 Lệch có chủ ý so với §3 (ghi để không sửa một bên mà quên bên kia)

| # | Lệch | Lý do | Ai chịu ảnh hưởng |
|---|---|---|---|
| **L1** | **Trục tài chính giữ luật CŨ**: trước khi có tiền (`Unpaid`/`Pending`/`Failed`) đi được **mọi hướng**, gồm `Failed → Paid` | ① đã có **test + hành vi đang chạy** (`OrderTrangThaiThanhToanTests`); ② là **lưới an toàn `querydr`** khi IPN mất — bỏ nó là **mất tiền đã thu** | §3 bảng cạnh 11–18 **chặt hơn**; nếu `PAY-001` đổi luật thì phải sửa **cả hai** |
| **L2** | **Trục kết thúc có cạnh `Open → Returned`** | GĐ1 chưa có phiếu RMA (`SAL-006`); `TraHangAsync` hiện trả **toàn bộ** một đơn đã xác nhận | Khi `SAL-006` vào: đường này phải đi `ReturnRequested → ReturnApproved → Returned`; **xoá cạnh** đó và sửa `TraHangAsync` |
| **L3** | **`ReturnStatus.Cancelled`** là một giá trị của trục 4 (+ cờ `IsCancelled` đồng bộ) | §3 mô tả `Open → Cancelled` nhưng enum không có giá trị `Cancelled`; thiếu nó thì **không có** giá trị `ToStatus` để ghi lịch sử (và `CHECK From <> To` sẽ chặn) | Không đổi hợp đồng nào; `IsCancelled` vẫn là cờ truy vấn |
| **L4** | **`ReconciliationStatus` mặc định `AwaitingReconcile`** | `NotRequired` là **hấp thụ**; nếu mặc định nó thì trục 3 **không bao giờ** bắt đầu (đã tự phát hiện khi viết test) | §5.2 ghi "mặc định `AwaitingReconcile` cho đơn có tiền" — **khớp** |
| **L5** | **`CorrelationId` = chuỗi rỗng khi caller không truyền** | `XC-005` chưa wire middleware ⇒ nếu bắt buộc non-empty thì **mọi** chuyển trạng thái sẽ nổ | NFR-006 chưa đạt; khi `XC-005` xong, truyền `ICorrelationIdProvider` vào app service |
| **L6** | **Đơn đã kết thúc: trục 1/4 bị chặn, trục tài chính và trục đối soát vẫn ghi được** (trục 3 được miễn từ `W30-2a`, CR-2 §3.1) | Tiền có thể về **sau** khi huỷ/trả (IPN muộn, chuyển khoản chậm, hoàn tiền sau trả hàng). Chặn trục tài chính = *"tiền đã vào mà sổ không biết"* — lỗi tệ nhất của miền thanh toán. Đơn **vẫn** `Cancelled`; việc hoàn tiền thuộc `SAL-006` | Test `Da_huy_nhung_TIEN_VAN_VE__truc_tai_chinh_VAN_ghi_duoc`; nếu ai "siết" guard toàn bộ ⇒ test **đỏ** |
| **L7** | **Route API khác dự thảo §6.2**: `/api/app/order-status/change-fulfillment-status` … thay `/{orderId}/fulfillment` | ABP **conventional controller** đặt route theo **method name**; muốn route như dự thảo phải tự viết controller (mất auto-API + dễ lệch permission) | Đã ghi ở §6.2; client dùng route thật |
| **L8** | **`RowVersion` là cột `bigint` do APP quản lý**, không phải `xid`/`xmin` hệ thống | Npgsql 10 **không còn** `UseXminAsConcurrencyToken`; shadow `xmin` khiến migration sinh **cột thật** đụng cột hệ thống. Cột app-managed là **tất định**, test được, EF vẫn dùng **giá trị gốc** trong `WHERE` | `Order.RowVersion` + `IsConcurrencyToken`; xung đột ⇒ `0002` (test `OrderRowVersionModelTests`) |

### 16.4 Điều **KHÔNG** được nói

- ❌ *"SAL-003 đã xong"* — §16.2 **đủ 7 hạng mục** — xem bảng trên.
- ❌ *"Đã chống oversell"* — **không liên quan** feature này; xem `docs/audit-gd1.md` §6 (chưa có test đồng thời).
- ✅ Được nói: *"Order đã có state machine 4 trục có guard, ném lỗi, ghi lịch sử; đường ghi cũ `SetStatus` đã bị xoá."*

---

## Đối chiếu mô hình Nhanh (23/12/2026)

> Tra bằng `codegraph_explore`. Lượt `W30-1` chỉ sửa thân theo CR-2 (`D-609`) và CR-3 (đã ký `D-658`); chỗ lệch khác chỉ ghi nhận ở đây, chờ lượt sau.

| D-xx | Tài liệu nói (§mục) | Xử lý ở lượt này | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| `D-08`, `D-17` | §3 trục 1: 9 giá trị, 9 cạnh | **Lệch, chưa sửa thân** — nợ `Q11` (`D-655`). Khi §3 khác code, đọc cột bên theo as-built; 9 giá trị cũ giữ nguyên số | `FulfillmentStatus` 18 giá trị `0…17`, 9 giá trị mới nối cuối (`src/eCommerce.Domain.Shared/Enums.cs:151-223`); cạnh ở `OrderStateMachine.TaoBangCanh` (`modules/Sales/eCommerce.Sales.Domain/OrderStateMachine.cs:111-218`) |
| `D-08` | §10: không gộp 4 trục thành 1 nhãn | Không mâu thuẫn: màn chi tiết hiện 4 trục, **kèm** một nhãn suy ra. Nhãn được đặc tả lần đầu ở §3.1 b | `StatusLabel` = `OrderStateMachine.NhanHienThi` (`modules/Sales/eCommerce.Sales.Application/OrderAppService.cs:408`, `OrderStatusAppService.cs:441`) |
| `D-609` | D10, L6: chỉ trục 2 được miễn; không nói nhãn của `ReturnRejected` | Đã sửa D10, §3.1, §14.1, L6 | ✅ `W30-2a`: `Order.cs:656`, `OrderStateMachine.cs:354` |
| `D-135`, `D-652` | §3 trục 4: không có cạnh về `Open`, hàng 28 đòi đã hoàn tiền; §6.1: `ApproveReturnAsync` có guard phiếu trả | Đã sửa bằng CR-3: §3 (hàng 25, 26, 28, 33, 34), §3.2, §6.1, §6.2, §14.1, §16.2 #4 — đã ký `D-658` | ✅ `OrderStateMachine.cs:184-207`, `OrderReturnService.cs:362-394` (`W30-2a`); `OrderStatusAppService.cs:144-157` (`W30-2b`); hàng 28 khớp code (`OrderReturnService.NhanHangAsync`) |
| `D-31` | §5.1: `OrdOrderLines.Quantity` là `int` | Khớp code. `D-31` chỉ đổi 16 cột kho, để số lượng của đơn cho lượt sau | `OrderLine.Quantity` là `int` (`modules/Sales/eCommerce.Sales.Domain/Order.cs:871`) |

Đã đối chiếu với `D-03`, `D-06`/`D-70`, `D-07`, `D-18`/`D-42`, `D-27`, `D-45`, `D-47`/`D-48`: không lệch (tài liệu không giữ tồn, giá, điểm, công nợ, báo cáo hay bán quầy).

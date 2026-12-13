# `SHP-002` — Kiến trúc phần code (WP-21 / `W21-1`)

> Vai **ARCH**, phiên **N247**, chuỗi `gd3-2`, hàng `W21-1` (bước F2), nhánh `feat/gd3-wp21-webhook-van-don`. **Vòng 1.**
> Tài liệu này **chỉ thiết kế** phần code của [`shp-002-webhook-trang-thai-van-don.md`](./shp-002-webhook-trang-thai-van-don.md) (sau đây gọi **SRS**, bản **v0.4.4**; tạm duyệt gắn bản `D-533`).
> **Không** code, **không** sinh migration, **không** sửa SRS. Chỗ thiết kế buộc lệch SRS ⇒ §9.1 (SRS-delta, `ba` sửa).
> Docreview SRS: [`SHP-002-docreview.md`](../../reviews/SHP-002-docreview.md) (vòng G1: `DOC-OK`, 0 P1 · 0 P2 · 11 P3). Khuôn tài liệu: [`SHP-001-arch.md`](./SHP-001-arch.md).
> Quyết định áp dụng: `D-17`, `D-109`, `D-114` (P4, P8, P10, R0, R2), `D-119`, `D-424`, `D-503`, `D-511`, `D-512`, `D-515`, `D-516`, `D-517`, `D-518`, `D-525`, `D-532`, **`D-533`, `D-534`, `D-535`** ([decisions](../../nhanh/decisions.md)).
>
> **Module chủ của mọi bảng/DTO/ETO/worker dưới đây: `ShippingHub`** — trừ chỗ ghi rõ "thay đổi chéo" (`src/`, `shared/`).
> Mọi `file:dòng` ở §1.1 đọc trong phiên N247 bằng `codegraph_explore` + `Read`. Chỗ ghi **"chưa đối chiếu"** là chưa mở code — `be` đo trước khi dựa vào.
>
> 📄 **Loại tài liệu:** `-arch` là tài liệu bổ trợ, **ngoài** mẫu 16 mục của `check-feature-doc.ps1 -WP14`.

graph: `codegraph_explore "Shipment ShipmentStateMachine ShipmentStatus ShipmentStatusSource ShippingHubErrorCodes ShippingHubConsts IndexNames ShippingHubLockKeys"` -> `ShipmentStateMachine` 6 cạnh giai đoạn tạo (lỗi `0105`), `Shipment` đủ cột `SHP-002`, `IndexNames` 8 unique + 6 thường + 3 FK; `codegraph_explore "ShippingHubErrorCodes ShippingHubApplicationModule OnApplicationInitializationAsync ShippingHubViPhamRangBuoc LaTrungTheoTen IShippingCarrierLookup IShippingCarrierProvider ShippingCarrierProviderFactory TryGetLookup"` -> mã chỉ `0101`–`0113`, worker đăng ký vô điều kiện, `LaTrungTheoTen` theo tên index, `CarrierLookupResult` **không** có trường trạng thái hãng; `codegraph_explore "IShipmentAppService ShipmentEtos … ShipmentSubmitRetryWorker ShippingHubOptions ShippingHubSettingNames"` -> 3 ETO thông báo, `RunOnStart = true`, 8 setting; `codegraph_explore "ShipmentSubmitPipeline MarkSubmittingAsync CommitCreateOutcomeAsync IIdempotencyGuard …"` -> đổi trạng thái bằng entity + `xmin` (`LaXungDotDuLieu` ⇒ `0105`), outbox `onUnitOfWorkComplete: true`; `codegraph_explore "eCommerceMetricNames All … eCommercePermissionDefinitionProvider Shipping … LoyaltyWorkersOptions"` -> 4 metric shipping, 8 hằng quyền `Shipping`.

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đã có (đọc từ code — SHP-001 đã dựng)

| Thành phần | Hiện trạng | Bằng chứng |
|---|---|---|
| Entity `Shipment` | **Đủ** cột `SHP-002` (§5.2 SRS): `Status`, `StatusSource`, `ConfirmedAtUtc`, `PendingConfirmStatus`, `ProviderStatusCode`, `LastProviderEventAtUtc`, `SlaDueAtUtc`, `ReconcileAttemptCount`, `LastReconciledAtUtc`, `RowVersion` (`xmin`) — setter `private` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:18-70` |
| Máy trạng thái giai đoạn tạo | 6 cạnh `SHP-001` (`Draft→Submitting`, …, `Created→Cancelled`), NÉM `0105`; `AllowedEdges` cho test 13 × 13 | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentStateMachine.cs:15-52` |
| Vị từ huỷ | `CoTheHuy()` = `Draft` hoặc `Created` ∧ `LastProviderEventAtUtc` null ∧ `PendingConfirmStatus` null (`D-518`) — **WP-21 ghi hai cột này** ⇒ tự khoá huỷ | `Shipment.cs:217-219` |
| Enum | `ShipmentStatus` 0…12 (số đích danh), `ShipmentStatusSource` `Webhook 0`…`Command 4`, `ShipmentAttemptResult` | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/Shipments/ShipmentEnums.cs:9-50` |
| Mã lỗi | **chỉ** `0101`–`0113`; dải `02xx` để trống cho `SHP-002` (chú thích class) | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubErrorCodes.cs:4-53` |
| Tên index/CHECK | `IndexNames` (8 unique NND + 6 thường + 3 FK), `CheckNames` (gồm `CK_ShpShipments_BR004`) | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs:51-115` |
| Bắt `23505` theo tên | `ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, tenIndex)` (reflection, không Npgsql) | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShippingHubViPhamRangBuoc.cs:13-28` |
| Khuôn B1 (INSERT ở UoW `requiresNew` + đọc lại ở UoW mới) | `InsertDraftOrFindExistingAsync` — `:217` `Begin(requiresNew: true, isTransactional: true)`, `:247` `InsertAsync(autoSave: true)`, `:251` bắt theo tên, `:255` `Begin(requiresNew: true, isTransactional: false)` | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:212-265` |
| Đổi trạng thái có hàng rào DB | entity + `UpdateAsync(autoSave)` + `xmin`; `ViPhamRangBuocDb.LaXungDotDuLieu(ex)` ⇒ NÉM mã chuyển sai — **không** có repository `UPDATE … WHERE` riêng | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitPipeline.cs:75-90`, `:164-196` |
| Outbox | `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)` trong UoW `requiresNew` | `ShipmentSubmitPipeline.cs:184-189` |
| ETO hiện có | `ShipmentCreatedEto`/`ShipmentCreationFailedEto`/`ShipmentCancelledEto` gắn `INotificationEvent` (`D-515` (2)) | `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentEtos.cs:11` |
| `IShipmentAppService` | 11 method `SHP-001`; **0** method `SHP-002` | `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Shipments/IShipmentAppService.cs:13-52` |
| Cổng adapter | `IShippingCarrierProvider` (phí/tạo/huỷ) + `IShippingCarrierLookup` tuỳ chọn (tra theo `ClientOrderCode`, GHN **không** cài) + `TryGetLookup` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/IShippingCarrierLookup.cs:7-12`; `modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/ShippingCarrierProviderFactory.cs:57-58` |
| `CarrierLookupResult` | 8 trường (mã, phí, tiền tệ, lỗi) — **không** có mã trạng thái/thời điểm/COD ⇒ **không** dùng được cho đối soát | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierLookupResult.cs:10-66` |
| Khoá phân tán | `ShippingHubLockKeys`: `ShipmentCreate`, `SubmitRetry`, `RateSync`, `ProviderConfig` — chưa có khoá `SHP-002` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingHubLockKeys.cs:7-35` |
| Setting | 8 khoá `ShippingHub.*` (ngưỡng **chỉ** ở Setting, options **chỉ** cấu hình hãng) | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubSettingNames.cs:9-32`; `modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubOptions.cs:5-18` |
| Đăng ký worker | `OnApplicationInitializationAsync` đăng ký `ShipmentSubmitRetryWorker` **vô điều kiện** | `modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubApplicationModule.cs:52-55` |
| Worker hiện có | `RunOnStart = true`, chu kỳ đọc Setting mỗi nhịp | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitRetryWorker.cs:15-34` |
| Khuôn cờ worker | `Configure<LoyaltyWorkersOptions>(…GetSection(Section))` `:35`; nhánh `if (!Enabled) return;` `:42-53` | `modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyApplicationModule.cs:35`, `:42-53` |
| `IIdempotencyGuard` | `ThucThiAsync(key, payloadJson, xuLy)`; khoá phân tán theo khoá idempotency (chờ ≤ 5 s); `xuLy` lỗi ⇒ ghi `ThatBai` qua store (UoW ambient) **rồi** ném lại `:154-166`; `ThatBai` ⇒ cho thử lại `:124-126` | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27-34`, `:82-167`; `IdempotencyKey.Cua` `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyModels.cs:32` |
| Hàm băm | `ShipmentRequestBuilder.PayloadHash` (SHA-256 hex thường) `:175-176`; `CanonicalJsonHasher.Bam` (namespace `eCommerce.Messaging.Idempotency`, `PhienBanHienHanh = 1`) | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:175-176`; `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/CanonicalJsonHasher.cs:7`, `:24-27` |
| Quyền | 8 hằng `eCommerceConsts.Permissions.Shipping` `:516-534`; 8 `AddPermission` `:262-269`; test `TC02b_8_hang…` `Assert.Equal(8, …)` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:516-534`; `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:262-269`; `test/eCommerce.Tests/ShippingHub/ShippingHubLat2f1Tests.cs:429-432` |
| Metric | 4 tên `shipping_*` (`:186-198`), `All` `:201-268` | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:184-268` |
| DbContext | 5 `DbSet` `Shp*` `:92-96`; `ConfigureShippingHub` `:527-528` | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:90-96`, `:527-528` |
| Khuôn NND | annotation `"Npgsql:NullsDistinct" = false` + `HasDatabaseName(hằng)` | `modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs:30`, `:49-50` |
| Migration cuối | `20261213021124_Added_ShippingHub_CarriersAndShipments` | `src/eCommerce.EntityFrameworkCore/Migrations/` |
| Đếm NND toàn schema | `Assert.Equal(135L, …)` | `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs:244`, `:252` |
| Map HTTP mã Shipping | khối `0101`–`0113` ở Host | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:537` |
| Cấu hình Development | `ShippingHub:Providers:ghn:AllowSimulation = true`; **chưa** có `Workers` | `src/eCommerce.HttpApi.Host/appsettings.Development.json:15-22` |
| Allowlist ẩn danh | danh sách tên controller | `test/eCommerce.Tests/Authorization/AllowlistCongKhaiTests.cs:42` |
| Test cờ Loyalty (khuôn TC-43) | `BR023_Workers_*` `:739`, `:786`, `:794`; ca worker ShippingHub `:793-794` | `test/eCommerce.Tests/Loyalty/LoyaltyWorkersTests.cs:739`, `:786`, `:794`; `test/eCommerce.Tests/ShippingHub/ShippingHubLat2hTests.cs:793-794` |

### 1.2 WP-21 phải làm (IN)

1. Domain: máy trạng thái **giao vận** (đồ thị §3.1 SRS, một nguồn cạnh + bảng đến-được sinh tự động, lỗi `0205`) và `Shipment.ApplyProviderEvent` / `ConfirmFromReconciliation` / `ClearPendingConfirm` / `OverrideStatus`; 3 entity mới `ShipmentEvent`, `CarrierStatusMapping`, `ShipmentDiscrepancy`; 2 enum mới; mã `0201`–`0210`.
2. **Một** migration EF `Added_ShippingHub_ShipmentEventsAndDiscrepancies` (3 bảng, 4 unique NND, trigger append-only SQL thô) — §4.
3. Tầng xác thực + ghi vết + xử lý webhook (**không** nối endpoint công khai — §2.2): cổng `IShipmentWebhookVerifier` + factory, `ShipmentWebhookReceiver` (B1), `ShipmentEventProcessor` (B2).
4. Đối soát chủ động + nhặt lại sự kiện: cổng adapter tuỳ chọn đọc trạng thái hãng (§3.4), 2 job + 2 worker sau cờ `ShippingHub:Workers:Enabled` (`D-534`).
5. 7 method `IShipmentAppService` phần `SHP-002` + action trên `ShipmentController` (`/api/v1/shipping/**`, `[Authorize]`), 7 quyền, 4 ETO, 7 metric.

### 1.3 Ngoài phạm vi (OUT)

- **Controller webhook `[AllowAnonymous]`** (`POST /api/shipping/webhooks/{providerCode}/{tenantCode}`) — vùng cấm P10, chờ người (`D-533` (3), `D-424`, SRS §15.1 Q10). WP-21 **không** thêm tên nào vào `AllowlistCongKhaiTests`.
- Consumer ETO ở Sales (`SAL-003`), `REC-003`, `NOT-001`, `REP-001` — 0 bên nhận trong WP-21 (nợ đường bắt kịp, `D-515` (2)(iii)).
- Ghi nhận doanh thu / hoá đơn (P4 — chặn release, `D-533` (4)).
- Gọi API hãng thật (sandbox/production — M5). Payload webhook GHN/GHTK và API tra trạng thái **chưa xác minh** (Q1/Q2) ⇒ chỉ verifier/reader **giả lập** trong test; **không** cài `ParseAsync`/reader cho GHN bằng suy đoán.
- Seed mã trạng thái hãng — 0 mã đã đọc từ tài liệu hãng (§4.1).
- Job đồng bộ bảng giá (`D-535`), R6 (`D-517` (5)), `D-511`.

---

## 2. Ranh giới module

### 2.1 Chiều phụ thuộc (không đổi so với `SHP-001-arch` §2 — chỉ thêm kiểu trong cùng module)

```
Host ──▶ ShippingHub.Application (đã trong [DependsOn])
src/eCommerce.HttpApi (ShipmentController /api/v1/shipping/**) ──▶ ShippingHub.Application.Contracts (CHỈ IShipmentAppService + DTO)
src/eCommerce.EntityFrameworkCore ──▶ ShippingHub.EntityFrameworkCore (+3 DbSet)
  ShippingHub.Application ──▶ ShippingHub.Domain, ShippingHub.Application.Contracts
                          ──▶ Messaging.Domain (CHỈ eCommerce.Messaging.Idempotency — ngoại lệ D-515 (1); gồm CanonicalJsonHasher)
                          ──▶ src/eCommerce.Domain.Shared (hằng quyền), shared/eCommerce.Kernel (Money, metric)
  ShippingHub.Domain ──▶ ShippingHub.Domain.Shared
  ShippingHub.Application.Contracts ──▶ ShippingHub.Domain.Shared, shared/eCommerce.Kernel — KHÔNG Domain
```

**0** tham chiếu mới sang module khác. `ShippingHub` **không** gọi `Sales`/`Inventory`/`ICustomerLedger` (SRS §0). Vi phạm ranh giới hiện có: 0. Mới: 0.

### 2.2 Tầng nào chứa gì

| Tầng | Kiểu mới | Ghi chú |
|---|---|---|
| `Domain.Shared` | enum `ShipmentEventStatus` (`Received 0`, `Applied 1`, `Duplicate 2` giữ chỗ, `IgnoredStale 3`, `Rejected 4`, `Unmatched 5`, `PendingConfirmation 6`); enum `ShipmentDiscrepancyKind` (`StatusMismatch 0`…`UnmatchedEvent 5`); 10 hằng `0201`–`0210` trong **cùng** `ShippingHubErrorCodes`; hằng tên index/CHECK/trigger trong `ShippingHubConsts`; khoá Setting mới trong `ShippingHubSettingNames` | enum ở đây vì cả entity lẫn DTO/ETO dùng (`D-515` (3)) |
| `Domain` | `ShipmentDeliveryStateMachine` (static, danh sách cạnh §3.1 + bảng đến-được sinh từ danh sách, NÉM `0205`); method mới trên `Shipment`; entity `ShipmentEvent` (append-only, chỉ method đổi 5 cột xử lý), `CarrierStatusMapping`, `ShipmentDiscrepancy`; cổng `IShipmentWebhookVerifier` + `IShipmentWebhookVerifierFactory` + record `WebhookVerificationContext`/`WebhookVerificationResult`/`ProviderShipmentEvent`; cổng tuỳ chọn `IShippingCarrierStatusReader` + `CarrierShipmentStatusResult`; hàm thuần `ShipmentWebhookPayloadMasker` (BR-006), `ShipmentEventKeys` (ProviderEventId/RunId); khoá mới trong `ShippingHubLockKeys` | cổng hãng ở Domain như `IShippingCarrierProvider` (`SHP-001-arch` §2) — Contracts **không** lộ cổng hãng (B3) |
| `Application` | `ShipmentWebhookReceiver` (B1, public, **không** `IApplicationService`, **không** route); `ShipmentEventProcessor` (B2); `CarrierStatusMapper`; `ShipmentDiscrepancyWriter`; `ShipmentReconciler` (dùng chung job + `TriggerReconcileAsync`); `ShipmentReconcileJob` + `ShipmentReconcileWorker`; `ShipmentEventRetryJob` + `ShipmentEventRetryWorker`; `ShippingHubWorkersOptions`; `ShipmentEtoFactory` thêm 4 hàm dựng; `ShipmentAppService` (partial) thêm 7 method | |
| `Application.Contracts` | 4 ETO (§3.3); DTO `ShipmentEventDto`, `GetShipmentEventsInput`, `ReconcileResultDto`, `OverrideShipmentStatusDto`, `DiscrepancyDto`, `GetDiscrepanciesInput`, `ResolveDiscrepancyDto`, `CarrierStatusMappingDto`, `GetStatusMappingsInput`, `UpsertStatusMappingDto`; 7 method trên `IShipmentAppService` | **không** có interface webhook ở Contracts (§2.3) |
| `EntityFrameworkCore` | cấu hình 3 bảng + migration (§4) | |
| `src/` (thay đổi chéo, app → module) | `ShipmentController` thêm action; `eCommerceConsts.Permissions.Shipping` +7; provider +7; `eCommerceDbContext` +3 `DbSet`; map HTTP `0205`/`0206`/`0208`; `appsettings.Development.json` `ShippingHub:Workers:Enabled = true` | |
| `shared/` | 7 tên metric + `All` + instrument + bảng ký hiệu | |

### 2.3 "Làm tầng xử lý nhưng KHÔNG nối endpoint công khai" (giữ P10)

- `ShipmentWebhookReceiver.ReceiveAsync(WebhookInbound, ct)` và `ShipmentEventProcessor.ProcessAsync(Guid eventId, ct)` là **class public trong `ShippingHub.Application`**, đăng ký DI transient; **không** cài `IApplicationService`, **không** `[RemoteService]` ⇒ ConventionalControllers **không** sinh route (chỉ sinh cho `IApplicationService`).
- **0** interface webhook ở `Application.Contracts` ⇒ `src/eCommerce.HttpApi` không thấy kiểu nào để dựng controller ẩn danh. Khi người duyệt P10: WP sau thêm `IShipmentWebhookReceiver` vào Contracts (additive) + controller + dòng allowlist + rate limit.
- Bên gọi trong WP-21: (1) test unit/integration gọi thẳng receiver/processor (`D-533` (3) "đường nhận webhook chỉ kiểm qua test gọi thẳng app service/handler"); (2) `ShipmentEventRetryJob` gọi `ProcessAsync`.
- Test kiến trúc (giao `qa`): reflection — trong mọi assembly `eCommerce*` **0** kiểu có `[AllowAnonymous]` mới so với allowlist; `ShipmentWebhookReceiver`/`ShipmentEventProcessor` **không** cài `IApplicationService`.

| # | Luật | Cách giữ |
|---|---|---|
| B1 | `ShippingHub` sở hữu 3 bảng mới; mã `eCommerce:Shipping:02xx`; khoá `shipping:*`. FK trong module duy nhất: `ShpDiscrepancies.ShipmentId → ShpShipments` (`Restrict`). `ShpShipmentEvents` **không** FK (dòng `Unmatched` không có vận đơn) | test reflection `HasOne` ngoài module = 0 (đã có, mở rộng) |
| B2 | 0 `ProjectReference` mới; kiểu module khác dùng ⊆ danh sách `SHP-001-arch` §2 B2 | test kiểu dùng đã có (không đổi danh sách) |
| B3 | Module khác vào `ShippingHub` chỉ qua ETO hoặc `IShipmentAppService` | quét `using` (đã có) |
| B4 | 3 entity mới có `DbSet` | `DbSetRegistrationTests` |
| B5 | Bảng mới `IMultiTenant`; 0 `IgnoreQueryFilters()`; đọc ánh xạ dùng chung bằng `ICurrentTenant.Change(null)` | quét mã |

---

## 3. Hợp đồng

### 3.1 `IShipmentAppService` — 7 method thêm (additive, bên gọi: FE Web Admin qua `ShipmentController`)

Chữ ký + permission **nguyên** SRS §6.1 bảng "Method của `IShipmentAppService`" (`GetAsync`/`GetListAsync` đã có, dùng chung):

```csharp
Task<PagedResultDto<ShipmentEventDto>> GetEventsAsync(GetShipmentEventsInput input);          // Shipments.View
Task<ReconcileResultDto> TriggerReconcileAsync(Guid shipmentId);                              // Shipments.Reconcile — [UnitOfWork(isTransactional: false)]
Task<ShipmentDto> OverrideStatusAsync(OverrideShipmentStatusDto input);                       // Shipments.Override
Task<PagedResultDto<DiscrepancyDto>> GetDiscrepanciesAsync(GetDiscrepanciesInput input);      // Discrepancies.View
Task<DiscrepancyDto> ResolveDiscrepancyAsync(ResolveDiscrepancyDto input);                    // Discrepancies.Resolve
Task<PagedResultDto<CarrierStatusMappingDto>> GetStatusMappingsAsync(GetStatusMappingsInput input); // StatusMappings.View
Task<CarrierStatusMappingDto> UpsertStatusMappingAsync(UpsertStatusMappingDto input);         // StatusMappings.Manage (+ Approve nếu bật IsConfirmedByCarrier)
Task<CarrierStatusMappingDto> ApproveStatusMappingAsync(Guid id);                             // StatusMappings.Approve
```

(SRS liệt kê 10 dòng gồm `GetAsync`/`GetListAsync` ⇒ 8 method mới; trên là 8 — `ApproveStatusMappingAsync` tính riêng.)

- `TriggerReconcileAsync` gọi đối soát hãng ⇒ **`[UnitOfWork(isTransactional: false)]` ở cả action controller và app service** (cùng lý do `D-503` Q3, `SHP-001-arch` §3.1); test đồng bộ thuộc tính UoW controller ↔ app service đã có — mở rộng cho action mới.
- `OverrideStatusAsync`: khoá `ShippingHubLockKeys.ShipmentOverride(tenantId, shipmentId)` chờ `LockWaitSeconds`, bận ⇒ `eCommerce:Lock:0001` (409); **không** guard idempotency (BR-002).
- Route (`D-525`): `GET shipments/{id:guid}/events`, `POST shipments/{id:guid}/reconcile`, `POST shipments/{id:guid}/override-status`, `GET discrepancies`, `POST discrepancies/{id:guid}/resolve`, `GET status-mappings`, `PUT status-mappings`, `POST status-mappings/{id:guid}/approve` — **cùng** `ShipmentController` tiền tố `api/v1/shipping`, `[Authorize]` cấp class + `[Authorize(<hằng>)]` mỗi action.
- Phiên bản: DTO additive; `schema.d.ts` đổi ⇒ `pnpm spec:snapshot` + `pnpm gen:api` cùng lát controller.

### 3.2 Cổng webhook (`ShippingHub.Domain`, namespace `eCommerce.ShippingHub.Webhooks`)

Chữ ký `IShipmentWebhookVerifier`, `WebhookVerificationContext`, `WebhookVerificationResult` **nguyên** SRS §6.1 (6 nhãn `FailureReason` hữu hạn). Bổ sung arch:

```csharp
public interface IShipmentWebhookVerifierFactory
{
    IShipmentWebhookVerifier? TryGet(string providerCode);   // không có ⇒ 0207 (fail-closed)
}

public sealed record ProviderShipmentEvent(
    string? ProviderEventId, string? ProviderTrackingCode, string? ProviderStatusCode,
    DateTime? ProviderOccurredAtUtc, decimal? CodAmount, string? CodCurrency, string? Reason);

// Application — KHÔNG ở Contracts (§2.3)
public sealed record WebhookInbound(string ProviderCode, string TenantCode, string RawBody, long BodyLength,
    string SourceIp, string? HashToken, IReadOnlyDictionary<string, string> Headers);
public sealed record WebhookReceiveResult(bool Accepted, int HttpStatus, string? FailureCode,
    ShipmentEventStatus? EventStatus, Guid? ShipmentEventId, string CorrelationId);
```

- Factory khuôn `ShippingCarrierProviderFactory` (bảng `ProviderCode → Type`, so không phân biệt hoa/thường).
- **WP-21 cài 0 verifier thật** (payload/chữ ký GHN/GHTK chưa xác minh — Q1, `D-533` (5)). Test dùng `FakeShipmentWebhookVerifier`. Phần dùng chung **có** thể dựng thật (không phụ thuộc NCC): kiểm kích thước (`MaxWebhookBodyBytes` ⇒ `0209`), IP ∈ allowlist CIDR (rỗng ⇒ `0207`), so `HashToken` hằng thời gian (`CryptographicOperations.FixedTimeEquals`; thiếu cấu hình ⇒ `0207`, sai ⇒ `0202`) — đặt ở lớp cơ sở `ShipmentWebhookVerifierBase` để verifier hãng chỉ cài `ParseAsync` + chữ ký riêng.
- Tenant từ `{tenantCode}`: `IWebhookTenantResolver` (Application) qua `ITenantStore` của ABP; không thấy/không hoạt động ⇒ `0207` (404). Biểu diễn tenant host (`TenantId = NULL`) trên URL ⇒ **câu hỏi mở `SHP-002-AQ3`**.
- Thứ tự (BR-001): kích thước → hãng đã cấu hình → tenant → IP → token → **rồi mới** `ParseAsync` (`0203` khi thiếu `ProviderTrackingCode`/`ProviderStatusCode`). Từ chối ⇒ **0** dòng, log `Warning` (không payload), `shipping_webhook_rejected_total{provider,reason}`.

### 3.3 Sự kiện (ETO, `Application.Contracts`, namespace `eCommerce.ShippingHub.Events`)

| ETO | Trường (khớp SRS §7.1) | Nguồn cột |
|---|---|---|
| `ShipmentStatusChangedEto` | `TenantId`, `ShipmentId`, `OrderId`, `ChannelCode`, `ProviderCode`, `TrackingCode`, `FromStatus`, `ToStatus`, `StatusSource`, `ConfirmedAtUtc`, `OccurredAtUtc`, `CorrelationId` | `ShpShipments` (sau cập nhật) + `ShpShipmentEvents` (`ProviderOccurredAtUtc ?? ReceivedAtUtc`, `CorrelationId`); `FromStatus` = `Status` trước `ApplyProviderEvent` — **không** có cột (xem AQ2) |
| `ShipmentDeliveredEto` | như trên + `CodAmount`, `CodCurrency`, `DeliveredAtUtc` (= `ConfirmedAtUtc`) | `ShpShipments` |
| `ShipmentReturnedEto` | như `ShipmentStatusChangedEto` + `ReturnedAtUtc` (= `ConfirmedAtUtc`); **không** COD (SRS-delta S6) | `ShpShipments` |
| `ShipmentDiscrepancyFoundEto` | `TenantId`, `ShipmentId`, `Kind`, `ExpectedStatus`, `ActualStatus`, `ExpectedAmount`, `ActualAmount`, `Currency`, `DetectedAtUtc` | `ShpDiscrepancies` |

- Phát `ShipmentStatusChangedEto` **chỉ** khi `Status` đổi thực sự (không phát cho `IgnoredStale`/`PendingConfirmation`/`Rejected`); `Delivered`/`Returned` (chỉ `Reconciliation`) phát **hai** ETO (changed + delivered/returned) cùng UoW. Hấp thụ `Cancelled` do webhook ⇒ chỉ `ShipmentStatusChangedEto`.
- `ShipmentDiscrepancyFoundEto` chỉ khi **chèn** dòng mới (BR-013).
- Cơ chế: khuôn as-built `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)` trong UoW B2/B3 (`ShipmentSubmitPipeline.cs:185`).
- **Phân loại (E1)** ⇒ **câu hỏi mở `SHP-002-AQ2`** — khuyến nghị: `INotificationEvent` theo tiền lệ `D-515` (2) (mọi trường ghi DB cùng transaction), test ánh xạ thuộc tính → cột; `FromStatus` là ngoại lệ có tên. Loại "mang dữ liệu + `IEventCoverageProbe` fail-closed": WP-21 có 0 consumer ⇒ mọi chuyển trạng thái bị chặn vĩnh viễn.

### 3.4 Cổng đọc trạng thái hãng cho đối soát (`ShippingHub.Domain`, `eCommerce.ShippingHub.Carriers`)

`IShippingCarrierLookup`/`CarrierLookupResult` (§1.1) không có mã trạng thái ⇒ thêm **interface tuỳ chọn riêng** (khuôn S6/B6 `SHP-001-arch` — không đổi `IShippingCarrierProvider`):

```csharp
public interface IShippingCarrierStatusReader
{
    string ProviderCode { get; }
    Task<CarrierShipmentStatusResult> GetStatusAsync(string providerTrackingCode, CancellationToken ct = default);
}

public sealed record CarrierShipmentStatusResult   // bất biến khuôn D-129, dựng sai ⇒ ArgumentException
{
    bool Success; bool Found; string? ProviderStatusCode; DateTime? ProviderOccurredAtUtc;
    decimal? CodAmount; string? CodCurrency; CarrierFailureKind FailureKind; string? FailureCode; string? FailureMessage;
    // NotFound() · Status(code, occurredAtUtc, cod, currency) · Failure(kind, code, message)
}
// IShippingCarrierProviderFactory thêm: IShippingCarrierStatusReader? TryGetStatusReader(string providerCode);
```

- **GHN chưa cài** (endpoint tra trạng thái **chưa xác minh** — Q1, R3-2; cấm suy đoán). `TryGetStatusReader("ghn")` ⇒ `null` ⇒ job/`TriggerReconcileAsync`: log `Warning` + `shipping_reconcile_failed_total{provider}`, **không** đổi dữ liệu, `ReconcileResultDto(Outcome = NotSupported)`. Test dùng reader giả lập (khuôn `LookupGia` của `ShippingHubLat2hTests`).
- Bên gọi: `ShipmentReconciler` (job + `TriggerReconcileAsync`). Hệ quả: tới khi có reader thật, **không** vận đơn nào lên `Delivered`/`Returned` (BR-004 giữ — an toàn, nhưng `SHP-002` chưa "chạy" được với GHN — R8).
- Cấu hình reader thật sau này: `Providers:{code}:StatusPath` (cạnh `FeePath`/`CreatePath`/`CancelPath` có sẵn), timeout/retry dùng Setting `CallTimeoutSeconds`/`MaxRetries` đã có (SRS-delta S5).

### 3.5 Mã lỗi, quyền, metric, setting, khoá

- **Mã** (thêm vào **cùng** `ShippingHubErrorCodes`, 0 trùng dải `0101`–`0113`): `0201 WebhookIpNotAllowed` · `0202 WebhookBadToken` · `0203 WebhookMalformed` · `0204 ShipmentNotMatched` · `0205 DeliveryStatusTransitionInvalid` (khác `0105` của giai đoạn tạo) · `0206 ManualStatusNotAllowed` · `0207 WebhookNotConfigured` · `0208 ShipmentAlreadyTerminal` · `0209 WebhookTooLarge` · `0210 UnmappedProviderStatus` (tên tạm, `be` chọn tên cuối). Test dải của `D-512` ⑥ ("mọi hằng ∈ `0101`–`0199`") — **chưa đối chiếu** vị trí test; `be` nới thành `{0101–0199} ∪ {0201–0210}` cùng lát. Map HTTP Host (WP-21 chỉ mã ra qua Web Admin): `0205` ⇒ `409` (sửa tay `UPDATE` 0 dòng), `0206` ⇒ `400`, `0208` ⇒ `409`. Mã chỉ của webhook (`0201`/`0202`/`0203`/`0207`/`0209`) **không** map ở WP-21 — `WebhookReceiveResult.HttpStatus` mang mã HTTP cho controller tương lai (`0207` có hai HTTP 403/404 nên phải ở controller).
- **Quyền** (SRS §9 v0.4.4): 7 hằng vào **cùng** `eCommerceConsts.Permissions.Shipping` — `ShipmentsReconcile`, `ShipmentsOverride`, `DiscrepanciesView`, `DiscrepanciesResolve`, `StatusMappingsView`, `StatusMappingsManage`, `StatusMappingsApprove` (giá trị `GroupName + ".Shipping.<Nhóm>.<Lá>"`) + 7 `AddPermission` ngay sau `eCommercePermissionDefinitionProvider.cs:269`; `TC02b` (`ShippingHubLat2f1Tests.cs:429`) **đổi tên + nâng 8 → 15** cùng lát; ma trận `200/401/403` thêm 8 action.
- **Metric** (7, SRS §13): `shipping_webhook_received_total{provider,result}`, `shipping_webhook_rejected_total{provider,reason}`, `shipping_reconcile_failed_total{provider}`, `shipping_reconcile_discrepancy_total{provider,kind}`, `shipping_webhook_missing_total{provider}`, `shipping_shipments_stuck` (gauge, setter khuôn `SetShippingShipmentsPendingSubmit`), `shipping_status_skipped_total{provider,from,to}` ⇒ hằng trong `eCommerceMetricNames` + `All` (sau `ShippingShipmentsPendingSubmit`, `eCommerceMetrics.cs:267`) + instrument + bảng ký hiệu + `XC-005` §5.1 **cùng commit**. Nhãn `kind`/`from`/`to` có trong `Allowed` theo SRS §13 — **chưa đối chiếu** lại `eCommerceMetricTags.Allowed`. Nơi phát qua lớp telemetry (metric `null` ⇒ im lặng — BR-014, TC-31).
- **Setting** (ngưỡng — `ShippingHubSettingNames` + `ShippingHubSettingDefinitionProvider`, mặc định SRS §6.3): `ReconcilePeriodSeconds` 900, `ReconcileBatchSize` 200, `MaxReconcileAttempts` 10, `StuckInTransitHours` 72, `UnprocessedEventRetryMinutes` 10, `MaxEventProcessAttempts` 5, `UnmatchedEventWarnMinutes` 60, `MaxWebhookBodyBytes` 65536, `WebhookIpAllowlist.{providerCode}` (chuỗi CIDR phân cách dấu phẩy, mặc định rỗng ⇒ `0207`; khai cho mã trong bảng đăng ký provider — hôm nay `ghn`). **Options** (`ShippingHubProviderOptions`): `Webhook:HashToken` (secret ngoài, rỗng ⇒ `0207`), `Webhook:HasSignature`, `StatusPath`. **`ShippingHubWorkersOptions`** — §6.
- **Khoá** (`ShippingHubLockKeys`, không tiền tố): `ReconcileRun(providerCode, tenantId)` = `shipping:reconcile:{provider}:{tenant|host}`, `UnprocessedEventRetry(tenantId)` = `shipping:event-retry:{tenant|host}`, `ShipmentOverride(tenantId, shipmentId)` = `shipping:shipment:{tenant|host}:{shipmentId}`. `ProviderConfig` đã có. Thứ tự giành cố định (không vòng): khoá job → khoá guard idempotency → `shipment-create` (SkipIfBusy) — cùng thứ tự job `SHP-001`.

---

## 4. Schema & migration

**Một chủ migration** = `be` lát `W21-2b`; EF sinh `Added_ShippingHub_ShipmentEventsAndDiscrepancies` (snapshot hợp nhất). Cột/kiểu **nguyên** SRS §5.2; bảng dưới chỉ ghi phần arch chốt. **`ShpShipments` 0 đổi** — đã đủ cột (§1.1, SRS §11) ⇒ **không** `ALTER`, **không** backfill (SRS §11, TC-41).

| Bảng (module chủ `ShippingHub`) | Ràng buộc / index (tên = hằng `ShippingHubConsts`) | Độ dài |
|---|---|---|
| `ShpShipmentEvents` (entity `ShipmentEvent`, `IMultiTenant`, `RowVersion` = `xmin`) | **UNIQUE NND** `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` `(TenantId, ProviderCode, ProviderEventId)` | 58 |
| | IX `IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc` · IX `IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt` `(TenantId, ProviderTrackingCode, ProviderOccurredAtUtc)` · IX `IX_ShpShipmentEvents_PayloadHash` | 50 · 51 · 32 |
| | CHECK `CK_ShpShipmentEvents_PayloadHash` `"PayloadHash" ~ '^[0-9a-f]{64}$'` | 32 |
| | TRIGGER `TR_ShpShipmentEvents_AppendOnly` (`BEFORE UPDATE OR DELETE … FOR EACH ROW`) + `BEFORE TRUNCATE … FOR EACH STATEMENT` — dưới | 31 |
| `ShpCarrierStatusMappings` (entity `CarrierStatusMapping`) | **UNIQUE NND** `UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom` `(TenantId, ProviderCode, ProviderStatusCode, EffectiveFrom)` | 62 |
| `ShpDiscrepancies` (entity `ShipmentDiscrepancy`) | **UNIQUE NND** `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId` | 50 |
| | **UNIQUE NND partial** `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open` `(TenantId, ShipmentId, Kind) WHERE "ResolvedAtUtc" IS NULL` | 49 |
| | IX `IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc`; FK `ShipmentId → ShpShipments` `Restrict` ⇒ EF sinh `IX_ShpDiscrepancies_ShipmentId` (thêm vào `FkIndexNames`) | 56 · 30 |

- NND: khuôn annotation `"Npgsql:NullsDistinct" = false` + `HasDatabaseName(hằng)` (`ShippingHubDbContextModelCreatingExtensions.cs:30`, `:49-50`); partial bằng `HasFilter("\"ResolvedAtUtc\" IS NULL")`. Ba tên `UX_` theo SRS §5.2 dùng **chung** cho `HasDatabaseName` và nhánh bắt `23505` (`LaTrungTheoTen`) — lệch tên ⇒ webhook trùng thành lỗi (TC-02 đỏ).
- `PostgreSqlSchemaTests.cs:252` **135 → 139** (+4 NND) cùng PR; test đích danh liệt kê 4 tên mới + 4 IX + 1 FK + CHECK + trigger (M8).
- **Trigger append-only (SQL thô, BR-005):** hàm `shp_shipment_events_append_only()`: `DELETE`/`TRUNCATE` ⇒ `RAISE EXCEPTION`; `UPDATE` ⇒ từ chối khi `OLD."Status" <> 0` **hoặc** `(to_jsonb(NEW) - ARRAY['Status','AttemptCount','ProcessedAtUtc','FailureCode','MappedStatus']) IS DISTINCT FROM (to_jsonb(OLD) - ARRAY[…cùng 5…])` — danh sách **trắng** đúng SRS §5.2, cột thêm sau tự bất biến. `ERRCODE` cố định (đề xuất `restrict_violation` `23001`) để test nhận diện. Đặt bằng `migrationBuilder.Sql(...)` thêm vào `Up()` của migration EF vừa sinh (chưa merge) + `DROP TRIGGER/FUNCTION` ở `Down()`; `.Designer.cs`/snapshot không đổi vì trigger ngoài model.
- `ShipmentEvent` có **một** method đổi trạng thái xử lý (`DanhDau(status, failureCode, mappedStatus, processedAtUtc)`, chỉ từ `Received` — sai ⇒ NÉM) và `TangSoLanXuLy()`; mọi thuộc tính khác `private set`, chỉ gán ở constructor.
- Dòng do đối soát: `ProviderEventId = "reconcile:{runId}:{shipmentId:N}"` (≤ 85), chèn **thẳng** ở trạng thái cuối (`Applied`/`Rejected`/…) — trigger chỉ chặn `UPDATE`/`DELETE`, không chặn `INSERT`.

### 4.1 Kế hoạch migration và đường lùi

| Bước | Việc |
|---|---|
| Trước `migrations add` | `git status` sạch; một chủ (`be` `W21-2b`); không luồng nào khác sửa snapshot (`09-parallel-sessions.md` §6) |
| **Expand** | 3 bảng mới + 4 unique + 5 index + CHECK + FK + trigger; **0** đụng bảng có dữ liệu |
| Migrate | không có (bảng mới rỗng; `ShpShipments` không backfill — SRS §11) |
| Contract | không có |
| Áp | `pg_dump` DB dev trước (DB có dữ liệu bảng khác — M9, ghi đường dẫn vào handover) → `dotnet build eCommerce.slnx --no-incremental` → `dotnet run --project src/eCommerce.DbMigrator` (**cấm** `dotnet ef database update` — `D-75`) → kiểm `__EFMigrationsHistory`, `\d "ShpShipmentEvents"` (trigger có mặt), 4 tên unique, thử `UPDATE`/`DELETE` trong `BEGIN … ROLLBACK` bị từ chối |
| Seed | `ShpCarrierStatusMappings`: **0 dòng** ở WP-21 — 0 mã trạng thái đã đọc từ tài liệu hãng (SRS §11, Q1). Khi có mã đã xác minh: contributor idempotent khuôn `TaxRateScheduleDataSeedContributor` (`GetCountAsync() > 0 ⇒ return`), `IsConfirmedByCarrier = false` mọi dòng |
| **Đường lùi** | (1) cờ `ShippingHub:Workers:Enabled = false` ⇒ 0 job đối soát/nhặt lại; (2) không có endpoint webhook ⇒ 0 dòng `ShpShipmentEvents` từ ngoài; (3) gỡ 8 action Web Admin = revert lát controller (bảng giữ, vô hại); (4) `Down()` xoá trigger + 3 bảng **chỉ khi** không còn `ShpDiscrepancies` chưa `ResolvedAtUtc` (SRS §11) — trước đó `pg_dump`; (5) enum lưu DB chỉ thêm cuối (`D-17`) — bỏ một giá trị = ngừng ghi, giữ số |

---

## 5. Luồng

### 5.1 B1 — ghi vết (`ShipmentWebhookReceiver.ReceiveAsync`, không UoW ambient có transaction)

1. Xác thực §3.2 (không DB ngoài tra tenant/Setting). Từ chối ⇒ trả `WebhookReceiveResult(Accepted=false, HttpStatus, FailureCode)`, 0 dòng.
2. `using (CurrentTenant.Change(tenantId))`; `ParseAsync` ⇒ `ProviderShipmentEvent`.
3. `PayloadHash = CanonicalJsonHasher.Bam(rawBody)` (`PayloadHashVersion = 1` = `PhienBanHienHanh`; băm thân **gốc** đã chuẩn hoá để phát hiện xung đột ở phần bị che); `ProviderEventId = event.ProviderEventId ?? "h:" + PayloadHash`; `RawPayloadMasked = ShipmentWebhookPayloadMasker.Apply(rawBody)` (BR-006; khuôn `PaymentTransaction.MaskSensitiveData` — **chưa đối chiếu** tập mẫu che; tối thiểu SĐT, email, số tài khoản; test TC-07).
4. UoW `Begin(requiresNew: true, isTransactional: true)`: `InsertAsync(ShipmentEvent(Status = Received), autoSave: true)` → `CompleteAsync` ⇒ trả `Accepted = true`, `ShipmentEventId`.
5. `catch` khi `LaTrungTheoTen(ex, IndexNames.UxShipmentEventProviderEventId)` (tên/SqlState khác ⇒ ném lại): để UoW dispose; UoW **mới** `Begin(requiresNew: true, isTransactional: false)` đọc `PayloadHash` dòng gốc theo `(ProviderCode, ProviderEventId)`: bằng ⇒ A1 (log `Information`, `result="duplicate"`); khác ⇒ E8 (log `Error` `ErrorCode = eCommerce:Messaging:0001`, hash cũ/mới, `result="payload_conflict"`). Cả hai: 0 dòng mới, `Accepted = true` (200). Khuôn `ShipmentAppService.cs:212-265`.
6. Thời điểm chạy B2 so với phản hồi HTTP là việc của **controller tương lai** (inline sau B1 hoặc sau khi gửi phản hồi); WP-21 tách hai method để test gọi `ReceiveAsync` rồi `ProcessAsync`.

### 5.2 B2 — xử lý (`ShipmentEventProcessor.ProcessAsync(eventId)`)

1. UoW `Begin(requiresNew: true, isTransactional: true)`; đọc dòng; `Status ≠ Received` ⇒ thoát (đã xử lý).
2. `IIdempotencyGuard.ThucThiAsync(IdempotencyKey.Cua($"shipping:webhook:{ProviderCode}", ProviderEventId), RawPayloadMasked, xuLy)`:
   - `TraVeKetQuaCu` ⇒ thoát, `result="duplicate"`; `DangXuLy` ⇒ thoát, giữ `Received` (job nhặt lại); `XungDotPayload` ⇒ `DanhDau(Rejected, eCommerce:Messaging:0001)` + log `Error`.
3. Trong `xuLy`: tra `Shipment` theo `(ProviderCode, ProviderTrackingCode)` (index `UxShipmentTrackingCode`). Không thấy ⇒ **giữ `Received`, không tăng `AttemptCount`**; job đánh `Unmatched` theo tuổi (§5.4, SRS-delta S4).
4. `CarrierStatusMapper.ResolveAsync(provider, code, atUtc)`: tenant hiện tại trước, không có ⇒ dòng dùng chung trong `ICurrentTenant.Change(null)`; hiệu lực `EffectiveFrom ≤ ngày(atUtc) < EffectiveTo` (lịch UTC — SRS-delta S11). Không ánh xạ ⇒ `MappedStatus = null`, `DanhDau(Rejected, 0210)` + `Discrepancy(UnmappedStatusCode)` + `Warning` (NFR-010).
5. **Khoá `shipment-create`** khi vận đơn đang `Created` — chờ `SHP-002-AQ1` (khuyến nghị: `TryAcquire` thời gian chờ 0, bận ⇒ ném để giữ `Received`; đọc lại trong khoá).
6. `Shipment.ApplyProviderEvent(...)` (§5.6) ⇒ `Applied`/`IgnoredStale`/`PendingConfirmation`, hoặc NÉM `0205` ⇒ bắt **trong** `xuLy`: `DanhDau(Rejected, 0205)` + log `Error` (+ `Discrepancy(StatusMismatch)` cho chuyển ngược/hấp thụ — SRS §12) rồi **trả bình thường** (không ném ra guard) để dòng `Rejected` commit.
7. `UpdateAsync(shipment)` + `DanhDau(...)` + outbox ETO (§3.3) + `Discrepancy` nếu có — cùng UoW → `CompleteAsync`.
8. **E7** (`LaXungDotDuLieu` khi `CompleteAsync` — `xmin` lệch): rollback; UoW `requiresNew` riêng `TangSoLanXuLy()` (dòng giữ `Received`); vượt `MaxEventProcessAttempts` ⇒ `DanhDau(Rejected, 0205)` + `Error`.
9. **`23505` của `ShpDiscrepancies` trong `xuLy`** (SRS §12 B3 (ii), BR-013 v0.4.4): bắt theo **tên** một trong hai unique **bên trong** `xuLy` (trước khi tới guard — nếu lọt, guard ghi `ThatBai` trong giao dịch đã huỷ ⇒ `25P02` che mất `23505`, `IdempotencyGuard.cs:161-162`); UoW `requiresNew` mới đọc dòng mở: có ⇒ `LastSeenAtUtc`; không ⇒ log `Information`; rồi **ném lại** ⇒ B2 rollback (bản ghi guard rollback cùng — store dùng UoW ambient), bước 8 tăng `AttemptCount`, job nhặt lại. Test TC-42.

### 5.3 B3 — job đối soát (`ShipmentReconcileJob`, worker chu kỳ `ReconcilePeriodSeconds`)

- Liệt kê tenant có vận đơn chưa hấp thụ (khuôn `ShipmentSubmitRetryJob.ChayAsync`); mỗi tenant × hãng: khoá `ReconcileRun` **SkipIfBusy** (bận ⇒ log + `lock_skipped_total{module="shipping"}` — E9); `runId = yyyyMMddHHmm` của kỳ (UTC); guard `IdempotencyKey.Cua($"shipping:reconcile:{provider}", $"{tenant|host}:{runId}")` (SRS §7.3 ghi value = `runId` — thêm tenant để không đụng giữa tenant; SRS-delta S10).
- Chọn ≤ `ReconcileBatchSize`: ưu tiên `PendingConfirmStatus IS NOT NULL` (index `IxShipmentLastReconciledPending`), rồi quá `SlaDueAtUtc` (`IxShipmentStatusSlaDue`), rồi lâu chưa đối soát; bỏ `ReconcileAttemptCount ≥ MaxReconcileAttempts`.
- Mỗi vận đơn (`ShipmentReconciler.ReconcileAsync`): `TryGetStatusReader` null ⇒ §3.4; gọi hãng **ngoài** transaction; thất bại ⇒ UoW `requiresNew` `ReconcileAttemptCount++`, `FailureReason` (đã che), `shipping_reconcile_failed_total`; chạm trần ⇒ `Discrepancy` + cảnh báo. Thành công ⇒ **mỗi vận đơn một UoW `Begin(requiresNew: true, isTransactional: true)`** (không gộp lô, không lồng UoW lượt chạy — SRS §12 B3 v0.4.4): reset `ReconcileAttemptCount = 0`, `LastReconciledAtUtc`, chèn `ShipmentEvent` đối soát, `ApplyProviderEvent(source: Reconciliation)` / `ClearPendingConfirm()` + `Discrepancy(WebhookOnly)` khi hãng chưa giao, `AmountMismatch` khi COD lệch (`Money.Equals` cùng `Currency`, dung sai 0), outbox. `Delivered` không qua webhook ⇒ `shipping_webhook_missing_total`.
- `23505` `ShpDiscrepancies` ở job (đường (i)): để UoW vận đơn dispose (rollback cả trạng thái + outbox), UoW mới đọc dòng mở ⇒ `LastSeenAtUtc` hoặc `Information`; vận đơn được chọn lại nhịp sau; đi tiếp vận đơn kế (TC-38, TC-42).
- Gauge `shipping_shipments_stuck` = số chưa hấp thụ quá `SlaDueAtUtc`/`StuckInTransitHours`, ghi mỗi nhịp; nhịp rỗng < 10 log (NFR-009).

### 5.4 Job nhặt lại sự kiện (`ShipmentEventRetryJob`, chu kỳ `UnprocessedEventRetryMinutes`)

1. **Trước** khi giành khoá (chỉ đọc PostgreSQL): đếm `Received` quá `UnprocessedEventRetryMinutes`; > 0 ⇒ **một** log `Warning` mỗi nhịp mỗi instance (TC-40, §8.2 #7).
2. Khoá `UnprocessedEventRetry` SkipIfBusy; chọn `Received` cũ (index `IX_…_Status_ReceivedAtUtc`), `ProcessAsync` từng dòng (lỗi một dòng không chặn dòng khác).
3. Vận đơn không thấy và `ReceivedAtUtc` quá `UnmatchedEventWarnMinutes` ⇒ `DanhDau(Unmatched, 0204)` + `Warning` + `result="unmatched"`; **không** xoá (A4).

### 5.5 Sửa tay `OverrideStatusAsync`

Khoá `ShipmentOverride` → UoW transactional → `Shipment.OverrideStatus(target, reason, nowUtc)`: `target ∈ {Delivered, Returned}` ⇒ `0206`; nguồn hấp thụ ⇒ `0208`; chỉ cạnh trực tiếp #1–#10 (không #16) — sai ⇒ `0205`; `StatusSource = Manual`, **không** `ConfirmedAtUtc`; chèn `ShipmentEvent(ProviderEventId = "manual:{guid}", Status = Applied)` + outbox `ShipmentStatusChangedEto`; `xmin` lệch ⇒ `0205` (409). `Reason` bắt buộc (≤ 500), audit ABP.

### 5.6 `Shipment.ApplyProviderEvent` (Domain, thứ tự kiểm SRS §3.2)

```csharp
public ProviderEventDecision ApplyProviderEvent(
    ShipmentStatus target, ShipmentStatusSource source,     // Webhook | Reconciliation | Pull; Manual/Command ⇒ ArgumentException
    string? providerStatusCode, DateTime? providerOccurredAtUtc, DateTime receivedAtUtc,
    bool hasCarrierReason, DateTime nowUtc);
// ProviderEventDecision { Kind: Applied | IgnoredStale | PendingConfirmation; FromStatus; ToStatus; SkippedSteps }
```

#14 cũ hơn (`providerOccurredAtUtc ?? receivedAtUtc` < `LastProviderEventAtUtc`) ⇒ `IgnoredStale` → #11–#13 hấp thụ ⇒ NÉM `0205` → cạnh trực tiếp/#16 theo `ShipmentDeliveryStateMachine` (bảng đến-được **sinh** từ danh sách cạnh; "tiến" = đến được, **cấm** so số enum) → `T ∈ {Delivered, Returned}` mà `source ≠ Reconciliation` ⇒ `PendingConfirmStatus = T`, `Status` giữ (`PendingConfirmation`); `Reconciliation` ⇒ `Status = T`, `StatusSource = Reconciliation`, `ConfirmedAtUtc = nowUtc`, `PendingConfirmStatus = null` (thoả `CK_ShpShipments_BR004`); `T = DeliveryFailed` thiếu `hasCarrierReason` ⇒ `0205`; đích không đến được ⇒ `0205`. Áp được ⇒ `LastProviderEventAtUtc = max(...)`, `ProviderStatusCode`. Chỉ áp cho `Status ∈ {Created…Returning}`; `Draft`/`Submitting`/`SubmitFailed` ⇒ `0205`. `ShipmentStateMachine` của `SHP-001` **không** đổi.

---

## 6. Worker — cờ `ShippingHub:Workers:Enabled` (`D-534`)

- `ShippingHubWorkersOptions { const string Section = "ShippingHub:Workers"; bool Enabled }` (mặc định C# `false`) ở `ShippingHub.Application`; `Configure<ShippingHubWorkersOptions>(context.Services.GetConfiguration().GetSection(Section))` trong `ShippingHubApplicationModule.ConfigureServices` (khuôn `LoyaltyApplicationModule.cs:35`).
- **Chỗ sửa:** `ShippingHubApplicationModule.OnApplicationInitializationAsync` (`ShippingHubApplicationModule.cs:52-55`, nay đăng ký `ShipmentSubmitRetryWorker` vô điều kiện) ⇒ đọc `IOptions<ShippingHubWorkersOptions>`: `false` ⇒ **một** log `Warning` ("worker ShippingHub TẮT (`ShippingHub:Workers:Enabled = false`) — không thử lại tạo vận đơn, không đối soát, không nhặt lại sự kiện") rồi `return` (khuôn `LoyaltyApplicationModule.cs:42-53` + log kiểu `Notification`); `true` ⇒ `AddBackgroundWorkerAsync<ShipmentSubmitRetryWorker>()`, `<ShipmentReconcileWorker>()`, `<ShipmentEventRetryWorker>()` trong **cùng** nhánh. Một cờ cho mọi worker, cấp process; không thay Setting/cờ hãng.
- Worker mới: vỏ giờ khuôn `ShipmentSubmitRetryWorker` (`RunOnStart = true`, chu kỳ đọc Setting mỗi nhịp).
- `src/eCommerce.HttpApi.Host/appsettings.Development.json`: thêm `"Workers": { "Enabled": true }` trong khối `ShippingHub` (`:16`); `appsettings.json` **không** khai. Production/Staging `false` tới khi đủ điều kiện `D-534` (4) (gồm `D-xx` R6).
- Test (TC-43, `qa`): 3 ca khuôn `BR023_Workers_*` (`LoyaltyWorkersTests.cs:739`, `:786`, `:794`) + sửa ca `ShippingHubLat2hTests.cs:793-794` đặt cờ `true` tường minh + negative control (bỏ nhánh `if` ⇒ ca "tắt ⇒ 0 worker" đỏ).

---

## 7. Chia việc (đề xuất cho ORCH cắt `W21-2…W21-5`)

| Lát | Nội dung | Migration | Ca test bắt buộc | Ước dòng (trừ migration) |
|---|---|---|---|---|
| `W21-2a` | `Domain.Shared` (2 enum, mã `0201`–`0210` + nới test dải `D-512` ⑥, hằng tên index/CHECK/trigger, Setting mới) + `Domain` (`ShipmentDeliveryStateMachine`, `Shipment.ApplyProviderEvent`/`ConfirmFromReconciliation`/`ClearPendingConfirm`/`OverrideStatus`, 3 entity, masker, `ShipmentEventKeys`, khoá mới) | không | TC-09, 10, 11, 28, 34, 35, 36 (bảng mọi cặp), 08, 07 (masker), enum số đích danh | ~550 |
| `W21-2b` | Cấu hình EF 3 bảng + 3 `DbSet` + **migration** + trigger SQL thô; `PostgreSqlSchemaTests` 135 → 139 + tên đích danh | **có** (một chủ) | TC-06, TC-29 (ca mới nếu thiếu), TC-41, NND đích danh, `DbSetRegistrationTests` | ~350 |
| `W21-2c` | Cổng verifier + factory + lớp cơ sở (kích thước/IP/token) + tenant resolver + `ShipmentWebhookReceiver` (B1) + `ShipmentEventProcessor` (B2) + `CarrierStatusMapper` + `ShipmentDiscrepancyWriter` + 4 ETO + `ShipmentEtoFactory` + 7 metric (`shared/` + `XC-005` §5.1) | không | TC-01, 02, 03, 04, 12, 13–18, 19, 22, 25, 26, 31, 42 (phần B2), test kiến trúc §2.3, test ETO marker + ánh xạ trường→cột | ~600 |
| `W21-2d` | `IShippingCarrierStatusReader` + `TryGetStatusReader` + `ShipmentReconciler` + 2 job + 2 worker + `ShippingHubWorkersOptions` + sửa `OnApplicationInitializationAsync` + `appsettings.Development.json` | không | TC-05, 20, 21, 27, 30, 33, 38, 39, 40, 42 (phần job), 43 | ~600 |
| `W21-2e` | 8 method app service + action `ShipmentController` (+ `[UnitOfWork(isTransactional: false)]` ở reconcile) + 7 quyền + `TC02b` 8 → 15 + map HTTP `0205`/`0206`/`0208` + ma trận 200/401/403 + `pnpm spec:snapshot`/`gen:api` | không | TC-23, 24, 28 (đường HTTP), đồng bộ UoW controller↔app service, ma trận quyền | ~550 |
| `W21-3` (fe) | Theo `SHP-002-AQ5` (khuyến nghị: tối thiểu `schema.d.ts` + nhãn `StatusSource`/"chờ xác nhận" + timeline sự kiện chỉ đọc trên panel vận đơn hiện có; màn lệch/ánh xạ để `WEB-001`) | không | `pnpm lint/typecheck/test/build`; `gen:api` không đổi `schema.d.ts` sau commit | ~300 |
| `W21-4` (qa/rev) | Integration PostgreSQL TC-02/03/06/12/21/22/29/33/38/40/41/42; negative control trigger + cờ worker + bắt theo tên index; `rev` | không | toàn bộ 43 TC (TC-32/TC-37 chờ consumer Sales — đánh dấu) | — |
| `W21-5` (ops) | runbook deploy WP-21 (tệp mới cạnh `docs/ops/SHP-001-deploy.md`) + sửa `SHP-001-deploy.md` §2/§4 theo `D-534`, trích `D-535`; cờ Production `false`; `pg_dump` + DbMigrator; checklist P10/P4/R6 | không | `-DayDu` (G6 trên Linux CI) | — |

Điểm xanh: cuối mỗi lát `dotnet build --no-incremental` 0 warning mới + `dotnet test` số ca tăng; `W21-2b` thêm DbMigrator + kiểm DB thật. Thứ tự: `2a → 2b → 2c → 2d → 2e → 3 → 4 → 5`; `2c`/`2d` cần bảng (`2b`); `2e` cần `2c`/`2d`.

---

## 8. Rủi ro & điểm chặn

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| P10 | Mở endpoint ẩn danh không có người duyệt | 0 controller, 0 interface webhook ở Contracts, test kiến trúc §2.3; `AllowlistCongKhaiTests` đỏ nếu thêm (chặn **merge `main`/release**, không chặn code) |
| P4 | Ghi nhận doanh thu dựa `Delivered` | `ShipmentDeliveredEto` chỉ khi `Reconciliation` + CHECK BR-004; consumer kế toán ngoài WP; chặn release tới khi kế toán trưởng ký |
| M5 | Gọi API hãng production | 0 reader/verifier thật; reader giả lập trong test |
| R6 | Một cờ bật luôn job thử lại `SHP-001` | Production `false`; go-live `SHP-002` gắn `D-xx` R6 (`D-534` (4)(6)) |
| R7 | Q1/Q2 chưa có ⇒ không có verifier/reader thật | chặn **release**; cổng + giả lập đủ để code/test |
| R8 | Không có API tra trạng thái (giả định §15.3 #5) ⇒ D1 sụp | hôm nay vận đơn GHN dừng ở `PendingConfirmation`; phương án (a)/(b)/(c) SRS §15.3 #5 cần người khi Q1 trả lời |
| `D-511` | Vị từ `Generation` mới chờ người | WP-21 không đụng `ShipmentAttempts` |
| R9 | Webhook ghi vận đơn `Created` trong lúc huỷ (ràng buộc `SHP-001-arch` §5.2 / `shp-001` §8.2 #6) | `SHP-002-AQ1` |

---

## 9. SRS-delta và câu hỏi

### 9.1 SRS-delta (BA sửa — arch **không** sửa SRS)

| # | Mục SRS | Sửa |
|---|---|---|
| S1 | §0.1 D7, §8.2 #5/#6 | Theo kết quả `SHP-002-AQ1`: B2 + đối soát lấy khoá `shipment-create` (SkipIfBusy, đọc lại trong khoá) khi vận đơn `Created`; bận ⇒ giữ `Received`/nhịp sau |
| S2 | §6.1 `IShipmentRepository.TryApplyTransitionAsync` | Không cần: đổi trạng thái qua entity + `xmin` (khuôn `ShipmentSubmitPipeline.cs:75-90`); `xmin` lệch ⇒ `0205` — tương đương `UPDATE … WHERE Status = @expected` + `RowVersion` |
| S3 | §6.1 bảng "Interface (webhook)" | `IShipmentWebhookVerifier` + factory ở `ShippingHub.Domain`; receiver/processor ở `Application`, **không** ở Contracts tới khi P10 (§2.3) |
| S4 | §4.1 sơ đồ ("không tìm thấy ⇒ Unmatched") vs A4 | Theo A4: giữ `Received`, không tăng `AttemptCount`; `Unmatched` khi quá `UnmatchedEventWarnMinutes` (job) |
| S5 | §6.3 khối cấu hình | Ngưỡng ⇒ ABP Setting `ShippingHub.*` (tên ở §3.5); `TimeoutSeconds`/`MaxRetries` theo hãng ⇒ dùng Setting `CallTimeoutSeconds`/`MaxRetries` đã có; `StatusApiBaseUrl` ⇒ `BaseUrl` + `StatusPath`; `HashToken`/`HasSignature` dưới `Providers:{code}:Webhook`; `IpAllowlist` = Setting `ShippingHub.WebhookIpAllowlist.{code}` |
| S6 | §7.1 `ShipmentReturnedEto` | "như trên" = trường `ShipmentStatusChangedEto` + `ReturnedAtUtc` (không COD); `DeliveredAtUtc`/`ReturnedAtUtc` = `ConfirmedAtUtc`; `FromStatus` không có cột (AQ2) |
| S7 | §5.2 `ShpDiscrepancies.Kind = UnmatchedEvent` | Mâu thuẫn `ShipmentId` NOT NULL — theo `SHP-002-AQ4` |
| S8 | §12 "Payload sai định dạng … giữ `RawPayloadMasked`" | Không có dòng (Post-Condition §1); log `Warning` chỉ kèm độ dài + hash, không payload |
| S9 | §6.1, §7.3 | Thêm cổng tuỳ chọn `IShippingCarrierStatusReader` + `CarrierShipmentStatusResult` + `TryGetStatusReader` (§3.4); `IShipmentStatusReconciler` = class nội bộ `ShipmentReconciler` |
| S10 | §7.3 khoá job đối soát; `TriggerReconcileAsync` | value guard = `{tenant|host}:{runId}`; `RunId` đường tay = `"man:" + yyyyMMddHHmm` (≤ 40) |
| S11 | §5.2 `EffectiveFrom`/`EffectiveTo` | So với ngày UTC của thời điểm sự kiện; đọc dòng dùng chung (`TenantId NULL`) bằng `ICurrentTenant.Change(null)`, tenant ưu tiên |
| S12 | §7.1 ghi chú cơ chế | Khuôn as-built `onUnitOfWorkComplete: true, useOutbox: true` (`ShipmentSubmitPipeline.cs:185`) thay `onUnitOfWorkComplete: false` |
| S13 | §5.2 `ShpShipmentEvents` | Không có `ShipmentId`/`ClientOrderCode` ⇒ `GetEventsAsync` lọc theo `(ProviderCode, ProviderTrackingCode)` của vận đơn; webhook không kèm mã hãng (§5.2 `ClientOrderCode` "tra theo cột này") chưa có đường — ghi giới hạn hoặc thêm cột |

### 9.2 Câu hỏi mở (ORCH gửi decider)

| Mã | Câu | Phương án | Khuyến nghị |
|---|---|---|---|
| `SHP-002-AQ1` | Webhook/đối soát ghi `Shipment` `Created` có lấy khoá `shipment-create` không (`shp-001` §8.2 #6 vs `shp-002` D7)? | (a) có, `TryAcquire` chờ 0 khi `Status = Created`, bận ⇒ giữ `Received`/nhịp sau · (b) không khoá, chấp nhận nhánh lệch `D-532` #3 (`xmin` + log) | (a) — B2 chạy sau ACK nên không trái lý do D7 (timeout HTTP); thu hẹp cửa sổ "hãng đã huỷ, DB ghi thất bại"; thứ tự khoá cố định không vòng |
| `SHP-002-AQ2` | Phân loại 4 ETO mới (E1) | (a) `INotificationEvent` (tiền lệ `D-515` (2)) + test ánh xạ trường→cột, `FromStatus` ngoại lệ có tên · (b) mang dữ liệu + `IEventCoverageProbe` fail-closed · (c) (a) + cột `FromStatus` ở `ShpShipmentEvents` (cột xử lý thứ 6 — đổi BR-005) | (a) — (b) chặn mọi chuyển trạng thái vì 0 consumer ở WP-21; consumer phải có đường bắt kịp |
| `SHP-002-AQ3` | Tenant host (`TenantId = NULL`) trên URL `{tenantCode}` | (a) mã dành riêng `host` ⇒ `NULL` · (b) không nhận host · (c) bảng ánh xạ trong options | (a) — khớp quy ước `host` của `ShippingHubLockKeys`; `tenantCode` không phải secret (giả định §15.3 #6) |
| `SHP-002-AQ4` | `Discrepancy.Kind = UnmatchedEvent` khi `ShipmentId` NOT NULL | (a) v1 không ghi `Discrepancy` cho sự kiện không khớp (chỉ `Unmatched` + log + metric), `5` giữ chỗ · (b) `ShipmentId` nullable | (a) — (b) làm hai unique NND gộp mọi sự kiện không khớp vào một dòng |
| `SHP-002-AQ5` | `W21-3` FE có việc gì? (SRS §10: "Không có UI riêng — `WEB-001`", nhưng phải hiển thị `StatusSource`) | (a) tối thiểu: `schema.d.ts` + nhãn nguồn/"chờ xác nhận" + timeline chỉ đọc trên panel hiện có · (b) hàng done kèm lý do · (c) đủ màn lệch/ánh xạ | (a) |

---

## 10. Tự kiểm

- Mọi bảng ghi module chủ `ShippingHub`; mọi hợp đồng mới có bên gọi: 8 method → FE/`ShipmentController`; verifier → receiver; reader → `ShipmentReconciler`; receiver/processor → test + job nhặt lại; ETO → outbox (0 consumer trong WP — nợ có chủ).
- Mỗi thay đổi schema có kế hoạch + đường lùi (§4.1); `ShpShipments` 0 đổi.
- Tên index/CHECK/trigger ≤ 63 ký tự (đếm ở §4).
- Chỗ **chưa đối chiếu**: test dải mã `D-512` ⑥; `eCommerceMetricTags.Allowed` có `kind`/`from`/`to`; tập mẫu `PaymentTransaction.MaskSensitiveData`; ABP entity history cho audit ánh xạ; `ITenantStore` trong `ShippingHub.Application`.
- 0 sơ đồ Mermaid trong tệp này.

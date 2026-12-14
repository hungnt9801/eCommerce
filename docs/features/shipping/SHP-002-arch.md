# `SHP-002` — Kiến trúc phần code (WP-21 / `W21-1`)

> Vai **ARCH**, phiên **N247**, chuỗi `gd3-2`, hàng `W21-1` (bước F2), nhánh `feat/gd3-wp21-webhook-van-don`. **Vòng 7 (hiện hành, phiên N255)** — gắn SRS **v0.4.16** (S1–S25 đã áp). Vòng 6 (N254) gắn SRS v0.4.14 (lịch sử). Vòng 3 gắn SRS v0.4.7 (S1–S24 đã áp — lịch sử). Vòng 2 đã đồng bộ `D-536` (AQ1–AQ4) + `D-537` (AQ5) và SRS **v0.4.5** (S1–S13 đã áp, TC-44…TC-53); §9.2 không còn câu mở.
> **Vòng 3 (phiên N247, `W21-1` F2 — sửa theo [`SHP-002-arch-docreview.md`](../../reviews/SHP-002-arch-docreview.md) vòng 1: 0 P1 · 5 P2 · 11 P3)** — áp `D-538`…`D-541`: map HTTP đủ 10 mã `02xx` + TC70 `13 → 23` + ca dải mã mới ở `W21-2a` (§3.5, §7 — `D-539`); đường tay `TriggerReconcileAsync` có guard riêng + lớp hai `23505`, hợp đồng `ReconcileResultDto` + enum `ShipmentReconcileOutcome` (§3.1, §3.5, §5.3 — `D-540`); sửa tay sang `Cancelled` ⇒ `0206`, `Rejected` + `0210` giữ, hai trigger một hàm, `ShipmentEvent : Entity<Guid>, IMultiTenant` (§2.2, §4, §5.2, §5.5 — `D-541`); đường bắt kịp mọi consumer (§1.3, §3.3 — `D-538`); bảng TC theo lát làm lại + bảng phủ 53 TC (§7); tenant của `ProcessAsync` (§2.3, §5.2); SRS-delta S14–S24 (§9.1). Kèm sửa `SHP-001-arch.md` vòng 10 (#15/#16).
> **Vòng 4 (phiên N252, `W21-2`, chỉ chữ + một lựa chọn uỷ quyền):** (i) đồng bộ as-built `W21-2c2` đã có test khoá (nợ N251 #1a/#1c/#1d/#1e, #2 — bảng thay thế A, A', C, I, D, D', E, F, §5.6 của `ba`, đã áp ở N252) ở §3.3, §5.2, §5.6, khớp SRS `shp-002` **v0.4.9**; (ii) `D-545`: ETO `ActualCurrency` + 3 CHECK `ShpDiscrepancies` ✅ lát `W21-2d0` (commit `8bbc6b71`, migration `20261214091433_Added_ShippingHub_DiscrepancyChecks`) (§3.3, §4, §4.2, §7), Q12 giữ as-built có điều kiện (§5.2 bước 6); (iii) `D-542` (4)(b) #18: arch **chọn** outcome `NotEligible = 6` cho đường tay khi vận đơn chưa có mã hãng / đã hấp thụ (§3.1, §5.3) ⇒ SRS-delta **S25** (§9.1). Bản gắn tạm duyệt `D-542` không đổi; hunk (iii) đổi hành vi ⇒ DOCREV kiểm nhanh trước `W21-2e` (`D-542` (4)(e)).
> **Vòng 5 (phiên N253, `W21-2`, chỉ chữ as-built — 0 thiết kế mới):** đồng bộ lát `W21-2d` ✅ (commit `938239a0`, unit 4879 → 4935, integration 285 → 330, NC-43…54) theo 8 điểm bàn giao của `ba` + `D-546` (1)–(6), khớp SRS `shp-002` **v0.4.12**: `CarrierShipmentStatusResult.Reason` (§3.4); bảng outcome — `0205 MissingCarrierReason`, điều kiện `WebhookOnly`, chạm trần `StuckInTransit`, job ghi `StuckInTransit` khi quá hạn, metric `webhook_missing` (§5.3); `Unmatched` do job + trần 200 dòng (§5.4); `GetConfigurationOrNull()` + thứ tự 3 worker (§6); §7 hàng `W21-2d` ✅. S25/bước 1b giữ nguyên (việc `W21-2e`).
> **Vòng 6 (phiên N254, `W21-2`, chỉ chữ — 0 đổi thiết kế):** sửa theo [`SHP-002-docreview.md`](../../reviews/SHP-002-docreview.md) vòng 6 (#33, #35–#38, #41) + `D-547` (`SHP-002-Q14`, giữ as-built), khớp SRS `shp-002` **v0.4.14**: §5.3 hàng `NotEligible` nêu hai đường `NotEligible` muộn chung job + tay (`ShipmentReconciler.cs:116-123`, `:314-324` — chỉ nhánh gọi hãng **thành công**), thứ tự ưu tiên "`NotEligible` đứng đầu" chỉ áp bước 1b; hàng `CarrierFailed` thêm ngoại lệ hấp thụ giữa chừng (`D-547`); bước 1b trỏ hàm as-built `ShipmentDeliveryStateMachine.IsReconcileEligible` / `Shipment.CoTheDoiSoat()`; §7 `W21-2e`: tín hiệu đỏ của negative control bỏ 1b = bản ghi guard, thêm ca `Q14_CarrierFailed_HapThuGiuaChung_…` + negative control; §9.1 S25 đã áp.
> **Vòng 7 (phiên N255, `W21-2`, chỉ chữ — 0 đổi thiết kế):** docreview vòng 7 #46, #48–#50 ([`SHP-002-docreview.md`](../../reviews/SHP-002-docreview.md) mục "Vòng 7"), khớp SRS `shp-002` **v0.4.16**: mốc dòng theo HEAD sau `d6b6d55a` (#46 — `ShipmentReconciler.cs`, `ShipmentEnums.cs`, kèm `ShipmentReconcileJob.cs`/`CarrierShipmentStatusResult.cs` lệch +1 dòng); §7 `W21-2e` trỏ tệp ca Q14 as-built (#48); nhãn ⬜ → ✅ cho bước 1b đường tay `d6b6d55a` + ca `TC53_fg_…` + NC-55 (#49); §3.5 "Khoá" thêm `DiscrepancyResolve` (`D-548` (5)) (#50). 0 hợp đồng/schema/khoá mới do arch thiết kế.
> Tài liệu này **chỉ thiết kế** phần code của [`shp-002-webhook-trang-thai-van-don.md`](./shp-002-webhook-trang-thai-van-don.md) (sau đây gọi **SRS**, bản **v0.4.16**; tạm duyệt gắn bản `D-533`).
> **Không** code, **không** sinh migration, **không** sửa SRS. Chỗ thiết kế buộc lệch SRS ⇒ §9.1 (SRS-delta, `ba` sửa).
> Docreview SRS: [`SHP-002-docreview.md`](../../reviews/SHP-002-docreview.md) (vòng G1: `DOC-OK`, 0 P1 · 0 P2 · 11 P3; **vòng 6** (N254, SRS v0.4.12 + arch vòng 5): `DOC-OK`, 0 P1 · 1 P2 · 9 P3 — phần arch #33, #35–#38, #41 sửa ở vòng 6; **vòng 7** (N255, SRS v0.4.15 + arch vòng 6): `DOC-OK`, 0 P1 · 1 P2 · 7 P3 — phần arch #46, #48–#50 sửa ở vòng 7 này). Khuôn tài liệu: [`SHP-001-arch.md`](./SHP-001-arch.md).
> Quyết định áp dụng: `D-17`, `D-109`, `D-114` (P4, P8, P10, R0, R2), `D-119`, `D-424`, `D-503`, `D-511`, `D-512`, `D-515`, `D-516`, `D-517`, `D-518`, `D-525`, `D-532`, **`D-533`, `D-534`, `D-535`, `D-536`, `D-537`, `D-538`, `D-539`, `D-540`, `D-541`**, vòng 4: `D-542` (4)(b), `D-543`, `D-544`, `D-545`; vòng 5: `D-546`; vòng 6: `D-547`; vòng 7: `D-548` ([decisions](../../nhanh/decisions.md)).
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
| Map HTTP mã Shipping | khối `0101`–`0113` ở Host (13 dòng `options.Map`) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:540-552` |
| Test map HTTP Host | `TC70_HostMap_…`: `Assert.Equal(13, hangSo.Count)` `:229`, từ điển `mong` `:231-246`, so khoá `:247`, "mọi hằng được map + đúng HTTP" `:249-253` | `test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs:222-256` |
| Test dải mã `D-512` ⑥ | **chưa từng dựng** (graph `ShipmentFailureMapper IsModuleErrorCode` + grep `0199` trong `test/` = 0 tệp nguồn — `D-539` (4)); `IsModuleErrorCode` dựng tập mã bằng reflection mọi `const string` ⇒ thêm `02xx` không làm đỏ `Q1_IsModuleErrorCode_…` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentFailureMapper.cs:27-31` |
| Huỷ `SHP-001` (as-built `D-532` #3) | khoá `ShipmentCreate` `:328-333`, đọc lại `:335-341`, `CoTheHuy()` trước lời gọi hãng `:345-360`, nhánh lệch `:400-410` | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:307-435` |
| Khuôn job liệt kê tenant | `LietKeTenantAsync` (`IDataFilter.Disable<IMultiTenant>`) `:158-171`; mỗi tenant `using (_tenant.Change(tenantId))` `:132-136` | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitRetryJob.cs:121-171` |
| Cấu hình Development | `ShippingHub:Providers:ghn:AllowSimulation = true`; **chưa** có `Workers` | `src/eCommerce.HttpApi.Host/appsettings.Development.json:15-22` |
| Allowlist ẩn danh | danh sách tên controller | `test/eCommerce.Tests/Authorization/AllowlistCongKhaiTests.cs:42` |
| Test cờ Loyalty (khuôn TC-43) | `BR023_Workers_*` `:739`, `:786`, `:794`; ca worker ShippingHub `:793-794` | `test/eCommerce.Tests/Loyalty/LoyaltyWorkersTests.cs:739`, `:786`, `:794`; `test/eCommerce.Tests/ShippingHub/ShippingHubLat2hTests.cs:793-794` |

### 1.2 WP-21 phải làm (IN)

1. Domain: máy trạng thái **giao vận** (đồ thị §3.1 SRS, một nguồn cạnh + bảng đến-được sinh tự động, lỗi `0205`) và `Shipment.ApplyProviderEvent` / `ConfirmFromReconciliation` / `ClearPendingConfirm` / `OverrideStatus`; 3 entity mới `ShipmentEvent`, `CarrierStatusMapping`, `ShipmentDiscrepancy`; 2 enum lưu DB mới (+ 1 enum chỉ hợp đồng `ShipmentReconcileOutcome` — `D-540`, lát `W21-2d`); mã `0201`–`0210` + map HTTP cả 10 ở Host (`D-539`).
2. **Một** migration EF `Added_ShippingHub_ShipmentEventsAndDiscrepancies` (3 bảng, 4 unique NND, 1 hàm + 2 trigger append-only SQL thô — `D-541`) — §4.
3. Tầng xác thực + ghi vết + xử lý webhook (**không** nối endpoint công khai — §2.2): cổng `IShipmentWebhookVerifier` + factory, `ShipmentWebhookReceiver` (B1), `ShipmentEventProcessor` (B2).
4. Đối soát chủ động + nhặt lại sự kiện: cổng adapter tuỳ chọn đọc trạng thái hãng (§3.4), 2 job + 2 worker sau cờ `ShippingHub:Workers:Enabled` (`D-534`).
5. **8** method `IShipmentAppService` phần `SHP-002` (7 quyền mới — `GetEventsAsync` dùng `Shipments.View` có sẵn) + action trên `ShipmentController` (`/api/v1/shipping/**`, `[Authorize]`), 4 ETO, 7 metric.

### 1.3 Ngoài phạm vi (OUT)

- **Controller webhook `[AllowAnonymous]`** (`POST /api/shipping/webhooks/{providerCode}/{tenantCode}`) — vùng cấm P10, chờ người (`D-533` (3), `D-424`, SRS §15.1 Q10). WP-21 **không** thêm tên nào vào `AllowlistCongKhaiTests`.
- Consumer ETO ở Sales (`SAL-003`), `ACC-001` + `REP-001`, `EINV-001`, `REC-003`, `NOT-001` — 0 bên nhận trong WP-21 ⇒ 0 đổi code (`D-538` (5)). Đường bắt kịp cho **mọi** consumer ra quyết định tiền/chứng từ/trạng thái = nợ có chủ theo `D-538` (3): `SAL-003` (cổng đọc ShippingHub), `ACC-001` + `REP-001` (đối chiếu/rebuild read-model đọc `Delivered` + `ConfirmedAtUtc`), `EINV-001` (gián tiếp qua trạng thái đơn Sales hoặc đọc lại trong job 20:00), `REC-003` (consumer kéo); mỗi consumer một chủ `ba`, thiếu đường bắt kịp ⇒ `docrev` chấm P1 + hỏi lại DEC trước khi code consumer (`D-538` (4)). Chi tiết: SRS §7.1 "Đường bắt kịp — mọi consumer (`D-538`)" + §15.1 Q11. `NOT-001` chỉ thông báo ⇒ không cần.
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
| `Domain.Shared` | enum `ShipmentEventStatus` (`Received 0`, `Applied 1`, `Duplicate 2` giữ chỗ, `IgnoredStale 3`, `Rejected 4`, `Unmatched 5`, `PendingConfirmation 6`); enum `ShipmentDiscrepancyKind` (`StatusMismatch 0`…`UnmatchedEvent 5` — **giữ chỗ, v1 không ghi**, `D-536` AQ4); hằng công khai `"host"` **một** chỗ, dùng chung cho `ShippingHubLockKeys` và `IWebhookTenantResolver` (`D-536` AQ3; `be` chọn tên); 10 hằng `0201`–`0210` trong **cùng** `ShippingHubErrorCodes`; hằng tên index/CHECK/**2 trigger** trong `ShippingHubConsts` (§4); khoá Setting mới trong `ShippingHubSettingNames`; ⬜ enum **chỉ hợp đồng** `ShipmentReconcileOutcome` (`Shipments/ShipmentEnums.cs`, §3.1 — `D-540`, lát `W21-2d`) | enum ở đây vì cả entity lẫn DTO/ETO dùng (`D-515` (3)) |
| `Domain` | `ShipmentDeliveryStateMachine` (static, danh sách cạnh §3.1 + bảng đến-được sinh từ danh sách, NÉM `0205`); method mới trên `Shipment`; entity **`ShipmentEvent : Entity<Guid>, IMultiTenant`** (khuôn `Shipment`, `Shipment.cs:18`; **không** `AggregateRoot`/`ConcurrencyStamp`/`ExtraProperties`/giao diện audit ABP — ABP đổi các cột đó ở mọi `UPDATE` ⇒ trigger danh sách trắng 5 cột từ chối mọi `DanhDau` (docrev D4 đo `23001`); `RowVersion` = `xmin` (cột hệ thống, ngoài `to_jsonb(NEW)`); `D-541` #12; append-only, chỉ method đổi 5 cột xử lý; `IRepository<ShipmentEvent, Guid>` mặc định phủ entity không phải aggregate như `IRepository<Shipment, Guid>` đang tiêm ở `ShipmentAppService.cs:44`), `CarrierStatusMapping`, `ShipmentDiscrepancy`; cổng `IShipmentWebhookVerifier` + `IShipmentWebhookVerifierFactory` + record `WebhookVerificationContext`/`WebhookVerificationResult`/`ProviderShipmentEvent`; cổng tuỳ chọn `IShippingCarrierStatusReader` + `CarrierShipmentStatusResult`; hàm thuần `ShipmentWebhookPayloadMasker` (BR-006), `ShipmentEventKeys` (ProviderEventId/RunId); khoá mới trong `ShippingHubLockKeys` | cổng hãng ở Domain như `IShippingCarrierProvider` (`SHP-001-arch` §2) — Contracts **không** lộ cổng hãng (B3) |
| `Application` | `ShipmentWebhookReceiver` (B1, public, **không** `IApplicationService`, **không** route); `ShipmentEventProcessor` (B2); `CarrierStatusMapper`; `ShipmentDiscrepancyWriter`; `ShipmentReconciler` (dùng chung job + `TriggerReconcileAsync`); `ShipmentReconcileJob` + `ShipmentReconcileWorker`; `ShipmentEventRetryJob` + `ShipmentEventRetryWorker`; `ShippingHubWorkersOptions`; `ShipmentEtoFactory` thêm 4 hàm dựng; `ShipmentAppService` (partial) thêm **8** method | |
| `Application.Contracts` | 4 ETO (§3.3); DTO `ShipmentEventDto`, `GetShipmentEventsInput`, `ReconcileResultDto` (§3.1, `D-540`), `OverrideShipmentStatusDto`, `DiscrepancyDto`, `GetDiscrepanciesInput`, `ResolveDiscrepancyDto`, `CarrierStatusMappingDto`, `GetStatusMappingsInput`, `UpsertStatusMappingDto`; **8** method trên `IShipmentAppService` | **không** có interface webhook ở Contracts (§2.3) |
| `EntityFrameworkCore` | cấu hình 3 bảng + migration (§4) | |
| `src/` (thay đổi chéo, app → module) | `ShipmentController` thêm action; `eCommerceConsts.Permissions.Shipping` +7; provider +7; `eCommerceDbContext` +3 `DbSet`; map HTTP **10 mã `0201`–`0210`** ở `eCommerceHttpApiHostModule.cs` cạnh `:540-552` (lát `W21-2a`, `D-539` — §3.5); `appsettings.Development.json` `ShippingHub:Workers:Enabled = true` | |
| `shared/` | 7 tên metric + `All` + instrument + bảng ký hiệu | |

### 2.3 "Làm tầng xử lý nhưng KHÔNG nối endpoint công khai" (giữ P10)

- `ShipmentWebhookReceiver.ReceiveAsync(WebhookInbound, ct)` và `ShipmentEventProcessor.ProcessAsync(Guid eventId, ct)` là **class public trong `ShippingHub.Application`**, đăng ký DI transient; **không** cài `IApplicationService`, **không** `[RemoteService]` ⇒ ConventionalControllers **không** sinh route (chỉ sinh cho `IApplicationService`).
- **0** interface webhook ở `Application.Contracts` ⇒ `src/eCommerce.HttpApi` không thấy kiểu nào để dựng controller ẩn danh. Khi người duyệt P10: WP sau thêm `IShipmentWebhookReceiver` vào Contracts (additive) + controller + dòng allowlist + rate limit.
- Bên gọi trong WP-21: (1) test unit/integration gọi thẳng receiver/processor (`D-533` (3) "đường nhận webhook chỉ kiểm qua test gọi thẳng app service/handler"); (2) `ShipmentEventRetryJob` gọi `ProcessAsync`.
- **Tenant của `ProcessAsync` (docrev #13):** chữ ký giữ `ProcessAsync(Guid eventId, CancellationToken ct)`; **tiền điều kiện** = bên gọi đang ở `CurrentTenant` của dòng sự kiện (`TenantId` resolver đã ghi ở B1). Bên gọi: job nhặt lại liệt kê tenant có dòng `Received` (khuôn `ShipmentSubmitRetryJob.cs:158-171` — `IDataFilter.Disable<IMultiTenant>` **chỉ** để liệt kê `TenantId`) rồi `using (CurrentTenant.Change(tenantId))` cho từng tenant (khuôn `:132-136`); controller tương lai chạy B2 inline trong **cùng** `using` của B1 (§5.1 bước 2); test gọi `ProcessAsync` trong `using (CurrentTenant.Change(t))`. Không thấy dòng dưới bộ lọc tenant ⇒ **NÉM** `EntityNotFoundException` (dòng append-only không thể biến mất ⇒ chỉ còn lỗi gọi sai tenant/sai id — fail-closed, không im lặng); 0 `IgnoreQueryFilters()` (B5).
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

### 3.1 `IShipmentAppService` — 8 method thêm, 7 quyền mới (additive, bên gọi: FE Web Admin qua `ShipmentController`)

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

(SRS liệt kê 10 dòng gồm `GetAsync`/`GetListAsync` ⇒ **8 method mới**, **7 quyền mới** — `GetEventsAsync` dùng `Shipments.View` có sẵn.)

- `TriggerReconcileAsync` gọi đối soát hãng ⇒ **`[UnitOfWork(isTransactional: false)]` ở cả action controller và app service** (cùng lý do `D-503` Q3, `SHP-001-arch` §3.1); test đồng bộ thuộc tính UoW controller ↔ app service đã có — mở rộng cho action mới. Trình tự + chống trùng đường tay: §5.3 "Đường tay" (`D-540`).
- **`ReconcileResultDto` + `ShipmentReconcileOutcome` (✅ `D-540` (B), DTO/enum **mới** của WP-21, lát `W21-2d` — commit `938239a0`; giá trị `NotEligible = 6` có ở `ShipmentEnums.cs:83`, hành vi bước 1b đường tay = `W21-2e` ✅ `d6b6d55a`):**

```csharp
// ShippingHub.Application.Contracts — namespace eCommerce.ShippingHub.Shipments
public class ReconcileResultDto
{
    public Guid ShipmentId { get; set; }
    public ShipmentReconcileOutcome Outcome { get; set; }
    public ShipmentStatus Status { get; set; }                 // sau đối soát (Busy/NotSupported/CarrierFailed/NotEligible ⇒ trạng thái hiện có)
    public ShipmentStatus? PendingConfirmStatus { get; set; }
    public string? RunId { get; set; }                         // "man:yyyyMMddHHmm"; null khi Busy hoặc NotEligible
    public string? FailureCode { get; set; }                   // mã module đã che; CHỈ khi CarrierFailed
    public bool IsReplay { get; set; }                         // true = bản phát lại của guard hoặc nhánh trùng 23505 (§5.3)
}

// ShippingHub.Domain.Shared/Shipments/ShipmentEnums.cs (khuôn ShipmentAttemptResult — số đích danh, chỉ thêm ở cuối)
public enum ShipmentReconcileOutcome
{
    Applied = 0,          // đã đổi Status (gồm xác nhận Delivered/Returned từ chờ)
    Unchanged = 1,        // hãng cùng trạng thái / IgnoredStale / nhánh trùng 23505 UX_ShpShipmentEvents_…
    DiscrepancyFound = 2, // chèn lệch hoặc cập nhật LastSeenAtUtc; vừa đổi trạng thái vừa lệch ⇒ DiscrepancyFound thắng
    CarrierFailed = 3,    // gọi hãng không thành công (gồm hãng "không tìm thấy", gồm vận đơn hấp thụ giữa chừng — §5.3, D-547)
    NotSupported = 4,     // TryGetStatusReader(provider) == null
    Busy = 5,             // khoá shipment-create bận hoặc guard DangXuLy
    NotEligible = 6,      // S25 (D-542 (4)(b), arch chọn): chưa có mã hãng hoặc đã hấp thụ — bước 1b: TRƯỚC khoá/guard, 0 gọi hãng; NotEligible muộn (chung job + tay): hấp thụ giữa chừng, nhánh gọi hãng thành công có thể đã gọi hãng (§5.3, D-547)
}
```

  **Không** lưu DB (chỉ DTO/OpenAPI) nhưng vẫn giữ luật "chỉ thêm ở cuối, không đổi số" vì là hợp đồng `schema.d.ts`/FE. Bên gọi: FE (`WEB-001` — nút "Đối soát ngay", nợ `D-537`); hôm nay API đủ cho vận hành. Ca reflection số đích danh **0…6** (`qa`, lát `W21-2d`; `NotEligible = 6` thêm ở **cuối** theo S25 — §5.3, §9.1). Câu "trả outcome **đã có**" của `D-536` AQ1 (3) = `Busy` của enum này (`D-540` (B) — bổ sung, không đảo).
- `OverrideStatusAsync`: khoá `ShippingHubLockKeys.ShipmentOverride(tenantId, shipmentId)` chờ `LockWaitSeconds`, bận ⇒ `eCommerce:Lock:0001` (409); vận đơn `Created` ⇒ lấy **thêm** `ShipmentCreate` (§5.5, `D-536` AQ1 (4)); **không** guard idempotency (BR-002).
- `ShipmentEventDto` (`D-537` (1), SRS §6.1 v0.4.5): **bắt buộc** `Status`, `MappedStatus`, `ProviderStatusCode`, `ProviderOccurredAtUtc`, `ReceivedAtUtc`, `FailureCode` (được thêm `Id`, `ProcessedAtUtc`); **cấm** `RawPayloadMasked`, `SourceIp` (BR-006; TC-48 (b)). `ShipmentDto` **không** đổi (giữ `D-520` (ii)).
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
- Tenant từ `{tenantCode}` (`D-536` AQ3): `IWebhookTenantResolver` (**Application**) so không phân biệt hoa/thường — bằng hằng `host` (cùng hằng của `ShippingHubLockKeys`) ⇒ `TenantId = null` (không cần bản ghi tenant); khác ⇒ `ITenantStore` của ABP theo tên, không thấy/không hoạt động ⇒ `0207` (404, `unknown_tenant`). **Chống mơ hồ:** `ITenantStore` có tenant tên `host` ⇒ từ chối `0207` + log `Error` "tenantCode host mơ hồ", 0 dòng (fail-closed). Test TC-49.
- Thứ tự (BR-001): kích thước → hãng đã cấu hình → tenant → IP → token → **rồi mới** `ParseAsync` (`0203` khi thiếu `ProviderTrackingCode`/`ProviderStatusCode`). Từ chối ⇒ **0** dòng, log `Warning` (không payload), `shipping_webhook_rejected_total{provider,reason}`.

### 3.3 Sự kiện (ETO, `Application.Contracts`, namespace `eCommerce.ShippingHub.Events`)

| ETO | Trường (khớp SRS §7.1) | Nguồn cột |
|---|---|---|
| `ShipmentStatusChangedEto` | `TenantId`, `ShipmentId`, `OrderId`, `ChannelCode`, `ProviderCode`, `TrackingCode`, `FromStatus`, `ToStatus`, `StatusSource`, `ConfirmedAtUtc`, `OccurredAtUtc`, `CorrelationId` | `ShpShipments` (sau cập nhật) + `ShpShipmentEvents` (`ProviderOccurredAtUtc ?? ReceivedAtUtc`, `CorrelationId`); `FromStatus` = `Status` trước `ApplyProviderEvent` — **không** có cột, ngoại lệ có tên duy nhất (`D-536` AQ2; consumer **cấm** dùng để quyết chuyển trạng thái) |
| `ShipmentDeliveredEto` | như trên + `CodAmount`, `CodCurrency`, `DeliveredAtUtc` (= `ConfirmedAtUtc`) | `ShpShipments` |
| `ShipmentReturnedEto` | như `ShipmentStatusChangedEto` + `ReturnedAtUtc` (= `ConfirmedAtUtc`); **không** COD (SRS-delta S6) | `ShpShipments` |
| `ShipmentDiscrepancyFoundEto` | `TenantId`, `ShipmentId`, `Kind`, `ExpectedStatus`, `ActualStatus` (nullable — `D-544` Q4 (4)), `ExpectedAmount`, `ActualAmount`, `Currency` (= loại tiền của `ExpectedAmount`), `DetectedAtUtc`, `ActualCurrency` — as-built `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentDeliveryEtos.cs:97-121`. **✅ lát `W21-2d0` (commit `8bbc6b71` — `D-545` Q13, `D-544` Q5 (4)):** `string? ActualCurrency` ở **cuối** lớp (additive) = loại tiền của `ActualAmount`; XML doc "consumer **không** gán `Currency` cho `ActualAmount`"; `ShipmentEtoFactory.DiscrepancyFound` chép `d.ActualCurrency` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentEtoFactory.cs:193-209`) | `ShpDiscrepancies` (`ActualCurrency` → cột `ActualCurrency` đã có ở migration `20261214041701`) |

- Phát `ShipmentStatusChangedEto` **chỉ** khi `Status` đổi thực sự (không phát cho `IgnoredStale`/`PendingConfirmation`/`Rejected`); `Delivered`/`Returned` (chỉ `Reconciliation`) phát **hai** ETO (changed + delivered/returned) cùng UoW. Hấp thụ `Cancelled` do hãng báo (webhook **hoặc** đối soát — cạnh #2, §5.6) ⇒ chỉ `ShipmentStatusChangedEto`; sửa tay **không** vào được `Cancelled` (`0206`, §5.5).
- `ShipmentDiscrepancyFoundEto` chỉ khi **chèn** dòng mới (BR-013). Metric `shipping_reconcile_discrepancy_total{provider,kind}` **cùng ngữ nghĩa** (as-built): chỉ đếm khi **chèn** dòng mới (không đếm "thấy lại" — `SeenAgain`, chỉ dời `LastSeenAtUtc`), phát qua `UnitOfWork.OnCompleted` (**sau** commit — giao dịch rollback không đếm; không có UoW ⇒ phát ngay) — `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDiscrepancyWriter.cs:96`, `:127-138`. Dùng chung B2 và B3 (một cửa ghi `ShpDiscrepancies`).
- Cơ chế: khuôn as-built `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)` trong UoW B2/B3 (`ShipmentSubmitPipeline.cs:185`).
- **Phân loại (E1) — đã chốt `D-536` AQ2:** cả 4 ETO gắn `eCommerce.Kernel.Events.INotificationEvent` (thông báo — mọi trường trừ `FromStatus` có cột ghi **cùng** transaction), **không** gọi `IEventCoverageProbe`, **không** thêm cột `FromStatus`. Test reflection (TC-48 (a), khuôn `D-515` (2)(i)): 4 ETO có marker; mỗi thuộc tính có cột nguồn trong bảng ánh xạ `ShpShipments`/`ShpShipmentEvents`/`ShpDiscrepancies`; danh sách ngoại lệ = **đúng** {`FromStatus`} trên 3 ETO trạng thái (lý do "phái sinh — `D-536`"); thêm thuộc tính không cột ⇒ đỏ; `EventCoveragePhanLoaiTests` không đổi. **Đường bắt kịp:** theo `D-538` — ETO ShippingHub là **gợi ý**; mọi consumer ghi tiền / lập chứng từ / đổi trạng thái nghiệp vụ (`SAL-003`, `ACC-001` + `REP-001`, `EINV-001`, `REC-003`) phải đọc sự thật từ nguồn đọc lại được và có đường bắt kịp riêng, mỗi consumer một chủ `ba` — SRS §7.1 "Đường bắt kịp — mọi consumer (`D-538`)" + §15.1 Q11; WP-21 0 consumer ⇒ 0 đổi code/TC (`D-538` (5)).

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
    string? Reason;   // D-546 (1): tham số CUỐI của ctor `string? reason = null`; khác null CHỈ khi Success ∧ Found, ngược lại ArgumentException
    // NotFound() · Status(code, occurredAtUtc, cod, currency, string? reason = null) · Failure(kind, code, message)
}
// IShippingCarrierProviderFactory thêm: IShippingCarrierStatusReader? TryGetStatusReader(string providerCode);
```

- **GHN chưa cài** (endpoint tra trạng thái **chưa xác minh** — Q1, R3-2; cấm suy đoán). `TryGetStatusReader("ghn")` ⇒ `null` ⇒ job/`TriggerReconcileAsync`: log `Warning` + `shipping_reconcile_failed_total{provider}`, **không** đổi dữ liệu, `ReconcileResultDto.Outcome = NotSupported` (§3.1; là kết quả **hoàn thành** của guard đường tay ⇒ bấm lại cùng phút nhận bản phát lại — `D-540` (A)(4)). Test dùng reader giả lập (khuôn `LookupGia` của `ShippingHubLat2hTests`).
- **`Reason` (✅ `D-546` (1), as-built `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierShipmentStatusResult.cs:26-29`, `:41`, `:76-77`, `:96-97` — mốc HEAD vòng 7):** lý do hãng gửi kèm (vd `DeliveryFailed`) — **chỉ là cờ trong bộ nhớ**: `ShipmentReconciler` tính `hasCarrierReason = !string.IsNullOrWhiteSpace(result.Reason)` (`ShipmentReconciler.cs:333`) để áp cạnh #4 đúng SRS §3.2; thiếu ⇒ `ApplyProviderEvent` NÉM `0205` `MissingCarrierReason` (fail-closed, §5.3). **Không** lưu cột, **không** log, **không** vào `RawPayloadMasked`/ETO/DTO (P7) — dòng sổ đối soát chỉ mang cờ bool `hasCarrierReason` (`ShipmentReconciler.cs:518-527`, `D-546` (4)). Reader thật đầu tiên phải có ca hợp đồng "mẫu `DeliveryFailed` sandbox ⇒ `Reason` không rỗng" (`D-546` (1), `SHP-002-Q1`).
- Bên gọi: `ShipmentReconciler` (job + `TriggerReconcileAsync`). Hệ quả: tới khi có reader thật, **không** vận đơn nào lên `Delivered`/`Returned` (BR-004 giữ — an toàn, nhưng `SHP-002` chưa "chạy" được với GHN — R8).
- Cấu hình reader thật sau này: `Providers:{code}:StatusPath` (cạnh `FeePath`/`CreatePath`/`CancelPath` có sẵn), timeout/retry dùng Setting `CallTimeoutSeconds`/`MaxRetries` đã có (SRS-delta S5).

### 3.5 Mã lỗi, quyền, metric, setting, khoá

- **Mã** (thêm vào **cùng** `ShippingHubErrorCodes`, 0 trùng dải `0101`–`0113`): `0201 WebhookIpNotAllowed` · `0202 WebhookBadToken` · `0203 WebhookMalformed` · `0204 ShipmentNotMatched` · `0205 DeliveryStatusTransitionInvalid` (khác `0105` của giai đoạn tạo) · `0206 ManualStatusNotAllowed` · `0207 WebhookNotConfigured` · `0208 ShipmentAlreadyTerminal` · `0209 WebhookTooLarge` · `0210 UnmappedProviderStatus` (tên tạm, `be` chọn tên cuối; số + HTTP không đổi).
- **Map HTTP ở Host — cả 10 mã, 0 ngoại lệ (`D-539`, ⬜ lát `W21-2a`, `eCommerceHttpApiHostModule.cs` cạnh `:540-552`):**

  | Mã | Tên tạm | HTTP | Lý do |
  |---|---|---|---|
  | `0201` | `WebhookIpNotAllowed` | 403 | cột HTTP SRS §6.2 |
  | `0202` | `WebhookBadToken` | 403 | SRS §6.2 |
  | `0203` | `WebhookMalformed` | 400 | SRS §6.2 |
  | `0204` | `ShipmentNotMatched` | 500 | "không lộ ra ngoài" — lọt HTTP là lỗi lập trình, phải ồn (khuôn mã nội bộ `:388`, `:508`) |
  | `0205` | `DeliveryStatusTransitionInvalid` | 409 | đường Web Admin (sửa tay cạnh sai / `xmin` lệch); webhook/đối soát không ném qua HTTP |
  | `0206` | `ManualStatusNotAllowed` | 400 | SRS §6.2 |
  | `0207` | `WebhookNotConfigured` | 403 | giá trị fail-closed đầu tiên SRS §6.2; ca `404 unknown_tenant` do `WebhookReceiveResult.HttpStatus` mang (controller tương lai trả kết quả, không ném) |
  | `0208` | `ShipmentAlreadyTerminal` | 409 | SRS §6.2 |
  | `0209` | `WebhookTooLarge` | 413 | SRS §6.2 |
  | `0210` | `UnmappedProviderStatus` | 500 | như `0204` |

  **Cùng commit** thêm hằng: `TC70_HostMap_…` (`test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs:222-256`) `Assert.Equal(13 → 23, …)` (`:229`), từ điển `mong` thêm đủ 10 dòng, giữ nguyên hai kiểm "mọi hằng được map" + "đúng HTTP" (`:249-253`); được đổi tên phương thức cho phản ánh `02xx` (không giảm số ca); **0** danh sách ngoại lệ (hằng mới làm TC70 đỏ ngay ⇒ không được để tới `W21-2e`). **Ca dải mã `D-512` ⑥ — test chưa từng được dựng** (không phải "chưa tìm thấy"): `be`/`qa` `W21-2a` **thêm mới** ca reflection "mọi hằng `ShippingHubErrorCodes` khớp `eCommerce:Shipping:01dd` hoặc `eCommerce:Shipping:02dd` (dải trăm `D-114` R0), 0 hằng trùng giá trị". 0 SRS-delta (`D-539` (5)).
- **Quyền** (SRS §9 v0.4.4): 7 hằng vào **cùng** `eCommerceConsts.Permissions.Shipping` — `ShipmentsReconcile`, `ShipmentsOverride`, `DiscrepanciesView`, `DiscrepanciesResolve`, `StatusMappingsView`, `StatusMappingsManage`, `StatusMappingsApprove` (giá trị `GroupName + ".Shipping.<Nhóm>.<Lá>"`) + 7 `AddPermission` ngay sau `eCommercePermissionDefinitionProvider.cs:269`; `TC02b` (`ShippingHubLat2f1Tests.cs:429`) **đổi tên + nâng 8 → 15** cùng lát; ma trận `200/401/403` thêm 8 action.
- **Metric** (7, SRS §13): `shipping_webhook_received_total{provider,result}`, `shipping_webhook_rejected_total{provider,reason}`, `shipping_reconcile_failed_total{provider}`, `shipping_reconcile_discrepancy_total{provider,kind}`, `shipping_webhook_missing_total{provider}`, `shipping_shipments_stuck` (gauge, setter khuôn `SetShippingShipmentsPendingSubmit`), `shipping_status_skipped_total{provider,from,to}` ⇒ hằng trong `eCommerceMetricNames` + `All` (sau `ShippingShipmentsPendingSubmit`, `eCommerceMetrics.cs:267`) + instrument + bảng ký hiệu + `XC-005` §5.1 **cùng commit**. Nhãn `kind`/`from`/`to` **đã có** trong `eCommerceMetricTags.Allowed` (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:409`, `:419`, `:422`, danh sách `:433-437`) ⇒ **0** nhãn mới. `lock_skipped_total{module="shipping"}` (E9) dùng cho nhánh khoá bận `D-536` AQ1 — **0** metric mới. Nơi phát qua lớp telemetry (metric `null` ⇒ im lặng — BR-014, TC-31).
- **Setting** (ngưỡng — `ShippingHubSettingNames` + `ShippingHubSettingDefinitionProvider`, mặc định SRS §6.3): `ReconcilePeriodSeconds` 900, `ReconcileBatchSize` 200, `MaxReconcileAttempts` 10, `StuckInTransitHours` 72, `UnprocessedEventRetryMinutes` 10, `MaxEventProcessAttempts` 5, `UnmatchedEventWarnMinutes` 60, `MaxWebhookBodyBytes` 65536, `WebhookIpAllowlist.{providerCode}` (chuỗi CIDR phân cách dấu phẩy, mặc định rỗng ⇒ `0207`; khai định nghĩa cho **`ghn` và `ghtk`** — mỗi `ProviderCode` đã biết, SRS §6.3; `ghtk` chưa có verifier ⇒ `TryGet` null ⇒ `0207` trước bước IP). **Options** (`ShippingHubProviderOptions`): `Webhook:HashToken` (secret ngoài, rỗng ⇒ `0207`), `Webhook:HasSignature`, `StatusPath`. **`ShippingHubWorkersOptions`** — §6.
- **Khoá** (`ShippingHubLockKeys`, không tiền tố): `ReconcileRun(providerCode, tenantId)` = `shipping:reconcile:{provider}:{tenant|host}`, `UnprocessedEventRetry(tenantId)` = `shipping:event-retry:{tenant|host}`, `ShipmentOverride(tenantId, shipmentId)` = `shipping:shipment:{tenant|host}:{shipmentId}`, `DiscrepancyResolve(tenantId, discrepancyId)` = `shipping:discrepancy-resolve:{tenantId|host}:{discrepancyId:N}` (✅ `d6b6d55a`, `modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingHubLockKeys.cs:47-49`, `D-548` (5); `ResolveDiscrepancyAsync` chờ `LockWaitSeconds`, bận ⇒ `eCommerce:Lock:0001`) — **đứng một mình, không lồng khoá nào** (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:163-179`: giữ khoá → UoW đọc lại + commit, không xin khoá khác) ⇒ **không** vào thứ tự giành dưới. `ProviderConfig` đã có. **Thứ tự giành cố định (`D-536` AQ1, không vòng):** B2 `shipment-create` (chờ 0) → khoá guard idempotency; B3 khoá job `ReconcileRun` → khoá guard đối soát → `shipment-create` (chờ 0, mỗi vận đơn `Created`); **đường tay** `TriggerReconcileAsync` `shipment-create` (chờ 0, chỉ khi `Created`) → khoá guard `shipping:reconcile-manual:{ProviderCode}` (`D-540` (A)(1); tên khoá guard khác khoá guard job ⇒ không vòng với B3); sửa tay `ShipmentOverride` → `shipment-create` (chờ `LockWaitSeconds`). Đường tạo/huỷ `SHP-001` chỉ lấy `shipment-create` rồi guard `shipping:create` (`ShipmentAppService.cs:133-138`) ⇒ cùng chiều; chờ 0 ở B2/B3 ⇒ không thể kẹt.

---

## 4. Schema & migration

**Một chủ migration** = `be` lát `W21-2b`; EF sinh `Added_ShippingHub_ShipmentEventsAndDiscrepancies` (snapshot hợp nhất). Cột/kiểu **nguyên** SRS §5.2; bảng dưới chỉ ghi phần arch chốt. **`ShpShipments` 0 đổi** — đã đủ cột (§1.1, SRS §11) ⇒ **không** `ALTER`, **không** backfill (SRS §11, TC-41).

| Bảng (module chủ `ShippingHub`) | Ràng buộc / index (tên = hằng `ShippingHubConsts`) | Độ dài |
|---|---|---|
| `ShpShipmentEvents` (entity `ShipmentEvent`, `IMultiTenant`, `RowVersion` = `xmin`) | **UNIQUE NND** `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` `(TenantId, ProviderCode, ProviderEventId)` | 58 |
| | IX `IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc` · IX `IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt` `(TenantId, ProviderTrackingCode, ProviderOccurredAtUtc)` · IX `IX_ShpShipmentEvents_PayloadHash` | 50 · 51 · 32 |
| | CHECK `CK_ShpShipmentEvents_PayloadHash` `"PayloadHash" ~ '^[0-9a-f]{64}$'` | 32 |
| | TRIGGER `TR_ShpShipmentEvents_AppendOnly` (`BEFORE UPDATE OR DELETE … FOR EACH ROW`) | 31 |
| | TRIGGER `TR_ShpShipmentEvents_NoTruncate` (`BEFORE TRUNCATE … FOR EACH STATEMENT`) — cùng hàm `shp_shipment_events_append_only()`, dưới (`D-541` #10) | 31 |
| `ShpCarrierStatusMappings` (entity `CarrierStatusMapping`) | **UNIQUE NND** `UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom` `(TenantId, ProviderCode, ProviderStatusCode, EffectiveFrom)` | 62 |
| `ShpDiscrepancies` (entity `ShipmentDiscrepancy`) | **UNIQUE NND** `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId` | 50 |
| | **UNIQUE NND partial** `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open` `(TenantId, ShipmentId, Kind) WHERE "ResolvedAtUtc" IS NULL` | 49 |
| | IX `IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc`; FK `ShipmentId → ShpShipments` `Restrict` ⇒ EF sinh `IX_ShpDiscrepancies_ShipmentId` (thêm vào `FkIndexNames`) | 56 · 30 |
| | Cột (as-built migration `20261214041701`, `D-544`): `ActualStatus integer NULL` (NULL = không biết trạng thái hãng), `ActualCurrency character(3) NULL` (loại tiền của `ActualAmount`; `Currency` = loại tiền của `ExpectedAmount`) | — |
| | ✅ CHECK `CK_ShpDiscrepancies_ActualStatus` (hằng `CheckNames.DiscrepancyActualStatus`) `"ActualStatus" IS NOT NULL OR "Kind" NOT IN (0, 2)` — `0`/`2` dựng từ `(int)ShipmentDiscrepancyKind.StatusMismatch`/`WebhookOnly`, không gõ tay (`D-544` Q4 (2)) | 32 |
| | ✅ CHECK `CK_ShpDiscrepancies_ActualCurrency` (hằng `CheckNames.DiscrepancyActualCurrency`) `"ActualCurrency" ~ '^[A-Z]{3}$'` (NULL thoả; khuôn `ShippingFeeCurrency` — `D-544` Q5 (2)) | 34 |
| | ✅ CHECK `CK_ShpDiscrepancies_ActualAmount_Currency` (hằng `CheckNames.DiscrepancyActualAmountCurrency`) `"ActualAmount" IS NULL OR "ActualCurrency" IS NOT NULL` (`D-544` Q5 (2)) | 41 |

- NND: khuôn annotation `"Npgsql:NullsDistinct" = false` + `HasDatabaseName(hằng)` (`ShippingHubDbContextModelCreatingExtensions.cs:30`, `:49-50`); partial bằng `HasFilter("\"ResolvedAtUtc\" IS NULL")`. Ba tên `UX_` theo SRS §5.2 dùng **chung** cho `HasDatabaseName` và nhánh bắt `23505` (`LaTrungTheoTen`) — lệch tên ⇒ webhook trùng thành lỗi (TC-02 đỏ).
- `PostgreSqlSchemaTests.cs:252` **135 → 139** (+4 NND) cùng PR; test đích danh liệt kê 4 tên mới + 4 IX + 1 FK + CHECK + **cả hai** trigger (M8).
- **Trigger append-only (SQL thô, BR-005, `D-541` #10):** **một** hàm `shp_shipment_events_append_only()`, **hai** trigger — PostgreSQL không cho `TRUNCATE … FOR EACH ROW` và không cho hai trigger cùng tên trên một bảng (`42710`; docrev D4 đo): `TR_ShpShipmentEvents_AppendOnly` = `BEFORE UPDATE OR DELETE … FOR EACH ROW`, `TR_ShpShipmentEvents_NoTruncate` = `BEFORE TRUNCATE … FOR EACH STATEMENT`; **hai** hằng tên trong `ShippingHubConsts` (cạnh `CheckNames`). Hàm kiểm `TG_OP` **trước** khi đụng `OLD`/`NEW` (trigger statement không có dòng): `TG_OP IN ('DELETE','TRUNCATE')` ⇒ `RAISE EXCEPTION … USING ERRCODE = '23001'`; `UPDATE` ⇒ từ chối khi `OLD."Status" <> 0` **hoặc** `(to_jsonb(NEW) - ARRAY['Status','AttemptCount','ProcessedAtUtc','FailureCode','MappedStatus']) IS DISTINCT FROM (to_jsonb(OLD) - ARRAY[…cùng 5…])` — danh sách **trắng** đúng SRS §5.2, cột thêm sau tự bất biến. `ERRCODE` cố định (đề xuất `restrict_violation` `23001`) để test nhận diện. Đặt bằng `migrationBuilder.Sql(...)` thêm vào `Up()` của migration EF vừa sinh (chưa merge) — `CREATE FUNCTION` rồi 2 `CREATE TRIGGER`; `Down()` `DROP TRIGGER` **cả hai** rồi `DROP FUNCTION`; `.Designer.cs`/snapshot không đổi vì trigger ngoài model.
- **3 CHECK ✅ của `ShpDiscrepancies`** (`D-545` Q13 theo `D-544` Q4 (2)/Q5 (2)): **đã áp** ở lát `W21-2d0` (commit `8bbc6b71`) — hằng `ShippingHubConsts.CheckNames.DiscrepancyActualStatus`/`DiscrepancyActualCurrency`/`DiscrepancyActualAmountCurrency` (`modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs:164-167`); tên đã chốt **trùng** gợi ý của `D-545` (≤ 63 ký tự); SQL **đúng chữ** `D-544`; **không** thêm CHECK nào ngoài 3 cái này. Migration riêng `20261214091433_Added_ShippingHub_DiscrepancyChecks` — §4.2.
- `ShipmentEvent` có **một** method đổi trạng thái xử lý (`DanhDau(status, failureCode, mappedStatus, processedAtUtc)`, chỉ từ `Received` — sai ⇒ NÉM) và `TangSoLanXuLy()`; mọi thuộc tính khác `private set`, chỉ gán ở constructor.
- Dòng do đối soát: `ProviderEventId = "reconcile:{runId}:{shipmentId:N}"` (đếm thật: job `10 + 12 + 1 + 32 = 55`, đường tay `runId = man:yyyyMMddHHmm` ⇒ `10 + 16 + 1 + 32 = 59` — **≤ 59**, dưới trần cột 128), chèn **thẳng** ở trạng thái cuối (`Applied`/`Rejected`/…) — trigger chỉ chặn `UPDATE`/`DELETE`, không chặn `INSERT`.

### 4.1 Kế hoạch migration và đường lùi

| Bước | Việc |
|---|---|
| Trước `migrations add` | `git status` sạch; một chủ (`be` `W21-2b`); không luồng nào khác sửa snapshot (`09-parallel-sessions.md` §6) |
| **Expand** | 3 bảng mới + 4 unique + 5 index + CHECK + FK + 1 hàm + 2 trigger; **0** đụng bảng có dữ liệu |
| Migrate | không có (bảng mới rỗng; `ShpShipments` không backfill — SRS §11) |
| Contract | không có |
| Áp | `pg_dump` DB dev trước (DB có dữ liệu bảng khác — M9, ghi đường dẫn vào handover) → `dotnet build eCommerce.slnx --no-incremental` → `dotnet run --project src/eCommerce.DbMigrator` (**cấm** `dotnet ef database update` — `D-75`) → kiểm `__EFMigrationsHistory`, `\d "ShpShipmentEvents"` (trigger có mặt), 4 tên unique, thử `UPDATE`/`DELETE` trong `BEGIN … ROLLBACK` bị từ chối |
| Seed | `ShpCarrierStatusMappings`: **0 dòng** ở WP-21 — 0 mã trạng thái đã đọc từ tài liệu hãng (SRS §11, Q1). Khi có mã đã xác minh: contributor idempotent khuôn `TaxRateScheduleDataSeedContributor` (`GetCountAsync() > 0 ⇒ return`), `IsConfirmedByCarrier = false` mọi dòng |
| **Đường lùi** | (1) cờ `ShippingHub:Workers:Enabled = false` ⇒ 0 job đối soát/nhặt lại; (2) không có endpoint webhook ⇒ 0 dòng `ShpShipmentEvents` từ ngoài; (3) gỡ 8 action Web Admin = revert lát controller (bảng giữ, vô hại); (4) `Down()` xoá 2 trigger + hàm + 3 bảng (migration `W21-2b` đã merge ⇒ đổi trigger bằng migration **mới** `DROP/CREATE TRIGGER`, không đụng dữ liệu) **chỉ khi** không còn `ShpDiscrepancies` chưa `ResolvedAtUtc` (SRS §11) — trước đó `pg_dump`; (5) enum lưu DB chỉ thêm cuối (`D-17`) — bỏ một giá trị = ngừng ghi, giữ số |

### 4.2 Migration bổ sung `W21-2d0` — 3 CHECK `ShpDiscrepancies` (✅ `D-545` Q13 — `20261214091433_Added_ShippingHub_DiscrepancyChecks`, commit `8bbc6b71`)

| Bước | Việc |
|---|---|
| Phạm vi | **Chỉ** 3 CHECK §4 (`ActualStatus`, `ActualCurrency`, `ActualAmount_Currency`); 0 cột/bảng/index mới; **không** sửa migration `20261214041701` đã áp (M4) |
| Trước `migrations add` | một chủ (`be` lát `W21-2d0`); `git status` sạch; 3 hằng vào `ShippingHubConsts.CheckNames`; `ShippingHubDbContextModelCreatingExtensions` khối `ShipmentDiscrepancy` thêm `ToTable(t => t.HasCheckConstraint(…))` ×3 |
| **Expand** | EF sinh `Added_ShippingHub_DiscrepancyChecks`: `Up()` chỉ 3 `AddCheckConstraint`, `Down()` 3 `DropCheckConstraint`; diff migration/snapshot có thứ khác ⇒ **dừng**, báo ORCH (snapshot trôi) |
| Migrate / Contract | không có. Bảng `ShpDiscrepancies` DB dev **0 dòng** (đo `D-545`) ⇒ `ADD CONSTRAINT CHECK` không vấp dòng cũ |
| Áp | ORCH `pg_dump` → `artifacts/pg-dump/N252-W21-2d0.dump` **trước** (DB có dữ liệu bảng khác — M9) → build `--no-incremental` → `dotnet run --project src/eCommerce.DbMigrator` → kiểm `__EFMigrationsHistory` + `\d "ShpDiscrepancies"` có đủ 3 CHECK đúng tên; điểm xanh + commit `W21-2d0` **trước** khi mở `W21-2d` |
| **Đường lùi** | trước merge `main`: `git revert` commit `W21-2d0` + khôi phục dump (hoặc đưa DB về `20261214041701` — việc ORCH/người); sau merge: migration **mới** `DropCheckConstraint` ×3 (thu hẹp ràng buộc, không đụng dữ liệu); thuộc tính ETO `ActualCurrency` bỏ chỉ khi 0 consumer; dòng `D-yy (thay thế D-545 Q13)` |

---

## 5. Luồng

### 5.1 B1 — ghi vết (`ShipmentWebhookReceiver.ReceiveAsync`, không UoW ambient có transaction)

1. Xác thực §3.2 (không DB ngoài tra tenant/Setting). Từ chối ⇒ trả `WebhookReceiveResult(Accepted=false, HttpStatus, FailureCode)`, 0 dòng.
2. `using (CurrentTenant.Change(tenantId))`; `ParseAsync` ⇒ `ProviderShipmentEvent`.
3. `PayloadHash = CanonicalJsonHasher.Bam(rawBody)` (`PayloadHashVersion = 1` = `PhienBanHienHanh`; băm thân **gốc** đã chuẩn hoá để phát hiện xung đột ở phần bị che); `ProviderEventId = event.ProviderEventId ?? "h:" + PayloadHash`; `RawPayloadMasked = ShipmentWebhookPayloadMasker.Apply(rawBody)` (BR-006; khuôn `PaymentTransaction.MaskSensitiveData` — **đã đối chiếu** `modules/PaymentHub/eCommerce.PaymentHub.Domain/Entities/PaymentTransaction.cs:313-337`: chỉ 2 lớp — tên trường nhạy cảm (`password|secret|token|card_number|cvv|otp|pin…`) và chuỗi 12–19 chữ số (giữ 4 số cuối); **không** che SĐT 10 chữ số, email, họ tên, địa chỉ ⇒ masker shipping **không** gọi lại hàm đó mà dựng riêng: 2 lớp trên + SĐT VN (`0`/`+84` + 9–10 chữ số), email, và trường tên người nhận/địa chỉ theo tên khoá JSON; test TC-07, khuôn `test/eCommerce.Tests/PaymentHub/WebhookMaskingTests.cs`).
4. UoW `Begin(requiresNew: true, isTransactional: true)`: `InsertAsync(ShipmentEvent(Status = Received), autoSave: true)` → `CompleteAsync` ⇒ trả `Accepted = true`, `ShipmentEventId`.
5. `catch` khi `LaTrungTheoTen(ex, IndexNames.UxShipmentEventProviderEventId)` (tên/SqlState khác ⇒ ném lại): để UoW dispose; UoW **mới** `Begin(requiresNew: true, isTransactional: false)` đọc `PayloadHash` dòng gốc theo `(ProviderCode, ProviderEventId)`: bằng ⇒ A1 (log `Information`, `result="duplicate"`); khác ⇒ E8 (log `Error` `ErrorCode = eCommerce:Messaging:0001`, hash cũ/mới, `result="payload_conflict"`). Cả hai: 0 dòng mới, `Accepted = true` (200). Khuôn `ShipmentAppService.cs:212-265`.
6. Thời điểm chạy B2 so với phản hồi HTTP là việc của **controller tương lai** (inline sau B1 hoặc sau khi gửi phản hồi); WP-21 tách hai method để test gọi `ReceiveAsync` rồi `ProcessAsync`.

### 5.2 B2 — xử lý (`ShipmentEventProcessor.ProcessAsync(eventId)`)

**Tenant:** chạy trong `CurrentTenant` của dòng sự kiện — bên gọi tự `CurrentTenant.Change(tenantId)` (§2.3); không thấy dòng ⇒ NÉM `EntityNotFoundException`.

0. **Đọc trước, ngoài transaction (`D-536` AQ1 (2)):** UoW `Begin(requiresNew: true, isTransactional: false)` — **trước** UoW transactional và **trước** `IIdempotencyGuard`: đọc dòng sự kiện (`Status ≠ Received` ⇒ thoát — đã xử lý) và tra `Shipment` theo `(ProviderCode, ProviderTrackingCode)` (index `UxShipmentTrackingCode`). Không thấy ⇒ **giữ `Received`, không tăng `AttemptCount`**, thoát; job đánh `Unmatched` theo tuổi (§5.4, S4). Đóng UoW đọc; thực thể đọc ở bước này **không** dùng lại.
   - **Chỉ khi `Status = Created`:** `await using var h = await IAbpDistributedLock.TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId), TimeSpan.Zero)`. `h == null` (bận — huỷ/tạo đang chạy) ⇒ thoát: dòng **giữ `Received`**, **không** `TangSoLanXuLy()` (bận khoá không phải lỗi xử lý — không đẩy sự kiện hợp lệ tới `Rejected` qua `MaxEventProcessAttempts`), **0** bản ghi guard, log `Information` + `lock_skipped_total{module="shipping"}` +1; job nhặt lại chạy lại nhịp sau (TC-44). Giành được ⇒ bước 1–9 chạy **trong** khoá.
   - `Status ≠ Created` ⇒ **không** xin khoá (TC-47: `PickedUp` + khoá bận vẫn `Applied`, lock giả ghi 0 lần xin). `Draft`/`Submitting` chưa có mã hãng nên không tra thấy; sau `Created` không còn đường tạo/huỷ ghi đè (`Shipment.CoTheHuy()`).
1. UoW `Begin(requiresNew: true, isTransactional: true)`; **đọc lại** dòng sự kiện (`Status ≠ Received` ⇒ thoát).
2. `IIdempotencyGuard.ThucThiAsync(IdempotencyKey.Cua($"shipping:webhook:{ProviderCode}", ProviderEventId), RawPayloadMasked, xuLy)`:
   - `TraVeKetQuaCu` ⇒ thoát, `result="duplicate"`, `ProcessAsync` trả `Duplicate`; `DangXuLy` ⇒ thoát, giữ `Received` (job nhặt lại), trả `DeferredInProgress`; `XungDotPayload` ⇒ `DanhDau(Rejected, eCommerce:Messaging:0001)` + **commit** + log `Error` + `result="payload_conflict"`, trả `Rejected` (as-built `modules/ShippingHub/eCommerce.ShippingHub.Application/Webhooks/ShipmentEventProcessor.cs:274-296`).
3. **Đọc lại** `Shipment` trong UoW transactional (bản dùng để áp + `xmin`) — as-built đặt **trước guard** (ngay sau bước 1), **không** trong `xuLy` (`ShipmentEventProcessor.cs:238-246`). Biến mất giữa bước 0 và 3 ⇒ trả `DeferredNoShipment`, giữ `Received`, không tăng đếm, **0** bản ghi guard. Lý do: thoát từ **trong** `xuLy` là trả bình thường ⇒ guard ghi `HoanThanh` ⇒ mọi lần nhặt lại sau nhận `TraVeKetQuaCu` mãi (sự kiện hợp lệ không bao giờ được áp).
4. `CarrierStatusMapper.ResolveAsync(provider, code, atUtc)`: tenant hiện tại trước, không có ⇒ dòng dùng chung trong `ICurrentTenant.Change(null)`; hiệu lực `EffectiveFrom ≤ ngày(atUtc) < EffectiveTo` (lịch UTC — S11, TC-52). Không ánh xạ ⇒ `MappedStatus = null`, `DanhDau(Rejected, 0210)` + `Discrepancy(UnmappedStatusCode)` + `Warning` (NFR-010). **Giữ `Rejected` + `0210`** (`D-541` #9 — không giữ `Received` vì job sẽ lặp mãi hoặc `Rejected` muộn sai lý do; không thêm trạng thái dòng mới); SRS §3.3 chưa liệt kê lý do này ⇒ SRS-delta **S14** (§9.1).
5. *(bỏ — khoá đã lấy ở bước 0.)*
6. `Shipment.ApplyProviderEvent(...)` (§5.6) ⇒ `Applied`/`IgnoredStale`/`PendingConfirmation`/`Unchanged` (`D-543` Q1), hoặc NÉM `0205` ⇒ bắt **trong** `xuLy`: `DanhDau(Rejected, 0205, MappedStatus = T)` + log `Error` + `Discrepancy(StatusMismatch, ActualStatus = T)` cho **mọi** `0205` của máy trạng thái (chuyển ngược / hấp thụ `T ≠ S` / không đến được / ngoài máy giao vận) **trừ** `reason = MissingCarrierReason` (thiếu lý do hãng là lỗi dữ liệu, không phải lệch trạng thái — SRS §12) rồi **trả bình thường** (không ném ra guard) để dòng `Rejected` commit; `ProcessAsync` trả `Rejected`, **không** ném (as-built `ShipmentEventProcessor.cs:334-354`).
   - **Nguồn `hasCarrierReason`** (guard #4 của `DeliveryFailed`, as-built `:430-445`): B1 **không** lưu lý do (0 cột); B2 đọc `Reason` qua `ParseAsync` của verifier trên `RawPayloadMasked` (chỉ khi `T = DeliveryFailed`); không có verifier / lỗi parse ⇒ `false` ⇒ `0205` (fail-closed; `OperationCanceledException` vẫn lan).
   - **Theo `D-545` Q12 (giữ as-built, có điều kiện):** WP-21 cài **0** verifier thật ⇒ B1 từ chối `not_configured` **trước** khi ghi dòng (`modules/ShippingHub/eCommerce.ShippingHub.Application/Webhooks/ShipmentWebhookReceiver.cs:100-102`) ⇒ ở WP-21 **không** webhook nào tới B2; nhánh "`DeliveryFailed` webhook luôn `Rejected` `0205`" chỉ chạm được bằng verifier giả trong test — không mất trạng thái thật. **Điều kiện gắn WP verifier thật đầu tiên** (`SHP-002-Q1`, R3-2): mỗi verifier có ca hợp đồng "`ParseAsync(ShipmentWebhookPayloadMasker.Apply(mẫu))` trả `ProviderEventId`/`ProviderTrackingCode`/`ProviderStatusCode`/`ProviderOccurredAtUtc` **bằng** `ParseAsync(mẫu)` và `Reason` không rỗng với mẫu `DeliveryFailed`" (mẫu lấy từ sandbox, không tự chế trường lý do); ca đó đỏ ⇒ WP đó **dừng**, xin DEC mở lại Q12 theo phương án cột lý do (NULL đã che + thêm vào danh sách cột bất biến của `shp_shipment_events_append_only()`), **không** nới guard #4. Chặn release giữ như SRS §15.1 Q12.
7. `UpdateAsync(shipment)` (bỏ khi `IgnoredStale`) + `DanhDau(...)` + outbox ETO (§3.3) + `Discrepancy` nếu có — cùng UoW. **Flush `SaveChangesAsync` ngay trong `xuLy`** (as-built `:255-267`): nếu để guard flush (`EfCoreIdempotencyStore.CapNhatAsync` autoSave sau `HoanThanh`), `xmin` lệch làm guard gọi `ThatBai` trên bản ghi đã `HoanThanh` ⇒ `eCommerce:Messaging:0004` che mất lỗi gốc; lỗi `LaXungDotDuLieu` ở flush được ghi vào `RunState.Concurrency` rồi ném. Guard trả ⇒ `CompleteAsync`; metric `shipping_webhook_received_total`/`shipping_status_skipped_total` phát **sau** commit.
8. **E7** (`xmin` lệch — `RunState.Concurrency` hoặc `LaXungDotDuLieu`): rollback; UoW `requiresNew` riêng `TangSoLanXuLy()` (dòng giữ `Received`). `AttemptCount` (**sau** khi tăng) **`≥`** `MaxEventProcessAttempts` ⇒ `DanhDau(Rejected, 0205)` + log `Error` + `result="rejected"`, `ProcessAsync` trả `RejectedExhausted` (**không** ném); chưa chạm trần ⇒ **NÉM** `BusinessException(0205)` kèm `reason = ConcurrencyConflict`, `InnerException` = lỗi gốc (as-built `:215-225`, `:450-478`).
9. **`23505` của `ShpDiscrepancies` trong `xuLy`** (SRS §12 B3 (ii), BR-013 v0.4.4): bắt theo **tên** một trong hai unique **bên trong** `xuLy` (trước khi tới guard — nếu lọt, guard ghi `ThatBai` trong giao dịch đã huỷ ⇒ `25P02` che mất `23505`, `IdempotencyGuard.cs:161-162`); UoW `requiresNew` mới đọc dòng mở: có ⇒ `LastSeenAtUtc`; không ⇒ log `Information`; rồi **ném lại** ⇒ B2 rollback (bản ghi guard rollback cùng — store dùng UoW ambient), bước 8 tăng `AttemptCount`, job nhặt lại. `ProcessAsync` ném lại **chính `23505`** (giữ ở `RunState.DiscrepancyRace`), **không** phải `25P02` (as-built `:208-214`, `:416-427`); nhánh này **không** đổi kết cục khi chạm trần — dòng có thể đã `Rejected` (bước 8) mà vẫn ném. Test TC-42.

### 5.3 B3 — job đối soát (`ShipmentReconcileJob`, worker chu kỳ `ReconcilePeriodSeconds`)

- Liệt kê tenant có vận đơn chưa hấp thụ (khuôn `ShipmentSubmitRetryJob.ChayAsync`); mỗi tenant × hãng: khoá `ReconcileRun` **SkipIfBusy** (bận ⇒ log + `lock_skipped_total{module="shipping"}` — E9); `runId = yyyyMMddHHmm` của kỳ (UTC); guard `IdempotencyKey.Cua($"shipping:reconcile:{provider}", $"{tenant|host}:{runId}")` (SRS §7.3 ghi value = `runId` — thêm tenant để không đụng giữa tenant; SRS-delta S10).
- Chọn ≤ `ReconcileBatchSize`: ưu tiên `PendingConfirmStatus IS NOT NULL` (index `IxShipmentLastReconciledPending`), rồi quá `SlaDueAtUtc` (`IxShipmentStatusSlaDue`), rồi lâu chưa đối soát; bỏ `ReconcileAttemptCount ≥ MaxReconcileAttempts`.
- **Khoá `shipment-create` (`D-536` AQ1 (3)):** mỗi vận đơn, **trước** UoW vận đơn, nếu `Status = Created` ⇒ `TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId), TimeSpan.Zero)`; bận ⇒ **bỏ vận đơn ở nhịp này**: **không** `ReconcileAttemptCount++`, **không** đổi `LastReconciledAtUtc`, 0 dòng sự kiện đối soát, 0 ETO, log `Information` + `lock_skipped_total{module="shipping"}`; đi tiếp vận đơn kế. `TriggerReconcileAsync` gặp bận ⇒ `Outcome = Busy` (`D-540` — enum mới §3.1; TC-45 đường tay). Giành được ⇒ đọc lại `Shipment` trong UoW vận đơn. Khoá do **bên gọi** giữ (vòng job / `TriggerReconcileAsync`); `ShipmentReconciler.ReconcileAsync` **không** tự xin `shipment-create` (tránh xin hai lần).
- Mỗi vận đơn (`ShipmentReconciler.ReconcileAsync`): `TryGetStatusReader` null ⇒ §3.4; gọi hãng **ngoài** transaction; thất bại ⇒ UoW `requiresNew` `ReconcileAttemptCount++`, `FailureReason` (đã che), `shipping_reconcile_failed_total` (vận đơn hấp thụ giữa chừng ⇒ không đếm, không ghi `FailureReason`, metric vẫn phát — `D-547`, hàng `CarrierFailed` bảng dưới); chạm trần ⇒ `Discrepancy(StuckInTransit)` (`ActualStatus` NULL, `ExpectedStatus` = `Status`) + cảnh báo (`ShipmentReconciler.cs:223-227`, `D-546` (2)). Thành công ⇒ **mỗi vận đơn một UoW `Begin(requiresNew: true, isTransactional: true)`** (không gộp lô, không lồng UoW lượt chạy — SRS §12 B3 v0.4.4): reset `ReconcileAttemptCount = 0`, `LastReconciledAtUtc`, chèn `ShipmentEvent` đối soát, `ApplyProviderEvent(source: Reconciliation)` / `ClearPendingConfirm()` + `Discrepancy(WebhookOnly)` khi hãng chưa giao, `AmountMismatch` khi COD lệch (`Money.Equals` cùng `Currency`, dung sai 0), outbox. **`shipping_webhook_missing_total{provider}` (✅ `D-546` (5)):** tăng khi `decision.Kind = Applied` ∧ `ToStatus ∈ {Delivered, Returned}` ∧ `pendingBefore ≠ ToStatus` (gồm `null`), phát **sau** `CompleteAsync` (không đếm giao dịch rollback) — `ShipmentReconciler.cs:416`, `:429-436`; đích hấp thụ ⇒ mỗi vận đơn ≤ 1 lần; chuyển không kết thúc **không** tính (đã có `shipping_status_skipped_total`).
- `23505` `ShpDiscrepancies` ở job (đường (i)): để UoW vận đơn dispose (rollback cả trạng thái + outbox), UoW mới đọc dòng mở ⇒ `LastSeenAtUtc` hoặc `Information`; vận đơn được chọn lại nhịp sau; đi tiếp vận đơn kế (TC-38, TC-42).
- **Lớp hai `23505` của `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` (✅ `D-540` (A)(3), lát `W21-2d` — `ShipmentReconciler.cs:276-283`):** `ShipmentReconciler` (chung job + tay) bắt **theo tên** bằng `LaTrungTheoTen` (tên/SqlState khác ⇒ ném lại) **bên trong** `xuLy`, trước khi tới guard (bài học `25P02`, §5.2 bước 9): để UoW vận đơn dispose (rollback trạng thái + outbox + lệch), log `Information`, trả `Unchanged` + `IsReplay = true`; đường job: bỏ vận đơn, đi tiếp, không tăng đếm. **0** lỗi DB lọt ra API.
- **`xmin` lệch khi `CompleteAsync` UoW vận đơn (webhook ghi cùng lúc, E7):** không phải outcome — rollback; job: bỏ vận đơn, không tăng `ReconcileAttemptCount`, chọn lại nhịp sau; đường tay: **NÉM** `0205` (409 — `D-539`; như sửa tay §5.5, SRS §8.2 #6 "lệch ⇒ NÉM LỖI"); guard ghi `ThatBai` (`IdempotencyGuard.cs:161-165`) ⇒ bấm lại cùng phút được chạy thật (`:124-126`).

**Đường tay `TriggerReconcileAsync` (✅ `D-540` (A), lát `W21-2e` — commit `d6b6d55a`, as-built `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:59-104`; `[UnitOfWork(isTransactional: false)]`):**

1. Đọc `Shipment` (UoW không transaction; không thấy ⇒ `EntityNotFoundException`).
1b. **Tiền điều kiện (✅ S25 ở đường tay — `W21-2e`, `ShipmentManualReconcileService.cs:70-77`, ca `TC53_fg_…` (`test/eCommerce.Tests/ShippingHub/ShippingHubW212eTests.cs`) + NC-55; `D-542` (4)(b), arch chọn outcome; vị từ ✅ as-built `W21-2d`):** điều kiện = `!shipment.CoTheDoiSoat()` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:387`), tức `!ShipmentDeliveryStateMachine.IsReconcileEligible(Status, ProviderTrackingCode)` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentDeliveryStateMachine.cs:77-78` = `IsActive(status) && !string.IsNullOrWhiteSpace(providerTrackingCode)`) — **gọi hàm này, không viết lại biểu thức**. Tập sai = `Draft`/`Submitting`/`SubmitFailed` chưa có mã hãng (`ProviderTrackingCode` chỉ gán ở cạnh `Submitting → Created`) hoặc hấp thụ `Delivered`/`Returned`/`Cancelled`, hoặc mã rỗng (phòng thủ) ⇒ trả `Outcome = NotEligible`, `Status`/`PendingConfirmStatus` = hiện có, `RunId = null`, `FailureCode = null`, `IsReplay = false`; log `Information` (`ShipmentId`, `Status`, `reason = not_active | no_tracking_code`). Kiểm **trước** bước 2: **0** khoá xin, **0** bản ghi guard, **0** gọi adapter (không bao giờ gọi với mã `null`), `ReconcileAttemptCount`/`LastReconciledAtUtc` **không** đổi, 0 dòng sự kiện, 0 `Discrepancy`, 0 ETO, 0 metric mới. **Một vị từ, hai bên dùng:** tập "đủ điều kiện đối soát" = `IsReconcileEligible` — **trùng** tập lọc của job B3: truy vấn job dùng tập chỉ đọc `ShipmentDeliveryStateMachine.ActiveStatuses` (`ShipmentDeliveryStateMachine.cs:55`) + mã khác `null`/`""` (`ShipmentReconcileJob.cs:165-170`); cùng tập vì mã toàn khoảng trắng bị `ShippingHubGuard.Required` từ chối lúc gán. `ShipmentReconciler` cũng tự kiểm vị từ này ở bước đầu (`ShipmentReconciler.cs:116-123`) — lớp phòng thủ, **không** thay bước 1b (bước 1b phải chạy **trước** guard).
2. `Status = Created` ⇒ `TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(t, o), TimeSpan.Zero)`; bận ⇒ trả `Outcome = Busy`, `RunId = null`, **0** bản ghi guard, 0 gọi hãng, `ReconcileAttemptCount` không đổi, `lock_skipped_total{module="shipping"}` +1.
3. `IIdempotencyGuard.ThucThiAsync(IdempotencyKey.Cua($"shipping:reconcile-manual:{ProviderCode}", $"{tenant|host}:{shipmentId:N}:{runId}"), payload, xuLy)` — `runId = "man:" + yyyyMMddHHmm` (UTC, S10 giữ); payload JSON tất định `{"shipmentId":"<N>","runId":"<runId>"}`; `xuLy` = `ShipmentReconciler.ReconcileAsync` (cùng code với job) trả `ReconcileResultDto` dạng JSON. Scope = 26 + `ProviderCode` ≤ 64; value ≤ 86 ≤ 256. Value có `shipmentId` ⇒ vận đơn **khác** cùng phút ⇒ khoá khác ⇒ đối soát thật (đóng lỗi "nhận kết quả cũ của vận đơn đầu" của khoá SRS §7.3).
4. Mọi nhánh `IdempotencyOutcome`: `DaThucThi` ⇒ trả DTO, `IsReplay = false` · `TraVeKetQuaCu` (bấm đúp / FE-proxy thử lại cùng phút, cùng vận đơn) ⇒ giải DTO từ `Result`, đặt `IsReplay = true`, **0** gọi hãng, **0** dòng sự kiện mới · `DangXuLy` ⇒ `Outcome = Busy` (**không** ném `eCommerce:Messaging:0002` — mã đó chưa map ở Host ⇒ sẽ thành `403`) · `XungDotPayload` ⇒ không thể với payload tất định ⇒ NÉM `InvalidOperationException` (500, log `Error` — lỗi lập trình, ồn).
5. `Busy` không ghi bản ghi guard ⇒ hết bận bấm lại chạy thật; `CarrierFailed`/`NotSupported` (và `NotEligible` **muộn** trả từ **trong** `xuLy` — hàng `NotEligible` bảng dưới) là kết quả **hoàn thành** của guard ⇒ bấm lại cùng phút nhận bản phát lại (giữ quota hãng — SRS §9), phút sau chạy lại.

**Ánh xạ nhánh → đúng MỘT `ShipmentReconcileOutcome`** (thứ tự ưu tiên khi trùng: `NotEligible` (bước 1b, trước khoá/guard) → `Busy`/`NotSupported` (chưa gọi hãng) → `CarrierFailed` → `DiscrepancyFound` → `Applied` → `Unchanged`). Vế "`NotEligible` đứng đầu" **chỉ** áp cho bước 1b (`D-547`): sau khi đã gọi hãng, `NotEligible` muộn chỉ xảy ra ở nhánh gọi hãng **thành công**; nhánh gọi hãng thất bại trên vận đơn vừa hấp thụ giữ `CarrierFailed` (hàng `CarrierFailed`).

| Nhánh §5.3 | Outcome | Ghi chú |
|---|---|---|
| ✅ đường tay (`W21-2e` `d6b6d55a`; riêng vế `NotEligible` muộn ở đường tay — bản ghi guard, `IsReplay = true` — ⬜ chưa có ca — `qa` · `W21-4`): vận đơn **chưa có mã hãng** (`Draft`/`Submitting`/`SubmitFailed`) **hoặc** **đã hấp thụ** (`Delivered`/`Returned`/`Cancelled`) | `NotEligible` (S25) | **Bước 1b (đường tay):** 0 khoá, 0 bản ghi guard, 0 gọi hãng, 0 đổi đếm. **`NotEligible` muộn** — vận đơn bị webhook đưa về hấp thụ **giữa chừng**, dùng **chung** job + đường tay (`ShipmentReconciler`, `RunId = null`, 0 ghi dữ liệu, 0 đổi đếm): (i) `ShipmentReconciler.cs:116-123` — hấp thụ giữa lúc job `ChonAsync` (hoặc bước 1b) và snapshot của reconciler ⇒ **chưa** gọi hãng; (ii) `:314-324` — đọc lại trong UoW thấy `!CoTheDoiSoat()` **sau** khi gọi hãng **thành công** (đã tốn một lần gọi hãng); chỉ nhánh thành công — nhánh thất bại ⇒ `CarrierFailed` (`D-547`). Đường tay: (i)/(ii) chạy **trong** `xuLy` ⇒ guard có bản ghi hoàn thành, bấm lại cùng phút ⇒ `IsReplay = true`. Job: đếm vào `DaXuLy` (`ShipmentReconcileJob.cs:284-285`), không xét `StuckInTransit` |
| `Created` + khoá `shipment-create` bận; guard `DangXuLy` | `Busy` | đường tay; job: bỏ vận đơn |
| `TryGetStatusReader` null | `NotSupported` | §3.4 |
| gọi hãng `Success = false` (kể cả lần chạm `MaxReconcileAttempts` có ghi `Discrepancy` + cảnh báo) | `CarrierFailed` | `ReconcileAttemptCount++` (trừ ngoại lệ `D-547` dưới), `FailureCode` = mã module đã che; lệch tra qua `GetDiscrepanciesAsync`. **Chạm trần** (cả `Success = false` lẫn `Found = false` liên tiếp — `D-546` (2)): `Kind = StuckInTransit`, `ActualStatus` NULL, `ExpectedStatus` = `Status` ta giữ, `Amount*` null; outcome vẫn `CarrierFailed` (`ShipmentReconciler.cs:223-227`, `:263`). **Ngoại lệ — vận đơn hấp thụ giữa chừng (`D-547`, `SHP-002-Q14`, as-built `ShipmentReconciler.cs:216-228`):** đọc lại trong UoW thấy `!CoTheDoiSoat()` (webhook đã đưa về `Delivered`/`Returned`/`Cancelled` trong lúc gọi hãng) ⇒ outcome **vẫn** `CarrierFailed` (`FailureCode` đã che, `RunId` = runId — `:263`), **không** ghi `FailureReason`, **không** tăng `ReconcileAttemptCount`, **không** xét trần/`StuckInTransit`, **vẫn** phát `shipping_reconcile_failed_total` (`:242`); **không** đổi sang `NotEligible` |
| hãng trả `Found = false` | **`CarrierFailed`** | **ARCH chọn:** `FailureCode = 0204` (`ShipmentNotMatched`), `ReconcileAttemptCount++` (cùng ngoại lệ `D-547` của hàng trên), **không** ghi lệch ngay. Lý do: vận đơn vừa tạo có thể chưa tra được ở hãng (độ trễ chỉ mục phía hãng) ⇒ ghi `Discrepancy` ngay sẽ báo động giả; nhánh trần sẵn có (chạm `MaxReconcileAttempts` ⇒ `Discrepancy` + cảnh báo) đã biến "không tìm thấy kéo dài" thành lệch có dấu vết. SRS-delta **S20** |
| không ánh xạ được mã hãng | `DiscrepancyFound` | dòng sự kiện đối soát `Rejected` + `0210`, `Discrepancy(UnmappedStatusCode)` |
| `ApplyProviderEvent` NÉM `0205` (không đến được / hấp thụ — mọi `reason` **trừ** `MissingCarrierReason`) | `DiscrepancyFound` | dòng `Rejected` + `0205`, `Discrepancy(StatusMismatch)` (`ShipmentReconciler.cs:372-376`) |
| `ApplyProviderEvent` NÉM `0205` `MissingCarrierReason` (đích `DeliveryFailed`, `Reason` hãng `null`/khoảng trắng — `D-546` (3)) | `Unchanged` | dòng sự kiện `Rejected` + `0205` (`MappedStatus = DeliveryFailed`), log `Error`, **0** lệch, `RecordReconcileSuccess` (đếm reset), `ReconcileResultDto.FailureCode` **null** (chỉ khi `CarrierFailed` — `D-540`); cùng lượt có lệch khác (`WebhookOnly` hàng dưới, `AmountMismatch`) ⇒ `DiscrepancyFound` (`ShipmentReconciler.cs:368-376`, `:445-449`) |
| hãng **không xác nhận** trạng thái chờ — `WebhookOnly` (✅ `D-546` (6)) | `DiscrepancyFound` | điều kiện: `pendingBefore ≠ null` ∧ `mapped ≠ null` ∧ `mapped ≠ pendingBefore` ∧ **không** `IgnoredStale` — **kể cả khi** `ApplyProviderEvent` NÉM `0205` (gồm `MissingCarrierReason`) ⇒ `ClearPendingConfirm()` + `Discrepancy(WebhookOnly, Expected = pendingBefore, Actual = mapped)`; `0205` khác `MissingCarrierReason` ⇒ ghi **thêm** `StatusMismatch` (hai `Kind` khác nhau); `IgnoredStale` ⇒ giữ chờ, 0 lệch; mã không ánh xạ được ⇒ giữ chờ, **chỉ** `UnmappedStatusCode` (`ShipmentReconciler.cs:354-362`, `:372-391`) |
| COD lệch | `DiscrepancyFound` | `Discrepancy(AmountMismatch)`; thắng `Applied` nếu cùng lúc đổi trạng thái |
| `23505` `ShpDiscrepancies` có dòng mở ⇒ `LastSeenAtUtc` | `DiscrepancyFound` | trạng thái rollback |
| `23505` `…_Kind_RunId` không có dòng mở | `Unchanged` | 0 ghi, log `Information` |
| áp được (gồm xác nhận `Delivered`/`Returned`) | `Applied` | |
| hãng cùng trạng thái / `IgnoredStale` | `Unchanged` | reset `ReconcileAttemptCount = 0`, `LastReconciledAtUtc` |
| `23505` `UX_ShpShipmentEvents_…` (lớp hai) | `Unchanged` + `IsReplay = true` | |
| `xmin` lệch | — (NÉM `0205`, 409) | không phải outcome — đoạn trên |
- **Job ghi `StuckInTransit` khi quá hạn (✅ `W21-2d`, `ShipmentReconcileJob.cs:287-289`, `:312-341`):** sau `ReconcileAsync` trả `Unchanged` **không** `IsReplay` ⇒ UoW `requiresNew` transactional **riêng** đọc lại vận đơn; còn `CoTheDoiSoat()` ∧ quá hạn (`SlaDueAtUtc < now` khi có SLA, ngược lại `(LastProviderEventAtUtc ?? CreatedAtUtc) < now − StuckInTransitHours` — hàm `LaQuaHan`) ⇒ `Discrepancy(StuckInTransit)` (`ActualStatus` NULL, `ExpectedStatus` = `Status`) qua writer một cửa, ETO `DiscrepancyFound` chỉ khi dòng **mới**; `23505` theo tên (`UxDiscrepancyOpen`/`UxDiscrepancyRun`) ⇒ writer đã đánh dấu "thấy lại", nuốt + log `Information`.
- Gauge `shipping_shipments_stuck` = số vận đơn chưa hấp thụ quá hạn theo **cùng** định nghĩa `LaQuaHan` (`ShipmentReconcileJob.cs:200-214`), ghi mỗi nhịp; nhịp rỗng < 10 log (NFR-009).

### 5.4 Job nhặt lại sự kiện (`ShipmentEventRetryJob`, chu kỳ `UnprocessedEventRetryMinutes`)

1. **Trước** khi giành khoá (chỉ đọc PostgreSQL): đếm `Received` quá `UnprocessedEventRetryMinutes`; > 0 ⇒ **một** log `Warning` mỗi nhịp mỗi instance (TC-40, §8.2 #7).
2. Khoá `UnprocessedEventRetry` SkipIfBusy; chọn `Received` cũ (index `IX_…_Status_ReceivedAtUtc`), **≤ 200 dòng / tenant / nhịp** (hằng `ShipmentEventRetryJob.MaxMoiNhip`, **không** phải Setting — phần còn lại để nhịp sau; `ShipmentEventRetryJob.cs:33`, `:167-178`), `ProcessAsync` từng dòng (lỗi một dòng không chặn dòng khác).
3. **Do `ShipmentEventRetryJob` làm** (processor B2 chỉ giữ `Received` và trả `DeferredNoShipment` — §5.2 bước 0): vận đơn không thấy và `now − ReceivedAtUtc ≥ UnmatchedEventWarnMinutes` ⇒ UoW transactional riêng `DanhDau(Unmatched, 0204)` + `Warning` + `result="unmatched"` (`ShipmentEventRetryJob.cs:150-200`); **không** xoá (A4); **0** dòng `ShpDiscrepancies` (`D-536` AQ4 — `UnmatchedEvent = 5` giữ chỗ, `ShipmentId` giữ NOT NULL; TC-50).

### 5.5 Sửa tay `OverrideStatusAsync`

Khoá `ShipmentOverride` (chờ `LockWaitSeconds`) → đọc `Shipment`; **nếu `Created`** ⇒ lấy **thêm** `ShipmentCreate(tenantId, orderId)` với **cùng** `LockWaitSeconds`, bận ⇒ `eCommerce:Lock:0001` (409) như huỷ (`D-536` AQ1 (4); thứ tự cố định `ShipmentOverride` → `ShipmentCreate`, huỷ chỉ lấy `ShipmentCreate` ⇒ không vòng; TC-46: 0 dòng `manual:*`, 0 ETO, lock giả ghi đúng thứ tự) → UoW transactional (đọc lại `Shipment`) → `Shipment.OverrideStatus(target, reason, nowUtc)` — thứ tự kiểm (`D-541` #3): **(1) đầu tiên** `target ∈ {Delivered, Returned, Cancelled}` ⇒ `0206` (400) — huỷ **chỉ** qua `CancelShipmentAsync` (gọi hãng + `CoTheHuy()`, một vị từ một chỗ `D-518`/`D-532`), vì sửa tay `Created → Cancelled` không gọi hãng ⇒ vận đơn cũ còn sống ở hãng trong khi đường tạo cho `Generation + 1` (SRS §7.1, `D-109` (4)) ⇒ hai vận đơn / hai lần thu COD; **(2)** nguồn hấp thụ ⇒ `0208`; **(3)** chỉ cạnh trực tiếp #1, #3, #4, #5, #7, #8, #9 (không #16) — sai ⇒ `0205`. Đích sửa tay được = {`PickedUp`, `InTransit`, `OutForDelivery`, `DeliveryFailed`, `Redelivery`, `Returning`}. Ca "hãng đã huỷ, mất webhook" lấy lại qua **đối soát** (§5.6 cạnh #2). TC-28 thêm ca `OverrideStatusAsync(Cancelled)` từ `Created` ⇒ `0206`, `Status` giữ `Created`, 0 dòng `manual:*`, 0 ETO (SRS-delta S16); `StatusSource = Manual`, **không** `ConfirmedAtUtc`; chèn `ShipmentEvent(ProviderEventId = "manual:{guid}", Status = Applied)` + outbox `ShipmentStatusChangedEto`; `xmin` lệch ⇒ `0205` (409). `Reason` bắt buộc (≤ 500), audit ABP.

### 5.6 `Shipment.ApplyProviderEvent` (Domain, thứ tự kiểm SRS §3.2)

```csharp
public ProviderEventDecision ApplyProviderEvent(
    ShipmentStatus target, ShipmentStatusSource source,     // Webhook | Reconciliation | Pull; Manual/Command ⇒ ArgumentException
    string? providerStatusCode, DateTime? providerOccurredAtUtc, DateTime receivedAtUtc,
    bool hasCarrierReason, DateTime nowUtc);
// ProviderEventDecision { Kind: Applied | IgnoredStale | PendingConfirmation | Unchanged; FromStatus; ToStatus; SkippedSteps }
//   as-built modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ProviderEventDecision.cs:9-17 (Unchanged = 3, thêm cuối — D-543 Q1)
```

#14 cũ hơn (`providerOccurredAtUtc ?? receivedAtUtc` < `LastProviderEventAtUtc`) ⇒ `IgnoredStale` → **#17 `T == S` ⇒ `Unchanged`** (dòng sự kiện `Applied`, 0 ETO, 0 `Discrepancy`; kể cả `S` hấp thụ — `D-543` Q1) → #11–#13 hấp thụ (`T ≠ S`) ⇒ NÉM `0205` → cạnh trực tiếp/#16 theo `ShipmentDeliveryStateMachine` (bảng đến-được **sinh** từ danh sách cạnh; "tiến" = đến được, **cấm** so số enum) → `T ∈ {Delivered, Returned}` mà `source ≠ Reconciliation` ⇒ `PendingConfirmStatus = T`, `Status` giữ (`PendingConfirmation`); `Reconciliation` ⇒ `Status = T`, `StatusSource = Reconciliation`, `ConfirmedAtUtc = nowUtc`, `PendingConfirmStatus = null` (thoả `CK_ShpShipments_BR004`); `T = DeliveryFailed` thiếu `hasCarrierReason` ⇒ `0205`; đích không đến được ⇒ `0205`. Áp được ⇒ `LastProviderEventAtUtc = max(...)`, `ProviderStatusCode`. Chỉ áp cho `Status ∈ {Created…Returning}`; `Draft`/`Submitting`/`SubmitFailed` ⇒ `0205`. `ShipmentStateMachine` của `SHP-001` **không** đổi.

**Cạnh #2 `Created → Cancelled` do hãng huỷ (đối chiếu `D-541` #3):** thiết kế trên **không** lọc cạnh theo `source` ngoài BR-004 ⇒ `ApplyProviderEvent(Cancelled, Webhook | Reconciliation)` áp được #2 (không qua `CoTheHuy()` — đây là sự thật hãng báo, không phải lệnh huỷ của ta; không gọi hãng; chỉ `ShipmentStatusChangedEto`). Nhưng SRS §3.2 #2 cột "Ai được phép" chỉ ghi "webhook · API nội bộ" ⇒ **lệch** ⇒ SRS-delta **S15** (`ba` thêm "đối soát"); **không** mở đường sửa tay (`Manual` ⇒ `0206`, §5.5). Test: TC-36 bảng mọi cặp có ca `(Created, Cancelled, Reconciliation) ⇒ Applied`.

---

## 6. Worker — cờ `ShippingHub:Workers:Enabled` (`D-534`)

- `ShippingHubWorkersOptions { const string Section = "ShippingHub:Workers"; bool Enabled }` (mặc định C# `false`) ở `ShippingHub.Application`; trong `ShippingHubApplicationModule.ConfigureServices`: `var cauHinh = context.Services.GetConfigurationOrNull(); if (cauHinh is not null) Configure<ShippingHubWorkersOptions>(cauHinh.GetSection(Section));` — không có `IConfiguration` (DI tối giản trong test) ⇒ **không** bind, giữ `Enabled = false` (fail-closed, cùng kết quả khi section vắng) — as-built `ShippingHubApplicationModule.cs:56-60` (khuôn `LoyaltyApplicationModule.cs:35`, khác ở chỗ chịu được cấu hình null).
- **Chỗ sửa:** `ShippingHubApplicationModule.OnApplicationInitializationAsync` (`ShippingHubApplicationModule.cs:52-55`, nay đăng ký `ShipmentSubmitRetryWorker` vô điều kiện) ⇒ đọc `IOptions<ShippingHubWorkersOptions>`: `false` ⇒ **một** log `Warning` ("worker ShippingHub TẮT (`ShippingHub:Workers:Enabled = false`) — không thử lại tạo vận đơn, không đối soát, không nhặt lại sự kiện") rồi `return` (khuôn `LoyaltyApplicationModule.cs:42-53` + log kiểu `Notification`); `true` ⇒ `AddBackgroundWorkerAsync<ShipmentSubmitRetryWorker>()`, `<ShipmentReconcileWorker>()`, `<ShipmentEventRetryWorker>()` trong **cùng** nhánh, **đúng thứ tự** SubmitRetry → Reconcile → EventRetry (as-built `ShippingHubApplicationModule.cs:69-83`, log tắt `:72-78`, đăng ký `:80-82`). Một cờ cho mọi worker, cấp process; không thay Setting/cờ hãng.
- Worker mới: vỏ giờ khuôn `ShipmentSubmitRetryWorker` (`RunOnStart = true`, chu kỳ đọc Setting mỗi nhịp).
- `src/eCommerce.HttpApi.Host/appsettings.Development.json`: thêm `"Workers": { "Enabled": true }` trong khối `ShippingHub` (`:16`); `appsettings.json` **không** khai. Production/Staging `false` tới khi đủ điều kiện `D-534` (4) (gồm `D-xx` R6).
- Test (TC-43, `qa`): 3 ca khuôn `BR023_Workers_*` (`LoyaltyWorkersTests.cs:739`, `:786`, `:794`) + sửa ca `ShippingHubLat2hTests.cs:793-794` đặt cờ `true` tường minh + negative control (bỏ nhánh `if` ⇒ ca "tắt ⇒ 0 worker" đỏ).

---

## 7. Chia việc (đề xuất cho ORCH cắt `W21-2…W21-5`)

| Lát | Nội dung | Migration | Ca test bắt buộc | Ước dòng (trừ migration) |
|---|---|---|---|---|
| `W21-2a` | `Domain.Shared` (2 enum lưu DB, mã `0201`–`0210`, hằng tên index/CHECK/**2 trigger**, Setting mới) + **map HTTP 10 mã ở Host + `TC70` `13 → 23` cùng commit** (`D-539`) + `Domain` (`ShipmentDeliveryStateMachine`, `Shipment.ApplyProviderEvent`/`ConfirmFromReconciliation`/`ClearPendingConfirm`/`OverrideStatus` (tập `0206` gồm `Cancelled`), 3 entity (`ShipmentEvent : Entity<Guid>, IMultiTenant`), masker, `ShipmentEventKeys`, khoá mới) | không | **TC70** (`ShippingHubLat2f2HostTests.cs:222-256`, 23 mã), **ca dải mã `D-512` ⑥ mới** (`01dd`/`02dd`, 0 trùng), enum số đích danh (`ShipmentEventStatus`, `ShipmentDiscrepancyKind`); phần Domain ᴰ của TC-07 (hàm masker), 08 (`Money.Equals`), 09, 10, 11, 28 (gồm `Cancelled`), 34, 35, 36 (bảng mọi cặp, gồm cạnh #2 theo nguồn) | ~550 |
| `W21-2b` | Cấu hình EF 3 bảng + 3 `DbSet` + **migration** + 1 hàm + 2 trigger SQL thô; `PostgreSqlSchemaTests` 135 → 139 + tên đích danh (4 unique, 2 trigger) | **có** (một chủ) | TC-06 (gồm `TRUNCATE` ⇒ `23001`, `DanhDau` qua EF lọt), TC-29 (ca mới nếu thiếu), TC-41, NND đích danh, `DbSetRegistrationTests` | ~350 |
| `W21-2c1` | **Đường vào B1:** cổng verifier + factory + lớp cơ sở (kích thước/IP/token) + `IWebhookTenantResolver` (hằng `host` + chống mơ hồ, `D-536` AQ3) + `ShipmentWebhookReceiver` (B1, bắt `23505` theo tên) + 7 metric (`shared/` + `XC-005` §5.1) | không | TC-02, 03, 07, 13, 14, 15, 16, 25, **49**, **51**, test kiến trúc §2.3 | ~400 |
| `W21-2c2` | **Xử lý B2:** `ShipmentEventProcessor` (bước 0 đọc trước + khoá `shipment-create` chờ 0 khi `Created` — `D-536` AQ1 (2); bước 1–9; tenant của dòng §2.3) + `CarrierStatusMapper` + `ShipmentDiscrepancyWriter` + 4 ETO `INotificationEvent` + `ShipmentEtoFactory` | không | TC-01, 04, 09, 10, 11, 12 (bước nhặt lại gọi thẳng `ProcessAsync`), 17 (`Rejected` + `0210`), 22, 26, 34, 35, 36, **44** (+ negative control bỏ nhánh khoá ⇒ đỏ), **47**, **48 (a)**, **52**; phần B2 của TC-42 | ~500 |
| `W21-2d0` (✅ `D-545` Q13, commit `8bbc6b71`) | 3 hằng `ShippingHubConsts.CheckNames` + `HasCheckConstraint` ×3 khối `ShipmentDiscrepancy` (SQL đúng chữ `D-544`, §4) + **migration** `Added_ShippingHub_DiscrepancyChecks` (§4.2) + `ShipmentDiscrepancyFoundEto.ActualCurrency` ở **cuối** lớp + `ShipmentEtoFactory.DiscrepancyFound` chép `ActualCurrency` (§3.3). Điểm xanh + commit **trước** khi mở `W21-2d` | **có** (một chủ; `pg_dump` `artifacts/pg-dump/N252-W21-2d0.dump`) | theo `D-545` ⑥: `PostgreSqlShippingHubShp002SchemaTests` liệt kê đích danh 3 CHECK; `INSERT` SQL thô `Kind = 0` + `ActualStatus NULL` ⇒ `23514` đúng tên, `Kind = 2` + `NULL` ⇒ `23514`, `Kind = 4` + `NULL` ⇒ ghi được, `ActualCurrency = 'vnd'` ⇒ `23514`, `ActualAmount` có + `ActualCurrency NULL` ⇒ `23514`; reflection ETO (`D-536` AQ2 (2)) `ActualCurrency` → cột; `Factory_DiscrepancyFound_sao_chep_dung_cot_cua_dong_lech` khẳng định `ActualCurrency`; NC bỏ một `HasCheckConstraint` ⇒ đỏ → khôi phục xanh. 0 TC đổi lát trong bảng phủ dưới | ~100 |
| `W21-2d` (✅ commit `938239a0` — unit 4879 → 4935, integration 285 → 330, NC-43…54; `D-546`) | `IShippingCarrierStatusReader` + `TryGetStatusReader` + `CarrierShipmentStatusResult.Reason` (cờ bộ nhớ, `D-546` (1)) + `ShipmentReconciler` (khoá do bên gọi giữ; bắt `23505` `UX_ShpShipmentEvents_…` theo tên — lớp hai `D-540` (A)(3)) + enum `ShipmentReconcileOutcome` **0…6** (gồm `NotEligible = 6` — S25) + `ReconcileResultDto` (`D-540` (B)) + vị từ "đủ điều kiện đối soát" dùng chung job/đường tay (§5.3 bước 1b) + 2 job + 2 worker + `ShippingHubWorkersOptions` + sửa `OnApplicationInitializationAsync` + `appsettings.Development.json` | không | TC-05, 08, 18, 19, 20, 21, 27, 30, 31, 33, 38, 40, 42, 43, **50**; phần job của TC-39, **45**, **53** ((a) khoá guard job có tenant; (e) ở mức `ShipmentReconciler` ⇒ `Unchanged` + `IsReplay = true`); ca reflection `ShipmentReconcileOutcome` 0…6; job chỉ chọn vận đơn đủ điều kiện (vận đơn `Draft`/`SubmitFailed`/hấp thụ có sẵn ⇒ 0 gọi reader); negative control bỏ `catch` theo tên ⇒ TC-53 (e) đỏ | ~600 |
| `W21-2e` | 8 method app service (`TriggerReconcileAsync` tiền điều kiện bước 1b ⇒ `NotEligible` (S25) **trước** khoá/guard + guard `shipping:reconcile-manual:{ProviderCode}` + mọi nhánh `IdempotencyOutcome` — `D-540` (A); `OverrideStatusAsync` lấy thêm `ShipmentCreate` khi `Created` — `D-536` AQ1 (4); `ShipmentEventDto` đủ 6 trường bắt buộc, cấm `RawPayloadMasked`/`SourceIp`) + action `ShipmentController` (+ `[UnitOfWork(isTransactional: false)]` ở reconcile) + 7 quyền + `TC02b` 8 → 15 + ma trận 200/401/403 + `pnpm spec:snapshot`/`gen:api` | không | TC-23 (phần `[Authorize]` cấp class; `[AllowAnonymous]` webhook = 0 tới P10 — §1.3), 24, 28 (đường app service, ca `Cancelled`), 39, **45** (đường tay `Outcome = Busy`, 0 bản ghi guard), **46**, **48 (b)**, **53** (`RunId` `man:…` + (c) bấm hai lần cùng phút ⇒ `IsReplay = true` + (d) hai vận đơn cùng phút ⇒ cả hai chạy thật + (e) qua `TriggerReconcileAsync` + ca S25: chưa có mã hãng ⇒ `NotEligible`, 0 bản ghi guard, 0 gọi reader, đếm giữ; đã hấp thụ ⇒ cùng kết quả); ca integration **`Q14_CarrierFailed_HapThuGiuaChung_…`** (`D-547` (4) giao tệp `ShippingHubW212dHostTests.cs`; **as-built ở `test/eCommerce.IntegrationTests/ShippingHubW212eHostTests.cs`**): reader giả, trong `GetStatusAsync` đưa vận đơn sang `Delivered` (UoW riêng) rồi trả `Failure`/`NotFound`, vận đơn đặt sẵn `ReconcileAttemptCount = MaxReconcileAttempts − 1` ⇒ `Outcome = CarrierFailed`, `FailureCode` = mã đã che, `Status = Delivered`, `ReconcileAttemptCount` giữ, `FailureReason` giữ, **0** `Discrepancy(StuckInTransit)`, `shipping_reconcile_failed_total` **+1**; đồng bộ UoW controller↔app service, ma trận quyền; negative control bỏ `shipmentId` khỏi value ⇒ TC-53 (d) đỏ; negative control bỏ bước 1b ⇒ ca S25 đỏ — tín hiệu đỏ **duy nhất** = số bản ghi guard `shipping:reconcile-manual:*` **≠ 0** (kèm: lần bấm thứ hai cùng phút `IsReplay = true`); "reader 0 lần gọi" là điều kiện cần nhưng **không** đổi màu khi bỏ 1b (reconciler tự kiểm vị từ ở `ShipmentReconciler.cs:116-123`) ⇒ không dùng làm tín hiệu đỏ; negative control bỏ điều kiện `if (shipment.CoTheDoiSoat())` (`ShipmentReconciler.cs:217`) ⇒ ca Q14 đỏ (đếm tăng + có `StuckInTransit`) | ~600 |
| `W21-3` (fe) | Theo `D-537`: **chỉ** `apps/admin-web/components/shipping/OrderShipmentPanel.tsx` + `apps/admin-web/lib/shipping.ts` (hàm thuần nhãn) + khoá i18n `vi.json`/`en.json`: (i) nhãn `ShipmentDto.statusSource` (5 nhãn SRS §10, giá trị lạ ⇒ trung lập); (ii) timeline **chỉ đọc** từ `GetEventsAsync` (Timeline primitive sẵn có, **không** sửa `packages/ui`; `PendingConfirmation` "chờ đối soát xác nhận", `IgnoredStale` "Tin cũ", `Rejected` kèm mã; chưa có mã hãng ⇒ không gọi; lỗi tải không sập panel). `ShipmentDto` **không** đổi; `ShipmentEventDto` đủ 6 trường (W21-2e). Nút đối soát/sửa tay, màn lệch, màn ánh xạ, liệt kê `Unmatched` = nợ `WEB-001` | không | Vitest nhãn nguồn (5 + lạ), nhãn dòng timeline theo `Status`, 3 trạng thái loading/empty/error; ca reflection `D-520` (ii) xanh; `pnpm lint/typecheck/test/build`; `gen:api` không đổi `schema.d.ts` sau commit | ≤ ~300 |
| `W21-4` (qa/rev) | Integration PostgreSQL TC-02/03/06/12/21/22/29/33/38/40/41/42; negative control trigger + cờ worker + bắt theo tên index + **nhánh khoá TC-44**; `rev` | không | toàn bộ **53** TC (TC-32/TC-37 chờ consumer Sales — đánh dấu) | — |
| `W21-5` (ops) | runbook deploy WP-21 (tệp mới cạnh `docs/ops/SHP-001-deploy.md`) + sửa `SHP-001-deploy.md` §2/§4 theo `D-534`, trích `D-535`; cờ Production `false`; `pg_dump` + DbMigrator; checklist P10/P4/R6 | không | `-DayDu` (G6 trên Linux CI) | — |

Điểm xanh: cuối mỗi lát `dotnet build --no-incremental` 0 warning mới + `dotnet test` số ca tăng; `W21-2b` thêm DbMigrator + kiểm DB thật. Thứ tự: `2a → 2b → 2c1 → 2c2 → 2d0 → 2d → 2e → 3 → 4 → 5`; `2d0` (migration riêng, `D-545`) phải xanh + commit trước `2d` — không cắt giữa migration (`CLAUDE.md` §4); S25 phải qua `ba` + DOCREV kiểm nhanh **trước** `2e` (`D-542` (4)(b)); `2c1`/`2c2`/`2d` cần bảng (`2b`); `2c2` cần receiver (`2c1`) cho TC đầu-cuối; `2e` cần `2c2`/`2d`. **Lý do tách `2c`:** cộng TC-44/47/48 (a)/49/51/52 và khoá bước 0 vào lát ~600 cũ ⇒ vượt ~600 dòng; ranh giới tách = B1 (đường HTTP, không khoá) | B2 (sau ACK, có khoá).

**Bảng phủ 53 TC — lát mà TC xanh đủ** (ᴰ = phần Domain chạy trước ở `W21-2a`; không TC nào đặt trước lát có code nó cần):

| Lát | TC xanh đủ |
|---|---|
| `W21-2b` | 06, 29, 41 |
| `W21-2c1` | 02, 03, 07ᴰ, 13, 14, 15, 16, 25, 49, 51 |
| `W21-2c2` | 01, 04, 09ᴰ, 10ᴰ, 11ᴰ, 12, 17, 22, 26, 34ᴰ, 35ᴰ, 36ᴰ, 44, 47, 52 |
| `W21-2d` | 05, 08ᴰ, 18, 19 (phần "0 đơn đóng" đã có ở TC-04), 20, 21, 27, 30, 31 (chạy TC-01 + TC-05), 33, 38, 40, 42, 43, 50 |
| `W21-2e` | 23, 24, 28ᴰ, 39, 45, 46, 48, 53 |
| `W21-4` | 32, 37 — chờ consumer Sales (đánh dấu, không chặn) |

Đếm: 3 + 10 + 15 + 15 + 8 + 2 = **53** — 0 mồ côi, 0 trùng.

**Việc đầu tiên của `be` ở từng lát (chỗ arch chưa đối chiếu với code):**

| Lát | Việc đo trước khi dựa vào |
|---|---|
| `W21-2a` | Test dải mã `D-512` ⑥ **chưa từng dựng** ⇒ **thêm mới** (không nới test cũ); TC70 có thật ở `ShippingHubLat2f2HostTests.cs:222-256` ⇒ sửa `13 → 23` + `mong` cùng commit thêm hằng (`D-539`). Ghi `file:dòng` ca mới vào handover |
| `W21-2a` | Masker shipping: dựng riêng (không gọi `PaymentTransaction.MaskSensitiveData` — hàm đó **không** che SĐT/email, §5.1 bước 3); chốt tập mẫu theo BR-006 SRS trước khi viết TC-07 |
| `W21-2c1` | `ITenantStore` (ABP, ngoài chỉ mục codegraph): xác nhận `ShippingHub.Application` đã tham chiếu gói chứa `Volo.Abp.MultiTenancy.ITenantStore` (không thêm `ProjectReference` mới — B2) và chữ ký `FindAsync(string name)` + trường hoạt động của `TenantConfiguration` ở ABP 10.7 |
| `W21-2e` | ABP entity history cho audit ánh xạ (`UpsertStatusMappingAsync`/`ApproveStatusMappingAsync`): xác nhận `CarrierStatusMapping` được bật theo dõi thay đổi hoặc ghi audit tường minh |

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
| R9 | Webhook ghi vận đơn `Created` trong lúc huỷ (ràng buộc `SHP-001-arch` §5.2 / `shp-001` §8.2 #6) | **Đã đóng — `D-536` AQ1:** B2/B3/sửa tay lấy `shipment-create` khi `Created` (§5.2 bước 0, §5.3, §5.5), thứ tự khoá cố định §3.5; TC-44…TC-47 + negative control |

---

## 9. SRS-delta và câu hỏi

### 9.1 SRS-delta (BA sửa — arch **không** sửa SRS)

> **Trạng thái: S1–S13 đã áp ở `shp-002` v0.4.5** (commit `5d7dea4c`, kèm `D-536`/`D-537`, TC-44…TC-53) — giữ làm vết. **Vòng 3: S14–S24 đã áp ở `shp-002` v0.4.7** (commit `a86ea0db`, bảng thứ hai) — giữ làm vết như S1–S13. Arch **chỉ liệt kê**, không sửa SRS. `D-539` 0 SRS-delta.

| # | Mục SRS | Sửa (đã áp v0.4.5) |
|---|---|---|
| S1 | §0.1 D7, §8.2 #5/#6 | Theo `D-536` AQ1: B1 không khoá; B2 + đối soát lấy khoá `shipment-create` (chờ 0, đọc lại trong khoá) khi vận đơn `Created`, bận ⇒ giữ `Received`/nhịp sau, không tăng đếm; sửa tay chờ `LockWaitSeconds` |
| S2 | §6.1 `IShipmentRepository.TryApplyTransitionAsync` | Không cần: đổi trạng thái qua entity + `xmin` (khuôn `ShipmentSubmitPipeline.cs:75-90`); `xmin` lệch ⇒ `0205` — tương đương `UPDATE … WHERE Status = @expected` + `RowVersion` |
| S3 | §6.1 bảng "Interface (webhook)" | `IShipmentWebhookVerifier` + factory ở `ShippingHub.Domain`; receiver/processor ở `Application`, **không** ở Contracts tới khi P10 (§2.3) |
| S4 | §4.1 sơ đồ ("không tìm thấy ⇒ Unmatched") vs A4 | Theo A4: giữ `Received`, không tăng `AttemptCount`; `Unmatched` khi quá `UnmatchedEventWarnMinutes` (job) |
| S5 | §6.3 khối cấu hình | Ngưỡng ⇒ ABP Setting `ShippingHub.*` (tên ở §3.5); `TimeoutSeconds`/`MaxRetries` theo hãng ⇒ dùng Setting `CallTimeoutSeconds`/`MaxRetries` đã có; `StatusApiBaseUrl` ⇒ `BaseUrl` + `StatusPath`; `HashToken`/`HasSignature` dưới `Providers:{code}:Webhook`; `IpAllowlist` = Setting `ShippingHub.WebhookIpAllowlist.{code}` |
| S6 | §7.1 `ShipmentReturnedEto` | "như trên" = trường `ShipmentStatusChangedEto` + `ReturnedAtUtc` (không COD); `DeliveredAtUtc`/`ReturnedAtUtc` = `ConfirmedAtUtc`; `FromStatus` không có cột (`D-536` AQ2) |
| S7 | §5.2 `ShpDiscrepancies.Kind = UnmatchedEvent` | `D-536` AQ4: `5` giữ chỗ, v1 không ghi; `ShipmentId` giữ NOT NULL |
| S8 | §12 "Payload sai định dạng … giữ `RawPayloadMasked`" | Không có dòng (Post-Condition §1); log `Warning` chỉ kèm độ dài + hash, không payload |
| S9 | §6.1, §7.3 | Thêm cổng tuỳ chọn `IShippingCarrierStatusReader` + `CarrierShipmentStatusResult` + `TryGetStatusReader` (§3.4); `IShipmentStatusReconciler` = class nội bộ `ShipmentReconciler` |
| S10 | §7.3 khoá job đối soát; `TriggerReconcileAsync` | value guard = `{tenant|host}:{runId}`; `RunId` đường tay = `"man:" + yyyyMMddHHmm` (≤ 40) |
| S11 | §5.2 `EffectiveFrom`/`EffectiveTo` | So với ngày UTC của thời điểm sự kiện; đọc dòng dùng chung (`TenantId NULL`) bằng `ICurrentTenant.Change(null)`, tenant ưu tiên |
| S12 | §7.1 ghi chú cơ chế | Khuôn as-built `onUnitOfWorkComplete: true, useOutbox: true` (`ShipmentSubmitPipeline.cs:185`) thay `onUnitOfWorkComplete: false` |
| S13 | §5.2 `ShpShipmentEvents` | Không có `ShipmentId`/`ClientOrderCode` ⇒ `GetEventsAsync` lọc theo `(ProviderCode, ProviderTrackingCode)` của vận đơn; webhook không kèm mã hãng (§5.2 `ClientOrderCode` "tra theo cột này") chưa có đường — ghi giới hạn hoặc thêm cột |

**Vòng 3 — SRS-delta (đã áp ở `shp-002` v0.4.7, commit `a86ea0db`):**

| # | Mục SRS | Sửa (đã áp v0.4.7) | Nguồn |
|---|---|---|---|
| S14 | §3.3 dòng `Received → Rejected`; §12 (:955, mã lạ); TC-17 | thêm lý do "hoặc không ánh xạ được `ProviderStatusCode` (`FailureCode = 0210`)"; §12 thêm "dòng sự kiện `Rejected` (`0210`)"; TC-17 kỳ vọng thêm `Status = Rejected`, `FailureCode = 0210` | `D-541` #9, docrev #9 |
| S15 | §3.2 #2 cột "Ai được phép" | thêm "đối soát" (hãng huỷ, mất webhook ⇒ lấy lại qua `Source = Reconciliation`; arch §5.6) — **không** thêm sửa tay | `D-541` #3 |
| S16 | §6.2 dòng `0206`; §10 hộp thoại "Sửa trạng thái"; TC-28 | `0206` thêm "hoặc `Cancelled` (huỷ chỉ qua `CancelShipmentAsync`)"; hộp thoại ẩn thêm `Cancelled`; TC-28 thêm ca `OverrideStatusAsync(Cancelled)` từ `Created` ⇒ `0206`, `Status` giữ `Created`, 0 dòng `manual:*`, 0 ETO | `D-541` #3, docrev #3 |
| S17 | BR-002 | thêm "đường tay `TriggerReconcileAsync`" vào danh sách biên vào (guard + unique index) | `D-540` |
| S18 | §6.1 bảng method + hợp đồng | khai `ReconcileResultDto` (7 trường) + enum `ShipmentReconcileOutcome` 0…5 như arch §3.1; ghi chú `TriggerReconcileAsync`: bận ⇒ `Busy`, trùng phút ⇒ `IsReplay = true`, `xmin` lệch ⇒ NÉM `0205` (409) | `D-540` (B), docrev #5 |
| S19 | §7.3 bảng khoá idempotency | tách dòng **đường tay** riêng: scope `shipping:reconcile-manual:{ProviderCode}`, value `{tenant\|host}:{shipmentId:N}:{runId}` (dòng "Job đối soát" hiện gộp `man:` vào khoá job không có `shipmentId`) | `D-540` (A)(1), docrev #2 |
| S20 | §6.2 dòng `0204`; §12 | `0204` thêm "đối soát: hãng trả không tìm thấy vận đơn (`ReconcileResultDto.FailureCode`, `Outcome = CarrierFailed`, tính vào `ReconcileAttemptCount`)" — lựa chọn của arch §5.3 cho nhánh `Found = false` | arch §5.3 (trong phạm vi `D-540` (B)) |
| S21 | §8.2 + bảng khoá phân tán | thứ tự khoá đường tay: `shipment-create` (chờ 0, chỉ khi `Created`) → khoá guard `shipping:reconcile-manual:*` | `D-540` (A)(1) |
| S22 | TC-45 cột kết quả | đường tay = `Outcome = Busy`, **0** bản ghi guard, 0 gọi hãng (thay "outcome đã có") | `D-540`, docrev #5 |
| S23 | TC-53 | thêm (c) bấm hai lần cùng phút cùng vận đơn ⇒ lần 2 `IsReplay = true`, 0 gọi hãng lần 2, 0 dòng sự kiện mới; (d) hai vận đơn cùng phút ⇒ cả hai đối soát thật; (e) chèn sẵn dòng `reconcile:man:…` rồi gọi (guard giả rỗng) ⇒ `Unchanged` + `IsReplay = true`, không `500` | `D-540` ⑥, docrev #2 |
| S24 | §5.2 trigger; §8.1 #2; TC-06 | hai trigger một hàm (`TR_ShpShipmentEvents_AppendOnly` ROW `UPDATE OR DELETE` + `TR_ShpShipmentEvents_NoTruncate` STATEMENT `TRUNCATE`); TC-06 thêm ca `TRUNCATE` ⇒ `23001` và ca `DanhDau` qua EF lọt / đổi cột payload ⇒ `23001` | `D-541` #10 ⑥, docrev #10 |

**Vòng 4 — SRS-delta (✅ đã áp ở `shp-002` v0.4.10; DOCREV kiểm nhanh vòng 6 — [`SHP-002-docreview.md`](../../reviews/SHP-002-docreview.md), `DOC-OK`; `D-542` (4)(b)/(e)). Giữ bảng làm vết như S1–S24:**

| # | Mục SRS | Sửa | Nguồn |
|---|---|---|---|
| S25 | §6.1 bảng method dòng `TriggerReconcileAsync` (:580) + ghi chú `ReconcileResultDto`/`ShipmentReconcileOutcome` (:588-591); TC-53 (:1097); tuỳ chọn §10 nút "Đối soát ngay" (:915) | (1) dòng `TriggerReconcileAsync` thêm tiền điều kiện: vận đơn **chưa có mã hãng** (`Draft`/`Submitting`/`SubmitFailed`) **hoặc** **đã hấp thụ** (`Delivered`/`Returned`/`Cancelled`) ⇒ `Outcome = NotEligible`, kiểm **trước** khoá `shipment-create` và guard: 0 bản ghi guard, 0 gọi hãng, `ReconcileAttemptCount`/`LastReconciledAtUtc` không đổi, `RunId = null`; tập "đủ điều kiện" **trùng** tập lọc của job đối soát; (2) ghi chú enum thêm `NotEligible = 6` (cuối dải, DTO-only) + `Status` "(… / `NotEligible` ⇒ trạng thái hiện có)", `RunId` "`null` khi `Busy` hoặc `NotEligible`"; (3) TC-53 thêm (f) `TriggerReconcileAsync` trên vận đơn `Draft`/`SubmitFailed` (mã hãng `null`) ⇒ `NotEligible`, 0 bản ghi guard, reader giả 0 lần gọi, đếm giữ; (g) trên vận đơn `Delivered`/`Returned`/`Cancelled` ⇒ cùng kỳ vọng; (4) tuỳ chọn §10: nút "Đối soát ngay" vô hiệu thêm khi **chưa có mã hãng** (FE thuộc `WEB-001`) | `D-542` (4)(b) #18 — arch chọn outcome (§5.3 bước 1b, bảng outcome) |

**Vì sao chọn outcome (b), không chọn mã lỗi `02xx` mới (a) cho S25:** (1) **cùng loại** với `NotSupported` đã có (`D-540` (B)): "không đối soát được vận đơn này lúc này, 0 dữ liệu đổi" là **kết quả** của lệnh, không phải lỗi hệ thống — job và đường tay giữ một bộ từ vựng kết cục; (2) **một** giá trị cho hai ca (chưa có mã / đã hấp thụ) ⇒ không phải xếp ưu tiên khi trùng (vd `Cancelled` từ `Draft` vừa hấp thụ vừa không có mã); FE phân biệt bằng `Status` có sẵn trong DTO; (3) mã có sẵn **không** phủ đủ: `0208 ShipmentAlreadyTerminal` hợp ca hấp thụ nhưng **không** có mã đúng nghĩa cho "chưa có mã hãng" (`0204` = nội bộ/500, `0205` = chuyển trạng thái sai) ⇒ (a) buộc thêm mã cuối dải + hàng map Host + TC70 `23 → 24` + hằng (`D-539`) và trộn hai cơ chế cho một tiền điều kiện; (4) (b) **không** chạm tiền/tồn/bất biến lưu DB (enum chỉ DTO/OpenAPI, thêm ở cuối — `D-17`), không cần `D-xx` mới (quyền chọn đã giao `arch` ở `D-542` (4)(b)). **Không** im lặng: giá trị riêng, khác `Unchanged` (điều `D-542` cấm). **Đường lùi:** trước `W21-2e` merge — đổi sang (a) chỉ là sửa tài liệu + một nhánh trong `TriggerReconcileAsync`; sau khi FE dùng — giá trị `6` giữ số, ngừng trả (enum chỉ thêm cuối).
**Hệ quả lát:** `W21-2d` (✅ commit `938239a0`) — enum `0…6`, ca reflection `0…6`, vị từ "đủ điều kiện" một nguồn cho truy vấn job; `W21-2e` (✅ `d6b6d55a` + NC-55) — bước 1b + ca TC-53 (f)/(g) + negative control bỏ bước 1b ⇒ đỏ (tín hiệu = bản ghi guard ≠ 0 — §7); `pnpm spec:snapshot`/`gen:api` (enum OpenAPI thêm `6`); **0** đổi Host/TC70/quyền/metric.

### 9.2 Câu hỏi mở

**Không còn câu mở.** `SHP-002-AQ1`…`AQ5` **đã đóng — `D-536`/`D-537`** (TẠM CHỐT, DEC uỷ quyền):

| Mã | Đóng bởi | Áp ở |
|---|---|---|
| `SHP-002-AQ1` | `D-536` AQ1 (a): B1 không khoá; B2/B3 chờ 0, sửa tay chờ `LockWaitSeconds`, chỉ khi `Created` | §3.1, §3.5, §5.2 bước 0, §5.3, §5.5, §8 R9 |
| `SHP-002-AQ2` | `D-536` AQ2 (a): 4 ETO `INotificationEvent`, không `IEventCoverageProbe`, ngoại lệ duy nhất `FromStatus` | §3.3 |
| `SHP-002-AQ3` | `D-536` AQ3 (a): mã dành riêng `host`, tenant trùng tên ⇒ `0207` | §2.2, §3.2 |
| `SHP-002-AQ4` | `D-536` AQ4 (a): 0 `Discrepancy` cho sự kiện không khớp, `UnmatchedEvent = 5` giữ chỗ | §2.2, §5.4 |
| `SHP-002-AQ5` | `D-537` (a) thu hẹp: chỉ `OrderShipmentPanel.tsx` + lib/i18n; còn lại nợ `WEB-001` | §3.1, §7 `W21-3` |
| docrev arch #1 | `D-539`: map 10 mã, TC70 `13 → 23`, ca dải mới — `W21-2a` | §1.1, §2.2, §3.5, §7 |
| docrev arch #2, #5 | `D-540`: guard đường tay + lớp hai `23505`; `ReconcileResultDto` + `ShipmentReconcileOutcome` | §3.1, §3.5, §5.3, §7, §9.1 S17–S23 |
| docrev arch #3, #9, #10, #12 | `D-541`: `Cancelled` ⇒ `0206`; `Rejected` + `0210`; 2 trigger 1 hàm; `Entity<Guid>, IMultiTenant` | §2.2, §4, §5.2, §5.5, §5.6, §9.1 S14–S16, S24 |
| docrev arch #7 | `D-538`: đường bắt kịp mọi consumer | §1.3, §3.3 |
| docrev arch #18 (vòng 4) | `D-542` (4)(b) giao `arch` chọn ⇒ outcome `NotEligible = 6` | §3.1, §5.3 bước 1b + bảng outcome, §7, §9.1 S25 |
| SRS §15.1 Q12 (vòng 4) | `D-545` Q12: giữ as-built, điều kiện ca hợp đồng "parse thân đã che" gắn WP verifier thật đầu tiên | §5.2 bước 6 |
| SRS §15.1 Q13 (vòng 4) | `D-545` Q13: giữ `D-544`, lát `W21-2d0` (3 CHECK + ETO `ActualCurrency` + migration) | §3.3, §4, §4.2, §7 |
| SRS §15.1 Q14 (vòng 6) — docrev vòng 6 #41 | `D-547` (a): gọi hãng thất bại trên vận đơn hấp thụ giữa chừng ⇒ giữ as-built `CarrierFailed`, không đếm, metric vẫn phát; `NotEligible` muộn chỉ ở nhánh thành công | §5.3 (thứ tự ưu tiên, hàng `NotEligible`, hàng `CarrierFailed`), §7 `W21-2e` |

Vòng 3 **không** thêm câu mở: nhánh `Found = false` arch chọn `CarrierFailed` trong phạm vi `D-540` (B) (§5.3); `xmin` lệch ở đường tay là NÉM theo E7 có sẵn (không phải outcome).

---

## 10. Tự kiểm

- Mọi bảng ghi module chủ `ShippingHub`; mọi hợp đồng mới có bên gọi: 8 method → FE/`ShipmentController`; verifier → receiver; reader → `ShipmentReconciler`; receiver/processor → test + job nhặt lại; ETO → outbox (0 consumer trong WP — nợ có chủ).
- Mỗi thay đổi schema có kế hoạch + đường lùi (§4.1); `ShpShipments` 0 đổi.
- Tên index/CHECK/trigger ≤ 63 ký tự (đếm ở §4).
- Vòng 2 đã đối chiếu: `eCommerceMetricTags.Allowed` có `kind`/`from`/`to` (§3.5); tập mẫu `PaymentTransaction.MaskSensitiveData` (§5.1 bước 3 — không che SĐT/email). Còn **chưa đối chiếu** (test dải mã `D-512` ⑥, `ITenantStore`, ABP entity history) ⇒ thành việc đầu tiên của `be` theo lát (§7, bảng "Việc đầu tiên").
- `D-536`/`D-537` phản ánh đủ: khoá §5.2/§5.3/§5.5, ETO §3.3, `host` §3.2, `Unmatched` §5.4, FE §7; 0 câu mở.
- **Vòng 3:** đóng docrev arch vòng 1 #1–#16 (#15/#16 ở `SHP-001-arch.md` vòng 10). Đối chiếu code N247: `ShippingHubLat2f2HostTests.cs:222-256` (TC70, `:229` = 13), `eCommerceHttpApiHostModule.cs:540-552` (13 dòng map), `ShipmentFailureMapper.cs:27-31`, `ShipmentAppService.cs:44`, `:134-138`, `:307-435`, `IdempotencyGuard.cs:82-167`, `ShipmentSubmitRetryJob.cs:121-171`, `ShipmentEnums.cs:43-50`. Số "8 method / 7 quyền" thống nhất ở §1.2, §2.2, §3.1, §10; `ProviderEventId` đối soát ≤ 59; tên 2 trigger 31 ký tự (≤ 63). Bảng phủ §7 = 53 TC. Mục ⬜ = kế hoạch, chưa có code.
- **Vòng 4 (N252) — ảnh chụp lúc viết, trước lát `W21-2d0` (lịch sử; trạng thái hiện hành ở §3.3, §4, §4.2, §7):** đối chiếu code bằng `codegraph_explore` + `Read`: `ShipmentEventProcessor.cs:208-225`, `:238-246`, `:255-267`, `:274-296`, `:334-354`, `:416-427`, `:430-445`, `:450-478`; `ShipmentDiscrepancyWriter.cs:96`, `:127-138`; `ShipmentDeliveryEtos.cs:97-115` (0 thuộc tính `ActualCurrency`); `ProviderEventDecision.cs:9-17`; `ShipmentWebhookReceiver.cs:100-102`; `ShippingHubConsts.cs:144-163` (0 CHECK `ShpDiscrepancies`); `ShipmentDeliveryStateMachine.cs:41-65`; `Shipment.cs:177-194`; migration `20261214041701` có cột `ActualStatus`/`ActualCurrency` nullable. Tên 3 CHECK 32 · 34 · 41 ký tự (≤ 63). `ShipmentReconcileOutcome`/`ReconcileResultDto`/`TriggerReconcileAsync` **chưa có** trong code (⬜). Câu mở mới: 0.
- **Vòng 5 (N253) — đối chiếu as-built `W21-2d` (commit `938239a0`) bằng `codegraph_explore` + `Read`:** `CarrierShipmentStatusResult.cs:25-28`, `:40`, `:75-76`, `:95-96`; `ShipmentReconciler.cs:221-225`, `:254`, `:267-274`, `:324`, `:345-353`, `:359-382`, `:407`, `:420-427`, `:436-440`, `:509-518`; `ShipmentReconcileJob.cs:199-213`, `:286-288`, `:311-340`; `ShipmentEventRetryJob.cs:33`, `:150-200`; `ShippingHubApplicationModule.cs:56-60`, `:80-82`; `ShipmentEnums.cs:77`. 0 schema đổi, 0 hợp đồng mới ngoài `D-546` (1) (tham số cuối có mặc định — không phá vỡ). Câu mở mới: 0. Ghi chú cho `be` (không chặn): XML doc `CarrierShipmentStatusResult.cs:8` còn câu 📌 "hợp đồng KHÔNG có trường lý do" — lệch `D-546` (1), sửa ở lát code kế.
- **Vòng 6 (N254) — chỉ chữ, 0 đổi thiết kế/schema/hợp đồng; đối chiếu as-built bằng `codegraph_explore` + `Read`:** `ShipmentReconciler.cs:116-123` (vị từ đầu, `NotEligible` trước `TryGetStatusReader` `:128`), `:211-230` (`RecordFailureAsync`: `if (shipment.CoTheDoiSoat())` `:216`), `:240` (`OnReconcileFailed` vô điều kiện), `:249-251` (log nhánh `else` — `be` tách câu ở `W21-2e`, `D-547` (3)), `:254`, `:305-315` (`NotEligible` muộn sau gọi hãng thành công); `ShipmentReconcileJob.cs:164-169` (lọc `ActiveStatuses` + mã khác `null`/`""`), `:283-288`; `ShipmentDeliveryStateMachine.cs:45-49` (`Active`), `:55` (`ActiveStatuses`), `:71` (`IsActive`), `:77-78` (`IsReconcileEligible`); `Shipment.cs:387` (`CoTheDoiSoat`). Câu mở mới: 0.
- **Vòng 7 (N255) — chỉ chữ, 0 đổi thiết kế/schema/hợp đồng; mốc HEAD `7c078796` đo bằng `codegraph_explore` + `Read` (bullet vòng 3–6 trên là lịch sử, mốc cũ giữ nguyên):** `ShipmentReconciler.cs:116-123` (vị từ đầu, không đổi), `:216-228` (`RecordFailureAsync`: `if (shipment.CoTheDoiSoat())` `:217`, trần `:223-227`), `:242` (`OnReconcileFailed`), `:255-261` (log nhánh `D-547`), `:263` (`return … CarrierFailed`), `:276-283` (lớp hai `23505`), `:314-324` (`NotEligible` muộn), `:333` (`hasCarrierReason`), `:354-362` (`mapped is null`), `:368-376`/`:372-376` (`ApplyProviderEvent` + catch `0205`), `:372-391` (`WebhookOnly`), `:416` (`CompleteAsync`), `:429-436` (`webhook_missing`), `:445-449` (outcome), `:518-527` (`BuildPayloadJson`); `ShipmentEnums.cs:83` (`NotEligible = 6`); `ShipmentManualReconcileService.cs:59-104` (`TriggerAsync`), `:70-77` (bước 1b); `ShippingHubLockKeys.cs:47-49` (`DiscrepancyResolve`); `ShipmentDeliveryAdminService.cs:163-179` (khoá Resolve đứng một mình); `ShipmentReconcileJob.cs` +1 dòng sau `using` mới ở `:5` (`:165-170`, `:200-214`, `:284-285`, `:287-289`, `:312-341`); `CarrierShipmentStatusResult.cs` +1 dòng sau XML doc `:8-9` (`:26-29`, `:41`, `:76-77`, `:96-97`). Ca: `Q14_CarrierFailed_HapThuGiuaChung_D547__…` `ShippingHubW212eHostTests.cs:703`; `TC53_fg_…` `ShippingHubW212eTests.cs:444`, `:485`, `:505`, `:526`. Còn mở (không đổi thiết kế): NC Q14 bỏ `if (shipment.CoTheDoiSoat())`, NC bỏ `shipmentId` khỏi value (TC-53 (d)), ca `NotEligible` muộn ở đường tay (`qa` · `W21-4`). Câu mở mới: 0.
- 0 sơ đồ Mermaid trong tệp này.

# Triển khai `SHP-002` — webhook trạng thái vận đơn, đối soát, sổ sự kiện, ánh xạ trạng thái hãng (module `ShippingHub`: 3 bảng mới + 2 trigger append-only, 8 endpoint quản trị, 3 worker sau cờ)

> Phiên `N258` (hàng `W21-5`, `dong-wp` đóng WP-21) · nhánh `feat/gd3-wp21-webhook-van-don` → `tich-hop/gd3-2` · 15/12/2026. Cập nhật `N259`: G6 xanh ở head `3ceaa047` (run `49420760023`, §5).
> Quyết định liên quan: `D-533`…`D-553` (nhất là `D-534` cờ worker, `D-535`, `D-536`, `D-539`…`D-541`, `D-544`/`D-545` migration, `D-549`…`D-553`); kế thừa điểm chặn `SHP-001` (`docs/ops/SHP-001-deploy.md` §1.1 R1–R9).
> Tài liệu này chỉ mô tả **vận hành**; thiết kế ở `docs/features/shipping/SHP-002-arch.md` (vòng 8), hợp đồng ở
> `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (SRS v0.4.19), kế hoạch kiểm `docs/tests/SHP-002-testplan.md`, review `docs/reviews/SHP-002-review.md`.

⛔ **KHÔNG release ra môi trường có dữ liệu khách thật / không bật gọi hãng thật / không mở webhook công khai** khi còn các điểm chặn ở §1.1: kế toán chưa duyệt cờ
`IsConfirmedByCarrier` (`D-550`), nợ `qa` TC-27/TC-40 mức Redis (`D-549`), nợ `be` B1 chặn đầu hàng (`D-552`), controller webhook `[AllowAnonymous]` (P10) **chưa mở** và **chưa có
verifier thật cho hãng nào**, ghi nhận doanh thu (P4) chưa quyết, `D-549`…`D-553` còn TẠM CHỐT, và mọi điểm chặn của `SHP-001` (API production hãng cấm — M5). Merge `tich-hop/gd3-2` → `main`
chỉ khi có biên bản **người ký**. Tài liệu này **ghi lại** các điểm chặn, `ops` **không** tự giải quyết.

## 1. Phạm vi

- Nhánh/PR: `feat/gd3-wp21-webhook-van-don` (HEAD `f002ebd1` lúc viết, **51** commit trên `origin/tich-hop/gd3-2`) → `tich-hop/gd3-2` (chuỗi GĐ3, `D-216`, chỉ fast-forward; **không** mở PR mỗi phiên).
  Production chỉ nhận qua PR tích hợp `tich-hop/gd3-2` → `main` — **chưa** được phép.
- Số liệu diff, đo bằng `git diff --shortstat origin/tich-hop/gd3-2...HEAD [-- <vùng>]` tại `f002ebd1` (trước khi thêm tệp này): **tổng 135 tệp, +54.863/−396**, gồm:

  | Vùng | Tệp | Dòng | Ghi chú |
  |---|---|---|---|
  | BE `modules/ src/ shared/` | 62 | +34.973/−16 | phần lớn là `.Designer.cs`/`ModelSnapshot` của 2 migration và mã module `ShippingHub` |
  | FE `apps/ packages/` | 10 | +1.943/−4 | panel vận đơn (nhãn `StatusSource`, timeline sự kiện, nút đối soát/sửa tay), snapshot `packages/api-client/openapi.v1.json` + `schema.d.ts` |
  | Test `test/` | 33 | +14.128/−68 | gồm `test/eCommerce.IntegrationTests/Assets/schema.sql` sinh lại |
  | Tài liệu `docs/` | 29 | +3.766/−272 | SRS, arch, testplan, review, handover, decisions |
  | Trạng thái chuỗi | 1 | — | `agents/state/phien-gd3-2.json` |

  **Không** chạm `.github/**` · `docker-compose.yml` · Dockerfile · `tools/**` · `Directory.Packages.props` · `pnpm-lock.yaml` · `eCommerce.slnx` (đã lọc `git diff --name-only origin/tich-hop/gd3-2...HEAD`;
  chỉ có `src/eCommerce.EntityFrameworkCore/Migrations/**`, `src/eCommerce.HttpApi.Host/appsettings.Development.json` (+3 dòng bật cờ worker cho Development), `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs`
  (map 10 mã lỗi `0201`…`0210` sang HTTP) ngoài `modules/`).
- Điểm vào chính (đều trong `modules/ShippingHub/eCommerce.ShippingHub.*`): `Application/Webhooks/ShipmentWebhookReceiver.cs` (B1 ghi vết) · `Application/Webhooks/ShipmentEventProcessor.cs` (B2 xử lý) ·
  `Application/Shipments/ShipmentReconciler.cs` + `ShipmentReconcileJob.cs` (B3 đối soát) · `Application/Webhooks/ShipmentEventRetryJob.cs` (nhặt lại) · `Application/Shipments/CarrierStatusMapper.cs` (cờ `IsConfirmedByCarrier`) ·
  `Application/Shipments/ShipmentDeliveryAdminService.cs` + `ShipmentManualReconcileService.cs` (8 method quản trị) · `Domain/Shipments/Shipment.cs` (`ApplyProviderEvent`) ·
  `Domain/Webhooks/ShipmentWebhookPayloadMasker.cs` · `Application/ShippingHubApplicationModule.cs` + `ShippingHubWorkersOptions.cs` (cờ worker) · `src/eCommerce.HttpApi/Controllers/ShipmentController.cs`.
- **Migration: 2**, EF sinh, expand-only, có `.Designer.cs` (`git diff --name-only origin/tich-hop/gd3-2...HEAD -- src/eCommerce.EntityFrameworkCore/Migrations` ⇒ 5 tệp: 2 × `.cs`, 2 × `.Designer.cs`, `eCommerceDbContextModelSnapshot.cs`):

  | # | Migration | Nội dung | Ghi chú |
  |---|---|---|---|
  | 1 | `src/eCommerce.EntityFrameworkCore/Migrations/20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies.cs` | `CreateTable` ×3: `ShpShipmentEvents` (sổ sự kiện), `ShpCarrierStatusMappings`, `ShpDiscrepancies` · 4 unique `NULLS NOT DISTINCT` (1 partial `WHERE "ResolvedAtUtc" IS NULL`) · 5 index thường + `IX_ShpDiscrepancies_ShipmentId` (FK) · `CK_ShpShipmentEvents_PayloadHash` · **1 hàm** `shp_shipment_events_append_only()` + **2 trigger** `TR_ShpShipmentEvents_AppendOnly` (`BEFORE UPDATE OR DELETE`, mức dòng) và `TR_ShpShipmentEvents_NoTruncate` (`BEFORE TRUNCATE`, mức câu lệnh), `ERRCODE 23001`, qua `migrationBuilder.Sql` | Đã áp DB dev ở `N249` sau `pg_dump`; **CẤM sửa** (M4). `ShpShipments` **0 đổi**, 0 backfill. `Down()` = `DROP TRIGGER` ×2 → `DROP FUNCTION` → `DropTable` ×3 |
  | 2 | `src/eCommerce.EntityFrameworkCore/Migrations/20261214091433_Added_ShippingHub_DiscrepancyChecks.cs` | `AddCheckConstraint` ×3 trên `ShpDiscrepancies`: `CK_ShpDiscrepancies_ActualStatus` · `CK_ShpDiscrepancies_ActualCurrency` · `CK_ShpDiscrepancies_ActualAmount_Currency` | Đã áp DB dev ở `N252` sau `pg_dump` (bảng đích 0 dòng); **CẤM sửa** (M4). `Down()` = `DropCheckConstraint` ×3 |

  Nguồn: `SHP-002-arch.md` §4, §4.1, §4.2; `handover-n249.md` §3; `handover-n252.md` §3. Trigger append-only nằm **ngoài model** EF (SQL thô trong `Up()`), nên `.Designer.cs`/snapshot không liệt kê chúng.
  `ShpCarrierStatusMappings` **0 dòng seed**: chưa có mã trạng thái hãng nào được đọc từ tài liệu hãng (Q1) — khi có, contributor seed phải đặt `IsConfirmedByCarrier = false` mọi dòng.
  Lệnh áp = `dotnet run --project src/eCommerce.DbMigrator` (**KHÔNG** `dotnet ef database update`, M6/`D-75`); `pg_dump` trước khi áp trên DB có dữ liệu; **DbMigrator chạy trước, Host khởi động sau** (§3).
  Tổng unique `NULLS NOT DISTINCT` toàn schema ở `PostgreSqlSchemaTests`: **135 → 139** (+4).
- **Endpoint** (đo từ `src/eCommerce.HttpApi/Controllers/ShipmentController.cs`, `[Route("api/v1/shipping")]`, `[Authorize]` cấp class, mỗi action `[Authorize(<quyền>)]`, **0** `[AllowAnonymous]`):
  **8 thao tác mới** (cùng controller với 11 thao tác của `SHP-001`; OpenAPI `v1` **108 → 115 path** — 7 path mới vì `GET`/`PUT status-mappings` chung một path; `packages/api-client/openapi.v1.json` có 17 path `/api/v1/shipping`):

  | Route | Quyền (hằng trong `src/eCommerce.Domain.Shared/eCommerceConsts.cs`, `Permissions.Shipping`) |
  |---|---|
  | `GET shipments/{id}/events` (timeline sự kiện, chỉ đọc) | `Shipping.Shipments.View` (có sẵn từ `SHP-001`) |
  | `POST shipments/{id}/reconcile` (đối soát ngay) | `ShipmentsReconcile` = `eCommerce.Shipping.Shipments.Reconcile` |
  | `POST shipments/{id}/override-status` (sửa trạng thái tay) | `ShipmentsOverride` = `eCommerce.Shipping.Shipments.Override` |
  | `GET discrepancies` | `DiscrepanciesView` = `eCommerce.Shipping.Discrepancies.View` |
  | `POST discrepancies/{id}/resolve` | `DiscrepanciesResolve` = `eCommerce.Shipping.Discrepancies.Resolve` |
  | `GET status-mappings` | `StatusMappingsView` = `eCommerce.Shipping.StatusMappings.View` |
  | `PUT status-mappings` (đặt ánh xạ mã hãng → trạng thái; bật `IsConfirmedByCarrier = true` cần thêm `Approve`) | `StatusMappingsManage` = `eCommerce.Shipping.StatusMappings.Manage` |
  | `POST status-mappings/{id}/approve` (duyệt "xác nhận cuối" — ảnh hưởng tiền, có audit; vai kế toán trưởng — SRS §9) | `StatusMappingsApprove` = `eCommerce.Shipping.StatusMappings.Approve` |

  **7 quyền mới** (khai ở **cả hai nơi** như `SHP-001` — thiếu một nơi ⇒ `403` cho mọi người kể cả `admin`): `src/eCommerce.Domain.Shared/eCommerceConsts.cs` (dòng 538–549) và
  `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`; tổng quyền `Shipping.*` = **15** (8 + 7). Cấp quyền cho vai là việc của người quản trị sau triển khai, không nằm trong migration.
  **Không có** controller webhook công khai: `ShipmentWebhookReceiver` (B1) là mã Application, **chưa** có route HTTP nào gọi nó (P10, `D-533`/`D-542`). Hãng `ghn`/`ghtk` chưa có verifier ⇒ `ShipmentWebhookVerifierFactory.TryGet` = null ⇒ `0207` fail-closed.
- Có thay đổi FE và hợp đồng OpenAPI `v1` ⇒ thứ tự **merge BE trước, FE sau** (§3).
- Liên kết: SRS · arch · testplan · review như đầu tài liệu; biên bản phiên `docs/nhanh/handover-n249.md`, `handover-n252.md`, `handover-n257.md`; hàng đợi xem lại `docs/agents/hang-doi-xem-lai.md`.

### 1.1. Điểm chặn release (ghi lại, **không** tự giải quyết ở đây)

| # | Điểm chặn | Nguồn | Trạng thái | Chủ |
|---|---|---|---|---|
| S1 | **Kế toán chưa duyệt cờ `IsConfirmedByCarrier = true`** cho từng mã `Delivered`/`Returned` thật của từng hãng (sau Q1/R3-2). Chưa duyệt ⇒ đối soát đi như `Pull`: mọi vận đơn hãng báo đã giao/hoàn **dừng ở "chờ xác nhận"** (`PendingConfirmation`), không có `ConfirmedAtUtc`, không phát `ShipmentDeliveredEto`/`ShipmentReturnedEto`. Hệ quả vận hành: mỗi nhịp ghi thêm một dòng sổ `reconcile:*` cho vận đơn chờ và có thể lấp đầy `ReconcileBatchSize` (review E6). Cờ phải duyệt **trước** khi bật job cho hãng đó. | `D-550`; `handover-n257.md` §5 #1; review E6 | **Chặn release** | người / kế toán (M4) |
| S2 | **TC-27 (nhịp rỗng, cần DB PostgreSQL cô lập) và TC-40 mức dừng/bật container Redis thật** là nợ `qa` (không giao `ops`: `ops` không có vùng ghi `test/**`). Phần "Redis mất kết nối ⇒ `TryAcquireAsync` ném" đã có 2 ca tiêm lỗi (`TC40_Redis_mat_ket_noi…`, NC-84/85); TC-20 "2 instance" = tiến trình ngoài giữ khoá Redis. | `D-549`; `handover-n257.md` §5 #2 | **Chặn release** (không chặn `dong-wp`) | `qa` |
| S3 | **B1 — job nhặt lại chặn đầu hàng:** `ShipmentEventRetryJob.ChonAsync` lấy một trang ≤ 200 dòng `Received` cũ nhất mỗi tenant mỗi nhịp; > 200 dòng `DeferredNoShipment` cũ chưa quá `UnmatchedEventWarnMinutes` chiếm hết trang ⇒ dòng mới khớp được phải chờ. WP-21 chưa có dòng `Received` từ webhook thật nên chưa lộ. Hướng sửa (keyset `(ReceivedAtUtc, Id)`) đã ghi ở `D-552` + SRS §6.3/§14 + arch §5.4. | `D-552` (B1); arch §5.4 | **Chặn G5 của WP đăng ký verifier thật đầu tiên / mở controller webhook**, và chặn release | `be` |
| S4 | **P10 + P4:** (P10) **không** mở controller webhook `[AllowAnonymous]` cho tới khi người quyết (Q10); (P4) ghi nhận doanh thu theo trạng thái `Delivered` chưa quyết. Hiện 0 route công khai, 0 verifier đăng ký. Verifier thật cần payload/chữ ký hãng đã xác minh (Q1) — cấm suy đoán. | `D-533`, `D-542` | Chờ người | người |
| S5 | **`D-549`…`D-553` còn TẠM CHỐT (DEC)**, nằm ở `docs/agents/hang-doi-xem-lai.md`. `D-550` (cờ xác nhận) và `D-551` (ngoại lệ #14 + mốc `min`) **chạm tiền** ⇒ `reviewBefore = release`; kế toán duyệt lô M4. | `handover-n257.md` §4 | Chờ người xem lại | người / kế toán |
| S6 | **API production của hãng bị cấm (M5)** — không đăng ký verifier thật, không gọi API trạng thái hãng thật; reader trạng thái hãng cho đối soát chưa có hiện thực thật (`TryGetStatusReader` null ⇒ nhánh `§3.4`). Mọi điểm chặn `SHP-001` R1–R9 vẫn hiệu lực. | `SHP-001-deploy.md` §1.1 | **Chặn release** | người |
| S7 | **Merge `tich-hop/gd3-2` → `main` chỉ khi có biên bản NGƯỜI ký** (cổng `MergeMain`/`PrGop`); các `D-xx` TẠM CHỐT ở trên không phải biên bản người. `ops` không merge `main`, không đổi branch protection. | `CLAUDE.md` §5; `D-513` (7) | Chờ người ký | người |

> `rev` lát E: **`VERDICT: PASS`**, P1 = 0, còn mở P2 = 1 (E1 — sau đó **đã sửa** ở commit `132fa27e`, NC-107 đỏ → xanh) và P3 = 18 → còn lại theo `handover-n257.md` §1/§5. Review lát E **không** tự chạy build/test (vai chỉ đọc); số đo do ORCH chạy lại (§5).

### 1.2. Nợ trước merge `main` / release

Nguồn: `docs/nhanh/handover-n257.md` §5 (hàng 2–7). Các nợ dưới đây **không** nằm trong §1.1; ghi để không mất.

| # | Nợ | Chủ | Hạn |
|---|---|---|---|
| 1 | **E2** số JSON dưới khoá không nhạy cảm không bị che (`"ref": 4111111111111111`) · **E3** cờ `false` + `D-546` (6) xoá trạng thái chờ một nhịp (sổ `PendingConfirmation` nhưng `PendingConfirmStatus = null` + `Discrepancy(WebhookOnly)`; nhịp sau tự đặt lại) · **E4** 3 ca `xmin_lech` giờ đi nhánh `PendingConfirmation`, không còn phủ "xung đột `xmin` trên nhánh xác nhận" (nên đặt `xacNhanKetThuc: true`) · **E5** testplan chưa ghi dòng khẳng định TC07 unit đã đổi | `qa` | Thấp — trước release |
| 2 | **P3 a–d còn lại:** `ProviderEventId` dùng chung không gian khoá `h:`/`reconcile:`/`manual:` · `[Required]` trên enum · epoch-ms bị che · B2 chưa kích ngay sau ACK ⇒ trễ 10–20 phút · `SourceIp`/`BodyLength` do bên gọi khai, Host chưa `ForwardedHeaders`/`RequestSizeLimit` (việc của lát controller) · tenant dò được qua 404/403 · `ParseAsync` chỉ bắt 3 loại lỗi · `DocTonAsync` quét sổ không có index partial · timeline FE bỏ `totalCount` khi > 100 sự kiện · testplan chỉ 2/108 NC dẫn tên log | `be` / `fe` / `qa` | Theo `docs/reviews/SHP-002-review.md`; phần controller/verifier = WP đăng ký verifier đầu tiên |
| 3 | **Playwright** cho panel vận đơn (chưa có e2e/tương tác panel vận đơn — CI có 8/8 luồng chung nhưng không phủ panel này) · ~~`pnpm build` thật~~ **đã chốt ở CI Linux** (G6 xanh, run `49420760023`, §5; Windows vẫn `EPERM symlink`, `D-335`/`D-361`, không dùng làm bằng chứng) | `qa` | Playwright sau khi có fixture đơn có snapshot giao hàng |
| 4 | Hook "thiếu khối JSON cuối" vẫn dương tính giả (`qa`, `ba`, `be`, `rev`, `arch`) và `be` một lần ghi `test/**` ngoài vùng (đã khôi phục, lưu ở `artifacts/n257/`). Hook chưa chặn ghi qua `Bash` | người (chủ `.claude/**`) | Ghi nhận |
| 5 | **`kiem-tat-ca.ps1` bước 14 = 68/70 trên Windows** (`B2` của `kiem-ngan-sach-bundle.ps1`, `Y1` của `nen-tang.ps1`) — nợ có từ `N210`; **không nới cổng**. `flushall` Redis ở `MoiTruong` (kế thừa N255/N256) | `ops` / người | Theo `D-447` |
| 6 | Nợ `SHP-001` còn hiệu lực (xem `SHP-001-deploy.md` §1.2): E8/ADR-04 (ước tính phí), `FE` đọc `carrierCancelled`, `ShippingHub.RateSyncPeriodSeconds` chưa job nào đọc (`D-535`: giữ khai báo), e2e/visual tab Vận đơn | như `SHP-001` | như `SHP-001` |
| 7 | **Ngoài WP-21, liên quan:** consumer của 4 ETO `Shipment*` cần "đường bắt kịp" cho mọi bên ra quyết định tiền/chứng từ — `SAL-003`, `ACC-001` + `REP-001`, `EINV-001`, `REC-003` (`D-538`); mỗi consumer một chủ `ba` | `ba` | Khi tới WP của consumer |
| 8 | Dọn tài nguyên tạm (người tự xoá): tệp untracked `docs/ops/UI-52-deploy.md.n218-khong-dung`; các `artifacts/pg-dump/N249-W21-2b.dump`, `N252-W21-2d0.dump` **khi không còn cần làm đường lùi** (§4) | người | Sau khi merge xong |
| 9 | Đo và giảm thời gian integration test (813 s ở run bị hủy; 854,9 s ở G6 xanh) mà không nới kiểm — mỗi WP thêm ~200 s; G6 xanh WP-21 đã ở **83 %** trần 45 phút (37 phút 20 s), nên trần chỉ đủ ~1–2 WP nữa (`D-554`) | `ops` | WP hạ tầng sau |

## 2. Cấu hình / biến môi trường

> Đã tra bằng code: `ShippingHubWorkersOptions.cs`, `ShippingHubApplicationModule.cs`, `ShippingHubSettingNames.cs`, `ShippingHubSettingDefinitionProvider.cs`, `eCommerceHttpApiHostModule.cs`,
> `src/eCommerce.HttpApi.Host/appsettings.Development.json`. Module vẫn **không** có `FeatureDefinitionProvider`. Chuỗi `shipping:reconcile:{provider}:{tenant|host}`, `shipping:event-retry:{tenant|host}`,
> `shipping:shipment:{tenant|host}:{shipmentId}`, `shipping:discrepancy-resolve:…` là **khoá phân tán / idempotency** do server dựng — **không** đặt vào `.env`/`appsettings`/secret store.

### 2.1. Cờ worker `ShippingHub:Workers:Enabled` (`D-534`) — **mặc định TẮT**

| Khoá | Biến môi trường | Mặc định | Khuyến nghị production/staging | Ghi chú |
|---|---|---|---|---|
| `ShippingHub:Workers:Enabled` (`bool`, lớp `ShippingHubWorkersOptions`, section `ShippingHub:Workers`) | `ShippingHub__Workers__Enabled` | **`false`** (mặc định C#; `appsettings.json` **không** khai; thiếu section hoặc không có `IConfiguration` ⇒ giữ `false`, fail-closed). **Chỉ** `appsettings.Development.json` đặt `true` | **`false`** cho tới khi đủ điều kiện `D-534` (4): người quyết bật `EnableLiveCalls` (R1/R2) **và** có `D-xx` riêng cho R6 của `SHP-001`, **và** §1.1 S1–S3 đã có quyết định | Một cờ cho **mọi** worker của module, cấp process. Đọc **một lần lúc khởi động** (`OnApplicationInitializationAsync`, `IOptions`) ⇒ **đổi phải khởi động lại Host**. |

Worker nằm sau cờ (đăng ký **đúng thứ tự** khi `true`; `false` ⇒ **không** đăng ký worker nào + **một** log `Warning` "worker ShippingHub TẮT (`ShippingHub:Workers:Enabled = false`) — không thử lại tạo vận đơn, không đối soát, không nhặt lại sự kiện"):

| # | Worker | Việc | Chu kỳ (Setting, đọc **mỗi nhịp**) |
|---|---|---|---|
| 1 | `ShipmentSubmitRetryWorker` (của `SHP-001`) | thử lại `SubmitFailed`, quét `Submitting` mồ côi | `ShippingHub.SubmitRetryPeriodSeconds` (300) |
| 2 | `ShipmentReconcileWorker` → `ShipmentReconcileJob` | đối soát vận đơn với hãng (B3) | `ShippingHub.ReconcilePeriodSeconds` (900) |
| 3 | `ShipmentEventRetryWorker` → `ShipmentEventRetryJob` | nhặt lại sự kiện `Received`, đánh dấu `Unmatched` | `ShippingHub.UnprocessedEventRetryMinutes` (10 phút) |

> 🚨 **Thay đổi hành vi so với `docs/ops/SHP-001-deploy.md` §2/§4:** bản đó ghi "Worker KHÔNG có cờ, đăng ký vô điều kiện". Từ `WP-21` điều này **không còn đúng** — `ShipmentSubmitRetryWorker` của `SHP-001` cũng nằm sau cờ này.
> Production mặc định **tắt** ⇒ vận đơn `SubmitFailed`/`Submitting` **không** được thử lại/quét tự động. Khi tắt: B2 lỗi/đua `xmin`/không khớp vận đơn kẹt ở `Received`; không đối soát; `Delivered`/`Returned` dừng ở "chờ xác nhận" (`D-534` (2)).
> Chủ động chọn bật/tắt theo §1.1; không im lặng (có log `Warning` khởi động).

### 2.2. ABP Setting mới (10 khoá, `AbpSettings`; **0 migration** — định nghĩa nằm ở `ShippingHubSettingDefinitionProvider.cs`, tên ở `ShippingHubSettingNames.cs`)

| Tên | Mặc định | Đọc bởi | Ghi chú |
|---|---|---|---|
| `ShippingHub.ReconcilePeriodSeconds` | `900` | `ShipmentReconcileWorker` | Có hiệu lực từ nhịp kế, không cần khởi động lại |
| `ShippingHub.ReconcileBatchSize` | `200` | `ShipmentReconcileJob` | Số vận đơn tối đa mỗi tenant × hãng mỗi nhịp |
| `ShippingHub.MaxReconcileAttempts` | `10` | `ShipmentReconciler` | Chạm trần ⇒ `Discrepancy(StuckInTransit)` + cảnh báo |
| `ShippingHub.StuckInTransitHours` | `72` | `ShipmentReconcileJob` | Ngưỡng "kẹt trên đường" khi vận đơn không có `SlaDueAtUtc`; gauge `shipping_shipments_stuck` |
| `ShippingHub.UnprocessedEventRetryMinutes` | `10` | `ShipmentEventRetryWorker/Job` | Cũng là ngưỡng đếm `Received` tồn để log `[SHP-EVT-TON]` |
| `ShippingHub.MaxEventProcessAttempts` | `5` | `ShipmentEventProcessor` | Vượt trần ⇒ sự kiện chuyển `Rejected` + `0205` (log Error), không nhặt lại |
| `ShippingHub.UnmatchedEventWarnMinutes` | `60` | `ShipmentEventRetryJob` | Không khớp vận đơn quá hạn ⇒ `Unmatched` + `0204` + Warning (không xoá dòng) |
| `ShippingHub.MaxWebhookBodyBytes` | `65536` | verifier (`ShipmentWebhookVerifierBase`) | Quá cỡ ⇒ `0209` (HTTP 413) |
| `ShippingHub.WebhookIpAllowlist.ghn` · `ShippingHub.WebhookIpAllowlist.ghtk` | rỗng | verifier | Chuỗi CIDR phân cách dấu phẩy; **rỗng ⇒ `0207`** (fail-closed). Hiện không verifier nào đăng ký ⇒ vô hiệu |

Mặc định là đề xuất, **chưa đo** (SRS §6.3), đo lại sau pilot. Đổi bằng endpoint `setting-management/*` của ABP (tiền lệ `docs/ops/SHP-001-deploy.md` §2.2) — không cần deploy lại. Không commit giá trị production vào repo (O1).

### 2.3. Cấu hình hãng cho webhook (`ShippingHubProviderOptions`) — **chưa dùng**

`ShippingHub:Providers:<hãng>:Webhook:HashToken` (🔐 secret ngoài, rỗng ⇒ `0207`) · `Webhook:HasSignature` · `StatusPath` (theo `SHP-002-arch.md` §3.5). **Chưa** đăng ký verifier thật cho hãng nào (payload/chữ ký GHN/GHTK chưa xác minh — Q1, `D-533` (5)) ⇒ **không** điền, **không** đặt vào `.env`.
Token do người cấp, qua secret store; **không** commit, **không** `echo`, **không** đưa vào tham số dòng lệnh (bài học 4).

### 2.4. Hạ tầng, mã lỗi, quan sát

- Phụ thuộc hạ tầng có sẵn: PostgreSQL 17 (không extension mới), Redis 7 (khoá phân tán `shipping:*`; **bắt buộc dùng chung** khi chạy nhiều instance, nếu không `SkipIfBusy` chỉ có tác dụng trong một process). **Không** secret mới trong repo, **không** đổi compose/CI/Dockerfile.
- Mã lỗi mới `eCommerce:Shipping:0201`…`0210`, **cả 10 mã** được map HTTP ở `eCommerceHttpApiHostModule.cs` (không map ⇒ ABP trả `403`): `0201`/`0202`/`0207` = 403 · `0203`/`0206` = 400 · `0205`/`0208` = 409 · `0209` = 413 · `0204`/`0210` = **500** (mã nội bộ, lọt ra HTTP là lỗi lập trình).
- Metric mới (7, `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs`): `shipping_webhook_received_total` · `shipping_webhook_rejected_total` · `shipping_reconcile_failed_total` · `shipping_reconcile_discrepancy_total` · `shipping_webhook_missing_total` · `shipping_status_skipped_total` · gauge `shipping_shipments_stuck`; cộng `lock_skipped_total{module="shipping"}` (có sẵn). Nhãn không chứa mã đơn/vận đơn.
- Log cố định cần canh: `[SHP-RECON-LOI]` (lỗi job đối soát, `Error`) · `[SHP-RECON-SKIP]` (bỏ nhịp vì khoá `ReconcileRun` bận, `Warning`) · `[SHP-EVT-LOI]` (lỗi job nhặt lại, `Error`) · `[SHP-EVT-SKIP]` (khoá nhặt lại bận, `Warning`) · `[SHP-EVT-TON]` (có `Received` tồn quá `UnprocessedEventRetryMinutes`, **một** `Warning` mỗi nhịp mỗi instance) ·
  `Warning` "mã hãng chưa được duyệt là xác nhận cuối" (đích `Delivered`/`Returned` với cờ `false`, `D-550`) · `Error` `eCommerce:Messaging:0001` khi cùng `ProviderEventId` nhưng khác `PayloadHash` (`payload_conflict`).

## 3. Thứ tự triển khai

1. **Backup DB trước khi chạm schema** (K-01/M9): `pg_dump -Fc` ra tệp **ngoài repo** (ví dụ `artifacts/pg-dump/<PROD>-shp002.dump`; `artifacts/` đã `.gitignore`), ghi đường dẫn + kích thước vào biên bản triển khai. Mật khẩu qua `PGPASSWORD`/`.pgpass`, **không** vào tham số dòng lệnh hay log. Dump DB dev đã có (gitignored, đo `ls -l` 15/12/2026):
   - trước migration 1 (`…ShipmentEventsAndDiscrepancies`): `artifacts/pg-dump/N249-W21-2b.dump` = **4.089.680 byte** (`handover-n249.md` §1);
   - trước migration 2 (`…DiscrepancyChecks`): `artifacts/pg-dump/N252-W21-2d0.dump` = **4.101.820 byte** (`handover-n252.md` §3).
2. **Chốt điều kiện vào production** — chỉ khi §1.1 S1–S7 đã có quyết định của người **và** có biên bản người ký merge `main`. Nếu chưa: dừng ở dev/staging không có dữ liệu khách thật, `ShippingHub:Workers:Enabled = false`, không verifier, không controller webhook.
3. **Merge code BE trước** (`feat/gd3-wp21-webhook-van-don` → `tich-hop/gd3-2` → `main`), sau đó **FE** (`apps/admin-web` + `packages/api-client`). Lý do: FE gọi 8 thao tác mới đã có trong `schema.d.ts` (115 path); FE ra trước BE sẽ gọi route chưa có (`404`). Không merge song song với luồng khác sửa `eCommerce.slnx`/`pnpm-lock.yaml` (O7) — WP-21 không đụng hai tệp này.
4. **Build binary mới:** `dotnet build eCommerce.slnx --no-incremental` (kỳ vọng 0 error, 0 warning mới so với baseline 8 warning).
5. **Áp migration bằng binary MỚI qua `DbMigrator`, TRƯỚC khi khởi động Host mới** (M5) — **KHÔNG** `dotnet ef database update` (M6, `D-75`): `dotnet run --project src/eCommerce.DbMigrator` (môi trường **không** phải `Development`). DbMigrator áp lần lượt `20261214041701_…` rồi `20261214091433_…`. Cả hai chỉ thêm đối tượng mới ⇒ không có bước "kiểm dữ liệu trùng"; bảng `ShpDiscrepancies` ở DB đích phải **0 dòng** khi áp migration 2 (`ADD CONSTRAINT CHECK` không vấp dòng cũ — kiểm `SELECT count(*) FROM "ShpDiscrepancies";`).
6. **Kiểm DB thật** (không tin `exit=0`):
   - `SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%ShippingHub%' ORDER BY 1;` → có **2 dòng mới** `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies` và `20261214091433_Added_ShippingHub_DiscrepancyChecks` (cộng dòng `20261213021124_…` của `SHP-001`).
   - 3 bảng mới: `SELECT tablename FROM pg_tables WHERE tablename IN ('ShpShipmentEvents','ShpCarrierStatusMappings','ShpDiscrepancies') ORDER BY 1;` → **3** dòng.
   - **4 unique `NULLS NOT DISTINCT`** (M7): `UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId` · `UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom` · `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId` · `UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open` (partial `WHERE "ResolvedAtUtc" IS NULL`):
     ```sql
     SELECT c.relname, i.indisunique, i.indnullsnotdistinct
     FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
     WHERE c.relname LIKE 'UX\_ShpShipmentEvents\_%' OR c.relname LIKE 'UX\_ShpCarrierStatusMappings\_%' OR c.relname LIKE 'UX\_ShpDiscrepancies\_%'
     ORDER BY 1;
     ```
     → **đủ 4 dòng**, mỗi dòng `indisunique = t` **và** `indnullsnotdistinct = t`. Tên index dài có thể bị PostgreSQL cắt ở 63 ký tự ⇒ so theo tiền tố (cách `PostgreSqlSchemaTests` làm). Tổng NND toàn schema = **139**.
   - **Hàm + 2 trigger append-only:** `SELECT tgname FROM pg_trigger WHERE tgrelid = '"ShpShipmentEvents"'::regclass AND NOT tgisinternal ORDER BY 1;` → **đúng 2 dòng** `TR_ShpShipmentEvents_AppendOnly`, `TR_ShpShipmentEvents_NoTruncate`; `SELECT proname FROM pg_proc WHERE proname = 'shp_shipment_events_append_only';` → 1 dòng. Thử có kiểm soát trong `BEGIN … ROLLBACK` (chỉ trên DB **không** có dữ liệu thật): `DELETE FROM "ShpShipmentEvents"` ⇒ lỗi `23001`.
   - **CHECK mới:** `SELECT conname FROM pg_constraint WHERE conrelid = '"ShpDiscrepancies"'::regclass AND contype = 'c' ORDER BY 1;` → có đủ `CK_ShpDiscrepancies_ActualStatus`, `CK_ShpDiscrepancies_ActualCurrency`, `CK_ShpDiscrepancies_ActualAmount_Currency`; `CK_ShpShipmentEvents_PayloadHash` có ở `ShpShipmentEvents`.
   - `ShpShipments` **không đổi** (không cột/CHECK/index mới). Seed: `SELECT count(*) FROM "ShpCarrierStatusMappings";` → **0**.
   - Tên khớp hằng `ShippingHubConsts` (`modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs`); test hàng rào `test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs` + tệp `Assets/schema.sql` (sinh lại).
7. **Cấu hình trước khi bật** (hành động của **người**): giữ `ShippingHub__Workers__Enabled` không khai (=`false`); chỉ bật khi §1.1 xong. Khi bật: bật đúng theo thứ tự — (a) kế toán duyệt cờ `IsConfirmedByCarrier` từng mã hãng (`PUT status-mappings` + `approve`) **trước**, (b) khởi động lại Host để cờ worker có hiệu lực, (c) quan sát log `[SHP-RECON-*]`/`[SHP-EVT-*]` ở nhịp đầu.
8. **Cấp quyền** 7 quyền mới cho vai vận hành; `StatusMappings.Approve` chỉ cho **kế toán trưởng** (ảnh hưởng tiền); `Shipments.Override`/`Discrepancies.Resolve` chỉ cho vai tin cậy (sửa trạng thái/đóng lệch có hệ quả tài chính).
9. **Kiểm sau triển khai** (dưới) rồi mới coi là xong.

## 4. Đường lùi (bắt buộc)

Nguyên tắc: **không `Down`/`DROP` dữ liệu ở production**. `ShpShipmentEvents` là **sổ append-only** (BR-005): dòng đã ghi là bằng chứng nhận/xử lý sự kiện từ hãng và đối soát; **không** sửa/xoá tay. `ShpDiscrepancies` là chứng cứ lệch tiền/trạng thái.
Mọi thay đổi của WP này **chỉ thêm** (API chỉ-thêm, bảng/trigger/CHECK mới, `ShpShipments` 0 đổi) ⇒ lùi mã **không** làm hỏng hợp đồng cũ của `SHP-001`.

| Thay đổi | Đường lùi | Ghi chú |
|---|---|---|
| **Worker chạy sai / quá tải / đối soát ghi nhầm** | Đặt `ShippingHub__Workers__Enabled=false` (hoặc **bỏ khai** — mặc định tắt) rồi **khởi động lại Host**. Cờ đọc **một lần lúc khởi động** qua `IOptions` ⇒ **bắt buộc restart**; tới khi restart xong worker cũ vẫn chạy. Sau restart: log `Warning` "worker ShippingHub TẮT…" và **0** nhịp job. Trước restart có thể giảm tác hại ngay (không cần restart): tăng `ShippingHub.ReconcilePeriodSeconds`/`UnprocessedEventRetryMinutes` rất lớn (hiệu lực từ nhịp kế). | **Tắt cờ cũng tắt worker thử lại tạo vận đơn của `SHP-001`.** Dòng sổ đã ghi **không** xoá. Idempotency (`shipping:reconcile:{provider}` theo `runId`, khoá `ReconcileRun`) chặn nhân đôi khi bật lại. |
| Quyền cấp quá rộng / endpoint quản trị bị lạm dụng | Thu 7 quyền mới của vai (người quản trị) — 0 code, 0 migration. Gỡ hẳn 8 endpoint = `git revert` commit lát controller (`ShipmentController.cs` + DTO + `schema.d.ts`, **FE trước, BE sau**), rồi `pnpm gen:api` sinh lại hợp đồng (115 → 108 path). | API **chỉ thêm** — không đổi route/DTO cũ của `SHP-001`. Bảng giữ nguyên, vô hại. |
| Ánh xạ trạng thái hãng / cờ `IsConfirmedByCarrier` duyệt nhầm | Đặt lại ánh xạ qua `PUT status-mappings` (đóng khung hiện hành, mở khung mới; duyệt lại cần `Approve`, có audit). Vận đơn **đã** xác nhận `Delivered`/`Returned` và ETO **đã** phát **không** tự đảo (consumer có thể đã ghi nhận doanh thu/COD) ⇒ **chuyển người** + kế toán. | `D-550`; **không** sửa tay `ShpCarrierStatusMappings`/`ShpShipments`. |
| Vận đơn bị sửa tay sai trạng thái | `POST shipments/{id}/override-status` không thể đưa về `Cancelled` (`0206`); vận đơn đã hấp thụ ⇒ `0208`. Xử lý bằng `POST discrepancies/{id}/resolve` + đối soát lại; trạng thái đã ra ETO ⇒ **chuyển người**. | `D-541`. |
| **Migration 2** `20261214091433_Added_ShippingHub_DiscrepancyChecks` | **Trước merge `main`, DB không có dữ liệu thật:** `git revert` commit `W21-2d0` + `pg_restore` từ `artifacts/pg-dump/N252-W21-2d0.dump` (4.101.820 byte, trạng thái trước migration 2), hoặc `Down()` (`DropCheckConstraint` ×3) do `be`/người. **Sau merge:** migration **mới** `DropCheckConstraint` ×3 (thu hẹp ràng buộc, không đụng dữ liệu) + dòng `D-xx` thay thế `D-545` Q13. | Expand-only; **CẤM sửa** migration đã merge (M4); `migrations remove` do `be` (một chủ migration); **không** `dotnet ef database update` (M6). |
| **Migration 1** `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies` | **(a) DB dev/tạm, 0 dòng thật:** lùi **migration 2 trước**, rồi `Down()` (xoá 2 trigger → hàm → 3 bảng) do `be`/người, hoặc `pg_restore` từ `artifacts/pg-dump/N249-W21-2b.dump` (4.089.680 byte, trạng thái trước **cả hai** migration). **(b) đã có dữ liệu thật hoặc đã merge `main`:** **KHÔNG** chạy `Down`/`DROP`. Giữ 3 bảng, tắt hành vi bằng cờ worker + revert mã (các hàng trên). Muốn bỏ bảng ⇒ xuất `ShpShipmentEvents`/`ShpDiscrepancies` ra tệp **trước**, cần dòng `D-xx` + người duyệt, và (theo SRS §11) chỉ khi **không còn** `ShpDiscrepancies` chưa `ResolvedAtUtc`. | Đổi trigger sau khi đã merge ⇒ migration **mới** `DROP/CREATE TRIGGER`, không đụng dữ liệu. Khi `__EFMigrationsHistory` còn dòng của migration đã gỡ khỏi assembly: vô hại, **không** tự xoá dòng lịch sử. |
| **Trigger append-only chặn dọn dữ liệu** | `TR_ShpShipmentEvents_AppendOnly` từ chối `DELETE` và `UPDATE` ngoài danh sách trắng (`Status`, `AttemptCount`, `ProcessedAtUtc`, `FailureCode`, `MappedStatus`) với `23001`; `TR_ShpShipmentEvents_NoTruncate` chặn `TRUNCATE`. ⇒ **không** có cách "xoá dữ liệu thử" bằng `DELETE`/`TRUNCATE` trên bảng này. Cách đúng: (1) DB dev → `pg_restore` dump trước migration, hoặc `Down()`; (2) production → **không dọn**; muốn bỏ ⇒ migration **mới** có người duyệt + `pg_dump` trước. `DISABLE TRIGGER` tay là việc của **người**, chỉ trên DB dev, và phải bật lại. | `DROP TABLE` (trong `Down()`) không kích trigger dòng/`TRUNCATE`, nên `Down()` hợp lệ. `ops` **không** tự tắt trigger. |
| Bỏ module khỏi Host | Bỏ `typeof(ShippingHubApplicationModule)` khỏi `[DependsOn]` của `eCommerceHttpApiHostModule` ⇒ 0 endpoint, 0 worker (cách nhanh, không revert); hoặc `git revert` theo thứ tự ngược các commit chạm `modules/ShippingHub`, `ShipmentController.cs` (lấy SHA: `git log --oneline origin/tich-hop/gd3-2..HEAD -- modules/ShippingHub src/eCommerce.HttpApi/Controllers/ShipmentController.cs`). | **FE trước, BE sau**; **không** revert tệp migration nếu DB đã áp; sau revert phải sinh lại `openapi.v1.json`/`schema.d.ts` và `schema.sql`; `PostgreSqlSchemaTests` NND **139 → 135**. |

- **Khôi phục từ `pg_dump`** (mất dữ liệu ngoài ý muốn trên DB dev/staging): `pg_restore` từ dump bước 1 §3 (dev: `artifacts/pg-dump/N249-W21-2b.dump` cho trạng thái trước migration 1, `N252-W21-2d0.dump` trước migration 2), rồi áp lại bằng `DbMigrator` mới. Mật khẩu qua `PGPASSWORD`/`.pgpass`.
- **`ShpShipmentEvents` đã ghi là sổ append-only — không sửa tay** (kể cả qua `psql`). Sự kiện sai ⇒ không xoá; xử lý bằng đối soát + `resolve` + chuyển người nếu đã ra ETO.
- Sau tắt cờ/revert: Host khởi động được, `GET /health-status` = `200`; log có dòng "worker ShippingHub TẮT…" (khi cờ `false`) hoặc "JOB … bắt đầu một nhịp" (khi cờ `true`).

## 5. Cổng (số đo thật)

Số liệu do **ORCH** đo/chạy lại ở `N257`/`N258` (`handover-n257.md` §1 + báo cáo ORCH `N258`); `ops` **không** tự chạy build/test/`kiem-tat-ca`/docker trong phiên này (máy hạn chế bộ nhớ), chỉ chạy `kiem-link-tai-lieu.ps1`.

| Lệnh / kiểm | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error / 8 warning** (= baseline, không mới) | ORCH `N257`/`N258` |
| `dotnet test test/eCommerce.Tests` (unit) | **5154** ca (5108 → 5154, +46), 0 fail | ORCH |
| `dotnet test test/eCommerce.IntegrationTests` lọc `ShippingHub` + `PostgreSqlSchema` | **381** xanh, **0 skip** (360 → 381; 6 m 21 s) | ORCH |
| FE `pnpm test` · `pnpm lint` · `pnpm typecheck` · `pnpm gen:api` | test **341** ca / 20 tệp (326 → 341) · lint 0 error (1 warning cũ) · typecheck 0 · `gen:api` **115/115** path, `schema.d.ts` **không đổi** | ORCH |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | **PASS** (0 tham chiếu chết) | ORCH; `ops` chạy lại cho tệp này (xem báo cáo `ops`) |
| `npm --prefix tools run check:mermaid` | **215** khối, **0** lỗi | ORCH |
| `node --test .claude/hooks/test/hooks.test.mjs` | **49/49** | ORCH |
| Testplan | `check-agent-artifact -Kind testplan` ĐẠT — **14/14** BR có test | `docs/tests/SHP-002-testplan.md` |
| Review F5 | **`VERDICT: PASS`** · P1 = 0 (xem §1.1 ghi chú về P2/P3) | `docs/reviews/SHP-002-review.md` |
| Negative control | `NC-1`…`NC-107` đỏ → xanh; `NC-107` log đỏ `artifacts/negative-control/20261215-050224-do.log` (0 `error CS`, `ArgumentException` đúng); `NC-94`…`NC-98` và `NC-99`…`NC-106` chạy lại bằng `negative-control.ps1` | testplan mục N257; `handover-n257.md` §1 |
| `pwsh -File tools/kiem-tat-ca.ps1 -BoQuaIntegration` | bước **1–13 xanh**; bước **14 = 68/70** (`B2`/`Y1` — nợ cũ từ `N210`, đúng baseline); script exit 1 do bước 14, **không** do WP này. **Không** ghi "exit 0". | ORCH `N257` |
| G6 (CI Linux, `ci.yml` workflow_dispatch) | **XANH ở head `3ceaa0476a90ebe3d2cac32811ece2b9542c9ac0` (`3ceaa047`)** — nhánh `feat/gd3-wp21-webhook-van-don`, run **`49420760023`**, attempt 1, 3 job `success`. Head `3ceaa047` = commit nâng `timeout-minutes` của `cong-15-buoc` 30 → 45 (`ci.yml:60`, `D-554`); khác `f002ebd1` đúng 1 dòng. **Thời lượng:** `openapi-drift` 23:35:00Z → 23:38:05Z (**3 phút 5 s**) · `e2e-playwright` → 23:40:38Z (**5 phút 38 s**, 8/8 luồng; bước 7 build Web Admin `next start` bản production `success`) · `cong-15-buoc` 23:35:00Z → 00:12:20Z = **37 phút 20 s** (trần mới 45 phút ⇒ **83 %**; trần cũ 30 phút sẽ hủy ⇒ nâng trần là cần thiết). **`Evidence.json`:** verdict `Passed`, `soBuocDat` **27** (tối thiểu 12), 27/27 dòng "XONG" trong `gate.log`; unit **5154**/0 fail · integration **815**/0 fail/0 skip (13 phút 54 s; bước ghi 854,9 s) · mermaid **215** khối/0 lỗi · DB bất biến **25/25** · test cổng **76/76** · E2E (`kiem-e2e`) **167/167** · Playwright **8/8** luồng · so ảnh **27/27** ảnh chuẩn khớp + **27** ca axe · probe địa chỉ **17/17**, khách hàng **26/26**, thanh toán **30/30**, đơn sàn **49/49** · `schema.d.ts` khớp `openapi.v1.json` (không đổi) · lint FE 0 error/1 warning cũ · typecheck 0 · ngân sách bundle đạt 9 route · quyền **131**. Dòng đáng chú ý: probe `P15` "CHUA CHAY: 1 ca" (không có 409 ⇒ không tính DAT/HONG, `D-215`) — cảnh báo cũ, **không** phải đỏ. **Phạm vi:** G6 xanh chỉ cho head `3ceaa047`; **không** chứa commit đóng phiên `N259` về sau (chỉ tài liệu) và **không** mượn sang head khác. Lịch sử: run `49406993916` (head `f002ebd1`) bị **hủy** vì trần 30 phút (giữa bước 27/27) = không kết luận, đã xử bằng `D-554` (nâng trần 30 → 45). | `D-554`; `Evidence.json` + `gate.log` ở `artifacts/n259/ci-49420760023/` (không commit); run bị hủy ở `artifacts/n258/ci-49406993916/` |
| `pnpm build` Windows | **không dùng làm bằng chứng**: `EPERM symlink` (`D-335`/`D-361`); chỉ CI Linux đo được | §1.2 #3 |
| `kiem-tat-ca.ps1 -DayDu` trên Windows | **không phải G6**: đỏ tất yếu ở bước so ảnh/`pnpm build` (`D-410`/`D-447`); G6 chỉ lấy từ CI Linux | `D-447` |
| Chưa chạy | Playwright **riêng cho panel vận đơn** (chưa có e2e/tương tác panel; CI chỉ có 8/8 luồng `e2e-playwright` chung, **không** phủ panel này) · TC-27 · TC-40 mức container Redis thật (§1.1 S2). `pnpm build` thật **đã qua** ở CI Linux (bước 7 job `e2e-playwright` + job `cong-15-buoc` xanh, run `49420760023`) ⇒ không còn trong danh sách chưa chạy | `handover-n257.md` §1, §5; G6 ở trên |
| Quy ước theo dõi trần CI (`D-554`) | Mỗi lần có G6 ghi **thời lượng job** vào dòng G6; vượt 80 % trần thì gom câu hỏi nâng trần trước khi chạm. **Số đo lần này (run `49420760023`):** `cong-15-buoc` 37 phút 20 s / trần 45 phút = **83 % (> 80 %)** ⇒ theo quy ước, ORCH đưa câu hỏi "nâng trần / đo-giảm thời gian integration" vào bảng chờ người của handover `N259`; nợ đo/giảm integration (§1.2 #9) vẫn mở | `D-554` |

### Kiểm sau triển khai (thủ công)

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF `apps/admin-web`) | **`200`** |
| 8 thao tác mới `/api/v1/shipping/**` (§1) **không** token | **`401`** — đã khoá bằng ma trận integration `200/401/403` (`TC02b`, 8 action mới); **CHƯA ĐO probe runtime** trên môi trường triển khai |
| Cùng route **có** token thiếu quyền tương ứng | **`403`** — đo bằng test tích hợp; **CHƯA ĐO probe runtime**, không ghi "403 OK" khi chưa đo |
| **Không có** route webhook công khai | Mọi đường dẫn kiểu `/api/v1/shipping/webhooks/**` hoặc tương tự **không** tồn tại (`404`); `grep -c AllowAnonymous src/eCommerce.HttpApi/Controllers/ShipmentController.cs` chỉ ra dòng chú thích, **0** thuộc tính thật (P10) |
| Cờ worker | Log khởi động có "worker ShippingHub TẮT (`ShippingHub:Workers:Enabled = false`)…" (Production mặc định). Nếu cố ý bật: **không** có dòng đó; có "JOB … bắt đầu một nhịp" cho đối soát (`ReconcilePeriodSeconds` 900 s) và nhặt lại (10 phút). **CHƯA ĐO** Host thật (nợ kế thừa `SHP-001` §1.2 #9, TC-40 Redis) |
| `ShpShipmentEvents` / `ShpDiscrepancies` / `ShpCarrierStatusMappings` ngay sau triển khai | **0** dòng cả ba (chưa có webhook, chưa có đối soát, chưa seed ánh xạ) |
| Gauge `shipping_shipments_stuck` và 6 counter webhook/đối soát | Có mặt ở exporter của Host (kênh scrape do hạ tầng đặt, `ops` chưa đo); ngay sau triển khai **0** |
| `GET /api/v1/shipping/status-mappings` (quyền `StatusMappings.View`) | Trả danh sách rỗng; `GET discrepancies` rỗng; `GET shipments/{id}/events` của vận đơn bất kỳ rỗng |
| FE: panel vận đơn ở chi tiết đơn | Nhãn `StatusSource` (5 nhãn SRS §10) và timeline sự kiện chỉ đọc hiển thị đúng 3 trạng thái tải/rỗng/lỗi; nút "Đối soát ngay"/"Sửa trạng thái" theo quyền; `403` server ⇒ trạng thái từ chối; khối lỗi hiện mã tra cứu (`X-Correlation-Id`) |

## 6. Khi hỏng — ai gọi

- **Sự kiện `Rejected` tăng / `0209`/`0203`/`0207` nhiều (khi đã có webhook)**: kiểm `shipping_webhook_rejected_total{provider,reason}`; `0207` = chưa cấu hình `HashToken`/allowlist — **chuyển người** (secret); `0209` = body quá `MaxWebhookBodyBytes` — `ops` chỉnh Setting nếu hợp lệ; chữ ký sai (`0202`) lặp ⇒ có thể bị tấn công: **chuyển người**, không nới verifier.
- **`PendingConfirmation` chồng chất (vận đơn đứng ở "chờ đối soát xác nhận")**: gần như chắc chắn do cờ `IsConfirmedByCarrier = false` (§1.1 S1) hoặc hãng chưa trả đích kết thúc. `ops` **không** tự bật cờ — **chuyển người/kế toán** duyệt qua `PUT status-mappings` + `approve`. Đồng thời quan sát đối soát có bị lấp lô (`ReconcileBatchSize`, review E6).
- **`ShpDiscrepancies` tăng bất thường** (`shipping_reconcile_discrepancy_total{kind}`): xem `kind` (`StatusMismatch`/`AmountMismatch`/`WebhookOnly`/`StuckInTransit`); lệch tiền/COD ⇒ **chuyển kế toán/người** (`Discrepancies.Resolve` là quyết định nghiệp vụ); lỗi thuật toán đối soát ⇒ **`be`**. Không sửa tay `ShpDiscrepancies`.
- **Khoá `ReconcileRun` Redis kẹt** (log `[SHP-RECON-SKIP]`/`[SHP-EVT-SKIP]` lặp nhiều nhịp liền mà không có job nào đang chạy; `lock_skipped_total{module="shipping"}` tăng liên tục): khoá phân tán có thời hạn (lease) nên tiến trình chết thường tự nhả — **thời gian nhả chưa đo** (nợ `SHP-001` §1.2 #9, TC-40). Gọi **`ops`** xác minh Redis (kết nối, instance còn sống giữ khoá, 2 instance cùng cờ `true`); **không** `DEL`/`FLUSHALL` khoá tay trên môi trường có dữ liệu khi chưa có người duyệt. Redis mất kết nối ⇒ job ghi lỗi mức tenant, không làm sập nhịp sau (TC40 Redis).
- **`Received` tồn (log `[SHP-EVT-TON]` mỗi nhịp) / dòng mới khớp mà không được xử lý**: nghi nợ B1 (§1.1 S3) hoặc worker nhặt lại không chạy (cờ `false`). Kiểm cờ + log khởi động; nếu cờ `true` mà vẫn tồn ⇒ **`be`** (nợ `D-552`). Dòng `Unmatched`/`0204` = không khớp vận đơn quá `UnmatchedEventWarnMinutes` — **không** xoá, gọi **`be`**/người để đối chiếu mã vận đơn.
- **Cờ/Setting `ShippingHub.*`, cờ worker, restart Host**: gọi **`ops`** (cấu hình, xác nhận `ASPNETCORE_ENVIRONMENT` ≠ `Development` — vì `appsettings.Development.json` bật cờ worker + mô phỏng GHN). Giá trị `HashToken`/allowlist IP/BaseUrl hãng là **chuyển người** (secret/NCC).
- **Migration / bảng / trigger / index unique `NULLS NOT DISTINCT` sai, `DbMigrator` hỏng**: gọi **`ops`** (chạy `DbMigrator` bằng binary mới, kiểm DB thật, `pg_dump`/`pg_restore`). **Không** `dotnet ef database update`, **không** `Down`/`DROP`/`DELETE`/`TRUNCATE` ở production — chuyển người.
- **Trạng thái vận đơn/máy trạng thái sai (`0205`/`0208`), masker/payload, đối soát tính sai**: gọi **`be`**; **hợp đồng liên module/ETO đổi hình dạng**: **`arch`**; **test/negative control thiếu, TC-27/TC-40**: **`qa`**; **FE panel hiển thị sai/`schema.d.ts` lệch**: **`fe`**; lệch OpenAPI do BE đổi hợp đồng: **`be`** rồi `pnpm gen:api`.
- **Điểm chặn §1.1 S1–S7 (cờ xác nhận cuối, P10/P4, API production hãng, `D-549`…`D-553`, merge `main`)**: **chuyển người** — `ops` **không** tự xử, không đổi code nghiệp vụ.
- **Không chắc về secret/NCC/production**: báo **ORCH** để mở `blocked` (tệp `SHP-002-blocked` đuôi `.md` trong thư mục inbox của `docs`), không tự xử.

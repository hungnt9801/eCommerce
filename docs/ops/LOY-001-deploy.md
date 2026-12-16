# Triển khai `LOY-001` — điểm thưởng (tài khoản điểm, sổ cái append-only, lô điểm, tiêu/hoàn/điều chỉnh, worker hết hạn/mồ côi)

> Phiên `N230` (hàng `W31-5`, `dong-wp` đóng WP-31) · nhánh `feat/gd3-wp31-diem-thuong` → `tich-hop/gd3-2` · 13/12/2026.
> Quyết định liên quan: `D-164`, `D-168`, `D-489`…`D-495`, `D-497`…`D-504` (nhất là `D-490`, `D-500`, `D-503`, `D-504`).
> Tài liệu này chỉ mô tả **vận hành**; thiết kế nằm ở `docs/features/loyalty/LOY-001-arch.md`, hợp đồng ở
> `docs/features/loyalty/loy-001-diem-thuong.md` (SRS v0.12).

⛔ **KHÔNG release ra môi trường có dữ liệu khách thật** khi còn các điểm chặn ở §1.1 (header trần % redeem chưa áp; gateway kho
POS/trả hàng mở route không `[Authorize]`; hai quyết định `TẠM CHỐT` chưa được người xem lại). Merge `tich-hop/gd3-2` → `main` còn cần
biên bản **người ký** (`D-489` (2)(c)). Tài liệu này **ghi lại** các điểm chặn, `ops` **không** tự giải quyết.

## 1. Phạm vi

- Nhánh/PR: `feat/gd3-wp31-diem-thuong` (HEAD `ba782285` lúc viết, 31 commit trên `origin/tich-hop/gd3-2` đang ở `3da19e7c`) →
  `tich-hop/gd3-2` (chuỗi GĐ3, `D-216`, chỉ fast-forward). Production chỉ nhận qua PR tích hợp `tich-hop/gd3-2` → `main` — **chưa** được phép.
- Phần mã được triển khai (module `Loyalty`, `LOY-001`), đo bằng `git diff --shortstat origin/tich-hop/gd3-2...HEAD -- <vùng>` tại `ba782285`:
  - **BE** (`modules/ src/ shared/`): 78 tệp, +34.220/−101 (gồm `Designer`/`ModelSnapshot` của hai migration). Module gồm 4 project
    `modules/Loyalty/eCommerce.Loyalty.{Domain,Application.Contracts,Application,EntityFrameworkCore}`; lớp HTTP **không** nằm trong
    module mà ở `src/eCommerce.HttpApi/Controllers/LoyaltyController.cs` (+ `LoyaltyApiSupport.cs`). Gồm: tài khoản điểm
    (`LoyAccounts`), sổ cái bút toán append-only, lô điểm FIFO, lô tiêu + phân bổ, rule chương trình, yêu cầu điều chỉnh có duyệt,
    cổng A1–A3 cho POS (`ILoyaltyEarnGateway`), `IIdempotencyGuard` cho `redeem`/`adjust`, worker hết hạn + worker lô tiêu mồ côi,
    7 metric, 4 ETO thông báo (`LoyaltyPointsEarnedEto`, `LoyaltyPointsRedeemedEto`, `LoyaltyPointsReversedEto`,
    `LoyaltyPointsExpiringSoonEto` — `INotificationEvent`, đi qua outbox của ABP; module Notification là bên tiêu thụ).
  - **Chạm module khác (additive)**: `Customers` (`ICustomerLedger` thêm 2 method `…CoKetQuaAsync`, hai method cũ còn nguyên) và `Pos`
    (CR gọi cổng A1–A3, `D-168`); `Sales.Application` chỉ thêm `IOrderExistenceProbe` đọc.
  - **Host/DbMigrator**: `eCommerceHttpApiHostModule.cs` đăng ký `LoyaltyApplicationModule` + map các mã `eCommerce:Loyalty:xxxx` sang HTTP (nếu không map, ABP trả `403`);
    `src/eCommerce.DbMigrator/Program.cs` đặt `Configuration.EnvironmentName` từ `ASPNETCORE_ENVIRONMENT`/`DOTNET_ENVIRONMENT` (xem §2);
    `src/eCommerce.DbMigrator/appsettings.Development.json` (fixture seed rule, **chỉ Development**).
  - **FE** (`apps/ packages/`): 24 tệp, +11.941/−7.301 (phần lớn là snapshot `packages/api-client/openapi.v1.json` + `schema.d.ts`: **hợp đồng
    OpenAPI `v1` đổi, thêm 8 route**). Màn điểm thưởng ở `apps/admin-web/app/[business]/loyalty/` + `apps/admin-web/components/loyalty/`.
  - **Test** (`test/`): 41 tệp, +14.931/−8 (gồm `test/eCommerce.IntegrationTests/Assets/schema.sql` sinh lại cho cả hai migration).
  - Điểm vào chính: `modules/Loyalty/eCommerce.Loyalty.Application/LoyaltyAppService.cs` · `LoyaltyEarnGateway.cs` ·
    `LoyaltyRedemptionWriter.cs` · `LoyaltyAdjustmentWriter.cs` · `LoyaltyApplicationModule.cs` · `Workers/LoyaltyExpiryWorker.cs` ·
    `src/eCommerce.HttpApi/Controllers/LoyaltyController.cs`.
- **Endpoint** (đo từ `LoyaltyController.cs`):
  - `/api/v1/loyalty/**` (8 route, hợp đồng v1 có trong `schema.d.ts`): `GET balance` · `GET ledger` · `POST preview` · `GET reconciliation`
    (quyền `Loyalty.View`) · `GET adjustments` · `POST adjust` (`Loyalty.Adjust`) · `POST adjustments/{id}/approve` · `POST adjustments/{id}/reject`
    (`Loyalty.Adjust.Approve`).
  - `redeem` và `void` **không** mở ở v1 (bên gọi là hệ thống — Sales, `client_credentials` scope hẹp); chỉ có ở route ABP conventional
    `/api/app/loyalty/**` (quyền `Loyalty.Redeem`). `Loyalty.Expire` dành cho job, **cấm** gán cho người.
  - Quyền định nghĩa ở `src/eCommerce.Domain.Shared/eCommerceConsts.cs` (`Permissions.Loyalty`) **và** `eCommercePermissionDefinitionProvider.cs`.
    Cấp quyền cho vai vận hành là việc của người quản trị hệ thống sau triển khai, không nằm trong migration.
- **Migration: 2**, đều EF sinh, expand-only, có `.Designer.cs`, thứ tự áp cố định:

  | # | Migration | Nội dung | Ghi chú |
  |---|---|---|---|
  | 1 | `src/eCommerce.EntityFrameworkCore/Migrations/20261212003706_Added_Loyalty_Points.cs` (commit `0106fe7f`) | `CreateTable` ×7 · 12 `CHECK` · 5 unique `NULLS NOT DISTINCT` (3 qua annotation `Npgsql:NullsDistinct`, 2 có `WHERE`) · 5 index thường · `CREATE EXTENSION IF NOT EXISTS btree_gist` · `EXCLUDE` `EX_LoyProgramRules_Tenant_Window` · function + trigger append-only | Đã áp DB dev ở `N223` sau `pg_dump`; **CẤM sửa** (M4) |
  | 2 | `…/20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique.cs` (commit `2aac521c`) | `Up` **chỉ** `CreateIndex` unique `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` `NULLS NOT DISTINCT`; `Down` **chỉ** `DropIndex` | Đã áp DB dev ở `N229` sau `pg_dump` (`D-503` Q2). **Fail-closed**: có nhóm trùng thì `CREATE UNIQUE INDEX` tự thất bại, không tự xoá dữ liệu |

  Bảng của migration 1: `LoyAccounts` · `LoyLedgerEntries` (**trigger `LoyLedgerEntries_AppendOnly` chặn `UPDATE`/`DELETE`**) · `LoyCreditLots` ·
  `LoyRedemptions` · `LoyConsumptions` · `LoyProgramRules` · `LoyAdjustmentRequests`. `CHECK` theo bảng: `LoyAccounts` 1 · `LoyAdjustmentRequests` 2 ·
  `LoyConsumptions` 1 · `LoyCreditLots` 1 · `LoyLedgerEntries` 2 · `LoyProgramRules` 2 · `LoyRedemptions` 3 (tổng **12**). Không `ALTER`/`DROP` bảng cũ,
  không backfill (0 điểm production — SRS §11).
- Tệp **dùng chung bị chạm**: `eCommerce.slnx` (thêm thư mục `/modules/Loyalty/` + 4 project) ⇒ **không** merge song song với luồng khác cũng sửa `eCommerce.slnx`
  (K-10/O7). **Không** đụng `Directory.Packages.props` · `pnpm-lock.yaml` · `.github/**` · `docker-compose.yml` · Dockerfile · `tools/**` (đã kiểm
  `git diff --name-only origin/tich-hop/gd3-2...HEAD` lọc các đường dẫn này ⇒ chỉ ra `eCommerce.slnx`).
- Có thay đổi FE và hợp đồng OpenAPI `v1` ⇒ thứ tự **merge BE trước, FE sau** (xem §3).
- Liên kết: SRS `docs/features/loyalty/loy-001-diem-thuong.md` · thiết kế `docs/features/loyalty/LOY-001-arch.md` · testplan
  `docs/tests/LOY-001-testplan.md` · review `docs/reviews/LOY-001-review.md` · biên bản phiên `docs/nhanh/handover-n223.md`, `handover-n228.md`,
  `handover-n229.md`.

### 1.1. Điểm chặn release (ghi lại, **không** tự giải quyết ở đây)

| # | Điểm chặn | Nguồn | Trạng thái | Chủ |
|---|---|---|---|---|
| R1 | **Trần `MaxRedeemPercentOfOrder` chưa có đường nào áp** — cả POS A1 lẫn `POST /redeem` không nhận `orderAmount`; `preview` chỉ trả số dư khả dụng (điểm) + trả thô `MinRedeemAmount`/`MaxRedeemPercentOfOrder`. Hệ quả: một lần `redeem` có thể tiêu hết điểm cho một đơn nhỏ. | `D-500` (Q1), arch §8.2 #7(a) | **Chặn release**; WP-30 **không** được nối `/redeem` khi chưa có dòng `D-xx` | người quyết; chủ `ACC-001` (WP-34) / `SAL-006` (WP-30) |
| R2 | **Gateway kho POS/trả hàng mở route không `[Authorize]`** — `POST /api/app/pos-stock-gateway/xuat-ban-le/{warehouseId}`, `…/nhap-hang-tra/{warehouseId}`, `POST /api/app/customer-return-gateway/nhap-hang-khach-tra/{warehouseId}` (ABP tự sinh từ `PosStockGateway`/`CustomerReturnGateway` ở `modules/Inventory/eCommerce.Inventory.Application/`). Có sẵn trước WP-31, **ngoài** WP-31, `route-check` đã thấy ở `N226`. | `docs/nhanh/handover-n226.md` §5 #1; `handover-n229.md` §5 #6 + "Chờ người" #1 | **Chặn release**; chưa giao hàng sửa cho chủ Inventory/POS | người/`decider` giao; chủ Inventory/POS |
| R3 | **Hai quyết định `TẠM CHỐT` chưa được người xem lại**: `D-503` (redeem trùng `orderId` ⇒ `Loyalty:0010`, thêm unique ticket + migration 2, UoW action `adjust`, `0004` = "không tìm thấy khách") — `reviewBefore` = **release**; `D-504` (hằng `LoyaltyConsts.MaXungDotPayloadMessaging`, không nới B2 của `D-490` (2)) — `reviewBefore` = sprint review, **trước PR xếp chồng `gd3-2`**. | `docs/nhanh/decisions.md` `D-503`, `D-504` | Chờ người | người duyệt |
| R4 | Kế toán chưa duyệt lô **M4** `D-164…D-168`, gồm tỉ lệ **1 điểm = 1.000 đ đang hard-code ở Pos** (`TinhTienHoaDon.TyLeDiemMacDinh`). Giá trị rule seed (`EarningRate`/`MinRedeemAmount`/`MaxRedeemPercentOfOrder`) **do người điền** cho production; `ops` không bịa số. | arch §8.2 #1, #3, #5 (`D-114` M4, `D-492` (2)) | **Chặn bật** Loyalty ở môi trường có POS bán | kế toán/người quyết |
| R5 | CR POS (`D-168`) **phải** đi cùng đợt với migration Loyalty đầu tiên; chưa có ⇒ không bật Loyalty ở môi trường có POS bán. Mỗi tenant cần rule hiệu lực trước khi bật, thiếu ⇒ `0002` chặn hoá đơn có khách. | arch §8.2 #4, #5, R4 | Đủ trong nhánh này; nhắc để không cherry-pick rời | `ops`/ORCH khi merge |

> Ngoài WP-31 nhưng liên quan: WP-30 `SAL-006` (hook ghi sổ Sales, `BR-022`, `TC-14`/`TC-32`/`TC-33`/`TC-51`) và WP-34 `ACC-001`
> (`TC-43…TC-47`, fact `LoyaltyDiscount`) là **nợ có chủ**, không chặn release Loyalty cho POS (Sales hôm nay 0 lời gọi sổ khách) —
> arch §8.2 #7–#8.

### 1.2. Nợ trước merge `main` / release

Nợ của `rev` vòng 2 (`VERDICT: PASS`, P1 = 0, P2 = 0, P3 = 4) **không chặn merge**; các nợ còn lại ghi để không mất.

| # | Nợ | Chủ | Hạn |
|---|---|---|---|
| 1a | P3 #1 — `LoyaltyAdjustmentWriter.cs:231-234`: yêu cầu cũ bị xoá mềm ⇒ trả `0005` "thử lại" nhưng thử lại không bao giờ thành công (unique không lọc `IsDeleted`; hôm nay chưa có đường xoá). | `be` | Trước khi thêm đường xoá yêu cầu điều chỉnh |
| 1b | P3 #2 — lưới `23505` của `redeem` chưa có ca chạy trên PostgreSQL thật, chưa có negative control hai điểm (`negative-control.ps1` chỉ một điểm; hook chặn `qa` ghi `artifacts/**`); nhánh tự áp (`|amount| ≤ ngưỡng`) chưa đua song song trên Host thật (`OBS-5-2`). Tạm phủ bằng `NC-80` tầng unit. | `qa` (+ `ops` nếu cần đổi công cụ) | Sprint kế |
| 1c | P3 #3 — SRS v0.12 dòng ~523/667/668 còn ghi "kế hoạch / hôm nay thiếu" dù code đã xong. | `ba` | Khi đóng WP (`W31-5`) hoặc lượt `ba` kế |
| 1d | P3 #4/#5/#6 vòng 1 vẫn mở: log `lyDo` tự do có thể chứa PII; `DateTime.UtcNow` thay `IClock` ở `LoyaltyEarnGateway` (A2/A3); N+1 ở đối soát toàn tenant (`GET reconciliation`, có trần 500). | `be` | Trước bật cho tenant lớn / trước release |
| 2 | `TC-16` / `TC-20` **hoãn** — cần 2 process + Redis chung cho khoá `SkipIfBusy`; **không** thay bằng khoá in-process. | `qa` + `ops` (dựng 2 instance + Redis chung) | Trước bật `Loyalty:Workers:Enabled` ở môi trường nhiều instance |
| 3 | `OBS-4-1` — chạy E2E trên **DB dev mặc định** đỏ vì thiếu migration Loyalty (68 migration, 0 bảng `Loy*` lúc đo ở `N228`) và thiếu rule seed. Cần thêm bước migrate + `Loyalty__SeedRule__*` vào `tools/e2e.ps1`/`global-setup.ts` hoặc ghi vào README E2E. **Chưa sửa**: phiên `N230` cấm chạm `tools/**` (đổi cổng). | **`ops`** | Phiên `ops` kế có quyền sửa `tools/**`, **trước** khi dùng E2E Loyalty trên DB dev mặc định làm cổng |
| 4 | `OBS-4-3` E2E không quan sát được lời gọi RSC `GET adjustments` của người chỉ-Approve (khoá bằng Vitest, E2E khoá kết quả hiển thị) · `OBS-4-4` sổ cái append-only bằng trigger PG cản dọn dữ liệu E2E bằng SQL ⇒ E2E phải dùng **DB riêng dùng một lần** · `OBS-5-2` xem 1b. | `qa` / `ops` | Ghi nhận, không chặn |
| 5 | Lỗi DI `CostEngineService ⇐ ICostFeedLookup` khi Host chạy `Development` — **có sẵn, ngoài WP-31**. | `be` (chủ CostEngine) | Ngoài WP-31 |
| 6 | `pnpm build` trên Windows `EPERM symlink` — chỉ lấy `exit 0` thật trên Linux/CI (G6). | `ops` | Theo `D-447` |
| 7 | `schema.d.ts` không khai header `Idempotency-Key` cho `POST adjust`/`approve`/`reject` (`rev` đã xác nhận không chặn). | `be` + `fe` | Lần đổi hợp đồng kế |
| 8 | `D-503` ⑥ (vii) còn ghi NC "gỡ `HasIndex`" (không đỏ được); SRS `TC-57` + arch §4.1 ghi NC đúng (xoá `CreateIndex` + sinh lại `schema.sql`). Đính chính bằng một dòng `D-xx` của `decider` nếu cần, **không** sửa dòng `D-503`. | `decider` | Không chặn |
| 9 | Dọn tài nguyên tạm (người tự xoá): `D:\scratch-n225`, `docs/ops/UI-52-deploy.md.n218-khong-dung`, DB `ecommerce_e2e_loy`, `artifacts/pg-dump/N229-W31-4.dump` **khi không còn cần làm đường lùi** (xem §4). | người | Sau khi merge xong |

> ⚠️ Số byte của dump migration 1 trong `handover-n223.md` ghi **197.121** là **sai** (đó là id nhóm trong cột `ls -l`, lệch cột vì tên chủ
> tệp có dấu cách). Tệp thật `artifacts/pg-dump/N223-W31-2.dump` = **4.005.061 byte** (đã đo bằng `stat`, 13/12/2026).

## 2. Cấu hình / biến môi trường

> Đã tra bằng code (`LoyaltySettingDefinitionProvider.cs`, `LoyaltyWorkersOptions.cs`, `LoyaltyProgramRuleDataSeedContributor.cs`,
> `LoyaltyApplicationModule.cs`): module `Loyalty` **không** có `FeatureDefinitionProvider`/`IFeatureChecker`/`[RequiresFeature]` ⇒ **không có feature flag**.
> Cấu hình thật chỉ gồm các khoá dưới đây. Chuỗi `LoyaltyAdjustment:{t}:{c}:{ticketId}`, `LoyaltyExpire:…`, `LoyaltyReconcile:…`, `loyalty:redeem:…`… là
> **khoá idempotency / khoá phân tán** do server dựng — **không** đặt vào `.env`/`appsettings`/secret store.

| Tên | Loại | Mặc định | Khuyến nghị production | Ghi chú |
|---|---|---|---|---|
| `Loyalty:Workers:Enabled` (biến môi trường `Loyalty__Workers__Enabled`) | `IConfiguration` (section `Loyalty:Workers`, bool) — `LoyaltyWorkersOptions.Enabled` | **`false`** | `false` cho tới khi vận hành bật có chủ ý | **Cờ duy nhất đăng ký worker**: `true` ⇒ `LoyaltyApplicationModule.OnApplicationInitializationAsync` đăng ký `LoyaltyExpiryWorker` (24 giờ/lần, `RunOnStart`) **và** `LoyaltyOrphanRedemptionWorker`; `false` ⇒ không đăng ký worker nào. Chưa có giá trị trong `appsettings*.json`. Đổi cần **khởi động lại** Host. Bật ở nhiều instance cần Redis chung (nợ §1.2 #2). |
| `Loyalty:AdjustApprovalThreshold` | **ABP Setting** (`AbpSettings`; phạm vi Default/Configuration/Global/Tenant, loại trừ User) | **null (trống)** | Do **kế toán điền** (`LOY-001-Q6`); không seed | Trống ⇒ **mọi** điều chỉnh phải duyệt (`PendingApproval`, fail-closed); `|amount| ≤ ngưỡng` ⇒ `Applied` ngay. |
| `Loyalty:AdjustApprovalRequireDifferentUser` | **ABP Setting** | `false` | Theo chính sách kế toán | `true` ⇒ người duyệt ≠ người tạo. Đang tắt (đúng SRS). |
| `Loyalty:OrphanAutoVoidEnabled` | **ABP Setting** | `false` | **`false`** | `true` ⇒ worker lô tiêu mồ côi được `void` khi **chứng minh** đơn không tồn tại (probe `IOrderExistenceProbe`). `false` ⇒ chỉ phát hiện + báo, **0** ghi. Chỉ có tác dụng khi `Loyalty:Workers:Enabled = true`. |
| `Loyalty:OrphanRedemptionGraceHours` | **ABP Setting** | `24` | `24` | Ân hạn (giờ) trước khi coi lô tiêu gắn `orderId` là ứng viên mồ côi. |
| `Loyalty:SeedRule:EarningRate` · `Loyalty:SeedRule:MinRedeemAmount` · `Loyalty:SeedRule:MaxRedeemPercentOfOrder` (biến môi trường `Loyalty__SeedRule__EarningRate` …) | `IConfiguration`, **chỉ đọc bởi `DbMigrator`** (`LoyaltyProgramRuleDataSeedContributor`) | **không có** ở `appsettings.json`; fixture ở `src/eCommerce.DbMigrator/appsettings.Development.json` (`0.0001` / `10` / `50`, ghi rõ "fixture, không phải giá trị kinh doanh") | **Người điền** giá trị thật qua biến môi trường/secret store lúc chạy `DbMigrator`; **không** commit | Thiếu hoặc không hợp lệ **bất kỳ** khoá ⇒ **không seed** + log `Warning` "tenant {t} chưa có rule Loyalty hiệu lực — POS có khách sẽ ném 0002". Đủ khoá ⇒ seed **một** rule `[hôm nay VN, ∞)`, `PointExpiryDays = NULL`, idempotent (bỏ qua nếu tenant đã có rule hiệu lực). Cổng không có rule ⇒ `0002` (fail-closed). |

- **Không** có secret mới, **không** có biến môi trường hạ tầng mới (không đổi compose/CI/Dockerfile). Đổi 4 ABP Setting bằng endpoint
  `setting-management/*` của ABP (tiền lệ `docs/ops/PRC-001-deploy.md` §2, `docs/ops/ADDR-003-deploy.md` §2) — không cần deploy lại; nhà cung cấp `Configuration`
  cũng bật nên có thể đặt qua section `Settings`. Không commit giá trị production vào repo (O1).
- 🚨 **`DbMigrator` đọc môi trường**: từ `W31-2c`, `Program.cs` đặt `Configuration.EnvironmentName` theo `ASPNETCORE_ENVIRONMENT` rồi `DOTNET_ENVIRONMENT`;
  **không đặt/rỗng ⇒ chỉ `appsettings.json`** (không nạp tệp Development). **Production tuyệt đối không đặt `Development`** khi chạy `DbMigrator` —
  nếu không, fixture `0.0001`/`10`/`50` sẽ được seed làm rule thật. Biến môi trường vẫn thắng tệp.
- Phụ thuộc hạ tầng có sẵn: Redis 7 (khoá phân tán `loyalty:*` — `AbpDistributedLocking`), PostgreSQL 17 (cần extension `btree_gist`, migration 1 tự `CREATE EXTENSION IF NOT EXISTS`;
  role chạy `DbMigrator` phải đủ quyền tạo extension nếu chưa có — `Tax` đã dùng chung nên thường đã có).
- Quyền mới: `eCommerce.Loyalty` · `.View` · `.Redeem` · `.Adjust` · `.Adjust.Approve` · `.Expire` (khai ở **cả hai nơi** — thiếu một nơi ⇒ `403` cho mọi người kể cả `admin`;
  lưới `BatBienPhanQuyenTests.TC02b`). Permission mới **không** tự cấp cho role `admin`: phải chạy `DbMigrator` (cấp theo seed) và người quản trị gán cho vai.
  **Không** gán `Loyalty.View` cho vai khách (`D-500` Q2).

## 3. Thứ tự triển khai

1. **Backup DB trước khi chạm schema** (K-01/M9): `pg_dump -Fc` ra tệp **ngoài repo** (ví dụ `artifacts/pg-dump/<PROD>-loy001.dump`; thư mục `artifacts/` đã `.gitignore`),
   ghi đường dẫn + kích thước tệp vào biên bản triển khai. Mật khẩu qua `PGPASSWORD`/`.pgpass`, **không** đưa vào tham số dòng lệnh hay log (bài học 4). DB dev đã có hai bản:
   - trước migration 1: `artifacts/pg-dump/N223-W31-2.dump` = **4.005.061 byte** (xem cảnh báo số byte ở §1.2);
   - trước migration 2: `artifacts/pg-dump/N229-W31-4.dump` = **4.047.200 byte** (gitignored; đã kiểm `stat`, 13/12/2026).
2. **Chốt điều kiện vào production** — chỉ khi R1–R5 ở §1.1 đã có quyết định của người **và** có biên bản người ký merge `main`. Nếu chưa: dừng ở dev/staging không có dữ liệu khách thật.
3. **Merge code BE trước** (`feat/gd3-wp31-diem-thuong` → `tich-hop/gd3-2` → `main`), sau đó **FE** (màn `loyalty` + `packages/api-client`). Lý do: FE gọi 8 route `v1` có trong
   `schema.d.ts`; FE ra trước BE sẽ gọi route chưa có (`404`). CR POS **phải** đi cùng đợt với migration Loyalty (`D-168` (6), `D-489` (2)(b)); không cherry-pick rời.
   Không merge song song với luồng khác sửa `eCommerce.slnx` (O7).
4. **Build binary mới**: `dotnet build eCommerce.slnx --no-incremental` (kỳ vọng 0 error, 0 warning mới so với baseline 8 warning).
5. **Kiểm trước khi tạo unique của migration 2** (đọc-chỉ, trên DB đích, **trước** khi chạy `DbMigrator`; `D-503` Q2 (c), arch R9):
   ```sql
   SELECT "TenantId", "CustomerId", "TicketId", count(*)
   FROM "LoyAdjustmentRequests"
   GROUP BY 1, 2, 3
   HAVING count(*) > 1;
   ```
   Kỳ vọng **0 dòng**. Bảng chưa tồn tại (DB chưa áp migration 1) hoặc 0 dòng ⇒ bỏ qua. Có nhóm trùng ⇒ **dừng** (`CREATE UNIQUE INDEX` sẽ tự thất bại), **không** xoá/sửa dòng
   (sửa dữ liệu thật là vùng cấm), báo ORCH mở tệp `LOY-001-blocked` (đuôi `.md`) trong thư mục inbox của `docs` và hỏi người. DB dev lúc áp ở `N229`: nhóm trùng = **0**, bảng = 0 dòng.
6. **Áp migration bằng binary MỚI qua `DbMigrator`** (M5) — **KHÔNG** `dotnet ef database update` (M6, `D-75`): `dotnet run --project src/eCommerce.DbMigrator`
   (môi trường **không** phải `Development`; truyền `Loyalty__SeedRule__*` nếu người đã chốt giá trị — xem §2). `DbMigrator` áp **hai** migration theo thứ tự:
   1. `20261212003706_Added_Loyalty_Points`
   2. `20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique`
7. **Kiểm DB thật** (không tin `exit=0`):
   - `SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%Loy%' ORDER BY 1;` → đúng **2** dòng, đúng thứ tự trên.
   - 7 bảng tồn tại: `SELECT tablename FROM pg_tables WHERE tablename LIKE 'Loy%' ORDER BY 1;` → **7** dòng (`LoyAccounts`, `LoyAdjustmentRequests`, `LoyConsumptions`, `LoyCreditLots`, `LoyLedgerEntries`, `LoyProgramRules`, `LoyRedemptions`).
   - **Sáu unique trên bảng multi-tenant có `NULLS NOT DISTINCT`** (M7; `TenantId` của dữ liệu host là `NULL`):
     ```sql
     SELECT c.relname, i.indisunique, i.indnullsnotdistinct
     FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
     WHERE c.relname IN (
       'UX_LoyAccounts_TenantId_CustomerId',
       'UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType',
       'UX_LoyRedemptions_TenantId_IdempotencyKey',
       'UX_LoyRedemptions_TenantId_OrderId',
       'UX_LoyRedemptions_TenantId_RetailBillId',
       'UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId')
     ORDER BY 1;
     ```
     → phải thấy **đủ 6 dòng**, mỗi dòng `indisunique = t` **và** `indnullsnotdistinct = t`. Hai index có bộ lọc (`…_OrderId` ⇒ `WHERE "OrderId" IS NOT NULL`, `…_RetailBillId` ⇒ `WHERE "RetailBillId" IS NOT NULL`)
     còn phải thấy đúng mệnh đề `WHERE` trong `SELECT indexdef FROM pg_indexes WHERE indexname = '…'`. Thiếu cờ = ràng buộc mất tác dụng im lặng.
     (Test bất biến liệt kê đích danh 9 tên — 6 tên trên + `UX_LoyCreditLots_SourceLedgerEntryId` + `UX_LoyConsumptions_RedemptionId_CreditLotId` + `EX_LoyProgramRules_Tenant_Window`; tổng NND toàn schema ở `PostgreSqlSchemaTests` = **127**.)
   - `CHECK`: `SELECT conrelid::regclass AS bang, count(*) FROM pg_constraint WHERE contype='c' AND conrelid::regclass::text LIKE '"Loy%' GROUP BY 1 ORDER BY 1;` → `LoyAccounts` 1 · `LoyAdjustmentRequests` 2 · `LoyConsumptions` 1 · `LoyCreditLots` 1 · `LoyLedgerEntries` 2 · `LoyProgramRules` 2 · `LoyRedemptions` 3 (tổng **12**).
   - `EXCLUDE` + trigger + extension: `SELECT conname FROM pg_constraint WHERE conname = 'EX_LoyProgramRules_Tenant_Window';` → 1 dòng · `SELECT tgname FROM pg_trigger WHERE tgname = 'LoyLedgerEntries_AppendOnly' AND NOT tgisinternal;` → 1 dòng · `SELECT extname FROM pg_extension WHERE extname = 'btree_gist';` → 1 dòng.
   - Tên bảng/index/CHECK khớp hằng trong `modules/Loyalty/eCommerce.Loyalty.EntityFrameworkCore/LoyaltyDbContextModelCreatingExtensions.cs`; test hàng rào `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs` + tệp `Assets/schema.sql` (sinh lại cho cả hai migration).
8. **Rule điểm trước khi bật** (hành động dữ liệu, **không** làm lúc triển khai): mỗi tenant cần rule hiệu lực, nếu không POS có khách ném `0002`:
   ```sql
   SELECT "TenantId", count(*) FROM "LoyProgramRules"
   WHERE "IsActive" AND NOT "IsDeleted" AND ("EffectiveTo" IS NULL OR "EffectiveTo" > CURRENT_DATE)
   GROUP BY 1;
   ```
   Mỗi tenant định bật ⇒ ≥ 1 dòng. Giá trị do **người** điền (R4); `ops` không tự đặt.
9. **Cờ**: giữ `Loyalty:Workers:Enabled=false`, `OrphanAutoVoidEnabled=false`, `AdjustApprovalThreshold` trống, trừ khi người quyết khác. Bật worker chỉ sau khi đóng nợ §1.2 #2 (nếu nhiều instance) và có người xác nhận.
10. **Kiểm sau triển khai** (§5) rồi mới coi là xong.

## 4. Đường lùi (bắt buộc)

Nguyên tắc: **không `Down`/`DROP` dữ liệu sổ cái điểm ở production** — `LoyLedgerEntries` append-only (trigger chặn `UPDATE`/`DELETE`; sửa sai bằng bút toán đảo), `Down` của migration 1 xoá **toàn bộ**
7 bảng + trigger + function. Không có cờ "POS ghi điểm không lô" (`D-168` cấm).

| Thay đổi | Đường lùi | Ghi chú |
|---|---|---|
| Worker hết hạn/mồ côi chạy sai hoặc quá tải | Đặt `Loyalty:Workers:Enabled=false` (hoặc bỏ khoá) rồi **khởi động lại Host** ⇒ 0 worker được đăng ký. Riêng auto-void: `Loyalty:OrphanAutoVoidEnabled=false` theo tenant/Global (không cần khởi động lại; vẫn là mặc định). | Bút toán `Expire`/`VoidRedeem` đã ghi **không** tự xoá (append-only). Idempotency `LoyaltyExpire:{t}:{kỳ}` chặn nhân đôi khi bật lại. 0 code, 0 migration. |
| Điều chỉnh điểm tạo ra quá nhiều / sai | Đặt `Loyalty:AdjustApprovalThreshold` về **trống** (mọi điều chỉnh phải duyệt) và/hoặc thu quyền `Loyalty.Adjust`/`Loyalty.Adjust.Approve` của vai. Yêu cầu sai đã `Applied`: sửa bằng yêu cầu điều chỉnh **mới** (bút toán đảo), **không** sửa tay DB. | Điều chỉnh trùng `ticketId` bị chặn không hạn (migration 2); ticket đã dùng, kể cả `Rejected`, cần ticket mới (SRS v0.12 §7.3). |
| Lô tiêu (`redeem`) nhầm | `void` đúng lô (`Applied → Voided`, hoàn lô theo `Consumption`) qua `Loyalty.Redeem`; đơn đã có lô tiêu ⇒ redeem lại trả `Loyalty:0010`, cần xử lý bằng `void` + đơn mới. | `D-503` Q1. Không xoá dòng. |
| **Migration 2** `20261212163116_…_Ticket_Unique` | **(a) chưa merge `main`**: bỏ commit `2aac521c` (và các phần phụ thuộc) hoặc `dotnet ef migrations remove` do `be` chạy (một chủ migration); nếu DB dev đã áp, người đưa DB về migration trước (restore từ `artifacts/pg-dump/N229-W31-4.dump`, đúng trạng thái **trước** migration 2) rồi mới `remove`. **(b) đã merge `main`**: **không** sửa migration; thêm migration **mới** chỉ `DropIndex` `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` + gỡ nhánh `catch 23505` theo tên ở `LoyaltyAdjustmentWriter` + `PostgreSqlSchemaTests` NND **127 → 126** + bỏ tên khỏi `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` + sinh lại `schema.sql`. | Gỡ index **không mất dữ liệu** — chỉ mất lưới chống trùng không hạn; guard idempotency theo TTL (`LoyaltyAdjustment:{t}:{c}:{ticketId}`) vẫn còn. `migrations remove` và việc đưa DB về trạng thái trước do `be`/người làm; agent **cấm** `dotnet ef database update` (M6). |
| **Migration 1** `20261212003706_Added_Loyalty_Points` | **(a) chưa merge `main` và DB không có điểm thật**: `Down()` được phép trên **DB dev/tạm** (drop trigger + function trước, rồi 7 bảng; giữ `btree_gist` vì `Tax` dùng chung — `be` đã chạy `Down` sạch ở `N223` trên DB tạm `loy_scratch_n223b`) hoặc `pg_restore` từ `artifacts/pg-dump/N223-W31-2.dump` (4.005.061 byte, trước migration 1). **(b) đã có điểm thật (hoặc đã merge `main`)**: **KHÔNG** chạy `Down`/`DROP`. Để 7 bảng lại, tắt hành vi bằng cờ + revert code (hàng kế); nếu buộc phải bỏ bảng ⇒ xuất `LoyLedgerEntries` ra tệp **trước** (SRS §11) và cần dòng `D-xx` + người duyệt. | Migration **expand-only**, 0 bảng cũ bị đổi. Bảng rỗng/không còn phục vụ khi tắt worker. Khi `__EFMigrationsHistory` còn dòng migration đã gỡ khỏi assembly: vô hại (EF bỏ qua), **không** tự xoá dòng lịch sử. |
| Mã `LOY-001` lỗi cần bỏ | `git revert` **đúng** commit chạm Loyalty/POS/hợp đồng, theo thứ tự ngược (mới → cũ), lấy SHA bằng `git log --oneline origin/tich-hop/gd3-2..HEAD -- modules/Loyalty src/eCommerce.HttpApi/Controllers/LoyaltyController.cs`. Các commit chính (tham khảo, 13/12/2026): vòng sửa REV `2aac521c` (BE + migration 2) · `efc830b7` (metric + 4 ETO) · `bf64a5cb` (workers + probe) · `cc6e051d` (redeem/void/adjust/approve/reject) · `9de5ff4d` (AppService đọc + controller v1 + permission/Setting/seed) · **`f415e1db` (CR POS)** · `6d0a636a` + `1860f033` (cổng A1–A3) · `620216f8` (`Customers`) · `0106fe7f` (EF + migration 1) · `a16ec44d` (khung module). FE: `85f702c0` · `58984491` · `2f713e4a`. | **CR POS và đăng ký module Loyalty revert CÙNG NHAU** (arch §4.1 (3)): POS cũ gọi `ICustomerLedger` bằng hai method cũ còn nguyên nên chạy lại được. Revert **FE trước, BE sau** (ngược thứ tự merge). **Không** revert tệp migration nếu DB đã áp (xem trên). Sau revert phải sinh lại `openapi.v1.json`/`schema.d.ts` (`pnpm gen:api`) và `schema.sql` cho khớp. |
| `eCommerce.slnx` | Revert chung với commit thêm 4 project Loyalty. Không đụng `Directory.Packages.props`/`pnpm-lock.yaml` (WP-31 không đổi). | O7: không revert/merge song song với luồng khác sửa `eCommerce.slnx`. |

- Mất dữ liệu ngoài ý muốn trên DB dev/staging: `pg_restore` từ dump bước 1 §3 (dev: `artifacts/pg-dump/N229-W31-4.dump` hoặc `N223-W31-2.dump`), rồi áp lại bằng `DbMigrator` mới.
- Sau revert/tắt cờ: Host khởi động được, `GET /health-status` = `200`; nếu còn đăng ký worker, log có "JOB … bắt đầu một lượt" (khi tắt thì **không** còn dòng này).

## 5. Cổng (số đo thật)

Số liệu chép từ `docs/nhanh/handover-n229.md` (ORCH đã chạy lại), **không** đo lại bởi `ops` trong phiên này.

| Lệnh / kiểm | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error / 8 warning** (= baseline, không mới) | `handover-n229.md` §1 |
| `dotnet test test/eCommerce.Tests` (unit) | **3557** ca (baseline đầu phiên 3538, +19), 0 đỏ | `handover-n229.md` §1 |
| `dotnet test test/eCommerce.IntegrationTests` | **486/486** (477 + 9 ca mới); ORCH chạy lại riêng nhóm Loyalty/Schema: **89/89** | `handover-n229.md` §1 |
| Playwright `apps/admin-web/e2e/10-diem-thuong.spec.ts` | **14/14** (13 + `TC-59c`); phiên qua nửa đêm nhưng spec không so ảnh nên không dính baseline ảnh phụ thuộc ngày | `handover-n229.md` §1, §5 #8 |
| FE: `pnpm lint` · `pnpm typecheck` · `pnpm test` · `check:i18n` · `gen:api` | lint `exit 0` (0 error) · typecheck `exit 0` · vitest **272/272** (+1) · i18n vi = en = **1977** · `gen:api` **không đổi** `schema.d.ts` | `handover-n229.md` §1 |
| Negative control `NC-78…NC-82` | đỏ → xanh, SHA256 trước = sau | `handover-n229.md` §1; testplan §18 |
| Testplan | §18, `check-agent-artifact -Kind testplan … -Srs …` `exit 0` (**24/24** BR có test) | `docs/tests/LOY-001-testplan.md` |
| Review F5 (`rev` vòng 2) | **`VERDICT: PASS`** · P1 = 0 · P2 = 0 · P3 = 4; `check-agent-artifact -Kind review` `exit 0` | `docs/reviews/LOY-001-review.md` |
| Tài liệu | DOCREV vòng 10 `DOC-OK` (P1 0 · P2 0 · P3 1) · `check-feature-doc.ps1 -WP14` `exit 0` (24/24) · `kiem-link-tai-lieu.ps1` PASS · `hooks.test.mjs` **49/49** | `handover-n229.md` §1 |
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, G3) | **Chưa chạy ở `N229`** (hàng `F4–F5` chỉ G4/G5). Đã `exit 0` trên worktree sạch ở `N226` và `N227` (xem `handover-n226.md`, `handover-n227.md`). Số cuối cùng cho nhánh này: ORCH ghi khi đóng `W31-5`. | `handover-n229.md` §2 |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6) | **G6 (D-447) lần 3 xanh**: `gh workflow run ci.yml --ref feat/gd3-wp31-diem-thuong` — run `49035048101`, attempt 1, headSha `1a54c6a915518bdcceb6e3498c55ade0a45e69be`, Linux; 3 job `cong-15-buoc` · `e2e-playwright` · `openapi-drift` đều `success`; `Evidence.json` verdict `Passed`, **27/27 bước** (tối thiểu 12): unit 3557 · integration 486 · E2E 167/167 · mermaid 215 tệp 0 lỗi · DB bất biến 25/25 · test cổng 76/76 · bước 26 Web Admin E2E 8 luồng (105,1 s) · bước 27 so ảnh 27 route (UI-41) 235,5 s: visual **92 passed, 0 skipped**, 0 ca `eCommerce:Loyalty:0002`. Hai lần đỏ trước: `D-505` (TC-FE-11 không có rule điểm trên DB CI) và `D-506`..`D-510` (rebaseline hẹp 27 PNG trong container Linux, fixture visual tự cấp rule điểm — hồi quy skip im lặng 4 ca print-bill do `Loyalty:0002`). | `artifacts/agents/n231-ci/lan3/bang-chung-1a54c6a915518bdcceb6e3498c55ade0a45e69be/Evidence.json` + `gate.log` (ORCH tải và đọc); `docs/tests/LOY-001-testplan.md` mục 20 |
| Kiểm tài liệu của phiên `N230` cho tệp này | `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` | ORCH chạy lại; kết quả ghi trong báo cáo `ops` N231 |

- G6 chỉ lấy được trên Linux/CI (`D-447`); Windows `-DayDu` đỏ tất yếu ở so ảnh (`D-335`) và `pnpm build` `EPERM symlink` — **không** dùng làm G6.
- `agent ops` **không** tự chạy build/test/`kiem-tat-ca` trong phiên này (ORCH đo).

### Kiểm sau triển khai (thủ công)

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF `apps/admin-web`) | **`200`** |
| 8 route `/api/v1/loyalty/**` (ví dụ `GET balance`, `GET adjustments`, `POST adjust`) **không** token | **`401`** |
| Cùng route **có** token thiếu quyền `Loyalty.*` tương ứng | **`403`** (đo bằng test tích hợp; probe runtime `403` có thể vẫn "CHƯA ĐO" — nợ `D-252`, không ghi "403 OK" khi chưa đo) |
| `POST /api/v1/loyalty/adjust` thiếu `ticketId`/`reason` | `eCommerce:Loyalty:0017` (400) |
| `redeem` không có header `Idempotency-Key` (route `/api/app/loyalty/redeem`, token hệ thống) | `eCommerce:Loyalty:0006` (400) |
| `redeem` thứ hai cho cùng `orderId` | `eCommerce:Loyalty:0010` (409), **không** `500` |
| `GET /api/v1/loyalty/balance?customerId=<id không tồn tại>` | `eCommerce:Loyalty:0004` — FE hiển thị cảnh báo "không tìm thấy khách" (không phải "chưa có tài khoản") |
| Cờ | `Loyalty:Workers:Enabled=false` ⇒ log **không** có "JOB … bắt đầu một lượt" của hai worker Loyalty; nếu bật thì có dòng này mỗi 24 giờ và lúc khởi động |
| `LoyAccounts`/`LoyLedgerEntries`/`LoyRedemptions` trên production ngay sau triển khai | **0** dòng (chưa bật POS tích điểm) |
| Sổ cái append-only | `UPDATE "LoyLedgerEntries" …` trên **DB dev/tạm** bị trigger chặn (`restrict_violation`); **không** thử trên production |
| Rule điểm theo tenant định bật | ≥ 1 rule hiệu lực (§3 bước 8), nếu không POS có khách ném `0002` |
| FE: mở `/{business}/loyalty` | 3 trạng thái tải/rỗng/lỗi; tab điều chỉnh/chờ duyệt chỉ hiện đúng quyền; `403` server ⇒ trạng thái từ chối; `0004` ⇒ cảnh báo, không nút "Thử lại" |

## 6. Khi hỏng — ai gọi

- **Tính điểm/tiêu/hoàn/điều chỉnh sai, mã `Loyalty:xxxx` sai nhánh, yêu cầu kẹt `0016`/`0005`**: gọi **`be`** (chủ `LoyaltyEarnGateway`, `LoyaltyRedemptionWriter`, `LoyaltyAdjustmentWriter`, `LoyaltyAppService`).
- **Hợp đồng liên module (`ILoyaltyEarnGateway`, `ICustomerLedger`, `IOrderExistenceProbe`, 4 ETO) đổi hình dạng / ranh giới module**: gọi **`arch`**.
- **Worker không chạy / chạy quá tải, cờ/nhịp sai** (`Loyalty:Workers:Enabled`, `OrphanAutoVoidEnabled`, `OrphanRedemptionGraceHours`): gọi **`ops`** (cấu hình); lỗi thuật toán/tải theo số khách: **`be`**.
- **Migration / bảng / index unique `NULLS NOT DISTINCT` sai, `DbMigrator` hỏng, nhóm trùng chặn `CreateIndex` của migration 2**: gọi **`ops`** (chạy `DbMigrator` bằng binary mới, kiểm DB thật, `pg_dump`/`pg_restore`). **Không**
  `dotnet ef database update`, **không** `Down`/`DROP` ở production, **không** xoá/sửa dòng trùng — chuyển người.
- **`DbMigrator` seed nhầm rule fixture (`ASPNETCORE_ENVIRONMENT=Development` ở production) hoặc thiếu rule ⇒ `0002` chặn POS**: gọi **`ops`** để xác nhận môi trường; giá trị rule **chuyển người/kế toán** (R4), `ops` không tự đặt số.
- **Test/negative control thiếu, `schema.sql` lệch migration**: gọi **`qa`** (xem §1.2 1b, #2); `be` nếu phải đổi lớp cơ sở.
- **Điểm chặn R1–R5, quyết định `TẠM CHỐT` `D-503`/`D-504`, route kho POS không `[Authorize]`**: **chuyển người** — `ops` **không** tự xử, không đổi code Inventory/POS.
- **FE `loyalty` hiển thị sai / `schema.d.ts` lệch**: gọi **`fe`**; lệch OpenAPI do BE đổi hợp đồng: **`be`** rồi `pnpm gen:api`.
- **Không chắc về secret/NCC/production (ví dụ giá trị rule seed thật)**: báo **ORCH** để mở `blocked`, không tự xử.

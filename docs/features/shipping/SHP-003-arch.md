# `SHP-003` — Kiến trúc phần code (WP-28 / `W28-1`)

> Vai **ARCH**, chuỗi `gd3-3`, hàng `W28-1` (bước F2), nhánh `feat/gd3-wp28-cod`. **Vòng 4 (hiện hành, N286)** — gắn SRS **v0.16**, chỉ sửa chữ, không đổi hành vi/`D-xx`:
> đóng P3 #13 (§3.6 `0308` ở bước 9 (e)), #14 (§2.2 `CodApprovalPolicy` không ném/không đếm trần; thứ tự khoá → tra phát lại → `0313` → `0302` → `0304` → `0308` → duyệt → INSERT; §7.1 BR-07)
> của [`SHP-003-arch-docreview.md`](../../reviews/SHP-003-arch-docreview.md) vòng 2, và dòng `0309` §3.6 (xung đột `xmin` khi ghi chuyển trạng thái `ShpCodAdjustments`, khớp SRS §6.2 v0.16).
> N287 (lát `W28-2a`) — **chỉ sửa chữ**: P3 #15 (§2.2), #16 (§6, R9), #17 (§6, §7.2) của [`SHP-003-n286-docreview.md`](../../reviews/SHP-003-n286-docreview.md), theo điều kiện của [biên bản 22/12 WP-28](../../bien-ban-duyet-gd3-3-wp28-2026-12-22.md); vẫn là vòng 4.
> N288 (sau lát `W28-2b1` `0e1fc819`, `W28-2b2` `fb96d1bc`) — **chỉ sửa chữ cho khớp code**: §3.1, §3.2, §3.4 (`CodProviderGate`, `D-636`), §3.6, §5.1–§5.4, §6 (phạm vi còn lại của `W28-2c`/`W28-2d`); vẫn là vòng 4.
> N289 (sau lát `W28-2c` `ae1197f6`) — **chỉ sửa chữ**: hiện trạng §3.1, §3.2, §3.7, §5.2; thêm luật `D-637` (2) vào §5.2 (nêu `D-638` còn đề xuất); §6 tách `W28-2d` thành `W28-2d1`/`W28-2d2`; số dòng code đã dịch ở §5; vẫn là vòng 4.
> N289 (sau lát `W28-2d1` `dec925d7`) — **chỉ sửa chữ cho khớp code**: §5.2–§5.4, §5.6, §6; thêm ràng buộc và nợ cho `W28-2d2` (§5.5, §6); mở **một** câu hỏi cho người `SHP-003-AQ7` (`TC-21` (a)(b), §9.2); vẫn là vòng 4.
> N290 (sau lát `W28-2d2` `72a03451`, `W28-2e` `1865313e`, `W28-2f` `7d9aeaef`) — **chỉ sửa chữ cho khớp code**: §3.1, §3.2, §3.5–§3.7, §5.1–§5.6, §6; §5.5 ghi `D-639` (3)–(6). `D-638`, `D-640`, `D-641`, `D-642` còn đề xuất, **không** áp; vẫn là vòng 4.
> N292 (hàng `W28-4`, trước khi `be` sửa code) — **đổi thiết kế** theo `D-645` (§5.2: xung đột `xmin` sau lời gọi hãng cũng vào lưới `D-637` (2)) và `D-646` (§5.6: handler `ShipmentCreatedEto` một UoW có transaction bao guard + ghi); §5.2 ghi đủ bốn điều kiện cấm bật adapter COD thật. SRS không đổi, 0 migration.
> Vòng 3 (N285) gắn SRS **v0.15**: áp [`SHP-003-arch-docreview.md`](../../reviews/SHP-003-arch-docreview.md) (P2 #1 ⇒ S13: kiểm trạng thái/trần/`New = Old`/duyệt sau tra phát lại, `TC-58` (c)(d); 11 P3: số method/khoá, đếm CHECK `:797`, test kiến trúc Sales mới, khuôn handler, tệp `OrderErrorCodes`, `TC-27`/`TC-28`, khoá đối soát tay, cỡ diff, `23505` `…_AttemptNo`, nhãn backfill) và bảng khoá SRS §8.2.
> Vòng 2 (N285) gắn SRS **v0.14** (đã áp S1–S12),
> áp `D-626`…`D-630` + `AQ4` theo `D-504`/`D-515` (1): handler Sales vào phạm vi (lát `W28-2f`), handler `CodLineMatchedEto` sang WP-29, phân loại ETO,
> quét bù theo tenant, không adapter mô phỏng. Vòng 1 (N285) gắn SRS v0.13 — lịch sử.
> Tài liệu này **chỉ thiết kế** phần code của [`shp-003-cod-thu-ho-doi-cod.md`](./shp-003-cod-thu-ho-doi-cod.md) (sau đây gọi **SRS**, bản **v0.16**;
> chữ ký người: [biên bản gd3-3](../../bien-ban-duyet-gd3-3-2026-12-22.md) dòng 10). **Không** code, **không** sinh migration, **không** sửa SRS.
> Chỗ thiết kế buộc lệch SRS ⇒ §9.1 (SRS-delta, `ba` sửa). Câu cần quyết ⇒ §9.2 (ORCH đưa `decider`).
> Khuôn tài liệu: [`SHP-002-arch.md`](./SHP-002-arch.md), [`SHP-001-arch.md`](./SHP-001-arch.md).
> Quyết định áp dụng: `D-17`, `D-82`, `D-114` (P1, P4, P5, P12, M4), `D-117`, `D-118`, `D-120`, `D-123`, `D-125`, `D-504` (khuôn), `D-515`, `D-525`, `D-534`,
> `D-562`, `D-563`, `D-564`, `D-596`…`D-608`, `D-624`, `D-625`; vòng 2: `D-626`, `D-627`, `D-628`, `D-629`, `D-630` ([decisions](../../nhanh/decisions.md)).
> Phần Sales (lát `W28-2f`) thực thi CR-1 của [`sal-003-state-machine-4-truc.md`](../sales/sal-003-state-machine-4-truc.md) §7.5 (hàm `Order.CapNhatCodTheoVanDon`, mã `eCommerce:Order:0013`).
>
> **Module chủ của mọi bảng/DTO/ETO/worker dưới đây: `ShippingHub`** — trừ chỗ ghi rõ "thay đổi chéo" (`src/`, `shared/`).
> Mọi `file:dòng` ở §1 đọc trong phiên N285 bằng `codegraph_explore` + `Read`/`Grep`. Chỗ ghi **"chưa đối chiếu"** là chưa mở code — `be` đo trước khi dựa vào.
>
> 📄 **Loại tài liệu:** `-arch` là tài liệu bổ trợ, **ngoài** mẫu 16 mục của `check-feature-doc.ps1 -WP14`.

graph: `codegraph_explore "ShippingHubErrorCodes ShippingHubLockKeys ShippingHubSettingNames ShippingMoney ToVndMinorUnits ShipmentDiscrepancyKind"` -> mã chỉ `01xx`+`02xx`, `0106 CodChangeNotAllowed` đã có, khoá chưa có `cod-*`, 18 setting, `ToVndMinorUnits` ném `ArgumentOutOfRange` với số âm; `codegraph_explore "ShipmentDiscrepancyWriter ShipmentDiscrepancy ShipmentEtoFactory ShipmentCreatedEto ShipmentDeliveredEto IEventCoverageProbe"` -> `ShipmentCreatedEto`/`ShipmentDeliveredEto` đều là `INotificationEvent`, writer chống trùng theo BR-013; `codegraph_explore "CodLineMatchedEto ShipmentController ResolveDiscrepancyAsync …"` -> **0** ký hiệu `CodLineMatchedEto`; `codegraph_explore "ShippingHubApplicationModule … IdempotencyGuard ThucThiAsync"` -> 3 worker sau cờ, guard `ThatBai` cho chạy lại **không** so payload.

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đã có (đọc từ code — SHP-001/SHP-002 đã dựng)

| Thành phần | Hiện trạng | Bằng chứng |
|---|---|---|
| Entity `Shipment` | `Entity<Guid>, IMultiTenant` (không `AggregateRoot`); `CodAmount`/`CodCurrency` setter `private`; `ProviderTrackingCode`, `ConfirmedAtUtc`; `RowVersion` = `xmin` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:20`, `:35`, `:38`, `:46-47`, `:72` |
| Hàm quy số nguyên đồng (`QuyDong()`) | `ShippingMoney.ToVndMinorUnits` — số âm ⇒ `ArgumentOutOfRangeException` (`:17-18`), phần lẻ/ngoài `long` ⇒ `0111` (`:21-25`) | `modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingMoney.cs:15-28` |
| Mã lỗi | `0101`–`0113` + `0201`–`0210`; **0** mã `03xx`. ⚠️ `0106 CodChangeNotAllowed` ("cấm tự động hoá đổi COD — ADR-07" của `SHP-001`) **đã có** — luồng `SHP-003` **không** dùng mã này | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubErrorCodes.cs:13`, `:31`, `:46`, `:57-90` |
| Map HTTP ở Host | khối `0101`–`0113` (`:540-552`), `0201`–`0210` (`:556-565`) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:537-565` |
| Test map Host | `Assert.Equal(23, hangSo.Count)` | `test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs:229` |
| Khoá phân tán | `ShippingHubLockKeys` 7 hàm, không tiền tố `ecommerce:`, tenant `null` ⇒ `"host"` (`:10`, `:51`); **chưa** có khoá `cod-*` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingHubLockKeys.cs:7-59` |
| Setting | 18 khoá `ShippingHub.*`; `Defaults` là `int`/chuỗi; phạm vi gồm `TenantSettingValueProvider` | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubSettingNames.cs:9-37`, `:52-75`; `modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingHubSettingDefinitionProvider.cs:13-50` |
| Test đếm setting | `S37_Setting_dung_18_khoa…` `Assert.Equal(18, …)` | `test/eCommerce.Tests/ShippingHub/ShippingHubOptionsSettingsDiTests.cs:61-65`, `:81` |
| Options hãng | `ShippingHubOptions.GetProvider` + `ShippingHubProviderOptions` (chưa có mục `Cod`); `AllowSimulation` mặc định `false` | `modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubOptions.cs:10-18`, `:21-56` |
| Factory adapter | bảng đăng ký `ProviderCode → Type`, mã lạ ⇒ `0101` | `modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/ShippingCarrierProviderFactory.cs:7`, `:14-38`; đăng ký `modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubApplicationModule.cs:44-48` |
| Cờ worker | `ShippingHub:Workers:Enabled` bind `:58-60`; tắt ⇒ log `Warning` + return `:71-78`; 3 worker `:80-82` | `modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubApplicationModule.cs:58-83` |
| `IIdempotencyGuard` | khoá phân tán theo khoá idempotency, chờ 5 s ⇒ `DangXuLy` (`:94-100`); `HoanThanh` ⇒ `TraVeKetQuaCu`/`XungDotPayload` (`:107-117`); **`ThatBai` ⇒ cho chạy lại, KHÔNG so `PayloadHash`** (`:124-126`); `xuLy` ném ⇒ `ThatBai` rồi ném lại (`:154-166`) | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27-34`, `:82-167` |
| Bảng lệch | `ShipmentDiscrepancyKind` 0–5 (`AmountMismatch = 3`); ctor `ShipmentDiscrepancy` ném với `UnmatchedEvent`, `AmountMismatch` thiếu một số tiền, `RunId` rỗng/> `RunIdMaxLength` | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/Shipments/ShipmentEventEnums.cs:36-55`; `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentDiscrepancy.cs:55-102` |
| Ghi lệch chống trùng | `ShipmentDiscrepancyWriter` (`Inserted`/`SeenAgain`, metric sau commit) | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDiscrepancyWriter.cs:11-21`, `:96-97`, `:104-110`, `:139-150` |
| ETO hiện có | `ShipmentCreatedEto : INotificationEvent` (có `CodAmount`); `ShipmentDeliveredEto : INotificationEvent`; `ShipmentDiscrepancyFoundEto : INotificationEvent` có `Kind` + tiền 2 loại | `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentEtos.cs:11`, `:23`; `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentDeliveryEtos.cs:41-64`, `:97-121` |
| Dựng ETO | `ShipmentEtoFactory` static; `DiscrepancyFound(d)` | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentEtoFactory.cs:11-16`, `:193-203` |
| Controller | `ShipmentController` `[Route("api/v1/shipping")]`, `[Authorize]` cấp class, uỷ quyền 1:1 `IShipmentAppService`; action gọi hãng mang `[UnitOfWork(isTransactional: false)]` cùng app service (`:36`, `:121`) | `src/eCommerce.HttpApi/Controllers/ShipmentController.cs:21-29`, `:117-123` |
| Test đếm action | `Assert.Equal(19, actions.Length)` · `Assert.Equal(19, typeof(IShipmentAppService).GetMethods().Length)` | `test/eCommerce.Tests/ShippingHub/ShippingHubLat2f2Tests.cs:61`, `:63` |
| Lệch đóng tay | `ResolveDiscrepancyAsync` (`Discrepancies.Resolve`) — không chạm yêu cầu COD | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:538-540`; `IShipmentAppService.cs:71` |
| Khuôn tạo vận đơn gọi hãng | `[Authorize]` + `[UnitOfWork(isTransactional: false)]` ở method; `0101` khi hãng chưa sẵn sàng | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:84-86`, `:113-116` |
| Quyền | hằng `eCommerceConsts.Permissions.Shipping` (từ `:516`); 15 `AddPermission` `:262-278`; test `Assert.Equal(15, hang.Count)` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:516-527`; `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:260-278`; `test/eCommerce.Tests/ShippingHub/ShippingHubLat2f1Tests.cs:429-432` |
| DbContext | 8 `DbSet` `Shp*` `:92-100`; `ConfigureShippingHub` gọi một lần `:532` | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:92-100`, `:532` |
| Model EF | tên bảng `:22-29`; NND annotation `:35`; `CodAmount` `numeric(18,4)` `:131-132`; `IsRowVersion` `:155`; partial unique `HasFilter` `:167-171`; CHECK `CodAmount >= 0` **đã có** (`CK_ShpShipments_TienKhongAm`, `:199-200`); CHECK `ShpDiscrepancies` theo `Kind` (`:365-366`, chỉ ràng `Kind IN (0,2)`) | `modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs` |
| Tên index/CHECK | `IndexNames`: 12 unique NND (`:117-123`), 10 thường (`:126-131`), 4 FK (`:134-140`); `CheckNames` 15 (`:144-168`) | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs:75-168` |
| Test model | `Assert.Equal(12, nnd.Count)` `:150`; `Assert.Equal(15, …)` CHECK `:356-359` | `test/eCommerce.Tests/ShippingHub/ShippingHubModelTests.cs` |
| Đếm NND toàn schema | `Assert.Equal(139L, …)` | `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs:258` |
| Test schema SHP-002 | `:256` `Assert.Equal(18, …)` đếm cột `ShpShipmentEvents` ⇒ **không đổi**; `:797` `Assert.Equal(15, …)` đếm **mọi** CHECK `CK_Shp%` ⇒ `15 → 25` cùng lát `W28-2a` (đo bởi DOCREV arch N285 #4) | `test/eCommerce.IntegrationTests/PostgreSqlShippingHubShp002SchemaTests.cs` |
| Migration cuối | toàn repo: `20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks`; ShippingHub: `20261214091433_Added_ShippingHub_DiscrepancyChecks` | `src/eCommerce.EntityFrameworkCore/Migrations/` |
| Phần COD của SHP-003 | **0** ký hiệu (`CodAdjust*`, `ShpCod*`, `ICodLedgerReader`, `CodLineMatchedEto`) | đồ thị N285 |
| `ReconciliationAppl.Contracts` / `CodLineMatchedEto` | **không có** trong code (ETO của `REC-003`, WP-29 sang chuỗi sau — `D-620`) | đồ thị N285 (0 kết quả) |
| `PosController` khuôn `RequestKey` body/header | SRS trích `PosController.cs:28-30,75-86` — **chưa đối chiếu** | — |
| `ShipmentStatus` số (`Delivered = 7`, `Cancelled`, `Returned`) | SRS trích `ShipmentEnums.cs:18`, `:20` — **chưa đối chiếu**; migration dựng số từ enum, không gõ tay | — |

### 1.2 WP-28 phải làm (IN)

1. Domain: 2 entity `ShipmentCodAdjustment`, `ShipmentCodRecord`; máy trạng thái yêu cầu (SRS §3.1–§3.2, một nguồn cạnh, NÉM) và số tiền (§3.3); 2 enum lưu DB mới; `ShipmentDiscrepancyKind` +`CodAdjustNotApplied = 6`, `CodAdjustUnknown = 7`; cổng hãng `ICodProviderClient`; 15 mã `0301`–`0315` + map Host.
2. **Một** migration EF `Added_ShippingHub_Cod` (2 bảng, 1 cột, 4 unique NND, 4 index thường, 10 CHECK, backfill `ShpCodRecords`) — §4.
3. Luồng đổi COD 2 bước: yêu cầu → (duyệt/từ chối) → OTP → xác thực → đọc lại → so-và-đặt; `Unknown`/`Failed` + `Discrepancy`; đóng tay `Unknown`.
4. `IShipmentCodAppService` (8 method) + 8 route trên `ShipmentController`; 5 quyền `Cod.*`; 7 Setting; 6 metric; 4 ETO.
5. Job đối soát COD + job nhặt yêu cầu treo (sau cờ `ShippingHub:Workers:Enabled`); handler `ShipmentCreatedEto` (tạo `ShpCodRecords`) + `ShipmentDeliveredEto` (đánh giá lại `Collected`) + quét bù.
6. `ICodLedgerReader` 2 method (`D-125`, `D-563`) + index partial `ShpShipments`.
7. **Phía Sales** (`D-117`, `D-626` — lát `W28-2f`): hàm so-và-đặt `Order.CapNhatCodTheoVanDon(Money codCu, Money codMoi, Guid adjustmentId)` + mã `eCommerce:Order:0013` `CodKhongKhopVanDon` (`409`; âm dùng lại `0011`) theo CR-1 `sal-003` §7.5; handler `IDistributedEventHandler<CodAdjustmentConfirmedEto>` ở `eCommerce.Sales.Application` (khuôn `OrderPaymentStatusHandler` **chỉ** ở cấu trúc lớp — `IDistributedEventHandler`, `ICurrentTenant.Change`; **khác** khuôn: lớp đó nuốt lỗi (`OrderPaymentStatusHandler.cs:155-163`, `:168-187` — DOCREV arch #6), handler COD **NÉM** khi không thấy đơn/lệch, có `Begin(requiresNew)` + guard; UoW `requiresNew` transactional, inbox + `IIdempotencyGuard` khoá `CodAdjustConfirmed:{tenantId}:{adjustmentId}`, NÉM ⇒ inbox thử lại → DLQ); **0** `OrderStatusHistory`, **0** đổi trạng thái đơn, **0** phát lại ETO COD.

### 1.3 Ngoài phạm vi (OUT) / chờ quyết

- **Adapter GHN thật** (`ICodProviderClient` cho `ghn`): Q2 chưa trả lời (endpoint nào bắt OTP), Q1 (GHTK), Q3 (TTL OTP), Q4 (quota) — **không** cài, **không** đoán trường. Hãng không có client đăng ký ⇒ `0101` trước mọi lời gọi (§7). API production **cấm** (M5).
- ~~Handler Sales + hàm `Order`~~ — **đã chuyển vào IN** (mục 7 §1.2, `D-626`).
- Handler `CodLineMatchedEto` (cửa 1 của `Pending → Collected`) + `ProjectReference` `ShippingHub.Application → Reconciliation.Application.Contracts` + `TC-63` đường ETO, `TC-64` (c)(d), `TC-21` (c)(d) — **WP-29 (`D-627`)**. WP-28 dựng sẵn hàm miền + cửa 2 + quét bù; trong code sản phẩm không có nơi gọi `GhiNhanDongDoiSoatKhop` ⇒ `ReconLineId` luôn `NULL` ⇒ `Collected` **không đạt được** trong WP-28 (fail-closed, P4/`D-608`).
- CSKH tự huỷ `PendingApproval` (F9), FE (lát `W28-3`), controller webhook (P10).

---

## 2. Ranh giới module

### 2.1 Chiều phụ thuộc (không đổi so với `SHP-002-arch` §2.1 — chỉ thêm kiểu trong cùng module)

```
Host ──▶ ShippingHub.Application (đã trong [DependsOn])
src/eCommerce.HttpApi (ShipmentController /api/v1/shipping/**) ──▶ ShippingHub.Application.Contracts (IShipmentAppService + IShipmentCodAppService + DTO)
src/eCommerce.EntityFrameworkCore ──▶ ShippingHub.EntityFrameworkCore (+2 DbSet)
  ShippingHub.Application ──▶ ShippingHub.Domain, ShippingHub.Application.Contracts
                          ──▶ Messaging.Domain (CHỈ eCommerce.Messaging.Idempotency — ngoại lệ D-515 (1))
                          ──▶ src/eCommerce.Domain.Shared (hằng quyền), shared/eCommerce.Kernel (Money, metric, INotificationEvent)
  ShippingHub.Domain ──▶ ShippingHub.Domain.Shared
  ShippingHub.Application.Contracts ──▶ ShippingHub.Domain.Shared, shared/eCommerce.Kernel — KHÔNG Domain
```

```
Sales.Application ──▶ ShippingHub.Application.Contracts   (🆕 WP-28 lát W28-2f, D-626 — CHỈ nghe CodAdjustmentConfirmedEto)
```

**Đúng 1** `ProjectReference` mới trong WP-28: `modules/Sales/eCommerce.Sales.Application/eCommerce.Sales.Application.csproj` → `eCommerce.ShippingHub.Application.Contracts`. **Không vòng** (kiểm csproj N285): `eCommerce.ShippingHub.Application.Contracts.csproj` chỉ tham chiếu `ShippingHub.Domain.Shared` + `shared/eCommerce.Kernel` (dòng 11–12); chiều ngược `ShippingHub.Application → Sales.Application.Contracts` (`D-514`) là project khác ⇒ đồ thị project vẫn không chu trình. Sales.Application hiện tham chiếu Contracts của 6 module + `Messaging.Domain` + Kernel (`eCommerce.Sales.Application.csproj:9-19`). Kiểu Sales được dùng ⊆ namespace `eCommerce.ShippingHub.Events` (chỉ `CodAdjustmentConfirmedEto`); `SalesModuleKienTrucTests.cs:72-88` hiện **chỉ** cấm `*.Domain` của 5 module, **không** có danh sách ngoại lệ, không nhắc ShippingHub (DOCREV arch #5) ⇒ **`be` viết test kiến trúc MỚI** ở lát `W28-2f`: (i) `ProjectReference` của `modules/Sales/**` tới ShippingHub ⊆ {`eCommerce.ShippingHub.Application.Contracts`}; (ii) `using eCommerce.ShippingHub*` trong `modules/Sales/**` ⊆ {`eCommerce.ShippingHub.Events`}. Dùng kiểu khác (`IShipmentCodAppService`, `ICodLedgerReader`, DTO, `ShippingHub.Domain`) trong Sales ⇒ đỏ.
Tham chiếu `ShippingHub.Application → Reconciliation.Application.Contracts` **không** thêm (WP-29, `D-627`). Vi phạm ranh giới hiện có: 0. Mới: 0.

### 2.2 Tầng nào chứa gì

| Tầng | Kiểu mới |
|---|---|
| `Domain.Shared` | enum lưu DB `CodAdjustmentStatus` (`Requested 0`, `PendingApproval 1`, `OtpSent 2`, `OtpFailed 3`, `OtpExpired 4`, `Confirmed 5`, `Unknown 6`, `Failed 7`, `Rejected 8`); enum lưu DB `ShipmentCodRecordStatus` (`Pending 0`, `Collected 1`, `Remitted 2`, `Reconciled 3`, `Cancelled 4`); `ShipmentDiscrepancyKind` thêm `6`/`7` ở **cuối**; 15 hằng `0301`–`0315` trong **cùng** `ShippingHubErrorCodes`; hằng tên index/CHECK (§4) trong `ShippingHubConsts`; 7 khoá Setting trong `ShippingHubSettingNames`; hằng `ReasonMinLength = 10` (`D-607`), `RequestKeyMaxLength = 64`; hằng bản sao `ShippingHubConsts.MaXungDotPayloadMessaging = "eCommerce:Messaging:0001"` (**`AQ4` đóng theo `D-504` + `D-515` (1)**, không dòng `D-xx` mới — §3.6) |
| `Domain` | `ShipmentCodAdjustment : Entity<Guid>, IMultiTenant` (khuôn `Shipment.cs:20` — **không** `AggregateRoot`/audit ABP; `RowVersion` = `xmin`; cột append-only setter `private`, chỉ method chuyển trạng thái đổi cột xử lý); `ShipmentCodRecord : Entity<Guid>, IMultiTenant` (`GhiNhanDongDoiSoatKhop`, `DanhGiaLaiKhiVanDonXacNhan`, guard riêng `ChuyenSangCollected`, `CapNhatAmountKhiDoiCod`, `HuyTheoVanDon`); `CodAdjustmentStateMachine` (static, danh sách cạnh SRS §3.2 một nguồn, NÉM `0302`/`0303`/`0305` theo bảng); `CodApprovalPolicy` (hàm thuần, **không** ném và **không** đếm trần: chỉ chọn `ZeroAmount`/`ThresholdUnset`/`DailyCapUnset`/`AboveThreshold` hoặc `Requested` ở bước 9 (f); thứ tự kiểm theo SRS v0.16 §4.1/§6.2 và §5.1: khoá → tra phát lại → `0313` → `0302` → `0304` (`ShipmentCodAdjuster` (bước 9 (d), trong `xuLy`) đếm `[startUtc, endUtc)` — R6 — rồi ném, **trước** khi gọi policy) → `0308` → duyệt → INSERT); cổng `ICodProviderClient` + `ICodProviderClientFactory` + record `CodChangeRequest`, `CodProviderOtpRequestResult`, `CodProviderChangeResult`, `CodProviderSnapshot`, enum **không lưu DB** `CodProviderOutcome` (SRS §6.1); cổng `IShipmentCodLedgerRepository` (một method so-và-đặt `CodAmount`, §5.3); 3 hàm khoá mới trong `ShippingHubLockKeys` (`CodAdjustment`, `CodReconcileRun`, `CodAdjustRetry` — §3.7) |
| `Application` | `IShipmentCodAdjuster` + `ShipmentCodAdjuster` (**một cửa** đổi COD — D9; nội bộ module, **không** ở Contracts vì nhận DTO và không có bên gọi ngoài module); `ShipmentCodAppService` (`[Authorize]` cấp class, `[RemoteService(IsEnabled = false)]` như `ShipmentAppService` — `ShipmentController.cs:18-19`); `IShipmentCodReconciler` + `ShipmentCodReconciler`; `CodReconcileJob`/`CodReconcileWorker`; `CodStaleRequestJob`/`CodStaleRequestWorker`; `ShipmentCodRecordCreatedHandler` (`ShipmentCreatedEto`), `ShipmentCodRecordDeliveredHandler` (`ShipmentDeliveredEto`) — cả hai tự `Begin(requiresNew: true, isTransactional: true)`; **cửa tạo dòng duy nhất** `ShipmentCodRecordProvisioner.DamBaoDongAsync(Guid shipmentId, CancellationToken ct)` (`ITransientDependency`; chạy **trong** UoW của bên gọi; dùng chung bởi handler `ShipmentCreatedEto`, nhánh "thiếu dòng" của §5.3 và quét bù §5.5 (b) — `D-629`); `CodLedgerReader`; `CodEtoFactory`; `ShippingHubCodProviderOptions` (mục `Cod` trong `ShippingHubProviderOptions`) |
| `Application.Contracts` | `IShipmentCodAppService` (interface thứ hai được `D-118` cho phép); DTO `ShipmentCodDto`, `CodAdjustmentDto`, `GetCodAdjustmentsInput`, `RequestCodAdjustmentDto`, `VerifyCodAdjustmentDto`, `CodReasonDto`, `CodReconcileResultDto`; `ICodLedgerReader` + 4 lớp DTO (SRS §6.1, nguyên chữ); 4 ETO (§3.3) |
| `EntityFrameworkCore` | cấu hình 2 bảng + cột + index trong `ConfigureShippingHub()` có sẵn (**cấm** hàm cấu hình thứ hai); `ShipmentCodLedgerRepository` (`ExecuteUpdateAsync` so-và-đặt) |
| `src/` (thay đổi chéo, app → module) | `ShipmentController` thêm 8 action + tiêm `IShipmentCodAppService`; `eCommerceConsts.Permissions.Shipping` +5; provider +5; `eCommerceDbContext` +2 `DbSet`; map HTTP 15 mã cạnh `eCommerceHttpApiHostModule.cs:565` |
| `shared/` | 6 tên metric + `All` + instrument |
| `modules/Sales` (thay đổi chéo, lát `W28-2f`, `D-626`) | `Sales.Domain`: `Order.CapNhatCodTheoVanDon(Money codCu, Money codMoi, Guid adjustmentId)` (CR-1 `sal-003` §7.5); hằng `0013` `CodKhongKhopVanDon` thêm vào `OrderErrorCodes` ở **`src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs`** (tầng app — lát `W28-2f` sửa `src/`, thay đổi chéo; DOCREV arch #7); handler NÉM (không nuốt lỗi như `OrderPaymentStatusHandler`); `Sales.Application`: `OrderCodAdjustmentHandler : IDistributedEventHandler<CodAdjustmentConfirmedEto>` (tên đề xuất); `ProjectReference` §2.1; map Host `eCommerce:Order:0013` ⇒ `409` cạnh khối mã `Order` có sẵn (**chưa đối chiếu** dòng) |

### 2.3 Luật ranh giới

| # | Luật | Cách giữ |
|---|---|---|
| B1 | `ShippingHub` sở hữu `ShpCodAdjustments`, `ShpCodRecords`; mã `eCommerce:Shipping:03xx`; khoá `shipping:cod-*`. **Không** FK (SRS §5.2: `ShipmentId` tham chiếu mềm); `ReconLineId` không FK (bảng của `Reconciliation`) | test reflection `HasOne` ngoài module = 0 (đã có) |
| B2 | Module khác vào sổ COD **chỉ** qua `ICodLedgerReader` (Contracts) hoặc ETO — **cấm** đọc `ShpShipments`/`ShpCodRecords` (BR-023) | quét `using` (đã có) + `TC-66` (a) |
| B3 | Contracts **không** lộ `ICodProviderClient`/`IShipmentCodAdjuster` | test `.csproj` Contracts 0 tham chiếu Domain (đã có, `D-515`) |
| B4 | 2 entity mới có `DbSet` | `DbSetRegistrationTests` |
| B5 | Bảng mới `IMultiTenant`; 0 `IgnoreQueryFilters()`; job liệt kê tenant theo khuôn `ShipmentSubmitRetryJob` (`SHP-002-arch` §1.1) | quét mã |
| B6 | **0** token `MessagingErrorCodes` / `eCommerce.Messaging.EventCoverage` trong ShippingHub (`D-515` (1)) | test kiến trúc đã có |

---

## 3. Hợp đồng

### 3.1 `IShipmentCodAppService` — 8 method (bên gọi: FE Web Admin qua `ShipmentController`)

**Hiện trạng (N290, sau `W28-2d2` `72a03451`):** đủ **8** method của bảng dưới, đều có hiện thực (`IShipmentCodAppService.cs:11-45`; test đếm `ShippingHubCodAdjusterTests.cs:1128`).

| Method | Chữ ký | Quyền | UoW |
|---|---|---|---|
| `GetAsync` | `Task<ShipmentCodDto> GetAsync(Guid shipmentId)` | `Cod.View` | mặc định |
| `GetAdjustmentsAsync` | `Task<PagedResultDto<CodAdjustmentDto>> GetAdjustmentsAsync(GetCodAdjustmentsInput input)` | `Cod.View` | mặc định |
| `RequestAdjustmentAsync` | `Task<CodAdjustmentDto> RequestAdjustmentAsync(Guid shipmentId, RequestCodAdjustmentDto input)` | `Cod.Adjust` | `isTransactional: false` |
| `VerifyAdjustmentAsync` | `Task<CodAdjustmentDto> VerifyAdjustmentAsync(Guid adjustmentId, VerifyCodAdjustmentDto input)` | `Cod.Adjust` | `isTransactional: false` |
| `ApproveAdjustmentAsync` | `Task<CodAdjustmentDto> ApproveAdjustmentAsync(Guid adjustmentId)` | `Cod.Approve` | `isTransactional: false` |
| `RejectAdjustmentAsync` | `Task<CodAdjustmentDto> RejectAdjustmentAsync(Guid adjustmentId, CodReasonDto input)` | `Cod.Approve` | `isTransactional: false` (một UoW `requiresNew` bên trong) |
| `CloseUnknownAdjustmentAsync` | `Task<CodAdjustmentDto> CloseUnknownAdjustmentAsync(Guid adjustmentId, CodReasonDto input)` | `Cod.CloseUnknown` (`D-562`) | `isTransactional: false` |
| `TriggerReconcileAsync` | `Task<CodReconcileResultDto> TriggerReconcileAsync(Guid shipmentId)` | `Cod.Reconcile` | `isTransactional: false` |
| — | `GetDiscrepanciesAsync`/`ResolveDiscrepancyAsync` **không** khai lại (dùng `IShipmentAppService`) | — | — |

- Mọi method `isTransactional: false` có **cùng** thuộc tính ở action controller (`D-515` (1), `D-503` Q3; khuôn `ShipmentController.cs:36`, `:121`) + test đồng bộ thuộc tính (đã có, mở rộng sang `IShipmentCodAppService`).
- `RequestCodAdjustmentDto`: `RequestKey` (string, bắt buộc 1–64, không toàn khoảng trắng), `NewCodAmount` (`decimal`), `Currency` (`string`), `Reason` (`string`). Header `Idempotency-Key` do controller đọc và truyền vào thuộc tính không bind từ body (`[JsonIgnore]`) để app service so — in-process không có header ⇒ chỉ so body. Khuôn `PosController` — **chưa đối chiếu**, `be` đo trước.
- `VerifyCodAdjustmentDto`: `Otp` (string, `[Required]`, tối đa **32** ký tự — `ShippingHubConsts.OtpMaxLength`; `[DisableAuditing]`; là `class`, không `record` — `ShipmentCodDtos.cs:88-95`). **Không** log, **không** lưu, **không** vào payload idempotency, **không** có ở DTO ra (BR-004, `TC-05`).
- `CodAdjustmentDto` **không** có trường OTP; có `Status`, `RequiresOtp`, `OtpExpiresAtUtc`, `OtpAttemptCount`, `OldCodAmount`, `NewCodAmount`, `Currency`, `Reason`, `RequestedBy/At`, `ApprovedBy/At`, `ClosedBy/At`, `ConfirmedAtUtc`, `FailureCode`, `FailureReason`.
- Test `TC-53` của `SHP-001`: danh sách đóng `{IShipmentAppService, IShipmentCodAppService}` đã cho phép (`D-118`); `IShipmentCodAppService` **không** khai method vận đơn.

### 3.2 Route (thêm vào `ShipmentController`, `/api/v1/shipping` — `D-525`)

**Hiện trạng (N290):** đủ 8 route đúng SRS §6.2 (`close-unknown` và `cod-reconcile` — `ShipmentController.cs:216-228`). `ShippingHubLat2f2Tests.cs:61` đếm **27** action controller; `:63` giữ `19` (đếm method `IShipmentAppService`). Ma trận `401`/`403`/đúng quyền đủ 8 dòng (`ShippingHubCodHostTests.cs:567-594`); ba `POST` cần hãng (yêu cầu, xác thực, duyệt) với đúng quyền dừng ở `400` `0101` vì chưa có adapter.

### 3.3 Sự kiện (ETO, `Application.Contracts/Events`)

| ETO | Phân loại (`D-628`) | Phát ở | Trường |
|---|---|---|---|
| `CodAdjustmentRequestedEto` | `INotificationEvent` | UoW B1 (ghi dòng) | SRS §7.1 |
| `CodAdjustmentConfirmedEto` | `INotificationEvent` | UoW B3 (`Confirmed`) | SRS §7.1 + `ConfirmedAtUtc`, `OtpAttemptCount` |
| `CodAdjustmentFailedEto` | `INotificationEvent` | UoW chuyển sang `Failed`/`Rejected`/`OtpExpired` | + `FailureCode`, `FailureReason` (đã che) |
| `CodCollectedEto` | `INotificationEvent` | UoW `Pending → Collected` khi hàm miền trả `true` | SRS §7.1 |
| ~~`CodDiscrepancyFoundEto`~~ | — | dùng lại `ShipmentDiscrepancyFoundEto` (đã có `Kind` + `ExpectedAmount`/`ActualAmount`/`ActualCurrency` — `ShipmentDeliveryEtos.cs:97-121`) qua `ShipmentDiscrepancyWriter` | SRS-delta S3 |

- Lý do phân loại (câu E1 của `abp-module-rules`): **mọi** trường ETO là cột của `ShpCodAdjustments`/`ShpCodRecords`/`ShpShipments` ghi **cùng transaction** ⇒ mất ETO không mất dữ liệu DB không có — cùng lập luận `D-515` (2). Hệ quả: **không** gọi `IEventCoverageProbe` (ShippingHub bị cấm namespace này — `D-515` (1)); consumer ra quyết định tiền (Sales `D-117`, `ACC-001`, `REC-003`) phải có **đường bắt kịp** (đọc lại qua `ICodLedgerReader`/cổng đọc ShippingHub) — nợ có chủ `ba` của từng consumer (khuôn `D-538`).
- **Đã chốt `D-628`** (thay một phần chữ `D-117` (3), 0 đổi hành vi): fail-closed nằm ở **phía consumer** (handler Sales NÉM ⇒ inbox thử lại → DLQ) + `TC-38` (build-time: `CodAdjustmentConfirmedEto` có ≥ 1 handler) + nợ đường bắt kịp.
- Test reflection (giao `qa`, `D-628` (2)): 4 ETO có marker `INotificationEvent` **và** mỗi thuộc tính thuộc **một trong hai** tập: (i) có cột nguồn ghi cùng transaction — `ShpCodAdjustments` (`AttemptNo`, `OldCodAmount`, `NewCodAmount`, `Currency`, `Reason`, `RequestedBy`, `ConfirmedAtUtc`, `OtpAttemptCount`, `FailureCode`, `FailureReason`, `CorrelationId`), `ShpShipments` (`OrderId`, `ProviderCode`, `ChannelCode`), `ShpCodRecords` (`Amount`, `Currency`, `CollectedAtUtc`, `OrderId`), cùng khoá/định danh (`TenantId`, `ShipmentId`, `AggregateId`/`AdjustmentId`, `AggregateVersion`); (ii) **danh sách bao đóng, đích danh**: `EventId`, `OccurredOn` (mọi ETO) và `CorrelationId` **của `CodCollectedEto`** (`ShpCodRecords` không có cột) — khuôn ETO `Shipment*` `D-515` (2)(i). Thêm trường ngoài cả hai tập ⇒ **đỏ** ⇒ xin DEC phân loại lại.
- Publish: `PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true)` trong UoW `requiresNew` đổi trạng thái (khuôn `SHP-002-arch` §1.1 "Outbox").
- Khoá idempotency phía consumer ghi trong XML doc của ETO (SRS §7.1).

### 3.4 Cổng hãng `ICodProviderClient` (`Domain`, namespace `eCommerce.ShippingHub.Carriers.Cod`)

Chữ ký **nguyên văn** SRS §6.1 (`ProviderCode`, `RequiresOtpToChangeCod bool?`, `MaxCodAmountMinorUnits long?`, `CanChangeCodInStatus`, `RequestOtpAsync`, `ChangeCodWithOtpAsync`, `ChangeCodAsync`, `SupportsReadBackCod bool?`, `ReadCodAsync`) + enum `CodProviderOutcome` 0–7 (không lưu DB). `CanChangeCodInStatus(ShipmentStatus)` nhận enum có kiểu thay `int` (T3 của `D-515` AQ7) — SRS-delta S8.

- `ICodProviderClientFactory.TryGet(providerCode) → ICodProviderClient?` (khuôn `ShippingCarrierProviderFactory.cs:14-38`; bảng đăng ký riêng `CodProviderClientRegistration`). `null` ⇒ `0101`.
- **WP-28 không đăng ký client nào cho `ghn`/`ghtk`** (Q1/Q2). Test đăng ký `FakeCodProviderClient` (đếm lời gọi, outcome lập trình được, ghi nhận `otp` chỉ để khẳng định không rò) — **chỉ** ở `test/`.
- **`D-630` (đã chốt):** **0** adapter mô phỏng trong code sản phẩm, kể cả sau `AllowSimulation` (cờ của `SHP-001`, `D-532` #4, **không** áp sang COD; mục `Cod` của options **không** có cờ mô phỏng). Giao `qa`: (i) test quét reflection/mã nguồn — **0** lớp hiện thực `ICodProviderClient` trong `modules/**` và `src/**` (mọi lớp hiện thực nằm dưới `test/`); (ii) test Host môi trường `Development`: `POST /api/v1/shipping/shipments/{id}/cod-adjustments` (body hợp lệ) ⇒ HTTP `400` mã `eCommerce:Shipping:0101`, **0** dòng `ShpCodAdjustments`, **0** lời gọi hãng. FE `W28-3` dựng các trạng thái màn bằng dữ liệu giả ở unit test FE, **không** thêm route giả ở Host; E2E đổi COD + OTP là nợ có chủ `fe`/`qa` chờ sandbox GHN (R3-2).
- Fail-closed `0101` **trước mọi lời gọi hãng**, kiểm ở **một** chỗ — `CodProviderGate.EnsureReadyAsync` (`Application`, `Carriers/Cod/CodProviderGate.cs:38-65`; tên khoá thiếu ở `Data["missing"]`, không kèm giá trị) — khi: không có client; `Cod.Enabled = false`; `RequiresOtpToChangeCod = null` **hoặc** khác giá trị client khai; `Cod.MaxCodAmount` trống/âm/có phần lẻ **hoặc** khác `MaxCodAmountMinorUnits` của client (SRS §1 bước 2, §6.3); `CodChangeApiPath`/`CodReadApiPath` rỗng; `SupportsReadBackCod != true`; hãng cần OTP mà Setting `OtpTtlSeconds`/`OtpMaxAttempts` trống; Setting không parse được (S9).
- Cổng **chỉ** xét công tắc `Cod.Enabled`; **không** đọc cờ hãng `Providers:{code}:Enabled` hay `ShpCarriers.IsEnabled` — tắt hãng chỉ chặn tạo vận đơn mới, không chặn đổi COD của vận đơn đã có (`D-636`).

### 3.5 `ICodLedgerReader` (Contracts — bên gọi: `REC-003`, WP-29)

Nguyên văn SRS §6.1 (2 method, 4 DTO, luật lọc/trang/đầu vào sai). Hiện thực `CodLedgerReader` (`ITransientDependency`, LINQ join `Shipment` ⋈ `ShipmentCodRecord` trên `(TenantId, ShipmentId)` chiếu thẳng ra cột cần đọc (không theo dõi entity) ⇒ một câu SQL, 0 ghi, 0 khoá). Chưa có bên gọi trong WP-28 — được phép vì bên gọi đã chốt bằng `D-125`/`D-563` (bài học 3: bên gọi thật = `REC-003`, có quyết định). ✅ `W28-2e` (`CodLedgerReader.cs:29-66`).

### 3.6 Mã lỗi `0301`–`0315` (hằng trong `ShippingHubErrorCodes`, map ở Host)

| Mã | Hằng (đề xuất) | HTTP | Ném ở |
|---|---|---|---|
| `0301` | `CodShipmentNotFound` | `400` | vận đơn không có / chưa có `ProviderTrackingCode`; hãng `NotFound` (sau `Failed`) |
| `0302` | `CodChangeNotPermitted` | `400` | trạng thái vận đơn không cho (bước 3 trong `xuLy`, **sau** tra phát lại — S13; ở `Verify` kiểm lại theo `D-119`, ở `Approve` kiểm lại trong khoá — §5.4); hãng `PermissionDenied`/`StatusNotAllowed` (sau `Failed`); tự duyệt khi Setting bật; chuyển sau hấp thụ; đóng tay khi không `Unknown` |
| `0303` | `CodOtpInvalidOrExpired` | `400` | OTP sai chưa chạm trần; quá TTL; mọi `Verify` trên `OtpExpired` |
| `0304` | `CodAdjustDailyLimitExceeded` | `429` | vượt trần/ngày — bước 3 trong `xuLy`, **sau** tra phát lại (cả ca về `0` — `D-624`; S13) |
| `0305` | `CodAdjustNotPendingApproval` | `409` | duyệt/từ chối khi không `PendingApproval` (`D-564` (1)) |
| `0306` | `CodOtpAttemptsExceeded` | `429` | lần sai chạm `OtpMaxAttempts` |
| `0307` | `CodOtpNotSent` | `400` | hãng cần OTP mà không gửi được (sau `Unknown`) |
| `0308` | `CodAmountInvalid` | `400` | âm (trước `QuyDong`), vượt trần hãng, lệch tiền tệ (S9), **số mới = số hiện tại ở bước 9 (e) trong `xuLy`**, sau tra phát lại (a), `0313` (b), `0302` (c) và `0304` (d) — §5.1, S13 (`D-625`); hãng `AmountInvalid` (sau `Failed`) |
| `0309` | `CodAdjustStateUnknown` | `409` | hãng timeout/5xx/không parse (sau `Unknown` commit); xung đột `xmin` khi ghi chuyển trạng thái `ShpCodAdjustments` (`UpdateAsync` + `xmin` — §5.2 S5, §3.2 #16) |
| `0310` | `CodAmountMismatch` | `400` | lệch tiền khi đối soát dòng `REC-003`; chuyển `ShpCodRecords` sai |
| `0311` | `CodProviderQuotaExceeded` | `429` | hãng báo quota (sau `Unknown`) |
| `0312` | `CodReasonTooShort` | `400` | `Reason` thiếu/`btrim` < 10, **trước hoặc sau khi che** (yêu cầu, từ chối, đóng tay) |
| `0313` | `CodAdjustInProgress` | `409` | vận đơn đã có yêu cầu chưa hấp thụ khác `RequestKey`; `23505` của `UX_ShpCodAdjustments_TenantId_ShipmentId_Open`/`…_AttemptNo` khi dòng thắng **khác** `RequestKey` (cùng khoá ⇒ trả bản ghi cũ — §5.1 9 (g)) |
| `0314` | `CodAmountChangedConcurrently` | `409` | so-và-đặt `CodAmount` 0 dòng (sau `Unknown` + `AmountMismatch`) |
| `0315` | `CodRequestKeyInvalid` | `400` | `RequestKey` thiếu/rỗng/> 64; header ≠ body |

- **Lỗi validation (HTTP `400`, không mang mã `03xx`):** body thiếu `newCodAmount` (`[JsonRequired]` — không hiểu thành `0` = bỏ thu hộ; chỉ có tác dụng ở biên HTTP); `Reason` > 512 ký tự (`ReasonMaxLength`), kể cả khi bản đã che mới vượt 512 (`ShipmentCodAdjuster.cs:418-427`).
- Dùng lại `0101` (`400`) và `0111` (`400`) của `SHP-001`; **không** khai bản thứ hai; luồng COD **không** ném `0106`/`0204`/`0207`.
- Test `TC70` Host: `23 → 38`, từ điển `mong` thêm 15 cặp; ca `TC-68` (`0305` ⇒ `409`, thiếu quyền ⇒ `403`).
- Lỗi từ `IIdempotencyGuard`: ném `BusinessException(outcome.ErrorCode)` (chuỗi lấy từ kết quả guard — không token `MessagingErrorCodes`): `DangXuLy` ⇒ `eCommerce:Messaging:0002`, `XungDotPayload` ⇒ `0001`. Nhánh **ngoài** guard (phát lại sau `ThatBai` mà `PayloadHash` khác) ⇒ `BusinessException(ShippingHubConsts.MaXungDotPayloadMessaging)` — **`AQ4` đóng theo `D-504` + `D-515` (1)** (không dòng `D-xx` mới): một hằng `public const string MaXungDotPayloadMessaging = "eCommerce:Messaging:0001";` trong `ShippingHubConsts` (**không** trong `ShippingHubErrorCodes` — tránh nhiễu dải `eCommerce:Shipping:*`, `TC-33`, map Host). Map `409` đã có theo giá trị chuỗi ⇒ 0 sửa Host. Giao `be`/`qa` (khuôn `D-504`): (i) test `test/eCommerce.Tests` khẳng định `Assert.Equal(MessagingErrorCodes.PayloadConflict, ShippingHubConsts.MaXungDotPayloadMessaging)`; (ii) test quét `modules/ShippingHub/**/*.cs`: **0** tệp chứa token `MessagingErrorCodes`, chuỗi `"eCommerce:Messaging:` **chỉ** xuất hiện ở `ShippingHubConsts.cs`.

### 3.7 Quyền, Setting, khoá, metric

- **Quyền** (+5, hằng + `AddPermission` ở **cả hai** nơi; khuôn `eCommerceConsts.cs:519`): `CodView`, `CodAdjust`, `CodApprove`, `CodReconcile`, `CodCloseUnknown` = `GroupName + ".Shipping.Cod.{View|Adjust|Approve|Reconcile|CloseUnknown}"`. Test `ShippingHubLat2f1Tests.cs:432` `15 → 20`. Vai mặc định (`.Approve`, `.CloseUnknown` ⇒ admin tenant) theo cơ chế seed quyền hiện có — **chưa đối chiếu** chỗ seed, `be` đo.
- **Setting** (+7, `ShippingHubSettingNames` + `Defaults`, khai ở `ShippingHubSettingDefinitionProvider` bằng `DinhChuoi` cho mặc định rỗng): `ShippingHub.Cod.ApprovalThresholdAmount` (`""`), `ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay` (`""`), `ShippingHub.Cod.RequireDistinctApprover` (`"false"`), `ShippingHub.Cod.OtpTtlSeconds` (`""`), `ShippingHub.Cod.OtpMaxAttempts` (`""`), `ShippingHub.Cod.StaleRequestMinutes` (`15`), `ShippingHub.Cod.ReconcilePeriodSeconds` (`900`). Giá trị go-live `D-596`…`D-605` **không** seed. `RequireDistinctApprover` chỉ đọc Setting, **không** đếm người giữ quyền (`D-601`). Test `S37` `18 → 25`.
- **Khoá** (+3 trong `ShippingHubLockKeys`): `CodAdjustment(tenantId, shipmentId)` = `shipping:cod-adjust:{t}:{s}`; `CodReconcileRun(providerCode, tenantId)` = `shipping:cod-reconcile:{p}:{t}`; `CodAdjustRetry(tenantId)` = `shipping:cod-adjust-retry:{t}`. `CodProviderConfig` **không** thêm — 0 bên gọi (cấu hình hãng ở `appsettings`, không có API sửa) — S7.
  - Bảng khớp SRS v0.15 §8.2 (cột "Chờ giành / giữ"; `IAbpDistributedLock` **không** có tham số TTL — **không** có TTL cứng 30 s/300 s, S1):

    | Khoá | Chờ giành | Giữ |
    |---|---|---|
    | `shipping:cod-adjust:{t}:{s}` | tối đa `ShippingHub.LockWaitSeconds`; hết ⇒ `eCommerce:Lock:0001` (đường người) | suốt bước 3–7 của lời gọi (gồm lời gọi hãng); nhả khi dispose; tiến trình chết ⇒ lease Redis hết hạn (mặc định provider **chưa đối chiếu**) |
    | `shipping:cod-reconcile:{p}:{t}` | `SkipIfBusy` (chờ 0; bận ⇒ bỏ nhịp + `lock_skipped_total{module="shipping"}`) | tới hết nhịp của tenant × hãng |
    | `shipping:cod-adjust-retry:{t}` | `SkipIfBusy` (chờ 0) | tới hết nhịp của tenant |

  - Thứ tự giành cố định: **Yêu cầu/Duyệt/Xác thực/Đóng tay:** `CodAdjustment` (chờ `LockWaitSeconds`) → khoá guard idempotency. **Đối soát tay `TriggerReconcileAsync`:** `CodAdjustment` (chờ `LockWaitSeconds`; hết ⇒ `Lock:0001`) → `ReconcileCoreAsync` (DOCREV arch #9). **Job đối soát:** `CodReconcileRun` (`SkipIfBusy`) → `CodAdjustment` mỗi vận đơn (chờ 0, bận ⇒ bỏ vận đơn nhịp này, log `Debug`). **Job treo:** `CodAdjustRetry` (`SkipIfBusy`) → `CodAdjustment` (chờ 0). `ShipmentCodReconciler.ReconcileCoreAsync` **không** tự giành khoá (bên gọi đã giữ) ⇒ 0 acquire lồng cùng tên (`TC-52`).
- **Metric** (+6, SRS §13): tên + `All` + instrument; nhãn `provider`/`reason`/`result` (đã trong `Allowed`). **Hiện trạng (N290):** cả 6 tên đã đăng ký và **đều có điểm phát**, `ChuaCoNoiPhat` không còn tên `shipping_cod_*`. `shipping_cod_collected_amount_total` phát ở hai nơi chuyển `Collected`: handler `ShipmentDeliveredEto` (`ShipmentCodRecordHandlers.cs:121`) và quét bù (`CodReconcileJob.cs:333`). `shipping_cod_pending_amount` ghi cuối mỗi nhịp `CodReconcileJob`, là tổng `Pending` của mọi tenant (`CodReconcileJob.cs:158-166`); không tính được ⇒ không ghi, giữ số cũ. Trước WP-29 không dòng nào đạt `Collected` (`D-627`) nên counter đứng ở 0.

---

## 4. Schema & migration

**Một** migration EF `Added_ShippingHub_Cod` (lát `W28-2a`, **một chủ migration**), sinh bằng `dotnet ef migrations add` sau khi sửa model; đọc lại diff: chỉ `CreateTable`/`AddColumn`/`CreateIndex` + 1 `Sql()` backfill.

| Bảng | Thay đổi | Chi tiết |
|---|---|---|
| `ShpCodAdjustments` (mới) | bảng | cột đúng SRS §5.2 (không có cột OTP); `Status int`, tiền `numeric(18,4)`, `Currency char(3)`, `Reason varchar(512)`, `IdempotencyKey varchar(160)`, `PayloadHash char(64)`, `FailureReason varchar(2048)`, thời điểm `timestamptz`, `RowVersion` = `xmin` |
| | 3 UNIQUE NND | `UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo` · `UX_ShpCodAdjustments_TenantId_IdempotencyKey` · `UX_ShpCodAdjustments_TenantId_ShipmentId_Open` = `(TenantId, ShipmentId) WHERE "Status" IN (0,1,2,3,6)` — số dựng từ `CodAdjustmentStatus`, không gõ tay |
| | 2 INDEX | `IX_ShpCodAdjustments_TenantId_Status_RequestedAtUtc` · `IX_ShpCodAdjustments_TenantId_ShipmentId_RequestedAtUtc` |
| | 6 CHECK | `CK_ShpCodAdjustments_TienKhongAm` (`NewCodAmount >= 0 AND OldCodAmount >= 0`) · `_Currency` (`~ '^[A-Z]{3}$'`) · `_OtpSentAt` (`Status NOT IN (2,3) OR OtpSentAtUtc IS NOT NULL`) · `_OtpRequiresOtp` (`Status NOT IN (2,3) OR RequiresOtp`) · `_Reason` (`length(btrim("Reason")) >= 10` — `D-607`) · `_ConfirmedAt` (`Status <> 5 OR ConfirmedAtUtc IS NOT NULL`) |
| `ShpCodRecords` (mới) | bảng | cột SRS §5.2 (gồm `ReconLineId uuid NULL`, `ReconMatchedAtUtc timestamptz NULL`, `ReconciledByRunId varchar(32)`) |
| | 1 UNIQUE NND | `UX_ShpCodRecords_TenantId_ShipmentId` |
| | 1 INDEX partial | `IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched` = `WHERE "Status" = 0 AND "ReconLineId" IS NOT NULL` |
| | 4 CHECK | `CK_ShpCodRecords_AmountKhongAm` · `_CollectedAt` (`Status <> 1 OR CollectedAtUtc IS NOT NULL`) · `_ReconPair` (`(ReconLineId IS NULL) = (ReconMatchedAtUtc IS NULL)`) · `_ReconLine` (`Status NOT IN (1,2,3) OR ReconLineId IS NOT NULL`) |
| `ShpShipments` (có dữ liệu) | +1 cột | `CodLastConfirmedAtUtc timestamptz NULL` (additive) |
| | +1 INDEX partial | `IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered` = `(TenantId, ProviderCode, ConfirmedAtUtc, Id) WHERE "Status" = {(int)Delivered} AND "ConfirmedAtUtc" IS NOT NULL` (`D-125`) |
| `ShpDiscrepancies` | **0** DDL | `Kind` `int`; CHECK `:365-366` chỉ ràng `Kind IN (0,2)` ⇒ `6`/`7` hợp lệ không cần sửa |

- Hằng tên vào `ShippingHubConsts.IndexNames` (`UniqueNullsNotDistinct` `12 → 16`, `Plain` `10 → 14`, `FkIndexNames` không đổi) và `CheckNames` (`15 → 25`); mọi tên ≤ 63 ký tự. Test phải đổi **đích danh**: `ShippingHubModelTests.cs:150` (`12 → 16`), `:356-359` (`15 → 25`), `PostgreSqlSchemaTests.cs:258` (`139L → 143L`), `PostgreSqlShippingHubShp002SchemaTests.cs:797` (`15 → 25`, đếm mọi `CK_Shp%`); `:256` **không** đổi (đếm cột `ShpShipmentEvents`). Theo ghi nhớ dự án: WP có migration ⇒ chạy **cả bộ** integration.
- **Backfill** (`migrationBuilder.Sql`, sau `CreateTable`, cùng `Up()` — ngoại lệ dữ liệu SRS §11, khuôn SQL thô có chủ `D-541`): `INSERT INTO "ShpCodRecords" (…) SELECT gen_random_uuid(), s."TenantId", s."Id", s."OrderId", s."CodAmount", s."CodCurrency", CASE WHEN s."Status" IN ({Cancelled},{Returned}) THEN 4 ELSE 0 END, … FROM "ShpShipments" s WHERE s."ProviderTrackingCode" IS NOT NULL ON CONFLICT ("TenantId","ShipmentId") DO NOTHING;` — số trạng thái nội suy từ enum lúc viết migration. `ON CONFLICT` trên index `NULLS NOT DISTINCT`: đã dựng lại trên bảng tạm PG 17.12 `BEGIN…ROLLBACK` (DOCREV N285) — suy được đích, lần 2 `INSERT 0 0` với `TenantId NULL`; `TC-60` (d) trên migration thật vẫn là bằng chứng.

### 4.1 Kế hoạch và đường lùi

| Bước | Việc | Đường lùi |
|---|---|---|
| Expand (WP-28) | migration trên — chỉ thêm | `Down()` do EF sinh: drop 2 bảng + index + cột (dòng backfill dựng lại được từ `ShpShipments`) — **chỉ** an toàn khi chưa có nghiệp vụ COD chạy; có rồi ⇒ xử lý `Discrepancy` mở trước (SRS §11) |
| Migrate | backfill trong `Up()`; số dòng = số `ShpShipments` có mã hãng (kiểm sau áp) | chạy lại `Up()` an toàn (`ON CONFLICT DO NOTHING`) |
| Contract | **không** có trong WP-28 | — |
| Tắt tính năng không lùi schema | `ShippingHub:Providers:{code}:Cod:Enabled = false` (hoặc không đăng ký client) ⇒ mọi đổi COD `0101`, 0 ghi; `ShippingHub:Workers:Enabled = false` ⇒ 2 job COD dừng; `ICodLedgerReader` chưa có bên gọi | đổi cấu hình, 0 deploy |

🚨 **Phải `pg_dump` trước khi áp** trên mọi DB có dữ liệu (`ShpShipments` đã có dữ liệu từ `SHP-001`/`SHP-002`; skill `ef-migration-postgres` M9) — ghi đường dẫn tệp dump vào handover. Áp bằng `DbMigrator` binary mới build, rồi kiểm `__EFMigrationsHistory` + `\d "ShpCodAdjustments"` + `pg_index.indnullsnotdistinct` cho 4 index. Agent **cấm** `dotnet ef database update`.

---

## 5. Luồng

### 5.1 `RequestAdjustmentAsync` — thứ tự kiểm (NÉM trước mọi ghi/gọi hãng, 0 dòng) — **theo SRS v0.15 §1 bước 2–3 (S13)**

**Bước 2 — chỉ kiểm đầu vào/cấu hình** (không phụ thuộc trạng thái dữ liệu nên POST lặp vẫn qua y nguyên):

1. `RequestKey` (body) hợp lệ, header (nếu có) = body ⇒ else `0315`.
2. Nạp `Shipment` (bộ lọc tenant): không có / `ProviderTrackingCode = null` ⇒ `0301`.
3. Cấu hình fail-closed (§3.4; gồm Setting không parse được — S9) ⇒ `0101`.
4. *(dời vào bước 9 (c) — S13)*
5. Số tiền: (i) `< 0` ⇒ `0308` (**trước** `QuyDong`); (ii) `QuyDong(New)` lẻ ⇒ `0111`; (iii) `> MaxCodAmountMinorUnits` ⇒ `0308`; tiền tệ ≠ `CodCurrency` ⇒ `0308` (S9).
6. *(dời vào bước 9 (d) — S13)*
7. *(dời vào bước 9 (f) — S13)*
8. `Reason` `btrim` ≥ 10, kiểm cả bản thô lẫn bản đã che ⇒ else `0312`; bản đã che > 512 ⇒ `400` validation (§3.6).

**Bước 3 — trong khoá + guard** (mọi kiểm phụ thuộc trạng thái đứng **sau** tra phát lại):

> **Luật khoá + ngắt kết nối (mọi lát đã theo):**
> (i) **Tra phát lại theo DÒNG trong khoá, TRƯỚC guard** (`ShipmentCodAdjuster.cs:140-142`). Lý do: guard giữ `PayloadHash` của lần thử **đầu**, kể cả khi lần đó bị từ chối rồi client sửa số và gửi lại cùng khoá (`IdempotencyGuard.cs:124-126` không cập nhật mã băm) ⇒ chỉ dựa vào guard thì lần phát lại hợp lệ nhận `Messaging:0001` giả.
> (ii) **Toàn bộ phần sau khi giành được khoá chạy với `CancellationToken.None` ambient** (`ICancellationTokenProvider.Use(CancellationToken.None)`, `ShipmentCodAdjuster.cs:138`, `:262`, `:323`, `:365`; hai job: `CodReconcileJob.cs:285`, `CodStaleRequestJob.cs:189`; đối soát tay: `ShipmentCodReconciler.cs:92`), không chỉ riêng lời gọi hãng: repository/UoW/guard của ABP tự lấy token của request, client ngắt sau khi hãng đã nhận lệnh thì kết quả sẽ không được ghi. Với job, luật áp cho phần xử lý một vận đơn sau khi giành khoá của vận đơn đó.

9. Giành `CodAdjustment` → tra phát lại theo (a) ở UoW riêng, có ⇒ trả DTO hiện hành (không vào guard) → `IIdempotencyGuard.ThucThiAsync(IdempotencyKey.Cua("CodAdjust", "{tenant}:{shipment}:{requestKey}"), payload canonical {shipmentId, newMinor, currency, reason}, xuLy)`. Trong `xuLy`:
   a. *(tra lại lần hai, trong UoW ghi — khoá phân tán có thể đã mất hiệu lực)* Tìm dòng theo `(TenantId, IdempotencyKey)` **mọi trạng thái** ⇒ có: `PayloadHash` khác ⇒ `ShippingHubConsts.MaXungDotPayloadMessaging` (`D-504`/`D-515` (1)); cùng ⇒ trả `AdjustmentId` (phát lại, 0 ghi, 0 gọi hãng — kể cả khi vận đơn đã chạm trần hoặc đổi trạng thái) — S2.
   b. Có dòng chưa hấp thụ khác của vận đơn ⇒ `0313`.
   — **Từ đây chỉ cho yêu cầu mới.** Đọc lại `Shipment` (một lần, trong khoá): `Status`, `CodAmount` (= `Old`).
   c. `client.CanChangeCodInStatus(Status)` ⇒ else `0302`.
   d. **Trần trước ngưỡng** (`D-600`/`D-624`): trần có giá trị và số dòng của vận đơn có `RequestedAtUtc` trong ngày lịch UTC+7 ≥ trần ⇒ `0304` (kể cả `New = 0`).
   e. `QuyDong(New) == QuyDong(Old)` (kể cả `0 → 0`) ⇒ `0308` (`D-625`; 0 dòng, không đếm trần, không `PendingApproval`).
   f. Quyết định duyệt (`CodApprovalPolicy`, không ném): nhánh **đầu tiên** khớp theo thứ tự `ZeroAmount` (`QuyDong(New) == 0` — `D-599`) · `ThresholdUnset` · `DailyCapUnset` · `AboveThreshold` (`|QuyDong(New) − QuyDong(Old)| > ngưỡng`, so `long`) ⇒ `PendingApproval`; không nhánh nào ⇒ `Requested`. `Old` là giá trị đọc trong khoá ở trên — **không** đọc ở bước 2.
   g. `AttemptNo = max(AttemptNo của vận đơn) + 1`; **B1** UoW `requiresNew` transactional: INSERT (`Status` theo (f) — `PendingApproval` ghi thẳng, S10), `OldCodAmount = Old`, `RequiresOtp` chụp cấu hình, outbox `CodAdjustmentRequestedEto`; `23505` theo **tên**, một trong ba `…_Open`/`…_AttemptNo`/`…_IdempotencyKey` (`ShippingHubViPhamRangBuoc.LaTrungYeuCauDoiCod`; khoá Redis hết lease giữa chừng, R8) ⇒ đọc lại như (a) ở **UoW mới**: có dòng cùng khoá ⇒ trả bản ghi cũ (khác nội dung ⇒ `Messaging:0001`); không có ⇒ `0313`. PostgreSQL chỉ báo **một** index vi phạm ⇒ `…_Open`/`…_AttemptNo` không đủ để kết luận "yêu cầu khác".
   h. `PendingApproval` ⇒ trả. Ngược lại ⇒ §5.2 (gọi hãng).
10. Kết quả guard: `TraVeKetQuaCu`/`DaThucThi` ⇒ nạp dòng theo `AdjustmentId` trả DTO **hiện hành**; `DangXuLy`/`XungDotPayload` ⇒ ném mã trong outcome.

### 5.2 Gọi hãng (B2, ngoài transaction) và ghi kết quả (B3, UoW `requiresNew` riêng)

**Hiện trạng (N289):** mọi hàng của bảng dưới đã có code — `W28-2b2` (`fb96d1bc`) làm `RequestOtpAsync` và `ChangeCodAsync` (A1), `W28-2c` (`ae1197f6`) làm `ChangeCodWithOtpAsync` (cùng hàm `ShipmentCodProviderStep.ChangeAsync`, `:114-147`; OTP sai `:186-205`), dùng chung đọc lại §5.3 (`:208-274`). Client ném ngoại lệ, hoặc trả `OtpInvalid` ở bước không gửi OTP ⇒ coi như `Unknown` (`0309`). Luật ghi kết quả lỗi của `D-637` (2) ở cuối mục này đã có code từ `W28-2d1` (`dec925d7`); phần xung đột `xmin` theo `D-645` đã có code từ `W28-4` (`3950a126`).

| Lời gọi | Outcome | Ghi (B3) | Ném |
|---|---|---|---|
| `RequestOtpAsync` (cần OTP) | `Success` + đã gửi OTP | `Requested → OtpSent`, `OtpSentAtUtc`, `OtpExpiresAtUtc = +OtpTtlSeconds` | — |
| | `Success` mà không gửi OTP | `→ Unknown` + `CodAdjustUnknown` | `0307` |
| `ChangeCodAsync` (A1) / `ChangeCodWithOtpAsync` | `Success` | đọc lại (§5.3) | — |
| `ChangeCodWithOtpAsync` | `OtpInvalid`, sau tăng < trần | `OtpSent → OtpFailed`, `OtpAttemptCount++` | `0303` |
| | `OtpInvalid`, chạm trần | `→ OtpExpired`, `CodAdjustmentFailedEto` | `0306` |
| mọi lời gọi | `PermissionDenied`/`StatusNotAllowed`/`AmountInvalid`/`NotFound` | `→ Failed` (#19), `FailureCode`, `FailureReason` đã che, `CodAdjustmentFailedEto`, 0 `Discrepancy` | `0302`/`0302`/`0308`/`0301` |
| | `Unknown` (timeout/5xx/parse) | `→ Unknown` + `CodAdjustUnknown` | `0309` |
| | `QuotaExceeded` | `→ Unknown` + `CodAdjustUnknown` | `0311` |

- Đúng **1** lời gọi đổi mỗi lần; **0** retry (tắt `MaxRetries` cho cổng COD — `ShippingHub.MaxRetries` của SHP-001 **không** áp vào `ICodProviderClient`).
- Mọi chuyển trạng thái: nạp entity, method máy trạng thái (NÉM nếu sai cạnh), `UpdateAsync(autoSave)` + `xmin`; xung đột ⇒ `0309` (§3.2 #16) — khuôn `SHP-002-arch` §1.1 "Đổi trạng thái có hàng rào DB" (S5). Xung đột xảy ra **sau** khi hãng đã trả lời lời gọi đổi COD còn đi qua lưới `D-637` (2)/`D-645` ở cuối mục này.
- Thứ tự "ghi rồi NÉM": UoW B3 `CompleteAsync` **rồi** ném ⇒ guard ghi `ThatBai` ⇒ POST lặp cùng `RequestKey` gặp bước tra theo dòng trước guard (§5.1 bước 9) và nhận dòng đã ghi.
- **Che OTP trong thông điệp hãng (✅ `W28-2c`):** `CarrierFailureMessageMasker` **không** tự che OTP 6 chữ số trong văn bản tự do (chỉ che trường JSON kiểu chuỗi tên `otp`… và dãy ≥ 9 chữ số — `CarrierFailureMessageMasker.cs:18-22`) ⇒ `ChangeAsync` che bằng `CarrierFailureMessageMasker.Apply(message, otp)` với **đúng** chuỗi OTP đã gửi hãng ngay khi nhận kết quả (`ShipmentCodProviderStep.cs:129-130`); mọi bước sau chỉ nhận bản đã che. Lát sau **không** được chuyển thông điệp thô của hãng xuống dưới điểm này. Ca `TC-05`: hãng trả thông điệp chứa OTP dạng văn bản tự do ⇒ 0 OTP ở DB, log, DTO, ETO.
- **Ghi kết quả bị lỗi sau khi hãng đã trả lời (`D-637` (2) và `D-645`, tạm chốt; thực thi BR-011; ✅ `W28-2d1`, nhóm (b) ✅ `W28-4` (`3950a126`) — `ShipmentCodProviderStep.cs:140-146`, `:150-151`, `:157-183`):** trong `ShipmentCodProviderStep.ChangeAsync`, từ lúc hãng đã trả lời tới hết ghi kết quả/đọc lại, lưới bắt **hai** nhóm ngoại lệ:
  - (a) ngoại lệ **không** phải `BusinessException`;
  - (b) `BusinessException` mã `0309` **và** `Data["reason"] = CodAdjustmentWriter.ConcurrencyConflict` (xung đột `xmin`, `CodAdjustmentWriter.cs:45-56`). Dòng xung đột có thể là `ShpCodRecords` chứ không phải yêu cầu, nên không được suy ra "luồng kia đã ghi yêu cầu".

  Mọi `BusinessException` khác đi thẳng, kể cả `0309` **không** có `reason` (`Unknown` đã ghi xong). Khi bắt được ⇒ `TryMarkUnknownAfterWriteFailureAsync` mở UoW mới, **không** gọi hãng lần nữa:
  - yêu cầu còn `Requested`/`OtpSent` ⇒ ghi `Unknown` (`MarkUnknownAsync(0309, CodAdjustUnknown)`) **một lần** rồi ném `0309` (không `reason`);
  - yêu cầu đã ở trạng thái khác (commit thật ra đã xong, hoặc luồng khác đã ghi kết quả — `EnsureInFlight`) **hoặc** lần ghi này cũng lỗi ⇒ ném lại **lỗi gốc** (nhóm (b): `0309` gốc còn `reason`), 0 ghi đè, 0 dòng lệch + log `Error` có `AdjustmentId`, **không** có OTP.

  Chỉ đổi điều kiện `catch` ở **một** chỗ này. **Không** đổi `CodAdjustmentWriter`, máy trạng thái, xung đột **trước** lời gọi hãng (`BeginOtpAttempt`), `RequestOtpAsync`, hai job. `CodReconcileJob` đưa `Unknown` về `Confirmed` ở nhịp sau khi hãng báo số mới (§5.5).
- **Test của lưới trên.** `D-645` (giao `qa`, `W28-4`): (i) đường OTP và không OTP, hãng trả `Success` + đọc lại số mới, lần ghi `ShpCodRecords` xung đột `xmin` đúng một lần ⇒ `Unknown`, đúng một `CodAdjustUnknown`, ném `0309`, một lời gọi đổi; nhập OTP lại ⇒ vẫn một lời gọi; đối soát sau đó ⇒ `Confirmed`, `CodAmount` = số mới. Ca này phải **đỏ** trên code trước khi sửa. (ii) `D637_2_xung_dot_xmin_hai_lan__nem_0309_goc_sau_hai_lan_thu_ghi` (`ShippingHubCodRecordTests.cs:450`): xung đột cả hai lần ⇒ hai lần thử ghi, `0309` có `reason = ConcurrencyConflict`; 0 dòng lệch đo trên PostgreSQL ở `D645_xung_dot_xmin_hai_lan__0_dong_lech` (`ShippingHubCodRecordHostTests.cs:239`). (iii) Các ca `TC17_…` về luồng khác đã ghi và hai luồng cùng `verify` giữ xanh, không sửa. `D-637` (2) (đã giao `qa`, `W28-2d1`): hãng giả trả `Success`, lần ghi kết quả ném lỗi DB một lần ⇒ `Unknown` + đúng một `CodAdjustUnknown`, ném `0309`, hãng giả đếm đúng 1 lời gọi (cả đường OTP và không OTP); lỗi ghi hai lần ⇒ ném lỗi gốc, 0 OTP trong log.
- 🚨 **Phần còn hở — `D-638` còn ĐỀ XUẤT, CHƯA ĐƯỢC LÀM:** tiến trình chết hoặc DB mất hẳn giữa lời gọi hãng và lần ghi thì luật trên không phủ. Sửa theo `D-638` đổi SRS đã ký ⇒ chờ chữ ký người; trước khi ký, `be` **không** đặt dấu `FailureCode` ở `BeginOtpAttempt`, **không** đổi nhánh job hay `Verify` theo `D-638`.
- 🚨 **CẤM bật adapter COD thật khi `D-638`, `D-640`, `D-641`, `D-642` chưa có kết luận của người** (`D-637`, `D-639` (1), `D-642` (5); khớp mục "Trạng thái triển khai" của SRS, dòng 6). Cả bốn còn đề xuất, **không** áp vào code trước khi ký. Chưa có cổng máy, giữ bằng hàng đợi `release`.
- `Discrepancy`: `RunId = "adj:" + AdjustmentId.ToString("N")` (36 ký tự ≤ 40 — ctor ném nếu dài hơn, `ShipmentDiscrepancy.cs:55`; S11); `ExpectedStatus = shipment.Status`; ghi qua `ShipmentDiscrepancyWriter` (dedup BR-013) và phát `ShipmentDiscrepancyFoundEto` khi `Inserted`.

### 5.3 Đọc lại và so-và-đặt (bước 10, §3.2 #5/#6/#11/#12)

1. `ReadCodAsync(trackingCode)` ngoài transaction. Không đọc được / `QuyDong(snapshot) ≠ QuyDong(New)` ⇒ UoW: `→ Unknown` + `CodAdjustNotApplied`; trả DTO `Unknown` (SRS §12: `200` + `status=Unknown`).
2. Khớp ⇒ **B3 một UoW**: `IShipmentCodLedgerRepository.TrySetCodAmountAsync(shipmentId, old, new, nowUtc)` = `ExecuteUpdateAsync` `SET CodAmount = @new, CodLastConfirmedAtUtc = @now WHERE Id = @id AND CodAmount = @old` (so `numeric` ở DB trên giá trị đã chuẩn hoá số nguyên đồng). `1` dòng ⇒ adjustment `→ Confirmed` (`ConfirmedAtUtc`), `ShpCodRecords` `Pending`: `Amount = New`, `ReconLineId = NULL`, `ReconMatchedAtUtc = NULL` (thiếu dòng ⇒ `ShipmentCodRecordProvisioner.DamBaoDongAsync` trong **cùng** UoW rồi cập nhật — `D-629`), dòng khác `Pending` ⇒ thêm `AmountMismatch`; outbox `CodAdjustmentConfirmedEto`; `Complete`.
3. `0` dòng ⇒ **huỷ UoW** (không complete), UoW mới: `→ Unknown` + `AmountMismatch` (expected = `Old`, actual = `CodAmount` hiện hành, `Currency`/`ActualCurrency` cùng `CodCurrency`), `Complete`, rồi ném `0314` (E17).
- ✅ **Nhánh "thiếu dòng" (`D-629`, `W28-2d1`):** `UpdateCodRecordAsync` (`ShipmentCodProviderStep.cs:277-290`) không thấy dòng ⇒ gọi `DamBaoDongAsync` trong cùng UoW, sau so-và-đặt (dòng mới mang số mới); cả UoW xác nhận được bọc bằng `RetryOnInsertRaceAsync` (`:256`, §5.6). Quét bù §5.5 (b) không thay cho nhánh này.
- Vì sao `ExecuteUpdate` thay entity + `xmin` cho `ShpShipments`: webhook `SHP-002` đổi `Status` cùng hàng sẽ làm `xmin` lệch ⇒ entity + `xmin` báo xung đột giả sau khi hãng **đã** áp số mới. CAS theo giá trị đúng nghĩa §8.1 #15. Hệ quả: webhook đang giữ entity cũ gặp xung đột `xmin` ⇒ đường thử lại có sẵn của `SHP-002` (rủi ro R3).

### 5.4 Xác thực, duyệt, từ chối, đóng tay

- **Verify** (đúng thứ tự code, `ShipmentCodAdjuster.cs:251-288`): đọc yêu cầu + vận đơn; cổng §3.4 ⇒ `0101`; yêu cầu chụp `RequiresOtp` mà cấu hình hãng nay **không** cần OTP (đổi trong lúc chờ nhập) ⇒ `0101` (`:258-259`; 0 ghi, 0 gọi hãng); giành `CodAdjustment` → từ đây theo luật khoá + ngắt kết nối §5.1 → đọc lại dòng yêu cầu **trong khoá, trước guard** (nguồn của `OtpAttemptCount` trong khoá guard) → guard khoá `CodAdjustVerify:{adjustmentId}:{OtpAttemptCount hiện hành}`, payload `{adjustmentId, otpAttemptNo}` (**không** OTP). Trong `xuLy`: máy trạng thái NÉM nếu trạng thái không cho xác thực (`EnsureCanVerify`; `OtpExpired` ⇒ `0303`, 0 gọi); quá `OtpExpiresAtUtc` **hoặc** `OtpAttemptCount >= OtpMaxAttempts` hiện hành (trần vừa bị hạ trong lúc chờ nhập lại) ⇒ UoW `→ OtpExpired` + ETO rồi `0303` (`:277-278`, 0 gọi); `CanChangeCodInStatus(Status hiện hành)` sai ⇒ `0302` (0 gọi, `D-119`); rồi `BeginOtpAttempt` và §5.2/§5.3.
- **Approve** (đúng thứ tự code, `ShipmentCodAdjuster.cs:307-337`): `0305` nếu không `PendingApproval`; cổng §3.4 ⇒ `0101`; `RequiresOtpToChangeCod` của hãng khác `RequiresOtp` đã chụp lúc yêu cầu (cấu hình đổi trong lúc chờ duyệt) ⇒ `0101`; Setting `RequireDistinctApprover` bật và `CurrentUser.Id == RequestedBy` ⇒ `0302` + log `Warning`; giành `CodAdjustment`; đọc lại `Shipment` trong khoá, `CanChangeCodInStatus` sai (vận đơn đã đi tiếp trong lúc chờ duyệt) ⇒ `0302`; mọi chặn trên: 0 ghi, 0 lời gọi hãng, yêu cầu **giữ** `PendingApproval` (lối ra: từ chối rồi tạo yêu cầu mới); UoW `→ Requested` + `ApprovedBy/At` (audit); rồi **cùng lời gọi** §5.2 (không đánh giá lại về `PendingApproval` — guard `ApprovedBy IS NULL`).
- **Reject:** `Reason` ⇒ `0312`; `0305`; UoW `→ Rejected` + `FailureReason` (đã che) + `CodAdjustmentFailedEto`; 0 gọi hãng.
- **CloseUnknown** (`ShipmentCodAdjuster.CloseUnknownAsync(Guid adjustmentId, string? reason, IShipmentCodReconciler reconciler)`, `ShipmentCodAdjuster.cs:357-382`; bộ đối soát truyền qua tham số vì chỉ đường này cần): `Reason` ⇒ `0312`; không `Unknown` ⇒ `0302`; giành `CodAdjustment` (chờ `LockWaitSeconds`; hết ⇒ `Lock:0001`); đọc lại trong khoá, job đã kết luận trong lúc chờ ⇒ `0302`; gọi `ReconcileCoreAsync(shipmentId, "man:yyyyMMddHHmm")` **một** lần. Yêu cầu hết `Unknown` (#12/#13) ⇒ giữ kết quả đó và trả; vẫn `Unknown` (#17) ⇒ UoW `→ Failed` + `ClosedBy/At` + `FailureReason` + `CodAdjustmentFailedEto`. **Không** sửa `CodAmount`, **không** đóng `Discrepancy`. Cả hai nhánh ghi dấu vết audit.

### 5.5 Đối soát COD (`ShipmentCodReconciler`) và hai job

✅ `W28-2d2` (`72a03451`).

- **`ReconcileCoreAsync(Guid shipmentId, string runId)` → `CodReconcileResultDto`** (`ShipmentCodReconciler.cs:101-165`): bên gọi **đã** giữ khoá `CodAdjustment`, hàm không giành khoá. `runId` do bên gọi đưa: job = `yyyyMMddHHmm`, đối soát tay và đóng tay = `man:yyyyMMddHHmm`; giá trị này ghi vào dòng lệch. Ba bên gọi: `CodReconcileJob`, `ReconcileAsync(Guid shipmentId)` (đối soát tay, tự giành khoá; `0301` khi vận đơn không có hoặc chưa có mã hãng), `CloseUnknownAsync` (§5.4). Kết quả `CodReconcileOutcome`:

  | Hãng trả | Ghi | Kết quả |
  |---|---|---|
  | (không có yêu cầu `Unknown`) | 0 ghi, 0 gọi hãng | `NothingToReconcile` |
  | số mới, so-và-đặt §5.3 thành công (#12, gồm luật "thiếu dòng" `D-629`) | `→ Confirmed` + ETO | `Confirmed` |
  | số mới, so-và-đặt lệch (#17 (c)) | giữ `Unknown` + `AmountMismatch` | `LedgerChanged` |
  | số cũ (#13) | `→ Failed` + `CodAdjustmentFailedEto` | `Failed` |
  | khác cả hai, hoặc khác loại tiền (#17 (a)) | giữ `Unknown` + `AmountMismatch` | `AmountMismatch` |
  | không đọc được (#17 (b)) | giữ `Unknown`, **0** dòng lệch mới | `NotReadable` |

- **Không đọc được số hãng (`D-639` (5)):** gồm hãng chưa cấu hình đủ (`0101` từ `CodProviderGate`, kể cả `SupportsReadBackCod != true`), client ném lỗi, hoặc hãng không trả số tiền. Log `Warning` + `shipping_reconcile_failed_total`, **không** ném. Không ghi `AmountMismatch` vì dòng này bắt buộc hai số tiền; yêu cầu vào `Unknown` theo §3.2 #10/#11 đã có sẵn một dòng lệch.
- **`CodReconcileJob`** (nhịp Setting `ShippingHub.Cod.ReconcilePeriodSeconds`): liệt kê cặp tenant × hãng **còn việc**; mỗi cặp giành `CodReconcileRun` (`SkipIfBusy`; bận ⇒ log `Warning` + `lock_skipped_total{module="shipping"}`), rồi theo thứ tự:
  1. Đối soát yêu cầu `Unknown`, mới trước; mỗi vận đơn giành `CodAdjustment` chờ 0, bận ⇒ bỏ lượt.
  2. Quét bù (a): dòng `Pending` có `ReconLineId`, vận đơn `Delivered` + `ConfirmedAtUtc` ⇒ `DanhGiaLaiKhiVanDonXacNhan`, mỗi dòng một UoW.
  3. Quét bù (b) (`D-629`): vận đơn có `ProviderTrackingCode` mà thiếu dòng `ShpCodRecords` ⇒ `DamBaoDongAsync`, mỗi vận đơn một UoW `requiresNew` bọc bằng `RetryOnInsertRaceAsync` (§5.6); không SQL thô xuyên tenant.
  4. Quét bù (c): vận đơn `Cancelled`/`Returned` còn dòng `Pending` ⇒ `Cancelled`.

  Lỗi một vận đơn hay một cặp không chặn phần còn lại. Trần `MaxMoiNhip = 100` cho **mỗi** loại việc / cặp / nhịp; trần này với yêu cầu `Unknown` là nợ P3 `D-639` (7).
- **`CodStaleRequestJob`** (khoá `CodAdjustRetry` `SkipIfBusy`; mỗi yêu cầu giành `CodAdjustment` chờ 0 và đọc lại trong khoá; 0 gọi hãng; trần 100/tenant/nhịp), đích chọn ở **một** chỗ (`ChonDich`, `D-637` (1)):
  - `Requested` quá `StaleRequestMinutes` ⇒ `Unknown` + `CodAdjustUnknown`. Mốc tính là `ApprovedAtUtc ?? RequestedAtUtc` (`D-639` (3)): yêu cầu phải duyệt chỉ vào `Requested` lúc được duyệt.
  - `OtpSent`/`OtpFailed` quá `OtpExpiresAtUtc` ⇒ `OtpExpired` + `CodAdjustmentFailedEto`, 0 dòng lệch.
  - **Không** đụng `PendingApproval`.
  - Dùng chung nhịp `ReconcilePeriodSeconds` với job đối soát, không có Setting riêng (`D-639` (4)). OTP quá hạn vì vậy đóng trễ tối đa một nhịp; `VerifyAsync` vẫn tự đóng ngay.
- **Guard trong hai job:** `IIdempotencyGuard` không gán tenant cho bản ghi (§5.6) ⇒ guard chạy ở ngữ cảnh host, khoá mang tenant: `CodReconcile:{tenant|host}:{provider}:{runId}` và `CodAdjustRetry:{tenant|host}:{adjustmentId}:{runId}`; phần ghi đổi sang tenant trong UoW riêng.
- **Mức log (`D-639` (6)):** đường người gọi `Information`. Trong vòng lặp job, việc thành công ghi `Debug`; việc cần chú ý ghi `Warning`/`Error`. `CodReconcileJob` ghi **một** dòng `Information` tổng cho nhịp có việc. Hai worker còn ghi `Information` lúc bắt đầu và kết thúc mỗi nhịp, kể cả nhịp rỗng, theo khuôn các worker ShippingHub khác.
- Hai worker `CodReconcileWorker`, `CodStaleRequestWorker` đăng ký ở `ShippingHubApplicationModule.cs:89-90`, sau cùng cờ `ShippingHub:Workers:Enabled` (`D-534`).
- **Chưa áp, chờ người ký:** `D-638` (lượt OTP dở dang), `D-641` (chờ đủ lâu mới kết luận từ số cũ).

### 5.6 Handler `ShpCodRecords`

- **Cửa tạo dòng `ShipmentCodRecordProvisioner.DamBaoDongAsync(shipmentId, ct)`** (✅ `W28-2d1`, `ShipmentCodRecordProvisioner.cs:32-40`; `D-629` (2)) — **một** hàm cho ba bên gọi (handler `ShipmentCreatedEto`, nhánh "thiếu dòng" §5.3, quét bù §5.5 (b)); chạy trong UoW của bên gọi: nạp `Shipment` (bộ lọc tenant; không thấy ⇒ `0301`); đã có dòng ⇒ trả dòng đó (không ghi); chèn dòng đọc từ `ShpShipments` (không tin ETO), `Status = Cancelled` khi vận đơn `Cancelled`/`Returned`, ngược lại `Pending` (đúng `CASE` backfill §4). Cửa **không** bắt `23505`, để ngoại lệ thoát ra: `RetryOnInsertRaceAsync` cùng lớp (`:46-58`) bắt **theo tên** `UX_ShpCodRecords_TenantId_ShipmentId` rồi chạy lại **cả UoW của bên gọi** đúng một lần (sau `23505` UoW cũ không ghi tiếp được). **Mọi** bên gọi PHẢI bọc UoW bằng hàm này (đã bọc: handler Created, xác nhận §5.3, quét bù §5.5); UoW được bọc không chứa lời gọi hãng. Cấm nơi thứ hai chèn `ShpCodRecords` (test quét: `InsertAsync` của `ShipmentCodRecord` chỉ trong lớp này).
- `ShipmentCreatedEto` (`ShipmentCodRecordCreatedHandler`, `ShipmentCodRecordHandlers.cs:36-62`) — **`D-646`, tạm chốt; ✅ `W28-4` (`3950a126`)**. Khuôn: `OrderCodAdjustmentHandler.cs:51-85`.
  - **Một UoW:** ở **ngữ cảnh host**, một UoW `requiresNew: true, isTransactional: true` bao cả `IIdempotencyGuard.ThucThiAsync` (khoá `CodRecordCreate:{tenant|host}:{shipment}`, khoá và payload không đổi) lẫn `DamBaoDongAsync`. Trong `xuLy` chỉ đổi sang tenant của sự kiện, **không** mở UoW thứ hai.
  - **Lỗi ⇒ huỷ cả hai:** guard trả lỗi ⇒ NÉM **trước** `CompleteAsync`; `xuLy` hay lần ghi guard ném ⇒ cũng không `CompleteAsync`. Kết quả: 0 bản ghi guard, 0 dòng sổ, inbox giao lại thì chạy từ đầu.
  - **Thua đua chèn:** `RetryOnInsertRaceAsync` bọc **ngoài** cả UoW này (gồm guard), không nằm trong `xuLy`.
  - **Guard che ngoại lệ gốc — đã kiểm (`W28-4`):** khi `xuLy` ném `23505`, guard còn ghi `ThatBai` trong chính UoW đó trước khi ném lại; lần ghi này có thể lỗi và **che** ngoại lệ gốc ⇒ `RetryOnInsertRaceAsync` không nhận ra tên index. Kết quả đo: ca `ShipmentCreated_thua_dua_chen__23505_that_coi_nhu_da_co` xanh sau `D-646` mà không phải sửa ca (`be` và ORCH chạy tập integration COD: 95/95, exit 0) ⇒ **không** thêm biến giữ ngoại lệ gốc. **Chưa đo:** trường hợp guard che lỗi bằng một `23505` cùng tên. **Không** nới điều kiện nhận `23505`, **không** sửa `IdempotencyGuard`.
  - **Code trước `3950a126`, lý do sửa:** guard ở UoW không transaction, dòng sổ ở UoW riêng ⇒ một lỗi DB thoáng qua có thể để lại bản ghi guard `DangXuLy` và làm đứng inbox tới 7 ngày (hạn giữ khoá, `IdempotencyGuard.cs:53`).
  - **Không đổi:** lỗi tất định (`0301`) vẫn NÉM và vẫn chặn inbox — nợ chặn phát hành `D-639` (2). Guard của yêu cầu đổi COD và `verify` **giữ** UoW không transaction: ở đó có lời gọi hãng, bản ghi guard phải commit trước (BR-018).
  - **Test (giao `qa`, `W28-4`, PostgreSQL, khuôn `StoreHongKhiChot` — `SalesCodAdjustmentHostTests.cs:136`):** ghi `HoanThanh` hỏng ⇒ có ném, 0 bản ghi guard, 0 dòng sổ; giao lại bằng store thật ⇒ đúng một dòng, guard `HoanThanh`; chạy cả host và có tenant; phải **đỏ** trên code trước khi sửa. Giữ xanh, không sửa: ba ca ở `ShippingHubCodRecordHostTests.cs:92`, `:113`, `:148`.
  - ⚠️ **Lý do guard chạy ở ngữ cảnh host — lỗi có sẵn của `IIdempotencyGuard`, CHƯA SỬA, chờ người:** bản ghi guard được tạo mà không truyền tenant (`modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:138-139`) ⇒ gọi lần hai cùng khoá trong tenant khác host ném `23505` (đã đo trên PostgreSQL). Lỗi này ảnh hưởng cả guard của yêu cầu đổi COD và `verify` (`W28-2b2`/`2c`, §5.1/§5.4). Chạy ở host chỉ là né tại handler này, hai job §5.5 và handler Sales, không phải bản sửa; sửa thuộc module `Messaging`.
- `ShipmentDeliveredEto` (`ShipmentCodRecordHandlers.cs:103-125`): đổi sang tenant của sự kiện, UoW `requiresNew`; không dùng guard; không có dòng ⇒ bỏ qua; `DanhGiaLaiKhiVanDonXacNhan` trả `true` ⇒ `CodCollectedEto` cùng UoW; `xmin` xung đột ⇒ ném (inbox thử lại).
- `CodCollectedEto` **không** tạo fact/sổ tiền ở bất kỳ đâu (`D-608`).

---

## 6. Chia lát cho `be` (mỗi lát ≤ ~600 dòng diff trừ migration; một nhánh `feat/gd3-wp28-cod`)

| Lát | Nội dung | TC chính | Cỡ diff (**ước đoán**, trừ migration + test) |
|---|---|---|---|
| **`W28-2a`** domain + migration | `Domain.Shared` (2 enum, `Kind` 6/7, 15 mã, hằng index/CHECK/setting, độ dài); 2 entity + `CodAdjustmentStateMachine` + hàm miền `ShipmentCodRecord`; cấu hình EF + 2 `DbSet` + migration `Added_ShippingHub_Cod` (backfill); map Host 15 mã; sửa test đếm (§4) | `TC-06`, `TC-18`, `TC-29`, `TC-41`, `TC-49` (SQL thô), `TC-60` (d)(e), `TC-64` (a)(b), `TC-66` (c), `TC-33`, `TC-68` (map) + test enum số đích danh | ~500 |
| **`W28-2b`** yêu cầu/duyệt/từ chối — ✅ **xong** (N288: `2b1` `0e1fc819`, `2b2` `fb96d1bc`) | `ICodProviderClient` + factory + `ShippingHubCodProviderOptions`; Setting (7) + `CodApprovalPolicy`; khoá; quyền (5); `IShipmentCodAppService` + DTO; `ShipmentCodAdjuster.RequestAsync`/`Approve`/`Reject` (đến hết B1 + `RequestOtpAsync`/A1); route `GET`×2, `POST cod-adjustments`, `approve`, `reject` | `TC-02`, `TC-04`, `TC-08`, `TC-09`, `TC-12`–`TC-16`, `TC-27`, `TC-40`, `TC-43`, `TC-44`–`TC-46`, `TC-48`, `TC-57`, `TC-58` (a)–(d), `TC-62`, `TC-25`, `TC-26`, `TC-42` | ~750 ⇒ **> 600: tách** `W28-2b1` (cổng hãng/factory/options, 7 Setting, 5 quyền, `CodApprovalPolicy`, 3 khoá — ~350; TC-16, TC-27, TC-42, TC-44–46, unit `CodApprovalPolicy`) + `W28-2b2` (app service, DTO, 3 method, 5 route — ~400; phần TC còn lại). `2b2` đã kéo về từ `W28-2c`: bảng kết cục §5.2 cho bước xin OTP và nhánh không OTP, đọc lại + so-và-đặt §5.3, 3 ETO `CodAdjustment*` (gồm `CodAdjustmentConfirmedEto`) |
| **`W28-2c`** xác thực + xác nhận — ✅ **xong** (N289: `ae1197f6`) | `VerifyAdjustmentAsync` + `VerifyCodAdjustmentDto` (`Otp` `[Required]`, tối đa 32, `[DisableAuditing]` — BR-004); các hàng `ChangeCodWithOtpAsync` của §5.2, dùng chung đọc lại + so-và-đặt §5.3; che OTP (§5.2); 6 metric đăng ký, 4 có điểm phát, 2 còn nợ (§3.7); route `verify` | `TC-01`, `TC-03`, `TC-05`, `TC-07`, `TC-10` (nhánh người nhập OTP; nhánh job ở `W28-2d2`), `TC-11`, `TC-17`, `TC-19`, `TC-28`, `TC-47`, `TC-50`, `TC-53`, `TC-56`, `TC-61`, `TC-68` | ~550 |
| **`W28-2d1`** cửa tạo dòng + handler — ✅ **xong** (N289: `dec925d7`) | cửa `DamBaoDongAsync` + `RetryOnInsertRaceAsync` (§5.6); handler `ShipmentCreatedEto` và `ShipmentDeliveredEto`; `CodCollectedEto` (+ ca reflection `D-628`); nhánh "thiếu dòng" khi `Confirmed` (§5.3, `D-629`); luật ghi kết quả lỗi `D-637` (2) (§5.2) | `TC-21` (a)(b) (chỉ phần "không `Collected`"; phần "có `Discrepancy`" **chưa phủ** — `SHP-003-AQ7`, §9.2), `TC-60` (a)(b)(c)(e), `TC-63` (a)(c)(d)(f)(g)(h) qua hàm miền + handler `ShipmentDeliveredEto` (`D-627` (1); phần hàm miền của (a)(c)(d)(f)(g) đã có test từ `W28-2a`), ca `D-637` (2) (§5.2, chưa có số TC) | ~300 |
| **`W28-2d2`** đối soát + job (**sau `W28-2d1`**) — ✅ **xong** (N290: `72a03451`; hai ca `D-639` (3)(5): `a1c69978`) | `ShipmentCodReconciler`; 2 job/worker (§5.5; `CodStaleRequestJob` theo `D-637` (1): `OtpSent`/`OtpFailed` quá hạn ⇒ `OtpExpired`, 0 gọi hãng, 0 `Discrepancy`, chọn đích ở **một** chỗ; **không** làm `D-638`); `CloseUnknown`; `TriggerReconcile`; quét bù (gọi cửa của `2d1`); route `close-unknown`, `cod-reconcile`; 2 metric còn nợ (§3.7 — `…_collected_amount_total` phát ở mọi nơi chuyển `Collected`, gồm handler của `2d1`); theo luật khoá + ngắt kết nối §5.1; quét bù bọc cửa bằng `RetryOnInsertRaceAsync` (§5.6); guard trong job theo §5.5; **0** cơ chế sinh lệch cho `TC-21` (a)(b) khi `SHP-003-AQ7` chưa được trả lời. Nợ P3 log sai của `TryMarkUnknownAfterWriteFailureAsync` đã trả (`ShipmentCodProviderStep.cs:168-175`) | `TC-10` (nhánh job), `TC-20`, `TC-22`, `TC-23`, `TC-32`, `TC-54`, `TC-55`, `TC-59`, `TC-60` (f), `TC-63` (e) (quét bù) | ~400 |
| **`W28-2e`** sổ đọc + quét kiến trúc — ✅ **xong** (N290: `1865313e`) | `ICodLedgerReader` + `CodLedgerReader`; test cách ly tenant, hiệu năng, quét mã | `TC-24`, `TC-30`, `TC-31`, `TC-34`, `TC-51`, `TC-52`, `TC-65`, `TC-66` (a)(b)(d), `TC-67` | ~300 |
| **`W28-2f`** Sales consumer (`D-626`; **sau `W28-2c`** — `D-632` (3); `CodAdjustmentConfirmedEto` đã có ở Contracts từ `W28-2b2`) — ✅ **xong** (N290: `7d9aeaef`; `OrderCodAdjustmentHandler`). Handler NÉM đúng `TC-36`; hệ quả chặn inbox là nợ chặn phát hành (`D-639` (1), đề xuất `D-640`) | `Order.CapNhatCodTheoVanDon` + hằng `eCommerce:Order:0013` `CodKhongKhopVanDon` (`src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs`) + map Host `409`; handler Sales `CodAdjustmentConfirmedEto` (UoW `requiresNew`, inbox + guard `CodAdjustConfirmed:{tenantId}:{adjustmentId}`, không thấy đơn ⇒ NÉM); `ProjectReference` `Sales.Application → ShippingHub.Application.Contracts` + **test kiến trúc mới** cho ngoại lệ (§2.1) | `TC-35`, `TC-36`, `TC-37`, `TC-38`, `TC-39` + `sal-003` `TC-28` (ca map Host `0013` ⇒ `409`) | ~250 |

Mọi lát `W28-2a`…`W28-2f` đã xong. Nợ còn lại: mục "Trạng thái triển khai" của SRS.

Việc đầu tiên mỗi lát: `dotnet build` + test xanh trên nhánh; lát có DI mới (2b, 2d1, 2d2, 2f) ⇒ khởi động Host thật. `0` sửa `eCommerce.slnx`/`Directory.Packages.props`.

---

## 7. Bảng ánh xạ

### 7.1 BR → lớp → test

| BR | Lớp chịu trách nhiệm | Test |
|---|---|---|
| BR-01 gọi hãng mới đổi | `ShipmentCodAdjuster`; `Shipment.CodAmount` setter private; CAS repo | `TC-01`, `TC-09`, `TC-37` |
| BR-02 không hard-code hãng | `ShippingHubCodProviderOptions`, `ICodProviderClient` | `TC-02`, `TC-08`, `TC-16`, `TC-27`, `TC-44`–`TC-46` |
| BR-03 2 bước | `CodAdjustmentStateMachine`, CHECK `_OtpSentAt`/`_OtpRequiresOtp` | `TC-01`, `TC-02`, `TC-29` |
| BR-04 OTP không lưu/log/DTO | `VerifyCodAdjustmentDto`, guard payload không OTP | `TC-05` |
| BR-05 TTL | `ShipmentCodAdjustment.OtpExpiresAtUtc`, `CodStaleRequestJob` | `TC-10` |
| BR-06 trần thử OTP | state machine #7–#9 | `TC-11` |
| BR-07 ngưỡng/về 0/trần/tự duyệt | trần: `ShipmentCodAdjuster` bước 9 (d) ném `0304`; ngưỡng/về 0: `CodApprovalPolicy` bước 9 (f); `Approve`/`Reject` | `TC-12`, `TC-13`, `TC-15`, `TC-43`, `TC-48` |
| BR-08 `Reason` ≥ 10 | app service + CHECK `_Reason` | `TC-14`, `TC-56` |
| BR-09 tiền/`QuyDong` | `ShippingMoney.ToVndMinorUnits` (dùng lại) | `TC-06`, `TC-40`, `TC-41`, `TC-62` |
| BR-10 đọc lại bắt buộc | §5.3, CHECK `_ConfirmedAt` | `TC-07`, `TC-44`, `TC-45` |
| BR-11 `Unknown` + lối ra | §5.2, `ShipmentCodReconciler`, `CloseUnknown` | `TC-19`, `TC-47`, `TC-59` |
| BR-12 idempotency | `IIdempotencyGuard` + 2 UNIQUE | `TC-04`, `TC-23`, `TC-57`, `TC-58`, `TC-60` |
| BR-13 máy trạng thái NÉM | `CodAdjustmentStateMachine`, `xmin` ⇒ `0309` | `TC-03`, `TC-17`, `TC-18`, `TC-61` |
| BR-14 không tự sửa số hãng | `ShipmentDiscrepancyWriter` | `TC-20`, `TC-21` (a)(b), `TC-63` (a)(c)–(h) qua hàm miền, `TC-64` (a)(b); `TC-63` (b) đường ETO, `TC-64` (c)(d), `TC-21` (c)(d) ⇒ **WP-29 (`D-627`)** |
| BR-15 khoá | `ShippingHubLockKeys` | `TC-22`, `TC-42`, `TC-52` |
| BR-16 `[Authorize]` cấp class | `ShipmentCodAppService`, controller | `TC-25`, `TC-26` |
| BR-17 mã trong module | `ShippingHubErrorCodes` + map Host | `TC-33`, `TC-68` |
| BR-18 không giữ transaction qua HTTP | `[UnitOfWork(isTransactional: false)]` + `requiresNew` | `TC-34` |
| BR-19 NND | 4 unique NND | `TC-24`, `TC-49`, `PostgreSqlSchemaTests` |
| BR-20 metric | `eCommerceMetricNames` | `TC-28` |
| BR-21 `Order.CodAmount` theo COD | `Order.CapNhatCodTheoVanDon` + handler Sales `CodAdjustmentConfirmedEto` (lát `W28-2f`, `D-626`) | `TC-35`–`TC-39` |
| BR-22 một yêu cầu mở + CAS | partial UNIQUE + `TrySetCodAmountAsync` | `TC-49`, `TC-50`, `TC-19` (c), `TC-61` |
| BR-23 sổ đọc qua Contracts | `ICodLedgerReader` | `TC-65`–`TC-67` |

Mọi BR có test trong WP-28; phần ghi "WP-29 (`D-627`)" là ca của đường `CodLineMatchedEto`, không phải BR thiếu test.

### 7.2 TC → tầng

| Tầng | TC |
|---|---|
| Unit (`test/eCommerce.Tests`) | `TC-01`–`TC-03`, `TC-06`–`TC-16`, `TC-18`, `TC-22`, `TC-25`–`TC-28`, `TC-30`, `TC-31`, `TC-33`, `TC-35` (Sales.Domain), `TC-36` (Sales.Application), `TC-38`, `TC-39`, `TC-40`–`TC-48`, `TC-52`, `TC-57`, `TC-59`, `TC-62`, `TC-66`; quét `D-630` (0 hiện thực `ICodProviderClient` ngoài `test/`); test khoá giá trị + quét token `D-504`; reflection ETO `D-628` |
| Integration PostgreSQL (`test/eCommerce.IntegrationTests`) | `TC-04`, `TC-17`, `TC-20`, `TC-21` (a)(b), `TC-23`, `TC-24`, `TC-29`, `TC-32`, `TC-37`, `TC-49`, `TC-50`, `TC-51`, `TC-53`–`TC-56`, `TC-60` (a)–(f), `TC-61` (partial UNIQUE), `TC-63` (a)(c)–(h) qua hàm miền + handler `ShipmentDeliveredEto`, `TC-64` (a)(b), `TC-65`, `TC-67` |
| WP-29 (`D-627`) | `TC-63` (b) đường ETO `CodLineMatchedEto`, `TC-64` (c)(d), `TC-21` (c)(d) |
| Endpoint/Host HTTP | `TC-19` (`409`), `TC-68`, ma trận `200/401/403` 8 route, `TC70` Host `38` mã, `sal-003` `TC-28` (map `eCommerce:Order:0013` ⇒ `409`), Host `Development` `POST cod-adjustments` ⇒ `400` `0101`, 0 dòng (`D-630`) |
| Unit + Integration | `TC-05`, `TC-19`, `TC-34`, `TC-58` (a)(b), `TC-61` |
| Unit + Integration (S13, SRS v0.15) | `TC-58` (c) POST lặp cùng `RequestKey` **sau khi vận đơn chạm trần** (`D-600`) ⇒ trả bản ghi cũ, **không** `0304`, 0 lời gọi hãng · (d) POST lặp cùng `RequestKey` **sau khi vận đơn đổi trạng thái** không còn cho đổi COD ⇒ trả bản ghi cũ, **không** `0302`, 0 lời gọi hãng. Đỏ khi kiểm trần/trạng thái đặt trước bước 9 (a) — khuôn như `TC-62` (d) |

---

## 8. Rủi ro & điểm chặn

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | 0 adapter hãng thật ⇒ tính năng không dùng được ở production tới khi Q2 trả lời | đúng thiết kế fail-closed (`0101`); chặn release ghi ở SRS §6.3 |
| R2 | Guard `ThatBai` không so payload (`IdempotencyGuard.cs:124-126`) ⇒ POST lặp khác nội dung sau lỗi đi vào `xuLy` | bước (a) §5.1 so `PayloadHash` của dòng; mã theo `D-504`/`D-515` (1) |
| R3 | `ExecuteUpdate` đổi `xmin` của `ShpShipments` ⇒ webhook đang giữ entity cũ xung đột | đường thử lại `SHP-002` có sẵn; `qa` thêm ca đồng thời COD × webhook |
| R4 | ETO là thông báo ⇒ consumer tiền phải có đường bắt kịp | `D-628`: fail-closed phía consumer (NÉM ⇒ DLQ) + `TC-38` + test reflection danh sách bao đóng; nợ đường bắt kịp có chủ |
| R5 | Backfill `ON CONFLICT` trên index NND | đã dựng lại trên bảng tạm PG 17.12 `BEGIN…ROLLBACK` (DOCREV N285): PostgreSQL suy được đích, lần 2 `INSERT 0 0` với `TenantId NULL`; `TC-60` (d) trên migration thật vẫn là bằng chứng; `pg_dump` trước |
| R6 | Đếm trần "ngày UTC+7" lệch biên | hàm thuần tính `[startUtc, endUtc)` + ca biên 16:59:59/17:00 UTC |
| R7 | FE `W28-3` không có hãng giả để thao tác | `D-630`: không adapter mô phỏng; FE dựng trạng thái bằng dữ liệu giả ở unit test FE; E2E đổi COD + OTP là nợ chờ sandbox GHN (R3-2) |
| R9 | `W28-2f` chạm module `Sales`; CR-1.1 `SAL-003` đã được người duyệt ([biên bản 22/12 WP-28](../../bien-ban-duyet-gd3-3-wp28-2026-12-22.md)) | lát cuối; điều kiện mở theo `D-632` (3) (`W28-2c` xong) đã đủ (`ae1197f6`, §6) |
| R10 | `Collected` không đạt được trong WP-28 (`D-627`) | đúng fail-closed P4/`D-608`; consumer `REP`/`ACC` không được giả định có `Collected` trước WP-29 |
| R8 | Redis chết ⇒ mất tuần tự | hàng rào DB: 3 UNIQUE + `xmin` + CAS |

---

## 9. SRS-delta và câu hỏi

### 9.1 SRS-delta (BA sửa — arch **không** sửa SRS) — **cả 12 dòng đã áp vào SRS v0.14** (BA, N285; SRS §15.4 dòng v0.14)

| # | Chỗ SRS | Sửa | Trạng thái |
|---|---|---|---|
| S1 | D7, §8.2 bảng khoá "TTL 30 s" | "chờ `ShippingHub.LockWaitSeconds`; giữ suốt bước 3–7, nhả khi xong; tiến trình chết ⇒ lease Redis hết hạn" | ✅ đã áp v0.14 |
| S2 | §1 bước 3 "đọc yêu cầu **chưa hấp thụ** … cùng `RequestKey` ⇒ trả lại" | tra theo `IdempotencyKey` **mọi trạng thái**; `PayloadHash` khác ⇒ `Messaging:0001` (`D-504`/`D-515` (1)) | ✅ đã áp v0.14 |
| S3 | §7.1 `CodDiscrepancyFoundEto` | dùng lại `ShipmentDiscrepancyFoundEto` | ✅ đã áp v0.14 |
| S4 | §7.1 cột "Idempotent?" | phân loại `INotificationEvent` cho 4 ETO + nợ đường bắt kịp (`D-628`) | ✅ đã áp v0.14 |
| S5 | §6.1 `IShipmentCodRepository.TryApplyTransitionAsync` | entity + `xmin` cho `ShpCodAdjustments`; `IShipmentCodLedgerRepository.TrySetCodAmountAsync` (CAS) cho `ShpShipments` | ✅ đã áp v0.14 |
| S6 | §3.3 "Tạo" | quét bù dòng thiếu theo tenant qua cùng cửa tạo dòng (`D-629`) | ✅ đã áp v0.14 |
| S7 | §8.2 khoá `shipping:cod-provider-config` | bỏ (0 bên gọi) | ✅ đã áp v0.14 |
| S8 | §6.1 | `IShipmentCodAdjuster` ở `Application`; `ICodProviderClient` ở `Domain`; `CanChangeCodInStatus(ShipmentStatus)` | ✅ đã áp v0.14 |
| S9 | §1 bước 2, §12 | tiền tệ ≠ `CodCurrency` ⇒ `0308`; Setting không parse được ⇒ `0101` | ✅ đã áp v0.14 |
| S10 | §3.2 #1, §12 `202` | ghi thẳng `PendingApproval` lúc INSERT; HTTP `200` + `status=PendingApproval` | ✅ đã áp v0.14 |
| S11 | §5.2 `ShpDiscrepancies` `RunId` | `"adj:" + AdjustmentId:N` (≤ 40) | ✅ đã áp v0.14 |
| S12 | §11 mục 8, 11; §14 `TC-35`–`TC-39`, `TC-63`, `TC-64` (c)(d) | Sales trong WP-28 lát `W28-2f` (`D-626`); đường `CodLineMatchedEto` sang WP-29 (`D-627`) | ✅ đã áp v0.14 |

| # | Chỗ SRS | Sửa | Trạng thái |
|---|---|---|---|
| S13 | §1 bước 2–3, §3.2 #1, §4.1, §8.2 (DOCREV arch #1 P2 + DOCREV SRS #21) | trạng thái vận đơn (`0302`), trần (`0304`), `New = Old` (`0308`) và quyết định duyệt dời vào bước 3 trong `xuLy`, **sau** tra `IdempotencyKey` và `0313`; `Old` đọc một lần trong khoá; `TC-58` (c)(d) | ✅ đã áp vào SRS v0.15 |

Vòng 2 **không** sinh SRS-delta mới: tên cửa `ShipmentCodRecordProvisioner.DamBaoDongAsync` là chi tiết hiện thực (SRS v0.14 ghi "cùng cửa tạo dòng của handler").

### 9.2 Câu hỏi — **1 câu mở cho người** (`SHP-003-AQ7`; `AQ1`–`AQ6` đã đóng)

| Id | Câu | Kết quả |
|---|---|---|
| `SHP-003-AQ1` | Handler Sales `CodAdjustmentConfirmedEto` + hàm `Order` trong WP-28? | **`D-626`**: làm trong WP-28, lát `W28-2f`; CR-1 `sal-003` §7.5, mã `eCommerce:Order:0013` (khác đề xuất (a) của ARCH) |
| `SHP-003-AQ2` | Handler `CodLineMatchedEto` khi ETO chưa có | **`D-627`**: sang WP-29; WP-28 dựng hàm miền + cửa 2 + quét bù |
| `SHP-003-AQ3` | Phân loại 4 ETO COD | **`D-628`**: `INotificationEvent`, danh sách bao đóng đích danh trong test |
| `SHP-003-AQ4` | Mã khi phát lại sau `ThatBai` mà payload khác | **đóng theo `D-504` + `D-515` (1)** (không dòng mới): hằng `ShippingHubConsts.MaXungDotPayloadMessaging` |
| `SHP-003-AQ5` | Quét bù `ShpCodRecords` thiếu | **`D-629`**: có, theo tenant, qua cùng cửa tạo dòng |
| `SHP-003-AQ6` | Adapter COD mô phỏng | **`D-630`**: không; fake chỉ ở `test/` |
| `SHP-003-AQ7` | ⬜ **MỞ — chờ người.** SRS `TC-21` (a)(b) đòi "có `Discrepancy`" và "`0310` nếu cố chuyển" khi hãng báo đã thu mà chưa có dòng `REC-003`. Sửa ca test hay thêm cơ chế sinh lệch? | Đề xuất **(a)**, xem dưới bảng |

**`SHP-003-AQ7` — vì sao SRS không đủ để thiết kế vào `W28-2d2`:**

- `BR-14`, §3.3 và §8.1 #7 chỉ quy định vế cấm (không sang `Collected`); không chỗ nào nói thành phần nào ghi lệch khi "hãng báo đã thu", ghi `Kind` gì, `RunId` nào.
- Hợp đồng không có tín hiệu "đã thu": `ProviderShipmentEvent` (`WebhookVerification.cs:44-51`) và `CodProviderSnapshot` (`CodProviderModels.cs:86-99`) chỉ mang số tiền + loại tiền; `ShipmentStatus` không có `Collected`.
- Không `Kind` nào khớp: `AmountMismatch` cần hai số tiền **khác nhau** (đầu vào của (a)(b) không nói số lệch); `CodAdjust*` thuộc yêu cầu đổi COD; `WebhookOnly` thuộc trạng thái vận đơn.
- Chưa có dòng `REC-003` thì code sản phẩm không có đường nào "cố chuyển" để ra `0310` (`GhiNhanDongDoiSoatKhop` chưa có bên gọi — `D-627`).

Phương án: **(a)** `ba` sửa `TC-21` (a)(b) còn "không `Collected`, 0 `CodCollectedEto`" (lệch số tiền đã có `TC-20`; `Discrepancy`/`0310` để ở (d), WP-29) — đổi SRS đã ký nên cần người; **(b)** giữ ca test và định nghĩa cơ chế mới (tín hiệu "đã thu" từ hãng + `Kind` mới) — đổi hợp đồng §6.1, phụ thuộc tài liệu NCC chưa xác minh. Cho tới khi có câu trả lời: không làm cơ chế nào.

---

## 10. Tự kiểm

- Mọi `file:dòng` ở §1.1 đã mở trong phiên N285; chỗ chưa mở ghi "chưa đối chiếu".
- Mọi bảng mới có module chủ `ShippingHub`, `TenantId`, unique NND; mọi endpoint dưới `[Authorize]` cấp class.
- Mỗi thay đổi schema có đường lùi (§4.1); mỗi hợp đồng có chữ ký + bên gọi (§3).
- Khoá ngoài vùng: Q1–Q4, Q9 chờ nhà cung cấp ⇒ fail-closed `0101`, 0 lời gọi API production, 0 trường hãng đoán.

# `SHP-001` — Kiến trúc phần code (WP-20 / `W20-1`)

> Vai **ARCH**, phiên **N233**, chuỗi `gd3-2`, hàng `W20-1` (bước F2), nhánh `feat/gd3-wp20-ghn`. **Vòng 2** — sửa theo
> [`SHP-001-arch-docreview.md`](../../reviews/SHP-001-arch-docreview.md) (vòng 1: 2 P1 · 7 P2 · 15 P3) và `D-514`, `D-515`, `D-516`, `D-517`.
> **Vòng 3 (hẹp, phiên N234)** — chỉ sửa #25 (P2, nhánh `AlreadyExisted` — §3.5, §4, §5.1 bước 7, §7 `W20-2d`, §9.1 S17), #26 (P3, header), #27 (P3, §10) của docreview arch vòng 2; 0 đổi `D-xx`.
> **Vòng 4 (hẹp, phiên N238, sau lát `W20-2e` — nguồn `2e365ec3`, test `31f9759e`)** — khớp as-built và SRS **v0.5.11** + `D-519`: §3.4 (khung `HttpClient` typed, ánh xạ HTTP, `CarrierLookupResult`), §3.5 (kiểu đã dựng ở `2e`), §3.7, §7 (trạng thái + nợ chuyển `2f`), §9.1 S19–S22, §9.3, §10; 0 đổi `D-xx`, 0 đổi schema.
> **Vòng 5 (hẹp, phiên N240, lát `W20-2f-2`)** — áp `D-524` (§3.7, §7 hàng `W20-2f` + nợ 4: `0103` = mã + `data.reason`, FE map thông điệp, SRS **v0.5.14** TC-70); as-built `ShipmentController` + map HTTP `0101`–`0113` (§3.1, §7); số dòng Host đo lại (§1.1, §3.1, §3.7); kết luận suy từ mã cho thứ tự DI `GhnCarrierProvider` (§7 nợ 2); 0 đổi schema.
> **Vòng 6 (hẹp, phiên N240, lát `W20-2f-2`)** — áp `D-525`: route `ShipmentController` `api/app/shipping` ⇒ **`api/v1/shipping`** (chỉ đổi tiền tố, giữ đường con + verb + permission + DTO; theo `D-13`/`D-14`) ở §1.2, §2, §3.1 (route + as-built + phiên bản), §7 `2f-2`; giữ lý do controller tường minh (UoW + tên route) và `[RemoteService(IsEnabled = false)]` trên `ShipmentAppService` ⇒ một bề mặt; khớp SRS **v0.5.15** §6.2; 0 đổi schema.
> **Vòng 7 (hẹp, phiên N241, lát `W20-2g`)** — khớp as-built ước tính phí/hãng/bảng giá và SRS **v0.5.16** (§6.1/6.2/12/13/14) theo `D-526`…`D-530`: §5.3 (as-built `ShipmentFeeEstimator`, ranh giới mềm/NÉM), §6 (metric: nhãn `reason` tập đóng, 3 counter đã có), §7 (hàng `W20-2g` ✅, nợ 4 TC-70); 0 đổi schema, 0 hợp đồng liên module mới.
> **Vòng 8 (hẹp, phiên N244, `W20-4` F5)** — áp `D-532` #3 (khớp SRS **v0.5.20** §8.2 #5/#6/#10, §12, TC-88…TC-91): §5.2 thêm khoá `ShipmentCreate` + đọc lại trong khoá, nhánh lệch "hãng ĐÃ huỷ, ghi DB thất bại" (`carrierCancelled`), ràng buộc chuyển WP-21; §6 hàng `POST .../cancel`. Nhãn: **thiết kế, chưa as-built**. 0 đổi schema, 0 hợp đồng liên module mới, 0 metric mới.
> **Vòng 9 (hẹp, phiên N247, `W21-1` F2 — việc `D-534` (5)/`D-535` (2) chuyển từ `ba` sang `arch`, docreview `SHP-002` vòng G1 #23)** — §3.7 dòng `RateSyncPeriodSeconds` ghi "đã khai, chưa có job đọc" (`D-535`); §5.4 đăng ký worker có điều kiện theo `ShippingHubWorkersOptions` + log `Warning` khi tắt (`D-534`, thiết kế, chưa as-built) và sửa ghi nhầm `RunOnStart`. 0 đổi schema, 0 hợp đồng liên module mới.
> Tài liệu này **chỉ thiết kế** phần code của [`shp-001-adapter-ghn-tinh-phi-van-don.md`](./shp-001-adapter-ghn-tinh-phi-van-don.md) (sau đây gọi **SRS**, bản gắn **v0.5.7** — `D-513`).
> **Không** code, **không** sinh migration, **không** sửa SRS. Chỗ thiết kế buộc lệch SRS ⇒ ghi ở §9.1 (SRS-delta, BA sửa), không tự sửa.
> Docreview SRS: [`SHP-001-docreview.md`](../../reviews/SHP-001-docreview.md) (v0.5.7: 0 P1 · 0 P2 · 25 P3). Handover vào: [`handover-n232.md`](../../nhanh/handover-n232.md) §4–§5.
> Khuôn tài liệu: [`LOY-001-arch.md`](../loyalty/LOY-001-arch.md) (module mới gần nhất). Quyết định áp dụng: `D-17`, `D-89`, `D-108`, `D-109`, `D-110`, `D-114`, `D-116`, `D-118`, `D-128`…`D-131`, `D-141`, `D-232`, `D-424`, `D-472`, `D-490`, `D-503`, `D-511` (ĐỀ XUẤT, chờ người), `D-512`, `D-513`, **`D-514`, `D-515`, `D-516`, `D-517`**, `D-518`, `D-519`, `D-524`, `D-525`, `D-532` ([decisions](../../nhanh/decisions.md)).
>
> **Module chủ của mọi bảng/DTO/endpoint/worker dưới đây: `ShippingHub`** — trừ chỗ ghi rõ "thay đổi chéo" (`Address`, `Sales`, `src/`, `shared/`).
> Mọi `file:dòng` ở §1.1 đọc trong phiên N233 bằng `codegraph_explore`/`Read`, hoặc lấy từ docreview arch vòng 1 (ghi **"docreview #n"** — `docrev` đã đo). Chỗ ghi **"chưa đo"** là chưa kiểm, BE đo trước khi dựa vào.
>
> 📄 **Loại tài liệu:** `-arch` là tài liệu bổ trợ, **ngoài** mẫu 16 mục mà `check-feature-doc.ps1 -WP14` áp cho SRS.

graph: `codegraph_explore "ICarrierAddressResolver … ResolveCarrierAddressCodeByCodeAsync TraNguoc"` -> `ICarrierAddressResolver` (đường Guid `D-232`) **có**, cửa mã `D-110` **0 ký hiệu**; `codegraph_explore "Order shipping snapshot … ShippingAddressId CodAmount WeightGram DatVanChuyen"` -> `Order` **không** có snapshot giao hàng, `ShippingAddressId` **0 ký hiệu**; `ShippingHub` 0 ký hiệu (handover N232 §5 #6). Vòng 2: dùng lại kết quả đồ thị của docreview arch (dòng 25-31) + `Read` có chủ đích (`shp-002` §5.2, `LoyaltyDbContextModelCreatingExtensions.cs:42-48`).

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đã có (đọc từ code)

| Thành phần | Hiện trạng | Bằng chứng |
|---|---|---|
| Module `ShippingHub` | **chưa có** — 0 ký hiệu, không thư mục `modules/ShippingHub` | codegraph N233; SRS §15.2 F1 |
| Tra ngược đường **Guid** (`D-89`/`D-232`) | **Có**: `ICarrierAddressResolver` **1** method `ResolveCarrierAddressCodeAsync(ResolveCarrierAddressCodeRequest(string CarrierCode, Guid OurAdministrativeUnitId))` → `CarrierAddressCodeResultDto(Mapping, Unit)`; lỗi fail-closed `0501`/`0502`/`0504`/`0505`/`0510` | `modules/Address/eCommerce.Address.Application.Contracts/Carrier/CarrierAddressResolverContracts.cs:19-37` |
| Hiện thực đường Guid | `CarrierAddressResolver : ICarrierAddressResolver, ITransientDependency` — nạp **toàn bộ** ánh xạ + đơn vị rồi gọi `TraNguoc`; mapper dùng chung `ChuyenMapping` (`internal static`) / `ChuyenDonVi`. ⚠️ Đọc danh mục **không** đổi ngữ cảnh host — **không** là khuôn cho phần đọc danh mục của cửa mã (§3.2, docreview #20) | `modules/Address/eCommerce.Address.Application/CarrierAddressResolver.cs:19-62` (mapper `:47`, `:60`) |
| Ánh xạ hãng lưu mã hãng **chữ hoa** | `CarrierAddressMapping.TaoMoi` lưu `CarrierCode.Trim().ToUpperInvariant()`; `TraNguoc` so `OrdinalIgnoreCase`; `ShpCarriers.ProviderCode` = `ghn` chữ thường | `modules/Address/eCommerce.Address.Domain/Carrier/CarrierAddressMapping.cs:158` (docreview #5); hằng `0501`…`0510` `:11-59` |
| Luật tra ngược | hàm thuần `CarrierAddressMappingResolver.TraNguoc` — thiếu tham số ⇒ `0505`, không thấy đích ⇒ `0501`, đích đóng ⇒ `0504`, > 1 `DaXacMinh` ⇒ `0510`, 0 `DaXacMinh` ⇒ `0502` | `modules/Address/eCommerce.Address.Domain/Carrier/CarrierAddressMappingResolver.cs:121-197` |
| Test chốt `D-232` | `D232_hop_dong_hep_dung_MOT_method_va_app_service_khong_ke_thua` — `ICarrierAddressResolver` **đúng 1** method | `test/eCommerce.Tests/AddressSync/AddressCarrierContractGuardTests.cs:129` (docreview D5) |
| Cửa **mã** `D-110` (`ResolveCarrierAddressCodeByCodeAsync`) | **chưa có** (0 ký hiệu) | codegraph N233 |
| Tra đơn vị theo khoá tự nhiên | `AdministrativeUnitResolver.TraTheoMa(donVi, schemaVersion, level, code)` — gọi `ChuanHoaMa` (trim; mã rỗng/sai ⇒ `Address:0002` `MaKhongHopLe`), kiểm phiên bản, không thấy ⇒ `KhongTimThayDonVi` | `modules/Address/eCommerce.Address.Domain/AdministrativeUnitResolver.cs:20-43` (docreview #21) |
| Đọc danh mục ở ngữ cảnh host (`D-472`) | `AddressDirectory.DocDanhMucAsync` đổi `ICurrentTenant.Change(null)` khi đọc danh mục | `modules/Address/eCommerce.Address.Application/AddressDirectory.cs:398-405` |
| Snapshot địa chỉ (đọc liên module) | `DiaChiSnapshotDto` (mã + tên tỉnh/huyện/xã, `SchemaVersion`, `SoNhaDuong`, `DiaChiDayDu`, `CoDungDuoc`); `IAddressDirectory.TimTheoIdAsync` (ước tính **giỏ**, `D-108` (3)) | `modules/Address/eCommerce.Address.Application.Contracts/AddressContracts.cs:41-54,157-168`; `modules/Address/eCommerce.Address.Application/AddressDirectory.cs:132-137` |
| Đơn hàng — trường vận chuyển | `CarrierCode`, `TrackingNumber`, `CodAmount` (`decimal?`), `ShippingFeeCustomer`, `ShippingFeeActual`, `WeightGram` (`int?`), `Currency` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:110-130,153` |
| Đơn hàng — ghi vận chuyển | `DatVanChuyen(...)` ghi một lần cả sáu trường (bên gọi tương lai = consumer `ShipmentCreatedEto` của Sales, SRS §7.1) | `Order.cs:292-334` |
| Đơn hàng — snapshot giao hàng (`D-108`) | **KHÔNG có** | codegraph N233; SRS §15.2 F7 (a) |
| Dòng đơn — số lượng | `AddLine(..., int quantity, ...)` — còn `int` (`D-31` chưa nâng) | `Order.cs:218` |
| Namespace Sales | entity `Order` ở namespace `eCommerce.Orders` (`Sales.Domain`); hợp đồng `IOrderExistenceProbe` ở **`eCommerce.Sales`**, tệp ở **gốc** `Sales.Application.Contracts` | `modules/Sales/eCommerce.Sales.Application.Contracts/IOrderExistenceProbe.cs:1` (docreview #4) |
| `Sales.Application.Contracts.csproj` | tham chiếu **`Sales.Domain`** + `Pricing.Application.Contracts` ⇒ ai tham chiếu Contracts Sales kéo `Sales.Domain` **bắc cầu** | `modules/Sales/eCommerce.Sales.Application.Contracts/eCommerce.Sales.Application.Contracts.csproj` (docreview #3, `D-514` (3)) |
| Hợp đồng Sales cho ShippingHub (`IOrderShippingDirectory`) | **chưa có** — dựng ở `W20-2b` (`D-514`) | SRS §6.1 "Nguồn đơn" |
| Khuôn module (4 project, không `HttpApi` riêng; controller tường minh ở `src/eCommerce.HttpApi`) | `Promotions`/`Loyalty` | theo LOY-001-arch §1.1 (đo N222) |
| DbContext hợp nhất + outbox/inbox | một `eCommerceDbContext`; outbox/inbox đã bật; `Loyalty` `DependsOn` EF module ở `eCommerceEntityFrameworkCoreModule.cs:45-46` | `src/eCommerce.EntityFrameworkCore/eCommerceEntityFrameworkCoreModule.cs:92-93` (outbox), `:45-46` (docreview #10, #15) |
| UoW ngầm của host | `TransactionBehavior.Auto` ⇒ `POST` mở UoW **có transaction** ở bộ lọc MVC, **trước** interceptor app service | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:103` (docreview #10); đo + chốt ở `D-503` Q3 (tiền lệ `LoyaltyController.cs:86-88`, docreview #1) |
| ConventionalControllers | host đăng ký động cho mọi `eCommerce*.Application` đã nạp (C16) | `eCommerceHttpApiHostModule.cs:563-603` (docreview #17) |
| Map `BusinessException` → HTTP | bảng map ở host (khuôn Loyalty) | `eCommerceHttpApiHostModule.cs:520-535` (Loyalty; khối Shipping `0101`–`0113` ở `:537-552`, ✅ `2f-2`) (docreview #17) |
| Khoá phân tán | `KeyPrefix = "ecommerce:"` ⇒ module **không** tự thêm tiền tố | `eCommerceHttpApiHostModule.cs:249` (docreview #10) |
| Idempotency `XC-002` | `IIdempotencyGuard` ở **`Messaging.Domain`**; khoá riêng `ChoKhoaToiDa` 5 s; bản ghi đang xử lý ghi `autoSave: true` **trong UoW ambient** | `modules/Messaging/eCommerce.Messaging.Domain/Idempotency/IdempotencyGuard.cs:27-34`; `modules/Messaging/eCommerce.Messaging.EntityFrameworkCore/EfCoreIdempotencyStore.cs:44` (docreview #1) |
| `IEventCoverageProbe` (skill E3) | **có**, namespace `eCommerce.Messaging.EventCoverage` — ShippingHub **không** dùng (ETO là thông báo, `D-515` (2)) | `modules/Messaging/eCommerce.Messaging.Domain/EventCoverage/IEventCoverageProbe.cs:17` (docreview #18) |
| Khuôn `NULLS NOT DISTINCT` module mới | `Loyalty` dùng annotation chuỗi `"Npgsql:NullsDistinct"` = `false` (tương đương `AreNullsDistinct(false)`, module không tham chiếu Npgsql); `Address` cũ dùng SQL thô | `modules/Loyalty/eCommerce.Loyalty.EntityFrameworkCore/LoyaltyDbContextModelCreatingExtensions.cs:42-48`; `modules/Address/eCommerce.Address.EntityFrameworkCore/AddressDbContextModelCreatingExtensions.cs:15,61` (docreview #11) |
| Đếm index NND toàn schema | test đếm cứng **127** | `test/eCommerce.IntegrationTests/PostgreSqlSchemaTests.cs:244` (docreview #14) |
| Khuôn factory adapter | `ChannelConnectorFactory` dùng `Dictionary<string, Type>` + `IServiceProvider` (không `IEnumerable<…>`); `ShopeeConnector` cờ `EnableLiveCalls`; `IPaymentProvider` ở **Domain** | `modules/ChannelHub/eCommerce.ChannelHub.Application/Connectors/ChannelConnectorFactory.cs:9-12` (docreview #22), `.../ShopeeConnector.cs:80-87`, `modules/PaymentHub/eCommerce.PaymentHub.Domain/Payments/IPaymentProvider.cs:58` (theo SRS) |

### 1.2 WP-20 phải làm (IN)

1. Module `modules/ShippingHub/*` **5** project (`D-515` (3)) + đăng ký solution/host/DbContext (§2).
2. 5 bảng `Shp*` trong **một** migration `Added_ShippingHub_CarriersAndShipments` (expand-only, 8 unique `NULLS NOT DISTINCT`) — §4; cổng G1–G5 (`D-516`) + G6 (`D-517`) trước `migrations add`.
3. `IShipmentAppService` phần `SHP-001` (SRS §6.1) + controller `/api/v1/shipping/**` (SRS §6.2, `D-525`); 8 permission; mã lỗi `0101`–`0113`.
4. Cổng adapter `IShippingCarrierProvider` + factory + **adapter GHN** (đường `EnableLiveCalls = false` mô phỏng; đường thật sau một lớp ánh xạ cô lập, **không** gọi mạng thật — §3.4).
5. Ba pha tạo vận đơn (ADR-02/03, `D-131`), huỷ, ước tính phí + cache (`D-116`), job thử lại `SubmitFailed` + quét `Submitting` mồ côi.
6. **Thay đổi chéo additive**: cửa mã `D-110` ở `Address` (§3.2, `W20-2a`) và hợp đồng đọc đơn `D-108` ở `Sales` (§3.3, `W20-2b`, `D-514`).

### 1.3 Ngoài phạm vi (OUT)

- Webhook/đối soát (`SHP-002`), COD/OTP (`SHP-003`), adapter GHTK (`SHP-004`) — chỉ giữ cổng cho chúng cắm (§2 B6).
- Consumer `ShipmentCreatedEto` ở Sales (`SAL-003`/`SAL-002`) — 0 bên nhận trong WP-20; nợ "đường bắt kịp" có chủ `ba` (`D-515` (2)(iii)).
- Snapshot giao hàng **trên `Order`** (cột Sales, `SAL-002`) — WP-20 chỉ dựng hợp đồng đọc; thiếu snapshot ⇒ `0107` fail-closed (`D-514` (5)).
- F12 (lệnh "xác nhận thủ công kết quả" Q19 (b), duyệt COD vượt ngưỡng Q10) — SRS chưa thiết kế; BA viết lượt sau.
- Gọi GHN thật (sandbox chưa có — `W20-0n`; production **cấm** M5).

---

## 2. Ranh giới module

```
Host (eCommerce.HttpApi.Host) ──▶ ShippingHub.Application (+ một [DependsOn] gộp)
src/eCommerce.HttpApi (ShipmentController /api/v1/shipping/**) ──▶ ShippingHub.Application.Contracts (CHỈ IShipmentAppService)
src/eCommerce.EntityFrameworkCore ──▶ ShippingHub.EntityFrameworkCore (ConfigureShippingHub + 5 DbSet; DependsOn ở eCommerceEntityFrameworkCoreModule)
  ShippingHub.Application ──▶ ShippingHub.Domain, ShippingHub.Application.Contracts
                          ──▶ Address.Application.Contracts   (CHỈ ICarrierAddressCodeDirectory D-110 + IAddressDirectory giỏ + DTO)
                          ──▶ Sales.Application.Contracts     (CHỈ IOrderShippingDirectory + 3 DTO, D-514)
                                 └─(bắc cầu, KHÔNG dùng kiểu)─▶ Sales.Domain, Pricing.Application.Contracts
                          ──▶ Messaging.Domain                (CHỈ namespace eCommerce.Messaging.Idempotency — ngoại lệ có chủ D-515 (1))
                          ──▶ src/eCommerce.Domain.Shared     (hằng permission — allowlist như Promotions/Loyalty)
                          ──▶ shared/eCommerce.Kernel         (Money, metric)
  ShippingHub.Domain      ──▶ ShippingHub.Domain.Shared, ABP Ddd.Domain, shared/eCommerce.Kernel
  ShippingHub.Domain.Shared ──▶ (chỉ ABP core) — enum + ShippingHubErrorCodes + độ dài cột
  ShippingHub.Application.Contracts ──▶ ShippingHub.Domain.Shared, shared/eCommerce.Kernel (INotificationEvent), ABP Ddd.Application.Contracts — KHÔNG Domain của ai
  ShippingHub.EntityFrameworkCore ──▶ ShippingHub.Domain
Address.Application ──▶ Address.Application.Contracts (hiện thực ICarrierAddressCodeDirectory — W20-2a)
Sales.Application   ──▶ Sales.Application.Contracts   (hiện thực IOrderShippingDirectory chỉ đọc — W20-2b)
Sales.Application   ──▶ ShippingHub.Application.Contracts (SAU — consumer ETO của SAL-003; không thuộc WP-20)
```

Không có vòng tham chiếu: `ShippingHub.Application → Sales.Application.Contracts` và (sau) `Sales.Application → ShippingHub.Application.Contracts`; hai project Contracts không tham chiếu nhau.

**Bắc cầu `Sales.Domain` (`D-514` (3), docreview #3):** `Sales.Application.Contracts.csproj` tham chiếu `Sales.Domain` ⇒ assembly `Sales.Domain` có mặt trong `ShippingHub.Application` dù ShippingHub **không** có `ProjectReference` trực tiếp. "Cấm tham chiếu `Sales.Domain`" của `D-108` (2) đọc là **cấm dùng kiểu** + **cấm `ProjectReference` trực tiếp** (cách đọc `D-490` (2) cho Loyalty). Vì bắc cầu, test quét `.csproj` **không đủ** ⇒ B2 kiểm theo **kiểu dùng** (dưới).

**Vì sao 5 project (`D-515` (3)):** enum `ShipmentStatus`, `ShipmentStatusSource`, `ShipmentAttemptResult`, `CarrierFailureKind`, `CarrierAddressModel`, `ShippingRateSource` phải có ở **cả** entity (`Domain`) **và** DTO/ETO (`Application.Contracts`). `Contracts` **không** tham chiếu `ShippingHub.Domain` (lộ `IShippingCarrierProvider`/entity ⇒ mở đường gọi hãng bỏ qua `Shipment`, trái ADR-01/B3) ⇒ enum ở `Domain.Shared`. Lùi: chuyển tệp về `Domain`, Contracts đổi enum sang `int`, xoá project khỏi `eCommerce.slnx` (trước khi có consumer ngoài module ⇒ 1 commit).

**Vì sao `IShippingCarrierProvider` ở `ShippingHub.Domain`:** (1) không module nào ngoài `ShippingHub` được gọi hãng trực tiếp (ADR-01, BR-001); (2) hàm thuần lập khoá cache (BR-024, TC-58) ở `Domain` nhận `CarrierFeeRequest`; (3) khuôn `IPaymentProvider` ở `PaymentHub.Domain`. `SHP-004` cài `GhtkCarrierProvider` trong **cùng** module (`D-128` (1)).

| # | Luật | Cách giữ |
|---|---|---|
| B1 | `ShippingHub` sở hữu 5 bảng `Shp*`, mã `eCommerce:Shipping:01xx`, khoá `shipping:*`. **0** FK sang bảng module khác (`OrderId` là `Guid` thô). FK **trong** module: `ShpShippingServices.CarrierId → ShpCarriers`, `ShpShippingRates.ShippingServiceId → ShpShippingServices`, `ShpShipmentCreateAttempts.ShipmentId → ShpShipments` — `Restrict` | test reflection: `HasOne` trỏ entity ngoài `eCommerce.ShippingHub` = 0 |
| B2 | `ShippingHub` **không** có `ProjectReference` tới `Sales.Domain`/`.Application`/`.EntityFrameworkCore`, `Address.Domain`/`.Application`, `Catalog.*`, Host/`src/eCommerce.HttpApi`/`src/eCommerce.Domain`/`src/eCommerce.Application`; **không dùng kiểu** của assembly `Sales.*`/`Address.*`/`Messaging.*` ngoài danh sách ngoại lệ đích danh: `eCommerce.Messaging.Idempotency` (`D-515` (1)); `Sales.Application.Contracts` ⊆ {`IOrderShippingDirectory`, `OrderShippingSourceDto`, `OrderShippingLineDto`, `OrderDeliverySnapshotDto`} (`D-514` (3)); `Address.Application.Contracts` ⊆ {`ICarrierAddressCodeDirectory`, `IAddressDirectory` + DTO của chúng}; `src/eCommerce.Domain.Shared` (hằng permission); `shared/eCommerce.Kernel`. **0** `using eCommerce.Orders`, **0** `eCommerce.Messaging.EventCoverage`, **0** `MessagingErrorCodes` | test kiến trúc (khuôn `SalesModuleKienTrucTests`, `D-490` (2)(ii)): reflection trên assembly `eCommerce.ShippingHub.*` liệt kê **kiểu** tham chiếu thuộc assembly module khác ⇒ ⊆ danh sách trên; quét `using` `modules/ShippingHub/**`; quét `.csproj` (`ProjectReference` Messaging **chỉ** ở `ShippingHub.Application.csproj`, có chú thích "ngoại lệ B2 có chủ — `D-515`"). Thêm kiểu/namespace ⇒ dòng `D-xx` mới. Khớp `D-110` ⑥ (f) |
| B3 | Module khác vào `ShippingHub` **chỉ** qua ETO (outbox) hoặc `IShipmentAppService` (HTTP/FE). **Không** có cổng in-process cho module khác trong WP-20 | quét `modules/**` ngoài ShippingHub: 0 `using eCommerce.ShippingHub` trừ `.Application.Contracts`; test `.csproj`: `ShippingHub.Application.Contracts` 0 tham chiếu `ShippingHub.Domain`, `Domain.Shared` 0 tham chiếu project trong repo (`D-515` ⑥) |
| B4 | Mọi entity có `DbSet` trên `eCommerceDbContext` (5 `DbSet`) | `DbSetRegistrationTests` |
| B5 | `ShippingHubApplicationModule [DependsOn(ShippingHubDomainModule, ShippingHubApplicationContractsModule, AbpDddApplicationModule, AbpBackgroundWorkersModule, AbpDistributedLockingModule, AbpEventBusModule, AbpCachingModule)]` — **không** `DependsOn` module Application của `Address`/`Sales` (hiện thực do host đăng ký) | khởi động Host thật sau `W20-2c` (skill M5/M6) |
| B6 | Cổng cắm cho `SHP-002`/`SHP-004`: `IShippingCarrierProvider` giữ **đúng** chữ ký SRS §6.1; khả năng thêm là **interface tuỳ chọn riêng** (`IShippingCarrierLookup` — §3.4) | review + TC-53 |
| B7 | Mọi bảng `IMultiTenant` (`TenantId uuid NULL`), đọc/ghi qua filter ABP; **0** `IgnoreQueryFilters()` (job chạy theo từng tenant bằng `ICurrentTenant.Change`) | quét mã |

**Vi phạm ranh giới hiện có: 0. Vi phạm mới: 0.** Ngoại lệ có chủ: **2**, cả hai kiểm bằng test kiểu dùng — Messaging.Idempotency (`D-515` (1)); bắc cầu `Sales.Domain` qua Contracts Sales (`D-514` (3)).

---

## 3. Hợp đồng

### 3.1 `IShipmentAppService` (`ShippingHub.Application.Contracts`, namespace `eCommerce.ShippingHub.Shipments`)

Chữ ký method + DTO + permission **nguyên** SRS §6.1 bảng "phần do `SHP-001` sở hữu" (không chép lại): `EstimateOrderFeeAsync`, `EstimateCartFeeAsync`, `CreateShipmentAsync(Guid orderId, CreateShipmentDto)`, `CancelShipmentAsync(Guid shipmentId, string reason)`, `GetAsync`, `GetListAsync`, `GetCreateAttemptsAsync`, `GetCarriersAsync`/`UpsertCarrierAsync`, `GetRatesAsync`/`ImportRatesAsync`. **Không** có `ChangeCodAmountAsync` (ADR-07).

- **Bên gọi:** FE Web Admin (`W20-3`) qua controller; `SHP-002` thêm method vào **cùng** interface (`D-116`/`D-118`), `SHP-004` **không** thêm (`D-128`).
- Hiện thực **một** `ShipmentAppService` (`partial class` theo tài liệu sở hữu), `[Authorize]` **cấp class** (không policy) + `[Authorize(<hằng>)]` từng method; `[UnitOfWork(isTransactional: false)]` trên `CreateShipmentAsync`, `CancelShipmentAsync` (TC-08).
- **Route (`D-525`, theo `D-13`/`D-14`):** SRS §6.2 (v0.5.15) cố định `/api/v1/shipping/shipments/...` và `/api/v1/shipping/orders/{orderId}/shipments` — API mới cho FE Web Admin đi `/api/v1/**` bằng controller tường minh ở `src/eCommerce.HttpApi` (`D-13`/`D-14`); ConventionalControllers (host tự đăng ký mọi `eCommerce*.Application`, `eCommerceHttpApiHostModule.cs:563-603`) sinh tên khác và không đặt được `[UnitOfWork]` ở tầng MVC. Chọn: `ShipmentAppService` gắn `[RemoteService(IsEnabled = false)]` (**giữ** — không có bề mặt `/api/app/shipment*` song song, một bề mặt duy nhất) + controller tường minh `ShipmentController` ở `src/eCommerce.HttpApi`, `[Authorize]` cấp class, mỗi action uỷ quyền 1:1. Lý do controller tường minh **không đổi**: (1) UoW ở tầng controller (gạch dưới), (2) tên route cố định. Endpoint `SHP-001` sau này (ước tính phí, hãng, bảng giá) và method `SHP-002`/`SHP-003` thêm vào **cùng** controller/tiền tố `api/v1/shipping`; route webhook nhận từ hãng của `SHP-002` ngoài phạm vi `D-525`. Lùi: route — `ShipmentController.cs:21` về `api/app/shipping` + sinh lại snapshot (`D-525` ④); controller — bỏ controller, bật lại remote service.
  - ✅ **As-built `2f-2` (N240):** `src/eCommerce.HttpApi/Controllers/ShipmentController.cs` — `[Route("api/v1/shipping")]` + `[Authorize]` cấp class (`:21-22`; tiền tố đổi từ `api/app/shipping` theo `D-525` (1), `be` sửa cùng lát `2f-2`, kèm `pnpm spec:snapshot` + `pnpm gen:api`), mỗi action `[Authorize(eCommerceConsts.Permissions.Shipping.*)]`; 5 action: `POST orders/{orderId}/shipments` (`:31-37`), `POST shipments/{id}/cancel` (`:40-45`), `GET shipments/{id}`, `GET shipments`, `GET shipments/{id}/create-attempts` (`:48-63`); `[UnitOfWork(isTransactional: false)]` ở `Create` (`:35`) và `Cancel` (`:43`). Body huỷ `CancelShipmentRequest { Reason }` `[Required][StringLength(500)]` (`:67-72`; 500 = `ShipmentAppService.CancelReasonMaxLength`, chép hằng vì HttpApi không tham chiếu Application). `src/eCommerce.HttpApi/eCommerce.HttpApi.csproj:37` thêm `ProjectReference` → `eCommerce.ShippingHub.Application.Contracts` (đúng chiều `app → module` qua Contracts, A1/A2).
- 🚨 **UoW ở controller (`D-503` Q3, `D-515` (1), docreview #1 P1):** bộ lọc MVC của ABP mở UoW ambient **có transaction** cho `POST` **trước** interceptor app service (interceptor chỉ tham gia UoW sẵn có) ⇒ thuộc tính trên app service **không đủ**. Action `Create` và `Cancel` của `ShipmentController` mang **cùng** `[UnitOfWork(isTransactional: false)]`. Không có thuộc tính này: đọc Pha 0 + bản ghi `DangXuLy` của `IIdempotencyGuard` (`autoSave`, `EfCoreIdempotencyStore.cs:44`) nằm trong một transaction mở **suốt** lời gọi GHN (10 s × 3 + backoff) ⇒ vi phạm BR-002/NFR-004, giữ kết nối, và bản ghi chống trùng không commit sớm nên request song song không thấy nhau. **Test kiến trúc** (DoD `W20-2f`, khuôn `D-503` Q3): reflection mọi action của `ShipmentController` ↔ method `ShipmentAppService` nó uỷ quyền — thuộc tính `UnitOfWork` (có/không, `IsTransactional`) **phải trùng**; gỡ ở action ⇒ đỏ. TC-08 (chỉ quét app service) **không** bắt được lỗi này.
- **`ShipmentCreateAttemptDto` (`D-517` (4)):** thêm trường `string? ProviderTrackingCode` (additive, nguồn = cột `ShpShipmentCreateAttempts.ProviderTrackingCode` §4) — trả qua `GetCreateAttemptsAsync` (SRS §6.2 :601) cho khối "Lịch sử gọi hãng" (SRS :913). Bên gọi: FE Web Admin `W20-3` (CSKH thấy mã hãng đã cấp ở attempt `TransientFailure` nhánh S11). `ShipmentDto` **không** đổi.
- Phiên bản: `v1` ghi rõ trên route (`api/v1/shipping`); controller tường minh theo `D-13`/`D-14` (`D-525`); DTO chỉ thêm trường (additive). `schema.d.ts` đổi ⇒ FE `W20-3`.

### 3.2 Thay đổi chéo `Address` — cửa mã `D-110` (additive, chủ `Address`, lát `W20-2a`)

**Rà `D-232`:** `ICarrierAddressResolver` (đường **Guid**) **không** áp cho đường tạo vận đơn/ước tính **theo đơn** — `D-110` (4) cấm SHP cầm Guid đơn vị; snapshot không có Guid (`D-110` (5)). Đường giỏ (`D-108` (3)) đọc `IAddressDirectory.TimTheoIdAsync` ra `DiaChiSnapshotDto` (chỉ có **mã**) ⇒ cũng đi cửa mã. Kết luận: **ShippingHub 0 lời gọi `ICarrierAddressResolver`**. `D-232` áp **gián tiếp**: cửa mã dùng lại **DTO kết quả**, **mapper** và **hàm thuần** của `D-232` ⇒ đối xứng `D-110` ⑥ (d).

**Không** thêm method vào `ICarrierAddressResolver` (test `D-232` chốt "đúng 1 method", `AddressCarrierContractGuardTests.cs:129`). Thêm **interface riêng** đúng tên gợi ý của `D-110` (1):

```csharp
// modules/Address/eCommerce.Address.Application.Contracts/Carrier/CarrierAddressCodeDirectoryContracts.cs (MỚI)
namespace eCommerce.Address.Carrier;

public interface ICarrierAddressCodeDirectory          // nội bộ, KHÔNG IApplicationService ⇒ 0 route
{
    /// Fail-closed: NÉM thay vì null/chọn bừa. Lỗi: Address:0001 (không thấy đơn vị), Address:0002 (mã không hợp lệ —
    /// ChuanHoaMa), Address:0005 (phiên bản sai), 0505, 0501, 0504, 0502, 0510 (cùng TraNguoc của D-89).
    Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(
        ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default);
}

/// Level = số của AdministrativeLevel (D-110 (1)) — Contracts KHÔNG kéo Address.Domain.
public sealed record ResolveCarrierAddressCodeByCodeRequest(
    string CarrierCode, int SchemaVersion, int Level, string Code);
```

- Hiện thực `CarrierAddressCodeDirectory : ICarrierAddressCodeDirectory, ITransientDependency` ở `Address.Application`:
  - **Chuẩn hoá trước khi lọc SQL (docreview #5):** `carrier = request.CarrierCode.Trim().ToUpperInvariant()` (khớp cách lưu `CarrierAddressMapping.cs:158`; `ShpCarriers.ProviderCode` = `ghn` chữ thường); `code` = kết quả `ChuanHoaMa` (cùng hàm `TraTheoMa` dùng). Lọc thô bằng giá trị đã chuẩn hoá; quyết định cuối vẫn qua hàm thuần (`TraNguoc` so `OrdinalIgnoreCase`).
  - **Ngữ cảnh host (`D-110` (6)/`D-472`, docreview #20):** đọc `AdministrativeUnit` **và** ánh xạ trong `using (ICurrentTenant.Change(null))` theo khuôn `AddressDirectory.cs:398-405` — **không** theo khuôn đọc của `CarrierAddressResolver.cs:19` (khuôn đó không đổi ngữ cảnh).
  - (i) đọc `AdministrativeUnit` **lọc theo khoá** `(SchemaVersion, Level, code)` rồi đưa vào `AdministrativeUnitResolver.TraTheoMa` (không nạp cả danh mục — `D-110` (1)(i)); (ii) đọc ánh xạ lọc theo `carrier` + `OurAdministrativeUnitId` của đơn vị vừa tra rồi gọi **đúng** `CarrierAddressMappingResolver.TraNguoc`; (iii) map bằng `CarrierAddressResolver.ChuyenMapping`/`ChuyenDonVi` (`internal static`, cùng assembly) ⇒ **0** logic thứ hai. Trả `CarrierAddressCodeResultDto` của `D-232`.
- `Level` ngoài miền `AdministrativeLevel` ⇒ NÉM `Address:0002` (`MaKhongHopLe` — mã có sẵn, **0** mã mới).
- **Bên gọi duy nhất:** `ShipmentRequestBuilder` (§3.5). Test phía `Address` = `D-110` ⑥ **(a)–(f)** (giao QA; thống nhất với §7) **+** ca gọi bằng `carrierCode = "ghn"` chữ thường với ánh xạ lưu `GHN` ⇒ tra được (đỏ nếu lọc SQL không chuẩn hoá) **+** ca tenant khác host đọc được danh mục. Lùi: xoá 2 tệp, 0 migration.

### 3.3 Thay đổi chéo `Sales` — hợp đồng đọc đơn `D-108` (additive, chủ `Sales`, lát `W20-2b`, `D-514`)

```csharp
// modules/Sales/eCommerce.Sales.Application.Contracts/IOrderShippingDirectory.cs (MỚI; tệp ở GỐC project — khuôn IOrderExistenceProbe.cs)
namespace eCommerce.Sales;                              // KHÔNG eCommerce.Orders (trùng namespace entity Order — D-514 (1))

public interface IOrderShippingDirectory               // nội bộ, KHÔNG IApplicationService ⇒ 0 route
{
    /// null = không có đơn trong tenant hiện tại (gồm đơn xoá mềm — filter mặc định ABP; khác IOrderExistenceProbe).
    Task<OrderShippingSourceDto?> GetAsync(Guid orderId, CancellationToken ct = default);
}

public sealed record OrderShippingSourceDto(
    Guid OrderId, string OrderNumber, string? ChannelCode, string Currency,
    decimal? CodAmount,                                // Order.CodAmount — null ⇒ ShippingHub NÉM 0109
    int? OrderWeightGram,                              // Order.WeightGram — nguồn ưu tiên (Q5)
    IReadOnlyList<OrderShippingLineDto> Lines,
    OrderDeliverySnapshotDto? Delivery);               // null ⇒ ShippingHub NÉM 0107 (D-108 (5))

public sealed record OrderShippingLineDto(string Sku, decimal Quantity, int? UnitWeightGram); // Quantity decimal (D-31) dù OrderLine còn int
public sealed record OrderDeliverySnapshotDto(
    string RecipientName, string RecipientPhone, int SchemaVersion,
    string? TinhCode, string? TenTinh, string? HuyenCode, string? TenHuyen,
    string? XaCode, string? TenXa, string? SoNhaDuong, string DiaChiDayDu);   // bản sao các trường DiaChiSnapshotDto (D-108 (1))
```

- Hiện thực `OrderShippingDirectory : IOrderShippingDirectory, ITransientDependency` ở `Sales.Application`, **chỉ đọc**, không kiểm quyền (quyền ở bên gọi), 0 đổi schema `Ord*`. ✅ Đã dựng (`W20-2b`): `modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs:18-57`.
- **Hôm nay:** `Order` không có snapshot ⇒ `Delivery = null` **luôn** ⇒ mọi đơn thật NÉM `0107` ở Pha 0 (0 `Shipment`, 0 lời gọi hãng); `UnitWeightGram = null` **luôn** (tới `SAL-002`/`CAT-001`) ⇒ đơn không có `Order.WeightGram` NÉM `0110`. Khi `SAL-002` thêm snapshot chỉ **điền** `Delivery` — 0 đổi chữ ký (`D-514` (2)). Chặn **release**, không chặn code (`D-514` (5)).
- **Test** (`D-514` (4)): ShippingHub dùng **fake** directory; phía Sales: đơn tenant khác/không có ⇒ `null`; `Delivery = null`; map đúng `OrderNumber`/`ChannelCode`/`Currency`/`CodAmount`/`WeightGram`.
- **Bên gọi duy nhất:** `ShipmentAppService` (Pha 0) và ước tính phí theo đơn (§5.3). Lùi: xoá `IOrderShippingDirectory.cs` + `OrderShippingDirectory.cs` + test.

### 3.4 Cổng adapter (`ShippingHub.Domain`, namespace `eCommerce.ShippingHub.Carriers`)

- `IShippingCarrierProvider`, `IShippingCarrierProviderFactory`, `CarrierAddress`, `CarrierShipmentItem`, `CarrierFeeRequest`, `CarrierFeeResult`, `CarrierCreateShipmentRequest`, `CarrierCreateShipmentResult`, `CarrierCancelRequest`, `CarrierCancelResult` — **nguyên văn** SRS §6.1 (`D-129` bất biến ở factory/ctor của record: dựng sai ⇒ NÉM lỗi lập trình). `CarrierFailureKind` ở `Domain.Shared` (dùng ở ETO).
- **Bên gọi:** chỉ `ShippingHub.Application` (app service, job). Bên cài: `GhnCarrierProvider` (WP-20), `GhtkCarrierProvider` (`SHP-004`), `ScriptedCarrierProvider` (chỉ project test).
- **Tuỳ chọn** (thêm, không sửa lõi): `IShippingCarrierLookup { string ProviderCode; Task<CarrierLookupResult> LookupByClientOrderCodeAsync(string clientOrderCode, CancellationToken ct = default); }` — "khả năng tra là cờ adapter" (SRS §7.3, `D-114` Q3). GHN **chưa** cài (API tra **chưa xác minh**, R3-2) ⇒ `TryGetLookup(providerCode)` trả `null` ⇒ đường "không tra được" (§5.4).
- **`CarrierLookupResult`** (✅ as-built `W20-2e`, `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierLookupResult.cs:10-66`; SRS §6.1 S20 — SRS-delta S20): `sealed record` **không** dạng positional — 8 thuộc tính chỉ đọc `bool Success`, `bool Found`, `string? ProviderTrackingCode`, `decimal? ActualShippingFee`, `string? CurrencyCode`, `string? FailureCode`, `CarrierFailureKind FailureKind`, `string? FailureMessage` (đã che); constructor 8 tham số cùng thứ tự (`:21-57`) + 3 factory `NotFound()` (`Success = true, Found = false` = hãng xác nhận **không** có vận đơn mang mã này), `Existing(providerTrackingCode, actualShippingFee, currencyCode)`, `Failure(kind, failureCode, failureMessage)` (`:59-65`). Bất biến ở constructor (khuôn `D-129`, dựng sai ⇒ `ArgumentException`/`ArgumentOutOfRangeException`, `:31-47`): `FailureKind` là giá trị đã định nghĩa (`ShippingHubGuard.DefinedEnum`); `Success` ⇒ `FailureKind = None` ∧ `FailureCode = null` ∧ phí (nếu có) `>= 0`; `Found` ⇒ `Success` ∧ mã khác rỗng; `!Success` ⇒ `!Found` ∧ `FailureKind ≠ None` ∧ `FailureCode` khác rỗng. **Không** kiểm `CurrencyCode` `^[A-Z]{3}$`, độ dài mã ≤ 64, hay phí bắt buộc khi `Found`.
  - 🔒 **Ràng buộc Q24 (`D-519` (2), SRS §15.1 Q24 `Deferred`):** **không** thêm ba kiểm trên vào constructor. Khi adapter đầu tiên cài `IShippingCarrierLookup` **hoặc** BA thiết kế A2 tự động, bên dùng đầu tiên (job §5.4 / lệnh A2) **phải** phân loại `Found = true` bằng **một hàm thuần ở một chỗ** (`ShippingHub.Domain`, khuôn S11/`D-517` của `ShipmentFailureMapper` §3.5): mã rỗng/khoảng trắng/> 64 ký tự ⇒ "không mã" (**cấm** cắt); thiếu `ActualShippingFee`, phí âm, `CurrencyCode` không khớp `^[A-Z]{3}$` ⇒ **fail-closed** `0103` + log `Error` — không gán `Created`, không ghi phí, không `Generation + 1`. Không phát hành đường tra khi chưa có hàm này + ca test (`D-519` ⑤, xem lại trước **release**). Hôm nay **0** bên gọi thật (chỉ test) — hợp đồng giữ vì SRS §6.1 đã khai và factory `TryGetLookup` trả kiểu này.
- **Factory** (✅ as-built `W20-2e`; khuôn `ChannelConnectorFactory.cs:9-12`): `ShippingCarrierProviderFactory : IShippingCarrierProviderFactory` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/ShippingCarrierProviderFactory.cs:14-59`) dựng bảng `Dictionary<string, Type>` (`StringComparer.OrdinalIgnoreCase`, `:17`) từ `IEnumerable<ShippingCarrierProviderRegistration>` — mỗi dòng `sealed record ShippingCarrierProviderRegistration(string ProviderCode, Type ProviderType)` (`:7`) đăng ký **singleton** lúc cấu hình module (`ShippingHubApplicationModule.cs:40`); mã rỗng, kiểu không cài `IShippingCarrierProvider`, hoặc trùng `ProviderCode` (kể cả khác hoa thường) ⇒ NÉM `InvalidOperationException` lúc dựng (`:26-31`). `Get` mã lạ ⇒ NÉM `BusinessException(0101)` (`:41-45`); provider resolve qua `IServiceProvider` mà khai `ProviderCode` khác mã đăng ký ⇒ NÉM `InvalidOperationException` (`:47-52`). `TryGetLookup(providerCode)` = `IsSupported ? Get(...) as IShippingCarrierLookup : null` (`:57-58`) — thêm vào factory, **không** đổi `IShippingCarrierProvider` (SRS-delta S6). Factory đăng ký **scoped** (`ShippingHubApplicationModule.cs:43-44`; khác `ChannelConnectorFactory` singleton) vì provider dùng `ISettingProvider` ⇒ resolve trong scope của lời gọi. Thêm hãng (`SHP-004`) = một class + một dòng `AddTransient` + một dòng registration (`ShippingHubApplicationModule.cs:38-40`) + một dòng `AddHttpClient` ở Host nếu cần client riêng.
- **`GhnCarrierProvider`** (✅ as-built `W20-2e`, `modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:21`; **không** cài `IShippingCarrierLookup`):
  - **Khung gọi (SRS-delta S19):** nhận **typed `HttpClient`** qua constructor (`:45-50`) — Host đăng ký `AddHttpClient<GhnCarrierProvider>("ghn")` (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:299`; hằng `HttpClientName = "ghn"`, `GhnCarrierProvider.cs:29`). Project module **không** có gói `Microsoft.Extensions.Http` ⇒ **không** dùng `IHttpClientFactory`, **0** gói NuGet mới (khuôn `VnPayPaymentProvider`/`ProvincesOpenApiSource`); module chỉ `AddTransient<GhnCarrierProvider>()` (`ShippingHubApplicationModule.cs:39`) — thứ tự hai đăng ký này **chưa đo** bằng khởi động Host (nợ `2f` (ii), §7). Host **không** đặt `HttpClient.Timeout` (`eCommerceHttpApiHostModule.cs:298`); timeout **từng lời gọi** do adapter áp bằng `CancellationTokenSource.CancelAfter` từ Setting `ShippingHub.CallTimeoutSeconds` (`:197`, `:223-224`; thiếu/không phải số/`< 1` ⇒ mặc định `10`, `:348-352`). 🔶 Setting `> 100` s vẫn bị chặn ở 100 s mặc định của `HttpClient` (SRS §7.3, chưa có ca test). Header `Token`/`ShopId` là giả định R3-2 (`GhnPayloadMapper.cs:22-23`). Chú thích `ShippingHubApplicationModule.cs:42` còn nhắc "`IHttpClientFactory`" — lệch chữ, sửa khi chạm tệp ở `2f` (0 ảnh hưởng hành vi).
  - **Retry (BR-013):** vòng tay trong `CallAsync` (`:195-219`), **không** Polly. **Chỉ** `Transient`; `MaxRetries` (Setting, mặc định `3`, `< 0` ⇒ mặc định) = số lần **thử LẠI** ⇒ tối đa `MaxRetries + 1` lời gọi cùng payload; chờ 1 s → 5 s → 25 s (lần thứ 4 trở đi giữ 25 s) qua `TimeProvider` (`:37`, `:212-217`; `TimeProvider.System` đăng ký `TryAddSingleton` ở `ShippingHubApplicationModule.cs:36`). `Business`/`Configuration` không bao giờ thử lại.
  - **Cấu hình:** thiếu cả khối `Providers:ghn` ⇒ `Configuration` + `0101` ở **mọi** chế độ, 0 lời gọi (`:70-72`, `:111-113`, `:166-168`). **Mô phỏng** (`EnableLiveCalls = false`, mặc định của kiểu — `ShippingHubOptions.cs:42`) **không** cần credential/path, 0 lời gọi HTTP: phí `0` + `"VND"`, tạo trả `ProviderTrackingCode = "poc-" + ClientOrderCode`, huỷ thành công (`:73-77`, `:114-128`, `:169-173`) — luồng lock/UoW/outbox chạy đủ (A3). Đường thật mới kiểm đủ `BaseUrl` (URI tuyệt đối `http`/`https`), `ApiToken`, `ShopId`, path của thao tác, riêng tạo thêm `FromAddress` (`Name`/`Phone`/`AddressLine`) + `FromAddress.SchemaVersion > 0` (§3.8) ⇒ thiếu ⇒ `Configuration` + `0101`, thông điệp chỉ nêu **tên** khoá (`:321-342`). `ClientOrderCode.Length > 50` ⇒ NÉM **trước** mọi nhánh, kể cả mô phỏng (`D-109` (1), `:104-109`).
  - **Ánh xạ HTTP → kết quả (SRS-delta S21; hàm `Classify` `:257-286`, bảng đủ ở SRS §7.3):** 2xx + phong bì JSON đọc được, `code` vắng hoặc `= 200` ⇒ thành công; 2xx + `code ≠ 200` ⇒ xét như HTTP = `code`; **`401`/`403` ⇒ `Configuration` + `0101`** (`:275-280`); **`408`/`429`/`≥ 500`/`< 400` không phải 2xx thành công, quá `CallTimeoutSeconds`, `HttpRequestException`, 2xx mà thân rỗng/không phải JSON object ⇒ `Transient` + `0113`** (`D-512`; `:243-250`, `:264-265`, `:272-273`); tính phí đọc được mà `data.total` thiếu/âm ⇒ `Transient` + `0113`, không thử lại (`:87-92`, `D-129` không "phí một nửa"); **`4xx` còn lại ⇒ `Business` + `0103`** ở tính phí, tạo **và huỷ** (`:282-285`; nghĩa "hãng từ chối **yêu cầu**" — `D-519` (1), SRS-delta S22). Tạo: `Business` mà phong bì báo trùng `client_order_code` ⇒ `AlreadyExisted = true`, không mã (`:141`, 🔴 giả định R3-2). Lỗi **không** kèm mã vận đơn (`D-518`, `:138-143`); "thành công" thiếu mã/phí để `ShipmentFailureMapper` phân loại (S11), adapter không bịa (`:145-157`). Người gọi huỷ `CancellationToken` ⇒ NÉM `OperationCanceledException` (`:239-242`).
  - **Cờ `ShippingHubProviderOptions.Enabled`** (`ShippingHubOptions.cs:23`): adapter **không** đọc; tầng app (`W20-2f`) dùng **cùng** `ShpCarriers.IsEnabled` để chặn hãng tắt ở Pha 0 (§5.1).
  - **Mọi** tên trường payload/header GHN nằm trong **một** lớp `GhnPayloadMapper` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnPayloadMapper.cs:19`), path ở cấu hình (`FeePath`, `CreatePath`, `CancelPath`), đánh dấu **"giả định cần kiểm (R3-2)"**; test dựng `new HttpClient(handlerGiả)` + fixture JSON tự viết — **0** lời gọi mạng thật, **0** URL thật trong repo (BR-011/BR-015).
- **Che dữ liệu (BR-012):** mọi `FailureMessage` của adapter qua `CarrierFailureMessageMasker.Apply(message, knownSecrets)` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierFailureMessageMasker.cs:24-42`; gọi ở `GhnCarrierProvider.cs:293-294` với `ApiToken`) — sao **khuôn** (không sao mã) `PaymentTransaction.MaskSensitiveData` vì ShippingHub không tham chiếu PaymentHub; ba lớp (giá trị bí mật đã biết, trường JSON nhạy cảm/PII, chuỗi số ≥ 9 chữ số giữ 4 số cuối), cắt ở `ShippingHubConsts.FailureMessageMaxLength` = 2000; hàm thuần, không ném.

### 3.5 Hàm/dịch vụ nội bộ `ShippingHub` (không phải hợp đồng liên module)

| Ký hiệu | Project | Vai trò |
|---|---|---|
| `ShipmentCodes.TaoClientOrderCode(Guid orderId, int generation)` | Domain | `D-109` (1), hàm thuần |
| `ShipmentAttempts` (static) | Domain, tệp `Shipments/ShipmentAttempts.cs` | **chỗ DUY NHẤT** của `D-511` — §5.5 |
| `ShipmentFailureMapper.Map(CarrierCreateShipmentResult)` → `ShipmentCreateOutcome(ShipmentAttemptResult Result, string? FailureCode, CarrierFailureKind EtoKind, string? ProviderTrackingCode, decimal? Fee, string? FeeCurrency)` | Domain | `D-130` + §3.2 #3: **một** hàm **toàn phần** (mọi dạng `CarrierCreateShipmentResult` ⇒ một kết cục hợp lệ, **không NÉM**) cho attempt, ETO và lỗi ném sau commit. **Kiểm đủ trường ở đây, trước khi ghi Pha 3** (`D-515` (2)(ii), docreview #2 P1): `Success` mà thiếu `ProviderTrackingCode` **hoặc** thiếu `ActualShippingFee` **hoặc** `CurrencyCode` không khớp `^[A-Z]{3}$` ⇒ `TransientFailure` + `0103` + `EtoKind = Transient` (cùng nhánh "thành công không mã" của SRS §3.2 #3) ⇒ Pha 3 ghi `SubmitFailed`, commit, **rồi** NÉM `0103` (`D-130`). Phí âm ⇒ cùng nhánh. Chỉ `Success` đủ trường **hoặc** `AlreadyExisted` đủ trường (dưới) ⇒ `Created`. **Nhánh `AlreadyExisted = true`** (docreview arch #25, SRS-delta S17) — xét **trước** `Success`/`FailureKind` để hàm vẫn toàn phần với mọi tổ hợp adapter trả: (a) mã hợp lệ (theo luật "không mã" dưới) **và** `ActualShippingFee` có, `>= 0` **và** `CurrencyCode` khớp `^[A-Z]{3}$` ⇒ `Result = DuplicateIgnored`, Pha 3 ⇒ `Shipment` `Created` (có phí ⇒ thoả `CK_ShpShipments_PhiKhiCoTrangThaiHang`), `Outcome.ProviderTrackingCode` = mã, `Fee`/`FeeCurrency` = giá trị hãng trả, ETO như `Created` thường (`ShipmentCreatedEto`); (b) thiếu/không hợp lệ mã **hoặc** thiếu/âm phí **hoặc** tiền tệ sai ⇒ **cùng nhánh S11**: `TransientFailure` + `0103` + `EtoKind = Transient`, Pha 3 ⇒ `SubmitFailed`, mã (nếu hợp lệ) **chỉ** vào attempt — **không bao giờ** `Created` khi thiếu phí (GHN không có API tra để bù phí — R3-2; gán `Created` thiếu phí ⇒ CHECK đỏ ⇒ UoW #3 rollback ⇒ kẹt `Submitting`). Metric `shipping_shipment_duplicate_ignored_total` tăng ở **cả** (a) và (b) (đếm số lần hãng báo trùng — SRS §13). **Mã hãng (`D-517` (1)):** `Outcome.ProviderTrackingCode` **giữ** mã hãng trả ở **mọi** nhánh có mã (`Created`, `DuplicateIgnored` nhánh (a) **và** nhánh S11 `TransientFailure` + `0103` "có mã, thiếu/sai phí hoặc tiền tệ" — gồm `AlreadyExisted` nhánh (b)); mã `null`/rỗng/chỉ khoảng trắng **hoặc** dài > 64 ký tự (vượt `varchar(64)`) ⇒ coi là "**không mã**": cùng nhánh `0103`, `Outcome.ProviderTrackingCode = null` (không lưu), log `Error` **chỉ ghi độ dài** — **CẤM** cắt mã — để Pha 3 không lỗi DB và kẹt `Submitting` (`D-131`). **`Business`/`Configuration` kèm mã hợp lệ (mâu thuẫn, S18)** ⇒ `TransientFailure` + `0103` + `EtoKind = Transient`, giữ mã, KHÔNG mở `Generation + 1` (bảo vệ `D-109` (4)); `Rejected` không bao giờ mang mã; `Transient` có mã hợp lệ ⇒ giữ mã. Mã lỗi hợp lệ = tập `const string` của `ShippingHubErrorCodes` (reflection, Ordinal); ngoài tập (kể cả `eCommerce:Shipping:0999`) ⇒ `0103` (D-518). |
| `FeeEstimateCacheKey.Build(Guid? tenantId, string providerCode, CarrierFeeRequest)` | Domain | BR-024, tiền tố độ dài + SHA-256, `"shipping:fee-estimate:v1:"` |
| `ShippingMoney.ToVndMinorUnits(decimal)` → `long` | Domain | Q17: phần lẻ ⇒ NÉM `0111` (không làm tròn) — gọi ở **Pha 0** (§5.1) |
| `ShipmentWeight.Tinh(int? orderWeight, lines)` → `int` | Domain | Q5/Q5b: `Order.WeightGram` trước, `Σ` `decimal` → `decimal.Ceiling` một lần → kiểm tràn `0112`, thiếu ⇒ `0110` — gọi ở **Pha 0**. Biên: `orderWeight` null/0 ⇒ Σ; âm ⇒ `0110`; SKU 0 g hợp lệ nếu tổng > 0; mọi SKU 0 g/tổng ≤ 0 ⇒ `0110`; SKU âm ⇒ `0110` (D-518) |
| `ShippingHubLockKeys.ShipmentCreate/SubmitRetry/RateSync/ProviderConfig` | Domain | SRS §8.2, **không** tiền tố `ecommerce:` |
| `CarrierFailureMessageMasker.Apply(string? message, params string?[] knownSecrets)` → `string?` | Domain, `Carriers/CarrierFailureMessageMasker.cs:11-43` | ✅ `2e` — hàm che `FailureMessage` (BR-012, §3.4); trần 2000 ký tự; mọi adapter (GHN, sau này GHTK) dùng chung |
| `ShippingHubSettingNames` (+ lớp lồng `Defaults`) | Domain.Shared, `ShippingHubSettingNames.cs:9-32` | ✅ `2e` — **một** chỗ gõ tên 8 khoá Setting `ShippingHub.*` + mặc định (§3.7); 0 `ShipmentCreateLockTtlSeconds` |
| `ShippingHubSettingDefinitionProvider` | Domain, `ShippingHubSettingDefinitionProvider.cs:11-36` | ✅ `2e` — khai 8 Setting, phạm vi Default/Configuration/Global/Tenant (không User); ABP tự đăng ký theo quy ước, bảng `AbpSettings` có sẵn ⇒ 0 migration |
| `ShippingCarrierProviderFactory` + `ShippingCarrierProviderRegistration` | Application, `Carriers/ShippingCarrierProviderFactory.cs:7`, `:14-59` | ✅ `2e` — hiện thực `IShippingCarrierProviderFactory` (§3.4); scoped; registration singleton |
| `ShippingHubOptions` / `ShippingHubProviderOptions` / `ShippingHubFromAddressOptions` | Application, `ShippingHubOptions.cs:10-65` | ✅ `2e` — bind `"ShippingHub"` ở Host (`eCommerceHttpApiHostModule.cs:295`); **chỉ** cấu hình hãng (§3.7); `Providers` so `OrdinalIgnoreCase`; `GetProvider(code)` trả `null` khi chưa khai |
| `GhnPayloadMapper` + `GhnEnvelope` | Application, `Carriers/Ghn/GhnPayloadMapper.cs:8`, `:19` | ✅ `2e` — nơi duy nhất chứa tên trường/header GHN (giả định R3-2, §3.4) |
| `ShipmentRequestBuilder.BuildAsync(Shipment, ShippingHubProviderOptions, CarrierAddressModel, IReadOnlyList<OrderShippingLineDto> lines, string? note, string correlationId, ct)` | Application, `Shipments/ShipmentRequestBuilder.cs:56-63` (✅ as-built `2f-1`, `D-521` (1)) | `D-131`: **một** hàm dựng `CarrierCreateShipmentRequest` từ **dữ liệu đã lưu trên `Shipment`** (snapshot giao, `CodAmount`, `TotalWeightGrams`) + `FromAddress` cấu hình. `TotalWeightGrams`, COD (`CodAmount`/`CodCurrency`), `ToAddress` **chỉ** lấy từ `Shipment` — **cấm** tính lại từ `lines`; `lines` (đọc lại qua `IOrderShippingDirectory`) **chỉ** dựng `Items`; tham số `CarrierAddressModel` = `ShpCarriers.AddressModel` (nguồn chọn số cấp mã); job truyền `note = null` (HTTP A5 gặp `Draft` dùng `note` của request hiện tại). Cửa mã cho `ToAddress` **và** `FromAddress` (§3.8); bọc **mọi** `BusinessException` của cửa mã thành `0102` + `InnerErrorCode` (gồm `Address:0002`, `0505`, `0510`); dùng chung HTTP, A5 gặp `Draft`, job. Gọi lại `ToVndMinorUnits` trên `Shipment.CodAmount` (tất định — đã qua Pha 0 nên không thể `0111` với dòng do Pha 0 tạo) |
| `CarrierAddressModels.TuongThich(cauHinh, hangHoTro)` / `EnsureTuongThich(providerCode, cauHinh, hangHoTro)` | Domain, `Carriers/CarrierAddressModels.cs:11-25` (✅ `2f-1`, `D-521` (6)) | hàm thuần: tương thích ⇔ `ShpCarriers.AddressModel` (DB) = `AddressModel` hãng hỗ trợ (options) **hoặc** hãng = `Both`; `Ensure…` lệch ⇒ NÉM `0101` + `WithData` `provider`/`addressModel`/`supportedAddressModel` — gọi ở Pha 0 (§5.1) và ước tính phí (§5.3, dùng `TuongThich`, không NÉM) |
| `ShipmentDtoMapper.ToDto(Shipment)` | Application, `Shipments/ShipmentDtoMapper.cs:9` (✅ `2f-1`) | **một** hàm gán `CanCancel = Shipment.CoTheHuy()` (`:35`, `D-520`); cấm viết lại biểu thức ở nơi khác; không lộ `LastProviderEventAtUtc`/`PendingConfirmStatus`, không mang snapshot giao (PII) |
| `ShipmentEtoFactory` | Application | dựng ETO **từ entity đã cập nhật** trong UoW Pha 3/huỷ; mọi trường đã được `ShipmentFailureMapper` + máy trạng thái `Shipment` bảo đảm ⇒ **không có** nhánh NÉM nghiệp vụ; chỉ còn assert lỗi lập trình không thể chạm (unit test chứng minh: mọi kết cục của mapper ⇒ factory dựng được) |

### 3.6 Sự kiện (ETO, `ShippingHub.Application.Contracts`, namespace `eCommerce.ShippingHub.Events`)

`ShipmentCreatedEto`, `ShipmentCreationFailedEto`, `ShipmentCancelledEto` — trường **nguyên** SRS §7.1; tiền là `decimal` + mã tiền tệ; payload ≤ 100 KB, không dòng hàng/payload hãng.

- **Phân loại (`D-515` (2)) — THÔNG BÁO:** cả ba gắn `eCommerce.Kernel.Events.INotificationEvent` (Contracts tham chiếu `shared/eCommerce.Kernel`); **không** gọi `IEventCoverageProbe` ⇒ ShippingHub 0 dùng `eCommerce.Messaging.EventCoverage`. Căn cứ `coding-conventions.md` §6.2: mọi trường ETO đã ở `ShpShipments` + `ShpShipmentCreateAttempts` **cùng transaction**.
- **Điều kiện giữ phân loại** (`D-515` (2)(i)): test reflection — 3 ETO có marker **và** mỗi thuộc tính ETO có **cột nguồn** ở một trong hai bảng trên (bảng ánh xạ `thuộc tính → bảng.cột` viết tường minh trong test); thêm thuộc tính không có cột ⇒ đỏ ⇒ xin DEC phân loại lại.
- **Ngoại lệ có tên DUY NHẤT** của điều kiện cột nguồn (`D-522` (3)(iii)): `ShipmentCreationFailedEto.FailureKind` — giá trị từ `ShipmentFailureMapper` (suy từ `ShpShipmentCreateAttempts.Result` + `FailureCode`; phân biệt `Business`/`Configuration` của dòng `Rejected` qua `FailureCode` đã lưu — `D-130` (3)(4)). Thêm ngoại lệ thứ hai ⇒ dòng `D-xx` mới.
- **`ShipmentCancelledEto`** (`D-522` (3)): **không** có `Reason` (`reason` của `CancelShipmentAsync` chỉ gửi hãng qua `CarrierCancelRequest`, không lưu cột, không log nội dung); `CancelledAtUtc` = `cancelAttempt.OccurredAtUtc` của dòng attempt huỷ (cùng giá trị ghi DB) — factory `ShipmentEtoFactory.Cancelled(Shipment, ShipmentCreateAttempt cancelAttempt, string? correlationId)` (`ShipmentEtoFactory.cs:72`, `:87`). Huỷ `Draft` ⇒ **0 ETO**, 0 attempt (`D-522` (5)).
- **`AggregateVersion`** = `"{SubmitAttemptCount}:{(int)Status}"` (`ShipmentEtoFactory.cs:13`; hai thành phần đều là cột `ShpShipments`) — **định danh phiên bản để truy vết, KHÔNG đơn điệu**; consumer **không** so thứ tự / bỏ bản cũ theo trường này (BR-XC-002-015), cần trạng thái mới nhất ⇒ đọc lại qua cổng đọc ShippingHub (`D-522` (2)).
- **Cơ chế:** `IDistributedEventBus.PublishAsync(..., useOutbox: true)` **trong** UoW Pha 3 (tạo/thất bại) hoặc UoW huỷ ⇒ cùng transaction với đổi trạng thái (BR-XC-002-001).
- **Không NÉM trước khi commit Pha 3 sau `Submitting` (`D-131`, `D-515` (2)(ii); trừ `0105` khi dòng đã rời `Submitting` — §5.1 bước 7):** kiểm đủ trường nằm ở `ShipmentFailureMapper` (§3.5) **trước** khi ghi Pha 3; `ShipmentEtoFactory` không có nhánh NÉM nghiệp vụ. Ca "hãng báo thành công nhưng thiếu phí/tiền tệ" — và ca "hãng báo đã tồn tại" (`AlreadyExisted = true`) thiếu mã/phí/tiền tệ — ⇒ `SubmitFailed` + `0103` + `ShipmentCreationFailedEto(FailureKind = Transient)` (SRS-delta S1, S11, S17).
- **`FailureKind` của `ShipmentCreationFailedEto`:** lấy từ `ShipmentFailureMapper` — ca "thành công không mã/không phí" mang **`Transient`**, **không** `None` của adapter.
- **`ShipmentCreationFailedEto` không đổi ở WP-20 (`D-517` (4)):** **không** thêm trường `ProviderTrackingCode` dù attempt S11 đã lưu mã ⇒ bảng ánh xạ `thuộc tính → bảng.cột` của test phân loại (`D-515` (2)(i)) không đổi. Mã hãng ở ca S11 chỉ đọc qua `ShipmentCreateAttemptDto` (§3.1).
- **`ShpShipments.ProviderTrackingCode` chỉ gán ở cạnh `Submitting → Created`** (`D-517` (3), SRS §3.2 #3, §5.2 :369 "`null` cho tới khi tạo thành công") ⇒ "có mã ⇔ đã `Created`" giữ nguyên cho `ShipmentCreatedEto`, FE và `SHP-002` (`shp-002` :178). Webhook GHN mang mã của attempt S11 ⇒ đường có sẵn `Unmatched` + `0204` + cảnh báo (`shp-002` A4) = tín hiệu "hãng có vận đơn ta chưa ghi nhận" — có chủ ý, không sửa `shp-002`.
- Consumer tương lai **phải** mở `IUnitOfWorkManager.Begin(requiresNew: true, isTransactional: true)` + `IIdempotencyGuard` khoá SRS §7.1 (E2), coi ETO là **gợi ý** và có **đường bắt kịp** (đọc lại trạng thái qua cổng đọc ShippingHub dựng ở WP có consumer) — nợ có chủ `ba` (`D-515` (2)(iii)).

### 3.7 Mã lỗi, permission, setting, option

- `ShippingHubErrorCodes` (`Domain.Shared`): `0101`–`0113` đúng SRS §6.3 (tên tạm giữ; `0113` `HangKhongPhanHoi` `502` — `D-512`). Test reflection: mọi hằng ∈ `0101`–`0199`, 0 giá trị trùng, assembly 0 tham chiếu mã `04xx` (`D-512` ⑥). Map HTTP: mục `eCommerce:Shipping:*` trong bảng map `BusinessException` → status ở host, khuôn Loyalty (`eCommerceHttpApiHostModule.cs:520-535`). ✅ **As-built `2f-2`** (`eCommerceHttpApiHostModule.cs:537-552`, 13 mã): `400` cho `0101`, `0102`, `0103`, `0106`, `0107`, `0109`, `0110`, `0111`, `0112`; `409` cho `0104`, `0105`, `0108`; `502` cho `0113`. **`0103` (`D-519` (1), S22; `D-524`):** nghĩa = "hãng từ chối **yêu cầu**" (tính phí / tạo / huỷ) — giá trị, tên hằng `CarrierRejected`, HTTP `400` không đổi, 0 mã mới. Server **không** dựng `LocalizationResource`: chỉ NÉM mã + `WithData("provider")`/`WithData("reason")` (khuôn toàn repo); chuỗi SRS §6.3 `Hãng vận chuyển từ chối yêu cầu: {reason}.` là văn bản gốc `vi` cho khoá i18n của FE màn vận đơn, nội suy từ `error.data.reason` (`D-524` ①, TC-70).
- Permission: 8 hằng `eCommerce.Shipping.*` (SRS §9) trong `eCommerceConsts.Permissions.Shipping` (`src/eCommerce.Domain.Shared/eCommerceConsts.cs`, khuôn `Permissions.Loyalty`) + `AddPermission`/`AddChild` trong `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`; thêm vào ma trận `200/401/403`.
- **ABP Setting** (ngưỡng vận hành — Q6/Q9, `D-114` P8): `ShippingHub.SubmitRetryPeriodSeconds` 300, `MaxSubmitAttempts` 5, `StuckSubmittingMinutes` 15, `RateSyncPeriodSeconds` 86400 (⬜ **đã khai, chưa có job đọc** — job đồng bộ bảng giá (ADR-08/§8.1/§8.2) hoãn; đổi giá trị **không** có tác dụng — `D-535`), `CallTimeoutSeconds` 10, `MaxRetries` 3, `LockWaitSeconds` 10, `FeeEstimateCacheTtlSeconds` 300 — khai ở `ShippingHubSettingDefinitionProvider` (`Domain`); tên khoá + mặc định ở `ShippingHubSettingNames` (`Domain.Shared`) (✅ as-built `W20-2e`, §3.5). Adapter GHN đọc `CallTimeoutSeconds`/`MaxRetries` qua `ISettingProvider`; giá trị hỏng/dưới ngưỡng ⇒ mặc định (§3.4).
- **`ShipmentCreateLockTtlSeconds` — chưa có cơ chế (docreview #19):** `IAbpDistributedLock.TryAcquireAsync(name, timeout)` chỉ nhận **thời gian chờ**, không TTL giữ khoá (chưa đo trên ABP 10.7). WP-20 **không** khai setting này; khoá giải phóng bằng `await using` khi xong. **Đã đo ở `2f-1` (`D-523` (10)):** không TTL cấu hình — khoá là lease `RedisDistributedSynchronizationProvider` (Medallion, `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs` ~:274-286, không đặt `Expiry` ⇒ mặc định thư viện 30 s, **chưa đo** bằng `redis-cli`), tự gia hạn khi còn giữ, nhả khi dispose; mất lease ⇒ metric `lock_ttl_exceeded_total` (qua `HandleLostToken`) ⇒ giữ như trên; **0** Setting `ShipmentCreateLockTtlSeconds`.
- **Options** (`ShippingHubOptions`, `ShippingHub.Application`, bind `"ShippingHub"` ở host — `eCommerceHttpApiHostModule.cs:295`): **chỉ** cấu hình hãng (`Providers:{code}:Enabled/BaseUrl/ApiToken/ShopId/AddressModel/FromAddress/DefaultServiceId/EnableLiveCalls/FeePath/CreatePath/CancelPath`). Ngưỡng **chỉ** đọc từ Setting (docreview SRS #44). `appsettings.json` chỉ có khoá rỗng; token từ secret ngoài (BR-015).

### 3.8 Biểu diễn `FromAddress` (docreview #9)

**Chốt: mã đơn vị hành chính của TA + `SchemaVersion`, đi cửa mã `D-110`** — đúng SRS §4.2 bước 4b / BR-027 / `D-131` ("cửa mã `D-110` cho `ToAddress`/`FromAddress`"), một đường dịch mã duy nhất cho cả hai đầu.

- Khoá options: `Providers:{code}:FromAddress:{Name, Phone, AddressLine, SchemaVersion, ProvinceCode, DistrictCode, WardCode}` — **thêm `SchemaVersion`** (SRS §6.4 hiện chỉ có 3 mã) và đổi chú thích "dữ liệu đồng bộ theo hãng" thành "mã đơn vị của ta theo `SchemaVersion`; dịch sang mã hãng qua cửa mã" (SRS-delta S12).
- `ShipmentRequestBuilder` gọi `ICarrierAddressCodeDirectory` cho từng cấp mã mà `AddressModel` của hãng cần (như `ToAddress`).
- Thiếu `SchemaVersion` hoặc thiếu mã cấp mà `AddressModel` cần ⇒ `Configuration` + `0101` ở Pha 0 (fail-closed, cùng nhánh "thiếu `FromAddress`"). Mã có nhưng tra không ra/`SchemaVersion` lệch danh mục ⇒ `0102` (cửa mã NÉM, builder bọc). **Không** có đường "mã hãng nhập thẳng" (loại: hai nguồn mã, bỏ qua kiểm `DaXacMinh` của `D-89`).

---

## 4. Schema & migration

**Một chủ migration** = `be` ở lát `W20-2c`; một migration EF sinh `Added_ShippingHub_CarriersAndShipments` trong `src/eCommerce.EntityFrameworkCore/Migrations/` (snapshot hợp nhất). Cột/kiểu/CHECK **nguyên** SRS §5.2 + `shp-002` §5.2 (không chép lại); bảng dưới chỉ ghi phần arch chốt thêm. **Cổng G1–G5 (`D-516`) + G6 (`D-517`) đóng trước `migrations add`** (§4.1).

| Bảng (module chủ `ShippingHub`) | Ghi chú arch |
|---|---|
| `ShpCarriers` | seed `ghn`: `IsEnabled = false`, `AddressModel = TwoLevel`, `ConfigKey = "ghn"` (seed contributor idempotent ở `src/eCommerce.DbMigrator`) |
| `ShpShippingServices` | không seed (Q2) |
| `ShpShippingRates` | không seed; `numeric(18,4)` + `char(3)` |
| `ShpShipments` | tạo **đủ** cột `shp-002` §5.2 (một chủ bảng, ADR-09) ⇒ `WP-21` **không** cần `ALTER` cột/index — bảng đối chiếu dưới (G4). Snapshot giao (G1). `ShippingFee`/`ShippingFeeCurrency` nullable + CHECK (G3). `StatusSource int NOT NULL`, dòng `SHP-001` ghi `Command = 4` (G2, `D-516` (2)). `RowVersion` = `xmin` |
| `ShpShipmentCreateAttempts` | append-only: entity **không** có setter công khai cho `ClientOrderCode`/`RequestPayloadHash`/`AttemptNo`/`OccurredAtUtc`/`ProviderTrackingCode`; repository chỉ `InsertAsync`. **Cột thêm ngoài SRS §5.2 hiện tại (`D-517` (2), SRS-delta S16):** `ProviderTrackingCode varchar(64) NULL` = mã hãng trả ở **lần gọi đó** (nguồn `ShipmentCreateOutcome.ProviderTrackingCode` §3.5); Pha 3 ghi cho attempt `Created`, attempt `DuplicateIgnored` (nhánh `AlreadyExisted` (a) §3.5 — docreview arch #25) **và** attempt `TransientFailure` nhánh S11 (gồm `AlreadyExisted` (b) có mã hợp lệ); kết cục không mang mã hợp lệ (`Rejected`, `TransientFailure` không mã, `Cancelled`, mã rỗng/> 64) ⇒ `NULL`. **Không** index (chỉ đọc theo `ShipmentId` qua `GetCreateAttemptsAsync`), **không** unique (lần thử sau có thể nhận mã khác — cả hai mã phải còn). CHECK dưới |

**Đối chiếu cột `ShpShipments` (G4: arch ↔ `shp-002` §5.2 :340-368 ↔ `shp-001` §5.2):**

| Cột | `shp-002` | `shp-001` | Arch / migration `SHP-001` | Lệch — giải thích |
|---|---|---|---|---|
| `Id`, `TenantId`, `OrderId`, `OrderNumber`, `Generation`, `ChannelCode`, `ProviderCode`, `ProviderTrackingCode`, `ClientOrderCode`, `Status` | có | có | tạo, đúng kiểu/null `shp-002` | 0 |
| `StatusSource` | `int` ✖, 0–3 | `int` ✖, "SHP-001 không ghi" (:371) | `int NOT NULL`, enum thêm `Command = 4` | G2 — `D-516` (2); BA sửa `shp-002` :352 + `shp-001` :371 |
| `ConfirmedAtUtc`, `ProviderStatusCode`, `LastProviderEventAtUtc`, `SlaDueAtUtc`, `ReconcileAttemptCount` (mặc định `0`), `LastReconciledAtUtc` | có | có | tạo; `SHP-001` không ghi (trừ `SlaDueAtUtc` nếu hãng trả) | 0 |
| `PendingConfirmStatus` | `int` ✔ (:354) | **không** | tạo `int NULL`; `SHP-001` không ghi | `shp-001` thiếu dòng ⇒ BA thêm (S4) |
| `CodAmount` / `CodCurrency` | ✖ / ✖ | ✖ / ✖ | tạo | 0 |
| `ShippingFee` / `ShippingFeeCurrency` | ✖ / ✖ | ✖ / ✖ | **nullable** + CHECK fail-closed (dưới) | G3 — dòng `Draft`/`Submitting`/`SubmitFailed`/`Cancelled`-từ-`Draft` chưa có phí; cấm mặc định `0` (`D-516` (1) G3) ⇒ BA sửa cả hai SRS |
| `EstimatedShippingFee`, `SubmitAttemptCount` (mặc định `0`), `TotalWeightGrams` | có | có | tạo; Pha 1 **luôn** ghi `TotalWeightGrams` (§5.1) | 0 |
| Snapshot giao | "tên do `SHP-001` chọn" (:366) | "tên chưa chọn" | `RecipientName varchar(256)`, `RecipientPhone varchar(32)`, `DeliverySchemaVersion int`, `DeliveryTinhCode`/`DeliveryHuyenCode`/`DeliveryXaCode varchar(32)`, `DeliveryTenTinh`/`DeliveryTenHuyen`/`DeliveryTenXa varchar(256)`, `DeliverySoNhaDuong varchar(512)`, `DeliveryDiaChiDayDu varchar(1024)` — tất cả nullable (PII, nợ `ADDR-004`) | G1 — BA ghi vào `shp-001` §5.2, `shp-002` :366 trỏ tới đó |
| `FailureCode` / `FailureReason` | có | có | tạo | 0 |
| `CreatedAtUtc` | **không** | `timestamptz` ✖ | tạo | `shp-002` thiếu dòng ⇒ BA thêm (S9) |
| `RowVersion` | `xmin` | `xmin` | `IsRowVersion()` | 0 |

**CHECK `ShpShipments`** (số thật của `ShipmentStatus`, tên đích danh):

| Tên | Biểu thức | Nguồn |
|---|---|---|
| `CK_ShpShipments_Generation` | `"Generation" >= 1` | `shp-002` :446 |
| `CK_ShpShipments_Created_TrackingCode` | `"Status" <> 0 OR "ProviderTrackingCode" IS NOT NULL` | SRS §5.2 |
| `CK_ShpShipments_TienKhongAm` | `"CodAmount" >= 0 AND "ShippingFee" >= 0` (`ShippingFee` `NULL` ⇒ thoả) | `shp-002` :450 |
| `CK_ShpShipments_CodCurrency` · `CK_ShpShipments_ShippingFeeCurrency` | `~ '^[A-Z]{3}$'` | `shp-002` :451, :362 |
| `CK_ShpShipments_PhiKhiCoTrangThaiHang` | `"Status" IN (9, 10, 11, 12) OR ("ShippingFee" IS NOT NULL AND "ShippingFeeCurrency" IS NOT NULL)` — mọi trạng thái do hãng xác nhận (0–8) **bắt buộc** có phí | G3 (đề xuất arch, khuôn CHECK `ProviderTrackingCode`); `Cancelled` = 9 được miễn vì có thể từ `Draft` |
| `CK_ShpShipments_BR004` | `("Status" NOT IN (7, 8)) OR ("ConfirmedAtUtc" IS NOT NULL AND "StatusSource" = 1)` — **không đổi**; `Command = 4` ≠ 1 ⇒ không vào được `Delivered`/`Returned` | `shp-002` :452, `D-516` (2) |

`CK_ShpShipments_Created_TrackingCode` **không đổi** (`D-517` (3)): `ShpShipments.ProviderTrackingCode` chỉ gán ở cạnh `Submitting → Created`; dòng `SubmitFailed` nhánh S11 giữ `NULL` dù attempt có mã.

`CK_ShpShipments_PhiKhiCoTrangThaiHang` **không đổi** (docreview arch #25): nhánh `AlreadyExisted = true` chỉ dẫn tới `Created` khi hãng trả **đủ** mã + phí + tiền tệ (§3.5 (a)); thiếu bất kỳ ⇒ `SubmitFailed` (= 12, miễn CHECK) theo nhánh S11 ⇒ Pha 3 không thể ghi `Created` thiếu phí.

**CHECK `ShpShipmentCreateAttempts`** (số thật của `ShipmentAttemptResult`, tên đích danh, ≤ 63 ký tự):

| Tên (độ dài) | Biểu thức | Nguồn |
|---|---|---|
| `CK_ShpShipmentCreateAttempts_Created_TrackingCode` (49) | `"Result" <> 0 OR "ProviderTrackingCode" IS NOT NULL` — attempt `Created` (= 0) **bắt buộc** có mã; attempt khác được `NULL` hoặc có mã (S11; `DuplicateIgnored` = 3 nhánh `AlreadyExisted` (a)) | `D-517` (2), khuôn `CK_ShpShipments_Created_TrackingCode`; integration PG: chèn `Result = 0` mã `NULL` ⇒ `23514` |

CHECK này **không đổi** cho nhánh `AlreadyExisted` (docreview arch #25): `DuplicateIgnored` = 3 thoả vế `"Result" <> 0` ⇒ có mã được ghi (docreview arch vòng 2 đã đo: `Result = 3` có mã/không mã ⇒ **LOT**). **Không** thêm CHECK "`DuplicateIgnored` ⇒ có mã" (giữ nguyên CHECK đã chốt ở `D-517` (2)/G6); bất biến "attempt `DuplicateIgnored` luôn có mã" giữ ở `ShipmentFailureMapper` + unit test `W20-2d` (§7).

**Enum lưu DB (`D-17`, Q16) — số đích danh, gán một lần ở `Domain.Shared`, test reflection chốt từng giá trị:**

- `ShipmentStatus` (`shp-002` §5.2 :370-377): `Created 0 · PickedUp 1 · InTransit 2 · OutForDelivery 3 · DeliveryFailed 4 · Redelivery 5 · Returning 6 · Delivered 7 · Returned 8 · Cancelled 9 · Draft 10 · Submitting 11 · SubmitFailed 12`.
- `ShipmentStatusSource` (`D-516` (2)): `Webhook 0 · Reconciliation 1 · Manual 2 · Pull 3 · Command 4` (tên `Command` tạm — BA chọn tên cuối, **số 4 cố định**).
- `ShipmentAttemptResult` (SRS §5.2): `Created 0 · Rejected 1 · TransientFailure 2 · DuplicateIgnored 3 · Cancelled 4`.

**Index — tên đích danh (test bất biến M8 liệt kê đúng 8 unique NND + 6 index thường + 3 index FK EF tự sinh; mọi tên ≤ 63 ký tự):**

| Tên (độ dài) | Bảng | Cột | Loại |
|---|---|---|---|
| `UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode` (53) | `ShpShipments` | `(TenantId, ProviderCode, ClientOrderCode)` | UNIQUE NND |
| `UX_ShpShipments_TenantId_OrderId_Generation` (43) | `ShpShipments` | `(TenantId, OrderId, Generation)` | UNIQUE NND |
| `UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode` (58) | `ShpShipments` | `(TenantId, ProviderCode, ProviderTrackingCode)` `WHERE "ProviderTrackingCode" IS NOT NULL` | UNIQUE NND partial |
| `UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo` (58) | `ShpShipmentCreateAttempts` | `(TenantId, ShipmentId, AttemptNo)` | UNIQUE NND |
| `UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created` (63) | `ShpShipmentCreateAttempts` | `(TenantId, ShipmentId, Result)` `WHERE "Result" = 0` | UNIQUE NND partial |
| `UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective` (59) | `ShpShippingRates` | `(TenantId, ShippingServiceId, FromProvinceCode, ToProvinceCode, WeightFromGrams, EffectiveFrom)` | UNIQUE NND |
| `UX_ShpCarriers_TenantId_ProviderCode` (36) | `ShpCarriers` | `(TenantId, ProviderCode)` | UNIQUE NND |
| `UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective` (59) | `ShpShippingServices` | `(TenantId, CarrierId, ProviderServiceId, EffectiveFrom)` | UNIQUE NND |
| `IX_ShpShipments_TenantId_Status_SubmitAttemptCount` · `IX_ShpShipments_TenantId_OrderId` · `IX_ShpShipments_TenantId_Status_SlaDueAtUtc` · `IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode` | — | SRS §5.2 / `shp-002` :448 | thường |
| `IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc` (57) | `ShpShipments` | `(TenantId, ProviderCode, LastReconciledAtUtc)` | thường — `shp-002` :449, tạo ở `W20-2c` (G4) |
| `IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending` (60) | `ShpShipments` | `(TenantId, ProviderCode, LastReconciledAtUtc)` `WHERE "PendingConfirmStatus" IS NOT NULL` | thường partial — `shp-002` :447, tạo ở `W20-2c` (G4) |
| `IX_ShpShippingServices_CarrierId` · `IX_ShpShippingRates_ShippingServiceId` · `IX_ShpShipmentCreateAttempts_ShipmentId` | — | cột FK (không là cột đầu của index nào) | EF tự sinh cho FK (docreview #13) |

`NULLS NOT DISTINCT`: khuôn **Loyalty** — annotation chuỗi `"Npgsql:NullsDistinct"` = `false` (`LoyaltyDbContextModelCreatingExtensions.cs:42-48`), module không tham chiếu Npgsql; tên index là hằng ở `ShippingHubConsts.IndexNames` (khuôn `LoyaltyConsts.IndexNames`). Migration **do EF sinh** (có `.Designer.cs`). Không dùng khuôn SQL thô của `Address`. `PostgreSqlSchemaTests.cs:244` đếm cứng **127** index NND ⇒ nâng **135** (+8) **cùng PR** `W20-2c` (DoD).

### 4.1 Kế hoạch migration và đường lùi

| Bước | Việc | Ghi chú |
|---|---|---|
| **Cổng trước `migrations add`** (`D-516` (1)) | **G1** tên + kiểu snapshot ghi vào `shp-001` §5.2, `shp-002` :366 trỏ tới · **G2** `StatusSource` `Command = 4` ở `shp-002` :352 + `shp-001` :371 · **G3** `ShippingFee`/`ShippingFeeCurrency` nullable + CHECK `CK_ShpShipments_PhiKhiCoTrangThaiHang` ở cả hai SRS (lệch khuyến nghị ⇒ hỏi lại DEC) · **G4** bảng đối chiếu §4 = 0 lệch chưa giải thích (arch phần đã xong; BA thêm `PendingConfirmStatus` vào `shp-001`, `CreatedAtUtc` vào `shp-002`) · **G5** DOCREV kiểm nhanh `shp-002` + `shp-001` `DOC-OK` sau khi sửa (`D-141` (1), `D-513` (1)) · **G6** (`D-517` (6)) BA áp SRS-delta S16 vào `shp-001` (§5.2 cột `ShpShipmentCreateAttempts.ProviderTrackingCode` + CHECK `CK_ShpShipmentCreateAttempts_Created_TrackingCode`, §6.2 `ShipmentCreateAttemptDto`, §3.2 #3, TC-12) cùng lượt G1–G4, DOCREV kiểm cùng G5. ORCH kiểm G5 + G6 trước commit migration. `W20-2a`/`2b`/`2d` **không** phụ thuộc cổng | F2/F7/F8/F11 của SRS §15.2 **đã đạt** ở `shp-002` §5.2 v0.2 (`OrderNumber` :345, `Generation` :346, `ShippingFeeCurrency` :362, snapshot :366, index partial :443, bảng số :370-377) |
| **Expand** | 5 bảng mới + index + CHECK, **0** đụng bảng có dữ liệu | bảng chưa tồn tại ⇒ không backfill |
| Migrate | không có (chưa có vận đơn) | — |
| Contract | không có | — |
| Áp | `DbMigrator` binary mới build; kiểm `__EFMigrationsHistory` + `\d "ShpShipments"` (`StatusSource` `is_nullable = NO`) + 8 tên unique + 6 thường (skill M5); `pg_dump` DB dev trước khi áp (DB có dữ liệu bảng khác — skill M9) | — |
| **Đường lùi** | (1) cờ: `ShpCarriers.IsEnabled = false` (seed mặc định) + `EnableLiveCalls = false` ⇒ 0 lời gọi hãng; (2) bỏ `ShippingHubApplicationModule` khỏi `[DependsOn]` host ⇒ 0 endpoint, không module nào phụ thuộc; (3) `Down()` xoá 5 bảng **chỉ khi** không có dòng `Submitting`/`SubmitFailed` (dấu vết lời gọi hãng — SRS §11) — trước đó `pg_dump`; (4) thay đổi chéo `Address`/`Sales` = xoá 4 tệp additive; (5) `Command = 4` sau khi có dữ liệu: ngừng ghi, giữ giá trị trong enum (`D-17`, `D-516` ④); (6) cột `ShpShipmentCreateAttempts.ProviderTrackingCode` (`D-517` ④): bỏ hẳn = ngừng ghi ở mapper/Pha 3 + bỏ trường DTO, cột nullable **giữ** (không xoá; muốn bỏ CHECK = migration additive mới); chuyển sang (a) = dòng `D-xx` mới + Pha 3 gán thêm `ShpShipments.ProviderTrackingCode` ở nhánh S11 từ dữ liệu cột attempt đã có | — |

---

## 5. Luồng

### 5.1 `CreateShipmentAsync` (HTTP) — `[UnitOfWork(isTransactional: false)]` ở **cả** action controller và app service (§3.1)

0. **Pha 0 (không ghi, không UoW transaction):** `IOrderShippingDirectory.GetAsync` ⇒ `null` ⇒ 404 đơn; `Delivery = null`/thiếu tên-SĐT-xã ⇒ NÉM `0107`; `CodAmount = null` ⇒ `0109`; **`ShippingMoney.ToVndMinorUnits(CodAmount)` ⇒ `0111`; `ShipmentWeight.Tinh(...)` ⇒ `0110`/`0112`** (hàm thuần, chỉ cần dữ liệu đơn — docreview #8: giữ "0 `Shipment`" của SRS §12 :953-954 và TC-54 (d)); hãng: `ShpCarriers` (`IsEnabled`) + factory + options đủ (gồm `FromAddress.SchemaVersion`, §3.8) ⇒ `0101`; **rồi** `CarrierAddressModels.EnsureTuongThich(provider, ShpCarriers.AddressModel, options.AddressModel)` (`ShipmentAppService.cs:118`) — lệch (khác nhau **và** options ≠ `Both`) ⇒ NÉM `0101` + `WithData("addressModel", …)`, 0 `Shipment`, 0 HTTP (`D-521` (6)). `FromAddress` đủ là **bắt buộc kể cả** `EnableLiveCalls = false` — không nới ở mô phỏng (`D-521` (7)). Chọn hãng: `ProviderCode` cấu hình mặc định (một hãng `ghn` trong WP-20 — SRS `CreateShipmentDto` chỉ có `note`).
1. **Pha 1 — UoW #1** `Begin(requiresNew: true, isTransactional: true)`: tìm `Shipment` mới nhất của đơn; còn hiệu lực ⇒ trả hiện có (A5; `Draft` ⇒ đi tiếp bước 2); hấp thụ ⇒ `ShipmentAttempts.ChoPhepTaoGenerationMoi(...)` (§5.5) sai ⇒ NÉM `0108`; đúng ⇒ `INSERT Draft` + `StatusSource = Command` + `Generation = 1 + max` + `ClientOrderCode` + bản sao snapshot + `CodAmount`/`CodCurrency` + `TotalWeightGrams` (giá trị Pha 0); `23505` ⇒ **UoW mới** đọc lại và trả hiện có (không dùng lại UoW đã abort).
2. **Khoá** `await using` `shipping:shipment-create:{tenant}:{order}`, chờ `LockWaitSeconds`, `null` ⇒ NÉM `eCommerce:Lock:0001` (409); bao ngoài các UoW sau.
3. Double-check `Status` (đọc mới); `Created` ⇒ trả hiện có.
4. **Dựng request** (`ShipmentRequestBuilder`, không UoW, từ dữ liệu đã lưu): lỗi cửa mã ⇒ NÉM `0102`, `Shipment` giữ `Draft`, 0 dòng ghi (`D-131`). `0110`/`0111`/`0112` **không** còn phát sinh ở đây với dòng do Pha 0 tạo (SRS-delta S13 — làm rõ §4.2 bước 4b).
5. **Pha 2 — UoW #2**: `UPDATE Status = Submitting, StatusSource = Command, SubmitAttemptCount++ WHERE Status = @expected` (`@expected` = `Draft` ở HTTP, `SubmitFailed` ở job); 0 dòng ⇒ NÉM `0105`.
6. `IIdempotencyGuard` khoá `Create:{tenantId}:{orderId}:{generation}:{attemptNo}` bao lời gọi `provider.CreateShipmentAsync(request)` — **ngoài** transaction (bản ghi `DangXuLy` commit ngay vì không có UoW ambient có transaction — §3.1). **Từ đây không NÉM trước Pha 3** (`D-131`). Theo `IdempotencyOutcome` (docreview #23):
   - thực thi lần đầu ⇒ kết quả provider ⇒ bước 7;
   - `LaPhatLai` ⇒ giải mã kết quả đã lưu ⇒ bước 7 (không gọi hãng lại);
   - `DangXuLy` / `XungDotPayload` ⇒ **không** gọi hãng, **không** ghi, giữ `Submitting` cho job/A2; log `Warning` + metric; trả `ShipmentDto` hiện tại (`Status = Submitting`), **không** NÉM (SRS-delta S14 nếu SRS §6.2 cần mã phản hồi khác).
7. **Pha 3 — UoW #3**: `ShipmentFailureMapper.Map` (toàn phần, §3.5) ⇒ `UPDATE ... SET Status = Created|SubmitFailed, StatusSource = Command, ... WHERE Status = Submitting` + `INSERT` attempt (`RequestPayloadHash` = SHA-256 payload canonical; `ProviderTrackingCode` = `Outcome.ProviderTrackingCode` — có ở `Created`, `DuplicateIgnored` và `TransientFailure` S11, `D-517` (2)) + outbox ETO. **`ShpShipments.ProviderTrackingCode` chỉ `SET` khi `Created`** (cạnh `Submitting → Created`); nhánh `SubmitFailed` (gồm S11 có mã) **không** gán cột này (`D-517` (3)); 0 dòng ⇒ NÉM `0105` (đã có người khác ghi — không mất dấu vết); commit **rồi** mới NÉM mã đã ghi khi thất bại (`D-130`) — gồm ca "thành công thiếu phí/tiền tệ" ⇒ `0103`; **`AlreadyExisted = true`** (§3.5, docreview arch #25): (a) đủ mã + phí + tiền tệ ⇒ `SET Status = Created` + `ProviderTrackingCode` + `ShippingFee`/`ShippingFeeCurrency`, attempt `Result = DuplicateIgnored` **lưu** mã hãng, outbox `ShipmentCreatedEto`, **không** NÉM (`200`, A1); (b) thiếu mã **hoặc** phí/tiền tệ ⇒ đúng nhánh S11: `SET Status = SubmitFailed` (cột mã của `ShpShipments` giữ `NULL`), attempt `TransientFailure` + `0103` (mã nếu hợp lệ chỉ vào attempt), outbox `ShipmentCreationFailedEto(FailureKind = Transient)`, commit **rồi** NÉM `0103` — **không bao giờ** `Created` thiếu phí; cả (a) và (b) tăng `shipping_shipment_duplicate_ignored_total`. Lệch phí so ước tính ⇒ log `Warning` + `shipping_fee_discrepancy_total`, không ném.

### 5.2 `CancelShipmentAsync` — `[UnitOfWork(isTransactional: false)]` ở action + app service

> 🔶 **Nhãn tin cậy của ba đoạn `D-532` dưới:** **thiết kế `D-532`, chưa as-built** — `be` dựng ở `W20-4`; code hôm nay (`ShipmentAppService.cs:309-381`) huỷ **không** khoá, **không** đọc lại, **không** có nhánh lệch. Kiểm: SRS TC-88…TC-91 (§14), SRS §8.2 #5/#6/#10, §12 hàng "Huỷ: hãng ĐÃ huỷ, ghi DB thất bại".

**Khoá + đọc lại (`D-532` #3, ⬜ `be` `W20-4`):** lần đọc đầu (`ShipmentAppService.cs:320-325`) chỉ để lấy `TenantId`/`OrderId`. Sau đó `await using` khoá `ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId)` (`shipping:shipment-create:{tenant|host}:{order}` — `ShippingHubLockKeys.cs:12-13`), dùng **cùng** `LockWaitSeconds` và **cùng** lỗi khi khoá bận như §5.1 bước 2 (`ShipmentAppService.cs:134-138`: `null` ⇒ NÉM `eCommerce:Lock:0001`, `409`; **cấm** `SkipIfBusy` ở HTTP). Trong khoá, **đọc lại** `Shipment` (UoW mới `requiresNew`, không transaction), rồi mới chạy `switch` trạng thái, `CoTheHuy()`, lời gọi hãng và `CommitCancelAsync`. Áp cho **cả** nhánh `Draft` (đồng nhất; 0 lời gọi hãng). Khoá bận ⇒ 0 lời gọi huỷ sang hãng, giữ trạng thái, 0 attempt, 0 outbox. Huỷ lần 2 ⇒ đọc lại thấy `Cancelled` ⇒ `0105`, **không** gọi hãng thêm lần nào. Khoá này cũng tuần tự hoá huỷ với Pha 2 → Pha 3 của đường tạo/job (SRS §8.2 #5).

`Draft` ⇒ UoW: `UPDATE Cancelled, StatusSource = Command WHERE Status = Draft`, 0 lời gọi hãng, 0 attempt, **0 ETO** (`D-522` (5)). `Created` + `Shipment.CoTheHuy()` đúng (`LastProviderEventAtUtc` null **và** `PendingConfirmStatus` null; fail-closed; kiểm TRƯỚC lời gọi hãng; sai ⇒ `0105`; WP-21 nới bằng D-xx riêng) (D-518) ⇒ provider huỷ **ngoài** transaction; `Success` ⇒ UoW: `UPDATE Cancelled, StatusSource = Command WHERE Status = Created` + attempt `Cancelled`/`AttemptNo = 0` + outbox `ShipmentCancelledEto`; không xác nhận ⇒ giữ `Created`, **0 ghi** (0 attempt, 0 outbox), NÉM mã adapter (ngoài tập ⇒ `0103`) — `D-130` (5). `Submitting`/`SubmitFailed`/`Cancelled` ⇒ NÉM `0105` (TC-51).

**Nhánh lệch "hãng ĐÃ huỷ, ghi DB thất bại" (`D-532` #3, ⬜ `be` `W20-4`):** provider trả `Ok` nhưng `CommitCancelAsync` NÉM (**bất kỳ** ngoại lệ — gồm `0105` do `ApplyCancel` hoặc do xung đột DB quy về `0105` ở `ShipmentAppService.cs:401-404`, và lỗi DB khác) ⇒ `Logger.LogError` một thông điệp **cố định** "hãng ĐÃ huỷ, ghi DB thất bại — cần đối soát tay", kèm `TenantId`, `ShipmentId`, `OrderId`, `ProviderCode`, `ProviderTrackingCode`, `CorrelationId`. Nếu là `BusinessException` thì thêm `WithData("carrierCancelled", true)` (additive — FE vẫn map theo mã, `D-524`); `throw;` giữ mã gốc (`0105` ⇒ `409`). DB giữ `Created`: 0 attempt `Cancelled`, 0 `ShipmentCancelledEto`. **Không** thêm metric mới (tập 4 metric khoá bởi BR-019/TC-80). Nhánh `Draft` không có lời gọi hãng ⇒ không thuộc nhánh này. Ca kiểm: SRS TC-90 (TC-88…TC-91 cho cả khối huỷ).

**Ràng buộc chuyển WP-21 (`SHP-002`):** mọi cửa ghi vào `Shipment` đang `Created` (webhook ghi `LastProviderEventAtUtc`) phải lấy **cùng** khoá `shipment-create`, hoặc chấp nhận nhánh lệch ở đoạn trên (SRS §8.2 #6, §12). Đây là điều kiện đầu vào khi thiết kế `SHP-002` (khác `SHP-002` D7 "webhook không khoá" — sửa ở WP-21), **không** phải việc của WP-20.

### 5.3 Ước tính phí

`EstimateOrderFeeAsync`: `IOrderShippingDirectory` → `CarrierAddressModels.TuongThich(ShpCarriers.AddressModel, options.AddressModel)` (cùng hàm Pha 0, `D-521` (6)) sai ⇒ `ShippingFeeEstimateDto(IsEstimate = true, FailureReason = 0101)`, **không** NÉM, 0 HTTP → cửa mã (`From` từ options theo §3.8, `To` từ snapshot) → `CarrierFeeRequest` chuẩn hoá → `IDistributedCache` khoá `FeeEstimateCacheKey.Build(CurrentTenant.Id, provider, request)` TTL Setting → miss ⇒ `GetFeeAsync`; `Success = false` ⇒ `ShippingFeeEstimateDto(IsEstimate = true, FailureReason = FailureCode)`, **không** cache, 200. `EstimateCartFeeAsync`: `IAddressDirectory.TimTheoIdAsync(AddressId)` (null/`CoDungDuoc = false` ⇒ `0102`), `CodAmountMinorUnits = null`. Không khoá (SRS §8.2 #9).

✅ **As-built `W20-2g`** — `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentFeeEstimator.cs` (`EstimateOrderAsync` :82, `EstimateCartAsync` :126, `EstimateCoreAsync` :172-216, `LoadCarrierAsync` :218-225, `CauHinhLech` :244-255); `ShipmentAppService.EstimateOrderFeeAsync`/`EstimateCartFeeAsync` (`ShipmentAppService.cs:560`, `:567`) uỷ quyền 1:1:

- **Không** tra `ShpShippingRates`: đường ước tính = cache → `IShippingCarrierProvider.GetFeeAsync` (mô phỏng khi `EnableLiveCalls = false`); `ShipmentFeeEstimator` không phụ thuộc `IRepository<ShpShippingRate, Guid>` (constructor :51-64). Bước "tra bảng giá nội bộ trước" là nợ có chủ (`D-526`, TC-81).
- **7 ca "hãng chưa sẵn sàng" ⇒ `200` + `FailureReason = 0101`, `Fee = null`** (không cache, metric `not_configured`, log `Warning` — `D-528`): (1) không có dòng `ShpCarriers`, (2) `IsEnabled = false`, (3) thiếu hoặc tắt `Providers:{code}`, (4) factory không hỗ trợ mã — cả bốn ở `LoadCarrierAsync` :222; (5) `AddressModel` lệch (`CarrierAddressModels.TuongThich`, :118/:161); (6) thiếu `FromAddress` (chỉ bắt **đúng** mã `0101` từ hàm dựng, :237); (7) adapter trả `Configuration` (:204).
- **Ca vẫn NÉM ở ước tính** (lỗi dữ liệu đơn/địa chỉ, không phải lỗi hãng): đơn không có (`EntityNotFoundException`, :101); `0107` đơn chưa có địa chỉ giao (:108); `0102` địa chỉ giỏ không dùng được (:153) hoặc cửa mã không ra mã hãng; `0110`/`0111`/`0112` cân nặng/COD hỏng (`ShipmentWeight.Tinh`/`ToVndMinorUnits`, :112-113). `0102`/`0107` phát thêm metric `invalid_address` rồi NÉM lại (:88-92, :132-136 — `D-529`).
- **COD `null`** của đơn ⇒ ước tính **không** COD (:113); `0109` chỉ ở đường tạo (`D-528`).
- **Hãng từ chối** (`Success = false`, gồm `Business` + `0103`) ⇒ trả `ShippingFeeEstimateDto` với `FailureReason = FailureCode`, `FailureMessage` đã qua `CarrierFailureMessageMasker` (:193, :198-206), **không** ngoại lệ, không cache (`D-527`). Adapter lỡ NÉM ⇒ quy về `Transient` + `0113`, vẫn mềm (:184-189).

### 5.4 Job `ShipmentSubmitRetryWorker` (`AsyncPeriodicBackgroundWorkerBase`, chu kỳ `SubmitRetryPeriodSeconds`)

Mỗi tenant: khoá `shipping:submit-retry:{tenant}` **SkipIfBusy** (không được ⇒ log + `lock_skipped_total{module="shipping"}`). Lọc thô bằng SQL `Status ∈ {SubmitFailed, Submitting}` (index `IX_..._Status_SubmitAttemptCount`), rồi **quyết định từng dòng** bằng vị từ `ShipmentAttempts.JobDuocNhat` (§5.5). Mỗi vận đơn được nhặt: khoá `shipment-create` (SkipIfBusy ở job), dựng request — đọc dòng qua `IOrderShippingDirectory.GetAsync(orderId)` (`null`/lỗi đọc ⇒ nhánh `D-131` (4): giữ `SubmitFailed`, không gọi hãng, `Warning`), `note = null` (`D-521` (1)) — (lỗi ⇒ giữ `SubmitFailed`, `SubmitAttemptCount` không đổi, `Warning` + metric `invalid_address` khi `0102` — `D-131` (4)), rồi Pha 2 (`@expected = SubmitFailed`) → gọi → Pha 3 như §5.1 (cùng nhánh `IdempotencyOutcome`), mỗi pha UoW `requiresNew`. Vượt trần ⇒ không nhặt, `0104` + cảnh báo. `Submitting` quá `StuckSubmittingMinutes` ⇒ `factory.TryGetLookup` có ⇒ tra theo `ClientOrderCode` rồi Pha 3; **không** có (GHN hôm nay) ⇒ cảnh báo + metric, **không** tự gọi lại (SRS §12). Khoá idempotency job `RetrySubmit:{tenantId}:{kỳ}`.

**As-built `W20-2h` ✅ BE (test/integration ⬜ `qa`)** — thư mục `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/`:

- **`ShipmentSubmitPipeline`** (`ShipmentSubmitPipeline.cs:38`) — Pha 2/Pha 3 **dùng chung** cho đường HTTP (`ShipmentAppService.cs:498`) và job (`ShipmentSubmitRetryJob.cs:498`): `MarkSubmittingAsync` `:75` (`UPDATE … WHERE Status = @expected`, 0 dòng ⇒ `0105`), `CallCarrierAndCommitAsync` `:96`, `CommitMappedAsync` `:153` (Pha 3 từ kết quả tra hãng, không gọi tạo lần nữa), `CommitCreateOutcomeAsync` `:164` (UoW `requiresNew` transactional + attempt + outbox ETO).
- **`ShipmentSubmitRetryWorker`** (`ShipmentSubmitRetryWorker.cs:13`) — vỏ giờ, `RunOnStart = true` (`:19`; vòng 9 sửa ghi nhầm `false` cũ), chu kỳ đọc Setting `ShippingHub.SubmitRetryPeriodSeconds` (mặc định 300 s, `ShippingHubSettingNames.cs:23`) **mỗi nhịp** (`:30-31`). As-built hôm nay: đăng ký **vô điều kiện** ở `ShippingHubApplicationModule.OnApplicationInitializationAsync` (`ShippingHubApplicationModule.cs:52-55`).
- ⬜ **Đăng ký có điều kiện (`D-534`, `be` `W21-2d`, thiết kế ở [`SHP-002-arch.md`](./SHP-002-arch.md) §6):** options `ShippingHubWorkersOptions { bool Enabled }` (mặc định C# `false`), section `"ShippingHub:Workers"`, `Configure<>` trong `ShippingHubApplicationModule.ConfigureServices` (khuôn `LoyaltyApplicationModule.cs:35`). `OnApplicationInitializationAsync` đọc `IOptions<ShippingHubWorkersOptions>`: `false` ⇒ **không** `AddBackgroundWorkerAsync` nào + **một** log `Warning` lúc khởi động ("worker ShippingHub TẮT …" — không im lặng); `true` ⇒ đăng ký `ShipmentSubmitRetryWorker` **và** worker đối soát/nhặt lại sự kiện của `SHP-002` trong **cùng** nhánh (khuôn `LoyaltyApplicationModule.cs:42-53`). Một cờ cấp process cho mọi worker module; không thay Setting/cờ hãng. `appsettings.json` không khai (⇒ `false`); `src/eCommerce.HttpApi.Host/appsettings.Development.json` đặt `true`; Production/Staging `false` tới khi đủ điều kiện `D-534` (4) (gồm `D-xx` R6). Đường lùi tắt job = `ShippingHub__Workers__Enabled=false` + khởi động lại Host. Test: 3 ca khuôn `BR023_Workers_*` (`LoyaltyWorkersTests.cs:739`, `:786`, `:794`) + sửa `ShippingHubLat2hTests.cs:793-794` đặt cờ tường minh (`qa` `W21-4`). Cờ **không** giải R6 (§8).
- **`ShipmentSubmitRetryJob`** (`ShipmentSubmitRetryJob.cs:38`) — `ChayAsync` `:121` liệt kê tenant còn `SubmitFailed`/`Submitting` (tắt lọc tenant, `:158-171`); lỗi tenant này không chặn tenant khác. Mỗi tenant: khoá `ShippingHubLockKeys.SubmitRetry` SkipIfBusy (`:186-193`) → guard `RetrySubmit` + `{tenant|host}:{kỳ}` (`:195-209`) → `XuLyDongAsync` `:253`. Trần **`MaxThuLaiMoiNhip = 100`** vận đơn thử lại / tenant / nhịp (`:46`, `:273`), phần dư để nhịp sau.
- **Mốc tuổi `Submitting`** = `max(CreatedAtUtc, OccurredAtUtc của attempt cuối)` (`:247-248`) — cận dưới của lúc vào `Submitting`, vì bảng **chưa có cột mốc** riêng; so với `StuckSubmittingMinutes` (mặc định 15, `ShippingHubSettingNames.cs:25`) ở `:279`. 🔶 **Nợ:** cột mốc (vd `SubmittingSinceUtc`) cần migration expand-only — chưa lên lịch.
- **`Submitting` mồ côi** (`XuLySubmittingMoCoiAsync` `:436`): khoá `shipment-create` bận ⇒ đường HTTP đang chạy, không phải mồ côi (`:440-445`); **không** có `IShippingCarrierLookup` (GHN hôm nay) ⇒ log `Warning` `[SHP-SUBMITTING-MO-COI]` + `shipping_carrier_call_failed_total{reason="not_configured"}`, **không** tự gọi lại hãng (`:451-459`); có lookup ⇒ tra theo `ClientOrderCode` → `CommitMappedAsync` (`:462-495`).
- **Gauge** `shipping_shipments_pending_submit` (`ShipmentSubmitRetryJob.cs:153`, `:179`) — xem §6.

### 5.5 `D-511` — chỗ đặt vị từ (ràng buộc cứng của hàng)

Tệp **duy nhất**: `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs`, `public static class ShipmentAttempts`:

```csharp
// (1) D-511 hàm (1) — GIỐNG NHAU ở (b) và (a′): có ≥ 1 attempt VÀ mọi attempt Result = Rejected.
public static bool ChacChanHangChuaTao(IReadOnlyCollection<ShipmentAttemptResult> attempts);

// (2) Vị từ chọn của job (§3.2 #5). (b): Status == SubmitFailed && SubmitAttemptCount < max.
//     Chuyển (a′) = thêm "&& !ChacChanHangChuaTao(attempts)" — SỬA MỘT VỊ TỪ.
public static bool JobDuocNhat(ShipmentStatus status, int submitAttemptCount, int maxAttempts,
                               IReadOnlyCollection<ShipmentAttemptResult> attempts);

// (3) Vế "SubmitFailed là hấp thụ" của guard §3.2 #1. (b): vuotTran && (ChacChanHangChuaTao(attempts) || traHangXacNhanKhongCo).
//     Chuyển (a′) = "ChacChanHangChuaTao(attempts) || (vuotTran && traHangXacNhanKhongCo)" — SỬA MỘT VẾ.
public static bool SubmitFailedLaHapThu(int submitAttemptCount, int maxAttempts,
                                        IReadOnlyCollection<ShipmentAttemptResult> attempts, bool traHangXacNhanKhongCo);
```

- `ChoPhepTaoGenerationMoi` (guard #1 đầy đủ, cùng tệp) = `Cancelled` **hoặc** `SubmitFailed && SubmitFailedLaHapThu(...)`; `SubmitFailed` vượt trần mà sai ⇒ bên gọi NÉM `0108`. `traHangXacNhanKhongCo` = `false` khi không có `IShippingCarrierLookup`.
- **Cấm** viết lại điều kiện này ở app service/job/SQL: SQL chỉ lọc thô; **mọi** quyết định cuối đi qua (2)/(3). Test kiến trúc: grep `ShipmentAttemptResult.Rejected` ngoài `ShipmentAttempts.cs`/`ShipmentFailureMapper.cs` trong `modules/ShippingHub/**` = 0.
- Ca test giao QA (`mustBeRedWhenViolated`): `D-511` ⑥ (i)–(iii) ngay; (iv)–(vi) khi người duyệt (a′).

---

## 6. Đồng thời, idempotency, quan sát

| Biên vào | Idempotency | Hàng rào cuối |
|---|---|---|
| `POST .../orders/{orderId}/shipments` | A5 (trả vận đơn hiện có) + khoá theo đơn + `WHERE Status = @expected` | `UX_..._OrderId_Generation`, `UX_..._ClientOrderCode` |
| Lời gọi hãng tạo | `IIdempotencyGuard` `Create:{t}:{o}:{gen}:{attemptNo}` (bản ghi commit sớm — §3.1) + `ClientOrderCode` ổn định | `UX_...Attempts_..._AttemptNo`, `UX_...Attempts_..._Result_Created` |
| `POST .../cancel` | khoá theo đơn `shipment-create` + đọc lại trong khoá (`D-532`, §5.2 — thiết kế, chưa as-built) + `WHERE Status = @expected`; `Cancelled` hấp thụ ⇒ `0105` | attempt `AttemptNo = 0` một dòng |
| Job thử lại | khoá tenant SkipIfBusy + `RetrySubmit:{t}:{kỳ}` | như trên |
| `ImportRatesAsync` | `Import:{t}:{sha256(file)}` ⇒ `AlreadyImported` | `UX_ShpShippingRates_...` |
| Ước tính phí | đọc thuần, không khoá | — |

Metric: nhãn `reason` của `shipping_carrier_call_failed_total` là **tập đóng** {`transient`, `business`, `not_configured`, `invalid_address`} — một nguồn `ShippingTelemetry.Reasons` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentFeeEstimator.cs:288`); `timeout` ⬜ hoãn có chủ (adapter GHN gộp vào `transient`/`0113`; thêm giá trị nhãn là additive — `D-529`). ✅ **3 counter đã có từ `W20-2g`**: tên `shipping_carrier_call_failed_total{provider,reason}`, `shipping_shipment_duplicate_ignored_total{provider}`, `shipping_fee_discrepancy_total{provider}` ở `eCommerceMetricNames` (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:186-192`) + `All` (:263-265) + instrument (:540-542, :707-711) + `XC-005` §5.1 **cùng commit**; điểm phát qua `ShippingTelemetry` (metric `null` ⇒ im lặng, không làm hỏng nghiệp vụ); nhãn `provider`/`reason` đã ở whitelist `Allowed` (0 nhãn mới — docreview arch D5). ✅ **Gauge `shipping_shipments_pending_submit` khai ở `W20-2h`** (metric thứ 4 của `D-523` (11) — đóng hoãn có điều kiện): tên `eCommerceMetrics.cs:198`, `All` :267, `KyHieuMetric` :354, setter `SetShippingShipmentsPendingSubmit` :608, `CreateObservableGauge` :766, `XC-005` §5.1 cùng lát; không nhãn (tổng mọi tenant); giá trị = `SubmitFailed` còn trong diện `ShipmentAttempts.JobDuocNhat` + mọi `Submitting` (`ShipmentSubmitRetryJob.cs:179`), ghi mỗi nhịp (`:153`); lỗi đếm một tenant ⇒ **không** ghi, giữ số cũ (`:147`, `:152`). Job cũng phát `shipping_carrier_call_failed_total` / `duplicate_ignored` / `fee_discrepancy` (`:415`, `:420`, `:427`, `:432`, `:455`) và `lock_skipped_total{module="shipping"}` (`:502`). Log mang `provider` + `reason` + `CorrelationId`, không PII.

---

## 7. Chia việc (đề xuất cho ORCH cắt hàng `W20-2…`)

| Lát | Nội dung | Ước dòng diff (trừ migration) |
|---|---|---|
| `W20-2a` | `Address`: `ICarrierAddressCodeDirectory` + `CarrierAddressCodeDirectory` (chuẩn hoá mã hãng/mã đơn vị, `ICurrentTenant.Change(null)`) + test `D-110` ⑥ (a)–(f) + ca `ghn` chữ thường | ~250 |
| `W20-2b` | `Sales`: `IOrderShippingDirectory` (namespace `eCommerce.Sales`, gốc project) + hiện thực chỉ đọc (`Delivery = null`) + test (`D-514` (4)) | ~200 |
| `W20-2c` | **Sau G1–G5.** Khung 5 project + `eCommerce.slnx` (một luồng) + host `[DependsOn]`/options + `eCommerceDbContext` (5 `DbSet` + `ConfigureShippingHub`) + `eCommerceEntityFrameworkCoreModule` `DependsOn` + `Domain.Shared` (enum số đích danh §4, `ShippingHubErrorCodes`, `ShippingHubConsts.IndexNames`) + entity + cấu hình EF + **migration** + seed `ghn` + test DbSet / index đích danh (8 + 6 + 3) / `PostgreSqlSchemaTests` 127 → 135 / `StatusSource` NOT NULL / ranh giới B2–B3 kiểu dùng | ~600 |
| `W20-2d` | Hàm thuần `Domain`: `TaoClientOrderCode`, `ShipmentAttempts` (§5.5), `ShipmentFailureMapper` (toàn phần, ca thiếu phí/tiền tệ; ca `AlreadyExisted = true` — **có phí** ⇒ `DuplicateIgnored` + có mã + `Fee`/`FeeCurrency` (Pha 3 ⇒ `Created`), **thiếu phí/tiền tệ sai** ⇒ `TransientFailure` + `0103` + mã giữ ở outcome, **thiếu mã** (null/rỗng/> 64) ⇒ `TransientFailure` + `0103` + mã `null`; ca `AlreadyExisted` với `Success = false` ⇒ vẫn theo nhánh `AlreadyExisted` — SRS-delta S17, TC-06), `FeeEstimateCacheKey`, `ToVndMinorUnits`, `ShipmentWeight`, máy trạng thái `Shipment` (NÉM `0105`), `ShippingHubLockKeys` + unit test | ~550 |
| `W20-2e` ✅ | Cổng adapter + factory (`TryGetLookup`) + `GhnCarrierProvider` (mô phỏng + đường thật sau `GhnPayloadMapper`, typed `HttpClient` `ghn` ở Host, HTTP giả trong test) + `ShippingHubOptions` (`FromAddress.SchemaVersion`) + Setting provider + `CarrierFailureMessageMasker` + test | ~500 |
| `W20-2f` (chia **`2f-1` ✅** + **`2f-2`**, xem dưới) | `ShipmentAppService` tạo/huỷ/đọc + `ShipmentRequestBuilder` + khoá + guard (nhánh `IdempotencyOutcome`) + ETO outbox + `ShipmentController` (`[UnitOfWork(isTransactional: false)]` ở action `Create`/`Cancel`) + **test đồng bộ UoW controller↔app service** + test ETO marker + ánh xạ trường→cột + 8 permission + map HTTP mã lỗi (mã `0103` + `data.reason`; thông điệp FE map — `D-524`) + test (fake directory/provider) + **4 nợ từ `2e`** (dưới) | ~600 |
| `W20-2g` ✅ | Ước tính phí (đơn/giỏ) + cache + carriers/rates (`Get`/`Upsert`/`Import` idempotent) + test | ~450 |
| `W20-2h` BE ✅ (test/integration ⬜ `qa`) | `ShipmentSubmitPipeline` + `ShipmentSubmitRetryJob` + `ShipmentSubmitRetryWorker` + `Submitting` mồ côi + metric + integration PostgreSQL (`TC-05`, `TC-32`, `TC-49`, `TenantId = NULL`, CHECK BR-004 với `StatusSource = 4` ⇒ `23514`) | ~500 |

Trạng thái: `W20-2a`, `W20-2b`, `W20-2c`, `W20-2d`, **`W20-2e`** đã dựng; `CarrierCreateShipmentResult`, `CarrierFeeRequest` đã ở `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/` (dựng ở `2d`) — `2e` dùng lại, không dựng lại.

- **`W20-2e` (phiên N238, commit nguồn `2e365ec3`, test `31f9759e`):** cổng adapter + `CarrierLookupResult` + `ShippingCarrierProviderFactory`/`ShippingCarrierProviderRegistration` + `GhnCarrierProvider` (mô phỏng + đường thật sau `GhnPayloadMapper`, typed `HttpClient` `ghn` ở Host) + `CarrierFailureMessageMasker` + `ShippingHubOptions` + `ShippingHubSettingNames`/`ShippingHubSettingDefinitionProvider` (§3.4, §3.5, §3.7). Số đo (theo [`SHP-001-testplan.md`](../../tests/SHP-001-testplan.md) §`W20-2e`): `dotnet build eCommerce.slnx --no-incremental` 0 error, 8 warning `CS8604` cũ (Address/Sales), 0 warning mới; `dotnet test test/eCommerce.Tests --no-build` **4119** ca (baseline 3894, +225), 0 fail, 0 skip; negative control **NC-34…NC-45** (12 lượt, mỗi lượt đỏ → khôi phục → xanh). 0 migration, 0 gói NuGet mới.
- **`W20-2f` chia hai (phiên N239):**
  - **`2f-1` ✅** (commit nguồn `2cfc0a2f`, `6813f20f`; test `test/eCommerce.Tests/ShippingHub/ShippingHubLat2f1Tests.cs`, `dotnet test test/eCommerce.Tests` **4158** ca): `IShipmentAppService` (Contracts) + DTO (`CanCancel`, `D-520`) + 3 ETO + `ShipmentAppService` (Create/Cancel/Get) + `ShipmentRequestBuilder` + `ShipmentEtoFactory` + 8 permission; áp `D-521`/`D-522`/`D-523`.
  - **`2f-2`** (phiên N240): ✅ `be` đã dựng `ShipmentController` (`src/eCommerce.HttpApi/Controllers/ShipmentController.cs`, route `api/v1/shipping` (`D-525`, đổi từ `api/app/shipping`), `[Authorize]` cấp class + quyền từng action, `[UnitOfWork(isTransactional: false)]` ở `Create`/`Cancel`, `CancelShipmentRequest { Reason }` `[Required][StringLength(500)]` — §3.1) + `ProjectReference` HttpApi → `ShippingHub.Application.Contracts` + map HTTP 13 mã `0101`–`0113` (`eCommerceHttpApiHostModule.cs:537-552`, §3.7). **Còn dở (`qa`/`fe`):** test đồng bộ UoW controller↔app service; TC-70 (`D-524`), TC-72, TC-74b–d, TC-75, TC-77a–c; probe DI runtime `GhnCarrierProvider` (nợ 2 dưới); `pnpm gen:api`/`schema.d.ts`.
- **Nợ chuyển `W20-2f`** (có chủ: `be`/`qa` của lát `2f`; không chặn `2e`):
  1. ✅ **xong ở `2f-1`** — **Ca kiến trúc Messaging:** `B2_ShippingHub_Application_CHUA_tham_chieu_Messaging__ngoai_le_D515_chi_them_o_lat_2f` (`test/eCommerce.Tests/ShippingHub/ShippingHubCarrierKienTrucTests.cs:55-66`) hôm nay khẳng định `ShippingHub.Application` **chưa** tham chiếu Messaging (NC-44 chỉ ca này đỏ). Khi `2f` thêm `ProjectReference` `Messaging.Domain` (ngoại lệ `D-515` (1), §2 B2) thì **sửa cùng PR**: đổi sang kiểm "kiểu Messaging dùng ⊆ namespace `eCommerce.Messaging.Idempotency`" (khuôn B2 kiểu dùng) — **không** xoá ca, số ca không giảm.
  2. **Thứ tự đăng ký DI `GhnCarrierProvider`:** module `AddTransient<GhnCarrierProvider>()` (`ShippingHubApplicationModule.cs:39`) và Host `AddHttpClient<GhnCarrierProvider>("ghn")` (`eCommerceHttpApiHostModule.cs:299`) cùng đăng ký kiểu này; typed client chỉ có hiệu lực nếu đăng ký của Host **đè** đăng ký của module. **Chưa đo** — `2f` đo bằng **probe khởi động Host thật** (skill `abp-module-rules` §6: thay đổi DI ⇒ khởi động Host): resolve `IShippingCarrierProviderFactory.Get("ghn")` trong scope, khẳng định `HttpClient` nhận được là client tên `ghn` (vd handler/`BaseAddress` đánh dấu của probe), không phải `HttpClient` trần; ghi số đo vào handover. Sai thứ tự ⇒ bỏ `AddTransient` ở module (Host là nơi duy nhất đăng ký kiểu), 1 dòng.
     🔎 **Kết luận N240 (`2f-2`) — suy từ mã, CHƯA khởi động Host thật: đúng thứ tự, chưa cần sửa.** (a) Module đăng ký kiểu cụ thể `AddTransient<GhnCarrierProvider>()` (`ShippingHubApplicationModule.cs:39`); `GhnCarrierProvider` **không** cài `ITransientDependency` (`GhnCarrierProvider.cs:21`) ⇒ không có đăng ký quy ước thứ hai. (b) Host `AddHttpClient<GhnCarrierProvider>("ghn")` (`eCommerceHttpApiHostModule.cs:299`) — typed client đăng ký `TClient` bằng `AddTransient` (không `TryAdd`). (c) ABP chạy `ConfigureServices` theo thứ tự phụ thuộc: module được phụ thuộc chạy trước, Host (`[DependsOn]` `ShippingHubApplicationModule`, `eCommerceHttpApiHostModule.cs:89`) chạy cuối ⇒ đăng ký của Host đứng sau và **thắng** khi resolve một service. (d) `ShippingCarrierProviderFactory.cs:47` resolve bằng `GetRequiredService(type)` ⇒ nhận đăng ký cuối = typed client `ghn`. **Chưa có probe runtime — `qa` dựng** (như mô tả trên); nếu đỏ ⇒ bỏ `AddTransient` ở module (1 dòng).
  3. ✅ **xong ở `2f-1`** — **XML doc `ShippingHubErrorCodes.cs:18`** (`CarrierRejected`) đổi theo `D-519` (1): "hãng từ chối **yêu cầu** (tính phí / tạo / huỷ) mà adapter không có mã riêng / …" — 1 dòng, 0 đổi giá trị.
  4. **TC-70** (SRS v0.5.16 §14, `qa`; `D-524` sửa một phần bởi `D-527`), adapter giả trả `Business` + `0103` + lý do trung tính:
     - **Hai đường NÉM — tạo + huỷ** (`D-524`): `ex.Code == "eCommerce:Shipping:0103"`, `ex.Data` có khoá `reason` **và** `provider`, `reason` **không** chứa "tạo vận đơn"; map Host `CarrierRejected` ⇒ HTTP `400` (đọc `AbpExceptionHttpStatusCodeOptions` sau khi cấu hình module Host); huỷ bị từ chối ⇒ `Shipment` giữ `Created`. Server không kiểm chuỗi thông điệp (FE map theo mã).
     - **Một đường MỀM — ước tính (đơn **và** giỏ)** (`D-527`): **không** NÉM; `ShippingFeeEstimateDto` có `IsEstimate = true`, `Fee = null`, `CurrencyCode = null`, `FailureReason = "eCommerce:Shipping:0103"`, `FailureMessage` đã qua `CarrierFailureMessageMasker` (không chứa "tạo vận đơn", không SĐT), `ProviderCode = "ghn"`; HTTP `200`; **không** cache (lần gọi 2 provider giả bị gọi lại); `shipping_carrier_call_failed_total{provider="ghn",reason="business"}` +1.
- **`W20-2g` ✅ (phiên N241) — as-built** (chưa ghi số test/commit — ORCH bổ sung khi đóng lát):
  - **Ước tính phí** `ShipmentFeeEstimator` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentFeeEstimator.cs`) — §5.3: cache → provider, 7 ca mềm `0101` (`D-528`), hãng từ chối ⇒ DTO mềm (`D-527`), lỗi dữ liệu đơn/địa chỉ NÉM.
  - **Hãng + bảng giá** `ShippingCatalogService` (`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShippingCatalogService.cs`): `GetCarriersAsync` :75 (không secret, BR-015), `UpsertCarrierAsync` :81 — audit = ABP AuditLog qua interceptor `ShipmentAppService.UpsertCarrierAsync` `virtual` (`ShipmentAppService.cs:580`) + `Comments` "trước → sau" + log `[SHP-AUDIT]` (:108-109), không bảng lịch sử (`D-530`); `ShpCarrier.Reconfigure` (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/ShpCarrier.cs:46-56`, `ProviderCode`/`ConfigKey` bất biến). Bảng giá **chỉ đọc/nhập/hiển thị**: `GetRatesAsync` :126, `ImportRatesAsync` :181 idempotent `Import:{tenant|host}:{sha256}` (:194) — **chưa** vào đường ước tính (`D-526`).
  - **DTO** (Contracts, namespace `eCommerce.ShippingHub.Shipments`): `ShippingFeeDtos.cs` (`EstimateOrderShippingFeeDto`, `EstimateCartShippingFeeDto`, `ShippingFeeEstimateDto` có `FailureMessage`) + `ShippingCatalogDtos.cs` (`CarrierDto`, `UpsertCarrierDto`, `GetShippingRatesInput`, `ShippingRateDto`, `ImportShippingRateRowDto`, `ImportShippingRatesDto`, `ImportShippingRatesResultDto`); 6 method mới trên `IShipmentAppService` (`ShipmentAppService.cs:560-588`, mọi method không bắt đầu `Get` là `virtual` — `D-530` (i)).
  - **6 route `api/v1/shipping`** (`src/eCommerce.HttpApi/Controllers/ShipmentController.cs:69-102`, uỷ quyền 1:1, không UoW ghi riêng): `POST shipments/estimate-order-fee`, `POST shipments/estimate-cart-fee` (`Shipping.Shipments.Estimate`); `GET carriers` (`Shipping.Carriers.View`), `PUT carriers` (`Shipping.Carriers.Manage`); `GET rates` (`Shipping.Rates.View`), `POST rates/import` (`Shipping.Rates.Manage`).
  - **Metric** 3 counter `shipping_*` + `ShippingTelemetry` (§6, `D-529`); gauge `pending_submit` khai ở `W20-2h`.
  - 0 migration, 0 hợp đồng liên module mới (ước tính dùng `IOrderShippingDirectory` `D-108`, `IAddressDirectory` ngoại lệ `D-108` (3), cửa mã `D-110` đã có).
- **`W20-2h` BE ✅ (phiên N242, commit `cefa9c17`; test/integration ⬜ `qa`) — as-built** (số test ORCH bổ sung): `ShipmentSubmitPipeline` (Pha 2/3 dùng chung HTTP + job), `ShipmentSubmitRetryJob`, `ShipmentSubmitRetryWorker` (đăng ký ở `ShippingHubApplicationModule.OnApplicationInitializationAsync`, không cờ bật/tắt), trần 100 vận đơn/tenant/nhịp, mốc tuổi `Submitting` = `max(CreatedAtUtc, OccurredAtUtc attempt cuối)` (🔶 nợ cột mốc — migration expand-only), mồ côi không lookup ⇒ `[SHP-SUBMITTING-MO-COI]` + `reason="not_configured"`, gauge `shipping_shipments_pending_submit` — chi tiết §5.4, §6. 0 migration. **Còn dở (`qa`):** integration PostgreSQL (`TC-05`, `TC-32`, `TC-49`, `TenantId = NULL`, CHECK BR-004 `StatusSource = 4` ⇒ `23514`) + unit test job/worker.

Thứ tự: `2a`, `2b`, `2d` không phụ thuộc cổng G1–G5 (`2a`/`2b` song song được nếu khác luồng, không chạm `eCommerce.slnx`); `2c` → `2d` → `2e` → `2f` → `2g` → `2h`. **`2a` và `2b` là tiền đề cứng của `2f`** (ít nhất phần interface — fake trong test vẫn cần kiểu do `2a`/`2b` tạo; docreview #16). Không cắt phiên giữa `2c` (migration).

**Tệp ngoài `modules/ShippingHub/**` dự kiến chạm (không kể test, migration EF sinh):** **17** — `eCommerce.slnx`; `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs` + `.csproj` + `appsettings.json`; `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` + `eCommerceEntityFrameworkCoreModule.cs` + `.csproj`; `src/eCommerce.Domain.Shared/eCommerceConsts.cs`; `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`; `src/eCommerce.HttpApi/` controller mới + `.csproj`; `src/eCommerce.DbMigrator/` seed contributor mới; `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs`; `Address` 2 tệp mới; `Sales` 2 tệp mới. Cộng tài liệu `XC-005` §5.1 (metric). Vượt "> 5 tệp ngoài phạm vi" của `08` **chỉ về hình thức** — tất cả nằm trong phạm vi WP đã lập ở đây; ORCH ghi vào DoD hàng.

---

## 8. Rủi ro & điểm chặn

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| R1 | Không sandbox GHN ⇒ ánh xạ payload sai chỉ lộ khi có R3-2 | `EnableLiveCalls = false` mặc định; mapper cô lập + đánh dấu "giả định cần kiểm"; cấm production (M5) |
| R2 | `Order` chưa có snapshot ⇒ tính năng không dùng được với đơn thật | fail-closed `0107`; chặn **release**, không chặn code (`D-514` (5)) |
| R3 | GHN không chống trùng `client_order_code` (Q3 chưa xác minh) + không có API tra ⇒ job thử lại `SubmitFailed` sau `TransientFailure` (gồm ca "thành công thiếu phí/không mã" — hãng **có thể đã** tạo đơn) có thể tạo vận đơn thứ hai thật | hàng rào DB chỉ chặn phía ta; ghi rủi ro release cho người (R3-2); khi có lookup GHN ⇒ cài `IShippingCarrierLookup` và job tra trước; `D-517`: mã hãng ở ca thiếu phí được giữ ở attempt (append-only, không ghi đè) + webhook mã đó ⇒ `Unmatched` + `0204` (truy được vận đơn thật) |
| R6 | **Nợ chờ `D-xx` riêng (`D-517` (5)):** job `ShipmentSubmitRetryWorker` vẫn thử lại `SubmitFailed` với **cùng** `ClientOrderCode` (`D-109` (3)) **kể cả khi** attempt trước đã có `ProviderTrackingCode` (S11 — hãng gần như chắc đã tạo vận đơn) — `D-517` cố ý 0 đổi vị từ `D-511`/0 đổi job. Q3 (GHN có chống trùng `client_order_code` không) **chưa xác minh** ⇒ có thể sinh vận đơn thứ hai thật (phí ship) | attempt giữ cả hai mã (không mất mã đầu); cảnh báo `Unmatched` từ `SHP-002`; **chưa** chặn: việc "attempt có mã ⇒ job không gọi lại / chuyển tra-huỷ" cần dòng `D-xx` riêng (đổi vị từ `ShipmentAttempts.JobDuocNhat` §5.5) sau khi có câu trả lời Q3/R3-2 — chặn **release**, không chặn code |
| R4 | Thiếu thuộc tính UoW ở action controller ⇒ transaction mở suốt lời gọi hãng | §3.1: thuộc tính ở action + test đồng bộ (`D-503` Q3) |
| R5 | Consumer `SAL-003` lỡ ETO (thông báo, phát trước khi consumer tồn tại) | đường bắt kịp bắt buộc ở `SAL-003` (`D-515` (2)(iii)); hôm nay 0 ETO thật (`0107`) |

Điểm chặn release (không chặn code): R3-2 sandbox + OTP; TTL 300 s (`D-116`); `D-511` trước `dong-wp`; snapshot `SAL-002`; consumer ETO `SAL-003` có đường bắt kịp; 25 P3 docreview SRS.

---

## 9. SRS-delta và câu hỏi

### 9.1 SRS-delta (BA sửa — arch **không** sửa SRS)

| # | Mục SRS | Sửa |
|---|---|---|
| S1 | `shp-001` §7.1 `ShipmentCreationFailedEto` | `FailureKind` theo `ShipmentFailureMapper`: ca §3.2 #3 (và S11) ⇒ `Transient` |
| S2 | `shp-001` §6.3 `0102`, BR-020, E2, §12 :961 | "mọi `BusinessException` của cửa mã ⇒ `0102` + `InnerErrorCode`", liệt kê thêm `Address:0002`, `0505`, `0510`; §6.5/F5/hàng `D-89`: `ICarrierAddressResolver` ✅ có, cửa mã `D-110` ⬜ |
| S3 | `shp-001` §4.2 P2, §12 Pha 2 | `WHERE Status = @expected`; §3.2 #1 thêm "có ≥ 1 attempt và" |
| S4 | `shp-001` §5.2 `ShpShipments` | G1 tên + kiểu snapshot (§4); G2 `StatusSource` `SHP-001` ghi `Command = 4` (:371); G3 `ShippingFee`/`ShippingFeeCurrency` nullable + CHECK; thêm dòng `PendingConfirmStatus` |
| S5 | `shp-001` §11 bước 3/4/8 | 5 project (`D-515` (3)); controller tường minh `src/eCommerce.HttpApi` có `[UnitOfWork(isTransactional: false)]` ở action; `0101`–`0113` |
| S6 | `shp-001` §7.3 hàng "tra theo `ClientOrderCode`", A2; §6.1 factory | khả năng tra = interface tuỳ chọn `IShippingCarrierLookup`; factory thêm `TryGetLookup` (không đổi `IShippingCarrierProvider`) |
| S7 | `shp-001` §6.4 | thứ tự ưu tiên: ngưỡng chỉ ở Setting, options chỉ cấu hình hãng; `ShipmentCreateLockTtlSeconds` chưa có cơ chế (§3.7) |
| S8 | `shp-001` §12 "Hãng timeout/5xx" | phản hồi `502` (mã `0113`), bỏ "`202` hoặc" |
| S9 | `shp-002` §5.2 | G2 :352 thêm `Command=4` + nghĩa; §3.2 guard coi `Command` là "chưa có nguồn hãng"; §7.1 miền `StatusSource`; §10 nhãn UI; G3 :362 nullable + CHECK; :366 trỏ `shp-001` §5.2; thêm dòng `CreatedAtUtc` |
| S10 | `addr-002` (F10), `sal-002` (F7 (a)), `shp-001` §6.5 hàng `D-108` | ghi cửa mã `ICarrierAddressCodeDirectory` và hợp đồng `IOrderShippingDirectory` (`eCommerce.Sales`) |
| S11 | `shp-001` §3.2 #3, §6.1 `CarrierCreateShipmentResult`, §12 | `Success` thiếu `ActualShippingFee`/`CurrencyCode` hợp lệ (hoặc phí âm) ⇒ cùng nhánh "thành công không mã": attempt `TransientFailure` + `0103`, `SubmitFailed`, NÉM **sau** commit |
| S12 | `shp-001` §6.4 `FromAddress` | thêm khoá `SchemaVersion`; chú thích "mã đơn vị của ta, dịch qua cửa mã `D-110`" thay "dữ liệu đồng bộ theo hãng"; thiếu ⇒ `0101` |
| S13 | `shp-001` §4.2 bước 4b, §12 | `0110`/`0111`/`0112` kiểm ở Pha 0 (0 `Shipment`, khớp §12 :953-954 + TC-54 (d)); bước 4b chỉ còn `0102` cho dòng do Pha 0 tạo |
| S14 | `shp-001` §6.2/§12 | `IdempotencyOutcome` `DangXuLy`/`XungDotPayload` sau `Submitting` ⇒ trả vận đơn hiện tại (`Submitting`), không NÉM; `LaPhatLai` ⇒ dùng kết quả cũ |
| S15 | `shp-001` §7.1 + `sal-003` | nợ "đường bắt kịp" cho consumer (`D-515` (2)(iii)) |
| S16 | `shp-001` §5.2 (bảng `ShpShipmentCreateAttempts`), §6.2, §3.2 #3, TC-12 (`D-517` (6), cổng G6) | §5.2: thêm cột `ProviderTrackingCode varchar(64) NULL` ("mã hãng trả ở lần gọi đó; ghi ở `Created` và `TransientFailure` S11") + CHECK `CK_ShpShipmentCreateAttempts_Created_TrackingCode` (`"Result" <> 0 OR "ProviderTrackingCode" IS NOT NULL`); §6.2: `ShipmentCreateAttemptDto` thêm `ProviderTrackingCode` (additive); §3.2 #3 một câu: "mã hãng trả ở nhánh thiếu/sai phí được lưu ở attempt, **không** gán `ShpShipments.ProviderTrackingCode` (chỉ gán khi `Created`); mã rỗng/khoảng trắng/> 64 ký tự ⇒ coi như không mã, không cắt"; TC-12 mở rộng biến thể "có mã, thiếu phí" (⇒ `TransientFailure`/`0103`, attempt có mã, `Shipment.ProviderTrackingCode = null`, `SubmitFailed`) + mã 65 ký tự ⇒ `null` |
| S17 | `shp-001` §3.2 #9 (:211), §5.2 `Result` (:396), §6.1 `CarrierCreateShipmentResult.AlreadyExisted` (:552), §12 A1 (:969), TC-06 (:1064) (docreview arch #25) | A1 :969: bỏ "tra lại vận đơn" (GHN không có API tra — R3-2); "đã tồn tại" ⇒ `Created` + attempt `DuplicateIgnored` (lưu mã hãng) + `200` **chỉ khi** hãng trả đủ mã + phí + tiền tệ hợp lệ; thiếu bất kỳ ⇒ cùng nhánh S11 (`TransientFailure` + `0103`, `SubmitFailed`, mã nếu có chỉ vào attempt, NÉM sau commit) — **không** `Created` thiếu phí (`CK_ShpShipments_PhiKhiCoTrangThaiHang`); §3.2 #9 :211 "dùng lại kết quả" thêm cùng điều kiện; §5.2 :396 `None`/`AlreadyExisted` ⇒ `DuplicateIgnored` chỉ khi đủ mã + phí; §6.1 :552 chú thích "`AlreadyExisted` xét trước `Success` — adapter không cần đặt `Success = true`"; TC-06 :1064 tách ba biến thể: có mã + phí ⇒ `Status = Created`, attempt `DuplicateIgnored` có mã, metric tăng · có mã, thiếu phí ⇒ `SubmitFailed`, attempt `TransientFailure` có mã, `0103`, metric tăng · thiếu mã ⇒ `SubmitFailed`, attempt `TransientFailure` mã `null`, `0103`, metric tăng. **0** đổi schema/CHECK ⇒ không phải cổng `migrations add`; nên áp cùng lượt BA của G6 |
| S18 | `shp-001` BR-026, §1 E3, §3.2 #4, §6.3, §12, TC-61 | `Rejected` không bao giờ mang mã vận đơn hãng; adapter trả `Business`/`Configuration` KÈM mã hợp lệ ⇒ `TransientFailure` + `0103` + `EtoKind = Transient`, giữ mã, KHÔNG `Generation + 1` (`D-109` (4)); `Transient` có mã ⇒ giữ mã; TC-61 (iv) `Business` + `0102` + `GHN1` ⇒ `TransientFailure`/`0103`, attempt có mã (D-518) |
| S19 | `shp-001` §6.1 (hàng "Khung gọi hãng"), §7.3 "Adapter GHN — khung gọi", TC-21 (as-built `W20-2e`; BA đã áp ở v0.5.10) | Khung gọi GHN: **typed `HttpClient`** tên `ghn` do Host đăng ký (`AddHttpClient<GhnCarrierProvider>("ghn")`, `eCommerceHttpApiHostModule.cs:299`), **không** `IHttpClientFactory` (module không có gói `Microsoft.Extensions.Http`), 0 gói mới; Host không đặt `HttpClient.Timeout`, timeout từng lời gọi do adapter áp từ Setting `CallTimeoutSeconds`; `MaxRetries` = số lần **thử lại** ⇒ tối đa `MaxRetries + 1` lời gọi (TC-21: 3 lần thử lại = 4 lời gọi) — arch §3.4 |
| S20 | `shp-001` §6.1 khối `CarrierLookupResult` (as-built `W20-2e`; BA đã áp ở v0.5.10) | Khai hình dạng `CarrierLookupResult` (8 thuộc tính chỉ đọc, constructor 8 tham số, `NotFound`/`Existing`/`Failure`) + bất biến khuôn `D-129` ở constructor; chưa người dùng thật (GHN không cài `IShippingCarrierLookup`, R3-2) — arch §3.4 |
| S21 | `shp-001` §6.3 dòng `0101`/`0103`/`0113`, §7.3 bảng ánh xạ HTTP adapter GHN (as-built `W20-2e`; BA đã áp ở v0.5.10) | Ánh xạ HTTP → kết quả adapter GHN: `401`/`403` ⇒ `Configuration` + `0101`; `408`/`429`/`5xx`/mã `< 400` không phải 2xx thành công/timeout/lỗi mạng/2xx JSON hỏng/tính phí thiếu-âm phí ⇒ `Transient` + `0113`; `4xx` còn lại ⇒ `Business` + `0103` ở tính phí, tạo **và huỷ**; thiếu khối `Providers:ghn` ⇒ `0101` mọi chế độ, kiểm đủ cấu hình **chỉ** ở đường thật (mô phỏng không cần credential); `Enabled` do tầng app dùng cùng `ShpCarriers.IsEnabled`; dấu hiệu trùng `client_order_code` là giả định R3-2 — arch §3.4 |
| S22 | `shp-001` §6.3 dòng `0103`, §7.3, §6.1 S20, §14 TC-70, §15.1 Q23/Q24 (`D-519`; BA đã áp ở v0.5.11) | **Q23 `Closed (D-519)`:** `0103` = "hãng từ chối **yêu cầu**" (tính phí / tạo / huỷ), giữ giá trị/tên hằng `CarrierRejected`/HTTP `400`, 0 mã mới; thông điệp `Hãng vận chuyển từ chối yêu cầu: {reason}.`; TC-70 (`qa` `2f`); XML doc `ShippingHubErrorCodes.cs:18` (`be` `2f`). **Q24 `Deferred (D-519)`:** không thêm kiểm vào constructor `CarrierLookupResult`; người dùng đầu tiên phân loại `Found = true` bằng một hàm thuần khuôn S11/`D-517` — arch §3.4, §3.7, §7 |

### 9.2 Câu hỏi đã đóng

| Mã | Đóng bởi | Kết luận áp vào tài liệu |
|---|---|---|
| `SHP-001-AQ1` | `D-514` | dựng `IOrderShippingDirectory` ở `W20-2b`, namespace `eCommerce.Sales`, kiểm kiểu dùng — §2 B2, §3.3 |
| `SHP-001-AQ2` | `D-110` (1) | interface riêng `ICarrierAddressCodeDirectory` ở `Address.Application.Contracts` (không thêm method vào `ICarrierAddressResolver` — `D-232`) — §3.2 |
| `SHP-001-AQ3` | `D-515` (1) | ngoại lệ Messaging chỉ `eCommerce.Messaging.Idempotency` + điều kiện UoW ở action controller — §2 B2, §3.1 |
| `SHP-001-AQ4` | `D-515` (2) | ETO thông báo, test marker + ánh xạ trường→cột, kiểm đủ trường ở `ShipmentFailureMapper` — §3.5, §3.6 |
| `SHP-001-AQ5` | `D-516` (1) | F2/F7/F8/F11 đã đạt; cổng G1–G5 — §4.1 |
| `SHP-001-AQ6` | `D-516` (2) | `StatusSource NOT NULL` + `Command = 4` — §4, §5 |
| `SHP-001-AQ7` | `D-515` (3) | 5 project, `Domain.Shared` — §2 |
| `SHP-001-AQ8` | `D-517` | (c): mã hãng ca S11 ghi **chỉ** vào cột mới `ShpShipmentCreateAttempts.ProviderTrackingCode`, `ShpShipments.ProviderTrackingCode` chỉ gán khi `Created`; mapper giữ mã mọi nhánh, mã rỗng/> 64 ⇒ không mã (không cắt); DTO attempt additive, ETO không đổi — §3.1, §3.5, §3.6, §4, §5.1 bước 7, §8 R6, §9.1 S16 |

### 9.3 Câu hỏi mở (ORCH gửi decider)

| Mã | Câu | Khuyến nghị |
|---|---|---|
| ~~`SHP-001-AQ8`~~ | **ĐÃ ĐÓNG bởi `D-517`** (TẠM CHỐT, DEC 13/12/2026) — chọn (c), biến thể của (a): ghi mã ở dòng attempt append-only, **không** ghi `ShpShipments` (§9.2). | — |

Không còn câu hỏi mở. Nợ còn lại (không phải câu hỏi của lượt này): R6 — job thử lại khi attempt trước đã có mã, chờ `D-xx` riêng sau Q3/R3-2 (§8).

Câu hỏi SRS phát sinh ở lát `W20-2e` (không phải `AQ` của arch, ghi để truy vết): **Q23** `Closed (D-519)` — `0103` = "từ chối yêu cầu" (§3.7, S22); **Q24** `Deferred (D-519)` — ràng buộc hàm thuần phân loại `Found = true` cho người dùng đầu tiên, điều kiện mở lại ở §3.4 (SRS §15.1). Nợ có chủ của lát `2f`: §7 (bốn mục).

---

## 10. Tự kiểm

- Mọi bảng ghi module chủ `ShippingHub`; mọi hợp đồng mới có bên gọi thật (§3.2 → `ShipmentRequestBuilder`; §3.3 → `ShipmentAppService`; §3.1 → FE/controller; §3.4 → app service/job). **Ngoại lệ ghi rõ:** `IShippingCarrierLookup`/`CarrierLookupResult` hôm nay **0** bên gọi thật (GHN không cài, chỉ test) — giữ vì SRS §6.1 đã khai và `TryGetLookup` trả kiểu này; người dùng đầu tiên bị ràng buộc bởi Q24 `D-519` (§3.4).
- Mọi thay đổi schema có kế hoạch + đường lùi (§4.1); hướng phụ thuộc một chiều (§2), 0 vi phạm mới, 2 ngoại lệ có chủ kiểm bằng test kiểu dùng.
- Không NÉM **trước khi commit Pha 3** sau `Submitting` (trừ `0105` khi dòng đã rời `Submitting` — 0 dòng ở `WHERE Status = Submitting`, người khác đã chuyển trạng thái); `0103` (gồm nhánh `AlreadyExisted` (b)) chỉ NÉM **sau** commit (§3.5, §3.6, §5.1 bước 6–7); 0 `Shipment` khi lỗi dữ liệu đơn (§5.1 bước 0).
- Mọi tên index ≤ 63 ký tự (độ dài ghi trong bảng §4).
- Mọi tên CHECK mới ≤ 63 ký tự (`CK_ShpShipmentCreateAttempts_Created_TrackingCode` = 49).
- Câu hỏi AQ1–AQ8 đóng bằng `D-110`/`D-514`/`D-515`/`D-516`/`D-517` (§9.2); 0 câu mở; nợ R6 chờ `D-xx` riêng (§8). Q23/Q24 của SRS xử lý bằng `D-519` (§9.3). Chỗ "chưa đo": TTL khoá ABP 10.7 (§3.7); thứ tự đăng ký DI `GhnCarrierProvider` module ↔ Host (§7 nợ `2f` (2) — probe khởi động Host); trần 100 s mặc định của `HttpClient` khi `CallTimeoutSeconds > 100` (§3.4, chưa có ca test). **Đã đo ở `2e`:** retry là vòng tay + `TimeProvider`, **0** gói NuGet mới (không Polly) — bỏ khỏi danh sách "chưa đo".
- Vòng 4 (N238): mọi `file:dòng` mới ở §3.4/§3.5/§3.7/§7 đọc trực tiếp từ code `2e` (`codegraph_explore` + `Read`). Số dòng `eCommerceHttpApiHostModule.cs` ở §1.1/§3.1/§3.7 cũ (`:101`, `:247`, `:510-533`, `:556-570`) đo ở N233, **trước** khi `2c`/`2e` thêm dòng vào Host — nay lệch vài dòng (đo N238: `TransactionBehavior` `:103`, `KeyPrefix` `:249`, map Loyalty `:520-535`, `ConventionalControllers` `:548-578`); nội dung không đổi, BE đo lại trước khi dựa vào.
- Vòng 5 (N240, `2f-2`): §1.1/§3.1/§3.7 đã sửa sang số dòng đo lại bằng `codegraph_explore` + `Read` (`:103`, `:249`, map Loyalty `:520-535`, map Shipping `:537-552`, `ConventionalControllers` `:563-603`); thứ tự DI `GhnCarrierProvider` có kết luận suy từ mã nhưng vẫn **chưa đo runtime** (§7 nợ 2).
- Vòng 6 (N240, `2f-2`, `D-525`): mọi chỗ nhắc tiền tố route của `ShipmentController` (§1.2, §2, §3.1, §7) đã sang `api/v1/shipping`; chỗ còn chữ `api/app/shipping` chỉ là giá trị **cũ** ghi kèm để truy vết/lùi. `ShipmentController.cs:21` là dòng `[Route(...)]` (đo `Read` N240, trước khi `be` đổi tiền tố — số dòng không đổi vì chỉ sửa chuỗi). 0 đổi schema, 0 hợp đồng DTO mới.

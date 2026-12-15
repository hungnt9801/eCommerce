# Triển khai `SHP-001` — adapter GHN, tính phí/tạo/huỷ vận đơn (module `ShippingHub`: hãng, vận đơn, nhật ký gọi hãng, bảng giá, job thử lại)

> Phiên `N245` (hàng `W20-5`, `dong-wp` đóng WP-20) · nhánh `feat/gd3-wp20-ghn` → `tich-hop/gd3-2` · 14/12/2026.
> **Cập nhật phiên `N263`** (hàng `W20-p5`, `dong-wp` WP-20, nhánh `feat/gd3-wp20-va-d511`) · 16/12/2026: thêm phần thay đổi `W20-p` (commit code `1abef33b`, `D-511` (b) → (a′) theo `D-555` ①, `D-559`) —
> xem §1.0, §4 (hàng "`W20-p`"), §5 (số đo `N262`), "Kiểm sau triển khai". Các số đo/commit ở phần còn lại của tài liệu là của `N245` (nhánh `feat/gd3-wp20-ghn`) trừ khi ghi khác.
> Quyết định liên quan: `D-108`…`D-110`, `D-116`, `D-129`…`D-131`, `D-141`, `D-511`, `D-513`…`D-532`, `D-555`, `D-559` (nhất là `D-511`, `D-513`, `D-514`, `D-526`, `D-531`, `D-532`, `D-555`, `D-559`).
> Tài liệu này chỉ mô tả **vận hành**; thiết kế nằm ở `docs/features/shipping/SHP-001-arch.md`, hợp đồng ở
> `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (SRS v0.5.26; bản `N245` ghi v0.5.20).

⛔ **KHÔNG release ra môi trường có dữ liệu khách thật / không bật gọi GHN thật** khi còn các điểm chặn ở §1.1: API production GHN bị cấm (M5), sandbox GHN + OTP
chưa có (R3-2), đơn thật chưa có snapshot giao hàng (`0107`), `D-531`/`D-532` còn TẠM CHỐT, và `rev` PASS **nhưng chưa đọc hết** diff.
(`D-511` đã được **người chốt (a′)** ở `D-555` ① và code đã chuyển ở `W20-p` — không còn là điểm chặn; xem R4.)
Merge `tich-hop/gd3-2` → `main` chỉ khi có biên bản **người ký** (cổng `MergeMain`/`PrGop` của `SHP-001` đỏ tới khi người ký — `D-513` điều kiện (7); dòng 4 của
`docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md`). Tài liệu này **ghi lại** các điểm chặn, `ops` **không** tự giải quyết.

## 1. Phạm vi

### 1.0. Thay đổi `W20-p` (phiên `N262`, commit code `1abef33b`) — `D-511` (b) → (a′), `D-555` ①, `D-559`

Thay đổi **hành vi** thuần code, đo từ `git show --stat 1abef33b`: 2 tệp nguồn (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs` +
`modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitRetryJob.cs`) + test + `docs/tests/SHP-001-testplan.md`. **0 migration, 0 cột, 0 enum, 0 metric, 0 biến cấu hình/Setting mới**, không đổi chữ ký công khai.
Điểm chỉnh (đối chiếu code thật `ShipmentAttempts.cs`/`ShipmentSubmitRetryJob.cs:263-281` và SRS v0.5.26 §3.2 #1/#5, §12, BR-SHP-001-028):

| Hàm / nơi | Trước (b) | Sau (a′) |
|---|---|---|
| `ShipmentAttempts.JobDuocNhat` (vị từ chọn của job, SRS §3.2 #5) | `Status == SubmitFailed && SubmitAttemptCount < max` | thêm `&& !ChacChanHangChuaTao(attempts)` — vận đơn có **≥ 1 attempt và mọi** attempt `Rejected` **không** được job nhặt (dưới trần cũng không). `Draft` vẫn không bao giờ được nhặt (Q15 `D-114`) |
| `ShipmentAttempts.SubmitFailedLaHapThu` (vế "`SubmitFailed` là hấp thụ" của guard §3.2 #1) | `vuotTran && (ChacChanHangChuaTao(attempts) \|\| traHangXacNhanKhongCo)` — toàn `Rejected` chỉ được tạo lại **sau** khi vượt trần | `ChacChanHangChuaTao(attempts) \|\| (vuotTran && traHangXacNhanKhongCo)` — toàn `Rejected` ⇒ cho tạo lại `Generation + 1` **bất kể trần**; còn lại chỉ khi vượt trần **và** hãng xác nhận không có (`false` khi không có `IShippingCarrierLookup` — GHN hôm nay) ⇒ nếu không thì NÉM `0108` |
| `ShipmentSubmitRetryJob.XuLyDongAsync` — nhánh log "không nhặt" (`D-559`) | một nhánh: `Warning` `[SHP-RETRY-VUOT-TRAN]` + `0104` cho mọi vận đơn bị bỏ qua | **tách**: vận đơn toàn `Rejected` ⇒ `Information` `[SHP-RETRY-TOAN-REJECTED]`, **không** mã `0104`, không cảnh báo, rồi `continue`; còn lại (đã vượt trần, lịch sử có attempt khác `Rejected`) ⇒ giữ nguyên `Warning` `[SHP-RETRY-VUOT-TRAN]` + `0104` |

Hệ quả vận hành:

- Job thử lại **không** còn gọi hãng cho đơn lỗi tất định (mọi lần gọi đều bị hãng từ chối): 0 lời gọi hãng, 0 đọc đơn, 0 cửa mã địa chỉ, `SubmitAttemptCount` không đổi mỗi nhịp; dòng ấy chờ người dùng **tạo lại** (`Generation + 1`, ngay cả dưới trần).
  Lịch sử lẫn `TransientFailure` **không** bao giờ thành "toàn `Rejected`" ⇒ vẫn được job nhặt dưới trần (BR-028, TC-98) và vẫn chịu rủi ro R6 (vận đơn thứ hai thật) như trước.
- Log nhánh "không nhặt" lặp **mỗi nhịp** (mặc định 300 s) cho từng vận đơn toàn `Rejected` — mức `Information`, không phải tín hiệu cảnh báo; **đừng** đặt báo động trên `0104` cho các dòng này (đã không còn phát).
- Dữ liệu ghi dưới (a′) **không đổi hình dạng** (không cột/enum mới) ⇒ hợp lệ khi đọc bằng code (b) (xem §4, hàng "`W20-p`").
- Cấu hình/Setting không đổi: `MaxSubmitAttempts` vẫn là trần của job và của nhánh "vượt trần" (§2.2).

### 1.0a. Phạm vi tổng của WP-20 (số đo `N245`)

- Nhánh/PR: `feat/gd3-wp20-ghn` (HEAD `cfea0f61` lúc viết, **61** commit trên `origin/tich-hop/gd3-2` đang ở `839081f5`) → `tich-hop/gd3-2`
  (chuỗi GĐ3, `D-216`, chỉ fast-forward; **không** mở PR mỗi phiên). Production chỉ nhận qua PR tích hợp `tich-hop/gd3-2` → `main` — **chưa** được phép.
- Phần mã được triển khai (module `ShippingHub`, `SHP-001`), đo bằng `git diff --shortstat origin/tich-hop/gd3-2...HEAD -- <vùng>` tại `cfea0f61`:
  - **BE** (`modules/ src/ shared/`): 86 tệp, +21.043/−2 (gồm `Designer`/`ModelSnapshot` của migration). Module gồm **5** project
    `modules/ShippingHub/eCommerce.ShippingHub.{Domain.Shared,Domain,Application.Contracts,Application,EntityFrameworkCore}`; lớp HTTP **không** nằm trong
    module mà ở `src/eCommerce.HttpApi/Controllers/ShipmentController.cs`. Gồm: hãng (`ShpCarrier`), dịch vụ + bảng giá ước tính (`ShpShippingService`, `ShpShippingRate`),
    vận đơn (`Shipment`, máy trạng thái ném lỗi `0105`), nhật ký gọi hãng append-only (`ShipmentCreateAttempt`), cổng adapter + `GhnCarrierProvider` (mô phỏng + đường thật
    sau `GhnPayloadMapper`), tạo vận đơn 3 pha dưới khoá `shipment-create` (`ShipmentSubmitPipeline`), huỷ dưới khoá + đọc lại (`D-532` #3), ước tính phí (cache → hãng),
    `ShipmentSubmitRetryWorker` + `ShipmentSubmitRetryJob` (thử lại `SubmitFailed` **trừ** vận đơn mọi attempt `Rejected` — (a′), `W20-p`, §1.0; quét `Submitting` mồ côi), 3 counter + 1 gauge, 3 ETO thông báo
    (`INotificationEvent`, qua outbox của ABP; consumer `SAL-003` chưa có).
  - **Chạm module khác (additive)**: `Address` (`CarrierAddressCodeDirectory` — cửa mã địa chỉ theo hãng, `D-110`) và `Sales` (`IOrderShippingDirectory` + `OrderShippingDirectory`,
    **chỉ đọc**, `Delivery = null` luôn — `D-514`).
  - **Host/DbMigrator**: `eCommerceHttpApiHostModule.cs` thêm `ShippingHubApplicationModule` vào `[DependsOn]`, `Configure<ShippingHubOptions>(section "ShippingHub")`,
    typed `HttpClient` tên `ghn`, và map 13 mã `eCommerce:Shipping:0101`…`0113` sang HTTP (không map ⇒ ABP trả `403`);
    `src/eCommerce.DbMigrator/ShippingCarrierDataSeedContributor.cs` (seed hãng `ghn`, **tắt sẵn**, chỉ host).
  - **FE** (`apps/ packages/`): 24 tệp, +5.902/−1.735 (phần lớn là snapshot `packages/api-client/openapi.v1.json` + `schema.d.ts`: **hợp đồng OpenAPI `v1` đổi, thêm 10 path / 11 thao tác**
    `/api/v1/shipping/**`; trước WP là 0). Màn hãng + bảng giá ở `apps/admin-web/app/[business]/shipping/carriers/` và `apps/admin-web/app/[business]/shipping/rates/`,
    tab vận đơn ở trang chi tiết đơn `apps/admin-web/app/[business]/order/manage/[id]/page.tsx`, thành phần ở `apps/admin-web/components/shipping/`.
  - **Test** (`test/`): 36 tệp, +10.775/−8 (gồm `test/eCommerce.IntegrationTests/Assets/schema.sql` sinh lại cho migration).
  - Điểm vào chính: `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs` · `ShipmentSubmitPipeline.cs` · `ShipmentSubmitRetryJob.cs` ·
    `ShipmentSubmitRetryWorker.cs` · `Carriers/Ghn/GhnCarrierProvider.cs` · `ShippingHubApplicationModule.cs` · `ShippingHubOptions.cs` ·
    `src/eCommerce.HttpApi/Controllers/ShipmentController.cs`.
- **Endpoint** (đo từ `ShipmentController.cs`, `[Route("api/v1/shipping")]`, `[Authorize]` cấp class, mỗi action thêm `[Authorize(<quyền>)]`, 0 `[AllowAnonymous]`) — **11 thao tác**:

  | Route | Quyền |
  |---|---|
  | `POST orders/{orderId}/shipments` (tạo, idempotent) | `Shipping.Shipments.Create` |
  | `POST shipments/{id}/cancel` (body `reason` bắt buộc ≤ 500) | `Shipping.Shipments.Cancel` |
  | `GET shipments/{id}` · `GET shipments` · `GET shipments/{id}/create-attempts` | `Shipping.Shipments.View` |
  | `POST shipments/estimate-order-fee` · `POST shipments/estimate-cart-fee` | `Shipping.Shipments.Estimate` |
  | `GET carriers` | `Shipping.Carriers.View` |
  | `PUT carriers` (bật/tắt hãng, mô hình địa chỉ — audit) | `Shipping.Carriers.Manage` |
  | `GET rates` | `Shipping.Rates.View` |
  | `POST rates/import` (idempotent theo nội dung) | `Shipping.Rates.Manage` |

  `ShipmentAppService` gắn `[RemoteService(IsEnabled = false)]` ⇒ **không** có route ABP conventional `/api/app/shipping/**` (một bề mặt duy nhất — `D-525`). Hai action `POST` tạo/huỷ có
  `[UnitOfWork(isTransactional: false)]` ở **cả** controller và app service (nếu thiếu, lời gọi hãng nằm trong transaction mở suốt — `D-503` Q3, `D-515`).
  Quyền định nghĩa ở `src/eCommerce.Domain.Shared/eCommerceConsts.cs` (`Permissions.Shipping`, **8** quyền lá) **và** `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs`.
  Cấp quyền cho vai vận hành là việc của người quản trị hệ thống sau triển khai, không nằm trong migration.
- **Migration: 1**, EF sinh, expand-only, có `.Designer.cs` (`git diff --name-only origin/tich-hop/gd3-2...HEAD -- src/eCommerce.EntityFrameworkCore/Migrations` ⇒ đúng 3 tệp: `.cs`, `.Designer.cs`, `eCommerceDbContextModelSnapshot.cs`):

  | # | Migration | Nội dung | Ghi chú |
  |---|---|---|---|
  | 1 | `src/eCommerce.EntityFrameworkCore/Migrations/20261213021124_Added_ShippingHub_CarriersAndShipments.cs` (commit `77b00af8`) | `CreateTable` ×5 · 11 `CHECK` · 8 unique `NULLS NOT DISTINCT` (annotation `Npgsql:NullsDistinct = false`; 2 trong đó có `WHERE`) · 6 index thường (1 có `WHERE`) · 3 index khoá ngoại · 3 FK. **0** `migrationBuilder.Sql`, **0** trigger/function, **0** `EXCLUDE`, **0** extension | Đã áp DB dev ở `N236` sau `pg_dump`; **CẤM sửa** (M4). `Down()` = `DropTable` ×5 |

  Bảng: `ShpCarriers` · `ShpShippingServices` · `ShpShippingRates` · `ShpShipments` · `ShpShipmentCreateAttempts`. `CHECK` theo bảng: `ShpShipments` 8
  (`BR004` · `ClientOrderCode` · `CodCurrency` · `Created_TrackingCode` · `Generation` · `PhiKhiCoTrangThaiHang` · `ShippingFeeCurrency` · `TienKhongAm`) · `ShpShipmentCreateAttempts` 3
  (`AttemptNo` · `Created_TrackingCode` · `PayloadHash`) (tổng **11**). Không `ALTER`/`DROP` bảng cũ, không backfill (0 vận đơn production). Bảng nhật ký gọi hãng **không** có
  trigger append-only (khác `LoyLedgerEntries`) — append-only do mã (không có đường sửa/xoá), không do DB.
  Seed: `DbMigrator` chèn **một** dòng `ShpCarriers` `ghn` (`IsEnabled = false`, `AddressModel = TwoLevel`, `ConfigKey = "ghn"`, `TenantId = NULL`), idempotent theo `(TenantId, ProviderCode)`.
- Tệp **dùng chung bị chạm**: `eCommerce.slnx` (thêm thư mục `/modules/ShippingHub/` + 5 project) ⇒ **không** merge song song với luồng khác cũng sửa `eCommerce.slnx` (K-10/O7).
  **Không** đụng `Directory.Packages.props` · `pnpm-lock.yaml` · `.github/**` · `docker-compose.yml` · Dockerfile · `tools/**` (đã kiểm `git diff --name-only origin/tich-hop/gd3-2...HEAD`
  lọc các đường dẫn này ⇒ chỉ ra `eCommerce.slnx`). Không có `ProjectReference` mới ngoài hai ngoại lệ có tên của `D-515` (`ShippingHub.Application → Messaging.Domain`, chỉ namespace `Idempotency`).
- Có thay đổi FE và hợp đồng OpenAPI `v1` ⇒ thứ tự **merge BE trước, FE sau** (xem §3).
- Liên kết: SRS `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` · thiết kế `docs/features/shipping/SHP-001-arch.md` · testplan `docs/tests/SHP-001-testplan.md` ·
  review `docs/reviews/SHP-001-review.md` · biên bản phiên `docs/nhanh/handover-n235.md`, `handover-n237.md`…`handover-n244.md` (phiên `N236` áp migration không có handover riêng — xem `handover-n237.md` §3).

### 1.1. Điểm chặn release (ghi lại, **không** tự giải quyết ở đây)

| # | Điểm chặn | Nguồn | Trạng thái | Chủ |
|---|---|---|---|---|
| R1 | **API production GHN bị cấm** (M5, `CLAUDE.md` §5). Adapter chạy HTTP giả lập; tên trường/header/path/`reason` huỷ trong `GhnPayloadMapper` và `FeePath`/`CreatePath`/`CancelPath` là **giả định chưa kiểm chứng**, không điền bằng suy đoán. | `D-513` (2)(3), `SHP-001-arch` §8 R1 | **Chặn bật `EnableLiveCalls`** | người |
| R2 | **Sandbox GHN + OTP (R3-2) do người cấp** — chưa có. `reason` huỷ gửi **nguyên văn** cho GHN chưa xác minh GHN có nhận/hiển thị (SRS §15.2 F14). Token GHN do người cấp, **KHÔNG** commit. | `D-513` (2); `handover-n239.md` §5 #5; `handover-n244.md` §5 #10 | **Chặn release** | người |
| R3 | **Chưa dùng được với đơn thật**: hôm nay `Order` chưa có snapshot giao hàng ⇒ `IOrderShippingDirectory.Delivery = null` luôn (`modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs`) ⇒ mọi đơn thật ném `eCommerce:Shipping:0107`. Tới khi `WEB-003`/`SAL-002` có snapshot thì tính năng tạo vận đơn không có đường chạy thật. | `D-514`; arch §8 R2 | **Chặn release** (không chặn code) | chủ `SAL-002`/`WEB-003` |
| R4 | ~~`D-511` (Q21) ĐỀ XUẤT — chờ người~~ **ĐÃ GIẢI QUYẾT**: người chốt **(a′)** ở `D-555` ①; code chuyển ở `W20-p` (commit `1abef33b`, §1.0), test (b) đã lật (`TC73_D511_a_*`, TC-95…98), `D-559` tách nhãn log. Còn lại: `Q21` phần **R3-5** (chặn release theo `D-468`/`D-555` ③) vẫn chờ người. | `D-511`, `D-555` ①, `D-559`; `handover-n262.md` | Đã chốt/đã code (W20-p); R3-5 còn chờ | người (R3-5) |
| R5 | **`D-531` và `D-532` TẠM CHỐT** (DEC), nằm ở `docs/agents/hang-doi-xem-lai.md`; `D-532` có `reviewBefore = release` cho #1 (nợ E8) và runbook #4 (cờ `AllowSimulation`). `D-520`…`D-530` cũng là quyết định tạm của DEC trong cùng hàng đợi. | `handover-n244.md` §4 | Chờ người xem lại | người |
| R6 | **Rủi ro vận đơn thứ hai thật** (arch §8 R3/R6): GHN có chống trùng `client_order_code` hay không (Q3) **chưa xác minh** và adapter không có API tra; job thử lại `SubmitFailed` với **cùng** `ClientOrderCode` kể cả khi attempt trước đã có mã hãng (S11) ⇒ có thể sinh vận đơn thứ hai + phí ship. Cần dòng `D-xx` riêng trước release.
(Sau `W20-p` (a′), job **không** nhặt vận đơn toàn `Rejected`; lịch sử lẫn `TransientFailure` vẫn được nhặt dưới trần ⇒ R6 **còn nguyên** cho nhóm này — rev `W20-p` T3: không có đường mới sinh hai vận đơn thật.) | arch §8 R3, R6; `D-517` (5) | **Chặn release** | người/`decider` |
| R7 | **TTL cache ước tính phí 300 s** (`D-116`, Setting `ShippingHub.FeeEstimateCacheTtlSeconds`) xem lại trước release. | `D-513` (4); arch §8 | Chờ người | người |
| R8 | **`rev` PASS nhưng KHÔNG đọc hết** (ghi đúng trong `docs/reviews/SHP-001-review.md`): thân `ShipmentFeeEstimator`, `ShippingCatalogService`, `ShipmentEtoFactory`, `CarrierAddressCodeDirectory`; FE `shipping/*` (trang), `messages/*.json`, `lib/shipping-catalog.ts`; thân các ca `ShippingHubD532HostTests.cs`, `shp001-w20-3.test.ts`, test host `Lat2f2`/`Lat2h`. Diff WP ≈ 42,5k dòng / 174 tệp. Đây là **nợ review**, **không** được coi là đã review. | `handover-n244.md` §5 #1 | Chờ `rev`/người ở PR cuối chuỗi | `rev`/người |
| R9 | Merge `main`: cổng `MergeMain`/`PrGop` đỏ cho `SHP-001` tới khi người ký biên bản; tạm duyệt `D-513` gắn bản SRS v0.5.7 là **tạm duyệt trên nhánh**, không phải biên bản người. | `D-513` (7) | Chờ người ký | người |

> Ngoài WP-20 nhưng liên quan: `SHP-002` (webhook trạng thái — WP-21; mọi cửa ghi `Shipment` đang `Created` phải lấy **cùng** khoá `shipment-create`, `D-532` #3), `SHP-003` (COD thu hộ), `SHP-004` (GHTK),
> `SAL-003` (consumer 3 ETO `Shipment*` — cần đường bắt kịp, `D-515` (2)(iii)). Là **nợ có chủ**, không chặn release riêng của `SHP-001`.

### 1.2. Nợ trước merge `main` / release

`rev` vòng 2: `VERDICT: PASS`, P1 = 0, P2 = 0, P3 = 7 (xem `docs/reviews/SHP-001-review.md`). Các nợ **không chặn merge**; ghi để không mất.

| # | Nợ | Chủ | Hạn |
|---|---|---|---|
| 1 | **E8/ADR-04 là nợ có chủ** (`D-532` #1, SRS Q29): Pha 1 luôn ghi `estimatedShippingFee = null` ⇒ metric `shipping_fee_discrepancy_total` và badge E8 chỉ chạy với `Shipment` có ước tính **gieo sẵn**; tạo mới từ đầu thì không bao giờ có số. Mở lại khi có snapshot phí đã hiển thị (`WEB-003`/`SAL-002`) hoặc luồng admin "ước tính trước khi tạo". | `ba` → `be`/`qa` | Khi có nguồn ước tính |
| 2 | **Huỷ vận đơn `Created`**: chạy dưới khoá `shipment-create` + đọc lại; nhánh "hãng ĐÃ huỷ, ghi DB thất bại" ⇒ log `Error` + `WithData("carrierCancelled", true)` (`D-532` #3). **FE chưa đọc `data.carrierCancelled`** (P3 #9) ⇒ người dùng thấy `0105` chung trong khi hãng đã huỷ thật và có thể bấm huỷ lại (sẽ ra `0103`); vận hành chỉ biết qua log `Error` "cần đối soát tay". TC-90 chưa assert dòng log (P3 #10). | `fe` / `qa` | Trước release |
| 3 | P3 #8 — Pha 0 không kiểm cờ mô phỏng/live: hãng `Enabled = true` mà cả `EnableLiveCalls` lẫn `AllowSimulation` đều tắt ⇒ mỗi lần tạo sinh một `Shipment` đi `Draft → Submitting → SubmitFailed` với attempt `Rejected`/`0101`. | `be` | Trước release |
| 4 | P3 #2 so `!=` `decimal` ở `ShipmentAppService.cs` (~:191) và `ShipmentSubmitRetryJob.cs` (~:417), lặp 2 nơi; #5 adapter tự retry lời gọi tạo khi `Transient` (có thể báo trùng không kèm mã ⇒ lặp tới `0108`); #6 test tham chiếu project Exe `eCommerce.DbMigrator`; #7 job lấy `Items` từ dòng hàng **hiện tại** của đơn. | `be` | Sau pilot |
| 5 | `D-526`: ước tính phí **chưa** tra bảng giá nội bộ `ShpShippingRates` (không bịa công thức); bảng giá chỉ đọc/nhập/hiển thị. Cần biểu phí GHN thật (R3-2). Định dạng CSV nhập bảng giá do FE tự chọn, chưa có xác nhận của người/hãng. | `ba`/người | Trước khi muốn ước tính "0 lời gọi hãng" |
| 6 | **e2e/visual tab Vận đơn hoãn có chủ** — thiếu fixture đơn có snapshot giao hàng (đơn thật ném `0107`); ảnh visual phải sinh trên Linux. Phủ thay thế: Vitest `D-531` ⑥ + `ShippingHubLat2f2HostTests` + `ShippingHubD532HostTests`. | `ops` | Sau khi `WEB-003` có snapshot |
| 7 | **Playwright `reuseExistingServer: true`**: Host chạy từ binary cũ sẽ không có `AllowSimulation` ⇒ khởi động lại Host trước khi chạy e2e vận chuyển. | `ops`/`qa` | Mỗi lần chạy e2e |
| 8 | Integration đầy đủ sau `D-532` đã đo ở G6 (`N245`, Linux/CI): **576** ca xanh (608 s). Ca flaky `AddressNormalizationTests.TC08_BR007…` (đỏ một lần ở N243 khi suite chạy 43 phút trên Windows, xanh 2/2 chạy riêng) **không tái diễn** ở G6 nhưng **nguyên nhân vẫn chưa được chứng minh**; theo dõi nếu tái diễn. | `qa` | Theo dõi |
| 9 | **Khoá lease 30 s** của `shipment-create` chưa đo bằng `redis-cli` (`D-523` (10)); thứ tự DI `AddHttpClient<GhnCarrierProvider>("ghn")` (Host) so với `AddTransient` (module) đã có ca probe DI trong testplan nhưng **chưa khởi động Host thật** để kiểm worker/DI ngoài ma trận HTTP integration. | `qa`/`ops` | Trước bật `EnableLiveCalls` |
| 10 | **Negative control `NC-112`…`NC-117` do `qa` chạy tay** (giao thức sha256) vì `negative-control.ps1` từ chối tệp chưa commit; ORCH đã chạy lại bằng script chính thức một ca (`NC-118`). Có thể chạy lại cả sáu khi mã đã commit. `negative-control.ps1 -Testplan` chèn dòng sai chỗ với testplan chia lát (sửa script thuộc vùng `ops`, không chặn). | `ops`/`qa` | Không chặn |
| 11 | `settings` `ShippingHub.RateSyncPeriodSeconds` (mặc định 86400) **đã khai nhưng chưa có job nào đọc** (không có job đồng bộ bảng giá ở WP-20). Đổi giá trị không có tác dụng. | `be` | Khi có job đồng bộ |
| 12 | `XC-005` §5.1 thiếu 7 dòng `loyalty_*` (nợ tài liệu LOY-001). `shp-004-adapter-ghtk.md` ~:295 còn `/api/app/shipping/...` (chủ `ba` khi tới SHP-004). | `ba` | Không chặn |
| 13 | **`kiem-tat-ca.ps1` 68/70 trên Windows** (`B2` của `kiem-ngan-sach-bundle.ps1`, `Y1` của `nen-tang.ps1`) — nợ có từ `N210`; `pnpm build` Windows `EPERM symlink` (`D-335`). **Không nới cổng.** G6 chỉ lấy được trên Linux/CI (`D-447`). | `ops`/người | Theo `D-447` |
| 14 | Hook báo "thiếu khối JSON cuối" cho `ba`/`rev`/`be`/`fe`/`qa`/`arch`/`decider` dù báo cáo có khối JSON; `be` ghi tệp `test/**` ngoài vùng (ORCH đã `git restore`, diff lưu ở `artifacts/agents/`). Hook chưa chặn ghi qua `Bash` (việc của chủ `.claude/**`). | người | Ghi nhận |
| 15 | Dọn tài nguyên tạm (người tự xoá): tệp untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` (có từ trước WP-20), `artifacts/pg-dump/N236-W20-2.dump` **khi không còn cần làm đường lùi** (xem §4). | người | Sau khi merge xong |

> ⚠️ Số byte của dump trong commit `77b00af8` và `handover-n238.md` ghi **197121** là **sai** (đó là id nhóm trong cột `ls -l`, lệch cột vì tên chủ tệp có dấu cách — cùng lỗi đã gặp ở `LOY-001`).
> Tệp thật `artifacts/pg-dump/N236-W20-2.dump` = **4.047.555 byte** (đo bằng `stat`, 14/12/2026).

## 2. Cấu hình / biến môi trường

> Đã tra bằng code (`ShippingHubOptions.cs`, `ShippingHubSettingNames.cs`, `ShippingHubSettingDefinitionProvider.cs`, `ShippingHubApplicationModule.cs`, `eCommerceHttpApiHostModule.cs`,
> `GhnCarrierProvider.cs`, `ShippingCarrierDataSeedContributor.cs`): module `ShippingHub` **không** có `FeatureDefinitionProvider`/`[RequiresFeature]` ⇒ **không có feature flag** kiểu ABP.
> "Cờ" thật là: (1) dòng `ShpCarriers.IsEnabled` trong DB, (2) cấu hình hãng `ShippingHub:Providers:ghn:*` (trong đó `Enabled`, `EnableLiveCalls`, `AllowSimulation`).
> 🚨 **Worker KHÔNG có cờ bật/tắt**: `ShippingHubApplicationModule.OnApplicationInitializationAsync` đăng ký `ShipmentSubmitRetryWorker` **vô điều kiện** (khác `Loyalty:Workers:Enabled`);
> `RunOnStart = true` ⇒ chạy một nhịp ngay khi Host khởi động, rồi mỗi `SubmitRetryPeriodSeconds`. Muốn tắt hẳn phải bỏ module (xem §4). Job chỉ chạm hãng khi có vận đơn `SubmitFailed`/`Submitting`
> và hãng thật chỉ bị gọi khi `EnableLiveCalls = true`.
> Chuỗi `shipping:shipment-create:{tenant}:{orderId}`, `RetrySubmit:{tenant}:{kỳ}`… là **khoá phân tán / idempotency** do server dựng — **không** đặt vào `.env`/`appsettings`/secret store.

### 2.1. Cấu hình hãng (`IConfiguration`, section `ShippingHub`, lớp `ShippingHubProviderOptions`)

Biến môi trường = `ShippingHub__Providers__ghn__<Khoá>` (dấu `__` thay `:`; khoá không phân biệt hoa/thường). `appsettings.json` chỉ có khoá **rỗng/`false`**.

| Khoá (`ShippingHub:Providers:ghn:…`) | Biến môi trường | Mặc định (`appsettings.json`) | Khuyến nghị production/staging | Ghi chú |
|---|---|---|---|---|
| `Enabled` | `ShippingHub__Providers__ghn__Enabled` | `false` | `false` cho tới khi người quyết | Thiếu/`false` ⇒ `0101` (tạo/huỷ ném; ước tính trả mềm `200` + `failureReason` `0101` — `D-528`). Phải đi cùng `ShpCarriers.IsEnabled = true` (DB) mới qua Pha 0. |
| `AllowSimulation` | `ShippingHub__Providers__ghn__AllowSimulation` | **không có khoá ⇒ mặc định C# `false`** | **`false` — KHÔNG đặt `true`** | ⭐ `D-532` #4. Chỉ khi `EnableLiveCalls = false` **và** `AllowSimulation = true` adapter mới **mô phỏng** (mã `poc-<ClientOrderCode>`, phí 0, VND, 0 HTTP). **Mặc định cả hai tắt ⇒ mọi tạo/huỷ/ước tính ra `Configuration` + `0101`, 0 HTTP.** Chỉ `src/eCommerce.HttpApi.Host/appsettings.Development.json` bật `true`. |
| `EnableLiveCalls` | `ShippingHub__Providers__ghn__EnableLiveCalls` | `false` | `false` (R1/R2) | `true` ⇒ đường **thật** (HTTP tới `BaseUrl`). Bị cấm tới khi có sandbox + người duyệt. |
| `BaseUrl` | `ShippingHub__Providers__ghn__BaseUrl` | rỗng | **người điền** từ sandbox/hợp đồng | 🔴 Chưa có nguồn xác minh (R3-2). Thiếu/không phải URL tuyệt đối ⇒ `0101`. **Không commit.** |
| `ApiToken` | `ShippingHub__Providers__ghn__ApiToken` | rỗng | **người cấp**, qua secret store | 🔐 Secret (BR-015). Gửi bằng header, không vào query/log; thông điệp lỗi qua `CarrierFailureMessageMasker`. **Không commit, không `echo`.** |
| `ShopId` | `ShippingHub__Providers__ghn__ShopId` | rỗng | người điền | Header `ShopId`. Thiếu ⇒ `0101`. |
| `AddressModel` | `ShippingHub__Providers__ghn__AddressModel` | `TwoLevel` | `TwoLevel` (ADR-06) | Phải **tương thích** với `ShpCarriers.AddressModel` (DB, nguồn chọn số cấp); lệch ⇒ `0101` fail-closed (`D-521` (6)). |
| `FromAddress:Name` · `Phone` · `AddressLine` · `SchemaVersion` · `ProvinceCode` · `DistrictCode` · `WardCode` | `ShippingHub__Providers__ghn__FromAddress__<Khoá>` | rỗng / `null` | **người điền** (kho gửi) | Mã theo `SchemaVersion` danh mục hành chính **của ta**, dịch sang mã GHN qua cửa mã `D-110`. `SchemaVersion` thiếu ⇒ `0101`. Mô phỏng cũng đòi `FromAddress` đủ (`D-521` (7)). |
| `DefaultServiceId` | `ShippingHub__Providers__ghn__DefaultServiceId` | rỗng | người điền | Mã dịch vụ GHN mặc định. |
| `FeePath` · `CreatePath` · `CancelPath` | `ShippingHub__Providers__ghn__FeePath` / `CreatePath` / `CancelPath` | rỗng | **người điền** sau khi kiểm chứng sandbox | Cấu hình, **không** hard-code (BR-011); "chưa kiểm chứng" (R3-2). Thiếu path của thao tác nào ⇒ `0101` cho thao tác đó. |

- 🚨 **`ASPNETCORE_ENVIRONMENT=Development` ở Host production/staging là cấm**: `appsettings.Development.json` đặt `ShippingHub:Providers:ghn:AllowSimulation = true` ⇒ production sẽ âm thầm tạo "vận đơn giả"
  (`poc-…`, phí 0) + phát ETO thật. Đặt môi trường đúng (`Production`/`Staging`) là điều kiện của `D-532` #4. Biến môi trường vẫn thắng tệp: nếu ai đặt `ShippingHub__Providers__ghn__AllowSimulation=true`
  ở production thì cũng mô phỏng — **không** đặt.
- Hiện thực cũng có chốt chặn trong code: thiếu cờ ⇒ `0101` (không "tạo giả"). Nhưng chốt chặn chỉ có tác dụng khi **không ai bật** `AllowSimulation` — vì vậy giữ nó ngoài mọi `.env`/secret store production.
- `DbMigrator` **không** đọc section `ShippingHub`; seed hãng `ghn` luôn `IsEnabled = false`. Bật hãng = hành động của người vận hành qua `PUT /api/v1/shipping/carriers` (quyền `Shipping.Carriers.Manage`, có audit — `D-530`)
  **sau khi** có token + cấu hình đủ.

### 2.2. ABP Setting (8 khoá, `AbpSettings`, phạm vi Default/Configuration/Global/Tenant, loại trừ User; **0 migration**)

| Tên | Mặc định | Đọc bởi | Ghi chú |
|---|---|---|---|
| `ShippingHub.SubmitRetryPeriodSeconds` | `300` | `ShipmentSubmitRetryJob` (chu kỳ worker, đọc **mỗi nhịp**) | Đổi có hiệu lực từ nhịp kế, không cần khởi động lại. |
| `ShippingHub.MaxSubmitAttempts` | `5` | `ShipmentAppService`, `ShipmentSubmitRetryJob` | Vượt trần ⇒ `0104` (log `Warning` `[SHP-RETRY-VUOT-TRAN]`) cho vận đơn có lịch sử **không** toàn `Rejected`. Từ `W20-p` (a′): vận đơn **toàn `Rejected`** không bị trần chi phối — job bỏ qua (dưới hay trên trần) với log `Information` `[SHP-RETRY-TOAN-REJECTED]`, không `0104`; tạo lại `Generation + 1` được bất kể trần (§1.0). |
| `ShippingHub.StuckSubmittingMinutes` | `15` | `ShipmentSubmitRetryJob` | `Submitting` mồ côi quá hạn: GHN **không** có API tra ⇒ chỉ cảnh báo + metric, **không** tự gọi lại hãng. |
| `ShippingHub.RateSyncPeriodSeconds` | `86400` | **chưa ai đọc** (nợ §1.2 #11) | |
| `ShippingHub.CallTimeoutSeconds` | `10` | `GhnCarrierProvider` | `HttpClient` trần có trần 100 s; giá trị > 100 chưa có ca test. |
| `ShippingHub.MaxRetries` | `3` | `GhnCarrierProvider` | Retry lời gọi hãng khi `Transient` (xem nợ P3 #5). |
| `ShippingHub.LockWaitSeconds` | `10` | `ShipmentAppService` | Chờ khoá `shipment-create`; hết hạn ⇒ `eCommerce:Lock:0001`. |
| `ShippingHub.FeeEstimateCacheTtlSeconds` | `300` | `ShipmentFeeEstimator` | `D-116`; xem lại trước release (R7). |

Mặc định đề xuất **chưa đo** (SRS §6.4), đo lại sau pilot. Đổi bằng endpoint `setting-management/*` của ABP (tiền lệ `docs/ops/PRC-001-deploy.md` §2, `docs/ops/ADDR-003-deploy.md` §2) — không cần deploy lại;
nhà cung cấp `Configuration` cũng bật nên có thể đặt qua section `Settings`. Không commit giá trị production vào repo (O1).

### 2.3. Quyền, hạ tầng, quan sát

- Quyền mới (8, khai ở **cả hai nơi** — thiếu một nơi ⇒ `403` cho mọi người kể cả `admin`; lưới `BatBienPhanQuyenTests.TC02b`): `eCommerce.Shipping.Shipments.View` · `.Estimate` · `.Create` · `.Cancel` ·
  `eCommerce.Shipping.Carriers.View` · `.Manage` · `eCommerce.Shipping.Rates.View` · `.Manage`. Không tự cấp cho vai nghiệp vụ; người quản trị gán sau triển khai. `Create`/`Cancel` có hệ quả tài chính (phí thật)
  + gọi hãng ⇒ chỉ gán cho vai tin cậy.
- Phụ thuộc hạ tầng có sẵn: PostgreSQL 17 (không cần extension mới), Redis 7 (khoá phân tán `shipping:*` — `AbpDistributedLocking`; **bắt buộc** chung khi chạy nhiều instance, nếu không khoá + `SkipIfBusy` của job
  chỉ có tác dụng trong một process). **Không** có secret mới trong repo, **không** đổi compose/CI/Dockerfile.
- Quan sát (`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs`): counter `shipping_carrier_call_failed_total` (nhãn `provider`, `reason` ∈ {`transient`, `business`, `not_configured`, `invalid_address`} — `D-529`) ·
  `shipping_shipment_duplicate_ignored_total` (`provider`) · `shipping_fee_discrepancy_total` (`provider`; chỉ nhích với vận đơn có ước tính gieo sẵn — nợ §1.2 #1) · gauge `shipping_shipments_pending_submit`
  (tổng mọi tenant ở nhịp job). Nhãn **không** chứa mã đơn/vận đơn (truy vết bằng log + `CorrelationId`). Log cố định cần canh: `[SHP-AUDIT]` (đổi cấu hình hãng — `Warning`) và dòng `Error`
  "hãng ĐÃ huỷ, ghi DB thất bại — cần đối soát tay" (`D-532` #3). Nhánh "job không nhặt" (`W20-p`, `D-559`): `[SHP-RETRY-VUOT-TRAN]` (`Warning`, kèm `0104` — **cần canh**, vận đơn đã vượt trần có lịch sử không toàn `Rejected`) khác `[SHP-RETRY-TOAN-REJECTED]` (`Information`, **không** `0104`, chỉ ghi nhận — vận đơn toàn `Rejected` chờ người dùng tạo lại); không thêm metric/nhãn mới.

## 3. Thứ tự triển khai

1. **Backup DB trước khi chạm schema** (K-01/M9): `pg_dump -Fc` ra tệp **ngoài repo** (ví dụ `artifacts/pg-dump/<PROD>-shp001.dump`; thư mục `artifacts/` đã `.gitignore`),
   ghi đường dẫn + kích thước tệp vào biên bản triển khai. Mật khẩu qua `PGPASSWORD`/`.pgpass`, **không** đưa vào tham số dòng lệnh hay log (bài học 4). DB dev đã có một bản của WP-20:
   - trước migration `Added_ShippingHub_CarriersAndShipments`: `artifacts/pg-dump/N236-W20-2.dump` = **4.047.555 byte** (gitignored; đo `stat`, 14/12/2026; xem cảnh báo số byte ở §1.2).
2. **Chốt điều kiện vào production** — chỉ khi R1–R9 ở §1.1 đã có quyết định của người **và** có biên bản người ký merge `main`. Nếu chưa: dừng ở dev/staging không có dữ liệu khách thật,
   với `EnableLiveCalls = false` và `AllowSimulation = false`.
3. **Merge code BE trước** (`feat/gd3-wp20-ghn` → `tich-hop/gd3-2` → `main`), sau đó **FE** (màn `shipping` + tab vận đơn + `packages/api-client`). Lý do: FE gọi 11 thao tác `v1` có trong `schema.d.ts`;
   FE ra trước BE sẽ gọi route chưa có (`404`). Không merge song song với luồng khác sửa `eCommerce.slnx` (O7). Phía `Address`/`Sales` là additive nên đi cùng đợt (không cherry-pick rời).
4. **Build binary mới**: `dotnet build eCommerce.slnx --no-incremental` (kỳ vọng 0 error, 0 warning mới so với baseline 8 warning).
5. **Áp migration bằng binary MỚI qua `DbMigrator`** (M5) — **KHÔNG** `dotnet ef database update` (M6, `D-75`): `dotnet run --project src/eCommerce.DbMigrator`
   (môi trường **không** phải `Development`). Migration chỉ `CreateTable`/`CreateIndex` bảng mới ⇒ không có bước "kiểm dữ liệu trùng" như unique thêm vào bảng cũ.
   `DbMigrator` áp `20261213021124_Added_ShippingHub_CarriersAndShipments` rồi chạy seed `ShippingCarrierDataSeedContributor` (một dòng `ghn`, tắt sẵn).
6. **Kiểm DB thật** (không tin `exit=0`):
   - `SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%ShippingHub%' ORDER BY 1;` → đúng **1** dòng `20261213021124_Added_ShippingHub_CarriersAndShipments`.
   - 5 bảng tồn tại: `SELECT tablename FROM pg_tables WHERE tablename LIKE 'Shp%' ORDER BY 1;` → **5** dòng (`ShpCarriers`, `ShpShipmentCreateAttempts`, `ShpShipments`, `ShpShippingRates`, `ShpShippingServices`).
   - **Tám unique trên bảng multi-tenant có `NULLS NOT DISTINCT`** (M7; `TenantId` của dữ liệu host là `NULL`):
     ```sql
     SELECT c.relname, i.indisunique, i.indnullsnotdistinct
     FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
     WHERE c.relname IN (
       'UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode',
       'UX_ShpShipments_TenantId_OrderId_Generation',
       'UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode',
       'UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo',
       'UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created',
       'UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective',
       'UX_ShpCarriers_TenantId_ProviderCode',
       'UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective')
     ORDER BY 1;
     ```
     → phải thấy **đủ 8 dòng**, mỗi dòng `indisunique = t` **và** `indnullsnotdistinct = t`. Tên index dài có thể bị PostgreSQL cắt ở 63 ký tự ⇒ nếu thiếu dòng, so theo tiền tố
     (đây là cách `PostgreSqlSchemaTests` làm). Hai index có bộ lọc còn phải thấy đúng mệnh đề `WHERE` trong `SELECT indexdef FROM pg_indexes WHERE indexname = '…'`:
     `UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode` ⇒ `WHERE "ProviderTrackingCode" IS NOT NULL`; `UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created` ⇒ `WHERE "Result" = 0`
     (chỉ **một** lần `Created` cho mỗi vận đơn). Thiếu cờ NND = ràng buộc mất tác dụng im lặng (host/một tenant có `TenantId = NULL` ⇒ hai vận đơn cho một đơn).
     (Tổng NND toàn schema ở `PostgreSqlSchemaTests` = **135**: 127 trước WP + 8 của `Shp*`; test bất biến liệt kê đích danh 8 tên trên + 6 index thường + 3 FK ở `PostgreSqlShippingHubSchemaTests`.)
   - 6 index thường (không unique) của `ShpShipments`/`ShpShipmentCreateAttempts`: `IX_ShpShipments_TenantId_OrderId` · `IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending` (partial `WHERE "PendingConfirmStatus" IS NOT NULL`) ·
     `IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc` · `IX_ShpShipments_TenantId_Status_SlaDueAtUtc` · `IX_ShpShipments_TenantId_Status_SubmitAttemptCount` ·
     `IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode`; cộng 3 index khoá ngoại (`IX_ShpShipmentCreateAttempts_ShipmentId`, `IX_ShpShippingRates_ShippingServiceId`, `IX_ShpShippingServices_CarrierId`) ⇒ **17** index của WP (8 + 6 + 3).
   - `CHECK`: `SELECT conrelid::regclass AS bang, count(*) FROM pg_constraint WHERE contype='c' AND conrelid::regclass::text LIKE '"Shp%' GROUP BY 1 ORDER BY 1;` → `ShpShipmentCreateAttempts` **3** · `ShpShipments` **8** (tổng **11**).
   - Không có trigger/`EXCLUDE`/extension: `SELECT tgname FROM pg_trigger WHERE tgrelid::regclass::text LIKE '"Shp%' AND NOT tgisinternal;` → **0** dòng (FK nội bộ là trigger `tgisinternal`, bị loại).
   - Cột `StatusSource` của `ShpShipments` là `integer NOT NULL` không default (`D-516` AQ6): `\d "ShpShipments"`.
   - Seed: `SELECT "ProviderCode", "IsEnabled", "AddressModel", "ConfigKey" FROM "ShpCarriers";` → đúng 1 dòng `ghn`, `IsEnabled = f`, `AddressModel = 0` (`TwoLevel`), `ConfigKey = ghn`.
   - Tên bảng/index/CHECK khớp hằng trong `modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs`; test hàng rào
     `test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs` + `PostgreSqlShippingHubSeedTests.cs` + tệp `Assets/schema.sql` (sinh lại cho migration).
     19 ràng buộc `Shp*` (11 CHECK + 8 unique) khai ở `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` (chưa ánh xạ mã lỗi DB; hai unique đua tạo vận đơn đã được `W20-2f` duyệt).
7. **Cấu hình trước khi bật** (hành động của **người**, không làm lúc triển khai): để `Enabled = false`, `EnableLiveCalls = false`, `AllowSimulation = false`, `ShpCarriers.IsEnabled = false` (mặc định seed). Chỉ khi R1–R9 đã có
   quyết định mới điền `BaseUrl`/`ApiToken`/`ShopId`/`FromAddress`/path qua secret store và bật theo thứ tự: sandbox trước (không bao giờ production GHN khi chưa có người duyệt).
8. **Cấp quyền** `Shipping.*` cho vai vận hành (người quản trị); **không** cấp `Create`/`Cancel` cho vai chưa đào tạo.
9. **Kiểm sau triển khai** (§5) rồi mới coi là xong.

## 4. Đường lùi (bắt buộc)

Nguyên tắc: **không `Down`/`DROP` dữ liệu vận đơn/nhật ký gọi hãng ở production** — `ShpShipmentCreateAttempts` là dấu vết lời gọi hãng (SRS §11); dòng `Submitting`/`SubmitFailed` có thể ứng với vận đơn **đã** tạo thật ở hãng.
`Down()` của migration xoá **toàn bộ** 5 bảng. Không có cờ nào làm việc "tạo vận đơn giả" an toàn ở production (`AllowSimulation` chỉ để Development).

| Thay đổi | Đường lùi | Ghi chú |
|---|---|---|
| Bật gọi hãng thật gây lỗi / phí sai / tạo trùng | Đặt `ShippingHub__Providers__ghn__EnableLiveCalls=false` **và** `AllowSimulation=false` (và/hoặc `Enabled=false`) rồi **khởi động lại Host** (options đọc qua `IOptionsMonitor` nhưng chốt bằng khởi động lại để chắc) ⇒ 0 lời gọi hãng, mọi tạo/huỷ ra `0101`. Bật phía DB: `PUT /api/v1/shipping/carriers` đặt `isEnabled=false` (hoặc `UPDATE "ShpCarriers" SET "IsEnabled" = false` do người) — không cần khởi động lại. | Vận đơn đã tạo thật ở GHN **không** tự huỷ: đối soát tay (log `Error` "cần đối soát tay", bảng `ShpShipmentCreateAttempts`). Dòng `Submitting`/`SubmitFailed` còn lại **không** xoá. |
| Job thử lại chạy sai/quá tải | **Không có cờ tắt worker** (đăng ký vô điều kiện). Giảm tác hại: `ShippingHub.SubmitRetryPeriodSeconds` tăng rất lớn (có hiệu lực từ nhịp kế) **và/hoặc** `ShippingHub.MaxSubmitAttempts` về `1`; tắt hẳn = bỏ module (hàng "Bỏ module" dưới) rồi triển khai lại. Nếu hãng tắt (`Enabled=false`/`IsEnabled=false`) thì job không gọi hãng được (ra `0101`). | Idempotency `RetrySubmit:{tenant}:{kỳ}` + khoá `shipment-create` SkipIfBusy chặn nhân đôi khi chạy lại. Trần 100 vận đơn/tenant/nhịp. |
| Tạo/huỷ vận đơn nhầm | Huỷ qua `POST shipments/{id}/cancel` (`reason` bắt buộc) khi `canCancel = true` (trước khi hãng lấy hàng; sai trạng thái ⇒ `0105`). Hãng đã huỷ mà DB lệch (`data.carrierCancelled = true`/log `Error`): **đối soát tay**, **không** sửa tay DB. | `D-532` #3; FE chưa đọc `carrierCancelled` (nợ §1.2 #2). Tạo lại sinh `Generation + 1` theo luật máy trạng thái (từ `W20-p`: vận đơn toàn `Rejected` tạo lại được ngay dưới trần). |
| **`W20-p`** — `D-511` (b) → (a′) (`JobDuocNhat` thêm `&& !ChacChanHangChuaTao`; `SubmitFailedLaHapThu` = `ChacChanHangChuaTao \|\| (vuotTran && traHangXacNhanKhongCo)`; tách nhánh log `D-559`) | `git revert 1abef33b` (một commit, chỉ 2 tệp nguồn + test + `docs/tests/SHP-001-testplan.md`; kỳ vọng không conflict nếu chưa có commit khác chạm `ShipmentAttempts.cs`/`ShipmentSubmitRetryJob.cs`). **0 migration, 0 cột/enum/metric/cấu hình** ⇒ không bước DB, không `pg_dump`/`pg_restore` riêng cho thay đổi này, không đổi `schema.sql`. Triển khai lại bằng build mới rồi khởi động lại Host/worker (binary phải thay). Revert cũng đưa test về khoá (b) (`TC73_D511_b_*`, 6 ca (b) đã lật) — chỉ revert **cả** commit để test và code cùng lùi. Cần lùi riêng phần tài liệu SRS v0.5.24+/`D-555`/`D-559` ⇒ việc của `ba`/người, không thuộc `ops`. | **Dữ liệu ghi dưới (a′) vẫn hợp lệ dưới (b)** (không cột/enum mới; chỉ khác **ai** được nhặt). **Hệ quả khi lùi:** vận đơn `SubmitFailed` mọi attempt `Rejected` mà **dưới trần** sẽ lại được job nhặt thử lại mỗi nhịp ⇒ **có thể gọi lại hãng cho đơn lỗi tất định** (mỗi lần +1 attempt `Rejected`, +1 `SubmitAttemptCount`, tới trần `MaxSubmitAttempts` rồi `0104`); guard tạo lại `Generation + 1` quay về chỉ-khi-vượt-trần (đơn toàn `Rejected` dưới trần: trả vận đơn cũ theo A5, 0 `Shipment` mới — không tạo lại được ngay). **Nhãn log `[SHP-RETRY-TOAN-REJECTED]` (`Information`) cũng biến mất khi lùi** — mọi vận đơn bị bỏ qua lại ra `Warning` `[SHP-RETRY-VUOT-TRAN]` + `0104`. Theo dõi sau khi lùi bằng log (`[SHP-RETRY-VUOT-TRAN]`, `shipping_carrier_call_failed_total`, bảng `ShpShipmentCreateAttempts`). Cách giảm tác hại không cần revert: tăng `ShippingHub.SubmitRetryPeriodSeconds` / đặt `MaxSubmitAttempts = 1` (hàng "Job thử lại chạy sai"), hoặc tắt hãng (`Enabled=false`). |
| Quyền cấp quá rộng | Thu `Shipping.Shipments.Create`/`Cancel`/`Carriers.Manage`/`Rates.Manage` của vai (người quản trị). | 0 code, 0 migration. |
| Bảng giá nhập sai (`POST rates/import`) | Nhập bản đúng (idempotent theo nội dung; khung giá có unique `UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective`). Bảng giá chỉ để **tạm tính** (ADR-04), không ảnh hưởng phí thật. | Không xoá dòng bằng SQL tay. |
| **Migration** `20261213021124_Added_ShippingHub_CarriersAndShipments` | **(a) chưa merge `main` và DB không có vận đơn thật**: `Down()` được phép trên **DB dev/tạm** (drop 5 bảng theo thứ tự con→cha: attempts, rates, shipments, services, carriers) — `be`/người chạy; hoặc `pg_restore` từ `artifacts/pg-dump/N236-W20-2.dump` (4.047.555 byte, trạng thái **trước** migration). **(b) đã có vận đơn thật (hoặc đã merge `main`)**: **KHÔNG** chạy `Down`/`DROP`. Để 5 bảng lại, tắt hành vi bằng cờ + revert code (các hàng trên/dưới); nếu buộc phải bỏ bảng ⇒ xuất `ShpShipments` + `ShpShipmentCreateAttempts` ra tệp **trước** và cần dòng `D-xx` + người duyệt (arch §4.1 (3): chỉ khi không còn dòng `Submitting`/`SubmitFailed`). | Migration **expand-only**, 0 bảng cũ bị đổi. `migrations remove` do `be` (một chủ migration); **không** `dotnet ef database update` (M6). Khi `__EFMigrationsHistory` còn dòng của migration đã gỡ khỏi assembly: vô hại (EF bỏ qua), **không** tự xoá dòng lịch sử. |
| Cột `ShpShipmentCreateAttempts.ProviderTrackingCode` (`D-517`) và giá trị enum `StatusSource.Command = 4` (`D-516`) | Không xoá. Bỏ hẳn = ngừng ghi ở mapper/Pha 3 + bỏ trường DTO; cột nullable và giá trị enum **giữ** (`D-17`: enum lưu DB chỉ thêm ở cuối). Muốn bỏ CHECK = migration additive **mới**. | arch §4.1 đường lùi (5)(6). |
| **Bỏ module** (revert code `SHP-001`) | `git revert` **đúng** commit chạm ShippingHub, theo thứ tự ngược (mới → cũ), lấy SHA bằng `git log --oneline origin/tich-hop/gd3-2..HEAD -- modules/ShippingHub src/eCommerce.HttpApi/Controllers/ShipmentController.cs`. Các commit mốc (tham khảo, 14/12/2026): `6dcc1b68` (D-532: huỷ dưới khoá + `AllowSimulation`) · `1f761fba` + `cefa9c17` (worker + job + gauge) · `4bfc68ab` (ước tính phí + carriers/rates + 3 metric) · `60ad9809` + `ed794be2` (controller + route `v1` + map HTTP) · `2cfc0a2f` (app service + DTO + ETO + 8 quyền) · `2e365ec3` (adapter + options) · `12b69dd2` + `b986d4de` (hàm thuần Domain) · `e747616f` (Host `DependsOn`) · `77b00af8` (migration + seed) · `4c41b813` (khung 5 project). FE: các commit `apps/admin-web/**` + `packages/api-client/**` của WP. Cách nhanh hơn, không cần revert: bỏ `typeof(ShippingHubApplicationModule)` khỏi `[DependsOn]` của `eCommerceHttpApiHostModule` ⇒ 0 endpoint, 0 worker, không module nào phụ thuộc ngược (arch §4.1 (2)). | Revert **FE trước, BE sau** (ngược thứ tự merge). **Không** revert tệp migration nếu DB đã áp (xem hàng trên). Sau revert phải sinh lại `openapi.v1.json`/`schema.d.ts` (`pnpm gen:api`) và `schema.sql` cho khớp; `PostgreSqlSchemaTests` NND **135 → 127**. Thay đổi chéo `Address`/`Sales` = 4 tệp additive (2 hợp đồng + 2 hiện thực), xoá cùng. |
| `eCommerce.slnx` | Revert chung với commit thêm 5 project ShippingHub. Không đụng `Directory.Packages.props`/`pnpm-lock.yaml` (WP-20 không đổi). | O7: không revert/merge song song với luồng khác sửa `eCommerce.slnx`. |

- Mất dữ liệu ngoài ý muốn trên DB dev/staging: `pg_restore` từ dump bước 1 §3 (dev: `artifacts/pg-dump/N236-W20-2.dump`), rồi áp lại bằng `DbMigrator` mới.
- Sau revert/tắt cờ: Host khởi động được, `GET /health-status` = `200`; nếu module còn đăng ký, log có "JOB shipping-submit-retry: bắt đầu một nhịp" (khi bỏ module thì **không** còn dòng này).

## 5. Cổng (số đo thật)

Số liệu chép từ `docs/nhanh/handover-n244.md` §1 (ORCH đã chạy lại) và baseline mở phiên `N245` do ORCH báo, **không** đo lại bởi `ops` trong phiên này.
Các dòng của `W20-p` (phiên `N262`) ở bảng con "Số đo `W20-p`" ngay dưới bảng này; chép từ `docs/nhanh/handover-n262.md` §1 (ORCH đã chạy lại), `ops` `N263` không đo lại.

| Lệnh / kiểm | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error / 8 warning** (= baseline, không mới); baseline `N245` của ORCH: 0 error / 8 warning | `handover-n244.md` §1; ORCH `N245` |
| `dotnet test test/eCommerce.Tests` (unit) | **4318** ca pass, 0 fail (4295 đầu `N244` → 4312 sau `qa` vòng 1 → 4318 sau `qa` vòng 2); baseline `N245` của ORCH: **4318** | `handover-n244.md` §1; ORCH `N245` |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ShippingHub` | **90/90** (4 m 36 s; trước vòng sửa `D-532` là 82). Toàn bộ integration sau `D-532` đã đo ở G6: **576** ca (xem dòng G6 và §1.2 #8) | `handover-n244.md` §1, §5 #6 |
| FE `pnpm test` (`apps/admin-web`) | **293** ca / 18 file (272 → 293) | `handover-n244.md` §1 |
| FE `pnpm lint` · `pnpm typecheck` | lint `exit 0` (0 error, 1 warning cũ ở `e2e/tests/08-xuat-csv.spec.ts`) · typecheck `exit 0` | `handover-n244.md` §1 |
| Testplan | `check-agent-artifact.ps1 -Kind testplan … -Srs shp-001…` `exit 0` — **27/27** BR có test; `check-feature-doc.ps1 -WP14` 16/16 mục · 27/27 BR · TC §14.3: 95 (93 phải pass, 2 hoãn) | `docs/tests/SHP-001-testplan.md`; `handover-n244.md` §1 |
| Negative control | `NC-99`…`NC-111` (`qa` vòng 1) và `NC-112`…`NC-117` (`qa` vòng 2, chạy tay) đỏ → xanh; `NC-118` (ORCH, script chính thức `negative-control.ps1`) đỏ 1/75 → xanh | `docs/tests/SHP-001-testplan.md`; `handover-n244.md` §1 |
| Review F5 (`rev` vòng 2) | **`VERDICT: PASS`** · P1 = 0 · P2 = 0 · P3 = 7; `check-agent-artifact -Kind review` `exit 0` — **không** đọc hết diff (§1.1 R8) | `docs/reviews/SHP-001-review.md` |
| Tài liệu | `kiem-link-tai-lieu.ps1` PASS 0 tham chiếu chết; `hooks.test.mjs` **49/49** và `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` `exit 0` (baseline `N245` của ORCH) | `handover-n244.md` §1; ORCH `N245` |
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, G3) | **68/70** trên Windows (`B2`, `Y1` — nợ từ `N210`, xem §1.2 #13); **không** ghi "exit 0". Số G3 chính thức: ORCH ghi khi đóng `W20-5` | `handover-n243.md` §5 #7; `handover-n244.md` §5 #9 |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6, `D-447`) | **G6 (`D-447`) XANH**: `gh workflow run ci.yml --ref feat/gd3-wp20-ghn` — run `49154655699`, attempt 1, headSha `cfea0f617066610311854ea6926af30605a5b5cc`, Linux; 3 job `cong-15-buoc` · `e2e-playwright` · `openapi-drift` đều `success`; `Evidence.json` `verdict: Passed`, **27/27 bước** (tối thiểu 12), thời gian cổng 1426,4 s: unit **4318** · integration **576** (608 s) · E2E 167/167 · mermaid 215 khối 0 lỗi · DB bất biến 25/25 · test cổng 76/76 · bước 26 Web Admin E2E 8 luồng (103,2 s) · bước 27 so ảnh 27 route 262,7 s: visual **92 passed**, 0 failed, 0 skipped. e2e/visual tab Vận đơn vẫn hoãn có chủ (xem nợ). | ORCH đã tải `Evidence.json` + `gate.log` vào `artifacts/agents/n245-ci/` và đọc lại (N245) |
| e2e/visual tab Vận đơn | **Hoãn có chủ** — thiếu fixture đơn có snapshot giao hàng (`0107`); ảnh visual phải sinh trên Linux (§1.2 #6) | `handover-n244.md` §5 #4 |
| Kiểm tài liệu của phiên `N245` cho tệp này | `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` | `ops` chạy cuối phiên; kết quả ghi trong báo cáo `ops` `N245` |

- G6 chỉ lấy được trên Linux/CI (`D-447`); Windows `-DayDu` đỏ tất yếu ở so ảnh (`D-335`, `D-410`) và `pnpm build` `EPERM symlink` — **không** dùng làm G6.

#### Số đo `W20-p` (phiên `N262`, commit code `1abef33b`; nguồn `docs/nhanh/handover-n262.md` §1, ORCH chạy lại)

| Lệnh / kiểm | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error / 8 warning** (= baseline, 0 mới) | `handover-n262.md` §1 |
| `dotnet test test/eCommerce.Tests` (unit) | **5198** pass, 0 fail (**+24** so với baseline trước `W20-p`) | `handover-n262.md` §1 |
| Integration **cả bộ** (trong `kiem-tat-ca.ps1`) | **825** pass, 0 fail (**+4**: 821 → 825), 37 phút 30 giây; riêng `~ShippingHub` (do `qa`) 333/0 | `handover-n262.md` §1 |
| Negative control `NC-a`/`NC-b`/`NC-d` (ORCH chạy lại bằng `negative-control.ps1` sau commit) | đỏ → xanh (`NC-a`: bỏ `!ChacChanHangChuaTao` ở job — đỏ → xanh 25/25; `NC-b`, `NC-d` đỏ → xanh) | `handover-n262.md` §1; `docs/tests/SHP-001-testplan.md` |
| Review F5 (`rev`) | **`VERDICT: PASS`** · P1 = 0 · P2 = 0 · P3 = 4 (`docs/reviews/SHP-001-w20p-review.md`); `check-agent-artifact.ps1 -Kind review` `exit 0` | `handover-n262.md` §1 |
| `gen:api` không đổi `schema.d.ts` · bất biến DB 25/25 · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 0 lỗi · hooks 49/49 | xanh (ORCH) | `handover-n262.md` §1 |
| **G6** (`D-447`, CI Linux) cho `W20-p` | **XANH ở job cổng (`cong-15-buoc`)**: `gh workflow run ci.yml` (`workflow_dispatch`) trên `feat/gd3-wp20-va-d511` — run `49619804834`, attempt 1, headSha `30ae93f30d7c721d56ed9fef0077ab9694566101`, `ubuntu-latest` (Linux; .NET SDK 10.0.405, Node v24.22.3). `cong-15-buoc` `success`; `Evidence.json` `verdict: Passed`, **27/27 bước** (tối thiểu 12), thời gian job 27 phút 28 giây (18:50:33Z → 19:18:02Z, dưới trần 45 phút): unit **5198** pass/0 fail · integration cả bộ **825** pass/0 fail · E2E **167/167** (8 luồng + phiên đăng nhập) · so ảnh visual **92 passed** · bundle (`D-361`) đạt 9 route · perf `tatCaDat=True` · mermaid 215 khối 0 lỗi · DB bất biến 25/25 · test cổng 76/76. `openapi-drift` `success`. 🔴 **`e2e-playwright` (job riêng) ĐỎ** ở bước 7 "Build Web Admin": `next/font` ném `TypeError` ở `nextFontGoogleFontLoader` (tải Google Fonts lỗi), bước 8–9 bị skip — **lỗi dựng hạ tầng, không phải ca E2E**; WP này **0** tệp `apps/admin-web`. Theo `D-447` (3) + `D-421` ①(b), đỏ ở bước SETUP không chặn vì E2E trong `cong-15-buoc` cùng attempt xanh 167/167. **Ghi thành nợ flake**: không rerun, không tuyên bố ổn định. Run dùng head `30ae93f3`; các commit sau chỉ được chạm `docs/**`, `agents/state/**`, `artifacts/agents/**`. | ORCH tải `Evidence.json` + `gate.log` vào `artifacts/agents/n263-ci/bang-chung-30ae93f30d7c721d56ed9fef0077ab9694566101/`; `ops` đối chiếu lại (số khớp) |
- `agent ops` **không** tự chạy build/test/`kiem-tat-ca`/docker trong phiên này (ORCH đo; máy hạn chế bộ nhớ).

### Kiểm sau triển khai (thủ công)

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF `apps/admin-web`) | **`200`** |
| 11 thao tác `/api/v1/shipping/**` (xem §1) **không** token | **`401`** — đã khoá bằng ma trận integration `ShippingHubLat2hHttpTests` (11 route; anonymous `401`); **CHƯA ĐO probe runtime** trên môi trường triển khai |
| Cùng route **có** token thiếu quyền `Shipping.*` tương ứng, hoặc có quyền của route khác | **`403`** — đo bằng test tích hợp (cùng ma trận); **CHƯA ĐO probe runtime** (nợ `D-252`), không ghi "403 OK" khi chưa đo |
| `POST /api/v1/shipping/shipments/estimate-cart-fee` với `AllowSimulation=false`, `EnableLiveCalls=false` (mặc định production) | `200` + `failureReason = eCommerce:Shipping:0101`, `fee = null` (mềm, `D-528`; không `5xx`) — **CHƯA ĐO probe runtime** |
| Tạo vận đơn khi `AllowSimulation=false` ⇒ `0101` | Đã khoá bằng `test/eCommerce.IntegrationTests/ShippingHubD532HostTests.cs` (8 ca) + unit. **CHƯA ĐO probe runtime**: ở runtime, đơn thật không có snapshot ném **`0107` trước** `0101` (kiểm địa chỉ giao chạy trước kiểm hãng) nên không tái hiện `0101` bằng đơn thật; muốn thấy `0101` ở runtime phải có đơn đã có snapshot (R3) |
| Seed hãng | `ShpCarriers` có đúng 1 dòng `ghn`, `IsEnabled = false`; `GET /api/v1/shipping/carriers` (quyền `Carriers.View`) trả `isEnabled = false`, **không** trả secret (BR-015) |
| Cờ mô phỏng không lọt production | `ASPNETCORE_ENVIRONMENT` ≠ `Development`; biến `ShippingHub__Providers__ghn__AllowSimulation` **không** tồn tại hoặc `false`; log Host **không** có dòng "GHN MÔ PHỎNG (EnableLiveCalls=false)" khi có thao tác vận chuyển |
| Worker retry | Log có "JOB shipping-submit-retry: bắt đầu một nhịp" lúc khởi động (`RunOnStart`) rồi mỗi `SubmitRetryPeriodSeconds` (mặc định 300 s) và "xong nhịp — 0 tenant lỗi; nhịp kế sau 300s". **CHƯA ĐO** Host thật (nợ §1.2 #9) |
| Gauge `shipping_shipments_pending_submit` | Có mặt ở exporter metric của Host (kênh scrape do hạ tầng đặt, `ops` chưa đo); ngay sau triển khai = **0** (chưa có vận đơn). Counter `shipping_carrier_call_failed_total`, `shipping_shipment_duplicate_ignored_total`, `shipping_fee_discrepancy_total` = 0 |
| `ShpShipments`/`ShpShipmentCreateAttempts` trên production ngay sau triển khai | **0** dòng |
| Hành vi (a′) của `W20-p` — vận đơn mọi attempt `Rejected` | Nhịp job có dòng `Information` chứa `[SHP-RETRY-TOAN-REJECTED]` cho vận đơn đó (`grep` log Host); **không** có dòng `0104`/`[SHP-RETRY-VUOT-TRAN]` cho cùng `shipment=`; `SubmitAttemptCount` và số dòng `ShpShipmentCreateAttempts` của vận đơn **không đổi** giữa các nhịp; 0 lời gọi hãng (counter `shipping_carrier_call_failed_total` không nhích vì job). **Tạo lại vận đơn cho đơn đó thành công ngay dưới trần** (`Generation + 1`, không `0108`) — khoá bằng test `ShippingHubW20pHostTests` + TC-95…98; **CHƯA ĐO probe runtime** (đơn thật ném `0107` trước, R3) |
| Vận đơn có lịch sử lẫn `TransientFailure` (không toàn `Rejected`) | Vẫn được job nhặt dưới trần (TC-98); khi vượt trần: `Warning` `[SHP-RETRY-VUOT-TRAN]` + `0104` như trước — **không** phải nhãn `[SHP-RETRY-TOAN-REJECTED]` |
| FE: mở màn hãng `/{business}/shipping/carriers`, bảng giá `/{business}/shipping/rates`, tab Vận đơn ở chi tiết đơn | 3 trạng thái tải/rỗng/lỗi; nút theo quyền (`Create`/`Cancel`/`Manage`); `403` server ⇒ trạng thái từ chối; khối lỗi hiện "mã tra cứu" (`X-Correlation-Id`, `D-531`); nút huỷ theo `canCancel` |

## 6. Khi hỏng — ai gọi

- **Tạo/huỷ vận đơn sai, mã `eCommerce:Shipping:xxxx` sai nhánh, vận đơn kẹt `Submitting`/`SubmitFailed`, `0104`/`0105`/`0108`**: gọi **`be`** (chủ `ShipmentAppService`, `ShipmentSubmitPipeline`, `ShipmentSubmitRetryJob`, `GhnCarrierProvider`).
  Hãng đã huỷ/tạo nhưng DB lệch (log `Error` "cần đối soát tay", `carrierCancelled`): **chuyển người** đối soát với GHN — `ops` không sửa dữ liệu thật.
- **Hợp đồng liên module (`IOrderShippingDirectory`, `ICarrierAddressCodeDirectory`, 3 ETO `Shipment*`) đổi hình dạng / ranh giới module**: gọi **`arch`**.
- **Cờ/cấu hình hãng sai** (`Enabled`, `EnableLiveCalls`, `AllowSimulation`, `ShpCarriers.IsEnabled`, Setting `ShippingHub.*`): gọi **`ops`** (cấu hình, xác nhận `ASPNETCORE_ENVIRONMENT`); **giá trị** `BaseUrl`/`ApiToken`/`ShopId`/`FromAddress`/path
  là **chuyển người** (secret/NCC) — `ops` không tự điền, không đọc/ghi secret.
- **Worker không chạy / chạy quá tải, nhịp sai**: gọi **`ops`** (Setting + khởi động lại); lỗi thuật toán thử lại/mồ côi: **`be`**.
- **Migration / bảng / index unique `NULLS NOT DISTINCT` sai, `DbMigrator` hỏng**: gọi **`ops`** (chạy `DbMigrator` bằng binary mới, kiểm DB thật, `pg_dump`/`pg_restore`). **Không** `dotnet ef database update`,
  **không** `Down`/`DROP` ở production, **không** xoá/sửa dòng — chuyển người.
- **Test/negative control thiếu, `schema.sql` lệch migration, ca flaky `AddressNormalizationTests.TC08_BR007…`**: gọi **`qa`**; `be` nếu phải đổi lớp cơ sở.
- **Điểm chặn R1–R9 (API production GHN, sandbox/OTP, `0107`/snapshot, `D-511` (đã chốt (a′) — còn R3-5), `D-531`/`D-532`, R6 trùng vận đơn, TTL, nợ review, merge `main`)**: **chuyển người** — `ops` **không** tự xử, không đổi code Sales/Address.
- **FE màn vận chuyển hiển thị sai / `schema.d.ts` lệch**: gọi **`fe`**; lệch OpenAPI do BE đổi hợp đồng: **`be`** rồi `pnpm gen:api`.
- **Không chắc về secret/NCC/production (ví dụ giá trị `ApiToken`, URL sandbox GHN)**: báo **ORCH** để mở `blocked` (tệp `SHP-001-blocked` đuôi `.md` trong thư mục inbox của `docs`), không tự xử.

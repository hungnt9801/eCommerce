# Testplan `SHP-002` — chia theo lát

- SRS: `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` · kiến trúc `docs/features/shipping/SHP-002-arch.md` (§4 schema, §4.1 trigger, §7 lát `W21-2b`)
- Nhánh: `feat/gd3-wp21-webhook-van-don` · chuỗi `gd3-2` · WP-21
- 📌 **Testplan chia lát:** mỗi lát một mục; mục dưới **chỉ** phủ lát đã nêu. BR/TC còn lại thuộc các lát sau (bảng phủ 53 TC ở `SHP-002-arch.md` §7: `W21-2b` ⇒ **TC-06, TC-29, TC-41**).

---

## Lát `W21-2b` — 3 bảng + 1 hàm + 2 trigger + migration `Added_ShippingHub_ShipmentEventsAndDiscrepancies` — phiên `N249`

- Code được test (BE đã xong, QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs` (3 entity), `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs` (`IndexNames`, `CheckNames.ShipmentEventPayloadHash`, `TriggerNames`), `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` (+3 `DbSet`), `src/eCommerce.EntityFrameworkCore/Migrations/20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies.cs` (hàm `shp_shipment_events_append_only()` + `TR_ShpShipmentEvents_AppendOnly` + `TR_ShpShipmentEvents_NoTruncate`).
- Hợp đồng test: SRS TC-06, TC-29, TC-41; `SHP-002-arch` §4/§4.1/§7; `D-541` #10 (trigger), `D-544` (Q4 `ActualStatus` nullable, Q5 `ActualCurrency char(3)`), S24.
- Tệp test mới: `test/eCommerce.IntegrationTests/PostgreSqlShippingHubShp002SchemaTests.cs` (**55** ca, PostgreSQL 17 thật qua Testcontainers + 1 DB phụ cho TC-41; EF thật qua `eCommerceDbContext` + ABP lazy provider tối giản — không stub "allow all").
- `D-558` (N261/W19-p5): helper tách `schema.sql` của `PostgreSqlShippingHubShp002SchemaTests` (`TachMigrationShp002` và `TachMigrationDiscrepancyChecks`) nay cắt theo MÃ migration tới hết `COMMIT;` của migration đang xét (`CatSchemaSql`), không còn tới hết tệp ⇒ migration nối sau (vd. `ADDR-003`) không làm vỡ `TC-41`/`W21-2d0`; bằng chứng ở `docs/tests/ADDR-003-testplan.md` §N261 (`N261-NC-a…d`).
- Tệp sửa (nâng hằng khoá cứng, **không** giảm ca): `test/eCommerce.Tests/ShippingHub/ShippingHubModelTests.cs` · `test/eCommerce.Tests/EfCoreRegistration/DbSetRegistrationTests.cs` · `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` (+5 dòng) · `test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs` · `PostgreSqlShippingHubSeedTests.cs` · `PostgreSqlSchemaTests.cs` (135 → 139 NND + 4 tên đích danh) · `PostgreSqlSchemaFixture.cs` (+ thuộc tính `ConnectionString` đầy đủ) · `Assets/schema.sql` **sinh lại** (`dotnet ef migrations script -p src/eCommerce.EntityFrameworkCore -s src/eCommerce.DbMigrator`; BOM + CRLF giữ nguyên; diff = 113 dòng chỉ thêm, 0 dòng xoá; có hàm + 2 trigger).

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-002-005** / TC-06 (a) | `UPDATE` cột bằng chứng (13 cột ngoài danh sách trắng + ca trộn cột trắng/cột bằng chứng) khi `Received` ⇒ `23001`, dòng không đổi | `TC06_UPDATE_cot_ngoai_danh_sach_trang_khi_Received_bi_chan_23001` (14 InlineData) | Integration (PG thật) | ✅ |
| **BR-SHP-002-005** / TC-06 (b) | `UPDATE` dòng `Status ≠ Received` (6 trạng thái, gồm cố "hồi sinh" về `Received`) ⇒ `23001` | `TC06_UPDATE_dong_da_xu_ly_Status_khac_Received_bi_chan_23001__ke_ca_cot_trang` (6) | Integration | ✅ |
| **BR-SHP-002-005** / TC-06 (c) | `UPDATE` ĐÚNG 5 cột xử lý khi `Received` **lọt** (từng cột + cả 5 cùng lúc; sau đó dòng bất biến) | `TC06_UPDATE_5_cot_xu_ly_khi_Received_lot_1_dong` (5) · `TC06_UPDATE_ca_5_cot_cung_luc_lot_roi_dong_da_hap_thu_bat_bien` | Integration | ✅ |
| **BR-SHP-002-005** / TC-06 (d) | `DELETE` (`Received`/`Applied`/`Unmatched`) ⇒ `23001`, dòng còn nguyên | `TC06_DELETE_bi_chan_23001_moi_trang_thai` (3) | Integration | ✅ |
| **BR-SHP-002-005** / TC-06 (e) | `TRUNCATE` ⇒ `23001`, không mất dòng nào | `TC06_TRUNCATE_bi_chan_23001_va_khong_mat_dong_nao` | Integration | ✅ |
| **BR-SHP-002-005** / TC-06 (f) | 1 hàm + 2 trigger đúng `tgtype` (ROW/BEFORE/UPDATE+DELETE; STATEMENT/BEFORE/TRUNCATE), tên khớp hằng, `ERRCODE 23001`, danh sách trắng 5 cột; `xmin` không phải cột thường (18 cột) | `TC06_co_dung_1_ham_2_trigger_BEFORE_ROW_va_STATEMENT_ten_khop_hang` · `ShpShipmentEvents_khong_co_cot_thuong_xmin_va_dung_18_cot` · (unit) `BR005_ten_2_trigger_append_only_trong_Consts_khop_chuoi_dich_danh_va_khong_vuot_63` · `TC_M8_that_migration_DbMigrator_tao_8_bang_va_dung_26_index_dich_danh` (2 trigger từ migration THẬT qua `DbMigrator`) | Integration + Unit | ✅ |
| **BR-SHP-002-005** / TC-06 (g–j) | qua **EF thật**: `TangSoLanXuLy` + `DanhDau` lọt (UPDATE 5 cột; `xmin` đổi không làm trigger chặn); bypass miền đổi cột payload ⇒ `23001`; bypass đổi dòng đã xử lý ⇒ `23001`; `Remove` ⇒ `23001` | `TC06_DanhDau_qua_EF_lot_UPDATE_5_cot_va_TangSoLanXuLy_lot` · `TC06_EF_doi_cot_payload_khi_Received_bi_trigger_chan_23001` · `TC06_EF_doi_dong_da_xu_ly_Status_khac_Received_bi_trigger_chan_23001` · `TC06_EF_Remove_dong_so_bi_trigger_chan_23001` | Integration (EF + PG thật) | ✅ |
| **BR-SHP-002-004** / TC-29 (a) | tên CHECK `CK_ShpShipmentEvents_PayloadHash` khớp hằng + biểu thức `^[0-9a-f]{64}$` (+ unit: biểu thức EF + tên trong `CheckNames` = 12) | `TC29_CK_ShpShipmentEvents_PayloadHash_ten_khop_hang_va_bieu_thuc_dung` · `G3_G6_CHECK_dich_danh_ton_tai("CK_ShpShipmentEvents_PayloadHash")` · (unit) `G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc` + `G3_G6_ten_CHECK_trong_Consts_khop_dung_12_cai` | Integration + Unit | ✅ |
| **BR-SHP-002-004** / TC-29 (b) | hash HOA / không hex / 63 ký tự / rỗng ⇒ `23514` đúng tên CHECK; hash hợp lệ lọt | `TC29_CK_PayloadHash_chan_hash_sai_dinh_dang_23514` (4) · `TC29_CK_PayloadHash_hash_hop_le_SHA256_hex_thuong_lot` | Integration | ✅ |
| **BR-SHP-002-004** / TC-29 (c) | thân SRS: `Delivered`/`Returned` thiếu `ConfirmedAtUtc` hoặc `StatusSource ≠ Reconciliation` (kể cả `Command = 4`, S9) ⇒ `23514` `CK_ShpShipments_BR004`; `Created` thiếu phí (G3) ⇒ `23514` `CK_ShpShipments_PhiKhiCoTrangThaiHang`; đủ nguồn đối soát lọt | `TC29_CK_BR004_chan_Delivered_Returned_thieu_xac_nhan_doi_soat_23514` (4) · `TC29_CK_G3_Created_thieu_phi_23514_va_Delivered_du_Reconciliation_ConfirmedAtUtc_lot` (+ các ca `BR004_*`/`TC69_*`/`G3_*` có sẵn của `PostgreSqlShippingHubSchemaTests`) | Integration | ✅ |
| **BR-SHP-002-004** / TC-41 | migration `SHP-002` **không** `ALTER`/backfill `ShpShipments`: (a) phần schema của migration không có `ALTER/UPDATE/INSERT/DELETE/DROP/index/trigger` trên `ShpShipments`; (b) DB phụ áp ĐÚNG migration `SHP-001` + 5 vận đơn (`Created`/`Cancelled`/`Draft`/`Submitting`/`SubmitFailed`, `StatusSource = Command`), chụp cột/CHECK/index/trigger + `(Id, Status, StatusSource, ConfirmedAtUtc, PendingConfirmStatus)`, áp migration `SHP-002` ⇒ **0 đổi**, 0 dòng `Status ∈ {7,8}`, `UPDATE … Status = 7, StatusSource = 3` ⇒ `23514` `CK_ShpShipments_BR004` | `TC41_migration_SHP002_khong_ALTER_UPDATE_INSERT_hay_index_tren_ShpShipments` · `TC41_migration_SHP002_khong_backfill_Status__0_dong_Delivered_Returned__CHECK_BR004_giu__DB_that_hai_buoc` | Integration (PG thật, 2 bước) | ✅ |
| **BR-SHP-002-002** (lớp DB của idempotency) | `UX_ShpShipmentEvents_…_ProviderEventId` `NULLS NOT DISTINCT`: trùng khi `TenantId = NULL` **và** tenant cụ thể ⇒ `23505` đúng tên; khác hãng/tenant/mã ⇒ lọt | `UX_ShpShipmentEvents_chan_trung_ProviderEventId_ca_khi_TenantId_NULL_va_khi_tenant_cu_the` · `TC_M8_Unique_Shp_co_dung_NULLS_NOT_DISTINCT` (+4 InlineData) | Integration | ✅ (lớp DB; guard `IIdempotencyGuard` thuộc `W21-2c1`) |
| **BR-SHP-002-013** (lớp DB) | `UX_ShpDiscrepancies_…_RunId` (chạy lại cùng kỳ) + `UX_ShpDiscrepancies_…_Kind_Open` partial `WHERE ResolvedAtUtc IS NULL` (một lệch MỞ/(vận đơn, loại); xử lý rồi mới mở mới); FK `Restrict` | `UX_ShpDiscrepancies_RunId_chan_trung_cung_ky_ca_khi_TenantId_NULL` · `UX_ShpDiscrepancies_Open_partial_chi_cho_mot_lech_MO_moi_van_don_loai__xu_ly_roi_moi_duoc_mo_moi` · `FK_ShpDiscrepancies_ShipmentId_Restrict__mo_coi_23503_va_xoa_van_don_con_lech_23503` · `TC_M8_Index_partial_co_dung_predicate("UX_ShpDiscrepancies_…_Open")` · `B1_Shp_co_dung_4_FK_va_deu_tro_vao_bang_Shp` | Integration + Unit | ✅ (lớp DB; ghi/ETO thuộc `W21-2d`) |
| **BR-SHP-002-009** (dữ liệu, không hard-code) | `UX_ShpCarrierStatusMappings_…`: một mã thô một khung hiệu lực, `TenantId NULL` = dòng dùng chung ⇒ `23505`; khác ngày/tenant/mã lọt | `UX_ShpCarrierStatusMappings_chan_trung_khung_hieu_luc_khi_TenantId_NULL_dong_dung_chung` | Integration | ✅ (lớp DB) |
| **BR-SHP-002-007** / D-544 Q4–Q5 | `ActualStatus` nullable (cấm giá trị giả); `ActualCurrency char(3)` riêng với `Currency`; tiền `numeric(18,4)`; hai loại tiền khác nhau trên một dòng lọt; 4 ký tự ⇒ `22001` | `D544_ShpDiscrepancies_ActualStatus_nullable_ActualCurrency_char3_rieng_voi_Currency_tien_numeric_18_4` | Integration | ✅ |
| **BR-SHP-002-011** (cách ly tenant — lớp mô hình) | 8 entity đều `IMultiTenant` + `TenantId` nullable `Guid` | `B7_ca_8_entity_la_IMultiTenant_voi_TenantId_nullable_Guid` | Unit (mô hình EF) | ✅ (lớp mô hình; handler `Change(tenant)` thuộc `W21-2c2`) |
| Hằng khoá cứng M8 | 8 entity / 26 index (12 NND + 10 thường + 4 FK) / 4 FK / 12 CHECK / `DbSet` ×8 / 139 NND toàn DB; cột đích danh của 9 index mới; partial; danh sách ràng buộc chưa ánh xạ (+5) | `ShippingHubModelTests` (`M8_*`, `B1_*`, `G3_G6_*`), `DbSetRegistrationTests` (`B4_SHP001_*`), `RangBuocDbChuaAnhXaTests`, `PostgreSqlShippingHubSchemaTests` (`TC_M8_*`, `B1_*`, `G3_G6_*`), `PostgreSqlSchemaTests` (135 → 139), `PostgreSqlShippingHubSeedTests` (migration THẬT qua `DbMigrator`) | Unit + Integration | ✅ |

- **BR còn lại của `SHP-002` (thuộc lát sau, KHÔNG phủ ở lát này):** BR-SHP-002-001 (4 lớp kiểm webhook — `W21-2c1`), BR-SHP-002-003 (máy trạng thái guard §3 — Domain đã có từ `W21-2a`, ghép `W21-2c2`), BR-SHP-002-006 (che payload — `ShipmentWebhookPayloadMasker` Domain `W21-2a`; ghép `W21-2c1`), BR-SHP-002-008 (mã lỗi `02NN`), BR-SHP-002-010 (`ShipmentEvents.Status` là nguồn sự thật — `W21-2c2`), BR-SHP-002-012 (`[AllowAnonymous]` + allowlist — `W21-2c1`/`2e`), BR-SHP-002-014 (metric không quyết nghiệp vụ — `W21-2e`). BR-SHP-002-002/004/005/007/009/011/013 có lớp DB/mô hình ở bảng trên; lớp ứng dụng của chúng thuộc lát sau.
- Tổng yêu cầu của lát: **TC-06, TC-29, TC-41** (3 TC của lát theo bảng phủ) + 5 nhóm DB-lớp-dưới của BR-002/007/009/011/013 · đã phủ: **tất cả** · chưa phủ: **0** (trong phạm vi lát).
- Chưa phủ **có chủ đích** (ngoài lát): `IIdempotencyGuard`, receiver HTTP, job đối soát, đa instance (2 process + Redis) — `W21-2c1` trở đi; TC-41 về dữ liệu `SHP-001` thật trên DB dev (không chạm DB có dữ liệu — chỉ DB Testcontainers).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` (toàn bộ) | **4696** | **4711** | **+15**, 0 fail, không xoá/skip/nới: `DbSet` +3 InlineData; cột index đích danh +9; partial +1; CHECK biểu thức +1; `BR005_ten_2_trigger…` +1. Đổi tên + nâng hằng (5→8 entity, 17→26 index, 3→4 FK, 11→12 CHECK) trên ca có sẵn |
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | — | **203 pass / 0 fail** | trong đó **55** ca ở tệp mới + 6 InlineData thêm vào ca có sẵn (4 NND, 1 partial, 1 CHECK); 0 ca bị bỏ |
| Domain invariant | — | — | luật Domain của `W21-2a` đã có 375 ca; lát này là lớp DB, không thêm luật miền mới |
| Application / API 200-401-403 | — | — | **N/A**: lát này không có app service/endpoint (webhook ở `W21-2c1`) — ghi rõ theo Q2 |
| UI Vitest | — | — | **N/A**: không chạm UI |

### Negative control W21-2b

> ⚠️ `tools/agents/negative-control.ps1` **từ chối tệp chưa commit** (exit 3) — `Assets/schema.sql`, `ShippingHubConsts.cs` và migration đều đang ở cây làm việc chưa commit. Vì vậy đột biến được áp **tay** lên tệp tài sản test (`Assets/schema.sql` — nguồn DB của fixture) rồi **khôi phục bằng sao lưu**, xác nhận bằng `sha256sum` (`133223a19bd46027…` trước = sau, mọi lượt) — không phải `git diff` vì tệp chưa commit. Mọi log đỏ đã mở để loại **đỏ giả** (Git Bash): đỏ vì **assert** (`No exception was thrown` / `Strings differ` / `Match found` / `Collections differ`), không phải lỗi biên dịch (`error CS` = 0).
> Lệnh: `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlShippingHubShp002|…PostgreSqlShippingHubSchemaTests|…PostgreSqlSchemaTests"` (NC-1…4 chỉ tệp mới).

| Ngày | Mã | Tệp:dòng | Đột biến (nhóm luật) | Khi đột biến | Sau khôi phục |
|---|---|---|---|---|---|
| 2026-12-14 | NC-1 | `test/eCommerce.IntegrationTests/Assets/schema.sql` (~dòng 5393) | bỏ `CREATE TRIGGER "TR_ShpShipmentEvents_AppendOnly"` (trạng thái/bất biến sổ) | exit 1 (đỏ) — 28/55 fail: TC-06 (a)(b)(d) `No exception was thrown` | exit 0 (xanh) — 203/203 |
| 2026-12-14 | NC-2 | `…/Assets/schema.sql:5370-5388` | `ERRCODE '23001'` → `'23000'` ×3 (mã lỗi hợp đồng) | exit 1 (đỏ) — 29/55 fail: `Expected "23001"` | exit 0 (xanh) |
| 2026-12-14 | NC-3 | `…/Assets/schema.sql:5381-5383` | bỏ `'FailureCode'` khỏi danh sách trắng ×2 (cột xử lý hợp lệ bị chặn nhầm) | exit 1 (đỏ) — 3 fail: TC-06 (c) UPDATE `FailureCode` bị `23001` nhầm (×2: từng cột + cả 5 cột) + kiểm thân hàm | exit 0 (xanh) |
| 2026-12-14 | NC-4 | `…/Assets/schema.sql:5397` | bỏ `TR_ShpShipmentEvents_NoTruncate` | exit 1 (đỏ) — 2 fail: TC-06 (e) `TRUNCATE` thành công + `Thiếu trigger` | exit 0 (xanh) |
| 2026-12-14 | NC-5 | `…/Assets/schema.sql:5368` | bỏ `NULLS NOT DISTINCT` của `UX_ShpShipmentEvents_…_ProviderEventId` (idempotency tầng transport) | exit 1 (đỏ) — 3 fail: `UX_ShpShipmentEvents_chan_trung…`, `TC_M8_Unique_Shp_co_dung_NULLS_NOT_DISTINCT`, `PostgreSqlSchemaTests.F1_du_73_index…` (đếm 139) | exit 0 (xanh) |
| 2026-12-14 | NC-6 | `…/Assets/schema.sql` (CHECK `CK_ShpShipmentEvents_PayloadHash`) | `[0-9a-f]` → `[0-9a-fA-F]` (CHECK hash) | exit 1 (đỏ) — 2 fail: TC-29 (a) biểu thức + (b) hash HOA lọt | exit 0 (xanh) |
| 2026-12-14 | NC-7 | `…/Assets/schema.sql` (đầu phần migration `SHP-002`) | chèn `ALTER TABLE "ShpShipments" ADD "TcMut" …` (TC-41: `ShpShipments` 0 đổi) | exit 1 (đỏ) — 2 fail: `TC41_…_khong_ALTER…` (`Match found`) + `TC41_…_DB_that_hai_buoc` (`Collections differ` cột `TcMut`) | exit 0 (xanh) |
| 2026-12-14 | NC-8 | `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs` (mảng `IndexNames.Plain`) | bỏ `IxShipmentEventPayloadHash` khỏi `Plain` (hằng lệch cấu hình EF) | exit 1 (đỏ) — `dotnet test test/eCommerce.Tests --filter ShippingHubModelTests`: 1 fail `Collections differ` | exit 0 (xanh) — sau khôi phục `dotnet test test/eCommerce.Tests` 4711/4711 |
| 2026-12-14 | NC-9 | `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` | xoá dòng `UX_ShpDiscrepancies_…_Kind_Open` (ràng buộc mới chưa ánh xạ cũng chưa có lý do) | exit 1 (đỏ) — `RangBuocDbChuaAnhXaTests`: liệt kê đúng tên bị xoá | exit 0 (xanh) — 4711/4711 |
| 2026-12-14 | NC-55 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:71 | bo guard S25 1b CoTheDoiSoat (NotEligible truoc khoa) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-56 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:152 | bo cu.IsReplay = true (guard TraVeKetQuaCu) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-57 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:163 | DangXuLy nem InvalidOperation thay vi tra Busy | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-58 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:164 | bo khoa DiscrepancyResolve (khong xin khoa, khong nem Lock 0001) D-548 6(5) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-59 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:170 | bo nhanh da xu ly tra dong hien co (Resolve lan hai khong con idempotent) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-60 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:432 | bo chan dich anh huong tien Delivered/Returned/Cancelled o OverrideStatus (A5, 0206) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-61 | src/eCommerce.HttpApi/Controllers/ShipmentController.cs:119 | action ReconcileAsync (doi soat tay): [Authorize ShipmentsReconcile] doi sang ShipmentsView (quyen) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e\|FullyQualifiedName~ShippingHubLat2f" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-62 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:264 | UpsertMappingAsync: bo chan IsConfirmedByCarrier thieu quyen Approve (quyen/tien) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e\|FullyQualifiedName~ShippingHubLat2f" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-63a | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:301 | UpsertMappingAsync D-548 (3a): bo chan 400 khung moi chong len khung sau (trang thai khung) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e\|FullyQualifiedName~ShippingHubLat2f" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-63b | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:309 | UpsertMappingAsync D-548 (3b): bo chan 400 dong khung lui ve qua khu (trang thai khung) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e\|FullyQualifiedName~ShippingHubLat2f" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-64 | modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Shipments/ShipmentDeliveryDtos.cs:56 | OverrideShipmentStatusDto.Reason: bo [DisableAuditing] (PII/audit D-548 (1)) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e\|FullyQualifiedName~ShippingHubLat2f" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-65 | modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Shipments/ShipmentDeliveryDtos.cs:106 | bo [DisableAuditing] o ResolveDiscrepancyDto.ResolutionNote (PII/audit D-548 (1)) - bat bang integration HTTP | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212eDb" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-66 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentOverrideService.cs:149 | ShipmentOverrideService.CommitAsync: bo catch LaXungDotDuLieu (xmin lech => 0205), loi DB lot ra | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212eDb" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-67 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDeliveryAdminService.cs:352 | UpsertMappingAsync D-548 (6)(3): bo duong retry 23505 (UxCarrierStatusMappingWindow) => dua tao khung lot loi DB | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212eDb" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-65b | modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Shipments/ShipmentDeliveryDtos.cs:106 | bo [DisableAuditing] o ResolveDiscrepancyDto.ResolutionNote - bat bang unit W212e_D548_1 (reflection) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-68 | apps/admin-web/lib/shipping-events.ts:14 | FE map nhan nguon: Reconciliation(1) -> webhook (BR-004/D-537 i) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-69 | apps/admin-web/lib/shipping-events.ts:64 | FE toneSuKien: PendingConfirmation/Unmatched warning -> info (cung mau voi IgnoredStale) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-70 | apps/admin-web/lib/shipping-events.ts:87 | FE sapXepSuKienMoiNhatTruoc: dao chieu sap (cu nhat truoc) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-71 | apps/admin-web/components/shipping/OrderShipmentPanel.tsx:158 | FE panel: bo guard chua co ma hang => khong goi /events (luon goi) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-72 | apps/admin-web/components/shipping/ShipmentEvents.tsx:34 | FE ShipmentEvents: bo tone theo trang thai (PendingConfirmation cung mau IgnoredStale) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-73 | apps/admin-web/components/shipping/OrderShipmentPanel.tsx:197 | FE panel: nhan nguon co dinh Webhook (khong doc statusSource) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-74 | apps/admin-web/components/shipping/OrderShipmentPanel.tsx:166 | FE panel: nuot loi tai /events (khong hien ShipmentEventsError) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-75 | apps/admin-web/components/shipping/ShipmentEvents.tsx:79 | FE ShipmentEvents: them nut tren so su kien append-only (BR-005) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-76 | apps/admin-web/components/shipping/OrderShipmentPanel.tsx:85 | FE panel: bo kiem quyen View (goi API khi thieu quyen) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-77 | apps/admin-web/components/shipping/ShipmentEvents.tsx:51 | FE ShipmentEvents: dao dieu kien ghi chu IgnoredStale (stale-note sai dong) | pnpm --dir apps/admin-web exec vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-78 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:217 | ShipmentReconciler.CarrierFailed: bo guard if (shipment.CoTheDoiSoat()) => dem/FailureReason/StuckInTransit tren van don da hap thu (D-547, Q14) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~Q14_CarrierFailed" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-79 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:113 | ShipmentManualReconcileService khoa guard: bo shipmentId khoi value (TC-53 d, tang integration guard that) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC53d_" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-79b | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:113 | ShipmentManualReconcileService khoa guard: bo shipmentId khoi value (TC-53 d, tang unit ShippingHubW212e) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-80 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:316 | ShipmentReconciler.ApplyInUnitOfWorkAsync: bo kiem NotEligible sau khi goi hang thanh cong (S25 muon, duong tay) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~S25_NotEligible_muon" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-81 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:117 | ShipmentReconciler.ReconcileAsync: bo kiem NotEligible truoc khi goi hang (S25 muon, truoc doc anh) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~S25_NotEligible_muon" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-82 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconcileJob.cs:222 | ShipmentReconcileJob: khoa ReconcileRun bo tenant (TC-20/TC-53a, khoa Redis that do tien trinh khac giu) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC20_hai_instance" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-83 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconcileJob.cs:223 | ShipmentReconcileJob.XuLyNhomAsync: bo nhanh SkipIfBusy (khoa ban van chay nhom) - TC-20 hai instance | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC20_hai_instance" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-84 | modules/ShippingHub/eCommerce.ShippingHub.Application/Webhooks/ShipmentEventRetryJob.cs:118 | ShipmentEventRetryJob: bo catch muc tenant (nem lai ngoai le sau tenantLoi++) -> TC40 Redis mat ket noi do | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ShippingHubW212dHostTests.TC40' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-85 | modules/ShippingHub/eCommerce.ShippingHub.Application/Webhooks/ShipmentEventRetryJob.cs:159 | ShipmentEventRetryJob: bo bat loi muc dong (when false) -> TC40 Redis mat ket noi giua chung (khoa shipment-create) do | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ShippingHubW212dHostTests.TC40' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-86 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:303 | Shipment.ApplyProviderEvent: bo ngoai le #14 cua doi soat (boQua14 luon false) - TC-55 (a)(b) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC55" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-87 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:305 | Shipment.ApplyProviderEvent: boQua14 bo dieu kien !IsAbsorbing (van don da hap thu cung duoc ngoai le, pha D-543 Q2) - TC-55 (f) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC55" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-88 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:303 | Shipment.ApplyProviderEvent: boQua14 doi == Reconciliation thanh != Webhook (nguon Pull cung duoc ngoai le) - TC-55 Pull do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC55" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-90 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:298 | Shipment.ApplyProviderEvent: doi dau so sanh moc (min thanh max) - TC-56 do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC56" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-89 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:298 | Shipment.ApplyProviderEvent: bo kep moc min(hang, nhan) - moc tuong lai +7h/2099/+6 phut khong bi kep - TC-56 (a)(c) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC56" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-91 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:290 | Shipment.ApplyProviderEvent: bo kiem Kind=Local cua providerOccurredAtUtc - TC-56 (b) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC56" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-92 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:291 | Shipment.ApplyProviderEvent: bo kiem Kind=Local cua receivedAtUtc - TC-56 (b) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC56" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-93 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:292 | Shipment.ApplyProviderEvent: bo kiem Kind=Local cua nowUtc - TC-56 (b) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC56" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-99 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:370 | ShipmentReconciler: bo dieu kien co IsConfirmedByCarrier (dich Delivered/Returned luon duoc xac nhan) - TC-54 (a)(c) do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC54" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-100 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CarrierStatusMapper.cs:67 | CarrierStatusMapper: luon tra IsConfirmedByCarrier=true - TC-54 (a)(c) do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC54" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-101 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CarrierStatusMapper.cs:67 | CarrierStatusMapper: luon tra IsConfirmedByCarrier=false (khong doc cot) - TC-54 (b)(c) do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC54" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-102 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:370 | ShipmentReconciler: dao dieu kien co (!flag thanh flag) - TC-54 (a)(b)(c) do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC54" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-103 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:370 | ShipmentReconciler: doc co o MOI dich (khong gioi han Delivered/Returned) - TC-54 dich khac do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC54" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-104 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:303 | Shipment.ApplyProviderEvent: bo ngoai le #14 cua doi soat - TC-55 (a)(b) integration (0 ShipmentDeliveredEto) do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC55_BR004_D551" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-105 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:298 | Shipment.ApplyProviderEvent: bo kep moc min(hang, nhan) - moc +7h lam LastProviderEventAtUtc nhay tuong lai - TC-56 integration do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC56_BR003_D551" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-106 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:83 | Masker: bo nhanh duyet cay JSON (luon roi regex) - TC-57 muc DB (ten/dia chi con trong RawPayloadMasked) do | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC57_BR006_NFR004_D552" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-94 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:83 | Masker (chay lai bang script): > 0 thanh < 0 (bo nhanh duyet cay JSON) - TC-57 (a)(d) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-95 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:38 | Masker (chay lai bang script): bo hau to s? cua names? - TC-57 (a)(d) names do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-96 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:38 | Masker (chay lai bang script): bo s? cua full_?names? va to\|from.._?names? - TC-57 (d) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-97 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:111 | Masker (chay lai bang script): JSON hong NEM thay vi roi regex du phong - TC-57 (c) + TC07 khong_nem do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-98 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:164 | Masker (chay lai bang script): chuoi trong cay JSON khong qua Email/SDT/so dai - TC-57 (a) mo rong + TC07 do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | NC-107 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:119 | E1: catch masker khong bat ArgumentException (khoa trung) => TC-57(e) do | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

> 📌 NC-8 áp lên tệp sản phẩm **chưa commit** bằng đột biến tay + khôi phục bằng sao lưu có kiểm `sha256sum` (`ShippingHubConsts.cs` và `RangBuocChuaAnhXa.txt` trùng hash trước/sau). Không tệp sản phẩm nào bị sửa còn lại.

### 3. Cổng đã chạy (N249)

```text
dotnet build eCommerce.slnx --no-incremental                       # exit 0 · 0 error · 8 warning (cũ: CS8604 Address/Sales; 0 mới)
dotnet test test/eCommerce.Tests --no-build                        # exit 0 · Passed 4711 / Failed 0 (trước: 4696)
dotnet test test/eCommerce.IntegrationTests --no-build \
   --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"   # exit 0 · Passed 203 / Failed 0
```

### 4. Nợ / ghi chú

- `negative-control.ps1` chưa dùng được cho lát này vì tệp chưa commit — sau khi ORCH commit, có thể chạy lại NC-1/NC-2 bằng script để ghi bảng tự động (đột biến đã chứng minh đỏ bằng tay).
- Cột `Assets/schema.sql` nằm trong `test/**` nên QA sinh lại được; migration và code sản phẩm **không** bị QA đổi.
- Chưa có probe HTTP / Playwright: lát không có endpoint/UI.

---

## Lát `W21-2c1` — đường vào B1 (verifier + factory + resolver tenant + receiver + 7 metric) — phiên `N250`

- Code được test (BE, QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/{IShipmentWebhookVerifier,ShipmentWebhookVerifierBase,WebhookIpAllowlist,WebhookVerification}.cs`, `…Application/Webhooks/{ShipmentWebhookReceiver,WebhookTenantResolver,ShipmentWebhookVerifierFactory,ShippingWebhookTelemetry,WebhookInbound}.cs`, `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs` (+7 metric, `All` 51 → 58).
- Hợp đồng: SRS TC-02, 03, 07, 13, 14, 15, 16, 25, 49, 51; `SHP-002-arch` §2.3, §3.2, §3.5, §5.1, §7; BR-001, BR-006, BR-014 (+ BR-002, BR-011, BR-012 phần B1).
- docDeviation của be (đã kiểm đúng như vậy): duplicate/conflict trả `Accepted = true`, HTTP 200, `ShipmentEventId = null`, `EventStatus = null` (phân biệt bằng metric `result` + log); `VerifyAsync` chạy trong `CurrentTenant.Change(tenantId)`; kích thước kiểm ở phạm vi host bằng `BodyLength`.
- Tệp test mới: `test/eCommerce.Tests/ShippingHub/ShippingHubWebhookB1Tests.cs` (128 ca, `FakeShipmentWebhookVerifier` kế thừa lớp cơ sở thật — 0 verifier hãng thật) · `…/ShippingHubWebhookKienTrucTests.cs` (5 ca, reflection §2.3) · `test/eCommerce.IntegrationTests/ShippingHubWebhookB1HostTests.cs` (14 ca: Host ABP thật + PostgreSQL 17 + Redis 7 Testcontainers, receiver/repo/UoW/Setting thật; KHÔNG đụng DB dev).
- Tệp sửa (nâng hằng, không giảm ca): `test/eCommerce.Tests/Reporting/RepVanHanhTests.cs` (`Metric_All_co_51_…` → `Metric_All_co_58_ten_va_4_ten_reporting`, 51 → 58 cả hai dòng) · `test/eCommerce.Tests/Observability/MetricsTests.cs` (hậu tố `_stuck` + thông điệp).

### 1. Phủ yêu cầu của lát (TC → test → tầng)

| Mã | Yêu cầu | Test (tên rút gọn) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-002-001** / TC-13 | IP ngoài allowlist ⇒ 0201/403, 0 dòng, metric `ip_not_allowed`; CIDR ranh giới/IPv6/IPv4-mapped/phần tử rác | `TC13_TC14_BR001_tu_choi_webhook_khong_hop_le_o_lop_co_so` · `TC13_BR001_allowlist_CIDR_ranh_gioi` · `TC13_BR001_receiver_IP_ngoai_allowlist__403_0201_…` · (integration) `TC13_BR001_IP_la_thi_0_dong__IP_trong_dai_co_dong__allowlist_rong_0207` · `BR001_moi_nhan_tu_choi__0_dong_ShipmentEvents_DB_that` | Unit + Integration (PG thật, Setting thật) | ✅ |
| **BR-SHP-002-001** / TC-14 | token sai/thiếu ⇒ 0202/403, so hằng thời gian, token không vào log | `TC14_BR001_TokenEquals_hang_thoi_gian_…` · `TC14_BR001_receiver_token_sai_hoac_thieu__403_0202_…` · `TC14_BR001_lop_co_so_so_token_bang_FixedTimeEquals_VerifyAsync_khong_virtual` · `BR001_chu_ky_rieng_cua_hang_chay_SAU_token_…` | Unit | ✅ |
| **BR-SHP-002-001** / TC-15 | body > `MaxWebhookBodyBytes` ⇒ 0209/413, không đọc thân, đếm BYTE, ngưỡng là Setting, Setting rác ⇒ mặc định | `TC15_BR001_kich_thuoc_*` (4) · `TC15_BR001_receiver_*` (4) · (integration) `TC15_BR001_nguong_mac_dinh_65536_byte__bang_nguong_ghi_vuot_1_byte_413_0_dong` | Unit + Integration | ✅ |
| **BR-SHP-002-001** / TC-16 | chưa cấu hình (hãng không verifier / thiếu HashToken / allowlist rỗng) ⇒ 0207 fail-closed | `TC16_BR001_BR009_thieu_cau_hinh_*` · `TC16_BR001_BR009_receiver_hang_chua_co_verifier_*` · `TC16_BR001_receiver_*` · `Factory_*` (3) · (integration) `DI_that_WP21_0_verifier_hang__ghn_ghtk_403_0207_0_dong` | Unit + Integration | ✅ |
| **BR-SHP-002-001** (thứ tự lớp) | kích thước → hãng → tenant → IP → token → parse; 6 nhãn hữu hạn + HTTP SRS §6.2; nhãn lạ ⇒ `not_configured` | `BR001_thu_tu_lop_co_dinh__…` · `BR001_dung_6_nhan_huu_han_…` · `BR001_HTTP_cua_tung_nhan_theo_SRS_6_2` · `BR001_receiver_verifier_tra_nhan_la__…` | Unit | ✅ |
| **BR-SHP-002-002** / TC-02 | gửi trùng 1.000 lần (tuần tự và song song 32 luồng) ⇒ đúng 1 dòng, 200 mỗi lần, 0 `25P02`/500, `duplicate` = 999; không event id ⇒ khoá `h:`+hash canonical | (integration) `TC02_BR002_NFR002_1000_lan_trung_TUAN_TU__…` · `…_SONG_SONG_32_luong__…` · `TC02_BR002_khong_co_event_id__khoa_h_hash__…` | Integration (PG thật) | ✅ |
| **BR-SHP-002-002** / TC-03 | cùng khoá khác hash (E8) ⇒ 200, dòng gốc nguyên, log Error `eCommerce:Messaging:0001` không payload, `payload_conflict`; song song 20 payload ⇒ 1 dòng | (integration) `TC03_BR002_E8_cung_khoa_khac_hash__…` · `TC03_BR002_E8_song_song_20_payload_khac_nhau_cung_khoa__…` | Integration | ✅ |
| **BR-SHP-002-002** (23505 theo TÊN) | `23505` khác tên/SqlState khác ⇒ NÉM LẠI, không coi là trùng | `BR002_23505_theo_TEN_index__loi_unique_khac_…` (6) · (integration) `BR002_23505_nhan_theo_TEN_index__va_khoa_chinh_…` | Unit + Integration | ✅ |
| **BR-SHP-002-006** / TC-07 (ứng dụng) | dòng lưu `RawPayloadMasked` đã che, `PayloadHash` của thân gốc, 0 payload trong log ở mọi đường (6 nhãn + thành công) | `TC07_BR006_NFR004_receiver_chen_RawPayloadMasked_da_che_…` · `TC07_BR006_NFR004_moi_duong_tu_choi_khong_log_payload_…` · (integration) `TC07_BR006_NFR004_dong_luu_da_che_hash_cua_than_goc_log_khong_payload_metadata_dung` (hàm masker: `ShippingHubWebhookMaskerTests` — `W21-2a`) | Unit + Integration | ✅ |
| **BR-SHP-002-001/006** / TC-51 | payload sai định dạng ⇒ 0203/400, 0 dòng, log có độ dài + SHA-256 body, không payload, `malformed`; lỗi lạ của verifier không bị nuốt | `TC51_BR006_BR001_parse_thieu_tracking__…` · `TC51_BR001_moi_kieu_sai_dinh_dang_deu_400_0203_0_dong` (10) · `TC51_BR001_loi_la_cua_verifier_khong_bi_nuot_thanh_400` | Unit | ✅ |
| **BR-SHP-002-011** / TC-49 | resolver `tenantCode`: (a) `host`/`HOST` ⇒ null; (b) tenant tên `host` ⇒ 0207/404 + 1 log Error + 0 dòng; (c) lạ/tắt ⇒ 0207; theo tên CHUẨN HOÁ (ABP 10.7); `ITenantStore` + `DefaultTenantStore` THẬT | `TC49a_*` (4) · `TC49b_*` (4) · `TC49c_*` · `TC49_BR011_ten_giong_host_*` · `TC49_BR011_ma_rong_*` · (integration) `TC49_BR011_resolver_THAT_voi_ITenantStore_THAT__…` | Unit + Integration | ✅ |
| **BR-SHP-002-011** (tenant của khoá) | `VerifyAsync` chạy trong `Change(tenant)`; cùng event id ở 2 tenant + host = 3 dòng; duplicate trong tenant | `BR011_BR001_VerifyAsync_chay_trong_CurrentTenant_Change__…` (unit + integration) · (integration) `BR011_cung_ProviderEventId_o_2_tenant_va_host__3_dong_rieng__…` · `BR011_BR002_receiver_ghi_TenantId_khoa_h_hash_…` | Unit + Integration | ✅ |
| **NFR-011** / TC-25 | 7 metric đúng tên SRS §13 trong `All` (58, không trùng); 7 instrument thật, `stuck` là gauge; `ChuaCoNoiPhat` đúng 5 có lý do; nhãn ⊆ `Allowed`, không `Forbidden`, 50 hãng lạ ⇒ 1 giá trị `provider` | `TC25_NFR011_*` (4) · `Metric_All_co_58_ten_va_4_ten_reporting` · `Ten_metric_theo_dung_quy_uoc_snake_case_va_hau_to_don_vi` | Unit | ✅ |
| **BR-SHP-002-014** (phần B1) | lỗi/listener ném khi ghi metric, hoặc metric `null` ⇒ kết quả không đổi | `BR014_metric_null_khong_lam_hong_ket_qua_tu_choi` · `BR014_listener_metric_nem_loi_thi_ket_qua_van_nhu_cu` | Unit | ✅ (phần B1; TC-31 đầy đủ thuộc `W21-2d`) |
| **BR-SHP-002-012** / §2.3 | 0 `[AllowAnonymous]` mới (6 kiểu Web + `SystemController.Ping` đã có, 0 ShippingHub); receiver không `IApplicationService`/`[RemoteService]`/route; Contracts 0 kiểu webhook; HttpApi không dùng receiver | `ShippingHubWebhookKienTrucTests` (5 ca) | Unit (reflection) | ✅ |

- **Ghi nhận cho ORCH (không phải lỗi lát):** `eCommerce.HttpApi.Controllers.SystemController.Ping` (`GET /api/v1/system/ping`, phase 0) có `[AllowAnonymous]` nhưng KHÔNG nằm trong phép quét nguồn của `AllowlistCongKhaiTests` (chỉ quét `Web/Controllers` + `HttpApi.Host`) — test reflection mới ghi nó vào "nền" để thấy đủ.
- **Thứ tự lớp đã đo:** token cấu hình thiếu cho 0207 chỉ sau khi IP qua lớp IP (IP lạ nhận 0201, vẫn bị từ chối) — đúng thứ tự arch §3.2, test ghi nhận.
- Chưa phủ **có chủ đích**: TC-01/04/09–12/17/22/26/34–36/44/47/52 (B2, `W21-2c2`); TC-05/18–21/27/30/31/33/38/40/42/43/50 (`W21-2d`); 23/24/28/39/45/46/48/53 (`W21-2e`); đa instance 2 process + Redis không thuộc B1 (idempotency B1 dựa unique DB — đã đo song song 32 luồng trên PG thật).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` (toàn bộ) | **4711** | **4844** | **+133** (128 + 5 kiến trúc), 0 fail, 0 xoá/skip; 2 ca cũ chỉ đổi số 51 → 58 và hậu tố `_stuck` |
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | **203** | **217** | **+14** ca `ShippingHubWebhookB1HostTests`, 0 fail |
| Domain invariant | — | — | luật Domain B1 (allowlist/token/kích thước) có ca ở `ShippingHubWebhookB1Tests` (lớp cơ sở thật) |
| Application (≥ 3: happy/sai dữ liệu/sai quyền) | — | — | receiver: happy (unit + integration), sai dữ liệu (TC-51), "sai quyền" = IP/token/tenant (TC-13/14/49) |
| API 200/401/403 | — | — | **N/A**: P10 — 0 endpoint ở WP-21 (§2.3, test kiến trúc khoá); endpoint khi P10 được duyệt |
| UI Vitest | — | — | **N/A**: không chạm UI |

### Negative control W21-2c1

> ⚠️ `negative-control.ps1` từ chối tệp chưa commit (exit 3) ⇒ đột biến áp **tay** bằng script tạm (Python): sao lưu → thay đúng 1 chuỗi → chạy test → khôi phục từ sao lưu → chạy lại. Mọi log đỏ đã mở: đỏ vì **assert** (`error CS` = 0 mọi lượt). Khôi phục chứng minh bằng `sha256` trước = sau (cột `sha256` là 16 ký tự đầu) và `sha256sum -c` toàn bộ tệp sản phẩm của lát = OK. Lệnh unit: `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookB1Tests"`; integration: `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubWebhookB1HostTests"`.

| Ngày | Mã | Tệp | sha256 | Đột biến (nhóm luật) | Khi đột biến | Sau khôi phục |
|---|---|---|---|---|---|---|
| 2026-12-14 | NC-10 | `Domain/Webhooks/ShipmentWebhookVerifierBase.cs` | `b841e458de036145` | `FixedTimeEquals(a, b)` → `a.Length == b.Length` (quyền: so token) | exit 1 — 9 ca đỏ (TC-14 `Expected: 403`…) | exit 0 — 128/128 |
| 2026-12-14 | NC-11 | `…VerifierBase.cs` | `b841e458de036145` | bỏ lớp IP (`config.MaxBodyBytes < 0 && !Contains(…)`) (quyền: IP) | exit 1 — 10 ca đỏ (TC-13 CIDR/receiver…) | exit 0 |
| 2026-12-14 | NC-12 | `Application/Webhooks/WebhookTenantResolver.cs` | `49bdc30ecb783f68` | `if (found is null)` → `|| _normalizer is not null` (bỏ chống mơ hồ `host`) | exit 1 — TC-49b đỏ (receiver chạm UoW ở ca tenant `host` — 0 dòng bị vi phạm) | exit 0 |
| 2026-12-14 | NC-13 | `Application/Webhooks/ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | bỏ `ShipmentWebhookPayloadMasker.Apply` (lưu thân thô) (BR-006) | exit 1 — TC-07 đỏ (`Strings differ`, `RawPayloadMasked` còn SĐT) | exit 0 |
| 2026-12-14 | NC-14 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | tắt kiểm `BodyLength > maxBytes` (kích thước) | exit 1 — 4 ca đỏ (TC-15 receiver, TC-07 413) | exit 0 |
| 2026-12-14 | NC-15 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | tắt kiểm byte thật của thân (tin `BodyLength` khai) | exit 1 — `TC15_…khong_tin_BodyLength_khai_thap…` | exit 0 |
| 2026-12-14 | NC-16 | `…VerifierBase.cs` | `b841e458de036145` | tắt kiểm kích thước ở lớp cơ sở | exit 1 — 3 ca đỏ (TC-15 byte/ranh giới) | exit 0 |
| 2026-12-14 | NC-17 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | `Change(tenant.TenantId)` → `Change(null)` (cách ly tenant) | exit 1 — `BR011_…VerifyAsync_chay_trong_CurrentTenant_Change` | exit 0 |
| 2026-12-14 | NC-18 | `Application/Webhooks/ShippingWebhookTelemetry.cs` | `77a14b96fe790447` | `catch (Exception)` → `when (metrics is null)` (BR-014: lỗi metric lan ra) | exit 1 — `BR014_listener_metric_nem_loi…` | exit 0 |
| 2026-12-14 | NC-19 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | bắt `23505` KHÔNG theo tên (`when (ex is not null)`) (idempotency) — unit | exit 1 — `BR002_23505_theo_TEN…` (6 InlineData) `Assert.Same` | exit 0 |
| 2026-12-14 | NC-20 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | như NC-19 — integration (PK `23505` bị nuốt) | exit 1 — `BR002_23505_nhan_theo_TEN…` `Assert.IsType<DbUpdateException>` | exit 0 — 14/14 |
| 2026-12-14 | NC-21 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | sai tên index (`UxShipmentOrderGeneration`) ⇒ duplicate không nhận ra | exit 1 — 6 ca đỏ (TC-02 ×3, TC-03 ×2, BR-011) | exit 0 |
| 2026-12-14 | NC-22 | `…ShipmentWebhookReceiver.cs` | `ac62f18c7e67ba40` | bỏ so `PayloadHash` (E8 coi như duplicate) (idempotency) | exit 1 — 2 ca đỏ (TC-03 tuần tự + song song) | exit 0 |

### 3. Cổng đã chạy (N250)

```text
dotnet build eCommerce.slnx --no-incremental                  # exit 0 · 0 error · 8 warning (CS8604 cũ Address/Sales; 0 mới — 4 warning của test mới đã sửa sau lượt build đầu)
dotnet test test/eCommerce.Tests --no-build                   # exit 0 · Passed 4844 / Failed 0 (trước: 4711)
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"   # exit 0 · Passed 217 / Failed 0 (trước: 203)
```

---

## Lát `W21-2c2` — B2 xử lý sự kiện (processor + mapper + writer + 4 ETO + factory) — phiên `N251`

- Code được test (BE, QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.Application/Webhooks/ShipmentEventProcessor.cs`, `…/Shipments/{CarrierStatusMapper,ShipmentDiscrepancyWriter,ShipmentEtoFactory}.cs`, `…Application.Contracts/Events/ShipmentDeliveryEtos.cs`, `…/Webhooks/ShippingWebhookTelemetry.cs` (+`StatusSkipped`/`LockSkipped`/`DiscrepancyDetected`), `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs` (gỡ 2 metric khỏi `ChuaCoNoiPhat`).
- Hợp đồng: SRS TC-01, 04, 09, 10, 11, 12, 17, 22, 26, 34, 35, 36, 44, 47, 48 (a), 52, phần B2 của TC-42; `SHP-002-arch` §3.3, §5.2, §7; BR-002, BR-003, BR-004, BR-006, BR-009, BR-010, BR-011, BR-013, BR-014.
- Tệp test mới: `test/eCommerce.Tests/ShippingHub/ShippingHubWebhookB2Tests.cs` (unit, 29 ca) · `test/eCommerce.IntegrationTests/ShippingHubWebhookB2HostTests.cs` (37 ca: Host ABP thật + PostgreSQL 17 + Redis 7 Testcontainers; processor/mapper/writer/repo/UoW/`IIdempotencyGuard`/khoá Redis/outbox/Setting THẬT; chỉ thêm lớp bọc ghi nhận log/metric/tên khoá xin, `GuardChen` (bọc guard thật, chèn đối thủ trước `xuLy` ⇒ `xmin` lệch), `QaHookRepoProxy` (chèn dòng mở trước `INSERT` ⇒ `23505`), verifier giả). Mỗi ca dùng mã hãng NGẪU NHIÊN. Tệp sửa: `ShippingHubWebhookB1Tests.cs` — `TC25_…_ChuaCoNoiPhat_dung_3_metric_cua_SHP002_con_4_metric_B1_B2_da_co_noi_phat` (nâng danh sách 5 → 3, đổi tên, không giảm ca).

### 1. Phủ yêu cầu của lát (TC → test → tầng)

| Mã | Yêu cầu | Test (tên rút gọn) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-002-002/003** / TC-01 | `Created` + `picked` ⇒ `Applied`, `Status = PickedUp`, `StatusSource = Webhook`, 1 ETO `ShipmentStatusChanged`, 1 bản ghi guard, xin đúng khoá `shipment-create` chờ 0; chạy lại ⇒ `AlreadyProcessed`; ETO dựng từ cột (FromStatus/OccurredAt/Correlation) | (integration) `TC01_BR001_BR002_Created_picked__Applied_…` · `TC01_BR002_chay_lai_dong_da_Applied__AlreadyProcessed_…` · (unit) `Factory_Applied_webhook_Created_PickedUp__…` · `Factory_OccurredAtUtc_khi_hang_khong_gui_gio_la_ReceivedAtUtc` | Unit + Integration (PG thật) | ✅ |
| **BR-SHP-002-004** / TC-04 | webhook `Delivered` KHÔNG đổi `Status`; `PendingConfirmStatus = Delivered`; dòng `PendingConfirmation`; 0 ETO Delivered/StatusChanged | `TC04_BR004_webhook_Delivered_khong_doi_Status__…` · (unit) `Factory_PendingConfirmation_0_ETO__BR004_…` | Integration + Unit | ✅ |
| **BR-SHP-002-003** / TC-09 | `Returned` + webhook `InTransit` ⇒ `0205`, dòng `Rejected`, log `Error` có CorrelationId, `Discrepancy(StatusMismatch)`, vận đơn nguyên (**ca khoá hành vi as-built** — xem §4 (1)) | `TC09_BR003_Returned_va_webhook_InTransit__dong_Rejected_0205_…` · (domain, đã có từ N248) `ShippingHubApplyProviderEventTests.TC09_*` | Integration + Unit | ✅ (as-built) |
| **BR-SHP-002-003** / TC-10 | đến muộn ⇒ `IgnoredStale`, không ném, log Information, metric `stale`, 0 ETO | `TC10_BR003_su_kien_den_muon__IgnoredStale_…` · `Factory_IgnoredStale_0_ETO` | Integration + Unit | ✅ |
| **BR-SHP-002-003/013** / TC-11 | `Delivered` hấp thụ + `InTransit` ⇒ `0205` + `Discrepancy` (1 ETO `DiscrepancyFound`); sự kiện 2 cùng loại ⇒ `MarkSeen`, KHÔNG dòng mới/ETO | `TC11_BR003_BR013_Delivered_hap_thu__…` | Integration | ✅ |
| **BR-SHP-002-003** (#17) | hãng báo CÙNG trạng thái ⇒ `Unchanged`: dòng `Applied`, 0 ETO, 0 Discrepancy | `BR003_hang_bao_cung_trang_thai__Unchanged_…` · `Factory_Unchanged_0_ETO` | Integration + Unit | ✅ |
| **BR-SHP-002-003** / TC-12 (E7) | `xmin` lệch ⇒ NÉM `0205`, dòng GIỮ `Received`, `AttemptCount` tăng (UoW riêng), 0 ETO, guard rollback; nhặt lại: `PickedUp` thắng ⇒ `Applied`/`InTransit`; `InTransit` thắng ⇒ `IgnoredStale`; chạm trần `MaxEventProcessAttempts` (5, so `>=`) ⇒ `Rejected` + `0205` + `AttemptCount = 5` + log `Error`; sau đó `AlreadyProcessed` | `TC12_BR003_E7_doi_thu_ghi_PickedUp_giua_chung__…` · `TC12_BR003_E7_doi_thu_nhay_InTransit__…` · `TC12_BR003_E7_cham_tran_MaxEventProcessAttempts_5__…` | Integration (guard thật + đối thủ ghi bằng kết nối thứ hai) | ✅ (sau sửa của `be`: flush trong `xuLy`, N251) |
| **NFR-010** / TC-17 | mã lạ `XYZ` ⇒ `Rejected` + `0210`, `MappedStatus = null`, `Discrepancy(UnmappedStatusCode)` với `ActualStatus = null` (D-544 Q4), 1 ETO, log `Warning` | `TC17_NFR010_ma_lạ_XYZ__…` | Integration | ✅ |
| **BR-SHP-002-011** / TC-22 | sự kiện tenant A cho mã vận đơn của B ⇒ `DeferredNoShipment`, 0 chạm dữ liệu B; sự kiện B dưới `Change(A)` ⇒ `EntityNotFoundException`; đúng tenant ⇒ `Applied`; A4: không có vận đơn ⇒ giữ `Received`, `AttemptCount` 0, 0 guard | `TC22_BR011_NFR008_su_kien_tenant_A_cho_ma_van_don_cua_B__…` · `TC22_A4_khong_co_van_don__DeferredNoShipment_…` | Integration | ✅ |
| **NFR-006** / TC-26 | mọi dòng log của B2 mang `CorrelationId=` ở 4 đường (Applied nhảy bước / stale / 0205 / 0210) | `TC26_NFR006_moi_dong_log_B2_mang_CorrelationId_o_4_duong` | Integration | ✅ |
| **BR-SHP-002-003** / TC-34 | `Created` + `InTransit` ⇒ `Applied`, log `Warning` (From/To), metric `shipping_status_skipped_total{from,to}`, ETO `FromStatus = Created` | `TC34_BR003_D119_Created_va_webhook_InTransit__…` | Integration | ✅ |
| **BR-SHP-002-003/004** / TC-35 | `PickedUp` + `Delivered` ⇒ `PendingConfirmation`, `Status` giữ `PickedUp`, `ConfirmedAtUtc = null`, 0 ETO | `TC35_BR003_BR004_D119_PickedUp_va_webhook_Delivered__…` | Integration | ✅ |
| **BR-SHP-002-003** / TC-36 | 4 cặp không đến được (`Cancelled` khi `InTransit`; `Returning → Delivered`; `InTransit → PickedUp`; `DeliveryFailed → InTransit`) ⇒ `0205` + `Rejected` + `Discrepancy`; `(Created, Cancelled, Webhook)` ⇒ `Applied`; `(Created, Cancelled, Reconciliation)` ⇒ `Applied` và ETO chỉ `ShipmentStatusChanged` | (unit) `TC36_BR003_dich_khong_den_duoc_NEM_0205_…` (4) · `TC36_BR003_Created_Cancelled_Reconciliation__…` · (integration) `TC36_BR003_dich_khong_den_duoc__Rejected_0205_…` (4) · `TC36_BR003_D541_Created_va_webhook_Cancelled__…` | Unit + Integration | ✅ |
| **BR-SHP-002-004** (webhook không phát Delivered/Returned) | trên MỌI cặp (từ, đích) × nguồn `Webhook`/`Pull`: không bao giờ `Status = Delivered/Returned` mới, không `ShipmentDelivered/ReturnedEto`; Reconciliation ⇒ 2 ETO, StatusChanged trước; `ShipmentReturnedEto` không có COD | (unit) `BR004_webhook_va_pull_KHONG_BAO_GIO_phat_Delivered_Returned_ETO_…` (2) · `Factory_Reconciliation_Delivered__2_ETO_…` · `Factory_Reconciliation_Returned__2_ETO_…` · `Factory_Delivered_Returned_tu_Shipment_khong_phai_Reconciliation_NEM_…` · `Factory_StatusChanged_NEM_…` · `Factory_DiscrepancyFound_sao_chep_…` | Unit | ✅ |
| **BR-SHP-002-010/003/014** / TC-44 | `Created` + khoá `shipment-create` (Redis THẬT) bận ⇒ `DeferredLockBusy`, giữ `Received`, `AttemptCount` 0, vận đơn nguyên, 0 ETO, 0 guard, `lock_skipped_total{module="shipping"}` +1, log Information, xin khoá chờ 0; nhả khoá ⇒ `Applied`; khoá của host không chặn tenant A | `TC44_BR010_BR003_BR014_Created_khoa_shipment_create_ban__…` · `TC44_BR011_khoa_host_cua_cung_don_khong_chan_van_don_tenant_A` | Integration | ✅ |
| **BR-SHP-002-003/010** / TC-47 | `PickedUp` + khoá bận vẫn `Applied`, khoá ghi 0 lần xin | `TC47_BR003_BR010_PickedUp_khoa_shipment_create_ban_van_Applied_InTransit__…` | Integration | ✅ |
| **BR-SHP-002-006/004** / TC-48 (a) | 4 ETO gắn `INotificationEvent`; mỗi thuộc tính có cột nguồn (bảng ánh xạ → thuộc tính tồn tại trên entity); ngoại lệ đúng {`FromStatus`} trên 3 ETO trạng thái; thêm thuộc tính giả/ngoại lệ trái phép/cột không có ⇒ bộ kiểm báo đỏ; `ShipmentReturnedEto` không COD | `TC48a_BR006_BR004_ca_4_ETO_gan_INotificationEvent_…` · `TC48a_BR006_moi_thuoc_tinh_ETO_co_cot_nguon__ngoai_le_DUNG_la_FromStatus_…` · `TC48a_BR006_them_thuoc_tinh_gia_khong_cot_VAO_ETO__bo_kiem_bao_do` · `TC48a_BR004_ShipmentReturnedEto_KHONG_co_CodAmount_…` | Unit (reflection) | ✅ |
| **BR-SHP-002-009** / TC-52 | mapper theo NGÀY UTC; dòng tenant thắng; xoá ⇒ đọc dòng dùng chung qua `Change(null)`; `23:30Z` ngày 14 ⇒ `null`/`Rejected 0210`/`Unmapped`, `00:10Z` ngày 15 ⇒ có hiệu lực; biên `EffectiveFrom ≤ ngày < EffectiveTo`; khung chồng ⇒ `EffectiveFrom` muộn nhất; mã/hãng khác không lẫn; khớp chính xác; thời điểm `Local`/mã rỗng ⇒ `ArgumentException` | (integration) `TC52_BR009_NFR010_dong_tenant_thang__…` · `TC52_BR009_bien_EffectiveFrom_EffectiveTo__…` · `TC52_BR009_NFR010_qua_ProcessAsync__…` · (unit) `TC52_BR009_Mapper_tu_choi_thoi_diem_Local_…` · `TC52_BR009_IsEffectiveOn_bien_theo_ngay_UTC` (5) | Integration + Unit | ✅ |
| **BR-SHP-002-013/003** / TC-42 (phần B2) | `23505` `UX_…_Kind_Open` (đua) ⇒ `LastSeenAtUtc` dời ở UoW riêng, NÉM LẠI chính `23505` (không `25P02`), `AttemptCount` 1, giữ `Received`, vận đơn nguyên, 0 ETO, 0 metric; `UX_…_Kind_RunId` (dòng đã xử lý) ⇒ log Information, dòng nguyên; lỗi lạ không phải `23505` theo tên ⇒ không bị nuốt | `TC42_BR013_BR003_B2_ca_dua_23505_UX_Open__…` · `TC42_BR013_B2_23505_UX_RunId_khong_thay_dong_mo__…` · `TC42_B2_loi_la_tu_repo_Discrepancy_khong_phai_23505_ten__…` | Integration | ✅ |
| **BR-SHP-002-002** (guard B2) | guard `TraVeKetQuaCu` ⇒ `Duplicate` (giữ `Received`, `duplicate` +1); `XungDotPayload` ⇒ `Rejected` + `eCommerce:Messaging:0001`, log `Error` không payload, metric `payload_conflict` | `BR002_guard_TraVeKetQuaCu__Duplicate_…` · `BR002_E8_guard_XungDotPayload__…` | Integration | ✅ |
| **NFR-011** / TC-25 (nâng) | `ChuaCoNoiPhat` còn đúng 3 metric SRS §13 (`reconcile_failed`, `shipments_stuck`, `webhook_missing`); `status_skipped`/`reconcile_discrepancy` đã có điểm phát | `TC25_NFR011_ChuaCoNoiPhat_dung_3_metric_cua_SHP002_con_4_metric_B1_B2_da_co_noi_phat` | Unit | ✅ |
| **BR-SHP-002-012** / §2.3 (P10) | `ShipmentEventProcessor` tồn tại, public, transient, 0 `IApplicationService`/`[RemoteService]`/`[AllowAnonymous]`/`[Http*]`, đường vào công khai duy nhất `ProcessAsync`; mapper + writer cũng không thành endpoint; enum outcome 11 giá trị ổn định; 0 `[AllowAnonymous]` mới (ca cũ `BR012_2_3_*` tự phủ processor) | `BR012_P10_ShipmentEventProcessor_ton_tai_…` · `ShipmentEventProcessOutcome_11_gia_tri_on_dinh` · `ShippingHubWebhookKienTrucTests` (5 ca cũ) | Unit (reflection) | ✅ |
| **BR-SHP-002-014** (B2) | điểm phát `lock_skipped`/`status_skipped`/`discrepancy` kiểm bằng `MeterListener` thật; lỗi metric không lan (đã khoá ở `Telemetry` từ W21-2c1) | trong `TC44_…` / `TC34_…` / `TC09_…` / `TC17_…` / `TC42_…` (metric = 0 khi rollback) | Integration | ✅ (TC-31 đầy đủ thuộc `W21-2d`) |

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` (toàn bộ) | **4844** | **4873** | **+29** (`ShippingHubWebhookB2Tests`), 0 fail, 0 xoá/skip; `TC25_…` chỉ đổi danh sách/tên |
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | **217** | **254** | **+37** ca `ShippingHubWebhookB2HostTests` (35 ở lượt 1 — gồm 3 ca TC-12 đã xanh sau sửa của `be` — và 2 ca guard ở lượt 2), 0 fail |
| Domain invariant | — | — | luật máy trạng thái giao đã có ca ở `ShippingHubApplyProviderEventTests`/`ShipmentDeliveryStateMachine` (W21-2a); lát này phủ bảng cặp × nguồn qua factory |
| Application (≥ 3: happy/sai dữ liệu/sai quyền) | — | — | processor: happy (TC-01/34), sai dữ liệu (TC-17 mã lạ, E8 xung đột payload), "sai quyền" = sai tenant (TC-22, fail-closed `EntityNotFoundException`) |
| API 200/401/403 | — | — | **N/A**: P10 — 0 endpoint ở WP-21 (§2.3, test kiến trúc khoá) |
| UI Vitest | — | — | **N/A**: không chạm UI |

### Negative control W21-2c2

> `negative-control.ps1` chạy được (tệp đã commit `ca8883ca`); chạy từ PowerShell (không có lỗi `//` của Git Bash). Mọi log đỏ đã mở: đỏ vì **assert** (`error CS` = 0 mọi lượt). Khôi phục chứng minh bằng `sha256` (16 ký tự đầu) trước = sau; log ở `artifacts/negative-control/`.

| Ngày | Mã | Tệp | sha256 | Đột biến (nhóm luật) | Khi đột biến | Sau khôi phục |
|---|---|---|---|---|---|---|
| 2026-12-14 | NC-23 | `Webhooks/ShipmentEventProcessor.cs:128` | `660a1e10be5fff35` | `if (probe.Status == Created)` → `… && probe.OrderId == Guid.Empty` (bỏ nhánh khoá `shipment-create`; idempotency/trạng thái) | exit 1 — `TC44_…` đỏ (1/2) | exit 0 — 2/2 |
| 2026-12-14 | NC-24 | `…ShipmentEventProcessor.cs:128` | `660a1e10be5fff35` | `Created` → `Created \|\| PickedUp` (xin khoá cả khi ≠ Created) | exit 1 — `TC47_…` đỏ (1/1) | exit 0 — 1/1 |
| 2026-12-14 | NC-25 | `…ShipmentEventProcessor.cs` | `660a1e10be5fff35` | `var exhausted = await BumpAttemptAsync(…)` → `= false` (E7 nhận nhưng không tăng đếm; trạng thái) | exit 1 — 3 ca `TC12_…` đỏ (3/3) | exit 0 — 3/3 |
| 2026-12-14 | NC-26 | `…ShipmentEventProcessor.cs` | `660a1e10be5fff35` | `count >= max` → `count > max` (trần `MaxEventProcessAttempts`) | exit 1 — `TC12_…cham_tran…` đỏ (1/3) | exit 0 — 3/3 |
| 2026-12-14 | NC-27 | `…ShipmentEventProcessor.cs` | `660a1e10be5fff35` | bước 0 không thấy vận đơn mà `BumpAttemptAsync` (A4: chưa khớp ≠ lỗi xử lý) | exit 1 — 2 ca `TC22_…` đỏ (2/2) | exit 0 — 2/2 |
| 2026-12-14 | NC-28 | `Shipments/CarrierStatusMapper.cs` | `15c0faa32417c8c1` | `Change(null)` → `Change(_currentTenant.Id)` (không đọc được dòng dùng chung; tenant) | exit 1 — `TC52_…dong_tenant_thang…` đỏ (1/3) | exit 0 — 3/3 |
| 2026-12-14 | NC-29 | `…CarrierStatusMapper.cs` | `15c0faa32417c8c1` | `day < m.EffectiveTo` → `<=` (biên khung hiệu lực) | exit 1 — `TC52_…bien_EffectiveFrom_EffectiveTo…` đỏ (1/3) | exit 0 — 3/3 |
| 2026-12-14 | NC-30 | `Shipments/ShipmentDiscrepancyWriter.cs` | `310ca62814d98a91` | `throw;` sau MarkSeen → trả `SeenAgain` (writer không ném lại `23505`; idempotency) | exit 1 — 2 ca `TC42_…` đỏ (2/3) | exit 0 — 3/3 |
| 2026-12-14 | NC-31 | `Shipments/ShipmentEtoFactory.cs` | `9fd822aeb09d99cc` | `StatusSource == Reconciliation` → `!=` (Delivered/Returned ETO sai nguồn; BR-004) | exit 1 — 2 ca `Factory_Reconciliation_*` đỏ | exit 0 — 29/29 |
| 2026-12-14 | NC-32 | `…ShipmentEtoFactory.cs` | `9fd822aeb09d99cc` | `RequireConfirmed` bỏ kiểm `StatusSource != Reconciliation` (BR-004) | exit 1 — `Factory_Delivered_Returned_tu_Shipment_khong_phai_Reconciliation_NEM_…` đỏ | exit 0 — 29/29 |
| 2026-12-14 | NC-33 | `Contracts/Events/ShipmentDeliveryEtos.cs` | `4221f18261992b75` | thêm thuộc tính không cột vào `ShipmentReturnedEto` (BR-006) | exit 1 — `TC48a_…moi_thuoc_tinh_ETO_co_cot_nguon…` đỏ | exit 0 — 29/29 |
| 2026-12-14 | NC-34 | `…ShipmentDeliveryEtos.cs` | `4221f18261992b75` | `ShipmentDiscrepancyFoundEto` bỏ `: INotificationEvent` | exit 1 — `TC48a_…gan_INotificationEvent…` đỏ | exit 0 — 29/29 |
| 2026-12-14 | NC-35 | `…ShipmentEventProcessor.cs` | `660a1e10be5fff35` | bỏ điểm phát `LockSkipped` (BR-014 quan sát) | exit 1 — `TC44_…` đỏ (`lock_skipped_total` 0 ≠ 1) | exit 0 — 2/2 |
| 2026-12-14 | NC-36 | `…ShipmentEventProcessor.cs` | `660a1e10be5fff35` | bỏ điểm phát `StatusSkipped` | exit 1 — `TC34_…` đỏ | exit 0 — 1/1 |
| 2026-12-14 | NC-37 | `…ShipmentEventProcessor.cs:281` | `660a1e10be5fff35` | nhánh guard `TraVeKetQuaCu` trả `DeferredInProgress` thay `Duplicate` (idempotency) | exit 1 — `BR002_guard_TraVeKetQuaCu__Duplicate_…` đỏ (1/2) | exit 0 — 2/2 |
| 2026-12-14 | NC-38 | `…ShipmentEventProcessor.cs` | `660a1e10be5fff35` | `XungDotPayload` ghi mã `0210` thay `eCommerce:Messaging:0001` (E8) | exit 1 — `BR002_E8_guard_XungDotPayload__…` đỏ (1/2) | exit 0 — 2/2 |

### 3. Cổng đã chạy (N251, lượt 2)

```text
dotnet build eCommerce.slnx --no-incremental                  # exit 0 · 0 error · 8 warning (CS8604 cũ Sales; 0 mới)
dotnet test test/eCommerce.Tests --no-build                   # exit 0 · Passed 4873 / Failed 0 (trước: 4844)
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"   # exit 0 · Passed 254 / Failed 0 (trước: 217; 252 khi commit ca8883ca + 2 ca guard)
git diff --stat -- modules shared src                         # rỗng sau 16 NC (sha256 tệp code trước = sau ở mọi NC)
```

### 4. Ca khoá hành vi as-built — CHỜ `ba` chốt (docDeviation của `be`)

1. **TC-09**: SRS ghi "`BusinessException` `0205`"; as-built `ProcessAsync` bắt lỗi miền TRONG `xuLy` và TRẢ `Outcome = Rejected` (dòng `Rejected` + `Discrepancy` commit), không ném ra ngoài. Khoá bởi `TC09_…`, `TC11_…`, `TC36_…` (integration). Việc domain NÉM `0205` có ca ở `ShippingHubApplyProviderEventTests`.
2. **`Discrepancy(StatusMismatch)` cho mọi `0205` trừ `MissingCarrierReason`** (SRS §12 chỉ nói "lệch"): khoá bởi `TC09_…`/`TC11_…`/`TC36_…` (có dòng lệch, `Expected` = trạng thái giữ, `Actual` = đích) và `DocDeviation_DeliveryFailed_khong_co_verifier__…` (0 dòng lệch).
3. **`DeliveryFailed` đọc "lý do hãng" qua `ParseAsync` trên thân ĐÃ CHE**: WP-21 có 0 verifier hãng thật ⇒ webhook `DeliveryFailed` luôn `Rejected 0205` (`reason = MissingCarrierReason`); verifier có lý do ⇒ `Applied`; verifier ném / lý do rỗng ⇒ fail-closed `0205` — `DocDeviation_DeliveryFailed_*` (5 ca).
4. **`ShipmentEventProcessOutcome.DeferredNoShipment` đọc lại vận đơn TRƯỚC guard** (arch ghi sau): chỉ nhánh bước 0 được test (`TC22_A4_…`); nhánh "vận đơn biến mất giữa bước 0 và 3" chưa có ca (không dựng được cửa sổ đua mà không sửa code) — nợ.

### 5. Nợ / ghi chú

- Lượt 2 đã thêm ca cho `TraVeKetQuaCu ⇒ Duplicate` và `XungDotPayload` (2 ca, NC-37/38) — nợ cũ của lượt 1 đóng.
- Chưa phủ **có chủ đích** (lát sau): TC-05/18–21/27/30/31/33/38/40/42 (phần B3)/43/50 (`W21-2d`); 23/24/28/39/45/46/48 (b)/53 (`W21-2e`); đa instance 2 process + Redis (idempotency B2 dựa guard + `xmin` — đã đo bằng guard/Redis thật và đối thủ ghi song song 1 kết nối).
- NC làm bằng `negative-control.ps1` (đạt exit 0 cả 16 lượt); nợ #7 của N250 (chạy lại bằng script) đã đóng cho các NC mới.

---

## Lát `W21-2d0` — 3 CHECK `ShpDiscrepancies` + `ShipmentDiscrepancyFoundEto.ActualCurrency` + migration `Added_ShippingHub_DiscrepancyChecks` — phiên `N252`

- Code được test (BE đã xong + ĐÃ ÁP lên DB dev, chưa commit; QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs` (khối `ShipmentDiscrepancy`: 3 `HasCheckConstraint`), `…Domain.Shared/ShippingHubConsts.cs` (`CheckNames.DiscrepancyActualStatus`/`DiscrepancyActualCurrency`/`DiscrepancyActualAmountCurrency`), `…Application.Contracts/Events/ShipmentDeliveryEtos.cs` (`ShipmentDiscrepancyFoundEto.ActualCurrency`, thêm CUỐI), `…Application/Shipments/ShipmentEtoFactory.cs` (`DiscrepancyFound` chép `d.ActualCurrency`), `src/eCommerce.EntityFrameworkCore/Migrations/20261214091433_Added_ShippingHub_DiscrepancyChecks.cs` + snapshot.
- Hợp đồng test: `D-545` Q13 (trường `mustBeRedWhenViolated` — vi phạm CHECK phải ĐỎ theo tên) + `D-544` Q4 (`ActualStatus` bắt buộc cho `StatusMismatch`/`WebhookOnly`), Q5 (`ActualCurrency` riêng, không mượn `Currency`); `SHP-002-arch` §4/§4.2/§7 hàng `W21-2d0`; BR-SHP-002-006 (ETO), BR-SHP-002-007 (tiền), BR-SHP-002-013 (lệch).
- Tệp test mới: không (mọi ca nằm trong tệp hiện có theo khuôn các lát trước). Tệp sửa/thêm ca: `test/eCommerce.IntegrationTests/PostgreSqlShippingHubShp002SchemaTests.cs` (+27 ca) · `PostgreSqlShippingHubSchemaTests.cs` (+3 InlineData, +1 assert lịch sử migration trong ca có sẵn) · `PostgreSqlShippingHubSeedTests.cs` (+1 ca, migration THẬT) · `test/eCommerce.Tests/ShippingHub/ShippingHubWebhookB2Tests.cs` (+2 ca, +1 dòng bảng ánh xạ ETO) · `ShippingHubModelTests.cs` (+3 InlineData, +1 ca, nâng hằng 12→15) · `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` (+3 dòng) · `test/eCommerce.IntegrationTests/Assets/schema.sql` (sinh lại bằng `dotnet ef migrations script -p src/eCommerce.EntityFrameworkCore -s src/eCommerce.DbMigrator`; diff đúng +12 dòng = migration mới, 0 dòng cũ đổi).

### 1. Phủ yêu cầu của lát (TC → test → tầng)

| Mã | Yêu cầu | Test (tên rút gọn) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-002-013** / D-545 (1) | `ShpDiscrepancies` có ĐÚNG 3 CHECK đích danh (trước migration: 0), tên khớp hằng `CheckNames`, biểu thức đúng chữ D-544 (`ARRAY[0, 2]`, `^[A-Z]{3}$`, `ActualAmount IS NULL OR ActualCurrency IS NOT NULL`); toàn `Shp*` = 15 CHECK (12 + 3); tên có mặt trong DB đích danh | `W212d0_ShpDiscrepancies_co_dung_3_CHECK_dich_danh_ten_khop_hang_va_bieu_thuc_dung__toan_Shp_15_CHECK` · `G3_G6_CHECK_dich_danh_ton_tai` (+3 InlineData) | Integration (PG thật) | ✅ |
| **BR-SHP-002-013** / D-544 Q4 (2) | `StatusMismatch (0)` / `WebhookOnly (2)` + `ActualStatus` NULL ⇒ `23514` đúng tên `CK_ShpDiscrepancies_ActualStatus`, 0 dòng | `W212d0_CK_ActualStatus_StatusMismatch_WebhookOnly_thieu_ActualStatus_23514` (2) | Integration | ✅ |
| **BR-SHP-002-013** / D-544 Q4 (2') | đối chứng: `StuckInTransit 1`, `AmountMismatch 3`, `UnmappedStatusCode 4`, giữ chỗ `UnmatchedEvent 5` ghi được với `ActualStatus` NULL; `0`/`2` CÓ `ActualStatus` lọt | `W212d0_CK_ActualStatus_Kind_khac_hoac_co_ActualStatus_ghi_duoc` (6) | Integration | ✅ |
| **BR-SHP-002-007** / D-544 Q5 (3) | `ActualCurrency` sai định dạng (`vnd`, `Vnd`, `V1D`, `US$`, `VN`, rỗng) ⇒ `23514` `CK_ShpDiscrepancies_ActualCurrency` | `W212d0_CK_ActualCurrency_sai_dinh_dang_23514` (6) | Integration | ✅ |
| **BR-SHP-002-007** / D-544 Q5 (3') | `VND`/`USD` lọt; `NULL` lọt khi không có `ActualAmount` | `W212d0_CK_ActualCurrency_hop_le_hoac_NULL_khi_khong_co_ActualAmount_lot` (3) | Integration | ✅ |
| **BR-SHP-002-007** / D-544 Q5 (4) | `ActualAmount` có giá trị (kể cả `0`) + `ActualCurrency` NULL ⇒ `23514` `CK_ShpDiscrepancies_ActualAmount_Currency` — kể cả khi `Currency` của ta có giá trị (không mượn `Currency`) | `W212d0_CK_ActualAmount_Currency_co_so_tien_thieu_loai_tien_23514__khong_muon_Currency_cua_ta` (3) | Integration | ✅ |
| **BR-SHP-002-007** / D-544 Q5 (4') | đủ cả hai lọt (kể cả `VND` vs `USD` — không quy đổi); không số tiền ⇒ `ActualCurrency` tuỳ ý | `W212d0_CK_ActualAmount_Currency_du_hai_ve_lot_ke_ca_khac_loai_tien_voi_Currency` (3) · `W212d0_CK_ActualAmount_Currency_khong_co_so_tien_thi_ActualCurrency_tuy_y__…` | Integration | ✅ |
| D-545 (5) — migration expand-only (tĩnh) | phần `schema.sql` của migration mới: đúng 3 `ALTER TABLE "ShpDiscrepancies" ADD CONSTRAINT … CHECK`, 1 dòng lịch sử, 0 `DROP/CREATE/ADD COLUMN/ALTER COLUMN/UPDATE/DELETE`, 0 bảng khác; TC-41 (a) nâng: đúng HAI migration sau SHP-001 | `W212d0_migration_chi_3_ADD_CONSTRAINT_CHECK_tren_ShpDiscrepancies__expand_only_khong_dung_bang_khac` · `TC41_migration_SHP002_khong_ALTER_UPDATE_INSERT_hay_index_tren_ShpShipments` (sửa 1→2) | Integration (tĩnh) | ✅ |
| D-545 (5') — migration trên dữ liệu (động) | DB phụ: dòng lệch HỢP LỆ đủ 5 `Kind` ⇒ áp migration thành công, dữ liệu 0 đổi, 3 CHECK + 1 dòng lịch sử; DB phụ 2: dòng VI PHẠM có từ trước ⇒ `23514` NGUYÊN KHỐI (0 CHECK, 0 dòng lịch sử, dòng gốc còn) — không âm thầm bỏ qua | `W212d0_migration_ap_len_du_lieu_hop_le_thanh_cong_0_doi__len_dong_vi_pham_that_bai_23514_nguyen_khoi` | Integration (2 DB phụ) | ✅ |
| D-545 (5'') — migration THẬT | `DbMigrator` thật tạo đúng 3 CHECK + dòng lịch sử `Added_ShippingHub_DiscrepancyChecks` (khoá `schema.sql` không trôi khỏi migration) ; `TC_M8_Migration_…` thêm assert lịch sử | `W212d0_that_migration_DbMigrator_tao_dung_3_CHECK_ShpDiscrepancies_va_dong_lich_su` · `TC_M8_Migration_Added_ShippingHub_da_co_trong_lich_su_va_co_dung_8_bang` | Integration (DbMigrator thật) | ✅ |
| **BR-SHP-002-006** / TC-48 (a) + D-544 Q5 (6) | mọi thuộc tính ETO có cột nguồn — nay gồm `ActualCurrency` ⇒ cột `ShipmentDiscrepancy.ActualCurrency` (bảng ánh xạ +1 dòng; thiếu dòng ⇒ "bảng lạc hậu"/"KHÔNG có dòng nguồn"); `ActualCurrency` kiểu `string?`, thuộc tính khai báo CUỐI (additive) | `TC48a_BR006_moi_thuoc_tinh_ETO_co_cot_nguon__ngoai_le_DUNG_la_FromStatus_…` (có sẵn, nay phủ cả `ActualCurrency`) · `TC48a_D545_ShipmentDiscrepancyFoundEto_ActualCurrency_la_string_nullable_them_cuoi_va_co_cot_nguon` | Unit (reflection) | ✅ |
| **BR-SHP-002-007** / D-544 Q5 (7) | `ShipmentEtoFactory.DiscrepancyFound` chép ĐÚNG `ActualCurrency` của dòng (USD ≠ `Currency` VND — gán nhầm `d.Currency` ⇒ đỏ); không `ActualAmount` ⇒ `ActualCurrency` null (không điền giả) | `Factory_DiscrepancyFound_sao_chep_ActualCurrency_rieng_khac_Currency_cua_ta__D544_Q5` · `Factory_DiscrepancyFound_sao_chep_dung_cot_cua_dong_lech` (mở rộng: `Currency`/`ActualCurrency` null) | Unit | ✅ |
| D-545 (8) — CHECK ⇄ miền | tập `Kind` trong SQL EF sinh của `CK_…_ActualStatus` = tập `Kind` mà ctor `ShipmentDiscrepancy` NÉM khi `actualStatus = null` = đúng {0, 2} (đổi số enum hoặc đổi một phía ⇒ đỏ) | `D545_CK_ActualStatus_tap_Kind_trong_SQL_EF_khop_dung_tap_Kind_ma_Domain_NEM_khi_ActualStatus_null` · `G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc` (+3 InlineData) · `G3_G6_ten_CHECK_trong_Consts_khop_dung_15_cai` (đổi tên, 12→15) | Unit (mô hình EF) | ✅ |
| Cổng ràng buộc chưa ánh xạ | 3 CHECK mới (khớp regex `CONSTRAINT "…" CHECK` của `RangBuocDbChuaAnhXaTests`) phải có dòng kèm lý do — nếu không cổng ĐỎ; domain đã NÉM trước ⇒ vi phạm DB = lỗi lập trình | `RangBuocDbChuaAnhXaTests` (+3 dòng ở `Data/RangBuocChuaAnhXa.txt`) | Unit (cổng) | ✅ |

- Tổng yêu cầu của lát: 8 mục D-545 (1–8) + cổng ràng buộc · đã phủ: **tất cả** · chưa phủ: **0**.
- Chưa phủ **có chủ đích**: writer/processor ghi `ActualCurrency` thật (job đối soát `W21-2d` mới sinh `AmountMismatch`); hành vi consumer `REC-003` đọc `ActualCurrency` (ngoài WP-21).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` (toàn bộ) | **4873** | **4879** | **+6**, 0 fail, 0 xoá/skip/nới: B2 +2 ca, ModelTests +1 ca +3 InlineData; đổi tên `…khop_dung_12_cai` → `…15_cai` + nâng hằng 12→15 trên ca có sẵn; `RangBuocChuaAnhXa.txt` +3 dòng (không phải ca) |
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | **254** | **285** | **+31**: `…Shp002SchemaTests` +27 (gồm 2 DB phụ) · `…ShippingHubSchemaTests` +3 InlineData · `…ShippingHubSeedTests` +1 (DbMigrator thật); 0 ca bị bỏ; TC-41 (a) chỉ đổi hằng 1→2 |
| Domain invariant | — | — | luật miền (ctor `ShipmentDiscrepancy` NÉM thiếu `ActualStatus`/`ActualCurrency`) đã có ca ở `ShippingHubSoTheoDoiHamThuanTests` (W21-2a); lát này thêm ca KHỚP CHECK ⇄ miền (D545_…) |
| Application / API 200-401-403 | — | — | **N/A**: lát chỉ là schema + ETO; 0 app service/endpoint mới (P10) |
| UI Vitest | — | — | **N/A**: không chạm UI |

### Negative control W21-2d0

> `negative-control.ps1` chạy từ PowerShell sau commit điểm xanh `8bbc6b71` (tệp đích sạch). Lệnh test KHÔNG có `--no-build` (đột biến phải được biên dịch/sao chép lại) và dùng bộ lọc hẹp. Mọi log đỏ đã mở (`artifacts/negative-control/`): đỏ vì **assert**, `error CS` = 0 mọi lượt; khôi phục chứng minh bằng `sha256` (16 ký tự đầu) trước = sau + `git status` sạch. ⚠️ Test integration đọc `Assets/schema.sql` TĨNH ⇒ đột biến ở tệp mô hình EF chỉ làm đỏ tầng unit; tầng DB được đột biến ở `schema.sql` (NC-39b/40) và ở migration (NC-42, ca `DbMigrator` thật).

| Ngày | Mã | Tệp:dòng | sha256 | Đột biến (nhóm luật) | Khi đột biến | Sau khôi phục |
|---|---|---|---|---|---|---|
| 2026-12-14 | NC-39 | `…EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs:366` | `91da53a9256065dd` | CHECK `ActualStatus`: bỏ `WebhookOnly` khỏi `NOT IN (…)` (trạng thái: lệch thiếu trạng thái hãng lọt) | exit 1 — 2 đỏ: `G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc(…ActualStatus…)` + `D545_CK_ActualStatus_tap_Kind_trong_SQL_EF_khop_dung_tap_Kind_ma_Domain_NEM_…` (`ShippingHubModelTests`, 2/59) | exit 0 — 59/59 |
| 2026-12-14 | NC-39b | `test/eCommerce.IntegrationTests/Assets/schema.sql:5411` | `27a1a978a51b043f` | `"Kind" NOT IN (0, 2)` → `NOT IN (0)` ở `CK_ShpDiscrepancies_ActualStatus` (trạng thái, tầng DB) | exit 1 — 2 đỏ: `W212d0_CK_ActualStatus_…23514(kind: 2)` (`WebhookOnly` thiếu `ActualStatus` lọt) + `W212d0_ShpDiscrepancies_co_dung_3_CHECK_…` (`ARRAY[0, 2]`) (2/28) | exit 0 — 28/28 |
| 2026-12-14 | NC-40 | `…/Assets/schema.sql:5407` | `27a1a978a51b043f` | bỏ nguyên dòng `ADD CONSTRAINT "CK_ShpDiscrepancies_ActualAmount_Currency"` (tiền: số tiền hãng mất loại tiền) | exit 1 — 6 đỏ: `W212d0_CK_ActualAmount_Currency_co_so_tien_thieu_loai_tien_23514…` ×3, tên đích danh/đếm CHECK, `…migration_chi_3_ADD_CONSTRAINT…`, `…migration_ap_len_du_lieu…` (6/28) | exit 0 — 28/28 |
| 2026-12-14 | NC-40b | `…/ShippingHubDbContextModelCreatingExtensions.cs:370` | `91da53a9256065dd` | CHECK `ActualAmount_Currency` → `"ActualAmount" IS NULL` (vô nghĩa; tiền) | exit 1 — `G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc(…ActualAmount_Currency…)` đỏ (1/59) | exit 0 — 59/59 |
| 2026-12-14 | NC-41 | `…Application/Shipments/ShipmentEtoFactory.cs:207` | `57ae130e6c1e9ec2` | `ActualCurrency = d.ActualCurrency` → `= d.Currency` (consumer đọc số tiền hãng bằng loại tiền của ta; tiền) | exit 1 — `Factory_DiscrepancyFound_sao_chep_ActualCurrency_rieng_khac_Currency_cua_ta__D544_Q5` đỏ (1/31) | exit 0 — 31/31 |
| 2026-12-14 | NC-42 | `src/eCommerce.EntityFrameworkCore/Migrations/20261214091433_Added_ShippingHub_DiscrepancyChecks.cs:19` | `e6d067cf18eff251` | `Up()` đổi tên CHECK `…ActualCurrency` → `…ActualCurrencyX` (migration THẬT tạo sai tên) | exit 1 — `W212d0_that_migration_DbMigrator_tao_dung_3_CHECK_…` đỏ (`Expected …ActualCurrency` / `Actual …ActualCurrencyX`) (1/1) | exit 0 — 1/1 |

Lệnh test: NC-39/40b `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModelTests` · NC-41 `… --filter FullyQualifiedName~ShippingHubWebhookB2Tests` · NC-39b/40 `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~W212d0` · NC-42 `… --filter FullyQualifiedName~W212d0_that_migration`. Chạy lại cả 5 nhóm luật quan trọng của lát đều đã có đỏ → xanh (trạng thái, tiền, CHECK ⇄ miền, ETO, migration thật).

### 3. Cổng đã chạy (N252, lượt QA + NC)

```text
dotnet ef migrations script -p src/eCommerce.EntityFrameworkCore -s src/eCommerce.DbMigrator -o test/eCommerce.IntegrationTests/Assets/schema.sql   # exit 0 · diff +12 dòng (migration mới), 0 dòng cũ đổi
dotnet build eCommerce.slnx --no-incremental                  # exit 0 · 0 error · 8 warning (CS8604 cũ Address/Sales; 0 mới)
dotnet test test/eCommerce.Tests --no-build                   # exit 0 · Passed 4879 / Failed 0 (trước: 4873)
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"   # exit 0 · Passed 285 / Failed 0 (trước: 254)
negative-control.ps1 NC-39, 39b, 40, 40b, 41, 42             # exit 0 cả 6 lượt (đỏ → xanh); sha256 tệp đích trước = sau; git status sạch
```

### 4. Ghi chú / lệch tài liệu

- **Bảng khoá cứng buộc nâng (không phải nới):** `G3_G6_ten_CHECK_trong_Consts_khop_dung_12_cai` (12→15, đổi tên), `RangBuocChuaAnhXa.txt` (+3 — cổng ràng buộc DB chưa ánh xạ sẽ ĐỎ nếu thiếu), TC-41 (a) (1→2 dòng lịch sử), bảng `BangCotNguon` của `ShipmentDiscrepancyFoundEto` (+`ActualCurrency` — thiếu ⇒ `TC48a_…moi_thuoc_tinh_ETO_co_cot_nguon…` đỏ). Không có chỗ nào đếm tổng số migration (đã rà: `GetMigrations`/số tệp migration — 0 ca).
- `schema.sql` là tệp tài sản test (`test/**`) QA sinh lại; migration/code sản phẩm không bị QA đổi (`git diff -- modules src` chỉ còn thay đổi của `be`).
- SRS `shp-002` §7.1 chưa liệt kê `ActualCurrency` của ETO (đã chuyển `ba`, D-545) — test khoá hành vi as-built theo D-544 Q5.

---

## Lát `W21-2d` — B3 đối soát (`ShipmentReconciler` + `ShipmentReconcileJob` + worker) + job nhặt lại (`ShipmentEventRetryJob`) + cờ worker — phiên `N253` (lượt 1: VIẾT TEST)

- Code được test (BE xong, chưa commit; QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs` · `ShipmentReconcileJob.cs` · `ShipmentReconcileWorker.cs` · `Application/Webhooks/ShipmentEventRetryJob.cs` · `ShipmentEventRetryWorker.cs` · `ShippingHubWorkersOptions.cs` · `ShippingHubApplicationModule.cs` · `Domain/Carriers/CarrierShipmentStatusResult.cs` · `IShippingCarrierStatusReader.cs` · `Domain/Shipments/ShipmentDeliveryStateMachine.cs` (`ActiveStatuses`/`IsReconcileEligible`) · `Shipment.cs` (`CoTheDoiSoat`/`RecordReconcile*`) · `Domain.Shared/Shipments/ShipmentEnums.cs` (`ShipmentReconcileOutcome`) · `ReconcileResultDto`.
- Hợp đồng test: SRS TC-05, 08, 19, 20, 21, 30, 33, 38, 40, 42, 43, 50, 53 (a)(e); `SHP-002-arch` §3.4, §5.3, §5.4, §6, §7 hàng `W21-2d`; `D-540`, `D-545`, `D-546` (1)(2)(4)(5)(6) (trường `mustBeRedWhenViolated`); BR-SHP-002-004, 005, 007, 010, 012, 013, 014.
- Tệp test mới: `test/eCommerce.Tests/ShippingHub/ShippingHubW212dDomainTests.cs` (**56** ca chạy / 20 khai `[Fact]`/`[Theory]`, Domain + module) · `test/eCommerce.IntegrationTests/ShippingHubW212dHostTests.cs` (**45** ca, Host ABP + PostgreSQL 17 + Redis 7 thật qua `LoyaltyHostFixture`; GIẢ chỉ: reader/factory hãng — hãng thật chưa có reader (Q1), `ISettingProvider`, `IClock`, khoá bọc ép "bận", hook repo dựng ca đua).
- Tệp sửa (hai ca đỏ do thay đổi HỢP LỆ của `be`, không nới): `test/eCommerce.Tests/ShippingHub/ShippingHubWebhookB1Tests.cs` (`TC25_…ChuaCoNoiPhat…` → đổi tên + kỳ vọng RỖNG cho 7 metric SRS §13, GIỮ kiểm "mỗi metric tồn tại trong `All` và không nằm trong `ChuaCoNoiPhat`") · `ShippingHubLat2hTests.cs` (`Worker_dang_ky_o_ShippingHubApplicationModule…`: đặt `Enabled = true` tường minh, kỳ vọng ĐÚNG 3 worker theo thứ tự).

### 1. Phủ yêu cầu của lát (TC → test → tầng)

| Mã | Yêu cầu | Test (tên rút gọn) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-002-004** / TC-05 | webhook chờ `Delivered` + hãng `Delivered` ⇒ `Delivered` + `Reconciliation` + `ConfirmedAtUtc` + `ShipmentDeliveredEto`; 0 `webhook_missing`; dòng sổ `SourceIp` NULL, JSON có `hasCarrierReason`, không mã vận đơn (D-546 (4)) | `TC05_BR004_cho_Delivered_hang_Delivered__Applied_…` | Integration | ✅ |
| **BR-SHP-002-004** / TC-19 + D-546 (6) | webhook giả `Delivered`, hãng `OutForDelivery` ⇒ 0 đơn đóng, xoá chờ, `WebhookOnly(Delivered, OutForDelivery)` + 1 ETO lệch | `TC19_D546_6_webhook_gia_Delivered_hang_OutForDelivery__…` | Integration | ✅ |
| **BR-SHP-002-005** / TC-30 + D-546 (5) | `PickedUp` mất webhook, hãng `Delivered` ⇒ đóng + `webhook_missing` +1 + 1 `StatusChanged`; chạy lại `NotEligible`, metric vẫn 1; biến thể `Returning → Returned`; `InTransit → OutForDelivery` ⇒ 0 | `TC30_BR005_…` (2) · `D546_5_InTransit_hang_OutForDelivery__…` | Integration | ✅ |
| **BR-SHP-002-005** / TC-33 | `InTransit` nhảy tới `Delivered` ⇒ đóng, đúng 1 dòng sổ `Applied`, `status_skipped` +1, log Warning | `TC33_InTransit_nhay_toi_Delivered__…` | Integration | ✅ |
| **BR-SHP-002-007** / TC-08 | COD qua `Money.Equals` cùng `Currency`, dung sai 0: 250000 / 250000.00 không lệch; 249999, 250000.01, `USD` ⇒ 1 `AmountMismatch` đủ 4 cột tiền + 1 ETO | `TC08_BR007_COD_so_qua_Money_Equals_…` (5 InlineData) | Integration | ✅ |
| **BR-SHP-002-013** / TC-21, TC-53 (e) | cùng `runId` chạy 2 lần ⇒ 23505 `UX_ShpShipmentEvents_…` bắt THEO TÊN ⇒ `Unchanged` + `IsReplay`, 1 dòng sổ, 0 ETO/lệch nhân đôi; 23505 TÊN KHÁC ⇒ NÉM LẠI nguyên vẹn; job cùng phút ⇒ guard phát lại 0 gọi hãng thêm | `TC21_TC53e_cung_runId_hai_lan__…` · `TC53e_23505_khac_ten_index__NEM_lai_…` · `TC21_job_cung_ky_chay_lai__…` | Integration | ✅ |
| **BR-SHP-002-013** / TC-38 | chạm `MaxReconcileAttempts` (lỗi hãng và `NotFound`) ⇒ 1 `StuckInTransit` `ActualStatus` NULL + `CarrierFailed` + 1 ETO; nhịp sau chỉ dời `LastSeenAtUtc`; job: hãng "không đổi" mà quá hạn ⇒ `StuckInTransit`, kỳ 2 không nhân đôi, sau `ResolvedAtUtc` mở dòng MỚI; gauge `shipping_shipments_stuck` = đúng số quá hạn trong DB | `TC38_cham_MaxReconcileAttempts__…` (2) · `TC38_job_Unchanged_va_qua_han__…` | Integration | ✅ |
| **BR-SHP-002-013** / TC-42 (B3) | người khác chèn dòng MỞ `WebhookOnly` trước `INSERT` lệch ⇒ 23505 `UX_…_Open` ⇒ rollback trạng thái + outbox, `LastSeenAtUtc` dời, `DiscrepancyFound`, 0 ETO | `TC42_B3_ca_dua_23505_UX_Open__…` | Integration | ✅ |
| E7 (xmin) | webhook ghi giữa lúc đối soát ⇒ NÉM `0205` `reason = ConcurrencyConflict`, rollback, KHÔNG phát `reconcile_failed`/`webhook_missing`; job bỏ vận đơn, không tăng đếm, log `[SHP-RECON-XMIN]` | `E7_xmin_lech__NEM_0205_…` · `Job_xmin_lech__bo_van_don_…` | Integration | ✅ |
| D-546 (1) | `Reason` null ⇒ `Rejected 0205` + 0 lệch + `Unchanged` + đếm 0 + `FailureCode` null; `Reason` có ⇒ `Applied DeliveryFailed`, chuỗi lý do KHÔNG lọt `RawPayloadMasked`/log/outbox; `CarrierShipmentStatusResult.Reason` chỉ khi `Success ∧ Found` | `D546_1_…` (2) · `CarrierShipmentStatusResult_dung_sai__…` (16 InlineData) · `…_Status__…` | Integration + Unit | ✅ |
| D-546 (6) + D-541 #9 | `DeliveryFailed` không lý do khi chờ ⇒ `Rejected 0205` + 0 `StatusMismatch` + `WebhookOnly`; hãng `PickedUp` ⇒ `StatusMismatch` + `WebhookOnly`; `IgnoredStale` ⇒ giữ chờ, 0 lệch; mã không ánh xạ ⇒ chỉ `UnmappedStatusCode` (Actual NULL), giữ chờ | `D546_6_…` (3) · `D541_9_ma_hang_khong_anh_xa__…` | Integration | ✅ |
| S20 / S25 / NotSupported | `Found = false` lần đầu ⇒ `CarrierFailed` `0204`, 0 lệch; reader ném/trả null ⇒ `0113`; không reader ⇒ `NotSupported` (0 đổi dữ liệu, metric +1); `Draft`/`SubmitFailed`/hấp thụ ⇒ `NotEligible`, 0 gọi reader, `RunId` null | `S20_…` · `Reader_nem_hoac_tra_null__…` (2) · `CarrierFailed_hang_loi_tam_thoi__…` · `NotSupported_…` · `S25_NotEligible_…` (3) | Integration | ✅ |
| TC-20, TC-53 (a) | khoá `ReconcileRun` bận ⇒ bỏ nhóm, không lỗi, `lock_skipped`; tên khoá CÓ tenant (A bận, B vẫn chạy); `Created` + `shipment-create` bận ⇒ bỏ vận đơn không đổi đếm | `TC20_TC53a_khoa_ReconcileRun_ban__…` · `Job_Created_khoa_shipment_create_ban__…` | Integration | ✅ (khoá "bận" do khoá bọc ép — xem §4) |
| Job: chọn + ưu tiên + cô lập lỗi | chỉ vận đơn đủ điều kiện (Draft/SubmitFailed/hấp thụ/`≥ Max` ⇒ 0 gọi); thứ tự chờ → SLA → chưa đối soát → cũ nhất; lỗi một vận đơn không chặn vận đơn khác | `Job_chon_dung_tap_du_dieu_kien_…` · `Job_loi_mot_van_don__…` | Integration | ✅ |
| TC-40 | `Received` tồn + khoá bận ⇒ ĐÚNG 1 Warning `[SHP-EVT-TON]` mỗi nhịp, ghi TRƯỚC khi xin khoá, rồi `[SHP-EVT-SKIP]` + `lock_skipped`; dòng chưa quá hạn không chọn | `TC40_dong_Received_ton__…` · `Retry_dong_Received_moi_…` | Integration | ✅ (mức khoá bận; "tắt Redis thật" ⇒ §4) |
| **BR-SHP-002-010** / TC-50 (= A4) | vận đơn không thấy: (a) chưa quá `UnmatchedEventWarnMinutes` ⇒ giữ `Received`, `AttemptCount` 0; (b) quá ⇒ `Unmatched` + `0204` + Warning + metric `result="unmatched"`, KHÔNG xoá, 0 `ShpDiscrepancies`; lỗi một dòng không chặn dòng khác | `TC50a_…` · `TC50b_…` · `Retry_loi_mot_dong__…` | Integration | ✅ |
| Domain `CarrierShipmentStatusResult` | factory `NotFound`/`Status`/`Failure`; 16 cách dựng sai ⇒ `ArgumentException`; COD âm, `FailureKind` ngoài enum | `CarrierShipmentStatusResult_*` (5 ca/Theory) | Unit | ✅ |
| Domain enum + DTO | `ShipmentReconcileOutcome` đúng 7 cặp tên→số 0…6; `ReconcileResultDto` đúng 7 trường + mặc định | `ShipmentReconcileOutcome_dung_7_…` · `ReconcileResultDto_dung_7_truong_…` | Unit | ✅ |
| Domain S25 | `ActiveStatuses` = `Created…Returning`; `IsReconcileEligible` 13 trạng thái × có mã; mã rỗng/null/trắng ⇒ `false` ở mọi trạng thái | `ActiveStatuses_…` · `IsReconcileEligible_S25__…` (13 + 3) | Unit | ✅ |
| Domain `Shipment` | `RecordReconcileSuccess` (đếm về 0, dời `LastReconciledAtUtc`, Local ⇒ ném); `RecordReconcileFailure` (+1, trả số sau tăng, `FailureReason`, KHÔNG dời `LastReconciledAtUtc`/`Status`, quá dài ⇒ ném không tăng); `CoTheDoiSoat` ≡ `IsReconcileEligible` | `RecordReconcileSuccess__…` (2) · `RecordReconcileFailure__…` (2) · `CoTheDoiSoat__…` (8) | Unit | ✅ |
| **TC-43** / D-534 | options mặc định `Enabled = false` + `Section == "ShippingHub:Workers"`; cờ `true` ⇒ 3 worker đúng thứ tự, 0 Warning tắt; cờ `false` ⇒ 0 worker + ĐÚNG 1 Warning; không cấu hình ⇒ 0 worker (fail-closed); Job/Worker là hạ tầng nội bộ (không AppService, chỉ `ChayAsync`/`DocChuKyGiayAsync` public) | `D534_ShippingHubWorkersOptions__…` · `TC43_D534_…` (3) · `D534_Job_va_Worker_moi_…` · sửa `Worker_dang_ky_o_ShippingHubApplicationModule__…` | Unit | ✅ |
| TC-25 (NFR-011) | 7 metric SRS §13 đều có nơi phát: `ChuaCoNoiPhat` không còn khoá `shipping_*` | `TC25_NFR011_ChuaCoNoiPhat_rong_cho_7_metric_SHP002__…` (đổi tên, GIỮ kiểm) | Unit | ✅ |

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` (toàn bộ) | **4879** (2 đỏ do `be`) | **4935** | **+56**, 0 fail, 0 xoá/skip/nới: `ShippingHubW212dDomainTests` +56 (20 `[Fact]/[Theory]` khai, 56 ca chạy); 2 ca đỏ cũ sửa theo hành vi hợp lệ (không đổi số ca) |
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | **285** | **330** | **+45** (`ShippingHubW212dHostTests`), 0 fail |
| Domain invariant | — | — | luật mới đều có ca: `CarrierShipmentStatusResult` (D-129, D-546 (1)), `ShipmentReconcileOutcome` đích danh, `IsReconcileEligible` (S25), `RecordReconcile*` |
| Application (≥ 3 ca/dịch vụ) | — | — | `ShipmentReconciler`/`ShipmentReconcileJob`/`ShipmentEventRetryJob` là HẠ TẦNG NỘI BỘ (không AppService, không `[Authorize]`, không endpoint) ⇒ "sai quyền" **N/A**; happy / dữ liệu sai / lỗi hãng / ca đua có đủ ở bảng §1. `TriggerReconcileAsync` (đường tay, có quyền + 200/401/403) thuộc lát `W21-2e` |
| API 200/401/403 | — | — | **N/A** lát này: 0 endpoint mới (đường tay ở `W21-2e`) |
| UI Vitest | — | — | **N/A**: không chạm UI |

### Negative control W21-2d

| Ngày | Mã | Tệp:dòng | sha256 | Đột biến (nhóm luật) | Khi đột biến | Sau khôi phục |
|---|---|---|---|---|---|---|
| 2026-12-14 | NC-43 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentDeliveryStateMachine.cs:78 | dao IsReconcileEligible (IsActive -> !IsActive) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212dDomainTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-44 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentCodComparer.cs:33 | COD: bo so cung Currency/Money.Equals, so decimal tran | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-45 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:380 | bo ClearPendingConfirm o nhanh WebhookOnly (D-546 (6)) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-46 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:315 | bo guard Reason -> 0205 MissingCarrierReason (D-546 (1)) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-47 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:267 | bat 23505 theo TEN -> bat moi 23505 (TC-53 e) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-48 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:221 | tran MaxReconcileAttempts >= -> > (TC-38) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-50 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:160 | phat reconcile_failed khi rollback do xmin (E7) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-49 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:399 | RecordReconcileSuccess bo reset dem that bai lien tiep | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212dDomainTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-51 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentReconciler.cs:396 | phat webhook_missing TRUOC commit (truoc InsertAsync/CompleteAsync) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-52 | modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingHubLockKeys.cs:37 | khoa ReconcileRun bo tenant (TC-53 a) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-53 | modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubApplicationModule.cs:72 | dao co ShippingHub:Workers:Enabled (TC-43) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212dDomainTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-54 | modules/ShippingHub/eCommerce.ShippingHub.Application/Webhooks/ShipmentEventRetryJob.cs:93 | bo canh bao [SHP-EVT-TON] (TC-40: 1 Warning/nhip truoc khoa) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Ghi chú NC (N253, lượt 2): chạy từ PowerShell, tuần tự; mỗi dòng: đột biến → ĐỎ (exit 1, log `artifacts/negative-control/*-do.log` không có `error CS`, đỏ do ASSERT các ca của lát) → khôi phục → XANH (exit 0). `git status --short modules src shared test` rỗng sau cả 12 lượt (tệp đích đã commit `938239a0`, script tự kiểm byte gốc).

Phủ theo nhóm luật: tiền COD (NC-44) · trạng thái/đủ điều kiện (NC-43) · WebhookOnly/chờ xác nhận (NC-45) · lý do hãng → 0205 (NC-46) · idempotency 23505 theo TÊN (NC-47) · trần đếm thất bại + reset đếm (NC-48, NC-49) · điểm phát metric sau commit/không khi rollback (NC-50, NC-51) · khoá có tenant (NC-52) · cờ worker (NC-53) · cảnh báo tồn Received (NC-54).

⚠ NC-54 chứng minh ca TC-40 ĐỎ khi bỏ cảnh báo `[SHP-EVT-TON]`; thứ tự "cảnh báo TRƯỚC khoá" (so chỉ số log) chưa có đột biến đảo thứ tự riêng (cần sửa nhiều dòng — script chỉ nhận một đột biến) ⇒ nợ ghi nhận.

### 3. Cổng đã chạy (N253, lượt 1)

```text
dotnet build test/eCommerce.Tests test/eCommerce.IntegrationTests                         # exit 0 · 0 error
dotnet test test/eCommerce.Tests --no-build                                               # exit 0 · Passed 4935 / Failed 0 (trước: 4879)
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"   # exit 0 · Passed 330 / Failed 0 (trước: 285)
```

### 4. Nợ / ghi chú

- **Chưa phủ (ghi rõ lý do):** TC-27 (job rỗng `< 10` dòng log — DB test dùng chung với các ca khác nên không có nhịp "rỗng" thật; cần DB cô lập); TC-53 (b)(c)(d) (khoá/`RunId` đường tay `TriggerReconcileAsync`) + TC-31 cho đường tay ⇒ `W21-2e`; TC-40 phần "tắt Redis thật rồi bật lại" và TC-20 "2 instance" bằng **2 process + Redis thật** (Q4 cấm khoá in-process cho ca đa instance) — hiện chỉ phủ mức khoá BẬN ép bằng khoá bọc (đúng hành vi `SkipIfBusy`, KHÔNG chứng minh tính loại trừ giữa hai process) ⇒ cần probe/ca 2 process ở lượt sau.
- `ShipmentReconcileJob.LaQuaHan` là `internal static` (không có `InternalsVisibleTo`) ⇒ phủ gián tiếp qua `TC38_job_Unchanged_va_qua_han__…` (mốc SLA vs mốc cuối) — KHÔNG sửa code sản phẩm để mở.
- `ShipmentReconcileJob.ChayAsync()` trả số nhóm lỗi của CẢ DB dùng chung ⇒ ca job chỉ khẳng định "không có log Error của chính hãng ca" (`KhongLoiNhom`), không `Assert.Equal(0, …)` toàn cục.
- Phát hiện: **0 bug** ở code `be` trong phạm vi đã phủ; 2 ca đỏ ban đầu đều do thay đổi hợp lệ (xem "Tệp sửa").

## Lát `W21-2e` lượt 1 — 8 method quản trị (`GetEvents` · `TriggerReconcile` · `OverrideStatus` · `GetDiscrepancies` · `ResolveDiscrepancy` · `GetStatusMappings` · `UpsertStatusMapping` · `ApproveStatusMapping`) + 7 quyền mới — phiên `N254` (TẦNG UNIT; **chưa NC**, **chưa Integration**)

- Code được test (BE xong, chưa commit; QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs` · `ShipmentOverrideService.cs` · `ShipmentDeliveryAdminService.cs` · `Application.Contracts/Shipments/ShipmentDeliveryDtos.cs` · `ShipmentAppService.cs` (8 method) · `src/eCommerce.HttpApi/Controllers/ShipmentController.cs` (8 action) · `eCommerceConsts.Permissions.Shipping` (+7) · `eCommercePermissionDefinitionProvider.cs` · `ShippingHubLockKeys.DiscrepancyResolve` · Domain `ShipmentDiscrepancy.Resolve`, `CarrierStatusMapping.CloseWindow/Approve`.
- Hợp đồng test: SRS §6.1, §6.2, §8.2, §9, §12, §14.1 "Chưa phủ"; `SHP-002-arch` §7 hàng `W21-2e`; `D-540`, `D-542 (4)`, `D-546`, `D-547`, `D-548` (mục ⑥); BR-SHP-002-002, 004, 006, 008, 012, 013, 014.
- Tệp test mới: `test/eCommerce.Tests/ShippingHub/ShippingHubW212eTests.cs` (3 lớp: `ShippingHubW212eSurfaceTests` **32** ca · `ShippingHubW212eManualReconcileTests` **33** ca · `ShippingHubW212eEntityTests` **17** ca) · `ShippingHubW212eAdminServiceTests.cs` (**67** ca: `ShipmentDeliveryAdminService` + `ShipmentOverrideService` trên `RepoGia<T>` in-memory của D-229, khoá/guard/bus giả **ghi lại lời gọi**, mọi lời gọi ngoài đường đi ⇒ NÉM; KHÔNG "allow all").
- Tệp sửa (2 ca đỏ do đổi HỢP LỆ của `be`, không nới — đổi tên + số kỳ vọng): `ShippingHubLat2f1Tests.TC02b_8_…` → `TC02b_15_hang_permission_Shipping_khop_hai_chieu_voi_15_AddPermission_…` (8 → 15 hằng/`AddPermission` + đối chiếu ĐÍCH DANH 7 tên SRS §9 ở cả hai nơi) · `ShippingHubLat2f2Tests.TC08_f_…11…` → `TC08_f_Controller_co_DUNG_19_action_cong_khai_khop_19_method_…` (11 → 19, thêm đối chiếu hai chiều với `IShipmentAppService`). Bảng `BangAction` + 3 theory (quyền · UoW · route) thêm 8 hàng/theory (+24 ca chạy, theory đổi tên `SRS_6_2_Route_va_verb_19_endpoint_dung`).

### 1. Phủ yêu cầu của lát (TC/BR → test → tầng)

| Mã | Yêu cầu | Test (tên rút gọn) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-002-012** / API 401 | ẩn danh bị chặn ở cả 8 action: `[Authorize]` cấp class trần, 0 `AllowAnonymous` ở class/action/method app service | `W212e_401_an_danh__…` (8 hàng) | Unit (reflection) | ✅ — HTTP 401 thật ⇒ Integration lượt 2 |
| **BR-SHP-002-012** / API 403 | mỗi action + method app service gắn **đúng một** quyền SRS §9, hai tầng trùng nhau, quyền có định nghĩa ở provider (lá); 7 quyền mới mỗi quyền đúng 1 action; chỉ `Shipments.View` dùng chung (Get · List · Attempts · Events); đọc ≠ ghi (`Discrepancies.View` ≠ `Resolve`; `StatusMappings.View`/`Manage`/`Approve` khác nhau) | `W212e_403_thieu_quyen__…` (8) · `W212e_403_quyen_cua_route_khac_khong_du__…` · `TC02b_15_…` · `TC08_f/h/i` | Unit (reflection) | ✅ — HTTP 403 thật + đường `Approve` kép của `UpsertStatusMappingAsync` ⇒ Integration lượt 2 |
| D-503 Q3 / D-548 ④ | `ReconcileAsync` ↔ `TriggerReconcileAsync` cùng `[UnitOfWork(isTransactional:false)]`; 7 action/method còn lại không gắn; 5 method ghi audit `public virtual` không `final` | `W212e_D503Q3_…` · `BR002_D503Q3_…` (+8 hàng) · `W212e_D548_4_…` · `TC84_D530_…` (tự phủ 8 method mới) | Unit | ✅ |
| D-548 ① / BR-006 | `[DisableAuditing]` đúng 2 thuộc tính (`OverrideShipmentStatusDto.Reason`, `ResolveDiscrepancyDto.ResolutionNote`), `Upsert.Note` không gắn; 3 DTO đọc không có `RawPayload*`/`SourceIp`/`Recipient*`/`Payload`/`Snapshot`/`Phone`/`Email` + tập thuộc tính đích danh; tiền `decimal?` + loại tiền riêng (D-544 Q5); 3 input danh sách có phân trang, **không** `Sorting`; trần 500/2048/512 = hằng Domain; body controller chỉ `TargetStatus`+`Reason` / `ResolutionNote` (id từ route) | `W212e_D548_1_…` · `W212e_TC48b_BR006_…` (3) · `W212e_DiscrepancyDto_tien_…` · `W212e_3_input_…` (3) · `W212e_Tran_do_dai_…` | Unit | ✅ |
| P10 | 3 lớp dịch vụ nội bộ: `ITransientDependency`, không `IApplicationService`/`[Authorize]`/`[RemoteService]` | `W212e_P10_ba_lop_…` (3) | Unit | ✅ |
| D-548 ⑤ | tên khoá `shipping:discrepancy-resolve:{host\|tenant}:{id:N}`; khác `ShipmentOverride`; khác theo lệch/tenant; không tiền tố `ecommerce:` | `W212e_D548_5_ten_khoa_…` · `Resolve_khoa_theo_tenant_hien_tai__…` | Unit | ✅ |
| **TC-53 (f)(g)** / S25 bước 1b | `Draft`/`Submitting`/`SubmitFailed`/`Delivered`/`Returned`/`Cancelled` ⇒ `NotEligible`, `RunId` null, `IsReplay=false`, `FailureCode` null, `Status` giữ; **0 khoá, 0 bản ghi guard, 0 chạm reconciler/reader**, 0 ghi, đếm + `LastReconciledAtUtc` + `FailureReason` giữ; mã hãng rỗng/null/trắng ở trạng thái hoạt động (kể cả `Created` — không xin khoá); bấm 2 lần cùng phút ⇒ cả hai `IsReplay=false`; không thấy ⇒ `EntityNotFound` | `TC53_fg_S25_1b_…` (6 + 5 + 3 ca) | Unit | ✅ — tín hiệu đỏ khi bỏ/dời 1b: số bản ghi guard ≠ 0 + khoá bị xin (chờ NC lượt 2) |
| **TC-53 (a)(b)(c)(d)** | khoá guard `shipping:reconcile-manual:ghn` + `{tenant\|host}:{shipmentId:N}:man:202612140805` (≤ 40/≤ 256), payload tất định; hai tenant ⇒ hai khoá khác; cùng vận đơn cùng phút ⇒ cùng khoá, khác phút/khác vận đơn ⇒ khác khoá | `TC53_b_…` · `TC53_a_…` · `TC53_cd_…` | Unit (guard giả ghi key) | ✅ — "lần 2 0 gọi hãng, 0 dòng sổ mới" thật + (e) ⇒ Integration (đã có `TC21_job_…` cho job) |
| S19/S21 | `Created` xin `shipment-create` chờ **0**; bận ⇒ `Busy`, `RunId` null, 0 guard, đếm giữ, `lock_skipped` +1, mất metric không đổi kết quả (TC-31 đường tay); gianh được ⇒ chạy guard rồi NHẢ khoá; trạng thái hoạt động khác `Created` ⇒ **không** xin khoá | `S19_…` (4 + 6 InlineData) | Unit | ✅ |
| S23 | guard `TraVeKetQuaCu` ⇒ `IsReplay=true`, giữ `Outcome`/`RunId`/`Status`/`FailureCode` lần đầu, 0 chạm reconciler; `Result` null/rỗng/trắng ⇒ `InvalidOperationException` (không im lặng); `DangXuLy` ⇒ `Busy` (không ném `Messaging:0002`), giữ `Pending`; `XungDotPayload` ⇒ `InvalidOperationException` | `S23_…` (3) · `S21_guard_DangXuLy__…` | Unit | ✅ |
| **BR-SHP-002-013** (Resolve) / D-548 ②⑤ | Resolve: che PII (SĐT/email) trước khi lưu, đúng 1 comment audit (không PII), khoá đúng tên + timeout từ Setting (mặc định 10 s, giá trị sai ⇒ 10), nhả khoá; **lần 2 khác ghi chú ⇒ trả ghi chú + `ResolvedAtUtc` lần 1, 1 comment, 0 ghi**; khoá bận ⇒ `eCommerce:Lock:0001` + `khoa`, 0 đọc/ghi/UoW; sai dữ liệu (rỗng/trắng/>2048/Id rỗng/null) ⇒ 400 **trước** khoá; không thấy ⇒ `EntityNotFound` + khoá được nhả | `Resolve_…` (12 ca) | Unit | ✅ — đua 2 người thật + tenant filter ⇒ Integration |
| D-548 ② Domain | `ShipmentDiscrepancy.Resolve`: đặt `ResolvedAtUtc`/ghi chú; lần 2 ném `InvalidOperationException` không ghi đè; rỗng/trắng/null ⇒ `ArgumentException` + lệch vẫn mở; trần 2048 (+1 ném); sau Resolve `MarkSeen` ném (BR-013) | `Resolve_*` (6) ở `ShippingHubW212eEntityTests` | Unit | ✅ |
| D-548 ③ | `CarrierStatusMapping.CloseWindow`: rút ngắn được, mở rộng/≤ `EffectiveFrom` ném, giữ nội dung + xác nhận; `Approve`: lần đầu `true`, lần hai (người khác) `false` không đổi `ApprovedBy`/`ApprovedAtUtc`, `Guid.Empty` ném | `CloseWindow_*` (4 + 2) · `Approve_*` (4) | Unit | ✅ |
| D-548 ③ (service) | Upsert: tạo mới chuẩn hoá hãng/tenant + 1 comment; cùng khoá cùng nội dung ⇒ cùng `Id` 0 ghi 0 comment; cùng khoá khác nội dung ⇒ 400; đóng khung `EffectiveTo = EffectiveFrom` mới; **(b) đóng khung lùi quá khứ ⇒ 400, đúng hôm nay UTC ⇒ được, mã mới quá khứ ⇒ được**; **(a) chồng khung sau ⇒ 400, `EffectiveTo` = đầu khung sau ⇒ được**; xác nhận thiếu `Approve` ⇒ `AbpAuthorization` 0 ghi, có quyền ⇒ `ApprovedBy`=người gọi; thay khung đã xác nhận thiếu quyền ⇒ khung cũ không đóng; 11 kiểu sai dữ liệu ⇒ 400 **trước UoW** | `Upsert_…` (9 + 11 InlineData) | Unit | ✅ — tenant A không thấy B + 23505 trùng khung + retry ⇒ Integration |
| D-548 ③ Approve | Approve: `ApprovedBy`/`ApprovedAtUtc`, 1 comment, lần 2 người khác ⇒ dòng cũ 0 ghi 0 comment; Id rỗng ⇒ 400; không người gọi ⇒ `AbpAuthorization`; không thấy ⇒ `EntityNotFound` | `Approve_happy__…` · `Approve_sai_du_lieu_…` | Unit | ✅ |
| §6.1 listing | `GetEvents`: thứ tự `ProviderOccurredAtUtc ?? ReceivedAtUtc` tăng, lọc theo (hãng, mã) không lẫn hãng/vận đơn khác, chưa có mã ⇒ rỗng, không thấy ⇒ `EntityNotFound`, phân trang giữ Total; `GetDiscrepancies`: `DetectedAtUtc` ↓ rồi `Id` ↓, lọc `Resolved` true/false/null · `Kind` · `ShipmentId`, tiền + 2 loại tiền; `GetMappings`: hãng→mã→`EffectiveFrom` ↓, lọc hãng không phân biệt hoa/thường · `IsConfirmedByCarrier` | `GetEvents_…` · `GetDiscrepancies_…` · `GetMappings_…` | Unit | ✅ |
| **BR-SHP-002-004** / A5 / D-541 #3 | `OverrideAsync`: `InTransit→OutForDelivery` ⇒ `StatusSource=Manual`, `ConfirmedAtUtc` null, 1 dòng `manual:{guid}` `Applied`, `SourceIp` null, thân KHÔNG lý do/PII, 1 ETO `StatusChanged` (outbox + onUow), audit che lý do; đích `Delivered`/`Returned`/`Cancelled` ⇒ `0206` kể cả khi nguồn đã hấp thụ (kiểm đầu tiên); nguồn hấp thụ ⇒ `0208`; đích = hiện tại / `Draft` ⇒ `0205`; sai dữ liệu (5 kiểu) ⇒ 400 **trước** khoá | `Override_…` (13 ca) | Unit | ✅ |
| **BR-SHP-002-002** (sửa tay) / D-536 AQ1 | thứ tự khoá cố định: `ShipmentOverride` rồi (chỉ `Created`) `shipment-create`; khoá 1 bận ⇒ `Lock:0001` không xin khoá 2; khoá 2 bận ⇒ `Lock:0001`, khoá 1 được nhả, 0 ghi/ETO/comment | `Override_van_don_Created__…` · `Override_khoa_sua_tay_ban__…` · `Override_khoa_shipment_create_ban__…` | Unit | ✅ — `xmin` lệch ⇒ `0205 ConcurrencyConflict` + rollback ⇒ Integration |
| **BR-SHP-002-008** | mã lỗi dùng của module: `0205`/`0206`/`0208` + `eCommerce:Lock:0001` đối chiếu `ShippingHubErrorCodes`/`LockErrorCodes` | các ca Override/Resolve ở trên | Unit | ✅ |

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` (toàn bộ) | **4935** (2 đỏ do `be`: `TC02b_8_…`, `TC08_f_…11…`) | **5108** | **+173**, 0 fail, 0 xoá/skip/nới: 4 lớp mới **149** ca (32 + 33 + 17 + 67) + **24** ca từ 3 theory `ShippingHubLat2f2Tests` thêm 8 hàng/theory; 2 ca đỏ cũ sửa theo hành vi hợp lệ (đổi tên + số kỳ vọng, không đổi số ca) |
| `test/eCommerce.IntegrationTests` | 330 | — | **chưa làm lượt này** (giao riêng sau điểm xanh của ORCH) |
| Domain invariant | — | — | luật mới đều có ca: `Resolve` (idempotent lưới cuối, không ghi đè), `CloseWindow` (chỉ rút ngắn), `Approve` (idempotent), `DiscrepancyResolve` khoá |
| Application (≥ 3 ca/dịch vụ) | — | — | `ShipmentManualReconcileService` 33 · `ShipmentOverrideService` 13 · `ShipmentDeliveryAdminService` 54: mỗi dịch vụ có happy · dữ liệu sai · sai quyền ở tầng service (`AbpAuthorization` khi thiếu `Approve`/người gọi) + sai quyền ở tầng method (reflection 403) |
| API 200/401/403 | — | — | **401/403 mức reflection ✅ (8 action × 2); 200/401/403 qua HTTP thật ⇒ Integration lượt 2** |
| UI Vitest | — | — | **N/A**: lát này không chạm UI |

### Negative control W21-2e

**Kết quả đợt 1 (N255, QA): NC-55…NC-60 ĐÃ CHẠY — 6/6 đỏ → khôi phục xanh** (script `tools/agents/negative-control.ps1` exit 0; `-TestCommand` = `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e`, 149 ca; sau khôi phục xanh 149/149; log `artifacts/negative-control/`; đã mở log: 0 lỗi `CS####`, đỏ là do ASSERT/ngoại lệ đột biến của đúng ca nêu; `git status -- modules src test` sạch sau mỗi NC).

**Kết quả đợt 2 (N255, QA): NC-61…NC-64 ĐÃ CHẠY — 5/5 đột biến đỏ → khôi phục xanh** (NC-63 tách 63a/63b vì mỗi lần script chỉ áp một `-Find`; script exit 0 cả 5; `-TestCommand` = `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW212e|FullyQualifiedName~ShippingHubLat2f"`, 255 ca; sau khôi phục xanh 255/255; đã mở log: 0 lỗi `CS####`, đỏ là do ASSERT/ngoại lệ của đúng ca nêu; `git status -- modules src test packages` sạch sau mỗi NC).

| NC | Đột biến thật | Đỏ (Failed/149) | Ca đỏ chính (đúng ca dự kiến) | Khôi phục |
|---|---|---|---|---|
| NC-55 | `if (!shipment.CoTheDoiSoat() && shipment.Id == Guid.Empty)` (bỏ guard S25 1b) | 12 | `TC53_fg_S25_1b_6_trang_thai_khong_hoat_dong__…` · `TC53_fg_S25_1b_ma_hang_rong_…` · `TC53_fg_S25_bam_hai_lan_…NotEligible` | xanh 149/149 |
| NC-56 | `cu.IsReplay = true;` ⇒ `cu.IsReplay = cu.IsReplay;` | 2 | `S23_guard_TraVeKetQuaCu__IsReplay_true_giu_Outcome_…` · `S23_guard_TraVeKetQuaCu_mang_CarrierFailed__…` | xanh 149/149 |
| NC-57 | nhánh `DangXuLy`: `return Busy` ⇒ `throw new InvalidOperationException` | 11 | `S21_guard_DangXuLy__Busy_RunId_null_…` (+ `TC53_a/b`, `S19_…` dùng cùng nhánh) | xanh 149/149 |
| NC-58 | bỏ `TryAcquireAsync` + chặn `handle is null` (D-548 ⑥ (5)) | 10 | `Resolve_khoa_ban__NEM_eCommerce_Lock_0001_…` · `Resolve_happy__…` · `Resolve_setting_LockWaitSeconds_*` · `Resolve_khoa_theo_tenant_hien_tai__…` | xanh 149/149 |
| NC-59 | `if (d.ResolvedAtUtc is not null && d.Id == Guid.Empty)` (bỏ nhánh đã xử lý) | 1 | `Resolve_lan_hai_khac_ghi_chu__tra_ghi_chu_va_ResolvedAtUtc_cua_LAN_DAU_…` | xanh 149/149 |
| NC-60 | chặn đích `Delivered/Returned/Cancelled` ở `Shipment.OverrideStatus` luôn sai (`&& Status == (ShipmentStatus)(-1)`) | 3 | `Override_dich_anh_huong_tien_Delivered_Returned_Cancelled__NEM_0206_…` (3 hàng theory) | xanh 149/149 |

Kết quả đợt 2 (đỏ trên 255 ca của bộ lọc `ShippingHubW212e|ShippingHubLat2f`):

| NC | Đột biến thật | Đỏ (Failed/255) | Ca đỏ chính (đúng ca dự kiến) | Khôi phục |
|---|---|---|---|---|
| NC-61 | `ShipmentController.ReconcileAsync`: `[Authorize(…ShipmentsReconcile)]` ⇒ `[Authorize(…ShipmentsView)]` | 4 | `W212e_403_thieu_quyen__action_va_method_gan_DUNG_MOT_quyen_…(ReconcileAsync)` · `W212e_403_quyen_cua_route_khac_khong_du__…` · `TC08_i_Quyen_tung_action_dung_theo_SRS_6_2_…` · `TC08_h_Moi_action_co_Authorize_dung_hang_Shipping_…(ReconcileAsync)` | xanh 255/255 |
| NC-62 | `if (input.IsConfirmedByCarrier && !canApprove)` ⇒ `if (false && …)` | 1 | `Upsert_IsConfirmedByCarrier_true_thieu_quyen_Approve__AbpAuthorization_0_ghi__…` | xanh 255/255 |
| NC-63a | `if (chong)` ⇒ `if (false && chong)` (bỏ chặn 400 chồng khung sau) | 1 | `Upsert_D548_3a_khung_moi_CHONG_len_khung_sau_cua_cung_ma__400_0_ghi__…` | xanh 255/255 |
| NC-63b | `if (canDong.Count > 0 && input.EffectiveFrom < DateOnly.FromDateTime(now))` ⇒ `if (false && …)` (bỏ chặn 400 đóng khung lùi quá khứ) | 1 | `Upsert_D548_3b_dong_khung_lui_ve_qua_khu__400_0_ghi_khung_cu_van_mo__…` | xanh 255/255 |
| NC-64 | bỏ `[DisableAuditing]` ở `OverrideShipmentStatusDto.Reason` | 1 | `W212e_D548_1_DisableAuditing_dung_HAI_thuoc_tinh__Override_Reason_va_Resolve_ResolutionNote__…` | xanh 255/255 |

**Kết quả đợt 3 (N255, QA): NC-65…NC-67 (+NC-65b) ĐÃ CHẠY — 4/4 đột biến đỏ → khôi phục xanh**, bắt bằng ca **INTEGRATION** trên PostgreSQL 17 + Redis thật (script exit 0; `-TestCommand` = `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212eDb"`, 15 ca; sau khôi phục xanh 15/15; NC-65b chạy `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubW212e`, 149 ca → xanh 149/149; đã mở log `artifacts/negative-control/`: 0 lỗi `CS####`, đỏ là do ASSERT/ngoại lệ của đúng ca nêu; `git status -- modules src test packages` sạch sau mỗi NC). Tên đột biến: NC-66 `when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))` ⇒ `when (false && …)`; NC-67 `when (lan == 0 && …)` ⇒ `when (false && lan == 0 && …)`.

| NC | Đột biến thật | Đỏ | Ca đỏ chính (đúng ca dự kiến) | Khôi phục |
|---|---|---|---|---|
| NC-65 | bỏ `[DisableAuditing]` ở `ResolveDiscrepancyDto.ResolutionNote` (PII) | 1/15 | `D548_1_audit_Resolve_HTTP__Parameters_va_AbpAuditLogs_khong_chua_ResolutionNote_tho_…` (lớp `ShippingHubW212eDbHttpTests`; `Assert.DoesNotContain() Failure: Sub-string found` — ghi vào `AbpAuditLogActions.Parameters` thật) | xanh 15/15 |
| NC-65b | cùng đột biến NC-65, bắt ở tầng unit | 1/149 | `W212e_D548_1_DisableAuditing_dung_HAI_thuoc_tinh__Override_Reason_va_Resolve_ResolutionNote__…` (reflection) | xanh 149/149 |
| NC-66 | `ShipmentOverrideService.CommitAsync`: vô hiệu `catch … LaXungDotDuLieu` (xmin lệch ⇒ `0205`) | 1/15 | `Override_DB_that__xmin_lech__NEM_0205_ConcurrencyConflict_rollback_0_dong_manual_0_ETO_trang_thai_nguyen` (`Assert.IsType` Expected `BusinessException`, Actual `AbpDbConcurrencyException` — lỗi DB lọt ra) | xanh 15/15 |
| NC-67 | `UpsertMappingAsync`: vô hiệu đường retry 23505 (`UxCarrierStatusMappingWindow`) | 2/15 | `D548_6_3_Upsert_dua_cung_noi_dung__23505_thua_retry_mot_lan__idempotent_…` · `D548_6_3_Upsert_dua_khac_noi_dung__mot_nguoi_thang_ke_thua_400_…` (`Npgsql.PostgresException 23505 … UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom` lọt ra) | xanh 15/15 |

Ghi chú NC-67: ca đua nên có rủi ro "xanh tình cờ"; lần chạy này cả hai ca đua đều đỏ ngay lần đầu (không cần chạy lại).

Đề xuất ban đầu (NC-55…NC-64; NC-55…64 đều đã chạy ở trên):

| Mã đề xuất | Nhóm luật | Tệp:dòng | Đột biến | Ca phải ĐỎ |
|---|---|---|---|---|
| NC-55 | trạng thái / idempotency (S25) | `ShipmentManualReconcileService.cs:70` | bỏ `if (!shipment.CoTheDoiSoat())` (hoặc dời sau khoá/guard) | `TC53_fg_S25_1b_…` (guard ≠ 0, khoá bị xin, reconciler bị chạm) |
| NC-56 | idempotency (guard) | `ShipmentManualReconcileService.cs:151` | bỏ `cu.IsReplay = true` | `S23_guard_TraVeKetQuaCu__…` |
| NC-57 | idempotency/khoá | `ShipmentManualReconcileService.cs:158-163` | `DangXuLy` ⇒ ném thay vì `Busy` | `S21_guard_DangXuLy__…` |
| NC-58 | khoá | `ShipmentDeliveryAdminService.cs:163-166` | bỏ khối khoá `DiscrepancyResolve` (D-548 ⑥ (5)) | `Resolve_khoa_ban__…` · `Resolve_happy__…` |
| NC-59 | idempotency (Resolve) | `ShipmentDeliveryAdminService.cs:170` | bỏ nhánh "đã xử lý ⇒ trả dòng hiện có" | `Resolve_lan_hai_khac_ghi_chu__…` (domain ném) |
| NC-60 | tiền/trạng thái (A5) | `Shipment.cs:~428` (`OverrideStatus`) | bỏ kiểm đích `Delivered`/`Returned`/`Cancelled` ⇒ `0206` | `Override_dich_anh_huong_tien_…` |
| NC-61 | quyền | `ShipmentController.cs` `[Authorize(…ShipmentsReconcile)]` | đổi sang `ShipmentsView` | `W212e_403_…` · `TC08_i` |
| NC-62 | quyền/tiền | `ShipmentDeliveryAdminService.cs:264` | bỏ `if (input.IsConfirmedByCarrier && !canApprove)` | `Upsert_IsConfirmedByCarrier_true_thieu_quyen_Approve__…` |
| NC-63 | trạng thái (khung) | `ShipmentDeliveryAdminService.cs:300-309` | bỏ 2 chặn 400 (chồng/lùi) | `Upsert_D548_3a_…` · `Upsert_D548_3b_…` |
| NC-64 | PII | `ShipmentDeliveryDtos.cs:57` | bỏ `[DisableAuditing]` ở `Reason` | `W212e_D548_1_…` |

### 3. Cổng đã chạy (N254, lượt 1)

```text
dotnet build test/eCommerce.Tests                       # exit 0 · 0 error · 0 warning
dotnet build eCommerce.slnx                             # exit 0 · 0 error · 0 warning
dotnet test test/eCommerce.Tests --no-build             # exit 0 · Passed 5108 / Failed 0 (trước: 4935, +173)
git diff --stat -- modules src packages                 # không đổi so với trước lượt (code sản phẩm KHÔNG bị chạm)
```

### 4. Danh sách "để Integration lượt 2" (cần PostgreSQL/Redis/Host thật — không bịa mock)

1. **HTTP 401/403/200 thật** cho 8 route (ma trận khuôn `ShippingHubLat2hHttpTests`: ẩn danh 401 · không quyền 403 · quyền của route khác 403 · đủ quyền/`admin` qua cổng) + đường `UpsertStatusMappingAsync`: `IsConfirmedByCarrier=true` hoặc đóng khung đã xác nhận mà thiếu `StatusMappings.Approve` ⇒ **403** thật (kiểm bằng `IAuthorizationService` của app service).
2. **TC-53 (c)(e) thật**: bấm 2 lần cùng phút ⇒ lần 2 `IsReplay=true`, **0 gọi hãng thêm, 0 dòng sổ mới**; chèn sẵn dòng `reconcile:man:…` ⇒ `Unchanged`+`IsReplay`; đường `DaThucThi` (guard thật chạy `ReconcileAsync`) + `xmin` lệch ⇒ `0205 ConcurrencyConflict` ⇒ **409**.
3. **`Q14_CarrierFailed_HapThuGiuaChung_…`** (D-547): reader giả đưa vận đơn sang `Delivered` trong lúc `GetStatusAsync` rồi trả `Failure`/`NotFound` ⇒ `CarrierFailed`, đếm + `FailureReason` giữ, 0 `StuckInTransit`, `shipping_reconcile_failed_total` +1.
4. **TC-39 phần `TriggerReconcileAsync`**, **TC-31 đường tay** (điểm phát sau commit / không phát khi rollback; listener ném lỗi).
5. **D-548 ⑥ (2)(3)** trên DB thật: tenant A không thấy dòng ánh xạ/lệch của tenant B (filter tenant); unique `UX_…Window` 23505 ⇒ retry một lần (idempotent hoặc 400); đua hai người `Resolve` (2 task + khoá Redis) ⇒ đúng 1 comment, ghi chú lần đầu giữ.
6. **Override** trên DB thật: `xmin` lệch ⇒ `0205 ConcurrencyConflict`, rollback, 0 dòng `manual:*`, 0 ETO; outbox thật có đúng 1 `ShipmentStatusChangedEto`, audit log `AbpAuditLogs` KHÔNG chứa `Reason`/`ResolutionNote` thô trong `Parameters` (D-548 ① — kiểm bằng `AbpAuditLogActions.Parameters`).
7. **NC-55…NC-64** (bảng đề xuất ở trên) chạy `tools/agents/negative-control.ps1` sau khi ORCH commit điểm xanh (script từ chối tệp chưa commit).
8. **2 process + Redis thật** cho khoá `discrepancy-resolve`/`shipment-create` (khoá in-process không chứng minh loại trừ) — nợ kế thừa TC-20/TC-40.

### 5. Nợ / ghi chú

- **Phát hiện: 0 bug** ở code `be` trong phạm vi đã phủ; hai ca đỏ ban đầu đều do thay đổi hợp lệ (đếm quyền/action) — đã sửa theo đúng số mới, không nới.
- Quan sát (không phải lỗi): `ShipmentDiscrepancy.Resolve` **không** tự `Trim`/che — việc trim + che PII + cắt trần nằm ở `ShipmentDeliveryAdminService.ResolveAsync`; test pin hành vi này (`Resolve__dat_ResolvedAtUtc_va_luu_dung_ghi_chu_ben_goi_…`). Nếu sau này đưa `Resolve` ra gọi từ nơi khác, nơi đó phải che trước.
- `eCommerce.Tests` không tham chiếu `NSubstitute`/`Moq`: fake viết tay (`ShpLockQa`, `ShpGuardQa`, `ShpEventBusQa`, `ShpAuditQa`, `ShpFixedClockQa`) + `RepoGia<T>` + `ThrowProxy`/`NoopUowManagerProxy` dùng lại của lát `W21-2c1`.

## Lát `W21-2e` lượt 2a — Integration (N255)

- Tệp test mới: `test/eCommerce.IntegrationTests/ShippingHubW212eHostTests.cs` (2 lớp: `ShippingHubW212eHttpTests` — `loyalty-http`, Host tiến trình con + PostgreSQL + Redis thật, token OpenIddict thật, quyền cấp thẳng `AbpPermissionGrants`, KHÔNG "allow all"; `ShippingHubW212eHostTests` — `loyalty-host`, Host ABP trong tiến trình + PostgreSQL + Redis thật; chỉ GIẢ reader hãng/khoá bọc/đồng hồ/Setting khuôn `W21-2d`). QA **không** sửa code sản phẩm; chưa chạy NC (lượt sau).
- Phạm vi lượt này = 4 mục đầu của §4 ở trên (mục 5, 6, 8 và NC-55…NC-64 là lượt sau).

### Bảng mục → test → trạng thái

| Mục §4 | Yêu cầu | Test (lớp · tên rút gọn) | Số ca | Trạng thái |
|---|---|---|---|---|
| 1 / BR-012 | HTTP thật 8 route: 401 ẩn danh · 403 không quyền · 403 quyền của route khác · 200 đủ quyền · 200 `admin` — dữ liệu gieo MỚI mỗi lần gọi nên 200 là nghiệp vụ thật | `ShippingHubW212eHttpTests.W212e_HTTP_ma_tran_8_route__…` (8 route × 5 người gọi = 40 lời gọi) | 1 | ✅ xanh |
| 1 / BR-006 | hình dạng body 200: `events` là PagedResult, KHÔNG có `rawPayload`/`sourceIp`; `reconcile` có `outcome`/`isReplay` | `W212e_HTTP_200_hinh_dang_body__…` | 1 | ✅ xanh |
| 1 / BR-004 | `UpsertStatusMapping` `IsConfirmedByCarrier = true` chỉ có `Manage` ⇒ **403 thật**, 0 dòng ghi; đủ `Manage` + `Approve` ⇒ 200 + `ApprovedBy` ghi DB | `W212e_HTTP_Upsert_IsConfirmedByCarrier_true_thieu_Approve__…` | 1 | ✅ xanh |
| 1 / D-548 ③ | đóng khung đã xác nhận thiếu `Approve` ⇒ 403, khung cũ KHÔNG đóng (`EffectiveTo` NULL, 1 dòng); đủ quyền ⇒ 200, 2 dòng, khung cũ đóng tại hôm nay | `W212e_HTTP_Upsert_dong_khung_da_xac_nhan_thieu_Approve__…` | 1 | ✅ xanh |
| 1 / BR-008 | `0205` ⇒ **HTTP 409 thật** (sửa tay đích = hiện tại), body có `eCommerce:Shipping:0205`, 0 dòng `manual:*`, trạng thái nguyên | `W212e_HTTP_409_that__…` | 1 | ✅ xanh |
| 2 / TC-53 (c) / BR-002 | bấm 2 lần cùng phút ⇒ lần 2 `IsReplay`, giữ `Outcome`/`RunId`, 0 gọi hãng thêm, 1 dòng sổ, 1 ETO; sang phút kế ⇒ chạy thật (`RunId` khác, gọi hãng lần 2) | `ShippingHubW212eHostTests.TC53c_BR002_…` | 1 | ✅ xanh |
| 2 / TC-53 (e) | chèn sẵn dòng `reconcile:man:{phút}:{id}` ⇒ `Unchanged` + `IsReplay`, 1 dòng sổ, 0 lệch, 0 ETO, trạng thái nguyên | `TC53e_…` | 1 | ✅ xanh |
| 2 / E7 / BR-008 | `DaThucThi` + `xmin` lệch ⇒ `BusinessException` `0205` `reason = ConcurrencyConflict`; rollback 0 dòng sổ / 0 ETO / đếm nguyên (409 ở lớp HTTP) | `TC53_TC31_xmin_lech_qua_duong_tay__…` | 1 | ✅ xanh |
| 3 / D-547 | `Q14_CarrierFailed_HapThuGiuaChung_…`: reader giả đưa vận đơn sang `Delivered` trong lúc `GetStatusAsync` rồi trả `Failure`/`NotFound` ⇒ `CarrierFailed` (`0113`/`0204`), đếm = `Max − 1` GIỮ, `FailureReason` GIỮ, 0 lệch, `reconcile_failed` +1, 1 `Warning` | `Q14_CarrierFailed_HapThuGiuaChung_D547__…` (Theory 2 hàng) | 2 | ✅ xanh |
| 4 / TC-39 | chạm trần ⇒ job bỏ qua; tay thành công ⇒ đếm 0, `LastReconciledAtUtc` đặt, job chọn lại; thất bại × 3 qua đường tay ⇒ đếm 3, đúng 1 `StuckInTransit` (`ActualStatus` NULL) | `TC39_duong_tay__…` | 1 | ✅ xanh |
| 4 / TC-31 | điểm phát `webhook_missing` SAU commit (kết nối khác đã thấy `Delivered`); không phát điểm đo nào khi rollback (`xmin`); listener ném lỗi ở đường `Applied` ⇒ kết quả/DB/ETO như cũ; `lock_skipped` +1 ở `Busy` | `TC31_BR014_duong_tay__…` (2) · `TC53_TC31_xmin_…` · `TC31_S19_…` | 3 + 1 | ✅ xanh |
| 4 / TC-31 / BR-014 | listener ném lỗi ở điểm `lock_skipped` của đường tay (`Busy`) ⇒ phải vẫn `Busy`, không 500 | `TC31_BR014_S19_duong_tay_Created_khoa_ban__listener_nem_loi_van_Busy_khong_500` | 1 | 🔴 **ĐỎ CÓ CHỦ ĐÍCH — BUG `be`** (xem §5) |

### Số ca (lượt 2a)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | **330** | **345** (344 xanh + 1 đỏ có chủ đích) | +15 ca: `ShippingHubW212eHttpTests` 5 + `ShippingHubW212eHostTests` 10 (Q14 là Theory 2 hàng) |
| `test/eCommerce.Tests` | 5108 | không đổi | lượt này không đụng |

### Cổng đã chạy (N255, lượt 2a)

```text
dotnet build test/eCommerce.IntegrationTests                                                                   # exit 0 · 0 error · 0 warning
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubW212eHttpTests"  # Passed 5 / Failed 0
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubW212eHostTests"  # Passed 9 / Failed 1 (TC31_BR014_S19_…listener_nem_loi… — bug be)
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubW212"           # Passed 59 / Failed 1 (cùng ca)
```

### 5. Phát hiện / nợ (lượt 2a)

- 🐞 **BUG (code `be`, chưa sửa — QA không sửa code sản phẩm):** `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentManualReconcileService.cs:91` gọi trực tiếp `_metrics?.LockSkipped.Add(...)` không bọc `try/catch`. Listener metric ném lỗi ⇒ `TriggerReconcileAsync` ném `InvalidOperationException` (thành 500) thay vì trả `Busy` — vi phạm BR-014 ("lỗi metric không làm hỏng nghiệp vụ"). Các điểm phát khác của đường tay (`reconcile_failed`, `webhook_missing`…) đi qua `ShippingWebhookTelemetry` đã nuốt lỗi (ca `TC31_BR014_duong_tay__listener_metric_nem_loi__…` xanh). Cách sửa gợi ý: dùng `ShippingWebhookTelemetry.LockSkipped(_metrics)`. Ca đỏ `TC31_BR014_S19_…listener_nem_loi_van_Busy_khong_500` sẽ xanh sau khi sửa (cùng mẫu với `ShipmentReconcileJob.GhiLockSkipped` `:344` và `ShipmentEventRetryJob.cs:146` — cũng gọi trực tiếp, nên cần `be` rà cả hai).
- `0205` ⇒ 409 qua HTTP chứng minh bằng đường "sửa tay đích = hiện tại" (cùng mã `0205`, cùng ánh xạ `AbpExceptionHttpStatusCodeOptions` ở Host); đường `xmin` lệch của đường tay không dựng được qua HTTP (Host tiến trình con chưa có reader hãng thật ⇒ luôn `NotSupported`) nên phủ ở lớp Host trong tiến trình (mã `0205` + `reason`).
- Chưa làm (giao lượt sau): mục 5 (D-548 ⑥ (2)(3) đa tenant/23505/đua Resolve), mục 6 (Override DB thật: `xmin`, outbox, audit `Parameters`), mục 8 (2 process + Redis thật) và NC-55…NC-64.
- Gotcha đã gặp (đã xử lý, ghi để lượt sau tránh): `ShipmentReconcileJob.ChayAsync()` quét CẢ DB dùng chung và ghi bản ghi guard theo (hãng, tenant, phút). Ca `TC39_duong_tay_…` chạy job ở phút thật làm ca `W21-2d` `Job_loi_mot_van_don__…` (chạy sau) đỏ (3 `Error` thay vì 1) — sửa bằng đồng hồ giả +3..+18 giờ ngẫu nhiên cho ca TC-39 (khoá guard không trùng). Quy tắc: ca nào gọi `Job.ChayAsync()` phải dùng phút riêng.
- Số đo cuối lượt: `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"` ⇒ Total 345 · Passed 344 · Failed 1 (ca bug `be` ở trên) — baseline 330 ⇒ +15.

## Lát `W21-2e` lượt 2b — Integration (N255)

- Tệp test mới: `test/eCommerce.IntegrationTests/ShippingHubW212eDbTests.cs` (2 lớp: `ShippingHubW212eDbHostTests` — `loyalty-host`, Host ABP trong tiến trình + PostgreSQL + Redis thật, dịch vụ `ShipmentDeliveryAdminService`/`ShipmentOverrideService` lấy từ DI THẬT (không "allow all"), lớp bọc chỉ để ghi log / dựng ca đua `xmin` / ép thời gian chờ khoá; `ShippingHubW212eDbHttpTests` — `loyalty-http`, Host tiến trình con + một Host tiến trình con THỨ HAI cùng DB/Redis). QA **không** sửa code sản phẩm; chưa chạy NC (đề xuất NC-55…NC-64 ở lượt 1 còn nguyên, thêm NC-65…NC-68 ở cuối mục này).
- Phạm vi lượt này = mục 5, 6, 8 của §4 lượt 1.

### Bảng mục → test → trạng thái

| Mục §4 | Yêu cầu | Test (lớp · tên rút gọn) | Ca | Trạng thái |
|---|---|---|---|---|
| 5 / D-548 ⑥ (2) | tenant A KHÔNG thấy dòng ánh xạ / lệch / sự kiện của tenant B (đọc hai chiều; `GetEvents` vận đơn B ⇒ `EntityNotFound`) | `ShippingHubW212eDbHostTests.D548_6_2_tenant_A_khong_thay_…` | 1 | ✅ xanh |
| 5 / D-548 ⑥ (2) | `Resolve`/`Approve`/`Override` theo Id của tenant khác ⇒ `EntityNotFound`; dòng B không đổi, 0 `manual:*`, 0 ETO; khoá không kẹt (B xử lý được ngay) | `D548_6_2_Resolve_Approve_Override_theo_Id_cua_tenant_khac__…` | 1 | ✅ xanh |
| 5 / D-548 ③ | `Upsert` cùng khoá nghiệp vụ ở tenant khác ⇒ tạo dòng RIÊNG của A, dòng B nguyên (không 400, không bị đóng khung) | `D548_3_Upsert_cung_khoa_o_tenant_khac__…` | 1 | ✅ xanh |
| 5 / D-548 ⑥ (3) | 8 task `Upsert` đồng thời cùng nội dung: unique `UX_…Window` ném `23505` cho kẻ thua ⇒ retry MỘT lần ⇒ idempotent cùng `Id`, 1 dòng, 0 lỗi lọt ra; lặp tới khi log thấy ít nhất một lần retry `23505` (bằng chứng đường retry thật chạy) | `D548_6_3_Upsert_dua_cung_noi_dung__…` | 1 | ✅ xanh |
| 5 / D-548 ⑥ (3) | 4 task `Upsert` đồng thời KHÁC nội dung: 1 thắng, kẻ thua `AbpValidationException` (400 "cấm sửa đè"), KHÔNG `DbUpdateException`; 1 dòng | `D548_6_3_Upsert_dua_khac_noi_dung__…` | 1 | ✅ xanh |
| 5 / D-548 ②⑤ | đua 2 `Resolve` (2 task + khoá Redis thật, 4 vòng): cả hai thành công, cùng ghi chú + `ResolvedAtUtc` lần đầu (so ở µs của PostgreSQL), DB giữ ghi chú lần đầu, đúng 1 comment audit | `D548_5_Resolve_dua_hai_task_khoa_Redis_that__…` | 1 | ✅ xanh |
| 5 / D-548 ⑤ | khoá `discrepancy-resolve` do TEST giữ (Redis thật) ⇒ `eCommerce:Lock:0001`, lệch vẫn mở; nhả ⇒ `Resolve` chạy | `D548_5_Resolve_khoa_Redis_do_test_giu__…` | 1 | ✅ xanh |
| 5 / BR-006 | `Resolve` che SĐT/email TRƯỚC khi lưu (cột DB không chứa bản thô, phần thường giữ); comment audit không chứa ghi chú | `BR006_Resolve_che_SDT_email_…` | 1 | ✅ xanh |
| 6 / BR-002/004 | `Override` DB thật: `StatusSource = Manual`, `ConfirmedAtUtc` NULL, đúng 1 dòng `manual:*` `Applied`, outbox đúng 1 `ShipmentStatusChangedEto`, comment che SĐT; gửi lại cùng đích ⇒ `0205`, vẫn 1 dòng/1 ETO | `Override_DB_that__thanh_cong_Manual_…` | 1 | ✅ xanh |
| 6 / E7 / BR-008 | `xmin` lệch (hook repo ghi vận đơn bằng kết nối khác ngay trước `INSERT` sổ) ⇒ `0205` `reason = ConcurrencyConflict`, rollback: 0 `manual:*`, 0 ETO, trạng thái nguyên, ghi của người kia GIỮ, 1 `Warning` | `Override_DB_that__xmin_lech__…` | 1 | ✅ xanh |
| 6 / 8 | 2 `Override` đồng thời cùng đích (khoá Redis thật, 3 vòng): đúng 1 thắng, người kia `0205`, 1 dòng `manual:*`, 1 ETO | `Override_dua_hai_task_khoa_Redis_that__…` | 1 | ✅ xanh |
| 8 / D-536 AQ1 | `Created` + khoá `shipment-create` (Redis thật) do TEST giữ ⇒ `Lock:0001`, 0 ghi/ETO, khoá `shipment-override` đã nhả | `Override_van_don_Created__khoa_shipment_create_…` | 1 | ✅ xanh |
| 6 / D-548 ① (HTTP thật) | `override-status`: audit CÓ dòng (đối chứng dương: `Parameters` có `shipmentId`) nhưng `Parameters` không chứa `Reason` thô (dấu riêng + SĐT + email), `AbpAuditLogs` không chứa SĐT/email thô, comment có | `ShippingHubW212eDbHttpTests.D548_1_audit_Override_HTTP__…` | 1 | ✅ xanh |
| 6 / D-548 ① (HTTP thật) | `resolve`: `Parameters` + toàn dòng `AbpAuditLogs` không chứa `ResolutionNote` thô (dấu + SĐT + email), comment "resolved" có, cột DB đã che | `D548_1_audit_Resolve_HTTP__…` | 1 | ✅ xanh |
| 8 | **HAI tiến trình Host** (Host 1 của fixture + Host 2 mở thêm cùng DB/Redis, token từng Host): (a) 2 request `resolve` đồng thời mỗi request vào một Host ⇒ cả hai `200`, cùng ghi chú, 2 dòng audit, đúng 1 comment "resolved" (3 vòng); (b) tiến trình TEST giữ khoá `ecommerce:shipping:shipment-create:…` bằng `SET NX` trên Redis ⇒ `override-status` qua Host 2 ⇒ **409** `eCommerce:Lock:0001`, 0 ghi, khoá `shipment-override` nhả; nhả khoá ⇒ hết `Lock:0001` | `Hai_tien_trinh_Host_Redis_that__…` | 1 | ✅ xanh |

### Số ca (lượt 2b)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.IntegrationTests` (lọc `ShippingHub` + `PostgreSqlSchema`) | **345** | xem §Cổng | +15 ca: `ShippingHubW212eDbHostTests` 12 + `ShippingHubW212eDbHttpTests` 3 |
| `test/eCommerce.Tests` | 5108 | không đổi | lượt này không đụng |

### Ghi chú thiết kế / nợ (lượt 2b)

- Mục (8) "2 process": hai tiến trình Host chạy thật (Host 2 mở bằng `MoiTruong.MoHostAsync`, **lưu ý** hàm này `flushall` Redis của container nên chạy sau khi Host 1 đã sẵn sàng — an toàn vì token/quyền ở PostgreSQL). Khoá `shipment-create` được giữ bởi tiến trình test bằng `SET NX` thẳng key `ecommerce:` + tên khoá (đúng tiền tố `AbpDistributedLockOptions.KeyPrefix`); đối chứng: ca khoá nhả cho thấy HẾT `Lock:0001` ⇒ khoá giả lập đúng key thật. Khoá `discrepancy-resolve` được chứng minh bằng đua giữa HAI Host. **Chưa làm**: đua `shipment-create` giữa hai Host với `CreateShipment` (SHP-001, ngoài phạm vi W21-2e).
- Audit qua HTTP bật sẵn ở Host (dòng `AbpAuditLogs` có thật cho cả hai route) ⇒ kiểm `Parameters` là kiểm thật, không phải vô nghĩa (đối chứng dương: `Parameters` chứa `shipmentId`/`id`).
- Gotcha mới: (1) gọi `GetQueryableAsync` ngoài UoW ambient ⇒ `ObjectDisposedException` (production có interceptor mở UoW; test mở tường minh); (2) `ResolvedAtUtc` đi qua PostgreSQL mất tick thứ 7 ⇒ so ở µs; (3) `Created` bắt buộc có `ProviderTrackingCode` (CK `CK_ShpShipments_Created_TrackingCode`).
- NC đề xuất thêm (cho lượt NC): **NC-65** bỏ `[DisableAuditing]` ở `ResolveDiscrepancyDto.ResolutionNote` (`ShipmentDeliveryDtos.cs:~106`) ⇒ `D548_1_audit_Resolve_HTTP__…` đỏ; **NC-66** `ShipmentOverrideService.cs:~149` bỏ `catch … LaXungDotDuLieu` ⇒ `Override_DB_that__xmin_lech__…` đỏ (lỗi DB lọt ra thay vì `0205`); **NC-67** `ShipmentDeliveryAdminService.cs:352` bỏ `when (lan == 0 && …)`/retry ⇒ `D548_6_3_Upsert_dua_…` đỏ; **NC-68** `ShipmentDeliveryAdminService.cs:163-166` (đã là NC-58) — nay có thêm ca `D548_5_Resolve_dua_…` + `Hai_tien_trinh_…` cùng đỏ.

### Cổng đã chạy (N255, lượt 2b)

```text
dotnet build test/eCommerce.IntegrationTests                                                                     # exit 0 · 0 error
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubW212eDbHostTests" # Passed 12 / Failed 0
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubW212eDbHttpTests" # Passed 3 / Failed 0 (Host thứ hai mở + đóng trong ca)
dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"
                                                                                                                 # Total 360 · Passed 360 · Failed 0 · 10 m 39 s (baseline 345 ⇒ +15)
git diff --stat -- modules src packages shared                                                                   # rỗng (code sản phẩm không bị chạm)
```

Ghi chú: ca đỏ có chủ đích của lượt 2a (`TC31_BR014_S19_…listener_nem_loi_van_Busy_khong_500`) đã XANH vì `be` sửa `ShipmentManualReconcileService.cs:92` (dùng `ShippingWebhookTelemetry.LockSkipped`) trong commit `fe69c14c`; chạy toàn bộ cuối lượt 2b = 360/360. QA không chạm code sản phẩm.

## Lát `W21-4` — F4 QA (N257): FE render + 4 khe còn mở của N255

### Bảng BR/TC → test → tầng (phần mới)

| BR / TC | Test | Tầng | Trạng thái |
|---|---|---|---|
| BR-005 · D-537 (ii) (timeline chỉ đọc, thứ tự, màu, ghi chú đúng dòng) | `apps/admin-web/test/shp002-w21-4.test.ts` nhóm `ShipmentEvents` (8 ca) | FE render (`renderToStaticMarkup`, 0 gói mới) | ✅ |
| BR-004 · D-537 (i)/(iii) (nhãn nguồn, badge giữ `status`) | cùng tệp, nhóm `OrderShipmentPanel` | FE render | ✅ |
| BR-011 · D-537 (lỗi `/events` không sập panel; chưa có mã hãng ⇒ không gọi; thiếu quyền ⇒ 0 API) | cùng tệp (`ShipmentEventsError` 1 ca + panel 6 ca) | FE render | ✅ |
| §6.1 `NotEligible` muộn đường tay (khe 3) | `S25_NotEligible_muon_duong_tay__…` (Theory 2 hàng: `truoc_doc_anh`, `sau_goi_hang`) — `ShippingHubW212eHostTests.cs` | Integration (PostgreSQL + Redis thật) | ✅ |
| TC-53 (d) với guard thật | `TC53d_hai_van_don_cung_hang_cung_phut__guard_that__…` — `ShippingHubW212eHostTests.cs` | Integration | ✅ |
| TC-20 "2 instance" (khoá `ReconcileRun` do tiến trình khác giữ trên Redis thật) | `TC20_hai_instance__khoa_ReconcileRun_do_TIEN_TRINH_KHAC_giu_…` — `ShippingHubW212dHostTests.cs` (redis-cli ngoài tiến trình, khuôn `AddressUnitMappingImportTests.TC14`) | Integration | ✅ |

### Số ca trước / sau

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Unit BE `test/eCommerce.Tests` | 5108 | **5108** | không thêm (exit 0) |
| Integration (`ShippingHub` + `PostgreSqlSchema`) | 360 | **364** | +4: S25 Theory 2, TC53d 1, TC20 1 (exit 0, 5 m 47 s) |
| FE `pnpm test` | 326 (19 tệp) | **341** (20 tệp) | +15 ca `shp002-w21-4.test.ts`; `pnpm lint` exit 0 (1 warning cũ), `pnpm typecheck` exit 0 |

### Negative control W21-4

NC-68…NC-77 (FE, lệnh `vitest run lib/shipping-events.test.ts test/shp002-w21-4.test.ts`, 48 ca): NC-68 map nhãn nguồn · NC-69 màu Pending=IgnoredStale · NC-70 đảo sắp xếp · NC-71 bỏ guard "chưa có mã hãng ⇒ không gọi" · NC-72 bỏ tone ở component · NC-73 nhãn nguồn cố định · NC-74 nuốt lỗi `/events` · NC-75 thêm nút trên sổ append-only · NC-76 bỏ kiểm quyền View · NC-77 đảo ghi chú IgnoredStale — mỗi NC đỏ do `AssertionError` (đã mở log, 0 lỗi biên dịch) → khôi phục xanh. NC-70/68/69 làm đỏ CẢ `lib/shipping-events.test.ts` (33 ca cũ, nợ N256 #2 đóng).
NC-78…NC-83 (BE integration): NC-78 bỏ `if (shipment.CoTheDoiSoat())` (Q14; đỏ `Expected 2 Actual 3`, 2/2 ca) · NC-79 bỏ `shipmentId` khỏi value khoá guard (TC53d đỏ do guard thật ném `XungDotPayload`) · NC-79b cùng đột biến, bắt ở unit (`TC53_b_…`, `TC53_cd_…` đỏ) · NC-80 bỏ NotEligible sau gọi hãng (`sau_goi_hang` đỏ `Expected NotEligible Actual DiscrepancyFound`) · NC-81 bỏ NotEligible trước khi gọi hãng (`truoc_doc_anh` đỏ) · NC-82 khoá `ReconcileRun` bỏ tenant · NC-83 bỏ nhánh SkipIfBusy (TC-20 đỏ: nhóm tenant B cũng bị gọi hãng). Tất cả `negative-control.ps1` exit 0 (đỏ → xanh); dòng bằng chứng nằm trong bảng "Negative control" đầu tệp (script chèn vào mục đầu tiên); `git status -- modules src packages shared` sạch sau cùng.

### Trạng thái bốn khe (N255 §2)

| Khe | Trạng thái |
|---|---|
| (1) NC Q14 bỏ `CoTheDoiSoat()` | ✅ NC-78 |
| (2) NC bỏ `shipmentId` khỏi value TC-53 (d) | ✅ NC-79 + NC-79b |
| (3) `NotEligible` muộn ở đường tay | ✅ S25 Theory. Lưu ý lệch chữ SRS §6.1: bấm lại cùng phút khi vận đơn VẪN hấp thụ ⇒ bước 1b trả `NotEligible` mới (`IsReplay=false`, 0 khoá/guard/hãng), KHÔNG phải `IsReplay=true`; `IsReplay=true` chỉ khi vận đơn bị đưa ngược ra khỏi hấp thụ (production không có đường này; test dựng bằng SQL). Cần `ba` chỉnh chữ |
| (4a) TC-20 hai instance | ✅ khoá do tiến trình ngoài giữ trên Redis thật (NC-82/83) — job vẫn chạy trong tiến trình test, không phải 2 Host |
| (4b) TC-27 nhịp rỗng | ⬜ nợ `qa`: cần DB cô lập (fixture mới); DB dùng chung luôn có vận đơn đủ điều kiện |
| (4c) TC-40 tắt/bật Redis thật | ⬜ nợ `qa`/`ops`: phải dừng/khởi động lại container Redis của fixture (cổng ánh xạ ngẫu nhiên, ảnh hưởng ca song song) — không tự làm |

Nợ còn: Playwright cho panel (chưa có luồng E2E); render test không phủ tương tác (panel chỉ đọc).

## Lát `W21-4` — mục N257 (D-549): tiêm lỗi "Redis mất kết nối" + nợ hạ tầng test

### Ca mới (Integration, PostgreSQL 17 + Redis 7 thật của `LoyaltyHostFixture`; chỉ trong `test/**`, 0 sửa code sản phẩm, 0 sửa fixture dùng chung)

| BR / TC | Test (`ShippingHubW212dHostTests.cs`) | Khẳng định |
|---|---|---|
| TC-40 · BR-010 · NFR-005 (đường "Redis CHẾT ⇒ `TryAcquireAsync` NÉM", khác "khoá BẬN ⇒ null") | `TC40_Redis_mat_ket_noi__webhook_200_Received_ben_vung_job_Warning_TON_truoc_khoa_roi_LOI_muc_tenant_khong_nem_tat_cong_tac_nhip_sau_Applied` | `KhoaGia.MatKetNoi = _ => true` (decorator của `IAbpDistributedLock` THẬT, ném `StackExchange.Redis.RedisConnectionException`): receiver B1 THẬT + verifier giả (kế thừa `ShipmentWebhookVerifierBase`) trả `Accepted`, `200`, `Received`, dòng bền vững; job `ChayAsync` KHÔNG ném (`Record.ExceptionAsync` = null), ĐÚNG 1 Warning `[SHP-EVT-TON]` ghi TRƯỚC `[SHP-EVT-LOI]` mức tenant (đúng 1 dòng cho tenant của ca, kèm `RedisConnectionException`); dòng `Received` + `AttemptCount = 0`, `Shipment` không đổi (so cả bản ghi), 0 ETO; tắt công tắc ⇒ nhịp sau dòng `Applied`, vận đơn `PickedUp`, 1 ETO, không thêm LOI cho tenant |
| TC-40 đường B2 (khoá `shipment-create` trong `ProcessAsync` ném giữa chừng) | `TC40_Redis_mat_ket_noi_giua_chung__khoa_shipment_create_NEM_loi_mot_dong_LOI_theo_ShipmentEventId_dong_khac_van_Applied_tat_cong_tac_nhip_sau_Applied` | khoá tenant của job vẫn cấp, khoá `shipment-create` của đơn A ném ⇒ log `[SHP-EVT-LOI]` theo `ShipmentEventId` (KHÔNG phải lỗi mức tenant); dòng A giữ `Received`, vận đơn A `Created`; dòng B (vận đơn `InTransit`, không xin khoá — TC-47) `Applied`; job không ném; tắt công tắc ⇒ nhịp sau dòng A `Applied`, vận đơn A `PickedUp` |

Giới hạn trung thực: "webhook trả 200" đo ở `ShipmentWebhookReceiver.ReceiveAsync` (`HttpStatus = 200`), KHÔNG qua socket HTTP của Host — thay `IAbpDistributedLock` trong DI của Host dùng chung là sửa fixture (cấm theo D-549 (1a)); receiver không có `IAbpDistributedLock` trong ctor nên tính "B1 không cần Redis" được khoá bằng chữ ký, còn tính "job không ném" + "ghi vết" do decorator ở job/processor thật.

### Số ca trước / sau (N257, lượt này)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Integration (`ShippingHub` + `PostgreSqlSchema`) | 364 | **366** | +2 ca TC-40; `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub\|FullyQualifiedName~PostgreSqlSchema"` exit 0, 366/366, 5 m 28 s. 0 warning mới (đã sửa `xUnit2031` của chính ca mới) |

### Negative control (lệnh: `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubW212dHostTests.TC40"`)

| Id | Tệp:dòng | Đột biến | Đỏ | Xanh |
|---|---|---|---|---|
| NC-84 | `ShipmentEventRetryJob.cs:118` | `tenantLoi++;` → `tenantLoi++; if (tenantLoi > 0) { throw; }` (bỏ tác dụng của `catch` mức tenant — ngoại lệ thoát khỏi job) | exit 1; đã mở log `20261215-014657-do.log`: `Assert.Null() Failure: Value is not null … RedisConnectionException` (1/3 ca đỏ, KHÔNG phải lỗi biên dịch) | exit 0 (3/3), `git status -- modules src shared` sạch |
| NC-85 | `ShipmentEventRetryJob.cs:159` | `when (ex is not OperationCanceledException)` → `when (false)` (bỏ bắt lỗi mức dòng ở đường B2) | exit 1; log `20261215-014945-do.log`: `Assert.Equal() Failure: Expected: 1 Actual: 0` (dòng B không được áp vì vòng lặp bị cắt; 1/3 ca đỏ) | exit 0 (3/3), `git status -- modules src shared` sạch |

Dòng bằng chứng `negative-control.ps1` nằm ở bảng "Negative control" đầu tệp (dòng 100–101).

### Nợ còn lại (chủ `qa`, `reviewBefore = release`; KHÔNG chặn F5 REV / `dong-wp` WP-21; trỏ `D-549` (1b))

| Nợ | Chủ | Lý do chưa làm ở N257 | Mốc |
|---|---|---|---|
| TC-27 (nhịp rỗng thật) | `qa` | cần fixture PostgreSQL CÔ LẬP (database riêng trong container của fixture) — DB dùng chung luôn có vận đơn đủ điều kiện từ ca khác | trước release `SHP-002`, hoặc hàng test hạ tầng đầu tiên của chuỗi kế tiếp có fixture cô lập |
| TC-40 mức "dừng/khởi động lại container Redis thật" | `qa` | cần fixture Redis RIÊNG (container dừng/bật làm hỏng ca song song dùng chung `LoyaltyHostFixture`); ca tiêm lỗi N257 đã phủ đường code "Redis chết ⇒ NÉM", còn thiếu độ trung thực mức mạng (timeout/kết nối lại) | như trên |

---

## Lát `W21-4` — mục N257 phần 2 (D-550…D-553) — lượt QA 1/2: TẦNG UNIT (phiên `N257`)

- Code được test (BE đã sửa, QA **không** sửa): `Shipment.cs` (`ApplyProviderEvent`: ngoại lệ #14 `boQua14` + mốc kẹp `mocSuKien` + `RequireNotLocal`) · `ShipmentWebhookPayloadMasker.cs` (duyệt cây JSON, `names?`) · `CarrierStatusMapper.cs`/`ShipmentReconciler.cs` (cờ `IsConfirmedByCarrier` — **TC-54 để lượt 2**).
- Hợp đồng: SRS `shp-002` v0.4.19 §14.1 **TC-55** (`D-551` C2), **TC-56** (`D-551` A2), **TC-57** (`D-552` A1 + `D-553`); bản tham chiếu của `be`: `artifacts/n257/be-lat1-tests.patch` (QA viết lại, không áp nguyên văn: đổi tên ca thêm mã BR, bỏ trùng lặp).
- Phạm vi lượt này: **chỉ unit** (`test/eCommerce.Tests`). **Integration TC-55/TC-56 (reconciler), TC-54 (cả unit lẫn Integration) và TC-57 phần ghi `RawPayloadMasked` qua DB để lượt 2.**
- Sửa biên dịch ngoài phạm vi test mới: `test/eCommerce.IntegrationTests/ShippingHubWebhookB2HostTests.cs` `TraAsync` — `CarrierStatusMapper.ResolveAsync` nay trả `CarrierStatusResolution?` (`D-550`) ⇒ trả `kq?.InternalStatus` (TC-52 chỉ kiểm trạng thái nội bộ; 0 đổi khẳng định). Build solution 0 error.

### 1. Phủ

| BR / TC | Ý | Test (tầng Unit) | Ca |
|---|---|---|---|
| **BR-SHP-002-004**, BR-003 / **TC-55** (a)(b) | đối soát xác nhận `Delivered`/`Returned` từ `OutForDelivery`/`Returning` mốc hãng 10:00 < mốc đã áp 10:05 ⇒ `Applied`, `ConfirmedAtUtc = Now`, mốc giữ 10:05 | `ShippingHubApplyProviderEventTests.TC55_BR004_D551_C2_doi_soat_xac_nhan_dich_ket_thuc_khong_bi_14_chan…` (Theory) | 2 |
| BR-003 / TC-55 (ngoại lệ chỉ bỏ #14) | #16 nhảy cấp vẫn `SkippedSteps`; `Draft` vẫn NÉM `0205` | `TC55_BR003_D551_C2_ngoai_le_chi_bo_kiem_14_…` | 1 |
| BR-004 / TC-55 (c) | webhook `Delivered`/`InTransit` mốc 10:00 sau 10:05 ⇒ `IgnoredStale`, 0 trường đổi | `TC55_BR004_D551_C2_webhook_van_chiu_14_…` (Theory) | 2 |
| BR-004 / TC-55 (d) | nguồn `Pull` (cờ `false`) vẫn chịu #14 | `TC55_BR004_D551_C2_nguon_Pull_van_chiu_14_IgnoredStale` | 1 |
| BR-004 / TC-55 (e) | đối soát đích KHÔNG kết thúc (`Returning`) vẫn chịu #14 | `TC55_BR004_D551_C2_doi_soat_dich_KHONG_ket_thuc_…` | 1 |
| BR-003 / TC-55 (f) | vận đơn đã hấp thụ (`Delivered`/`Returned`) không được ngoại lệ — `D-543` Q2 giữ ⇒ `IgnoredStale`, 3 tổ hợp | `TC55_BR003_D551_C2_van_don_da_hap_thu_…` (Theory) | 3 |
| BR-003 / TC-56 (a) | mốc hãng +7 h và ~năm 2099 bị kẹp về `ReceivedAtUtc`; sự kiện thật +1 phút sau đó `Applied` | `TC56_BR003_D551_A2_moc_hang_o_tuong_lai_bi_kep_…` (Theory) | 2 |
| BR-003 / TC-56 (c) | +6 phút vẫn kẹp (ngưỡng 5 phút chỉ là ngưỡng log ở bên gọi, hằng `ProviderClockSkewWarnThreshold` = 5′) | `TC56_BR003_D551_A2_moc_hang_lech_6_phut_…` | 1 |
| BR-003, BR-005 / TC-56 (min) | mốc hãng < `ReceivedAtUtc` dùng mốc hãng; thiếu mốc hãng dùng `ReceivedAtUtc` | `TC56_BR003_D551_A2_moc_hang_nho_hon_ReceivedAtUtc_…` | 1 |
| BR-003 / TC-56 (b) | `Kind = Local` ở `providerOccurredAtUtc`/`receivedAtUtc`/`nowUtc` ⇒ `ArgumentException` đúng `ParamName`, 0 trường đổi | `TC56_BR003_D551_A2_Kind_Local_o_mot_trong_ba_thoi_diem_NEM_…` (Theory) | 3 |
| BR-003 / TC-56 | `Kind = Unspecified` vẫn nhận | `TC56_BR003_D551_A2_Kind_Unspecified_van_nhan_…` | 1 |
| **BR-SHP-002-006**, NFR-004 / **TC-57** (a) | thân có `to_address{…}`, `names[…]`, `receiver{name,phone}` ⇒ 0 "Lê Lợi/Bến Nghé/Nguyễn Văn A/Trần Thị B/SĐT"; `JsonNode.Parse` được; `event_id`/`tracking`/`status`/`occurred_at` giữ; `ParseAsync(Apply(x)) == ParseAsync(x)` (`FakeShipmentWebhookVerifier.DefaultParse` — mã parse của verifier giả kế thừa lớp cơ sở thật) | `ShippingHubWebhookMaskerTests.TC57_BR006_D552_a_gia_tri_object_va_mang_cua_khoa_nhay_cam_…` | 1 |
| BR-006 / TC-57 (a) mở rộng | khoá nhạy cảm lồng sâu (mảng → object → `fullName`), chuỗi còn lại qua regex SĐT/email trong cây, khoá thường (`cod_amount`) giữ kiểu số | `TC57_BR006_D552_a_khoa_long_sau_…` | 1 |
| BR-006 / TC-57 (b) | thân form/văn bản vẫn qua regex | `TC57_BR006_D552_b_than_form_…` (Theory) | 2 |
| BR-006 / TC-57 (c) | JSON hỏng/cụt không ném, vẫn che qua regex dự phòng | `TC57_BR006_D552_c_JSON_hong_…` (Theory) | 3 |
| BR-006 / TC-57 (d) `D-553` | khoá số nhiều `names`/`fullNames`/`receiver_names`/`Customer_Names` mang mảng tên ⇒ 0 tên, JSON hợp lệ, `ParseAsync` không đổi | `TC57_BR006_D553_d_khoa_so_nhieu_…` (Theory) | 4 |
| BR-006 / TC-57 hồi quy | khoá số ít `name`/`full_name`/`to_name` vẫn che | `TC57_BR006_D553_d_khoa_so_it_…` (Theory) | 3 |
| BR-006 / TC-57 | `Apply` lặp lại không đổi; chuỗi Unicode không nhạy cảm không bị escape `\uXXXX` | `TC57_BR006_D552_than_JSON_da_che_roi_…` | 1 |

Tổng ca unit thêm: **18** (`ShippingHubApplyProviderEventTests`: TC-55 = 10, TC-56 = 8) + **15** (`ShippingHubWebhookMaskerTests`: TC-57) = **33**.

### 2. Sửa MỘT khẳng định của ca cũ (cần người duyệt thấy)

`ShippingHubWebhookMaskerTests.TC07_BR006_JSON_gia_tri_so_cua_khoa_nhay_cam_cung_che` (đầu vào `{"otp": 482913,"stk":123456789}`). Hệ quả có chủ đích của `D-552` A1 / SRS §5.2: thân JSON nay được ghi lại bằng `JsonNode.ToJsonString()` — không còn dấu cách sau `:`.

| | Trước | Sau |
|---|---|---|
| Dòng đổi | `Assert.Contains("\"otp\": \"" + M + "\"", kq);` (phụ thuộc dấu cách) | `Assert.Equal(M, JsonNode.Parse(kq)!["otp"]!.GetValue<string>());` + cùng kiểm cho `"stk"` |
| GIỮ nguyên | `Assert.DoesNotContain("482913", kq)` · `Assert.DoesNotContain("123456789", kq)` | y nguyên |

Chỉ mạnh hơn (kiểm cả `stk`, kiểm theo giá trị đã parse); không nới gì khác. Mọi ca masker cũ còn lại xanh không sửa.

### 3. Số ca trước / sau (lượt này)

| Lệnh | Trước | Sau |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 8 warning (baseline) | 0 error, **8 warning** (0 mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 5108 | **5141** (0 fail, 0 skip) |

### 4. Negative control (tầng unit)

Dòng bằng chứng `negative-control.ps1` NC-86…NC-93 nằm ở bảng "Negative control" đầu tệp. Mọi lần: đã mở log `artifacts/negative-control/*-do.log` — **không** có `error CS`, đỏ là `Assert.* Failure` trên đúng ca nêu; log `-xanh.log` toàn xanh; `git status`/`git diff` của `Shipment.cs` sạch sau cùng. Lệnh: `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubApplyProviderEventTests.TC55|TC56"` (lệnh có biên dịch lại để đột biến có hiệu lực).

| Id | Tệp:dòng | Đột biến | Ca đỏ | Khôi phục |
|---|---|---|---|---|
| NC-86 | `Shipment.cs:303` | `boQua14 = source == Reconciliation …` → `source == (ShipmentStatusSource)(-1)` (bỏ ngoại lệ #14) | 3 ca TC-55: 2 `(a)(b)` + 1 `nhảy cấp` — `Assert.Equal() Failure` | xanh 10/10 |
| NC-87 | `Shipment.cs:305` | `&& !IsAbsorbing(from)` → `&& true` (vận đơn hấp thụ cũng được ngoại lệ — phá `D-543` Q2) | 3 ca TC-55 (f) | xanh 10/10 |
| NC-88 | `Shipment.cs:303` | `source == Reconciliation` → `source != Webhook` (`Pull` cũng được ngoại lệ) | TC-55 (d) Pull | xanh 10/10 |
| NC-89 | `Shipment.cs:298` | bỏ kẹp: `is { } hang && hang < receivedAtUtc ? hang : receivedAtUtc` → `is { } hang ? hang : receivedAtUtc` | 3/8 ca TC-56 ((a) +7 h, (a) 2099, (c) +6′) | xanh 8/8 |
| NC-90 | `Shipment.cs:298` | đổi dấu `hang < receivedAtUtc` → `hang > receivedAtUtc` (min thành max) | 4/8 ca TC-56 | xanh 8/8 |
| NC-91 | `Shipment.cs:290` | bỏ `RequireNotLocal(providerOccurredAtUtc, …)` | TC-56 (b) `thamSo: providerOccurredAtUtc` | xanh 8/8 |
| NC-92 | `Shipment.cs:291` | bỏ `RequireNotLocal(receivedAtUtc, …)` | TC-56 (b) `thamSo: receivedAtUtc` | xanh 8/8 |
| NC-93 | `Shipment.cs:292` | bỏ `RequireNotLocal(nowUtc, …)` | TC-56 (b) `thamSo: nowUtc` | xanh 8/8 |

NC-89 lần đầu báo lỗi hạ tầng của chính script (`WriteAllText … user-mapped section` — tệp bị khoá tạm); script thoát **trước** khi ghi, `git diff` xác nhận tệp nguyên trạng; chạy lại thành công (không tính là đỏ).

#### Masker (`ShipmentWebhookPayloadMasker.cs`) — chạy THỦ CÔNG, 📌 lệch quy trình có lý do

`negative-control.ps1` từ chối tệp chưa commit (exit 3) và `ShipmentWebhookPayloadMasker.cs` đang `M` (phần `be` D-552/D-553 chưa commit; QA không được commit). Thay thế: tập lệnh PowerShell tạm sao lưu **byte gốc**, đổi đúng MỘT chuỗi (kiểm xuất hiện đúng 1 lần), chạy `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests"` ⇒ khôi phục byte gốc trong `finally` ⇒ chạy lại; đối chiếu SHA-256 tệp trước = sau (`restoreHash=True` cả 5) và hash `git diff` của tệp trước = sau. Log: `artifacts/negative-control/20261215-NC-9x-{do,xanh}.log` (0 `error CS`). **Khi `be` commit phần masker, nên để ORCH chạy lại 5 NC này bằng `negative-control.ps1` để có dòng bằng chứng chuẩn.**

| Id | Dòng | Đột biến | Ca đỏ (trên 105 ca lọc) | Khôi phục |
|---|---|---|---|---|
| NC-94 | `Apply` `if (trimmed.Length > 0 && …)` | `> 0` → `< 0` (bỏ nhánh duyệt cây, luôn rơi regex) | 5: TC-57 (a) + (d) ×4 | xanh 105/105 |
| NC-95 | `KhoaNhayCam` | `"\|names?\|full_?names?\|…"` → `"\|name\|full_?names?\|…"` (bỏ hậu tố `s?` của `names?`) | 2: TC-57 (a) + (d) `names` | xanh 105/105 |
| NC-96 | `KhoaNhayCam` | bỏ `s?` của `full_?names?` và `{to\|from\|…}_?names?` | 3: TC-57 (d) `fullNames`/`receiver_names`/`Customer_Names` | xanh 105/105 |
| NC-97 | `CheQuaCayJson` | `catch (… JsonException or …)` → `catch (ArgumentException)` (JSON hỏng NÉM) | 6: TC-57 (c) ×3 + 3 ca cũ `TC07_…khong_nem…` | xanh 105/105 |
| NC-98 | `CheNutCon` | `CheChuoi(chuoi)` → `chuoi` (chuỗi trong cây không qua Email/SĐT/số dài) | 2: TC-57 (a) mở rộng + `TC07_payload_hang_gia_lap…` | xanh 105/105 |

### 5. Còn lại cho lượt 2 / khe hở

| Việc | Ghi chú |
|---|---|
| TC-54 (a)–(d) unit + Integration; TC-55 (a)(b) Integration reconciler (0 → 1 `ShipmentDeliveredEto`); TC-56 Integration (cột `ProviderOccurredAtUtc` giữ giá trị hãng, 1 `Warning` ở B2 + đối soát) | cần Docker (PostgreSQL + Redis thật); NC cho cờ `IsConfirmedByCarrier` ở reconciler (SRS TC-54) |
| TC-57 mức DB (`RawPayloadMasked` của dòng `ShpShipmentEvents` sau B2) | Integration |
| 5 NC masker chạy bằng `negative-control.ps1` | sau khi `be` commit masker |

---

## Lát `W21-4` — mục N257 phần 2 (D-550…D-553) — lượt QA 2/2: TC-54 + integration TC-55/TC-56/TC-57 + NC (phiên `N257`)

- Code được test (QA **không** sửa): `ShipmentReconciler.cs:367-376` (cờ `IsConfirmedByCarrier` ⇒ nguồn `Pull`), `CarrierStatusMapper.cs` (`CarrierStatusResolution`), `Shipment.ApplyProviderEvent` (`boQua14`, `mocSuKien`), `ShipmentWebhookPayloadMasker.cs` (nay ở project `Domain`, đã commit).
- Hạ tầng: Docker thật (PostgreSQL 5433 + Redis 6380) qua `LoyaltyHostFixture`/Host ABP — không stub "allow all".

### 1. Ca cũ phải sửa vì luật mới `D-550` C1 (arrange, **không nới assert**)

Chạy THẬT `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHub|FullyQualifiedName~PostgreSqlSchema"` trước khi sửa test: **6 đỏ / 366** (`artifacts/n257/qa2-integ-baseline.log`). Mọi ca đỏ đều kỳ vọng đối soát XÁC NHẬN `Delivered`/`Returned`, mà `BoMappingAsync` gieo `delivered`/`returned` với cờ `false` ⇒ nay chỉ `Pending`. Cách sửa: thêm tham số `xacNhanKetThuc` (mặc định `false`) vào `BoMappingAsync` (W212d: `MappingAsync(…, xacNhan)` chèn `ApprovedBy`/`ApprovedAtUtc` như ctor; W212e: `W212eGieo.BoMappingAsync`) — chỉ HAI dòng `delivered`/`returned` nhận cờ; ca cần xác nhận truyền `true` ở phần dựng dữ liệu. 0 dòng `Assert` bị đổi.

| Ca cũ | Tệp | Lý do đặt cờ `true` | Assert |
|---|---|---|---|
| `TC05_BR004_cho_Delivered_hang_Delivered__Applied_…` | `ShippingHubW212dHostTests` | kỳ vọng `Applied` + `Reconciliation` + `ConfirmedAtUtc` + 1 ETO `Delivered` từ đối soát | giữ nguyên |
| `TC30_BR005_PickedUp_khong_webhook_hang_Delivered__…` | `ShippingHubW212dHostTests` | kỳ vọng đối soát xác nhận `Delivered` (nhảy cấp) + `webhook_missing` | giữ nguyên |
| `TC30_BR005_Returning_khong_webhook_hang_Returned__…` | `ShippingHubW212dHostTests` | kỳ vọng đối soát xác nhận `Returned` | giữ nguyên |
| `TC33_InTransit_nhay_toi_Delivered__…` | `ShippingHubW212dHostTests` | kỳ vọng `Delivered` + `ConfirmedAtUtc` + dòng sổ `Applied` (D-119) | giữ nguyên |
| `TC31_BR014_duong_tay__diem_phat_webhook_missing_SAU_commit__…` | `ShippingHubW212eHostTests` | đường tay kỳ vọng `Applied`, trạng thái `7` đã commit khi phát metric | giữ nguyên |
| `TC31_BR014_duong_tay__listener_metric_nem_loi__…` | `ShippingHubW212eHostTests` | kỳ vọng `Applied`, `Delivered`, `ConfirmedAtUtc`, 1 dòng sổ | giữ nguyên |

3 ca `ShippingHubWebhookB2HostTests` (có `BoMappingAsync` riêng) **không** đỏ và không sửa — chỉ đường webhook (không đọc cờ, D-550 (1)). Ba ca còn dùng `BoMappingAsync` mặc định (cờ `false`) với reader `delivered` (`E7_xmin_lech…`, `Job_xmin_lech…`, `TC53_TC31_xmin_lech…`) vẫn xanh vì khẳng định rollback `xmin` (không phụ thuộc kết cục `Applied`/`PendingConfirmation`); **để nguyên** (không đặt cờ) — đổi arrange không cần thiết.

### 2. Phủ BR → test → tầng (lượt 2)

| BR / TC | Ý | Test | Tầng | Ca |
|---|---|---|---|---|
| **BR-SHP-002-004**, BR-009 / **TC-54** (a)(c) | cờ `false` ⇒ `Status` giữ, `PendingConfirmStatus = đích`, 0 `ConfirmedAtUtc`, `StatusSource` không đổi, 0 ETO `Delivered`/`Returned`/`StatusChanged`, dòng sổ `PendingConfirmation` + `MappedStatus`, đúng 1 `Warning` (có provider + mã thô, không mã vận đơn), outcome `Unchanged`; `Delivered` **và** `Returned` | `ShippingHubW212dHostTests.TC54_BR004_D550_a_c_co_false__…` (Theory) | Integration | 2 |
| BR-004 / TC-54 (b)(c) | CÙNG dòng, cờ `true` ⇒ `Applied` + `Reconciliation` + `ConfirmedAtUtc ≠ null` + 1 ETO đúng loại + 0 cảnh báo | `TC54_BR004_D550_b_c_co_true__…` (Theory) | Integration | 2 |
| BR-004 / TC-54 (a)(b) đường JOB | `ShipmentReconcileJob` cùng luật | `TC54_BR004_D550_a_b_duong_JOB__…` (Theory bool) | Integration | 2 |
| BR-004 / TC-54 (a)(b) đường TAY | `TriggerReconcileAsync` cùng luật | `ShippingHubW212eHostTests.TC54_BR004_D550_a_b_duong_tay__…` (Theory bool) | Integration | 2 |
| BR-004 / TC-54 (đích khác) | `InTransit → OutForDelivery` cờ `false` vẫn `Applied`, 0 cảnh báo (không đọc cờ) | `TC54_D550_dich_khac_Delivered_Returned_khong_doc_co__…` | Integration | 1 |
| BR-004 / TC-54 (d) | webhook `Delivered` + dòng ánh xạ cờ `true` (job nhặt lại) vẫn `PendingConfirmation`, 0 `ConfirmedAtUtc`, 0 ETO | `TC54_BR004_D550_d_webhook_Delivered_voi_co_true__…` | Integration | 1 |
| BR-004 / TC-54 hợp đồng miền | nguồn `Pull` ⇒ `PendingConfirmation` (0 ETO, `StatusSource` giữ); `Reconciliation` ⇒ `Applied` + `ConfirmedAtUtc` + 1 ETO đúng loại; `Webhook` luôn `PendingConfirmation`; `CarrierStatusResolution` mang cả trạng thái và cờ trong MỘT bản ghi | `ShippingHubTc54ConfirmFlagTests.TC54_BR004_D550_*` | Unit | 7 |
| **BR-004**, BR-003 / **TC-55** (a)(b) | đối soát (cờ `true`) mốc hãng 10:00 < mốc đã áp 10:05 ⇒ `Applied`, `ConfirmedAtUtc ≠ null`, 1 ETO (**0 → 1**), mốc giữ 10:05; `Delivered` + `Returned` | `TC55_BR004_D551_C2_doi_soat_moc_hang_cu_hon_moc_da_ap__…` (Theory) | Integration | 2 |
| BR-004 / TC-55 (d) | cờ `false` (⇒ `Pull`) + mốc hãng cũ ⇒ vẫn `IgnoredStale`, 0 xác nhận, 0 ETO, dòng sổ `IgnoredStale` | `TC55_BR004_D551_C2_d_co_false_va_moc_hang_cu__…` | Integration | 1 |
| BR-003 / **TC-56** | mốc hãng +7 h ⇒ cột `ProviderOccurredAtUtc` của dòng sổ GIỮ giá trị hãng; `LastProviderEventAtUtc` bị kẹp (≤ lúc nhận); vận đơn `Applied`; đúng 1 `Warning` "TƯƠNG LAI" | `TC56_BR003_D551_A2_moc_hang_tuong_lai_7h__…` | Integration | 1 |
| **BR-006**, NFR-004 / **TC-57** mức DB | webhook thật qua `ShipmentWebhookReceiver` mang `to_address{…}`, `names[…]`, `receiver{name,phone}` ⇒ `RawPayloadMasked` ở `ShpShipmentEvents`: 0 "Lê Lợi/Bến Nghé/Nguyễn Văn A/Trần Thị B/SĐT"; `JsonNode.Parse` được; `event_id`/`status`/`tracking` còn; sau B2 (job nhặt lại ⇒ `Applied`) cột KHÔNG đổi | `TC57_BR006_NFR004_D552_RawPayloadMasked_o_DB_…` | Integration | 1 |

Ghi chú TC-57 (mức DB): ca dùng `event_id` không chứa chuỗi số dài vì masker (cũ) che chuỗi ≥ ngưỡng chữ số — GUID hex làm `event_id` bị che một phần (`EVT-65ba***…`); không phải lỗi, nhưng **cần BA/BE biết** nếu hãng thật dùng `event_id` số dài: giá trị khoá nhận dạng trong `RawPayloadMasked` sẽ bị che (cột `ProviderEventId` riêng vẫn nguyên, nên không ảnh hưởng chống trùng).

Số ca thêm: **7 unit** (`ShippingHubTc54ConfirmFlagTests`) + **15 integration** (TC-54: 10, TC-55: 3, TC-56: 1, TC-57: 1). 

### 3. Số ca trước / sau (lượt này)

| Lệnh | Trước | Sau |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 8 warning (baseline) | 0 error, **8 warning** (0 mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 5141 | **5148** (0 fail, 0 skip) |
| `dotnet test test/eCommerce.IntegrationTests --filter "ShippingHub\|PostgreSqlSchema"` | 366 (6 đỏ do `D-550` — xem §1) | **381** (0 fail, 0 skip; 6 m 22 s) |

### 4. Negative control (lượt 2) — tất cả bằng `negative-control.ps1` (exit 0)

Dòng bằng chứng nằm ở bảng "Negative control" đầu tệp (NC-99…NC-106 + NC-94…NC-98 chạy lại). Mọi lần đã mở log `artifacts/negative-control/*-do.log`: **0 `error CS`**, đỏ là `Assert.* Failure` trên đúng ca nêu; `-xanh.log` toàn xanh; sau cùng `git status` không có tệp `modules/**` đổi. Lệnh test: `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC54"` (NC-99…103), `~TC55_BR004_D551` (NC-104), `~TC56_BR003_D551` (NC-105), `~TC57_BR006_NFR004_D552` (NC-106); `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests"` (NC-94…98).

| Id | Tệp:dòng | Đột biến | Ca đỏ | Khôi phục |
|---|---|---|---|---|
| NC-99 | `ShipmentReconciler.cs:370` | `… Returned && !mapped.IsConfirmedByCarrier)` → `… && false)` (bỏ điều kiện cờ — **NC bắt buộc của SRS TC-54**) | 4/12: TC-54 (a)(c) ×2 + job `false` + tay `false` | xanh 12/12 |
| NC-100 | `CarrierStatusMapper.cs:67` | mapper luôn trả cờ `true` | 4/12 (cùng nhóm (a)) | xanh 12/12 |
| NC-101 | `CarrierStatusMapper.cs:67` | mapper luôn trả cờ `false` (không đọc cột) | 4/12: TC-54 (b)(c) ×2 + job `true` + tay `true` | xanh 12/12 |
| NC-102 | `ShipmentReconciler.cs:370` | đảo điều kiện `!mapped.IsConfirmedByCarrier` → `mapped.IsConfirmedByCarrier` | 8/12 (cả (a) lẫn (b) và các ca TC05/TC30/TC33 cũ) | xanh 12/12 |
| NC-103 | `ShipmentReconciler.cs:370` | đọc cờ ở MỌI đích (bỏ giới hạn `Delivered`/`Returned`) | 1/12: `TC54_D550_dich_khac_…` | xanh 12/12 |
| NC-104 | `Shipment.cs:303` | bỏ ngoại lệ #14 của đối soát — TC-55 **integration** | 2/3: TC-55 (a)(b) (0 `ShipmentDeliveredEto`/`ReturnedEto`) | xanh 3/3 |
| NC-105 | `Shipment.cs:298` | bỏ kẹp mốc `min(hãng, nhận)` — TC-56 **integration** | 1/1 (`LastProviderEventAtUtc` nhảy +7 h) | xanh 1/1 |
| NC-106 | `ShipmentWebhookPayloadMasker.cs:83` | `Length > 0` → `Length < 0` (bỏ nhánh duyệt cây) — TC-57 **mức DB** | 1/1 (tên/địa chỉ còn trong cột) | xanh 1/1 |
| NC-94…98 | `ShipmentWebhookPayloadMasker.cs` | 5 đột biến masker của lượt 1 (bảng §4 lượt 1) chạy lại bằng script — thay thế dòng chạy tay | 5 / 2 / 3 / 6 / 2 ca (trên 105) — khớp lượt 1 | xanh 105/105 |

### 5. Nợ còn lại (có chủ)

| Việc | Chủ | Lý do |
|---|---|---|
| TC-54 mức **unit của `ShipmentReconciler`** (chọn nguồn theo cờ) | `qa` | reconciler cần DB + UoW + outbox + reader giả; không có seam thuần. Phủ bằng 10 ca Integration + NC-99…103 (cùng điều kiện đỏ). Unit chỉ phủ hợp đồng miền mà reconciler dựa vào |
| TC-56 (b) mức integration (`Kind = Local` ở reader/đường gọi) | `qa` | đã phủ 3 NC unit (NC-91…93); reader `NormalizeUtc` quy `Unspecified ⇒ Utc` không sinh `Local` — không có đường vào thực tế để dựng integration |
| TC-57 mức DB cho dòng `reconcile:*` (`RawPayloadMasked` do reconciler tự dựng) | `qa` | JSON do reconciler sinh chỉ có `code`/`occurred`/`cod`/`hasCarrierReason` (không PII), đã khẳng định ở TC05 (`Contains hasCarrierReason`, `DoesNotContain tracking`) |

## Lát `W21-4` — mục N257 phần 3 — REV E1: TC-57 (e) masker với JSON trùng khoá (phiên `N257`, vai `qa`, tầng UNIT)

- Nguồn: `docs/reviews/SHP-002-review.md` E1 (P2, "chưa xác nhận bằng chạy"). Hợp đồng đối chiếu: chú thích lớp `ShipmentWebhookPayloadMasker` ("hàm thuần, tất định, không ném") + SRS §5.2/BR-SHP-002-006/NFR-004 + TC-57 (c) ("không ném").
- Ca thêm (chỉ `test/**`, 0 sửa code sản phẩm): `ShippingHubWebhookMaskerTests.TC57_BR006_D552_e_E1_JSON_hop_le_trung_khoa_khong_nem_va_khong_lo_PII` (Theory, 6 dòng InlineData): trùng ở gốc + `phone` · `phone` trùng nhau · trùng trong object lồng + `to_phone` · khoá tên trùng trong object lồng (`receiver.name`) · trùng trong phần tử mảng + `receiver_name` · trùng ở khoá chuỗi thường (`note` ×2 mang SĐT/email). Khẳng định: `Apply` KHÔNG ném; kết quả KHÔNG chứa PII gốc.

### Kết luận E1: **TÁI HIỆN** (trên .NET 10, `net10.0`)

Lệnh: `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubWebhookMaskerTests"` ⇒ **6 đỏ / 111** (cả 6 dòng Theory đỏ; 105 ca cũ xanh). Lỗi: `System.ArgumentException: An item with the same key has already been added. Key: a|note|phone…` — ngăn xếp `OrderedDictionary.Add` ← `JsonObject.InitializeDictionary` ← `JsonObject.get_Count` ← `Enumerable...ToList` ← `ShipmentWebhookPayloadMasker.CheNut` (`:128`) ← `CheQuaCayJson` (`:119`, ngoài `try`) ← `Apply` (`:85`). Đúng cơ chế REV E1 (JsonObject dựng lười, ném khi duyệt lần đầu).

| Trước | Sau (CÓ ca đỏ — KHÔNG sửa sản phẩm, giữ đỏ cho `be`) |
|---|---|
| `dotnet test test/eCommerce.Tests` = 5148 | 5154 = **5148 xanh + 6 đỏ** (số ca tăng +6, 0 skip) |

- Sửa mong đợi (của `be`, không phải `qa`): đưa `CheNut(goc)` + `ToJsonString` vào `try` của `CheQuaCayJson` (bắt `ArgumentException`/`InvalidOperationException` ⇒ `null` ⇒ regex dự phòng). Sau sửa 6 ca phải xanh; NC bắt buộc (bỏ bọc `try` ⇒ 6 ca đỏ) chạy lại bằng `negative-control.ps1` SAU khi `be` commit — chưa chạy được ở lượt này (ca đỏ sẵn ⇒ chưa có trạng thái "xanh" để khôi phục).
- Các đường gọi cùng gốc (chưa có ca): `ShipmentOverrideService.cs:162`, `ShipmentDeliveryAdminService.cs:158` (ghi chú người dùng gõ JSON trùng khoá ⇒ 500). Sau khi `be` sửa masker, hai đường này tự hết lỗi; nếu `be` sửa riêng từng chỗ thì cần thêm ca.

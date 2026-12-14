# Testplan `SHP-002` — chia theo lát

- SRS: `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` · kiến trúc `docs/features/shipping/SHP-002-arch.md` (§4 schema, §4.1 trigger, §7 lát `W21-2b`)
- Nhánh: `feat/gd3-wp21-webhook-van-don` · chuỗi `gd3-2` · WP-21
- 📌 **Testplan chia lát:** mỗi lát một mục; mục dưới **chỉ** phủ lát đã nêu. BR/TC còn lại thuộc các lát sau (bảng phủ 53 TC ở `SHP-002-arch.md` §7: `W21-2b` ⇒ **TC-06, TC-29, TC-41**).

---

## Lát `W21-2b` — 3 bảng + 1 hàm + 2 trigger + migration `Added_ShippingHub_ShipmentEventsAndDiscrepancies` — phiên `N249`

- Code được test (BE đã xong, QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs` (3 entity), `modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs` (`IndexNames`, `CheckNames.ShipmentEventPayloadHash`, `TriggerNames`), `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` (+3 `DbSet`), `src/eCommerce.EntityFrameworkCore/Migrations/20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies.cs` (hàm `shp_shipment_events_append_only()` + `TR_ShpShipmentEvents_AppendOnly` + `TR_ShpShipmentEvents_NoTruncate`).
- Hợp đồng test: SRS TC-06, TC-29, TC-41; `SHP-002-arch` §4/§4.1/§7; `D-541` #10 (trigger), `D-544` (Q4 `ActualStatus` nullable, Q5 `ActualCurrency char(3)`), S24.
- Tệp test mới: `test/eCommerce.IntegrationTests/PostgreSqlShippingHubShp002SchemaTests.cs` (**55** ca, PostgreSQL 17 thật qua Testcontainers + 1 DB phụ cho TC-41; EF thật qua `eCommerceDbContext` + ABP lazy provider tối giản — không stub "allow all").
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

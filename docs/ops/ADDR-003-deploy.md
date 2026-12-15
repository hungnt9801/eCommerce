# Triển khai `ADDR-003` — chuẩn hoá địa chỉ 3 cấp ⇄ 2 cấp (ánh xạ 63→34, sổ cái, hàng đợi review)

> Viết ở phiên `N220` (hàng `W19-5`, F6 đóng WP-19, nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`, 12/12/2026); **cập nhật ở `N261`**
> (hàng `W19-p5`, F6 đóng WP-19 vá P2) sau phiên `N260` (hàng `W19-p`) · nhánh `feat/gd3-wp19-va-p2` (cắt từ đỉnh
> `origin/tich-hop/gd3-2` = `c5efc277`, đã chứa `W19-5`; HEAD khi cập nhật `82c6771e`) → `tich-hop/gd3-2` · 15/12/2026.
> Quyết định liên quan: `D-93`, `D-454`, `D-457`, `D-460`, `D-463`, `D-467`, `D-468`, `D-471`, `D-475`, `D-482`, `D-484`, `D-486`,
> `D-555`, `D-556`, `D-557`.
> Tài liệu này chỉ mô tả **vận hành**; thiết kế nằm ở `docs/features/address/ADDR-003-arch.md`.

⛔ **KHÔNG release ra môi trường có dữ liệu khách thật** khi còn 3 điểm chặn ở §1.1. Merge `tich-hop/gd3-2` → `main` còn cần
biên bản **người ký** (`D-454` ⛔(b)). Nợ P2 #1, #2 đã đóng ở `N260` (§1.2); còn lại P2 #12, #13.

## 1. Phạm vi

- Nhánh/PR: `feat/gd3-wp19-va-p2` (cắt từ đỉnh `origin/tich-hop/gd3-2` = `c5efc277`, đã chứa `W19-5`; code cuối của vá P2 là
  `afdd702e`, HEAD `82c6771e` sau commit đóng phiên `N260`) → `tich-hop/gd3-2` (chuỗi GĐ3, `D-216`; fast-forward là việc của hàng
  `W19-p5`; G6 đã XANH ở run `49562925324`, head `26509371`, `D-447` — sẵn sàng FF vào `tich-hop/gd3-2`). Nhánh gốc `feat/gd3-wp19-chuan-hoa-dia-chi` (HEAD `edac77e`) là phần `N214`–`N220` đã nằm trong
  nhánh tích hợp. Production chỉ nhận qua PR tích hợp `tich-hop/gd3-2` → `main` — **chưa** được phép (`D-454`).
  Các số đo diff/tệp ngay dưới là của `N220` (nhánh gốc), không đo lại ở `N261`.
- Phần mã được triển khai (module `Address`, `ADDR-003`), đo bằng `git diff --shortstat origin/tich-hop/gd3-2...HEAD`:
  - **BE** (`modules/ src/ shared/`): 49 tệp, +19.433/−92 (gồm Designer/ModelSnapshot của migration). Gồm sổ cái chuẩn hoá,
    nạp lô ánh xạ, hàng đợi review, job soát lại, job chuẩn hoá lô, ETO + outbox.
  - **FE** (`apps/ packages/`): 31 tệp, +4.144/−23 — hai màn `address/review` và `address/mapping` ở
    `apps/admin-web/app/[business]/address/`, cùng `packages/api-client/openapi.v1.json` + `schema.d.ts` (hợp đồng đổi).
  - **Test** (`test/`): 22 tệp, +7.575/−9.
  - Điểm vào chính: `modules/Address/eCommerce.Address.Application/AddressNormalizationAppService.cs` ·
    `AddressNormalizer.cs` · `AddressReviewService.cs` · `AddressRenormalizeJob.cs` · `AddressBatchNormalizeJob.cs` ·
    `AddressNormalizationWorker.cs` · `src/eCommerce.HttpApi/Controllers/AddressNormalizationController.cs`.
- Migration: **2** migration expand-only, áp **liên tiếp** bằng `DbMigrator` (migration 1 rồi migration 2).
  **Migration 1** `src/eCommerce.EntityFrameworkCore/Migrations/20261211032958_Add_Addr003_ChuanHoaDiaChi.cs` (commit `63fc840`) — chỉ
  `CreateTable` ×4 + `CreateIndex` + 5 `CREATE UNIQUE INDEX` bằng **SQL thô** có `NULLS NOT DISTINCT`. **Không** ALTER/DROP
  bảng cũ, **không** backfill. Đã áp ở DB dev trong `N214` sau `pg_dump`: tệp
  `artifacts/pg-dump/N214-W19-2.dump`, handover `docs/nhanh/handover-n214.md` ghi **4.006.581 byte**; tệp trên đĩa khớp
  đúng **4.006.581 byte** (đã kiểm `ls -la`, ngày 12/12/2026).

  **Migration 2** `src/eCommerce.EntityFrameworkCore/Migrations/20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks.cs`
  (`N260`, hàng `W19-p`, `D-556`) — do EF sinh, **expand-only**, **không đổi dữ liệu**, **không** sửa migration 1. `Up` = **2**
  `AddCheckConstraint` trên `AddrNormalizationLedger` ("có mã ⇒ có phiên bản"); `Down` = **2** `DropCheckConstraint`:

  | Tên CHECK | Biểu thức |
  |---|---|
  | `CK_AddrNormalizationLedger_FromCodeHasSchemaVersion` | `("FromProvinceCode" IS NULL AND "FromDistrictCode" IS NULL AND "FromWardCode" IS NULL) OR "FromSchemaVersion" IS NOT NULL` |
  | `CK_AddrNormalizationLedger_ToCodeHasSchemaVersion` | `("ToProvinceCode" IS NULL AND "ToWardCode" IS NULL) OR "ToSchemaVersion" IS NOT NULL` |

  Vế `To*` chỉ có `ToProvinceCode` + `ToWardCode` (bảng không có `ToDistrictCode`; `D-556`). Đã áp ở DB dev `ecommerce` (cổng 5433) bằng
  `dotnet run --project src/eCommerce.DbMigrator` **sau** `pg_dump`: tệp `artifacts/pg-dump/N260-W19-p.dump` (gitignore). Handover
  `docs/nhanh/handover-n260.md` §3 ghi "197 121 byte"; **đo lại bằng `ls -l` ngày 15/12/2026 thì tệp là 4.125.071 byte** (`197121` là
  cột nhóm của `ls -la`, không phải kích thước). Trước khi áp, ledger dev 0 dòng, 0 dòng vi phạm (`D-556` ③).
  Kèm guard `TuDauVao` ở domain (`D-557`) — chỉ là mã ứng dụng, không đổi schema.

  | Bảng | Nội dung | CHECK | Index (ngoài PK) |
  |---|---|---|---|
  | `AddrNormalizationLedger` | sổ cái chuẩn hoá **append-only** (BR-08) | 7 ở migration 1: `_InputHashHex`, `_Method`, `_Outcome`, `_ReasonCode`, `_RejectNote`, `_SchemaVersion`, `_SourceLedgerId`; **+2 ở migration 2** (`_FromCodeHasSchemaVersion`, `_ToCodeHasSchemaVersion`) ⇒ **9** | 9 thường `IX_AddrNormLedger_*` + unique `UX_AddrNormLedger_Tenant_IdempotencyKey` |
  | `AddrNormalizationInputTexts` | chuỗi tự do (PII) tách bảng, `D-105` | 1: `CK_AddrNormInputTexts_KhongRong` | unique `UX_AddrNormInputTexts_Tenant_Ledger` |
  | `AddrUnitMappingImports` | bản ghi lô nạp ánh xạ | 4: `_LegalBasis`, `_Outcome`, `_SoDem`, `_SourceHashHex` | `IX_AddrUnitMappingImports_ImportedAtUtc` + unique `UX_AddrUnitMappingImports_Tenant_SourceHash_Applied` |
  | `AddrUnitMappings` | dòng ánh xạ 63→34 | 8: `_CoverageNote`, `_FromCode`, `_IsActiveSupersededBy`, `_LegalBasis`, `_Level`, `_MappingKind`, `_SchemaVersion`, `_ToCode` | 3 thường (`_Group_Active`, `_ImportId`, `_SupersededBy`) + unique `UX_AddrUnitMappings_Tenant_Import_FromTo`, `UX_AddrUnitMappings_Tenant_FromTo_Active` |

  Bảng trên là schema do migration 1 tạo; migration 2 chỉ thêm 2 CHECK vào `AddrNormalizationLedger` (không thêm bảng/index/FK).
  FK duy nhất: `FK_AddrUnitMappings_AddrUnitMappingImports_ImportId` (`ON DELETE RESTRICT`, cùng module).
- Không đụng `eCommerce.slnx` · `Directory.Packages.props` · `pnpm-lock.yaml` · `.github/**` · `docker-compose.yml` · Dockerfile
  (đã kiểm: `git diff --name-only origin/tich-hop/gd3-2...HEAD` lọc 6 đường dẫn này ⇒ **0** dòng).
- **Có thay đổi FE** (W19-3) và hợp đồng OpenAPI `v1` đổi ⇒ thứ tự **merge BE trước, FE sau** (xem §3).
- Liên kết: thiết kế `docs/features/address/ADDR-003-arch.md` · SRS
  `docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` · testplan `docs/tests/ADDR-003-testplan.md` · review
  `docs/reviews/ADDR-003-review.md` · review vá P2 `docs/reviews/ADDR-003-w19p-review.md` · biên bản phiên
  `docs/nhanh/handover-n214.md`, `docs/nhanh/handover-n219.md`, `docs/nhanh/handover-n260.md`.

### 1.1. Điểm chặn release (ghi lại, **không** tự giải quyết ở đây)

| # | Điểm chặn | Nguồn | Trạng thái | Chủ |
|---|---|---|---|---|
| R1 | **PII `freeText`** — ai/khi nào/đường nào xoá bản ghi chuỗi `AddrNormalizationInputTexts`, thời hạn lưu, có trong bản xuất dữ liệu cá nhân không, văn bản thay NĐ 13/2023. WP-19 **không** code method/permission/job xoá nào. | `D-454` ⛔(a), `D-105`, R3-5, Q21 | **Chặn release**; chưa có người chốt | người quyết (pháp lý) |
| R2 | **P2 #12** — snapshot có `SoNhaDuong` + `DiaChiDayDu` nằm nguyên văn trong `MessagingIdempotencyRecords.Result` (`AddressNormalizationAppService.cs:84-98`), không có đường xoá (`XoaHetHanAsync` 0 nơi gọi). Là một phần của R1: nếu Q21 chốt "xoá thật" thì bảng này phải nằm trong phạm vi xoá hoặc ngừng lưu số nhà. | `D-468` (TẠM CHỐT, chấp nhận ở WP-19), `docs/reviews/ADDR-003-review.md` #12 | **Chặn release** tới khi người xác nhận `D-468` hoặc buộc lưu kết quả tối giản | người duyệt quyết; `be` thi công nếu sửa |
| R3 | **Nguồn ĐVHC production dùng giả lập** — lô ánh xạ 63→34 trong WP-19 là fixture; production chỉ được nạp từ **file công bố của cơ quan nhà nước** (có `SourceHash` + `LegalBasis` thật). **Không** nạp fixture/file thử vào production. | `D-93`, `D-454` ⛔(c), R3-7 | **Chặn release** tới khi có file chính thức | người quyết; `ops` nạp |

### 1.2. Nợ trước merge `main` / release (nguyên văn chủ + hạn từ review; cập nhật theo `N260`)

Review vá P2 `docs/reviews/ADDR-003-w19p-review.md` (`N260`): `VERDICT: PASS` · P1 = 0 · P2 = 0 · P3 = 3 (cho riêng đợt vá).

| # | Nợ | Trạng thái | Chủ | Hạn |
|---|---|---|---|---|
| 1 | CHECK "có mã ⇒ có `SchemaVersion`" cho `From*`/`To*` của `AddrNormalizationLedger` + guard `TuDauVao` (P2) | **ĐÃ ĐÓNG ở `N260`** — migration mới `20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks` (`D-556`) + guard `TuDauVao` NÉM (`D-557`); `W19-p` thêm 8 ca `BR002_D556_*`/`BR002_D557_*` và 6 `InlineData` ở `PostgreSqlAddressNormalizationSchemaTests`; review `ADDR-003-w19p-review.md` đóng P2 #1 (biểu thức CHECK khớp `D-556` từng ký tự ở cả 5 nơi) | `be` (+ `qa`) | xong |
| 2 | Test quét chặn `UpdateAsync`/`DeleteAsync`/`HardDeleteAsync` trên repo ledger (BR-08) + negative control (P2) | **ĐÃ ĐÓNG ở `N260` (hạ P3)** — `AddressNormalizationLedgerAppendOnlyScanTests` (+12 ca `BR008_*`, có đối chứng dương) và negative control `W19p-NC-2` đỏ → xanh; review hạ #2 xuống P3 theo tiêu chí của bảng nợ gốc, phần dư thành P3 "a" dưới đây | `qa` | xong; phần dư theo P3 "a" |
| 12 | Xem R2 | Còn nguyên; người đã xác nhận `D-468` ở `D-555` ③ nhưng chặn release tới khi R1 (Q21) có quyết định | người duyệt quyết | Trước **release** ra môi trường có dữ liệu khách thật |
| 13 | Job soát lại quét lại **mọi** lô `Applied` mỗi giờ, chưa có mốc "đã soát" | Còn nguyên | `be` | Trước khi bật multi-tenant thật **hoặc** khi hàng đợi review > ~1.000 dòng (điều kiện nào đến trước) |

P3 mới của `W19-p` (rev, `docs/reviews/ADDR-003-w19p-review.md`; chép từ `docs/nhanh/handover-n260.md` §5, không chặn release):

| # | Nợ (P3) | Chủ | Hạn |
|---|---|---|---|
| a | Bộ dò BR-08 nói phủ `DbSet` nhưng không phủ hết (khai báo thật `DbSet<Address.AddressNormalizationLedgerEntry>` có tiền tố; `this._soCai`, `IRepository<…>?` lọt); hôm nay 0 vi phạm. Mở rộng regex + ca đối chiếu, hoặc chặn ở `SaveChanges`/trigger | `qa` | Trước merge `main` (không chặn) |
| b | Tài liệu còn chữ "⬜ kế hoạch W19-p"/"hiện chưa kiểm" và số dòng dẫn code cũ (`ADDR-003-arch.md` `:243-244, 248`; SRS `:410-411, 1228`); SRS TC-02 thiếu câu D-557 "guard áp mọi factory qua `TuDauVao`, kể cả `GhiDauVaoSai`" | `ba` (+`arch`) | Trước `W19-p5` |
| c | Chú thích `CoMaThieuPhienBan` nói "dùng chung hai vế" nhưng chỉ gọi cho `From*` (vế `To*` dựa CHECK DB) | `be` | Lượt sửa kế |

Các nợ P3 còn nguyên từ `ADDR-003-review.md` (#3–#11, #14–#17; P3 #6 "CHECK chiều ngược" cố ý **không** gộp, `D-556`) giữ như review gốc.

> ℹ️ Nợ #1 **không** sửa tại chỗ trong migration `20261211032958_…`: nhánh đã có 5 migration nối sau và DB dev đã áp migration 1 ⇒
> sửa tại chỗ làm các DB đã áp **im lặng thiếu CHECK**. Đã đi đường **migration mới** (`D-556`). Hệ quả khi triển khai: mọi môi trường
> phải áp **cả hai** migration theo thứ tự (§3 bước 5–6).

## 2. Biến môi trường

> ⚠️ Chuỗi `Address:Normalize:*`, `Address:ReNormalize:*`, `Address:Review:*`, `Address:Batch:*` xuất hiện trong code là **định dạng
> khoá idempotency/khoá sổ cái** do server dựng (`AddressNormalizationKeys.cs`), **không** phải cấu hình — không đặt chúng trong
> `.env`/`appsettings`/secret store. Cấu hình thật của `ADDR-003` chỉ gồm các khoá dưới đây.

| Tên | Loại | Mặc định | Khuyến nghị production | Ghi chú |
|---|---|---|---|---|
| `Address:Normalization:JobPeriodMinutes` | `IConfiguration` (section `Address:Normalization`, int) — `AddressNormalizationOptions.JobPeriodMinutes` | `60` (`<= 0` ⇒ dùng 60) | `60`; **nâng lên** (ví dụ `240`) là đường lùi tạm cho nợ #13 | Nhịp `AddressNormalizationWorker` (lưới quét soát lại, rồi job lô A4). Worker **luôn được đăng ký** và `RunOnStart = true`; không có cờ tắt worker, tắt qua 2 Setting dưới. Hiện **không** có giá trị nào trong `appsettings*.json`. |
| `Address.Normalization.RenormalizeJob.Enabled` | **ABP Setting** (bảng `AbpSettings`; phạm vi Default/Configuration/Global/Tenant) | **`true`** | `true` (là lưới an toàn `D-457`); `false` chỉ để lùi khẩn | Job soát lại sau mỗi lô ánh xạ mới. Đọc **theo tenant** trong `CurrentTenant.Change(t)`. Khi chưa có lô `Applied` nào (production chưa nạp) ⇒ lượt chạy **không có việc**. |
| `Address.Normalization.BatchJob.Enabled` | **ABP Setting** | **`false`** | **`false`** | Job A4 chuẩn hoá lô địa chỉ thô `ChuaChuanHoa`. Mặc định **TẮT**. Chỉ bật theo tenant sau khi đóng nợ #13 và có người xác nhận (job tải mọi địa chỉ `ChuaChuanHoa` vào bộ nhớ, P3 #15). |
| `Address.Normalization.ReviewExpiry.Enabled` | **ABP Setting** | **`false`** | **`false`** | **Chưa có job nào đọc cờ này** (Q6 còn mở) ⇒ bật cũng không có tác dụng. Không đặt. |
| `Address:Cache:Enabled` | `IConfiguration` (bool; rỗng/không parse được ⇒ bật) | bật | bật | **Không đổi ở WP-19** (thuộc `ADDR-001`, `D-242`); nhắc vì cùng module: `false` tắt cache tra cứu danh mục, đọc thẳng DB. |
| `Address:Cache:TtlSeconds` | **ABP Setting** | `86400` | `86400` | **Không đổi ở WP-19** (`D-242`). Giá trị sai ⇒ dùng 86400 + `LogWarning`. |

- **Không** có secret mới, **không** có biến môi trường hạ tầng mới (không đổi compose/CI). Đổi giá trị 3 Setting `Address.Normalization.*`
  bằng endpoint `setting-management/*` của ABP (tiền lệ `docs/ops/PRC-001-deploy.md` §2) — **không** cần deploy lại;
  nhà cung cấp `Configuration` của ABP cũng bật nên có thể đặt qua section `Settings` của `IConfiguration`. Không commit giá trị
  production vào repo (O1).
- Các khoá `Address:Sync:*` và `Address:CarrierSync:*` là của `ADDR-001`/`ADDR-002`, **không** đổi ở WP-19 (xem `docs/ops/ADDR-001-deploy.md`,
  `docs/ops/ADDR-002-deploy.md`). Các tệp worker tương ứng không nằm trong diff WP-19.
- Quyền mới (định nghĩa trong `eCommercePermissionDefinitionProvider.cs`): `Addresses.UnitMapping.Import`, `Addresses.Mapping.View`,
  `Addresses.Normalization.Execute`, `Addresses.Normalization.Review`; `UnitMapping.Import` và `Mapping.View` chỉ phía **Host** (dữ liệu ánh xạ dùng chung). Cấp quyền cho vai vận hành là việc của người quản trị
  hệ thống sau khi triển khai, không nằm trong migration.

## 3. Thứ tự triển khai

1. **Backup DB trước khi chạm schema** (K-01/M9): `pg_dump -Fc` ra tệp **ngoài repo** (ví dụ `artifacts/pg-dump/<PROD>-addr003.dump`),
   ghi đường dẫn + kích thước tệp vào biên bản triển khai. DB dev đã có bản trước migration 1: `artifacts/pg-dump/N214-W19-2.dump`, và bản trước migration 2: `artifacts/pg-dump/N260-W19-p.dump`
   (4.125.071 byte, đo lại 15/12/2026).
2. **Chốt điều kiện vào production** — chỉ khi R1, R2, R3 ở §1.1 đã có quyết định của người **và** hai migration ở §1 sẽ áp liên tiếp (nợ #1, #2 ở §1.2 đã đóng ở `N260`). Nếu chưa:
   dừng ở môi trường dev/staging không có dữ liệu khách thật.
3. **Merge code BE trước** (`feat/gd3-wp19-chuan-hoa-dia-chi` → `tich-hop/gd3-2` → `main`), sau đó **FE** (hai màn `address/*` +
   `packages/api-client`). Lý do: FE gọi 8 route `v1` có trong `schema.d.ts`; FE ra trước BE sẽ gọi route chưa có (`404`).
4. **Build binary mới**: `dotnet build eCommerce.slnx --no-incremental` (kỳ vọng 0 error, 0 warning mới).
5. **Áp migration bằng binary MỚI qua `DbMigrator`** (M5) — **KHÔNG** dùng `dotnet ef database update` (M6, `D-75`):
   `dotnet run --project src/eCommerce.DbMigrator`
   — `DbMigrator` áp **liên tiếp** `20261211032958_Add_Addr003_ChuanHoaDiaChi` rồi `20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks`
   (cùng một lượt chạy, theo thứ tự `MigrationId`).
   **Trước khi áp migration 2 lên DB có dữ liệu ledger** (production, nếu migration 1 đã áp từ trước): chạy truy vấn đếm dòng vi phạm ở §4
   (dòng "2 CHECK mới"); `ADD CONSTRAINT` sẽ bị PostgreSQL từ chối nếu còn dòng vi phạm.
6. **Kiểm DB thật** (không tin `exit=0`):
   - `SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%Addr003%' ORDER BY 1;` → đúng **2** dòng, theo thứ tự:
     `20261211032958_Add_Addr003_ChuanHoaDiaChi` rồi `20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks`. Thiếu dòng sau ⇒ binary
     cũ hoặc `DbMigrator` chưa áp (M5): dừng, không coi là xong.
   - 4 bảng tồn tại:
     `SELECT tablename FROM pg_tables WHERE tablename IN ('AddrNormalizationLedger','AddrNormalizationInputTexts','AddrUnitMappingImports','AddrUnitMappings');`
     → **4** dòng. Dùng `\d "<Bảng>"` để xem cột/CHECK/FK.
   - **Index unique trên bảng multi-tenant có `NULLS NOT DISTINCT`** (M7, BR-09):
     `SELECT indexname, indexdef FROM pg_indexes WHERE indexname IN ('UX_AddrNormLedger_Tenant_IdempotencyKey','UX_AddrNormInputTexts_Tenant_Ledger','UX_AddrUnitMappingImports_Tenant_SourceHash_Applied','UX_AddrUnitMappings_Tenant_Import_FromTo','UX_AddrUnitMappings_Tenant_FromTo_Active');`
     → phải thấy **đủ 5 dòng** và `indexdef` của **cả 5** chứa **`NULLS NOT DISTINCT`**; hai index có `WHERE` (`…_Applied` ⇒ `"Outcome" = 0`,
     `…_FromTo_Active` ⇒ `"IsActive"`) còn phải thấy đúng mệnh đề `WHERE`. Thiếu cụm này = ràng buộc mất tác dụng im lặng
     (PostgreSQL coi `NULL` là khác nhau, `TenantId` của dữ liệu host là `NULL`).
   - Đếm CHECK: `SELECT conrelid::regclass AS bang, count(*) FROM pg_constraint WHERE contype='c' AND conrelid::regclass::text IN ('"AddrNormalizationLedger"','"AddrNormalizationInputTexts"','"AddrUnitMappingImports"','"AddrUnitMappings"') GROUP BY 1;`
     → Ledger **9** (7 + 2 của migration 2) · InputTexts **1** · Imports **4** · Mappings **8** ⇒ tổng **22**. Ledger chỉ **7** (tổng 20) nghĩa là
     migration 2 chưa áp.
   - **2 CHECK mới của migration 2** (đích danh tên, không chỉ đếm tổng):
     `SELECT conname, pg_get_constraintdef(oid) AS def FROM pg_constraint WHERE contype='c' AND conrelid='"AddrNormalizationLedger"'::regclass AND conname IN ('CK_AddrNormalizationLedger_FromCodeHasSchemaVersion','CK_AddrNormalizationLedger_ToCodeHasSchemaVersion') ORDER BY conname;`
     → **đủ 2 dòng**; `def` của dòng `From…` nhắc `FromProvinceCode`, `FromDistrictCode`, `FromWardCode` và `FromSchemaVersion`; dòng `To…` nhắc
     `ToProvinceCode`, `ToWardCode` và `ToSchemaVersion` (không có `ToDistrictCode`).
   - Tên bảng/index/CHECK khớp hằng trong
     `modules/Address/eCommerce.Address.EntityFrameworkCore/AddressDbContextModelCreatingExtensions.cs`; test hàng rào
     `test/eCommerce.IntegrationTests/PostgreSqlAddressNormalizationSchemaTests.cs` liệt kê đích danh 5 unique (và, từ `N260`, thêm 6 `InlineData` cho 2 CHECK mới).
7. **Cờ job**: giữ `RenormalizeJob.Enabled=true` (mặc định), `BatchJob.Enabled=false`, `ReviewExpiry.Enabled=false`. Không đổi gì nếu không có lý do.
8. **Nạp lô ánh xạ đầu tiên** (hành động dữ liệu, **không** làm lúc triển khai): chỉ bằng **file chính thức** (R3), qua màn
   `address/mapping` hoặc `POST` import có quyền `Addresses.UnitMapping.Import` (Host). Mỗi lần nạp thành công sẽ kích hoạt job soát lại
   (ETO `AddressUnitMappingsImportedEto` + lưới quét `D-457`). Nạp xong, theo dõi tải DB (nợ #13).
9. **Kiểm sau triển khai** (§5) rồi mới coi là xong.

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi | Ghi chú |
|---|---|---|
| Soát lại sinh nhiều review hơn dự kiến / tải DB tăng sau khi nạp lô | Đặt `Address.Normalization.RenormalizeJob.Enabled=false` (theo tenant hoặc Global) ⇒ job bỏ qua từng tenant, **0** dòng sổ mới. **Hoặc** nâng `Address:Normalization:JobPeriodMinutes` (đường lùi tạm của nợ #13, giữ lưới an toàn). | Dòng sổ cũ giữ nguyên (**append-only**, BR-08) — không xoá/sửa. Tắt cờ làm mất lưới `D-457`: sau khi xử lý xong phải bật lại và chạy tay soát lại cho lô đã bỏ lỡ. 0 code, 0 migration. |
| Job chuẩn hoá lô A4 chạy sai | `Address.Normalization.BatchJob.Enabled=false` (mặc định đã tắt). | Dòng sổ `Normalized`/`NeedsReview` đã ghi **không** tự xoá; địa chỉ đã gán kết quả cần xử lý bằng đường review/chuẩn hoá lại (dòng mới), **không** sửa tay DB. |
| Lô ánh xạ nạp nhầm | **Không** có endpoint xoá lô. Nạp lô **mới đúng** (thay thế theo nhóm: `UnitMapping.NgungHieuLuc` tắt dòng cũ, `SupersededByImportId` trỏ lô mới); lô cũ giữ nguyên làm vết. | Lô trùng `SourceHash` đã `Applied` ⇒ `0307`. Ánh xạ là dữ liệu có `LegalBasis` — sửa qua đường nạp, không sửa tay. |
| Mã `ADDR-003` lỗi cần bỏ | `git revert` **đúng** commit chạm `Address`/hợp đồng, theo thứ tự ngược (mới → cũ), lấy SHA bằng `git log --oneline origin/tich-hop/gd3-2..HEAD -- modules/Address`: `4a616d4` (D-483, trường trạng thái trên DTO review) · `f2af2cb` + `080e7cb` (S7 API v1 + map HTTP `03xx`) · `6533306` (S6 job soát lại/lô) · `27aed05` (S5 review) · `fae9821` (S4 chuẩn hoá) · `ea7ec07` (S3 nạp ánh xạ) · `63fc840` (S2 EF + migration) · `ad2ddcd` (S1 domain/contracts). FE: `c74bc5e` (hai màn) + `56c5e80` (menu). | Revert **FE trước, BE sau** (ngược thứ tự merge). **Không** revert file migration nếu DB đã áp (xem dưới). Sau revert phải sinh lại `openapi.v1.json`/`schema.d.ts` (`pnpm gen:api`) cho khớp. |
| 2 CHECK "có mã ⇒ có phiên bản" của `AddrNormalizationLedger` (migration 2, `D-556`) | **Lùi = `Down` của migration 2** (đúng 2 `DropCheckConstraint`) **hoặc** `ALTER TABLE "AddrNormalizationLedger" DROP CONSTRAINT "CK_AddrNormalizationLedger_FromCodeHasSchemaVersion", DROP CONSTRAINT "CK_AddrNormalizationLedger_ToCodeHasSchemaVersion";` thủ công. Sau đó bỏ migration + 2 dòng `HasCheckConstraint` khỏi mã (đúng thứ tự của `D-556` ④). | **Khác** dòng "Schema 4 bảng" ngay dưới: `Down` của migration 2 **không** mất dữ liệu (không đổi/xoá dòng nào) nên lùi được ngay cả khi ledger có dữ liệu. Rủi ro nằm ở bước **áp**: ở production sổ cái có dữ liệu thì `ADD CONSTRAINT` bị PostgreSQL **từ chối** nếu còn dòng vi phạm ⇒ **trước khi áp** chạy truy vấn đếm (câu này tự viết từ biểu thức của migration, **chưa chạy trên production**): `SELECT count(*) FILTER (WHERE NOT (("FromProvinceCode" IS NULL AND "FromDistrictCode" IS NULL AND "FromWardCode" IS NULL) OR "FromSchemaVersion" IS NOT NULL)) AS vi_pham_from, count(*) FILTER (WHERE NOT (("ToProvinceCode" IS NULL AND "ToWardCode" IS NULL) OR "ToSchemaVersion" IS NOT NULL)) AS vi_pham_to FROM "AddrNormalizationLedger";` — cả hai cột phải **0**. Khác 0 ⇒ **dừng**, báo `be`/người; sổ cái append-only (BR-08) nên **không** `UPDATE` sửa tay. Dev đã đo 0 dòng vi phạm trên ledger 0 dòng (`N260`). |
| Schema 4 bảng `Addr*` | **KHÔNG** chạy `Down`/`DROP` ở production. Để 4 bảng lại. | Migration 1 **expand-only**. `Down` của **migration 1** chỉ `DropTable` 4 bảng mới nên mất **toàn bộ** sổ cái (`SRS` §11 cấm rollback khi ledger có dữ liệu thật). Bảng rỗng/không còn phục vụ khi tắt cờ. **0** bảng cũ bị đổi. |
| `eCommerce.slnx` / `Directory.Packages.props` / `pnpm-lock.yaml` | Không cần — WP-19 **không** đổi 3 tệp này | Đã kiểm bằng `git diff --name-only origin/tich-hop/gd3-2...HEAD`. |

- Nếu đã revert **file migration** khỏi assembly mà DB đã áp: dòng `__EFMigrationsHistory` thừa vô hại (EF bỏ qua migration không còn
  trong assembly); **không** tự xoá dòng lịch sử, **không** xoá 4 bảng. Với migration 2: revert file mà **không** `Down` trước thì 2 CHECK
  vẫn nằm trong DB (vô hại, chỉ chặn ghi dòng sai); muốn bỏ thì `DROP CONSTRAINT` thủ công như dòng trên. Chạy lại `dotnet run --project src/eCommerce.DbMigrator` để xác nhận
  **không** áp/drop gì và `exit=0`.
- Mất dữ liệu ngoài ý muốn trên DB dev/staging: khôi phục `pg_restore` từ tệp dump bước 1 (dev: `artifacts/pg-dump/N214-W19-2.dump` trước migration 1, `artifacts/pg-dump/N260-W19-p.dump` trước migration 2),
  rồi áp lại bằng `DbMigrator` mới.
- Sau revert, kiểm Host khởi động được, worker log "JOB address-normalization: bắt đầu một lượt" (hoặc không còn nếu đã revert hết) và `GET /health-status` = `200`.

## 5. Cổng (số đo thật)

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, G3) | `exit 0` · **15 bước** · unit **2906/2906** (tăng 2) · integration **356/356** (10 phút 59 giây) · FE bước 7 + `gen:api` không đổi `schema.d.ts` (90/90 path) · trên worktree sạch tại `0ed7aaf` | `docs/nhanh/handover-n219.md` §1, log `artifacts/agents/n219/kiem-tat-ca.log` |
| `kiem-db.ps1` sau cổng (`D-438`) | `exit 0` · **25/25** bất biến DAT · 0 HỎNG | `docs/nhanh/handover-n219.md` §1 |
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · 0 error · 8 warning (không mới) | `docs/nhanh/handover-n219.md` §1 |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6) | **XANH** — dispatch `ci.yml` trên nhánh WP (Linux, `D-447`), run `48878064178`, head `7007eb3`: job `cong-15-buoc` attempt 1 `success`, `Evidence.json` `verdict = Passed`, `runAttempt = 1`, **27/27** bước (tối thiểu 12), 0 bước bỏ qua · unit **2906/2906** · integration **356/356** · E2E `167/167` ca · visual **27/27** ảnh khớp + 27 ca axe · bundle (< 200 KB, `D-361`) và perf chạy và đạt · job `openapi-drift` `success`. Job riêng `e2e-playwright` **đỏ ở setup bước 7** "Build Web Admin": `next build` lỗi `next/font` (`TypeError … reading '1'`, tải Google Font Inter) — ngoài 27 bước `-DayDu`, `layout.tsx` không đổi ở WP-19; xử lý theo tiền lệ `D-421` ①(b), ghi nợ ở handover `N220`. Windows đỏ tất yếu ở so ảnh (`D-335`), không dùng làm G6. | `gh run view 48878064178`, `artifacts/agents/n220-ci/` (`Evidence.json`, `gate.log`) |
| Review F5 | `VERDICT: PASS` · P1 = 0 · P2 = 4 (#1, #2, #12, #13) · P3 = 14 | `docs/reviews/ADDR-003-review.md` |

Các dòng trên là số đo của `N219`/`N220` (trước đợt vá). Số đo của đợt vá P2 (`N260`, hàng `W19-p`, nhánh `feat/gd3-wp19-va-p2`):

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · 0 error · **8** warning (= baseline, 0 mới) | `docs/nhanh/handover-n260.md` §1 |
| `dotnet test test/eCommerce.Tests --no-build` | **5174** pass / 0 fail / 0 skip (**+20** so với baseline 5154) | `docs/nhanh/handover-n260.md` §1 |
| `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~Address"` | **182** pass / 0 fail (Testcontainers `postgres:17-alpine`; QA đo) | `docs/nhanh/handover-n260.md` §1 |
| `node --test .claude/hooks/test/hooks.test.mjs` | **49/49** | `docs/nhanh/handover-n260.md` §1 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | **PASS** | `docs/nhanh/handover-n260.md` §1 |
| `npm --prefix tools run check:mermaid` | **215** khối, **0** lỗi | `docs/nhanh/handover-n260.md` §1 |
| Negative control `W19p-NC-1`…`NC-4` | cả 4 **exit 1 → khôi phục → exit 0**, đỏ vì assert (đã mở log); `W19p-NC-1b` do ORCH chạy lại bằng `negative-control.ps1` sau commit: exit 1 → exit 0, log `artifacts/negative-control/20261215-193252-*.log` | `docs/nhanh/handover-n260.md` §1 |
| Review `W19-p` | `VERDICT: PASS` · P1 = 0 · P2 = 0 · P3 = 3 | `docs/reviews/ADDR-003-w19p-review.md` |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6) lượt 1 | 🔴 **ĐỎ — không phải G6.** Run `49543420954` (dispatch `N261`, head `82c6771e`, `D-447`): job `cong-15-buoc` đỏ ở bước 10 do 3 ca integration (818/821; unit 5174 pass); `openapi-drift` và `e2e-playwright` `success`. 2 ca tất định (`PostgreSqlShippingHubShp002SchemaTests` TC41 tĩnh và `W212d0_…`) vỡ vì migration `20261215115820_…` nối vào cuối `Assets/schema.sql` còn helper cắt `sau` đến hết tệp (`N260` chỉ chạy integration `~Address`). 1 ca ngẫu nhiên (`ShippingHubWebhookB1HostTests.TC07`) do masker che đoạn số trong GUID event id. Không dispatch lại cùng head (`D-447` ①(6)). | `D-558`; `artifacts/agents/n261-ci/` (gitignore) |
| Sửa theo `D-558` (commit mới, chỉ `test/**`) | Helper cắt `sau` theo mã migration (fail-closed) và TC07 dùng event id không chữ số; **0** mã sản phẩm đổi. Đo cục bộ (ORCH chạy từng lệnh một mình): `dotnet build eCommerce.slnx --no-incremental` exit 0, 0 error, **8** warning (= baseline) · unit **5174** pass · cả bộ integration `--no-build` **821** pass / 0 fail (27 phút 41 giây) · TC07 ×20 là **20/20** pass · hooks **49/49** · link PASS · mermaid **215** khối 0 lỗi | `D-558`; `artifacts/agents/n261/` (gitignore) |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6) lượt 2 | ✅ **XANH** — dispatch `ci.yml` trên nhánh WP (Linux, `D-447`), run `49562925324`, head `2650937128c88986f6eb7a64d76cb1d5a20ccefd` (`26509371`): job `cong-15-buoc` attempt 1 `success`, `Evidence.json` `verdict = Passed`, `runAttempt = 1`, **27/27** bước (tối thiểu 12), 0 bước bỏ qua · unit **5174/5174** · integration **821/821** (12 phút 49 giây trên CI) · E2E `167/167` ca · DB bất biến **25/25** · probe số địa chỉ **17/17** · visual **27/27** ảnh khớp + 27 ca axe · bundle (< 200 KB, `D-361`) và perf chạy và đạt · job `openapi-drift` `success` · job `e2e-playwright` `success`. Windows không dùng làm G6 (`D-335`). | `gh run view 49562925324`; `artifacts/agents/n261-ci2/` (`Evidence.json`, `gate.log`; gitignore) |

- `agent ops` **không** tự chạy build/test/`kiem-tat-ca` trong các phiên này (ORCH đo); các số trên chép từ handover `N219` và `N260`, không đo lại.
  G6 của đợt vá P2 là **lượt 2** (run `49562925324`, XANH); lượt 1 (run `49543420954`) đã đỏ nên **không** dùng làm G6.

### Kiểm sau triển khai (thủ công)

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF `apps/admin-web`) | **`200`** |
| Route `v1` của `address-normalization` (8 route, ví dụ `review-queue`, `mappings`) **không** token | **`401`** (ma trận `TC20_NFR010_BR013_…` ở `test/eCommerce.IntegrationTests/AddressNormalizationHttpTests.cs`) |
| Cùng route **có** token thiếu quyền `Addresses.Normalization.*` | **`403`** (đo bằng test tích hợp; probe runtime `403` có thể vẫn "CHUA DO" — nợ `D-252`, không ghi "403 OK" khi chưa đo) |
| `POST …/normalize` thiếu header `Idempotency-Key` | **`400`** `Messaging:0003` |
| Cờ job | `RenormalizeJob.Enabled=true`, `BatchJob.Enabled=false`; log worker có dòng "JOB address-normalization: bắt đầu một lượt" mỗi `JobPeriodMinutes`; **0** dòng `AddrNormalizationLedger` mới khi chưa nạp lô |
| `AddrUnitMappingImports` / `AddrUnitMappings` trên production trước khi có file chính thức | **0** dòng (R3: không nạp fixture) |
| FE: mở `address/review` và `address/mapping` | Có 3 trạng thái tải/rỗng/lỗi; nút nạp chỉ hiện với quyền `Addresses.UnitMapping.Import`; `403` server ⇒ trạng thái từ chối |

## 6. Khi hỏng — ai gọi

- **Chuẩn hoá/ánh xạ sai, mã `03xx` sai nhánh, review kẹt `0308`/`0312`**: gọi **`be`** (chủ `AddressNormalizer`, `AddressReviewService`,
  `AddressRenormalizeJob`, `UnitMappingResolver`).
- **Hợp đồng liên module (`AddressNormalizedEto`, `AddressUnitMappingsImportedEto`) đổi hình dạng / ranh giới module**: gọi **`arch`**.
- **Job soát lại/lô không chạy, chạy quá tải, cờ/nhịp sai** (`Address.Normalization.*`, `JobPeriodMinutes`): gọi **`ops`** (cấu hình); lỗi
  thuật toán/tải theo số lô (nợ #13): gọi **`be`**.
- **Migration / bảng / index unique `NULLS NOT DISTINCT` sai, `DbMigrator` hỏng**: gọi **`ops`** (chạy `DbMigrator` bằng binary mới, kiểm DB thật).
  **Không** dùng `dotnet ef database update`, **không** `Down`/`DROP` ở production.
- **Ghi sổ cái bị CHECK từ chối (`23514` ở `CK_AddrNormalizationLedger_*CodeHasSchemaVersion`), guard `TuDauVao` NÉM `ArgumentException`, `DbMigrator` không áp
  được migration 2 vì còn dòng vi phạm, hoặc test quét BR-08 đỏ**: gọi **`be`** (lỗi nguồn dựng dòng sổ) / **`qa`** (test quét, nợ P3 "a" ở §1.2); `ops` chỉ
  xác nhận trạng thái DB và `DbMigrator`.
- **Nạp lô ánh xạ sai/không có file chính thức, PII `freeText`, `MessagingIdempotencyRecords.Result`**: **chuyển người** (R1–R3) — `ops` **không** tự xử,
  không xoá dữ liệu thật, không nạp fixture lên production.
- **FE `address/*` hiển thị sai/`schema.d.ts` lệch**: gọi **`fe`**; lệch OpenAPI do BE đổi hợp đồng: **`be`** rồi `pnpm gen:api`.
- **Không chắc về secret/NCC/production**: báo **ORCH** để mở `blocked`, không tự xử.

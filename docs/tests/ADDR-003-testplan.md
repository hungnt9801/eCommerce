# Testplan `ADDR-003` — 11/12/2026

- SRS: [`addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md`](../features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md)
- Nhánh: `feat/gd3-wp19-chuan-hoa-dia-chi`
- **Phạm vi hiện tại: lát S6** (job soát lại, job lô A4, 2 cấp → 3 cấp) **và S7** (mặt HTTP, `/api/v1`). Bảng phủ **đủ** `BR-01`..`BR-17` (mỗi BR một dòng, tên test thật) nay có ở mục **F4 — Bảng phủ BR** (hàng `W19-4`, phiên N219) cuối tệp.

## 1. Test của lát S6

| BR / quyết định | TC | Test (tệp) | Tầng |
|---|---|---|---|
| BR-04, NFR-04, `D-478` | TC-09 | `AddressThreeLevelGuardTests.cs`, `AddressRenormalizeTests.cs` (`D478_*`) | Unit + Integration |
| BR-06 | TC-41, TC-45 | `AddressRenormalizeTests.cs` | Integration |
| BR-07 | TC-08 (A4), TC-38, TC-44, TC-47, TC-50, TC-51 | `AddressRenormalizeTests.cs` | Integration |
| BR-10 | TC-46, TC-50 | `AddressRenormalizeTests.cs` | Integration |
| BR-11 | TC-43 | `AddressRenormalizeTests.cs` | Integration |
| BR-12 | TC-38 | `AddressRenormalizeTests.cs` | Integration |
| BR-17 | TC-36 | `AddressRenormalizeTests.cs` | Integration |
| NFR-07 | TC-21, TC-51 | `AddressRenormalizeTests.cs` | Integration (2 tenant) |
| `D-452`, `D-453`, `D-457`, `D-476`, `D-477` | TC-38 | `AddressRenormalizeTests.cs` | Integration |

## 2. Test của lát S7

| BR / quyết định | TC | Test (tệp · tên) | Tầng |
|---|---|---|---|
| BR-13, NFR-10, `D-482` | TC-20 | `AddressNormalizationHttpTests.cs` · `TC20_*` (8 route v1 + 9 route `/api/app`; `401`/`403`/`403` quyền khác/`200`) | Integration |
| BR-13 | TC-22 | `AddressNormalizationV1SurfaceTests.cs` · `TC22_*` (cùng `BatBienPhanQuyenTests` `TC01`/`TC02`) | Unit |
| `D-482` | — | `AddressNormalizationV1SurfaceTests.cs` · `D482_*`; `AddressReviewTests.cs` · `D471_*` | Unit |
| `D-482` (bộ lọc, phân trang) | — | `AddressNormalizationHttpTests.cs` · `D482_*` | Integration |
| BR-06, `D-458`, `D-482` (`review-wards`) | TC-48 | `AddressNormalizationHttpTests.cs` · `D458_D482_*` | Integration |
| BR-09, BR-11, BR-14, `D-461` (mã `03xx` → status) | — | `AddressNormalizationHttpTests.cs` · `D461_*` (`0302`/`0305`/`0313` không có đường HTTP: chỉ kiểm bảng map) | Integration |
| BR-10, `D-480` | — | `AddressNormalizationHttpTests.cs` · `D480_*` | Integration |
| BR-16, `D-481` | — | `AddressNormalizationHttpTests.cs` · `D481_*` | Integration |
| BR-17, `D-467`, `D-475` (qua v1) | — | `AddressNormalizationHttpTests.cs` · `D467_D475_*` | Integration |

## 2a. Test của `D-483` (ô "Số nhà, đường", hàng `W19-3`)

| BR / quyết định | TC | Test (tệp · tên) | Tầng |
|---|---|---|---|
| BR-01, `D-469`, `D-483` | — | `AddressReviewTests.cs` (IntegrationTests) · `D483_BR001_*` (5 ca (i)–(v), 6 lượt chạy) | Integration |
| BR-01, `D-483` | — | `AddressReviewTests.cs` (Tests) · `D483_BR001_DTO_*` (4 lượt) | Unit |

Hàng `Pending` chỉ liệt kê nguồn `ChuaChuanHoa`/`NghiNgo` còn đọc được: ca nguồn `DaChuanHoa` và ca không đọc được nguồn đọc DTO từ phản hồi `confirm`/`reject`.

## 3. Số đo

| Bộ | Trước S6 | Sau S6 | Sau S7 | Sau `D-483` |
|---|---|---|---|---|
| `dotnet test test/eCommerce.Tests` | 2884 | 2895 | 2900 | 2904 |
| `dotnet test test/eCommerce.IntegrationTests` | 304 | 336 (2 lượt) | 350 (1 lượt, hai nửa: 95 + 255) | chỉ chạy nửa `AddressNormalizationTests`: 101 |

## Negative control

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-11 | NC-1 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:381 | D-476: ghi lo dang soat thay lo sinh ung vien | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D476_quet_lai_lo_cu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-2 | modules/Address/eCommerce.Address.Application/AddressNormalizer.ThreeLevel.cs:50 | D-478: tra nguyen snapshot ban v1 nguon | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D478_BR004_ket_qua_giu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-4 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:101 | D-457: them cua so 30 ngay cho luoi quet | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC50_BR007 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-5 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:226 | D-460: danh sach tenant thanh [null] | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC51_BR007 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-11 | modules/Address/eCommerce.Address.Domain/Normalization/AddressNormalizationLedgerEntry.cs:270 | TC-43: dong quyet dinh khong chep MappingImportId | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC43_BR011_xac_nhan_C | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-14 | modules/Address/eCommerce.Address.Application/AddressUnitMappingsImportedHandler.cs:35 | D-457: handler ETO khong goi job | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D457_BR007_handler | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-7 | modules/Address/eCommerce.Address.Application/AddressNormalizer.ThreeLevel.cs:67 | 0305: chi chan khi khong co bo nao | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D478_BR004_hai_bo | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-3 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:429 | D-452: sap DESC thanh ASC | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC38_D452_thay_ca_hai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-6 | modules/Address/eCommerce.Address.Application/AddressBatchNormalizeJob.cs:128 | TC-08: job A4 bo loc dia chi da co NeedsReview | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC08_BR007_job_lo_A4 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-8 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:529 | D-477: review dang cho luon coi la ket qua khac | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D477_review_mo_sau_lo | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-9 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:520 | D-477: bo nhanh khac lo | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D477_lo_thay_nhom | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-10 | modules/Address/eCommerce.Address.Domain/Normalization/AddressNormalizationLedgerEntry.cs:346 | D-453: con tro tro dong lien truoc thay vi dong dau | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC38_D453 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-12 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:420 | D-111: dao uu tien ve (2) truoc ve (1) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC46_BR010 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-13 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:143 | A8: bo qua co tat job soat lai | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D457_co_tat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-15 | modules/Address/eCommerce.Address.Application/AddressNormalizationWorker.cs:35 | D-457: worker khong goi luoi quet | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC50_BR007 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-16 | modules/Address/eCommerce.Address.Application/AddressRenormalizeJob.cs:204 | D-111: nhom bi rut van keo ma ket qua vao ve (2) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~TC45_BR006 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-17 | modules/Address/eCommerce.Address.Application/AddressNormalizer.ThreeLevel.cs:25 | TC-09: them tham chieu cap huyen vao luong 2 sang 3 cap | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~AddressThreeLevelGuardTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-1 | src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:503 | D-480: bo dong map Messaging 0003 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D480_BR010 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-2 | src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:371 | D-461: 0312 map 400 thay 409 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D461_BR011 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-3 | src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:326 | D-481: 0006 map 422 thay 400 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D481_BR016 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-4 | modules/Address/eCommerce.Address.Application/AddressReviewService.cs:153 | D-458: bo loc xa dang mo | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D458_D482 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-5 | modules/Address/eCommerce.Address.Application/AddressReviewService.cs:151 | D-482: bo loc phien ban danh muc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D458_D482 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-6 | modules/Address/eCommerce.Address.Application/AddressReviewService.cs:356 | D-458: confirm bo guard xa nguoi chon | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D458_D482 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-7 | src/eCommerce.HttpApi/Controllers/AddressNormalizationController.cs:69 | D-482: controller bo quyen hep cua import (TC-20 HTTP van xanh vi app service chan) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~AddressNormalizationV1SurfaceTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-8 | src/eCommerce.HttpApi/Controllers/AddressNormalizationController.cs:18 | BR-13: them AllowAnonymous cap class controller v1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~AddressNormalizationV1SurfaceTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-9 | src/eCommerce.HttpApi/Controllers/AddressNormalizationController.cs:167 | D-482: skipCount sai (bo nhan co trang) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D482_review_queue_v1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-10 | src/eCommerce.HttpApi/Controllers/AddressNormalizationController.cs:103 | D-482: controller bo qua includeInactive | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D482_mappings | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-11 | src/eCommerce.HttpApi/Controllers/AddressNormalizationController.cs:40 | D-482: controller bo qua sourceEntityType | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D482_review_queue_v1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | S7-NC-12 | modules/Address/eCommerce.Address.Application.Contracts/Normalization/AddressNormalizationContracts.cs:248 | D-467: so nha cua confirm vao audit log | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D467_D475_BR017_qua_v1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | D483-NC-1 | modules/Address/eCommerce.Address.Application/AddressDirectory.cs:197 | D-483: dao ve IsNullOrWhiteSpace trong ThieuSoNhaKhiChuanHoaTaiCho (unit) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~D483\|FullyQualifiedName~D469" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | D483-NC-2 | modules/Address/eCommerce.Address.Application/AddressDirectory.cs:197 | D-483: dao ve IsNullOrWhiteSpace trong ThieuSoNhaKhiChuanHoaTaiCho (integration D483 + D469) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~D483\|FullyQualifiedName~D469" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | D483-NC-3 | modules/Address/eCommerce.Address.Application/AddressDirectory.cs:197 | D-483: bo ve trang thai ChuaChuanHoa trong ham dung chung | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~D483" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | FE-NC-1 | apps/admin-web/lib/address.ts:187 | FE W19-3: dao dieu kien bat buoc so nha (thieuSoNha) | pnpm -C apps/admin-web exec vitest run lib/address.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | FE-NC-2 | apps/admin-web/lib/address.ts:214 | FE W19-3: gui streetLine ca khi o khong hien (thanXacNhan) | pnpm -C apps/admin-web exec vitest run lib/address.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-12 | F4-NC-1 | modules/Address/eCommerce.Address.EntityFrameworkCore/eCommerce.Address.EntityFrameworkCore.csproj:9 | BR-15: EFCore them ProjectReference toi src/eCommerce.Domain ngoai allowlist | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC27_BR015 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-12 | F4-NC-2 | modules/Address/eCommerce.Address.Domain/AddressErrorCodes.cs:7 | BR-15/D-455: ma Address xuat hien token MessagingErrorCodes | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC27_BR015 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | W19p-NC-1 (thu cong, xem ghi chu W19-p) | modules/Address/eCommerce.Address.Domain/Normalization/AddressNormalizationLedgerEntry.cs:345 | D-557: tat vi tu CoMaThieuPhienBan (`=> phienBan is null && cacMa.Any(m => m is not null);` thanh `=> false;`) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BR002_D55 | exit 1 (do: 5 ca fail `Assert.Throws() Failure: No exception was thrown`, 3 pass) -> khoi phuc (sha256 y het) -> exit 0 (xanh: 8/8) |
| 2026-12-15 | W19p-NC-2 | modules/Address/eCommerce.Address.Application/AddressReviewService.cs:82 | BR-08/P2 #2: them loi goi _soCai.DeleteAsync (xoa cung dong so cai) vao AddressReviewService | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BR008 | exit 1 (do: `BR008_so_cai_…` fail, thong diep `AddressReviewService.cs: _soCai.DeleteAsync`, KHONG phai loi bien dich) -> khoi phuc -> exit 0 (xanh: 30/30) |
| 2026-12-15 | W19p-NC-3 (thu cong) | modules/Address/eCommerce.Address.EntityFrameworkCore/AddressDbContextModelCreatingExtensions.cs:540-542 | D-556: go HasCheckConstraint `CK_AddrNormalizationLedger_ToCodeHasSchemaVersion` khoi model EF | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~AddressNormalizationSchemaGuardTests | exit 1 (do: `BR_ADDR_003_009_model_khai_dich_danh_ten_index_va_CHECK` fail `Assert.All() Failure: 1 out of 22 items`, 4 pass) -> khoi phuc (sha256 y het) -> exit 0 (xanh: 5/5) |
| 2026-12-15 | W19p-NC-4 (thu cong) | test/eCommerce.IntegrationTests/Assets/schema.sql (cuoi tep) | D-556 vi PostgreSQL that: DB khong co CHECK `CK_AddrNormalizationLedger_FromCodeHasSchemaVersion` (cau `ALTER TABLE ... ADD CONSTRAINT` doi thanh `SELECT 1;`) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~PostgreSqlAddressNormalizationSchemaTests | exit 1 (do: 5 fail = 4 ca `TC17_CHECK_so_cai_chan_gia_tri_sai` From* khong con 23514 + `TC17_moi_bang_co_dung_tap_CHECK`) -> khoi phuc (cmp y het) -> exit 0 (xanh: 48/48) |
| 2026-12-15 | N261-NC-b | test/eCommerce.IntegrationTests/Assets/schema.sql:5402 | D-558 NC-b: chen ALTER TABLE ShpShipments ADD COLUMN X vao khoi W21-2b (SHP-002) cua schema.sql => TC41 tinh DO | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC41_migration_SHP002_khong_ALTER\|FullyQualifiedName~W212d0_migration_chi_3" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | N261-NC-c | test/eCommerce.IntegrationTests/Assets/schema.sql:5414 | D-558 NC-c: chen them mot ALTER TABLE ShpDiscrepancies ADD CONSTRAINT vao khoi W21-2d0 cua schema.sql => ca 2d0 tinh DO | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC41_migration_SHP002_khong_ALTER\|FullyQualifiedName~W212d0_migration_chi_3" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-15 | N261-NC-d | modules/ShippingHub/eCommerce.ShippingHub.Domain/Webhooks/ShipmentWebhookPayloadMasker.cs:79 | D-558 NC-d: ShipmentWebhookPayloadMasker.Apply tra nguyen dau vao (guard IsNullOrEmpty thanh is not null) => TC07 DO | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~TC07_BR006_NFR004" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-25 | D673-NC-1 | test/eCommerce.IntegrationTests/AddressNormalizationTests.cs:101 | raise exception 'QA ep loi sau khi ghi so cai -> raise exception 'QA doi chu sau khi ghi so cai | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~TC26_BR012' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-25 | D673-NC-2 | test/eCommerce.IntegrationTests/AddressNormalizationTests.cs:101 | truoc commit, nguon=%' -> truoc commit, %' | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~TC26_BR012' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Ghi chú lát S7:

- `S7-NC-7` chạy bằng `TC20_*` thì **vẫn xanh**: app service giữ `[Authorize]` hẹp riêng nên nới quyền ở controller không đổi hành vi HTTP. Đột biến đỏ ở test unit `AddressNormalizationV1SurfaceTests` (dòng bằng chứng ở bảng trên).
- `S7-NC-9` lần đầu **vẫn xanh** (trang 2 chỉ thử với `pageSize=1`); đã thêm assert trang 2 với `pageSize=2` vào ca `D482_review_queue_*`, sau đó đỏ.

## W19-p — hàng vá `ADDR-003-review.md` P2 #1/#2 (`D-555` ④, `D-556`, `D-557`; phiên N260, nhánh `feat/gd3-wp19-va-p2`)

| Việc | Test | Tầng | Đột biến đỏ → xanh |
|---|---|---|---|
| P2 #1 — 2 CHECK mới ở ledger (`D-556`) | `AddressNormalizationSchemaGuardTests.BR_ADDR_003_009_model_khai_dich_danh_ten_index_va_CHECK` (22 tên; đang đỏ 20≠22 trước khi thêm 2 tên); `PostgreSqlAddressNormalizationSchemaTests` · `TC17_CHECK_so_cai_chan_gia_tri_sai` +6 ca (`From*` tỉnh/huyện/xã + dòng `ReasonCode = 5`, `To*` tỉnh/xã; vế `To*` **không** có huyện), `TC17_moi_bang_co_dung_tap_CHECK` (ledger 9 tên) | Unit + Integ (PostgreSQL 17 thật, schema từ `Assets/schema.sql` sinh lại từ migration thật) | `W19p-NC-3` (model), `W19p-NC-4` (DB) |
| P2 #1 — guard `TuDauVao` (`D-557`) | `AddressNormalizationEntityTests` · 5 test `BR002_D556_*`/`BR002_D557_*` (8 ca): `GhiDauVaoSai` mã đúng định dạng + `FromSchemaVersion = null` ⇒ `ArgumentException` (4 tổ hợp tỉnh/huyện/xã); mã rác + phiên bản null ⇒ **không** NÉM, `From*` null (thứ tự lọc → guard); không mã nào + phiên bản null ⇒ hợp lệ; `GhiChuanHoa`/`GhiCanXacNhan` có mã + thiếu phiên bản ⇒ NÉM, có phiên bản ⇒ ghi được, không mã ⇒ ghi được. TC-37 (integration, `"ABCDE"`) **giữ nguyên** | Unit (domain) | `W19p-NC-1` |
| P2 #2 — BR-08 đường `UpdateAsync`/`DeleteAsync` | `AddressNormalizationLedgerAppendOnlyScanTests` · `BR008_*` (1 phép quét thật + 2 theory đối chứng bộ dò: 7 ca phải bắt, 4 ca không báo nhầm) | Unit (quét mã nguồn) | `W19p-NC-2` |
| #18 — bảng F4 | dòng BR-08 trỏ test quét (bỏ "phủ một phần"); dòng BR-13 thêm `D471_D475_BR013_…`, `D482_BR013_*` (đã đối chiếu tên với thân test ở `AddressReviewTests.cs:131`, `AddressNormalizationV1SurfaceTests.cs:59,75`) | — | — |

Phát hiện khi chạy toàn bộ: `RangBuocDbChuaAnhXaTests.MOI_rang_buoc_trong_schema_phai_DUOC_ANH_XA_hoac_CO_LY_DO` (Unit) **đỏ** khi `schema.sql` có 2 CHECK mới nhưng chưa khai ở `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` ⇒ thêm 2 dòng `<TÊN>|<LÝ DO>` (lý do: lỗi lập trình của bên gọi, guard `TuDauVao` chặn trước, CHECK là lưới cuối — không phải ca client cần mã); không nới test.

**Ghi chú về công cụ `negative-control.ps1` (khớp quy trình):** script từ chối tệp đích còn thay đổi chưa commit (exit 3). Mã của `be` (`AddressNormalizationLedgerEntry.cs`, `AddressDbContextModelCreatingExtensions.cs`) và `schema.sql` chưa được commit trong phiên này (QA không commit), nên `W19p-NC-1/3/4` chạy **thủ công cùng quy trình**: sao lưu byte gốc → áp đột biến đúng một chỗ → chạy lệnh test (đỏ, mở log xác nhận đỏ vì assert, không vì biên dịch) → khôi phục từ bản sao lưu (+ `touch` để MSBuild biên dịch lại) → chạy lại (xanh) → so `sha256`/`cmp` với bản gốc và `git diff --stat -- modules src` trước/sau y hệt. `W19p-NC-2` chạy đúng bằng script (tệp đích đã commit). Log: `artifacts/negative-control/w19p-nc{1,3,4}-{do,xanh}.log`, `20261215-190609-{do,xanh}.log`.
Lần chạy thủ công đầu của `W19p-NC-1` cho xanh-giả-đỏ ở bước khôi phục (`cp -p` giữ mtime cũ ⇒ MSBuild không biên dịch lại, exit 1 ở lượt "xanh"); đã sửa quy trình khôi phục và chạy lại từ đầu — số liệu ở bảng là lượt chạy lại.

### Số đo W19-p

| Bộ | Trước | Sau | Exit |
|---|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 8 warning (baseline N259) | 8 warning, 0 error | 0 |
| `dotnet test test/eCommerce.Tests` | 5154 (nguồn: handover n259 dòng 7, ORCH đo đầu phiên) | **5174** (+20: 8 ca domain `BR002_*` + 12 ca `BR008_*`) | 0 (0 fail) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~PostgreSqlAddressNormalizationSchemaTests` | 42 (48 − 6 InlineData mới) | 48 | 0 |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Address` (Testcontainers `postgres:17-alpine` riêng của fixture + host in-process; KHÔNG áp migration lên DB dev `ecommerce`) | không đo trước (N219 đo bộ 5 lớp = 170, filter hẹp hơn); số tăng chắc chắn +6 ca `TC17_CHECK_so_cai_chan_gia_tri_sai` | **182** (0 fail, 5 phút 48 giây) | 0 |

## W19-v — chuẩn hoá chữ số ảnh `#7`/`#10`/`#19` (`D-485`, `D-486`; phiên N218) — DỪNG theo `D-486` ③ (đo ngoài dự đoán)

> **Trạng thái cuối cùng của W19-v: ĐÃ XONG** (`D-487`, `D-488`; review PASS ở [`docs/reviews/W19-v-review.md`](../reviews/W19-v-review.md)). Chữ "DỪNG" ở đầu mục chỉ là diễn biến giữa chừng của phiên N218 (đo ngoài dự đoán rồi được `D-487`/`D-488` giải quyết); bằng chứng cũ bên dưới giữ nguyên, không xoá.

Trạng thái: **DỪNG, chưa đạt tiêu chí xanh**. Đã thử sửa test-only đúng `D-486` ①(1)(2), đo (e1) ở chuỗi hẹp, thấy kết quả **ngoài dự đoán** ⇒ theo `D-486` ③ đã lùi toàn bộ tệp host về `56c5e80` (spec, fixtures, `07-order-detail.png`, sha256 `5fec1c59…a174` như cũ) và báo. Bản đã thử lưu ở `artifacts/agents/n218/qa/spec-da-thu.patch` + `07-order-detail.da-sinh-lai-76823569.png`. Không có dòng bằng chứng xanh nào cho `W19-v`; không có đột biến nào chạm mã sản phẩm.

### Đã làm (đo trong container `u52-sinh-anh`, `/work` cập nhật tới `56c5e80` + `pnpm build` exit 0, E2E exit 0)

| Bước | Lệnh / nguồn | Kết quả |
|---|---|---|
| Đo DOM | `artifacts/agents/n218/qa/dom.log` | `#7`: `main h1` = 1, `.ui-page-header__description` = 1 (cùng breadcrumb `.ui-breadcrumb__current` mang số đơn, rộng bị cắt 216 px); `#10`: `main h1` = 1; `#19`: `main form b` = 1 |
| Sinh lại hẹp `07` | `--update-snapshots=all -g "#7 order/manage"` (`update-07.log`) | 1 passed; sha256 `5fec1c59…` → `76823569…737a`; `git status` ảnh đúng 1 ` M` (sau đó **đã lùi**) |
| Đo thô cả `01-tinh`+`02-dong`+`04-i18n` ngưỡng 0 (bản sao config **chỉ trong `/work`**) | `sweep-raw-nguong0.log`, `do-tho-27-anh.log`, `sweep-bands.log` | 22/31 ca lệch ở ngưỡng 0 (xem dưới) |
| (e1) chuỗi hẹp `20261111111111111`+`11111111`, ngưỡng 0, DB reset | `e1-hep.log`, `chay-e1.sh` | `#7` 556 px: breadcrumb `x555–574,y84–103` 400 px; h1/mô tả `x745–748` 156 px (**không** 0 px). `#10` **bị skip** (không dựng được phiếu trên DB reset không E2E) — chưa đo |
| Đo ngẫu nhiên ×2 (cùng cấu hình, `nhan` 8 chữ số) | `rnd1.log`, `rnd2.log` | `#7` 234 px và 39 px; rộng mask h1 = 467 / 472 (baseline mới 473) |

### Nguyên nhân phát hiện (đo bằng `zz-w*.spec.ts` chỉ trong `/work`, `w.log`, `w2.log`, `w3.log`)

1. **`tabular-nums` không làm chữ số đều bề rộng ở h1 trong container**: bề rộng mỗi chữ số của h1 (font Inter, cỡ h1) = 12.8 px ở mọi chữ số **trừ `5` = 11.8 px và `7` = 13.8 px** (`w3.log`; tắt kerning không đổi) ⇒ bề rộng số đơn đổi `±(số chữ 7 − số chữ 5)` px theo lượt: mẫu 421.41 / 422.41 / 423.41 px (`w2.log`), mask h1 467–473 px ở `rnd1/rnd2/e1-hep`. Mỗi px lệch ≈ 39 px ảnh. Chuỗi cực trị `D-486` (toàn `1` và toàn `0`) **không** chứa `5`/`7` nên không lộ nguyên nhân này nhưng vẫn lệch so với baseline có chữ `5`/`7` ngẫu nhiên.
2. **Breadcrumb** `.ui-breadcrumb__current` mang số đơn/số phiếu: không nằm trong phạm vi `style` của `D-486` ①(1)(b); chuỗi hẹp (toàn `1`) rộng 196 px so với 216 px bị cắt ⇒ 400 px lệch. Chữ số ngẫu nhiên ra 216 px (bị cắt) nên không lộ ở lượt thường.
3. **Baseline `#10`/`#19` cũ phải sinh lại** (bbox mask đổi do `tabular-nums`/hậu tố chữ số): đo thô `#10` 1 140 px (`x620–649,y112–153`), `#19` 1 005 px (`x1221–1403,y207–221`) — cả hai gần ngưỡng 1 296.

### Rà ảnh sinh trước N195 (đo thô ngưỡng 0, hôm nay; **chưa** phân loại tĩnh/theo ngày vì dừng sớm)

Lệch nhỏ (<324 px): `#3` 187, `#22`/`#25`/`#26` 14–36 (mũi tên/breadcrumb `x277–288,y91–97`), `#11` 16, `#15` 100, `en · E2` 187. Lệch ≥ 324 px ngoài `#7`/`#10`/`#19` (**5 ứng viên > 3** ⇒ dừng theo `D-486` ①(2)): `#9` 316/711, `#12` 595/857, `#18` 402/801, `#17` 723/1 975, `#23` 578/1 518 (px báo cáo / px thô). Ảnh danh sách `#5`/`#6`/`#8`/`#13`/`#16`/`#21`/`#24` 54 k–356 k px do trạng thái dữ liệu (không tin).

### Câu hỏi mở cho DEC

Chuẩn hoá số đơn bằng `tabular-nums` **không đủ** (chữ `5`/`7`). Phương án đã nhận diện, chưa chọn: (a) hậu tố `nhan` chỉ gồm chữ số `{0,1,2,3,4,6,8,9}` **và** runId cố định chữ số `5`/`7` — runId là ngày giờ nên không điều khiển được; (b) `D-486` ② phương án (B) (ghim văn bản số đơn trước khi chụp) — `D-486` đã dành làm dự phòng; (c) `font-feature-settings`/`font-family` đơn cách cho h1 (`D-486` loại (C)); (d) mask thêm vùng (`D-485` cấm). Cần DEC chọn.

### D-487 — làm tiếp (N218, sau câu trả lời của DEC)

Mã test-only đã sửa (host): `support/manhinh.ts` thêm `ghimSo`/`ghimChuSo` (ghim `d` ⇒ `0` mọi text node + `toHaveCount(0)` chuỗi gốc + `toHaveCount(n)` chuỗi đã ghim + dòng "tạo lúc"); `02-dong.spec.ts` `#7` (`soCho: 2`, dòng "tạo lúc") và `#10` (`soCho: 3`) gọi `ghimChuSo` sau expect nội dung, trước `chup`, `maskChuoi` nhận chuỗi đã ghim; `fixtures.ts` `nhan` 8 chữ số; `01-tinh.spec.ts` `#19` `tnum` cho `main form b` + `toHaveCount(1)`. Không có `style` `tnum` ở `#7`/`#10`, không mask thêm, không nới `0.001`.

Seed theo đường CI (`D-487` ①(6)): reset `ecommerce_u52` + Redis db11, `pnpm --filter @ecommerce/admin-web e2e` exit 0 (19+1+1 passed, `d487/e2e-seed.log`); `InvStockDocuments` = 2 (phiếu dựng được ⇒ `#10` không skip).

| Ảnh | Lệnh (container, config thật, `--retries=0`) | Kết quả | sha256 trước → sau |
|---|---|---|---|
| `07-order-detail.png` | `--update-snapshots=all -g "#7 order/manage"` | 1 passed (`toHaveCount` 2 + dòng ngày đúng lần đầu) | `5fec1c59…a174` → `07c2d316…b92e` |
| `10-inventory-bill-detail.png` | `--update-snapshots=all -g "#10 inventory/bill/\[id\]"` | 1 passed (`toHaveCount` 3) | `24498984…20eb6` → `16086cb8…12c3` |
| `19-report-revenue.png` | `--update-snapshots=all -g "#19 report/revenue"` | 1 passed | `3d2a2d4f…4320` → `ef8324bb…94fc` |

(Log: `artifacts/agents/n218/qa/d487/update-*.log`; sha256 đầy đủ ở các log đó.)

#### D-487 ①(4) — bằng chứng đo (container `u52-sinh-anh`, PNG đã sinh lại; DB thử khôi phục từ bản mẫu `ecommerce_u52_snap` = `ecommerce_u52` sau E2E seed; vá **chỉ trong `/work`** bằng `artifacts/agents/n218/qa/va-work.js`; log `artifacts/agents/n218/qa/d487/`)

| Phép đo | Lệnh | Kết quả |
|---|---|---|
| (a) bộ X: runId `20265555555555555`, nhan `55555555`, ngày DB `2026-12-01 01:11 +07` | `chay-x.sh X … nguong0 co '#7…\|#10…'` (config bản sao **ngưỡng 0**) | `#7` ✓ `#10` ✓ 2 passed, không có ảnh actual/diff ⇒ **0 px** toàn ảnh (gồm dải y80–160); `SELECT` xác nhận `OrdOrders`/`InvStockDocuments` = `2026-11-30 18:11+00` |
| (a) bộ Y: runId `20267777777777777`, nhan `77777777`, ngày `2027-07-27 17:57 +07` | như trên | `#7` ✓ `#10` ✓ 2 passed ⇒ **0 px**; `SELECT` = `2027-07-27 10:57+00` |
| (b) đối chứng âm: bỏ lời gọi `ghimChuSo` của `#7` (chỉ `/work`), bộ Y, ngưỡng 0 | `chay-x.sh Yneg … khong` | `#7` **failed 1 014 px** (`y112–131,x707–732` 520 px + `y136–154,x707–732` 494 px = mép h1/dòng mô tả, trong dải y80–160). `#10` skipped ở lượt này: worker khởi động lại sau ca đỏ, `beforeAll` dựng lại fixture cùng `runId`/`nhan` ⇒ trùng khoá (phép đo đối chứng âm chỉ cần `#7`; lượt xanh không skip) |
| (b) khôi phục (lời gọi ghim trở lại), bộ Y, ngưỡng 0 | `chay-x.sh Ykhoiphuc … co` | `#7` ✓ `#10` ✓ ⇒ **0 px** |
| (c) `#19`, watermark tổng hợp (`RptWatermarks` nguồn 0,1) ghim `2027-05-05` | `chay19.sh d19-0505 2027-05-05 nguong0` | ✓ passed ⇒ **0 px** (gồm `x1221–1403,y207–221`); `SELECT` sau lượt = `2027-05-05` |
| (c) `#19` ghim `2027-07-27` | `chay19.sh d19-0727 2027-07-27 nguong0` | ✓ passed ⇒ **0 px**; `SELECT` sau lượt = `2027-07-27` ⇒ giữ `tnum` cho `#19` (điều kiện (4c) xanh, không đổi sang ghim) |

Ghi chú: "passed ở ngưỡng 0" kéo theo "passed ở config thật" (ngưỡng 0 chặt hơn `0.001`); phép đo ngưỡng 0 dùng bản sao `probe7.config.ts` chỉ trong `/work`, không về host.

| (e2) `#7`/`#10` config thật, chữ số ngẫu nhiên, ngày DB `2026-12-01 01:11` (`e2a`) và `2026-12-28 09:30` (`e2b`) | `chay-x.sh e2a/e2b - - <ngày> that co …` | cả hai: `#7` ✓ `#10` ✓ 2 passed |
| (e2) `#19` config thật, watermark `2026-12-28` (`e2d19`) | `chay19.sh e2d19 2026-12-28 that` | ✓ passed; `SELECT` = `2026-12-28` |
| (e2) `#19` watermark `2026-12-01` (`e2c19`) | `chay19.sh e2c19 2026-12-01 that` | ✓ passed nhưng **KHÔNG KẾT LUẬN**: `SELECT` sau lượt = `2026-12-12` (lượt tổng hợp `RunOnStart` của Host ghi đè mốc < hôm nay, như `D-449` ②); thay thế bằng `2027-05-05`/`2027-07-27`/`2026-12-28` ở trên |
| (e3) ngày thật hôm nay, `--repeat-each=5` `#7`+`#10`+`#19`, config thật | `chay-x.sh e3 - - - that co '#7…\|#10…\|#19…' 5` | **15/15 passed**, 0 skip (`e3.log`) |

#### D-487 ①(5) — phân loại 5 ứng viên bằng ảnh diff sẵn có (`artifacts/agents/n218/qa/sweep-out/`, `sweep-bands.log`, cắt phóng đại `qa/crops/`; KHÔNG chạy thêm lượt)

| Ca | Vùng chênh (thô, ngưỡng 0) | Phân loại | Xử lý |
|---|---|---|---|
| `#9` | `y572–585,x1291–1393` (511) + `y169–177,x802–836` (200): mũi tên `⇒` ("giá ⇒ tổng hiện", "Lưu ⇒ phiếu") dịch/khác nét | **font fallback** (đổi N195) | ghi nợ, không sinh lại |
| `#18` | `y157–170,x830–926` (801): mũi tên `⇒` ("… ⇒ mặc định All") | **font fallback** (đổi N195) | ghi nợ, không sinh lại |
| `#17` | `y136–148,x652–887` (1 811): "Dư nợ **15.000** vs **120.000**" | **trạng thái dữ liệu** (công nợ khách fixture tích luỹ) | ghi nợ, không sinh lại |
| `#12` | `y78–95,x1225–1249` (450): bề rộng mask `main span "Quầy:"` (chuỗi trộn tên kho mang runId/nhan **và** "Ca <số>"/"mở <tiền>"/"N hoá đơn" là dữ liệu) + `y829–836,x1191–1250` (407): đoạn GUID ngẫu nhiên không bị mask | **không phân loại được** thuần lớp ngày/runId (trộn dữ liệu) | **DỪNG ca này, báo DEC** (không áp ghim, không sinh lại) |
| `#23` | `y519–540,x743–875` (1 482): huy hiệu "Trạng thái: Nháp" dịch ngang theo bề rộng mask bên trái (`maskChuoi([km.code, km.name])`); ca này **đã** có ghim `width:450px` cho span mã—tên (`D-416` lớp B, N195) | **không phân loại được**: mép mask theo `km.name` (`KM QA <runId>`) chưa chắc cùng lớp `D-485` khi đã có ghim bề rộng | **DỪNG ca này, báo DEC** |

Tổng PNG đổi trong `W19-v` = 3 (`07`, `10`, `19`) ≤ 5. `#12`/`#23` chưa vào tập: DEC quyết (áp ghim chữ số + sinh lại, hay ghi nợ).

#### D-487 ①(4)(d) — e4 cả project `visual` (đường CI: reset DB thử → E2E exit 0 [19+1+1 passed] → visual, `CI=true`, không `--update`, PNG đã sinh lại)

`e4-visual.log`: **93 passed (6,7 phút)**, 0 failed, 0 skipped, 0 flaky; `#7`/`#10`/`#19` đều passed. (Số ca của project hiện là 93, không phải 92 như `D-486` ghi — chênh +1 do ca thêm ở nhánh; không có ca đỏ/skip.) Lượt e4 đầu tiên (trên bản mẫu DB đã cộng thêm fixture của các lượt sinh lại) đỏ 7 ảnh **danh sách** `#5`/`#6`/`#8`/`#13`/`#16`/`#21`/`#24` (54 k–356 k px — trạng thái dữ liệu, cùng số px với lượt đo thô); đó là DB lệch đường CI, **không** tính; lượt trên chuẩn CI ở trên xanh 93/93.

Tệp đổi (test-only): `support/manhinh.ts`, `support/fixtures.ts`, `specs/02-dong.spec.ts`, `specs/01-tinh.spec.ts`; PNG sinh lại: `07-order-detail.png` `07c2d316…b92e`, `10-inventory-bill-detail.png` `16086cb8…12c3`, `19-report-revenue.png` `ef8324bb…94fc` (sha256 đầy đủ ở `d487/update-*.log`). `git status` ảnh = đúng 3 ` M`. Dọn: DB mẫu `ecommerce_u52_snap` đã xoá; `/work` về bản host.

### D-488 — `#12` + `#23` (N218, sau D-488)

Mã test-only: `support/manhinh.ts` `ghimChuSo` thêm tham số `dongSo` (text node chứa `chua` ⇒ `\d` ⇒ `0`, `mau` đúng 1 chỗ); `02-dong.spec.ts` `#12`: ghim mã/tên kho (`soCho` 1 + 1, đo N218) + dòng `Ca POS-CA-<yyyymmdd>-<seq>` (cũng mang ngày), `maskChuoi` nhận chuỗi ghim, giữ mask `main span "Quầy:"` + `main select`; `#23`: ghim mã KM (`soCho` 2) + tên KM (`soCho` 1), giữ mask + `width:450px` D-416. `typecheck` exit 0.

Seed theo đường CI (reset → E2E exit 0, 19+1+1 passed; bản mẫu `ecommerce_u52_snap` = DB sau E2E, chưa lượt sinh lại nào). Sinh lại hẹp (`--update-snapshots=all -g`, config thật, 1 passed mỗi ảnh; `git status` ảnh thêm đúng 2 ` M`):

| Ảnh | sha256 trước → sau |
|---|---|
| `12-pos-bill.png` | `c01ed45e…b2b3` → `0d137282dbc35661ee4da7b6eede540e2bf80327df1e5334584754d5df2385d7` |
| `23-promotion-detail.png` | `b6968949…d18a` → `00c78904dc085e1007fbd004b00cdac24bf548fd4e5593e16cba85e7718295ca` |

#### D-488 ①(2) — bằng chứng đo `#12`/`#23` (bản mẫu DB = E2E seed; vá chỉ `/work`; log `artifacts/agents/n218/qa/d488/`)

| Phép đo | Kết quả |
|---|---|
| `#12`+`#23` config thật, bộ X (runId `20265555555555555`/nhan `55555555`) — `Xreal` | 2 passed |
| `#12`+`#23` config thật, bộ Y (`20267777777777777`/`77777777`) — `Yreal` | 2 passed |
| `#12` ngưỡng 0 bộ X / Y (`X`, `Y`) | failed 374 / 379 px thô, **toàn bộ** ở hộp GUID `y829–836,x1191–1250`; **0 px** ở dải mép mask (`y78–95`) ⇒ đạt điều kiện "trừ GUID" |
| `#12` đối chứng âm: bỏ lời gọi ghim, bộ Y, ngưỡng 0 (`neg12`) | **failed 1 506 px thô**, trong đó `y78–95,x1253–1314` = **1 116 px** ở dải mép mask (+ GUID 390) |
| `#12` khôi phục lời gọi ghim, bộ Y (`rest12`) | chỉ còn GUID `y829–836` 393 px; **0 px** ở dải mép mask |
| `#23` ngưỡng 0 bộ X / Y (`X23`, `Y23`) | passed (0 px) |
| `#23` đối chứng âm: bỏ lời gọi ghim, bộ Y, ngưỡng 0 (`neg23`) | **VẪN PASSED (0 px)** ⇒ không đạt điều kiện D-488 ①(2) (đối chứng âm không đỏ) |

**`#23` tự lùi theo D-488 ①(3)** (không gọi lại DEC, không thử bộ giá trị khác): khối ghim `#23` trong `02-dong.spec.ts` gỡ về nội dung `eb7f51b`; `23-promotion-detail.png` về `eb7f51b` (sha256 `b6968949…d18a`). Ghi nợ (xem dưới). `12-pos-bill.png` giữ bản sinh lại. Tổng PNG đổi trong `W19-v` = 4 (`07`, `10`, `19`, `12`).

### Nợ ghi sổ (chủ `qa`, làm sau `W19-5`, phải xong trước merge `main`) — D-488 ①(4)

1. **`#12`: hộp GUID ngẫu nhiên không mask** (`y829–836,x1191–1250`, ~370–390 px thô/lượt, đoạn `…: <8 hex>…` của id phiên/ca) — ngoài lớp ngày; ghim hex hay mask thêm cần quyết riêng (`D-485` cấm mask thêm trong `W19-v`). Hiện nằm trong ngưỡng 1 296 px.
2. **`#9`, `#18`**: mũi tên `⇒` đổi nét (font fallback N195) — thô 711 / 801 px; **`#17`**: "Dư nợ" khách fixture tích luỹ (dữ liệu) — thô 1 975 px. Không sinh lại trong `W19-v`.
3. **`#23` (lùi)**: đo thô 1 482 px (huy hiệu "Trạng thái" dịch theo mask `km.name`, `y519–540,x743–875`) chưa giải thích được bằng ghim chữ số: đối chứng âm (bỏ ghim, bộ Y) **không đỏ** ⇒ nguồn lệch khác lớp `runId`/`nhan` (ứng viên: độ rộng mask theo chuỗi không phải chữ số/dữ liệu; cần đo riêng). Đang passed ở ngưỡng thật.
4. **e2 `#19`**: kết luận được ở `2026-12-28`, `2027-05-05`, `2027-07-27`; `2026-12-01` = "không kết luận (RunOnStart ghi đè mốc về 2026-12-12)" — không thử thêm ngày. Vẫn cần G6 ngày thật thứ hai ở `W19-5` (`D-486` ①(4)).

#### D-488 ①(2) — e4 (đường CI: reset DB thử → E2E exit 0 [19+1+1 passed] → cả project `visual`, `CI=true`, không `--update`; `d488/e4-visual.log`)

**93 passed (6,9 phút)**, 0 failed, 0 skipped, 0 flaky; `#7`, `#10`, `#12`, `#19`, `#23` đều passed (không skip). `git status` ảnh (so với `d076acd`) = đúng 1 ` M` `12-pos-bill.png` (`0d137282…85d7`). `check-agent-artifact.ps1 -Kind testplan -Path docs/tests/ADDR-003-testplan.md -Srs docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` ⇒ **exit 1** — lỗi **có sẵn từ trước** (cùng kết quả khi chạy trên bản testplan ở `HEAD`, trước mọi sửa của N218): "BR chưa có test: BR-05, BR-03, BR-02, BR-08, BR-15" (testplan không có dòng ánh xạ BR-02/03/05/08/15; bằng chứng test có sẵn trong mã cho BR-02 `AddressNormalizerTests` TC-02, BR-05 `TC48_BR005_*`, BR-08 TC-36; chưa thấy cho BR-03/BR-15) — ngoài phạm vi `W19-v`, cần chủ testplan ADDR-003 bổ sung ánh xạ.

## F4 — Bảng phủ BR (W19-4, N219)

Mỗi dòng dưới đây dùng tên test **thật**, đã grep tồn tại trong repo và đã **chạy xanh** (số đo ở mục "Phép đo"). "Unit" = `test/eCommerce.Tests`, "Integ" = `test/eCommerce.IntegrationTests` (ABP thật + PostgreSQL 17 + Redis, không stub "allow all").

| BR | TC | Tệp test · tên test thật | Tầng | Trạng thái |
|---|---|---|---|---|
| BR-01 | TC-25 | `AddressNormalizerTests.cs` · `TC25_BR001_chuan_hoa_lan_hai_bi_0102_va_cot_dia_ly_khong_doi`; `AddressNormalizationTests.cs` · `TC25_BR001_nguon_3_cap_da_chuan_hoa_thi_tao_ban_moi_ban_cu_nguyen_ven` | Unit + Integ | xanh |
| BR-02 | TC-02, TC-38 (vế `D-556`) | `AddressNormalizerTests.cs` · `TC02_BR002_moi_entity_mang_ma_DVHC_deu_co_SchemaVersion`, `TC02_BR002_moi_dong_so_cai_co_ma_deu_kem_phien_ban`; `PostgreSqlAddressNormalizationSchemaTests.cs` · `TC17_SchemaVersion_ngoai_1_2_bi_CHECK_chan`; **vế ledger `D-556`/`D-557` (W19-p, N260)**: Unit `AddressNormalizationEntityTests.cs` · `BR002_D556_TuDauVao_co_ma_thieu_phien_ban_thi_NEM_qua_GhiDauVaoSai` (4 ca), `BR002_D557_GhiDauVaoSai_ma_rac_va_thieu_phien_ban_thi_KHONG_NEM_va_cot_From_null`, `BR002_D557_GhiDauVaoSai_khong_co_ma_nao_va_thieu_phien_ban_la_hop_le`, `BR002_D556_TuDauVao_co_ma_thieu_phien_ban_thi_NEM_qua_GhiChuanHoa_va_GhiCanXacNhan`, `BR002_D556_TuDauVao_khong_co_ma_nao_thi_thieu_phien_ban_van_ghi_duoc_qua_GhiChuanHoa_va_GhiCanXacNhan`; Unit `AddressNormalizationSchemaGuardTests.cs` · `BR_ADDR_003_009_model_khai_dich_danh_ten_index_va_CHECK` (22 CHECK, thêm 2 tên); Integ `PostgreSqlAddressNormalizationSchemaTests.cs` · `TC17_CHECK_so_cai_chan_gia_tri_sai` (+6 ca `23514` đúng tên `…FromCodeHasSchemaVersion` ×4 / `…ToCodeHasSchemaVersion` ×2), `TC17_moi_bang_co_dung_tap_CHECK` (ledger = 9 tên) | Unit + Integ | xanh |
| BR-03 | TC-03, TC-04 | `AddressNormalizationResolverTests.cs` · `TC03_sap_nhap_tinh_ung_vien_lay_ma_tinh_noi_dat_tru_so_va_khong_tu_dong`, `TC04_hai_don_vi_trung_ten_ket_qua_chi_phu_thuoc_MA` (tên test không mang chữ `BR03` nhưng assert đúng luật: hai đơn vị trùng tên, kết quả chỉ phụ thuộc MÃ) | Unit | xanh |
| BR-04 | TC-09 | `AddressThreeLevelGuardTests.cs` · `TC09_BR004_ToThreeLevel_khong_co_duong_suy_huyen`, `TC09_BR004_phep_quet_doc_dung_luong_va_luong_van_NEM_0305_khi_khong_dung_mot_bo`; Integ `AddressRenormalizeTests.cs` · `D478_BR004_*` (NC-2) | Unit + Integ | xanh |
| BR-05 | TC-11 | `PostgreSqlAddressNormalizationSchemaTests.cs` · `TC11_dong_anh_xa_LegalBasis_rong_bi_DB_tu_choi`, `TC11_lo_nap_LegalBasis_rong_bi_DB_tu_choi`; `AddressUnitMappingImportTests.cs` · `TC32_BR005_file_sai_bi_0306_va_ghi_lo_tu_choi_0_dong`; Unit `AddressNormalizationGuardTests.cs` · `TC48_BR005_D465_anh_xa_va_can_cu_phai_di_cung_nhau` | Integ + Unit | xanh |
| BR-06 | TC-05, TC-06 | `AddressNormalizationResolverTests.cs` · `TC05_hai_dong_Partial_thi_PartialMapping_va_khong_tu_chon`, `TC06_khong_co_anh_xa_thi_NoMapping_khong_doan` | Unit | xanh |
| BR-07 | TC-08 | `AddressNormalizationTests.cs` · `TC08_BR007_gui_lai_mot_dong_nguon_tho_va_nguon_co_ma_deu_vao_hang_doi_NghiNgo_khong_mo_lai`, `TC08_BR007_job_lo_A4_chi_chon_dia_chi_tho_chua_co_review_va_mac_dinh_tat` (NC-4, NC-5, NC-14) | Integ | xanh |
| BR-08 | TC-10 | `AddressNormalizationGuardTests.cs` · `TC10_TC32_entity_khong_co_setter_cong_khai_va_chi_UnitMapping_co_mot_method_doi` (ledger: 0 setter công khai, 0 method công khai); **test quét mã nguồn (W19-p, N260, `ADDR-003-review.md` P2 #2)** `AddressNormalizationLedgerAppendOnlyScanTests.cs` · `BR008_so_cai_chuan_hoa_dia_chi_khong_co_UpdateAsync_DeleteAsync_HardDeleteAsync_trong_modules_va_src` (0 lời gọi sửa/xoá trên repo/`DbSet` của `AddressNormalizationLedgerEntry` trong `modules/**` + `src/**`, kể cả qua biến tên khác) + 2 theory đối chứng bộ dò `BR008_bo_do_bat_duoc_sua_xoa_qua_ten_bien_khac_va_goi_thang` (7 ca) / `BR008_bo_do_khong_bao_dong_nham_khi_chi_Insert_Get_hoac_repo_khac` (4 ca) — NC `W19p-NC-2` | Unit (quét `.cs`) | xanh |
| BR-09 | TC-16, TC-17 | `AddressNormalizationSchemaGuardTests.cs` · `BR_ADDR_003_009_migration_tao_DUNG_NAM_unique_bang_SQL_tho_NULLS_NOT_DISTINCT`; `PostgreSqlAddressNormalizationSchemaTests.cs` · `TC16_so_cai_chan_trung_khoa_khi_TenantId_NULL_va_khi_co_tenant`, `TC17_unique_dung_bang_cot_bo_loc_va_NULLS_NOT_DISTINCT` | Unit + Integ | xanh |
| BR-10 | TC-12, TC-29 | `AddressUnitMappingImportTests.cs` · `TC12_BR010_nap_cung_file_lan_hai_tra_lo_cu_va_0_dong_them`; `AddressNormalizationTests.cs` · `TC29_BR010_hai_header_khac_nhau_tuan_tu_chi_mot_dong_so`; Unit `AddressNormalizerTests.cs` · `BR010_gui_lai_cung_dau_vao_tra_dong_cu_va_Strict_van_nem_0302` (NC-1) | Integ + Unit | xanh |
| BR-11 | TC-15, TC-07 | `AddressReviewTests.cs` (Integ) · `TC15_BR011_D474_quyet_lai_tuan_tu_thi_0103_va_khong_them_dong`; Unit `AddressNormalizerTests.cs` · `TC07_BR011_Strict_nem_0302_dung_ly_do_va_khong_ghi_gi` (NC-11) | Integ + Unit | xanh |
| BR-12 | TC-26 | `AddressNormalizationTests.cs` · `TC26_BR012_loi_sau_khi_ghi_so_cai_truoc_commit_thi_khong_con_gi` (rollback: 0 địa chỉ, 0 ledger, 0 outbox) | Integ | xanh |
| BR-13 | TC-22, TC-20 | Unit `AddressNormalizationV1SurfaceTests.cs` · `TC22_BR013_app_service_cua_Address_co_Authorize_cap_class_va_quyen_da_dinh_nghia` (chỉ kiểm class có `[Authorize]` + policy đã định nghĩa); **ép quyền từng method (`D-471`/`D-482`)**: Unit `AddressReviewTests.cs` · `D471_D475_BR013_moi_method_public_co_quyen_rieng_va_method_ghi_la_virtual`, `AddressNormalizationV1SurfaceTests.cs` · `D482_BR013_quyen_tung_action_bang_dung_quyen_method_app_service_cung_ten`, `D482_BR013_class_Authorize_khong_policy_va_khong_AllowAnonymous`; Integ `AddressNormalizationHttpTests.cs` · `TC20_NFR010_BR013_ma_tran_401_403_200_moi_route_v1_va_app` | Unit + Integ | xanh |
| BR-14 | TC-30, TC-14 | Unit `AddressNormalizationGuardTests.cs` · `TC30_khong_co_literal_ma_DVHC_trong_code_module`; `UnitMappingImportRulesTests.cs` · `TC14_BR014_khong_co_entity_hay_DbSet_Dataset_va_khong_co_trang_thai_Superseded`; Integ `AddressUnitMappingImportTests.cs` · `TC14_BR014_khoa_dong_bo_danh_muc_dang_bi_giu_thi_NEM_0_lo_0_dong` | Unit + Integ | xanh |
| BR-15 | TC-27 | **MỚI (W19-4)** `AddressModuleKienTrucTests.cs` · `TC27_BR015_csproj_Address_khong_tham_chieu_src_ngoai_allowlist_Domain_Shared`, `TC27_BR015_ma_Address_khong_co_token_MessagingErrorCodes`; (vế Messaging của TC-27 có từ trước: `RanhGioi__Address_chi_Application_dung_Messaging_Idempotency`) — NC `F4-NC-1`, `F4-NC-2` | Unit (quét `.csproj`/`.cs`) | xanh |
| BR-16 | TC-28 | Unit `AddressNormalizationEntityTests.cs` · `TC28_dich_dong_thi_cua_ghi_cuoi_nem_0006`; Integ `AddressUnitMappingImportTests.cs` · `BR016_dich_khong_dung_duoc_thi_0_dong_doi_va_dung_mot_lo_tu_choi` | Unit + Integ | xanh |
| BR-17 | TC-36 | `AddressNormalizationTests.cs` · `TC36_BR017_chuoi_tu_do_chi_o_bang_rieng_va_xoa_khong_lam_hong_doc_lai`; Unit `AddressNormalizationGuardTests.cs` · `TC36_AddressInputSnapshot_dung_6_thuoc_tinh_khong_chuoi_tu_do` | Integ + Unit | xanh |

Kết quả rà: **17/17 BR có ít nhất một test thật chạy xanh**. Chỉ `BR-15` (`TC-27`) thiếu phần quét `src/` và `MessagingErrorCodes` nên viết 2 test mới; `BR-03` đã có (`TC03`/`TC04`) chỉ thiếu mã BR trong tên (ghi ở dòng trên, không đổi tên test cũ để không phá lịch sử); `BR-02`/`BR-05`/`BR-08` đã có test thật như dòng trên. Các NC của test cũ (`NC-1`, `NC-2`, `NC-4`, `NC-5`, `NC-11`, `NC-14`) nằm ở bảng "Negative control"; các BR còn lại là test cũ của lát S1–S5 chưa có dòng NC riêng trong tệp này (không phải test mới của W19-4; không khẳng định thêm).

### Test mới của W19-4 và negative control

| Test mới | Luật | Đột biến (đỏ) | Bằng chứng |
|---|---|---|---|
| `TC27_BR015_csproj_Address_khong_tham_chieu_src_ngoai_allowlist_Domain_Shared` | `BR-15`/`TC-27`: 0 `ProjectReference` tới `src/` ngoài `src/eCommerce.Domain.Shared`; đối chứng: đúng 4 csproj và thấy tham chiếu allowlist ở `Address.Application` | thêm `ProjectReference` tới `src/eCommerce.Domain` vào `Address.EntityFrameworkCore.csproj` | `F4-NC-1`: log đỏ là `Assert.Equal() Failure` (`Expected src\\eCommerce.Domain.Shared…` / `Actual src\\eCommerce.Domain\\…`), **không** phải lỗi biên dịch |
| `TC27_BR015_ma_Address_khong_co_token_MessagingErrorCodes` | `BR-15`/`D-455`: 0 token `MessagingErrorCodes` trong `modules/Address/**/*.cs` | chèn token vào `AddressErrorCodes.cs` (dạng chú thích — phép quét theo token chữ, không phân biệt chú thích) | `F4-NC-2` (chạy lại sau khi đổi sang `Assert.True` kèm message, tránh cảnh báo xUnit2029): log đỏ là lỗi assert với message `Mã Address có token MessagingErrorCodes ở: AddressErrorCodes.cs`, không phải lỗi biên dịch |

Sau cả hai NC: `git diff -- modules` **rỗng** (mã sản phẩm nguyên trạng, script tự kiểm `git status`).

### Phép đo

| Bộ | Trước (baseline N218) | Sau | Exit |
|---|---|---|---|
| `dotnet test test/eCommerce.Tests` | 2904 | **2906** (+2 `TC27_BR015_*`) | 0 (0 fail) |
| `dotnet test test/eCommerce.IntegrationTests --filter` 5 lớp: `AddressNormalizationTests`, `AddressNormalizationHttpTests`, `PostgreSqlAddressNormalizationSchemaTests`, `PostgreSqlAddressSyncTests`, `AddressUnitMappingImportTests` | 170 | 170 (không thêm test tầng Integ: 17 BR đều đã có) | 0 (0 fail, 5 phút 40 giây) |

(`AddressNormalizationTests` là lớp `partial` gồm cả `AddressRenormalizeTests.cs` và `AddressReviewTests.cs`, nên một lượt chạy phủ cả hai tệp.) Số ca chỉ tăng. Probe HTTP thật và E2E: không thuộc phạm vi hàng này (đã có `TC20_*`/`D4xx_*` tầng Integ qua `WebApplicationFactory`).

## N261 — W19-p5 (`D-558`; nhánh `feat/gd3-wp19-va-p2`, run CI `49543420954` đỏ bước 10: 3 ca integration, 818/3/821)

Hai việc, **chỉ** tệp test (0 mã sản phẩm, 0 migration, `schema.sql` không đổi):

| Việc | Tệp | Thay đổi | Giữ nguyên |
|---|---|---|---|
| Hai helper tách `schema.sql` (`TachMigrationShp002`, `TachMigrationDiscrepancyChecks`) trả `sau` tới HẾT tệp ⇒ vỡ khi `W19-p` nối migration `20261215115820_Added_Addr003_…` vào cuối | `test/eCommerce.IntegrationTests/PostgreSqlShippingHubShp002SchemaTests.cs` | một hàm chung `CatSchemaSql(sql, maDau, maCuoi)`: `Truoc` = tới hết `COMMIT;` của migration `maDau`, `Sau` = tới hết `COMMIT;` của migration `maCuoi` (TC41: SHP-002 W21-2b + W21-2d0; 2d0: chỉ khối W21-2d0); thiếu mốc hoặc thiếu `COMMIT;` ⇒ `Assert.True` đỏ (fail-closed); `<summary>` bỏ vế "(+ migration về sau nếu có)" | `Assert.Equal(2, …)`, `Assert.Single`, `Assert.Equal(3, …)` ×2 và mọi `DoesNotMatch`/`Contains`; hai ca động dùng cùng `Sau` (xanh) |
| `TC07` đỏ ngẫu nhiên: `MaDuyNhat()` = `"EVT-"` + GUID "N" chứa ≥ 12 chữ số liền ⇒ masker (`LongDigitRun`/`VnPhone`) che một phần ⇒ `Assert.Contains(eventId, dong.Raw)` đỏ theo xác suất | `test/eCommerce.IntegrationTests/ShippingHubWebhookB1HostTests.cs` | helper `MaDuyNhatKhongChuSo()` (chữ số `0–9` ánh xạ sang `g–p`; vẫn duy nhất, 0 chữ số thập phân) **chỉ** dùng ở `TC07`; `MaDuyNhat()` giữ cho ca khác | mọi assert của `TC07` (6 giá trị nhạy cảm vắng ở `Raw` + log, `***`, `Contains(eventId)`, `Equal(Masker.Apply(raw), Raw)`, hash gốc, metadata); masker không sửa |

### Negative control N261 (D-558 ④)

`negative-control.ps1` chạy từ PowerShell (tệp đích `schema.sql` và `ShipmentWebhookPayloadMasker.cs` đã commit, sạch ⇒ không exit 3). Lệnh test KHÔNG có `--no-build` (đột biến `schema.sql` phải được sao chép lại sang `bin`). Log đỏ đã mở: đỏ vì **assert**, `error CS` = 0. Ba dòng NC-b/c/d đã được script ghi vào bảng "Negative control" phía trên (mã `N261-NC-b/c/d`).

| Mã | Đột biến | Kỳ vọng | Kết quả | Log (`artifacts/negative-control/`) |
|---|---|---|---|---|
| N261-NC-a (**thủ công**: kỳ vọng XANH nên script — vốn bắt buộc đỏ — không áp dụng) | cuối `schema.sql`, sau dòng lịch sử `…Addr003_LedgerCodeSchemaVersionChecks`: nối migration giả `COMMIT; START TRANSACTION; ALTER TABLE "ShpShipments" ADD COLUMN "X" int; INSERT INTO "__EFMigrationsHistory" … '20991231000000_Fake_Sau_W21'` | 2 ca tĩnh (`TC41_migration_SHP002_khong_ALTER…`, `W212d0_migration_chi_3…`) vẫn XANH — hết phụ thuộc migration nối sau | exit 0 (2/2 pass); khôi phục `sha256` y hệt, `git status` sạch | `n261-nca-xanh-voi-migration-gia.log` |
| N261-NC-b | chèn `ALTER TABLE "ShpShipments" ADD COLUMN "X" int;` vào khối W21-2b (`schema.sql:5402`) | TC41 tĩnh ĐỎ | đỏ exit 1: `TC41_migration_SHP002_khong_ALTER…` `Assert.DoesNotMatch() Failure: Match found` (1 fail/2) → khôi phục exit 0 (2/2) | `20261215-201512-do.log` / `-xanh.log` |
| N261-NC-c | chèn thêm `ALTER TABLE "ShpDiscrepancies" ADD CONSTRAINT "CK_ShpDiscrepancies_X" CHECK (true);` vào khối W21-2d0 (`schema.sql:5414`) | ca 2d0 tĩnh ĐỎ | đỏ exit 1: `W212d0_migration_chi_3…` `Assert.Equal() Failure` (1 fail/2) → khôi phục exit 0 (2/2) | `20261215-201648-do.log` / `-xanh.log` |
| N261-NC-d | `ShipmentWebhookPayloadMasker.Apply` (`:79`): `if (string.IsNullOrEmpty(rawBody))` → `if (rawBody is not null)` (trả nguyên đầu vào) | `TC07` ĐỎ | đỏ exit 1: `TC07_BR006_NFR004…` `Assert.DoesNotContain() Failure: Sub-string found` (5 s) → khôi phục exit 0 (1/1) | `20261215-201821-do.log` / `-xanh.log` |

Sau cùng: `git diff -- modules src` rỗng (exit 0); `git status` chỉ còn hai tệp test + tài liệu.

### Số đo N261

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx` (tăng dần) | 0 error, 0 warning (baseline 8 warning là của `--no-incremental`; ORCH đo lại bằng `--no-incremental`) |
| `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlShippingHubShp002SchemaTests\|FullyQualifiedName~ShippingHubWebhookB1HostTests"` | sau sửa: **96 pass / 0 fail / 96** (chạy 2 lần: trước NC và sau NC, bản dựng lại); số ca không đổi vì không thêm/bớt `[Fact]`/`[Theory]` nào (diff chỉ đổi thân helper và một dòng gán `eventId`; không đo riêng lượt "trước") |
| Cả bộ integration · `TC07` lặp ≥ 20 lần | **chưa chạy bởi QA** — theo `D-558` ④ là việc của ORCH (một mình, không song song) |

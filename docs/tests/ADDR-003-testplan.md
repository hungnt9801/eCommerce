# Testplan `ADDR-003` — 11/12/2026

- SRS: [`addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md`](../features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md)
- Nhánh: `feat/gd3-wp19-chuan-hoa-dia-chi`
- **Phạm vi hiện tại: lát S6** (job soát lại, job lô A4, 2 cấp → 3 cấp) **và S7** (mặt HTTP, `/api/v1`). Bảng phủ **đủ** mọi `BR-` của SRS chưa lập — thuộc hàng `W19-4`.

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

Ghi chú lát S7:

- `S7-NC-7` chạy bằng `TC20_*` thì **vẫn xanh**: app service giữ `[Authorize]` hẹp riêng nên nới quyền ở controller không đổi hành vi HTTP. Đột biến đỏ ở test unit `AddressNormalizationV1SurfaceTests` (dòng bằng chứng ở bảng trên).
- `S7-NC-9` lần đầu **vẫn xanh** (trang 2 chỉ thử với `pageSize=1`); đã thêm assert trang 2 với `pageSize=2` vào ca `D482_review_queue_*`, sau đó đỏ.

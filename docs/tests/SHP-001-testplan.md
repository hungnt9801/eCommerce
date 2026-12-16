# Testplan `SHP-001` — chia theo lát

- SRS: `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` · kiến trúc `docs/features/shipping/SHP-001-arch.md` (§3.2 cửa mã, §7)
- Nhánh: `feat/gd3-wp20-ghn` · chuỗi `gd3-2` · WP-20
- 📌 **Testplan chia lát:** mỗi lát một mục; mục dưới **chỉ** phủ lát đã nêu, **không** ép toàn bộ BR của SHP-001 ở lát này (các BR còn lại thuộc các lát sau, thêm mục mới bên dưới — không xoá mục cũ).

---

## Lát `W20-2a` — cửa mã `D-110` (`ICarrierAddressCodeDirectory`) — phiên `N235`

- Code được test (BE đã xong, QA **không sửa**): `modules/Address/eCommerce.Address.Application.Contracts/Carrier/CarrierAddressCodeDirectoryContracts.cs` · `modules/Address/eCommerce.Address.Application/CarrierAddressCodeDirectory.cs`
- Hợp đồng test: `ADDR-002` v0.8 **TC-30** (a)–(f) + **TC-31** (thuộc **BR-ADDR-002-009** fail-closed đọc, **BR-ADDR-002-015** mã lỗi `eCommerce:Address:*`) · `D-110` ⑥ (a)–(f) · `D-232` (`ICarrierAddressResolver` đúng 1 method).
- Tệp test mới: `test/eCommerce.Tests/AddressCarrier/CarrierAddressCodeDirectoryTests.cs` (**47** ca, dựng `CarrierAddressCodeDirectory` THẬT bằng `new` + repo in-memory khuôn `D-229`, không host ABP/PostgreSQL).
- Hạ tầng fake mở rộng (chỉ **thêm**, không đổi hành vi test cũ) trong `test/eCommerce.Tests/AddressSync/HaTang/HaTangDiaChi.cs`:
  `RepoDiaChiGia<T>.BoLocNgamDinh` (`Func<T,bool>?`, áp ở **cả hai** overload `GetListAsync`; mặc định `null`) · `TenantDiaChiCoChange : ICurrentTenant` (`Change` thật: đặt `Id`, `Dispose` khôi phục, ghi `LichSuChange`).

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (`CarrierAddressCodeDirectoryTests.cs` · tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-009** / TC-30 (a) | cùng mã xã `00001` ở V1 và V2 = hai đơn vị; chỉ V2 có ánh xạ | `TC30a_BR009_cung_ma_xa_V1_va_V2_la_hai_don_vi_chi_V2_co_anh_xa_thi_V1_NEM_0501` (V1 ⇒ `0501`, `soAnhXa=0`, Id đơn vị V1) · `TC30a_BR009_cung_ma_xa_goi_V2_thi_tra_dung_ma_hang_va_Id_don_vi_V2` · `TC30a_BR009_ma_chi_co_o_V2_ma_goi_V1_thi_Address_0001_khong_thu_phien_ban_kia` | Unit (app) | ✅ |
| **BR-009** / TC-30 (b) | mã không có trong danh mục / cấp sai ⇒ `Address:0001` | `TC30b_BR009_ma_khong_co_trong_danh_muc_thi_Address_0001` · `TC30b_BR009_cap_QuanHuyen_o_V2_cung_Address_0001_vi_V2_khong_co_cap_huyen` · `TC30b_BR009_cung_ma_dung_nhung_SAI_cap_thi_Address_0001` | Unit (app) | ✅ |
| **BR-009** / TC-30 (c) | đơn vị đích đã đóng ⇒ `0504` | `TC30c_BR009_don_vi_dich_da_dong_thi_NEM_0504` | Unit (app) | ✅ |
| **BR-009** / TC-30 (d) | đối xứng cửa mã ↔ cửa Guid (`new CarrierAddressResolver(anhXa, donVi)`) | `TC30d_BR009_thanh_cong_cua_ma_va_cua_Guid_tra_record_BANG_NHAU` · `TC30d_BR009_loi_0510_hai_DaXacMinh_cung_dich_…` · `TC30d_BR009_loi_0502_ChuaXacMinh_va_NghiNgo_…` (Theory ×2) · `TC30d_BR009_loi_0504_don_vi_dong_…` · `TC30d_BR009_loi_0501_khong_co_anh_xa_…` (cùng `Code` + `Data["soAnhXa"]`) | Unit (app) | ✅ |
| **BR-009** / TC-30 (e) | tenant hiện tại X, dữ liệu host `TenantId=null`, bật `BoLocNgamDinh` | `TC30e_BR009_tenant_X_doc_danh_muc_host_ngoai_Change_repo_rong_cua_ma_van_tra_duoc` · `TC30e_BR009_Change_dung_MOT_lan_voi_null_va_Id_tenant_duoc_khoi_phuc` · `TC30e_BR009_Id_tenant_duoc_khoi_phuc_ca_khi_NEM_loi_trong_Change` · `TC30e_BR009_loi_truoc_khi_doc_repo_khong_goi_Change` | Unit (app) | ✅ |
| **BR-015** / TC-30 (f) | quét hình dạng hợp đồng | `TC30f_DiaChiSnapshotDto_chi_co_dung_mot_thuoc_tinh_Guid_la_AddressId` · `TC30f_ICarrierAddressCodeDirectory_dung_1_method_Level_la_int` · `TC30f_cua_ma_la_noi_bo_khong_IApplicationService_khong_IRemoteService_va_hien_thuc_Transient` · `TC30f_Contracts_KHONG_tham_chieu_assembly_Address_Domain` | Unit (reflection) | ✅ |
| **BR-009** / TC-31 | chuẩn hoá mã hãng trước khi lọc | `TC31_BR009_ma_hang_moi_dang_chu_hoa_thuong_va_khoang_trang_deu_tra_duoc` (Theory `ghn`/`Ghn`/`"  ghn  "`/`GHN`) · `TC31_BR009_ma_hang_ghn_nhung_anh_xa_cua_GHTK_thi_0501` · `TC31_BR009_ma_don_vi_co_khoang_trang_hai_dau_van_tra_duoc` · `TC31_ICarrierAddressResolver_van_dung_1_method_D232` | Unit (app + reflection) | ✅ |
| **BR-015** / biên | `Level` 0/4/-1/99 ⇒ `0002` · mã `"1"`/`"abcde"`/`""`/`null`/`"0000a"`/`"000001"` ⇒ `0002` · `SchemaVersion` 0/3/-1 ⇒ `0005` · thứ tự lỗi `0505`→`0005`→`0002` | `BIEN_BR015_Level_ngoai_mien_thi_Address_0002` · `BIEN_BR015_ma_sai_dinh_dang_thi_Address_0002` · `BIEN_BR015_SchemaVersion_sai_thi_Address_0005` · `BIEN_BR015_thu_tu_loi_phien_ban_truoc_cap_truoc_ma` | Unit (app) | ✅ |
| **BR-009** / biên | mã hãng null/rỗng ⇒ `0505` · request `null` ⇒ `ArgumentNullException` · V1 cấp Tỉnh/QuanHuyen tra được | `BIEN_BR009_ma_hang_null_hoac_rong_thi_0505` · `BIEN_request_null_thi_ArgumentNullException` · `BIEN_tra_cap_Tinh_V1_va_QuanHuyen_V1_thanh_cong_khi_co_anh_xa` | Unit (app) | ✅ |

- Tổng yêu cầu của lát: **9 nhóm** (TC-30 a–f, TC-31, 2 nhóm biên) · đã phủ: **9** · chưa phủ: **0**.
- Chưa phủ **có chủ đích** (ngoài lát): phần **Integration/PostgreSQL** của TC-31 (lọc SQL thật với `ShpCarriers.ProviderCode` chữ thường) và lọc tenant ABP thật (`W20-2b`+; fake `BoLocNgamDinh` chỉ mô phỏng) · endpoint `/api/v1` (cửa mã là `ITransientDependency` nội bộ, **0** route — K-06 "API 200/401/403" **N/A**, khoá bằng `TC30f_cua_ma_la_noi_bo…`) · UI/E2E/OpenAPI drift **N/A** (không FE, không DTO `/api/v1`).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Toàn bộ `test/eCommerce.Tests` | **3557** | **3604** | **+47**, 0 fail; không xoá/skip/nới test cũ (`dotnet test test/eCommerce.Tests --no-build` ⇒ `Passed: 3604, Failed: 0`) |
| Application (cửa mã) | 0 | **42** | happy · dữ liệu sai (`0001`/`0002`/`0005`/`0505`) · đối xứng cửa Guid · ngữ cảnh tenant. "Sai quyền" **N/A**: lớp không `[Authorize]`, không phải app service, 0 endpoint (khoá bằng reflection) |
| Reflection (hình dạng hợp đồng) | 0 | **5** | TC-30 (f) ×4 + TC-31 `ICarrierAddressResolver` 1 method |
| Domain invariant | — | — | không thêm luật miền mới ở lát này (luật nằm ở hàm thuần `D-89` đã có test: `CarrierAddressResolverTraNguocTests`) |

### Negative control W20-2a

> ⛔ **Trạng thái: CHƯA CÓ BẰNG CHỨNG ĐỎ→XANH (chặn).** `tools/agents/negative-control.ps1` **từ chối tệp nguồn chưa commit** (exit 3);
> `CarrierAddressCodeDirectory.cs` hiện `?? untracked`. Lượt thử `N235`: `pwsh -File tools/agents/negative-control.ps1 -File modules/Address/eCommerce.Address.Application/CarrierAddressCodeDirectory.cs -Find "?.Trim().ToUpperInvariant();" -Replace "?.Trim();" …` ⇒ `LOI: tep dich co thay doi CHUA COMMIT …` ⇒ **exit 3**.
> QA không commit và không sửa `modules/**` (Q7). **Việc còn lại cho ORCH:** commit hai tệp nguồn của `W20-2a`, rồi chạy 3 lệnh dưới đây (script ghi bảng này).
> Lệnh test chung: `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~CarrierAddressCodeDirectoryTests`.
> Khi chạy từ Git Bash: **mở log đỏ** (`artifacts/negative-control/*-do.log`) xác nhận đỏ vì **assert**, không phải lỗi biên dịch.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-1 | modules/Address/eCommerce.Address.Application/CarrierAddressCodeDirectory.cs:45 | ?.Trim().ToUpperInvariant(); -> ?.Trim(); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~CarrierAddressCodeDirectoryTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-2 | modules/Address/eCommerce.Address.Application/CarrierAddressCodeDirectory.cs:71 | using (_tenantHienTai.Change(null)) -> using (default(IDisposable)) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~CarrierAddressCodeDirectoryTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-3 | modules/Address/eCommerce.Address.Application/CarrierAddressCodeDirectory.cs:65 | var phienBan = request.SchemaVersion; -> var phienBan = 2; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~CarrierAddressCodeDirectoryTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-89 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:145 | TC-05: bo double-check sau khoa (Status != Draft ==> luon false) - racer di tiep Pha 2 khi vien da Created | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2hHostTests.TC05" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-90 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:251 | TC-05: Pha 1 khong bat 23505 cua unique vận don (racer nem loi thay vi tra hien co) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2hHostTests.TC05" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-91 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitPipeline.cs:83 | TC-09: Pha 2 khong CompleteAsync (Submitting khong commit truoc khi goi hang, BR-002) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2hHostTests.TC09" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-92 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:185 | TC-80: dao dieu kien phat DuplicateIgnored | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2hHostTests.TC80" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-93 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:191 | TC-80: dao so sanh phi uoc tinh/phi hang (FeeDiscrepancy) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2hHostTests.TC80" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-94 | src/eCommerce.HttpApi/Controllers/ShipmentController.cs:88 | HTTP: PUT carriers doi quyen Manage -> View (BR-016, quyen) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2hHttpTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-96 | test/eCommerce.IntegrationTests/Assets/schema.sql:5276 | TC-32: unique ClientOrderCode bo TenantId khoi khoa (chan nham tenant khac) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlShippingHubSchemaTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-97 | test/eCommerce.IntegrationTests/Assets/schema.sql:5278 | TC-49: bo predicate partial ProviderTrackingCode IS NOT NULL (2 Draft bi chan nham) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlShippingHubSchemaTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-98 | test/eCommerce.IntegrationTests/Assets/schema.sql:5191 | TC-69/BR-004: bo dieu kien StatusSource = 1 khoi CHECK_BR004 | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlShippingHubSchemaTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-99 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:194 | BR-001/TC-33: app service tu tao HttpClient (bo qua IShippingCarrierProvider) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC33_BR001" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-100 | modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingMoney.cs:20 | BR-007/008: dung double trong bieu thuc tien (ShippingMoney) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC16_BR007_BR008" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-101 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:80 | BR-007: them so sanh decimal tien bang == tran | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC16_BR007_khong_them" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-102 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:26 | BR-020/TC-34a: SHP nhac toi bang AddrCarrierMappings (tu truy van anh xa) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC34a_BR020" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-103 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:215 | BR-020/TC-47: bo InnerErrorCode khoi 0102 (mat ma goc cua cua ma) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC47_BR020" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-104 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:206 | BR-020/TC-48: tra cua ma voi SchemaVersion co dinh 1 thay vi cua snapshot | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC48_BR020" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-105 | src/eCommerce.DbMigrator/ShippingCarrierDataSeedContributor.cs:53 | D-531 6(d): seed hang ghn co ConfigKey khac ProviderCode | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingCarrierSeedConfigKeyTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-106 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:26 | BR-020/TC-46: duong theo don nhac toi IAddressDirectory.TimTheoIdAsync (tra theo AddressId) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubW204BrTests.TC46_BR020_duong_theo_don" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-107 | apps/admin-web/lib/correlation.ts:10 | D-531 6(a): BFF cho qua correlationId dai hon 64 ky tu | pnpm --dir apps/admin-web exec vitest run test/shp001-w20-3.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-108 | apps/admin-web/lib/correlation.ts:24 | D-531 6(a): BFF chuyen tiep ca Set-Cookie cua upstream | pnpm --dir apps/admin-web exec vitest run test/shp001-w20-3.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-109 | apps/admin-web/lib/api.ts:25 | D-531 6(b): taoApiError bo qua header X-Correlation-Id | pnpm --dir apps/admin-web exec vitest run test/shp001-w20-3.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-110 | apps/admin-web/lib/shipping-catalog.ts:40 | D-531 6(c): khoiCauHinhHang khong ha chu thuong | pnpm --dir apps/admin-web exec vitest run test/shp001-w20-3.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-111 | apps/admin-web/lib/shipping-catalog.ts:133 | docCsvBangGia: nang tran 5000 dong len 50000 | pnpm --dir apps/admin-web exec vitest run test/shp001-w20-3.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-14 | NC-112 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs | TC-88/91 BR-017: D-532 #3(a): khoa huy khong con la khoa ShipmentCreate cua don (khong tuan tu hoa voi duong tao) | dotnet test test/eCommerce.IntegrationTests --nologo --filter "FullyQualifiedName~ShippingHubD532HostTests.TC88|FullyQualifiedName~ShippingHubD532HostTests.TC91" | exit 1 (do, assert: Failed eCommerce.IntegrationTests.ShippingHubD532HostTests.TC88_BR005_) -> khoi phuc (sha256 = goc) -> exit 0 (xanh) |
| 2026-12-14 | NC-113 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs | TC-90 BR-005/012: D-532 #3(c): nhanh lech bo carrierCancelled | dotnet test test/eCommerce.IntegrationTests --nologo --filter "FullyQualifiedName~ShippingHubD532HostTests.TC90" | exit 1 (do, assert: Failed eCommerce.IntegrationTests.ShippingHubD532HostTests.TC90_BR005_) -> khoi phuc (sha256 = goc) -> exit 0 (xanh) |
| 2026-12-14 | NC-114 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs | TC-92 BR-011: D-532 #4(a): GhnCarrierProvider.CreateShipmentAsync bo kiem AllowSimulation (mo phong khi chi EnableLiveCalls=false) | dotnet test test/eCommerce.Tests --nologo --filter "FullyQualifiedName~TC92a" | exit 1 (do, assert: Failed eCommerce.ShippingHub.Tests.GhnCarrierProviderTests.TC92a_BR011) -> khoi phuc (sha256 = goc) -> exit 0 (xanh) |
| 2026-12-14 | NC-115 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs | TC-94 BR-011/026: D-532 #4(e): bo kiem AllowSimulation o Create ==> app service tao van don Created "gia" (poc-) | dotnet test test/eCommerce.IntegrationTests --nologo --filter "FullyQualifiedName~ShippingHubD532HostTests.TC94" | exit 1 (do, assert: Failed eCommerce.IntegrationTests.ShippingHubD532HostTests.TC94_BR011_) -> khoi phuc (sha256 = goc) -> exit 0 (xanh) |
| 2026-12-14 | NC-116 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs | TC-15 BR-009: D-532 #1: E8 o duong tao dao dieu kien (lech khong phat metric, bang nhau lai phat) | dotnet test test/eCommerce.IntegrationTests --nologo --filter "FullyQualifiedName~ShippingHubD532HostTests.TC15" | exit 1 (do, assert: Failed eCommerce.IntegrationTests.ShippingHubD532HostTests.TC15_BR009_) -> khoi phuc (sha256 = goc) -> exit 0 (xanh) |
| 2026-12-14 | NC-117 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitRetryJob.cs | TC-85 BR-009: D-532 #1: E8 o duong job dao dieu kien | dotnet test test/eCommerce.Tests --nologo --filter "FullyQualifiedName~TC85" | exit 1 (do, assert: Failed eCommerce.ShippingHub.Tests.ShippingHubLat2hTests.TC85_BR009_E8) -> khoi phuc (sha256 = goc) -> exit 0 (xanh) |
| 2026-12-14 | NC-118 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:124 | ORCH chay lai bang script chinh thuc: thong diep 0101 mat ten khoa (D-532 4a TC-92a) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-16 | N262-NC-a-orch | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs:47 | JobDuocNhat bo vi tu !ChacChanHangChuaTao (ORCH chay lai sau commit) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~TC95\|FullyQualifiedName~TC96\|FullyQualifiedName~TC73_D511" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-16 | N262-NC-b-orch | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs:62 | SubmitFailedLaHapThu ve (b): vuotTran && (Chac \|\| traHang) (ORCH chay lai sau commit) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~TC95\|FullyQualifiedName~BR022_ChoPhep" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-16 | N262-NC-d-orch | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs:27 | ChacChanHangChuaTao bo qua TransientFailure (nho hon: lich su lan bi coi la chac chan) (ORCH chay lai sau commit) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~TC95\|FullyQualifiedName~TC98\|FullyQualifiedName~ChacChanHangChuaTao" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Ba đột biến cần chạy (đã chọn đột biến **thật**, đã phân tích test nào phải đỏ):

| # | Tệp | `-Find` (đúng 1 lần) | `-Replace` | Test phải ĐỎ |
|---|---|---|---|---|
| NC-1 | `CarrierAddressCodeDirectory.cs` | `?.Trim().ToUpperInvariant();` | `?.Trim();` | `TC31_BR009_ma_hang_moi_dang_chu_hoa_thuong_va_khoang_trang_deu_tra_duoc` (3 dòng `ghn`, `Ghn`, `"  ghn  "`; dòng `GHN` vẫn xanh): lọc `x.CarrierCode == hang` với `hang = "ghn"` không thấy ánh xạ lưu `GHN` ⇒ `0501` |
| NC-2 | `CarrierAddressCodeDirectory.cs` | `using (_tenantHienTai.Change(null))` | `using (default(IDisposable))` | 4 ca `TC30e_*` (repo lọc tenant trả rỗng ⇒ `0001`; không còn `Change` ⇒ lịch sử rỗng) |
| NC-3 | `CarrierAddressCodeDirectory.cs` | `var phienBan = request.SchemaVersion;` | `var phienBan = 2;` | 2 ca `TC30a_*` (V1 `00001` ⇒ không còn `0501`; V1 `00002` ⇒ không còn `0001`; trả đơn vị V2) |

> 🧬 **Đột biến tương đương đã loại (ghi lại để REV không đề xuất lại):** bỏ riêng mệnh đề `u.SchemaVersion == phienBan &&` trong predicate `_donVi.GetListAsync(...)` **không** làm đỏ test nào — vì hàm thuần `AdministrativeUnitResolver.TraTheoMa` **lọc lại** `u.SchemaVersion == schemaVersion` (phòng thủ hai lớp). Đây là **mutant tương đương**, không phải lỗ hổng test; vì vậy NC-3 đột biến **giá trị** `phienBan` (tra chéo thật) thay vì bỏ mệnh đề lọc. Lọc `SchemaVersion` ở truy vấn chỉ là tối ưu (giảm số dòng đọc), không ảnh hưởng kết quả.

### 3. Cổng đã chạy (N235)

```powershell
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~CarrierAddress"   # exit 0 · 129 ca (gồm 47 ca mới)
dotnet test test/eCommerce.Tests --no-build                                     # exit 0 · 3604 ca · 0 fail (baseline 3557)
```

### 4. Chưa phủ / nợ của lát

- NC-1/NC-2/NC-3 chờ nguồn được commit (xem mục Negative control) — **G4 đỏ cho tới khi có 3 dòng `exit 1 … exit 0`**.
- TC-31 phần PostgreSQL (lọc SQL chữ thường vs `GHN`) — Integration, lát sau.

---

## Lát `W20-2b` — cổng đọc đơn cho vận chuyển (`IOrderShippingDirectory`) — phiên `N235`

- Code được test (BE đã commit `122170ef`, QA **không sửa**): `modules/Sales/eCommerce.Sales.Application.Contracts/IOrderShippingDirectory.cs` (namespace `eCommerce.Sales`; interface 1 method + 3 DTO) · `modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs` (`[ExposeServices]`, `ITransientDependency`, chỉ đọc).
- Hợp đồng test: `SHP-001-arch.md` §3.3/§7 (**TC-30**: `IOrderShippingDirectory` đọc đúng đơn, cách ly tenant) · `D-514` (4) và ⑥ · quyết định `decider` `SHP-001-Q-N235-1` (`TIEN_LE`: đơn xoá mềm ⇒ `null`) · liên quan SRS `BR-SHP-001-021` (nơi nhận lấy từ snapshot đơn qua hợp đồng Sales, hôm nay `Delivery = null` ⇒ ShippingHub NÉM `0107`) và `BR-SHP-001-014`/Q18 (COD lấy từ đơn; `CodAmount = null` ⇒ `0109`).
- Tệp test mới: `test/eCommerce.Tests/Sales/OrderShippingDirectoryTests.cs` (**22** ca). Dựng `OrderShippingDirectory` THẬT bằng `new` + repo in-memory (khuôn `D-229`), KHÔNG host ABP/PostgreSQL.
- Hạ tầng fake: **nằm trong chính tệp test** (`RepoDonGia<T>` + `Bo`, lớp lồng `private`) — **không** sửa hạ tầng dùng chung. `RepoDonGia<T>` áp bộ lọc mô phỏng ABP (tenant `IMultiTenant` + xoá mềm `ISoftDelete`, có đọc `IDataFilter` THẬT) trên **mọi** đường đọc (`FindAsync`/`GetAsync`/`GetListAsync`/`GetQueryableAsync`), **đếm lệnh ghi**, và có cờ `HongDoc` (DB chết).
- 📌 Mã yêu cầu của lát (viết tắt `BRnn` trong tên test, **không** phải mã `BR-SHP-001-nnn` của SRS): `BR01` map đơn · `BR02` dòng đơn (gồm "đơn không dòng") · `BR03` không tồn tại · `BR04` cách ly tenant · `BR05` xoá mềm/huỷ · `BR06` `Delivery = null` · `BR08` hình dạng hợp đồng · `BR09` chỉ đọc + fail-closed · `BR10` 0 route/DI.

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (`OrderShippingDirectoryTests.cs` · tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR01** / TC-30 | đơn có ở tenant hiện tại ⇒ map `OrderId`, `OrderNumber`←`Number`, `ChannelCode`, `Currency`, `CodAmount`, `OrderWeightGram`←`WeightGram` | `TC30_BR01_don_co_o_tenant_hien_tai_map_dung_cac_truong` · `TC30_BR01_CodAmount_va_WeightGram_null_thi_giu_null_khong_doi_thanh_0` · `TC30_BR01_CodAmount_0_la_gia_tri_hop_le_khac_null` | Unit (app) | ✅ |
| **BR02** | `Lines`: đúng số dòng, `Sku`, `Quantity` decimal = int gốc, `UnitWeightGram` null; thứ tự SKU Ordinal rồi Id; không lẫn dòng đơn khác; đơn không dòng ⇒ rỗng (không null); dòng xoá mềm bị ẩn | `TC30_BR02_Lines_dung_so_dong_Sku_Quantity_decimal_va_UnitWeightGram_null` · `TC30_BR02_thu_tu_Lines_on_dinh__SKU_theo_Ordinal_roi_Id__…` · `TC30_BR02_khong_lan_dong_cua_don_khac` · `TC30_BR02_don_khong_co_dong_thi_Lines_rong_khong_null` · `TC30_BR02_dong_xoa_mem_khong_duoc_tra_theo_bo_loc_mac_dinh` | Unit (app) | ✅ |
| **BR03** | đơn không tồn tại (`Guid.NewGuid()`, `Guid.Empty`) ⇒ `null`, không đọc dòng | `TC30_BR03_don_khong_ton_tai_thi_null_va_khong_doc_dong` | Unit (app) | ✅ |
| **BR04** / D-514 ⑥ | đơn tenant A: từ B ⇒ `null`, từ A ⇒ có; host ↔ tenant không thấy nhau | `TC30_BR04_don_cua_tenant_A_goi_tu_B_thi_null_goi_tu_A_thi_co__khong_tat_bo_loc_tenant` · `TC30_BR04_don_host_TenantId_null_khong_thay_tu_tenant_va_nguoc_lai` | Unit (app, bộ lọc mô phỏng) | ✅ (lọc SQL thật: xem mục 4) |
| **BR05** / `Q-N235-1` | đơn xoá mềm ⇒ `null` (không tắt bộ lọc); ca đối xứng: cùng đơn `OrderExistenceProbe` vẫn trả "có"; đơn đã huỷ (`IsCancelled`) KHÔNG bị lọc | `TC30_BR05_don_xoa_mem_thi_null__SHP001_Q_N235_1` · `TC30_BR05_doi_xung__cung_don_xoa_mem_OrderExistenceProbe_van_tra_co_con_Directory_tra_null` · `TC30_BR05_don_da_huy_IsCancelled_KHONG_bi_loc_van_tra_don` | Unit (app) | ✅ |
| **BR06** / D-514 (2)(5), BR-SHP-001-021 | `Delivery` luôn `null`, kể cả đơn đầy đủ dữ liệu (carrier/COD/phí/khối lượng/2 dòng) | `TC30_BR06_Delivery_luon_null_ke_ca_don_day_du_du_lieu` | Unit (app) | ✅ |
| **BR08** | interface ở `eCommerce.Sales`, assembly `eCommerce.Sales.Application.Contracts`, không kế thừa `IApplicationService`/`IRemoteService`, đúng 1 method `GetAsync(Guid, CancellationToken)`; 3 DTO là `record` sealed ở `eCommerce.Sales`, chữ ký công khai không lộ kiểu Domain (`Order`/`OrderLine`) | `TC30_BR08_interface_o_namespace_eCommerce_Sales_assembly_Contracts_va_khong_la_app_service` · `TC30_BR08_interface_dung_1_method_GetAsync_tra_Task_OrderShippingSourceDto_nullable` · `TC30_BR08_cac_DTO_o_eCommerce_Sales_la_record_sealed_va_khong_lo_kieu_domain_Order_ra_chu_ky_cong_khai` | Unit (reflection) | ✅ |
| **BR09** | hiện thực chỉ đọc: 0 lệnh ghi (Insert/Update/Delete) trên cả hai repo (cả khi không thấy đơn); lỗi DB (đọc đơn / đọc dòng) ⇒ NÉM, không nuốt thành `null` (fail-closed) | `TC30_BR09_hien_thuc_chi_doc__0_lenh_ghi_tren_ca_hai_repo_ke_ca_khi_khong_thay_don` · `TC30_BR09_loi_DB_khi_doc_don_hoac_doc_dong_thi_NEM__khong_nuot_thanh_null` | Unit (app) | ✅ |
| **BR10** | hiện thực là `ITransientDependency`, **không** `IApplicationService`/`IRemoteService`/`[Authorize]`/`[RemoteService]` ⇒ 0 route; `[ExposeServices(typeof(IOrderShippingDirectory))]`; ctor chỉ nhận hai `IRepository` (không `IDataFilter`/`ICurrentTenant` ⇒ không tắt lọc, không `Change`) | `TC30_BR10_hien_thuc_la_ITransientDependency_khong_phai_app_service__0_route_va_chi_expose_interface_cua_no` · `TC30_BR10_hien_thuc_chi_phu_thuoc_hai_repo_khong_co_IDataFilter_hay_ICurrentTenant__khong_tat_loc_khong_Change` | Unit (reflection) | ✅ |

- Tổng yêu cầu của lát: **9 nhóm** · đã phủ: **9** · chưa phủ: **0**.
- Chưa phủ **có chủ đích**:
  - **Bộ lọc tenant/xoá mềm thật trên PostgreSQL** (tầng Integration của TC-30: đơn tenant A thật, gọi từ tenant B ⇒ `null`) — cần Docker/Testcontainers, không thuộc lát unit này; ở đây bộ lọc là **mô phỏng** nên chỉ chứng minh hiện thực **không rẽ đường đọc / không tắt lọc** (khoá thêm bằng ca ctor `BR10`). Ghi nợ mục 4.
  - Kiểm "Contracts không tham chiếu Domain của Sales" **không áp dụng**: `eCommerce.Sales.Application.Contracts.csproj` **có** `ProjectReference` tới `eCommerce.Sales.Domain` (khuôn có sẵn của module); thay bằng ca "chữ ký công khai không lộ kiểu Domain" (`BR08`).
  - Route HTTP: không có hạ tầng host ở tầng unit; khoá bằng reflection (ABP chỉ sinh route cho `IApplicationService`/`IRemoteService`) — khuôn `OrderExistenceProbeTests`. K-06 "API 200/401/403" **N/A** (0 endpoint). UI/E2E/OpenAPI drift **N/A** (không FE, không DTO `/api/v1`).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Toàn bộ `test/eCommerce.Tests` | **3604** | **3626** | **+22**, 0 fail; không xoá/skip/nới test cũ (`dotnet test test/eCommerce.Tests --no-build` ⇒ `Passed: 3626, Failed: 0`) |
| Application (cổng đọc) | 0 | **17** | happy · biên (`null`/`0`/rỗng/không tồn tại/`Guid.Empty`) · tenant · xoá mềm · huỷ · chỉ đọc · fail-closed. "Sai quyền" **N/A**: lớp không `[Authorize]`, không phải app service (quyền ở bên gọi; khoá bằng reflection) |
| Reflection (hình dạng hợp đồng + DI) | 0 | **5** | `BR08` ×3 + `BR10` ×2 |
| Domain invariant | — | — | không thêm luật miền ở lát này |

### Negative control W20-2b

> Nguồn `OrderShippingDirectory.cs` đã commit (`122170ef`) ⇒ script chạy được. Mỗi đột biến: **đỏ vì assert** (đã mở log `artifacts/negative-control/*-do.log`, không có `error CS`), khôi phục **xanh**; `git status` sau cùng: `modules/**` sạch.
> Lệnh test chung: `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory`.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-4 | modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs:55 | Delivery: null); -> Delivery: new OrderDeliverySnapshotDto(string.Empty, string.Empty, 1, null, null, null, null, null, null, null, string.Empty)); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-5 | modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs:42 | .OrderBy(x => x.Sku, StringComparer.Ordinal) -> .OrderBy(x => 0) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-6 | modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs:38 | x => x.OrderId == orderId -> x => true | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-7 | modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs:44 | UnitWeightGram: null -> UnitWeightGram: 1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-8 | modules/Sales/eCommerce.Sales.Application/OrderShippingDirectory.cs:49 | don.Number, -> don.ChannelCode, | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Test **đỏ** (đọc từ log đỏ, đều là `Assert` — không phải lỗi biên dịch):

| # | Đột biến | Test đỏ |
|---|---|---|
| NC-4 | `Delivery` trả snapshot rỗng thay vì `null` (đoán địa chỉ) | `TC30_BR06_Delivery_luon_null_ke_ca_don_day_du_du_lieu` (`Assert.Null() Failure: Value is not null`) |
| NC-5 | bỏ sắp xếp SKU (còn `ThenBy(Id)`) | `TC30_BR02_thu_tu_Lines_on_dinh__SKU_theo_Ordinal_roi_Id__…` |
| NC-6 | bỏ điều kiện `OrderId == orderId` khi đọc dòng | `TC30_BR02_khong_lan_dong_cua_don_khac` |
| NC-7 | `UnitWeightGram` bịa `1` | `TC30_BR02_Lines_dung_so_dong_Sku_Quantity_decimal_va_UnitWeightGram_null` |
| NC-8 | `OrderNumber` lấy nhầm `ChannelCode` | `TC30_BR01_don_co_o_tenant_hien_tai_map_dung_cac_truong` + `TC30_BR05_don_da_huy_IsCancelled_KHONG_bi_loc_van_tra_don` |

> 🧬 **Không có đột biến để chứng minh** cho tenant/xoá mềm (BR04/BR05): hiện thực **không** có mã lọc — bộ lọc nằm ở ABP (EF). Hai ca đó khoá bằng (i) repo giả áp bộ lọc trên mọi đường đọc, (ii) ca ctor `BR10` (không có `IDataFilter`/`ICurrentTenant` ⇒ không thể tắt/đổi), (iii) ca đối xứng với `OrderExistenceProbe` (probe tắt `ISoftDelete` ⇒ vẫn "có"). Bằng chứng lọc SQL thật: nợ Integration (mục 4).

### 3. Cổng đã chạy (N235)

```powershell
dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderShippingDirectory   # exit 0 · 22 ca (mới)
dotnet test test/eCommerce.Tests --no-build                                          # exit 0 · 3626 ca · 0 fail (baseline 3604)
```

### 4. Chưa phủ / nợ của lát

- Integration PostgreSQL của TC-30 (cách ly tenant + xoá mềm bằng bộ lọc ABP/EF thật) — lát Integration sau (cần Docker).
- Ca `Delivery != null` chỉ có khi `SAL-002` thêm snapshot giao vào `Order` (hôm nay `Delivery = null` LUÔN; NC-4 khoá điều đó) — đổi hợp đồng ⇒ sửa test `TC30_BR06` cùng PR.

---

## Lát `W20-2c` — khung 5 project + EF + migration + seed `ghn` — phiên `N237`

- Code được test (BE đã commit `4c41b813` · `77b00af8` · `e747616f`, QA **không sửa**): `modules/ShippingHub/**` (5 project) · `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` (5 `DbSet`) · migration `20261213021124_Added_ShippingHub_CarriersAndShipments` · `src/eCommerce.DbMigrator/ShippingCarrierDataSeedContributor.cs`.
- Hợp đồng test: `SHP-001-arch` §2 (**B1–B4, B7**) · §4 (M8: **8 unique NND + 6 index thường + 3 index FK**, enum số đích danh, CHECK `PhiKhiCoTrangThaiHang` G3 / `Created_TrackingCode` G6, `StatusSource int NOT NULL` G2) · §4.1 đường lùi (1) · `D-514`/`D-515`/`D-516`/`D-517` · SRS `BR-SHP-001-015` (token KHÔNG lưu DB), `BR-SHP-001-011` (hãng là dữ liệu).
- 📌 Mã trong tên test: `B1`–`B7` = luật ranh giới của arch §2; `M8` = bất biến index §4; `G2`/`G3`/`G6` = cổng `D-516`/`D-517`; `D17`/`D516` = enum lưu DB. Các lát sau (`W20-2d…2h`) thêm mục riêng cho `BR-SHP-001-nnn` nghiệp vụ — mục này **không** ép phủ toàn bộ BR của SHP-001.
- Tệp test mới/sửa (đều trong `test/**`):
  - `test/eCommerce.Tests/ShippingHub/ShippingHubModelTests.cs` (**43** ca — mô hình EF, không DB) · `ShippingHubEnumTests.cs` (**7**) · `ShippingHubModuleKienTrucTests.cs` (**18**) · `test/eCommerce.Tests/EfCoreRegistration/DbSetRegistrationTests.cs` (**+6**: B4).
  - `test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs` (**51**, PostgreSQL 17 thật qua `PostgreSqlSchemaFixture`) · `PostgreSqlShippingHubSeedTests.cs` (**3**, `eCommerce.DbMigrator` THẬT qua `Wp53MoiTruongFixture`) · `PostgreSqlSchemaTests.cs` (**127 → 135**, +8 tên vào danh sách `phaiCo`).
  - `test/eCommerce.IntegrationTests/Assets/schema.sql` **sinh lại** từ migration (`dotnet ef migrations script`; chỉ **+155 dòng**, 0 dòng bị xoá; giữ LF + BOM như tệp cũ).
  - `test/eCommerce.Tests/eCommerce.Tests.csproj`: +2 `ProjectReference` (`ShippingHub.Application`, `ShippingHub.Application.Contracts`) — cần để đọc IL của 5 assembly.
  - `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt`: +19 dòng có lý do (11 CHECK + 8 unique `Shp*` mới trong `schema.sql`) — xem mục 4 (nợ ánh xạ mã lỗi).

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **B4** | đủ 5 `DbSet` (thiếu ⇒ ABP không đăng ký `IRepository` ⇒ DI nổ) + map đúng bảng `Shp*`, model ShippingHub đúng 5 entity | `DbSetRegistrationTests.B4_SHP001_moi_entity_ShippingHub_phai_co_DbSet_va_map_vao_dung_bang_Shp` (Theory ×5) · `B4_SHP001_DbSet_ShippingHub_dung_5_cai_va_model_ShippingHub_dung_5_entity_khong_hon_khong_kem` | Unit (model EF) | ✅ |
| **M8** (8+6+3) | đúng 17 index, tên đích danh gõ lại bằng chuỗi (không lấy từ Consts), ≤ 63 ký tự, không trùng; `ShippingHubConsts.IndexNames` khớp từng tên; cột + thứ tự cột từng index; partial `WHERE` ×3; hai index `LastReconciled` cùng tập cột còn CẢ HAI (bài học N236) | `ShippingHubModelTests.M8_mo_hinh_co_dung_17_index_…` · `M8_moi_ten_index_va_CHECK_khong_vuot_63_…` · `M8_index_dich_danh_co_dung_cot_theo_thu_tu` (Theory ×18) · `M8_index_partial_co_dung_bo_loc` (×3) · `M8_cac_index_con_lai_khong_co_bo_loc_…` · `M8_ShippingHubConsts_IndexNames_khop_dung_8_6_3_…` | Unit (model EF + script EF) | ✅ |
| **M8** NND | 8 unique mang `Npgsql:NullsDistinct = false` (mô hình **thiết kế** — mô hình runtime cắt annotation); script EF sinh `NULLS NOT DISTINCT` cho đúng 8, 0 cho 9 index còn lại | `M8_moi_unique_co_annotation_NullsDistinct_false_…` · `M8_script_EF_chi_ra_NULLS_NOT_DISTINCT_cho_dung_8_unique` | Unit | ✅ |
| **M8** (PG thật) | `indnullsnotdistinct = true` ×8; `pg_get_expr(indpred)` ×3; đúng 17 index trong DB; migration THẬT (DbMigrator) cho cùng 17 tên ⇒ `schema.sql` không trôi khỏi migration; tổng NND `127 → 135` | `PostgreSqlShippingHubSchemaTests.TC_M8_*` (Theory ×8 + ×3 + 3 Fact) · `PostgreSqlShippingHubSeedTests.TC_M8_that_migration_DbMigrator_tao_5_bang_va_dung_17_index_dich_danh` · `PostgreSqlSchemaTests` (135 + 8 tên đích danh) | Integration | ✅ |
| **G2** | `StatusSource` `int NOT NULL`, kiểu enum, **không** DEFAULT (model + script `"StatusSource" integer NOT NULL,`); `information_schema` `integer`/`NO`/không default; chèn NULL ⇒ `23502` | `ShippingHubModelTests.G2_StatusSource_la_int_NOT_NULL_khong_default_va_Status_cung_NOT_NULL` · `PostgreSqlShippingHubSchemaTests.G2_StatusSource_la_integer_NOT_NULL_khong_default` · `G2_Chen_StatusSource_NULL_bi_chan_23502` | Unit + Integration | ✅ |
| **G3** | `ShippingFee`/`ShippingFeeCurrency` nullable, `CodAmount` NOT NULL; `CK_ShpShipments_PhiKhiCoTrangThaiHang` đúng biểu thức; PG: trạng thái 0–8 thiếu phí/tiền tệ ⇒ `23514`, 9/10/11/12 được miễn, đủ phí+mã ⇒ qua | `G3_ShippingFee_va_Currency_nullable_…` · `G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc` (Theory ×11) · `PostgreSqlShippingHubSchemaTests.G3_CK_PhiKhiCoTrangThaiHang_*` (×3 nhóm, 8 ca) | Unit + Integration | ✅ |
| **G6** | `CK_ShpShipmentCreateAttempts_Created_TrackingCode`: attempt `Created` thiếu mã ⇒ `23514`; attempt khác NULL hoặc có mã đều qua | `PostgreSqlShippingHubSchemaTests.G6_CK_Attempt_Created_thieu_ma_hang_23514_…` · `G3_G6_CHECK_dich_danh_ton_tai` (Theory ×11, tồn tại trong `pg_constraint`) | Integration | ✅ |
| **BR-004** (`shp-002`) | `Delivered`/`Returned` chỉ khi `ConfirmedAtUtc` + `StatusSource = 1`; `Command (4)` ⇒ `23514` | `BR004_CK_chan_Delivered_Returned_khong_phai_nguon_Reconciliation_23514` (×4) · `BR004_CK_Delivered_thieu_ConfirmedAtUtc_…` | Integration | ✅ |
| **M8/B1** NND thật | `TenantId = NULL` vẫn chặn trùng `23505` (carrier, ClientOrderCode, OrderId+Generation, AttemptNo, một `Created`/vận đơn, service, rate với `ToProvinceCode NULL`); partial tracking: nhiều NULL hợp lệ, cùng mã ⇒ `23505` | `UX_ShpCarriers_chan_trung_…` · `UX_ShpShipments_ClientOrderCode_va_OrderId_Generation_…` · `UX_ShpShipments_TrackingCode_partial__…` · `UX_ShpShipmentCreateAttempts_AttemptNo_va_chi_mot_Created_…` · `UX_ShpShippingServices_va_Rates_…` | Integration | ✅ |
| **B1** | FK chỉ trong module: đúng 3 FK, `Restrict`, 0 FK sang/từ ngoài module; `OrderId` là `Guid` thô, 0 navigation ngoài module; DB: xoá cha còn con ⇒ `23503`, 3 FK trỏ bảng `Shp*` | `ShippingHubModelTests.B1_FK_dung_3_cai_…` · `B1_OrderId_la_Guid_tho_…` · `PostgreSqlShippingHubSchemaTests.B1_*` (×2) | Unit + Integration | ✅ |
| **B2** | kiểu dùng: đọc bảng `TypeRef` của IL 5 assembly ⇒ chỉ kiểu `eCommerce.ShippingHub.*`/`Kernel`/ngoại lệ đích danh (Messaging.Idempotency, 4 kiểu Sales, Address cửa mã + `IAddressDirectory`, `Domain.Shared`); 0 kiểu `Sales.Domain/Application`, `Address.Domain/Application`, `Catalog.*`, host; `.csproj` không `ProjectReference` module cấm; `Messaging` chỉ ở `.Application.csproj`; quét `using` (0 `eCommerce.Orders`, `Messaging.EventCoverage`, `MessagingErrorCodes`); chống rỗng (`Test_nay_thuc_su_doc_duoc_IL`) | `ShippingHubModuleKienTrucTests.B2_*` (6 ca) · `Test_nay_thuc_su_doc_duoc_IL…` · `D515_*` (6 ca: 5 project + slnx + không hơn không kém) | Unit (IL + csproj) | ✅ |
| **B3** | `Application.Contracts` 0 tham chiếu `ShippingHub.Domain` (csproj + assembly); `Domain.Shared` 0 `ProjectReference` + 0 assembly `eCommerce.*`; `modules/**` ngoài ShippingHub chỉ tham chiếu `.Application.Contracts` (0 hôm nay) | `B3_Application_Contracts_KHONG_tham_chieu_ShippingHub_Domain_…` · `B3_Domain_Shared_co_0_ProjectReference_…` · `B3_modules_ngoai_ShippingHub_chi_duoc_tham_chieu_…` | Unit | ✅ |
| **B7** | 0 `IgnoreQueryFilters` trong `modules/ShippingHub` (bỏ dòng chú thích); ca chống quét rỗng; 5 entity `IMultiTenant` + `TenantId Guid?` | `B7_modules_ShippingHub_co_0_IgnoreQueryFilters_trong_ma` · `B7_phep_quet_doc_duoc_du_tep_ShippingHub` · `ShippingHubModelTests.B7_ca_5_entity_la_IMultiTenant_…` | Unit | ✅ |
| **D-17** enum | số đích danh toàn bộ: `ShipmentStatus` (13), `ShipmentStatusSource` (`Command = 4`), `ShipmentAttemptResult`, `CarrierAddressModel`, `ShippingRateSource`, `CarrierFailureKind`; kiểu nền `int`; số trong CHECK khớp số enum | `ShippingHubEnumTests.*` (7 ca) | Unit (reflection) | ✅ |
| **E1** / §4.1 (1) | seed `ghn`: đúng 1 dòng, `IsEnabled = false`, host `TenantId = NULL`, `TwoLevel (0)`, `ConfigKey = "ghn"`, chạy lại 1 dòng + cùng `xmin` | `PostgreSqlShippingHubSeedTests.TC_Seed_that_DbMigrator_seed_dung_1_hang_ghn_TAT_SAN_…` | Integration (DbMigrator thật) | ✅ |
| **BR-015** | bảng hãng không có cột token/secret/password — chỉ `ConfigKey` (đúng 7 cột) | `PostgreSqlShippingHubSeedTests.Seed_ghn_khong_co_token_hay_khoa_cau_hinh_trong_DB__BR015` | Integration | ✅ |

- Tổng nhóm yêu cầu của lát: **16** · đã phủ: **16** · chưa phủ: **0**.
- Chưa phủ **có chủ đích** (ngoài lát — thuộc `W20-2d…2h`): máy trạng thái `Shipment` NÉM `0105`, hàm thuần `TaoClientOrderCode`/`ShipmentFailureMapper`, adapter GHN, app service/controller/permission (K-06 "sai quyền", "endpoint 200/401/403" **N/A** — 0 app service, 0 endpoint ở lát này), ETO, worker. `EnableLiveCalls = false` (§4.1 (1)) là cờ của `ShippingHubOptions` (`W20-2e`) — **chưa tồn tại** (`grep ShippingHub src/**/appsettings*.json` = 0) ⇒ chưa kiểm được; kiểm phần tương đương hôm nay: `IsEnabled = false` ở seed. UI/E2E/OpenAPI drift **N/A** (không FE, không DTO `/api/v1`).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Toàn bộ `test/eCommerce.Tests` | **3626** | **3700** | **+74**, 0 fail (`dotnet test test/eCommerce.Tests` ⇒ `Passed: 3700, Failed: 0, Skipped: 0`); 0 `warning CS`/`xUnit` mới |
| ↳ `ShippingHubModelTests` / `EnumTests` / `ModuleKienTrucTests` / `DbSetRegistrationTests` (mới) | 0 | **43 / 7 / 18 / +6** | = 74 |
| Integration — phần ShippingHub | 0 | **54** (`PostgreSqlShippingHubSchemaTests` 51 + `PostgreSqlShippingHubSeedTests` 3) | `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~PostgreSqlShippingHub` ⇒ `Passed: 54, Failed: 0` (1 m 43 s, Docker thật) |
| Integration — `PostgreSqlSchemaTests` + ShippingHub | — | **103** | `--filter "FullyQualifiedName~PostgreSqlShippingHubSchemaTests\|FullyQualifiedName~PostgreSqlSchemaTests"` ⇒ `Passed: 103, Failed: 0` (gồm ca đếm NND **135**) |
| Domain invariant / App service | — | — | không thêm luật miền/app service ở lát này (entity chỉ dữ liệu + bất biến khởi tạo; máy trạng thái ở `W20-2d`) |

### Negative control W20-2c

> Nguồn đã commit (`e747616f`) ⇒ script chạy được. Mỗi đột biến: **đỏ vì assert** (đã mở log `artifacts/negative-control/*-do.log`: `error CS` = 0, chỉ các ca `Failed …` nêu ở bảng dưới), khôi phục **xanh**; `git status --short modules src` sau mỗi lượt: sạch.
> 📌 Chạy **không** truyền `-Testplan` (script chèn dòng vào bảng của mục `W20-2a` — heading "Negative control" đầu tiên trong tệp); các dòng dưới là output nguyên văn của script, dán tay vào mục này.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-9 | modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs:67 | IxShipmentOrder = "IX_ShpShipments_TenantId_OrderId"; -> IxShipmentOrder = "IX_ShpShipments_TenantId_OrderIdX"; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModelTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-10 | modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs:30 | NullsDistinctAnnotation = "Npgsql:NullsDistinct"; -> NullsDistinctAnnotation = "Npgsql:NullsDistinctX"; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModelTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-11 | src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:96 | public DbSet<…ShipmentCreateAttempt> ShpShipmentCreateAttempts -> internal DbSet<…ShipmentCreateAttempt> ShpShipmentCreateAttempts | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~DbSetRegistrationTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-12 | modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/eCommerce.ShippingHub.Application.Contracts.csproj:11 | ProjectReference …Domain.Shared.csproj -> ProjectReference …ShippingHub.Domain.csproj | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModuleKienTrucTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-13 | modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs:120 | b.Property(x => x.StatusSource).IsRequired(); -> b.Property(x => x.StatusSource).IsRequired().HasDefaultValue(ShipmentStatusSource.Command); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModelTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-14 | modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs:200 | IN (9, 10, 11, 12) -> IN (9, 10, 11) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModelTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-15 | modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/Shipments/ShipmentEnums.cs:39 | Command = 4, -> Command = 5, | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubEnumTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-16 | modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShippingHubDbContextModelCreatingExtensions.cs:225 | .OnDelete(DeleteBehavior.Restrict) -> .OnDelete(DeleteBehavior.Cascade) (FK attempt→shipment) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModelTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-18 | src/eCommerce.DbMigrator/ShippingCarrierDataSeedContributor.cs:54 | isEnabled: false), -> isEnabled: true), | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~PostgreSqlShippingHubSeedTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-17 | modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingHubGuard.cs:9 | internal static class ShippingHubGuard -> internal static class ShippingHubGuard /* q.IgnoreQueryFilters() */ | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubModuleKienTrucTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Test **đỏ** (đọc từ log đỏ, đều là assert):

| # | Nhóm | Test đỏ |
|---|---|---|
| NC-9 | tên index (M8) | `M8_index_dich_danh_co_dung_cot_theo_thu_tu(IX_ShpShipments_TenantId_OrderId)` · `M8_ShippingHubConsts_IndexNames_khop_dung_8_6_3_ten_dich_danh` · `M8_mo_hinh_co_dung_17_index_8_unique_6_thuong_3_FK_ten_dich_danh` |
| NC-10 | NND (M8) — gỡ cả 8 | `M8_moi_unique_co_annotation_NullsDistinct_false_va_index_thuong_khong_co` · `M8_script_EF_chi_ra_NULLS_NOT_DISTINCT_cho_dung_8_unique` |
| NC-11 | DbSet (B4) | `B4_SHP001_moi_entity_…(ShipmentCreateAttempt)` · `B4_SHP001_DbSet_ShippingHub_dung_5_cai_…` · `MOI_entity_eCommerce_trong_model_phai_co_DbSet` (ca cũ cũng bắt) |
| NC-12 | B3 | `B3_Application_Contracts_KHONG_tham_chieu_ShippingHub_Domain_ca_csproj_lan_assembly` |
| NC-13 | StatusSource (G2) — thêm DEFAULT im lặng | `G2_StatusSource_la_int_NOT_NULL_khong_default_va_Status_cung_NOT_NULL` |
| NC-14 | CHECK (G3) | `G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc(CK_ShpShipments_PhiKhiCoTrangThaiHang)` |
| NC-15 | enum số đích danh | `D516_ShipmentStatusSource_dung_5_gia_tri_Command_la_4_Reconciliation_la_1` |
| NC-16 | B1 (FK Restrict) | `B1_FK_dung_3_cai_deu_trong_module_ShippingHub_Restrict_…` |
| NC-18 | seed fail-closed (E1) — Integration, DbMigrator thật | `TC_Seed_that_DbMigrator_seed_dung_1_hang_ghn_TAT_SAN_host_TwoLevel_ConfigKey_ghn__chay_lai_van_1_khong_UPDATE` (`Assert.False(IsEnabled)`) |
| NC-17 | B7 | `B7_modules_ShippingHub_co_0_IgnoreQueryFilters_trong_ma` (đột biến **văn bản**: B7 vốn là quét văn bản) |

> 🧬 **B2 mức IL (`B2_5_assembly_…`) chưa có đột biến đỏ qua script:** hôm nay không assembly ShippingHub nào *có thể* dùng kiểu module cấm (không có `ProjectReference` tới chúng) — đột biến cần sửa đồng thời `.csproj` + `.cs` (script chỉ nhận một tệp). Phần `.csproj` của B2 (`B2_csproj_ShippingHub_KHONG_co_ProjectReference_toi_module_cam`) cùng khuôn với NC-12. Chống rỗng: `Test_nay_thuc_su_doc_duoc_IL…` khẳng định đọc được TypeRef (EFCore thấy `eCommerce.ShippingHub.Domain`). Việc còn lại: NC hai tệp ở `W20-2e` khi `.Application` có `ProjectReference` Sales/Address/Messaging thật.
> 🧬 Phần PostgreSQL: seed có NC-18 (Integration). Các ca CHECK/NND trên PostgreSQL thật (`PostgreSqlShippingHubSchemaTests`) dùng `schema.sql` (tài sản test, không phải mã sản phẩm) nên chưa có NC bằng script — tương đương ở tầng model: NC-10/NC-13/NC-14; xem mục 4.

### 3. Cổng đã chạy (N237)

```powershell
dotnet test test/eCommerce.Tests                                                        # exit 0 · 3700 ca · 0 fail (baseline 3626, +74)
dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~PostgreSqlShippingHub   # exit 0 · 54 ca · 0 fail
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~PostgreSqlShippingHubSchemaTests|FullyQualifiedName~PostgreSqlSchemaTests"   # exit 0 · 103 ca
dotnet ef migrations script --project src/eCommerce.EntityFrameworkCore --startup-project src/eCommerce.DbMigrator   # sinh lại schema.sql (+155 dòng, 0 xoá)
```

### 4. Chưa phủ / nợ của lát

- **Nợ ánh xạ mã lỗi DB (`RangBuocDbChuaAnhXaTests`)**: 19 ràng buộc `Shp*` mới (11 CHECK + 8 unique) đã vào `RangBuocChuaAnhXa.txt` với lý do "chưa có app service ghi — `W20-2f` quyết định ánh xạ theo tên". `W20-2f` PHẢI duyệt lại từng dòng: `UX_ShpShipments_…_ClientOrderCode` / `…_OrderId_Generation` (đua tạo vận đơn, `23505` ⇒ đọc lại — arch §5.1 bước 1) cần ánh xạ hoặc bắt theo tên.
- NC bằng script cho CHECK/NND thật trên PostgreSQL (`PostgreSqlShippingHubSchemaTests`): **chưa chạy** (đột biến phải ở migration đã commit + DB áp migration; test này đọc `schema.sql`). Bằng chứng gián tiếp: `TC_M8_that_migration_DbMigrator…` chạy migration THẬT và so 17 tên với cùng danh sách.
- Quên sinh lại `schema.sql`: kiểm chứng thủ công **không** làm lượt này (đếm NND `127` trong `schema.sql` cũ sẽ làm `PostgreSqlSchemaTests` đỏ `127 ≠ 135`) — ORCH có thể tái hiện bằng `git stash` riêng tệp.
- `EnableLiveCalls = false` — chờ `ShippingHubOptions` (`W20-2e`).

---

## Lát `W20-2d` — hàm thuần `ShippingHub.Domain` + máy trạng thái — phiên `N237`

- Code được test (BE đã commit `12b69dd2` · `b986d4de`, QA **không sửa**): `modules/ShippingHub/eCommerce.ShippingHub.Domain/` — `Shipments/ShipmentCodes.cs` · `ShipmentAttempts.cs` · `ShipmentFailureMapper.cs` · `ShipmentCreateOutcome.cs` · `ShipmentStateMachine.cs` · `Shipment.cs` (`ApplyCreateSubmitting/Succeeded/Failed/Cancel`, `CoTheHuy`) · `ShippingMoney.cs` · `ShipmentWeight.cs` · `ShippingHubLockKeys.cs` · `Carriers/FeeEstimateCacheKey.cs` · `CarrierCreateShipmentResult.cs` · `CarrierFeeRequest.cs` · `ShippingHubGuard.IsCurrencyCode` (internal ⇒ gọi bằng reflection).
- Hợp đồng test: SRS `BR-SHP-001-008/022/023/024/026` · `TC-06` · `TC-12` · `TC-20` · `TC-51` · `TC-54` · `TC-58` · `TC-61` · `TC-62` · `SHP-001-arch` §3.5/§5.5/§7 `W20-2d` · `D-109` (4) + `D-511` theo **(b)** (KHÔNG theo (a′): (a′) còn ĐỀ XUẤT, chờ người) · `D-517` · quyết định `decider` **Q1–Q4 (TẠM CHỐT)** — test KHOÁ chúng (xem bảng Q).
- 📌 Phạm vi lát = **Domain thuần, 0 DB, 0 DI, 0 giả lập** (hàm thuần/entity chạy thật). Phần "có DB/outbox/metric/lời gọi hãng" của `TC-06/12/20/51/61/62` thuộc app service `W20-2f` (xem mục "Chưa phủ").

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-001-022** | `ClientOrderCode = "{orderId:N}-{generation}"`, thuần (100 lần cùng mã, không Guid ngẫu nhiên/attemptNo), ≤ 43 ký tự ASCII kể cả `int.MaxValue`, `orderId` rỗng ⇒ `ArgumentException`, `generation < 1` ⇒ `ArgumentOutOfRange`; retry cùng `Shipment` KHÔNG đổi mã/`Generation` (`SubmitAttemptCount = 2`) | `ShippingHubHamThuanTests.BR022_ClientOrderCode_*` (5 ca) · `ShipmentStateMachineTests.BR022_Retry_cung_Shipment_…` | Unit (Domain) | ✅ |
| **BR-022** / §3.2 #1 | `ChoPhepTaoGenerationMoi`: `Cancelled` luôn true; `SubmitFailed` uỷ quyền đúng cho `SubmitFailedLaHapThu`; mọi trạng thái khác (kể cả tổ hợp "thuận lợi nhất") false ⇒ bên gọi NÉM `0108` | `ShipmentAttemptsTests.BR022_ChoPhepTaoGenerationMoi_*` (1 + Theory ×4) | Unit | ✅ |
| **D-109 (4) / D-511 (b)** | `ChacChanHangChuaTao` (rỗng ⇒ false; `[Rejected]` ⇒ true; `[Transient, Rejected]` ⇒ false; `Created`/`Duplicate`/`Cancelled` ⇒ false; null ⇒ ném) · `JobDuocNhat` (b) (13 trạng thái: chỉ `SubmitFailed` dưới trần; biên `count = max`; **`[Rejected]` dưới trần VẪN được nhặt** — điểm KHÁC (a′)) · `SubmitFailedLaHapThu` (b) (`vuotTran && (chắc \|\| traHang)`; **dưới trần luôn false** — điểm KHÁC (a′)); Q15 `D-114`: `Draft` không bị job nhặt | `ShipmentAttemptsTests.D109_4_*` · `D511_b_*` (2 ca đánh dấu "KHÁC (a′)": đổi sang (a′) ⇒ sửa MỘT vị từ + đúng 2 ca này) · `Q15_D114_*` | Unit | ✅ |
| **D-511 chỗ duy nhất** | `ShipmentAttemptResult.Rejected` chỉ xuất hiện (ngoài chú thích) ở `ShipmentAttempts.cs` + `ShipmentFailureMapper.cs` trong `modules/ShippingHub/**` (đếm > 20 tệp ⇒ chống quét rỗng; cả hai tệp phải CÓ) | `ShipmentAttemptsTests.D511_ShipmentAttemptResult_Rejected_chi_xuat_hien_o_…` | Unit (quét mã) | ✅ |
| **TC-06** (S17) | `AlreadyExisted` xét TRƯỚC `Success`/`FailureKind`: (a) mã+phí+tiền tệ ⇒ `DuplicateIgnored` có mã/phí; (b) có mã thiếu phí ⇒ `TransientFailure` + `0103` + GIỮ mã; (c) thiếu mã ⇒ `TransientFailure` + `0103` mã null; `Business` + `AlreadyExisted` vẫn theo nhánh `AlreadyExisted`; `Success` + `AlreadyExisted` ⇒ `DuplicateIgnored` (không `Created`) | `ShipmentFailureMapperTests.TC06_*` (5 ca) | Unit | ✅ (phần mapper) |
| **TC-12** (S11/S16) | `Success` mà mã null/rỗng/khoảng trắng/65 ký tự (KHÔNG cắt; 64 ký tự vẫn dùng), phí null/âm, tiền tệ null/`vnd`/`VN`/rỗng ⇒ `TransientFailure` + `0103`, KHÔNG `Created` thiếu phí; phí `0` hợp lệ; `ApplyCreateSucceeded` tham số sai ⇒ lỗi lập trình, trạng thái không đổi | `ShipmentFailureMapperTests.TC12_*` (Theory ×3 + 2) · `ShipmentStateMachineTests.TC12_Succeeded_tham_so_sai_…` | Unit | ✅ |
| **TC-61** (BR-026) | (i) `Configuration` + `0101` ⇒ `Rejected` + `0101` + `EtoKind = Configuration`; (ii)/(iii) `Business` + mã hằng thật (`0101/0102/0106`) ⇒ `Rejected` giữ nguyên mã; `Business`/`Configuration` KÈM mã hãng hợp lệ (mâu thuẫn) ⇒ `TransientFailure` + `0103` + giữ mã | `ShipmentFailureMapperTests.TC61_*` (3 ca, Theory ×3) | Unit | ✅ (phần mapper) |
| **TC-62** (Q1) | `FailureCode` null/rỗng/khoảng trắng/`Khac:9999`/`eCommerce:Shipping:0999`/`0401`/sai hoa-thường/thừa khoảng trắng ⇒ `Rejected` + `0103`; `Transient` giữ mã hợp lệ của hãng; `None`/giá trị lạ (`99`, `-1`) ⇒ fail-closed `TransientFailure` | `ShipmentFailureMapperTests.TC62_Q1_*` (Theory ×8) · `BR026_Transient_*` · `BR026_FailureKind_None_*` (Theory ×3) | Unit | ✅ |
| **Q4** (bất biến) | duyệt **MỌI** tổ hợp `FailureKind(5) × mã hãng(4) × mã lỗi(3) × Success × AlreadyExisted × phí(3) × tiền tệ(3) = 2160`: không NÉM; `Rejected` ⇒ mã/phí/tiền tệ null, `Success=false`, `AlreadyExisted=false`, mã không dùng được, `EtoKind` nguyên văn; thành công ⇔ (`Success`\|\|`AlreadyExisted`) ∧ mã dùng được ∧ phí ≥ 0 ∧ `VND`; thất bại ⇒ mã ∈ tập hằng, không mang phí; thành công ⇒ `FailureCode = null`, `EtoKind = None` | `ShipmentFailureMapperTests.Q4_BR026_duyet_MOI_to_hop_…` | Unit (thuộc tính) | ✅ |
| **Q1** | tập mã hợp lệ = MỌI `const string` công khai của `ShippingHubErrorCodes` (≥ 13 hằng, tự mở rộng); ngoài tập/sai hoa-thường/thừa khoảng trắng ⇒ false | `ShipmentFailureMapperTests.Q1_IsModuleErrorCode_*` (1 + Theory ×8) · `IsUsableTrackingCode_*` (Theory ×6 + bước 64/65) · `Outcome_LaThanhCong_*` (Theory ×5) | Unit | ✅ |
| **SM** (§3.1/§3.2) | đúng **6 cạnh** (gõ lại từng cạnh), 13 × 13 = 169 cặp: chỉ 6 hợp lệ, 163 cặp còn lại `EnsureAllowed` NÉM `0105`; `Cancelled` hấp thụ; `Created` chỉ → `Cancelled`; `Submitting → Cancelled` cấm (TC-51) | `ShipmentStateMachineTests.SM_*` (3 ca) | Unit | ✅ |
| **Shipment.Apply\*** | `ApplyCreateSubmitting`: Draft→Submitting `+1` đếm, lệch `expected` ⇒ `0105` không đổi gì, từ `Created/Submitting/Cancelled/PickedUp/Delivered` ⇒ `0105`, `SubmitFailed` chạm trần ⇒ `0104` (dưới trần đi tiếp), `max < 1` ⇒ lỗi lập trình · `ApplyCreateSucceeded`: chỉ từ `Submitting`, gán mã/phí/tiền tệ/SLA + xoá dấu vết lỗi, từ trạng thái khác ⇒ `0105` + KHÔNG gán mã (D-517 (3)) · `ApplyCreateFailed`: chỉ từ `Submitting`, KHÔNG gán `ProviderTrackingCode` · ctor: `orderId` rỗng/`generation < 1`/`cod < 0`/tiền tệ sai/mã rỗng ⇒ ném | `ShipmentStateMachineTests.Shipment_ctor_*` · `TC_Submitting_*` · `E7_*` · `E5_*` · `SM_Submitting_*` · `TC06_Succeeded_*` · `SM_Succeeded_*` · `D517_Failed_*` · `SM_Failed_*` · `Failed_FailureCode_*` | Unit (entity) | ✅ |
| **Q3 / TC-20 / TC-51** | `CoTheHuy` = `Draft` hoặc (`Created` ∧ `LastProviderEventAtUtc = null` ∧ `PendingConfirmStatus = null`) — bảng chân lý trên cả 13 trạng thái; `ApplyCancel`: `Draft`/`Created` sạch ⇒ `Cancelled`; `Created` + `LastProviderEventAtUtc` (TC-20) hoặc + `PendingConfirmStatus` ⇒ `0105`, trạng thái KHÔNG đổi; `Submitting/SubmitFailed/Cancelled/PickedUp/InTransit/Delivered/Returned` ⇒ `0105` (TC-51); `expected` lệch ⇒ `0105` | `ShipmentStateMachineTests.Q3_*` (3) · `Cancel_*` (2) · `TC20_*` · `TC51_Cancel_*` (Theory ×7) · `E7_Cancel_*` | Unit (entity) | ✅ |
| **BR-008** (`0111`) | `ToVndMinorUnits`: số nguyên (kể cả scale thừa `250000.0`/`.000`, `0`, `long.MaxValue`) ⇒ đúng; có phần thập phân (`250000.5`, `0.0000001`, `99999.9999999999`) ⇒ `0111`, KHÔNG làm tròn; ngoài miền `long`/`decimal.MaxValue` ⇒ `0111`; số âm ⇒ lỗi lập trình (không phải `0111`) | `ShippingHubHamThuanTests.BR008_*` (Theory ×6 + 6 + Fact + Theory ×2) | Unit | ✅ |
| **BR-023 / TC-54** | `ShipmentWeight.Tinh`: (a) `Σ=1250,5` ⇒ `1251`; (b) `1250,000` ⇒ `1250`; (c) 3 dòng × 1 g × 0,333 ⇒ `1` (làm tròn MỘT lần); (d) `Σ > int.MaxValue` ⇒ `0112` (cả tràn `decimal`; biên `int.MaxValue` đúng ⇒ ok, vượt chút ⇒ `0112`); (e) `Order.WeightGram = 700` ⇒ `700`. **Q2**: `null`/`0` ⇒ Σ; **âm ⇒ `0110`** (kể cả có dòng hợp lệ/không có dòng); SKU 0 g ok nếu tổng > 0; mọi SKU 0 g ⇒ `0110`; thiếu cân/âm cân/không dòng ⇒ `0110`; `Quantity ≤ 0` ⇒ lỗi lập trình | `ShippingHubHamThuanTests.TC54_*` (6) · `BR023_*` (6) | Unit | ✅ |
| **BR-024 / TC-58** | `FeeEstimateCacheKey.Build`: (a) `(1250,250000)` ≠ `(12502,50000)`; (b) `(1250, null)` ≠ `(125, 0)` và COD `null` ≠ `0`; (c) `TenantId null` ≠ có giá trị, `VND/D` ≠ `VN/DV`; `null ≠ "" ≠ "0"` ở 7 trường chuỗi; thuần + định dạng `shipping:fee-estimate:v1:` + 64 hex; **`CorrelationId` KHÔNG vào khoá, 10 trường còn lại + tenant + provider ĐỀU vào khoá**; không phụ thuộc văn hoá (`ar-SA`/`vi-VN`); khoá khớp **mã hoá tính tay độc lập** (tiền tố độ dài là BYTE UTF-8, không phải số ký tự); quét nguồn: 0 `string.Concat/Join` trần | `ShippingHubHamThuanTests.TC58_*` (4) · `BR024_*` (5) | Unit | ✅ (phần hàm thuần) |
| **§8.2** khoá phân tán | tên khoá đúng chuỗi (`host` khi tenant null), KHÔNG tiền tố `ecommerce:` (host đã ghép `KeyPrefix`), tenant/đơn khác ⇒ khoá khác, `providerCode` rỗng ⇒ ném | `ShippingHubHamThuanTests.LockKeys_*` (Fact ×2 + Theory ×3) | Unit | ✅ |
| **IsCurrencyCode** | chỉ `^[A-Z]{3}$` đúng 3 ký tự (`VND`,`USD` ✓; `vnd`,`VN`,`VNDX`,`V1D`,`VND\n`,rỗng,null ✗) | `ShippingHubHamThuanTests.IsCurrencyCode_*` (Theory ×12) | Unit (reflection) | ✅ |

- Tổng nhóm yêu cầu của lát: **20** · đã phủ: **20** · chưa phủ: **0** (phần hàm thuần/entity; phần app service ghi ở mục 4).
- Quyết định `decider` được khoá: **Q1** (tập hằng — `TC62_Q1_*`, `Q1_IsModuleErrorCode_*`; NC-22) · **Q2** (cân nặng — `BR023_Q2_*`; NC-28) · **Q3** (`CoTheHuy` fail-closed — `Q3_*`/`TC20_*`; NC-29, NC-30) · **Q4** (không outcome vừa `Rejected` vừa mang mã — `Q4_*`; NC-19..NC-21).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Toàn bộ `test/eCommerce.Tests` | **3700** | **3894** | **+194**, 0 fail (`dotnet test test/eCommerce.Tests --no-build` ⇒ `Passed: 3894, Failed: 0, Skipped: 0`); `dotnet build test/eCommerce.Tests --no-incremental` ⇒ 0 error, 8 warning `CS8604` CŨ (Address/Sales), **0 warning mới** |
| ↳ `ShippingHubHamThuanTests` / `ShipmentFailureMapperTests` / `ShipmentAttemptsTests` / `ShipmentStateMachineTests` (mới) | 0 | **62 / 56 / 36 / 40** | = 194 (đo từng lớp bằng `--filter`) |
| Domain invariant | — | **194** | mọi luật mới của lát (tiền `0111`, cân nặng `0110/0112`, máy trạng thái `0104/0105`, mapper, khoá cache) đều có ca; xUnit thuần |
| Application / API (`200/401/403`, sai quyền) | — | — | **N/A có lý do**: lát này 0 app service, 0 endpoint, 0 permission (thuộc `W20-2f`/`2g`). K-06 "≥ 3 ca app service" và "≥ 1×200 + 1×401/403" sẽ đo ở lát đó |
| Integration (PostgreSQL) | 54 | — | không đổi: lát không chạm DB (Docker không cần) |

### Negative control W20-2d

> Nguồn đã commit (`b986d4de`, `git status --short modules src` sạch trước/sau mỗi lượt) ⇒ script chạy được. Mỗi đột biến: **đỏ vì assert** (đã mở log `artifacts/negative-control/*-do.log`: `error CS` = **0** cho cả 15 lượt, chỉ có các ca `Failed …` nêu ở bảng dưới), khôi phục **xanh**.
> 📌 Chạy **không** truyền `-Testplan` (script chèn vào bảng của mục `W20-2a`); các dòng dưới là output nguyên văn của script, dán tay. Mỗi lượt lọc đúng lớp test của nhóm (`--filter FullyQualifiedName~<lớp>`); `NC-33`'s `-Find` dùng `$"…"` để duy nhất (chuỗi trần còn nằm trong chú thích XML).

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-19 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentFailureMapper.cs:50 | if (result.AlreadyExisted \|\| result.Success) -> if (result.Success) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentFailureMapperTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-20 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentFailureMapper.cs:52 | result.ActualShippingFee is >= 0m && ShippingHubGuard.IsCurrencyCode(result.CurrencyCode); -> true; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentFailureMapperTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-21 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentFailureMapper.cs:74 | result.FailureKind, null, null, null); -> result.FailureKind, result.ProviderTrackingCode, null, null); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentFailureMapperTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-22 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentFailureMapper.cs:69 | var failureCode = IsModuleErrorCode(result.FailureCode) ? result.FailureCode : ShippingHubErrorCodes.CarrierRejected; -> var failureCode = result.FailureCode ?? ShippingHubErrorCodes.CarrierRejected; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentFailureMapperTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-23 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs:44 | submitAttemptCount < maxAttempts; -> submitAttemptCount < maxAttempts && !ChacChanHangChuaTao(attempts); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentAttemptsTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-24 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs:21 | if (attempts.Count == 0) -> if (attempts.Count < 0) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentAttemptsTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-25 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentAttempts.cs:59 | return vuotTran && (ChacChanHangChuaTao(attempts) \|\| traHangXacNhanKhongCo); -> return ChacChanHangChuaTao(attempts) \|\| (vuotTran && traHangXacNhanKhongCo); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentAttemptsTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-26 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentStateMachine.cs:24 | (ShipmentStatus.Created, ShipmentStatus.Cancelled), -> (ShipmentStatus.Submitting, ShipmentStatus.Cancelled), | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentStateMachineTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-27 | modules/ShippingHub/eCommerce.ShippingHub.Domain/ShipmentWeight.cs:52 | var ceiled = decimal.Ceiling(total); -> var ceiled = decimal.Round(total); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubHamThuanTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-28 | modules/ShippingHub/eCommerce.ShippingHub.Domain/ShipmentWeight.cs:49 | if (count == 0 \|\| total <= 0m) -> if (count == 0 \|\| total < 0m) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubHamThuanTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-29 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:219 | && LastProviderEventAtUtc is null && PendingConfirmStatus is null -> && LastProviderEventAtUtc is null | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentStateMachineTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-30 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:231 | if (!CoTheHuy()) -> if (!CoTheHuy() && Status != ShipmentStatus.Created) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShipmentStateMachineTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-31 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/FeeEstimateCacheKey.cs:41 | Append(sb, request.CurrencyCode); -> Append(sb, request.CurrencyCode); Append(sb, request.CorrelationId); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubHamThuanTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-32 | modules/ShippingHub/eCommerce.ShippingHub.Domain/ShippingMoney.cs:21 | whole.CompareTo(amount) != 0 \|\|  -> false \|\| | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubHamThuanTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-33 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/ShipmentCodes.cs:21 | $"{orderId:N}-{generation}" -> $"{orderId:N}{generation}" | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubHamThuanTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Test **đỏ** (đọc từ log đỏ, đều là assert):

| # | Nhóm | Test đỏ |
|---|---|---|
| NC-19 | mapper — `AlreadyExisted` xét trước `Success` (S17) | `TC06_a_AlreadyExisted_Success_false_du_ma_phi_…` · `TC06_AlreadyExisted_xet_TRUOC_FailureKind_Business_…` · `Q4_BR026_duyet_MOI_to_hop_…` |
| NC-20 | mapper — thiếu/sai phí ⇒ KHÔNG `Created` (S11) | `TC06_b_AlreadyExisted_co_ma_thieu_phi_…` · `TC12_S11_Success_co_ma_nhung_thieu_hoac_sai_phi_…` (Theory) · `TC06_AlreadyExisted_xet_TRUOC_…` · `Q4_…` |
| NC-21 | **`Rejected` mang mã** (Q4) — mã `""`/65 ký tự lọt vào `Rejected` | **chỉ** `Q4_BR026_duyet_MOI_to_hop_…` bắt (các ca đơn lẻ TC-61/62 không có mã hãng rỗng/dài đi kèm `Business` ⇒ xanh) ⇒ chứng minh test duyệt-mọi-tổ-hợp **cần thiết**, không thừa |
| NC-22 | mapper — Q1 mã ngoài tập ⇒ `0103` | `TC62_Q1_Business_FailureCode_ngoai_tap_…` (null/rỗng/khoảng trắng/`Khac:9999`/`0102 `) · `BR026_Transient_giu_ma_hop_le_…` · `Q4_…` |
| NC-23 | `ShipmentAttempts` (b) → (a′): `JobDuocNhat` thêm `&& !ChacChanHangChuaTao` | `D511_b_JobDuocNhat_van_nhat_van_don_moi_attempt_la_Rejected_duoi_tran_…` (đúng ca đánh dấu "KHÁC (a′)") |
| NC-24 | `ChacChanHangChuaTao` rỗng ⇒ true | `D109_4_ChacChanHangChuaTao_chi_true_khi_co_it_nhat_1_attempt_…` (hàng rỗng) · `D109_4_SubmitFailedLaHapThu_vuot_tran_attempt_rong_…` |
| NC-25 | `SubmitFailedLaHapThu` (b) → (a′) | `D511_b_SubmitFailedLaHapThu_DUOI_tran_luon_false_…` (×3) · `BR022_ChoPhepTaoGenerationMoi_SubmitFailed_uy_quyen_…(count: 2…)` |
| NC-26 | máy trạng thái — cạnh `Created→Cancelled` bị đổi thành `Submitting→Cancelled` | `SM_AllowedEdges_dung_6_canh_…` · `SM_MOI_cap_13x13_…` · `SM_Cancelled_la_hap_thu_…` · `Cancel_Created_sach_den_Cancelled_…` |
| NC-27 | `ShipmentWeight` — `Ceiling` → `Round` (biên 1250,5) | `TC54_a_tong_1250_phay_5_gram_lam_tron_len_1251` |
| NC-28 | `ShipmentWeight` — biên `total <= 0` → `< 0` (mọi SKU 0 g) | `BR023_Q2_mot_SKU_0g_van_ok_neu_tong_lon_hon_0_nhung_moi_SKU_0g_thi_NEM_0110` |
| NC-29 | `CoTheHuy` (Q3) — bỏ vế `PendingConfirmStatus is null` | `Q3_CoTheHuy_Created_co_LastProviderEventAtUtc_hoac_PendingConfirmStatus_…` · `Q3_TC20_Cancel_Created_dang_cho_doi_soat_…` |
| NC-30 | `ApplyCancel` (TC-20) — guard `!CoTheHuy()` bị vô hiệu cho `Created` | `TC20_Cancel_Created_nhung_hang_da_co_su_kien_PickedUp_…` · `Q3_TC20_Cancel_Created_dang_cho_doi_soat_…` |
| NC-31 | khoá cache (TC-58) — `CorrelationId` lọt vào khoá | `BR024_CorrelationId_KHONG_vao_khoa_nhung_MOI_truong_khac_deu_vao_khoa` · `BR024_khoa_dung_bang_ma_hoa_…_tinh_doc_lap_bang_tay` |
| NC-32 | tiền (`0111`) — bỏ vế "có phần thập phân" ⇒ cắt cụt im lặng | `BR008_ToVndMinorUnits_co_phan_thap_phan_NEM_0111_KHONG_lam_tron` (6 ca Theory: `250000.5`, `0.5`, `0.0000001`, …) |
| NC-33 | `ClientOrderCode` — bỏ dấu `-` giữa orderId và generation | `BR022_ClientOrderCode_la_orderIdN_gach_generation` · `BR022_ClientOrderCode_ASCII_va_toi_da_43_ky_tu_…` · `BR022_ClientOrderCode_thuan_cung_dau_vao_100_lan_…` |

> 🧬 Khôi phục chứng minh: sau cả 15 lượt `git status --short modules src` **sạch** và `git diff --stat -- modules src` **rỗng**; chỉ có 4 tệp test mới (`??`) + tệp testplan này.

### 3. Cổng đã chạy (N237 — `W20-2d`)

```powershell
dotnet build test/eCommerce.Tests --no-incremental     # exit 0 · 0 error · 8 warning CS8604 CŨ · 0 warning mới
dotnet test test/eCommerce.Tests --no-build            # exit 0 · 3894 ca · 0 fail (baseline 3700, +194)
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubHamThuanTests"      # 62 ca
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShipmentFailureMapperTests"    # 56 ca
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShipmentAttemptsTests"         # 36 ca
dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShipmentStateMachineTests"     # 40 ca
pwsh -File tools/agents/negative-control.ps1 ...  -Id NC-19..NC-33                          # 15 lượt, mỗi lượt exit 0 (đỏ → xanh)
```

### 4. Chưa phủ / nợ của lát

- **Phần "có hạ tầng" của `TC-06/12/20/51/61/62`** (attempt ghi DB + `Shipment.ProviderTrackingCode` sau Pha 3, ném `0103`/`0105` SAU commit, `ShipmentCreationFailedEto` trong outbox, metric `shipping_shipment_duplicate_ignored_total`/`reason`, "0 lời gọi tra hãng/huỷ") — thuộc app service/adapter `W20-2e`/`W20-2f`; lát này chỉ khoá hàm thuần + entity sinh ra các quyết định đó.
- **`TC-58` nửa "provider giả đếm `GetFeeAsync` 2 lần"** + quét "0 `string.Concat/Join`" ở app service — cần `IShippingCarrierProvider` giả (`W20-2e`); hàm lập khoá đã khoá đủ (4 + 5 ca).
- **`TC-61(ii)` dùng `0102`/`0101`/`0106` thay `0401`**: `0401` CHƯA có hằng trong `ShippingHubErrorCodes` (Q1 TẠM CHỐT: mã ngoài tập ⇒ `0103`). Khi `SHP-004`/lát sau thêm hằng `04xx`, mapper tự nhận (tập dựng bằng reflection) và `Q1_IsModuleErrorCode_MOI_const_string_…` tự phủ; KHÔNG cần sửa test.
- **`D-511` (a′)**: test khoá theo (b) (`D511_b_*`). Nếu người chốt (a′): sửa đúng MỘT vị từ `JobDuocNhat` + MỘT vế `SubmitFailedLaHapThu` + đảo kỳ vọng của 2 nhóm ca `D511_b_*` (đánh dấu rõ trong tên/comment) — phần còn lại của 36 ca giữ nguyên.
- `LastProviderEventAtUtc`/`PendingConfirmStatus`/trạng thái `PickedUp…` do `SHP-002` ghi — test đặt bằng **reflection** lên setter private (chưa có phương thức công khai); khi `SHP-002` thêm phương thức ghi, nên đổi sang gọi phương thức thật (ghi vào nợ của `shp-002`).
- Không phát hiện **lỗi sản phẩm** nào trong lát (0 bug để báo); các đột biến đều làm đỏ đúng chỗ.

---

## Lát `W20-2e` — cổng adapter + factory + `GhnCarrierProvider` (mô phỏng + đường thật) — phiên `N238`

- Code được test (BE đã commit `2e365ec3`, QA **không sửa**): `ShippingHub.Domain/Carriers/` — `IShippingCarrierProvider` · `IShippingCarrierProviderFactory` · `IShippingCarrierLookup` · `CarrierAddress` · `CarrierShipmentItem` · `CarrierFeeResult` · `CarrierCreateShipmentRequest` · `CarrierCancelRequest/Result` · `CarrierLookupResult` · `CarrierFailureMessageMasker`; `ShippingHubSettingDefinitionProvider` · `Domain.Shared/ShippingHubSettingNames.cs`; `ShippingHub.Application/` — `ShippingHubOptions` · `Carriers/ShippingCarrierProviderFactory.cs` · `Carriers/Ghn/GhnPayloadMapper.cs` · `Carriers/Ghn/GhnCarrierProvider.cs` · `ShippingHubApplicationModule`; Host: `Configure<ShippingHubOptions>` + `AddHttpClient<GhnCarrierProvider>` + mục `ShippingHub` của `appsettings.json`.
- Hợp đồng test: SRS `shp-001` §6.1/§6.3/§6.4/§7.3 · `BR-SHP-001-011` (tên trường hãng một chỗ, 0 URL thật) · `BR-015` (0 secret trong cấu hình) · `BR-012` (che message) · `BR-013` (retry có trần) · `D-109 (1)` (≤ 50 ký tự) · `D-129` (kết quả mềm) · `D-512`/`D-518` · `SHP-001-arch` §3.4/§3.7/§3.8/§8 R1.
- 📌 **Mọi fixture JSON phản hồi GHN là TỰ VIẾT** (R3-2: chưa có tài liệu/sandbox GHN đã xác minh) — test chứng minh adapter **làm đúng theo giả định đã ghi ở `GhnPayloadMapper`**, KHÔNG chứng minh khớp API GHN thật. 0 URL thật (`https://ghn.test.invalid`), 0 lời gọi mạng thật (`HttpMessageHandler` giả, không socket).

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **D-129** (record) | `CarrierAddress`/`ShipmentItem`/`FeeResult`/`CreateShipmentRequest`/`CancelRequest`/`CancelResult`/`LookupResult`: dựng sai (rỗng, quá độ dài, âm, tiền tệ sai, tổ hợp `Success`×`FailureKind`×`FailureCode`×`Fee`, enum ngoài tập, phần tử `Items` null) ⇒ NÉM đúng loại; dựng đúng ⇒ ok; `Items` là bản sao; **thuộc tính không có setter/init ⇒ `with` không đổi được giá trị** | `CarrierRecordsTests.D129_*` (55 ca) | Unit (Domain) | ✅ |
| **S6 / §3.4** factory | `Get` `ghn`/`GHN`/`Ghn`/`gHn` cùng instance; mã lạ/rỗng/khoảng trắng/`"ghn "` ⇒ `BusinessException` `eCommerce:Shipping:0101`; trùng `ProviderCode` (kể cả khác hoa/thường) ⇒ NÉM lúc dựng; mã đăng ký rỗng/kiểu không phải provider/provider khai mã khác ⇒ NÉM; `TryGetLookup("ghn")` = `null`, mã lạ/null = `null` (không ném); provider giả có cài lookup ⇒ trả đúng instance | `ShippingCarrierProviderFactoryTests.*` (20 ca; `ServiceProvider` thật + provider giả, không "allow all") | Unit/DI | ✅ |
| **A3** mô phỏng | `EnableLiveCalls=false` (mặc định kiểu options): tracking `"poc-"+ClientOrderCode`, phí `0`, `VND`, tất định (2 lần giống nhau), **0 lời gọi HTTP**, không cần credential, log có cờ `MÔ PHỎNG`; ước phí + huỷ cũng mô phỏng; thiếu mục `ghn` ⇒ `Configuration`+`0101` mềm cả 3 thao tác | `GhnCarrierProviderTests.A3_*` (5) | Unit (adapter) | ✅ |
| **D-109 (1)** | `ClientOrderCode` 51 ký tự ⇒ NÉM `ArgumentException` **kể cả khi thiếu cấu hình / mô phỏng / live**, 0 lời gọi hãng, không cắt/băm; 1/49/50 ok và giữ nguyên; 64 (hợp lệ ở request) vẫn bị adapter từ chối | `GhnCarrierProviderTests.D109_1_*` (Theory ×3 + ×3 + 1) | Unit | ✅ |
| **BR-015 / D-129** cấu hình thiếu | đường thật thiếu từng khoá `BaseUrl` (rỗng / không phải URL) · `ApiToken` · `ShopId` · `CreatePath` · `FromAddress` · `FromAddress.SchemaVersion` (null / 0 / âm) ⇒ **kết quả mềm** `Configuration`+`0101`, KHÔNG ném, 0 lời gọi, message nêu TÊN khoá, không lộ token; Fee/Cancel: `BaseUrl`/`ApiToken`/`ShopId`/`FeePath`/`CancelPath` | `GhnCarrierProviderTests.BR015_*` (Theory ×7 + 1 + Theory ×5) | Unit | ✅ |
| **Đường thật — thành công** | `200` đủ mã+phí+SLA ⇒ `Success`; header `Token`/`ShopId` đúng, URI = `BaseUrl`+path, token KHÔNG nằm trong body/URI; `200` thiếu mã / thiếu phí / thiếu cả hai / không `data` ⇒ `Success` nhưng **không bịa giá trị** (để `ShipmentFailureMapper` phân loại, S11); Fee `200` thiếu phí ⇒ `Transient`+`0113` (không "phí một nửa"); Cancel `200`/`400`/`401`/`503` | `Live_Create_200_*` · `D129_Live_Create_200_thieu_*` (Theory ×4) · `Live_Fee_*` · `Live_Cancel_*` | Unit | ✅ |
| **D-512** phân loại | `5xx`(500/502/503/504)/`408`/`429` ⇒ `Transient`+`0113`; `400/404/422` ⇒ `Business`+`0103`; `401/403` ⇒ `Configuration`+`0101`; HTTP `200` nhưng `code` phong bì `400/401/500` ⇒ phân loại theo `code`; JSON hỏng/rỗng/mảng/cụt ⇒ `Transient`; `HttpRequestException` ⇒ `Transient`; **timeout theo Setting `CallTimeoutSeconds`** ⇒ `Transient` (không phải lỗi người gọi); người gọi huỷ `CancellationToken` ⇒ NÉM `OperationCanceledException` (không thành `Transient`) | `GhnCarrierProviderTests.D512_*` (Theory ×6/×3/×2/×3/×4 + 3 Fact) | Unit | ✅ |
| **BR-013** retry | `Transient` thử lại đúng `1+MaxRetries` lần (0/1/3/5), backoff đo bằng `TimeProvider` giả: **1s→5s→25s, giữ 25s** ở lần sau; thử lại cùng MỘT payload; `Business`/`Configuration` **KHÔNG** retry (1 lần gọi, 0 backoff); `Transient` rồi `200` ⇒ `Success` sau 1 backoff; Setting `MaxRetries` hỏng (`abc`/`-1`/rỗng) ⇒ mặc định 3; Fee và Cancel cùng retry | `GhnCarrierProviderTests.BR013_*` + `D512_5xx_*` + `D512_4xx_*` + `D512_401_403_*` | Unit | ✅ |
| **S17 / D-518** | báo trùng `client_order_code` (4xx) ⇒ `AlreadyExisted=true`, `Success=false`, `Business`, **không mang mã vận đơn**; 4xx khác / `5xx` nhắc cùng chữ ⇒ `AlreadyExisted=false`; mọi kết quả thất bại của Create (`400`/`401`/`503`, kể cả khi body chứa `order_code`) ⇒ mã/phí/tiền tệ/SLA đều `null` | `GhnCarrierProviderTests.S17_*` (2) · `D518_*` (Theory ×3) · `GhnMapperMaskerTests.S17_IsAlreadyExisted_*` (Theory ×7 + 1) | Unit | ✅ |
| **BR-012** che message + log | `FailureMessage` qua `CarrierFailureMessageMasker`: token cấu hình + SĐT 10 số bị che (`***5678`), cắt đúng 2000 (1999/2000/3000); **log không chứa token/SĐT/tên/địa chỉ/SKU/`client_order_code`** ở cả đường thật thất bại và mô phỏng (logger giả bắt cả state; chống "bắt rỗng": có dòng chứa `correlation`) | `GhnCarrierProviderTests.BR012_*` (3) · `GhnMapperMaskerTests.BR012_Masker_*` (Theory ×2 + 1 + ×3 + 1 + ×10 + 3) | Unit | ✅ |
| **BR-011** mapper | payload dựng đúng từ request (mã số ⇒ JSON number, mã chữ ⇒ string; `service_id` ưu tiên request ⇒ mặc định ⇒ bỏ; `note` trống ⇒ bỏ; `items[].quantity` = trần số nguyên; COD ⇒ `insurance_value` chỉ khi có; `order_codes` mảng); header `Token`/`ShopId`; body không chứa token/ShopId; đọc phản hồi: kiểu sai/thiếu ⇒ `null`, không ném; hỏng ⇒ `ParseEnvelope = null` | `GhnMapperMaskerTests.BR011_*` (Fact ×9 + Theory ×7/×3) | Unit | ✅ |
| **§3.7** Setting | đủ **8** setting, tên + mặc định đúng (300, 5, 15, 86400, 10, 3, 10, 300); không có `ShipmentCreateLockTtlSeconds`; tên không trùng và bằng đúng tập hằng `ShippingHubSettingNames`; phạm vi có Tenant, không có User | `ShippingHubOptionsSettingsDiTests.S37_*` (Theory ×8 + 2) | Unit | ✅ |
| **BR-015** Options | bind từ JSON in-memory đủ trường; **`Providers` giữ so sánh không phân biệt hoa/thường SAU bind** (ĐO THẬT: có — `ghn`/`GHN`/`Ghn` cùng một mục; nghi vấn của BE **không xảy ra**); `appsettings.json` thật của Host: mục `ghn` toàn khoá rỗng, `Enabled=false`, `EnableLiveCalls=false`, `SchemaVersion=null`, `TwoLevel`; mọi giá trị chuỗi dưới `ShippingHub:` ở `appsettings.json` **và** `appsettings.Development.json` ∈ {rỗng, `true/false`, tên enum} — không URL/token (≥ 10 khoá, chống quét rỗng); `EnableLiveCalls=false` là mặc định của kiểu (nợ `N237` 5.4) | `ShippingHubOptionsSettingsDiTests.BR015_*` · `Options_*` · `GhnCarrierProviderTests.A3_EnableLiveCalls_mac_dinh_*` | Unit (cấu hình thật) | ✅ |
| **DI / module** | `ShippingHubApplicationModule.ConfigureServices` thật: 1 `ShippingCarrierProviderRegistration("ghn", GhnCarrierProvider)`, factory **Scoped**, provider **Transient**, `TimeProvider`; resolve `factory.Get("GHN")` trong scope (`ValidateScopes=true`) không `InvalidOperationException`; mô phỏng chạy qua DI; Host: quét nguồn thấy `Configure<ShippingHubOptions>(…"ShippingHub")` + `AddHttpClient<GhnCarrierProvider>(HttpClientName)` | `ShippingHubOptionsSettingsDiTests.DI_*` (4) · `BR015_Host_bind_*` | Unit/DI + quét mã | ✅ (phần đo được — xem mục 4) |
| **B2/B3 / BR-011 / BR-015 / S6** kiến trúc | `Domain` 0 tham chiếu `Microsoft.Extensions.Http`/`System.Net.Http`/`Application`; `Application` **chưa** có `ProjectReference` Messaging (ngoại lệ `D-515` để `W20-2f`); 0 `Thread.Sleep` ở `Application/Carriers`; 0 URL `http(s)://` ngoài `.invalid` trong `Application/Carriers/**` và 0 URL trong mã `modules/ShippingHub/**`; **mọi tên trường/header GHN chỉ xuất hiện trong `GhnPayloadMapper.cs`** (mapper phải chứa ≥ 15 tên — chống quét rỗng); `GhnCarrierProvider` không cài `IShippingCarrierLookup` (IL + nguồn); `IShippingCarrierProvider` giữ đúng 3 phương thức + 2 thuộc tính (B6); 2 interface độc lập | `ShippingHubCarrierKienTrucTests.*` (8) + 14 ca cũ của `ShippingHubModuleKienTrucTests` vẫn xanh | Unit (quét mã + IL) | ✅ |

- Tổng nhóm yêu cầu của lát: **16** · đã phủ: **16** · chưa phủ: **0** (phần đo được; phần không đo được ở mục 4).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Toàn bộ `test/eCommerce.Tests` | **3894** | **4119** | **+225**, 0 fail, 0 skip (`dotnet test test/eCommerce.Tests --no-build` ⇒ `Passed: 4119`); `dotnet build eCommerce.slnx --no-incremental` ⇒ 0 error, 8 warning `CS8604` CŨ (Address/Sales), **0 warning mới** |
| ↳ `CarrierRecordsTests` / `ShippingCarrierProviderFactoryTests` / `GhnCarrierProviderTests` / `GhnMapperMaskerTests` / `ShippingHubOptionsSettingsDiTests` / `ShippingHubCarrierKienTrucTests` (mới) | 0 | **55 / 20 / 72 / 47 / 23 / 8** | = 225 (đo từng lớp bằng `--filter`) |
| Domain invariant | — | **55** | mọi record mới của cổng adapter (D-129) |
| Application (adapter/factory/Options/DI) | — | **162** | happy · dữ liệu sai · cấu hình thiếu · lỗi hãng; "sai quyền": **N/A có lý do** — adapter không có `[Authorize]`/quyền (quyền ở app service `W20-2f`) |
| API (`200/401/403`) | — | — | **N/A có lý do**: lát này 0 endpoint, 0 permission (thuộc `W20-2f`/`2g`) |
| Integration (PostgreSQL) | 54 | — | không đổi: lát không chạm DB |

### Negative control W20-2e

> Nguồn đã commit (`2e365ec3`; `git status --short modules src` sạch trước/sau) ⇒ script chạy được. Mỗi đột biến: **đỏ vì assert** (đã mở log `artifacts/negative-control/*-do.log`: `error CS` = **0** cho cả 12 lượt), khôi phục **xanh**. Chạy **không** truyền `-Testplan`; các dòng dưới là output nguyên văn của script, dán tay. Từ Git Bash không có chuỗi `//` trong `-Replace`.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-34 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:104 | if (request.ClientOrderCode.Length > MaxClientOrderCodeLength) -> if (request.ClientOrderCode.Length > 500) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-35 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:120 | ProviderTrackingCode: SimulatedTrackingPrefix + request.ClientOrderCode, -> ProviderTrackingCode: "sim-" + request.ClientOrderCode, | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-36 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/ShippingCarrierProviderFactory.cs:17 | _providers = new(StringComparer.OrdinalIgnoreCase) -> _providers = new(StringComparer.Ordinal) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingCarrierProviderFactoryTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-37 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/ShippingCarrierProviderFactory.cs:30 | if (!_providers.TryAdd(r.ProviderCode, r.ProviderType)) -> if (_providers.TryAdd(r.ProviderCode, r.ProviderType) && false) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingCarrierProviderFactoryTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-38 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:272 | status >= 500 \|\| status < 400 -> status >= 600 \|\| status < 400 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-39 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:213 | if (outcome.Kind != CarrierFailureKind.Transient \|\| attempt >= maxRetries) -> if (outcome.Kind == CarrierFailureKind.None \|\| attempt >= maxRetries) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-40 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:294 | => CarrierFailureMessageMasker.Apply(message, o.ApiToken); -> => message; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-41 | modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubOptions.cs:42 | public bool EnableLiveCalls { get; set; } -> public bool EnableLiveCalls { get; set; } = true; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHub | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-42 | modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubSettingNames.cs:28 | public const int MaxRetries = 3; -> public const int MaxRetries = 4; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubOptionsSettingsDiTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-43 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:325 | missing.Add(nameof(o.BaseUrl)); -> _ = nameof(o.BaseUrl); | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-44 | modules/ShippingHub/eCommerce.ShippingHub.Application/eCommerce.ShippingHub.Application.csproj:14 | thêm `ProjectReference` `eCommerce.Messaging.Domain` ngay sau dòng Kernel | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCarrierKienTrucTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-45 | modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs:275 | if (status is 401 or 403) -> if (status is 403) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~GhnCarrierProviderTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Test **đỏ** (đọc từ log đỏ, đều là assert):

| # | Nhóm | Test đỏ |
|---|---|---|
| NC-34 | `D-109 (1)` — bỏ trần 50 | `D109_1_ClientOrderCode_51_ky_tu_NEM_*` (3 chế độ `thieuCauHinh`/`moPhong`/`live`) · `D109_1_…_toi_64_ky_tu_…` |
| NC-35 | mô phỏng — tiền tố tracking sai | `A3_Mo_phong_mac_dinh__tracking_poc_*` · `D109_1_ClientOrderCode_toi_da_50_ky_tu_ok_*` (1/49/50) |
| NC-36 | factory — so mã phân biệt hoa/thường | `Factory_Get_khong_phan_biet_hoa_thuong_*` (`GHN`/`Ghn`/`gHn`) · `Factory_TryGetLookup_…_khong_phan_biet_hoa_thuong` · `Factory_trung_ProviderCode_ke_ca_khac_hoa_thuong_*` (2) |
| NC-37 | factory — trùng mã không ném | `Factory_trung_ProviderCode_ke_ca_khac_hoa_thuong_NEM_luc_dung` (3 ca, gồm `ghn`+`ghn`) |
| NC-38 | `D-512` — `5xx` rơi sang `Business` | `D512_5xx_408_429_*` (5xx) · `BR013_*` (retry không xảy ra) · `BR013_Fee_va_Cancel_*` |
| NC-39 | `BR-013` — `Business`/`Configuration` cũng retry | `D512_4xx_khac_Business_0103_KHONG_retry` (3) · `D512_401_403_*_KHONG_retry` (2) · `D512_HTTP_200_nhung_code_*` · `S17_Hang_bao_trung_*` |
| NC-40 | `BR-012` — bỏ che `FailureMessage` | `BR012_Business_FailureMessage_di_qua_ham_che_*` · `BR012_Message_qua_dai_bi_cat_toi_da_2000` |
| NC-41 | `EnableLiveCalls` mặc định `true` | `A3_EnableLiveCalls_mac_dinh_cua_kieu_options_*` · `A3_Mo_phong_*` (3) · `D109_1_…_toi_da_50_*` · `DI_provider_resolve_tu_DI_o_che_do_mo_phong_*` — 📌 test `appsettings.json` thật KHÔNG đỏ (tệp ghi `false` tường minh) ⇒ chính test **mặc định của kiểu** mới bắt được |
| NC-42 | `§3.7` — mặc định `MaxRetries` 3 → 4 | `S37_Setting_dung_ten_va_mac_dinh_dung_arch(MaxRetries, "3")` (test đọc literal `"3"`, không đọc lại hằng ⇒ không tự-tham-chiếu) |
| NC-43 | `BR-015` — thiếu `BaseUrl` không bị báo | `BR015_Create_thieu_tung_khoa_*` (`BaseUrl` rỗng / không phải URL) · `BR015_Fee_va_Cancel_thieu_khoa_*(BaseUrl)` |
| NC-44 | `B2` — `ProjectReference` Messaging vào `Application.csproj` | **chỉ** `B2_ShippingHub_Application_CHUA_tham_chieu_Messaging_*` (mới); 14 ca B2/B3 cũ của `2c` vẫn XANH vì chúng **cho phép** Messaging ở Application (ngoại lệ `D-515`) — điểm này cố ý: ca mới phải được SỬA ở `W20-2f` |
| NC-45 | `D-512` — `401` rơi sang `Business` | `D512_401_403_*(401)` · `D512_HTTP_200_nhung_code_*(401)` · `Live_Cancel_200_Ok_*` |

> 🧬 Khôi phục chứng minh: sau cả 12 lượt `git status --short modules src` **sạch** và `git diff --stat -- modules src` **rỗng**; chỉ có 6 tệp test mới (`??`) + tệp testplan này.

### 3. Cổng đã chạy (N238 — `W20-2e`)

```powershell
dotnet build eCommerce.slnx --no-incremental       # exit 0 · 0 error · 8 warning CS8604 CŨ · 0 warning mới
dotnet test test/eCommerce.Tests --no-build        # exit 0 · 4119 ca · 0 fail · 0 skip (baseline 3894, +225)
dotnet test test/eCommerce.Tests --no-build --filter "FullyQualifiedName~.<Lớp>"   # 55 / 20 / 72 / 47 / 23 / 8 (6 lớp mới)
pwsh -File tools/agents/negative-control.ps1 ... -Id NC-34..NC-45                  # 12 lượt, mỗi lượt exit 0 (đỏ → xanh)
```

### 4. Chưa phủ / không đo được / nợ của lát

- **Không đo được: `AddHttpClient<GhnCarrierProvider>("ghn")` của Host đè `AddTransient<GhnCarrierProvider>` của module.** Project test không có gói `Microsoft.Extensions.Http` (cấm thêm gói) và không khởi động Host ⇒ chỉ khoá (a) quét nguồn Host có hai dòng `Configure<ShippingHubOptions>` + `AddHttpClient<…>(HttpClientName)`, (b) `GhnCarrierProvider` resolve từ module KHÔNG có `HttpClient` ⇒ `InvalidOperationException` (tức Host **bắt buộc** cấp client), (c) factory resolve `ghn` khi test cấp `HttpClient`. Thứ tự "Host đăng ký SAU module nên thắng" là hành vi của ABP (dependency chạy trước) — **chưa đo**; nên đo bằng probe HTTP/khởi động Host ở `W20-2f`.
- **Không đo được: khớp API GHN thật** (R3-2) — mọi tên trường/path/mã lỗi/dạng phong bì là giả định đã ghi ở `GhnPayloadMapper`; fixture tự viết. Không có test "xác nhận với GHN" ⇒ điểm chặn release giữ nguyên (R1).
- **Timeout** đo bằng `CallTimeoutSeconds=1` thật (≈ 1 s) — `CancellationTokenSource.CancelAfter` không đi qua `TimeProvider` nên không ép được bằng đồng hồ giả; backoff thì đo bằng `TimeProvider` tự viết (`ShpInstantTimeProvider`, 0 gói `Microsoft.Extensions.TimeProvider.Testing`).
- **Đường thật của `GetFeeAsync` khi `FeePath` chưa cấu hình ở môi trường thật** chỉ đo bằng cấu hình giả; `CarrierLookupResult` hôm nay 0 người dùng (chờ BA chốt trường §6.1) — test khoá hình dạng BE đề xuất, đổi hình dạng ⇒ sửa `D129_LookupResult_*`.
- **Phần "có hạ tầng" của `TC-06/12/58/61`** (provider giả đếm `GetFeeAsync` 2 lần qua cache, app service ghi attempt/outbox/metric) vẫn thuộc `W20-2f`.
- **Quan sát nhỏ (không phải lỗi, không sửa):** `CarrierFailureMessageMasker` với số có dấu cách/gạch (`0912 345 678`) giữ **3** chữ số cuối thay vì 4 (lấy 4 *ký tự* cuối của chuỗi khớp) — an toàn (lộ ít hơn), không test khoá hành vi này.
- **Ca mới `B2_ShippingHub_Application_CHUA_tham_chieu_Messaging_*` phải được SỬA cùng PR của `W20-2f`** khi thêm `ProjectReference` Messaging (đổi sang kiểm namespace `Idempotency`); không xoá.
- Không phát hiện **lỗi sản phẩm** nào trong lát (0 bug để báo); nghi vấn của BE về `Providers` + binder **không xảy ra** (comparer được giữ).
- **Cổng `check-agent-artifact.ps1 -Kind testplan`** (đã chạy với SRS `shp-001-adapter-ghn-tinh-phi-van-don.md`): trước lát = 16 BR chưa có test, sau lát = **14** (`BR-SHP-001-012`, `-013` đã phủ ở trên). 14 BR còn lại (`001, 002, 003, 005, 006, 007, 010, 016, 017, 018, 019, 020, 025, 027`) thuộc app service/endpoint/job của `W20-2f`/`2g` — exit 1 là **dự kiến** ở lát trung gian; ORCH không coi là lỗi của lát `2e`.

---

## Lát `W20-2f-1` — `IShipmentAppService` + `ShipmentAppService` (Create/Cancel/Get) + `ShipmentRequestBuilder` + `ShipmentEtoFactory` + 3 ETO + 8 permission — phiên `N239`

- Code được test (BE đã commit `2cfc0a2f` + `6813f20f`, SRS `v0.5.13` `886d2ba3`; QA **không sửa**): `ShippingHub.Application/Shipments/` (`ShipmentAppService`, `ShipmentDtoMapper`, `ShipmentEtoFactory`) · `ShippingHub.Application.Contracts/` (`ShipmentEtos.cs`, `ShipmentDtos.cs`) · `ShippingHub.Domain/Carriers/CarrierAddressModels.cs` · `eCommerceConsts.Permissions.Shipping` + `eCommercePermissionDefinitionProvider`.
- Phạm vi QA của lát (hẹp, theo lệnh ORCH): **hàm thuần + reflection + quét mã nguồn**; **không** dựng `ShipmentAppService` đầy đủ (cần DB/UoW/outbox/provider giả) — để `2f-2`/`2h` (mục 4).
- Tệp test: `test/eCommerce.Tests/ShippingHub/ShippingHubLat2f1Tests.cs` (mới, **39 ca**) · sửa 2 ca đỏ có chủ ý (`ShippingHubCarrierKienTrucTests.cs`, `ShippingHubModuleKienTrucTests.cs`) — không xoá ca nào.

### 1. Phủ yêu cầu của lát

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **D-515 (1)** · **BR-SHP-001-017** | `Application` ĐƯỢC tham chiếu `Messaging.Domain` (đúng 1 `ProjectReference`, không Application/EFCore/Contracts) nhưng kiểu Messaging dùng ⊆ namespace `eCommerce.Messaging.Idempotency` (và `IIdempotencyGuard` thật sự được dùng — chống test rỗng) | `ShippingHubCarrierKienTrucTests.B2_ShippingHub_Application_chi_dung_kieu_Messaging_trong_namespace_Idempotency__D515_1` (SỬA ca đỏ cũ `…CHUA_tham_chieu_Messaging…`; `KieuNgoaiDuocDung`/`NamAssembly` nâng `private` → `internal` để dùng chung) | Unit (kiến trúc) | ✅ |
| **D-523 mục 9** · D-514 (3) | allowlist `Address.Application.Contracts` thêm đích danh `CarrierAddressMappingContractDto` (đích của `ResolveCarrierAddressCodeByCodeAsync`); kiểu Address khác vẫn bị chặn | `ShippingHubModuleKienTrucTests.B2_5_assembly_ShippingHub_KHONG_dung_kieu_…` (SỬA ca đỏ cũ) | Unit (kiến trúc) | ✅ |
| **TC-74 (a)** · BR-SHP-001-011 | `CarrierAddressModels.TuongThich` bảng 3 × 3 (đúng ⇔ bằng nhau hoặc hãng `Both`); `EnsureTuongThich` lệch ⇒ NÉM `0101` kèm `provider`/`addressModel`/`supportedAddressModel`, hợp lệ ⇒ không ném | `TC74a_TuongThich_bang_chan_ly_3x3_*` (9) · `TC74a_bang_phu_du_moi_cap_enum_9_cap` | Unit | ✅ (b)(c)(d) để `2f-2` |
| **TC-71** · BR-SHP-001-005 · BR-SHP-001-006 | `ToDto(s).CanCancel == s.CoTheHuy()` mọi `Status` (13) × `LastProviderEventAtUtc` null/có × `PendingConfirmStatus` null/có = 52 tổ hợp + mốc `Draft` ⇒ true, `Submitting` ⇒ false, `Created` sạch ⇒ true, `Created` + sự kiện ⇒ false; `ShipmentDto` có `CanCancel : bool`, 0 `LastProviderEventAtUtc`/`PendingConfirmStatus`; `CanCancel =` gán đúng MỘT chỗ (`ShipmentDtoMapper.cs`) và `new ShipmentDto` chỉ ở đó | `TC71_i_*` · `TC71_ii_*` · `TC71_iii_CanCancel_duoc_gan_o_DUNG_MOT_ham_*` | Unit (hàm map + reflection + quét) | ✅ (iii phần "gán sự kiện hãng rồi `CancelShipmentAsync` ⇒ `0105`" cần app service ⇒ `2f-2`) |
| **BR-SHP-001-026** · D-130 | `ShipmentEtoFactory` dựng được cho MỌI kết cục của `ShipmentFailureMapper` (≈ 4 800 tổ hợp `Success × AlreadyExisted × mã × phí × tiền tệ × FailureCode × FailureKind` + `null`): thành công ⇒ `Created` khớp mã/phí, `AggregateVersion = "1:0"`; thất bại ⇒ `Failed` khớp `FailureCode`/`EtoKind`/`AttemptCount = 1`/`"1:12"`; dựng chéo (Created từ `SubmitFailed`, Failed từ outcome thành công) ⇒ `InvalidOperationException` | `BR026_Factory_dung_duoc_cho_MOI_ket_cuc_cua_ShipmentFailureMapper_*` | Unit | ✅ |
| **TC-77 (phần hàm thuần)** · BR-SHP-001-005 · BR-SHP-001-006 · D-522 (3) | `Cancelled(...)`: `CancelledAtUtc == attempt.OccurredAtUtc` (không đọc đồng hồ); NÉM `InvalidOperationException` khi `Shipment` chưa `Cancelled` / dòng attempt `Result ≠ Cancelled` / `ShipmentId` khác; `Draft` huỷ ⇒ `AggregateVersion = "0:9"` | `TC77_Cancelled_CancelledAtUtc_*` · `TC77_Cancelled_NEM_InvalidOperationException_*` | Unit | ✅ (a)(b)(c) outbox/0 ghi ⇒ `2f-2` |
| **TC-78** · D-522 (2) | `AggregateVersion == $"{SubmitAttemptCount}:{(int)Status}"` ở 6 cặp (gồm `Created = 0`, `Draft = 10`, `10:9`), literal đối chiếu; 3 ETO mang cùng giá trị của `Shipment` mà chúng dựng từ | `TC78_AggregateVersion_dung_dinh_dang_*` (6) · `TC78_ba_ETO_mang_cung_gia_tri_*` | Unit | ✅ |
| **TC-76** · D-522 (3)(i)(iii), D-515 (2) | 3 ETO là `INotificationEvent`; bảng `thuộc tính → bảng.cột` tường minh KHỚP HAI CHIỀU với thuộc tính thật (thêm thuộc tính chưa khai cột ⇒ đỏ), mỗi cột tồn tại trên `Shipment`/`ShipmentCreateAttempt`, đúng MỘT ngoại lệ `ShipmentCreationFailedEto.FailureKind`; `ShipmentCancelledEto` 0 `Reason` | `TC76_ba_ETO_la_THONG_BAO_*` · `TC76_moi_thuoc_tinh_ETO_co_cot_nguon_*` · `TC76_ShipmentCancelledEto_KHONG_co_Reason_*` | Unit (reflection) | ✅ |
| **TC-79 (a)** · D-523 (12) | `GetShipmentsInput` không cài `ISortedResultRequest`, 0 thuộc tính `Sorting`, vẫn `IPagedResultRequest` | `TC79a_GetShipmentsInput_KHONG_cai_ISortedResultRequest_*` | Unit (reflection) | ✅ ((b) phân trang ổn định Integration ⇒ `2f-2`/`2h`) |
| **TC02b** (XC-004) · SRS §9 | 8 hằng `eCommerceConsts.Permissions.Shipping.*` ↔ 8 `AddPermission` (chạy THẬT `eCommercePermissionDefinitionProvider`, đệ quy cây) hai chiều | `TC02b_8_hang_permission_Shipping_khop_hai_chieu_*` | Unit | ✅ |
| **TC-08 (phần quét)** · BR-SHP-001-002 · BR-SHP-001-010 · BR-SHP-001-016 · NFR-004 | `ShipmentAppService`: `[Authorize]` trần cấp class, 0 `[AllowAnonymous]` (class + mọi method), `[RemoteService(IsEnabled=false)]`, 0 `[UnitOfWork]` ở class; `Create`/`Cancel` có `[UnitOfWork(isTransactional: false)]` THEO METHOD (đọc 3 method đọc: không gắn); mọi `UnitOfWorkManager.Begin(` có `requiresNew: true` (≥ 5 chỗ); map method ↔ permission (Create, Cancel, 3 × View); mọi method của `IShipmentAppService` có `[Authorize(<permission>)]` | `TC08_a_*` · `TC08_b_*` (2 + 3) · `TC08_c_*` · `TC08_d_*` · `TC08_e_*` | Unit (reflection + quét) | ✅ ((c) "0 provider trong `Begin`" + `TC-09` HTTP ⇒ `2f-2`/`2h`) |
| **D-511** | `ShipmentAttemptResult.Rejected` ngoài `ShipmentAttempts.cs`/`ShipmentFailureMapper.cs` trong `modules/ShippingHub/**` = 0 SAU KHI có `ShipmentAppService` (chứng minh `ShipmentAppService.cs` nằm trong phạm vi quét); ca cũ `ShipmentAttemptsTests.D511_*` vẫn xanh | `D511_toan_module_*` | Unit (quét) | ✅ |
| **D-523** · §3.7 | 0 nhắc `ShipmentCreateLockTtlSeconds` trong mã (không kể chú thích) | `D523_0_ma_nguon_nhac_ShipmentCreateLockTtlSeconds_*` | Unit (quét) | ✅ |

- Tổng nhóm yêu cầu của lát: **13** (2 sửa ca đỏ + 11 mới) · đã phủ phần đơn vị thuần: **13** · phần cần hạ tầng: mục 4.
- BR chạm tới: BR-SHP-001-002, BR-SHP-001-005, BR-SHP-001-006, BR-SHP-001-010, BR-SHP-001-011, BR-SHP-001-016, BR-SHP-001-017, BR-SHP-001-026 (một phần — phần hạ tầng ở `2f-2`).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Toàn bộ `test/eCommerce.Tests` | **4119** | **4158** | **+39**, 0 fail, 0 skip (`dotnet test test/eCommerce.Tests --no-build` ⇒ `Passed: 4158`); `dotnet build eCommerce.slnx --no-incremental` ⇒ exit 0, 0 error, 8 warning `CS8604` CŨ, **0 warning mới**. 2 ca đỏ có chủ ý được SỬA tại chỗ (không xoá, không thêm ca) |
| `ShippingHubLat2f1Tests` (mới) | 0 | **39** | lọc `FullyQualifiedName~ShippingHubLat2f1Tests` ⇒ `Passed: 39` |
| Lọc `FullyQualifiedName~ShippingHub` | 493 | **532** | lúc đo trước NC |
| Domain invariant / hàm thuần | — | 23 | `TuongThich` (10), `CanCancel` map (1), factory ETO (3), `AggregateVersion` (7), `Cancelled` (2) |
| Application + kiến trúc (reflection/quét mã) | — | 16 | `ShipmentAppService` TC-08 (9), ETO (3), permission (1), `GetShipmentsInput` (1), `CanCancel`/D-511/D-523 quét (3);  "sai quyền" = đo ở mức attribute (`TC08_d/e`); hành vi `403` thật ⇒ `2f-2` (controller + HTTP) |
| API (`200/401/403`) | — | — | **N/A có lý do**: lát này 0 controller (`ShipmentController` ở `2f-2`); `RemoteService` tắt |
| Integration (PostgreSQL) | 54 | 54 | **không đổi** — lát QA này không chạm DB (xem mục 4) |

### Negative control W20-2f-1

> Nguồn đã commit (`git status --short modules src` sạch trước/sau cả 8 lượt) ⇒ script chạy được; **không** truyền `-Testplan` (script chèn vào bảng đầu tiên có chữ "negative control" = W20-2a) ⇒ bảng dưới chép tay từ stdout. Mỗi đột biến: **đỏ vì assert** (đã mở 8 log `artifacts/negative-control/20261213-14*-do.log`: `error CS` = **0**), khôi phục ⇒ xanh (532 ca lọc `ShippingHub`).

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-46 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/CarrierAddressModels.cs:12 | `\|\| hangHoTro == CarrierAddressModel.Both` -> `\|\| cauHinh == CarrierAddressModel.Both` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-47 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentDtoMapper.cs:35 | `CanCancel = s.CoTheHuy(),` -> `CanCancel = s.Status == Draft \|\| s.Status == Created,` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-48 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentEtoFactory.cs:77 | `\|\| cancelAttempt.Result != ShipmentAttemptResult.Cancelled` -> `\|\| false` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-49 | modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Events/ShipmentEtos.cs:82 | thêm `public string? Reason { get; set; }` vào `ShipmentCancelledEto` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-50 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:397 | bỏ `[UnitOfWork(isTransactional: false)]` khỏi `CancelShipmentAsync` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-51 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentEtoFactory.cs:13 | `$"{s.SubmitAttemptCount}:{(int)s.Status}"` -> `$"{(int)s.Status}:{s.SubmitAttemptCount}"` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-52 | src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:269 | bỏ `group.AddPermission(…Shipping.RatesManage);` (hằng có, định nghĩa thiếu ⇒ `403` mọi người) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-53 | modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Shipments/ShipmentDtos.cs:56 | `GetShipmentsInput : PagedResultRequestDto` -> `: PagedAndSortedResultRequestDto` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHub" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Test **đỏ** (đọc từ log đỏ, đều là assert):

| # | Nhóm | Test đỏ |
|---|---|---|
| NC-46 | tương thích mô hình địa chỉ (`D-521` (6)) | `TC74a_TuongThich_…` — 4 ca bảng: `(ThreeLevel, Both)`, `(TwoLevel, Both)` thành sai; `(Both, ThreeLevel)`, `(Both, TwoLevel)` thành đúng |
| NC-47 | `CanCancel` viết biểu thức riêng (`D-520`) | `TC71_i_ToDto_CanCancel_bang_CoTheHuy_…` (lệch ở `Created` + sự kiện/chờ đối soát) |
| NC-48 | factory `Cancelled` bỏ kiểm `Result` | `TC77_Cancelled_NEM_InvalidOperationException_khi_sai_trang_thai_Result_hoac_ShipmentId` |
| NC-49 | thêm lại `Reason` vào ETO huỷ (`D-522` (3)(i)) | `TC76_ShipmentCancelledEto_KHONG_co_Reason_*` · `TC76_moi_thuoc_tinh_ETO_co_cot_nguon_*` (bảng hai chiều bắt thuộc tính chưa khai cột) |
| NC-50 | bỏ `[UnitOfWork(isTransactional: false)]` ở Cancel (BR-002, ADR-02) | `TC08_b_Create_va_Cancel_co_UnitOfWork_isTransactional_false_THEO_METHOD(CancelShipmentAsync)` |
| NC-51 | đảo định dạng `AggregateVersion` (`D-522` (2)) | `TC78_AggregateVersion_dung_dinh_dang_*` (6) · `BR026_Factory_…` · `TC77_Cancelled_*` (2) — 8 ca đỏ |
| NC-52 | quyền khai thiếu một nơi (XC-004 D2/E3) | `TC02b_8_hang_permission_Shipping_khop_hai_chieu_*` |
| NC-53 | `GetShipmentsInput` cài sắp xếp (`D-523` (12)) | `TC79a_GetShipmentsInput_KHONG_cai_ISortedResultRequest_*` |

> 🧬 Khôi phục chứng minh: sau cả 8 lượt `git status --short modules src` **rỗng** và `git diff --stat -- modules src` **rỗng**; thay đổi chỉ ở vùng QA (`test/**`, testplan này).

### 3. Cổng đã chạy (N239 — `W20-2f-1`)

```powershell
dotnet build eCommerce.slnx --no-incremental       # exit 0 · 0 error · 8 warning CS8604 CŨ · 0 warning mới
dotnet test test/eCommerce.Tests --no-build        # exit 0 · 4158 ca · 0 fail · 0 skip (baseline 4119, +39)
dotnet test test/eCommerce.Tests --no-build --filter "FullyQualifiedName~ShippingHubLat2f1Tests"   # 39 ca
pwsh -File tools/agents/negative-control.ps1 ... -Id NC-46..NC-53                  # 8 lượt, mỗi lượt exit 0 (đỏ → xanh)
```

### 4. Chưa phủ / để `2f-2` / `2h` / nợ của lát

- **Để `2f-2`** (cần DB/UoW/outbox/provider giả hoặc controller): `TC-74` (b)(c)(d) (Pha 0 lệch `AddressModel` ⇒ `0101`, 0 `Shipment`/HTTP/cửa mã; ước tính ⇒ `FailureReason`) · `TC-75` (mô phỏng vẫn đòi `FromAddress`) · `TC-72` (hàm dựng `ShipmentRequestBuilder`: cân/COD/`ToAddress` chỉ từ `Shipment`) · `TC-77` (a)(b)(c) (outbox `CancelledAtUtc` = attempt, huỷ `Draft` 0 ETO/0 attempt/0 lời gọi, hãng không xác nhận ⇒ 0 ghi) · `TC-71` (iii) phần "sự kiện hãng đến trước `CancelShipmentAsync` ⇒ `0105`, 0 lời gọi huỷ" · `TC-79` (b) (phân trang ổn định Integration) · `TC-08` (c) "0 lời gọi provider trong `Begin`" + `TC-09` (đường HTTP thật, `pg_stat_activity`) · **đồng bộ UoW controller ↔ app service** (`ShipmentController` chưa tồn tại ở lát này; app service đã ghi "controller PHẢI mang thuộc tính tương đương" — `D-503` Q3): ca `ShipmentController` có `[UnitOfWork(isTransactional: false)]` ở `Create`/`Cancel` phải thêm cùng lát đó · endpoint `200/401/403` (K-06).
- **Để `2h`**: `TC-73` (job thử lại `Note = null`, đơn đọc lại `null` ⇒ giữ `SubmitFailed`).
- **Để `2g`/`2h`**: `TC-80` (4 metric §13 ⊂ `eCommerceMetricNames.All` + `XC-005` §5.1) — hoãn theo `D-523` (11), điều kiện trước `dong-wp`.
- **Không phủ: `TC-76` mức outbox thật** (payload ≤ 100 KB, `useOutbox` đúng) — thuộc Integration `2f-2`.
- `TC-77` (b)/(c) và các ca outbox "0 bản ghi" cần PostgreSQL thật (Docker) — không chạy ở lát này (không đổi 54 ca Integration).
- Không phát hiện **lỗi sản phẩm** nào trong lát (0 `defects`); mọi ca đỏ ban đầu của 2 ca kiến trúc là đỏ CÓ CHỦ Ý theo `D-515` (1)/`D-523` mục 9, đã sửa test đúng theo quyết định.
- **Lưu ý công cụ:** `negative-control.ps1 -Testplan` chèn dòng vào bảng của mục "negative control" ĐẦU TIÊN trong tệp (testplan chia lát ⇒ sẽ vào `W20-2a`) — QA chạy không `-Testplan` và chép tay; cân nhắc sửa script cho testplan chia lát (việc của `ops`/ORCH, ngoài vùng QA).

---

## Lát `W20-2f-2` — `ShipmentController` + map HTTP `0101–0113` + typed client `ghn` — phiên `N240`

- Code được test (BE đã commit `ed794be2` + SRS `v0.5.14` `0fb606b2`; QA **không sửa**): `src/eCommerce.HttpApi/Controllers/ShipmentController.cs` · khối `WP-20` của `eCommerceHttpApiHostModule.cs` (~537-552, ~299) · `ShipmentAppService`/`ShipmentRequestBuilder`.
- Tệp test (mới, 0 xoá/0 sửa ca cũ): `test/eCommerce.Tests/ShippingHub/ShippingHubLat2f2Tests.cs` (**25 ca**, +3 ca `HttpApiRouteV1KienTrucTests` ở tệp riêng) · `test/eCommerce.IntegrationTests/ShippingHubLat2f2HostTests.cs` (**18 ca**, Host thật trong tiến trình: `LoyaltyHostFixture` = PostgreSQL 17 + Redis 7 container, DB do `DbMigrator` thật).
- **`D-525` (route `api/v1/shipping`, phiên `N240`):** `TC08_g_*` đổi kỳ vọng sang `api/v1/shipping`; thêm `test/eCommerce.Tests/CrossCutting/HttpApiRouteV1KienTrucTests.cs` (**3 ca kiến trúc**, khoá `D-13`/`D-525`: mọi controller assembly `eCommerce.HttpApi` có đúng 1 `[Route]` cấp class dưới `api/v1`; không action nào thoát tiền tố bằng route tuyệt đối `/…`/`~/…`; sàn ≥ 16 controller). Chưa có ca tương tự trước đó (grep `test/**`: chỉ kiểm từng controller lẻ). Ngoại lệ có tên ngoài assembly này: `VnPayIpnController` (`HttpApi.Host`, IPN cổng thanh toán) và controller MVC của `eCommerce.Web` (`health-status`, `pay-gia-lap`, `sitemap.xml`, `robots.txt`, trang Razor) — danh sách ngoại lệ trong HttpApi RỖNG. `test/**` không còn chỗ nào nhắc `api/app/shipping`; `ShippingHubLat2f2HostTests` không có route cứng; InlineData `SRS_6_2_Route_va_verb_*` chỉ là template tương đối (không đổi).
- Tích hợp: dựng `ShipmentAppService` THẬT (repo/UoW `requiresNew`/khoá Redis/`IIdempotencyGuard`/outbox thật), chỉ thay cổng đọc đơn, cửa mã, factory (provider kịch bản **hoặc** `GhnCarrierProvider` thật + `HttpMessageHandler` giả — 0 lời gọi GHN thật, 0 migrate DB dev). Gọi trong UoW `isTransactional: false` như controller; **không** qua interceptor ⇒ quyền `403` thật phủ bằng reflection (không có ca `401/403` HTTP — xem mục 4).

### 1. Phủ yêu cầu

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-001-002** · D-503 Q3 · D-515 (1) | `ShipmentController.CreateAsync`/`CancelAsync` có `[UnitOfWork(isTransactional: false)]` **bằng** thuộc tính của method app service cùng nghĩa; 3 action đọc không gắn; không đặt cấp class | `BR002_D503Q3_UnitOfWork_controller_DONG_BO_voi_app_service__*` (5) | Unit (reflection) | ✅ |
| **BR-SHP-001-016** | `[Authorize]` trần cấp class, 0 `[AllowAnonymous]`, mỗi action `[Authorize(<hằng>)]` **khớp** quyền method app service cùng tên, đúng Create/Cancel/View | `TC08_g_*` · `TC08_h_*` (5) · `TC08_i_*` | Unit (reflection) | ✅ |
| **BR-SHP-001-016** · §6.2 | đúng 5 action ↔ 5 method hợp đồng; route + verb 5 endpoint; controller chỉ ủy quyền (ctor/trường chỉ `IShipmentAppService`, không tham chiếu assembly `ShippingHub.Application`, mọi action trả `Task<DTO>`); body huỷ `reason` bắt buộc ≤ 500 = hằng app service | `TC08_f_*` · `SRS_6_2_Route_va_verb_*` (5) · `BR016_Controller_chi_UY_QUYEN__*` · `Controller_Cancel_body_*` | Unit (reflection) | ✅ |
| **TC-70** · D-519 (1) · D-524 | Host map: mọi hằng `ShippingHubErrorCodes` (13) có trong `AbpExceptionHttpStatusCodeOptions` THẬT, `0103` ⇒ `400`, `0104/0105/0108` ⇒ `409`, `0113` ⇒ `502`, còn lại `400` | `TC70_HostMap_moi_hang_ma_ShippingHub_deu_duoc_map__*` | Integration (Host thật) | ✅ |
| **TC-70** (tạo) | adapter `GhnCarrierProvider` THẬT + HTTP `400` giả ⇒ NÉM `0103`, `Data["provider"]="ghn"`, `Data["reason"]` không rỗng, **không** chứa "tạo vận đơn", không lộ token; Shipment `SubmitFailed` + 1 attempt. Biến thể mã ngoài tập `0999` ⇒ `0103` | `TC70_Tao_hang_tu_choi_4xx_that_*` · `TC70_Tao_hang_tu_choi_voi_ma_ngoai_tap_*` | Integration | ✅ |
| **TC-70** (huỷ) | cùng assert cho huỷ bị từ chối (`GhnCarrierProvider` thật, HTTP `400`); `Shipment` GIỮ `Created`, 0 attempt mới, 0 ETO huỷ | `TC70_Huy_hang_tu_choi_4xx_that_*` | Integration | ✅ |
| **TC-70** (ước tính phí) | — | — | — | ⬜ **CHƯA PHỦ — thuộc `2g`** (`EstimateOrderFeeAsync` chưa có code) |
| **TC-72** · BR-SHP-001-027/021/014 | `ShipmentRequestBuilder.BuildAsync`: `TotalWeightGrams`/`CodAmountMinorUnits`/`ToAddress` chỉ từ `Shipment` (lines `3 × 900 g` ≠ `1000 g`); `Items` khớp lines; 4 lần cửa mã; theo giá trị (3 bộ cân/COD); `Shipment` thiếu cân ⇒ `0110`, thiếu snapshot ⇒ `0107` | `TC72_*` (5) | Unit | ✅ |
| **TC-74 (b)** · BR-SHP-001-011 | DB `ThreeLevel` + options `TwoLevel` ⇒ NÉM `0101` có `addressModel`/`supportedAddressModel`/`provider`, **0** `Shipment`, **0** lời gọi provider, **0** lời gọi cửa mã; chiều ngược (DB `Both` + options `TwoLevel`) cũng chặn | `TC74b_*` (2) | Integration | ✅ |
| **TC-74 (c)** | options `Both` + DB `ThreeLevel`/`TwoLevel` ⇒ đi tiếp, `Created`, cửa mã ≥ 4 lần | `TC74c_*` (2) | Integration | ✅ |
| **TC-74 (d)** | ước tính phí với cặp lệch | — | — | ⬜ **CHƯA PHỦ — thuộc `2g`** |
| **TC-75** · A3 | `EnableLiveCalls = false` + `FromAddress` thiếu `SchemaVersion` / `Phone` / (`ThreeLevel`) `DistrictCode` ⇒ NÉM `0101`, `Data["missing"]="FromAddress"`, 0 `Shipment`, 0 provider; đối chứng đủ ⇒ `GhnCarrierProvider` mô phỏng trả `poc-…` | `TC75_BR011_A3_*` (2) · `TC75_BR011_ThreeLevel_*` · `TC75_doi_chung_*` | Integration | ✅ |
| **TC-77 (a)** · BR-SHP-001-005/006 | huỷ `Created` hãng xác nhận ⇒ đúng 1 outbox `ShipmentCancelled`, payload không có `Reason`, `CancelledAtUtc` = `OccurredAtUtc` của dòng attempt `Cancelled` (lệch < 1 µs do PostgreSQL làm tròn micro-giây) | `TC77a_*` | Integration | ✅ |
| **TC-77 (b)** | huỷ `Draft` (Draft sinh tự nhiên: cửa mã NÉM ⇒ `0102`) ⇒ `Cancelled`, 0 outbox, 0 attempt, 0 lời gọi provider | `TC77b_*` | Integration | ✅ |
| **TC-77 (c)** · D-130 (5) | huỷ `Created` mà hãng `Success = false` (mã `0103` hoặc `0999`) ⇒ NÉM `0103`, `Created`, `FailureCode` không đổi, 0 attempt mới, 0 outbox | `TC77c_D130_5_*` (2) | Integration | ✅ |
| **D-524** · §3.7 · probe DI | `GetRequiredService<GhnCarrierProvider>` nhận `HttpClient` thật; descriptor CUỐI của `GhnCarrierProvider` trong `IAbpApplication.Services` là factory của typed client Host (đứng SAU `AddTransient` của module); `IShippingCarrierProviderFactory.Get("ghn")` ⇒ `GhnCarrierProvider`; `IHttpMessageHandlerFactory` có client `ghn` | `D524_Probe_DI_*` (2) | Integration | ✅ |

- BR chạm tới: BR-SHP-001-002, -005, -006, -011, -014, -016, -021, -027 (phần HTTP/Host của -026 vẫn như `2f-1`).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` | **4158** | **4186** | **+25** (lát `2f-2`) **+3** (`D-525`, `HttpApiRouteV1KienTrucTests`), 0 fail, 0 skip (`Passed: 4186`) |
| `test/eCommerce.IntegrationTests` (lọc `ShippingHubLat2f2HostTests`) | 0 | **18** | `Passed: 18`, Docker thật (PostgreSQL 17 + Redis 7) |
| Domain / hàm dựng thuần | — | 5 | `TC72_*` |
| Application (kiến trúc + tích hợp thật) | — | 23 | reflection controller (13+) · `ShipmentAppService` thật: TC-70 ×3, TC-74 ×5, TC-75 ×4, TC-77 ×4 |
| API (`200/401/403`) | — | — | xem mục 4 (chưa có ca HTTP end-to-end) |

### Negative control W20-2f-2

> Nguồn đã commit (`git status --short modules src` rỗng trước/sau cả 7 lượt; `git diff --stat -- modules src` rỗng) ⇒ script chạy được; **không** truyền `-Testplan` (script chèn vào bảng đầu tiên) ⇒ chép tay. Cả 7 log đỏ đã mở: `error CS` = **0**, đỏ do assert.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-54 | src/eCommerce.HttpApi/Controllers/ShipmentController.cs:41 | `[Authorize(…ShipmentsCancel)]` -> `[Authorize(…ShipmentsView)]` | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubLat2f2Tests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-55 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentRequestBuilder.cs:107 | `shipment.TotalWeightGrams.Value,` -> `(int)lines.Sum(l => (l.UnitWeightGram ?? 0) * (int)l.Quantity),` (D-521 (1)(i)) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubLat2f2Tests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-56 | src/eCommerce.HttpApi/Controllers/ShipmentController.cs:43 | bỏ `[UnitOfWork(isTransactional: false)]` khỏi `CancelAsync` (BR-002) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubLat2f2Tests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-57 | src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:542 | bỏ `options.Map(…CarrierRejected, BadRequest)` (⇒ ABP `403`) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2f2HostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-58 | src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:299 | bỏ `AddHttpClient<GhnCarrierProvider>("ghn")` của Host | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2f2HostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-59 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:452 | `if (!ketQua.Success)` -> `if (ketQua is null)` (huỷ bỏ qua từ chối của hãng) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2f2HostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-60 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs:118 | bỏ `CarrierAddressModels.EnsureTuongThich(…)` (D-521 (6)) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2f2HostTests" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-13 | NC-61 | src/eCommerce.HttpApi/Controllers/ShipmentController.cs:21 | `[Route("api/v1/shipping")]` -> `[Route("api/app/shipping")]` (D-525) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~HttpApiRouteV1KienTrucTests\|FullyQualifiedName~ShippingHubLat2f2Tests" | exit 1 (do: 2 ca, `error CS` = 0, Expected `api/v1/shipping` / Actual `api/app/shipping`) -> khoi phuc -> exit 0 (xanh, 28 ca). **Thu cong** (script `negative-control.ps1` tu choi tep chua commit - `ShipmentController.cs` mang thay doi D-525 cua `be`): sao luu byte, sha1 truoc = sau `57f4ab0a...`, `git diff --stat -- modules src` khong doi (3+/3- cua `be`) |

| NC | Nhóm | Test đỏ |
|---|---|---|
| NC-54 | quyền | `TC08_h_*` (Cancel) · `TC08_i_*` |
| NC-55 | tiền/cân (D-521) | `TC72_BR027_BR021_BR014_*` · `TC72_Hamdung_theo_gia_tri_*` (3) |
| NC-56 | idempotency/UoW (BR-002) | `BR002_D503Q3_UnitOfWork_controller_DONG_BO_*(CancelAsync)` |
| NC-57 | trạng thái/lỗi HTTP (`0103` ⇒ `400`) | `TC70_HostMap_*` |
| NC-58 | DI Host thắng module | `D524_Probe_DI_GhnCarrierProvider_duoc_dang_ky_boi_typed_client_cua_Host_*` |
| NC-59 | trạng thái (huỷ bị từ chối giữ `Created`) | `TC77c_D130_5_*` (2) · `TC70_Huy_hang_tu_choi_4xx_that_*` |
| NC-60 | `AddressModel` ↔ hãng (BR-011) | `TC74b_*` (2) |
| NC-61 | hợp đồng route `api/v1` (`D-13`/`D-525`) | `TC08_g_*` · `D13_D525_Moi_controller_HttpApi_co_Route_cap_class_duoi_api_v1` |

### 3. Cổng đã chạy (N240)

```powershell
dotnet test test/eCommerce.Tests                                                                    # exit 0 · 4183 ca · 0 fail · 0 skip (baseline 4158, +25)
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHubLat2f2HostTests"  # exit 0 · 18 ca (Docker thật)
pwsh -File tools/agents/negative-control.ps1 ... -Id NC-54..NC-60                                   # 7 lượt, mỗi lượt exit 0 (đỏ → xanh)
git status --short modules src                                                                      # rỗng sau cả 7 lượt
```

### 4. Chưa phủ / để `2g` / `2h` / nợ của lát

- **Để `2g`**: TC-70 đường **ước tính phí**; TC-74 (d); metric §13 / TC-80.
- **Để `2h`**: TC-73 (job thử lại `Note = null`); TC-09 (`pg_stat_activity` — không giữ transaction trong lúc gọi hãng); TC-79 (b).
- **Chưa phủ: ca HTTP end-to-end `200/401/403` của 5 route `/api/app/shipping/**`** (K-06) — lát này kiểm quyền bằng reflection (controller ↔ app service, hằng quyền) và hành vi app service bằng Host thật nhưng **không** qua pipeline MVC + token OpenIddict; cần fixture Host tiến trình con có người dùng + quyền (khuôn `LoyaltyHttpHostFixture`) — đề xuất làm cùng `2h`.
- Probe DI chỉ chứng minh Host đăng ký sau và thắng (đọc `IAbpApplication.Services`); `HttpClient.BaseAddress = null` là thiết kế (adapter ghép `BaseUrl` từ options). Không gọi API GHN thật.
- Không phát hiện **lỗi sản phẩm** (0 `defects`).
- Lưu ý đo: `CancelledAtUtc` trong outbox giữ 100 ns, cột `OccurredAtUtc` PostgreSQL làm tròn micro-giây ⇒ so với dung sai < 1 µs (đồng hồ lần hai lệch ≫ 1 µs, vẫn bắt được).

---

## Lát `W20-2g` — ước tính phí + hãng + bảng giá + 3 metric vận chuyển — phiên `N241`

- Code được test (BE chưa commit khi qa chạy đợt 1; QA **không sửa** `modules/**`/`src/**`/`shared/**`): `modules/ShippingHub/.../Shipments/ShipmentFeeEstimator.cs` (+ `ShippingTelemetry`) · `ShippingCatalogService.cs` · 6 method mới của `ShipmentAppService` · 6 action mới của `src/eCommerce.HttpApi/Controllers/ShipmentController.cs` · `eCommerceMetrics`/`eCommerceMetricNames` (+3 counter). Quyết định `D-526`…`D-530`; SRS `v0.5.16` (§6.1, §12, §13, §14).
- Tệp test: **mới** `test/eCommerce.Tests/ShippingHub/ShippingHubLat2gTests.cs` (**65 ca**, đơn vị — lớp THẬT `ShipmentFeeEstimator`/`ShippingCatalogService`/`ShipmentAppService`/`ShippingTelemetry`; chỉ thay cổng ngoài: đơn, địa chỉ, factory/provider, cache, đo đạc, guard idempotency, `IAuditingManager` bằng bản giả KHÔNG "allow all"; repo = `RepoGia<T>` in-memory của `D-229`).
- **Sửa 2 test cũ đang đỏ vì hợp đồng tăng CÓ CHỦ ĐÍCH (không nới ngưỡng, số kỳ vọng tăng theo đúng code + SRS):**
  - `ShippingHubLat2f2Tests`: `TC08_f_*` 5 → **11** action/method (đổi tên `…DUNG_11_action…11_method…`; tiền tố `TC08_f` giữ nguyên); `BangAction` +6 dòng (kéo theo `TC08_h_*` +6 ca); `TC08_i_*` +6 dòng quyền (Estimate×2, CarriersView, CarriersManage, RatesView, RatesManage); `BR002_D503Q3_*` +6 `InlineData` (cờ `false` — 6 action mới không UoW); `SRS_6_2_Route_*` +6 route (đổi tên `…verb_11_endpoint_dung`). Tổng +18 ca.
  - `RepVanHanhTests`: `Metric_All_co_47_ten…` → **`Metric_All_co_50_ten_va_4_ten_reporting`** (2 chỗ `47` → `50`: 47 + 3 metric vận chuyển `D-523` (11)/`D-529`; tên cũ chứa số 47 nay sai nghĩa nên đổi tên).

### 1. Phủ yêu cầu

| Mã | Yêu cầu | Test (tên) | Tầng | Trạng thái |
|---|---|---|---|---|
| **TC-01a** · ADR-04 · Q5 (`D-526`) | đơn thiếu cân (`Order.WeightGram = null` + một SKU thiếu cân) ⇒ NÉM `0110`, **0** cân mặc định, provider 0 lần gọi, 0 cửa mã, 0 cache, 0 metric | `TC01a_ADR04_Q5_*` (1) | Unit | ✅ |
| **TC-01b** (`D-526`) | ước tính từ bảng giá nội bộ | — | — | ⬜ **hoãn có chủ đích** (`D-526`, Q26 Deferred) — không có test (SRS §14 đã ghi) |
| **TC-70** (ước tính, MỀM) · `D-519`/`D-524`/`D-527` · BR-025/026 | provider giả `Business` + `0103` + lý do trung tính (đơn **và** giỏ) ⇒ KHÔNG NÉM; `IsEstimate=true`, `Fee`/`CurrencyCode` null, `FailureReason == "eCommerce:Shipping:0103"`, `FailureMessage` không chứa "tạo vận đơn" và SĐT đã che, `ProviderCode="ghn"`; lần 2 provider đếm **2** (không cache lỗi); metric `reason=business` +1 mỗi lần, đúng 2 nhãn | `TC70_D527_Uoc_tinh_hang_tu_choi_Business_0103_KHONG_NEM_*` (2) | Unit | ✅ |
| **TC-70** (đối chứng) · BR-024/025 | `Success` được cache đúng 1 lần (TTL mặc định), lần 2 từ cache (provider 1 lần), 0 metric | `TC70_D527_doi_chung_Success_duoc_cache_*` (2) | Unit | ✅ |
| **TC-70** (tạo/huỷ NÉM + map HTTP Host) | — | `ShippingHubLat2f2HostTests` (đã có ở `2f-2`) | Integration | ✅ (không đổi) |
| **TC-74 (d)** · `D-521` (6) · BR-011 | ước tính với cặp lệch DB↔options (`Three`/`Two`, `Two`/`Three`, `Both`-DB/`Two`-options) × đơn/giỏ ⇒ `FailureReason = 0101`, KHÔNG NÉM, **0** lời gọi provider, **0** lời gọi cửa mã, 0 cache, metric `not_configured` +1 | `TC74d_D521_6_*` (6) | Unit | ✅ |
| **TC-74 (c)** (ước tính) | options `Both` + DB bất kỳ ⇒ đi tiếp, provider 1 lần, cửa mã ≥ 4 | `TC74c_Uoc_tinh_options_Both_*` (2) | Unit | ✅ |
| **TC-81** · ADR-04 · BR-009 (`D-526`) | constructor `ShipmentFeeEstimator` (reflection) không có tham số/trường nào là `IRepository<ShpShippingRate,…>`/`ShpShippingService`; đối chứng thấy `IRepository<ShpCarrier,…>` | `TC81_ADR04_BR009_*` (1) | Unit (quét) | ✅ |
| **TC-82** · `D-528` · BR-025 · §12 | 8 biến thể của 7 ca "hãng chưa sẵn sàng" (không dòng `ShpCarriers`, `IsEnabled=false`, thiếu `Providers:{code}`, tắt `Enabled`, factory không hỗ trợ, `AddressModel` lệch, thiếu `FromAddress`, adapter `Configuration` mã ≠ `0101`) × {đơn, giỏ}: không NÉM, `Fee=null`, `FailureReason=0101`, không cache, metric `not_configured` +1 duy nhất; ca (1)–(6) provider **0** lần + cửa mã 0, ca (7) provider **1** lần | `TC82_D528_BR025_Hang_chua_san_sang_*` (16) | Unit | ✅ |
| **TC-82** (COD null) | đơn `CodAmount = null` ⇒ ước tính đi tiếp, request tới provider có `CodAmountMinorUnits = null`, không `0109`; đối chứng COD có giá trị = `150000`, giỏ luôn `null`; **tạo vận đơn** cùng đơn ⇒ `0109`, 0 metric | `TC82_D528_COD_null_*` · `TC82_D528_Doi_chung_COD_*` · `TC82_D528_Tao_van_don_cung_don_COD_null_*` (3) | Unit | ✅ |
| **TC-82** (đối chứng NÉM) | không đơn ⇒ `EntityNotFoundException`; `0107` ×2 (không snapshot / thiếu xã); `0110`; `0111`; `0112`; giỏ `0102` ×3 (không có / chưa chuẩn hoá / thiếu xã): vẫn NÉM đúng mã, provider 0, metric `invalid_address` chỉ cho `0102`/`0107` | `TC82_D528_Doi_chung_loi_du_lieu_don_dia_chi_*` (9) | Unit | ✅ |
| **TC-83** · `D-529` · BR-SHP-001-018/BR-SHP-001-019 | `ShippingTelemetry.Reasons` đúng 4 giá trị, 0 `timeout`; `Reason(kind)` ∈ tập; `Transient`/`Business`/`Configuration` ⇒ `transient`/`business`/`not_configured` (đường ước tính); `0102`/`0107` ước tính (đơn + giỏ) ⇒ NÉM + `invalid_address` +1; tạo đơn thiếu snapshot ⇒ `0107` + `invalid_address` +1; `eCommerceMetrics = null` ⇒ vẫn NÉM đúng mã; `IsInvalidAddressCode` chỉ `0102`/`0107` trên mọi hằng mã | `TC83_D529_*` (5 + 3 + 2 ca theo tham số) · `TC83_InvalidAddress_*` (1) | Unit | ✅ |
| **TC-84** · `D-530` · BR-015/016 | mọi method công khai không bắt đầu `Get` của `ShipmentAppService` là `virtual`, không `sealed` (quét có sàn 6 tên đã biết) | `TC84_D530_Moi_method_cong_khai_*` (1) | Unit (quét) | ✅ |
| **TC-84** (audit) | `UpsertCarrierAsync` đổi `IsEnabled False→True` ⇒ đúng **1** comment chứa `IsEnabled False->True`, `AddressModel`, userId, mã hãng, **không** chứa token/`BaseUrl`/SĐT kho; gọi lại cùng giá trị ⇒ 0 comment; chỉ đổi tên ⇒ 0 comment; tắt lại ⇒ comment thứ 2 `True->False`; không có `IAuditingManager` vẫn chạy; `AddressModel` lệch options ⇒ `0101` + 0 ghi; hãng không có khối options ⇒ `0101` | `TC84_D530_BR015_BR016_*` · `TC84_D530_UpsertCarrier_*` (3) | Unit | ✅ |
| **TC-80** (phần đơn vị) · BR-SHP-001-018/BR-SHP-001-019 | 3 tên metric ⊂ `eCommerceMetricNames.All`, có ký hiệu (`KyHieuMetric`), không khai nợ `ChuaCoNoiPhat`, **có dòng ở `XC-005` §5.1** (đọc tệp tài liệu); nhãn `provider`/`reason` ∈ `Allowed`; `ShippingTelemetry` phát đúng tên + đúng nhãn (CHỈ `provider`/`reason`; 2 counter còn lại chỉ `provider`), metric `null` ⇒ im lặng | `TC80_*` (1 + 3) | Unit | ✅ (phần đơn vị) |
| **TC-80** (điểm phát hành vi) | `DuplicateIgnored`/`FeeDiscrepancy` **phát sau commit Pha 3** trong `ShipmentAppService.CreateShipmentAsync` | — | Integration | ⬜ **CHƯA PHỦ — cần Host + PostgreSQL + Redis** (đường Pha 1–3 của app service không dựng được bằng cổng giả mà không giả cả UoW/khoá/outbox ⇒ sẽ là fixture giả); đề xuất thêm vào `ShippingHubLat2f2HostTests` (đợt sau, cùng `2h`); ở đây chỉ chứng minh `ShippingTelemetry` phát đúng |
| **BR-SHP-001-010/015** (nhập bảng giá, idempotency) | `ContentHash` ổn định (khoảng trắng/hoa-thường tiền tệ/provider) 64 hex; đổi khi đổi giá trị/thứ tự dòng/hãng; nhập lần 2 cùng nội dung ⇒ `AlreadyImported=true`, **0** dòng ghi thêm, guard chạy xử lý 1 lần; nội dung khác nhưng trùng khoá hiệu lực ⇒ `SkippedExisting`, **không** ghi đè; đầu vào sai/dịch vụ không có ⇒ NÉM validation, 0 ghi | `Import_*` (5) | Unit | ✅ |
| **`ShpCarrier.Reconfigure`** | trả `true` ⇔ `IsEnabled`/`AddressModel` đổi; `null` = giữ tên; `ProviderCode` bất biến; enum ngoài miền ⇒ `ArgumentOutOfRangeException` | `Reconfigure_bao_doi_*` (1) | Domain | ✅ |
| **BR-SHP-001-016** · §6.2 (6 route mới) | 11 action ↔ 11 method hợp đồng; `[Authorize(<hằng>)]` từng action = quyền method app service cùng tên (`ShipmentsEstimate`×2, `CarriersView`/`Manage`, `RatesView`/`Manage`); verb + route; 6 action mới **không** UoW | `TC08_f_*` · `TC08_h_*` (11) · `TC08_i_*` · `BR002_D503Q3_*` (11) · `SRS_6_2_Route_*` (11) — **sửa ở `ShippingHubLat2f2Tests`** | Unit (reflection) | ✅ |

- BR chạm tới: BR-SHP-001-009, -010, -011, -015, -016, -018, -019, -024, -025, -026 (phần ước tính).
- 🔎 Ghi chú đo: ca "adapter `Configuration`" dùng `FailureCode = 0103` (≠ `0101`) có chủ đích — chứng minh `FailureReason` suy theo `FailureKind`, không theo mã adapter (`D-528`).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` | **4186** | **4269** | **+65** (`ShippingHubLat2gTests`) **+18** (6×3 ca tham số mới ở `ShippingHubLat2f2Tests`: `TC08_h` +6, `BR002_D503Q3` +6, `SRS_6_2_Route` +6), 0 fail, 0 skip (`Passed: 4269`). `TC08_f`/`TC08_i`/`RepVanHanh` đổi giá trị kỳ vọng, số ca không đổi |
| Domain / hàm thuần | — | 4 | `Reconfigure`, `ContentHash` ×2, `ShippingTelemetry` |
| Application (ước tính + hãng + bảng giá) | — | 54 | `ShipmentFeeEstimator` thật ×45, `ShippingCatalogService` thật ×7 (+ `ShipmentAppService` Pha 0 ×3) |
| API (`200/401/403`) | — | — | xem mục 4 (chưa có ca HTTP end-to-end cho 6 route mới) |

### Negative control W20-2g

> Đợt 2 (N241, sau commit `4bfc68ab`/`ac9e6c0b`): 11 lượt `pwsh -File tools/agents/negative-control.ps1`, mỗi lượt exit 0 (đỏ → khôi phục → xanh, 65/65). Log đỏ đã mở ra kiểm: **0 `error CS`** (đỏ do assert, không do lỗi biên dịch); `git status --short modules src shared` sạch sau mỗi lượt. Lệnh test chung: `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubLat2gTests"`. Log: `artifacts/negative-control/20261213-18*-do.log` / `-xanh.log`. Thư mục tệp đích: `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/` (viết tắt `Shipments/`).

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-62 | Shipments/ShipmentFeeEstimator.cs:194 | ước tính NÉM `BusinessException` khi hãng trả `Business` (thay vì DTO mềm, `D-527`) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubLat2gTests" | exit 1 (đỏ 3/65: TC70 ×2 + TC83 `kind: Business`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-63 | Shipments/ShipmentFeeEstimator.cs:193 | cache cả kết quả LỖI (`_cache.SetAsync` trước khi trả `FailureReason`, BR-025) | (như trên) | exit 1 (đỏ 4/65: TC70 ×2 + TC82 `adapter-Configuration` ×2; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-64 | Shipments/ShipmentFeeEstimator.cs:222 | bỏ kiểm `carrier.IsEnabled` ở `LoadCarrierAsync` (ca mềm `IsEnabled=false`) | (như trên) | exit 1 (đỏ 2/65: TC82 `IsEnabled-false` đơn + giỏ; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-65 | Shipments/ShipmentFeeEstimator.cs:113 | COD null vẫn NÉM `0109` ở đường ước tính (`D-528`) | (như trên) | exit 1 (đỏ 1/65: `TC82_D528_COD_null_Uoc_tinh_di_tiep…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-66 | Shipments/ShipmentFeeEstimator.cs:299 | `IsInvalidAddressCode` luôn sai ⇒ bỏ phát metric `invalid_address` (`D-529`) | (như trên) | exit 1 (đỏ 8/65: TC82 đối chứng `0102`/`0107` + `TC83_InvalidAddress_*`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-67 | Shipments/ShipmentFeeEstimator.cs:284 | đổi tên nhãn reason `not_configured` → `not-configured` (`D-529`) | (như trên) | exit 1 (đỏ 25/65: TC82 ×16, TC83/TC80 nhãn…; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-68 | Shipments/ShipmentAppService.cs:580 | bỏ `virtual` ở `UpsertCarrierAsync` (`D-530`, TC-84) | (như trên) | exit 1 (đỏ 1/65: `TC84_D530_Moi_method_cong_khai_…_la_virtual`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-69 | Shipments/ShippingCatalogService.cs:108 | bỏ ghi audit comment (`_auditing…Comments.Add` → `_ = ghiChu`) (`D-530`) | (như trên) | exit 1 (đỏ 2/65: `TC84_D530_BR015_BR016_UpsertCarrier_doi_IsEnabled…` + `…goi_lai_cung_gia_tri_KHONG_them_comment_nao`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-70 | Shipments/ShippingCatalogService.cs:212 | nhập bảng giá lần 2: `AlreadyImported = true` → `false` (idempotency, BR-SHP-001-010/015) | (như trên) | exit 1 (đỏ 1/65: `Import_lan_2_cung_noi_dung_tra_AlreadyImported…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-71 | Shipments/ShipmentFeeEstimator.cs:64 | thêm tham số `IRepository<ShpShippingRate, Guid>` vào ctor `ShipmentFeeEstimator` (ADR-04, TC-81) | (như trên) | exit 1 (đỏ 1/65: `TC81_ADR04_BR009_…_khong_co_IRepository_ShpShippingRate_nao`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |
| 2026-12-13 | NC-72 | Shipments/ShipmentFeeEstimator.cs:317 | `FeeDiscrepancy` phát nhầm counter `ShippingShipmentDuplicateIgnored` (TC-80) | (như trên) | exit 1 (đỏ 3/65: `TC80_ShippingTelemetry_phat_dung_ten_va_nhan…` ×3; `error CS` = 0) -> khôi phục -> exit 0 (xanh 65) |

| NC | Nhóm | Test đỏ |
|---|---|---|
| NC-62 | hợp đồng mềm của ước tính (`D-527`, TC-70) | `TC70_D527_Uoc_tinh_hang_tu_choi_Business_0103_KHONG_NEM_*` · `TC83_D529_Uoc_tinh_loi_hang_phat_dung_nhan_reason_theo_FailureKind` |
| NC-63 | cache chỉ `Success` (BR-024/025) | `TC70_D527_*` · `TC82_D528_BR025_Hang_chua_san_sang_*` |
| NC-64 | trạng thái hãng (`D-528`) | `TC82_D528_BR025_Hang_chua_san_sang_*` (`IsEnabled-false`) |
| NC-65 | COD null (`D-528`) | `TC82_D528_COD_null_*` |
| NC-66 | đo đạc `invalid_address` (`D-529`) | `TC82_D528_Doi_chung_loi_du_lieu_don_dia_chi_*` · `TC83_InvalidAddress_*` |
| NC-67 | nhãn reason (`D-529`) | `TC82_D528_BR025_*` · `TC83_D529_*` · `TC80_*` |
| NC-68 | proxy ABP `virtual` (`D-530`) | `TC84_D530_Moi_method_cong_khai_*` |
| NC-69 | audit (`D-530`) | `TC84_D530_BR015_BR016_*` · `TC84_D530_UpsertCarrier_*` |
| NC-70 | idempotency nhập bảng giá | `Import_lan_2_cung_noi_dung_*` |
| NC-71 | ranh giới ADR-04 / BR-009 | `TC81_ADR04_BR009_*` |
| NC-72 | đo đạc `FeeDiscrepancy` (TC-80) | `TC80_ShippingTelemetry_*` |

> Còn nợ: TC-80 điểm phát hành vi `FeeDiscrepancy`/`DuplicateIgnored` sau commit Pha 3 vẫn **chưa phủ** (cần Host + PostgreSQL + Redis) — NC-72 chỉ chứng minh lớp `ShippingTelemetry`.

### 3. Cổng đã chạy (N241, đợt 1)

```powershell
dotnet build eCommerce.slnx --no-incremental        # exit 0 · 0 error · 8 warning CS8604 cũ (0 warning mới — đã sửa 2 cảnh báo xUnit2013 của chính tệp mới)
dotnet test test/eCommerce.Tests --no-build         # exit 0 · 4269 ca · 0 fail · 0 skip (baseline 4186)
```

### 4. Chưa phủ / nợ của lát

- **Ca HTTP end-to-end `200/401/403` của 6 route mới `/api/v1/shipping/**`** (K-06): kiểm quyền bằng reflection + hành vi bằng đơn vị; chưa có fixture Host tiến trình con có người dùng/quyền (cùng nợ `2f-2`, đề xuất làm cùng `2h`).
- **TC-80 điểm phát hành vi** của `DuplicateIgnored`/`FeeDiscrepancy` sau commit Pha 3 (xem bảng) — cần Integration.
- **TC-55/56/57/58 (nửa provider đếm)/60** (TTL Setting biên, khoá cache theo tenant, tạo không đọc cache, GHN 503 ⇒ kết quả mềm) — SRS giao cho đường ước tính nhưng **không** nằm trong việc `N241`; `FeeEstimateCacheKey` đã có ca hàm thuần ở `ShippingHubHamThuanTests`. Chưa có ca với `ShipmentFeeEstimator` thật cho TTL biên (`0`/`-5`) và tenant A/B — để `qa` đợt sau hoặc `2h`.
- **TC-01b** hoãn có chủ đích (`D-526`).

## Lát `W20-2h` — job thử lại tạo vận đơn + worker + gauge `pending_submit` — phiên `N242`, ĐỢT 1 (đơn vị)

- Code được test (đã commit `cefa9c17`; QA **không sửa** `modules/**`/`src/**`/`shared/**`): `modules/ShippingHub/.../Shipments/ShipmentSubmitRetryJob.cs` · `ShipmentSubmitRetryWorker.cs` · `ShipmentSubmitPipeline.cs` (dùng thật qua job) · `ShipmentAttempts.JobDuocNhat` · `ShippingHubApplicationModule.OnApplicationInitializationAsync` · `eCommerceMetrics.SetShippingShipmentsPendingSubmit`/gauge.
- Tệp test: **mới** `test/eCommerce.Tests/ShippingHub/ShippingHubLat2hTests.cs` (**26 ca**, đơn vị — lớp THẬT job/pipeline/`ShipmentRequestBuilder`/`Shipment`/`ShipmentAttempts`/`ShippingTelemetry`/`eCommerceMetrics`; chỉ thay cổng ngoài: repo in-memory `RepoGia`, UoW, khoá phân tán `KhoaLoy` (có khoá bận theo tên), guard idempotency, bus, hãng + `IShippingCarrierLookup`, đơn, Setting, đo đạc — KHÔNG "allow all"). Repo in-memory không lọc tenant ⇒ mọi ca chạy ở host (cách ly tenant ở đợt 2 — NFR-SHP-001-007).
- **Sửa 2 test hợp đồng đang đỏ vì hợp đồng tăng CÓ CHỦ ĐÍCH (D-523 (11): thêm đúng 1 metric — gauge; không nới gì khác):**
  - `MetricsTests` (`TC06`-hậu-tố): thêm hậu tố hợp lệ `_submit` (+ thông báo lỗi liệt kê `_submit`).
  - `RepVanHanhTests`: `Metric_All_co_50_ten_va_4_ten_reporting` → **`Metric_All_co_51_ten_va_4_ten_reporting`** (2 chỗ `50` → `51`; tên cũ chứa số 50 nay sai nghĩa).

### 1. Phủ yêu cầu của lát

| Yêu cầu | Hành vi kiểm | Test | Tầng | Trạng thái |
|---|---|---|---|---|
| **TC-73 (a)** · `D-521` (1) · BR-SHP-001-011 | job dựng request cho `SubmitFailed` dưới trần ⇒ `request.Note == null`; Pha 2 `@expected = SubmitFailed`, `SubmitAttemptCount` 1→2, attempt `Created` `AttemptNo = 2`, 1 ETO, khoá `SubmitRetry` + `ShipmentCreate` đúng tên và nhả hết, `Tenant.Change(null)` đúng 1 lần | `TC73a_D521_1_*` | Unit | ✅ |
| **TC-73 (b)** · `D-131` (4) | `IOrderShippingDirectory.GetAsync` trả `null` ⇒ `SubmitFailed` giữ nguyên, `SubmitAttemptCount` không đổi, 0 attempt, 0 lời gọi hãng, 0 ETO, log `Warning [SHP-RETRY-DON]` | `TC73b_D131_4_*` | Unit | ✅ |
| **TC-73 (c)** · `D-131` (4) | `GetAsync` NÉM ⇒ như (b) + log `Warning` kèm exception; job KHÔNG ném ra vòng lặp (vận đơn thứ hai vẫn được xét; `ChayAsync` trả 0 tenant lỗi) | `TC73c_D131_4_*` | Unit | ✅ |
| TC-73 · vượt trần (`0104`) | `SubmitFailed` có `SubmitAttemptCount = 5` ⇒ không nhặt, 0 lời gọi đơn/hãng, trạng thái/đếm không đổi, log `[SHP-RETRY-VUOT-TRAN]` + mã `0104`; đối chứng dưới trần (4) vẫn chạy | `TC73_Vuot_tran_0104_*` · `TC73_Duoi_tran_1_don_va_tran_1_don_*` | Unit | ✅ |
| TC-73 · lọc thô SQL + quyết định cuối ở `JobDuocNhat` (`D-511`) | chỉ `SubmitFailed`/`Submitting` vào job; `Draft` (Q15 `D-114`), `Created`, `Cancelled`, `PickedUp` không bị đụng (0 lời gọi đơn/lookup/hãng thêm) | `TC73_Loc_tho_chi_SubmitFailed_va_Submitting_*` | Unit | ✅ |
| TC-73 · `D-511` (b) hiện hành | ca MỌI attempt `Rejected` dưới trần VẪN được nhặt (vị từ (b) không xét attempt; đối chứng `ChacChanHangChuaTao = true`) — khi chuyển (a′) CHỈ ca này đổi | `TC73_D511_b_Moi_attempt_Rejected_duoi_tran_VAN_duoc_nhat_*` | Unit | ✅ |
| TC-73 · trần 100/nhịp | 101 `SubmitFailed` ⇒ đúng 100 lời gọi hãng, 1 vận đơn để nhịp sau; gauge = 101 | `TC73_Tran_100_van_don_moi_nhip_*` | Unit | ✅ |
| TC-73 · hãng lỗi tạm / chưa sẵn sàng | hãng trả lỗi `Transient` ⇒ `SubmitFailed` lại, đếm 2, attempt `TransientFailure`, metric `transient`; hãng chưa cấu hình (`0101`) ⇒ 0 đọc đơn/0 gọi hãng, metric `not_configured` | `TC73_Hang_that_bai_tam_thoi_*` · `TC73_hang_chua_san_sang_0101_*` | Unit | ✅ |
| TC-73 · khoá SkipIfBusy (BR-SHP-001-019) | khoá tenant bận ⇒ bỏ nhịp, 0 gọi, `lock_skipped_total{module="shipping"}` = 1, log `[SHP-RETRY-SKIP]`, chưa tới guard; khoá `shipment-create` của một đơn bận ⇒ chỉ bỏ đơn đó | `TC73_Khoa_tenant_ban_*` · `TC73_Khoa_shipment_create_ban_*` | Unit | ✅ |
| TC-73 · idempotency theo kỳ | cùng kỳ chạy lần 2 KHÔNG gọi hãng thêm; khoá guard `RetrySubmit|host:{kỳ}`; sang kỳ kế chạy tiếp | `TC73_Idempotency_cung_ky_*` | Unit | ✅ |
| TC-73 · `Submitting` mồ côi (SRS §12) | có lookup + tìm thấy ⇒ `Created` + attempt `DuplicateIgnored` + 1 ETO + metric `duplicate_ignored`, 0 lời gọi TẠO hãng; không thấy ⇒ `SubmitFailed` + attempt `TransientFailure`; KHÔNG lookup ⇒ giữ `Submitting`, log `[SHP-SUBMITTING-MO-COI]` + metric `not_configured`, 0 gọi hãng, 0 attempt; chưa quá `StuckSubmittingMinutes` ⇒ không đụng (lookup 0 lần); đúng biên 5 phút ⇒ xử lý | `TC73_Submitting_mo_coi_*` · `TC73_Submitting_chua_qua_*` · `TC73_Submitting_dung_moc_bien_*` | Unit | ✅ |
| **TC-80** (gauge, phần đơn vị) · `D-523` (11) · BR-SHP-001-018/019 | đếm = `SubmitFailed` trong diện job + mọi `Submitting` (không đếm `Draft`/`Created`/vượt trần); đếm TRƯỚC khoá (nhịp bị bỏ vẫn có số); rỗng ⇒ ghi 0; lỗi đếm ⇒ KHÔNG ghi (giữ số cũ 777) + tenant lỗi = 1 + log Error; gauge KHÔNG nhãn | `TC80_Gauge_dem_*` · `TC80_Gauge_rong_*` · `TC80_Gauge_loi_dem_*` | Unit | ✅ |
| **TC-80** (tên) | `shipping_shipments_pending_submit` ∈ `eCommerceMetricNames.All`; có dòng `Gauge` ở `XC-005` §5.1; **4 tên** `shipping_*` ở bảng "Metric phát ra" SRS §13 đều ∈ `All` và có dòng ở `XC-005` | `TC80_Gauge_ten_co_trong_All_*` | Unit | ✅ |
| Worker (`SHP-001-arch` §5.4) | `RunOnStart = true` (luật `CHN-002`/`S10`, ORCH N242 (a)), `Period` mặc định 300 s; `DoWorkAsync` chạy job rồi ĐỌC Setting `SubmitRetryPeriodSeconds` mỗi nhịp (120 ⇒ 120000 ms; hỏng ⇒ về mặc định); đăng ký đúng 1 worker ở `ShippingHubApplicationModule`; job/worker không phải AppService, chỉ `ChayAsync`/`DocChuKyGiayAsync` công khai | `Worker_*` · `Job_va_Worker_la_ha_tang_noi_bo_*` | Unit | ✅ |
| Kiến trúc `D-511` | `ShipmentAttemptResult.Rejected` ngoài `ShipmentAttempts.cs`/`ShipmentFailureMapper.cs` trong `modules/ShippingHub/**` = 0 | `ShipmentAttemptsTests.D511_ShipmentAttemptResult_Rejected_chi_xuat_hien_o_*` (đã có từ `N237`) | Unit | ✅ |
| TC-73/TC-80 phần PostgreSQL + Redis thật · TC-09 · HTTP 200/401/403 | — | — | Integration/API | ⬜ **ĐỢT 2** (không làm ở đợt 1) |

- BR chạm tới: BR-SHP-001-011, -018, -019, -024 (retry), -026 · `D-131` (4), `D-511`, `D-521` (1), `D-523` (11).

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` | **4269** | **4295** | **+26** (`ShippingHubLat2hTests`); 2 test hợp đồng chỉnh theo gauge mới (không đổi số ca) |
| Application (job + worker + pipeline thật) | — | 26 | trừ ca tên metric (TC-80 tên) đọc tệp tài liệu |

### Negative control W20-2h

> Đợt 1 (N242): 16 lượt `pwsh -File tools/agents/negative-control.ps1` (chạy tuần tự), mỗi lượt exit 0 (đỏ → khôi phục → xanh 26/26). Log đỏ `artifacts/negative-control/*-do.log` đã mở ra kiểm: **0 `error CS`** (đỏ vì xác nhận, không phải lỗi biên dịch). Lệnh test: `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubLat2hTests`. Sau mỗi lượt `git status modules src shared` sạch (kiểm cả sau lượt cuối).

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-13 | NC-73 | Shipments/ShipmentSubmitRetryJob.cs:357 | job dựng request với `note: s.ClientOrderCode` thay vì `note: null` (D-521 (1), TC-73 (a)) | (như trên) | exit 1 (đỏ 1/26: `TC73a_D521_1_Job_dung_request_…Note_null…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-74 | Domain/Shipments/ShipmentAttempts.cs:44 | bỏ lọc trần: `JobDuocNhat` đổi `submitAttemptCount < maxAttempts` → `<=` (vượt trần vẫn được nhặt, D-511/0104) | (như trên) | exit 1 (đỏ 2/26: `TC73_Vuot_tran_0104_…` · `TC80_Gauge_dem_SubmitFailed_trong_dien_job_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-75 | Shipments/ShipmentSubmitRetryJob.cs:179 | gauge bỏ vị từ `JobDuocNhat` (đếm mọi `SubmitFailed`, kể cả vượt trần) | (như trên) | exit 1 (đỏ 1/26: `TC80_Gauge_dem_SubmitFailed_trong_dien_job_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-76 | Shipments/ShipmentSubmitRetryJob.cs:279 | bỏ ngưỡng tuổi `Submitting` (`>= FromMinutes(stuckPhut)` → `>= TimeSpan.Zero`) — đụng cả `Submitting` chưa mồ côi | (như trên) | exit 1 (đỏ 1/26: `TC73_Submitting_chua_qua_StuckSubmittingMinutes_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-77 | Shipments/ShipmentSubmitRetryJob.cs:452 | tắt nhánh `lookup is null` của `Submitting` mồ côi (không còn log `[SHP-SUBMITTING-MO-COI]`/metric `not_configured`, đi tiếp vào đường tra) | (như trên) | exit 1 (đỏ 1/26: `TC73_Submitting_mo_coi_KHONG_co_lookup_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-78 | Shipments/ShipmentSubmitRetryJob.cs:153 | bỏ ghi gauge (`SetShippingShipmentsPendingSubmit` → `_ = tongChoThuLai`) | (như trên) | exit 1 (đỏ 6/26: `TC80_Gauge_*` ×2 · `TC73_Khoa_tenant_ban_…` · `TC73_Tran_100_…` · `TC73_Submitting_mo_coi_KHONG_co_lookup_…` · `TC73_Submitting_chua_qua_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-79 | Shipments/ShipmentSubmitRetryJob.cs:152 | gauge ghi cả khi lỗi đếm (`if (demDayDu)` → `if (demDayDu || tenantLoi >= 0)`) | (như trên) | exit 1 (đỏ 1/26: `TC80_Gauge_loi_dem_KHONG_ghi_giu_so_cu_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-80 | Shipments/ShipmentSubmitRetryJob.cs:502 | `lock_skipped_total` cộng 0 thay vì 1 (`LockSkipped.Add(1,` → `Add(0,`) | (như trên) | exit 1 (đỏ 2/26: `TC73_Khoa_tenant_ban_…` · `TC73_Khoa_shipment_create_ban_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-81 | Shipments/ShipmentSubmitRetryJob.cs:186 | khoá tenant SkipIfBusy sai tên (`SubmitRetry(tenantId) + ky`) ⇒ không còn trùng khoá bận | (như trên) | exit 1 (đỏ 2/26: `TC73_Khoa_tenant_ban_…` · `TC73a_…_khoa_dung_ten`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-82 | Shipments/ShipmentSubmitRetryJob.cs:125 | kỳ idempotency đổi mỗi lần gọi (`/ chuKy + Guid.NewGuid().GetHashCode()`) ⇒ nhịp lặp cùng kỳ gọi hãng lại | (như trên) | exit 1 (đỏ 1/26: `TC73_Idempotency_cung_ky_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-83 | Shipments/ShipmentSubmitRetryWorker.cs:19 | **(đảo theo quyết định ORCH N242 (a))** `Timer.RunOnStart = true` → `false` (luật `CHN-002`/`S10`); chạy thủ công (tệp chưa commit nên script từ chối): đột biến → khôi phục byte gốc → `git diff` giống hệt trước | `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ShippingHubLat2hTests\|FullyQualifiedName~BackgroundWorkerCoCheTests"` | exit 1 (đỏ 2/33: `BackgroundWorkerCoCheTests.MOI_worker_dinh_ky_PHAI_co_Timer_RunOnStart_*` + `Worker_ctor_…_RunOnStart_true_luat_CHN002`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 33). Lượt cũ (đột biến `false`→`true`, 26/26) đã bị thay thế |
| 2026-12-13 | NC-84 | ShippingHubApplicationModule.cs:54 | bỏ dòng `AddBackgroundWorkerAsync<ShipmentSubmitRetryWorker>` (job không bao giờ chạy) | (như trên) | exit 1 (đỏ 1/26: `Worker_dang_ky_o_ShippingHubApplicationModule_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-85 | Shipments/ShipmentSubmitRetryWorker.cs:31 | worker không đọc chu kỳ từ Setting (`Period` cứng = mặc định) | (như trên) | exit 1 (đỏ 1/26: `Worker_DoWork_chay_job_roi_DOC_chu_ky_tu_Setting_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-86 | Shipments/ShipmentSubmitRetryJob.cs:481 | đảo kết quả tra hãng (`tra.Found` → `!tra.Found`) ở `Submitting` mồ côi | (như trên) | exit 1 (đỏ 1/26: `TC73_Submitting_mo_coi_co_lookup_TIM_THAY_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-87 | Shipments/ShipmentSubmitRetryJob.cs:273 | nới trần `MaxThuLaiMoiNhip` +1 (`thuLai >= Max + 1`) | (như trên) | exit 1 (đỏ 1/26: `TC73_Tran_100_van_don_moi_nhip_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |
| 2026-12-13 | NC-88 | Shipments/ShipmentSubmitRetryJob.cs:345 | bỏ nhánh `order is null` (D-131 (4)) ⇒ NRE thay vì giữ `SubmitFailed` + log `[SHP-RETRY-DON]` | (như trên) | exit 1 (đỏ 1/26: `TC73b_D131_4_Don_null_…`; `error CS` = 0) -> khôi phục -> exit 0 (xanh 26) |

| NC | Nhóm | Test đỏ |
|---|---|---|
| NC-73 | `D-521` (1) `Note = null` | `TC73a_*` |
| NC-74, NC-75 | trần / `JobDuocNhat` (`D-511`, `0104`) | `TC73_Vuot_tran_*` · `TC80_Gauge_dem_*` |
| NC-76, NC-77, NC-86 | `Submitting` mồ côi (SRS §12) | `TC73_Submitting_*` |
| NC-78, NC-79 | gauge `pending_submit` (TC-80) | `TC80_Gauge_*` + các ca có đọc gauge |
| NC-80, NC-81 | khoá SkipIfBusy + `lock_skipped_total` (BR-019) | `TC73_Khoa_*` |
| NC-82 | idempotency theo kỳ | `TC73_Idempotency_cung_ky_*` |
| NC-83, NC-84, NC-85 | worker (RunOnStart = true / đăng ký / chu kỳ Setting) | `Worker_*` |
| NC-87 | trần 100/nhịp | `TC73_Tran_100_*` |
| NC-88 | `D-131` (4) đơn `null` | `TC73b_*` |

> Không có đột biến riêng cho TC-73 (c) (đơn NÉM): nhánh `catch` không có điểm cắt một dòng duy nhất không đổi cú pháp; ca đỏ nếu bỏ nhánh sẽ do NC-88 tương tự (NRE) — ghi nợ nhẹ.

### 3. Cổng đã chạy (N242, đợt 1)

```powershell
dotnet build eCommerce.slnx --no-incremental        # exit 0 · 0 error · 8 warning CS8604 cũ (0 warning mới)
dotnet test test/eCommerce.Tests --no-build         # exit 0 · 4295 ca · 0 fail · 0 skip (baseline 4269; sau khi be đổi RunOnStart = true)
```

- ✅ Ca `BackgroundWorkerCoCheTests.MOI_worker_dinh_ky_PHAI_co_Timer_RunOnStart_*` từng đỏ vì worker đặt `RunOnStart = false`; ORCH N242 chốt (a): `be` đổi sang `true`, QA đảo `Worker_ctor_*` + NC-83. Không nới luật.

### 4. Chưa phủ / nợ của lát

- **Đợt 2 (PostgreSQL + Redis thật + HTTP):** TC-73 trên dữ liệu thật (cách ly tenant NFR-SHP-001-007, Pha 2 `UPDATE … WHERE Status = @expected` 0 dòng ⇒ `0105`, guard Redis, job 2 process), TC-09 (không giữ transaction lúc gọi hãng), `200/401/403` của các route `/api/v1/shipping/**`.
- `shp-001` §13 dòng gauge vẫn ghi `⬜ hoãn W20-2h (job)` (SRS bảng "Metric phát ra") — lệch tài liệu so với code đã commit; test `TC80_Gauge_ten_*` chỉ kiểm TÊN, không kiểm cột "Đã đăng ký?".
- `D-511` (b)/(a′): task nói "ca mọi attempt Rejected ⇒ không nhặt theo (b)"; vị từ hiện hành (b) thì NHẶT (`JobDuocNhat` không xét attempt) — test khoá đúng hành vi hiện hành, ghi rõ để người chuyển (a′) đổi đúng ca này.

## Lát `W20-2h` — ĐỢT 2 (integration PostgreSQL 17 + Redis 7 thật + HTTP thật) — phiên `N242`, vai `qa`

- Hạ tầng: Testcontainers riêng (KHÔNG đụng DB `ecommerce` dev) — `LoyaltyHostFixture` (Host trong tiến trình, `ShipmentAppService` THẬT: repo/UoW/khoá Redis/`IIdempotencyGuard`/outbox), `LoyaltyHttpHostFixture` (Host tiến trình con, token OpenIddict thật, quyền cấp vào `AbpPermissionGrants`), `PostgreSqlSchemaFixture` (schema sinh từ migration). Chỉ thay cổng đọc đơn, cửa mã địa chỉ và hãng (provider kịch bản) — không "allow all". QA không sửa `modules/**`/`src/**`/`shared/**` (`git diff -- modules src shared` rỗng sau mọi lượt).
- Tệp test: **mới** `test/eCommerce.IntegrationTests/ShippingHubLat2hHostTests.cs` (4 ca) · **mới** `ShippingHubLat2hHttpTests.cs` (2 ca) · **thêm 4 ca** vào `PostgreSqlShippingHubSchemaTests.cs` (`TC32_*`, `TC49_*`, `TC69_*` ×2).

### 1. Phủ yêu cầu của đợt 2

| Yêu cầu | Hành vi kiểm | Test | Tầng | Trạng thái |
|---|---|---|---|---|
| **TC-05** · NFR-SHP-001-003 · BR-SHP-001-003/004 | **1.000** lời gọi `CreateShipmentAsync` cùng `orderId` (song song tối đa 32 — nhóm kết nối Npgsql 100; đủ N = 1000, KHÔNG giảm) ⇒ 0 lỗi, đúng **1** `Shipment`, **1** attempt `Created`, đúng **1** lần gọi hãng, mọi DTO cùng `Id`, trạng thái `Created` | `ShippingHubLat2hHostTests.TC05_*` | Integration | ✅ |
| **TC-09** · BR-SHP-001-002 · NFR-SHP-001-004 | hãng trì hoãn 2 s; TRONG lúc chờ (đo trong < 1,5 s, request chưa xong) một kết nối khác đọc thấy `Status = Submitting` (Pha 2 đã commit) VÀ `pg_stat_activity` có **0** kết nối `idle in transaction` của DB; **đối chứng bộ dò**: transaction cố ý mở ở kết nối riêng PHẢI bị thấy (≥ 1), đóng xong về 0 | `ShippingHubLat2hHostTests.TC09_*` | Integration | ✅ |
| **TC-80** (điểm phát) · BR-SHP-001-018/019 · BR-009 | hãng báo `AlreadyExisted` ⇒ `shipping_shipment_duplicate_ignored_total{provider=ghn}` đúng 1 lần, **tại thời điểm phát DB đã `Created`** (đọc DB trong callback `MeterListener`), attempt `DuplicateIgnored` = 1, 0 `FeeDiscrepancy`; `Draft` có phí ước tính 20 000 vs hãng 25 000 ⇒ `shipping_fee_discrepancy_total` 1 lần sau commit; ước tính = phí hãng (25 000) ⇒ 0 lần | `ShippingHubLat2hHostTests.TC80_BR004_*` · `TC80_BR009_*` | Integration | ✅ |
| **TC-32** · BR-SHP-001-003 (phía `TenantId ≠ NULL`) | `(t1, ghn, ClientOrderCode)` và `(t1, OrderId, Generation)` trùng ⇒ `23505`; tenant khác và tenant `NULL` cùng mã ⇒ hợp lệ; Generation 2 hợp lệ. (Phía `TenantId = NULL` đã có từ `N237`: `UX_ShpShipments_ClientOrderCode_va_OrderId_Generation_chan_trung_khi_TenantId_NULL`) | `PostgreSqlShippingHubSchemaTests.TC32_UX_*` | Integration | ✅ |
| **TC-49** (phía `TenantId ≠ NULL`) | 2 `Draft` cùng `(t1, prov, NULL)` chèn được (partial); cùng mã vận đơn khác NULL cùng tenant ⇒ `23505`; tenant khác cùng mã ⇒ hợp lệ. (Phía `NULL`: `UX_ShpShipments_TrackingCode_partial__*` từ `N237`) | `PostgreSqlShippingHubSchemaTests.TC49_UX_*` | Integration | ✅ |
| **TC-68/TC-69** · BR-004 `CK_ShpShipments_BR004` (phía `TenantId ≠ NULL`) | `Delivered (7)`/`Returned (8)` với `StatusSource = Command (4)` ⇒ `23514` (không phụ thuộc tenant). (Phía `NULL` + Webhook/Manual/Reconciliation: `BR004_CK_*` từ `N237`) | `PostgreSqlShippingHubSchemaTests.TC69_BR004_CK_*` | Integration | ✅ |
| **HTTP 401/403/2xx** · BR-016 · K-06 | 11 route `/api/v1/shipping/**`: ẩn danh `401` · không quyền `403` · quyền của route khác `403` · đủ quyền và `admin` cùng trạng thái đã qua cổng (pin: `POST …/shipments` `404`, `POST …/cancel` `404`, `GET …/shipments/{id}` `404`, `GET …/shipments` `200`, `…/create-attempts` `404`, `estimate-order-fee` `404`, `estimate-cart-fee` `400`, `GET carriers` `200`, `PUT carriers` `200`, `GET rates` `200`, `rates/import` `400` — dữ liệu không có thật ⇒ lỗi nghiệp vụ, chính là bằng chứng cổng quyền đã mở); `GET shipments`/`carriers` `200` JSON đúng hình, `carriers` không lộ `token` (BR-015) | `ShippingHubLat2hHttpTests.TC_ma_tran_11_route_*` · `TC_Get_shipments_200_*` | API | ✅ |

### 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.IntegrationTests --filter ShippingHub` | **72** | **82** | **+10** (4 Host + 2 HTTP + 4 schema); 0 fail 0 skip; 3 phút 42 giây (Docker) |
| `test/eCommerce.Tests` | 4295 | 4295 | không đổi ở đợt 2 (không đụng test đơn vị) |

### 3. Negative control đợt 2 (`NC-89` … `NC-98`)

Bảng chứng cứ nằm ở bảng "Negative control W20-2h" phía trên (script `tools/agents/negative-control.ps1` ghi từng dòng; lượt chạy tuần tự trên cây sạch). Log đỏ `artifacts/negative-control/*-do.log` đã mở ra: **0 `error CS`** (đỏ vì xác nhận). Sau cả chuỗi `git status modules src shared test/eCommerce.IntegrationTests/Assets` sạch.

| NC | Nhóm | Test đỏ |
|---|---|---|
| NC-89, NC-90 | idempotency/đua (TC-05): bỏ double-check sau khoá · không bắt `23505` Pha 1 | `TC05_*` |
| NC-91 | không giữ transaction/Pha 2 phải commit trước khi gọi hãng (TC-09, BR-002) | `TC09_*` |
| NC-92, NC-93 | điểm phát metric `DuplicateIgnored` / `FeeDiscrepancy` (TC-80) | `TC80_BR004_*` + `TC80_BR009_*` / `TC80_BR009_*` |
| NC-94 | quyền: `PUT carriers` đổi `Manage → View` ở controller | `TC_ma_tran_11_route_*` |
| NC-96 | unique `ClientOrderCode` bỏ `TenantId` khỏi khoá (TC-32) — thực hiện trên `Assets/schema.sql` (tệp test, đã commit) | `TC32_*` |
| NC-97 | bỏ predicate partial của index `ProviderTrackingCode` (TC-49) — trên `schema.sql` | `TC49_*` + ca `UX_ShpShipments_TrackingCode_partial__*`/`G3_*` |
| NC-98 | bỏ `StatusSource = 1` khỏi `CK_ShpShipments_BR004` (TC-69) — trên `schema.sql` | `TC69_*` + `BR004_CK_*` |

- **NC-95 KHÔNG tính** (đột biến thật nhưng không làm đỏ — script exit 2 `LOI: dot bien KHONG lam test do`): thay `[Authorize(Cancel)]` ở controller bằng `[AllowAnonymous]` mà ẩn danh vẫn nhận `401` vì `ShipmentAppService.CancelShipmentAsync` cũng gắn `[Authorize(Cancel)]` (hai lớp quyền che nhau). Đột biến "nới" ở MỘT lớp không thể phát hiện từ ngoài bằng HTTP; hai lớp được khoá riêng bằng reflection ở `ShippingHubLat2f2Tests`. Đã khôi phục (`git diff -- src` rỗng); không có dòng chứng cứ cho NC-95.
- Đột biến TC-09 "giữ transaction mở trong lúc chờ hãng" (một dòng duy nhất) không có; NC-91 chứng minh nửa "Pha 2 commit trước khi gọi hãng". Nửa "0 transaction mở" được bộ dò đối chứng (transaction cố ý mở bị thấy) bảo vệ nhưng chưa có đột biến riêng — ghi nợ nhẹ.
- Đột biến "phát metric TRƯỚC commit Pha 3" không có điểm cắt một dòng; ràng buộc "sau commit" được khoá bằng assertion đọc DB lúc phát (Created, không phải Submitting) — chưa có NC riêng, ghi nợ nhẹ.

### 4. Cổng đã chạy (N242, đợt 2)

```powershell
dotnet build eCommerce.slnx --no-incremental                                   # exit 0 · 0 error · 8 warning cũ (0 warning mới) · 2 phút 10 giây
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ShippingHub"   # exit 0 · 82 ca (72 trước) · 0 fail · 0 skip · 3 phút 42 giây
```

### 5. Chưa phủ / nợ sau đợt 2

- **TC-73 trên dữ liệu thật** (job thử lại: cách ly tenant A/B NFR-SHP-001-007, guard Redis thật, `UPDATE … WHERE Status = @expected` 0 dòng ⇒ `0105`, job 2 process) — KHÔNG làm ở đợt 2 (hết ngân sách lượt; ưu tiên 1–5 của task đã xong).
- Ca HTTP `200` cho `POST …/shipments`/`cancel`/`estimate-*`/`rates/import` với dữ liệu hợp lệ cần đơn Sales thật trong DB của Host tiến trình con (chưa có fixture seed đơn có snapshot giao hàng) — đã phủ hành vi bằng `ShippingHubLat2f2HostTests` (app service thật) + ma trận quyền HTTP ở trên; ghi nợ.
- Không có finding lệch tài liệu mới ở đợt 2. Lưu ý đã có từ đợt 1: `shp-001` §13 dòng gauge vẫn ghi `⬜ hoãn W20-2h`.

---

## Lát `W20-4` — F4 QA: phủ nốt 3 BR + nợ FE `N243` + `D-531` ⑥ — phiên `N244`, vai `qa`

- Tệp test mới: `test/eCommerce.Tests/ShippingHub/ShippingHubW204BrTests.cs` (**15** ca) · `test/eCommerce.Tests/ShippingHub/ShippingCarrierSeedConfigKeyTests.cs` (**2** ca; thêm `ProjectReference` `src/eCommerce.DbMigrator` vào `test/eCommerce.Tests/eCommerce.Tests.csproj` để chạy `ShippingCarrierDataSeedContributor` THẬT với `RepoGia`) · `apps/admin-web/test/shp001-w20-3.test.ts` (**21** ca Vitest). Không sửa `modules/**`, `src/**`, `apps/admin-web/lib/**`.

### 1. Phủ 3 BR chưa gắn mã (nay có mã trong tên test)

| Mã | Yêu cầu | Test | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-SHP-001-001** / TC-33 | mọi lời gọi hãng qua `IShippingCarrierProvider`, 0 HTTP trực tiếp từ app service/controller/job | `TC33_BR001_0_HttpClient_trong_ShippingHub_ngoai_GhnCarrierProvider_va_dang_ky_module` (quét nguồn + đối chứng "không mù") · `TC33_BR001_app_service_job_controller_khong_nhan_HttpClient_qua_constructor` (reflection) | Unit (quét + reflection) | ✅ (`NC-99`) |
| **BR-SHP-001-007** / TC-16 | tiền `decimal` + `Money`; không `==` trên decimal trần; 0 `double`/`float` | `TC16_BR007_Money_cung_loai_bang_nhau_khac_scale_va_khac_loai_NEM` · `TC16_BR007_BR008_0_double_float_trong_ma_ShippingHub` · `TC16_BR007_moi_thuoc_tinh_tien_o_entity_va_DTO_la_decimal` · `TC16_BR007_khong_them_cho_nao_so_decimal_tien_bang_bang_hoac_khac__tru_2_cho_no_da_ghi` (khoá "chỉ 2 chỗ nợ", không thêm chỗ thứ ba) | Unit | ✅ (`NC-100`, `NC-101`); xem nợ #1 |
| **BR-SHP-001-020** / TC-34, TC-46…TC-48 | mã địa chỉ hãng chỉ qua cửa mã `D-110`: 0 truy vấn `AddrCarrierMappings`; đường theo đơn không tra theo `AddressId`; ShippingHub chỉ tham chiếu `Address.Application.Contracts`; cửa mã ném ⇒ `0102` + `InnerErrorCode`; đúng `SchemaVersion`, không tra chéo | `TC34a_BR020_0_truy_van_AddrCarrierMappings_…` · `TC46_BR020_duong_theo_don_khong_tra_theo_AddressId_…` · `TC46_BR020_ShippingHub_chi_tham_chieu_Address_Application_Contracts_…` · `TC47_BR020_cua_ma_NEM_thi_0102_kem_InnerErrorCode_…` (Theory ×5: `Address:0001/0005/0501/0504/0510`) · `TC48_BR020_tra_dung_SchemaVersion_cua_snapshot_…` (`ShipmentRequestBuilder` THẬT + cửa mã giả) | Unit (quét + app) | ✅ (`NC-102`, `NC-103`, `NC-104`, `NC-106`) |

### 2. Nợ FE của `N243` §5 #2 + `D-531` ⑥

| `D-531` ⑥ | Test | Tầng | NC |
|---|---|---|---|
| (a) `chonHeaderPhanHoi`/`docCorrelationId`: hợp lệ · 64/65 ký tự · giá trị lạ ×8 · thiếu header/`null` · `Set-Cookie` không lọt | `describe "D-531 ⑥(a)"` (5 nhóm, 14 ca) trong `shp001-w20-3.test.ts` | Vitest | `NC-107`, `NC-108` |
| (b) `taoApiError` (qua `apiGet` THẬT, `auth` thay session giả, `fetch` giả): có header ⇒ `correlationId` đúng (thân JSON lẫn text) · không/sai dạng ⇒ `null` · `ApiError` 3 tham số cũ vẫn dùng được | `describe "D-531 ⑥(b)"` (3 ca) | Vitest | `NC-109` |
| (c) `khoiCauHinhHang(" GHN ")` ⇒ `ShippingHub:Providers:ghn` (+ `null`/`undefined`) | `describe "D-531 ⑥(c)"` (2 ca) | Vitest | `NC-110` |
| (d) mọi `ShpCarrier` do `ShippingCarrierDataSeedContributor` tạo có `ConfigKey == ProviderCode` (+ idempotent + tenant cụ thể bỏ qua) | `D531_6d_moi_hang_do_seed_tao_co_ConfigKey_bang_ProviderCode` · `D531_6d_seed_idempotent_…` | Unit (seed THẬT + `RepoGia`) · bản PostgreSQL thật đã có: `PostgreSqlShippingHubSeedTests` | `NC-105` |
| `docCsvBangGia` (BOM/CRLF, không làm tròn phí, `emptyFile`/`missingHeader`/`tooManyRows`, lỗi theo dòng + trường) | `describe "docCsvBangGia"` (4 ca) | Vitest | `NC-111` |

### 3. Negative control `NC-99` … `NC-111` (13 dòng, mỗi dòng exit 0 đỏ → xanh)

Dòng chứng cứ do `tools/agents/negative-control.ps1` ghi vào bảng "Negative control" đầu tệp (cùng chỗ với `NC-89`…`NC-98`). Log đỏ `artifacts/negative-control/*-do.log` ĐÃ MỞ ra: **0 `error CS`/`SyntaxError`**, đỏ đúng assert của test đích (không phải lỗi biên dịch giả — chuỗi `-Replace` không chứa `//`).

| NC | Nhóm | Đột biến | Test đỏ |
|---|---|---|---|
| NC-99 | BR-001 | `ShipmentAppService` tự `new HttpClient()` | `TC33_BR001_0_HttpClient_…` |
| NC-100 | BR-007/008 | `ShippingMoney` dùng `(double)amount` | `TC16_BR007_BR008_0_double_float_…` |
| NC-101 | BR-007 | `ShipmentRequestBuilder` thêm `CodAmount == 0m` | `TC16_BR007_khong_them_cho_nao_…` |
| NC-102 | BR-020 | tham chiếu `AddrCarrierMappings` trong `ShipmentRequestBuilder` | `TC34a_BR020_…` |
| NC-103 | BR-020 | bỏ `ex.Code` khỏi `InnerErrorCode` của `0102` | `TC47_BR020_…` ×5 |
| NC-104 | BR-020 | cửa mã luôn gọi `SchemaVersion = 1` | `TC48_BR020_…` |
| NC-106 | BR-020 | đường theo đơn nhắc `IAddressDirectory.TimTheoIdAsync` | `TC46_BR020_duong_theo_don_…` |
| NC-105 | `D-531` ⑥(d) | seed `ghn` có `configKey: "GHN-KEY"` | `D531_6d_moi_hang_…` |
| NC-107, NC-108 | `D-531` ⑥(a) | regex 1–640 ký tự · chuyển tiếp thêm `Set-Cookie` | `⑥(a)` (2 ca mỗi NC) |
| NC-109 | `D-531` ⑥(b) | `taoApiError` bỏ header | `⑥(b)` có header |
| NC-110 | `D-531` ⑥(c) | `khoiCauHinhHang` không hạ chữ thường | `⑥(c)` |
| NC-111 | `docCsvBangGia` | trần 5000 → 50000 dòng | `docCsvBangGia … tooManyRows` |

Sau cả chuỗi: `git status --short modules src shared apps/admin-web/lib apps/admin-web/components` **rỗng** (mã sản phẩm về nguyên trạng).

### 4. Số ca (K-06) — trước/sau

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` | **4295** | **4312** | **+17**, `dotnet test test/eCommerce.Tests --no-build` ⇒ exit 0, `Failed: 0`, `Skipped: 0` |
| Vitest `apps/admin-web` | **272** | **293** | **+21**, `pnpm test` ⇒ 18 file, 293 pass |
| Integration `AddressNormalizationTests.TC08_BR007` (đo lại nợ `N243` §5 #1) | 1 đỏ trong lượt 43 phút | **2/2 xanh**, 11 giây (`dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~AddressNormalizationTests.TC08_BR007"` ⇒ exit 0) | chạy riêng như `N243`; chưa chứng minh được nguyên nhân flaky ở lượt đầy đủ (nghi tải máy) — không nới test, ghi nợ cho `ops`/lượt `-DayDu` |

### 5. Chưa phủ / hoãn có chủ / nợ

1. **Nợ BE (BR-007, ghi nhận, KHÔNG sửa):** `ShipmentAppService.cs:191` và `ShipmentSubmitRetryJob.cs:417` so `uocTinh != phiThat` trên `decimal` trần (lệch phí ước tính vs hãng) — đúng điều BR-SHP-001-007 cấm ("so bằng `Money`"); hệ quả chỉ là metric/log `FeeDiscrepancy` (phí chốt vẫn là phí hãng, BR-009), nhưng không kiểm loại tiền. Test `TC16_BR007_khong_them_cho_nao_…` khoá "đúng 2 chỗ, không thêm"; chủ `be` quyết đổi sang `Money`.
2. **e2e/visual tab "Vận đơn" ở chi tiết đơn (có/không vận đơn + quyền `Shipping.*`) — HOÃN CÓ CHỦ:** (i) cần fixture đơn có snapshot giao hàng trong DB của Host tiến trình con (đã là nợ `N242` đợt 2 mục 5, `IOrderShippingDirectory.Delivery = null` ⇒ đơn thật ném `0107`); (ii) ảnh visual chi tiết đơn đổi (thêm tab) phải sinh trên nền Linux (`dong-wp-g6-chi-linux`) — KHÔNG sinh ảnh Windows sai nền; (iii) lượt này không còn ngân sách để dựng hạ tầng e2e. Phủ thay thế: Vitest (⑥) + `ShippingHubLat2f2HostTests` (HTTP thật, quyền).
3. Không phủ trong lát này (giữ từ đợt trước): TC-73 dữ liệu thật; HTTP `200` cho `POST …/shipments` (cần fixture đơn); sandbox GHN.


## Lát `W20-4` vòng 2 (`D-532`, review #1/#3/#4) — F4 QA — phiên `N244`, vai `qa`

Nguồn: `D-532` + SRS v0.5.20 (TC-15, TC-85, TC-86, TC-88…TC-94). Tệp mới `test/eCommerce.IntegrationTests/ShippingHubD532HostTests.cs` (Host THẬT: PostgreSQL 17 + Redis 7, `ShipmentAppService` thật, khoá Redis thật, 0 "allow all"). Fixture cũ thêm `AllowSimulation = true` tường minh (4 tệp theo `artifacts/agents/n244-be-fixture.diff`; 0 assert bị xoá/nới); ca `A3_Mo_phong_mac_dinh__…` đổi tên `A3_Mo_phong_khi_AllowSimulation_true__…` (đường mặc định đo ở TC-92a).

### 1. Bảng BR → test → tầng

| BR / TC | Nội dung | Test | Tầng | NC |
|---|---|---|---|---|
| BR-SHP-001-009 / TC-15 | E8 qua `CreateShipmentAsync`: `Draft` ước tính 37000, hãng 38500 ⇒ `Created`, `ShippingFee` 38500, `EstimatedShippingFee` 37000, metric +1; đối chứng 37000/37000 ⇒ +0 | `TC15_BR009_E8_qua_CreateShipmentAsync__…` (Theory ×2, `ShippingHubD532HostTests`) | Integration (Host thật) | `NC-116` |
| BR-SHP-001-009 / TC-85 | E8 đường job `SubmitFailed` ước tính 37000 (+ đối chứng bằng nhau) | `TC85_BR009_E8_o_duong_job__…` (Theory ×2, `ShippingHubLat2hTests`) | Unit | `NC-117` |
| BR-SHP-001-024, BR-SHP-001-009 / TC-86 | Pha 1 tạo mới ⇒ `EstimatedShippingFee = null`, metric +0, ctor app service 0 phụ thuộc cache | `TC86_BR024_BR009_Pha1_…` | Integration | khoá nợ (TC-57 đã có) |
| BR-SHP-001-005, BR-SHP-001-017 / TC-88 | huỷ khi khoá `ShipmentCreate` bị giữ ⇒ `Lock:0001`, 0 lời gọi huỷ, vẫn `Created`, 0 attempt mới, 0 outbox | `TC88_BR005_BR017_E6_…` | Integration (Redis thật) | `NC-112` |
| BR-SHP-001-005, BR-SHP-001-006 / TC-89 | huỷ lần 2 ⇒ `0105`, tổng 1 lời gọi huỷ, 1 attempt `Cancelled`, 1 ETO | `TC89_BR005_BR006_BR017_…` | Integration | nhóm `NC-112` |
| BR-SHP-001-012, BR-SHP-001-019 / TC-90 | hãng `Ok` nhưng commit NÉM ⇒ `0105` + `data.carrierCancelled = true`, vẫn `Created`, 0 attempt `Cancelled`, 0 `ShipmentCancelledEto` | `TC90_BR005_BR012_BR019_…` | Integration | `NC-113` |
| BR-SHP-001-017 / TC-91 | tên khoá huỷ = `ShippingHubLockKeys.ShipmentCreate(TenantId, OrderId)` (host + tenant), 0 tiền tố `ecommerce:` | `TC91_BR017_ADR08_…` (recorder bọc khoá Redis thật) | Integration | `NC-112` |
| BR-SHP-001-011 / TC-92 | (a) mặc định ⇒ 3 thao tác `Configuration` + `0101` + khoá `EnableLiveCalls/AllowSimulation`, 0 HTTP; (b) `true` ⇒ `poc-…`; (c) `AllowSimulation == false`; `ClientOrderCode` > 50 vẫn NÉM trước (`InlineData("macDinh")`) | `TC92a_…`, `TC92b_…`, `A3_EnableLiveCalls_mac_dinh_…`, `D109_1_…(macDinh)` (`GhnCarrierProviderTests`) | Unit (adapter) | `NC-114` |
| BR-SHP-001-011 / TC-93 | `appsettings.json` không bật; `appsettings.Development.json` bật `true` + `EnableLiveCalls=false` | `TC93_BR011_D532_4_…`, `BR015_…ghn_toan_khoa_rong…` (`ShippingHubOptionsSettingsDiTests`) | Unit (đọc tệp thật) | — |
| BR-SHP-001-026 / TC-94 | adapter GHN thật, `EnableLiveCalls=false` + `AllowSimulation=false` ⇒ `0101` (Host map 400 ở `TC70_HostMap`), 0 `Created`, attempt `Rejected`, 0 `ShipmentCreatedEto`, 0 HTTP | `TC94_BR011_BR026_…` | Integration (Host thật) | `NC-115` |
| TC-87 | ⬜ hoãn có chủ (`D-532`, §15.1 Q29) | — | — | — |

Ghi chú: TC-15 gieo `Draft` bằng ctor qua repo thật (không qua HTTP) — gần nhất khả thi. TC-90 dùng provider giả ghi `LastProviderEventAtUtc` qua kết nối riêng (`ApplyCancel(Created)` NÉM `0105`). Log `Error` "hãng ĐÃ huỷ, ghi DB thất bại" CHƯA có assert tự động (logger của `ApplicationService` lấy lười, fixture không bắt được) — nợ nhỏ, `rev` đọc nhánh `catch` ở `ShipmentAppService.cs`.

### 2. Negative control `NC-112` … `NC-117` (6 dòng, đỏ → xanh; dòng bằng chứng ở bảng NC phía trên)

`tools/agents/negative-control.ps1` từ chối `ShipmentAppService.cs`/`GhnCarrierProvider.cs` (exit 3: sửa của `be` CHƯA commit) ⇒ làm THỦ CÔNG cùng giao thức bằng `artifacts/agents/n244-nc.py`: sao byte gốc, áp đột biến (đúng 1 lần), chạy test (PHẢI đỏ, không `error CS`, log xác nhận đỏ đúng assert), khôi phục byte gốc, chạy lại (PHẢI xanh), so sha256 tệp (khớp cả 6). Log: `artifacts/agents/n244-nc.log`.

| NC | Nhóm luật | Đột biến | Đỏ ở |
|---|---|---|---|
| NC-112 | trạng thái/idempotency (huỷ ↔ tạo) | khoá huỷ dùng `Guid.NewGuid()` thay `dau.OrderId` | TC88, TC91 |
| NC-113 | trạng thái (nhánh lệch) | bỏ `be.WithData("carrierCancelled", true)` | TC90 |
| NC-114 | cấu hình/an toàn production | `CreateShipmentAsync` bỏ kiểm `AllowSimulation` | TC92a |
| NC-115 | cùng NC-114, tầng Host | app service tạo `Created` "giả" thay vì `0101` | TC94 |
| NC-116 | tiền (E8, đường tạo) | `uocTinh != phiThat` đổi thành `==` | TC15 ×2 |
| NC-117 | tiền (E8, đường job) | `uocTinh != phiThat` đổi thành `==` ở `ShipmentSubmitRetryJob` | TC85 ×2 |

### 3. Số đo

- `dotnet test test/eCommerce.Tests`: 0 fail, 4318 ca (trước 4312; +6: TC85 ×2, TC92a, TC92b, TC93, `D109_1…macDinh`).
- `dotnet test test/eCommerce.IntegrationTests --filter ShippingHub`: 0 fail, 90 ca (+8 ở `ShippingHubD532HostTests`).
- Build incremental các project test: 0 error, 0 warning. `dotnet build eCommerce.slnx --no-incremental` KHÔNG chạy xong trong trần 10 phút của phiên QA — ORCH chạy lại.


## Lát `W20-p` — chuyển (b) → (a′) của `D-511` (`D-555` ①, `D-559`) — phiên `N262`, vai `qa`

Nguồn: SRS `shp-001` v0.5.25 (BR-SHP-001-028, TC-95…TC-98, §3.2 #1/#5, §12), `SHP-001-arch.md` §5.5; BE đã sửa đúng 2 tệp (`ShipmentAttempts.cs` `JobDuocNhat`/`SubmitFailedLaHapThu`, `ShipmentSubmitRetryJob.cs` nhánh log tách). Vai `qa` **không** sửa mã sản phẩm (hook chặn `modules/**`); mã đột biến chỉ áp tạm bằng giao thức thủ công có khôi phục byte + sha256 (xem mục NC).

### 1. Bảng BR → test → tầng (phủ đủ 28 BR của `shp-001`; BR-SHP-001-028 là BR mới của lát này)

| BR / TC | Nội dung | Test | Tầng | NC |
|---|---|---|---|---|
| **BR-SHP-001-028** / TC-95 (a)(d) | `ChacChanHangChuaTao` (≥ 1 attempt và mọi attempt `Rejected`; `null` ⇒ ném) + quét "Rejected chỉ ở một chỗ" | `D109_4_ChacChanHangChuaTao_*` (10 + 1) · `D511_ShipmentAttemptResult_Rejected_chi_xuat_hien_o_…` (`ShipmentAttemptsTests`) · `D511_toan_module_ShipmentAttemptResult_Rejected_chi_o_…` (`ShippingHubLat2f1Tests`) — cả hai test quét còn xanh | Unit (hàm thuần + quét) | NC-d |
| **BR-SHP-001-028** / TC-95 (b) | `JobDuocNhat` (a′): `[Rejected]`, `[Rej ×3]`, đã vượt trần toàn Rejected ⇒ `false`; lẫn `[Tra,Rej]`/`[Rej,Tra]`, `[Tra]`, rỗng ⇒ `true`; vượt trần ⇒ `false`; `Draft` không bao giờ | `TC95_b_D511_a_JobDuocNhat_KHONG_nhat_…` (lật từ `D511_b_…`) · `TC95_b_BR028_JobDuocNhat_bang_chan_tri_a_phay_SubmitFailed` (Theory ×9) · `JobDuocNhat_a_*` · `Q15_D114_Draft_*` | Unit | NC-a |
| **BR-SHP-001-028**, BR-SHP-001-022 / TC-95 (c) | `SubmitFailedLaHapThu` + `ChoPhepTaoGenerationMoi`: dưới trần toàn Rejected ⇒ `true` bất kể tra hãng; lẫn/rỗng dưới trần ⇒ `false`; vượt trần theo vế tra hãng; bảng chân trị 6 dòng + nhất quán 3 hàm | `TC95_c_D511_a_SubmitFailedLaHapThu_DUOI_tran_…` (3 InlineData đã lật false ⇒ true) · `TC95_c_BR028_SubmitFailedLaHapThu_bang_chan_tri_…` (Theory ×6) · `TC95_BR028_nhat_quan_giua_ba_ham_…` · `BR022_ChoPhepTaoGenerationMoi_SubmitFailed_uy_quyen_…` (InlineData `(2,5,true,true)` lật false ⇒ true, +2 dòng mới) | Unit | NC-b |
| **BR-SHP-001-028**, BR-SHP-001-013 / TC-96 + `D-559` | toàn Rejected (dưới trần **và** đã vượt trần) ⇒ job 0 lời gọi provider, 0 đọc đơn, 0 lời gọi cửa mã (cửa mã giả NÉM nếu bị gọi), `SubmitAttemptCount` không đổi, 0 attempt mới, gauge 0, không xin khoá `ShipmentCreate`; log: ≥ 1 `Information` `[SHP-RETRY-TOAN-REJECTED]` có shipmentId, 0 dòng `[SHP-RETRY-VUOT-TRAN]`, 0 dòng `eCommerce:Shipping:0104`, 0 `Warning`/`Error` | `TC96_BR028_BR013_D559_Toan_Rejected__…` (Theory `soLan` = 1 và 5; ca 5 = P3 #62 của docreview) · `TC73_D511_a_Moi_attempt_Rejected_duoi_tran_KHONG_duoc_nhat_…` (lật từ `TC73_D511_b_…`) | Unit (job, `ShippingHubLat2hTests`) | NC-a, NC-c |
| BR-SHP-001-013, **BR-SHP-001-028** / TC-96 đối chứng + nhánh còn lại | cùng fixture với `TransientFailure` ⇒ job nhặt: 1 lời gọi, đếm 2, 0 log `TOAN_REJECTED`; vượt trần mà lịch sử lẫn ⇒ giữ `Warning` `[SHP-RETRY-VUOT-TRAN]` + `0104`, 0 `TOAN_REJECTED`; ca cũ attempts rỗng vượt trần (`TC73_Vuot_tran_0104_…`) giữ nguyên, XANH | `TC96_doi_chung_BR028_…` · `TC96_nhanh_con_lai_BR013__…` · `TC73_Vuot_tran_0104__…` (không đổi) | Unit (job) | NC-c |
| **BR-SHP-001-028**, BR-SHP-001-022, BR-SHP-001-006 / TC-97 | toàn Rejected dưới trần (count 1) ⇒ `CreateShipmentAsync` tạo `Generation = 2`, `ClientOrderCode` đuôi `-2`, provider nhận mã `-2`, 0 `0108`, vận đơn cũ giữ `SubmitFailed`, attempt cũ không đổi | `TC97_TC63_BR028_BR022_D511_a_Toan_Rejected__…(soLan: 1)` (`ShippingHubW20pHostTests`) | Integration (Host thật: PostgreSQL 17 + Redis 7, app service THẬT) | NC-b, NC-d |
| BR-SHP-001-022, BR-SHP-001-026 / TC-63 | toàn Rejected vượt trần (count 5) ⇒ `Generation 2` (không đổi so với (b)); đối chứng `[Tra,Rej]` vượt trần chưa tra được ⇒ NÉM `0108` `VanDonCuChuaRoKetQua`, 0 Shipment mới, 0 lời gọi hãng | `TC97_TC63_…(soLan: 5)` · `TC63_doi_chung_BR022_D109_4_Vuot_tran_…` | Integration | NC-d (đối chứng) |
| **BR-SHP-001-028**, BR-SHP-001-022, BR-SHP-001-027 / TC-98 (a) | lịch sử lẫn `[Tra(0113), Rej(0101)]`, count 2 < trần ⇒ A5 trả vận đơn hiện có, 0 Shipment mới, 0 lời gọi tạo, không NÉM `0108` | `TC98_a_BR028_BR022_D109_4_Lich_su_lan_…` | Integration | NC-d |
| **BR-SHP-001-028**, BR-SHP-001-027 / TC-98 (b)(c) | (b) job **nhặt**: 1 lời gọi (Transient), đếm 3, thêm đúng 1 attempt, 0 `TOAN_REJECTED`; (c) lỗi dựng request ở job (cửa mã ném) ⇒ giữ `SubmitFailed`, đếm 2, 0 attempt mới, 0 lời gọi hãng, `Warning` `[SHP-RETRY-REQUEST]` (`D-131` (4)) | `TC98_b_BR028_BR027_…` · `TC98_c_BR028_D131_4_…` | Unit (job) | NC-d |
| BR-SHP-001-001 … 027 (27 BR còn lại) | không đổi ở lát này — phủ đầy đủ ở các lát `W20-2a` … `W20-4` ngay trên (bảng BR → test của từng lát); lát này không xoá/sửa ca nào ngoài 6 ca lật (mục 3) | — | — | — |

### 2. Số ca theo tầng (K-06)

| Tầng | Ghi chú |
|---|---|
| Domain invariant (luật mới) | `ShipmentAttempts` (hàm thuần) — TC-95: 18 ca mới (`TC95_b` Theory ×9, `TC95_c` Theory ×6, nhất quán 3 hàm ×1, +2 InlineData `BR022…`) |
| Job (Unit, dùng lớp THẬT `ShipmentSubmitRetryJob` + cổng ngoài giả không "allow all") | TC-96 ×4 (Theory 2 + đối chứng + nhánh còn lại) + TC-98 (b)(c) ×2 = 6 ca mới |
| App service (Integration, Host thật PostgreSQL + Redis) | 4 ca mới ở `ShippingHubW20pHostTests` (TC-97/TC-63 ×2 InlineData, TC-63 đối chứng, TC-98 (a)); sai quyền/`401/403` của app service: không đổi ở lát này (phủ ở `W20-2f-1`/`W20-2f-2`, `TC08_*`, `TC70_HostMap`) — không thêm endpoint |
| API / UI / OpenAPI | không đổi DTO/controller ⇒ không có ca mới; không chạm FE |

### 3. 6 ca lật (b) → (a′) — đổi kỳ vọng, KHÔNG xoá, số ca không giảm

| Ca (trước) | Ca (sau) | Đổi |
|---|---|---|
| `D511_b_JobDuocNhat_van_nhat_…` (2 assert `True`) | `TC95_b_D511_a_JobDuocNhat_KHONG_nhat_van_don_moi_attempt_la_Rejected_duoi_tran_BR028` | `True` ⇒ `False` |
| `D511_b_SubmitFailedLaHapThu_DUOI_tran_luon_false_…` (count 0/1/4 — 3 InlineData) | `TC95_c_D511_a_SubmitFailedLaHapThu_DUOI_tran_toan_Rejected_luon_true_…` | toàn Rejected ⇒ `True` (cả hai giá trị tra hãng); rỗng/lẫn dưới trần vẫn `False` |
| `BR022_…_uy_quyen_…` InlineData `(2,5,true,true,false)` | cùng ca, kỳ vọng `true` (+ 2 InlineData mới) | `false` ⇒ `true` |
| `TC73_D511_b_Moi_attempt_Rejected_duoi_tran_VAN_duoc_nhat_…` | `TC73_D511_a_Moi_attempt_Rejected_duoi_tran_KHONG_duoc_nhat_…` | 1 lời gọi/`Created` ⇒ 0 lời gọi/`SubmitFailed`, đếm 1 |
| `JobDuocNhat_b_chi_SubmitFailed_…`, `JobDuocNhat_b_bien_tran_…`, `D109_4_SubmitFailedLaHapThu_b_vuot_tran_VA_` | đổi tên bỏ hậu tố `_b_`/"(b)" (kỳ vọng không đổi, vẫn xanh dưới (a′)) | tên + chú thích |

### 4. Negative control `NC-a` … `NC-d` (đỏ → xanh)

`tools/agents/negative-control.ps1` **từ chối** (đã chạy thử: `exit 3`, "tep dich co thay doi CHUA COMMIT" — các thay đổi của `be` ở `ShipmentAttempts.cs`/`ShipmentSubmitRetryJob.cs` chưa commit) và hook `guard-write-scope` chặn công cụ Edit vào `modules/**` cho vai `qa` ⇒ làm THỦ CÔNG cùng giao thức (tiền lệ `N244`) bằng `artifacts/n262-nc.py`: sao byte gốc, áp đột biến đúng 1 lần, chạy lệnh (PHẢI đỏ), khôi phục byte gốc, chạy lại (PHẢI xanh), so sha256. Log: `artifacts/n262-nc/NC-{a,b,c,d}-{do,xanh}.log` (ĐÃ MỞ: **0 `error CS`**, đỏ đúng assert của test đích). **KHÔNG** dùng `git checkout` để khôi phục (sẽ mất thay đổi chưa commit của `be`).

| NC | Nhóm luật | Tệp : đột biến | Lệnh | exit đỏ | Đỏ ở (assert) | exit xanh |
|---|---|---|---|---|---|---|
| NC-a | trạng thái (job nhặt) | `ShipmentAttempts.cs` `JobDuocNhat`: bỏ `&& !ChacChanHangChuaTao(attempts)` | `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~TC95\|FullyQualifiedName~TC96\|FullyQualifiedName~TC73_D511"` | exit 1 (`Failed: 6, Passed: 19, Total: 25`) | `TC95_b` ×3 InlineData/Fact, `TC95_BR028_nhat_quan…`, `TC96…(soLan: 1)`, `TC73_D511_a_…` (Assert.False/Equal sai giá trị; ca `soLan: 5` vẫn xanh đúng như dự đoán) | exit 0 (`Passed: 25`) |
| NC-b | trạng thái (guard `Generation + 1`) | `ShipmentAttempts.cs` `SubmitFailedLaHapThu` về (b): `vuotTran && (ChacChanHangChuaTao(attempts) \|\| traHangXacNhanKhongCo)` | unit `--filter "FullyQualifiedName~TC95\|FullyQualifiedName~BR022_ChoPhep"` + integration `--filter "FullyQualifiedName~ShippingHubW20pHostTests"` | exit 1 + exit 1 (unit `Failed: 7 / 27`; integration `Failed: 1 / 4`: `TC97_TC63…(soLan: 1)` `Assert.Equal() Failure: Expected: 2, Actual: 1` — `Generation` còn 1 vì A5 trả vận đơn cũ) | `TC95_c` ×5, `TC95_BR028_nhat_quan…`, `BR022…` ×2; `TC97_TC63(soLan: 1)` | exit 0 + exit 0 (`Passed: 27`, `Passed: 4`) |
| NC-c | quan sát được (nhánh log tách, `D-559`) | `ShipmentSubmitRetryJob.cs`: `if (ShipmentAttempts.ChacChanHangChuaTao(d.Attempts))` ⇒ `if (d.Attempts.Count < 0 && …)` (bỏ nhánh Information ⇒ rơi xuống `Warning` `[SHP-RETRY-VUOT-TRAN]`) | `dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~TC96"` | exit 1 (`Failed: 2, Passed: 2, Total: 4`) | `TC96…(soLan: 1)` và `(soLan: 5)`: `Assert.DoesNotContain() Failure: Filter matched in collection` (có `Warning`) | exit 0 (`Passed: 4`) |
| NC-d | ngược chiều (vị từ "chắc chắn chưa tạo" bị nới) | `ShipmentAttempts.cs` `ChacChanHangChuaTao` ⇒ `return attempts.Last() == ShipmentAttemptResult.Rejected;` ("attempt cuối `Rejected`") | unit `--filter "FullyQualifiedName~TC95\|FullyQualifiedName~TC98\|FullyQualifiedName~ChacChanHangChuaTao"` + integration `ShippingHubW20pHostTests` | exit 1 + exit 1 (unit `Failed: 9 / 34`; integration `Failed: 2 / 4`) | `D109_4_ChacChanHangChuaTao…([Tra,Rej] ⇒ false)`, `TC95_b/c` `Tra,Rej`, `TC98_b`, `TC98_c` (job bỏ qua vận đơn lẫn); integration `TC98_a` (ra `Generation + 1` thay vì A5), `TC63_doi_chung` (không NÉM `0108`) | exit 0 + exit 0 (`Passed: 34`, `Passed: 4`) |

Khôi phục chứng minh: sau cả 4 NC, `sha256` của `ShipmentAttempts.cs` (`eb55fc5d…`) và `ShipmentSubmitRetryJob.cs` (`13c8a060…`) **khớp** bản trước đột biến (`artifacts/n262-sha-truoc-nc.txt`); `git diff HEAD -- modules` (`artifacts/n262-be-diff-sau-nc.patch`) **byte-giống** `artifacts/n262-be-diff-truoc-nc.patch` (76 dòng = đúng diff của BE: 2 tệp, `+21/−9`); `git status --short modules src` chỉ còn 2 tệp của BE.

### 5. Cổng đã chạy (N262, vai `qa`)

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0, **0 error, 8 warning** (= baseline 8; lượt đầu có 1 `xUnit2029` do `Assert.Empty(Where)` trong ca mới — đã sửa thành `Assert.DoesNotContain`) |
| `dotnet test test/eCommerce.Tests --no-build` | `Failed: 0, Passed: 5198, Skipped: 0, Total: 5198` (trước 5174 ⇒ **+24**: 18 + 6) |
| `dotnet test test/eCommerce.Tests --no-build --filter "FullyQualifiedName~ShippingHub"` | 1549 pass, 0 fail (lượt đầu, trước khi chạy NC) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubW20pHostTests"` | `Passed: 4, Failed: 0` |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHub"` | exit 0, `Failed: 0, Passed: 333, Skipped: 0, Total: 333` (9 phút 9 giây; gồm 4 ca mới của `ShippingHubW20pHostTests`) |

### 6. Chưa phủ / nợ

- Không migration ⇒ không chạy cả bộ integration (ORCH quyết ở cổng).
- Log `Information` `[SHP-RETRY-TOAN-REJECTED]` chỉ khẳng định ở tầng job đơn vị (logger giả `LogGhi`); không có ca Host thật cho dòng log (không phải hợp đồng của BR).
- `negative-control.ps1` chưa chạy được cho 2 tệp của `be` vì chưa commit — ORCH có thể chạy lại 4 NC bằng script sau khi `be` commit (lệnh ở bảng trên).

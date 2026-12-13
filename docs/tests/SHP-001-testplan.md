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

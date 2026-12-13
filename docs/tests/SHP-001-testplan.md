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

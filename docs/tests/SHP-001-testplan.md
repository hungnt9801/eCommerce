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

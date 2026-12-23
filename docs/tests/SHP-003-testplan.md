# Testplan `SHP-003` — COD thu hộ / đổi COD / lệch tiền (WP-28, hàng `W28-4`, phiên N292, 23/12/2026)

- SRS: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` · arch: `docs/features/shipping/SHP-003-arch.md`
- Nhánh: `feat/gd3-wp28-cod` (bản sửa sau review vòng 1 ở commit `3950a126`).
- Viết tắt tầng: U = `test/eCommerce.Tests` · I = `test/eCommerce.IntegrationTests` (PostgreSQL thật) · V = Vitest · E = Playwright.

## 1. Phủ BR

| BR | Test (tên method / tiêu đề ca) | Tầng |
|---|---|---|
| BR-01 | `BR01_CodAmount_cua_van_don_chi_doi_qua_mot_cua_sau_khi_hang_xac_nhan` (mới), `TC09_trang_thai_van_don_khong_cho_doi_thi_0302`, `Yeu_cau_hang_can_OTP__ghi_dong_goi_hang_1_lan_ra_OtpSent` | U |
| BR-02 | `TC27_BR02_khong_hard_code_tham_so_hang`, `BR02_options_Cod_mac_dinh_la_chua_cau_hinh_va_bind_du_truong`, `TC02_hang_khong_can_OTP__doi_mot_buoc_roi_doc_lai_moi_Confirmed` | U |
| BR-03 | `TC01_luong_OTP_hai_buoc__verify_doi_roi_doc_lai_moi_Confirmed`, `BR03_BR05_MarkOtpSent_dat_han_theo_TTL__hang_khong_can_OTP_NEM_0302__OtpFailed_khong_duoc_gia_han` | U |
| BR-04 | `TC05_OTP_khong_ro_ra_dau_ca`, `TC05_OTP_chi_co_o_DTO_vao_va_mang_DisableAuditing`, `TC05_audit_that_khong_chua_OTP`; E `OTP: ô mật khẩu, chặn sao chép/cắt/kéo` | U · I · E |
| BR-05 | `TC10_qua_TTL_thi_OtpExpired_0303_0_loi_goi__dung_han_van_con_hieu_luc`, `BR05_qua_han_OTP_khong_duoc_nhap__chi_dong_duoc_khi_da_qua_han` | U |
| BR-06 | `TC11_sai_5_lan_thi_lan_5_ra_0306_OtpExpired__lan_6_ra_0303_khong_goi_hang`, `TC11_nhap_sai_dong_thoi__moi_loi_goi_hang_deu_duoc_dem__khong_qua_5` | U · I |
| BR-07 | `TC12_vuot_nguong_thi_cho_duyet__duyet_xong_goi_hang_ngay_khong_quay_lai_cho_duyet`, `TC13_tu_duyet_theo_Setting`, `TC15_yeu_cau_thu_4_trong_ngay_thi_0304`, `TC43_d_ve_0_luon_cho_duyet_du_chenh_duoi_nguong__duyet_xong_chay_tiep`, `BR07_CodApprovalPolicy` | U |
| BR-08 | `TC14_ly_do_yeu_cau_thieu_hoac_ngan_thi_0312`, `BR08_EnsureReason`, `TC01_TC03_TC56_sai_mot_lan_roi_dung__Confirmed_du_audit` | U · I |
| BR-09 | `TC06_so_tien_theo_so_nguyen_dong`, `TC40_COD_le_thi_0111_khong_lam_tron`, `TC62_a_so_am_thi_0308_khong_phai_ArgumentOutOfRange`, `TC31_0_so_sanh_bang_bang_tren_tien_trong_module`, `TC41_dung_mot_ham_decimal_sang_long` | U |
| BR-10 | `BR10_A1_doc_lai_khong_khop_thi_Unknown_va_lech_CodAdjustNotApplied`, `TC07_hang_bao_thanh_cong_ma_doc_lai_ra_so_cu_thi_Unknown_khong_nem_COD_giu_nguyen`, `TC44_hang_khong_doc_lai_duoc_thi_0101`, `TC29_CHECK_ShpCodAdjustments_chan_o_DB_khi_bo_qua_tang_ung_dung` | U · I |
| BR-11 | `TC19_client_nem_o_buoc_verify__Unknown_0309_khong_thu_lai`, `D637_2_xung_dot_xmin_hai_lan__nem_0309_goc_sau_hai_lan_thu_ghi`, `D645_xung_dot_xmin_dong_ShpCodRecords__Unknown_roi_doi_soat_Confirmed`, `D645_xung_dot_dong_ShpCodRecords_that__Unknown`, `D645_xung_dot_xmin_hai_lan__0_dong_lech`, `BR11_CloseUnknown_chi_tu_Unknown_ghi_nguoi_dong__Requested_OtpSent_NEM_0302`, `TC59_b_dong_tay__Failed_co_nguoi_dong_COD_giu_nguyen` | U · I |
| BR-12 | `TC04_gui_lap_cung_RequestKey_100_lan_va_10_luong_dong_thoi__1_dong_1_loi_goi_hang`, `TC58_a_cung_khoa_khac_so_tien_thi_Messaging_0001__ca_trong_guard_lan_sau_ThatBai`, `TC23_a_cung_ky_chay_2_lan__guard_khong_chay_lai`; `D646_guard_va_dong_COD_trong_mot_UoW_co_transaction`, `D646_guard_khong_chot_duoc__khong_de_ban_ghi__giao_lai_duoc`; E `gửi lại từ cùng một form giữ nguyên RequestKey`, `hãng từ chối số tiền rồi gửi lại cùng form` | U · I · E |
| BR-13 | `BR13_bang_canh_81_cap_dung_15_canh_SRS__canh_sai_NEM_0305_khi_dich_la_Requested_Rejected_con_lai_0302`, `TC18_Confirmed_sang_OtpSent_NEM_0302_muc_log_Error`, `TC17_dong_da_bi_luong_khac_ghi_trong_luc_goi_hang_thi_0309_khong_ghi_de` | U |
| BR-14 | `TC20_TC55_TC59a_so_thu_ba__giu_Unknown_1_dong_lech_qua_2_ky`, `BR14_khong_co_dong_doi_soat_thi_khong_Collected`, `TC63_a_TC21_ShipmentDelivered__Collected_chi_khi_da_khop__dung_1_ETO` | U · I |
| BR-15 | `TC22_job_doi_soat_khoa_ban__khong_nem_0_loi_goi`, `TC42_0_literal_bat_dau_ecommerce_trong_modules_ShippingHub`, `TC52_yeu_cau_va_xac_thuc_moi_thao_tac_1_khoa` | U |
| BR-16 | `TC25_Authorize_tran_cap_class_0_AllowAnonymous_va_bang_phu_du_method`, `TC25_TC26_route_quyen_va_UoW_dong_bo_controller_va_app_service`, `Ma_tran_quyen_8_route_COD` | U · I |
| BR-17 | `TC33_ma_loi_chi_o_ShippingHubErrorCodes_va_moi_ma_03xx_duoc_map_o_Host`, `TC68_0305_ra_409__thieu_quyen_ra_403` | U · I |
| BR-18 | `TC34_a_job_dieu_phoi_COD_khong_transaction`, `TC34_b_moi_Begin_trong_luong_COD_co_requiresNew`, `TC34_d_0_transaction_mo_trong_luc_cho_hang` | U · I |
| BR-19 | `M8_mo_hinh_co_dung_34_index_16_unique_14_thuong_4_FK_ten_dich_danh`, `M8_moi_unique_co_annotation_NullsDistinct_false_va_index_thuong_khong_co`, `TC49_toi_da_mot_yeu_cau_chua_hap_thu_moi_van_don__TenantId_NULL_va_tenant_cu_the`, `TC24_cach_ly_tenant__tenant_khac_khong_cham_duoc` | U · I |
| BR-20 | `TC28_6_metric_dung_ten_SRS_13__deu_co_diem_phat` | U |
| BR-21 | `TC35_a_so_cu_lech_thi_0013__giu_nguyen`, `TC36_a_cung_su_kien_hai_lan__doi_dung_1_lan`, `TC38_CodAdjustmentConfirmedEto_co_handler_Sales`, `TC39_Sales_khong_phat_ETO_COD__handler_khong_doi_trang_thai_don`, `TC37_doi_COD_Confirmed_roi_tao_lai__Generation_2_mang_COD_moi` | U · I |
| BR-22 | `BR22_tap_chua_hap_thu_la_0_1_2_3_6`, `TC49_TC58a_yeu_cau_mo_chan_yeu_cau_khac__tu_choi_giai_phong_cho`, `TC50_E17_CodAmount_bi_doi_giua_chung__khong_ghi_de_Unknown_0314` | U · I |
| BR-23 | `TC65_theo_ky_dung_tap_D125_trang_khong_lap_khong_sot_cach_ly_tenant`, `TC66_a_dung_2_method_khong_phai_app_service_0_route`, `TC67_theo_ma_khong_loc_trang_thai_cach_ly_1_SQL_cho_1000_ma` | U · I |

- Tổng BR: 23 · đã phủ: 23 · chưa phủ: 0.
- Phủ **một phần** (không giả vờ đủ):
  - BR-14, đường `CodLineMatchedEto` ⇒ `Collected`: `TC-63` (b), `TC-64` (c)(d), `TC-21` (c)(d) thuộc WP-29 (`D-627`).
  - `TC-21` (a)(b) phần "có Discrepancy" và "`0310` nếu cố chuyển": chờ người (`SHP-003-AQ7`).
  - Hành vi của `D-638`/`D-640`/`D-641`/`D-642` chưa ký ⇒ không có ca; `D-642` chưa có ca tái hiện.
  - Chưa có adapter COD hãng thật (`D-630`) ⇒ mọi ca chạy với hãng giả; không ca nào đo sandbox GHN/GHTK.

## 2. Số ca theo tầng (K-06)

| Tầng | Lệnh | Mốc đầu phiên | Sau |
|---|---|---|---|
| U | `dotnet test test/eCommerce.Tests --no-build` | 5624 | 5629/5629, exit 0 (sau review vòng 1: +3 ca) |
| V | `pnpm test` (apps/admin-web) | 393 | 396/396, exit 0 |
| I | `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ShippingHubCod\|FullyQualifiedName~SalesCodAdjustment"` | 942 | +6 ca sau review vòng 1 (948, số tính, chưa đếm bằng lệnh); tập lọc 95/95, exit 0; **cả bộ không chạy lại** |
| E | `pnpm exec playwright test` | 33 | 42 ca: 41 xanh + 1 đỏ do lỗi chờ hydrate của chính ca mới; sau sửa, `-c e2e/cod/playwright.cod.config.ts --repeat-each=3` 27/27. Sau review vòng 1: thêm 1 ca (43, chưa chạy nguyên bộ), cấu hình COD ×3 30/30, exit 0 |

Ca D-643 ⑥ / D-644 ⑥ / nợ N291 §5 #1: `e2e/tests/11-cod-thu-ho.spec.ts` (10 ca, API giả + BFF thật), `test/shp003-w28-4.test.ts` (3 ca). Dòng lệch hiện mã vận đơn / đường lùi (D-643 ⑥ ý ba): ca `D-643: tra được` sẵn có ở `lib/cod.test.ts`.
`D-608` ⑥: `D608_CodCollected_khong_module_nao_tieu_thu_va_khong_duong_nao_ghi_tien_da_ve` (quét mã nguồn, không phải đo runtime).

NFR: 001/002 `TC-51` · 003 `TC-05` · 004 `TC-04` · 005 `TC-30` · 006 `TC-31` · 007 `TC-52` · 008 `TC-53` · 009 `TC-54` · 010 `TC-55` · 011 `TC-32` · 012 `TC-24` · 013 `TC-56`.

## 3. Sau review vòng 1 (`D-645`, `D-646`, `SHP-003-{a,b,c}-review.md`)

| Phát hiện | Ca | Đỏ khi |
|---|---|---|
| A #1, `D-645` (1)(2): xung đột `xmin` của `ShpCodRecords` sau khi hãng trả lời | `D645_xung_dot_xmin_dong_ShpCodRecords__Unknown_roi_doi_soat_Confirmed` (U, 2), `D645_xung_dot_dong_ShpCodRecords_that__Unknown` (I, 2) | xung đột ghi không vào lưới `Unknown` |
| `D-645` (2): lần ghi `Unknown` cũng xung đột | `D637_2_xung_dot_xmin_hai_lan__…` (U), `D645_xung_dot_xmin_hai_lan__0_dong_lech` (I, 2; đếm đúng 2 lần thử ghi bằng sequence) | chỉ thử ghi một lần, hoặc dòng lệch không rollback |
| `D-645` (2): yêu cầu đã có kết quả do luồng khác ghi | `TC17_dong_da_bi_luong_khac_ghi_trong_luc_goi_hang_thi_0309_khong_ghi_de` (sẵn có) | ghi đè hoặc thêm dòng lệch |
| B #1, `D-646` (1): guard và dòng COD một transaction | `D646_guard_va_dong_COD_trong_mot_UoW_co_transaction` (U), `D646_guard_khong_chot_duoc__…` (I, 2) | guard chạy ngoài UoW hoặc UoW không transaction |
| `D-646` (2)(3): chạy lại cả UoW khi thua đua chèn | `Trung_dong_COD_theo_ten_thi_coi_nhu_da_co` (U), `ShipmentCreated_thua_dua_chen__23505_that_coi_nhu_da_co` (I, không sửa) | không chạy lại, hoặc `23505` bị che |
| C #1: `0308` rồi gửi lại cùng form | E `hãng từ chối số tiền rồi gửi lại cùng form` | bỏ câu "Đóng hộp thoại và mở lại để gửi số mới" ở `S0308`/`M0001`, hoặc đổi `RequestKey` |
| C #2: `Escape` khi lời gọi chưa xong | E `gửi lại từ cùng một form` chờ nút bật trước khi nhấn | (sửa đua thời gian của ca, không phải ca mới) |

Đổi khẳng định ca cũ, theo quyết định đã ghi:

- `D637_2_xung_dot_xmin_giu_nhu_cu` → `D637_2_xung_dot_xmin_hai_lan__nem_0309_goc_sau_hai_lan_thu_ghi`: `D-645` thay câu "xung đột `xmin` giữ như cũ" của `D-637` (2). Số lần thử ghi 1 → 2. Khẳng định "0 dòng lệch" chuyển sang tầng I vì UoW giả không rollback.
- `Trung_dong_COD_theo_ten_…`: số UoW 3 → 2 vì `D-646` gộp guard và lần chèn vào một UoW mỗi lượt; vẫn so bằng đúng, thêm "0 transaction còn mở".

**Negative control cho code sửa sau review** (chạy trên `3950a126`, dòng `W28-4-NC-13`…`NC-15b` ở bảng dưới): 6/6 đỏ → xanh. Log đỏ đã mở kiểm, 0 dòng `error CS`, đỏ ở khẳng định:

| Mã | Ca đỏ | Khẳng định đỏ |
|---|---|---|
| NC-13 (U) | 3/373: `D637_2_…hai_lan…`, `D645_xung_dot_xmin_dong_ShpCodRecords…` ×2 | số lần thử ghi 1 thay vì 2; yêu cầu còn `Requested`/`OtpSent` thay vì `Unknown` |
| NC-13I (I) | 4/4 ca `D645_…` | số lần thử ghi 1 thay vì 2; trạng thái 2 (`OtpSent`) hoặc 0 (`Requested`) thay vì 6 (`Unknown`) |
| NC-14 (U) | 1/373: `D646_guard_va_dong_COD_trong_mot_UoW_co_transaction` | (UoW, transaction) = (1, 0) thay vì (1, 1) |
| NC-14I (I) | 2/2 ca `D646_guard_khong_chot_duoc…` | còn 1 bản ghi guard thay vì 0 |
| NC-15a, NC-15b (E) | ca `hãng từ chối số tiền…` | thiếu câu hướng dẫn ở `S0308` (15a), ở `M0001` (15b) |

E chạy bằng `next dev` (`COD_E2E_DEV=1`, ghi đè `.next`); sau đó đã `pnpm build` lại (exit 1 ở bước `standalone` như đã biết) và chạy cấu hình COD 10/10, exit 0.

## Negative control

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-23 | W28-4-NC-2 | apps/admin-web/components/shipping/CodActions.tsx:215 | sinh RequestKey moi moi lan bam gui | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:123; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-3 | apps/admin-web/components/shipping/CodActions.tsx:198 | khong tu mo hop OTP khi OtpSent | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:145; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-4 | apps/admin-web/components/shipping/CodActions.tsx:396 | bo chan sao chep o OTP | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:161; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-5 | apps/admin-web/components/shipping/CodActions.tsx:228 | khong xoa OTP sau khi gui | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:161; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-6 | apps/admin-web/components/shipping/CodActions.tsx:183 | sau 0101 khong chuyen sang khoi chua cau hinh | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:203; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-7 | apps/admin-web/components/shipping/CodActions.tsx:260 | hop duyet khong hien loi server (0302) | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:216; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-8 | modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:481 | them duong doi CodAmount cuc bo (ghi de tay trang thai) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCodQaW284Tests; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-9 | modules/Sales/eCommerce.Sales.Application/OrderCodAdjustmentHandler.cs:51 | module ngoai ShippingHub dan toi CodCollectedEto | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCodQaW284Tests; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-10 | apps/admin-web/messages/vi.json:1944 | chu thich o COD quay ve cau cu (lien he van hanh) | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run test/shp003-w28-4.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-11 | apps/admin-web/components/shipping/OrderShipmentPanel.tsx:232 | them o nhap vao o COD (ADR-07) | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run test/shp003-w28-4.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-12 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodAppService.cs:93 | dong tay Unknown dung quyen Adjust thay CloseUnknown (BR-16, D-562) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCodAdjusterTests; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-1 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodReconciler.cs:149 | coi moi so hang la so cu | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-2 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodStaleRequestJob.cs:181 | khoa sai van don | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-4 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodStaleRequestJob.cs:205 | mot phan tu loi lam chet nhip | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-3 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodAdjuster.cs:369 | dong tay bo doi soat | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-5 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodStaleRequestJob.cs:193 | guard chay trong tenant | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-7 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodReconciler.cs:132 | khong doc duoc ma ghi dong lech | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2d2-NC-6q | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodStaleRequestJob.cs:164 | bo moc ApprovedAtUtc (cho truy van) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2f-NC-1 | modules/Sales/eCommerce.Sales.Domain/Order.cs:365 | bo kiem so cu | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~OrderCodAdjustment; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-3-NC-1 | apps/admin-web/lib/cod.ts:86 | hien nut duyet khong xet quyen | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run lib/cod.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-3-NC-2 | apps/admin-web/lib/cod.ts:126 | do dai ly do khong cat khoang trang | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run lib/cod.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-3-NC-3 | apps/admin-web/lib/cod.ts:120 | OTP nhan so chu so bat ky | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run lib/cod.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-3-NC-4 | apps/admin-web/lib/cod.ts:243 | tra van don khi thieu quyen | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run lib/cod.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-3-NC-5 | apps/admin-web/lib/cod.ts:177 | bo CorrelationId | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; pnpm exec vitest run lib/cod.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2e-NC-1 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodLedgerReader.cs:40 | dao chieu keyset (so Id cung moc; tang integration TC-65) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ShippingHubCodHostTests.TC65_theo_ky_dung_tap; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | 2b2-NC-4 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodAdjuster.cs:141 | bo tra phat lai truoc guard (idempotency, BR-12) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCodAdjusterTests; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-1 | apps/admin-web/components/shipping/CodActions.tsx:174 | bo single-flight (co dangChay + khoa nut) o gui() | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:83 11-cod-thu-ho.spec.ts:96 11-cod-thu-ho.spec.ts:112 11-cod-thu-ho.spec.ts:172; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-13 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodProviderStep.cs:141 | xung dot ghi khong vao luoi Unknown (D-645) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-14 | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodRecordHandlers.cs:47 | UoW boc guard va dong COD khong transaction (D-646) | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ShippingHubCod; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-13I | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodProviderStep.cs:141 | xung dot ghi khong vao luoi Unknown (D-645), tang PostgreSQL | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ShippingHubCodHostTests.D645; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-14I | modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodRecordHandlers.cs:47 | UoW boc guard va dong COD khong transaction (D-646), tang PostgreSQL | Set-Location D:\Projects\Tools\eCommerce; dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ShippingHubCodHostTests.D646; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-15a | apps/admin-web/messages/vi.json:1886 | bo cau huong dan dong va mo lai o S0308 | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:157; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | W28-4-NC-15b | apps/admin-web/messages/vi.json:1894 | bo cau huong dan dong va mo lai o M0001 | Set-Location D:\Projects\Tools\eCommerce\apps\admin-web; $env:COD_E2E_DEV='1'; pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts 11-cod-thu-ho.spec.ts:157; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

Ghi chú bảng trên:

- Các dòng `2d2`/`2e`/`2f`/`W28-3`/`2b2-NC-4` là **chạy lại** đột biến của handover-n288/n290/n291 để có exit code thật; chuỗi thay do QA dựng lại từ mô tả.
- `2d2-NC-6q`: đột biến đỏ là ở câu **truy vấn**. Đột biến cùng ý ở `ChonDich` (`CodStaleRequestJob.cs:216`) cho exit 0: đột biến tương đương, vì truy vấn đã lọc theo `ApprovedAtUtc` trước (log `artifacts/negative-control/20261223-150337-do.log`). Không tính.
- `2e-NC-1`: tầng U **không** bắt được đảo chiều so `Id` cùng mốc (exit 0 với `~ShippingHubCod`); chỉ `TC-65` (I) bắt. Một lượt dùng sai bộ lọc chạy 0 ca, script báo exit 2, không tính.
- Dòng `W28-4-NC-2`…`NC-7` ghi số dòng spec **trước** khi thêm hàm chờ hydrate; nay tương ứng `:123→133`, `:145→155`, `:161→172`, `:203→214`, `:216→227`. `NC-1` đã chạy lại trên bản hiện tại; `NC-2`…`NC-7` không chạy lại (khẳng định không đổi).
- Red log đã mở kiểm (đỏ vì khẳng định, không phải lỗi biên dịch): các ca `W28-4`, `W28-3`, `2f`, `2d2-NC-6q`, `2b2-NC-4`, `2e-NC-1`. `2d2-NC-1/2/3/4/5/7`: 0 dòng `error CS`, log có dòng `Failed!` với 1–5 ca đỏ trên 370.
- Handover-n288/n289 còn 19 đột biến khác (đỏ → xanh, không ghi exit code): không chạy lại, không tính vào bằng chứng ở đây.

## 4. Cổng đã chạy trong phiên

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error · 8 warning (bằng mốc) |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0 · 5626; sau review vòng 1: 5629 |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter` (tập COD) | exit 0 · 164 |
| `pnpm lint` / `typecheck` / `test` / `check:i18n` | exit 0 (lint 1 warning có sẵn ở `08-xuat-csv.spec.ts`) · 396 · vi 2311 = en 2311 |
| `pnpm build` | exit 1 ở bước copy `standalone` (`EPERM symlink`, lỗi Windows đã ghi `D-621`); biên dịch và sinh trang đạt |
| `pnpm exec playwright test` (DB riêng `ecommerce_w284_e2e`) | exit 1: 41/42, xem §2 |

Chạy lại sau bản sửa review vòng 1 (nội dung commit `3950a126`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error · 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0 · 5629/5629 |
| `dotnet test test/eCommerce.IntegrationTests` (lọc COD, xem §2) | exit 0 · 95/95 |
| `pnpm test` / `lint` / `typecheck` / `check:i18n` | exit 0 · 396 · lint 0 error (cảnh báo gần hết nằm ở `e2e/.run` do lượt chạy E trước sinh ra) · vi 2312 = en 2312 |
| `pnpm build` | exit 1 ở bước copy `standalone` (`EPERM symlink`, lỗi đã biết) |
| `pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts --repeat-each=3` | exit 0 · 30/30 |

## 5. Chưa phủ / nợ

- Playwright **visual** và axe: không chạy (ảnh chuẩn là ảnh Linux, chạy trên Windows đỏ tất yếu). Tab Vận đơn và menu đã đổi ⇒ đo ở `W28-5`/G6.
- `pnpm e2e` phần `playwright.host-log.config.ts` không chạy.
- Sau khi sửa hàm chờ, bộ E đầy đủ 42 ca **không** chạy lại nguyên bộ (chỉ các ca COD ×3).
- Ca E dùng API giả: đo hành vi FE/BFF, không đo hợp đồng Host (hợp đồng Host ở tầng I).
- Probe HTTP bằng `tools/probe-*.ps1` không viết mới: đường HTTP thật của 8 route COD đo ở tầng I (`Ma_tran_quyen_8_route_COD`, `TC68_0305_ra_409__thieu_quyen_ra_403`).
- Chống bấm lặp của hộp "đánh dấu đã xử lý" ở màn lệch (không đổi tiền) chưa có ca tương tác.

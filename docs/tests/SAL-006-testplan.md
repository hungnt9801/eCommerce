# Testplan `SAL-006` — nhận trả hàng, nhập lại kho, hoàn tiền (26/12/2026)

- SRS: [sal-006-tra-hang-rma-hoan-tien](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) · thiết kế: [SAL-006-arch](../features/sales/SAL-006-arch.md)
- Nhánh `feat/gd3-wp30-rma`, gốc đo `978357aa`; lát `W30-4`, bước F4.
- Lượt 1: phần .NET; lượt 2: UI, E2E, axe; lượt 3, 4: các sửa sau review (`D-681`, `D-682`), negative control và đo lại trên `f771ab3a`. **Chưa làm:** so ảnh (§8.3).

Viết tắt tệp: `U/` = `test/eCommerce.Tests/Sales/` · `I/` = `test/eCommerce.IntegrationTests/`. Đuôi `.cs` lược bỏ.

## 1. Phủ BR

| BR | Luật (tóm tắt) | Test (tệp · ca) | Tầng |
|---|---|---|---|
| BR-SAL-006-001 | Chuyển trạng thái phiếu chỉ qua hàm miền có guard | `U/OrderReturnTests` · `Duyet__chi_tu_Requested__va_tang_Version`, `TuChoi__bat_buoc_ly_do`, `Dong__chi_khi_hang_da_ket_thuc`; `U/OrderReturnTienHoanTests` · `TC27_ba_truc_cua_phieu__khong_co_setter_cong_khai`, `TC06_tao_phieu_cho_don_da_HUY__NEM_Sales_0010__khong_ghi_gi` (mới), `TC42_ix_huy_phieu_da_nhan_mot_phan__NEM_Sales_0010__khong_doi` (mới); phiếu chưa duyệt không hoàn: `U/OrderReturnTienHoanTests` · `TC58_phieu_chua_duyet__khong_hoan__NEM_Sales_0010`, `U/OrderReturnHoanQuaCongTests` · `TC58_i_ii_iv_*`, `TC58_iii_*`; kho nhận: `U/OrderReturnTaoPhieuTests` · `TC59_*`, `I/SalesOrderReturnHostTests.KhoNhan` · `TC59_i_*`, `TC59_ii_*`, `TC59_iv_*`; màn MVC: `U/WebTraHangRollbackTests` · `TC60_v_*` | Domain + App + Integration |
| BR-SAL-006-002 | Không tự ghi trục của đơn, đi qua `Order.ChuyenKetThuc` | `U/OrderReturnKienTrucTests` · `BR002_truc_trang_thai_cua_don_khong_co_setter_cong_khai` (mới); `U/OrderReturnTienHoanTests` · `Dich_vu__huy_phieu_lech_voi_don__NEM_Order_0001__truc_4_khong_doi`; `I/SalesOrderReturnHostTests` · `CR3_huy_phieu__don_ve_Open__nha_giu_cho__tien_NotRequired` | Domain + Integration |
| BR-SAL-006-003 | Idempotent ở mọi biên vào | `U/OrderReturnTaoPhieuTests` · `TC09_*`, `TC10_*`, `TC11_*`; `U/OrderReturnHoanTayTests` · `TC52_ii_*`, `TC52_iii_iv_*`; `U/OrderShipmentReturnedTests` · `TC46_i_iv_vi__*`, `TC57_*`; `I/SalesOrderReturnHostTests` · `TC09_hai_request_cung_khoa_song_song__*`, `TC52_hai_nguoi_cung_lan_song_song__mot_dong`, `TC59_iii_gui_lai_cung_khoa_sau_khi_kho_ngung__tra_phieu_cu_AlreadyExists` | App + Integration |
| BR-SAL-006-004 | `Σ` trả không vượt đã bán, có hàng rào DB | `U/OrderReturnTaoPhieuTests` · `TC04_tra_vuot__NEM_Sales_0011__khong_phieu_nao`; `I/SalesOrderReturnHostTests` · `TC05_ReturnedQuantity_vuot_so_da_ban__DB_chan_bang_CHECK` (mới); `U/OrderReturnApiTests` · `TC39_so_luong_cung_mot_kieu_tren_chuoi_don_tra_kho` | App + DB |
| BR-SAL-006-005 | Tiền hoàn tính trên snapshot, công thức luỹ kế, phân bổ cấp đơn | `U/OrderReturnTaoPhieuTests` · `TC40_i_ii_iii_*`, `TC40_iv_vi_*`, `TC40_v_*`, `TC40_vii_viii_*`, `TC40_xi_*`, `TC23_TC24_*`; `I/PostgreSqlSal006HangRaoTienHoanTests` · `TC53_v_snapshot_dong_tra__*` | Domain + App + DB |
| BR-SAL-006-006 | Chia tiền xuống dòng bằng `MoneyAllocator`, `Σ phần == tổng` | `U/OrderReturnTaoPhieuTests` · `TC15_10000_bo_ngau_nhien__*`, `TC40_viii_xii_*` (phân bổ cấp đơn; code không có đường chia một tổng hoàn cấp phiếu xuống dòng — tiền đã hoàn giữ ở cấp phiếu) | Domain |
| BR-SAL-006-007 | So tiền theo đơn vị nhỏ nhất | `U/OrderReturnTienHoanTests` · `Hoan_so_le__lam_tron_ve_dong_roi_moi_so_tran_va_luu`, `Hoan_so_le__sau_lam_tron_vuot_tran_hoac_bang_0__NEM__khong_doi_gi`; `U/OrderReturnHoanQuaCongTests` · `So_tien_lam_tron__so_gui_cong_bang_so_ghi` | Domain + App |
| BR-SAL-006-008 | Tiền `decimal`, cấm `double`/`float` | `U/OrderReturnKienTrucTests` · `TC30_entity_DTO_ETO_cua_Sales_khong_co_double_float` (mới) | Kiến trúc |
| BR-SAL-006-009 | Trần hoàn (đã thu, `Σ RefundAmount`), bản ghi `OrdRefunds` | `U/OrderReturnHoanTayTests` · `TC13_*`, `TC43_hai_lan_cong_don_vuot_tran_phieu__*`, `TC33_TC43_*`, `TC50_iv_don_COD__*`; `I/SalesOrderReturnHostTests` · `TC13_vuot_so_da_thu__*`, `TC33_TC43_*`; `I/PostgreSqlSal006HangRaoTienHoanTests` · `TC33_hoan_tay_khong_chung_tu__bi_chan`; điều kiện đã duyệt (`D-681`): `U/OrderReturnHoanQuaCongTests` · `TC58_i_ii_iv_*` | Domain + App + DB |
| BR-SAL-006-010 | Cấm retry mù khi `Unknown`; trần số lần qua cổng | `U/OrderReturnHoanQuaCongTests` · `TC17_*`, `TC19_i_*` … `TC19_iv_*`, `Dung_mot_noi_gui_lenh_hoan__job_doi_soat_khong_bao_gio_gui`; `U/ReturnRefundReconcileJobTests` · `TC17_chua_ro__*`, `Khong_hoi_duoc__Unknown__khong_bao_gio_Failed`; `I/SalesOrderReturnHostTests` · `TC56_i_*`, `W302f_TC56_ii_*`; `I/PostgreSqlSal006HangRaoTienHoanTests` · `TC53_i_iv_*` | App + DB |
| BR-SAL-006-011 | Chỉ `Restock` tăng `Available`; hàng lỗi ghi cặp nguyên tử | `U/OrderReturnNhanHangTests` · `TC45_dot_tron__*`, `TC34_vii_gan_chung_tu_dung_nhanh`; `HangLoiKhachTraTests`; `I/SalesOrderReturnHostTests` · `TC34_hang_loi_vao_kho_nhung_khong_ban_duoc`, `TC34_iv_DamagedIn_hong__rollback_ca_dot` | App + Integration |
| BR-SAL-006-012 | Đúng một bút toán; nhiều đợt nhập phần tăng thêm | `U/OrderReturnNhanHangTests` · `TC41_*`, `TC20_phat_lai_cung_dot__khong_goi_cong_lan_nao_nua`, `D661_*`; `I/SalesOrderReturnHostTests` · `TC20_goi_lai_cung_dot_100_lan__*`, `TC20_cung_dot_song_song__*`, `TC41_hai_dot__*`, `TC45_i_*`, `TC45_ii_*`, `TC45_iii_*` | App + Integration |
| BR-SAL-006-013 | Lịch sử phiếu append-only | `U/OrderReturnApiTests` · `TC26_lich_su_phieu_khong_co_setter_cong_khai`, `TC37_*` (0 route sửa); `I/SalesOrderReturnHostTestsHttp` · `TC26_lich_su_moi_nhat_truoc__*__dong_cu_khong_doi` | Kiến trúc + API |
| BR-SAL-006-014 | Tác nhân, định danh, lý do, mã tương quan ở mọi lần chuyển | `U/OrderReturnTienHoanTests` · `BR014_TC54_vi_ca_vong__*` (mới); `U/OrderReturnCorrelationTests` · `D666_*`; `U/OrderReturnTests` · `TuChoi__bat_buoc_ly_do`; `U/OrderReturnHoanTayTests` · `TC25_iii_*` (mới); `I/SalesOrderReturnHostTests` · `TC25_su_kien_cung_UoW__rollback_thi_0_dong_outbox` | App + Integration |
| BR-SAL-006-015 | Đóng phiếu chỉ khi hàng và tiền đã ngã ngũ; trạng thái hấp thụ | `U/OrderReturnTienHoanTests` · `TC21_*`, `TC22_*`, `Dong_phieu_khi_tien_chua_nga_ngu__*`; `U/OrderReturnNhanHangTests` · `Hang_hap_thu__*`; `I/PostgreSqlSal006HangRaoTienHoanTests` · `TC53_iii_*` | Domain + DB |
| BR-SAL-006-016 | Khoá phân tán theo đơn/phiếu, không lồng hai khoá Sales | `U/OrderReturnTaoPhieuTests` · `TC29_khong_long_hai_khoa_cua_Sales`, `Tao_phieu__khoa_nha_SAU_commit`, `Moi_thao_tac_sau_khi_tao__xin_khoa_theo_phieu__ban_thi_NEM_Lock_0001`, `Duyet__khoa_giu_toi_het_UoW__*`; `I/SalesOrderReturnHostTests` · `TC08_i_*`, `Hai_yeu_cau_khac_khoa_cung_don_song_song__*` | App + Integration |
| BR-SAL-006-017 | Không giành được khoá thì NÉM; job bỏ qua có log + metric | `U/OrderReturnTaoPhieuTests` · `TC35_tao_phieu__khoa_ban__NEM_Lock_0001__*`; `U/ReturnRefundReconcileJobTests` · `TC36_*`; `U/ReturnOverdueJobTests` · `Khoa_job_dang_ban__*` | App |
| BR-SAL-006-018 | `[Authorize]` cấp class + quyền từng method | `U/OrderReturnApiTests` · `TC32_app_service__*`, `TC32_controller__*`; `I/SalesOrderReturnHostTestsHttp` · `TC32_ma_tran_401_403_200`; `I/SalesOrderReturnHostTests` · `Quyen_nhan_hang__chi_Return_Receive`, `Quyen_hoan_tay_va_chot_tien__chi_RefundManual`, `W302f_quyen_hoan_qua_cong__chi_Payments_Refund` | Kiến trúc + API |
| BR-SAL-006-019 | Cách ly tenant, `404` | `I/SalesOrderReturnHostTestsHttp` · `TC28_phieu_tenant_khac__404_o_doc_va_ghi__*`; `U/OrderShipmentReturnedTests` · `Hai_tenant_trung_ma_van_don__moi_ben_ap_rieng` | API + App |
| BR-SAL-006-020 | Không endpoint báo cáo | `U/OrderReturnApiTests` · `TC37_hop_dong_va_controller_chi_co_chi_tiet_chung_tu__0_bao_cao__0_sua_lich_su` | Kiến trúc |
| BR-SAL-006-021 | Metric trong bảng đăng ký, nhãn hữu hạn | `test/eCommerce.Tests/Observability/MetricsTests` · `TC06_*`, `TC07_*`; `U/OrderReturnTaoPhieuTests` · `Metric_yeu_cau_tra__*`; `U/OrderReturnHoanTayTests` · `Dong_phieu__metric_*` | Kiến trúc + App |
| BR-SAL-006-022 | Guard đồng thời ở DB, 0 dòng là lỗi | `I/SalesOrderReturnHostTests` · `TC08_thao_tac_tren_ban_cu__NEM_Return_0002__khong_ghi_de`, `TC08_hoan_tay_tren_ban_cu__*`; `U/OrderReturnTaoPhieuTests` · `Xung_dot_phien_ban_luc_commit__NEM_Return_0002__*` | Integration + App |
| BR-SAL-006-023 | Ghi/đảo sổ khách qua một cửa, cùng UoW | `U/DonHangSoKhachTests` · `TC38_*`, `D664_*`, `Dong_phieu__*`, `B2_NEM__*`; `I/SalesSoKhachHostTests` · `TC38_*`, `B2_NEM__phieu_khong_dong`, `TC14_*`; `test/eCommerce.Tests/CrossCutting/SalesModuleKienTrucTests` · `Sales_khong_goi_ICustomerLedger`, `Mot_cho_goi_duy_nhat` | App + Integration + Kiến trúc |

- Tổng BR: 23 · đã phủ: 23 · chưa phủ: 0.

## 2. Test case §14.1 (60 TC)

| Nhóm | Trạng thái |
|---|---|
| TC-01 | Phủ bằng `I/SalesOrderReturnHostTests` · `W302a_tao_duyet_nhan_du__*`, `TC01_TC52_don_da_thu__hoan_tay_ghi_ca_hai_so__*` |
| TC-02, TC-03, TC-04, TC-09, TC-10, TC-35 | `U/OrderReturnTaoPhieuTests`, ca cùng mã |
| TC-05 | **Mới ở `W30-4`** (`I/SalesOrderReturnHostTests`) |
| TC-06 | Các cạnh sai ở `U/OrderReturnTests`, `U/OrderReturnTienHoanTests` (`TC50_bang_canh_tien__*`, `TC18_TC50_f_*` ở `HoanTay`), `TC41_dot_sai__*`; vế đơn `Cancelled` **mới ở `W30-4`** |
| TC-07 | `U/OrderReturnTests` · `TuChoi__bat_buoc_ly_do` |
| TC-11 | Phủ ở tầng App (`U/OrderReturnTaoPhieuTests.TC11_*`), không có ca Integration riêng: biên webhook sàn (`SAL-005`) chưa có endpoint; hàng rào DB là unique `(TenantId, IdempotencyKey)` đã đo ở TC-09 |
| TC-12, TC-46, TC-47, TC-57 | `U/OrderShipmentReturnedTests`, `I/SalesReturnShipmentHostTests` |
| TC-13 … TC-23 | Xem §1 (BR-005, 009, 010, 012, 015) |
| TC-24 | `U/OrderReturnTaoPhieuTests` · `TC40_vii_viii_*` |
| TC-25 | (i) `I/SalesOrderReturnHostTests.TC25_*`; (ii) `U/OrderReturnCorrelationTests`; (iii) **mới ở `W30-4`** |
| TC-26, TC-27, TC-28, TC-29, TC-31, TC-32, TC-33, TC-34, TC-36, TC-37, TC-38, TC-39, TC-40, TC-41 | Đã có, xem §1 |
| TC-30 | **Mới ở `W30-4`** (trước đó không có ca phản chiếu cho Sales) |
| TC-42 | (i) `TC42_i_*`; (ii) cùng nhánh máy trạng thái với (i) (đơn `ReturnApproved`), không có ca riêng; (iii)(v)(xi) vế `Rejected`/`Closed` **mới ở `W30-4`**, vế `Received` của (xi) đi qua cùng cạnh hấp thụ (đơn `Returned`); (iv)(vii)(viii) `I/CR3_*`, `Dich_vu__huy_phieu__*`; (vi) `TC34_*`, `TC35_*`; (ix) **mới ở `W30-4`**; (x)(xii) `Dich_vu__huy_phieu_lech_voi_don__*` |
| TC-43, TC-44, TC-45 | Đã có (`TC43_*`, `TC44_*`, `TC45_*`) |
| TC-48 | `I/DonHangTraHangCuHostTests`, `U/DonHangControllerTraHangTests` |
| TC-49 | `I/SalesOrderReturnHostTests(Http)` · `TC49_*` |
| TC-50, TC-51, TC-52, TC-53, TC-55, TC-56 | Đã có, xem §14.1 của SRS |
| TC-54 | (i)–(v) đã có; (vi) **mới ở `W30-4`** (`BR014_TC54_vi_*`: hai cột phân bổ `0`, hoàn tay được, đóng được) |
| TC-58 | (i)(ii)(iv) `U/OrderReturnHoanQuaCongTests` · `TC58_i_ii_iv_*` (`RequireGoodsReceipt = false`, tầng dịch vụ); (iii) `TC58_iii_*`; tầng entity `U/OrderReturnTienHoanTests` · `TC58_phieu_chua_duyet__*` |
| TC-59 | `U/OrderReturnTaoPhieuTests` · `TC59_*`; `I/SalesOrderReturnHostTests.KhoNhan` · `TC59_i` … `TC59_iv` (kho ngừng và kho không có) |
| TC-60 | Đủ (i)–(v). (i) `Inventory:0002` ở tạo, duyệt, nhận hàng: Vitest `thân lỗi thật của Host (TC-60)` (`lib/order-return-create.test.ts`, `lib/order-return-actions.test.ts`) và E2E `12-phieu-tra` · `D-682 · TC-60` trên thân lỗi Host trả thật; (ii) `Order:0002` (tạo, duyệt, nhận), (iii) `Money:0001` (tạo, nhận), (iv) `Sales:0010` ở form tạo: Vitest, thân lỗi dựng đúng hình dạng Host (`message` trùng câu Host trả đo ở E2E); (v) `U/WebTraHangRollbackTests` · `TC60_v_*` |

## 3. Đủ tầng K-06

| Tầng | Yêu cầu | Đo được |
|---|---|---|
| Domain invariant | mọi luật tiền/tồn/trạng thái | `OrderReturnTests`, `OrderReturnTienHoanTests`, `OrderReturnTaoPhieuTests` |
| Application | đúng · dữ liệu sai · sai quyền | tạo/duyệt/nhận/hoàn/đóng có ca đúng và sai ở `U/OrderReturn*`; sai quyền ở `I/...` `Quyen_*`, `W302f_quyen_*`, `TC32_ma_tran_401_403_200` |
| API `/api/v1` | 200 và 401/403 | `TC32_ma_tran_401_403_200`, `TC32_route_quy_uoc_api_app_khong_con__swagger_co_dung_12_route_v1` |
| UI Vitest · E2E | Vitest hàm thuần · Playwright trên host thật | Vitest `lib/order-return*.test.ts`; E2E `apps/admin-web/e2e/tests/12-phieu-tra.spec.ts`: 10/10 xanh, cả bộ `01`…`12` 53/53 (§8) |
| Tài liệu / OpenAPI | link, mermaid, drift | lượt 1 và lượt 4 không đổi DTO/controller |

## 4. Số đo

Xem §6.

## 5. Negative control

### 5.1 Chép từ phiên `N305` (lát `2h`) — kết quả là của phiên đó

Nguồn: [`handover-n305`](../nhanh/handover-n305.md) §1. `tools/agents/negative-control.ps1`, 10/10 đỏ (exit 1) rồi khôi phục xanh (exit 0); phiên đó ghi log đỏ đều là ca kiểm trượt, 0 lỗi biên dịch.

| Id | Tệp | Đột biến | Ca bắt |
|---|---|---|---|
| 2h-NC-1 | `OrderShipmentReturnedHandler.cs` | điều kiện nhận `\|\|` thành `&&` | `TC12` |
| 2h-NC-2 | `OrderShipmentReturnedHandler.cs` | "đơn đã kết thúc" chỉ còn xét huỷ | `TC47_v` |
| 2h-NC-3 | `OrderShipmentReturnedHandler.cs` | bỏ bước `ReturnConfirmed` | `TC12` |
| 2h-NC-4 | `OrderShipmentReturnedHandler.cs` | DLQ bằng UoW riêng nuốt lỗi | `TC47_i` |
| 2h-NC-5 | `OrderShipmentReturnedHandler.cs` | khoá guard mất shop | `Hai_tenant_trung_ma_van_don`, `TC46` |
| 2h-NC-6 | `OrderReturnService.cs` | đúng mốc hạn cũng đánh dấu | `Han_la_so_ngay` |
| 2h-NC-7 | `OrderReturn.cs` | đã chi tiền vẫn đánh dấu | `TC55_v` |
| 2h-NC-8 | `ReturnOverdueJob.cs` | dùng lại mã tương quan cũ | `TC55_i`, `Moi_tenant_mot_luot_moi_ngay` |
| 2h-NC-9 | `OrderShipmentReturnedHandler.cs` | bỏ nhánh `XungDotPayload` | `TC57` (2 ca) |
| 2h-NC-10 | `MenuDieuHuong.cs` | menu trả hàng về `Orders.Default` | `Muc_TraHang_khai_quyen_XEM_PHIEU_TRA` |

### 5.2 Chép từ phiên `N306` (lát `W30-3`) — kết quả là của phiên đó

Nguồn: [`handover-n306`](../nhanh/handover-n306.md) §1. 7/7 đỏ rồi khôi phục xanh; phiên đó ghi log đỏ là ca kiểm trượt.

| Id | Tệp | Đột biến | Kết quả đỏ |
|---|---|---|---|
| 3x-NC-1 | `OrderReturn.cs` | bỏ guard hàng hấp thụ | 4/4 ca `Hang_hap_thu` |
| 3x-NC-2 | `OrderReturnAppService.cs` | bỏ gán số đơn vào DTO | 4/4 ca `OrderReturnSoDonNgayTao` |
| 3b-NC-1 | `lib/order-return-actions.ts` | `attemptNo` lệch một | 3 ca |
| 3b-NC-2 | `lib/order-return-actions.ts` | `receiptRevision` không tăng | 2 ca |
| 3b-NC-3 | `lib/order-return-actions.ts` | bỏ điều kiện hàng về của nút chốt tiền (`D-676`) | 7 ca |
| 3b-NC-4 | `lib/order-return-actions.ts` | mọi 2xx coi là xong | 1 ca |
| 3b-NC-5 | `lib/order-return-actions.ts` | bỏ điều kiện hết lượt qua cổng | 2 ca |

### 5.3 Chạy ở lát `W30-4` (tiền, tồn, máy trạng thái, quyền, idempotency, sổ khách)

`exit 1` khi đột biến (đỏ), `exit 0` sau khôi phục (xanh). Dòng bằng chứng do script ghi ở cuối tệp (§7).

## 6. Số đo trước/sau

Máy dev Windows, Docker (PostgreSQL 17), ngày 26/12/2026.

| Lệnh | Trước (`978357aa`) | Sau |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error · 7 warning | exit 0 · 0 error · 7 warning |
| `dotnet test test/eCommerce.Tests` | 6162/6162 | exit 0 · 6173/6173 (+11) |
| integration lọc `SalesOrderReturnHost`, `SalesReturnShipment`, `SalesSoKhach` | không đo lại trước khi thêm ca | exit 0 · 158/158 (+1 là `TC05`) |

Negative control `W30-4`: `4x-NC-1` … `4x-NC-15`, 15/15 đỏ (exit 1) rồi xanh (exit 0); log đỏ ở `artifacts/negative-control/` đều có 0 dòng `error CS` và có ca `[FAIL]`. Sau cùng `git status` không có thay đổi nào dưới `modules/`, `src/`, `shared/`.

Lượt 2 đột biến thêm các ca mới của lượt 1: `NC-W30-4a` (`TC30`), `4b` (`BR002_*`), `4c` (`TC25_iii`), `4d` (`TC42_iii_v`), `4e` (`BR014_TC54_vi`), và `NC-FE-1` cho E2E. Cả 6 đỏ rồi xanh; log đỏ của `4a`…`4e` có 0 `error CS` và có ca `[FAIL]`, của `NC-FE-1` là `toHaveLength(2)` nhận 4 (duyệt bị gửi 3 lần). Không đột biến được: `TC05` (CHECK nằm trong migration đã merge).

**Lượt QA 3, bước 1** (26/12/2026, sửa 3 phát hiện P2 của review; đo trên cây chưa commit, gốc `9714182e`):

| Lệnh | Trước | Sau |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error · 7 warning | exit 0 · 0 error · 7 warning |
| `dotnet test test/eCommerce.Tests` | 6173/6173 (số ghi ở bảng trên) | exit 0 · 6186/6186 (+13) |
| integration lọc `FullyQualifiedName~Sales\|FullyQualifiedName~WebDungDuocAppService` | không đo riêng (suy ra 170) | exit 0 · 178/178 (+8: 7 ca `TC59_*`, 1 dòng `TC49_i` cho `Inventory:0002`) |

Negative control cho `D-681`, `D-682` chạy ở bước 2 (dưới).

**Lượt QA 4** (26/12/2026, trên `f771ab3a`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error · 7 warning |
| `dotnet test test/eCommerce.Tests` | exit 0 · 6186/6186 (không đổi) |
| `pnpm test` (chạy trong `NC-60-fe`, lần khôi phục) | exit 0 · 26/26 tệp · 579/579 ca |
| `pnpm exec playwright test` (DB trống vừa migrate) | exit 0 · 53/53; spec `12` chạy lại sau khi siết một khẳng định: exit 0 · 10/10 |

Negative control bước 2: `NC-58`, `NC-59a`, `NC-59b`, `NC-kep`, `NC-60v`, `NC-60-fe`, 6/6 đỏ (exit 1) rồi xanh (exit 0). Log đỏ: 0 dòng `error CS`, ca trượt đúng tên (`TC58_*` 4 ca, `TC59_i` 2, `TC59_ii` 2, `Cua_so_doi_tra_qua_lon` 2, `TC60_v` 2, Vitest `TC-60` 2). Integration không chạy lại cả bộ ở lượt này.

Chưa phủ / nợ:

- UI: E2E và axe đã làm ở lượt 2 (§8); ảnh chuẩn visual chưa sinh (§8.3).
- Đường webhook sàn cho phiếu trả chưa có biên thật nên `TC-11` chỉ đo ở tầng App.
- `TC-42` (ii) không có ca riêng (xem §2).

## Negative control (bằng chứng script, `W30-4`)

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-26 | 4x-NC-1 | modules/Sales/eCommerce.Sales.Domain/ReturnRefundCalculator.cs:13 | tien: tien hoan bo thue | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-2 | modules/Sales/eCommerce.Sales.Domain/ReturnRefundCalculator.cs:58 | tien: bo luy ke theo so da tra truoc | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-3 | modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:523 | tien: noi tran hoan cua phieu | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-4 | modules/Sales/eCommerce.Sales.Domain/Order.cs:924 | ton: noi guard so luong tra | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-5 | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:165 | idempotency: bo so PayloadHash | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-6 | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:947 | idempotency: gui lai cung so lan khac noi dung coi la trung | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-7 | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:178 | trang thai: don huy van di tiep | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-8 | modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:266 | trang thai: nhan mot phan van huy duoc | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-9 | modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:458 | trang thai: dong khi hang chua ve | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-10 | modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:407 | ton/idempotency: cho nhay so dot nhan | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-11 | modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:184 | quyen: nhan hang chi can quyen xem | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-12 | modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:246 | quyen: hoan qua cong chi can quyen xem | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-13 | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:671 | so khach: dao ca don khong co dau | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-14 | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:677 | so khach: V tinh ca phieu chua dong | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | 4x-NC-15 | modules/Inventory/eCommerce.Inventory.Application/CustomerReturnGateway.cs:79 | ton: cong kho khong con idempotent theo so chung tu | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales\|FullyQualifiedName~HangLoiKhachTra" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-FE-1 | apps/admin-web/components/order-return/ReturnActions.tsx:56 | bo khoa chong bam lap o thao tac phieu tra (E2E 12, bam don) | pwsh -NoProfile -File C:/Users/TRANHU~1/AppData/Local/Temp/nc-e2e.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-W30-4a | modules/Sales/eCommerce.Sales.Application.Contracts/OrderReturnDtos.cs:36 | them thuoc tinh double vao DTO phieu tra (TC30) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC30_entity | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-W30-4b | modules/Sales/eCommerce.Sales.Domain/Order.cs:72 | mo setter cong khai cho truc tra hang cua don (BR002) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BR002_truc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-W30-4c | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:1103 | moi su kien phieu tra cung mot AggregateVersion (TC25 iii) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC25_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-W30-4d | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:189 | bo chan som trang thai hap thu truoc khi giu cho (TC42 iii-v) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC42_iii_v | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-W30-4e | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:1111 | lich su phieu tra mat dinh danh tac nhan (BR014) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BR014_TC54_vi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-58 | modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:499 | bo chan hoan tien cho phieu chua duyet (BR-SAL-006-009, D-681, TC58) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales&FullyQualifiedName~TC58" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-kep | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:308 | bo kep tran cua so doi tra (BR-SAL-006-001, tran so) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales&FullyQualifiedName~Cua_so_doi_tra_qua_lon" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-60v | src/eCommerce.Web/Controllers/TraHangController.cs:370 | man MVC hien ex.Message thay vi lyDo (TC-60 v) | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~eCommerce.Tests.Sales&FullyQualifiedName~TC60_v" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-59a | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:206 | bo kiem kho nhan luc tao phieu (D-682, TC59 i) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~SalesOrderReturnHostTests&FullyQualifiedName~TC59_i_tao" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-59b | modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:430 | bo kiem kho nhan luc duyet phieu (D-682, TC59 ii) | dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~SalesOrderReturnHostTests&FullyQualifiedName~TC59_ii_duyet" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-60-fe | apps/admin-web/lib/order-return-actions.ts:322 | FE bo cau loi rieng cho kho ngung dung Inventory:0002 (D-682, TC-60) | pnpm --dir apps/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

## 8. UI (lượt 2 và lượt 4 của F4)

Đo ngày 26/12/2026 trên Windows: Host + `next start` (build sạch) + PostgreSQL 17 (DB nháp `ecommerce_e2e_rt5`, migrate từ trống, không dùng DB dev) + Redis. Lệnh chạy trong `apps/admin-web`.

### 8.1 Danh sách của `Select` mở ngoài khung nhìn (lượt 2 phát hiện, đã sửa ở `a6b91655`)

Hai ca giữ lỗi ("mở trong khung nhìn": lý do trả, cách xử lý) nay xanh. Các ca luồng của `12-phieu-tra` chọn bằng chuột, không còn đi đường bàn phím.

### 8.2 E2E `12-phieu-tra` và nợ #3, #4 của `handover-n306`

| Ca | Đo | Kết quả |
|---|---|---|
| tạo → duyệt → nhận → hoàn tay → đóng | bấm dồn 3 lần ở tạo, duyệt, nhận, hoàn, đóng: đúng 1 lời gọi mỗi bước; tồn kho tăng 2; nút hoàn qua cổng ẩn; cảnh báo đơn chưa thu | xanh |
| mất phản hồi khi tạo | giữ form và số đã nhập; gửi lại cùng `idempotencyKey`; 1 phiếu | xanh |
| `409` thật | phiếu được duyệt bằng API sau lưng màn hình: câu chung của màn + `Sales:0010`, tải lại, đổi sang nút nhận hàng | xanh |
| `401` rồi `502` khi nhận hàng | `401` giữ form; `502` đóng form, gửi lại đúng nội dung; sau đó chốt tiền hoàn và đóng | xanh |
| mất mạng khi hoàn tay | server đã ghi: cảnh báo, tải lại thấy đã hoàn, không gửi lại | xanh |
| từ chối · huỷ | lý do ngắn không gửi; trạng thái `Rejected`, `Cancelled`; danh sách hiện nhãn | xanh |
| `D-682` · TC-60 kho ngừng dùng (mới) | kho riêng bị ngừng sau khi mở form/lập phiếu: tạo, duyệt, nhận hàng hiện đúng câu của màn + `Inventory:0002`, không hiện `error.message` Host trả; 0 phiếu mới, phiếu chưa duyệt giữ `Requested`, phiếu đã duyệt giữ `Awaiting` | xanh |
| `D-679` vai không có quyền xem kho | đơn có kho: chỉ chọn được kho của đơn, tạo được; đơn chưa gán kho: không mở form | xanh |
| danh sách `Select` trong khung nhìn (2 ca) | xem §8.1 | xanh |

`401`/`502` và mất phản hồi được ép ở phía trình duyệt bằng `page.route`. Kho được ngừng bằng SQL (chưa có API ngừng kho). Hoàn qua cổng không có E2E vì cổng tắt. Cả bộ `01`…`12`: 53/53. Bộ quét log Host (`playwright.host-log.config.ts`) không chạy.

### 8.3 Nợ #5, #6

- axe: `e2e/visual/specs/03-axe.spec.ts` chạy lại, 28/28 ca; 28 route, 0 bị bỏ qua, 0 critical, 8 serious toàn bộ. `/order/returns` (`29-order-returns`): 0 critical, 0 serious, 1 moderate (`heading-order`). Ma trận `07-matrix.spec.ts` chỉ chạy ở lượt 2 (xanh, 0 critical).
- Ảnh chuẩn visual của `/order/returns`: **chưa làm**. Chưa thêm spec ảnh vì ảnh chuẩn phải sinh trong container Linux (nợ `ops` về `sinh-anh-linux`). Route chi tiết phiếu chưa vào axe, ma trận, ảnh: cần fixture phiếu trả trong `e2e/visual/support/fixtures.ts`.
- Nợ #6 (fixture `#17`): chưa làm.

### 8.4 Cổng FE (lượt 4)

| Lệnh | Kết quả |
|---|---|
| `pnpm lint` | exit 0, 1 warning có sẵn |
| `pnpm typecheck` | exit 0 |
| `pnpm test` | exit 0, 26/26 tệp, 579/579 ca |
| `pnpm check:i18n` | exit 0, vi = en = 2539 khoá |
| `pnpm build` (Windows) | exit 1 ở bước standalone, `EPERM symlink` (`D-335`); `.next` dùng được cho `next start` |

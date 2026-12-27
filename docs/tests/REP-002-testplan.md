# Testplan `REP-002` — báo cáo doanh thu và lãi gộp

- SRS: [`rep-002-bao-cao-doanh-thu-lai-gop.md`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) §8.1, §14
- WP-32, hàng `W32-4`, nhánh `feat/gd3-wp32-bao-cao-lai-gop` · viết phiên `N318`, 28/12/2026
- Lượt này chỉ có testplan và test còn thiếu. Kiểm màn trên Host thật, probe HTTP, E2E và ảnh `#19`: **chưa làm** (§5).

Viết tắt tệp: `U/` = `test/eCommerce.Tests/Reporting/` · `I/` = `test/eCommerce.IntegrationTests/Reporting/` ·
`FE` = `apps/admin-web/lib/report-gross-margin.test.ts` · `Host.*` = `I/ReportingCongKyChotHostTests.*.cs`.

## 1. Phủ BR

| BR | Test (tệp · tên ca) | Tầng | Trạng thái |
|---|---|---|---|
| BR-REP-002-001 | `U/RepBatBienTests.cs` · `TC02_TC76_ca_module_chi_job_va_tong_quan_don_hang_duoc_dung_bang_don`, `TC02_ReportAppService_chi_GetTongQuanDonHangAsync_dung_bang_giao_dich`, `TC02_hop_dong_Application_Contracts_KHONG_tham_chieu_entity_giao_dich` | Unit (quét mã) | có |
| BR-REP-002-002 | `U/LaiGopTongHopTests.cs` · `TC16_TC73_mot_dong_thieu_gia_von_trong_ky__GrossProfit_null_va_CostMissing__khong_thay_bang_0`, `TC69_loc_Sku__khong_co_lai_gop_sau_phi__OrderLevelFeesNotAllocated__lai_gop_dong_van_co` · `U/ChupGiaVonTests.cs` · `TC63_gia_von_khac_VND_hoac_khong_ro_loai_tien__CostMissing__MOT_Warning__ngay_van_duoc_ghi` · `I/PostgreSqlWp32LaiGopSchemaTests.cs` · `TC78_CHECK_gia_von__co_va_so_khong_duoc_noi_nguoc__0_duoc_nhan__am_bi_chan` | Unit, Integration, FE | có |
| BR-REP-002-003 | `U/Wp08BaoCaoTests.cs` · `DoD_doanh_thu_bao_cao_BANG_tong_chung_tu_ban_le_va_don_hang` · `U/LaiGopTongHopTests.cs` · `TC70_cau_noi_SKU_xuong_ky__40000_tru_4000_tru_5000_tru_15000_bang_16000` · `Host.LaiGopDoc` · `D714_ii_ba_hoa_don_0_333_x_10001__RevenueNet_9990_99_bang_tong_SKU__cau_noi_lech_0` · `Host.DocLai` · `TC82_chi_o_DonHang_doi__fact_va_o_gop_BanLe_cung_ngay_giu_nguyen` | Unit, Integration | có |
| BR-REP-002-004 | `U/LaiGopPhiVaSchemaTests.cs` · `TC75_khong_bang_Rpt_nao_luu_lai_gop` · `U/LaiGopDocAppServiceTests.cs` · `TC04_doanh_thu_diem_thang_bang_tong_cac_diem_ngay_cua_thang` (**thêm ở N318**), `TheoThang__moi_thang_mot_diem__cong_cac_ngay_cua_thang` | Unit | có |
| BR-REP-002-005 | `U/LaiGopPhiVaSchemaTests.cs` · `TC46_CostUnitAmount_la_numeric_18_4__hai_cot_tien_phi_la_18_2`, `TC48_lam_tron_MOT_lan_o_tien_gia_von_dong__khong_lam_tron_don_gia_truoc`, `TC49_gia_von_ky_la_tong_cac_dong_DA_lam_tron`, `TC90_lam_tron_mot_lan_o_tong_o__ca_hai_cot_phi` · `U/LaiGopTongHopTests.cs` · `TC50_D714_ba_dong_0_5_nhan_1001__gia_von_1503__khong_lam_tron_o_tong` · `U/RepVanHanhTests.cs` · `ReportingDomain_KHONG_co_kieu_double_float` | Unit | có; vế "không so tiền bằng `==`" là quy ước review (SRS ghi rõ), không có test |
| BR-REP-002-006 | `U/Wp08BaoCaoTests.cs` · `DoD_chay_lai_HAI_lan_KHONG_nhan_doi_du_lieu` · `U/DocLaiKhoangTests.cs` · `TC89_o_giong_het__khong_xoa_khong_chen__LastRunAtUtc_van_tien`, `TC94_b_goi_tay_tu_moc_cong_1_giu_ca_ba_truong__tu_ngay_cua_moc_thi_moc_tien` (**thêm ở N318**) · `Host` · `TC81_rebuild_song_song_voi_luot_ghi_khac__ben_sau_cho__moi_dong_nguon_mot_fact` | Unit, Integration | có |
| BR-REP-002-007 | `U/NhipDoTuoiTenantTests.cs` · `TC10_job_ban__bo_luot__khong_nem__Warning_va_lock_skipped_total__khong_dong_Failed`, `TC11_goi_tay_khi_ban__0001__khoa_cua_dung_tenant`, `Khoa_tong_hop__host_giu_ten_cu__tenant_co_khoa_rieng` · `U/RepVanHanhAppServiceTests.cs` · `TC04_tong_hop_khi_KHONG_giu_duoc_khoa__nem_KhongGianhDuocKhoa` | Unit | có |
| BR-REP-002-008 | `U/Wp08BaoCaoTests.cs` · `Dong_nguon_TRUNG_trong_mot_luot_thi_NEM_Reports_0008`, `Dong_MO_COI_thi_NEM_Reports_0005`, `ChungTu_co_chiet_khau_nhung_KHONG_co_dong_thi_NEM_Reports_0009`, `Dong_tong_hop_KHONG_nhan_doanh_thu_AM` | Unit | có |
| BR-REP-002-009 | `U/Wp08BaoCaoTests.cs` · `DoanhThu_chung_tu_bang_tien_dong_TRU_chiet_khau_chung_tu` · `U/LaiGopTongHopTests.cs` · `TC68_LG2_ky_mot_don__100000_tru_60000_tru_5000_tru_15000_bang_20000` · `U/RepVanHanhAppServiceTests.cs` · `TC03_chay_lai_1000_lan_cung_ngay__so_dong_va_so_lieu_KHONG_doi` | Unit | có (tính "thuần" của hàm là quy ước thiết kế; test đo tính tất định) |
| BR-REP-002-010 | `U/RepBatBienTests.cs` · `TC20_du_TAM_entity_read_model_la_IMultiTenant_va_TenantId_nullable` · `Host.NhipTenant` · `TC93_TC12_mot_nhip__moi_tenant_co_du_fact_va_chi_cua_minh` · `I/PostgreSqlWp26ReadModelNndTests.cs` · `TC06_hai_tenant_cung_khoa_nghiep_vu__cung_ton_tai` | Unit, Integration | có |
| BR-REP-002-011 | `U/RepBatBienTests.cs` · `TC15_module_nguon_KHONG_tham_chieu_assembly_Reporting` | Unit (reflection) | có |
| BR-REP-002-012 | `U/RepBatBienTests.cs` · `TC21_module_Reporting_KHONG_co_SQL_noi_chuoi`, `TC21_tham_so_nhom_sap_xep_la_tap_DONG_enum_khong_phai_chuoi` | Unit (quét mã) | có |
| BR-REP-002-013 | `U/Wp08BaoCaoTests.cs` · `Khoang_da_o_cuoi_thi_RONG_va_KHONG_phai_loi` · `U/RepVanHanhAppServiceTests.cs` · `TC17_doanh_thu_read_model_RONG__DaTongHop_false_va_KHONG_co_ngay_moc` · `U/NhipDoTuoiTenantTests.cs` · `TC07_khoang_khong_co_so__DaTongHop_false_van_mang_do_tuoi`, `TC43_IsStale_khi_tuoi_LON_HON_900_giay` · `U/LaiGopDocAppServiceTests.cs` · `D714_iv_khoang_khong_co_o_nao__DaTongHop_false__du_khoang_khac_co_so` · `FE` · ``"`daTongHop = false` ⇒ *chưa tổng hợp*, không ô số, không bảng, dù API trả 0"`` | Unit, FE | có |
| BR-REP-002-014 | `U/Wp08BaoCaoTests.cs` · `DoD_doanh_thu_bao_cao_BANG_tong_chung_tu_ban_le_va_don_hang` (VAT lấy từ `TaxAmount` đã ghi trên dòng) · `U/RepBatBienTests.cs` · `TC32_Reporting_Application_chi_tham_chieu_Contracts_cua_Pricing_va_ShippingHub` (không tham chiếu được cấu hình thuế) · `U/LaiGopTongHopTests.cs` · `TC38_hai_chung_tu_cung_tien_truoc_VAT__VAT_0_va_10__cung_lai_gop`, `TC39_VatAmount_khac_0__LG2_bang_DT_tru_gia_von_tru_phi__ham_lai_gop_khong_nhac_thue` | Unit | có; `TC-23` (đổi `TaxRateSchedule`, integration) chưa viết, xem §5 |
| BR-REP-002-015 | Không có test trong `REP-002`: nhật ký xuất có audit **thuộc `ACC-001`, không thực hiện trong `REP-002`** (SRS §3.2, §8.1; `TC-08`) | — | ngoài phạm vi (theo SRS) |
| BR-REP-002-016 | `test/eCommerce.Tests/Authorization/BatBienPhanQuyenTests.cs` · `TC02b_chieu_NGUOC_lai_hang_so_va_dinh_nghia_phai_KHOP_NHAU` · `U/LaiGopDocAppServiceTests.cs` · `TC52_lai_gop_gan_quyen_hep__data_quality_chi_quyen_doc`, `TC54_method_chi_can_Reports_khong_tra_truong_gia_von_hay_lai_gop` · `Host` · `TC53_lai_gop_va_chat_luong_du_lieu_qua_HTTP__401_403_200__400_phan_trang__409_0018`, `TC55_seed_cap_GrossMargin_cho_admin__vai_tro_co_Reports_khong_tu_co` · `FE` · `không quyền ⇒ không dựng, không gọi gross-margin, vùng doanh thu vẫn có` | Unit, API, FE | có; vế "thiếu ngữ cảnh tenant" (`TC-31`) chưa có ca riêng, xem §5 |
| BR-REP-002-017 | `U/XepNgayGhiNhanTests.cs` · `Dong3_ngay_giao_mo__lay_ngay_giao_du_xac_nhan_ngay_sau`, `TC83b_ca_hai_ngay_deu_da_chot__bi_ky_chot_chan__tra_ngay_giao` · `U/MocGiaoTests.cs` · `TC42_10_o_duoc_tinh_lai_du_ca_don_cu_lan_don_moi` · `Host.MocGiao` · `TC42_1_2_7_ngay_theo_moc_giao_gio_VN__trong_thi_theo_xac_nhan__chay_lai_khong_doi`, `TC99_3_5_doi_co_hai_chieu_roi_rebuild_khoang_mo__moi_don_dung_mot_o` · `test/eCommerce.Tests/ShippingHub/ShippingHubMocGiaoTests.cs` | Unit, Integration | có |
| BR-REP-002-018 | `U/DocLaiKhoangTests.cs` · `TC30_TC44_hoa_don_huy_va_don_huy__trong_khoang_doc_lai_thi_tu_giam__cu_hon_thi_phai_goi_tay` · `Host.DocLai` · `TC30_TC44_chung_tu_huy__trong_khoang_doc_lai_thi_tu_giam__cu_hon_thi_goi_tay_moi_giam` · `Host.MocGiao` · `TC44_3_don_da_giao_bi_huy__o_ngoai_ba_ngay_van_duoc_tinh_lai` | Unit, Integration | có |

- Tổng BR: 18 · có test: 17 · ngoài phạm vi theo SRS: 1 (`BR-REP-002-015`, `ACC-001`) · chưa phủ: 0.

### Hai khoảng trống giao cho lượt này

| Khoảng trống | Trước | Nay |
|---|---|---|
| `TC-94` (b), cặp gọi tay trên cùng một mốc (`02–10/12` không liền, `01–10/12` liền; handover N316 §5 #8) | chỉ hàm thuần: `TC94_moc_chi_tien_khi_khoang_lien__LastRunAtUtc_chi_doi_khi_toi_hom_nay` | thêm tầng app service: `TC94_b_goi_tay_tu_moc_cong_1_giu_ca_ba_truong__tu_ngay_cua_moc_thi_moc_tien` (2 ca, `TongHopBaoCaoService.ChayAsync`, repo trong bộ nhớ). **Chưa** có bản PostgreSQL thật cho riêng cặp này |
| Test UI ở `apps/admin-web/lib/` chạy `environment: node`, không DOM (handover N317 §5 #5) | — | Không thêm gói (không jsdom, không RTL). Phân tầng ở bảng dưới |

| Hành vi của màn lãi gộp | Tầng phủ |
|---|---|
| Quyền dựng/không dựng vùng, năm cờ, `null` ra `—`, `daTongHop = false`, nhãn thiếu phí, hàng SKU, nhãn tạm tính, cảnh báo số cũ, nội dung CSV, khoá i18n vi/en | `FE` (Vitest, `node`) |
| Bấm lọc SKU, chuyển trang, đổi khoảng ngày, bấm Thử lại, tải tệp CSV | **Chưa phủ** ở Vitest; cần trình duyệt (E2E hoặc kiểm tay, lượt 3) |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước lượt này | Sau | Ghi chú |
|---|---|---|---|
| Unit `test/eCommerce.Tests` | 6546 | 6549 | +2 ca `TC-94` (b), +1 `TC-04`; số đo ở §4 |
| Integration | 1260 (handover N316) | 1260 | lượt này không thêm, không chạy lại |
| Application (app service mới của `WP-32`) | đủ | đủ | `GetGrossMarginAsync`, `GetDataQualityAsync`: đúng (`TC68_TC70_happy__tong_ky__diem_ngay__hang_SKU__cau_noi`), sai dữ liệu (`Khoang_ngay_sai__nem_nhu_bao_cao_doanh_thu__ca_hai_method`), sai quyền (`TC53_…`) |
| API 200/401/403 | đủ | đủ | `TC53_…` cho `gross-margin` và `data-quality` |
| UI Vitest | 603 (handover N317) | 603 | không đổi |
| E2E | 8 luồng | 8 luồng | chỉ bỏ một import thừa ở `apps/admin-web/e2e/tests/08-xuat-csv.spec.ts` (warning lint), chưa chạy lại E2E |

## Negative control

Đối chứng của lượt này (`tools/agents/negative-control.ps1` tự ghi dòng). Log đỏ của cả hai là ca test trượt ở `Assert`, không phải lỗi biên dịch.
Lượt đầu của `NC-N318-2` **không đỏ** (`exit 0`): dữ liệu của ca `TC-04` để tiền VAT bằng `0` ở mọi dòng. Đã thêm `TienVat` vào dữ liệu gieo rồi chạy lại.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-28 | NC-N318-1 | modules/Reporting/eCommerce.Reporting.Domain/BangTongHop/AggDailySales.cs:182 | if (tuNgay > (LastAggregatedDate ?? KhoangTongHop -> if (tuNgay > (LastAggregatedDate?.AddDays(1) ?? KhoangTongHop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC94_b_goi_tay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N318-2 | modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:540 | diem.TienVat += co.Vat; -> diem.TienVat = co.Vat; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC04_doanh_thu_diem_thang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

### Đã có từ `W32-2` — nguồn: [handover N316](../nhanh/handover-n316.md) §1

Chạy trên bản đã commit bằng `tools/agents/negative-control.ps1`. Handover ghi: đỏ → khôi phục xanh, log đỏ đều là test trượt.
Handover không ghi mã thoát, tệp:dòng hay tên ca của từng đối chứng.

| Mã | Đột biến | Kết quả |
|---|---|---|
| `NC-711-1` | khoảng tự động bỏ ngày của mốc | đỏ → xanh |
| `NC-711-2` | luật liền mốc trở về `mốc + 1` | đỏ → xanh |
| `NC-712-1` | bỏ lời gọi chặn chốt kỳ chưa kết thúc | đỏ → xanh |
| `NC-712-2` | lấy ngày UTC thay ngày Việt Nam | đỏ → xanh |
| `NC-2e-1` | lọc giá vốn theo SKU trước khi tính tổng kỳ | đỏ → xanh |
| `NC-2e-2` | làm tròn giá vốn ở tổng | đỏ → xanh |
| `NC-2e-3` | phí trống coi là `0` | đỏ → xanh |
| `NC-2e-4` | bỏ quyền `GrossMargin` ở controller | đỏ → xanh |
| `NC-2e-5` | bỏ quyền `GrossMargin` ở app service | đỏ → xanh |

### Đã có từ `W32-3` — nguồn: [handover N317](../nhanh/handover-n317.md) §1

| Mã | Đột biến | Ca trượt | Kết quả |
|---|---|---|---|
| `NC-FE-1` | luôn dựng vùng lãi gộp dù không có quyền | 1 | đỏ → xanh |
| `NC-FE-2` | `daTongHop = false` vẫn dựng số | 1 | đỏ → xanh |
| `NC-FE-3` | tỷ lệ `null` hiện thành số | 1 | đỏ → xanh |
| `NC-FE-4` | CSV giữ cột lãi gộp khi thiếu giá vốn | 1 | đỏ → xanh |
| `NC-FE-5` | luôn hiện cảnh báo thiếu phí | 2 | đỏ → xanh |

## 4. Cổng

Đo ở lượt này, trên HEAD `45fdf23f` cộng thay đổi test chưa commit, Windows:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (bằng baseline) |
| `dotnet test test/eCommerce.Tests --no-build` | 6549/6549, 0 skip |
| `pnpm lint` (`apps/admin-web`) | exit 0, 0 warning (trước: 1) |
| `pnpm typecheck` | exit 0 |
| `pnpm test` | 603/603 |

Không chạy lại ở lượt này: `eCommerce.IntegrationTests`, `pnpm build`, `gen:api`, E2E, `kiem-tat-ca.ps1`.

## 5. Chưa phủ / nợ

| Nợ | Lý do | Chủ · hạn |
|---|---|---|
| Màn lãi gộp chưa xem trên Host thật; probe HTTP; E2E; ảnh `#19`; thao tác bấm | giao lượt 3 của `W32-4` | `qa` · `W32-4` lượt 3 |
| `TC-23` của SRS (đổi `TaxRateSchedule` không đổi báo cáo cũ, integration) chưa viết. Đừng nhầm với ca E2E cùng tên của `D-715`, đã xử lý ở `45fdf23f` | cách ly đã được chặn bằng tham chiếu assembly (`TC32_…`); ca integration cần seed biểu thuế | `qa` · khi có WP chiều thuế suất |
| `TC-31` thiếu ngữ cảnh tenant ⇒ từ chối | chưa có ca riêng; hiện dựa vào query filter và `[Authorize]` cấp class | `qa` · trước release |
| `TC-19`, `TC-26`, `TC-27` (đọc khi job ghi, 2 instance, Redis chết) | chưa có ca đúng tên; `TC80`/`TC81` chỉ phủ khoá và ghi song song trên PostgreSQL | `qa` · trước release |
| `TC-28`, `TC-29`, `TC-66`, `TC-67` (NFR hiệu năng, kích thước) | cần bộ dữ liệu lớn và đo riêng | `qa` · trước release |
| `TC-17`, `TC-18`, `TC-20` phần xuất phía server | thuộc `ACC-001` | `ACC-001` |
| `TC-37`, `TC-56`–`TC-62`, `TC-64`, `TC-65` (`RptGrossMarginSnapshot`), `TC-41` (settlement) | hoãn khỏi `WP-32` (`D-699`), chờ `REC-002` | WP dựng bảng |

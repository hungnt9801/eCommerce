# Testplan `REP-002` — báo cáo doanh thu và lãi gộp

- SRS: [`rep-002-bao-cao-doanh-thu-lai-gop.md`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) §8.1, §14
- WP-32, hàng `W32-4`, nhánh `feat/gd3-wp32-bao-cao-lai-gop` · viết phiên `N318`–`N319`, 28/12/2026
- Lượt 1: testplan và test còn thiếu. Lượt 3: probe HTTP (§4a) và kiểm màn trên Host thật (§4b). Lượt 4: ca cho hai P2 của review và `D-717` (§3a).
- Ảnh `#19` (§4c): làm xong theo `D-718` — đổi mask bốn ô tổng, thêm khẳng định, đối chứng tắt cờ đạt, sinh lại đúng một ảnh.
- E2E của hàng: đo ở run CI của hàng, **chưa có số**.

Viết tắt tệp: `U/` = `test/eCommerce.Tests/Reporting/` · `I/` = `test/eCommerce.IntegrationTests/Reporting/` ·
`FE` = `apps/admin-web/lib/report-gross-margin.test.ts` · `Host.*` = `I/ReportingCongKyChotHostTests.*.cs`.

## 1. Phủ BR

| BR | Test (tệp · tên ca) | Tầng | Trạng thái |
|---|---|---|---|
| BR-REP-002-001 | `U/RepBatBienTests.cs` · `TC02_TC76_ca_module_chi_job_va_tong_quan_don_hang_duoc_dung_bang_don`, `TC02_ReportAppService_chi_GetTongQuanDonHangAsync_dung_bang_giao_dich`, `TC02_hop_dong_Application_Contracts_KHONG_tham_chieu_entity_giao_dich` | Unit (quét mã) | có |
| BR-REP-002-002 | `U/LaiGopTongHopTests.cs` · `TC16_TC73_mot_dong_thieu_gia_von_trong_ky__GrossProfit_null_va_CostMissing__khong_thay_bang_0`, `TC69_loc_Sku__khong_co_lai_gop_sau_phi__OrderLevelFeesNotAllocated__lai_gop_dong_van_co` · `U/ChupGiaVonTests.cs` · `TC63_gia_von_khac_VND_hoac_khong_ro_loai_tien__CostMissing__MOT_Warning__ngay_van_duoc_ghi` · `I/PostgreSqlWp32LaiGopSchemaTests.cs` · `TC78_CHECK_gia_von__co_va_so_khong_duoc_noi_nguoc__0_duoc_nhan__am_bi_chan` · `Host.GiaVon` · `D717_gia_von_duyet_muon__luot_tu_dong_khong_doi_dong__chot_ky_van_duoc`, `D717_gia_von_duyet_muon__rebuild_khoang_do__co_gia_von__het_dong_thieu__doanh_thu_khong_doi` · `Host.AnhDoc` · `Chat_luong__tong_hop_commit_xen_giua__so_dem_theo_anh_luc_doc_o` (**thêm ở N318 lượt 4**) | Unit, Integration, FE | có |
| BR-REP-002-003 | `U/Wp08BaoCaoTests.cs` · `DoD_doanh_thu_bao_cao_BANG_tong_chung_tu_ban_le_va_don_hang` · `U/LaiGopTongHopTests.cs` · `TC70_cau_noi_SKU_xuong_ky__40000_tru_4000_tru_5000_tru_15000_bang_16000` · `Host.LaiGopDoc` · `D714_ii_ba_hoa_don_0_333_x_10001__RevenueNet_9990_99_bang_tong_SKU__cau_noi_lech_0` · `Host.DocLai` · `TC82_chi_o_DonHang_doi__fact_va_o_gop_BanLe_cung_ngay_giu_nguyen` · `U/LaiGopDocAppServiceTests.cs` · `Doc_chung_mot_anh__mot_UoW_rieng_RepeatableRead_da_hoan_tat` · `Host.AnhDoc` · `Lai_gop__tong_hop_commit_xen_giua_hai_cau_doc__so_cung_mot_anh__cau_noi_lech_0` (**thêm ở N318 lượt 4**) | Unit, Integration | có |
| BR-REP-002-004 | `U/LaiGopPhiVaSchemaTests.cs` · `TC75_khong_bang_Rpt_nao_luu_lai_gop` · `U/LaiGopDocAppServiceTests.cs` · `TC04_doanh_thu_diem_thang_bang_tong_cac_diem_ngay_cua_thang` (**thêm ở N318**), `TheoThang__moi_thang_mot_diem__cong_cac_ngay_cua_thang` | Unit | có |
| BR-REP-002-005 | `U/LaiGopPhiVaSchemaTests.cs` · `TC46_CostUnitAmount_la_numeric_18_4__hai_cot_tien_phi_la_18_2`, `TC48_lam_tron_MOT_lan_o_tien_gia_von_dong__khong_lam_tron_don_gia_truoc`, `TC49_gia_von_ky_la_tong_cac_dong_DA_lam_tron`, `TC90_lam_tron_mot_lan_o_tong_o__ca_hai_cot_phi` · `U/LaiGopTongHopTests.cs` · `TC50_D714_ba_dong_0_5_nhan_1001__gia_von_1503__khong_lam_tron_o_tong` · `U/RepVanHanhTests.cs` · `ReportingDomain_KHONG_co_kieu_double_float` | Unit | có; vế "không so tiền bằng `==`" là quy ước review (SRS ghi rõ), không có test |
| BR-REP-002-006 | `U/Wp08BaoCaoTests.cs` · `DoD_chay_lai_HAI_lan_KHONG_nhan_doi_du_lieu` · `U/DocLaiKhoangTests.cs` · `TC89_o_giong_het__khong_xoa_khong_chen__LastRunAtUtc_van_tien`, `TC94_b_goi_tay_tu_moc_cong_1_giu_ca_ba_truong__tu_ngay_cua_moc_thi_moc_tien` (**thêm ở N318**) · `Host` · `TC81_rebuild_song_song_voi_luot_ghi_khac__ben_sau_cho__moi_dong_nguon_mot_fact` · `U/BaoDongNgayTests.cs` · `Luot_tu_dong__don_doi_ngay_hai_chieu__o_cu_va_o_dich_du_don__moi_don_mot_o` (**thêm ở N318 lượt 4**) | Unit, Integration | có |
| BR-REP-002-007 | `U/NhipDoTuoiTenantTests.cs` · `TC10_job_ban__bo_luot__khong_nem__Warning_va_lock_skipped_total__khong_dong_Failed`, `TC11_goi_tay_khi_ban__0001__khoa_cua_dung_tenant`, `Khoa_tong_hop__host_giu_ten_cu__tenant_co_khoa_rieng` · `U/RepVanHanhAppServiceTests.cs` · `TC04_tong_hop_khi_KHONG_giu_duoc_khoa__nem_KhongGianhDuocKhoa` | Unit | có |
| BR-REP-002-008 | `U/Wp08BaoCaoTests.cs` · `Dong_nguon_TRUNG_trong_mot_luot_thi_NEM_Reports_0008`, `Dong_MO_COI_thi_NEM_Reports_0005`, `ChungTu_co_chiet_khau_nhung_KHONG_co_dong_thi_NEM_Reports_0009`, `Dong_tong_hop_KHONG_nhan_doanh_thu_AM` | Unit | có |
| BR-REP-002-009 | `U/Wp08BaoCaoTests.cs` · `DoanhThu_chung_tu_bang_tien_dong_TRU_chiet_khau_chung_tu` · `U/LaiGopTongHopTests.cs` · `TC68_LG2_ky_mot_don__100000_tru_60000_tru_5000_tru_15000_bang_20000` · `U/RepVanHanhAppServiceTests.cs` · `TC03_chay_lai_1000_lan_cung_ngay__so_dong_va_so_lieu_KHONG_doi` | Unit | có (tính "thuần" của hàm là quy ước thiết kế; test đo tính tất định) |
| BR-REP-002-010 | `U/RepBatBienTests.cs` · `TC20_du_TAM_entity_read_model_la_IMultiTenant_va_TenantId_nullable` · `Host.NhipTenant` · `TC93_TC12_mot_nhip__moi_tenant_co_du_fact_va_chi_cua_minh` · `I/PostgreSqlWp26ReadModelNndTests.cs` · `TC06_hai_tenant_cung_khoa_nghiep_vu__cung_ton_tai` | Unit, Integration | có |
| BR-REP-002-011 | `U/RepBatBienTests.cs` · `TC15_module_nguon_KHONG_tham_chieu_assembly_Reporting` | Unit (reflection) | có |
| BR-REP-002-012 | `U/RepBatBienTests.cs` · `TC21_module_Reporting_KHONG_co_SQL_noi_chuoi`, `TC21_tham_so_nhom_sap_xep_la_tap_DONG_enum_khong_phai_chuoi` | Unit (quét mã) | có |
| BR-REP-002-013 | `U/Wp08BaoCaoTests.cs` · `Khoang_da_o_cuoi_thi_RONG_va_KHONG_phai_loi` · `U/RepVanHanhAppServiceTests.cs` · `TC17_doanh_thu_read_model_RONG__DaTongHop_false_va_KHONG_co_ngay_moc` · `U/NhipDoTuoiTenantTests.cs` · `TC07_khoang_khong_co_so__DaTongHop_false_van_mang_do_tuoi`, `TC43_IsStale_khi_tuoi_LON_HON_900_giay` · `U/LaiGopDocAppServiceTests.cs` · `D714_iv_khoang_khong_co_o_nao__DaTongHop_false__du_khoang_khac_co_so` · `FE` · ``"`daTongHop = false` ⇒ *chưa tổng hợp*, không ô số, không bảng, dù API trả 0"`` · `apps/admin-web/lib/report-revenue-page.test.ts` · ``"`daTongHop = false` kèm các điểm `0` ⇒ không số `0`, không bảng, không cột, CSV không dòng"``, ``"đã tổng hợp mà doanh thu bằng 0 ⇒ `0` thật vẫn hiện ở bảng và CSV"`` (vùng doanh thu, `6a44893b`) | Unit, FE | có |
| BR-REP-002-014 | `U/Wp08BaoCaoTests.cs` · `DoD_doanh_thu_bao_cao_BANG_tong_chung_tu_ban_le_va_don_hang` (VAT lấy từ `TaxAmount` đã ghi trên dòng) · `U/RepBatBienTests.cs` · `TC32_Reporting_Application_chi_tham_chieu_Contracts_cua_Pricing_va_ShippingHub` (không tham chiếu được cấu hình thuế) · `U/LaiGopTongHopTests.cs` · `TC38_hai_chung_tu_cung_tien_truoc_VAT__VAT_0_va_10__cung_lai_gop`, `TC39_VatAmount_khac_0__LG2_bang_DT_tru_gia_von_tru_phi__ham_lai_gop_khong_nhac_thue` | Unit | có; `TC-23` (đổi `TaxRateSchedule`, integration) chưa viết, xem §5 |
| BR-REP-002-015 | Không có test trong `REP-002`: nhật ký xuất có audit **thuộc `ACC-001`, không thực hiện trong `REP-002`** (SRS §3.2, §8.1; `TC-08`) | — | ngoài phạm vi (theo SRS) |
| BR-REP-002-016 | `test/eCommerce.Tests/Authorization/BatBienPhanQuyenTests.cs` · `TC02b_chieu_NGUOC_lai_hang_so_va_dinh_nghia_phai_KHOP_NHAU` · `U/LaiGopDocAppServiceTests.cs` · `TC52_lai_gop_gan_quyen_hep__data_quality_chi_quyen_doc`, `TC54_method_chi_can_Reports_khong_tra_truong_gia_von_hay_lai_gop` · `Host` · `TC53_lai_gop_va_chat_luong_du_lieu_qua_HTTP__401_403_200__400_phan_trang__409_0018`, `TC55_seed_cap_GrossMargin_cho_admin__vai_tro_co_Reports_khong_tu_co` · `FE` · `không quyền ⇒ không dựng, không gọi gross-margin, vùng doanh thu vẫn có` | Unit, API, FE | có; vế "thiếu ngữ cảnh tenant" (`TC-31`) chưa có ca riêng, xem §5 |
| BR-REP-002-017 | `U/XepNgayGhiNhanTests.cs` · `Dong3_ngay_giao_mo__lay_ngay_giao_du_xac_nhan_ngay_sau`, `TC83b_ca_hai_ngay_deu_da_chot__bi_ky_chot_chan__tra_ngay_giao` · `U/MocGiaoTests.cs` · `TC42_10_o_duoc_tinh_lai_du_ca_don_cu_lan_don_moi` · `Host.MocGiao` · `TC42_1_2_7_ngay_theo_moc_giao_gio_VN__trong_thi_theo_xac_nhan__chay_lai_khong_doi`, `TC99_3_5_doi_co_hai_chieu_roi_rebuild_khoang_mo__moi_don_dung_mot_o` · `test/eCommerce.Tests/ShippingHub/ShippingHubMocGiaoTests.cs` · `U/BaoDongNgayTests.cs` · `Chuoi_giao_hom_truoc_doi_soat_hom_sau__mam_chi_don_cuoi__S_mot_ngay`, `Ngay_yeu_cau__don_chua_co_fact_van_duoc_ghi_o_ngay_giao__khong_lan_tiep`, `Ngay_keo_them__van_nhan_don_co_ngay_dich_la_no_va_don_co_fact_o_no`, `Ngay_keo_them__don_bi_ky_chot_chan__van_nem_0011` (**thêm ở N318 lượt 4**) | Unit, Integration | có |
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
| Bấm lọc SKU, chuyển trang, đổi khoảng ngày, bấm Thử lại, tải tệp CSV | Không phủ ở Vitest. Đã bấm trên trình duyệt (§4b), trừ *Thử lại*; chưa có test tự động |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước lượt này | Sau | Ghi chú |
|---|---|---|---|
| Unit `test/eCommerce.Tests` | 6546 | 6557 | lượt 1: +2 ca `TC-94` (b), +1 `TC-04`; lượt 4: +8 ca (bao đóng S, đọc một ảnh); số đo ở §4 |
| Integration | 1260 (handover N316) | 1264 | lượt 4: +2 ca đọc một ảnh, +2 ca `D-717`. Con số 1264 là cộng tay; lượt 4 chỉ chạy bộ lọc ở §4 |
| Application (app service mới của `WP-32`) | đủ | đủ | `GetGrossMarginAsync`, `GetDataQualityAsync`: đúng (`TC68_TC70_happy__tong_ky__diem_ngay__hang_SKU__cau_noi`), sai dữ liệu (`Khoang_ngay_sai__nem_nhu_bao_cao_doanh_thu__ca_hai_method`), sai quyền (`TC53_…`) |
| API 200/401/403 | đủ | đủ | `TC53_…` cho `gross-margin` và `data-quality` |
| UI Vitest | 603 (handover N317) | 605 | +2 ca vùng doanh thu khi chưa tổng hợp (`6a44893b`); số đo ở §4 |
| E2E | 8 luồng | 8 luồng | không thêm luồng. Hàng này bỏ một import thừa ở `apps/admin-web/e2e/tests/08-xuat-csv.spec.ts` và sửa ca `#19` của `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`. Toàn bộ E2E đo ở run CI của hàng, **chưa có số**; lượt chạy trong container ở §4c chỉ để dựng dữ liệu cho ảnh, không tính là bằng chứng cổng |

## Negative control

Đối chứng của lượt này (`tools/agents/negative-control.ps1` tự ghi dòng). Log đỏ của cả hai là ca test trượt ở `Assert`, không phải lỗi biên dịch.
`NC-N319-1` (khẳng định bốn ô tổng của ảnh `#19`, §4c): log đỏ trượt ở `toHaveText`, mong `/^\d{1,3}(\.\d{3})*$/`, nhận `—`;
lệnh test chép tệp vào container `n318-anh`, `pnpm build` rồi chạy ca `#19` (script tạm trong `artifacts/`, không commit).
Lượt đầu của `NC-N318-2` **không đỏ** (`exit 0`): dữ liệu của ca `TC-04` để tiền VAT bằng `0` ở mọi dòng. Đã thêm `TienVat` vào dữ liệu gieo rồi chạy lại.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-28 | NC-N318-1 | modules/Reporting/eCommerce.Reporting.Domain/BangTongHop/AggDailySales.cs:182 | if (tuNgay > (LastAggregatedDate ?? KhoangTongHop -> if (tuNgay > (LastAggregatedDate?.AddDays(1) ?? KhoangTongHop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC94_b_goi_tay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N318-2 | modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:540 | diem.TienVat += co.Vat; -> diem.TienVat = co.Vat; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC04_doanh_thu_diem_thang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N318-3 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/BaoDongNgay.cs:149 | if (nhanMoiUngVien \|\| ThuocO(don, ngay)) -> if (nhanMoiUngVien \|\| ThuocO(don, ngay) \|\| don.OrderId != Guid.Empty) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BaoDongNgayTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N318-4 | modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:375 | isolationLevel: IsolationLevel.RepeatableRead -> isolationLevel: IsolationLevel.ReadCommitted | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Lai_gop__tong_hop_commit_xen_giua | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N318-5 | modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:548 | .Where(x => !x.CostMissing) -> .Where(x => x.Id != Guid.Empty) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D717_gia_von_duyet_muon__rebuild | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N318-6 | apps/admin-web/app/[business]/report/revenue/page.tsx:94 | daTongHop ? (bc?.diem ?? []) : [] -> (bc?.diem ?? []) | cd apps/admin-web; pnpm exec vitest run lib/report-revenue-page.test.ts; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-N319-1 | apps/admin-web/components/report/RevenueStats.tsx:41 | daTongHop ? money(n) -> daTongHop && n !== 0 ? money(n) | pwsh -NoProfile -File D:/Projects/Tools/eCommerce/artifacts/agents/n319-anh/nc-run.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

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

## 3a. Lượt 4 — hai P2 của review và `D-717`

| Nguồn | Ca | Trên mã trước khi sửa |
|---|---|---|
| `REP-002-a-review` #1 (bao đóng S lan ngược) | `Chuoi_…__S_mot_ngay` (3 và 400 đơn), `Ngay_yeu_cau__…__khong_lan_tiep` | đỏ (3 ca) |
| như trên, canh lọc quá tay | `Ngay_keo_them__van_nhan_…`, `Luot_tu_dong__don_doi_ngay_hai_chieu__…`, `Ngay_keo_them__don_bi_ky_chot_chan__…` | xanh (đúng vai trò: mã cũ không lọc) |
| `REP-002-b-review` #1 (hai câu đọc hai ảnh) | `Doc_chung_mot_anh__…` (2 ca), `Lai_gop__…__cau_noi_lech_0`, `Chat_luong__…__so_dem_theo_anh_luc_doc_o` | đỏ (4 ca); lãi gộp ra `10.000` thay vì `40.000`, đếm thiếu ra `2` thay vì `1` |
| `D-717` | hai ca `D717_…` | xanh (quyết định không thêm mã) |

Cách đo "mã trước khi sửa": bản chép mã nguồn trong `artifacts/` (đã xoá), bốn tệp sản phẩm lấy từ HEAD bằng `git show`. Cây làm việc
không bị đụng.

Đột biến thử trên bản chép mang mã mới (không phải bằng chứng của `negative-control.ps1`, bảng §Negative control chưa có dòng cho chúng):

| Đột biến | Ca đỏ |
|---|---|
| tắt bộ lọc ngày kéo thêm | `Chuoi_…` (2), `Ngay_yeu_cau_…` |
| ngày được yêu cầu cũng bị lọc | `Ngay_yeu_cau_…` |
| `ThuocO` bỏ vế ngày đích · bỏ vế `NgayCu` | `Ngay_keo_them__van_nhan_…` |
| `ThuocO` bỏ vế kỳ chốt chặn | `Ngay_keo_them__don_bi_ky_chot_chan__…` |
| ngày kéo thêm không nhận ứng viên nào | `Luot_tu_dong__don_doi_ngay_hai_chieu__…` |
| `RepeatableRead` → `ReadCommitted` | hai ca `commit_xen_giua` |
| dòng đang thiếu giá vốn không được tra lại | `D717_…__rebuild_…` |
| chốt kỳ luôn bị chặn (`conMo + 1`) | `D717_…__chot_ky_van_duoc` |

Phân tầng: ca chuỗi S đo trên bộ nạp giả (hàm thuần). Chưa có ca Host riêng cho chuỗi này.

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

Đo ở lượt 4, trên HEAD `cc152e3d` cộng mã `be` và test chưa commit, Windows:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6557/6557, 0 skip |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "…Reporting\|BaoCao\|Wp26\|Wp32"` | 148/148, 0 skip |

Đo ở phiên `N319`, trên HEAD `b1248ca2` cộng thay đổi spec ảnh chưa commit, Windows, trong `apps/admin-web`:

| Lệnh | Kết quả |
|---|---|
| `pnpm typecheck` | exit 0 |
| `pnpm lint` | exit 0, 0 error, 22 warning, cả 22 nằm trong script tạm gitignored `apps/admin-web/e2e/.run/` của lượt 3 |
| `pnpm test` | 605/605, 28 tệp |

Đo lại ở phiên `N319` sau khi làm `D-718`, trên HEAD `30e53eab` cộng spec và ảnh `#19` chưa commit: `pnpm typecheck` exit 0;
`pnpm lint` exit 0 (0 error, 22 warning); `pnpm test` exit 0, 605/605, 28 tệp.

Không chạy ở phiên `N319`: `dotnet build`, `dotnet test` (từ lượt 4 không tệp .NET nào đổi), `gen:api`, E2E, `kiem-tat-ca.ps1`.
`pnpm build` chỉ chạy trong container ảnh (§4c), không tính là bằng chứng cổng.

## 4a. Lượt 3 — Host thật, probe HTTP (`D-716` ①(5))

Môi trường: DB nháp mới `ecommerce_w32l3_n318` (PostgreSQL 5433, migrate bằng `DbMigrator`, 77 migration), Redis 6380 database 7,
Host `Development` từ bản build của HEAD `423a922e`. Script tạm ở `apps/admin-web/e2e/.run/n318l3/` (gitignored).

Dữ liệu gieo qua API: kho, phiếu nhập 23 SKU, giá vốn **đã duyệt** cho `SKU-01`…`SKU-22` (60% giá bán), `SKU-23` không có giá vốn,
3 hoá đơn quầy, rồi `POST /api/v1/reports/aggregate` `01/11`–`28/12`. Ba chỗ **không** qua API (SQL trên DB nháp): lùi ngày một hoá đơn về
`15/11`; tạo ba tài khoản thử (`e2e_l3_xem` = vai trò chỉ có `eCommerce.Reports`, cấp bằng `PUT /api/v1/settings/permissions`;
`e2e_l3_khong` = không vai trò); tắt cờ buộc đổi mật khẩu của `admin`.

Số tính tay: kỳ `11/2026` doanh thu thuần `40.000 − 2.000 = 38.000`, giá vốn `24.000`, lãi gộp `14.000`, tỷ lệ `36,84%`;
ngày `28/12` doanh thu `2.760.000 − 5.000 = 2.755.000`. API trả đúng các số này.

| # | Người gọi | Lời gọi (`GET /api/v1/reports/…`) | `HTTP STATUS` | Điều thấy trong body |
|---|---|---|---|---|
| P1 | `admin` | `gross-margin`, `11/2026` | 200 | `14000`, `0.368421…`, cầu nối `16000 − 2000 = 14000`, `costMissing=false` |
| P2 | `admin` | `gross-margin`, `28/12` | 200 | `costAmount`, `grossProfitAmount`, `grossMarginPercent`, `cauNoi` đều `null`; `costMissing=true` |
| P3 | `admin` | `gross-margin`, `theoThang=true` | 200 | `2026-11` có số, `2026-12` lãi gộp `null` |
| P4 | `admin` | `data-quality` | 200 | `costMissingCount=1` |
| P5 | `xem` (không có `GrossMargin`) | `gross-margin` | **403** | body rỗng |
| P6 | `xem` | `data-quality` | 200 | chỉ số đếm (đúng thiết kế: quyền `Reports` là đủ) |
| P7 | không vai trò | `gross-margin` · `data-quality` | **403** · **403** | |
| P8 | không token | `gross-margin` · `data-quality` | **401** · **401** | |
| P9 | `admin` | `batBuocCoGiaVon=true`, `28/12` | **409** | `eCommerce:Reports:0018` |
| P10 | `admin` | `batBuocCoGiaVon=true`, `11/2026` | 200 | đủ giá vốn |
| P11 | `admin` | `batBuocCoGiaVon=true&sku=L3-SKU-01`, `28/12` | **409** | `0018` — SKU đang lọc đủ giá vốn nhưng phạm vi còn thiếu (`D-714` (2)) |
| P12 | `admin` | `sku=L3-SKU-01`, `01/11`–`28/12` | 200 | tổng kỳ **bằng** lời gọi không lọc (`2793000`, `7000`, `costMissing=true`); `tongSoSku=1`; hàng SKU `30000/18000/12000`; `cauNoi=null` |
| P13 | `admin` | `skipCount=20&maxResultCount=20`, `28/12` | 200 | `tongSoSku=23`, 3 hàng |
| P14 | `admin` | `maxResultCount=501` | **400** | validation |
| P15 | `admin` | khoảng `09/2026` | 200 | `daTongHop=false` (API vẫn trả `0` cho giá vốn, lãi gộp ⇒ FE phải không hiện) |

Quan sát (không phải lỗi của hàng này, chưa kiểm lịch sử): body `409` có `message = "An internal error occurred during your request!"`
kể cả khi gửi `Accept-Language: vi`; mã và `data.lyDo` đúng.

## 4b. Lượt 3 — màn `/report/revenue` trên trình duyệt

Chromium (Playwright, script tạm), `next start` trên bản `.next` build lúc 04:47 ngày 28/12 (sau `bc322504`), cùng Host và dữ liệu của §4a.
Ảnh và CSV ở `apps/admin-web/e2e/.run/n318l3/` (không commit); đã mở xem ảnh `s1`, `s2`, `s4`, `s5`, `s6`, `s7`.

| # | Thao tác | Điều thấy | So với `REP-002` §10, arch §9.2 |
|---|---|---|---|
| U1 | `admin`, mặc định 30 ngày (có dòng thiếu giá vốn) | Ô giá vốn, lãi gộp, tỷ lệ và cả cầu nối là `—`; cờ *"chưa có giá vốn — xem PRC-001"*; dòng `28/12` mang *(tạm tính)*, ngày đã qua không mang; *"đang hiện 20 / 23 SKU"*; hàng `SKU-23` giá vốn `—` | khớp |
| U2 | Đổi ngày sang `01/11`–`30/11`, bấm *Xem* | `38.000 / 2.000 / 24.000 / 14.000 / 36,84%`; cầu nối `16.000 − 2.000 = 14.000`; không cờ nào | khớp số tính tay |
| U3 | Tích *Gom theo tháng* | 2 điểm: `2026-11` có lãi gộp, `2026-12 (tạm tính)` `—` kèm ghi chú | khớp |
| U4 | Lọc `L3-SKU-01`, bấm *Lọc* | Tổng kỳ không đổi; nhãn *"tổng của mọi SKU trong kỳ, không riêng SKU đang lọc"*; *"1 / 1 SKU"*; lãi gộp kỳ, điểm và cầu nối trống | khớp (`D-714`) |
| U5 | Bấm *Sau* rồi *Trước* ở bảng SKU | Trang 2: `21–23 / 23`, *"đang hiện 3 / 23 SKU"*; 4/4 lần sang trang đạt; quay lại trang 1 đạt | khớp |
| U6 | Khoảng `09/2026` | Vùng lãi gộp chỉ có *"Chưa tổng hợp — chưa có số lãi gộp"*, không ô số, không bảng, không nút CSV | khớp ở vùng lãi gộp; vùng doanh thu xem `F2` |
| U7 | Lùi `LastRunAtUtc` 1 giờ (SQL) rồi tải lại | *"Số liệu mới tới 28/12/2026 · Bản tính lúc …"* và cảnh báo *Số cũ* | khớp |
| U8 | `e2e_l3_xem` (chỉ `Reports`), kể cả URL có `sku=` | Không có vùng lãi gộp, không chữ *Lãi gộp*/*Giá vốn* trên trang; HTML không có `grossProfitAmount`, `costAmount`, giá trị `24.000` hay hàng SKU; `GET /api/proxy/v1/reports/gross-margin` = **403** | khớp (`D-568`) |
| U9 | *Xuất CSV lãi gộp* khi thiếu giá vốn (mặc định; theo tháng) | BOM có; 6 cột, **không** có *Lãi gộp*, *Tỷ lệ lãi gộp*; ô giá vốn thiếu để trống, không `0` | khớp (TC-17) |
| U10 | *Xuất CSV lãi gộp* khi đủ giá vốn (`11/2026`) | 8 cột; `2026-11-15;38000;2000;24000;0;0;14000;0.3684210526315789` | khớp; tỷ lệ xuất dạng tỷ số thô |

### Phát hiện

Trạng thái sau review lát c (`docs/reviews/REP-002-c-review.md`):

- **F1** (review #2, P3): **chưa sửa, chưa xác nhận là lỗi sản phẩm** vì mới đo trên `next start` cục bộ trong khi bản build dùng
  `output: standalone`; triệu chứng có cả ở `order/manage`, nơi `WP-32` không đụng. Không chặn `REP-002`. Cần đo lại trên bản standalone
  hoặc container Linux, và trên commit trước `bc322504`; còn lỗi thì mở nợ P2 riêng cho cả Web Admin, không vá riêng màn này.
  Review ghi thêm: *Thử lại* cũng là link nên có thể bị theo, chưa đo.
- **F2** (review #1, P2): **đã sửa ở `6a44893b`**, hai ca ở `lib/report-revenue-page.test.ts`, đối chứng âm `NC-N318-6` (§Negative control).
  Chưa xem lại trên trình duyệt sau khi sửa. Mô tả dưới đây là hành vi **trước** khi sửa.

**F1 — điều hướng mềm cùng route không phải lúc nào cũng đổi màn.** Bấm một `Link` chỉ đổi query: request `?_rsc=` trả `200` nhưng URL và nội dung giữ nguyên.

- Tái hiện: mở `/230222/report/revenue?tu=2026-11-01&den=2026-12-28&theoThang=true&sku=L3-SKU-01`, chờ tải xong, bấm *Bỏ lọc*.
  Mong đợi: hết lọc. Thực tế: 1/3 lần đạt; 2 lần còn lọc sau 8 giây, bấm lại cũng không đổi. Mở thẳng đúng `href` đó thì đúng.
- *Mặc định 30 ngày* (link có trước `WP-32`): `admin` đạt 5/8, `e2e_l3_xem` đạt 0/8 (người này không có vùng lãi gộp).
- Đối chứng ngoài `WP-32`: tab ở `/230222/order/manage` đạt 1/4; `product/item`, `customer/list`, link sang route khác đạt 4/4.
- Không bị: *Xem*, *Lọc* (form `GET`), phân trang SKU (`router.push`).
- Kết luận được: triệu chứng có cả ở chỗ `WP-32` không đụng. **Chưa** xác định nguyên nhân, và **chưa** đo ở `next dev`, bản Linux hay commit trước
  `bc322504`, nên chưa tách được lỗi sản phẩm với lỗi của bản build cục bộ này (`next start` cảnh báo `output: standalone`).

**F2 — vùng doanh thu vẫn hiện số `0` khi `daTongHop = false`.** Khoảng `09/2026`: bốn ô tổng là `—`, nhưng câu dưới biểu đồ ghi
*"Tổng doanh thu 0 (bán lẻ 0, đơn hàng 0)"* và bảng có 30 dòng `0`. §10 (hàng *Banner độ tươi*, *Trạng thái rỗng*) đòi không hiện `0` và không hiện
bảng trống (BR-013). Diff `bc322504` không đổi phần logic này, nên là hành vi có sẵn.

Quan sát nhỏ: nhãn ngày đầu và cuối của trục biểu đồ tràn ra ngoài khung thẻ (biểu đồ doanh thu, không thuộc vùng lãi gộp).

### Chưa kiểm được ở lượt 3

- Khối lỗi và nút *Thử lại* của vùng lãi gộp (không tạo được lỗi riêng cho `gross-margin`).
- Cờ `readModelBeforeGrossMargin`, `feesNotAggregated`, `settlementPending`; kỳ `DaChot` (TC-79).
- Nhãn thiếu phí ship, phí sàn (TC-91 ⑦): dữ liệu gieo không có đơn hàng.
- Máy chủ Next có gọi `gross-margin` cho người không quyền hay không: Host không ghi log từng request; chỉ kiểm được HTML và BFF, phần không gọi dựa vào Vitest.
- Tiếng Anh, theme tối, màn hẹp.

## 4c. Ảnh `#19 report/revenue` (`D-716` ①(4))

Môi trường: container `n318-anh` (image `ecommerce-sinh-anh-linux:u52`), mã là `git archive` của `b1248ca2`, DB nháp
`ecommerce_n318_anh` (`DbMigrator`, danh mục địa chỉ tối thiểu, dữ liệu do bộ E2E dựng). Các lượt chạy thuộc phiên `N318`, trước khi máy tắt;
phiên `N319` đọc lại log và mở lại ảnh, **không chạy lại**. Log ở `/work/.logs/` trong container, ảnh ở `artifacts/agents/n318-anh/` (không commit).

### (a) Từng chỗ khác giữa expected và actual

Ảnh: `artifacts/agents/n318-anh/truoc/` (spec chưa sửa, expected là ảnh chuẩn đang commit). Cả bộ so ảnh ở lượt đó (log `vis0`): 93 đạt, 1 trượt (`#19`),
129 068 pixel, tỉ lệ `0,10`. Run CI `52169248518` trượt cùng ca với 129 075 pixel. Ngoài việc mở ảnh, đã so từng pixel sau khi bù độ dời 34 px:
vùng `y < 249` và thanh bên (`x < 256`) khác 0 pixel.

| # | Chỗ khác (toạ độ trên ảnh chuẩn) | Đo | Trong danh sách được phép của `D-716`? |
|---|---|---|---|
| 1 | Dòng mới *"Số liệu mới tới 28/12/2026 · Bản tính lúc 28/12/2026 08:17"* giữa khối lọc và bốn ô tổng | dải `y 257–282` | có: dòng độ tươi mới |
| 2 | Mọi khối bên dưới (bốn ô tổng, biểu đồ, chú giải, *Xem bảng số liệu*, đầu bảng) đẩy xuống | 34 px | có: vùng bị đẩy xuống |
| 3 | **Ô *Đơn hàng*: mask giá trị hẹp từ 83 px còn 15 px** (giá trị hiện là `0`) | 1 904 pixel | **KHÔNG** |
| 4 | Ô *Tổng doanh thu*: mask giá trị 82 → 81 px | 28 pixel | không; giá trị đổi, dưới ngưỡng |
| 5 | Vùng mask nhãn trục biểu đồ tràn hai mép hẹp 1 px mỗi bên | 24 pixel | không; glyph nhãn, dưới ngưỡng |

Không thấy trong khung 1440×900: vùng lãi gộp, câu định nghĩa tiền, nhãn *tạm tính*. Ảnh không ở trạng thái lỗi và không có cảnh báo *Số cũ*.

Nguyên nhân của chỗ 3 (suy ra từ mã và DB, **chưa** chạy đối chứng tắt cờ):

- `Reporting:DonHangTheoMocGiao` mặc định bật (`ReportingOptions.cs:39`, thêm ở `a68a277e`, `D-700`): đơn chỉ vào doanh thu khi có vận đơn
  đã giao và đối soát (`BoNapDon.cs:42-44`).
- Đơn do E2E gieo (`apps/admin-web/e2e/support/don-hang.ts`) không có vận đơn. DB nháp đọc ở `N319` (chu kỳ dựng lại, xem dưới): 3 đơn
  `E2E-DH-*`, không đơn nào `Delivered`; `RptAggDailySales` chỉ có dòng nguồn bán lẻ (`30000`), không có dòng nguồn đơn hàng.
- Ảnh chuẩn đang commit (`824b24a0`, 26/12) sinh trước `a68a277e` (27/12), khi đơn còn tính theo ngày tạo.

**Kết luận (a):** chỗ 3 nằm ngoài danh sách ⇒ theo `D-716` ①(4)(a) lượt `N318` **không sinh lại ảnh chuẩn**. `D-718` (1) nhận
thêm chỗ 3, 4, 5 vào danh sách được phép, không giao `fe`; phần làm tiếp ở mục *Lượt `D-718`* dưới đây.

### (b)(c) Spec

`01-tinh.spec.ts`, ca `#19`: thêm mask `getByTestId("report-freshness")`; trước khi chụp khẳng định dòng độ tươi hiện và chữ *Số cũ* không có.
Không đổi ngưỡng, `retries`, mask chung.

### Phép đo trên ảnh ứng viên cũ (mask cũ; theo `D-718` (5) không dùng làm bằng chứng)

Ảnh ứng viên: `artifacts/agents/n318-anh/ung-vien/19-report-revenue-actual.png`, md5 `566b5cf0c24295c9cc0982d6a555d444`
(`playwright.cand.config.ts` chỉ đổi `snapshotPathTemplate` sang `__candidate__/`; `playwright.nc0.config.ts` thêm `maxDiffPixelRatio: 0`).
Mỗi lượt là một ca, `--retries=0` ở các lượt trượt có in lệnh. Giờ là giờ sửa log theo đồng hồ container (UTC).

| Log | Giờ | Ngưỡng · mask độ tươi | Kết quả |
|---|---|---|---|
| `luot1` | 01:56:43 | `0.001` · có | 1 passed, 0 skipped |
| `luot2` | 02:02:17 | `0.001` · có | 1 passed, 0 skipped |
| `nc0-co-mask` | 01:57:10 | `0` · có | 1 passed |
| `nc0-bo-mask` | 01:58:40 | `0` · **bỏ** | **failed**, 19 633 pixel |
| `nc001-bo-mask` | 01:59:10 | `0.001` · **bỏ** | **failed**, 19 633 pixel |
| `nc0-khoi-phuc` | 01:59:54 | `0` · có | 1 passed |
| `nc-stale` | 02:01:18 | `0.001` · có | **failed** ở `toHaveCount(0)` của *Số cũ* (nhận 1) |

Giữa lúc chụp ảnh ứng viên và `luot1`, DB nháp đã được dựng lại (`migrate.log` 01:49:59, E2E chạy lại), ảnh ứng viên vẫn khớp.
Lượt đạt không in lệnh, nên ngưỡng của chúng suy từ tên log và tệp cấu hình. Log `nc-stale` không ghi cách tạo cảnh báo *Số cũ*.

Lượt cả bộ 94 ca với ảnh ứng viên (235 ảnh chuẩn còn lại giữ nguyên byte) bị máy tắt cắt ngang: 39 ca đạt, 0 trượt, trong đó có `#19`.
**Không** tính là cả bộ đạt.

### Lượt `D-718` (phiên `N319`) — mask mới, đối chứng tắt cờ, sinh lại ảnh

**Spec (`D-718` (2)(3)).** Ở ca `#19`, mask `main .ui-stat-card__value` đổi thành `main .ui-stat-card__value-row`; thêm khẳng định bốn
`main .ui-stat-card__value` đầu khớp `^\d{1,3}(\.\d{3})*$`. **Ảnh không canh giá trị số** (cả hàng giá trị bị che); ảnh canh nhãn, khung ô,
bố cục. Khẳng định chỉ canh "là số, không phải `—`"; con số do test backend giữ.

**Cách chạy.** Container `n318-anh`, mã `git archive` của `b1248ca2` cộng spec mới (md5 khớp bản trên repo), DB nháp
`ecommerce_n318_anh` ở trạng thái còn lại sau `N318` (không dựng lại). Lệnh chạy trong `/work/apps/admin-web`; mỗi lượt ca `#19` là:

`pnpm exec playwright test -c e2e/visual/<config> -g "#19 report/revenue" --retries=0 [tham số thêm]`

`--retries=0` chặt hơn mặc định khi `CI=true` (1 lần thử lại); không tệp cấu hình nào của repo bị sửa. Đọc chữ trong ô bằng một spec
tạm chỉ nằm trong container (đã xoá): `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts zz-n319-doc-o --retries=0`,
`N319_AGG=1` thì gọi `POST /api/v1/reports/aggregate` cho ngày `28/12` trước khi đọc.

**Đối chứng tắt cờ (`D-718` (4)) — đạt.** DB: 3 đơn `E2E-DH-*` chưa huỷ, tạo ngày `28/12` (giờ VN), tổng `45.000`.

| # | Cờ `Reporting__DonHangTheoMocGiao` | Bước | Kết quả | Exit |
|---|---|---|---|---|
| 1 | không đặt (bật) | ảnh ứng viên mới: `playwright.cand.config.ts`, `--update-snapshots=all` | 1 passed, md5 `756ec0cfe9530ac7e752a2d05a76b591` | 0 |
| 2 | không đặt (bật) | đọc ô | Tổng `60.000` · Bán lẻ `60.000` · Đơn hàng `0` · Chứng từ `3` | 0 |
| 3 | `false` | `aggregate` (`HTTP STATUS 200`) rồi đọc ô | Tổng `105.000` = `60.000` + `45.000` · Bán lẻ `60.000` · Đơn hàng `45.000` = 15.000 × 3 · Chứng từ `6` | 0 |
| 4 | `false` | ca `#19` so ảnh ứng viên chụp lúc cờ bật, `playwright.cand.config.ts` (`0.001`) | 1 passed | 0 |
| 5 | `false` | như trên, `playwright.nc0.config.ts` (ngưỡng `0`) | 1 passed | 0 |
| 6 | `false` | đọc ô lại sau 4 và 5 | không đổi so với dòng 3 | 0 |
| 7 | không đặt (bật lại) | `aggregate` (`HTTP STATUS 200`) rồi đọc ô | Tổng `60.000` · Đơn hàng `0` · Chứng từ `3` | 0 |

Bề rộng hàng giá trị là `243` px ở cả hai trạng thái cờ; bề rộng chữ ô *Đơn hàng* đổi `15` → `82` px mà ảnh vẫn khớp.

**Sinh lại và đo (`D-718` (5), `D-716` ①(4)(d)).** Giờ là UTC của container, từ `27/12 23:56` sang `28/12`.

| Giờ bắt đầu | Config · tham số thêm | Việc | Kết quả | Exit |
|---|---|---|---|---|
| 23:56:45 | `playwright.visual.config.ts` · `--update-snapshots=all` | sinh lại `19-report-revenue.png` | 1 passed, md5 `756ec0cf…` (trùng ảnh ứng viên mới) | 0 |
| 23:58:22 | `playwright.visual.config.ts` (`0.001`) | đạt lượt 1 | 1 passed, không ca skip | 0 |
| 00:00:25 | `playwright.visual.config.ts` (`0.001`) | đạt lượt 2, cách lượt 1 hơn một phút | 1 passed, không ca skip | 0 |
| 00:01:40 | `playwright.nc0-chuan.config.ts` (ảnh chuẩn, ngưỡng `0`) | có mask độ tươi | 1 passed | 0 |
| 00:02:10 | như trên | **bỏ** dòng mask `report-freshness` | **1 failed**, 19 618 pixel, đúng dải dòng độ tươi | 1 |
| 00:02:35 | như trên | khôi phục spec (md5 khớp) | 1 passed | 0 |
| 00:06:06 | `playwright.visual.config.ts` | `NC-N319-1`: ô `0` hiện `—`, đã `pnpm build` | **1 failed** ở khẳng định bốn ô | 1 |
| 00:10:39 | `playwright.visual.config.ts` | khôi phục mã, `pnpm build` lại | 1 passed | 0 |

`playwright.nc0-chuan.config.ts` là tệp tạm trong container (đã xoá): `playwright.visual.config.ts` cộng `maxDiffPixelRatio: 0`.

**So pixel** (`python -I artifacts/agents/n319-anh/so.py a.png b.png`, ảnh 1440×900):

- Ảnh chuẩn mới so ảnh ứng viên cũ (md5 `566b5cf0…`): 21 812 pixel khác, **cả** nằm trong bốn hàng giá trị (`y 331–358`), ngoài đó `0` —
  đúng điều kiện của `D-718` (5).
- Ảnh chuẩn mới so ảnh chuẩn cũ (md5 `f35adf4c…`), sau khi bù độ dời 34 px: vùng `y < 249` và thanh bên khác `0`; phần thân chỉ khác ở bốn
  hàng giá trị và 24 pixel ở hai mép vùng mask nhãn trục; thêm dòng độ tươi mới. Đều trong danh sách của `D-716` ①(4)(a) và `D-718` (1).
- `git diff --name-only` trên `__screenshots__/`: một tệp; thư mục vẫn 236 tệp.

Ghi nhận: đơn trong DB nháp có `CreationTime` `01:51`–`02:04` UTC `28/12`, muộn hơn đồng hồ lúc chạy lượt này (đồng hồ máy đã lùi giữa
hai phiên). Vẫn cùng ngày `28/12` giờ VN và không thấy ảnh hưởng tới phép đo. Log ở `artifacts/agents/n319-anh/logs/` (không commit).

## 5. Chưa phủ / nợ

| Nợ | Lý do | Chủ · hạn |
|---|---|---|
| Cả bộ so ảnh chưa chạy trọn với ảnh `#19` mới | `D-718` chỉ đòi ca `#19`; lượt cả bộ của `N318` bị cắt ngang (§4c) | run CI của hàng (bước 27) |
| Ảnh `#19` không canh giá trị bốn ô tổng | mask cả hàng giá trị (`D-718` (2)) | chấp nhận theo `D-718`; con số do test backend giữ |
| E2E toàn bộ | không chạy cục bộ làm cổng; đo ở run CI của hàng | run CI của hàng |
| `F1` (P3, chưa xác nhận là lỗi sản phẩm) | §4b, `REP-002-c-review` #2 | đo lại trên bản standalone hoặc Linux trước khi mở nợ Web Admin |
| Các mục *Chưa kiểm được* ở §4b | lượt 3 | `qa` · trước release |
| `TC-23` của SRS (đổi `TaxRateSchedule` không đổi báo cáo cũ, integration) chưa viết. Đừng nhầm với ca E2E cùng tên của `D-715`, đã xử lý ở `45fdf23f` | cách ly đã được chặn bằng tham chiếu assembly (`TC32_…`); ca integration cần seed biểu thuế | `qa` · khi có WP chiều thuế suất |
| `TC-31` thiếu ngữ cảnh tenant ⇒ từ chối | chưa có ca riêng; hiện dựa vào query filter và `[Authorize]` cấp class | `qa` · trước release |
| `TC-19`, `TC-26`, `TC-27` (đọc khi job ghi, 2 instance, Redis chết) | chưa có ca đúng tên; `TC80`/`TC81` chỉ phủ khoá và ghi song song trên PostgreSQL | `qa` · trước release |
| `TC-28`, `TC-29`, `TC-66`, `TC-67` (NFR hiệu năng, kích thước) | cần bộ dữ liệu lớn và đo riêng | `qa` · trước release |
| `TC-17`, `TC-18`, `TC-20` phần xuất phía server | thuộc `ACC-001` | `ACC-001` |
| `TC-37`, `TC-56`–`TC-62`, `TC-64`, `TC-65` (`RptGrossMarginSnapshot`), `TC-41` (settlement) | hoãn khỏi `WP-32` (`D-699`), chờ `REC-002` | WP dựng bảng |

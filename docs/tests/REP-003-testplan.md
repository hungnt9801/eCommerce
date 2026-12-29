# Testplan `REP-003` — 29/12/2026 (khung; mới phủ lát `2` của `W33-2`)

- SRS: `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md`
- Thiết kế lát: `docs/features/reporting/REP-003-arch.md` §9.1
- Nhánh: `feat/gd3-wp33-bao-cao-ton-kenh`
- **Chưa phủ đủ BR.** Tệp này chỉ ghi phần của lát `2` (schema + phép chiếu). Các lát `3`–`10` bổ sung dần.

## 1. Phủ BR

| BR | Test của lát 2 (tệp · tên) | Tầng | Trạng thái |
|---|---|---|---|
| BR-REP-003-001 | — | — | Chưa phủ (đường đọc: lát 9a/9b) |
| BR-REP-003-002 | `ReportRebuildWorkerRep003Tests` · `TC46_vi_*`; `RepVanHanhAppServiceTests` · `REP003_R6_*`, công tắc | Unit/App | Một phần (chưa có bộ ghi thật) |
| BR-REP-003-003 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `UNIQUE_dich_danh_*`, `Bon_UNIQUE_*` | Integration | Một phần (khoá; thay thế ô: lát 4a) |
| BR-REP-003-004 | — | — | Chưa phủ |
| BR-REP-003-005 | — (máy trạng thái as-built `WP-26`) | — | Chưa phủ riêng |
| BR-REP-003-006 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `Cot_so_cua_bon_bang_dung_do_chinh_xac` | Integration | Một phần |
| BR-REP-003-007 | — | — | Chưa phủ |
| BR-REP-003-008 | `RepVanHanhTests` · `Enum_RepMismatchKind_*`; `RepVanHanhAppServiceTests` · `REP003_R3_*` (chưa có bộ so thì ném) | Unit/App | Một phần (bộ so: lát 5) |
| BR-REP-003-009 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `TC39_ii_*`, `TC39_iii_*`, `CHECK_con_lai_*`, `Moi_cot_bool_*` | Integration | Một phần (DTO/UI/xuất: lát 9–10) |
| BR-REP-003-010 | `CHECK_con_lai_*` (`PhiSanThucTe_ChoDoiSoat`) | Integration | Một phần |
| BR-REP-003-011 | — | — | Chưa phủ |
| BR-REP-003-012 | `RepBatBienTests` · `TC20_du_MUOI_HAI_*`, `REP003_TC44_*` | Unit | Một phần (cách ly runtime: lát 9) |
| BR-REP-003-013 | `RepVanHanhAppServiceTests` · `REP003_TC20_khoang_sai_va_qua_dai`, `REP003_R5_*` | App | Một phần (chỉ đường rebuild) |
| BR-REP-003-014 | `ReportRebuildWorkerRep003Tests` · `R9_*` (gauge) | App | Một phần |

## 2. Số ca

| Bộ | Trước | Sau | Ghi chú |
|---|---|---|---|
| `test/eCommerce.Tests` | 6578 | 6626 | 0 fail |
| `test/eCommerce.IntegrationTests` (lọc `Schema` hoặc `Reporting`) | — | 478 | 477 xanh + 1 ca mới khai sai số đếm cột (34, đúng là 30), đã sửa rồi chạy lại nhóm `*SchemaTests` liên quan: 74/74 |

## 3. Negative control

Đột biến chạy trên **bản sao repo tạm** ngoài cây làm việc (commit tại chỗ): `negative-control.ps1` từ chối tệp chưa commit, mà code
và migration của lát này chưa commit. Đường dẫn tệp trong bảng tính từ gốc repo. `NC-2`–`NC-5` đột biến `schema.sql` vì fixture
integration dựng DB từ tệp đó; `Khoi_trong_schema_sql_trung_script_EF__chi_mo_rong` giữ `schema.sql` khớp migration.

| Ngày | Mã | Tệp:dòng | Đột biến | Ca đỏ | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-29 | NC-1 | `src/eCommerce.EntityFrameworkCore/Migrations/20261229120019_Wp33_BaoCao_TonKho_Kenh.cs:152` | CHECK `Projection` của `RepRunLogs` hẹp còn 0..3 | `TC46_v_*` | exit 1 (đỏ) → khôi phục → exit 0 (xanh) |
| 2026-12-29 | NC-2 | `test/eCommerce.IntegrationTests/Assets/schema.sql:5679` | `DEFAULT FALSE` cho `CostMissing` bảng kênh | `TC39_iii_*(RptChannelDailyPerformance)`, `Moi_cot_bool_*` | exit 1 → exit 0 |
| 2026-12-29 | NC-3 | `test/eCommerce.IntegrationTests/Assets/schema.sql:5764` | Đảo cột `IX_OrdOrders_TenantId_CreationTime` | `Index_dich_danh_*` | exit 1 → exit 0 |
| 2026-12-29 | NC-4 | `test/eCommerce.IntegrationTests/Assets/schema.sql:5780` | UNIQUE vòng quay bỏ `PeriodStart` | `UNIQUE_dich_danh_*` | exit 1 → exit 0 |
| 2026-12-29 | NC-5 | `test/eCommerce.IntegrationTests/Assets/schema.sql:5716` | Vô hiệu CHECK `TonCuoi_KhongAm` | `CHECK_con_lai_*` | exit 1 → exit 0 |
| 2026-12-29 | NC-6 | `modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:185` | Bỏ cổng công tắc/bộ ghi ở `ResumeRebuild` | `REP003_cong_tac_tat_hoac_chua_co_bo_ghi__resume_0013_*` (2 ca) | exit 1 → exit 0 |
| 2026-12-29 | NC-7 | `modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:103` | `VongQuay` không còn bị chặn rebuild tới hôm nay | `REP003_R5_*(VongQuay)` (2 ca) | exit 1 → exit 0 |
| 2026-12-29 | NC-8 | `modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:154` | Lượt `REP-003` đặt gauge từ mốc `REP-002` | `R9_rebuild_REP003_*` (3 ca) | exit 1 → exit 0 |
| 2026-12-29 | NC-9 | `modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:82` | Chỉ xử lý lượt đầu hàng đợi | `Cong_tac_tat__luot_REP003_dung_truoc_khong_chan_luot_BanHang` | exit 1 → exit 0 |

## 4. Cổng

```powershell
dotnet build eCommerce.slnx --no-incremental --disable-build-servers   # exit 0 · 0 error · 7 warning (không đổi)
dotnet test test/eCommerce.Tests --no-build                            # exit 0 · 6626 ca
dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~Schema|FullyQualifiedName~Reporting"
```

## 5. Chưa phủ / nợ

- Cả bộ integration: chưa chạy ở phiên này (ORCH chạy).
- `TC-46` (i) phần "ô bảng `REP-003` được thay thế", (ii), (iii), (viii) phần chốt kỳ (`R10`): lát `4a`, `5`.
- `TC-44` phần 403/200, reflection DTO, 4 quyền mới: lát `9a`/`9b`. Lưới an toàn SRS đòi phép quét thấy literal `"eCommerce.Reports.`,
  nhưng hằng quyền ghép từ `GroupName` nên literal đó không có trong nguồn; thay bằng ba bộ đếm (mã lỗi, tệp quyền, `[Authorize(`)
  và kiểm giá trị hằng bằng reflection.
- `TC-20` phần `TenantId` rỗng và kỳ tương lai ở API đọc: lát `9`.
- `rebuild` `HieuSuatKenh` với `ToDate` sau hôm nay hiện **được nhận** (giống `BanHang` as-built); SRS §12 ghi "cấm tổng hợp ngày chưa
  xảy ra". Chưa với tới được vì chưa có bộ ghi (`0013`); chốt ở lát `7a`.

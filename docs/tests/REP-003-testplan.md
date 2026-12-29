# Testplan `REP-003` — 29/12/2026 (khung; mới phủ lát `2`, `3` của `W33-2`)

- SRS: `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md`
- Thiết kế lát: `docs/features/reporting/REP-003-arch.md` §9.1
- Nhánh: `feat/gd3-wp33-bao-cao-ton-kenh`
- **Chưa phủ đủ BR.** Tệp này ghi phần của lát `2` (schema + phép chiếu) và lát `3` (cổng đọc sổ cái kho của Inventory, §6). Các lát `4a`–`10` bổ sung dần.

## 1. Phủ BR

| BR | Test (tệp · tên) | Tầng | Trạng thái |
|---|---|---|---|
| BR-REP-003-001 | — | — | Chưa phủ (đường đọc: lát 9a/9b) |
| BR-REP-003-002 | `ReportRebuildWorkerRep003Tests` · `TC46_vi_*`; `RepVanHanhAppServiceTests` · `REP003_R6_*`, công tắc | Unit/App | Một phần (chưa có bộ ghi thật) |
| BR-REP-003-003 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `UNIQUE_dich_danh_*`, `Bon_UNIQUE_*`; lát 3: `StockLedgerReportReaderTests` · `TC51_*`, `So_du_*`; `InventoryStockLedgerReportHostTests` · `TC52_iii_*` | Unit/Integration | Một phần (khoá, nguồn sổ cái; thay thế ô: lát 4a) |
| BR-REP-003-004 | — | — | Chưa phủ |
| BR-REP-003-005 | — (máy trạng thái as-built `WP-26`) | — | Chưa phủ riêng |
| BR-REP-003-006 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `Cot_so_cua_bon_bang_dung_do_chinh_xac` | Integration | Một phần |
| BR-REP-003-007 | — | — | Chưa phủ |
| BR-REP-003-008 | `RepVanHanhTests` · `Enum_RepMismatchKind_*`; `RepVanHanhAppServiceTests` · `REP003_R3_*` (chưa có bộ so thì ném); lát 3: `InventoryStockLedgerReportHostTests` · `TC52_iii_*` (cộng dồn = `InvItems`) | Unit/App/Integration | Một phần (bộ so: lát 5) |
| BR-REP-003-009 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `TC39_ii_*`, `TC39_iii_*`, `CHECK_con_lai_*`, `Moi_cot_bool_*` | Integration | Một phần (DTO/UI/xuất: lát 9–10) |
| BR-REP-003-010 | `CHECK_con_lai_*` (`PhiSanThucTe_ChoDoiSoat`) | Integration | Một phần |
| BR-REP-003-011 | — | — | Chưa phủ |
| BR-REP-003-012 | `RepBatBienTests` · `TC20_du_MUOI_HAI_*`, `REP003_TC44_*`; lát 3: `InventoryStockLedgerReportHostTests` · `Cach_ly_tenant__*` | Unit/Integration | Một phần (cách ly ở cổng sổ cái; API đọc: lát 9) |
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

## 6. Lát `3` — cổng đọc sổ cái kho (`REP-003-arch` §6.2, §9.1)

### 6.1 Test

| Yêu cầu | Tệp · tên | Tầng |
|---|---|---|
| `TC-51`, `D-721` ⑥ (i): dấu mọi loại bút toán trên bảy chiều; loại lạ thì ném (BR-REP-003-003) | `test/eCommerce.Tests/Inventory/StockLedgerReportReaderTests.cs` · `TC51_*` | Unit |
| Số dư: cộng theo (kho, SKU), mốc `<`, giữ cặp về 0, số âm không kẹp | cùng tệp · `So_du_*` | Unit |
| Phát sinh `[từ, đến)`, dấu của `*Delta`; giờ nghiệp vụ sớm nhất theo giờ ghi | cùng tệp · `Phat_sinh_*`, `Som_nhat__*` | Unit |
| Đầu vào sai (`Kind`, khoảng rỗng/ngược/quá 24 giờ) ném trước truy vấn; log thời gian | cùng tệp · `Dau_vao_sai_*`, `Moi_cau_doc_*`, `Qua_10_giay_*` | Unit |
| `TC-52` (iii), `D-721` ⑥ (iii): giữ, chốt, tạm giữ, hàng lỗi qua dịch vụ ghi kho; cộng dồn = `InvItems` | `test/eCommerce.IntegrationTests/Reporting/InventoryStockLedgerReportHostTests.cs` · `TC52_iii_*` | Integration |
| Cách ly tenant của cả ba câu đọc (BR-REP-003-012) | cùng tệp · `Cach_ly_tenant__*` | Integration |
| Resolve từ DI của Host; phát sinh và sớm nhất đi đúng index (`EXPLAIN`) | cùng tệp · `Resolve_*`, `EXPLAIN_*` | Integration |

`TC-52` (ii), (iv), (v), (vi) thuộc lát `4a`/`4b`.

### 6.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental --disable-build-servers` | exit 0 · 0 error · 7 warning (không đổi) |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0 · 6626 → 6637 ca |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~InventoryStockLedgerReportHostTests"` | exit 0 · 4 ca |

### 6.3 Negative control

Chạy trên bản sao repo tạm, cùng lý do ở §3. `NC-10`–`NC-16` chạy bằng `negative-control.ps1` (đỏ, khôi phục, xanh).
Tệp đột biến của `NC-10`–`NC-16`: `modules/Inventory/eCommerce.Inventory.Application/Reporting/StockLedgerReportReader.cs`.

| Ngày | Mã | Tệp:dòng | Đột biến | Ca đỏ | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-29 | NC-10 | `StockLedgerReportReader.cs:36` (`GetBalancesAsync`) | Tắt data filter `IMultiTenant` | `Cach_ly_tenant__*` (5 ≠ 1205) | exit 1 → exit 0 |
| 2026-12-29 | NC-11 | `StockLedgerReportReader.cs:63` (`GetMovementTotalsAsync`) | Tắt data filter `IMultiTenant` | `Cach_ly_tenant__*` (5 ≠ 505) | exit 1 → exit 0 |
| 2026-12-29 | NC-12 | `StockLedgerReportReader.cs:98` (`GetEarliestOccurredAsync`) | Tắt data filter `IMultiTenant` | `Cach_ly_tenant__*` (trả giờ của tenant khác) | exit 1 → exit 0 |
| 2026-12-29 | NC-13 | `StockLedgerReportReader.cs:62` | Cận trên `x.OccurredAtUtc.AddDays(0) < toUtc` | `EXPLAIN_*`: `Assert.Matches` `Index Cond` của `OccurredAtUtc` | exit 1 → exit 0 |
| 2026-12-29 | NC-14 | `StockLedgerReportReader.cs:91` | `x.CreationTime.AddDays(0) >= recordedFromUtc` | `EXPLAIN_*`: `Assert.Matches` `Index Cond` của `CreationTime` (ghi chú dưới bảng) | exit 1 → exit 0 |
| 2026-12-29 | NC-15 | `StockLedgerReportReader.cs:99` | `g.Min(...)` → `g.First().OccurredAtUtc` | `Som_nhat__*` | exit 1 → exit 0 |
| 2026-12-29 | NC-16 | `StockLedgerReportReader.cs:100` | Log `SoNhom` luôn bằng 1 ở câu sớm nhất | `Moi_cau_doc_*` | exit 1 → exit 0 |

- `NC-10`–`NC-12`: bản sao có thêm trường `IDataFilter` chưa dùng để đột biến gọi được `Disable<IMultiTenant>()`.
- `NC-14`: bản sao đảo `Assert.Matches` lên trước `Contains` tên index, để chứng minh riêng khẳng định `Matches`. Ở thứ tự thật, `Contains` có thể đỏ trước.

Đột biến do `be` chạy trên bản sao trước khi áp test (chỉ chiều đỏ; `qa` đọc lại log đỏ, không chạy lại):

| Đột biến | Ca đỏ |
|---|---|
| Đổi mốc số dư `<` thành `<=`, mốc phát sinh `< toUtc` thành `<=`, lọc sớm nhất theo `OccurredAtUtc`, trần 24 thành 25 giờ, ngưỡng log `>` thành `>=`, `SoNhom` = 0 | 6 ca unit |
| `DamagedOut` mất dấu `OnHand`; loại lạ không ném | 4 ca unit |
| Enum thêm loại có ở `ApplyMovement` mà thiếu ở `StockMovementEffect` | 2 ca unit |
| `ReservationRelease` mất dấu `Reserved`; `MinAsync` trần; lọc phát sinh `OccurredAtUtc.AddDays(0)`; đổi tên lớp cổng | `TC52_iii_*`, `EXPLAIN_*`, `Resolve_*` |

### 6.4 Chưa phủ

- Đường nối "câu đọc quá 10 giây thì log `Warning`": mới kiểm hàm `MucLog`; thay lời gọi `MucLog(durationMs)` bằng `Information` thì không ca nào đỏ (muốn đỏ phải chậm thật hơn 10 giây).
- Cả bộ integration: chưa chạy ở lượt `qa` này (ORCH chạy qua cổng).

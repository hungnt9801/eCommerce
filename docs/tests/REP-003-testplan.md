# Testplan `REP-003` — 31/12/2026 (khung; phủ `W33-2` tới hết lát `8`; đối chứng âm lát `8` đạt 57/57)

- SRS: `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md`
- Thiết kế lát: `docs/features/reporting/REP-003-arch.md` §9.1
- Nhánh: `feat/gd3-wp33-bao-cao-ton-kenh`
- **Chưa phủ đủ BR.** Tệp này ghi phần của lát `2` (schema + phép chiếu), `3` (cổng đọc sổ cái kho, §6), `4a` (tính tồn ngày,
  §7), `4b` (làn L1, §8), `5a` (lõi đối chiếu, §10), `5b` (đối chiếu đêm L3, §11), `5c` (hiệu năng, §14–§20), `6` (cổng đọc Sales,
  ChannelHub, thuế, §21), `7a`, `7b` (kênh, §22–§24) và `8` (vòng quay, §25). Lát `8b`–`11` ở §27–§35, lát `8c` ở §36.

## 1. Phủ BR

| BR | Test (tệp · tên) | Tầng | Trạng thái |
|---|---|---|---|
| BR-REP-003-001 | lát 4a: `TinhTonNgayTests` · `TC37_*`; `ReportingCongKyChotHostTests` · `TC27_*`; lát 9c: §31 (`TC01_TC03_*`); lát 11: §35 (tên kho đi qua `IWarehouseNameLookup`, không thêm kho dữ liệu nào cho Reporting) | Unit/Integration | Một phần (nguồn số của bảng ngày; đường đọc: lát 9a/9b) |
| BR-REP-003-002 | `ReportRebuildWorkerRep003Tests` · `TC46_vi_*`; `RepVanHanhAppServiceTests` · `REP003_R6_*`, công tắc; lát 4a: `ReportingCongKyChotHostTests` · `TC46_i_*`, `TC04_*`; lát 7a: `Rep003KenhTests` · `Ghi_ngay_da_chot__*`, `Ngay_da_chot__*`; lát 8: `Rep003VongQuayGhiSoTests` · `TC54_ii_*`; `K8` · `TC54_ii_iii_*`, `TC54_iv_*` (§25.1) | Unit/App/Integration | Một phần (bộ ghi ba phép chiếu; API đọc: lát 9) |
| BR-REP-003-003 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `UNIQUE_dich_danh_*`, `Bon_UNIQUE_*`; lát 3: `StockLedgerReportReaderTests` · `TC51_*`, `So_du_*`; `InventoryStockLedgerReportHostTests` · `TC52_iii_*`; lát 4a: `BoGhiTonKhoNgayTests` · `Chay_lai__*`, `Ba_ngay_lien__*`, `But_toan_lui_*`; `ReportingCongKyChotHostTests` · `TC04_TC05_TC09_*`, `TC52_ii_*`, `TC52_v_*`, `TC52_vi_*`; lát 7a: `Rep003KenhTests` · `O_ngay__*`, `Ngay_khong_con_nguon__*`; lát 8: `Rep003VongQuayGhiSoTests` · `TC54_i_*`; `K8` · `TC54_i_*`, `Lat8_*` | Unit/Integration | Một phần (ô tồn ngày, kênh, vòng quay) |
| BR-REP-003-004 | lát 4b: `ReportInventoryDailyWorkerTests` · `Mot_luot_thanh_cong__*` (dòng `Aggregate`, lý do, khoá idempotency), `Loi_truoc_khi_co_dong_luot__*` | Unit | Một phần (dòng lượt của L1) |
| BR-REP-003-005 | lát 4b: `LanL1MetricKhoaTests` · `D737_*` (vế dòng không còn `Queued` ⇒ `0015`); máy trạng thái as-built `WP-26` | Unit | Một phần |
| BR-REP-003-006 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `Cot_so_cua_bon_bang_dung_do_chinh_xac` | Integration | Một phần |
| BR-REP-003-007 | lát 7a: `Rep003KenhTests` · `TC38_TC17_*`; lát 8: `Rep003VongQuayTests` · `TC28_vii_*`, `D576_1_*`, `D566_*` | Unit | Một phần (ô kênh, vòng quay) |
| BR-REP-003-008 | `RepVanHanhTests` · `Enum_RepMismatchKind_*`; `RepVanHanhAppServiceTests` · `REP003_R3_*` (chưa có bộ so thì ném); lát 3: `InventoryStockLedgerReportHostTests` · `TC52_iii_*` (cộng dồn = `InvItems`); lát 4a: `BoGhiTonKhoNgayTests` · `Ngay_thuoc_ky_DaChot__*`, `Tap_ngay_co_ky_chot_o_giua__*`; `ReportingCongKyChotHostTests` · `TC53_*`; lát 5a: `RepVanHanhAppServiceTests.DoiChieuTonNgay.cs` · `BR008_*`, `TC08_*`, `TC46_*`, `D741_*`; `ReportingCongKyChotHostTests.DoiChieuTonNgay.cs` · `TC08_*`, `D728_*`, `TC53_*`, `TC46_viii_*`; lát 5b (§11): `DoiChieuDemTests`; `RepVanHanhAppServiceTests` · `D742_*`; `ReportingCongKyChotHostTests.DoiChieuDem.cs` · `L3_tren_Host_that__*`; lát 8: `Rep003VongQuayGhiSoTests` · `BR008_*`; `K8` · `TC54_v_*`, `D752_*`, `D753_i_*` | Unit/App/Integration | Một phần (bộ so và đối chiếu đêm ba phép chiếu) |
| BR-REP-003-009 | `PostgreSqlWp33TonKhoKenhSchemaTests` · `TC39_ii_*`, `TC39_iii_*`, `CHECK_con_lai_*`, `Moi_cot_bool_*`; lát 4a (thiếu giá vốn): `TinhTonNgayTests` · `TC13_*`; `BoGhiTonKhoNgayTests` · `TC13_*`; `ReportingCongKyChotHostTests` · `TC13_*`; lát 8: `Rep003VongQuayTests` · `TC13_*`, `D753_*`; `K8` · `D753_*`, `TC55_*` | Integration | Một phần (DTO/UI/xuất: lát 9–10) |
| BR-REP-003-010 | `CHECK_con_lai_*` (`PhiSanThucTe_ChoDoiSoat`); lát 7a: `Rep003KenhTests` · `O_ngay__*`, `Kenh_san_*` | Integration | Một phần |
| BR-REP-003-011 | lát 6: `Rep003AnhXaVaGhepHoanTests`; `Rep003CongLat6Tests` · `Dong_thu_hai_*`, `Hoan_*`, `Phieu_ung_vien__*`; `SalesOrderReturnHostTests` · `REP003_L6_*`; lát 7a: `Rep003KenhTests` · `Nhom_dem_*`, `TC16_tien_hoan_*`; `REP003_L7a_hai_nhom_hai_moc` | Unit/Integration | Một phần (cổng đọc huỷ/hoàn/tiền hoàn; ô kênh: lát 7b) |
| BR-REP-003-012 | `RepBatBienTests` · `TC20_du_MUOI_HAI_*`, `REP003_TC44_*`; lát 3: `InventoryStockLedgerReportHostTests` · `Cach_ly_tenant__*`; lát 4a: `ReportingCongKyChotHostTests` · `TC04_TC05_TC09_*`, `TC13_*` (ô và giá vốn của tenant khác); lát 6: `SalesOrderReturnHostTests` · `REP003_L6_hai_tenant__*`, `REP003_L6_danh_muc_kenh_va_thue_*`; lát 9c: `ReportingCongKyChotHostTests` · `TC56_ix_*` (§31); lát 11: `Rep003XuatTepHttpTests` · `D767_iii_*`, `D767_v_tep_ton_kho__ma*`, `D767_vii_*` (kho của tenant khác, §35) | Unit/Integration | Một phần (API đọc: lát 9) |
| BR-REP-003-013 | `RepVanHanhAppServiceTests` · `REP003_TC20_khoang_sai_va_qua_dai`, `REP003_R5_*`; lát 7a: `RepVanHanhAppServiceTests.KenhR5.cs`; lát 8: `Rep003VongQuayTests` · `TC25_BR013_*`, `BR013_*`; `K8` · `D753_i_*` (`CoveredDays`), `TC55_*`; lát 9c: `Rep003TuoiTonTests`, `Rep003TuoiTonAppServiceTests` · `TC56_*` (§31) | App | Một phần (chỉ đường rebuild) |
| BR-REP-003-014 | `ReportRebuildWorkerRep003Tests` · `R9_*` (gauge); lát 4b: `LanL1MetricKhoaTests`; `ReportInventoryDailyWorkerTests` · `TC06_*`, `Pha_2_*`, `Lap_tap_ngay_*`, `D740_*`, `Gauge__*`; `ReportingCongKyChotHostTests` · `L1_gauge_*`; log (§9): `LanL1MetricKhoaTests` · `Q26_*`, `Q27_*`; hai ca `Log_cua_nhip_*`; lát 8: `Rep003VongQuayLanTests`; `K8` · `TC54_iv_*` | Unit/Integration | Một phần (log: §9.4) |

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

## 7. Lát `4a` — tính tồn ngày (`REP-003-arch` §9.1, §10, `D-738`)

### 7.1 Test

| Yêu cầu | Tệp · tên | Tầng |
|---|---|---|
| Công thức một ngày, `TC-37`, số âm ⇒ `0006` | `TinhTonNgayTests` · `TC37_*`, `Cot_phan_ra_*`, `Cap_khong_phat_sinh_*`, `So_am_*` | Unit |
| Giá trị tồn (`TC-13` phần tồn), tập ngày của làn | cùng tệp · `TC13_*`, `Tap_ngay_*` | Unit |
| Quét số dư một lần cho ba ngày; bút toán lùi chen giữa; khoảng trống kỳ chốt; thứ tự khoá ô; `0011`; thay cả ô | `BoGhiTonKhoNgayTests` | Unit |
| Bốn ca `D-738`: ca 1–3; thêm nhánh khoá dòng bận (`Warning` kèm `runId`, hạn `ChoKhoaGhiGiay`) | `ReportRebuildWorkerRep003Tests` · `Cong_tac_tat__*` | Unit (worker thật, repo giả) |
| `D-738` ca 4 | `ReportingCongKyChotHostTests.TonKhoNgay.cs` · `D738_*` | Integration |
| `TC-04`, `05`, `09`, `13`, `27`, `46` (i), `52` (ii)(v)(vi), `53` phần `OpeningQty` | cùng tệp · `TC*` | Integration |
| Đúng một bộ ghi cho mỗi phép chiếu; `TC-16` thêm tệp bộ ghi, vẫn đòi lọc `BusinessDate ==` | `KhungLuotChayTests`, `RepBatBienTests`, `Host_that_co_dung_mot_bo_ghi_*` | Unit/Integration |

Phản biện bản nháp của `be` trước khi áp:

- Hai ca `Cong_tac_tat__*` và hai ca "một bộ ghi" đổi kỳ vọng đúng theo `D-738` và bộ ghi mới, khẳng định vẫn so chính xác. `TC-16` giữ điều kiện lọc.
- `TC46_i` của bản nháp xanh rỗng: không có dòng doanh thu nào trước khi rebuild tồn. Đã sửa: rebuild `BanHang` trước, thêm một đơn chưa tổng hợp, so id fact và ô gộp.
- Ca khoá dòng bận của bản nháp vẫn xanh khi bỏ `catch` (vòng ngoài nuốt lỗi). Đã thêm khẳng định mức log theo `runId`.
- Thêm `TC13_*` integration: adapter giá vốn thật, giá đã duyệt, chưa duyệt, giá `0`, giá của tenant khác.

### 7.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet test test/eCommerce.Tests` | exit 0 · 6637 → 6668 ca |
| `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ReportingCongKyChotHostTests\|FullyQualifiedName~InventoryStockLedgerReportHostTests\|FullyQualifiedName~PostgreSqlWp26VanHanhTests\|FullyQualifiedName~PostgreSqlWp33LuotChaySchemaTests"` | exit 0 · 156 ca |

Cả bộ integration không chạy (lát không có migration).

### 7.3 Negative control

Chạy trên bản sao repo tạm ngoài cây làm việc (code lát này chưa commit), mỗi đột biến: đỏ, chép lại tệp gốc, xanh. Code sản phẩm trong
cây làm việc không đổi (hash `git diff -- modules` trước và sau bằng nhau). ORCH chạy lại bằng `negative-control.ps1` sau commit.

| Ngày | Mã | Tệp:dòng | Đột biến | Ca đỏ | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-30 | NC-17 | `modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:133` | Công tắc tắt thì giữ `Queued` | 4 ca unit `Cong_tac_tat__*`, `D738_*` integration | exit 1 → exit 0 |
| 2026-12-30 | NC-18 | `modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiTonKhoNgay.cs:108` | Bỏ câu `GetEarliestOccurredAsync` | `But_toan_lui_*` (2 ca), `TC52_vi_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-19 | `BoGhiTonKhoNgay.cs:107` | Bỏ điều kiện "ngày vừa tính là D−1" | `Tap_ngay_co_ky_chot_o_giua__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-20 | `BoGhiTonKhoNgay.cs:92` | Không xoá ô cũ | `Chay_lai__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-21 | `BoGhiTonKhoNgay.cs:69` | Bỏ cổng kỳ chốt | `Ngay_thuoc_ky_DaChot__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-22 | `modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhTonNgay.cs:63` | Bỏ kiểm khả dụng âm | `So_am_*(Reservation)` | exit 1 → exit 0 |
| 2026-12-30 | NC-23 | `modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GiaTriTon.cs:13` | Bỏ kiểm loại tiền VND | `TC13_*` (3 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-24 | `BoGhiTonKhoNgay.cs:88` | Giá vốn luôn trống | `TC13_*` integration | exit 1 → exit 0 |

`TC46_i` được thử thêm ở phía test (thay rebuild tồn bằng rebuild `BanHang`): đỏ ở so id fact, khôi phục thì xanh.

### 7.4 Đo `NFR-002` (ca tạm, không commit)

Một ngày 100.000 bút toán × 50.000 SKU, mọi SKU có giá vốn đã duyệt, PostgreSQL 17 container, bản `Debug`, máy dev:

| Lượt | Thời gian | Ngưỡng |
|---|---|---|
| Ghi ô mới | 281,8 s | < 300 s |
| Thay ô đã có | 276,3 s | < 300 s |

Đạt nhưng chỉ còn dư khoảng 6 %. Hai câu đọc sổ cái tốn khoảng 0,5 s. Đo từng bước ở 10.000 SKU: `InsertManyAsync` 3,7–4,3 s, đoạn
`uow.CompleteAsync()` sau đó 10,6–13,4 s, các bước còn lại dưới 1,5 s; tổng tăng nhanh hơn tuyến tính theo số dòng (10.000: 22 s;
50.000: 282 s). Cả thời gian này lượt giữ khoá kỳ chốt 3201 (chế độ chia sẻ), nên chốt kỳ cùng lúc sẽ hết hạn chờ.

### 7.5 Chưa phủ

- `D-721` ⑥ (iv), `TC-58` (i) phần bút toán kho: đã phủ ở lát `4b` (§8). Dòng lệch ở kỳ chốt của `TC-53`: lát `5`.
- Đối chứng âm "đổi nguồn sang `InvItems`" (`TC-52`) và "lấy tồn đầu từ ô D−1" (`TC-53`): không làm được bằng một chuỗi thay, chưa chạy.
- `D-738`: hết hạn chờ khoá dòng bằng khoá PostgreSQL thật chưa có ca integration (chỉ unit với khoá giả).

## 8. Lát `4b` — làn L1 (`REP-003-arch` §5.2, §5.3, §9.1; `D-737`, `D-738`, `D-740`)

### 8.1 Test

| Yêu cầu | Tệp · tên | Tầng |
|---|---|---|
| `TC-60` (i)–(iv), khung 00:59 / 01:00 / 04:59 / 05:00, kiểm khung lần hai, số trong `Warning` gộp | `ReportInventoryDailyWorkerTests` · `D740_*`, `Khung_gio_*`, `Kiem_khung_lan_hai__*`, `Warning_gop_*` | Unit (worker thật, đồng hồ giả) |
| Mốc và tập ngày: `D-721` ⑥ (iv), `TC-58` (i) phần kho, lookback, tập rỗng, `MotPhan`, đã xong đêm nay, đọc lại mốc dưới khoá | cùng tệp · `D721_iv_*`, `TC58_i_*`, `Cua_so_doc_lai_*`, `Tap_rong__*`, `Luot_MotPhan__*`, `Xong_dem_nay_*`, `Host_khac_vua_xong_*`, `Tenant_khong_co_but_toan__*` | Unit |
| `TC-06`, `lock_timeout_total` hai chỗ, lỗi thường ba chỗ | cùng tệp · `TC06_*`, `Pha_2_het_han_khoa__*`, `Lap_tap_ngay_*`, `Redis_loi_*`, `Loi_truoc_khi_co_dong_luot__*`, `TC48_vi_*` | Unit |
| `TC-48` (v)(vi), khoá dòng lượt kẹt đang bận | cùng tệp · `TC48_v_*`, `TC48_vi_*`, `Khoa_dong_cua_luot_ket_*` | Unit |
| Công tắc tắt; `TC-22` (ii) phần L1 | cùng tệp · `Cong_tac_tat__*`, `Gauge__*` | Unit |
| `D-737` ⑥, `REP-003-AQ7`, khoá `report:rebuild` bận, pha 1 chèn dòng `Running`, log `Done/Total` | `LanL1MetricKhoaTests` | Unit |
| Làn trên Host + PostgreSQL thật: liệt kê tenant, lượt, ảnh, hai mốc, bút toán lùi đêm sau; `TC-48` (v) và trạng thái sau (vi) với chỉ mục "đang chạy" thật; câu đọc gauge | `ReportingCongKyChotHostTests.LanL1.cs` · `L1_*`, `TC48_v_vi_*` | Integration |
| Worker được đăng ký vào module | `BackgroundWorkerCoCheTests` · `MOI_worker_phai_DUOC_DANG_KY*` (có sẵn, quét nguồn) | Unit |

Phản biện bản nháp của `be` trước khi áp:

- Ca tên `TC48_vi_*` thực ra kiểm khoá dòng kẹt đang bận, không phải `TC-48` (vi). Đã đổi tên; ca pha 3 lỗi được thêm nhịp kế (đúng vế (vi)).
- `D738_*` vế `0` vẫn xanh nếu worker dừng trước khi tới khoá dòng. Đã thêm khẳng định trạng thái dòng.
- Ca Host gọi `DatGaugeAsync` mà không khẳng định gì (hàm tự nuốt lỗi). Đã đặt giá trị lính canh rồi đòi nó bị ghi đè.
- Không có ca nào đỏ nếu bỏ đọc lại mốc dưới khoá làn. Đã thêm `Host_khac_vua_xong_*`.
- Lỗi pha 2 không phải khoá chưa bị cấm cộng `lock_timeout_total`. Đã thêm khẳng định.
- Bỏ một ca `lock_timeout` pha 2 trùng giữa hai tệp; thêm `TC-48` (v)(vi) trên PostgreSQL.

### 8.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error · 7 warning |
| `dotnet test test/eCommerce.Tests` | exit 0 · 6668 → 6712 ca |
| `dotnet test test/eCommerce.IntegrationTests --filter` (bốn lớp như §7.2) | exit 0 · 156 → 160 ca |

Cả bộ integration không chạy (lát không có migration).

### 8.3 Negative control

`negative-control.ps1` trên mã đã commit (`b75b3bd2`), mỗi đột biến một `[FAIL]` thật (không phải lỗi biên dịch) rồi khôi phục xanh;
`git status -- modules src` sạch sau đợt chạy. Dòng bằng chứng ở bảng cuối tệp.

| Mã | Nhóm | Ca đỏ |
|---|---|---|
| NC-25, NC-26 | `D-738`: bỏ lời gọi; đếm cả nhánh không còn `Queued` | `D738__*` vế đầu; vế sau |
| NC-30, NC-31 | `D-737`: như trên ở pha 1 | `D737_*` vế đầu; vế sau |
| NC-32 | Khoá `report:rebuild` bận | `Khoa_report_rebuild_ban__*` |
| NC-27, NC-33, NC-34 | `lock_timeout_total`: lập tập ngày; pha 2; cộng nhầm `lock_skipped_total` | `Lap_tap_ngay_*`, `Pha_2_het_han_khoa__*` |
| NC-35, NC-36, NC-37, NC-38 | `D-740`: so giờ trong ngày; xét "đã xong" bằng `LastSuccessAtUtc`; bỏ kiểm khung trước tenant; dừng lượt lúc 05:00 | `D740_iv_*`, `D740_ii_*`, `D740_i_*` |
| NC-39, NC-40 | Bỏ lần kiểm khung thứ hai; `Warning` gộp đếm mọi tenant | `Kiem_khung_lan_hai__*`, `Warning_gop_*` |
| NC-28, NC-41 | Lỗi thường: bỏ ghi dòng `Failed`; bỏ đọc lại theo `runId` | `Loi_truoc_khi_co_dong_luot__*`, `TC48_vi_*` |
| NC-29 | `D-721`: bỏ ngày bút toán sớm nhất | `D721_iv_*` |
| NC-42 | Làn không dọn lượt kẹt (PostgreSQL thật) | `TC48_v_vi_*` (2 ca) |
| NC-43 | Bỏ đọc lại mốc dưới khoá làn (idempotency) | `Host_khac_vua_xong_*` |

NC-38 mô phỏng "thêm điều kiện dừng lúc 05:00" bằng `TakeWhile` trên vòng ngày của pha 2.

### 8.4 Ghi chú môi trường

Host của `LoyaltyHostFixture` mặc định không khởi chạy worker, nên ca integration gọi thẳng `ChayMotTenantAsync` bằng reflection;
khung giờ, công tắc và vòng tenant của `DoWorkAsync` chỉ kiểm ở unit.

### 8.5 Chưa phủ / nợ

- Chưa có ca **2 tiến trình + Redis thật** cho khoá `report:aggregate:*`; khoá bận và đua hai Host mới kiểm bằng khoá giả.
- Hết hạn khoá dòng và khoá kỳ chốt của `D-737`, `D-738`, pha 2, lập tập ngày: chỉ khoá giả, chưa có khoá PostgreSQL thật.
- Pha 3 ném lỗi trên Host thật (`TC-48` (vi) nguyên văn): chỉ unit; trên PostgreSQL mới gieo sẵn trạng thái nó để lại.
- `TC-48` (v)(vi) và `TC-58` (i) phần L2, đơn huỷ: lát `7b`.
- Ranh giới lượt xong **đúng** 05:00:00 chưa có ca.
- `CorrelationId`, `JobName` và `LockKey` trong log: đã phủ ở §9. SRS v0.16 chốt đúng một dòng `Information` đầu mỗi nhịp.
- `NFR-002` cho cả lượt làn L1 (nhiều ngày) chưa đo.

## 9. Log làn L1 và rebuild (SRS v0.17 §12, §13; TC-47 (ii); `REP-003-Q26`, `Q27`; commit `17cdfd20`)

### 9.1 Test

| Yêu cầu | Tệp · tên | Tầng |
|---|---|---|
| Q26: pha 2 hết hạn khoá, `Aggregate` ⇒ 0 `Error`, một `Warning` có `LockKey`, `RunId`, ngày (cả `Failed` và `PartiallySucceeded`) | `LanL1MetricKhoaTests` · `Q26_Aggregate_*` | Unit |
| Q26: cùng ca, `Rebuild` ⇒ một `Error` có `LockKey`, `LastErrorCode` | cùng tệp · `Q26_Rebuild_*` | Unit |
| Lỗi thường ở pha 2 vẫn `Error` cho cả hai loại lượt | cùng tệp · `Pha_2_loi_thuong__*` | Unit |
| Q27: pha 3 hết hạn khoá ⇒ `null`, dòng `Running`, một `Error` có `LockKey`, `RunId` | cùng tệp · `Q27_*` | Unit |
| `LockKey` khi bỏ nhịp: pha 1 (nhánh `0015` để trống), `D-738`, khoá `report:rebuild` bận | cùng tệp · `D737_*`, `D738_*`, `Khoa_report_rebuild_ban__*` | Unit |
| `LockKey` khi bỏ nhịp: lập tập ngày, bước dọn của làn | `ReportInventoryDailyWorkerTests` · `Lap_tap_ngay_*`, `Khoa_dong_cua_luot_ket_*` | Unit |
| Scope `CorrelationId`, `JobName` của nhịp, mỗi nhịp một mã | `ReportInventoryDailyWorkerTests` và `ReportRebuildWorkerRep003Tests` · `Log_cua_nhip_*` | Unit (worker thật, bộ gom `GomLogPhamVi`) |

### 9.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet test test/eCommerce.Tests` | exit 0 · 6712 → 6720 ca |

Integration không chạy ở đợt này.

### 9.3 Negative control

Mã sản phẩm đã commit (`17cdfd20`). Cả 11 đột biến đỏ bằng `[FAIL]` (log đỏ không có lỗi biên dịch), khôi phục xanh. Dòng bằng chứng
ở bảng cuối tệp.

| Mã | Đột biến | Ca đỏ |
|---|---|---|
| NC-47, NC-48 | Q26: rebuild hạ xuống `Warning`; `Aggregate` giữ `Error` | `Q26_Rebuild_*`; `Q26_Aggregate_*` |
| NC-49 | Hạ cả lỗi thường của lượt `Aggregate` | `Pha_2_loi_thuong__*` (`Aggregate`) |
| NC-50 | Bỏ `LockKey` ở pha 3 | `Q27_*` |
| NC-51, NC-52 | Bỏ scope của worker rebuild; của làn L1 | `Log_cua_nhip_*` |
| NC-53 – NC-57 | Bỏ `LockKey`: pha 1, lập tập ngày, khoá `report:rebuild`, `D-738`, bước dọn của làn | `D737_*`, `Lap_tap_ngay_*`, `Khoa_report_rebuild_ban__*`, `D738_*`, `Khoa_dong_cua_luot_ket_*` |

### 9.4 Chưa phủ / nợ

- `TC-47` (ii) trên PostgreSQL thật (khoá ô quá 30 s, tên `report:pg:o` do `KhoaGiaoDich` gắn): chưa có; `LockKey` ở đây do khoá giả gắn.
- Không ca nào đòi không có `Information` thừa trong vòng lặp của nhịp (vế "cấm" của `BR-REP-003-014`).
- `ICorrelationIdProvider` được đổi theo mã của nhịp: chỉ kiểm ở làn L1.

## 10. Lát `5a` — lõi đối chiếu, bộ so tồn ngày (`REP-003-arch` §5.6, §9.1; `D-722`, `D-728`, `D-741`)

### 10.1 Test

`U` = `test/eCommerce.Tests/Reporting/RepVanHanhAppServiceTests.DoiChieuTonNgay.cs`;
`I` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.DoiChieuTonNgay.cs` (Host + PostgreSQL thật).

| Yêu cầu | Tệp · tên | Tầng |
|---|---|---|
| `TC-08` (ii)(iii)(iv)(vi)(vii), `TC-46` (ii)(iii), `R4` | `I` · `TC08_TC46_lech_mot_dong_*` | Integration |
| `TC-08` (iv)(v)(vi): lệch còn thì giữ mở, hôm nay không đóng, khớp hai lần | `U` · `TC08_iv_vi_*`, `TC08_v_*` | Unit |
| `TC-08` (viii)(ix), `D-728` ⑥ (i)(ii) phần `TonKhoNgay`; SKU 64 ký tự | `I` · `D728_i_ii_*` | Integration |
| `TC-08` (x)(xi), `D-728` ⑥ (iii)(iv) | `I` · `D728_iii_iv_*` | Integration |
| `TC-08` (xii), `REP-003-Q28`: 500 SKU lệch một cột ⇒ 200, 400, 500 dòng mở; `Warning` 500, 300, không; 0 dòng đóng; trần riêng theo ngày và loại | `U` · `TC08_xii_*`, `REP003_Q28_*`; `I` · `TC08_xii_*` (unique index dòng mở thật) | Unit/Integration |
| So số dòng, ba cột số lượng, giá trị (hai vế trống, một vế trống, giá `0`, đơn vị nhỏ nhất) | `U` · `BR008_*` | Unit |
| `TC-46` (viii), `R10`, `D-741` ⑥ (i)(ii); (iii) là ca có sẵn `REP003_R3_*` | `U` · `TC46_viii_*`, `D741_*`; `I` · `TC46_viii_D741_*` | Unit/Integration |
| `TC-53`, `D-722` ⑥: dòng lệch mở ở ngày cuối tháng đã chốt, chốt tháng kế được | `I` · `TC53_but_toan_lui_*` | Integration |
| Chốt kỳ 31 ngày: mỗi SKU một lời gọi giá vốn, lô 2.000, quét số dư một lần, kết quả lệch thứ tự thì ném | `U` · `NFR013_*`, `Gia_von_tra_ve_lech_thu_tu__*`, `BR008_TonKhoNgay_hai_ngay_khop__*` | Unit |
| Log "Chốt kỳ xong" sau commit, đủ trường, bốn phần đo đúng chỗ, không ghi khi `0014` | `U` · `NFR013_log_*`, `NFR013_chot_ky_bi_0014__*`; `I` · `NFR013_log_*` (UoW thật) | Unit/Integration |

Sửa ca có sẵn: bỏ `InlineData(TonKhoNgay)` ở `REP003_R3_doi_chieu_phep_chieu_chua_co_bo_so__*` vì phép chiếu này đã có bộ so từ lát
`5a` (`REP-003-arch` §9.1 "Hành vi tạm"); hai phép chiếu còn lại giữ nguyên. Hạ tầng test đổi theo constructor mới, log "đã đóng dòng
lệch" đọc từ `DoiChieuBaoCaoService`; không đổi khẳng định nào.

Phản biện bản nháp của `be` trước khi áp:

- Bảng giá trị tồn thiếu cặp (trống, `0`) và (`0`, trống): đột biến "đổi vế trống thành 0" sẽ xanh. Đã thêm (`NC-62`).
- Ca 31 ngày chỉ đếm lời gọi trên read-model trống, không kiểm giá đúng ngày. Đã đổi sang chốt kỳ với giá đổi theo ngày và một SKU xuất hiện giữa kỳ (`NC-69`).
- Ca 500 SKU chỉ kiểm `Warning` ở lượt đầu và chưa chạy lượt ba. Đã làm đủ ba lượt, thêm bản PostgreSQL.
- Ca log chỉ kiểm có trường. Đã thêm kiểm bốn phần đo đúng chỗ và bản UoW thật.
- Chưa có ca nào cho `D-741`, `TC-53`, so thứ tự kết quả giá vốn, lọc `R10` trên EF thật.

### 10.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error · 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0 · 6720 → 6761 ca |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~Reporting\|FullyQualifiedName~Wp26\|FullyQualifiedName~Wp32\|FullyQualifiedName~Wp33\|FullyQualifiedName~Wp08\|FullyQualifiedName~InventoryStockLedgerReport"` | exit 0 · 221 ca (gồm 7 ca mới và mọi ca đối chiếu của `WP-32`) |

Cả bộ integration không chạy (lát không có migration).

### 10.3 Negative control

`negative-control.ps1` từ chối tệp chưa commit và vai `qa` không được commit, nên 26 đột biến chạy trên **bản sao mã nguồn** trong
`%TEMP%` (như §3, §7.3): thay đúng một chuỗi, ca đỏ bằng `[FAIL]` (log đỏ không có lỗi biên dịch), chép lại byte gốc, xanh. Tệp sản
phẩm trong cây làm việc không đổi (`sha256sum` chín tệp trước và sau bằng nhau). ORCH có thể chạy lại bằng `negative-control.ps1` sau
commit. Tên tệp trong bảng nằm dưới `modules/Reporting/eCommerce.Reporting.Application/`.

| Ngày | Mã | Tệp:dòng | Đột biến | Ca đỏ | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-30 | NC-58 | `DoiChieuBaoCaoService.cs:250` | Bỏ trần 200 | `U` `TC08_xii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-59 | `DoiChieuBaoCaoService.cs:227` | Cắt danh sách lệch trước `ChonDongDong` | `U` `TC08_xii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-60 | `BoSo/BoSoTonKhoNgay.cs:124` | Bỏ so giá trị | `U` `BR008_D728_gia_tri_ton` (5 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-61 | `BoSo/BoSoTonKhoNgay.cs:143` | Coi hai vế trống là lệch | cùng ca (1) | exit 1 → exit 0 |
| 2026-12-30 | NC-62 | `BoSo/BoSoTonKhoNgay.cs:143` | Đổi vế trống thành `0` | cùng ca (2) | exit 1 → exit 0 |
| 2026-12-30 | NC-63 | `BoSo/BoSoTonKhoNgay.cs:122` | Bỏ so `ClosingReserved` | `U` `BR008_lech_mot_cot_so_luong__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-64 | `BoSo/BoSoTonKhoNgay.cs:128` | Bỏ qua dòng read-model mà sổ cái không có | `U` `BR008_thieu_mot_dong_thua_mot_dong__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-65 | `BoSo/BoSoTonKhoNgay.cs:58` | So cả ngày chưa hết | `U` `TC08_v_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-66 | `BoSo/BoSoTonKhoNgay.cs:124` | Không làm tròn vế read-model | `U` `BR008_D728_gia_tri_so_theo_don_vi_nho_nhat` | exit 1 → exit 0 |
| 2026-12-30 | NC-67 | `BoSo/BoSoTonKhoNgay.cs:64` | Quét lại số dư mỗi ngày | `U` `BR008_TonKhoNgay_hai_ngay_khop__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-68 | `BoSo/GiaVonTheoKhoang.cs:18` | Tra lại giá vốn mỗi ngày | `U` `NFR013_chot_ky_31_ngay__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-69 | `BoSo/GiaVonTheoKhoang.cs:48` | Lấy giá của ngày đầu khoảng | cùng ca (`0014`) | exit 1 → exit 0 |
| 2026-12-30 | NC-70 | `BoSo/GiaVonTheoKhoang.cs:30` | Bỏ kiểm thứ tự kết quả giá vốn | `U` `Gia_von_tra_ve_lech_thu_tu__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-71 | `ReportAdminAppService.cs:322` | `R10`: không lọc khi công tắc tắt | `U` `TC46_viii_dong_lech_mo_cua_REP003__*` (3 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-72 | `ReportAdminAppService.cs:324` | `R10`: lọc bỏ cả `TonKho` | `U` `TC46_viii_cong_tac_tat__*REP002*` | exit 1 → exit 0 |
| 2026-12-30 | NC-73 | `DoiChieuBaoCaoService.cs:200` | `R4`: danh sách mặc định bỏ `TonKhoNgay` | `U` `TC46_*` (2 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-74 | `ReportAdminAppService.cs:428` | `D-741`: bỏ điều kiện | `U` `D741_i_*` (3 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-75 | `ReportAdminAppService.cs:449` | `D-741`: chặn cả danh sách mặc định | `U` `D741_ii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-76 | `ReportAdminAppService.cs:428` | `D-741`: gọi `KiemHoTroRebuildRep003` thay điều kiện | `U` `REP003_R3_*` (2 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-77 | `ReportAdminAppService.cs:508` | Log trước commit | `U` `NFR013_log_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-78 | `BoSo/BoSoTonKhoNgay.cs:124` | Bỏ so giá trị (PostgreSQL) | `I` `D728_i_ii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-79 | `BoSo/BoSoTonKhoNgay.cs:124` | Bỏ so giá trị (PostgreSQL) | `I` `D728_iii_iv_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-80 | `BoSo/BoSoTonKhoNgay.cs:143` | Coi hai vế trống là lệch (PostgreSQL) | `I` `D728_i_ii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-81 | `ReportAdminAppService.cs:319` | Đếm cả dòng lệch của kỳ trước | `I` `TC53_*` (`0014`) | exit 1 → exit 0 |
| 2026-12-30 | NC-82 | `ReportAdminAppService.cs:324` | `R10` trên EF thật: không lọc phép chiếu | `I` `TC46_viii_D741_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-83 | `ReportAdminAppService.cs:508` | Log trước commit (UoW thật) | `I` `NFR013_log_*` | exit 1 → exit 0 |

### 10.4 Chưa phủ / nợ

- `TC-08` (i)(iii) phần `HasOpenMismatch` của phép chiếu `REP-003`: chưa có đường đọc (lát `9a`).
- `TC-08` (viii), `D-728` ⑥ (i) phần rebuild `VongQuay`: lát `8`.
- `TC-53` phần "chạy L1, L3" và vòng quay tháng kế: ca này rebuild và đối chiếu bằng tay; L3 ở lát `5b`, vòng quay ở lát `8`.
- Số đo `NFR-013` (chốt kỳ 31 ngày dữ liệu lớn): lát `5b`. Ca hiện có chỉ kiểm số lời gọi và số mục.
- Hai lượt đối chiếu hoặc chốt kỳ đua nhau với dòng lệch `TonKhoNgay` thật: chưa có ca riêng; khoá 3203 đo ở ca `WP-32`.

## 11. Lát `5b` — đối chiếu đêm L3 (`REP-003-arch` §5.6, §9.1; `D-740` (4), `D-742`)

### 11.1 Test

`L` = `test/eCommerce.Tests/Reporting/DoiChieuDemTests.cs` (worker thật, đồng hồ giả, lõi đối chiếu và bộ so thật);
`U` = `test/eCommerce.Tests/Reporting/RepVanHanhAppServiceTests.DoiChieuTonNgay.cs`;
`I` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.DoiChieuDem.cs` (Host + PostgreSQL thật).

| Yêu cầu | Tệp · tên | Tầng |
|---|---|---|
| L3 lỗi ⇒ tối đa 3 lượt một đêm, `Error` khi đủ 3, đêm sau chạy lại (`TC-58` (v)) | `L` · `TC58_v_L3_loi_*` | Unit |
| Lượt do người gọi không làm L3 bỏ đêm, không tính vào 3 lượt (`TC-58` (v)) | `L` · `TC58_v_luot_do_nguoi_goi_*`; `I` · `L3_tren_Host_that__*` | Unit/Integration |
| Ngày cuối kỳ chốt bị bút toán lùi chạm (`TC-53` phần L3); biên `ChotLucUtc − 15 phút` | `L` · `TC53_*`, `But_toan_chi_tinh_*`, `KyChotBiCham_*`; `I` · `L3_tren_Host_that__*` | Unit/Integration |
| Làn bắt đầu ngày D, xong 00:30 D+1, L1 đêm D+1 lỗi ⇒ trước 04:30 không so, từ 04:30 so | `L` · `Moc_lan_xong_00_30_*`, `Lan_chua_xong__*` | Unit |
| Công tắc tắt | `L` · `Cong_tac_tat__*` | Unit |
| Khung giờ: chỉ bắt đầu trước 05:00, kể cả khi chờ khoá qua hạn | `L` · `L3_chi_bat_dau_truoc_han_khung`, `Cho_khoa_lan_qua_05_00__*` | Unit |
| Kiểm lại dưới khoá; khoá làn bận; hết hạn khoá 3203 khi chưa so (bỏ nhịp) và khi đã so một phần (`PartiallySucceeded`, có tính) | `L` · `Host_khac_*`, `Khoa_lan_dang_ban__*`, `Het_han_khoa_*` (2) | Unit |
| Tập ngày: làn vừa ghi (không gồm rebuild, tới `CheckpointDate`, kết thúc trong 24 giờ), lookback, không quá hôm qua; cửa sổ đọc neo vào lượt đêm `Succeeded` | `L` · `Ngay_lan_vua_ghi*` (2), `Lookback_*`, `Tap_ngay_*`, `Cua_so_doc_lai_*` | Unit |
| Dòng lượt: một lần một đêm, lý do `Đối chiếu hằng đêm`, `RequestedBy` trống, `PartiallySucceeded` giữ ngày đã commit, hỏng lúc lập tập ngày vẫn có dòng `Failed` | `L` · `Lan_da_xong__*`, `Loi_o_ngay_thu_hai__*`, `Loi_luc_lap_tap_ngay__*`; `I` | Unit/Integration |
| Trần 62.000 mục mỗi lời gọi giá vốn | `L` · `Gia_von_chia_loi_goi_theo_tran_muc` | Unit |
| Đăng ký DI, truy vấn EF dịch được, nhịp thứ hai không thêm lượt | `I` · `L3_tren_Host_that__*`; `L` · `Phan_TonKhoNgay_dang_ky_*` | Integration/Unit |
| `D-742` ⑥ (i)–(iv), `Delta` trống | `U` · `D742_*` (5 ca) | Unit |
| `D-742` ở đường worker đêm: `RunId` của lượt, scope `CorrelationId`, `JobName`; đêm sau không báo lại lệch cũ | `L` · `Lech__dong_mang_runId__*` | Unit |

Phản biện bản nháp của `be` (27 ca) trước khi áp:

- Bộ gom log bỏ scope (`BeginScope` trả `null`) nên không kiểm được `CorrelationId`. Đổi sang `GomLogPhamVi`.
- Thiếu: lượt dừng giữa chừng do hết hạn khoá; lỗi lúc lập tập ngày; kiểm lại dưới khoá; chờ khoá qua 05:00; rebuild không được tính là "ngày làn vừa ghi"; `CheckpointDate` của lượt dở; biên 15 phút (bản nháp chỉ có ca ghi trước lúc chốt nhiều ngày).
- Cửa sổ đọc chỉ có hai trường hợp: lượt lỗi, lượt người gọi và lượt mới hơn lookback chưa được kiểm.
- Chưa có ca nào của `D-742` và chưa có ca trên PostgreSQL thật. Ca thăm dò Host của `be` chuyển thành ca integration, đi qua đường của worker và thêm lượt do người gọi.

### 11.2 `CorrelationId` trong log theo đường gọi

- **Worker đêm:** có. Ca `L` · `Lech__dong_mang_runId__*` (đối chứng âm `NC-107`).
- **HTTP (đối chiếu tay, chốt kỳ): không có.** Đo ngày 30/12/2026 bằng ca thăm dò ngoài repo trên Host thật (Kestrel, PostgreSQL), provider log đọc scope; request mang `X-Correlation-Id`:
  `POST /api/v1/reports/period-close` ⇒ `PROBE HTTP STATUS 409` (`0014`), `POST /api/v1/reports/reconciliation` ⇒ `PROBE HTTP STATUS 200`; header trả lại đúng mã, nhưng scope của các dòng `Error` chỉ có `SpanId`, `TraceId`, `ParentId`, `ConnectionId`, `RequestId`, `RequestPath`, `ActionId`, `ActionName`.
  Nguyên nhân: `app.UseCorrelationId()` chỉ đặt `ICorrelationIdProvider` và header; trong `src`, `modules`, `shared` chỉ có `PhamViNhip` mở scope `CorrelationId`. Lệch với SRS §13 (dòng "Lệch mới" đòi `CorrelationId`) và `XC-005` BR-XC-005-002. Chưa sửa (vai `qa` không sửa code sản phẩm).

### 11.3 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error · 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0 · 6761 → 6802 ca |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~Reporting\|FullyQualifiedName~Wp26\|FullyQualifiedName~Wp32\|FullyQualifiedName~Wp33\|FullyQualifiedName~Wp08\|FullyQualifiedName~InventoryStockLedgerReport"` | exit 0 · 222 ca (221 của lát `5a` và 1 ca mới) |

Cả bộ integration không chạy (lát không có migration).

### 11.4 Negative control

`negative-control.ps1` từ chối tệp chưa commit (ca test của lát này chưa commit) nên 27 đột biến chạy trên **bản sao mã nguồn** trong
`%TEMP%`: thay đúng một chuỗi, ca đỏ bằng `[FAIL]` (log đỏ không có lỗi biên dịch), chép lại byte gốc, chạy lại xanh. Đường dẫn tính
từ `modules/Reporting/`; `App` = `eCommerce.Reporting.Application`, `Dom` = `eCommerce.Reporting.Domain`.

| Ngày | Mã | Tệp:dòng | Đột biến | Ca đỏ | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-30 | NC-84 | `App/DoiChieuDem.cs:118` | Bỏ trần 3 lượt một đêm | `L` `TC58_v_L3_loi_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-85 | `App/DoiChieuDem.cs:143` | Lượt do người gọi cũng tính là lượt đêm | `L` `TC58_v_luot_do_nguoi_goi_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-86 | `App/DoiChieuDem.cs:123` | Làn đã xong xét bằng `LastSuccessAtUtc` | `L` `Moc_lan_xong_00_30_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-87 | `App/DoiChieuDem.cs:120` | Bỏ mốc 04:30, luôn đòi làn đã xong | `L` `Lan_chua_xong__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-88 | `App/DoiChieuDem.cs:103` | Bỏ kiểm hạn 05:00 sau khi có khoá | `L` `Cho_khoa_lan_qua_05_00__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-89 | `App/DoiChieuDem.cs:95` | Bỏ kiểm lại dưới khoá | `L` `Host_khac_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-90 | `App/DoiChieuDem.cs:182` | Đã so một phần vẫn coi là bỏ nhịp | `L` `Het_han_khoa_sau_mot_ngay__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-91 | `App/DoiChieuDem.cs:182` | Chưa so ngày nào vẫn ghi lượt | `L` `Het_han_khoa_doi_chieu_o_ngay_dau__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-92 | `App/DoiChieuDem.cs:233` | "Ngày làn vừa ghi" lấy cả rebuild | `L` `Ngay_lan_vua_ghi*` | exit 1 → exit 0 |
| 2026-12-30 | NC-93 | `Dom/BaoCao/TapNgayDoiChieu.cs:30` | Không bỏ ngày `DaChot` khỏi ngày làn vừa ghi | `L` `Ngay_lan_vua_ghi_trong_24_gio` | exit 1 → exit 0 |
| 2026-12-30 | NC-94 | `App/DoiChieuDem.cs:234` | Bỏ lượt kết thúc trong 24 giờ | `L` `Ngay_lan_vua_ghi__khong_gom_rebuild__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-95 | `App/DoiChieuDem.cs:243` | Cửa sổ đọc bỏ mốc lượt đêm trước | `L` `Cua_so_doc_lai_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-96 | `App/DoiChieuDem.cs:238` | Lượt lỗi cũng làm mốc cửa sổ | `L` `Cua_so_doc_lai_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-97 | `App/BoSo/IPhanDoiChieuDem.cs:31` | Bỏ biên 15 phút trước lúc chốt | `L` `But_toan_chi_tinh_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-98 | `App/BoSo/IPhanDoiChieuDem.cs:65` | Tính cả bút toán ghi trước lúc chốt | `L` `But_toan_chi_tinh_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-99 | `Dom/BaoCao/TapNgayDoiChieu.cs:63` | Không so ngày cuối kỳ chốt bị chạm | `L` `TC53_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-100 | `App/BoSo/GiaVonTheoKhoang.cs:25` | Bỏ trần 62.000 mục mỗi lời gọi | `L` `Gia_von_chia_loi_goi_theo_tran_muc` | exit 1 → exit 0 |
| 2026-12-30 | NC-101 | `App/DoiChieuDem.cs:269` | Lượt đêm mang lý do của lượt người gọi | `L` `Lan_da_xong__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-102 | `App/DoiChieuBaoCaoService.cs:292` | `D-742`: hạ `Error` xuống `Information` | `U` `D742_i_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-103 | `App/DoiChieuBaoCaoService.cs:279` | `D-742`: log từng dòng lệch | `U` `D742_i*` (4 ca) | exit 1 → exit 0 |
| 2026-12-30 | NC-104 | `App/DoiChieuBaoCaoService.cs:290` | `D-742`: log cả lệch đã có dòng mở | `U` `D742_ii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-105 | `App/DoiChieuBaoCaoService.cs:294` | `D-742`: tổng đếm cả dòng đã mở | `U` `D742_ii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-106 | `App/DoiChieuBaoCaoService.cs:294` | `D-742`: tổng sau khi cắt trần | `U` `D742_iii_*` | exit 1 → exit 0 |
| 2026-12-30 | NC-107 | `App/PhamViNhip.cs:19` | Scope nhịp đêm thiếu `CorrelationId` | `L` `Lech__dong_mang_runId__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-108 | `App/ReportInventoryDailyWorker.cs:129` | Worker không gọi L3 | `L` `Lan_da_xong__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-109 | `App/BoSo/IPhanDoiChieuDem.cs:27` | Không đăng ký `IPhanDoiChieuDem` (Host thật) | `I` `L3_tren_Host_that__*` | exit 1 → exit 0 |
| 2026-12-30 | NC-110 | `App/DoiChieuDem.cs:143` | Lượt người gọi làm L3 bỏ đêm (PostgreSQL) | `I` `L3_tren_Host_that__*` | exit 1 → exit 0 |

### 11.5 Chưa phủ / nợ

- Số đo `NFR-013` và đo lại `NFR-002` (`REP-003-arch` §9.1 hàng `5b`): đã đo, **không đạt**, xem §12.
- `CorrelationId` trong log đường HTTP (§11.2): lệch SRS §13, chờ quyết người sửa. Cột `RepRunLogs.CorrelationId` cũng không được chỗ nào trong `modules/Reporting` gán (có từ trước lát này).
- Hai Host với Redis thật cùng chạy L3: chưa có ca (hàng `5b` không đòi); phần kiểm lại dưới khoá đo bằng khoá giả.
- "Một phép chiếu hỏng không chặn phép chiếu kế" chỉ đo được khi có phép chiếu thứ hai (lát `7b`, `8`).

## 12. Đo `NFR-013` và đo lại `NFR-002` (30/12/2026, commit `02dd722e`, ca tạm không commit)

**Kết luận:** `NFR-013` **không đạt** (lớn nhất 72,3 s, ngưỡng 30 s). `NFR-002` **không đạt trên bộ dữ liệu `NFR-013`** (316,9 s và
315,0 s, ngưỡng dưới 300 s); trên tenant không có lịch sử thì đạt sát ngưỡng (289,0 s và 287,7 s). Chưa sửa code, chưa nới ngưỡng.

### 12.1 Lệnh và cấu hình

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
DO_SKU=50000 dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N329"
```

Kết quả ca: `Passed: 1, Total: 1`, 39 phút 37 giây. Tệp ca tạm `ZzTamDoN329Tests.cs` đã xoá sau khi đo. Ca chỉ ghi số đo, không
khẳng định ngưỡng, nên `Passed` không có nghĩa là đạt `NFR`.

| Mục | Giá trị |
|---|---|
| Máy | Xeon E3-1226 v3 3,30 GHz (4 nhân, 4 luồng), RAM 19,9 GB (trống 4,6 GB lúc bắt đầu), Windows 10, SDK 10.0.404 |
| Docker | Docker Desktop (WSL2), 4 CPU, 9,7 GB. Container dev `ecommerce-postgres`/`ecommerce-redis` vẫn chạy, không dùng tới |
| PostgreSQL | `postgres:17-alpine` 17.12 của Testcontainers, DB riêng; `shared_buffers` 128 MB, `work_mem` 4 MB, **`fsync`, `synchronous_commit`, `full_page_writes` đều `off`** |
| Bản build | `Release` (JIT có tối ưu), chạy trong `testhost` với **workstation GC**. Host thật chưa đo |

**Dữ liệu** (gieo bằng `generate_series`, rồi `VACUUM ANALYZE` và `CHECKPOINT`; DB 2.531 MB, `InvStockLedger` kèm index 1.886 MB):

- 5.000.000 bút toán, 50.000 SKU trong một kho (25 lô giá vốn mỗi lượt chốt). 3.214.400 trước kỳ, trải 180 ngày; 1.785.600 trong
  kỳ 01–31/10/2026, mỗi ngày 57.600. Sáu loại bút toán, câu số dư trả 300.000 nhóm.
- 1.550.000 dòng ảnh tồn của 31 ngày, số tính bằng SQL độc lập với code sản phẩm; 100.000 dòng giá vốn đã duyệt (đổi giá 16/10).
  Cả ba lượt chốt đều 0 dòng lệch.
- Không gieo dữ liệu bán hàng, nên phép so `BanHang`, `TonKho` gần như không tốn gì. Số dưới đây chỉ có tải của `TonKhoNgay`.

### 12.2 `NFR-013`: `ClosePeriodAsync` 31 ngày (mở lại kỳ giữa các lượt)

| Lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | Giao dịch ghi chờ khoá 3201 |
|---|---|---|---|---|---|---|---|
| 1 (cache lạnh) | **72.299** | 9.672 | 11.242 | 5.668 | 13.918 | 31.799 | 30.475 ms, `eCommerce:Lock:0001` |
| 2 | 53.953 | 4.600 | 7.671 | 6.195 | 9.066 | 26.421 | 30.068 ms, `eCommerce:Lock:0001` |
| 3 | 51.296 | 3.679 | 7.478 | 5.248 | 9.050 | 25.841 | 30.004 ms, `eCommerce:Lock:0001` |

- Lấy số lớn nhất: **72,3 s, bằng 2,4 lần ngưỡng**. Lượt nhanh nhất vẫn 51,3 s.
- Giao dịch ghi (`ICongKyChot.GiuDeGhiAsync`, xin ngay khi thấy khoá độc quyền trong `pg_locks`) **chạm hạn `ChoKhoaGhiGiay` 30 s ở
  cả ba lượt** và không ghi được.
- Cột "Ngoài bốn phần" = `DurationMs` trừ bốn số kia: gồm `TinhTonNgay`, phép so trong bộ nhớ, hai phép chiếu kia, lưu, băm,
  commit. Không tách được nếu không sửa code. GC dừng 7,1–8,0 s mỗi lượt, nằm rải trong cả năm cột. Đỉnh bộ nhớ tiến trình 841 MB.
- Thời gian câu lệnh Npgsql của một lượt, đã trừ câu chờ khoá của giao dịch ghi: khoảng 32 s (lượt 1), 19 s, 17 s. Phần còn lại là
  xử lý phía ứng dụng.

**`EXPLAIN (ANALYZE, BUFFERS)` câu đọc giá vốn một lô 2.000 SKU** (đúng SQL bắt từ lượt chốt):

```text
Bitmap Heap Scan on "PrcCostPrices"  (actual time=1.029..2.324 rows=4000 loops=1)  Buffers: shared read=115
  ->  Bitmap Index Scan on "IX_PrcCostPrices_TenantId_Sku_EffectiveFrom"  (rows=4000)
Planning Time: 2.968 ms   Execution Time: 2.527 ms
(lần 2: shared hit=115, Planning 1.353 ms, Execution 1.982 ms)
```

Trong lượt chốt, 75 lời gọi câu này mất trung bình 59 ms, lớn nhất 125 ms, cộng khoảng 1,4–1,6 s mỗi lượt. Vậy phần lớn `CostMs`
(5,2–6,2 s) nằm ở ứng dụng, không ở DB.

### 12.3 `NFR-002`: một ngày 100.000 bút toán × 50.000 SKU

Đường thật: `POST rebuild` (app service) rồi một lượt `ReportRebuildWorker`; mỗi lượt `Succeeded`, 50.000 dòng.

| Bộ dữ liệu | Lượt | Thời gian | GC dừng | Tổng câu lệnh Npgsql | Đạt |
|---|---|---|---|---|---|
| Tenant không có lịch sử (như §7.4) | ghi ô mới | 289,0 s | 38,4 s | 13,5 s | có, dư 11,0 s |
| Tenant không có lịch sử | thay ô | 287,7 s | 39,0 s | 13,2 s | có, dư 12,3 s |
| Bộ `NFR-013` (5 triệu bút toán trước đó) | ghi ô mới | **316,9 s** | 40,0 s | 23,5 s | **không, vượt 16,9 s** |
| Bộ `NFR-013` | thay ô | **315,0 s** | 35,4 s | 26,0 s | **không, vượt 15,0 s** |

- Đỉnh bộ nhớ tiến trình 1.257 MB.
- `Release` không nhanh hơn số `Debug` của §7.4 (281,8 s và 276,3 s).
- Trên bộ `NFR-013`, câu số dư đầu mất tới 10,7 s, qua ngưỡng `Warning` 10 s của cổng đọc sổ cái.

**Tách bước** (bộ `NFR-013`, thay ô; ca tạm gọi lần lượt đúng các dịch vụ mà `BoGhiTonKhoNgay` gọi, không qua worker và khoá ô):

| Bước | Thời gian | Trong đó GC |
|---|---|---|
| Số dư đầu | 4,88 s | 0,3 s |
| Phát sinh ngày | 0,58 s | 0,1 s |
| `TinhTonNgay` | 0,45 s | 0,1 s |
| Giá vốn (một lời gọi 50.000 SKU) | 2,60 s | 0,6 s |
| Tạo 50.000 entity | 0,35 s | 0 |
| `DeleteDirectAsync` | 0,04 s | 0 |
| `InsertManyAsync(autoSave: true)` | 15,35 s | 2,3 s |
| **`uow.CompleteAsync()`** | **269,34 s** | 30,3 s |
| Tổng | 293,6 s | |

Khoảng 92 % thời gian nằm trong `uow.CompleteAsync()`. Cả lượt rebuild chỉ có 13–26 s câu lệnh DB, nên đoạn này là xử lý phía ứng
dụng. Nguyên nhân (change tracker hay phần việc khác của UoW) **chưa kiểm chứng** (`REP-003-arch` §10 K9).

### 12.4 Giới hạn của số đo

- `fsync`/`synchronous_commit` tắt: phần ghi và commit nhanh hơn cấu hình production.
- Workstation GC, không phải Host thật; một máy 4 nhân; một tenant, không có tải song song ngoài giao dịch chờ khoá.
- Mỗi số của `NFR-002` là một lượt đo.
- Chưa đo lại với `VongQuay`, `HieuSuatKenh` (lát `8`) và chưa đo trước release (`REP-003-arch` §11).

## 13. Lát `5c` bước 1: đo tách phần (30/12/2026, commit `4b6ee498`, ca tạm không commit; `D-743` (4))

Chỉ đo. Không sửa `modules/`, `src/`, `shared/`, không gắn đồng hồ vào code sản phẩm.

### 13.1 Lệnh và cấu hình

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N330_a"
dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N330_b"
```

Máy, Docker, PostgreSQL, bản `Release`, workstation GC như §12.1. Ca tạm `ZzTamDoN330Tests.cs`, `ZzTamDoN330bTests.cs` đã xoá.
Đo từ ngoài: `DiagnosticListener` của EF (`SaveChanges`, `DetectChanges`, commit), `ActivitySource` của Npgsql (từng câu), đăng ký
`ILocalEventBus` (mốc sự kiện đầu, cuối), reflection để gọi đúng hàm nội bộ. Gói ABP `10.7.0`.

### 13.2 `NFR-002`: đường ghi `BoGhiTonKhoNgay`, ghi ô mới

Gọi `GhiNgayAsync` trong một UoW giao dịch, rồi `uow.SaveChangesAsync()`, rồi `uow.CompleteAsync()`. Tenant riêng mỗi cỡ, không có
lịch sử, `2n` bút toán trong ngày, hai dòng giá vốn mỗi SKU. Mỗi số là một lượt.

| Số dòng `n` | Tổng | `GhiNgayAsync` | trong đó `InsertManyAsync` | `SaveChanges` riêng | `CompleteAsync` | trước sự kiện đầu | phát sự kiện | sau sự kiện cuối | commit DB |
|---|---|---|---|---|---|---|---|---|---|
| 5.000 | 4,5 s | 1,9 s | 1,6 s | 0,11 s | **2,3 s** | 2,0 s | 0,13 s | 0,16 s | < 0,01 s |
| 10.000 | 13,5 s | 3,3 s | 2,6 s | 0,21 s | **9,9 s** | 9,4 s | 0,21 s | 0,30 s | < 0,01 s |
| 25.000 | 84,4 s | 8,5 s | 7,1 s | 0,53 s | **75,0 s** | 73,9 s | 0,55 s | 0,54 s | < 0,01 s |
| 50.000 | 373,8 s | 23,4 s | 19,4 s | 1,43 s | **348,0 s** | 345,1 s | 1,28 s | 1,66 s | 0,03 s |

Cỡ 5.000-25.000 của bảng trên và cột `ChangeTracker.Clear()` bên dưới lấy từ lần chạy thứ nhất (dừng tay sau cỡ 25.000 để sửa
ca tạm: cột xoá sự kiện xoá nhầm danh sách rỗng); cỡ 50.000 và hai cột `GetEventsRecords` lấy từ lần chạy thứ hai.

`CompleteAsync` tăng theo **bậc hai** (gấp đôi số dòng từ 25.000 lên 50.000 thì gấp 4,6 lần). Lượt 50.000 ở đây chậm hơn §12.3
(348 s so với 269 s), mỗi số chỉ một lượt nên không kết luận thêm.

**Tách nguyên nhân** (cùng đường ghi, chỉ đổi một thứ ngay trước `CompleteAsync`):

| `n` | Sản phẩm: `CompleteAsync` | `ChangeTracker.Clear()` trước đó | `UnitOfWork.GetEventsRecords` gọi riêng | `CompleteAsync` sau khi xoá danh sách sự kiện chờ |
|---|---|---|---|---|
| 5.000 | 2,3 s | 2,3 s | **1,8 s** | 0,11 s |
| 10.000 | 9,9 s | 8,6 s | **8,9 s** | 0,22 s |
| 25.000 | 75,0 s | 76,9 s | **70,8 s** | 0,59 s |

- **Giả thuyết change tracker bị bác.** Xoá tracker (75.000 mục ở cỡ 25.000) thì thời gian không đổi. Để nguyên tracker, chỉ xoá
  danh sách sự kiện chờ thì `CompleteAsync` còn dưới 1 s.
- **Nguyên nhân:** ABP giữ một sự kiện `EntityCreated` cho mỗi entity trong `LocalEventWithPredicates`; lúc `CompleteAsync`,
  `UnitOfWork.GetEventsRecords` khử trùng bằng `List.FindIndex` cho từng sự kiện (đọc IL: `FindIndex`, `Add`, `set_Item`), tức `O(n²)`.
  Phát sự kiện thật chỉ 1,3 s ở cỡ 50.000. Commit không đáng kể.
- Hệ quả cho cách sửa: chèn theo lô bằng `InsertManyAsync` kèm `ChangeTracker.Clear()` **không** giải quyết; đường chèn phải không
  phát sự kiện entity của ABP.

**Chèn không qua ABP** (giữ nguyên `BoGhiTonKhoNgay`, chỉ thay lời gọi `InsertManyAsync` bằng proxy của ca tạm; cùng UoW, cùng giao
dịch, `Id`, `TenantId`, `RunId` lấy từ đúng entity bộ ghi dựng). Tổng gồm cả `SaveChanges` và `CompleteAsync`:

| `n` | `COPY` nhị phân: tổng / riêng chèn | `INSERT ... unnest` lô 10.000 qua `ExecuteSqlRawAsync`: tổng / riêng chèn |
|---|---|---|
| 5.000, ô mới | 2,4 s (lượt đầu, có JIT) / 0,23 s | 0,75 s / 0,15 s |
| 10.000, ô mới | 1,6 s / 0,24 s | 1,2 s / 0,24 s |
| 25.000, ô mới | 3,0 s / 0,29 s | 2,8 s / 0,49 s |
| 50.000, ô mới | **6,6 s** / 0,67 s | **7,3 s** / 1,5 s |
| 50.000, thay ô | **6,6 s** / 1,2 s | **8,8 s** / 1,9 s |

- Ở mọi cỡ, mọi cách ghi ra cùng một băm nội dung ô (mọi cột trừ `Id`, giờ ghi, `RunId`); một `RunId`, `n` `Id` phân biệt.
- Lượt không commit (đã xoá và chèn xong rồi bỏ UoW) ⇒ ô cũ còn đủ `n` dòng, cùng băm: cả hai đường nằm trong giao dịch của UoW.
- Phần còn lại của 6,6 s có `DetectChanges` khoảng 2 s trên 100.000 entity `CostPrice` mà adapter giá vốn để lại trong tracker.

### 13.3 `NFR-013`: `ClosePeriodAsync` 31 ngày, bộ 5 triệu bút toán của §12.1

Gieo lại đúng cỡ §12.1 (5.000.000 bút toán, 50.000 SKU, 1.550.000 dòng ảnh, 100.000 dòng giá vốn; DB 2.338 MB). `SQL` gieo viết
lại nên thứ tự vật lý trên đĩa có thể khác lần §12.

**Ba lượt chốt thật** (cách đo §12.2, mỗi lượt 0 dòng lệch ở trạng thái `DaChot`, mở lại giữa các lượt):

| Lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | Giao dịch ghi chờ khoá 3201 |
|---|---|---|---|---|---|---|---|
| 1 (lạnh) | **61.730** | 17.081 | 8.684 | 6.130 | 5.021 | 24.814 | 30.045 ms, `eCommerce:Lock:0001` |
| 2 | 49.888 | 3.819 | 8.184 | 4.524 | 4.421 | 28.940 | 30.009 ms, `eCommerce:Lock:0001` |
| 3 | 42.834 | 5.702 | 7.391 | 4.490 | 4.130 | 21.121 | 30.012 ms, `eCommerce:Lock:0001` |

**Thời gian từng câu** (`ActivitySource` Npgsql: gồm cả thời gian ứng dụng đọc hết dòng):

| Câu | Số lần | Lượt 1 (lạnh) | Lượt 2 | Lượt 3 | `EXPLAIN ANALYZE` phía máy chủ |
|---|---|---|---|---|---|
| Số dư đầu (`InvStockLedger`) | 1 | 16,3 s | 3,5 s | 5,3 s | 5,3 s; quét tuần tự song song, sắp xếp tràn đĩa (`work_mem` 4 MB) |
| Phát sinh ngày | 31 | 6,1 s | 6,1 s | 5,4 s | 0,10 s mỗi ngày |
| Ảnh tồn (`RptInventoryDailySnapshots`) | 31 | 3,2 s | 2,5 s | 2,4 s | 0,014 s mỗi ngày |
| Giá vốn (`PrcCostPrices`) | 25 | 1,6 s | 1,4 s | 1,5 s | không đo lại (§12.2: 2 ms) |
| Mọi câu khác | | 1,0 s | 0,3 s | 0,6 s | |
| **Tổng, trừ chờ khoá** | | **28,2 s** | 13,8 s | 15,2 s | |

**Tách pha** (ca tạm đi đúng thứ tự `ClosePeriodAsync` → `DoiChieuMotNgayAsync` → `SoNgayAsync`, gọi đúng dịch vụ và hàm của sản phẩm;
`C` = như `B` nhưng đọc `CostPrice` không theo dõi bằng `DisableTracking()`):

| Pha | `B` lượt 1 | `B` lượt 2 | `C` lượt 1 | `C` lượt 2 | GC (`B` lượt 2) | Cấp phát |
|---|---|---|---|---|---|---|
| Số dư đầu: câu và cộng trong reader | 11,66 | 9,85 | 6,73 | 5,14 | 0,3 | 229 MB |
| Phát sinh 31 ngày: câu và DTO trong reader | 17,53 | 9,12 | 9,13 | 9,22 | 1,2 | 1.325 MB |
| `AnhXaSoCai` (số dư và phát sinh) | 0,39 | 0,39 | 0,86 | 1,15 | 0,3 | 237 MB |
| **`TinhTonNgay.Tinh` 31 ngày** | **23,34** | **15,50** | **11,69** | **11,26** | 3,2 | 2.671 MB |
| `CuoiNgay.ToList` | 0,16 | 0,04 | 0,04 | 0,04 | 0 | 12 MB |
| Giá vốn `NapAsync` (gồm câu `DB`) | 6,70 | 6,90 | 4,83 | 5,78 | 1,9 | 1.074 MB (`C`: 897) |
| Ảnh tồn: câu và materialize | 9,64 | 5,43 | 5,42 | 6,00 | 1,2 | 1.217 MB |
| `So()` so trong bộ nhớ | 2,51 | 1,54 | 2,03 | 1,84 | 0,3 | 364 MB |
| Đọc dòng lệch mở | 0,30 | 0,08 | 0,07 | 0,08 | 0 | |
| Bộ so `BanHang` | 0,73 | 0,47 | 0,19 | 0,23 | 0 | |
| Bộ so `TonKho` | 0,00 | 0,00 | 0,00 | 0,00 | 0 | |
| `LuuDoiChieuAsync` | 0,80 | 0,75 | 0,00 | 0,00 | 0,1 | 358 MB |
| Đếm dòng lệch, băm kỳ | 0,03 | 0,01 | 0,01 | 0,01 | 0 | |
| `uow.CompleteAsync` (lưu, sự kiện, commit) | 0,91 | 0,84 | 0,00 | 0,00 | 0,1 | 357 MB |
| **Tổng** (giây) | **74,7** | **50,9** | **41,0** | **40,8** | 8,7 | |
| Entity trong tracker lúc lưu | 100.000 | 100.000 | 0 | 0 | | |

- Phần "chưa rõ" của §12.2 chủ yếu là `TinhTonNgay` (11-23 s; §12 suy ra khoảng 14 s), rồi `So()` 1,5-2,5 s, hai lần lưu 1,6 s
  do 100.000 entity `CostPrice` nằm trong tracker, `AnhXaSoCai` 0,4-1,1 s. Hai bộ so cũ, băm, commit không đáng kể (bộ này không
  có dữ liệu bán hàng).
- Cùng một việc, `TinhTonNgay` dao động 11-23 s giữa các lượt: số đo nhiễu lớn (GC và tải nền của máy).

**Thử trong bộ nhớ** (ca tạm, 31 ngày, cùng đầu vào): bản `TinhTonNgay` một vòng qua phát sinh, không tạo danh sách cho từng khoá
⇒ **12,0 s → 2,5 s** (GC 2,9 → 0,8 s; 2.671 → 742 MB), kết quả trùng từng dòng ở cả 31 ngày. Đọc ảnh tồn 31 ngày bằng Npgsql thô:
3,0 s (so với 5,4-6,0 s qua EF).

**`< 30 s` theo số đo này:** **chưa thấy đường đạt chắc chắn** trong giới hạn của `D-743` (6). Đoạn sau là **suy ra, chưa đo**:

| Việc | Tiết kiệm | Cơ sở |
|---|---|---|
| `TinhTonNgay` một vòng | 9,5 s (lượt chậm có thể tới 15-20 s) | đo trong ca tạm, chưa đo trong chốt kỳ thật |
| Giá vốn không theo dõi | khoảng 3 s | đo (`B` so `C`), lẫn nhiễu |
| Đọc ảnh tồn không qua EF (cổng mới ở `Reporting`) | khoảng 2,4 s | sàn Npgsql thô |
| Tối ưu `So()`, `AnhXaSoCai` | khoảng 1 s | chưa thử |

Cộng khoảng 16 s (nhiều nhất chừng 25 s). Lượt ấm (43-50 s) còn khoảng 27-34 s, sát ngưỡng. **Lượt lạnh, là lượt lấy số lớn nhất**
(61,7 s lần này, 72,3 s ở §12), còn khoảng **37-55 s**. Riêng câu lệnh ở lượt lạnh đã 28 s (§12: khoảng 32 s), phần lớn là câu số dư
và 1,8 triệu dòng phát sinh phải materialize. Hướng chưa đo, cần `arch`: `work_mem` cho riêng câu số dư; đọc trước ngày kế song song
với phần tính (kết nối riêng).

### 13.4 `NFR-002` ước sau khi sửa, trên bộ 5 triệu bút toán

Một ngày 100.000 bút toán × 50.000 SKU (05/11/2026), `GhiNgayAsync` rồi lưu và commit, chèn qua proxy như §13.2, mỗi số một lượt:

| Cách chèn | Ô mới | Thay ô |
|---|---|---|
| `COPY` | 21,3 s | 20,9 s |
| `unnest` | 20,6 s | 12,1 s |

Trong đó chèn chỉ 1,0-1,8 s; phần lớn là câu số dư đầu. Đây **không** phải đường `POST rebuild` + worker của §12.3: `5c` phải đo lại
đúng đường đó sau khi sửa.

### 13.5 Giới hạn

- Như §12.4 (`fsync` tắt, workstation GC, một máy 4 nhân, một tenant).
- Máy có tải nền (trình duyệt, RustDesk; `LoadPercentage` đo được 42-62 % lúc không chạy ca). Không tắt tiến trình của người dùng.
  Các lượt dao động mạnh; mỗi ô là một lượt.
- Lượt `§13.2` nghe **mọi** sự kiện `DiagnosticListener` của EF nên EF phải dựng dữ liệu sự kiện cho từng entity, số tuyệt đối có thể
  cao hơn thật (50.000 dòng: 374 s so với 294 s ở §12.3). `§13.3`, `§13.4` chỉ bật sáu sự kiện cần, và ba lượt chốt thật không nghe EF.
  Kết luận `O(n²)` không phụ thuộc điểm này (đo riêng `GetEventsRecords`).
- Bộ 5 triệu không có dữ liệu bán hàng: phép so `BanHang`, `TonKho` gần như không tốn gì.

## 14. Lát `5c` bước 2a và bậc A: cổng chèn lô, cổng đọc ảnh tồn (`REP-003-arch` §5.3, §5.6, §9.1; `D-744`)

Đo ngày 30/12/2026 trên cây làm việc chưa commit, nền `e46da259`. Lượt này **không** đo hiệu năng; `NFR-002`, `NFR-013` còn ở §13.

### 14.1 Test

`U` = `test/eCommerce.Tests/Reporting`; `I` = `test/eCommerce.IntegrationTests/Reporting` (PostgreSQL thật).
`Cong` = `ReportingCongKyChotHostTests.CongAnhTon.cs`.

| Ca §9.1 / việc | Test | Tầng, tệp |
|---|---|---|
| (i) | `Lat5c_i_ghi_mot_ngay__tracker_0_anh_ton__0_su_kien_entity` | `I/Cong` |
| (ii) | `Lat5c_ii_lo_thu_hai_hong_khi_thay_o__o_cu_con_nguyen` | `I/Cong` |
| (iii) | `Lat5c_iii_tenant_va_host__moi_ben_chi_doc_dong_cua_minh_ke_ca_khi_tat_bo_loc` | `I/Cong` |
| (iv) | `Lat5c_iv_hai_SKU_lech_bu_nhau_trong_mot_kho__chot_ky_0014` | `I/Cong` |
| (v), A3 | `Lat5c_v_ghi_qua_cong_roi_doc_lai_bang_EF_va_cong_doc__moi_cot_bang__CacCot_bang_model` | `I/Cong` |
| (vi) | `Lat5c_vi_ngoai_giao_dich_va_dong_tenant_khac__nem__0_dong` | `I/Cong` |
| (vii), A1 | `Lat5c_vii_trung_tung_dong_dung_thu_tu_va_cung_loi_0006` | `U/TinhTonNgaySoBanCuTests.cs` |
| A2 | `Lat5c_A2_doc_gia_von_ca_hai_method__tracker_giu_0_CostPrice` | `I/Cong` |
| A4, ghép dòng của `So()` | 6 phương thức `A4_*` (11 ca): hai đường ghép, cùng SKU ở hai kho, thừa dòng, thiếu dòng, thứ tự dòng thừa, giá trị lưu lẻ | `U/BoSoTonKhoNgayGhepDongTests.cs` |
| A4, `AnhXaSoCai` | `A4_moi_truong_va_moi_dong_cua_so_du_va_phat_sinh_vao_dung_cot` | `U/AnhXaSoCaiTests.cs` |
| Đăng ký DI hai cổng | `TC85_Host_that_resolve_duoc_cong` thêm `ICongGhiAnhTon`, `ICongDocAnhTon` | `I/ReportingCongKyChotHostTests.cs` |

Sửa theo constructor mới, không đổi khẳng định: `BoGhiTonKhoNgayTests.cs`, `RepVanHanhAppServiceTests.cs`,
`DoiChieuDemTests.cs`, `HaTang/HaTangBaoCao.cs` (thêm `CongGhiAnhGia`, `CongDocAnhGia`).

### 14.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0; 0 error; 7 warning (bằng nền) |
| `dotnet test test/eCommerce.Tests` | 6815/6815 (trước: 6802) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Reporting` | 190/190 (thêm 9 ca: 7 ca `Lat5c_*`, 2 hàng `TC85`) |
| Integration, lọc `Pricing`, `GiaVon`, `CostPrice` | 10/10 |
| `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~K06` | 36/36 |

### 14.3 Negative control

Chạy trên bản chép mã trong thư mục tạm. Mỗi đột biến: đỏ bằng `[FAIL]` với 0 `error CS`, khôi phục byte gốc, chạy lại xanh.
Sau đợt, mọi tệp `.cs` trong `modules/` của bản chép trùng hash với cây chính. Lọc theo ca: integration 1 ca, unit 1 lớp hoặc 1 ca.

| Ma | Ca | Tệp:dòng | Đột biến | Đỏ vì |
|---|---|---|---|---|
| 5c-01 | (i) | `BoGhiTonKhoNgay.cs:96` | chèn lại bằng `InsertManyAsync` | tracker 2, sự kiện 2 |
| 5c-02 | (i) | `CongGhiAnhTon.cs:52` | `InsertManyAsync` kèm `ChangeTracker.Clear()` | tracker 0, sự kiện vẫn 2 |
| 5c-03 | (ii) | `ChenLo.cs:67` | mỗi lô chèn trong UoW riêng không giao dịch | còn 10001 dòng |
| 5c-04 | (iii) | `CongDocAnhTon.cs:28` | bỏ điều kiện tenant của câu tenant | đọc ra 2 dòng |
| 5c-05 | (iii) | `CongDocAnhTon.cs:22` | bỏ `"TenantId" IS NULL` của câu host | đọc ra 2 dòng |
| 5c-06 | (iv) | `BoSoTonKhoNgay.cs:91` | khớp tổng theo kho thì bỏ so từng SKU | chốt kỳ không ném |
| 5c-07 | (v) | `CongGhiAnhTon.cs:29` | bỏ cột `InventoryValueAmount` khỏi câu chèn | CHECK `GiaTri_CoCo` của DB |
| 5c-07b | (v) | `CongGhiAnhTon.cs:37` | `CacCot` thiếu một cột | so danh sách cột |
| 5c-07c | (v) | `CongGhiAnhTon.cs:21` | `SaleQty` lấy giá trị `ReturnQty` | so từng cột |
| 5c-08 | (vi) | `ChenLo.cs:53` | bỏ phép kiểm tenant | không ném |
| 5c-09 | (vii) | `TinhTonNgay.cs:124` | không cộng `Adjustment` | khác bản cũ |
| 5c-10 | (vii) | `TinhTonNgay.cs:57` | xếp SKU không phân biệt hoa thường | khác thứ tự bản cũ |
| 5c-11 | (vii) | `TinhTonNgay.cs:84` | bỏ kiểm khả dụng âm | khác lỗi `0006` |
| 5c-12 | A2 | `CostPriceLookupAdapter.cs:22` | nhận `IRepository` thay repository chỉ đọc | tracker giữ 1 `CostPrice` |
| 5c-13 | A3 | `CongDocAnhTon.cs:99` | không đóng kết nối tự mở | kết nối còn `Open` |
| 5c-14 | A4 | `BoSoTonKhoNgay.cs:164` | ghép theo vị trí không xét SKU | 2 ca `A4_*` |
| 5c-15 | A4 | `BoSoTonKhoNgay.cs:164` | ghép theo vị trí không xét kho | ca hai kho |
| 5c-16 | A4 | `BoSoTonKhoNgay.cs:101` | bỏ qua dòng thừa khi phần đầu trùng khoá | ca thừa dòng |
| 5c-17 | A4 | `BoSoTonKhoNgay.cs:183` | cắt phần lẻ thay vì làm tròn | 3 ca `A4_*` |
| 5c-18 | A4 | `BoSoTonKhoNgay.cs:128` | dòng thừa không xếp theo SKU | ca thứ tự |
| 5c-19 | A4 | `AnhXaSoCai.cs:16` | đổi chỗ `Reserved` và `Holding` | ca ánh xạ |
| 5c-20 | A4 | `AnhXaSoCai.cs:30` | `Quantity` lấy `OnHandDelta` | ca ánh xạ |
| 5c-21 | A4 | `AnhXaSoCai.cs:28` | luôn đọc dòng phát sinh đầu | ca ánh xạ |

Hai đột biến không chạy vì đọc mã thấy không quan sát được:

- `ChenLo` có hai phép kiểm giao dịch cùng ném `InvalidOperationException`; bỏ một phép thì phép kia vẫn ném.
- Đổi chỗ `Holding` và `Damaged` trong `AnhXaSoCai` không đổi cột nào của ảnh tồn, vì chỉ tổng của hai chiều đi vào `ClosingAvailable`.

### 14.4 Chưa phủ / nợ

- Ca (viii), (ix) thuộc bậc `B1`, `B2`, chưa làm.
- `NFR-013`, `NFR-002` chưa đo lại sau bậc A.
- Bảng §14.3 đo trên bản chép; `tools/agents/negative-control.ps1` chỉ chạy được sau khi mã sản phẩm đã commit.

## 15. Đo lại `NFR-013`, `NFR-002` sau bậc A và cổng chèn lô (30/12/2026, commit `ffa6c2a3`, ca tạm không commit)

**Kết luận:** `NFR-013` **không đạt** (lớn nhất **36,2 s**, ngưỡng 30 s; hai lượt sau đạt). `NFR-002` **đạt** ở cả hai bộ dữ liệu,
cả ghi ô mới lẫn thay ô (lớn nhất **23,7 s**, ngưỡng dưới 300 s).

### 15.1 Lệnh và cấu hình

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N330_c"
```

Exit 0, `Passed: 1, Total: 1`, 9 phút 18 giây. Ca chỉ ghi số đo, không khẳng định ngưỡng. Ca tạm `ZzTamDoN330cTests.cs` đã xoá
và build lại `Release` (0 error).

Cách đo như §12 và `REP-003-arch` §11: máy của §12.1; `postgres:17-alpine` 17.12, `shared_buffers` 128 MB, `work_mem` 4 MB,
`fsync`, `synchronous_commit`, `full_page_writes` đều `off`; `Release`, workstation GC. Dữ liệu gieo như §13.3 (5.000.000 bút toán,
1.550.000 dòng ảnh, 100.000 dòng giá vốn; DB 2.342 MB). Lúc bắt đầu CPU 14 %, RAM trống 3,3 GB.

### 15.2 `NFR-013`: `ClosePeriodAsync` 31 ngày (mở lại kỳ giữa các lượt)

Cả ba lượt `DaChot` (0 dòng lệch).

| Lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | Câu số dư đầu (Npgsql) | Giao dịch ghi chờ khoá 3201 |
|---|---|---|---|---|---|---|---|---|
| 1 (lạnh) | **36.158** | 3.974 | 7.254 | 3.988 | 2.316 | 18.626 | 3.322 ms | 30.275 ms, `eCommerce:Lock:0001` |
| 2 | 22.429 | 3.931 | 7.015 | 3.946 | 2.286 | 5.251 | 3.575 ms | 22.392 ms, lấy được khoá |
| 3 | 22.854 | 3.688 | 7.307 | 4.346 | 2.301 | 5.212 | 3.344 ms | 22.812 ms, lấy được khoá |

- Số lớn nhất **36,2 s**, vượt 6,2 s (bằng 1,2 lần ngưỡng). §12.2: 72,3 s; §13.3: 61,7 s.
- Lượt 1 hơn lượt 2 khoảng 13,7 s mà bốn phần, tổng câu lệnh (13,5 s so với 13,0 s) và GC (4,2 s so với 4,0 s) gần như bằng nhau.
  Phần chênh nằm ở mục "Ngoài bốn phần", **chưa tách**. Khởi tạo lần đầu trong tiến trình (JIT) là giả thuyết, chưa kiểm.
- Câu số dư đầu ở lượt 1 lần này chỉ 3,3 s, ở §13.3 là 16,3 s. Lượt 1 ở đây không "lạnh" bằng lượt 1 của §13.3 đối với câu này, nên
  36,2 s có thể thấp hơn trường hợp cache lạnh hẳn.
- Lượt 1 còn mất khoảng 13,8 s **trước** khi có khoá 3201 (cả lời gọi 49.970 ms). Không tính vào `DurationMs`, nguyên nhân chưa tách.

**Ước lợi của B1** (đưa câu số dư ra trước khoá 3201). Đây là **suy ra, chưa đo**: lấy `DurationMs` trừ `BalanceMs`, giả định không
phải quét lại số dư dưới khoá và các phần khác không đổi.

| Lượt | Đo được | `BalanceMs` | Ước còn giữ khoá sau B1 | So với 30 s |
|---|---|---|---|---|
| 1 (lạnh) | 36,2 s | 4,0 s | **32,2 s** | vẫn vượt 2,2 s |
| 2 | 22,4 s | 3,9 s | 18,5 s | đạt |
| 3 | 22,9 s | 3,7 s | 19,2 s | đạt |

Theo số đo này, B1 một mình **chưa đủ** đưa lượt 1 xuống dưới 30 s. Ước ở `REP-003-arch` §10 K5 (khoảng 29 s) dựa trên lượt có câu
số dư 16,3 s.

### 15.3 `NFR-002`: một ngày 100.000 bút toán × 50.000 SKU

Đường thật: `POST rebuild` (app service) rồi một lượt `ReportRebuildWorker`, ngày 05/11/2026. Mỗi lượt `Succeeded`, ô có 50.000 dòng,
một `RunId`; lượt thay ô bắt đầu từ ô đã có 50.000 dòng. Thời gian tính cả `POST rebuild`.

| Bộ dữ liệu | Lượt | Thời gian | GC dừng | Tổng câu lệnh Npgsql | trong đó câu số dư đầu | Chèn (5 lô) | §12.3 | Đạt |
|---|---|---|---|---|---|---|---|---|
| Bộ `NFR-013` (hơn 5 triệu bút toán trước đó) | ghi ô mới | **21,7 s** | 0,6 s | 19,6 s | 17,7 s | 1,2 s | 316,9 s | có |
| Bộ `NFR-013` | thay ô | **23,7 s** | 0,6 s | 22,3 s | 20,1 s | 1,4 s | 315,0 s | có |
| Tenant không có lịch sử | ghi ô mới | **3,2 s** | 0,4 s | 2,0 s | 0,07 s | 1,0 s | 289,0 s | có |
| Tenant không có lịch sử | thay ô | **3,3 s** | 0,4 s | 2,2 s | 0,03 s | 1,4 s | 287,7 s | có |

- Đỉnh bộ nhớ tiến trình 704 MB (§12.3: 1.257 MB). Số này là đỉnh của cả tiến trình, gồm ba lượt chốt trước đó.
- Trên bộ `NFR-013`, câu số dư đầu chiếm khoảng 82-85 % thời gian và vượt ngưỡng `Warning` 10 s của cổng đọc sổ cái. Câu này ở ngày
  05/11 (17,7-20,1 s) chậm hơn nhiều so với ở chốt kỳ ngày 01/10 (3,3-3,6 s); **chưa** `EXPLAIN` để biết lý do.

### 15.4 Giới hạn

- Như §12.4: `fsync` tắt, workstation GC, không phải Host thật, một máy 4 nhân, không có tải song song ngoài giao dịch chờ khoá.
- Một đợt đo, một tiến trình; `NFR-002` mỗi ô một lượt.
- Tenant không có lịch sử nằm chung DB với bộ 5 triệu của tenant khác (đo sau bộ `NFR-013`).
- Không đo lại `EXPLAIN` câu giá vốn (bước 3 của `REP-003-arch` §11); số còn hiệu lực gần nhất là §12.2.
- Bộ dữ liệu không có dữ liệu bán hàng: phép so `BanHang`, `TonKho` gần như không tốn gì.
- Chưa có `VongQuay`, `HieuSuatKenh`; đo lại ở lát 8 và trước release.

## 16. Chẩn đoán lượt chốt đầu tiên chậm hơn (`N331`, 30/12/2026, commit `a657f622`, ca tạm không commit)

**Kết luận:** giả thuyết "lượt 1 chậm hơn lượt 2 vì khởi tạo JIT / tiered compilation" **bị bác** ở vai trò nguyên nhân chính. Tắt
tiered compilation thì lượt 1 vẫn hơn lượt 2 là 9,8 s. Để yên 240 s sau khi gieo (tiered bật) thì còn 2,0 s. Ở lượt đo (d), 9,7 s
trong 12,9 s chênh lệch là **một** câu đọc trên bảng `ShpShipments` (bộ gieo không có dữ liệu bán hàng) mà PostgreSQL chờ đọc đĩa
(`IO:DataFileRead`). Riêng số 13,7 s và 13,8 s trước khoá của §15.2 **không tái hiện được** và **chưa giải thích được**. Không sửa
code, không đổi cách đo `NFR-013`; `NFR-013` vẫn **không đạt**.

### 16.1 Lệnh và cấu hình

Ca tạm `ZzTam_do_N331` (chỉ phần `NFR-013`, gieo như §15.1), đã xoá khỏi `test/` và build lại `Release` (0 warning, 0 error).

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N331"
```

Bốn đợt, mỗi đợt một tiến trình và một container mới, ba lượt chốt, cả bốn exit 0:

| Đợt | Khác §15.1 | RAM trống lúc bắt đầu | Đo thêm |
|---|---|---|---|
| (a) | không | 2,8 GB | JIT, GC, CPU, mốc từng loại câu lệnh |
| (b) | `DOTNET_TieredCompilation=0` (chỉ để tách nguyên nhân) | 5,1 GB | như (a) |
| (c) | chờ 240 s giữa gieo xong và lượt 1 | 4,5 GB | thêm câu trên 1 s và lấy mẫu `pg_stat_activity` mỗi 250 ms |
| (d) | không (như (a)) | 5,4 GB | như (c) |

Bản ca đo giữ ở `%TEMP%\n331\ZzTamDoN331Tests.cs`; `r.ps1 -Dot <tên> [-Tiered 0] [-Cho 240]` chạy tách rời, exit code ở
`<tên>.exit`, số đo ở `<tên>.log`.

### 16.2 Số đo từng lượt (đo)

`DurationMs` và `BalanceMs` lấy từ log "Chốt kỳ xong". "JIT trong khoá" là `JitInfo.GetCompilationTime` của cả tiến trình, gồm cả
biên dịch nền, nên không phải toàn bộ là thời gian lượt chốt phải chờ. "Trước khoá" là từ lúc gọi tới lúc thấy khoá 3201.

| Đợt, lượt | `DurationMs` | `BalanceMs` | `DurationMs` − `BalanceMs` | GC dừng trong khoá | JIT trong khoá (số hàm) | Trước khoá (JIT) |
|---|---|---|---|---|---|---|
| (a) 1 | 50.760 | 25.320 | 25.440 | 4.196 | 7.071 (11.891) | 3.086 (2.061) |
| (a) 2 | 22.437 | 3.743 | 18.694 | 4.098 | 1.997 (2.642) | 68 (3) |
| (a) 3 | 22.598 | 3.843 | 18.755 | 4.205 | 637 (922) | 54 (31) |
| (b) 1 | 34.776 | 3.814 | 30.962 | 4.112 | 1.360 (3.302) | 2.126 (1.669) |
| (b) 2 | 24.960 | 3.664 | 21.296 | 4.075 | 4 (9) | 56 (2) |
| (b) 3 | 24.520 | 3.798 | 20.722 | 4.072 | 1 (6) | 59 (1) |
| (c) 1 | 26.585 | 4.450 | 22.135 | 4.492 | 6.464 (14.109) | 1.344 (749) |
| (c) 2 | 24.604 | 4.444 | 20.160 | 4.177 | 2.495 (3.371) | 56 (3) |
| (c) 3 | 22.816 | 3.811 | 19.005 | 4.085 | 767 (1.306) | 59 (1) |
| (d) 1 | 35.490 | 4.258 | 31.232 | 4.280 | 6.637 (14.801) | 1.759 (918) |
| (d) 2 | 22.585 | 3.724 | 18.861 | 4.110 | 2.276 (3.064) | 58 (3) |
| (d) 3 | 22.330 | 3.612 | 18.718 | 4.068 | 822 (1.175) | 61 (27) |

Đơn vị ms. Giao dịch ghi chờ khoá chạm hạn 30 s (`eCommerce:Lock:0001`) ở lượt 1 của (a), (b), (d); mọi lượt khác lấy được khoá.

**Chỗ lượt 1 mất thời gian:**

| Đợt | Câu lệnh lâu bất thường ở lượt 1 | Ở lượt 2 | Ghi chú |
|---|---|---|---|
| (a) | câu số dư đầu 24.353 ms | 3.374 ms | đợt này không lấy mẫu trạng thái chờ |
| (b) | một câu đọc `RepPeriodCloses` ngay sau khoá khoảng 7,2 s | cả 4 câu cộng 5 ms | CPU tiến trình chỉ tăng 0,5 s trong khoảng đó; không lấy mẫu trạng thái chờ |
| (c) | không câu nào bất thường | | câu số dư đầu 3.797 ms |
| (d) | câu đọc `ShpShipments` đầu tiên 9.725 ms | cả 31 câu dưới 0,3 s | 37 mẫu `IO:DataFileRead` cho đúng câu này |

Phần khởi tạo lần đầu **còn lại** khi không có câu kẹt (đợt (c)): lượt 1 hơn lượt 2 là 2,0 s, hơn lượt 3 là 3,8 s. Đoạn từ khoá tới
câu đọc theo ngày đầu tiên mất khoảng 1,5 s ở lượt 1 và dưới 0,1 s ở lượt sau.

### 16.3 Đọc số (suy ra)

- **Bác giả thuyết JIT / tier0:** (b) biên dịch tối ưu ngay lần đầu, JIT trong khoá chỉ 1,4 s, lượt 1 vẫn hơn lượt 2 là 9,8 s. Lượt
  2 và 3 của (b) chậm hơn (a) khoảng 2 s (không còn PGO), nên (b) không dùng làm số `NFR`.
- **Phần chênh lớn là trạng thái máy ngay sau khi gieo:** có bằng chứng trực tiếp ở (d) (`IO:DataFileRead`). Việc đĩa còn bận vì
  ghi trả 2,3 GB vừa gieo (`fsync` tắt) là **suy ra**, chưa đo I/O của máy chủ. Câu kẹt ở (a), (b) chưa có mẫu trạng thái chờ.
- Mỗi cấu hình chỉ một đợt, nên 2,0 s của (c) không đủ để nói khoảng dao động. Đợt (c) cũng cho thấy lượt 2 và 3 chênh nhau 1,8 s.
- **§15.2 chưa giải thích được:** đợt `N330` có tổng thời gian câu lệnh lượt 1 và lượt 2 gần bằng nhau (13,5 s và 13,0 s), nên 13,7 s
  đó nằm **ngoài** câu lệnh, khác hiện tượng ở (b), (d). Trước khoá ở bốn đợt này là 1,3–3,1 s (chủ yếu JIT và khởi tạo), không lặp
  lại 13,8 s. Không còn dữ liệu để tách.

### 16.4 Ước thời gian còn giữ khoá sau B1, B2 (`REP-003-arch` §5.6)

**Đo:** `DurationMs`, `BalanceMs`, `MovementMs`, `ReadModelMs`, khoảng cách giữa hai ngày liền nhau. **Suy ra:** mọi số trong hai
cột ước.

- **Sau B1** = `DurationMs` − `BalanceMs`. Giả định: không phải quét lại số dư dưới khoá, câu kiểm lại không đáng kể, phần khác
  không đổi.
- **Sau B2** = số sau B1 trừ khoảng 5 s. Ngày 2 tới 31: mỗi ngày khoảng 490–540 ms, trong đó đọc khoảng 310–370 ms
  (`(MovementMs + ReadModelMs) / 31`) và phần còn lại khoảng 170–180 ms. Đọc song song bớt được **nhiều nhất** phần nhỏ hơn, nhân 30
  ngày. Đây là cận trên: chưa tính GC dừng cả hai luồng và tranh 4 nhân.

| Lượt 1 của | Đo được | Ước sau B1 | Ước sau B2 |
|---|---|---|---|
| §15.2 (`N330`) | 36,2 s | 32,2 s | khoảng 27 s |
| (a) | 50,8 s | 25,4 s | khoảng 20 s |
| (d) | 35,5 s | 31,2 s | khoảng 26 s |
| (c), đã để yên 240 s | 26,6 s | 22,1 s | khoảng 17 s |
| Lượt 2, 3 của (a), (c), (d) | 22,3–24,6 s | 18,7–20,2 s | khoảng 13–15 s |

- Với cấu hình §15.1 (đo ngay sau khi gieo), B1 một mình vẫn vượt 30 s ở 2 trong 3 mẫu lượt 1 (§15.2 và (d); (a) thì đạt).
- Sau B2 cả ba mẫu dưới 30 s, nhưng dư chỉ khoảng 3–4 s ở hai mẫu xấu. Một câu kẹt đọc đĩa dài hơn vẫn đủ làm vượt, và B1, B2
  không nhắm vào câu kiểu đó.

### 16.5 Giới hạn và câu hỏi mở

- Như §15.4. Ca đo thêm việc lấy mẫu ở (c), (d).
- Thêm khoảng chờ sau khi gieo là **đổi cách đo** `NFR-013` (`REP-003-arch` §9.1): chưa áp, cần `arch` hoặc người quyết. Đề xuất: số
  chính thức giữ cấu hình §15.1; đợt đo lại sau B1 ghi thêm một đợt có chờ để tách dư âm của việc gieo.

## 17. Lát `5c` bậc `B1`: quét số dư trước khoá, kiểm lại dưới khoá (`REP-003-arch` §5.6, §9.1 ca (viii); `D-744`)

Chạy ngày 30/12/2026 trên cây làm việc chưa commit, nền `9c5bef23`. Lượt này **chưa** chạy đột biến và **chưa** đo hiệu năng
(`NFR-013`, `NFR-002`).

### 17.1 Test

`U` = `test/eCommerce.Tests/Reporting/RepVanHanhAppServiceTests.DoiChieuTonNgay.cs`;
`I` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.DoiChieuTonNgay.cs` (PostgreSQL thật).

| Việc | Test | Tầng |
|---|---|---|
| (viii): bút toán lùi chen giữa lượt quét và khoá 3201 ⇒ `0014` **(thay bởi `8c`, §36)** | `D744_viii_but_toan_lui_chen_giua_luot_quet_truoc_va_khoa__quet_lai__0014` | `I` |
| (viii), vế `BalanceRescanned` đúng và sai **(thay bởi `8c`, §36)** | `D744_viii_log_BalanceRescanned_dung_khi_co_but_toan_lui_chen_giua` (2 ca) | `I` |
| Quét xong trước khoá; dưới khoá chỉ hỏi từ (lúc gửi câu quét − 15 phút), trước đầu ngày **(thay bởi `8c`, §36)** | `B1_quet_so_du_TRUOC_khoa__duoi_khoa_chi_kiem_lai_tu_luc_GUI_cau_quet_tru_15_phut` | `U` |
| Có bút toán lùi ⇒ quét lại, `0014` **(thay bởi `8c`, §36)** | `B1_but_toan_lui_sau_luc_quet__quet_lai_duoi_khoa__0014` | `U` |
| Log khi quét lại: `BalanceRescanned`, `BalanceMs` **(thay bởi `8c`, §36)** | `B1_quet_lai_thi_log_BalanceRescanned_va_BalanceMs_la_phan_duoi_khoa` | `U` |
| `DurationMs`, `BalanceMs` không gồm lượt quét trước **(thay bởi `8c`, §36)** | `B1_DurationMs_va_BalanceMs_khong_gom_luot_quet_truoc` | `U` |
| Kỳ hai ngày: một lượt quét, một câu kiểm lại **(thay bởi `8c`, §36)** | `B1_ky_hai_ngay__mot_luot_quet__mot_cau_kiem_lai_o_ngay_dau` | `U` |
| Số quét trước dùng một lần, đúng ngày (thử thẳng trên bộ so) **(thay bởi `8c`, §36)** | `B1_bo_so__so_quet_truoc_dung_mot_lan`, `B1_bo_so__so_quet_cua_ngay_khac_khong_dung` | `U` |
| Lỗi câu quét trước ⇒ ném, chưa xin khoá, không có kỳ | `B1_cau_quet_truoc_loi__nem_ra_ngoai__chua_xin_khoa__khong_co_ky` | `U` |
| Không quét trước: cờ mốc giao tắt, kỳ chưa kết thúc | `B1_khong_quet_truoc__co_moc_giao_tat__loi_van_do_phep_kiem_duoi_khoa`, `B1_khong_quet_truoc__ky_chua_ket_thuc` | `U` |
| Không quét trước: công tắc `REP-003` tắt | `TC46_viii_dong_lech_mo_cua_REP003__*` (có sẵn) | `U` |
| Không quét trước: giao kỳ `DaChot` (hai đầu mút); liền trước, liền sau vẫn quét | `B1_ky_da_chot_giao_khoang_thi_khong_quet_truoc` (4 ca) | `U` |
| Gọi lại kỳ đã chốt | `B1_goi_lai_ky_DaChot__AlreadyClosed__khong_quet_them` | `U` |
| Đối chiếu tay không quét trước | `B1_doi_chieu_tay_khong_quet_truoc__khong_hoi_but_toan_ghi_lui` | `U` |

Ca đổi theo §5.6: `NFR013_log_chot_ky_xong__chi_sau_commit__du_truong_va_dung_phan` chuyển khẳng định 180 ms từ `BalanceMs` sang
`PreLockBalanceMs` (lượt quét đã ra ngoài khoá) và thêm `BalanceRescanned = false`. `HaTang/HaTangBaoCao.cs`: `SoCaiBaoCaoGia`
thêm `SomNhat`, `LanHoiSom`.

### 17.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0; 0 error; 7 warning (bằng nền) |
| `dotnet test test/eCommerce.Tests` | 6831/6831 (nền 6815; thêm 16 ca) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests` | 162/162 (thêm 3 ca) |

### 17.3 Đột biến (đã chạy sau commit `c4098c24`)

**Kết quả:** `NC-116` tới `NC-133` (18 đột biến) đều **đỏ** rồi khôi phục **xanh**; mỗi log đỏ có `[FAIL]` và 0 `error CS`. Bằng
chứng từng dòng ở bảng "Negative control" cuối tệp. `NC-122` chạy bằng phép thay `&& q.Ngay == ngay)` thành `)` vì script không
nhận `-Replace` rỗng. Không sửa ca test nào.

Chạy bằng `tools/agents/negative-control.ps1` sau khi mã sản phẩm được commit. `Svc` = `ReportAdminAppService.cs`, `BoSo` =
`BoSo/BoSoTonKhoNgay.cs`, `DC` = `DoiChieuBaoCaoService.cs`, đều trong `modules/Reporting/eCommerce.Reporting.Application`.

| Mã dự kiến | Tệp:dòng | Đột biến | Lọc ca |
|---|---|---|---|
| NC-116 **(thay bởi `8c`, §36)** | `BoSo:117` | bỏ câu kiểm lại (luôn dùng số quét trước) | `I` `D744_viii_but_toan_lui` |
| NC-117 **(thay bởi `8c`, §36)** | `BoSo:117` | như NC-116 | `U` `B1_but_toan_lui` |
| NC-118 **(thay bởi `8c`, §36)** | `BoSo:117` | câu kiểm lại bỏ mốc đầu ngày (`null`) | `U` `B1_quet_so_du_TRUOC` |
| NC-119 **(thay bởi `8c`, §36)** | `BoSo:21` | biên 15 phút còn 5 phút | `U` `B1_quet_so_du_TRUOC` |
| NC-120 **(thay bởi `8c`, §36)** | `BoSo:61` | lúc quét lấy sau câu lệnh | `U` `B1_quet_so_du_TRUOC` |
| NC-121 **(thay bởi `8c`, §36)** | `BoSo:113` | không bỏ số quét trước sau khi dùng | `U` `B1_bo_so__so_quet_truoc_dung_mot_lan` |
| NC-122 **(thay bởi `8c`, §36)** | `BoSo:115` | bỏ điều kiện đúng ngày | `U` `B1_bo_so__so_quet_cua_ngay_khac` |
| NC-123 **(thay bởi `8c`, §36)** | `BoSo:122` | không đặt `QuetLaiDuoiKhoa` | `U` `B1_quet_lai_thi_log` |
| NC-124 **(thay bởi `8c`, §36)** | `BoSo:60` | lượt quét trước cộng vào `SoDu` | `U` `NFR013_log_chot_ky_xong__chi_sau_commit` |
| NC-125 **(thay bởi `8c`, §36)** | `Svc:260` | xin khoá 3201 trước lượt quét | `U` `B1_quet_so_du_TRUOC` |
| NC-126 **(thay bởi `8c`, §36)** | `Svc` dòng `GetElapsedTime(giuTu)` | `DurationMs` gồm lượt quét trước | `U` `B1_DurationMs` |
| NC-127 **(thay bởi `8c`, §36)** | `Svc:515` | bỏ điều kiện công tắc `REP-003` | `U` `TC46_viii_dong_lech_mo` |
| NC-128 (còn hiệu lực; hàm nay là `NenSoTruocAsync`) | `Svc:515` | bỏ điều kiện cờ mốc giao | `U` `B1_khong_quet_truoc__co_moc_giao_tat` |
| NC-129 (còn hiệu lực; hàm nay là `NenSoTruocAsync`) | `Svc:515` | `to >= NgayHomNay()` thành `>` | `U` `B1_khong_quet_truoc__ky_chua_ket_thuc` |
| NC-130 (còn hiệu lực; hàm nay là `NenSoTruocAsync`) | `Svc:522` | giao khoảng không tính đầu mút | `U` `B1_ky_da_chot_giao_khoang` |
| NC-131 **(thay bởi `8c`, §36)** | `DC:78` | không bao giờ quét trước | `U` `B1_quet_so_du_TRUOC` |
| NC-132 **(thay bởi `8c`, §36)** | `DC:101` | bỏ qua bộ so đã chuẩn bị | `U` `B1_quet_so_du_TRUOC` |
| NC-133 **(thay bởi `8c`, §36)** | `DC:101` | đối chiếu tay cũng quét trước | `U` `B1_doi_chieu_tay` |

### 17.4 Chưa phủ / nợ

- "Cấm nạp entity `RepPeriodClose` ở bước kiểm rẻ" (§5.6 bước 2) không có ca riêng: cổng giả không có change tracker. Kiểm bằng
  đọc mã; mã hiện dùng `DocKyDaChotAsync` (`AsNoTracking`, chiếu ra record).
- Ca (ix) thuộc bậc `B2`, chưa làm.
- `NFR-013` đo lại sau `B1` ở §18 (**không đạt**). `NFR-002` chưa đo lại sau `B1`.

## 18. Đo lại `NFR-013` sau `B1` (30/12/2026, commit `c4098c24`, ca tạm không commit)

**Kết luận:** `NFR-013` **không đạt**. Số lớn nhất **47,8 s** (đợt `f`, lượt 1), vượt ngưỡng 30 s **17,8 s** (bằng 1,6 lần ngưỡng).
Lượt 1 của đợt `e` cũng vượt (33,2 s, vượt 3,2 s). Bốn lượt 2, 3 đạt (18,9 tới 24,4 s). `B1` đã đưa câu số dư ra ngoài khoá
(`BalanceMs` còn 1 tới 65 ms), nhưng lượt 1 vẫn vượt.

### 18.1 Lệnh và cấu hình

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
pwsh -File "$TEMP/n331/r.ps1" -Dot e
pwsh -File "$TEMP/n331/r.ps1" -Dot f
```

`r.ps1` chạy `dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N331"`. Cả
hai đợt `Passed: 1, Total: 1`, exit 0 (9 phút 35 giây và 9 phút 13 giây). Cách đo và dữ liệu như §15.1 (`REP-003-arch` §11); ca
tạm là bản ở §16.1, có thêm lấy mẫu `pg_stat_activity` mỗi 250 ms như đợt (c), (d). `postgres:17-alpine` 17.12, `shared_buffers`
128 MB, `work_mem` 4 MB, `fsync`, `synchronous_commit`, `full_page_writes` đều `off`; 5.000.000 bút toán, 1.550.000 dòng ảnh,
100.000 dòng giá vốn; DB 2.340 MB và 2.337 MB. Hai đợt chạy nối tiếp, mỗi đợt một tiến trình và container mới, không chạy test
khác cùng lúc. Lúc bắt đầu đợt `e`: RAM trống 2,7 GB, CPU 27 % (§15.1: 3,3 GB, 14 %); trên máy đang mở trình duyệt và Task Manager.

Đo xong đã xoá `ZzTamDoN331Tests.cs` khỏi `test/` và build lại `Release` (0 warning, 0 error).

### 18.2 Số đo từng lượt

Đơn vị ms. Sáu lượt đều `DaChot`, `BalanceRescanned = False`. "Ngoài bốn phần" = `DurationMs` trừ bốn cột trước nó. "Gọi tới khi
có khoá" gồm cả lượt quét trước; **không** tính vào `NFR-013`.

| Đợt, lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | `PreLockBalanceMs` | Gọi tới khi có khoá | Giao dịch ghi chờ khoá 3201 |
|---|---|---|---|---|---|---|---|---|---|
| e 1 (lạnh) | **33.241** | 37 | 7.824 | 13.023 | 2.857 | 9.500 | 4.807 | 25.145 | 30.081, `eCommerce:Lock:0001` |
| e 2 | 18.927 | 1 | 7.390 | 3.554 | 2.410 | 5.572 | 3.653 | 3.717 | 18.897, lấy được khoá |
| e 3 | 19.415 | 1 | 7.284 | 4.134 | 2.376 | 5.620 | 3.679 | 3.734 | 19.391, lấy được khoá |
| f 1 (lạnh) | **47.773** | 65 | 12.047 | 9.224 | 4.101 | 22.336 | 9.238 | 28.413 | 30.102, `eCommerce:Lock:0001` |
| f 2 | 24.433 | 2 | 10.151 | 4.759 | 3.446 | 6.075 | 4.837 | 4.937 | 24.380, lấy được khoá |
| f 3 | 24.240 | 1 | 10.249 | 4.815 | 3.394 | 5.781 | 4.577 | 4.668 | 24.189, lấy được khoá |

GC dừng trong khoá: đợt `e` 4,1 / 3,9 / 4,1 s; đợt `f` 7,4 / 4,7 / 4,8 s (GC nằm rải trong các cột).

### 18.3 Đọc số

**Đo được:**

- Lượt 1 dao động 14,5 s giữa hai đợt cùng cấu hình; lượt 2, 3 lệch nhau khoảng 5 s giữa hai đợt. Đợt `f` chậm đều ở mọi phần.
- Phần lớn nhất ở lượt tệ nhất là "Ngoài bốn phần" (22,3 s), rồi `MovementMs` (12,0 s), `CostMs` (9,2 s), `ReadModelMs` (4,1 s).
  Ở bốn lượt 2, 3 thì `MovementMs` lớn nhất (7,3 tới 10,2 s).
- Lượt 1 của cả hai đợt có một quãng ứng dụng gần như đứng, không có câu lệnh nào đang chạy ở PostgreSQL: đợt `f` khoảng 12,9 s
  ngay sau khi có khoá (CPU tiến trình chỉ tăng 0,9 s); đợt `e` khoảng 9,5 s giữa câu phát sinh ngày đầu và câu giá vốn đầu tiên
  (CPU tăng 1,4 s).
- Từ lúc gọi tới khi có khoá, lượt 1 mất 25,1 s và 28,4 s; bốn đợt của §16 là 1,3 tới 3,1 s.

**Chưa biết:** nguyên nhân của hai quãng đứng và của thời gian trước khoá dài bất thường. Nạp assembly lần đầu từ đĩa hoặc phân
trang khi RAM ít là **giả thuyết, chưa đo**.

**Suy ra:** §16.4 ước `B2` bớt nhiều nhất khoảng 5 s. Áp vào 47,8 s thì còn khoảng 43 s, vẫn vượt; `B2` cũng không nhắm vào quãng
đứng ở ngày đầu. Theo `REP-003-arch` §11, trên 30 s thì lát 5 chưa đóng và gọi `DEC` kèm bảng số.

### 18.4 Giới hạn

- Như §15.4. Hai đợt chưa đủ để nói khoảng dao động của lượt 1.
- Không đo lại `NFR-002` và không chạy lại `EXPLAIN` câu giá vốn.

## 19. Lát `5c` bậc `B2`: đọc trước đúng một ngày kế (`REP-003-arch` §5.6, §9.1 ca (ix); `D-744`)

**Thay bởi lát `8c` (§36):** `D-755` bỏ bậc `B2`. Tệp `BoSoTonKhoNgayDocTruocTests.cs` đã xoá theo `D-768` (6); số đo và đột biến dưới đây chỉ còn là lịch sử.

Chạy ngày 30/12/2026 trên cây làm việc chưa commit, nền `03439dfd`. Lượt này **chưa** chạy đột biến và **chưa** đo hiệu năng
(`NFR-013`, `NFR-002`). Đột biến chạy sau khi commit mã, ngày 31/12/2026: §19.5, §19.7.

### 19.1 Test

`U` = `test/eCommerce.Tests/Reporting/BoSoTonKhoNgayDocTruocTests.cs`;
`I` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.DocTruoc.cs` (Host thật, PostgreSQL thật).

| Việc | Test (tiền tố `D744_ix_`) | Tầng |
|---|---|---|
| Không lỗi: danh sách lệch bằng bản tuần tự; mỗi ngày đọc một lần; UoW `requiresNew`, không giao dịch; đúng tenant; bản thiếu phạm vi DI đọc tuần tự **(thay bởi `8c`, §36)** | `khong_loi__lech_bang_ban_tuan_tu__moi_ngay_doc_mot_lan__moi_luc_mot_tac_vu` | `U` |
| Không đọc trước quá `denNgay` của `BatDocTruoc` và của lượt so **(thay bởi `8c`, §36)** | `khong_doc_truoc_qua_denNgay` (2 ca) | `U` |
| Không đọc trước hôm nay **(thay bởi `8c`, §36)** | `khong_doc_truoc_hom_nay` | `U` |
| Không bao giờ hai tác vụ **(thay bởi `8c`, §36)** | `khong_bao_gio_hai_tac_vu__ngay_ke_chi_bat_dau_khi_tac_vu_truoc_xong` | `U` |
| Tác vụ lỗi: lỗi gốc ra đúng lượt ngày đó, không còn tác vụ **(thay bởi `8c`, §36)** | `tac_vu_loi__loi_goc_ra_dung_luot_cua_ngay_do__khong_con_tac_vu` | `U` |
| Dừng đọc trước: huỷ rồi **chờ** dừng hẳn **(thay bởi `8c`, §36)** | `DungDocTruoc_huy_tac_vu_roi_CHO_no_dung_han` | `U` |
| Lượt đối chiếu lỗi: chờ bộ so dừng rồi lỗi gốc mới ra **(thay bởi `8c`, §36)** | `luot_doi_chieu_loi__cho_bo_so_dung_doc_truoc_roi_loi_goc_moi_ra` | `U` |
| Chỉ đường chốt kỳ bật đọc trước; đối chiếu tay không **(thay bởi `8c`, §36)** | `chi_chot_ky_bat_doc_truoc__doi_chieu_tay_khong` | `U` |
| Host thật có đọc trước; ảnh ngày thứ hai hỏng ⇒ lỗi gốc ra, không chốt, sửa xong chốt được ngay **(thay bởi `8c`, §36)** | `tac_vu_doc_truoc_loi_o_ngay_thu_hai__loi_goc_ra_ngoai__ky_khong_chot` | `I` |

Sửa so với bản nháp của `be`: bỏ khẳng định `tuanTu.Rieng.DaDoc` rỗng (bộ so tuần tự không nối với cổng đó nên không đỏ được);
ca `denNgay` tách hai chặn (bản nháp để hai giá trị bằng nhau, bỏ một chặn vẫn xanh); thêm khẳng định tenant; thêm ba ca
(hôm nay, không hai tác vụ, chỉ chốt kỳ bật). Khẳng định "nhiều nhất một UoW" của ca không lỗi một mình không bắt được chồng
tác vụ vì cổng giả xong ngay.

### 19.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0; 0 error; 7 warning (bằng nền) |
| `dotnet test test/eCommerce.Tests` | 6840/6840 (nền 6831; thêm 9 ca) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests` | 163/163 (nền 162; thêm 1 ca) |

### 19.3 Đọc code đối chiếu §5.6 bậc `B2`

Đạt: tác vụ chỉ bắt đầu trong lượt so, và mọi đường gọi bật đọc trước đều đi qua `finally` của `DoiChieuKhoangAsync`;
`BoDocTruocAsync` huỷ rồi chờ; tác vụ kế chỉ tạo sau khi đã nhận cả hai kết quả và chờ tác vụ cũ; tác vụ chỉ gọi hai cổng đọc,
không khoá ứng dụng, không ghi; tenant lấy lúc tạo tác vụ rồi `Change` trong phạm vi mới.

Ghi nhận, không sai hợp đồng (**suy ra, chưa đo**):

- `ExecutionContext.SuppressFlow` cũng cắt `CorrelationId`, `TraceId`: dòng log đọc sổ cái của tác vụ đọc trước không nối được
  với request chốt kỳ.
- Lượt so không truyền `ct`, nên request bị huỷ trong lúc chờ kết quả đọc trước thì chờ hết câu đọc đó.

### 19.4 Pool Npgsql cạn: **tái hiện được**

Ca tạm, không commit (bản giữ ở `%TEMP%\n331\ZzTamN331PoolTests.cs`). Chuỗi kết nối đổi lúc chạy: `Maximum Pool Size = 3`.
Một lượt ghi làm rào giữ khoá 3201; chốt kỳ đứng ở `GiuDeChotAsync`; thêm lượt ghi xếp hàng; rồi nhả rào.

| Kỳ | Lượt ghi xếp hàng | `Timeout` pool | Kết quả chốt |
|---|---|---|---|
| 1 ngày (không đọc trước) | 2 (pool đầy) | 3 s | `DaChot`, 3,5 s sau khi nhả rào |
| 3 ngày | 1 (còn một kết nối) | 3 s | `DaChot`, 0,4 s |
| 3 ngày | 2 (pool đầy) | 3 s | **lỗi**, gốc `TimeoutException`, stack có `DocMotNgayAsync`, 7,0 s; các lượt ghi sau đó xong |
| 3 ngày | 2 (pool đầy) | 15 s (mặc định) | **lỗi** như trên sau 29,6 s; lượt ghi đang chờ khoá 3201 nhận `55P03` (hết `lock_timeout` 30 s) |

- Đo được: khi pool không còn kết nối, lượt chốt cần kết nối thứ hai nên lỗi, và giữ khoá 3201 suốt thời gian chờ pool.
  Lượt không đọc trước ở cùng điều kiện chốt được.
- **Suy ra:** trên production (`Maximum Pool Size` mặc định 100, không thấy cấu hình khác trong repo) số lượt ghi chờ khoá 3201
  của một tenant chỉ vài lượt, nên riêng chúng khó làm cạn pool; rủi ro xảy ra khi pool đã gần đầy vì tải chung.
- Chưa có hướng sửa trong §5.6; lùi về đọc tuần tự khi không mở được kết nối là đổi hành vi của ca (ix), thuộc `arch`/`DEC`.

### 19.5 Đột biến `NC-134` … `NC-147` (đã chạy, kết quả ở §19.7)

`BoSo` = `BoSo/BoSoTonKhoNgay.cs`, `DC` = `DoiChieuBaoCaoService.cs`, trong `modules/Reporting/eCommerce.Reporting.Application`.
Lọc ca: `FullyQualifiedName~D744_ix_` kèm tên dưới đây.

| Mã | Tệp | `-Find` | `-Replace` | Ca phải đỏ |
|---|---|---|---|---|
| NC-134 **(thay bởi `8c`, §36)** | `BoSo` | `await ((Task)t.Anh).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);` | `await Task.CompletedTask;` | `U` `DungDocTruoc_huy` |
| NC-135 **(thay bởi `8c`, §36)** | `BoSo` | `await t.Huy.CancelAsync().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);` | `await Task.CompletedTask;` | `U` `DungDocTruoc_huy` |
| NC-136 **(thay bởi `8c`, §36)** | `DC` | `await bo.DungDocTruocAsync();` | `await Task.CompletedTask;` | `U` `luot_doi_chieu_loi` |
| NC-137 **(thay bởi `8c`, §36)** | `BoSo` | `daLuu = await docTruoc.Anh.WaitAsync(ct);` | `_ = BatTacVuDocTruoc(ngay.AddDays(1)); daLuu = await docTruoc.Anh.WaitAsync(ct);` | `U` `khong_bao_gio_hai_tac_vu` |
| NC-138 **(thay bởi `8c`, §36)** | `BoSo` | `ke <= cuoi && ke <= denNgay` | `ke <= denNgay` | `U` `khong_doc_truoc_qua_denNgay` |
| NC-139 **(thay bởi `8c`, §36)** | `BoSo` | `ke <= cuoi && ke <= denNgay` | `ke <= cuoi` | `U` `khong_doc_truoc_qua_denNgay` |
| NC-140 **(thay bởi `8c`, §36)** | `BoSo` | `ke < homNay)` | `ke <= homNay)` | `U` `khong_doc_truoc_hom_nay` |
| NC-141 **(thay bởi `8c`, §36)** | `BoSo` | `.Change(tenantId);` | `.Change(null);` | `U` `khong_loi` |
| NC-142 **(thay bởi `8c`, §36)** | `BoSo` | `requiresNew: true, isTransactional: false` | `requiresNew: false, isTransactional: false` | `U` `khong_loi` |
| NC-143 **(thay bởi `8c`, §36)** | `BoSo` | `requiresNew: true, isTransactional: false` | `requiresNew: true, isTransactional: true` | `U` `khong_loi` |
| NC-144 **(thay bởi `8c`, §36)** | `DC` | `bo.BatDocTruoc(den);` | `_ = den;` | `U` `chi_chot_ky_bat_doc_truoc` |
| NC-145 **(thay bởi `8c`, §36)** | `DC` | `bo.BatDocTruoc(den);` | `_ = den;` | `I` `tac_vu_doc_truoc_loi` |
| NC-146 **(thay bởi `8c`, §36)** | `DC` | `var boSo = boSoDaChuanBi ?? BoSoMoi();` | `var boSo = boSoDaChuanBi ?? await ChuanBiChotKyAsync(from, to, quetTruoc: false);` | `U` `chi_chot_ky_bat_doc_truoc` |
| NC-147 **(thay bởi `8c`, §36)** | `BoSo` | `throw;` | `return [];` | `I` `tac_vu_doc_truoc_loi` |

### 19.6 Chưa phủ / nợ

- `ExecutionContext.SuppressFlow` không có ca: với `requiresNew: true`, bỏ nó không đổi kết quả nào đo được ở đây.
- Bỏ `await BoDocTruocAsync()` trước khi tạo tác vụ kế là đột biến tương đương (hai kết quả đã nhận, chỉ rò
  `CancellationTokenSource`).
- Request bị huỷ giữa lúc đọc trước không có ca qua HTTP; đường dừng kiểm ở ca `DungDocTruoc_huy` và `luot_doi_chieu_loi`.
- `NFR-013` đo lại sau `B2` ở §20. `NFR-002` chưa đo lại sau `B2`.

### 19.7 Kết quả đối chứng âm (31/12/2026, cây sạch `77ed0cfc`)

`tools/agents/negative-control.ps1`, đúng bảng §19.5, không sửa ca nào. **14/14 đỏ rồi xanh**; 14 log đỏ đều là một
`[FAIL]` với 0 `error CS`. Dòng bằng chứng: bảng "Negative control" cuối tệp.

| Mã | Đỏ vì |
|---|---|
| NC-134 **(thay bởi `8c`, §36)** | `DungDocTruocAsync` xong khi tác vụ còn chạy (`Assert.False`) |
| NC-135 **(thay bởi `8c`, §36)** | tác vụ không thấy huỷ (`TimeoutException` sau 10 s) |
| NC-136 **(thay bởi `8c`, §36)** | lượt lỗi ra ngay, không chờ bộ so dừng (`Assert.False`) |
| NC-137 **(thay bởi `8c`, §36)** | ngày 3 bắt đầu đọc khi tác vụ ngày 2 chưa xong |
| NC-138 **(thay bởi `8c`, §36)** | đọc quá `denNgay` của `BatDocTruoc` (ca `2, 4`) |
| NC-139 **(thay bởi `8c`, §36)** | đọc quá `denNgay` của lượt so (ca `4, 2`) |
| NC-140 **(thay bởi `8c`, §36)** | đọc trước cả 29/12 (hôm nay) |
| NC-141 **(thay bởi `8c`, §36)** | tenant lúc đọc trước là `null` |
| NC-142 **(thay bởi `8c`, §36)** | UoW mở với `requiresNew: false` |
| NC-143 **(thay bởi `8c`, §36)** | UoW mở có giao dịch |
| NC-144 **(thay bởi `8c`, §36)** | đường chốt kỳ không bật đọc trước |
| NC-145 **(thay bởi `8c`, §36)** | Host thật: stack lỗi không còn `DocMotNgayAsync` |
| NC-146 **(thay bởi `8c`, §36)** | đối chiếu tay bật đọc trước |
| NC-147 **(thay bởi `8c`, §36)** | Host thật: nuốt lỗi ⇒ ảnh tồn rỗng ⇒ `BusinessException` (chốt bị từ chối vì lệch) thay cho lỗi gốc `InvalidCastException` |

Sau đột biến, cùng cây:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0; 0 error; 7 warning (bằng §19.2) |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0; 6840/6840 |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter FullyQualifiedName~ReportingCongKyChotHostTests` | exit 0; 163/163 |

## 20. Đo lại `NFR-013` sau `B2` và chẩn đoán quãng đứng (30–31/12/2026, commit `bb43d28f`, ca tạm không commit)

**Kết luận:**

- Trên hai đợt đúng điều kiện §18.1 (không có test khác chạy cùng lúc các lượt đo), `NFR-013` **đạt**: số chính thức **22,8 s** (đợt
  `h`, lượt 1), dư 7,2 s so với ngưỡng 30 s.
- Đợt `g` cùng lệnh, cùng dữ liệu, nhưng bộ test của một dự án khác chiếm khoảng nửa CPU: lớn nhất **39,8 s**, **cả ba lượt vượt
  30 s**. Đợt này không tính vào số chính thức vì trái điều kiện §18.1; nếu tính cả thì `NFR-013` **không đạt**. Mức đạt không chịu
  được máy bận.
- `B2` bớt **khoảng 4 s** ở lượt ấm (3,3–5,0 s so với đợt `e` của `B1`). Lượt lạnh giảm nhiều hơn, nhưng phần lớn chênh lệch đó
  **không** quy được cho `B2`.
- Quãng đứng phía ứng dụng của §18.3 **không tái hiện được**, nguyên nhân **chưa xác định**. Bắt được một quãng đứng **khác loại**
  (5,1 s, chờ PostgreSQL và Redis trong máy ảo Docker).

### 20.1 Lệnh và cấu hình

Như §18.1 (ca đo tạm của §16.1, `r.ps1`, `Release`, cùng bộ dữ liệu; `shared_buffers` 128 MB, `work_mem` 4 MB, `fsync` tắt; DB
2.338–2.341 MB). Khác §18.1: có một tiến trình phụ lấy mẫu tải máy mỗi 3–4 giây (CPU tổng và theo tiến trình, hàng đợi đĩa); tiến
trình này tự tốn CPU, mức tốn chưa đo.

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
pwsh -File "$TEMP/n331/r.ps1" -Dot g    # rồi h, i
```

| Đợt | Bắt đầu | RAM trống | CPU lúc đo (tổng / của tiến trình khác) | Dùng làm | Exit |
|---|---|---|---|---|---|
| g | 30/12 22:34 | 6,4 GB | 100 % / 46–49 % | đợt chuẩn, **máy bận** | 0, 15 phút 32 giây |
| h | 30/12 23:18 | 6,5 GB | 58–80 % / 8–12 % (lúc gieo: 30–40 %) | đợt chuẩn | 0, 9 phút 8 giây |
| i | 30/12 23:35 | 6,7 GB | 51–64 % / 4–7 % | đợt chuẩn | 0, 8 phút 14 giây |
| j | 30/12 23:46 | 5,7 GB | 58–68 % / 5–7 % | chẩn đoán, không tính | 0 |
| k | 30/12 23:56 | 6,3 GB | 57–66 % / 3–6 % | chẩn đoán, không tính | 0 |

RAM trống lúc bắt đầu cao hơn §15.1 (3,3 GB), không thấp hơn. CPU lúc bắt đầu đợt `g` thấp (khoảng 22 %), tải ngoài quay lại sau
khi đã chạy; đợt `i` được thêm để có đủ hai đợt không bị tải ngoài. Đã chờ khoảng 1 giờ 30 phút cho máy rảnh trước đợt `g`.

Đo xong đã xoá hai tệp tạm (`ZzTamDoN331Tests.cs`, `ZzTamN331ChanDoan.cs`) khỏi `test/` và build lại `Release` (0 warning,
0 error).

### 20.2 Số đo từng lượt

Đơn vị ms. Mười lăm lượt đều `DaChot`, `BalanceRescanned = False`. **Từ ngày thứ hai, `MovementMs` và `ReadModelMs` là thời gian
chờ** tác vụ đọc trước, không phải thời gian câu lệnh chạy. Cột định nghĩa như §18.2.

| Đợt, lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | `PreLockBalanceMs` | Gọi tới khi có khoá | Giao dịch ghi chờ khoá 3201 |
|---|---|---|---|---|---|---|---|---|---|
| g 1 (lạnh, máy bận) | 39.839 | 60 | 8.592 | 7.218 | 7.150 | 16.819 | 13.694 | 30.773 | 30.168, `eCommerce:Lock:0001` |
| g 2 (máy bận) | 34.954 | 4 | 9.044 | 6.057 | 7.401 | 12.448 | 12.451 | 12.545 | 30.029, `eCommerce:Lock:0001` |
| g 3 (máy bận) | 35.288 | 1 | 9.957 | 6.383 | 6.971 | 11.976 | 12.218 | 12.417 | 30.018, `eCommerce:Lock:0001` |
| h 1 (lạnh) | **22.755** | 37 | 3.953 | 5.255 | 3.317 | 10.193 | 31.153 | 33.879 | 22.715, lấy được khoá |
| h 2 | 15.550 | 2 | 2.365 | 3.995 | 1.949 | 7.239 | 4.662 | 4.708 | 15.536, lấy được khoá |
| h 3 | 15.635 | 1 | 1.882 | 4.617 | 1.840 | 7.295 | 3.980 | 4.035 | 15.612, lấy được khoá |
| i 1 (lạnh) | 16.617 | 40 | 1.799 | 4.321 | 1.984 | 8.473 | 18.999 | 21.758 | 16.570, lấy được khoá |
| i 2 | 15.513 | 1 | 2.821 | 4.115 | 2.249 | 6.327 | 3.791 | 3.820 | 15.515, lấy được khoá |
| i 3 | 14.426 | 1 | 2.071 | 3.781 | 1.771 | 6.802 | 3.686 | 3.720 | 14.420, lấy được khoá |

Đợt chẩn đoán (có gắn đo, **không** tính): `j` 20.287 / 15.742 / 15.979; `k` 22.803 / 15.907 / 15.151.

GC dừng trong khoá: `g` 8,3 / 8,3 / 8,7 s; `h` 5,1 / 4,4 / 4,8 s; `i` 4,1 / 4,3 / 4,1 s.

### 20.3 So `B1` (§18.2) với `B2`

Đơn vị giây. Hai lần đo cách nhau nhiều giờ, tải máy không kiểm soát được, nên mức giảm là xấp xỉ.

| Loại lượt | `B1` đợt `e` | `B1` đợt `f` | `B2` đợt `h` | `B2` đợt `i` | `B2` đợt `g` (máy bận) |
|---|---|---|---|---|---|
| Lạnh (lượt 1) | 33,2 | 47,8 | 22,8 | 16,6 | 39,8 |
| Ấm (lượt 2, 3) | 18,9 / 19,4 | 24,4 / 24,2 | 15,6 / 15,6 | 15,5 / 14,4 | 35,0 / 35,3 |
| Trung vị khoảng cách hai ngày liền nhau (ms, ngày 3–31) | 489–510 | 628–769 | 335–452 | 336–351 | 911–941 |

- **Lượt ấm:** 19,2 s (đợt `e`) còn 15,3 s (trung bình bốn lượt của `h`, `i`), giảm khoảng 3,9 s (3,3–5,0 s). Bốn lượt `B2` nằm
  trong 14,4–15,6 s (kể cả đợt chẩn đoán: tới 16,0 s), không chồng lên 18,9–19,4 s. Khoảng cách giữa hai ngày cũng giảm khoảng
  150 ms, nhân 29 ngày là khoảng 4,4 s. Khớp ước §16.4 (nhiều nhất khoảng 5 s).
- **Độ dao động giữa các đợt cùng bản code lớn hơn tác dụng của `B2`:** hai đợt `B1` lệch nhau 5 s, còn máy bận đẩy `B2` lên 35 s.
  So với đợt `f` thì chênh khoảng 9 s, nhưng đợt `f` có GC 7,4 / 4,7 / 4,8 s, gần kiểu máy bận (**suy ra** `f` có tải ngoài; không
  có số đo tải của lúc đó).
- **Lượt lạnh:** giảm 10–31 s, trong khi `B2` chỉ bớt được khoảng 5 s. Phần còn lại là do không gặp quãng đứng của §18.3 và do môi
  trường. **Không** ghi `B2` là đã sửa lượt lạnh.

### 20.4 Chẩn đoán quãng đứng ở lượt 1

**Đã gắn (đợt `j`, `k`):** `EventListener` của runtime (GC suspend/restart, bắt đầu và kết thúc JIT từng hàm, nạp assembly, tranh
chấp khoá, điều chỉnh thread pool, ngoại lệ); một luồng nhịp 100 ms (khoảng nhịp thật, CPU tiến trình, page fault, working set, số
luồng và hàng đợi thread pool, trạng thái và lý do chờ của từng luồng); mốc bắt đầu, kết thúc từng lệnh Npgsql; dòng `ILogger`
(gồm log của ABP); mẫu `pg_stat_activity` có giờ; `redis-cli MONITOR`; mẫu tải máy.

**Đợt `j`: không có quãng đứng.** Lượt 1 20,3 s. Quãng không có lệnh nào đang chạy dài hơn 0,5 s chỉ có ba, đều trước khoá, dài
0,6–1,0 s, CPU bận (JIT).

**Đợt `k`: một quãng 5,1 s giữa lượt 1** (giây 36,0 tới 41,0 kể từ lúc gọi; phần lớn của 6,9 s mà lượt 1 hơn lượt 2):

| Đo được trong quãng | Số |
|---|---|
| Lệnh đang chạy | câu đọc ảnh tồn một ngày và câu đọc `RepConsistencyChecks`, cả hai gửi ở giây 36,0, có kết quả ở giây 41,0–41,2 |
| Câu lấy mẫu `pg_stat_activity` (kết nối riêng) | cũng không có mẫu nào từ giây 35,7 tới 41,0 |
| Gia hạn khoá Redis chốt kỳ (mỗi 9 s) | lần kế tiếp trễ khoảng 2,4 s, tới Redis đúng lúc quãng kết thúc |
| Tiến trình ứng dụng | CPU tăng khoảng 0,13 s trong 4,7 s; 0 lần GC; 8 hàm JIT; nhịp 108–112 ms (không đông cứng, không đói CPU); thread pool rỗi, không hàng đợi |
| Máy (một mẫu lúc 00:05:56) | hàng đợi đĩa **114** (các mẫu khác của đợt dưới 10); CPU tổng 17 %, `testhost` 2 %, `vmmem` 2 % |

- **Đang chờ cái gì:** phản hồi từ máy ảo Docker (PostgreSQL và Redis đều chậm), ứng dụng rỗi chờ I/O mạng.
- **Vì sao:** đĩa của máy tắc làm máy ảo đứng là **suy ra** từ một mẫu hàng đợi đĩa; chưa đo I/O bên trong máy ảo, chưa biết
  tiến trình nào ghi đĩa.

**Quãng đứng của §18.3 (đợt `e`, `f`) là loại khác và không tái hiện.** Ở đó số mẫu `pg_stat_activity` vẫn đủ (126 mẫu cho 33 s,
177 mẫu cho 48 s), tức PostgreSQL vẫn trả lời, còn ứng dụng không gửi lệnh nào. Trong năm đợt `B2`, từ lúc có khoá tới câu giá vốn
đầu tiên mất 1,8–2,2 s (đợt `g` máy bận: 5,1 s), so với 13,4 s và 15,2 s ở `e`, `f`. `B2` không đổi đoạn code này, nên việc không
gặp lại **không** phải bằng chứng `B2` đã sửa. **Chưa xác định được** cái gì chờ. Hai giả thuyết chưa đo: tiến trình khác giành CPU
(đợt `g` có hình dạng gần giống trước khoá: 15 s tới câu `RepPeriodCloses` đầu tiên, JIT 10,7 s nhưng CPU tiến trình chỉ 2,9 s);
chờ đọc trang từ đĩa.

**Ghi nhận thêm:**

- Trước khoá ở lượt 1 của `B2` dài chủ yếu do **chính câu quét số dư** (`PreLockBalanceMs` 13,7–31,2 s, lượt ấm 3,7–4,7 s khi máy
  rảnh). Không tính vào `NFR-013`, nhưng người bấm chốt kỳ phải chờ.
- Khoá Redis chốt kỳ nhả trước commit (`ReportAdminAppService.cs:248`): ở `j`, `k`, lệnh `DEL` đi trước lúc giao dịch ghi đang
  chờ nhận được khoá 3201 khoảng 260 ms (đồng hồ máy ảo và máy chủ chưa hiệu chỉnh). Các lượt đo chạy tuần tự và khoá 3201 giữ tới
  commit, nên điều này **không** liên quan tới quãng đứng.

### 20.5 Giới hạn

- Như §15.4. Mỗi điều kiện máy chỉ một tới hai đợt, chưa đủ để nói khoảng dao động của lượt lạnh.
- Máy đang dùng chung với phiên khác; chỉ đợt `g`, `h`, `i`, `j`, `k` có số đo tải theo thời gian, `B1` không có.
- Không đo lại `NFR-002`, không chạy `EXPLAIN`.
- Tệp số đo (`g`–`k`: `.log`, `.sys.csv`; `j`, `k`: `.tl1.tsv`…`.tl3.tsv`, `.redis.log`) ở `%TEMP%\n331`. Mã gắn đo
  `ZzTamN331ChanDoan.cs` không giữ lại.

## 21. Lát `6`: ba cổng đọc Sales, ChannelHub, thuế (`REP-003-arch` §6.3, §9.1)

Code ở commit `fe99330f`; `qa` áp ba tệp nháp của `be`, phản biện rồi bổ sung ca. Không sửa code sản phẩm, không migration.

### 21.1 Test

`A` = `Sales/Rep003AnhXaVaGhepHoanTests.cs`, `C` = `Reporting/Rep003CongLat6Tests.cs` (cả hai trong `test/eCommerce.Tests`),
`H` = `test/eCommerce.IntegrationTests/SalesOrderReturnHostTests.BaoCao.cs` (PostgreSQL thật, lấy cổng từ DI của Host).

| Yêu cầu | Tệp · tên |
|---|---|
| Ánh xạ huỷ, hoàn đủ hàng; vị từ "đơn đang huỷ/hoàn" đủ hàng | `A` · `Anh_xa_huy_*`, `Anh_xa_hoan_*`, `Don_dang_huy_hoan_*` |
| Dòng thứ hai mang giờ sớm hơn không đổi "dòng đầu"; cùng `CreationTime` thì `Id` nhỏ hơn | `C` · `Dong_thu_hai_*`, `Cung_CreationTime_*`; `H` · `REP003_L6_su_kien__dong_dau_*` |
| `GhepKetQuaHoan`: từ chối, một phần, hoàn nốt ở ba ngày (`D-729` ⑥ (iv)); lệch số lượng | `A` · `Tu_choi__*`, `Chi_xet_*`, `Lech_so_luong_*`; `H` · `REP003_L6_hoan_qua_cong__*` |
| Mất dòng lịch sử thì hai mốc trống, tìm thấy từ ngày gửi lệnh | `H` · `REP003_L6_hoan_qua_cong__*` |
| Tiền hoàn: nửa khoảng, mốc gốc hoặc mốc ghi, ghép riêng từng phiếu, lọc từng lần hoàn, kênh và shop của đơn | `C` · `Hoan_qua_cong__hai_phieu_*`, `Phieu_ung_vien__*`, `Hoan_tay__*`; `H` · `REP003_L6_hoan_tay_*` |
| Đầu vào sai ném trước mọi truy vấn; biên hợp lệ (1 và 1000 id, trang 1 và 5000, 1000 shop) | `C` · `Dau_vao_sai_*`, `Bien_hop_le_*` |
| Keyset: cùng mốc, nhiều mốc, `HasMore` ở trang vừa khít | `C` · `Trang_keyset_*`; `H` · `REP003_L6_su_kien__keyset_*` |
| Đối soát chỉ trục đối soát, không trùng; đơn thiếu lịch sử đếm một lần | `C` · `Doi_soat__*`, `Don_ket_thuc_*`, `Don_thieu_ca_*` |
| Hai tenant cùng có dữ liệu trong một cửa sổ, đủ năm phương thức của cổng đơn | `H` · `REP003_L6_hai_tenant__*` |
| Danh mục kênh/shop không trả token; thuế cùng luật với bộ đếm; shop và thuế cách ly tenant | `C` · `Danh_muc_*`, `Thue_*`; `H` · `REP003_L6_danh_muc_kenh_va_thue_*` |
| Resolve ba cổng từ Host; không phải app service | `H` · `REP003_L6_resolve_*`; `C` · `Cong_khong_phai_app_service__*` |

Ca `qa` thêm so với nháp: `Don_dang_huy_hoan_*`, `Bien_hop_le_*`, `Trang_keyset_nhieu_moc__*`, `Doi_soat__*`,
`Don_thieu_ca_*`, `Hoan_qua_cong__hai_phieu_*`, `Phieu_ung_vien__*`, `Hoan_tay__*` (unit), `hai_tenant` và vế thuế của tenant khác
(integration); ca shop thêm một shop không được hỏi.

### 21.2 Số đo (31/12/2026)

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0; 0 error; 7 warning (bằng §19.7) |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0; **6887/6887** (trước lát `6`: 6840) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~SalesOrderReturnHostTests\|FullyQualifiedName~HopDongHostTests"` | exit 0; 140/140, gồm 8 ca `REP003_L6_*` |

Cả bộ integration không chạy ở lát này.

### 21.3 Đột biến `NC-148` … `NC-189`

`tools/agents/negative-control.ps1`. **42/42 đỏ rồi xanh**; log đỏ có `[FAIL]` và 0 `error CS`. Dòng bằng chứng (tệp, dòng,
đột biến, lệnh) ở bảng "Negative control" cuối tệp. `NC-148`…`NC-160` là mười ba đột biến `be` đề xuất; `NC-161`…`NC-189` do
`qa` thêm.

| Nhóm luật | Mã |
|---|---|
| "Dòng đầu", ánh xạ huỷ/hoàn, keyset sự kiện | NC-148…152, 161…163, 170…172 |
| Tiền hoàn: ghép, mốc, nửa khoảng, phiếu ứng viên | NC-153, 154, 158…160, 175…180 |
| Đơn thiếu lịch sử, đối soát | NC-155, 173, 174 |
| Đầu vào sai và biên | NC-164…169 |
| Thuế, danh mục kênh/shop | NC-156, 157, 181…184 |
| Đăng ký DI | NC-185 |
| Lọc tenant (bỏ query filter) | NC-186…189 |

Hai đột biến lần đầu **không** làm đỏ, đã sửa ca rồi mới ghi bằng chứng:

- `NC-177` (biên phải của bộ lọc tiền hoàn thành `<=`): ca cũ đặt mốc đúng biên ở một phiếu mà câu SQL chọn ứng viên đã loại
  từ trước. Thêm ca `Phieu_ung_vien__*`: phiếu đã là ứng viên nhờ một lần hoàn khác.
- `NC-181` (`GetShopsAsync` trả mọi shop): kho giả chỉ có một shop. Thêm shop thứ hai.

### 21.4 Chưa phủ / nợ

- `D-729` ⑥ (i)(ii)(iii)(v) ở mức ô báo cáo (`TC-16`): lát `7b`. Lát `6` chỉ phủ phần cổng đọc.
- Cách ly tenant **chỉ có ca, không có đối chứng âm** ở: `GetRefundsAsync`, `GetShopsAsync`, tra thuế. Với tiền hoàn, bỏ filter
  ở riêng `OrdRefunds` bị câu đọc phiếu (vẫn lọc tenant) che, nên đột biến một chỗ là tương đương. `ChannelHub.Application`
  không tham chiếu EF Core nên không viết được đột biến bỏ filter.
- Câu tìm phiếu ứng viên quét `OrdReturnHistory` không có index (§7.2): chưa đo thời gian, chưa có ca cho log cảnh báo quá 10 s.
- `GetRefundsAsync` cần bên gọi mở UoW `RepeatableRead`: chưa có bên gọi, kiểm ở lát `7a`/`7b`.
- Biến thể đã xoá mềm thì SKU của nó được báo "chưa phân loại" (không còn đối tượng để tra); SRS không nói về ca này.

## 22. Lát `7a`: tính ô kênh `HieuSuatKenh` (`REP-003-arch` §5.5, §9.1; `D-739`, `D-747`…`D-750`)

`qa` áp sáu tệp nháp của `be`, phản biện theo cột test hàng `7a` rồi bổ sung ca. Ba tệp thay cả tệp chỉ mở danh sách cho
`BoGhiHieuSuatKenh`; điều kiện lọc theo ngày của `TC16` giữ nguyên. Không sửa code sản phẩm, không migration.

### 22.1 Test

`U` = `test/eCommerce.Tests/Reporting/Rep003KenhTests.cs`, `R` = `Reporting/RepVanHanhAppServiceTests.KenhR5.cs`,
`H` = `test/eCommerce.IntegrationTests/SalesOrderReturnHostTests.Kenh.cs` (PostgreSQL thật, bộ ghi và cổng từ DI của Host).

| Yêu cầu | Tệp · tên |
|---|---|
| `D-739` ⑥: ngày chưa tới ⇒ `0002`, 0 dòng lượt; `BanHang` không đổi (BR-REP-003-013) | `R` · `REP003_R5_*`; ca hôm nay: `REP003_R5_HieuSuatKenh_va_BanHang_rebuild_duoc_hom_nay` |
| `NgayDemSuKien` đủ năm hàng; ngày ghi theo giờ VN | `U` · `NgayDemSuKien_*` |
| `TC-15`, `31`, `32`, `49`: hai cột phí sàn, kênh web, grain ngày × kênh × shop, đơn thiếu phí (BR-REP-003-010) | `U` · `O_ngay__*`; `H` · `REP003_L7a_BanHang_roi_HieuSuatKenh__*` |
| `TC-17`, `38`, `33`: không làm tròn lại, giá vốn làm tròn ở dòng, LG1/LG2 | `U` · `TC38_TC17_*`, `TC33_*`, `Thieu_mot_dong_gia_von__*` |
| `TC-43`, `41` (ii), `50` (iii) (`D-720` ⑥ (iii)): cùng số với `REP-002` | `H` · `REP003_L7a_BanHang_roi_HieuSuatKenh__*`; `U` · `O_ngay__*`, `Ngay_cua_nhom_tien_*` |
| `TC-41` (i), `TC-16`: số đếm theo ngày sự kiện, tiền hàng theo ngày fact, tiền hoàn theo ngày có kết quả (BR-REP-003-011) | `U` · `Nhom_dem_*`, `TC16_tien_hoan_*`; `H` · `REP003_L7a_hai_nhom_hai_moc` |
| `TC-57`, `D-726` ⑥ (bảng `CodAmount` × trạng thái), `D-747` ⑥ (i), thiếu biểu thuế | `U` · `TC57_*` |
| Ô ngày đã chốt tính lại vẫn đếm sự kiện của ảnh chốt; ghi ngày đã chốt ⇒ `0011` (BR-REP-003-002) | `U` · `Ngay_da_chot__*`, `Ghi_ngay_da_chot__*` |
| Thay cả ô, ngày hết nguồn thì xoá; khoá ô trước khi đọc (BR-REP-003-003) | `U` · `O_ngay__*`, `Ngay_khong_con_nguon__*`, `Doc_nguon_sau_khi_giu_khoa_o` |
| `D-748` ⑥, `D-749` ⑥, `D-750` ⑥ (i)–(iii): đủ ba `lyDo`, không shop không lỗi, khôi phục ⇒ đúng tiền đúng shop | `U` · `Khoan_hoan_hong__*`, `Cong__*`, `Don_khong_co_shop__*`; `H` · `REP003_L7a_cong__*`, `REP003_L7a_bo_ghi__*` |
| UoW `RepeatableRead`: kết quả cổng commit xen giữa hai câu đọc ⇒ ô ghi được | `H` · `REP003_L7a_ket_qua_cong_commit_xen_giua__*`; `U` · `Doc_tien_hoan_mo_UoW_*` |
| Đúng một tệp của Reporting gọi `GetRefundsAsync` | `U` · `Chi_mot_tep_*` |
| Kênh sàn không có nhóm tiền ⇒ `SettlementPending` tắt; `AOV` 0,0005 / 2 = 0,0003; kênh lạ chỉ có số đếm hoặc tiền hoàn ⇒ `0001` | `U` · `Kenh_san_khong_co_nhom_tien__*`, `AOV_nua_don_vi_cuoi__*`, `Kenh_ngoai_danh_muc_*` |
| Phân trang sự kiện, lô 1000 đơn, đơn nhiều dòng, loại fact bán lẻ, đơn khác VND | `U` · `Su_kien_qua_mot_trang__*`, `Hon_1000_don_*`, `Don_nhieu_dong__*`, `Fact_ban_le_*`, `Don_khac_VND__*` |

Ca `qa` thêm so với nháp: `TC16_tien_hoan_*`, `Kenh_san_*`, `AOV_nua_don_vi_cuoi__*`, `Kenh_ngoai_danh_muc_*`,
`TC57_ngay_khong_co_bieu_thue__*`, `Doc_nguon_sau_*`, `Hon_1000_don_*`, `Don_nhieu_dong__*`, `Fact_ban_le_*` (unit);
`REP003_L7a_BanHang_roi_HieuSuatKenh__*`, `REP003_L7a_hai_nhom_hai_moc`, vế bộ ghi "không đọc được phiếu trả" (integration).

### 22.2 Số đo (31/12/2026)

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0; 0 error; 7 warning (bằng §21.2) |
| `dotnet test test/eCommerce.Tests --no-build` | exit 0; **6951/6951** (trước lát `7a`: 6887) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~SalesOrderReturnHostTests\|FullyQualifiedName~ReportingCongKyChotHostTests"` | exit 0; 308/308 |
| cùng lệnh, `--filter` `ReportingCongKyChotHttpTests`, `PostgreSqlWp33`, `InventoryStockLedgerReportHostTests`, `PostgreSqlWp26VanHanhTests` | exit 0; 45/45 |

Cả bộ integration không chạy ở lát này.

### 22.3 Đối chứng âm

Chạy trên commit `9c147b8c` bằng `tools/agents/negative-control.ps1`: `NC-190` … `NC-231`, **42/42 đỏ rồi xanh**; log đỏ
không có lỗi biên dịch. Sau mỗi lệnh `git status` của `modules`, `src`, `test` sạch. Dòng bằng chứng ở bảng "Negative control"
cuối tệp.

| Nhóm luật | Mã |
|---|---|
| UoW `RepeatableRead` (`NC-190` PostgreSQL thật, đỏ vì `0005` giả) | NC-190, 191 |
| Chỗ ném khoản hoàn hỏng và `lyDo` | NC-192…194 |
| Xếp ngày: ảnh chốt, giờ chốt, giờ VN | NC-195, 196, 218…220 |
| Đọc nguồn: lô đơn, trang sự kiện, fact `DonHang`, SKU thuế, cảnh báo khác VND | NC-197…201 |
| Bộ ghi: cổng kỳ chốt, thay cả ô, khoá ô | NC-202…205 |
| Công thức ô: cờ, `AOV`, COD, đếm thiếu phí, doanh thu ròng, hợp khoá ô, đơn mồ côi, LG2 | NC-206…217, 221, 231 |
| `D-739` | NC-222, 223 |
| `D-748`, `D-749`, `D-750`, `D-729` ở cổng Sales (unit) | NC-224…227 |
| `D-750`, `D-748`, `D-749` ở cổng Sales (PostgreSQL thật) | NC-228…230 |

Không đột biến nào không làm đỏ. `NC-214`…`216` lần gọi đầu bị công cụ từ chối vì `-Replace` rỗng (không ghi bằng chứng),
chạy lại với một dấu cách.

### 22.4 Chưa phủ / nợ

- Lát `7b`: `TC-16` (x), `TC-30`, `TC-41` (iii)(iv), `TC-42`, `TC-45`, `TC-47`, `TC-50` (i)(ii), `TC-57` phần đơn `Matched` sau và phân
  loại thuế sau khi tính ô, `D-749` ⑥ (iv), `D-750` ⑥ (iv).
- `TC-16`, đơn thiếu dòng lịch sử huỷ/hoàn: phải có log `Warning` và metric. `CountEndedWithoutHistoryAsync` chưa có bên gọi và
  hàng `7b` của `REP-003-arch` §9.1 chưa nhắc tên; `arch` giao lát.
- `TC-18` phần hoá đơn đã phát hành, `TC-43` (vi) (`GetSummaryAsync`), `TC-49` phần FE và tệp xuất: lát đọc, FE.
- `TC-57` thuế (iii): ô mà **mọi** SKU đều không có biến thể thì thiếu biểu thuế `VAT10` không ném, số vẫn bằng số SKU (không phải
  `0`). SRS §12 ghi "lượt lỗi" cho mọi ngày không có biểu thuế.

## 23. Lát `7b` nửa đầu: làn `L2` hiệu suất kênh (`REP-003-arch` §5.5, §9.1; `D-686`, `D-720`, `D-577`)

`qa` áp ba tệp nháp của `be` (commit `de9c8e96`), phản biện rồi bổ sung. Không sửa code sản phẩm, không migration.

### 23.1 Phản biện nháp

- Hai ca kỳ chốt của nháp đặt `OccurredAtUtc` của đơn huỷ bằng giờ ghi, tức ngày gốc nằm trong `K2`, không phải `K`. Sự kiện rơi vào
  hàng 2 của bảng §5.5, nên đột biến "không so mốc với `K2`" không làm ca nào đỏ. Đã sửa: ngày gốc trong `K`, mốc ghi sau giờ chốt `K`.
- Nháp không có ca nào qua cổng thật cho phần (a), (b), (e) và phần tiền hoàn của (c); không ca nào đỏ khi `DoWorkAsync` thôi gọi làn
  kênh (ca integration gọi thẳng `ChayLanKenhAsync`).

### 23.2 Test

`P` = `test/eCommerce.Tests/Reporting/Rep003TapNgayKenhTests.cs`, `W` = `Reporting/Rep003LanKenhTests.cs`,
`I` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.LanKenh.cs` (PostgreSQL thật).

| Yêu cầu | Tệp · tên |
|---|---|
| Tập `Ghi`/`ChiSo`, năm phần, ngày theo giờ VN (BR-REP-003-013) | `P` · `Phan_*`, `Hop_nam_phan__*`; `W` · `Phan_a__*`, `Phan_b__*`, `Phan_c__*`, `Chi_co_CodUnreconciled_*`, `Phan_e__*` |
| Bỏ ngày giống hệt; dữ liệu không đổi ⇒ 0 dòng lượt, mốc vẫn tiến | `P` · `Giong_het__*`, `Khac_*`, `O_dang_luu_co_phi_san_*`; `W` · `Du_lieu_khong_doi__*`; `I` · `L2_tren_Host_that__*` |
| Cửa sổ tính từ mốc đã đọc (BR-REP-003-014) | `W` · `Cua_so_tinh_tu_moc__*` |
| Ca kỳ chốt 3, 4 của §9.1; ngày `DaChot` không được bỏ ở bước tính thử (BR-REP-003-002) | `I` · `L2_ky_chot_3__*`, `L2_ky_chot_4__*`; `W` · `Hai_ky_ngan_*`, `Ngay_doi_thuoc_K2_*`, `Ngay_DaChot_trong_tap_ghi__*` |
| Lỗi dữ liệu (`0005`) ở lập tập và ở tính thử ⇒ một dòng `Failed`, mốc đứng | `W` · `Khoan_hoan_sai_du_lieu__*`, `Tinh_thu_nem_0005__*` |
| Công tắc tắt hoặc nhịp ≥ 15 ⇒ không chạy trong ngày, chạy ở `L1`; mặc định thì worker đêm không chạy | `P` · `Kenh_trong_ngay`, `Dinh_nghia_Setting_*`; `W` · `Cong_tac_*`; `I` · `L2_cong_tac_tenant_tat__*`, `L2_mac_dinh_trong_ngay__*` |
| Làn đêm: đã xong đêm nay, Host khác vừa xong, hạn khung trước pha 1 | `W` · `Ban_dem__*` |
| Khoá bận; gauge độ trễ của làn kênh ở cả hai worker | `W` · `Khoa_lan_dang_ban__*`, `Nhip_worker_tong_hop__*`; `ReportInventoryDailyWorkerTests` · `Gauge__worker_dem_*` |
| Nhịp đủ của worker chạy làn kênh sau `REP-002`; `REP-002` bỏ nhịp thì làn vẫn chạy | `I` · `L2_nhip_du_cua_worker__*`, `L2_luot_REP002_bo_vi_khoa__*` |

### 23.3 Số đo (31/12/2026, trước đối chứng âm, `modules/` sạch)

| Lệnh | Kết quả |
|---|---|
| `dotnet test test/eCommerce.Tests` | exit 0; **7020/7020** (trước: 6951) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter "FullyQualifiedName~ReportingCongKyChotHostTests\|FullyQualifiedName~SalesOrderReturnHostTests"` | exit 0; 315/315 (trước: 308) |

`ReportingAggregationWorker.DoWorkAsync` chỉ được gọi từ `ReportingCongKyChotHostTests` (integration) và `NhipDoTuoiTenantTests`
(unit); cả hai xanh. Cả bộ integration không chạy ở lát này.

### 23.4 Đối chứng âm

`NC-232` … `NC-268`, **37/37 đỏ rồi xanh**; log đỏ không có lỗi biên dịch. `NC-262` … `NC-268` chạy trên PostgreSQL thật.

`NC-232` … `NC-234` do `qa` chạy. `NC-235` … `NC-268` do phiên chính chạy tách rời trên worktree tạm ở commit `c62a3899`, vì lô
của `qa` vượt hạn 10 phút một lệnh: `NC-235` bị cắt giữa chừng, để lại đột biến ở `TapNgayKenh.cs:82`, phiên chính đã
`git restore` trước khi commit.

| Nhóm luật | Mã |
|---|---|
| Tập `Ghi`/`ChiSo`, ngày gốc theo giờ VN | NC-232…237 |
| So "ngày giống hệt" | NC-238…240 |
| Công tắc và nhịp | NC-241, 242, 250, 251 |
| Làn: bỏ ngày, mốc, cửa sổ, khung đêm, khoá, dòng lỗi | NC-243…249, 252, 253 |
| Đọc nguồn đủ năm phần | NC-254…259 |
| Gauge và nhịp worker | NC-260, 261 |
| PostgreSQL thật: nhịp worker, ca kỳ chốt 3 và 4, bỏ ngày giống hệt | NC-262…268 |

### 23.5 Chưa phủ / nợ

- Bộ lọc cửa sổ theo `MocHeThongUtc` trong `DocTapNgayKenh.LapAsync`: chỉ lộ với dữ liệu có giờ nghiệp vụ sau giờ ghi.
- Ca kỳ chốt 1, 2 của §9.1 và tập `ChiSo` do `L3` dùng: đã phủ ở §24.
- Lỗi ở bước tính thử: `arch` chốt ở §5.5 (v0.17), `be` đã sửa, ca ở §24. `NC-253` chạy lại thành `NC-253b` vì ca cũ
  `Tinh_thu_nem_0005__*` không còn đi qua nhánh ghi dòng `Failed` ở đầu nhịp.
- Không có endpoint HTTP mới ở nửa này nên không có probe HTTP.

## 24. Lát `7b` nửa sau: bộ so kênh, `R4`, `D-751`, tính thử gặp lỗi (`REP-003-arch` §5.5, §5.6, §9.1; `D-729`, `D-747`, `D-749`…`D-751`)

`qa` áp nháp của `be`, phản biện rồi bổ sung. Không sửa code sản phẩm, không migration, không đổi DTO API.

### 24.1 Phản biện nháp

| Điểm của nháp | Kết luận |
|---|---|
| Bỏ `InlineData(HieuSuatKenh)` ở `REP003_R3_*` | Đúng: phép chiếu này đã có bộ so. Bù ca dương `REP003_doi_chieu_chi_dinh_HieuSuatKenh__o_thua_ra_lech` |
| `RebuildAsync` và ca `D717_*` dựng ô kênh trước khi chốt | Đúng hành vi: SRS §3 `R4`, `REP-003-arch` §5.6 (kỳ chưa có số `REP-003` thì `0014`). Thêm ca PostgreSQL `R4_ky_chua_co_o_kenh__*` chứng minh chặn rồi mở đúng do ô kênh |
| `L3_tren_Host_that__*` chỉ lọc lượt `TonKhoNgay` | Thêm: không có phép chiếu lạ, mỗi phép chiếu nhiều nhất một lượt sau hai nhịp |
| Ca unit "mất đơn" của khoản hoàn: đơn đó có fact trong ngày | `0005` đến từ nhóm tiền, không chứng được đường hoàn. Đổi sang đơn không có fact, kiểm thêm `lyDo` |
| `D751_i_ii` khẳng định "ô không đếm đơn đó" bằng `Assert.All` | Đúng cả khi không có ô. Đổi thành kiểm đúng ô của ngày tạo |
| `CotSua` thiếu 10 cột của bộ so | Thêm hai số đếm thiếu phí, doanh thu gộp, giảm giá, thuế, `Aov`, hai lãi gộp, `CostMissing`, `SettlementPending` |
| Ca kỳ chốt 2 (PostgreSQL) không có rào giao dịch | Viết lại: dòng huỷ được chèn trong giao dịch còn mở lúc `ClosePeriodAsync` chạy, commit sau |
| `D-747`, `D-726` (2) trên PostgreSQL sửa thẳng cột của ô | Viết lại: đối soát COD và phân loại thuế SKU thật; tính lại ra nhãn khác, chốt vẫn được |
| `D-751` chỉ có unit | Thêm ca (i)(ii) trên Host thật: metric, `Warning`, ô, 0 dòng lệch |

### 24.2 Test

`B` = `test/eCommerce.Tests/Reporting/Rep003LanKenhTests.BoSo.cs`, `V` = `Reporting/RepVanHanhAppServiceTests.DoiChieuTonNgay.cs`,
`K` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.BoSoKenh.cs`, `S` = `SalesOrderReturnHostTests.Kenh.cs`
(`K`, `S` chạy trên PostgreSQL thật).

| Yêu cầu | Tệp · tên |
|---|---|
| Tính thử gặp lỗi: lỗi dữ liệu thì ngày trước vẫn ghi, lỗi khác thì 0 ngày (BR-REP-003-013) | `B` · `Tinh_thu_BusinessException__*`, `Tinh_thu_loi_khong_phai_BusinessException__*` |
| Bộ so: hôm nay không so; ô đúng thì khớp; từng cột lệch đúng loại và khoá; Σ kênh so ô doanh thu; thiếu ô, thừa ô (BR-REP-003-008) | `B` · `BoSo_*`; `V` · `REP003_doi_chieu_chi_dinh_*` |
| Đổi nhãn COD, thuế sau khi tính ô ⇒ 0 lệch, chốt được (`TC-57`, `D-747` ⑥) | `B` · `COD_doi_soat_va_phan_loai_thue_*`; `K` · `R7b_doi_soat_COD_va_phan_loai_thue_*` |
| `R4` và công tắc; chốt kỳ cần ô kênh (BR-REP-003-002) | `V` · `TC46_*`; `K` · `R4_ky_chua_co_o_kenh__*` |
| Ca kỳ chốt 1, 2 của §9.1 | `B` · `Ky_chot_1__*`, `Ky_chot_2__*`; `K` · `L3_ky_chot_1__*`, `L3_ky_chot_2__*` |
| Khoản hoàn không đọc được ⇒ `0005`, không chốt; tắt công tắc thì chốt; làn vẫn ném (`D-749` ⑥ (iv), `D-750` ⑥ (iv)) | `B` · `BoSo_khoan_hoan_*`; `K` · `R7b_khoan_hoan_khong_doc_duoc__*` |
| `D-751` ⑥ (i)–(iv) và cửa sổ đếm (BR-REP-003-011); (v) do `RepVanHanhTests` đếm `eCommerceMetricNames.All` | `B` · `D751_*`; `K` · `D751_tren_Host_that__*` |
| `D-729` ⑥ (i)–(v), `TC-16` (BR-REP-003-011) | `B` · `D729_*`; `S` · `REP003_L7b_hoan_qua_cong__*` |

### 24.3 Số đo (31/12/2026, trước khi commit)

| Lệnh | Kết quả |
|---|---|
| `dotnet test test/eCommerce.Tests` | exit 0; **7066/7066** (trước: 7020) |
| `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ReportingCongKyChotHostTests\|FullyQualifiedName~SalesOrderReturnHostTests"` | exit 0; **323/323** (trước: 315) |

Cả bộ integration không chạy ở lát này.

### 24.4 Đối chứng âm

`NC-269` … `NC-296` và `NC-253b`, **29/29 đỏ rồi xanh**; log đỏ không có lỗi biên dịch. `NC-296` chạy trên PostgreSQL thật, các mã
còn lại là unit.

Phiên chính chạy tách rời trên commit `a274db8e`, sau khi code sản phẩm đã commit (`negative-control.ps1` từ chối tệp chưa commit),
bằng script `n333-qa2/nc.ps1` ở thư mục tạm; log `n333-qa2/nc.log`. Dòng bằng chứng nằm ở bảng "Negative control" cuối tệp.

| Nhóm luật | Mã |
|---|---|
| Tính thử và bỏ ngày | NC-269…272 |
| Bộ so: `ChiSo`, `ThuocAnhChot`, nhãn, cột, vế trống, Σ kênh, thiếu và thừa ô, hôm nay, `0005`, phí ship | NC-273…287 |
| `R4` và công tắc | NC-288, 289 |
| `D-751` | NC-290…294 |
| Mốc của hoàn qua cổng (`D-729`) | NC-295 |
| PostgreSQL thật: ca kỳ chốt 2 | NC-296 |
| Chạy lại `NC-253` | NC-253b |

### 24.5 Chưa phủ / nợ

- `TC-58` (iii), `TC-50` (i), `TC-47`, `TC-42` (iii)(iv)(vi), `TC-41` (iii)(iv) phần kênh và `TC-30` phần nhãn trên API: đã có ca,
  xem §33 (`N339`).
- `D-751` (iii)(iv) và `D-729` (ii)(iv) mới có unit với cổng `Sales` thật trên repository giả.
- Ca kỳ chốt 1 trên PostgreSQL không có đơn "đã hoàn hàng"; cột `ReturnedOrders` của ca này chỉ có ở unit.
- NFR-013 chưa đo lại với phép so thêm (lát `8`).

## 25. Lát `8`: vòng quay `VongQuay` (`REP-003-arch` §5.4, §5.6, §9.1; `D-723`, `D-724`, `D-728`, `D-746`, `D-752`, `D-753`)

Hai lượt của `qa` (N334): lượt 1 ca unit (commit `4565204e`), lượt 2 ca PostgreSQL thật và script đối chứng âm. Không sửa code sản
phẩm, không migration, không đổi DTO API. Đo lại `NFR-013` không thuộc lượt này.

### 25.1 Test

`T` = `test/eCommerce.Tests/Reporting/Rep003VongQuayTests.cs`, `G` = `Rep003VongQuayGhiSoTests.cs`, `L` = `Rep003VongQuayLanTests.cs`,
`K8` = `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.VongQuay.cs` (Host thật, PostgreSQL thật, mỗi ca một
tenant mới, ngày cố định).

| Yêu cầu | Unit | PostgreSQL thật (`K8`) |
|---|---|---|
| Công thức, làm tròn, phân loại, ngưỡng Setting (`TC-13`, `TC-25`, `TC-28`, `D-752` (1); BR-REP-003-007, 009, 013) | `T` · `TC28_*`, `D576_*`, `D752_i_*`, `D752_3_*`, `D752_setting_*`, `TC13_*`, `TC25_*`; `G` · `D752_bo_ghi_*`, `D752_Setting_sai__*` | qua `D752_ii_iv_*`, `D753_i_ii_v_vi_*` |
| Ô theo `PeriodEnd`, chỉ kỳ đã hết, kỳ chốt (`TC-54` (i)–(v), `D-723` ⑥; BR-REP-003-002, 003) | `T` · `D723_*`, `BR002_*`; `G` · `TC54_*`, `D723_*`; `L` · `D723_*` | `TC54_i_*`, `TC54_ii_iii_*`, `TC54_iv_*`, `TC54_v_*` (tháng và quý cùng lệch ⇒ hai dòng lệch) |
| Bộ so, `MovementClass`, đổi Setting (`D-752` ⑥ (i)–(iv) = `TC-54` (vi)–(viii); BR-REP-003-008) | `G` · `BR008_*`, `BR009_D728_*`, `D752_ii_*`, `D752_iii_*`, `D723_dong_thua_*` | `D752_ii_iv_*`, `D752_iii_*` |
| Ảnh tồn bắt đầu giữa kỳ (`D-753` ⑥ (i)–(vi) = `TC-54` (ix)–(xiv); BR-REP-003-009) | `T` · `D753_*`, `D576_2_*`; `G` · `D753_*` | `D753_i_ii_v_vi_*` (cả hai biến thể của (i)), `D753_iii_*`, `D753_iv_*` |
| Đơn trống kho (`TC-55`, `D-724` ⑥) | `T`, `G` · `TC55_*` | `TC55_D724_*` (đơn online thật, không kho) |
| Giá vốn duyệt muộn, đủ chuỗi rebuild (`D-728` ⑥ (i)) | `G` · `D728_i_*` | `D728_i_gia_von_*` |
| Cổng ghi `ICongGhiVongQuay` (§5.3) | — | `Lat8_cong_ghi_vong_quay__*`: đọc lại bằng EF đủ cột kể cả `null`, `CacCot` bằng model, ngoài giao dịch ném, tenant khác ném |
| Làn đêm, worker, công tắc, khoá, khung giờ (BR-REP-003-014) | `L`; `ReportInventoryDailyWorkerTests` · `VongQuay_*`; `RepVanHanhAppServiceTests` · `REP003_R5_*`, `TC46_*` | `TC54_iv_*` |
| Pool đầy lúc chốt kỳ (`D-746` ⑥; `Maximum Pool Size = 3`) **(thay bởi `8c`, §36)** | — | `D746_pool_day_*`: chốt ba ngày ⇒ `TimeoutException` từ tác vụ đọc trước, không `DaChot`; nhả tải, gọi lại ⇒ chốt được |

Ghi nhận khi viết ca `D728_i_gia_von_*`: giá trị đầu kỳ của vòng quay lấy từ ảnh ngày `PeriodStart − 1`. Chỉ tính lại ảnh từ
`PeriodStart` sau khi duyệt giá vốn thì vòng quay vẫn `CostMissing`, đối chiếu khớp và chốt được. Đúng §5.4, không phải lỗi; ca tính
lại từ `PeriodStart − 1`.

### 25.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet test test/eCommerce.Tests` (lượt 1; lượt 2 không đổi ca unit) | exit 0; **7183/7183** (trước lát: 7066) |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Reporting` | exit 0; **223/223** (trước: 208) |

Cả bộ integration không chạy ở lát này. Lượt 2 thêm 15 ca PostgreSQL (`K8`).

### 25.3 Đối chứng âm (`NC-297` … `NC-353`)

Script `tools/probe-n334-nc.ps1` (không đặt ở `artifacts/`: hook chặn vai `qa` ghi vùng đó). Phiên chính chạy tách rời
`pwsh -File tools/probe-n334-nc.ps1 -Tu NC-298`; tổng kết ở `artifacts/agents/tu-dong/n334-nc.log`, mã thoát ở `n334-nc.exit`.
`NC-297` … `NC-341` là unit, `NC-342` … `NC-353` chạy trên PostgreSQL thật. `-Kiem`: 57/57 chuỗi đột biến xuất hiện đúng một lần;
mọi bộ lọc ca khớp ít nhất một test. Dòng bằng chứng do `negative-control.ps1` ghi vào bảng "Negative control" cuối tệp.

| Mã | Đột biến | Ca phải đỏ | Kết quả |
|---|---|---|---|
| NC-297 | `TinhVongQuay`: ngưỡng `Fast` `<=` thành `<` | `Rep003VongQuayTests.D752_i_*` | đỏ rồi xanh (chạy thử script) |
| NC-298 | `TinhVongQuay`: ngưỡng `Moving` `<=` thành `<` | `Rep003VongQuayTests.D752_i_*` | đỏ rồi xanh |
| NC-299 | `TinhVongQuay`: ngưỡng `Slow` `<=` thành `<` | `Rep003VongQuayTests.D752_i_*` | đỏ rồi xanh |
| NC-300 | `TinhVongQuay`: bỏ nhánh `Dead` theo số lượng | `Rep003VongQuayTests.D576_4_*` | đỏ rồi xanh |
| NC-301 | `TinhVongQuay`: số lượng `0` không còn cho giá trị `0` | `Rep003VongQuayTests.TC28_iv_*` | đỏ rồi xanh |
| NC-302 | `TinhVongQuay`: công thức vòng quay mất hệ số 2 | `Rep003VongQuayTests.TC28_i_*` | đỏ rồi xanh |
| NC-303 | `TinhVongQuay`: cắt thay vì làm tròn ngày tồn | `Rep003VongQuayTests.TC28_vii_*` | đỏ rồi xanh |
| NC-304 | `TinhVongQuay`: giá vốn vẫn ghi khi thiếu giá trị | `Rep003VongQuayTests.TC13_D576_3_*` | đỏ rồi xanh |
| NC-305 | `TinhVongQuay`: bỏ qua dòng bán trống kho | `Rep003VongQuayTests.TC55_D724_*` | đỏ rồi xanh |
| NC-306 | `TinhVongQuay`: thiếu ảnh cuối kỳ không còn là thiếu | `Rep003VongQuayTests.D576_thieu_anh_cuoi_ky*` | đỏ rồi xanh |
| NC-307 | `TinhVongQuay`: bỏ cờ đầu kỳ chưa biết | `Rep003VongQuayTests.D753_*` | đỏ rồi xanh |
| NC-308 | `KyVongQuay`: sai tháng cuối quý | `Rep003VongQuayTests.BR002_D723_*` | đỏ rồi xanh |
| NC-309 | `TapNgayVongQuay`: nhận kỳ kết thúc hôm nay | `Rep003VongQuayTests.D723_4_*` | đỏ rồi xanh |
| NC-310 | `TapNgayVongQuay`: ngày đổi chạm kỳ đang chạy | `Rep003VongQuayTests.D723_4_*` | đỏ rồi xanh |
| NC-311 | `TapNgayVongQuay`: ảnh ngày `Tu − 1` không chạm kỳ | `Rep003VongQuayTests.D723_anh_ton_vua_ghi_*` | đỏ rồi xanh |
| NC-312 | `TapNgayVongQuay`: không bỏ ô của kỳ đã chốt | `Rep003VongQuayTests.D723_1_*` | đỏ rồi xanh |
| NC-313 | `ReportingSettingDefinitionProvider`: nhận ngưỡng không tăng dần | `Rep003VongQuayTests.D752_setting_*` | đỏ rồi xanh |
| NC-314 | `DocVongQuay`: bỏ điều kiện "đúng ngày F" | `Rep003VongQuayGhiSoTests.D753_ii_*` | đỏ rồi xanh |
| NC-315 | `DocVongQuay`: bỏ điều kiện sổ cái | `Rep003VongQuayGhiSoTests.D753_iii_*` | đỏ rồi xanh |
| NC-316 | `DocVongQuay`: F = `PeriodStart` bị coi là giữa kỳ | `Rep003VongQuayGhiSoTests.D753_iv_F_bang_*` | đỏ rồi xanh |
| NC-317 | `DocVongQuay`: bỏ điều kiện "không có ảnh trước kỳ" | `Rep003VongQuayGhiSoTests.D753_iv_tenant_*` | đỏ rồi xanh |
| NC-318 | `DocVongQuay`: mốc "trước F" tính theo giờ UTC | `Rep003VongQuayGhiSoTests.D753_i_moi_*` | đỏ rồi xanh |
| NC-319 | `DocVongQuay`: bỏ vế "tồn đầu ngày F khác 0" | `Rep003VongQuayGhiSoTests.D753_i_ban_*` | đỏ rồi xanh |
| NC-320 | `DocVongQuay`: số dư đầu lấy sai ảnh | `Rep003VongQuayGhiSoTests.D576_2_so_du_*` | đỏ rồi xanh |
| NC-321 | `BoGhiVongQuay`: xoá ô theo `PeriodStart` | `Rep003VongQuayGhiSoTests.TC54_i_*` | đỏ rồi xanh |
| NC-322 | `BoGhiVongQuay`: bộ ghi không chặn kỳ đã chốt | `Rep003VongQuayGhiSoTests.TC54_ii_*` | đỏ rồi xanh |
| NC-323 | `BoGhiVongQuay`: bỏ khoá ô | `Rep003VongQuayGhiSoTests.TC54_ii_*` | đỏ rồi xanh |
| NC-324 | `BoSoVongQuay`: luôn so `MovementClass` | `Rep003VongQuayGhiSoTests.D752_ii_*` | đỏ rồi xanh |
| NC-325 | `BoSoVongQuay`: bỏ hẳn phép so `MovementClass` | `Rep003VongQuayGhiSoTests.D752_iii_*` | đỏ rồi xanh |
| NC-326 | `BoSoVongQuay`: thiếu dòng không còn là lệch | `Rep003VongQuayGhiSoTests.TC54_v_*` | đỏ rồi xanh |
| NC-327 | `BoSoVongQuay`: bỏ dòng thừa | `Rep003VongQuayGhiSoTests.D723_dong_thua_*` | đỏ rồi xanh |
| NC-328 | `BoSoVongQuay`: so cả ngày hôm nay | `Rep003VongQuayGhiSoTests.D723_4_*` | đỏ rồi xanh |
| NC-329 | `BoSoVongQuay`: `FactKey` mất tiền tố loại kỳ | `Rep003VongQuayGhiSoTests.BR008_D752_iv_*` | đỏ rồi xanh |
| NC-330 | `BoSoVongQuay`: không so `DaysOfInventory` | `Rep003VongQuayGhiSoTests.BR008_D752_iv_*` | đỏ rồi xanh |
| NC-331 | `BoSoVongQuay`: một vế trống coi là khớp | `Rep003VongQuayGhiSoTests.BR009_D728_*` | đỏ rồi xanh |
| NC-332 | `LanVongQuay`: không chờ ảnh tồn đêm nay | `Rep003VongQuayLanTests.D740_anh_ton_*` | đỏ rồi xanh |
| NC-333 | `LanVongQuay`: không tính kỳ thiếu dòng | `Rep003VongQuayLanTests.D723_lan_dau_*` | đỏ rồi xanh |
| NC-334 | `LanVongQuay`: tính quá `CheckpointDate` | `Rep003VongQuayLanTests.D723_chi_tinh_toi_checkpoint_*` | đỏ rồi xanh |
| NC-335 | `LanVongQuay`: bỏ qua lượt rebuild ảnh tồn | `Rep003VongQuayLanTests.D723_anh_ton_vua_ghi_*` | đỏ rồi xanh |
| NC-336 | `LanVongQuay`: giá vốn đổi không chạm kỳ | `Rep003VongQuayLanTests.D723_o_doanh_thu_*` | đỏ rồi xanh |
| NC-337 | `LanVongQuay`: mốc tiến khi lượt lỗi | `Rep003VongQuayLanTests.Ghi_loi__*` | đỏ rồi xanh |
| NC-338 | `LanVongQuay`: chạy ngoài khung giờ | `Rep003VongQuayLanTests.D740_het_khung_*` | đỏ rồi xanh |
| NC-339 | `ReportInventoryDailyWorker`: worker không gọi làn vòng quay | `ReportInventoryDailyWorkerTests.VongQuay_chay_sau_anh_ton_*` | đỏ rồi xanh |
| NC-340 | `DoiChieuBaoCaoService`: danh sách đối chiếu mặc định thiếu `VongQuay` | `RepVanHanhAppServiceTests.TC46_doi_chieu_khong_chi_dinh__*` | đỏ rồi xanh |
| NC-341 | `ReportAdminAppService`: rebuild `VongQuay` tới hôm nay được nhận | `RepVanHanhAppServiceTests.REP003_R5_rebuild_toi_hom_nay_*` | đỏ rồi xanh |
| NC-342 | `BoGhiVongQuay`: xoá ô theo `PeriodStart` | `K8.TC54_i_D723_*` | đỏ rồi xanh |
| NC-343 | `DoiChieuBaoCaoService`: chốt kỳ không so `VongQuay` | `K8.TC54_ii_iii_*` | đỏ rồi xanh |
| NC-344 | `BoSoVongQuay`: luôn so `MovementClass` | `K8.D752_ii_iv_*` | đỏ rồi xanh |
| NC-345 | `BoSoVongQuay`: bỏ hẳn phép so `MovementClass` | `K8.D752_iii_*` | đỏ rồi xanh |
| NC-346 | `TinhVongQuay`: bỏ cờ `D-753` | `K8.D753_i_ii_v_vi_*` | đỏ rồi xanh |
| NC-347 | `DocVongQuay`: bỏ điều kiện "đúng ngày F" | `K8.D753_i_ii_v_vi_*` | đỏ rồi xanh |
| NC-348 | `DocVongQuay`: bỏ điều kiện sổ cái | `K8.D753_iii_*` | đỏ rồi xanh |
| NC-349 | `TinhVongQuay`: bỏ qua dòng bán trống kho | `K8.TC55_D724_*` | đỏ rồi xanh |
| NC-350 | `CongGhiVongQuay`: cổng ghi sai cột `DaysOfInventory` | `K8.Lat8_cong_ghi_vong_quay__doc_lai_*` | đỏ rồi xanh |
| NC-351 | `CongGhiVongQuay`: `CacCot` thiếu `TenantId` | `K8.Lat8_cong_ghi_vong_quay__doc_lai_*` | đỏ rồi xanh |
| NC-352 | `ChenLo`: cổng ghi nhận dòng tenant khác | `K8.Lat8_cong_ghi_vong_quay__ngoai_giao_dich_*` | đỏ rồi xanh |
| NC-353 **(thay bởi `8c`, §36)** | `DoiChieuBaoCaoService`: chốt kỳ không đọc trước (pool đầy vẫn chốt) | `K8.D746_pool_day_*` | đỏ rồi xanh |

### 25.4 Chưa phủ / nợ

- Đối chứng âm `NC-297` … `NC-353`: đã chạy xong 18:37 ngày 31/12/2026, 57/57 đỏ (exit 1) rồi xanh (exit 0), 0 lỗi biên dịch, mã sản phẩm sạch (`artifacts/agents/tu-dong/n334-nc.log`).
- `TC-54` (iv) phần API `200` rỗng và câu trên màn; `TC-55` phần `FactLinesWithoutWarehouse`, nhãn màn và tệp xuất: lát `9a`, `F1`.
- Đo lại `NFR-013` đủ ba phép chiếu, có và không có B2 (`REP-003-arch` §11): đã đo ở §26 (`N335`), **không đạt**.
- Ca "rebuild ảnh tồn tháng trước rồi chốt ⇒ đêm sau tính lại tuần vắt hai tháng" mới ở unit (`L` · `D723_1_anh_ton_*`).
- Các ca còn nợ của lát `7b` (§24.5) không đổi.

## 26. Đo lại `NFR-013` đủ ba phép chiếu, `B2` xen kẽ bản tuần tự (`N335`, 31/12/2026, commit `99e8a829`, ca tạm không commit)

**Kết luận:** `NFR-013` **không đạt**. Lớn nhất **192,5 s** (lượt 5, `B2`), ngưỡng 30 s; bốn lượt có tải ngoài khoảng 10 % vẫn
163,9 tới 167,4 s. Cả sáu lượt, giao dịch ghi chờ khoá 3201 đều nhận `eCommerce:Lock:0001`. Ba bộ so của `REP-003` cộng lại đã
38,6 tới 52,6 s. `B2` và bản tuần tự **không khác nhau đo được** ở `DurationMs`. Số này đo với dữ liệu bán do `qa` chọn (§26.1);
SRS không cho cỡ dữ liệu bán. Không sửa code, không nới ngưỡng; theo `REP-003-arch` §11 phải gọi `DEC`.

### 26.1 Lệnh, cấu hình, dữ liệu

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
pwsh -File "$TEMP/n335/r.ps1" -Dot m -N 50000 -ThuTu B2,TT,B2,TT,B2,TT -ChoToiDa 300
```

`r.ps1` chạy `dotnet test test/eCommerce.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~ZzTam_do_N335"`,
kèm `tai.ps1` ghi tải máy mỗi 3–4 giây. Exit 0, `Passed: 1, Total: 1`, 49 phút. Ca chỉ ghi số đo, nên `Passed` không có nghĩa là
đạt `NFR`. Máy, PostgreSQL (`17.12`, `shared_buffers` 128 MB, `work_mem` 4 MB, `fsync`, `synchronous_commit`, `full_page_writes`
đều `off`), `Release`, workstation GC như §12.1.

Dữ liệu (một tenant, DB 3.766 MB):

| Phần | Đã gieo |
|---|---|
| Nền như §15.1 | 5.000.000 bút toán, 50.000 SKU một kho, 100.000 dòng giá vốn (đổi giá 16/03) |
| Kỳ chốt | **01–31/03/2026** (thay 10/2026) để kỳ kết thúc đúng quý, bộ so vòng quay phải gộp cả quý |
| Ảnh tồn | 31/12/2025 tới 31/03/2026: **4.550.000 dòng** |
| Đơn online | 2.400 đơn/ngày × 3 dòng, mỗi đơn một vận đơn đã giao cùng ngày: 74.400 đơn, 223.200 dòng; 4 kênh, shop trống hoặc 2 shop mỗi kênh |
| Hoá đơn quầy có kho | 800 hoá đơn/ngày × 3 dòng: 24.800 hoá đơn, 74.400 dòng |
| Fact bán | 297.600 dòng (9.600/ngày, bằng số bút toán bán mỗi ngày của bộ nền) |
| Rebuild trước khi chốt | `BanHang` chỉ ngày 01/03; `HieuSuatKenh`, `VongQuay` cả tháng (372 ô kênh; 5 kỳ tuần, 1 tháng, 1 quý, mỗi kỳ 50.000 dòng) |

Khác cách đo cũ, phải tính khi đọc số:

- Fact và ô gộp ngày 02–31/03 **chép bằng SQL** từ kết quả sản phẩm của ngày 01/03 (đổi chứng từ, dòng, SKU, ngày, giá vốn),
  vì rebuild `BanHang` cả tháng qua sản phẩm quá chậm. Cả sáu lượt `DaChot`, 0 dòng lệch. `RptDim*` chỉ có của ngày 01/03.
- Không có đơn huỷ, hoàn, tiền hoàn, danh mục sản phẩm (mọi SKU là chưa phân loại thuế).
- Ca tạm bọc năm `IBoSoO` để đo riêng từng bộ so. Bản tuần tự (`TT`) dựng `BoSoTonKhoNgay` không có `IServiceScopeFactory`; đã
  kiểm `_docTruocDen`: `B2` bật, `TT` tắt. Cần một dòng tạm trong `LoyaltyHostFixture` (đã hoàn lại). Không sửa code sản phẩm.
- Rebuild chạy sau khi gieo, nên lượt 1 không "lạnh" như §12, §15. Chỉ một đợt, thứ tự `B2` trước; chưa chạy đợt đảo thứ tự.

### 26.2 Số đo từng lượt (đợt `m`, 22:06–22:28)

Đơn vị ms. Sáu lượt đều `BalanceRescanned = False`. "Tải ngoài" là CPU trung bình lúc giữ khoá của tiến trình không thuộc lượt đo
(trừ thêm `System`, bộ lấy mẫu và `WmiPrvSE`).

| Lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | `PreLockBalanceMs` | Giao dịch ghi chờ khoá 3201 | GC trong khoá | Tải ngoài |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 `B2` | 166.326 | 34 | 4.050 | 4.171 | 2.658 | 155.413 | 4.716 | 30.080, `Lock:0001` | 15.832 | 10 % |
| 2 `TT` | 165.808 | 2 | 8.720 | 3.339 | 3.114 | 150.633 | 4.178 | 30.006, `Lock:0001` | 15.951 | 10 % |
| 3 `B2` | 163.862 | 2 | 2.552 | 4.622 | 2.683 | 154.003 | 7.879 | 30.032, `Lock:0001` | 16.706 | 11 % |
| 4 `TT` | 167.369 | 1 | 9.235 | 4.185 | 3.526 | 150.422 | 4.972 | 30.006, `Lock:0001` | 15.762 | 9 % |
| 5 `B2` | **192.469** | 1 | 3.437 | 4.062 | 3.742 | 181.227 | 8.214 | 30.050, `Lock:0001` | 22.826 | 28 % |
| 6 `TT` | 191.557 | 1 | 9.340 | 4.340 | 3.566 | 174.310 | 4.031 | 30.028, `Lock:0001` | 20.406 | 27 % |

**Luật loại đợt `D-745` (6):** tải ngoài trung bình cả đợt khoảng 16 % (≤ 20 %) nên đợt `m` không bị loại. Riêng lượt 5, 6 trên
20 % (chủ yếu `chrome`); bỏ hai lượt này thì lớn nhất 167,4 s, kết luận không đổi.

**Tách theo bộ so** (giây):

| Lượt | `TonKhoNgay` | `VongQuay` | `HieuSuatKenh` | Cộng ba | `BanHang` | Sau bộ so cuối tới commit |
|---|---|---|---|---|---|---|
| 1 `B2` | 17,0 | 13,7 | 7,9 | 38,6 | 51,1 | 76,1 |
| 2 `TT` | 20,7 | 13,5 | 7,6 | 41,8 | 48,4 | 75,3 |
| 3 `B2` | 16,5 | 15,2 | 8,7 | 40,3 | 48,1 | 74,9 |
| 4 `TT` | 21,9 | 13,9 | 8,2 | 44,0 | 47,9 | 75,1 |
| 5 `B2` | 21,2 | 20,5 | 8,3 | 50,0 | 54,5 | 87,4 |
| 6 `TT` | 22,8 | 21,5 | 8,3 | 52,6 | 56,6 | 82,0 |

**Phần quý của bộ so vòng quay** (ngày 31/03, giây). "Tháng", "quý" là từ lúc gửi câu gộp ảnh tồn của kỳ đó tới câu kế tiếp của
bước sau, nên gồm cả câu đọc ảnh đầu kỳ, câu gộp fact và phần tính:

| Lượt | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Cả ngày 31/03 | 6,2 | 6,3 | 6,7 | 6,4 | 8,2 | 11,5 |
| Phần tháng | 2,1 | 2,8 | 2,4 | 2,1 | 2,7 | 2,6 |
| Phần quý | 3,6 | 3,0 | 3,7 | 3,8 | 4,5 | 7,7 |

Năm ngày cuối tuần còn lại (01, 08, 15, 22, 29/03) mỗi ngày 1,4 tới 4,0 s.

**`EXPLAIN (ANALYZE, BUFFERS)`, chạy sau sáu lượt, hai lần:**

- Câu giá vốn một lô 2.000 SKU: 2,1 và 2,3 ms (`IX_PrcCostPrices_TenantId_Sku_EffectiveFrom`, 4.000 dòng). `CostMs` 3,3–4,6 s nằm
  ở ứng dụng.
- Câu gộp ảnh tồn của vòng quay: tháng 1,19 và 1,38 s; quý **2,26 và 2,58 s**. Cả hai sắp xếp và gộp tràn đĩa (`work_mem` 4 MB).

### 26.3 So `B2` với bản tuần tự

| | `B2` (1, 3, 5) | Tuần tự (2, 4, 6) |
|---|---|---|
| `DurationMs` trung bình | 174,2 s | 174,9 s |
| `DurationMs` lớn nhất | 192,5 s | 191,6 s |
| Bộ so `TonKhoNgay` trung bình | 18,3 s | 21,8 s |

`B2` bớt 1,6 tới 5,4 s ở bộ so `TonKhoNgay` theo từng cặp liền nhau (trung bình 3,5 s), gần §20.3. Ở `DurationMs` ba cặp chênh
−0,5, +3,5, −0,9 s, tức bị nhiễu của phần còn lại che.

### 26.4 Chỗ mất thời gian

**Đo được:**

- Cuối lượt so, change tracker giữ **620.435 entity**: `RptFactSalesLine` 223.200, `OrderLine` 223.200, `Order` 74.400,
  `RetailBillLine` 74.400, `RetailBill` 24.800, `RptChannelDailyPerformance` 372.
- Từ bộ so cuối tới commit mất 74,9 tới 87,4 s; không câu lệnh DB nào đáng kể trong quãng đó (lâu nhất vài chục ms).
- GC dừng trong khoá 15,8 tới 22,8 s; đỉnh bộ nhớ tiến trình 2.740 MB (cả đợt).

**Suy ra, chưa kiểm:** quãng trước commit là xử lý change tracker lúc lưu; entity nguồn bị theo dõi là do bộ so `BanHang` (đường
đọc nguồn của `TongHopBaoCaoService`). Ba bộ so `REP-003` chạy chung tiến trình nên cũng chịu GC này; chưa đo chúng khi không có
dữ liệu bán. Vì vậy số 38,6–52,6 s của ba bộ so **không** so thẳng được với 22,8 s của §20.

### 26.5 Đợt không dùng làm số, và phần còn thiếu

- **Đợt dừng tay sau một lượt** (bắt đầu 20:41, cùng dữ liệu): tải ngoài 54,7 % (bộ test của dự án khác, `qa` không dừng) nên bị
  loại theo `D-745` (6). Lượt 1 `B2`: `DurationMs` 247.451, `BalanceMs` 46, `MovementMs` 10.394, `CostMs` 7.424, `ReadModelMs` 4.291,
  `PreLockBalanceMs` 11.566, ghi chờ 31.152 ms `Lock:0001`, GC 32.662; `TonKhoNgay` 36,9 s, `VongQuay` 26,3 s, `HieuSuatKenh`
  12,7 s, `BanHang` 66,5 s. Dừng để thêm đo mốc và change tracker.
- **Đợt bỏ trước đó** (19:42): rebuild `BanHang` cả tháng qua sản phẩm mới được 4 ngày sau khoảng 17 phút khi máy bận, dừng tay;
  chưa có lượt chốt nào. Phần này liên quan `REP-003-arch` §10 K10, chưa đo riêng.
- **Chưa đo:** đợt đảo thứ tự (`TT` trước); cỡ dữ liệu bán nhỏ hơn (chưa biết từ cỡ nào thì đạt); không có dữ liệu bán; lần đo
  trước release của `D-745` (7).
- Số đo và ca tạm giữ ở `%TEMP%\n335` (`m.log`, `m.sys.csv`, `m1-bo-do.*`, `r.ps1`, `tai.ps1`, `ZzTamDoN335Tests.cs`).

## 27. Lát `8b`: đối chiếu và chốt kỳ đọc không theo dõi entity (`D-754` ⑥, `N335`, 31/12/2026, mã `be` chưa commit trên `16810bb6`)

| `D-754` ⑥ | Ca | Tầng |
|---|---|---|
| (i) `BR-008` | `ReportingCongKyChotHostTests.D754_i_…`: một ngày có đơn online và hoá đơn quầy, đủ dòng ở cả bảy bảng; đối chiếu `BanHang` rồi `HieuSuatKenh` trong một UoW, đọc change tracker trước khi hoàn tất: **0** entity của bảy kiểu | PostgreSQL thật |
| (ii) `BR-008`, `BR-002` | `ReportingCongKyChotHostTests.D754_ii_…`: sau trọn `ClosePeriodAsync` (kỳ `DaChot`) cũng **0** | PostgreSQL thật |
| (iii) | `RepBatBienTests.TC02_TC76_…`: biểu thức quét bắt thêm `IReadOnlyRepository`, `IBasicRepository`; danh sách tệp được phép giữ nguyên | unit |
| (iv) | Các ca đối chiếu và ghi ô đang có: không sửa khẳng định | unit xanh; bộ integration đầy đủ `ORCH` chạy sau |

**Đối chứng âm** (`tools/probe-n335-nc.ps1`; `negative-control.ps1` từ chối tệp chưa commit nên script tự giữ byte gốc và trả lại):

| Mã | Đột biến | Đỏ (lỗi thấy) | Trả lại |
|---|---|---|---|
| NC-354 | `TongHopBaoCaoService`: ctor `OrderLine` về `IRepository` | (i), `OrderLine=2` | xanh |
| NC-355 | `BoSoBanHang`: `agg` về `IRepository` | (i), `RptAggDailySales=2` | xanh |
| NC-356 | `ReportAdminAppService`: `agg` về `IRepository` | (ii), `RptAggDailySales=2` | xanh |
| NC-357 | `BoSoHieuSuatKenh`: `o` về `IRepository` | (i), `RptChannelDailyPerformance=1` | xanh |
| NC-358 | `BoNapDon.NapUngVienAsync`: câu chiếu fact về `GetListAsync(...).Select` | (i), `RptFactSalesLine=2` | xanh |
| NC-359 | Thêm tệp lạ đọc `IReadOnlyRepository<Order, Guid>` | `TC02_TC76`, `ZzNcDocDonLa.cs` | xanh |

Cả 6 ca đỏ do khẳng định, không do lỗi biên dịch; `git diff -- modules src shared` trước và sau lô giống hệt nhau.
`dotnet test test/eCommerce.Tests`: 7183 đạt, 0 đỏ. Chưa chạy: cả bộ integration; NFR-013 chưa đo lại.

## 28. Đo `NFR-013` sau lát `8b` theo `D-754` (4) (`N336`, 01/01/2027, `4718b773`, mã lát `8b` `94e7133d`, ca tạm không commit)

**Kết luận:**

| Phép đo (cùng một lần gieo) | Số lớn nhất | Ngưỡng | Kết quả |
|---|---|---|---|
| (A) `NFR-013`, bộ §26.1 có dữ liệu bán | **80,5 s** | 30 s | **Không đạt** (ba lượt 73,6–80,5 s) |
| (B) `NFR-013`, cùng nền, không có dữ liệu bán | **34,2 s** | 30 s | **Không đạt** theo số lớn nhất, nhưng số này đo lúc máy có tải ngoài 32 %; lượt duy nhất tải ngoài dưới 20 % là 26,3 s (§28.3) |
| (C) `EXPLAIN` câu dấu vân, tổng năm bảng, lần chậm hơn | **1,39 s** | 10 s | **Đạt** điều kiện (1) của `REP-003-arch` §5.7.4 |

A và B không cùng dưới 30 s, nên điều kiện bỏ `8c` ở `REP-003-arch` §5.7.3 **không** thoả. Riêng A đã đủ kết luận này, không phụ
thuộc số của B.

### 28.1 Lệnh, cấu hình, dữ liệu

```bash
dotnet build test/eCommerce.IntegrationTests -c Release
pwsh -File "$TEMP/n336/r.ps1" -Dot m -N 50000 -ChoToiDa 300   # mặc định B2,B2,B2 cho bộ A rồi bộ B
python "$TEMP/n336/tonghop.py" m.log m.sys.csv                # chạy trong $TEMP/n336
```

Exit 0, khoảng 41 phút (01:27–02:08). Ca chỉ ghi số đo, nên xanh không có nghĩa là đạt `NFR`. Máy, PostgreSQL (`17.12`,
`shared_buffers` 128 MB, `work_mem` 4 MB, `fsync`, `synchronous_commit`, `full_page_writes` đều `off`), `Release`, workstation GC
như §26.1. Chỉ bản sản phẩm (có `B2`, `docTruoc=BAT` cả sáu lượt); mỗi bộ ba lượt `ClosePeriodAsync` 01–31/03/2026, mở lại kỳ
giữa các lượt; trước mỗi lượt chờ tải ngoài dưới 18 %, tối đa 300 s.

- **Bộ A:** dữ liệu đúng §26.1 (5.000.000 bút toán, 4.550.000 dòng ảnh tồn, 100.000 dòng giá vốn, 74.400 đơn, 24.800 hoá đơn
  quầy, 297.600 fact, 372 ô kênh, 350.000 dòng vòng quay; DB 3.770 MB).
- **Bộ B:** sau khi đo A và C, `TRUNCATE … CASCADE` các bảng đơn, dòng đơn, vận đơn, hoá đơn quầy và dòng, `RptFactSalesLines`,
  `RptAggDailySales`, `RptChannelDailyPerformance`, `RptInventoryTurnover`; rebuild lại `BanHang` ngày 01/03, `HieuSuatKenh` và
  `VongQuay` cả tháng; `VACUUM ANALYZE`, `CHECKPOINT`. Còn lại 5.000.000 bút toán, 4.550.000 dòng ảnh tồn, 100.000 dòng giá vốn,
  350.000 dòng vòng quay; 0 đơn, hoá đơn, fact, ô gộp, ô kênh; DB 3.508 MB. Sổ cái và ảnh tồn **giữ nguyên**, gồm cả bút toán
  loại bán: "không có dữ liệu bán" ở đây là không có chứng từ bán và read model bán.
- Ca tạm sửa từ ca của §26 (thêm bước đo dấu vân và bước bỏ dữ liệu bán, bỏ hai `EXPLAIN` cũ); một dòng tạm trong
  `LoyaltyHostFixture`. Cả hai đã gỡ, đã build lại `Release`. Không sửa code sản phẩm. Số đo và ca tạm ở `%TEMP%\n336`.

### 28.2 Số đo từng lượt

Đơn vị ms. Sáu lượt đều `DaChot`, `BalanceRescanned = False`; sau sáu lượt 0 dòng lệch. "Tải ngoài" tính như §26.2.

| Lượt | `DurationMs` | `BalanceMs` | `MovementMs` | `CostMs` | `ReadModelMs` | Ngoài bốn phần | `PreLockBalanceMs` | Giao dịch ghi chờ khoá 3201 | GC trong khoá | Tải ngoài |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 `A` | **80.518** | 51 | 4.324 | 4.258 | 2.791 | 69.094 | 4.624 | 30.198, `Lock:0001` | 9.220 | 18 % |
| 2 `A` | 73.608 | 2 | 2.895 | 3.835 | 2.345 | 64.531 | 3.763 | 30.025, `Lock:0001` | 8.322 | 8 % |
| 3 `A` | 73.817 | 1 | 2.494 | 3.615 | 2.308 | 65.399 | 3.709 | 30.005, `Lock:0001` | 8.200 | 16 % |
| 4 `B` | 32.192 | 1 | 3.534 | 3.776 | 2.893 | 21.988 | 5.504 | 30.021, `Lock:0001` | 6.788 | 34 % |
| 5 `B` | 26.306 | 2 | 3.026 | 3.687 | 2.188 | 17.403 | 3.737 | 26.279, được khoá | 5.863 | 11 % |
| 6 `B` | **34.234** | 1 | 3.599 | 4.469 | 2.741 | 23.424 | 5.179 | 30.005, `Lock:0001` | 7.458 | 32 % |

**Theo bộ so** (giây), và số entity trong change tracker lúc so xong:

| Lượt | `TonKhoNgay` | `VongQuay` | `HieuSuatKenh` | Cộng ba | `BanHang` | Sau bộ so cuối tới commit | Entity đang theo dõi |
|---|---|---|---|---|---|---|---|
| 1 `A` | 18,2 | 15,8 | 8,3 | 42,3 | 37,5 | 0,17 | 1 (`RepPeriodClose`) |
| 2 `A` | 15,6 | 13,1 | 7,8 | 36,4 | 36,9 | 0,05 | 1 |
| 3 `A` | 14,4 | 14,3 | 8,1 | 36,7 | 36,8 | 0,05 | 1 |
| 4 `B` | 16,5 | 14,6 | 0,6 | 31,7 | 0,2 | 0,02 | 1 |
| 5 `B` | 14,8 | 10,6 | 0,5 | 25,9 | 0,2 | 0,02 | 1 |
| 6 `B` | 17,8 | 15,2 | 0,6 | 33,6 | 0,2 | 0,02 | 1 |

So với ba lượt `B2` của §26.2 (hai đợt khác lần gieo, tải máy khác): `DurationMs` 163,9–192,5 s xuống 73,6–80,5 s; entity đang
theo dõi 620.435 xuống 1; quãng sau bộ so cuối tới commit 74,9–87,4 s xuống dưới 0,2 s; đỉnh bộ nhớ tiến trình cả đợt 2.740 MB
xuống 810 MB. Không có dữ liệu bán thì riêng ba bộ so `REP-003` đã 25,9–33,6 s, sát hoặc quá ngưỡng.

### 28.3 Tải máy và luật loại đợt `D-745` (6)

Tải ngoài trung bình trong lúc giữ khoá của **cả đợt** (sáu lượt, tính theo số mẫu) là khoảng 18 % (≤ 20 %), nên đợt không bị loại
và số lớn nhất được tính. Tính riêng từng bộ: A khoảng 14 %, B khoảng **27 %**. Lượt 4 và 6 có tiến trình `pwsh` không thuộc lượt đo
chiếm 18–22 % CPU; sau đợt thấy trên máy đang chạy bộ test của dự án khác, `qa` không dừng và không xác định được đó có đúng là
tiến trình lúc đo. Lượt 4, 5 đã chờ hết 300 s mà tải chưa xuống. Vì vậy số 34,2 s của B là số bất lợi: muốn biết B có thật sự trên
30 s khi máy rảnh thì phải đo lại B.

### 28.4 `EXPLAIN (ANALYZE, BUFFERS)` câu dấu vân (`REP-003-arch` §5.7.4)

Chạy sau ba lượt A, trên dữ liệu A, `TenantId` tường minh, khoảng **31/12/2025 tới 31/03/2026** (cả quý và ngày trước đó);
`RptInventoryTurnover` lọc theo `PeriodEnd`. Mỗi lần chạy lần lượt năm câu.

| Bảng | Dòng trong khoảng | Lần 1 | Lần 2 | Kế hoạch |
|---|---|---|---|---|
| `RptInventoryDailySnapshots` | 4.550.000 | 1.005 ms | 1.137 ms | `Parallel Seq Scan`, 2 worker, `shared read` 88.322 block ở lần 2 |
| `RptFactSalesLines` | 297.600 | 155 ms | 100 ms | `Parallel Seq Scan`, 2 worker |
| `RptAggDailySales` | 62 | dưới 1 ms | dưới 1 ms | `Seq Scan` |
| `RptChannelDailyPerformance` | 372 | dưới 1 ms | dưới 1 ms | `Seq Scan` |
| `RptInventoryTurnover` | 350.000 | 128 ms | 153 ms | `Parallel Seq Scan`, 2 worker |
| **Tổng `Execution Time`** | | **1,29 s** | **1,39 s** | Lập kế hoạch 5 ms và 1 ms; đo phía client 1,31 s và 1,40 s |

Cache đã ấm (ba lượt chốt vừa đọc cùng bảng); `shared read` là đọc từ cache của hệ điều hành hoặc đĩa, chưa tách. Chưa đo lúc cache
lạnh và lúc có ghi đồng thời.

### 28.5 Chưa đo

- Bộ B trên máy rảnh cả ba lượt.
- Câu dấu vân lúc cache lạnh; thời gian của phương án C khi ghép đủ (chưa có code `8c`).
- Bản tuần tự (lần này không thuộc hai lần đo của `D-745` (7)); lần đo trước release trên máy giống production vẫn còn nợ.
- Trong 36,8–37,5 s của bộ so `BanHang` còn lại ở A, chưa tách DB và ứng dụng.
- Lượt này không chạy `dotnet test test/eCommerce.Tests` và cả bộ integration.

## 29. Lát `9a`: API tồn kho luân chuyển (`REP-003` §6; `D-757`, `D-758`, `D-759`, `D-724`; `N336`, 01/01/2027, mã `4a71a4cb`)

Số đo: unit `test/eCommerce.Tests` **7183 → 7199** (+16), 0 đỏ. Integration: **+20 ca** (10 `Fact`, 9 hàng `Theory` trong `ReportingCongKyChotHostTests.TonKhoDoc.cs`, 1 ca HTTP trong `ReportingCongKyChotHttpTests.TonKho.cs`), xanh khi chạy lọc trên PostgreSQL thật; **chưa chạy cả bộ integration** (ORCH chạy). Unit ở `Rep003TonKhoDocAppServiceTests.cs`.

| BR / TC / quyết định | Ca | Tầng |
|---|---|---|
| BR-001, TC-01, TC-03 | `TC01_TC03_app_service_chi_doc_read_model__khong_ghi`; TC-02 giữ ở `RepBatBienTests` (quét cả module) | Unit (reflection + quét) |
| BR-012, TC-12 | `TC12_hai_tenant__A_khong_thay_dong_co_va_so_dem_cua_B__nam_route` (dòng, `TotalCount`, số đếm Unclassified và dòng trống kho, cờ lệch, `0018`) | Integration |
| BR-009, TC-14, `D-759` (2) | `TC14_ma_loi_…0018`; `D759_TC14_BatBuocCoGiaVon__…` | Unit + Integration |
| BR-013, TC-19, `D-723` (4) | `TC19_ky_rong__…`; `D723_4_ky_dang_chay__…` | Integration |
| BR-013, TC-20 | `TC20_ky_tuong_lai__…` (4 route), `TC20_ton_theo_ngay__khoang_sai__ma_loi` (6 hàng: tương lai, `From > To`, 401 ngày ⇒ `0003`, nhiều ngày không SKU) | Unit; `400` qua HTTP ở ca TC-44 |
| TC-40 | `TC40_ky_da_chot_o_thieu_cot_phi__…` (hai cờ phí, `ReadModelBeforeChannelReport` ở vòng quay và tồn theo ngày) | Integration |
| TC-44, `D-575` (2), `D-757` ⑥ (iv)(v) | `TC44_D757_quyen_o_ca_app_service_lan_controller__…`, `TC44_controller_dung_5_route…`, `TC44_DTO_…`; `TC44_D757_ton_kho_qua_HTTP__401_403_200_ca_nam_route__…` | Unit + HTTP |
| `D-757` ⑥ (i)(ii)(iii) | `D757_i_iii_…`, `D757_ii_…` | Integration |
| `D-758` ⑥ (i)…(vi) | `D758_HasOpenMismatch__…` (9 hàng: thêm ngày `PeriodEnd`, ngày sau kỳ, `BanHang`) | Integration |
| `D-724` (3), ⑥ phần nhãn | `D724_dem_dong_ban_trong_kho_cua_SKU_trong_ky__bon_route` | Integration |
| BR-007 (số tiền chép nguyên, thiếu là trống), BR-013 (`CoveredDays`) | `Vong_quay__loc_sku_kho_phan_loai_phan_trang__…`, `Ton_theo_ngay__…` | Integration |

`HTTP STATUS` đã đo (Kestrel + OpenIddict): ẩn danh `401` cả 5 route; chỉ `Reports`, chỉ `InventoryTurnover`, hoặc thiếu `InventoryTurnover` ⇒ `403` cả 5; `Reports` + `InventoryTurnover` ⇒ `200` ba route không tiền, `403` hai route tiền; đủ ba quyền và `admin` ⇒ `200`; kỳ tương lai, `maxResultCount=501`, `movementClass=99`, tồn theo ngày nhiều ngày không SKU ⇒ `400`.

Giới hạn, ghi rõ:

- Xuất tệp (TC-12 "kể cả export"), nhãn và nút ở UI (TC-40 "nhãn PRC-001", `D-724` ⑥) chưa có ở lát `9a`; API chỉ trả cờ và `FactLinesWithoutWarehouse`.
- `D-759` ⑥ "B thiếu chỉ vì đơn trống kho": đường đọc chỉ xét cờ `CostMissing`; bên tính đặt cờ đã khoá ở `TC55_D724_…` (§25).
- TC-20 "`TenantId` rỗng": không có mã riêng (`D-575` (1) E8); đường host đi qua ca HTTP.
- Ở `D-757` (1), trên PostgreSQL `DESC` đã đặt `NULL` lên đầu, nên bỏ hẳn khoá `OrderByDescending(… == null)` không đổi kết quả; đối chứng âm là đẩy dòng trống xuống cuối (NC-360).
- NC-369, NC-370: gỡ quyền ở một lớp chỉ ca reflection bắt được, vì lớp kia vẫn chặn HTTP.
- NC-372, NC-373: ca đỏ vì lượt gọi đi qua được guard và chạm repo `null` của ca unit (sai kiểu ngoại lệ).
- 14 log đỏ (NC-360…NC-373): 0 lỗi biên dịch; `git status` sau cùng không còn thay đổi ở `modules/**`, `src/**`.

## 30. Lát `9b`: API hiệu suất kênh (`REP-003` §6; `D-760`, `D-761`, `D-575` (2), `D-731`; `N337`, 01/01/2027, mã `fff04038`)

Số đo: unit `test/eCommerce.Tests` **7199 → 7235** (+36), 0 đỏ. Integration: **+22 ca** (11 `Fact` và 10 hàng `Theory` trong `ReportingCongKyChotHostTests.KenhDoc.cs`, 1 ca HTTP trong `ReportingCongKyChotHttpTests.Kenh.cs`); chạy lọc `FullyQualifiedName~ReportingCongKyChot` trên PostgreSQL thật **241/241**, 0 bỏ qua; **chưa chạy cả bộ integration** (ORCH chạy). Unit ở `Rep003KenhDocTests.cs`.

| BR / TC / quyết định | Ca | Tầng |
|---|---|---|
| BR-001, TC-01, TC-03 | `TC01_TC03_app_service_kenh_chi_doc_read_model__khong_ghi` | Unit (reflection + quét) |
| BR-012, TC-12 | `TC12_kenh__hai_tenant__A_khong_thay_o_co_va_co_lech_cua_B` | Integration |
| BR-013, TC-20 | `TC20_khoang_sai__ca_sau_method__ma_loi` (4 hàng × 6 method: tương lai, `From > To`, 401 ngày ⇒ `0003`); `400` + `0002`/`0003` qua HTTP cả 6 route | Unit + HTTP |
| BR-009, TC-39 (i)(v), TC-43 (vi), `D-760` ⑥ (iii) | `TC39_v_mot_o_CostMissing__…`, `TC39_i_khong_cho_nao_doi_so_trong_thanh_0`, `TC39_v_TC43_vi_mot_ngay_thieu_gia_von__…` (`summary/margin`, `trend/margin`, `summary`) | Unit + Integration |
| BR-011, BR-013, TC-59 phần số (`D-731`) | `TC59_ngay_khong_co_khoan_hoan_la_0__…` (đơn, phiếu hoàn, fact và ô qua đường tổng hợp thật) | Integration |
| BR-013, TC-42 (v) | `D761_ii_TC42_v_…` | Integration |
| TC-44, `D-575` (2), `D-760` ⑥ (i)(ii) | `TC44_D760_quyen_…` (6 hàng), `TC44_D760_controller_…`, `TC44_D760_ii_DTO_…` (quét cả kiểu lồng); `TC44_D760_kenh_qua_HTTP__…` | Unit + HTTP |
| `D-760` ⑥ (iv)(v) | `D760_iv_…` (hàm thuần và hai route), `D760_v_co_canh_bao__…` | Unit + Integration |
| `D-761` ⑥ (i)…(vii) | `D761_co_ReadModelBeforeChannelReport` (9 hàng), `D761_hai_ky_chot__…`, `D761_i_…`, `ii`, `iii_iv`, `v`, `vi`, `vii` | Unit + Integration |
| `D-760`, `REP-003` §6.1 cờ lệch | `D760_HasOpenMismatch_…` (8 hàng: hai biên, ngoài khoảng, dòng đã đóng, ba phép chiếu khác, bộ lọc kênh và shop không khớp) | Integration |
| §6.1 gộp, AOV, phí sàn, xu hướng | `Khong_co_o__…`, `Moi_cot_cong_dung_cot_cua_no`, `AOV_…`, `Phi_san__…`, `TheoKy__…` | Unit |
| Lọc kênh và shop, phân trang, tên shop, chép nguyên số, cờ phí, độ mới | `Kenh__loc_kenh_shop_phan_trang__…`, `Kenh_co_doc__…` | Integration |

`HTTP STATUS` đã đo (Kestrel + OpenIddict): ẩn danh `401` cả 6 route; chỉ `Reports`, chỉ `ChannelPerformance`, thiếu `ChannelPerformance` hoặc thiếu `Reports` ⇒ `403` cả 6; `Reports` + `ChannelPerformance` ⇒ `200` ba route không lãi gộp, `403` ba route `margin`; đủ ba quyền và `admin` ⇒ `200`; `POST`/`PUT`/`DELETE` ⇒ `405` cả 6; ngày tương lai, `tuNgay > denNgay`, quá 400 ngày, `maxResultCount=501`, `skipCount=-1`, `donVi=99` ⇒ `400`.

Giới hạn, ghi rõ:

- NC-374, NC-375: gỡ quyền ở một lớp chỉ ca reflection bắt được, vì lớp kia vẫn chặn HTTP (như NC-369, NC-370).
- NC-389: ca đỏ vì ngày mai đi qua được guard và chạm repo `null` của ca unit (sai kiểu ngoại lệ).
- Ca HTTP gieo ô với `RevenueOrderCount = 0`: Host chạy cả worker, và ô có đơn doanh thu mà không có ô `DonHang` bị làn kênh tính lại rồi xoá (`D-720` (3)).
- Chưa phủ ở lát này: xuất tệp và nhãn UI của TC-39, TC-59 (chưa có ở API); `IsIntraday = false`; `LatestRunStatus` bỏ qua lượt đối chiếu (chưa có ca riêng).
- 21 log đỏ (NC-374…NC-394): 0 lỗi biên dịch, đỏ ở phép `Assert`; `git status` sau cùng không còn thay đổi ở `modules/**`, `src/**`.

## 31. Lát `9c`: tuổi tồn (`REP-003` §6.1; `D-725`, `D-762`; `N338`, 01/01/2027; mã `be` `c4ba083f`, ca test `910d5df9`)

Số đo: unit `test/eCommerce.Tests` **7235 → 7295** (+60), 0 đỏ, 0 bỏ qua, 1 phút 3 giây. Trước khi sửa ca, hai ca lát `9a` đỏ vì có route thứ sáu (7233/7235). Integration: **+21 ca** trong `ReportingCongKyChotHostTests.TuoiTon.cs`, và ca HTTP sẵn có thêm route `aging`; chạy lọc `FullyQualifiedName~ReportingCongKyChot` trên PostgreSQL thật **262/262**, 0 bỏ qua, 21,2 phút; **chưa chạy cả bộ integration**. Đối chứng âm: `NC-395`…`NC-419`, **25/25** đỏ rồi xanh (§31.1). Đo tốc độ: §31.2, **request không lọc ở ca xấu nhất vượt 30 giây**. `EXPLAIN`: §31.3.

Ký hiệu: `P` = `Rep003TuoiTonTests` (hàm thuần), `A` = `Rep003TuoiTonAppServiceTests` (repo giả), `I` = `ReportingCongKyChotHostTests.TuoiTon` (PostgreSQL).

| BR / TC / quyết định | Ca | Tầng |
|---|---|---|
| BR-REP-003-013, TC-56 (i) | `P` · `Tinh__lay_tu_nhom_gan_nhat__*`; `A` · `TC56_i_*`; `I` · `TC56_i_iii_iv_*` | Unit + Integration |
| TC-56 (ii), `D-762` (5): biên 0, 30/31, 60/61, 90/91, 180/181 | `P` · `Moc__*`; `A` · `TC56_ii_bien_nhom_tuoi` (9 hàng), `TC56_ii_chin_muc_*`; `I` · `TC56_ii_moi_mep_nhom_mot_SKU__*` (thêm ngày đầu lịch sử), `TC56_ii_chin_muc_mot_SKU__*` (2 hàng) | Unit + Integration |
| Nhập = mua + chuyển đến + khách trả, đủ năm nhóm | `I` · `TC56_ba_cot_nhap__o_ca_nam_nhom` | Integration |
| TC-56 (iii), `D-762` (6) chia theo từng (kho, SKU) | `A` · `TC56_iii_*`; `I` · `TC56_i_iii_iv_*` | Unit + Integration |
| TC-56 (iv), `D-762` (4) chuỗi ngày liền | `A` · `TC56_iv_*` (2 hàng), `D762_4_hai_khoang_trong__*`; `I` · `D762_4_lich_su_dai__*`, `D762_6_lich_su_ngan__*` | Unit + Integration |
| TC-56 (v) trùng trừ từng ngày | `P` · `Tinh__trung_voi_tru_tung_ngay__2000_bo_ngau_nhien`; `I` · `TC56_v_*` (hai kho chung 8 SKU, 261 ngày, 8 kiểu lọc) | Unit + Integration |
| `D-762` (6) hơn 2000 cặp còn dư, hai kho (vòng lô đã bỏ theo `D-763`) | `I` · `D762_6_hon_2000_cap_con_du__doc_du_moi_cap_va_moi_kho` (2001 SKU và kho thứ hai) | Integration |
| TC-56 (xi), `D-763` ⑥ (i): số câu đọc ảnh tồn không phụ thuộc số cặp (§32.1) | `I` · `TC56_xi_so_cau_doc_anh_ton__1_cap_con_du_bang_2001_SKU_hai_kho` | Integration |
| TC-56 (xii), `D-763` ⑥ (ii): nhập chỉ trên 180 ngày (§32.1) | `I` · `TC56_xii_chi_nhap_tu_tuoi_181__ton_nho_hon_luong_nhap__chi_o_nhom_tren_180` | Integration |
| TC-56 (vi)(vii), `D-762` (1)(4) | `A` · `TC56_vi_*`, `TC56_vii_*`, `D762_1_khong_chon_ngay__*` (2 hàng, biên nửa đêm giờ VN); `I` · `TC56_vi_*`; HTTP `400` cho ngày tương lai | Unit + Integration + HTTP |
| TC-56 (viii), `HasOpenMismatch` | `A` · `TC56_viii_HasOpenMismatch__*` (8 hàng), `D762_3_*` (2 hàng); `I` · `TC56_viii_HasOpenMismatch__PostgreSQL` (7 hàng) | Unit + Integration |
| TC-56 (viii), `ReadModelBeforeChannelReport` (docreview vòng 12 #1), `LatestRunStatus` | `A` · `TC56_viii_ReadModelBeforeChannelReport` (3 hàng), `TC56_viii_ky_chot_phu_ngay_truoc_*`; `I` · `TC56_viii_ReadModelBeforeChannelReport__va_LatestRunStatus` | Unit + Integration |
| TC-56 (x) cặp mẫu thiếu dòng | `A` · `TC56_x_*`; `I` · `TC56_x_*` (kỳ chốt thật ngay sau D0) | Unit + Integration |
| Lọc kho, SKU (cắt khoảng trắng) | `A` · `D762_1_loc_kho_va_SKU_*`; `I` · `D762_1_loc_kho_va_SKU__PostgreSQL` | Unit + Integration |
| BR-REP-003-012, TC-12, TC-56 (ix) | `I` · `TC56_ix_hai_tenant__*` | Integration |
| TC-44, TC-56 (ix): quyền, không có giá vốn | `Rep003TonKhoDocAppServiceTests` · `TC44_D757_*` (thêm hàng `aging`), `TC44_controller_dung_6_route__*`, `TC44_DTO_*` (4 method); `TC44_D757_ton_kho_qua_HTTP__*` | Unit + HTTP |
| BR-REP-003-001, đọc một ảnh dữ liệu | `TC01_TC03_app_service_chi_doc_read_model__khong_ghi` (as-built); `A` · `D762_6_moi_cau_doc_trong_MOT_giao_dich_RepeatableRead` | Unit |

`HTTP STATUS` route `aging` (Kestrel + OpenIddict): ẩn danh `401`; chỉ `Reports`, chỉ `InventoryTurnover`, hoặc `Reports` + `GrossMargin` ⇒ `403`; `Reports` + `InventoryTurnover`, đủ ba quyền, `admin` ⇒ `200`; ngày `2999-01-01` ⇒ `400`.

### 31.1 Đối chứng âm (`NC-395`…`NC-419`)

ORCH chạy cả lô ngày 01/01/2027: 25/25 đạt, exit 0, 45 phút, mã `910d5df9`, commit bằng chứng `047fb230` (từng dòng ở bảng "Negative control" cuối tệp). Script lô là tệp tạm, đã xoá. Đột biến trên `InventoryTurnoverReportAppService.cs` trừ khi ghi khác (số dòng theo `c4ba083f`):

| Đột biến | Chỗ | Ca đỏ |
|---|---|---|
| Cộng mọi cặp rồi mới chia nhóm | `:338-346` | `TC56_iii_*` (NC-395) |
| Bỏ bước tìm chuỗi ngày liền | `:199` | `TC56_iv_*` (NC-396) |
| `>=` thành `>` ở `tu30`, `tu60`, `tu90`, `tuGan`; `<` thành `<=` | `:295-306` | `TC56_ii_*` (NC-397…403) |
| `>= tuNgay` thành `>`; `<= truocDo` thành `<`; bỏ `>= tuNgay` | `:328` | `TC56_ii_bien_nhom_tuoi` (NC-404), `I` `TC56_ii_moi_mep_*` (NC-405), `I` `D762_4_lich_su_dai__*` (NC-406) |
| Dồn phần dư vào trên 180 ngày | `TinhTuoiTon.cs:61` | `Tinh__lay_tu_*` (NC-407) |
| Bỏ hỏi lại cả tenant khi cặp mẫu thiếu dòng | `:245` | `TC56_x_*` (NC-408) |
| `ReadModelBeforeChannelReport` luôn `false` (docreview #1); xét cả khi có ảnh | `:203` | `TC56_viii_ReadModelBeforeChannelReport*` (NC-409, 410) |
| Bỏ một cột khỏi câu cộng nhập hoặc khỏi điều kiện "có nhập" | `:263`, `:301-306` | `I` `TC56_ba_cot_nhap__*` (NC-411…413) |
| Bỏ lọc kho ở câu đọc thứ ba; chỉ chạy lô đầu | `:323-328` | `D762_1_loc_kho_*` (NC-414), `I` `D762_6_hon_2000_*` (NC-415) |
| `HasOpenMismatch`: `>= tuNgay` thành `>`; bỏ lọc `TonKhoNgay` | `:209-210` | `TC56_viii_HasOpenMismatch*` (NC-416, 417) |
| Gỡ `[Authorize]` ở method hoặc action `aging` | app service, controller | `TC44_D757_*` (NC-418, 419) |

### 31.2 Đo `GET aging` (`REP-003-arch` §11; ca tạm không commit, mã `047fb230`, 01/01/2027)

**Kết quả: không lọc và lọc một kho không đạt ngưỡng 1 giây (chỉ lọc một SKU dưới 1 giây khi ấm), và request không lọc ở ca xấu nhất vượt 30 giây** khi bảng chỉ có tenant trống như dữ liệu hôm nay (29,5–35,3 giây, 9/10 lượt gọi từ 30,0 giây). Không có **câu truy vấn** nào quá 30 giây (lâu nhất 6,9 giây), không lượt nào bị Npgsql huỷ. `REP-003-arch` §11 ghi ngưỡng cho `GET aging` không lọc: quá 30 giây thì lát `9c` không đóng, `arch` nêu phương án và gọi DEC; NFR-005 thì viết theo truy vấn. `qa` không tự chọn cách đọc nhẹ hơn. Chưa sửa mã, chưa thêm index.

Cách đo: gọi `GetAgingAsync` qua DI trên Host thật trong tiến trình test, quyền `admin` (không qua Kestrel, không tính JSON), `Release`, workstation GC. PostgreSQL 17.12 trong container riêng (không đụng DB dev), `shared_buffers` 128 MB, `work_mem` 4 MB, `jit` on, `max_parallel_workers_per_gather` 2, `fsync`, `synchronous_commit`, `full_page_writes` off. Máy Xeon E3-1226 v3 4 nhân, RAM 20 GB, Docker 4 CPU / 9,9 GB. "Lạnh" = lượt đầu sau `CHECKPOINT` và `pg_buffercache_evict` toàn bộ `shared_buffers`; **cache của hệ điều hành không xoá**. "Ấm" = lớn nhất của ba lượt sau.

Dữ liệu gieo thẳng bằng SQL: 50.000 cặp = 5 kho × 10.000 SKU, 10 % dòng có nhập (8 % mua, 1 % chuyển đến, 1 % khách trả; lượng 1–9). Ca **xấu nhất**: tồn ngày xem 1.000.000 nên mọi cặp còn dư, câu thứ ba chạy 25 lô. Ca **thường**: ngày `D − 1`, tồn 5, chỉ còn 1 lô. Lọc một kho = 10.000 cặp; một SKU = 5 cặp. Chỉ mục bỏ lúc nạp rồi dựng lại, `VACUUM ANALYZE`: đặc hơn chỉ mục tích dần ở production.

Thời gian request (ms, lạnh / ấm):

| Bộ | Bảng | Không lọc | Một kho | Một SKU |
|---|---|---|---|---|
| 1: 50.000 cặp × 181 ngày | chỉ tenant trống (9,05 triệu dòng, 2.651 MB) | 3.411 / 2.377 | 1.127 / 1.022 | 161 / 40 |
| 2: × 365 ngày, xấu nhất | chỉ tenant trống (18,25 triệu dòng, 5.347 MB) | **32.968 / 30.682** | 7.387 / 7.196 | 189 / 40 |
| 2: lặp lại, xấu nhất, không lọc, ba đợt | chỉ tenant trống | **35.256, 30.025, 30.711 / 30.904, 30.134, 31.739** | — | — |
| 1: 181 ngày | hai tenant, mỗi bên 9,05 triệu dòng: tenant trống | 54.515 (xem dưới) / 6.223 | 2.619 / 3.258 | 1.652 / 67 |
| 1: 181 ngày | hai tenant: tenant có giá trị | 4.014 / 3.729 | 3.233 / 2.430 | 216 / 34 |
| 2: × 365 ngày, xấu nhất | hai tenant: tenant trống | **35.855** / 13.916 | 3.796 / 3.881 | 54 / 44 |
| 2: thường (`D − 1`) | hai tenant: tenant trống | 3.352 / 3.424 | 1.809 / 2.105 | 27 / 30 |
| 2: 10.000 cặp × 365 ngày, xấu nhất | hai tenant: tenant có giá trị | 4.661 / 3.368 | 775 / 840 | 65 / 35 |

- Thời gian từng câu (bộ 2 xấu nhất, không lọc, chỉ tenant trống, ấm): câu (a) 0,06 giây; câu (b) 1,7–1,9 giây; câu (c) 25 lô 26,4–28,6 giây, lô lâu nhất 1,2–1,7 giây (lạnh 2,0 giây). Hai tenant: (b) 2,1–2,5 giây, (c) 9,4–9,8 giây, lô lâu nhất 0,64 giây.
- Bước tìm chuỗi ngày: dưới 10 ms khi ấm; lượt lạnh tới 0,8 giây.
- Ngoài §11: xoá gần hết dòng của cặp mẫu (bước 1 phải hỏi lại 364 ngày), lọc một SKU: 1.953 ms lạnh, tối đa 414 ms ấm (364 câu, 0,23–0,32 giây).
- **54.515 ms chưa giải thích được:** là lượt dữ liệu đầu tiên của tiến trình đo, ngay sau khi dựng chỉ mục, RAM trống của máy khoảng 0,5–1 GB; SQL đọc bảng ảnh tồn chỉ chiếm 8,1 giây, phần còn lại không đo. Lượt gọi đầu của tiến trình trên bảng trống mất 6,0–7,0 giây. Không tái hiện cùng cấu hình.
- Tải ngoài (tiến trình không phải `vmmem`, `testhost`): đợt chỉ tenant trống 16–19 %; đợt hai tenant 15–38 % (bộ 1 không lọc 38 %, bộ 2 không lọc 24 %, vượt ngưỡng 20 % của `D-745` (6), vẫn ghi đủ số). Chủ yếu `rustdesk`, `chrome`, `dwm`.
- Không giảm bộ của tenant trống. Giảm tenant có giá trị ở bộ 2 từ 50.000 xuống 10.000 cặp vì ổ `C:` chỉ còn 10 GB.

### 31.3 `EXPLAIN (ANALYZE, BUFFERS)` đúng câu EF sinh, đúng tham số

| Câu | Tenant trống và có giá trị |
|---|---|
| Bước 1: có ảnh ngày xem, cặp mẫu, ngày của cặp mẫu | `Index Only Scan` (UNIQUE, rồi index kho/SKU/ngày), dưới 0,4 ms. **Không có `Seq Scan`**: đạt điều kiện `REP-003-arch` §9.1 |
| (a) dòng ngày xem | `Index Scan` hoặc `Bitmap Heap Scan` trên UNIQUE, 0,7–28 ms |
| (b) không lọc, lọc một kho | **`Parallel Seq Scan`**, 0,8–3,4 giây; riêng tenant có giá trị 10.000 cặp lọc một kho: `Index Scan`, 0,37 giây |
| (b), (c) lọc một SKU | `Index Scan` kho/SKU/ngày, 1–5 ms |
| (c) một lô 2.000 SKU, bảng hai tenant | `Index Scan` kho/SKU/ngày, 0,32–0,55 giây; đọc 368.000 mục, lọc bỏ 331.000 vì không có nhập |
| (c) một lô 2.000 SKU, **bảng chỉ có tenant trống** | **`Parallel Seq Scan` cả bảng**, 1,06 giây mỗi lô, đọc khoảng 2,7 GB; 25 lô là nguyên nhân vượt 30 giây |

Chẩn đoán thêm, chỉ trong phiên đo: đặt `enable_seqscan = off` thì lô (c) đổi sang `Bitmap Heap Scan`, 1,04 giây, **không nhanh hơn**; câu (b) 3,1 giây, chậm hơn. `jit` tốn đáng kể ở mỗi lô (hàng đầu tiên ra sau khoảng 250 ms ở kế hoạch `Seq Scan`), nhân với 25 lô. Chi phí request ở ca còn dư xấp xỉ (b) + số lô × thời gian một lô, và số lô ít nhất bằng số kho có cặp còn dư.

Chưa làm: cả bộ integration (ORCH chạy), màn F2b, đo trên máy giống production có tải nền, đo với cache hệ điều hành lạnh.

## 32. Lát `9c` sau khi gộp câu đọc (`D-763`; `N339`, 01/01/2027; mã `be` `f4ff996e`)

Mọi số dòng, số câu (c) và số lô ở §31 là của `c4ba083f`. Từ `f4ff996e` còn hai câu đọc số: (a) dòng ngày xem, (b) một câu `GROUP BY` (kho, SKU) năm nhóm.

### 32.1 Hai ca mới

| Ca | Dữ liệu | Khẳng định |
|---|---|---|
| TC-56 (xi) | Tenant 1: một SKU còn dư. Tenant 2: 2001 SKU ở kho một và một SKU ở kho hai, đều còn dư | Số câu EF gửi tới `RptInventoryDailySnapshots` (lọc theo tham số tenant) của hai lần bằng nhau và khác `0`; kiểm cả bảy số |
| TC-56 (xii) | Một SKU tồn 3, nhập 5 ở tuổi 181 và 4 ở tuổi 190 | `(3, 0, 0, 0, 0, 3, 0)` |

`dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ReportingCongKyChotHostTests.TC56_|FullyQualifiedName~ReportingCongKyChotHostTests.D762_"`: **23/23 xanh** (trước hai ca mới: 21).

### 32.2 Đối chứng âm làm lại

Lô 15 ca chạy bằng script tạm, đã xoá sau khi chạy (phiên chính, 15:55–16:28 ngày 01/01/2027): **15/15 đạt**, exit 0, `modules/`, `src/`, `shared/` sạch. Mỗi ca gọi `tools/agents/negative-control.ps1`, đòi log đỏ có ca `Failed` và không phải lỗi biên dịch, dừng ngay nếu ba thư mục đó không sạch lại. Dòng bằng chứng ở bảng cuối tệp (commit `d5f5741b`).

| Mã | Đột biến trên `InventoryTurnoverReportAppService.cs` | Ca phải đỏ |
|---|---|---|
| NC-397…400 | `>=` thành `>` ở `tu30`, `tu60`, `tu90`, `tu180` | `A` `TC56_ii_*` |
| NC-401…403 | `<` thành `<=` ở `tu30`, `tu60`, `tu90` | `A` `TC56_ii_*` |
| NC-404 | Nhóm trên 180 dùng `< tu180.AddDays(-1)` (mất ngày tuổi 181) | `A` `TC56_ii_bien_nhom_tuoi` |
| NC-405 | `>= tuNgay` thành `>` | `I` `TC56_ii_moi_mep_*` |
| NC-406 | Bỏ `>= tuNgay` | `I` `D762_4_lich_su_dai__*` |
| NC-414 | Bỏ kho khỏi khoá gộp và khoá tra (nhập của kho khác lọt vào) | `A` `D762_1_loc_kho_*` |
| NC-415 | Câu (b) chỉ trả 2000 cặp đầu | `I` `D762_6_hon_2000_*` |
| NC-420 | Thêm lại vòng đọc theo lô 2000 SKU mỗi kho | `I` TC-56 (xi) |
| NC-421 | Bỏ `>= tu180` của nhóm 91–180 | `I` TC-56 (xii) |
| NC-422 | `< tu180` thành `<=` | `I` `TC56_ii_*` (ca `A` không đỏ: phần dư bằng đúng lượng nhập tuổi 181) |

NC-414 cũ (bỏ lọc kho ở câu đọc phần nhập) nay là **đột biến tương đương**: kết quả tra theo khoá (kho, SKU) của dòng ngày xem nên bỏ `Where(WarehouseId == khoLoc)` chỉ đổi lượng dữ liệu đọc, không đổi số. Vì vậy đột biến chuyển sang khoá gộp.

NC-420 đỏ với 6 và 8 câu đọc.

### 32.3 Đo lại `GET aging` (`REP-003-arch` §11, Đ1–Đ3; ca tạm không commit)

**Mọi lượt dưới 30 giây trên máy dev đang bận, lớn nhất 21,2 giây (Đ3, đợt chạy lại); chưa có số đo lúc máy rảnh.** Lọc một SKU khi ấm lớn nhất 45 ms. Không lượt nào lỗi. Mọi đợt Đ đều có tải ngoài trung bình trên 20 % (xem dưới); theo `D-764` không loại đợt nào, tính cả, và số chính thức là 21,2 giây. Điều kiện **thời gian** của `D-763` (3) đạt; không cần đo lại trước khi đóng lát.

Cách đo, gieo như §31.2: gọi `GetAgingAsync` qua DI trên Host thật trong tiến trình test, `Release`, workstation GC; PostgreSQL 17.12 container riêng, `shared_buffers` 128 MB, `work_mem` 4 MB, `hash_mem_multiplier` 2, `jit` on, 2 parallel worker, `fsync`/`synchronous_commit`/`full_page_writes` off. "Lạnh" = sau `CHECKPOINT` và `pg_buffercache_evict`, cache hệ điều hành không xoá; "ấm" = lớn nhất ba lượt sau. 50.000 cặp = 5 kho × 10.000 SKU, 9,99 % dòng có nhập, tồn ngày xem 1.000.000. Khác có thể có so với lần đầu: dãy ngẫu nhiên và cột giá trị tồn (ca tạm cũ không còn); cỡ bảng khớp (5.347 MB, 2.652 MB).

Không lọc, tenant trống (ms, lạnh / ấm):

| Đo | Bảng | Đợt 1 | Đợt 2 | Đợt 3 | Lần đầu (`047fb230`) |
|---|---|---|---|---|---|
| **Đ1** | bộ 2, chỉ tenant trống, 18,25 triệu dòng | 10.443 / 8.538 | 6.183 / 6.439 | 4.309 / 7.151 | 29.500–35.300 |
| **Đ2** | bộ 2, hai tenant (50.000 + 10.000 cặp), 21,9 triệu dòng | 7.892 / 5.044 | — | — | 35.855 / 13.916 |
| **Đ3** | bộ 1, hai tenant, 18,1 triệu dòng, lượt dữ liệu đầu tiên của tiến trình | 11.133 / 6.615 | chạy lại cả tiến trình: **21.196** / 5.954 | — | 54.515 / 6.223 |

Ca kèm (ms, lạnh / ấm):

| Ca | Đ1 | Đ2 | Đ3 (hai tiến trình) | Bộ 1 chỉ tenant trống |
|---|---|---|---|---|
| Không lọc | (bảng trên) | (bảng trên) | (bảng trên); đợt sau: 4.948 / 6.370 và 2.799 / 3.221 | 18.801 / 3.199; 2.955 / 3.704 |
| Lọc một kho | 2.766 / 3.015 | 2.203 / 2.111 | 2.068 / 2.267 và 1.919 / 1.699 | 2.078 / 1.092 |
| Lọc một SKU | 520 / 36 | 174 / 45 | 221 / 35 và 197 / 26 | 173 / 32 |
| Thường ngày `D − 1` | 5.845 / 4.773 | 4.422 / **11.652** | 3.357 / 3.808 và 2.730 / 2.797 | — |
| Tenant có giá trị, không lọc | — | 2.162 / 1.822 (10.000 cặp) | 5.116 / 6.926 và 3.040 / 2.824 (50.000 cặp) | — |

- **Câu (a)** không lọc 0,04–0,5 giây khi đo qua request. **Câu (b)** không lọc: Đ1 3,6–7,9 giây, Đ2 3,6–6,1 giây, Đ3 1,8–4,6 giây, riêng lượt 21,2 giây là **17,6 giây** (CPU tiến trình đo cả request 2,4 giây, hàng đợi đĩa tới 219, RAM trống 0,9–1,4 GB).
- **GC:** dừng 64–280 ms mỗi request, cấp phát 83 MB khi không lọc.
- **Chỗ chưa giải thích được:** lượt dữ liệu đầu tiên của tiến trình ở bộ 1 chỉ tenant trống mất 18,8 giây mà SQL trên bảng ảnh tồn chỉ 2,3 giây, dừng GC 125 ms (Đ3 đợt 1: 11,1 giây, SQL 4,9 giây). Cùng kiểu với lượt 54,5 giây ở §31.2. Đ3 chạy lại có ghi mốc từng sự kiện EF thì không gặp: 17,6 / 21,2 giây nằm trong câu (b).
- **Tải ngoài** (mọi tiến trình trừ `vmmem*`, `testhost`, lấy mẫu khoảng 3 giây), trung bình theo đợt: Đ1 39 / 32 / 30 %; Đ2 23 %; Đ3 60 % rồi 43 %; bộ 1 chỉ tenant trống 31–34 %. Chủ yếu `chrome` (đợt đầu), `claude` và `MsMpEng` (Đ3 chạy lại), `RustDesk`. Các đợt kèm có tải 12–20 %: Đ2 lọc kho, lọc SKU, `D − 1`, tenant có giá trị; Đ3 chạy lại từ đợt 2.
- **Nợ 1 giây (`AQ13`) còn nguyên:** không lọc khi ấm ở bộ 1 chỉ tenant trống 3,0–3,7 giây.
- `D-763` (4), `D-764` (3): số chính thức 21,2 giây (đợt tải ngoài 43 %) rơi vào khoảng 15 tới dưới 30 giây, nên `arch` thêm rủi ro "lịch sử dài gấp đôi sẽ vượt 30 giây" vào `REP-003-arch` §10. Mọi lượt Đ khác không quá 11,2 giây.
- Còn nợ, chặn release (`D-764` (5)): `AQ13`; lần đo trước release trên máy giống production không được loại đợt nào, gồm Đ1 và lượt dữ liệu đầu tiên của tiến trình (Đ3).

`EXPLAIN (ANALYZE, BUFFERS)` câu (b) đúng câu EF sinh, đúng tham số:

| Ca | Kế hoạch | Thời gian | Bộ nhớ và đĩa tạm |
|---|---|---|---|
| Bộ 2 chỉ tenant trống, không lọc | `Parallel Seq Scan` (2 worker) → `Partial HashAggregate` → `Sort` → `Gather Merge` → `Finalize GroupAggregate`; đọc 348.558 khối | 7,7 giây, trong đó `jit` cộng dồn ba tiến trình 6,4 giây | Mỗi tiến trình: hash 8,2–8,4 MB bộ nhớ, 41 batch, 40 MB đĩa; sort ngoài 17 MB. `temp written` 36.838 trang (288 MB) |
| Bộ 2 hai tenant, không lọc | Như trên | 4,0 giây (`jit` 2,2) | Như trên |
| Bộ 2 lọc một kho | `Parallel Seq Scan` cả bảng | 2,0–2,9 giây | Sort 6–7 MB mỗi tiến trình (chỉ tenant trống); hai tenant: hash 5 batch, 6–7 MB đĩa |
| Bộ 2 lọc một SKU | `Bitmap Heap Scan` trên index kho/SKU/ngày | 3,6 ms | 35 kB, không đĩa |
| Bộ 1 hai tenant, không lọc | `Parallel Seq Scan` → `Sort` → `Partial GroupAggregate` | 2,5 giây (`jit` 1,0) | Sort ngoài 15,6 MB mỗi tiến trình |

`pg_stat_database` mỗi request không lọc: khoảng 175 MB tệp tạm (6 tệp) ở bộ 2, 48 MB (3 tệp) ở bộ 1; lọc một kho 19 MB ở bộ 2; lọc một SKU 0.

Cả bộ integration (phiên chính chạy, mã sản phẩm `f4ff996e`, trước các ca nợ lát `7b`): **1461/1461**, 0 bỏ qua, 36 phút 38 giây.

Chưa làm: đo lúc máy rảnh, đo trên máy giống production có tải nền, đo với cache hệ điều hành lạnh.

## 33. Trả nợ ca của lát `7b`, màn kênh (`N339`, 01/01/2027; chỉ thêm test, không sửa code sản phẩm)

Tệp `test/eCommerce.IntegrationTests/Reporting/ReportingCongKyChotHostTests.NoKenh.cs`: Host thật, PostgreSQL thật, mỗi ca một
tenant mới. 11 ca, 13 lượt chạy. Không ca nào đỏ vì code lệch SRS. Không sửa ca cũ.

### 33.1 Test

| Yêu cầu | Ca | Cách dựng rào hoặc lỗi |
|---|---|---|
| `TC-58` (iii), BR-REP-003-008 | `TC58_iii_*` | Chốt `K` rồi `K2`, mở lại `K`, chốt lại `K` qua service, L3 ⇒ một dòng lệch ở ô `K2` |
| `TC-50` (i), BR-REP-003-003, 008 | `TC50_i_*` | Giao trong kỳ, xác nhận sau ngày cuối kỳ và trước giờ chốt; so ô doanh thu với ô kênh theo ngày |
| `TC-47` (i)(iv), BR-REP-003-003 | `TC47_i_iv_*` | Giao dịch mở sau khoá ô (bộ ghi mà rebuild gọi); thêm đơn trong lúc L2 chờ |
| `TC-47` (ii) | `TC47_ii_*` | Giữ khoá ô, hạn rút còn 1 giây ⇒ lượt L2 `eCommerce:Lock:0001`, ô và mốc không đổi |
| `TC-42` (iii), BR-REP-003-002 | `TC42_iii_kenh__*` | Khoá ô giữ ngoài để L2 dừng sau khi đã qua cổng kỳ chốt; chốt kỳ phải chờ |
| `TC-42` (iv) | `TC42_iv_kenh__*` | Giao dịch chốt kỳ để mở; L2 chờ rồi `0011` |
| `TC-42` (vi) | `TC42_vi_kenh__*` | Xếp hàng ở khoá dòng lượt để rebuild dừng giữa hai UoW ngày |
| `TC-41` (iii), BR-REP-003-011 | `TC41_iii_*` | Kỳ đã chốt, huỷ ở `D+5`; thêm một lượt huỷ ngày `D` ghi nhận `D+1` trước giờ chốt |
| `TC-41` (iv), BR-REP-003-003, 011 | `TC41_iv_*` | Trigger PostgreSQL theo tenant chặn ghi ô ngày thứ hai; bỏ trigger rồi chạy tiếp |
| `TC-30` phần nhãn, BR-REP-003-013 | `TC30_man_kenh__*` (3 lượt) | Mặc định, công tắc tenant tắt, nhịp job `30` (đặt toàn hệ thống rồi trả lại) |
| `LatestRunStatus` bỏ lượt đối chiếu | `Kenh_LatestRunStatus_bo_qua_luot_doi_chieu` | Chỉ có lượt đối chiếu ⇒ hai trường trống |

### 33.2 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet test test/eCommerce.IntegrationTests` lọc đúng các ca trên | exit 0; **13/13** |
| `dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests` | **256/256**; lệnh `timeout` 540 s trả 124 sau khi đã in tổng kết |
| `dotnet test test/eCommerce.Tests` | exit 0; **7295/7295** |

Cả bộ integration (phiên chính chạy sau các ca nợ, commit `8dc7426f`): **1474/1474**, 0 bỏ qua, 38 phút 2 giây.

### 33.3 Đối chứng âm (`NC-423` … `NC-430`)

| Mã | Đột biến | Ca phải đỏ |
|---|---|---|
| NC-423 | `BoGhiHieuSuatKenh` bỏ khoá ô | `TC47_*` |
| NC-424 | `KhungLuotChay` đọc kỳ chốt không giữ khoá shared | `TC42_iii_kenh`, `TC42_iv_kenh` |
| NC-425 | `TapNgayKenh` bỏ phần "kỳ vừa đổi" | `TC58_iii` |
| NC-426 | `DocTapNgayKenh` phần (a) đọc ô doanh thu sai nguồn | `TC50_i` |
| NC-427 | `KhungLuotChay` lỗi một ngày thì chạy tiếp ngày sau | `TC41_iv` |
| NC-428 | `NgayDemSuKien` không còn ảnh chốt | `TC41_iii` |
| NC-429 | Màn kênh `IsIntraday` bỏ qua công tắc tenant và nhịp | `TC30_man_kenh` |
| NC-430 | Màn kênh lấy cả lượt đối chiếu làm lượt gần nhất | `Kenh_LatestRunStatus` |

Lô chạy tách rời trên commit `bbb48995` (17:45–18:08, log `artifacts/n339/nc2.log`): **7/8** đỏ rồi xanh, không lỗi biên dịch.
`NC-428` **hỏng**: đột biến không làm `TC41_iii` đỏ. Nguyên nhân là dữ liệu ca: mọi sự kiện thuộc kỳ đã chốt có ngày ghi nhận trùng
ngày gốc, nên khi bỏ nhánh "ghi trước giờ chốt thì ở lại ngày gốc", nhánh sau vẫn trả cùng ngày và cùng `ThuocAnhChot = true`.

Ca được thêm một lượt huỷ xảy ra ngày `D`, ghi nhận `D+1` trước giờ chốt. Chạy lại riêng `NC-428` (ca sửa chưa commit, tệp đột biến
đã commit): đỏ ở khẳng định "không có ô `D+1`", khôi phục thì xanh. Kết quả cuối: **8/8** sau khi sửa ca; dòng bằng chứng ở bảng
"Negative control" cuối tệp. Số `256/256` ở §33.2 đo trước lần sửa ca này; sau khi sửa chỉ chạy lại `TC41_iii`.

### 33.4 Chưa phủ / nợ

- `TC-47` (ii): chỉ kiểm mã lỗi, ô và mốc; mức log `Warning`, `LockKey` và vế lượt rebuild ghi `Error` chưa kiểm trên Host.
- `TC-47` (i) dùng bộ ghi trong giao dịch mở thay cho lượt rebuild đầy đủ; (iii) hai tập ngày chồng nhau chưa có ca.
- `TC-41` (iii) vế "lượt không `0011`": chưa có đột biến riêng cho nhánh của `TapNgayKenh` giữ sự kiện thuộc ảnh chốt khỏi tập ghi.
- `TC-42` (vi): đột biến SRS nêu (bỏ `requiresNew` của UoW ngày) không có trong lô.
- `TC-58` (iii): đột biến chỉ bỏ ngày ghi nhận ở phần "kỳ vừa đổi" (giữ ngày gốc) **không** làm ca đỏ, nên ca không tách riêng được
  vế đó.

## 34. Lát `10`: xuất tệp, drift, job đếm chi tiết ngày (`D-184`, `D-765`, `D-766`; `N340`, 01/01/2027)

Mã: drift và job ở `52852a41`; xuất tệp, `D-765`, `D-766` đo trên cây **chưa commit**.

### 34.1 Test

Ký hiệu: `U` = `Rep003Lat10Tests`; `I` = `ReportingCongKyChotHostTests` (`…XuatTep.cs`, `…Drift.cs`, `…DonChiTiet.cs`);
`H` = `Rep003XuatTepHttpTests`; `K` = `ReportingCongKyChotHttpTests.Drift.cs`.

| TC, luật | Ca | Tầng |
|---|---|---|
| TC-12 phần tệp; `BR-REP-003-012` | `H` · `Tep_kenh__*`, `Tep_ton_kho__*` (dòng của tenant khác không vào tệp) | HTTP |
| TC-24; `BR-REP-003-013`; `D-766` ⑥ (iv) | `I` · `TC24_tep_kenh__*` (tính lại thật bằng rebuild chen giữa lúc xuất), `TC24_tep_ton_kho__*` (thay dòng chen giữa lúc xuất) | PostgreSQL |
| TC-26 (đã có từ lát 3, 6, 9a; chạy lại) | `Rep003CongLat6Tests` · `Dau_vao_sai_NEM_ArgumentException_truoc_moi_truy_van`; `StockLedgerReportReaderTests` · `Dau_vao_sai_thi_NEM_TRUOC_moi_truy_van`; `Rep003TonKhoDocAppServiceTests` · `TC20_ton_theo_ngay__*` | Unit |
| TC-34 (`D-765` ⑥ (i)–(iv)) | `I` · `TC34_i_*`, `TC34_ii_*`, `TC34_iii_iv_*`, `TC34_worker_tu_Host__*` | PostgreSQL |
| TC-36; `BR-REP-003-001` | `I` · `TC36_D184_nguon_lech_1_dong__*` (đếm và băm mọi bảng `Rep*`, `Rpt*`), `TC36_lan_cung_phep_chieu_*`, `TC36_khoang_31_ngay_*`, `TC36_tran_200_*`, `TC36_hom_nay__*`, `TC36_0002__*`, `TC36_cong_tac_tat__*`; `U` · `TC36_D184_drift_doi_DriftInspect_*`; `K` · `TC36_D184_drift_qua_HTTP__*` | Unit, PostgreSQL, HTTP |
| TC-39 (iv); `BR-REP-003-009` | `U` · `TC39_iv_*`; `H` · `Tep_kenh__*`, `Tep_ton_kho__*` | Unit, HTTP |
| TC-44, `D-766` ⑥ (i)–(iii) | `U` · `TC44_D766_i_*` (2 hàng), `D766_iii_*`; `H` · `TC44_D766_ii_*` (401; năm bộ quyền thiếu ra 403; đủ ba ra 200), `Tep_*` | Unit, HTTP |
| TC-59 phần tệp; `BR-REP-003-011` | `H` · `Tep_kenh__*` (cột, nhãn đủ ba ý, `50000`/`0`/tổng `50000`) | HTTP |
| Chuỗi giống công thức | `U` · `Chuoi_giong_cong_thuc_van_la_chu__*` (5 hàng); `H` · `Tep_ton_kho__*` | Unit, HTTP |
| TC-10 (chạy lại) | `RepVanHanhTests` · `RunLog_*_nem_0015` | Unit |
| TC-11 (chạy lại) | `RepVanHanhTests` · `ReportingDomain_KHONG_co_kieu_double_float` (chỉ quét `Domain`) | Unit |
| TC-23 (chạy lại) | `MetricsTests` (nhãn cấm) | Unit |
| TC-35 | `U` · `TC35_D183_*` (vế `Reporting`) | Unit |

Hai ca ghim route (`RepBatBienTests`, `Wp08BaoCaoTests`) thêm đúng hai tên `inventory-turnover/export`, `channel-performance/export`; ca đầu
đổi tên thành `TC13_ReportsController_chi_8_POST_*` (`D-766` ⑥).

### 34.2 Số đo

- `dotnet build eCommerce.slnx --no-incremental`: 0 error, 7 warning (bằng nền).
- `dotnet test test/eCommerce.Tests`: **7306/7306** (nền 7295).
- `dotnet test test/eCommerce.IntegrationTests` cả bộ: **1488/1489** tại `4f006180`, 41 phút 54 giây (log
  `artifacts/agents/tu-dong/n340-int.log`), chạy trước khi có bốn ca drift mới và trước khi sửa ca đỏ. Ca đỏ là lỗi ở ca, đã sửa. Sau khi sửa
  chỉ chạy lọc `TC34` + `TC36` (13/13) và unit (7306/7306) trên mã của `f5c37173` (chạy ngay trước lúc commit); **chưa chạy lại cả bộ**.
  - Ca đỏ `TC34_worker_tu_Host__*`: lỗi ở ca. Ca đặt `GioLechUtc = 2 - DateTime.UtcNow.Hour`, từ 15 giờ UTC trở đi ra `-13` trở xuống,
    ngoài `[-12, 14]` nên `NgayKinhDoanh` ném. Không phụ thuộc thứ tự ca. Sửa: giờ lệch tính quay vòng 24 giờ (`GioLechDeLa`), giữ
    nguyên khẳng định.
- Sau khi sửa (15:35 UTC, đúng khung giờ từng đỏ): lọc `ReportingCongKyChotHostTests.TC36` và `.TC34` **13/13**, gồm bốn ca drift mới;
  `dotnet test test/eCommerce.Tests` **7306/7306**; `dotnet build eCommerce.slnx` (tăng dần) 0 error.
- **Lát `10` đã đóng** (02/01/2027, `N341`): cả bộ `dotnet test test/eCommerce.IntegrationTests` tại `ac98ff89` (mã lát `10`, trước
  lát `11`) **1493/1493**, 0 skip, 42,4 phút, exit 0 (log `artifacts/agents/n341/integration-1.log`). Gạch đầu dòng "1488/1489" ở trên là
  số đo cũ, trước khi sửa ca đỏ.
- Lượt chạy có lọc trước lượt cả bộ `4f006180`:
  - `ReportingCongKyChotHostTests` ca tên `TC*`: 166/167; ca đỏ là `TC53_nhap_lui_vao_ky_chot__*`, chạy riêng thì xanh (xem 34.4).
  - `ReportingCongKyChotHostTests` các ca còn lại: 114/114.
  - `ReportingCongKyChotHttpTests`, `Rep003XuatTepHttpTests`, `InventoryStockLedgerReportHostTests`, `PostgreSqlWp26*`, `PostgreSqlWp32LaiGop*`,
    `PostgreSqlWp33*`: 72/72.

### 34.3 Đối chứng âm (`NC-431` … `NC-468`)

**Đã chạy** (01/01/2027 22:39 đến 02/01/2027 00:26, `HEAD` `f5c37173`), 38 ca; dòng bằng chứng ở bảng cuối tệp. Bằng chứng lô:
`artifacts/n340/nc.log`, `artifacts/n340/nc-bang-chung.md`. Script lô là tệp tạm, không commit, đã xoá.

- Lô: **37/38** đỏ rồi khôi phục xanh, không ca nào lỗi biên dịch, `modules/`, `src/`, `shared/` sạch sau từng ca.
- `NC-443` ở lô **không đỏ** (`Failed 0, Passed 1`, exit 2): đột biến chỉ đổi dấu `:` thành `.`, không bỏ ý nào của nhãn.
- Phiên chính chạy lại `NC-443` với đột biến khác (nhãn tiền hoàn chỉ còn tên cột, mất ba ý): đỏ `Failed 1`, khôi phục xanh `Passed 1` (log
  `artifacts/negative-control/20270102-002628-do.log`, `…-xanh.log`). Dòng `NC-443` trong bảng là của lượt này.

### 34.4 Chưa phủ / nợ

- `TC53_nhap_lui_vao_ky_chot__*` phụ thuộc `NgayMoi()`: khi bộ lọc đổi số ca chạy trước nó, ngày rơi vào Chủ nhật, `VongQuay` của tuần
  thiếu dòng và chốt kỳ bị chặn (đo bằng drift tạm: `VongQuay/SoDong` lệch 1). Không đụng mã lát `10`; các ca mới không gọi `NgayMoi()`.
- TC-35 vế `ACC-001` và "cùng `RunId` ra cùng tệp, cùng `SHA-256`": chưa có `modules/AccountingHub`, chưa kiểm được. Tệp xuất của
  `REP-003` không thuộc yêu cầu này (`D-183`).
- TC-24: vế tồn kho thay dòng read-model trực tiếp, không đi qua rebuild thật.
- Tên kho trong tệp tồn kho (`D-766` (3)): đã trả ở lát `11` (§35).

## 35. Lát `11`: tên kho trong tệp tồn kho, route danh sách kho (`D-766` (3), `D-767`; `N341`, 02/01/2027, mã `eb735709`)

### 35.1 Test

Ký hiệu: `U` = `Rep003Lat11Tests`; `H` = `Rep003XuatTepHttpTests` (`…Kho.cs`, Host thật và PostgreSQL); `R` = `Rep003TonKhoDocAppServiceTests`.
Số ca (i)–(vii) theo bảng "Ca của lát 11" ở `REP-003-arch` §9.1.

| Ca, luật | Ca test | Tầng |
|---|---|---|
| (i) quyền và route; TC-44; `D-767` ⑥ (i) | `R` · `TC44_D757_*` (hàng `GetWarehousesAsync`/`warehouses`: hai quyền ở cả app service lẫn controller, chỉ `GET`), `TC44_controller_dung_7_route__*`, `TC44_DTO_cua_method_*` (nhánh danh sách trần) | Unit |
| (ii) qua HTTP; TC-44; `D-767` ⑥ (ii) | `H` · `D767_ii_*`: ẩn danh `401`; chỉ `Reports` `403`; chỉ `Reports.InventoryTurnover` `403`; đủ hai `200`, cùng người đó gọi `/api/app/warehouse` `403` (admin `200`) | HTTP |
| (iii) nội dung danh sách; `BR-REP-003-012`; `D-767` ⑥ (iii) | `H` · `D767_iii_*` (kho đã ngừng có mặt; kho đã xoá mềm và kho của tenant khác vắng; xếp Ordinal; JSON đúng ba trường); `U` · `D767_iii_cong_ten_kho_*` | HTTP, Unit |
| (v) mã, tên kho trong tệp; TC-24 (i) | `U` · `D767_v_*` (2 hàng, có và không có giá vốn: mỗi dòng và dòng "Tổng" đúng bằng số ô tiêu đề; id lạ ghi GUID và `—`); `H` · `D767_v_tep_ton_kho__ma_ten_kho_*`, `D767_v_tep_ton_kho_hon_1000_kho_*` (chia lô 1000) | Unit, HTTP |
| (vi) dòng bộ lọc; TC-24 (ii) | `H` · `D767_vi_*` (kỳ chưa kết thúc; kỳ không có dòng khớp); `U` · `D767_vi_*` | HTTP, Unit |
| (vii) `GetByIdsAsync` | `U` · `D767_vii_*` (`null`, 1001 id ném trước mọi truy vấn; rỗng không truy vấn); `H` · `D767_vii_*` (resolve từ Host ra `WarehouseNameLookup`; đổi tenant; kho đã xoá vắng) | Unit, PostgreSQL |
| Hai câu "không có dòng" khi có bộ lọc (docreview vòng 14 #6; `REP-003` §6.1) | `U` · `Tep_ton_kho_khong_co_dong__*`, `Tep_kenh_khong_co_o__*` (mỗi ca 4 hàng); `H` · `Tep_ton_kho__co_bo_loc_*`, `Tep_kenh__co_bo_loc_*` | Unit, HTTP |
| `BR-REP-003-001` | `R` · `TC01_TC03_*`: constructor thêm đúng `IWarehouseNameLookup`, danh sách kho dữ liệu giữ nguyên | Unit |

Ca có sẵn sửa theo chữ ký và đường mới, không bỏ khẳng định: `R` (constructor; 6 route thành 7 và đổi tên; số DTO đã quét 4 thành 5; thêm
một tên vào danh sách tham số), `Rep003TuoiTonAppServiceTests` (constructor), `Rep003Lat10Tests` (`TepTonKho.Dung` thêm hai tham số),
`Rep003XuatTepHttpTests` (cột "Kho (mã định danh)" thành "Mã kho", "Tên kho").

### 35.2 Số đo

Đo tại `eb735709`:

- `dotnet build eCommerce.slnx --no-incremental`: 0 error, 7 warning (bằng nền).
- `dotnet test test/eCommerce.Tests`: **7320/7320** (nền 7306), 0 skip.
- `dotnet test test/eCommerce.IntegrationTests` cả bộ: **1501/1501** (nền 1493), 0 skip, 44 phút 14 giây, exit 0 (log
  `artifacts/agents/n341/integration-2.log`).

### 35.3 Đối chứng âm (`NC-469` … `NC-485`)

Chạy 02/01/2027 01:40 đến 02:30 trên `HEAD` `eb735709`, qua `tools/agents/negative-control.ps1`: **17/17** đỏ rồi khôi phục xanh, không ca nào
lỗi biên dịch, tệp đích sạch sau từng ca. Bằng chứng lô: `artifacts/agents/n341/nc.log`; script lô là tệp tạm, không commit. Dòng bằng chứng
ở bảng cuối tệp.

| Nhóm | Mã | Đột biến bị bắt |
|---|---|---|
| Quyền | `NC-470`, `NC-471`, `NC-472` | Bỏ quyền xem ở app service; ở controller; route mới đòi thêm quyền kho |
| Kho đã ngừng | `NC-469`, `NC-473` | Lọc `IsActive` ở `GetAllAsync`; ở `GetByIdsAsync` |
| Cổng tên kho | `NC-476`, `NC-477`, `NC-478` | Bỏ trần 1000 id; tập rỗng vẫn truy vấn; đổi Ordinal thành OrdinalIgnoreCase |
| Nội dung tệp | `NC-474`, `NC-475`, `NC-479`, `NC-480`, `NC-481` | Dòng "Tổng" thiếu ô; không tra tên kho đang lọc; dòng bộ lọc ghi GUID; tên kho lạ để trống; không chia lô |
| Câu "không có dòng" | `NC-482` … `NC-485` | Chọn câu theo bộ lọc (hai tệp); tính `kyCoSo` theo dòng đã lọc (hai app service) |

### 35.4 Chưa phủ / nợ

- `D-767` ⑥ (iv) (trang `report/turnover` không gọi `/api/app/warehouse`; đọc danh sách hỏng thì bảng vẫn hiện) thuộc lát `F1` của `W33-3`,
  vai `fe`.
- Không có đối chứng âm cho lọc tenant và xoá mềm của cổng tên kho: hai bộ lọc là data filter của ABP, mã lát `11` không có dòng nào để đột
  biến. Ca (iii), (vii) vẫn khẳng định trên PostgreSQL.
- `NC-470`, `NC-471` chỉ ca phản chiếu (`TC44_D757_*`) bắt: bỏ quyền ở một lớp thì lớp còn lại vẫn trả `403` qua HTTP.

## 36. Lát `8c`: so trước khoá, xác nhận dưới khoá (`REP-003-arch` §5.7.4; `D-755`, `D-768`, `D-769`, `D-770`; `N342`, 02/01/2027)

Đo trên cây làm việc chưa commit (phần sản phẩm commit 2 và test), nền `69f1e439`.

### 36.1 Ca mới

Ký hiệu: `U` = `RepVanHanhAppServiceTests.SoTruocKhoa.cs`; `T` = `Rep003SoTruocKhoaThuanTests.cs`; `I` = `ReportingCongKyChotHostTests.SoTruocKhoa.cs`
(Host thật, PostgreSQL thật). Ca `I` chen bằng rào, không ngủ: lượt ghi giữ khoá SHARED để chốt kỳ đứng ở khoá 3201, hoặc cổng dấu vân bọc
ngoài chạy việc chen ngay trước lần đọc thứ hai.

| Luật | Ca | Tầng |
|---|---|---|
| `D-755` ⑥ (i) ô gộp đổi sau vòng so cuối ⇒ `409`, bấm lại `0014` | `D755_i_*` | `I` |
| `D-755` ⑥ (ii) ô gộp và ô kênh đổi trong lúc so; số mới sai ⇒ `0014`, đúng ⇒ chốt, hash bằng băm tính lại, `BalanceRescanned = true` | `D755_ii_*` (4 ca); `D755_vong_dau_khop_vong_so_lai_lech__*` | `I`, `U` |
| `D-755` ⑥ (iii) sửa một cột giữ `Id` ⇒ dấu vân đổi, từng bảng trong năm bảng | `D755_iii_*` (5 ca) | `I` |
| `D-755` ⑥ (iv) ảnh tồn tháng trước cùng quý đổi | `D755_iv_*`; `T` `PhamVi_lui_toi_dau_ky_*` | `I`, `T` |
| `D-755` ⑥ (v) hai tenant và tenant trống; công tắc tắt chỉ đọc hai bảng; không UoW thì ném | `D755_v_*` | `I` |
| `D-755` ⑥ (vi) dòng lệch mở sau vòng so thì giữ mở, `0014` | `D755_vi_*` | `I`, `U` |
| `D-755` ⑥ (vii) bút toán lùi commit trước khoá ⇒ `409` | `D744_viii_but_toan_lui_*` (ca cũ, đổi theo `D-768` (1)); `D755_duoi_khoa_co_gi_doi__*` (hàng `so-cai`) | `I`, `U` |
| `D-755` ⑥ (viii), `D-769` ⑥ (i)(iii) kỳ khác được mở lại, hoặc mở rồi chốt lại, trong lúc so ⇒ `409` | `D769_i_iii_*` (2 ca); `D755_duoi_khoa_co_gi_doi__*` (hàng `mo-ky`, `mo-roi-chot-lai`) | `I`, `U` |
| `D-769` ⑥ (ii) fact ngoài khoảng đổi ⇒ vẫn chốt, một vòng | `D769_ii_*` | `I` |
| `D-769` ⑥ (iv), ca (A), (B) | `D769_A_*`, `D769_B_*` | `U` |
| Ca (C) mỗi đoạn một bộ so mới | `D755_C_*` | `U` |
| Ca (D) còn thấy lệch mà DB hết dòng mở ⇒ `0014` | `D755_D_*`; `D755_luot_nay_con_thay_lech_*` | `I`, `U` |
| Ca (E) đổi liên tục ⇒ `409` sau ba vòng, chưa xin khoá | `D755_E_*` | `U` |
| Ca (F) chưa so không phải là không lệch | `D755_F_*` | `U` |
| `D-755` (2) công tắc tắt vẫn hỏi sổ cái | `D755_cong_tac_tat__van_hoi_so_cai_*` | `U` |
| `PhamViDauVan` (khoảng ngày, ngày so lại) và `SoDoiChieu.Gon` (trần, `SoLech`, dòng được đóng) | `T` (toàn tệp) | Unit |
| `TC-85`: Host resolve được `ICongDauVan` | `TC85_Host_that_resolve_duoc_cong` (thêm một hàng) | `I` |

### 36.2 Ca cũ đã đổi hoặc bỏ

Chỉ theo danh sách `D-768`, `D-769`, `D-770`. So tên giữa `artifacts/agents/N342/*-truoc-8c.txt` và `dotnet test --list-tests` sau khi sửa.

| Ca (tên trước) | Việc | Tên sau | Căn cứ |
|---|---|---|---|
| 8 hàm, 9 ca `BoSoTonKhoNgayDocTruocTests.D744_ix_*` | Xoá cả tệp | không có | `D-768` (6) |
| `B1_bo_so__so_quet_truoc_dung_mot_lan` | Viết lại | `B1_bo_so__so_lai_cung_ngay__doc_so_du_moi_va_khong_hoi_so_cai` | `D-768` (5) |
| `B1_bo_so__so_quet_cua_ngay_khac_khong_dung` | Viết lại | `B1_moi_vong_so_doc_so_du_moi__khong_dung_so_cua_vong_truoc` | `D-768` (5) |
| `B1_quet_lai_thi_log_BalanceRescanned_va_BalanceMs_la_phan_duoi_khoa` | Lần đầu `409`, bấm lại; `BalanceRescanned = false` | `B1_bam_lai_sau_but_toan_lui__log_BalanceRescanned_false__BalanceMs_cua_luot_bam_lai` | `D-768` (1), `D-769` |
| `B1_DurationMs_va_BalanceMs_khong_gom_luot_quet_truoc` | Đổi ba khẳng định | `B1_DurationMs_khong_gom_phan_so_truoc_khoa` | `D-770` |
| `D744_viii_log_BalanceRescanned_dung_khi_co_but_toan_lui_chen_giua` (2 ca) | Nhánh chen: `409`, bấm lại; cả hai nhánh `False` | `D744_viii_log_BalanceRescanned_false__bam_lai_sau_but_toan_lui_chen_giua` | `D-768` (1), `D-769` |
| `D744_ix_tac_vu_doc_truoc_loi_o_ngay_thu_hai__*` | Bỏ khẳng định khung `DocMotNgayAsync`, thêm `GhiTuLauAsync` | `D744_ix_loi_doc_anh_ton_o_ngay_thu_hai__*` | `D-768` (4), (7) |
| `D746_pool_day_luc_chot_ba_ngay__loi_ra_ngoai__ky_khong_chot__*` | Vế đầu thành "pool đầy vẫn chốt được" | `D746_pool_day_luc_chot_ba_ngay__van_chot_duoc__duoi_khoa_khong_mo_ket_noi_thu_hai` | `D-768` (2) |

Đổi tại chỗ, giữ tên: `D744_viii_but_toan_lui_*`, `B1_but_toan_lui_*`, `TC80_chot_ky_CHO_*`, `TC42_iii_kenh__*` (lần đầu `409`, bấm lại); `B1_quet_so_du_TRUOC_*`,
`B1_ky_hai_ngay__*` (mốc câu hỏi sổ cái sang hết `ToDate`); `NFR013_log_chot_ky_xong__chi_sau_commit__*` (hai dòng theo bảng §5.7.4); các ca ở
`D-768` (7) chỉ thêm `GhiTuLauAsync`. Ca `I` `NFR013_log_chot_ky_xong_chi_ra_*` không phải sửa.

Hạ tầng test (không đổi khẳng định): `CongDauVanGia`; ba chỗ dựng `DoiChieuBaoCaoService`; `DoiChieuDemTests` đăng ký `ICongDauVan`;
`NgayMoi()` của `ReportingCongKyChotHostTests` bỏ qua ngày cuối kỳ vòng quay. Lý do của dòng cuối: ca mới dùng thêm ngày nên
`TC53_nhap_lui_vao_ky_chot_*` (không tính vòng quay) nhận trúng Chủ nhật và `0014`. Đã đo tạm: ép ngày 14/01/2024 thì log ghi lệch
`vong-quay`, loại `SoDong`, khoá `T` (`D-723` (3), có từ lát `8`), không phải lỗi của `8c`.

### 36.3 Số đo

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error; 7 warning (bằng nền) |
| `dotnet test test/eCommerce.Tests` | 7343/7343 (nền 7320; bỏ 9 ca `D-768` (6), thêm 32 ca), 0 skip |
| `dotnet test test/eCommerce.IntegrationTests --filter "FullyQualifiedName~ReportingCongKyChot\|FullyQualifiedName~PostgreSqlWp26\|FullyQualifiedName~PostgreSqlWp33"` | 364/364, 0 skip, 13 phút 2 giây |
| `dotnet test test/eCommerce.IntegrationTests --list-tests` | 1519 ca (trước 8c: 1501; thêm 18) |

Bảng trên đo trước commit 2, chưa chạy cả bộ integration. Số đo sau commit do ORCH chạy (`N342`), cổng nhẹ
`tools/kiem-tat-ca.ps1` tại commit `b15e97ed`:

| Bước của cổng | Kết quả |
|---|---|
| 1–13 | Xanh: build; unit 7343/7343; cả bộ integration 1519/1519, 0 skip, 1518 giây; FE; OpenAPI không đổi |
| 14, `kiem-db.ps1` | **Đỏ**, exit 1: 24/25 bất biến đạt; `CusCustomers` `xoaMem=2` (2 khách thử `e2e_loy` trên DB dev, câu chờ người từ trước) |
| Sau 14 | **Chưa chạy** |

Vậy cổng kết thúc với exit khác 0. `NFR-013` (`D-745` (6)) **chưa đo lại** sau `8c`.

### 36.4 Đối chứng âm (`NC-486` … `NC-510`)

**Kết quả: 25/25 đỏ rồi khôi phục xanh.** `NC-489` chạy thử trước (đỏ 5/5 ca, không lỗi biên dịch, khôi phục xanh 5/5); 24 ca còn lại
(`NC-486` … `NC-488`, `NC-490` … `NC-510`) do ORCH chạy sau commit 2 (`N342`), script exit 0. Dòng bằng chứng từng ca nằm ở bảng
"Negative control" cuối tệp. Lô chạy bằng script tạm đã xoá sau khi chạy; script đối chứng âm từ chối chạy khi tệp đích chưa commit.

| Nhóm | Mã |
|---|---|
| `D-755` ⑥ sáu điều kiện | `NC-486` (đọc dấu vân dưới khoá), `NC-487`, `NC-488` (ô gộp, ô kênh đọc có theo dõi), `NC-489` (`xmin`), `NC-490` (phủ thiếu ngày), `NC-491` (đóng cả dòng mở sau), `NC-492` … `NC-495` (câu hỏi sổ cái) |
| `D-768` ⑥ (iii) | `NC-496`, `NC-497`; cùng `NC-492` … `NC-495` |
| `D-769` ⑥ | `NC-498` (bỏ so kỳ), `NC-499` (chỉ so `Id`), `NC-500` (fact mọi ngày), `NC-501` (B), `NC-502` (A) |
| Ca (C) … (F) | `NC-503` (C), `NC-504` (D), `NC-505`, `NC-506` (E), `NC-507` (F) |
| `D-755` (2) công tắc tắt | `NC-508` |
| `D-770` (thay `NC-126`) | `NC-509`, `NC-510` |

### 36.5 Chưa phủ / nợ

- `NFR-013`: **chưa đo lại** sau `8c` (`D-745` (6)).
- Cổng nhẹ tại `b15e97ed` chưa xanh: đỏ ở bước 14 (`kiem-db.ps1`, `CusCustomers` `xoaMem=2`), các bước sau chưa chạy (§36.3).
- Lượt cache lạnh của câu dấu vân và lượt ghi đồng thời lúc đọc dấu vân: chưa đo (`REP-003-arch` §11).
- `BoDongDaMo` (`TongThat` khi phần vượt trần trùng dòng lượt khác mở trong lúc chốt) không có ca: chỉ ảnh hưởng con số trong log của một
  giao dịch đằng nào cũng lùi.

## Negative control
| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-30 | NC-17 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:133 | await KetThucDoCongTacTatAsync(sp, runId); -> await Task.CompletedTask; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportRebuildWorkerRep003Tests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-18 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiTonKhoNgay.cs:108 | && await _soCai.GetEarliestOccurredAsync(_lucQuetUtc - BienQuetLai, dauNgayUtc, ct) is null) -> ) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BoGhiTonKhoNgayTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-19 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiTonKhoNgay.cs:107 | if (_soDuCuoiNgay is { } dangGiu && _ngayVuaTinh == ngay.AddDays(-1) -> if (_soDuCuoiNgay is { } dangGiu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~BoGhiTonKhoNgayTests | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-25 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:218 | D-738: bo loi goi dem o catch het han khoa dong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.D738 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-26 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:190 | D-738: dem ca nhanh dong khong con Queued | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.D738 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-27 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:303 | Lap tap ngay het han khoa: bo lock_timeout | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Lap_tap_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-28 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:332 | Bo ghi dong Failed cua loi truoc pha 1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Loi_truoc_khi_co_dong_luot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-29 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:286 | Bo ngay but toan som nhat khoi tap ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.D721_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-30 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:112 | D-737: bo loi goi lock_skipped o pha 1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.D737 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-31 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:110 | D-737: dem ca nhanh dong khong con Queued | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.D737 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-32 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:127 | Khoa report:rebuild ban: bo lock_skipped | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.Khoa_report_rebuild_ban | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-33 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:159 | Pha 2 het han khoa: bo lock_timeout | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Pha_2_het_han_khoa | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-34 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:159 | Pha 2: cong lock_skipped thay lock_timeout | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Pha_2_het_han_khoa | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-35 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:217 | D-740 iv: so gio trong ngay thay vi han cua ngay nhip | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.D740_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-36 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:422 | D-740 iv: xet da xong bang LastSuccessAtUtc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.D740_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-37 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:126 | D-740 ii: bo kiem khung truoc tenant sau | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.D740_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-38 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:124 | D-740 i: them dieu kien dung luot luc 05:00 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.D740_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-39 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:202 | Bo lan kiem khung thu hai truoc pha 1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Kiem_khung_lan_hai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-40 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:367 | Warning gop dem moi tenant chua xong dem nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Warning_gop | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-41 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:323 | Bo cau doc lai dong luot theo runId | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.TC48_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-43 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:186 | Bo doc lai moc duoi khoa lan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Host_khac_vua_xong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-42 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:166 | TC-48 v: lan L1 khong don dong Running ket (PostgreSQL that) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC48_v_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-44 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:422 | ORCH: dem nay da xong xet bang LastSuccessAtUtc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.D740 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-45 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:265 | ORCH: cua so doc lai co dinh, bo moc | dotnet test test/eCommerce.Tests --filter "FullyQualifiedName~ReportInventoryDailyWorkerTests.TC58_i\|FullyQualifiedName~ReportInventoryDailyWorkerTests.Cua_so_doc_lai" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-46 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:234 | ORCH: luot MotPhan van tien moc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Luot_MotPhan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-47 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:173 | REP-003-Q26: ha muc, rebuild het han khoa pha 2 chi Warning | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.Q26_Rebuild | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-48 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:173 | REP-003-Q26: giu Error cho moi loai luot (ma cu) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.Q26_Aggregate | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-49 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:167 | TC-47 ii: ha ca loi thuong cua luot Aggregate xuong Warning | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.Pha_2_loi_thuong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-50 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:234 | REP-003-Q27: bo LockKey o pha 3 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.Q27 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-51 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:46 | bo scope log cua ReportRebuildWorker | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportRebuildWorkerRep003Tests.Log_cua_nhip | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-52 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:51 | bo scope log cua ReportInventoryDailyWorker | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Log_cua_nhip | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-53 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:109 | bo LockKey o log bo nhip pha 1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.D737 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-54 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:306 | bo LockKey o log bo nhip luc lap tap ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Lap_tap_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-55 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:130 | bo LockKey khi khoa report:rebuild ban | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.Khoa_report_rebuild_ban | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-56 | modules/Reporting/eCommerce.Reporting.Application/ReportRebuildWorker.cs:222 | bo LockKey o nhanh D-738 (cong tac tat, khoa dong ban) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~LanL1MetricKhoaTests.D738 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-57 | modules/Reporting/eCommerce.Reporting.Application/DonLuotChet.cs:103 | bo LockKey o log bo nhip cua DonCuaLanAsync | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Khoa_dong_cua_luot_ket | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-111 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuDem.cs:123 | moc?.ReadThroughUtc is { } docToi -> moc?.LastSuccessAtUtc is { } docToi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~DoiChieuDemTests.Moc_lan_xong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-112 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:292 | _nhatKy.LogError( -> _nhatKy.LogInformation( | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D742_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-113 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhTonNgay.cs:124 | DieuChinh += x.SoLuong; -> DieuChinh += 0m; | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Lat5c_vii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-114 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiTonKhoNgay.cs:96 | await _chen.ChenAsync(dong, ct); -> await _anh.InsertManyAsync(dong, autoSave: true, cancellationToken: ct); | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Lat5c_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-115 | modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/ChenLo.cs:53 | if (dong.Any(x => x.TenantId != tenantId)) -> if (dong.Any(x => false)) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Lat5c_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-117 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:117 | [thay boi 8c] B1: bo cau kiem lai, luon dung so quet truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_but_toan_lui | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-118 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:117 | [thay boi 8c] B1: cau kiem lai bo moc dau ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_so_du_TRUOC | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-119 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:21 | [thay boi 8c] B1: bien kiem lai 15 phut con 5 phut | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_so_du_TRUOC | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-120 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:61 | [thay boi 8c] B1: luc quet lay SAU cau lenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_so_du_TRUOC | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-121 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:113 | [thay boi 8c] B1: khong bo so quet truoc sau khi dung | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_bo_so__so_quet_truoc_dung_mot_lan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-122 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:115 | [thay boi 8c] B1: bo dieu kien dung ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_bo_so__so_quet_cua_ngay_khac | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-123 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:122 | [thay boi 8c] B1: khong dat QuetLaiDuoiKhoa | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_lai_thi_log | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-124 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:60 | [thay boi 8c] B1: luot quet truoc cong vao BalanceMs | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~NFR013_log_chot_ky_xong__chi_sau_commit | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-125 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:260 | [thay boi 8c] B1: xin khoa 3201 truoc luot quet | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_so_du_TRUOC | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-126 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:538 | [thay boi 8c] B1: DurationMs gom ca luot quet truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_DurationMs | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-127 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:515 | [thay boi 8c] B1: bo dieu kien cong tac REP-003 khi quyet dinh quet truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC46_viii_dong_lech_mo | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-128 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:515 | B1: bo dieu kien co moc giao | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_khong_quet_truoc__co_moc_giao_tat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-129 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:515 | B1: to >= hom nay thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_khong_quet_truoc__ky_chua_ket_thuc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-130 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:522 | B1: giao khoang khong tinh dau mut | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_ky_da_chot_giao_khoang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-131 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:78 | [thay boi 8c] B1: khong bao gio quet truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_so_du_TRUOC | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-132 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:101 | [thay boi 8c] B1: bo qua bo so da chuan bi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_quet_so_du_TRUOC | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-133 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:101 | [thay boi 8c] B1: doi chieu tay cung quet truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~B1_doi_chieu_tay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-30 | NC-116 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:117 | [thay boi 8c] B1: bo cau kiem lai, luon dung so quet truoc (PostgreSQL that) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D744_viii_but_toan_lui | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-134 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:171 | [thay boi 8c] B2: BoDocTruocAsync khong cho tac vu doc truoc dung han | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_DungDocTruoc_huy | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-135 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:170 | [thay boi 8c] B2: BoDocTruocAsync khong huy tac vu doc truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_DungDocTruoc_huy | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-136 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:169 | [thay boi 8c] B2: luot doi chieu khong dung doc truoc o finally | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_luot_doi_chieu_loi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-137 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:113 | [thay boi 8c] B2: tao tac vu ke truoc khi tac vu hien tai xong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_bao_gio_hai_tac_vu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-138 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:121 | [thay boi 8c] B2: bo chan denNgay cua BatDocTruoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_doc_truoc_qua_denNgay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-139 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:121 | [thay boi 8c] B2: bo chan denNgay cua luot so | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_doc_truoc_qua_denNgay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-140 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:121 | [thay boi 8c] B2: doc truoc ca hom nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_doc_truoc_hom_nay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-141 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:208 | [thay boi 8c] B2: pham vi doc truoc khong doi ve tenant cua luot chot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_loi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-142 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:209 | [thay boi 8c] B2: UoW doc truoc khong requiresNew | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_loi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-143 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:209 | [thay boi 8c] B2: UoW doc truoc co giao dich | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_khong_loi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-144 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:86 | [thay boi 8c] B2: chot ky khong bat doc truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_chi_chot_ky_bat_doc_truoc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-146 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:104 | [thay boi 8c] B2: doi chieu tay cung bat doc truoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~D744_ix_chi_chot_ky_bat_doc_truoc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-145 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:86 | [thay boi 8c] B2: chot ky khong bat doc truoc (PostgreSQL that) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D744_ix_tac_vu_doc_truoc_loi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-147 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoTonKhoNgay.cs:222 | [thay boi 8c] B2: tac vu doc truoc nuot loi, tra anh ton rong (PostgreSQL that) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D744_ix_tac_vu_doc_truoc_loi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-148 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:292 | lat 6: dong dau theo OccurredAtUtc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dong_thu_hai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-149 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:291 | lat 6: bo luat dong dau | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dong_thu_hai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-150 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:296 | lat 6: keyset bo loai con lai cua don con tro | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Trang_keyset | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-151 | modules/Sales/eCommerce.Sales.Domain/AnhXaSuKienDon.cs:16 | lat 6: bang huy thieu CarrierCancelled | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003AnhXaVaGhepHoanTests.Anh_xa_huy | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-152 | modules/Sales/eCommerce.Sales.Domain/AnhXaSuKienDon.cs:20 | lat 6: PartiallyReturned tinh la hoan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003AnhXaVaGhepHoanTests.Anh_xa_hoan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-153 | modules/Sales/eCommerce.Sales.Domain/GhepKetQuaHoan.cs:42 | lat 6: ghep bo dong hoan mot phan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003AnhXaVaGhepHoanTests.Tu_choi__mot_phan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-154 | modules/Sales/eCommerce.Sales.Domain/GhepKetQuaHoan.cs:46 | lat 6: thua dong lich su van ghep | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003AnhXaVaGhepHoanTests.Lech_so_luong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-155 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:247 | lat 6: dong bat ky tinh la dong huy | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Don_ket_thuc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-156 | src/eCommerce.Application/Tax/UnclassifiedTaxSkuLookup.cs:52 | lat 6: SKU khong co bien the bi bo | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Thue_cung_luat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-157 | src/eCommerce.Application/Tax/UnclassifiedTaxSkuLookup.cs:62 | lat 6: khong loc phan loai theo hieu luc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Thue_cung_luat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-158 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:130 | lat 6: bo nhanh phieu ung vien theo luc gui lenh | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hoan_qua_cong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-159 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:165 | lat 6: ngay goc hoan qua cong lay luc gui lenh | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hoan_qua_cong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-160 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:109 | lat 6: moc he thong hoan tay lay ngay goc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hoan_tay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-161 | modules/Sales/eCommerce.Sales.Domain/AnhXaSuKienDon.cs:31 | lat 6: don dang hoan bo truc thuc hien | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003AnhXaVaGhepHoanTests.Don_dang_huy | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-162 | modules/Sales/eCommerce.Sales.Domain/AnhXaSuKienDon.cs:28 | lat 6: don dang huy bo CarrierCancelled | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003AnhXaVaGhepHoanTests.Don_dang_huy | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-163 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:251 | lat 6: don thieu ca hai dong dem hai lan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Don_thieu_ca | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-164 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:349 | lat 6: bo kiem id trung | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dau_vao_sai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-165 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:347 | lat 6: tu choi dung 1000 id | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Bien_hop_le | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-166 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:337 | lat 6: nhan PageSize 0 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dau_vao_sai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-167 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:359 | lat 6: nhan khoang rong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dau_vao_sai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-168 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:365 | lat 6: nhan moc gio Local | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dau_vao_sai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-169 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:330 | lat 6: su kien khong kiem khoang | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Dau_vao_sai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-170 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:88 | lat 6: trang vua khit van bao con | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Trang_keyset_nhieu_moc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-171 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:297 | lat 6: con tro bo su kien moc lon hon | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Trang_keyset_nhieu_moc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-172 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:292 | lat 6: cung CreationTime lay Id lon | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Cung_CreationTime | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-173 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:230 | lat 6: doi soat khong loc truc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Doi_soat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-176 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:163 | lat 6: loc hoan cong bo moc ghi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Hoan_qua_cong__hai_phieu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-178 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:155 | lat 6: ghep dong cua moi phieu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Hoan_qua_cong__hai_phieu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-179 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:210 | lat 6: khoan hoan mat shop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Hoan_qua_cong__hai_phieu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-182 | modules/ChannelHub/eCommerce.ChannelHub.Application/Directory/ChannelHubChannelDirectory.cs:41 | lat 6: bo tran 1000 shop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Danh_muc_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-183 | modules/ChannelHub/eCommerce.ChannelHub.Application.Contracts/Directory/IChannelDirectory.cs:30 | lat 6: DTO shop them token | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Danh_muc_shop | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-184 | src/eCommerce.Application/Tax/UnclassifiedTaxSkuLookup.cs:41 | lat 6: nhan SKU trang | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Thue_cung_luat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-174 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:231 | lat 6: doi soat tra trung don | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Doi_soat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-175 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:117 | lat 6: phieu ung vien bo moc ghi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Hoan_qua_cong__hai_phieu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-177 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:220 | lat 6: khoang hoan gom bien phai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Phieu_ung_vien | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-180 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:104 | lat 6: hoan tay bo moc ghi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Hoan_tay__nua_khoang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-181 | modules/ChannelHub/eCommerce.ChannelHub.Application/Directory/ChannelHubChannelDirectory.cs:49 | lat 6: tra moi shop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003CongLat6Tests.Danh_muc_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-185 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:13 | lat 6: cong don khong dang ky DI | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_resolve | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-186 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:54 | lat 6: don theo id bo loc tenant | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hai_tenant | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-187 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:257 | lat 6: su kien don tao bo loc tenant | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hai_tenant | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-188 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:229 | lat 6: doi soat bo loc tenant | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hai_tenant | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-189 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:241 | lat 6: dem thieu lich su bo loc tenant | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L6_hai_tenant | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-191 | modules/Reporting/eCommerce.Reporting.Application/DocTienHoan.cs:43 | lat 7a: UoW doc tien hoan khong tach rieng | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Doc_tien_hoan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-192 | modules/Reporting/eCommerce.Reporting.Application/DocTienHoan.cs:49 | lat 7a: bo cho nem khoan hoan sai du lieu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Khoan_hoan_hong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-193 | modules/Reporting/eCommerce.Reporting.Application/DocTienHoan.cs:51 | lat 7a: lyDo mat phieu sai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Khoan_hoan_hong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-194 | modules/Reporting/eCommerce.Reporting.Application/DocTienHoan.cs:52 | lat 7a: lyDo mat don sai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Khoan_hoan_hong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-195 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:84 | lat 7a: loai su kien cua anh chot khi tinh o | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Ngay_da_chot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-196 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:84 | lat 7a: bo luat doi ngay sau chot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Ngay_da_chot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-197 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:99 | lat 7a: tra don qua tran 1000 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Hon_1000_don | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-198 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:130 | lat 7a: chi doc mot trang su kien | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Su_kien_qua_mot_trang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-199 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:70 | lat 7a: khong hoi SKU chua phan loai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC57_so_SKU | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-200 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:90 | lat 7a: lay ca fact ban le | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Fact_ban_le | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-201 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:154 | lat 7a: bo canh bao khac VND | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Don_khac_VND | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-202 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiHieuSuatKenh.cs:44 | lat 7a: bo cong ky da chot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Ghi_ngay_da_chot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-203 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiHieuSuatKenh.cs:51 | lat 7a: ngay het nguon khong xoa o | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Ngay_khong_con_nguon | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-204 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiHieuSuatKenh.cs:51 | lat 7a: xoa lan sang ngay sau | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Ngay_khong_con_nguon | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-205 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiHieuSuatKenh.cs:43 | lat 7a: bo khoa o | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Doc_nguon_sau | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-206 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:164 | lat 7a: o san khong co tien van tam tinh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Kenh_san_khong_co | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-207 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:164 | lat 7a: kenh web cung tam tinh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.O_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-208 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:157 | lat 7a: AOV lam tron chan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.AOV_nua_don_vi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-209 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:166 | lat 7a: COD trong coi nhu khong thu ho | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC57_co_COD | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-210 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:167 | lat 7a: bo trang thai lech doi soat | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC57_co_COD | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-211 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:161 | lat 7a: dem thieu phi san ca don khong shop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.O_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-212 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:160 | lat 7a: phi ship 0 coi la thieu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.O_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-213 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:136 | lat 7a: tru tien hoan vao doanh thu rong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC16_tien_hoan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-214 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:132 | lat 7a: so cap don cong theo dong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Don_nhieu_dong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-215 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:105 | lat 7a: mat o chi co so dem | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Nhom_dem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-216 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:106 | lat 7a: mat o chi co tien hoan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Nhom_dem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-217 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:92 | lat 7a: bo qua don khong doc duoc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Don_co_fact | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-218 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/NgayDemSuKien.cs:23 | lat 7a: ghi dung luc chot ky goc bi doi ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.NgayDemSuKien | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-219 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/NgayDemSuKien.cs:31 | lat 7a: khong so gio chot cua ky ngay ghi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.NgayDemSuKien | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-220 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/NgayDemSuKien.cs:28 | lat 7a: ngay ghi theo UTC | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.NgayDemSuKien_ngay_ghi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-221 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhLaiGop.cs:77 | lat 7a: LG2 trong khi thieu phi ship | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC33 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-222 | modules/Reporting/eCommerce.Reporting.Domain/VanHanh/KhoangChot.cs:69 | lat 7a: chan ca hom nay (D-739) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.REP003_R5_HieuSuatKenh_va_BanHang_rebuild_duoc_hom_nay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-223 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:100 | lat 7a: bo chan ngay chua toi (D-739) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.REP003_R5_HieuSuatKenh_ngay_chua_toi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-231 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhOKenh.cs:168 | lat 7a D-747: dem SKU chua phan loai theo dong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC57_so_SKU | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-224 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:156 | lat 7a D-748: bo phieu mat het lan hoan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Cong__co_dong_ket_qua | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-225 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:204 | lat 7a D-749: bo qua khoan khong doc duoc phieu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Cong__khong_doc_duoc_phieu | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-226 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:211 | lat 7a D-750: lui ve kenh cua phieu, shop trong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.Cong__khong_doc_duoc_don | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-227 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:171 | lat 7a D-729: hoan qua cong lay moc gui lenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhTests.TC16_tien_hoan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-190 | modules/Reporting/eCommerce.Reporting.Application/DocTienHoan.cs:43 | lat 7a: UoW doc tien hoan ha xuong ReadCommitted | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L7a_ket_qua_cong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-228 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:211 | lat 7a D-750 (PG): lui ve kenh cua phieu | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L7a_bo_ghi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-229 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:156 | lat 7a D-748 (PG): bo phieu mat het lan hoan | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L7a_cong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-230 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:204 | lat 7a D-749 (PG): bo qua khoan khong doc duoc phieu | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~REP003_L7a_cong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-232 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:50 | lat 7b: phan a,b,d dua ca ngay da chot vao Ghi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Phan_a_b_d | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-233 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:62 | lat 7b: phan c khong tach su kien anh chot sang ChiSo | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Phan_c | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-234 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:65 | lat 7b: phan c loc im lang ngay DaChot khoi Ghi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Phan_c__moc_sau_chot_ky_hai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-235 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:82 | lat 7b: phan e lay ca su kien trung ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Phan_e__bo_su_kien | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-236 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:82 | lat 7b: phan e lay ca ngay goc ngoai ky | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Phan_e__bo_su_kien | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-237 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:60 | lat 7b: ngay goc tinh theo UTC | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Phan_c_va_e__ngay_goc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-238 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/SoSanhOKenh.cs:15 | lat 7b: o mang phi san thuc te van coi la giong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.O_dang_luu_co_phi_san | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-239 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/SoSanhOKenh.cs:48 | lat 7b: khong lam tron ve thang cot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Giong_het | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-240 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/SoSanhOKenh.cs:35 | lat 7b: ngay giong het bo qua co CodUnreconciled | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Khac_mot_cot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-241 | modules/Reporting/eCommerce.Reporting.Domain/ReportingSettingDefinitionProvider.cs:35 | lat 7b: bo cong tac KenhTrongNgay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Kenh_trong_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-242 | modules/Reporting/eCommerce.Reporting.Domain/ReportingSettingDefinitionProvider.cs:35 | lat 7b: nhip 15 phut van chay trong ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TapNgayKenhTests.Kenh_trong_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-243 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:227 | lat 7b: khong bo ngay giong het | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Du_lieu_khong_doi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-244 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:227 | lat 7b: bo ca ngay DaChot giong het | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ngay_DaChot_trong_tap_ghi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-245 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:156 | lat 7b: tap rong thi moc khong tien | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Du_lieu_khong_doi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-246 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:190 | lat 7b: luot loi van tien moc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ngay_doi_thuoc_K2 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-247 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:212 | lat 7b: cua so khong tinh tu moc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Cua_so_tinh_tu_moc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-248 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:162 | lat 7b: bo kiem khung lan hai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ban_dem__lap_tap_xong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-249 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:150 | lat 7b: bo kiem lai DaXong duoi khoa | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ban_dem__Host_khac | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-250 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:85 | lat 7b: lan trong ngay bo qua cong tac L2 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Cong_tac_L2 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-251 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:85 | lat 7b: bo qua cong tac REP-003 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Cong_tac_REP003 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-252 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:120 | lat 7b: khoa ban khong cong lock_skipped | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Khoa_lan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-253 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:130 | lat 7b: loi nghiep vu khong ghi dong Failed | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Tinh_thu_nem_0005 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-254 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:55 | lat 7b: bo phan a | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Phan_a__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-255 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:56 | lat 7b: bo phan b | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Phan_b__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-256 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:94 | lat 7b: phan c bo tien hoan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Phan_c__chi_co_khoan_hoan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-257 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:60 | lat 7b: bo phan d | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Chi_co_CodUnreconciled | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-258 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:62 | lat 7b: bo phan e | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Phan_e__mo_lai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-259 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:122 | lat 7b: phan e khong thay ky mo lai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Phan_e__mo_lai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-260 | modules/Reporting/eCommerce.Reporting.Application/ReportingAggregationWorker.cs:82 | lat 7b: worker tong hop khong dat gauge kenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Nhip_worker_tong_hop | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-261 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:387 | lat 7b: worker dem khong dat gauge kenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.Gauge__worker_dem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-262 | modules/Reporting/eCommerce.Reporting.Application/ReportingAggregationWorker.cs:78 | lat 7b (PG): nhip worker khong goi lan kenh | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_nhip_du | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-263 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:141 | lat 7b (PG): worker dem chay lan kenh ca khi trong ngay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_mac_dinh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-264 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:126 | lat 7b (PG): worker dem khong chay lan kenh khi tat cong tac | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_cong_tac | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-265 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/NgayDemSuKien.cs:31 | lat 7b (PG): khong so moc voi K2 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_ky_chot_3 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-266 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:65 | lat 7b (PG): loc het ngay DaChot khoi tap | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_ky_chot_4 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-267 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:227 | lat 7b (PG): khong bo ngay giong het | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_tren_Host_that | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-268 | modules/Reporting/eCommerce.Reporting.Application/ReportingAggregationWorker.cs:78 | lat 7b (PG): luot REP-002 bo thi lan kenh khong chay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L2_luot_REP002 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-269 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:237 | lat 7b: bo catch tinh thu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Tinh_thu_BusinessException__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-270 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:237 | lat 7b: tinh thu nuot moi Exception | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Tinh_thu_loi_khong_phai_BusinessException__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-271 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:228 | lat 7b: ngay DaChot cung duoc bo vi giong het | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ngay_DaChot_trong_tap_ghi__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-272 | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:232 | lat 7b: khong bo ngay giong het | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Du_lieu_khong_doi__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-273 | modules/Reporting/eCommerce.Reporting.Application/BoSo/PhanDoiChieuDemHieuSuatKenh.cs:44 | lat 7b: L3 bo tap ChiSo | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ky_chot_2__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-274 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:91 | lat 7b: tinh o va bo so bo su kien ThuocAnhChot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Ky_chot_1__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-275 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:40 | lat 7b: bo so so ca UnclassifiedTaxSkuCount | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.COD_doi_soat_va_phan_loai_thue | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-276 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:40 | lat 7b: bo so so ca CodUnreconciled | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.COD_doi_soat_va_phan_loai_thue | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-277 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:35 | lat 7b: bo so khong so tien hoan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_bi_sua__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-278 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:74 | lat 7b: bo so khong so phi san thuc te | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_bi_sua__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-279 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:126 | lat 7b: mot ve trong coi la khop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_bi_sua__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-280 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:77 | lat 7b: bo phep so Sigma kenh voi o doanh thu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_doanh_thu_khac__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-281 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:91 | lat 7b: o doanh thu cu khong co cot phi van bi so | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_doanh_thu_cu_khong_co_cot_phi__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-282 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:58 | lat 7b: bo so khong thay o thieu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_thieu_o_kenh__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-283 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DoiChieuOKenh.cs:58 | lat 7b: bo so khong thay o thua | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.REP003_doi_chieu_chi_dinh_HieuSuatKenh__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-284 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoHieuSuatKenh.cs:42 | lat 7b: bo so so ca hom nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_hom_nay__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-285 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoHieuSuatKenh.cs:54 | lat 7b: bo so khong khai loai GiaTri da kiem | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_vua_ghi__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-286 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoHieuSuatKenh.cs:47 | lat 7b: khoan hoan sai du lieu thi bo qua ngay (D-749, D-750) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_khoan_hoan_khong_doc_duoc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-287 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocOKenh.cs:88 | lat 7b: khong dua phi ship thuc tra vao phep so tong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.BoSo_o_vua_ghi__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-288 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:258 | lat 7b: R4 thieu HieuSuatKenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.TC46_doi_chieu_khong_chi_dinh__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-289 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:259 | lat 7b: cong tac tat van doi chieu kenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.TC46_doi_chieu_khong_chi_dinh__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-290 | modules/Reporting/eCommerce.Reporting.Application/BoSo/PhanDoiChieuDemHieuSuatKenh.cs:54 | lat 7b: bo loi goi dem don thieu lich su | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.D751_i_ii__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-291 | modules/Reporting/eCommerce.Reporting.Application/BoSo/PhanDoiChieuDemHieuSuatKenh.cs:52 | lat 7b: cua so dem 3 ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.D751_i_ii__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-292 | modules/Reporting/eCommerce.Reporting.Application/BoSo/PhanDoiChieuDemHieuSuatKenh.cs:53 | lat 7b: cua so dem khong dai theo cua so doc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.D751_cua_so_dai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-293 | modules/Reporting/eCommerce.Reporting.Application/BoSo/PhanDoiChieuDemHieuSuatKenh.cs:56 | lat 7b: 0 don van log va metric | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.D751_iv__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-294 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuDem.cs:183 | lat 7b: phat log va metric truoc khi commit dong luot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.D751_iii__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-295 | modules/Sales/eCommerce.Sales.Application/Reporting/OrderReportReader.cs:166 | lat 7b: hoan qua cong lay gio gui lenh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.D729_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-296 | modules/Reporting/eCommerce.Reporting.Application/BoSo/PhanDoiChieuDemHieuSuatKenh.cs:44 | lat 7b (PG): L3 bo tap ChiSo, huy commit sau luc chot | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.L3_ky_chot_2__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-253b | modules/Reporting/eCommerce.Reporting.Application/LanHieuSuatKenh.cs:131 | lat 7b: loi nghiep vu khong ghi dong Failed (chay lai NC-253) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003LanKenhTests.Khoan_hoan_sai_du_lieu__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-297 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:166 | lat 8 D-752 (i): nguong Fast <= thanh < | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D752_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-298 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:167 | lat 8 D-752 (i): nguong Moving <= thanh < | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D752_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-299 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:168 | lat 8 D-752 (i): nguong Slow <= thanh < | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D752_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-300 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:158 | lat 8 D-576 (4): bo nhanh Dead theo so luong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D576_4_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-301 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:125 | lat 8 D-576 (2): so luong 0 khong con gia tri 0 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.TC28_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-302 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:133 | lat 8 TC-28 (i): sai cong thuc vong quay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.TC28_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-303 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:137 | lat 8 TC-28 (vii): cat thay vi lam tron ngay ton | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.TC28_vii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-304 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:146 | lat 8 D-576 (3): gia von van ghi khi thieu gia tri | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.TC13_D576_3_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-305 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:78 | lat 8 D-724: bo qua dong ban trong kho | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.TC55_D724_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-306 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:94 | lat 8 5.4: thieu anh cuoi ky khong con la thieu | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D576_thieu_anh_cuoi_ky | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-307 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:94 | lat 8 D-753: bo co dau ky chua biet | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D753_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-308 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/KyVongQuay.cs:41 | lat 8 D-723: sai thang cuoi quy | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.BR002_D723_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-309 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayVongQuay.cs:26 | lat 8 D-723 (4): nhan ky ket thuc hom nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D723_4_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-310 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayVongQuay.cs:32 | lat 8 D-723 (4): ngay doi cham ky dang chay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D723_4_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-311 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayVongQuay.cs:35 | lat 8 5.4: anh ton Tu-1 khong cham ky | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D723_anh_ton_vua_ghi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-312 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayVongQuay.cs:43 | lat 8 D-723 (1): khong bo o cua ky da chot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D723_1_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-313 | modules/Reporting/eCommerce.Reporting.Domain/ReportingSettingDefinitionProvider.cs:60 | lat 8 D-752: nhan nguong khong tang dan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayTests.D752_setting_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-314 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:131 | lat 8 D-753: bo dieu kien dung ngay F | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D753_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-315 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:149 | lat 8 D-753: bo dieu kien so cai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D753_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-316 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:114 | lat 8 D-753: F = PeriodStart bi coi la giua ky | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D753_iv_F_bang_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-317 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:114 | lat 8 D-753: bo dieu kien khong co anh truoc ky | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D753_iv_tenant_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-318 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:147 | lat 8 D-753: moc truoc F theo gio UTC | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D753_i_moi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-319 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:142 | lat 8 D-753: bo ve ton dau ngay F khac 0 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D753_i_ban_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-320 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:102 | lat 8 D-576 (2): so du dau lay sai anh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D576_2_so_du_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-321 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiVongQuay.cs:53 | lat 8 D-723 (2): xoa o theo PeriodStart | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.TC54_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-322 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiVongQuay.cs:45 | lat 8 BR-002: bo ghi khong chan ky da chot | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.TC54_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-323 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiVongQuay.cs:42 | lat 8 khoa 3204: bo khoa o | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.TC54_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-324 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:114 | lat 8 D-752: luon so MovementClass | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D752_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-325 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:114 | lat 8 D-752: bo han phep so MovementClass | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D752_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-326 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:90 | lat 8 D-723 (3): thieu dong khong con la lech | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.TC54_v_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-327 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:96 | lat 8 BR-008: bo dong thua | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D723_dong_thua_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-328 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:43 | lat 8 D-723 (4): so ca ngay hom nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.D723_4_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-329 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:126 | lat 8 5.6: FactKey mat tien to loai ky | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.BR008_D752_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-330 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:111 | lat 8 D-752 (iv): khong so DaysOfInventory | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.BR008_D752_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-331 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:122 | lat 8 BR-009: mot ve trong coi la khop | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayGhiSoTests.BR009_D728_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-332 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:89 | lat 8 5.3: khong cho anh ton dem nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.D740_anh_ton_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-333 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:227 | lat 8 5.4: khong tinh ky thieu dong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.D723_lan_dau_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-334 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:256 | lat 8 5.4: tinh qua checkpoint cua luot anh ton | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.D723_chi_tinh_toi_checkpoint_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-335 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:248 | lat 8 5.4: bo qua luot rebuild anh ton | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.D723_anh_ton_vua_ghi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-336 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:204 | lat 8 5.4: gia von doi khong cham ky | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.D723_o_doanh_thu_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-337 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:177 | lat 8 5.3: moc tien khi luot loi | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.Ghi_loi__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-338 | modules/Reporting/eCommerce.Reporting.Application/LanVongQuay.cs:267 | lat 8 D-740: chay ngoai khung gio | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003VongQuayLanTests.D740_het_khung_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-339 | modules/Reporting/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs:126 | lat 8: worker khong goi lan vong quay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~ReportInventoryDailyWorkerTests.VongQuay_chay_sau_anh_ton_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-340 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:260 | lat 8 R4: danh sach mac dinh thieu VongQuay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.TC46_doi_chieu_khong_chi_dinh__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-341 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:93 | lat 8 D-723 (4): rebuild VongQuay toi hom nay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.REP003_R5_rebuild_toi_hom_nay_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-342 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiVongQuay.cs:53 | lat 8 (PG) D-723 (i): xoa o theo PeriodStart | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC54_i_D723_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-343 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:260 | lat 8 (PG) D-723 (iii): chot ky khong so VongQuay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC54_ii_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-344 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:114 | lat 8 (PG) D-752 (ii): luon so MovementClass | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D752_ii_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-345 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs:114 | lat 8 (PG) D-752 (iii): bo han phep so MovementClass | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D752_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-346 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:94 | lat 8 (PG) D-753 (i): bo co dau ky chua biet | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D753_i_ii_v_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-347 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:131 | lat 8 (PG) D-753 (ii): bo dieu kien dung ngay F | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D753_i_ii_v_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-348 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs:149 | lat 8 (PG) D-753 (iii): bo dieu kien so cai | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D753_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-349 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs:78 | lat 8 (PG) D-724: bo qua dong ban trong kho | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC55_D724_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-350 | modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/CongGhiVongQuay.cs:30 | lat 8 (PG) cong ghi: sai cot DaysOfInventory | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Lat8_cong_ghi_vong_quay__doc_lai_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-351 | modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/CongGhiVongQuay.cs:39 | lat 8 (PG) cong ghi: CacCot thieu TenantId | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Lat8_cong_ghi_vong_quay__doc_lai_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-352 | modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/ChenLo.cs:53 | lat 8 (PG) cong ghi: nhan dong tenant khac | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Lat8_cong_ghi_vong_quay__ngoai_giao_dich_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-353 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:86 | [thay boi 8c] lat 8 (PG) D-746: chot ky doc tuan tu (pool day van chot) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D746_pool_day_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-354 | modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs | lat 8b D-754: ctor OrderLine ve IRepository | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D754_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-355 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoBanHang.cs | lat 8b D-754: agg ve IRepository | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D754_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-356 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs | lat 8b D-754: agg ve IRepository | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D754_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-357 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoHieuSuatKenh.cs | lat 8b D-754: o ve IRepository | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D754_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-358 | modules/Reporting/eCommerce.Reporting.Application/BoNapDon.cs | lat 8b D-754: chieu fact ve GetListAsync | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~D754_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-31 | NC-359 | modules/Reporting/eCommerce.Reporting.Application/ZzNcDocDonLa.cs | lat 8b D-754: them tep la doc IReadOnlyRepository<Order> | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~TC02_TC76 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-369 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:65 | Quyen: bo GrossMargin o app service /cost | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_D757_quyen | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-370 | src/eCommerce.HttpApi/Controllers/InventoryTurnoverReportsController.cs:52 | Quyen: bo GrossMargin o controller /slow-moving/cost | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_D757_quyen | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-371 | modules/Reporting/eCommerce.Reporting.Application.Contracts/InventoryTurnoverDtos.cs:141 | TC-44: DTO chi-xem co thuoc tinh tien | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_DTO | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-372 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:358 | TC-20: nhan ky tuong lai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC20_ky_tuong_lai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-373 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:93 | REP-003-arch 6.4: cho quet ca bang ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC20_ton_theo_ngay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-360 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:151 | D-757 (i): dong khong ban xuong cuoi | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D757_i_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-361 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:161 | D-757 (ii): bo ve xep dong trong gia tri | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D757_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-362 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:342 | D-758 (i): bo ve lui mot ngay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D758_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-363 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:345 | D-758 (iii): lui chung ca phep chieu VongQuay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D758_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-364 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:276 | D-759 (2): xet gia von theo bo loc SKU | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D759_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-365 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:326 | D-724 (3): dem ca dong co kho | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D724_dem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-366 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:393 | D-758 (vi): dem ca dong lech da dong | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D758_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-367 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:194 | D-576 (4): dem ca SKU Unclassified het ton | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D757_i_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-368 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:253 | Tien: InventoryValueAmount lay gia tri dau ky | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Vong_quay__loc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-374 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:69 | D-760 (i): bo GrossMargin o app service summary/margin | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.TC44_D760_quyen | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-375 | src/eCommerce.HttpApi/Controllers/ChannelPerformanceReportsController.cs:46 | D-760 (i): bo GrossMargin o controller summary/margin | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.TC44_D760_quyen | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-380 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:111 | D-761: bo ve (a) ky khong o nao | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.D761_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-384 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:72 | D-760 (iv): kenh thieu gia von len dau | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.D760_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-385 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:154 | AOV: binh quan cac AOV ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.AOV_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-386 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:172 | Phi san trong het thanh 0 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.Phi_san | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-387 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:89 | Xu huong: khong cat hai dau khoang | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.TheoKy__ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-388 | modules/Reporting/eCommerce.Reporting.Application.Contracts/ChannelPerformanceDtos.cs:135 | TC-44: DTO chi-xem co thuoc tinh GrossMargin | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.TC44_D760_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-376 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:157 | D-760 (iii): SUM bo qua o thieu gia von (LG2) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC39_v_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-389 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:167 | TC-20: nhan ngay mai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003KenhDocTests.TC20_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-377 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:235 | D-761: chi doc o trong khoang doc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D761_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-378 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:239 | D-761: bo loc nguon DonHang | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D761_iii_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-379 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:111 | D-761: bo ve (b) doanh thu don hang | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D761_iii_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-381 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:224 | HasOpenMismatch: bo loc phep chieu | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D760_HasOpenMismatch | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-382 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:224 | HasOpenMismatch: dem ca dong da dong | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D760_HasOpenMismatch | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-383 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:72 | D-760 (iv): summary/margin xep theo doanh thu rong | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D760_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-390 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/GopOKenh.cs:152 | TC-59: tong hoan khong phai tong cac o | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC59_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-391 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:278 | TC-59: tru tien hoan vao doanh thu rong | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC59_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-392 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:293 | Tien: doi cho LG1 va LG2 o dong ngay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Kenh__loc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-393 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:114 | Phan trang: bo Skip/Take | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Kenh__loc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-394 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:187 | Loc: bo loc shop | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.Kenh__loc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-395 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:346 | cong moi cap roi moi chia nhom | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-396 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:247 | bo buoc dung o ngay thieu anh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_iv_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-397 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:301 | moc tu30: >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-398 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:302 | moc tu60: >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-399 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:304 | moc tu90: >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-400 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:295 | moc tuGan (D-180): >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-401 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:302 | moc tu30 cua nhom 2: < thanh <= | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-402 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:304 | moc tu60 cua nhom 3: < thanh <= | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-403 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:306 | moc tu90 cua nhom 4: < thanh <= | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-404 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:328 | cau tren 180: <= truocDo thanh < | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_bien_nhom_tuoi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-405 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:328 | cau tren 180: >= tuNgay thanh > | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_ii_moi_mep | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-406 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:328 | cau tren 180: bo chan duoi tuNgay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D762_4_lich_su_dai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-407 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TinhTuoiTon.cs:61 | don phan du vao tren 180 ngay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonTests.Tinh__lay_tu_nhom | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-408 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:245 | bo hoi lai ca tenant khi cap mau thieu dong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_x_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-409 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:204 | ReadModelBeforeChannelReport luon false | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_viii_ReadModel | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-410 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:199 | ReadModelBeforeChannelReport xet ca khi co anh | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_viii_ReadModel | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-411 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:263 | dieu kien co nhap: bo ReturnQty | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_ba_cot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-412 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:301 | tong nhom 0-30: bo ReturnQty | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_ba_cot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-413 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:330 | tong tren 180: bo TransferInQty | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_ba_cot | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-414 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:327 | cau tren 180: bo loc kho | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.D762_1_loc_kho | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-415 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:323 | chi doc lo SKU dau | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D762_6_hon_2000 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-416 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:210 | HasOpenMismatch: >= tuNgay thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_viii_HasOpenMismatch | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-417 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:209 | HasOpenMismatch: bo loc phep chieu TonKhoNgay | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_viii_HasOpenMismatch | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-418 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:166 | go Authorize o method app service aging | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_D757 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-419 | src/eCommerce.HttpApi/Controllers/InventoryTurnoverReportsController.cs:58 | go Authorize o action aging | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_D757 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-397 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:298 | D-763 lam lai: moc tu30 >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-398 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:299 | D-763 lam lai: moc tu60 >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-399 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:301 | D-763 lam lai: moc tu90 >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-400 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:303 | D-763 lam lai: moc tu180 >= thanh > | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-401 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:299 | D-763 lam lai: nhom 2 < tu30 thanh <= | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-402 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:301 | D-763 lam lai: nhom 3 < tu60 thanh <= | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-403 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:303 | D-763 lam lai: nhom 4 < tu90 thanh <= | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-404 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:305 | D-763 lam lai: nhom tren 180 mat ngay tuoi 181 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.TC56_ii_bien_nhom_tuoi | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-405 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:292 | D-763 lam lai: >= tuNgay thanh > | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_ii_moi_mep | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-406 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:292 | D-763 lam lai: bo chan duoi >= tuNgay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D762_4_lich_su_dai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-414 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:293 | D-763 lam lai: nhap cua kho khac lot vao cap (bo kho khoi khoa gop va khoa tra) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TuoiTonAppServiceTests.D762_1_loc_kho | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-415 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:305 | D-763 lam lai: cau gop chi tra 2000 cap dau | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D762_6_hon_2000 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-420 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:310 | TC-56 (xi): them lai vong doc theo lo 2000 SKU moi kho | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_xi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-421 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:303 | TC-56 (xii): bo >= tu180 cua nhom 91-180 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_xii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-422 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:305 | D-763: nhom tren 180 < tu180 thanh <= | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC56_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-423 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/BoGhiHieuSuatKenh.cs:43 | await _khoa.GiuOAsync(Projection, ngay, ct); -> await Task.CompletedTask; | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC47_' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-424 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:137 | var kyChot = await _congKyChot.GiuDeGhiAsync(ct); -> var kyChot = await _congKyChot.DocKyDaChotAsync(ct); | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC42_iii_kenh\|FullyQualifiedName~ReportingCongKyChotHostTests.TC42_iv_kenh' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-425 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TapNgayKenh.cs:77 | foreach (var suKien in nguon.SuKienKyDoi) -> foreach (var suKien in nguon.SuKienKyDoi.Take(0)) | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC58_iii' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-426 | modules/Reporting/eCommerce.Reporting.Application/BoGhi/DocTapNgayKenh.cs:70 | x.Nguon == NguonBaoCao.DonHang && x.AggregatedAtUtc >= dauUtc -> x.Nguon == NguonBaoCao.BanLe && x.AggregatedAtUtc >= dauUtc | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC50_i_' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-427 | modules/Reporting/eCommerce.Reporting.Application/KhungLuotChay.cs:188 | break; -> continue; | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC41_iv_' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-429 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:210 | kq.IsIntraday = _tuyChon.Value.BaoCaoTonKhoKenh && await LanHieuSuatKenh.LaTrongNgayAsync(SettingProvider); -> kq.IsIntraday = _tuyChon.Value.BaoCaoTonKhoKenh; | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC30_man_kenh' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-430 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:201 | && x.JobName != RepRunLog.TenJob.Reconcile) -> ) | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.Kenh_LatestRunStatus' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-428 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/NgayDemSuKien.cs:23 | if (mocHeThongUtc <= kyGoc.ChotLucUtc) -> if (mocHeThongUtc < DateTime.MinValue) | dotnet test test/eCommerce.IntegrationTests --filter 'FullyQualifiedName~ReportingCongKyChotHostTests.TC41_iii_huy' | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-431 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:232 | Xuat ton kho: bo quyen xem o app service | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC44_D766_i | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-432 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:108 | Xuat kenh: bo quyen xem o app service | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC44_D766_i | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-433 | src/eCommerce.HttpApi/Controllers/ReportsController.cs:165 | Xuat ton kho: bo quyen xem o controller | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC44_D766_i | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-434 | src/eCommerce.HttpApi/Controllers/ReportsController.cs:173 | Xuat kenh: bo quyen Export o controller | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC44_D766_i | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-435 | src/eCommerce.HttpApi/Controllers/ReportsController.cs:158 | Drift: bo DriftInspect o controller | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC36_D184 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-436 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:471 | Drift: app service chi doi quyen doc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_khoang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-437 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:239 | Tep ton kho: bo kiem GrossMargin | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_ton_kho | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-438 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:122 | Tep kenh: bo kiem GrossMargin | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-439 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepTonKho.cs:134 | Tong tien bo qua dong thieu gia von | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC39_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-440 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepTonKho.cs:58 | Cot gia von hien ca khi khong co quyen | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.D766_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-441 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/ChuTrongTep.cs:25 | O so chua biet ghi 0 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.TC39_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-442 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepHieuSuatKenh.cs:88 | TC-59: cot tien da hoan cua dong ghi 0 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-443 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepHieuSuatKenh.cs:13 | TC-59: nhan tien hoan chi con ten cot, mat ba y | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-444 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/XlsxDonGian.cs:117 | Chuoi bat dau bang = thanh cong thuc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat10Tests.Chuoi_giong_cong_thuc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-445 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:302 | Tep kenh doc khong tren mot anh | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC24_tep_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-446 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:647 | Tep ton kho doc khong tren mot anh | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC24_tep_ton_kho | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-447 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:135 | Tep kenh khong ghi RunId cua o | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC24_tep_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-448 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:126 | TC-12: tep kenh tat loc tenant | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-449 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:530 | Drift ghi dong lech va dong luot | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_D184_nguon_lech | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-450 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:519 | Drift khong chan khi lan dang giu khoa | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_lan_cung | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-451 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:486 | Drift nhan 32 ngay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_khoang | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-452 | modules/Reporting/eCommerce.Reporting.Application/DonChiTietNgayService.cs:116 | Cau dem tinh ca dung moc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC34_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-453 | modules/Reporting/eCommerce.Reporting.Application/DonChiTietNgayService.cs:94 | Them lenh xoa vao service | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC34_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-454 | modules/Reporting/eCommerce.Reporting.Domain/ReportingSettingDefinitionProvider.cs:49 | Bo kiem so thang am | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC34_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-455 | modules/Reporting/eCommerce.Reporting.Domain/BaoCao/MocLuuChiTiet.cs:17 | Setting 0 khong con la tat | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC34_i_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-456 | modules/Reporting/eCommerce.Reporting.Application/DonChiTietNgayService.cs:106 | Nhan reason cua metric sai | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC34_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-457 | modules/Reporting/eCommerce.Reporting.Application/ReportDetailRetentionWorker.cs:73 | Worker dem lai moi nhip | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC34_worker | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-458 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:595 | Drift khong cat o tran 200 | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_tran_200 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-01 | NC-459 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:590 | Drift dem tong theo phan da cat | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_tran_200 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-460 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:594 | Co cat tran bi nhom sau ghi de | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_tran_200 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-461 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:594 | Dung 200 dong da bao cat | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_tran_200 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-462 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoHieuSuatKenh.cs:42 | Hom nay van so hieu suat kenh | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_hom_nay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-463 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:585 | Ngay khong so duoc tinh la da so | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_hom_nay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-464 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:495 | Drift nhan ngay tuong lai | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_0002 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-465 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:476 | Drift tu dien denNgay khi thieu | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_0002 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-466 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:482 | Drift nhan khoang nguoc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_0002 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-467 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:503 | Drift bo chan 0013 khi cong tac tat | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_cong_tac_tat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-468 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:512 | Drift de trong khong theo cong tac | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC36_cong_tac_tat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-469 | modules/Inventory/eCommerce.Inventory.Application/Reporting/WarehouseNameLookup.cs:45 | loc IsActive trong GetAllAsync | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.D767_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-470 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:234 | bo quyen xem o GetWarehousesAsync cua app service | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_D757 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-471 | src/eCommerce.HttpApi/Controllers/InventoryTurnoverReportsController.cs:64 | bo quyen xem o route warehouses cua controller | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003TonKhoDocAppServiceTests.TC44_D757 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-472 | src/eCommerce.HttpApi/Controllers/InventoryTurnoverReportsController.cs:64 | route warehouses doi them quyen kho | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.D767_ii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-473 | modules/Inventory/eCommerce.Inventory.Application/Reporting/WarehouseNameLookup.cs:41 | loc IsActive trong GetByIdsAsync | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.D767_v_tep_ton_kho__ma | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-474 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepTonKho.cs:129 | bo o RunId trong cua dong Tong | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.D767_v_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-475 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:247 | khong tra ten cua kho dang loc khi tep khong co dong cua no | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.D767_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-476 | modules/Inventory/eCommerce.Inventory.Application/Reporting/WarehouseNameLookup.cs:30 | bo kiem tran 1000 id | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.D767_vii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-477 | modules/Inventory/eCommerce.Inventory.Application/Reporting/WarehouseNameLookup.cs:35 | rong van chay truy van | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.D767_vii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-478 | modules/Inventory/eCommerce.Inventory.Application/Reporting/WarehouseNameLookup.cs:51 | xep theo OrdinalIgnoreCase thay vi Ordinal | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.D767_iii_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-479 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepTonKho.cs:200 | dong bo loc ghi GUID | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.D767_vi_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-480 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepTonKho.cs:79 | id la de trong ten kho thay vi dau gach | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.D767_v_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-481 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:252 | khong chia lo 1000 id | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.D767_v_tep_ton_kho_hon_1000 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-482 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepTonKho.cs:51 | tep ton kho chon cau theo bo loc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.Tep_ton_kho_khong_co_dong | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-483 | modules/Reporting/eCommerce.Reporting.Application/XuatTep/TepHieuSuatKenh.cs:60 | tep kenh chon cau theo bo loc | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Rep003Lat11Tests.Tep_kenh_khong_co_o | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-484 | modules/Reporting/eCommerce.Reporting.Application/InventoryTurnoverReportAppService.cs:306 | app service ton kho tinh kyCoSo theo dong da loc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_ton_kho__co_bo_loc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-485 | modules/Reporting/eCommerce.Reporting.Application/ChannelPerformanceReportAppService.cs:136 | app service kenh tinh kyCoSo theo o da loc | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~Rep003XuatTepHttpTests.Tep_kenh__co_bo_loc | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-489 | modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/CongDauVan.cs:116 | 8c D755(iii): dau van bo xmin | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-486 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:216 | 8c D755(i): bo lan doc dau van duoi khoa | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_i_o_gop | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-487 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoBanHang.cs:18 | 8c D755(ii): o gop doc co theo doi | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_ii_o_gop | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-488 | modules/Reporting/eCommerce.Reporting.Application/BoSo/BoSoHieuSuatKenh.cs:25 | 8c D755(ii): o kenh doc co theo doi | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_ii_o_gop | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-490 | modules/Reporting/eCommerce.Reporting.Domain/VanHanh/PhamViDauVan.cs:14 | 8c D755(iv): dau van chi phu ngay cua ky | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_iv | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-491 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:258 | 8c D755(vi): dong ca dong mo sau vong so | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_vi_doi_chieu_tay | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-492 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:225 | 8c D755(vii)/D768: bo cau hoi so cai duoi khoa (but toan) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D744_viii_but_toan | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-493 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:225 | 8c D768: bo cau hoi so cai duoi khoa (log) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D744_viii_log | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-494 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:225 | 8c D768: bo cau hoi so cai duoi khoa (unit 0014) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.B1_but_toan_lui | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-495 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:225 | 8c D768: bo cau hoi so cai duoi khoa (unit log) | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.B1_bam_lai | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-496 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:216 | 8c D768: bo doc dau van duoi khoa (TC80) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC80_chot_ky_CHO_luot_ghi_dang_mo | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-497 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:216 | 8c D768: bo doc dau van duoi khoa (TC42 iii) | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.TC42_iii_kenh | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-498 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:207 | 8c D769(i): bo so danh sach ky | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D769_i_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-499 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:207 | 8c D769(iii): chi so Id cua ky | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D769_i_iii | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-500 | modules/Reporting/eCommerce.Reporting.Domain/VanHanh/PhamViDauVan.cs:17 | 8c D769(ii): lay dau van fact moi ngay | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D769_ii_fact | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-501 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:653 | 8c D769(B): BalanceRescanned = CompareRounds > 1 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D769_B_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-502 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:653 | 8c D769(A): BalanceRescanned luon false | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D769_A_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-503 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:155 | 8c (C): dung chung mot bo so cho moi doan | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D755_C_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-504 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:350 | 8c (D): 0014 chi dem dong mo trong DB | dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.D755_D_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-505 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:59 | 8c (E): tran 3 vong thanh 4 | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D755_E_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-506 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:176 | 8c (E): het vong ma van xin khoa | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D755_E_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-507 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:318 | 8c (F): chua so coi nhu khong lech | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D755_F_ | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-508 | modules/Reporting/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs:225 | 8c D755(2): cong tac tat thi khong hoi so cai | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.D755_cong_tac_tat | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-509 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:654 | 8c D770 (NC-126 lam lai): DurationMs gom phan so truoc khoa | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.B1_DurationMs | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2027-01-02 | NC-510 | modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:649 | 8c D770: PreLockCompareMs khong gom luot quet so du | dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepVanHanhAppServiceTests.B1_DurationMs | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

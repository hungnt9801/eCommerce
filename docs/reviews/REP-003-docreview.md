# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` (v0.6 — 20/12/2026, 1075 dòng) |
| Ngày · vòng | 20/12/2026 · **vòng 5** (kiểm lại sau D-578/D-579; changedSections = header, §0.1, §1, §3, §4.2, §5.2, §6.1, §6.2, §7.1, §8.1, §8.2, §9, §11, §12, §13, §14.1–§14.4, §15.1, §15.4, Đối chiếu) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | nguyên văn dòng 1–94, 137–665, 686–1075 (mọi changedSections + §4.1, §7.2–7.5 để đối chiếu); `decisions.md` dòng 606–607 (D-578, D-579) nguyên văn |
| Máy | `check-feature-doc.ps1 -Path <tệp> -WP14` → exit 0 (`KET QUA: DAT`: 16/16 heading, 14/14 BR có test, đối chiếu Nhanh dòng 1037) |

## Kết quả kiểm lại P1/P2 vòng 4

<!-- Cột 2 là "Trạng thái", không phải mức: script đếm P1/P2 ở cột 2 của mọi bảng. -->

| # v4 | Trạng thái | Mức v4 | Cách xác nhận |
|---|---|---|---|
| 1 | **đã đóng về thiết kế** (còn một lỗ cài đặt → P2 #3 mới) | P1 | BR-008, §1 Basic 5, §3 ghi chú, §4.2, §8.1 #4, §12, TC-08 (i)–(vi), Q18 khớp D-578 (1)–(3)⑥ từng ý (một cửa, ba trạng thái, `ResolvedBy = NULL`, rebuild không đóng, `KhongSoDuoc` giữ mở, R4 gồm projection `REP-003`). **Mô phỏng tay** "lệch → rebuild → đối chiếu → chốt kỳ": L3 `GhiNhan` dòng mở → rebuild D qua R2 (dòng vẫn mở, đúng TC-08 (iii)) → `ClosePeriodAsync`: khoá Redis → exclusive kỳ chốt (D-572) → `DoiChieuKhoangAsync(null)` gồm projection `REP-003` (R4) → bộ so `Khop` → đóng dòng **trong bộ nhớ EF** → đếm dòng mở bằng **truy vấn DB** `:247-252` — xem P2 #3. |
| 2 | **đã đóng** | P1 | §3 bảng R1–R7 khớp code: R1 `RepEnums.cs:59-68`, R2 `ReportRebuildWorker.cs:137-139`, R3 `:471-545`, R4 `:408-410`, R5 `KhoangChot.cs:52-61` (G8), R6 `:120-122`, R7 `ReportingDbContextModelCreatingExtensions.cs:227,258-259`; §5.2/§6.1/§6.2/§11 đều trỏ R1–R7; TC-46 (i)–(v). Dư P3 #9 (TC-46 không phủ R5/R6). |
| 3 | **đã đóng** | P2 | §0.1 D7 nêu đúng lý do (`ReportingAggregationWorker.cs:113-140`); §8.1 #6, §8.2 #1/#6, §12 dòng Redis chết, TC-21 viết lại (bỏ chèn tay `Running`); §11 "không index mới trên `RepRunLogs`". Dư P3 #5 (dòng §11 cũ) và P3 #8 (TC-21 cần rào). |
| 4 | **đã đóng** | P2 | §8.2 #3 bỏ "cùng cơ chế #1", nêu hai khoá Redis (`ReportingLockKeys.cs:14-16`, `TongHopBaoCaoService.cs:258-263`) + khoá ô D-579; thứ tự khoá §12 dòng 738 (shared kỳ chốt → exclusive ô → cổng → đọc nguồn → `DELETE` → `INSERT` → `GhiCuaSo`) **khớp D-579 (2)**. **Deadlock:** người ghi luôn lấy shared trước rồi mới lấy khoá ô; `ClosePeriodAsync` chỉ lấy exclusive kỳ chốt, không lấy khoá ô (D-579 (1)) ⇒ không có chu trình chờ; người ghi mới xin shared khi chốt kỳ đang chờ exclusive sẽ xếp sau (hàng đợi khoá PostgreSQL), lúc đó chưa giữ khoá ô ⇒ không vòng; một UoW mỗi ngày ⇒ mỗi giao dịch giữ tối đa một khoá ô. (Tĩnh, chưa đo — TC-47 (iii) đo.) Phát sinh P2 #1, #2 mới (sơ đồ §4.1, đơn vị UoW). |
| 5 | **đã đóng** | P2 | TC-44 thu hẹp vào `**/Permissions/**`, `*PermissionDefinitionProvider*`, `*ErrorCodes*`, `[Authorize(`, loại trừ `src/**/Migrations/**` + lưới an toàn; mục đối chiếu `D-575` ghi rõ lệch chữ có chủ (dòng 1064). |
| 6 | **đã đóng** (dư P3 #6, #7) | P2 | §13 dùng lại 4 metric as-built, 0 tên mới; TC-22 + fixture (`DoesNotContain` hai tên bỏ), §14.3, NFR-003 (`reporting_watermark_lag_seconds{projection}`), NFR-010, §0.1 D10, §7.2, §12 thống nhất. Gauge as-built dùng từ điển theo nhãn (`eCommerceMetrics.cs:650-651, 847-850`) ⇒ nhãn `projection` mới không cần sửa registry. |
| 7 | **đã đóng** | P2 | §6.1 dòng 415 "luật gộp `NULL`" (tổng kỳ, xu hướng, ô tổng, XLSX, xếp theo LG2, cấm `SUM()` trên cột nullable) + TC-39 (v) + TC-43 (vi); §6.2 XLSX dòng 498. |

P3 vòng 4 (#8–#21) kiểm lướt: #8 `:39` ✅ (dòng 1048) · #9 `RowsWritten` ✅ · #10 trường log ✅ · #11 §7.1 ✅ · #12 §3 `GhiCuaSo` cùng UoW ✅ · #13 → chọn "một UoW/ngày" nhưng còn sót (P2 #2 mới) · #14 CHECK `Projection IN (0, 1)` ✅ · #15 nguồn cấu hình host/tenant ✅ (§9 dòng 651, 659) · #16 TC-01 ✅ · #17 TC-39 ba lệnh ✅ · #18 drift không ghi ✅ (§4.2 (4)) · #19 làm tròn `AwayFromZero` + TC-28 (vii) ✅ (30/7 → 4, 31/2 → 16 tính đúng) · #20 XLSX ✅ (lý do còn P3 #11) · #21 bỏ `ProductVariantId` ✅ (§5.2, §6.1 dòng 434, đối chiếu `D-07`).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | so §12 "Chiến lược transaction" (dòng 737–739) với §1 Basic 3 (87), E2 (89), §8.2 #8 (604), §12 dòng "Ghi ngày `DaChot`" (714), TC-41 (iv) (834), D-572 (1), D-579 (1)(2); so §4.1 sơ đồ (195–207) với D-579 (2)/§12; §11 hai dòng (691 ↔ 694); E10/§6.2 ↔ §12 dòng 727; số TC 47 ↔ §14.1 (TC-01…TC-47 liên tục) ↔ §14.3 (934); Q18/Q19 ↔ D-578/D-579; BR ↔ TC (script 14/14) | 4 phát hiện (P2 #1, #2; P3 #4, #5) |
| D2 chéo tài liệu / code / D-xx | R1–R7 ↔ code (G8 + Read vòng 4); §13 ↔ `eCommerceMetrics.cs:121-132, 650, 847` (Grep + Read); D-578/D-579 từng mục (1)–(7) ↔ thân; mục đối chiếu dòng 1064–1069 | 2 phát hiện (P3 #6, #7) |
| D3 cơ chế thực thi | mô phỏng TC-08 (ii) qua `ClosePeriodAsync` (`ReportAdminAppService.cs:245-252, 536`); `Grep SaveChanges|autoSave` trong `modules/Reporting/eCommerce.Reporting.Application` = **0**; khoá ô ↔ deadlock; đối chiếu song song L3 ‖ chốt kỳ | 2 phát hiện (P2 #3; P3 #10) |
| D4 SQL chạy được | toàn tệp 0 khối `sql`/`bash`/`powershell` (`mermaid`×3, `csharp`×4). CHECK/khoá advisory **chưa chạy** — không có `psql` trong PATH, hook vai chặn `docker` (đã thử vòng 4) | 0 phát hiện (chưa chạy) |
| D5 test/probe/tệp có thật | `KhoangChot.cs:52-61` ✅ (G8); `ReportingAggregationWorker.cs:113-140` ✅; `ReportRebuildWorker.cs:141-143, 148-181` ✅; `eCommerceMetrics.cs:121-132` ✅; `RepBatBienTests.cs:57` ✅; TC-46/TC-47 ⬜ kế hoạch (có nhãn); fixture §14.2 | 3 phát hiện (P3 #8, #9, #12) |
| D6 nhãn tin cậy | ⬜ ở R1–R7, TC-08/21/46/47; kết luận deadlock/`lock_timeout` ghi "chưa xác minh"/TC đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #2 NFR: chốt kỳ nay đối chiếu lại cả projection `REP-003` dưới khoá exclusive, chưa có ngưỡng thời gian; #6 khoá: không gian khoá ô do `arch` đặt (DoR dòng 967) — chấp nhận; #11–#13 Mermaid đọc tay (không `;`, `«»`); #14 `check:mermaid` **chưa chạy** (hook chặn `npm`); mục đối chiếu có dòng D-578, D-579, D-07 | 2 phát hiện (P3 #11, #13) |

## Nguồn đồ thị đã dùng

| # | Truy vấn đồ thị | Kết quả (một dòng) |
|---|---|---|
| G8 | `graph: mcp__codegraph__codegraph_explore "KhoangChot KiemRebuildTonKho KiemConLechChuaXuLy Kiem"` (vòng 5) | `KhoangChot.KiemRebuildTonKho :52-61` chỉ chặn `TonKho` (R5 đúng); `KiemConLechChuaXuLy :64-72` ném `0014` khi `soDongMo > 0`. |
| G4 | `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService.ClosePeriodAsync ConLechChuaXuLy DoiChieuKhoangAsync TinhHashKyAsync"` (vòng 4; `git status` đầu phiên không có tệp `.cs` sửa) | `:245` đối chiếu lại → `:247-252` **truy vấn DB** đếm dòng mở; dòng lệch mới chèn bằng `_lech.InsertAsync(dong)` `:536` không `autoSave`. |
| G5 | `graph: mcp__codegraph__codegraph_explore "RepConsistencyCheck.DanhDauDaXuLy callers ResolvedAtUtc ResolvedBy"` (vòng 4) | `DanhDauDaXuLy :117-126`, 0 người gọi production — D-578 thêm phương thức mới, khớp. |

Text (không phải kết luận cấu trúc): `Grep "SaveChanges|autoSave"` trong `modules/Reporting/eCommerce.Reporting.Application` = 0 dòng; `Read eCommerceMetrics.cs:640-661, 844-853`; `Grep` mô tả `ReportingReplaceConflictTotal :131-132`.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §4.1 sơ đồ dòng 199–205 (↔ §12 dòng 738, D-579 (2)) | **Sơ đồ tuần tự vẫn tính số TRƯỚC khi khoá — đúng mẫu D-579 (2) cấm.** Thứ tự vẽ: đọc fact qua port → nhận "fact rows va tap o bi cham" → mở UoW → shared kỳ chốt → cổng → xoá/chèn; **không** có bước "giữ ô" exclusive và **không** có bước đọc lại sau khoá. Ai code theo sơ đồ sẽ ghi đè ô bằng số tính trước khi lượt kia commit ⇒ số cũ **im lặng** (TC-47 (iv) bắt được nếu viết đúng). | Vẽ lại theo §12: tập ô (ngày) xác định trước; trong UoW **mỗi ngày**: shared kỳ chốt → **exclusive giữ ô** → cổng `0011` → **đọc nguồn/tính số ô** → `DELETE` → `INSERT` → `GhiCuaSo` → commit. |
| 2 | P2 | §12 dòng 737–738 (một UoW/ngày, "không một UoW cho cả tập") ↔ §1 Basic 3 dòng 87 ("Trong **một** Unit of Work … cho mọi ô bị chạm"), E2 dòng 89 ("rollback cả tập ô"), §8.2 #8 dòng 604 ("trước `DELETE` đầu tiên … rollback cả tập"), §12 dòng 714 ("rollback cả tập"), TC-41 (iv) dòng 834 ("tiêm lỗi khi chèn ô thứ hai ⇒ rollback cả tập ô") | **Đơn vị commit mâu thuẫn trong tài liệu và lệch chữ D-572 (1)/D-579 (1)(2) mà không có D-xx.** D-572 (1) "trước `DELETE` đầu tiên của UoW … rollback cả tập" và D-579 (1) "khoá exclusive cho **từng ngày** của tập, **ngày tăng dần** (hai lượt có tập giao nhau không deadlock)", ⑥ (iii) `{D1,D2}/{D2,D3}` — đều giả định **một UoW giữ nhiều ngày**. §12 v0.6 chọn một UoW/ngày (hợp lý, đóng P3 #13 vòng 4) nhưng 5 chỗ còn nói "cả tập". Hệ quả khác nhau thật: lượt L2 có tập `{D−1, D}` mà D ném `0011` — "cả tập" ⇒ D−1 không đổi; "mỗi ngày" ⇒ D−1 đã commit. TC-41 (iv) và TC-45 (v) "0 dòng đổi" sẽ được viết theo một nghĩa, cài đặt theo nghĩa kia ⇒ đỏ hoặc test sai. | Chọn **một** nghĩa và sửa hết 5 chỗ + TC-41 (iv)/TC-47 (iii); nếu giữ "một UoW/ngày" thì ghi **một dòng D-xx** (hoặc ghi chú lệch chữ có chủ trong mục đối chiếu, như đã làm với `D-575` ⑥) làm rõ D-572 (1) "cả tập" = "cả ô của ngày" và thứ tự tăng dần của D-579 (1) là giữa các UoW; nêu rõ lượt dừng ở ngày lỗi (checkpoint) thay cho "rollback cả tập". |
| 3 | P2 | §1 Basic 5 dòng 87 ("đối chiếu lại bên trong `ClosePeriodAsync`"), BR-008 dòng 90, TC-08 (ii) dòng 801; code `ReportAdminAppService.cs:245-252, 536` (G4) | **Đường hết chặn qua `ClosePeriodAsync` phụ thuộc vào việc lệnh đếm dòng mở thấy thay đổi chưa lưu — tài liệu không đòi lưu.** As-built: đối chiếu lại `:245` thêm/sửa `RepConsistencyCheck` qua repository **không** `autoSave` (`:536`; `Grep SaveChanges|autoSave` trong Reporting.Application = 0), rồi `:249` đếm bằng **truy vấn DB**; EF Core không tự đẩy thay đổi đang theo dõi trước truy vấn LINQ. Đường tới lỗi: (a) dòng vừa đóng theo D-578 vẫn được đếm là mở ⇒ `0014` ⇒ TC-08 (ii) đỏ (bắt được nếu TC-08 chạy EF thật); (b) **ca im lặng, as-built**: lệch **mới** phát hiện ngay lúc chốt kỳ được chèn nhưng không được đếm ⇒ kỳ chuyển `DaChot` trong khi còn lệch — trái BR-008 "chặn chốt kỳ". Kết luận **tĩnh, chưa đo** (unit test as-built dùng fake `BoVanHanh`, không phủ). | Ghi vào BR-008/§12 (và đề nghị DEC bổ sung D-578 (5)): lõi đối chiếu **lưu** (`SaveChangesAsync`/`autoSave: true`) trước khi `ClosePeriodAsync` đếm, hoặc đếm từ kết quả trả về của lõi; thêm TC-08 (vii) Integration PostgreSQL thật: lệch chỉ phát hiện **trong** lần chốt kỳ ⇒ `0014`, kỳ giữ `Mo` (**đỏ** nếu `DaChot`). Nếu coi là nợ as-built `WP-26` thì ghi vào nợ `REP-001` §14.4 dòng 966 kèm chặn release. |
| 4 | P3 | §1 E10 dòng 89; §6.2 bảng mã dòng 513 | `eCommerce:Lock:0001` chỉ liệt kê "khoá Redis bận · hết hạn chờ advisory lock kỳ chốt"; thiếu **hết hạn chờ khoá ô** (D-579 (3), §12 dòng 727). | Thêm "hết hạn chờ khoá ô (D-579)" vào hai chỗ. |
| 5 | P3 | §11 dòng 694 | Dòng "Partial unique index (chỉ nếu cần trên `RepRunLogs`) `HasFilter(...)`" còn sót, mâu thuẫn dòng 691 "**Không** index mới trên `RepRunLogs` (`D-579`)". | Xoá dòng 694 hoặc đổi thành "không áp dụng — D-579". |
| 6 | P3 | §13 dòng 769 | `reporting_replace_conflict_total` được gán nghĩa "va chạm ghi ô (hết hạn khoá ô)", nhưng as-built tăng **mỗi cửa sổ ghi thành công** (`ReportRebuildWorker.cs:145-146`; mô tả "Số lần chạm thay thế (mỗi cửa sổ ghi lại)" `eCommerceMetrics.cs:131-132`) ⇒ một tên, hai nghĩa — cảnh báo theo nghĩa mới sẽ kêu mỗi lượt rebuild (cùng loại lỗi P2 #6 vòng 4). | Giữ nghĩa as-built; đếm hết hạn khoá ô bằng `lock_timeout_total{module=report}` (đã có), hoặc ghi nợ đổi nghĩa as-built. |
| 7 | P3 | §13 dòng 766; NFR-003 dòng 751 | Không nói **ai** đặt `reporting_watermark_lag_seconds` cho projection `REP-003`: as-built chỉ worker rebuild gọi `SetReportingWatermarkLagSeconds`, còn L2 `REP-003` **không** dùng `RptWatermark` (§4.2 (2)) ⇒ NFR-003 không có nguồn số đo. | Nêu nơi gọi (job L1/L2 sau commit mỗi ngày, `now − LastAggregatedAtUtc` lớn nhất của bảng). |
| 8 | P3 | TC-21 dòng 814 | "Hai lượt ghi thật cùng ô **chạy đồng thời** ⇒ đúng một commit, lượt kia `23505`" chỉ đúng khi lượt 2 chạy `DELETE` **trước** khi lượt 1 commit; nếu sau, cả hai commit tuần tự (không `23505`) ⇒ test chập chờn. | Thêm rào `TaskCompletionSource`: lượt 1 giữ giao dịch mở sau `INSERT`, lượt 2 chạy `DELETE`+`INSERT`, rồi nhả rào. |
| 9 | P3 | TC-46 dòng 839 (↔ §3 R5, R6) | TC-46 phủ R1–R4, R7; **không** phủ R5 (`KiemRebuildTonKho` chặn nhầm) và R6 (`soNgay` sai ⇒ `GhiCuaSo` ném `0015` ở ngày thứ hai). | Thêm (vi): rebuild projection `REP-003` khoảng 3 ngày quá khứ ⇒ không `0013`, `WindowsTotal = 3`. |
| 10 | P3 | §12/§8.2 (không có dòng); D-578 (1) | **Đối chiếu song song cùng ngày:** L3/`POST reconciliation` không xin khoá kỳ chốt, còn `ClosePeriodAsync` giữ exclusive ⇒ hai giao dịch cùng `GhiNhan`/đóng dòng `(D, P)` ⇒ `23505` trên `UX_RepConsistencyChecks_DangMo` hoặc `40P01` khi đóng nhiều dòng khác thứ tự. D-578 thêm `UPDATE` làm ca này dễ gặp hơn. | Một câu: lõi đối chiếu giữ khoá Redis `report:reconciliation:{tenant}` (as-built `ReportingLockKeys.cs:23-24`) cả khi gọi từ `ClosePeriodAsync`, hoặc đóng dòng theo thứ tự `Id`; `23505` ở đây là xung đột ⇒ thử lại. |
| 11 | P3 | §6.2 dòng 498 | Lý do "ô rỗng bị `SUM` của Excel coi là `0`" — `SUM` cũng bỏ qua ô **chuỗi** `"—"` ⇒ công thức người dùng tự đặt vẫn ra tổng thiếu; hành vi đề ra vẫn đúng (hiện "—" + ghi chú), chỉ lý do sai. | Sửa lý do: "—" để người đọc thấy ô thiếu; dòng tổng của tệp theo luật gộp §6.1. |
| 12 | P3 | §14.2 fixture dòng 866–878 | Fixture TC-08 chỉ có bước (i) (`0014`), chưa có bước đóng (ii) — phần mới quan trọng nhất của D-578. | Thêm khung `TC08_rebuild_roi_chot_ky_thi_dong_dong_lech_va_DaChot`. |
| 13 | P3 | §13 (NFR) | `ClosePeriodAsync` nay đối chiếu lại **cả** projection `REP-003` cho mọi ngày của kỳ (đọc nguồn qua port) **trong khi giữ khoá exclusive kỳ chốt** ⇒ L1/L2 chờ rồi bỏ nhịp suốt thời gian đó; không có ngưỡng thời gian cho chốt kỳ một tháng. | Thêm NFR (vd chốt kỳ 31 ngày < N s) + đo trong TC-42/TC-08. |

> **0 P1 · 3 P2 · 10 P3** ⇒ `DOC-CHANGES` (≥ 3 P2). Hai P1 và năm P2 vòng 4 **đã đóng** ở mức thiết kế; ba P2 mới đều sinh ra từ lần viết lại (sơ đồ §4.1 không theo D-579, đơn vị UoW chưa đồng bộ, lối hết chặn qua chốt kỳ phụ thuộc thay đổi chưa lưu).

## Không kiểm được

- **D4:** 0 khối `sql`; CHECK §5.2 và khoá advisory (shared/exclusive, `lock_timeout` trên PG17) **chưa chạy** — `psql` không có trong PATH, `docker` bị hook vai chặn.
- **D7 #14:** `npm --prefix tools run check:mermaid` **chưa chạy** (hook vai chặn `npm`); sơ đồ §4.1 chỉ đọc tay.
- P2 #3 và phân tích deadlock là kết luận **tĩnh** (đọc mã + đồ thị), chưa chạy integration.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 4 (20/12/2026, toàn văn v0.5 — DOC-CHANGES: 2 P1, 5 P2, 14 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (một cửa đóng dòng lệch) | đã đóng — D-578; còn lỗ lưu/đếm ⇒ P2 #3 vòng 5 | P1 |
| 2 (điểm rẽ nhánh projection) | đã đóng — §3 R1–R7, TC-46 | P1 |
| 3 (`RepRunLogs` không chặn `Aggregate`) | đã đóng — D-579, D7, TC-21 | P2 |
| 4 (rebuild ‖ job cùng ô) | đã đóng — D-579 khoá ô, §8.2 #3, TC-47 | P2 |
| 5 (TC-44 đỏ trên Migrations) | đã đóng | P2 |
| 6 (metric trùng nghĩa) | đã đóng; dư P3 #6, #7 vòng 5 | P2 |
| 7 (luật gộp `NULL`) | đã đóng | P2 |
| 8–12, 14–21 | đã đóng | P3 |
| 13 (đơn vị UoW) | đã chọn "một UoW/ngày" nhưng còn 5 chỗ "cả tập" ⇒ P2 #2 vòng 5 | P3 |

### Vòng 1–3 (24/11/2026)

Vòng 1: 13 phát hiện (2 P1, 7 P2, 4 P3); vòng 2: 1 P2 + 2 P3; vòng 3 (kiểm nhanh §8.2): 2 P3 — **tất cả đã đóng** trước v0.5.

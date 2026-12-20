# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` (v0.7 — 20/12/2026, 1107 dòng) |
| Ngày · vòng | 20/12/2026 · **vòng 6** (KIỂM NHANH theo changedSections: header v0.7, §1 Basic 2/3/5 + E2 + E10 + BR-008 + NFR-013, §4.1, §4.2, §6.2, §8.2 #3/#8/#14, §11, §12, §13, §14.1 TC-08/21/41/42/45/46/47, §14.2, §14.3, §14.4, §15.1 Q20, §15.4, Đối chiếu dòng D-580) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `git diff HEAD` toàn bộ phần đổi v0.6→v0.7 (71+/39−); nguyên văn dòng 55–74, 137–235, 569–600; grep toàn tệp các cụm "cả tập / một UoW / cả lượt / rollback cả / 0 dòng đổi / GhiCuaSo / rollback"; `decisions.md` dòng 600–608 (D-572…D-580) nguyên văn |
| Máy | `check-feature-doc.ps1 -Path <tệp> -WP14` → exit 0 (`KET QUA: DAT`: 16/16 heading, 14/14 BR có test, đối chiếu Nhanh dòng 1068) |

## Kết quả kiểm lại P2/P3 vòng 5

<!-- Cột 2 là "Trạng thái", không phải mức: script đếm P1/P2 ở cột 2 của mọi bảng. -->

| # v5 | Trạng thái | Mức v5 | Cách xác nhận |
|---|---|---|---|
| 1 (§4.1 tính số trước khoá) | **đã đóng** | P2 | Sơ đồ dòng 195–213: Redis → đọc mốc **chỉ để** lập tập ngày → `loop` mỗi ngày: UoW `requiresNew` → shared kỳ chốt → exclusive giữ ô (projection tăng dần) → cổng `0011` → **đọc fact sau khoá** → `DELETE`/`INSERT` → `GhiCuaSo` → commit. Khớp §12 dòng 746 bước (1)–(7) và D-579 (2)/D-580 (2) từng bước. |
| 2 (đơn vị commit) | **đã đóng** | P2 | Grep `cả tập|một UoW|cả lượt|rollback cả|DELETE\` đầu tiên|0 dòng đổi` toàn tệp: còn lại chỉ ở Q17 (văn bản câu hỏi cũ, dòng 1023), Q20 (dòng 1026), mục đối chiếu D-580 (dòng 1100, ghi lệch chữ có chủ), TC-41 (iv) "đỏ nếu cài cả tập" (844), TC-42 (ii) một ngày (845), TC-45 (v) "không phải cả lượt" (848). §1 Basic 2/3, E2, E10, §4.1, §4.2 ⚠️ (232), §8.2 #3/#8, §12 dòng 721 + 745–747, TC-41 (iv), TC-42 (vi), TC-45 (v), TC-47 (iii) đều theo "một UoW/ngày". §0.1 D5, BR-003, §8.1 #3 nói "cả ô trong một UoW" — đúng nghĩa ô, không mâu thuẫn (D-580 (7) "D5 không đổi"). |
| 3 (lưu trước khi đếm) | **đã đóng về thiết kế** (sinh P2 #1 mới ở TC-08 (vii)) | P2 | BR-008, Basic 5, §12 dòng 732, §14.4 nợ `REP-001` (v), TC-08 (vii), negative control. `SaveChangesAsync` trong cùng giao dịch, không commit — giữ exclusive kỳ chốt, khớp D-572 (3) và D-578 (3) (đóng/chèn rollback cùng khi ném `0014`), D-580 (5) "ngoại lệ có chủ". |
| 4–13 (P3) | **đã đóng** | P3 | #4 E10 + §6.2 `Lock:0001` thêm khoá ô ✅ · #5 §11 "Không áp dụng" ✅ · #6 `replace_conflict` giữ nghĩa as-built (`ReportRebuildWorker.cs:146`) ✅ · #7 nêu nơi đặt gauge (dư P3 #4 mới) · #8 TC-21 rào ✅ · #9 TC-46 (vi) ✅ · #10 §8.2 #14 + DoR ✅ · #11 lý do XLSX ✅ · #12 fixture TC-08 (ii) ✅ · #13 NFR-013 (dư P3 #5 mới). |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep đơn vị commit (bảng trên); so TC-08 (vii) ↔ BR-008/§12 dòng 732 "cùng giao dịch, không commit" ↔ D-578 (3); so TC-42 (vi) "băm gồm ô D1" ↔ §8.2 #8 cuối + D-572 (4); so §1 Basic 3/§12 (7) `GhiCuaSo(D)` mỗi UoW ↔ §0.1 D7 (lượt `Aggregate` chèn cuối UoW) ↔ E2 "job ⇒ `Failed` ở UoW riêng"; §14.3 "13 NFR" ↔ NFR-001…013 | 3 phát hiện (P2 #1, P2 #2, P3 #3) |
| D2 chéo tài liệu / code / D-xx | D-580 (1)–(7) từng mục ↔ thân (đủ 5 chỗ + §4.1 + TC-41/42/45/47 + Q20 + đối chiếu); D-572 (3)/D-578 (3) ↔ ClosePeriodAsync; mọi `file:dòng` mới: `ReportAdminAppService.cs:201-202, 245, 247-252, 341-342, 536, 570-584` ✅; `ReportRebuildWorker.cs:127-143, 146, 148-186, 191-200` ✅; `ReportingAggregationWorker.cs:65-78` ✅; `lock_timeout_total` có trong `eCommerceMetrics.cs:22` ✅; `report:reconciliation:{t}` `ReportingLockKeys.cs:23-24` ✅ | 0 phát hiện riêng (lỗ lượt job ghi ở P2 #2) |
| D3 cơ chế thực thi | mô phỏng TC-08 (vii) qua `[UnitOfWork(isTransactional: true)]` `:190` + ném `0014` `:252`; mô phỏng lượt L1/L2 nhiều ngày với `GhiCuaSo` (`RepRunLog.cs:156-193`: cửa sổ đầu = `FromDate`, `ngay > CheckpointDate`, `WindowsDone < WindowsTotal`) + đường lỗi as-built `GhiDongLoiAsync` (`ReportingAggregationWorker.cs:144-172`, dòng **mới** `guid.Create()`); deadlock thứ tự khoá (một ngày/UoW, projection tăng dần, `ClosePeriodAsync` không lấy khoá ô) | 2 phát hiện (P2 #1, #2) |
| D4 SQL chạy được | 0 khối `sql`/`bash`/`powershell` trong tệp (chỉ `mermaid`, `csharp`); advisory lock / `lock_timeout` PG17 **chưa chạy** — `psql` không có trong PATH | 0 phát hiện (chưa chạy) |
| D5 test/probe/tệp có thật | `RepVanHanhTests.cs` có `TC19_chot_ky_con_dong_lech_MO__nem_0014_va_ky_giu_Mo` (đồ thị G9) — ca as-built tiền-gieo dòng mở, không phủ (vii); fixture `TC08_rebuild_roi_chot_ky…` (dòng 893) là khung kế hoạch; tên metric `reporting_projection_failed_total{reason=error}` có thật (`ReportRebuildWorker.cs:156`) | 0 phát hiện |
| D6 nhãn tin cậy | 🔶 ở Basic 5, BR-008, §12 dòng 732, §8.2 #14; ⬜ ở NFR-013 "chưa đo", gauge "kế hoạch"; nguồn hai ngưỡng BA tự đặt (28 h, 30 s) | 2 phát hiện (P3 #4, #5) |
| D7 14 quy tắc + đối chiếu Nhanh | #2 NFR-013 có ngưỡng số + cách đo; #6 khoá: không gian khoá ô do `arch` (DoR dòng 993) — chấp nhận; #11–#13 Mermaid §4.1 đọc tay: không `;`, placeholder dùng `«»`, không `<...>`; #14 `check:mermaid` **chưa chạy** (hook vai chặn `npm`); mục đối chiếu có dòng D-580 ghi lệch chữ `D-572` (1)/⑥(ii) + `D-579` (1)(2)/② | 0 phát hiện |

## Nguồn đồ thị đã dùng

| # | Truy vấn đồ thị | Kết quả (một dòng) |
|---|---|---|
| G9 | `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService.ClosePeriodAsync DoiChieuKhoangAsync DoiChieuMotNgayAsync ConLechChuaXuLy"` (vòng 6) | `ClosePeriodAsync` mang `[UnitOfWork(isTransactional: true)]` `:190`; INSERT kỳ mới `:238-241`; đối chiếu lại `:245`; đếm DB `:249-250`; `KiemConLechChuaXuLy` ném `:252`; `_lech.InsertAsync` không `autoSave` `:536`; băm `TinhHashKyAsync :551-564` chỉ `RptAggDailySales` + số fact. |
| G10 | `graph: mcp__codegraph__codegraph_explore "RepRunLog.GhiCuaSo ReportRebuildWorker.XuLyMotLuotAsync ReportingAggregationWorker SetReportingWatermarkLagSeconds"` (vòng 6) | `GhiCuaSo :156-193` (đầu = `FromDate`, sau `> CheckpointDate`, `< WindowsTotal`); rebuild: pha 1 `Running` UoW riêng `:115-121`, UoW/ngày `:127-147`, pha 3 terminal **cùng dòng** `:165-189`, gauge `:191-200`. |
| G11 | `graph: mcp__codegraph__codegraph_explore "ReportingAggregationWorker.DoWorkAsync GhiNhatKyThanhCongAsync NhatKyAggregate QuyetDinhNhatKy"` (vòng 6) | Job: một UoW `:65-78`; dòng `Aggregate` tạo + `BatDau` + `GhiCuaSo` liên tục + `HoanTat` **trong bộ nhớ rồi** `InsertAsync` cuối UoW `:127-140`; lỗi ⇒ dòng `Failed` **mới** (`guid.Create()`, `BanHang`, hôm nay) ở UoW riêng `:144-164`. |

Text (không phải kết luận cấu trúc): `Grep "lock_timeout_total|lock_skipped_total|Reconciliation("` trong `{shared,modules}/**/*.cs` → `eCommerceMetrics.cs:22-23`, `ReportingLockKeys.cs:23-24`, `ReportAdminAppService.cs:342`.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §14.1 TC-08 dòng 811, ca (vii) cột "Kết quả" (↔ BR-008, §12 dòng 732 "cùng giao dịch, không commit", D-578 (3)) | **Kết quả mong đợi của TC-08 (vii) không thể xảy ra khi cài đúng tài liệu.** Ca (vii) đòi sau khi `ClosePeriodAsync` ném `0014`: "kỳ giữ `Mo`, **1 dòng mở đã lưu**". Nhưng `ClosePeriodAsync` là `[UnitOfWork(isTransactional: true)]` (`:190`, G9) và tài liệu buộc lưu **trong cùng** giao dịch, không commit ⇒ ném `0014` ở `:252` thì ABP rollback cả giao dịch: dòng lệch vừa chèn **biến mất**, và nếu kỳ chưa có dòng `RepPeriodClose` thì dòng kỳ vừa `INSERT` (`:238-241`) cũng biến mất (không có "kỳ giữ `Mo`" để đọc). D-578 (3) cũng nói "các lần đóng tự động rollback cùng". Đường tới lỗi: `qa` viết đúng (vii) ⇒ đỏ với cài đặt đúng ⇒ `be` "sửa" bằng cách commit lõi đối chiếu ở UoW riêng ⇒ nhả nhất quán với D-578 (3) và đóng dòng bị commit dù chốt kỳ thất bại. | Sửa kết quả (vii): "`0014`; sau lời gọi **0** dòng `RepPeriodClose` `DaChot` của khoảng; dòng lệch phát hiện lúc chốt **không** còn (rollback cùng — D-578 (3)); `POST reconciliation` cùng ngày ⇒ 1 dòng mở". Đỏ khi bỏ `SaveChangesAsync`: kỳ thành `DaChot`. Nếu muốn dòng lệch phát hiện lúc chốt **được giữ lại** cho người xem (hôm nay `0014` mà màn lệch trống) ⇒ câu DEC riêng, không tự đổi. Thêm `0014` `WithData` số dòng/ngày lệch để người dùng biết vì sao bị chặn (tuỳ chọn). |
| 2 | P2 | §1 Basic 1/3 dòng 87, E2 dòng 89, §12 bước (7) dòng 746, §4.1 dòng 209 (↔ §0.1 D7 dòng 65; as-built G11) | **Vòng đời dòng `RepRunLog` của lượt job L1/L2 dưới "một UoW/ngày" chưa được định nghĩa — hai cách đọc đều hỏng.** Tài liệu bắt `GhiCuaSo(D)` **trong** UoW của từng ngày cho mọi đường ghi, nhưng lượt `Aggregate` as-built chỉ được tạo + `HoanTat` trong bộ nhớ rồi chèn ở **cuối** UoW (`ReportingAggregationWorker.cs:127-140`), còn E2 nói job lỗi ⇒ "`Failed` + `LastErrorCode` ở UoW riêng (`D-275` (2))" = as-built chèn một dòng **mới** `guid.Create()` (`:157-163`). (a) Chép khuôn as-built: dòng `Rpt*` của D1 đã commit mang `RunId` X, lỗi ở D2 ⇒ dòng lượt X không bao giờ được chèn (dòng `Failed` có Id khác) ⇒ BR-004 "mỗi dòng truy được về một lượt" gãy im lặng; vòng `GhiCuaSo` liên tục `FromDate..ToDate` as-built ném `0015` khi tập ngày không liền (`WindowsTotal` = số ngày đích). (b) Chèn dòng `Running` trước vòng (khuôn rebuild) rồi ghi lỗi theo E2 bằng dòng **mới** ⇒ dòng `Running` cũ kẹt mãi ⇒ `UX_RepRunLogs_TenantId_Job_Projection_DangChay … WHERE Status IN (0, 1)` (§0.1 D7) chặn chèn `Running` ở **mọi** nhịp sau ⇒ `23505`, L2 chết. | Ghi rõ ở §12 (và §1 E2): lượt L1/L2 có tập ngày đích khác rỗng (= "có việc", `D-271`) ⇒ **pha 1** chèn `RepRunLog` `Aggregate` `Running` ở UoW `requiresNew` riêng với `FromDate` = ngày đích **nhỏ nhất**, `ToDate` = lớn nhất, `WindowsTotal` = **số** ngày đích (khớp guard `GhiCuaSo` `RepRunLog.cs:173-188`); **pha 2** UoW/ngày như hiện tại; **pha 3** chuyển terminal **trên chính dòng đó** (`HoanTat` / `ThatBai` + `LastErrorCode`) ở UoW riêng — khuôn `ReportRebuildWorker.cs:115-189`; dòng `Failed` **mới** kiểu `GhiDongLoiAsync` chỉ cho lỗi **trước** pha 1. Thêm một ca vào TC-07 hoặc TC-41: lỗi ở D2 của lượt L2 ⇒ đúng **một** dòng `Aggregate` của lượt, `Failed`, `CheckpointDate = D1`, mọi dòng `Rpt*` D1 có `RunId` = Id dòng đó; nhịp sau chèn `Running` được (không `23505`). Nếu muốn giữ "aggregate ghi cuối" ⇒ hỏi DEC (đổi D-580 (2)). |
| 3 | P3 | §14.1 TC-42 dòng 845, ca (vi) "băm gồm ô D1" (↔ §8.2 #8 câu cuối, D-572 (4)) | Băm kỳ **không** phủ bảng `REP-003` (D-572 (4); `TinhHashKyAsync :551-564` chỉ `RptAggDailySales` + số fact, G9) ⇒ "băm gồm ô D1" của lượt rebuild `REP-003` không kiểm được / sai nghĩa. Ca (vi) cũng cần ngày D2 **khớp nguồn** lúc chốt (không đổi nguồn trước rebuild), nếu không đối chiếu lại trong `ClosePeriodAsync` (R4 gồm projection `REP-003`) thấy D2 lệch ⇒ `0014` thay vì `DaChot`. | Thay "băm gồm ô D1" bằng "ô D1 = số của lượt rebuild (đã commit trước khi chốt); băm khớp băm lại"; ghi điều kiện fixture "nguồn D1/D2 không đổi giữa rebuild và chốt". |
| 4 | P3 | §13 dòng 776 (`reporting_watermark_lag_seconds`), NFR-003 | Gauge chỉ được đặt "sau commit mỗi UoW ngày (và cuối nhịp khi bỏ nhịp)" ⇒ khi job **lỗi** mọi nhịp hoặc không chạy, giá trị đứng yên ở lần đặt cuối (≈ 0 ngay sau lần thành công; gauge as-built trả giá trị đã đặt, `eCommerceMetrics.cs:650`) ⇒ ngưỡng 28 h / 900 s **không bao giờ** vượt đúng lúc cần. Số học 28 h (01:00 hôm trước → 05:00 hôm sau) đúng. Lỗi lượt vẫn được báo qua `reporting_projection_failed_total{reason=error}`, nên đây là lỗ giám sát phụ. | Đặt gauge cả ở nhịp **lỗi** (giá trị = `now − lần commit thành công gần nhất`, không đổi mốc), và để L2 (5 phút) đặt lại gauge cho **mọi** projection `REP-003` mỗi nhịp, để gauge tồn kho tăng dần giữa hai đêm. |
| 5 | P3 | §1 NFR-013 dòng 89, §13 dòng 770 | Ngưỡng "< 30 s cho kỳ 31 ngày" lấy từ hạn chờ của lượt ghi (lý do logic đúng: vượt thì L1/L2 bỏ nhịp), nhưng không có số đo khả thi; đo "trên dữ liệu seed của NFR-002" (100.000 dòng sổ cái/ngày ⇒ ~3,1 triệu dòng) trong khi NFR-002 cho phép tổng hợp **một** ngày tới 5 phút — bộ so `REP-003` đọc lại cùng nguồn qua port. | Thêm vào DoR §14.4: đo NFR-013 sớm; vượt ⇒ hỏi DEC (tăng hạn chờ lượt ghi / đối chiếu trước khi lấy exclusive rồi chỉ so lại ngày có lượt ghi mới) — không tự nới. |

> **0 P1 · 2 P2 · 3 P3** ⇒ `DOC-OK` (0 P1, < 3 P2). Ba P2 vòng 5 đã đóng: sơ đồ §4.1 đúng thứ tự khoá → cổng → đọc → `DELETE`/`INSERT`; D-580 đồng bộ ở mọi chỗ (grep sạch); lưu trước khi đếm nhất quán với D-572 (3)/D-578 (3). Hai P2 mới **nên** sửa trước khi `be`/`qa` viết TC-08 (vii) và vòng lượt L2 (DoR `WP-33`) — cả hai sửa bằng tài liệu, 0 code.

## Không kiểm được

- **D4:** 0 khối `sql`; advisory lock shared/exclusive, `lock_timeout` trên PG17, hành vi chờ ở `DELETE`/UNIQUE của TC-21 **chưa chạy** — `psql` không có trong PATH, `docker` bị hook vai chặn.
- **D7 #14:** `npm --prefix tools run check:mermaid` **chưa chạy** (hook vai chặn `npm` — đã thử vòng 6); sơ đồ §4.1 chỉ đọc tay.
- P2 #1 (rollback khi ném `0014`) và P2 #2 là kết luận **tĩnh** (đồ thị + đọc mã, hành vi UoW chuẩn của ABP), chưa chạy integration.
- Chế độ KIỂM NHANH: phần **không** đổi từ v0.6 (§5, §6.1, §9, §10, phần lớn §14.1) không đọc lại toàn văn ở vòng này.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 5 (20/12/2026, v0.6 — DOC-CHANGES: 0 P1, 3 P2, 10 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (§4.1 tính số trước khoá) | đã đóng | P2 |
| 2 (đơn vị commit mâu thuẫn) | đã đóng — D-580 | P2 |
| 3 (đếm dòng mở khi chưa lưu) | đã đóng về thiết kế; TC-08 (vii) sai kết quả ⇒ P2 #1 vòng 6 | P2 |
| 4–6, 8–12 | đã đóng | P3 |
| 7 (ai đặt gauge độ trễ) | đã đóng; dư P3 #4 vòng 6 | P3 |
| 13 (NFR chốt kỳ) | đã đóng; dư P3 #5 vòng 6 | P3 |

### Vòng 4 (20/12/2026, v0.5 — DOC-CHANGES: 2 P1, 5 P2, 14 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (một cửa đóng dòng lệch) | đã đóng — D-578 | P1 |
| 2 (điểm rẽ nhánh projection) | đã đóng — §3 R1–R7, TC-46 | P1 |
| 3–7 | đã đóng | P2 |
| 8–21 | đã đóng | P3 |

### Vòng 1–3 (24/11/2026)

Vòng 1: 13 phát hiện (2 P1, 7 P2, 4 P3); vòng 2: 1 P2 + 2 P3; vòng 3 (kiểm nhanh §8.2): 2 P3 — **tất cả đã đóng** trước v0.5.

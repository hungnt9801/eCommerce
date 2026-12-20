# Doc review — «REP-003» «Báo cáo tồn kho luân chuyển & hiệu suất kênh»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md` (v0.8 — 20/12/2026) |
| Ngày · vòng | 20/12/2026 · **vòng 7** (KIỂM NHANH theo changedSections: header v0.8, §1 Basic 1, E2, BR-008, §12 dòng "Chốt kỳ đếm dòng lệch mở", §12 bước (7) + mục "Vòng đời dòng `RepRunLog`", TC-07, TC-08 (vii), §15.4) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `git diff HEAD --word-diff` toàn bộ phần đổi v0.7→v0.8 (10+/8−, 7 hunk: dòng 11, 87, 89–90, 732, 746–747, 811–812, 1061); nguyên văn TC-07 (811), TC-08 (vii), E2 (89), BR-008 (90), §12 bước (7) (746); `decisions.md` dòng 289 (D-275 (2)), 600–608 (D-572…D-580) |
| Máy | `check-feature-doc.ps1 -Path <tệp> -WP14` → exit 0 ở vòng 6; v0.8 chỉ đổi nội dung trong hàng bảng, không đổi heading/BR/TC id |

## Kết quả kiểm lại P2/P3 vòng 6

<!-- Cột 2 là "Trạng thái", không phải mức: script đếm P1/P2 ở cột 2 của mọi bảng. -->

| # v6 | Trạng thái | Mức v6 | Cách xác nhận |
|---|---|---|---|
| 1 (TC-08 (vii) sai kết quả) | **đã đóng** | P2 | TC-08 (vii) nay: `0014`; **0** dòng `RepPeriodClose` `DaChot` (rollback cả giao dịch, kể cả dòng kỳ `:238-241`); dòng lệch phát hiện lúc chốt **không** còn (`D-578` (3)); `POST reconciliation` sau ⇒ 1 dòng mở; đỏ nếu `DaChot`. Khớp `[UnitOfWork(isTransactional: true)]` `:190` + ném `:252` (G9). BR-008 (dòng 90) và §12 dòng 732 đồng bộ cùng câu; "giữ dòng lệch sau `0014`" đẩy sang câu DEC riêng — đúng mức. |
| 2 (vòng đời `RepRunLog` job L1/L2) | **đã đóng về thiết kế** (sinh P2 #1 mới ở đường "chạy tiếp") | P2 | §1 Basic 1, E2, §12 bước (7) + mục "Vòng đời" (747): ba pha khuôn rebuild; pha 1 chèn **một** dòng `Aggregate` `Running` UoW riêng, `FromDate` = min, `ToDate` = max, `WindowsTotal` = số ngày đích; pha 3 trên **chính** dòng đó; cấm dòng `Failed` thứ hai; `GhiDongLoiAsync` chỉ cho lỗi trước pha 1; TC-07 thêm ca `{D1, D3}`. |
| 3–5 (P3) | **còn** (không thuộc changedSections v0.8) | P3 | TC-42 (vi) "băm gồm ô D1"; gauge độ trễ đứng yên khi job lỗi; NFR-013 chưa có số đo khả thi — chép lại lên bảng Phát hiện (#4–#6). |

**(b) Máy trạng thái — hợp lệ** (đối chiếu `RepRunLog.cs:156-240`, G10/G12):
- Tập không liền `{D1, D3}`: `FromDate = D1`, `ToDate = D3`, `WindowsTotal = 2`. `GhiCuaSo(D1)`: `CheckpointDate` null ⇒ phải `= FromDate` ✅. `GhiCuaSo(D3)`: `D3 > D1` ✅, trong `[From, To]` ✅, `WindowsDone 1 < 2` ✅. Guard chỉ cấm lùi, không cấm nhảy ngày.
- Lỗi ở D3 ⇒ `WindowsDone = 1 < WindowsTotal = 2` ⇒ `MotPhan` hợp lệ (`:220` chỉ ném khi `≥`) ⇒ kết quả TC-07 (`PartiallySucceeded`, `CheckpointDate = D1`, `WindowsDone = 1`) **đúng**.
- 0 ngày commit ⇒ `ThatBai` hợp lệ từ `Running` (`:230-240`), `CheckpointDate` null.
- Đủ ngày ⇒ `HoanTat` (`:203` đòi `WindowsDone == WindowsTotal`) ✅. Thứ tự luật ở §12 ("đủ ngày" trước, rồi `WindowsDone > 0`) tránh nhánh `MotPhan` ném `0015` khi đã đủ.
- `PartiallySucceeded`/`Failed` **không** thuộc `Status IN (0, 1)` ⇒ nhịp kế chèn `Running` được ✅.

**(c) Mâu thuẫn mới với D-578/D-579/D-580, E2, TC-41:** không thấy mâu thuẫn hành vi. TC-41 (iv) (rebuild `PartiallySucceeded` + `CheckpointDate = D1`) và E2 nhánh rebuild không đổi; E2 nhánh job khớp §12 vòng đời và TC-07. Một lệch chữ **không** được ghi: E2 vẫn trích "`D-275` (2)" mà D-275 (2) nói "lỗi: `Failed` — đúng 1 dòng, UoW riêng **sau** khi UoW chính rollback", còn v0.8 cho job ra `PartiallySucceeded` trên dòng pha 1 (P3 #3). Hai đường hỏng phát sinh từ vòng đời mới: P2 #1, P3 #2.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | so E2 ↔ §12 bước (7) ↔ mục "Vòng đời" ↔ TC-07 ↔ TC-41 (iv); BR-008 ↔ §12 dòng 732 ↔ TC-08 (vii) ↔ D-578 (3); "cấm `Running` kẹt" ↔ "pha 3 tự lỗi ⇒ log `Error`" | 1 phát hiện (P3 #2) |
| D2 chéo tài liệu / code / D-xx | `RepRunLog.GhiCuaSo/HoanTat/MotPhan/ThatBai/YeuCauChayLai` (G10, G12); `ReportRebuildWorker.cs:53` (hàng đợi lấy **mọi** `Queued`, không lọc `JobName`), `:115-189`; `ReportAdminAppService.ResumeRebuildAsync :141-148` (không kiểm `JobName`); D-275 (2) dòng 289; D-580 (3) | 2 phát hiện (P2 #1, P3 #3) |
| D3 cơ chế thực thi | mô phỏng "lượt L2 `{D1, D3}` `PartiallySucceeded` → `POST /api/v1/reports/rebuild/{runId}/resume` → `ReportRebuildWorker`"; mô phỏng "pha 3 lỗi tạm thời" | 2 phát hiện (P2 #1, P3 #2) |
| D4 SQL chạy được | 0 khối `sql`/`bash`/`powershell`; advisory lock / `lock_timeout` PG17 **chưa chạy** — `psql` không có trong PATH | 0 phát hiện (chưa chạy) |
| D5 test/probe/tệp có thật | `ReportingAggregationWorker.cs:127-141, 144-164` ✅ (G11); `ReportRebuildWorker.cs:115-189` ✅; `:190`, `:238-241`, `:252` ✅ (G9); `UX_RepRunLogs_TenantId_Job_Projection_DangChay` có ghi chú as-built ở `ReportAdminAppService.cs:106-108` ✅ | 0 phát hiện |
| D6 nhãn tin cậy | 🔶 ở BR-008/§12 dòng 732 giữ nguyên; TC-07 ca mới là ⬜ kế hoạch (PostgreSQL thật) | 0 phát hiện mới (P3 #5, #6 chép lại) |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai thì làm gì: lượt `Aggregate` bị "chạy tiếp" không có guard (P2 #1); mục đối chiếu không có dòng cho lệch chữ D-275 (2)/D-580 (3) (P3 #3); `check:mermaid` không cần (v0.8 không đổi sơ đồ) | xem P2 #1, P3 #3 |

## Nguồn đồ thị đã dùng

| # | Truy vấn đồ thị | Kết quả (một dòng) |
|---|---|---|
| G9 | `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService.ClosePeriodAsync DoiChieuKhoangAsync DoiChieuMotNgayAsync ConLechChuaXuLy"` (vòng 6) | `[UnitOfWork(isTransactional: true)] :190`; INSERT kỳ `:238-241`; đếm `:249-250`; ném `0014` `:252`; `InsertAsync` không `autoSave` `:536`. |
| G10 | `graph: mcp__codegraph__codegraph_explore "RepRunLog.GhiCuaSo ReportRebuildWorker.XuLyMotLuotAsync ReportingAggregationWorker SetReportingWatermarkLagSeconds"` (vòng 6) | `GhiCuaSo :156-193`; worker: hàng đợi `Status == Queued` `:53`, pha 1 `:115-121`, vòng **liền** `CheckpointDate + 1 .. ToDate` `:123-163`, pha 3 `:165-189` (`MotPhan` khi `WindowsDone > 0`). |
| G11 | `graph: mcp__codegraph__codegraph_explore "ReportingAggregationWorker.DoWorkAsync GhiNhatKyThanhCongAsync NhatKyAggregate QuyetDinhNhatKy"` (vòng 6) | Khuôn aggregate as-built: chèn cuối UoW `:127-140`; lỗi ⇒ dòng `Failed` mới `:144-164`. |
| G12 | `graph: mcp__codegraph__codegraph_explore "RepRunLog.YeuCauChayLai callers ResumeRebuildAsync ReportAdminAppService"` (vòng 7) | `ResumeRebuildAsync :141-148` (`POST /api/v1/reports/rebuild/{runId:guid}/resume`, `ReportsController.cs:82`) gọi `YeuCauChayLai` trên **bất kỳ** lượt, **không** kiểm `JobName`; `YeuCauChayLai :243-259` cho `PartiallySucceeded` có checkpoint ⇒ `Queued`. |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §12 mục "Vòng đời dòng `RepRunLog`" dòng 747, E2 dòng 89, TC-07 dòng 811 (↔ `ReportAdminAppService.ResumeRebuildAsync :141-148`, `ReportRebuildWorker.cs:53, 123-189`, G10/G12) | **Lượt `Aggregate` `PartiallySucceeded` mới sinh ra bị API "chạy tiếp" nhận, và đường đó làm kẹt `Running` — đúng lỗi tài liệu cấm.** Trước v0.8, dòng `Aggregate` chỉ có `Succeeded` hoặc `Failed` không checkpoint (chạy tiếp ⇒ `0017`). Nay job dừng giữa chừng ⇒ `PartiallySucceeded` **có** `CheckpointDate`. `ResumeRebuildAsync` không kiểm `JobName` ⇒ người có `Reports.Rebuild` bấm "chạy tiếp" ⇒ `Queued`; `ReportRebuildWorker` lấy **mọi** `Queued` (`:53`) và chạy **liền** `CheckpointDate + 1 .. ToDate` (`:128`). Với tập không liền của TC-07 `{D1, D3}`: ghi D2 (ngày không thuộc tập) ⇒ `GhiCuaSo(D2)` đẩy `WindowsDone = 2 = WindowsTotal` ⇒ D3 ném `0015` ⇒ pha 3: lỗi + `WindowsDone > 0` ⇒ `MotPhan` ném `0015` vì `WindowsDone ≥ WindowsTotal` (`RepRunLog.cs:220`) ⇒ dòng ở lại `Running` ⇒ `UX_RepRunLogs_TenantId_Job_Projection_DangChay` chặn pha 1 của L2 ⇒ `23505` **mọi** nhịp, L2 chết tới khi sửa DB tay (vùng cấm). | Ghi ở §12 vòng đời + E2: lượt `Aggregate` **không** chạy tiếp được (nhịp sau là lượt mới). Đặt guard (⬜ kế hoạch `WP-33`, trong `ReportAdminAppService.cs` đã có trong ngân sách D-572 (5)): `ResumeRebuildAsync` ném `0015` khi `JobName ≠ Rebuild`, **và** `ReportRebuildWorker` chỉ lấy `JobName == Rebuild` (rào hai lớp). Thêm vào TC-07: gọi `POST rebuild/{runId}/resume` trên dòng `Aggregate` `PartiallySucceeded` ⇒ `0015`, dòng không đổi, nhịp L2 kế không `23505`. Cách khác (không cần code): job dùng `ThatBai` cả khi đã commit ≥ 1 ngày **và** không để `CheckpointDate` — nhưng `GhiCuaSo` luôn đặt checkpoint nên vẫn cần guard; chọn guard. |
| 2 | P3 | §12 mục "Vòng đời" dòng 747 câu "Pha 3 tự lỗi ⇒ log `Error` (không nuốt)" | Mâu thuẫn với "**cấm** để dòng `Running` kẹt" ngay câu trước: pha 3 lỗi tạm thời (DB rớt giữa pha 2 và pha 3) ⇒ dòng ở lại `Running` ⇒ `23505` ở pha 1 **mọi** nhịp sau ⇒ L2 chết vĩnh viễn sau một lần DB chập chờn. | Thêm luật dọn: ở pha 1, **trong khi** giữ khoá `report:tong-hop`, dòng `Aggregate` `Running` cùng `(tenant, projection)` là dòng mồ côi ⇒ `ThatBai("mo-coi")` ở cùng UoW pha 1 rồi mới chèn dòng mới + log `Warning` + metric; một ca trong TC-07 (pha 3 tiêm lỗi ⇒ nhịp kế vẫn chạy). |
| 3 | P3 | E2 dòng 89 trích "`D-275` (2)"; mục Đối chiếu (không có dòng) | D-275 (2) (`TẠM CHỐT`, dòng 289) nói lượt lỗi = "`Failed` — đúng 1 dòng, UoW riêng **sau** khi UoW chính rollback"; v0.8 cho job dừng sau ≥ 1 ngày ra `PartiallySucceeded` trên **dòng pha 1**, và D-580 (3) nói "dòng lỗi UoW riêng `D-275` (2)". Lệch chữ hợp lý (buộc bởi một UoW/ngày) nhưng không được ghi ⇒ người đọc D-275 sẽ cài lại "dòng `Failed` mới". | Thêm một dòng mục Đối chiếu: "`D-275` (2), `D-580` (3): lượt job đã qua pha 1 ⇒ chuyển **chính** dòng đó (`PartiallySucceeded` khi ≥ 1 ngày, `Failed` khi 0); dòng `Failed` mới chỉ cho lỗi trước pha 1 — lệch chữ có chủ" (hoặc một dòng `D-xx` nếu ORCH muốn). |
| 4 | P3 | §14.1 TC-42 dòng 845, ca (vi) "băm gồm ô D1" (còn từ vòng 6) | Băm kỳ không phủ bảng `REP-003` (D-572 (4); `TinhHashKyAsync :551-564`) ⇒ khẳng định không kiểm được; fixture còn cần D2 khớp nguồn lúc chốt, nếu không đối chiếu lại thấy lệch ⇒ `0014`. | Thay bằng "ô D1 = số của lượt rebuild đã commit; băm khớp băm lại"; ghi "nguồn D1/D2 không đổi giữa rebuild và chốt". |
| 5 | P3 | §13 dòng 776 `reporting_watermark_lag_seconds` (còn từ vòng 6) | Gauge chỉ được đặt sau commit/bỏ nhịp ⇒ job lỗi hoặc không chạy thì giá trị đứng yên (≈ 0) ⇒ ngưỡng 28 h / 900 s không bao giờ vượt đúng lúc cần. | Đặt gauge cả ở nhịp lỗi, và để L2 đặt lại gauge cho mọi projection `REP-003` mỗi nhịp. |
| 6 | P3 | §1 NFR-013, §13 dòng 770 (còn từ vòng 6) | "< 30 s cho kỳ 31 ngày" lấy từ hạn chờ lượt ghi, chưa có số đo khả thi trên seed NFR-002 (NFR-002 cho 5 phút/ngày). | DoR §14.4: đo sớm; vượt ⇒ hỏi DEC, không tự nới. |

> **0 P1 · 1 P2 · 5 P3** ⇒ `DOC-OK` (0 P1, < 3 P2). Hai P2 vòng 6 đã đóng; máy trạng thái của vòng đời ba pha **hợp lệ** với `RepRunLog` as-built kể cả tập ngày không liền. P2 #1 mới nên sửa trước code `WP-33` (một câu tài liệu + guard hai lớp + một ca TC-07).

## Không kiểm được

- **D4:** 0 khối `sql`; advisory lock / `lock_timeout` PG17 **chưa chạy** — `psql` không có trong PATH, `docker` bị hook vai chặn.
- **D7 #14:** `check:mermaid` không chạy được (hook vai chặn `npm`); v0.8 không đổi sơ đồ.
- P2 #1, P3 #2 là kết luận **tĩnh** (đồ thị + đọc mã), chưa chạy integration.
- Chế độ KIỂM NHANH: chỉ đọc phần đổi v0.7→v0.8 và các mục liên quan trực tiếp.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 6 (20/12/2026, v0.7 — DOC-OK: 0 P1, 2 P2, 3 P3)

| # vòng 6 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (TC-08 (vii) sai kết quả sau `0014`) | đã đóng | P2 |
| 2 (vòng đời `RepRunLog` job L1/L2) | đã đóng; đường "chạy tiếp" ⇒ P2 #1 vòng 7 | P2 |
| 3 (TC-42 (vi) băm) | còn ⇒ P3 #4 vòng 7 | P3 |
| 4 (gauge độ trễ) | còn ⇒ P3 #5 vòng 7 | P3 |
| 5 (NFR-013) | còn ⇒ P3 #6 vòng 7 | P3 |

### Vòng 5 (20/12/2026, v0.6 — DOC-CHANGES: 0 P1, 3 P2, 10 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–3 | đã đóng (v0.7) | P2 |
| 4–13 | đã đóng (v0.7) | P3 |

### Vòng 4 (20/12/2026, v0.5 — DOC-CHANGES: 2 P1, 5 P2, 14 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–2 | đã đóng — D-578, §3 R1–R7 | P1 |
| 3–7 | đã đóng | P2 |
| 8–21 | đã đóng | P3 |

### Vòng 1–3 (24/11/2026)

Vòng 1: 13 phát hiện (2 P1, 7 P2, 4 P3); vòng 2: 1 P2 + 2 P3; vòng 3: 2 P3 — **tất cả đã đóng** trước v0.5.

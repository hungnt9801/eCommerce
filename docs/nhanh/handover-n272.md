# Handover N272 — WP-33 / hàng `T-33` (chuỗi `gd3-3`, `doc-gate` `REP-003`) — XONG: DOCREV vòng 6 + vòng 7 `DOC-OK` (0 P1 · vòng 7: 1 P2 · 5 P3)

> Phiên `N272` · chuỗi `gd3-3` · WP-33 · hàng `T-33` (`loai=doc-gate`, mã `REP-003`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `042057bb` = commit đóng `N271`) · ngày 20/12/2026.
> Phiên này: `decider` `D-580` (đơn vị commit) → `ba` v0.7 (3 P2 vòng 5 + 10 P3) → `docrev` vòng 6 `DOC-OK` (2 P2) → `ba` v0.8 (2 P2) → `docrev` vòng 7 `DOC-OK` (1 P2 mới, để nguyên). Dừng sửa ở vòng 7: ba vòng sửa liên tiếp vẫn sinh P2 mới từ chính phần sửa; DoD của hàng đã đạt.

## 1. Đã xong — việc + số đo

Hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration) — build/test bỏ qua có lý do "hàng thuần tài liệu".

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (baseline) | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` (baseline + sau v0.7 + sau v0.8) | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** (đầu phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md -WP14` | 0 | `KET QUA: DAT` — 16/16 heading · 14/14 BR có test · mục đối chiếu có · 0 TODO · v0.8 (dòng "2 Open" là đếm nhầm tên cột, như `N271`) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/REP-003-docreview.md` | 0 | `verdict=DOC-OK · P1=0 · P2=1` · `KET QUA: DAT` (vòng 7) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` (215 dòng, tới `D-580`) |

| Việc | Kết quả |
|---|---|
| `decider` `D-580` | một UoW cho **một** ngày đích (`requiresNew`), cấm lồng UoW ngày vào UoW ngoài (giữ khoá tới commit ngoài); lỗi ở ngày D ⇒ rollback ô D, ngày trước đã commit, lượt dừng, rebuild `PartiallySucceeded`; rollup vòng quay: một UoW/kỳ; lệch chữ có chủ với `D-572` (1)/⑥(ii), `D-579` (1)(2)/② |
| BA v0.7 | §4.1 vẽ lại theo vòng lặp mỗi ngày; đồng bộ `D-580` ở §1, §8.2, §12, TC-41/42/45/47; `ClosePeriodAsync` phải **lưu (không commit)** trước khi đếm dòng mở (BR-008, TC-08 (vii)); Q20 `Closed`; NFR-013; 10 P3 vòng 5 |
| DOCREV vòng 6 | `DOC-OK` — 0 P1, 2 P2 (TC-08 (vii) kết quả không thể xảy ra; vòng đời `RepRunLog` lượt job dưới một UoW/ngày) |
| BA v0.8 | TC-08 (vii): `0014` ⇒ cả giao dịch rollback, 0 kỳ `DaChot`; `RepRunLog` L1/L2 ba pha (Running UoW riêng → mỗi ngày `GhiCuaSo` → trạng thái kết thúc trên **chính** dòng đó), TC-07 ca `{D1, D3}` |
| DOCREV vòng 7 | `DOC-OK` — 0 P1, 1 P2 mới, 5 P3; hai P2 vòng 6 đóng thật; máy trạng thái ba pha khớp `RepRunLog` kể cả tập ngày không liền |

DoD của hàng (`DOCREV DOC-OK` + `check-agent-artifact -Kind docreview` exit 0 + `kiem-link-tai-lieu` PASS) **ĐẠT**. **Không** tạm duyệt `REP-003` (mã đỏ cứng §2.1 hồ sơ uỷ quyền): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` sẽ không qua cho tới khi người ký.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Nợ tài liệu còn lại (mục 5) thuộc `ba`/`arch` trước khi code `WP-33`.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-580` | `TẠM CHỐT (DEC)` · xem lại = release (M4) | Q20: đơn vị commit = một UoW/ngày đích; cấm lồng; lệch chữ có chủ `D-572`/`D-579`; cách lùi: một commit `docs/**` (hiện) / bỏ `requiresNew` sau `WP-33` code (0 migration) |

Dòng nằm trong `docs/agents/hang-doi-xem-lai.md`. **Chờ người (không chặn):** kế toán duyệt lô M4 `D-566`…`D-580`; số tháng lưu trữ luật định `Q7` (R3-3) chỉ chặn việc bật job dọn; ký biên bản người cho `REP-003` (mã đỏ).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P2 vòng 7:** lượt `Aggregate` `PartiallySucceeded` có checkpoint ⇒ `ResumeRebuildAsync` (`:141-148`, không kiểm `JobName`) đưa về `Queued`, `ReportRebuildWorker` chạy liền ngày ⇒ tập không liền ném `0015` ⇒ dòng kẹt `Running` ⇒ `23505` mọi nhịp L2. Sửa tài liệu: ghi "lượt `Aggregate` không chạy tiếp được" (§12, E2), guard `JobName == Rebuild` ở resume + worker, ca TC-07 mới. **Kết luận tĩnh, chưa đo** | `ba` → `docrev` kiểm nhanh · trước `arch` `WP-33` |
| 2 | P3 vòng 7: dòng `Running` mồ côi khi pha 3 tự lỗi (ghi chuyển `ThatBai` ở pha 1 dưới khoá `report:tong-hop`) · lệch chữ `D-275` (2) chưa ghi vào mục Đối chiếu · TC-42 (vi) "băm gồm ô D1" trái `D-572` (4) · gauge `reporting_watermark_lag_seconds` đứng yên khi job lỗi · NFR-013 (<30 s) chưa có số đo khả thi | `ba` · cùng đợt với #1 |
| 3 | Hai ngưỡng do BA tự đặt (watermark lag 28 h; NFR-013 < 30 s) chưa có dòng `D-xx` | `decider`/`docrev` xác nhận · trước release |
| 4 | `REP-002` (luật ngày đích `D-577`, race `D-579`, đơn vị commit `D-580`, câu kế toán "ship thu", đẳng thức `D-574`); `REP-001`/`WP-26` (đóng dòng lệch `D-578`, `ClosePeriodAsync` đếm trước khi lưu — lỗi as-built; dòng `TonKho` ngày quá khứ chặn chốt kỳ) | `ba`/`arch` + người · trước release |
| 5 | Tài liệu qua 8 phiên bản (v0.2 → v0.8, nhiều TC) nhưng **chưa** `arch`/`qa` chạm code; các kết luận về khoá/`23505`/`SaveChanges`/`UnitOfWork` là tĩnh; D4 (advisory lock PG17) chưa chạy vì không có `psql` | `arch`/`qa` · `WP-33` code |
| 6 | `ClosingReserved`/`ClosingAvailable` lấy từ `InventoryItem` hiện tại (chạy lại ngày cũ ghi số hôm nay) — chưa có câu riêng | `ba`/`decider` |
| 7 | Hook báo "thiếu khối JSON" dương tính giả (ba ×1, docrev ×1 phiên này) — cùng họ nợ N260…N271 | `ops` |
| 8 | Nhánh theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG T-33 → mở T-34 (WP-34, `ACC-001` — xuất liệu kế toán: BA soạn bảng câu hỏi R3-3 cho kế toán, xác nhận chỉ tiêu thụ `IReportFactReader` `D-183`).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung`; `PH next` → `T-34`. `REP-003` v0.8 là mã đỏ ⇒ **không** tạm duyệt; nợ #1/#2 mục 5 làm khi mở lại `REP-003` (không chặn `T-34`).

```text
Trạng thái phiên: XONG T-33 → mở T-34 (ACC-001).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · tiếp từ `042057bb`; commit `eb4782c1` (v0.7, điểm xanh giữa phiên) + commit đóng `N272` (SHA: `git log -1`) chỉ chạm `docs/**`, `agents/state/**`. Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3`, không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N272) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, tự chạy lại `check-feature-doc`, `check-agent-artifact`, link, mermaid sau từng vai |
| `decider` | 1 | `D-580` |
| `ba` | 2 (1 lần gọi + 1 `SendMessage`) | v0.7 · v0.8 |
| `docrev` | 2 (1 lần gọi + 1 `SendMessage`) | vòng 6 `DOC-OK`, vòng 7 `DOC-OK` (vòng 7 không phải ngữ cảnh sạch hoàn toàn — dùng lại agent vòng 6) |

Ghi ngoài vùng lọt: 0 (`git status` chỉ có `docs/**`, `agents/state/**`). Cảnh báo "thiếu khối JSON" ×2 (ba, docrev) là dương tính giả (§5 #7) — cả hai vai đều trả khối JSON. Hạn mức `/usage`: chưa đo.

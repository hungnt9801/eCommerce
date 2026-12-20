# Handover N271 — WP-33 / hàng `T-33` (chuỗi `gd3-3`, `doc-gate` `REP-003`) — DỞ DANG: DOCREV vòng 5 `DOC-CHANGES` (0 P1 · 3 P2 · 10 P3)

> Phiên `N271` · chuỗi `gd3-3` · WP-33 · hàng `T-33` (`loai=doc-gate`, mã `REP-003`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `59ba29fa` = commit đóng `N270`) · ngày 20/12/2026.
> Phiên này: `ba` đối chiếu → `decider` ×6 (Q7, Q12–Q16) → `ba` v0.4 → `decider` Q17 → `ba` v0.5 → `docrev` vòng 4 (`DOC-CHANGES`, 2 P1) → `decider` `D-578`/`D-579` → `ba` v0.6 → `docrev` vòng 5 (`DOC-CHANGES`, 0 P1). Chạm trần vòng DOCREV ⇒ dừng ở điểm xanh của máy (mục bị chặn: `docs/agents/doc-gate-2026-12-20.md`).

## 1. Đã xong — việc + số đo

Hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration) — build/test bỏ qua có lý do "hàng thuần tài liệu".

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (baseline) | 0 | PASS — 0 tham chiếu chết (~40 s) |
| `npm --prefix tools run check:mermaid` (baseline) | 0 | không lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** (đầu phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md -WP14` | 0 | `KET QUA: DAT` — 16/16 heading · 14/14 BR có test · mục đối chiếu dòng 1037 · 0 TODO · v0.6, 47 TC (dòng "2 Open" là đếm nhầm tên cột `Opening*`; Q12–Q19 `Closed`) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/REP-003-docreview.md` | 0 | `verdict=DOC-CHANGES · P1=0 · P2=3` · `KET QUA: DAT` |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` (214 dòng, tới `D-579`) |

| Việc | Kết quả |
|---|---|
| BA v0.3 (đối chiếu `D-566`…`D-571`) | thiếu giá vốn ⇒ `NULL` + `CostMissing`, **cấm ghi/hiển thị/xuất `0`** ở cả bốn nhóm số; thay-cả-ô thay upsert; CHECK cặp `CostMissing`; sửa P3 vòng 3 (§8.2 khoá, D10/§13 dòng) |
| `decider` ×6 | Q12→`D-572`, Q13→`D-573`, Q14→`D-574`, Q15→`D-575`, Q16→`D-576`, Q7→`TIEN_LE` theo `D-182` (không dòng mới) |
| BA v0.4 / v0.5 | áp `D-572`…`D-576`; Q17→`D-577` (lookback là cửa sổ đọc lại, ngày đích tất định theo `ClosedAtUtc`) |
| DOCREV vòng 4 | `DOC-CHANGES` — 2 P1 (không có đường đóng dòng lệch ⇒ `0014` vĩnh viễn; "chỉ thêm giá trị `RepProjection`" sai phạm vi — worker/đối chiếu rẽ nhánh nhị phân) · 5 P2 · 14 P3 |
| `decider` `D-578`/`D-579` | đóng dòng lệch tự động ở lõi `DoiChieuMotNgayAsync` (ba trạng thái); khoá ô exclusive theo `(tenant, projection, ngày)` |
| BA v0.6 | đóng 2 P1 + 5 P2 + P3 #8–#21; bảng R1–R7 điểm rẽ nhánh; bỏ `RptAggregationRuns`/`RptReconciliations`; dùng lại 4 metric `reporting_*` |
| DOCREV vòng 5 | `DOC-CHANGES` — **0 P1**; P1/P2 vòng 4 đóng thật; 3 P2 mới (§2) + 10 P3 |

DoD của hàng (`DOCREV DOC-OK`) **CHƯA ĐẠT**. **Không** tạm duyệt `REP-003` (mã đỏ cứng §2.1).

## 2. Chưa xong / cắt giữa

`REP-003` ở bước **D2 sau vòng 5** (điểm xanh của máy; chưa `DOC-OK`). Việc còn — chi tiết ở `docs/agents/doc-gate-2026-12-20.md`:

| # | Mức | Chỗ | Việc |
|---|---|---|---|
| 1 | **P2** | §4.1 sơ đồ (dòng ~199–205) | đọc fact/tính số **trước** khoá, thiếu bước giữ ô exclusive ⇒ vẽ lại theo §12/`D-579` (2) |
| 2 | **P2** | §12 dòng 737–738 vs §1 Basic 3, E2, §8.2 #8, §12 dòng 714, TC-41 (iv) | "một UoW/ngày đích" vs "một UoW/rollback cả tập" — đồng bộ 5 chỗ, ghi lệch chữ `D-572`/`D-579` có chủ (hoặc dòng `D-xx`) |
| 3 | **P2** | BR-008, §1 Basic 5, TC-08 (ii)/(vii) | `ClosePeriodAsync` (`:536`/`:249`) đếm dòng mở khi đối chiếu lại chưa lưu ⇒ TC-08 (ii) đỏ + chốt lọt; bắt lưu trước khi đếm + TC-08 (vii) PG thật. **Suy từ code, chưa đo** |
| 4 | P3 ×10 | docreview vòng 5 | xem `doc-gate-2026-12-20.md` mục 4 |

**Chưa làm (có chủ đích):** `rep-002` (v0.11), `rep-001`, `shp-002` — **không** sửa ở hàng này; nợ ghi ở `rep-003` §14.4 và `doc-gate-2026-12-20.md`. Phát hiện ngoài phạm vi từ BA (chưa có câu): `ClosingReserved`/`ClosingAvailable` lấy từ `InventoryItem` là trạng thái hiện tại ⇒ chạy lại ngày cũ ghi số hôm nay vào ngày cũ (`D-47` ⑦, `D-272`) — cần câu riêng; xem §14.4.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-572` | `TẠM CHỐT (DEC)` · xem lại = release (M4) | Q12: cổng kỳ chốt `0011` cho mọi ô bị chạm + dịch vụ cổng dùng chung + `pg_advisory_xact_lock_shared`/exclusive với `ClosePeriodAsync`; kỳ chốt trước `WP-33` ⇒ `NULL` + cờ đọc |
| `D-573` | `TẠM CHỐT (DEC)` | Q13: nhóm tiền theo nguồn `DonHang` REP-002 qua một port; `GrossOrders` theo ngày tạo; huỷ/hoàn theo ngày sự kiện; cột `RevenueOrderCount` |
| `D-574` | `TẠM CHỐT (DEC)` | Q14: `NetRevenueAmount` = gộp − chiết khấu, **không** gồm ship thu; `Σ LG2 = REP-002.GrossProfitAmount` |
| `D-575` | `TẠM CHỐT (DEC)` | Q15: đồng nhất bề mặt `WP-26` (mã `eCommerce:Reports:*`, quyền `Reports.*` + `Reports.GrossMargin`, `RepRunLog`/`RepConsistencyCheck`); thay một phần `D-184` |
| `D-576` | `TẠM CHỐT (DEC)` | Q16: `TurnoverRatio = 2×Cogs/(giá trị đầu + cuối)`; `MovementClass = 4 Unclassified`; thay một phần `D-176` |
| `D-577` | `TẠM CHỐT (DEC)` | Q17: lookback L2 = cửa sổ đọc lại; ngày đích tất định theo `RepPeriodClose.ClosedAtUtc` |
| `D-578` | `TẠM CHỐT (DEC)` | đóng dòng lệch tự động ở lõi `DoiChieuMotNgayAsync` (`KhongSoDuoc`/`Khop`/`Lech`), rebuild không đóng |
| `D-579` | `TẠM CHỐT (DEC)` | khoá ô exclusive `(tenant, projection, ngày)`; `23505` chỉ là hàng rào cuối |

Cả tám dòng nằm trong `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact.ps1 -Kind decision` exit 0. Cách lùi: chỉ sửa tài liệu (hiện) / một commit code sau `WP-33` (0 migration cho phần lớn). **Chờ người (không chặn):** kế toán duyệt lô M4 `D-566`…`D-579`; số tháng lưu trữ luật định `Q7` (R3-3) chỉ chặn việc bật job dọn.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 3 P2 + 10 P3 của docreview vòng 5 (§2) | `ba` → `docrev` kiểm nhanh · phiên kế |
| 2 | `REP-002`: luật ngày đích `D-577`, race `ChayKhoangAsync`‖`ChayAsync` (`D-579`), câu kế toán "ship thu", đẳng thức `D-574` | `ba` khi mở lại `REP-002` · trước release |
| 3 | `REP-001`/`WP-26`: đóng dòng lệch tự động (`D-578`); dòng `TonKho` ngày quá khứ chặn chốt kỳ vĩnh viễn; `ClosePeriodAsync` đếm trước khi lưu (P2 #3) | `arch`/`ba` + người · trước release |
| 4 | Tài liệu qua 6 phiên bản trong một phiên (v0.2 → v0.6, 47 TC) nhưng **chưa** `arch`/`qa` chạm code; các kết luận về khoá/`23505`/`SaveChanges` là tĩnh | `arch`/`qa` · `WP-33` code |
| 5 | `ClosingReserved`/`ClosingAvailable` lấy từ `InventoryItem` hiện tại (chạy lại ngày cũ ghi số hôm nay) | `ba`/`decider` · câu riêng |
| 6 | Hook báo "thiếu khối JSON" dương tính giả (ba ×1, decider ×1…) — cùng họ nợ N260…N270 | `ops` |
| 7 | Nhánh theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `T-33` → mở lại `T-33` (WP-33, `REP-003` v0.6 — sửa 3 P2 của docreview vòng 5 rồi DOCREV kiểm nhanh).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung`; `PH next` → `T-33` (`dodang`). Đọc `docs/agents/doc-gate-2026-12-20.md` + `docs/reviews/REP-003-docreview.md` (vòng 5).
- `ba` (agent mới hoặc tiếp) sửa **chỉ** P2 #1–#3 (+ P3 rẻ cùng mục); nếu P2 #2 cần chốt đơn vị commit thì gọi `decider` trước (một dòng `D-xx`). `docrev` **vòng kiểm nhanh** đúng `changedSections`. `REP-003` là mã đỏ cứng ⇒ chỉ `DOC-OK`, **không** tạm duyệt.

```text
Trạng thái phiên: DỞ DANG T-33 → mở lại T-33 (REP-003 v0.6, 3 P2 docreview vòng 5).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · tiếp từ `59ba29fa`; commit phiên `N271` chỉ chạm `docs/**`, `agents/state/**` (SHA: `git log -1`). Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3`, không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N271) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, tự chạy lại mọi script kiểm sau từng vai, handover |
| `ba` | 4 (1 lần gọi + 3 lần `SendMessage`) | v0.3 · v0.4 · v0.5 · v0.6 |
| `decider` | 8 | `D-572`…`D-577` (Q7 `TIEN_LE`), `D-578`+`D-579` một lượt |
| `docrev` | 2 | vòng 4 `DOC-CHANGES`, vòng 5 `DOC-CHANGES` |

Số lần chặn dừng: chưa đo. Ghi ngoài vùng lọt: 0 (`git status` chỉ có `docs/**`, `agents/state/**`). Cảnh báo "thiếu khối JSON" (`artifacts/agents/canh-bao.jsonl`) ×≥2 (ba, decider) là dương tính giả (§5 #6). Hạn mức `/usage`: chưa đo.

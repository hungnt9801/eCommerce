# Handover N275 — WP-29 / hàng `T-29` (chuỗi `gd3-3`, `doc-gate` `REC-003`) — XONG: DOCREV vòng 4 `DOC-OK` (0 P1 · 0 P2 · 3 P3), `REC-003` v0.8, `D-590`

> Phiên `N275` · chuỗi `gd3-3` · WP-29 · hàng `T-29` (`loai=doc-gate`, mã `REC-003`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `6dabf539`) · ngày 21/12/2026.
> Chuỗi việc: `ba` v0.6 (đối chiếu: P2 #1 → câu hỏi Q19, P2 #2 sửa thân, điều kiện file bảng kê thật R3-4, M4 `D-124`/`D-125`, P3 #3–#11) → `decider` `D-590` (Q19) → `ba` v0.7 (áp `D-590`) → `docrev` vòng 3 `DOC-CHANGES` (0 P1 · 3 P2 · 5 P3) → `ba` v0.8 (sửa 3 P2 + 5 P3) → `docrev` vòng 4 `DOC-OK`. Dừng sửa ở `DOC-OK`, không gọi `ba` thêm (luật `doc-gate` §1 D2).

## 1. Đã xong — việc + số đo

Hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration) — build/test bỏ qua có lý do "hàng thuần tài liệu".

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (baseline + cuối phiên) | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` (baseline + cuối phiên) | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** (đầu phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/reconciliation/rec-003-doi-soat-cod-import-excel.md -WP14` | 0 | `KET QUA: DAT` — 16/16 heading · 16/16 BR có test · mục đối chiếu Nhanh có (dòng 1162) · 0 TODO · v0.8 (14 dòng "Open" là đếm cả chữ `Open` trong lịch sử) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/REC-003-docreview.md` | 0 | `verdict=DOC-OK · P1=0 · P2=0` · `KET QUA: DAT` (vòng 4) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` (225 dòng, tới `D-590`) |

| Việc | Kết quả |
|---|---|
| `D-590` (Q19, P2 #1 vòng 2) | Dòng `OutOfPeriod` **đúng tiền** phát `CodLineMatchedEto` (không phát `CodLineMismatchedEto`); hai vị từ thuần loại trừ nhau `CodLine.PhatMatchedEto()` / `PhatMismatchedEto()` ở `Reconciliation.Domain`, mọi điểm phát (bước ghi outbox, A4, đóng lệch) gọi chung; đóng `CodDiscrepancy(OutOfPeriod)` ⇒ 0 `CodLineResolvedEto`; `OutOfPeriod` lệch tiền giữ `D-126` (`ReasonCode = AmountMismatch`); 0 sửa `shp-003`, 0 trường ETO/enum/migration. Thay một phần `D-126` (1). `reviewBefore = release` (kế toán duyệt lô M4) |
| BA v0.6 | P2 #2: snapshot `MissingInFile` chỉ loại vận đơn có dòng file ở batch còn hiệu lực **của phiên khác**; `Superseded` chuyển vào UoW **trước** đối chiếu (bước 5/7/8, A2, A4, §3.1 #8, §4.1, §12, BR-011); TC-20 (e2), TC-25 (b)(c). Điều kiện file bảng kê thật R3-4 (header · Q2 · §14.4 · đối chiếu); M4 `D-124`/`D-125` ở Q14/Q15/§14.4; P3 #3–#11 (`reasonCode`, một dạng nội dung file `IRemoteStreamContent` + `multipart/form-data`, retention "không xoá", tách hàng Q15/Q16, TC-40 (c) phía Sales); Q4 đóng theo `D-173`; tên method `ICodLedgerReader` theo `D-563`; Q19 + **Q20** (mới, `Open`) |
| BA v0.7 → v0.8 | Áp `D-590` (A3, BR-014, §3.1 #6, §7.1, §12, TC-20 (d), TC-43 (vi)–(viii), Q19 `Closed`); sửa vòng 3: dung sai `ToleranceMinorUnits` giữ 0 tới khi Q10 chốt + hệ quả `0310` → DLQ + chiều dung sai ở TC-43 (viii); **một câu duy nhất** về cổng file bảng kê thật ở header/Q2/§14.4/đối chiếu (toàn bộ code `WP-29` chờ file); CHECK #18 viết lại hai vế AND/OR (đã đo trên PostgreSQL 17, 9 ca); số dòng code (`eCommerceHttpApiHostModule.cs`, `eCommerceDbContext.cs`, `eCommerceMetrics.cs:483-488` 11 nhãn `Forbidden`); F16 + TC-36 map HTTP `Recon:03xx` |
| DOCREV vòng 3 → 4 | vòng 3 `DOC-CHANGES` (0 P1 · 3 P2 · 5 P3; 11 phát hiện vòng 2 đóng hết) → vòng 4 **`DOC-OK`** (0 P1 · 0 P2 · 3 P3; 8 phát hiện vòng 3 đóng hết); vòng 4 tự chạy lại CHECK #18 trong `BEGIN…ROLLBACK` (`docker exec ecommerce-postgres psql`) |

DoD của hàng (`DOCREV DOC-OK` + `check-agent-artifact -Kind docreview` exit 0 + `kiem-link-tai-lieu` PASS) **ĐẠT**. **Không** tạm duyệt `REC-003` (mã đỏ cứng §2.1 hồ sơ uỷ quyền, `D-141`/`D-561`): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-29` sẽ không qua cho tới khi người + kế toán ký ở `T-n` **và** có file bảng kê thật GHN/GHTK (R3-4, Q2). Không chạy probe vì mã đỏ.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Nợ tài liệu (mục 5) thuộc `ba`/`arch` trước khi code `WP-29`.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev; `docrev` chỉ chạy `BEGIN…ROLLBACK` trên DB dev).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-590` | `TẠM CHỐT (DEC)` · xem lại = release (M4) | `REC-003`-Q19: dòng `OutOfPeriod` đúng tiền phát `CodLineMatchedEto`; hai vị từ loại trừ nhau (xem mục 1) |

Nằm trong `docs/agents/hang-doi-xem-lai.md`. Cách lùi: một commit `docs/**` (hiện) rồi dòng `D-xx` thay thế; sau code `WP-29` (trước release): bỏ vế `OutOfPeriod` khỏi `PhatMatchedEto()` + sửa TC-20 (d)/TC-43 (0 migration, 0 sửa `SHP-003`). **Chờ người (không chặn):** kế toán duyệt lô M4 `D-124`/`D-125`/`D-590`; người liên hệ GHN/GHTK lấy **file bảng kê thật** (R3-4/Q2) — chặn toàn bộ code `WP-29`; ký biên bản người ở `T-n` (`REC-003` mã đỏ) kèm câu `Q10` (dung sai), `Q18`, `Q20`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **`Q10` (dung sai)** còn `Open`: "giữ `ToleranceMinorUnits` = 0" chưa có cơ chế (hằng hay Setting; không test đỏ khi đặt > 0). BA đề xuất `Q10b` (a: hằng 0 · b: `PhatMatchedEto()` chỉ nhận Declared = Ledger chính xác · c: `SHP-003` so cùng dung sai) — **chưa** gửi decider vì không chặn DoD (hàng chỉ giao **một** câu DEC). Dung sai > 0 ⇒ `SHP-003` NÉM `0310` → DLQ hàng loạt (`D-564` (7)) | `decider`/người ở `T-n` · trước `arch` `WP-29` |
| 2 | **`Q18`** (`CodLineResolvedEto` chỉ phát khi batch còn hiệu lực; mặc định hiện tại NÉM → DLQ, khuyến nghị (a)) và **`Q20`** (dòng file gắn bản ghi sổ COD `Cancelled`: khuyến nghị (a) thêm `LedgerCancelled = 5` cuối enum, 0 ETO) còn `Open`; cả hai dùng chung vị từ `D-126`/`D-590` | `decider` · trước `arch` `WP-29` |
| 3 | P3 vòng 4: nhãn 🔶 "chưa chạy PostgreSQL" ở Pre-Condition, §5.3 #15/#18/#19, F7 đã cũ (đã đo ⇒ đổi ✅ kèm nguồn); §8.1 #2 (dòng 696) có token thừa `/` | `ba` · cùng đợt mở lại |
| 4 | **File bảng kê thật GHN/GHTK (R3-4/Q2)** chưa có: profile `CodCarrierSession`, BR-004, A5, TC-02/TC-18/TC-37 chưa kiểm chứng; toàn bộ code `WP-29` chờ file | người (liên hệ hãng) · trước `WP-29` code |
| 5 | Mã lỗi `Recon:03xx` chưa map HTTP trong host (mặc định ABP trả 403 ⇒ lỗi dòng `0303` hiện "thiếu quyền") — việc kèm F16 + TC-36 ở `WP-29` code | `be`/`qa` · `WP-29` |
| 6 | §5.3 #2/#3/#5/#11–#13/#16 (DDL) chưa chạy trên PostgreSQL, chưa có migration EF thật; căn cứ pháp lý §11 ("10 năm") cần kế toán xác nhận | `qa`/kế toán · `WP-29` / release |
| 7 | Nợ mở từ `N274`: `ACC-001` P2 vòng 3 #1/#2/#3 (mã `409` E5, `INSERT DangTao` ở UoW riêng, P3 §4.1/NFR-09/TC-12); `rep-001` chờ lô ký `gd3-3` hàng `T-n` | `ba`/`arch` · trước release |
| 8 | Hook báo "thiếu khối JSON" dương tính giả (`ba` ×3, `decider`, `docrev` ×2 phiên này — cả vai đều trả khối JSON) — cùng họ nợ N260…N274; `canh-bao.jsonl` 800 dòng | `ops` |
| 9 | Nhánh theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG T-29 → mở T-5 (WP-28, đóng nhánh tài liệu: `git diff --name-only` chỉ `docs/**` + `agents/state/**`, `check-feature-doc` cho 6 mã đỏ, rồi đẩy fast-forward vào `tich-hop/gd3-3`, `D-561` ③).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung`; `PH next` → `T-5`. `REC-003` v0.8 là mã đỏ ⇒ **không** tạm duyệt; nợ #1/#2/#3 mục 5 làm khi mở lại `REC-003` (không chặn `T-5`). Sau `T-5` chỉ còn `T-n` (việc của người + kế toán).

```text
Trạng thái phiên: XONG T-29 → mở T-5 (đóng nhánh tài liệu WP-28).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · tiếp từ `6dabf539`; commit đóng `N275` (SHA: `git log -1`) chỉ chạm `docs/**`, `agents/state/**`. Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3`, không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N275) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, tự chạy lại `check-feature-doc`, `check-agent-artifact`, link, mermaid sau từng vai |
| `decider` | 1 | `D-590` (Q19); `Q18`, `Q20`, `Q10b` giữ `Open` (ngoài phạm vi một câu DEC của hàng) |
| `ba` | 3 | v0.6 (đối chiếu) · v0.7 (áp `D-590`) · v0.8 (sửa docreview vòng 3) |
| `docrev` | 2 | vòng 3 `DOC-CHANGES`, vòng 4 `DOC-OK` (ngữ cảnh sạch mỗi lần) |

Ghi ngoài vùng lọt: 0 (`git status` chỉ có `docs/**`, `agents/state/**`). Cảnh báo "thiếu khối JSON" là dương tính giả (§5 #8). Hạn mức `/usage`: chưa đo.

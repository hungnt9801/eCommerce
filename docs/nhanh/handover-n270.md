# Handover N270 — WP-32 / hàng `T-32` (chuỗi `gd3-3`, `doc-gate` `REP-002`) — XONG: DOCREV vòng 8 `DOC-OK` (0 P1 · 1 P2 · 4 P3)

> Phiên `N270` · chuỗi `gd3-3` · WP-32 · hàng `T-32` (`loai=doc-gate`, mã `REP-002`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `6e1249c5` = commit đóng `N269`) · ngày 19/12/2026.
> Tiếp phiên dở `N269` (DOCREV vòng 6 `DOC-CHANGES`). Phiên này: `decider` → `ba` v0.10 → `docrev` vòng 7 (`DOC-CHANGES`, 1 P1 mới) → `ba` v0.11 → `docrev` vòng 8 `DOC-OK`. Đúng trần 2 lần làm lại mỗi vai trong phiên.

## 1. Đã xong — việc + số đo

Hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration) — build/test bỏ qua có lý do "hàng thuần tài liệu".

| Lệnh (đo lại cuối phiên) | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md -WP14` | 0 | `KET QUA: DAT` — 16/16 heading · 18/18 BR có test · mục đối chiếu dòng 1118 · §15 0 câu Open · 0 TODO |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/REP-002-docreview.md` | 0 | `verdict=DOC-OK · P1=0 · P2=1` · `KET QUA: DAT` |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` (206 dòng) |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** (đầu phiên) |

| Việc | Kết quả |
|---|---|
| `decider` `D-571` (Q18) | kỳ `DaChot` trước `WP-32` **không có lãi gộp**, cờ đọc mới `ReadModelBeforeGrossMargin` (không cột, không migration); `FeesNotAggregated` thu hẹp ở ngày ngoài kỳ `DaChot`; giữ cổng `Reports:0011`; mở lại kỳ + tổng hợp chỉ là hệ quả ghi ở §12 (quyết định kế toán thuộc `REP-001`) |
| BA v0.10 (commit `edeb9767`) | P1 vòng 6: cột `CostMissing` `NOT NULL DEFAULT true` (+ `HasSentinel(true)`, TC-78); P2 #2: tính lại ô nạp **mọi** dòng `BusinessDate = D` (TC-42 ⑩); P2 #3 theo `D-571` (TC-79); 6 P3. 79 TC |
| DOCREV vòng 7 | `DOC-CHANGES` — 1 P1 mới (`23505` khi dòng `DonHang` đã có fact ở ô **mở** khác: dữ liệu `WP-08` theo `CreationTime`, hoặc mở lại kỳ rồi rebuild; docrev đo thật trên PG dev trong `BEGIN…ROLLBACK`) · 3 P3 |
| BA v0.11 (commit `5e81829a`) | bao đóng ô bị chạm `S` (lặp tới khi không đổi; cổng `0011` → xoá mọi ô `S` → chèn, một UoW, ngày tăng dần); §12 "Chiến lược transaction" sửa theo code thật (job = một UoW cả lượt, `POST /aggregate` = UoW request, rebuild = một UoW mỗi cửa sổ ngày); §7.2 "ba truy vấn"; TC-42 ⑪; 3 P3. Chọn "tính lại tự động trong lượt", không bắt rebuild trước khi bật job |
| DOCREV vòng 8 | **`DOC-OK`** — P1 vòng 7 đóng thật (docrev mô phỏng tay ca A, ca B, dòng huỷ, hội tụ); 1 P2 + 4 P3 mới, **để nguyên** cho người duyệt (luật `doc-gate` D2: sau `DOC-OK` không gọi BA sửa thêm) |

DoD của hàng (`DOCREV DOC-OK` + `check-agent-artifact -Kind docreview` exit 0 + `kiem-link-tai-lieu` PASS) **ĐẠT**. **Không** tạm duyệt `REP-002` (mã đỏ cứng §2.1; `probe-cong-tai-lieu.ps1` không áp dụng) — hàng `T-n` (người) sẽ chờ người ký.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng `T-32`. Phát hiện **để nguyên** trong `docs/reviews/REP-002-docreview.md` (vòng 8):

| # | Mức | Chỗ | Việc |
|---|---|---|---|
| 1 | **P2** | §4.2/BR-017/§12 (dòng ~867) | Cổng `0011` chỉ là một lệnh đọc (`TongHopBaoCaoService.cs:466-467`); chốt kỳ giữ khoá `report:period-close`, job giữ `report:tong-hop`, rebuild giữ `report:rebuild` ⇒ ba thao tác không chặn nhau: job qua cổng cho ô 29/11, kế toán chốt tháng 11 + băm số, job commit sau ⇒ số kỳ chốt đổi, lệch `SnapshotHash`. **Suy từ code, chưa dựng hai giao dịch chồng nhau để đo.** Đề nghị: chốt kỳ giành thêm `report:tong-hop`, hoặc cổng `0011` dùng `FOR SHARE`/advisory lock + TC. Lỗi có từ thiết kế `D-567`; **đụng cả `WP-26` đã có code** (`ReportAdminAppService.cs:201-202`) ⇒ nên là việc của `arch` ở `W32-1` + người xem, không phải chỉ sửa chữ |
| 2 | P3 ×4 | docreview vòng 8 #2–#5 | fact `WP-08` có cả mốc giao và ngày xác nhận đều ở kỳ `DaChot` (lỗi `0011` mỗi lượt hay mất doanh thu im lặng?) + §11 dẫn `D-567` (4) chưa chuẩn · rebuild và job chạy song song trên cùng ô (rebuild dừng `MotPhan`) · §6.3 dòng 659 còn "`null` khi `CostMissing`" · §12 dòng 866 và §15.2 dòng 1093 ghi "cả ngày không commit" trái chiến lược mới |

**Chưa làm (có chủ đích, giữ từ N269):** `shp-002` (đã duyệt) **chưa** thêm cột `ShpShipments.ProviderDeliveredAtUtc` + port đọc theo `D-567` (5); v0.11 còn thêm yêu cầu mới cho port đọc `ShippingHub` (truy vấn thứ ba theo tập `OrderId`, §7.2) — `arch`/`SHP-002` phải chốt. Ghi ở `rep-002` §15.1 và §14.4.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm dữ liệu DB dev — chỉ `docrev` chạy `BEGIN…ROLLBACK` để đo `23505`).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-571` | `TẠM CHỐT (DEC)` · xem lại = release (M4) + lô ký `gd3-3` | Q18: kỳ `DaChot` trước `WP-32` không có lãi gộp + cờ `ReadModelBeforeGrossMargin`; giữ cổng `0011`; không đường sửa trong `WP-32` |

`D-571` nằm trong `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact.ps1 -Kind decision` exit 0. Cách lùi: chỉ sửa tài liệu (hiện) / bỏ thuộc tính khỏi DTO (sau code). Chờ người (không chặn): kế toán duyệt lô M4 cùng `D-566`…`D-570`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | P2 race chốt kỳ ↔ job/rebuild (§2 #1) + 4 P3 | `arch` (`W32-1`) / `ba` · trước code `WP-32`; người xem ở `T-n` |
| 2 | `shp-002` chưa sửa theo `D-567` (5) + truy vấn thứ ba cho port `ShippingHub` | `ba` + người ký · `T-n` |
| 3 | Tài liệu qua 6 phiên bản (v0.5 → v0.11, 79 TC) nhưng **chưa** `arch`/`qa` nào chạm code; số đo dựa trên đọc + hai phép đo PG của docrev (CHECK `CostMissing`, `23505`) | `arch`/`qa` · `WP-32` code |
| 4 | `HasSentinel(true)` cho `CostMissing` đúng EF Core 8+ nhưng **chưa đo trong repo** | `be` · `W32-2` (TC-78 bắt) |
| 5 | Hook báo "thiếu khối JSON" dương tính giả cho `ba` ×3 và `docrev` ×2 (báo cáo thực tế có khối JSON) — cùng họ nợ N260…N269 | `ops` |
| 6 | Nhánh theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

**Chờ người (gom một lần, không chặn phiên sau):** không có câu mới cần người; `D-566`…`D-571` chờ kế toán duyệt lô M4.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `T-32` → mở `T-33` (WP-33, cổng tài liệu `REP-003`, tồn kho + hiệu suất kênh; phụ thuộc `REP-002` v0.11 + `D-571`).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung`; `PH next` → `T-33`. `REP-003` là mã đỏ cứng (thiếu giá vốn ⇒ `NULL` + `CostMissing`, **cấm `0`**) ⇒ không tạm duyệt, chỉ `DOC-OK`.
- BA đối chiếu `REP-003` với `D-566`…`D-571` (cờ `CostMissing`, kỳ `DaChot`, `GrossMarginReportDto`) để khỏi lặp các P1/P2 của `REP-002`.

```text
Trạng thái phiên: XONG T-32 → mở T-33 (REP-003 cổng tài liệu).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · commit WP: `edeb9767` (v0.10, `D-571`), `5e81829a` (v0.11); commit đóng phiên `N270` chỉ chạm `docs/**`, `agents/state/**` (SHA: `git log -1`). Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3`, không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N270) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, tự chạy lại mọi script kiểm sau từng vai, handover |
| `decider` | 1 | `D-571` |
| `ba` | 2 | v0.10 · v0.11 |
| `docrev` | 2 | vòng 7 `DOC-CHANGES`, vòng 8 `DOC-OK` |

Số lần chặn dừng: 0. Ghi ngoài vùng lọt: 0 (`git status` chỉ có `docs/**`, `agents/state/**`). Cảnh báo "thiếu khối JSON" ×5 (ba ×3, docrev ×2) là dương tính giả (§5 #5). Hạn mức `/usage`: chưa đo.

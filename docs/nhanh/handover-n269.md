# Handover N269 — WP-32 / hàng `T-32` (chuỗi `gd3-3`, `doc-gate` `REP-002`) — DỞ DANG: DOCREV vòng 6 `DOC-CHANGES` 1 P1 · 2 P2

> Phiên `N269` · chuỗi `gd3-3` · WP-32 · hàng `T-32` (`loai=doc-gate`, mã `REP-002`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `dd3754b3` = commit đóng `N268`) · ngày 19/12/2026.
> Phiên bị cắt hai lần: lần đầu (BA v0.5 → v0.6 + `D-566`…`D-568`) rồi tiếp tục ở đây (Q16, Q17, hai vòng DOCREV). Dừng vì **chạm trần 2 vòng sửa–kiểm** (`chay-phien-code` §3), không phải vì lỗi môi trường.

## 1. Đã xong — việc + số đo

Hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration) — build/test bỏ qua có lý do.

| Lệnh (đo lại cuối phiên) | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md -WP14` | 0 | `KET QUA: DAT` — 16/16 heading · 18/18 BR có test · mục đối chiếu dòng 1088 · 15 từ "Open" (là chữ trong bảng, không phải câu còn mở) · 0 TODO |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/REP-002-docreview.md` | 0 | `verdict=DOC-CHANGES · P1=1 · P2=2` (DAT = đúng khuôn, **không** phải DOC-OK) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | 205 dòng · `KET QUA: DAT` |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

| Việc | Kết quả |
|---|---|
| BA v0.5 → v0.6 (phiên cắt trước) | đối chiếu as-built `WP-17`/`WP-26`; áp `D-566`/`D-567`/`D-568` (Q13/Q14/Q15), TC-46…TC-55 |
| `decider` `D-569` (Q16) | đơn giá kỳ của `RptGrossMarginSnapshot.CostUnitAmount`: một giá ⇒ chép; > 1 giá ⇒ `decimal.Round(CostAmount_kỳ / Σ Quantity, 4, AwayFromZero)` ở hàm thuần; có dòng `CostMissing` ⇒ `NULL` + cờ; chỉ hiển thị. BA v0.7 (TC-56…62) |
| DOCREV vòng 5 | `DOC-CHANGES` — **1 P1** (chụp giá vốn bỏ `CurrencyCode`) · 2 P2 (vị trí fact `DonHang` phụ thuộc lúc chạy; thiếu cột `CostAmount`/`CostMissing` ở snapshot) · 10 P3 |
| BA v0.8 | guard loại tiền (≠ VND ⇒ `NULL` + `CostMissing` + log), vị trí fact tất định (đã có fact ở ngày `DaChot` ⇒ giữ), cột + 2 `CHECK` + `NULLS NOT DISTINCT` cho snapshot, 10 P3; TC-63…67; mở **Q17** (`GrossProfitAmount` lưu ở đâu) |
| `decider` `D-570` (Q17) | **không lưu** `GrossProfitAmount`; hàm thuần lúc đọc; thêm 3 cột phí nullable vào `RptAggDailySales` (`ChannelFeeAmount`, `ShippingFeeActualAmount`, `SettlementPendingCount`); cấp SKU ⇒ `GrossProfitAmount = NULL` + cờ `OrderLevelFeesNotAllocated` + `LineGrossMarginAmount` |
| BA v0.9 | áp `D-570`; TC-68…77 (tổng 77 TC: ✅ 8 · 🔶 4 · ⬜ 65) |
| DOCREV vòng 6 | **`DOC-CHANGES` — 1 P1 · 2 P2 · 6 P3**; cả 13 phát hiện vòng 5 **đã đóng thật** (docrev đọc từng chỗ sửa) |

**DoD của hàng (`DOCREV DOC-OK`) CHƯA ĐẠT** ⇒ hàng ở `dodang`, **không** `done`. Không tạm duyệt `REP-002` (mã đỏ cứng §2.1; `probe-cong-tai-lieu.ps1` không áp dụng).

## 2. Chưa xong / cắt giữa

Tài liệu `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (v0.9) đã commit ở điểm check-feature-doc xanh nhưng **chưa DOC-OK**. Việc còn lại (đọc `docs/reviews/REP-002-docreview.md` vòng 6 để lấy nguyên văn):

| # | Mức | Chỗ | Việc |
|---|---|---|---|
| 1 | **P1** | §5.2.2 + §11 | Migration thêm `CostMissing bool` + `CHECK CostMissing = (CostUnitAmount IS NULL)` lên `RptFactSalesLines` **đã có dữ liệu** (DB dev 821 dòng): EF sinh `defaultValue: false` ⇒ mọi dòng cũ vi phạm CHECK (docrev đã đo trên PG 17.12 `BEGIN…ROLLBACK`). Ghi `NOT NULL DEFAULT true` (dòng cũ = thiếu giá vốn) + TC áp migration lên bảng có dòng. Không cần `D-xx` mới (hệ quả của `D-177`/`D-566`) |
| 2 | **P2** | §4.2, §7.2, BR-017, TC-42 ⑦ | Job xoá–chèn **cả ô** `(D, DonHang)` nhưng port chỉ lọc theo `ConfirmedAtUtc` trong cửa sổ ⇒ vận đơn S1 (mốc giao + xác nhận cùng 30/11) mất khỏi ô khi lượt 01/12 chỉ nhặt S2. Lỗi có từ `D-567` (3). Sửa: nạp mọi dòng có `BusinessDate = D` (hoặc chỉ thay đúng `SourceLineId` vừa nhặt) + TC-42 ⑩ hai vận đơn |
| 3 | **P2** | §5.2.1, §11, §12, §10 | Dòng read-model **trước `WP-32`** thuộc kỳ `DaChot` (ô phí `NULL`, fact `CostMissing`) không tổng hợp lại được (`Reports:0011`); UI lại bảo "cần tổng hợp lại". Cần **một quyết định** (nhãn riêng "kỳ chốt trước WP-32 — không có lãi gộp" hay quy trình mở lại kỳ + cảnh báo đổi doanh thu) ⇒ **gọi `decider` trước**, rồi BA thêm dòng §12 + TC |
| 4 | P3 ×6 | xem docreview | `CostPrice.cs:86-87` → `:103-112`; §6.1 "không làm tròn" ↔ `CostAmount` làm tròn từng dòng lúc đọc + TC-50 "đã ghi"; điều kiện `CauNoi` thiếu `FeesNotAggregated = false`; `ChannelFeeSettledAmount` có ở TC-40/BR-002 nhưng DTO §6.1 không; TC-41 không dựng được ở v1; TC-22 "ô gộp `CostMissing`" mà `RptAggDailySales` không có cột đó |

Thứ tự phiên sau: `decider` (#3) → `ba` sửa #1–#4 một lượt (v0.10) → `docrev` vòng 7 (kiểm nhanh các chỗ sửa). Đây là **vòng mới** của hàng ở phiên mới (trần 2 vòng tính theo phiên).

**Chưa làm (có chủ đích):** `shp-002` (tài liệu đã duyệt) **chưa** thêm cột `ShpShipments.ProviderDeliveredAtUtc` + port đọc + bất biến mốc ≤ `ConfirmedAtUtc` mà `D-567` (5) yêu cầu — sửa tài liệu đã duyệt ⇒ người ký lại; ghi ở `rep-002` §15.1 và §14.4. Làm ở hàng `T-n` hoặc một lượt `ba` riêng ngoài `REP-002`.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm dữ liệu DB dev — chỉ `docrev` chạy `BEGIN…ROLLBACK` để đo P1 #1).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-566` | `TẠM CHỐT (DEC)` · xem lại = migration `WP-32` + release | Q13: `CostUnitAmount` `numeric(18,4)` chép nguyên; làm tròn một lần ở tiền giá vốn dòng qua `IRoundingPolicy` |
| `D-567` | `TẠM CHỐT (DEC)` · xem lại = lô ký `gd3-3` + release | Q14: ngày giao = mốc `Delivered` đã kẹp; cột mới `ShpShipments.ProviderDeliveredAtUtc` (chạm `shp-002` đã duyệt ⇒ người ký lại) |
| `D-568` | `TẠM CHỐT (DEC)` · xem lại = lô ký `gd3-3` + release | Q15: quyền hẹp `eCommerce.Reports.GrossMargin` (con của `Reports.Default`) |
| `D-569` | `TẠM CHỐT (DEC)` · xem lại = release | Q16: đơn giá kỳ = `CostAmount_kỳ / Σ Quantity` làm tròn 4 chữ số, chỉ hiển thị |
| `D-570` | `TẠM CHỐT (DEC)` · xem lại = release + lô ký | Q17: `GrossProfitAmount` không lưu; 3 cột phí vào `RptAggDailySales`; cấp SKU không có lãi gộp sau phí |

Cả năm nằm trong `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact.ps1 -Kind decision` exit 0. Chờ người (không chặn): cả năm cần kế toán duyệt lô (M4) trước release.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Ba phát hiện chặn DOC-OK của §2 (P1 #1, P2 #2, P2 #3) + 6 P3 | `decider` + `ba` + `docrev` · phiên kế (`T-32`) |
| 2 | `shp-002` chưa sửa theo `D-567` (5) | `ba` + người ký · `T-n` |
| 3 | Tài liệu tăng nhanh qua 4 phiên bản (v0.5 → v0.9, 77 TC, +3 cột phí, +guard tiền tệ) nhưng **chưa** `arch`/`qa` nào chạm code; mọi số đo dựa trên đọc + 1 phép đo DB của docrev | `arch`/`qa` · WP-32 code |
| 4 | Hook báo "thiếu khối JSON" dương tính giả cho `ba` ×2 (báo cáo thực tế có khối JSON) — cùng họ nợ N260…N268 | `ops` |
| 5 | Nhánh theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

**Chờ người (gom một lần, không chặn phiên sau):** không có câu mới cần người; `D-566`…`D-570` chờ kế toán duyệt lô M4 (cùng `D-561` A, ở `T-n`).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `T-32` → mở lại `T-32` (WP-32, cổng tài liệu `REP-002`, DOCREV vòng 7).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung`; hàng `T-32` đang `dodang` (không `PH start` lại nếu `PH show -Id T-32` còn phiên mở — dùng `PHIEN=N270`).
- `decider` cho P2 #3 (§2) → `ba` sửa #1–#4 → `docrev` vòng 7 kiểm nhanh → nếu `DOC-OK` ⇒ `PH done`; nếu vẫn `DOC-CHANGES` P1/P2 ⇒ chuyển người.

```text
Trạng thái phiên: DỞ DANG T-32 → mở lại T-32 (REP-002 cổng tài liệu, vòng 7).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · gốc `dd3754b3` (đóng `N268`) · commit đóng phiên `N269` chỉ chạm `docs/**`, `agents/state/**` (SHA: `git log -1`). Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3`, không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N269, phần tiếp tục) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, kiểm máy sau từng vai, handover |
| `ba` | 3 | v0.7 (D-569) · v0.8 (P1/P2 vòng 5) · v0.9 (D-570) |
| `docrev` | 2 | vòng 5 và vòng 6, đều `DOC-CHANGES` ⇒ chạm trần 2 vòng |
| `decider` | 2 | `D-569`, `D-570` (cộng `D-566`…`D-568` ở phần phiên cắt trước) |

Số lần chặn dừng: 0. Cảnh báo hook "thiếu khối JSON" cho `ba` ×2 là dương tính giả (§5 #4). Hạn mức `/usage`: chưa đo.

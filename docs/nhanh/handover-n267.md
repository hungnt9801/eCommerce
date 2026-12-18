# Handover N267 — WP-28 / hàng `T-28` (chuỗi `gd3-3`, `doc-gate` `SHP-003`) — XONG: DOCREV `DOC-OK` 0 P1 · 0 P2

> Phiên `N267` · chuỗi `gd3-3` · WP-28 · hàng `T-28` (`loai=doc-gate`, mã `SHP-003`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `312bc11c` = commit đóng `N266`) · ngày 18/12/2026.

## 1. Đã xong — việc + số đo

Phiên N267 · WP-28 · nhánh `feat/gd3-wp28-tai-lieu-do-cung` · hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration).

| Lệnh (baseline, đầu phiên — WP thuần tài liệu, build/test bỏ qua có lý do) | Exit | Số đo |
|---|---|---|
| `docker compose ps` | 0 | postgres 5433 + redis 6380 healthy |
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

| Việc | Kết quả / số đo |
|---|---|
| BA sửa P2 #1 (`D-125` hợp đồng đọc sổ COD) + P3 #10/#11/#13 → v0.10 | §6.1 `ICodLedgerReader.GetConfirmedDeliveredPageAsync` (keyset `(ConfirmedAtUtc, ShipmentId)`, trang ≤ 1000); §5.2 index partial `IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered`; BR-023; `TC-65/66`; sơ đồ §4.1 thêm nhánh timeout; cửa 2 + job quét bù đi qua guard `ChuyenSangCollected` (một `CodCollectedEto`); `0309` hai nghĩa, thông điệp trung tính |
| `decider` `D-563` + `D-564` | Q16 method đọc thứ hai `GetByTrackingCodesAsync` (không lọc trạng thái/số tiền; 0 index mới); ghi nhận 8 lựa chọn BA tự chốt ở N266 |
| BA áp `D-563`/`D-564` → v0.11 | §0, §5.2, §6.1, §6.2 (`0305`/`0310`), BR-023, `TC-66` mở rộng, `TC-67` (đọc theo mã), `TC-68` (host `0305` → 409), `TC-63 (c)` thêm ca `Ledger` lệch ⇒ `0310`; §15.1 Q16 đóng |
| BA sửa nhỏ | §11 mục 12 "3 DTO" → interface + 4 lớp (khớp §6.1) |
| DOCREV vòng kiểm nhanh trên v0.11 | **`DOC-OK` — 0 P1 · 0 P2 · 12 P3**. SQL §5.2 mới (CREATE INDEX + đọc theo kỳ + `= ANY` theo mã + 5 EXPLAIN + 1 ca CHECK) chạy thật trong `BEGIN…ROLLBACK` (PG 17.12), `ShpCodRecords` dựng tạm trong giao dịch, không sót gì |
| Lệnh ORCH tự chạy sau cùng | `check-feature-doc.ps1 -WP14` exit 0 (16/16 · 23/23 BR có test · TC-01…TC-68 · 9 câu Open · 0 TODO) · `check-agent-artifact.ps1 -Kind docreview` exit 0 (DOC-OK, P1=0, P2=0) · `-Kind decision` exit 0 · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối / 0 lỗi |

**DoD của hàng (`DOCREV DOC-OK, 0 P1, 0 P2`) ĐẠT.** KHÔNG tạm duyệt `SHP-003` (mã đỏ cứng §2.1 — đúng yêu cầu của hàng); bước ký là `T-n`.

## 2. Chưa xong / cắt giữa

- Không có việc dở của hàng `T-28`.
- **P3 còn mở của docreview (12, không chặn):** #9 `Sort` còn trong kế hoạch truy vấn khi `TenantId IS NULL` (§5.2 hứa "không sort"); #10 con trỏ keyset nên viết dạng so hàng `(ConfirmedAtUtc, Id) > (…)` để vào `Index Cond`; #11 `TC-65` ca (6) "Delivered + `ConfirmedAtUtc = NULL`" không dựng được (CHECK `CK_ShpShipments_BR004`) — đổi sang `OutForDelivery` có `PendingConfirmStatus = 7`; #12 §11 mục 12 thiếu `TC-67`; cộng 8 P3 cũ (số dòng trích dẫn trôi, không có ETO cho `Pending → Cancelled`…). Gom vào lượt BA ở WP code đầu tiên của `SHP-003` hoặc lúc `T-n`.
- Chưa làm (không thuộc hàng): nháp dòng biên bản `docs/agents/nhap-bien-ban-gd3-*.md` (hàng này không trình duyệt; `T-5`/`T-n` lo).

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm dữ liệu DB dev; DOCREV chạy SQL trong giao dịch `ROLLBACK`).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-563` | `TẠM CHỐT (DEC)` · hạn xem lại = release (mốc sớm: lúc ký `T-n` / WP code đầu của `SHP-003` hoặc `REC-003`) | Q16 — `ICodLedgerReader` có method thứ hai `GetByTrackingCodesAsync` (hãng + ≤ 1000 mã, không lọc trạng thái/số tiền; `ConfirmedAtUtc` nullable). Cách lùi trong dòng `D-563`. |
| `D-564` | `TẠM CHỐT (DEC)` · cùng hạn | Ghi nhận 8 lựa chọn BA tự chốt ở N266 (`0305`→409; Setting `ShippingHub.Cod.*`; backfill; "chưa cấu hình" → `0101`; đánh giá lại qua `ShipmentDeliveredEto` + job quét bù; đổi COD `Confirmed` ⇒ `ReconLineId = NULL`; so cả `Declared` lẫn `Ledger` ⇒ `0310`; timeout/5xx ⇒ `Unknown` rồi NÉM `0309`). |

Cả hai nằm trong `docs/agents/hang-doi-xem-lai.md`. Nợ nhận chủ mới: **BA `REC-003`** trỏ bước 8 (i) / F13 (b) tới tên method `D-563` và mô tả cách phân loại dòng `Cancelled`/COD 0 (không chặn `SHP-003`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `rec-003` chưa trỏ tên method của `D-563` | `ba` `REC-003` · hàng `T-29` |
| 2 | 12 P3 của docreview (mục §2) | `ba` · WP code đầu của `SHP-003` |
| 3 | `§15.1a` K1–K13 chờ người + kế toán; giá trị đề xuất **chưa duyệt kế toán**; K4 đề xuất (b) khác mặc định thân (a), K11 là quy trình mới ngoài thân | người + kế toán · `T-n` |
| 4 | Hook báo "thiếu khối JSON" dương tính giả cho `ba`/`docrev`/`decider` (`artifacts/agents/canh-bao.jsonl`; báo cáo thực tế có khối JSON) — cùng họ nợ N260/N266 | `ops` |
| 5 | Vai `ba` bị `guard-shell.mjs` chặn `docker exec psql` (cấp `read`) ⇒ SQL mới phải do `docrev` chạy (đã làm) | không chặn |
| 6 | Nhánh `feat/gd3-wp28-tai-lieu-do-cung` theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

**Chờ người (gom một lần, không chặn phiên sau):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | K1–K13 của `SHP-003` §15.1a (trần COD · ngưỡng duyệt 2.000.000 · đổi COD về 0 · quota 3/ngày · `RequireDistinctApprover` · TTL/số lần OTP · `StaleRequestMinutes` · nhịp job · SLA xử lý tay · `Reason` ≥ 10 ký tự · `CodCollected` có làm căn cứ doanh thu không) | giá trị đề xuất từng dòng (K1 a · K2 a · K3 a · **K4 b** · K5 a · **K6 c** · K7 a · K8 a · K9 a · K10 a · **K11 b** · K12 a · K13 a) | BA đã đặt giá trị đề xuất làm mặc định thân tài liệu (nhãn "chưa duyệt kế toán"); code giữ tắt theo `D-114` P1/P12 | dán ở hàng `T-n` (người + kế toán ký một lần cho 6 mã đỏ, `D-561`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `T-28` → mở `T-30` (WP-30, cổng tài liệu `SAL-006`).**

- Đứng trên nhánh WP của hàng `T-30` (`PH show -Id T-30` ghi nhánh; nếu chưa có ⇒ cắt từ `origin/tich-hop/gd3-3`).
- `T-30`: BA sửa 2 P2 (+ P3 rẻ) của `SAL-006`, soạn câu **Q17** dạng chọn-một có khuyến nghị; nêu `D-136`/`D-138` cần M4; DOCREV `DOC-OK` 0 P2; không tạm duyệt (đỏ cứng).

```text
Trạng thái phiên: XONG T-28 → mở T-30 (SAL-006 cổng tài liệu).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · gốc `558d44d8` (= `origin/tich-hop/gd3-3`), tiếp `312bc11c` (đóng N266) · commit đóng phiên `N267` chỉ chạm `docs/**`, `agents/state/**` (SHA: `git log -1`). Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3` (hàng `T-5`), không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N267) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, baseline, kiểm máy sau từng vai, handover |
| `ba` | 3 | sửa P2 `D-125` + P3 · áp `D-563`/`D-564` · sửa nhỏ §11 (trong trần 2 lần làm lại) |
| `docrev` | 1 | vòng kiểm nhanh `DOC-OK` 0 P2 |
| `decider` | 1 | Q16 → `D-563`; ghi nhận 8 lựa chọn → `D-564` |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (cảnh báo "thiếu khối JSON" của `ba`/`decider` là dương tính giả, §5 #4). Hạn mức `/usage`: chưa đo.

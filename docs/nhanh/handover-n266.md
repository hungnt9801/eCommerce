# Handover N266 — WP-28 / hàng `T-28` (chuỗi `gd3-3`, `doc-gate` `SHP-003`) — DỞ DANG: DOCREV `DOC-OK` nhưng còn 1 P2 (DoD đòi 0 P2)

> Phiên `N266` · chuỗi `gd3-3` · WP-28 · hàng `T-28` (`loai=doc-gate`, mã `SHP-003`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (cắt từ `origin/tich-hop/gd3-3` = `558d44d8`) · ngày 18/12/2026.

## 1. Đã xong — việc + số đo

Phiên N266 · WP-28 · nhánh `feat/gd3-wp28-tai-lieu-do-cung` · gốc `558d44d8` · hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration).

| Lệnh (baseline, đầu phiên — WP thuần tài liệu, build/test bỏ qua có lý do) | Exit | Số đo |
|---|---|---|
| `docker compose ps` | 0 | postgres 5433 + redis 6380 healthy |
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

| Việc | Kết quả / số đo |
|---|---|
| BA sửa 2 P2 gần nhất của DOCREV 20/11 (#1 ba mã cho "nhập OTP sau khi sai đủ lần"; #2 yêu cầu `Unknown` không có lối ra) | xong, v0.6 → v0.7; lối ra `Unknown` = `CloseUnknownAdjustmentAsync` (`D-562`) |
| Bảng câu hỏi kế toán | `§15.1a` của `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md`: **K1–K13** (trần COD, ngưỡng duyệt, đổi COD về 0, quota/ngày, "người duyệt ≠ người yêu cầu", TTL/số lần OTP, SLA xử lý tay…) — mỗi dòng có giá trị đề xuất · lý do · hệ quả nếu chọn khác · chi phí lùi · mục bị ảnh hưởng |
| DOCREV vòng 1 trên v0.7 | `DOC-CHANGES` — **1 P1 + 8 P2 + 11 P3** (hãng từ chối dứt khoát kẹt `Requested`; tài liệu nói "ShippingHub chưa tồn tại"; `ToVndMinorUnits` ném khi âm; dùng nhầm `0207`; Setting đặt trong Options; `0305`/403; `0309` HTTP; backfill) |
| BA sửa → v0.8 | đóng P1 #1 + P2 #2–#9 (thêm cạnh `Requested/OtpSent → Failed`, TC-61/62…) |
| DOCREV vòng 2 trên v0.8 | `DOC-OK` — 0 P1 · **2 P2** · 9 P3 (hợp đồng HTTP timeout/5xx hai mặt; thiếu `D-123`) |
| BA sửa → v0.9 | đóng 2 P2 (timeout/5xx = ghi `Unknown` rồi NÉM `0309`/409; áp `D-123`: `CodLineMatchedEto`, cột `ReconLineId`/`ReconMatchedAtUtc`, 2 CHECK, TC-63/64) |
| DOCREV kiểm nhanh trên v0.9 | `DOC-OK` — **0 P1 · 1 P2 · 12 P3**; SQL §5.2 + backfill §11 đã chạy thật trong `BEGIN…ROLLBACK` (PG 17.12), backfill lặp 2 lần `INSERT 0 3` rồi `INSERT 0 0` |
| Lệnh ORCH tự chạy sau cùng | `check-feature-doc.ps1 -WP14` exit 0 (16/16 heading · 22/22 BR có test · mục đối chiếu Nhanh · 9 câu Open · 0 TODO) · `check-agent-artifact.ps1 -Kind docreview` exit 0 (DOC-OK, P1=0, P2=1) · `check-agent-artifact.ps1 -Kind decision` exit 0 |

**DoD của hàng (`DOCREV DOC-OK, 0 P1, 0 P2`) CHƯA đạt** ⇒ hàng ở trạng thái `dodang`, không đánh dấu xong. Không tạm duyệt (mã đỏ cứng §2.1) — đúng yêu cầu của hàng.

## 2. Chưa xong / cắt giữa

- **P2 còn mở (docreview #1):** `D-125` (`decisions.md:139`) và `rec-003` (dòng 90, 1085, F13 (b)) giao cho `SHP-003` một **hợp đồng đọc sổ COD theo hãng + khoảng `ConfirmedAtUtc`, theo trang, kèm index**. Tài liệu chưa có hợp đồng này và mục "Đối chiếu mô hình Nhanh" chưa có dòng `D-125`. Việc cần làm: BA thêm §6.1 (method đọc + DTO), §5.2 (index), TC, dòng `D-125`; cập nhật bộ đếm TC (64 → mới) ⇒ DOCREV vòng kiểm nhanh.
- **P3 nên gom cùng lượt đó** (rẻ): docreview #10 (sơ đồ §4.1 ghi `AmountMismatch` thay vì `CodAdjustNotApplied`, thiếu nhánh timeout), #11 (cửa 2 + job quét bù không nói đi qua hàm miền nào và có phát `CodCollectedEto` không), #13 (thông điệp `0309` dùng chung cho ca 0 dòng); số dòng trích dẫn trôi (#3/#4/#6–#9 của bảng).
- Đã dùng hết "2 lần làm lại" của BA trong phiên này (v0.8, v0.9) ⇒ dừng đúng luật `doc-gate` §2; phiên sau có hạn mức mới.
- Chưa làm (không thuộc hàng): nháp dòng biên bản `docs/agents/nhap-bien-ban-gd3-*.md` (hàng này không trình duyệt); `docs/agents/doc-gate-<ngày>.md` (hàng không bị chặn, chỉ dở).
- Cây làm việc có thay đổi **chưa commit**: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md`, `docs/reviews/SHP-003-docreview.md`, `docs/nhanh/decisions.md`, `docs/agents/hang-doi-xem-lai.md`, `docs/agents/bang-phien-gd3-3.md`, `agents/state/phien-gd3-3.json`, `docs/nhanh/handover-n266.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` — xem §7.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm dữ liệu DB dev; chỉ DOCREV chạy SQL trong giao dịch `ROLLBACK`).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-562` | `TẠM CHỐT (DEC)` · hạn xem lại = release (mốc sớm: lúc ký `T-n` / WP code đầu tiên của `SHP-003`) | Q15 — lối ra `Unknown`: giữ hành vi (a) `CloseUnknownAdjustmentAsync` (chạy một lần đối soát, vẫn #17 thì `Unknown → Failed`, không sửa `CodAmount`, không đóng `Discrepancy`); **quyền = permission riêng mới `eCommerce.Shipping.Cod.CloseUnknown`** (không dùng lại `.Discrepancies.Resolve`/`Cod.Approve`); vai mặc định kế toán · admin tenant. Cách lùi trong dòng `D-562`. |

**BA tự chốt, KHÔNG có `D-xx` riêng** (đảo ngược được; DOCREV xác nhận không trái tiền lệ — nên gom một lượt `decider` ghi nhận ở phiên sau): (1) HTTP của `0305` 403 → 409; (2) Setting nhịp riêng `ShippingHub.Cod.ReconcilePeriodSeconds`/`StaleRequestMinutes`; (3) phạm vi backfill `ShpCodRecords`; (4) "tenant chưa cấu hình" gộp vào `0101`; (5) đánh giá lại khi vận đơn xác nhận qua `ShipmentDeliveredEto` + job quét bù; (6) đổi COD `Confirmed` ⇒ `ReconLineId = NULL`; (7) so cả `Declared` lẫn `Ledger` với `QuyDong(Amount)`; (8) timeout/5xx ⇒ ghi `Unknown` rồi NÉM `0309` (409).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | P2 `D-125` hợp đồng đọc sổ COD (mục §2) | `ba` → `docrev` · phiên kế của `T-28` |
| 2 | 8 lựa chọn BA tự chốt chưa có `D-xx` (mục §4) | `decider` · trước `T-n` |
| 3 | `§15.1a` K1–K13 chờ người + kế toán; giá trị đề xuất **chưa duyệt kế toán**; K4 đề xuất (b) khác mặc định thân (a), K11 là quy trình mới ngoài thân | người + kế toán · `T-n` |
| 4 | Hook báo "thiếu khối JSON" dương tính giả cho `ba`/`docrev` (3 cảnh báo ở `artifacts/agents/canh-bao.jsonl`; báo cáo thực tế có khối JSON) — cùng họ nợ N260 | `ops` |
| 5 | Máy dev không có `psql` trên PATH; DOCREV chạy SQL qua `docker exec ecommerce-postgres psql` (hook chặn `docker ps` nhưng cho `docker exec`) | không chặn |
| 6 | Nhánh `feat/gd3-wp28-tai-lieu-do-cung` theo dõi `origin/tich-hop/gd3-3` (do `git switch -c … origin/…`); push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` (không `git push` trần) | ORCH · mỗi phiên |

**Chờ người (gom một lần, không chặn phiên sau):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | K1–K13 của `SHP-003` §15.1a (trần COD · ngưỡng duyệt `Cod.ApprovalThresholdAmount` 2.000.000 · đổi COD về 0 · quota 3/ngày · `RequireDistinctApprover` · TTL/số lần OTP 300 s/5 lần · `StaleRequestMinutes` 15 · nhịp job 900 s · SLA xử lý tay · `Reason` ≥ 10 ký tự · `CodCollected` có làm căn cứ ghi doanh thu không) | giá trị đề xuất từng dòng (K1 a · K2 a · K3 a · **K4 b** · K5 a · **K6 c** · K7 a · K8 a · K9 a · K10 a · **K11 b** · K12 a · K13 a) | BA đã đặt giá trị đề xuất làm mặc định thân tài liệu (nhãn "chưa duyệt kế toán"); code mặc định giữ tắt theo `D-114` P1/P12 | dán ở hàng `T-n` (người + kế toán ký một lần cho 6 mã đỏ, `D-561`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `T-28` → mở lại `T-28` (WP-28, cổng tài liệu `SHP-003`).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung` (đã commit/push ở N266 nếu đủ quyền; kiểm `git log -1`). `PH start -Id T-28` sẽ nhận phiên mới.
- BA: chỉ sửa P2 `D-125` (+ P3 #10/#11/#13 nếu cùng chỗ) ⇒ `check-feature-doc.ps1 -WP14` ⇒ DOCREV **vòng kiểm nhanh** (chỉ mục đổi) ⇒ cần `DOC-OK` **0 P1, 0 P2** ⇒ `PH done`. Không tạm duyệt `SHP-003`.
- Cùng phiên có thể gọi `decider` một lần ghi nhận 8 lựa chọn BA tự chốt (§4).

```text
Trạng thái phiên: DỞ DANG T-28 → mở lại T-28 (SHP-003: còn 1 P2 D-125 hợp đồng đọc sổ COD).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · gốc `558d44d8` (= `origin/tich-hop/gd3-3`) · commit đóng phiên `N266` chỉ chạm `docs/**`, `agents/state/**` (SHA ghi ở câu trả lời cuối và `git log -1`). Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3` (hàng `T-5` mới làm việc đó), không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N266) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, baseline, kiểm máy sau từng vai, handover |
| `ba` | 4 | doi-chieu + bảng kế toán · áp `D-562` · sửa theo docreview vòng 1 · sửa 2 P2 vòng 2 (hết "2 lần làm lại") |
| `docrev` | 3 | vòng 1 `DOC-CHANGES` · vòng 2 `DOC-OK` · vòng kiểm nhanh `DOC-OK` (1 P2) |
| `decider` | 1 | Q15 → `D-562` (TẠM CHỐT) |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (3 cảnh báo "thiếu khối JSON" là dương tính giả, §5 #4). Hạn mức `/usage`: chưa đo.

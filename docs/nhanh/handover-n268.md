# Handover N268 — WP-30 / hàng `T-30` (chuỗi `gd3-3`, `doc-gate` `SAL-006`) — XONG: DOCREV `DOC-OK` 0 P1 · 0 P2

> Phiên `N268` · chuỗi `gd3-3` · WP-30 · hàng `T-30` (`loai=doc-gate`, mã `SAL-006`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `b699de04` = commit đóng `N267`) · ngày 18/12/2026.

## 1. Đã xong — việc + số đo

Phiên N268 · WP-30 · nhánh `feat/gd3-wp28-tai-lieu-do-cung` · hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration).

| Lệnh (baseline, đầu phiên — WP thuần tài liệu, build/test bỏ qua có lý do) | Exit | Số đo |
|---|---|---|
| `docker compose ps` | 0 | postgres 5433 + redis 6380 healthy |
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `check-feature-doc.ps1 -WP14` trên `sal-006` (v1.7) | 0 | 16/16 · 23/23 BR có test · 14 câu Open |

| Việc | Kết quả / số đo |
|---|---|
| BA sửa P2 #1 (đơn vị đếm bút toán, `D-139` (3)) → v1.8 | Post-Condition, BR-012, §8.1 #8, TC-20 cùng ghi `(chứng từ của đợt, dòng chứng từ = SKU, MovementType)`; TC-20 thêm ca "hai dòng cùng SKU ⇒ 1 bút toán" (khớp TC-45 (ii)) |
| BA sửa P2 #2 (HTTP của `Sales:0010`/`0011`, `D-140` (1)) | Đo lại code: Host chỉ map `Sales:0004`/`0005` (`eCommerceHttpApiHostModule.cs:571`, `:573`), 0 `options.Map` cho `Sales:0010`/`0011` và `Order:*` ⇒ ABP trả `403`. Mọi hàng ở §6.2/§12 ghi `403 (mặc định ABP, chưa map)`; ô `Order:*` ở §12 sửa 409 → 403. **Chưa gọi API thật** (nhãn 🔶) |
| BA sửa P3 #3–#6 | phạm vi đẳng thức BR-012; `LedgerEntryId` gồm chứng từ kiểu cũ `TH-{ReturnNumber}`; hàng `0004`/`0014` gạch nhãn → `Sales:0010`; hàng đối chiếu `D-134` |
| Q17 viết lại (§15.1) | chọn-một (a)/(b)/(c), **khuyến nghị (a)** đứng đầu: miễn trục `Reconciliation` khỏi guard `Order.cs:612` + sửa nhãn `OrderStateMachine.cs:349`, `SAL-003` hàng 30 không đổi, chi phí lùi thấp; (b) giữ nguyên; (c) = (a) + cho trả lần hai (đổi hàng 30). `SAL-003` **không** sửa. Trả lời: dán chữ cái ở hàng `T-n` |
| Q19 mới (§15.1) | `S14b` có thêm `options.Map` cho `Sales:0010`/`0011` không (khuyến nghị (a): `0011`→400, `0010`→409 + TC bản đồ Host); `needs=DEC`, **không chặn** — để `Open` |
| §15.1a mới | K1 = `D-136`, K2 = `D-138` (nội dung đúng từng `D-xx`, giá trị đề xuất, ví dụ số, hệ quả nếu chọn khác, chi phí lùi), nhãn "chưa duyệt kế toán" (M4) |
| `decider` `D-565` | đính chính `D-136` (1): "`Σ RefundAmount == RefundedAmount`" → `OrdReturns.RefundedAmount ≤ Σ RefundAmount` (trần cấp phiếu, TC-43; hoàn một phần hợp lệ, TC-16). Đóng P3 #7 vòng 3 / P3 #1 vòng 4 |
| DOCREV vòng 4 (kiểm nhanh v1.8) | **`DOC-OK` — 0 P1 · 0 P2 · 5 P3**; hai P2 vòng 3 đã đóng thật |
| Lệnh ORCH tự chạy sau cùng | `check-feature-doc.ps1 -WP14` exit 0 (16/16 · 23/23 BR · 15 Open · 0 TODO) · `check-agent-artifact.ps1 -Kind docreview` exit 0 (DOC-OK, P1=0, P2=0) · `-Kind decision` exit 0 (200 dòng, theo báo cáo `decider`) · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` 215 khối / 0 lỗi |

**DoD của hàng (`DOCREV DOC-OK`, 0 P2; nêu `D-136`/`D-138` cần M4) ĐẠT.** KHÔNG tạm duyệt `SAL-006` (mã đỏ cứng §2.1 — đúng yêu cầu của hàng); không chạy `probe-cong-tai-lieu.ps1` vì mã đỏ; bước ký là `T-n`.

## 2. Chưa xong / cắt giữa

- Không có việc dở của hàng `T-30`.
- **5 P3 của docreview vòng 4 (không chặn):** #1 `D-565` đã ghi nhưng K1 (dòng ~1043: "dòng `D-xx` đính chính là việc của ORCH") và hàng `D-136` của mục đối chiếu (~2723) chưa trỏ tới `D-565`; #2 Q19 đứng trước Q18 trong bảng §15.1; #3 hệ quả (1) của Q17 nói về handler `CodLine*Eto` mà code chưa có (0 chỗ trong `modules/**`) — cần ghi "kế hoạch `D-123`"; #4 Q19 chỉ hỏi `Sales:*`, nếu chọn (a) thì `Order:*` (§12) vẫn `403` mà không ai nói; #5 heading mục đối chiếu còn ghi ngày 21/11/2026. Gom vào một lượt BA ở WP code đầu của `SAL-006` hoặc lúc `T-n`. (Không gọi BA sửa sau `DOC-OK` — `doc-gate` D2.)
- Chưa làm (không thuộc hàng): nháp dòng biên bản `docs/agents/nhap-bien-ban-gd3-*.md` (hàng này không trình duyệt; `T-5`/`T-n` lo).

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm dữ liệu DB dev).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-565` | `TẠM CHỐT (DEC)` · hạn xem lại = release | Đính chính `D-136` (1): `OrdReturns.RefundedAmount ≤ Σ RefundAmount` thay cho đẳng thức. Cách lùi trong dòng `D-565`. Nằm trong `docs/agents/hang-doi-xem-lai.md`. |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | 5 P3 của docreview vòng 4 (mục §2) | `ba` · WP code đầu của `SAL-006` hoặc `T-n` |
| 2 | Mã HTTP `403` của `Sales:0010`/`0011` mới **đo bằng đọc code**, chưa bằng API thật; `S14-E8`/`S14-E19` chỉ kiểm trang MVC 200 | `qa` · `S14b` (probe API) |
| 3 | `CHECK` nội tuyến `OrdRefunds` (từ vòng 2) vẫn chưa chạy trên DB thật (docrev không có `psql` trong vòng 4) | `docrev`/`qa` · lần DOCREV có DB |
| 4 | Q17 đổi ngữ nghĩa `SAL-003` đã duyệt (D10 hàng 30) hoặc một phần cạnh/guard; `REC-003` có thể vào DLQ nếu chọn (b) | người ở `T-n` |
| 5 | `D-136`/`D-138` (K1/K2) chờ kế toán duyệt (M4); giá trị đề xuất **chưa duyệt kế toán** | người + kế toán · `T-n` |
| 6 | Hook báo "thiếu khối JSON" dương tính giả cho `ba`/`docrev`/`decider` (báo cáo thực tế có khối JSON) — cùng họ nợ N260/N266/N267 | `ops` |
| 7 | Nhánh `feat/gd3-wp28-tai-lieu-do-cung` theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

**Chờ người (gom một lần, không chặn phiên sau):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Q17** — sau phiếu `Rejected`/`Returned`, trục 4 của đơn hấp thụ: (a) miễn trục `Reconciliation` khỏi guard `Order.cs:612` + sửa nhãn "Đang hoàn"; (b) giữ nguyên; (c) = (a) + cho trả lần hai | **(a)** — xoá DLQ `CodLine*Eto` của `REC-003` và nhãn vĩnh viễn, không đổi hàng 30 của `SAL-003`, chi phí lùi thấp | tài liệu giữ phương án trung lập; code `SAL-006` phần trục 4/F16 chờ | dán chữ cái ở hàng `T-n` |
| 2 | K1 (`D-136`, `RefundAmount` gồm thuế cấp dòng) và K2 (`D-138`) của `SAL-006` §15.1a — kế toán duyệt hay đổi | giữ giá trị đề xuất ở từng dòng | `D-136`/`D-138` giữ `TẠM CHỐT`; code giữ tắt theo `D-114` | dán ở hàng `T-n` (người + kế toán ký một lần, `D-561`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `T-30` → mở `T-32` (WP-32, cổng tài liệu `REP-002`).**

- Đứng trên nhánh WP của hàng `T-32` (`PH show -Id T-32` ghi nhánh; nếu chưa có ⇒ cắt từ `origin/tich-hop/gd3-3`).
- `T-32`: BA đối chiếu `REP-002` với code đã có của WP-17 (giá vốn, `D-177` ⑦/`D-186` ⑦) và WP-26; sửa P3 rẻ; DOCREV `DOC-OK`; không tạm duyệt (đỏ cứng).

```text
Trạng thái phiên: XONG T-30 → mở T-32 (REP-002 cổng tài liệu).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · gốc `558d44d8` (= `origin/tich-hop/gd3-3`), tiếp `b699de04` (đóng `N267`) · commit đóng phiên `N268` chỉ chạm `docs/**`, `agents/state/**` (SHA: `git log -1`). Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3` (hàng `T-5`), không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N268) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, baseline, kiểm máy sau từng vai, handover |
| `ba` | 1 | v1.7 → v1.8 (P2 #1/#2, P3 #3–#6, Q17, Q19, §15.1a) — trong trần 2 lần làm lại |
| `docrev` | 1 | vòng 4 kiểm nhanh `DOC-OK` 0 P2 |
| `decider` | 1 | `D-565` (đính chính `D-136` (1)) |

Số lần chặn dừng: 0. Ngoài vùng lọt vào commit: 0 (cảnh báo "thiếu khối JSON" cho `ba`/`docrev`/`decider` là dương tính giả, §5 #6). Hạn mức `/usage`: chưa đo.

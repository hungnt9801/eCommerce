# Handover N276 — WP-28 / hàng `T-5` (chuỗi `gd3-3`, `dong-wp`) — XONG: đóng nhánh tài liệu, push fast-forward `tich-hop/gd3-3` (`558d44d8..8cc9fcf1`)

> Phiên `N276` · chuỗi `gd3-3` · WP-28 · hàng `T-5` (`loai=dong-wp`, không mã, vai ops · ORCH) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `8cc9fcf1`) · ngày 21/12/2026.
> Việc của hàng theo `D-561` ③: kiểm nhánh chỉ có `docs/**` + `agents/state/**`, chạy cổng tài liệu cho 6 mã đỏ, rồi đẩy fast-forward vào `tich-hop/gd3-3`. Không gọi vai nào (không sửa tài liệu): chỉ ORCH chạy lệnh kiểm.

## 1. Đã xong — việc + số đo

Hàng không có code (0 `.cs`, 0 migration) ⇒ build/test bỏ qua có lý do "hàng thuần tài liệu"; **không** dispatch G6 (`D-561` ③ — G6 vẫn bắt buộc ở mọi `dong-wp` có code); không có `docs/ops/<MÃ>-deploy.md` vì không có gì để triển khai.

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `git diff --name-only origin/tich-hop/gd3-3...HEAD` (lọc ngoài `docs/` · `agents/state/`) | — | 28 tệp · **0 tệp ngoài `docs/**` + `agents/state/**`** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1717 link · 4257 đường dẫn · 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path <tệp> -WP14` × 6 | 0 × 6 | `KET QUA: DAT` — xem bảng dưới |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/<MÃ>-docreview.md` × 6 | 0 × 6 | `verdict=DOC-OK` cả 6 · P1=0 |
| `git push origin feat/gd3-wp28-tai-lieu-do-cung:tich-hop/gd3-3` | 0 | fast-forward `558d44d8..8cc9fcf1` (SHA đỉnh `tich-hop/gd3-3` = `8cc9fcf1`) |

| Mã | `check-feature-doc` | BR có test | Mục đối chiếu Nhanh | DOCREV | P2 còn lại |
|---|---|---|---|---|---|
| `SHP-003` | DAT · 16/16 heading | 23/23 | dòng 1422 | `DOC-OK` | 0 |
| `SAL-006` | DAT · 16/16 | 23/23 | dòng 2705 | `DOC-OK` | 0 |
| `REP-002` | DAT · 16/16 | 18/18 | dòng 1119 | `DOC-OK` | 1 |
| `REP-003` | DAT · 16/16 | 14/14 | dòng 1070 | `DOC-OK` | 1 |
| `ACC-001` | DAT · 16/16 | 18/18 | dòng 1272 | `DOC-OK` | 2 |
| `REC-003` | DAT · 16/16 | 16/16 | dòng 1162 | `DOC-OK` | 0 |

(Chữ "DAT" = dòng `KET QUA: DAT` của script. Số dòng "Open" của §15 là đếm cả chữ `Open` trong lịch sử, không chặn.)

DoD của hàng (diff chỉ tài liệu · cổng tài liệu xanh cho 6 mã · push fast-forward thành công) **ĐẠT**. Nhánh tích hợp **không** chứa `main`; **không** mở PR, **không** đụng `main`. 6 mã vẫn **chưa duyệt** (đỏ cứng §2.1 hồ sơ uỷ quyền): code của WP-28/30/32/33/34/29 chờ `T-n`.

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Còn lại của chuỗi `gd3-3` đợt A: `T-n` (hàng 👤).

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev).

## 4. Quyết định mới

Không có `D-xx` mới trong phiên (cổng cơ học, không có câu mở). `decisions.md` vẫn tới `D-590`.

## 5. Nợ / rủi ro

Kế thừa nguyên văn từ `N275` mục 5 (chưa ai đụng) — tóm tắt:

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `REC-003`: `Q10` (dung sai, đề xuất `Q10b`), `Q18`, `Q20` còn `Open`; P3 vòng 4 (nhãn 🔶 PostgreSQL, §8.1 #2) | `decider`/người ở `T-n` · `ba` · trước `arch` `WP-29` |
| 2 | File bảng kê thật GHN/GHTK (R3-4/Q2) chưa có — chặn toàn bộ code `WP-29` | người (liên hệ hãng) |
| 3 | `ACC-001` P2 vòng 3 #1/#2/#3 (mã `409` E5, `INSERT DangTao` ở UoW riêng, P3 §4.1/NFR-09/TC-12); `REP-002`/`REP-003` mỗi mã 1 P2 | `ba`/`arch` · trước release |
| 4 | `rep-001` (read-model) chờ lô ký `gd3-3` hàng `T-n` | người · `T-n` |
| 5 | Hook báo "thiếu khối JSON" dương tính giả (họ nợ N260…N275); `canh-bao.jsonl` 800 dòng (không tăng ở phiên này) | `ops` |
| 6 | Máy dev: nhánh WP theo dõi `origin/tich-hop/gd3-3`; push nhánh WP phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

**Chờ người (một lần, gom ở `T-n`):** đọc bản tóm tắt 6 mã; trả lời bảng câu hỏi kế toán (`SHP-003` ngưỡng/trần COD và "người duyệt ≠ người yêu cầu", `ACC-001` R3-3, `REP-003`-Q7), `Q17` (`SAL-006`), câu DEC `REC-003` (`Q10`/`Q18`/`Q20`); ký `docs/bien-ban-duyet-gd3-3-<ngày>.md` (cột `MÃ` · `Kết luận` · `Người ký`). Khuyến nghị: dùng khuyến nghị đứng đầu của từng câu (BA đã đặt sẵn) để ký một lần. Việc đã làm tiếp: không còn việc code nào mở được trong chuỗi vì mọi hàng code phụ thuộc `T-n`.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG T-5 → còn `T-n` (việc của người + kế toán; hàng 👤 — bộ chạy tự động dừng).**

- Người đọc 6 mã, trả lời một lần, ký biên bản; sau đó dán câu trả lời sau `/chay-phien-code chuoi=gd3-3` (`decider` ghi `D-xx` người chốt, `PH done -Id T-n` kèm tệp biên bản) để mở khoá WP-28 → 30 → 32 → 33 → 34 → 29.
- `PH next` sau khi đóng: chỉ còn hàng 👤 `T-n` (và các hàng WP-54 hạ tầng CI chạy song song nếu đã mở).

```text
Trạng thái phiên: XONG T-5 → chờ T-n (người + kế toán ký 6 mã đỏ).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · tiếp từ `8cc9fcf1`; commit đóng `N276` (SHA: `git log -1`) chỉ chạm `docs/**`, `agents/state/**`. `tich-hop/gd3-3` đã ở `8cc9fcf1` (fast-forward); commit đóng `N276` đẩy ff tiếp sau commit. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N276) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, tự chạy mọi lệnh kiểm; không dò code |
| `ba` · `docrev` · `decider` · các vai khác | 0 | hàng cơ học, không sửa tài liệu |

Ghi ngoài vùng lọt: 0 (`git status` chỉ có `docs/**`, `agents/state/**`; `canh-bao.jsonl` giữ 800 dòng). Hạn mức `/usage`: chưa đo.

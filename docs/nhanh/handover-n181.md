# Handover N181 — WP-52 / hàng `U52-1` (chuỗi `ui-2`, U1 thiết kế) — XONG

> Phiên `N181` · chuỗi `ui-2` · WP-52 · hàng `U52-1` (U1 thiết kế) · nhánh `feat/ui-wp52-ci-linux`
> (cắt từ `origin/tich-hop/ui` = `f486072`) · ngày 03/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh |
|---|---|---|
| Điều kiện vào | **XANH** — WP-52 không có mã tài liệu (`07` ghi "Không có tài liệu feature") | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` → exit 0 |
| Baseline link | **PASS** — 486 tệp · 1 519 link · 3 176 backtick · **0** chết | `pwsh -File tools/kiem-link-tai-lieu.ps1` → exit 0 |
| Baseline mermaid | **214 khối · 0 lỗi** | `npm --prefix tools run check:mermaid` → exit 0 |
| Baseline hooks | **49/49 pass** | `node --test .claude/hooks/test/hooks.test.mjs` → exit 0 |
| Build/test BE | **Bỏ qua có lý do** "WP thuần tài liệu U1 thiết kế" — 0 tệp `.cs`/code đổi | — |
| `decider` — `D-406` | **TẠM CHỐT (DEC)** — hiệu chỉnh 3 điểm `D-405` ②③ theo DOCREV vòng 2 #1/#2/#5 | `check-agent-artifact -Kind decision -Id D-406 -Path docs/nhanh/decisions.md` → exit 0 |
| `ux` — sửa đặc tả | `docs/ui/11-ci-linux.md` **853 dòng · 15 BR**; đóng **#1–#12**; diff **+119 / −61** | — |
| `docrev` — vòng 3 | `docs/reviews/UI-52-docreview.md` **DOC-OK · 0 P1 · 2 P2 · 2 P3** (đã đóng cả 12 mục vòng 2) | `check-agent-artifact -Kind docreview -Path docs/reviews/UI-52-docreview.md` → exit 0 |
| Gates ORCH chạy lại | docreview **DAT** (P1=0) · `D-405` **DAT** · `D-406` **DAT** · link **PASS** (486/1 519/3 187/0 chết) · mermaid **214/0** · hooks **49/49** | xem bảng |
| Phạm vi tệp | **0 tệp code** · 0 migration · 0 DB · 0 gói; chỉ 6 tệp docs/state | `git status --porcelain` |

## 2. Chưa xong / cắt giữa

**U52-1 ĐẠT DoD** (`ui-pipeline` §1: DOCREV `DOC-OK` 0 P1 · artifact/decision DAT · link PASS · 0 tệp code). Không còn tệp sửa dở.

Còn **2 P2 + 2 P3** của DOCREV vòng 3 — **không chặn DoD**, ghi ở §5 (chủ nợ + hạn).

## 3. Migration đã áp

**Không có** — WP thuần tài liệu, 0 `.cs`, 0 migration, 0 DB.

## 4. Quyết định mới

- **`D-406`** — TẠM CHỐT (DEC), 03/12/2026, phiên N181/WP-52, hàng `U52-1`, chuỗi `ui-2`
  (uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2; không sửa `D-405`):
  - ① `axe-matrix-summary.json` **chỉ** bắt buộc khi `apps/admin-web/e2e/visual/specs/07-matrix.spec.ts` có trong cây
    checkout; spec vắng ⇒ bỏ qua **có ghi log**; `axe-summary.json` **luôn** fail-closed (`exit 2` khi thiếu, `exit 1` khi
    `critical`/`soRouteBoQua > 0`); từ WP-51 trở đi bắt buộc đủ hai tệp. Trường matrix = `tong.tongDem.critical`.
  - ② Alias `feat/ui-wp44-tham-my` **khởi tạo** tại `befcc92`, sau backport tiến **một commit ảnh `C(44v)`**;
    `feat/ui-wp44v-tham-my` giữ nguyên `befcc92`; thác nước `wp44 → alias(44v) → wp45`; BR-12 kiểm
    `git merge-base --is-ancestor befcc92 feat/ui-wp44-tham-my` = 0 (không so SHA bằng); không force-push/đổi tên.
  - ③ Danh sách mã GĐ3 chốt = **hợp 3 nguồn** — (i) `git log`, (ii) WP < 41 trong `07` mục `### WP-15+`,
    (iii) `docs/bien-ban-tam-duyet-gd3-*`; c1 chỉ là gợi ý, chốt từ (ii)+(iii); thiếu `Đã duyệt` + `Người ký` ⇒ không merge.
  - `reviewBefore = U52-n1 · U52-n2 · merge main · release`; đã thêm dòng vào `docs/agents/hang-doi-xem-lai.md`.
- Không có quyết định **người** mới trong phiên.

## 5. Nợ / rủi ro

**Nợ DOCREV vòng 3 (không chặn U52-1):**

1. **P2 — patch doc lệch `D-406` ①:** `docs/ops/UI-51-ci-patch.md` §3 step `11b` vẫn chỉ đọc `axe-summary.json`
   (matrix chỉ là comment) ⇒ `U52-n1` copy nguyên khối sẽ bỏ cổng matrix. **Chủ: `ops`, hạn: trước `U52-n1`** —
   cập nhật patch (hoặc đưa khối `11b` đúng vào `UI-52-deploy`).
2. **P2 — phạm vi BR-06:** cần nêu rõ 1 lượt sinh trên nhánh đích + **1 lượt tái sinh cục bộ mỗi nhánh** ở §3.3.3-A;
   lượt kiểm không `--update`. **Chủ: `ux`**, lần sửa đặc tả kế tiếp (không chặn).
3. **P3 — nhãn số ca matrix:** "2 ca matrix 108 lượt" nên là **27 ca matrix** (19 tĩnh + 8 động), 108 = 27×4;
   tổng 92 = 27+27+27+4+1+3+3. **Chủ: `ux`**, lần sửa kế tiếp.
4. **P3 — b3 tổng quát:** `merge wp(n) → wp(n+1)` nên ghi "trừ n=44 (theo b2b)". **Chủ: `ux`**, lần sửa kế tiếp.

**Rủi ro:**

- **Q1(a):** font/rasterization của image Playwright khác runner `ubuntu-latest`; `U52-n1` CI là phép thử chấp nhận;
  đỏ ⇒ chuyển (b) **một lần**, không nới ngưỡng.
- **Backport:** 13 nhánh × (áp ảnh + chạy visual + tái sinh cục bộ) — thời gian lớn; xung đột ảnh theo b3 (ours + tái sinh),
  xung đột ngoài `__screenshots__` ⇒ dừng, báo ORCH.
- **Matrix:** spec vắng ở wp41…wp50 **chưa xác nhận bằng máy** (hook vai chặn `git ls-tree`) — `U52-n2` xác nhận;
  nếu spec có sớm hơn, quy tắc `D-406` ① tự áp.
- **`MergeMain`:** xanh vì WP-41…52 không có mã tài liệu — **không** dùng làm bằng chứng ký GĐ3; cổng người/máy riêng.

**Chờ người:** không có câu hỏi **mới** cho U52-1. Các việc người `U52-n1` (áp CI + biên bản) và `U52-n2`
(ký GĐ3 + mở/merge PR) thuộc hàng sau, không chặn.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-52 `U52-1` → mở `U52-2`**

- `U52-2` (`ops · qa`): sinh **236 PNG Linux** theo `U52-1` (container `mcr.microsoft.com/playwright:v1.64.1-noble`),
  chỉ ảnh trong danh sách §7; không nới `maxDiffPixelRatio`, không bỏ ca; 2 lượt sạch; ghi `UI-52-deploy.md` (thư mục `docs/ops/`, tạo ở U52-2).
- Trước `U52-n1`, `ops` xử lý **P2 #1** (`UI-51-ci-patch.md` §3 step `11b` theo `D-406` ①).
- Mở phiên bằng:

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux` cắt từ `origin/tich-hop/ui` (`f486072`); commit đóng phiên ở dưới, **đã push**
  `origin` (SHA thực: `git log -1`).
- **Chưa** đưa vào `tich-hop/ui` (chỉ FF ở hàng `dong-wp` khi G6 xanh; phiên này không phải `dong-wp`). **Chưa** có PR.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `decider` | 1 | 0 | 1 cảnh báo "thiếu khối JSON cuối" (`lanChan:0`, không chặn — hạn chế đã biết ở `scopes.json`) |
| `ux` | 3 (1 gốc + 2 resume) | 0 | lượt gốc chạm trần 40 turn; 2 cảnh báo JSON (`lanChan:0`) |
| `docrev` | 1 (vòng 3) | 0 | 1 cảnh báo JSON (`lanChan:0`) |
| **ORCH** | — | **0** | 0 tệp ngoài vùng; sửa 1 đường dẫn chết trong dòng `D-406` (thuộc vùng ORCH) |

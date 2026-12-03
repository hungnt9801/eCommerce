# Handover N180 — WP-52 / hàng `U52-1` (chuỗi `ui-2`, U1 thiết kế) — DỞ DANG

> Phiên `N180` · chuỗi `ui-2` · WP-52 · hàng `U52-1` (U1 thiết kế) · nhánh `feat/ui-wp52-ci-linux`
> (cắt từ `origin/tich-hop/ui` = `f486072`) · ngày 03/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh |
|---|---|---|
| Điều kiện vào | **XANH** — WP-52 không có mã tài liệu (`07` ghi "Không có tài liệu feature") | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` → exit 0 |
| Baseline link | **PASS** — 485 tệp · 1 518 link markdown · 3 165 đường dẫn backtick · **0** chết | `pwsh -File tools/kiem-link-tai-lieu.ps1` → exit 0 |
| Baseline mermaid | **214 khối · 0 lỗi** | `npm --prefix tools run check:mermaid` → exit 0 |
| Baseline hooks | **49/49 pass** | `node --test .claude/hooks/test/hooks.test.mjs` → exit 0 |
| Build/test BE | **Bỏ qua có lý do** "WP thuần tài liệu U1 thiết kế" — 0 tệp `.cs`/code đổi | — |
| `ux` — đặc tả | `docs/ui/11-ci-linux.md` **795 dòng · 15 BR** (3 phần: ảnh Linux 236 PNG · bản vá CI · 13 PR xếp chồng) | — |
| `arch` — kiến trúc | `docs/ui/01-kien-truc-ui.md` sửa **§7.2** (bỏ câu lỗi thời "sinh ảnh chỉ trên CI Linux"), **§7.3** (236 PNG), **§18.5** (trỏ đặc tả, axe `critical`/`soRouteBoQua`), **§18.6/R51** (áp ở WP-52 sau U52-4), header N180 | — |
| `decider` — quyết định | **`D-405`** (TẠM CHỐT DEC): ① Q1 = (a) container `mcr.microsoft.com/playwright:v1.64.1-noble`; ② Q2 = (B) chỉ bước `11b` trong `cong-15-buoc`, `critical = 0` + `soRouteBoQua = 0`; ③ Q3 = (i) 13 PR + alias `feat/ui-wp44-tham-my` + backport ảnh thác nước | `check-agent-artifact -Kind decision -Id D-405` → exit 0 (DAT) |
| `docrev` — vòng 1 | `docs/reviews/UI-52-docreview.md` **DOC-CHANGES** — 3 P1 / 7 P2 / 11 P3 | — |
| `docrev` — vòng 2 | **DOC-CHANGES** — **3 P1** (1 P1 #1 còn một phần + 2 P1 mới) / 5 P2 / 4 P3 | `check-agent-artifact -Kind docreview` → exit 0 (DAT hình thức) |
| Cổng registry | Bảng khớp registry | `pwsh -File tools/agents/phien.ps1 -Chuoi ui-2 check` → exit 0 |
| Phạm vi tệp | **0 tệp code** · 0 migration · 0 DB | `git status` — chỉ docs + state |

## 2. Chưa xong / cắt giữa

**U52-1 CHƯA đạt DoD**: `ui-pipeline` §1.3 quy định **tối đa 2 vòng** DOCREV; vòng 2 còn P1 ⇒ `PH dodang`. Không mở vòng 3 trong phiên này.

**3 P1 còn lại (nguồn: `docs/reviews/UI-52-docreview.md` vòng 2):**

1. **Backport thác nước bỏ WP-44v + mâu thuẫn BR-12.** §3.3.3-A lặp `n = 41…51` (11 nhánh số), bỏ `wp44v` (`befcc92`). PR-5 (alias `feat/ui-wp44-tham-my` tại `befcc92`) không nhận commit ảnh ⇒ visual đỏ. Nếu backport vào alias thì alias tiến khỏi `befcc92` ⇒ BR-12 ("trỏ cùng commit", "so SHA bằng") đỏ.
   **Sửa:** thêm bước 44v — commit ảnh trên **alias**, giữ `feat/ui-wp44v-tham-my` ở `befcc92` làm bằng chứng, merge `wp44 → alias → wp45`; sửa BR-12 thành "alias **khởi tạo** tại `befcc92`; `befcc92` là **tổ tiên** của alias" (không so SHA bằng); cập nhật cột "Commit riêng" PR-5.
2. **`axe-matrix-summary.json` chỉ có từ WP-51.** `07-matrix.spec.ts` mở đầu `UI-51/U51-3`; nhánh `wp41…wp50` không có spec ⇒ `-DayDu` không sinh tệp matrix ⇒ step `11b` "thiếu tệp ⇒ exit 2" làm PR-1…PR-11 đỏ.
   **Sửa:** step `11b` **chỉ** bắt buộc matrix khi `apps/admin-web/e2e/visual/specs/07-matrix.spec.ts` tồn tại trong cây checkout; nếu vắng thì bỏ qua **có ghi** (không phải nới — hợp đồng matrix chưa tồn tại ở WP đó). Hoặc `D-xx` đổi lịch áp bản vá sau PR-12.
3. **Sai tên trường critical của matrix.** `axe-matrix-summary.json` dùng `tong.tongDem.critical`, **không** phải `tong.dem.critical` (chỉ `03-axe.spec.ts` có `tong.dem`). Step đọc sai ⇒ `$null` → 0 ⇒ **fail-open**, bỏ sót critical matrix.
   **Sửa:** ghi đúng từng tệp — route `tong.dem.critical`; matrix `tong.tongDem.critical`; cả hai `tong.soRouteBoQua`; thêm ca negative control (matrix có 1 critical ⇒ `exit 1`) ở `UI-52-testplan`.

**5 P2 + 4 P3 vòng 2:** b1 đặt commit ảnh sau 2 lượt sạch (ngược BR-07/§4.1); c1 chỉ quét commit message nên bỏ sót mã GĐ3 (dùng hợp 3 nguồn); b2 "tái sinh … hoặc thiếu" có thể tạo đường dẫn mới; b3 xung đột ảnh khi `merge --no-ff` cần quy ước `ours` + tái sinh; known-red #1 "advisory" sai với (B) vì visual nằm trong required `cong-15-buoc`; (A) thiếu lint; nhãn "92 ca route" → "92 ca config visual"; bước 6b so manifest chưa tồn tại; b4 "byte khớp C51" thiếu xử lý lệch.

**Tệp đang sửa dở:** `docs/ui/11-ci-linux.md` (chỉ cần sửa đúng 3 P1 + P2/P3 trên); `docs/reviews/UI-52-docreview.md` là artifact vòng 2 (docrev sẽ ghi đè khi kiểm lại).

## 3. Migration đã áp

**Không có** — WP thuần tài liệu, 0 `.cs`, 0 migration, 0 DB.

## 4. Quyết định mới

- **`D-405`** — TẠM CHỐT (DEC), 03/12/2026, phiên N180/WP-52, hàng `U52-1`, chuỗi `ui-2`:
  - **① Q1 = (a):** sinh 236 PNG Linux bằng container dẫn xuất `mcr.microsoft.com/playwright:v1.64.1-noble` trên Linux engine máy dev, `ops`+`qa` chạy; `U52-n1` CI Linux là **phép thử chấp nhận**; đỏ do font ⇒ chuyển (b) `workflow_dispatch` **đúng một lần**.
  - **② Q2 = (B):** chỉ thêm **bước `11b`** sau step 10 của `cong-15-buoc`; `critical = 0` **và** `soRouteBoQua = 0` cho cả `axe-summary.json` và `axe-matrix-summary.json` (thiếu tệp ⇒ `exit 2`); 207 ảnh story là **cổng tay**; U52-3 `a11y` giữ P1 = critical+serious, 8 serious là **nợ kế thừa**.
  - **③ Q3 = (i):** 13 PR xếp chồng, alias `feat/ui-wp44-tham-my` tại `befcc92`, merge bottom-up + retarget; **backport ảnh Linux vào cây từng nhánh WP** theo thác nước dưới→trên, `merge --no-ff` cha→con (không rebase/force-push); người mở/merge PR.
  - Xử lý 3 P1 vòng 1 (backport; mốc 236 `M` → so tập đường dẫn → commit → 2 lượt sạch; `MergeMain` không phải bằng chứng ký GĐ3 → cổng người/máy riêng).
  - `reviewBefore = U52-n1 · U52-n2 · merge main · release`; dòng đã thêm vào `docs/agents/hang-doi-xem-lai.md`.
- Không có quyết định **người** mới trong phiên.

## 5. Nợ / rủi ro

- **3 P1 của DOCREV** (§2) là nợ **chặn DoD** U52-1; phiên sau phải đóng trước khi `PH done`.
- **Rủi ro Q1(a):** font/rasterization của image Playwright khác runner `ubuntu-latest`; `U52-n1` CI là phép thử chấp nhận; đỏ ⇒ chuyển (b) một lần, không nới ngưỡng.
- **Rủi ro backport:** 13 nhánh × (áp ảnh + chạy visual + tái sinh cục bộ) — thời gian lớn; xung đột ảnh khi `merge --no-ff` cần quy ước **ours** + tái sinh (P2 b3), xung đột ngoài `__screenshots__` ⇒ dừng, báo ORCH.
- **Rủi ro matrix:** PR-1…PR-11 không có `07-matrix.spec.ts`; nếu không có ngoại lệ, step `11b` đỏ oan.
- **Rủi ro `MergeMain`:** xanh vì WP-41…52 không có mã tài liệu — **không** dùng làm bằng chứng ký GĐ3; cổng người/máy riêng bắt buộc trước mọi merge `main`.
- **Chờ người:** không có câu hỏi **mới** cần người để làm tiếp U52-1 (decider đã TẠM CHỐT `D-405`). Các việc người `U52-n1` (áp CI) và `U52-n2` (ký GĐ3 + mở/merge PR) thuộc hàng sau, không chặn U52-1.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 → mở lại `U52-1`**

- Sửa **3 P1** + 5 P2 + 4 P3 trong `docs/ui/11-ci-linux.md` theo `docs/reviews/UI-52-docreview.md` vòng 2 (chi tiết §2).
- Chạy lại `pwsh -File tools/kiem-link-tai-lieu.ps1` (PASS) + `check-agent-artifact -Kind docreview` (hình thức); giao `docrev` kiểm lại — cần **`DOC-OK` 0 P1** để đạt DoD U1.
- Đạt ⇒ `PH done -Id U52-1 -Evidence "<lệnh + số đo + DOC-OK + D-405 + SHA>"`; chưa ⇒ `PH dodang -Reason "..."`.

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux` cắt từ `origin/tich-hop/ui` (`f486072`); commit đóng phiên ở dưới, **đã push** lên `origin` (xem SHA thực ở `git log -1`).
- **Chưa** đưa vào `tich-hop/ui` (chỉ FF ở hàng `dong-wp` khi G6 xanh; phiên này không phải `dong-wp`). **Chưa** có PR.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `ux` | 3 (1 gốc + 2 resume) | 0 | lượt gốc chạm trần 40 turn, resume hoàn tất |
| `arch` | 1 | 0 | — |
| `docrev` | 2 (vòng 1, 2) | 0 | 2 cảnh báo "thiếu khối JSON cuối" trong `artifacts/agents/canh-bao.jsonl` — agent trả JSON qua handback, hook không parse (`lanChan:0`, không chặn; hạn chế đã biết ở `scopes.json`) |
| `decider` | 1 | 0 | — |
| **ORCH** | — | **0** | 0 cảnh báo ngoài vùng |

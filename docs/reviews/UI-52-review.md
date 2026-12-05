# Review code `UI-52` — WP-52 · vòng `U52-b3` (N189, 05/12/2026)

- **Nhánh:** `feat/ui-wp52-ci-linux` · **base** `7bd290d` (mốc **trước** `U52-b2`, đã có đặc tả `12-bundle.md`) · **head** `0dff1c2`
  (`U52-b2`: `410e672` + `b89821d`; docs/handover `0dff1c2`).
- **Cây làm việc (chưa commit):** `packages/ui/src/patterns/DataTable/DataTable.css` (**vá P1** — bỏ 1 khai báo `padding`, thêm
  3 dòng chú thích trỏ `D-413 ①`) + **4 ảnh story empty** re-baseline hẹp theo `D-413` ①(2)
  (`story-pat-patterns-datatable-empty-filtered.png`, `story-pat-templates-crud-danhsach-empty.png`,
  `story-pat-templates-crud-danhsach-empty-filtered.png`, `story-pat-templates-baocao-empty.png`) + các tệp tài liệu
  (`12-bundle.md` §7, `deploy §5.1`, testplan §6, decisions, state) do `ux`/`ops`/`qa`/ORCH cập nhật cùng phiên.
  Vai `rev` **chỉ** ghi tệp này.
- **Diff U52-b2 (code):** `git diff --stat 7bd290d..HEAD` = **206 tệp, +690 / −571**. Trừ docs/state/handover: **202 tệp,
  +565 / −562** = `410e672` (`+481/−538`, 200 tệp) + `b89821d` (`+84/−24`, 2 tệp). Trong 202 tệp: **98 tệp app** (39 `app` +
  55 `components` + 2 `lib` + ESLint), ~100 tệp `packages/ui/src` (`index.ts` entry con + 21 tệp Radix subpath + 3 tệp
  `CommandPalette`), 2 ESLint config. **+** 1 dòng CSS vá + **4 PNG story** ở cây làm việc.
- **SRS (hợp đồng):** [`docs/ui/12-bundle.md`](../ui/12-bundle.md) §1.4 **`BUNDLE-BR-01…BR-12`**, §1.1/§1.2 (đã sửa theo
  `D-413`), §3.5–§3.6, §6, §7, §9; giữ nguyên [`docs/ui/11-ci-linux.md`](../ui/11-ci-linux.md) §1.4 (phép đo ảnh).
- **Quyết định áp:** **`D-413`** ① (giữ vá cell-padding; sản phẩm/route **0 px lệch** vs `7bd290d`; re-baseline **hẹp đúng 4 ảnh
  story empty**, cổng tay `D-405` ②; route/CI **không đổi**) · `D-412` ①(1)–(5) (A/B/C/D) · `D-411` ③④ · `D-361` ① (ngưỡng
  204800 B, cấm nới/re-baseline bundle) · `D-410` ①(2) ⑥(3)(4) (Linux là cổng; p95 Docker Desktop **chỉ tham khảo**) ·
  `D-329` (0 gói mới). `D-413` qua checker: **KET QUA: DAT (exit 0)**.
- **Artifact cùng phiên:** [`docs/tests/UI-52-testplan.md`](../tests/UI-52-testplan.md) §6 (qa, đang `M`) · a11y
  [`docs/reviews/UI-52-a11y.md`](UI-52-a11y.md) (PASS · P1=0) · log/ảnh `artifacts/agents/n189/`.
- **Phạm vi tầng (K-06):** **UI/JS** — 0 domain rule, 0 app-service, 0 endpoint/DTO, 0 `.cs`, 0 migration, 0 `schema.d.ts`.
  Tầng tiền/tồn/quyền/idempotency **N/A**; trọng tâm là **ngân sách First Load, 0 lệch ảnh route, 0 đổi hợp đồng**.

## Tóm tắt vòng `U52-b3` (kết quả cuối sau `D-413`)

1. **`BUNDLE-BR-01` ĐẠT 9/9:** 9 route ≤ **204800 B** trên Linux, max `inventory/bill` = **200006 B** (còn **4 794 B**).
2. **Lazy `Dialog` ĐẠT:** `cmdk-` **0** trong First Load, chỉ **1 chunk lazy**; 7 gói form/overlay + 8 primitive chết = **0**;
   `n189d-module-trace.json` sau sửa regex = **`ok:true`, `hits: {}`** (F-9 đã đóng).
3. **Ảnh cuối:** route **92/92 (8.1m)** với vá CSS, **0 ảnh route** đổi; story: **build lại storybook từ mã cuối**, rồi
   **`--update` hẹp đúng 4 ảnh story empty** (`D-413` ①(2)), rồi **2 lượt sạch liên tiếp 386/386 (14.7m · 13.7m)** exit 0.
   `story-pat-patterns-datatable-empty.png` **không đỏ, không đổi**. E2E **8/8**. Bundle **9/9**.
4. **P1 của `U52-b2` đã phát hiện và vá trong `U52-b3`** (mục riêng): empty-state **97px → 49px**; sản phẩm/route
   **0 px lệch** so `7bd290d`; sau vá **P1 = 0**. "0 lệch ảnh" áp cho **route/CI**; **story** chỉ 4 ảnh empty được re-baseline
   **có uỷ quyền** (`D-413`), không phải re-baseline diện rộng.

## Cổng tự chạy trong vai (số thật — lệnh nhẹ; không tin lời vai khác)

> Vai `rev` **không** chạy lại Playwright/axe/dotnet nặng. Số bundle/visual/E2E **đọc log thật**; số story cuối **dẫn testplan
> §6.3 + log container** (bản sao host chưa có — F-17). Riêng p95 tôi **đối chiếu chính tả** với log và phát hiện ghi sai (F-8).

| Lệnh / phép kiểm (rev tự chạy) | Kết quả thật |
|---|---|
| `git diff --stat 7bd290d..HEAD` | 206 tệp, +690/−571; phần **code U52-b2** = 202 tệp, +565/−562 (98 tệp app + ~100 tệp gói + 2 ESLint) |
| `git diff -- packages/ui/src/patterns/DataTable/DataTable.css` | **+3 chú thích (trỏ `D-413 ①`), −1** `padding: var(--space-8) var(--space-4)` |
| `git diff --exit-code pnpm-lock.yaml` | **exit 0** (0 đổi) |
| `git diff 7bd290d..HEAD -- packages/api-client/src/schema.d.ts apps/admin-web/e2e apps/admin-web/messages .github/workflows/ci.yml` | **rỗng** (0 tệp `.ts`/config) |
| `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` | **đúng 4 `M` story** (`story-pat-*` empty), **0 ảnh route** (không tiền tố `story-`), 0 `A`/`D` |
| Barrel/Radix: `grep -rn 'from "@ecommerce/ui"' apps/admin-web` · `grep -rn 'from "radix-ui"' packages/ui/src` | **0** · **0** |
| `grep -rln 'from "radix-ui/' packages/ui/src \| wc -l` · `grep -rn '@ecommerce/ui/src/' apps packages` | **21** · **0** |
| Subpath app: `grep -rno 'from "@ecommerce/ui/[^"]*"' apps/admin-web` | **350** dòng, **0** dòng sai dạng `@ecommerce/ui/(primitives\|patterns\|lib)/…` |
| `git diff 7bd290d..HEAD -- packages/ui/package.json` | chỉ **+10 dòng trong `exports`**; 0 dòng `dependencies`/`devDependencies`; `sideEffects` giữ `["**/*.css"]`; 3 khoá cũ giữ |
| `git diff 7bd290d..HEAD -- apps/admin-web/app apps/admin-web/components` | chỉ dòng **import** đổi; **0** dòng logic/JSX/data-testid |
| `git diff 7bd290d..HEAD \| grep -E '^[-+].*data-testid'` | **0** dòng `data-testid` trong **code** |
| `n189d-bundle.log` (exit 0, không in `BỎ QUA ĐO`) | 9/9 ≤ 204800: **183866 · 200006 · 185738 · 184200 · 188867 · 185487 · 187847 · 173211 · 185148** |
| `n189d-module-trace.json` / `n189d-dead-primitive.txt` | **`ok:true`**, `hits: {}` · 7 gói + 8 primitive = **0** (`DEAD_PRIMITIVES_ZERO`) · `cmdk-` **1** chunk lazy |
| `visual-story2/.last-run.json` + `changed-images.txt` | **4 ca story đỏ** trước re-baseline; danh sách ảnh đổi = **đúng 4 tên** trong `D-413` |
| `n189d-visual-route.log` · `n189d-story-r1.log` / `r2` (testplan §6.3) · `n189d-e2e.log` | **92 passed (8.1m)** · **386 passed (14.7m)** + **386 passed (13.7m)** · **8 passed (1.8m)**, exit 0 |
| MD5: 236 PNG trước update (`host-screenshot-md5.txt` ↔ `container-screenshot-md5.txt`) | **0 mismatch** (236/236); sau update: **đúng 4 hash story đổi** = tập `D-413`; snapshot host trên đĩa là **mốc trước update** (F-17) |
| `n189d-visual-route.log` (axe) | route **critical 0**, serious 8, `soRouteBoQua 0`; matrix **critical 0**, serious **20**, 108 lượt, `soLuotBoQua 0` |
| p95 trong log | DataTable **18,40 ms `pass=false`** · `templates-crud` **29,50 ms `pass=false`**; **16,3 ms là UI-50 POS tab**, không phải DataTable — xem F-8 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | **PASS — 0 tham chiếu chết** (520 tệp `.md`, 1555 link) |

## D1–D8 (`ui-pipeline` §2)

| # | Kết quả | Bằng chứng |
|---|---|---|
| **D1** component dùng chung | **ĐẠT** | `CommandPaletteDialog` mới nằm trong `packages/ui`; app chỉ đổi đường import |
| **D2** chỉ token (0 hex/rgb) | **ĐẠT** | 0 màu/cỡ chữ mới; `DataTable.css` dùng `var(--space-*)`/`var(--table-cell-*)`; vá **bỏ** một khai báo |
| **D3** story/test/axe cho component đổi | **ĐẠT** | `CommandPalette` có story + Vitest cập nhật; story 2 lượt 386/386 sau build lại; 4 ảnh empty re-baseline theo `D-413`; axe story critical 0 |
| **D4** i18n `vi`=`en` | **ĐẠT** | `git diff 7bd290d..HEAD -- apps/admin-web/messages` **rỗng** |
| **D5** giữ `data-testid`/URL/query/thứ tự | **ĐẠT** | `git diff` app **0** dòng `data-testid`; 48→48 (testplan BR-09); `apps/admin-web/e2e` **0 diff**; lazy chỉ sau tương tác |
| **D6** 0 đổi nghiệp vụ/API/schema | **ĐẠT** | `schema.d.ts` **0 diff**; không đổi lời gọi API/server action |
| **D7** 0 gói mới | **ĐẠT** | `pnpm-lock.yaml` exit 0; `package.json` chỉ thêm `exports`; 0 analyzer |
| **D8** ngân sách bundle | **ĐẠT 9/9** | max `inventory/bill` **200006 B ≤ 204800**; trước đây (vòng `U52-3`) mục này là **N/A (không đo)** |

## Đối chiếu `BUNDLE-BR-01…BR-12`

| Mã | Kết quả | Bằng chứng chính |
|---|---|---|
| **BR-01** 9/9 < 204800 B (Linux) | **ĐẠT** | `n189d-bundle.log`: 9 dòng ở bảng trên; max 200006, còn 4794 B; `.next` build ngay trước |
| **BR-02** không nới phép đo | **ĐẠT** | `ci.yml` **0 diff** từ `7bd290d`; `NguongByte`/`DanhSach`/`DangKy` không đổi; log route **0** `--update`; ảnh chỉ 4 story theo `D-413`, không đụng route |
| **BR-03** 0 gói, 0 analyzer | **ĐẠT** | lock exit 0; `package.json` chỉ +10 dòng `exports`; 0 `@next/bundle-analyzer` |
| **BR-04** cấm barrel + Radix meta | **ĐẠT** | app barrel **0**; `radix-ui` meta **0**; 21 tệp subpath; deep import **0**; ESLint regex neo `^@ecommerce/ui$` / `^radix-ui$` |
| **BR-05** giữ `sideEffects` + entry gốc | **ĐẠT** | `sideEffects: ["**/*.css"]`; `"."`, `./tokens.css`, `./theme.css` giữ; chỉ `+` khoá mới |
| **BR-06** 7 gói + 8 primitive = 0 | **ĐẠT** | `n189d-dead-primitive.txt` = `DEAD_PRIMITIVES_ZERO`; trace **`ok:true` / `hits: {}`** sau sửa regex loại `preserveAspectRatio`; `cmdk-` chỉ 1 chunk lazy |
| **BR-07** lazy `Dialog`+body, hotkey eager | **ĐẠT** | `CommandPalette.tsx:27` `lazy(() => import("./CommandPaletteDialog"))`; listener/`Kbd`/trigger eager; body `cmdk` một chunk lazy; `CommandPaletteDialog` không re-export từ `index.ts` |
| **BR-08** lazy `ColumnChooser` có điều kiện | **KHÔNG KÍCH HOẠT (đúng)** | (A)+(B)+(D) đã cho 9/9 ⇒ không thử lazy; `ColumnChooser` vẫn import tĩnh (`DataTable.tsx:27`) |
| **BR-09** 0 lệch ảnh, 0 đổi hợp đồng | **ĐẠT** | route **92/92** không `--update`, **0 ảnh route**; story **2×386/386** sau **build lại storybook** + re-baseline **hẹp đúng 4 ảnh story empty** (`D-413`); 5 ảnh còn lại không đổi; `data-testid` 0 đổi; E2E 8/8; `schema.d.ts` 0 diff |
| **BR-10** p95 DataTable ≤ 16,7 ms | **CHƯA KẾT LUẬN** | Chỉ có số container: DataTable **18,40 ms `pass=false`**, `templates-crud` **29,50 ms**; `16,3 ms` là **UI-50 POS tab**. Theo `D-410` ①(2) số Docker Desktop **chỉ tham khảo**; số thẩm quyền phải là CI `ubuntu-latest` (chưa chạy N189). Ngưỡng **không** đổi. Xem F-8 |
| **BR-11** đường dừng | **KHÔNG KÍCH HOẠT (đúng)** | 9/9 đạt; không route > 204800; không `PH blocked`, không ngoại lệ/nới ngưỡng |
| **BR-12** số Linux + báo cáo trung thực | **ĐẠT MỘT PHẦN** | Bảng byte 9 dòng có môi trường + nguồn; "9/9 đạt" chỉ nói khi BR-01 xanh bằng số Linux. **Thiếu** tên chunk đầy đủ từng route + run id CI cho N189 (testplan đã ghi "một phần") |

## Biến cố P1 của `U52-b2` — đã phát hiện và vá trong `U52-b3`

> Lỗi **sẽ ra production** nếu merge `U52-b2` mà không vá: mọi bảng **rỗng** cao gần gấp đôi, lệch ảnh chuẩn route và
> (quan trọng hơn) đổi bố cục DOM thật của trạng thái empty. **Sau vá, P1 hiện tại = 0.**

| # | Trạng thái | Vị trí | Hỏng cái gì | Bằng chứng / cách vá |
|---|---|---|---|---|
| **P1-1** | **ĐÃ ĐÓNG** | `packages/ui/src/patterns/DataTable/DataTable.css:170` (`.ui-datatable__empty`) ↔ `packages/ui/src/primitives/Table/Table.css:36` (`.ui-table__td`) | Ô empty là `<TableCell className="ui-datatable__empty">` ⇒ **đồng thời** mang `.ui-table__td`. Hai selector **cùng độ đặc hiệu (1 class)**; `U52-b2` bỏ barrel làm **đổi thứ tự nạp CSS**, khiến `.ui-datatable__empty { padding: var(--space-8)=32px }` **thắng** `.ui-table__td { padding: 8px/20px }` ⇒ ô bảng rỗng cao **97px** thay vì **49px** baseline ⇒ đỏ **#16 `customer/list`**, **#20 `report/inventory`**, **#21 `promotion`**. | **Đỏ (mã mới):** `n189-visual-retry3.log` / `n189-new-visual3b.log` — #16 **54 707 px** (0.05), #20 **332 850 px** (0.26), #21 **415 651 px** (0.33), 3 failed.<br>**Đối chứng mã cũ `7bd290d` cùng DB:** `n189-old-visual3.log` — #16 **54 707** và #21 **415 651** **y hệt** ⇒ nhiễu dữ liệu/ảnh chuẩn, **không** do `U52-b2`; #20 cũ **294 022** vs mới **332 850** (**+38 828 px tất định**) ⇒ **do CSS**.<br>**Vá:** `ds` bỏ khai báo `padding` khỏi `.ui-datatable__empty` (padding lấy từ `.ui-table__td` = đúng baseline 49px); comment trỏ `D-413 ①`.<br>**Xanh:** `n189d-visual-route.log` = **92 passed (8.1m) exit 0**, **không** `--update`, sản phẩm/route **0 px lệch** vs `7bd290d`. |

`graph: mcp__codegraph__codegraph_explore "ui-datatable__empty ui-table__td DataTable empty cell padding className"` →
`DataTable.tsx:981` render `<TableCell colSpan={totalColumns} className="ui-datatable__empty">`; `Table.tsx:210-223` `TableCell`
luôn thêm `ui-table__td`; `Table.css:36` là khai báo `padding` của ô ⇒ chứng minh **cùng một phần tử mang hai class**, đúng
đường tới lỗi. `Table.css`/`DataTable.css` đều được import tĩnh một lần (`Table.tsx:15`/`DataTable.tsx:46`) ⇒ chỉ **thứ tự
nạp** quyết định ai thắng.

## `D-413` — re-baseline **hẹp 4 ảnh story empty** (được uỷ quyền, không phải "re-baseline cho xanh")

- **Bối cảnh phát hiện:** lượt story `386/386 (16.1m)` **trước đó không hợp lệ** — nó dùng `packages/ui/storybook-static`
  build **trước** khi mã `U52-b2` vào `/work`. Sau khi **build lại storybook từ mã cuối**, **4 ảnh story empty đỏ**:
  `story-pat-patterns-datatable-empty-filtered.png`, `story-pat-templates-crud-danhsach-empty.png`,
  `story-pat-templates-crud-danhsach-empty-filtered.png`, `story-pat-templates-baocao-empty.png`
  (`visual-story2/.last-run.json` = `failed`, 4 test; `changed-images.txt` = đúng 4 tên). Nguyên nhân: baseline story cũ
  (Vite) dùng padding `--space-8` (ô ~80px) trong khi sản phẩm/route (Next) dùng padding ô **8/20** (49px) — hai bundler xếp
  CSS khác nhau; `U52-b2` làm route Next thành 97px, vá CSS đưa route về **49px** đúng `7bd290d`.
- **`D-413` ① chọn (A)** (decider, TẠM CHỐT): **(1)** giữ vá CSS — `.ui-table__td` là **nguồn padding duy nhất**, sản phẩm/route
  **49px**, **0 px lệch** vs `7bd290d`; **(2)** re-baseline **hẹp đúng 4 ảnh story empty** bằng **một** lượt
  `--update-snapshots` có `-g` (`playwright.story.config.ts`, **không** route, **không** `--update` toàn bộ), cổng tay
  `D-405` ②; **(3)** ghi cùng PR: `12-bundle.md` §7, `deploy §5.1`, testplan; **(4)** bằng chứng cặp ảnh + 2 lượt sạch.
  `D-413` checker: **KET QUA: DAT (exit 0)**.
- **Bằng chứng cuối:** `--update` hẹp 4 ca exit 0 (testplan dẫn `n189d-story-update.log` = 8 passed, 23.9s); `git status`
  ảnh = **4 `M` story, 0 route**, 0 `A`/`D`; `story-pat-patterns-datatable-empty.png` **không đỏ, không đổi**; **2 lượt sạch
  liên tiếp 386/386 (14.7m · 13.7m)** exit 0; route **92/92 (8.1m)** với vá CSS; E2E **8/8**; bundle **9/9**.
- **Vì sao không phải "re-baseline cho xanh":** sản phẩm/route giữ **đúng baseline `7bd290d`** (49px, 0 route image đổi);
  CI/route baseline (92 ảnh) **không đụng**; ngưỡng `maxDiffPixelRatio 0.001`/`NguongByte`/`NganSachByte` **không đổi**;
  chỉ ảnh **story** (cổng tay, không vào CI) được đưa về đúng trạng thái sản phẩm. Đây là phạm vi hoá `D-412` ⑥(3)(4) cho
  đúng lớp ảnh story, đúng tiền lệ `D-408`/`D-409`.

## Phát hiện còn lại

| # | Mức | Vị trí | Vấn đề | Bằng chứng | Đề nghị |
|---|---|---|---|---|---|
| **F-8** | **P2** | `docs/tests/UI-52-testplan.md` §6.2 BR-10 · handover N189 · `n189d-visual-route.log:2657` vs `n189d-story-clean.log:239` | **Số p95 "16,3 ms" bị gán nhầm cho DataTable.** `16,2999…` là `[UI-50 BR-10] … mở tab HĐ mới p95 < 100 ms` (POS tab). Số DataTable thật trong N189 là **18,40 ms `pass=false`** (và `templates-crud` **29,50 ms `pass=false`**, `tatCaDat=false`), **vượt** ngưỡng **16,7** của BR-10. | Hai log gốc nêu trên; ngưỡng `NGUONG_P95_MS = 16.7` tại `specs-story/patterns.spec.ts:577`. | Sửa testplan/handover N189: ghi **18,40 ms (container, `pass=false`)**; BR-10 giữ **"chưa kết luận"** đến khi có **CI Linux 2 lượt** (`D-410` ①(2)). Không đổi ngưỡng/bỏ bước. **Cấm** tuyên bố "16,3 < 16,7 đạt". |
| **F-10** | **P2** | `410e672` + `b89821d` | **Phạm vi diff vượt ngưỡng K-04 ~600 dòng**: **1 127 dòng** code (202 tệp) do refactor barrel → entry con trên **98 tệp app**. | `git show --numstat` hai commit; 12-bundle §1.2 **liệt kê đúng** phạm vi này (39 `app` + 55 `components` + 2 `lib` + gói). | Chấp nhận vì là **refactor cơ học 1–1** đã đặc tả trước, không đổi logic; nếu tách PR nên tách commit import thuần khỏi commit lazy. Ghi để người merge biết, không chặn. |
| **F-11** | **P2** | `n189d-visual-route.log` (axe matrix) | **Axe serious 20 (matrix) / 8 (route) là nợ kế thừa** (token `color-contrast`, `DataTable scrollable-region-focusable`) — **critical 0**, `soRouteBoQua 0`, `soLuotBoQua 0`; không phát sinh mới từ `U52-b2`. | Log axe route/matrix N189; a11y đã xếp **P2** nợ kế thừa. | Giữ P2 có chủ (`ds`/`a11y`); **không** hạ ngưỡng, không dùng "CI xanh" thay kết luận a11y. Không chặn WP bundle. |
| **F-13** | **P3** | Storybook | **Story là cổng tay**, không vào CI/required check: 386 ca/207 ảnh story chạy tay (2 lượt 14.7m/13.7m) có bằng chứng nhưng **không** phải CI xanh. | `D-405` ②; testplan §6.3; `n189d-story-r1/r2`. | Giữ nguyên phạm vi; không tuyên bố "toàn bộ story được CI kiểm". |
| **F-14** | **P3** | `CostEngineService` / `ICostFeedLookup` | **Lỗi có sẵn**: không resolve `ICostFeedLookup`; API DLL **y hệt** giữa mã cũ/mới ⇒ **không** do `U52-b2`. | `artifacts/demo/BAO-CAO-DEMO.md`, `D-325`. | Chủ `be`/`ops`; không chặn WP UI. |
| **F-15** | **P3** | ảnh route `#16`/`#21` | Ảnh chuẩn route **phụ thuộc dữ liệu** (cùng 54 707/415 651 px ở cả mã cũ và mới) ⇒ không phải lỗi mã; đã **tách** khỏi hồi quy CSS bằng đối chứng cũ/mới. | F-8/F-12 dẫn số; không `--update`, không re-baseline route. | Giữ ảnh; nếu muốn ảnh tất định thì xử lý dữ liệu seed ở WP khác. |
| **F-16** | **P3** | `packages/ui/src/patterns/CommandPalette/CommandPalette.test.tsx` | BR-07 yêu cầu "`Esc` đóng + **trả focus** về trigger"; test hiện phủ mở/Esc/hotkey/lazy nhưng **không** assert `document.activeElement` sau đóng. | `CommandPalette.test.tsx:128-138,153-170`; Radix `Dialog` **không đổi**. | Thêm 1 ca assert focus-return nếu muốn đóng BR-07 đầy đủ; hiện dựa vào Radix + a11y. Không chặn. |
| **F-17** | **P3** | `artifacts/agents/n189/` | **Bằng chứng story cuối chưa bản sao trên host:** testplan dẫn log container `/work/.logs/n189d-story-r1.log`/`r2` (và `n189d-storybook-build.log`/`n189d-story-update.log`) nhưng `artifacts/agents/n189/container-logs/` chỉ có bản cũ `n189d-story-clean.log`; `host-screenshot-md5.txt` trên đĩa là **mốc trước update** (4 hash story đổi đúng tập `D-413`). | `ls`/`awk` so md5; `git status` 4 `M` story. | `ops` chép 4 log container + sinh lại `host-screenshot-md5.txt` sau update vào `artifacts/agents/n189/` để người kiểm sau tái lập được 386×2 và 236/236. Không chặn. |

## Đã đóng trong vòng này

| # | Trạng thái | Nội dung | Bằng chứng đóng |
|---|---|---|---|
| **F-9** | **ĐÃ ĐÓNG** | Module-trace thô `ok:false` do khớp chuỗi con `AspectRatio` trong `preserveAspectRatio` (`Sparkline`/`StatCard`), làm artifact BR-06 tự mâu thuẫn. | `kiem-module-firstload.mjs` đã sửa dùng regex loại `preserveAspectRatio`; sinh lại `n189d-module-trace.json` = **`ok:true`, `hits: {}`**; `n189d-dead-primitive.txt` = `DEAD_PRIMITIVES_ZERO`. |
| **F-12** | **ĐÃ ĐÓNG** | Testplan NC-UI52-2 từng mô tả ngược đối chứng ("#16/#21 pass", "#20 data drift"). | Testplan hiện đã sửa đúng: #16 **54707** / #21 **415651** y hệt old/new; #20 **294022 → 332850** do CSS. |

## Điểm trung thực (bắt buộc nêu)

1. **Số p95 trong bản tổng hợp N189 bị sai nguồn** (F-8): `16,3 ms` là POS, **không** phải DataTable; số DataTable **18,40** vượt ngưỡng trong container. Vì `D-410` ①(2) chỉ cho container làm **tham khảo**, BR-10 là **"chưa kết luận"**, không phải "đạt".
2. **Lượt story `386/386 (16.1m)` cũ không hợp lệ** (storybook build trước `U52-b2`); bằng chứng cuối là **2 lượt 386/386 sau build lại + re-baseline hẹp 4 ảnh** theo `D-413`. Không dùng lượt cũ thay bằng chứng.
3. **`D-413` không phải "re-baseline cho xanh"**: sản phẩm/route **49px = `7bd290d`**, **0 ảnh route** đổi, CI/route baseline và mọi ngưỡng **không đổi**; chỉ 4 ảnh **story** (cổng tay) được đưa về đúng trạng thái sản phẩm.
4. **Không `--update` toàn bộ, không re-baseline route**, không đổi `maxDiffPixelRatio 0.001`/`NguongByte`/`NganSachByte`.
5. **Story là cổng tay** (F-13); axe serious 20 là **nợ kế thừa** (F-11); `CostEngine` là **lỗi có sẵn** (F-14).
6. **Bằng chứng story cuối + md5 sau update nằm trong container**, host chưa có bản sao (F-17) — cần chép để tái lập.

## Kết luận vòng `U52-b3` (sau `D-413`)

- **P1 hiện tại = 0.** P1 duy nhất của hàng (`empty-state 97px vs 49px`) **đã phát hiện và vá**, sản phẩm/route **0 px lệch** vs `7bd290d`; `D-413` chỉ mở quyền re-baseline **hẹp 4 ảnh story empty** (cổng tay), route/CI **không đổi**.
- **`BUNDLE-BR-01…09, BR-11` đạt bằng số Linux thật**; **BR-08/BR-11 không kích hoạt đúng điều kiện**; **BR-10 chưa kết luận** (DataTable 18,40 ms trong container, chờ CI Linux), **BR-12 đạt một phần** (thiếu tên chunk/run id CI).
- **D1–D8 đạt**, đặc biệt **D8 ngân sách giờ ĐẠT 9/9** (trước là N/A).
- 8 phát hiện còn lại: **3 P2** (F-8 p95 sai nguồn, F-10 phạm vi >600 dòng có kiểm soát, F-11 axe serious nợ kế thừa) + **5 P3** (F-13…F-17); **không** chạm tiền/tồn/quyền/idempotency ⇒ **không chặn merge**.

**VERDICT: PASS**

---

## Lịch sử — vòng `U52-3` (N184/N185, 04/12/2026): CI Linux + 236 ảnh chuẩn

> Giữ nguyên kết luận vòng trước; nay chỉ còn giá trị lịch sử (hàng `U52-b1…b3` đã thay phạm vi đo). Verdict vòng này: PASS
> (P1 = 0; 2 P2 tài liệu F-1/F-2; 5 P3 F-3…F-7).

- **Nhánh** `feat/ui-wp52-ci-linux`, base `f486072`, head `58ebc92` (N184). **Diff** 181 tệp: 163 PNG + 18 tệp văn bản/tool;
  delta mã + tool ~275 dòng (trong K-04). **SRS:** `docs/ui/11-ci-linux.md` BR-01…BR-15.
- **Đã kiểm:** 236 PNG (29 non-story + 207 story), **163 `M` / 0 `A` / 0 `D`** (73 byte-identical, §7.3 cho phép); config/phép đo
  (`1440×900`, `maxDiffPixelRatio 0.001`, `dsf 1`, `vi-VN`, `Asia/Ho_Chi_Minh`) **0 diff**; 2 hunk test-only `D-408`/`D-409`
  trong `01-tinh.spec.ts` (+6 dòng, 0 `test.skip`); axe `critical=0`, `soRouteBoQua=0`; negative control `NC-UI52-1`
  **đỏ (900→901) → xanh** thật; E2E lượt 2 **8/8** trên DB sạch.
- **Phát hiện lịch sử:** F-1 (P2, BR-07/08 ghi "236 dòng `M`" không khả đạt — đúng là 163 `M` + 73 trùng byte) · F-2 (P2, BR-11/12
  còn kế hoạch 13 PR xếp chồng, mâu thuẫn `D-407` một PR gộp) · F-3 (P3, mount Docker socket thiếu cảnh báo) · F-4 (P3,
  `DROP DATABASE` theo tham số) · F-5 (P3, Dockerfile tải Node/docker không checksum) · F-6 (P3, `D-409` override test-only
  che nợ CSS `<select>`) · F-7 (P3, a11y ghi chú marker cũ).
- **Trung thực:** story là cổng tay; axe serious là nợ kế thừa; ca E2E ⑥ flaky có sẵn (lượt 1 = 7/8); `D-409` là override
  test-only có điều kiện gỡ; CI Linux lần đầu `U52-n1` là phép thử chấp nhận.

---

## N191 / U52-b4 — review (D-414)

- **Phiên:** `N191` · **hàng:** `U52-b4` · **chuỗi:** `ui-2` · **nhánh:** `feat/ui-wp52-ci-linux` · **base** `9864236` · **head** `HEAD` (`dc90bb4`).
- **Diff (cây sạch):** `git diff 9864236..HEAD` = **14 tệp, +492 / −68** (delta **560** dòng, trừ migration **0** — trong K-04 ~600).
  Không có PNG/ảnh baseline, không `modules/**`, `src/**`, `schema.d.ts`, `pnpm-lock.yaml`, `ci.yml`, `e2e/visual/__screenshots__/**`.
- **Quyết định áp:** **`D-414`** (người chốt, 05/12/2026) — đổi `BR-08` từ *p95 ≤ 16,7 ms* sang **median ≤ 16,7 ms VÀ max ≤ 25 ms**;
  p95 in để theo dõi, **không chặn**; thêm `U52-b4` (tiêu chí + E2E ⑥ + seed chạy lại được). Căn cứ CI Linux run `47436595759`.
  `D-410` ①(2): số Docker Desktop **không thẩm quyền** cho perf; `D-335`: Windows bỏ đo.
- **Tài liệu (hợp đồng):** `docs/ui/05-bang-loc.md` BR-08 · `docs/ui/12-bundle.md` BR-10/§8 · `docs/tests/UI-52-testplan.md` §7 ·
  `docs/ops/UI-52-deploy.md` §11; `.claude/skills/nextjs-admin-rules` F5.

### Phạm vi tệp (đúng vùng vai)

| Vai | Tệp | Ghi chú |
|---|---|---|
| `fe` | `apps/admin-web/components/order/OrderActions.tsx` (+33) | workaround React issue 37805 |
| `qa` | `e2e/visual/specs-story/patterns.spec.ts`, `e2e/support/don-hang.ts`, `e2e/tests/06-doi-trang-thai-don.spec.ts`, `e2e/visual/support/fixtures.ts`, `docs/tests/UI-52-testplan.md` | median/max + seed uniquifier |
| `ops` | `tools/kiem-hieu-nang-datatable.ps1`, `tools/kiem-tat-ca.ps1`, `tools/test-cong-kiem.ps1`, `docs/ops/UI-52-deploy.md` | cổng + P1–P7 |
| `ux` | `docs/ui/05-bang-loc.md`, `docs/ui/12-bundle.md` | BR-08/BR-10 |
| ORCH | `agents/state/phien-ui-2.json`, `docs/agents/bang-phien-ui-2.md` | state/handover |

### Đã kiểm (theo yêu cầu)

| Nhóm | Kết quả | Bằng chứng |
|---|---|---|
| **D-414 · harness** | **ĐẠT** | `patterns.spec.ts:579-581` `NGUONG_MEDIAN_MS=16.7`/`NGUONG_MAX_MS=25`; `:644-646` `pass = median<=16.7 && max<=25` tính từ **cùng giá trị đã `toFixed(2)`** ghi báo cáo; `:662-663` log in cả p95 nhưng **p95 không quyết định**; `:830-845` báo cáo có `nguongMedianMs`/`nguongMaxMs`/`nguongP95Ms` (p95 theo dõi) + `tatCaDat = perfResults.every(r => r.pass)`. |
| **D-414 · công cụ** | **ĐẠT** | `kiem-hieu-nang-datatable.ps1:51-99` hàm thuần `DanhGia-BaoCaoPerf` dùng **chung** cho đường chạy thật + `-ChiDocBaoCao`; `$dat = !NaN(median) && !NaN(max) && median<=NguongMedianMs && max<=NguongMaxMs` (fail-closed khi thiếu field); vẫn đòi `tatCaDat===true` (nhất quán, fail-closed); `:35-36` mặc định 16,7/25. `kiem-tat-ca.ps1` gọi **không** truyền ngưỡng khác. |
| **Không nới/bỏ bước** | **ĐẠT** | Kịch bản giữ nguyên: viewport `1440×900` (`:585`), warm-up 30 frame, cửa sổ ≥ 2000 ms, cuộn `.ui-datatable__scroll`, `frames>30`, `VIRTUAL_IDS` = 2 story `1000Rows` (`:397-400`). Không `test.skip/fixme/only` mới; `expect` timeout `15_000` trong `playwright.config.ts:34` **không đổi**. |
| **Negative control P1–P7** | **ĐẠT (đọc)** | `test-cong-kiem.ps1:521-629` nhóm "1c-3": P1 16,6/16,7·24,9/25,0⇒0; **P2 max 26⇒1**; **P3 median 16,8⇒1**; **P4 p95 18,7+median/max đạt⇒0**; P5 `tatCaDat=false`⇒1; P6 `-NguongMaxMs 30`⇒0; P7 thiếu tệp⇒2. Testplan §7.2 ghi đã chạy `-ChiKiemMoc` = P1–P7 PASS 7/7 (đỏ→xanh). |
| **E2E ⑥ workaround** | **ĐẠT** | `OrderActions.tsx:71-101` comment nêu triệu chứng/trace + React issue 37805; 2 timer 1 s/2,5 s kích re-render lành tính; `useEffect` cleanup xoá timer khi unmount; chỉ gọi ở nhánh `res.ok` sau `router.refresh()` (`:163-164`). **Không** đổi toast/endpoint/payload/single-flight `dangChay`/`data-testid`/URL. |
| **E2E ⑥ spec** | **ĐẠT** | `06-doi-trang-thai-don.spec.ts` chỉ thêm `runIdDon = runId.slice(0,11)+6hex` (17); **không** nới wait 15 s, không skip/fixme; vẫn khẳng định qua API `fulfillmentStatus=9` + `history totalCount=1` (`:44-56`). |
| **Seed duy nhất + độ dài cột** | **ĐẠT** | `don-hang.ts:32-46`: `number=E2E-DH-${runId}`, `checkoutIdempotencyKey=concurrencyStamp=e2e-${runId}`, guard Number≤64 / ConcurrencyStamp≤40 / CheckoutIdempotencyKey≤128. Đối chiếu thật: `Number` `HasMaxLength(64)` (`SalesDbContextModelCreatingExtensions.cs:18`), `CheckoutIdempotencyKey` `HasMaxLength(128)` (`:23`), `ConcurrencyStamp` `character varying(40)` (migration `20261009070214_Initial.cs`). E2E ⑥ `number`=7+17=**24**; fixture `runId-nhan`=26 ⇒ `number`=**33** (`fixtures.ts:76,94`). Retry đổi 6 hex/8 hex ⇒ không trùng **hai** unique index `IX_OrdOrders_TenantId_Number` (`:40`) và `IX_OrdOrders_TenantId_CheckoutIdempotencyKey` (`:28-31`). |
| **Bất biến/bảo mật** | **ĐẠT** | 0 đụng `modules/**`, `src/**`, `schema.d.ts`, `pnpm-lock.yaml`, ảnh baseline, `.github/**`; 0 gói/0 migration; token vẫn server-side (workaround chỉ thêm state/timer client). |
| **Tài liệu khớp code** | **ĐẠT** | BR-08 (05-bang-loc) và BR-10 (12-bundle) mô tả đúng median/max + p95 theo dõi; deploy §11.1–§11.5 khớp lệnh/tham số/đường lùi; testplan §7 khớp harness + seed + P1–P7. |

### Bằng chứng đã đo (đọc — không chạy lại nặng)

- Container Linux `u52-sinh-anh`: gate 1–15 xanh; **bước 16 trên máy rảnh exit 0** (median 16,70/16,60 · max 23,60/21,00 · p95 17,20/18,50 ⇒ median/max đạt, p95 không chặn đúng D-414).
- E2E **8/8 hai lượt liền** (fresh DB mỗi lượt, exit 0); visual route **92/92**, **236/236 PNG byte-identical** (0 lệch, không `--update`); seed-retry diagnostic **1 passed**.
- **CI Linux run `47436595759` là số thẩm quyền:** `patterns-datatable--rows-1000` p95 17,20 · median 16,70 · max 22,70; `templates-crud-danhsach--rows-1000` p95 18,70 · median 16,60 · max 21,20 ⇒ **median ≤ 16,7 và max ≤ 25** đạt.
- **Trung thực:** lượt `-DayDu` trên Docker Desktop từng có outlier **max 169,7/34,9 ms** (máy bận) ⇒ cổng sẽ đỏ. D-410 nói perf container **không thẩm quyền**; **không** coi là xanh, **không** nới ngưỡng. Chỉ số CI Linux (máy rảnh) và container rảnh được dùng.
- **Đối chứng duy nhất tôi chạy trong vai:** `git diff --exit-code 9864236..HEAD -- pnpm-lock.yaml` = **exit 0**; `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` **rỗng**; `git diff --name-only ... modules src packages/api-client/schema.d.ts .github e2e/visual/__screenshots__` **rỗng**. Không chạy lại Playwright/axe/perf (theo phạm vi vai).

### Phát hiện (P1 = 0)

| # | Mức | Vị trí | Vấn đề | Bằng chứng | Đề nghị |
|---|---|---|---|---|---|
| **N191-P2-1** | **P2** | `patterns.spec.ts:646` · `kiem-hieu-nang-datatable.ps1:76-77` | Cổng `max ≤ 25` dựa trên **một khung dài nhất** ⇒ rất nhạy nhiễu máy (một GC/scheduler spike là đỏ dù median hoàn hảo). Bằng chứng: lượt Docker Desktop bận có max 169,7/34,9 ms (median vẫn đạt) ⇒ cổng đỏ. | Bảng "Bằng chứng đã đo" trên; D-414 ② chấp nhận tiêu chí max = "giật thật". | **Không** nới ngưỡng. Luôn lấy **CI Linux máy rảnh** làm thẩm quyền (D-410); nếu CI flaky, ghi nhận 2 lượt + mở câu hỏi cho người, **không** dùng số máy bận để merge. |
| **N191-P3-1** | **P3** | `OrderActions.tsx:95-101,164` | Workaround hẹn 2 re-render ở 1 s/2,5 s **mỗi lần** mutation thành công, kể cả khi transition commit bình thường ⇒ 2 re-render thừa (vô hại) sau mỗi thao tác. | Code + comment "xoá state/2 timer khi React issue 37805 được vá". | Giữ (đã có điều kiện gỡ); khi nâng Next/React kiểm lại và gỡ. |
| **N191-P3-2** | **P3** | `docs/tests/UI-52-testplan.md` §6.2 (dòng `BUNDLE-BR-10`) | Bản lịch sử N189 vẫn ghi "ngưỡng giữ **16,7 ms**" (p95), dù §7 đã thay bằng median/max; người đọc nhanh có thể tưởng còn hiệu lực. | Dòng §6.2 vs §7.1 (D-414). | Thêm câu trỏ "đã bị §7/D-414 thay" ở §6.2 để khỏi đọc nhầm; **không** sửa số lịch sử. |
| **N191-P3-3** | **P3** | `agents/state/phien-ui-2.json:10` | `capNhat` **lùi thời gian** 07:40 → 07:26:13 (cùng ngày) — ngược thứ tự thời gian của state. | `git diff 9864236..HEAD -- agents/state/phien-ui-2.json`. | ORCH kiểm lại giá trị `capNhat`/`batDau`; không ảnh hưởng mã. |

`graph: mcp__gitnexus__context OrderActions (file_path=apps/admin-web/components/order/OrderActions.tsx)` → symbol `Function:...OrderActions` (32–287), incoming **duy nhất** `OrderDetailPage` (`app/[business]/order/manage/[id]/page.tsx`); outgoing `goi` + `sortTransitions` ⇒ workaround chỉ chạy trong component này, blast radius gói gọn màn chi tiết đơn. `graph: mcp__codegraph__codegraph_explore "OrderActions nhipChoRefreshCommit router.refresh setNhipRefresh useEffect useRef"` → flow `OrderActions → goi → nhipChoRefreshCommit`, 1 caller cho `nhipChoRefreshCommit`, không có test trong 3 hop ⇒ không đổi hợp đồng ngoài.

### Kết luận N191 / U52-b4

- **D-414 đúng ở cả hai đầu** (harness + công cụ): median≤16,7 **và** max≤25, p95 chỉ in; `tatCaDat` nhất quán; **không** nới 16,7/25, không bỏ bước, không đổi kịch bản cuộn/1000 dòng/viewport/warm-up. **P1–P7** là negative control thật (max 26⇒1, median 16,8⇒1, p95 18,7⇒0, thiếu tệp⇒2).
- **E2E ⑥:** workaround React 37805 có chứng cứ trace + comment + dọn timer, **không** đổi toast/endpoint/payload/single-flight/data-testid/URL; spec **không** nới 15 s, không `skip/fixme`, vẫn kiểm qua API `fulfillmentStatus=9` + `history totalCount=1`.
- **Seed:** bỏ hậu tố nội bộ, `number`/`CheckoutIdempotencyKey`/`ConcurrencyStamp` suy từ `runId` caller; guard độ dài khớp cột thật (**64/128/40**); E2E 24, fixture 33; retry không trùng hai unique index.
- **Bất biến/bảo mật:** 0 đụng `modules/**`, `src/**`, schema, lock, `ci.yml`, ảnh baseline; 0 gói/migration; token server-side. **Docs khớp code**.
- **K-04:** 560 dòng (trừ migration 0) — trong ngưỡng ~600.
- **P1 = 0**; còn **1 P2** (N191-P2-1: max đơn khung nhạy nhiễu máy — không chặn, đã có quy ước thẩm quyền CI Linux) + **3 P3** (workaround re-render thừa, trỏ lịch sử testplan, state timestamp). Không chạm tiền/tồn/quyền/idempotency ⇒ không chặn merge.

**VERDICT: PASS**

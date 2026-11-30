# Testplan `UI-45` — 14 pattern dữ liệu + 2 mẫu trang `packages/ui`: BR, ảnh, axe, pixel, màn hẹp

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/05-bang-loc.md` — §1.4 **BR-01…BR-34**, §3.1–§3.16 (giải phẫu), §4.1 (ma trận bàn phím),
  §4.3 (màn hẹp), §4.5 (vai trò bảng), §5 (nhãn), §6 (API), §7 (danh sách ảnh). Kèm `docs/ui/01-kien-truc-ui.md` §6 (harness),
  `D-344`/`D-352`/`D-353`/`D-354`/`D-356`/`D-359`.
- **Nhánh:** `feat/ui-wp45-bang-loc` · **Phiên:** `N147` · hàng `U45-3` (`loai=ui`, chuỗi `ui-1`). Trước: `U45-2` (`N145`) + `U45-2b` (`N146`).
- **Phạm vi lượt này (turn 1):** harness Playwright STORY cho **46 story chuẩn §7** (ảnh + axe sáng/tối + pixel thật + màn hẹp
  1024) + draft testplan. **Perf 60fps / ngân sách bundle / negative control để lượt 2.**
- **Bằng chứng máy (đo phiên này, `N147`, 01/12/2026):**
  `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` (**96 ca**) · `.run/axe-story-patterns-summary.json` ·
  `.run/pixel-story-patterns-summary.json` (gitignore) · **46** ảnh `__screenshots__/story-pat-*.png` (mới) ·
  `pnpm --filter @ecommerce/ui test` = **487/487** (58 tệp) · `pnpm --filter @ecommerce/ui build-storybook` = **exit 0**.

> **Phạm vi tầng (K-06):** `WP-45` là **thư viện UI** (`packages/ui`) — **0** domain rule, **0** app service, **0** endpoint,
> **0** DTO/OpenAPI. Tầng **Domain / Application / API 200·401·403** **không áp dụng**. Tầng được đo: **Vitest + jest-axe**
> (`packages/ui`, 487 ca) · **Playwright story** (`patterns.spec.ts`, 96 ca: 46 ảnh + 92 lượt axe + 2 pixel + 2 narrow) ·
> **script** (`find`/`rg` cho BR-01/25/26/27/32/33) · **git** (BR-27/34).

## 1. Phủ BR

- **Tổng BR: 34** (`BR-01…BR-34`) · có ≥ 1 bằng chứng thật: **34** · ✅ đo trực tiếp: **29** · 🟡 nợ ghi rõ: **5**
  (BR-05 · BR-08 · BR-18 · BR-29 · BR-33).
- Quy ước ảnh: `story-pat-<story id với "--" → "-">.png` (vd `patterns-datatable--rows-20` → `story-pat-patterns-datatable-rows-20.png`);
  khác tiền tố `story-prim-*` (`UI-44`) và `story-*` (Tokens).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01 (14 thành phần + 2 mẫu, 13 thư mục)** | `find packages/ui/src/patterns -mindepth 1 -maxdepth 1 -type d \| wc -l` = **13**; 14/14 tên export có trong `packages/ui/src/index.ts` (DataTable…TreeSelect); 2 story mẫu `packages/ui/stories/Templates/{CRUD/DanhSach,ChiTiet}.stories.tsx`; mỗi thư mục có ≥ 1 `*.stories.tsx` + ≥ 1 `*.test.tsx` (TreeView 2/2) | script | ✅ |
| **BR-02 (sort + `aria-sort`)** | `DataTable.test.tsx` "sorts one column at a time and marks only the active header" · "never renders a sort button for a non-sortable column"; story `patterns-datatable--default` + `story-pat-patterns-datatable-default.png`; axe 2 theme | Vitest + story + axe | ✅ |
| **BR-03 (chọn dòng)** | `DataTable.test.tsx` "selects rows, mixes the header state and clears on a new filter key" · "keeps select-all-matching off by default and emits allMatching when allowed"; story `--selected` + ảnh; axe | Vitest + story + axe | ✅ |
| **BR-04 (ẩn/hiện + nhớ cột)** | `DataTable.test.tsx` "restores visible columns from storage, drops unknown keys and writes back" · "ignores malformed or wrong-typed stored columns and keeps defaults" · "never hides every column when storage holds an empty list"; `ColumnChooser.test.tsx` "never allows hiding the last visible column" · "disables pinned columns and explains why" | Vitest | ✅ |
| **BR-05 (cột cố định)** | `DataTable.test.tsx` "pins at most two left and one right column"; story `patterns-datatable--pinned` + ảnh; axe. **Nợ:** chưa có ca Playwright cuộn `scrollLeft` rồi đo `boundingBox().x` ô ghim (SRS yêu cầu) | Vitest + story + axe | 🟡 |
| **BR-06 (dòng tổng)** | `DataTable.test.tsx` "renders a page-scope summary row and hides it for empty, loading and error"; ảnh `DataTable/Default`, `Rows20` có `<tfoot>` | Vitest + story | ✅ |
| **BR-07 (mật độ)** | Playwright real-browser (Chromium, không jsdom): cao dòng **52** (Default) / **40** (Compact); padding ô **8 dọc / 20 ngang** ở cả hai — `.run/pixel-story-patterns-summary.json`; `DataTable.test.tsx` "applies density without changing cell padding" | Playwright pixel + Vitest | ✅ |
| **BR-08 (virtual ≥ 200)** | Playwright: `aria-rowcount` = **1001** (1000 dòng + header); mọi `tr` dữ liệu render có `aria-rowindex` số, dòng đầu = **2**, liên tiếp 1-based. Vitest "enables virtualisation only at the threshold". **Nợ/perf:** đo được **1000** dòng render (không có cửa sổ ảo hoá/dòng đệm) trong harness story; 60 fps p95 ≤ 16,7 ms để lượt 2 | Playwright pixel + Vitest | 🟡 |
| **BR-09 (ba trạng thái)** | `DataTable.test.tsx` "renders loading, empty, filtered-empty and error distinctly"; ảnh `--loading/--empty/--empty-filtered/--error`; axe 2 theme mỗi story | Vitest + story + axe | ✅ |
| **BR-10 (Pagination 20/50/100)** | `Pagination.test.tsx` "shows the 1–20 / 158 range and a real disabled prev button on page 1" · "renders 0 / 0 with both buttons disabled when there is no data" · "emits page size 50 from the 20/50/100 select"; ảnh `patterns-pagination--default` | Vitest + story | ✅ |
| **BR-11 (FilterBar)** | `FilterBar.test.tsx` "submits once on Enter with the pending value and never on typing" · "submits the pending value from the Lọc button" · "renders the no-JS form fallback with method and action"; ảnh `--default` | Vitest + story | ✅ |
| **BR-12 (lưu bộ lọc)** | `FilterBar.test.tsx` "saves the current pending filters via the naming Dialog" · "applies and deletes caller-provided saved filters" · "asks for confirmation before overwriting a same-named filter" · "closes the naming Dialog with Escape"; ảnh `--saved-filters`; axe | Vitest + story + axe | ✅ |
| **BR-13 (PageHeader + PageTabs)** | `PageHeader.test.tsx` "renders the breadcrumb with exactly one aria-current on the last entry"; `PageTabs.test.tsx` "renders navigation links with exactly one aria-current on the active item" · "keeps a zero-count badge rendered and skips the badge when count is undefined"; ảnh `pageheader--default`, `pagetabs--badges` | Vitest + story | ✅ |
| **BR-14 (BulkActionBar)** | `BulkActionBar.test.tsx` "renders nothing when selectedCount is zero" · "clears the selection on Escape while the bar has focus" · "fires a synchronous action only once on a double click (F7)" · "renders the three result groups as separate items"; ảnh `--default/--running/--result`; axe | Vitest + story + axe | ✅ |
| **BR-15 (ColumnChooser)** | `ColumnChooser.test.tsx` "opens a popover from an IconButton named by labels.title" · "closes on Escape and returns focus to the trigger" · "shows the search field only when there are more than 10 columns"; ảnh `--default`; axe | Vitest + story + axe | ✅ |
| **BR-16 (DataTable grouped)** | `DataTable.test.tsx` "renders one tbody per group with a rowgroup header and no header checkbox" · "collapses a group and keeps the tfoot total for every row"; ảnh `--grouped`; axe 2 theme | Vitest + story + axe | ✅ |
| **BR-17 (EditableGrid)** | `EditableGrid.test.tsx` "labels every editable cell with column and row" · "moves Enter down the same column and adds a row on the last line" · "tabs through cells in DOM order" · "restores the cell value on Escape" · "marks an invalid cell with aria-invalid and an error message" · "renders display text and no inputs in read-only mode"; ảnh `--default/--read-only/--invalid` | Vitest + story | ✅ |
| **BR-18 (DetailLayout)** | `DetailLayout.test.tsx` "keeps main before rail in DOM order and marks the sticky rail" · "exposes the rail width as a CSS custom property"; ảnh `--default/--narrow`; 1024×800 `Templates/ChiTiet DonHang` không tràn ngang body. **Nợ:** chưa đo `boundingBox().width` rail = 320 ở 1280/1440 | Vitest + story + Playwright | 🟡 |
| **BR-19 (StatCard)** | `StatCard.test.tsx` "stays a plain card without href" · "makes the whole card one link when href is set" · "renders the delta with an arrow, a sign and a word" · "hides the sparkline from assistive tech and duplicates the numbers" · "keeps a fixed-size skeleton while loading"; ảnh `--default/--delta/--sparkline/--loading` | Vitest + story | ✅ |
| **BR-20 (ExportButton CSV)** | `ExportButton.test.tsx` "builds a BOM + header + body file with a trailing CRLF" · "joins cells with semicolons and CRLF" · "quotes every cell and doubles embedded quotes" · "is disabled with an explanation when there is nothing to export" · "shows loading/aria-busy and ignores a second click"; ảnh `--default` | Vitest + story | ✅ |
| **BR-21 (Timeline)** | `Timeline.test.tsx` "renders a semantic ordered list with machine-readable times" · "shows the tone as an icon plus a word, not colour alone" · "shows three skeleton entries and a status while loading" · "announces an error and retries"; ảnh `--default/--empty/--error` | Vitest + story | ✅ |
| **BR-22 (TreeView/TreeSelect)** | `TreeView.test.tsx` "moves with ArrowUp/ArrowDown/Home/End" · "opens and enters with ArrowRight, closes and returns with ArrowLeft" · "opens every sibling with *" · "jumps by typed letters" · "toggles multiple selection with Space and removes with Ctrl+Space" · "uses aria-checked instead of aria-selected when checkable"; `TreeSelect.test.tsx` "shows the placeholder, selects in the popover and applies on Xong" · "closes on Escape and returns focus to the trigger"; ảnh 3 story | Vitest + story | ✅ |
| **BR-23 (Templates/CRUD/DanhSach)** | `packages/ui/src/templates/DanhSach.test.tsx` "PageHeader → PageTabs → FilterBar → toolbar (Pagination) → BulkActionBar → DataTable → Pagination đáy" · "có ExportButton + nút chính Thêm mới và dòng tổng" · "chọn dòng ⇒ BulkActionBar hiện; 20Rows chọn sẵn 2 dòng" + 2 ca axe; ảnh 6 story (`20Rows/1000Rows/Loading/Empty/EmptyFiltered/Error`) | Vitest + story + axe | ✅ |
| **BR-24 (Templates/ChiTiet)** | `packages/ui/src/templates/ChiTiet.test.tsx` "tab động theo trạng thái — ${tabs} tab" · "có Breadcrumb, DetailLayout (main + rail) và Timeline ở rail" + 2 ca axe; ảnh 4 story (`DonHang/PhieuKho/Loading/Error`) | Vitest + story + axe | ✅ |
| **BR-25 (i18n — 0 chuỗi vi, 0 next-intl)** | `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/patterns -g '*.tsx' -g '*.ts' -g '!*.stories.tsx' -g '!*.test.tsx' -g '!*.test.ts'` = **0**; `rg 'next-intl\|useTranslations\|useLocale' packages/ui/src/patterns` = **0** | script | ✅ |
| **BR-26 (chỉ token; 0 hex/rgb)** | `grep -REn '#[0-9a-fA-F]{3,8}\|rgba?\(' packages/ui/src/patterns \| wc -l` = **0**; `grep -R "var(--nh-" …` = **0**; alias legacy cấm (var `--primary`/`--primary-hover`/`--success-hover`/`--bg-*`/`--sidebar-*`/`--topbar-bg`) = **0** (2 lần `--primary-soft` là token ngữ nghĩa được phép) | script | ✅ |
| **BR-27 (không đổi route/API/gói)** | WP-45 range `546b6c1^..HEAD` (U45-1…U45-2b): `git log --oneline e379b2b^..HEAD -- apps/admin-web` **rỗng**; `rg 'next/\|nuqs\|@ecommerce/api-client\|from "@/' packages/ui/src/patterns` chỉ 2 **comment** (`PageTabs.tsx:11,42`), 0 import thật; 0 tệp `packages/api-client/schema.d.ts`/`messages/**` trong range | git + script | ✅ |
| **BR-28 (story + test + axe)** | **46/46** story §7 render + chụp; `pnpm --filter @ecommerce/ui build-storybook` = **exit 0**; Vitest **487/487** (58 tệp, tăng từ 328 nền `UI-44`); axe **92 lượt** (46 story × 2 theme): **critical 0 · serious 0** · moderate 202 · minor 0 (`.run/axe-story-patterns-summary.json`) | story + Vitest + axe | ✅ |
| **BR-29 (ngân sách, virtual tải muộn)** | `DataTable.tsx:59` `const DataTableVirtualBody = lazy(() => import("./DataTableVirtual"))` (mã ảo hoá tách chunk); **chưa đo** kích thước chunk/gzip + ngân sách 200 KB — **lượt 2** | source | 🟡 |
| **BR-30 (AA sáng + tối; compact)** | axe 2 theme: **`color-contrast` = 0** ở 92 lượt (serious/critical 0); moderate còn lại chỉ là rule harness `landmark-one-main` (72 node) · `page-has-heading-one` (70) · `region` (256) — Storybook canvas thiếu `<main>/<h1>/landmark`, không phải nội dung pattern; `DataTable.test.tsx` "applies density without changing cell padding" | axe + Vitest | ✅ |
| **BR-31 (màn hẹp 1024)** | Playwright 1024×800: `Templates/CRUD/DanhSach 20Rows` body `scrollWidth 1024 = clientWidth 1024`; `Templates/ChiTiet DonHang` **1024 = 1024**; `documentElement` cũng **1024 = 1024** (`.run/pixel-story-patterns-summary.json`) | Playwright | ✅ |
| **BR-32 (quyền: ẩn ≠ kiểm)** | `rg 'permission\|requirePermission\|\bCan\b' packages/ui/src/patterns` = **0**; pattern không đọc danh sách quyền. Đối chiếu `rev` để lượt sau | script | ✅ |
| **BR-33 (hợp đồng state; không đọc URL)** | `rg 'nuqs\|next/navigation' packages/ui/src/patterns` = **0**; pattern nhận prop lẻ + callback (kiểm qua Vitest controlled của DataTable/Pagination/FilterBar/PageTabs). Hành vi URL (`?page`, `?sort`, reset `page=1`) thuộc **WP-47** — chưa có route để chạy Playwright | script | 🟡 |
| **BR-34 (ảnh)** | Route `apps/admin-web`: **0** ảnh đổi/`??` (`git status --porcelain apps/admin-web/e2e/visual/__screenshots__ \| grep -v 'story-pat-'` = 0); story **mới đúng 46** ảnh `story-pat-*` khớp danh sách §7; không ảnh ngoài danh sách | git + story | ✅ |

## 2. Ảnh (BR-34)

- **46 ảnh MỚI** `apps/admin-web/e2e/visual/__screenshots__/story-pat-*.png` — đúng **46 story chuẩn §7** (11 DataTable +
  1 Pagination + 2 FilterBar + 1 PageHeader + 1 PageTabs + 3 BulkActionBar + 1 ColumnChooser + 3 EditableGrid + 2 DetailLayout +
  4 StatCard + 1 ExportButton + 3 Timeline + 2 TreeView + 1 TreeSelect + 6 DanhSach + 4 ChiTiet).
- **Route: 0 ảnh đổi** (WP-45 không chuyển màn) — `git status` xác nhận không file ảnh route nào `M`/`??` trong phiên.
- **Chạy:** `pnpm --filter @ecommerce/ui build-storybook` (exit 0) → `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts patterns --update-snapshots`
  = **96/96 passed** → chạy lại **không** `--update` = **96/96 passed** (tất định). Ảnh 1000Rows tinh chỉnh chờ
  `tbody.ui-datatable__virtual-body` trước khi chụp để tránh chụp Suspense fallback.
- Sinh trên **Windows** — CI Linux phải tái sinh cả bộ (font Inter fallback) như `UI-44`.
- Ảnh câu hỏi cần người xem: không có. Khác biệt ngoài danh sách §7 ⇒ **đỏ** theo BR-34.

## 3. axe real-browser 2 theme (BR-28/BR-30)

Đo `.run/axe-story-patterns-summary.json` (axe-core 4.14.1), **46 story × 2 theme = 92 lượt quét**:

| Mức | Số vi phạm |
|---|---|
| critical | **0** |
| serious | **0** |
| moderate | 202 |
| minor | 0 |

- **`color-contrast` = 0** ở cả sáng và tối (không nằm trong bộ rule có vi phạm).
- 202 moderate đến từ **3 rule best-practice của harness Storybook**: `landmark-one-main` (72 node) ·
  `page-has-heading-one` (70) · `region` (256) — story đơn không có `<main>`/`<h1>`/landmark đầy đủ. **Không phải nội dung
  pattern**, không sửa mã sản phẩm (Q7); `a11y`/`rev` đối chiếu lượt sau.
- Render layer `[data-theme="light"|"dark"]` ép trên `<html>`; portal kế thừa token đúng theme.

## 4. Pixel thật + màn hẹp (BR-07/BR-08/BR-18/BR-31)

Đo `.run/pixel-story-patterns-summary.json` (Playwright Chromium, `boundingBox` + `getComputedStyle` real-browser):

| Phép đo | Kết quả |
|---|---|
| Cao dòng `DataTable/Default` (comfortable) | **52 px** (= `--row-h`) ✅ |
| Cao dòng `DataTable/Compact` | **40 px** ✅ |
| Padding ô comfortable | **8 px dọc / 20 px ngang** ✅ |
| Padding ô compact | **8 px dọc / 20 px ngang** (giữ nguyên) ✅ |
| `DataTable/1000Rows` | `aria-rowcount` = **1001** (1000 + header); dòng dầu `aria-rowindex` = **2**; 1000/1000 dòng render có rowindex liên tiếp ✅ |
| Cửa sổ ảo hoá | **1000/1000** dòng render — `.ui-datatable__scroll` trong story không bị giới hạn chiều cao ⇒ virtualizer thấy `clientHeight` = toàn bảng 🟡 (xem §5/open question) |
| `Templates/CRUD/DanhSach 20Rows` @1024×800 | body **1024 = 1024**, documentElement **1024 = 1024** ✅ |
| `Templates/ChiTiet DonHang` @1024×800 | body **1024 = 1024**, documentElement **1024 = 1024** ✅ |

**Nợ pixel chưa làm (lượt 2):** cột ghim đứng yên khi cuộn ngang (BR-05); rail `DetailLayout` = 320 px ở 1280/1440 (BR-18);
60 fps p95 ≤ 16,7 ms cho 1000 dòng (BR-08).

## 5. Perf 60fps + ngân sách bundle — **để trống, điền lượt 2**

- BR-08: đo `requestAnimationFrame` p95 ≤ 16,7 ms khi cuộn 1000 dòng.
- BR-29: chunk `DataTable`/chunk ảo hoá (gzip) + trang danh sách 20 dòng < 200 KB gzip.
- **Quan sát chuyển lượt 2:** harness story hiện render đủ 1000 dòng trong `tbody.ui-datatable__virtual-body`, không có
  `<tr aria-hidden="true">` đệm. Nguyên nhân: `TableContainer` (`.ui-datatable__scroll`) không có `max-height`/`overflow-y`
  nên virtualizer coi chiều cao cuộn = toàn bộ bảng. Cần `ds`/`arch` chốt cách giới hạn chiều cao (container hay caller) trước
  khi đo fps — **không** sửa mã sản phẩm trong lượt QA này.

## 6. Negative control — **để trống, điền lượt 2**

Chưa chạy `tools/agents/negative-control.ps1` trong lượt 1 (theo phân công). Lượt 2 bắt buộc đỏ→xanh cho các nhóm luật quan trọng
của WP-45 (gợi ý): trạng thái/sort (`aria-sort` — BR-02), chống bấm lặp export/bulk (`aria-busy` + một lần gọi — BR-14/BR-20),
ẩn cột không cho ẩn hết (BR-04), CSV BOM/`;`/CRLF (BR-20), `aria-rowindex` ảo hoá (BR-08). Mỗi đột biến phải làm `patterns.spec.ts`
hoặc Vitest **đỏ** rồi khôi phục **xanh**, kèm `git diff` xác nhận tệp sản phẩm về nguyên trạng.

## 7. Số ca, lệnh chạy & tệp thay đổi

| # | Việc | Lệnh | Kết quả |
|---|---|---|---|
| 1 | Unit UI | `pnpm --filter @ecommerce/ui test` | **487/487 passed** (58 tệp) |
| 2 | Storybook build | `pnpm --filter @ecommerce/ui build-storybook` | **exit 0** ("Storybook build completed successfully") |
| 3 | Sinh baseline story | `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts patterns --update-snapshots` | **96/96 passed** (~4,3 m) |
| 4 | Chạy lại không update | `… patterns` | **96/96 passed** (~4,1 m) — tất định |
| 5 | Ảnh mới | `git status --porcelain __screenshots__` | **46 `??`** `story-pat-*`; **0** ảnh route đổi |
| 6 | Script BR-01/25/26/27/32/33 | `find`/`rg` theo SRS §1.4 | 13 thư mục · 14 export · i18n 0 · hex 0 · import 0 · permission 0 · nuqs 0 |
| 7 | Checker testplan | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-45-testplan.md -Srs docs/ui/05-bang-loc.md` | **exit 1** — `D-334` (SRS heading `## §1.` checker không đọc) + mục negative control còn trống (đúng phân công lượt 2) |

- **Số ca theo tầng:** Vitest **487** (nền `U45-2b`, không đổi trong lượt này) · Playwright story **96 ca MỚI** (`patterns.spec.ts`) ·
  tổng Playwright story hiện có = 96 + `primitives.spec.ts` 143 + `tokens.spec.ts` 10 (không chạy lại trong lượt này).
- **Tệp thay đổi (vùng QA):** mới `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` ·
  `docs/tests/UI-45-testplan.md` · **46** ảnh `story-pat-*.png`. **Không** đổi `packages/ui/src/**`, `packages/ui/src/templates/**`,
  `apps/admin-web/app/**`, `packages/api-client/**`, `playwright.story.config.ts`, `primitives.spec.ts`.

## 8. Câu hỏi mở (gom cho lượt 2/ORCH)

1. **BR-08/BR-29 — ảo hoá chưa có cửa sổ:** harness/story render 1000/1000 dòng; `TableContainer` không giới hạn chiều cao.
   Cần `ds`/`arch` chốt container `max-height` (token nào?) trước khi đo 60 fps. Không tự sửa mã sản phẩm.
2. **BR-05 — đo cột ghim khi cuộn ngang:** thêm ca Playwright `scrollLeft` + `boundingBox().x` (lượt 2).
3. **BR-18 — rail 320 px:** thêm ca đo ở 1280/1440 (lượt 2).
4. **`D-334`:** checker testplan không đọc SRS heading `## §1.` — nợ công cụ ↔ định dạng tài liệu (ngoài vùng ghi QA).

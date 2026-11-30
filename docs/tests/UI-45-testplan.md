# Testplan `UI-45` — 14 pattern dữ liệu + 2 mẫu trang `packages/ui`: BR, ảnh, axe, pixel, màn hẹp

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/05-bang-loc.md` — §1.4 **BR-01…BR-34**, §3.1–§3.16 (giải phẫu), §4.1 (ma trận bàn phím),
  §4.3 (màn hẹp), §4.5 (vai trò bảng), §5 (nhãn), §6 (API), §7 (danh sách ảnh). Kèm `docs/ui/01-kien-truc-ui.md` §6 (harness),
  `D-344`/`D-352`/`D-353`/`D-354`/`D-356`/`D-359`.
- **Nhánh:** `feat/ui-wp45-bang-loc` · **Phiên:** `N147` · hàng `U45-3` (`loai=ui`, chuỗi `ui-1`). Trước: `U45-2` (`N145`) + `U45-2b` (`N146`).
  Lượt 2 theo **`D-360`** (container `maxHeight`, perf rAF, ngân sách chunk, BR-05/BR-18, test tích hợp + 4 NC).
- **Phạm vi:** lượt 1 dựng harness 46 story + draft testplan; **lượt 2 (tệp này)** đo lại container ảo hoá, perf 60 fps,
  ngân sách chunk, BR-05/BR-18, test tích hợp `packages/ui/test/`, và ghi 4 NC chờ ORCH chạy. Negative control **chưa chạy**
  trong vai QA (D-360 ⑤: ORCH chạy `negative-control.ps1` trên tệp đã commit).
- **Bằng chứng máy (đo phiên này, `N147`, 01/12/2026):**
  `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` (**103 ca**) · `.run/axe-story-patterns-summary.json` ·
  `.run/pixel-story-patterns-summary.json` · `.run/perf-story-patterns-summary.json` · `.run/chunk-story-patterns-summary.json`
  (gitignore) · **46** ảnh `__screenshots__/story-pat-*.png` (45 byte-identical, 1 đổi) ·
  `pnpm --filter @ecommerce/ui test` = **490/490** (58 tệp) · `pnpm --filter @ecommerce/ui build-storybook` = **exit 0** ·
  `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts` = **9/9 (exit 0)**.

> **Phạm vi tầng (K-06):** `WP-45` là **thư viện UI** (`packages/ui`) — **0** domain rule, **0** app service, **0** endpoint,
> **0** DTO/OpenAPI. Tầng **Domain / Application / API 200·401·403** **không áp dụng**. Tầng được đo: **Vitest + jest-axe**
> (`packages/ui`, 490 ca) + **Vitest tích hợp QA** (`packages/ui/test/`, 9 ca) · **Playwright story** (`patterns.spec.ts`,
> 103 ca: 46 ảnh + 46 ca axe (92 lượt) + 2 pixel dòng/ô + 2 pixel 1000Rows + 1 pixel cột ghim + 2 rail + 2 perf + 1 chunk + 2 narrow)
> · **script** (`find`/`rg`/`git` cho BR-01/25/26/27/32/33/34).

## 1. Phủ BR

- **Tổng BR: 34** (`BR-01…BR-34`) · có ≥ 1 bằng chứng thật: **34** · ✅ đo trực tiếp: **31** · 🟡 nợ ghi rõ: **3**
  (BR-08 · BR-29 · BR-33 — BR-33 chờ `WP-47`).
- Quy ước ảnh: `story-pat-<story id với "--" → "-">.png` (vd `patterns-datatable--rows-20` → `story-pat-patterns-datatable-rows-20.png`);
  khác tiền tố `story-prim-*` (`UI-44`) và `story-*` (Tokens).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01 (14 thành phần + 2 mẫu, 13 thư mục)** | `find packages/ui/src/patterns -mindepth 1 -maxdepth 1 -type d \| wc -l` = **13**; 14/14 tên export có trong `packages/ui/src/index.ts` (DataTable…TreeSelect); 2 story mẫu `packages/ui/stories/Templates/{CRUD/DanhSach,ChiTiet}.stories.tsx`; mỗi thư mục có ≥ 1 `*.stories.tsx` + ≥ 1 `*.test.tsx` (TreeView 2/2) | script | ✅ |
| **BR-02 (sort + `aria-sort`)** | `DataTable.test.tsx` "sorts one column at a time and marks only the active header" · "never renders a sort button for a non-sortable column"; story `patterns-datatable--default` + `story-pat-patterns-datatable-default.png`; axe 2 theme | Vitest + story + axe | ✅ |
| **BR-03 (chọn dòng)** | `DataTable.test.tsx` "selects rows, mixes the header state and clears on a new filter key" · "keeps select-all-matching off by default and emits allMatching when allowed"; story `--selected` + ảnh; axe | Vitest + story + axe | ✅ |
| **BR-04 (ẩn/hiện + nhớ cột)** | `DataTable.test.tsx` "restores visible columns from storage, drops unknown keys and writes back" · "ignores malformed or wrong-typed stored columns and keeps defaults" · "never hides every column when storage holds an empty list"; `ColumnChooser.test.tsx` "never allows hiding the last visible column" · "disables pinned columns and explains why" | Vitest | ✅ |
| **BR-05 (cột cố định)** | `DataTable.test.tsx` "pins at most two left and one right column"; story `patterns-datatable--pinned` + ảnh; axe. **Playwright thật (lượt 2):** cuộn `.ui-datatable__scroll` `scrollLeft` = **242** (khung 718, nội dung 960), ô ghim trái `x` **50 → 50**, ghim phải **593 → 593** (lệch ≤ 1 px) — `.run/pixel-story-patterns-summary.json` | Vitest + story + axe + Playwright | ✅ |
| **BR-06 (dòng tổng)** | `DataTable.test.tsx` "renders a page-scope summary row and hides it for empty, loading and error"; ảnh `DataTable/Default`, `Rows20` có `<tfoot>` | Vitest + story | ✅ |
| **BR-07 (mật độ)** | Playwright real-browser (Chromium, không jsdom): cao dòng **52** (Default) / **40** (Compact); padding ô **8 dọc / 20 ngang** ở cả hai — `.run/pixel-story-patterns-summary.json`; `DataTable.test.tsx` "applies density without changing cell padding" | Playwright pixel + Vitest | ✅ |
| **BR-08 (virtual ≥ 200 + 60 fps)** | `D-360`: 2 story `1000Rows` truyền `maxHeight="70vh"` ⇒ container **630 px**, nội dung **52 074 px**, render **19/1000** dòng, **1** `tr[aria-hidden]` đệm, `aria-rowcount` = **1001**, dòng đầu `aria-rowindex` = **2** liên tiếp, cuộn có `tabindex="0"` — `.run/pixel-story-patterns-summary.json`. **Perf rAF (Chromium headless, 1440×900, 121/122 frame ≥ 2 s):** patterns **p95 17,80 ms** (median 16,65 · max 20,00); templates **p95 19,10 ms** (median 16,60 · max 27,30) ⇒ **p95 > 16,7 ms** ⇒ **CHƯA ĐẠT**, giữ 🟡 (D-360 ②: không nới ngưỡng; `ops` đo lại CI Linux ở `U45-4`) | Playwright pixel + perf + Vitest + tích hợp | 🟡 |
| **BR-09 (ba trạng thái)** | `DataTable.test.tsx` "renders loading, empty, filtered-empty and error distinctly"; ảnh `--loading/--empty/--empty-filtered/--error`; axe 2 theme mỗi story | Vitest + story + axe | ✅ |
| **BR-10 (Pagination 20/50/100)** | `Pagination.test.tsx` "shows the 1–20 / 158 range and a real disabled prev button on page 1" · "renders 0 / 0 with both buttons disabled when there is no data" · "emits page size 50 from the 20/50/100 select"; ảnh `patterns-pagination--default` | Vitest + story | ✅ |
| **BR-11 (FilterBar)** | `FilterBar.test.tsx` "submits once on Enter with the pending value and never on typing" · "submits the pending value from the Lọc button" · "renders the no-JS form fallback with method and action"; ảnh `--default` | Vitest + story | ✅ |
| **BR-12 (lưu bộ lọc)** | `FilterBar.test.tsx` "saves the current pending filters via the naming Dialog" · "applies and deletes caller-provided saved filters" · "asks for confirmation before overwriting a same-named filter" · "closes the naming Dialog with Escape"; ảnh `--saved-filters`; axe | Vitest + story + axe | ✅ |
| **BR-13 (PageHeader + PageTabs)** | `PageHeader.test.tsx` "renders the breadcrumb with exactly one aria-current on the last entry"; `PageTabs.test.tsx` "renders navigation links with exactly one aria-current on the active item" · "keeps a zero-count badge rendered and skips the badge when count is undefined"; ảnh `pageheader--default`, `pagetabs--badges` | Vitest + story | ✅ |
| **BR-14 (BulkActionBar)** | `BulkActionBar.test.tsx` "renders nothing when selectedCount is zero" · "clears the selection on Escape while the bar has focus" · "fires a synchronous action only once on a double click (F7)" · "renders the three result groups as separate items"; ảnh `--default/--running/--result`; axe | Vitest + story + axe | ✅ |
| **BR-15 (ColumnChooser)** | `ColumnChooser.test.tsx` "opens a popover from an IconButton named by labels.title" · "closes on Escape and returns focus to the trigger" · "shows the search field only when there are more than 10 columns"; ảnh `--default`; axe | Vitest + story + axe | ✅ |
| **BR-16 (DataTable grouped)** | `DataTable.test.tsx` "renders one tbody per group with a rowgroup header and no header checkbox" · "collapses a group and keeps the tfoot total for every row"; ảnh `--grouped`; axe 2 theme | Vitest + story + axe | ✅ |
| **BR-17 (EditableGrid)** | `EditableGrid.test.tsx` "labels every editable cell with column and row" · "moves Enter down the same column and adds a row on the last line" · "tabs through cells in DOM order" · "restores the cell value on Escape" · "marks an invalid cell with aria-invalid and an error message" · "renders display text and no inputs in read-only mode"; ảnh `--default/--read-only/--invalid` | Vitest + story | ✅ |
| **BR-18 (DetailLayout)** | `DetailLayout.test.tsx` "keeps main before rail in DOM order and marks the sticky rail" · "exposes the rail width as a CSS custom property"; ảnh `--default/--narrow`; 1024×800 `Templates/ChiTiet DonHang` không tràn ngang body. **Playwright thật (lượt 2):** `boundingBox().width` rail = **320** ở cả viewport **1280** và **1440** (`.run/pixel-story-patterns-summary.json`) | Vitest + story + Playwright | ✅ |
| **BR-19 (StatCard)** | `StatCard.test.tsx` "stays a plain card without href" · "makes the whole card one link when href is set" · "renders the delta with an arrow, a sign and a word" · "hides the sparkline from assistive tech and duplicates the numbers" · "keeps a fixed-size skeleton while loading"; ảnh `--default/--delta/--sparkline/--loading` | Vitest + story | ✅ |
| **BR-20 (ExportButton CSV)** | `ExportButton.test.tsx` "builds a BOM + header + body file with a trailing CRLF" · "joins cells with semicolons and CRLF" · "quotes every cell and doubles embedded quotes" · "is disabled with an explanation when there is nothing to export" · "shows loading/aria-busy and ignores a second click"; ảnh `--default` | Vitest + story | ✅ |
| **BR-21 (Timeline)** | `Timeline.test.tsx` "renders a semantic ordered list with machine-readable times" · "shows the tone as an icon plus a word, not colour alone" · "shows three skeleton entries and a status while loading" · "announces an error and retries"; ảnh `--default/--empty/--error` | Vitest + story | ✅ |
| **BR-22 (TreeView/TreeSelect)** | `TreeView.test.tsx` "moves with ArrowUp/ArrowDown/Home/End" · "opens and enters with ArrowRight, closes and returns with ArrowLeft" · "opens every sibling with *" · "jumps by typed letters" · "toggles multiple selection with Space and removes with Ctrl+Space" · "uses aria-checked instead of aria-selected when checkable"; `TreeSelect.test.tsx` "shows the placeholder, selects in the popover and applies on Xong" · "closes on Escape and returns focus to the trigger"; ảnh 3 story | Vitest + story | ✅ |
| **BR-23 (Templates/CRUD/DanhSach)** | `packages/ui/src/templates/DanhSach.test.tsx` "PageHeader → PageTabs → FilterBar → toolbar (Pagination) → BulkActionBar → DataTable → Pagination đáy" · "có ExportButton + nút chính Thêm mới và dòng tổng" · "chọn dòng ⇒ BulkActionBar hiện; 20Rows chọn sẵn 2 dòng" + 2 ca axe; ảnh 6 story (`20Rows/1000Rows/Loading/Empty/EmptyFiltered/Error`) | Vitest + story + axe | ✅ |
| **BR-24 (Templates/ChiTiet)** | `packages/ui/src/templates/ChiTiet.test.tsx` "tab động theo trạng thái — ${tabs} tab" · "có Breadcrumb, DetailLayout (main + rail) và Timeline ở rail" + 2 ca axe; ảnh 4 story (`DonHang/PhieuKho/Loading/Error`) | Vitest + story + axe | ✅ |
| **BR-25 (i18n — 0 chuỗi vi, 0 next-intl)** | `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/patterns -g '*.tsx' -g '*.ts' -g '!*.stories.tsx' -g '!*.test.tsx' -g '!*.test.ts'` = **0**; `rg 'next-intl\|useTranslations\|useLocale' packages/ui/src/patterns` = **0** | script | ✅ |
| **BR-26 (chỉ token; 0 hex/rgb)** | `grep -REn '#[0-9a-fA-F]{3,8}\|rgba?\(' packages/ui/src/patterns \| wc -l` = **0**; `grep -R "var(--nh-" …` = **0**; alias legacy cấm (var `--primary`/`--primary-hover`/`--success-hover`/`--bg-*`/`--sidebar-*`/`--topbar-bg`) = **0** (2 lần `--primary-soft` là token ngữ nghĩa được phép) | script | ✅ |
| **BR-27 (không đổi route/API/gói)** | WP-45 range `546b6c1^..HEAD` (U45-1…U45-2b): `git log --oneline e379b2b^..HEAD -- apps/admin-web` **rỗng**; `rg 'next/\|nuqs\|@ecommerce/api-client\|from "@/' packages/ui/src/patterns` chỉ 2 **comment** (`PageTabs.tsx:11,42`), 0 import thật; 0 tệp `packages/api-client/schema.d.ts`/`messages/**` trong range | git + script | ✅ |
| **BR-28 (story + test + axe)** | **46/46** story §7 render + chụp; `pnpm --filter @ecommerce/ui build-storybook` = **exit 0**; Vitest **490/490** (58 tệp; +3 ca `maxHeight` từ commit `eb41e08`); Vitest tích hợp QA **9/9**; axe **92 lượt** (46 story × 2 theme): **critical 0 · serious 0** · moderate 202 · minor 0 (`.run/axe-story-patterns-summary.json`) | story + Vitest + axe | ✅ |
| **BR-29 (ngân sách, virtual tải muộn)** | Chunk xác định bằng marker (không theo tên hash): main **`DataTable-DzS-UptR.js`** raw **47 048 B** / gzip-9 **14 697 B** (marker `ui-datatable__sort`); lazy **`DataTableVirtual-gv8EqXmq.js`** raw **37 530 B** / gzip-9 **11 061 B** (marker `ui-datatable__virtual-body`). Story **20Rows KHÔNG** request chunk lazy; **1000Rows CÓ** (`chunk-story-patterns-summary.json`). Ngân sách route < 200 KB gzip = nợ `U45-4`/`WP-47`; `admin-web build` **EPERM** `.next/standalone` (`D-335`) — xem §5 | source + Playwright chunk | 🟡 |
| **BR-30 (AA sáng + tối; compact)** | axe 2 theme: **`color-contrast` = 0** ở 92 lượt (serious/critical 0); moderate còn lại chỉ là rule harness `landmark-one-main` (72 node) · `page-has-heading-one` (70) · `region` (256) — Storybook canvas thiếu `<main>/<h1>/landmark`, không phải nội dung pattern; `DataTable.test.tsx` "applies density without changing cell padding" | axe + Vitest | ✅ |
| **BR-31 (màn hẹp 1024)** | Playwright 1024×800: `Templates/CRUD/DanhSach 20Rows` body `scrollWidth 1024 = clientWidth 1024`; `Templates/ChiTiet DonHang` **1024 = 1024**; `documentElement` cũng **1024 = 1024** (`.run/pixel-story-patterns-summary.json`) | Playwright | ✅ |
| **BR-32 (quyền: ẩn ≠ kiểm)** | `rg 'permission\|requirePermission\|\bCan\b' packages/ui/src/patterns` = **0**; pattern không đọc danh sách quyền. Đối chiếu `rev` để lượt sau | script | ✅ |
| **BR-33 (hợp đồng state; không đọc URL)** | `rg 'nuqs\|next/navigation' packages/ui/src/patterns` = **0**; pattern nhận prop lẻ + callback (kiểm qua Vitest controlled của DataTable/Pagination/FilterBar/PageTabs). Hành vi URL (`?page`, `?sort`, reset `page=1`) thuộc **WP-47** — chưa có route để chạy Playwright (D-360 ④) | script | 🟡 |
| **BR-34 (ảnh)** | Route `apps/admin-web`: **0** ảnh đổi/`??` (`git status --porcelain apps/admin-web/e2e/visual/__screenshots__ \| grep -v 'story-pat-'` = 0); story **mới đúng 46** ảnh `story-pat-*` khớp danh sách §7; không ảnh ngoài danh sách | git + story | ✅ |

## 2. Ảnh (BR-34)

- **46 ảnh** `apps/admin-web/e2e/visual/__screenshots__/story-pat-*.png` — đúng **46 story chuẩn §7** (11 DataTable +
  1 Pagination + 2 FilterBar + 1 PageHeader + 1 PageTabs + 3 BulkActionBar + 1 ColumnChooser + 3 EditableGrid + 2 DetailLayout +
  4 StatCard + 1 ExportButton + 3 Timeline + 2 TreeView + 1 TreeSelect + 6 DanhSach + 4 ChiTiet).
- **Lượt 2 (`D-360`):** hash trước/sau `--update` chỉ **1 ảnh đổi** = `story-pat-templates-crud-danhsach-rows-1000.png`
  (`6fb597…` → `c0cc97…`). `story-pat-patterns-datatable-rows-1000.png` **byte-identical**: ảnh cũ chụp qua `<div height:70vh;overflow:hidden>`,
   ảnh mới chụp container `max-height:70vh` — vùng nhìn thấy (header + các dòng đầu) **giống từng pixel**. **45 ảnh còn lại byte-identical**
  (yêu cầu "44 ảnh còn lại" được thoả, dư 1). Ảnh route: **0 đổi**.
- **Chạy:** `pnpm --filter @ecommerce/ui build-storybook` (exit 0) → `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts patterns --update-snapshots`
  (8 ca 1000Rows, 8/8) → chạy lại **toàn bộ không** `--update` = **103/103 passed** (exit 0, ~3,9 m).
- Sinh trên **Windows** — CI Linux phải tái sinh cả bộ (font Inter fallback) như `UI-44`.
- Khác biệt ngoài danh sách §7 ⇒ **đỏ** theo BR-34.

## 3. axe real-browser 2 theme (BR-28/BR-30)

Đo `.run/axe-story-patterns-summary.json` (axe-core 4.14.1), **46 story × 2 theme = 92 lượt quét**:

| Mức | Số vi phạm |
|---|---|
| critical | **0** |
| serious | **0** |
| moderate | 202 |
| minor | 0 |

- **`color-contrast` = 0** ở cả sáng và tối (không nằm trong bộ rule có vi phạm).
- **2 story `1000Rows` (D-360 ⑥):** quét lại sáng+tối; **0** serious/critical và **0** `scrollable-region-focusable`
  (container có `tabindex="0"` nhờ `maxHeight`). Ca axe có assertion riêng cho 2 story này.
- 202 moderate đến từ **3 rule best-practice của harness Storybook**: `landmark-one-main` (72 node) ·
  `page-has-heading-one` (70) · `region` (256) — story đơn không có `<main>`/`<h1>`/landmark đầy đủ. **Không phải nội dung
  pattern**, không sửa mã sản phẩm (Q7); `a11y`/`rev` đối chiếu lượt sau.
- Render layer `[data-theme="light"|"dark"]` ép trên `<html>`; portal kế thừa token đúng theme.

## 4. Pixel thật + màn hẹp (BR-05/BR-07/BR-08/BR-18/BR-31)

Đo `.run/pixel-story-patterns-summary.json` (Playwright Chromium, `boundingBox` + `getComputedStyle` real-browser):

| Phép đo | Kết quả |
|---|---|
| Cao dòng `DataTable/Default` (comfortable) | **52 px** (= `--row-h`) ✅ |
| Cao dòng `DataTable/Compact` | **40 px** ✅ |
| Padding ô comfortable | **8 px dọc / 20 px ngang** ✅ |
| Padding ô compact | **8 px dọc / 20 px ngang** (giữ nguyên) ✅ |
| `DataTable/1000Rows` + `Templates/DanhSach/1000Rows` | container `max-height 70vh` (**630 px**), `overflow-y auto`, `tabindex="0"`; nội dung **52 074 px**; render **19/1000** dòng + **1** `tr[aria-hidden]` đệm; `aria-rowcount` **1001**; dòng đầu `aria-rowindex` **2**, liên tiếp ✅ |
| Cột ghim `DataTable/Pinned` (BR-05) | khung **718 px**, nội dung **960 px**, cuộn `scrollLeft` **242**; ô ghim trái `x` **50 → 50**, ghim phải **593 → 593** ✅ |
| Rail `DetailLayout` @1280 (BR-18) | **320 px** ✅ |
| Rail `DetailLayout` @1440 (BR-18) | **320 px** ✅ |
| `Templates/CRUD/DanhSach 20Rows` @1024×800 | body **1024 = 1024**, documentElement **1024 = 1024** ✅ |
| `Templates/ChiTiet DonHang` @1024×800 | body **1024 = 1024**, documentElement **1024 = 1024** ✅ |

- Story `Pinned` bọc bảng trong 720 px và `table-layout:auto` co cột vừa khung ⇒ harness **ép** `.ui-datatable__table{min-width:960px}`
  trong **test** (không sửa mã sản phẩm) để tạo điều kiện cuộn ngang và đo sticky.
- Test tích hợp `packages/ui/test/patterns.integration.test.tsx` bổ sung: grouped `th[scope=rowgroup]`; virtual
  `aria-rowcount=251` + `aria-rowindex` 2..; `maxHeight={560}` ⇒ `max-height:560px`/`overflow-y:auto`/`tabindex="0"`, không prop ⇒
  không style/tabindex; EditableGrid Enter/Tab/Esc; TreeView `↑↓→←` (9 ca, exit 0).

## 5. Perf 60 fps + ngân sách chunk (BR-08/BR-29 — `D-360` ②③)

### 5.1 Perf rAF — `.run/perf-story-patterns-summary.json`

Đo Playwright **Chromium headless** `156.0.8078.4`, viewport **1440×900**, cuộn `.ui-datatable__scroll` liên tục
(step = tổng cuộn/120 mỗi frame) sau **warm-up 30 frame**, cửa sổ ≥ 2000 ms. Ngưỡng **p95 ≤ 16,7 ms** (không nới):

| Story | frame | thời lượng | median | p95 | max | Kết luận |
|---|---|---|---|---|---|---|
| `patterns-datatable--rows-1000` | 121 | 2000 ms | **16,65 ms** | **17,80 ms** | 20,00 ms | **KHÔNG ĐẠT** (p95 > 16,7) |
| `templates-crud-danhsach--rows-1000` | 122 | 2016 ms | **16,60 ms** | **19,10 ms** | 27,30 ms | **KHÔNG ĐẠT** (p95 > 16,7) |

- **BR-08 giữ 🟡:** ngưỡng p95 16,7 ms **vượt** ở cả 2 story. Ghi số đỏ, **không** đánh xanh, **không** dùng CPI/ước lượng.
  `ops` thêm phép đo vào CI Linux `U45-4`; QA đo lại. Môi trường headless Windows chỉ được ghi "chưa kết luận" (D-360 ②).
- Hợp đồng ngữ nghĩa (cửa sổ ảo hoá 19/1000, dòng đệm, `aria-rowcount/rowindex`, `tabindex`) **đạt** — xem §4.

### 5.2 Ngân sách chunk Storybook — `.run/chunk-story-patterns-summary.json`

Chunk xác định bằng **marker** (không theo tên hash), đo raw + gzip mức 9:

| Chunk | Tệp | Raw | Gzip-9 |
|---|---|---|---|
| DataTable chính (marker `ui-datatable__sort`) | `DataTable-DzS-UptR.js` | **47 048 B** | **14 697 B** (~14,4 KB) |
| Lazy ảo hoá (marker `ui-datatable__virtual-body`) | `DataTableVirtual-gv8EqXmq.js` | **37 530 B** | **11 061 B** (~10,8 KB) |

- Story **20Rows KHÔNG** request chunk lazy; **1000Rows CÓ** (đo `page.on("request")`) ⇒ `import()` tải muộn đúng (BR-29 phần gói).
- **Ngân sách route < 200 KB gzip = nợ `U45-4`/`WP-47`** (WP-45 không chuyển màn; `D-360` ③).
- `pnpm --filter @ecommerce/admin-web build` = **exit 1 — EPERM** khi copy traced files vào `.next\standalone` (symlink
  `node_modules\.pnpm\react@19.3.1\…\react`, `errno -4048`; `D-335`). Build đã qua "Finalizing page optimization"; **không** đo
  bundle route, ghi lỗi + nợ `ops` `tools/kiem-ngan-sach-bundle.ps1` (D-360 ③) — **không bịa số**.

### 5.3 Ngân sách route trang danh sách — `D-361`

Đo **N148** (01/12/2026, **Windows**) trên `.next` `BUILD_ID` 05:49:07 bằng `tools/kiem-ngan-sach-bundle.ps1 -GhiBaseline`; nguồn số
`tools/ngan-sach-bundle-baseline.ps1`. `NguongByte` = 200 × 1024 = **204 800 B**:

| Route danh sách | B (gzip-9) | KiB | KB (1000) | Ngân sách |
|---|---:|---:|---:|---|
| `product/item` | 106 122 | 103,6 | 106,1 | `NguongByte` 204 800 |
| `inventory/bill` | 112 750 | 110,1 | 112,8 | `NguongByte` |
| `order/manage` | 267 156 | 260,9 | 267,2 | **`DangKy` 267 264** (`D-361`, chủ `WP-47`) |
| `customer/list` | 267 156 | 260,9 | 267,2 | **`DangKy` 267 264** |
| `pos/bill/list` | 268 380 | 262,1 | 268,4 | **`DangKy` 269 312** |
| `promotion` | 267 156 | 260,9 | 267,2 | **`DangKy` 267 264** |
| `notifications/queue` | 271 482 | 265,1 | 271,5 | **`DangKy` 272 384** |
| `notifications/batches` | 111 224 | 108,6 | 111,2 | `NguongByte` |
| `notifications/templates` | 109 813 | 107,2 | 109,8 | `NguongByte` |

- **Đơn vị đo** (`D-361` ①(4)): `Do` = tổng **byte gzip mức 9** của **mọi** tệp `.js` thuộc "First Load JS" của route (chunk route +
  layout tổ tiên + chunk dùng chung, từ `.next/app-build-manifest.json` + `.next/build-manifest.json`) — **không** lấy cột `Size`;
  script in kèm **B + KiB + KB(1000)**. Đơn vị Next in ra **chưa xác nhận** trên Windows (bảng route không in trước EPERM `.next/standalone`,
  `D-335`); bootstrap ở lượt CI Linux đầu — lệch `Do` so `First Load JS` > 1 KiB ⇒ exit 2 (`D-361` ①(4)(6)).
- **Ngữ nghĩa cổng** (`D-361` ①(2)(3)(5)): route vượt `NguongByte` mà **chưa** `DangKy` ⇒ exit **1**; có `DangKy` mà vượt `NganSachByte`
  ⇒ exit **1**; `DanhSach` **thiếu** khoá ⇒ exit **2**; `.next` thiếu/cũ (Linux) ⇒ exit **2** (fail-closed). Windows **bỏ qua có cảnh báo**
  (`D-335`), Linux fail-closed. Cổng: bước `FE: ngan sach bundle...` trong **phần mặc định** `tools/kiem-tat-ca.ps1` + ca `B1–B3` ở
  `tools/test-cong-kiem.ps1`; cổng perf BR-08 `tools/kiem-hieu-nang-datatable.ps1` chạy **CI Linux trong `-DayDu`** (Windows bỏ qua).
  **Hạ/xoá `NganSachByte` hoặc `DangKy` = tự do; nâng/thêm = phải có dòng `D-xx`** (`D-361` ①(1)); lùi cổng = `git revert` commit `ops` (`D-361` ④).
- **BR-29 vẫn 🟡:** 5 route **260,9–265,1 KiB** (`order/manage`, `customer/list`, `pos/bill/list`, `promotion`, `notifications/queue`) là
  **nợ có chủ `WP-47`**; BR-29 chỉ đóng khi **mọi** route danh sách đo **< 200 KB thật** và `DangKy` rỗng (còn `DangKy` ⇒ chặn release,
  `D-361` ⑤).

## 6. Negative control — 4 mã chờ ORCH chạy (`D-360` ⑤)

QA **chưa chạy** `tools/agents/negative-control.ps1`; theo D-360 ⑤, **ORCH** chạy trên tệp đã commit với
`-TestCommand "pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts"` (tệp đích phải commit trước;
sau khôi phục `git diff` phải sạch). Mỗi đột biến **đỏ → khôi phục → xanh**:

| Mã | Tệp:dòng | Đột biến | Lệnh test | Bằng chứng (ORCH điền) |
|---|---|---|---|---|
| **NC-U45-1** | `packages/ui/src/patterns/DataTable/DataTable.tsx:1031` | Bỏ `scope="rowgroup"` ở header nhóm (grouped) ⇒ ca "mỗi nhóm một tbody…" đỏ | `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts` | `exit 1 (đỏ) → khôi phục → exit 0 (xanh)` |
| **NC-U45-2** | `packages/ui/src/patterns/DataTable/DataTable.tsx:722,893` | Bỏ `aria-rowindex` và `aria-rowcount` khi ảo hoá ⇒ ca "aria-rowcount = dòng + header…" đỏ | như trên | `exit 1 (đỏ) → khôi phục → exit 0 (xanh)` |
| **NC-U45-3** | `packages/ui/src/patterns/EditableGrid/EditableGrid.tsx:306-309` | Đảo nhánh `Enter`: không `focusCell(rowIndex + 1, …)` (rơi xuống nhánh thêm dòng) ⇒ ca "Enter xuống ô cùng cột dòng kế" đỏ | như trên | `exit 1 (đỏ) → khôi phục → exit 0 (xanh)` |
| **NC-U45-4** | `packages/ui/src/patterns/TreeView/TreeView.tsx:333-350` | Bỏ xử lý `ArrowRight`/`ArrowLeft` (không mở/gập, không đổi focus) ⇒ ca "ArrowRight mở/vào con, ArrowLeft gập/về cha" đỏ | như trên | `exit 1 (đỏ) → khôi phục → exit 0 (xanh)` |

- Thêm điều kiện đỏ `D-360` ⑥ (không phải NC riêng): `rg -n "maxHeight" packages/ui/src/primitives` = **0**; Vitest
  `maxHeight={560}` ⇒ `max-height:560px` + `overflow-y:auto` + `tabindex="0"`, không prop ⇒ không style/tabindex (đã phủ 2 ca
  trong `patterns.integration.test.tsx`).

## 7. Số ca, lệnh chạy & tệp thay đổi

| # | Việc | Lệnh | Kết quả |
|---|---|---|---|
| 1 | Unit UI | `pnpm --filter @ecommerce/ui test` | **490/490 passed** (58 tệp; +3 `maxHeight` ở `eb41e08`) |
| 2 | Tích hợp QA | `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts` | **9/9 passed** — exit **0** |
| 3 | Storybook build | `pnpm --filter @ecommerce/ui build-storybook` | **exit 0** ("Storybook build completed successfully") |
| 4 | Sinh lại ảnh 1000Rows | `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts patterns -g "rows-1000" --update-snapshots` | **8/8 passed**; chỉ **1** ảnh đổi byte (`templates…rows-1000`) |
| 5 | Chạy lại toàn bộ (không update) | `… patterns` | **103/103 passed** — exit **0** (~3,9 m) |
| 6 | Hash ảnh | `sha256sum story-pat-*.png` trước/sau | **45 byte-identical**, 1 đổi; route **0** đổi |
| 7 | Perf + chunk + axe + pixel | spec tự ghi `.run/{perf,chunk,axe,pixel}-story-patterns-summary.json` | perf **p95 17,80/19,10 ms** (đỏ); chunk **14 697 / 11 061 B** gzip-9; axe **0 serious/critical** |
| 8 | Build app | `pnpm --filter @ecommerce/admin-web build` | **exit 1 — EPERM** `.next\standalone` symlink react (`D-335`); ghi nợ, không đo route |
| 9 | Script BR-01/25/26/27/32/33 + D-360 | `find`/`rg` theo SRS §1.4 + `rg -n "maxHeight" packages/ui/src/primitives` | 13 thư mục · 14 export · i18n 0 · hex 0 · import 0 · permission 0 · nuqs 0 · `maxHeight` primitive **0** |
| 10 | Checker testplan | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-45-testplan.md -Srs docs/ui/05-bang-loc.md` | **exit 1** — `D-334` (SRS heading `## §1.` checker không đọc); ORCH kiểm tay |

- **Số ca theo tầng:** Vitest **490** (58 tệp; +3 ca `maxHeight` từ commit `eb41e08`) · Vitest tích hợp QA **9** (1 tệp,
  vùng `test/`) · Playwright story **103 ca** (`patterns.spec.ts`) · tổng Playwright story hiện có = 103 + `primitives.spec.ts` 143 +
  `tokens.spec.ts` 10 (không chạy lại trong lượt này).
- **Tệp thay đổi (vùng QA — `git status`):** `M apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` ·
  `M apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-crud-danhsach-rows-1000.png` ·
  `M docs/tests/UI-45-testplan.md` · `?? packages/ui/test/` (`vitest.qa.config.ts` + `patterns.integration.test.tsx`).
  **Không** đổi `packages/ui/src/**`, `packages/ui/src/templates/**`, `apps/admin-web/app/**`, `packages/api-client/**`,
  `playwright.story.config.ts`, `primitives.spec.ts`.

## 8. Câu hỏi mở / nợ chuyển

1. **BR-08 — perf đỏ trên headless Windows:** p95 **17,80 / 19,10 ms** > 16,7 ms (median ~16,6). BR-08 giữ 🟡; **cổng CI Linux đã có từ
   N148** (`tools/kiem-hieu-nang-datatable.ps1`, chạy trong `-DayDu` Linux); QA đo lại trên Linux — Windows vẫn 17,80/19,10 ms ⇒ giữ 🟡;
   **không** nới ngưỡng, không dùng CPI/ước lượng (D-360 ②).
2. **BR-29 — ngân sách route:** chunk đã đo (main 14 697 B, lazy 11 061 B gzip-9); **đã đo 9 route ngày 01/12/2026 (bảng §5.3)**, 5 route
   > 200 KB vào `DangKy`; **cổng đã có từ N148** (`tools/kiem-ngan-sach-bundle.ps1`); `WP-47` đưa về < 200 KB (D-361 ⑤).
3. **BR-33 — URL:** hành vi `?page/?sort/reset page=1` thuộc `WP-47` (D-360 ④).
4. **`D-334`:** checker testplan không đọc SRS heading `## §1.` ⇒ `-Kind testplan` vẫn exit 1; ORCH kiểm tay (nợ người sửa cổng).
5. **NC:** ORCH đã chạy 4/4 `NC-U45-1..4` đỏ→xanh (xem bảng "Negative control" cuối tệp).
6. **`@vitejs/plugin-react` trong `vitest.qa.config.ts`:** theo `D-329`/`vitest.config.ts`, plugin bản hiện tại làm JSX chạy
   runtime classic ⇒ `ReferenceError: React is not defined`; QA dùng esbuild JSX automatic (đã xanh 9/9). Nếu `WP-46` nâng
   `vite`/plugin khớp major thì có thể bật lại plugin.

## Negative control
| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-01 | NC-U45-1 | packages/ui/src/patterns/DataTable/DataTable.tsx:1031 | bo scope=rowgroup o header nhom grouped | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-U45-2 | packages/ui/src/patterns/DataTable/DataTable.tsx:893 | aria-rowcount thieu +1 (dong header) | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-U45-3 | packages/ui/src/patterns/EditableGrid/EditableGrid.tsx:304 | tat xu ly Enter cua EditableGrid | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-U45-4 | packages/ui/src/patterns/TreeView/TreeView.tsx:333 | tat xu ly ArrowRight cua TreeView | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

# UI-47 — Shell (AppShell · Topbar · Sidebar · CommandPalette) + thí điểm màn kho

- **Mã:** `UI-47` · **Trạng thái:** `Draft` (chờ `docrev` `DOC-OK` — `ui-pipeline` §1.4)
- **Ngày:** 01/12/2026 · **Người soạn:** vai `ux` (phiên N154, nhánh `feat/ui-wp47-thi-diem`, hàng `U47-1`, chuỗi `ui-1`)
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`; theme tối + i18n làm ngay) · **`D-346`** (gỡ dải công tắc khỏi Topbar; dời theme/mật độ sang
  **menu người dùng** ở `WP-47`; ngôn ngữ chỉ ở Storybook toolbar) · `D-344` (theme tối chỉ `packages/ui`; app luôn phát `light` tới `WP-51`) ·
  `D-329` (bản ghim: `radix-ui 1.8.1`, `cmdk 1.1.1`, `@phosphor-icons/react 2.1.10`; **0 gói mới** ở `WP-47`) · `D-361` (ngân sách bundle: baseline
  đóng băng có `D-xx`, 5 route danh sách 261–265 KB là nợ có chủ `WP-47`) · `D-362` (ngân sách theo `D-361`; tiền `vi` giữ `D-347`) ·
  `D-347` (định dạng theo locale; tiền `vi` giữ dấu chấm) · `D-356` (nút chính sáng `#047857`) · `D-357`/`D-353` (primitive bổ sung; nhãn qua `labels`) ·
  kiến trúc [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §3.3 §5.1 §8 §9.3 §13 · token [`02-token.md`](02-token.md) §3.3 §3.10 §3.11 §6 ·
  i18n [`03-i18n.md`](03-i18n.md) §3.2 §5.1 §5.3 · primitive [`04-primitive.md`](04-primitive.md) §1.2 §3–§6 +
  [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §1.2 #30 `Accordion`/`Collapsible`, #32 `Kbd`, §4, §6 · pattern
  [`05-bang-loc.md`](05-bang-loc.md) §6 (API `DataTable`/`FilterBar`/`PageHeader`/`PageTabs`/`Pagination`/`BulkActionBar`/`ColumnChooser`/
  `ExportButton`/`DetailLayout`/`StatCard`) · form [`06-form-trang-thai.md`](06-form-trang-thai.md) §1.2 §6 (Form/FormItem/MoneyInput/
  QuantityInput/EditableGrid/EmptyState/ErrorState/PageSkeleton/Toast) · kiểm kê [`00-kiem-ke.md`](00-kiem-ke.md) §2 (route), §4 (P-14, P-01…P-15),
  §6 (A-01…A-19), Phụ lục B · danh mục [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) §1.2 (AppShell/PermissionGate/skip-link) ·
  số đo Nhanh [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2.2 §3 · [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md)
  §3 §4.1 §4.3 §9 · menu/route thật [`evidence/menu-sidebar.json`](../nhanh/evidence/menu-sidebar.json),
  [`evidence/routes-raw.json`](../nhanh/evidence/routes-raw.json) · hàng `U47-1` của [`bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md).
- **Phạm vi dùng:** `fe` dựng ở `U47-2` (shell) và `U47-3` (6 màn kho); `qa`/`a11y`/`rev` kiểm ở `U47-4`, `ux` điền **§8 đánh giá thí điểm**
  ở `U47-4`; `ops`/ORCH ở `U47-5`; người duyệt thẩm mỹ ở `U47-n`.
- ⚠️ **Đặc tả, không phải mã.** Phiên N154 **0 tệp code đổi**. Mọi `file:dòng` dưới đây đã `codegraph_explore`/`Grep` trên cây làm việc
  01/12/2026. Số **chưa đo** ghi rõ "chưa đo — đề xuất", không suy đoán.
- 🔒 **Ranh giới tầng** ([`01`](01-kien-truc-ui.md) §3.3): khung trình bày của shell lên **T2 `packages/ui`**; phần nối dữ liệu
  (auth, `MENU`, `getGrantedPermissions`, server action `signOut`, `next/link`, URL) **ở lại** `apps/admin-web`. Gói **0** chuỗi,
  **0** `next-intl`, **0** gọi API, **0** import `next/navigation`.
- 🔒 **Theme tối app-wide vẫn TẮT tới `WP-51`** (`D-344` P2-#1). Menu người dùng hiện công tắc theme **disabled** ("áp dụng từ WP-51") và
  công tắc **mật độ** chạy thật (cookie `nh-density`). Ảnh tối/compact chỉ có trong Storybook (§7.3).
- 🔒 **Dải công tắc Topbar đã gỡ ở `D-346`** — `Topbar.tsx` hiện **không** còn `ThemeDensityControls` (đo N154: `Topbar.tsx:1-31` không import).
  Vì vậy **không** có khác biệt ảnh nào do "dải công tắc" (§7.4); theme/mật độ nằm **trong menu người dùng, đóng mặc định** ⇒ không chiếm pixel khi đóng.

Cách đọc: §1.4 là nguồn **duy nhất** cho testplan (`U47-4`). Màu/cỡ/khoảng cách chỉ dẫn **tên token**; hex chỉ xuất hiện khi trích số đo Nhanh
hoặc bảng tương phản đã đo ở [`02`](02-token.md) §2.1/§3.10. Mọi đường dẫn E2E/`data-testid` hiện có **không được bỏ** (§4.6).

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Chuyển **khung shell** (AppShell/Topbar/Sidebar/CommandPalette/BusinessSwitcher/menu người dùng) từ `apps/admin-web` lên **T2
   `packages/ui`** dưới dạng **component trình bày, nhận slot/props/labels**; app giữ toàn bộ dữ liệu + định tuyến
   ([`01`](01-kien-truc-ui.md) §3.3, §6.4.8).
2. Bổ sung affordance Nhanh còn thiếu trong Topbar: **BusinessSwitcher**, **ô tìm kiếm mở CommandPalette `Ctrl/Cmd+K`** (hiện `Kbd`),
   **menu người dùng** có theme (chờ WP-51) + mật độ (chạy thật) + ngôn ngữ (chờ `D-xx`, §1.5 Q1) + đăng xuất (server action ở app).
3. Sidebar 2 cấp **~256px / 64px**, gấp/mở nhóm bằng `Accordion`/`Collapsible`, thu gọn **icon-only + tooltip** (vá M-04/A-11), **nhớ trạng thái**
   thu gọn (vá M-05).
4. Vá 2 nợ shell: **`PermissionGate <Can>`** thay 7 chỗ tự kiểm quyền (P-14) và **skip-link tới `<main>`** (A-18).
5. **Thí điểm** chuyển 6 màn kho sang pattern T2/T3 đã có, **giữ nguyên URL/tham số/`data-testid`/hành vi** (D5, D6); dùng kết quả `U47-4`
   để đo "độ giống Nhanh" + chỉnh API pattern trước `WP-48`.

### 1.2 Trong phạm vi (đo được)

| # | Thành phần | Nơi dựng | Hàng | Ghi chú |
|---|---|---|---|---|
| 1 | `AppShell` (slot `topbar`/`sidebar`/`children`, skip-link, `<main id>`) | `packages/ui/src/patterns/AppShell` | `U47-2` | T2, server-safe |
| 2 | `Topbar` 52px (brand · BusinessSwitcher · tìm kiếm · user menu) | `packages/ui/src/patterns/Topbar` | `U47-2` | T2, trình bày |
| 3 | `BusinessSwitcher` (1 DN ⇒ nhãn tĩnh; nhiều DN ⇒ `DropdownMenu`) | `packages/ui/src/patterns/BusinessSwitcher` | `U47-2` | dữ liệu DN do app cấp |
| 4 | `CommandPalette` (`cmdk` + `Kbd`; `Ctrl/Cmd+K`) | `packages/ui/src/patterns/CommandPalette` | `U47-2` | điều hướng màn; tìm dữ liệu hoãn (§1.5 Q3) |
| 5 | `UserMenu` (theme · mật độ · ngôn ngữ · đăng xuất) | `packages/ui/src/patterns/UserMenu` | `U47-2` | theme disabled WP-51; ngôn ngữ chờ `D-xx` |
| 6 | `Sidebar` 2 cấp (~256/64, `Accordion`/`Collapsible`, icon + tooltip) | `packages/ui/src/patterns/Sidebar` | `U47-2` | nhận `groups` đã lọc quyền |
| 7 | `Can` (`PermissionGate`) | `packages/ui/src/patterns/PermissionGate` | `U47-2` | thuần trình bày; server **vẫn** kiểm (F9) |
| 8 | Skip-link (trong `AppShell`) | `packages/ui/src/patterns/AppShell` | `U47-2` | A-18 |
| 9 | 6 màn kho (ánh xạ ở §3.9) | `apps/admin-web` | `U47-3` | thân màn dùng pattern đã có |

**6 route thí điểm (đúng danh sách hàng `U47-1`):** `/{business}/inventory/bill` · `/{business}/inventory/bill/new` ·
`/{business}/inventory/bill/[id]` · `/{business}/inventory/bill/print` · `/{business}/product/inventory` · `/{business}/report/inventory`.

> **Bổ sung additive T1 (không gói mới):** `DropdownMenu` (T1) thêm `RadioGroup`/`RadioItem` (bọc `DropdownMenu.RadioGroup`/`RadioItem`
> của `radix-ui 1.8.1`) + story + test. `BusinessSwitcher` và `UserMenu` render `role="menuitemradio"` **qua `RadioItem`**, không tự viết
> `role`; danh mục primitive T1 của `00b` §1.1 được hiểu là **additive** (không đổi 24 primitive hiện có). Đây là thay đổi **trong gói**,
> không thêm gói và không đổi phạm vi 8 thành phần shell.

### 1.3 Ngoài phạm vi

- Màn nghiệp vụ khác (`product/item`, `order/*`, `pos/*`, `customer/*`, `promotion/*`, `notifications/*`, `settings/staff`, `report/revenue`) —
  chỉ **ảnh hưởng bởi shell** (dùng chung), **không** chuyển thân màn; `WP-48`…`WP-50`.
- 3 mục Topbar của `nhanh/04` §4.3 **không** thuộc hàng này: thông báo (badge), trợ giúp, hồ sơ/đổi mật khẩu → [inbox](../inbox/UI-47-ngoai-pham-vi.md).
- Tìm **dữ liệu** trong CommandPalette (SP/đơn/KH) — gọi API, ngoài shell; §1.5 Q3.
- Đổi `data-theme="dark"` app-wide, bỏ `.nh-*` — `WP-51`. Ngôn ngữ runtime trong app — chờ `D-xx` (§1.5 Q1).
- Thư viện/gói mới — **0** (`D-329`); không đổi `schema.d.ts`, không migration, không đổi API/BE.
- Không sửa [`01-kien-truc-ui.md`](01-kien-truc-ui.md) (của `arch`); không sửa `05`/`06` (đã `DOC-OK`).

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**; lệnh dùng Git Bash từ gốc repo. Các lệnh trên `packages/ui/src/patterns/**`
chỉ có nghĩa **sau khi** `U47-2`/`U47-3` dựng xong (thư mục chưa có ở `U47-1`). Số BR: **22**.

- **BR-01 (Phạm vi 8 shell + 6 route).** Đúng 8 thành phần §1.2 (mục 1–8) và đúng 6 route §1.2. Không thêm màn/route ngoài danh sách.
  Kiểm:
  ```bash
  for n in AppShell Topbar BusinessSwitcher CommandPalette UserMenu Sidebar Can; do
    grep -q "\b$n\b" packages/ui/src/index.ts || { echo "thiếu export $n"; exit 1; }; done
  ls packages/ui/src/patterns/AppShell packages/ui/src/patterns/Topbar packages/ui/src/patterns/Sidebar \
     packages/ui/src/patterns/CommandPalette packages/ui/src/patterns/BusinessSwitcher \
     packages/ui/src/patterns/UserMenu packages/ui/src/patterns/PermissionGate
  ```
  (Skip-link là thành phần **trong** `AppShell`, không phải thư mục riêng; đếm 7 thư mục cho 8 thành phần.)
- **BR-02 (Ranh giới tầng).** `packages/ui/src/patterns/{AppShell,Topbar,Sidebar,CommandPalette,BusinessSwitcher,UserMenu,PermissionGate}/**`
  **0** import `next-intl`, `next/navigation`, `next/headers`, `@/`, `@ecommerce/api-client`, `react` server-only; **0** chuỗi tiếng Việt
  ngoài comment/story/test. Phần nối dữ liệu chỉ ở `apps/admin-web` (`app/[business]/layout.tsx`, `components/shell/**`, `lib/menu.ts`,
  `lib/theme*.ts`, `lib/auth.ts`). Kiểm: `rg -n 'next-intl|next/navigation|next/headers|from "@/|@ecommerce/api-client' packages/ui/src/patterns`
  ⇒ **0**; `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/patterns -g '*.ts' -g '*.tsx' -g '!*.stories.tsx' -g '!*.test.tsx'`
  lọc dòng comment ⇒ **0**.
- **BR-03 (Topbar 52px, toàn ngang, không dải công tắc).** `Topbar` render `<header>` cao **đúng `52px`** (hiện `h-[52px]` ở `Topbar.tsx:9`;
  `02` §3.6 **chưa** có token `--topbar-h` ⇒ giữ hằng 52px hoặc `02` bổ sung token ở WP sau, **không** tự thêm), nền
  `--surface-topbar` (`#252B36` sáng), chữ `--topbar-text`, font 14px. Topbar **trải hết chiều ngang**, sidebar nằm **dưới** topbar
  (giống khung Nhanh [`01`](../nhanh/01-khao-sat-nhanh-vn.md) §2.2). **Không** có `ThemeDensityControls`/dải công tắc trên topbar
  (`D-346`). Không đặt chiều cao/khối lượng làm `<main>` xê dịch: vùng `<main>` bắt đầu đúng dưới 52px. Kiểm: Playwright đo
  `header` = 52px và `main.getBoundingClientRect().top === 52`; `grep -c ThemeDensityControls apps/admin-web/components/shell/Topbar.tsx` = 0.
- **BR-04 (BusinessSwitcher).** Có `businesses.length === 1` ⇒ render **nhãn tĩnh** "`{businessLabel}` `{name}`" (không mở menu, không nút);
  `> 1` ⇒ nút mở `DropdownMenu`, mục hiện tại `aria-current="true"` + dấu chọn, chọn mục khác gọi `onSwitch(id)` (app điều hướng giữ
  segment `/{business}`). Không đổi tham số/URL khác. Kiểm: Vitest 1 DN ⇒ không có `role="button"` mở menu; 2 DN ⇒ `getByRole("menuitemradio")`
  2 mục, chọn ⇒ `onSwitch` nhận đúng id; axe 0.
- **BR-05 (Tìm kiếm + CommandPalette `Ctrl/Cmd+K`).** Nút tìm kiếm trong Topbar có tên truy cập từ `labels.search`, hiện tổ hợp
  **`Kbd keys={["Ctrl","K"]}`** (macOS hiển thị `⌘` nếu `meta`); bấm nút **hoặc** nhấn `Ctrl/Cmd+K` mở palette; `Esc` đóng; `↑/↓`
  di chuyển, `Enter` gọi `onSelect(id)`, `Tab` kẹp trong hộp (focus trap), đóng ⇒ **trả focus** về nút tìm kiếm. Palette dùng `Dialog` với
  **`Dialog.title` = `labels.title`** (không `aria-label` rời), nút đóng `IconButton` có `labels.close` = `shell.commandPalette.close`;
  **không** gọi API, **không** nhập URL. Dùng `cmdk 1.1.1` (`D-329`) — **0 gói mới**. Kiểm: Vitest
  `user-event.keyboard("Control>k")` mở, `Escape` đóng + focus về trigger; `axe` 0; globals `Kbd` xuất hiện.
- **BR-06 (Menu người dùng).** Trigger là nút `avatar + tên` (`aria-haspopup="menu"`, `aria-expanded`), mở `DropdownMenu` chứa:
  (a) **mật độ** — chọn `comfortable|compact` gọi `onDensityChange` (app ghi cookie `nh-density` qua server action) và đóng menu;
  (b) **theme** — hiện `Sáng`/`Tối`, **disabled** với chú thích `labels.themeDisabled` ("áp dụng từ WP-51") khi `themeEnabled=false`
  (`D-344`); (c) **ngôn ngữ** — **chỉ render khi** app truyền `languageSlot` (chờ `D-xx`, §1.5 Q1); (d) **đăng xuất** — `logoutSlot`
  do app truyền (form server action `signOut`), **không** nằm trong gói. Khi menu **đóng**, không phần tử nào của menu chiếm pixel.
  Kiểm: Vitest mở menu thấy 4 nhóm đúng điều kiện; `onDensityChange("compact")` được gọi; nút theme `toBeDisabled()` khi
  `themeEnabled=false`; `signOut` server action nằm ở `apps/admin-web` (`rg -n 'signOut' packages/ui/src/patterns` = 0).
- **BR-07 (Sidebar 2 cấp).** Rộng **`256px`**, thu gọn **`64px`** (`nhanh/01` §2.2, `nhanh/04` §4.1; hiện là hằng inline `Sidebar.tsx:21`
  `collapsed ? 64 : 256`; `02` §3.6 **chưa** có token `--sidebar-w` ⇒ giữ hằng hoặc bổ sung token ở WP sau).
  Cấp 1 = nhóm dùng `Accordion`/`Collapsible` (`04b` BR-35), trigger `aria-expanded`; cấp 2 = mục `<a>`/`renderLink`. Mục active:
  nền `--primary-soft`, vạch trái 3px `--action-primary`, **chữ `--primary-on-soft`** (AA 7.67 sáng / 7.74 tối — thay `--primary` cũ 3.68,
  xem §7.2). Thu gọn: **icon-only** (Phosphor 20px) + tooltip tên mục (T1 `Tooltip`), **không** cắt 2 ký tự (vá M-04/A-11). **Nhớ trạng thái**
  thu gọn qua `collapsedStorageKey` — **khoá do app cấp** `nh:shell:collapsed:v1:<business>`; controlled thắng storage, SSR mở (không đọc
  storage), `setItem` ném thì bỏ qua — F5 giữ nguyên (vá M-05). Kiểm: Playwright đo 256/64; thu gọn
  ⇒ `title`/tooltip = tên mục, reload giữ 64; Vitest `aria-expanded` đổi; axe 0.
- **BR-08 (Lọc menu theo quyền — giữ nguyên).** App **vẫn** lọc `MENU` theo `getGrantedPermissions` và **ẩn nhóm rỗng**
  (`app/[business]/layout.tsx:26-32`); `Sidebar` chỉ render `groups` nhận được, **không** tự biết quyền. Menu đo thật = **8 nhóm / 20 mục**
  (`lib/menu.ts:27-124`; 3 mục `enabled:false` có `noteKey`), **không** bịa 180 mục. Ẩn ≠ kiểm quyền: server vẫn chặn route/action. Kiểm:
  Vitest truyền 0 nhóm ⇒ 0 mục; so số nhóm/mục với `menu.ts`; E2E đăng nhập user thiếu quyền không thấy mục.
- **BR-09 (`<Can>` — 7 chỗ P-14).** `Can` nhận `permission`, `granted` (`ReadonlySet<string>|string[]`), `fallback?`; render `children`
  khi có quyền, ngược lại `fallback` (nếu có) hoặc `null`. `U47-2` thay **7 chỗ** tự kiểm quyền (P-14, `00-kiem-ke.md:199`):
  `promotion:43-52`, `promotion/new:12-24`, `promotion/[id]:29-36`, `notifications/templates:29-35`, `notifications/templates/new:16-28`,
  `notifications/templates/[id]:27-32`, `notifications/batches:34-41` — **giữ nguyên câu fallback** đang hiện (0 đổi hành vi), chỉ đổi
  *cách* viết. Trang **vẫn** gọi `getGrantedPermissions` **một lần** để lấy `granted` rồi truyền vào `<Can>`; server **vẫn** kiểm (F9).
  Kiểm: mỗi 7 tệp trên có `import` `Can` từ `@ecommerce/ui` **và** render `<Can` (`rg -n '<Can' <7 tệp>` ≥ 7); idiom
  `granted.has(...) ? (` … `) : (<… "Cần quyền" …>)` còn **0** ở 7 tệp; Vitest `Can` ẩn/hiện đúng; `tsc` âm khi thiếu prop.
- **BR-10 (Skip-link A-18).** Phần tử **tabbable đầu tiên** trong `[business]` layout là `<a href="#main" class="skip-link">`; khi
  chưa focus **ẩn trực quan** (không chiếm chỗ, `clip`/`position:absolute`), khi `:focus-visible` hiện ở góc trên-trái, nền
  `--action-primary`, chữ `--action-primary-fg` (5.48 — `02` §2.1), radius `--radius-sm`; kích hoạt đưa focus vào `<main id="main"
  tabIndex={-1}>`. Nhãn `shell.skipToContent` (vi "Bỏ qua tới nội dung"). Kiểm: Playwright `Tab` đầu tiên ⇒ skip-link visible +
  `document.activeElement` sau Enter là `main`; ảnh chưa focus **0 px** layout shift.
- **BR-11 (Ánh xạ 6 màn → pattern).** Mỗi route §3.9 dùng **đúng** pattern liệt kê; không tự viết lại bảng/lọc/phân trang/form trong thân màn.
  URL/tham số **không đổi**; pattern **controlled**, app nối URL (`01` §13.2). **5 màn** thay `<table className="nh-table">`:
  route 1/3/5/6 thay `.nh-table` bằng `DataTable`; route 2 thay lưới dòng hàng trong `apps/admin-web/components/inventory/BillForm.tsx`
  bằng `EditableGrid` (**không** phải `DataTable`); bản in route 4 (`inventory/bill/print/page.tsx`) giữ `.nh-table`/`Table` tĩnh
  (**BR-21**; không phụ thuộc JS). Kiểm: diff `page.tsx` không đổi tên tham số; story pattern tương ứng tồn tại; lệnh giới hạn đúng
  phạm vi 6 tệp thí điểm còn **chỉ** dòng của bản in:
  ```bash
  rg -n 'nh-table' "apps/admin-web/app/[business]/inventory/bill" "apps/admin-web/app/[business]/product/inventory" "apps/admin-web/app/[business]/report/inventory" apps/admin-web/components/inventory/BillTable.tsx apps/admin-web/components/inventory/BalancesTable.tsx apps/admin-web/components/inventory/BillForm.tsx
  ```
  Kết quả mong đợi: **chỉ** `apps/admin-web/app/[business]/inventory/bill/print/page.tsx`. (6 tệp = 5 thân màn + 1 bản in:
  `DataTable` ở 4 màn (1/3/5/6) + `EditableGrid` ở route 2.)
- **BR-12 (Giữ selector/URL/tham số — X4).** Không bỏ bất kỳ selector Phụ lục B của `00-kiem-ke.md:301-313`, `e2e/support/ui.ts:11-12,20`
  và các selector của 6 màn (liệt kê §4.6). Được **thêm** `data-testid` mới; **không** đổi `href`/tên tham số. Kiểm:
  ```bash
  BASE=origin/tich-hop/ui   # nhánh tích hợp chỉ có ở remote; fail nếu `git rev-parse --verify "$BASE"` đỏ
  git rev-parse --verify "$BASE" >/dev/null || { echo "thiếu $BASE"; exit 1; }
  git diff --diff-filter=DR --name-only "$BASE"...HEAD -- 'apps/admin-web/app' | wc -l   # 0 (không xoá/đổi tên route)
  git diff --exit-code "$BASE"...HEAD -- apps/admin-web/e2e/support ':(exclude)apps/admin-web/e2e/support/ui.ts'
  ```
  **Ngoại lệ hẹp (`D-367`):** lệnh `git diff --exit-code "$BASE"...HEAD -- apps/admin-web/e2e/tests` được phép **chỉ** với đúng tệp/hai
  dòng `ProductPicker` trong `apps/admin-web/e2e/tests/03-nhap-kho.spec.ts` (mở `Combobox` trigger → `getByPlaceholder` trong popover →
  `getByRole("option", …)`); `apps/admin-web/e2e/support` **vẫn** `--exit-code` ngoài ngoại lệ `ui.ts:21` (`D-368`); `apps/admin-web/e2e/tests`
  ngoài D-367 + `01-dang-nhap.spec.ts:28` (`D-369`) **vẫn** rỗng; 8 luồng E2E vẫn phải **xanh**; **không** bỏ/đổi tên bất kỳ selector
  §4.6/Phụ lục B; thêm `data-testid` mới vẫn được (`D-367` ⑥).
  **Ngoại lệ hẹp test-only (`D-368`+`D-369`):** cho phép sửa **đúng 6 site**, mỗi site **chỉ thêm `level: 1`** (giữ nguyên tên heading;
  **0** đổi sản phẩm): `apps/admin-web/e2e/support/ui.ts:21` · `apps/admin-web/e2e/tests/01-dang-nhap.spec.ts:28` ·
  `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:39,137,182` · `apps/admin-web/e2e/visual/specs/04-i18n.spec.ts:152`. Lý do: nhãn nhóm
  Sidebar render `<h3>` (Accordion `04b` BR-35) trùng tên `<h1>` trang ⇒ `level: 1` **chặt hơn**, không nới selector. Phần còn lại **vẫn**
  rỗng: `e2e/support` ngoài `ui.ts` · `e2e/tests` ngoài D-367 (`03-nhap-kho.spec.ts` 2 dòng `ProductPicker`) + `01-dang-nhap.spec.ts` ·
  `e2e/visual` ngoài 4 site trên; giữ bảo vệ dòng `ui.ts:11-12,20` và selector §4.6/Phụ lục B. Cổng:
  `git diff --exit-code "$BASE"...HEAD -- apps/admin-web/e2e/support ':(exclude)apps/admin-web/e2e/support/ui.ts'` phải **rỗng**;
  `git diff --exit-code "$BASE"...HEAD -- apps/admin-web/e2e/visual ':(exclude)apps/admin-web/e2e/visual/specs/01-tinh.spec.ts' ':(exclude)apps/admin-web/e2e/visual/specs/04-i18n.spec.ts'` phải **rỗng**;
  mỗi tệp được phép (`ui.ts`, `01-dang-nhap.spec.ts`, `01-tinh.spec.ts`, `04-i18n.spec.ts`) `git diff -U0` chỉ có dòng `+` mang `level: 1`,
  **0** dòng `-`.
  **R-6 (`D-369` ⑥ — phạm vi):** ngoại lệ `D-369` áp cho việc **sửa/xoá selector hiện có**, **không** chặn: (i) **cập nhật baseline ảnh**
  26 route §7.1 + `en-03-dashboard` (`U3` sở hữu ảnh chuẩn); (ii) **tệp test MỚI additive** trong `e2e/visual` — `05-hep.spec.ts` (BR-17)
  và `axe-shell.spec.ts` (BR-14/A-05); (iii) **mask** `02-dong.spec.ts` ca `#10` `main .nh-card` → `.ui-card` (thẻ chuyển `Card`/`.ui-card`;
  nợ `#3` handover `U47-3`). Vẫn **không** xoá/đổi tên selector §4.6/Phụ lục B; `dangNhap` giữ 6 site `level: 1` (`D-368`/`D-369`).
  **Bổ sung (`D-370` — R-6 iv):** hunk thứ 4 của `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` là mask ca `#20` — `page.locator("main .ui-stat-card__value")` (che 4 giá trị `StatCard` phụ thuộc dữ liệu DB dev); `__screenshots__` cho phép sinh lại **đúng** `20-report-inventory.png`; phần còn lại của BR-12 giữ nguyên.
- **BR-13 (i18n).** Mọi chuỗi mới qua `next-intl`: khoá `shell.*` (hoặc `common.*`); `vi` là **bản gốc**; `en` phủ **100%** khoá; parity
  vi/en = 0; khoá **ASCII**, không dấu. Chuỗi `vi` **đang hiện** (vd "Đăng xuất", "Mật độ", "Comfortable") giữ **nguyên văn** (BR-09 của
  `03-i18n.md`); nhãn Shell mới dịch theo bảng `03` §5.1. Kiểm: `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0; `vi` các route
  ngoài phạm vi **0 pixel** do chuỗi.
- **BR-14 (Token + AA).** Shell và 6 màn chỉ dùng token `02` cho **màu/cỡ chữ/khoảng cách/bo góc/đổ bóng** (trừ 3 hằng **bố cục**
  `52/256/64px` chưa có token — xem BR-03/BR-07); **0** hex/rgb trong `packages/ui/src/patterns/**` ngoài `src/tokens/`.
  Mọi cặp chữ/nền của shell ở §3.11 đạt **AA** (chữ ≥ 4.5:1, UI/viền ≥ 3:1) **cả sáng và tối**. Kiểm:
  `rg -n '#[0-9a-fA-F]{3,8}' packages/ui/src/patterns --glob '*.tsx' --glob '*.css'` ⇒ 0; `pnpm --filter @ecommerce/ui contrast` xanh;
  `a11y` axe cả 2 theme = 0 serious/critical.
- **BR-15 (Ba trạng thái — X3).** Mỗi màn thí điểm có **loading / empty / error** theo `05` §5 và `06`; **empty ≠ error**; rỗng-do-lọc khác
  rỗng-thường (nút "Xoá lọc"). CommandPalette: `empty` (`labels.empty`) khi 0 kết quả, **không** dùng `error`. Sidebar: `groups=[]` ⇒
  nav rỗng có `labels.empty` cho screen reader, không vỡ. Kiểm: Vitest/story 3 trạng thái khác nhau; `report/inventory` `daCoDuLieu=false`
  hiện **"—"**, **không** hiện `0`, không phải error (giữ `report/inventory/page.tsx` hiện trạng).
- **BR-16 (Ngân sách bundle — `D-361`, `01` §15.6 #7).** **0 gói mới** (`D-329`); `cmdk`/`radix`/`phosphor` đã ghim.
  `inventory/bill` **KHÔNG** có `DangKy` trong `tools/ngan-sach-bundle-baseline.ps1` ⇒ so **`NguongByte` 200 KiB** (`D-361`);
  **5 route `DangKy`** (`order/manage`, `customer/list`, `pos/bill/list`, `promotion`, `notifications/queue` — 261–266 KB) so
  **`NganSachByte` riêng**; **cấm** nới ngưỡng/`NganSachByte` khi không có `D-xx`. Thân `CommandPalette` **nạp động** (§3.4) để
  native trigger/hotkey vẫn eager; route mới trong **7 tiền tố `01` §8 (`D-361`)** fail-closed. Kiểm:
  `pnpm --filter @ecommerce/admin-web build` rồi `pwsh -File tools/kiem-ngan-sach-bundle.ps1` exit 0; `pnpm gen:api` rồi
  `git diff --exit-code packages/api-client/schema.d.ts`.
- **BR-17 (Màn hẹp).** ≥1280px là chính; **1024px không vỡ** (sidebar 64px hoặc 256px, không tràn ngang, `<main>` còn ≥ 600px).
  < `1024px` (đề xuất): sidebar chuyển **drawer** phủ (backdrop, `Esc` đóng, focus trap, trả focus về nút mở) — chốt ở §1.5 Q4.
  Kiểm: Playwright 1280/1024/768 chụp + `document.scrollingElement.scrollWidth <= clientWidth`; `axe` 0.
- **BR-18 (Vai trò & focus).** Landmark giữ `<header>`/`<aside>`/`<main>` (`A-22`); mục nav active `aria-current="page"`; nhóm
  `aria-expanded`; tooltip/collapsed có **tên truy cập**; palette `role="dialog"` + `aria-modal`; **không** chỉ báo bằng màu (active có
  nền + vạch + `aria-current`). Focus nhìn thấy ở mọi phần tử tương tác (ring `--focus-ring`). Kiểm: axe 0; `user-event` Tab/Shift+Tab
  qua topbar → sidebar → main.
- **BR-19 (Theme/mật độ hiển thị).** App **luôn** phát `data-theme="light"` tới `WP-51` (BR-17 của `02`); mật độ đổi thật qua cookie
  `nh-density` (compact: `--row-h` 52→40, `--control-h` 36→32 — `02` §3.11). Ảnh tối/compact **chỉ** ở story (§7.3); route chỉ chụp sáng.
  Kiểm: `grep -REn 'data-theme="dark"' apps/admin-web/app apps/admin-web/components --include='*.tsx' --exclude-dir=node_modules --exclude-dir=.next` = 0;
  story tối/compact render.
- **BR-20 (0 đổi nghiệp vụ/API).** Chỉ đổi lớp trình bày (D6): không đổi lời gọi API, không đổi `fetch`/server action nghiệp vụ, không
  đổi `schema.d.ts`; hành vi phiếu kho (Nháp→Ghi sổ), idempotency, số dòng không đổi; tiền/số/ngày `vi` giữ `format` hiện tại (dấu chấm —
  `D-347`). Kiểm: 8 luồng E2E xanh; `git diff --exit-code packages/api-client/schema.d.ts`; `pnpm test` số ca **không giảm**.
- **BR-21 (Route in `bill/print`).** Giữ route `/{business}/inventory/bill/print?ids=a,b`, server-render, **không** phụ thuộc JS để in;
  phần điều khiển in (`← Danh sách`, nút In) có `print:hidden`; `@media print` ẩn `aside`/`header`, `main` bỏ cuộn (`globals.css:108-130`
  giữ nguyên). **Một đường duy nhất:** bản in giữ **`div.nh-card`/`Table` tĩnh**; **không** dùng `Card` có `--shadow-sm` (§3.9 hàng 4).
  Kiểm: Playwright in/E2E in; ảnh in không có sidebar/topbar.
- **BR-22 (Dữ liệu menu trung thực).** Menu dùng `MENU` (8 nhóm/20 mục) + `iconKey` (Phosphor) do app cấp; mục `enabled:false` hiện
  `note` ("sắp có"/"chưa làm") và **không** điều hướng (giữ `Sidebar.tsx:57-72`). **Không** chép logo/asset/HTML-CSS-JS Nhanh (U4);
  logo = chữ `APP_NAME` (không dùng logo Nhanh). Kiểm: so `menu.ts`; story không có asset Nhanh; `rg -n 'logo|nhanh' packages/ui/src/patterns`
  (không có tài nguyên nhúng).

### 1.5 Câu hỏi mở (cho `decider` — `U47-1`)

| # | Câu hỏi | Lựa chọn | Đề xuất | Vì sao / cái cần |
|---|---|---|---|---|
| **UI-47-Q1** | **Menu người dùng có công tắc NGÔN NGỮ không?** Hàng `U47-1` ghi "menu người dùng có theme/ngôn ngữ/mật độ"; `D-346` dời theme/mật độ sang menu và nói ngôn ngữ **chỉ** ở Storybook toolbar; `01` §9.3 (WP-43) ghi "không công tắc ngôn ngữ (`D-346`)". | (a) **không** đưa công tắc ngôn ngữ vào app (giữ `D-346`; chỉ Storybook); (b) thêm công tắc ngôn ngữ trong menu (ghi cookie `NEXT_LOCALE`), cập nhật `D-346`. | **(a)** cho `WP-47`: giữ nguyên quyết định đang hiệu lực; đặc tả để `languageSlot?` **không render** mặc định. | Mâu thuẫn văn bản; thêm công tắc = mở lại `D-346` (cần `D-xx`), thêm server action ghi cookie + dịch body ngoài phạm vi. Đặc tả đã chừa slot để (b) làm sau **không** đổi API. |
| **UI-47-Q2** | **Vị trí/nhãn BusinessSwitcher** và **hành vi khi chỉ 1 doanh nghiệp**. | (a) trái Topbar sau brand; 1 DN ⇒ nhãn tĩnh; nhiều DN ⇒ dropdown; (b) luôn dropdown kể cả 1 DN. | **(a)** — đúng `nhanh/04` §4.3; 1 DN hiện nhãn tĩnh tránh menu chỉ có 1 mục. | Cần biết app có danh sách DN hay chỉ `business` từ URL; nếu **chưa có API** danh sách DN thì `WP-47` chỉ làm nhãn tĩnh (không thêm gói/endpoint). |
| **UI-47-Q3** | **CommandPalette thật hay giao diện + tìm kiếm hiện có**; phạm vi lệnh: **điều hướng màn** hay **tìm dữ liệu** (SP/đơn/KH). | (a) **thật**, lệnh = điều hướng màn (menu đã lọc quyền) + hành động shell; tìm dữ liệu **hoãn**; (b) chỉ giao diện (không nối lệnh); (c) thêm tìm dữ liệu ngay. | **(a)** — `cmdk 1.1.1` đã ghim (`D-329`); dữ liệu tìm cần endpoint + debounce + quyền, nên để `WP-49`/sau. | `nhanh/04` §4.3 nói "SP, đơn, KH, chức năng"; nhưng hàng `U47-1` là shell; tìm dữ liệu kéo API + bundle. API `items` đã chừa nhóm dữ liệu để mở sau. |
| **UI-47-Q4** | **Ngưỡng Sidebar thu gọn** (icon-only?) và **breakpoint `1024px`**. | (a) ≥1024 hiện 256/64 theo cookie; <1024 **drawer** phủ; (b) <1024 luôn 64 icon-only (không drawer). | **(a)** — 1024px "không vỡ"; drawer dùng `Drawer` T1 (đã có). | Sidebar 256px + nội dung hẹp 768px sẽ tràn; drawer cần `Esc`/focus trap (đã có primitive). Nếu (b) thì nội dung rộng hơn nhưng điều hướng khó đọc. |
| **UI-47-Q5** | **Có thêm gói nào ở `WP-47` không?** | (a) **0 gói mới** (dùng `radix-ui`, `cmdk`, `@phosphor-icons/react` theo `D-329` + `next-intl` đã có); (b) thêm. | **(a)**. | `D-329` đã ghim đủ; `ui-pipeline` §1.4: thêm gói **luôn** cần `D-xx` (tên + bản + gzip + lùi). |
| **UI-47-Q6** | **Phạm vi ảnh**: shell toàn cục đổi ⇒ **mọi** route trong `[business]` khác ảnh (khung), hay phải giữ shell sáng **0 px** ngoài 6 màn thí điểm? | (a) **chấp nhận** shell mới đổi ảnh toàn bộ 26 route `/{business}/**` (liệt kê §7.1), thân 6 màn mục tiêu 0 px + ngoại lệ liệt kê §7.2; (b) bắt buộc 0 px ngoài 6 màn ⇒ **bỏ** affordance mới (tìm kiếm/BusinessSwitcher/menu) ở `WP-47`. | **(a)** — không thể vừa thêm affordance U47-1 vừa giữ 0 px topbar; ảnh thân màn vẫn kiểm 0 px/ngoại lệ. | Cần người/`decider` xác nhận ở `U47-n`/`U47-4`; (b) trái hàng `U47-1`. Dải công tắc **không** phải nguồn khác biệt (`D-346`). |

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện tại ↔ đích

Nguồn Nhanh: [`01`](../nhanh/01-khao-sat-nhanh-vn.md) §2.2 (khung nhìn), §3 (route), §4 (menu 180 mục/197 link), [`04`](../nhanh/04-web-admin-nextjs.md)
§3 (token), §4.1 (sidebar), §4.3 (topbar), §9 (định dạng). Hiện tại: `apps/admin-web` đo N154.

| Hạng mục | Nhanh (nguồn) | Hiện tại (`file:dòng`) | Đích `WP-47` | Xử lý |
|---|---|---|---|---|
| Topbar cao | **52px**, `#252B36`, chữ trắng (`nhanh/01` §2.2) | `h-[52px]`, `--topbar-bg` (`Topbar.tsx:9-10`) | 52px (hằng) + `--surface-topbar`, `--topbar-text` | 0 pixel màu/cao |
| Topbar bố cục | logo · business switcher · tìm kiếm · user (`nhanh/01` §2.2, `nhanh/04` §4.3) | trái: "Doanh nghiệp" + tên; phải: `userName` + nút Đăng xuất (`Topbar.tsx:12-29`) | logo chữ + `BusinessSwitcher` · ô tìm kiếm (`Kbd`) · `UserMenu` | **mới**: switcher/tìm kiếm/avatar menu → §7.1 |
| Sidebar rộng | **~256px** (theo ảnh, không đo — `nhanh/01` §2.2), thu gọn **64px** (`nhanh/04` §4.1) | `width: collapsed ? 64 : 256` (`Sidebar.tsx:18-23`) | 256/64 (hằng) | 0 |
| Sidebar nền | `#F3F4F6` (`nhanh/01` §2.1 `--sidebar-bg`) | `--surface-sidebar` = `#F1F5F9` (S3 `02`) | token `--surface-sidebar` | Cố ý (S3 đã duyệt — `02` §2) |
| Mục active | nền `#E8F1FF` + vạch trái 3px `--primary` (`nhanh/04` §4.1) | nền `#e8f1ff` + vạch 3px + **chữ `--primary`** (`Sidebar.tsx:80-83`) | nền `--primary-soft`, vạch `--action-primary`, **chữ `--primary-on-soft`** | **chữ đổi** để AA (3.68 → 7.67/7.74) — §7.2 |
| Nhóm menu | 9–11 nhóm / **180 mục** (`nhanh/01` §2.2, `nhanh/04` §4.1) | **8 nhóm / 20 mục**, 3 `enabled:false` (`lib/menu.ts:27-124` — đo N129) | giữ 8/20, thêm `iconKey` | Cố ý: chỉ mở màn đã có (không bịa 180) |
| Nhóm nhãn | hoa, nhỏ (`nhanh/04` §4.1) | 11px, `--text-muted`, uppercase (`Sidebar.tsx:46-48`) | 11px/600, **`--text-muted-strong`** | **màu đổi** để AA (4.43 → 6.92) — §7.2 |
| Thu gọn | icon + tooltip (`nhanh/04` §4.1) | 2 ký tự đầu + `title` (`Sidebar.tsx:65,87`) | icon Phosphor 20px + `Tooltip` | **đổi hành vi** (vá M-04/A-11) |
| Nhớ thu gọn | có (`nhanh/04` §4.1) | `useState(false)`, F5 mất (`Sidebar.tsx:12`) | `collapsedStorageKey` (app cấp) | **thêm** (vá M-05) |
| Tìm kiếm | `Cmd/Ctrl+K` → CommandPalette (SP/đơn/KH/chức năng) (`nhanh/04` §4.3) | **chưa có** | `CommandPalette` + `Kbd`; v1 = điều hướng | **mới**; tìm dữ liệu hoãn (§1.5 Q3) |
| Menu người dùng | avatar + menu hồ sơ/đổi mật khẩu/đăng xuất (`nhanh/04` §4.3) | `userName` + nút Đăng xuất | hint theme/mật độ/ngôn ngữ + đăng xuất | theme disabled WP-51 (`D-344`); ngôn ngữ chờ `D-xx`, mặc định **không** render theo Q1 (a) |
| Đầu bảng | **36px** (`nhanh/01` §2.2) | `--table-header-h` (`globals.css:77-85`) | `Table` 36px | 0 |
| Ô bảng | dọc **12px** / ngang 20px (`nhanh/01` §2.1) | **8px**/20px (`globals.css:87-91`; `AQ9`) | giữ 8/20 | Cố ý (AQ9) |
| Dòng bảng | 48–56px (`nhanh/04` §3.1) | `--row-h:52` (`globals.css:88`) | 52 / compact 40 | 0 |
| Nút chính | xanh lá `#059669` (`nhanh/01` §2.1) | `--action-primary` `#047857` (`globals.css:43-46`, S2 `D-356`) | `Button variant="primary"` | 0 (đã đổi ở `U44-v1`) |
| Font | Inter, body 14px (`nhanh/01` §2.1) | `--font`, `--font-size-base` (`globals.css:19-20`) | token | 0 |
| Menu nguồn | `evidence/menu-sidebar.json` (197 link) | `menu.ts` 20 mục | `menu.ts` + icon | Không API mới |

**Chỗ cố ý khác Nhanh + lý do:**

1. **13px nhãn cột bảng** (`04b` BR-30) trong khi `.nh-table` hiện kế thừa 14px — primitive `Table` là hợp đồng mới; sai khác 1px nằm ở §7.2.
2. **Ô bảng 8px dọc** (AQ9), không 12px — giữ cam kết 0 pixel sáng của `WP-42`; đổi 12px cần `D-xx` (thẩm mỹ + ảnh).
3. **Menu 8 nhóm / 20 mục**, không 180 — "menu không nói dối" (`03-i18n.md` §2.3).
4. **Nền app `#F5F7FA`** (S3), không `#E2E6ED` — đã duyệt `U44-n`; không mở lại.
5. **Theme tối chỉ `packages/ui`** (`D-344`) — app phát sáng tới `WP-51`; ảnh tối chỉ story.

---

## §3. Giải phẫu

### 3.1 Khung `AppShell`

```
┌───────────────────────────────────────────────────────────────────────┐
│ TOPBAR 52px  --surface-topbar (#252B36) · chữ --topbar-text            │
│ [APP_NAME] [BusinessSwitcher]      [🔍 Tìm kiếm … Ctrl K]   [avatar ▾] │
├──────────────────┬────────────────────────────────────────────────────┤
│ SIDEBAR          │ <main id="main" tabIndex={-1} class="p-5">          │
│ 256 / 64px       │   PageHeader · PageTabs · FilterBar · DataTable …   │
│ 2 cấp (nhóm/mục) │                                                    │
│ (Accordion)      │                                                    │
└──────────────────┴────────────────────────────────────────────────────┘
```

- `AppShell` render: `<a class="skip-link" href="#main">` (first tabbable) → grid topbar (full-width) → hàng dưới
  `aside` (slot) + `<main id="main" tabIndex={-1}>` (children). Không đặt `display` làm nhảy bố cục khi focus skip-link.
- Topbar **trải hết ngang**; sidebar **dưới** topbar (khung Nhanh `nhanh/01` §2.2). Bỏ header 52px riêng của sidebar hiện tại
  (`Sidebar.tsx:26-40`); nút gấp/mở chuyển vào đầu danh sách nav (28px `IconButton`, cạnh phải), thu gọn thì canh giữa.
- `main` giữ `padding: var(--space-5)` (20px) như `layout.tsx:39` (`p-5`) để 0 px nội dung.

### 3.2 `Topbar`

| Vùng | Nội dung | Số đo / token | Dòng cơ sở |
|---|---|---|---|
| Cao | — | 52px (hằng `Topbar.tsx:9`) | `nhanh/01` §2.2 |
| Nền/chữ | — | `--surface-topbar` / `--topbar-text` (14.21 sáng, 15.19 tối — `02` §3.10) | `nhanh/01` §2.1 |
| Trái | `brand` (chữ `APP_NAME`, 15px/600) + `BusinessSwitcher` | gap `--space-3` (12px) | `Topbar.tsx:12-15` |
| Giữa | nút tìm kiếm (icon kính 16px + placeholder `labels.search` + `Kbd`) | cao 32px, rộng `clamp(240px, 32vw, 480px)` (chưa đo — đề xuất), nền `rgba(255,255,255,.12)`, chữ `--topbar-text` | **mới** (`nhanh/04` §4.3) |
| Phải | `UserMenu` (avatar 28px + tên 13px + caret 12px) | gap `--space-2` (8px) | **mới** |

- **Không** dải công tắc (D-346). Không logo Nhanh; `brand` là **chữ** `APP_NAME` (không nhúng asset — U4).

### 3.3 `BusinessSwitcher`

- **1 DN** (`businesses.length === 1`): nhãn tĩnh `{labels.label}` + tên DN (13px opacity 70% + 14px/600) — giống cụm hiện tại
  (`Topbar.tsx:13-14`), **0 pixel** vùng trái.
- **> 1 DN**: `Button variant="ghost"` mở `DropdownMenu` (`role="menu"`), mỗi DN là `menuitemradio` (`aria-checked`), current
  `aria-current="true"`; chọn ⇒ `onSwitch(id)` (app điều hướng `/{id}/…` giữ path còn lại nếu an toàn, ngược lại về dashboard).
- Trạng thái: default/hover (`--action-secondary-hover-bg`)/focus (`--focus-ring`)/disabled (khi `loading` danh sách DN — chưa có, hoãn).

### 3.4 Ô tìm kiếm + `CommandPalette`

- **Trigger** (trong `Topbar`): `<button>` có kính lúp + `labels.search` + `Kbd keys={["Ctrl","K"]}` (macOS `["⌘","K"]`); `aria-keyshortcuts="Control+K"`.
- **Palette** (`Dialog` T1 + `cmdk`): ô nhập (autoFocus), danh sách nhóm kết quả, footer gợi ý phím (`↑↓`, `Enter`, `Esc` — dùng `Kbd`).
  Kích thước đề xuất (chưa đo): rộng `min(560px, 92vw)`, tối đa cao `min(60vh, 480px)`, nền `--surface-overlay`, radius `--radius`,
  `--shadow-overlay`, `z-index: var(--z-dialog)`; ô nhập 40px, dòng kết quả 36px (mật độ).
- **Nhóm lệnh** (v1): "Điều hướng" = các mục menu đã lọc quyền (từ `MENU`), dẫn `onSelect(id)` → app `router.push(href)`; (tuỳ chọn)
  "Hiển thị" = mở khoá mật độ/theme. **Không** tìm dữ liệu ở v1 (§1.5 Q3).
- Trạng thái: loading (chưa cần — lệnh tĩnh), empty (`labels.empty` "Không có kết quả"), error (không áp dụng; lỗi điều hướng do app
  xử lý bằng `ErrorState` của màn đích). **Font/measure** theo token; tối/sáng đúng.
- **Nạp động (theo `D-412` ①(2), chi tiết ở [12-bundle.md](12-bundle.md) §4.1):** **eager** = listener `Ctrl/Cmd+K` + nút tìm kiếm
  trong `Topbar` + `Kbd` (hotkey phản hồi ngay, không phụ thuộc mạng); **lazy** = `Dialog` (Radix giữ focus trap, `role="dialog"`,
  `aria-modal`, `Esc`, trả focus) + thân kết quả (`cmdk` + list, `CommandPaletteBody.tsx` nạp qua `React.lazy`/`next/dynamic`),
  nạp lần đầu khi mở. `BR-05`/`BR-16`/`BR-18` **không đổi**; nếu ca a11y/hotkey hoặc ảnh đổi ⇒ bỏ lazy `Dialog` (Dialog eager,
  body lazy), không hỏi lại. **Không** export body từ `src/index.ts` (re-export tĩnh sẽ kéo body vào barrel/mất tách chunk).
  Chỉ bỏ lazy **sau khi** `tools/kiem-ngan-sach-bundle.ps1` chứng minh không vượt ngưỡng (`01` §15.4/R28).

### 3.5 `UserMenu`

```
[avatar ▾]
├─ (ngôn ngữ: chỉ khi app truyền languageSlot — chờ D-xx)
├─ Mật độ:  ( Comfortable | Compact )   ← radio/menuitemradio, chạy thật
├─ Giao diện: ( Sáng | Tối )            ← disabled khi themeEnabled=false
└─ Đăng xuất                             ← logoutSlot (form server action ở app)
```

- Trigger: avatar tròn 28px (`--radius-full`) nền `--action-primary` chữ `--action-primary-fg`, initials; tên 13px; `aria-haspopup="menu"`,
  `aria-expanded`.
- Mật độ: nhóm `role="group"` `aria-label={labels.density}`; mỗi mục `menuitemradio` (`aria-checked`), gọi `onDensityChange` (app ghi cookie
  `nh-density` rồi `router.refresh()`/`revalidatePath` — cơ chế đã có ở `ThemeDensityControls`/`setDensityAction`, `D-346` yêu cầu **giữ**
  tệp này). Nhãn `vi` giữ nguyên "Comfortable"/"Compact" (hiện trạng) để 0 pixel chữ.
- Theme: 2 mục `Sáng`/`Tối`; `themeEnabled=false` (default `DARK_THEME_ENABLED=false`) ⇒ `disabled` + `title`/`aria-describedby` =
  `labels.themeDisabled` ("Áp dụng từ WP-51"). Không đặt `data-theme="dark"` app-wide.
- Ngôn ngữ: slot tuỳ chọn (không render mặc định) — §1.5 Q1.
- Đăng xuất: `logoutSlot` (app render `<form action={serverAction}>`), **không** trong gói; giữ nhãn "Đăng xuất" (`shell.logout`).

### 3.6 `Sidebar`

| Trạng thái | Cấu trúc | Số đo / token |
|---|---|---|
| Mở (256px) | Nhóm (11px/600 `--text-muted-strong`, uppercase, `Accordion` trigger `aria-expanded`) → mục (13px, cao 32px, `px-2`, gap 8) | 256px (hằng `Sidebar.tsx:21`), padding ngang `--space-2` |
| Thu gọn (64px) | Bỏ nhãn nhóm; icon 20px mỗi mục, canh giữa; tooltip tên mục; `aria-label` mục | 64px (hằng `Sidebar.tsx:21`) |
| Mục active | nền `--primary-soft`, vạch trái 3px `--action-primary`, chữ `--primary-on-soft` 600, `aria-current="page"` | 7.67 / 7.74 |
| Mục disabled (`enabled:false`) | `span` không link, chữ `--text-muted-strong`, huy hiệu `note` ("sắp có"/"chưa làm") 10px | giữ `Sidebar.tsx:57-72` |
| Nhóm | `Accordion` `type="multiple"` mặc định mở; trạng thái mở nhớ theo phiên (không bắt buộc F5 — `nhanh/04` §4.1 nói "nhóm nhớ trạng thái mở") | `04b` §1.2 #30 |
| Gấp/mở | `IconButton` 28px đầu nav, `aria-label` = `labels.expand`/`labels.collapse`; `collapsedStorageKey` (app cấp) nhớ thu gọn | M-05 |
| Nền | `--surface-sidebar` (`#F1F5F9` sáng / `#111827` tối); chữ `--sidebar-text` (12.97 / 14.39) | `02` §3.10 |
| Cuộn | vùng nav `overflow-y:auto`; footer (nếu có) cố định dưới | `Sidebar.tsx:42` |

- **Icon:** app cấp `icon` (Phosphor 20px) theo `labelKey`; gói chỉ render node. Nếu thiếu icon ⇒ render chấm tròn 6px + tooltip (không vỡ).
- **Nhóm mặc định mở** để giữ 0 pixel vùng nav so với hiện tại (hiện tại mọi nhóm luôn hiện). Gấp nhóm là affordance mới.
- **Không** hiện mục không có quyền (app lọc); nhóm rỗng ẩn (app lọc).

### 3.7 `Can` (PermissionGate)

- Thuần: `permission`, `granted`, `fallback`, `children`. Render `children` khi `granted` chứa `permission`; ngược lại `fallback` hoặc `null`.
- **Dùng 7 chỗ P-14** (danh sách ở BR-09): giữ nguyên câu fallback hiện tại (vd "Cần quyền `Promotions.Manage` để tạo."), chỉ thay idiom.
- **Không** phải lớp bảo mật: server vẫn `requirePermission`/`[Authorize]` (F9). Nếu app quên truyền `granted` ⇒ coi như **không** có quyền
  (fail-closed).

### 3.8 Skip-link

- `<a href="#main" class="skip-link">` render **đầu** `AppShell`; style: `position:absolute; left:8px; top:8px; transform:translateY(-150%)`
  khi không focus; `:focus-visible` ⇒ `translateY(0)`, nền `--action-primary`, chữ `--action-primary-fg`, padding `--space-2`/`--space-3`,
  radius `--radius-sm`, `z-index: var(--z-toast)`. **Không** đổi layout khi ẩn.
- `<main id="main" tabIndex={-1}>` để nhận focus; không hiện outline trên `main` (chỉ cần focus nhận).

### 3.9 Ánh xạ 6 màn kho → pattern

| # | Route | Thân màn hiện tại | Pattern đích | URL/tham số **giữ** | Selector/`data-testid` **giữ** |
|---|---|---|---|---|---|
| 1 | `/{business}/inventory/bill` | `page.tsx` (tab tự viết, form lọc, `BillTable`, `SavedFilters`, phân trang) | `PageHeader` + `PageTabs` (badge) + `FilterBar` (+ `savedFilters` `storageKey` `nh:filters:v2:<business>:inventory-bill`) + `DataTable` (`columnStorageKey` `nh:cols:v1:<business>:inventory-bill`) + `BulkActionBar` + `ColumnChooser` + `ExportButton` + `Pagination` | `direction, mode, status, warehouseId, from, to, page`; in: `?ids=a,b` | `tbody tr` lọc theo text; giữ nút/nhãn "In phiếu", "Tạo phiếu"; **thêm** `data-testid="bill-list"` |
| 2 | `/{business}/inventory/bill/new` | `BillForm` (2 cột + aside sticky; dòng hàng động; `ProductPicker`) | `FormField` (nhãn + ARIA + hint/error, **thay** `Form`+`FormItem` — `D-366`) + `MoneyInput`/`QuantityInput` + `EditableGrid`/`LineItems` (nhãn ô — vá A-04) + `DetailLayout` (main + rail 320 sticky) + `ErrorState`/`Toast`; `ProductPicker` giữ T3, ruột dùng `Combobox` (vá A-12). `apps/admin-web` **không** thêm `react-hook-form`, `@ecommerce/ui` **không** re-export `useForm` (giữ "0 gói mới ở `WP-47`" — `D-329`/`D-363`/`D-366`) | `?kind=` | `heading "Tạo phiếu kho"`, `button "Lưu phiếu (Nháp)"`, `Link "Huỷ"`, idempotency key (giữ); **thêm** `data-testid="bill-form"` |
| 3 | `/{business}/inventory/bill/[id]` | `page.tsx` (breadcrumb, 2 cột `1fr 320px`, `DescriptionList` tự viết `Dong`, `BalancesTable`, `BillActions`) | `Breadcrumb` + `PageHeader` + `DetailLayout` + `DescriptionList` + `DataTable` (balances) + `BillActions` (T3) + `Badge` (Status/Direction) + `Alert` (trạng thái phiếu) | (không query) | `heading` = số phiếu, `button "Ghi sổ phiếu"`; **thêm** `data-testid="bill-detail"` |
| 4 | `/{business}/inventory/bill/print` | `page.tsx` (bản in, `PrintButton`, `print:hidden`, `?ids=`) | **giữ `div.nh-card`/`Table` tĩnh** (không dùng `Card` bóng) + `PrintButton`; **không** `PrintPreview` (`WP-49`) | `?ids=a,b` | `print:hidden` thanh điều khiển; tiêu đề "PHIẾU …"; **thêm** `data-testid="bill-print"` |
| 5 | `/{business}/product/inventory` | `page.tsx` (form lọc + `BalancesTable` + phân trang) | `PageHeader` + `FilterBar` + `DataTable` (balances) + `Pagination` | `sku, warehouseId, page` | `tbody tr` lọc theo text; **thêm** `data-testid="stock-balances"` |
| 6 | `/{business}/report/inventory` | `page.tsx` (KPI 4 thẻ + 2 bảng + `ExportCsvButton` + `?ngay=`) | `PageHeader` + `StatCard` ×4 + `DataTable` ×2 + `ExportButton` + `FilterBar` (ngày) | `?ngay=` | `tbody tr`; nút xuất CSV (giữ tên tệp); `daCoDuLieu=false` ⇒ "—" (empty, không error) |

- **Giữ nguyên hành vi** (D6): API/params/luồng; `BillForm` vẫn idempotency ở client; `BillActions` vẫn ghi sổ/huỷ + mã lỗi; `BalancesTable`
  vẫn 13/12 cột + `title` tooltip cột; `SavedFilters` đọc `v1` **một lần** rồi chuyển `v2` (`01` §13.4).
- **`PageTabs`** thay tab tự viết: active dùng `--link-text` + gạch chân 2px (05 §6.4) ⇒ **màu chữ active đổi** (3.68 → 4.90) — §7.2.
- **`Card`** thêm `--shadow-sm` so với `.nh-card` (không bóng) ⇒ **bóng thẻ** đổi trên 5 màn có thẻ (trừ bản in) — §7.2.
- **`Table`** header 13px (`04b` BR-30) so với `.nh-table` 14px ⇒ **nhãn cột nhỏ 1px** — §7.2.

### 3.10 Ma trận trạng thái (shell)

| Thành phần | default | hover | focus-visible | active/chọn | disabled | khác |
|---|---|---|---|---|---|---|
| Topbar search | ✓ | nền sáng hơn | ring | mở palette | — | `Kbd` |
| BusinessSwitcher | ✓ | `--action-secondary-hover-bg` | ring | `menuitemradio checked` | khi 1 DN = tĩnh | — |
| UserMenu trigger | ✓ | nền sáng hơn | ring | menu mở (`aria-expanded`) | — | avatar initials |
| Menu mật độ | ✓ | nền nhạt | ring | `aria-checked` | — | 2 mục |
| Menu theme | ✓ | — | — | — | **disabled** (WP-51) | `title` lý do |
| Sidebar nhóm | mở | nền nhạt | ring | `aria-expanded` | — | Accordion |
| Sidebar mục | ✓ | nền nhạt | ring | active (nền + vạch + `aria-current`) | `enabled:false` (span, note) | tooltip khi thu gọn |
| Palette dòng | ✓ | `--primary-soft` | (focus trong list) | chọn (`aria-selected`) | — | `cmdk` roving |
| Skip-link | ẩn | — | **hiện** | — | — | chỉ hiện khi focus |
| `Can` | render theo quyền | — | — | — | — | fail-closed |

### 3.11 Tương phản shell (AA — dự tính từ [`02`](02-token.md) §2.1/§3.10)

| Cặp (vai trò) | Sáng | Tối | Ngưỡng | Đạt |
|---|---|---|---|---|
| Chữ topbar `--topbar-text` / `--surface-topbar` | `#FFFFFF`/`#252B36` = **14.21** | `#E2E8F0`/`#0B1220` = **15.19** | 4.5 | ✓ |
| Chữ sidebar `--sidebar-text` / `--surface-sidebar` | `#252B36`/`#F1F5F9` = **12.97** | `#E2E8F0`/`#111827` = **14.39** | 4.5 | ✓ |
| Mục active: `--primary-on-soft` / `--primary-soft` | `#1E40AF`/`#E8F1FF` = **7.67** | `#93C5FD`/`#172C4D` = **7.74** | 4.5 | ✓ |
| Nhãn nhóm `--text-muted-strong` / `--surface-sidebar` | `#475569`/`#F1F5F9` = **6.92** | `#CBD5E1`/`#111827` = **12.02** | 4.5 | ✓ |
| Vạch active `--action-primary` / `--primary-soft` | **4.82** (04b §3.2) | `--link`/`--primary-soft` **đo ở `U47-4`** | 3 (UI) | ✓ / chờ đo |
| Palette chữ `--text` / `--surface-overlay` | `#0F172A`/`#FFF` = **17.85** | `#E2E8F0`/`#1E293B` = **11.87** | 4.5 | ✓ |
| Palette dòng chọn `--primary-on-soft` / `--primary-soft` | **7.67** | **7.74** | 4.5 | ✓ |
| Palette phụ `--text-muted-strong` / `--surface-overlay` | **7.58** | **9.85** | 4.5 | ✓ |
| `Kbd` viền `--border-strong` / `--surface` | **4.76** | **3.07** | 3 (UI) | ✓ |
| Skip-link chữ `--action-primary-fg` / `--action-primary` | **5.48** | **5.48** | 4.5 | ✓ |
| Focus ring `--focus-ring-color` / `--surface-app` | **4.56** | `#60A5FA`/`#0F172A` **đo ở `U47-4`** | 3 (UI) | ✓ / chờ đo |

> Cặp "chờ đo" ghi rõ để `a11y` đo ở `U47-4`; không suy đoán. `--border` (1.23/1.41) chỉ là **trang trí** (card/divider), không đủ ranh giới
> control (`02` §4.3).

---

## §4. Hành vi

### 4.1 Bàn phím

| Bề mặt | Phím | Hành vi |
|---|---|---|
| Toàn app | `Tab` đầu tiên | focus **skip-link** → `Enter` nhảy `<main id="main">` |
| Topbar | `Tab` | brand → BusinessSwitcher → tìm kiếm → user menu |
| CommandPalette | `Ctrl/Cmd+K` | mở/đóng (toggle) từ bất kỳ đâu trong `[business]` |
| CommandPalette | `↑`/`↓`, `Home`/`End` | di chuyển kết quả (cmdk) |
| CommandPalette | `Enter` | chọn lệnh (`onSelect`) + đóng |
| CommandPalette | `Esc` | đóng + **trả focus** về trigger |
| CommandPalette | `Tab`/`Shift+Tab` | kẹp trong `Dialog` (focus trap) |
| UserMenu | `Enter`/`Space` mở; `Esc` đóng; `↑`/`↓` di chuyển; `Home`/`End` | DropdownMenu Radix; chọn mật độ ⇒ đóng |
| BusinessSwitcher | `Enter`/`Space` mở; `↑`/`↓`; `Enter` chọn; `Esc` | DropdownMenu |
| Sidebar nhóm | `Enter`/`Space`; `↑`/`↓` giữa trigger; `Home`/`End` | mở/gập (`04b` §4) |
| Sidebar mục | `Tab`; `Enter` | điều hướng (`renderLink`) |
| Sidebar thu gọn | `Tab` | mục hiện tooltip khi focus (không chỉ hover) |
| Drawer (<1024) — đề xuất — Q4 | `Esc` | đóng + trả focus |

Mỗi dòng là yêu cầu `user-event` (Vitest) hoặc Playwright.

### 4.2 Chuột & trạng thái

- Click ngoài palette/menu ⇒ đóng (Radix); click ngoài không đóng **sai** khi đang trong thao tác (không áp dụng).
- Mật độ: chọn xong menu đóng, `<html data-density>` đổi sau server action; **không** mất vị trí cuộn (giữ `scroll` — đề xuất; đo ở `U47-4`).
- Theme: click mục disabled **không** phản hồi (native disabled).

### 4.3 Màn hẹp

- **≥1280px**: chính; sidebar 256/64 theo cookie.
- **1024px ≤ w < 1280px**: giữ 256/64; kiểm không tràn (`scrollWidth ≤ clientWidth`), `<main>` ≥ 600px.
- **<1024px** (đề xuất, §1.5 Q4): sidebar thành **drawer** (nút hamburger trên topbar), backdrop, `Esc`/backdrop đóng, focus trap, trả focus.
  Topbar ẩn tên DN nếu chật (ưu tiên tìm kiếm + avatar).

### 4.4 Quyền (ẩn ≠ kiểm quyền)

- App lọc menu + `<Can>` chỉ **trải nghiệm**; server vẫn kiểm route/action (F9). Ẩn mục không thay quyền.
- `<Can>` fail-closed khi thiếu `granted`.

### 4.5 Reduced motion / in

- Accordion/tooltip/menu dùng `--motion-*`; `prefers-reduced-motion` ⇒ ~0 (`02` §3.6–3.9). Spinner palette (nếu có) tôn trọng reduce.
- In: `@media print` giữ `globals.css:108-130`; `bill/print` không phụ thuộc JS (BR-21). Topbar/sidebar ẩn khi in (đã có `aside/header`).

### 4.6 Danh sách selector/URL **không được bỏ** (X4)

| Selector / URL | Dùng ở | Nguồn |
|---|---|---|
| `input[name="username"]`, `input[name="password"]`, `role=button "Đăng nhập"` | login | `e2e/support/ui.ts:16-18` |
| `heading "Tổng quan"` · `"Tạo phiếu kho"` · `"Bán lẻ tại quầy"` | dashboard / bill-new / POS | `e2e/**` |
| `button "Lưu phiếu (Nháp)"` · `button "Ghi sổ phiếu"` · nhãn `Lưu (F9)` · `In` | kho / POS / in | `03-nhap-kho.spec.ts`, Phụ lục B |
| `tr[data-pos-dong]`, `[data-pos-tab]`, `[data-pos-tab-active]`, `[data-pos-tab-moi]`, `[data-pos-dong-bo]`, `div.nh-card` | POS | `PosTerminal.tsx` |
| `div.p-4` + text `"HOÁ ĐƠN BÁN LẺ"` | in hoá đơn bán lẻ | `05-in.spec.ts:32` |
| `tbody tr` lọc theo text (mã SP, SKU, số phiếu) | DS sản phẩm/tồn/phiếu | `02/03/04.spec.ts` |
| URL: `/{business}/…`; query `q,status,page,direction,mode,warehouseId,from,to,sku,ngay,tab,kind,ids` | 6 màn + toàn app | `00-kiem-ke.md` §2.2 |
| `e2e/support/ui.ts:11-12,20` (`duong`, `toHaveURL`) | toàn bộ E2E | — |

- **`ProductPicker` (`D-367`):** placeholder `"Tìm sản phẩm …"` và nút kết quả (`role="button"`) **không** thuộc danh sách bảo vệ — nay nằm
  trong popover `Combobox`, kết quả là `role="option"` ⇒ E2E được cập nhật cách chọn (`03-nhap-kho.spec.ts`); các selector còn lại trong
  bảng trên vẫn bảo vệ **nguyên**.

Thêm `data-testid` mới (§3.9) **không** phá selector cũ. Buộc đổi một mục trên ⇒ **dừng, báo ORCH** (D5, QA quyết).

---

## §5. Nội dung

### 5.1 Khoá i18n (`shell` — namespace `menu` đã có)

| Khoá | `vi` | `en` |
|---|---|---|
| `shell.businessLabel` (đã có) | Doanh nghiệp | Business |
| `shell.businessSwitcher.aria` | Chọn doanh nghiệp | Switch business |
| `shell.search.placeholder` | Tìm kiếm… | Search… |
| `shell.search.aria` | Mở tìm kiếm (Ctrl K) | Open search (Ctrl K) |
| `shell.commandPalette.title` | Tìm kiếm & lệnh | Search & commands |
| `shell.commandPalette.empty` | Không có kết quả | No results |
| `shell.commandPalette.group.navigation` | Điều hướng | Navigation |
| `shell.commandPalette.group.display` | Hiển thị | Display |
| `shell.commandPalette.hint` | ↑↓ di chuyển · Enter chọn · Esc đóng | ↑↓ to move · Enter to select · Esc to close |
| `shell.userMenu.aria` | Menu người dùng | User menu |
| `shell.userMenu.density` | Mật độ | Density |
| `shell.userMenu.theme` | Giao diện | Theme |
| `shell.userMenu.themeDisabled` | Áp dụng từ WP-51 | Available from WP-51 |
| `shell.userMenu.language` | Ngôn ngữ | Language |
| `shell.density.comfortable` | Comfortable | Comfortable |
| `shell.density.compact` | Compact | Compact |
| `shell.theme.light` | Sáng | Light |
| `shell.theme.dark` | Tối | Dark |
| `shell.commandPalette.close` | Đóng | Close |
| `shell.skipToContent` | Bỏ qua tới nội dung | Skip to content |
| `shell.sidebar.nav` | Điều hướng chính | Main navigation |
| `shell.sidebar.empty` | Không có mục nào được phép | No permitted items |
| `shell.expandMenu` (**đã có** — dùng lại, 0 khoá mới) | Mở rộng menu | Expand menu |
| `shell.collapseMenu` (**đã có** — dùng lại, 0 khoá mới) | Thu gọn menu | Collapse menu |
| `shell.logout` (**đã có**) | Đăng xuất | Log out |

- **`vi` giữ nguyên văn** các chuỗi đang hiện ("Đăng xuất", "Mật độ", "Giao diện", "Sáng", "Tối", "Comfortable", "Compact") để BR-13
  `vi` 0 pixel ngoài chuỗi mới. Khoá ASCII, không dấu (`03-i18n.md` BR-10).
- **`en`** theo thuật ngữ `03-i18n.md` §5.1 (Title Case nhãn, sentence case câu); `POS`, `SKU`, `VAT`, `Dashboard`, `Admin` không dịch.
- Menu nhãn: giữ khoá `menu.group.*` / `menu.item.*` / `menu.note.*` đã có (`03-i18n.md` §3.3); không đổi giá trị `vi`.
- **Khoá đã có (KHÔNG tạo lại):** `shell.businessLabel`, `shell.logout`, `shell.expandMenu`, `shell.collapseMenu`, `menu.*`; **4 khoá ghi
  "(đã có)" trong bảng là dùng lại**, không tạo lại; khoá **mới** là các dòng không ghi "(đã có)" (bổ sung `shell.commandPalette.title/empty/close`,
  `shell.search.*`, `shell.userMenu.*`, `shell.skipToContent`, `shell.sidebar.nav/empty`).

### 5.2 Thông điệp/định dạng

- **Empty ≠ error:** danh sách rỗng ⇒ `labels.empty`; rỗng do lọc ⇒ `labels.emptyFiltered` + "Xoá lọc"; lỗi tải ⇒ `labels.error` + "Thử lại"
  (`05` §5). Palette rỗng ⇒ `shell.commandPalette.empty`, **không** phải lỗi.
- **Định dạng** (không đổi ở `WP-47`): tiền `vi` dấu chấm `1.470.000` (`D-347`), số lượng 3 lẻ, ngày `dd/MM/YYYY`, giờ `HH:mm`, múi giờ
  `Asia/Ho_Chi_Minh`; `₫` chỉ ở tổng. `format` đã nhận `locale` (`03-i18n.md` §6.2).
- **`report/inventory`** `daCoDuLieu=false` ⇒ "—" (`empty`), **không** "0" và **không** error (giữ `page.tsx` hiện trạng).

---

## §6. API component

> Tất cả component ở `packages/ui` là **trình bày/controlled**, `labels` **bắt buộc** ở phần có chuỗi (D-353). App (`apps/admin-web`) cấp
> dữ liệu/hàm/`renderLink`/slot server-action. `net`/`next-intl` **không** vào gói.

### 6.1 `AppShell`

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `topbar` | `ReactNode` | — | slot `<header>` (thường là `Topbar`) |
| `sidebar` | `ReactNode` | — | slot `<aside>` (thường là `Sidebar`) |
| `children` | `ReactNode` | — | đặt trong `<main id={mainId} tabIndex={-1}>` |
| `skipLink` | `{ href?: string; label: string }` | — | `href` mặc định `#main`; `label` bắt buộc |
| `mainId` | `string` | `"main"` | trùng `id` đích skip-link |
| `asideLabel` | `string?` | — | `aria-label` của `<aside>` nếu app không đặt |

Không hỗ trợ: theme/density provider, đọc cookie, fetch.

### 6.2 `Topbar`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `brand` | `ReactNode?` | chữ `APP_NAME` (không logo Nhanh) |
| `businessSwitcher` | `ReactNode?` | `BusinessSwitcher` hoặc nhãn tĩnh |
| `search` | `{ label: string; hotkey?: string[]; shortcut?: string; onOpen: () => void }?` | render nút + `Kbd`; `shortcut` = `aria-keyshortcuts` |
| `userMenu` | `ReactNode?` | `UserMenu` |
| `labels` | `{ businessLabel?: string }` | nếu không dùng slot con |

### 6.3 `BusinessSwitcher`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `businesses` | `{ id: string; name: string }[]` | ≥1 |
| `currentId` | `string` | DN đang chọn |
| `onSwitch` | `(id: string) => void` | chỉ gọi khi `>1` |
| `labels` | `{ label: string; aria: string; current?: string }` | `aria` = tên nút |

`businesses.length === 1` ⇒ nhãn tĩnh, **không** render nút mở. Nhiều DN ⇒ các mục là **`RadioItem`** của `DropdownMenu` T1 (additive,
xem §1.2) ⇒ `role="menuitemradio"` tự đúng, không tự viết `role`. Không hỗ trợ: tải danh sách DN (app cấp), nhiều tầng.

### 6.4 `CommandPalette`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `open` / `onOpenChange` | `boolean` / `(v: boolean) => void` | controlled |
| `groups` | `{ id: string; heading: string; items: { id: string; label: string; keywords?: string; icon?: ReactNode; disabled?: boolean }[] }[]` | app cấp; đã lọc quyền |
| `onSelect` | `(id: string) => void` | app điều hướng |
| `hotkey` | `string[]?` | mặc định `["Ctrl","K"]`; cài listener toàn cục khi mount |
| `labels` | `{ title; placeholder; empty; close; hint?; groupIds? }` | bắt buộc (`close` = `shell.commandPalette.close`) |

Dùng `cmdk 1.1.1` + `Dialog` + `Kbd`. **Thân kết quả nạp động** (`React.lazy(() => import("./CommandPaletteBody"))` + `Suspense`),
hotkey/trigger eager; **không** export `CommandPaletteBody` từ `src/index.ts`; bỏ lazy phải có số đo `kiem-ngan-sach-bundle.ps1`
(`01` §15.4/R28). Không hỗ trợ: tìm dữ liệu/gọi API, giữ lịch sử tìm.

### 6.5 `UserMenu`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `name` | `string?` | hiện cạnh avatar |
| `avatarText` | `string?` | initials (fallback `?`) |
| `density` | `"comfortable" \| "compact"` | — |
| `onDensityChange` | `(d: Density) => void` | app ghi cookie |
| `theme` | `"light" \| "dark"` | — |
| `themeEnabled` | `boolean` | `false` ⇒ disabled (`D-344`) |
| `onThemeChange?` | `(t: Theme) => void` | không gọi khi disabled |
| `languageSlot?` | `ReactNode` | **không render** mặc định (§1.5 Q1) |
| `logoutSlot` | `ReactNode` | form server action ở app (bắt buộc) |
| `labels` | xem §5.1 | bắt buộc |

Nhóm mật độ/theme dùng **`RadioGroup`/`RadioItem`** của `DropdownMenu` T1 (additive, §1.2) ⇒ `role="menuitemradio"` + `aria-checked`,
không tự viết `role`.

### 6.6 `Sidebar`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `groups` | `{ id; label; items: { id; label; href; icon?: ReactNode; active?: boolean; disabled?: boolean; note?: string }[] }[]` | app đã lọc quyền + ẩn nhóm rỗng |
| `collapsed?` / `defaultCollapsed?` / `onCollapsedChange?` | `boolean` | controlled hoặc uncontrolled (controlled **thắng** storage) |
| `collapsedStorageKey?` | `string` | **khoá do app cấp** (vd `nh:shell:collapsed:v1:<business>`); không mặc định; bật nhớ thu gọn (BR-07) |
| `storage?` | `UiStorage` | mặc định `window.localStorage` (client); SSR **luôn mở** (không đọc storage); `setItem` ném ⇒ bỏ qua |
| `renderLink?` | `(item, props) => ReactNode` | mặc định `<a>`; app truyền `next/link` |
| `labels` | `{ expand; collapse; nav; empty }` | bắt buộc; `expand`←`shell.expandMenu`, `collapse`←`shell.collapseMenu` (khoá đã có) |

Dùng `Accordion`/`Collapsible` (`04b` #30) + `Tooltip`. Không hỗ trợ: biết quyền, đọc URL/`usePathname` (app tính `active`), icon tự chọn.

### 6.7 `Can` (PermissionGate)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `permission` | `string` | mã quyền |
| `granted` | `ReadonlySet<string> \| string[]` | app cấp (từ `getGrantedPermissions`); thiếu ⇒ fail-closed |
| `fallback?` | `ReactNode` | mặc định `null`; 7 chỗ P-14 giữ câu "Cần quyền …" |

### 6.8 Cái **KHÔNG** hỗ trợ (ghi để khỏi hứa)

- **Không** gọi API/fetch (kể cả tìm kiếm dữ liệu; ProductPicker giữ T3 ở app).
- **Không** import `next-intl`/`next/navigation`/`next/link` (app cấp `labels`/`renderLink`).
- **Không** server action trong gói (`signOut` ở app qua `logoutSlot`).
- **Không** bật theme tối app-wide (tới `WP-51`), không `next-themes`.
- **Không** thông báo/trợ giúp/hồ sơ/đổi mật khẩu (inbox); không RTL; không đa DN tải động.
- **Không** đổi `data-testid`/URL/hành vi nghiệp vụ.

---

## §7. Danh sách ảnh dự kiến đổi

> Căn cứ duy nhất để `qa`/`U47-4` chấp nhận khác biệt ảnh. Mọi khác biệt **ngoài** danh sách ⇒ **đỏ**. Ảnh chuẩn chỉ cập nhật **đúng**
> các mục dưới. Ảnh **tối/compact** chỉ có trong **Storybook**, không nằm trong ảnh route sáng.

### 7.1 Route — ổn định "shell dùng chung" (26 route `/{business}/**`)

Shell mới (Topbar có BusinessSwitcher/tìm kiếm/avatar menu; Sidebar dưới topbar + Accordion/icon) xuất hiện trên **mọi** route `[business]`.
Vì vậy **26** ảnh route sáng dưới đây khác ảnh chuẩn **chỉ ở vùng topbar/sidebar**:

| Nhóm | Route |
|---|---|
| Thí điểm (6) | `inventory/bill`, `inventory/bill/new`, `inventory/bill/[id]`, `inventory/bill/print`, `product/inventory`, `report/inventory` — xem thêm §7.2 |
| Còn lại (20) | `/{business}` (dashboard), `product/item`, `order/manage`, `order/manage/[id]`, `pos/bill`, `pos/bill/list`, `pos/return`, `print/bill/[id]`, `customer/list`, `customer/[id]`, `settings/staff`, `report/revenue`, `promotion`, `promotion/new`, `promotion/[id]`, `notifications/templates`, `notifications/templates/new`, `notifications/templates/[id]`, `notifications/queue`, `notifications/batches` |

- **`/login` và `/` (redirect):** **không** dùng shell `[business]` ⇒ **0 ảnh** đổi.
- **Yêu cầu đo:** phần `<main>` (nội dung) của 20 route còn lại phải **0 px** so với ảnh chuẩn (diff vùng nội dung = 0; mọi khác biệt phải
  nằm trong dải topbar/sidebar). Nếu nội dung xê dịch (do đổi 52px/padding) ⇒ **lỗi**, không phải thay đổi được chấp nhận.
- **`en-03-dashboard.png`:** bản `en` của **cùng route** `/{business}` (dashboard), baseline đã có từ `04-i18n`; shell đổi vùng khung,
  `<main>` **0 px** ⇒ đổi **cùng lý do** §7.1, **không** phải nguồn khác biệt mới (không tăng số route, chỉ thêm bản locale `en`).
- **Câu hỏi phạm vi** (nếu ORCH/người muốn ngoài 6 màn **0 px tuyệt đối** cả shell): xem §1.5 Q6 — (b) là bỏ affordance mới, cần `D-xx`.

### 7.2 Thân 6 màn thí điểm — mục tiêu **0 px** + ngoại lệ được phép

Các pattern T2 được dựng để tái tạo `.nh-*` (cùng token). Khác biệt **được phép** (do hợp đồng primitive/pattern đã duyệt):

| # | Route | Khác biệt được phép | Lý do |
|---|---|---|---|
| 1 | `inventory/bill` | tab active: chữ `--primary` → `--link-text` (3.68 → 4.90); nhãn cột 14px → 13px; `Card` có `--shadow-sm`; nút/ô dùng primitive (cùng token) | AA tab (`05` §6.4), `04b` BR-30, BR-31 |
| 2 | `inventory/bill/new` | `Card`/`DetailLayout` bóng thẻ; ô dòng có nhãn (không đổi hình); `Button`/`Input` primitive (cùng 36px) | BR-31, A-04 |
| 3 | `inventory/bill/[id]` | `Card` bóng; `DescriptionList` (cùng cột); `Badge` (cùng tông) | BR-31, `04b` #34 |
| 4 | `inventory/bill/print` | **giữ nguyên** `div`/`nh-card` không bóng (không dùng `Card` bóng) ⇒ **0 px** bản in | BR-21 |
| 5 | `product/inventory` | form lọc dùng `FilterBar` (cùng control); `Card` bóng; nhãn cột 13px | BR-30/31 |
| 6 | `report/inventory` | `StatCard` (số 24px tabular giữ) + `Card` bóng; nhãn cột 13px | `05` §6.11, BR-30/31 |

- Mọi khác biệt thân màn **khác** bảng trên ⇒ **đỏ**. `qa` có thể so vùng `<main>` với ảnh cũ (khuyến nghị) để tách khỏi §7.1.

### 7.3 Story mới (baseline mới — sáng + tối + compact)

| Story | Trạng thái chụp |
|---|---|
| `Patterns/AppShell` (`Default`, `Dark`, `Compact`) | sáng/tối/compact |
| `Patterns/Topbar` (đủ 1 DN / nhiều DN / có palette mở) | sáng/tối/compact |
| `Patterns/BusinessSwitcher` (`Single`, `Multi` + menu mở) | sáng/tối |
| `Patterns/CommandPalette` (`Open`, `Empty`, `Narrow`) | sáng/tối/compact |
| `Patterns/UserMenu` (`Open`, `ThemeDisabled`, `WithLanguageSlot`) | sáng/tối |
| `Patterns/Sidebar` (`Expanded`, `Collapsed`, `ActiveItem`, `GroupCollapsed`) | sáng/tối/compact |
| `Patterns/PermissionGate` (`Allowed`, `Denied`, `DeniedWithFallback`) | sáng/tối |

- Story **chỉ** dùng dữ liệu giả; **0** asset/logo Nhanh. `AppShell`/`SkipLink` cần story có skip-link **đang focus** (để chụp trạng thái hiện).
- **Không** chụp route tối/compact (app phát sáng tới `WP-51`, BR-19).

### 7.4 Không phải nguồn khác biệt

- **Dải công tắc Topbar** (`ThemeDensityControls`): đã gỡ ở `D-346` trước baseline hiện tại ⇒ **0 px**; **không** dùng làm lý do đổi ảnh.
- Theme/mật độ: nằm trong `UserMenu`, **đóng mặc định** ⇒ không chiếm pixel khi đóng.
- `vi` các nhãn cũ giữ nguyên văn (BR-13) ⇒ chuỗi không phải nguồn khác biệt; baseline route `en` **duy nhất** là `en-03-dashboard`
  (`04-i18n`, cùng route dashboard, chỉ khác locale) — không phải nguồn khác biệt mới, đổi cùng lý do khung shell §7.1.

---

## §8. Đánh giá thí điểm (`U47-4`)

> Số đo **máy của phiên N159** (không suy đoán). Nguồn: cổng `qa`/`a11y`/`rev` + Playwright/axe/i18n.

### 8.1 Cổng (đo phiên)

| Nhóm | Kết quả |
|---|---|
| E2E `tools/e2e.ps1` | **8/8** |
| Visual Playwright | **59/59**, **0 PNG đổi** ở vòng 2; **27 baseline route** = đúng **26 route §7.1** + `en-03-dashboard` |
| Thân `<main>` | 20 route ngoài thí điểm **0 px** (best `dx=dy=0`); 6 màn thí điểm chỉ lệch ngoại lệ §7.2; `#11` bản in `main > 32` = **0** |
| Unit `@ecommerce/ui` / `admin-web` | **804/804** · **63/63** |
| i18n | **509 = 509** |
| `gen:api` | **0 drift** (`schema.d.ts` không đổi) |
| `contrast` | **14/14** sáng · **28/28** tối |
| Hooks | **49/49** |

### 8.2 a11y (`UI-47-a11y.md` — PASS, P1=0)

- `label-content-name-mismatch` route: serious **26 → 0** sau vá **A-01** (aria-only: `Topbar` `aria-label` chứa hotkey, `UserMenu`
  `aria-label` chứa tên).
- Story shell (7 pattern × light/dark/compact): **6/7 = 0** serious/critical. `BusinessSwitcher(--multi)` 1 serious/theme =
  `aria-hidden-focus` — **nợ có sẵn** (khớp UI-44 A-09, Radix modal; 1 DN chưa dùng ⇒ **không** phải hồi quy `WP-47`).

### 8.3 rev (`UI-47-review.md` — PASS, P1=0)

- D1–D8 **ĐẠT** (D8 env-skip `D-335`, CI Linux fail-closed); **0** hex/rgb; **0** gói mới; `schema.d.ts` **0** diff; token **không** rò client.

### 8.4 Độ giống Nhanh (đo)

- Topbar **52px** (BR-03), Sidebar **256/64** (BR-07), mật độ/tab/bảng theo `nhanh/01` §2.2 / `nhanh/04` §4.1.
- Lệch còn lại + lý do: **nợ token** (color-contrast — §8.5) và `aria-hidden-focus` Radix (menu nhiều DN).

### 8.5 Nợ còn lại (có chủ)

| Nợ | Số đo | Chủ |
|---|---|---|
| color-contrast | **24 viol/946 node** trên `inventory/bill` + `product/inventory` | nợ token `UI-41` (`ds`/`ux`) |
| scrollable-region-focusable | **2** (DataTable) | `ds` |
| critical `label` | **2 viol/110 node** ở `settings/staff` + `pos/bill` — **ngoài 6 màn** | `fe`/`WP-48` |
| aria-hidden-focus `BusinessSwitcher` | 1 serious/theme (menu nhiều DN) | `ds`/`rev` |

### 8.6 API pattern cần sửa trước `WP-48`

- **`FormField`** thay `Form`+`FormItem` (`D-366`, **0 gói mới**; app **không** có `react-hook-form`, gói **không** re-export `useForm`) —
  §3.9 hàng 2 đã ghi. Đề xuất: giữ `07` làm chuẩn; nếu `05`/`06` còn ví dụ `Form`+`FormItem` cho màn kiểu này thì sửa `06` §6 cùng lúc.
- **`ProductPicker` = `Combobox`** (`D-367`): ô tìm nằm trong popover, kết quả `role="option"`; E2E cập nhật selector (2 dòng
  `03-nhap-kho.spec.ts`).
- **Lộ ra khi ghép 6 màn:** `FormField` (nhãn/ARIA/hint/error) đủ cho `BillForm`; `EditableGrid` gánh lưới dòng hàng route 2 (**không**
  `DataTable`); `DataTable` gánh route 1/3/5/6; `DetailLayout` giữ rail 320. Đề xuất: ghi các ràng buộc này vào `06` (form) / `05` (bảng)
  trước `WP-48`; **không** đổi API gói ở `07`.

### 8.7 Kết luận

- `U47-4` **đạt DoD U3**. Mở `WP-48` **sau** khi `U47-5` G6 `-DayDu` **xanh** + `U47-n` người duyệt thẩm mỹ; **không trước**.

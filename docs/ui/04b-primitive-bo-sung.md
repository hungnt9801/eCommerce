# UI-44b — Primitive bổ sung (12): bảng, thẻ, thông báo, điều hướng, tiến trình, hiển thị dữ liệu

- **Mã:** `UI-44b` · **Trạng thái:** `Draft` (chờ `docrev` ở hàng `U44-k1`)
- **Ngày:** 29/11/2026 · **Người soạn:** ORCH theo yêu cầu chủ dự án (rà soát toàn bộ thành phần UI —
  [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) §1.1); `ux` đối chiếu + vá ở `U44-k1`.
- **Nguồn:** tệp gốc [`04-primitive.md`](04-primitive.md) (24 primitive, BR-01…BR-28, quy ước §3.1 — **áp nguyên** cho 12 primitive dưới đây) ·
  token [`02-token.md`](02-token.md) sau vá `U44-v1` (S1–S5, `D-356`) · [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §3.3 §5 §6 ·
  [`00-kiem-ke.md`](00-kiem-ke.md) §4 (P-01, P-11, P-12) §6 (A-10, A-15, A-16, A-19) · `D-329` (`radix-ui 1.8.1` đã ghim).
- **Phạm vi dùng:** `ds` dựng ở `U44-k2` (sau `U44-v2`); `qa`/`a11y`/`rev` kiểm ở `U44-v3` cùng phần vá; người xem ở `U44-vn`.
- **Đặc tả, không phải mã.** Không đổi token T0 (dùng đúng whitelist `04` §3.1 + token S3/S4/S5); **0 gói mới** (§8).

---

## §1. Phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

Lấp các thành phần T1 mà màn nghiệp vụ và pattern T2 (`WP-45`…`WP-50`) cần nhưng 24 primitive của `04` chưa có, để pattern không phải tự
viết lại `<table>`, thẻ, thông báo inline, breadcrumb… bằng markup riêng (nguyên nhân của P-01/P-05/P-06/P-12 trong kiểm kê).

### 1.2 Trong phạm vi — đúng 12 primitive (đánh số tiếp `04` §1.2)

| # | Primitive | Thư viện nền | Dùng ở / vá nợ |
|---|---|---|---|
| 25 | `Table` (+ `TableHeader`, `TableBody`, `TableFooter`, `TableRow`, `TableHead`, `TableCell`, `TableCaption`) | native `<table>` + CSS | P-01 (16 nơi), M-08/M-09/M-10, nền cho `DataTable` (`WP-45`) |
| 26 | `Card` (+ `CardHeader`, `CardTitle`, `CardDescription`, `CardActions`, `CardContent`, `CardFooter`) | CSS | P-11, P-12, form 2 cột (`04-web` §6.2) |
| 27 | `Alert` (inline banner) | CSS | dashboard cảnh báo tồn, lỗi kết nối sàn (`chn-001`), HĐĐT (`einv-002`), A-10 |
| 28 | `Breadcrumb` (+ `BreadcrumbItem`, `BreadcrumbLink`, `BreadcrumbCurrent`) | `<nav>` + `<ol>` | PageHeader mọi màn chi tiết/sửa |
| 29 | `Progress` (thanh; `ProgressCircle` vòng nhỏ) | `radix-ui` (Progress) | nhập Excel (`rec-003`), đồng bộ kênh (`chn-004`), tải ảnh (`cat-003`) |
| 30 | `Accordion` (+ `Collapsible`) | `radix-ui` (Accordion, Collapsible) | 9 section form SP theo Type, FilterPanel nâng cao |
| 31 | `ToggleGroup` (kiểu `segmented`) | `radix-ui` (ToggleGroup) | chế độ quét mã POS, Nhập/Xuất, 7/30 ngày, lưới/danh sách |
| 32 | `Kbd` | `<kbd>` + CSS | phím tắt POS F1–F10, Ctrl+K, A-15 |
| 33 | `Steps` | `<ol>` + CSS | ký 2 bước (`sign-001`), kết nối sàn (`chn-001`), HĐĐT, nhập Excel |
| 34 | `DescriptionList` (+ `DescriptionItem`) | `<dl>` + CSS grid | chi tiết đơn/khách/phiếu/vận đơn |
| 35 | `Rating` | `radix-ui` (RadioGroup) khi chọn; `<span role="img">` khi chỉ đọc | duyệt đánh giá (`rev-001`) |
| 36 | `Link` | `<a>` + `Slot` (`asChild` cho `next/link`) | ID/mã trong bảng, breadcrumb, `--link-text` AA |

Mỗi primitive: `src/primitives/<Tên>/<Tên>.tsx` + `.css` + `.stories.tsx` (`Default` + `AllStates` sáng/tối/compact) + `.test.tsx`; xuất qua `src/index.ts`.

### 1.3 Ngoài phạm vi

- Sort/chọn dòng/ẩn cột/cột cố định/virtual — thuộc `DataTable` (`WP-45`); `Table` chỉ là bảng **trình bày** có ngữ nghĩa đúng.
- `Wizard` (giữ dữ liệu giữa bước) — `WP-46`; `Steps` chỉ **chỉ báo** bước.
- `StatCard`, `DetailLayout`, `Timeline`, `TreeView` — pattern T2 (`WP-45`, xem `00b` §1.2).
- Không token mới; không chuỗi hiển thị mặc định (BR-15 của `04`); không gọi API.

### 1.4 Tiêu chí chấp nhận (BR, đánh số tiếp `04`)

`04` BR-02…BR-24 (hex, token, a11y, story, test, export, prop bắt buộc…) **áp nguyên** cho 12 primitive này. Thêm:

- **BR-29 (Phạm vi 12 ⇒ tổng 36).** Đúng 12 primitive ở §1.2. Sau `U44-k2`:
  ```bash
  find packages/ui/src/primitives -name '*.stories.tsx' | wc -l   # = 36
  find packages/ui/src/primitives -name '*.test.tsx'    | wc -l   # >= 36
  ```
- **BR-30 (Table ngữ nghĩa + số đo Nhanh).** `<table>` thật (không `div role=grid`); `TableHead` có `scope="col"`; đầu bảng cao **36px**
  (`--table-header-h`), chữ **13px/600 màu `--text`** (M-10), dòng cao `var(--row-h)` (52/40), ô padding `var(--table-cell-py) var(--table-cell-px)`;
  hover dòng `--surface-row-hover`; dòng chọn `aria-selected="true"` nền `--primary-soft`; prop `numeric` trên `TableHead`/`TableCell` ⇒ căn phải +
  `font-variant-numeric: var(--font-variant-numeric)`; `TableFooter` cho dòng tổng (đậm 600); `stickyHeader` ⇒ `position: sticky; top: 0; z-index: var(--z-sticky)`.
  Kiểm: Vitest `getAllByRole('columnheader')` có `scope=col`; Playwright đo cao header = 36 và dòng 52/40 (comfortable/compact); `axe` 0.
- **BR-31 (Card).** Nền `--surface-card`, viền `1px solid var(--border-card)`, `--shadow-sm`, radius `--radius`, padding `--space-4` (16);
  `CardTitle` render heading theo prop `as` (`h2`…`h4`, mặc định `h3`), 16px/600 + `letter-spacing: var(--tracking-tight)`; `CardActions` căn phải đầu thẻ.
  Kiểm: story có thẻ lồng trên `--surface-app`; Vitest heading level theo `as`.
- **BR-32 (Alert).** `tone`: `info|success|warning|danger` dùng cặp `-soft`/`-on-soft` + viền `1px solid var(--<tone>-border-soft)`; icon đầu 20px (do bên gọi truyền
  qua `icon`), `title?`, nội dung, `actions?`, `onDismiss?` (nút đóng là `IconButton` với `labels.dismiss` **bắt buộc** khi có `onDismiss`).
  `tone="danger"|"warning"` ⇒ `role="alert"`; `info|success` ⇒ `role="status"` (vá A-10). Kiểm: Vitest vai trò theo tone; `tsc` âm khi thiếu `labels.dismiss`.
- **BR-33 (Breadcrumb).** `<nav aria-label={labels.nav}>` (bắt buộc) + `<ol>`; mục cuối `aria-current="page"`, không phải link; dấu phân cách
  là phần tử `aria-hidden`; mục dài cắt `…` + `title`. Kiểm: Vitest `aria-current`; `axe` 0.
- **BR-34 (Progress).** Radix Progress: `value` 0–100 hoặc `null` (không xác định ⇒ dải chạy, tôn trọng `prefers-reduced-motion`);
  `label` **bắt buộc** (nối `aria-labelledby`), `showValue?` hiện `n%` tabular; tông `primary|success|danger`. `ProgressCircle` 16/20px cho trong nút/ô.
  Kiểm: Vitest `aria-valuenow`/`aria-valuemax`; `tsc` âm khi thiếu `label`.
- **BR-35 (Accordion/Collapsible).** Radix: `type="single"|"multiple"`, `collapsible`; trigger là `<button>` trong heading (`as` h2…h4), mũi tên xoay
  `--motion-base`; nội dung mở/gập không nhảy bố cục. Bàn phím §4. Kiểm: `user-event` Enter/Space mở, `aria-expanded` đổi; `axe` 0.
- **BR-36 (ToggleGroup segmented).** Radix ToggleGroup `type="single"` (mặc định) / `"multiple"`; nhóm có `aria-label` **bắt buộc**; mục chọn nền `--surface`
  + `--shadow-sm` trên rãnh `--surface-alt`; cao `var(--control-h)`; `size="sm"` 32. Mũi tên trái/phải di chuyển, `Space/Enter` chọn. Kiểm: `user-event` + `aria-pressed`/`data-state`.
- **BR-37 (Kbd).** `<kbd>` viền `--border-strong` 1px + đáy 2px, nền `--surface`, chữ `--font-size-xs` 12px, `font-variant-numeric`; `keys` mảng ⇒ nối bằng phần tử
  `aria-hidden` "+" và có văn bản thay thế đọc được (vd `Ctrl + K`). Kiểm: Vitest text truy cập; story có tổ hợp phím.
- **BR-38 (Steps).** `<ol>` với `aria-label` **bắt buộc**; mỗi bước `status`: `complete|current|upcoming|error`; bước hiện tại `aria-current="step"`;
  `orientation` ngang/dọc; số bước tabular; trạng thái **không** chỉ bằng màu (icon check/×, chữ `labels.status*` cho screen reader). Kiểm: Vitest `aria-current="step"`; `axe` 0.
- **BR-39 (DescriptionList).** `<dl>` + cặp `<dt>`/`<dd>`; `columns` 1/2/3 (CSS grid, ≤ 1024px về 1 cột); nhãn `--text-muted-strong` 13px, giá trị `--text` 14px;
  `DescriptionItem.numeric` ⇒ tabular, căn trái (danh sách dọc) ; giá trị rỗng do bên gọi truyền (không tự in "—"). Kiểm: Vitest vai trò `term`/`definition`.
- **BR-40 (Rating + Link).** `Rating`: `value` 0–5 (bước 1; chỉ đọc cho phép 0.5), sao 16/20px màu `--warning` (trang trí) + văn bản thay thế `labels.value(n)` **bắt buộc**;
  chế độ chọn = RadioGroup (mũi tên đổi sao). `Link`: chữ `--link-text` (AA), hover `--link-hover` + gạch chân, `external` ⇒ `target="_blank" rel="noopener noreferrer"`
  + icon 12px + `labels.external` cho screen reader; `asChild` cho `next/link`. Kiểm: Vitest `rel`; `tsc` âm khi thiếu `labels`; `axe` 0.

---

## §2. Đối chiếu Nhanh

| Mục | Số đo Nhanh | Primitive |
|---|---|---|
| Đầu bảng | cao 36px (`01` §2.2, M-08) | `Table` 36px, 13px/600 `--text` (M-10 — chuẩn hoá 12 nơi bảng tự chế) |
| Ô bảng | dọc 12 / ngang 20 (`01` §2.1, M-09) | giữ `--table-cell-py` 8 / `-px` 20 như `.nh-table` (WP-42 chốt; M-09 vẫn là nợ đo, không đổi ở đây) |
| Dòng hover | `#F8FAFC` (`04-web` §6.1) | `--surface-row-hover` |
| Thẻ | nền trắng, viền `#DEE2E6` (M-23) | `--surface-card` + `--border-card` (S3 `#E2E8F0`) + `--shadow-sm` |
| Phím tắt POS | F1/F3/F4/F6/F8/F9/F10 (`04-web` §6.3) | `Kbd` |

## §3. Giải phẫu (rút gọn — quy ước chung `04` §3.1)

- **`Table`**: `table-layout: auto`, `border-collapse: separate; border-spacing: 0`; viền dưới mỗi dòng `1px solid var(--border)`; `TableCaption` ẩn trực quan được (`visuallyHidden`).
  Bọc ngoài `TableContainer` (overflow-x auto, viền `--border-card`, radius `--radius`) khi bảng rộng.
- **`Card`**: `CardHeader` flex `space-between`, gap `--space-3`; `CardFooter` viền trên `--border`, căn phải hành động.
- **`Alert`**: flex, gap `--space-3`, padding `--space-3 --space-4`, radius `--radius`; nút đóng góc phải.
- **`Breadcrumb`**: 13px, `--text-muted-strong`; link `--link-text`; phân cách `/` hoặc chevron 12px.
- **`Progress`**: rãnh cao 6px (`sm` 4px) nền `--surface-alt`, dải `--action-primary` (tông `primary` dùng `--link`), radius `--radius-full`.
- **`Accordion`**: trigger cao `var(--control-h)`, 14px/600, viền dưới `--border`; nội dung padding `--space-4 0`.
- **`ToggleGroup`**: rãnh padding 2px, radius `--radius`; mục radius `--radius-sm`, 14px/500.
- **`Kbd`**: min-width 20px, cao 20px, padding `0 var(--space-1)`, radius `--radius-sm`.
- **`Steps`**: vòng 24px (số hoặc icon), nối bằng vạch 2px `--border` (đã qua: `--action-primary`); nhãn 14px/500, mô tả 13px `--text-muted-strong`.
- **`DescriptionList`**: hàng gap `--space-3`, cột gap `--space-6`.
- **`Rating`**: sao SVG nội tuyến (không icon font), rỗng = viền `--border-strong`.
- **`Link`**: không đổi cỡ chữ; `:focus-visible` theo `04` §3.1 (outline).

### 3.1 Ma trận trạng thái

| Primitive | default | hover | focus-visible | active/chọn | disabled | khác |
|---|---|---|---|---|---|---|
| Table | ✓ | dòng `--surface-row-hover` (khi `interactive`) | dòng `tabIndex` khi `interactive` | `aria-selected` | — | `stickyHeader`, `numeric` |
| Alert | ✓ | — | nút đóng | — | — | 4 tông |
| Breadcrumb / Link | ✓ | gạch chân | outline | — | `aria-disabled` (Link) | `external` |
| Progress | ✓ | — | — | — | — | không xác định |
| Accordion | ✓ | nền `--action-secondary-hover-bg` | outline | mở | ✓ | — |
| ToggleGroup | ✓ | nền nhạt | outline | chọn | ✓ | — |
| Steps | ✓ | (bước bấm được) | outline | `current` | `upcoming` | `error` |
| Rating | ✓ | sao tô thử | outline | chọn | `readOnly` | — |

## §4. Bàn phím

| Primitive | Phím | Hành vi |
|---|---|---|
| Accordion | `Enter`/`Space`; `ArrowUp/Down`; `Home/End` | mở/gập; chuyển trigger (Radix) |
| Collapsible | `Enter`/`Space` | mở/gập |
| ToggleGroup | `ArrowLeft/Right`; `Home/End`; `Space/Enter` | di chuyển (roving tabindex); chọn |
| Rating (chọn) | `Arrow*` | đổi giá trị (RadioGroup) |
| Table `interactive` | `Tab` tới dòng; `Enter` | kích hoạt `onRowActivate` (vá A-01 ở pattern) |
| Breadcrumb/Link/Steps (bấm được) | `Tab`; `Enter` | điều hướng |

Mỗi dòng là yêu cầu test `user-event` (như `04` §4.1).

## §5. Nội dung (nhãn qua props — BR-15)

Bắt buộc ở kiểu TS: `Alert.labels.dismiss` (khi `onDismiss`), `Breadcrumb.labels.nav`, `Progress.label`, `ToggleGroup["aria-label"]`, `Steps["aria-label"]`
+ `labels.statusComplete|statusCurrent|statusError`, `Rating.labels.value`, `Link.labels.external` (khi `external`). Chuỗi mẫu chỉ trong story/test.

## §6. API (props chính)

| Primitive | Props |
|---|---|
| `Table` | `density?` (theo `[data-density]`), `stickyHeader?`, `interactive?`; `TableRow.selected?`, `onActivate?`; `TableHead.numeric?`, `sort?: "asc"\|"desc"\|"none"` (**chỉ hiển thị** `aria-sort`, không tự sort); `TableCell.numeric?` |
| `Card` | `as?`; `CardTitle.as?: "h2"\|"h3"\|"h4"`; `padding?: "md"\|"none"` |
| `Alert` | `tone`, `title?`, `icon?`, `actions?`, `onDismiss?`, `labels?.dismiss` |
| `Breadcrumb` | `items: {label, href?}[]` hoặc children; `labels.nav`; `maxItems?` (gộp giữa thành `…` DropdownMenu) |
| `Progress` | `value: number\|null`, `max?=100`, `label`, `showValue?`, `tone?`, `size?: "sm"\|"md"`; `ProgressCircle` cùng props + `size: 16\|20` |
| `Accordion` | Radix `type`, `value`/`defaultValue`/`onValueChange`, `collapsible`; `AccordionItem.title`, `headingAs?` |
| `ToggleGroup` | Radix `type`, `value`/`onValueChange`, `aria-label`, `size?`; `ToggleGroupItem.value`, `icon?` |
| `Kbd` | `keys?: string[]` hoặc children |
| `Steps` | `items: {title, description?, status}[]`, `orientation?`, `aria-label`, `labels`, `onStepClick?` |
| `DescriptionList` | `columns?: 1\|2\|3`; `DescriptionItem.term`, `numeric?`, children = giá trị |
| `Rating` | `value`, `onValueChange?` (có ⇒ chế độ chọn), `readOnly?`, `size?`, `labels.value: (n) => string` |
| `Link` | `href`, `external?`, `asChild?`, `labels?.external` |

**Không hỗ trợ:** `Table` không sort/lọc/phân trang/chọn hàng loạt (để `DataTable`); `Steps` không giữ dữ liệu form; `Alert` không tự đóng theo thời gian
(việc của `Toast`); không màu tuỳ ý ngoài tông.

## §7. Ảnh dự kiến đổi

- **Story mới:** 12 × `AllStates` (sáng, comfortable) = **12 ảnh mới** thêm vào bộ so ảnh ở `U44-v3`.
- **Route `apps/admin-web`: 0 ảnh đổi do tệp này** (không chuyển màn, không token mới).
- `Showcase/DanhSachDonHang` (S6, `04` BR-27) **được phép** chuyển sang dùng `Table`/`Card`/`Breadcrumb` sau `U44-k2` — ảnh đã nằm trong danh sách mới của `04` §7.2.

## §8. Câu hỏi cho `decider` (`U44-k1`)

1. **Gói:** dự kiến **0 gói mới** — Accordion/Collapsible/Progress/ToggleGroup/RadioGroup/Slot đều trong `radix-ui 1.8.1` (`D-329`). `decider` xác nhận
   (hoặc ghi `D-xx` nếu cần thêm).
2. **Số primitive:** `04` BR-01/BR-23 đổi kỳ vọng thành 36 sau `U44-k2` (đã ghi chú ở `04`) — xác nhận không xung đột `D-348`…`D-356`.
3. **Whitelist token (`04` BR-03 / §3.1):** 12 primitive đọc thêm `--table-header-h`, `--table-cell-py`, `--table-cell-px` (đã có ở `02` §4 mật độ) và
   token S4/S5 `--<tone>-border-soft`, `--font-variant-numeric`, `--tracking-tight` — `ux` bổ sung vào whitelist `04` §3.1 ở `U44-k1` (không token mới).

# UI-44b — Primitive bổ sung (12): bảng, thẻ, thông báo, điều hướng, tiến trình, hiển thị dữ liệu

> Tài liệu **đặc tả UI** — **không** áp khung 16 mục / **không** chạy `check-feature-doc.ps1 -WP14` (khung đó chỉ cho `docs/features/**`).

- **Mã:** `UI-44b` · **Trạng thái:** **`DOC-OK`** ([`docs/reviews/UI-44b-docreview.md`](../reviews/UI-44b-docreview.md)) — đã vá nốt 2 P2 + 4 P3 doc-only sau vòng 2, không đổi verdict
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
| 35 | `Rating` | `radix-ui` (RadioGroup) khi chọn; `<span role="img">` khi chỉ đọc | 0–5 **kèm chế độ chọn (RadioGroup)** + chỉ-đọc (½ sao); **chưa có màn tiêu thụ** — nợ `D-357`, người quyết giữ/bỏ ở `U44-vn` |
| 36 | `Link` | `<a>` + `Slot` (`asChild` cho `next/link`) | ID/mã trong bảng, breadcrumb, `--link-text` AA |

Mỗi primitive: `src/primitives/<Tên>/<Tên>.tsx` + `.css` + `.stories.tsx` (`Default` + `AllStates` sáng/tối/compact) + `.test.tsx`; xuất qua `src/index.ts`.

> **`Rating`** hiển thị **0–5 kèm chế độ chọn (RadioGroup)** và chế độ **chỉ-đọc** (½ sao khi chỉ-đọc). `D-70` ③ đã bỏ `REV-001` ⇒ hiện **chưa có màn tiêu thụ** trong lộ trình; nợ theo `D-357` — người quyết **giữ/bỏ** ở `U44-vn` nếu vẫn chưa có consumer (giữ tổng **36**).

### 1.3 Ngoài phạm vi

- Sort/ẩn cột/cột cố định/virtual/**bulk-select** — thuộc `DataTable` (`WP-45`); `Table` chỉ là bảng **trình bày** có ngữ nghĩa đúng. `TableRow.selected` là **prop hiển thị do bên gọi điều khiển** (Table **không** giữ state, không tự chọn, không bulk action); Table chỉ render `aria-selected` + nền/vạch như BR-30.
- `Wizard` (giữ dữ liệu giữa bước) — `WP-46`; `Steps` chỉ **chỉ báo** bước.
- `StatCard`, `DetailLayout`, `Timeline`, `TreeView` — pattern T2 (`WP-45`, xem `00b` §1.2).
- Không token mới; không chuỗi hiển thị mặc định (BR-15 của `04`); không gọi API.

### 1.4 Tiêu chí chấp nhận (BR, đánh số tiếp `04`)

`04` BR-02…BR-28 (hex, token, a11y, story, test, export, prop bắt buộc…) **áp nguyên** cho 12 primitive này
(trừ BR-01 — phạm vi 24 thuộc tệp `04`). Thêm:

- **BR-29 (Phạm vi 12 ⇒ tổng 36).** Đúng 12 primitive ở §1.2. Sau `U44-k2`:
  ```bash
  find packages/ui/src/primitives -name '*.stories.tsx' | wc -l   # = 36
  find packages/ui/src/primitives -name '*.test.tsx'    | wc -l   # >= 36
  ```
- **BR-30 (Table ngữ nghĩa + số đo Nhanh).** `<table>` thật (không `div role=grid`); `TableHead` có `scope="col"`; đầu bảng cao **36px**
  (`--table-header-h`), chữ **13px/600 màu `--text`** (M-10), dòng cao `var(--row-h)` (52/40), ô padding `var(--table-cell-py) var(--table-cell-px)`;
  hover dòng `--surface-row-hover`; dòng `TableRow.selected` (**prop hiển thị do bên gọi điều khiển**) ⇒ `aria-selected="true"` + nền `--primary-soft` + vạch trái **theme-aware**
  `box-shadow: inset 2px 0 0 var(--action-primary)` (sáng) / `var(--link)` (tối); `interactive` ⇒ dòng `tabIndex=0` và `Enter` gọi `onActivate`. Prop `numeric` trên `TableHead`/`TableCell` ⇒ căn phải +
  `font-variant-numeric: var(--font-variant-numeric)`; `TableFooter` cho dòng tổng (đậm 600); `stickyHeader` ⇒ `position: sticky; top: 0; z-index: var(--z-sticky)`;
  `TableHead.sort` ⇒ render `aria-sort="ascending"|"descending"|"none"` (**chỉ hiển thị**, không tự sort — §6).
  Kiểm: Vitest `getAllByRole('columnheader')` có `scope=col` + `aria-sort` đúng prop; Playwright đo cao header = 36 và dòng 52/40 (comfortable/compact) +
  dòng chọn: vạch đo **trên nền `--primary-soft`** ≥3:1 cả 2 theme (§3.2; chốt ở `U44-v3`); `axe` 0.
  Note: `<tr role=row>` không phải control độc lập — `U44-v3` xác nhận role/aria cho hành động dòng (**ưu tiên** nút/link trong ô); A-01 vẫn là nợ pattern `WP-48`.
- **BR-31 (Card).** Nền `--surface-card`, viền `1px solid var(--border-card)`, `--shadow-sm`, radius `--radius`, padding `--space-4` (16);
  `CardTitle` render heading theo prop `as` (`h2`…`h4`, mặc định `h3`), 16px/600 + `letter-spacing: var(--tracking-tight)`; `CardActions` căn phải đầu thẻ.
  Kiểm: story có thẻ lồng trên `--surface-app`; Vitest heading level theo `as`.
- **BR-32 (Alert).** `tone`: `info|success|warning|danger` dùng cặp `-soft`/`-on-soft` + viền `1px solid var(--<tone>-border-soft)`; icon đầu 20px (do bên gọi truyền
  qua `icon`), `title?`, nội dung, `actions?`, `onDismiss?` (nút đóng là `IconButton` với `labels.dismiss` **bắt buộc** khi có `onDismiss`).
  `tone="danger"|"warning"` ⇒ `role="alert"`; `info|success` ⇒ `role="status"` (vá A-10). Kiểm: Vitest vai trò theo tone; `tsc` âm khi thiếu `labels.dismiss`.
- **BR-33 (Breadcrumb).** `<nav aria-label={aria-label}>` (**prop rời bắt buộc ở kiểu TS**, thống nhất `ToggleGroup`/`Steps`; **không** `labels.nav` — `D-353`/`D-357`) + `<ol>`; mục cuối `aria-current="page"`, không phải link; dấu phân cách
  là phần tử `aria-hidden`; mục dài cắt `…` + `title`. Kiểm: Vitest `aria-current`; `axe` 0.
- **BR-34 (Progress).** Radix Progress: `value` 0–100 hoặc `null` (không xác định ⇒ dải chạy, tôn trọng `prefers-reduced-motion`);
  `label` **bắt buộc** (nối `aria-labelledby`), `showValue?` hiện `n%` tabular; tông `primary|success|danger`. `ProgressCircle` 16/20px cho trong nút/ô.
  Kiểm: Vitest `aria-valuenow`/`aria-valuemax`; `tsc` âm khi thiếu `label`.
- **BR-35 (Accordion/Collapsible).** Radix: `type="single"|"multiple"`, `collapsible`; trigger là `<button>` trong heading (**`headingAs`** h2…h4), mũi tên xoay
  `--motion-base`; nội dung mở/gập không nhảy bố cục. Bàn phím §4. Kiểm: `user-event` Enter/Space mở, `aria-expanded` đổi; `axe` 0.
- **BR-36 (ToggleGroup segmented).** Radix ToggleGroup `type="single"` (mặc định) / `"multiple"`; nhóm có `aria-label` **bắt buộc**; mục chọn nền `--surface`
  trên rãnh `--surface-alt` + `box-shadow: inset 0 0 0 1px var(--border-strong)` (giữ `--shadow-sm`; chỉ báo **không chỉ bằng màu**, ≥3:1); cao `var(--control-h)`; `size="sm"` 32.
  Mũi tên trái/phải di chuyển, `Space/Enter` chọn. Kiểm: `user-event` + `aria-pressed`/`data-state`; Playwright: `box-shadow` mục chọn chứa `--border-strong` (≥3:1, §3.2).
- **BR-37 (Kbd).** `<kbd>` viền `--border-strong` 1px + đáy 2px, nền `--surface`, chữ `--font-size-xs` 12px, `font-variant-numeric`; `keys` mảng ⇒ nối bằng dấu
  `+` **đọc được** ở AT (không `aria-hidden`) hoặc `+` visually-hidden chỉ cho screen reader; văn bản truy cập = `Ctrl + K`. Kiểm: Vitest text truy cập; story có tổ hợp phím.
- **BR-38 (Steps).** `<ol>` với `aria-label` **bắt buộc**; mỗi bước `status`: `complete|current|upcoming|error`; bước hiện tại `aria-current="step"`;
  `orientation` ngang/dọc; số bước tabular; trạng thái **không** chỉ bằng màu (icon check/×, chữ `labels.status*` cho screen reader). Kiểm: Vitest `aria-current="step"`; `axe` 0.
- **BR-39 (DescriptionList).** `<dl>` + cặp `<dt>`/`<dd>`; `columns` 1/2/3 (CSS grid, ≤ 1024px về 1 cột); nhãn `--text-muted-strong` 13px, giá trị `--text` 14px;
  `DescriptionItem.numeric` ⇒ tabular, căn trái (danh sách dọc) ; giá trị rỗng do bên gọi truyền (không tự in "—"). Kiểm: Vitest vai trò `term`/`definition`.
- **BR-40 (Rating + Link).** `Rating`: `value` 0–5 (bước 1; chỉ đọc cho phép 0.5); sao tô 16/20px màu **`--warning-on-soft`** (theme-aware) — ở chế độ chọn (= RadioGroup) sao tô **là chỉ báo giá trị, KHÔNG phải trang trí**, đo **≥3:1** cả 2 theme (§3.2); sao rỗng viền `--border-strong`; văn bản thay thế `labels.value(n)` **bắt buộc**;
  chế độ chọn = RadioGroup (mũi tên đổi sao). `Link`: chữ `--link-text` (AA), hover `--link-hover` + gạch chân, `external` ⇒ `target="_blank" rel="noopener noreferrer"`
  + icon phụ 12px + `labels.external` cho screen reader; `asChild` cho `next/link`. Kiểm: Vitest `rel`; `tsc` âm khi thiếu `labels`; `axe` 0.

---

## §2. Đối chiếu Nhanh

| Mục | Số đo Nhanh | Primitive |
|---|---|---|
| Đầu bảng | cao 36px (`01` §2.2, M-08) | `Table` 36px, 13px/600 `--text` (M-10 — chuẩn hoá 12 nơi bảng tự chế) |
| Ô bảng | dọc 12 / ngang 20 (`01` §2.1, M-09) | giữ `--table-cell-py` 8 / `-px` 20 như `.nh-table` (WP-42 chốt; M-09 vẫn là nợ đo, không đổi ở đây) |
| Dòng hover | `#F8FAFC` (`04-web` §6.1) | `--surface-row-hover` |
| Thẻ | nền trắng, viền `#DEE2E6` (`04-web` §3.1) | `--surface-card` + `--border-card` (S3 `#E2E8F0`) + `--shadow-sm` |
| Phím tắt POS | F1/F3/F4/F6/F8/F9/F10 (`04-web` §6.3) | `Kbd` |

## §3. Giải phẫu (rút gọn — quy ước chung `04` §3.1)

- **`Table`**: `table-layout: auto`, `border-collapse: separate; border-spacing: 0`; viền dưới mỗi dòng `1px solid var(--border)`; `TableCaption` ẩn trực quan được (`visuallyHidden`).
  Bọc ngoài `TableContainer` (overflow-x auto, viền `--border-card`, radius `--radius`) khi bảng rộng.
  Dòng chọn (`TableRow.selected`, do bên gọi điều khiển): nền `--primary-soft` + vạch trái **theme-aware** `box-shadow: inset 2px 0 0 var(--action-primary)` (sáng) / `var(--link)` (tối).
- **`Card`**: `CardHeader` flex `space-between`, gap `--space-3`; `CardFooter` viền trên `--border`, căn phải hành động.
- **`Alert`**: flex, gap `--space-3`, padding `--space-3 --space-4`, radius `--radius`; nút đóng góc phải.
- **`Breadcrumb`**: 13px, `--text-muted-strong`; link `--link-text`; phân cách `/` hoặc chevron 12px.
- **`Progress`**: rãnh cao 6px (`sm` 4px) nền `--surface-alt`, dải tông `primary` = `--action-primary` (**đồng bộ `Button variant="primary"`**, không dùng `--link`),
  `success` = `--success`, `danger` = `--action-danger`; radius `--radius-full`.
- **`Accordion`**: trigger cao `var(--control-h)`, 14px/600, viền dưới `--border`; nội dung padding `--space-4 0`.
- **`ToggleGroup`**: rãnh padding 2px, radius `--radius`; mục radius `--radius-sm`, 14px/500; mục **chọn**: nền `--surface` trên rãnh `--surface-alt` + viền trong `box-shadow: inset 0 0 0 1px var(--border-strong)` (giữ `--shadow-sm`; ≥3:1, §3.2).
- **`Kbd`**: min-width 20px, cao 20px, padding `0 var(--space-1)`, radius `--radius-sm`.
- **`Steps`**: vòng 24px (số hoặc icon), nối bằng vạch 2px `--border` (đã qua: `--action-primary`); nhãn 14px/500, mô tả 13px `--text-muted-strong`.
- **`DescriptionList`**: hàng gap `--space-3`, cột gap `--space-6`.
- **`Rating`**: sao SVG nội tuyến (không icon font); sao **tô** = `--warning-on-soft` (khi chọn: **chỉ báo giá trị**, không phải trang trí); sao **rỗng** = viền `--border-strong`; đo ≥3:1 cả 2 theme (§3.2).
- **`Link`**: không đổi cỡ chữ; `:focus-visible` theo `04` §3.1 (outline).
- **Icon phụ/trang trí 12px** (chevron phân cách `Breadcrumb`, icon `external` của `Link`, `Kbd` 12px) — **cỡ icon phụ**, ngoài cỡ icon **trong control** `16px`/`20px` ở `04` §3.1; không dùng 12px cho icon bên trong nút/ô nhập.

### 3.1 Ma trận trạng thái

| Primitive | default | hover | focus-visible | active/chọn | disabled | khác |
|---|---|---|---|---|---|---|
| Table | ✓ | dòng `--surface-row-hover` (khi `interactive`) | dòng `tabIndex` khi `interactive` | `aria-selected` | — | `stickyHeader`, `numeric` |
| Alert | ✓ | — | nút đóng | — | — | 4 tông |
| Breadcrumb / Link | ✓ | gạch chân | outline | — | — | `external` |
| Progress | ✓ | — | — | — | — | không xác định |
| Accordion | ✓ | nền `--action-secondary-hover-bg` | outline | mở | ✓ | — |
| ToggleGroup | ✓ | nền nhạt | outline | chọn | ✓ | — |
| Steps | ✓ | (bước bấm được) | outline | `current` | `upcoming` | `error` |
| Rating | ✓ | sao tô thử | outline | chọn | — | `readOnly` (chỉ-đọc ≠ disabled) |

> `Card`, `Kbd`, `DescriptionList` là primitive **tĩnh** — không có trạng thái tương tác (default/hover/focus/chọn/disabled). `Link` **không có** trạng thái `disabled`:
> cần chặn điều hướng thì dùng `Button` (`D-357` P3 #10). `Rating.readOnly` là chế độ **chỉ-đọc**, không phải `disabled`.

### 3.2 Đo tương phản trạng thái chọn (bổ sung [`04`](04-primitive.md) §3.5; ngưỡng UI **≥ 3:1** — WCAG 1.4.11)

| Primitive · trạng thái | Cặp đo | Tỉ lệ | Đạt |
|---|---|---|---|
| `Table` · dòng chọn | **chỉ báo**: vạch trái 2px đo **trên nền dòng chọn `--primary-soft`** — sáng `--action-primary`/`--primary-soft`, tối `--link`/`--primary-soft` (vạch **theme-aware**) | sáng **4.82** (đạt); tối: chốt đo ở `U44-v3` | Sáng ✓; tối chờ `a11y` — nếu <3:1 đổi nền dòng chọn tối hoặc vạch khác ≥3:1 |
| `ToggleGroup` · mục chọn | nền `--surface`/`--surface-alt` (sáng **1.10** — trang trí) + **chỉ báo**: viền trong `--border-strong`/`--surface` | sáng **4.76**; tối **3.07** (`04` §3.5) | ✓ cả 2 theme |
| `Rating` · sao tô (chọn & chỉ-đọc) | `--warning-on-soft`/`--surface` | sáng **7.04**; tối **10.02** | ✓ (vượt ngưỡng UI) |
| `Rating` · sao rỗng | `--border-strong`/`--surface` | sáng **4.76**; tối **3.07** | ✓ UI |

Chỉ `Table`/`ToggleGroup`/`Rating` có trạng thái "chọn"; 9 primitive còn lại **không** có (xem §3.1). Đo lại **bằng axe/Playwright** ở `U44-v3` trên cả sáng/tối (vạch chọn `Table` đo **trên nền `--primary-soft`**); cặp nào dưới ngưỡng ⇒ `BR-12` đỏ.

**Điều kiện tiên quyết cho `ds` (`D-357` ruling 3):** TRƯỚC `U44-k2`, `ds` khai đủ vào `packages/ui/src/tokens/tokens.css` (không token mới — đúng [`02`](02-token.md)):
S3 `--surface-card`, `--border-card`; S4 7 `--<tone>-border-soft`; S5 `--font-variant-numeric`, `--tracking-tight`. Kèm ca `tokens.test.ts` khẳng định **các tên có mặt**
(thiếu ⇒ test đỏ). Nếu chưa khai, `var()` rỗng ⇒ Card mất nền, Alert/Badge mất viền 1px, số không tabular, tiêu đề mất `letter-spacing`.

## §4. Bàn phím

| Primitive | Phím | Hành vi |
|---|---|---|
| Accordion | `Enter`/`Space`; `ArrowUp/Down`; `Home/End` | mở/gập; chuyển trigger (Radix) |
| Collapsible | `Enter`/`Space` | mở/gập |
| ToggleGroup | `ArrowLeft/Right`; `Home/End`; `Space/Enter` | di chuyển (roving tabindex); chọn |
| Rating (chọn) | `Arrow*` | đổi giá trị (RadioGroup) |
| Table `interactive` | `Tab` tới dòng; `Enter` | kích hoạt `onActivate` (vá A-01 ở pattern) |
| Breadcrumb/Link/Steps (bấm được) | `Tab`; `Enter` | điều hướng |

Mỗi dòng là yêu cầu test `user-event` (như `04` §4.1).

> `Table interactive`: `<tr>` **không** phải control độc lập — `U44-v3` xác nhận role/aria cho hành động dòng (**ưu tiên** nút/link trong ô); A-01 vẫn là nợ của pattern `WP-48`.

## §5. Nội dung (nhãn qua props — BR-15)

Bắt buộc ở kiểu TS: `Alert.labels.dismiss` (khi `onDismiss`), `Breadcrumb["aria-label"]` (**prop rời**, không `labels.nav`), `Progress.label`, `ToggleGroup["aria-label"]`, `Steps["aria-label"]`
+ `labels.statusComplete|statusCurrent|statusUpcoming|statusError`, `Rating.labels.value`, `Link.labels.external` (khi `external`). Chuỗi mẫu chỉ trong story/test.

## §6. API (props chính)

| Primitive | Props |
|---|---|
| `Table` | `density?` (theo `[data-density]`), `stickyHeader?`, `interactive?`; `TableRow.selected?` (**prop hiển thị do bên gọi điều khiển, không state**), `onActivate?`; `TableHead.numeric?`, `sort?: "asc"\|"desc"\|"none"` (**chỉ hiển thị** `aria-sort`, không tự sort); `TableCell.numeric?` |
| `Card` | `as?`; `CardTitle.as?: "h2"\|"h3"\|"h4"`; `padding?: "md"\|"none"` |
| `Alert` | `tone`, `title?`, `icon?`, `actions?`, `onDismiss?`, `labels?.dismiss` |
| `Breadcrumb` | `items: {label, href?}[]` hoặc children; `aria-label` (**bắt buộc, prop rời**); `maxItems?` (gộp giữa thành `…` DropdownMenu) |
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

- **Story mới:** 12 × `AllStates` (sáng, comfortable) — cộng `Default`/tối/compact **nếu dựng**; chụp ở `U44-v3`, **baseline chốt ở `U44-k2`** (`D-357` ruling 5; ngoại lệ đã ghi ở `04` BR-19/§7.2, tên 12 primitive đã thêm vào danh sách `04` §7.2).
- **Route `apps/admin-web`: 0 ảnh đổi do tệp này** (không chuyển màn, không token mới).
- `Showcase/DanhSachDonHang` (S6, `04` BR-27) **được phép** chuyển sang dùng `Table`/`Card`/`Breadcrumb` sau `U44-k2` — ảnh đã nằm trong danh sách mới của `04` §7.2.

## §8. Câu hỏi cho `decider` (`U44-k1`) — **đã tạm chốt `D-357`**

1. **Gói:** dự kiến **0 gói mới** — Accordion/Collapsible/Progress/ToggleGroup/RadioGroup/Slot đều trong `radix-ui 1.8.1` (`D-329`). `decider` xác nhận
   (hoặc ghi `D-xx` nếu cần thêm).
2. **Số primitive:** `04` BR-01/BR-23 đổi kỳ vọng thành 36 sau `U44-k2` (đã ghi chú ở `04`) — xác nhận không xung đột `D-348`…`D-357`.
3. **Whitelist token (`04` BR-03 / §3.1) — đã chốt `D-357` ruling 3:** 12 primitive đọc thêm `--table-header-h`, `--table-cell-py`, `--table-cell-px` ([`02`](02-token.md) §3.11 mật độ) và
   token S4/S5 `--<tone>-border-soft`, `--font-variant-numeric`, `--tracking-tight` — đã thêm đúng vào whitelist `04` §3.1 (`U44-k1`), **không token mới**. Tiên quyết: `ds` khai đủ
   S3 (`--surface-card`/`--border-card`) + S4 + S5 vào `tokens.css` ở `U44-v2` **trước** `U44-k2`, kèm ca `tokens.test.ts` (xem §3.2).

# UI-44 — Primitive: nhập liệu, hiển thị, lớp phủ (shadcn/Radix)

- **Mã:** `UI-44` · **Trạng thái:** `Draft`
- **Ngày:** 29/11/2026 · **Người soạn:** vai `ux` (phiên N133, nhánh `feat/ui-wp44-primitive`, hàng `U44-1`, chuỗi `ui-1`);
  **cập nhật N138** (hàng `U44-v1`, nhánh `feat/ui-wp44v-tham-my`): S1–S7 biên bản `U44-n` + `D-356`
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`, người chốt 28/11/2026) · **`D-356`** (người chốt `D-344` Q1=(b)
  `--action-primary` sáng `#047857`; DEC ghim `@fontsource/inter@5.3.0` cho Storybook) · biên bản
  [duyệt `U44-n`](../bien-ban-duyet-ui-1-primitive-2026-11-29.md) S1–S7 · **`D-329`** (bảng gói + bản ghim chính xác, gồm
  `radix-ui 1.8.1`, `shadcn 4.23.1`, `cmdk 1.1.1`, `sonner 2.0.8`, `react-day-picker 10.0.2`) · **`D-344`** (token v2 + theme tối chỉ
  `packages/ui` + nợ AA sáng E1–E5) · `D-345` (ghim `vite` cho Storybook) · `D-346` (công tắc theme/mật độ dời `WP-47`) ·
  `D-347` (i18n `vi`/`en`, `format` theo locale) · **`D-348`…`D-354`** (TẠM CHỐT DEC, phiên N133, hàng `U44-1`; trả lời §8 Q8, Q1/Q2, Q6, Q3, Q4, Q5) · token [02-token.md](02-token.md) §2–§4 §6 · kiến trúc [01-kien-truc-ui.md](01-kien-truc-ui.md)
  §3–§5 §6.4.5 §7 §9.3 · i18n [03-i18n.md](03-i18n.md) §5 §6 · kiểm kê [00-kiem-ke.md](00-kiem-ke.md) §3–§6 §7 · số đo Nhanh
  [01-khao-sat-nhanh-vn.md](../nhanh/01-khao-sat-nhanh-vn.md) §2.1–§2.2 · stack/định dạng [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §3 §9 ·
  luật FE [nextjs-admin-rules](../../.claude/skills/nextjs-admin-rules/SKILL.md) · dây chuyền [ui-pipeline](../../.claude/skills/ui-pipeline/SKILL.md).
- **Bổ sung 12 primitive (29/11/2026, rà soát toàn hệ thống):** `Table`, `Card`, `Alert`, `Breadcrumb`, `Progress`, `Accordion`/`Collapsible`,
  `ToggleGroup`, `Kbd`, `Steps`, `DescriptionList`, `Rating`, `Link` — đặc tả ở [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) (BR-29…BR-40;
  quy ước §3.1 và BR-02…BR-24 của tệp này **áp nguyên**); danh mục toàn hệ thống ở [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md).
  `ds` dựng ở `U44-k2` (sau `U44-v2`) ⇒ tổng **36** primitive.
- **Phạm vi dùng:** `ds` dựng ở `U44-2` (nhóm nhập liệu + hiển thị) và `U44-3` (nhóm lớp phủ); `qa`/`a11y`/`rev` kiểm ở `U44-4`;
  người xem trước ở `U44-n`.
- **Đặc tả, không phải mã.** Phiên N133 **0 tệp code đổi**. Mọi `file:dòng` đã `Read`/`codegraph_explore` trên cây làm việc ngày 29/11/2026.
- **Bản ghim gói KHÔNG do tệp này chốt.** `D-329` đã ghim (`radix-ui 1.8.1`, `cmdk 1.1.1`, `sonner 2.0.8`, `react-day-picker 10.0.2`,
  `class-variance-authority 0.7.1`, `clsx 2.1.1`, `tailwind-merge 3.7.1`). Tệp này chỉ nêu **primitive nào cần gói nào** + ràng buộc API;
  câu "cài đặt subset nào ở `WP-44`, có dùng `shadcn` CLI không, xử lý peer `date-fns` ra sao" `decider` đã TẠM CHỐT ở **§8** (`D-348`…`D-354`).
- **Theme tối CHỈ áp `packages/ui`** (`D-344` P2-#1). `.nh-*` là light-only tới `WP-51`; app phát sáng. Primitive đọc token ngữ nghĩa
  nên đúng ở cả hai theme; story tối nằm trong Storybook (`packages/ui`), không phải route `apps/admin-web`.
- **Không chuyển màn nào ở `WP-44`, NHƯNG S2/S3 đổi token làm đổi ảnh route** (`--action-primary` `#047857`; nền app `#F5F7FA`,
  viền `#E2E8F0`, họ slate) — **danh sách 29 ảnh ở [`02-token.md`](02-token.md) §7**, có người chấp nhận (biên bản `U44-n` §2, `D-356`).
  Story primitive cũng đổi (S1 font, S3 nền/viền, S4, S7 khung thẻ) + **story MỚI** S6 (§7.2).

Cách đọc: tỉ lệ tương phản ở §3.5 **đã đo lại ở N138** (S2/S3/S4, script WCAG) và khớp [02-token.md](02-token.md) §2.1 và §3.10
(nguồn `D-344`); cặp nào chưa có trong bảng đó ghi rõ "cần `a11y` đo ở `U44-4`", không suy đoán.

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Dựng **24 primitive** ở `packages/ui/src/primitives/` (T1) trên T0 token (+12 ở [`04b`](04b-primitive-bo-sung.md) ⇒ tổng **36**), dùng nền a11y của Radix/`cmdk`/`sonner`/`react-day-picker`
   — để các màn `WP-47…WP-50` ghép lại mà không tự viết lại nút/ô nhập/hộp thoại.
2. **Vá nợ a11y đọc-code-thấy-được** ([00-kiem-ke.md](00-kiem-ke.md) §6 A-01…A-19): focus trap + trả focus cho lớp phủ (A-06), tab đúng
   `role`/`aria-selected` (A-09), combobox đúng `listbox` + mũi tên (A-12), nhãn form (A-03/A-04/A-05/A-13), `role=alert`/`aria-live` (A-10),
   `role=status` cho tải (A-19), focus-visible một nguồn (A-14).
3. Mỗi primitive có **story sáng/tối/compact** + **test Vitest** + **axe 0 vi phạm** (`ui-pipeline` D3).
4. Giữ **0 đổi route/URL/`data-testid`/API/`schema.d.ts`**: đây là gói mới, chưa nối vào màn nào.
5. Nhãn hiển thị **nhận qua props** (gói không import `next-intl`, không hardcode tiếng Việt) — hợp đồng i18n của `WP-43`.

### 1.2 Trong phạm vi — đúng 24 primitive, chia 2 nhóm dựng (+12 ở `04b`)

> Bảng dưới là 24 primitive gốc. **12 primitive bổ sung (mục 25–36)** ở [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §1.2, dựng ở `U44-k2`.

Nhóm giao hàng theo hàng `U44-2`/`U44-3` (`docs/agents/bang-phien-ui-1.md` dòng 90–93). Số primitive = **24** ở tệp này (+12 ở [`04b`](04b-primitive-bo-sung.md) ⇒ tổng **36**; `Button` tính 1 dù 6 biến thể;
`Label/FormField` tính 1; `Tabs` gồm phần đếm `CountBadge`).

| Nhóm | # | Primitive | Thư viện nền | Vá nợ (`00-kiem-ke.md`) |
|---|---|---|---|---|
| **U44-2** nhập liệu + hiển thị | 1 | `Button` (primary/secondary/outline/ghost/danger/link; 3 cỡ; loading) | CSS + `cva` | P-09, M-20 |
| | 2 | `IconButton` | CSS + `cva` | P-09 |
| | 3 | `Input` | native `<input>` | M-21, A-04 |
| | 4 | `Textarea` | native `<textarea>` | A-04 |
| | 5 | `Select` | `radix-ui` (Select) | — (hỗ trợ A-03/A-04 khi ghép `FormField`) |
| | 6 | `Checkbox` | `radix-ui` (Checkbox) | A-13 |
| | 7 | `Radio` / `RadioGroup` | `radix-ui` (RadioGroup) | — (nhãn qua `FormField`; A-13 chỉ ở `Checkbox` ma trận) |
| | 8 | `Switch` | `radix-ui` (Switch) | — |
| | 9 | `Label` / `FormField` | CSS + `useId` | A-03/A-04/A-05/A-13 |
| | 10 | `Badge` (+ `CountBadge`) | CSS + `cva` | P-10, M-16 |
| | 11 | `Avatar` | `radix-ui` (Avatar) | — |
| | 12 | `Separator` | `radix-ui` (Separator) | — |
| | 13 | `Skeleton` | CSS | P-13, A-19 |
| | 14 | `Spinner` | CSS/SVG | A-19 |
| | 15 | `Tabs` (+ `CountBadge`) | `radix-ui` (Tabs) | P-02, A-09 |
| **U44-3** lớp phủ | 16 | `Tooltip` | `radix-ui` (Tooltip) | — |
| | 17 | `Popover` | `radix-ui` (Popover) | — |
| | 18 | `DropdownMenu` | `radix-ui` (DropdownMenu) | — (P-07 là `Dialog`, không phải menu) |
| | 19 | `Dialog` | `radix-ui` (Dialog) | P-07, A-06 |
| | 20 | `AlertDialog` | `radix-ui` (AlertDialog) | P-07, A-06, A-07 |
| | 21 | `Drawer` | `radix-ui` (Dialog dạng sheet) | A-06 |
| | 22 | `Toast` | `sonner` | A-10 |
| | 23 | `Combobox` | `cmdk` | A-12 |
| | 24 | `DatePicker` | `react-day-picker` | — |

Mỗi primitive có: `src/primitives/<Tên>/<Tên>.tsx` + `<Tên>.css` (nếu cần) + `<Tên>.stories.tsx` + `<Tên>.test.tsx` (colocate — `01` §4.5).
Xuất qua **một** điểm `src/index.ts` (BR-23).

### 1.3 Ngoài phạm vi

- Không dựng pattern T2 (DataTable/FilterBar/PageTabs/Pagination…) — `WP-45`; form-kit RHF+Zod/MoneyInput/QuantityInput — `WP-46`.
- Không chuyển màn nào; không sửa `.nh-*`, `apps/admin-web/**`, `messages/**`, `schema.d.ts`.
- Không thêm token T0 **ngoài danh sách S1–S5 đã duyệt** (BR-04): S1 `--font`; S2 `--action-primary*`; S3 `--nh-slate-75/100`,
  `--surface-card`, `--border-card`, `--text*`, `--border*`; S4 `--<tone>-border-soft`; S5 `--font-variant-numeric`, `--tracking-tight`.
  Cần token ngoài danh sách ⇒ §8.
- Không chốt bản ghim gói (đã `D-329`); chỉ nêu "primitive nào cần gói nào" + câu cài đặt ở §8 (`D-349`).
- Không đổi hướng thẩm mỹ: nút chính vẫn **xanh lá Nhanh** — nay `#047857` (`D-356`, S2), tab/link xanh dương, Inter 14px, Phosphor.
- Không dựng `AppShell`/`CommandPalette` (`WP-47`); `DatePicker` không làm chọn giờ, không tính nghiệp vụ ngày (`WP-46`).
- Không bật theme tối app-wide (`D-344` P2-#1).

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**. Lệnh dùng Git Bash, chạy từ gốc repo. Số BR: **28**.
Các lệnh `grep`/`find` dưới đây kiểm **sau khi** `U44-2`/`U44-3` dựng xong `packages/ui/src/primitives/` — thư mục này **chưa tồn tại** ở `U44-1`
(chạy bây giờ trả `0`/rỗng là đúng nhưng vô nghĩa). Chỉ BR-04/BR-23 phần `index.ts` kiểm được ngay ở `U44-1`.

- **BR-01 (Phạm vi 24).** Đúng 24 primitive ở §1.2, chia `U44-2` = 15 (mục 1–15) và `U44-3` = 9 (mục 16–24); không primitive ngoài danh sách.
  Kiểm (đếm được cả bố cục phẳng lẫn thư mục con):
  ```bash
  find packages/ui/src/primitives -name '*.stories.tsx' | wc -l   # = 24 tới hết U44-v2; = 36 sau U44-k2 (04b BR-29)
  find packages/ui/src/primitives -name '*.test.tsx'    | wc -l   # >= 24 tới hết U44-v2; >= 36 sau U44-k2
  ```
- **BR-02 (0 hex/rgb ngoài token).** Ngoài `packages/ui/src/tokens/` **0** màu hex/rgb/rgba trong mọi `.ts/.tsx/.css` của gói. Kiểm (kỳ vọng `0`):
  ```bash
  grep -REn '#[0-9a-fA-F]{3,8}|rgba?\(' packages/ui/src --include='*.ts' --include='*.tsx' --include='*.css' \
    | grep -v '^packages/ui/src/tokens/' | wc -l
  ```
  Negative control (`U44-4`): thêm `color:#ff0000` vào một primitive ⇒ lệnh trên `> 0` ⇒ **đỏ**.
- **BR-03 (Chỉ token ngữ nghĩa).** Primitive chỉ dùng token ngữ nghĩa ở [02-token.md](02-token.md) §6; **0** `var(--nh-*)`; **0** alias legacy
  **thật** — chỉ các token là bí danh mỏng của một token ngữ nghĩa khác:
  `var(--primary)`/`var(--primary-hover)`/`var(--primary-active)`/`var(--success-hover)`/`var(--success-active)`/
  `var(--bg-app)`/`var(--bg-surface)`/`var(--bg-subtle)`/`var(--sidebar-bg)`/`var(--sidebar-text)`/`var(--topbar-bg)`.
  **Được phép** dùng **token ngữ nghĩa công khai** `--success`/`--warning`/`--danger`/`--info`/`--secondary` (+ `--topbar-text`) cho **chữ/viền/icon**
  theo [02-token.md](02-token.md) §6 dòng `--success`…`--secondary` — đây **không** phải alias cấm (lý do & cách đọc ghi ở §8 Q8 — `D-348`; đây là P1 docrev vòng 1).
  Kiểm (cả hai kỳ vọng `0`):
  ```bash
  grep -R "var(--nh-" packages/ui/src/primitives | wc -l
  grep -RE "var\(--(primary|primary-hover|primary-active|success-hover|success-active|bg-app|bg-surface|bg-subtle|sidebar-bg|sidebar-text|topbar-bg)\)" \
    packages/ui/src/primitives | wc -l
  ```
  Tập token cho phép: danh sách bên dưới §3.1. Màu dùng **đúng** tên ngữ nghĩa: `--surface*`, `--text*`, `--border*`, `--action-*`, `--link*`,
  `--success`/`--warning`/`--danger`/`--info`/`--secondary`/`--topbar-text`, `--*-soft`/`--*-on-soft`, `--badge-count-*`, `--focus-ring*`, `--radius*`,
  `--space-*`, `--font*`, `--font-variant-numeric`, `--tracking-tight`, `--leading-*`, `--fw-*`, `--shadow-*`, `--z-*`, `--motion-*`, `--ease-*`,
`--row-h`, `--control-h`, `--table-*`, `--*-border-soft`.
- **BR-04 (T0 chỉ đổi đúng danh sách S1–S5).** `packages/ui/src/tokens` **chỉ** được đổi đúng các token ở `02-token.md` §3.2–§3.10:
  S1 `--font`; S2 `--action-primary`/`-hover`/`-active`; S3 `--nh-slate-75/100`, `--surface-card`, `--border-card`, `--surface-app`, `--surface-alt`,
  `--surface-sidebar`, `--text`, `--text-muted`, `--text-muted-strong`, `--text-disabled`, `--border`, `--border-strong`, `--action-primary-disabled(-fg)`;
  S4 7 `--<tone>-border-soft`; S5 `--font-variant-numeric`, `--tracking-tight`. **Không** token nào khác. Kiểm: `git diff packages/ui/src/tokens`
  đối chiếu danh sách (người/`rev`) + `pnpm --filter @ecommerce/ui test tokens` xanh + hex ngoài khối `@primitive` = 0 (BR-01 `02`).
  Cần token ngoài danh sách ⇒ **§8**.
- **BR-05 (Ranh giới control dùng `--border-strong`).** Mọi ranh giới thiết yếu của control **mới** (`Input`, `Textarea`, `Select`, `Combobox`
  trigger, `Checkbox`, `Radio`, `Switch`) bind `border: 1px solid var(--border-strong)` — **không** `--border` (WCAG 1.4.11; [02-token.md](02-token.md) §4.3).
  Kiểm: đọc CSS từng control (1 dòng `--border-strong`/control) + `a11y` xác nhận `--border-strong` ≥ 3:1 (sáng `4.76`, tối `3.07`; `02` §2.1/§3.10).
  Negative control: đổi một control sang `--border` ⇒ `a11y` báo ranh giới < 3:1 ⇒ đỏ.
- **BR-06 (Focus-visible một nguồn).** Mọi phần tử tương tác có `:focus-visible` đọc `--focus-ring-color`/`--focus-ring` ([02](02-token.md) §4.1, BR-12);
  **0** màu outline/ring tự đặt ngoài token. Kiểm: `grep -R -- "--focus-ring" packages/ui/src/primitives` phủ **mọi** primitive tương tác (≥ 20 tệp);
  test bàn phím Tab ra ring nhìn thấy ở sáng và tối; axe `focus-visible` 0 vi phạm.
- **BR-07 (Bàn phím nhóm nhập liệu/hiển thị).** `Tab`/`Shift+Tab` tới được mọi control; `Enter` **và** `Space` kích hoạt `Button`/`IconButton`/
  `Checkbox`/`Switch`/`Radio`; `Tabs` đi bằng `ArrowLeft`/`ArrowRight` + `Home`/`End`; `Select` mở bằng `Enter`/`Space`/`ArrowDown` và chọn bằng `Enter`.
  Kiểm: mỗi primitive có ≥ 1 ca `@testing-library/user-event` (`keyboard`) khẳng định hành vi; `U44-4` chạy lại.
- **BR-08 (Bàn phím nhóm lớp phủ).** `Tooltip`, `Popover`, `DropdownMenu`, `Dialog`, `AlertDialog`, `Drawer`, `Combobox`, `DatePicker`:
  `Esc` đóng/thoát; mũi tên di chuyển trong danh sách/ô lịch; `Enter`/`Space` chọn; `Home`/`End` đầu/cuối danh sách. `Toast` (không modal):
  nút đóng/`action` tới được bằng `Tab`, `Esc` đóng (nếu bật), không chặn bàn phím nền. Kiểm: ≥ 1 ca bàn phím mỗi primitive + `a11y`.
- **BR-09 (Focus trap + trả focus — 9 lớp phủ, 7 trap).** Trong **9** lớp phủ (§3.3), **7** trap: `Dialog`, `AlertDialog`, `Drawer`, `Popover` (khi `modal`), `DropdownMenu`, `Combobox`,
  `DatePicker`: khi mở, `Tab`/`Shift+Tab` **không** thoát ra ngoài; khi đóng (Esc/hành động) focus **trả về** phần tử mở
  (`document.activeElement` = trigger). `Toast` **không** trap và **không cướp focus** khi xuất hiện; đóng toast trả focus về nơi trước đó;
  `Tooltip` không trap (chỉ mô tả). `Dialog`/`Drawer`/`AlertDialog` khoá cuộn nền. Kiểm: test khẳng định `document.activeElement` trước/sau;
  axe 0 vi phạm `aria-hidden-focus`/`focus-trap`.
- **BR-10 (AA theme sáng — 0 ngoại lệ).** Chữ trên nền ≥ 4.5:1, thành phần UI ≥ 3:1. Nút chính = trắng trên `--action-primary` `#047857`
  = **5.48** (`D-356`; ngoại lệ E1 **đã đóng** — xem BR-11). Cụ thể primitive **phải** dùng: chữ link/ID = `--link-text` (4.90, E3);
  badge đếm = `--badge-count-bg-aa` (4.90, E4); nút huỷ đặc = `--action-danger` (6.47, E5);
  chữ phụ trên nền app/nhạt = `--text-muted-strong` (7.06/6.92, E2); chữ lỗi = `--danger-on-soft` (**theme-aware**: sáng **8.31** trên `--surface` / **7.74** trên `--surface-app`;
  tối **7.71** trên `--surface` / **9.41** trên `--surface-app` — §8 Q9, `D-355`). Kiểm: axe `color-contrast` = 0 vi phạm
  **0 ngoại lệ** (BR-11 đã đóng bởi `D-356`); `a11y` đối chiếu bảng §3.5.
- **BR-11 (Nút chính AA — không còn ngoại lệ).** `Button variant="primary"` dùng đúng contract `--action-primary` + `--action-primary-fg`;
  theme sáng trắng trên `#047857` = **5.48** ≥ 4.5 (`D-356`, người chốt `D-344` Q1=(b); `02` §2.1 E1). **Không** còn dòng ngoại lệ E1 trong biên bản a11y
  (`D-351` và ngoại lệ cũ của BR-11 **hết hiệu lực**); axe `color-contrast` story nút chính = **0** vi phạm ở cả sáng/tối.
  Tham chiếu `--success` (`#059669`) cho chữ/viền/icon **không** phải màu nền nút; **cấm** agent đổi `#047857` mà không có `D-xx` mới.
- **BR-12 (AA theme tối — 0 ngoại lệ).** Mọi cặp ở bảng §3.5 (tối) ≥ 4.5:1 (chữ) / ≥ 3:1 (UI); theme tối đã đạt ở [02](02-token.md) §3.10 (nút chính = 5.48).
  Kiểm: axe chạy story **tối** cho **mọi** primitive = 0 vi phạm (gồm `color-contrast`).
- **BR-13 (Compact).** Mọi control cao theo `--control-h` (36 comfortable → 32 compact; `02` §3.11); primitive **chỉ** đọc `--control-h`,
  **không** hardcode `36`; không đổi thang chữ/padding ô (`AQ9`). Kiểm **3 tầng** (jsdom **không** layout, `setup.ts` không nạp `tokens.css`):
  - **(i) thuộc tính** — test jsdom khẳng định phần tử gốc mang `data-density="compact"` khi dựng wrapper `<div data-density="compact">` (Storybook
    đặt cùng thuộc tính lên `<html>` bằng decorator `withDensityAndLocale` — `preview.tsx:11-22`; không có "provider mật độ") + `data-size`/variant
    + `aria-*` đúng (không đo pixel).
  - **(ii) giá trị CSS** — test `fs.readFileSync("src/tokens/tokens.css")` và khẳng định khối `[data-density="compact"]` khai `--row-h:40px`/
    `--control-h:32px` (đúng kiểu sẵn có `tokens.test.ts:182-187`); chạy được dưới jsdom vì **đọc tệp**, không cần layout cascade.
  - **(iii) pixel thật** — `a11y`/`qa` xác nhận `Storybook` story `Compact` bằng Playwright `boundingBox().height === 32` ở `U44-4`.
  Không tầng nào dùng `getComputedStyle().height` trong jsdom (luôn rỗng) — cấm làm vậy.
- **BR-14 (Loading chống bấm lặp).** `Button loading` ⇒ `disabled` + `aria-busy="true"`, **không** gọi `onClick` lần hai; `Spinner` có nhãn.
  Kiểm: test double-click trong lúc `loading` ⇒ handler gọi **1** lần (`ui-pipeline` F7, `nextjs-admin-rules` F7).
- **BR-15 (i18n — nhãn qua props, 0 chuỗi vi).** Primitive **0** chuỗi hiển thị tiếng Việt; `0` import `next-intl`. **Hình thức nhãn (chốt theo `03` §6.1):
  object `labels`** — bộ nhãn dùng lại truyền qua **một** prop `labels` (`{close}`, `{confirm,cancel}`, `{empty,clear}`, `{loading}`,
  `{ariaLabel,prevMonth,nextMonth}`…). Thuộc tính **ARIA của một instance** (`aria-label`) và **nội dung** (`children`, `placeholder`, `content`,
  `title`, `description`) là prop rời — không phải bộ nhãn (đọc chi tiết §5.1/§6.1). Kiểm (kỳ vọng `0` sau khi lọc comment):
  ```bash
  rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/primitives \
     -g '*.ts' -g '*.tsx' -g '!*.stories.tsx' -g '!*.test.tsx' -g '!*.test.ts'   # lọc dòng comment => 0
  rg -n 'next-intl|useTranslations|useLocale' packages/ui/src/primitives         # 0
  ```
  (`grep -P` Unicode không chạy trên GNU grep máy dev — dùng `rg` như `01` §6.4.5. Chuỗi mẫu trong stories/tests được phép.)
- **BR-16 (Story sáng/tối/compact).** Mỗi primitive có story hiển thị **sáng + tối + compact** (qua toolbar `preview.tsx:11-53` hoặc một story
  `AllStates` dựng song song) và `args`/controls cho biến thể; `pnpm --filter @ecommerce/ui build-storybook` exit 0; 0 lỗi import CSS.
- **BR-17 (Test + axe 0).** Mỗi primitive có `*.test.tsx` dùng Vitest + Testing Library + `jest-axe`; `expect(container).toHaveNoViolations()` cho
  **sáng và tối**; 0 vi phạm serious/critical (ngoài BR-11). Số ca test **chỉ tăng**.
- **BR-18 (Không đổi route/selector/API).** `WP-44` chỉ thêm tệp trong `packages/ui`; **0** tệp `apps/admin-web/app/**`, `components/**`, `e2e/**`,
  `messages/**`, `packages/api-client/schema.d.ts` đổi; `pnpm gen:api` rồi `git diff --exit-code packages/api-client/schema.d.ts` **rỗng**;
  mọi primitive forward `...rest` (gồm `data-testid`, `aria-*`, `id`, `name`) xuống phần tử gốc để bên gọi **giữ** selector hiện có. Không chuyển màn ⇒ 0 selector đổi.
- **BR-19 (Ảnh).** Ảnh route `apps/admin-web` đổi **đúng 29 ảnh** liệt kê ở [`02-token.md`](02-token.md) §7 (S2/S3 — người chấp nhận);
  story đổi theo §7.2 (42 ảnh primitive + 5 ảnh token/semantic + 3 ảnh showcase mới) **+ ảnh story của 12 primitive `04b`** (§7.2 — ngoại lệ `D-357` ruling 5:
  chụp ở `U44-v3`, baseline chốt ở `U44-k2`). Khác biệt **ngoài** các danh sách đó ⇒ `qa` coi **đỏ**.
- **BR-20 (z-index qua token).** Lớp phủ dùng `--z-dropdown`/`--z-overlay`/`--z-dialog`/`--z-toast`; **0** số z-index thô. Kiểm:
  ```bash
  grep -REn 'z-index:\s*[0-9]' packages/ui/src/primitives | wc -l   # = 0
  ```
- **BR-21 (Chuyển động + reduced-motion).** Mọi `transition`/`animation` đọc `--motion-*`/`--ease-*`; dưới `prefers-reduced-motion: reduce`
  chuyển động ~0 (`tokens.css` đã đặt toàn cục); `Spinner` có override **tĩnh** dưới reduce (không nhấp nháy nhanh > 3 Hz). Kiểm: test
  `matchMedia` reduce ⇒ spinner không xoay; `grep` transition dùng token.
- **BR-22 (Ranh giới gói + RSC).** Primitive **không** import `@/`, `@ecommerce/api-client`, `next-intl`, T2/T3; `pnpm --filter @ecommerce/ui lint`
  exit 0 (`eslint.config.mjs:41-59` đã chặn). Tệp dùng state/Radix bắt đầu `"use client"`; primitive thuần trình bày (`Badge`, `Separator`,
  `Skeleton`, `Avatar` tĩnh) không gắn `"use client"` để dùng được từ RSC.
- **BR-23 (Export một điểm + tree-shake).** Cả 24 primitive (36 sau `U44-k2`, gồm 12 của `04b`) (và subcomponent cần thiết) xuất qua **duy nhất** `packages/ui/src/index.ts` dạng
  named export; **0** deep import (`@ecommerce/ui/src/...`); `"sideEffects": ["**/*.css"]` giữ nguyên. Kiểm (kỳ vọng `0` dòng; loại `node_modules`/
  `dist`/`.next` để không quét dependency và không treo — P2 docrev vòng 1):
  ```bash
  grep -R --exclude-dir=node_modules --exclude-dir=.next --exclude-dir=dist --exclude-dir=coverage -I "@ecommerce/ui/src" apps packages | wc -l   # = 0
  ```
  Cộng `pnpm --filter @ecommerce/ui build` (tsc `--noEmit`) exit 0; import `{ Button } from "@ecommerce/ui"` type-check được.
- **BR-24 (Prop bắt buộc + "không hỗ trợ" đúng §6).** Các prop an toàn **bắt buộc ở kiểu TS** (thiếu ⇒ `tsc` đỏ): `IconButton["aria-label"]`,
  `Spinner["label"]` (trừ `decorative`), `Dialog["title"]`+`labels.close`, `AlertDialog["title"|"description"|labels.confirm|labels.cancel]`,
  `Tooltip["content"]`, `Combobox[labels.empty|labels.clear]`, `DatePicker[labels.ariaLabel|labels.prevMonth|labels.nextMonth]`. Không thêm hành vi
  ngoài §6.3 (gọi API, hex, `--nh-*`, chuỗi vi, tự đếm nghiệp vụ). Kiểm: viết 1 ca type-âm (`// @ts-expect-error`) cho mỗi prop bắt buộc ⇒ `tsc` phải
  báo lỗi đúng chỗ (không "nuốt"); `rev` đối chiếu §6.1/§6.3 với code.
- **BR-25 (S1 — font Storybook = Inter).** Playwright trên **mọi** story: `getComputedStyle(document.body).fontFamily` bắt đầu bằng `Inter`
  ở **cả** sáng/tối (chuỗi resolve chứa `"Inter"`, không `Times New Roman`); với **story có `.ui-btn`** (guard `el && getComputedStyle(el)` — story không có nút
  thì bỏ qua, không lỗi `null`), kiểm thêm `getComputedStyle(el).fontFamily` = `Inter`.
  `preview.tsx` nạp `@fontsource/inter@5.3.0` đúng 4 weight `400/500/600/700` và đặt nền `body { font-family: var(--font); font-size: var(--font-size-base);
  color: var(--text); background: var(--surface); }` **bằng CSS thuần** (không Tailwind). App **0 px** vì `--font-inter` có từ `next/font`
  (`apps/admin-web/app/layout.tsx:2,18`); kiểm `git diff --exit-code apps/admin-web/app/layout.tsx` **rỗng**. Negative control: bỏ import fontsource ⇒ Playwright
  `fontFamily` = `Times New Roman` ⇒ **đỏ**.
- **BR-26 (S4 — icon Button, viền/chấm Badge, hover/focus ô nhập).** (i) `Button` có `iconStart`/`iconEnd` (`ReactNode`, 16px, gap **6px** — đồng bộ `.nh-btn`
  `globals.css:28`); story `AllStates` render cả hai phía; Vitest khẳng định prop render + `axe` 0. (ii) `Badge` có viền `1px solid var(--<tone>-border-soft)`,
  cao **20/22px** (`size="sm"|"md"`), chữ **12px/`--fw-medium`**; `dot` 6px màu `currentColor` (= `--<tone>-on-soft`); 7 tông có biến thể trong story + test prop `size`.
  (iii) `Input`/`Select`/`Combobox` trigger: `hover` viền `--text` (`#0F172A`; 17.85 trên trắng), `focus-visible` viền `--focus-ring-color` + `box-shadow: var(--focus-ring)`
  (3px). Kiểm: đọc CSS (tầng ii như BR-13) + Playwright `hover`/`focus` đo `border-color` = `--text`/`--focus-ring-color`; `axe` 0 sáng/tối.
- **BR-27 (S6 — story "Mẫu màn").** Có đúng **3** story `Showcase/DanhSachDonHang`, `Showcase/FormPhieu`, `Showcase/HopThoai` ở `packages/ui/src/showcase/`
  (**ngoài** `src/primitives` ⇒ BR-01 vẫn = 24), ghép **chỉ** primitive + token: tiêu đề trang + tab có `CountBadge` + ô tìm/bộ lọc + **bảng HTML** có `Badge`
  trạng thái + phân trang tĩnh; cột tiền **căn phải + `font-variant-numeric: tabular-nums`** (S5). Dữ liệu/chuỗi giả **nằm trong story**; gói vẫn **0** chuỗi hiển thị
  trong `src/primitives` (BR-15). Kiểm: `find packages/ui/src/showcase -name '*.stories.tsx' | wc -l` = 3; `grep -c 'font-variant-numeric: var(--font-variant-numeric)'`
  trên story bảng = 1; story render sáng/tối/compact + `axe` 0; ảnh mới ở §7.2.
- **BR-28 (S7 — nền canvas story).** Story **đơn lẻ** đặt trên khung thẻ `--surface-card` + `1px solid var(--border-card)` + `box-shadow: var(--shadow-sm)`
  trên nền `--surface`; các story `AllStates` giữ nền `--surface-app` để thấy tương phản tầng nổi. Kiểm: đọc CSS/decorator story (khung đọc 3 token)
  + so ảnh: khác biệt **chỉ** nằm trong danh sách §7.2 (47 ảnh cũ đổi + 3 mới); thêm canvas ngoài danh sách ⇒ **đỏ**.

### 1.5 Bảng primitive vá nợ (đối chiếu [00-kiem-ke.md](00-kiem-ke.md) §6)

| Nợ | Primitive đóng nợ | Cách |
|---|---|---|
| A-03/A-04/A-05 (ô nhập không nhãn) | `Label`/`FormField` + `Input`/`Textarea`/`Select` | `htmlFor`/`useId`, `aria-describedby`, `aria-invalid` |
| A-06 (hộp thoại thiếu trap/Esc/trả focus) | `Dialog`/`AlertDialog`/`Drawer` | Radix: trap + Esc + restore focus + `aria-labelledby` |
| A-07 (`window.prompt`) | `AlertDialog` + `Input` | thay prompt trình duyệt (`WP-50` dùng) |
| A-09 (tab thiếu `aria-selected`) | `Tabs` | Radix `role=tab`/`aria-selected`/`aria-controls` |
| A-10 (không `role=alert`) | `Toast` | `aria-live` polite/assertive |
| A-12 (listbox/mũi tên) | `Combobox` | `cmdk` `role=combobox`/`listbox`/`option` |
| A-13 (checkbox không tên) | `Checkbox` + `FormField` | nhãn liên kết trực tiếp |
| A-14 (focus-visible không đồng nhất) | mọi primitive | `--focus-ring*` (BR-06) |
| A-19 (`aria-busy`/`role=status`) | `Skeleton`/`Spinner`/`Toast` | `role=status` + nhãn, `aria-hidden` cho trang trí |

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện tại ↔ primitive

Nguồn Nhanh: [01](../nhanh/01-khao-sat-nhanh-vn.md) §2.1–§2.2 (token, topbar 52px, header bảng 36px, Inter 14px, đo DOM) và
[04](../nhanh/04-web-admin-nextjs.md) §3 (§3.1 ba luật thị giác, §3.2 typography/số). Hiện tại: `apps/admin-web/app/globals.css` (lớp `.nh-*`).

| Hạng mục | Nhanh (nguồn) | Hiện tại (`globals.css`) | Primitive `WP-44` | Ghi chú |
|---|---|---|---|---|
| Nút chính | xanh lá `#059669` (`01` §2.1; `04` §3.1 luật 2) | `.nh-btn-primary` nền `--action-primary` (`:43-51`) | `Button variant="primary"` `--action-primary` `#047857` + `--action-primary-fg` | **S2/`D-356`**: AA **5.48**, hết nợ E1 (BR-11) |
| Nút phụ | viền xám, chữ `--text` (`04` §3.1) | `.nh-btn` cao 36, padding 0 14, radius 8, viền `--border` (`:25-39`) | `Button variant="secondary"` cao `--control-h`, viền `--border` (trang trí, không phải ranh giới control) | nút không thuộc 1.4.11 như control nhập |
| Nút link/ID | xanh dương `#0C83FF` (`01` §2.1) | tab active `--primary` | `Button variant="link"` **chữ** `--link-text` (4.90) | `--link` chỉ gạch chân (E3) |
| Cao nút (3 cỡ) | chưa đo (`M-20`) | 36 (`.nh-btn`), 32 (`BillTable`), 30 (`SavedFilters`) | 3 cỡ `md`/`sm`/`xs` = 36/32/30 | "đề xuất — chưa đo Nhanh"; lấy số đang dùng |
| Ô nhập | chưa đo; viền `#DEE2E6` (`M-21`) | `.nh-input` cao 36, viền `--border`, focus ring `rgb(12 131 255/.12)` (`:54-68`) | `Input` cao `--control-h`, viền **`--border-strong`** `#64748B`, hover viền `--text`, focus `--focus-ring-color` + `--focus-ring` 3px | ranh giới BR-05; hover/focus S4 (BR-26) |
| Tab | 14/500, active gạch chân 2px `--primary`, badge số nền `--primary` chữ trắng (`04` §3.2) | 3 biến thể, cao 38/36/34 (`M-19`; **38** là đa số 3/5 nơi) | `Tabs` cao **38px comfortable** = `calc(var(--control-h) + 2px)` / 34 compact, gạch chân 2px `--link`, `CountBadge` nền `--badge-count-bg-aa` | **`D-329` E-Q5** chốt **38px** (không thêm token — BR-04); `WP-45` `PageTabs` dùng lại |
| Badge/pill | `text-[11px] px-2 py-0.5 rounded-full` (`00-kiem-ke` P-10) | 5 bộ hex nền/chữ (`Badges.tsx:35-66`, `OrderStatusBadge.tsx:4-10`) | `Badge` **12px/500**, cao **20/22px**, viền `1px --<tone>-border-soft`, `--radius-full`, cặp `-soft`/`-on-soft`, `dot` 6px | thay hex (M-16) + S4 (BR-26) |
| Ô bảng / tiêu đề | ô 14/400, cột 13/600 (`04` §3.2); header 36px (`01` §2.2) | `.nh-table` (`:71-95`) | `Table` (trình bày) ở [`04b`](04b-primitive-bo-sung.md) §1.2/BR-30; sort/chọn/lọc/phân trang của `DataTable` ở `WP-45` | bảng trình bày tách khỏi `DataTable` |
| Topbar 52px / Sidebar 256·64 | `01` §2.2 | shell (`WP-47`) | ngoài phạm vi | — |
| Font | Inter, body 14px (`01` §2.1) | `--font`, 14px | mọi primitive `--font-size-base`/`--font`; Storybook `@fontsource/inter@5.3.0` | app 0 px (S1/`D-356`) |
| Nền app / viền / thẻ | `--body-bg` `#E2E6ED`, `--border-color` `#dee2e6` (`01` §2.1) | `.nh-table`/`.nh-input`/`.nh-card` viền `--border` (`:32-100`) | nền `--surface-app` `#F5F7FA`; viền `--border` `#E2E8F0`; thẻ `--surface-card` + `--border-card` + `--shadow-sm` | **S3**: ảnh route đổi theo `02` §7; thẻ nổi rõ |
| Mật độ | hàng 48–56, chữ 13–14 (`04` §3.1) | 52/36 (`:29,88`) | control `--control-h` 36/32 | compact mới |
| Bo góc | `--dialog-inner-border-radius:.5rem` = 8 (`01` §2.1) | `--radius` 8 | `--radius` 8; badge `--radius-full`; nút nhỏ `--radius-sm` 6 | — |

### 2.1 Chỗ cố ý khác Nhanh và lý do

1. **Ranh giới control `--border-strong` (`#64748B`, S3) thay `--border` (`#E2E8F0`).** `.nh-input` cũ dùng `--border` nhưng `--border`/trắng chỉ
   **1.23** — không đủ 3:1 cho ranh giới thiết yếu (WCAG 1.4.11). `--border-strong` mới = **4.76** trên trắng / **4.43** trên nền app (đo N138).
   [02](02-token.md) §4.3 giao việc gán `--border-strong` cho `WP-44`. Vì `WP-44` **chưa chuyển màn**, viền đậm hơn chỉ thấy trong story.
2. **Chữ link dùng `--link-text` (`#0A6FD9`, 4.90) thay `--link` (`#0C83FF`, 3.68).** `D-344` Q2=(b): `--link` chỉ gạch chân/accent không-chữ.
3. **Badge đếm dùng `--badge-count-bg-aa` (`#0A6FD9`) thay `#0C83FF`.** Trắng trên `#0C83FF` = 3.68 (< 4.5, `E4`); bậc AA = 4.90. Lệch 1 bậc xanh
   so với Nhanh — §8 Q4 (`D-352`).
4. **Nút huỷ/xoá đặc dùng `--action-danger` (`#B91C1C`, 6.47) thay `--danger` (`#EF4444`, 3.76).** `E5`; `--danger` giữ cho chữ/viền.
5. **Nút chính sáng nay là `#047857`** (`D-356` — người chốt `D-344` Q1=(b), biên bản `U44-n` S2): trắng **5.48**, hết nợ E1;
   vẫn xanh lá Nhanh (`D-327`); ảnh route đổi **có người chấp nhận** theo [`02-token.md`](02-token.md) §7 (29 ảnh).
6. **Tooltip/Dialog/Drawer/Toast: kích thước chưa có số đo Nhanh** ⇒ "đề xuất — chưa đo" ở §3.3/§6, không bịa số.
7. **Nhanh dùng Angular Material; ta dùng Radix.** Khác nền tảng, giữ cùng kết quả a11y (trap/Esc/role/mũi tên); đúng `D-329` `AQ7`=(a).

---

## §3. Giải phẫu

### 3.1 Quy ước chung (áp cho cả **36** — 24 của tệp này + 12 của [`04b`](04b-primitive-bo-sung.md))

**Cách trình bày (bắt buộc — để sáng==Storybook).** Storybook hiện **không** có pipeline Tailwind: `packages/ui/.storybook/preview.tsx` chỉ nạp
`tokens.css` + `theme.css`, và `Tokens.stories.tsx` ghi chú "KHÔNG dùng pipeline Tailwind trong Storybook: mọi màu/kích thước đọc trực tiếp
`var(--…)`". Vì vậy primitive **tự mang CSS** (`<Tên>.css`, class theo `cva`) và mọi màu/khoảng cách đọc `var(--…)`; JSX **không** chèn hex/rgb.
Gói export source TS (`01` §4.2) nên Next/Vite nạp CSS qua `import "./button.css"`. Nếu `arch`/`ds` sau này bổ sung Tailwind cho Storybook thì
lớp Tailwind ánh xạ token cũng hợp lệ (D2) **nhưng cần một `D-xx` mới** (`D-350` ① hiện chốt CSS thuần `var()`), và giá trị vẫn phải quy về token (`02` §6).

**Nền `body` trong Storybook (S1, bắt buộc).** `packages/ui/.storybook/preview.tsx` phải đặt **bằng CSS thuần** (không Tailwind):
`body { font-family: var(--font); font-size: var(--font-size-base); color: var(--text); background: var(--surface); }` — để Storybook trùng app
(`globals.css:16-22`) và không rơi về `Times New Roman`. Nạp **trước** các story: `@fontsource/inter/400.css`, `/500.css`, `/600.css`, `/700.css`
(`@fontsource/inter@5.3.0`, devDependency `packages/ui`; **không** weight khác — `D-356` (b)).

**Token ngữ nghĩa được phép** (whitelist BR-03): `--action-primary`, `--action-primary-hover`, `--action-primary-active`, `--action-primary-fg`,
`--action-primary-disabled`, `--action-primary-disabled-fg`, `--action-secondary-fg`, `--action-secondary-border`, `--action-secondary-hover-bg`,
`--action-danger`, `--action-danger-hover`, `--action-danger-fg`, `--link`, `--link-hover`, `--link-active`, `--link-text`, `--brand`, `--surface`,
`--surface-card` (S3), `--surface-alt`, `--surface-app`, `--surface-overlay`, `--surface-topbar`, `--surface-row-hover`, `--text`, `--text-muted`, `--text-muted-strong`, `--text-inverse`, `--topbar-text`,
`--text-disabled`, `--border`, `--border-strong`, `--border-card` (S3), `--focus-ring-color`, `--focus-ring`, `--success`, `--warning`, `--danger`, `--info`, `--secondary`, `--success-soft`, `--success-on-soft`, `--danger-soft`,
`--danger-on-soft`, `--warning-soft`, `--warning-on-soft`, `--warning-soft-2`, `--warning-on-soft-2`, `--info-soft`, `--info-on-soft`,
`--primary-soft`, `--primary-on-soft`, `--badge-count-fg`, `--badge-count-bg-aa`, `--radius-sm`, `--radius`, `--radius-full`,
`--shadow-sm`, `--shadow-md`, `--shadow-overlay`, `--z-base`, `--z-sticky`, `--z-dropdown`, `--z-overlay`, `--z-dialog`, `--z-toast`,
`--motion-fast`, `--motion-base`, `--motion-slow`, `--ease-standard`, `--ease-in`, `--ease-out`, `--row-h`, `--control-h`, `--space-0`…`--space-12`,
`--font`, `--font-size-2xs`…`--font-size-4xl`, `--leading-tight`…`--leading-loose`, `--fw-regular`…`--fw-bold`.
**Bổ sung ở `U44-k1`** (đều đã có trong [`02`](02-token.md) — chỉ thêm tên vào danh sách được phép, không khai token mới):
mật độ bảng `--table-header-h`, `--table-cell-py`, `--table-cell-px` ([`02`](02-token.md) §3.11 / BR-09);
viền mềm S4 7 tông `--neutral-border-soft`, `--success-border-soft`, `--warning-border-soft`, `--warning2-border-soft`,
`--danger-border-soft`, `--info-border-soft`, `--primary-border-soft` ([`02`](02-token.md) §3.3/§3.10);
S5 `--font-variant-numeric`, `--tracking-tight` ([`02`](02-token.md) §3.4).

**Hằng số hình học literal (không đọc `--space-*`)**: độ dày viền `1px`; độ dày gạch chân tab active `2px`; offset focus `2px`;
padding dọc badge `2px`; nét spinner `2px`; **kích thước icon `16px`/`20px`** (là kích thước **thành phần**, không phải "khoảng cách layout" nên
không buộc < 4px); **icon phụ/trang trí `12px`** (chevron phân cách, icon `external` của `Link`, chữ `Kbd` — cỡ **phụ**, ngoài icon trong control `16/20px`).
Mọi khoảng cách ≥ 4px đọc `--space-*`.

**Focus (một nguồn).** Trên phần tử **không phải ô nhập** (nút, link, tab, mục menu): `:focus-visible { outline: 2px solid var(--focus-ring-color); outline-offset: 2px; }`.
Trên **ô nhập** (input/textarea/select/combobox trigger): `:focus-visible { outline: none; border-color: var(--focus-ring-color); box-shadow: var(--focus-ring); }`
(cùng recipe `.nh-input:focus` hiện tại `globals.css:65-68`, nhưng đọc token). Không màn nào khác tự đặt ring.

**Trạng thái dùng chung** (chi tiết theo primitive ở §3.4): `default` · `hover` · `focus-visible` · `active` · `disabled` · `loading` · `invalid` (ô nhập + `Checkbox`/`Radio`).

**Bóng / lớp / bo góc**: card overlay dùng `--shadow-overlay`, radius `--radius`; popover/dropdown/tooltip `--shadow-md`, radius `--radius`; tooltip
radius `--radius-sm`; badge/avatar `--radius-full`.

**Theme tối**: primitive đọc token nên đổi theo `[data-theme="dark"]` của `packages/ui`; **không** primitive nào hardcode "light" hay kiểm theme.

### 3.2 Nhóm U44-2 — nhập liệu + hiển thị (15)

#### 3.2.1 `Button`
- **Giải phẫu**: `inline-flex`, `align-items:center`, `gap: 6px` (literal — đồng bộ `.nh-btn` `globals.css:28`), `justify-content:center`, `white-space:nowrap`,
  font `--font-size-base`/`--fw-medium`, radius `--radius`, border `1px` (chỉ variant có viền). Slot **`iconStart`/`iconEnd`** (S4): icon **16px**, gap 6px.
- **Biến thể** (6): `primary` (nền `--action-primary`, chữ `--action-primary-fg`, hover `--action-primary-hover`, active `--action-primary-active`);
  `secondary` (nền `--surface`, viền `--border`, chữ `--text`, hover nền `--surface-alt`); `outline` (nền trong suốt, viền `--border`, chữ `--text`,
  hover nền `--action-secondary-hover-bg`); `ghost` (không viền, chữ `--text`, hover nền `--action-secondary-hover-bg`); `danger` (nền `--action-danger`,
  chữ `--action-danger-fg`, hover `--action-danger-hover`); `link` (không nền/viền, chữ `--link-text`, gạch chân khi hover).
- **Cỡ** (3): `md` cao `var(--control-h)` (36/32), padding-x `--space-3` (12), font 14; `sm` cao `32px`, padding-x `--space-2` (8), font 14;
  `xs` cao `30px`, padding-x `--space-2`, font `--font-size-sm` (13). (`M-20`: 36/32/30 đang dùng.)
- **Trạng thái**: `disabled` → `--action-primary-disabled` + `--action-primary-disabled-fg` (primary), giảm tương tác, `cursor:not-allowed`,
  giữ `aria-disabled`/`disabled`; `loading` → như disabled + `aria-busy="true"` + `Spinner` 16px + `labels.loading` (BR-14). Icon **chỉ** qua 2 slot
  `iconStart`/`iconEnd` (16px, gap 6px, S4); `ghost`/`outline` hover nền `--action-secondary-hover-bg`, `secondary` hover nền `--action-secondary-hover-bg` +
  viền `--border-strong` (đậm hơn rõ); không icon rời tuỳ tiện.
- **Ví dụ**: `<Button variant="primary" size="md">Thêm mới</Button>` (chuỗi "Thêm mới" do app truyền, không phải mặc định của primitive).
- **Tối/compact**: primary tối `#047857` (5.48, `02` §3.10); compact chỉ đổi `md` 36→32.

#### 3.2.2 `IconButton`
- Hình vuông `var(--control-h)` × `var(--control-h)` (md) / 32 / 30; icon `16px` (sm/xs) / `20px` (md); radius `--radius`; biến thể như Button
  (`primary`/`secondary`/`outline`/`ghost`/`danger`). **`aria-label` BẮT BUỘC** (prop required ở type) — không có nhãn thì không render được (a11y).
- Tooltip (tuỳ chọn) qua `Tooltip` (§3.3.1); không dùng `title` trần làm nhãn duy nhất.

#### 3.2.3 `Input`
- Cao `var(--control-h)`, padding-x `--space-3` (12), viền `1px solid var(--border-strong)`, radius `--radius`, nền `--surface`, chữ `--text`
  14px, placeholder `--text-muted` (4.76 trên trắng, E2). Width 100% mặc định.
- **Trạng thái**: `hover` viền **`--text`** (`#0F172A`, 17.85 trên trắng — đậm hơn rõ, S4); `focus-visible` viền `--focus-ring-color` + `box-shadow: var(--focus-ring)`
  (vòng 3px); `disabled` nền `--surface-alt`, chữ
  `--text-disabled`, viền `--border`; `invalid` (`aria-invalid`) viền `--danger` (token ngữ nghĩa công khai, `02` §6: sáng **3.76** / tối **5.29** ≥ 3 UI)
  + chữ lỗi `--danger-on-soft` ở `FormField` (**theme-aware**, §8 Q9 — `D-355`: sáng **8.31** trên `--surface` / **7.74** trên `--surface-app`;
  tối **7.71** trên `--surface` / **9.41** trên `--surface-app`). **Không** dùng `--action-danger` cho viền: `#B91C1C` trên `--surface` tối `#1E293B` ≈ **2.34 < 3** ⇒ hỏng BR-12 (xem §8 Q8 — `D-348`).
- Không tự định dạng tiền/số (Thuộc `MoneyInput`/`QuantityInput` `WP-46`).

#### 3.2.4 `Textarea`
- Như `Input` nhưng `min-height` 3 dòng (`calc(var(--leading-normal) * 3 + var(--space-2) * 2)`), padding `--space-2 --space-3`, `resize:vertical` (mặc định),
  viền `--border-strong`. Cùng trạng thái `Input`.

#### 3.2.5 `Select`
- Nền `radix-ui` Select: trigger giống `Input` (cao `--control-h`, viền `--border-strong`, **hover viền `--text`**, focus `--focus-ring-color` + `--focus-ring` 3px,
  mở khoá bằng `Enter`/`Space`/`ArrowDown` — S4); content
  `--surface-overlay`, `--shadow-md`, radius `--radius`, `--z-dropdown`; item cao `var(--control-h)` (36) comfortable / 32 compact, hover nền
  `--surface-alt`, item chọn có `Check` (Phosphor) + chữ `--text`; nhóm (`SelectGroup`/`SelectLabel`) chữ `--text-muted-strong`
  `--font-size-xs`. Placeholder `--text-muted`. `scrollUpButton`/`scrollDownButton` có `aria-label` do bên gọi truyền.

#### 3.2.6 `Checkbox`
- Ô `18×18`, radius `--radius-sm` (6), viền `1px solid var(--border-strong)` khi chưa chọn; chọn → nền `--action-primary`, dấu `Check` màu
  `--action-primary-fg` (tương phản **5.48** ≥ 3 — thành phần UI, hết nợ E1 `D-356`); `disabled` nền `--surface-alt`, viền `--border`; `invalid` viền `--danger`
  (sáng 3.76 / tối 5.29 ≥ 3 UI — token ngữ nghĩa công khai, không phải alias cấm; §8 Q8 — `D-348`).
  Kích thước chạm tối thiểu: bọc trong vùng 32×32 bằng `--space-*` (không cần đo Nhanh — "đề xuất").
- Nhãn liên kết qua `Label`/`FormField` (`htmlFor` + `id`), không lấy `<th>` làm nhãn (vá A-13).

#### 3.2.7 `Radio` / `RadioGroup`
- Chấm tròn `18×18`, viền `--border-strong`; chọn → viền `--action-primary` + chấm trong `--action-primary`; nhóm `RadioGroup` có
  `aria-labelledby` (truyền `Label` id). Bàn phím: `ArrowUp`/`ArrowDown`/`ArrowLeft`/`ArrowRight` di chuyển + chọn, `Space` chọn (BR-07).

#### 3.2.8 `Switch`
- Rãnh `36×20`, radius `--radius-full`, nền `--border-strong` (chưa bật) → `--action-primary` (bật); núm `--surface` + `--shadow-sm`; `Space` bật/tắt.
  `aria-checked` do Radix đặt. `disabled` nền `--surface-alt`, núm `--text-disabled`.

#### 3.2.9 `Label` / `FormField`
- `Label`: `--font-size-sm` (13) / `--fw-semibold` / `--text`; dấu bắt buộc `*` `aria-hidden="true"` + control `required`/`aria-required`.
- `FormField` (bố cục, không validate): bọc `Label` + control + hint + error; sinh `id` bằng `useId`; nối `htmlFor`/`aria-describedby`;
  error đặt `role="alert"` + `aria-invalid` trên control + chữ `--danger-on-soft` (**theme-aware**, §8 Q9 — `D-355`). Thứ tự: label (trên) → control → hint/error (dưới).
  **Không** ôm React Hook Form/Zod (thuộc `WP-46`); chỉ nhận `error?: string`.

#### 3.2.10 `Badge` (+ `CountBadge`)
- `Badge` pill (S4): cao **20px** (`size="sm"`) / **22px** (`size="md"`), padding `0 var(--space-2)`, viền `1px solid var(--<tone>-border-soft)`,
  `--font-size-xs` (**12px**), `--fw-medium`, `--radius-full`, `white-space:nowrap`.
  `tone`: `neutral` (`--surface-alt` + `--text-muted-strong`), `success` (`--success-soft`/`--success-on-soft`), `warning` (`--warning-soft`/`--warning-on-soft`),
  `warning2` (`--warning-soft-2`/`--warning-on-soft-2`), `danger` (`--danger-soft`/`--danger-on-soft`), `info` (`--info-soft`/`--info-on-soft`),
  `primary` (`--primary-soft`/`--primary-on-soft`). `dot?: boolean`: chấm **6px** trước chữ, màu `currentColor` (= `--<tone>-on-soft`) — S4.
- `CountBadge` (số đếm cho Tabs): nền `--badge-count-bg-aa`, chữ `--badge-count-fg`, `--font-size-2xs`, `--radius-full`, min-width 18, padding `0 var(--space-1)`;
  `count=0` vẫn hiện, dạng `neutral` (xám) theo `04` §3.3. Tối: nền `--badge-count-bg-aa` (#93C5FD) + chữ `--badge-count-fg` (#0F172A) = 9.90.
- `Badge` **không** tự suy màu từ enum nghiệp vụ (bên gọi chọn `tone`); `label`/`children` do bên gọi truyền (không hardcode "Nháp"…).

#### 3.2.11 `Avatar`
- `Radix Avatar`: ảnh (`--radius-full`) hoặc fallback chữ cái đầu (2 ký tự, `--surface-alt` + `--text`, `--fw-semibold`), viền `1px solid var(--border)`.
  Cỡ `sm` 24 / `md` 32 / `lg` 40. Ảnh **bắt buộc `alt`** (prop), fallback ẩn với screen reader nếu tên đã có trong text kề bên.

#### 3.2.12 `Separator`
- `Radix Separator`; ngang cao `1px` nền `--border`, dọc rộng `1px`; mặc định `decorative` (`role="none"`); khi `decorative={false}` có
  `aria-orientation`. Không dùng thay khoảng cách bố cục (dùng `--space-*`).

#### 3.2.13 `Skeleton`
- Khối nền `--surface-alt`, radius `--radius-sm`, shimmer dùng `--motion-slow`; **trang trí** → `aria-hidden="true"`. Để **thông báo** tải, bọc
  vùng bằng `role="status"` + nhãn (hoặc dùng `Spinner` có nhãn) — vá A-19. Kích thước qua props `width`/`height` (nhận số px hoặc chuỗi).

#### 3.2.14 `Spinner`
- Vòng tròn, nét `2px`, màu `--action-primary` (**5.48** ≥ 3 UI trên trắng) trên `--surface`; cỡ `sm` 16 / `md` 20 (đề xuất — chưa đo). `role="status"`,
  **`label` bắt buộc** (đọc lên), hoặc `aria-hidden` khi đã có chữ trạng thái kề bên (`decorative`). Xoay dùng `--motion-slow`; dưới
  `prefers-reduced-motion: reduce` **tĩnh** (BR-21).

#### 3.2.15 `Tabs` (+ `CountBadge`)
- Nền `radix-ui` Tabs: `TabsList` (gap `--space-4`), `TabsTrigger` cao **38px comfortable** = `calc(var(--control-h) + 2px)` (compact = 34px, suy ra;
  **`D-329` E-Q5** chốt 38px — không thêm token theo BR-04), chữ 14/500 `--text-muted-strong` (chưa chọn) /
  `--text` (chọn) + gạch chân `2px var(--link)` (chọn), hover chữ `--text`; `disabled` `--text-disabled`. `TabsContent` padding-top `--space-4`.
- `TabsTrigger count?: number` render `CountBadge` (§3.2.10). `activationMode` mặc định `"automatic"` (mũi tên chuyển tab luôn); `loop` bật.
  Radix đặt `role="tab"`/`aria-selected`/`aria-controls`/`aria-labelledby` (vá A-09).
- **Không tự đếm/tự fetch**: số đếm do server/bên gọi truyền (đúng nguyên tắc `OrderStatusBadge` — UI không tự ghép số).

### 3.3 Nhóm U44-3 — lớp phủ (9)

Quy ước chung lớp phủ: `--z-*` (BR-20), `--shadow-*`, `--motion-fast/base` cho vào/ra, `data-state` (Radix) cho animation; nền mờ
`color-mix(in srgb, var(--surface-app) 60%, transparent)` **hoặc** `--surface-app` với opacity — không hex/rgb (BR-02). Overlay của Dialog/Drawer
dùng `--z-overlay`, content `--z-dialog`; dropdown/popover/tooltip `--z-dropdown`; toast `--z-toast`.

#### 3.3.1 `Tooltip`
- `radix-ui` Tooltip; bong bóng nền `--surface-topbar` chữ **`--topbar-text`** — cặp đọc-theo-theme đã tính: sáng `#252B36`/`#fff` = **14.21**,
  tối `#0B1220`/`#E2E8F0` = **15.19** (`02` §2.1/§3.10). **Không** dùng `--text-inverse` (tối = `#0F172A`, gần nền `#0B1220` ⇒ ≈ **1.05:1**, hỏng BR-12).
  Radius `--radius-sm`, padding `var(--space-1) var(--space-2)`, `--font-size-xs`, `--shadow-md`, mũi tên cùng nền. Mở sau **300ms** hover/focus,
  đóng **100ms** ("đề xuất — chưa đo").
- Chỉ dùng cho thông tin **phụ** (không chứa hành động/lỗi chặn); `Esc` đóng; bàn phím: focus vào trigger hiện tooltip (`aria-describedby` do Radix nối).
- **KHÔNG**: tooltip nội dung tương tác (dùng `Popover`); không dùng `title` trần thay tooltip.

#### 3.3.2 `Popover`
- `radix-ui` Popover; nền `--surface-overlay`, `--border`, `--shadow-md`, radius `--radius`, padding `--space-4`, `--z-dropdown`; canh `side`/`align` +
  `collisionPadding` (`--space-2`).
- Mở: `aria-expanded` trên trigger; focus chuyển vào phần tử focusable đầu (nếu `modal`); `Esc` đóng + trả focus; click ngoài đóng; không khoá cuộn (trừ khi `modal`).
- Nội dung tuỳ ý (form nhỏ, bộ lọc) do bên gọi; **không** tự tải dữ liệu.

#### 3.3.3 `DropdownMenu`
- `radix-ui` DropdownMenu (Nhanh "Thao tác ▾"). Item cao `var(--control-h)`, padding-x `--space-3`, chữ 14 `--text`, icon 16; hover/focus nền
  `--surface-alt` (không chỉ đổi màu chữ); `destructive` item chữ `--danger-on-soft` (**theme-aware**, §8 Q9 — `D-355`); `separator` = `Separator` (§3.2.12); `label` nhóm chữ
  `--text-muted-strong` 12/600; `--z-dropdown`, `--shadow-md`.
- Bàn phím: `ArrowUp/Down` + wrap, `Home/End`, typeahead (chữ cái), `Enter`/`Space` chọn, `Esc` đóng + trả focus, `ArrowRight` mở submenu /
  `ArrowLeft` về cha. Menu không tự đóng sau khi chọn nếu `closeOnSelect={false}`.

#### 3.3.4 `Dialog`
- `radix-ui` Dialog; overlay `--z-overlay`; content `--surface-overlay`, `--shadow-overlay`, radius `--radius`, `--z-dialog`, max-width `sm 400` /
  `md 520` / `lg 720` ("đề xuất — chưa đo"), padding `--space-6`, gap `--space-4`. Bộ phận: `DialogHeader`/`DialogTitle`/`DialogDescription`/`DialogFooter`.
- **Bắt buộc** `title` (nối `aria-labelledby`); `description` tuỳ chọn (`aria-describedby`). Focus trap + khoá cuộn nền; `Esc` đóng; click overlay
  đóng (tuỳ chọn `dismissible`, mặc định true); **trả focus** về trigger khi đóng (BR-09). Nút đóng góc phải dùng `IconButton` + `labels.close`.

#### 3.3.5 `AlertDialog`
- `radix-ui` AlertDialog cho hành động **phá huỷ/không hoàn tác** (huỷ hoá đơn, duyệt lô). Role `alertdialog`; **không** đóng bằng click overlay;
  focus mặc định vào **Cancel** (lựa chọn an toàn); `Esc` kích hoạt Cancel khi có `labels.cancel`, nếu chỉ 1 hành động thì `Esc` không đóng
  (theo Radix AlertDialog — kiểm ở `U44-4`). **Bắt buộc** `title`, `description`, `labels.confirm`, `labels.cancel`; nút confirm dùng
  `Button variant="danger"` khi phá huỷ. **Trả focus** như Dialog.
- **KHÔNG**: dùng cho form dài (dùng Dialog); không tự gọi API (bên gọi xử lý `onConfirm`).

#### 3.3.6 `Drawer`
- `radix-ui` Dialog dạng **sheet** (không thêm gói `vaul`): trượt từ `right` (mặc định, rộng 400 / 560 "đề xuất"), `left`; toàn cao; overlay
  `--z-overlay`; content `--surface-overlay`, `--shadow-overlay`, `--z-dialog`, viền trái `--border`. Focus trap + khoá cuộn + `Esc` + trả focus
  (BR-09). Header (title + `labels.close`) / body cuộn / footer.
- **KHÔNG**: kéo-vuốt để đóng (cần `vaul` — không thêm ở `WP-44`); dùng cho hộp xác nhận ngắn (dùng AlertDialog).

#### 3.3.7 `Toast`
- `sonner`; vị trí mặc định `bottom-right` "đề xuất — chưa đo"; nền `--surface-overlay`, `--shadow-overlay`, radius `--radius`, `--z-toast`,
  viền ngoài `1px solid var(--border)` + **dải nhấn trái `3px solid var(--<tone>)`** với `tone ∈ {success, danger, warning, info}` (token **ngữ nghĩa công khai**,
  không phải alias cấm — §8 Q8/`D-348`; dải màu là **trang trí**, trạng thái còn truyền qua icon + chữ nên không tính 1.4.11). **Icon** 20 trong chip tròn
  `--<tone>-soft`, màu `--<tone>-on-soft` (`02` §2.1/§3.10: sáng 7.29/7.60/6.68/8.01, tối 7.58/7.37/8.85/8.36 — đều ≥ 4.5); chữ nội dung `--text`
  (sáng 17.85 / tối 11.87 trên `--surface-overlay`). Biến thể `success`/`error`/`info`/`warning`/`loading` (loading = `--text-muted-strong` + `Spinner` + `labels.loading`).
- `aria-live`: mặc định `polite`; `error` = `assertive` (vá A-10). Tự đóng **4000ms** success/info, **8000ms** error ("đề xuất"); tối đa **3** cùng lúc;
  có nút đóng `labels.close`. Dưới reduce → không trượt (chỉ mờ dần hoặc hiện ngay).
- **KHÔNG**: toast thay lỗi field (lỗi field ở `FormField`); không chứa nút hành động phức tạp (dùng `action` 1 nút nếu cần).

#### 3.3.8 `Combobox`
- `cmdk` (Nhanh: ô tìm SP kiểu `ProductPicker`). Trigger giống `Input` (**hover viền `--text`**, focus `--focus-ring-color` + `--focus-ring` 3px — S4) + nút mở; popup nền `--surface-overlay`, `--shadow-md`, `--z-dropdown`, radius
  `--radius`, cao tối đa 320 ("đề xuất"); input tìm bên trong; item cao `var(--control-h)`, hover/chọn `--surface-alt`, mục đang hoạt động có
  `aria-selected`; `listbox`/`option`/`combobox` do `cmdk` đặt (vá A-12). Đơn (`multiple=false`) và nhiều (`multiple=true`, chip chọn dùng `Badge`-
  nhưng-chỉ-đọc + nút xoá có `aria-label`).
- Bàn phím: `ArrowUp/Down` di chuyển, `Enter` chọn, `Esc` đóng + trả focus, `Home/End`, gõ để lọc. Trạng thái: `loading` (Spinner trong popup +
  nhãn), `empty` (`labels.empty`, **rỗng ≠ lỗi**), `error` (bên gọi truyền `labels.error`; chữ lỗi `--danger-on-soft` — **theme-aware**, §8 Q9/`D-355`).
- **KHÔNG tự fetch**: bên gọi truyền `items`, `onSearch(query)`, `loading`; giữ đúng ranh giới T3 (`ProductPicker` gọi API ở app — `01` §3.3).

#### 3.3.9 `DatePicker`
- `react-day-picker` trong `Popover`: lịch tháng, ngày chọn nền `--action-primary` chữ `--action-primary-fg`, hôm nay viền `--link-text`, ngoài tháng
  chữ `--text-muted`, ngày disabled `--text-disabled`; điều hướng tháng bằng `IconButton` (`labels.prevMonth`/`labels.nextMonth` làm `aria-label`).
  Trigger hiển thị **`dd/MM/YYYY`** cả `vi`/`en` (03 §5.3, `D-347` AQ4). Chế độ `single` và `range`.
- Bàn phím: mũi tên di chuyển ngày, `PageUp/PageDown` đổi tháng, `Home/End` đầu/cuối tuần, `Enter`/`Space` chọn, `Esc` đóng + trả focus.
- **Nhãn tháng/thứ theo locale**: xem §8 Q2 (`date-fns` peer — chưa có trong `D-329`; chốt `D-349`). **KHÔNG** tính nghiệp vụ ngày (`vnDateToUtcIso`/`todayVn` ở app),
  không chọn giờ.

### 3.4 Ma trận trạng thái (rút gọn)

| Primitive | hover | focus-visible | active | disabled | loading | invalid |
|---|---|---|---|---|---|---|
| Button/IconButton | đổi nền theo variant | outline `--focus-ring-color` | variant `-active`/đậm hơn | `--action-primary-disabled` + chữ disabled | `aria-busy` + Spinner + chặn `onClick` | — |
| Input/Textarea/Select/Combobox | viền `--border-strong` → **`--text`** (đậm hơn, S4) | viền `--focus-ring-color` + vòng 3px `--focus-ring` | — | nền `--surface-alt`, chữ `--text-disabled` | — | viền `--danger`, lỗi `--danger-on-soft` |
| Checkbox/Radio/Switch | viền `--border-strong`→`--text` | `--focus-ring` | — | `--surface-alt`/`--border` | — | viền `--danger` |
| Tabs trigger | chữ `--text` | outline | — | `--text-disabled` | — | — |
| Overlay | item nền `--surface-alt` | outline trong item | — | item `--text-disabled` | Combobox `loading` | Combobox `labels.error` |

### 3.5 Tương phản sáng/tối (đo lại N138; khớp [02-token.md](02-token.md) §2.1/§3.10)

Trạng thái **chọn** của 12 primitive `04b` (Table dòng chọn, ToggleGroup mục chọn, Rating sao) đo ở [`04b`](04b-primitive-bo-sung.md) §3.2.

**Sáng** (nguồn `D-344`; cột "Đạt" theo ngưỡng chữ 4.5 / UI 3):

| Cặp primitive dùng | Tỉ lệ | Nguồn | Đạt |
|---|---|---|---|
| Button primary: `--action-primary-fg`/`--action-primary` `#047857` | **5.48** | `02` §2.1 E1 / `D-356` | Có (hết nợ E1) |
| Button secondary/outline: `--text`/`--surface` | 17.85 | `02` §2.1 | Có |
| Button ghost: `--text`/`--surface-app` | 16.64 | `02` §2.1 | Có |
| Button danger: `--action-danger-fg`/`--action-danger` | 6.47 | `02` §2.1 E5 | Có |
| Button link: `--link-text`/`--surface` (đặt trên card trắng) | 4.90 | `02` §2.1 E3 | Có (trên app = 3.91, không đạt → đặt trên `--surface`) |
| Input: `--text`/`--surface` | 17.85 | `02` §2.1 | Có |
| Placeholder: `--text-muted`/`--surface` | 4.76 | `02` §2.1 E2 | Có |
| Viền control: `--border-strong`/`--surface` | 4.76 | `02` §2.1 | Có (UI) |
| Viền lỗi: `--danger`/`--surface` | 3.76 sáng · 5.29 tối | `02` §2.1 / §3.10 | Có (UI ≥ 3) |
| Chữ lỗi: `--danger-on-soft`/`--surface` | **8.31** (trên `--surface-app` **7.74**) | `02` §3.3 + `a11y` §5 — `D-355` | Có (cặp cũ `--action-danger` = 6.47 trên `--surface` / 6.03 trên `--surface-app` sáng nhưng **2.76 tối** — không đạt, `D-355`) |
| Checkbox/Radio/Switch chọn: glyph `--action-primary-fg`/`--action-primary` | **5.48** | `02` §2.1 E1 / `D-356` | Có (UI ≥ 3, không phải chữ) |
| Badge `-soft`/`-on-soft` (**6 tông**: success/danger/warning/warning2/info/primary) | 7.29 / 7.60 / 6.68 / 6.62 / 8.01 / 7.67 | `02` §2.1 | Có (tối 7.58 / 7.37 / 8.85 / 11.06 / 8.36 / 7.74) |
| Toast icon: `--<tone>-on-soft`/`--<tone>-soft` | 7.29–8.01 | `02` §2.1 | Có (tối 7.37–8.85) |
| Badge neutral: `--text-muted-strong`/`--surface-alt` | 6.92 | `02` §2.1 E2 | Có |
| Tabs label: `--text`/`--surface` | 17.85 | `02` §2.1 | Có |
| Tabs gạch chân: `--link`/`--surface` | 3.68 | `02` §2.1 E3 | Có (UI; kèm đậm chữ làm dấu thứ hai) |
| `CountBadge`: `--badge-count-fg`/`--badge-count-bg-aa` | 4.90 | `02` §2.1 E4 | Có |
| Focus ring: `--focus-ring-color`/`--surface` | 4.90 | `02` §3.10 | Có (UI) |
| Tooltip: `--topbar-text`/`--surface-topbar` | 14.21 sáng · 15.19 tối | `02` §2.1 / §3.10 | Có |
| Separator/border nghỉ: `--border`/`--surface` | 1.23 | `02` §2.1 | Trang trí (không phải ranh giới control) |
| Skeleton: `--surface-alt`/`--surface` | chưa đo | — | Trang trí, `aria-hidden` |

**Tối** (nguồn `02` §3.10 — theme tối **chỉ** trong `packages/ui`): chữ trên `--surface` **11.87**; `--text-muted` **5.71**; Button primary trắng/`#047857`
**5.48** (E1 được sửa); `--link-text` **5.75**; `--danger` chữ **5.29**; `--border-strong` trên `--surface` **3.07** (UI); `--focus-ring-color` **5.75**;
cặp `-soft`/`-on-soft` **7.58 / 7.37 / 8.85 / 11.06 / 8.36 / 7.74**; `CountBadge` `#0F172A`/`#93C5FD` **9.90**; chữ lỗi `--danger-on-soft` trên `--surface`
**7.71** / trên `--surface-app` **9.41** (cặp cũ `--action-danger` trên `--surface-app` = **2.76** — không đạt, `D-355`); `--action-danger` trắng **6.47**.
Kết luận: tối **0 ngoại lệ** (BR-12). Cặp chưa có trong bảng 02 (ví dụ hover của `secondary` tối) ⇒ `a11y` đo ở `U44-4`, không suy đoán.

### 3.6 Theme tối & compact

- **Tối**: không primitive nào tự đổi màu theo theme; đổi nhờ `[data-theme="dark"]` của `packages/ui` (`02` §3.10). Story `Tối` chạy trong
  iframe cách ly của Storybook; **không** bật `data-theme="dark"` trên `<html>` của `apps/admin-web` (`D-344` P2-#1).
- **Compact**: chỉ `--control-h` 36→32 và `--row-h` 52→40 ([02](02-token.md) §3.11). Primitive **chỉ** đọc `--control-h` cho chiều cao; **không**
  hardcode 36. Story `Compact` đặt `data-density="compact"` qua toolbar (`preview.tsx:11-28`). Kích thước chữ/padding **không** đổi (`AQ9`).

---

## §4. Hành vi

### 4.1 Bàn phím (ma trận)

| Primitive | Phím | Hành vi |
|---|---|---|
| Button/IconButton | `Tab`/`Shift+Tab`; `Enter`; `Space` | tới/rời; kích hoạt; kích hoạt. `loading`/`disabled` không kích hoạt. |
| Input/Textarea | `Tab`; phím soạn thảo | chuẩn trình duyệt; `Enter` trong `Textarea` xuống dòng (không submit form nếu `submitOnEnter=false`). |
| Select | `Enter`/`Space`/`ArrowDown` mở; `ArrowUp/Down`; `Home/End`; typeahead; `Enter` chọn; `Esc` đóng; `Tab` đóng+rời | theo Radix Select |
| Checkbox/Switch | `Space` | bật/tắt |
| RadioGroup | `Arrow*` di chuyển + chọn; `Space` chọn; `Tab` vào/ra nhóm | theo Radix |
| Tabs | `ArrowLeft/Right` (hoặc `Up/Down` khi `orientation="vertical"`); `Home/End`; `Enter/Space` | activation automatic; `loop` |
| Tooltip | `Tab` vào trigger; `Esc` | hiện khi focus; ẩn khi blur; `Esc` ẩn |
| Popover/DropdownMenu | `Enter`/`Space`/`ArrowDown` mở; `Arrow*`; `Home/End`; typeahead; `Enter` chọn; `Esc` đóng; `Tab` (Popover modal) | trả focus về trigger |
| Dialog/AlertDialog/Drawer | `Tab/Shift+Tab` trong (trap); `Esc` (Dialog/Drawer đóng; AlertDialog = Cancel); `Enter` kích hoạt nút focus | trả focus khi đóng |
| Toast | `Tab` tới nút đóng; `Esc` đóng (nếu bật) | `aria-live` đọc nội dung |
| Combobox | `ArrowUp/Down`; `Enter`; `Esc`; `Home/End`; gõ lọc | `aria-activedescendant` do `cmdk` |
| DatePicker | `Arrow*`; `PageUp/Down`; `Home/End`; `Enter/Space`; `Esc` | mở/đóng popover, trả focus |

Mọi hành vi trên là **yêu cầu test**: mỗi primitive có ≥ 1 ca `user-event` khẳng định (BR-07/BR-08); `U44-4` chạy lại toàn bộ.

### 4.2 Chuột / cảm ứng

- Hover đổi nền (không chỉ đổi chữ) để có phản hồi rõ; `cursor:pointer` cho phần tử bấm.
- Click ngoài đóng `Popover`/`DropdownMenu`/`Combobox`/`DatePicker`; `Dialog`/`Drawer` đóng khi click overlay (nếu `dismissible`); `AlertDialog`
  **không** đóng khi click overlay.
- Tooltip không hiện trên cảm ứng (không có hover); thông tin phụ vẫn đọc được bằng focus/screen reader.

### 4.3 Màn hẹp

- Bố cục chính ≥ 1280px; **1024px không vỡ**. `Dialog`/`Drawer` giới hạn `max-width` + `max-height` theo viewport, nội dung cuộn trong;
  `DropdownMenu`/`Popover` dùng collision để không tràn mép. Không đổi kích thước control theo viewport (vẫn `--control-h`).

### 4.4 Quyền

- Primitive **không** kiểm quyền (không biết nghiệp vụ). Bên gọi quyết định ẩn/khoá nút (`F9` `nextjs-admin-rules`: UI ẩn ≠ kiểm quyền; server vẫn kiểm).
  `disabled` chỉ là trạng thái trình bày; hành động gửi server **luôn** kiểm quyền.

### 4.5 Lớp phủ, focus, cuộn, chuyển động

- Thứ tự lớp: dropdown/popover/tooltip (`--z-dropdown`) < overlay nền (`--z-overlay`) < dialog/drawer (`--z-dialog`) < toast (`--z-toast`).
- Focus: mở lớp phủ chuyển focus vào trong; đóng **trả** về trigger (BR-09); Dialog/Drawer/AlertDialog khoá cuộn `<body>`.
- Chuyển động: vào/ra dùng `--motion-fast`/`--motion-base` + `--ease-*`; dưới reduce → ~0 (BR-21); Spinner tĩnh dưới reduce.
- Không auto-focus gây nhảy trang khi trang tải; chỉ focus khi người dùng mở lớp phủ.

---

## §5. Nội dung

### 5.1 Hợp đồng chuỗi (nhãn qua props — BR-15)

Primitive **không** chứa chuỗi hiển thị. Bên gọi (`apps/admin-web`) lấy chuỗi từ `next-intl` (`03-i18n.md` §6.1) rồi truyền.
**Hình thức (chốt theo `03` §6.1): object `labels`** cho **bộ nhãn dùng lại**; **thuộc tính ARIA của một instance** (`aria-label`) và **nội dung**
(`children`, `placeholder`, `content`, `title`, `description`) là **prop rời** — không bọc vào `labels` vì chúng là tên truy cập/nội dung của một
lần dùng, không phải bộ nhãn tái sử dụng. Ngoại lệ: `labels.ariaLabel` của `DatePicker` là **nhãn dùng lại đã chốt ở §6.1** (hợp đồng nhãn `D-353`),
khác `aria-label` của một instance đơn. Cách đọc này giữ đúng tinh thần `03` §6.1 ("0 chuỗi trong gói") mà không biến mọi chuỗi thành object.

| Primitive | `labels` (object) — bắt buộc? | Prop nội dung/ARIA rời | Ví dụ (do app truyền, KHÔNG phải mặc định) |
|---|---|---|---|
| Button | `labels?: { loading?: ReactNode }` — tuỳ chọn | `children` (bắt buộc) | `"Thêm mới"` / `labels={{ loading: "Đang lưu…" }}` |
| IconButton | — | `aria-label` (**bắt buộc**) | `"Đóng"` / `"Xoá dòng"` |
| Input/Textarea/Select | — | `placeholder?`, `aria-label?`/liên kết `Label` | `"Tìm sản phẩm (tên / mã / SKU)…"` |
| Label/FormField | — | `label` (bắt buộc), `hint?`, `error?` | `"Tên sản phẩm"` / `"Bắt buộc nhập"` |
| Badge/CountBadge | — | `children`/`label` | `"Đã ghi sổ"` |
| Tooltip | — | `content` (**bắt buộc**) | `"Tồn / Tạm giữ / Có thể bán"` |
| Dialog/Drawer | `labels: { close: string }` — **bắt buộc** | `title` (bắt buộc), `description?` | `title="Xác nhận duyệt lô"` / `labels={{ close: "Đóng" }}` |
| AlertDialog | `labels: { confirm: ReactNode; cancel: ReactNode }` — **bắt buộc** | `title`, `description` (**bắt buộc**) | `title="Huỷ hoá đơn"`, `labels={{ confirm: "Xác nhận", cancel: "Không" }}` |
| Toast | `labels?: { close?: string; loading?: string }` | `message` (nội dung lúc gọi) | `toast.success("Đã lưu phiếu")` / `labels={{ close: "Đóng" }}` |
| Combobox | `labels: { empty: string; clear: string; loading?: string; error?: string }` — empty+clear **bắt buộc** | `placeholder?` | `labels={{ empty: "Không tìm thấy sản phẩm", clear: "Xoá" }}` |
| DatePicker | `labels: { ariaLabel: string; prevMonth: string; nextMonth: string }` — **bắt buộc** | `placeholder?` | `labels={{ ariaLabel: "Chọn ngày", prevMonth: "Tháng trước", nextMonth: "Tháng sau" }}` |

**Ví dụ app tiêu thụ** (không thuộc `packages/ui`):

```tsx
const t = useTranslations("common");
<IconButton aria-label={t("close")} variant="ghost">…</IconButton>
```

### 5.2 Chuỗi mẫu chỉ trong story/test (không ship)

Story và test **được** chứa chuỗi Việt để minh hoạ (như `Tokens.stories.tsx` hiện tại), vì chúng không vào bundle app. BR-15 **miễn** `*.stories.tsx`/`*.test.tsx`.
Không dùng chuỗi mẫu làm giá trị mặc định trong `*.tsx` của primitive.

### 5.3 Định dạng

- Primitive **không** định dạng tiền/số (thuộc `format` `WP-43`, `MoneyInput`/`QuantityInput` `WP-46`). `Input` nhận chuỗi thô.
- `DatePicker` **hiển thị** `dd/MM/YYYY` ở cả `vi`/`en` (`03` §5.3, `D-347` AQ4); giá trị trả về là `Date`/chuỗi ISO do bên gọi quyết định.
- Nhãn tháng/thứ của lịch theo locale — §8 Q2 (`D-349`).

### 5.4 Empty ≠ error

`Combobox`: `labels.empty` (không có kết quả) **khác** `labels.error` (lỗi tải); `labels.loading` khi đang tải. `Toast` không thay lỗi field.
(Vá `X3` `ui-pipeline`.)

---

## §6. API component

Quy ước chung: mọi primitive `forwardRef`, nhận `className`, spread `...rest` xuống phần tử gốc (giữ `data-testid`/`aria-*`/`id`/`name`);
biến thể qua `cva`; controlled/uncontrolled ở lớp phủ theo Radix (`open`/`defaultOpen`/`onOpenChange`).

### 6.1 Props chính

| Primitive | Props | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|---|
| **Button** | `variant` | `"primary"\|"secondary"\|"outline"\|"ghost"\|"danger"\|"link"` | `"secondary"` | primary = xanh lá |
| | `size` | `"md"\|"sm"\|"xs"` | `"md"` | 36/32/30 (md theo `--control-h`) |
| | `loading` | `boolean` | `false` | disable + `aria-busy` + Spinner |
| | `labels.loading` | `ReactNode` | — | thay `children` khi loading (thuộc object `labels`) |
| | `iconStart` / `iconEnd` | `ReactNode` | — | icon **16px**, gap **6px** (S4 — BR-26) |
| | `asChild` | `boolean` | `false` | render phần tử con (vd `next/link`) |
| **IconButton** | `aria-label` | `string` | **bắt buộc** | nhãn truy cập được |
| | `variant`/`size` | như Button | `"ghost"`/`"md"` | — |
| **Input** | `invalid` | `boolean` | `false` | đặt `aria-invalid` + viền `--danger` |
| | `size` | `"md"` | `"md"` | cao `--control-h` |
| **Textarea** | `rows` | `number` | `3` | min-height theo `rows` |
| | `invalid` | `boolean` | `false` | như Input |
| **Select** | `value`/`defaultValue`/`onValueChange` | `string` | — | Radix Select |
| | `placeholder` | `string` | — | do app truyền |
| | `disabled` | `boolean` | `false` | — |
| **Checkbox** | `checked`/`defaultChecked`/`onCheckedChange` | `boolean \| "indeterminate"` | — | Radix |
| | `invalid` | `boolean` | `false` | viền `--danger` |
| | `formControl` | `boolean` | `true` | `true` = như cũ. `false` = ô chỉ là trạng thái UI (ô chọn dòng của `DataTable`): không dựng `<input>` ẩn, **không** gửi giá trị khi nằm trong `<form>` (vẫn nghe `reset`), `name` đi cùng không có tác dụng gửi. Lý do: hiệu năng bảng ảo hoá (`D-660`). Nhánh `false` dùng API `unstable_Provider`/`unstable_Trigger` của Radix (`radix-ui` ghim `1.8.1`) ⇒ rà lại khi nâng Radix |
| **RadioGroup** | `value`/`defaultValue`/`onValueChange` | `string` | — | Radix |
| **Switch** | `checked`/`defaultChecked`/`onCheckedChange` | `boolean` | — | Radix |
| **Label** | `htmlFor` | `string` | — | nối control |
| | `required` | `boolean` | `false` | hiện `*` `aria-hidden` |
| **FormField** | `label`, `hint?`, `error?` | `ReactNode` | — | sinh id, nối `aria-describedby`/`aria-invalid` |
| **Badge** | `tone` | `"neutral"\|"success"\|"warning"\|"warning2"\|"danger"\|"info"\|"primary"` | `"neutral"` | cặp `-soft`/`-on-soft` |
| | `size` | `"sm"\|"md"` | `"md"` | cao 20/22px (S4) |
| | `dot` | `boolean` | `false` | chấm 6px màu `-on-soft` |
| **CountBadge** | `count` | `number` | — | 0 vẫn hiện (xám) |
| **Avatar** | `src?`, `alt?`, `fallback` | `string` | — | `alt` bắt buộc khi có `src`; `fallback` 2 ký tự |
| | `size` | `"sm"\|"md"\|"lg"` | `"md"` | 24/32/40 |
| **Separator** | `orientation` | `"horizontal"\|"vertical"` | `"horizontal"` | Radix |
| | `decorative` | `boolean` | `true` | `role="none"` khi true |
| **Skeleton** | `width`, `height`, `radius?` | `number\|string` | — | `aria-hidden` mặc định |
| **Spinner** | `size` | `"sm"\|"md"` | `"md"` | 16/20 |
| | `label` | `string` | — | **bắt buộc** trừ khi `decorative` |
| | `decorative` | `boolean` | `false` | `aria-hidden` |
| **Tabs** | `value`/`defaultValue`/`onValueChange` | `string` | — | Radix |
| | `activationMode` | `"automatic"\|"manual"` | `"automatic"` | — |
| | `TabsTrigger.count` | `number` | — | render `CountBadge` |
| **Tooltip** | `content` | `ReactNode` | **bắt buộc** | — |
| | `side`/`align`/`delayDuration` | — | `"top"`/`"center"`/`300` | "đề xuất — chưa đo" |
| **Popover** | `open`/`defaultOpen`/`onOpenChange` | `boolean` | — | Radix |
| | `side`/`align`/`modal` | — | `"bottom"`/`"start"`/`false` | — |
| **DropdownMenu** | `items` | `MenuItem[]` | — | `{label,icon?,onSelect?,disabled?,destructive?,type:'item'\|'separator'\|'checkbox'\|'label'}` |
| | `closeOnSelect` | `boolean` | `true` | — |
| **Dialog** | `open`/`onOpenChange` | `boolean` | — | Radix |
| | `title`, `description?`, `labels.close` | `ReactNode`/`string` | — | title + `labels.close` bắt buộc |
| | `size` | `"sm"\|"md"\|"lg"` | `"md"` | 400/520/720 |
| | `dismissible` | `boolean` | `true` | click overlay/Esc |
| **AlertDialog** | `title`, `description`, `labels.confirm`, `labels.cancel` | `ReactNode` | **bắt buộc** | — |
| | `onConfirm`, `tone` | `() => void`, `"danger"\|"default"` | —/`"danger"` | confirm = `Button danger` khi tone danger |
| **Drawer** | `open`/`onOpenChange`, `side` | `boolean`, `"right"\|"left"` | —/`"right"` | Radix Dialog sheet |
| | `title`, `labels.close`, `width` | `ReactNode`/`number` | —/400 | — |
| **Toast** | `tone` | `"success"\|"error"\|"info"\|"warning"\|"loading"` | `"info"` | `sonner` |
| | `duration`, `labels.close` | `number`, `string` | tone-based/— | position `bottom-right` |
| **Combobox** | `items`, `onSearch`, `loading`, `multiple` | `TItem[]`, `(q:string)=>void`, `boolean`, `boolean` | —/—/`false`/`false` | **không** tự fetch |
| | `labels: { empty, clear, loading?, error? }` | `string` | empty+clear bắt buộc | rỗng ≠ lỗi |
| **DatePicker** | `value`/`onChange`, `mode` | `Date \| Range \| null`, `"single"\|"range"` | —/`"single"` | — |
| | `min`/`max`, `disabled?` | `Date`, `(d:Date)=>boolean` | — | lọc ngày |
| | `labels: { ariaLabel, prevMonth, nextMonth }`, `placeholder?` | `string` | ariaLabel+2 nhãn bắt buộc | hiển thị `dd/MM/YYYY` |

### 6.2 Ví dụ dùng

```tsx
// Nút hành động chính + loading chống lặp (F7)
<Button variant="primary" loading={dangLuu} labels={{ loading: "Đang lưu…" }} onClick={luu}>Lưu phiếu (Nháp)</Button>

// Ô nhập có nhãn + lỗi (vá A-04/A-10)
<FormField label="Tên sản phẩm" error={loi}>
  <Input value={ten} onChange={(e) => setTen(e.target.value)} />
</FormField>

// Hộp xác nhận phá huỷ (vá A-06/A-07)
<AlertDialog
  open={mo} onOpenChange={setMo}
  title="Huỷ hoá đơn" description="Thao tác không hoàn tác được."
  labels={{ confirm: "Huỷ hoá đơn", cancel: "Không" }}
  onConfirm={huyHoaDon}
/>
```

### 6.3 Cái **KHÔNG** hỗ trợ (cứng)

1. **Hex/rgb trong primitive** — BR-02; chỉ `var(--…)` (ngoại lệ duy nhất: `rgb()` trong `src/tokens/`).
2. **Dùng `--nh-*` hoặc alias legacy thật** (`--primary*`, `--success-hover`, `--success-active`, `--bg-*`, `--sidebar-*`, `--topbar-bg`)
   — BR-03; dùng tên ngữ nghĩa. Token ngữ nghĩa công khai `--success`/`--warning`/`--danger`/`--info`/`--secondary`/`--brand`/`--topbar-text` **được phép** cho chữ/viền/icon (§8 Q8 — `D-348`).
3. **Chuỗi hiển thị tiếng Việt/`next-intl` trong primitive** — BR-15; nhãn qua props.
4. **Gọi API / import `@ecommerce/api-client` / `@/`** — BR-22; dữ liệu/API ở T3 (`Combobox`/`DatePicker` nhận dữ liệu từ bên gọi).
5. **Tự đếm/tự tính nghiệp vụ** — `Tabs`/`CountBadge` nhận số từ server; `Badge` nhận `tone`; `DatePicker` không tính biên ngày.
6. **Button nhận icon tự do ngoài `children`** — **đã đổi ở S4**: chỉ có **2 slot** `iconStart`/`iconEnd` (16px, gap 6px); **không** `leftIcon`/`rightIcon`
   rời, không icon tuỳ tiện ngoài 2 slot (giữ bố cục thẳng hàng — BR-26).
7. **Tooltip chứa nội dung tương tác** — dùng `Popover`.
8. **Drawer kéo-vuốt** (cần `vaul`, không thêm `WP-44`); **DatePicker chọn giờ** (ngoài phạm vi).
9. **Đóng `AlertDialog` bằng click overlay** (theo Radix).
10. **Đổi token / thêm biến thể màu thương hiệu** — cần `D-xx` (§8).
11. **Deep import** (`@ecommerce/ui/src/...`) — `eslint` chặn; chỉ entry `@ecommerce/ui`.
12. **z-index / transition / màu viết thô** — BR-20/BR-21/BR-02.

### 6.4 Export

`src/index.ts` xuất **named export** cho cả 24 primitive (+12 của [`04b`](04b-primitive-bo-sung.md) §1.2 sau `U44-k2`) + các subcomponent (`TabsTrigger`, `DialogHeader`, `FormField`, `CountBadge`…).
`"sideEffects": ["**/*.css"]` (`01` §4.3) giữ tree-shake; primitive không dùng bị loại. Không export type nội bộ không cần.

---

## §7. Danh sách ảnh dự kiến đổi

### 7.1 `apps/admin-web` — **29 ảnh route đổi do S2/S3 — danh sách ở [`02-token.md`](02-token.md) §7**

| # | Ảnh | Đổi? | Lý do |
|---|---|---|---|
| — | 27 ảnh route + 2 ảnh `en-*` | **CÓ** | nền app `#F5F7FA`, viền `#E2E8F0`, chữ `#0F172A`, `--action-primary` `#047857` (route có nút chính); `WP-44` **không** chuyển màn; người chấp nhận (biên bản `U44-n` §2, `D-356`) |

`expectedSnapshotChanges` cho **route** = **29 ảnh** (danh sách từng ảnh + lý do ở [`02-token.md`](02-token.md) §7). Khác biệt ngoài danh sách đó ⇒ **đỏ**.

### 7.2 Storybook — ảnh story đổi + story S6 mới

- **42 ảnh story primitive của `U44-4` đổi TẤT CẢ** (S1 font, S3 nền/viền, S4) — chụp lại làm ảnh chuẩn mới.
- **5 ảnh token** (`story-compare`, `story-density`, `story-semantics-dark`, `story-semantics-light`, `story-typescale`) **cũng đổi** do S1/S3 —
  `qa` xác nhận khi chụp; bỏ dòng nào thật sự không đổi thì ghi rõ lý do.
- **Thêm ảnh story S6** (`Showcase/DanhSachDonHang`, `Showcase/FormPhieu`, `Showcase/HopThoai` — sáng, comfortable) vào bộ so ảnh.
- **Thêm ảnh story 12 primitive `04b`** (Table, Card, Alert, Breadcrumb, Progress, Accordion, ToggleGroup, Kbd, Steps, DescriptionList, Rating, Link) — `AllStates`
  (+ `Default`/tối/compact nếu dựng), chụp ở `U44-v3`, **baseline chốt ở `U44-k2`** (`D-357` ruling 5; ngoại lệ đã ghi ở BR-19).

Story cũ (`Tokens/*`) **chỉ đổi do S1/S3** như trên, **không** đổi bố cục. Story `Primitives/*` giữ 3 trạng thái (sáng/tối/compact) qua toolbar. Khác biệt ngoài danh sách này ⇒ `qa` coi là **lỗi**.

---

## §8. Câu hỏi mở — **đã TẠM CHỐT** (`D-348`…`D-356`)

`D-329` đã ghim bản gói; các câu dưới đây là **cài đặt subset + ràng buộc API**, không ghim lại bản ghim. UI không thuộc danh sách đỏ ⇒
`decider` **đã TẠM CHỐT** các câu theo **`D-348`…`D-355`** (Q7 áp tiền lệ BR-10, không có `D` mới; Q9 = `D-355`, phiên N136, vá P1 a11y A-02). **Q3 đã được người chốt tại `U44-n` = (b) (`D-356`).**
**Còn phải chờ:** duyệt `DOC-OK` của docrev (`ui-pipeline` §1.4) trước khi `ds`/`fe` dựng — các câu đã có kết luận, **không** còn câu mở.

| # | Câu hỏi | Lựa chọn | Đề xuất | Vì sao | Trạng thái |
|---|---|---|---|---|---|
| **UI-44-Q1** | Cài đặt subset nào ở `WP-44` và có dùng `shadcn` CLI không? (`D-329` đã ghim `radix-ui 1.8.1`, `cmdk 1.1.1`, `sonner 2.0.8`, `react-day-picker 10.0.2`; `shadcn 4.23.1` là dev) | (a) cài đúng 4 gói runtime đã ghim, **bỏ `shadcn` CLI**, tự viết CSS + `cva` trên Radix heads; (b) dùng `shadcn` CLI sinh mã rồi sửa | **(a)** — tự viết CSS + `cva` trên Radix heads | `shadcn` CLI sinh Tailwind + `components.json` mà Storybook **không** có pipeline Tailwind (`preview.tsx`), nên mã sinh mất style; (a) cho sáng==Storybook, 0 phụ thuộc CLI | ✅ **đã chốt — `D-349`**: cài 4 gói runtime theo `D-329` (`radix-ui 1.8.1` ở `U44-2`; `cmdk 1.1.1`/`sonner 2.0.8`/`react-day-picker 10.0.2` ở `U44-3`); **không** `shadcn` CLI; **không** khai `date-fns` thủ công |
| **UI-44-Q2** | `react-day-picker` cần locale lịch `vi`/`en`: dùng peer `date-fns` (chưa có trong `D-329`) hay tránh bằng `labels`/`formatters` + `Intl`? | (a) ghim thêm `date-fns` (peer) và locale `vi`/`en`; (b) không thêm `date-fns`, tự dựng `labels` tháng/thứ từ `Intl` cho `react-day-picker` | **(b)** nếu `react-day-picker 10` cho phép `labels`/`formatters` đầy đủ; nếu không đủ thì **(a)** ghim `date-fns` (1 dòng `D-xx`, ước lượng ~6 KB gzip) | tránh thêm phụ thuộc ngoài `D-329`; `03` §5.3 cần `dd/MM` + thứ/tháng đúng locale | ✅ **đã chốt — `D-349`**: `react-day-picker 10.0.2` kéo **transitive** `date-fns ^4.1.0` + `@date-fns/tz ^1.4.1` (số đo N133) — không khai trực tiếp; ưu tiên `react-day-picker/locale` nếu v10 có, nếu không `Intl`/`labels`; chỉ khi cả hai không đủ mới khai `date-fns 4.1.x` (kiểm ở `U44-3`) |
| **UI-44-Q3** | Nợ AA nút chính sáng (trắng/`#059669` = 3.77, E1): giữ thương hiệu hay đổi biến thể AA? (`02` §8 nói (b)/(c) "chuyển `U44-n`") | (a) giữ `#059669` + trắng, khai ngoại lệ (BR-11); (b) `#047857` (5.48); (c) chữ `#0F172A` (4.74) | **(b) `#047857`** (5.48) — người đã chốt `D-356` | (b)/(c) đổi màu nút chính trên mọi màn sau này = thẩm mỹ + ảnh, cần người | ✅ **`D-356` (người, 29/11/2026) = (b)** `#047857` (5.48); `D-351` **hết hiệu lực**; ngoại lệ BR-11 đã đóng |
| **UI-44-Q4** | Badge đếm tab dùng `--badge-count-bg-aa` (`#0A6FD9`, 4.90) hay đúng Nhanh `--primary` (`#0C83FF`, 3.68, fail AA)? | (a) `-aa` (AA); (b) đúng Nhanh (3.68, ngoại lệ) | **(a)** — chữ 11px là chữ thường, phải ≥ 4.5; lệch 1 bậc xanh, khó thấy; người xem ở `U44-n` nếu muốn tuyệt đối Nhanh | ảnh story badge đếm | ✅ **đã chốt — `D-352`** = `--badge-count-bg-aa` + `--badge-count-fg` |
| **UI-44-Q5** | Cao tab primitive (trước đây đề xuất 36) | **(đã chốt)** | **38px comfortable** = `calc(var(--control-h) + 2px)`, compact 34 (suy ra); **không** thêm token (BR-04) | `D-329` E-Q5 đã chốt **38px** (3/5 nơi đo); `WP-45` `PageTabs` dùng lại | ✅ **đã chốt — `D-354`** = `calc(var(--control-h) + 2px)` = 38/34, không token mới |
| **UI-44-Q6** | Cách trình bày primitive: CSS thuần + `cva` (chạy trong Storybook không Tailwind) hay bổ sung Tailwind cho Storybook rồi dùng lớp Tailwind? | (a) CSS thuần `var(--…)`; (b) thêm Tailwind (plugin Vite) cho Storybook + lớp Tailwind ánh xạ token | **(a)** — CSS thuần `var(--…)` (không bật Tailwind cho Storybook) | Storybook hiện **không** có Tailwind (`preview.tsx`; `Tokens.stories` ghi chú); (a) bảo đảm sáng==Storybook==app, 0 cấu hình thêm | ✅ **đã chốt — `D-350`** = (a) CSS thuần + `cva` + `var()` |
| **UI-44-Q7** | Chữ phụ trên nền app (E2: `--text-muted` 3.86): primitive dùng `--text-muted-strong` mặc định cho hint, hay `--text-muted` và chỉ đặt trên card trắng? | (a) `--text-muted-strong` trên app/nhạt, `--text-muted` trên `--surface`; (b) luôn `--text-muted` | **(a)** — `--text-muted-strong` trên app/nhạt, `--text-muted` trên `--surface` | đạt AA 7.06/6.92; (b) sai AA khi đặt trên nền xám | ✅ **tiền lệ** theo BR-10 (không có `D` mới) = (a) `--text-muted-strong` trên nền app/nhạt, `--text-muted` trên `--surface` |
| **UI-44-Q8** | Cách đọc BR-03 sau khi **thu hẹp** (P1 docrev vòng 1): `--success`/`--warning`/`--danger`/`--info`/`--secondary` có phải **token ngữ nghĩa công khai** (được dùng cho viền lỗi/toast/icon) thay vì alias legacy? (`02` §3.3 xếp chúng trong khối "Legacy alias"; `02` §6 dòng `--success`…`--secondary` lại mô tả là "chữ trạng thái, biểu đồ, icon") | (a) giữ danh sách cấm cũ ⇒ mọi viền lỗi phải dùng `--action-danger` (`#B91C1C` cố định), **hỏng theme tối** (`#B91C1C` trên `--surface` `#1E293B` ≈ **2.34 < 3** ⇒ BR-12 đỏ); (b) coi 5 token là ngữ nghĩa công khai theo `02` §6 (chữ/viền/icon), chỉ cấm alias thật `--primary*`/`--success-hover`/`--success-active`/`--bg-*`/`--sidebar-*`/`--topbar-bg`; `--danger` giữ cho viền lỗi (sáng 3.76 / tối 5.29) | **(b)** — khớp `02` §6, giữ BR-12 tối; (a) chỉ đúng ở theme sáng | Hai cách đọc `02` §3.3 vs §6; xác nhận để `ds`/`a11y`/`qa` không lệch khi dựng `U44-2/3` | ✅ **đã chốt — `D-348`** = (b) |
| **UI-44-Q9** | Màu **chữ đỏ ngữ nghĩa** trên nền thường (chữ lỗi `FormField`, dấu `*` bắt buộc, `destructive` item, `Combobox` error) theo theme: `--action-danger` (cố định cả 2 theme) hay cặp **theme-aware**? | (a) `--danger-on-soft` **theme-aware** (`#991B1B` sáng / `#FCA5A5` tối), **0 token mới**; (b) thêm token `--text-danger` mới; (c) giữ `--action-danger` | **(a)** — `--danger-on-soft`: sáng **8.31**/`--surface` · **7.74**/`--surface-app`; tối **7.71**/`--surface` · **9.41**/`--surface-app`; (c) chỉ 6.47 sáng / 6.03 sáng trên app nhưng **2.76 tối** ⇒ BR-12 đỏ | gom về **một** luật "chữ đỏ ngữ nghĩa trên nền thường = `--danger-on-soft`" (hết 2 sắc đỏ chữ); (b) mở lại BR-04 (0 token mới); giữ viền lỗi `--danger` và nền nút danger `--action-danger` | ✅ **đã chốt — `D-355`** (phiên N136): `--danger-on-soft` theme-aware; **0 token mới**; cặp cũ `--action-danger` không đạt tối **2.76** |

---

## Phụ lục A — Bằng chứng & công cụ (phiên N133)

- **Đồ thị/đọc:** `packages/ui/{package.json,eslint.config.mjs,vitest.config.ts}`, `packages/ui/src/{index.ts,lib/cn.ts,lib/theme.ts,lib/format.ts}`,
  `packages/ui/src/tokens/{tokens.css,theme.css,Tokens.stories.tsx}`, `packages/ui/.storybook/{preview.tsx,main.ts}`, `packages/ui/src/test/setup.ts`;
  `apps/admin-web/app/globals.css`; `apps/admin-web/components/{inventory/Badges.tsx,order/OrderStatusBadge.tsx,inventory/ProductPicker.tsx,notification/BatchApprove.tsx}`.
- **Số đo tái dùng:** `02-token.md` §2.1 (E1–E5 + cặp đạt), §3.3/§3.10 (ngữ nghĩa sáng/tối), §3.11 (compact), §4.3 (`--border-strong` thuộc `WP-44`);
  `00-kiem-ke.md` §3–§6 (32 component, P-01…P-15, M-16/M-20/M-21, A-01…A-19); `01` §2.1–§2.2 (token, 52/36px, Inter 14px); `04` §3 (§3.1 ba luật, §3.2 typography).
- **Bản ghim:** `D-329` (B) — `radix-ui 1.8.1` ~3–10 KB/primitive, `cmdk 1.1.1` ~7–9 KB, `sonner 2.0.8` ~5–7 KB, `react-day-picker 10.0.2` ~10–14 KB,
  `shadcn 4.23.1` dev 0 KB; `class-variance-authority/clsx/tailwind-merge` đã cài (`packages/ui/package.json`).
- **Đã có sẵn:** `cva` được re-export từ `packages/ui/src/index.ts`; `cn()` ở `src/lib/cn.ts`; vitest `jsdom` + `jest-axe` (`src/test/setup.ts`);
  Storybook 10.6.9 + `addon-a11y`/`addon-themes`; `@source "../../../packages/ui/src"` ở `globals.css:3`.
- **Chưa xác minh (thuộc `U44-2/U44-3`, ghi testplan):** peer `date-fns` của `react-day-picker 10`; hành vi `Esc` của `Radix AlertDialog`
  (xác nhận bằng test thực tế); kích thước Tooltip/Dialog/Drawer/Toast chưa có số đo Nhanh ("đề xuất — chưa đo").
- **Không có chuỗi hiển thị trong gói (hiện trạng):** `packages/ui/src` chỉ có chuỗi Việt trong comment/story/test (`01` §6.4.5, `03` BR-07);
  `WP-44` phải giữ nguyên khi thêm primitive (BR-15).

# UI-51 — README nền tảng UI Web Admin (chuỗi `ui-1`)

- **Mã:** `UI-51` · **Trạng thái:** `Draft` (hàng `U51-1`, phiên N176)
- **Ngày:** 03/12/2026 · **Người soạn:** vai `ux` (nhánh `feat/ui-wp51-quan-tri`)
- **Dùng cho:** `ds` dựng component, `fe` chuyển màn, `qa`/`a11y`/`rev` kiểm, `docrev` soát đặc tả — trong `WP-41…WP-51`.
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`) · `D-344` (token v2, theme tối chỉ `packages/ui`) · `D-356` (nút chính sáng
  `#047857`) · `D-361` (cổng ngân sách bundle) · `D-386`/`D-396` (khuôn so ảnh) ·
  [01-kien-truc-ui.md](01-kien-truc-ui.md) §3–§9 · [02-token.md](02-token.md) · [03-i18n.md](03-i18n.md) §3–§6 ·
  [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §3 §9 §10 · [nextjs-admin-rules](../../.claude/skills/nextjs-admin-rules/SKILL.md) ·
  [ui-pipeline](../../.claude/skills/ui-pipeline/SKILL.md).
- **Cách đọc:** mọi con số cấu trúc/phiên bản dưới đây **đo lại N176** trên cây làm việc (đọc `packages/ui`, `apps/admin-web`,
  `tools/`); số đo thẩm mỹ dẫn `docs/nhanh/01-khao-sat-nhanh-vn.md` §2 qua `01`/`02`. Chỗ chưa có nguồn ghi rõ "đề xuất".

Tài liệu này là **hướng dẫn đóng góp**, không phải đặc tả dựng component. Số đo/kích thước/trạng thái của từng thành phần
nằm ở đặc tả WP tương ứng (bảng §1); câu hỏi kiến trúc nằm ở [01-kien-truc-ui.md](01-kien-truc-ui.md).

---

## §1. Mục đích & bản đồ tài liệu

`docs/ui/**` là hợp đồng của nền tảng UI: `ux` viết đặc tả trước, `ds`/`fe` dựng theo, `qa`/`a11y`/`rev` kiểm bằng máy.
Tệp này chỉ đường: mỗi việc tra **một** tệp, không đọc cả bộ.

| Tệp | Nội dung | Dùng khi nào | Trạng thái |
|---|---|---|---|
| [00-kiem-ke.md](00-kiem-ke.md) | Kiểm kê 28 route / 32 component / 15 pattern, nợ a11y A-01…A-22, selector E2E Phụ lục B | Cần **bằng chứng hiện trạng** hoặc biết selector nào không được bỏ | `Draft` |
| [00b-danh-muc-thanh-phan.md](00b-danh-muc-thanh-phan.md) | Danh mục **đầy đủ** T1/T2/template toàn hệ thống, trạng thái ✅/🗓/➕ và hàng phụ trách | Trước khi thêm component: kiểm đã có trong danh mục chưa, tránh dựng trùng | `Draft` |
| [01-kien-truc-ui.md](01-kien-truc-ui.md) | Kiến trúc 4 tầng, gói `packages/ui`, luật import, theme/density/i18n cơ chế, Storybook, ngân sách, chuyển dần | Câu hỏi **ranh giới** gói ↔ app, nơi đặt code, luồng dữ liệu (§13–§17) | `Draft` (của `arch`) |
| [02-token.md](02-token.md) | Token v2: tầng gốc → ngữ nghĩa, thang chữ, khoảng cách, bo góc, theme tối, mật độ, tương phản AA | Cần **tên token/giá trị/ngưỡng tương phản** | `Draft` |
| [03-i18n.md](03-i18n.md) | `next-intl` không routing, 6 namespace, bảng thuật ngữ `vi`/`en`, định dạng theo locale, ánh xạ ảnh | Thêm/sửa **chuỗi hiển thị** hoặc định dạng tiền/số/ngày | `Draft` |
| [04-primitive.md](04-primitive.md) | 24 primitive T1: nhập liệu, hiển thị, lớp phủ — props, trạng thái, số đo | Dựng/kiểm **primitive** (Button, Input, Dialog…) | `Draft` |
| [04b-primitive-bo-sung.md](04b-primitive-bo-sung.md) | 12 primitive bổ sung: `Table`, `Card`, `Alert`, `Breadcrumb`, `Progress`, `Accordion`, `ToggleGroup`, `Kbd`, `Steps`, `DescriptionList`, `Rating`, `Link` | Dựng/kiểm 12 primitive bổ sung (tổng 36) | `DOC-OK` |
| [05-bang-loc.md](05-bang-loc.md) | Pattern dữ liệu: `DataTable`, `FilterBar`, `Pagination`, `PageTabs`, `BulkActionBar`, `ColumnChooser` + mẫu danh sách/chi tiết | Dựng/kiểm **bảng – lọc – phân trang** và luồng URL state | `Draft` |
| [06-form-trang-thai.md](06-form-trang-thai.md) | Form kit (RHF + Zod), `MoneyInput`/`QuantityInput`, `EmptyState`/`ErrorState`/`PageSkeleton`, `ConfirmDialog` | Dựng/kiểm **form, 3 trạng thái trang**, chống bấm lặp | `Draft` |
| [07-shell-thi-diem.md](07-shell-thi-diem.md) | `AppShell`/`Topbar`/`Sidebar`/`CommandPalette` + thí điểm 6 màn kho | Dựng/kiểm **shell**, menu, quyền, thí điểm | `Draft` |
| [08-chuyen-dot-1.md](08-chuyen-dot-1.md) | Chuyển màn đợt 1: Thông báo · Khuyến mại · Khách hàng · Nhân viên | Chuyển các màn nhóm 1 sang primitive/pattern | `Draft` |
| [09-chuyen-dot-2.md](09-chuyen-dot-2.md) | Chuyển màn đợt 2: Đơn hàng · Sản phẩm · Báo cáo · In · Đăng nhập · Trang chủ | Chuyển các màn nhóm 2 | `Draft` |
| [10-pos.md](10-pos.md) | POS: bán lẻ tại quầy, DS hoá đơn bán lẻ, trả hàng, `Templates/POS` | Chuyển/tách `PosTerminal` | `Draft` |
| [11-ci-linux.md](11-ci-linux.md) | Ảnh chuẩn so trên Linux (236 PNG), bản vá CI `11b`, PR xếp chồng `tich-hop/ui` → `main` (WP-52) | Sinh/kiểm ảnh Linux, áp bản vá CI, kế hoạch merge | `Draft` |
| [12-bundle.md](12-bundle.md) | Tối ưu ngân sách bundle 9 route danh sách (< 200 KiB First Load JS, Linux): `exports` con, Radix subpath, lazy có điều kiện (WP-52) | Tách barrel/Radix, nhảy ngưỡng bundle, đo lại trên Linux | `Draft` |

Nguồn ngoài bộ `docs/ui`:

| Tệp | Dùng khi nào |
|---|---|
| [01-khao-sat-nhanh-vn.md](../nhanh/01-khao-sat-nhanh-vn.md) §2 | Số đo gốc của Nhanh (mật độ, cỡ chữ, padding bảng, màu) — mọi "giống Nhanh" phải dẫn §2 |
| [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §3 §9 §10 | Token/định dạng Việt Nam/ngưỡng hiệu năng của Web Admin |
| [decisions.md](../nhanh/decisions.md) | `D-xx` mới nhất chạm UI; quyết định **thắng** tài liệu khi mâu thuẫn |
| [bang-phien-ui-1.md](../agents/bang-phien-ui-1.md) | Hàng `U<n>-<k>`, phạm vi từng bước, trạng thái chuỗi |
| [ui-pipeline](../../.claude/skills/ui-pipeline/SKILL.md) | Luật U1/U2/U3, khung đặc tả 7 mục, DoD từng bước |
| [nextjs-admin-rules](../../.claude/skills/nextjs-admin-rules/SKILL.md) | Hợp đồng API, 3 trạng thái, định dạng VN, cổng FE |

Quy ước đọc: `01` §x là [01-kien-truc-ui.md](01-kien-truc-ui.md); "đo N176" là số đo trong phiên này; "đề xuất" là chưa có
nguồn đo và **không** dùng làm tiêu chí nghiệm thu.

---

## §2. Cách dùng nền tảng

### 2.1. Một cửa import

```ts
import { Button, DataTable, EmptyState, ErrorState, PageSkeleton, money, qty } from "@ecommerce/ui";
```

- `packages/ui/package.json` (đo N176) chỉ mở ba cửa: `.` → `src/index.ts`, `./tokens.css`, `./theme.css`.
- **Cấm deep import** `@ecommerce/ui/src/**`: làm exports map vô nghĩa và khoá refactor (`01` §4.3, §5.1 hàng 2).
  ESLint của gói đang **error**; ESLint của app đang **warn**, nâng **error** ở `U51-2`.
- App nhận CSS token bằng `apps/admin-web/app/globals.css` (đo N176): `@import "tailwindcss"` →
  `@import "@ecommerce/ui/tokens.css"` → `@source "../../../packages/ui/src"`. Thiếu `@source` thì class trong gói **không
  sinh CSS** (`01` §4.4). `theme.css` hiện **chưa** được app nạp (theme tối chưa bật — xem §2.3); Storybook nạp cả hai tệp.
- Gói xuất **named export** để tree-shake; `sideEffects` chỉ đánh dấu `**/*.css`, nên component không dùng bị loại.

### 2.2. Chỉ dùng token

Màu, cỡ chữ, khoảng cách, bo góc, bóng, chuyển động **chỉ** qua `var(--…)` hoặc lớp Tailwind ánh xạ `@theme`.
Cấm mã hex/rgb trong component; hex chỉ được khai **một lần** ở `packages/ui/src/tokens/tokens.css`
(`01` §3.2, `ui-pipeline` D2; đo N176: `eslint` của gói đã chặn import, luật cấm hex là việc của `U51-2`).

| Nhóm | Token ngữ nghĩa | Giá trị / nguồn |
|---|---|---|
| Nút chính | `--action-primary` → `var(--nh-green-900)` | `#047857`, chữ trắng 5.48:1 (`D-356`; `tokens.css` dòng 44). Màu thương hiệu Nhanh là `--nh-green-600: #059669` — primitive, không dùng trực tiếp cho nền nút |
| Link / tab active | `--link` → `var(--nh-blue-500)`; chữ link `--link-text` → `--nh-blue-700` | `#0C83FF` cho gạch chân/accent; `#0A6FD9` cho **chữ** link đạt AA (`tokens.css` dòng 58–61) |
| Topbar | `--surface-topbar` → `var(--nh-gray-800)` | `#252B36` (`tokens.css` dòng 70) |
| Font | `--font`, `--font-size-base` | Inter, gốc **14px** (`tokens.css` dòng 123–129) |
| Khoảng cách | `--space-0…--space-12` | thang 4px (`tokens.css` dòng 138–141) |
| Bo góc | `--radius-sm` / `--radius` / `--radius-full` | 6 / 8 / 9999px (`D-344` Q5) |
| Mật độ | `--row-h`, `--control-h` | 52/36px (comfortable) → 40/32px (compact); **chỉ 2 token này đổi** (`tokens.css` dòng 157–164) |
| Focus | `--focus-ring`, `--focus-ring-color` | 3px `rgb(12 131 255 / .12)` — ngoại lệ rgb **chỉ trong tệp token** |

Token cũ (`--primary`, `--success`, `--bg-*`, `--sidebar-*`…) là **alias tương thích** cho `.nh-*`; code mới dùng token ngữ
nghĩa (`--action-*`, `--surface-*`, `--text-*`, `--border-*`).

### 2.3. Theme và mật độ

- Cơ chế: hai thuộc tính trên `<html>` — `data-theme="light|dark"` và `data-density="comfortable|compact"`
  (`01` §6.1, §6.3). Root layout đọc cookie `nh-theme` / `nh-density`; hàm thuần `resolveTheme()` / `resolveDensity()`
  xuất từ `@ecommerce/ui` (`packages/ui/src/lib/theme.ts`, đo N176).
- `DARK_THEME_ENABLED = false` tới khi **toàn bộ** `.nh-*` đã gỡ (`U51-2`; `.nh-card` có thể tới `U51-3` theo `UI-51-AQ1`(a)):
  app luôn phát `data-theme="light"` dù cookie là `dark` (`theme.ts:17`; `02-token.md` §4.2).
- Muốn **audit/so ảnh theme tối** phải làm **hai** việc, không phải chỉ bật cờ: (1) thêm
  `@import "@ecommerce/ui/theme.css"` vào `apps/admin-web/app/globals.css` — hiện tệp này **chỉ** `@import` `tokens.css`,
  `theme.css` mới chỉ được Storybook nạp; (2) đặt `DARK_THEME_ENABLED = true`. Việc này thuộc `U51-3`, **sau** khi `.nh-card`
  migrate theo `UI-51-AQ1`(a) — bật cờ mà quên import thì route vẫn sáng và "audit tối" là giả.
- Storybook là nơi duy nhất xem tối/compact đầy đủ: toolbar **Theme** (Sáng/Tối), **Mật độ** (Comfortable/Compact),
  **Ngôn ngữ** (`packages/ui/.storybook/preview.tsx`, đo N176).
- Màn hình mới phải đúng ở **cả 4 tổ hợp** Sáng/Tối × Comfortable/Compact, kể cả focus ring và viền.

### 2.4. i18n (`vi` gốc, `en`)

- Cơ chế: `next-intl` **không routing**, locale đọc từ cookie `NEXT_LOCALE` (`vi` mặc định), không tiền tố URL, không
  công tắc ngôn ngữ ở Topbar (`D-346`, `01` §6.4, `03-i18n.md` §3).
- Chuỗi nằm ở `apps/admin-web/messages/vi.json` (gốc) và `en.json`. Script `apps/admin-web/scripts/check-i18n.mjs`
  (đo N176) bắt buộc: tập khoá `vi` **bằng** tập khoá `en`; khoá ASCII camelCase; **6 namespace** `common`, `shell`,
  `menu`, `auth`, `dashboard`, `format` — namespace thứ 7 làm cổng đỏ.
- Gói `packages/ui` **0 chuỗi hiển thị, 0 `next-intl`**: component nhận `labels`/`messages`/`title` qua props
  (`01` §6.4.5; ESLint gói chặn `next-intl`). Story/test được phép có chữ mẫu.
- Thêm chuỗi: sửa **cả** `vi.json` và `en.json`, chạy `pnpm --filter @ecommerce/admin-web run check:i18n` (exit 0).
- Nhãn nghiệp vụ giữ nguyên văn Nhanh; bảng thuật ngữ `vi`/`en` ở `03-i18n.md` §5.1.

### 2.5. Định dạng Việt Nam

Dùng hàm thuần xuất từ `@ecommerce/ui` (`packages/ui/src/lib/format.ts`, đo N176):

```ts
money(1470000)            // "1.470.000" (VND, không tự thêm ₫)
qty(1.25)                 // "1,25" — tối đa 3 chữ số thập phân
dateOnly("2026-11-04…")   // "04/11/2026"
dateTime("…")             // "04/11/2026 14:30"
```

- Tham số `locale` có mặc định `"vi"`; `en` → `en-US` cho số, `en-GB` cho ngày (giữ `dd/MM`, 24h). Locale thiếu/lạ ⇒ `vi-VN`.
- Múi giờ cố định `TIME_ZONE = "Asia/Ho_Chi_Minh"`; tiền luôn VND, `₫` chỉ ở dòng tổng (`nextjs-admin-rules` U2–U3).
- Nhập tiền qua `MoneyInput` (giá trị thô `66000`), số lượng qua `QuantityInput`; không tự `toLocaleString` rải rác.

### 2.6. Ba trạng thái và chống bấm lặp

Mọi màn có dữ liệu phải có **đủ ba** trạng thái, và **empty ≠ error** (`ui-pipeline` X3, D6/F6):

| Trạng thái | Component | Hợp đồng đo được (N176) |
|---|---|---|
| Loading | `PageSkeleton` | prop `variant` (`list`/`detail`/`form`/`dashboard`) + `label` bắt buộc trên `role="status"` |
| Empty | `EmptyState` | `title` bắt buộc; **không** `role="alert"` (rỗng không phải lỗi); `action` do app truyền |
| Error | `ErrorState` | `role="alert"`; chỉ hiện nút thử lại khi có `onRetry` **và** `retryLabel`; `code` là mã ngắn, không stack trace |

- Chống bấm lặp: nút gửi async dùng `Button loading` (disable + nhãn đang xử lý) **và** single-flight ở server action/route
  (F7). Test phải chứng minh bấm đúp ⇒ **một** lời gọi.
- Lỗi API: `normalizeApiFailure` + `applyFieldErrors` + `useApiErrorToast` (xuất từ gói) để map `problem+json` sang toast và
  lỗi từng trường.

### 2.7. Icon

- Trong `apps/admin-web`: `@phosphor-icons/react` (`^2.1.7`, đo N176). Icon trang trí `aria-hidden`; nút chỉ có icon dùng
  `IconButton` + `aria-label`.
- Trong `packages/ui`: không thêm phụ thuộc icon; component dùng SVG nội tuyến (ví dụ `ExportButton`). Lý do: gói không kéo
  thêm dependency ngoài `D-xx` (`01` §10, `ui-pipeline` D7).

---

## §3. Thêm component mới

### 3.1. Cây quyết định: T1 / T2 / T3 / mẫu trang

| Dấu hiệu | Tầng | Nơi đặt | Ví dụ |
|---|---|---|---|
| Hạt cơ bản, a11y, không biết nghiệp vụ, không gọi API | **T1 Primitive** | `packages/ui/src/primitives/<Ten>/` | `Button`, `Input`, `Dialog` |
| Ghép nhiều T1 thành cấu trúc có props, **≥ 2 bên gọi thật** | **T2 Pattern** | `packages/ui/src/patterns/<Ten>/` | `DataTable`, `FilterBar`, `EmptyState` |
| Chỉ để trình diễn ghép trang bằng dữ liệu giả | **Template** | story `packages/ui/stories/Templates/*.stories.tsx`; test `src/templates/*.test.tsx` | `Templates/POS` |
| Biết DTO/API/quyền/URL/cookie, hoặc nhãn nghiệp vụ cứng | **T3 Domain — ở lại app** | `apps/admin-web/components/**` | `OrderStatusBadge`, `PosTerminal` |

- Chiều phụ thuộc một chiều `T3 → T2 → T1 → T0`; cấm ngược (`01` §3.1).
- Chưa có **bên gọi thứ hai** ⇒ để ở app (T3) cho tới khi có; không dựng pattern "để dành" (`01` §3.3).
- Gói **không** import `next/*` bắt buộc, `next-intl`, `@ecommerce/api-client`, alias `@/`, không đọc cookie/localStorage,
  không giữ schema Zod nghiệp vụ (`01` §5.1; ESLint gói đang chặn).
- Kiểm trùng trước khi dựng: tra [00b-danh-muc-thanh-phan.md](00b-danh-muc-thanh-phan.md) — nếu đã có thì **mở rộng**, không
  tạo bản thứ hai.

### 3.2. Bố cục tệp và export

```
packages/ui/src/primitives/Widget/
├─ Widget.tsx          # component, "use client" chỉ khi có hook/state Radix
├─ Widget.css          # style colocate, chỉ var(--token)
├─ Widget.stories.tsx  # story
└─ Widget.test.tsx     # Vitest + Testing Library + axe
```

- Pattern thay `primitives/` bằng `patterns/`; template đặt story ở `stories/Templates/`, test ở `src/templates/`.
- Component thuần trình bày **không** gắn `"use client"` để dùng được từ RSC và giảm JS client (`01` §5.2).
- Xuất **một cửa**: thêm named export vào `packages/ui/src/index.ts` (kèm `type` nếu có). Không tạo index riêng trong thư mục
  con để tránh deep import.
- Không đặt server action/server-only code trong gói; phần nối dữ liệu (auth, `MENU`, quyền) ở app (`01` §3.3).

### 3.3. Story

- Story phải xem được ở **Sáng + Tối + Compact** (toolbar Storybook); trạng thái nào cần dữ liệu khác thì thêm story riêng.
- Story đặt theo tầng: `Tokens/*`, `Primitives/*`, `Patterns/*`, `Templates/*`; **không** story cho T3 domain (`01` §7.1).
- Storybook có `addon-a11y` + `addon-themes`; `pnpm --filter @ecommerce/ui build-storybook` phải exit 0.

### 3.4. Test và axe

- Mỗi component mới/đổi: test Vitest + Testing Library; assert axe **0 vi phạm** (`jest-axe`; setup/matcher ở
  `packages/ui/src/test/`, đo N176). Ca tích hợp của QA ở `packages/ui/test/`.
- Test phải kiểm **hành vi** (bàn phím, focus, single-flight, trạng thái), không chỉ snapshot.
- Test mới cần **negative control**: đột biến làm test đỏ, khôi phục làm xanh, ghi bằng chứng (xem R-15).

### 3.5. i18n

- Component gói: **không** hard-code chuỗi hiển thị; nhận `labels`/`title`/`description` qua props (mẫu `D-353`).
- Màn app: thêm khoá vào **cả** `messages/vi.json` và `messages/en.json`, đúng 6 namespace; chạy `check:i18n`.
- Chuỗi động (số dòng, tên cột) dùng ICU placeholder, không nối chuỗi thủ công.

### 3.6. Phụ thuộc

- Thêm thư viện **chỉ khi có `D-xx`**: tên gói, bản **ghim chính xác**, lý do, gzip ước lượng, đường lùi (`ui-pipeline` §1.4, D7).
- **Không** bản beta/rc trừ khi `D-xx` ghi ngoại lệ (tiền lệ: `next-auth 5.0.0-beta.32` ở app, không thuộc gói UI).
- Bản đang ghim trong gói (đo N176): `radix-ui 1.8.1`, `@tanstack/react-table 9.3.1`,
  `@tanstack/react-virtual 3.14.28`, `react-hook-form 7.92.0`, `@hookform/resolvers 7.0.9`, `zod 4.6.7`, `sonner 2.0.8`,
  `react-day-picker 10.0.2`, `cmdk 1.1.1`, `class-variance-authority 0.7.1`, `clsx 2.1.1`, `tailwind-merge 3.7.1`.
- Gói không tự nâng cấp; lockfile chỉ `ds`/`fe`/`ops` được sửa (`.claude/scopes.json`).

### 3.7. Lệnh chạy và cập nhật tài liệu

Chạy tối thiểu trước khi mở PR (từ gốc repo; đo N176 là các script **có thật**):

```powershell
pnpm lint
pnpm --filter @ecommerce/ui typecheck
pnpm --filter @ecommerce/admin-web typecheck
pnpm --filter @ecommerce/ui test
pnpm test
pnpm --filter @ecommerce/ui build
pnpm build
pnpm --filter @ecommerce/ui build-storybook
pnpm --filter @ecommerce/ui contrast
pnpm --filter @ecommerce/admin-web run check:i18n
pnpm gen:api; git diff --exit-code packages/api-client/schema.d.ts
```

- Trước push: `pwsh -File tools/kiem-tat-ca.ps1`; trước merge: `... -DayDu` (gồm E2E 8 luồng, so ảnh 27 route + 27 ca axe).
- Tài liệu: `pwsh -File tools/kiem-link-tai-lieu.ps1`; nếu có mermaid: `npm --prefix tools run check:mermaid`.

Cập nhật tài liệu **trong cùng PR**:

1. Đặc tả `docs/ui/<số>-<ten>.md`: kích thước/props/trạng thái/BR của component mới.
2. [00b-danh-muc-thanh-phan.md](00b-danh-muc-thanh-phan.md): đánh dấu ✅ và hàng phụ trách.
3. Mục **"Danh sách ảnh dự kiến đổi"** của đặc tả: story/route nào sẽ khác ảnh chuẩn và vì sao — đây là căn cứ **duy nhất**
   để QA chấp nhận khác biệt ảnh (`ui-pipeline` §1.1, §3.1).
4. Nếu đổi ranh giới gói/route/luồng dữ liệu: báo `arch` cập nhật [01-kien-truc-ui.md](01-kien-truc-ui.md) (vai `ux` không sửa tệp này).

---

## §4. Checklist review UI

Dùng cho PR chạm UI (component, màn, token, story). Mỗi mục ghi **cách kiểm** để người review không phải đoán.
Cột "Luật" ánh xạ `ui-pipeline` D1–D8 và `nextjs-admin-rules`.

### 4.1. Kiến trúc và ranh giới

| ID | Luật | Kiểm | Cách kiểm (máy / thao tác) |
|---|---|---|---|
| **R-01** | D1 | Component dùng chung sống ở `packages/ui`; app **không** định nghĩa lại primitive/pattern đã có | Xem diff: file mới dưới `packages/ui/src/{primitives,patterns,templates}`. `rg -n "export (function|const) (Button|Input|Select|DataTable|FilterBar)\\b" apps/admin-web` ⇒ 0 định nghĩa mới (trừ wrapper T3 có lý do trong đặc tả) |
| **R-02** | D1, `01` §3.3 | Không dựng pattern "để dành": T2 phải có **≥ 2 bên gọi thật** | Đếm call site trong diff; < 2 ⇒ để ở app (T3) |
| **R-03** | `01` §5.1 | Không deep import, không phụ thuộc ngược | `rg -n "@ecommerce/ui/src/" apps packages` ⇒ 0; `rg -n "from \"@/|next-intl|@ecommerce/api-client" packages/ui/src` ⇒ 0 (ESLint gói đã error) |

### 4.2. Token, theme và a11y

| ID | Luật | Kiểm | Cách kiểm (máy / thao tác) |
|---|---|---|---|
| **R-04** | D2 | Không hex/rgb trong component; chỉ token | Trên **tệp thuộc diff**: `rg -n "#[0-9a-fA-F]{3,8}|rgba?\\(" <files>` (loại trừ `packages/ui/src/tokens/`) ⇒ 0 |
| **R-05** | D2 | Không màu tuỳ ý trong Tailwind (`bg-[#…]`, `text-[rgb(…)]`) | `rg -n "\\[#[0-9a-fA-F]{3,8}\\]|\\[rgb" apps/admin-web packages/ui/src` ⇒ 0 |
| **R-06** | D8-a11y | Tương phản token AA: chữ ≥ 4.5:1, UI/chữ lớn ≥ 3:1, **cả** theme tối | `pnpm --filter @ecommerce/ui contrast` exit 0 (theme tối 28/28 cặp); bảng cặp ở `02-token.md` §3.10 |
| **R-07** | D3, a11y | Story sáng + tối + compact; axe **0 critical/serious** trên story và route, cả hai theme | `build-storybook` exit 0; mở story đổi toolbar Theme/Mật độ; `pnpm --filter @ecommerce/ui test` (jest-axe) exit 0; route: `e2e/visual/specs/03-axe.spec.ts` xanh |
| **R-08** | a11y | Bàn phím và focus nhìn thấy | Thao tác: Tab/Shift+Tab đúng thứ tự; Esc đóng lớp phủ **và trả focus**; Enter/Space kích hoạt; mũi tên trong menu/tabs/combobox; focus ring 3px `--focus-ring`; `Dialog`/`AlertDialog`/`Drawer` giữ focus trap |

### 4.3. i18n và nội dung

| ID | Luật | Kiểm | Cách kiểm (máy / thao tác) |
|---|---|---|---|
| **R-09** | D4 | Mọi chuỗi hiển thị mới qua i18n; `vi` = `en` | `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0; `rg -nP "[\\x{00C0}-\\x{1EF9}]" packages/ui/src -g "*.ts" -g "*.tsx" -g "!*.stories.tsx" -g "!*.test.*"` ⇒ chỉ còn dòng comment |
| **R-10** | D4 | Khoá mới thuộc 6 namespace, camelCase; không namespace thứ 7 | `check-i18n.mjs` in `check:i18n OK`; đọc `messages/vi.json` + `en.json` cùng PR |
| **R-11** | U2–U3 | Tiền/số/ngày đúng định dạng VN và theo locale | Gọi `money/qty/dateOnly/dateTime` từ `@ecommerce/ui`; không `toLocaleString` tự phát; `MoneyInput` nhận giá trị thô |

### 4.4. Hợp đồng hành vi và E2E

| ID | Luật | Kiểm | Cách kiểm (máy / thao tác) |
|---|---|---|---|
| **R-12** | D5 | Giữ `data-testid`, URL, tham số query, thứ tự luồng | `git diff -- apps/admin-web/e2e` **rỗng**; đếm `data-testid` trên màn đã đổi: sau ≥ trước; danh sách route không đổi |
| **R-13** | D6 | Không đổi hành vi nghiệp vụ, lời gọi API, `schema.d.ts` | `pnpm gen:api; git diff --exit-code packages/api-client/schema.d.ts` exit 0; diff không chạm `lib/api.ts`, server action, `lib/schemas/**` |
| **R-14** | D6, X3 | Đủ loading/empty/error; empty ≠ error; chống bấm lặp | Đọc màn: có `PageSkeleton` + `EmptyState` + `ErrorState`; `EmptyState` không `role="alert"`, `ErrorState` có; test bấm đúp ⇒ 1 request |

### 4.5. Cổng dựng và hiệu năng

| ID | Luật | Kiểm | Cách kiểm (máy / thao tác) |
|---|---|---|---|
| **R-15** | D7 | Phụ thuộc mới có `D-xx`, ghim chính xác, không beta/rc | Xem `package.json` diff: có tên `D-xx` trong PR; version **không** `^`/`~`; không `-beta`/`-rc` ngoài ngoại lệ đã ghi |
| **R-16** | D8 | Trang danh sách < **200 KB gzip** JS | `pnpm build`; `pwsh -File tools/kiem-ngan-sach-bundle.ps1` (9 route chuẩn, `D-361`). **Lưu ý Windows:** script mặc định **bỏ đo** và exit 0 — số thật lấy trên CI Linux hoặc lượt `-GhiBaseline` |
| **R-17** | DoD | Không giảm số ca test | Ghi số ca `pnpm test` + `pnpm --filter @ecommerce/ui test` trước/sau; số sau ≥ trước |
| **R-18** | negative control | Test mới thực sự bắt lỗi | `pwsh -File tools/agents/negative-control.ps1 -File <tệp> -Find "<chuỗi>" -Replace "<đột biến>" -TestCommand "<lệnh test>" -Testplan docs/tests/UI-<số>-testplan.md -Id NC-<n>` ⇒ đỏ rồi xanh, bằng chứng ghi testplan |

### 4.6. Ảnh chuẩn và tài liệu

| ID | Luật | Kiểm | Cách kiểm (máy / thao tác) |
|---|---|---|---|
| **R-19** | `ui-pipeline` §3.1 | Ảnh chuẩn chỉ đổi trong "danh sách ảnh dự kiến đổi" | `git status --short apps/admin-web/e2e/visual/__screenshots__` — mọi tệp phải có trong mục §7 của đặc tả WP; tệp ngoài danh sách ⇒ **đỏ**, dừng, báo ORCH. `ds`/`fe` không commit ảnh chuẩn |
| **R-20** | tài liệu là hợp đồng | Đặc tả + danh mục + danh sách ảnh đã cập nhật; link không gãy | `pwsh -File tools/kiem-link-tai-lieu.ps1` PASS; [00b](00b-danh-muc-thanh-phan.md) đã đánh dấu; đặc tả có BR kiểm được |
| **R-21** | D5, `ui-pipeline` §3.2 | Verdict review/a11y đúng khuôn, P1 phải vá | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-<số>-review.md` (và `...-a11y.md`) exit 0; `VERDICT: PASS | CHANGES`; P1 = critical/serious |

Ghi chú: checklist này **không** thay testplan. `qa` vẫn phải phủ từng `BR-NN` của đặc tả và ghi negative control.

---

## §5. Trạng thái và việc kế tiếp

### 5.1. Đang ở đâu

- `WP-41…WP-50` đã xong theo [bang-phien-ui-1.md](../agents/bang-phien-ui-1.md) (hàng `U50-5` ✅, N175): gói `@ecommerce/ui`
  có **36 thư mục primitive**, **43 thư mục pattern** (gồm hook `useApiErrorToast`), 10 mẫu trang (test ở `src/templates/`;
  story hiện có 6 tệp ở `stories/Templates/`), token v2, i18n, shell, POS (đo N176 trên cây làm việc).
- Bộ ảnh chuẩn route hiện là **27 ảnh** chụp được (không phải 37 route kế hoạch) — `01` §7.3; thư mục
  `apps/admin-web/e2e/visual/__screenshots__/` có **236 tệp PNG** (đo N176), gồm ảnh route và ảnh story; ca axe route nằm ở
  `e2e/visual/specs/03-axe.spec.ts`.
- `U51-1` (phiên này): tệp README này + `arch` bổ sung [01-kien-truc-ui.md](01-kien-truc-ui.md) §18 theo thực tế + đề xuất sửa
  `04` §1 gửi người qua `docs/inbox/`.

### 5.2. Việc kế tiếp của `WP-51`

| Hàng | Việc | Vai |
|---|---|---|
| **`U51-2`** | ESLint nâng **mức lỗi**: cấm `<button>/<input>/<select>` thô và mã màu hex/`style` màu trong `apps/admin-web`; gỡ **toàn bộ** `.nh-*` + CSS cũ (`.nh-card` có thể tới `U51-3` theo `UI-51-AQ1`(a)); gỡ gói thừa; báo cáo bundle | `ds` |
| **`U51-3`** | Audit toàn bộ: route × (sáng/tối) × (`vi`/`en`) axe 0 P1; so ảnh; E2E + Playwright đầy đủ; review | `qa` · `a11y` · `rev` |
| **`U51-4`** | Bản vá CI trong `docs/ops/` (lint, storybook, so ảnh, axe, bundle — **không** sửa `ci.yml`); tài liệu deploy trong `docs/ops/` có đường lùi; G6 `-DayDu`; đẩy fast-forward vào `tich-hop/ui` | `ops` · ORCH |
| **`U51-n`** | Người áp bản vá CI, sửa `04` §1 theo đề xuất, ký biên bản đóng chuỗi, merge `tich-hop/ui` → `main` (`D-115` ⑤) | người |

### 5.3. Điểm phải nhớ khi đóng chuỗi

1. **Theme tối app-wide chỉ bật sau khi toàn bộ `.nh-*` đã gỡ** (`U51-2`; `.nh-card` có thể tới `U51-3` theo
   `UI-51-AQ1`(a)): `DARK_THEME_ENABLED` còn `false` khi `.nh-*` chưa gỡ (`packages/ui/src/lib/theme.ts:17`,
   `02-token.md` §4.2). Bật sớm ⇒ màn còn `.nh-*` (light-only) sẽ sai màu.
2. **Không đổi ngưỡng để xanh**: ngưỡng ảnh `maxDiffPixelRatio: 0.001` và bộ mask giữ nguyên (`D-386`, `D-396`); DB tất định
   là nợ của `U42-4`/`U51-4`, không phải lý do nới ngưỡng.
3. **Chi tiết kiến trúc WP-51** (luật ESLint mức lỗi, ranh giới gỡ `.nh-*`, thứ tự audit) xem
   [01-kien-truc-ui.md](01-kien-truc-ui.md) §18 do `arch` bổ sung — tệp này **không** chép lại.
4. **Ngoài phạm vi chuỗi**: storefront (`web-002`, `web-003`), dữ liệu menu 180 mục, nội dung nghiệp vụ từng màn — không đưa
   vào PR UI; thấy việc ngoài hàng ⇒ `docs/inbox/UI-<số>-ngoai-pham-vi.md`.

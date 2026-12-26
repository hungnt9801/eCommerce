# UI-41 — Kiến trúc nền tảng UI Web Admin (4 tầng + gói `packages/ui`)

- **Mã:** `UI-41` · **Trạng thái:** `Draft`
- **Ngày:** 28/11/2026 · **Người soạn:** vai `arch` (phiên N120, nhánh `feat/ui-wp41-nen`, hàng `U41-1`)
- **Cập nhật:** N129 (29/11/2026) — vai `arch`, hàng `U43-1`, nhánh `feat/ui-wp43-i18n`: chốt **cơ chế i18n** ở §6.4 (khớp
  [03-i18n.md](03-i18n.md)); sửa §6.1, §9.3 hàng 43, §10.2 (`next-intl`/`dayjs`), R9, §12 (`UI-43-AQ1…AQ4`); `D-347` chốt (a). 0 tệp code đổi.
- **Cập nhật:** N144 (30/11/2026) — vai `arch`, hàng **`U45-1`**, nhánh `feat/ui-wp45-bang-loc`: thêm **§13** (luồng dữ liệu bảng/lọc cho
  `WP-45`: state URL thuộc app, pattern controlled — §4.6 của [05-bang-loc.md](05-bang-loc.md) giao `arch`); cập nhật §3.2 (ràng buộc T2),
  §5.2 (một dòng), §10.2 (`react-table`/`react-virtual`/`nuqs` theo `D-329`), §12 (`UI-45-AQ1…AQ3`). Bản ghim `nuqs` **chờ `D-xx` của `U45-1`**.
  0 tệp code đổi.
- **Cập nhật:** N154 (01/12/2026) — vai `arch`, hàng **`U47-1`**, nhánh `feat/ui-wp47-thi-diem`: thêm **§15** (luồng dữ liệu shell +
  ánh xạ 6 màn kho cho `WP-47`: ranh giới 8 thành phần shell, hợp đồng props/slot, nơi giữ auth/`MENU`/quyền/cookie, phụ thuộc &
  đường lùi, rủi ro riêng). Ratify hướng §3.3 cho shell; **0 tệp code đổi**, không sửa [07-shell-thi-diem.md](07-shell-thi-diem.md).
- **Cập nhật:** N171 (03/12/2026) — vai `arch`, hàng **`U50-1`**, nhánh `feat/ui-wp50-pos`: thêm **§17** (tách `PosTerminal`
  1134 dòng cho `WP-50`: 7 tệp `terminal/*` + hook, sở hữu state/luồng IndexedDB, ranh giới T3/T2, 2 prop additive
  `EditableGrid`, phân tích Q2 toàn màn hình, rủi ro `R38…R45`, lệch phát hiện). 0 tệp code đổi; **không** sửa
  [10-pos.md](10-pos.md).
- **Cập nhật:** N176 (03/12/2026) — vai `arch`, hàng **`U51-1`**, nhánh `feat/ui-wp51-quan-tri`: thêm **§18** (quản trị UI:
  luật ESLint mức lỗi + thứ tự bật để `pnpm lint` xanh, gỡ `.nh-*`, audit toàn bộ, bản vá CI, rủi ro/đường lùi). Đo lại và
  sửa **chỉ** các câu đã sai/lỗi thời: §2 (script `lint` đã có từ `U41-2`), §4.2 (`transpilePackages` đã bật), §5.3 (ESLint
  đã dựng; chốt mức lỗi `U51-2`), §7.3 (xác nhận 27 ảnh route thật), §9.2 (còn 39 tham chiếu `.nh-*` / 19 tệp), §10.1
  (sửa `file:dòng` `package.json` + `next-auth` ghim chính xác). 0 tệp code đổi; **không** sửa
  [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) (đề xuất ở `docs/inbox/UI-51-de-xuat-04`).
- **Cập nhật:** N180 (03/12/2026) — vai `arch`, hàng **`U52-1`**, nhánh `feat/ui-wp52-ci-linux`: cập nhật **§7.2** (hiện trạng
  harness/ảnh: config riêng kế thừa root, bộ ảnh Windows `D-331` → tái sinh 236 PNG Linux ở `WP-52`), **§7.3** (xác nhận 236 PNG
  + danh sách ảnh ở [11-ci-linux.md](11-ci-linux.md) §7), **§18.5** (dạng bản vá CI + ngưỡng axe chờ `D-xx` §3.2) và **R51**
  (áp ở `U52-4` theo `D-404` ③). 0 tệp code đổi; **không** sửa [11-ci-linux.md](11-ci-linux.md).
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`, người chốt 28/11/2026) · `D-328` (cổng vào `probe-cong-tai-lieu.ps1`) ·
  [00-kiem-ke.md](00-kiem-ke.md) (kiểm kê 28 route / 32 component / 15 pattern) · số đo Nhanh
  [01-khao-sat-nhanh-vn.md](../nhanh/01-khao-sat-nhanh-vn.md) §2 · stack [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §1–§3 §9–§10 ·
  luật FE [nextjs-admin-rules](../../.claude/skills/nextjs-admin-rules/SKILL.md) · dây chuyền [ui-pipeline](../../.claude/skills/ui-pipeline/SKILL.md).
- **Phạm vi dùng:** khung kiến trúc cho `WP-42…WP-51`; `ux` viết đặc tả `02-token.md`…`10-pos.md` theo khung này, `ds` dựng
  `packages/ui`, `fe` chuyển màn, `qa` dựng harness so ảnh, `decider` TẠM CHỐT bảng gói + bản ghim (§10).
- ⚠️ **Chưa duyệt bởi người; dùng cho U1.** Không phải đặc tả dựng component — số đo/trạng thái từng primitive thuộc `04-primitive.md`
  (`U44-1`). Bảng gói ở §10 là **ĐỀ XUẤT**, không phải quyết định; chỉ `D-xx` của `decider` mới ràng buộc.

Cách đọc: `file:dòng` §1–§17 đã được `Read`/`codegraph_explore` trên cây làm việc ngày 28/11/2026 (đỉnh `99e922e`);
**N176 (03/12/2026) đo lại** các mục bị sửa (§2, §4.2, §5.3, §7.3, §9.2, §10.1) và toàn bộ §18 trên nhánh
`feat/ui-wp51-quan-tri`. Số **chưa kiểm** được ghi rõ là "chưa kiểm", không suy đoán.

---

## §1. Bối cảnh & mục tiêu

### 1.1 Vì sao cần design system

`apps/admin-web` hiện là **một app Next.js tự viết toàn bộ lớp trình bày**: 28 route trang, 32 component export, 15 nhóm
pattern lặp mà **0 component dùng chung** cho bảng/lọc/tab/phân trang ([00-kiem-ke.md](00-kiem-ke.md) §4 P-01…P-15).
Hệ quả đo được:

- Cùng một khái niệm "bảng danh sách" có **2 bộ số đo** (`.nh-table` 14px/52px so với bảng tự chế 12px) — `app/globals.css:71-95`
  so với `app/[business]/order/manage/page.tsx:298`.
- 15 pattern lặp ⇒ mỗi lần sửa hành vi (ví dụ phân trang vô hiệu đúng cách) phải sửa **8 nơi**, và đã có nơi làm sai (A-08).
- Không có token tầng ngữ nghĩa ⇒ màu hex rải trong component (≥ 20 chỗ, M-16) và **token dùng mà không khai** (`--brand`,
  `--surface`) gây sai màu thật (M-15).

Chuỗi `ui-1` (`WP-41…51`) biến lớp trình bày thành **design system có hợp đồng**, giữ nguyên hành vi nghiệp vụ và giao diện.

### 1.2 Mục tiêu của WP-41 (nền)

1. Chốt **ranh giới 4 tầng** và **gói `packages/ui`** để các WP sau không phải quyết lại chỗ đặt code.
2. Chốt **nơi chạy** Storybook + so ảnh + ngân sách bundle, để `qa`/`ops` có chỗ gắn cổng.
3. Chốt **luật chuyển dần**: giữ selector/URL/hành vi, `.nh-*` sống tới `WP-51`.
4. Đưa **danh sách gói + bản ghim đề xuất** cho `decider` TẠM CHỐT (kèm ngoại lệ `next-auth` beta và biểu đồ SVG thay Recharts).

### 1.3 Ngoài phạm vi

- Không viết code, không tạo `packages/ui`, không cài gói, không đổi `pnpm-lock.yaml` (việc của `U41-2` do `ds`).
- Không đặc tả số đo/trạng thái từng component (`02-token.md`…`10-pos.md`).
- Không đổi API, không đổi `schema.d.ts`, không migration.
- Không chốt bản ghim: §10 chỉ là đề xuất.

---

## §2. Hiện trạng & vấn đề (dẫn chứng, không chép lại bảng)

Tóm tắt từ [00-kiem-ke.md](00-kiem-ke.md); chi tiết và `file:dòng` đầy đủ ở tệp đó.

| Vấn đề | Bằng chứng | Hệ quả cho kiến trúc |
|---|---|---|
| **0 `data-testid`** | `grep -rn "data-testid" apps/admin-web --include=*.tsx --include=*.ts` = **0** (28/11/2026) | "Giữ selector" ở §9 nghĩa là giữ selector **đang có** (Phụ lục B) + **thêm** `data-testid` không phá chúng |
| **Token thiếu & hex rải rác** | thiếu `--radius-sm`, `--primary-active`, `--success-active`, `--table-cell-py/px` (`app/globals.css:8-29`); `var(--brand)`/`var(--surface)` **không khai** — M-15; ≥ 20 hex trong component — M-16 | Tầng T0 phải là **nguồn duy nhất**; component **cấm** hex (luật D2 của `ui-pipeline`) |
| **15 pattern lặp** | bảng P-01…P-15: 11 thanh lọc, 8 phân trang, 12 khối lỗi, 7 cổng quyền, 6 skeleton | T2 phải gom thành pattern có props; mỗi pattern cần **≥ 2 bên gọi thật** trước khi dựng |
| **Nợ a11y 19 mục** | §6 `00-kiem-ke.md` có **22 dòng** A-01…A-22: **19 mục nợ** (A-01…A-19, P2/P3) và 3 dòng không phải nợ (A-20 "0 ảnh", A-21/A-22 tốt); 2 hộp thoại tự viết thiếu focus trap (`components/notification/BatchApprove.tsx:123-124`, `TemplateVersionEditor.tsx:386-387`); `window.prompt` (`components/pos/VoidBillButton.tsx:38`) | Dialog/AlertDialog **phải** lên từ Radix ở T1, không "tự viết lại" |
| **Shell dính server action** | `Topbar` là server component chứa `"use server"` (`components/shell/Topbar.tsx:16-24`); `Sidebar` là client (`Sidebar.tsx:1`) | Shell không thể bê nguyên vào gói: pattern chỉ nhận **slot** (`sidebar`/`topbar`/`children`) |
| ~~**Không có script `lint`**~~ → **đã có (từ `U41-2`)** | `apps/admin-web/package.json:11` = `eslint .`; `packages/ui/package.json:18` = `eslint src --max-warnings=0`; gốc `package.json:7` = `pnpm -r --if-present lint` | Tiền đề ESLint (§5) **đã tồn tại**. Nợ còn lại: app dùng `toWarn()` nên **0 error / 9 460 warn** (đo N174); đóng nợ ở `U51-2` (§5.3, §18) |
| **Chuỗi tiếng Việt nằm trong component** | nhãn/menu/thông điệp rải khắp `app/**` + `lib/menu.ts` | i18n (`WP-43`) phải đặt ranh giới: **gói không chứa chuỗi nghiệp vụ**, nhận `messages`/`labels` qua props |

---

## §3. Kiến trúc 4 tầng

### 3.1 Luật một chiều

```
domain → pattern → primitive → token
```

Được phép phụ thuộc **xuống**; **cấm** phụ thuộc **lên**. Một `import` ngược chiều biến gói thành app thu nhỏ và khoá
đường chuyển dần (bài học K-10 của `abp-module-rules` áp cho FE: module không phụ thuộc ngược app).

### 3.2 Bảng tầng

| Tầng | Trách nhiệm | Được phụ thuộc | **KHÔNG** được | Ví dụ hiện tại | Gói / vị trí |
|---|---|---|---|---|---|
| **T0 Token** | biến màu ngữ nghĩa, thang chữ, khoảng cách 4px, bo góc, bóng, z-index, chuyển động; `[data-theme=dark]`, `[data-density=compact]` | — (CSS thuần) | import React; chứa từ nghiệp vụ; hex **ngoài** tệp token | `app/globals.css:8-29` (`:root`); `:40` `font-size:14px` | `packages/ui/src/tokens/*.css`, xuất qua `@ecommerce/ui/tokens.css` |
| **T1 Primitive** | hạt cơ bản có a11y: Button, Input, Select, Combobox, Checkbox, Switch, Badge, Tabs, Tooltip, Popover, DropdownMenu, Dialog, AlertDialog, Drawer, Toast, Skeleton, Spinner, DatePicker | T0 + `react` + Radix + `cmdk` (Combobox) | biết nghiệp vụ ("Đơn hàng", "Tồn"), gọi API, import `@/lib/*` hay `schema.d.ts`, tự đặt màu hex | `.nh-btn` (`app/globals.css:25-51`), `.nh-input` (`:54-69`), hình dạng badge (`components/inventory/Badges.tsx:35-66`) | `packages/ui/src/primitives/` (WP-44) |
| **T2 Pattern** | cấu trúc ghép được: DataTable, FilterBar, PageTabs, Pagination, BulkActionBar, ColumnChooser, FormField/MoneyInput/QuantityInput, EmptyState/ErrorState, AppShell khung, Chart | T0 + T1 + lib headless (TanStack, `react-hook-form`…) | gọi API; đọc cookie/token; **đọc URL** (`searchParams`/`nuqs`); **truy cập storage ngoài adapter app truyền** (§13.3); nhãn nghiệp vụ **cứng** (nhận `labels`/`messages` qua props); tự định nghĩa màu; **giữ schema/zod nghiệp vụ** (nhận `schema`/`form` qua props — §14.1) | `BillTable` (`components/inventory/BillTable.tsx:57`), `BalancesTable` (`BalancesTable.tsx:14`), `TemplateTable` (`TemplateTable.tsx:24`), `StackedBarChart` (`StackedBarChart.tsx:26`) | `packages/ui/src/patterns/` (WP-45/46/47/49) |
| **T3 Domain** | ghép theo nghiệp vụ: `OrderStatusBadge` (5 tông màu), `ProductPicker` (gọi API tìm SP), `PosTerminal`, `BillForm`, `PermissionMatrix`, các form khách/khuyến mại | tất cả tầng trên + `@/lib/*`, `schema.d.ts`, server action | được `packages/ui` import ngược; đặt hex; tự viết lại primitive/pattern đã có | `OrderStatusBadge.tsx:16`, `PosTerminal.tsx:49`, `BillForm.tsx:69` | **ở lại** `apps/admin-web/components/**` (xem AQ4) |

### 3.3 Ở lại `apps/admin-web` vs lên `packages/ui`

| Thành phần | Quyết định | Vì sao (có bên gọi thật?) |
|---|---|---|
| `Sidebar`, `Topbar`, khung AppShell | **Tách**: khung trình bày (`AppShell` nhận `sidebar`/`topbar`/`children`) lên T2; phần nối dữ liệu (auth, `MENU`, `getGrantedPermissions`) **ở lại** `app/[business]/layout.tsx:18-41`; server action `signOut` **ở lại** `components/shell/Topbar.tsx:16-25` | `Topbar.tsx:16-25` chứa server action — không chuyển được vào gói không có Next runtime |
| `StockBadge`, `OrderStatusBadge`, `DirectionBadge` | **Ở lại** (T3), dựng trên primitive `Badge` + token | Chỉ `apps/admin-web` dùng; chưa có bên gọi thứ hai. Chuyển lên = thêm bề mặt không có người dùng (bài học #3) |
| `ProductPicker` | **Ở lại** (gọi API + `schema.d.ts`); **phần hộp thoại/kết quả** dùng `Combobox` T1 (`cmdk`) | Tách được: shell combobox dùng chung, nạp dữ liệu ở app |
| `StackedBarChart` | **Lên** T2 (Chart), thuần SVG, nhận `points`/màu token | 2 bên gọi thật: `app/[business]/page.tsx` + `report/revenue/page.tsx`; SVG thuần không phụ thuộc lib |
| `BillTable`, `BalancesTable`, `TemplateTable`, `QueueTable` | **Lên** T2 dưới dạng `DataTable` + cấu hình cột; logic riêng (bulk, CSV, in) tách ra khỏi bảng | ≥ 2 bên gọi mỗi pattern (P-01) |
| `lib/format.ts` | **Lên** `packages/ui/src/lib/format.ts`: `TIME_ZONE` + **hàm hiển thị** thuần nhận `locale` (mặc định `vi`, §6.4.6); `apps/admin-web/lib/format.ts` **re-export** các hàm đó + **giữ tại app** `vnDateToUtcIso`/`todayVn` (nghiệp vụ biên ngày) | 23 tệp gọi không sửa (đo N129); `test/format.test.ts` xanh; không đẩy nghiệp vụ ngày vào gói trình bày |
| `lib/api.ts`, `lib/auth.ts`, `lib/menu.ts` | **Ở lại** tuyệt đối | BFF/token/quyền là ranh giới app (`nextjs-admin-rules` A1–A2) |

---

## §4. Gói `packages/ui`

### 4.1 Tên và cấu trúc

Tên: **`@ecommerce/ui`** (khớp tiền tố `@ecommerce/*` đang dùng: `@ecommerce/admin-web`, `@ecommerce/api-client`).

```
packages/ui/
├─ package.json          # name @ecommerce/ui, private, sideEffects: ["**/*.css"]
├─ tsconfig.json         # strict, noEmit, jsx preserve (đồng bộ apps/admin-web/tsconfig.json)
├─ vitest.config.ts      # environment "jsdom" (khác app: app dùng "node" cho hàm thuần)
├─ src/
│  ├─ tokens/            # T0 — tokens.css, theme.css (dark), density.css
│  ├─ primitives/        # T1 — mỗi primitive 1 tệp + story + test cạnh nhau
│  ├─ patterns/          # T2
│  ├─ lib/               # cn(), format (theo locale), hook thuần không phụ thuộc Next
│  └─ index.ts           # điểm xuất DUY NHẤT
├─ stories/              # truyện tầng (Tokens/*, Patterns/*) nếu không colocate
├─ test/                 # vùng ghi của qa (theo .claude/scopes.json) — ca tích hợp + axe
└─ .storybook/           # main.ts, preview.tsx, decorator theme/density/locale
```

### 4.2 Cách build: xuất source TS + `transpilePackages` (khuyến nghị) hay build bằng `tsup`

| | **A. Xuất source TS** (khuyến nghị) | **B. Build bằng `tsup`/`tsc` ra `dist`** |
|---|---|---|
| Cách làm | `exports["."] = "./src/index.ts"`; `apps/admin-web/next.config.ts` thêm `transpilePackages: ["@ecommerce/ui"]` | `pnpm --filter @ecommerce/ui build` sinh `dist/`; consumer đọc `dist/index.js` + `.d.ts` |
| Tiền lệ trong repo | `packages/api-client/package.json:6-9` đã xuất source TS (`"." : "./src/index.ts"`) — nhưng chỉ **type-only**, nên chưa từng cần `transpilePackages` | — |
| Ưu | 0 bước build, HMR tức thì, Storybook/Vitest đọc cùng nguồn, `tsc --noEmit` phủ luôn gói | Ranh giới rõ, đóng gói được, không phụ thuộc transpile của Next |
| Nhược | Next **phải** transpile gói; quên `transpilePackages` ⇒ lỗi khó hiểu (`JSX not enabled`); không phát hành ngoài được | Thêm bước build vào mọi cổng + `.d.ts` lệch; sửa component phải build lại mới thấy trong app; chậm vòng lặp |
| Khuyến nghị | **A** — đúng quy mô một app, một gói, một người dùng (monorepo nội bộ) | Dùng khi cần phát hành ngoài (không có nhu cầu) |
| Đường lùi | Chuyển sang B: thêm `build` + `exports` trỏ `dist`, giữ nguyên `src` — **không đổi API công khai**, chỉ đổi `package.json` | — |

**Bắt buộc kèm A — đã áp dụng (đo N176):** `apps/admin-web/next.config.ts:11` đã có `transpilePackages: ["@ecommerce/ui"]`, và
`apps/admin-web/Dockerfile:29` đã có `COPY packages/ui/package.json packages/ui/package.json` (tầng cache) + `:37`
`COPY packages/ui packages/ui` (mã nguồn) — thiếu bước này job `docker-build` đỏ vì `pnpm install --frozen-lockfile` không thấy gói.
`.dockerignore:12` đã loại `**/node_modules` nên không cần sửa. (Số dòng gốc `next.config.ts:3-20`/`Dockerfile:27-36` là mốc 28/11;
tệp đã dài thêm, `file:dòng` đúng nay là `:11`, `:29`, `:37`.)

### 4.3 Exports map và peer deps

```json
{
  "name": "@ecommerce/ui",
  "exports": {
    ".": "./src/index.ts",
    "./tokens.css": "./src/tokens/tokens.css",
    "./theme.css": "./src/tokens/theme.css"
  },
  "sideEffects": ["**/*.css"]
}
```

- **Cấm deep import** (`@ecommerce/ui/src/patterns/DataTable`): mọi thứ đi qua `src/index.ts`.
- Named export từ index để bundler **tree-shake**; `"sideEffects"` chỉ đánh dấu CSS ⇒ component không dùng bị loại.
- `peerDependencies`: `react`, `react-dom` (đúng bản app dùng); `next` là **optional peer** (chỉ vài chỗ dùng `next/link`); `tailwindcss` **không** là peer (chỉ là build-time của app).
- `dependencies` (không phải peer): Radix, `cmdk`, `sonner`, `react-day-picker`, `class-variance-authority`, `clsx`, `tailwind-merge`, TanStack — **đúng phiên bản `decider` ghim ở §10**; gói không tự nâng cấp.
- `@ecommerce/api-client` **không** là dependency của `@ecommerce/ui` (xem §5 hàng 4).

### 4.4 Tailwind v4 `@source`

`apps/admin-web/app/globals.css:2` đang `@import "tailwindcss";`. Tailwind v4 **chỉ quét tệp trong dự án** ⇒ phải khai báo nguồn ngoài:

```css
@import "tailwindcss";
@import "@ecommerce/ui/tokens.css";
@source "../../../packages/ui/src";
```

Đường dẫn tính từ `apps/admin-web/app/globals.css` → gốc repo → `packages/ui/src`. Thiếu `@source` ⇒ class trong gói **không sinh CSS**
(hiện tượng "mất style chỉ ở Storybook/app", khó đoán). Cách chặn: story bắt buộc hiển thị đúng + so ảnh (§7).

### 4.5 Test và Storybook đặt ở đâu

| Loại | Vị trí | Ai sở hữu (`.claude/scopes.json`) |
|---|---|---|
| Unit + axe của từng component | `packages/ui/src/**/*.test.tsx` (colocate) | `ds` (vùng ghi `packages/ui/**`) |
| Ca tích hợp / trang thử của QA | `packages/ui/test/**/*.test.tsx` | `qa` (vùng ghi riêng) |
| Story | `packages/ui/src/**/*.stories.tsx` | `ds` |
| Storybook config | `packages/ui/.storybook/` | `ds` |

`vitest` của gói chạy `environment: "jsdom"` (khác `apps/admin-web/vitest.config.ts:22` đang `node` cho hàm thuần) — hai phạm vi
khác nhau **có chủ đích**: app test logic thuần, gói test tương tác DOM.

---

## §5. Quy tắc import

### 5.1 Bảng luật

| # | Nguồn → Đích | Cho phép? | Cách làm |
|---|---|---|---|
| 1 | `apps/admin-web` → `@ecommerce/ui` (entry) | ✅ | `import { Button, DataTable } from "@ecommerce/ui"` |
| 2 | `apps/admin-web` → `@ecommerce/ui/src/...` (deep) | ❌ | Chỉ entry; deep import làm exports map vô nghĩa và chặn refactor |
| 3 | `packages/ui` → `apps/admin-web` (kể cả alias `@/`) | ❌ | Gói không biết app tồn tại; cần dữ liệu ⇒ nhận qua props/`children` |
| 4 | `packages/ui` → `@ecommerce/api-client/schema` | ❌ | Giữ gói không phụ thuộc DTO; component cần kiểu nghiệp vụ ⇒ ở lại T3 |
| 5 | `packages/ui` T1 → T2/T3 | ❌ | Một chiều `T3 → T2 → T1 → T0` (§3.1) |
| 6 | hai primitive/pattern tự import nhau cùng tầng | ⚠️ chỉ qua `src/index.ts` hoặc tệp `lib/` dùng chung | Tránh vòng import |
| 7 | `apps/admin-web` định nghĩa lại primitive/pattern đã có trong gói | ❌ | `.nh-btn`/`.nh-input` là **lớp tương thích**, không phải nơi thêm biến thể mới |
| 8 | `schema.d.ts` | **chỉ đọc** | Sinh bằng `pnpm gen:api`; PR của FE **không** được đổi (`nextjs-admin-rules` F2) |
| 9 | BFF / token | ❌ trong gói | Chỉ `apps/admin-web/lib/api.ts:32-49` gọi `auth()` + Bearer; gói không đọc cookie/`localStorage` token |
| 10 | `apps/admin-web/lib/schemas/**` → `packages/ui` | ❌ | Schema Zod thuộc **app** (§14.1); gói chỉ nhận `schema`/`form` qua props, không import `@/lib/schemas` |

### 5.2 `use client` và server component

- Tệp trong `packages/ui` **dùng hook/Radix state** phải bắt đầu bằng `"use client"`. Hiện `Sidebar.tsx:1` là client, `Topbar.tsx:3` là
  server — gói phải giữ được **cả hai** kiểu người dùng.
- Component **thuần trình bày** (nhận props, không hook) **không** gắn `"use client"` ⇒ dùng được từ RSC và giảm JS client.
- **Không** đặt server action/server-only code trong gói; `Topbar` giữ form `"use server"` ở app (`Topbar.tsx:16-24`) và truyền slot.
- **State danh sách (tab/trang/sort/bộ lọc) không lọt vào gói**: URL thuộc app, pattern là controlled component — chi tiết §13.1.
- App layout hiện `force-dynamic` (`app/[business]/layout.tsx:9`) ⇒ slot shell render server-safe, không thêm JS client ngoài `Sidebar`.

### 5.3 Luật ESLint (đã dựng ở `U41-2`; chốt **mức lỗi** ở `U51-2` — chi tiết §18.2)

| Luật | Kiểm cái gì | Hiện tại (N176) | Đích `U51-2` |
|---|---|---|---|
| `no-restricted-imports` | cấm `@ecommerce/ui/src/*`; gói cấm `@/`, `@ecommerce/api-client`, `next-intl` | app `warn`; gói `error` (0 vi phạm) | app **`error`** (0 vi phạm) |
| `jsx-a11y` | nhãn form, `role`, `alt` | `warn` | giữ `warn` (nợ a11y chưa đóng — §18.2) |
| `react-hooks` | dependency array | `warn` | giữ `warn` |
| cấm `<button>/<input>/<select>` thô | JSX thô trong `apps/admin-web/app|components` | chưa có | **`error`** + miễn trừ §18.2 |
| cấm hex/rgb/hsl literal | chỉ cho trong `src/tokens/*.css`; `style` chỉ `var(--…)` | chưa có | **`error`** |
| `next/no-html-link-for-pages`… | preset Next | `warn`/`off` | theo preset |

**Hiện trạng (đo N176):** `apps/admin-web/package.json:11` = `eslint .` (không `--max-warnings`); `packages/ui/package.json:18` =
`eslint src --max-warnings=0`. `apps/admin-web/eslint.config.mjs:20-32` có `toWarn()` hạ **mọi** luật về `warn`, áp ở `:85` ⇒
admin-web **0 error / 9 460 warn** (đo N174). `packages/ui/eslint.config.mjs:41-63` đã đặt `no-restricted-imports` mức `error`.
**Không** nâng toàn bộ `toWarn` lên `error` ở `U51-2` (9 460 cảnh báo a11y/hooks sẽ thành đỏ); chỉ nâng các luật mới ở §18.2.

**Đếm vi phạm hiện tại (đo 03/12/2026 bằng `rg` — shell vai `arch` chỉ đọc, không chạy `eslint`):**
- `<button>` **10** · `<input>` **13** (7 `type="hidden"`, 2 `type="checkbox"`, 4 còn lại) · `<select>` **23** (JSX thật; thêm 1 dòng
  chú thích `.ui-input` ở `components/order/OrderFilterForm.tsx:17`). Tổng **46** JSX thô / **19** tệp.
- hex literal: **4** dòng, đều ở `components/inventory/Badges.tsx:38,40,65,66`.
- deep import `@ecommerce/ui/src`: **0** (cả `apps` và `packages`).

Lệnh đếm (dùng lại ở `U51-2` + testplan):
```
rg -o '<button|<input|<select' apps/admin-web/app apps/admin-web/components --glob '*.tsx' --glob '!**/*.test.*' | wc -l
rg -n '#[0-9a-fA-F]{3,8}' apps/admin-web/app apps/admin-web/components --glob '*.tsx' | wc -l
rg -n '@ecommerce/ui/src' apps packages --glob '!node_modules/**' | wc -l
```
Hex trên `components` ngày 28/11 ra **26** dòng, nay còn **4** — hex đã được thay dần ở `WP-42…50`. Mẫu có dấu cách
(`…#[0-9a-fA-F]{3,8} …`) vẫn là **no-op** (0 dòng), không dùng.

---

## §6. Theme / mật độ / i18n

### 6.1 Thuộc tính trên `<html>`

`app/layout.tsx:35` hiện là `<html lang="vi" data-theme={theme} data-density={density} …>`. Đích:

```tsx
<html lang={locale} data-theme={theme} data-density={density}>
```

- `ThemeProvider` là **server component** đọc `cookies()` (`nh-theme`, `nh-density`) trong root layout ⇒ thuộc tính có ngay trong HTML
  đầu tiên, **không nháy** (không cần inline script, không cần `next-themes`, không thêm gói). Locale **không** đọc ở đây — đọc riêng trong
  `i18n/request.ts` + root layout (§6.4.2–6.4.3), để `data-theme`/`data-density` không phụ thuộc ngôn ngữ.
- Đánh đổi: đọc cookie ở root layout làm **toàn app dynamic**. Hiện **cả** `/login` đã `force-dynamic` (`app/login/page.tsx:13`) ⇒ **không mất trang
  tĩnh nào**; chấp nhận (đăng nhập không cần static). Đường lùi: chỉ đọc cookie trong `app/[business]/layout.tsx:8-9` (khai báo `dynamic` của layout) ⇒
  `/login` về tĩnh — đổi 1 dòng.
- `middleware.ts:8-29` **không** được dùng cho theme/locale: nó đang lo link kiểu Nhanh (`businessId`); trộn thêm việc sẽ khó đo và
  dễ đổi 308 thành 307.

### 6.2 Theme tối

- `[data-theme="dark"]` **chỉ** ghi đè token **ngữ nghĩa**; hex gốc (`#059669`, `#0c83ff`…) khai một lần ở tầng gốc `tokens.css`.
- `.nh-*` cũ phải **không đổi một pixel** ở theme sáng (điều kiện của `U42-3`: ảnh chuẩn 0 khác), nên `.nh-*` được viết lại trên
  token chứ không đổi giá trị.
- Tương phản AA kiểm ở `WP-42` (`U42-3`) bằng script + axe; ngưỡng: chữ ≥ 4.5:1, chữ lớn/UI ≥ 3:1.

### 6.3 Mật độ

- `data-density="comfortable"` (mặc định) | `"compact"`.
- Token điều khiển: `--row-h` 52 → 40px; `--control-h` 36 → 32px; `--cell-py`, `--cell-px` giữ nguyên trừ khi `02-token.md` chốt khác.
- ⚠️ Lệch đã đo: Nhanh `--table-cell-padding-y: .75rem` = **12px** (`01` §2.1) nhưng hiện `padding: 8px 20px` (`app/globals.css:109`).
  Nếu `WP-42` đổi sang 12px thì **ảnh đổi** ⇒ phải nằm trong "danh sách ảnh dự kiến đổi" của `UI-42`, không được lén sửa (M-09).

### 6.4 i18n (`vi` gốc, `en`) — chốt cơ chế cho `WP-43` (cập nhật N129)

> Đặc tả chuỗi/thuật ngữ/ảnh: [03-i18n.md](03-i18n.md) (vai `ux`, N129). Mục này chốt **cơ chế** để `ds`/`fe` làm `U43-2`
> không phải quyết lại ranh giới. Nguồn: `D-327` ⑤ (i18n `vi` gốc + `en` làm ngay) · `D-344` · `D-346` (không có công tắc
> ngôn ngữ ở Topbar) · `D-329` (bản ghim `next-intl 4.16.2` / `dayjs 1.11.23`, §10.2).

#### 6.4.1 Mô hình: `next-intl` **không routing** — không tiền tố URL

| Thứ | Chốt | Không có (để khỏi thêm) |
|---|---|---|
| URL | giữ `/{business}/…`, `/login`, toàn bộ query hiện tại | segment `[locale]`, `localePrefix`, `routing.ts`, redirect theo locale |
| Nguồn locale | cookie **`NEXT_LOCALE`** (giá trị `vi`/`en`) | URL, subdomain, header `Accept-Language` |
| Mặc định / biên | `vi`; thiếu hoặc giá trị lạ ⇒ `vi` (không ném lỗi) | ném lỗi, render khoá thô |

Vì sao: `/{business}/…` là hợp đồng E2E/selector ([00-kiem-ke.md](00-kiem-ke.md) Phụ lục B, `e2e/support/ui.ts:11-12,20`) và
`middleware.ts:8-29` đang map link kiểu Nhanh; thêm segment locale sẽ đổi **mọi** URL + luồng 01–08 (D5 `ui-pipeline`).

#### 6.4.2 Cấu hình `getRequestConfig` — `apps/admin-web/i18n/request.ts`

Hợp đồng (U43-2 dựng; **chưa tồn tại** ở N129: `apps/admin-web/{messages,i18n,scripts}` chưa có; `next-intl` **chưa** trong
`apps/admin-web/package.json:14-22`):

```ts
// apps/admin-web/i18n/request.ts
import { cookies } from "next/headers";
import { getRequestConfig } from "next-intl/server";

const LOCALES = ["vi", "en"] as const;
const DEFAULT_LOCALE = "vi";

export default getRequestConfig(async () => {
  const raw = (await cookies()).get("NEXT_LOCALE")?.value;
  const locale = (LOCALES as readonly string[]).includes(raw ?? "")
    ? (raw as "vi" | "en")
    : DEFAULT_LOCALE;
  const vi = (await import(`../messages/vi.json`)).default;      // luôn nạp: dùng cho fallback
  const messages = locale === "vi" ? vi : (await import(`../messages/en.json`)).default;
  return {
    locale,
    messages,
    timeZone: "Asia/Ho_Chi_Minh",
    onError: (e) => { if (process.env.NODE_ENV !== "production") console.error(e); },
    getMessageFallback: ({ namespace, key }) => traKhoa(vi, namespace, key), // không render key thô
  };
});
```

- Đường dẫn import là `../messages/…` tính từ `i18n/` ⇒ `apps/admin-web/messages/…`. `../../messages` sẽ trỏ `apps/messages` (sai —
  đã báo `ux`, xem báo cáo "Lệch với 03-i18n.md").
- `apps/admin-web/next.config.ts:3-20` bọc `createNextIntlPlugin()` (next-intl v4 nạp `i18n/request.ts` qua plugin, đường mặc định
  `./i18n/request.ts`; nếu bản ghim 4.16.2 tự nạp không cần plugin ⇒ bỏ đúng 1 dòng). Đường lùi: gỡ wrapper, giữ `i18n/request.ts`.
- `traKhoa` là hàm 5 dòng đọc `vi` theo `namespace`+`key`; vì BR-03 bắt parity tuyệt đối nên nhánh fallback chỉ là lưới an toàn.

#### 6.4.3 Provider + `<html lang>` — root layout (`apps/admin-web/app/layout.tsx:29-39`)

Root layout **đã** dynamic vì `getThemeState()` đọc cookie (`app/layout.tsx:32`; `lib/theme.ts:14-19`), nên đọc thêm
`NEXT_LOCALE` **không** đổi chế độ render — **0 trang tĩnh bị mất** (§6.1; `app/[business]/layout.tsx:9` và
`app/login/page.tsx:13` đã `force-dynamic`).

```tsx
const locale = await getLocale();      // next-intl/server — locale từ request config
const messages = await getMessages();  // truyền ĐỦ cho client: Sidebar là "use client" (Sidebar.tsx:1)
return (
  <html lang={locale} dir="ltr" data-theme={theme} data-density={density} className={inter.variable}>
    <body>
      <NextIntlClientProvider locale={locale} messages={messages}>{children}</NextIntlClientProvider>
    </body>
  </html>
);
```

- `lang` theo locale (`en` ⇒ `lang="en"`), `dir="ltr"` cố định (không RTL).
- **Metadata dịch ngay ở WP-43**: đổi `export const metadata` (`app/layout.tsx:24-27`) → `generateMetadata()` dùng
  `getTranslations("common.meta")`; `vi` giữ **nguyên văn**: title `{appName} Admin`, description
  `Quản trị bán hàng đa kênh — UI theo Nhanh.vn`. Khoá đặt **trong `common`** (`common.meta.title` / `common.meta.description`)
  để **không** thêm namespace thứ 7 so với `03-i18n.md` §3.2 — khoá **đã có** trong §3.3 (`common.meta`, UI-43-AQ2; `D-347` AQ2=(a)).
- **Không** nhét locale vào `getThemeState`/`ThemeProvider`: `nh-theme`/`nh-density` (giao diện) và `NEXT_LOCALE` (ngôn ngữ) là hai việc.

#### 6.4.4 `middleware.ts` — **không** đụng

`middleware.ts:8-29` đang map `?businessId=` → `/{business}/…` và trả **308** (`:28`). Locale **không** đi qua middleware:
(1) chế độ không routing không cần rewrite; (2) trộn việc dễ đổi 308 → 307 và làm link Nhanh cũ hỏng. Kiểm:
`git diff --exit-code apps/admin-web/middleware.ts` = rỗng (BR-12 `03-i18n.md`).

#### 6.4.5 Ranh giới gói: `packages/ui` **0** chuỗi hiển thị, **0** `next-intl`

- Gói **không** giữ chuỗi hiển thị/nghiệp vụ và **không** import `next-intl`; nhận `labels`/`messages` qua props
  (`03-i18n.md` §6.1). Chỉ `apps/admin-web` gọi `next-intl` (T3 domain ở app — §7.1).
- Trạng thái N129 (đo): `packages/ui/src/lib/` chỉ có `cn.ts` + `theme.ts` (+ `cn.test.ts`/`theme.test.ts`); **chưa có** `format.ts`. Chuỗi tiếng Việt trong
  `packages/ui/src/**` chỉ nằm ở **comment** và `*.stories.tsx`/`*.test.*` — **0** chuỗi hiển thị sản phẩm.
- Cổng tạm (chạy ở `U43-3`, ghi testplan) — 3 lệnh:
  1. `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src -g '*.ts' -g '*.tsx' -g '!*.stories.tsx' -g '!*.test.ts' -g '!*.test.tsx'`
     rồi **lọc dòng comment** (`*`, `/**`, `//`) ⇒ còn lại **0** dòng.
  2. `rg -n 'next-intl|useTranslations|useLocale' packages/ui/src` ⇒ **0**.
  3. ESLint: thêm `next-intl` vào `no-restricted-imports.patterns` của `packages/ui/eslint.config.mjs:41-59` (`U43-2`, 1 mục) ⇒
     `pnpm --filter @ecommerce/ui lint` chặn bằng máy.
  - ⚠️ `grep -P '[\x{00C0}-\x{1EF9}]'` **không chạy** trên GNU grep của máy dev (đo N129: `character value in \x{} is too large`) —
    dùng `rg -nP` như trên.

#### 6.4.6 `format` theo locale — **một** cơ chế chính + đường lùi

**Ràng buộc đo được (N129):** **23** tệp import `@/lib/format`; trong đó **client component** dùng trực tiếp
(`components/inventory/BillTable.tsx:1,7`; `components/pos/PosTerminal.tsx:1,6`; `components/inventory/BillForm.tsx`; …) ⇒ module
format phải **thuần**, **không** được gọi `cookies()`/`getLocale()` trong thân hàm. `test/format.test.ts:11-62` gọi **1 tham số** ⇒
không sửa.

**(a) Chính — tham số `locale` có mặc định `"vi"` (`D-347` AQ1=(a)):**

- `packages/ui/src/lib/format.ts` (mới ở `U43-2`; thuần, không React/Next): export `TIME_ZONE` + `qty/amount/int/money/dateTime/dateOnly`
  với chữ ký `(value, locale: string = "vi")`.
- Ánh xạ hiển thị **một chỗ** (đổi 1 dòng nếu `decider` chốt khác — UI-43-AQ4):
  số `vi → vi-VN`, `en → en-US`; ngày `vi → vi-VN`, `en → en-GB` (giữ `dd/MM` + 24h, UI-43-Q3); thiếu/giá trị lạ ⇒ `vi-VN`.
- Cache formatter theo `IntlLocale` (giữ hiệu năng của hằng module hiện tại ở `apps/admin-web/lib/format.ts:16-34`).
- `apps/admin-web/lib/format.ts` thành **re-export** `TIME_ZONE` + 6 hàm hiển thị từ `@ecommerce/ui`; **giữ tại app**
  `vnDateToUtcIso`/`todayVn` (`:77-97` — nghiệp vụ biên ngày `+07:00`, không thuộc gói trình bày) và re-export `TIME_ZONE` cho chúng.
- `vi` **y hệt hiện tại** (`money(1470000) === "1.470.000"`, `dateOnly("2026-11-04…") === "04/11/2026"`) vì cùng `vi-VN` + cùng
  options ⇒ `test/format.test.ts` xanh không sửa, ảnh `vi` **0 pixel**.
- `en`: chỉ nơi cần truyền tham số. Trong phạm vi `WP-43`, màn **dashboard** (`app/[business]/page.tsx:3` import `int/money/qty`) lấy
  `const locale = await getLocale()` (server) rồi `money(v, locale)`; **22** tệp còn lại **không sửa**.
- **Không chọn** đọc locale trong module (bằng `cookies()`/`getLocale()`): module bị import từ client component (`BillTable.tsx:7`).

**(b) Đường lùi:** trả `apps/admin-web/lib/format.ts` về bản local cũ (giữ `LOCALE = "vi-VN"`, `:13`), để `packages/ui/src/lib/format.ts`
thành dead code — **1 tệp**, 0 đổi điểm gọi, 0 đổi test. Nếu sau này cần locale không-qua-tham-số ⇒ chuyển factory `formattersFor(locale)`
+ hook (đổi 23 tệp, chỉ làm khi có bên gọi thật).

#### 6.4.7 Storybook — giữ công tắc, **không** thêm provider ở WP-43

- `.storybook/preview.tsx:11-22` đã có decorator đặt `lang` + `data-density` theo toolbar; toolbar `locale` đã khai (`:42-53`, `vi`/`en`).
  `.storybook/main.ts:7-14` dùng `@storybook/nextjs-vite` + `addon-a11y` + `addon-themes` (`D-329`).
- WP-43 **không** thêm `NextIntlClientProvider` vào Storybook: gói không có `messages` (6.4.5); story hiện có là `Tokens/Catalog`
  (`Tokens.stories.tsx`) với chữ mẫu minh hoạ, **không** phải chuỗi nghiệp vụ.
- Story **cần** `en` ở WP-43: **không có**. Khi `WP-44` có primitive nhận `labels`, story đổi `labels` qua **controls** (props), không qua
  locale ⇒ **không đổi ảnh story hiện có**.

#### 6.4.8 Luồng chuỗi shell/menu (T3 ở app, **không** vào gói)

`lib/menu.ts:1-13` hiện mang `label`/`note` là **chuỗi tiếng Việt** (`MENU` ở `:19-116`). Để dịch mà không nhét i18n vào dữ liệu:

- `lib/menu.ts` đổi sang **mang khoá**: `MenuGroupDef.groupKey: string` + `MenuItemDef.labelKey: string` (+ `noteKey?: "comingSoon" | "notBuilt"`);
  giữ `MENU_PERMISSIONS` (`:118-127`) và cách lọc quyền (`app/[business]/layout.tsx:29-32`) **nguyên**.
- `Sidebar` (client, `Sidebar.tsx:1`) gọi `useTranslations()` và dùng khoá **đầy đủ** `menu.group.*` / `menu.item.*` / `menu.note.*` /
  `shell.*` (`:33` aria-label, `:44` nhóm, `:60,82` nhãn + dạng thu gọn `slice(0, 2)`, `:94` footer). Provider ở 6.4.3 bảo đảm client có messages.
- `Topbar` (server, `Topbar.tsx:10,23`) dùng `getTranslations("shell")`. Login/home (server) dùng `getTranslations("auth"|"dashboard")`.
- Đường lùi: giữ `label`/`note` chuỗi `vi` trong `menu.ts` và **không** truyền `t` ⇒ về đúng hiện trạng, 0 pixel.

Nguồn: `app/layout.tsx:24-39` · `lib/theme.ts:14-19` · `middleware.ts:8-32` · `components/shell/Sidebar.tsx:1,10,33,44,60,62,82,94` ·
`components/shell/Topbar.tsx:10,23` · `lib/menu.ts:1-127` · `lib/format.ts:13-97` · `test/format.test.ts:11-62` ·
`packages/ui/src/index.ts:1-9` · `packages/ui/src/lib/{cn,theme}.ts` ·
`packages/ui/.storybook/{preview.tsx:11-53,main.ts:7-14}` · `packages/ui/eslint.config.mjs:41-59` · `apps/admin-web/package.json:14-22`
(đo N129).

---

## §7. Storybook + so ảnh

### 7.1 Storybook chạy ở đâu

| Việc | Lệnh | Ở đâu |
|---|---|---|
| Local (người xem `U44-n`, `U47-n`) | `pnpm --filter @ecommerce/ui storybook` → cổng **6006** | `packages/ui/.storybook` |
| CI (cổng) | `pnpm --filter @ecommerce/ui build-storybook` → `storybook-static/` | job `storybook` (thêm ở `U42-4` — `ops`, F6 OPS WP-42) |
| Deploy xem trước | tĩnh, upload artifact — **không** deploy production | `ops` |

- Framework: `@storybook/nextjs-vite` **nếu** gói cần `next/link`/`next/image` (khuyến nghị, đỡ phải cấm import); phương án nhẹ hơn là
  `@storybook/react-vite` nếu §5 chốt "gói không import `next/*`". Bản ghim do `decider` chốt (§10).
- Addon tối thiểu: **a11y** (axe trong story), **themes/globals** (công tắc theme + density + locale), `essentials` (docs/controls).
- Tổ chức story **theo tầng**: `Tokens/*` · `Primitives/*` · `Patterns/*`. **Không** story cho T3 domain (domain ở app, E2E phủ).

### 7.2 Harness so ảnh

- **Dùng lại phần khởi động của `apps/admin-web/e2e`, không dùng lại bộ test**: `playwright.config.ts:62-89` đã có `webServer`
  (Host + `next start`) và `globalSetup` đăng nhập; route `force-dynamic` (`app/[business]/layout.tsx:9`) **bắt buộc** Host + DB sống ⇒
  harness riêng không có server sẽ không chụp được.
- **Hiện thực (đo N180):** config riêng `apps/admin-web/e2e/visual/playwright.visual.config.ts:3,26-31` **kế thừa** root config
  (`...cauHinhGoc`) và chỉ override phần so ảnh — root `playwright.config.ts` **không bị sửa**; `testDir: "./specs"`; 8 luồng
  `e2e/tests/**` **không đổi**; `apps/admin-web/e2e/support/**` dùng chung (`dangNhap`, `duong`).
- Ảnh chuẩn commit tại `apps/admin-web/e2e/visual/__screenshots__/` (`snapshotPathTemplate` ở
  `playwright.visual.config.ts:42`); **bộ ảnh hiện có sinh trên Windows** (`D-331`, `U41-3`) và **WP-52/U52-2 tái sinh toàn bộ
  236 PNG trên Linux** theo [11-ci-linux.md](11-ci-linux.md) §3.1/§7 — font render khác giữa Windows/Linux là nguồn "flaky ảnh"
  kinh điển; tên tệp **không** hậu tố nền tảng (một bộ dùng chung, nền tảng ghi ở manifest bằng chứng); chạy local chỉ để xem,
  không cập nhật ảnh.

### 7.3 Ảnh chuẩn: 27 hay 37

- Bảng phiên ghi **37 route** (`docs/agents/bang-phien-ui-1.md` §4); đếm thật là **28 `page.tsx`**, trong đó `app/page.tsx:4` chỉ
  `redirect` ⇒ **27 route chụp được** ([00-kiem-ke.md](00-kiem-ke.md) §2.1, §2.4).
- **Đề xuất:** ảnh chuẩn = **27** (chụp được), ghi chú chênh 37 là số **kế hoạch** (gồm route chưa dựng). Đây chính là `UI-41-Q1`
  của `ux`; `decider` xác nhận ở AQ1 §12. Không sửa số trong bảng phiên.
- **Xác nhận N176 (03/12/2026):** `find apps/admin-web/app -name page.tsx | wc -l` = **28**; bộ
  `apps/admin-web/e2e/visual/__screenshots__/` có **27** ảnh route đánh số `02`–`28`, thêm `en-02`/`en-03` và các ảnh story
  (tổng 236 PNG — không phải 236 route). Chênh 37 là số **kế hoạch** ([00-kiem-ke.md](00-kiem-ke.md) §2.4 dòng "Route | 37 | **28**").
- **Xác nhận N180 (03/12/2026):** bộ ảnh chuẩn = **236 PNG** = **27** route (`02`–`28`) + **2** `en-02`/`en-03` + **207**
  `story-*.png`. Danh sách ảnh dự kiến đổi của `WP-52` (toàn bộ 236, tái sinh Linux) ở
  [11-ci-linux.md](11-ci-linux.md) §7; ảnh ngoài danh sách ⇒ **đỏ**.
- **Ai được cập nhật ảnh:** chỉ ảnh nằm trong mục "Danh sách ảnh dự kiến đổi" của đặc tả WP đang chạy (`ui-pipeline` §3.1). Ngoài danh
  sách ⇒ **đỏ**, dừng, báo ORCH. `ds`/`fe` **không** bao giờ commit ảnh chuẩn.
- WP-41: `expectedSnapshotChanges` = **[]** (`00-kiem-ke.md` §7) — `U41-3` chỉ **tạo** bộ ảnh nền từ giao diện hiện tại.

---

## §8. Ngân sách bundle

| Hạng mục | Ngưỡng | Nguồn |
|---|---|---|
| JS trang danh sách (gzip) | **< 200 KB** | [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §10 · `nextjs-admin-rules` §5 |
| T0 token | **0 KB JS** (CSS) | thiết kế tầng |
| Tên gói dùng ở màn danh sách | chỉ T1/T2 đã cần; **không** kéo T3 | §3 |

**Cách đo (2 mức, đều phải ghi rõ nguồn số):**

1. **Mức cổng (rẻ):** `pnpm --filter @ecommerce/admin-web build` (CI đã chạy ở `.github/workflows/ci.yml:126-135`) in bảng route
   kèm `Size`/`First Load JS`. Script `tools/kiem-ngan-sach-bundle.ps1` **do `ops` tạo ở `U45-4`** (vùng ghi `ops`; **đã có**,
   `D-361`, đo N176 = 21 981 B) đọc output đã lưu,
   đối chiếu danh sách route trang danh sách (product/item, inventory/bill, order/manage, order/returns (thêm ở `N310` cho `SAL-006`), customer/list, pos/bill/list, promotion, notifications/*) với ngưỡng.
   ⚠️ Cổng link `tools/kiem-link-tai-lieu.ps1:142` **chỉ đối chiếu đường dẫn `.md`** ⇒ tệp `.ps1` **không** được cổng tài liệu bảo vệ; tên tệp phải khớp hàng `U45-4`.
   ⚠️ Phải xác nhận **một lần** đơn vị Next in ra là KB đã gzip và ghi vào testplan — nếu không, ngưỡng 200 KB vô nghĩa.
2. **Mức điều tra (khi vượt):** `@next/bundle-analyzer` (**devDependency**, trong `next.config.ts` có điều kiện env) để tìm gói nào phình;
   **không** đưa analyzer vào cổng CI (chậm, sinh HTML lớn).

**Cách chặn:** `U45-4` (`ops`) thêm bước vào `tools/kiem-tat-ca.ps1` + CI; trước đó `U41-2` chỉ cần cổng build xanh. Vượt ngưỡng mà không
có `D-xx` cho phép ⇒ **đỏ** (`ui-pipeline` D8).

**Rủi ro cụ thể:** barrel `@ecommerce/ui` kéo cả Radix nếu bundler không tree-shake ⇒ bắt buộc `"sideEffects": ["**/*.css"]` (§4.3) và
kiểm `First Load JS` sau mỗi WP chuyển màn (`WP-47` trở đi) — đây là lúc ngân sách thật sự bị thử.

### 8.1 Luật ranh giới gói sau `WP-52` — cấm import barrel trong app

> Hiệu lực từ `U52-b2` (`D-411`, `D-361`). Mục này **thay** bullet "Cấm deep import … mọi thứ đi qua `src/index.ts`"
> của §4.3 và **thay** hàng 1–2 bảng §5.1 đối với `apps/admin-web`; phần còn lại của §4.3/§5.1 giữ nguyên.

| # | Luật | Dấu hiệu vi phạm |
|---|---|---|
| B1 | `apps/admin-web/**` **CẤM** `import … from "@ecommerce/ui"` (entry gốc). Chỉ dùng **entry con** đã khai trong `exports` của `packages/ui/package.json`. | `grep -rn 'from "@ecommerce/ui"' apps/admin-web/app apps/admin-web/components` còn kết quả |
| B2 | Entry con đặt theo tầng: `@ecommerce/ui/primitives/<ten>`, `@ecommerce/ui/patterns/<ten>`, `@ecommerce/ui/lib/<ten>`. Không deep-import đường dẫn nội bộ kiểu `@ecommerce/ui/src/...`. | import trỏ `src/` hoặc `primitives/Button/Button` |
| B3 | Trong `packages/ui/src`, primitive Radix **CẤM** import từ index meta `radix-ui`; dùng `radix-ui/<primitive>` (subpath có sẵn). Index meta dùng `import * as` ⇒ kéo toàn bộ Radix. | `grep -rn 'from "radix-ui"' packages/ui/src` còn kết quả |
| B4 | `sideEffects: ["**/*.css"]` **giữ nguyên** — CSS là side effect thật. Không đổi `false`; không coi nó là cơ chế tree-shake. | diff `packages/ui/package.json` đổi `sideEffects` |
| B5 | Vi phạm B1–B3 là **đỏ** khi review; ESLint `no-restricted-imports` (pattern khớp **chính xác** `@ecommerce/ui` và `radix-ui`, không khớp entry con) bật ở `U52-b2`. | lint xanh nhưng grep còn vi phạm |

**Vì sao:** barrel re-export 582 dòng (`packages/ui/src/index.ts`) + mỗi component `import "./X.css"` khiến webpack
coi module là có side effect ⇒ re-export không dùng vẫn nằm trong First Load; cộng với index `radix-ui` (`import * as`)
làm toàn bộ Radix vào mọi route. Đo N187: hai barrel chiếm **186,5 KB / 58,8%** First Load của 9 route danh sách
(317–322 KB > 200 KB). Luật B1–B3 buộc module không dùng **không vào graph**, thay vì trông chờ tree-shake.
Chi tiết phương án, ước lượng KB từng route, rủi ro và cách đo lại: bản phân tích `docs/inbox/UI-52-bundle-analysis.md`
và đặc tả đích `12-bundle` trong thư mục docs/ui (do `ux` viết). Ngưỡng 200 KB và cơ chế cổng giữ nguyên theo `D-361`/`D-411`;
không nâng ngưỡng, không re-baseline.

---

## §9. Chuyển dần, giữ selector / URL / tham số

### 9.1 Hiện trạng ràng buộc

- **0 `data-testid`** trong `apps/admin-web` (đo 28/11/2026). Vì vậy "giữ `data-testid`" = **giữ các selector đang có**
  ([00-kiem-ke.md](00-kiem-ke.md) Phụ lục B) **và** thêm `data-testid` mới **không phá** chúng.
- Selector không được bỏ: `input[name="username"|"password"]`, `role=button "Đăng nhập"`, `heading "Tổng quan"|"Tạo phiếu kho"|"Bán lẻ tại quầy"`,
  `tr[data-pos-dong]`, `[data-pos-tab]`, `[data-pos-tab-active]`, `[data-pos-tab-moi]`, `[data-pos-dong-bo]`, `div.nh-card`, `div.p-4`,
  `tbody tr` lọc theo text, nhãn nút `Lưu phiếu (Nháp)`/`Ghi sổ phiếu`/`Lưu (F9)`/`In` (`e2e/support/ui.ts:16-18`, `e2e/tests/*.spec.ts`).
- **Buộc phải đổi** một trong các selector trên ⇒ **dừng, báo ORCH** (D5, QA quyết). Không tự sửa `e2e/**` (vùng ghi của `qa`).

### 9.2 Ánh xạ lớp `.nh-*` → token

| Lớp cũ | Hiện tại | Token đích | Thay bằng | WP xoá lớp cũ |
|---|---|---|---|---|
| `.nh-btn` | `height:36px`, `padding:0 14px`, `radius 8px`, viền `--border`, nền `--surface` (`app/globals.css:25-51`) | `--control-h`, `--radius`, `--border`, `--surface`, `--text` | `Button variant="secondary"` (padding 12px — §18.3) | WP-51 |
| `.nh-btn-primary` | nền `--action-primary` **#047857** (`app/globals.css:43-51`; `packages/ui/src/tokens/tokens.css:44`, `D-356`) | `--action-primary`/`--action-primary-hover` | `Button variant="primary"` — xanh lá **đậm** theo `D-356` | WP-51 |
| `.nh-input` | `height:36px`, padding `0 10px`, viền `--border`, focus `0 0 0 3px rgb(12 131 255/.12)` (`app/globals.css:54-69`) | `--control-h`, `--focus-ring`, `--border` | `Input` (padding 12px, viền `--border-strong` — §18.3) | WP-51 |
| `.nh-table` | header 36px/600, ô 14px, `padding:8px 20px`, `height:52px` (`app/globals.css:71-95`) | `--table-header-h`, `--cell-py`, `--cell-px`, `--row-h` | `Table` (T1) + `DataTable` (T2) | WP-51 |
| `.nh-card` | nền `--bg-surface`, viền 1px, radius 8, **không padding/bóng** (`app/globals.css:98-102`) | `--bg-surface`, `--border`, `--radius` | `Card` (padding 16px + `--shadow-sm` — §18.3) | WP-51 |
| `.tabular` | `font-variant-numeric: tabular-nums` (`app/globals.css:104-106`) | utility Tailwind `tabular-nums` | giữ nguyên (không phải design token) | — |

**Kiểm kê N176 (đo 03/12/2026) — còn bao nhiêu `.nh-*`:** **39** tham chiếu lớp trong **19** tệp `app|components`
(ngoài `globals.css`; không tính test/e2e):

| Lớp | Tham chiếu (app) | Tệp | Ghi chú |
|---|---|---|---|
| `.nh-btn` / `.nh-btn-primary` | **18** (5 primary) | 12 | nhiều chỗ là `<Link className="nh-btn">` ⇒ `Button asChild` hoặc `buttonVariants` |
| `.nh-input` | **13** | 6 | cả `<input>` lẫn `<select>` native (dùng `className`) |
| `.nh-card` | **8** | 6 | **bị giữ bởi selector**: `e2e/tests/04-ban-le.spec.ts:41` dùng `div.nh-card`; `test/ui50-pos.test.ts:238` assert còn `nh-card` |
| `.nh-table` | **0** | 0 | CSS còn (`globals.css:71-95`) nhưng **không** còn chỗ dùng ⇒ xoá an toàn (ngoài 2 comment ở `e2e/visual/specs/01-tinh.spec.ts:71,215`) |

Định nghĩa CSS (đo N176): `app/globals.css:25-51` (btn) · `:54-69` (input) · `:71-95` (table) · `:98-102` (card) ·
`:104-106` (tabular). Lưu ý `:118-122` là rule trong `@media print` (**không** phải `.nh-card`). Hướng xoá + miễn trừ:
§18.3. **`.nh-card` không thể xoá ở `U51-2`** khi chưa xử lý selector — xem `UI-51-AQ1` (§18.8).

### 9.3 Bảng giai đoạn

| WP | Cái gì chuyển | Không đổi |
|---|---|---|
| **41** | Nền: gói + ESLint + Vitest/axe + `next/font` + ảnh chuẩn | **0 pixel** giao diện |
| **42** | Token v2 + theme tối + density + Storybook (catalog); `.nh-*` viết lại **trên token**, sáng không đổi | Số đo sáng giữ nguyên (ảnh 0 khác); vá `--brand`/`--surface` (AQ3) |
| **43** | Chuỗi shell/menu/login/home + metadata → `messages/{vi,en}.json` (menu mang **khoá**, `Sidebar` dịch — §6.4.8); `NextIntlClientProvider` + `<html lang>` theo locale (§6.4.3); `format` theo locale: hàm hiển thị lên `packages/ui`, `vnDateToUtcIso`/`todayVn` ở lại app (§6.4.6) | Route/URL/query/selector E2E; tiền **VND**; dấu chấm nghìn `vi`; `vi` **0 pixel**; `middleware.ts`; **không** công tắc ngôn ngữ (`D-346`); màn ngoài phạm vi vẫn `vi` |
| **44** | ~24 primitive; badge/`.nh-btn`/`.nh-input` thay bằng primitive | Kích thước/cỡ chữ hiện có |
| **45** | DataTable/FilterBar/PageTabs/Pagination/BulkActionBar/ColumnChooser; thay 15 pattern | URL state, tham số lọc, `tbody tr` |
| **46** | Form kit (RHF+Zod), MoneyInput/QuantityInput, Empty/Error/Loading, ConfirmDialog | Hành vi submit, mã lỗi hiển thị |
| **47** | AppShell (slot) + CommandPalette; **thí điểm màn kho** (`inventory/bill*`, `product/inventory`, `report/inventory`) | Luồng nghiệp vụ; selector kho |
| **48** | Thông báo (5 màn) + Khuyến mại (3) + Khách hàng (2) + Nhân viên | API, URL `?tab=` |
| **49** | Đơn hàng, Sản phẩm, Báo cáo, In, Đăng nhập, Trang chủ; Chart primitive | CSS in không phụ thuộc JS |
| **50** | POS: tách `PosTerminal` (1134 dòng) thành giỏ/tìm SP/khách/thanh toán/phím tắt | `data-pos-*`, F1–F10, IndexedDB |
| **51** | ESLint mức **lỗi** (cấm deep import, cấm hex), xoá `.nh-*`, đóng chuỗi | — |

Nguyên tắc: mỗi WP chỉ đổi **lớp trình bày**; màn chưa tới lượt vẫn chạy `.nh-*` tới `WP-51`.

---

## §10. Danh sách gói + bản ghim — **ĐỀ XUẤT cho `decider` TẠM CHỐT**

> ⚠️ **Không phải quyết định.** `decider` chốt thành `D-xx` (≥ 1 dòng) theo `ui-pipeline` §1.4: mỗi gói cần **tên + bản ghim chính xác +
> lý do + gzip ước lượng + đường lùi**. Bản ghi "**có (cài đặt)**" là số **đo được** trên cây làm việc 28/11/2026; bản ghi
> "**cần xác minh (npm view)**" là **chưa** xác minh được trong phiên này (shell của vai `arch` chỉ đọc, không chạy `npm view`) —
> **không** được coi là bản tồn tại.
>
> **Cập nhật N129 (WP-43):** `next-intl`/`dayjs` **đã có số đo + bản ghim ở `D-329`** (đo 28/11/2026); N129 đo lại khớp
> (`next-intl 4.16.2` · `dayjs 1.11.23`). Bản ghim **đã có ở `D-329`** — `decider` ở `U43-1` chỉ **xác nhận/thu hẹp** (vd hoãn `dayjs`
> — AQ3) và ghi `D-xx` cho các câu **khác** (Q1 dấu tiền, Q3/AQ4 ngày `en`, AQ1 format, AQ2 metadata), **không** ghim lại 2 gói.
> Số đo `npm view` N129 do ORCH cung cấp; shell vai `arch` bị hook chặn `npm view`.
>
> **Cập nhật N176 (WP-51, đo 03/12/2026):** §10.1 sửa `file:dòng` theo `apps/admin-web/package.json` hiện tại (tệp dài thêm):
> `@phosphor-icons` `:18`, `next` `:19`, `next-auth` `:20`, `next-intl` `:21`, `react` `:22`, `react-dom` `:23`. Sửa câu
> "`next-auth` beta **trôi**" — thực tế đã **ghim chính xác** `5.0.0-beta.32` (không dấu `^`). §10.2 là **số đo 28/11/2026**:
> nhiều gói "chưa cài" nay **đã cài** (`packages/ui/package.json`: `radix-ui 1.8.1`, `class-variance-authority`, `clsx`,
> `tailwind-merge`, `@tanstack/react-table 9.3.1`, `@tanstack/react-virtual`, `react-hook-form`, `zod`, `@hookform/resolvers`,
> `cmdk`, `sonner`, `react-day-picker`, Storybook, Testing Library, `jsdom`, `jest-axe`; `apps/admin-web`: `next-intl 4.16.2`) —
> đọc cột "Đã có?" là **lịch sử**. Vẫn **chưa cài**: `@tanstack/react-query`, `nuqs`, `dayjs`. Bảng gói + chênh lệch `04` §1:
> `docs/inbox/UI-51-de-xuat-04` (N176).

### 10.1 Gói đang cài (đo được) — đo N176: `apps/admin-web` còn dải `^`, `packages/ui` peer ghim chính xác

| Gói | Bản ghim đề xuất | Đang khai trong `package.json` | Dùng cho | Tầng | Đã có? | Gzip ước tính | Đường lùi |
|---|---|---|---|---|---|---|---|
| `next` | `15.5.28` | `^15.5.0` (`apps/admin-web/package.json:19`); peer gói `15.5.28` (`packages/ui/package.json:63`) | framework, App Router, RSC | nền | có | không tính (server) | revert `next.config.ts` + lockfile |
| `react` | `19.3.1` | `^19.0.0` (`:22`); peer gói `19.3.1` (`packages/ui/package.json:64`) | runtime UI | nền | có | ~2–3 KB | cùng lockfile |
| `react-dom` | `19.3.1` | `^19.0.0` (`:23`); peer gói `19.3.1` (`packages/ui/package.json:65`) | render client | nền | có | ~45 KB (client, ước lượng thô) | cùng lockfile |
| `next-auth` | **`5.0.0-beta.32`** | `5.0.0-beta.32` (`:20`) — **ghim chính xác** (không dấu `^`); vẫn là **beta** | OIDC/OpenIddict, BFF token | nền | có | 0 (chỉ server) | hạ về bản cũ hơn 1 minor; **ngoại lệ beta có `D-xx`** |
| `@phosphor-icons/react` | `2.1.10` | `^2.1.7` (`:18`) | icon (giống Nhanh) | T1 | có | ~1–3 KB mỗi icon dùng (tree-shake) | bỏ icon ⇒ chữ; không thêm `lucide` |
| `tailwindcss` / `@tailwindcss/postcss` | `4.3.3` | `^4.1.0` (`:36` / `:29`) | utility + `@source` | T0/build | có | 0 JS; CSS đầu ra ước lượng 20–35 KB | giữ v4; không về v3 (v4 đã dùng) |
| `typescript` | `5.9.3` | `^5.7.3` (`:37`) | type | dev | có | 0 | — |
| `vitest` | `3.2.7` | `^3.2.7` (`:39`) | test đơn vị | dev | có | 0 | — |
| `@playwright/test` | `1.64.1` | `^1.64.1` (`:28`) | E2E + so ảnh | dev | có | 0 | — |

### 10.2 Gói mới đề xuất (chưa cài) — `decider` chốt

| Gói | Bản ghim đề xuất | Dùng cho | Tầng | Đã có? | Gzip ước tính | Đường lùi |
|---|---|---|---|---|---|---|
| `radix-ui` (gói hợp nhất) **hoặc** từng `@radix-ui/react-{dialog,dropdown-menu,popover,tabs,tooltip,checkbox,switch,select,radio-group,separator,avatar}` | cần xác minh (npm view) — `decider` chốt | nền a11y cho T1 (focus trap, Esc, trả focus) | T1 | chưa | ~3–10 KB mỗi primitive | gói hợp nhất ⇄ tách lẻ không đổi API dùng |
| `shadcn` (CLI `shadcn`) | cần xác minh (npm view) — `decider` chốt | **sinh mã** primitive vào repo | T1 (dev) | chưa | **0 runtime** (devDependency) | bỏ CLI, giữ mã đã sinh |
| `class-variance-authority` | cần xác minh (npm view) | biến thể primitive (variant/size) | T1 | chưa | ~2 KB | thay bằng hàm `cn` + nhánh thường |
| `clsx` | cần xác minh (npm view) | ghép class có điều kiện | lib | chưa | < 1 KB | tự viết 5 dòng |
| `tailwind-merge` | cần xác minh (npm view) | gộp class xung đột (`p-2` vs `p-4`) | lib | chưa | ~7 KB (ước lượng) | bỏ ⇒ phải cẩn thận thứ tự class |
| `@tanstack/react-table` | **`9.3.1`** — đã ghi ở `D-329` (npm 28/11/2026); xác nhận lại `npm view` trước `pnpm add` (§13.7) | DataTable headless (sort, chọn dòng, cột) | T2 | chưa | ~12–18 KB (ước lượng `D-329`) | quay lại bảng tự viết như `BillTable` |
| `@tanstack/react-virtual` | **`3.14.28`** — đã ghi ở `D-329`; cài ở `U45-2`; **nạp động** (§13.5) | ảo hoá ≥ 200 dòng (60 fps) | T2 | chưa | ~4–6 KB (ước lượng `D-329`) | import tĩnh / ngưỡng trang 50 dòng như hiện tại |
| `@tanstack/react-query` | **đề xuất HOÃN** (xem AQ6) | cache phía client, invalidate | T2/domain | chưa | ~13 KB (ước lượng) | không thêm = 0 KB |
| `nuqs` | **`2.10.3`** (đề xuất) — `D-329` ghi "**chờ `U45-1`**"; `decider` chốt bằng `D-xx` của `U45-1`; nếu chốt, **cài ở `WP-47`** (§13.7) | state lọc/tab/page trên URL | T2 (app dùng) | chưa | ~6 KB (ước lượng) | `searchParams` + `<form method=get>` như hiện tại |
| `next-intl` | **`4.16.2`** — đã ghi ở `D-329` (đo 28/11/2026); N129 đo lại khớp; peer `next ^12–^16` + `react ^19` khớp `next 15.5.28` / `react 19.3.1` (§10.1) | i18n `vi`/`en`, **không** tiền tố URL (cookie `NEXT_LOCALE`, §6.4) | nền | **đã cài** `4.16.2` (`apps/admin-web/package.json:21`; đo N176) | ~12 KB (client ~4 KB, `D-329`) | gỡ provider + `i18n/request.ts` + wrapper `next.config.ts`, quay lại chuỗi hằng (như hiện tại) |
| `dayjs` | **`1.11.23`** — đã ghi ở `D-329`; N129 đo lại: unpacked **~666 KB** | tính khoảng ngày/giờ phía client | lib | chưa cài | gzip runtime ~3 KB + locale ~1 KB | `Intl`/`Date` như hiện tại; **chưa cần ở WP-43** (0 bên dùng — mọi hiển thị qua `Intl`) ⇒ `decider` quyết hoãn (UI-43-AQ3; `D-347` AQ3=(a): hoãn ở WP-43) |
| `react-hook-form` | **`7.92.0`** — đã ghi ở `D-329`; cài ở `U46-2` (`packages/ui/package.json`) | form headless (`Form`/`FormItem`), `useController` gắn lỗi field | T2 | chưa | ~9–12 KB (`D-329`, ước lượng) | `useState` + controlled như hiện trạng (§14.2) |
| `zod` | **`4.6.7`** — đã ghi ở `D-329`; khai ở `packages/ui/package.json` (`U46-2`); **schema nghiệp vụ ở app** `lib/schemas/**` (§14.1) | schema dùng chung client + server action (validate hai lần, cùng **một** tệp) | lib | chưa | ~13–15 KB (`D-329`, ước lượng) | validate tay từng form |
| `@hookform/resolvers` | **`7.0.9`** — đã ghi ở `D-329`; cài ở `U46-2` | cầu nối Zod ↔ RHF (`zodResolver`) | T2 | chưa | ~1–2 KB (`D-329`, ước lượng) | gọi `schema.safeParse` trong `onSubmit` |
| `cmdk` | cần xác minh (npm view) | Combobox/CommandPalette Ctrl+K | T1/T2 | chưa | ~7 KB (ước lượng) | `ProductPicker` hiện tại (thiếu role listbox — A-12) |
| `sonner` | cần xác minh (npm view) | Toast | T1 | chưa | ~5 KB (ước lượng) | khối `role=alert` tự viết (như hiện tại) |
| `react-day-picker` | cần xác minh (npm view) | DatePicker/khoảng ngày | T1 | chưa | ~10 KB (ước lượng) | `<input type="date">` |
| `storybook` + `@storybook/nextjs-vite` (hoặc `@storybook/react-vite`) + `@storybook/addon-a11y` + `addon-essentials`/`addon-themes` | cần xác minh (npm view) — **catalog đã chốt ở `D-327` ②**, bản cụ thể do `decider` | catalog component | dev | chưa | **0 runtime** | bỏ Storybook ⇒ mất xem trước `U44-n`/`U47-n` (không có đường lùi thay thế) |
| `jsdom` | cần xác minh (npm view) — **bắt buộc cho `environment: "jsdom"`** | DOM ảo cho Vitest test component | dev (devDependency) | chưa | 0 runtime | đổi `environment` sang `node` + chỉ test hàm thuần |
| `@vitejs/plugin-react` | cần xác minh (npm view) | biên dịch JSX + Fast Refresh cho Vitest | dev (devDependency) | chưa | 0 runtime | `esbuild` sẵn có của Vitest (không Fast Refresh) |
| `@testing-library/react` | cần xác minh (npm view) | test component | dev | chưa | 0 | — |
| `@testing-library/user-event` | cần xác minh (npm view) | mô phỏng bàn phím/chuột | dev | chưa | 0 | — |
| `vitest-axe` **hoặc** `jest-axe` (+ `axe-core`) | cần xác minh (npm view) | axe trong test | dev | chưa | 0 runtime | a11y chỉ kiểm ở `U*‑3` bằng Playwright |
| `@next/bundle-analyzer` | cần xác minh (npm view) | điều tra bundle khi vượt ngưỡng | dev | chưa | 0 runtime | đọc thẳng output `next build` |

### 10.3 Biểu đồ: SVG thuần, **không** Recharts

| | Quyết định |
|---|---|
| Hiện trạng | `StackedBarChart.tsx:26-101` — SVG thuần 720×220, `role="img"` (`:45`), `<title>` từng cột (`:73-76`), cờ `aMau`/`bMau` truyền vào |
| Đề xuất | **Giữ SVG thuần**, chuyển thành pattern `Chart` ở `WP-49` (`U49-1`/`U49-3`), nhận màu **token** thay chuỗi hex |
| Lý do bundle | Recharts kéo `d3-*` + `react-smooth` — bậc **100–300 KB** (ước lượng, chưa đo) cho **một** loại biểu đồ trong 2 màn ⇒ đụng ngưỡng 200 KB |
| Lý do a11y | SVG hiện đã có `role="img"` + `aria-label` + `<title>` từng cột; vẫn nợ A-17 (thiếu bảng/mô tả tổng) — sửa rẻ hơn là cấu hình a11y của lib |
| Lý do in | Trang in (`print/bill/[id]`) không tải JS; SVG server-render in được, lib chart cần hydrate |
| Hệ quả | Chỉ có **một** kiểu biểu đồ. Cần loại thứ hai (đường/tròn) ⇒ mở `D-xx` riêng, **không** mặc định thêm Recharts |
| Đường lùi | Thêm Recharts sau vẫn được (pattern `Chart` giữ props `points`); khi đó phải đo lại ngân sách ở màn đó |

---

## §11. Rủi ro & đường lùi

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| R1 | Ranh giới tầng rò rỉ (domain lọt vào gói) | `packages/ui` import `@/`, `schema.d.ts`, hoặc chuỗi nghiệp vụ | ESLint `no-restricted-imports` (`U41-2` cảnh báo → `WP-51` lỗi) | gỡ import, chuyển component về app — 1 tệp |
| R2 | Hex/màu cứng quay lại | `#` trong component | luật D2 + grep tạm (§5.3) | sửa về token; ảnh chuẩn bắt được |
| R3 | Bundle vượt 200 KB | `First Load JS` màn danh sách | tree-shake, `sideEffects`, hoãn `react-query` | bỏ gói gây phình; xem analyzer |
| R4 | Ảnh chuẩn "flaky" do font/OS | ảnh lệch vài pixel chỉ trên máy dev | chỉ sinh/cập nhật ảnh trên CI Linux | bỏ so ảnh ở local, chỉ cổng CI |
| R5 | `next-auth` beta vỡ khi nâng `next` | lỗi type/runtime auth | ghim `5.0.0-beta.32`, nâng chỉ khi có `D-xx` | hạ `next` về bản đã kiểm; hoặc hạ `next-auth` |
| R6 | Tailwind không quét gói | class mất CSS | `@source` + story + so ảnh | thêm `@source` (1 dòng) |
| R7 | Quên đưa `packages/ui` vào Docker | job `docker-build` đỏ | §4.2 nêu đúng 2 dòng `COPY` | thêm `COPY`, rebuild |
| R8 | E2E đỏ vì selector đổi | luồng 01–08 đỏ | §9.1: chỉ thêm `data-testid`, không bỏ selector | revert commit WP; dừng, báo ORCH |
| R9 | i18n thiếu khoá | chuỗi hiện key thô | cổng parity `apps/admin-web/scripts/check-i18n.mjs` + `pnpm --filter @ecommerce/admin-web run check:i18n` (`U43-2`; BR-03/10) + `getMessageFallback` về `vi` (§6.4.2) | mặc định `vi` bằng chuỗi gốc; gỡ provider quay lại chuỗi hằng |
| R10 | Chuyển màn đổi hành vi nghiệp vụ | test/ hành vi khác | D6: chỉ đổi lớp trình bày; không đổi API | revert theo WP |

**Đường lùi tổng:** toàn chuỗi nằm trên `tich-hop/ui` **chưa vào `main`** ⇒ dừng bất kỳ lúc nào, không ai bị ảnh hưởng. Màn chưa chuyển
vẫn chạy `.nh-*`. Mỗi WP là một nhánh xếp chồng ⇒ revert theo WP. **Không migration, không đổi schema, không đổi API.**
Rủi ro duy nhất khó lùi: Storybook trở thành nơi người duyệt (`U44-n`, `U47-n`) — huỷ nó là huỷ một điểm nghiệm thu, cần `D-xx`.

---

## §12. Câu hỏi mở

Mỗi câu: lựa chọn · khuyến nghị · tin cậy · cái cần (`D-xx`). UI **không** thuộc danh sách đỏ ⇒ `decider` được TẠM CHỐT khi
DOCREV `DOC-OK` (`ui-pipeline` §1.4), trừ câu đụng cam kết ảnh/biên bản.

| # | Câu hỏi | Lựa chọn | Khuyến nghị | Tin cậy | Cần |
|---|---|---|---|---|---|
| **UI-41-AQ1** | Ảnh chuẩn chụp **bao nhiêu** route: 37 (kế hoạch) hay 27 (chụp được)? (tiếp `UI-41-Q1` của `ux`) | (a) 37; (b) **27** (28 trang − 1 redirect) | **(b)** — không chụp được route không tồn tại; ghi chú chênh ở `00-kiem-ke.md` §2.4 | Cao | DEC |
| **UI-41-AQ2** | Baseline "component" cho các WP sau: 32 export, 39 (+7 cục bộ), hay 47 (kế hoạch)? (tiếp `UI-41-Q2`) | (a) **32 export**; (b) 39; (c) 47 | **(a)** làm "component dùng chung"; nhóm cục bộ là nợ gộp ở `WP-44/45` | Cao | DEC |
| **UI-41-AQ3** | Token `--brand`/`--surface`/`--surface-alt` **thiếu** (M-15, sai màu thật ở 4 tệp): vá ở `WP-41` hay `WP-42`? (tiếp `UI-41-Q3`) | (a) vá `WP-41` ⇒ **phá** cam kết "0 đổi giao diện" của `U41-3`; (b) **`WP-42`** định nghĩa `--brand = --primary` / `--surface = --bg-surface` rồi vá, ảnh đổi nằm trong danh sách `UI-42` | **(b)** — giữ `WP-41` ảnh-0-khác; nhưng phải ghi rõ trong đặc tả `02-token.md` | Trung bình | **DEC** (đụng cam kết ảnh) |
| **UI-41-AQ4** | T3 domain đặt ở đâu: `packages/ui/src/domain` hay `apps/admin-web/components/**`? | (a) **ở app**; (b) ở gói | **(a)** — chưa có bên gọi thứ hai; badge/picker dựng trên primitive, chuyển lên sau nếu có app thứ hai | Trung bình | DEC |
| **UI-41-AQ5** | Cách build gói: xuất source TS + `transpilePackages` hay `tsup` ra `dist`? | (a) **source TS**; (b) `tsup` | **(a)** — 0 bước build, vòng lặp nhanh; đổi sang (b) không phá API | Trung bình | DEC |
| **UI-41-AQ6** | Có thêm `@tanstack/react-query` ngay (`D-327` ⑥ có nêu) hay hoãn? | (a) thêm ngay; (b) **hoãn tới khi có màn cần cache client thật** | **(b)** — hiện `lib/api.ts:32-49` gọi server-side (`cache:"no-store"`); thêm bây giờ là 0 bên gọi | Cao | DEC |
| **UI-41-AQ7** | Primitive lấy từ đâu: gói hợp nhất `radix-ui` + `shadcn` CLI, hay từng `@radix-ui/react-*` + tự viết? | (a) **`radix-ui` + shadcn sinh mã**; (b) từng gói + tự viết | **(a)** — ít bề mặt tự viết a11y hơn, đúng `D-327` ⑥; mã sinh commit vào repo | Trung bình | DEC |
| **UI-41-AQ8** | Storybook: framework `@storybook/nextjs-vite` hay `@storybook/react-vite`; đặt ở `packages/ui/.storybook`? | (a) **nextjs-vite** + `packages/ui`; (b) react-vite + cấm gói import `next/*` | **(a)** — giữ được `next/link` trong gói (`Sidebar` hiện dùng); (b) chỉ khi chốt cấm `next/*` | Trung bình | DEC |
| **UI-41-AQ9** | Mật độ compact có **đổi** padding ô 12px theo Nhanh (M-09) ở `WP-42` không? | (a) đổi 12px ⇒ ảnh đổi (phải vào danh sách `UI-42`); (b) **giữ 8px** tới khi có `D-xx` | **(b)** — `WP-42` cam kết "sáng 0 khác"; đổi kèm ảnh là quyết định thị giác của người (biên bản `U44-n`) | Trung bình | DEC / người |
| **UI-43-AQ1** | Cơ chế `format` giữ chữ ký 1 tham số (§6.4.6): (a) tham số `locale` **có mặc định `"vi"`**; (b) factory `formattersFor(locale)` + hook | (a) **tham số mặc định**; (b) factory | **(a)** — 23 tệp gọi (đo N129) gồm client component (`BillTable.tsx:1,7`) nên không thể đọc locale trong module; (a) 0 sửa test / 0 sửa điểm gọi, `vi` 0 pixel; (b) đổi 23 tệp | Cao | DEC |
| **UI-43-AQ2** | Metadata (`<title>`/description) dịch ngay ở `WP-43` không, khoá đặt đâu? | (a) dịch, khoá `common.meta.title` / `common.meta.description`; (b) hoãn metadata sang `WP-49`; (c) thêm namespace thứ 7 `meta` | **(a)** — `03-i18n.md` §5.2 #1 đã đưa metadata vào phạm vi; khoá trong `common` giữ đúng 6 namespace (§3.2) | Trung bình–Cao | DEC |
| **UI-43-AQ3** | `dayjs` có cài ở `WP-43` không? (tiếp `UI-43-Q2b` của `ux`) | (a) **hoãn** — 0 bên dùng; (b) cài theo `D-329` | **(a)** — mọi hiển thị qua `Intl`; tính khoảng ngày phía client chưa có nơi dùng; cài bây giờ = thêm bề mặt không có bên gọi | Cao | DEC |
| **UI-43-AQ4** | Ánh xạ `Intl` cho `en` (số/ngày, §6.4.6) | (a) số `en-US` + ngày `en-GB` (giữ `dd/MM`, 24h — khớp `UI-43-Q3` (a)); (b) ngày `en-US` (`MM/DD`) | **(a)** — 1 hằng ánh xạ, đổi 1 dòng nếu `decider` chốt khác; tránh nhầm `dd`↔`MM`; `en` chỉ có 2 ảnh mới E1/E2 | Trung bình | DEC |
| **UI-45-AQ1** | Hàm `parseTableState`/ghi `TableState` (chuẩn hoá `page`/`pageSize`/`sort`, bỏ giá trị mặc định) đặt ở đâu? | (a) **`apps/admin-web/lib/table-state.ts`** (thuần, dựng `WP-47` cùng adapter); (b) `packages/ui/src/lib/tableState.ts` (dựng `U45-2`, test trong gói) | **(a)** — URL là việc của app (§5.1 #3/#4; 05 BR-33 để `arch` quyết "nếu đặt trong gói" ⇒ quyết là **không**); (b) có test sớm nhưng thêm bề mặt **không bên gọi** tới `WP-47` (bài học #3) | Cao | DEC |
| **UI-45-AQ2** | Storage cho nhớ cột/bộ lọc: adapter qua props hay pattern gọi thẳng `localStorage`? | (a) **`columnStorageKey`/`storageKey` + `storage?: UiStorage`** (mặc định `window.localStorage`); (b) gọi thẳng `localStorage` | **(a)** — storage giả test được (jsdom), mở đường cookie/server sau, đúng câu "hàm lưu trữ qua props" ở mở đầu 05; (b) khoá test vào môi trường | Trung bình | DEC / `ux` (thêm 1 dòng `05` §6) |
| **UI-45-AQ3** | `nuqs 2.10.3`: chốt bản ở `U45-1` rồi **cài ở `WP-47`**, hay cài ngay `U45-2`? | (a) **chốt bản `U45-1`, cài `WP-47`** (bên gọi thật đầu tiên); (b) cài `U45-2` | **(a)** — `WP-45` không sửa `apps/admin-web` (05 BR-27) và gói **cấm** `nuqs` (05 §6.15 #5) ⇒ (b) là gói không bên gọi + đổi `pnpm-lock.yaml` vô ích | Cao | **DEC** (`D-xx` của `U45-1`) |

`UI-43-AQ1…AQ4` đã được `D-347` (TẠM CHỐT N129) chốt phương án (a); Q2 = xác nhận bản ghim `D-329`, không ghim lại.

`UI-45-AQ1…AQ3` là câu **của `U45-1`** (N144); AQ3 là đúng dòng `D-xx` mà `D-329` đã hẹn ("`nuqs 2.10.3` — chờ `U45-1`").
Ai giải (app hay gói) ở AQ1/AQ2 **không** chặn `U45-2`: `ds` dựng pattern theo hợp đồng ở §13.3/§13.7 mà không cần biết kết quả.

`UI-46-AQ1/AQ3/AQ4` (của [06-form-trang-thai.md](06-form-trang-thai.md) §8) do **§14** chốt: (a) schema ở app · (a)+(c) gói giữ hàm chuẩn
hoá lỗi **thuần**, app nối HTTP/server action · (a) `parseFile`/`validateRows` do app cấp. `UI-46-AQ2` (dấu tiền `vi`) **vẫn mở**: `D-347` Q1
giữ dấu chấm; đổi sang dấu phẩy là quyết định **ảnh** của người ⇒ `decider`/người chốt, không tự làm ở `WP-46`.

Ghi chú: Q4 (đếm `lib/menu.ts`) và Q5 (cao tab/nút chưa đo) của `00-kiem-ke.md` §8 **không** chạm ranh giới — đã có khuyến nghị
trong tệp đó, không lặp ở đây.

---

## §13. Luồng dữ liệu bảng/lọc — `WP-45` (bổ sung N144)

> **Phạm vi.** [05-bang-loc.md](05-bang-loc.md) sở hữu **hình dạng + hợp đồng hiển thị** của 14 pattern + 2 mẫu trang; §4.6 của tệp đó
> giao `arch` **hành vi URL** ("thuộc app — arch dựng; pattern chỉ nhận `state`"). Mục này chốt *ai giữ state · state đi qua đâu · gói
> nào được biết gì · đường lùi*; **không** chốt bản ghim gói (thuộc `D-329` + `D-xx` của `U45-1`). Số đo mới **chưa có** ⇒ ghi rõ
> "ước lượng/chưa đo", không bịa. Dẫn chứng là code **đang có** (đo 30/11/2026) — hiện trạng giữ URL bằng `searchParams` +
> `<form method="get">` + `<Link>`.

### 13.1 Một nguồn state: URL — 4 tầng, một chiều

```
  (1) URL                    (2) Server Component            (3) app client             (4) gói T2
 ┌──────────────────┐      ┌───────────────────────┐      ┌────────────────────────┐   ┌──────────────────┐
 │ searchParams     │─đọc─►│ page.tsx: parse → API │─props►│ wrapper "use client"   │──►│ DataTable …      │
 │ tab page pageSize│      │ lib/api.ts (server)   │      │ state + labels         │   │ controlled, a11y │
 │ sort q status …  │      └───────────────────────┘      └────────────────────────┘   └──────────────────┘
 └──────────────────┘                                                ▲                          │
          ▲                                                         └──── sự kiện ◄────────────┘
          └──────────────── ghi URL: push / replace ────────────────────────────────────────┘
```

| Thứ | Chủ | Luật / dẫn chứng |
|---|---|---|
| `tab`, `page`, `pageSize`, `sort`, bộ lọc | **URL** (app) | 05 §4.6; hiện trạng `apps/admin-web/app/[business]/product/item/page.tsx:38-54` đọc `q/status/page` từ `searchParams` |
| Tên tham số + giá trị mặc định + chuẩn hoá | **app** | 05 §4.6 (bỏ mặc định; `pageSize∉{20,50,100}⇒20`; `page<1⇒1`; `sort` sai ⇒ bỏ) |
| Nạp dữ liệu | **Server Component → `lib/api.ts`** | `product/item/page.tsx:59-63` gọi `apiGet`; `apps/admin-web/lib/api.ts:32-49` = BFF + Bearer (§5.1 #9) |
| Nhãn/dịch | **app** (`next-intl`) | `D-353`; 05 §5.1/§5.4; §6.4 (ranh giới gói 0 `next-intl`) |
| Hiển thị, a11y, phát sự kiện | **`packages/ui`** | 05 §6 |
| Dòng đang chọn | **app client, không URL** | 05 BR-03 (giữ qua trang, xoá khi đổi lọc/tab) |
| Nhớ cột / bộ lọc đã lưu | **client storage, khoá do app cấp** | 05 Q1/Q3; §13.3–13.4 |

**Luật một chiều (giữ §3.1):** pattern **cấm** import `next/navigation`, `useSearchParams`, `nuqs`, gọi API; cần state mới ⇒ **thêm prop**,
không đọc thêm nguồn. Đây là §5.1 #3/#4 áp cho URL: gói biết URL ⇒ mọi app dùng gói bị buộc cùng router.

### 13.2 Hợp đồng state — `TableState` thuộc APP, pattern nhận lát

05 §1.4 BR-33 (bản sửa `ux` N144 đã có câu "`TableState` là kiểu của app") và §6 API liệt kê prop **lẻ** (`page`, `pageSize`, `sort`,
`onSortChange`…). Chốt cách
hiểu: **`TableState` là kiểu của app** (nơi duy nhất giữ state danh sách); pattern **không** nhận cả object. Lý do: nếu `DataTable` và
`Pagination` cùng nhận `TableState` thì mỗi pattern phải biết khoá của pattern khác (`filters` với `Pagination` là vô nghĩa) ⇒ rò ranh giới
và khoá refactor.

```ts
// apps/admin-web — T3 của APP, KHÔNG nằm trong packages/ui (kiểu 05 §6, chép để đọc)
type SortState = { key: string; direction: "asc" | "desc" } | null;
type TableState = {
  tab?: string;
  page: number;          // 1-based
  pageSize: 20 | 50 | 100;
  sort: SortState;
  filters: Record<string, string | string[] | null>;
};
```

| Bước | Việc | Ở đâu |
|---|---|---|
| 1 | `parseTableState(searchParams, { columns, pageSizeOptions })` ⇒ `TableState` đã chuẩn hoá | app (hàm thuần, test Vitest) |
| 2 | gọi API theo `TableState` | Server Component |
| 3 | truyền lát state + callback xuống pattern | app client wrapper |
| 4 | callback ⇒ `setTableState(patch)` ⇒ ghi URL (`push`/`replace`) ⇒ quay lại bước 1 | app client wrapper |

Quy tắc ghi URL (`arch` chốt; 05 §4.6 mới nêu **kết quả**, chưa nêu **cách**):

- **R1 — một nguồn.** Wrapper **không** giữ `useState` song song cho `tab/page/pageSize/sort/filters`. Ngoại lệ hợp lệ: (i) `selection`
  (§13.2 cuối); (ii) giá trị **đang gõ** trong `FilterBar` trước khi bấm `Lọc` — 05 BR-11: `onSubmit` nhận giá trị pending, không phải
  giá trị đã áp.
- **R2 — lịch sử.** Thao tác người dùng làm đổi tập kết quả (đổi trang, sort, tab, submit lọc, áp bộ lọc đã lưu) ⇒ `push` (Back trả đúng
  trạng thái trước). Chuẩn hoá (kẹp `page`/`pageSize`, bỏ tham số mặc định, bỏ `sort` hỏng) ⇒ `replace` — push ở đây sinh bước lịch sử rác,
  trái 05 §4.6.
- **R3 — chuẩn hoá một chỗ.** `page` không phải số hoặc < 1 ⇒ 1; `pageSize` ngoài `{20,50,100}` ⇒ 20; `sort` sai định dạng hoặc `key`
  không có trong `columns` ⇒ `null`; bộ lọc rỗng ⇒ bỏ khoá. Hiện mỗi route tự làm một kiểu (`product/item/page.tsx:49` là
  `Math.max(1, Number(...) || 1)`; `pos/bill/list/page.tsx:45` cùng ý nhưng khác chỗ) — gom về một hàm khi chuyển màn (`WP-47`).
- **R4 — URL sạch.** Bỏ khỏi URL: `page=1`, `pageSize=20`, không sort, tab mặc định, lọc rỗng (05 §4.6).
- **R5 — đổi trang.** Đổi tab/bộ lọc ⇒ `page=1` (05 §4.6). Đổi `sort` ⇒ `page=1` (05 §4.6 + ví dụ §6.14; từng là `#5` §13.9, đã đóng).
  Đổi `pageSize` ⇒ giữ trang nếu `page ≤ ceil(total/pageSize)` mới, ngược lại 1 (05 §4.6; ví dụ §6.14 đã khớp — từng là `#2` §13.9, đã đóng).
- **R6 — định dạng.** `sort=<key>:<asc|desc>`, tách tại dấu `:` **cuối**; `ColumnDef.key` không nên chứa `:`. Bộ lọc nhiều giá trị ⇒ tham
  số **lặp** (`?status=A&status=B`); thứ tự không đảm bảo.
- **R7 — fallback không JS.** Vì URL là nguồn, `<form method="get">` của `FilterBar` (`asForm`, 05 BR-11) vẫn đúng **kể cả** khi app dùng
  `nuqs`: trình duyệt tự ghi đúng tên tham số ⇒ RSC parse như cũ. Yêu cầu: app đặt `name` của ô lọc **trùng** tên tham số URL (hiện trạng
  `product/item/page.tsx:101-111` đã đúng: `<input name="q">` + `<input type="hidden" name="status">`). Đây là lý do **không** đặt tên tham
  số riêng cho pattern.
- **R8 — Back/Forward.** Chỉ URL đổi ⇒ RSC nạp lại; không cần handler riêng **nếu** R1 được giữ. Bản sao state ở client là thứ làm
  Back/Forward lệch — luật rẻ nhất là không có bản sao.

**Chọn dòng (không URL).** `selection` sống ở app client wrapper (`Set<string>` theo `rowKey`). Giữ qua đổi trang (cùng route, component
không remount); **xoá** khi chữ ký `(tab, JSON(filters) đã sắp khoá)` đổi — làm bằng `useEffect`, không dựa vào "nhớ" của framework. Nếu về
sau Next đổi cơ chế khiến chuyển trang remount wrapper (BR-03 hỏng) ⇒ đường lùi: giữ selection theo chữ ký trong `sessionStorage` (tiền lệ
giữ trạng thái tab ở client: `apps/admin-web/lib/pos.ts:223` dùng IndexedDB cho POS) — chỉ làm khi có bằng chứng, không làm trước.

`onRetry` của ba trạng thái (`loading/error`) do app cấp = `router.refresh()`; pattern **không** tự nạp lại (05 §6.1).

### 13.3 Nhớ cột — `ColumnChooser` + `columnStorageKey`

**Chủ sở hữu.** Theo bảng prop của 05: `columnStorageKey` + `visibleColumns` nằm ở **`DataTable`** (§6.1); `ColumnChooser` là popover **thuần
controlled** `value/onChange` (§6.6). Vì vậy **`DataTable`** là nơi đọc/ghi; `ColumnChooser` không tự lưu. Câu mở đầu 05 đã được `ux` sửa
khớp §6.6 (N144; từng là `#3` §13.9, đã đóng) — `DataTable` là chủ, `ColumnChooser` controlled.

**Hợp đồng (`arch` chốt; 05 §6.1/§6.3 đã có prop `storage` (`UiStorage`) — bản sửa `ux` N144, từng là `#4` §13.9, đã đóng):**

```ts
type UiStorage = {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
};

// DataTable — 05 §6.1 + bổ sung §13
columnStorageKey?: string;   // có ⇒ bật nhớ cột (BR-04)
storage?: UiStorage;         // bỏ trống ⇒ window.localStorage khi chạy client; không có (SSR) ⇒ không đọc
```

- **Thứ tự ưu tiên:** `visibleColumns` (controlled) **>** nội bộ + storage. Có `visibleColumns` ⇒ pattern **không** đọc/ghi storage dù có
  `columnStorageKey` (tránh hai nguồn — cùng tinh thần R1). App muốn tự lưu thì đọc/ghi ở app rồi truyền `visibleColumns`.
- **Giá trị lưu:** JSON `string[]` các `key` **đang hiện** (khớp 05 BR-04). Đọc lỗi/khác kiểu ⇒ bỏ, dùng mặc định; lọc bỏ key không còn
  trong `columns`; không cho rỗng (tối thiểu 1 cột dữ liệu — BR-04).
- **Khoá do app cấp, có `business`:** `nh:cols:v1:<business>:<screen>` — tiền lệ `components/inventory/BillTable.tsx:37` (`nh:bill-cols:v1`).
  Thiếu `business` ⇒ hai doanh nghiệp dùng chung trình duyệt thấy bộ cột của nhau (rò **cấu hình**, không rò dữ liệu — nhưng gây hoang mang).
  Muốn theo **user** thì app thêm user id vào khoá; gói không biết user (05 §6.15 #11).
- **SSR/hydration.** Server render **bộ cột mặc định** (đủ cột hoặc `defaultHidden`); `useEffect` đọc storage **sau mount** rồi `setState`.
  Lần render client **đầu** khớp server ⇒ **không** phải lỗi hydration; chỉ là render thứ hai đổi bộ cột. Hệ quả thật: **một khung hình** có
  thể thấy cột mặc định rồi rút gọn (lệch ngang nhẹ). Chấp nhận ở v1 vì 05 Q1 chọn `localStorage` (cookie bị loại: 4KB + gửi mọi request
  + SSR lệch). Kiểm được: Playwright với storage đã set ⇒ console **0** lỗi hydration, bộ cột ổn định sau ≤ 1 frame.
  **Đường lùi nếu khung hình đó bị coi là lỗi thị giác:** app đọc bộ cột ở server qua cookie rồi truyền `visibleColumns` (05 Q1 (b), ~½ ngày)
  — **không** đổi pattern (nó đã controlled).
- **Ghi:** write-through mỗi lần toggle (`BillTable.tsx:78-95` là tiền lệ). `storage` lỗi (Safari private/đầy) hoặc `setItem` ném ⇒
  `try/catch`, **không** chặn toggle, **không** báo lỗi người dùng (mất "nhớ cột" không phải lỗi nghiệp vụ).
- **Không PII trong storage:** chỉ danh sách tên cột.

### 13.4 Bộ lọc đã lưu — `FilterBar` `storageKey`

- 05 Q3 đề xuất (a) `localStorage`; `savedFilters` là `{id, name, filters}[]` do app cấp (05 §6.3), `FilterBar` mở `Dialog` lưu/xoá;
  `storageKey` + `storage` (§13.3) là cơ chế.
- Lưu **`filters`** (object đã áp), **không** lưu `page`/`sort`: 05 §4.6 buộc áp bộ lọc ⇒ `page=1`; sort thuộc trạng thái xem, không thuộc bộ
  lọc (05 §6.3 không khai `sort` trong `savedFilters`).
- **Lệch định dạng với tiền lệ đang chạy:** `components/inventory/SavedFilters.tsx:9,27-53` lưu `{ten, search}` (nguyên chuỗi truy vấn, khoá
  `nh:bill-filters:v1`). Khi chuyển `inventory/bill` ở `WP-47`: dùng **khoá mới** `nh:filters:v2:<business>:<screen>`; nếu muốn giữ bộ lọc
  cũ của người dùng thì đọc `v1` **một lần** rồi chuyển (bộ lọc là tiện ích — mất cũng chỉ phiền, không mất dữ liệu nghiệp vụ; không cần
  backfill phức tạp).
- Không đồng bộ thiết bị (05 Q3) — nhãn phải nói rõ "chỉ trên máy này" (tiền lệ `SavedFilters.tsx:18,66`).

### 13.5 Ảo hoá ≥ 200 dòng — **nạp động**, không vào gói trang 20 dòng

- Ngưỡng mặc định **200** (05 Q2 (a)); chỉ xét khi **đã có dữ liệu** (`!loading && rows.length >= threshold`), không xét lúc `rows=[]`.
- **Cơ chế (không phụ thuộc API thư viện):** thân ảo hoá là **một tệp riêng** trong `packages/ui/src/patterns/DataTable/` (vd
  `DataTableVirtual.tsx`), `DataTable` tham chiếu bằng `React.lazy(() => import("./DataTableVirtual"))` + `Suspense`.
  - Tệp virtual **chỉ** import `@tanstack/react-virtual`; `DataTable` (mặc định) **không** import nó.
  - Vì sao phải tách tệp: `import()` chỉ tách chunk khi module không bị re-export; **cấm** `export { DataTableVirtual }` từ `src/index.ts`
    (re-export tĩnh kéo module vào barrel, mất tách chunk).
- **Trong lúc chunk tải:** `Suspense.fallback` render thân bảng thường với **tối đa `pageSize`** dòng (≤ 100) — không tràn khung nhìn, không
  nhảy focus (dòng đã render giữ `rowKey`).
- **`Suspense` + `"use client"`:** `DataTable` là client component ⇒ `lazy` chạy phía client; RSC không render tệp virtual. Bảng 20 dòng
  **không bao giờ** request chunk virtual.
- **Ngân sách §8:** `react-virtual` ~4–6 KB gzip (D-329) **chỉ** vào màn ≥ 200 dòng; `react-table` ~12–18 KB (D-329) vào mọi màn có
  `DataTable`. Tổng thêm ước lượng **≤ 24 KB** trên ngân sách **200 KB** gzip của trang danh sách (§8) — *chưa đo*, phải đo thật:
  1. `U45-3` (qa): Playwright mở story `Patterns/DataTable/20Rows`, ghi `page.on("request")` — **không** có request chunk chứa mã ảo hoá;
     mở `1000Rows` — **có**.
  2. `U45-3`: `pnpm --filter @ecommerce/ui build-storybook` ⇒ đọc `storybook-static/assets/*.js`, ghi kích thước chunk (05 BR-29).
  3. `WP-47`: `pnpm --filter @ecommerce/admin-web build` in `First Load JS` từng route (§8 mức cổng); xác nhận đơn vị gzip **một lần**
     (§8 đã cảnh báo).
  4. `U45-4` (ops): `tools/kiem-ngan-sach-bundle.ps1` (hiện **chưa có** — §8) đối chiếu ngưỡng.
- **Đường lùi:** bỏ `lazy` (import tĩnh, +4–6 KB); hoặc tắt ngưỡng — render hết như hôm nay (`BillTable` render cả trang). Một dòng.

### 13.6 Ranh giới gói — những gì `patterns/**` **được** biết

| Được | Cấm |
|---|---|
| Dữ liệu qua props: `rows`, `columns`, `nodes`, `items`, `totals` | `fetch`, `apiGet`, `@ecommerce/api-client`, `schema.d.ts` |
| `labels` (app dịch từ `next-intl`), nội dung qua `ReactNode` | `next-intl`, `useTranslations`, `useLocale`, chuỗi tiếng Việt |
| Callback: `onSortChange`, `onPageChange`, `onSubmit`, `onSelectionChange`, `onRowActivate` | `next/navigation`, `useSearchParams`, `nuqs`, `next/link` (`PageTabs` nhận `renderLink` — 05 §6.4) |
| Storage adapter `UiStorage` do app truyền (§13.3) | Truy cập `localStorage`/`cookie` **ngoài** adapter đó |
| `import()` nội bộ tệp virtual (§13.5) | `import()` tới app/API |
| Token ngữ nghĩa, whitelist `--table-*` (05 §3.1) | hex/rgb, `@/`, alias legacy, chart/editor |

- Vị trí: `packages/ui/src/patterns/<Tên>/…` (05 §1.2); mẫu trang là **story** (`stories/Templates/*`), **không** export component (05 §6.13).
- `PageTabs` là link điều hướng nhưng **không** import `next/link`: app cấp `renderLink(item, props)` (05 §6.4) — giữ gói 0 phụ thuộc `next/*`;
  `next` optional peer (§4.3) chỉ còn là lưới an toàn cho `AppShell` ở `WP-47`.
- Chuỗi: app gọi `useTranslations`/`getTranslations` rồi truyền `labels` (05 §5.1, `D-353`); gói **0** khoá `messages`.

### 13.7 Phụ thuộc & đường lùi (để `U45-2`/`U45-2b` không cài sai chỗ)

| Gói | Bản | Nguồn | Cài ở | Dùng ở | Đường lùi |
|---|---|---|---|---|---|
| `@tanstack/react-table` | **`9.3.1`** | `D-329` (npm 28/11/2026) | **`U45-2`** | `DataTable` (đầu bảng headless) | quay lại bảng tự viết như `BillTable` — prop không đổi |
| `@tanstack/react-virtual` | **`3.14.28`** | `D-329` | **`U45-2`** | tệp virtual (§13.5) | import tĩnh / tắt ảo hoá |
| `nuqs` | **`2.10.3`** (đề xuất) | `D-329` ghi "**chờ `U45-1`**" ⇒ `D-xx` của `U45-1` | **`WP-47`** khi app có bên gọi thật — **không** cài ở `U45-2` (lý do dưới) | app client wrapper (đổi URL) | giữ **hiện trạng**: `searchParams` + `<form method="get">` + `<Link>` (`product/item/page.tsx:101-119,180-199`) |

- **Vì sao `nuqs` không cài ở `WP-45`:** `WP-45` chỉ thêm tệp trong `packages/ui` (05 BR-27); gói **cấm** `nuqs` (05 §6.15 #5). Cài ở
  `U45-2` ⇒ gói **không có bên gọi** (bài học #3 của tệp này) và `pnpm-lock.yaml` đổi mà 0 dòng code dùng — khó biện minh trong review.
  `D-xx` của `U45-1` **chốt bản**; **cài** ở `WP-47` (hàng đầu tiên chuyển màn) nếu `decider` chấp nhận — đây là `UI-45-AQ3` (§12).
- **Điều kiện trước `pnpm add` (`U45-2`):** ORCH chạy `npm view <pkg> version` **một lần** xác nhận `9.3.1` / `3.14.28` / `2.10.3` tồn tại
  và khớp peer `react 19.3.1` / `next 15.5.28`; lệch ⇒ sửa bằng `D-xx` (vai `arch` không chạy `npm view`). `D-329` tự ghi bản do ORCH tra
  28/11/2026 — **không** coi là đã kiểm lại hôm nay.
- **Không thêm gói nào khác** (05 §1.3). `@tanstack/react-query` vẫn hoãn (`D-329` AQ6) — dữ liệu danh sách đi qua RSC, không cache client.

### 13.8 Rủi ro riêng (nối tiếp bảng §11)

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| R11 | Hai nguồn state (URL + `useState`) | Back không khôi phục; link chia sẻ ra kết quả khác | R1 (§13.2) | đọc thẳng props, bỏ state client |
| R12 | Nhớ cột nhấp nháy sau hydrate | 1 khung hình cột mặc định | chấp nhận v1 + đo (§13.3) | cookie SSR (05 Q1 (b)) hoặc bỏ `columnStorageKey` |
| R13 | Ảo hoá bị kéo vào trang 20 dòng | chunk nhỏ vẫn request | tách tệp + `lazy`; đo §13.5 | import tĩnh |
| R14 | Lựa chọn dòng không khớp tập kết quả (bulk sai) | chọn rồi đổi lọc vẫn thấy "đã chọn N" | selection client-only, xoá theo chữ ký `(tab,filters)` | `allowSelectAllMatching` mặc định tắt (05 BR-03) |
| R15 | Chuyển màn làm remount wrapper ⇒ mất lựa chọn giữa các trang | chọn trang 1, sang trang 2 mất chọn | §13.2 "Chọn dòng"; đo ở `WP-47` | `sessionStorage` theo chữ ký kết quả |
| R16 | Đổi định dạng bộ lọc đã lưu | người dùng mất bộ lọc cũ ở `inventory/bill` | khoá `v2` (§13.4) | đọc `v1` + chuyển |

### 13.9 Lệch phát hiện trong `05-bang-loc.md` — chuyển `ux`/`decider`, **arch không sửa `05`**

| # | Chỗ | Vấn đề (lúc phát hiện) | Đề nghị | Trạng thái |
|---|---|---|---|---|
| 1 | 05 §1.4 BR-33 + §6 API | BR-33 nói "`state` + `onStateChange`"; §6 **không có** prop đó (chỉ prop lẻ) | `ux` thêm **một câu** vào BR-33: "`TableState` là kiểu **của app**; pattern nhận lát" (đúng §13.2) | **Đã đóng** (`ux` N144 — BR-33 đã có câu TableState) |
| 2 | 05 §4.6 vs §6.14 | §4.6: đổi `pageSize` **giữ trang nếu còn hợp lệ**; §6.14: `onPageSizeChange` đặt `page: 1` | `arch` theo **§4.6** (mục đó là hợp đồng hành vi do `arch` dựng); `ux` sửa ví dụ §6.14 | **Đã đóng** (`ux` N144 — §6.14 giữ trang khi đổi `pageSize`) |
| 3 | 05 mở đầu vs §6.6 | Mở đầu: "`ColumnChooser`… nhận `storageKey`"; §6.6: `ColumnChooser` **không** có `storageKey`; `columnStorageKey` ở §6.1 `DataTable` | `ux` sửa câu mở đầu theo §6.1 (DataTable là chủ) | **Đã đóng** (`ux` N144 — mở đầu bỏ `storageKey` khỏi `ColumnChooser`) |
| 4 | 05 §6.1/§6.3 | Thiếu adapter `storage?: UiStorage` | `ux` thêm một dòng; nếu không thêm, pattern vẫn chạy (mặc định `window.localStorage`) — **không** chặn `U45-2` | **Đã đóng** (`ux` N144 — §6.1/§6.3 đã có `storage?: UiStorage`) |
| 5 | 05 §4.6 | Không nói đổi `sort` có reset `page=1` không | `ux` bổ sung "đổi sort ⇒ `page=1`" (khớp ví dụ §6.14) | **Đã đóng** (`ux` N144 — §4.6 đã ghi đổi `sort` ⇒ `page=1`) |
| 6 | 05 §4.6 vs hiện trạng | `apps/admin-web/app/[business]/pos/bill/list/page.tsx:8` và `app/[business]/customer/list/page.tsx:13` đang `PAGE_SIZE = 30`; chuẩn hoá `pageSize∈{20,50,100}` sẽ **kẹp 30→20** khi chuyển màn (`WP-47`) ⇒ URL `?page=3` cũ trả trang khác (không sai dữ liệu) | ghi vào danh sách ảnh/URL dự kiến đổi của `WP-47`; **không** xử lý ở `WP-45` | **Còn hiệu lực** (xử lý ở `WP-47`) |

`#1–#5` **đã đóng** trong bản sửa `ux` của [05-bang-loc.md](05-bang-loc.md) (N144); giữ dòng để tra lịch sử — **không** áp lại.
`#6` còn hiệu lực, xử lý ở `WP-47`.

Ghi chú: `UI-45-Q1/Q2/Q3/Q6` của `05` §8 vẫn mở — mục này **dùng** đề xuất (a)/(a)/(a)/nạp-động của chúng và **không** lặp câu.

---

## §14. Luồng dữ liệu form/trạng thái — `WP-46` (bổ sung N149)

> **Phạm vi.** [06-form-trang-thai.md](06-form-trang-thai.md) sở hữu **hình dạng + hợp đồng hiển thị** của 22 thành phần form/trạng thái
> (38 BR); §8 của tệp đó giao `arch` các câu `UI-46-AQ1/AQ3/AQ4`. Mục này chốt *schema ở đâu · RHF ở đâu · state submit đi qua đâu ·
> gói nào được biết gì · đường lùi*; **không** chốt bản ghim gói (`D-329` đã ghim 3 gói; `decider` không ghim lại) và **không** chốt
> dấu tiền `vi` (`UI-46-AQ2` — việc ảnh của người). Mọi số gzip là **ước lượng `D-329`, chưa đo trên route** — ghi rõ "ước lượng".
> Dẫn chứng là code **đang có** (đo 01/12/2026); `WP-46` **0 tệp `apps/admin-web`** (BR-34), nên các hợp đồng dưới đây có hiệu lực
> từ `WP-47` — trừ phần dựng trong `packages/ui` ở `U46-2`/`U46-2b`.

### 14.1 Schema Zod ở đâu — `UI-46-AQ1`

| Phương án | Đánh giá | Kết luận |
|---|---|---|
| (a) **`apps/admin-web/lib/schemas/**`** — mỗi module một tệp; client wrapper **và** server action import **cùng** tệp | 0 gói mới; server action sống cùng app nên re-validate được; `packages/ui` vẫn 0 nghiệp vụ | **CHỌN** |
| (b) `packages/contracts` mới | Chỉ đáng khi có **bên dùng ngoài app** (app thứ hai, BE/Node dùng chung) **hoặc** xuất bản cho đối tác — hiện **0** bên; thêm gói + `exports` + build + `pnpm-lock` | **Hoãn**; mở bằng `D-xx` riêng khi có bên gọi thật |
| (c) `packages/ui` | Schema là **nghiệp vụ** (trường, quy tắc, message key) ⇒ phá T2 (§3.2 "nhãn nghiệp vụ cứng" bị cấm) | **Loại** |

**Chủ sở hữu và thời điểm:**

| Việc | Chủ | Ở đâu / khi nào |
|---|---|---|
| Schema nghiệp vụ (shape trường, ràng buộc, message key) | **app** | `apps/admin-web/lib/schemas/<module>.ts` — **tạo ở `WP-47`** (màn đầu tiên chuyển form), **không** ở `WP-46` (BR-34) |
| Re-validate ở server action | **app** | cùng tệp schema; **không** chép sang `packages/ui` |
| Component nhận schema | **`packages/ui`** | `Form` nhận `schema?: z.ZodType<T>` hoặc `form?: UseFormReturn<T>` qua **props**; `FormItem` nhận `control` |
| Khai báo gói | **`packages/ui/package.json`** | `zod 4.6.7` + `react-hook-form 7.92.0` + `@hookform/resolvers 7.0.9` (3 dòng, đúng BR-38); app khai `zod` ở `WP-47` khi bắt đầu import schema |
| Schema mẫu cho story/test `WP-46` | **`packages/ui`** | khai **inline** trong `*.stories.tsx`/`*.test.tsx` của pattern (story/test được chứa chuỗi Việt — 06 §3.1); **không** export, **không** là schema nghiệp vụ |

**Hệ quả cho `U46-2b`:** gói **chỉ nhận `schema` qua props**, không biết đường dẫn tệp schema, không import `@/lib/schemas` (§5.1 hàng 10).
`Form` gắn `zodResolver(schema)`; nếu caller truyền `form` (Wizard — 06 BR-28) thì resolver do app cấu hình trong `useForm`. Một schema
được dùng **hai lần** (client + server) bằng **cùng import** — không có bản sao thứ hai (rủi ro R17 §14.8).

### 14.2 RHF ở đâu — gói T2 dùng trực tiếp, ô nhập vẫn controlled

**Chốt (a): `packages/ui` T2 dùng `react-hook-form` trực tiếp**, không phải pattern thuần controlled.

- `Form` bọc `FormProvider` + `<form noValidate onSubmit={handleSubmit(onValid, onInvalid)}>`; `FormItem` dùng `useController({ control, name })`
  rồi render-prop `field` xuống control — đúng API 06 §3.2.2/§6.1. `Form`/`FormItem` bắt đầu `"use client"` (hook) — §5.2.
- **Vì sao (a), không (b) pattern chỉ controlled:** (b) buộc **mỗi** form app tự map `ControllerRenderProps` (`ref`, `onBlur`, `aria-invalid`,
  `aria-describedby`, `id`) và tự nối `formState.errors` — chính là phần dễ sai a11y/lỗi server nhất, lặp ở `WP-47…WP-50`; RHF là **lib
  headless** cùng loại TanStack đã được phép ở §3.2, không kéo UI/không đọc URL/không gọi API. 06 §6.1 đã chốt chữ ký `form`/`control`.
- **Ranh giới trong gói:** chỉ module `patterns/Form/**` import RHF/`@hookform/resolvers/zod`; `MoneyInput`/`QuantityInput`/`Input`… vẫn
  **controlled** (`value`/`onValueChange`), không import RHF ⇒ dùng được ngoài form (POS, `EditableGrid`).
- **Pattern KHÔNG được** (đúng §5.1 #3/#4 + 06 §6.6): gọi API/`fetch`; đọc URL (`searchParams`/`nuqs`/`next/navigation`); đặt server action
  hay `"use server"`; nhãn nghiệp vụ cứng (nhận `labels` — `D-353`); import `@/lib/schemas`, `@ecommerce/api-client`, `next-intl`; tự
  quyết `mode`/`reValidateMode` ngoài mặc định 06 §3.2.1 (`onSubmit`/`onChange`).
- **Test:** Vitest `environment: "jsdom"` + Testing Library/user-event + `jest-axe` (sáng/tối) — §4.5; `U46-3` chạy axe.
- **Bundle:** `import { Form }` kéo RHF + resolver (~10–14 KB ước lượng `D-329`) **chỉ vào route có form**. Barrel hiện là named export theo
  module (`packages/ui/src/index.ts:1-20`) + `sideEffects: ["**/*.css"]` (`packages/ui/package.json:6-8`) ⇒ phải kiểm tree-shake ở `WP-47`.
  Nếu đo thấy barrel kéo RHF vào route không dùng form: bật `experimental.optimizePackageImports: ["@ecommerce/ui"]` trong
  `apps/admin-web/next.config.ts` (cạnh `transpilePackages: ["@ecommerce/ui"]` ở `:11`) — **chỉ đổi cấu hình**, 1 dòng, lùi bằng xoá dòng.
  **Không** mở subpath export `@ecommerce/ui/forms` ở `WP-46` (bề mặt công khai mới ⇒ cần `D-xx`).

### 14.3 Hợp đồng server action — state submit đi qua đâu

**Kiểu kết quả (app định nghĩa, gói chỉ đọc qua props):**

```ts
// app (T3) — hợp đồng server action; KHÔNG đặt trong packages/ui vì có "use server"/HTTP
type FormActionResult =
  | { ok: true }
  | {
      ok: false;
      fieldErrors?: Record<string, string>; // khoá = `name` của FormItem (vd "unitPrice", "lines.0.quantity")
      message?: string;                     // lỗi chung, KHÔNG thuộc field
      code?: string | null;                 // mã ổn định để tra cứu (eCommerce:…)
    };
```

**Luồng một chiều (client → action → field):**

1. App client wrapper giữ `useForm({ resolver: zodResolver(schema), mode: "onSubmit", reValidateMode: "onChange" })` (hoặc `Form` tự tạo từ
   `schema` + `defaultValues`). Giá trị **đang gõ** ở client; **không** có bản sao state ở gói.
2. Client validate **cùng schema**; fail ⇒ focus ô đầu (06 BR-08), **không** gọi server (fail-fast UX, không phải hàng rào an ninh).
3. `onValid(values)` → app chuyển giá trị sang body API (`MoneyInput` raw `string` → số/chuỗi thập phân theo hợp đồng API; ngày theo
   `D-347`; **không** gửi chuỗi có dấu nhóm) rồi `await action(body)`.
4. Server action (`"use server"`, đặt trong `apps/admin-web/app/**` — từ `WP-47`) `schema.safeParse` **lại**; fail ⇒ trả
   `{ ok:false, fieldErrors }` từ `issues[].path.join(".")`, **không** ghi; pass ⇒ gọi BFF/API server-side (`lib/api.ts:32-49`) và map lỗi
   bằng adapter §14.4.
5. Client nhận kết quả: mỗi `fieldErrors[name]` ⇒ `applyFieldErrors(form, …)` = `form.setError(name, { type:"server", message })`;
   `message`/`code` (không thuộc field) ⇒ `FormErrorSummary` + `useApiErrorToast`; **không** đưa lỗi field vào Toast (06 §3.2.1);
   focus ô lỗi đầu (BR-08). Khoá không khớp `name` ⇒ `formErrors` + tóm tắt, **không** nuốt (A6).
6. Thành công ⇒ app điều hướng/`router.refresh()`/đóng hộp; form reset theo màn. `isSubmitting` chặn gửi lặp (06 BR-10); hàng rào ghi
   cuối vẫn là idempotency của API (D4) — form **không** tự chế idempotency key.
7. Action **không ném** exception cho lỗi validate/nghiệp vụ dự kiến (trả `ok:false`); chỉ ném lỗi hạ tầng. Thiếu dữ liệu mà vẫn báo
   thành công = fail-closed bị phá (A6).

**Hiện trạng (đo 01/12/2026):** chưa có server action nào **gọi API ghi** (`fetch`/BFF/server action ghi dữ liệu nghiệp vụ). Ba server action
đang có đều không ghi dữ liệu nghiệp vụ: `app/login/page.tsx:16-35` (đăng nhập; form ở `:60`), `components/shell/Topbar.tsx:19-24`
(`signOut`, `"use server"` ở `:21`), `lib/theme-actions.ts:1` (`setDensityAction`/`setThemeAction` — cookie + `revalidatePath`).
Các form nghiệp vụ đang `useState` + `fetch` tới BFF proxy: `components/customer/CareForm.tsx:22-64` (`:45`), `SegmentForm.tsx:28-69`
(`:50`), `promotion/PromotionForm.tsx:24-93` (`:69`), `inventory/BillForm.tsx:69,217,232`, `notification/TemplateForm.tsx:22,49,56`,
`notification/TemplateVersionEditor.tsx:39,97,104,131,141`. `WP-46` **không** chuyển các tệp này (BR-34); hợp đồng trên là đích của
`WP-47`, đổi theo **từng màn** — màn chưa chuyển giữ nguyên `fetch` + `docLoiApi`.

### 14.4 Adapter lỗi field — `UI-46-AQ3`

**Chữ ký phần thuần (gói):**

```ts
// packages/ui/src/lib/api-failure.ts — THUẦN: không fetch, không @/, không schema.d.ts
type UiApiFailure = {
  status: number;
  code: string | null;
  message: string;                      // lỗi chung (không thuộc field)
  fieldErrors: Record<string, string>;  // khoá đã chuẩn hoá (point/camel)
  formErrors: string[];                 // không khớp field nào — KHÔNG nuốt
};
function normalizeApiFailure(body: unknown, status: number): UiApiFailure;
function applyFieldErrors<T>(
  form: UseFormReturn<T>,
  failure: UiApiFailure,
  options?: { fieldMap?: Record<string, string> }, // vd { Code: "code" }
): void;
```

| Phần | Ở đâu | Được làm | **Không** |
|---|---|---|---|
| Chuẩn hoá **thuần** (không HTTP) | **`packages/ui/src/lib/api-failure.ts`** | `normalizeApiFailure(body, status): UiApiFailure`; `applyFieldErrors(form, failure, { fieldMap? })`; chuẩn hoá khoá field (`Lines[0].Quantity` → `lines.0.quantity`), Pascal→camel từng đoạn | `fetch`, đọc `Response`, `@/`, `schema.d.ts`, `next-intl` |
| Nối HTTP / server action | **`apps/admin-web/lib/api-error.ts:64`** (`docLoiApi`) + `lib/api.ts:32-49` + wrapper client hiện có | đọc body (kể cả text) → gọi hàm thuần → trả `{ fieldErrors, message, code }` | tự viết **parser thứ hai**; đổi 48 bên gọi trong `WP-46` (đo: `docLoiApi` có 48 caller) |
| BE | **0 đổi trong `WP-46`** | — | nhận Host đã trả `problem+json` khi chưa có |

**Thứ tự đọc (chép đúng 06 §3.2.4, không trộn):** (1) `body.details` **mảng** `{field,message}` → field; (2) `body.error.validationErrors[].members[i]`
→ field; (3) `body.errors` object → field; (4) `body.error.message`/`body.message`/`body.title`/`body.error.details` → `message` chung;
(5) không khớp → `formErrors` (hiện trong tóm tắt, **không** nuốt). `code` lấy `body.error.code` rồi `body.code`.

**Hiện trạng thật (không nhận sai):** `api-error.ts:13-26` khai envelope ABP `{error:{code,message,details,validationErrors:[{message,members}]}}`;
`:43-46` **gộp** `validationErrors[].message` và **bỏ `members`** ⇒ chưa gắn được lỗi field. `problem+json details[].field` của
`04-web-admin-nextjs.md` §7 là **hợp đồng đích**, chưa phải dữ liệu đang chạy. Vì vậy `WP-46` dựng **hàm thuần + test fixture cả 3 envelope** trong `packages/ui`;
**không** sửa `docLoiApi` (48 bên gọi) và **không** đổi BE. Ở `WP-47`, khi chuyển form: `docLoiApi` **uỷ thác** cho `normalizeApiFailure`
(hoặc trả thêm `fieldErrors`) — **một nguồn**, không giữ hai parser.

**Đường lùi khi BE chuyển sang `problem+json`:** nhánh (1) đã ưu tiên sẵn; nếu BE đổi tên khoá `details`/`field`, sửa **một** hàm trong gói +
fixture, không đổi component/API; nhánh ABP/ASP.NET tự thành no-op khi body không còn trường đó. Không cần cờ tính năng vì quyết định theo
**body**, không theo môi trường. Bảo mật: không hiện `detail`/`traceId`/stack; message API hiện nguyên văn, `code` cỡ nhỏ để tra cứu.

### 14.5 `ImportWizard` parse ở đâu — `UI-46-AQ4`

**Chốt (a): parse/validate do app/BFF/BE cấp; gói chỉ trình bày.** `parseFile`, `validateRows`, `onCommit`, `downloadTemplate`,
`downloadErrors` là **callback qua props** (06 §6.4). Gói đọc `file.name`/`size`/`type` để hiển thị, **không** đọc/parse nội dung tệp,
không ghi DB, không tự sinh CSV lỗi (06 §3.5.3 cuối).

- (b) thêm `papaparse`/`xlsx` vào gói: **không làm ở `WP-46`** — cần `D-xx` riêng + đo gzip + đường lùi + rủi ro bundle, và sẽ phá
  BR-38 ("`git diff packages/ui/package.json` chỉ thêm đúng 3 dòng"). Parser đặt **sau** biên BFF/BE cũng đúng `rec-003` all-or-nothing.
- (c) parse hoàn toàn ở BE là **biến thể của (a)**: app gửi `File` lên BFF, `parseFile` trả shape đã parse; gói **0 đổi**.
- All-or-nothing do caller quyết (`allOrNothing` mặc định `true`); gói chỉ **disable** `Tiếp` khi còn lỗi dòng.
- `FileUpload.upload` cũng là callback app cấp (06 §6.4); gói **không** mang uploader (D-329 không có gói upload).

### 14.6 Ngân sách bundle — ràng buộc `D-361`

| Gói | Bản | Gzip ước lượng (`D-329`) | Vào chunk nào |
|---|---|---|---|
| `react-hook-form` | `7.92.0` | ~9–12 KB | route import `Form`/`FormItem` |
| `zod` | `4.6.7` | ~13–15 KB | route import `Form` (qua resolver/schema) hoặc import schema app (`WP-47`) |
| `@hookform/resolvers` | `7.0.9` | ~1–2 KB | route import `Form` |
| **Tổng** | — | **~23–29 KB** | **chỉ route có form**, không vào layout/chunk dùng chung |

- **Đơn vị đo của `D-361` (không đổi):** ngưỡng **204 800 byte**/route danh sách; `Do` = tổng byte **gzip mức 9** của **mọi** tệp `.js`
  thuộc "First Load JS" (chunk route + layout tổ tiên + chunk dùng chung, đọc `app-build-manifest.json` + `build-manifest.json`), không
  lấy riêng cột `Size`; CI Linux fail-closed, Windows bỏ qua có cảnh báo. 5 route danh sách đã đo **261–265 KB** là **nợ có chủ `WP-47`**.
- **`WP-46` không đổi route nào** (BR-34/BR-35) ⇒ baseline `D-361` **không được xấu đi**; 23–29 KB chỉ xuất hiện từ `WP-47` ở route
  **có form** (`/new`, `/sua/[id]` nằm ngoài danh sách 9 khoá của cổng) — route danh sách **không** import form kit.
- **Cách giữ:** (1) named export theo module + `sideEffects` chỉ CSS; (2) không re-export `ImportWizard`/`TemplateEditor` từ module bị
  list dùng; (3) không thêm parser/date/rich-text (14.5, 06 §6.6); (4) đo: `pnpm --filter @ecommerce/admin-web build` +
  `tools/kiem-ngan-sach-bundle.ps1` (`D-361`) **không xấu đi**; (5) Storybook: chunk `ImportWizard`/`TemplateEditor` chỉ tải ở story của
  chúng (cùng cách đo §13.5 #2).
- Vượt ngưỡng mà không có `D-xx` ⇒ **đỏ** (`ui-pipeline` D8). Nới ngưỡng/nới `NganSachByte` phải có `D-xx` (`D-361`).
- Đường lùi: xoá dòng `optimizePackageImports` (§14.2) hoặc gỡ `Form` khỏi route vi phạm — **không** đổi hợp đồng component.

### 14.7 Phụ thuộc & đường lùi

| Gói | Bản | Nguồn | Khai ở | Dùng ở | Đường lùi |
|---|---|---|---|---|---|
| `react-hook-form` | **`7.92.0`** | `D-329` | `packages/ui/package.json` (`U46-2`) | `patterns/Form/**` | bỏ `Form`/`FormItem`, app quay lại `useState` + controlled (hiện trạng `CareForm.tsx:22-64`) |
| `zod` | **`4.6.7`** | `D-329` | `packages/ui/package.json` (`U46-2`); app khai ở `WP-47` khi có `lib/schemas/**` | schema app + `Form` (kiểu/resolver) | validate tay từng form (như hiện trạng) |
| `@hookform/resolvers` | **`7.0.9`** | `D-329` | `packages/ui/package.json` (`U46-2`) | `Form` | `schema.safeParse` trong `onSubmit` — không cần resolver |

- **Điều kiện trước `pnpm add` (`U46-2`):** ORCH chạy `npm view <pkg> version` **một lần** xác nhận `7.92.0`/`4.6.7`/`7.0.9` tồn tại và
  khớp peer `react 19.3.1` / `next 15.5.28`; lệch ⇒ `D-xx` (vai `arch` không chạy `npm view`). `D-329` ghi bản do ORCH tra 28/11/2026.
- **0 gói khác:** parser tệp, thư viện soạn thảo, kéo-thả, uploader, date library — **không** ở `WP-46` (06 §1.3/§6.6); mỗi nhu cầu mở
  `D-xx` riêng. `@tanstack/react-query` vẫn hoãn (`D-329` AQ6).
- **0 migration · 0 đổi schema DB · 0 đổi API.** Toàn bộ nằm trong `packages/ui` (WP-46) ⇒ bỏ = xoá tệp + 3 dòng `package.json` + hoàn
  `pnpm-lock.yaml`; app chưa import nên **không ai bị ảnh hưởng** cho tới `WP-47`. Mỗi WP revert theo nhánh xếp chồng (§11).

### 14.8 Rủi ro riêng (nối tiếp §11)

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| R17 | Schema client/server lệch (chép hai nơi) | client xanh, server trả lỗi field lạ; hoặc ngược | **một** tệp `lib/schemas/**` được cả hai import (14.1); server re-validate là hàng rào | gộp về một tệp; xoá bản sao |
| R18 | RHF/Zod lọt vào chunk trang danh sách | `First Load JS` route danh sách tăng sau `U46-2` | module hoá + đo build/`D-361`; `optimizePackageImports` nếu cần | xoá dòng cấu hình / bỏ import |
| R19 | Khoá lỗi server không khớp `name` RHF | lỗi hiện chung thay vì dưới ô | chuẩn hoá khoá + `fieldMap`; không khớp ⇒ `formErrors` (không nuốt) | thêm `fieldMap` theo màn |
| R20 | Host trả lỗi nghiệp vụ **HTTP 403** (không 400) | adapter chỉ xét 400 ⇒ mất `code` | đọc **body** bất kể status (như `docLoiApi` hiện tại); fixture 403 trong test | nhánh theo body, không theo status |
| R21 | Gửi lặp ghi hai lần (mạng chậm/bấm đúp) | 2 bản ghi | `isSubmitting` + idempotency API (D4) | khoá nút theo `formState`; không tự chế key |
| R22 | `package.json` gói thêm quá 3 dòng (parser/tiện ích) | BR-38 đỏ | review diff `packages/ui/package.json` | parser mở `D-xx` riêng (14.5) |

### 14.9 Lệch phát hiện trong `06-form-trang-thai.md` — chuyển `ux`/ORCH, **arch không sửa `06`**

| # | Chỗ | Vấn đề (lúc phát hiện) | Đề nghị | Trạng thái |
|---|---|---|---|---|
| 1 | 06 §1.4 BR-37 (`:307`) vs §6.1 (`:929-930`) | BR-37 ghi "Bắt buộc ở kiểu TS … `Form["schema"]`", nhưng §6.1 nói **một trong** `form`/`schema` — không thể vừa "một trong" vừa "schema bắt buộc" | `arch` đọc là **union có phân biệt**: `form` **hoặc** (`schema` + `defaultValues`); ca type-âm là `<Form />` **thiếu cả hai**. `ux`/ORCH sửa câu BR-37 cho khớp | **Đã đóng** (`ux` vá N149, docrev vòng 1 — BR-37 đã theo union) |
| 2 | 06 §3.2.2 (`:414-415`) vs §6.1 (`:942`) | §3.2.2 nói `field` gồm thêm `id`, `aria-describedby`, `aria-invalid`; §6.1 gõ kiểu render-prop là `ControllerRenderProps` (không có 3 khoá đó) | `arch` chốt tên `FormItemField = ControllerRenderProps & { id; "aria-describedby"; "aria-invalid" }` dùng ở cả hai; `ux` ghi tên kiểu vào §6.1 | **Đã đóng** (`ux` vá N149 — §6.1 đã có `FormItemField`) |
| 3 | 06 §1.4 BR-34 (`:299-301`) | Câu mở "WP-46 chỉ thêm tệp trong `packages/ui`" nhưng danh sách cấm **không** nhắc `apps/admin-web/lib/**` ⇒ dễ lách bằng cách sửa `docLoiApi` trong `WP-46` | `arch` đọc BR-34 là **0 tệp `apps/admin-web` (gồm `lib/**`)**; việc sửa `docLoiApi` thuộc `WP-47` (§14.4). `ux`/ORCH thêm `lib/**` vào câu cho rõ | **Đã đóng** (`ux` vá N149 — BR-34 đã ghi `apps/admin-web/lib/**`) |

`#1–#3` **đã đóng** trong bản vá `ux` (N149, docrev vòng 1); giữ dòng để tra lịch sử — **không** áp lại. Vòng docrev 2 **không** cần báo lại.

Ghi chú: `UI-46-AQ1/AQ3/AQ4` **đã chốt ở §14.1/§14.4/§14.5**; `UI-46-AQ2` (dấu tiền `vi`) **không** thuộc `arch` — vẫn mở cho
`decider`/người (`D-347` Q1 giữ dấu chấm; đổi dấu phẩy ⇒ re-baseline mọi ảnh `vi` có tiền).

---

## §15. Luồng dữ liệu shell + thí điểm màn kho — `WP-47` (bổ sung N154)

> **Phạm vi.** [07-shell-thi-diem.md](07-shell-thi-diem.md) sở hữu **hình dạng + số đo + BR** của 8 thành phần shell và ánh xạ 6 màn kho
> (§1.2, §3.9, §6). Mục này chốt phần `arch` hay phải quyết để `fe` không quyết lại: **cái gì lên T2 `packages/ui` · cái gì ở lại app ·
> hợp đồng props/slot · luồng dữ liệu quyền/URL/state · phụ thuộc & ngân sách · đường lùi**. **Không** chốt bản ghim (thuộc `D-329`),
> **không** đổi số đo pixel/ảnh (thuộc `07` + biên bản `U47-n`), **không** viết code. Dẫn chứng là code **đang có**, đo 01/12/2026.
> Bối cảnh quyết định: `D-346` (gỡ dải công tắc khỏi Topbar, dời theme/mật độ sang menu người dùng ở `WP-47`; ngôn ngữ **chỉ** ở
> Storybook toolbar) · `D-344` (theme tối **chỉ** `packages/ui`; app phát `light` tới `WP-51`) · `D-329` (0 gói mới ngoài ghim;
> `cmdk 1.1.1`/`radix-ui 1.8.1`/`@phosphor-icons/react 2.1.10`) · `D-361` (ngân sách bundle theo `NganSachByte`).

### 15.1 Ranh giới shell — 8 thành phần: lên T2 hay ở lại app

Tiếp đúng §3.3 (hàng `Sidebar`/`Topbar`): **khung trình bày** lên T2; **phần nối dữ liệu** ở lại app. Hiện `packages/ui/src/patterns/**`
**chưa có** thành phần shell nào (đo 01/12/2026: `AppShell`/`Topbar`/`Sidebar`/`CommandPalette`/`BusinessSwitcher`/`UserMenu`/
`PermissionGate` đều không tồn tại) — đây là lần dựng đầu.

| # | Thành phần | Nơi đặt (`U47-2`) | Vì sao / bên gọi thật |
|---|---|---|---|
| 1 | `AppShell` (slot `topbar`/`sidebar`/`children`, skip-link, `<main id>`) | **T2** `packages/ui/src/patterns/AppShell` — **RSC-safe** (thuần markup, 0 hook) | Duy nhất `app/[business]/layout.tsx:34-42` dựng khung; `07` §1.2 #1 ghi "server-safe" |
| 2 | `Topbar` 52px (brand · switcher · tìm kiếm · user menu) | **T2** `patterns/Topbar` — `"use client"` (render nút tìm kiếm + trigger menu, có `onClick`) | Bên gọi: layout (mọi route `[business]`); thay `components/shell/Topbar.tsx:8-31` |
| 3 | `BusinessSwitcher` | **T2** `patterns/BusinessSwitcher` — presentational, controlled | `Topbar` nhúng; dữ liệu DN do app cấp |
| 4 | `CommandPalette` (`cmdk` + `Kbd`) | **T2** `patterns/CommandPalette` — `"use client"` | `cmdk 1.1.1` đã là dependency của gói (`packages/ui/package.json`) |
| 5 | `UserMenu` (mật độ · theme · ngôn ngữ · đăng xuất) | **T2** `patterns/UserMenu` — `"use client"` | Thay dải `ThemeDensityControls` đã gỡ khỏi Topbar (`D-346`) |
| 6 | `Sidebar` 2 cấp 256/64 + `Accordion`/`Collapsible` + `Tooltip` | **T2** `patterns/Sidebar` — `"use client"` (state gấp/mở) | Thay `components/shell/Sidebar.tsx:11-104`; nhận `groups` **đã lọc quyền** |
| 7 | `Can` (`PermissionGate`) | **T2** `patterns/PermissionGate` — **thuần, RSC-safe** | 7 chỗ P-14 là **trang server**; nếu `"use client"` sẽ kéo JS vào 7 route không cần |
| 8 | Skip-link (A-18) | **trong** `patterns/AppShell` (không thư mục riêng) | Chỉ `<a href="#main">` + `<main id tabIndex={-1}>`; 0 JS |

**Ở LẠI `apps/admin-web` (T3) — tuyệt đối không bê lên gói:**

| Phần nối dữ liệu | `file:dòng` hiện tại | Vì sao ở lại |
|---|---|---|
| Guard `auth()` + `redirect('/login')` | `app/[business]/layout.tsx:19-24` | Server-only, BFF/token (`nextjs-admin-rules` A1–A2; §5.1 #9) |
| `getGrantedPermissions` + lọc `MENU` + ẩn nhóm rỗng | `app/[business]/layout.tsx:26-32`; `lib/api.ts:61-69` | Gọi API; gói **không** biết quyền (§5.1 #3/#4) |
| `MENU` (8 nhóm / 20 mục) + `MENU_PERMISSIONS` | `lib/menu.ts:27-124`, `:126-135` | Dữ liệu nghiệp vụ + chuỗi khoá; gói 0 chuỗi (BR-02) |
| `signOut` + form `"use server"` | `lib/auth.ts:37`; `components/shell/Topbar.tsx:19-28` | Server action không sống trong gói (§5.2) |
| `getThemeState` (cookie `nh-theme`/`nh-density`) | `lib/theme.ts:16-21`; dùng ở `app/layout.tsx:39,44` | Đọc cookie ⇒ server/RSC; gói không đọc cookie |
| `setDensityAction`/`setThemeAction` | `lib/theme-actions.ts:14-22`, `:30-38` | `"use server"` + `revalidatePath` (`D-346` yêu cầu **giữ** tệp này) |
| `next/link` + `usePathname` (tính `active`) | `components/shell/Sidebar.tsx:6-7,13,76-88` | URL/định tuyến thuộc app (§13.1, §5.1 #3/#4) |
| `next-intl` labels (`shell.*`, `menu.*`) | `Sidebar.tsx:14-15`; `Topbar.tsx:5` | Gói 0 `next-intl`/0 chuỗi (§6.4.5, `D-353`) |
| Icon Phosphor (`iconKey` → node 20px) | `apps/admin-web/package.json:18`; **không** có trong `packages/ui/package.json` | Gói nhận `ReactNode`; `@phosphor-icons/react` ở app là đủ, **không** thêm vào gói |
| Nguồn danh sách doanh nghiệp | **không có** trong `apps/admin-web/lib/**` và **không** có app service tenant (đo 01/12/2026) | `BusinessSwitcher` chỉ nhận `businesses` qua props — xem §15.6 #2 |

**Điểm ghép (composition point).** `app/[business]/layout.tsx` (server) **không** tự truyền callback xuống gói. Nó dựng **một** client
wrapper ở app (đề xuất `apps/admin-web/components/shell/ShellChrome.tsx`, `"use client"`) giữ state `paletteOpen` + `usePathname()`,
rồi render các pattern T2. Dữ liệu server (menu đã lọc, `granted`, `userName`, `theme`/`density`, labels đã dịch) đi vào wrapper bằng
props **serializable**; `logoutSlot` đi vào dưới dạng `ReactNode` (element `<form action={serverAction}>`) — React cho phép truyền
element server-rendered as prop qua biên RSC → client. Đây là biến thể của mẫu §13.1 (server → client wrapper → pattern).

### 15.2 Hợp đồng props + luồng dữ liệu

**Luồng một chiều (quyền · URL · state):**

```
(1) Server                              (2) app client wrapper         (3) gói T2
┌────────────────────────────┐          ┌───────────────────────┐     ┌───────────────────┐
│ layout: auth() → redirect   │  props   │ ShellChrome           │ ──► │ AppShell (slot)   │
│ getGrantedPermissions       │─────────►│  paletteOpen, pathname│     │ Topbar/Sidebar/…  │
│ MENU → lọc quyền → groups   │  +slot   │  labels (next-intl)   │ ◄── │ sự kiện onSelect… │
│ getThemeState (cookie)      │  (RN)    │                       │     └───────────────────┘
└────────────────────────────┘          └───────────────────────┘
   server actions: signOut · setDensityAction · setThemeAction  ◄── callback (app gọi, gói không gọi)
```

| Hợp đồng | Props (chốt ở `arch`; 07 §6 là căn cứ) | Luật |
|---|---|---|
| `AppShell` | `topbar`, `sidebar`, `children`, `skipLink{label, href?}`, `mainId="main"`, `asideLabel?` | Skip-link là **phần tử tabbable đầu tiên**; `<main id={mainId} tabIndex={-1}>`; **0** provider theme/density, **0** fetch |
| `Topbar` | `brand?`, `businessSwitcher?`, `search{label, hotkey?, shortcut?, onOpen}?`, `userMenu?`, `labels` | 52px; **không** `ThemeDensityControls` (`D-346`); `Kbd keys` cho tổ hợp; 0 `next-intl` |
| `Sidebar` | `groups` (đã lọc + ẩn nhóm rỗng), `collapsed?`/`defaultCollapsed?`/`onCollapsedChange?`, `collapsedStorageKey?`, `storage?: UiStorage`, `renderLink?`, `labels{expand, collapse, nav, empty}` | **0** `usePathname`/`next/link`; `active` do app tính; group/ item label + `icon` là `ReactNode`; `enabled:false` render `span` + `note`, **không** thành link |
| `CommandPalette` | `open`/`onOpenChange`, `groups` (app lọc quyền), `onSelect(id)`, `hotkey?` (mặc định `["Ctrl","K"]`), `labels{title, placeholder, empty, hint?}` | Controlled; app giữ `id → href`; listener **chỉ** `Ctrl/Cmd+K`; `Dialog` (`title` + `labels.close`) ⇒ focus trap + trả focus (Radix) |
| `BusinessSwitcher` | `businesses{id,name}[]`, `currentId`, `onSwitch(id)`, `labels{label, aria, current?}` | `length === 1` ⇒ **nhãn tĩnh**, không nút mở; **0** tải danh sách |
| `UserMenu` | `name?`, `avatarText?`, `density`, `onDensityChange`, `theme`, `themeEnabled`, `onThemeChange?`, `languageSlot?`, `logoutSlot` (bắt buộc), `labels` | Mật độ gọi `setDensityAction` ở app; theme **disabled** khi `themeEnabled=false`; `languageSlot` **không render** mặc định; `signOut` ở app |
| `Can` | `permission`, `granted: ReadonlySet<string> \| string[]`, `fallback?` | **Fail-closed** khi thiếu/không chứa quyền; **thuần** (0 hook); ẩn ≠ kiểm quyền — server vẫn `[Authorize]`/guard route (F9) |

**Chi tiết `arch` chốt thêm (ngoài 07 §6):**

- **Nhớ thu gọn Sidebar dùng đúng adapter §13.3.** `storage?: UiStorage` đã có kiểu ở `packages/ui/src/lib/storage.ts:7` và export ở
  `index.ts:233`; `DataTable` đã dùng cùng cơ chế (`DataTable.tsx:25,182`). Áp **cùng** luật: `collapsed` controlled **thắng** storage;
  SSR render **mở** (256px), `useEffect` đọc storage **sau mount**; `setItem` ném/không có storage ⇒ bỏ qua, **không** chặn toggle.
  Khoá do app cấp `nh:shell:collapsed:v1:<business>` (07 §3.6) — thiếu `business` ⇒ hai DN chung trình duyệt thấy trạng thái của nhau.
- **`renderLink` phải nhận đủ props.** Chữ ký `renderLink(item, props)` với `props` chứa `href`, `className`, `style`, `title`,
  `aria-current` (khi active), `onClick`; mặc định render `<a {...props}>`. App truyền `next/link` để giữ điều hướng client. Gói **không**
  import `next/link` (BR-02). `Sidebar` **không** tự biết URL — `active` do app tính từ `usePathname()` (hiện `Sidebar.tsx:13,53`).
- **`Can` nhận `ReadonlySet`.** `getGrantedPermissions` trả `Set<string>` (`lib/api.ts:68`) ⇒ gán trực tiếp được. Mỗi trang P-14 vẫn
  gọi `getGrantedPermissions` **một lần** với đúng bộ quyền của trang đó rồi truyền `granted`; **không** dùng lại `granted` của layout
  (layout chỉ hỏi `MENU_PERMISSIONS`). Thiếu prop ⇒ `tsc` đỏ; runtime thiếu ⇒ fail-closed (hiện `fallback`/`null`).
- **`CommandPalette` không đè bàn phím nghiệp vụ.** Listener toàn cục chỉ nhận `Ctrl/Cmd+K` (`event.key.toLowerCase() === "k"` +
  modifier), `preventDefault()` **chỉ** cho tổ hợp đó, và **bỏ qua** khi `event.defaultPrevented`. POS chỉ bắt `F1/F3/F4/F6/F8/F9/F10`
  bằng `window keydown` (`components/pos/PosTerminal.tsx:547-585`) ⇒ **không** giao nhau; không được bắt `F*`/`Enter`/`Esc` khi palette đóng.
- **Mật độ đi qua server action app.** `onDensityChange={(d) => startTransition(() => void setDensityAction(d))}` — **cùng** cách
  `ThemeDensityControls.tsx:23-28` đang làm; `setDensityAction` đã `revalidatePath("/", "layout")` ⇒ `data-density` trên `<html>` đổi.
  Giữ `setThemeAction` sẵn cho `WP-51`; `themeEnabled` lấy từ `DARK_THEME_ENABLED` (`packages/ui/src/lib/theme.ts:17`) hoặc cờ app.
- **Nhãn bắt buộc, 0 chuỗi trong gói.** Mọi bề mặt có chữ nhận `labels` (`D-353`); app dịch `shell.*`/`menu.*` (khoá ở 07 §5.1, giá
  trị `vi` đang hiện giữ **nguyên văn**). Gói **0** `next-intl`, **0** `next/navigation`/`next/headers`, **0** tiếng Việt ngoài
  comment/story/test (BR-02, §6.4.5).
- **`DropdownMenu` chưa có `menuitemradio`.** `DropdownMenu` T1 hiện chỉ có item/checkbox/label/separator
  (`packages/ui/src/primitives/DropdownMenu/DropdownMenu.tsx:14-51`), trong khi 07 §6.3/§6.5 yêu cầu `menuitemradio` cho switcher +
  mật độ/theme. Hợp đồng `arch` chốt: pattern **phải** render `role="menuitemradio"` (`aria-checked`) — cần **thêm** một biến thể
  `RadioItem` **additive** vào primitive (xem §15.4/§15.6 #3), **không** hạ xuống checkbox (`menuitemcheckbox` sai ngữ nghĩa chọn-một).

### 15.3 Ánh xạ 6 màn kho → pattern (giữ selector/URL)

Theo 07 §3.9 và §9.1/§9.2 của tệp này: **URL/tham số thuộc app**, pattern **controlled**, app nối URL. Tất cả pattern đích **đã có**
trong `packages/ui/src/patterns/**` — `WP-47` không dựng pattern mới ngoài 7 shell ở §15.1.

| # | Route (giữ nguyên) | Thân màn hiện tại | Pattern đích (đã có) | Tham số **giữ** |
|---|---|---|---|---|
| 1 | `/{business}/inventory/bill` | `app/[business]/inventory/bill/page.tsx:46-64` + `BillTable` | `PageHeader` + `PageTabs` + `FilterBar`(+`savedFilters`) + `DataTable` + `BulkActionBar` + `ColumnChooser` + `ExportButton` + `Pagination` | `direction, mode, status, warehouseId, from, to, page` |
| 2 | `.../bill/new` | `new/page.tsx:48` → `BillForm` (`components/inventory/BillForm.tsx:69`) | `Form` + `FormItem` + `MoneyInput`/`QuantityInput` + `EditableGrid` + `DetailLayout` + `ErrorState`/`Toast`; `ProductPicker` **giữ T3**, ruột dùng `Combobox` | `?kind=` |
| 3 | `.../bill/[id]` | `[id]/page.tsx:27` + `BalancesTable`/`BillActions` | `Breadcrumb` + `PageHeader` + `DetailLayout` + `DescriptionList` + `DataTable` + `Badge` + `Alert`; `BillActions` **giữ T3** | (không query) |
| 4 | `.../bill/print` | `print/page.tsx:33` (`PrintBillsPage`) | `Card` **không bóng** (hoặc giữ `div.nh-card`) + `PrintButton`; **không** `PrintPreview` | `?ids=a,b` |
| 5 | `.../product/inventory` | `product/inventory/page.tsx:27-42` + `BalancesTable` | `PageHeader` + `FilterBar` + `DataTable` + `Pagination` | `sku, warehouseId, page` |
| 6 | `.../report/inventory` | `report/inventory/page.tsx:23-40` + `ExportCsvButton` | `PageHeader` + `StatCard`×4 + `DataTable`×2 + `ExportButton` + `FilterBar` (ngày) | `?ngay=` |

- **Giữ selector/URL (§9.1, `07` §4.6).** Không đổi `href`/tên tham số; chỉ **thêm** `data-testid` (`bill-list`, `bill-form`, `bill-detail`,
  `bill-print`, `stock-balances`). Được thêm `data-testid`, **cấm** bỏ selector đang có — buộc đổi ⇒ dừng, báo ORCH.
- **`Table`/`DataTable` thay `.nh-*`; `Card` thay `.nh-card` — trừ bản in.** Bản in giữ `div` không bóng để 0 px (07 §3.9/BR-21;
  `globals.css:108-130` giữ nguyên).
- **`report/inventory` `daCoDuLieu=false` ⇒ "—"** (empty), **không** `0`, **không** error — màn vẫn dùng `report.ts` hiện có.
- **`ProductPicker` ở lại T3** (gọi API `products?q=` ở client, `ProductPicker.tsx:24-66`): chỉ phần **hộp thoại/kết quả** dùng `Combobox` T1;
  gói **0** fetch. `BillForm` vẫn giữ idempotency/`docLoiApi` ở app (§14.2–§14.4, `docLoiApi` chuyển uỷ thác ở `WP-47`).

### 15.4 Phụ thuộc & đường lùi

| Gói | Bản | Đã có? | Dùng ở | Đường lùi |
|---|---|---|---|---|
| `cmdk` | `1.1.1` | **có** — dependency `packages/ui/package.json`; `D-329` ghim | `CommandPalette` | vẫn dùng được `ProductPicker`/`Combobox`; tắt palette = không render pattern |
| `radix-ui` | `1.8.1` | **có** | `Dialog`, `DropdownMenu`, `Accordion`/`Collapsible`, `Tooltip`, `Avatar` (đã export `index.ts:68,83,86-104,191-204`) | primitive đã sống nhiều WP |
| `@phosphor-icons/react` | `2.1.10` theo `D-329`; app khai `^2.1.7` (`apps/admin-web/package.json:18`) | **ở app**, **không** ở gói | icon menu/topbar (app truyền `ReactNode`) | bỏ icon ⇒ chấm tròn + tooltip (07 §3.6) |
| `next-intl` | `4.16.2` (`D-329`) | **ở app** | labels shell/menu | gói không import |

- **0 gói mới ở `WP-47`** (`D-329`, `UI-47-Q5` (a)). Không thêm gói vào `packages/ui/package.json`; `pnpm-lock.yaml` **không đổi**
  vì `cmdk`/`radix-ui` đã có.
- **Ngân sách `D-361` — `CommandPalette` nằm trong Topbar dùng chung.** Vì `Topbar` render trên **mọi** route `[business]`, `cmdk`
  (~7–9 KB gzip, ước lượng `D-329`) rơi vào **chunk layout dùng chung** ⇒ chạm **mọi** route, kể cả 5 route đang 261–265 KB (nợ có chủ
  `WP-47`). Quy tắc `arch`: thân palette **nạp động** (`React.lazy(() => import("./CommandPaletteBody"))` + `Suspense`), **không**
  re-export `CommandPaletteBody` từ `src/index.ts` (giống §13.5): `cmdk` chỉ request chunk khi người dùng **mở** palette lần đầu. Đo ở
  `U47-2`/`U47-4` bằng `pnpm --filter @ecommerce/admin-web build` + `pwsh -File tools/kiem-ngan-sach-bundle.ps1` (`D-361`); nếu số đo
  chứng minh import tĩnh vẫn ≤ `NganSachByte` đã đăng ký thì được bỏ `lazy` (1 dòng) — **cấm** nới `NganSachByte` mà không có `D-xx`.
  `inventory/bill` đã đo **110 KB** (`D-361`) ⇒ dưới 200 KB; route còn lại **không được xấu đi**.
- **Đường lùi tổng (0 migration · 0 đổi schema DB · 0 đổi API — `07` §1.3/BR-20).** Mỗi nhánh `WP-47` là một commit xếp chồng ⇒
  `git revert` theo hàng. Cụ thể:
  1. **Revert shell mới:** `components/shell/{Sidebar,Topbar}.tsx` **vẫn còn** và render được tới `WP-51`(`D-346` giữ
     `ThemeDensityControls.tsx`); layout quay về 2 slot cũ `layout.tsx:34-42`.
  2. **Tắt palette:** bỏ render `CommandPalette` (Topbar không có nút tìm kiếm) — 0 ảnh hưởng màn nghiệp vụ.
  3. **Bỏ nhớ thu gọn:** không truyền `collapsedStorageKey` ⇒ về `useState(false)` như `Sidebar.tsx:12`.
  4. **Switcher về nhãn tĩnh:** `businesses` 1 phần tử ⇒ render đúng cụm "Doanh nghiệp · {business}" hiện tại (`Topbar.tsx:12-15`).
  5. **Màn kho chưa chuyển:** vẫn dùng `BillTable`/`BalancesTable`/`.nh-*` — 0 bị ảnh hưởng vì `WP-47` chỉ đổi lớp trình bày.

### 15.5 Rủi ro riêng (nối §11)

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| R23 | Shell toàn cục đổi ⇒ **mọi** route `[business]` khác ảnh khung | ảnh route ngoài 6 màn đổi ở `<main>` | 07 §7.1 liệt kê 26 route **chỉ** khung; `<main>` 0 px; đo `qa` | revert shell (§15.4 #1) |
| R24 | Skip-link/focus order hỏng (thêm phần tử trước Topbar) | `Tab` đầu tiên không ra skip-link; `<main>` lệch 52px | Kiểm Playwright thứ tự tab; `<main>` bắt đầu đúng 52px (BR-03/BR-10) | gỡ skip-link khỏi `AppShell` (A-18 quay lại nợ) |
| R25 | `Ctrl+K` đè phím POS | POS mất `F1–F10` hoặc palette mở khi đang nhập | Listener chỉ `Ctrl/Cmd+K`, bỏ khi `defaultPrevented`; POS chỉ bắt `F*` (`PosTerminal.tsx:547-585`) | không mount listener khi route `pos/*` |
| R26 | Menu "nói dối" (mục không quyền/chưa làm thành link) | mục `enabled:false` bấm được; mục không quyền hiện ra | App lọc `MENU` trước (`layout.tsx:29-32`); pattern render `span`+`note` (`Sidebar.tsx:57-72`) | app lọc lại; bỏ pattern |
| R27 | Sidebar nhấp nháy bề rộng sau hydrate (đọc storage) | 1 khung hình 256px rồi 64px | Chấp nhận v1 như §13.3; đo ở `U47-4` | đọc cookie ở server truyền `collapsed` |
| R28 | `cmdk` lọt chunk layout ⇒ vượt ngân sách `D-361` | `First Load JS` mọi route tăng | Nạp động thân palette (§15.4); đo bằng `kiem-ngan-sach-bundle.ps1` | import tĩnh/bỏ palette |
| R29 | Pattern tái nhập `next/link`/`usePathname`/`next-intl` | BR-02 đỏ (`rg` ra kết quả) | App cấp `renderLink`+`labels`+`active`; cổng BR-02 | chuyển phần đó về app (1 tệp) |
| R30 | `BusinessSwitcher` bịa danh sách DN | render DN không tồn tại; gọi API lạ | Chỉ nhận `businesses` qua props; chưa có nguồn ⇒ nhãn tĩnh (§15.6 #2) | render nhãn tĩnh |

### 15.6 Lệch phát hiện trong `07-shell-thi-diem.md` — chuyển `ux`/ORCH, **arch KHÔNG sửa `07`**

| # | Chỗ | Vấn đề (lúc phát hiện) | Đề nghị | Trạng thái |
|---|---|---|---|---|
| 1 | 07 §1.2 #5, §3.5, BR-06 vs `D-346` / §9.3 hàng 43 | Hàng `U47-1` và §3.5 nói menu người dùng có **ngôn ngữ**; `D-346` nói ngôn ngữ **chỉ** ở Storybook toolbar và `01` §9.3 ghi "không công tắc ngôn ngữ". 07 đã chừa `languageSlot?` **không render mặc định** + `UI-47-Q1` (a) | `ux`/ORCH chốt `UI-47-Q1` = (a): `WP-47` **không** render `languageSlot`, **không** thêm server action `NEXT_LOCALE`; giữ `D-346` | **Mở** (`UI-47-AQ2`) |
| 2 | 07 §6.3 `BusinessSwitcher` (`businesses[]`, `>1` ⇒ dropdown) | **Không có nguồn danh sách DN**: `apps/admin-web/lib/**` không có API/list; backend không có app service tenant (grep 01/12/2026); `business` chỉ đến từ URL | `WP-47` chỉ dựng **nhãn tĩnh** với `businesses=[{id: business, name: business}]`; nhiều DN cần `D-xx` + endpoint BE + FE — **ngoài** phạm vi. `ux` ghi rõ BR-04 là "nhánh tương lai" | **Mở** (`UI-47-AQ1`) |
| 3 | 07 §6.3/§6.5 yêu cầu `menuitemradio` vs `DropdownMenu` T1 | Primitive chỉ có `item`/`checkbox`/`label`/`separator` (`DropdownMenu.tsx:14-51`) — **không** có radio item; `CheckboxItem` là `menuitemcheckbox` (sai ngữ nghĩa chọn-một) | `fe` **thêm additive** `RadioItem`/`RadioGroup` vào `DropdownMenu` (Radix `RadioItem`) + story/test; `ux` thêm **1 dòng** vào `04-primitive.md` §6 (API `DropdownMenu`) ở `WP-48`/lần sửa kế | **Mở** (`UI-47-AQ3`) |
| 4 | 07 BR-03/BR-07 giữ hằng `52`/`256`/`64` px | `02-token.md` §3.6 **chưa có** `--topbar-h`/`--sidebar-w`; 07 tự ghi "giữ hằng hoặc bổ sung token ở WP sau" | `arch` chốt **giữ hằng bố cục** (ngoại lệ BR-14); **không** thêm token khi chưa có bên gọi thứ hai (§12 `UI-41-AQ3` tinh thần) | **Đóng** (arch chốt) |
| 5 | 07 §3.5 "giữ `ThemeDensityControls`" vs mật độ đã dời `UserMenu` | Sau `WP-47` tệp `ThemeDensityControls.tsx` **không còn ai mount**; `D-346` cấm xoá trước `WP-51` | ORCH ghi chú ở handover `U47-2`: tệp tồn tại **có chủ đích**; xoá ở `WP-51` cùng `.nh-*`. Không phải mâu thuẫn | **Đóng** (ghi chú) |
| 6 | 07 §1.2 #2 `Topbar` "trình bày" (không ghi client/server) | Topbar render nút tìm kiếm có `onOpen` + trigger menu ⇒ **phải** `"use client"`; nếu `ux` muốn RSC thì `search`/`userMenu` phải là slot `ReactNode` | `arch` chốt `Topbar` = `"use client"`, `AppShell`/`Can` = RSC-safe (§15.1); `ux` có thể thêm **1 chú thích** vào §6.2 ở lần sửa kế | **Đóng** (arch chốt) |
| 7 | 07 BR-16 "`inventory/bill` thuộc 9 khoá `D-361` … không vượt `NganSachByte` **đã đăng ký**" | `D-361` đo `inventory/bill` = **110 KB** < 200 KB ⇒ nằm trong `DanhSach` nhưng **không** có `DangKy`; chỉ 5 route 261–265 KB mới có `DangKy` | `arch` đọc BR-16 = ngưỡng chung 200 KB cho `inventory/bill`, `NganSachByte` riêng cho 5 route đã đăng ký; `ux`/ORCH có thể ghi rõ "khoá không-đăng-ký dùng `NguongByte`" | **Đóng** (arch đọc) |

`#4–#7` là **chốt của `arch`** (không cần `ux` sửa để dựng được); `#1–#3` cần `decider`/`ux` (xem `openQuestions`). Mục này **không**
sửa [07-shell-thi-diem.md](07-shell-thi-diem.md) — `arch` chỉ báo.

---

## §16. Biểu đồ + in + mẫu trang — `WP-49` (bổ sung N166)

> **Phạm vi.** [09-chuyen-dot-2.md](09-chuyen-dot-2.md) sở hữu **hình dạng + số đo + BR + danh sách ảnh** của 8 màn đợt 2
> (§1.2, §3, §6, §7). Mục này chốt phần `arch` phải quyết để `ds` (`U49-3`) và `fe` (`U49-2`) không quyết lại: **cái gì lên T2
> `packages/ui` · cái gì ở lại app · hợp đồng props · luồng RSC/in-không-JS · phụ thuộc & đường lùi**. **Không** lặp đặc tả thị
> giác, **không** đổi số đo pixel/ảnh (thuộc `09` + `qa`), **không** viết code. Dẫn chứng là code **đang có**, đo 02/12/2026.
> Hợp đồng đã chốt: `D-376` (0 gói mã vạch/QR, chỉ khe) · `D-377` (SVG thuần server-render + A-17) · `D-378` (in CSS
> `@media print`, không JS) · `D-379` (login/dashboard chỉ đổi lớp trình bày) · `D-380` (chỉ additive) · `D-381` (dashboard
> `null` sentinel ⇒ `ErrorState`, empty ≠ error) · `D-382` (`Chart` nhận `id?: string` additive cho `aria-describedby`).

### 16.1 Ranh giới gói — cái gì lên `patterns/**`, cái gì ở lại app

Tiếp đúng §3.2/§3.3 và §13.6. Đo 02/12/2026: `packages/ui/src/patterns/` **chưa có** `Chart/`, `PrintPreview/`, `PrintTemplate/`
(lệnh `ls packages/ui/src/patterns` chỉ ra các pattern của WP-44…47). `StatCard` ở `packages/ui/src/index.ts:347` và `ExportButton`
ở `packages/ui/src/index.ts:355` — **giữ nguyên**, không sửa (`D-380`).

| Thành phần | Nơi đặt | Loại | Bên gọi thật / vì sao |
|---|---|---|---|
| `Chart`, `RatioChart`, `Sparkline`, `ChartTable` | **T2** `packages/ui/src/patterns/Chart/` | **RSC-safe** (0 hook, 0 `"use client"` cho 4 tệp; `ChartTable` là **server**: gọi `formatValue` phía server rồi chỉ truyền **chuỗi** cho `Table` client — `D-377`, 09 §6.4) | `report/revenue` (`app/.../report/revenue/page.tsx:30`) + dashboard (`app/[business]/page.tsx:30-56`) + story mẫu trang. SVG thuần 0 KB JS client |
| `PrintPreview` | **T2** `patterns/PrintPreview/` | **RSC-safe**, 0 `useEffect`/`window` | 2 route in: `print/bill/[id]/page.tsx:22-44`, `inventory/bill/print/page.tsx:86-104` |
| `PrintTemplate` (+ `Header`/`Meta`/`Lines`/`Totals`/`Signatures`/`Note`/`Footer`) | **T2** `patterns/PrintTemplate/` | **RSC-safe**, 0 `useEffect`/`window` | cùng 2 route in |
| `StackedBarChart` | **ở lại** `apps/admin-web/components/report/StackedBarChart.tsx:26` — **adapter mỏng** trên `Chart` | T3 (app) | 2 bên gọi: `app/[business]/page.tsx:61` + `report/revenue/page.tsx`; giữ props cũ `{points, aMau, bMau}` để call site không đổi |
| `ExportCsvButton` | **ở lại** `apps/admin-web/components/report/ExportCsvButton.tsx:13` — **adapter mỏng** trên `ExportButton` | T3 (app, `"use client"`) | `buildCsv` + `Blob` + click DOM (`ExportCsvButton.tsx:24-36`) là việc trình duyệt/app; gói chỉ nhận `columns`/`rows`/`filename` |
| Hàm format (`money`/`int`/`qty`/`dateTime`) | **ở lại** `apps/admin-web/lib/format.ts:96,101,123` (re-export từ gói, §3.3) | app | `formatValue` đi qua props dạng **hàm** — chỉ hợp lệ khi `Chart` được render **trực tiếp trong RSC**, không qua wrapper client |
| Nhãn `next-intl`, dữ liệu gọi API, URL/`?ids=`, `window.print()` | **ở lại** app | app | §5.1 #3/#4/#9, §13.6; `PrintButton.tsx:10-20` là client duy nhất được gọi `window.print()` |

**Luật cứng cho `patterns/{Chart,PrintPreview,PrintTemplate}/**`:**
- **0** chuỗi nghiệp vụ/tiếng Việt (nhận `labels`), **0** `next-intl`, **0** `next/link`/`next/navigation`, **0** `fetch`/`@ecommerce/api-client`/`schema.d.ts`, **0** `"use client"` (§13.6, BR-02/BR-05).
- **0** hex/rgba: màu chỉ qua `tone` → token; nếu adapter cần giữ 2 màu cũ thì **app** ánh xạ `aMau`/`bMau` → `tone` (`D-377` ⑥ đỏ khi `rg` hex trong `patterns/Chart`).
- Dữ liệu + hàm format đi qua **props serializable/hàm server-side**; pattern **không** giữ state, **không** đọc URL/storage.

### 16.2 Hợp đồng `Chart` + a11y A-17

Chữ ký tối thiểu là **hợp đồng đã chốt ở `D-377`** (không thêm prop bắt buộc ngoài danh sách):

| Prop | Kiểu | Bắt buộc | Luật `arch` |
|---|---|---|---|
| `kind` | `"bar" \| "line"` | có | `bar` xếp chồng mặc định |
| `data` | `{ label: string; values: Record<string, number> }[]` | có | giữ thứ tự API |
| `series` | `{ key; name; tone; stack? }[]` | có | `tone` ∈ 7 token; **không** nhận mã màu |
| `labels` | `{ imgAlt; showTable; tableCaption; columnLabel; columnTotal; empty; loading }` | có | app dịch từ `next-intl` |
| `summary` | `string` | **có** | mô tả tổng cho A-17; app dựng từ dữ liệu |
| `formatValue?` | `(n: number) => string` | không | mặc định `String(n)`; app truyền `money`/`int` (`lib/format.ts:101`) |
| `height?`/`width?` | `number` | không | 220 / 720 (viewBox) |
| `yFromZero?` | `boolean` | không | **luôn `true`** ở 8 màn (giữ luật chuẩn hoá từ 0 của `StackedBarChart.tsx:35-38`) |
| `loading?` | `boolean` | không | skeleton + `aria-busy`; **khác** empty (BR-15) |
| `alternativeTableId?` | `string` | không | trỏ bảng DOM có sẵn (report/revenue) thay `ChartTable` |
| `id?` | `string` | không | **additive `D-382`** cho `aria-describedby`; xem lưu ý dưới |
| `data-testid?` | `string` | không | `...rest` |

**Luồng một chiều (RSC → SVG):**

```
(1) RSC page (server)                      (2) gói T2 (server component)
┌───────────────────────────────┐          ┌──────────────────────────────────────┐
│ apiGetSafe → DTO              │  props   │ Chart(kind,data,series,summary,…)     │
│ map DTO → data/series/summary │─────────►│ ChartTable (trong <details>)          │
│ labels = getTranslations(...) │  (hàm)   │ → <svg role="img" aria-describedby>   │
└───────────────────────────────┘          └──────────────────────────────────────┘
```

- **A-17 bắt buộc:** SVG `role="img"` + `aria-label={labels.imgAlt}` + `aria-describedby="{id}-summary"`; `<p id="{id}-summary">` **luôn hiển thị**; `<details><summary>{labels.showTable}</summary>` chứa `ChartTable` (hoặc `alternativeTableId`); **không** `aria-hidden` lên bảng thay thế, **không** `tabIndex` cho SVG (`D-377` ⑥).
- **`id` sinh thế nào trong RSC — Đã chốt `D-382` (`UI-49-AQ1`).** `Chart` nhận `id?: string` **additive** (không bắt buộc, không đổi bộ prop bắt buộc của `D-377`). Thứ tự phân giải: `id` prop nếu có → `data-testid` nếu có và **khác rỗng** → hằng `"chart"`; component **không** dùng `useId` (RSC không có hook này) và **không** dùng UUID/counter module-level (không an toàn giữa request). Render `<p id="{id}-summary">` + `aria-describedby="{id}-summary"`. Route/khối có **> 1** `Chart` **phải** truyền `id` duy nhất, kể cả khi mỗi biểu đồ đã có `data-testid` khác nhau. Lùi = đổi 1 dòng phân giải (về `id ?? "chart"`).
- **Hàm đi qua props chỉ trong RSC.** `formatValue` là hàm ⇒ `Chart` **phải** được render trực tiếp trong trang server (như `StackedBarChart` hiện tại ở `app/[business]/page.tsx:61`), **không** bọc trong client wrapper kiểu `DashboardStats`; nếu cần tương tác thì đó là pattern khác, ngoài `WP-49`.
- **Cấm:** hex/rgba trong component, lib chart (Recharts/Chart.js/visx/d3-*), canvas, animation, `role="tab"`/`role="grid"` giả (`D-377`, 09 §6.9).

### 16.3 Luồng in không phụ thuộc JS

- **`PrintPreview`** = khung giấy (`width: "receipt" | "a4" | number`; `receipt` = **380px** giữ hiện tại; phiếu kho dùng **`a4` cố định** 210×297mm — `D-378`, 09 §3.8) + `actions` toolbar mang `print:hidden`. Thuần markup: **0** `useEffect`, **0** `window`, **0** tự gọi in (`D-378`).
- **`PrintTemplate`** = `Header` (tiêu đề giữa, `compact` cho bill) · `Meta` (cặp nhãn–giá trị) · `Lines` (bảng dòng, số căn phải/`tabular`) · `Totals` (dòng `strong` = PHẢI TRẢ) · `Signatures` (3 ô ký) · `Note`/`Footer`; khe `barcodeSlot?`/`qrSlot?` **mặc định không render** (`D-376`).
- **2 route in giữ nguyên URL/selector dữ liệu:** `print/bill/[id]` (server `apiGetSafe` — `page.tsx:22`; khung `maxWidth: 380` — `:44`; `data-testid`/toolbar `print:hidden` theo `09` §3.7) và `inventory/bill/print` (`data-testid="bill-print"` + toolbar `print:hidden` + `breakAfter: page` — `page.tsx:86-104`; `?ids=` ≤ 20 giữ nguyên). Nội dung vẫn **server-render** ⇒ mở với JS tắt vẫn thấy số/tổng/dòng hàng (`D-378` ⑥).
- **`window.print()` chỉ ở `PrintButton` client** (`components/inventory/PrintButton.tsx:10-20`, tự in sau 400 ms, `[]` một lần). `fe` có thể bọc `PrintToolbar` (client, app) chứa `PrintButton`; `PrintPreview` **không** biết nút này.
- **CSS in bổ sung ở đâu:** khối `@media print` hiện có `apps/admin-web/app/globals.css:112-130` (ẩn `aside/header`, `main` không cuộn, `.nh-card` bỏ viền). `U49-3`/`U49-2` **chỉ thêm** các rule của pattern (`.ui-print-preview`, `.ui-print-preview__toolbar { display:none }`, bỏ bóng/viền khung) **trong cùng khối `@media print`**, không sửa rule cũ, không dùng selector trần mới (`header`/`aside` đã bị ẩn toàn cục).
- **Không** PDF server-side, **không** endpoint mới, **không** iframe, **không** canvas (trái `D-36`/`D-378`).

### 16.4 Ánh xạ màn đợt 2 → pattern (giữ selector/URL)

Theo 09 §1.2–§1.3, §3; URL/tham số thuộc app, pattern **controlled**. Cột "Wrapper client cần thêm" **chỉ nêu tên** — `fe` dựng ở `U49-2`; ngoài danh sách này **không** thêm wrapper/`loading.tsx` (BR-01).

| # | Route (giữ nguyên) | Trang hiện tại (server) | Pattern dùng lại + mới | Wrapper client cần thêm |
|---|---|---|---|---|
| 1 | `/{business}/order/manage` | `order/manage/page.tsx:49` (`async`) | `PageHeader`, `PageTabs` (14 tab), `DataTable` (`grouped`), `Pagination`, `EmptyState`/`ErrorState` | `OrderFilterForm`, `OrderListTable` |
| 2 | `.../order/manage/[id]` | `.../[id]/page.tsx:27` (`async`) | `PageHeader`, `DetailLayout`, `DescriptionList`, `DataTable`, `Timeline`, `Badge`; `OrderActions` **giữ T3 client**, `OrderStatusBadge` **giữ server** | `OrderLinesTable` |
| 3 | `.../product/item` | `product/item/page.tsx:38` (`async`) | `PageHeader`, `PageTabs`, `DataTable`, `Pagination`, `Card` | `ProductFilterForm`, `ProductListTable` |
| 4 | `.../report/revenue` | `report/revenue/page.tsx:30` (`async`) | `StatCard`×4 (**không** sửa, chỉ render **trong `RevenueStats`**), `Chart` (thay ruột `StackedBarChart` adapter), `ExportButton` (qua `ExportCsvButton` adapter), `DataTable`, `Card` | `RevenueFilterForm`, `RevenueTable`, `RevenueExport`, `RevenueStats` (4 `StatCard` KPI; page **không** render `<StatCard>`) |
| 5 | `.../print/bill/[id]` | `print/bill/[id]/page.tsx:22` (`async`) | **mới** `PrintPreview` + `PrintTemplate` (`width="receipt"`); `PrintButton` giữ | `PrintToolbar` |
| 6 | `.../inventory/bill/print` | `inventory/bill/print/page.tsx:86-104` (`async`) | **mới** `PrintPreview` + `PrintTemplate` (`a4`/`break-after: page`); giữ `?ids=` ≤ 20 | `PrintToolbar` |
| 7 | `/login` | `login/page.tsx:37-49` (`async`) | `Card`, `FormField`, `Input`, `Button`, `Alert` — **giữ** server action `login` (`:16-35`), `signIn`, redirect, `name`/`type`/`autoComplete` | `LoginForm` (chỉ khi cần `useState` lỗi client) |
| 8 | `/{business}` (dashboard) | `app/[business]/page.tsx:30-56` (`async`) | `PageHeader`, `StatCard`×4, `Chart` 7 ngày, `Card`; **`ErrorState`** khi 2 `apiGetSafe` trả `null` (`D-381`) | `DashboardStats` |
| — | `.../product/inventory`, `.../report/inventory` | đã chuyển `WP-47` | **không đụng** — chỉ kiểm 0 px (§7.1) | — |

- `ChartTable` là **server**: `formatValue` gọi phía server → tạo `string[][]` → `Table` client chỉ nhận **chuỗi**; không truyền hàm qua biên client (09 §6.4).
- `Pagination` nằm **trong** `OrderListTable`/`ProductListTable` (client) — page server không tự render phân trang; wrapper giữ `page`/`total`/`pageSize=20` và dựng link từ URL.
- **Đúng 5 `loading.tsx` mới** (không hơn, không kém): `app/[business]/order/manage/loading.tsx`, `app/[business]/order/manage/[id]/loading.tsx`, `app/[business]/product/item/loading.tsx`, `app/[business]/report/revenue/loading.tsx`, `app/[business]/loading.tsx` → `PageSkeleton` (`variant` list/detail). Ngoài 5 tệp này và **12 wrapper** ở cột cuối, `fe` **không** tạo tệp mới nào (BR-01).
- Giữ **đúng** 2 lời gọi `apiGetSafe` dashboard (`page.tsx:30,44`), `href` 4 thẻ, `?ids=`, `pageSize=20`, tên tham số bộ lọc (`D-379`, BR-03/BR-04).
- `StackedBarChart` → `Chart`: adapter giữ tên/props cũ, **không** truyền hex vào gói; `ExportCsvButton` → `ExportButton`: adapter giữ `fileName/headers/rows/label`.
- `Chart`/`PrintPreview`/`PrintTemplate` render **trong page server**; wrapper client **chỉ** giữ state lọc/bảng — **không** bọc `Chart` (hàm `formatValue` không qua biên client).

### 16.5 Phụ thuộc & đường lùi

| Hạng mục | Kết luận | Nguồn |
|---|---|---|
| Gói npm mới | **0** — không chart lib, không mã vạch/QR; `packages/ui/package.json`, `apps/admin-web/package.json`, `pnpm-lock.yaml` **0 diff** | `D-376`, `D-377` |
| Migration / schema / API | **0** — không bảng/cột/endpoint/payload; `schema.d.ts` **0 đổi** | `D-378`–`D-381`; 09 §1.3 |
| Ngân sách `D-361` | SVG server-render ⇒ **0 KB JS client** cho `Chart`/`RatioChart`/`Sparkline`/`PrintPreview`/`PrintTemplate`; `ChartTable` dùng `Table` client nhưng tĩnh, phải đo `First Load JS` ở `U49-4` | §8, `D-377` |
| API công khai cũ | **0 đổi** — chỉ **thêm** 3 thư mục + export `src/index.ts`; `StatCard`/`DataTable`/`PageHeader`/`PageTabs`/`Pagination`/`ExportButton`/`EmptyState`/`ErrorState` giữ nguyên | `D-380` |
| Tệp mới ở app | **đúng 12 wrapper client + 5 `loading.tsx`** (§16.4); ngoài danh sách ⇒ đỏ | 09 §1.2/§7.1, BR-01 |

**Thứ tự chuyển an toàn + đường lùi (0 backend, 0 dữ liệu):**
1. `U49-3` dựng 3 thư mục + export + story; **chưa** đụng app ⇒ lùi = revert commit thêm thư mục/export (1 commit).
2. `U49-2` đổi `StackedBarChart`/`ExportCsvButton` thành adapter **trước** khi chuyển màn nào dùng chúng; nếu adapter lỗi ⇒ trả ruột 2 tệp về bản cũ (call site vẫn giữ props cũ) hoặc `git checkout` 2 tệp.
3. Chuyển từng màn theo hàng `U49-2`: mỗi màn một commit xếp chồng ⇒ `git revert` theo hàng, route quay về `.nh-*`/component cũ.
4. CSS in: xoá các rule `.ui-print-preview*` vừa thêm trong `globals.css:112-130` ⇒ 2 route in về `div.nh-card` cũ; **không** sửa rule `@media print` sẵn có.
5. Dashboard `D-381`: lùi = trả 2 fallback về object 0 như `page.tsx:30-56` hiện tại + bỏ nhánh `ErrorState` (1 commit).
6. Login `D-379`: `git checkout` `app/login/page.tsx` + xoá `components/login/LoginForm.tsx` nếu mới thêm — luồng auth không đổi nên 0 rủi ro phiên.

### 16.6 Rủi ro riêng (nối §11) + lệch phát hiện

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| R31 | `Chart` bị render trong client wrapper ⇒ hàm `formatValue` qua biên RSC/client (lỗi serialize) | build/route đỏ khi truyền hàm; hoặc phải thêm `"use client"` vào `Chart` (BR-05 đỏ) | Render `Chart` trực tiếp trong page server; wrapper chỉ bọc bảng/lọc (§16.2) | bỏ wrapper, render `Chart` trong page |
| R32 | Trùng `id` `aria-describedby` khi 1 route có nhiều biểu đồ | axe "duplicate id"; `summary` mô tả sai biểu đồ | Truyền `id` duy nhất cho mỗi `Chart` (§16.2, `D-382`) | đổi default `id` |
| R33 | Hex lọt vào `patterns/Chart` qua adapter `aMau`/`bMau` | `rg` hex trong `packages/ui/src/patterns/Chart` ≠ 0 (`D-377` ⑥) | Adapter ánh xạ 2 màu → `tone`; story/axe kiểm | sửa adapter, không sửa pattern |
| R34 | Toolbar in bị in ra giấy hoặc nội dung in bị ẩn khi JS tắt | ảnh in có nút In; mở JS tắt thiếu số/tổng | `print:hidden` trên `actions`; 2 route server-render; Playwright `javaScriptEnabled:false` (`D-378` ⑥) | thêm `print:hidden`/bỏ `actions` |
| R35 | Rule `.ui-print-preview*` trong `@media print` ảnh hưởng route in `WP-47`/POS | ảnh 0 px (`05`/`20`, `08`–`14`) đổi | Class riêng theo pattern, không đụng selector cũ; ảnh ngoài §7.1 ⇒ đỏ | xoá rule vừa thêm |
| R36 | `Chart`/`Table` kéo JS vào chunk route danh sách, vượt `D-361` | `First Load JS` tăng ở `report/revenue`/dashboard | SVG 0 JS; `ChartTable` tĩnh; đo `kiem-ngan-sach-bundle.ps1` ở `U49-4` | nạp động `ChartTable` hoặc bỏ `<details>` (không nới ngưỡng) |
| R37 | `StackedBarChart`/`ExportCsvButton` bị xoá trước khi adapter chuyển xong | `rg` 0 kết quả ở call site cũ; route đỏ | Chỉ sửa **ruột** 2 tệp, giữ tên/props; xoá sau khi `U49-4` xanh | `git checkout` 2 tệp |

**Lệch phát hiện (arch KHÔNG sửa `09`):**

| # | Chỗ | Vấn đề | Đề nghị | Trạng thái |
|---|---|---|---|---|
| 1 | 09 §6.1 `aria-describedby="{id}-summary"` | Không nói `id` sinh ở đâu; `Chart` là server component nên **không** dùng `useId` | **Đã chốt — `D-382` (a):** `Chart` nhận `id?: string` additive; phân giải `id` → `data-testid` (khác rỗng) → `"chart"`; route/khối >1 `Chart` phải truyền `id` duy nhất; render `<p id="{id}-summary">` + `aria-describedby`; 09 đã vá theo docreview vòng 1 | **Đóng** (`D-382`) |
| 2 | 01 §3.3 hàng `StackedBarChart` ghi "**Lên** T2 (Chart)" | D-380 chốt `Chart` lên T2 **nhưng** `StackedBarChart` **ở lại** app làm adapter | Không mâu thuẫn: T2 nhận **năng lực** `Chart`, app giữ **tên cũ** để 0 đổi call site; mục này giải thích. Không sửa §3.3 | **Đóng** (arch đọc) |
| 3 | 09 §1.2 ghi `Barcode`/`QrCode` "chỉ khi có `D-xx`" | `D-376` = (a) **0 gói**, nên `U49-3` **không** dựng 2 primitive này, chỉ khe slot | `ds` bỏ hẳn `Barcode`/`QrCode` khỏi `U49-3`; 09 §6.7 giữ làm "chờ `D-xx`" | **Đóng** (theo `D-376`) |
| 4 | 09 §6.6 `PrintTemplate.Note`/`Footer` + `barcodeSlot`/`qrSlot` | Không có trong bảng §1.2 thành phần mới | Là subcomponent/khe **additive**, `ds` dựng cùng `PrintTemplate`; không phải hạng mục rời | **Đóng** (arch đọc) |

`#1` **đã đóng ở `D-382`** (09 đã vá theo docreview vòng 1); `#2–#4` là cách `arch` đọc tài liệu (không cần sửa để dựng).
Mục này **không** sửa [09-chuyen-dot-2.md](09-chuyen-dot-2.md) — `arch` chỉ báo.

---

## §17. Tách `PosTerminal` — `WP-50` (bổ sung N171)

> **Phạm vi.** [10-pos.md](10-pos.md) sở hữu **hình dạng + số đo + BR + danh sách ảnh** của 3 màn POS (§1.2, §1.4,
> §3.2–§3.4, §4.1, §7, §8.1). Mục này chốt phần `arch` phải quyết để `fe` (`U50-2`) và `ds`/`fe` (`U50-3`) không quyết lại:
> **ranh giới 7 tệp tách · sở hữu state · cửa ghi IndexedDB · ranh giới T3/T2 · hợp đồng additive `EditableGrid` · phương án
> toàn màn hình `UI-50-Q2` · rủi ro · lệch phát hiện**. **Không** lặp đặc tả thị giác, **không** đổi số đo/ảnh/BR, **không**
> viết code. Dẫn chứng là code **đang có**, đo 03/12/2026 (đỉnh `7bc0182`, nhánh `feat/ui-wp50-pos`). Phiên N171: **0 tệp
> code đổi**. Hợp đồng đã chốt liên quan: `D-354` (`Tabs` cao `calc(var(--control-h) + 2px)` = 38/34) · `D-359`
> (`PageTabs` là link, **không** `role=tab`) · `D-365` (shell `WP-47`) · `D-371` (hoãn Drawer `<1024`) · `D-384`–`D-386`
> (phạm vi tệp/mask ảnh theo ngày) · `D-327`/`D-329` (0 gói mới) · **`D-387`** (3 chế độ quét `scan/search/quantity` — dựng
> `U50-3`) · **`D-388`** (giữ shell, POS lấp đầy `main`) · **`D-389`** (dải tab dùng `Tabs` mặc định **38** comfortable,
> không override 34; ảnh `12` rebaseline 1 lần ở `U50-3`) · **`D-390`** (đúng 2 prop additive `rowProps`/`showRowNumber`,
> không prop thứ 3; giỏ rỗng do app render cạnh grid) · **`D-391`** (`Ctrl+Enter` = Lưu, `Ctrl+Shift+Enter` = Lưu + in; giữ
> một effect `keydown`, không tệp thứ 8). Đã vá theo `docs/reviews/UI-50-docreview.md` vòng 1.

### 17.1 Mục tiêu & phạm vi

1. **`U50-2` = tách cơ học.** `PosTerminal.tsx` (**1134** dòng) → **đúng 7 tệp** dưới
   `apps/admin-web/components/pos/terminal/` + `PosTerminal.tsx` còn **≤ 120 dòng** (ghép khối + gọi hook). Điều kiện:
   **0 pixel, 0 hành vi**; ảnh `12-pos-bill.png` **không** đổi; `pnpm test` không giảm.
2. **`U50-3` mới đổi trình bày/hành vi.** Mọi vá a11y (A-02/A-03/A-05/A-07/A-12/A-15), `Tabs`, `EditableGrid`,
   `ToggleGroup`, i18n, single-flight F9/F10 (BR-06) và 3 chế độ quét (BR-07) thuộc `U50-3`, **không** làm ở `U50-2` dù
   [10-pos.md](10-pos.md) §1.4/§4.1 mô tả chúng ở đích cuối (xem §17.7 #5).
3. **Bất biến giữ nguyên ở cả 2 bước:** URL/query, endpoint/`pageSize`, `Idempotency-Key = clientBillId`, khoá IndexedDB
   `posBills`/`posOutbox`, selector `data-pos-dong`, `data-pos-tab`, `data-pos-tab-active`, `data-pos-tab-moi`,
   `data-pos-dong-bo`, `div.nh-card`, `tr[data-pos-dong]`, heading `Bán lẻ tại quầy`, `Quầy:` (`01` §9.1; 10-pos §4.5).

**Hiện trạng đo được (03/12/2026) — mốc cắt chính xác:**

| Vùng | Dòng (`components/pos/PosTerminal.tsx`) | Ghi chú |
|---|---|---|
| Props + state | `:49-75` | `tabs/activeId` 60-61; `session` 62; `q/ketQuaTim/dangTim` 63-65; `chuKhach/khachTim` 66-67; `outbox/thongBao/loiHeThong` 68-70; `moKetCa/tienBanGiao/chiPhiKhac/tienDauCa/dangMoCa` 71-75 |
| Ref | `:77-81` | `oTim/oTim` 77, `oKhach` 78, `oChietKhau` 79, `oTienMat` 80, `hopTim` 81 |
| Dẫn xuất | `:83-84`, `:600` | `tab`, `tong = tinhTam(tab)`, `conNo` |
| Khôi phục IndexedDB | `:87-122` | đọc `docTabs`/`docOutbox`, sắp theo `taoLuc` 105 |
| Thao tác tab | `:124-168` | `capNhat` 124-136, `themTab` 138-144, `dongTab` 146-168 |
| Tìm SP/quét | `:171-227` + `:229-259` | debounce 250 ms, ưu tiên barcode 184, `themDong` |
| Sửa giỏ | `:261-280` | `suaDong`, `xoaDong` |
| Tìm khách | `:283-315` | debounce 300 ms |
| Thanh toán | `:318-349` | thêm/sửa/xoá dòng |
| Lưu + offline + đồng bộ | `:352-492` | `luu` 352-425, `luuOffline` 427-447, `dongBo` 449-492 |
| Ca thu ngân | `:495-544` | `moCa` 495-517, `ketCa` 519-544 |
| Phím tắt | `:547-585` | **một** `window` keydown; F1–F10 |
| Bấm ra ngoài | `:588-598` | đóng gợi ý SP + khách |
| Khối giao diện | `:602-649`, `:652-710`, `:713-753`, `:761-815`, `:817-908`, `:913-1117` | đầu trang · ca · tab · tìm · giỏ · thanh toán |
| `Row` cục bộ | `:1125-1134` | chỉ dùng trong thẻ tổng tiền (`:967-968,1016-1018`) |

### 17.2 Bảng tệp đích ↔ nguồn

**Đúng 7 tệp mới** (không hơn, không kém — BR-01 liệt kê đích danh). Cột "Nhận" là hợp đồng props `arch` chốt; "Sở hữu" là
state/hàm **chỉ** tệp đó được giữ.

| # | Tệp đích | Dòng nguồn | Nhận (props/hook input) | Trách nhiệm · sở hữu |
|---|---|---|---|---|
| 1 | `terminal/usePosTabs.ts` | `:60-61,68-70,87-168,351-492` | `{ business, warehouseId, sessionId, onTabCreated? }` | state `tabs/activeId/outbox/thongBao/loiHeThong` **+ `dangTai`**; `capNhat`/`themTab`/`dongTab`; khôi phục IndexedDB; `luu`/`luuOffline`/`dongBo`; trả `tabs, activeId, setActiveId, outbox, thongBao, loiHeThong, setThongBao, setLoiHeThong, dangTai, capNhat, themTab, dongTab, luu, dongBo`. **0 DOM**, **0** `next/link` |
| 2 | `terminal/PosHeader.tsx` | `:602-649` | `{ business, warehouseName, session, outboxCount, onSync, onToggleCashBar, thongBao, loiHeThong }` | `h1` "Bán lẻ tại quầy"; dòng `Quầy: …` (giữ `<span>` cho mask ảnh); nút `Đồng bộ n` (`data-pos-dong-bo`); nút `Mở ca/Kết ca`; 2 link DS/Trả hàng; **2 dải** thông báo `thongBao`/`loiHeThong` (`:639-649`). **Thuần** (0 state) |
| 3 | `terminal/CashSessionBar.tsx` | `:652-710` + `:495-544` | `{ session, moKetCa, warehouseId, onSessionChange, onDismiss, onNotice, onError }` | sở hữu `tienDauCa/tienBanGiao/chiPhiKhac/dangMoCa` + `moCa`/`ketCa`; **giữ `div.nh-card`** trên container (BR-04); 0 đổi endpoint ca. `warehouseId` **bắt buộc** cho `POST /api/proxy/v1/pos/sessions/open` (`:498-502` — hook không giữ session) |
| 4 | `terminal/InvoiceTabs.tsx` | `:713-753` | `{ tabs, activeId, onSelect, onClose, onNew }` | dải tab + nút `+ HĐ mới`; **giữ** `data-pos-tab`, `data-pos-tab-active`, `data-pos-tab-moi`; `×` có `aria-label` |
| 5 | `terminal/ProductSearchPanel.tsx` | `:761-815` + `:171-227,229-259` | `{ tab, capNhat, inputRef }` | sở hữu `q/ketQuaTim/dangTim` + `hopTim` + effect tìm; `themDong` (trùng SKU ⇒ SL+1, `:233-240`); xoá ô + focus lại sau khi thêm; `inputRef` do root cấp (F3/F1). `U50-3` thêm `ToggleGroup` 3 chế độ `scan/search/quantity` (`D-387`) — **không** đổi payload/API |
| 6 | `terminal/CartPanel.tsx` | `:817-908` | `{ tab, capNhat }` | bảng giỏ + 3 ô SL/Đơn giá/CK + dải gợi ý phím; **giữ** `tr[data-pos-dong]`, độ rộng ô `80/110/90`, câu "Chưa có món nào…" (app render **cạnh** grid, không thêm `emptyMessage` — `D-390`/§17.4) |
| 7 | `terminal/PaymentPanel.tsx` | `:913-1117` + `:283-315,318-349` | `{ tab, tong, capNhat, refs: { oKhach, oChietKhau, oTienMat }, onSave }` | khối khách + tổng tiền + thanh toán + `Lưu (F9)`/`Lưu + in (F10)`; sở hữu `chuKhach/khachTim`; giữ `Row` **cục bộ** (`:1125-1134`); `capNhat` để ghi khách/chiết khấu/điểm/tiền khách đưa/hạn/thanh toán vào tab đang mở |

**Bảng props trên là khép kín (vá docrev P3 #19):** mọi khối nhận đủ prop cần dùng, không khối nào tự thêm prop khi dựng.
`PosHeader`/`InvoiceTabs` không cần `capNhat` (chỉ hiển thị + phát sự kiện); `ProductSearchPanel`/`CartPanel`/`PaymentPanel` nhận
`tab` + `capNhat` để định nghĩa handler tại chỗ; `CashSessionBar` nhận `warehouseId` cho `POST /sessions/open`. Hai ghi chú đích
`U50-3`: (i) dải tab thay `div` 34px bằng `Tabs` **mặc định 38 comfortable / 34 compact**, **không** override 34 tại call site,
ảnh `12-pos-bill.png` rebaseline **đúng một lần** ở `U50-3` (`D-389`); (ii) `ProductSearchPanel` thêm `ToggleGroup` 3 chế độ
(`scan` mặc định / `search` / `quantity`) theo `D-387`, chỉ đổi UI/thêm dòng — **0** đổi payload/API/`pageSize`.

**Quyết định `arch`: `Row` ở lại trong `PaymentPanel.tsx`, KHÔNG tạo `terminal/TotalsRow.tsx`.** `10-pos` §1.2 **đã chốt** đúng
phương án này (Row trong `PaymentPanel`; vế "hoặc `TotalsRow.tsx`" của vòng 1 đã bị `ux` xoá) và tệp thứ 8 sẽ trượt đúng danh
sách 7 tệp của BR-01/§1.2 (xem §17.7 #1). `Row` chỉ dùng trong thẻ tổng tiền của rail nên ở lại là đúng ranh giới.

**Hợp đồng hook — chi tiết `arch` chốt:**

- `usePosTabs` **nhận `sessionId`** (`session?.id ?? null`) thay vì đọc session: `luu` cần `cashSessionId` khi đóng payload
  (`thanhPayload(tab, warehouseId, session?.id ?? null)` — `:361`, `lib/pos.ts:302`). Hook **không** giữ state `session`.
- `themTab` hiện focus ô tìm (`:143`). Sau tách: hook gọi `onTabCreated?.()` **sau** `setActiveId`; root truyền
  `() => inputRef.current?.focus()` — giữ đúng thứ tự "state trước, focus sau" (`:138-144`), không đưa DOM vào hook.
- `luu`/`dongBo` giữ nguyên `fetch`, `Idempotency-Key`, `window.open` (`:366-370,416-418,460-464`); hook nhận `business`,
  `warehouseId` để không hard-code.
- `luuOffline` **private** trong hook (không trả ra) — chỉ `luu`/`dongBo` dùng.
- `setThongBao`/`setLoiHeThong` trả ra để `CashSessionBar`/`PosHeader` ghi thông báo (thay `setState` trực tiếp ở `:511,513,538,542`).

### 17.3 Sở hữu state & luồng dữ liệu

**Luồng một chiều (server → root → khối, và IndexedDB một cửa):**

```
(1) RSC page                         (2) POS root (client)                 (3) khối trình bày
app/[business]/pos/bill/page.tsx     components/pos/PosTerminal.tsx        components/pos/terminal/*
┌───────────────────────────┐  props ┌───────────────────────────┐        ┌────────────────────────┐
│ apiGetSafe /api/app/…     │───────►│ usePosTabs({business,…})  │───────►│ PosHeader              │
│ apiGetSafe sessions/…     │        │  tabs/activeId/outbox     │        │ CashSessionBar         │
│ warehouseId (query)       │        │  thongBao/loiHeThong      │        │ InvoiceTabs            │
└───────────────────────────┘        │ state: session, moKetCa   │        │ ProductSearchPanel     │
                                     │ refs: oTim/oKhach/oChietKhau/oTienMat  │ CartPanel        │
                                     │ 1 effect keydown F1–F10   │        │ PaymentPanel (Row)     │
                                     └──────────┬────────────────┘        └────────────────────────┘
                                                │ docTabs/luuTab/xoaTab/docOutbox/dayVaoOutbox/xoaOutbox
                                                ▼
                                     apps/admin-web/lib/pos.ts  (§215-293 — CỬA DUY NHẤT của IndexedDB)
```

**Bảng sở hữu state:**

| State / hàm | Nguồn | Chủ sau tách | Luật |
|---|---|---|---|
| `tabs`, `activeId` | `:60-61` | `usePosTabs` | Tab là **dữ liệu hoá đơn**; F5 khôi phục theo `taoLuc` (`:105`), không sắp theo `clientBillId` |
| `outbox` | `:68` | `usePosTabs` | Chỉ `luuOffline`/`dongBo` đổi; khoá theo `clientBillId` |
| `thongBao`, `loiHeThong` | `:69-70` | `usePosTabs` | Trả setter; khối không tự giữ bản sao |
| `dangTai` | **mới** (trạng thái đọc IndexedDB) | `usePosTabs` | `useState(true)`, đặt `false` trong `finally` của effect khôi phục (`:87-122`). **Vì sao không suy** từ `tabs.length === 0 && !activeId`: khi IndexedDB **ném** (`:112-116`) `tabs` vẫn rỗng ⇒ suy sẽ **kẹt loading mãi**; state tường minh đắt hơn 2 dòng nhưng đúng. `U50-2` **không** render khối loading (giữ DOM hiện tại — 0 pixel); `U50-3` mới dùng cho `aria-busy` + "Đang mở quầy…" (`10-pos` §3.7) |
| `session` | `:62` → `:510,536` | **Root** | Truyền xuống `PosHeader` (hiển thị) + `CashSessionBar` (`onSessionChange`) + hook (`sessionId`). **Không** đặt trong `CashSessionBar` vì header + payload đều cần |
| `moKetCa` | `:71` | **Root** | Nút ở `PosHeader` mở/đóng khối `CashSessionBar` |
| `tienDauCa/tienBanGiao/chiPhiKhac/dangMoCa` | `:72-75` | `CashSessionBar` | Form + 2 thao tác ca đi cùng khối; 0 đổi API |
| `q/ketQuaTim/dangTim` | `:63-65` | `ProductSearchPanel` | **Cục bộ** ⇒ gõ ô tìm **không** re-render giỏ/thanh toán |
| `hopTim` | `:81` | `ProductSearchPanel` | Xử lý bấm-ra-ngoài **của chính khối** (mousedown) |
| `chuKhach/khachTim` | `:66-67` | `PaymentPanel` | Cục bộ; bấm ra ngoài xử lý trong khối |
| `oTim/oKhach/oChietKhau/oTienMat` | `:77-80` | **Root** | Cấp xuống qua prop `inputRef`/`refs`; **chỉ** effect phím tắt được focus |
| `tab`, `tong`, `conNo` | `:83-84,600` | **Root** | `tong = tinhTam(tab)`; `conNo = tong.conNo > 0`; khối nhận số đã tính, **không** gọi `tinhTam` |
| `capNhat` | `:124-136` | `usePosTabs` | Mọi ghi vào tab đi qua đây ⇒ mỗi lần ghi gọi `luuTab` bất đồng bộ (`:131`). Khối được nhận `capNhat` + `tab` và định nghĩa handler tại chỗ (`suaDong`/`xoaDong`/thanh toán) — vẫn T3, **không** import hàm IndexedDB |

**IndexedDB — một cửa:** chỉ `usePosTabs.ts` import `docTabs/luuTab/xoaTab/docOutbox/dayVaoOutbox/xoaOutbox`
(`lib/pos.ts:284-293`). 6 khối còn lại **0** import các hàm này; `lib/pos.ts:227,251,261,272` vẫn là nơi duy nhất mở/ghi DB.
Hệ quả kiểm được: `rg -n "docTabs|luuTab|xoaTab|docOutbox|dayVaoOutbox|xoaOutbox" apps/admin-web/components/pos` sau tách chỉ
ra **1** tệp (`terminal/usePosTabs.ts`) + `PosTerminal.tsx` **0**.

**Focus & phím tắt — đặt ở đâu:**

- **Đúng một** listener `window.addEventListener("keydown", …)` ở root (`:547-585`, giữ nguyên nội dung + `preventDefault`).
  Không khối nào tự gắn `keydown` toàn cục; phím cục bộ trong ô (Enter chọn gợi ý `:768-773`, Enter thêm tiền mặt `:1090-1096`)
  ở lại trong khối vì gắn trên `<input>`, không phải `window`.
- **`Ctrl+Enter` / `Ctrl+Shift+Enter` (`D-391`, làm ở `U50-3`):** cùng effect trên xử lý thêm `Ctrl+Enter` = `luu(false)`,
  `Ctrl+Shift+Enter` = `luu(true)`; guard chỉ nhận `Enter` khi `ctrlKey && !altKey && !metaKey` (Shift **được phép** cho bản in),
  mọi tổ hợp `Ctrl/Alt/Meta` khác **bỏ qua**; `preventDefault` như F9/F10; áp single-flight `saving` của BR-06. **Không** tạo
  `usePosShortcuts.ts` hay tệp thứ 8; `U50-2` giữ **đúng 7** `case` F1–F10 hiện có (0 hành vi).
- **4 ref focus ở root**, truyền xuống: F1/F3 → `inputRef` của `ProductSearchPanel`; F4/F6/F8 → `refs` của `PaymentPanel`.
  Không dùng `document.querySelector` và không truyền callback ref ngược lên (tránh vòng đời phụ thuộc thứ tự render).
- **Bấm ra ngoài:** tách thành 2 effect cục bộ (`ProductSearchPanel` đóng `ketQuaTim`; `PaymentPanel` đóng `khachTim`). Hành vi
  tương đương `:588-598` (mousedown ngoài container ⇒ đóng danh sách); đây là **thay đổi cấu trúc**, không phải thay đổi hành vi
  người dùng thấy.

**Re-render (đề xuất — chưa đo):** đưa `q/ketQuaTim/dangTim` vào `ProductSearchPanel` là biện pháp chính (gõ ô tìm chỉ render
lại khối tìm). Kèm **đề xuất** bọc `React.memo` cho `CartPanel`/`InvoiceTabs`/`PosHeader` với callback ổn định (`useCallback`
ở hook/root); **không** đổi DOM/attribute, nên ảnh `12/13/14` vẫn phải 0 px. Nếu `memo` làm ảnh đổi ⇒ bỏ `memo`, không debug
CSS. Không đo số lần render ở `U50-2` (không có harness) — nếu `U50-4` cần, `qa` thêm ca đếm render.

### 17.4 Ranh giới tầng & hợp đồng additive

| Thành phần | Tầng | Vị trí | Luật bắt buộc |
|---|---|---|---|
| 7 tệp `terminal/*` (+ `PosTerminal.tsx`) | **T3 domain** (`01` §3.2; AQ4) | `apps/admin-web/components/pos/terminal/` | Chỉ **được** import `@ecommerce/ui` entry, `@/lib/pos`, `@/lib/format`, `@/lib/api-error`; **cấm** bị `packages/ui` import ngược (§5.1 #3); **cấm** hex (tới `WP-51` vẫn kiểm bằng `rg`); **cấm** gọi `indexedDB` trực tiếp |
| `Templates/POS` | **T2 pattern** | `packages/ui/src/templates/` + story `stories/Templates/POS.stories.tsx` | **0** `fetch`, **0** `indexedDB`, **0** `next-intl`/`next/link`, **0** hex; nhận `state/mode/narrow/invoices/rows/totals/labels` (10-pos §6.1); dữ liệu giả tất định |
| `EditableGrid` (+2 prop) | **T2** | `packages/ui/src/patterns/EditableGrid/` | Additive; mặc định **y hệt** hiện tại |

**Trạng thái sau `U50-3` (đối chiếu code đã dựng):** `EditableGridProps` (`EditableGrid.tsx:90-125`) có **đúng 2** prop additive
`rowProps` (`:110-114`) và `showRowNumber` (`:116`); `showRowNumber` điều khiển `<TableHead>` STT (`:399-403`), `<td>` số dòng
(`:440-444`) **và** ô nhãn `tfoot` (`:526-530`). `<TableRow>` dữ liệu spread `...rowRest` xuống `<tr>` (`:432-439`); `TableRow`
forward `...rest` xuống `<tr>` (`primitives/Table/Table.tsx:117-130`).

**Hợp đồng chốt cho `U50-3` (vẫn là **thêm**, không đổi mặc định):**

| Prop | Kiểu chốt | Mặc định | Luật |
|---|---|---|---|
| `rowProps?` | `(row: Row, rowNumber: number) => React.HTMLAttributes<HTMLTableRowElement> & Record<string, string \| number \| undefined>` | — | Gắn lên **mọi** `<tr>` dữ liệu, **không** lên `<tfoot>`; `rowNumber` 1-based. **Lưu ý kiểu:** `HTMLAttributes` của React **không** khai `data-*`; dùng đúng chữ ký 10-pos §1.2 sẽ buộc caller `as` — mở rộng bằng `Record<string, …>` giữ được `data-pos-dong` mà không cần cast (xem §17.7 #4) |
| `showRowNumber?` | `boolean` | `true` | `false` ⇒ bỏ **cả** `<TableHead>` STT (`:399-403`), `<td>` số dòng (`:440-444`) **và ô nhãn `tfoot`** (`:526-530`); **bất biến: số ô mỗi hàng header/body/tfoot bằng nhau** (giữ ô `tfoot` là thừa 1 ô ⇒ lệch cột); số dòng còn lại (dùng cho `rowProps`) **không** đổi (vẫn `rowIndex + 1`) |
| Ảnh story cũ | — | — | Mặc định không truyền (hoặc `showRowNumber={true}`) ⇒ DOM **y hệt**, giữ nguyên 100% ⇒ `story-*` của `EditableGrid` **0 px**; test mới phải khẳng định "mặc định render y hệt" |

**`D-390` xác nhận đúng hợp đồng trên và chặn prop thứ 3.** Chỉ **2** prop additive; **không** thêm `max`/`step`/`emptyMessage`.
Hệ quả cho `U50-3`: (i) `ReturnForm` kẹp `toiDa` trong `onChange`/`invalid` (không cần `max`); (ii) **giỏ rỗng do app render**
câu "Chưa có món nào — quét mã vạch hoặc gõ tên sản phẩm." **cạnh** `EditableGrid` (khối anh em trong `CartPanel`, hoặc
`EmptyState` của app), **không** dựa vào pattern sinh câu rỗng — `EditableGrid` với `rows=[]` chỉ render `<thead>` + body trống.
`rowProps` **được phép** trả `className` (spread xuống `<tr>`, `Table.tsx:117-130`); cấm kèm `rowProps` chỉ để đổi `key`
(`key` vẫn lấy từ `lineKey`).

### 17.5 Toàn màn hình — `UI-50-Q2` (**đã chốt (a) bởi `D-388`**)

**Hiện trạng (đo 03/12/2026):**

- `app/[business]/layout.tsx:38-48` bọc **mọi** route `/{business}/**` trong `ShellChrome`; `ShellChrome.tsx:119-196` render
  `AppShell`; `AppShell.tsx:56-62` đặt nội dung trong `<main class="ui-app-shell__main">`.
- `AppShell.css:3-11` shell `min-height:100vh` + flex column; `:18-24` body là grid `auto minmax(0,1fr)`; `:32-35` **`main` có
  `padding: var(--space-5)`** và **không** đặt chiều cao/`overflow`. ⇒ nội dung dài thì **trang cuộn**; không có cơ chế "vùng giỏ
  tự cuộn trong" sẵn.
- **Không có** `app/[business]/pos/layout.tsx` (đo: `app/[business]/pos/` chỉ có `bill/` + `return/`). `layout.tsx:9`
  `force-dynamic`; layout là **server component**, không đọc được pathname.
- Topbar cao **52px** là hằng layout (`patterns/Topbar/Topbar.css:14`; `Topbar.tsx:13` ghi rõ **chưa có** token `--topbar-h`).

**Hai phương án:**

| # | Phương án | Việc phải làm | Hệ quả | Kết luận kỹ thuật |
|---|---|---|---|---|
| **A** | **Giữ shell, POS lấp đầy `main`** — **ĐÃ CHỐT `D-388`** | Ở `U50-3`: wrapper POS gốc đặt chiều cao `calc(100dvh - 52px - 2*var(--space-5))` (52px là hằng hình học được phép — §3.1; **không** thêm token), giỏ `overflow:auto`, `min-height:0` cho cột; dải tab/đầu trang dính trong vùng nội dung | **0** đổi route/URL/layout/điều hướng/**0** đổi `packages/ui` (nếu không cần); E2E/ảnh hưởng đúng 3 ảnh POS; BR-11 đo được (`scrollHeight <= clientHeight`); 2 cổng: nếu `var(--space-5)`/52px không đủ ⇒ cần `AppShell` prop additive | **Khả thi trong `WP-50`**, rủi ro thấp nhất. Điều kiện: đo BR-11 trên 1280×800; `main` vẫn giữ `<main>`/skip-link (a11y nguyên vẹn) |
| **B** | **Bỏ shell cho POS** | Route group: chuyển **toàn bộ** route không-POS vào `app/[business]/(shell)/…` + POS vào `app/[business]/(full)/pos/…` với 2 layout khác nhau; hoặc đưa POS ra `app/pos/…` | Route group **không** thoát layout cha ⇒ phải di chuyển **mọi** `page.tsx` dưới `[business]` (~26 route) ⇒ diff lớn, xung đột với luồng song song, rủi ro merge; URL **giữ nguyên** nhưng đường dẫn tệp đổi; ảnh khung có thể đổi; POS phải tự dựng `<main>` + skip link; đảo `D-365` (shell `WP-47`) | **Không làm trong `WP-50`**. Cần `D-xx` + người duyệt + WP riêng; lợi ích người dùng chưa đo được, chi phí/ rủi ro cao |
| **C** | Route group riêng **chỉ** cho POS | `app/[business]/pos/layout.tsx` render full-width | **Không** hoạt động: `layout.tsx` lồng **bên trong** `[business]/layout.tsx`, shell vẫn bọc ngoài; muốn thoát phải dùng (B) | Loại — không giải quyết được shell |

**Kết luận — đã chốt `D-388` (a):** giữ shell `WP-47`, POS dùng **toàn bộ vùng nội dung** của `main`; **không** bỏ shell ở
`WP-50`, **không** chạm `app/[business]/layout.tsx`. `U50-3` dựng wrapper + CSS (chiều cao/`overflow`/`min-height`) và đo BR-11
ở 1280×800. Điều kiện lùi vẫn giữ: nếu BR-11 không đạt vì `main` padding/chiều cao, đường **rẻ nhất** là **thêm additive** một
prop `AppShell` (`mainClassName?`/`padded?`, mặc định y hệt) với `D-xx` riêng của `ds` + `decider` — 1 prop, 1 dòng CSS, không
đổi route, không đổi ảnh ngoài POS. Chỉ khi người yêu cầu **full-screen thật** (ẩn hẳn shell) mới mở WP riêng theo (B), kèm
`D-xx` + biên bản (`D-388` ① (b)); phần phân tích (B)/(C) ở trên giữ làm hồ sơ.

**Điều kiện lùi đã kích hoạt — prop additive `fillViewport` (BR-11, `U50-4`, duyệt phiên N174):** `D-388` (a) **giữ nguyên**;
đo ở `1280×800` cho thấy `scrollHeight 1020 > 800` và `main` cao `968px` vì sidebar kéo `body`, trong khi wrapper POS vẫn đúng
`708px` (`PosTerminal.tsx:92` ⇒ `calc(100dvh - 52px - 2*var(--space-5))`). Vì vậy chốt **đúng một** prop additive cho `AppShell`:

| Hợp đồng | Chữ ký / giá trị | Luật |
|---|---|---|
| `AppShell` | `fillViewport?: boolean`, mặc định `false` | Chỉ `true` mới thêm class `ui-app-shell--fill` (`AppShell.tsx:48` — `cn("ui-app-shell", className)`); `false` ⇒ DOM/CSS **y hệt** hiện tại ⇒ **0** ảnh route/story cũ đổi |
| CSS khi bật | shell: `height:100dvh; min-height:0; overflow:hidden`; `.ui-app-shell__body` **và** `.ui-app-shell__main`: `min-height:0; overflow:hidden` | Sidebar nav giữ `overflow-y:auto` (`Sidebar.css:30`); `main` vẫn là `<main id={mainId} tabIndex={-1}>` + skip-link (`AppShell.tsx:49-62`) ⇒ **a11y nguyên vẹn** |
| Phạm vi bật | **chỉ** route terminal `/{business}/pos/bill` | **Không** bật cho `pos/bill/list` hay route khác; `ShellChrome` đã có `usePathname` (`ShellChrome.tsx:63`) nên quyết theo `pathname` — **không** đổi route/URL |

- **Không** đụng `EditableGrid`: nó vẫn **đúng 2 prop** `rowProps`/`showRowNumber` (`D-390`); `fillViewport` là prop của `AppShell`.
- **Đường lùi:** bỏ `fillViewport` ở call site (mặc định `false`) hoặc xoá class `ui-app-shell--fill` + 3 nhóm CSS ⇒ về đúng hiện trạng;
  không ảnh hưởng route/ảnh cũ.

### 17.6 Rủi ro riêng — `R38…R45` (nối §11/§16.6)

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| **R38** | Tách khối làm **đổi DOM/selector** (thêm wrapper `div`, đổi thứ tự attribute, mất class) | ảnh `12/13/14` lệch ở `U50-2`; `rg` selector thiếu; Playwright `tr[data-pos-dong]` fail | Di chuyển **nguyên văn** JSX, không thêm wrapper, không "dọn" className; chạy visual **không** `--update`; so `outerHTML` vùng giỏ/tab bằng test tạm | `git revert` commit tách khối ⇒ về monolith |
| **R39** | Hook/khối giữ **state sai** (mất `q`, đổi thứ tự tab, outbox mất) | F5 đổi thứ tự tab; gõ tìm xong giỏ mất; `Đồng bộ` không giảm | `usePosTabs` giữ đúng danh sách §17.3; `q` cục bộ nhưng **panel không unmount** khi đổi tab (giữ vị trí cây); test F5/outbox hiện có phải xanh | Revert tệp hook; trả state về `PosTerminal` |
| **R40** | **Focus mất** khi tách (F1/F3/F4/F6/F8, focus lại sau khi thêm dòng) | Vitest `document.activeElement` sai; thu ngân gõ tiếp vào body | 4 ref ở root, truyền xuống; `onTabCreated` gọi **sau** `setActiveId`; giữ `inputRef` cho panel | Chuyển ref về root/khối tương ứng; revert |
| **R41** | **Phím tắt gắn 2 nơi** (effect bị copy vào khối) ⇒ F9 chạy 2 lần / 2 POST | `rg 'addEventListener\\("keydown"'` trong `components/pos` > 1; Vitest F9 ra 2 `fetch` | **Đúng 1** effect ở root; rà `rg` trong định nghĩa xong; ca Vitest F9/F10 đếm `fetch` | Xoá listener thừa; revert khối |
| **R42** | `EditableGrid` làm **mất `data-pos-dong`** (chỉ ở `U50-3`) | E2E `04-ban-le.spec.ts:58` fail; `tr[data-pos-dong]` = 0 | `rowProps` gắn lên `<tr>`; test mới "mặc định y hệt" + `rowProps` gắn mọi dòng; **không** đổi `TableRow` mặc định | Bỏ `rowProps` khỏi call site, quay lại bảng tay (revert `U50-3`) |
| **R43** | **Bundle tăng** do tách tệp/memo/import mới | `kiem-ngan-sach-bundle.ps1` đỏ; `First Load JS` route POS tăng | Tách tệp **không** thêm gói; `memo` không kéo dependency; **0** gói mới (`D-329`) | Bỏ `memo`; revert; không nới ngưỡng |
| **R44** | Ảnh `12/13/14` đổi ở **`U50-2`** | `git status` có `12/13/14` sau lượt visual; `maxDiffPixelRatio` > 0.001 | Chỉ di chuyển cơ học; chạy visual **không** `--update`; khác biệt **bất kỳ** ⇒ dừng, sửa tách (không rebaseline) | `git checkout -- apps/admin-web/e2e/visual/__screenshots__/12-pos-bill.png …`; revert commit |
| **R45** | `PosTerminal.tsx` **vượt 120 dòng** ⇒ ép thêm tệp thứ 8 (trượt BR-01) | `wc -l` > 120; `git diff --diff-filter=A` có tệp ngoài 7 | Đẩy form + 2 thao tác ca xuống `CashSessionBar`; root chỉ giữ `session/moKetCa/refs/1 effect`; ước tính **120–150** dòng (đề xuất — chưa đo) | **Không** tự thêm tệp; nếu vẫn vượt ⇒ dừng, báo ORCH (xem §17.7 #2) |

### 17.7 Lệch phát hiện (arch **KHÔNG** sửa `10-pos.md`)

| # | Chỗ | Vấn đề | Đề nghị | Trạng thái |
|---|---|---|---|---|
| 1 | 10-pos §1.2 (bảng tách) | Vòng 1 từng cho phép `terminal/TotalsRow.tsx` bên cạnh "đúng 7 tệp"/BR-01; `10-pos` **đã** xoá vế đó và chốt Row trong `PaymentPanel` | `01` giữ **Row ở lại `PaymentPanel.tsx`** (đã chốt §17.2); không tạo `TotalsRow.tsx` | **Đóng** — docrev vòng 2 P3 #6 |
| 2 | 10-pos §4.1 | Ghi "phím tắt … ở hook `usePosShortcuts` (sau `U50-2`)", nhưng §1.2/BR-01 chỉ cho **1 hook** `usePosTabs` + đúng 7 tệp ⇒ hook thứ 2 là tệp thứ 8 | `U50-2` giữ **một** effect `window` keydown **trong `PosTerminal.tsx`**; nếu `U50-3` cần đặt tên, dùng hàm cục bộ **trong cùng tệp** (không thêm tệp) hoặc mở `D-xx` sửa phạm vi tệp | **Đóng** — docrev P2 #2 + `D-391` (giữ một effect `keydown` trong `PosTerminal.tsx:547-585`) |
| 3 | 10-pos §2 hàng "Dải tab hoá đơn" | Ghi "`D-354` (38) **không** áp (đó là `PageTabs`)", nhưng `D-354` chốt **`Tabs` T1** cao `calc(var(--control-h)+2px)` = 38/34 và `PageTabs` chỉ **dùng lại**; `U50-3` thay `div` 34px bằng `Tabs` sẽ mặc định **38** | `U50-3` dùng `Tabs` mặc định **38 comfortable / 34 compact**, **không** override 34; rebaseline `12-pos-bill.png` **đúng một lần** ở `U50-3`. `ux` sửa câu `D-354` trong `10-pos` | **Đóng** — `D-389` |
| 4 | 10-pos §1.2/§6.4 (Q4) | Chữ ký `rowProps` là `HTMLAttributes<HTMLTableRowElement>` — TypeScript **không** cho key `data-*` trên kiểu này ⇒ caller phải `as`, dễ mất an toàn kiểu | Mở rộng kiểu như §17.4 (`& Record<string, string \| number \| undefined>`); `ds` làm ở `U50-3` | **Đóng** — `D-390` (đúng chữ ký §17.4) |
| 5 | 10-pos BR-06/BR-15–BR-18 vs §8.1 | BR-06 đòi F9/F10 **bỏ qua khi tab `saving`** (hành vi mới), trong khi §8.1 yêu cầu `U50-2` **0 hành vi** | `U50-2`: giữ **nguyên** hành vi hiện tại (không thêm guard single-flight); BR-06/BR-15–18 chỉ làm ở `U50-3`; test ở `U50-4` | **Đóng** — docrev P3 #21 + `D-391` ① (single-flight ở `U50-3`) |
| 6 | docrev P3 #18 (vòng 1) → P2 #1 (vòng 2) — §3.7 `10-pos` | "Đang mở quầy…"/`aria-busy` khi đọc IndexedDB nhưng hook chưa có cờ loading (vòng 1) | Hai tài liệu **đã khớp**: hook sở hữu `dangTai` tường minh (`useState(true)`, `false` trong `finally`) ở §17.2/§17.3; `10-pos` §1.2/§3.7/§8.1/§8.4 đã theo. `U50-2` không render khối loading (0 pixel), `U50-3` mới dùng | **Đóng** — docrev vòng 2 P2 #1 |
| 7 | docrev P3 #19 — §17.2 | `PaymentPanel` thiếu `capNhat`; `CashSessionBar` thiếu `warehouseId` cho `POST /sessions/open` | Đã thêm vào bảng props; rà khép kín 5 khối còn lại (§17.2 note "Bảng props trên là khép kín") | **Đóng** — §17.2 |
| 8 | docrev P3 #23 — §3.2 `10-pos` | Nguồn `PosHeader` vòng 1 ghi `:602-637`, thiếu 2 dải thông báo `:639-649` | `01` §17.1/§17.2 ghi `:602-649`; `10-pos` §3.2 **đã** sửa cùng số dòng | **Đóng** — docrev vòng 2 P3 #7 |

### 17.8 Bàn giao `U50-2` — thứ tự tách an toàn & điều kiện xanh

**Thứ tự (mỗi bước 1 commit, revert được độc lập):**

1. **Hook trước:** tạo `terminal/usePosTabs.ts`, chuyển state/effect/hàm §17.2 #1; `PosTerminal.tsx` gọi hook nhưng **giữ
   nguyên** JSX. Chạy `pnpm --filter @ecommerce/admin-web typecheck` + `test` + visual ⇒ ảnh **0 px**.
2. **Khối không phụ thuộc:** `PosHeader`, `CashSessionBar` (kèm form + `moCa`/`ketCa`), `InvoiceTabs` — chỉ props, không state
   chéo. Visual lại **0 px**.
3. **Khối có state cục bộ:** `ProductSearchPanel` (mang `q/ketQuaTim/dangTim` + effect + bấm-ra-ngoài; `inputRef` từ root),
   `CartPanel` (thuần props), `PaymentPanel` (mang khách + `Row`).
4. **Rút gọn root:** xoá import/state chết, giữ `session/moKetCa/4 ref/1 effect keydown`; `wc -l components/pos/PosTerminal.tsx`
   ≤ 120; `rg` đủ selector.
5. **Chốt:** `pnpm lint` · `pnpm typecheck` · `pnpm test` · visual **không** `--update` · E2E POS 8 luồng.

**Phân kỳ bắt buộc (0 hành vi ở `U50-2`):** `U50-2` **không** render khối `dangTai` ("Đang mở quầy…"), **không** thêm
`Ctrl+Enter`/`Ctrl+Shift+Enter`, **không** đổi dải tab `div` 34px, **không** thêm `ToggleGroup`. `U50-3` mới làm: `Tabs` mặc định
**38 comfortable** + rebaseline `12-pos-bill.png` đúng 1 lần (`D-389`), `Ctrl+Enter`=Lưu/`Ctrl+Shift+Enter`=Lưu+in + single-flight
`D-391`, 3 chế độ quét `D-387`, `aria-busy` + câu loading (`10-pos` §3.7).

**Điều kiện xanh (bắt buộc, đo bằng lệnh):**

- **0 pixel:** `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts` ⇒ `12-pos-bill.png`,
  `13-pos-bill-list.png`, `14-pos-return.png` khớp baseline **không** `--update`; `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/`
  **rỗng**.
- **0 hành vi:** `pnpm --filter @ecommerce/admin-web test` **không giảm** — mốc đang dùng: **≥ 121** ca (số đo `D-384` ⑥ (ii),
  N169); E2E 8 luồng xanh (`tools/kiem-tat-ca.ps1 -DayDu`).
- **Đúng phạm vi:** `git diff --diff-filter=A --name-only "$BASE"...HEAD -- apps/admin-web | rg -v '\.(test|spec)\.'` = đúng 7
  tệp `terminal/*` (đồng bộ BR-01 mới của `10-pos`; test/spec của chính 7 khối **được phép** thêm — nếu không lọc, `U50-2`
  buộc thêm test sẽ đỏ oan);
  `wc -l PosTerminal.tsx` ≤ 120; `rg -n "data-pos-(dong|tab|tab-active|tab-moi|dong-bo)|nh-card" apps/admin-web/components/pos`
  đủ mọi selector ở §17.1 #3; `rg -n 'addEventListener\("keydown"' apps/admin-web/components/pos` = **1**.
- **Một cửa IndexedDB:** `rg -n "docTabs|luuTab|xoaTab|docOutbox|dayVaoOutbox|xoaOutbox" apps/admin-web/components/pos` chỉ ra
  `terminal/usePosTabs.ts`.
- **0 gói / 0 API:** `git diff --exit-code "$BASE"...HEAD -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml
  packages/api-client/schema.d.ts`; `pnpm gen:api` rồi `git diff --exit-code packages/api-client/schema.d.ts`.
- **Không chạm:** `packages/ui/**`, `app/[business]/layout.tsx`, `app/[business]/pos/**/page.tsx`, `lib/pos.ts`, `e2e/**`.

**Đường lùi:** `U50-2` chỉ đổi cấu trúc tệp trong `apps/admin-web/components/pos/**`, không chạm DB/schema/API/ảnh ⇒ `git revert`
từng commit (hook → khối) đưa về monolith; ảnh không cần sinh lại vì baseline chưa từng đổi.

Mục này **không** sửa [10-pos.md](10-pos.md) — `arch` chỉ báo. `UI-50-Q2` **đã chốt** `D-388` (a): giữ shell, POS lấp đầy `main`;
`UI-50-Q1` chốt `D-387`; Q3/Q4/Q5 chốt `D-389`/`D-390`/`D-391`. Các mục lệch §17.7 đã đánh dấu trạng thái đóng theo docrev vòng 1
+ các `D-387…D-391`.

---

## §18. Quản trị UI — `WP-51` (bổ sung N176)

> **Phạm vi.** `WP-51` là hàng cuối chuỗi `ui-1`: bật luật ESLint **mức lỗi**, gỡ lớp tương thích `.nh-*`, audit toàn bộ, viết
> tài liệu đóng góp, và chuẩn bị bản vá CI cho **người** áp. Mục này chốt phần `arch` phải quyết để `ds` (`U51-2`),
> `qa`/`a11y`/`rev` (`U51-3`), `ops` + ORCH (`U51-4`) và người (`U51-n`) không quyết lại: **ranh giới luật, thứ tự bật để
> `pnpm lint` xanh, kiểm kê `.nh-*`, miễn trừ hợp lệ, audit, bản vá CI, rủi ro/đường lùi**. **Không** lặp đặc tả thị giác,
> **không** đổi số đo/ảnh/BR, **không** viết code. Dẫn chứng đo 03/12/2026 trên nhánh `feat/ui-wp51-quan-tri` (cắt từ
> `origin/tich-hop/ui`, cây sạch tại `2bc865b`). Phiên N176: **0 tệp code đổi**. Hàng liên quan:
> [bang-phien-ui-1.md](../agents/bang-phien-ui-1.md) dòng `U51-1…U51-n`.

### 18.1 Đầu vào đo được & phân vai

| Hạng mục | Số đo N176 | Nguồn / lệnh |
|---|---|---|
| Route trang | **28** `page.tsx` (27 chụp được sau `app/page.tsx` chỉ `redirect`) | `find apps/admin-web/app -name page.tsx` → 28; §7.3 |
| Ảnh route | **27** PNG đánh số `02`–`28` (+ `en-02`/`en-03`, ảnh story) | `apps/admin-web/e2e/visual/__screenshots__` |
| Lint admin-web | **0 error / 9 460 warning** | N174 handover; `apps/admin-web/eslint.config.mjs:20-32,85` |
| Lint gói `@ecommerce/ui` | **0** (đã `--max-warnings=0`) | `packages/ui/package.json:18` |
| `.nh-*` trong app code | **39** tham chiếu / **19** tệp | §9.2 |
| hex literal trong app code | **4** dòng | `components/inventory/Badges.tsx:38,40,65,66` |
| deep import `@ecommerce/ui/src` | **0** | `rg -n '@ecommerce/ui/src' apps packages` |
| Primitive / pattern trong gói | 36 primitive · 43 pattern | `ls packages/ui/src/primitives`, `ls packages/ui/src/patterns` |

**Phân vai (không chồng vùng ghi):** `ds` = `U51-2` (ESLint + gỡ `.nh-*` + báo cáo bundle) · `qa`/`a11y`/`rev` = `U51-3`
(audit, axe, so ảnh, E2E, review) · `ops` + ORCH = `U51-4` (bản vá CI + `-DayDu` + `07` §13) · **người** = `U51-n` (áp CI,
sửa [04](../nhanh/04-web-admin-nextjs.md) §1 theo `docs/inbox/UI-51-de-xuat-04`, ký biên bản, merge `tich-hop/ui` → `main`).
Tài liệu đóng góp ở `docs/ui/` (tệp README: cách thêm component, checklist review UI) do vai **`ux`** viết song song ở `U51-1`;
mục này chỉ **tham chiếu**, không chép.

### 18.2 ESLint mức lỗi — `U51-2`

**Hiện trạng (đo).** `apps/admin-web/eslint.config.mjs` gom mọi luật vào `allRules` rồi `toWarn(allRules)` ở `:85`; `toWarn`
(`:20-32`) đổi mọi mức về `warn` (trừ `off`), comment ghi "nâng `error` ở `WP-51`". `pnpm lint` = `eslint .`
(`apps/admin-web/package.json:11`), **không** `--max-warnings` ⇒ hiện `exit 0` dù 9 460 cảnh báo. `packages/ui` đã ở mức
`error` (`packages/ui/eslint.config.mjs:41-63`) và `--max-warnings=0` (`package.json:18`).

**Luật chốt cho `U51-2`:**

| # | Luật | Phạm vi | Mức đích | Miễn trừ (bắt buộc nêu) | Vi phạm hiện tại |
|---|---|---|---|---|---|
| L1 | cấm `<button>` thô | `apps/admin-web/app/**`, `components/**` | `error` | không | **10** |
| L2 | cấm `<input>` thô | như trên | `error` | `type="hidden"` (plumbing form GET/server action); native `type="checkbox"` trong `<form method="get">` | **13** (7 hidden, 2 checkbox) |
| L3 | cấm `<select>` thô | như trên | `error` | `<select>` **trong `<form method="get">`** (giữ lọc không-JS); select controlled ngoài GET ⇒ `Select` primitive | **23** |
| L4 | cấm màu literal `#hex`/`rgb(`/`rgba(`/`hsl(` | `apps/admin-web/app/**`, `components/**` | `error` | `className`/`style` dùng `var(--…)` **được phép** (không phải màu literal) | **4** |
| L5 | `no-restricted-imports` deep import `@ecommerce/ui/src/**` | app + gói | app nâng `warn` → `error` | không | **0** |
| L6 | `no-restricted-imports` gói (`@/`, api-client, next-intl, deep) | `packages/ui` | giữ `error` | — | **0** |

**Vì sao miễn trừ L2/L3:** các filter form đang là `<form method="get">` với `name` + `defaultValue` (ví dụ
`components/inventory/StockBalancesView.tsx:140` `name="warehouseId"`, `components/order/OrderFilterForm.tsx:64` `name="type"`).
`Input` primitive là `<input>` thuần (server-render được, giữ `name`/`type`) nên **thay được** input GET; nhưng `Select` primitive
là Radix (client) nên **không** giữ được lọc no-JS ⇒ native `<select className="ui-input">` được miễn trừ (**đã chốt (a) — `D-400`**). Select controlled cần
đổi sang `Select` (**7**): `components/inventory/BillForm.tsx:391,418,431` + `components/pos/terminal/PaymentPanel.tsx:292` +
`components/notification/TemplateTable.tsx:190,206,222` (3 vị trí sau là `value`+`onChange`, không có `<form>` bao ngoài).

**Thứ tự bật để `pnpm lint` vẫn xanh (bắt buộc, mỗi bước 1 commit):**
1. Thêm L1–L5 ở mức **`warn`** + đếm **vi phạm ESLint** (không đếm raw) để đối chiếu bảng trên. `pnpm lint` vẫn `0 error`.
2. Sửa hex `Badges.tsx:38,40,65,66` → `var(--success-soft)`/`var(--danger-soft)`/`var(--warning-soft)`; thay `<button>` (10) bằng
   `Button`/`IconButton`; thay `<input>` cần đổi (4 input thường + 1 checkbox ngoài GET) bằng `Input`/`Checkbox`; thay **7** select
   controlled bằng `Select`.
3. **Chỉ khi số vi phạm ESLint của L1–L5 = 0** (miễn trừ đã mã hoá trong cấu hình): nâng L1–L5 lên **`error`**. `pnpm lint` phải `0 error`.
4. Chạy visual **không** `--update`. **Không** giả định "0 ảnh": hình học `.nh-*` ≠ primitive (§18.3) ⇒ chỉ 0 ảnh **khi đã bù class**
   (phương án (i)); nếu chọn (ii) thì ảnh đổi nằm trong danh sách `U51-3` + `D-xx`. **Đã chốt (i) — `D-401`.** E2E 8 luồng xanh.
5. **Không** nâng `jsx-a11y`/`react-hooks` (9 460 cảnh báo) lên `error` ở WP này — nợ a11y để đợt sau (`UI-51-AQ2`). **Đã chốt (a) — `D-398`.**

**Số raw kỳ vọng sau bước 2 (đây là miễn trừ hợp lệ, KHÔNG phải vi phạm):** `<button>` **0** · hex **0** · `<input>` **8**
(7 `type="hidden"` + 1 checkbox trong GET) · `<select>` **16** trong `<form method="get">` (23 − 7 controlled đã đổi). Cổng đúng là
**số vi phạm ESLint = 0**, không phải `rg` raw = 0.

**Điều kiện xanh (đo bằng lệnh):**
```
pnpm --filter @ecommerce/admin-web exec eslint . -f json   # L1–L5: 0 vi phạm (miễn trừ đã mã hoá)
rg -o '<button' apps/admin-web/app apps/admin-web/components --glob '*.tsx' --glob '!**/*.test.*' | wc -l     # 0 (không miễn trừ)
rg -n '#[0-9a-fA-F]{3,8}' apps/admin-web/app apps/admin-web/components --glob '*.tsx' | wc -l                # 0
pnpm --filter @ecommerce/admin-web lint   # exit 0, 0 error
pnpm --filter @ecommerce/ui lint          # exit 0 (max-warnings=0)
```
**Đường lùi:** luật là cấu hình, không chạm DB/API; `git revert` commit ESLint đưa về `warn`. Gỡ `.nh-*` lùi bằng
`git revert` commit tương ứng (§18.3).

### 18.3 Gỡ `.nh-*` — `U51-2` (`.nh-card` có thể tới `U51-3` theo `AQ1(a)`/`D-397`)

Kiểm kê đầy đủ ở §9.2 (39 ref / 19 tệp). Ánh xạ + **hình học thực tế** (đo N176 — `.nh-*` **không** cùng số đo với primitive):

| Lớp | Thay bằng | Hình học thực tế (N176) | Ghi chú |
|---|---|---|---|
| `.nh-btn` / `.nh-btn-primary` | `Button` (`variant="secondary"`/`"primary"`, `size="md"`); `<Link className="nh-btn">` ⇒ `Button asChild` + `Link` | `.nh-btn` padding `0 14px`, nền `--surface` ⇒ khớp **`Button secondary`** (không phải `outline`); `Button` md padding `0 var(--space-3)` = **12px** | 18 ref / 12 tệp; nhiều là link |
| `.nh-input` | `Input` (giữ `type`/`name`); `<select className="nh-input">` controlled ⇒ `Select` | `.nh-input` padding `0 10px`, viền `--border`; `Input` padding **12px**, viền `--border-strong` ⇒ lệch hình học | 13 ref / **6** tệp |
| `.nh-card` | `Card` | `.nh-card` **không** padding/bóng; `Card` padding `--space-4` (16px) + `--shadow-sm`. Token nền/viền hai bên **bằng nhau** (`--surface`/`--border` ≡ `--surface-card`/`--border-card`) ⇒ khác **hình học**, không khác token | 8 ref / 6 tệp; **bị giữ bởi selector** |
| `.nh-table` | `Table`/`DataTable` (đã dùng) | — | **0 ref**; xoá CSS `globals.css:71-95` an toàn |
| `.tabular` | giữ (utility `tabular-nums`) | — | không phải design token |

**Ràng buộc selector (quan trọng):** `e2e/tests/04-ban-le.spec.ts:41` dùng `div.nh-card` để tìm ca POS; `test/ui50-pos.test.ts:230-241`
assert chuỗi `nh-card` còn trong `components/pos`. Vì `arch` **không** sửa `e2e/**`/`test/**` (vùng `qa`), `U51-2` **không thể**
xoá `.nh-card` khỏi `components/pos` khi chưa có bước của `qa`. Phương án: **(a)** giữ `.nh-card` như alias tương thích trên đúng
các container POS ở `U51-2` (chỉ xoá `.nh-btn/.nh-input/.nh-table`), `qa` migrate `div.nh-card` → `data-testid`/`.ui-card` ở
`U51-3` rồi mới xoá **toàn bộ** `.nh-card`; **(b)** giữ tới `U51-n`. Khuyến nghị **(a)** — `UI-51-AQ1` (§18.8). **Đã chốt (a) — `D-397`.**

**Điều kiện 0 pixel — chỉ đạt khi đã bù hình học.** Vì số đo lệch (bảng trên), đổi class trần sẽ đổi ảnh nhiều route. Hai phương án
(chọn một — `UI-51-AQ5` §18.8): **(i)** thêm class bù ở bước chuyển (`px-[14px]`/bỏ padding `Card`/`border` phù hợp) để giữ đúng
pixel ⇒ visual **0 ảnh**; **(ii)** chấp nhận đổi ảnh, đưa route vào `expectedSnapshotChanges` của `U51-3` + `D-xx`. **Đã chốt (i) — `D-401`.**
Bắt buộc `playwright test -c e2e/visual/playwright.visual.config.ts` **không** `--update` và
`git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` **rỗng** — rỗng **chỉ đúng khi** chọn (i). Không được tin
"cùng token/số đo".

### 18.4 Audit toàn bộ — `U51-3`

- **Phạm vi route:** **27** route chụp được (28 `page.tsx` − 1 redirect). **37** là số **kế hoạch** Nhanh cần chuyển, không phải
  số route đã dựng ([00-kiem-ke.md](00-kiem-ke.md) §2.4). Audit **không** được đỏ vì chênh 37/27; ghi rõ "27/37, 10 route chưa dựng".
- **Ma trận:** 27 route × {sáng, tối} × {`vi`, `en`} × axe (0 P1); cộng Storybook (primitive/pattern) axe.
- **Cơ chế theme tối (bắt buộc trước khi audit tối):** `app/globals.css:1-3` hiện chỉ `@import "@ecommerce/ui/tokens.css"`,
  **chưa** nạp `theme.css` (chỉ Storybook nạp). `U51-3` phải, **sau khi** `.nh-card` đã migrate theo `AQ1(a)`/`D-397`: (1) thêm
  `@import "@ecommerce/ui/theme.css"` vào `globals.css`; (2) flip `DARK_THEME_ENABLED` (`packages/ui/src/lib/theme.ts:17`, hiện
  `false`). Thiếu bước này, bật cờ vẫn ra giao diện sáng ⇒ axe/ảnh tối vô nghĩa. **Ai làm:** bước nạp `theme.css` + flip cờ do
  **`fe`** (hoặc `ds` cho `packages/ui/**`) thực hiện; `qa` chỉ audit/so ảnh — `qa` không ghi được `app/globals.css` hay
  `packages/ui/src/lib/theme.ts` theo `.claude/scopes.json`. Không làm ở `U51-2`.
- **Nhánh `AQ1(b)` (giữ `.nh-card` tới `U51-n`):** audit tối `U51-3` vẫn chạy được cho phần còn lại (`.nh-btn/.nh-input/.nh-table`
  đã gỡ); `.nh-card` là **ngoại lệ ghi nợ**, không chặn audit. Nếu decider chọn khác (hoãn audit tối) thì ghi `D-xx` — mục này
  **không** tự chốt thay decider. **Đã chốt (a) — `D-397`**; nhánh (b) chỉ còn là hồ sơ.
- **So ảnh:** bộ 27 route + `en-*` + story; chỉ ảnh trong danh sách `expectedSnapshotChanges` của `U51-3` được rebaseline.
- **E2E/Playwright:** 8 luồng + visual + story; `pnpm --filter @ecommerce/admin-web e2e`.
- **Rev:** `rev` PASS P1=0; a11y PASS P1=0 (P2/P3 ghi nợ).
- **Điều kiện xanh:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` exit 0; axe 0 P1; E2E xanh; visual khớp baseline.

### 18.5 Bản vá CI — `U51-4` (cho NGƯỜI áp)

`ops` soạn tệp `docs/ops/UI-51-ci-patch` (đuôi .md) mô tả **đề xuất** thêm vào `.github/workflows/ci.yml` — **không** sửa
`ci.yml` (vùng của ORCH/người). Nội dung tối thiểu:

| Bước | Lệnh | Chặn khi |
|---|---|---|
| lint | `pnpm -r --if-present lint` | error > 0 (app) · warning > 0 (gói) |
| storybook | `pnpm --filter @ecommerce/ui build-storybook` | build lỗi |
| so ảnh | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts` | ảnh lệch |
| axe | bước khẳng định trên `axe-summary.json` (`03-axe.spec.ts` nằm trong project `visual`; **không** có project tên `axe`) | `critical > 0` · `soRouteBoQua > 0` |
| bundle | `tools/kiem-ngan-sach-bundle.ps1` (`D-361`) + `next build` | vượt ngưỡng §8 |

Hiện `ci.yml` chỉ có `cong-15-buoc`, `openapi-drift`, `e2e-playwright` (đo N176) — bản vá bổ sung các job trên. **Đường lùi:**
người áp revert commit `ci.yml`; `ops` giữ tệp patch làm bản ghi. `U51-n` cập nhật `docs/ops/UI-51-deploy` (đuôi .md) có đường lùi
trước khi mở PR xếp chồng theo WP (`D-404` ②).

- **Cập nhật N180 (03/12/2026):** dạng bản vá cuối cùng — job `ui-cong` **hay** chỉ bước `11b` trong `cong-15-buoc` — cùng
  ngưỡng axe **`critical = 0` + `soRouteBoQua = 0`**, chờ `decider` ghi `D-xx`; so sánh hai dạng và nơi chốt ở
  [11-ci-linux.md](11-ci-linux.md) §3.2. Bản vá **bị hoãn** sang `WP-52` (`D-404` ③); merge `main` theo **PR xếp chồng từng WP**
  (`D-404` ②), không một PR gộp `tich-hop/ui` → `main`.

### 18.6 Rủi ro riêng — `R46…R52` (nối §11/§17.6)

| # | Rủi ro | Dấu hiệu | Giảm thiểu | Đường lùi |
|---|---|---|---|---|
| R46 | Bật L1–L5 `error` khi còn vi phạm ⇒ `pnpm lint` đỏ | lint exit 1 | Bật `warn` trước, chỉ nâng `error` khi **số vi phạm ESLint = 0** (miễn trừ đã mã hoá; §18.2) | revert commit ESLint |
| R47 | Gỡ `.nh-card` làm đỏ E2E/test qa | `04-ban-le.spec.ts:41` fail; `ui50-pos.test.ts` fail | Giữ `.nh-card` alias tới khi qa migrate (`UI-51-AQ1`) | hoàn class `.nh-card` |
| R48 | Đổi native `<select>` trong GET form ⇒ mất lọc no-JS | form GET không đổi URL khi tắt JS | Miễn trừ L3 cho `<select>` trong `<form method="get">` | trả native `<select className="ui-input">` |
| R49 | `.nh-card` → `Card` đổi **hình học** (padding `--space-4` 16px + `--shadow-sm`), không đổi token nền/viền ⇒ ảnh lệch | visual diff > 0.001 | Bù class hình học hoặc đưa ảnh vào danh sách `U51-3` (`UI-51-AQ5`); token nền/viền hai bên **bằng nhau** | trả `.nh-card`; không rebaseline |
| R50 | Audit 37/27 sai kỳ vọng | testplan đỏ vì "thiếu 10 route" | Ghi rõ 27 route thật; 37 là kế hoạch ([00-kiem-ke.md](00-kiem-ke.md) §2.4) | sửa testplan |
| R51 | Bản vá CI bị áp khi chưa xanh | job mới đỏ trên `tich-hop/ui` | Chỉ áp ở **WP-52** sau `U52-4` `-DayDu` exit 0 (`D-404` ③); người áp | revert `ci.yml` |
| R52 | `next-auth` beta vỡ khi nâng `next` (giữ từ R5) | type/runtime auth lỗi | ghim `5.0.0-beta.32`; nâng chỉ khi `D-xx` | hạ `next`/`next-auth` |

**Đường lùi tổng:** chuỗi vẫn trên `tich-hop/ui` chưa vào `main`; `WP-51` chỉ đổi cấu hình + lớp trình bày, **không** migration/schema/API.
Mỗi bước là commit riêng ⇒ revert theo bước. Không đổi `pnpm-lock.yaml` trừ khi có `D-xx` (hiện 0 gói mới).

### 18.7 Điều kiện xanh tổng (máy kiểm)

- `pnpm -r --if-present lint` → app `0 error`, gói `0 warning`.
- `pnpm --filter @ecommerce/admin-web typecheck` · `test` (không giảm) · `e2e` (8 luồng).
- `playwright test -c e2e/visual/playwright.visual.config.ts` **không** `--update`; `git status` ảnh rỗng (chỉ khi đã bù hình học — §18.3).
- **Theme tối (trước ma trận tối):** `app/globals.css` đã `@import "@ecommerce/ui/theme.css"` + `DARK_THEME_ENABLED = true`
  (`packages/ui/src/lib/theme.ts:17`), làm **sau** khi `.nh-card` migrate theo `AQ1(a)` — **đã chốt (a) — `D-397`**. Nếu `AQ1(b)`: vẫn
  audit tối cho phần còn lại với `.nh-card` ghi nợ, hoặc hoãn theo `D-xx` — nhánh (b) chỉ còn là hồ sơ, không tự chốt thay decider.
- `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` exit 0.
- `pwsh -File tools/kiem-link-tai-lieu.ps1` PASS; `npm --prefix tools run check:mermaid` 0 lỗi.

### 18.8 Câu hỏi mở (chuyển `decider`/người — chi tiết ở khối JSON trả về)

| # | Câu hỏi | Lựa chọn (chốt) | Khuyến nghị | Trạng thái (M2) | Cần |
|---|---|---|---|---|---|
| `UI-51-AQ1` | `.nh-card` bị `qa` giữ bằng selector `div.nh-card` — xoá thế nào? | (a) **giữ alias `.nh-card` ở `U51-2`, `qa` migrate selector ở `U51-3` rồi xoá**; (b) giữ tới `U51-n` | **(a)** — không phá E2E/test qa; `U51-2` vẫn xoá `.nh-btn/.nh-input/.nh-table` | **TẠM CHỐT (DEC) — `D-397`** · chốt **(a)** | DEC |
| `UI-51-AQ2` | Có nâng `jsx-a11y`/`react-hooks` lên `error` ở `U51-2` không? | (a) **không, giữ `warn`**; (b) nâng hết | **(a)** — 9 460 cảnh báo sẽ thành đỏ; a11y là đợt riêng | **TẠM CHỐT (DEC) — `D-398`** · chốt **(a)** | DEC |
| `UI-51-AQ3` | [04](../nhanh/04-web-admin-nextjs.md) §1 lệch thực tế (`react-query`/`nuqs`/`Recharts`/`Tiptap`/`dayjs`/`shadcn`, table v8→9, `next-auth` beta): sửa tài liệu hay cài gói? | (a) **sửa `04` theo thực tế**; (b) cài gói cho khớp | **(a)** — 0 bên dùng; cài gói là 0 bên gọi + tăng bundle | **TẠM CHỐT (DEC) — `D-399`** · chốt **(a)**; **người xác nhận ở `U51-n`** | người |
| `UI-51-AQ4` | Native `<select>` trong `<form method="get">` có được miễn trừ L3? | (a) **có, `className="ui-input"`**; (b) cấm, đổi sang `Select` | **(a)** — giữ lọc no-JS; `Select` là Radix client | **TẠM CHỐT (DEC) — `D-400`** · chốt **(a)** | DEC |
| `UI-51-AQ5` | `.nh-*` → primitive **lệch hình học** (padding/viền/bóng, §18.3) — xử lý ảnh ở `U51-2` thế nào? | (i) **thêm class bù giữ đúng pixel**; (ii) chấp nhận đổi ảnh, đưa route vào `U51-3` + `D-xx` | **(i)** — giữ cam kết "0 pixel" của `U51-2`; đổi ảnh là quyết định thị giác của người | **TẠM CHỐT (DEC) — `D-401`** · chốt **(i)** | DEC |

Cả 5 là **TẠM CHỐT** của `decider` (`reviewBefore = release`): **chưa phải người ký — xem lại trước release** (đúng `M2`). Riêng
`UI-51-AQ3` vẫn cần **người** xác nhận khi sửa `04` §1 ở `U51-n`; `arch` **không** tự sửa `04`.


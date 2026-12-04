# UI-52 — Phân tích nợ ngân sách bundle (hàng `U52-b1`)

> Vai `arch`, phiên N187, chuỗi `ui-2`, nhánh `feat/ui-wp52-ci-linux`. Đầu vào: số CI Linux thẩm quyền của
> `D-411` ② + phân bổ chunk của bản build Windows cục bộ (chỉ dùng **tỉ lệ**, không dùng số tuyệt đối).
> Đích: đặc tả do `ux` viết trong thư mục docs/ui, tên `12-bundle` (tệp chưa tồn tại ở thời điểm phân tích này).
> Không sửa code, không thêm gói, không đổi ngưỡng 200 KiB.

## 0. Kết luận trước

1. Nguyên nhân gốc **không phải** "Next tree-shake kém" nói chung, mà là **hai barrel cộng dồn**:
   (a) `packages/ui/src/index.ts` re-export toàn bộ T1/T2/T3 (582 dòng) và mỗi module component đều
   `import "./X.css"`; (b) mọi primitive Radix import từ **index của gói meta `radix-ui`**, mà index này dùng
   `import * as` cho **toàn bộ** primitive. Hệ quả: mọi route nạp ~186,5 KB gzip barrel, trong đó phần lớn không dùng.
2. Ba việc **bắt buộc**, theo thứ tự: (A) `exports` con cho `@ecommerce/ui` + cấm import barrel trong
   `apps/admin-web`; (B) đổi import Radix sang **đường dẫn con** `radix-ui/<primitive>`; (C) đưa form kit
   (RHF/Zod) và overlay không cần first paint ra khỏi first load bằng entry con + `next/dynamic`.
3. Ước tính trung tâm (đã gồm lazy `ColumnChooser`/`Timeline`/`Select` ở §4.4): 9 route về **196–203 KB**;
   7/9 dự kiến < 200 KB; `notifications/queue` ~200,4 KB và `inventory/bill` ~202,6 KB sát/trên ngưỡng.
   Đơn giản hoá shell (−4,3 KB) đưa 9/9 đạt nhưng đổi BR-07/BR-18 ⇒ cần `ux`/`decider` chốt. **Không nâng
   ngưỡng**; nếu `U52-b3` vẫn > 200 KB thì dừng và hỏi người về ngoại lệ có thời hạn (`D-411` ④).
4. Ảnh chuẩn dự kiến đổi: **RỖNG** (danh sách tệp = `[]`). Chi tiết điều kiện ở §7.

## 1. Bằng chứng đo

### 1.1 Số CI Linux thẩm quyền (`D-411` ②)

Run `47340026603`, commit thử `fe05c8f`, bước `[12] -DayDu`, ngưỡng `204800 B`:

| Route | First Load JS (B) | Vượt ngưỡng |
|---|---:|---:|
| `product/item` | 317494 | +112694 |
| `inventory/bill` | 322489 | +117689 |
| `order/manage` | 319382 | +114582 |
| `customer/list` | 317936 | +113136 |
| `pos/bill/list` | 319993 | +115193 |
| `promotion` | 319591 | +114791 |
| `notifications/queue` | 321385 | +116585 |
| `notifications/batches` | 320905 | +116105 |
| `notifications/templates` | 319916 | +115116 |

9 route chênh nhau ≤ 5 KB ⇒ phần dùng chung chiếm gần hết. Đây là **số thẩm quyền**; mọi ước tính dưới đây
neo vào số này.

### 1.2 Phân bổ chunk (bản build Windows cục bộ, chỉ dùng tỉ lệ)

`product/item` Windows = 317999 B ≈ CI 317494 (lệch 0,16%). Tổng chunk gzip:

| Nhóm | Byte | Tỉ lệ |
|---|---:|---:|
| Framework/infra (react-dom 54248, app-router 46186, next-intl client 12439, twMerge+cva+clsx 10575, nav 3478, webpack+main 2227) | 129153 | 40,7% |
| Chunk `9793` — barrel `@ecommerce/ui` phần primitive + thư viện | 140971 | 44,4% |
| Chunk `2441` — barrel `@ecommerce/ui` phần pattern/template | 45557 | 14,4% |
| Route ripple | 2318–5063 | ~1% |
| **Hai barrel** | **186528** | **58,8%** |

Module lớn trong `9793` (estGz): react-hook-form **12212**, sonner **10538**, react-day-picker **10404**,
`@floating-ui` **8180**, TanStack Table **7590**, Radix Select **6499**, NavigationMenu **4622**,
Menu/Dropdown **4374**, ScrollArea **4373**, Toast **3621**, cmdk **3591**, Slider **3338**,
date-fns ~**5000**, Radix Form **2620**, Tooltip **2641**, HoverCard **1441**, PasswordToggle **1426**,
Checkbox **1300**, Switch **1189**, RadioGroup **1802**, Dialog **1741**, Accordion **1371**, Tabs **817**,
Collapsible **764**, Avatar **752**, ToggleGroup **837**, Progress **610**, Toolbar **617**, …
(92 module). Không có component nào trong `packages/ui/src` import NavigationMenu / ScrollArea / Slider /
HoverCard / OneTimePasswordField / PasswordToggleField / Toolbar / AspectRatio — nhưng chúng **có mặt**
trong chunk. Đó là dấu vết trực tiếp của lỗi (b) ở §0.

Module lớn trong `2441` (estGz): DataTable 3222, ImportWizard 2818, FileUpload 1976, TemplateEditor 1703,
TreeView 1696, EditableGrid 1635, ImageGallery 1427, FilterBar 1267, CascadeSelect 1256, Combobox 1109,
Timeline 968, QuantityInput 957, DatePicker 892, StatCard 889, BulkActionBar 859, MoneyInput 835,
Select 831, Wizard 803, DropdownMenu 783, SelectAsync 767, ColumnChooser 758, TreeSelect 755,
PageSkeleton 680, ConfirmDialog 670, DateRange 645, Pagination 615, Table 606, ExportButton 559,
Form/FormProvider 514, Progress 463, Drawer 458, UserMenu 439, Topbar 400, BusinessSwitcher 391, …

## 2. Vì sao `sideEffects` + barrel vẫn không tree-shake

`packages/ui/package.json:6-13` đã có `"sideEffects": ["**/*.css"]` và `exports` chỉ có `"."` + 2 CSS.
`apps/admin-web/next.config.ts:11` khai `transpilePackages: ["@ecommerce/ui"]`.

- **R1 — CSS giữ cả module.** Mỗi component đều `import "./X.css"` (ví dụ `Form.tsx:30`, `DataTable.tsx:46`,
  `Sidebar.tsx:19`). Webpack coi module có side effect (import CSS) là **không thể bỏ**, kể cả khi export
  không được dùng. Vì vậy re-export trong `index.ts` biến "cả gói" thành reachable từ `ShellChrome`.
- **R2 — index `radix-ui` dùng `import * as`.** `radix-ui/dist/index.mjs:1-36` import **tất cả** primitive
  bằng namespace rồi mới `export {…}`. Chỉ cần một file import `{ Slot } from "radix-ui"`
  (`primitives/Button/Button.tsx:9`, `Link.tsx:8`, … 21 tệp) là toàn bộ primitive Radix vào graph.
  `radix-ui` **có** subpath `./*` (`radix-ui/package.json:19-28`) nên sửa được **không thêm gói**.
- **R3 — form kit bị kéo theo.** `patterns/Form/Form.tsx:12-22` import `react-hook-form`, `@hookform/resolvers`,
  `zod`; `patterns/FormItem/FormItem.tsx:17` import RHF. Route danh sách không dùng form kit, nhưng barrel giữ lại.
  (`lib/api-failure.ts:1` chỉ import **type** RHF ⇒ không phải nguồn runtime.)

Kết luận: `sideEffects` hiện tại **đúng và cần giữ** (CSS phải là side effect), nhưng **không đủ** vì vấn đề nằm ở
barrel + index Radix, không nằm ở khai báo sideEffects.

## 3. Bản đồ import thật của 9 route danh sách + shell

### 3.1 Shell dùng chung (mọi route dưới `/{business}`)

`app/[business]/layout.tsx:38-48` render `ShellChrome`; `components/shell/ShellChrome.tsx:7-16` import barrel:
`AppShell, BusinessSwitcher, Button, CommandPalette, Sidebar, Topbar, UserMenu, Density`.

| Thành phần shell | Phụ thuộc bắt buộc (ngoài React) |
|---|---|
| `AppShell` | không (thuần markup + `cn`) |
| `Topbar` | `Kbd` |
| `Sidebar` | `Tooltip` (Radix Tooltip/Popper), `Accordion` (Radix), `IconButton`, `Button`, storage |
| `BusinessSwitcher` | `DropdownMenu` (Radix menu), `Button` |
| `UserMenu` | `DropdownMenu`, `Button` |
| `CommandPalette` | `Dialog` (Radix dialog) + `cmdk` **đã lazy** (`CommandPalette.tsx:25,115`) |

⇒ Giữ: Radix Tooltip, Accordion, DropdownMenu, Dialog, Separator; `@floating-ui`; `next-intl` client;
`tailwind-merge`/`cva`/`clsx`. Không cắt được các mục này nếu giữ nguyên shell hiện tại.

`app/layout.tsx:43-49` **không** mount `ToastProvider`; toàn repo app không gọi `useToast`/`useApiErrorToast`
(chỉ story/e2e nhắc tới). ⇒ `sonner` 10,5 KB là dead weight trên **mọi** route, không riêng danh sách.

### 3.2 Từng route — export thật sự cần

| Route | Export `@ecommerce/ui` được dùng (client) | Ghi chú |
|---|---|---|
| `product/item` (`page.tsx:3-11`, `ProductFilterForm.tsx:5`, `ProductListTable.tsx:6-13`) | Button, EmptyState, ErrorState, PageHeader, PageTabs, Card, FormField, Input, Badge, DataTable, Pagination | loading.tsx: PageSkeleton |
| `inventory/bill` (`page.tsx:3-9`, `BillTable.tsx:7-25`) | Button, PageHeader, PageTabs, DataTable, Pagination, FilterBar, ExportButton, BulkActionBar, Input | thiếu so với route khác: FormField, Badge, Alert |
| `order/manage` (`page.tsx:3-11`, `OrderFilterForm.tsx:5`, `OrderListTable.tsx:7-13`) | Button, EmptyState, ErrorState, PageHeader, PageTabs, Card, FormField, Input, DataTable, Pagination | không dùng Badge/Alert |
| `customer/list` (`page.tsx:3-10`, `CustomerFilterForm.tsx:5`, `CustomerListTable.tsx:6-13`) | Button, ErrorState, PageHeader, PageTabs, Card, FormField, Input, Badge, DataTable, Pagination | không EmptyState (dùng bảng rỗng) |
| `pos/bill/list` (`page.tsx:3-11`, `VoidBillButton.tsx:7-17` → `PosBillListTable`) | Button, Card, EmptyState, ErrorState, FormField, Input, PageHeader, Badge, DataTable, Pagination, AlertDialog, Textarea | |
| `promotion` (`page.tsx:3`, `PromotionFilterForm.tsx:5`, `PromotionListTable.tsx:6-14`) | Button, Can, PageHeader, Card, Badge, DataTable, Pagination | không FormField/Input |
| `notifications/queue` (`page.tsx:2`, `QueueFilterForm.tsx:5`, `QueuePager.tsx:5`, `QueueTable.tsx:6-17`) | PageHeader, Button, Card, Input, Pagination, Alert, Badge, DataTable, IconButton, Timeline | Timeline chỉ render trong dòng mở rộng (`QueueTable.tsx:290`) |
| `notifications/batches` (`page.tsx:3`, `BatchForm.tsx:5-17`, `BatchApprove.tsx:5-12`) | Alert, Button, Can, ErrorState, PageHeader, Card, FormField, Input, QuantityInput, Select (+ các phần Select*), AlertDialog | **không** dùng DataTable/TanStack/Pagination |
| `notifications/templates` (`page.tsx:3`, `TemplateTable.tsx:7-20`) | Button, Can, PageHeader, Alert, Badge, Card, DataTable, Select (+ Select*), Input (cho Popover? không; Input dùng trong ô tìm?) | **không** Pagination/FormField/Timeline |

### 3.3 Module chắc chắn thừa ở cả 9 route (tính theo gzip)

RHF/Zod ~12212 · sonner 10538 · react-day-picker 10404 + date-fns ~5000 · Radix NavigationMenu 4622 ·
ScrollArea 4373 · Radix Toast 3621 · Slider 3338 · cmdk 3591 (nếu chunk còn giữ; xem §5) · Radix Form 2620 ·
HoverCard 1441 · OTP/PasswordToggle 4219 · Switch 1189 · Tabs 817 · Collapsible 764 · Avatar 752 ·
ToggleGroup 837 · RadioGroup 1802 · Progress 610 · Toolbar 617 · AspectRatio/AccessibleIcon 261 ·
Dialog 1741 + CommandPalette 222 (nếu lazy cả palette) ≈ **75,6 KB chắc chắn bỏ**.

Thừa theo route (pattern kit trong `2441`): DatePicker 892, DateRange 645, Combobox 1109, SelectAsync 767,
CascadeSelect 1256, TreeSelect 755, TreeView 1696, ImportWizard 2818, TemplateEditor 1703, ImageGallery 1427,
FileUpload 1976, Wizard 803, StatCard 889, EditableGrid 1635, Form/FormProvider 514, FormItem 226,
FormErrorSummary 301, MoneyInput 835, QuantityInput 957, PhoneInput 384, BarcodeInput 332, Rating 432,
Progress 463, Drawer 458, ConfirmDialog 670, AlertDialog 327, FilterBar 1267, ExportButton 559,
BulkActionBar 859, Timeline 968, Badge 301, Alert 301, Select 831 + Radix Select 6499, Pagination 615,
FormField/Label 335 ≈ **24,3 KB chung + biến thiên theo route**.

### 3.4 Module buộc phải có (không cắt được nếu giữ shell + DataTable hiện tại)

react-dom, app-router, next-intl client, `cn`/clx/twMerge/cva; Radix Tooltip/Popper, Accordion, DropdownMenu,
Dialog, Separator; TanStack Table 7590; DataTable 3222; ColumnChooser 758 (DataTable import trực tiếp,
`DataTable.tsx:27-30`, render `:788`) và **Popover 1994** mà ColumnChooser dùng (`ColumnChooser.tsx:125`);
Table 606; Checkbox 1300 (DataTable selection); PageHeader/PageTabs/Breadcrumb; PageSkeleton; Button; Badge
ở route có badge; Pagination ở route có phân trang; Input/Card/FormField ở route có bộ lọc.

## 4. Phương án tách (thứ tự chi phí / hiệu quả)

### 4.1 (A) `exports` con + cấm barrel trong app — bắt buộc, hiệu quả lớn nhất

Thêm vào `packages/ui/package.json` (giữ `"."` cho Storybook/test nội bộ):

```json
"exports": {
  ".": "./src/index.ts",
  "./primitives/*": "./src/primitives/*/index.ts",
  "./patterns/*": "./src/patterns/*/index.ts",
  "./lib/*": "./src/lib/*.ts",
  "./tokens.css": "./src/tokens/tokens.css",
  "./theme.css": "./src/tokens/theme.css"
}
```

- Mỗi thư mục component thêm `index.ts` một dòng `export * from "./<Ten>";` (ds làm ở `U52-b2`), trừ thư mục
  nhiều component (`Accordion/` có `Collapsible.tsx`; `Chart/` có ChartTable/RatioChart/Sparkline) thì thêm
  entry tường minh `./primitives/accordion/collapsible`, `./patterns/chart/ratio-chart`, …
- Đường import mục tiêu trong app: `@ecommerce/ui/primitives/button`, `@ecommerce/ui/patterns/data-table`,
  `@ecommerce/ui/lib/format`. Không còn `from "@ecommerce/ui"` trong `apps/admin-web/**`.
- **Chặn bằng máy:** ESLint `no-restricted-imports` trong `apps/admin-web` với pattern khớp **chính xác**
  `@ecommerce/ui` (không khớp `@ecommerce/ui/...`); ngoại lệ story/e2e không cần vì story dùng đường dẫn tương đối.
- Vì sao hiệu quả: route chỉ chạm đúng file component + CSS của nó; form kit, DatePicker, ImportWizard…
  **không bao giờ vào graph** thay vì "vào rồi bị tree-shake" (điều đang thất bại, §2).

### 4.2 (B) Radix theo đường dẫn con — điều kiện tiên quyết

Đổi 21 tệp trong `packages/ui/src` từ `import { X as RadixX } from "radix-ui"` sang
`import * as RadixX from "radix-ui/<primitive>"` (hoặc named export tương ứng), ví dụ `radix-ui/tooltip`,
`radix-ui/accordion`, `radix-ui/dropdown-menu`, `radix-ui/dialog`, `radix-ui/popover`, `radix-ui/select`,
`radix-ui/slot`, `radix-ui/separator`, `radix-ui/checkbox`. Gói `radix-ui@1.8.1` đã export `./*`
(`dist/<primitive>.mjs`) nên **không thêm dependency**. Không có bước này thì (A) vẫn nạp toàn bộ Radix qua
`Button`/`Link` (`Slot`), và mọi ước tính dưới đây vô hiệu.

### 4.3 (C) `sideEffects` — giữ nguyên, giải thích trong đặc tả

Giữ `"sideEffects": ["**/*.css"]`. Không đổi sang `false` (sẽ mất CSS) và không cần thêm mục. Ghi rõ trong
tệp đặc tả `12-bundle` (docs/ui): sideEffects chỉ bảo vệ CSS; nó **không** thay được exports con vì module component
tự import CSS nên vẫn bị coi là có side effect.

### 4.4 (D) `next/dynamic` — chỉ cho thứ không cần first paint

| Thành phần | Cách làm | Vì sao an toàn |
|---|---|---|
| `CommandPalette` | `dynamic(() => import("@ecommerce/ui/patterns/command-palette"), { ssr: false })` trong `ShellChrome` (client) + giữ hotkey ở wrapper nhỏ; hoặc chỉ lazy phần `Dialog` | Palette đóng lúc first paint; **lưu ý** `UI-47` BR-16 muốn hotkey ở first chunk ⇒ cần `ux` xác nhận cách giữ hotkey |
| `ColumnChooser` | `lazy` bên trong `DataTable` (trigger render tĩnh, panel nạp khi mở) | Cắt thêm Popover 1994 + ColumnChooser 758 khỏi first load; **rủi ro ảnh** nếu placeholder khác DOM |
| `Timeline` (queue) | `dynamic` trong `QueueTable`, chỉ render khi mở dòng | `QueueTable.tsx:290` đã nằm trong `chiTiet` của dòng mở rộng |
| `Select` trong `TemplateTable` | `dynamic` khối bộ lọc client-side | Bộ lọc chỉ dùng sau thao tác; cắt 831 + Radix Select 6499 |
| `DatePicker`/`Combobox`/`Dialog`/`Drawer`/`Toaster` | **Không cần làm ở route danh sách** sau (A): chúng không còn trong graph. Chỉ áp dụng ở trang `/new`, `/edit` nếu đo vượt | Tránh sửa nhiều nơi vô ích |

`ssr: false` chỉ dùng cho component **thuần client, không cần HTML đầu** (palette, panel). Không dùng cho
`ColumnChooser` trigger nếu muốn DOM first paint y hệt ảnh chuẩn.

### 4.5 (E) Form kit chỉ ở `/new`, `/edit`

Sau (A) việc này **tự xảy ra**: route danh sách không import `patterns/form`, nên RHF/Zod/resolvers không vào
graph. Không cần cờ hay cấu hình. Kiểm bằng `grep` trong manifest build: `react-hook-form`, `zod`,
`@hookform/resolvers` không có trong First Load của 9 route.

### 4.6 (F) Biện pháp phụ (chỉ khi đo lại vẫn vượt)

- Lazy `ExportButton`/`BulkActionBar` phần logic (giữ DOM trigger) cho `inventory/bill`.
- Đơn giản hoá shell: thay Radix `Tooltip` bằng `title` native khi sidebar thu gọn, hoặc tự dựng accordion
  nhóm — tiết kiệm ~4,3 KB nhưng **đổi hành vi a11y/BR-07/BR-18**, phải `ux`/`decider` chốt.
- **Không** đề xuất: thêm gói, đổi thư viện bảng, nâng ngưỡng, bỏ route khỏi `DanhSach`.

## 5. Ước lượng giảm theo route

Giả định trung tâm: (A)+(B) nhả 75,6 KB module tên + ~8 KB phụ thuộc chuyển tiếp; (D) gồm lazy palette +
ColumnChooser; các khoản cắt theo route ở §3.3. Đơn vị B gzip. Độ tin cậy ±8 KB (khoảng dưới là kịch bản
"phụ thuộc chuyển tiếp không nhả", khoảng trên là "nhả hết").

| Route | Trước (CI) | Cắt chung (A+B+D) | Cắt theo route | Sau — trung tâm | Khoảng tin cậy |
|---|---:|---:|---:|---:|---:|
| `product/item` | 317494 | ~86,3 KB | ~11,3 KB (Select, FilterBar stack, Timeline, Alert) | **~195,6 KB** | 191–204 |
| `inventory/bill` | 322489 | ~86,3 KB | ~8,9 KB (Select, Timeline, Alert, Badge) | **~202,6 KB** | 198–211 |
| `order/manage` | 319382 | ~86,3 KB | ~11,3 KB | **~197,5 KB** | 193–206 |
| `customer/list` | 317936 | ~86,3 KB | ~11,3 KB | **~196,0 KB** | 192–205 |
| `pos/bill/list` | 319993 | ~86,3 KB | ~11,0 KB (giữ AlertDialog) | **~198,4 KB** | 194–207 |
| `promotion` | 319591 | ~86,3 KB | ~11,6 KB | **~197,4 KB** | 193–206 |
| `notifications/queue` | 321385 | ~89,1 KB (có lazy ColumnChooser) | ~11,0 KB (giữ Badge/Alert; lazy Timeline) | **~200,4 KB** | 196–209 |
| `notifications/batches` | 320905 | ~100,7 KB (cắt cả DataTable stack 14,1 KB) | ~16,9 KB (giữ Select/QuantityInput/AlertDialog) | **~196,3 KB** | 191–204 |
| `notifications/templates` | 319916 | ~89,1 KB (có lazy ColumnChooser) | ~14,8 KB (giữ DataTable/Badge/Alert; lazy Select) | **~197,4 KB** | 193–206 |

Bảng **đã tính** các đòn bổ sung: `ColumnChooser` lazy (−2,75 KB cho 8 route có DataTable), `Timeline` lazy ở
queue (−0,97 KB), `Select` lazy ở templates (−7,33 KB). Nếu **không** làm đòn nào, cộng lại đúng phần tương ứng.

Kết luận ước tính: **7/9 khả năng đạt < 200 KB** (product, order, customer, pos, promotion, batches, templates);
`notifications/queue` ~200,4 KB và `inventory/bill` ~202,6 KB nằm sát/trên ngưỡng. Nếu áp thêm đơn giản hoá shell
(§4.6, −4,3 KB) thì 9/9 đạt nhưng **đổi BR-07/BR-18** ⇒ phải `ux`/`decider` chốt, không làm mặc định.
Nếu `U52-b3` đo vẫn > 200 KB: **dừng**, ghi số thật, hỏi người về ngoại lệ có thời hạn cho merge `main` và
chặn release (`D-411` ④, `D-361` ①(6)); **không** sửa `NguongByte`, **không** thêm `DangKy` mới nếu chưa có `D-xx`.
`ops` được **hạ/xoá** `DangKy` tự do trong `tools/ngan-sach-bundle-baseline.ps1:34-40` sau khi đo lại.

## 6. Cách đo lại (U52-b2/U52-b3)

1. `U52-b2`: sau khi tách, chạy `pnpm --filter @ecommerce/admin-web build` trong container Linux (không dùng
   Windows), đọc `app-build-manifest.json` + `build-manifest.json`; đối chiếu 9 route bằng
   `tools/kiem-ngan-sach-bundle.ps1` (số gzip-9 byte, `D-361` ①(4)).
2. Kiểm "module đã rời graph": tìm `react-hook-form`, `zod`, `@hookform/resolvers`, `sonner`,
   `react-day-picker`, `date-fns`, `cmdk` trong danh sách module của chunk First Load 9 route; kỳ vọng **0**.
3. Kiểm "radix không còn index": build xong, không còn `NavigationMenu`, `ScrollArea`, `Slider`, `HoverCard`,
   `OneTimePasswordField`, `PasswordToggleField`, `Toolbar`, `AspectRatio` trong First Load.
4. `U52-b3`: `-DayDu` trong Linux + so ảnh 0 lệch + 2 lượt sạch. Ghi bảng trước/sau vào testplan và handover,
   kèm tên chunk; không ghi "đã ổn".

## 7. Rủi ro và đường lùi

| # | Rủi ro | Đường lùi / kiểm |
|---|---|---|
| R1 | Next 15 không tree-shake barrel `"use client"` dù đã exports con (do `transpilePackages`) | (A) không dựa vào tree-shake: mỗi entry con chỉ reachable đúng file. Đo manifest ở `U52-b2`; nếu entry con vẫn kéo cả gói ⇒ kiểm `exports` map/`import` còn sót barrel, không đổi kiến trúc |
| R2 | Đổi Radix sang `radix-ui/*` sai tên file | `tsc --noEmit` của `packages/ui` + `pnpm test` bắt ngay; build fail-closed |
| R3 | Thứ tự CSS khi component lazy | CSS mỗi chunk do Next chèn; token/theme ở root layout. So ảnh + kiểm thị giác 4 trạng thái (mở/đóng/loading/empty) |
| R4 | Storybook/test vỡ vì `exports` con | Storybook import đường dẫn tương đối `../../src/index`; test colocate tương đối. Chỉ app đổi. Chạy `pnpm --filter @ecommerce/ui test` + `build-storybook` |
| R5 | D5/D6: đổi `data-testid`, URL, tham số, hành vi | Cấm đổi trong `U52-b2`; chỉ đổi **đường import** và **điểm nạp**. E2E 8/8 + so ảnh phải xanh |
| R6 | Ảnh chuẩn Linux lệch do lazy | Danh sách ảnh dự kiến đổi = **RỖNG**. Lazy chỉ tác động sau tương tác; nếu ảnh đổi ⇒ dừng, không `--update` |
| R7 | `ColumnChooser`/`Select` lazy làm đổi DOM first paint | Nếu ảnh đổi: bỏ đòn lazy đó (giữ entry con), chấp nhận +2,75/+7,33 KB và đo lại |
| R8 | Ngưỡng vẫn vượt sau tối ưu | `D-411` ④: dừng, hỏi người về ngoại lệ có thời hạn; không nâng ngưỡng, không re-baseline |

## 8. Câu hỏi mở (chuyển `decider`/người)

- **UI-52-AQ1** — `CommandPalette` có được lazy **toàn bộ** (kể cả `Dialog` + hotkey) để cắt ~5,5 KB, hay `UI-47` BR-16 buộc hotkey/Dialog ở first chunk? Đề xuất: giữ wrapper hotkey tối thiểu, lazy phần còn lại; `ux` xác nhận trong đặc tả.
- **UI-52-AQ2** — `ColumnChooser` có được lazy (đổi cách render trigger) hay ưu tiên 0 lệch ảnh tuyệt đối? Đề xuất: thử ở `U52-b2`, nếu ảnh đổi thì bỏ, không ép.
- **UI-52-AQ3** — Nếu `inventory/bill` vẫn ~198–207 KB sau mọi đòn: chấp nhận ngoại lệ có thời hạn (chặn release) hay cho phép đơn giản hoá shell (Radix Tooltip/Accordion) dù đổi BR-07/BR-18? Đề xuất: ngoại lệ có thời hạn, không đổi shell.

# UI-49 — Chuyển màn đợt 2: Đơn hàng · Sản phẩm · Báo cáo · In · Đăng nhập · Trang chủ

- **Mã:** `UI-49` · **Trạng thái:** `Draft` (chờ `docrev` `DOC-OK` — `ui-pipeline` §1.3)
- **Ngày:** 02/12/2026 · **Người soạn:** vai `ux` (phiên N166, nhánh `feat/ui-wp49-chuyen-dot-2`, hàng `U49-1`, chuỗi `ui-1`)
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`) · `D-329` (bảng gói ghim; biểu đồ SVG thuần, **không** Recharts) ·
  `D-347` (tiền `vi` giữ dấu chấm; ngày `dd/MM/YYYY`, giờ `HH:mm`) · `D-354` (tab 38px) · `D-356` (nút chính `#047857`, AA) ·
  `D-359` (pattern bảng/lọc) · `D-361` (cổng ngân sách bundle) · `D-365` (shell `WP-47`) · `D-371`–`D-375` (tiền lệ đợt 1) ·
  `D-376`–`D-382` (chốt `UI-49-Q1…Q6` + `UI-49-AQ1`, 02/12/2026, N166) ·
  kiến trúc [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §3 §8 §15 · token [`02-token.md`](02-token.md) §2.1 §3.3 §3.10 ·
  i18n [`03-i18n.md`](03-i18n.md) §3.2 §5.3 §6 · primitive [`04-primitive.md`](04-primitive.md) §3 §6 ·
  [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §1.2 · bảng/lọc [`05-bang-loc.md`](05-bang-loc.md) §3–§7 ·
  form/trạng thái [`06-form-trang-thai.md`](06-form-trang-thai.md) §3–§6 · shell thí điểm [`07-shell-thi-diem.md`](07-shell-thi-diem.md) §7 ·
  khuôn đợt 1 [`08-chuyen-dot-1.md`](08-chuyen-dot-1.md) · danh mục [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) §1.2 §1.3 ·
  kiểm kê [`00-kiem-ke.md`](00-kiem-ke.md) §4 (P-01…P-15) §6 (A-17) §7 · số đo Nhanh
  [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 §2.2 §3 · [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §3.3 §5 §6.3 ·
  hàng `U49-1`…`U49-5` của [`bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md).
- **Phạm vi dùng:** `ds` dựng `packages/ui` ở `U49-3`; `fe` chuyển màn ở `U49-2`; `qa`/`a11y`/`rev` kiểm ở `U49-4`;
  `ops`/ORCH ở `U49-5`.
- ⚠️ **Đặc tả, không phải mã.** Phiên N166 **0 tệp code đổi**. Mọi `file:dòng` dưới đây đã đọc trên cây làm việc 02/12/2026
  (codegraph + `Read`). Số **chưa đo** ghi rõ "đề xuất — chưa đo".
- 🔒 **Chuyển màn = chỉ đổi lớp trình bày** (`ui-pipeline` D5/D6): giữ `data-testid`, URL, tên tham số, `pageSize`,
  lời gọi API/BFF, luồng nghiệp vụ, idempotency/optimistic hiện có. E2E **không** phải sửa.
- 🔒 **Khác đợt 1: pha này ĐƯỢC THÊM component mới trong `packages/ui`** — cụ thể `Chart` (bar/line/ratio/sparkline),
  `ChartTable` (bảng thay thế a11y), `PrintPreview`, `PrintTemplate`, và **khe** `Barcode`/`QrCode` — 2 primitive này
  **không dựng ở `U49-3`** (`D-376`), chỉ giữ khe để thêm sau khi có `D-xx`.
  Ngoài danh sách §1.2, **không** sửa API công khai đã đóng ở `WP-47` (`PageHeader`, `PageTabs`, `DataTable`, `Pagination`,
  `StatCard`, `ExportButton`, `EmptyState`, `ErrorState`) — chỉ thêm mới, additive (`D-329`/`D-365`).
- 🔒 **Không thêm gói trong `U49-1`..`U49-3`** trừ khi `decider` ghim `D-xx` cho thư viện mã vạch/QR (§1.5 Q1). Biểu đồ
  mặc định SVG thuần (`D-329` 2 ngoại lệ).
- 🔒 **Xung đột có chủ với `07` §7.2/§7.1:** đợt 1 giữ `inventory/bill/print` "0 px" và `/login` "0 ảnh"; `UI-49` **đổi**
  hai bề mặt này (In + Đăng nhập là phạm vi của đợt 2). Ghi rõ ở §2 và §7; `qa` chỉ chấp nhận đúng danh sách §7.

Cách đọc: mỗi mục là **hợp đồng** để `ds`/`fe` dựng. Màu/cỡ/khoảng cách chỉ dẫn **tên token**; hex chỉ xuất hiện khi trích
số đo Nhanh hoặc bảng tương phản ở [`02`](02-token.md). Danh sách BR §1.4 là nguồn **duy nhất** cho testplan (`U49-4`).

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Chuyển **8 màn** (Đơn hàng ×2, Sản phẩm ×1, Báo cáo ×1, In ×2, Đăng nhập ×1, Trang chủ ×1) sang pattern/primitive
   của `@ecommerce/ui`, **không đổi URL/tham số/lời gọi API/hành vi**.
2. Chuyển **4 component nghiệp vụ** (`OrderActions`, `OrderStatusBadge`, `ExportCsvButton`, `StackedBarChart`) sang lớp
   trình bày dùng token; `StackedBarChart` thành adapter mỏng trên `Chart`.
3. Dựng trong `packages/ui`: pattern **`Chart`** (bar xếp chồng/cột nhóm, line), **`RatioChart`** (donut/thanh tỉ lệ),
   **`Sparkline`**, **`ChartTable`** — kèm hợp đồng a11y **A-17** (mô tả tổng + bảng dữ liệu thay thế cho `role="img"`).
4. Dựng **`PrintPreview`** + **`PrintTemplate`** dùng cho 2 route in; in **không phụ thuộc JS** (nội dung SSR + CSS in).
   Đặc tả **khe** `Barcode`/`QrCode`; `D-376` chốt **không dựng** 2 primitive ở `U49-3` và **0 gói** — thêm sau khi có `D-xx`.
5. Thêm **2 mẫu trang** story `Templates/Dashboard`, `Templates/BaoCao` (ghép StatCard + Chart + DataTable +
   ExportButton + DateRange) làm chuẩn cho `U49-3`.
6. Vá nợ a11y trong phạm vi: `A-10` (thông báo không `role=alert` ở login/OrderActions), `A-17` (chart không bảng thay thế),
   `A-08` (phân trang `aria-disabled` trên link ở 2 màn danh sách), `A-09` (tab thiếu `aria-current` ở order/product).
7. Đưa toàn bộ chuỗi hiển thị của 8 route + 4 component qua `next-intl` (`vi` gốc, đủ `en`).

### 1.2 Trong phạm vi

**8 màn chuyển (đúng danh sách):**

| # | Route | Tệp chính (số dòng đo 02/12/2026) | Ảnh hiện có |
|---|---|---|---|
| 1 | `/{business}/order/manage` | `app/[business]/order/manage/page.tsx` (393); `components/order/OrderStatusBadge.tsx` (34) | `06-order-manage.png` |
| 2 | `/{business}/order/manage/[id]` | `app/[business]/order/manage/[id]/page.tsx` (303); **`components/order/OrderActions.tsx`** (290) | `07-order-detail.png` |
| 3 | `/{business}/product/item` | `app/[business]/product/item/page.tsx` (203) | `04-product-item.png` |
| 4 | `/{business}/report/revenue` | `app/[business]/report/revenue/page.tsx` (313); **`components/report/ExportCsvButton.tsx`** (43); **`components/report/StackedBarChart.tsx`** (101) | `19-report-revenue.png` |
| 5 | `/{business}/print/bill/[id]` | `app/[business]/print/bill/[id]/page.tsx` (139) | `15-print-bill.png` |
| 6 | `/{business}/inventory/bill/print` | `app/[business]/inventory/bill/print/page.tsx` (216) | `11-inventory-bill-print.png` |
| 7 | `/login` (ngoài `[business]`) | `app/login/page.tsx` (97) | `02-login.png`, `en-02-login.png` |
| 8 | `/{business}` (trang chủ/dashboard) | `app/[business]/page.tsx` (166) | `03-dashboard.png`, `en-03-dashboard.png` |

**4 component nghiệp vụ (in đậm ở bảng):** `OrderActions`, `OrderStatusBadge`, `ExportCsvButton`, `StackedBarChart`.

**2 màn đã chuyển ở `WP-47` — ngoài 8 màn, chỉ kiểm hồi quy 0 px:**

| Route | Đã dùng | Điều kiện |
|---|---|---|
| `/{business}/product/inventory` | `PageHeader` + `FilterBar` + `DataTable` + `Pagination` (`StockBalancesView`) | §7: **0 px** |
| `/{business}/report/inventory` | `PageHeader` + `StatCard`×4 + `DataTable`×2 + `ExportButton` + `FilterBar` (`InventoryReportView`) | §7: **0 px** |

**Thành phần mới trong `packages/ui` (khác đợt 1 — chỉ thêm, không sửa API đã đóng):**

| Thành phần | Thư mục đích | Ai dựng |
|---|---|---|
| `Chart` (bar xếp chồng/cột nhóm, line) | `packages/ui/src/patterns/Chart/` | `ds` ở `U49-3` |
| `RatioChart` (donut + thanh tỉ lệ) | cùng thư mục `Chart/` | `ds` ở `U49-3` |
| `Sparkline` | cùng thư mục `Chart/` | `ds` ở `U49-3` |
| `ChartTable` (bảng dữ liệu thay thế A-17) | cùng thư mục `Chart/` | `ds` ở `U49-3` |
| `PrintPreview` | `packages/ui/src/patterns/PrintPreview/` | `ds` ở `U49-3` |
| `PrintTemplate` (+ `Header`, `Meta`, `Lines`, `Totals`, `Signatures`) | `packages/ui/src/patterns/PrintTemplate/` | `ds` ở `U49-3` |
| `Barcode`, `QrCode` | **không dựng ở `U49-3`** (`D-376`) — chỉ giữ khe `barcodeSlot`/`qrSlot` trong `PrintTemplate` | hoãn tới khi có `D-xx` |

**Wrapper `"use client"` bắt buộc (`01` §13.1; page là server component, pattern nhận hàm):**

- `components/order/OrderFilterForm.tsx` · `components/order/OrderListTable.tsx` · `components/order/OrderLinesTable.tsx`
- `components/product/ProductFilterForm.tsx` · `components/product/ProductListTable.tsx`
- `components/report/RevenueFilterForm.tsx` · `components/report/RevenueTable.tsx` · `components/report/RevenueExport.tsx` ·
  `components/report/RevenueStats.tsx` (**4 KPI** — `StatCard` là client và `labels.sparklineAlt` là hàm; `01` §16.4)
- `components/dashboard/DashboardStats.tsx`
- `components/login/LoginForm.tsx` (nếu cần `useState` hiển thị lỗi client; server action giữ nguyên)
- `components/print/PrintToolbar.tsx` (bọc `PrintButton` + tuỳ chọn in)

**Đúng 5 `loading.tsx` mới** (không hơn, không kém):

- `app/[business]/order/manage/loading.tsx`
- `app/[business]/order/manage/[id]/loading.tsx`
- `app/[business]/product/item/loading.tsx`
- `app/[business]/report/revenue/loading.tsx`
- `app/[business]/loading.tsx`

Ngoài danh sách trên, **không** tạo wrapper/`loading.tsx` nào khác (BR-01). Không đụng `components/order/OrderActions.tsx`
(đã client) ngoài việc đổi lớp trình bày; `OrderStatusBadge` **ở lại server** (dùng `Badge`). `Pagination` điều hướng
bằng `onClick` (`Pagination.tsx:162-172`) ⇒ **luôn** nằm trong `OrderListTable`/`ProductListTable` (client), không
render trong page server.

### 1.3 Ngoài phạm vi

- **POS** (`pos/bill`, `pos/bill/list`, `pos/return`) — `WP-50`.
- 3 màn danh sách `inventory/bill`, `inventory/bill/new`, `inventory/bill/[id]` — đã chuyển `WP-47`.
- `product/inventory`, `report/inventory` — đã chuyển `WP-47`; chỉ kiểm 0 px.
- Shell/`packages/ui` API đã đóng (`PageHeader`, `PageTabs`, `DataTable`, `Pagination`, `StatCard`, `ExportButton`,
  `EmptyState`, `ErrorState`, `FilterBar`) — **không** sửa; thêm mới thì additive.
- Thêm cột/hành động/bộ lọc mới cho màn chưa có; đổi `pageSize`; đổi endpoint/payload; `schema.d.ts`; migration.
- Thư viện mã vạch/QR, thư viện chart, PDF server-side — **chờ `D-xx`** (§1.5).
- Drawer `<1024` — vẫn hoãn `WP-51` (`D-371` Q1).
- Sửa `docs/ui/01-kien-truc-ui.md` (của `arch`) — nếu cần, ghi [`docs/inbox/UI-49-ngoai-pham-vi.md`](../inbox/UI-49-ngoai-pham-vi.md).

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**; lệnh dùng Git Bash từ gốc repo. Số BR: **30**.

- **BR-01 (Phạm vi).** Đúng 8 route §1.2, đúng 4 component, đúng danh sách wrapper §1.2; **2 màn `WP-47` 0 px**; không
  thêm màn/route/component ngoài danh sách; không xoá `page.tsx`. Kiểm:
  ```bash
  for f in "apps/admin-web/app/[business]/order/manage/page.tsx" \
           "apps/admin-web/app/[business]/order/manage/[id]/page.tsx" \
           "apps/admin-web/app/[business]/product/item/page.tsx" \
           "apps/admin-web/app/[business]/report/revenue/page.tsx" \
           "apps/admin-web/app/[business]/print/bill/[id]/page.tsx" \
           "apps/admin-web/app/[business]/inventory/bill/print/page.tsx" \
           apps/admin-web/app/login/page.tsx \
           "apps/admin-web/app/[business]/page.tsx" \
           apps/admin-web/components/order/OrderActions.tsx \
           apps/admin-web/components/order/OrderStatusBadge.tsx \
           apps/admin-web/components/report/ExportCsvButton.tsx \
           apps/admin-web/components/report/StackedBarChart.tsx; do
    test -f "$f" || { echo "thiếu $f"; exit 1; }; done
  git diff --diff-filter=DR --name-only "$BASE"...HEAD -- apps/admin-web/app | wc -l   # 0
  # tệp MỚI: chỉ đúng 12 wrapper + 5 loading.tsx (§1.2); còn dòng nào ⇒ đỏ
  comm -23 \
    <(git diff --diff-filter=A --name-only "$BASE"...HEAD -- apps/admin-web | sort) \
    <(printf '%s\n' \
      apps/admin-web/components/order/OrderFilterForm.tsx \
      apps/admin-web/components/order/OrderListTable.tsx \
      apps/admin-web/components/order/OrderLinesTable.tsx \
      apps/admin-web/components/product/ProductFilterForm.tsx \
      apps/admin-web/components/product/ProductListTable.tsx \
      apps/admin-web/components/report/RevenueFilterForm.tsx \
      apps/admin-web/components/report/RevenueTable.tsx \
      apps/admin-web/components/report/RevenueExport.tsx \
      apps/admin-web/components/report/RevenueStats.tsx \
      apps/admin-web/components/dashboard/DashboardStats.tsx \
      apps/admin-web/components/login/LoginForm.tsx \
      apps/admin-web/components/print/PrintToolbar.tsx \
      "apps/admin-web/app/[business]/order/manage/loading.tsx" \
      "apps/admin-web/app/[business]/order/manage/[id]/loading.tsx" \
      "apps/admin-web/app/[business]/product/item/loading.tsx" \
      "apps/admin-web/app/[business]/report/revenue/loading.tsx" \
      "apps/admin-web/app/[business]/loading.tsx" | sort)   # rỗng
  ```
  `BASE=origin/tich-hop/ui` (đợt 1 dùng cùng quy ước). Tệp mới ngoài danh sách wrapper/loading ⇒ **đỏ**.
- **BR-02 (Ranh giới tầng; 0 gói mới).** `packages/ui` **chỉ** được thêm/sửa các tệp của 5 thư mục mới (`Chart`,
  `PrintPreview`, `PrintTemplate`, `Barcode`, `QrCode`) + `src/index.ts` re-export; **không** sửa API 8 pattern đã đóng.
  `package.json`, `pnpm-lock.yaml`, `packages/api-client/src/schema.d.ts` **0 diff**.
  **Ngoại lệ `D-384` — CHỈ `WP-49`, không lập tiền lệ:** `D-384` (TẠM CHỐT, N169) cho phép **đúng 6 tệp** của WP-49
  ngoài danh sách hẹp: (i) `packages/ui/src/patterns/StatCard/StatCard.tsx` + `StatCard.test.tsx` — vá a11y A-01
  (bỏ `aria-label` **tự sinh**; giữ prop `ariaLabel?` **vốn có** ⇒ **0 đổi API công khai**);
  (ii) `packages/ui/src/patterns/FilterBar/FilterBar.css` + `patterns/EditableGrid/EditableGrid.css` — ổn định cascade,
  giữ ảnh route **0 px**; (iii) `packages/ui/src/templates/Dashboard.test.tsx` + `BaoCao.test.tsx` — test cho story
  `stories/Templates/`. Ngoại lệ **additive**, 0 đổi tiền/trạng thái/migration, 0 gói mới. WP `packages/ui` **sau** quay
  lại danh sách hẹp 5 thư mục + `src/index.ts` **trừ khi có `D-xx` mới**; tệp thứ 7 ngoài danh sách đã amend ⇒ **đỏ**
  (`D-384` ⑥). Kiểm:
  ```bash
  git diff --name-only "$BASE"...HEAD -- packages/ui | grep -vE '^packages/ui/src/(patterns/(Chart|PrintPreview|PrintTemplate)|primitives/(Barcode|QrCode))/|^packages/ui/src/showcase/|^packages/ui/stories/|^packages/ui/src/index\.ts$|^packages/ui/src/patterns/StatCard/StatCard(\.test)?\.tsx$|^packages/ui/src/patterns/FilterBar/FilterBar\.css$|^packages/ui/src/patterns/EditableGrid/EditableGrid\.css$|^packages/ui/src/templates/(Dashboard|BaoCao)\.test\.tsx$' ; # rỗng (0 tệp ngoài danh sách; 6 tệp D-384 đã loại)
  git diff --exit-code "$BASE"...HEAD -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml packages/api-client/src/schema.d.ts
  rg -n "recharts|chart\.js|echarts|d3-|bwip|qrcode" packages/ui/src apps/admin-web/package.json packages/ui/package.json   # 0
  ```
- **BR-03 (Giữ URL/tham số/API/pageSize — X4/D5/D6).** Bảng param giữ nguyên:
  | Route | Tham số / lời gọi giữ nguyên |
  |---|---|
  | `order/manage` | `tab,q,type,source,warehouseId,from,to,page`; `GET /api/v1/orders` (`pageSize=20`); `GET /api/v1/orders/tabs` |
  | `order/manage/[id]` | `tab=info\|lines\|history`; `GET /api/v1/orders/{id}`; `GET /api/v1/orders/{id}/history?maxResultCount=50` |
  | `product/item` | `q,status,page`; `GET /api/v1/products?page,pageSize=20,q,status` |
  | `report/revenue` | `tu,den,nguon,theoThang`; `GET /api/v1/reports/revenue`; `GET /api/v1/reports/orders/summary` |
  | `print/bill/[id]` | `id`; `GET /api/v1/pos/bills/{id}`; `GET /api/app/warehouse` |
  | `inventory/bill/print` | `ids` (tối đa 20); `GET /api/v1/stock/bills/{id}`, `/lines`; `/api/app/warehouse` |
  | `login` | `?error=missing\|invalid`, `?next=`; input `username`,`password`,`next`; server action `login` |
  | `/{business}` | (không tham số); `GET /api/v1/reports/dashboard`; `GET /api/v1/reports/revenue` (7 ngày) |
  **Cỡ trang:** `order/manage=20`, `product/item=20` (khớp mặc định `Pagination` `D-359`); truyền `pageSize=20` +
  `pageSizeOptions=[20]`; **không** đổi hằng `PAGE_SIZE`/`pageSize`. Kiểm:
  `git diff -U0 "$BASE"...HEAD -- apps/admin-web/app apps/admin-web/components` **không** có dòng `-` đổi
  đường dẫn/chuỗi query/tên tham số/`fetch(`/`apiGet(`/`href=`/`pageSize`/endpoint/payload; `pnpm gen:api` rồi
  `git diff --exit-code packages/api-client/src/schema.d.ts`.
- **BR-04 (Giữ `data-testid`/selector).** Không bỏ `data-testid="bill-print"` (`inventory/bill/print/page.tsx:73,87`).
  Giữ selector E2E: `input[name="username"]`, `input[name="password"]`; `tbody tr` (product/order/report); heading
  `h1` (không đổi tên màn); `role=button` tên `Đăng nhập`, `In`. **Được thêm** `data-testid` mới:
  `order-list`, `order-detail`, `product-list`, `report-revenue`, `print-bill`, `dashboard`, `login-form`.
  Kiểm: `rg -n "data-testid" apps/admin-web/app apps/admin-web/components` có đủ 7 tên mới; 8 luồng E2E xanh.
- **BR-05 (Ranh giới RSC/client).** Page server **không** truyền hàm (`cell`, `rowKey`, `onPageChange`, `onRetry`,
  `csvValue`, `sparklineAlt`) thẳng sang client. Mọi `DataTable`/`Pagination`/`ExportButton`/`StatCard` có hàm nằm trong
  wrapper §1.2: `Pagination` **chỉ** trong `OrderListTable`/`ProductListTable`; 4 KPI `report/revenue` **chỉ** trong
  `RevenueStats` (page **không** render `<StatCard`); dashboard **chỉ** trong `DashboardStats`.
  `Chart`/`ChartTable`/`PrintPreview`/`PrintTemplate` là **server component** (0 `"use client"`, 0 hook).
  Kiểm:
  ```bash
  rg -l '"use client"' packages/ui/src/patterns/Chart packages/ui/src/patterns/PrintPreview packages/ui/src/patterns/PrintTemplate ; # rỗng
  rg -n "<DataTable|<Pagination|<ExportButton|<StatCard" "apps/admin-web/app/[business]/order" "apps/admin-web/app/[business]/product/item/page.tsx" "apps/admin-web/app/[business]/report/revenue/page.tsx" "apps/admin-web/app/[business]/page.tsx" ; # 0 (chỉ trong wrapper)
  pnpm --filter @ecommerce/admin-web typecheck
  ```
- **BR-06 (`order/manage` — danh sách đơn).** `PageHeader` + `PageTabs` (14 tab, `CountBadge`, `aria-current="page"` —
  vá A-09) + **`OrderFilterForm` wrapper** (form GET; `tab,q,type,source,warehouseId,from,to`; `Xoá lọc` khi có ≥1 lọc)
  + `DataTable` chế độ **`grouped`** (nhóm theo ngày; mỗi `<tbody>` nhóm có `th[scope="rowgroup"]` + nhãn đếm nhóm đọc được
  — vá A-16; `aria-rowcount`/`aria-rowindex` cho `grouped` **hoãn** theo `D-383` — nợ A-16, chủ WP `packages/ui` kế tiếp /
  `U51-4`, `U49-4` không coi thiếu là P1) + `Pagination`
  (`pageSize=20`, `[20]`, biên `disabled` thật — vá A-08). Giữ nhãn tab theo `tab.key` (14 key API), fallback `tab.label`;
  giữ liên kết `order/manage/{id}` ở cột số đơn (không biến `<tr>` thành vùng bấm). Cột giữ: Số đơn · Loại/Nguồn ·
  Trạng thái · Thanh toán · Tiền hàng · COD · Vận đơn · Dòng. Kiểm: route render 3 trạng thái; `tbody tr` vẫn lọc theo
  text; DOM `grouped` có `th[scope="rowgroup"]` cho mỗi nhóm + nhãn đếm nhóm; `rg -n 'aria-disabled'
  "apps/admin-web/app/[business]/order/manage"` = 0; `axe` 0 (không bắt `aria-rowcount` — `D-383`).
- **BR-07 (`order/manage/[id]` — chi tiết đơn).** `PageHeader` (số đơn + badge) + `PageTabs` (`?tab=`, 3 tab động:
  `info`, `lines`, `history`; `history` chỉ hiện khi đã gửi HVC hoặc có lịch sử) + `DetailLayout` (`1fr 320px`) +
  `DescriptionList` (khối thông tin, 2 cột) + `DataTable` cho dòng hàng (wrapper `OrderLinesTable`) + `Timeline`
  (thay `<ol>` tự viết) + `OrderActions` ở rail. Giữ cảnh báo "đơn đã ở bước cuối", mã `eCommerce:Order`, `?tab=`.
  Kiểm: 3 tab render đúng; `aria-current`; `axe` 0.
- **BR-08 (`OrderActions` — trình bày).** Giữ **nguyên** logic: `fetch('/api/proxy/v1/orders/{id}/transitions'|'/cancel')`;
  payload **theo từng call site** — chuyển trạng thái: `{ toStatus, expectedVersion: fulfillmentVersion, reasonCode:
  Chuyen_<n>, reasonText }`; huỷ: `{ cancelledBy, expectedVersion: closureVersion, reasonCode: "HuyTheoTrangThai",
  businessReason, reasonText }`; `router.refresh()`, single-flight `dangChay`,
  `sortTransitions`, thông điệp `stockEffect`/`stockAffectedLines`, điều kiện `canCancel`/`isCancelled`. Chỉ đổi lớp:
  `Card` + `Button` (primary cho bước xuất kho) + `FormField` + `Select`/`Input` cho panel huỷ + `Alert tone=success|danger`
  với `role="status"`/`role="alert"` (vá A-10). Panel huỷ **giữ dạng inline disclosure** (không `AlertDialog` vì cần
  nhiều ô nhập): nút `Huỷ đơn…` có `aria-expanded`/`aria-controls`, vùng panel `role="group"` + `aria-labelledby`.
  Bỏ **mọi** hex (`#ecfdf5`, `#fef2f2`, `#b45309` ở `OrderActions.tsx:268-275`). Kiểm:
  `rg -n '#[0-9a-fA-F]{3,8}' apps/admin-web/components/order/OrderActions.tsx` = 0;
  `rg -n 'v1/orders/\\$\\{orderId\\}/(transitions|cancel)' apps/admin-web/components/order/OrderActions.tsx` = 2; Vitest: gọi 1 lần khi bấm,
  lỗi ⇒ `role=alert`, panel mở/đóng bằng `aria-expanded`; `axe` 0.
- **BR-09 (`OrderStatusBadge` — token).** Thay `TONE_STYLE` hex (`OrderStatusBadge.tsx:3-9`) bằng `Badge` primitive:
  `success→tone="success"`, `warn→"warning"`, `danger→"danger"`, `info→"info"`, `muted→"neutral"`. Giữ props
  `{label,status,isCancelled}` và nhãn server (`statusLabel`); không tự ghép nhãn. Kiểm:
  `rg -n '#[0-9a-fA-F]{3,8}' apps/admin-web/components/order/OrderStatusBadge.tsx` = 0; Vitest mỗi `status` ra đúng
  `data-tone`/class `ui-badge--*`; `axe` 0 (cả 2 theme story).
- **BR-10 (`product/item` — danh sách sản phẩm).** `PageHeader` + `PageTabs` (4 tab; badge chỉ tab "Tất cả";
  `aria-current`) + `ProductFilterForm` wrapper (GET `q,status`; hidden `status`) + `DataTable` (wrapper
  `ProductListTable`) + `Pagination` (`pageSize=20`, `[20]`, `disabled` thật). Giữ 8 cột hiện có; `tbody tr` lọc theo
  text; link/mã sản phẩm giữ màu `--link-text`. Kiểm: route 3 trạng thái; `rg -n 'aria-disabled' .../product/item` = 0;
  `axe` 0.
- **BR-11 (`report/revenue` — báo cáo doanh thu).** `PageHeader` + `RevenueFilterForm` (GET `tu,den,nguon,theoThang`)
  + `StatCard`×4 (Tổng doanh thu, Bán lẻ, Đơn hàng, Số chứng từ; `size="md"` = 24px như hiện tại) + `Chart` (bar xếp
  chồng, 2 series `primary`/`secondary`) + `RevenueExport` (ExportButton) + `DataTable`×2 (`RevenueTable`) + `Alert`
  khi `daTongHop=false`. Giữ `?tu,den,nguon,theoThang`; giữ nguyên 4 ô số (kể cả `—` khi chưa tổng hợp); giữ bảng
  `COT` 6 cột và bảng "Đơn hàng trong kỳ"; giữ câu "chưa tổng hợp **không phải 0 đồng**". Kiểm: route 3 trạng thái;
  `axe` 0.
- **BR-12 (`ExportCsvButton` → adapter `ExportButton`).** Giữ **nguyên** props `{fileName, headers, rows, label?}`
  và hành vi CSV (`buildCsv`: BOM + `;` + CRLF, `D-36`); ruột đổi thành `ExportButton` (columns sinh từ `headers`,
  `csvValue = row[i]`, `filename=fileName`, `rows`). **Không** xoá tệp; **không** đổi call site `report/revenue:115`.
  Tên tệp vẫn `csvFileName("doanh-thu", ky)`. Kiểm: `rg -n 'export function ExportCsvButton'` còn; Vitest tải xuống
  1 tệp, nội dung bắt đầu `﻿` và dùng `;`; `git diff` `report/revenue/page.tsx:115` 0 dòng.
- **BR-13 (`Chart` — token, SVG thuần).** `Chart` không hex/rgb, không gói chart, không `use client`; tone map sang token:
  `primary→--action-primary` · `secondary→--link-text` · `tertiary→--text-muted-strong` · `success→--success` ·
  `warning→--warning-on-soft` · `danger→--danger` · `info→--info-on-soft`. Trục Y **bắt đầu từ 0** (giữ luật
  `StackedBarChart.tsx:8-9`); nhãn X thưa dần nhưng **không bỏ cột**. Kích thước `viewBox 720×220`, rộng 100%
  (giữ `RONG/CAO` cũ); `height` mặc định 220. Kiểm:
  `rg -n '#[0-9a-fA-F]{3,8}|rgba?\\(' packages/ui/src/patterns/Chart` = 0;
  `rg -n 'from "recharts"|chart\\.js|echarts' packages/ui/src` = 0; `pnpm --filter @ecommerce/ui typecheck`.
- **BR-14 (A-17 — mô tả tổng + bảng thay thế).** Mỗi `Chart` bắt buộc: `summary` (chuỗi mô tả tổng do app dựng) render
  thành `<p id="{id}-summary">` gắn `aria-describedby`; SVG `role="img"` + `aria-label` ngắn + `aria-describedby` trỏ
  summary; **bảng dữ liệu thay thế** qua `<details><summary>{labels.showTable}</summary>` + `ChartTable` (cột nhãn,
  từng series, tổng). Nếu màn đã có bảng tương đương (vd `report/revenue`), cho phép `alternativeTableId` trỏ tới
  bảng DOM hiện có thay vì lặp; **không** dùng `aria-hidden` lên bảng thay thế. `<title>` từng cột giữ nhưng **không**
  phải nguồn duy nhất. **Nguồn `id` (`D-382`, `UI-49-AQ1`):** `Chart` nhận `id?: string`; phân giải theo thứ tự
  `id` prop → `data-testid` (nếu khác rỗng) → hằng `"chart"`; dùng `<p id="{id}-summary">` + `aria-describedby="{id}-summary"`.
  Khối có **>1** `Chart` **phải** truyền `id` duy nhất (kể cả khi đã có `data-testid` khác nhau) để không trùng id.
  Kiểm: Vitest không `id`/`data-testid` ⇒ `chart-summary`; `data-testid="x"` ⇒ `x-summary`; `id="doanhThu"` ⇒
  `doanhThu-summary`; story 2 `Chart` không `id` ⇒ `axe` báo duplicate id (phải đỏ); mở `<details>` thấy
  `role="table"` đúng số dòng; `rg -n 'aria-describedby' packages/ui/src/patterns/Chart` ≥ 1.
- **BR-15 (`Chart` — ba trạng thái).** `loading` (Skeleton trong khung, `aria-busy`) · `empty` (`points/rows=0` ⇒
  `labels.empty`, **không** phải lỗi) · lỗi dữ liệu do **màn** xử lý (`ErrorState`), `Chart` không nhận `error`.
  Empty ≠ error: `Chart` rỗng không render `role="alert"`. Kiểm: story `Empty`/`Loading` khác nhau; Vitest
  `empty` không có `role=alert`; `axe` 0.

- **BR-16 (`PrintPreview`/`PrintTemplate` — trình bày).** 2 route in dựng bằng `PrintPreview` (khung giấy + toolbar
  `actions` **ẩn khi in**) + `PrintTemplate` (`Header`, `Meta`, `Lines`, `Totals`, `Signatures`). `print/bill/[id]` giữ
  khổ hẹp **380px** (`print/bill/[id]/page.tsx:44`) và thứ tự khối (tiêu đề → meta → dòng → tổng → ghi chú → cảm ơn);
  `inventory/bill/print` giữ `breakAfter: page`, nền trắng, bảng 7 cột + 3 ô ký. Giữ **mọi** giá trị đọc từ DTO server
  (không tính lại tiền); giữ `data-testid="bill-print"`; giữ `?ids=` tối đa 20. Kiểm: route render đủ khối; so ảnh
  §7; `axe` 0.
- **BR-17 (In không phụ thuộc JS).** Nội dung in là HTML **server-render**; `PrintPreview`/`PrintTemplate`/`Chart`
  không có `useEffect`/`window`/canvas. CSS in `@media print` ẩn `aside/header` + `print:hidden` (đã có
  `app/globals.css:112-130`); bổ sung rule cho `.ui-print-preview__toolbar` nếu toolbar là phần tử mới. Kiểm: Playwright
  `browser.newContext({ javaScriptEnabled: false })` mở 2 route in ⇒ thấy số hoá đơn/số phiếu + tổng tiền + dòng hàng
  trong HTML; nút In (JS) được phép không hoạt động; `rg -n 'useEffect|window\\.' packages/ui/src/patterns/PrintPreview
  packages/ui/src/patterns/PrintTemplate` = 0; `axe` 0.
- **BR-18 (Barcode/QR — chờ `D-xx`).** `PrintTemplate` có khe `barcodeSlot?: ReactNode` / `qrSlot?: ReactNode`;
  **không** render gì mặc định. **`D-376` chốt `U49-3` KHÔNG dựng `Barcode`/`QrCode`** (0 gói); chỉ thêm khi có
  dòng `D-xx` mới ghim tên gói + bản + gzip + lùi;
  khi dựng: `<svg role="img" aria-label>` + chữ mã người đọc được; QR có text thay thế (ngân hàng + số TK + số tiền).
  Dữ liệu QR ngân hàng **chưa có** trong `RetailBillDto` (`schema.d.ts:5053-5108` không có trường ngân hàng) ⇒ `U49-3`
  **không** truyền `qrSlot`. Kiểm: `rg -n "bwip|qrcode|qr-code" packages/ui/package.json apps/admin-web/package.json` = 0
  khi chưa có `D-xx`; 2 route in không có phần tử QR.
- **BR-19 (`/login` — trình bày).** `Card` + `FormField` + `Input` + `Button` + `Alert`; giữ **nguyên** server action
  `login` (`app/login/page.tsx:16-35`), input `name=username|password|next`, `type=email|password`, `autoComplete`,
  `required`, `defaultValue="admin@abp.io"`, **redirect theo 2 nhánh**: thiếu user/pass ⇒ `/login?error=missing`
  (**không** kèm `next`), sai thông tin ⇒ `/login?error=invalid&next=<encoded>`. Vá A-10: khối lỗi `role="alert"`,
  bỏ hex `#fef2f2` (`:74`). Giữ `auth.*` hiện có. Kiểm: route thiếu user/pass ⇒ `role=alert`; submit 1 request;
  `rg -n '#[0-9a-fA-F]{3,8}' apps/admin-web/app/login` = 0; `axe` 0 (sáng).
- **BR-20 (`/{business}` — trang chủ).** `PageHeader` (tiêu đề + link báo cáo) + `StatCard`×4 (wrapper
  `DashboardStats`; giữ `href` tới `report/revenue`, `pos/bill/list`, `order/manage`, `report/inventory`; giá trị
  `—` + hint "chưa tổng hợp" khi chưa có số) + `Chart` 7 ngày + `Card` khối luồng. Giữ 2 lời gọi `apiGetSafe`, nhãn
  `dashboard.*`, số `26px` (`StatCard size="lg"`). Empty ("chưa tổng hợp") **không** phải error. Kiểm: route 3 trạng
  thái; `axe` 0; ảnh `03`/`en-03` chỉ đổi thân màn (đã có trong §7).
- **BR-21 (Mẫu trang `Templates/Dashboard`, `Templates/BaoCao`).** Story ghép `StatCard` + `Chart` + `DataTable` +
  `ExportButton` + `DateRange`; dữ liệu giả, **0** gọi API/`fetch`; `labels` truyền qua props (`D-353`); mỗi mẫu có
  biến thể sáng + tối + compact và 3 trạng thái loading/empty/error (error do `DataTable`/`ErrorState`, **không** dùng
  empty). Kiểm: `pnpm --filter @ecommerce/ui build-storybook` exit 0; axe 2 theme = 0 serious/critical; ảnh story §7.
- **BR-22 (i18n).** Mọi chuỗi người dùng thấy trong 8 route + 4 component qua `next-intl`; `vi` gốc, `en` phủ **100%**;
  khoá ASCII không dấu; **không thêm namespace** (giữ đúng 6: `common`, `shell`, `menu`, `auth`, `dashboard`, `format`);
  khoá mới dưới `common.*` (nhóm `common.orders.*`, `common.products.*`, `common.reports.*`, `common.print.*`,
  `common.chart.*`, `common.filterForm.*`), dùng lại `auth.*`/`dashboard.*`/`common.pageHeader.*`/`common.dataTable.*`/
  `common.pagination.*`/`common.retry`/`common.notAvailable`. Chuỗi `vi` đang hiện giữ **nguyên văn**. Kiểm:
  `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0; `rg -nP '[\\x{00C0}-\\x{1EF9}]'` trên 8 route + 4
  component (`-g '!*.test.*'`, sau lọc comment) = 0.
- **BR-23 (Token + AA).** Chỉ token `02` cho màu/cỡ/khoảng cách/bo góc/bóng; **0** hex/rgb trong tệp `.tsx` phạm vi
  (trừ tệp token/`globals.css`). Mọi cặp **§3.13** đạt AA (chữ ≥ 4.5, đồ hoạ/viền ≥ 3) **cả sáng và tối** (tối chỉ
  Storybook tới `WP-51` — `D-344`). Chart không dùng màu làm tín hiệu duy nhất (kèm nhãn/bảng). Kiểm:
  `rg -n '#[0-9a-fA-F]{3,8}|rgba?\\('` trên 8 route + 4 component = 0; `pnpm --filter @ecommerce/ui contrast` xanh;
  axe 2 theme = 0 serious/critical.
- **BR-24 (Ba trạng thái — X3).** Mỗi màn có loading (`PageSkeleton`; thêm `loading.tsx` cho `order/manage`,
  `order/manage/[id]`, `product/item`, `report/revenue`, `[business]`), empty (`EmptyState`) và error (`ErrorState` +
  `Thử lại`); **empty ≠ error**; rỗng-do-lọc có `Xoá lọc`. **Dashboard (`D-381`):** 2 fallback `apiGetSafe` đổi sang
  `null` làm sentinel; `kpi === null || doanhThu7Ngay === null` ⇒ `ErrorState` + "Thử lại" (`Button asChild`/`Link`
  sibling) **vô điều kiện**; `daTongHop=false`/`ngayTongHopMoiNhat=null` **vẫn là empty** (`—` + "chưa tổng hợp"),
  không `role=alert`. **Ca dữ liệu thiếu vs 0:** `null`/`undefined` ⇒ `—` (`common.notAvailable`), còn `0` hợp lệ (doanh thu 0,
  COD 0, số dòng 0) vẫn render `0`. Kiểm: story/route 3 trạng thái; Vitest khẳng định cả hai; `axe` 0.
- **BR-25 (Bàn phím & focus).** `ChartTable` mở/đóng bằng `Enter`/`Space` trên `<summary>`; `PageTabs` là link
  (`Enter`), `aria-current`; `DataTable` sort bằng nút; `Pagination` biên `disabled` thật; panel huỷ `OrderActions`
  `aria-expanded` + `Enter`/`Space`; `PrintPreview` toolbar có nút `In` bấm được; focus ring `--focus-ring-color`
  thấy ở mọi phần tử tương tác; Chart SVG **không** nhận `tabIndex` (không tương tác). Kiểm: Vitest ma trận phím §4.1;
  `axe` 0.
- **BR-26 (Màn hẹp).** ≥1280 là chính; **1024 không vỡ**: bảng cuộn ngang (cột ghim vẫn dính), filter wrap, tab cuộn,
  `document.scrollingElement.scrollWidth <= clientWidth`. Route in giữ khổ 380px (không responsive theo viewport).
  **<1024:** không dựng Drawer (`D-371` Q1). Kiểm: Playwright 1280/1024 chụp + đo `scrollWidth`; `axe` 0.
- **BR-27 (Ngân sách bundle — `D-361`).** 0 gói mới; `tools/kiem-ngan-sach-bundle.ps1` exit 0; route `order/manage`
  (đang `DangKy`; baseline `NganSachByte = 267264` B = **261 KiB**, `D-361`) **không vượt `NganSachByte`**; không route
  nào mới vượt 200 KB mà không có `D-xx`.
  Chart/PrintPreview thêm vào chunk chung không làm route danh sách vượt ngưỡng. Kiểm:
  `pnpm --filter @ecommerce/admin-web build` rồi `pwsh -File tools/kiem-ngan-sach-bundle.ps1` exit 0.
- **BR-28 (Ảnh dự kiến đổi).** Đúng danh sách §7: **10 ảnh route** + **13 ảnh story mới**; `product/inventory` và
  `report/inventory` **0 px**; 19 ảnh route còn lại của bộ 26 route `07` §7.1 **0 px**. Mọi khác biệt ngoài danh sách ⇒
  `qa` coi **đỏ**. Kiểm: `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts`
  (chỉ 10 PNG route đổi); harness story chỉ thêm đúng 13 PNG §7.
- **BR-29 (Không đổi nghiệp vụ/API).** Giữ idempotency/optimistic hiện có, che PII (ngoài phạm vi), single-flight,
  validate client, mã lỗi; `schema.d.ts` 0 diff; 8 luồng E2E xanh; số ca test **không giảm**. Kiểm:
  `git diff --exit-code packages/api-client/src/schema.d.ts`; `tools/e2e.ps1` 8/8; `pnpm test` không giảm.
- **BR-30 (Reduced motion & a11y phụ).** Chart/Sparkline **không animation** (hoặc tắt khi `prefers-reduced-motion`);
  `PageSkeleton` không nhấp nháy > 3 Hz; `<html lang>` theo locale; không thêm `role=img` thiếu tên; axe story
  `Chart` 2 theme + 2 route in (sáng) = 0 serious/critical. Kiểm: Vitest/Playwright `prefers-reduced-motion: reduce`
  (0 transition trên `.ui-chart`); `axe` 0.

### 1.5 Câu hỏi đã chốt (giữ để tra cứu)

**Đã chốt** bởi `D-376`–`D-382` (02/12/2026, N166, hàng `U49-1`). Không còn câu nào chờ `decider`.

| # | Câu hỏi | Đã chốt | Hệ quả cho `U49-2`/`U49-3` |
|---|---|---|---|
| **UI-49-Q1** | **Thư viện mã vạch/QR** dùng hay không? | **Đã chốt — `D-376` (a):** 0 gói mới ở `WP-49`; chỉ khe `barcodeSlot`/`qrSlot`; `Barcode`/`QrCode` hoãn tới khi có `D-xx`. | `U49-3` **không** dựng `Barcode`/`QrCode`, không truyền `qrSlot`; `package.json`/lock 0 diff. |
| **UI-49-Q2** | **API primitive Chart** và có dùng thư viện chart không? | **Đã chốt — `D-377` (a):** SVG thuần server-render; `Bar`/`Line`/`Ratio`/`Sparkline` cùng `patterns/Chart/`; 0 Recharts/Chart.js/visx; 0 `"use client"`. | API `Chart`/`RatioChart`/`Sparkline`/`ChartTable` theo §6.1–§6.4; A-17 bắt buộc. |
| **UI-49-Q3** | **Cơ chế in** giữ hay đổi? | **Đã chốt — `D-378` (a):** CSS `@media print` + 2 route in sẵn có + `window.print()`, nâng cấp `PrintPreview`/`PrintTemplate`; không PDF/endpoint/iframe. | Giữ khổ bill 380px, phiếu kho `a4` (§3.8); in không-JS (BR-17). |
| **UI-49-Q4** | **Phạm vi Đăng nhập/Trang chủ** | **Đã chốt — `D-379` (a):** chỉ đổi lớp trình bày; giữ luồng auth và 2 lời gọi dashboard. | `/login` giữ server action; dashboard giữ 2 `apiGetSafe` (chỉ đổi fallback theo Q6). |
| **UI-49-Q5** | **Có đụng API `packages/ui` đã đóng ở `WP-47` không?** | **Đã chốt — `D-380` (a):** chỉ additive; không sửa `StatCard`/`DataTable`/`PageHeader`/`PageTabs`/`Pagination`/`ExportButton`/`EmptyState`/`ErrorState`. | `Sparkline` độc lập; `StatCard` giữ ruột; ảnh `story-pat-patterns-statcard-sparkline.png` 0 px. |
| **UI-49-Q6** | **Trang chủ tách lỗi khỏi rỗng thế nào?** | **Đã chốt — `D-381` (b):** đổi fallback **2 lời gọi `apiGetSafe`** sang `null` sentinel; lỗi ⇒ `ErrorState` + "Thử lại"; empty vẫn empty. | Xem §3.10/§3.12/BR-24. |
| **UI-49-AQ1** | **Nguồn `id` cho `aria-describedby` của `Chart`** (server, không `useId`) | **Đã chốt — `D-382` (a):** `id?: string` additive; phân giải `id` → `data-testid` (khác rỗng) → `"chart"`; >1 `Chart` phải truyền `id` duy nhất. | §6.1 + BR-14. |

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện tại ↔ đích

Nguồn Nhanh: [`01`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 (token), §2.2 (khung nhìn), §3 (route thật), §4.1–§4.2
(cột/tab đơn hàng, cột sản phẩm); [`04`](../nhanh/04-web-admin-nextjs.md) §3.3 (bản đồ component), §5 (18 màn P0),
§6.1 (bảng 20 cột), §6.3 (POS/in). Hiện tại: 8 route đo N166. Đích: pattern `WP-45`/`WP-46`/`WP-47` (đã dựng) +
`Chart`/`PrintPreview` mới.

| Hạng mục | Nhanh (nguồn) | Hiện tại (đo N166) | Đích `WP-49` | Xử lý |
|---|---|---|---|---|
| Topbar | 52px, `#252B36`, Inter 14px (`01` §2.2) | shell `WP-47` | giữ | 0 |
| Sidebar | ~256px / thu gọn 64 (`01` §2.2) | `WP-47` | giữ; `<1024` hoãn `WP-51` | 0 |
| Nền app | `#E2E6ED` (`01` §2.1) | `--surface-app` `#F5F7FA` (S3) | token | cố ý (S3) |
| Thẻ/card | trắng, viền `#DEE2E6` 1px (`04` §3.1) | `.nh-card` không bóng | `Card` + `--shadow-sm` | bóng thẻ đổi — §7 |
| Đầu bảng | **36px**, nhãn 13/600 (`01` §2.2, `04` §3.2) | bảng tự chế 12px + header xám (`order/manage:298-309`, `product/item:129-140`) | `Table` `--table-header-h` 36 | nhãn cột 12→13px — §7 |
| Dòng bảng | 48–56px (`04` §3.1) | 52px | 52 / compact 40 (chỉ Storybook) | 0 route sáng |
| Padding ô | 12px dọc / 20px ngang (`01` §2.1) | 8/20 (AQ9) | giữ 8/20 | cố ý (AQ9) |
| Tab + badge | tab + badge số (`01` §4.2) | order 14 tab + badge; product 4 tab, badge chỉ "Tất cả"; không `aria-current` (`order/manage:168-196`, `product/item:70-98`) | `PageTabs` + `CountBadge`, `aria-current` | vá A-09 — §7 |
| Filter bar | một hàng pill + select + date + Lọc/Lưu (`01` §2.2) | form `nh-card` + `<select>`/`<input>` | `FilterForm` adapter (GET), **không** menu `Lưu bộ lọc` | cố ý (đợt 1) |
| Bảng nhóm đơn | nhóm theo ngày (`04` §3.3) | `<tbody>` riêng mỗi ngày (`order/manage:312-373`) | `DataTable grouped` + `scope=rowgroup` | vá A-16 |
| Phân trang | `1–30/158` (`01` §2.2) | order 20, product 20 | `Pagination` giữ 20 | **cố ý** (D6) |
| Nút chính | xanh lá `#059669` (`01` §2.1) | `--action-primary` `#047857` (`D-356`) | `Button variant="primary"` | 0 (đã duyệt) |
| Link/tab active | `#0C83FF` (`01` §2.1) | `--primary` (3.68) | `--link-text` `#0A6FD9` (4.90) | AA — §7 |
| Badge trạng thái | nền nhạt + chữ đậm (`04` §3.2) | hex `#ecfdf5`/`#fef2f2`/`#fffbeb` (`OrderStatusBadge:3-9`) | `--<tone>-soft`/`-on-soft` | hết hex + AA |
| KPI | 24–26px số tabular (`04` §5 #3) | dashboard 26px, report 24px | `StatCard` `lg`/`md` | 0 cỡ số |
| Biểu đồ | Nhanh không đo chi tiết | SVG 720×220; hex truyền ở call site (`dashboard:150` `bMau="#94a3b8"`, `revenue:226` cùng hex; `aMau="var(--primary)"`) | `Chart` 720×220, tone token, **bảng thay thế** | A-17; màu token |
| Bảng in | Nhanh có `setting/print` + `PrintPreview` (`04` §3.3, §5 #18) | tự viết, khổ 380px (`print/bill:44`) | `PrintPreview`/`PrintTemplate`, cùng khổ | 0 API |
| Mã vạch/QR | `/product/barcode/export`; QR chuyển khoản (chưa đo) | **0** | chỉ khe `barcodeSlot`/`qrSlot`; **không dựng** `Barcode`/`QrCode` ở `U49-3` (`D-376`) | Q1 |
| Đăng nhập | form + SSO-ready (`04` §5 #1) | `nh-card` + input + nút (`login:60-86`) | `Card` + `FormField` + `Button` + `Alert` | vá A-10 |

**Chỗ cố ý khác Nhanh + lý do:**

1. **Cỡ trang 20** (Nhanh 30): đổi `pageSize` là đổi request/ảnh/E2E — trái D6 (`D-371` Q3 cùng nguyên tắc).
2. **Tiền `vi` giữ dấu chấm** `1.470.000` (`D-347`), không sang phẩy `150,000` của `04` §6.1.
3. **Tab dùng link + `aria-current`**, không `role=tab` (`D-359` Q4).
4. **Không thêm ColumnChooser/BulkActionBar/In tem SP** vào màn chưa có — pha này chỉ đổi lớp trình bày.
5. **In giữ 380px** (khổ bill hiện tại) — số đo Nhanh cho khổ giấy in **chưa đo**; đổi khổ cần `D-xx`.
6. **Không dùng thư viện chart/QR** — `D-329` (chart) + Q1 (QR).

---

## §3. Giải phẫu

### 3.1 Quy ước chung (kế thừa `05` §3.1 / `06` §3.1 — bắt buộc)

- **Token, không hex:** mọi màu/khoảng cách/bo góc/bóng đọc `var(--…)`; hằng hình học literal chỉ `1px` viền, `2px`
  gạch chân/offset focus, icon `16/20px`.
- **Component ở đâu (`01` §3.3, D1):** pattern/primitive dùng chung lên `packages/ui`; component nối dữ liệu/API
  (`OrderActions`, `OrderStatusBadge`, `ExportCsvButton`, `StackedBarChart`) **ở lại** `apps/admin-web`; wrapper client
  §1.2 ở app.
- **Không dựng lại pattern:** màn **ghép** pattern đã có; `FilterForm` là **adapter mỏng** đúng khuôn `08` §6.2
  (Card + `<form>` + `Input`/`Select`/`Button`; `Select` primitive đi kèm `<input type="hidden" name>` để form GET vẫn
  gửi tham số; không saved-filters/Dialog/localStorage/debounce).
- **Ranh giới RSC/client (`01` §13.1):** page server không truyền hàm sang client; `Chart`/`PrintPreview`/`PrintTemplate`
  là **server component**; `ChartTable` dùng `Table` (client) nhưng chỉ nhận dữ liệu tĩnh.
- **`ErrorState` API thật:** chỉ `title/description/code/details` + cặp `onRetry`/`retryLabel`. Lỗi **cấp trang** ⇒
  `ErrorState` **không** `onRetry` + `<Button asChild><Link>` "Thử lại" **sibling** (RSC không truyền hàm); lỗi **trong**
  wrapper client ⇒ `onRetry`.
- **Nhãn qua `labels`** (`D-353`): tệp `.tsx` của app đọc `useTranslations`/`getTranslations` rồi truyền; `packages/ui`
  **0** `next-intl`, **0** chuỗi Việt trong primitive/pattern (story/test được phép).
- **Trạng thái chung:** `default · hover · focus-visible · disabled · loading · error/empty`; nút gửi async dùng
  `Button loading` + single-flight.
- **Theme tối:** app phát `light` tới `WP-51`; ảnh tối **chỉ Storybook**. **Compact:** chỉ Storybook.
- **Class:** dùng `ui-…` của pattern; không thêm `.nh-*` mới; nơi còn `.nh-*` đổi sang pattern tương ứng (trừ bản in
  đang cần `.nh-table` cho CSS in — xem 3.8).

### 3.2 Đơn hàng — `order/manage` (danh sách)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `order/manage/page.tsx:154-165` (`h1` + mô tả + `1–20/total`) | `PageHeader` (title + description + tổng ở `description`) |
| Tab | `:168-196` link 38px, badge tự viết, hex `#fff` (`:188`) | `PageTabs` + `CountBadge`, `aria-current="page"`; nhãn theo `tab.key` (fallback `tab.label`) |
| Lọc | `:199-277` form GET + 6 ô | `OrderFilterForm` wrapper (GET; `tab,q,type,source,warehouseId,from,to`) |
| Bảng | `:296-376` `<table class="w-full text-[12px]">`, `<tbody>` theo ngày | `DataTable grouped` (wrapper `OrderListTable`): cột Số đơn · Loại/Nguồn · Trạng thái · Thanh toán · Tiền hàng · COD · Vận đơn · Dòng; nhóm ngày `scope="rowgroup"`; link số đơn ở cột đầu |
| Trạng thái | `:279-294` (lỗi/rỗng tự viết) | `ErrorState` (kèm mã lỗi) / `EmptyState` + hướng dẫn |
| Phân trang | `:378-390` `aria-disabled` trên `<Link>` | `Pagination` (`20`, `[20]`), biên `disabled` thật, **nằm trong `OrderListTable`** (client) |

**Trạng thái:** loading (`loading.tsx` mới → `PageSkeleton list`); empty = chưa có đơn; emptyFiltered = có `Xoá lọc`;
error = `ErrorState` + `Thử lại`. **Dark/compact:** chỉ story; token tự đúng.

### 3.3 Đơn hàng — `order/manage/[id]` (chi tiết)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Breadcrumb + header | `[id]/page.tsx:97-131` | `Breadcrumb` + `PageHeader` (số đơn + badge + tổng/COD) |
| Tab | `:134-155` (3 tab, không `aria-current`) | `PageTabs` (`?tab=`; `info`/`lines`/`history`; `history` theo điều kiện) |
| Thông tin | `:159-200` lưới `div` `O` | `DescriptionList` (2 cột) |
| Dòng hàng | `:202-238` `<table>` tự chế | `DataTable` (wrapper `OrderLinesTable`) |
| Lịch trình | `:240-269` `<ol>` | `Timeline` (`<ol>` + `<time>`) |
| Hành động | `:272-287` rail `OrderActions` | `OrderActions` (3.4) |
| Khung | `:157` `grid-cols-[1fr_320px]` | `DetailLayout` (main + rail 320) |

**Giữ:** `?tab=`, 2 lời gọi (`/orders/{id}`, `/history?maxResultCount=50`), điều kiện tab `history`, cảnh báo bước cuối.
**Trạng thái:** loading (`PageSkeleton detail`), empty (lịch sử rỗng / dòng hàng 0), error (`ErrorState` + "Về danh sách").

### 3.4 Đơn hàng — `OrderActions` + `OrderStatusBadge`

| Phần | Hiện tại (`OrderActions.tsx`) | Đích |
|---|---|---|
| Khung | `:106-121` `nh-card`, chữ xám `--text-muted` | `Card` + tiêu đề; mô tả dùng `--text-muted-strong` |
| Nút chuyển | `:128-162` `<button class="nh-btn">` | `Button` (primary cho bước xuất kho `den===1`; còn lại secondary) + `disabled` khi `dangChay` |
| Panel huỷ | `:182-260` `<select>`/`<input>` + 2 nút | `FormField` + `Select`/`Input` + `Button`; trigger `Huỷ đơn…` có `aria-expanded`/`aria-controls`; panel `role="group"` + `aria-labelledby` |
| Kết quả | `:263-284` div nền hex, chữ `--success`/`--danger` | `Alert tone="success"|"danger"`, `role="status"`/`role="alert"`; cảnh báo dùng `--warning-on-soft` |
| Đã huỷ | `:106-112` | `Alert tone="danger"` (giữ câu "hấp thụ") |

- **Giữ nguyên:** `goi()` fetch + payload, `sortTransitions`, `FULFILLMENT_LABEL`, `CANCEL_OPTIONS`, `REASON_OPTIONS`,
  `router.refresh()`, single-flight, điều kiện `canCancel`/`isCancelled`.
- `OrderStatusBadge`: map `toneOf()` sang `Badge` (3.1 BR-09); giữ nhãn server; bỏ `TONE_STYLE` hex.

### 3.5 Sản phẩm — `product/item` (danh sách)

| Phần | Hiện tại (`product/item/page.tsx`) | Đích |
|---|---|---|
| Tab | `:70-98` 4 tab, badge chỉ "Tất cả", link tự viết | `PageTabs` (4 mục; `count` chỉ mục "Tất cả"; `aria-current`) |
| Lọc | `:101-119` form GET `q` + hidden `status` | `ProductFilterForm` wrapper (GET) |
| Bảng | `:128-178` `nh-table` 8 cột, badge hex `:161-166` | `DataTable` (wrapper `ProductListTable`) + `Badge tone`; nhãn cột 13px |
| Rỗng/lỗi | `:121-149` | `ErrorState` / `EmptyState` |
| Phân trang | `:180-200` `aria-disabled` | `Pagination` (`20`, `[20]`), **nằm trong `ProductListTable`** (client) |

**Giữ:** `q,status,page`, 8 cột, `tbody tr` lọc theo text, link mã SP, `dateOnly`/`money` (dùng `lib/format`, không hàm
`money` cục bộ `:33-36` — thay bằng `money` chung).

### 3.6 Báo cáo — `report/revenue`

| Phần | Hiện tại (`report/revenue/page.tsx`) | Đích |
|---|---|---|
| Header | `:107-120` `h1` + 2 nút | `PageHeader` + `RevenueExport` (ExportButton) + link báo cáo tồn |
| Lọc | `:122-163` form GET 3 ô + checkbox | `RevenueFilterForm` (GET `tu,den,nguon,theoThang`) |
| KPI | `:183-212` 4 `nh-card`, số 24px | `StatCard`×4 (`size="md"`) **trong `RevenueStats`** (client; `sparklineAlt` là hàm) |
| Biểu đồ | `:214-227` `StackedBarChart` + legend hex `#94a3b8` | `Chart` bar xếp chồng + legend `Badge`/chấm token; `summary` + bảng thay thế A-17 |
| Bảng doanh thu | `:229-258` `nh-table` 6 cột | `DataTable` (wrapper `RevenueTable`) |
| Bảng đơn | `:271-303` `nh-table` 3 cột | `DataTable` (cùng wrapper, hoặc `Table` tĩnh — server, 0 hàm) |
| Chưa tổng hợp | `:172-181` `nh-card` | `Alert tone="info"` (giữ câu "không phải 0 đồng") |
| Định nghĩa tiền | `:260-269` | `Card` + `--text-muted-strong` |

**Giữ:** `?tu,den,nguon,theoThang`; 2 lời gọi; 4 số KPI (kể cả `—`); cột CSV/bảng; `csvFileName("doanh-thu", ky)`;
`daTongHop=false` là **empty**, không phải lỗi; `0` hợp lệ vẫn hiện `0`.

### 3.7 In — `print/bill/[id]` (hoá đơn bán lẻ)

| Phần | Hiện tại (`print/bill/[id]/page.tsx`) | Đích |
|---|---|---|
| Khung | `:44` `maxWidth: 380`, căn giữa | `PrintPreview width="receipt"` (380px), nền trắng, `margin: 0 auto` |
| Toolbar | `:45-47` `print:hidden` + `PrintButton` | `actions` của `PrintPreview` = `PrintToolbar` (ẩn khi in) |
| Tiêu đề | `:49-56` "HOÁ ĐƠN BÁN LẺ" + số + giờ + kho | `PrintTemplate.Header` (giữ chữ, 16px/600, `dateTime`) |
| Huỷ | `:58-63` "*** ĐÃ HUỶ ***" | `PrintTemplate` + `Alert tone="danger"` in được (không dùng `print:hidden`) |
| Bảng dòng | `:65-91` 4 cột | `PrintTemplate.Lines` (4 cột; tiền theo `money`/`qty`) |
| Tổng | `:93-115` `Dong` tự viết | `PrintTemplate.Totals` (giữ nhãn/giá trị, `PHẢI TRẢ` 13px/600) |
| Ghi chú/cảm ơn | `:117-126` | `PrintTemplate` (`Note`, `Footer`) |

**Giữ:** đọc **mọi** số từ `RetailBillDto` (không tính lại), `PrintButton` tự in sau 400ms (`PrintButton.tsx:11-14`),
`apiGetSafe` + fallback `null` ⇒ "Không mở được hoá đơn" + "Về danh sách". **0 API.**

### 3.8 In — `inventory/bill/print` (phiếu kho)

| Phần | Hiện tại (`inventory/bill/print/page.tsx`) | Đích |
|---|---|---|
| Toolbar | `:88-98` `print:hidden` + `PrintButton` | `PrintPreview actions` (`PrintToolbar`), ẩn khi in |
| Phiếu | `:100-211` `<section class="nh-card">`, `breakAfter: page`, nền `#fff` (`:104`) | `PrintTemplate width="a4"` (chốt `D-378`; A4 210×297mm — chưa đo trên máy in thật), giữ `break-after: page`; thay `#fff` bằng `var(--surface)`; **không** dùng `Card` bóng |
| Tiêu đề | `:106-112` "PHIẾU {TYPE}" + số/ngày/trạng thái | `PrintTemplate.Header` (giữ câu "NHÁP (chưa ghi sổ)") |
| Meta | `:114-141` lưới 2 cột | `PrintTemplate.Meta` (2 cột; nhãn `--text-muted-strong`) |
| Bảng | `:143-195` 7 cột + 3 dòng tổng | `PrintTemplate.Lines` (7 cột; `qty` 3 lẻ, `amount`) |
| Ký | `:197-205` 3 ô | `PrintTemplate.Signatures` (3 vai trò) |
| Ghi chú | `:207-210` | `PrintTemplate.Footer` |

**Giữ:** `?ids=` (tối đa 20), `data-testid="bill-print"` (cả nhánh rỗng `:73`), xử lý 1 phiếu hỏng không sập bản in,
`.nh-table` **chỉ còn ở bản in** (CSS in `globals.css:112-130` phụ thuộc `.nh-table`), `TOI_DA_PHIEU=20`. **0 API.**
**Lưu ý:** đợt 1 (`07` §3.9 hàng 4) ghi "giữ nguyên bản in 0 px"; `WP-49` **thay** bằng `PrintPreview`/`PrintTemplate`
(hàng `U49-1` giao), nên `11-inventory-bill-print.png` **đổi** — ghi §7.

### 3.9 Đăng nhập — `/login`

| Phần | Hiện tại (`app/login/page.tsx`) | Đích |
|---|---|---|
| Khung | `:51-53` `min-h-screen` + `max-w-[380px]` | giữ; `Card` cho form |
| Tiêu đề | `:53-58` | `h1` 22/600 + mô tả `--text-muted-strong` |
| Form | `:60-86` `<form action={login}>`, 2 label + input | `LoginForm` (client nếu cần) + `FormField` + `Input` + `Button`; giữ `name`, `type`, `autoComplete`, `required`, `defaultValue` |
| Lỗi | `:73-77` div nền `#fef2f2` | `Alert tone="danger"` `role="alert"`; map `missing`/`invalid` |
| Gợi ý dev | `:83-85` | giữ (đổi qua `auth.devHint`) |

**Giữ:** `redirect` khi có session (`:46-48`), `DEFAULT_BUSINESS`, `next`, `force-dynamic`. **0 shell.**
**Ảnh:** `02-login.png` + `en-02-login.png` đổi (trước đây `07` §7.1 ghi 0 ảnh vì chỉ đổi shell; đợt 2 đổi thân màn).

### 3.10 Trang chủ — `/{business}` (dashboard)

| Phần | Hiện tại (`app/[business]/page.tsx`) | Đích |
|---|---|---|
| Header | `:106-122` | `PageHeader` + link báo cáo (`actions`) |
| KPI | `:124-136` 4 `Link class="nh-card"` 26px | `StatCard`×4 (`size="lg"`, `href`, `labels`); wrapper `DashboardStats` |
| Biểu đồ | `:138-151` `StackedBarChart` + legend | `Chart` 7 ngày (bar xếp chồng) + `summary` + bảng thay thế A-17 |
| Luồng | `:153-162` `Card` danh sách | `Card` giữ nội dung `t.rich` |
| Số chưa tổng hợp | `:58-59,72-98` `—` + hint | giữ; **empty** (`daTongHop=false`/`ngayTongHopMoiNhat=null`) ≠ error |
| Lỗi tải | `apiGetSafe` nuốt lỗi, fallback `{}` hoá 0 | **`D-381`:** 2 fallback đổi sang `null`; `kpi===null || doanhThu7Ngay===null` ⇒ `ErrorState` + "Thử lại" (`Button asChild`/`Link` sibling), ẩn 4 thẻ + chart; **vô điều kiện** |

**Giữ:** đúng 2 lời gọi `apiGetSafe` (chỉ đổi fallback `null`), `dashboard.*`, `href` 4 thẻ, `money/int/qty` với `locale`, `t.rich`.
**Dark/compact:** chỉ Storybook.

### 3.11 Bảng chuyển đổi trạng thái (dùng chung)

| Thành phần | default | hover | focus-visible | active/chọn | disabled | loading | lỗi |
|---|---|---|---|---|---|---|---|
| `PageHeader` action | primary | `--action-primary-hover` | ring | — | — | `Button loading` | — |
| `PageTabs` | link `--text` | nền `--surface-alt` | ring | `aria-current` + `--link-text` + gạch 2px | — | — | — |
| `FilterForm` | `Card` + `<form>` | — | ring từng control | — | control | — | — |
| `DataTable` dòng | `--surface` | `--surface-row-hover` | ring | `--primary-soft` | — | skeleton 5 dòng | `role=alert` + retry |
| `Pagination` | `Button secondary` | hover | ring | — | biên: `disabled` thật | `disabled` | — |
| `Badge` trạng thái | `--<tone>-soft`/`-on-soft` | — | — | — | — | — | — |
| `Chart` | SVG + summary | — | `<details>` summary có ring | — | — | Skeleton | màn xử lý |
| `PrintPreview` | khung giấy | — | toolbar ring | — | khi in ẩn toolbar | — | — |
| `OrderActions` nút | primary/secondary | hover | ring | — | `dangChay` | nhãn "Đang…" | `Alert role=alert` |

### 3.12 Ba trạng thái theo màn (X3)

| Màn | loading | empty | error |
|---|---|---|---|
| `order/manage` | `loading.tsx` → `PageSkeleton list` | chưa có đơn | `ErrorState` + `Thử lại` |
| `order/manage/[id]` | `loading.tsx` → `PageSkeleton detail` | lịch sử/dòng hàng rỗng | `ErrorState` (không `onRetry`) + `<Link>` "Về danh sách" |
| `product/item` | `loading.tsx` → `PageSkeleton list` | chưa có SP | `ErrorState` + `Thử lại` |
| `report/revenue` | `loading.tsx` → `PageSkeleton list` | `daTongHop=false` (không phải 0) / kỳ không chứng từ | `ErrorState` + `Thử lại` |
| `print/bill/[id]` | — (trang in server-rendered; không skeleton trước khi in) | "Không mở được hoá đơn" | cùng nhánh (không tìm thấy/quyền) |
| `inventory/bill/print` | — (trang in server-rendered; không skeleton trước khi in) | "Không có phiếu nào để in" | từng phiếu hỏng bị bỏ qua, có ghi chú |
| `/login` | — (form) | — | `Alert role=alert` (missing/invalid) |
| `/{business}` | `loading.tsx` → `PageSkeleton list` | "chưa tổng hợp" (`—`), **không** `role=alert` | `kpi===null || doanhThu7Ngay===null` ⇒ `ErrorState` + "Thử lại" (vô điều kiện, `D-381`) |

> **`null` vs `0`:** `null`/`undefined` ⇒ `—` (`common.notAvailable`); `0` hợp lệ (doanh thu 0, COD 0, số dòng 0)
> ⇒ hiện `0`. Áp cho 8 màn; `report/revenue` kiểm cả `daTongHop` (không phải 0) và kỳ có 0 chứng từ.

### 3.13 Tương phản (AA — số lấy từ [`02`](02-token.md) §2.1 §3.10 / [`08`](08-chuyen-dot-1.md) §3.15)

| Cặp (vai trò) | Sáng | Tối | Ngưỡng | Đạt |
|---|---|---|---|---|
| `--text` / `--surface` (ô bảng, thẻ) | **17.85** | **11.87** | 4.5 | ✓ |
| `--text-muted-strong` / `--surface` (mô tả, nhãn) | **7.58** | — | 4.5 | ✓ |
| `--text-muted-strong` / `--surface-app` | **7.06** | **12.02** | 4.5 | ✓ |
| `--link-text` / `--surface` (link, tab active) | **4.90** | **5.75** | 4.5 | ✓ |
| trắng / `--action-primary` (nút chính) | **5.48** | **5.48** | 4.5 | ✓ |
| `--success` / `--surface` (series "success") | **3.77** | — | 3 (đồ hoạ) | ✓ |
| `--danger` / `--surface` (series "danger", viền lỗi) | **3.76** | — | 3 (đồ hoạ) | ✓ |
| `--warning-on-soft` / `--surface` (series "warning") | **≥ 6.68** (suy từ cặp `-on-soft`/`-soft`) | **≥ 8.85** | 4.5 | 🔶 chưa đo; `a11y` đo `U49-4` |
| `--info-on-soft` / `--surface` (series "info") | **≥ 8.01** (suy từ cặp `-on-soft`/`-soft`) | **≥ 8.36** | 4.5 | 🔶 chưa đo; `a11y` đo `U49-4` |
| `--border-strong` / `--surface` (viền control, cột ghim) | **4.76** | **3.07** | 3 (UI) | ✓ |
| `--focus-ring-color` / `--surface` | **4.90** | **5.75** | 3 (UI) | ✓ |
| đen / trắng (bản in) | **21.0** | — | 4.5 | ✓ |

- **Cấm** `--text-muted` trên `--surface-app` (4.43) — dùng `--text-muted-strong` (`02` E2).
- **Cấm** `--success`/`--warning` làm **chữ** trên nền nhạt; dùng `--<tone>-on-soft`. Chart dùng 2 token này cho
  **đồ hoạ** (ngưỡng 3:1) là hợp lệ.
- **Compact:** chỉ `--row-h` 52→40, `--control-h` 36→32; tỉ lệ trên **không đổi**.

---

## §4. Hành vi

### 4.1 Bàn phím

| Bề mặt | Phím | Hành vi |
|---|---|---|
| `PageTabs` | `Tab`; `Enter` | tới/bấm link tab; mục hiện tại `aria-current="page"`; không `role=tab` |
| `FilterForm` | `Tab`; `Enter` trong ô văn bản | submit `Lọc` một lần; `Esc` đóng popover `Select` |
| `DataTable` | `Tab`/`Shift+Tab`; `Enter` trên header sort | đổi sort `asc→desc→none`; `aria-sort` chỉ cột đang sort |
| `DataTable grouped` | `Tab` | dòng nhóm `scope="rowgroup"` được đọc như tiêu đề nhóm; không có vùng bấm chỉ-chuột |
| `Pagination` | `Tab`; `Enter`/`Space` | Trước/Sau; biên `disabled` thật |
| `Chart` | `Tab`; `Enter`/`Space` trên `<summary>` | mở/đóng bảng dữ liệu thay thế; SVG không nhận focus |
| `OrderActions` | `Tab`; `Enter`/`Space` | mở panel huỷ (`aria-expanded` đổi); chuyển trạng thái một lần khi đang gửi |
| `PrintPreview` | `Tab`; `Enter` | tới nút `In`; toolbar ẩn khi in nhưng vẫn có trong DOM |
| `LoginForm` | `Tab`; `Enter` | submit form; lỗi `role=alert` được đọc |

Mỗi dòng là yêu cầu `user-event` (Vitest) hoặc Playwright; `a11y` chạy lại ở `U49-4`.

### 4.2 Chuột & trạng thái

- Nút gửi async: disable + single-flight; lỗi ⇒ mở lại nút, `Alert` lỗi xuất hiện.
- Dòng bảng chỉ mở chi tiết qua link/nút — không biến toàn dòng thành vùng bấm.
- Chart: click legend (nếu có) **không** ẩn series (không thêm tương tác ngoài phạm vi); chỉ `<details>` mở bảng.
- In: `PrintButton` gọi `window.print()`; tự in sau 400ms giữ nguyên (`PrintButton.tsx:11-14`).

### 4.3 Màn hẹp

- **≥1280px:** chính; sidebar 256/64 theo shell `WP-47`.
- **1024–1279px:** filter wrap; bảng cuộn ngang (cột ghim dính); tab cuộn; `scrollWidth <= clientWidth`.
- **<1024px:** không dựng Drawer (`D-371` Q1); route in giữ 380px, không responsive.
- **Route in:** khổ cố định **380px** (bill) / **`a4`** cho phiếu kho (chuẩn A4 210×297mm; **chưa đo trên máy in thật**).

### 4.4 Quyền (ẩn ≠ kiểm quyền)

- `OrderActions` nhận `allowedTransitions`/`canCancel` từ server (giữ nguyên); không thêm `<Can>` mới.
- Route in/BFF vẫn kiểm quyền server (`eCommerce.Pos`, `eCommerce.Inventory`); UI chỉ hiển thị lỗi mã.
- `ExportButton` không tự kiểm quyền; server là cửa chặn.

### 4.5 Reduced motion / in

- Chart/Sparkline không animation; nếu có transition thì `prefers-reduced-motion` ⇒ ~0.
- `PageSkeleton` không nhấp nháy > 3 Hz.
- In: xem BR-17; nội dung in SSR, CSS `@media print` ẩn shell/toolbar; 0 phụ thuộc JS.

### 4.6 Selector/URL **không được bỏ** (X4)

| Selector / URL | Dùng ở | Nguồn |
|---|---|---|
| `input[name="username"]`, `input[name="password"]` | login | `00-kiem-ke` Phụ lục B; `e2e/support/ui.ts:16-17` |
| `div.p-4` + text `"HOÁ ĐƠN BÁN LẺ"` | print bill | `05-in.spec.ts:32`; `print/bill:44,50` |
| `data-testid="bill-print"` | inventory print | `inventory/bill/print:73,87` |
| `tbody tr` lọc theo text (mã SP/SKU) | product/item, order, report | `02-tao-san-pham.spec.ts:50`, `03-nhap-kho.spec.ts:45` |
| `heading` theo tên màn | 8 route | E2E hiện có (không đổi `h1`) |
| URL/query ở BR-03 | 8 route | `00-kiem-ke` §2.2 |
| `role=button` tên `Đăng nhập`, `In` | login/print | Phụ lục B |

- Được **thêm** `data-testid` mới (BR-04) — không thay selector cũ. Buộc đổi một mục ⇒ **dừng, báo ORCH** (D5).

---

## §5. Nội dung

### 5.1 Khoá i18n (6 namespace; `vi` là bản gốc)

> Không thêm namespace thứ 7 (`scripts/check-i18n.mjs:20` chỉ cho `common, shell, menu, auth, dashboard, format`).
> Mọi khoá mới đặt **dưới `common.*`**; trang chủ giữ `dashboard.*`, đăng nhập giữ `auth.*`. Khoá ASCII, không dấu.
> Giá trị `vi` **giữ nguyên văn** chuỗi đang hiện. **Không** dùng `**…**` trong giá trị: markup đi qua `t.rich` với
> tag `<b>` (mẫu `messages/vi.json` hiện có); chuỗi chỉ có `<b>` khi component dùng `t.rich`, còn lại để plain text.

**`common.orders.*` (2 route + 2 component đơn hàng)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.orders.list.title` | Đơn hàng | Orders |
| `common.orders.list.description` | 18 trạng thái kiểu Nhanh · 4 trục trạng thái · tab <b>Cần xử lý</b> là hàng đợi việc thật của nhân viên. | 18 Nhanh-style statuses · 4 status axes · the <b>Needs action</b> tab is the staff work queue. |
| `common.orders.list.total` | {shown}/{total} | {shown}/{total} |
| `common.orders.list.create` | + Tạo đơn | + New order |
| `common.orders.list.empty` | Chưa có đơn nào khớp bộ lọc | No orders match the filters |
| `common.orders.list.emptyHint` | Đơn phát sinh từ website/sàn hoặc tạo tay sẽ xuất hiện ở đây. | Orders from websites/marketplaces or manual entries appear here. |
| `common.orders.list.loadError` | Không tải được danh sách đơn (mã {code}). | Could not load orders (code {code}). |
| `common.orders.list.groupDay` | {date} · <b>{count}</b> đơn | {date} · <b>{count}</b> orders |
| `common.orders.tabs.all` | Tất cả | All |
| `common.orders.tabs.canXuLy` | Cần xử lý | Needs action |
| `common.orders.tabs.pending` | Mới | New |
| `common.orders.tabs.pendingConfirm` | Chờ/Đang xác nhận | Pending confirmation |
| `common.orders.tabs.confirmed` | Đã xác nhận | Confirmed |
| `common.orders.tabs.outOfStock` | Hết hàng / Đổi kho | Out of stock / Switched |
| `common.orders.tabs.packing` | Đóng gói | Packing |
| `common.orders.tabs.awaitingPickup` | Chờ thu gom | Awaiting pickup |
| `common.orders.tabs.shipping` | Đang chuyển | Shipping |
| `common.orders.tabs.*` (5 tab còn lại của `OrderTabs`) | theo `OrderAppService.cs:56-109` | theo nghĩa tương ứng |
| `common.orders.table.caption` | Danh sách đơn hàng | Order list |
| `common.orders.table.empty/emptyFiltered/error` | theo màn | per screen |
| `common.orders.detail.title` | Chi tiết đơn | Order details |
| `common.orders.detail.back` | ← Đơn hàng | ← Orders |
| `common.orders.detail.tabInfo` | Thông tin | Info |
| `common.orders.detail.tabLines` | Sản phẩm ({count}) | Items ({count}) |
| `common.orders.detail.tabHistory` | Lịch trình | Timeline |
| `common.orders.detail.notFound` | Không mở được đơn | Could not open the order |
| `common.orders.detail.linesEmpty` | Đơn chưa có dòng hàng. | The order has no lines. |
| `common.orders.detail.historyEmpty` | Chưa có lần chuyển trạng thái nào — đơn mới tạo thì chưa có lịch trình. | No status changes yet — a new order has no timeline. |
| `common.orders.actions.title` | Xử lý đơn | Process order |
| `common.orders.actions.version` | bản ghi thực hiện: {version} | fulfillment record: {version} |
| `common.orders.actions.noStep` | Không còn bước chuyển trạng thái nào từ trạng thái hiện tại (đơn đã kết thúc vòng đời). | No further transitions from the current status (lifecycle finished). |
| `common.orders.actions.cancel` | Huỷ đơn… | Cancel order… |
| `common.orders.actions.cancelBy` | Ai huỷ | Cancelled by |
| `common.orders.actions.cancelReason` | Lý do (24 lý do Nhanh) | Reason (24 Nhanh reasons) |
| `common.orders.actions.cancelNote` | Ghi chú (tuỳ chọn) | Note (optional) |
| `common.orders.actions.cancelConfirm` | Xác nhận huỷ | Confirm cancellation |
| `common.orders.actions.cancelDismiss` | Thôi | Dismiss |
| `common.orders.actions.cancelled` | Đơn đã huỷ — trạng thái <b>hấp thụ</b>: không chuyển tiếp được. | Cancelled — terminal status: no further transitions. |
| `common.orders.actions.cannotCancel` | Hàng đã rời kho ⇒ <b>không huỷ được</b>: phải TRẢ HÀNG (chứng từ nhập), không xoá bút toán sổ cái. | Goods left the warehouse ⇒ <b>cannot cancel</b>: return instead. |
| `common.orders.actions.stockChot` | Đã chốt {count} lượt giữ chỗ (xuất kho). | Reserved {count} holds (stock out). |
| `common.orders.actions.stockHoan` | Đã nhập lại kho {count} dòng hàng hoàn. | Returned {count} lines to stock. |
| `common.orders.actions.done` | Đã chuyển sang "{status}".{stock} | Moved to "{status}".{stock} |
| `common.orders.actions.bffError` | Không gọi được BFF (/api/proxy). Kiểm tra Next đang chạy. | Could not reach the BFF (/api/proxy). Check that Next is running. |
| `common.orders.enums.*` | toàn bộ nhãn `TYPE_OPTIONS`/`SOURCE_OPTIONS`/`FULFILLMENT_LABEL`/`PAYMENT_LABEL`/`REASON_OPTIONS`/`CANCEL_OPTIONS` — `vi` **đúng chuỗi hiện có** ở `lib/order.ts:50-157` | theo thuật ngữ `03` §5.1 |

**`common.products.*`**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.products.list.title` | Sản phẩm | Products |
| `common.products.list.all` | Tất cả | All |
| `common.products.list.published` | Đang bán | On sale |
| `common.products.list.draft` | Mới | Draft |
| `common.products.list.unpublished` | Ngừng bán | Stopped |
| `common.products.list.search` | Tên, mã sản phẩm, SKU… | Name, product code, SKU… |
| `common.products.list.empty` | Chưa có sản phẩm. | No products yet. |
| `common.products.list.loadError` | Không tải được danh sách (mã {code}). | Could not load products (code {code}). |
| `common.products.table.*` | caption/empty/emptyFiltered/error theo màn | per screen |

**`common.reports.*`**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.reports.revenue.title` | Doanh thu | Revenue |
| `common.reports.revenue.description` | Từ số liệu <b>đã tổng hợp</b>. Hoá đơn đã huỷ và đơn đã huỷ <b>không</b> được tính. | From <b>aggregated</b> data. Cancelled invoices and orders are <b>not</b> counted. |
| `common.reports.revenue.from` / `to` | Từ ngày / Đến ngày | From date / To date |
| `common.reports.revenue.source` | Nguồn | Source |
| `common.reports.revenue.both` / `pos` / `orders` | Cả hai / Bán lẻ / Đơn hàng | Both / Retail / Orders |
| `common.reports.revenue.groupByMonth` | Gom theo tháng | Group by month |
| `common.reports.revenue.view` | Xem | View |
| `common.reports.revenue.default30` | Mặc định 30 ngày | Default 30 days |
| `common.reports.revenue.snapshot` | Mốc đã tổng hợp: <b>{date}</b> | Aggregated through: <b>{date}</b> |
| `common.reports.revenue.notAggregatedTitle` | Chưa tổng hợp cho kỳ này | Not aggregated for this period |
| `common.reports.revenue.notAggregatedBody` | Đây <b>không phải</b> "0 đồng": job tổng hợp chạy mỗi 15 phút… | This is <b>not</b> "0": the aggregation job runs every 15 minutes… |
| `common.reports.revenue.kpi.total` | Tổng doanh thu | Total revenue |
| `common.reports.revenue.kpi.retail` | Bán lẻ (POS) | Retail (POS) |
| `common.reports.revenue.kpi.orders` | Đơn hàng | Orders |
| `common.reports.revenue.kpi.documents` | Số chứng từ | Documents |
| `common.reports.revenue.chartTitle` | Biểu đồ doanh thu | Revenue chart |
| `common.reports.revenue.table.*` | 6 cột `Kỳ, Bán lẻ, Đơn hàng, Tổng doanh thu, VAT, Số chứng từ` | Period, Retail, Orders, Total revenue, VAT, Documents |
| `common.reports.revenue.ordersTitle` | Đơn hàng trong kỳ | Orders in period |
| `common.reports.revenue.moneyDefinition` | Định nghĩa tiền | Money definition |
| `common.reports.revenue.export` | Xuất CSV | Export CSV |
| `common.reports.revenue.linkInventory` | Báo cáo tồn kho → | Inventory report → |

**`common.chart.*` (mới — dùng cho `Chart`/`RatioChart`/`Sparkline`)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.chart.imgAlt` | Biểu đồ {name} | {name} chart |
| `common.chart.showTable` | Xem bảng số liệu | Show data table |
| `common.chart.tableCaption` | Số liệu của biểu đồ | Chart data |
| `common.chart.columnLabel` | Nhóm | Group |
| `common.chart.columnTotal` | Tổng | Total |
| `common.chart.empty` | Chưa có dữ liệu để vẽ biểu đồ. | No data to plot. |
| `common.chart.loading` | Đang tải biểu đồ… | Loading chart… |
| `common.chart.series.primary` | Bán lẻ | Retail |
| `common.chart.series.secondary` | Đơn hàng | Orders |
| `common.chart.ratioAlt` | Tỉ lệ {name}: {value} | Ratio {name}: {value} |
| `common.chart.sparklineAlt` | Xu hướng {count} điểm | Trend over {count} points |

**`common.print.*` (mới — `PrintPreview`/`PrintTemplate`)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.print.toolbar` | Thanh công cụ in | Print toolbar |
| `common.print.print` | In | Print |
| `common.print.close` | Đóng | Close |
| `common.print.billTitle` | HOÁ ĐƠN BÁN LẺ | RETAIL INVOICE |
| `common.print.stockTitle` | PHIẾU {type} | {type} SLIP |
| `common.print.number` | Số | No. |
| `common.print.date` | Ngày | Date |
| `common.print.warehouse` | Kho | Warehouse |
| `common.print.draft` | NHÁP (chưa ghi sổ) | DRAFT (not posted) |
| `common.print.posted` | Đã ghi sổ | Posted |
| `common.print.voided` | Đã huỷ | Voided |
| `common.print.total` | Tổng | Total |
| `common.print.grandTotal` | PHẢI TRẢ | AMOUNT DUE |
| `common.print.thanks` | Cảm ơn quý khách — hẹn gặp lại! | Thank you — see you again! |
| `common.print.signatures` | Người lập phiếu / Người giao hàng / Thủ kho | Prepared by / Delivered by / Storekeeper |

**`common.filterForm.*` (adapter dùng chung) + `common.orders.detail.fields.*`:**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.filterForm.submit` | Lọc | Filter |
| `common.filterForm.clear` | Xoá lọc | Clear filters |
| `common.filterForm.all` | Tất cả | All |
| `common.orders.detail.fields.status` | Trạng thái thực hiện | Fulfillment status |
| `common.orders.detail.fields.label` | Nhãn hiển thị | Display label |
| `common.orders.detail.fields.payment` | Thanh toán | Payment |
| `common.orders.detail.fields.return` | Trả hàng | Return |
| `common.orders.detail.fields.channel` | Kênh | Channel |
| `common.orders.detail.fields.warehouse` | Kho xuất | Source warehouse |
| `common.orders.detail.fields.carrier` | Hãng vận chuyển | Carrier |
| `common.orders.detail.fields.tracking` | Mã vận đơn | Tracking number |
| `common.orders.detail.fields.weight` | Khối lượng | Weight |
| `common.orders.detail.fields.reason` | Lý do | Reason |
| `common.orders.detail.fields.subtotal` | Tiền hàng | Subtotal |
| `common.orders.detail.fields.discount` | Chiết khấu | Discount |
| `common.orders.detail.fields.vat` | VAT | VAT |
| `common.orders.detail.fields.shipping` | Phí ship | Shipping |
| `common.orders.detail.fields.shippingCustomer` | Ship báo khách | Shipping quoted |
| `common.orders.detail.fields.shippingActual` | Ship thực tế | Shipping actual |
| `common.orders.detail.fields.note` | Ghi chú | Note |
| `common.orders.detail.fields.records` | bản ghi: thực hiện {f} · thanh toán {p} · đối soát {r} · kết thúc {c} · dòng {row} | records: fulfillment {f} · payment {p} · reconciliation {r} · closure {c} · row {row} |

### 5.2 Thông điệp rỗng/lỗi

- **Empty ≠ error:** danh sách rỗng ⇒ `EmptyState` (`*.empty`); rỗng do lọc ⇒ `*.emptyFiltered` + `Xoá lọc`;
  lỗi tải ⇒ `ErrorState` + `Thử lại`.
- **`report/revenue`:** `daTongHop=false` ⇒ `Alert tone="info"` "chưa tổng hợp", **không** "0 đồng", **không** error.
- **Dashboard (`D-381`):** "chưa tổng hợp" là empty; **lỗi** khi 1 trong 2 `apiGetSafe` trả `null` (sentinel) ⇒ `ErrorState` + "Thử lại", không phải empty.
- **In:** hoá đơn không tồn tại/quyền ⇒ "Không mở được hoá đơn" + "Về danh sách" (không phải empty);
  phiếu kho không có `ids` ⇒ "Không có phiếu nào để in"; một phiếu hỏng ⇒ bỏ qua + ghi chú.
- **Form login:** `error=missing|invalid` ⇒ `Alert role="alert"`; không lộ chi tiết tài khoản.
- Không hiện stack/URL nội bộ/`traceId`; message API có `code` thì hiện `code` + câu tra cứu.

### 5.3 Định dạng (không đổi ở `WP-49`)

| Loại | `vi` | `en` | Nguồn |
|---|---|---|---|
| Tiền | `1.470.000` (dấu chấm) | `1,470,000` | `D-347`, `03` §5.3 |
| Tiền tổng | `1.470.000 ₫` | `1,470,000 ₫` | `₫` chỉ ở tổng |
| Số lượng | 3 lẻ, `1.234,567` / `1,5` | `1,234.567` / `1.5` | `03` §5.3 |
| Ngày | `dd/MM/YYYY` | `dd/MM/YYYY` | `D-347` |
| Giờ | `HH:mm` (Asia/Ho_Chi_Minh) | `HH:mm` | `D-347` |
| Điện thoại | raw `0943396829` | raw | `04` §9 |

- Dùng `money`/`amount`/`int`/`qty`/`dateOnly`/`dateTime` hiện có trong `@/lib/format` (đã nhận `locale`).
- `Chart` **không** tự format tiền: app truyền `formatValue` (hàm, cùng boundary server) hoặc `displayRows`; mặc định
  `String(value)` cho story/test.

### 5.4 Không có chuỗi trong gói

- `packages/ui` **0** `next-intl`, **0** chuỗi Việt trong `patterns/Chart`, `PrintPreview`, `PrintTemplate`
  (story/test được phép — `D-353`). Mọi nhãn qua `labels` props; app đọc `next-intl` rồi truyền.

---

## §6. API component

> 5 pattern mới nằm ở `packages/ui/src/patterns/` (T2, theo `00b` §1.2); 2 primitive mã vạch/QR (nếu có `D-xx`) ở
> `packages/ui/src/primitives/`. Tất cả **server component** (0 `"use client"`). `ChartTable` là **server**: gọi
> `formatValue` **phía server** rồi chỉ truyền **chuỗi** đã format cho `Table` (client) — không truyền hàm qua biên.
> `labels` bắt buộc (D-353); app truyền `next-intl`.

### 6.1 `Chart` (bar/line)

| Prop | Kiểu | Bắt buộc | Ghi chú |
|---|---|---|---|
| `kind` | `"bar" \| "line"` | có | `bar` mặc định xếp chồng (`stacked`); `line` nối điểm |
| `data` | `ChartRow[]` (`{ label: string; values: Record<string, number> }`) | có | giữ thứ tự API |
| `series` | `ChartSeries[]` (`{ key; name; tone; stack?: boolean }`) | có | `tone` = `primary\|secondary\|tertiary\|success\|warning\|danger\|info` |
| `summary` | `string` | **có** | mô tả tổng (A-17); app dựng từ dữ liệu |
| `id?` | `string` | không | nguồn `{id}-summary`; phân giải `id` → `data-testid` (nếu khác rỗng) → hằng `"chart"` (`D-382`); khối >1 `Chart` **phải** truyền `id` duy nhất |
| `labels` | `ChartLabels` | **có** | `imgAlt, showTable, tableCaption, columnLabel, columnTotal, empty, loading` |
| `formatValue?` | `(n: number) => string` | không | mặc định `String(n)`; app truyền `money`/`int` |
| `height?` | `number` | không | mặc định **220** |
| `width?` | `number` | không | mặc định **720** (viewBox) |
| `yFromZero?` | `boolean` | không | **luôn `true`** cho báo cáo tiền (không cho tắt ở 8 màn) |
| `loading?` | `boolean` | không | Skeleton + `aria-busy` |
| `alternativeTableId?` | `string` | không | trỏ bảng DOM có sẵn thay vì render `ChartTable` |
| `data-testid?` | `string` | không | `...rest` |

```tsx
<Chart
  kind="bar"
  data={barDiem}
  series={[
    { key: "a", name: t("common.chart.series.primary"), tone: "primary" },
    { key: "b", name: t("common.chart.series.secondary"), tone: "secondary" },
  ]}
  summary={summary}
  formatValue={(n) => amount(n)}
  labels={chartLabels}
/>
```

- SVG `role="img"` + `aria-label={labels.imgAlt}` + `aria-describedby="{id}-summary"`; `<p id="{id}-summary">` hiển thị.
  `id` phân giải theo `D-382`: prop `id` → `data-testid` (nếu khác rỗng) → `"chart"`; **không** dùng `useId` (RSC).
- `<details>` + `ChartTable` (hoặc `alternativeTableId`); **không** `aria-hidden` bảng.
- Trục Y từ 0; nhãn X thưa tối đa ~8 nhãn như cũ; **không** bỏ cột.

### 6.2 `RatioChart` (donut / thanh tỉ lệ)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `variant` | `"donut" \| "bar"` | mặc định `bar` (thanh tỉ lệ dễ đọc/ in hơn) |
| `items` | `{ label: string; value: number; tone: ChartTone }[]` | tổng suy từ `items` nếu không truyền `total` |
| `total?` / `centerLabel?` | `number` / `string` | donut hiện số giữa |
| `summary` / `labels` / `formatValue?` | như 6.1 | cùng hợp đồng A-17 |

- Không dùng donut khi > 5 mục (dùng `bar`); legend có nhãn chữ, không chỉ màu.

### 6.3 `Sparkline`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `points` | `number[]` | ≥ 2 điểm |
| `labels.alt` | `string` | bắt buộc (tên truy cập) |
| `tone?` | `ChartTone` | mặc định `primary` |
| `width?` / `height?` | `number` | đề xuất 100×32 (chưa đo) |

- SVG thuần, 0 trục, 0 chấm tương tác; `role="img"` + `aria-label`.
- **Không** sửa `StatCard` ở `WP-49` (Q5): `StatCard` giữ sparkline ruột; `Sparkline` là primitive độc lập cho mẫu trang.

### 6.4 `ChartTable`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `data` / `series` | như 6.1 | |
| `labels` | `{ caption; columnLabel; columnTotal }` | |
| `formatValue?` | `(n: number) => string` | **gọi phía server** (trong `ChartTable`), không truyền xuống client |

- `ChartTable` là **server component**: gọi `formatValue` (server) → tạo `string[][]` → chỉ truyền **chuỗi** cho
  `Table` (client). Không truyền hàm qua biên RSC/client.
- Render `Table` primitive (`<table>`, `<caption>`, `<th scope>`); tổng theo cột/tổng dòng nếu `showTotal`.
- Dùng bên trong `<details>` của `Chart` **hoặc** độc lập (mẫu trang).

### 6.5 `PrintPreview`

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `children` | `ReactNode` | nội dung `PrintTemplate` |
| `actions?` | `ReactNode` | toolbar (nút In/Đóng); `print:hidden` |
| `width?` | `"receipt" \| "a4" \| number` | `receipt` = **380px** (giữ hiện tại, đã đo ở code); `a4` = **210×297mm** (chuẩn A4; chưa đo trên máy in thật) |
| `labels` | `{ toolbar: string }` | tên vùng toolbar (`aria-label`) |

- Khung `.ui-print-preview` nền trắng; `@media print` ẩn `actions`, bỏ bóng/viền, `main` không cuộn.
- **Không** `useEffect`/`window`; không tự gọi in (việc của `PrintToolbar`/`PrintButton`).

### 6.6 `PrintTemplate` + subcomponents

| Thành phần | Prop chính | Ghi chú |
|---|---|---|
| `PrintTemplate` | `children`, `width` | khung tài liệu; `break-after: page` khi `width="a4"` |
| `PrintTemplate.Header` | `title`, `subtitle?`, `compact?` | tiêu đề giữa; `compact` cho bill |
| `PrintTemplate.Meta` | `items: { label; value }[]`, `columns?: 2\|3` | cặp nhãn–giá trị |
| `PrintTemplate.Lines` | `columns: { key; label; align? }[]`, `rows`, `footerRows?`, `labels` | bảng dòng; số căn phải/tabular |
| `PrintTemplate.Totals` | `rows: { label; value; strong? }[]` | tổng; `strong` = `PHẢI TRẢ` |
| `PrintTemplate.Signatures` | `roles: string[]` | 3 ô ký (cao 64px) |
| `PrintTemplate.Note` / `Footer` | `children` | ghi chú/cảm ơn |
| `barcodeSlot?` / `qrSlot?` | `ReactNode` | khe (BR-18) |

```tsx
<PrintPreview
  actions={<PrintToolbar />}
  width="receipt"
  labels={{ toolbar: t("common.print.toolbar") }}
>
  <PrintTemplate>
    <PrintTemplate.Header title={t("common.print.billTitle")} subtitle={hoaDon.number} compact />
    <PrintTemplate.Meta items={[{ label: t("common.print.date"), value: dateTime(hoaDon.creationTime) }]} columns={2} />
    <PrintTemplate.Lines columns={COT_DONG} rows={dong} labels={lineLabels} />
    <PrintTemplate.Totals rows={tong} />
  </PrintTemplate>
</PrintPreview>
```

### 6.7 `Barcode` / `QrCode` (chỉ khi có `D-xx` — Q1)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `value` | `string` | mã vạch / payload QR (EMVCo hoặc chuỗi app cấp) |
| `format?` | `"CODE128" \| "EAN13" \| "QR"` | theo gói được ghim |
| `label` | `string` | tên truy cập + chữ người đọc |
| `size?` | `number` | px (đề xuất — chưa đo) |

- `<svg role="img" aria-label={label}>` + chữ mã; QR có text thay thế ngân hàng/số tiền.
- **Không** tự viết bộ sinh mã vạch/QR; **không** dùng canvas (in không-JS).

### 6.8 Pattern đã có — dùng lại, không đổi API

| Component | Dùng ở | Ghi chú |
|---|---|---|
| `PageHeader` | 8 màn | `title/description/actions/backHref/labels` |
| `PageTabs` | order list/detail, product | `items/value/renderLink/labels`; `aria-current` |
| `DataTable` | order list/lines, product, report | `grouped` cho order; `columns/rows/rowKey/labels` |
| `Pagination` | order list, product | `page/total/pageSize=20/pageSizeOptions=[20]`; bỏ `onPageSizeChange` |
| `StatCard` | report/revenue (trong `RevenueStats`), dashboard (trong `DashboardStats`) | `label/value/size/href/labels`; `labels.sparklineAlt` là hàm ⇒ **chỉ** trong wrapper client |
| `ExportButton` | report/revenue (qua `ExportCsvButton`) | `columns/rows/filename`; BOM `;` |
| `EmptyState`/`ErrorState` | 8 màn | `ErrorState` không prop link; `<Link>` sibling |
| `PageSkeleton` | 5 `loading.tsx` | `variant="list"|"detail"` |
| `Timeline` | order detail | `<ol>` + `<time>` |
| `DescriptionList` | order detail, report | 2 cột |
| `DetailLayout` | order detail | main + rail 320 |
| `FormField`/`Input`/`Select`/`Button` | login, OrderActions | `FormField` bắt buộc nhãn/ARIA |
| `DateRange` | **chỉ** story mẫu trang | route giữ `<Input type="date" name="tu|den">` để không đổi param |

### 6.9 Cái **KHÔNG** hỗ trợ (ghi để khỏi hứa)

- **Không** dùng Recharts/Chart.js/visx; không canvas; không animation.
- **Không** thêm gói mã vạch/QR khi chưa có `D-xx`; không sinh QR không có dữ liệu ngân hàng.
- **Không** PDF server-side/iframe in; không đổi route in/endpoint.
- **Không** sửa API `StatCard`/`DataTable`/`PageHeader`/`PageTabs`/`Pagination`/`ExportButton` (Q5).
- **Không** đổi `pageSize`, URL, endpoint, payload, idempotency.
- **Không** dựng Drawer `<1024`.
- **Không** thêm `role="tab"`/`role="grid"` giả; không `tabIndex` cho SVG chart.

---

## §7. Danh sách ảnh dự kiến đổi

> Căn cứ **duy nhất** để `qa`/`U49-4` chấp nhận khác biệt ảnh. Mọi khác biệt **ngoài** danh sách ⇒ **đỏ**. Chỉ cập nhật
> đúng các mục dưới; ảnh story **mới** được thêm baseline lần đầu.

### 7.1 Route — đúng 10 ảnh

| # | Slug (`apps/admin-web/e2e/visual/__screenshots__/`) | Route | Lý do |
|---|---|---|---|
| 1 | `02-login.png` | `/login` | `Card` bóng + `FormField` + `Button` primitive + `Alert` lỗi (`A-10`); **mới so với `07` §7.1** |
| 2 | `en-02-login.png` | `/login` (en) | cùng lý do #1; bản `en` |
| 3 | `03-dashboard.png` | `/{business}` | `StatCard`×4 + `Chart` (màu token) + `Card` bóng; thân màn đổi |
| 4 | `en-03-dashboard.png` | `/{business}` (en) | cùng lý do #3 |
| 5 | `04-product-item.png` | `product/item` | `PageTabs` (badge/`aria-current`) + `DataTable` (nhãn cột 13px) + `Card` bóng + `Pagination` |
| 6 | `06-order-manage.png` | `order/manage` | 14 tab `PageTabs` + `DataTable grouped` + `Card` bóng + `Pagination` |
| 7 | `07-order-detail.png` | `order/manage/[id]` | `DetailLayout` + `DescriptionList` + `DataTable` + `Timeline` + `OrderActions`/`Badge` |
| 8 | `11-inventory-bill-print.png` | `inventory/bill/print` | `PrintPreview`/`PrintTemplate` (đợt 1 giữ 0 px; đợt 2 **thay** — ghi §3.8) |
| 9 | `15-print-bill.png` | `print/bill/[id]` | `PrintPreview`/`PrintTemplate` (khổ 380 giữ) |
| 10 | `19-report-revenue.png` | `report/revenue` | `StatCard`×4 + `Chart` + `ExportButton` + `DataTable` + `Card` bóng |

**0 px (không được đổi):**

- `05-product-inventory.png`, `20-report-inventory.png` — đã chuyển `WP-47`; chuyển màn đợt 2 **không** đụng.
- 17 ảnh route còn lại (tổng 19 ảnh 0 px cùng 2 ảnh trên): `08`–`10` (kho), `12`–`14` (POS), `16`–`18` (đợt 1),
  `21`–`28` (đợt 1) — **0 px**.
- `en-*` chỉ có `en-02-login`, `en-03-dashboard` (đều trong danh sách #2/#4); không thêm `en` khác.
- `08-inventory-bill.png`, `09-inventory-bill-new.png`, `10-inventory-bill-detail.png` — ngoài phạm vi (`WP-47`/`U46-4`);
  **không** sinh lại.

### 7.2 Story — 13 ảnh **mới** (chưa có baseline), 0 ảnh cũ đổi

| # | Slug story | Story id | Ghi chú |
|---|---|---|---|
| 1 | `story-pat-patterns-chart-bar.png` | `patterns-chart--bar` | bar xếp chồng 2 series, sáng |
| 2 | `story-pat-patterns-chart-line.png` | `patterns-chart--line` | line 2 series |
| 3 | `story-pat-patterns-chart-ratio.png` | `patterns-chart--ratio` | thanh tỉ lệ + donut |
| 4 | `story-pat-patterns-chart-sparkline.png` | `patterns-chart--sparkline` | sparkline |
| 5 | `story-pat-patterns-chart-empty.png` | `patterns-chart--empty` | empty (không phải lỗi) |
| 6 | `story-pat-templates-dashboard-default.png` | `templates-dashboard--default` | mẫu trang Dashboard |
| 7 | `story-pat-templates-dashboard-loading.png` | `templates-dashboard--loading` | |
| 8 | `story-pat-templates-dashboard-empty.png` | `templates-dashboard--empty` | |
| 9 | `story-pat-templates-dashboard-error.png` | `templates-dashboard--error` | |
| 10 | `story-pat-templates-baocao-default.png` | `templates-baocao--default` | mẫu trang Báo cáo |
| 11 | `story-pat-templates-baocao-loading.png` | `templates-baocao--loading` | |
| 12 | `story-pat-templates-baocao-empty.png` | `templates-baocao--empty` | |
| 13 | `story-pat-templates-baocao-error.png` | `templates-baocao--error` | |

- **0 ảnh story cũ đổi** — đặc biệt `story-pat-patterns-statcard-sparkline.png` (Q5: `StatCard` không sửa),
  `story-pat-patterns-datatable-*`, `story-pat-patterns-pagination-*`, `story-pat-patterns-exportbutton-default`.
- Story tối/compact: chạy **axe** + story riêng; **không** thêm ảnh route tối/compact (`D-344`).

### 7.3 Không phải nguồn khác biệt

- Shell (`Topbar`/`Sidebar`) đã đổi `WP-47`; ảnh chuẩn hiện tại **đã** có shell mới ⇒ không tính.
- Chuỗi `vi` giữ nguyên văn ⇒ không phải nguồn khác biệt; `en` chỉ ở 2 route #2/#4.
- Hover/focus/mở `<details>`/hộp in không nằm trong ảnh tĩnh; `qa` kiểm bằng test.
- Bản in 2 route dùng ảnh route hiện có (#8/#9); không thêm ảnh PDF/iframe.

### 7.4 Ảnh được phép sinh lại

- `qa`/`U49-4` sinh lại **đúng 10** PNG route §7.1 sau khi `U49-2`/`U49-3` xanh; thêm **đúng 13** baseline story §7.2.
- Khác biệt ngoài danh sách (kể cả do `.nh-card` còn sót) ⇒ **đỏ**; sửa mã, không rebaseline.
- Bản in: nếu `PrintPreview` đổi khổ/typography ngoài #8/#9 ⇒ **đỏ**.
- Nợ DB tất định (`D-361`/`D-370`) **không** mở lại trong `WP-49`; nếu ảnh trôi do dữ liệu, theo đúng recipe mask hẹp
  `D-338`/`D-364`/`D-370` và ghi bằng chứng; **không** mask toàn cục, không đổi ngưỡng.

---

## §8. Bàn giao cho `fe` (U49-2) và `ds` (U49-3)

- **`U49-3` (`ds`)**: dựng `Chart`/`RatioChart`/`Sparkline`/`ChartTable`, `PrintPreview`/`PrintTemplate`, story
  `Patterns/Chart` + `Templates/Dashboard` + `Templates/BaoCao`; **không** dựng `Barcode`/`QrCode` (`D-376`), chỉ giữ khe.
  Thêm export ở `src/index.ts`; test Vitest + axe; build-storybook xanh.
- **`U49-2` (`fe`)**: chuyển 8 màn + 4 component theo §3; thêm wrapper §1.2 + 5 `loading.tsx`; giữ BR-03/BR-04;
  `StackedBarChart` thành adapter mỏng trên `Chart`; `ExportCsvButton` adapter trên `ExportButton`.
- **Ngoại lệ phạm vi tệp `D-384` (CHỈ `WP-49`, một lần):** 6 tệp `packages/ui` ngoài danh sách hẹp —
  `patterns/StatCard/StatCard.tsx` + `StatCard.test.tsx` (a11y A-01; prop `ariaLabel?` vốn có, 0 đổi API công khai),
  `patterns/FilterBar/FilterBar.css` + `patterns/EditableGrid/EditableGrid.css` (ổn định cascade, giữ ảnh 0 px),
  `templates/Dashboard.test.tsx` + `BaoCao.test.tsx` (test story `stories/Templates/`). Chi tiết + lệnh kiểm ở §1.4
  BR-02; WP `packages/ui` sau quay lại danh sách hẹp trừ khi có `D-xx` mới.
- **Thứ tự:** `U49-3` trước (pattern có mặt) → `U49-2` (dùng pattern). Nếu `fe` chạy song song, chỉ đụng app, không
  sửa `packages/ui`.
- Mọi hàng giữ BR-02/03/04/05/22/23/24/29; câu mở **đã chốt** ở §1.5 (`D-376`–`D-382`): `Barcode`/`QrCode` không dựng
  (`D-376`), dashboard dùng sentinel `null` (`D-381`), `Chart` nhận `id?` (`D-382`).
- **Không** sửa `docs/ui/01-kien-truc-ui.md`; nếu phát hiện lệch kiến trúc, ghi
  [`docs/inbox/UI-49-ngoai-pham-vi.md`](../inbox/UI-49-ngoai-pham-vi.md).

---

*Hết đặc tả `UI-49` (N166). 0 tệp code đổi; việc ngoài phạm vi (nếu có) ghi tại
[`docs/inbox/UI-49-ngoai-pham-vi.md`](../inbox/UI-49-ngoai-pham-vi.md).*



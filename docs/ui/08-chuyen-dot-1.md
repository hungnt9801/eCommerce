# UI-48 — Chuyển màn đợt 1: Thông báo · Khuyến mại · Khách hàng · Nhân viên

- **Mã:** `UI-48` · **Trạng thái:** `Draft` (chờ `docrev` `DOC-OK` — `ui-pipeline` §1.3)
- **Ngày:** 02/12/2026 · **Người soạn:** vai `ux` (phiên N161, nhánh `feat/ui-wp48-chuyen-dot-1`, hàng `U48-1`, chuỗi `ui-1`)
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`) · `D-347` (tiền `vi` giữ dấu chấm) · `D-356` (nút chính `#047857`) ·
  `D-357` (12 primitive bổ sung) · `D-359` (pattern bảng/lọc) · `D-362` (form kit; ngân sách theo `D-361`) ·
  `D-365`–`D-370` (shell, `FormField`, `ProductPicker`, ngoại lệ test, mask ảnh) · kiến trúc [`01-kien-truc-ui.md`](01-kien-truc-ui.md)
  §3 §5 §9 · token [`02-token.md`](02-token.md) §2 §3.10 §4 · i18n [`03-i18n.md`](03-i18n.md) §5.1 §5.3 · primitive
  [`04-primitive.md`](04-primitive.md) §3 · [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §1.2 · pattern
  [`05-bang-loc.md`](05-bang-loc.md) §3–§6 · form [`06-form-trang-thai.md`](06-form-trang-thai.md) §3–§6 ·
  danh mục [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) · thí điểm [`07-shell-thi-diem.md`](07-shell-thi-diem.md)
  §7 §8.5 §8.6 · kiểm kê [`00-kiem-ke.md`](00-kiem-ke.md) §2.2 §4 §6 Phụ lục B · số đo Nhanh
  [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 §2.2 §4.1–§4.2b · hàng `U48-1`…`U48-5` của
  [`bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md).
- **Phạm vi dùng:** `fe` dựng ở `U48-2` (Thông báo + Khuyến mại) và `U48-3` (Khách hàng + Nhân viên); `qa`/`a11y`/`rev` kiểm
  ở `U48-4`; `ops`/ORCH ở `U48-5`. Câu mở **đã chốt bởi `D-371`** (§1.5).
- ⚠️ **Đặc tả, không phải mã.** Phiên N161 **0 tệp code đổi**. Mọi `file:dòng` dưới đây đã đọc trên cây làm việc 02/12/2026
  (codegraph + `Read`). Số **chưa đo** ghi rõ "đề xuất — chưa đo".
- 🔒 **Chuyển màn = chỉ đổi lớp trình bày** (`ui-pipeline` D5/D6): giữ `data-testid` (hiện **0**; được **thêm**), URL, tên tham số,
  `pageSize`, lời gọi API/BFF, idempotency, optimistic rollback, che PII. E2E **không** phải sửa.
- 🔒 **Pha này KHÔNG dựng Drawer <1024** cho Sidebar — `D-371` Q1=(b): **hoãn `WP-51`** (§1.5 và [`handover-n160`](../nhanh/handover-n160.md) §5 #4/#6);
  shell đã đóng ở `WP-47`, `U48` **không** mở lại `packages/ui`/shell.
- 🔒 **Không sửa `packages/ui`** trong `WP-48`: 11 màn dùng pattern/primitive **đã có**. Nếu một pattern thiếu khả năng
  (vd `TreeView` không có slot render node sửa được) ⇒ ghi §1.5, **không** tự mở rộng API gói (D1/D7).

Cách đọc: mỗi mục là **hợp đồng** để `fe` dựng. Màu/cỡ/khoảng cách chỉ dẫn **tên token**; hex chỉ xuất hiện khi trích số đo Nhanh
hoặc bảng tương phản đã tính ở [`02`](02-token.md) / [`05`](05-bang-loc.md) §3.15. Danh sách BR ở §1.4 là nguồn **duy nhất** cho testplan (`U48-4`).

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Chuyển **11 màn** (Thông báo ×5, Khuyến mại ×3, Khách hàng ×2, Nhân viên ×1) và **5 component nghiệp vụ**
   (`TreeBuilder`, `CareForm`, `SegmentForm`, `PermissionMatrix`, `ScopeSelect`) sang pattern/primitive của `@ecommerce/ui`
   **không đổi URL/tham số/lời gọi API/hành vi**.
2. Thay **2 hộp thoại tự viết** (`BatchApprove`, `TemplateVersionEditor`) bằng `AlertDialog` — vá **A-06** (focus trap/Esc/trả focus).
3. Vá nợ a11y **`critical label`** ở `settings/staff` (07 §8.5; 2 viol/110 node) bằng tên truy cập cho **mọi** checkbox ma trận quyền;
   `pos/bill` **hoãn** `WP-50` (ghi rõ, không hạ chuẩn).
4. Đưa toàn bộ chuỗi hiển thị của 11 route + 5 component qua `next-intl` (`vi` gốc), đủ `en`.
5. Giữ **cùng `pageSize`** đang chạy — `D-371` Q3: `customer/list = 30` (Pagination prop; **API** gửi `maxResultCount=30`/`skipCount`,
   không phải tham số URL `pageSize`); `promotion` + `notifications/queue = 50`;
   `notifications/templates` + `notifications/batches = 200` (hằng server, **không** phải tham số URL). Màn có phân trang truyền
   `pageSize` + `pageSizeOptions=[30]`/`[50]`, **bỏ trống** `onPageSizeChange`; `templates`/`batches` **không** render `Pagination`.
   **Không** dùng `parseTableState` (hàm `apps/admin-web/lib/table-state.ts` **chưa tồn tại**, đo 02/12/2026). Đây là **ngoại lệ có chủ**
   với `01` §13.2 và `05` §6.2/BR-10; hàng vá tài liệu mở sau (xem [inbox](../inbox/UI-48-ngoai-pham-vi.md) #2).

### 1.2 Trong phạm vi (đúng 11 màn + 5 component)

| # | Route / Component | Tệp chính (số dòng) | Shard |
|---|---|---|---|
| 1 | `/{business}/notifications/templates` | `notifications/templates/page.tsx`; `components/notification/TemplateTable.tsx` | `U48-2` |
| 2 | `/{business}/notifications/templates/new` | `notifications/templates/new/page.tsx`; `components/notification/TemplateForm.tsx` | `U48-2` |
| 3 | `/{business}/notifications/templates/[id]` | `notifications/templates/[id]/page.tsx`; `components/notification/TemplateVersionEditor.tsx` | `U48-2` |
| 4 | `/{business}/notifications/queue` | `notifications/queue/page.tsx`; `components/notification/QueueTable.tsx` | `U48-2` |
| 5 | `/{business}/notifications/batches` | `notifications/batches/page.tsx`; `components/notification/BatchForm.tsx`, `BatchApprove.tsx` | `U48-2` |
| 6 | `/{business}/promotion` | `promotion/page.tsx` | `U48-2` |
| 7 | `/{business}/promotion/new` | `promotion/new/page.tsx`; `components/promotion/PromotionForm.tsx` | `U48-2` |
| 8 | `/{business}/promotion/[id]` | `promotion/[id]/page.tsx`; **`components/promotion/TreeBuilder.tsx`** | `U48-2` |
| 9 | `/{business}/customer/list` | `customer/list/page.tsx` | `U48-3` |
| 10 | `/{business}/customer/[id]` | `customer/[id]/page.tsx`; **`components/customer/CareForm.tsx`**, **`SegmentForm.tsx`** | `U48-3` |
| 11 | `/{business}/settings/staff` | `settings/staff/page.tsx`; `components/settings/StaffForm.tsx`, **`PermissionMatrix.tsx`**, **`ScopeSelect.tsx`** | `U48-3` |

**5 component phụ (in đậm ở bảng):** `TreeBuilder`, `CareForm`, `SegmentForm`, `PermissionMatrix`, `ScopeSelect`.

**Tầng client wrapper (bắt buộc — `01` §13.1):** 6 trang là **server component** nhưng `DataTable`, `Pagination`, `FilterForm`,
`ErrorState` đều `"use client"` và nhận **hàm** (`columns[].cell`, `rowKey`, `onPageChange`, `onRetry`). Page (server) **không** truyền
hàm thẳng sang client. `U48-2`/`U48-3` thêm **đúng 8 wrapper `"use client"` mỏng** dưới đây (chỉ nối props, không nghiệp vụ):
`components/promotion/PromotionFilterForm.tsx` · `components/promotion/PromotionListTable.tsx` ·
`components/customer/CustomerFilterForm.tsx` · `components/customer/CustomerListTable.tsx` · `components/customer/CustomerTabTables.tsx` ·
`components/settings/StaffListTable.tsx` · `components/notifications/QueueFilterForm.tsx` · `components/notifications/QueuePager.tsx`.
`TemplateTable.tsx` và `QueueTable.tsx` **đã** là client — nhận `DataTable` bên trong, không thêm wrapper.
Ngoài 8 wrapper, thêm **3 `loading.tsx`** (`customer/list`, `customer/[id]`, `settings/staff`) dùng `PageSkeleton`.
Không tạo wrapper/`loading.tsx` nào khác (BR-01).

### 1.3 Ngoài phạm vi

- **Shell** (`AppShell`/`Topbar`/`Sidebar`/`CommandPalette`/`UserMenu`/`Can`) — đã đóng `WP-47`; `WP-48` **không** sửa `packages/ui`.
- **Drawer <1024** — `D-371` Q1=(b): **hoãn `WP-51`**; §1.5, §4.3. Không dựng, không đổi cấu trúc shell.
- `pos/bill` (nợ `critical label` còn lại) — `WP-50`; ghi ở BR-20.
- Màn đợt 2 (`order/*`, `product/item`, `report/*`, `print/*`, `pos/*`, `login`, dashboard) — `WP-49`/`WP-50`.
- Thêm cột/hành động mới (ColumnChooser, BulkActionBar, ExportButton) vào các màn **không** có sẵn — **không** làm; chỉ đổi lớp trình bày.
- Thêm gói, đổi `schema.d.ts`, migration, server action mới, endpoint mới — **0** (D1/D7).
- Sửa `05`/`06` (đã `DOC-OK`) — nếu cần, ghi [`docs/inbox/UI-48-ngoai-pham-vi.md`](../inbox/UI-48-ngoai-pham-vi.md).

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**; lệnh dùng Git Bash từ gốc repo. Số BR: **29**.

- **BR-01 (Phạm vi).** Đúng 11 route §1.2, đúng 5 component phụ, **đúng 8 wrapper client** và **3 `loading.tsx`** liệt kê §1.2;
  không thêm màn/route/component/wrapper ngoài danh sách. Không xoá/đổi tên bất kỳ `page.tsx`/tệp component nào. Kiểm:
  ```bash
  for f in "apps/admin-web/app/[business]/notifications/templates/page.tsx" \
           "apps/admin-web/app/[business]/notifications/templates/new/page.tsx" \
           "apps/admin-web/app/[business]/notifications/templates/[id]/page.tsx" \
           "apps/admin-web/app/[business]/notifications/queue/page.tsx" \
           "apps/admin-web/app/[business]/notifications/batches/page.tsx" \
           "apps/admin-web/app/[business]/promotion/page.tsx" \
           "apps/admin-web/app/[business]/promotion/new/page.tsx" \
           "apps/admin-web/app/[business]/promotion/[id]/page.tsx" \
           "apps/admin-web/app/[business]/customer/list/page.tsx" \
           "apps/admin-web/app/[business]/customer/[id]/page.tsx" \
           "apps/admin-web/app/[business]/settings/staff/page.tsx" \
           apps/admin-web/components/promotion/TreeBuilder.tsx \
           apps/admin-web/components/customer/CareForm.tsx \
           apps/admin-web/components/customer/SegmentForm.tsx \
           apps/admin-web/components/settings/PermissionMatrix.tsx \
           apps/admin-web/components/settings/ScopeSelect.tsx; do
    test -f "$f" || { echo "thiếu $f"; exit 1; }; done
  git diff --diff-filter=DR --name-only origin/tich-hop/ui...HEAD -- apps/admin-web/app | wc -l   # 0
  ls apps/admin-web/components/promotion/PromotionFilterForm.tsx \
     apps/admin-web/components/promotion/PromotionListTable.tsx \
     apps/admin-web/components/customer/CustomerFilterForm.tsx \
     apps/admin-web/components/customer/CustomerListTable.tsx \
     apps/admin-web/components/customer/CustomerTabTables.tsx \
     apps/admin-web/components/settings/StaffListTable.tsx \
     apps/admin-web/components/notifications/QueueFilterForm.tsx \
     apps/admin-web/components/notifications/QueuePager.tsx \
     "apps/admin-web/app/[business]/customer/list/loading.tsx" \
     "apps/admin-web/app/[business]/customer/[id]/loading.tsx" \
     "apps/admin-web/app/[business]/settings/staff/loading.tsx"
  for f in $(git ls-files --others --exclude-standard apps/admin-web/components apps/admin-web/app); do
    case "$f" in
      *PromotionFilterForm.tsx|*PromotionListTable.tsx|*CustomerFilterForm.tsx|*CustomerListTable.tsx|*CustomerTabTables.tsx|*StaffListTable.tsx|*QueueFilterForm.tsx|*QueuePager.tsx|*/customer/list/loading.tsx|*/customer/\[id\]/loading.tsx|*/settings/staff/loading.tsx) ;;
      *) echo "tệp mới ngoài danh sách: $f"; exit 1 ;;
    esac
  done
  # tệp ĐÃ TRACK cũng phải nằm trong danh sách 8 wrapper + 3 loading (không chỉ untracked)
  git diff --diff-filter=A --name-only origin/tich-hop/ui...HEAD -- apps/admin-web | sort > /tmp/ui48-added.txt
  comm -23 /tmp/ui48-added.txt <(printf '%s\n' \
    apps/admin-web/components/promotion/PromotionFilterForm.tsx \
    apps/admin-web/components/promotion/PromotionListTable.tsx \
    apps/admin-web/components/customer/CustomerFilterForm.tsx \
    apps/admin-web/components/customer/CustomerListTable.tsx \
    apps/admin-web/components/customer/CustomerTabTables.tsx \
    apps/admin-web/components/settings/StaffListTable.tsx \
    apps/admin-web/components/notifications/QueueFilterForm.tsx \
    apps/admin-web/components/notifications/QueuePager.tsx \
    "apps/admin-web/app/[business]/customer/list/loading.tsx" \
    "apps/admin-web/app/[business]/customer/[id]/loading.tsx" \
    "apps/admin-web/app/[business]/settings/staff/loading.tsx" | sort)   # rỗng; còn dòng nào ⇒ tệp mới ngoài danh sách
  ```
- **BR-02 (Ranh giới tầng; 0 gói mới).** 11 route + 5 component chỉ import primitive/pattern từ `@ecommerce/ui`; **0** import mới
  trực tiếp từ `radix-ui`/`cmdk`/`sonner` trong `apps/admin-web`; **0** thêm gói (`package.json`/`pnpm-lock.yaml` không đổi).
  Không sửa `packages/ui/**`. Kiểm: `git diff --exit-code origin/tich-hop/ui...HEAD -- packages/ui pnpm-lock.yaml apps/admin-web/package.json`;
  `rg -n "radix-ui|@radix-ui|cmdk|sonner" apps/admin-web/components apps/admin-web/app` = 0 (ngoài tệp đã có từ trước — không tăng).
- **BR-03 (Giữ selector/URL/tham số/API — X4/D5/D6).** Không đổi `href`, tên tham số, `pageSize`, endpoint, headers, payload,
  hay thứ tự luồng. Bảng tham số giữ nguyên:
  | Route | Tham số giữ nguyên |
  |---|---|
  | `notifications/templates` | (không có) — lọc **client**, tải 1 trang `pageSize=200` |
  | `notifications/templates/new` · `[id]` | (không có) |
  | `notifications/queue` | `status,channel,from,to,page`; gửi API `Status,ChannelKind,TuNgayUtc,DenNgayUtc,Page,PageSize=50` |
  | `notifications/batches` | `batchId` |
  | `promotion` | `status,kind,page`; `pageSize=50` |
  | `promotion/new` · `[id]` | (không có) |
  | `customer/list` | `q,tab,type,levelId,conNo,page`; Pagination prop `pageSize=30`; **API** gửi `maxResultCount=30` + `skipCount` (không có tham số URL `pageSize`) |
  | `customer/[id]` | `tab` (`tong-quan\|don-hang\|hoa-don\|cong-no\|cham-soc`) |
  | `settings/staff` | (không có) |
  **Cỡ trang (D-371 Q3):** giữ `customer/list=30`, `promotion`+`queue=50`, `templates`+`batches=200`; truyền `pageSize` +
  `pageSizeOptions` theo màn; templates/batches **không** render `Pagination`; **không** dùng `parseTableState` (chưa tồn tại).
  Kiểm: `git diff -U0 origin/tich-hop/ui...HEAD -- apps/admin-web/app apps/admin-web/components` **không** có dòng `-` đổi
  **đường dẫn/chuỗi query/tên tham số/`fetch(`/`apiGet(`/`href=`/`pageSize`/endpoint/payload**. **Ngoại lệ hẹp (`D-372`):**
  **cho phép** cặp dòng `-`/`+` chỉ đổi **đối số fallback** (đối số thứ 2) của `apiGetSafe(...)` sang `null` làm sentinel lỗi;
  mẫu nhận diện để QA không đỏ oan — trên cặp dòng đó, chuỗi đường dẫn (đối số thứ 1) và mọi thứ còn lại **giữ nguyên**, chỉ
  giá trị fallback đổi thành `null` (vd `apiGetSafe<T>(path, [])` → `apiGetSafe<T | null>(path, null)`); dòng `-` đổi bất kỳ
  thành phần nào **khác** fallback ⇒ vẫn **đỏ**. 8 luồng E2E **xanh**; `pnpm gen:api` rồi
  `git diff --exit-code packages/api-client/schema.d.ts`.
- **BR-04 (`notifications/templates` — danh sách mẫu).** Thân màn dùng `PageHeader` + **`FilterForm` local trong `TemplateTable.tsx`** (`mode="controlled"`, lọc **client** qua state, không đổi URL)
  + `DataTable` (trong `TemplateTable` đã client) + `EmptyState`/`ErrorState`. Giữ nút `+ Tạo mẫu` (chỉ hiện khi `Notification.Templates.Manage`, qua `<Can>`), tải
  `pageSize=200`, cảnh báo thiếu trang (`canhBaoThieuTrang`); mở chi tiết **chỉ** qua link/nút `Soạn version` ở cột cuối
  `/{business}/notifications/templates/{id}` (không biến `<tr>` thành vùng bấm). Kiểm: story/route render
  3 trạng thái; lọc client vẫn lọc đúng; `rg -n '<table|nh-table'` trong 2 tệp = 0; `axe` 0.
- **BR-05 (`notifications/templates/new`).** `PageHeader` (tiêu đề + link `← Danh sách mẫu`) + `Card` + `FormField` (không `Form`+`FormItem`)
  + `Input`/`Select`/`Textarea`/`Button`; nhãn bắt buộc `Mã mẫu`, `Tên hiển thị`, `Kênh`, `Ngôn ngữ`, `Mục đích`; `BodyFormat` chỉ Text (0) — hiện ghi chú.
  Giữ `POST /api/v1/notifications/templates`, single-flight, `router.push` sang màn soạn. Kiểm: Vitest/route thấy `role="textbox"` có tên;
  submit thiếu mã/tên hiện lỗi; `axe` 0.
- **BR-06 (`notifications/templates/[id]` — soạn/publish).** `PageHeader` + `Card` + `FormField` + `Input`/`Textarea` + `Button`;
  **thay hộp thoại tự viết** (`TemplateVersionEditor.tsx:384-422`) bằng `AlertDialog` (`title`, `description`, `labels.confirm/cancel`).
  Giữ `POST .../preview` và `POST .../versions`, payload **khoá `placeholders`** = `placeholdersSuDung(subject, body)` (`TemplateVersionEditor.tsx:122-128`),
  trạng thái chưa-publish chặn xem trước, fallback chỉ-đọc
  khi thiếu `Notification.Templates.Publish` (giữ `<Can>`). AlertDialog: focus trap, `Esc` = Huỷ, `Enter` kích hoạt nút focus, đóng trả focus về
  nút `Publish version`, `onConfirm` lỗi ⇒ **không** đóng + hiện lỗi. Kiểm: Vitest mở hộp, `Tab` kẹp trong, `Esc` đóng + focus về trigger;
  `axe` 0.
- **BR-07 (`notifications/queue`).** `PageHeader` + **`FilterForm` wrapper** (form GET server-side, **giữ** `method=get` + `action` + 4 tham số) +
  `DataTable` + `Pagination` (`pageSize=50`, `pageSizeOptions=[50]`) + `Timeline` cho sự kiện. **Vá A-01:** mở/đóng dòng bằng **nút** ở cột đầu
  (`IconButton`/`Button` có `aria-expanded`, `aria-controls`, tên từ `common.notifications.queue.expandRow`), không dùng `<tr onClick>`.
  Giữ che PII (`recipientMasked`, `D-191`), gọi `GET .../queue/{id}/events` khi mở. Kiểm: Vitest `getByRole(button)` mở bằng `Enter`, `aria-expanded` đổi;
  `rg -n 'onClick=\\{.*moDong' QueueTable.tsx` = 0; `axe` 0.
- **BR-08 (`notifications/batches`).** `PageHeader` + `Card` + `FormField` + `Button`; **thay hộp thoại tự viết** (`BatchApprove.tsx:121-156`)
  bằng `AlertDialog` (hành động **gửi ra người thật**, không hoàn tác). Giữ `POST /batches` (idempotency key + correlationId như hiện tại),
  `POST /batches/{id}/approve`, quy tắc người tạo không tự duyệt, `<Can>` cho `Batches.Create`, fallback `Batches.Approve`.
  AlertDialog như BR-06. Kiểm: Vitest mở hộp, `Esc` = Huỷ, xác nhận gọi `onConfirm` **một lần** (chống bấm lặp), `axe` 0.
- **BR-09 (`promotion` — danh sách).** `PageHeader` + **`FilterForm` wrapper** (GET, `status,kind,page`) + `DataTable` + `Badge` trạng thái +
  `Pagination` (`pageSize=50`, `pageSizeOptions=[50]`). **Vá A-08:** Trước/Sau là `Button` **`disabled` thật** ở biên, không `aria-disabled` trên `<Link>`.
  Badge dùng cặp `--<tone>-soft`/`--<tone>-on-soft` (bỏ `#ecfdf5`, `#fff7ed`, `#fefce8` — `promotion/page.tsx:220-232`). Giữ nút `+ Tạo khuyến mãi`,
  link `Chi tiết`, tổng số. Kiểm: Vitest nút biên `toBeDisabled()`; `rg -n '#[0-9a-fA-F]{3,8}' apps/admin-web/app/'[business]'/promotion` = 0; `axe` 0.
- **BR-10 (`promotion/new`).** `PageHeader` + `Card` + `FormField` + `Input`/`Select`/`MoneyInput`/`QuantityInput` + `Button`.
  Giữ ẩn `FlashSale`/`FreeShipping` (`D-156`/`D-158`), validate client (mã/tên/bắt đầu/kết thúc), chống bấm lặp, `POST /api/v1/promotion`,
  `router.push` sang `/{business}/promotion/{id}`. Kiểm: route thiếu mã/tên hiện lỗi; submit 1 request; `axe` 0.
- **BR-11 (`promotion/[id]` — chi tiết + cây).** `PageHeader` (tiêu đề + link `← Danh sách khuyến mãi`) + `DescriptionList` cho khối thông tin
  (`promotion/[id]/page.tsx:85-127`) + `TreeBuilder`; giữ 3 trạng thái lỗi/không tìm thấy/thiếu `Limits` (`D-288`) và `<Can>` bọc cây.
  Kiểm: 3 nhánh render khác nhau; `axe` 0.
- **BR-12 (`TreeBuilder` — trình bày).** Giữ **nguyên** logic cây đệ quy (`themNhom`/`themLa`/`xoaNode`/`doiNhom`/`doiRule`/`luuCay`/`duyet`/`doiTrangThai`),
  chỉ đổi lớp trình bày: `Card` cho 4 khối (trạng thái, đồng hồ giới hạn, cây, lưu), `Button`/`Select`/`Badge`/`Alert`, `EmptyState` cho cây rỗng.
  Bỏ **mọi** hex trong `TreeBuilder.tsx:315-424` (`#eef2ff`, `#ecfdf5`, `#fff7ed`) → token soft/on-soft. Mỗi `select`/nút Xoá có tên truy cập
  (`common.promotions.tree.groupKind`, `common.promotions.tree.deleteNode`, ...). **Không** dùng `TreeView`/`TreeSelect` (không có slot node sửa được — §1.5 Q2).
  Kiểm: `rg -n '#[0-9a-fA-F]{3,8}' TreeBuilder.tsx` = 0; Vitest thêm/xoá/lưu cây giữ hành vi; `axe` 0.
- **BR-13 (`customer/list` — danh sách khách).** `PageHeader` + `PageTabs` (5 tab phân khúc, badge `CountBadge`, `aria-current="page"` — vá A-09)
  + **`FilterForm` wrapper** (GET; `q,tab,type,levelId,conNo,page`; `conNo` checkbox) + `DataTable` + `Pagination` (`pageSize=30`, `pageSizeOptions=[30]`).
  Giữ `pageSize=30`, link sang `customer/[id]`, link `Nhân viên & quyền`, badge đếm server. Kiểm: Vitest `aria-current` đúng 1 tab;
  URL giữ `pageSize`/tham số; `axe` 0.
- **BR-14 (`customer/[id]` — chi tiết 5 tab).** `PageHeader` (tên + mô tả + điểm/tích luỹ/dư nợ) + `PageTabs` (`?tab=`, `aria-current`) +
  `DescriptionList` (`O` helper `customer/[id]/page.tsx:150`) + `DataTable` cho `TabDonHang` (`:171`), `TabHoaDon` (`:224`), `TabCongNo` (`:279`)
  + **danh sách server-rendered** cho `TabChamSoc` (`:342`; **không** dùng `Timeline` — `TimelineLabels.tone` là hàm, không truyền từ server)
  + `CareForm`/`SegmentForm`. Giữ cảnh báo vượt hạn mức, 5 tab, `?tab=`.
  Kiểm: 5 tab render đúng; `aria-current`; `axe` 0.
- **BR-15 (`CareForm`).** `FormField` + `Select`/`Input`/`Textarea` + `Button`; nhãn `Hình thức`, `Ngày`, `Nội dung`, `Hẹn chăm sóc lại`;
  **vá A-10:** khối lỗi `role="alert"`, khối thành công `role="status"`. Giữ `POST /customers/{id}/care`, chuyển `occurredAt`/`nextFollowUp`
  sang UTC như hiện tại (`T12:00:00+07:00` / `T09:00:00+07:00`), validate nội dung. Kiểm: Vitest lỗi có `role=alert`; payload giữ nguyên; `axe` 0.
- **BR-16 (`SegmentForm`).** `FormField` + `Select`/`Input` + `Button`; nhãn `Loại khách`, `Cấp`, `Hạn mức nợ`, `Mã số thuế`, `Ngày sinh`;
  **vá A-10** (`role="alert"`/`role="status"`). Giữ `PUT /customers/{id}/segment`, parse số kiểu `1.234,5` như hiện tại, hành vi "cấp trống = tự xếp".
  Kiểm: Vitest parse + lỗi `role=alert`; `axe` 0.
- **BR-17 (`settings/staff` — trang).** `PageHeader` + `Card` + `DataTable` cho danh sách nhân viên (`settings/staff/page.tsx:60-103`) +
  `ScopeSelect` + bảng phạm vi vai trò + `PermissionMatrix`. Giữ 6 lời gọi `apiGetSafe` (`:30-37`), khối "phạm vi hiệu lực của bạn", empty state,
  link `Khách hàng`. **Fallback `null` của 5 nguồn bắt buộc** (`nhanVien`, `cuaHang`, `phongBan`, `phamVi`, `maTran`) là **sentinel lỗi** ⇒
  `ErrorState` + nút "Thử lại" (`<Button asChild><Link>`, sibling; khoá `common.retry`), **không** thay bằng empty; `cuaToi` giữ `null` nhưng
  null **hợp lệ** (không có phạm vi riêng) — `D-372`. Kiểm: route render 6 khối; mock 500 cho một nguồn bắt buộc ⇒ `ErrorState` + "Thử lại",
  **không** render bảng rỗng; `nhanVien = []` ⇒ hướng dẫn, **0** `role="alert"`; `axe` 0.
- **BR-18 (`PermissionMatrix`).** Bảng dùng `Table` primitive (`<table>`/`<th scope>`), cột đầu sticky, dòng nhóm `<th scope="rowgroup">`/`colSpan`.
  **Mỗi checkbox có tên truy cập** qua `aria-label` (vd `common.staff.matrix.cell(permission, role)` với `permission` = `p.displayName`);
  dòng ghi chú thừa hưởng giữ. Giữ optimistic update +
  rollback + lấy `isGranted` từ server (`PermissionMatrix.tsx:30-78`), lỗi `role="alert"`. Kiểm: Vitest mọi checkbox
  `getByRole(checkbox, { name })` **không rỗng**; `rg -U -n '<input[^>]*type=\"checkbox\"' apps/admin-web/components/settings/PermissionMatrix.tsx`
  (multiline, vì `<input>` và `type=` khác dòng — hiện `:136-141`) kỳ vọng **0** (chỉ còn primitive `Checkbox`); `axe` 0.
- **BR-19 (`ScopeSelect`).** `FormField` + `Select` (vai trò, phạm vi) + `Button`; nhãn `Vai trò`, `Phạm vi dữ liệu`; **vá A-10** (`role="alert"`).
  Giữ `PUT /settings/data-scopes`, `SCOPE_OPTIONS`, disabled khi gửi, `router.refresh()`. Kiểm: Vitest lỗi `role=alert`; `axe` 0.
- **BR-20 (Vá nợ `critical label` ở `settings/staff`).** Sau `WP-48`, axe route `settings/staff` (sáng + tối) có **0** vi phạm rule `label`
  (mốc cũ: 07 §8.5 — 2 viol/110 node, chủ `fe`/`WP-48`). `pos/bill` **hoãn** `WP-50` (ghi nợ, không hạ chuẩn). Kiểm:
  `pnpm --filter @ecommerce/admin-web exec playwright test e2e/visual/specs/03-axe.spec.ts` rồi đọc
  `apps/admin-web/e2e/visual/.run/axe-summary.json`: slug `18-settings-staff` có `viol` với `id = "label"` **= 0**;
  testplan ghi số đếm trước/sau (mốc cũ 07 §8.5).
- **BR-21 (`FormField` là chuẩn form).** Mọi form trong 11 màn dùng `FormField` (nhãn + hint + `aria-describedby` + `aria-invalid` +
  lỗi `role=alert`), **không** `Form`+`FormItem`; `apps/admin-web` **không** thêm `react-hook-form` (`D-366`); gói **không** re-export `useForm`.
  Kiểm: `rg -n 'FormItem|useForm|react-hook-form' apps/admin-web/components apps/admin-web/app` trong 16 tệp phạm vi = 0;
  `pnpm --filter @ecommerce/admin-web typecheck` = 0.
- **BR-22 (i18n).** Mọi chuỗi người dùng thấy trong 11 route + 5 component qua `next-intl`; `vi` là bản gốc, `en` phủ **100%** khoá;
  khoá ASCII, không dấu; **không thêm namespace** — chỉ dùng đúng 6 namespace hiện có (`common`, `shell`, `menu`, `auth`, `dashboard`,
  `format`); mọi khoá mới nằm dưới `common.*` (nhóm `common.notifications.*`, `common.promotions.*`, `common.customers.*`, `common.staff.*`,
  `common.pageHeader.*`, `common.pageTabs.*`, `common.dataTable.*`, `common.pagination.*`, `common.filterBar.*`); chuỗi `vi` đang hiện giữ **nguyên văn**
  (BR-13 `07`, BR-09 `03`). Kiểm: `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0;
  `rg -nP '[\x{00C0}-\x{1EF9}]'` trên 16 tệp (`-g '!*.test.*'`) sau khi lọc comment = 0.
- **BR-23 (Token + AA).** Chỉ token `02` cho màu/cỡ/khoảng cách/bo góc/bóng; **0** hex/rgb trong tệp `.tsx` phạm vi (trừ `globals.css`
  và tệp token). Mọi cặp chữ/nền ở §3.15 đạt **AA** (chữ ≥ 4.5:1, UI/viền ≥ 3:1) **cả sáng và tối**. Badge trạng thái dùng
  `--<tone>-soft`/`--<tone>-on-soft`; **không** dùng `--success`/`--warning` làm chữ trên nền nhạt (3.77/— dưới 4.5). Kiểm:
  `rg -n '#[0-9a-fA-F]{3,8}|rgba?\\('` trên 16 tệp = 0; `pnpm --filter @ecommerce/ui contrast` xanh; `a11y` axe 2 theme = 0 serious/critical.
- **BR-24 (Ba trạng thái — X3).** Mỗi màn có loading (`PageSkeleton` — thêm `loading.tsx` cho `customer/list`, `customer/[id]`, `settings/staff`
  nếu chưa có), empty (`EmptyState`) và error (`ErrorState` + `Thử lại`); **empty ≠ error**; rỗng-do-lọc có nút `Xoá lọc`.
  Kiểm: story/route 3 trạng thái khác nhau; **ca dữ liệu thiếu vs 0**: giá trị `null`/`undefined` (vd `debtLimit`, `maxUsageTotal`,
  `levelName`) render `—` (`common.notAvailable`), còn `0` **hợp lệ** (điểm 0, dư nợ 0, đã dùng 0) vẫn render `0` — Vitest/route
  khẳng định cả hai; `axe` 0.
- **BR-25 (Bàn phím & lớp phủ).** `AlertDialog` trap `Tab/Shift+Tab`, `Esc` = Huỷ, `Enter` kích hoạt nút đang focus, đóng **trả focus**
  về trigger, click overlay **không** đóng; `PageTabs` là link (không `role=tab`); `DataTable` sort bằng nút, chọn dòng bằng `Space`;
  dòng hàng đợi mở bằng nút `Enter`/`Space`; focus ring `--focus-ring-color` thấy ở mọi phần tử tương tác. Kiểm: Vitest ma trận phím §4.1;
  `axe` 0.
- **BR-26 (Màn hẹp).** ≥1280 là chính; **1024 không vỡ**: `FilterForm` wrap, bảng cuộn ngang (cột ghim vẫn dính), tab cuộn được,
  ma trận quyền cuộn ngang; `document.scrollingElement.scrollWidth <= clientWidth`. **<1024:** **không** dựng Drawer trong WP-48
  (`D-371` Q1=(b): hoãn `WP-51`); sidebar giữ hành vi `WP-47`. Kiểm: Playwright 1280/1024 chụp + đo `scrollWidth`; `axe` 0.
- **BR-27 (Ngân sách bundle).** **0** gói mới; 5 route `DangKy` của `D-361` (`promotion`, `notifications/queue`, `customer/list`, ...)
  **không vượt** `NganSachByte` hiện có; trang danh sách < 200 KB gzip. Không nới ngưỡng/`NganSachByte` khi không có `D-xx`.
  Kiểm: `pnpm --filter @ecommerce/admin-web build` rồi `pwsh -File tools/kiem-ngan-sach-bundle.ps1` exit 0.
- **BR-28 (Ảnh dự kiến đổi).** Đúng **11** ảnh route ở §7; **15** route còn lại trong bộ 26 route `07` §7.1 **0 px**; **0** ảnh story đổi.
  Mọi khác biệt ngoài danh sách ⇒ `qa` coi **đỏ**. Kiểm: `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts`
  (script `test:visual` **không** tồn tại; `package.json` chỉ có `e2e`) — chỉ 11 PNG được cập nhật.
  **Ngoại lệ hẹp (`D-374`/`D-375`):** `09-inventory-bill-new.png` (`inventory/bill/new`; **ngoài** 11 ảnh §7.1) được sinh lại **chỉ** để áp
  mask `getByLabel("Số phiếu")` (số phiếu tự sinh đổi mỗi ngày) — bằng chứng A/B cùng build ngoài bbox ô = 0 px + `git diff HEAD` mã sản phẩm
  route `inventory` + `packages/ui` = 0; **không** thêm 09 vào danh sách 11 ảnh §7.1, **không** đổi số BR (giữ 29), **không** đổi 11 ảnh.
  Gỡ mask + ảnh này khi `U42-4`/`U51-4` làm DB/fixture tất định; chi tiết §7.4.
- **BR-29 (Không đổi nghiệp vụ/API).** Giữ idempotency (lô gửi), optimistic rollback (ma trận quyền), che PII (`D-191`), single-flight,
  validate client và mã lỗi; `schema.d.ts` 0 diff; 8 luồng E2E xanh; số ca test **không giảm**. Kiểm:
  `git diff --exit-code packages/api-client/schema.d.ts`; `tools/e2e.ps1` 8/8; `pnpm test` không giảm.

### 1.5 Câu hỏi đã chốt bởi `D-371` (giữ để tra cứu)

> **Trạng thái:** `D-371` (02/12/2026) đã TẠM CHỐT cả 5 câu: **Q1=(b)** hoãn Drawer <1024 sang `WP-51`; **Q2=(a)** giữ
> `TreeBuilder` editor đệ quy, không dùng `TreeView`; **Q3=(a)** giữ 30/50/200 qua `pageSize`+`pageSizeOptions`, không `parseTableState`;
> **Q4=(a)** `AlertDialog` cho cả 2 hộp thoại, **không** prop `loading`; **Q5=(a)** 0 gói mới. Bảng dưới **không còn chờ decider**.

| # | Câu hỏi | Lựa chọn | Đã chốt (`D-371`) | Vì sao / rủi ro |
|---|---|---|---|---|
| **UI-48-Q1** | **Q4 Drawer <1024 (Sidebar)** dựng ở `WP-48` hay hoãn? (`07` §1.5 Q4; [`handover-n160`](../nhanh/handover-n160.md) §5 #4/#6) | (a) dựng Drawer trong `WP-48` (thêm `Drawer` + nút hamburger + state shell); (b) **hoãn** sang `WP-51` (giữ shell `WP-47`); (c) <1024 luôn icon-only 64px. | **(b)** — `WP-48` là **thân màn**, 768px hiện không tràn (N160); dựng Drawer sửa `packages/ui`/shell + API, phá phạm vi 11 màn và cần thêm ảnh/kiểm. | (a) mở lại shell đã đóng, cần `ds` + `arch`, tăng diff và ảnh; (c) đổi điều hướng `<1024` nhưng đảo ngược được. |
| **UI-48-Q2** | **`TreeBuilder` có chuyển sang `TreeView` không?** `00b` §1.2 ghi `TreeView` "thay khung `TreeBuilder`", nhưng `TreeView` (`packages/ui/src/patterns/TreeView/TreeView.tsx:35-76`) chỉ nhận `{id,label,children}` + chọn/checkbox — **không** có slot render node sửa được. | (a) **giữ** recursive editor, chỉ đổi primitive (Card/Button/Select/Badge/Alert); (b) thêm prop `renderNode`/`editable` vào `TreeView` (đổi API gói, `ds`); (c) giữ nguyên `TreeBuilder`. | **(a)** — 0 đổi hành vi/API gói, đúng D6; ghi rõ `TreeView` **không** dùng vì thiếu slot. | (b) cần `ds` sửa pattern + story/test + có thể đổi a11y; (c) trái mục tiêu chuyển màn. |
| **UI-48-Q3** | **Cỡ trang** hiện chạy 30/50/200 khác `Pagination` mặc định 20/50/100 (`D-359`). | (a) **giữ** cỡ hiện tại bằng `pageSizeOptions` (`customer=30`, `promotion/queue=50`, templates/batches không phân trang); (b) chuẩn hoá 20/50/100. | **(a)** — D6 cấm đổi lời gọi API; (b) đổi `pageSize` request + ảnh + có thể E2E. | (b) phải cập nhật tài liệu/ảnh và có `D-xx`; (a) chỉ là cấu hình pattern. |
| **UI-48-Q4** | **Hai hộp thoại** chọn `Dialog` hay `AlertDialog`? | (a) **AlertDialog** cho cả hai (duyệt lô = gửi ra người thật; publish = nội dung bất biến); (b) `Dialog` cho publish. | **(a)** — `04` §3.3.5 nêu duyệt lô là ví dụ `AlertDialog`; publish không hoàn tác. | (b) `Dialog` cho phép click overlay đóng — không hợp hành động không hoàn tác. |
| **UI-48-Q5** | **Gói/phiên bản mới** cho đợt 1? | (a) **0 gói** (dùng pattern/primitive đã ghim `D-329`/`D-359`/`D-362`); (b) thêm. | **(a)**. | `ui-pipeline` §1.4: thêm gói **luôn** cần `D-xx` (tên + bản + gzip + lùi). |

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện tại ↔ đích

Nguồn Nhanh: [`01`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 (token), §2.2 (khung nhìn đo DOM), §4.1–§4.2b (cột, tab, bulk,
phiếu kho); [`04`](../nhanh/04-web-admin-nextjs.md) §3.1–§3.3 (ba luật thị giác, typography, bản đồ component). Hiện tại: 11 route
trong `apps/admin-web` (đo N161). Đích: pattern `WP-45`/`WP-46` (đã dựng).

| Hạng mục | Nhanh (nguồn) | Hiện tại (đo N161) | Đích `WP-48` | Xử lý |
|---|---|---|---|---|
| Topbar | 52px, `#252B36`, Inter 14px (`01` §2.1–§2.2) | shell mới `WP-47` (không đụng) | giữ `WP-47` | 0 |
| Sidebar | ~256px / thu gọn 64 (`01` §2.2, `04` §4.1) | 256/64 (`WP-47`) | giữ; **<1024 hoãn `WP-51`** (`D-371` Q1) | 0 |
| Nền app | `--body-bg` `#E2E6ED` (`01` §2.1) | `--surface-app` `#F5F7FA` (S3, đã duyệt) | token | Cố ý (S3 — `D-356`) |
| Thẻ/card | nền trắng, viền `#DEE2E6` 1px (`04` §3.1) | `.nh-card` (viền `--border`, **không** bóng) | `Card` (`--surface-card` + `--border-card` + `--shadow-sm`) | **bóng thẻ** đổi — §7 |
| Đầu bảng | **36px** (`01` §2.2) | `.nh-table` 36px | `Table` `--table-header-h` 36px, chữ 13/600 | nhãn cột 14→13px — §7 |
| Dòng bảng | 48–56px (`04` §3.1) | `--row-h` 52 | 52 / compact 40 | 0 (compact mới trong Storybook) |
| Padding ô | **12px dọc** / 20px ngang (`01` §2.1) | **8px**/20px (AQ9) | giữ 8/20 | Cố ý (AQ9) — không đổi |
| Filter bar | một hàng: ô pill + select + date-range + `Lọc`/`Lưu` (`01` §2.2) | `.nh-card` flex, `<select>`/`<input>` | **`FilterForm` adapter** (một hàng `Card` flex-wrap, gap 8, cao `--control-h`; **không** menu `Lưu bộ lọc`) | tab 38px; wrap 1024 |
| Tab phân khúc | tab + **badge số** (`01` §4.2, 14 tab đơn) | nút `nh-btn` tự viết, không `aria-current` (`customer/list:113-134`, `customer/[id]:100-115`) | `PageTabs` + `CountBadge`, `aria-current="page"` | **vá A-09**; chữ active `--link-text` 4.90 |
| Phân trang | `1–30/158` (30 dòng) (`01` §2.2) | khách 30, khuyến mại/hàng đợi 50, mẫu/lô 200 | `Pagination` với `pageSizeOptions` giữ cỡ hiện tại | **cố ý khác** (Q3, D6) |
| Nút chính | xanh lá `#059669` (`01` §2.1) | `--action-primary` `#047857` (S2 `D-356`) | `Button variant="primary"` | 0 (đã duyệt) |
| Badge trạng thái | nền nhạt + chữ đậm (`04` §3.2) | hex tự viết `#ecfdf5`/`#fff7ed`/`#fefce8`, chữ `--success`/`--warning` (`promotion/page.tsx:220-232`; `TreeBuilder.tsx:315-424`) | `--<tone>-soft`/`--<tone>-on-soft` | **AA** + hết hex — §7 |
| Hộp thoại | modal 520px (chưa đo Nhanh) | tự viết `fixed inset-0 z-50` (`BatchApprove.tsx:121-156`; `TemplateVersionEditor.tsx:384-422`) | `AlertDialog` rộng `sm` 400 / `md` 520 | **vá A-06**; bóng/overlay token |
| Bảng ma trận | Nhanh không đo | `<table className="w-full text-[12px]">` (`PermissionMatrix.tsx:90-152`) | `Table` + checkbox có tên | **vá A-13 + critical label** |
| Mật độ | 52px dòng; control 36 | `--row-h`/`--control-h` | compact 40/32 (chỉ Storybook) | 0 route sáng |

**Chỗ cố ý khác Nhanh + lý do:**

1. **Cỡ trang giữ 30/50/200** (Q3): đổi sang 20/50/100 sẽ đổi request/ảnh/E2E — trái D6. `Pagination` nhận `pageSizeOptions` để **không**
   đổi lời gọi API.
2. **`PageTabs` dùng link + `aria-current`**, không `role=tab` (`05` §2.2 mục 3): tab đổi URL `?tab=`, không phải panel cùng trang.
3. **`TreeBuilder` giữ editor đệ quy**, không `TreeView` (Q2): `TreeView` không có node chỉnh sửa được; đổi sẽ phá hành vi.
4. **Không thêm ColumnChooser/BulkActionBar/ExportButton** cho các màn chưa có: pha này chỉ đổi lớp trình bày, không thêm affordance.
5. **Padding ô 8px dọc** (AQ9) và **nền app `#F5F7FA`** (S3) — đã duyệt, không mở lại.
6. **Định dạng tiền `vi` giữ dấu chấm** (`D-347`): `1.470.000`, không đổi sang phẩy Nhanh.

---

## §3. Giải phẫu

### 3.1 Quy ước chung (kế thừa `05` §3.1 / `06` §3.1 — bắt buộc)

- **Token, không hex:** mọi màu/khoảng cách/bo góc/bóng đọc `var(--…)`; hằng hình học literal chỉ dùng `1px` viền, `2px` gạch chân/offset focus,
  icon `16/20px`. **0** sửa `packages/ui`; chỉ đổi `.tsx` trong `apps/admin-web` và `messages/*.json`.
- **Component ở đâu** (`01` §3.3, D1): pattern/primitive lấy từ `@ecommerce/ui`; **5 component nghiệp vụ ở lại**
  `apps/admin-web/components/{promotion,customer,settings}` — chúng nối dữ liệu/API nên **không** lên gói.
- **Không dựng lại pattern:** màn chỉ **ghép** pattern đã có; nếu pattern thiếu khả năng ⇒ §1.5 / inbox, không tự viết bản sao.
  **Ngoại lệ hẹp `FilterForm`:** đây là **adapter mỏng** (Card + `<form>` + primitive `Input`/`Select`/`Button`) **không** sao chép
  `FilterBar` — không saved-filters, không `Dialog`, không localStorage, không debounce; chỉ fields + submit + link `Xoá lọc`. Nó tồn tại
  **chỉ vì** 4 màn không có saved filters mà `FilterBar` luôn render menu `Lưu bộ lọc`; thêm prop `showSavedFilters` phải có `D-xx` (inbox).
- **Ranh giới RSC/client (`01` §13.1):** trang là server component, **không** truyền hàm (`cell`, `rowKey`, `onPageChange`, `onRetry`)
  thẳng sang client. Mọi `DataTable`/`Pagination`/`FilterForm` có hàm nằm trong **8 wrapper `"use client"`** §1.2 (hoặc trong
  `TemplateTable`/`QueueTable` đã client).
- **`ErrorState` API thật:** chỉ có `title`, `description?`, `code?`, `details?` + cặp `onRetry`/`retryLabel` **hoặc** không có gì;
  **không** có prop link/action. Vì vậy: (a) lỗi **trong** wrapper client ⇒ `ErrorState onRetry={...}`; (b) lỗi cấp trang ở server
  (`promotion/[id]`, `templates/[id]`, `batches`, `customer/[id]`) ⇒ `ErrorState` **không** `onRetry` + `<Link>` **sibling** `Thử lại`/`Về danh sách`
  (không phải prop của `ErrorState`); (c) muốn `onRetry` ở cấp trang ⇒ thêm wrapper client/`error.tsx` (ngoài 8 wrapper — cần cập nhật BR-01).
- **Nhãn qua `labels`:** pattern nhận `labels` (D-353); tệp `.tsx` của app đọc `useTranslations` rồi truyền. Tệp `packages/ui` **không** đổi.
- **Trạng thái chung:** `default · hover · focus-visible · disabled · loading · error/empty`; mọi nút gửi async dùng `Button loading` +
  single-flight (giữ nguyên hành vi hiện có).
- **`...rest`:** component trong app giữ `data-testid` mới thêm và `aria-*`; pattern của gói đã spread `...rest`.
- **Theme tối:** app phát `light` tới `WP-51`; **ảnh tối chỉ Storybook**. Token ngữ nghĩa đã đúng ở `[data-theme="dark"]` trong `packages/ui`.
- **Class:** dùng class của pattern (`ui-…`); **không** thêm `.nh-*` mới; tệp đang dùng `.nh-*` thay bằng pattern tương ứng.

### 3.2 Thông báo — `notifications/templates` (danh sách mẫu)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `templates/page.tsx:39-54`: `h1` 20/600 + `<Can>` bọc link `+ Tạo mẫu` | `PageHeader` (title + action slot) |
| Lọc | `TemplateTable.tsx:56-113`: `nh-card` + 3 `<select>` + `Xoá lọc` (state client) | **`FilterForm` local trong `TemplateTable.tsx`** (`mode="controlled"`, cập nhật state; **không** đổi URL; **không** menu `Lưu bộ lọc`) |
| Bảng | `TemplateTable.tsx` (`<table>` ~120–220; badge hex `:183`) | `DataTable` (cột: mã, tên, kênh, **ngôn ngữ**, mục đích, trạng thái, version, thao tác) |
| Trạng thái | lỗi `templates/page.tsx:56-65`; thiếu trang `canhBaoThieuTrang` | `ErrorState` (+ link `Thử lại` sibling) + `Alert` cảnh báo; `EmptyState`/`EmptyState` lọc rỗng |
| Hành vi | **không** có row-click; Link cột cuối (`TemplateTable.tsx:208-218`) | **chỉ** mở chi tiết qua link/nút `Soạn version` có tên truy cập (`/{business}/notifications/templates/{id}`) |

**Trạng thái:** loading (`loading.tsx` hiện có → `PageSkeleton variant="list"`); empty = chưa có mẫu; emptyFiltered = có nút `Xoá lọc`;
error = `ErrorState` + `Thử lại`. **Dark/compact:** token tự đúng; bảng compact chỉ đổi `--row-h`.

### 3.3 Thông báo — `templates/new` (tạo mẫu)

- `templates/new/page.tsx:11-42`: `h1` + link quay lại + `<Can>` + `TemplateForm`.
- `TemplateForm.tsx:78-...`: `nh-card` + các `label` bọc `<div>` nhãn + `input/select` + nút `Tạo mẫu`.
- Đích: `PageHeader` + `Card` + 2 hàng `FormField` (`Input`/`Select`); trường `BodyFormat` hiện ghi chú "chỉ Text" (không cho chọn HTML).
- **Trạng thái:** default; submitting (`Button loading`, disable); lỗi validate dưới ô + `role="alert"`; lỗi API dưới form.
- **Dark/compact:** token; compact `--control-h` 32.

### 3.4 Thông báo — `templates/[id]` (soạn/publish version)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `[id]/page.tsx:34-40` | `PageHeader` + link `← Danh sách mẫu` |
| Lỗi/không thấy | `:42-60` (2 `nh-card`) | `ErrorState` / `EmptyState` |
| Meta | `TemplateVersionEditor.tsx:158-196` | `DescriptionList` (1–2 cột) + `Alert` cảnh báo chưa publish |
| Soạn | `:198-261`: `nh-card`, `input`, `textarea`, nút chèn placeholder | `Card` + `FormField` + `Input`/`Textarea` + `Button` chips |
| Dữ liệu mẫu | `:263-336` | `Card` + `FormField` + `Button` |
| Publish | `:338-381` | `Card` + `Button` primary |
| Hộp thoại | `:384-422` (`role=dialog`, thiếu trap/Esc/trả focus — A-06) | **`AlertDialog`** (title/description/confirm/cancel) |
| Footer | `:424-426` | chú thích `--text-muted-strong` |

- **Hành vi:** `Publish version` mở AlertDialog; `Esc`/Huỷ đóng + trả focus; xác nhận gọi `publish()` **một lần**; lỗi ⇒ hộp không đóng.
- **Trạng thái:** chưa publish (cảnh báo, chặn xem trước), đang render, đang publish, đã publish (số version), lỗi.
- **Quyền:** `<Can>` giữ fallback `TemplateVersionEditor coQuyenPublish={false}` (chỉ đọc, nút publish disabled).

### 3.5 Thông báo — `notifications/queue` (hàng đợi)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `queue/page.tsx:88-93` | `PageHeader` (+ tổng tin ở mô tả) |
| Lọc | `:96-138` form GET 4 ô + `Lọc`/`Xoá lọc` | **`FilterForm` wrapper** (giữ `method=get`, `action`, 4 tham số; `Xoá lọc` chỉ khi có ≥ 1 lọc) |
| Bảng | `QueueTable.tsx:71-93` `<table class="nh-table">`; dòng mở `:95-130` (`<tr onClick>` — A-01) | `DataTable` + nút mở dòng (`aria-expanded`/`aria-controls`) |
| Timeline | `QueueTable.tsx` phần mở rộng (~104–227) | `Timeline` (`<ol>` + `<time>`) |
| Phân trang | `queue/page.tsx:154-166` (`aria-disabled` trên Link — A-08) | `Pagination` (`pageSize=50`, `[50]`); nút biên `disabled` thật |
| Ghi chú | `:168-171` | `--text-muted-strong` 12px |

- **Empty:** "Chưa có tin nào trong hàng đợi..." là empty (không phải lỗi); **error:** `ErrorState` + `Thử lại`; **cấu hình 0012:** `Alert` hướng dẫn publish (không phải empty).
- **PII:** chỉ `recipientMasked` (giữ `D-191`); `from`/`to` đổi VN→UTC như `queue/page.tsx:47-48`.
- **Bàn phím:** mở/đóng dòng bằng nút `Enter`/`Space`; `Timeline` có `<time dateTime>`.

### 3.6 Thông báo — `notifications/batches` (lô gửi + duyệt)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `batches/page.tsx:44-56` | `PageHeader` + link `Hàng đợi` + `Alert` ghi chú Marketing |
| Tạo lô | `:68-85` `<Can>` + `BatchForm`; `BatchForm.tsx:32-...` | `Card` + `FormField` + `Input`/`Select`/`QuantityInput` + `Button` |
| Duyệt lô | `BatchApprove.tsx:77-119` + hộp thoại `:121-156` | `Card` + `FormField` + `Button`; **`AlertDialog`** |
| Kết quả/lỗi | `BatchForm.tsx` (217-221); `BatchApprove.tsx:109-119` | `Alert` `role="alert"`/`role="status"` |

- **Giữ:** idempotency key + correlationId (`BatchForm.tsx:88-97`), người tạo không tự duyệt, `?batchId=`, `POST` endpoints.
- **AlertDialog:** "Duyệt lô sẽ gửi tin ra người thật" — `description` bắt buộc; Xác nhận/Huỷ; chống bấm lặp; lỗi 0011 hiện trong hộp.

### 3.7 Khuyến mại — `promotion` (danh sách)

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `promotion/page.tsx:66-81` | `PageHeader` + `<Can>` action `+ Tạo khuyến mãi` |
| Lọc | `:84-118` form GET `status,kind,page` + `Lọc`/`Xoá lọc` | **`FilterForm` wrapper** (giữ GET/tham số; `Xoá lọc` chỉ khi có ≥ 1 lọc) |
| Bảng | `:131-189` `<table class="nh-table">` + badge hex `:220-232` | `DataTable` + `Badge` soft/on-soft |
| Phân trang | `:192-204` (`aria-disabled` — A-08) | `Pagination` (`pageSize=50`, `[50]`); `disabled` thật |
| Empty/error | `:120-129` lỗi; `:147-153` empty | `ErrorState` / `EmptyState` |

- **Cột giữ:** Mã, Tên, Loại, Kiểu giảm, Trạng thái, Đã dùng, Trần lượt, Bắt đầu, Chi tiết.
- **Dark/compact:** badge dùng `--success-soft`/`--warning-soft(-2)` + `--*-on-soft` (AA cả 2 theme).

### 3.8 Khuyến mại — `promotion/new` (tạo)

- `promotion/new/page.tsx:11-37` + `PromotionForm.tsx:19-...` (`nh-card`, `label` bọc `<div>`, `input/select`, nút).
- Đích: `PageHeader` + `Card` + `FormField` + `Input`/`Select`/`MoneyInput`/`QuantityInput`; validate client giữ nguyên
  (`PromotionForm.tsx:32-43`); ẩn `FlashSale`/`FreeShipping`; `router.push` sang chi tiết.
- **Trạng thái:** default/disabled/loading/lỗi validate/lỗi API; `MoneyInput` hiện `150.000` (vi, dấu chấm — `D-347`) và phát raw.

### 3.9 Khuyến mại — `promotion/[id]` + `TreeBuilder`

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `[id]/page.tsx:44-49` | `PageHeader` + link quay lại |
| Lỗi/không thấy/thiếu Limits | `:51-81` (3 `nh-card`) | `ErrorState` / `EmptyState` / `Alert` danger |
| Thông tin | `:85-127` 12 cặp nhãn–giá trị | `DescriptionList` (2–4 cột) |
| Cây | `<Can>` + `TreeBuilder.tsx:41-655` | `TreeBuilder` (giữ logic), primitive bên trong |
| Trạng thái + duyệt | `TreeBuilder.tsx:452-515` | `Card` + `Badge` + `Button` |
| Đồng hồ giới hạn | `:517-557` (`--bg-subtle`, `--danger`/`--warning` làm chữ) | `Card` + 4 ô số (giữ bố cục; **không** dùng `StatCard` để tránh đổi hình); chữ dùng `--danger-on-soft`/`--warning-on-soft` |
| Cảnh báo seed/COD | `:559-572` | `Alert tone="warning"` |
| Cây điều kiện | `:574-605` (nhóm `<div>`; badge hex `:315-322`, `:398-424`) | `Card` + `role="group"`/`aria-label` cho nhóm; `Badge` soft/on-soft; `EmptyState` |
| Lưu | `:607-627` | `Button` primary + lý do khoá |

- **5 trạng thái cây:** Nháp sửa được; đã duyệt chỉ đọc; thiếu quyền Manage chỉ đọc (`coQuyenManage=false`); thiếu `Limits` chặn sửa (`D-288`);
  cây rỗng có `+ Thêm nhóm gốc`.
- **Bàn phím:** mỗi `select`/nút có nhãn; thứ tự DOM giữ; không dựng `role=tree` giả (Q2).

### 3.10 Khách hàng — `customer/list`

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `customer/list/page.tsx:99-110` | `PageHeader` (+ tổng hồ sơ, link nhân viên) |
| Tab | `:113-134` `<Link class="nh-btn">` không `aria-current` | `PageTabs` + `CountBadge` (`count=0` vẫn hiện xám) |
| Lọc | `:136-177` form GET `q,type,levelId,conNo` + hidden `tab` | **`FilterForm` wrapper** (giữ `method=get`; checkbox `conNo`; `Xoá lọc` chỉ khi có ≥ 1 lọc) |
| Bảng | `:185-247` `<table className="w-full text-[13px]">` | `DataTable` (10 cột; số căn phải) |
| Empty/error | `:179-183` lỗi; `:202-208` empty | `ErrorState` / `EmptyState` |
| Phân trang | `:249-259` `Trước`/`Sau` | `Pagination` (`pageSize=30`, `[30]`); `disabled` thật |

- **Giữ:** `pageSize=30`, `conNo` map `1`↔`true`, link chi tiết, `amount`/`money`/`dateOnly` (`D-347`).
- **A-09:** tab active `aria-current="page"`; badge `CountBadge` AA 4.90.

### 3.11 Khách hàng — `customer/[id]` + `CareForm` + `SegmentForm`

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `customer/[id]/page.tsx:75-91` | `PageHeader` + mô tả (loại/cấp/điểm/nợ) |
| Cảnh báo vượt hạn mức | `:93-98` | `Alert tone="danger"` |
| Tab | `:100-115` nút `nh-btn` + `style` `--brand` | `PageTabs` (`?tab=`, `aria-current`) |
| Tổng quan | `:117-132` `O` grid + `SegmentForm` | `DescriptionList` + `SegmentForm` |
| Tab đơn/hóa đơn | `:171`, `:224` `<table>` | `DataTable` |
| Tab công nợ | `:279-297` grid + table | `DescriptionList` + `DataTable` |
| Tab chăm sóc | `:342` danh sách + `CareForm` | **danh sách server-rendered** (không `Timeline`) + `CareForm` |
| `SegmentForm` | `SegmentForm.tsx:16-143` (`nh-card`, label bọc div, select/input, lỗi `:125-135`) | `Card` + `FormField` + `Select`/`Input` + `Button` + `Alert` |
| `CareForm` | `CareForm.tsx:16-115` (lỗi `:102-111`) | `Card` + `FormField` + `Select`/`Input`/`Textarea` + `Button` + `Alert` |

- **Giữ:** 5 tab `?tab=`, payload/parse của 2 form, `PUT /segment` + `POST /care`, UTC conversion.
- **A-10:** lỗi/thành công có `role="alert"`/`role="status"`.

### 3.12 Nhân viên — `settings/staff` + `PermissionMatrix` + `ScopeSelect`

| Phần | Hiện tại (`file:dòng`) | Đích |
|---|---|---|
| Header | `settings/staff/page.tsx:42-49` | `PageHeader` + link `Khách hàng` |
| Phạm vi của tôi | `:51-56` | `Alert tone="info"` |
| Thêm nhân viên | `:58` `StaffForm`; `StaffForm.tsx:16-137` (lỗi `:125-133`) | `Card` + `FormField` + `Input`/`Select` + `Button` + `Alert` |
| DS nhân viên | `:60-103` `<table className="w-full text-[13px]">` | `DataTable` (8 cột; empty) |
| Phạm vi vai trò | `:105-133` + `ScopeSelect` | `Card` + `ScopeSelect` + `DataTable` |
| Ma trận | `:142-145` `PermissionMatrix`; `PermissionMatrix.tsx:18-160` (checkbox `:136-141`) | `Card` + `Table` + `Checkbox` có tên |
| `ScopeSelect` | `ScopeSelect.tsx:15-108` (lỗi `:101-105`) | `FormField` + `Select` + `Button` + `Alert` |

- **Giữ:** 6 lời gọi `apiGetSafe` (`page.tsx:30-37`), `scopeLabel`, optimistic rollback ma trận, `PUT /settings/permissions`,
  `PUT /settings/data-scopes`, `router.refresh()`.
- **Sentinel lỗi (`D-372`):** vẫn đúng **6** lời gọi `apiGetSafe`; fallback `null` của **5 nguồn bắt buộc** (`nhanVien`, `cuaHang`, `phongBan`,
  `phamVi`, `maTran`) là sentinel lỗi ⇒ render `ErrorState` + nút "Thử lại" (`<Button asChild><Link>` sibling, vì RSC không truyền được
  `onRetry` hàm) và ẩn 4 khối dữ liệu; **không** thay bằng empty. Sau guard dùng `?? []` để TS hết `null`. `cuaToi` `null` **hợp lệ**
  (không có phạm vi riêng) ⇒ không tính là lỗi.
- **A-13 + critical label:** mỗi checkbox `aria-label` = `common.staff.matrix.cell(permission, role)` (truyền `permission` = `p.displayName`); dòng nhóm `<th scope="rowgroup">`;
  cột quyền sticky `--surface`; lỗi `role="alert"`.
- **Empty:** chưa có nhân viên → hướng dẫn "thêm ở form phía trên"; ma trận rỗng có `EmptyState`.

### 3.13 Bảng chuyển đổi trạng thái (dùng chung)

| Thành phần | default | hover | focus-visible | active/chọn | disabled | loading | lỗi |
|---|---|---|---|---|---|---|---|
| `PageHeader` action | primary | `--action-primary-hover` | ring | — | — | `Button loading` | — |
| `PageTabs` | link `--text` | nền `--surface-alt` | ring | `aria-current` + `--link-text` + gạch 2px | — | — | — |
| `FilterForm` | `Card` + `<form>` | — | ring từng control | — | control | — | — |
| `DataTable` dòng | `--surface` | `--surface-row-hover` | ring | `--primary-soft` | — | skeleton 5 dòng | `role=alert` + retry |
| `Pagination` | `Button secondary` | hover | ring | — | biên: `disabled` thật | `disabled` | — |
| `Badge` trạng thái | `--<tone>-soft`/`-on-soft` | — | — | — | — | — | — |
| `AlertDialog` | overlay | — | trap | confirm primary/danger | caller tự disable nút | — (không prop `loading`) | lỗi trong hộp |
| `Checkbox` ma trận | viền `--border-strong` | viền `--text` | ring | `--action-primary` | khi đang gửi | — | hoàn lại + `Alert` |

### 3.14 Ba trạng thái theo màn (X3)

| Màn | loading | empty | error |
|---|---|---|---|
| templates | `PageSkeleton list` | chưa có mẫu | `ErrorState` + `Thử lại` |
| templates/new | — (form) | — | lỗi field + `Alert` |
| templates/[id] | `PageSkeleton form` | không tìm thấy mẫu | `ErrorState` (không `onRetry`) + `<Link>` sibling "Về danh sách" |
| queue | `PageSkeleton list` | chưa có tin | `ErrorState` + `Thử lại` |
| batches | `PageSkeleton form` | màn **không có danh sách lô** — empty chỉ thuộc fetch template (không có template Marketing ⇒ hướng dẫn tạo/publish) | `ErrorState` (không `onRetry`) + `<Link>` sibling "Thử lại" (lỗi fetch template) |
| promotion | `PageSkeleton list` | chưa có KM | `ErrorState` + `Thử lại` |
| promotion/new | — | — | lỗi field + `Alert` |
| promotion/[id] | `PageSkeleton detail` | không tìm thấy / cây rỗng | `ErrorState` (không `onRetry`) + `<Link>` sibling "Thử lại"; thiếu Limits ⇒ `Alert` chặn sửa |
| customer/list | `PageSkeleton list` | lọc rỗng + `Xoá lọc` | `ErrorState` |
| customer/[id] | `PageSkeleton detail` | tab rỗng | `ErrorState` (không `onRetry`) + `<Link>` sibling "← DS khách" |
| settings/staff | `PageSkeleton list` | chưa có nhân viên | `ErrorState` |

> `customer/list`, `customer/[id]`, `settings/staff` **chưa** có `loading.tsx`; `U48-3` thêm `loading.tsx` dùng `PageSkeleton`
> (`variant` theo bảng). Không đổi dữ liệu/URL. `templates`, `queue`, `batches`, `promotion` đã có `loading.tsx` — thay nội dung bằng `PageSkeleton`.
>
> **Sentinel lỗi (`D-372`, không đổi bảng trên):** `settings/staff` giữ 6 `apiGetSafe`, fallback `null` của 5 nguồn bắt buộc là lỗi
> ⇒ `ErrorState` + `<Link>` sibling "Thử lại"; `customer/list` bỏ `try/catch` bọc `apiGetSafe` (dead code) và dùng cùng sentinel `null`
> (fallback `null` ⇒ `ErrorState`); `customer/[id]` đã đúng mẫu. Empty (dữ liệu rỗng) vẫn `EmptyState`, **không** `role="alert"`.

### 3.15 Tương phản (AA — số lấy từ [`05`](05-bang-loc.md) §3.15 / [`02`](02-token.md) §3.10)

| Cặp (vai trò) | Sáng | Tối | Ngưỡng | Đạt |
|---|---|---|---|---|
| `--text` / `--surface` (ô bảng, thẻ) | **17.85** | **11.87** | 4.5 | ✓ |
| `--text-muted-strong` / `--surface-app` (mô tả) | **7.06** | **12.02** | 4.5 | ✓ |
| `--text-muted-strong` / `--surface-alt` (nhãn nhóm) | **6.92** | **8.43** | 4.5 | ✓ |
| `--link-text` / `--surface` (tab active, link) | **4.90** | **5.75** | 4.5 | ✓ |
| trắng / `--action-primary` (nút chính) | **5.48** | **5.48** | 4.5 | ✓ |
| `--success-on-soft` / `--success-soft` (badge xanh) | **7.29** | **7.58** | 4.5 | ✓ |
| `--warning-on-soft` / `--warning-soft` (badge cam) | **6.68** | **8.85** | 4.5 | ✓ |
| `--warning-on-soft-2` / `--warning-soft-2` (badge vàng) | **6.62** | **11.06** | 4.5 | ✓ |
| `--danger-on-soft` / `--danger-soft` (lỗi) | **7.60** | **7.37** | 4.5 | ✓ |
| `--info-on-soft` / `--info-soft` (gợi ý) | **8.01** | **8.36** | 4.5 | ✓ |
| `--primary-on-soft` / `--primary-soft` (dòng chọn) | **7.67** | **7.74** | 4.5 | ✓ |
| trắng / `--badge-count-bg-aa` (badge đếm) | **4.90** | **9.90** (`--badge-count-fg` tối) | 4.5 | ✓ |
| `--border-strong` / `--surface` (viền control, cột ghim) | **4.76** | **3.07** | 3 (UI) | ✓ |
| `--focus-ring-color` / `--surface` | **4.90** | **5.75** | 3 (UI) | ✓ |
| `--danger` / `--surface` (viền ô lỗi) | **3.76** | — | 3 (UI) | ✓ (không dùng làm chữ) |

- **Cấm** dùng `--text-muted` trên `--surface-app` (4.43 < 4.5) — dùng `--text-muted-strong` (`02` E2).
- **Cấm** dùng `--success`/`--warning` làm **chữ** trên nền nhạt; dùng `--<tone>-on-soft`.
- **Compact:** chỉ `--row-h` 52→40, `--control-h` 36→32; `--table-cell-py/px` giữ 8/20; tỉ lệ trên **không đổi**.

---

## §4. Hành vi

### 4.1 Bàn phím

| Bề mặt | Phím | Hành vi |
|---|---|---|
| `PageTabs` | `Tab`; `Enter` | tới/bấm link tab; mục hiện tại `aria-current="page"`; **không** dùng `role=tab` |
| `FilterForm` | `Tab`; `Enter` trong ô văn bản | submit `Lọc` **một lần**; `Esc` đóng popover `Select` (nếu có) |
| `DataTable` | `Tab`/`Shift+Tab`; `Space`; `Enter` trên header sort | checkbox dòng; đổi sort `asc→desc→none`; `aria-sort` chỉ ở cột đang sort |
| `DataTable` dòng hàng đợi | `Enter`/`Space` trên nút mở | mở/đóng timeline; `aria-expanded` đổi; không mở bằng click `<tr>` |
| `Pagination` | `Tab`; `Enter`/`Space` | Trước/Sau; để `disabled` thật ở biên |
| `AlertDialog` | `Tab`/`Shift+Tab` | kẹp trong hộp (focus trap) |
| `AlertDialog` | `Esc` | = Huỷ; đóng + **trả focus** về trigger |
| `AlertDialog` | `Enter` | kích hoạt nút đang focus |
| `PermissionMatrix` | `Tab`; `Space` | tới/bật-tắt checkbox có tên truy cập; không có “checkbox ma” |
| `TreeBuilder` | `Tab`; `Space`/`Enter`; `Esc` (ô chọn) | đi qua nhóm/điều kiện; mở `select`; không bẫy focus |
| `CareForm`/`SegmentForm`/`ScopeSelect` | `Tab`; `Enter` | submit; lỗi focus không bị mất; `role=alert` được đọc |

Mỗi dòng là yêu cầu `user-event` (Vitest) hoặc Playwright; `a11y` chạy lại ở `U48-4`.

### 4.2 Chuột & trạng thái

- Click ngoài `AlertDialog` **không** đóng (hành động không hoàn tác); click ngoài `AlertDialog` publish cũng **không** đóng.
- Nút gửi async: disable + single-flight; lỗi ⇒ mở lại nút, hộp (nếu đang mở) **không** đóng.
- Ma trận quyền: optimistic update; server từ chối ⇒ **hoàn lại** đúng ô + `Alert` lỗi (giữ `PermissionMatrix.tsx:35-77`).
- Hàng bảng chỉ mở chi tiết qua link/nút — **không** biến toàn dòng thành vùng bấm chỉ-chuột.

### 4.3 Màn hẹp

- **≥1280px:** chính; sidebar 256/64 theo shell `WP-47`.
- **1024–1279px:** `FilterForm` wrap 2 hàng; bảng cuộn ngang (cột ghim vẫn dính); tab cuộn ngang; ma trận quyền cuộn ngang;
  `document.scrollingElement.scrollWidth <= clientWidth`.
- **<1024px:** **không** dựng Drawer trong `WP-48` (`D-371` Q1=(b): hoãn `WP-51`). Giữ hành vi shell `WP-47`; 768px đã đo không tràn (N160).
  Nếu `decider` chốt (a) ⇒ hàng vá riêng sau, không gộp vào `U48-2`/`U48-3`.

### 4.4 Quyền (ẩn ≠ kiểm quyền)

- Giữ `<Can>` ở 7 chỗ P-14 (đã chuyển ở `U47-2`): `promotion`, `promotion/new`, `promotion/[id]`, `notifications/templates`,
  `notifications/templates/new`, `notifications/templates/[id]`, `notifications/batches` — câu fallback **giữ nguyên**.
- `Batches.Approve` giữ cảnh báo người tạo không tự duyệt; server **vẫn** là cửa chặn (F9). Ẩn nút không thay quyền.
- `PermissionMatrix`/`ScopeSelect` chỉ là UI; API `PUT` vẫn kiểm quyền phía server.

### 4.5 Reduced motion / in

- Menu/accordion/tooltip của pattern dùng `--motion-*`; `prefers-reduced-motion` ⇒ ~0. `PageSkeleton` không nhấp nháy > 3 Hz.
- 11 màn **không** có bản in riêng; `print/*` thuộc `WP-49`.

### 4.6 Selector/URL **không được bỏ** (X4)

| Selector / URL | Dùng ở | Nguồn |
|---|---|---|
| `tbody tr` lọc theo text | DS khách / KM / mẫu | `02`/`03`/`04.spec.ts` (Phụ lục B) |
| `heading` theo tên màn | 11 route | E2E hiện có (không đổi tên `h1`) |
| `input[name=...]` trong form hiện có | templates/new, promotion/new, staff, care, segment | E2E tương lai; **giữ** `name` |
| URL/query ở bảng BR-03 | 11 route | `00-kiem-ke.md` §2.2 |
| `p`/`textarea`/`select`/`checkbox` của 2 hộp thoại | duyệt lô / publish | thay bằng `AlertDialog` nhưng **giữ** nút có tên `Duyệt lô`/`Publish version` |

- Được **thêm** `data-testid` mới (khuyến nghị: `notif-templates`, `notif-queue`, `promo-list`, `promo-tree`, `customer-list`,
  `staff-matrix`, ...) — không thay selector cũ. Buộc đổi một mục trên ⇒ **dừng, báo ORCH** (D5).

---

## §5. Nội dung

### 5.1 Khoá i18n (chỉ 6 namespace; `vi` là bản gốc)

> **Không thêm namespace thứ 7** (`03-i18n.md` BR-10/§3.2; `apps/admin-web/scripts/check-i18n.mjs:20` chỉ cho
> `{common, shell, menu, auth, dashboard, format}`). Mọi khoá mới đặt **dưới `common.*`** theo nhóm dưới đây; thiếu khoá dùng lại
> → thêm vào đúng nhóm `common.*` gần nhất, không tạo namespace. Tất cả chuỗi người dùng thấy trong 11 route + 5 component phải chuyển;
> giá trị `vi` **giữ nguyên văn** chuỗi đang hiện (P2 #9) — không “viết lại cho hay”. Khoá **ASCII, không dấu**; `en` Title Case cho nhãn,
> sentence case cho câu (`03` §5.1).

**`common.notifications.templates.*` (route 1–3)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.notifications.templates.list.title` | Mẫu thông báo | Notification templates |
| `common.notifications.templates.list.create` | + Tạo mẫu | + New template |
| `common.notifications.templates.list.manageDenied` | Cần quyền `Notification.Templates.Manage` để tạo mẫu. | You need `Notification.Templates.Manage` to create templates. |
| `common.notifications.templates.list.loadError` | Không tải được danh sách mẫu thông báo. | Could not load notification templates. |
| `common.notifications.templates.list.filterChannel` | Kênh | Channel |
| `common.notifications.templates.list.filterPurpose` | Mục đích | Purpose |
| `common.notifications.templates.list.filterStatus` | Trạng thái | Status |
| `common.notifications.templates.list.empty` | Chưa có mẫu thông báo nào. Tạo mẫu đầu tiên ở nút “Tạo mẫu” phía trên. | No notification templates yet. Create the first one with “New template” above. |
| `common.notifications.templates.list.emptyFiltered` | Không có mẫu nào khớp bộ lọc hiện tại. | No templates match the current filters. |
| `common.notifications.templates.list.truncated` | Đang hiển thị {shown}/{total} mẫu — còn {remaining} mẫu chưa tải. Bộ lọc và số đếm ở trên chỉ tính phần đã tải. | Showing {shown}/{total} templates — {remaining} not loaded. Filters and counts apply to loaded rows only. |
| `common.notifications.templates.list.showing` | Hiển thị {shown} / {loaded} đã tải | Showing {shown} / {loaded} loaded |
| `common.notifications.templates.list.columnLanguage` | Ngôn ngữ | Language |
| `common.notifications.templates.list.edit` | Soạn version | Edit version |
| `common.notifications.templates.list.view` | Xem | View |
| `common.notifications.templates.create.title` | Tạo mẫu thông báo | New notification template |
| `common.notifications.templates.create.back` | ← Danh sách mẫu | ← Template list |
| `common.notifications.templates.create.section` | Thông tin mẫu | Template details |
| `common.notifications.templates.create.code` | Mã mẫu * | Template code * |
| `common.notifications.templates.create.name` | Tên hiển thị * | Display name * |
| `common.notifications.templates.create.channel` | Kênh | Channel |
| `common.notifications.templates.create.locale` | Ngôn ngữ | Locale |
| `common.notifications.templates.create.purpose` | Mục đích | Purpose |
| `common.notifications.templates.create.bodyFormat` | Định dạng thân tin | Body format |
| `common.notifications.templates.create.bodyFormatValue` | Văn bản (Text) | Text |
| `common.notifications.templates.create.textOnly` | GĐ3 chỉ hỗ trợ Văn bản (Text); HTML bị BE từ chối bằng mã 0020 (`D-199`). | Stage 3 supports Text only; HTML is rejected by the API with code 0020 (`D-199`). |
| `common.notifications.templates.create.submit` | Tạo mẫu | Create template |
| `common.notifications.templates.create.submitting` | Đang tạo… | Creating… |
| `common.notifications.templates.create.note` | Mẫu tạo ra ở trạng thái Nháp — cần publish một version trước khi gửi. | The template is created as a Draft — publish a version before sending. |
| `common.notifications.templates.edit.title` | Soạn version mẫu | Edit template version |
| `common.notifications.templates.edit.back` | ← Danh sách mẫu | ← Template list |
| `common.notifications.templates.edit.notFound` | Không tìm thấy mẫu {id} (có thể đã lưu trữ hoặc id sai). | Template {id} not found (archived or bad id). |
| `common.notifications.templates.edit.loadError` | Không tải được mẫu thông báo{code}. | Could not load the notification template{code}. |
| `common.notifications.templates.edit.channel` | Kênh | Channel |
| `common.notifications.templates.edit.language` | Ngôn ngữ | Language |
| `common.notifications.templates.edit.purpose` | Mục đích | Purpose |
| `common.notifications.templates.edit.status` | Trạng thái | Status |
| `common.notifications.templates.edit.version` | Version đang dùng | Current version |
| `common.notifications.templates.edit.notPublished` | — chưa publish | — not published |
| `common.notifications.templates.edit.section` | Nội dung version mới | New version content |
| `common.notifications.templates.edit.subject` | Tiêu đề (Subject) | Subject |
| `common.notifications.templates.edit.body` | Nội dung (BodyText) | Body (BodyText) |
| `common.notifications.templates.edit.insertLabel` | Chèn placeholder vào | Insert placeholder into |
| `common.notifications.templates.edit.sampleTitle` | Dữ liệu mẫu (chỉ để xem trước — KHÔNG gửi, KHÔNG ghi DB) | Sample data (preview only — not sent, not stored) |
| `common.notifications.templates.edit.preview` | Xem trước | Preview |
| `common.notifications.templates.edit.previewing` | Đang render… | Rendering… |
| `common.notifications.templates.edit.publish` | Publish version | Publish version |
| `common.notifications.templates.edit.confirmTitle` | Xác nhận publish version | Confirm publishing |
| `common.notifications.templates.edit.confirmDesc` | Sau khi publish, nội dung này không sửa được; muốn đổi phải tạo version mới. | After publishing, this content is immutable; create a new version to change it. |
| `common.notifications.templates.edit.confirm` | Xác nhận publish | Publish |
| `common.notifications.templates.edit.cancel` | Huỷ | Cancel |

**`common.notifications.queue.*` / `common.notifications.batches.*` (route 4–5)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.notifications.queue.title` | Hàng đợi thông báo | Notification queue |
| `common.notifications.queue.total` | Tổng: {total} tin | Total: {total} messages |
| `common.notifications.queue.filterStatus` | Trạng thái | Status |
| `common.notifications.queue.filterChannel` | Kênh | Channel |
| `common.notifications.queue.filterFrom` | Từ ngày | From date |
| `common.notifications.queue.filterTo` | Đến ngày | To date |
| `common.notifications.queue.empty` | Chưa có tin nào trong hàng đợi. Tin mới (đơn hàng, cảnh báo vận hành…) sẽ xuất hiện ở đây. | No messages in the queue yet. New messages (orders, operational alerts…) will appear here. |
| `common.notifications.queue.note` | Bấm vào một dòng để xem nội dung đã dựng (đã che PII) + dòng thời gian sự kiện. Người nhận luôn hiển thị ở dạng đã che (`D-191`). | Open a row to see the rendered content (PII masked) and the event timeline. Recipients are always masked (`D-191`). |
| `common.notifications.queue.expandRow` | Xem chi tiết tin {id} | Show details for message {id} |
| `common.notifications.queue.timeline` | Dòng thời gian sự kiện | Event timeline |
| `common.notifications.queue.error` | Không tải được hàng đợi thông báo. | Could not load the notification queue. |
| `common.notifications.batches.title` | Lô gửi thông báo | Notification batches |
| `common.notifications.batches.queue` | Hàng đợi | Queue |
| `common.notifications.batches.note` | Lô gửi chỉ dành cho tin Marketing (`D-198`). Người tạo lô không được tự duyệt — cần người khác duyệt để gửi ra người thật. | Batches are for marketing messages only (`D-198`). Creators cannot approve their own batch — another person must approve before sending. |
| `common.notifications.batches.createSection` | Tạo lô gửi (chỉ Marketing) | Create batch (marketing only) |
| `common.notifications.batches.code` | Mã lô * | Batch code * |
| `common.notifications.batches.template` | Template (Marketing) * | Template (marketing) * |
| `common.notifications.batches.totalItems` | Số người nhận * | Recipient count * |
| `common.notifications.batches.correlationId` | CorrelationId (tuỳ chọn) | CorrelationId (optional) |
| `common.notifications.batches.create` | Tạo lô | Create batch |
| `common.notifications.batches.creating` | Đang tạo… | Creating… |
| `common.notifications.batches.createNote` | Lô tạo ra ở trạng thái Chờ duyệt; phải do người khác duyệt mới gửi. | The batch is created as Pending approval; another person must approve before sending. |
| `common.notifications.batches.approveId` | Mã lô (batchId) | Batch ID |
| `common.notifications.batches.approveAction` | Duyệt lô | Approve batch |
| `common.notifications.batches.approving` | Đang duyệt… | Approving… |
| `common.notifications.batches.approveSection` | Duyệt lô | Approve batch |
| `common.notifications.batches.approve` | Duyệt lô | Approve batch |
| `common.notifications.batches.confirmTitle` | Xác nhận duyệt lô | Confirm batch approval |
| `common.notifications.batches.confirmDesc` | Duyệt lô sẽ gửi tin ra người thật. | Approving the batch sends messages to real recipients. |
| `common.notifications.batches.confirm` | Xác nhận gửi ra người thật | Send to real recipients |
| `common.notifications.batches.cancel` | Huỷ | Cancel |
| `common.notifications.batches.approveDenied` | Cần quyền `Notification.Batches.Approve` để duyệt lô gửi. | You need `Notification.Batches.Approve` to approve batches. |

**`common.promotions.*` (route 6–8)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.promotions.list.title` | Khuyến mãi | Promotions |
| `common.promotions.list.create` | + Tạo khuyến mãi | + New promotion |
| `common.promotions.list.manageDenied` | Cần quyền `Promotions.Manage` để tạo khuyến mãi. | You need `Promotions.Manage` to create promotions. |
| `common.promotions.list.total` | Tổng: {total} khuyến mãi | Total: {total} promotions |
| `common.promotions.list.filterStatus` | Trạng thái | Status |
| `common.promotions.list.filterKind` | Loại | Kind |
| `common.promotions.list.empty` | Chưa có khuyến mãi nào khớp bộ lọc. Bấm “Tạo khuyến mãi” để bắt đầu. | No promotions match the filters. Choose “New promotion” to start. |
| `common.promotions.list.loadError` | Không tải được danh sách khuyến mãi. | Could not load promotions. |
| `common.promotions.list.detail` | Chi tiết | Details |
| `common.promotions.create.title` | Tạo khuyến mãi | New promotion |
| `common.promotions.create.back` | ← Danh sách khuyến mãi | ← Promotion list |
| `common.promotions.create.denied` | Bạn không có quyền `Promotions.Manage` để tạo khuyến mãi. | You do not have `Promotions.Manage` to create promotions. |
| `common.promotions.create.section` | Thông tin khuyến mãi | Promotion details |
| `common.promotions.create.code` | Mã khuyến mãi * | Promotion code * |
| `common.promotions.create.name` | Tên hiển thị * | Display name * |
| `common.promotions.create.submit` | Tạo khuyến mãi | Create promotion |
| `common.promotions.detail.title` | Chi tiết khuyến mãi | Promotion details |
| `common.promotions.detail.back` | ← Danh sách khuyến mãi | ← Promotion list |
| `common.promotions.detail.notFound` | Không tìm thấy khuyến mãi {id} (có thể đã xoá hoặc id sai). | Promotion {id} not found (deleted or bad id). |
| `common.promotions.detail.format` | Định dạng | Format |
| `common.promotions.detail.missingLimits` | API không trả trần cây (`Limits`). | The API did not return tree limits (`Limits`). |
| `common.promotions.detail.loadError` | Không tải được chi tiết khuyến mãi hoặc danh mục điều kiện. | Could not load the promotion or rule catalog. |
| `common.promotions.tree.status` | Trạng thái | Status |
| `common.promotions.tree.approve` | Duyệt | Approve |
| `common.promotions.tree.approving` | Đang duyệt… | Approving… |
| `common.promotions.tree.limits` | Đồng hồ giới hạn cây | Tree limit counters |
| `common.promotions.tree.nodes` | Điều kiện | Conditions |
| `common.promotions.tree.depth` | Độ sâu | Depth |
| `common.promotions.tree.leaves` | Lá | Leaves |
| `common.promotions.tree.combinations` | Tổ hợp khai báo | Declared combinations |
| `common.promotions.tree.conditions` | Cây điều kiện | Condition tree |
| `common.promotions.tree.empty` | Cây chưa có điều kiện. Bấm “Thêm nhóm gốc” để bắt đầu (mỗi cây cần đúng một gốc). | The tree has no conditions. Choose “Add root group” to start (each tree needs exactly one root). |
| `common.promotions.tree.addRoot` | + Thêm nhóm gốc | + Add root group |
| `common.promotions.tree.addGroup` | + Nhóm con | + Child group |
| `common.promotions.tree.addLeaf` | + Điều kiện | + Condition |
| `common.promotions.tree.deleteNode` | Xoá điều kiện/ nhóm | Delete condition/group |
| `common.promotions.tree.groupKind` | Kiểu nhóm | Group kind |
| `common.promotions.tree.condition` | Điều kiện | Condition |
| `common.promotions.tree.save` | Lưu cây | Save tree |
| `common.promotions.tree.saving` | Đang lưu… | Saving… |
| `common.promotions.tree.official` | Số đo chính thức đã cập nhật. | Official counters updated. |
| `common.promotions.tree.estimated` | Số đo đang là ước tính phía client. | Counters are client-side estimates. |

**`common.customers.*` / `common.staff.*` (route 9–11)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.customers.list.title` | Khách hàng | Customers |
| `common.customers.list.profiles` | {total} hồ sơ | {total} profiles |
| `common.customers.list.staffLink` | Nhân viên & quyền | Staff & permissions |
| `common.customers.list.searchLabel` | Tìm tên / SĐT / email / MST | Search name / phone / email / tax ID |
| `common.customers.list.type` | Loại | Type |
| `common.customers.list.level` | Cấp khách | Customer level |
| `common.customers.list.onlyDebt` | Chỉ khách còn nợ | Only customers with debt |
| `common.customers.list.empty` | Không có khách nào khớp bộ lọc. | No customers match the filters. |
| `common.customers.detail.back` | ← DS khách | ← Customer list |
| `common.customers.detail.points` | Điểm | Points |
| `common.customers.detail.accumulated` | Tích luỹ | Accumulated |
| `common.customers.detail.debt` | Dư nợ | Receivable |
| `common.customers.detail.overLimit` | Khách đang vượt hạn mức nợ — lần bán tiếp theo có ghi nợ sẽ bị server từ chối (`Customers:0019`). | The customer is over the debt limit — the next credit sale will be rejected by the server (`Customers:0019`). |
| `common.customers.care.title` | Ghi lần chăm sóc | Log a care activity |
| `common.customers.care.type` | Hình thức | Type |
| `common.customers.care.date` | Ngày (trống = hôm nay) | Date (empty = today) |
| `common.customers.care.content` | Nội dung (bắt buộc) | Content (required) |
| `common.customers.care.followUp` | Hẹn theo dõi | Next follow-up |
| `common.customers.care.submit` | Ghi chăm sóc | Log care |
| `common.customers.care.saving` | Đang lưu… | Saving… |
| `common.customers.care.saved` | Đã ghi. | Logged. |
| `common.customers.segment.title` | Phân khách | Customer segment |
| `common.customers.segment.type` | Loại khách | Customer type |
| `common.customers.segment.level` | Cấp (trống = tự xếp theo ngưỡng) | Level (empty = automatic) |
| `common.customers.segment.debtLimit` | Hạn mức nợ (0 = không đặt) | Debt limit (0 = none) |
| `common.customers.segment.taxCode` | Mã số thuế | Tax ID |
| `common.customers.segment.birthday` | Ngày sinh | Birthday |
| `common.customers.segment.submit` | Lưu phân khách | Save segment |
| `common.customers.segment.saved` | Đã lưu. | Saved. |
| `common.customers.segment.auto` | — tự động — | — automatic — |
| `common.staff.title` | Nhân viên & quyền | Staff & permissions |
| `common.staff.customersLink` | Khách hàng | Customers |
| `common.staff.myScope` | Phạm vi dữ liệu hiệu lực của bạn | Your effective data scope |
| `common.staff.addTitle` | Thêm nhân viên | Add staff |
| `common.staff.code` | Mã NV | Staff code |
| `common.staff.name` | Tên | Name |
| `common.staff.role` | Vai trò (khoá phạm vi) | Role (scope key) |
| `common.staff.store` | Cửa hàng | Store |
| `common.staff.department` | Phòng ban | Department |
| `common.staff.add` | Thêm | Add |
| `common.staff.adding` | Đang lưu… | Saving… |
| `common.staff.empty` | Chưa có nhân viên nào — thêm ở form phía trên (mã NV + tên + vai trò). | No staff yet — add one in the form above (staff code + name + role). |
| `common.staff.scopeTitle` | Phạm vi dữ liệu theo vai trò | Data scope by role |
| `common.staff.matrixTitle` | Ma trận quyền | Permission matrix |
| `common.staff.matrix.permission` | Quyền | Permission |
| `common.staff.matrix.cell` | Cấp quyền {permission} cho vai trò {role} | Grant {permission} to role {role} |
| `common.staff.matrix.inheritedNote` | Ô vuông = quyền được cấp trực tiếp cho vai trò. ABP còn cho thừa hưởng từ vai trò cha — ô trống không luôn có nghĩa “không có quyền”. | A checked box grants the permission directly to the role. ABP also inherits from parent roles — an empty box does not always mean no permission. |
| `common.staff.scope.role` | Vai trò | Role |
| `common.staff.scope.scope` | Phạm vi dữ liệu | Data scope |
| `common.staff.scope.submit` | Lưu phạm vi | Save scope |
| `common.staff.scope.roleRequired` | Chọn vai trò trước. | Choose a role first. |

### 5.1.1 Khoá bắt buộc của pattern + nhãn enum/header (P2 #8)

- **`PageHeader`** (`labels` bắt buộc): `common.pageHeader.breadcrumb` = "Đường dẫn"; `common.pageHeader.back` = "Quay lại".
  Màn có chữ quay lại riêng truyền `labels.back` = khoá riêng (vd `common.customers.detail.back` = "← DS khách",
  `common.notifications.templates.create.back` = "← Danh sách mẫu").
- **`PageTabs`** (`labels.nav` bắt buộc): `common.customers.tabs.nav` = "Phân khúc khách hàng"; `common.customers.detailTabs.nav`
  = "Tab chi tiết khách"; `common.promotions.tabs.nav` = "Trạng thái khuyến mãi" (khi dùng).
- **`PageTabs.items` — 5 tab chi tiết khách** (`CUSTOMER_DETAIL_TABS`, `lib/customer.ts:92-98`): `common.customers.detailTabs.tongQuan`
  = "Tổng quan"; `donHang` = "Đơn hàng"; `hoaDon` = "Hoá đơn bán lẻ"; `congNo` = "Công nợ"; `chamSoc` = "Chăm sóc".
- **`DataTable`** (`labels: DataTableLabels`): dùng **`common.dataTable.*`** cho các nhãn **chung**
  (`loading, retry, selectRow, selectAllPage, selectAllMatching, clearSelection, sortAsc, sortDesc, sortNone, groupCount, totalRow,
  clearFilters`); `caption`, `empty`, `emptyFiltered`, `error` **theo màn** — `DataTable` render đúng `labels.empty/emptyFiltered`
  (`DataTable.tsx:985-987`), nên **không** tái dùng giá trị `common.inventoryBill.table.*` (caption "Danh sách phiếu kho", empty "Chưa có phiếu kho nào").
  Khoá theo màn: `common.notifications.templates.table.*`, `common.notifications.queue.table.*`, `common.promotions.table.*`,
  `common.customers.table.*`, `common.staff.table.*` (mỗi nhóm `caption/empty/emptyFiltered/error`), và 3 bảng tab khách
  `common.customers.ordersTable.*`, `common.customers.invoicesTable.*`, `common.customers.debtTable.*`.
  Giá trị `vi` **đúng chuỗi đang hiện** của từng màn (vd templates: `caption` "Danh sách mẫu thông báo", `empty` "Chưa có mẫu thông báo nào.
  Tạo mẫu đầu tiên…", `emptyFiltered` "Không có mẫu nào khớp bộ lọc hiện tại.", `error` "Không tải được danh sách mẫu thông báo.").
  Giá trị chung: `common.dataTable.loading` "Đang tải…", `retry` "Thử lại", `selectRow` "Chọn dòng {rowName}", `selectAllPage`
  "Chọn tất cả trên trang", `selectAllMatching` "Chọn tất cả {count} dòng", `clearSelection` "Bỏ chọn", `sortAsc/Desc/None`
  "Sắp xếp tăng/giảm dần theo {column}"/"Bỏ sắp xếp theo {column}", `groupCount` "{count} dòng", `totalRow` "Tổng", `clearFilters` "Xoá lọc".
- **`FilterBar`** (`labels: FilterBarLabels`, 20 khoá bắt buộc — nếu dùng): **tái dùng** `common.inventoryBill.filterBar.*`
  (`submit, reset, savedTitle, saveCurrent, savedHeading, applySaved, deleteSaved, appliedCount, dialogTitle, dialogDescription,
  nameLabel, namePlaceholder, confirm, cancel, close, storageNote, overwriteTitle, overwriteDescription, deleteTitle,
  deleteDescription`). Đợt 1 **không** render `FilterBar` (§6.2) nên **không** dùng bộ khoá này trên 4 màn GET.
- **`Pagination`**: tái dùng `common.inventoryBill.pagination.*` (`range, pageOf, pageSize, prev, next`).
- **Nhãn enum/header** (đúng giá trị đang hiện; đặt dưới `common.<screen>.*`):
  - **Khách (DS):** cột `Mã, Khách, Liên hệ, Loại, Cấp, Điểm, Tiền tích luỹ, Dư nợ, Hạn mức nợ, Tạo`; loại `Khách lẻ, Khách buôn, Đại lý`;
    chăm sóc `Gọi điện, Nhắn tin, Email, Gặp trực tiếp, Khác`; phạm vi `Tất cả, Của cửa hàng, Chỉ của tôi` + 3 ghi chú (`lib/customer.ts:81-85`).
    **5 tab DS khách lấy từ API `dem.tabs`** (`customer/list/page.tsx:114-132`; `CustomerTabs.cs:20-33`): map `t.key` →
    `common.customers.list.tabs.all` "Tất cả", `retail` "Khách lẻ", `wholesale` "Khách buôn", `agency` "Đại lý", `debt` "Còn nợ";
    key lạ ⇒ fallback `t.label` (không bịa nhãn). Badge = `t.count`.
  - **Khách (chi tiết):** 8 nhãn `O` (`customer/[id]:120-127`): `common.customers.detail.fields.phone` "Điện thoại", `email` "Email",
    `taxCode` "Mã số thuế", `birthday` "Ngày sinh", `created` "Ngày tạo", `onlineOrders` "Số đơn online", `retailInvoices` "Số hoá đơn bán lẻ",
    `retailTotal` "Tổng bán lẻ". Công nợ (`:280-283`): `debtBook` "Dư nợ (sổ khách)", `debtLimit` "Hạn mức nợ", `invoiceDebt` "Tổng nợ trên hoá đơn",
    `overdueDebt` "Nợ quá hạn", `yes` "CÓ", `no` "không". 3 bảng tab: đơn `Số đơn, Kênh, Nhãn trạng thái, Tổng tiền, Tạo, Mở` + empty
    "Khách chưa có đơn online."; hoá đơn `Số hoá đơn, Trạng thái, Phải trả, Đã trả, Còn nợ, Điểm, Tạo, In` + empty "Khách chưa có hoá đơn bán lẻ.";
    công nợ `Số hoá đơn, Phải trả, Đã trả, Còn nợ, Hạn thanh toán, Quá hạn, Tạo` (`:175-180, 228-235, 301-307`).
  - **Khuyến mại:** DS cột `Mã, Tên, Loại, Kiểu giảm, Trạng thái, Đã dùng, Trần lượt, Bắt đầu`; trạng thái `Nháp, Đã duyệt, Đang chạy,
    Tạm dừng, Hết hạn, Đã huỷ`; loại `Mã giảm giá, Khuyến mãi tự động, Flash Sale`. 12 nhãn khối `promotion/[id]:87-125`:
    `common.promotions.detail.fields.code` "Mã", `kind` "Loại", `discountKind` "Kiểu giảm", `status` "Trạng thái", `minOrderAmount` "Đơn tối thiểu",
    `maxDiscountAmount` "Giảm tối đa", `usedCount` "Đã dùng", `maxUsageTotal` "Trần lượt", `startsAt` "Bắt đầu", `endsAt` "Kết thúc",
    `cumulative` "Cộng dồn", `treeVersion` "Tree version"; giá trị `yes` "Có"/`no` "Không".
  - **Hàng đợi:** cột `Người nhận (đã che), Kênh, Mục / sự kiện, Trạng thái, Lên lịch (VN), Lần thử, Lỗi gần nhất`; trạng thái 8 giá trị
    (`Mới, Chờ duyệt, Chờ gửi, Đang bàn giao, Đã bàn giao, Đã huỷ, Hết hạn, Lỗi`); kênh `Email, SMS, Zalo OA`.
  - **Mẫu thông báo:** cột `Mã, Tên, Kênh, **Ngôn ngữ**, Mục đích, Trạng thái, Version đang dùng, Thao tác` (`TemplateTable.tsx:133-143`);
    mục đích `Giao dịch, Marketing, Cảnh báo vận hành`; trạng thái `Nháp, Đã publish, Lưu trữ`; kênh `Email, SMS, Zalo OA`.
  - **Nhân viên:** cột `Mã, Tên, Tài khoản, Cửa hàng, Phòng ban, Vai trò, Phạm vi dữ liệu, Hoạt động`; ma trận `Quyền, Phạm vi, Nghĩa`.
  - **Lô gửi (BatchForm/BatchApprove):** `common.notifications.batches.*`: `pickTemplate` "Chọn một template Marketing đã publish.",
    `templateNotPublished` "Template chưa publish — hãy publish một version trước khi tạo lô (lỗi cấu hình 0012).",
    `badTotal` "Số người nhận phải là số nguyên trong khoảng {min}..{max}.", `codeRequired` "Mã lô là bắt buộc.",
    `noMarketingTemplate` "Chưa có template Marketing nào. Vào màn Mẫu thông báo tạo/publish một template mục đích Marketing trước — template khác mục đích không dùng được cho lô gửi (D-198).",
    `truncated` "Đang có {loaded}/{total} template — còn {remaining} chưa tải. Ô chọn chỉ gồm template đã tải.",
    `created` "Đã tạo lô {code} — trạng thái: {status} · số người nhận: {total}.",
    `creatorCannotApprove` "Bạn là người tạo lô — bạn không được tự duyệt. Hãy gửi liên kết dưới cho người khác duyệt.",
    `useApproveCard` "Dùng thẻ “Duyệt lô” bên dưới để duyệt.", `shareLink` "Liên kết chia sẻ (cho người duyệt):",
    `copy` "Sao chép", `copied` "Đã chép", `approveIdEmpty` "Nhập hoặc dán mã lô (batchId) cần duyệt.",
    `approved` "Đã duyệt lô {code} — trạng thái: {status}.", `confirmWarn` "Duyệt lô sẽ gửi tin ra người thật. Mọi mục “Chờ duyệt” của lô sẽ chuyển sang “Chờ gửi”.",
    `confirmNote` "Người tạo lô không được tự duyệt (BE trả mã 0011)."
- **Ca kiểm phủ chuỗi** (P2 #8): `rg -n 'useTranslations|getTranslations'` chỉ chứng minh **có dùng**, **không** đủ. Thêm ca (a) `rg -nP '[\x{00C0}-\x{1EF9}]'`
  trên 16 tệp (`-g '!*.test.*'`) sau khi lọc comment = 0; (b) Vitest/route render **không** còn chữ Việt hard-code trong JSX (spot-check 11 màn);
  (c) route `en` của customer tabs/khối trên đổi theo locale (không còn `vi`).

### 5.2 Thông điệp rỗng/lỗi

- **Empty ≠ error:** danh sách rỗng ⇒ `EmptyState` (`*.empty`); rỗng do lọc ⇒ `*.emptyFiltered` + nút `common.clearFilters`
  (`Xoá lọc`); lỗi tải ⇒ `ErrorState` + `common.retry` (`Thử lại`).
- **Hàng đợi:** `lastErrorCode = 0012` ⇒ `Alert` hướng dẫn publish (lỗi cấu hình), **không** phải empty; PII luôn che (`D-191`).
- **Form:** lỗi field dưới ô + `role="alert"`; lỗi không thuộc field ⇒ `Alert tone="danger"` đầu form; thành công ⇒ `role="status"`.
- **Khuyến mại:** thiếu `Limits` ⇒ `Alert tone="danger"` + chặn sửa (`D-288`), **không** fallback hằng số.
- Không hiện stack/URL nội bộ/`traceId`; message API có `code` thì hiện `code` + câu tra cứu.

### 5.3 Định dạng (không đổi ở `WP-48`)

| Loại | `vi` | `en` | Nguồn |
|---|---|---|---|
| Tiền | `1.470.000` (dấu chấm) | `1,470,000` | `D-347`, `03` §5.3 |
| Tiền tổng | `1.470.000 ₫` | `1,470,000 ₫` | `₫` chỉ ở tổng |
| Số lượng | 3 lẻ, `1.234,567` / `1,5` | `1,234.567` / `1.5` | `03` §5.3 |
| Ngày | `dd/MM/YYYY` | `dd/MM/YYYY` | `D-347` |
| Giờ | `HH:mm` (Asia/Ho_Chi_Minh) | `HH:mm` | `D-347` |
| Điện thoại | raw `0943396829` | raw | `04` §9 |

- Dùng `money`/`amount`/`dateOnly`/`dateTime` hiện có trong `@/lib/format` (đã nhận locale). `MoneyInput`/`QuantityInput` phát **raw**,
  không ký hiệu `₫`; `form` parse số theo `vi` như hiện tại (`SegmentForm.tsx:33-37`).

### 5.4 Không có chuỗi trong gói

- Không sửa `packages/ui/**`; mọi nhãn mới nằm ở `apps/admin-web/messages/{vi,en}.json`. Tệp `.tsx` app đọc `useTranslations(...)`
  (server component) hoặc `useTranslations` (client component) — **không** hard-code tiếng Việt mới (BR-22).

---

## §6. API component

> Pattern/primitive **đã có**; `WP-48` **không** đổi API gói. Dưới đây là props dùng và ví dụ; `labels` bắt buộc ở pattern.

### 6.1 `PageHeader` + `PageTabs` (`05` §6.4, `PageHeader.tsx:20-36`, `PageTabs.tsx:14-45`)

| Prop (`PageHeader`) | Kiểu | Ghi chú |
|---|---|---|
| `title` | `ReactNode` (bắt buộc) | `h1` 20/600 |
| `description?` | `ReactNode` | 13px `--text-muted-strong` |
| `breadcrumb?` | `BreadcrumbEntry[]` | `{ label; href? }[]`; `labels.breadcrumb` là tên `nav` |
| `actions?` | `ReactNode` | **một** nút chính + phụ |
| `backHref?` | `string` | render link quay lại **trước** tiêu đề; chữ = `labels.back` |
| `labels` | `{ breadcrumb: string; back: string }` | **bắt buộc** |

| Prop (`PageTabs`) | Kiểu | Ghi chú |
|---|---|---|
| `items` | `{ value: string; label: ReactNode; count?: number; href: string; disabled?: boolean }[]` | `count=0` vẫn render badge xám; `undefined` không render |
| `value` | `string` | `value` của mục hiện tại (`aria-current="page"`) |
| `renderLink?` | `(item, props) => ReactNode` | app truyền `next/link` |
| `labels` | `{ nav: string }` | **bắt buộc** |

```tsx
<PageHeader
  title={t('common.customers.list.title')}
  actions={<Link className="ui-btn" href={link({ page: 1 })}>{t('common.customers.list.staffLink')}</Link>}
  labels={{ breadcrumb: t('common.pageHeader.breadcrumb'), back: t('common.pageHeader.back') }}
/>
<PageTabs
  items={tabs.map((t) => ({ value: t.key, label: t.label, href: link({ tab: t.key, page: 1 }), count: t.count }))}
  value={boLoc.tab}
  renderLink={(item, props) => <Link {...props} href={item.href} />}
  labels={{ nav: t('common.customers.tabs.nav') }}
/>
```

### 6.2 `FilterBar` (`05` §3.4; `FilterBar.tsx:49-102`)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `children` | `ReactNode` | ô lọc (`Input`/`Select`/`DatePicker`), **mỗi ô có nhãn** |
| `onSubmit?` | `(filters: Record<string, unknown>) => void` | nhận **giá trị đang nhập** (pending) |
| `onReset?` | `() => void` | nút `Xoá lọc` **chỉ render khi** `appliedCount > 0` |
| `asForm?` / `action?` / `method?` | `boolean` / `string` / `"get"\|"post"` | giữ fallback không JS; `action` là URL màn |
| `appliedCount?` | `number` | > 0 mới hiện `Xoá lọc` + `appliedCount(n)` |
| `resultText?` | `ReactNode` | tổng kết quả (vd `1–30 / 158`) |
| `savedFilters?` / `onApplySaved?` / `onSaveFilter?` / `onDeleteSaved?` / `storageKey?` / `storage?` | — | bộ lọc đã lưu (**pattern luôn render menu `Lưu bộ lọc`**) |
| `labels` | `FilterBarLabels` | **đủ 20 khoá** — xem §5.1.1 |
| `disabled?` | `boolean` | khoá cả thanh khi đang tải |

- **Không** tự submit khi gõ; `Enter`/`Lọc` submit (BR-11). **Không** debounce v1. Ô ngày dùng `<Input type="date">` để giữ tham số
  `from`/`to` và `value` dạng chuỗi (không đổi sang `DateRange` trong `WP-48`).
- ⚠️ **Vì sao không dùng `FilterBar` ở 4 màn đợt 1:** `FilterBar` **luôn** render nút/menu `Lưu bộ lọc` (kèm `Dialog` + localStorage,
  `FilterBar.tsx:370-382`) — 4 màn không có saved filters, thêm menu = affordance mới (trái §1.3/BR-03). Thêm prop ẩn phải có `D-xx`
  (đề xuất `FilterBar.showSavedFilters?`, ghi [inbox](../inbox/UI-48-ngoai-pham-vi.md)); **không** sửa gói ở `WP-48`.
- **`FilterForm` — hợp đồng chốt (P2 #3/#4):** **adapter mỏng**, **không** phải bản sao `FilterBar` (không saved-filters/Dialog/storage/
  debounce/`appliedCount` text). Chỉ dùng `Card` + `<form>` + primitive `Input`/`Select`/`Button`, **2 biến thể**:
  | Prop | `mode="controlled"` (templates) | `mode="get-form"` (queue/promotion/customer) |
  |---|---|---|
  | Nơi đặt | **local component trong `TemplateTable.tsx`** (đã client) | `QueueFilterForm.tsx` · `PromotionFilterForm.tsx` · `CustomerFilterForm.tsx` (§1.2) |
  | Nguồn state | `useState` trong `TemplateTable`, **không** đổi URL | `<form method="get" action={route}>`, tham số ở URL |
  | Nút `Lọc` | `Button primary` gọi `onSubmit()` lọc client | `Button type="submit"` |
  | `Xoá lọc` | `Button ghost` khi có ≥ 1 bộ lọc đang áp | `<Link href={baseRoute}>` khi `appliedCount > 0` |
  | Props | `children`, `onSubmit`, `appliedCount?` | `children`, `action`, `method="get"`, `appliedCount`, `resetHref` |
  | `onPageSizeChange` | — | — (Pagination giữ cỡ, §6.4) |
- **Không** render menu `Lưu bộ lọc`; **không** debounce; `Enter`/`Lọc` submit một lần. Ô ngày dùng `<Input type="date">` để giữ
  tham số `from`/`to` và `value` dạng chuỗi. Mục rỗng ("Tất cả") dùng sentinel (P2 #10 §6.5).
- Nếu một màn **đã có** saved filters (không thuộc đợt 1), dùng `FilterBar` với `asForm`/`action`/`method` + `appliedCount` = số điều kiện
  đang áp + `onReset` điều hướng URL gốc; vẫn phải truyền đủ 20 khoá `labels`.

### 6.3 `DataTable` (`05` §3.2)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `columns` | `DataTableColumn<Row>[]` | `cell(row)`; `numeric` ⇒ căn phải + tabular; `rowHeader?` |
| `rows` / `rowKey` | `Row[]` / `(row) => string` | giữ thứ tự API |
| `labels` | `DataTableLabels` (**bắt buộc**) | `caption, loading, empty, emptyFiltered, error, retry, selectRow, selectAllPage, selectAllMatching, clearSelection, sortAsc/Desc/None, groupCount, totalRow, clearFilters` |
| `emptyVariant?` | `"empty" \| "emptyFiltered"` | chọn nhãn rỗng vs rỗng-do-lọc |
| `emptyAction?` / `onClearFilters?` | `ReactNode` / `() => void` | nút `Xoá lọc` khi rỗng-do-lọc |
| `error?` / `onRetry?` | `ReactNode` / `() => void` | 3 trạng thái (`loading` riêng) |
| `maxHeight?` | `number \| string` | chỉ khi cần cuộn trong khung |
| `onRowActivate?` | `(row) => void` | **hàng đợi** dùng nút riêng, không dựa `tr` |

- **Không** có prop `empty`/`emptyFiltered` (dùng `emptyVariant` + `labels`); `DataTable` là `"use client"` ⇒ đặt trong wrapper §1.2.

- **Không** bật virtual (mọi màn < 200 dòng/lần tải, trừ templates 200 — dưới ngưỡng 200? đúng bằng 200 ⇒ **không** bật để giữ 0 đổi
  hành vi; nếu bật phải có `maxHeight` + đo `D-360`).
- **Không** tự ẩn cột; không thêm ColumnChooser nếu màn chưa có.

### 6.4 `Pagination` (`05` §3.3)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `page` / `total` / `pageSize` | số | `D-371` Q3: `customer/list=30`; `promotion`/`queue=50`; `templates`/`batches=200` (không render `Pagination`) |
| `pageSizeOptions` | `readonly number[]` | `[30]` / `[50]` theo màn để không đổi cỡ |
| `onPageChange` | `(p) => void` | app cập nhật URL (`?page=`) |
| `onPageSizeChange?` | bỏ trống | không đổi cỡ |
| `labels` | `{ range; pageOf; pageSize; prev; next }` | tái dùng `common.inventoryBill.pagination.*` |

- **Không** dùng `parseTableState` (chưa tồn tại) — chuẩn hoá mặc định `pageSize∉{20,50,100}⇒20` sẽ đổi request (D-371 Q3;
  ngoại lệ có chủ với `01` §13.2/`05` §6.2, hàng vá tài liệu sau — inbox #2).

### 6.5 `FormField` + ô nhập (`06` §6.1–§6.2)

| Component | Props chính | Ghi chú |
|---|---|---|
| `FormField` | `label` (bắt buộc), `hint?`, `error?`, `required?`, `htmlFor`/`id` | sinh `aria-describedby`/`aria-invalid`; lỗi `role=alert` |
| `Input` | `value`/`onChange`, `invalid?`, `...rest` | giữ `name` để E2E cũ |
| `Select` | `Select` = `RadixSelect.Root`; ghép `SelectTrigger` + `SelectValue` + `SelectContent` + `SelectItem` | **không** có prop `items`; `value`/`onValueChange` thuộc Root |
| `Checkbox` | `checked`/`onCheckedChange`, `aria-label`/`label` | **bắt buộc** tên truy cập |
| `MoneyInput` | `value`/`onValueChange` (raw), `locale`, `invalid` | không `₫` |
| `QuantityInput` | `value`/`onValueChange`, `locale` | 3 lẻ |

```tsx
<FormField label={t('common.customers.segment.debtLimit')} htmlFor="debtLimit" error={loi}>
  <MoneyInput id="debtLimit" name="debtLimit" value={debtLimit} onValueChange={setDebtLimit} locale={locale} />
</FormField>

{/* Radix Select coi value="" là CHƯA chọn ⇒ dùng sentinel, map về "" / null */}
const AUTO = "__auto__";
<FormField label={t('common.customers.segment.level')} htmlFor="levelId">
  <Select value={levelId || AUTO} onValueChange={(v) => setLevelId(v === AUTO ? "" : v)}>
    <SelectTrigger id="levelId"><SelectValue /></SelectTrigger>
    <SelectContent>
      <SelectItem value={AUTO}>{t('common.customers.segment.auto')}</SelectItem>
      {caps.map((c) => <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>)}
    </SelectContent>
  </Select>
</FormField>
```

- **Mục rỗng ("Tất cả"/"Tự động") luôn dùng sentinel** (`__auto__`, `__all__`) rồi map về `""`/`null`; **không** `value=""`
  (Radix `Select` coi `""` là chưa chọn — mục không hiện ở trigger). Áp cho cả `FilterForm` §6.2.

### 6.6 `AlertDialog` (`04` §3.3.5)

| Prop | Kiểu | Bắt buộc |
|---|---|---|
| `open` / `onOpenChange` | `boolean` / `(v) => void` | có |
| `title` | `ReactNode` | **có** |
| `description` | `ReactNode` | **có** |
| `labels.confirm` / `labels.cancel` | `ReactNode` | **có** |
| `onConfirm` | `() => void` | có (không `Promise`; không có prop `loading`) |
| `tone?` | `"danger" \| "default"` | mặc định `danger` |

- Không đóng bằng click overlay; `Esc` = Huỷ; focus mặc định **Huỷ**; đóng trả focus trigger.
- **Caller tự giữ single-flight** (`D-371` Q4): state `dangGui` trong component gọi, disable nút xác nhận, gọi `onConfirm` **một lần**,
  hộp **không** đóng khi lỗi. Không thêm prop `loading` vào gói.

### 6.7 Cái **KHÔNG** hỗ trợ (ghi để khỏi hứa)

- **Không** dùng `TreeView` cho `TreeBuilder` (thiếu slot node sửa được — Q2).
- **Không** thêm `renderNode`/`editable`/`pageSizeOptions` mới vào gói (đã có `pageSizeOptions`; các cái khác là API mới).
- **Không** thêm `Dialog` cho publish/duyệt (dùng `AlertDialog` — Q4).
- **Không** đổi `pageSize`, URL, endpoint, idempotency, cách che PII.
- **Không** dựng Drawer <1024, không sửa shell.

---

## §7. Danh sách ảnh dự kiến đổi

> Căn cứ **duy nhất** để `qa`/`U48-4` chấp nhận khác biệt ảnh. Mọi khác biệt **ngoài** danh sách ⇒ **đỏ**. Chỉ cập nhật đúng các mục dưới.

### 7.1 Route — đúng 11 ảnh (thân màn đổi do pattern)

| # | Slug ảnh (`apps/admin-web/e2e/visual/__screenshots__/`) | Route | Lý do |
|---|---|---|---|
| 1 | `16-customer-list.png` | `customer/list` | `PageTabs` + `FilterForm` + `DataTable` + `Pagination` (bảng/cột nhãn 13px, thẻ có bóng, tab active `--link-text`) |
| 2 | `17-customer-detail.png` | `customer/[id]` | `PageTabs` + `DescriptionList` + `DataTable` + `Card` + form |
| 3 | `18-settings-staff.png` | `settings/staff` | `DataTable` + `Card` + `Table` ma trận + checkbox có tên |
| 4 | `21-promotion.png` | `promotion` | `FilterForm` + `DataTable` + `Badge` soft/on-soft + `Pagination` |
| 5 | `22-promotion-new.png` | `promotion/new` | `Card` + `FormField` + `MoneyInput` |
| 6 | `23-promotion-detail.png` | `promotion/[id]` | `DescriptionList` + `TreeBuilder` primitive (badge/card) |
| 7 | `24-templates.png` | `notifications/templates` | `FilterForm` + `DataTable` + `Card` |
| 8 | `25-templates-new.png` | `notifications/templates/new` | `Card` + `FormField` |
| 9 | `26-template-detail.png` | `notifications/templates/[id]` | `DescriptionList` + `Card` + form; **không** chụp hộp thoại mở |
| 10 | `27-notifications-queue.png` | `notifications/queue` | `FilterForm` + `DataTable` + nút mở dòng + `Pagination` |
| 11 | `28-notifications-batches.png` | `notifications/batches` | `Card` + `FormField`; **không** chụp hộp thoại mở |

- **15 route còn lại** trong bộ 26 route `07` §7.1 phải **0 px** (không có màn nào ngoài danh sách bị chuyển).
- `en-*`: **0 ảnh** (chỉ có `en-02-login`, `en-03-dashboard`; không thuộc 11 route).
- `login`, `/` (redirect), bản in — **0 ảnh**.

### 7.2 Story — **0 ảnh đổi**

- `WP-48` **không** sửa `packages/ui` ⇒ **0** story PNG đổi/thêm. Nếu `fe` buộc phải sửa pattern (trái phạm vi) ⇒ dừng, báo ORCH;
  mọi story đổi phải được bổ sung vào mục này **trước** `U48-4`.

### 7.3 Không phải nguồn khác biệt

- **Shell** (`Topbar`/`Sidebar`) đã đổi ở `WP-47`; ảnh chuẩn hiện tại **đã** có shell mới ⇒ không phải khác biệt của `WP-48`.
- **Chuỗi `vi`** giữ nguyên văn ⇒ không phải nguồn khác biệt; chuỗi `en` không chụp route đợt 1.
- **Theme tối/compact** không chụp route (`D-344`): app phát `light` tới `WP-51`.
- Hover/focus/mở hộp thoại không nằm trong ảnh tĩnh; `qa` kiểm bằng test, không tính vào ảnh.

### 7.4 Ảnh được phép sinh lại

- Chỉ `qa`/`U48-4` sinh lại **đúng 11** PNG §7.1 sau khi `U48-2`/`U48-3` xanh.
- Khác biệt thân màn **ngoài** 11 mục (kể cả do `.nh-card` còn sót) ⇒ **đỏ**; sửa mã, không rebaseline.
- **Ngoại lệ hẹp (`D-373`/`D-374`/`D-375`, 02/12/2026, phiên N164/hàng `U48-4`):** `09-inventory-bill-new.png`
  (`inventory/bill/new`; **ngoài** 11 ảnh §7.1) **được sinh lại chỉ để áp mask** `getByLabel("Số phiếu")` — `Số phiếu` tự sinh = ngày + sequence
  nên đổi mỗi ngày. Bằng chứng bắt buộc (ghi ở `docs/tests/UI-48-testplan.md` §4/§5 + handover): **A/B cùng build/lượt ngoài bbox ô = 0 px**;
  `git diff HEAD` mã sản phẩm route `inventory` + `packages/ui` = **0**; số **vs HEAD** `OUTSIDE=11.023 px` nằm ở **bảng "Hàng hoá"**
  (auto-layout co theo `tbody`; lớp F-02/F-03, chủ `U42-4`/`U51-4`) — **không phải** thay đổi giao diện của `WP-48`. Gỡ mask + ảnh này khi
  `U42-4`/`U51-4` làm DB/fixture tất định (`D-374`/`D-375`).

---

## §8. Bàn giao cho `fe` (U48-2 / U48-3)

- **U48-2:** route 1–8 (Thông báo ×5, Khuyến mại ×3) + `TreeBuilder`; ưu tiên 2 `AlertDialog` (A-06) và `TreeBuilder` (BR-12).
- **U48-3:** route 9–11 (Khách hàng ×2, Nhân viên ×1) + `CareForm`/`SegmentForm`/`PermissionMatrix`/`ScopeSelect`;
  **bắt buộc** BR-20 (`critical label` ở `settings/staff`).
- Mọi hàng: giữ BR-03 (URL/API/`pageSize`), BR-21 (`FormField`), BR-22 (i18n), BR-23 (token), BR-24 (3 trạng thái).
- **Câu mở đã chốt bởi `D-371`:** Q1 hoãn Drawer `<1024` sang `WP-51` (không chặn 11 màn); Q2 giữ `TreeBuilder` editor đệ quy
  (áp cho route 8); Q3 giữ 30/50/200 qua `pageSize`+`pageSizeOptions` (áp cho route 4/6/9 + templates/batches không phân trang);
  Q4 `AlertDialog` không `loading`; Q5 0 gói. Không còn câu nào chờ `decider` trước `U48-2`.

---

*Hết đặc tả `UI-48` (N161). 0 tệp code đổi; việc ngoài phạm vi (nếu có) ghi tại [`docs/inbox/UI-48-ngoai-pham-vi.md`](../inbox/UI-48-ngoai-pham-vi.md).*




# UI-44b — Danh mục thành phần UI toàn hệ thống (rà soát 29/11/2026)

> **Mục đích:** một danh sách **đầy đủ** thành phần UI mà Web Admin eCommerce cần, đối chiếu với những gì chuỗi `ui-1` đã dựng (`WP-44`)
> và đã lên lịch (`WP-45`…`WP-50`). Phần **thiếu** được đưa vào hàng `U44-k1`/`U44-k2` (T1) hoặc gộp vào hàng đặc tả/dựng của WP có sẵn (T2/T3).
> Người yêu cầu: chủ dự án (29/11/2026, sau `U44-n` — [biên bản](../bien-ban-duyet-ui-1-primitive-2026-11-29.md)).
> Nguồn rà soát: [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §3.3 (bản đồ component Nhanh), §4.1 (menu 11 nhóm), §5 (18 màn P0 + P1/P2), §6 (4 màn khó) ·
> [`00-kiem-ke.md`](00-kiem-ke.md) §4 (P-01…P-15) và §6 (A-01…A-22) · 52 tài liệu feature trong `docs/features/` (21 nhóm) ·
> [`bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md) §4.

## §1. Bảng phủ

Trạng thái: **✅ có** (đã dựng `WP-44`) · **🗓 lịch** (đã có trong nội dung hàng) · **➕ thêm** (thiếu — hàng ghi ở cột cuối).

### 1.1 T1 Primitive

| Thành phần | Dùng ở (ví dụ) | Trạng thái | Hàng |
|---|---|---|---|
| Button, IconButton, Input, Textarea, Select, Combobox, Checkbox, Radio, Switch, Label/FormField, Badge, Avatar, Separator, Skeleton, Spinner, Tabs, Tooltip, Popover, DropdownMenu, Dialog, AlertDialog, Drawer, Toast, DatePicker (24) | mọi màn | ✅ | `U44-2`, `U44-3` (+ vá `U44-v2`) |
| **Table** (bảng ngữ nghĩa: `thead`/`tbody`/`tfoot`, căn phải số, dòng hover/chọn, sticky header) — nền cho DataTable | P-01 (16 nơi); `00` §4 ghi "primitive `Table` (WP-44)" nhưng **không** có trong 24 primitive | ➕ | `U44-k1`/`k2` |
| **Card** (khung thẻ: header/body/footer, viền + `--shadow-sm`) | chi tiết đơn/phiếu (P-12), KPI (P-11), form 2 cột (`04` §6.2) | ➕ | `U44-k1`/`k2` |
| **Alert / Banner** (inline: info/success/warning/danger, có nút) | cảnh báo tồn (dashboard), lỗi kết nối sàn (`chn-001`), trạng thái HĐĐT (`einv-002`), A-10 (`role=alert`) | ➕ | `U44-k1`/`k2` |
| **Breadcrumb** | PageHeader mọi màn chi tiết/sửa | ➕ | `U44-k1`/`k2` |
| **Progress** (thanh + vòng, có `aria-valuenow`) | nhập Excel (`rec-003`), đồng bộ tồn kênh (`chn-004`), tải ảnh (`cat-003`) | ➕ | `U44-k1`/`k2` |
| **Accordion / Collapsible** | form sản phẩm 9 section theo Type (`04` §6.2), FilterPanel nâng cao, nhóm menu | ➕ | `U44-k1`/`k2` |
| **ToggleGroup / SegmentedControl** | chế độ quét mã 3 kiểu (POS), Nhập/Xuất phiếu kho, 7/30 ngày (dashboard), xem lưới/danh sách | ➕ | `U44-k1`/`k2` |
| **Kbd** (hiển thị phím tắt) | POS F1–F10, Ctrl+K, hướng dẫn phím tắt (A-15) | ➕ | `U44-k1`/`k2` |
| **Steps** (chỉ báo bước, ngang/dọc) | ký 2 bước (`sign-001`), kết nối sàn OAuth (`chn-001`), phát hành/điều chỉnh HĐĐT (`einv-001/003`), nhập Excel | ➕ | `U44-k1`/`k2` |
| **DescriptionList** (cặp nhãn–giá trị, 1/2 cột) | chi tiết đơn/khách/phiếu/vận đơn | ➕ | `U44-k1`/`k2` |
| **Rating** (sao, chỉ đọc + chọn) | chưa có màn tiêu thụ — nợ, người quyết `U44-vn` (`D-357`) | ➕ | `U44-k1`/`k2` |
| **Link** (kiểu `--link-text` AA, `asChild` cho `next/link`) | ID/mã trong bảng, breadcrumb | ➕ | `U44-k1`/`k2` |

### 1.2 T2 Pattern

| Thành phần | Dùng ở | Trạng thái | Hàng |
|---|---|---|---|
| DataTable (sort, chọn dòng, ẩn/hiện + nhớ cột, cột cố định, dòng tổng, mật độ, virtual ≥ 200, 3 trạng thái), Pagination 20/50/100, FilterBar + Lưu bộ lọc, PageHeader + PageTabs có badge, BulkActionBar, ColumnChooser | DS SP/đơn/phiếu/KH… | 🗓 | `U45-1`, `U45-2` |
| **DataTable chế độ `grouped`** (header nhóm + dòng con, A-16) | DS đơn hàng nhóm theo ngày (`04` §3.3) | ➕ | gộp `U45-1`/`U45-2b` |
| **EditableGrid / LineItems** (bảng dòng sửa trực tiếp: thêm/xoá dòng, ô SL/giá/CK có nhãn A-04/A-05, dòng tổng, phím Enter/Tab) | phiếu kho (`BillForm`), kiểm kho, giỏ POS, repeater ĐVT, thành phần combo, danh sách IMEI/lô | ➕ | gộp `U45-1`/`U45-2b` |
| **DetailLayout** (main 2/3 + rail 320px sticky) | P-12: chi tiết đơn/phiếu, form phiếu | ➕ (P-12 ghi WP-45 nhưng hàng không ghi) | gộp `U45-1`/`U45-2b` |
| **StatCard / KPI** (số tabular, so sánh kỳ, sparkline tuỳ chọn, bấm được) | P-11: dashboard, báo cáo | ➕ (P-11 ghi WP-45) | gộp `U45-1`/`U45-2b` |
| **ExportButton** (CSV BOM `;` / Excel) | P-08, `acc-001` | ➕ (P-08 ghi WP-45) | gộp `U45-1`/`U45-2b` |
| **Timeline / ActivityLog** | lịch trình đơn (`sal-003`), trạng thái vận đơn (`shp-002`), lịch sử sửa SP, hàng đợi thông báo (A-01), audit | ➕ | gộp `U45-1`/`U45-2b` |
| **TreeView / TreeSelect** (bàn phím mũi tên, mở/gập, chọn 1/nhiều) | cây danh mục (`cat-002`), cây điều kiện KM (`pro-002`, thay khung của `TreeBuilder`), phạm vi kho | ➕ | gộp `U45-1`/`U45-2b` |
| FormField, **Form**, **FormItem** (bọc FormField), **FormErrorSummary**, **applyFieldErrors**, MoneyInput, QuantityInput, BarcodeInput, PhoneInput, DateRange, SelectAsync, EmptyState, ErrorState, Skeleton theo trang, ConfirmDialog, ApiError → Toast | mọi form | 🗓 | `U46-1`, `U46-2` |
| **FileUpload / Dropzone + ImageGallery** (xem trước, đổi thứ tự bằng nút/phím, ảnh đại diện, lỗi cỡ/định dạng) | ảnh SP/biến thể (`cat-003`), chứng từ đính kèm | ➕ | gộp `U46-1`/`U46-2b` |
| **ImportWizard** (tải tệp → ghép cột → xem trước + lỗi từng dòng → xác nhận → kết quả) | đối soát COD Excel (`rec-003`), nhập SP/IMEI, mã địa chỉ (`addr-002`) | ➕ | gộp `U46-1`/`U46-2b` |
| **Wizard** (form nhiều bước dùng Steps, giữ dữ liệu giữa bước) | kết nối sàn (`chn-001`), ký 2 bước (`sign-001`), phát hành HĐĐT | ➕ | gộp `U46-1`/`U46-2b` |
| **CascadeSelect** (khung chọn phân cấp; dữ liệu qua props/hàm nạp — **không** gọi API trong gói) | địa chỉ 2 cấp Tỉnh → Phường/Xã (`addr-001/003/004`), danh mục | ➕ | gộp `U46-1`/`U46-2b` |
| **TemplateEditor** (soạn mẫu có biến `{{…}}`, chèn biến, xem trước) — thư viện soạn thảo **chỉ** khi có `D-xx` | mẫu thông báo (`not-001`, `TemplateVersionEditor`), mẫu in (`04` §5 #18) | ➕ | gộp `U46-1`/`U46-2b` |
| AppShell (Topbar, BusinessSwitcher, CommandPalette, menu người dùng, Sidebar 2 cấp) | toàn app | 🗓 | `U47-1`, `U47-2` |
| **PermissionGate** (`<Can>`; ẩn thay vì báo lỗi) + skip-link (A-18) | P-14 (7 nơi) | ➕ (P-14 ghi WP-47) | gộp `U47-1` |
| Chart StackedBar | dashboard, doanh thu | 🗓 | `U49-1`, `U49-3` |
| **LineChart, Donut/thanh tỉ lệ, Sparkline** + bảng thay thế a11y (A-17) | doanh thu/lãi gộp (`rep-002`), tồn kho + hiệu suất kênh (`rep-003`), KPI | ➕ | gộp `U49-1`/`U49-3` |
| **PrintPreview + PrintTemplate + Barcode/QR** (mã vạch tem SP, QR chuyển khoản trên hoá đơn) — thư viện mã vạch/QR **chỉ** khi có `D-xx` | in phiếu/hoá đơn/vận đơn (`04` §3.3, §6.3) | ➕ | gộp `U49-1`/`U49-3` |

### 1.3 Mẫu trang (Templates — story `Templates/*`, ghép T1 + T2, dữ liệu giả)

| Mẫu | Ghép từ | Hàng |
|---|---|---|
| `Templates/CRUD/DanhSach` | PageHeader + PageTabs + FilterBar + DataTable + BulkActionBar + Pagination; 20/1000 dòng; tải/rỗng/lỗi | `U45-2b` |
| `Templates/ChiTiet` | PageHeader + tab động theo trạng thái + DetailLayout + DescriptionList + Timeline | `U45-2b` |
| `Templates/Dashboard`, `Templates/BaoCao` | StatCard + Chart + DataTable + ExportButton + DateRange | `U49-3` |
| `Templates/CRUD/Tao`, `Templates/CRUD/Sua` | Card + FormField + Accordion section + EditableGrid + thanh lưu cố định + chống bấm lặp + lỗi từng trường | `U46-2b` |
| `Templates/CRUD/Xoa` | AlertDialog (gõ tên để xác nhận, `04` §6.1) + Toast | `U46-2b` |
| `Templates/NhapExcel`, `Templates/CaiDat` | ImportWizard; trang cài đặt nhiều mục (menu trái + Card) | `U46-2b` |
| `Templates/POS` | khung toàn màn: tab hoá đơn + tìm/quét + EditableGrid giỏ + rail thanh toán + Kbd | `U50-1` (đặc tả), `U50-3` |

## §2. Ràng buộc

- **Thư viện:** 12 primitive `➕` ở §1.1 dựng trên gói `radix-ui 1.8.1` đã ghim (Accordion, Collapsible, Progress, ToggleGroup có sẵn) ⇒ dự kiến **0** gói mới;
  TemplateEditor, Barcode/QR, (tuỳ chọn) kéo thả ảnh **phải** có `D-xx` ghim bản ở hàng đặc tả tương ứng — không có thì dựng bản không thư viện (textarea + chèn biến; đổi thứ tự bằng nút).
- **Ranh giới tầng** (`01` §3): gói `packages/ui` 0 chuỗi nghiệp vụ, 0 gọi API — CascadeSelect/SelectAsync/ImportWizard nhận dữ liệu và hàm qua props.
- **Cỡ PR:** hàng dựng vượt ~600 dòng (trừ story/test) ⇒ ORCH tách hàng `…b`, không dồn.
- **Ngoài phạm vi:** storefront (`web-002`, `web-003` — app khác), dữ liệu 180 mục menu (`WP-47`), nội dung màn nghiệp vụ (`WP-47`…`WP-50`).

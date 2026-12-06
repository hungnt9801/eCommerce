# Biên bản duyệt chuỗi `ui-1` — `U44-n` · xem trước primitive (WP-44)

| | |
|---|---|
| **Hình thức** | **CẦN SỬA** — chủ dự án xem Storybook `http://localhost:6006/` (nhánh `tich-hop/ui`, sau `U44-5`/N137), 29/11/2026. Nhận xét: primitive "khá đơn điệu", cần nhìn **chuyên nghiệp hơn**. ⇒ ORCH thêm hàng vá `U44-v1…U44-vn` **trước** `U45-1` (`bang-phien-ui-1.md` §4). |
| **Phạm vi** | `packages/ui` (token T0 + 24 primitive T1 + Storybook) và lớp `.nh-*` của `apps/admin-web` **chỉ** ở mức token (không chuyển màn, không đổi `data-testid`/URL/API). |
| **Giữ nguyên** | Hướng **giống Nhanh.vn** (`D-327`): topbar tối, nút chính **xanh lá**, link/tab **xanh dương**, chữ thân 14px, mật độ 52/40 · 36/32px, theme tối, i18n. Không đổi thư viện nền (Radix + cva, `D-348`). |
| **Tham khảo** | Nhanh.vn admin (số đo `docs/nhanh/01` §2.1) · `D:\Projects\VNVC\TiemChung\genie` (thang chữ `body-1…4`, thang màu 50/80/90/100) · mẫu shadcn/ui blocks (`dashboard-01`, `sidebar-07`) cho `WP-45`/`WP-47` · Shopify Polaris (chỉ tham khảo **cách bố cục** danh sách/bộ lọc/badge; **không** cài) · Untitled UI (thẩm mỹ badge/input; **không** chép mã — nền React Aria khác Radix). |

## 1. Danh sách cần sửa

| # | Mức | Việc | Tiêu chí đạt (máy kiểm được) |
|---|---|---|---|
| S1 | **P1** | **Storybook hiển thị Times New Roman.** `tokens.css` khai `--font: var(--font-inter), "Inter", …`; `--font-inter` chỉ có khi `next/font` chạy (`apps/admin-web/app/layout.tsx`) ⇒ trong Storybook biến rỗng, cả khai báo mất hiệu lực (đo 29/11: `getComputedStyle(body).fontFamily = "Times New Roman"`, `--font` = rỗng). Sửa: `var(--font-inter, "Inter")`; Storybook tự nạp Inter (gói tự host, ghim bản — `D-xx`); `preview.tsx` đặt nền `body` (`font-family: var(--font)`, `font-size: var(--font-size-base)`, `color: var(--text)`, `background: var(--surface)`). | Playwright trên **mọi** story: `fontFamily` của `body` và `.ui-btn` bắt đầu bằng `Inter` (sáng + tối). App: 0 px đổi vì `--font-inter` đã có. |
| S2 | P2 | **Chốt `D-344` Q1 (nút chính AA)** — chọn **(b)**: nền `--action-primary` = `#047857` (5.48 trên trắng), hover/active một bậc đậm hơn; vẫn xanh lá Nhanh. | `pnpm --filter @ecommerce/ui contrast` đạt AA cho cặp nút chính **cả sáng** (hết nợ E1). |
| S3 | P2 | **Thống nhất màu trung tính về một họ (slate)** + **tầng nổi**: nền app sáng hơn (~`#F5F7FA`), viền mặc định ~`#E2E8F0`, viền đậm ≥ 3:1; thêm token ngữ nghĩa `--surface-card`, `--border-card`, dùng `--shadow-sm` cho thẻ. Hex mới **chỉ** trong khối `@primitive` (BR-01). | `tokens.test.ts` xanh; grep hex ngoài khối = 0; tương phản chữ muted ≥ 4.5 trên nền app mới. |
| S4 | P2 | **Badge**: thêm viền 1px cùng tông (token `--<tông>-border-soft`), biến thể có chấm trạng thái, cao 20/22px, chữ 12px/500. **Button**: hỗ trợ icon đầu/cuối 16px (slot `iconStart`/`iconEnd`), khoảng cách 6px; ghost/secondary hover rõ hơn. **Input/Select/Combobox**: hover viền đậm, focus = viền `--focus-ring-color` + vòng 3px. | Story `AllStates` có biến thể mới; test Vitest cho prop mới; axe 0 vi phạm sáng/tối. |
| S5 | P3 | **Chữ số & tiêu đề**: token/utility `tabular-nums` cho tiền, số lượng, mã; tiêu đề trang 600 + `letter-spacing: -0.01em`; thang chữ giữ nguyên cỡ (BR-06). | `Tokens.stories.tsx` có mục chữ số; cột tiền trong story S6 căn phải, `font-variant-numeric: tabular-nums`. |
| S6 | P2 | **Story "Mẫu màn"** (`Showcase/DanhSachDonHang`, `Showcase/FormPhieu`, `Showcase/HopThoai`) ghép **chỉ** primitive + token (chưa có pattern T2): tiêu đề trang + tab có số đếm + ô tìm/bộ lọc + bảng HTML có badge trạng thái + phân trang tĩnh; dữ liệu giả, chuỗi trong story (gói vẫn 0 chuỗi hiển thị trong `src/primitives`). Mục đích: duyệt **tổng thể**, làm mốc thẩm mỹ cho `WP-45`. | Story render sáng/tối/compact; axe 0 vi phạm; ảnh story mới thêm vào bộ so ảnh. |
| S7 | P2 | **Nền canvas Storybook**: story đơn lẻ trên `--surface` (trắng) có khung thẻ; `AllStates` giữ nền `--surface-app` để thấy tương phản. | So ảnh story: khác biệt nằm trong danh sách §2. |

## 2. Ảnh dự kiến đổi (căn cứ cho `qa` ở `U44-v3`)

- **Story** (42 PNG của `U44-4`): **tất cả đổi** (S1 font, S3 nền/viền, S4) ⇒ chụp lại làm ảnh chuẩn mới; thêm ảnh S6.
- **Route `apps/admin-web`**: S2 (`--action-primary` dùng ở `.nh-btn--primary`, `globals.css:44-50`) và S3 (`--border`, `--surface-app`, `--surface-row-hover` dùng ở `globals.css:32-100`) **làm đổi ảnh route** ở cả sáng/tối. **Chấp nhận** — chủ dự án muốn toàn app đồng bộ sớm hơn `WP-51`. `ux` phải liệt kê từng route đổi + lý do ở `U44-v1`; mọi khác biệt ngoài danh sách ⇒ **đỏ**. Nếu `ux`/`arch` thấy rủi ro lớn, đường lùi: giữ alias legacy (`--bg-app`, `--border` cũ) literal cho `.nh-*`, chỉ primitive dùng token mới ⇒ ghi `D-xx`, **không** cần hỏi lại người.

## 3. Ngoài phạm vi (để WP sau, không làm ở hàng vá)

DataTable/FilterBar/Pagination thật (`WP-45`), form kit (`WP-46`), shell Topbar/Sidebar/CommandPalette (`WP-47`), chuyển màn. Không thêm thư viện UI
mới ngoài gói font (S1).

## 4. Ký

| # | Hàng | Kết luận | Người ký | Ngày |
|---|---|---|---|---|
| 1 | `U44-n` | Cần sửa S1–S7 ⇒ hàng vá `U44-v1…U44-vn`; Q1 `D-344` = (b) | | 29/11/2026 |

> ✍️ **Chủ dự án điền tên vào cột "Người ký"** rồi mới commit. Sau hàng vá có lượt xem lại `U44-vn` (~10 phút) trước `U45-1`.

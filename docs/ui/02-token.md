# UI-42 — Token v2: tầng gốc → ngữ nghĩa, thang chữ, mật độ, theme tối

- **Mã:** `UI-42` · **Trạng thái:** `Draft`
- **Ngày:** 29/11/2026 · **Người soạn:** vai `ux` (phiên N125, nhánh `feat/ui-wp42-token`, hàng `U42-1`, chuỗi `ui-1`)
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`, người chốt 28/11/2026) · `D-329` (bảng gói + `AQ3/AQ8/AQ9`, DEC 28/11/2026) ·
  **`D-344`** (TẠM CHỐT N125: chốt `Q1–Q5` + 2 mục P2 docrev; xác nhận `AQ3/AQ8/AQ9`) ·
  số đo Nhanh [01-khao-sat-nhanh-vn.md](../nhanh/01-khao-sat-nhanh-vn.md) §2.1–§2.2 · stack [04-web-admin-nextjs.md](../nhanh/04-web-admin-nextjs.md) §3 ·
  kiến trúc [01-kien-truc-ui.md](01-kien-truc-ui.md) §3 §6 §7 §12 · kiểm kê [00-kiem-ke.md](00-kiem-ke.md) §5 (M-09/M-13/M-14/M-15/M-16/M-17/M-18) §6 (A-14) ·
  token dang chạy `apps/admin-web/app/globals.css:9-30` · chỗ đặt token `packages/ui/src/tokens/{tokens,theme}.css` (đang rỗng, `D-330` (G)).
- **Phạm vi dùng:** đặc tả T0 (token) cho `WP-42`; `ds` dựng ở `U42-2`; `qa` so ảnh ở `U42-3`; `ops` dựng cổng ở `U42-4`.
- ⚠️ **Đặc tả, không phải mã.** Phiên N125 **0 tệp code đổi**: mọi giá trị CSS dưới đây là **hợp đồng** để `ds` viết vào
  `packages/ui/src/tokens/tokens.css` (gốc + ngữ nghĩa + mật độ) và `packages/ui/src/tokens/theme.css` (`[data-theme="dark"]`) ở `U42-2`.
  Bản ghim Storybook/addon **không** do tệp này chốt — `D-329` đã TẠM CHỐT, `U42-2` xác minh `npm view` (xem §8).
- 🔒 **Theme tối CHỈ áp `packages/ui` (P2-#1, `D-344`).** `.nh-*` là **light-only** tới `WP-51`; **KHÔNG** bật `data-theme="dark"` app-wide trên `<html>`
  của `apps/admin-web` trước `WP-51` — `ThemeProvider` dựng ở `U42-2` nhưng **cờ tối MẶC ĐỊNH TẮT** (app luôn phát `light`). Lý do + lệnh kiểm: **§4.2**; `ds` đọc mục này trước khi dựng.
- **Neo số đo:** theme **sáng** phải **0 pixel khác** so với `globals.css` hiện tại, **trừ** 3 route bị vá `--brand`/`--surface`/`--surface-alt`
  (M-15, `D-329` `AQ3`) liệt kê ở §7. Theme tối & mật độ compact là **trạng thái mới** (§3.10, §3.11), **không** nằm trong 27 ảnh sáng.

Cách đọc: mọi `file:dòng` đã được `Read`/`gitnexus context` trên cây làm việc ngày 29/11/2026. Tỉ lệ tương phản ở §3.10 và §2
đã **tính bằng công thức WCAG 2.1** (`(L1+0.05)/(L2+0.05)`, `L = 0.2126·r + 0.7152·g + 0.0722·b`, kênh tuyến tính hoá) trong phiên N125;
số **chưa đo** được ghi rõ là "chưa đo", không suy đoán.

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Chuyển `apps/admin-web/app/globals.css:9-30` thành **hai tầng token** đặt trong `packages/ui/src/tokens/`:
   **tầng gốc (primitive)** giữ đúng palette Nhanh (hex khai **một lần**) và **tầng ngữ nghĩa** tham chiếu primitive.
2. Bổ sung các token **thiếu/sai** đang gây lệch thật: `--brand`/`--surface`/`--surface-alt` (M-15), `--radius-sm`/`--primary-active`/
   `--success-active`/`--table-cell-py`/`--table-cell-px` (M-13, M-14).
3. Thêm **thang chữ** Inter 14px, **khoảng cách 4px**, **bo góc**, **bóng**, **z-index**, **chuyển động**.
4. Thêm **theme tối** `[data-theme="dark"]` (M-18) với **bảng ánh xạ từng token ngữ nghĩa** + **tỉ lệ tương phản AA đã tính**.
   Theme tối **chỉ** áp cho `packages/ui` (`D-344` P2-#1) — app `apps/admin-web` vẫn phát **sáng** tới `WP-51` (lý do + kiểm: §4.2).
5. Thêm **mật độ** `[data-density="comfortable|compact"]` (M-17): dòng bảng 52/40px, input 36/32px; **ô bảng giữ 8px/20px** (`AQ9`).
6. Bảo đảm `.nh-*` cũ được viết lại **trên token** mà **không đổi giá trị**, để theme sáng **0 pixel** (trừ 3 route M-15 ở §7).

### 1.2 Trong phạm vi

- Nội dung hai tệp token CSS (gốc + ngữ nghĩa + theme tối + mật độ), cách đặt tên, ánh xạ, số đo, ràng buộc hành vi, danh sách ảnh dự kiến đổi.
- Đối chiếu từng giá trị với palette Nhanh `01` §2.1 và với token đang chạy `globals.css:9-30`.

### 1.3 Ngoài phạm vi

- Không viết code, không cài gói, không đổi `pnpm-lock.yaml`, không sửa `globals.css`/`layout.tsx`/Next config (việc của `ds` ở `U42-2`).
- Không đặc tả primitive/pattern (thuộc `04-primitive.md`, `05-datatable.md`… của `WP-44`+); không đặc tả `ThemeProvider` server-side (cơ chế ở §6 `01`, dựng ở `U42-2`).
- Không chốt bản ghim Storybook/addon (đã `D-329`); không bật ESLint mức `error` (WP-51).
- Không định dạng tiền/số/ngày (thuộc `WP-43`, `nextjs-admin-rules` U2–U3).

### 1.4 Tiêu chí chấp nhận (BR)

- **BR-01** **Hex khai một lần.** Mọi giá trị màu dạng hex nằm **duy nhất** trong khối primitive của `tokens.css`, đánh dấu
  `/* @primitive:begin */` … `/* @primitive:end */` (§3.2); tầng ngữ nghĩa và `theme.css` **chỉ** dùng `var(--nh-*)` (hoặc alias `var(--…)`).
  Tập hex trong khối primitive **không trùng**. Kiểm bằng **2 lệnh chạy được** (Git Bash, kỳ vọng in `0`):
  ```bash
  # (1) tầng ngữ nghĩa = mọi dòng SAU marker @primitive:end trong tokens.css → kỳ vọng 0
  awk '/@primitive:end/{f=1} f' packages/ui/src/tokens/tokens.css | grep -E '#[0-9a-fA-F]{3,8}' | wc -l
  # (2) theme.css (chỉ [data-theme="dark"], không được có hex) → kỳ vọng 0
  grep -E '#[0-9a-fA-F]{3,8}' packages/ui/src/tokens/theme.css | wc -l
  ```
  (`grep` exit 1 khi 0 khớp — đúng kỳ vọng; `wc -l` in `0` và exit 0 nên cổng `U42-4` bọc được trực tiếp, không cần `|| true`.)
- **BR-02** **Đủ 6 nhóm ngữ nghĩa.** Tầng ngữ nghĩa có đủ nhóm **hành động** (primary/hover/active/disabled/secondary/danger), **link**,
  **bề mặt** (surface/app/subtle/overlay/sidebar/topbar/row-hover), **chữ** (text/muted/muted-strong/inverse/disabled), **viền** (border/border-strong/focus),
  **trạng thái** (success/warning/danger/info/primary + nền `-soft` + chữ `-on-soft`). Mỗi nhóm ≥ số token liệt kê ở §3.3.
- **BR-03** **Tương thích `.nh-*`.** **20 token legacy** đang chạy (`--primary`, `--primary-hover`, `--success`, `--success-hover`, `--secondary`, `--info`,
  `--warning`, `--danger`, `--bg-app`, `--bg-surface`, `--bg-subtle`, `--text`, `--text-muted`, `--border`, `--sidebar-bg`, `--sidebar-text`, `--topbar-bg`,
  `--topbar-text`, `--radius`, `--font`) giữ **giá trị literal y hệt** bảng §2; cộng body `font-size:14px` ⇒ theme sáng **0 pixel** trên mọi route ngoài §7.
  (`--primary-active`/`--success-active` **không** thuộc nhóm này — là M-14 **mới**, xem §3.3.)
- **BR-04** **M-15 được vá.** `--brand = #0C83FF`, `--surface = #FFFFFF`, `--surface-alt = #F3F4F6` được **khai** (không còn `var()` trỏ hư) ⇒ **9 điểm**
  (7 `--brand` + 1 `--surface` + 1 `--surface-alt`) `var(--brand)`/`var(--surface)`/`var(--surface-alt)` (`customer/list:126`, `customer/[id]:108,289,356`,
  `CareForm:109`, `SegmentForm:132`, `StaffForm:131`, `PermissionMatrix:94`, `PermissionMatrix:111`) hiện đúng màu; chỉ 3 route §7 đổi ảnh.
- **BR-05** **M-13/M-14 được vá.** `--radius-sm:6px`, `--primary-active`, `--success-active`, `--table-cell-py`, `--table-cell-px` được khai; vì chưa nơi nào
  tiêu thụ ⇒ **0 pixel**.
- **BR-06** **Thang chữ.** Inter gốc **14px**; dải `11/12/13/14/16/18/20/24/26`; line-height `16/20/24/28`; weight `400/500/600/700`. Ô bảng 14px/400,
  nhãn cột 13px/600 màu `--text` (khớp `04` §3.2).
- **BR-07** **Khoảng cách 4px.** Mọi bước `--space-*` là bội số 4 (`0/4/8/12/16/20/24/32/40/48`); 0 bước lẻ px.
- **BR-08** **Theme tối đạt AA.** Mọi cặp **chữ trên nền** ở §3.10 đạt ≥ 4.5:1; **thành phần UI** (focus ring, `--border-strong`) ≥ 3:1; tối **0 ngoại lệ**.
  Kiểm bằng script (cùng công thức ở đầu tệp) trên bảng §3.10.
- **BR-09** **Mật độ.** `[data-density="compact"]` **chỉ** đổi `--row-h` 52→40px và `--control-h` 36→32px. `--table-cell-py/px` (8/20), `--table-header-h` 36px,
  thang chữ **không đổi** (`AQ9`). Mặc định `comfortable` phải **0 pixel**.
- **BR-10** **Chuyển động.** Có `--motion-fast/base/slow` + `--ease-*`; có `@media (prefers-reduced-motion: reduce)` đặt thời lượng về `0.01ms`/tắt transition.
- **BR-11** **z-index.** Thang tăng nghiêm: `base(0) < sticky(100) < dropdown(1000) < overlay(1100) < dialog(1200) < toast(1300)`.
- **BR-12** **Focus ring một nguồn (A-14).** `--focus-ring-color` + `--focus-ring` là nguồn duy nhất; mọi `:focus-visible` (nút, input, tab, dialog) dùng chúng;
  input **không** còn ring rời `rgb(12 131 255/.12)` hardcode ngoài tệp token.
- **BR-13** **Không phụ thuộc JS.** Token là CSS thuần, **0 KB JS**; theme/density áp bằng thuộc tính `data-theme`/`data-density` trên `<html>` do
  `ThemeProvider` server-side (`U42-2`) đặt sẵn — trang không cần JS để đúng màu/độ dày.
- **BR-14** **Ảnh.** Theme sáng **0 px khác** ngoài đúng 3 route ở §7. Theme tối & compact chỉ có trong story, **không** tính vào 27 ảnh sáng.
- **BR-15** **Cấm hex trong component.** Từ `WP-44`: component `packages/ui/src/**` ngoài `src/tokens/` **0** hex/rgb; `apps/admin-web` chuyển về token khi chuyển màn.
  (Từ `WP-51` kiểm bằng ESLint mức lỗi; trước đó bằng 2 lệnh grep tạm `01` §5.3.)
- **BR-16** **Bóng/z-index/chuyển động có token.** `--shadow-sm/md/overlay`, `--z-*`, `--motion-*` được khai và dùng ở primitive/pattern (không rải giá trị thô).
- **BR-17** **Theme tối chỉ áp `packages/ui` (P2-#1, `D-344`).** `apps/admin-web` có **0** tệp đặt `data-theme="dark"`; `ThemeProvider` (`U42-2`) đọc cookie
  `nh-theme`/`nh-density` nhưng **hằng số mặc định `light`** (app luôn phát sáng tới `WP-51`). Kiểm: `grep -REn 'data-theme="dark"' apps/admin-web --include='*.ts' --include='*.tsx'`
  = **0 dòng**; negative control: đặt `<html data-theme="dark">` app-wide (hoặc `ThemeProvider` mặc định `dark`) ⇒ lệnh > 0 **và** `a11y` đo ra 1.92/2.54/1.15 ⇒ **đỏ** (§4.2).

Số BR: **17** (`BR-01`…`BR-17`).

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện tại ↔ đề xuất v2

Nguồn Nhanh: `01` §2.1 (`--primary:#0C83FF`, `--success:#059669`…) và `04` §3 (design system có thêm `--primary-active`, `--success-active`,
`--radius-sm:6px`, `--table-cell-py:12px`, `--table-cell-px:20px`). Hiện tại: `apps/admin-web/app/globals.css:9-30`.

| Hạng mục | Nhanh (`01` §2.1 / `04` §3) | Hiện tại (`globals.css`) | Đề xuất v2 (ngữ nghĩa) | Xử lý |
|---|---|---|---|---|
| Xanh dương `--primary` | `#0C83FF` | `--primary:#0c83ff` | `--primary = var(--nh-blue-500)` = `#0C83FF` | 0 đổi (M-12) |
| `--primary-hover` | `#0B76E6` | `--primary-hover:#0b76e6` | `var(--nh-blue-600)` | 0 đổi |
| `--primary-active` | `#0A6FD9` | **thiếu** | `var(--nh-blue-700)` | **M-14** (chưa tiêu thụ ⇒ 0 px) |
| Nút chính `--success` | `#059669` | `--success:#059669` | `--action-primary = var(--nh-green-600)`; `--success` = alias | 0 đổi (M-11) |
| `--success-hover` | `#05875F` | `--success-hover:#05875f` | `var(--nh-green-700)` | 0 đổi |
| `--success-active` | `#048059` | **thiếu** | `var(--nh-green-800)` | **M-14** (0 px) |
| `--secondary` | `#247297` | `--secondary:#247297` | `var(--nh-teal-700)` | 0 đổi |
| `--info` | `#049AAD` | `--info:#049aad` | `var(--nh-cyan-600)` | 0 đổi |
| `--warning` | `#F58646` | `--warning:#f58646` | `var(--nh-orange-500)` | 0 đổi |
| `--danger` | `#EF4444` | `--danger:#ef4444` | `var(--nh-red-500)` | 0 đổi (`--action-danger` dùng `#B91C1C` cho nền đặc — xem E5) |
| `--light` / nền nhạt | `#F3F4F6` | `--bg-subtle:#f3f4f6`, `--sidebar-bg:#f3f4f6` | `--surface-alt = var(--nh-gray-100)`; alias `--bg-subtle`, `--sidebar-bg` | 0 đổi |
| `--dark` / topbar | `#252B36` | `--topbar-bg:#252b36`, `--sidebar-text:#252b36` | `--surface-topbar = var(--nh-gray-800)`; alias | 0 đổi (M-02) |
| `--body-bg` | `#E2E6ED` | `--bg-app:#e2e6ed` | `--surface-app = var(--nh-gray-200)` | 0 đổi (M-01) |
| `--text-color` | `#1F2937` | `--text:#1f2937` | `var(--nh-gray-900)` | 0 đổi (M-06) |
| `--text-muted` | (Nhanh dùng `--text-color`; chữ mờ) | `--text-muted:#6b7280` | `var(--nh-gray-500)`; thêm `--text-muted-strong:#4B5563` cho AA | giữ giá trị; thêm biến thể |
| `--border-color` | `#dee2e6` | `--border:#dee2e6` | `var(--nh-gray-300)`; thêm `--border-strong:#8A9099` | giữ; thêm biến thể |
| Bo góc | `--dialog-inner-border-radius:.5rem` = 8px; `--radius-sm:6px` | `--radius:8px`; **thiếu `--radius-sm`** | `--radius:8px`, `--radius-sm:6px`, `--radius-full` | **M-13** (0 px) |
| Ô bảng | `--table-cell-padding-y:.75rem` = **12px**, `-x:1.25rem` = 20px | `padding:8px 20px` (`:110`) | `--table-cell-py:8px`, `--table-cell-px:20px` | **M-09** — giữ **8px** theo `AQ9`; cố ý khác Nhanh (xem dưới) |
| Cao dòng bảng | 48–56px (`04` §3.1) | `height:52px` (`:109`) | `--row-h:52px` (comfortable) / `40px` (compact) | 0 đổi; thêm compact |
| Cao ô nhập / nút | — (chưa đo) | `.nh-input`/`.nh-btn` `height:36px` (`:50,76`) | `--control-h:36px` / `32px` | 0 đổi; thêm compact |
| Font | Inter, body **14px** | `--font: Inter…`, `font-size:14px` (`:29,41`) | `--font` giữ; `--font-size-base:14px` | 0 đổi (M-06) |
| `--brand` | — | **dùng mà chưa khai** (`customer/list:126`…) | `--brand = var(--primary)` = `#0C83FF` | **M-15** (vá) |
| `--surface` | — | **dùng mà chưa khai** (`PermissionMatrix:94`) | `--surface = var(--nh-white)` | **M-15** (vá) |
| `--surface-alt` | — | **dùng mà chưa khai** (`PermissionMatrix:111`) | `--surface-alt = var(--nh-gray-100)` | **M-15** (vá) |
| Hex trong component | chỉ cho trong tệp token | ≥ 20 hex (M-16) | thay bằng token `-soft`/`-on-soft` (§3.3) | **M-16** (ánh xạ; WP-42 token, WP-44/51 thay) |
| Theme tối | cần (`D-327` ⑤) | **0 token** (M-18) | `[data-theme="dark"]` §3.10 | **M-18** (thêm mới) |
| Mật độ compact | kế hoạch `U42-1` | **chưa có** (M-17) | `[data-density="compact"]` §3.11 | **M-17** (thêm mới) |

**Chỗ cố ý khác Nhanh + lý do:**

1. **Ô bảng 8px, không 12px** (M-09): `AQ9=(b)` — `WP-42` cam kết "sáng 0 khác"; đổi 12px là quyết định thị giác của người (biên bản `U44-n`) + `D-xx`.
   `--table-cell-py` khai **8px** để giữ 0 pixel; khi có `D-xx` đổi 12px thì chỉ sửa **một dòng**.
2. **Thêm biến thể `-strong`/`-text`/`-aa`**: Nhanh dùng chính màu thương hiệu cho **chữ** (link `#0C83FF` trên trắng = 3.68:1; nút chính trắng trên `#059669` = 3.77:1),
   **dưới AA 4.5**. v2 **giữ** các màu gốc (0 pixel, đúng `D-327`) nhưng **khai thêm** token AA-compliant (`--link-text:#0A6FD9` 4.90:1,
   `--text-muted-strong:#4B5563`, `--border-strong`) để `WP-44`/`a11y` chuyển dùng mà không phải phá tệp token. Các ngoại lệ ghi ở §2.1.

### 2.1 Ngoại lệ AA của theme sáng (giữ màu thương hiệu Nhanh — `D-327`)

Đo bằng script WCAG (đầu tệp). **Không** phải token theme tối; đây là màu gốc Nhanh cố định. `WP-42` giữ nguyên (0 pixel) và **ghi nợ**;
`D-344` `Q1=(a)` chốt **giữ ở `WP-42`**; `U44-n` (a11y) quyết chuyển sang biến thể AA trước khi bật `axe` "0 vi phạm" trên primitive.

| # | Cặp (sáng) | Tỉ lệ | Ngưỡng | Đề xuất thay (đã tính) | Ghi chú |
|---|---|---|---|---|---|
| **E1** | chữ trắng trên nút chính `--action-primary` `#059669` | **3.77** | chữ 4.5 | (a) nền `#047857` ⇒ **5.48**; (b) chữ `#0F172A` trên `#059669` ⇒ 4.74 | `D-344` `Q1=(a)`: giữ (nợ AA); (b)/(c) **chuyển `U44-n`** |
| **E2** | `--text-muted` `#6B7280` trên `--surface-app` `#E2E6ED` | **3.86** | 4.5 | dùng `--text-muted-strong` `#4B5563` ⇒ **6.04** (trên `#F3F4F6` 6.87, trên trắng 7.56) | chữ phụ nên đặt trên card trắng (4.83:1) |
| **E3** | link `--link` `#0C83FF` trên trắng | **3.68** | 4.5 | dùng `--link-text` `#0A6FD9` ⇒ **4.90** (trên app 3.91) | `D-344` `Q2=(b)`: chữ link/ID dùng `--link-text`; `--link` chỉ gạch chân/accent không-chữ |
| **E4** | badge đếm: trắng trên `--badge-count-bg` `#0C83FF` | **3.68** | 4.5 | `--badge-count-bg-aa` `#0A6FD9` ⇒ **4.90** | đếm tab 11px = chữ thường |
| **E5** | nút huỷ đặc: trắng trên `--danger` `#EF4444` | **3.76** | 4.5 | `--action-danger` `#B91C1C` ⇒ **6.47** | `--danger` giữ cho chữ/viền, không cho nền đặc |

Số đo tham chiếu khác (sáng): `--text` `#1F2937`/trắng **14.68**, trên app **11.73**; topbar trắng/`#252B36` **14.21**; sidebar `#252B36`/`#F3F4F6` **12.92**;
`--success-soft` `#065F46`/`#ECFDF5` **7.29**; `--danger-soft` `#991B1B`/`#FEF2F2` **7.60**; `--warning-soft` `#92400E`/`#FFF7ED` **6.68**;
`--warning-soft-2` `#854D0E`/`#FEFCE8` **6.62**; `--info-soft` `#1E40AF`/`#EFF6FF` **8.01**; `--primary-soft` `#1E40AF`/`#E8F1FF` **7.67**;
`--border-strong` `#8A9099`/trắng **3.22** (UI ≥ 3); `--border` `#DEE2E6`/trắng **1.28** — **trang trí**, không phải chỉ báo duy nhất (xem §4).

---

## §3. Giải phẫu

### 3.1 Quy ước đặt tên & vị trí

- **kebab-case**, tiền tố theo tầng:
  - Tầng gốc: **`--nh-<nhóm>-<bậc>`** (`--nh-blue-500`, `--nh-slate-800`) — `<nhóm>` là tên màu (blue/green/teal/cyan/orange/amber/yellow/red/slate/gray), `<bậc>` là số.
  - Tầng ngữ nghĩa: **`--<nhóm>-<ý>`** (`--action-primary`, `--surface-app`, `--text-muted`, `--border-strong`, `--success-soft`).
  - Giữ **20 token legacy** nguyên tên để `.nh-*` và inline `style={{…}}` trong `apps/admin-web` không vỡ (BR-03).
- **Vị trí:** `packages/ui/src/tokens/tokens.css` = primitive + ngữ nghĩa sáng + mật độ + `@media (prefers-reduced-motion)`;
  `packages/ui/src/tokens/theme.css` = **chỉ** `[data-theme="dark"]` (ghi đè ngữ nghĩa). Xuất qua `@ecommerce/ui/tokens.css` / `@ecommerce/ui/theme.css`
  (`01` §4.3). Cấm đặt token ngoài `src/tokens/` (BR-15).

### 3.2 Tầng gốc (primitive) — hex khai **một lần** (BR-01)

```css
/* packages/ui/src/tokens/tokens.css — T0 PRIMITIVE (hex duy nhất ở đây) */
/* @primitive:begin */
:root {
  /* Blue — Nhanh --primary */
  --nh-blue-50:#EFF6FF; --nh-blue-100:#E8F1FF; --nh-blue-300:#93C5FD; --nh-blue-400:#60A5FA;
  --nh-blue-500:#0C83FF; --nh-blue-600:#0B76E6; --nh-blue-700:#0A6FD9; --nh-blue-800:#1E40AF; --nh-blue-950:#172C4D;
  /* Green — Nhanh --success (nút chính) + bậc tối cho AA */
  --nh-green-50:#ECFDF5; --nh-green-300:#A7F3D0; --nh-green-400:#34D399; --nh-green-500:#10B981;
  --nh-green-600:#059669; --nh-green-700:#05875F; --nh-green-800:#048059; --nh-green-900:#047857;
  --nh-green-950:#065F46; --nh-green-960:#064E3B;
  /* Teal / Cyan / Orange / Amber / Yellow / Red */
  --nh-teal-700:#247297;
  --nh-cyan-300:#67E8F9; --nh-cyan-400:#22D3EE; --nh-cyan-600:#049AAD; --nh-cyan-950:#0C3B47;
  --nh-sky-300:#7DD3FC;
  --nh-orange-500:#F58646;
  --nh-amber-300:#FCD34D; --nh-amber-400:#FDBA74; --nh-amber-50:#FFF7ED; --nh-amber-800:#92400E; --nh-amber-950:#4A2B12;
  --nh-yellow-50:#FEFCE8; --nh-yellow-300:#FDE047; --nh-yellow-800:#854D0E; --nh-yellow-950:#422006;
  --nh-red-50:#FEF2F2; --nh-red-300:#FCA5A5; --nh-red-400:#F87171; --nh-red-500:#EF4444;
  --nh-red-700:#B91C1C; --nh-red-800:#991B1B; --nh-red-950:#4C1D1D;
  /* Neutral — bảng sáng cũ (gray) + bảng tối (slate) */
  --nh-white:#FFFFFF;
  --nh-gray-100:#F3F4F6; --nh-gray-200:#E2E6ED; --nh-gray-300:#DEE2E6; --nh-gray-450:#8A9099;
  --nh-gray-500:#6B7280; --nh-gray-600:#4B5563; --nh-gray-800:#252B36; --nh-gray-900:#1F2937;
  --nh-slate-50:#F8FAFC; --nh-slate-200:#E2E8F0; --nh-slate-300:#CBD5E1; --nh-slate-400:#94A3B8;
  --nh-slate-500:#64748B; --nh-slate-600:#475569; --nh-slate-700:#334155; --nh-slate-750:#2A3446;
  --nh-slate-800:#1E293B; --nh-slate-850:#111827; --nh-slate-900:#0F172A; --nh-slate-950:#0B1220;
}
/* @primitive:end */
```

> Tên primitive **không** phải API công khai cho component — component chỉ dùng **tầng ngữ nghĩa** (§3.3). Primitive tồn tại để hex khai một lần và để theme tối trỏ lại.

### 3.3 Tầng ngữ nghĩa (sáng) — chỉ `var(--nh-*)` (BR-02, BR-03, BR-04, BR-05)

> **Cách đọc đúng (theo §6 + `D-348`):** `--success`/`--warning`/`--danger`/`--info`/`--secondary` là **token ngữ nghĩa công khai** (chữ/viền/icon), **không** phải alias cấm; danh sách alias **cấm** chỉ còn `--primary*`, `--success-hover`, `--success-active`, `--bg-*`, `--sidebar-*`, `--topbar-bg`.

```css
:root {
  /* ── Hành động ── */
  --action-primary: var(--nh-green-600);        /* #059669 — nút chính; D-344 Q1=(a) giữ, nợ AA (3.77) */
  --action-primary-hover: var(--nh-green-700);
  --action-primary-active: var(--nh-green-800);
  --action-primary-fg: var(--nh-white);
  --action-primary-disabled: var(--nh-gray-300);
  --action-primary-disabled-fg: var(--nh-gray-500);
  --action-secondary-fg: var(--text);
  --action-secondary-border: var(--border);
  --action-secondary-hover-bg: var(--bg-subtle);
  --action-danger: var(--nh-red-700);           /* #B91C1C — nền đặc đạt AA (E5) */
  --action-danger-hover: var(--nh-red-800);
  --action-danger-fg: var(--nh-white);

  /* ── Link ── */
  --link: var(--nh-blue-500);                   /* #0C83FF — gạch chân/tab active/accent KHÔNG-chữ (D-344 Q2) */
  --link-hover: var(--nh-blue-600);
  --link-active: var(--nh-blue-700);
  --link-text: var(--nh-blue-700);              /* #0A6FD9 — CHỮ link/ID đạt AA (E3; D-344 Q2) */

  /* ── Bề mặt ── */
  --surface: var(--nh-white);
  --surface-alt: var(--nh-gray-100);
  --surface-app: var(--nh-gray-200);
  --surface-overlay: var(--nh-white);
  --surface-sidebar: var(--nh-gray-100);
  --surface-topbar: var(--nh-gray-800);
  --surface-row-hover: var(--nh-slate-50);      /* .nh-table tr:hover #f8fafc */

  /* ── Chữ ── */
  --text: var(--nh-gray-900);
  --text-muted: var(--nh-gray-500);
  --text-muted-strong: var(--nh-gray-600);      /* #4B5563 — AA trên app/nhạt (E2) */
  --text-inverse: var(--nh-white);
  --text-disabled: var(--nh-gray-500);

  /* ── Viền & focus ── */
  --border: var(--nh-gray-300);
  --border-strong: var(--nh-gray-450);          /* #8A9099 — UI ≥ 3:1 */
  --focus-ring-color: var(--nh-blue-700);       /* #0A6FD9 — 4.90 trên trắng, 3.91 trên app */
  --focus-ring: 0 0 0 3px rgb(12 131 255 / 0.12);

  /* ── Trạng thái + nền nhạt cho badge (M-16) ── */
  --success-soft: var(--nh-green-50);  --success-on-soft: var(--nh-green-950);
  --danger-soft: var(--nh-red-50);     --danger-on-soft: var(--nh-red-800);
  --warning-soft: var(--nh-amber-50);  --warning-on-soft: var(--nh-amber-800);
  --warning-soft-2: var(--nh-yellow-50); --warning-on-soft-2: var(--nh-yellow-800);  /* biến thể chip vàng 2 — giữ cả 2 (M-16: Badges:66, promotion:222,225, TemplateTable:183) */
  --info-soft: var(--nh-blue-50);      --info-on-soft: var(--nh-blue-800);
  --primary-soft: var(--nh-blue-100);  --primary-on-soft: var(--nh-blue-800);
  --badge-count-bg: var(--nh-blue-500); --badge-count-fg: var(--nh-white);
  --badge-count-bg-aa: var(--nh-blue-700);

  /* ── Thương hiệu (M-15) ── */
  --brand: var(--primary);

  /* ── Legacy alias (BR-03): **20 token cũ** giữ giá trị literal y hệt globals.css:9-30 ── */
  --primary: var(--nh-blue-500);  --primary-hover: var(--nh-blue-600);
  --success: var(--nh-green-600);  --success-hover: var(--nh-green-700);
  --secondary: var(--nh-teal-700); --info: var(--nh-cyan-600);
  --warning: var(--nh-orange-500); --danger: var(--nh-red-500);
  --bg-app: var(--surface-app); --bg-surface: var(--surface); --bg-subtle: var(--surface-alt);
  --sidebar-bg: var(--surface-sidebar); --sidebar-text: var(--nh-gray-800);
  --topbar-bg: var(--surface-topbar); --topbar-text: var(--nh-white);
  /* ── M-14 **MỚI** (không có trong globals.css): giá trị khớp `04` §3, chưa nơi nào tiêu thụ ⇒ 0 px ── */
  --primary-active: var(--nh-blue-700);  --success-active: var(--nh-green-800);
}
```

### 3.4 Thang chữ (Inter, gốc 14px) — BR-06

```css
:root {
  --font: var(--font-inter), "Inter", system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;
  --font-size-2xs:11px;  /* badge, pill "n/m" nhỏ */
  --font-size-xs:12px;   /* nhãn phụ, bảng tự chế cũ */
  --font-size-sm:13px;   /* nhãn cột bảng (600), nhãn form */
  --font-size-base:14px; /* thân, ô bảng, nút, tab (đúng body Nhanh) */
  --font-size-lg:16px;   --font-size-xl:18px; /* tiêu đề trang thấp */
  --font-size-2xl:20px;  /* tiêu đề trang */
  --font-size-3xl:24px;  --font-size-4xl:26px; /* số KPI (report 24, dashboard 26) */
  --leading-tight:16px; --leading-normal:20px; --leading-relaxed:24px; --leading-loose:28px;
  --fw-regular:400; --fw-medium:500; --fw-semibold:600; --fw-bold:700;
}
```

Ánh xạ đang dùng: thân `14/400/20`; nhãn cột bảng `13/600/16` màu `--text`; ô bảng `14/400`; tiêu đề trang `18–20/600`;
tab `14/500` (active gạch chân 2px `--primary`); số KPI `24–26/600` + `tabular-nums` (khớp `04` §3.2).

### 3.5 Khoảng cách 4px — BR-07

```css
:root {
  --space-0:0px; --space-1:4px; --space-2:8px; --space-3:12px; --space-4:16px;
  --space-5:20px; --space-6:24px; --space-8:32px; --space-10:40px; --space-12:48px;
}
```

Component hiện dùng utility Tailwind (`p-1`=4px …) — cùng lưới. Token `--space-*` là **tham chiếu** cho primitive/pattern khi cần giá trị tuyệt đối (padding ô bảng 8/12/20, gap 8, khoảng cách khối 16/24).

### 3.6 Bo góc / 3.7 Bóng / 3.8 z-index / 3.9 Chuyển động — BR-16, BR-11, BR-10

```css
:root {
  --radius-sm:6px; --radius:8px; --radius-full:9999px;      /* M-13; D-344 Q5=(a): KHÔNG thêm --radius-md/lg (chỉ 6/8/9999) */
  --shadow-sm: 0 1px 2px 0 rgb(16 24 40 / 0.05);
  --shadow-md: 0 4px 8px -2px rgb(16 24 40 / 0.10), 0 2px 4px -2px rgb(16 24 40 / 0.06);
  --shadow-overlay: 0 12px 24px -6px rgb(16 24 40 / 0.16);
  --z-base:0; --z-sticky:100; --z-dropdown:1000; --z-overlay:1100; --z-dialog:1200; --z-toast:1300;
  --motion-fast:120ms; --motion-base:200ms; --motion-slow:320ms;
  --ease-standard: cubic-bezier(0.2, 0, 0, 1);
  --ease-in: cubic-bezier(0.4, 0, 1, 1);
  --ease-out: cubic-bezier(0, 0, 0.2, 1);
}
@media (prefers-reduced-motion: reduce) {
  :root { --motion-fast:0.01ms; --motion-base:0.01ms; --motion-slow:0.01ms; }
  *, *::before, *::after { animation-duration:0.01ms !important; animation-iteration-count:1 !important; transition-duration:0.01ms !important; scroll-behavior:auto !important; }
}
```

### 3.10 Theme tối `[data-theme="dark"]` — bảng ánh xạ + tỉ lệ tương phản (BR-08)

`theme.css` **chỉ** ghi đè token ngữ nghĩa (không khai hex mới — trỏ `var(--nh-*)`). Tỉ lệ ở cột phải **đã tính** (script WCAG, đầu tệp).
Bảng này phủ **từng** token ngữ nghĩa ở §3.3 (**0 thiếu**, kể cả `--warning-soft-2`). Theme tối **chỉ** dùng trong `packages/ui` (`D-344` P2-#1, §4.2).

| Token ngữ nghĩa | Sáng | Tối | Cặp kiểm & tỉ lệ (tối) | Đạt |
|---|---|---|---|---|
| `--surface-app` | `#E2E6ED` | `#0F172A` | — (nền) | — |
| `--surface` / `--bg-surface` | `#FFFFFF` | `#1E293B` | `--text` trên `--surface`: **11.87** | 4.5 ✓ |
| `--surface-alt` / `--bg-subtle` | `#F3F4F6` | `#2A3446` | `--text-muted` trên `--surface-alt`: **4.88** | 4.5 ✓ |
| `--surface-sidebar` | `#F3F4F6` | `#111827` | sidebar text trên nền: **14.39** | 4.5 ✓ |
| `--surface-topbar` | `#252B36` | `#0B1220` | topbar text trên nền: **15.19** | 4.5 ✓ |
| `--text` | `#1F2937` | `#E2E8F0` | trên `--surface` 11.87; trên app **14.48** | 4.5 ✓ |
| `--text-muted` | `#6B7280` | `#94A3B8` | trên `--surface` **5.71**; trên app **6.96**; trên nhạt **4.88** | 4.5 ✓ |
| `--action-primary` | `#059669` | `#047857` | `--action-primary-fg` (trắng) trên nền: **5.48** (`D-344` Q3=(a)) | 4.5 ✓ |
| `--action-primary-hover` | `#05875F` | `#065F46` | trắng trên nền: **7.68** | 4.5 ✓ |
| `--action-primary-active` | `#048059` | `#064E3B` | trắng trên nền: **9.72** | 4.5 ✓ |
| `--link` / `--link-text` | `#0C83FF` | `#60A5FA` | trên `--surface` **5.75**; trên app **7.02** | 4.5 ✓ |
| `--success` (chữ) | `#059669` | `#34D399` | trên `--surface`: **7.61** | 4.5 ✓ |
| `--danger` (chữ) | `#EF4444` | `#F87171` | trên `--surface`: **5.29** | 4.5 ✓ |
| `--warning` (chữ) | `#F58646` | `#FDBA74` | trên `--surface`: **8.67** | 4.5 ✓ |
| `--info` (chữ) | `#049AAD` | `#22D3EE` | trên `--surface`: **8.09** | 4.5 ✓ |
| `--secondary` (chữ) | `#247297` | `#7DD3FC` | trên `--surface`: **8.77** | 4.5 ✓ |
| `--success-soft` / `-on-soft` | `#ECFDF5` / `#065F46` | `#064E3B` / `#A7F3D0` | chữ trên nền nhạt: **7.58** | 4.5 ✓ |
| `--danger-soft` / `-on-soft` | `#FEF2F2` / `#991B1B` | `#4C1D1D` / `#FCA5A5` | **7.37** | 4.5 ✓ |
| `--warning-soft` / `-on-soft` | `#FFF7ED` / `#92400E` | `#4A2B12` / `#FCD34D` | **8.85** | 4.5 ✓ |
| `--warning-soft-2` / `-on-soft` | `#FEFCE8` / `#854D0E` | `#422006` / `#FDE047` | chữ trên nền nhạt: **11.06** (`D-344` P2-#2) | 4.5 ✓ |
| `--info-soft` / `-on-soft` | `#EFF6FF` / `#1E40AF` | `#0C3B47` / `#67E8F9` | **8.36** | 4.5 ✓ |
| `--primary-soft` / `-on-soft` | `#E8F1FF` / `#1E40AF` | `#172C4D` / `#93C5FD` | **7.74** | 4.5 ✓ |
| `--badge-count-bg-aa` | `#0A6FD9` | `#93C5FD` | `--badge-count-fg` (#0F172A) trên nền: **9.90** — biến thể AA của badge đếm; tối dùng bậc sáng hơn vì `-fg` tối | 4.5 ✓ |
| `--border` | `#DEE2E6` | `#334155` | trên `--surface`: 1.41 — **trang trí** | (xem §4) |
| `--border-strong` | `#8A9099` | `#64748B` | trên `--surface`: **3.07** | UI 3 ✓ |
| `--focus-ring-color` | `#0A6FD9` | `#60A5FA` | trên `--surface`: **5.75** (sáng: 4.90 trắng / 3.91 app) | UI 3 ✓ |

**Kết luận BR-08:** theme tối **0 ngoại lệ** — mọi cặp **chữ trên nền** ở bảng ≥ 4.5:1, focus ring/`--border-strong` ≥ 3:1; bảng phủ **từng** token ngữ nghĩa §3.3
(**0 thiếu**, gồm `--warning-soft-2` tối). `--border` (nghỉ) chỉ là **đường trang trí** cho **card/divider** — **không** đủ cho **ranh giới thiết yếu** của control
(input/checkbox cần `--border-strong` ≥ 3:1 hoặc focus ring, đúng 1.4.11); việc gán `--border-strong` cho control **thuộc `WP-44`** — `WP-42` **không** đổi `.nh-input` (xem §4.3).
Theme tối **chỉ** dùng trong `packages/ui`; `.nh-*` **light-only** tới `WP-51` (§4.2).

`theme.css`:

```css
[data-theme="dark"] {
  /* Chỉ áp cho packages/ui; apps/admin-web KHÔNG bật cờ tối app-wide tới WP-51 (D-344 P2-#1, §4.2) */
  --surface: var(--nh-slate-800); --surface-alt: var(--nh-slate-750);
  --surface-app: var(--nh-slate-900); --surface-overlay: var(--nh-slate-800);
  --surface-sidebar: var(--nh-slate-850); --surface-topbar: var(--nh-slate-950);
  --surface-row-hover: var(--nh-slate-700);
  --bg-app: var(--surface-app); --bg-surface: var(--surface); --bg-subtle: var(--surface-alt);
  --sidebar-bg: var(--surface-sidebar); --sidebar-text: var(--nh-slate-200);
  --topbar-bg: var(--surface-topbar); --topbar-text: var(--nh-slate-200);
  --text: var(--nh-slate-200); --text-muted: var(--nh-slate-400); --text-muted-strong: var(--nh-slate-300);
  --text-inverse: var(--nh-slate-900); --text-disabled: var(--nh-slate-500);
  --border: var(--nh-slate-700); --border-strong: var(--nh-slate-500);
  --focus-ring-color: var(--nh-blue-400); --focus-ring: 0 0 0 3px rgb(96 165 250 / 0.28);
  --action-primary: var(--nh-green-900); --action-primary-hover: var(--nh-green-950); --action-primary-active: var(--nh-green-960);
  --action-primary-disabled: var(--nh-slate-600); --action-primary-disabled-fg: var(--nh-slate-400);
  --action-secondary-fg: var(--text); --action-secondary-border: var(--border); --action-secondary-hover-bg: var(--surface-alt);
  --action-danger: var(--nh-red-700); --action-danger-hover: var(--nh-red-800);
  --link: var(--nh-blue-400); --link-hover: var(--nh-blue-300); --link-active: var(--nh-blue-400); --link-text: var(--nh-blue-400);
  --primary: var(--nh-blue-400); --primary-hover: var(--nh-blue-300); --primary-active: var(--nh-blue-300);
  --success: var(--nh-green-400); --success-hover: var(--nh-green-300); --success-active: var(--nh-green-300);
  --secondary: var(--nh-sky-300); --info: var(--nh-cyan-400); --warning: var(--nh-amber-400); --danger: var(--nh-red-400);
  --success-soft: var(--nh-green-960); --success-on-soft: var(--nh-green-300);
  --danger-soft: var(--nh-red-950); --danger-on-soft: var(--nh-red-300);
  --warning-soft: var(--nh-amber-950); --warning-on-soft: var(--nh-amber-300);
  --warning-soft-2: var(--nh-yellow-950); --warning-on-soft-2: var(--nh-yellow-300);
  --info-soft: var(--nh-cyan-950); --info-on-soft: var(--nh-cyan-300);
  --primary-soft: var(--nh-blue-950); --primary-on-soft: var(--nh-blue-300);
  --badge-count-bg: var(--nh-blue-400); --badge-count-fg: var(--nh-slate-900);
  --badge-count-bg-aa: var(--nh-blue-300);   /* 9.90 với -fg #0F172A (P1 U42-3) */
  --brand: var(--primary);
}
```

### 3.11 Mật độ `[data-density="comfortable|compact"]` — BR-09

```css
:root {
  --row-h:52px; --control-h:36px;              /* comfortable (mặc định) */
  --table-header-h:36px; --table-cell-py:8px; --table-cell-px:20px;
  --cell-py:var(--table-cell-py); --cell-px:var(--table-cell-px);
}
[data-density="compact"] {
  --row-h:40px; --control-h:32px;              /* CHỈ 2 token này đổi */
}
```

**Token đổi ở compact:** `--row-h` 52→40, `--control-h` 36→32.
**Token KHÔNG đổi:** `--table-cell-py` (8), `--table-cell-px` (20), `--table-header-h` (36), toàn bộ thang chữ, khoảng cách, màu. Lý do: `AQ9` — ô bảng giữ 8/20 để theme sáng 0 pixel; compact chỉ nén **chiều cao dòng/cao điều khiển**, không đổi padding (tránh `M-09` lén đổi). `.nh-table`/`.nh-btn`/`.nh-input` chưa biết `data-density` trong `WP-42` (vẫn 52/36 cứng) — compact chỉ thể hiện ở primitive/story `WP-44`; `ds` ở `U42-2` được phép trỏ `.nh-*` sang `var(--row-h)`/`var(--control-h)` **miễn** comfortable giữ đúng 52/36.

---

## §4. Hành vi

Token không có hành vi tương tác; các **ràng buộc** hành vi quanh token:

### 4.1 Focus, chuyển động, in, bố cục

- **Focus ring một nguồn (A-14, BR-12).** `:focus-visible` của mọi primitive dùng `outline: 2px solid var(--focus-ring-color)` hoặc `box-shadow: var(--focus-ring)` + `border-color: var(--focus-ring-color)`; **bỏ** ring rời `rgb(12 131 255/.12)` hardcode ở `.nh-input:focus` (chuyển vào `--focus-ring`). Focus **phải nhìn thấy** ở cả sáng/tối (≥ 3:1 — đã tính ở §3.10).
- **Chuyển động (BR-10).** Mọi transition/animation primitive đọc `--motion-*`/`--ease-*`; dưới `prefers-reduced-motion: reduce` → ~0 thời lượng. Không animation vô hạn trừ spinner (spinner phải chịu `reduce` → tĩnh hoặc nhấp nháy chậm ≤ 3 Hz).
- **Chuyển theme/density không nháy (FOUC).** Token **không** tự đọc cookie; `ThemeProvider` **server-side** đặt `data-theme`/`data-density` trên `<html>` ngay trong HTML đầu (cơ chế `01` §6.1, dựng `U42-2`). Trang **không** cần JS/inline-script để đúng màu ⇒ BR-13. (Không dùng `next-themes`.)
- **Không phụ thuộc JS (BR-13).** Token là CSS thuần, **0 KB JS**. `.nh-*` sống tới `WP-51`; khi `ds` viết lại trên token vẫn là CSS.
- **In (`@media print`).** Khối `globals.css:133-151` giữ ẩn `aside/header`, `main` bỏ cuộn; token không đổi hành vi in. Theme tối **không** áp khi in (giữ nền trắng) — `ds` thêm `@media print { :root { …trắng… } }` nếu cần; ghi ở `U42-2`.
- **Không đổi bố cục/mật độ/cỡ chữ mặc định** (0 pixel). Compact/tối là **trạng thái phụ** bật bằng `data-*`.

### 4.2 Theme tối CHỈ áp `packages/ui` — `.nh-*` light-only tới `WP-51` (P2-#1, `D-344`)

**Luật (BẮT BUỘC, `D-344` P2-#1=(a)):**

1. **Theme tối chỉ áp cho `packages/ui`** — primitive/pattern dựng trên `--action-*`/`--surface`/`--text` (đã tối-safe, kiểm AA ở §3.10 qua Storybook `addon-themes` trong iframe cách ly).
2. **`.nh-*` là light-only tới `WP-51`.** Không đổi giá trị legacy trong `WP-42`; `theme.css` vẫn khai `[data-theme="dark"]` đủ (§3.10) nhưng **không** có tác dụng trên `.nh-*`.
3. **KHÔNG bật `data-theme="dark"` app-wide** trên `<html>` của `apps/admin-web` trước `WP-51`. `U42-2` dựng `ThemeProvider` (đọc cookie `nh-theme`/`nh-density`, `01` §6.1) nhưng **cờ tối MẶC ĐỊNH TẮT** — app **luôn** phát `light`. Gỡ `.nh-*` ở `WP-51` ⇒ bật công tắc (**1 dòng**).

**Lý do (nếu bật app-wide trước `WP-51`):** `.nh-*` hardcode `#fff`/`color:#fff` (`globals.css:54,67,81,104`) nên gặp token tối sẽ vỡ AA:
`.nh-btn-primary` = trắng trên `--success` tối `#34D399` = **1.92**; tab 3 route (`customer/list:126`, `customer/[id]:108`) = trắng trên `--brand` `#60A5FA` = **2.54**;
`.nh-btn`/`.nh-input`/`thead th` nền `#fff` + chữ `--text` `#E2E8F0` ≈ **1.15**. Tức bật tối app-wide **vi phạm BR-08** ngay trên 3 route M-15 + mọi nút chính.

**Cách kiểm (BR-17):**

```bash
# apps/admin-web KHÔNG được đặt cờ tối; kỳ vọng in 0
grep -REn 'data-theme="dark"' apps/admin-web --include='*.ts' --include='*.tsx' | wc -l
```

Negative control: đặt `<html data-theme="dark">` app-wide (hoặc `ThemeProvider` mặc định `dark`) ⇒ lệnh trên > 0 **và** `a11y` đo ra 1.92/2.54/1.15 ⇒ **đỏ**, dừng.

### 4.3 Ranh giới thiết yếu: `--border-strong` thuộc `WP-44`, KHÔNG đổi `.nh-*` ở `WP-42` (P3 #7)

- **Viền nghỉ `--border` là trang trí** (1.28 sáng / 1.41 tối) cho **card/divider** — **không** đủ cho **ranh giới thiết yếu** của control (WCAG 1.4.11).
- **`WP-42` KHÔNG đổi `.nh-input`/`.nh-btn`/`.nh-table`.** Chúng giữ `border:1px solid var(--border)` (`globals.css:53,79,105,111`) ⇒ **0 pixel sáng**. Đổi sang `--border-strong` ở `WP-42` phá cam kết 0 pixel (§7) — **cấm** trong `WP-42`.
- **Ràng buộc cho `WP-44`** (primitive): control **mới** (input, select, checkbox, radio) bind **`--border-strong`** (`#8A9099`; 3.22 trên trắng / 3.07 tối) cho ranh giới thiết yếu. Nhãn + focus ring **không** thay được ranh giới control theo 1.4.11 — đính chính câu "input còn nhãn + focus ring" của bản vòng 1.

## §5. Nội dung

- Token **không** chứa chuỗi nghiệp vụ, nhãn, số — không có gì để i18n. Màu/font/kích thước thuần trình bày.
- **Quy ước tên** (đã ở §3.1): kebab-case, primitive `--nh-<nhóm>-<bậc>`, ngữ nghĩa `--<nhóm>-<ý>`; cấm viết hoa, cấm dấu chấm.
- Định dạng **tiền/số/ngày** (vi-VN, `₫`, `dd/MM/YYYY`…) thuộc `WP-43` (`nextjs-admin-rules` U2–U3) — **không** ở token.
- Nhãn hiển thị của component lấy qua `next-intl` từ `WP-43`; token không cấp chuỗi.

## §6. Hợp đồng token (thay "API component")

**Đây là API công khai** của T0. Component/pattern **chỉ** dùng cột "Token ngữ nghĩa"; primitive **nội bộ** (không dùng trực tiếp). Giá trị sáng/tối tham chiếu §3.3/§3.10.
⚠️ Cột **Tối** chỉ có hiệu lực trong `packages/ui`; `apps/admin-web` phát **sáng** tới `WP-51` (`D-344` P2-#1, §4.2) — `ds` **không** bật `data-theme="dark"` app-wide.

| Token (công khai) | Sáng | Tối | Dùng ở đâu |
|---|---|---|---|
| `--action-primary` / `-hover` / `-active` / `-fg` | `#059669` / `#05875F` / `#048059` / `#fff` | `#047857` / `#065F46` / `#064E3B` / `#fff` | nút chính "Thêm mới", "Lọc", "Ghi sổ" |
| `--action-secondary-fg` / `-border` / `-hover-bg` | `--text` / `--border` / `--bg-subtle` | `--text` / `--border` / `--surface-alt` | nút phụ/outline |
| `--action-danger` / `-hover` / `-fg` | `#B91C1C` / `#991B1B` / `#fff` | `#B91C1C` / `#991B1B` / `#fff` | nút huỷ/xoá đặc |
| `--link` / `-hover` / `-active` | `#0C83FF` / `#0B76E6` / `#0A6FD9` | `#60A5FA` / `#93C5FD` / `#60A5FA` | gạch chân tab active, chỉ báo/accent **không-chữ** (`D-344` Q2) |
| `--link-text` | `#0A6FD9` | `#60A5FA` | **chữ** link/ID đạt AA (`D-344` Q2) |
| `--brand` | `#0C83FF` | `#60A5FA` | thay `var(--brand)` hư (M-15) |
| `--surface` / `--surface-alt` | `#fff` / `#F3F4F6` | `#1E293B` / `#2A3446` | card/bảng; hàng xen kẽ, hover |
| `--surface-app` / `-overlay` / `-sidebar` / `-topbar` / `-row-hover` | `#E2E6ED` / `#fff` / `#F3F4F6` / `#252B36` / `#F8FAFC` | `#0F172A` / `#1E293B` / `#111827` / `#0B1220` / `#334155` | khung, dialog, sidebar, topbar, hover dòng |
| `--text` / `--text-muted` / `--text-muted-strong` / `--text-inverse` / `--text-disabled` | `#1F2937` / `#6B7280` / `#4B5563` / `#fff` / `#6B7280` | `#E2E8F0` / `#94A3B8` / `#CBD5E1` / `#0F172A` / `#64748B` | chữ chính/phụ/mạnh/nghịch đảo/tắt |
| `--border` / `--border-strong` | `#DEE2E6` / `#8A9099` | `#334155` / `#64748B` | viền card (trang trí) / ranh giới thiết yếu |
| `--focus-ring-color` / `--focus-ring` | `#0A6FD9` / `0 0 0 3px rgb(12 131 255/.12)` | `#60A5FA` / `0 0 0 3px rgb(96 165 250/.28)` | `:focus-visible` mọi thành phần |
| `--success` / `--warning` / `--danger` / `--info` / `--secondary` (chữ/viền) | `#059669` / `#F58646` / `#EF4444` / `#049AAD` / `#247297` | `#34D399` / `#FDBA74` / `#F87171` / `#22D3EE` / `#7DD3FC` | chữ trạng thái, biểu đồ, icon |
| `--success-soft`/`-on-soft`, `--danger-soft`/…, `--warning-soft(-2)`/…, `--info-soft`/…, `--primary-soft`/… | (xem §3.3) | (xem §3.10) | nền nhạt + chữ badge/pill (M-16); `--warning-soft-2`/`-on-soft` **đã có** hàng §3.10 (tối `#422006`/`#FDE047`) |
| `--badge-count-bg` / `-fg` / `-bg-aa` | `#0C83FF` / `#fff` / `#0A6FD9` | `#60A5FA` / `#0F172A` / `#93C5FD` | badge đếm tab (Nhanh); biến thể AA (E4): sáng `#0A6FD9`, tối `#93C5FD` |
| `--radius-sm` / `--radius` / `--radius-full` | `6px` / `8px` / `9999px` | (không đổi) | badge, card/input/nút, pill/avatar |
| `--row-h` / `--control-h` | `52px` / `36px` (compact 40/32) | (không đổi) | cao dòng bảng / cao điều khiển |
| `--table-header-h` / `--table-cell-py` / `--table-cell-px` | `36px` / `8px` / `20px` | (không đổi) | `.nh-table`/DataTable |
| `--space-*` | bội 4 (`4…48`) | (không đổi) | padding/gap tuyệt đối |
| `--font` / `--font-size-*` / `--leading-*` / `--fw-*` | Inter 14px; 11…26 | (không đổi) | chữ toàn app |
| `--shadow-sm/md/overlay` · `--z-*` · `--motion-*`/`--ease-*` | (xem §3.7–3.9) | (không đổi) | thẻ, popover, dialog; lớp phủ; chuyển động |

**Ví dụ dùng**

```tsx
<button className="h-[var(--control-h)] rounded-[var(--radius)] bg-[var(--action-primary)] text-[var(--action-primary-fg)]">
  Thêm mới
</button>
```

```css
/* Tuỳ chọn: ánh xạ Tailwind v4 @theme (ds làm ở U42-2, không bắt buộc) */
@theme {
  --color-surface: var(--surface);
  --color-text: var(--text);
  --color-action-primary: var(--action-primary);
}
```

**Cái KHÔNG hỗ trợ (cứng)**

1. **Hex/rgb trong component** (`packages/ui/src/**` ngoài `src/tokens/`; `apps/admin-web` khi chuyển màn) — BR-15, `ui-pipeline` D2. Ngoại lệ **duy nhất**: `rgb(...)` cho `--focus-ring`/`--shadow-*` **trong tệp token**.
2. **Đặt token ngoài `src/tokens/`** — cấm; T0 là nguồn duy nhất.
3. **Dùng primitive `--nh-*` trực tiếp trong component** — cấm; chỉ dùng ngữ nghĩa (để theme tối đổi được).
4. **Định nghĩa lại token/biến thể màu ở `apps/admin-web`** (`.nh-*` chỉ là lớp tương thích trên token, không thêm biến thể).
5. **Phụ thuộc JS để áp theme/density** — cấm (BR-13).
6. **Đổi giá trị legacy** trong `WP-42` — cấm (BR-03); đổi là quyết định thị giác `U44-n` + `D-xx`.
7. **Thêm gói** chỉ để làm token/theme — cấm (token là CSS thuần).

## §7. Danh sách ảnh dự kiến đổi

Theme **sáng** phải **0 pixel khác** so với bộ 27 ảnh nền (`U41-3`), **TRỪ** các route bị vá **M-15** (định nghĩa `--brand`/`--surface`/`--surface-alt` làm
**9 điểm** = 7 `--brand` + 1 `--surface` + 1 `--surface-alt` `var(--…)` hư trước đây có màu/nền thật). `D-329` `AQ3` khoá đúng 3 route:

| # | Route | Vì sao đổi (M-15) | Điểm `file:dòng` |
|---|---|---|---|
| 1 | `/{business}/customer/list` | pill tab active + chữ "Đã lưu/Đã thêm" đang trong suốt ⇒ hiện `--brand` `#0C83FF` | `customer/list:126` |
| 2 | `/{business}/customer/[id]` (gồm `SegmentForm`, `CareForm`) | chữ/pill tab + nhãn form đang trong suốt ⇒ hiện `--brand` | `customer/[id]:108,289,356`, `CareForm:109`, `SegmentForm:132` |
| 3 | `/{business}/settings/staff` (gồm `StaffForm`, `PermissionMatrix`) | nhãn form + ô "Quyền" (`--surface`/`--surface-alt`) đang trong suốt ⇒ hiện nền | `StaffForm:131`, `PermissionMatrix:94,111` |

**Ngoài 3 route trên: 0 ảnh đổi.** Cụ thể:

- `--radius-sm`, `--primary-active`, `--success-active`, `--table-cell-py/px` **định nghĩa nhưng chưa tiêu thụ** ⇒ 0 pixel (BR-05).
- `--text-muted-strong`, `--link-text`, `--border-strong`, `--badge-count-bg-aa`, `--action-danger`, các `-soft`/`-on-soft` **mới** chưa gán vào nơi nào ở `WP-42` ⇒ 0 pixel; `WP-44` mới tiêu thụ (ảnh đổi nằm trong `UI-44`).
- `.nh-*` viết lại **trên token giữ nguyên giá trị** (52/36/8/20/14px, `#059669`, `#f8fafc` hover…) ⇒ 0 pixel.
- `--focus-ring-color` đổi `#0C83FF`→`#0A6FD9` chỉ tác động **trạng thái focus** (không có trong ảnh tĩnh) ⇒ ngoài ảnh.
- **Theme tối & mật độ compact là trạng thái mới**, chỉ có trong story Storybook (`Tokens/*`, `Primitives/*`); **không** nằm trong 27 ảnh sáng ⇒ không tính vào danh sách đổi.
- **P2-#1/#2 (`D-344`) là token-only/dark-only ⇒ KHÔNG thêm ảnh sáng.** `--warning-soft-2` tối + 2 primitive vàng tối (`--nh-yellow-300/950`) chỉ hiện trong story tối; `.nh-*` không đụng ⇒ 3 route §7 vẫn là **duy nhất** đổi ảnh sáng.

Nếu `U42-3` thấy khác biệt **ngoài** 3 route này ⇒ **đỏ** (dừng, báo ORCH). Chỉ ảnh của 3 route trên được phép cập nhật. `expectedSnapshotChanges` = 3 route ở bảng.

---

## §8. Câu hỏi mở — **đã chốt** (`D-344`)

`AQ3`/`AQ8`/`AQ9` = **`D-329`** (xác nhận bởi **`D-344`**, **không** mở lại). **Q1–Q5 + P2-#1/#2 = `D-344` (TẠM CHỐT, phiên N125)** — mọi câu dưới đây **đã có kết luận**;
`ux` **không** tự chốt lại câu nào. Mở lại chỉ khi `decider` (DEC) hoặc người (đụng thẩm mỹ/ảnh thị giác) đổi.

| # | Câu hỏi | Đã chốt | Hệ quả trong tệp này | Trạng thái |
|---|---|---|---|---|
| **UI-42-AQ3** | Định nghĩa `--brand`/`--surface`/`--surface-alt` ở `WP-42` (sáng đổi ảnh 3 route M-15)? | **(b)** `WP-42` định nghĩa + 3 route vào danh sách ảnh `UI-42` | §3.3 `--brand`/`--surface`/`--surface-alt`; §7 = 9 điểm / 3 route | **`D-329` `AQ3`** (xác nhận bởi `D-344`) |
| **UI-42-AQ8** | Storybook framework `@storybook/nextjs-vite` vs `@storybook/react-vite`; addon tối thiểu | **(a)** nextjs-vite + a11y + themes (bỏ essentials) | `D-329` (B) ghim `storybook 10.6.9` + `nextjs-vite 10.6.9` + `addon-a11y/themes 10.6.9`; `U42-2` xác minh `npm view` | **`D-329` `AQ8`** (xác nhận bởi `D-344`) |
| **UI-42-AQ9** | Mật độ compact ô bảng 12px (Nhanh, M-09) hay giữ 8px? | **(b)** giữ **8px** tới khi có `D-xx` | §3.11 `--table-cell-py:8px`; compact chỉ đổi `--row-h`/`--control-h` | **`D-329` `AQ9`** (xác nhận bởi `D-344`) |
| **UI-42-Q1** | **Nút chính AA vs thương hiệu:** trắng trên `#059669` = **3.77** (< 4.5) | **(a) cho `WP-42`** — giữ `#059669` + trắng (**0 px**, nợ AA); (b) `#047857` (**5.48**) / (c) chữ `#0F172A` (**4.74**) **chuyển `U44-n`** (người xem) | §2.1 E1; §3.3 `--action-primary`; §7 không đổi ảnh sáng | **`D-344` (TẠM CHỐT N125)** |
| **UI-42-Q2** | **Link chữ AA:** `#0C83FF` trên trắng = **3.68** | **(b)** chữ link/ID dùng `--link-text` `#0A6FD9` (4.90); `--link` `#0C83FF` chỉ gạch chân/tab active/accent **không-chữ** | §2.1 E3; §3.3; §6 | **`D-344` (TẠM CHỐT N125)** |
| **UI-42-Q3** | **Theme tối nền nút chính:** `#059669`→`#047857` (5.48) | **(a)** đổi — `[data-theme="dark"]` `--action-primary` `#047857`, hover `#065F46`, active `#064E3B`; tối là trạng thái mới, phải đạt BR-08 | §3.10 (3 hàng `action-primary`) | **`D-344` (TẠM CHỐT N125)** |
| **UI-42-Q4** | Tên primitive `--nh-<nhóm>-<bậc>` + giữ legacy ngữ nghĩa (`--primary`…)? | **(a)** giữ 2 tầng + **20 legacy alias** trỏ primitive; **không** đổi `--color-*` | §3.1/§3.2/§3.3 | **`D-344` (TẠM CHỐT N125)** |
| **UI-42-Q5** | Có thêm `--radius-md`/`--radius-lg` (10/12px)? | **(a)** **không** — chỉ `--radius-sm:6px`/`--radius:8px`/`--radius-full`; có bên gọi thật thì thêm 1 dòng | §3.6 | **`D-344` (TẠM CHỐT N125)** |
| **UI-42-P2-#1** | Phạm vi theme tối so với `.nh-*` (docrev vòng 1) | **(a)** tối **chỉ** `packages/ui`; `.nh-*` light-only tới `WP-51`; **không** bật `data-theme="dark"` app-wide trước `WP-51`; `ThemeProvider` cờ tối **mặc định TẮT** | §4.2, BR-17, header, §6 | **`D-344` (TẠM CHỐT N125)** |
| **UI-42-P2-#2** | `--warning-soft-2` thiếu ở tối (docrev vòng 1) | **(a)** thêm 2 primitive vàng tối (`--nh-yellow-300/950`) + mapping tối + hàng §3.10; **giữ** cả 2 biến thể chip vàng | §3.2, §3.3, §3.10, §6 | **`D-344` (TẠM CHỐT N125)** |

**Không còn câu mở.** `AQ3/AQ8/AQ9` xác nhận ở `D-344`; Q1–Q5 + P2-#1/#2 đã TẠM CHỐT. Việc chuyển `U44-n` (thẩm mỹ nút chính (b)/(c), mật độ/ô bảng) là **hàng riêng**, không phải câu mở của `WP-42`.

---

## Phụ lục A — Bằng chứng & công cụ (phiên N125)

- `Read`/`gitnexus context` `apps/admin-web/app/globals.css` (token `:9-30`, `.nh-btn/-primary/-input/-table/-card`, `@media print :133-151`, hardcode `#fff` `:54,67,81,104`, `border: var(--border)` `:53,79,105,111`).
- `Read` `packages/ui/src/tokens/{tokens,theme}.css` (rỗng, `D-330` (G)) · `docs/ui/01-kien-truc-ui.md` §3 §6 §7 §12 · `docs/ui/00-kiem-ke.md` §5 §6 §7 §8 ·
  `docs/nhanh/01-khao-sat-nhanh-vn.md` §2.1–§2.2 · `docs/nhanh/04-web-admin-nextjs.md` §3 · `docs/nhanh/decisions.md` `D-327`/`D-329`/`D-330`/**`D-344`**.
- **Tính tương phản:** công thức WCAG 2.1 chạy trong phiên bằng `awk` (shell vai `ux` = read; không ghi tệp): mọi con số ở §2.1/§3.10 **đã tính**, không suy đoán.
  Cặp mới `--warning-soft-2` tối `#FDE047` trên `#422006` = **11.06** (vòng 2, N125); đối chứng `--nh-amber-300 #FCD34D` trên `--nh-amber-950 #4A2B12` = 8.85 (khớp số cũ ⇒ công thức đúng).
- **Vòng 2 (N125) áp `D-344`:** Q1=(a)/Q2=(b)/Q3=(a)/Q4=(a)/Q5=(a); P2-#1 dark-scoping (§4.2, BR-17); P2-#2 thêm `--nh-yellow-300 #FDE047` + `--nh-yellow-950 #422006` + hàng §3.10. Sửa 5 P3 docrev (số dòng `globals.css` +1, "9 điểm", tách M-14, BR-01 lệnh chạy được, `--border-strong` thuộc `WP-44`).
- **Chưa xác minh:** peer `vite` của `@storybook/nextjs-vite 10.6.9` (thuộc `U42-2`, `D-329` đường lùi `react-vite`); số hex chính xác phải thay ở `M-16` (thuộc `WP-44/51`, ngoài phạm vi token).

# UI-45 — Pattern dữ liệu: bảng, lọc, phân trang, thanh hành động + mẫu trang danh sách/chi tiết

- **Mã:** `UI-45` · **Trạng thái:** `Draft`
- **Ngày:** 30/11/2026 · **Người soạn:** vai `ux` (phiên N144, nhánh `feat/ui-wp45-bang-loc`, hàng `U45-1`, chuỗi `ui-1`).
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`) · `D-344` (token v2, theme tối **chỉ** `packages/ui`) · `D-356` (nút chính sáng
  `#047857`; font Storybook `@fontsource/inter@5.3.0`) · `D-352` (badge đếm dùng `--badge-count-bg-aa`) · `D-353` (hợp đồng nhãn
  `labels`) · `D-357` (12 primitive bổ sung; `Table`/`Card`/`DescriptionList` là nền của pattern này) · `D-358` (duyệt Storybook;
  `nhanhGoc` của chuỗi = `main`) · danh mục thành phần [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) §1.2–§1.3 ·
  primitive [`04-primitive.md`](04-primitive.md) §3.1 §4 §5 §6 + [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §1.4
  (BR-30…BR-40) · token [`02-token.md`](02-token.md) §3 §4 §6 · i18n [`03-i18n.md`](03-i18n.md) §5.3 §6.1 · kiến trúc
  [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §3 §5.2 §8 §9 · kiểm kê [`00-kiem-ke.md`](00-kiem-ke.md) §4 (P-01…P-15) §6
  (A-01…A-22) · số đo Nhanh [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2 §4.1–§4.2b · bản đồ component
  [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §3.3 §5 · hàng `U45-1` của
  [`bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md).
- **Phạm vi dùng:** `ds` dựng ở `U45-2` (pattern gốc) và `U45-2b` (phần bổ sung + 2 mẫu trang); `qa`/`a11y`/`rev` kiểm ở `U45-3`;
  `ops` dựng cổng ngân sách bundle ở `U45-4`.
- ⚠️ **Đặc tả, không phải mã.** Phiên N144 **0 tệp code đổi**. Số đo Nhanh dẫn `01` §2 / `04` §3; số chưa đo ghi rõ
  "chưa đo — đề xuất". Tỉ lệ tương phản ở §3.15 **đã tính bằng công thức WCAG 2.1** trong phiên N144 (3 chữ số thập phân).
- 🔒 **Ranh giới tầng.** T2 pattern nằm ở `packages/ui/src/patterns/`, chỉ phụ thuộc T0 token + T1 primitive + thư viện headless.
  Pattern **không** import `next/*`, `next-intl`, `@ecommerce/api-client`, `@/`, **không** đọc cookie/localStorage ngoài adapter
  `storage` (mặc định `window.localStorage`, §6). **`DataTable`** nhận `columnStorageKey` (BR-04); **`FilterBar`** nhận `storageKey`
  cho bộ lọc đã lưu (BR-12); `ColumnChooser` **không** có `storageKey` — nó chỉ là UI chọn cột controlled (§6.6).
- 🔒 **State trên URL (`nuqs`) + Server Component thuộc `arch`** (cùng hàng `U45-1`, mục `arch`). Tệp này mô tả **hành vi**
  (tham số URL nào tồn tại, quay lại/tiến tới ra sao) và **hợp đồng state** của pattern (controlled: `state` + `onStateChange`);
  **không** chốt thư viện, **không** chốt cách nối URL.
- 🔒 **Bản ghim gói KHÔNG do tệp này chốt.** `@tanstack/react-table`, `@tanstack/react-virtual`, `nuqs` đang chờ `decider`
  ghim (tên + bản chính xác + gzip + đường lùi) theo `ui-pipeline` §1.4. Tệp này chỉ nêu **ràng buộc API** + ngân sách.
- 🔒 **Theme tối CHỈ áp `packages/ui`** (`D-344` P2-#1). Pattern đọc token ngữ nghĩa nên đúng ở cả hai theme; story tối nằm
  trong Storybook, **không** phải route. `apps/admin-web` vẫn phát sáng tới `WP-51`.
- **Không chuyển màn nào ở `WP-45`** (hàng `U45-2`/`U45-2b` chỉ dựng pattern + story dữ liệu giả). Vì vậy **0 ảnh route đổi**
  (§7). Chuyển màn dùng pattern này là `WP-47` trở đi.

Cách đọc: mỗi mục dưới đây là **hợp đồng** để `ds` dựng. Token dẫn bằng **tên**; hex chỉ xuất hiện khi trích số đo Nhanh hoặc
bảng tương phản đã tính. Danh sách BR ở §1.4 là nguồn duy nhất cho testplan (`U45-3`).

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Dựng **14 pattern T2 + 2 mẫu trang** ở `packages/ui`, ghép từ 36 primitive `WP-44`, để `WP-47`…`WP-50` chuyển 15 màn danh sách
   và 5 màn chi tiết **không tự viết lại** bảng/lọc/phân trang (gốc của P-01…P-12).
2. Vá **nợ a11y đọc-code-thấy-được**: A-04/A-05 (ô trong bảng dòng có nhãn), A-08 (phân trang `aria-disabled` vẫn bấm),
   A-09 (tab thiếu `aria-current`), A-15/không áp dụng, A-16 (bảng nhóm theo ngày), A-19 (tải có `role=status`).
3. Giữ **ngữ nghĩa bảng thật** (`<table>`/`<th scope>`/`<caption>`), không biến mọi bảng thành `div role=grid`.
4. Giữ **URL/tham số/selector hiện có** khi về sau chuyển màn: pattern **controlled**, app nối URL; 0 tên tham số mới đè tên cũ
   (`q`, `status`, `page` đang chạy ở `product/item`).
5. Mọi pattern **0 chuỗi tiếng Việt, 0 `next-intl`**, chỉ nhận `labels` (D-353); mọi màu/cỡ/khoảng cách qua token (D2).
6. Đo được: 1000 dòng cuộn 60 fps (ảo hoá ≥ 200), bundle trang danh sách < 200 KB gzip (`nextjs-admin-rules` §5), axe 0.

### 1.2 Trong phạm vi — 14 pattern + 2 mẫu trang

| # | Thành phần | Mã nguồn | Tầng | Hàng dựng | Ghi chú |
|---|---|---|---|---|---|
| 1 | `DataTable` (sort, chọn dòng, ẩn/hiện cột, cột cố định, dòng tổng, mật độ, virtual, 3 trạng thái) | P-01 | T2 | `U45-2` | nền `Table` của `04b` |
| 2 | `DataTable` chế độ `grouped` (header nhóm + dòng con) | A-16 | T2 | `U45-2b` | cùng folder `DataTable`, story riêng |
| 3 | `Pagination` kiểu Nhanh (20/50/100) | P-04 | T2 | `U45-2` | sửa A-08 |
| 4 | `FilterBar` (ô pill, select, khoảng ngày, `Lọc`, `Xoá lọc`, `Lưu bộ lọc`) | P-03 | T2 | `U45-2` | `DateRange` của `WP-46` thay sau |
| 5 | `PageHeader` | P-02 | T2 | `U45-2` | Breadcrumb + tiêu đề + hành động |
| 6 | `PageTabs` có badge | P-02, A-09 | T2 | `U45-2` | `aria-current="page"` |
| 7 | `BulkActionBar` | P-06 | T2 | `U45-2` | chỉ hiện khi `selected > 0` |
| 8 | `ColumnChooser` | `04` §3.3 | T2 | `U45-2` | nhớ cột do `DataTable` (`columnStorageKey`, BR-04) |
| 9 | `EditableGrid` / `LineItems` | A-04/A-05 | T2 | `U45-2b` | ô SL/giá/CK có nhãn; Enter/Tab |
| 10 | `DetailLayout` (main 2/3 + rail 320px sticky) | P-12 | T2 | `U45-2b` | 1024px xếp dọc |
| 11 | `StatCard` / KPI | P-11 | T2 | `U45-2b` | số tabular, so sánh kỳ, sparkline tuỳ chọn, bấm được |
| 12 | `ExportButton` (CSV BOM `;`) | P-08, `acc-001` | T2 | `U45-2b` | Excel mở trực tiếp; **không** `.xlsx` |
| 13 | `Timeline` / `ActivityLog` | `sal-003`, `shp-002`, audit | T2 | `U45-2b` | `<ol>` + `<time>` |
| 14 | `TreeView` + `TreeSelect` | `cat-002`, `pro-002` | T2 | `U45-2b` | bàn phím mũi tên, chọn 1/nhiều |
| 15 | `Templates/CRUD/DanhSach` | `00b` §1.3 | mẫu | `U45-2b` | 20/1000 dòng; tải/rỗng/lỗi |
| 16 | `Templates/ChiTiet` | `00b` §1.3 | mẫu | `U45-2b` | tab động theo trạng thái + rail |

Cấu trúc thư mục dự kiến: `packages/ui/src/patterns/<Tên>/<Tên>.tsx` + `.css` + `.stories.tsx` + `.test.tsx` (colocate, `01` §4.5);
mẫu trang ở `packages/ui/stories/Templates/{CRUD/DanhSach,ChiTiet}.stories.tsx`; xuất qua **một** `src/index.ts` (BR-23 của `04`).

### 1.3 Ngoài phạm vi

- `AppShell`, `CommandPalette`, `PermissionGate`, skip-link — `WP-47`; `EmptyState`/`ErrorState`/`Skeleton` theo trang,
  `MoneyInput`/`QuantityInput`/`DateRange`/`FormField` đầy đủ — `WP-46`. Pattern dùng **bản tối thiểu nội bộ** cho 3 trạng thái
  (BR-09) và ô nhập thô dạng chuỗi (BR-17), thay bằng primitive của `WP-46` khi có.
- Form kit `react-hook-form`/`zod`, `ImportWizard`, `Wizard`, `CascadeSelect`, `TemplateEditor` — `WP-46`.
- Chart StackedBar/LineChart/Donut, print, barcode/QR — `WP-49`; `StatCard` chỉ có **sparkline SVG tuỳ chọn**, không thư viện chart.
- **Không** chuyển màn, **không** sửa `.nh-*`, `apps/admin-web/**`, `messages/**`, `e2e/**`, `schema.d.ts`.
- **Không** chốt gói (TanStack/virtual/nuqs) — chờ `decider`; **không** thêm gói nào khác.
- **Không** đổi hướng thẩm mỹ: nút chính xanh lá (`--action-primary`), tab/link active xanh dương, Inter 14px, Phosphor.

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**; lệnh dùng Git Bash từ gốc repo. Các lệnh kiểm tệp
`packages/ui/src/patterns/**` chỉ có nghĩa **sau khi** `U45-2`/`U45-2b` dựng xong (thư mục chưa tồn tại ở `U45-1`). Số BR: **34**.

- **BR-01 (Phạm vi 14 + 2).** Đúng 14 pattern ở §1.2 (mục 1–14; `TreeView` và `TreeSelect` tính **2** thành phần nhưng chung folder
  `TreeView`; `DataTable grouped` chung folder `DataTable` ⇒ **13 thư mục**) + 2 story mẫu trang. Không pattern ngoài danh sách.
  Kiểm (đếm thư mục + đủ 14 tên export, không đếm tệp story):
  ```bash
  find packages/ui/src/patterns -mindepth 1 -maxdepth 1 -type d | wc -l   # = 13
  for n in DataTable Pagination FilterBar PageHeader PageTabs BulkActionBar ColumnChooser \
           EditableGrid DetailLayout StatCard ExportButton Timeline TreeView TreeSelect; do
    grep -q "\b$n\b" packages/ui/src/index.ts || { echo "thiếu export $n"; exit 1; }
  done
  ls packages/ui/stories/Templates/CRUD/DanhSach.stories.tsx packages/ui/stories/Templates/ChiTiet.stories.tsx
  ```
  (Mỗi thư mục vẫn **phải** có ≥ 1 `*.stories.tsx` + ≥ 1 `*.test.tsx` theo BR-28, nhưng **số tệp ≠ số thành phần** — không dùng
  đếm tệp làm oracle phạm vi.)
- **BR-02 (Sort + `aria-sort`).** Sort **một cột** (không đa cột v1): bấm header đi `asc → desc → không sắp xếp`; **chỉ** cột đang sắp
  xếp mang `aria-sort="ascending|descending"`, cột sortable chưa chọn **không** có thuộc tính, cột `sortable=false` không có nút;
  header sortable là `<button>` có tên truy cập "Sắp xếp theo {tên cột}" (nhãn `labels.sortAsc/sortDesc/sortNone` khi cần), icon mũi
  tên **không phải** chỉ báo duy nhất. Kiểm: Vitest `getByRole("columnheader")` có `aria-sort` đúng sau `user-event.click` và
  **không** có ở cột khác; `axe` 0.
- **BR-03 (Chọn dòng).** Cột chọn đầu bảng: checkbox mỗi dòng (`aria-label` = `labels.selectRow(rowLabel)`), checkbox đầu bảng 3
  trạng thái (`unchecked|checked|indeterminate` qua `aria-checked="mixed"`), tên "Chọn tất cả trang". **Chọn tất cả trang**
  chỉ chọn dòng **trang hiện tại**; chọn lẻ cộng dồn. Lựa chọn **giữ khi đổi trang** (theo `rowKey`), không giữ khi đổi
  bộ lọc/tab (xóa lựa chọn, tránh tác động nhầm). Khi cả trang được chọn và `total > selected`, hiện dòng gợi ý
  `labels.selectAllMatching(total)`; bấm ⇒ `selectionScope="allMatching"` **chỉ khi** caller bật `allowSelectAllMatching`
  (mặc định tắt). Kiểm: Vitest chọn 2 dòng → đổi trang → vẫn 2; đổi `status` → 0; `axe` 0.
- **BR-04 (Ẩn/hiện + nhớ cột).** `ColumnChooser` bật/tắt từng cột `hideable`; **không cho ẩn hết** (tối thiểu 1 cột dữ liệu còn
  hiện); cột `pinned` **không** ẩn được (checkbox disabled + giải thích). Lưu **`localStorage`** (đề xuất — xem §8 Q1) qua prop
  `columnStorageKey` (+ adapter `storage`) do app cấp, giá trị `string[]` các `key` hiện; đọc lỗi/khác kiểu ⇒ bỏ qua, dùng mặc định
  (không làm sập bảng).
  Cột lạ (đã xoá khỏi định nghĩa) bị lọc bỏ. Kiểm: Vitest mock `storage` lưu/đọc; jsdom `localStorage.clear()` ⇒ mặc định; 0 cột ⇒
  giữ ≥ 1; `axe` 0.
- **BR-05 (Cột cố định).** `pinned: "left" | "right"` tối đa **2 trái + 1 phải**; `position: sticky` với `left/right` tính từ
  độ rộng cột; nền cột ghim = `--surface`, hover = `--surface-row-hover`, dòng chọn = `--primary-soft`; vạch phân cách
  `--border-strong` **+** `--shadow-sm` khi cuộn ngang (chỉ báo **không chỉ** bằng màu). Header ghim `z-index` trên thân.
  Cuộn ngang vẫn thấy cột ghim đứng yên. Kiểm: Playwright cuộn `scrollLeft` rồi đo `boundingBox().x` của ô ghim không đổi;
  `axe` 0.
- **BR-06 (Dòng tổng).** `summary` khai báo theo cột (`sum|count|fn`) ⇒ render `<tfoot>` một dòng, nhãn ô đầu
  `labels.totalRow` ("Tổng"), số **tabular + căn phải**; tổng tính trên **toàn bộ dòng đã nạp** (trang hiện tại) và **ghi rõ**
  phạm vi trong caption khi ảo hoá ("trang này"). Không có `summary` ⇒ không render `<tfoot>` (không hiện dòng trống). Kiểm:
  Vitest `getByRole("row")` trong `tfoot` + giá trị đúng; đổi trang ⇒ tổng đổi theo trang.
- **BR-07 (Mật độ).** `density="comfortable|compact"` (mặc định `comfortable`): chỉ đổi `--row-h` 52→40 và `--control-h` 36→32;
  **giữ** padding ô `--table-cell-py/px` 8/20 và thang chữ (`AQ9`, `02` §3.11). Ẩn/hiện cột, sort, chọn, virtual **không** đổi
  hành vi theo mật độ. Kiểm: Playwright đo `boundingBox().height` dòng = 52/40; `getComputedStyle(padding)` ô = 8px/20px cả hai.
- **BR-08 (Virtual ≥ 200).** Bật ảo hoá khi `rows.length >= virtualThreshold` (mặc định **200**, đề xuất — §8 Q2) **hoặc** khi
  caller bật `virtual`; `rowHeight` đọc `--row-h`. Giữ `<table>` thật: `aria-rowcount` = số dòng + header, `aria-rowindex`
  1-based trên mỗi dòng render; dòng đệm là `<tr aria-hidden="true">`. Header sticky vẫn dính. Story `1000Rows` chạy **3 lượt
  độc lập** (cùng kịch bản 1000 dòng, cùng viewport); **mỗi lượt** đo Playwright `requestAnimationFrame` (`U45-3`) xét
  **median** frame ≤ 16,7 ms **và** **max** ≤ 25 ms (`D-414`); story **đạt** khi **≥ 2/3 lượt đạt** (`D-415`), in đủ
  median/max/p95 của cả 3 lượt — p95 để theo dõi nhưng **không** chặn; ngưỡng 16,7/25 **không** đổi. Chọn/sort/ẩn cột
  hoạt động trên dòng ảo.
  Kiểm: story `1000Rows`; Playwright đo; `axe` 0.
- **BR-09 (Ba trạng thái, rỗng ≠ lỗi).** `loading`: skeleton 5 dòng (mặc định) + `aria-busy="true"` trên container +
  `role="status"` đọc `labels.loading`; skeleton `aria-hidden`. `empty` (0 dòng, không lọc) khác `emptyFiltered` (0 dòng do lọc —
  có nút `labels.clearFilters`). `error`: khối `role="alert"` + `labels.error` + mã `problem+json` (nếu có) + nút
  `labels.retry` gọi `onRetry`. Không dùng `error` cho rỗng và ngược lại. Kiểm: Vitest 3 trạng thái có nội dung/vai trò khác
  nhau; `axe` 0; không hiện dòng tổng khi rỗng/lỗi.
- **BR-10 (Pagination 20/50/100).** Chọn cỡ trang `20|50|100` (mặc định **20** — §8 Q5); hiển thị `1–20 / 158` ở
  `labels.range(from,to,total)`; Trước/Sau là `<button>` **`disabled` thật** ở biên (không `aria-disabled` trên `<Link>` —
  vá A-08), `labels.prev/next`; đổi trang/cỡ trang gọi `onPageChange`/`onPageSizeChange` (pattern **không** tự điều hướng).
  `total=0` ⇒ `labels.range(0,0,0)` **phải render `0 / 0`** (khoảng rỗng là `0 / 0`, **không** phải `0–0 / 0`) + hai nút disabled. Vùng tóm tắt `aria-live="polite"`. Kiểm: Vitest `toBeDisabled()` ở trang 1/trang cuối;
  chọn 50 ⇒ callback `50`; `axe` 0.
- **BR-11 (FilterBar).** Một hàng (wrap khi hẹp): ô pill (`--radius-full`, cao `--control-h`, viền `--border-strong`), `Select`,
  khoảng ngày (2 ô hoặc `DatePicker mode="range"`), nút **`Lọc`** `Button variant="primary"`, `Xoá lọc` `Button variant="ghost"`,
  `Lưu bộ lọc` `DropdownMenu`. Gửi bằng **`Enter`** trong ô văn bản hoặc bấm `Lọc`; **không** tự gửi khi gõ (không debounce v1) để
  tránh bão request và khớp hành vi Nhanh. `onSubmit(filters)` nhận **giá trị đang nhập** (pending), không phải giá trị đã áp.
  Hiện số đã áp `labels.appliedCount(n)` và tổng kết quả ở phải nếu caller truyền. Có fallback `<form method="get">` khi
  `asForm` bật (JS lỗi vẫn lọc được). Kiểm: Vitest Enter gọi `onSubmit` 1 lần; gõ không gọi; `axe` 0 (mọi ô có nhãn).
- **BR-12 (Lưu bộ lọc).** `savedFilters` do caller cấp (`{id,name,filters}[]`); chọn ⇒ `onApplySaved(filters)`; `Lưu bộ lọc hiện tại`
  mở `Dialog` nhập tên (không `window.prompt` — A-07), xác nhận ⇒ `onSaveFilter(name, filters)`; xoá có `AlertDialog` xác nhận.
  V1 lưu **`localStorage`** qua prop `storageKey` (đề xuất — §8 Q3); không đồng bộ thiết bị. Trùng tên ⇒ cho phép ghi đè có xác nhận.
  Kiểm: Vitest lưu/áp/xoá; Dialog có focus trap + Esc (dùng `Dialog` `WP-44`); `axe` 0.
- **BR-13 (PageHeader + PageTabs).** Header: Breadcrumb (tuỳ chọn) + tiêu đề `--font-size-2xl`/`--fw-semibold` +
  `letter-spacing: var(--tracking-tight)`, mô tả `--text-muted-strong` 13px, hành động phải (nút chính **một**). Tab: cao
  `calc(var(--control-h) + 2px)` = 38 comfortable / 34 compact (D-354), chữ 14/500, **active** chữ `--link-text` (AA 4.90) +
  gạch chân 2px `--link`, không active `--text`; `badge` = `CountBadge` `--badge-count-bg-aa` (4.90), `count=0` chữ xám
  `--text-muted-strong` (AA **6.92** trên `--surface-alt`, §3.15); tab là **link điều hướng** trong `<nav aria-label>`, mục hiện tại `aria-current="page"` (vá A-09; **không**
  `role=tab` — §2.2 mục 3). Kiểm: Vitest `aria-current` đúng 1 mục; badge 0 vẫn render; `axe` 0.
- **BR-14 (BulkActionBar).** Chỉ render khi `selectedCount > 0` (trước đó không chiếm chỗ); hiện `Đã chọn N` + `Bỏ chọn` +
  các hành động (nút/dropdown); hành động phá huỷ cần `AlertDialog`; trong lúc chạy: disable + `aria-busy`, chống bấm lặp
  (`nextjs-admin-rules` F7). Kết quả trả về **tách 3 loại**: thành công / bỏ qua (không đúng trạng thái) / lỗi — không gộp
  `bỏ qua` vào `lỗi` (tiền lệ `BillTable`). `Esc` khi thanh đang focus ⇒ prop `onClear` (§6.5; không đóng trang). Kiểm: Vitest
  hiện/ẩn theo `selectedCount`; Esc gọi clear; double-click chỉ gọi 1 lần; `axe` 0.
- **BR-15 (ColumnChooser).** `Popover` (không `Dialog`) chứa danh sách `Checkbox` theo thứ tự cột, mỗi mục có nhãn cột;
  `Đặt lại` về mặc định; đóng khi click ngoài/Esc, **trả focus** về nút mở (BR-09 `04`); không cho ẩn hết (BR-04); có ô tìm
  khi > 10 cột. Nút mở là `IconButton` (`aria-label` `labels.title`). Kiểm: Vitest focus trả về trigger; checkbox disabled ở
  cột ghim; `axe` 0.
- **BR-16 (DataTable `grouped` — A-16).** `groupBy(row) => {key,label}`; mỗi nhóm là **một `<tbody>` riêng** với dòng đầu
  `<th scope="rowgroup" colSpan={n}>` (label + số dòng); dòng con giữ nguyên `<td>`. Header nhóm **có quan hệ** với dòng con
  (sửa A-16), không phải `<tbody>` rời rạc. Nhóm gập/mở bằng nút `aria-expanded` (mặc định mở); sort áp **trong** nhóm; chọn
  tất cả trang chọn cả dòng con; tổng ở `<tfoot>` toàn bộ. Kiểm: Vitest `rowgroup` header + `aria-expanded`; `axe` 0.
- **BR-17 (EditableGrid / LineItems).** Thêm/xoá dòng (nút `labels.addRow/deleteRow`, `aria-label` có số dòng); ô sửa trực tiếp
  là `<input>` **có nhãn** `labels.cell(col,row)` (hoặc `aria-labelledby` tới header cột + `th scope=row` của dòng) — vá
  A-04/A-05; giá trị **chuỗi** (không nuốt `1,5`/`1.5`), định dạng khi blur qua `formatCell`; cột SL/giá/chiết khấu
  `numeric` (tabular, căn phải); dòng tổng = `tfoot`; **`Enter`** sang ô cùng cột dòng kế (dòng cuối ⇒ thêm dòng nếu
  `enterCreatesRow`), **`Tab`/`Shift+Tab`** theo thứ tự ô, **`Esc`** hoàn nguyên ô đang sửa; lỗi ô `aria-invalid` + chữ
  `--danger-on-soft`. Dòng có `lineKey` ổn định. Kiểm: Vitest Enter/Tab/Esc + nhãn ô; `axe` 0; `tsc` âm khi thiếu `labels`.
- **BR-18 (DetailLayout — P-12).** Grid `minmax(0,1fr) 320px`, gap `--space-4`; rail `position: sticky`, `top: --space-4`,
  `max-height: calc(100vh - …)` + `overflow:auto`; ≤ 1024px xếp **một cột**, rail bỏ sticky (thứ tự: main trước, rail sau);
  main chứa `Card`/`DescriptionList`, rail chứa hành động/timeline. Không đổi kích thước theo viewport khác. Kiểm: Playwright
  đo rail = 320 ở 1280/1440; ở 1024 rail xuống dưới, không tràn ngang; `axe` 0.
- **BR-19 (StatCard — P-11).** `Card` + nhãn 13/500 `--text-muted-strong`, giá trị `--font-size-3xl` (24) hoặc
  `--font-size-4xl` (26) / `--fw-semibold` + `font-variant-numeric: var(--font-variant-numeric)`; so sánh kỳ: chip
  `--success-soft`/`--success-on-soft` (7.29) hoặc `--danger-soft`/`--danger-on-soft` (7.60) hoặc
  `--surface-alt`/`--text-muted-strong` (6.92) + **mũi tên + dấu +/− + chữ** (không chỉ màu); `href` ⇒ cả thẻ là link, focus
  ring, hover `--shadow-md`; sparkline **tuỳ chọn** SVG `aria-hidden` + mô tả `labels.sparklineAlt` và bảng số thay thế
  (visually-hidden); `loading` ⇒ skeleton giá trị. `delta` = 0 ⇒ "không đổi". Kiểm: Vitest không có `href` ⇒ không `<a>`; có ⇒
  role link; `axe` 0.
- **BR-20 (ExportButton — P-08, `acc-001`).** Xuất **CSV** (định dạng **Excel mở trực tiếp**): UTF-8 **BOM `﻿`**, phân cách
  **`;`**, xuống dòng **CRLF**, bọc **mọi** ô bằng `"` và nhân đôi `"` bên trong; tên tệp `<screen>-YYYY-MM-DD.csv`; cột xuất =
  **cột đang hiện**, theo **bộ lọc đang áp**; nếu có lựa chọn dòng và `scope="selection"` ⇒ chỉ dòng chọn (mặc định
  `scope="filtered"`); giá trị thô (tiền không ký hiệu, ngày `dd/MM/YYYY`, số lượng 3 lẻ) qua `csvValue` của cột; `0` dòng ⇒
  **disabled**; đang xuất ⇒ `loading` + `aria-busy`, chống bấm lặp; **`.xlsx` thật không** hỗ trợ (cần `D-xx` + gói — §8 Q8). Kiểm: Vitest tách `Blob.text()` khẳng định
  BOM/`;`/CRLF/quote; `axe` 0.
- **BR-21 (Timeline / ActivityLog).** `<ol>` ngữ nghĩa; mỗi mục: `<time dateTime>` (`dd/MM/YYYY HH:mm`), người/thực thể, hành
  động, tông `info|success|warning|danger` với **icon + nhãn chữ** (không chỉ màu); đường nối `--border` (trang trí), chấm tông
  `--<tone>-soft`/`--<tone>-on-soft`; `loading` skeleton 3 mục; `empty` `labels.empty`; `error` `role=alert` + `onRetry`;
  `onLoadMore` + `labels.loadMore` khi còn. Kiểm: Vitest `<time>` có `dateTime`; 3 trạng thái; `axe` 0.
- **BR-22 (TreeView / TreeSelect).** `role="tree"` + `role="treeitem"`, `aria-expanded` (node có con), `aria-level`,
  `aria-selected` (single/multiple theo `selectionMode`) hoặc `aria-checked` khi `checkable`; bàn phím: `↓/↑` node kế/trước,
  `→` mở hoặc vào con, `←` gập hoặc về cha, `Home/End`, `*` mở cùng cấp, gõ chữ typeahead, `Enter/Space` chọn, `Ctrl+Space`
  bỏ chọn; `TreeSelect` = `TreeView` trong `Popover` + trigger hiện tóm tắt ("3 danh mục"), focus trap + Esc trả focus; dữ liệu
  qua `nodes`/`loadChildren` **props** (không gọi API); `loading/empty/error` riêng; không có node chọn ⇒ `labels.placeholder`.
  Kiểm: Vitest ma trận phím + `aria-expanded/level`; `axe` 0; `tsc` âm khi thiếu `labels`.
- **BR-23 (Mẫu `Templates/CRUD/DanhSach`).** Ghép đúng thứ tự Nhanh: `PageHeader` → `PageTabs` → `FilterBar` → (toolbar phải:
  `1–20 / N` · `Pagination` · `ColumnChooser`) → `BulkActionBar` (khi chọn) → `DataTable` (dòng tổng) → `Pagination` đáy.
  Story bắt buộc: `20Rows` (comfortable, sáng), `1000Rows` (virtual), `Loading`, `Empty`, `EmptyFiltered`, `Error`; tối +
  compact qua toolbar. Có `ExportButton` và hành động chính "Thêm mới". Kiểm: story render 6 trạng thái; `axe` 0 mỗi story.
- **BR-24 (Mẫu `Templates/ChiTiet`).** `PageHeader` + tab **động theo trạng thái** (caller truyền `tabs`; tab ẩn khi trạng thái
  không áp dụng — vd đơn tự vận chuyển ẩn "Lịch trình") + `DetailLayout` (main: `DescriptionList` + `Card`; rail: `Timeline` +
  hành động) + `Breadcrumb`. Story: `DonHang` (5 tab), `PhieuKho` (2 tab), `Loading`, `Error`; tối + compact. Kiểm: story
  render; đổi `tabs` prop ⇒ tab đổi; `axe` 0.
- **BR-25 (i18n — 0 chuỗi vi, 0 `next-intl`).** Pattern **0** chuỗi tiếng Việt trong `*.tsx`/`.css` (trừ story/test) và **0**
  import `next-intl`/`useTranslations`/`useLocale`. Mọi nhãn qua object `labels` (D-353), prop nội dung/ARIA của một instance là
  prop rời. Kiểm (kỳ vọng 0 sau khi lọc comment):
  ```bash
  rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/patterns -g '*.tsx' -g '*.ts' \
     -g '!*.stories.tsx' -g '!*.test.tsx' -g '!*.test.ts'
  rg -n 'next-intl|useTranslations|useLocale' packages/ui/src/patterns   # 0
  ```
- **BR-26 (Chỉ token; 0 hex/rgb).** Ngoài `packages/ui/src/tokens/` **0** hex/rgb/rgba trong pattern; **0** `var(--nh-*)`;
  **0** alias legacy bị cấm (`--primary*`, `--success-hover`, `--success-active`, `--bg-*`, `--sidebar-*`, `--topbar-bg`).
  Được dùng token ngữ nghĩa công khai như `04` §3.1 whitelist + `--table-*`, `--row-h`, `--control-h`. Kiểm:
  ```bash
  grep -REn '#[0-9a-fA-F]{3,8}|rgba?\(' packages/ui/src/patterns | wc -l   # 0
  grep -R "var(--nh-" packages/ui/src/patterns | wc -l                    # 0
  ```
- **BR-27 (Không đổi route/API/gói phụ thuộc).** `WP-45` chỉ thêm tệp trong `packages/ui`; **0** tệp `apps/admin-web/**`,
  `e2e/**`, `messages/**`, `packages/api-client/schema.d.ts` đổi; **0** import `next/*`, `nuqs`, `@ecommerce/api-client`, `@/`
  trong `packages/ui/src/patterns`; `pnpm gen:api` rồi `git diff --exit-code packages/api-client/schema.d.ts` **rỗng**. Mọi
  pattern forward `...rest` (gồm `data-testid`, `aria-*`, `id`) xuống phần tử gốc. Không chuyển màn ⇒ 0 selector đổi.
- **BR-28 (Story + test + axe).** Mỗi pattern có story **sáng/tối/compact** (toolbar hoặc `AllStates`) + `*.test.tsx` Vitest +
  Testing Library + `jest-axe`; `expect(container).toHaveNoViolations()` cho **cả** sáng/tối; 0 vi phạm serious/critical.
  `pnpm --filter @ecommerce/ui build-storybook` exit 0; số ca test **chỉ tăng**. Mẫu trang có story riêng + axe.
- **BR-29 (Ngân sách, virtual tải muộn).** `@tanstack/react-virtual` (khi được ghim) **chỉ** nạp bằng `import()` động khi vượt
  ngưỡng ảo hoá ⇒ bảng 20 dòng **không** kéo mã ảo hoá. Pattern **không** import chart/editor/rich-text. Trang danh sách (20
  dòng) < **200 KB gzip** JS khi chuyển màn (`nextjs-admin-rules` §5, `01` §8); ở `U45-3` đo chunk `DataTable` qua build
  Storybook và ghi số; vượt ⇒ đỏ. Không kéo T3 (`@/lib`, API client) vào gói.
- **BR-30 (AA theme sáng + tối; compact).** Mọi cặp **dùng cho chữ** ở §3.15 đạt ≥ 4.5:1; mọi cặp **dùng cho ranh giới/UI** đạt
  ≥ 3:1; các cặp ghi "KHÔNG dùng" trong bảng **bị cấm** (vd `--text-muted`/`--surface-app` 4.43, `--success` làm chữ 3.77).
  Theme tối **0 ngoại lệ**; trạng thái chọn/lỗi/sort **không chỉ** bằng màu (có icon/chữ/`aria-*`). Compact chỉ đổi
  `--row-h`/`--control-h` (BR-07). Kiểm: axe `color-contrast` = 0 ở cả hai theme + `a11y` đối chiếu §3.15.
- **BR-31 (Màn hẹp).** ≥ 1280px là chính; **1024px không vỡ**: `FilterBar` wrap 2 hàng, bảng cuộn ngang (cột ghim vẫn dính),
  `DetailLayout` xếp dọc, `PageTabs` cuộn ngang (không cắt chữ), `BulkActionBar` wrap. **Không** tự ẩn cột theo viewport (mất dữ
  liệu âm thầm) — chỉ người dùng ẩn qua `ColumnChooser`. Kiểm: Playwright 1024×800 không có `scrollWidth > clientWidth` ở
  body; `axe` 0.
- **BR-32 (Quyền: ẩn ≠ kiểm).** Pattern **không** biết quyền, **không** gọi `requirePermission`; caller ẩn/disable hành động.
  Hành động gửi server **luôn** kiểm quyền phía server (`nextjs-admin-rules` F9). `BulkActionBar`/`ExportButton` **không** tự
  suy quyền từ dữ liệu. Kiểm: `rg 'permission|requirePermission|Can' packages/ui/src/patterns` = 0; `rev` đối chiếu.
- **BR-33 (Hợp đồng state; pattern không đọc URL).** `DataTable`/`Pagination`/`FilterBar`/`PageTabs` **controlled**: mỗi pattern nhận
  **prop lẻ** (`page`, `pageSize`, `sort`, `filters`…) + callback (`onPageChange`, `onSortChange`…), **không** nhận cả object; pattern
  **không** import `nuqs`/`next/navigation`. **`TableState` là kiểu của app; pattern chỉ nhận lát `state` + callback, không sở hữu
  state.** Hành vi URL (app, `arch`): `?tab=`, `?page=`, `?pageSize=`, `?sort=<key>:<asc|desc>`, bộ lọc giữ
  **tên cũ** (`q`, `status`, `from`, `to`); giá trị mặc định (`page=1`, `pageSize=20`, sort rỗng) **bỏ khỏi URL**; Back/Forward
  khôi phục đúng; đổi tab/bộ lọc **reset `page=1`**; đổi cỡ trang giữ trang hiện tại nếu còn hợp lệ. Kiểm: `rg 'nuqs|next/navigation'
  packages/ui/src/patterns` = 0; Vitest hàm serialize/parse (nếu `arch` đặt trong gói) hoặc Playwright trên route chuyển màn
  (`WP-47`).
- **BR-34 (Ảnh).** Ảnh route đổi **0**; story **mới** đúng danh sách §7; khác biệt **ngoài** danh sách ⇒ `qa` coi **đỏ**.

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ pattern

Nguồn Nhanh: [`01`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 (token), §2.2 (khung nhìn đo DOM), §4.1–§4.2b (cột, tab, bulk, phiếu kho);
[`04`](../nhanh/04-web-admin-nextjs.md) §3.1–§3.3 (ba luật thị giác, typography, bản đồ component). Hiện tại: `apps/admin-web`
(`product/item/page.tsx`, `BillTable.tsx`, `BillForm.tsx`, `order/manage`) — dùng làm mốc "giữ selector".

### 2.1 Bảng số đo

| Hạng mục | Nhanh (nguồn) | Pattern `WP-45` | Xử lý |
|---|---|---|---|
| Nền app | `--body-bg` `#E2E6ED` (`01` §2.1) | `--surface-app` (S3, đã duyệt) | **S3** — nền sáng hơn, có người chấp nhận (`D-356`) |
| Thẻ/bảng | nền trắng, viền `#DEE2E6` 1px (`04` §3.1) | `--surface-card` + `--border-card` + `--shadow-sm` | S3; bảng nằm trong `TableContainer` viền `--border-card`, radius `--radius` |
| Cao tab | **38px** đa số 3/5 nơi (`04` §2, M-19) | `calc(var(--control-h) + 2px)` = 38 / 34 compact | `D-354`, `WP-45` `PageTabs` dùng lại công thức |
| Chữ tab | 14px/500, active gạch chân 2px `--primary` (`04` §3.2) | 14/500; active **chữ** `--link-text` + gạch chân `--link` | chữ dùng `--link-text` vì AA 4.90 (`D-344` Q2) |
| Badge đếm tab | 11px, nền `--primary`, chữ trắng (`04` §3.2) | `CountBadge` 11px `--badge-count-bg-aa` / `--badge-count-fg` | `D-352` (4.90); lệch 1 bậc xanh có chủ ý |
| Đầu bảng | **36px** (`01` §2.2, M-08) | `--table-header-h` 36px, chữ **13/600** `--text` | khớp |
| Cao dòng | **48–56px** (`04` §3.1) | `--row-h` 52 (comfortable) / 40 (compact) | khớp; compact là trạng thái mới |
| Padding ô | **12px dọc** / 20px ngang (`01` §2.1, M-09) | `--table-cell-py` **8** / `--table-cell-px` 20 | **cố ý khác** (AQ9, §2.2 mục 1) |
| Chữ ô | 14/400; tiền **phải** + `tabular-nums` (`04` §3.2) | 14/400; `numeric` ⇒ phải + `--font-variant-numeric` | khớp |
| Dòng hover | `#F8FAFC` (`04` §6.1) | `--surface-row-hover` | khớp |
| Filter bar | **một hàng**: ô pill + select + date-range + `Lọc` / `Lưu` (`01` §2.2) | `FilterBar` flex-wrap, gap 8, cao điều khiển `--control-h` | khớp; wrap ở 1024px |
| Toolbar phải | `1–30/158` · phân trang · ẩn/hiện cột (`01` §2.2) | `labels.range` + `Pagination` + `ColumnChooser` | khớp vị trí; số trang khác (§2.2 mục 2) |
| Cột DS sản phẩm | **20 cột** (`01` §4.1) | `DataTable` cấu hình cột + ẩn/hiện + ghim | pattern không cố định 20 cột |
| Tab DS đơn | **14 tab có badge** (`01` §4.2) | `PageTabs` `items[{label,count}]` | count=0 vẫn hiện (xám) |
| Bulk đơn hàng | **15 hành động** (`01` §4.2) | `BulkActionBar` (nút + dropdown) | pattern không cố định danh sách |
| Bảng nhóm đơn | nhóm **theo ngày**, header nhóm + dòng con (`04` §3.3) | `DataTable mode="grouped"` | sửa A-16 bằng `<th scope=rowgroup>` |
| Chi tiết 2 cột | `1fr 320px` / `minmax(0,1fr) 320px` (P-12, `04` §3.3) | `DetailLayout` rail **320px** | khớp số đo |
| Thẻ KPI | số **26px** (dashboard) / **24px** (báo cáo) (P-11) | `StatCard` size `lg` 26 / `md` 24 | khớp |
| Xuất CSV | Blob + `;` + BOM (`BillTable.tsx:173-215`, P-08) | `ExportButton` BOM `;` CRLF | khớp quy ước đang chạy |
| Phân trang mặc định | `1–30/158` ⇒ **30 dòng/trang** (`01` §2.2) | **20/50/100**, mặc định 20 | **cố ý khác** (§2.2 mục 2) |
| Bảng dòng phiếu kho | 4 cột + ẩn/hiện cột áp **cả bảng dòng** (`01` §4.2b) | `EditableGrid` có `columnChooser` tuỳ chọn | pattern hỗ trợ, không bật mặc định |
| Form phiếu kho | main + aside sticky, tổng tiền cuối phiếu (`BillForm`) | `DetailLayout` + `EditableGrid` tfoot | cùng bố cục |

### 2.2 Chỗ cố ý khác Nhanh và lý do

1. **Padding dọc ô bảng 8px, không 12px** (`M-09`/`AQ9`). `WP-42` cam kết theme sáng **0 pixel**; đổi 12px là quyết định thị giác
   của người + `D-xx`. Token `--table-cell-py` khai **8** để giữ 0 pixel; khi có `D-xx` đổi 12px chỉ sửa **một dòng** token.
2. **Phân trang 20/50/100, mặc định 20 — Nhanh 30.** API hiện tại (`/products?page&pageSize`, `product/item/page.tsx:50`) dùng
   `pageSize=20`; đổi mặc định 30 sẽ đổi số dòng mỗi request và ảnh route khi chuyển màn. Ba lựa chọn 20/50/100 là yêu cầu hàng
   `U45-1`; 30 là **ngoài** tập (đề xuất thêm 30 ở `U45-3` nếu người chốt — §8 Q5).
3. **PageTabs là link điều hướng `aria-current="page"`, không `role=tab`.** Tab Nhanh **đổi route** (`?status=`/`?tab=`), không
   phải panel cùng trang; ARIA APG dành `role=tab` cho tabpanel. Dùng `<nav aria-label>` + `<a>` + `aria-current` vừa đúng ngữ
   nghĩa vừa vá A-09. `Tabs` primitive (Radix) vẫn dùng cho tab trong cùng trang (vd chi tiết).
4. **`<th scope="rowgroup">` cho header nhóm (A-16).** Nhanh đặt header nhóm trong `<tbody>` rời, screen reader không liên hệ
   được với dòng con. Ta đặt mỗi nhóm trong **một** `<tbody>` có `<th scope=rowgroup>` — cùng hình thức, khác ngữ nghĩa.
5. **Nút phân trang `disabled` thật (A-08).** Nhanh dùng `aria-disabled` trên `<Link>` vẫn bấm/focus được; ta dùng `<button
   disabled>` ở biên — không điều hướng nhầm, không tab vào nút chết.
6. **Xuất Excel = CSV BOM `;` mở bằng Excel; không `.xlsx`.** Thêm thư viện `.xlsx` cần `D-xx` (kích thước + bảo mật). Nhanh
   "Xuất dữ liệu" thực chất cũng tải tệp; ta giữ đúng quy ước `BillTable` đang chạy (P-08) để một nguồn.
7. **Chọn dòng giữ qua trang, xoá khi đổi tab/bộ lọc.** Nhanh không nêu rõ; giữ qua trang phục vụ thao tác hàng loạt nhiều
   trang; xoá khi đổi tập kết quả để tránh thao tác lên dòng người dùng không còn thấy (an toàn hơn).
8. **Không tự ẩn cột ở màn hẹp.** Nhanh ẩn/hiện theo người dùng; ta không ẩn tự động vì mất dữ liệu âm thầm (BR-31).
9. **TreeView/Timeline/StatCard sparkline chưa có số đo Nhanh** ⇒ "đề xuất — chưa đo": cao dòng cây `var(--control-h)`, timeline
   dùng thang chữ hiện có, sparkline cao 32px (đo lại ở `U45-3` nếu cần).

---

## §3. Giải phẫu

### 3.1 Quy ước chung (kế thừa `04` §3.1 — bắt buộc)

- Pattern **tự mang CSS** (`<Tên>.css`, class theo `cva`), mọi màu/khoảng cách đọc `var(--…)`; JSX **0** hex/rgb. Storybook
  không có pipeline Tailwind ⇒ CSS thuần giữ "sáng == Storybook" (D2, `D-350` ①).
- Whitelist token: đúng danh sách `04` §3.1 + `04b` (mật độ `--table-*`, viền mềm `--*-border-soft`, `--font-variant-numeric`,
  `--tracking-tight`). **Không** `--nh-*`, không alias legacy cấm.
- Hằng số hình học literal: viền `1px`; gạch chân tab `2px`; offset focus `2px`; chấm timeline `8px`; icon trong control
  `16/20px`, icon phụ `12px`. Mọi khoảng cách ≥ 4px đọc `--space-*`.
- Focus: nút/link/tab/mục menu `:focus-visible { outline:2px solid var(--focus-ring-color); outline-offset:2px; }`; ô nhập
  `border-color: var(--focus-ring-color); box-shadow: var(--focus-ring); outline:none`.
- Theme tối: pattern chỉ đọc token ngữ nghĩa ⇒ tự đúng ở `[data-theme="dark"]` (chỉ trong `packages/ui`).
- Không gian tên class: `ui-<pattern>__<phần>` (vd `ui-datatable__row`), tránh đụng `.nh-*`.

### 3.2 `DataTable` (nền `Table` + `Card`/`TableContainer`)

**Cấu trúc**

```
Card (viền --border-card, radius --radius, --shadow-sm)
└─ Toolbar (tuỳ chọn): trái = actions slot; phải = RangeText · Pagination · ColumnChooser
└─ BulkActionBar (chỉ khi selectedCount > 0; BR-14)
└─ TableContainer (overflow-x auto)
   └─ table.ui-datatable  (caption visuallyHidden)
      ├─ thead  (sticky; cao 36; chữ 13/600 --text)
      │   └─ tr: [checkbox chọn trang] [th scope=col ... aria-sort] ...
      ├─ tbody: [tr.ui-datatable__row selected? …]  hoặc nhóm (3.8)
      ├─ (spacer rows khi virtual — aria-hidden)
      └─ tfoot: dòng tổng (tuỳ chọn; 600, tabular)
└─ Pagination đáy (tuỳ chọn, khi caller đặt)
```

**Kích thước**: header 36 (`--table-header-h`); dòng 52/40 (`--row-h`); ô đệm `--table-cell-py` (8) / `--table-cell-px` (20);
cột chọn rộng 40px; cột số căn phải; cột ghim tối đa 2 trái + 1 phải.

**Biến thể**: `mode="list"` (mặc định) · `mode="grouped"` (3.8); `density`; `virtual`; `stickyHeader`; `summary`.

**Ma trận trạng thái**

| Đối tượng | default | hover | focus-visible | active/chọn | disabled | loading | lỗi | khác |
|---|---|---|---|---|---|---|---|---|
| Dòng | nền `--surface` | `--surface-row-hover` | dòng `interactive` có outline | chọn: `--primary-soft` + vạch trái 2px theme-aware | — | — | — | `aria-selected` |
| Header sort | chữ `--text` | nền `--surface-alt` | outline | `aria-sort` + mũi tên | cột không sort: không nút | — | — | 2 mũi tên mờ khi `none` |
| Checkbox dòng | viền `--border-strong` | viền `--text` | ring | `--action-primary` | — | — | — | `aria-checked="mixed"` ở header |
| Cột ghim | `--surface` | theo dòng | — | theo dòng | — | — | — | vạch `--border-strong` + `--shadow-sm` |
| Container | — | — | — | — | — | `aria-busy` + `role=status` | `role=alert` + retry | 3 trạng thái BR-09 |

**Virtual**: chỉ thân dòng ảo hoá; `thead`/`tfoot` tĩnh; dòng đệm `aria-hidden`; `aria-rowcount` (tổng dòng + header) và
`aria-rowindex` trên dòng render; `scroll` cách điệu theo chiều dọc container (cao theo `--row-h`).

**Container cuộn (giới hạn chiều cao)** — `D-360` ①: khi caller truyền `maxHeight`, vùng `.ui-datatable__scroll`
(`TableContainer`, bọc `table` sau toolbar) nhận `max-height` (**số ⇒ px**, chuỗi ⇒ nguyên văn CSS, vd `"70vh"`),
`overflow-y: auto` và `tabIndex={0}` (vùng cuộn nhận focus bàn phím — thỏa axe `scrollable-region-focusable`,
WCAG 2.1.1; focus thấy được theo §3.1). Không truyền `maxHeight` ⇒ container giữ **chiều cao tự nhiên** (trang cao theo
số dòng, cuộn ở cấp trang), **không** style `max-height`/`overflow-y`, **không** thêm `tabIndex` — đúng hành vi cũ.
Cửa sổ ảo hoá (BR-08) chỉ kích hoạt thật khi container có chiều cao giới hạn: `virtual` + `maxHeight` ⇒ `useVirtualizer`
đo `getScrollElement` trên `.ui-datatable__scroll` và chỉ render dòng trong cửa sổ; `virtual` mà **không** giới hạn chiều cao
⇒ container cao bằng tổng dòng, ảo hoá không có lợi và không cần bật. Story chuẩn `Patterns/DataTable/1000Rows` và
`Templates/CRUD/DanhSach/1000Rows` truyền `maxHeight="70vh"` (thay `div` bọc ngoài trước đây).

**Rỗng/lỗi**: khối bên trong `tbody` một dòng `colSpan=tổng cột`, nội dung dùng `labels.empty/emptyFiltered/error`; empty có
nút `labels.clearFilters` khi do lọc; error có `labels.retry`.

### 3.3 `Pagination`

- Thanh ngang cao `var(--control-h)`; bố cục Nhanh: `[1–20 / 158]` (12px `--text-muted-strong`) · `‹ Trước` `Sau ›` (nút
  `Button variant="secondary" size="sm"` 32px) · `Trang x/y` (tuỳ chọn) · `Số dòng` + `Select` 20/50/100.
- Chữ: `labels.range(from,to,total)` ("1–20 / 158"), `labels.pageOf(x,y)` ("Trang 2/8"), `labels.pageSize` ("Số dòng"),
  `labels.prev` ("Trước"), `labels.next` ("Sau").
- Nút biên: `disabled` thật; `aria-disabled` **không** dùng trên link. Vùng tóm tắt `aria-live="polite"` (đổi trang được đọc).
- Không có số trang dạng dãy 1…n v1 (Nhanh cũng chỉ Trước/Sau + tổng); `pageCount` do caller tính từ `total/pageSize`.

### 3.4 `FilterBar`

- Khung `Card` padding `--space-3`, flex wrap gap `--space-2`, căn giữa; giãn theo bề rộng.
- Ô tìm: `--radius-full`, cao `--control-h`, padding-x `--space-3`, viền `--border-strong`, placeholder `--text-muted`
  (4.76 trên trắng) — **không** dùng `--text-muted` trên nền app (4.43 < 4.5; §3.15).
- `Select`/`DatePicker` cao `--control-h`; nhãn trên (13px `--text-muted-strong`) hoặc `aria-label` khi `showLabels=false`.
- Nút: `Lọc` = `Button primary` (nền `--action-primary`, trắng 5.48); `Xoá lọc` = `ghost` (chỉ hiện khi có bộ lọc đang áp);
  `Lưu bộ lọc` = `DropdownMenu` (`Button secondary` + chevron 12px).
- Phải: `labels.appliedCount(n)` ("3 điều kiện") + tổng kết quả nếu caller truyền (`1–20 / 158`).
- Hành vi: `Enter` trong ô văn bản = submit; bấm `Lọc` = submit; **không** tự submit khi gõ (BR-11). `asForm` ⇒ `<form method=get>`
  giữ fallback không JS.

### 3.5 `PageHeader` + `PageTabs`

- Header: `Breadcrumb` (13px, `--text-muted-strong`, mục cuối `aria-current="page"`) → hàng tiêu đề: `<h1>` 20/600
  `letter-spacing: var(--tracking-tight)` + mô tả 13px `--text-muted-strong` ở dưới; phải: **một** nút chính + hành động phụ
  (DropdownMenu). Padding dọc `--space-3`, dưới `--space-2`.
- Tabs: `<nav aria-label={labels.nav}>` + `<ul>` các link; cao 38/34; chữ 14/500; active chữ `--link-text` (4.90) + gạch chân
  2px `--link`; hover nền `--surface-alt`; `aria-current="page"` trên mục hiện tại; badge `CountBadge` 11px
  (`--badge-count-bg-aa`/`--badge-count-fg`, 4.90) cho `count > 0`; **`count=0` vẫn render** với nền `--surface-alt` +
  chữ **`--text-muted-strong`** (AA **6.92** trên `--surface-alt`, §3.15) — **không** dùng `--text-muted` (4.34 trên
  `--surface-alt` < 4.5, `02` E2), khớp `CountBadge` `ui-count-badge--zero` và BR-13. Tabs cuộn ngang ở 1024px (thanh cuộn ẩn, vẫn cuộn được bằng bàn phím/bánh xe).
- Tab **động** (chi tiết): caller truyền `items` đã lọc theo trạng thái; `PageTabs` không biết nghiệp vụ.

### 3.6 `BulkActionBar`

- Thanh ngang nằm **giữa toolbar và bảng** khi `selectedCount > 0`; `Card` nền `--surface-card`, viền `--border-card`, padding
  `--space-2 --space-3`, gap `--space-2`, wrap.
- Trái: `Đã chọn N` (14/600) + `Bỏ chọn` (`Button variant="link"` chữ `--link-text`). Giữa: hành động chính (primary) +
  `DropdownMenu` "Thao tác" (thứ tự: không phá huỷ trước, phá huỷ cuối, cách bằng `Separator`). Phải: kết quả 3 nhóm
  (thành công `--success-on-soft`, bỏ qua `--text-muted-strong`, lỗi `--danger-on-soft`).
- Khi chạy: nút `loading` + `aria-busy`, disable toàn thanh; kết quả hiện dưới dạng danh sách ngắn (tối đa 5 dòng + "xem tất cả").
- Hành động phá huỷ mở `AlertDialog` (`title`, `description`, `labels.confirm/cancel`); không đóng khi click overlay.
- `sticky` tuỳ chọn **tắt** mặc định (Nhanh đặt trên bảng, không nổi); bật thì `top: 0; z-index: var(--z-sticky)`.

### 3.7 `ColumnChooser`

- Trigger: `IconButton variant="ghost"` icon cột, `aria-label` = `labels.title` ("Ẩn/hiện cột"); `Popover` width ~240px,
  `--shadow-md`, radius `--radius`.
- Nội dung: ô tìm (khi > 10 cột) + danh sách `Checkbox` theo thứ tự cột (nhãn cột), cột ghim có khoá + giải thích
  (`labels.pinnedHint`), footer `Đặt lại` (`Button variant="link"`).
- Không kéo-thả đổi thứ tự v1 (cần thư viện DnD / `D-xx`); thứ tự = thứ tự khai báo cột.
- Đóng: click ngoài/Esc, **trả focus** về trigger; chọn/bỏ chọn cập nhật bảng ngay (controlled `visibleColumns`).

### 3.8 `DataTable mode="grouped"`

- Mỗi nhóm = một `<tbody>`; dòng đầu `<tr class="ui-datatable__group"><th scope="rowgroup" colSpan={n}>`
  chứa nút gập/mở (`aria-expanded`), nhãn nhóm (vd `31/10/2026`) + số dòng (`labels.groupCount(n)`).
- Nền header nhóm `--surface-alt`, chữ 13/600 `--text-muted-strong` (6.92); sticky dưới `thead` nếu `stickyHeader`.
- Dòng con giữ `<td>`; cột chọn ở dòng con; header nhóm **không** có checkbox.
- Sort áp trong nhóm (giữ thứ tự nhóm theo `groupOrder` do caller cấp hoặc `key`); chọn tất cả trang chọn mọi dòng con.
- Gập nhóm ⇒ dòng con `hidden` (không render) nhưng tổng `tfoot` vẫn tính toàn bộ; `aria-expanded=false`.

### 3.9 `EditableGrid` / `LineItems`

- **Dùng ở**: phiếu kho (`BillForm`), kiểm kho, giỏ POS, repeater ĐVT của form sản phẩm, thành phần combo, danh sách IMEI/lô
  (`00b` §1.2) — cùng một pattern, khác `columns`.
- **Cấu trúc**: `Card` (hoặc trần) → `TableContainer` → `table` thật; `thead` cột: `#` (STT 40px), `Sản phẩm` (ô tìm
  `ProductPicker` do app cấp), `SL`, `Đơn giá`, `Chiết khấu`, `VAT`, `Thành tiền`, `Thao tác` (xoá). Dòng cao tối thiểu
  `--row-h`; ô nhập cao `--control-h` (compact 32 vẫn vừa trong dòng 40).
- **Ô nhập**: `<input>` (chuỗi) hoặc `QuantityInput`/`MoneyInput` của `WP-46` khi có; **nhãn bắt buộc** (A-04/A-05):
  `aria-label={labels.cell(colLabel, rowLabel)}` (vd "Số lượng, dòng 2 — Áo thun") **hoặc** `aria-labelledby` trỏ tới
  `<th id>` cột + `<th scope="row">` của dòng. Placeholder **không** thay nhãn.
- **Số/tiền**: `numeric` ⇒ căn phải, `font-variant-numeric: var(--font-variant-numeric)`; giá trị lưu **chuỗi** để gõ được
  `1,5`/`1.5`; `formatCell(value, column)` khi blur (mặc định: số lượng 3 lẻ, tiền không ký hiệu — `03` §5.3). Ô lỗi:
  `aria-invalid="true"` + viền `--danger` (3.76 ≥ 3 UI) + chữ `--danger-on-soft` dưới ô (8.31 trên trắng / 7.71 tối) + `labels.cellInvalid`.
- **Dòng**: nút thêm cuối bảng `labels.addRow` ("Thêm dòng"); nút xoá mỗi dòng `IconButton` `aria-label={labels.deleteRow(n)}`;
  dòng cuối không xoá được nếu `minRows` (mặc định 1) — nút disabled + giải thích. `lineKey` ổn định để focus không nhảy.
- **Dòng tổng**: `<tfoot>` hiện `Thành tiền` = Σ dòng (tính ở caller qua `totals`; pattern chỉ hiển thị, **không** tính nghiệp vụ
  VAT/chiết khấu). Nhãn `labels.totalRow`.
- **Bàn phím**: `Tab`/`Shift+Tab` theo thứ tự ô (trình duyệt); `Enter` = ô cùng cột dòng kế, dòng cuối + `enterCreatesRow`
  (mặc định true) ⇒ thêm dòng và focus ô đầu dòng mới; `Esc` = hoàn nguyên giá trị ô đang sửa (không rời bảng); `ArrowUp/Down`
  = ô cùng cột dòng trước/sau (khi ô không phải `textarea`). Không dùng `role="grid"` (xem §4.5).
- **Trạng thái**: `loading` (skeleton 3 dòng) · `empty` (chưa có dòng ⇒ chỉ nút thêm) · `error` (khối lỗi + retry khi caller báo
  lỗi tải danh mục) · `disabled` (bảng chỉ đọc khi phiếu đã ghi sổ — caller đặt `readOnly`). `readOnly` hiển thị chữ, không ô nhập,
  vẫn có `<caption>`.

### 3.10 `DetailLayout`

- Grid: `display:grid; grid-template-columns: minmax(0,1fr) 320px; gap: var(--space-4); align-items:start`. Ở ≥ 1280px, main
  ≈ **2/3** bề rộng (phần còn lại là rail 320px), đúng P-12; không đổi tỉ lệ theo viewport lớn.
- Main: cột trái (form/`Card`/`DescriptionList`/`DataTable` con). Rail: `aside` 320px, `position:sticky; top: var(--space-4);`
  `max-height: calc(100vh - var(--space-8)); overflow:auto` (cuộn riêng; không nuốt cuộn trang).
- ≤ 1024px: `grid-template-columns: 1fr`; rail **bỏ sticky**, xuống dưới main; thứ tự DOM main trước rail sau (không đổi thứ tự
  đọc). 1280px vẫn 2 cột (320px cố định).
- Không có token mới; gap/padding dùng `--space-*`.

### 3.11 `StatCard`

- **Dùng ở**: dashboard (4 KPI, P-11), báo cáo doanh thu/tồn kho; **không** dùng cho số đếm nhỏ trong bảng.
- `Card` padding `--space-4`; nhãn `--font-size-sm` 13/500 `--text-muted-strong`; giá trị `--font-size-3xl` (24, `size="md"`) /
  `--font-size-4xl` (26, `size="lg"`) / `--fw-semibold` + tabular; đơn vị nhỏ hơn (13px) cùng dòng.
- Delta: chip `--radius-full`, padding `2px 8px`, chữ 12/500 + icon mũi tên 12px + dấu; nền/chữ theo tông:
  tăng `--success-soft`/`--success-on-soft` (7.29), giảm `--danger-soft`/`--danger-on-soft` (7.60), không đổi
  `--surface-alt`/`--text-muted-strong` (6.92). Luôn kèm chữ "so với kỳ trước" (`labels.comparePeriod`) — **không** chỉ màu.
- Sparkline (tuỳ chọn): SVG thuần cao 32px, `aria-hidden="true"` + `<span class="visually-hidden">` `labels.sparklineAlt` và
  **bảng số** thay thế (visually-hidden `<table>` 5–10 điểm) — không thư viện chart.
- Bấm được: `href` ⇒ bọc `<a>` toàn thẻ (không lồng nút bên trong), focus ring, hover `--shadow-md`, `aria-label` = nhãn + giá trị.
- `loading` ⇒ skeleton giá trị (giữ kích thước, không nhảy); `error` ⇒ giá trị "—" + chữ lỗi nhỏ (`--danger-on-soft`), không
  làm sập lưới.

### 3.12 `ExportButton`

- `Button variant="secondary" size="sm"` (icon tải 16px + nhãn `labels.export` "Xuất dữ liệu"); khi chạy `loading` + `aria-busy`.
- Hai biến thể `scope`: `"filtered"` (mặc định — toàn bộ kết quả theo bộ lọc hiện tại) · `"selection"` (chỉ dòng đang chọn, chỉ
  bật khi có lựa chọn). Nếu caller có `total > rows.length` và không có API xuất toàn bộ, hiện cảnh báo `labels.scopeHint`
  ("chỉ xuất N dòng đang tải") — không âm thầm xuất thiếu.
- Tệp: BOM `﻿` + dòng tiêu đề + CRLF + `;`; mọi ô bọc `"`; giá trị thô qua `csvValue(column, row)`; tên
  `<screenSlug>-YYYY-MM-DD.csv` (ngày theo `Asia/Ho_Chi_Minh`).
- `0` dòng ⇒ disabled + `title`/`aria-describedby` `labels.empty`; lỗi sinh tệp ⇒ `Toast` (caller) với `--danger-on-soft`.
- **Định dạng v1: một mục "Xuất dữ liệu" = CSV BOM `;` (Excel mở trực tiếp)**; không menu định dạng, không `.xlsx` (BR-20, §8 Q8).

### 3.13 `Timeline` / `ActivityLog`

- **Dùng ở**: lịch trình đơn (`sal-003`), trạng thái vận đơn (`shp-002`), lịch sử sửa sản phẩm, hàng đợi thông báo (A-01), audit.
- `<ol class="ui-timeline">`; mỗi `<li>` grid `[chấm 8px + đường] [nội dung]`; đường nối `--border` 1px (trang trí), chấm
  `--<tone>-soft` viền `--<tone>-border-soft`.
- Nội dung: dòng 1 = hành động (14/500 `--text`) + `<time>` 12px `--text-muted-strong` (`dd/MM/YYYY HH:mm`);
  dòng 2 = người/thực thể 13px `--text-muted-strong`; tuỳ chọn mô tả/mã.
- Tông `info|success|warning|danger` **kèm** icon + `labels.tone.<tone>` cho screen reader (không chỉ màu).
- `loading` 3 skeleton; `empty` `labels.empty`; `error` `role="alert"` + `labels.retry`; `hasMore` ⇒ `Button ghost` `labels.loadMore`.
- Không tự cuộn/không auto-refresh; không phải feed realtime (thuộc `WP-48`).

### 3.14 `TreeView` / `TreeSelect`

- **Dùng ở**: cây danh mục (`cat-002`), cây điều kiện khuyến mại (`pro-002`, thay khung `TreeBuilder`), phạm vi kho.
- `TreeView`: `<ul role="tree" aria-label>` → `<li role="treeitem" aria-level aria-expanded aria-selected>`; node có con có nút
  expand (chevron 12px, `aria-hidden`) hoặc chính node bấm; `checkable` ⇒ checkbox + `aria-checked` (không dùng `aria-selected`
  đồng thời). Cao dòng `--control-h` (36/32); indent mỗi cấp `--space-4`; hover `--surface-row-hover`; chọn
  `--primary-soft` + chữ `--text` (15.69) / tối 11.33; focus outline 2px.
- `TreeSelect`: trigger `Button variant="secondary"` hiện tóm tắt (`labels.summary(n)` "3 danh mục") hoặc `labels.placeholder`
  ("Chọn danh mục"); mở `Popover` chứa `TreeView` + footer `Xoá`/`Xong` (`labels.clear`/`labels.confirm`) + ô tìm khi `searchable`
  (`labels.search`). Popover **đưa focus vào**; **mặc định `modal=false`** (`Tab` đi tự nhiên, `Esc` đóng, **trả focus** về
  trigger); caller bật `modal=true` thì trap `Tab/Shift+Tab` (khớp §4.1/§4.5).
- Dữ liệu qua props (`nodes`, `loadChildren` async do caller) — **không** gọi API; nút expand khi `children` chưa nạp hiện
  `Spinner` nhỏ + `aria-busy`.
- `loading` (skeleton 3 dòng) · `empty` `labels.empty` · `error` `role=alert` + retry; 3 trạng thái **khác** nhau.
- `TreeSelect` **không** dùng `Combobox` vì cấu trúc cây (khác `listbox` phẳng).

### 3.15 Tương phản (đã tính, WCAG 2.1) — theme sáng / tối / compact

**Sáng** (nền `--surface` trắng trừ khi ghi khác):

| Cặp token | Tỉ lệ | Ngưỡng | Dùng ở |
|---|---|---|---|
| `--text` / `--surface` | **17.85** | 4.5 | ô bảng, tiêu đề nhóm, giá trị KPI |
| `--text` / `--surface-app` | **16.64** | 4.5 | nội dung trên nền app |
| `--text` / `--surface-alt` | **16.30** | 4.5 | header nhóm, tab hover |
| `--text` / `--primary-soft` (dòng chọn) | **15.69** | 4.5 | dòng chọn |
| `--text-muted` / `--surface` | **4.76** | 4.5 | chữ phụ trên thẻ |
| `--text-muted` / `--surface-app` | **4.43** | 4.5 | **KHÔNG dùng** — trên app/nhạt phải dùng `-strong` (E2) |
| `--text-muted-strong` / `--surface-app` | **7.06** | 4.5 | chữ phụ trên nền app |
| `--text-muted-strong` / `--surface-alt` | **6.92** | 4.5 | header nhóm, nhãn form |
| `--text-muted-strong` / `--primary-soft` | **6.66** | 4.5 | chữ phụ **trong** dòng chọn (không dùng `--text-muted` 4.18) |
| `--text-muted-strong` / `--surface-row-hover` | **7.24** | 4.5 | dòng hover |
| `--link-text` / `--surface` | **4.90** | 4.5 | chữ link/ID, tab active |
| trắng / `--action-primary` | **5.48** | 4.5 | nút `Lọc`, `Thêm mới`, bulk chính |
| `--success-on-soft` / `--success-soft` | **7.29** | 4.5 | chip delta tăng |
| `--danger-on-soft` / `--surface` | **8.31** | 4.5 | chữ lỗi ô, delta giảm |
| `--danger-on-soft` / `--surface-alt` | **7.59** | 4.5 | lỗi trên nền nhạt |
| `--warning-on-soft` / `--warning-soft` | **6.68** | 4.5 | cảnh báo |
| `--info-on-soft` / `--info-soft` | **8.01** | 4.5 | thông tin |
| `--primary-on-soft` / `--primary-soft` | **7.67** | 4.5 | nhãn tông xanh |
| trắng / `--badge-count-bg-aa` | **4.90** | 4.5 | badge đếm tab (D-352) |
| `--border-strong` / `--surface` | **4.76** | 3 (UI) | ranh giới control, cột ghim |
| `--border-strong` / `--surface-app` | **4.43** | 3 (UI) | ranh giới trên nền app |
| `--focus-ring-color` / `--surface` | **4.90** | 3 (UI) | focus ring |
| `--danger` / `--surface` | **3.76** | 3 (UI) | viền ô lỗi — **không** dùng làm chữ |
| `--success` / `--surface` | **3.77** | 3 (UI) | icon/viền — **không** dùng làm chữ 4.5 |

**Tối** (trong `packages/ui`):

| Cặp token | Tỉ lệ | Ngưỡng | Dùng ở |
|---|---|---|---|
| `--text` / `--surface` | **11.87** | 4.5 | ô bảng |
| `--text` / `--surface-app` | **14.48** | 4.5 | nội dung trên nền app |
| `--text` / `--surface-alt` | **10.15** | 4.5 | header nhóm |
| `--text` / `--primary-soft` (dòng chọn) | **11.33** | 4.5 | dòng chọn |
| `--text-muted` / `--surface` | **5.71** | 4.5 | chữ phụ |
| `--text-muted-strong` / `--surface-app` | **12.02** | 4.5 | chữ phụ trên app |
| `--text-muted-strong` / `--surface-alt` | **8.43** | 4.5 | header nhóm |
| `--text-muted-strong` / `--primary-soft` | **9.41** | 4.5 | chữ phụ trong dòng chọn |
| `--link` / `--surface` | **5.75** | 4.5 | link/tab active tối (`--link-text` = `--link` tối) |
| trắng / `--action-primary` | **5.48** | 4.5 | nút chính (giữ `#047857`) |
| `--success-on-soft` / `--success-soft` | **7.58** | 4.5 | chip delta tăng (`02` §3.10) |
| `--danger-on-soft` / `--danger-soft` | **7.37** | 4.5 | chip delta giảm |
| `--danger-on-soft` / `--surface` | **7.71** | 4.5 | chữ lỗi |
| `--badge-count-fg` / `--badge-count-bg-aa` | **9.90** | 4.5 | badge đếm |
| `--border-strong` / `--surface` | **3.07** | 3 (UI) | ranh giới control, cột ghim |
| `--focus-ring-color` / `--surface` | **5.75** | 3 (UI) | focus ring |

**Kết luận:** 0 ngoại lệ. Trạng thái **chọn** (nền `--primary-soft` + vạch trái theme-aware) không dùng màu làm chỉ báo duy nhất:
checkbox `aria-checked` + `aria-selected` + vạch/viền. Sort có `aria-sort` + mũi tên. Lỗi có `aria-invalid` + chữ.

**Compact**: chỉ `--row-h` 52→40, `--control-h` 36→32; `--table-cell-py/px` 8/20 **không đổi** (AQ9); thang chữ không đổi;
mọi tỉ lệ trên **giữ nguyên** (không đổi màu).

### 3.16 Ba trạng thái theo thành phần (X3)

| Thành phần | loading | empty | error |
|---|---|---|---|
| `DataTable` | skeleton 5 dòng + `aria-busy` + `role=status` | `labels.empty` / `labels.emptyFiltered` (+ xoá lọc) | `role=alert` + `labels.error` + retry |
| `EditableGrid` | skeleton 3 dòng | chưa có dòng ⇒ chỉ nút thêm | khối lỗi + retry (caller báo) |
| `Timeline` | skeleton 3 mục | `labels.empty` | `role=alert` + retry |
| `TreeView`/`TreeSelect` | skeleton 3 dòng | `labels.empty` | `role=alert` + retry |
| `StatCard` | skeleton giá trị | — (thẻ luôn có nhãn) | "—" + chữ lỗi nhỏ |
| `ExportButton` | loading | disabled + `labels.empty` | Toast lỗi |
| `PageTabs` | `count` undefined ⇒ **không** render badge (≠ 0) | 0 vẫn hiện xám | — |
| `Pagination`/`FilterBar`/`PageHeader`/`BulkActionBar`/`ColumnChooser`/`DetailLayout` | cấu trúc — nhận dữ liệu từ cha | — | — |

---

## §4. Hành vi

### 4.1 Bàn phím (ma trận — mỗi dòng là yêu cầu test)

| Thành phần | Phím | Hành vi |
|---|---|---|
| `DataTable` | `Tab`/`Shift+Tab` | qua checkbox dòng/header, nút sort, link/nút trong ô, pagination — theo thứ tự DOM |
| | `Space` | bật/tắt checkbox dòng hoặc checkbox chọn trang |
| | `Enter`/`Space` trên header sort | đổi `asc → desc → none`; cập nhật `aria-sort` |
| | `Enter` trên dòng `interactive` | gọi `onRowActivate` (mở chi tiết) |
| | `Shift+Click`/`Shift+Space` (chuột/phím) | chọn dải từ dòng neo đến dòng hiện tại **trong trang** |
| | `Esc` | khi `BulkActionBar` đang hiện và focus trong thanh ⇒ bỏ chọn (không đóng trang) |
| `Pagination` | `Tab`; `Enter`/`Space` | tới/bấm Trước/Sau; `Select` mở bằng `Enter/Space/ArrowDown`, chọn bằng mũi tên + `Enter` |
| `FilterBar` | `Tab`; `Enter` trong ô văn bản | submit `Lọc` **một lần**; `Esc` đóng popover ngày/select; `Select` theo Radix |
| `PageTabs` | `Tab`; `Enter` | tới/bấm từng link tab; mục hiện tại `aria-current`; **không** dùng `role=tab` nên không cần mũi tên |
| `BulkActionBar` | `Tab`; `Enter`/`Space`; `Esc` | bấm hành động; Esc bỏ chọn |
| `ColumnChooser` | `Tab` trong popover; `Space`; `Esc` | bật/tắt cột; đóng + **trả focus** về trigger |
| `EditableGrid` | `Tab`/`Shift+Tab`; `Enter`; `Esc`; `↑/↓` | theo thứ tự ô; Enter sang ô cùng cột dòng kế (cuối + `enterCreatesRow` ⇒ thêm dòng); Esc hoàn nguyên ô; ↑/↓ đổi dòng cùng cột |
| `TreeView` | `↓/↑`; `→`; `←`; `Home`/`End`; `*`; chữ (typeahead); `Enter`/`Space`; `Ctrl+Space` | node kế/trước; mở hoặc vào con; gập hoặc về cha; đầu/cuối; mở cùng cấp; nhảy theo chữ; chọn; bỏ chọn (multiple) |
| `TreeSelect` | như `TreeView`; `Esc`; `Tab` | trong popover; Esc đóng + trả focus trigger; Tab rời popover (không trap khi `modal=false`) |
| `StatCard` | `Tab`; `Enter` | khi có `href`: tới/mở liên kết (cả thẻ là link) |
| `ExportButton` | `Tab`; `Enter`/`Space` | xuất; khi `loading` không kích hoạt |
| `Timeline` | `Tab` | link/nút trong mục + "Xem thêm" |

Mỗi hành vi trên là **yêu cầu test**: mỗi pattern có ≥ 1 ca `@testing-library/user-event` khẳng định; `U45-3` chạy lại.

### 4.2 Chuột / cảm ứng

- Hover đổi **nền** (không chỉ chữ): dòng → `--surface-row-hover`; header sort → `--surface-alt`; nút theo `Button`.
- Click dòng `interactive` mở chi tiết; click ô checkbox **không** lan sang hành vi dòng (`stopPropagation`).
- Chọn dải: `Shift+Click` từ dòng neo trong **trang hiện tại**; `Ctrl/Cmd+Click` bật/tắt một dòng.
- `ColumnChooser`/`TreeSelect`/`Lưu bộ lọc`: click ngoài đóng; `Dialog` lưu bộ lọc đóng khi Esc/click overlay; `AlertDialog` xoá
  bộ lọc **không** đóng khi click overlay.
- Vùng bấm tối thiểu **24×24px** (WCAG 2.2 2.5.8): checkbox trong ô bảng có hit-area 32px (padding trong suốt), nút phân
  trang 32px, nút xoá dòng 30–32px.
- Không có hành vi chỉ-hover (tooltip) là **nguồn duy nhất** của thông tin; mọi thông tin cần thiết hiện trong ô hoặc `title` +
  văn bản truy cập.

### 4.3 Màn hẹp

- Bố cục chính **≥ 1280px**; **1024px không vỡ**:
  - `FilterBar` wrap thành 2 hàng; nút `Lọc` xuống cùng hàng nút phụ (không cắt chữ).
  - Bảng **cuộn ngang** trong `TableContainer`; cột ghim trái/phải đứng yên; **không** tự ẩn cột.
  - `PageTabs` cuộn ngang (thanh cuộn ẩn nhưng còn cuộn bằng bàn phím/bánh xe); tiêu đề trang không cắt (wrap).
  - `DetailLayout` một cột; rail xuống dưới, bỏ sticky.
  - `BulkActionBar` wrap; `Pagination` xuống dòng dưới toolbar phải.
- Không đổi kích thước control theo viewport (vẫn `--control-h`); ảnh hưởng duy nhất là bố cục.

### 4.4 Quyền (ẩn ≠ kiểm)

- Pattern **không** biết quyền, **không** gọi `requirePermission`, **không** đọc danh sách quyền. Caller quyết định **ẩn** hoặc
  **disable** hành động (`BulkActionBar` chỉ nhận hành động đã được phép). Ẩn nút **không** thay kiểm quyền phía server
  (`nextjs-admin-rules` F9); mọi mutation vẫn qua server action/API có `[Authorize]`.
- Hàng/nút bị ẩn vì quyền **không** để lại khoảng trống gây khó hiểu: caller ẩn cả mục menu/dropdown.
- `disabled` chỉ là trình bày; pattern không suy ra "được phép" từ trạng thái dữ liệu.

### 4.5 A11y — vai trò bảng và tương tác

- **Bảng thật (native), không `role=grid`** cho `DataTable` đọc-only/`grouped`/`EditableGrid`. Lý do: `role=grid` đòi
  `row`/`gridcell` + quản lý focus 2 chiều; ta không hứa điều hướng mũi tên 2D ở v1 (chỉ Enter/Tab), nên bảng native + ô nhập
  thật là **đúng và bền** hơn. (Nếu sau này cần bảng tính 2D, phải có `D-xx` + đặc tả lại role.)
- `<caption>` **bắt buộc** (ẩn trực quan bằng `visuallyHidden`), nội dung `labels.caption` ("Danh sách sản phẩm").
- `<th scope="col">` mọi header; `scope="rowgroup"` cho header nhóm; `scope="row"` cho cột nhận diện dòng khi `rowHeaderKey`
  (vd mã phiếu).
- `aria-sort` **chỉ** trên cột đang sắp xếp (`ascending|descending`); cột sortable chưa chọn **không** có thuộc tính (không đặt
  `none` hàng loạt để tránh nhiễu).
- Chọn: header checkbox `aria-checked="mixed"` khi một phần; dòng `aria-selected`; `DataTable` `aria-multiselectable` không áp
  dụng (không phải grid).
- Ảo hoá: `aria-rowcount` = số dòng dữ liệu + số dòng header; `aria-rowindex` 1-based trên mỗi `tr` render (header = 1, dòng
  đầu = 2); dòng đệm `aria-hidden`.
- Tải: container `aria-busy="true"` + vùng `role="status"` (`labels.loading`); lỗi `role="alert"`; empty thường (không live).
- `Pagination`: vùng tóm tắt `aria-live="polite"`; nút biên `disabled` thật.
- `BulkActionBar`: `role="region"` + `aria-label` (`labels.selectedRegion`), số đã chọn `aria-live="polite"`.
- `ColumnChooser`/`TreeSelect`: `Popover` **đưa focus vào** khi mở; `modal=true` ⇒ trap `Tab/Shift+Tab`; `modal=false` (mặc định)
  ⇒ `Tab` đi tự nhiên nhưng `Esc` đóng; mọi trường hợp **trả focus** về trigger khi đóng.
- `Timeline`: `<ol>`; `<time dateTime>` ISO; tông có nhãn chữ.
- `TreeView`: `role=tree/treeitem`, `aria-expanded/level/selected|checked`; node bị gập **không** tab được.
- **Không** dùng `aria-label` rỗng, không `tabIndex > 0`, không `div` bấm được thay nút/link.

### 4.6 Hành vi URL (thuộc app — `arch` dựng; pattern chỉ nhận `state`)

- Tham số: `?tab=`, `?page=`, `?pageSize=`, `?sort=<key>:<asc|desc>`, bộ lọc giữ **tên cũ** (`q`, `status`, `from`, `to`,…).
  **Không** đổi tên tham số đang có (`product/item/page.tsx:43` dùng `q|status|page`).
- Giá trị mặc định (`page=1`, `pageSize=20`, không sort, tab đầu) **bỏ khỏi URL** — URL sạch, back/forward không sinh bước thừa.
- Đổi tab/bộ lọc/**sort** ⇒ **reset `page=1`**; đổi `pageSize` ⇒ giữ trang hiện tại nếu `page ≤ pageCount` mới, ngược lại về 1.
- Back/Forward khôi phục đúng tab/trang/sort/bộ lọc; mở link chia sẻ ra cùng kết quả (state đủ trên URL).
- Server Component đọc `searchParams` và trả `state` + dữ liệu; client chỉ đổi URL (không giữ state song song gây lệch).
- `pageSize` ngoài `{20,50,100}` ⇒ kẹp về 20; `page` ≤ 0/không phải số ⇒ 1; `sort` sai cột ⇒ bỏ sort (không ném lỗi trang).

---

## §5. Nội dung

### 5.1 Hợp đồng nhãn (D-353)

Pattern **0 chuỗi hiển thị**, nhận **object `labels`** bắt buộc; app lấy từ `next-intl` rồi truyền. Bảng dưới là **ví dụ giá trị**
do app truyền (không phải mặc định trong gói); khoá `messages` theo `03` §3.2 (camelCase, ASCII).

| Pattern | `labels` (khoá → ví dụ `vi` / `en`) |
|---|---|
| `DataTable` | `caption` "Danh sách sản phẩm"/"Product list" · `loading` "Đang tải…"/"Loading…" · `empty` "Chưa có dữ liệu"/"No data" · `emptyFiltered` "Không có kết quả khớp bộ lọc"/"No results match the filters" · `error` "Có lỗi xảy ra"/"Something went wrong" · `retry` "Thử lại"/"Retry" · `selectRow(name)` "Chọn dòng {name}" · `selectAllPage` "Chọn tất cả trang"/"Select all on page" · `selectAllMatching(n)` "Chọn tất cả {n} kết quả" · `clearSelection` "Bỏ chọn"/"Clear selection" · `sortAsc(col)`/`sortDesc(col)`/`sortNone(col)` "Sắp xếp tăng/giảm theo {col}" · `groupCount(n)` "{n} dòng"/"{n} rows" · `totalRow` "Tổng"/"Total" · `clearFilters` "Xoá lọc"/"Clear filters" |
| `Pagination` | `range(from,to,total)` "{from}–{to} / {total}" · `pageOf(p,n)` "Trang {p}/{n}"/"Page {p} of {n}" · `pageSize` "Số dòng"/"Rows" · `prev` "Trước"/"Previous" · `next` "Sau"/"Next" |
| `FilterBar` | `submit` "Lọc"/"Filter" · `reset` "Xoá lọc"/"Clear filters" · `savedTitle` "Lưu bộ lọc"/"Save filter" · `saveCurrent` "Lưu bộ lọc hiện tại"/"Save current filter" · `savedHeading` "Bộ lọc đã lưu"/"Saved filters" · `applySaved(name)` "Áp dụng {name}"/"Apply {name}" · `deleteSaved(name)` "Xoá {name}"/"Delete {name}" · `appliedCount(n)` "{n} điều kiện"/"{n} filters" · `dialogTitle` "Lưu bộ lọc"/"Save filter" · `dialogDescription` "Đặt tên rồi lưu điều kiện lọc hiện tại"/"Name and save the current filters" · `nameLabel` "Tên bộ lọc"/"Filter name" · `namePlaceholder` "Nhập tên bộ lọc"/"Enter filter name" · `confirm` "Lưu"/"Save" · `cancel` "Huỷ"/"Cancel" · `close` "Đóng"/"Close" · `storageNote` "Bộ lọc đã lưu chỉ nằm trên thiết bị này"/"Saved filters stay on this device" · `overwriteTitle` "Ghi đè bộ lọc"/"Overwrite filter" · `overwriteDescription(name)` "Bộ lọc “{name}” đã có — ghi đè?"/"A filter named “{name}” exists — overwrite?" · `deleteTitle` "Xoá bộ lọc"/"Delete filter" · `deleteDescription(name)` "Xoá bộ lọc “{name}”?"/"Delete the filter “{name}”?" (khớp `FilterBarLabels` ở `FilterBar.tsx`, **bổ sung U45-2**) |
| `PageTabs` | `nav` "Tab trang"/"Page tabs" · (nhãn tab do app cấp trong `items[].label`) |
| `BulkActionBar` | `selected(n)` "Đã chọn {n}"/"{n} selected" · `selectedRegion` "Thao tác hàng loạt"/"Bulk actions" · `clear` "Bỏ chọn"/"Clear" · `running` "Đang xử lý…"/"Processing…" · `success(n)` "{n} thành công" · `skipped(n)` "{n} bỏ qua" · `failed(n)` "{n} lỗi" · `actionsMenu` "Thao tác"/"Actions" (nhãn trigger `DropdownMenu` hành động phụ, §3.6; **bổ sung U45-2**) |
| `ColumnChooser` | `title` "Ẩn/hiện cột"/"Show/hide columns" · `reset` "Đặt lại"/"Reset" · `search` "Tìm cột"/"Find column" · `pinnedHint` "Cột ghim không ẩn được"/"Pinned columns cannot be hidden" |
| `EditableGrid` | `caption` "Danh sách dòng hàng"/"Line items" · `rowNumber` "STT"/"No." · `actions` "Thao tác"/"Actions" · `addRow` "Thêm dòng"/"Add row" · `deleteRow(n)` "Xoá dòng {n}" · `cell(col,row)` "{col}, dòng {row}" · `cellInvalid` "Giá trị không hợp lệ"/"Invalid value" · `totalRow` "Tổng"/"Total" · `minRowsHint(n)` "Phải còn ít nhất {n} dòng" · `loading` "Đang tải…"/"Loading…" · `error` "Có lỗi xảy ra"/"Something went wrong" · `retry` "Thử lại"/"Retry" (khớp `EditableGridLabels` ở `EditableGrid.tsx`; **bổ sung U45-2b**) |
| `DetailLayout` | (không có nhãn — khung) |
| `StatCard` | `comparePeriod` "so với kỳ trước"/"vs previous period" · `up`/`down`/`flat` "tăng"/"giảm"/"không đổi" · `sparklineAlt` "Xu hướng {n} ngày"/"Trend over {n} days" · `error` "Không tải được chỉ số"/"Could not load metric" (khớp `StatCardLabels` ở `StatCard.tsx`; **bổ sung U45-2b**) |
| `ExportButton` | `export` "Xuất dữ liệu"/"Export" · `exporting` "Đang xuất…"/"Exporting…" · `empty` "Không có dữ liệu để xuất"/"Nothing to export" · `scopeHint(n)` "Chỉ xuất {n} dòng đang tải" · `error` "Không xuất được tệp"/"Export failed" |
| `Timeline` | `empty` "Chưa có hoạt động"/"No activity" · `loadMore` "Xem thêm"/"Load more" · `loading` "Đang tải…"/"Loading…" · `error` "Có lỗi xảy ra"/"Something went wrong" · `retry` "Thử lại"/"Retry" · `tone(info/success/warning/danger)` "Thông tin/Hoàn tất/Cảnh báo/Lỗi" (khớp `TimelineLabels` ở `Timeline.tsx`; **bổ sung U45-2b**) |
| `TreeView`/`TreeSelect` | `expand(name)` "Mở rộng {name}" · `collapse(name)` "Thu gọn {name}" · `placeholder` "Chọn danh mục"/"Select category" · `summary(n)` "{n} mục đã chọn" · `clear` "Xoá"/"Clear" · `confirm` "Xong"/"Done" · `search` "Tìm kiếm"/"Search" · `loading`/`empty`/`error`/`retry` như `DataTable` (khớp `TreeViewLabels`/`TreeSelectLabels` ở `TreeView.tsx`/`TreeSelect.tsx`; **bổ sung U45-2b**) |

### 5.2 Thông điệp rỗng / lỗi

- Rỗng do **chưa có dữ liệu**: "Chưa có dữ liệu" (+ gợi ý tạo mới nếu caller truyền).
- Rỗng do **lọc**: "Không có kết quả khớp bộ lọc" + nút "Xoá lọc" — **khác** câu trên (X3).
- Lỗi: "Có lỗi xảy ra" + nếu có `problem+json` thì mã (`eCommerce:…`) ở dòng 11px `--text-muted-strong`; nút "Thử lại".
  Không hiện stack/URL nội bộ.
- Kết quả hàng loạt **tách** "thành công / bỏ qua / lỗi" (không gộp bỏ qua vào lỗi).
- Không dùng từ "đẹp", "hợp lý", "nhanh" trong thông điệp; câu nêu **việc xảy ra** + **việc tiếp theo**.

### 5.3 Định dạng (theo `03` §5.3, `nextjs-admin-rules` U2–U3)

| Loại | `vi` | `en` | Ghi chú |
|---|---|---|---|
| Tiền trong ô | `1.470.000` | `1,470,000` | không ký hiệu; `₫` **chỉ** ở tổng (`labels.totalRow` dòng tiền); VND cả 2 |
| Số lượng | `1.234,567` | `1,234.567` | **3 chữ số lẻ** (cân đo) |
| Số nguyên/đếm | `1.234` | `1,234` | phân trang, số dòng, số đếm badge |
| Ngày | `04/11/2026` | `04/11/2026` | `dd/MM/YYYY` cả 2 |
| Giờ | `00:30` | `00:30` | `HH:mm`, `Asia/Ho_Chi_Minh` |
| Phần trăm | `12,5%` | `12.5%` | delta KPI, %VAT |
| Tệp CSV | giá trị **thô** | giá trị thô | tiền không ký hiệu, ngày `dd/MM/YYYY`, số lượng 3 lẻ; tên tệp ngày `YYYY-MM-DD` |

- Dùng `packages/ui/src/lib/format.ts` (`int/amount/qty/money/dateTime/dateOnly/dateTimeDMY/timeOnly/dateStamp`) — pattern **nhận hàm** `format` qua props hoặc
  gọi hàm thuần đã export; **không** tự viết `toLocaleString` rải rác (P-15).
- `dateTimeDMY` (`dd/MM/YYYY HH:mm`) là hàm cho timeline/audit (§3.13); `timeOnly` (`HH:mm`) và `dateStamp` (`YYYY-MM-DD`) dùng
  cho tên tệp. ⚠️ `dateTime()` hiện ra **giờ trước** ("14:20 04/11/2026", do `Intl` vi-VN) là **lệch** §3.13/§5.3
  (`dd/MM/YYYY HH:mm`) — sẽ thống nhất ở **WP-47**, **không** sửa trong WP-45.
- `vi` giữ **dấu chấm** nghìn (0 pixel, `03` BR-06); Nhanh dùng dấu phẩy `150,000` — câu mở Q1 của `WP-43`, **không** đổi ở đây.
- Nhãn `vi` nguyên văn khi chuyển màn (BR-09 của `03`); `en` phủ 100% khoá (BR-03/04 của `03`).

### 5.4 Không có chuỗi trong gói

`packages/ui/src/patterns/**` **0** chuỗi tiếng Việt (trừ `*.stories.tsx`/`*.test.tsx` minh hoạ), **0** import `next-intl`. Kiểm ở
BR-25.

---

## §6. API component

Quy ước chung: pattern dùng `forwardRef` khi bọc phần tử; nhận `className`; spread `...rest` xuống phần tử gốc (giữ `data-testid`,
`aria-*`, `id`); controlled (`value`/`onChange`) — **không** giữ state song song với app; biến thể qua `cva`; không deep import
(`@ecommerce/ui` là điểm vào duy nhất). `labels` **bắt buộc** ở mọi pattern có chuỗi.

**Hợp đồng state dùng chung (app nối URL; pattern nhận lát):**

```ts
type SortState = { key: string; direction: "asc" | "desc" } | null;
type TableState = {
  tab?: string;
  page: number;          // 1-based
  pageSize: 20 | 50 | 100;
  sort: SortState;
  filters: Record<string, string | string[] | null>;
};

// Adapter đọc/ghi do app truyền; pattern không tự chọn nguồn khác.
type UiStorage = {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
};
```

`TableState` là kiểu **của app** (nơi duy nhất giữ state danh sách); pattern **không** nhận cả object — chỉ nhận lát (`sort`, `page`…)
+ callback (`01` §13.2). `UiStorage` mặc định `window.localStorage` khi chạy client; SSR **không** đọc; `storage` lỗi/`setItem` ném ⇒
`try/catch`, không chặn thao tác.

### 6.1 `DataTable`

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `rows` | `T[]` | — | dữ liệu trang hiện tại (server-side paging) |
| `columns` | `ColumnDef<T>[]` | — | xem dưới |
| `rowKey` | `(row: T) => string` | — | **bắt buộc**; khoá chọn/dòng |
| `labels` | `DataTableLabels` | — | **bắt buộc** |
| `sort` / `onSortChange` | `SortState` / `(s) => void` | `null` | một cột |
| `selectable` | `boolean` | `false` | hiện cột checkbox |
| `selection` / `onSelectionChange` | `Set<string> \| "allMatching"` / `(s) => void` | — | `allMatching` chỉ khi `allowSelectAllMatching` |
| `allowSelectAllMatching` | `boolean` | `false` | bật dòng gợi ý "chọn tất cả" |
| `totalCount` | `number` | — | tổng kết quả **toàn tập** (mọi trang, sau lọc); cùng `allowSelectAllMatching` hiện gợi ý "chọn tất cả {totalCount}" **chỉ khi** cả trang đã chọn và `totalCount > selectedOnPage`; không truyền ⇒ không có gợi ý **(bổ sung U45-2)** |
| `onClearSelection` | `() => void` | — | gọi khi bấm "Bỏ chọn" ở dải `allMatching`; không truyền ⇒ pattern phát `onSelectionChange(new Set())` **(bổ sung U45-2)** |
| `selectionResetKey` | `string \| number` | — | chữ ký `tab + JSON(filters)` do app cấp; **đổi giá trị** ⇒ pattern phát `onSelectionChange(new Set())` (BR-03); pattern **không** tự đọc URL **(bổ sung U45-2)** |
| `emptyVariant` | `"empty" \| "emptyFiltered"` | `"empty"` | chọn `labels.empty` hay `labels.emptyFiltered` khi `rows.length === 0` **(bổ sung U45-2)** |
| `onClearFilters` | `() => void` | — | chỉ khi `emptyVariant="emptyFiltered"`: hiện nút `labels.clearFilters` gọi hàm này; không truyền ⇒ hiện `emptyAction` **(bổ sung U45-2)** |
| `visibleColumns` / `onVisibleColumnsChange` | `string[]` / `(keys) => void` | tất cả | `visibleColumns` controlled (thắng storage); `onVisibleColumnsChange` phát mỗi khi tập cột đổi qua `ColumnChooser` — controlled chỉ phát, caller áp **(bổ sung U45-2)** |
| `columnStorageKey` | `string` | — | nhớ cột (BR-04): **uncontrolled** đọc khi mount + ghi mỗi lần đổi; **controlled** (`visibleColumns` + key) **không đọc** storage, chỉ ghi tập do caller chấp nhận (effect bỏ qua render đầu) **(bổ sung U45-2)** |
| `storage` | `UiStorage` | `window.localStorage` (client) | adapter đọc/ghi cho `columnStorageKey`; SSR không đọc; app có thể thay bằng bộ nhớ khác |
| `columnChooser` | `DataTableColumnChooserOptions` = `{ labels: ColumnChooserLabels; searchable?: boolean }` | — | render `ColumnChooser` **trong toolbar** (cạnh slot `toolbar`): trigger mở popover ẩn/hiện cột; danh sách cột dựng từ `columns` (`label` = `header` nếu là chuỗi, ngược lại `key`; giữ `pinned`/`hideable`); bật/tắt + `Đặt lại` đi qua một cửa `emitVisibleColumns` → `onVisibleColumnsChange` (controlled: chỉ phát, caller áp; uncontrolled: cập nhật nội bộ + lưu `columnStorageKey`); `searchable` mặc định theo `ColumnChooser` (> 10 cột) **(bổ sung U45-2)** |
| `density` | `"comfortable" \| "compact"` | `"comfortable"` | chỉ đổi 2 token |
| `virtual` | `boolean \| { threshold?: number; overscan?: number }` | `{threshold: 200, overscan: 6}` | ảo hoá khi vượt ngưỡng; chỉ có tác dụng thật khi container bị giới hạn chiều cao (`maxHeight`) |
| `maxHeight` | `number \| string` | `undefined` | giới hạn chiều cao vùng cuộn `.ui-datatable__scroll`: **số ⇒ px**, chuỗi ⇒ CSS nguyên văn (vd `"70vh"`); có prop ⇒ thêm `max-height` + `overflow-y:auto` + `tabIndex={0}` (vùng cuộn nhận focus bàn phím, axe `scrollable-region-focusable`); **không truyền ⇒ chiều cao tự nhiên, không style, không `tabIndex`** (hành vi cũ). Dùng cho ảo hoá thực (BR-08) + cuộn dọc trong khung **(bổ sung U45-3, D-360)** |
| `mode` | `"list" \| "grouped"` | `"list"` | `grouped` cần `groupBy` |
| `groupBy` | `(row: T) => { key: string; label: ReactNode }` | — | **bắt buộc** khi `grouped` |
| `summary` | `Record<string, "sum" \| "count" \| ((rows: T[]) => ReactNode)>` | — | hiện `<tfoot>` |
| `stickyHeader` | `boolean` | `false` | |
| `rowHeaderKey` | `string` | — | cột render `<th scope="row">` |
| `loading` / `error` / `onRetry` | `boolean` / `ReactNode` / `() => void` | — | 3 trạng thái |
| `emptyAction` | `ReactNode` | — | nút trong trạng thái rỗng |
| `onRowActivate` | `(row: T) => void` | — | dòng `interactive` + Enter |
| `toolbar` / `footer` | `ReactNode` | — | slot hành động / phân trang |
| `caption` | `string` | `labels.caption` | `visuallyHidden` |

```ts
type ColumnDef<T> = {
  key: string;
  header: ReactNode;
  cell: (row: T) => ReactNode;
  sortable?: boolean;        // false ⇒ không có nút/aria-sort
  numeric?: boolean;         // căn phải + tabular
  width?: number | string;   // px hoặc CSS
  pinned?: "left" | "right";
  hideable?: boolean;        // false ⇒ không ẩn được (vd cột chọn/ID)
  defaultHidden?: boolean;
  csvValue?: (row: T) => string;   // giá trị thô cho ExportButton
  summary?: "sum" | "count" | ((rows: T[]) => ReactNode);
  rowHeader?: boolean;
};
```

### 6.2 `Pagination`

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `page` / `total` | `number` | — / — | 1-based; `pageCount = ceil(total/pageSize)` |
| `pageSize` / `pageSizeOptions` | `20\|50\|100` / `number[]` | `20` / `[20,50,100]` | không cho option ngoài nếu caller không mở |
| `onPageChange` / `onPageSizeChange` | `(p) => void` / `(s) => void` | — | app ghi URL |
| `labels` | `PaginationLabels` | — | **bắt buộc** |
| `disabled` | `boolean` | `false` | khoá toàn thanh khi tải |

### 6.3 `FilterBar`

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `children` | `ReactNode` | — | các ô lọc (Input/Select/DatePicker) |
| `onSubmit` / `onReset` | `(filters) => void` / `() => void` | — | Enter/bấm `Lọc`; `Xoá lọc` |
| `asForm` / `action` / `method` | `boolean` / `string` / `"get"` | `false` / — / `"get"` | fallback không JS |
| `appliedCount` | `number` | `0` | hiện "N điều kiện" |
| `resultText` | `ReactNode` | — | tổng kết ở phải |
| `savedFilters` | `{ id: string; name: string; filters: Record<string, unknown> }[]` | `[]` | |
| `onApplySaved` / `onSaveFilter` / `onDeleteSaved` | hàm | — | dialog do `FilterBar` mở |
| `storageKey` | `string` | — | lưu saved filters v1 (BR-12) |
| `storage` | `UiStorage` | `window.localStorage` (client) | adapter đọc/ghi cho `storageKey`; SSR không đọc |
| `labels` | `FilterBarLabels` | — | **bắt buộc** (đủ khoá theo `FilterBar.tsx`): `submit` · `reset` · `savedTitle` · `saveCurrent` · `savedHeading` · `applySaved(name)` · `deleteSaved(name)` · `appliedCount(n)` · `dialogTitle` · `dialogDescription` · `nameLabel` · `namePlaceholder` · `confirm` · `cancel` · `close` · `storageNote` · `overwriteTitle` · `overwriteDescription(name)` · `deleteTitle` · `deleteDescription(name)` **(bổ sung U45-2)** |

### 6.4 `PageHeader` / `PageTabs`

| Prop (`PageHeader`) | Kiểu | Mặc định |
|---|---|---|
| `title` | `ReactNode` | — (**bắt buộc**) |
| `description` | `ReactNode` | — |
| `breadcrumb` | `{ label: ReactNode; href?: string }[]` | — |
| `actions` | `ReactNode` | — |
| `backHref` | `string` | — |
| `labels` | `PageHeaderLabels` | — (**bắt buộc**): `breadcrumb` (tên truy cập `<nav>` Breadcrumb — dùng khi có `breadcrumb`) · `back` (chữ link quay lại — dùng khi có `backHref`) **(bổ sung U45-2)** |

| Prop (`PageTabs`) | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `items` | `{ value; label; count?; href; disabled? }[]` | — | `href` do app cấp; `count=0` vẫn hiện xám; `count=undefined` **không** badge |
| `value` | `string` | — | mục `aria-current` |
| `renderLink` | `(item, props) => ReactNode` | `<a>` | cho `next/link` `asChild` |
| `labels.nav` | `string` | — | **bắt buộc** (`aria-label` của `<nav>`) |

### 6.5 `BulkActionBar`

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `selectedCount` | `number` | — | `0` ⇒ **không render** |
| `actions` | `{ key; label; icon?; tone?: "default"\|"danger"; onSelect; confirm?: { title; description; confirm; cancel } }[]` | — | phá huỷ có `confirm` |
| `onClear` | `() => void` | — | Esc/nút "Bỏ chọn" |
| `running` | `boolean` | `false` | disable + `aria-busy` |
| `result` | `{ success: number; skipped: number; failed: number; details?: ReactNode }` | — | 3 số tách bạch |
| `sticky` | `boolean` | `false` | |
| `labels` | `BulkActionBarLabels` | — | **bắt buộc** |

### 6.6 `ColumnChooser`

| Prop | Kiểu | Mặc định |
|---|---|---|
| `columns` | `{ key; label; pinned?; locked? }[]` | — |
| `value` / `onChange` | `string[]` / `(keys) => void` | — |
| `onReset` | `() => void` | — |
| `searchable` | `boolean` | `columns.length > 10` |
| `labels` | `ColumnChooserLabels` | **bắt buộc** |

### 6.7 `EditableGrid`

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `rows` | `T[]` | — | |
| `columns` | `{ key; header; type: "text"\|"number"\|"money"\|"quantity"\|"custom"; numeric?; width?; readOnly?; formatCell?; renderCell?; invalid? }[]` | — | `invalid?(value, row)` ⇒ `aria-invalid` + `labels.cellInvalid` |
| `lineKey` | `(row: T) => string` | — | focus ổn định |
| `onChange` | `(rowKey, columnKey, rawValue: string) => void` | — | giá trị **chuỗi** |
| `onAddRow` / `onDeleteRow` | `() => void` / `(rowKey) => void` | — | |
| `rowLabel` | `(row: T, rowNumber: number) => string` | — | tên dòng dùng trong nhãn ô (`labels.cell(col,row)`); mặc định **số dòng 1-based** **(bổ sung U45-2b)** |
| `minRows` | `number` | `1` | |
| `totals` | `Record<string, ReactNode>` | — | caller tính; pattern chỉ hiện |
| `readOnly` | `boolean` | `false` | |
| `enterCreatesRow` | `boolean` | `true` | Enter ở dòng cuối |
| `loading` / `error` / `onRetry` | `boolean` / `ReactNode` / `() => void` | — | 3 trạng thái |
| `labels` | `EditableGridLabels` | — | **bắt buộc — mọi khoá**: `caption` · `rowNumber` · `actions` · `addRow` · `deleteRow(n)` · `cell(col,row)` · `cellInvalid` · `totalRow` · `minRowsHint(n)` · `loading` · `error` · `retry` |

### 6.8 `DetailLayout`

| Prop | Kiểu | Mặc định |
|---|---|---|
| `main` / `rail` | `ReactNode` | — |
| `railWidth` | `number` | `320` (px) |
| `railSticky` | `boolean` | `true` |

### 6.9 `StatCard`

| Prop | Kiểu | Mặc định |
|---|---|---|
| `label` / `value` / `unit` | `ReactNode` | — / — / — |
| `size` | `"md" \| "lg"` | `"md"` (24 / 26) |
| `delta` | `{ value: number; direction: "up"\|"down"\|"flat"; label?: string }` | — |
| `href` | `string` | — |
| `sparkline` | `{ points: number[]; alt?: string }` | — |
| `loading` / `error` | `boolean` | `false` |
| `labels` | `StatCardLabels` | **bắt buộc ở mọi instance** — mọi khoá: `comparePeriod` · `up` · `down` · `flat` · `sparklineAlt(days)` · `error` |

### 6.10 `ExportButton`

`onExport` nhận `ExportPayload<Row> = { blob: Blob; filename: string; csv: string; rows: Row[] }` (kiểu ở `ExportButton.tsx`).

| Prop | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `columns` | `{ key; label; csvValue: (row) => string }[]` | — | — |
| `rows` | `Row[]` | — | dòng cho `scope="filtered"` |
| `selectedRows` | `Row[]` | — | dòng cho `scope="selection"`; rỗng ⇒ không có lựa chọn (nút disabled) |
| `scope` | `"filtered" \| "selection"` | `"filtered"` | — |
| `total` | `number` | — | tổng kết quả **toàn tập**; `total > rows.length` ⇒ hiện `labels.scopeHint(rows.length)` (chỉ `scope="filtered"` và còn dòng) |
| `filename` | `string` | `<screenSlug>-YYYY-MM-DD.csv` | **ưu tiên** `filename` khi truyền; ngày theo `Asia/Ho_Chi_Minh` |
| `screenSlug` | `string` | `"export"` | slug ASCII cho tên tệp mặc định |
| `onExport` | `(payload: ExportPayload<Row>) => void` | — | payload `{ blob; filename; csv; rows }`; không truyền ⇒ pattern tự tải Blob |
| `disabled` | `boolean` | `rows.length === 0` | — |
| `labels` | `ExportButtonLabels` | **bắt buộc** | — |

### 6.11 `Timeline`

| Prop | Kiểu | Mặc định |
|---|---|---|
| `items` | `{ id; time: string \| Date; title; description?; actor?; tone?: "info"\|"success"\|"warning"\|"danger" }[]` | — |
| `hasMore` / `onLoadMore` | `boolean` / `() => void` | `false` / — |
| `loading` / `error` / `onRetry` | — | — |
| `labels` | `TimelineLabels` | **bắt buộc** |

### 6.12 `TreeView` / `TreeSelect`

| Prop (`TreeView`) | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| `nodes` | `TreeNode[]` (`{ id; label; children?; disabled?; hasChildren? }`) | — | — |
| `selectionMode` | `"none" \| "single" \| "multiple"` | `"single"` | — |
| `selected` / `onSelectionChange` | `string[]` / `(ids) => void` | — | — |
| `expanded` / `defaultExpanded` / `onExpandedChange` | `string[]` / — | mở hết cấp 1 | — |
| `checkable` | `boolean` | `false` | — |
| `loadChildren` | `(id) => Promise<TreeNode[]>` | — | async do caller |
| `labels` | `TreeViewLabels` | **bắt buộc** | `expand(name)` · `collapse(name)` · `loading` · `empty` · `error` · `retry` **(bổ sung U45-2b)** |

`TreeNode.hasChildren?: boolean` là gợi ý async: node **chưa có** `children` nhưng vẫn hiện nút mở, con nạp qua `loadChildren`.

| Prop (`TreeSelect`) | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|
| (kế thừa `TreeView`) + `value` / `onChange` | `string[]` / `(ids) => void` | — | — |
| `summaryLimit` | `number` | `2` | quá ⇒ "3 mục đã chọn" |
| `searchable` | `boolean` | `false` | — |
| `modal` | `boolean` | `false` | `false` ⇒ `Tab` đi tự nhiên, `Esc` đóng; `true` ⇒ trap `Tab/Shift+Tab`; mọi trường hợp trả focus về trigger **(bổ sung U45-2b)** |
| `labels` | `TreeSelectLabels` | **bắt buộc** | `TreeViewLabels` + `placeholder` · `summary(n)` · `clear` · `confirm` · `search` **(bổ sung U45-2b)** |

### 6.13 Mẫu trang

`Templates/CRUD/DanhSach` và `Templates/ChiTiet` **không** export component mới; chúng là story ghép pattern + dữ liệu giả, chứng
minh thứ tự/bố cục (BR-23/BR-24). Dữ liệu 20 và 1000 dòng sinh tất định trong story (không gọi API).

### 6.14 Ví dụ dùng

```tsx
// App (T3) — patterns không đọc URL; app truyền state + labels đã dịch
const t = useTranslations("product.list");
<DataTable
  rows={data.items}
  rowKey={(r) => r.id}
  columns={columns}
  labels={labels}
  sort={state.sort}
  onSortChange={(sort) => setState({ ...state, sort, page: 1 })}
  selectable
  selection={selected}
  onSelectionChange={setSelected}
  columnStorageKey={`nh:cols:v1:${business}:product-item`}
  summary={{ price: "sum", qty: "sum" }}
  loading={pending}
  error={error}
  onRetry={retry}
  toolbar={
    <Pagination
      page={state.page} pageSize={state.pageSize} total={data.total}
      onPageChange={(page) => setState({ ...state, page })}
      onPageSizeChange={(pageSize) => {
        const last = Math.max(1, Math.ceil(data.total / pageSize));
        setState({ ...state, pageSize, page: state.page <= last ? state.page : 1 });
      }}
      labels={paginationLabels}
    />
  }
/>
```

```tsx
// EditableGrid trong form phiếu kho — nhãn ô bắt buộc (A-04)
<EditableGrid
  rows={dong}
  lineKey={(r) => r.key}
  columns={[
    { key: "sku", header: "Sản phẩm" },
    { key: "quantity", header: "SL", type: "quantity", numeric: true },
    { key: "unitPrice", header: "Đơn giá", type: "money", numeric: true },
    { key: "discount", header: "Chiết khấu", type: "money", numeric: true },
  ]}
  onChange={suaO}
  onAddRow={themDong}
  onDeleteRow={xoaDong}
  totals={{ unitPrice: amount(tongTien) }}
  labels={gridLabels}
/>
```

### 6.15 Cái **KHÔNG** hỗ trợ (cứng)

1. **Đa cột sort** — v1 một cột; cần thì `D-xx` + đặc tả lại `aria-sort`.
2. **`role="grid"` / điều hướng 2D kiểu bảng tính** — bảng native + ô nhập thật (BR-17/§4.5). Thêm 2D nav ⇒ đặc tả lại.
3. **Kéo-thả đổi thứ tự cột** — cần thư viện DnD / `D-xx`; v1 thứ tự khai báo.
4. **Xuất `.xlsx`** — chỉ CSV BOM `;` (BR-20).
5. **Gọi API / `fetch` / import `next/*`, `nuqs`, `@ecommerce/api-client`, `@/`** trong `packages/ui` (BR-27).
6. **Tính nghiệp vụ** (VAT, chiết khấu, tồn, quyền) — caller tính; pattern chỉ hiển thị.
7. **Tự ẩn cột theo viewport** — không (BR-31).
8. **Cuộn vô hạn tự nạp dữ liệu** — virtual chỉ ảo hoá **render**; nạp dữ liệu do caller (pagination).
9. **Lưu bộ lọc phía server v1** — `localStorage` qua `storageKey`; API lưu bộ lọc là việc sau (`D-xx`/WP).
10. **Timeline realtime / push** — chỉ hiển thị dữ liệu nhận qua props.
11. **Nhớ cột theo user bên trong gói** — gói không biết user; app đưa `columnStorageKey` (gồm business + màn; thêm user id nếu muốn).
12. **Đổi token / màu thô / z-index thô / transition viết tay** — BR-26, BR-30.

---

## §7. Danh sách ảnh dự kiến đổi

**Route `apps/admin-web`: 0 ảnh.** `WP-45` không chuyển màn; các route `product/item`, `inventory/bill`, `order/manage`… vẫn chạy
`.nh-*` tới `WP-47`. Khác biệt ảnh route ngoài danh sách này ⇒ **đỏ**.

**Storybook: story chuẩn** (chụp baseline ở `U45-3`). Theme sáng/tối và mật độ compact đổi bằng **toolbar Storybook** trên cùng
một story — **không** tạo story riêng "Tối"/"AllStates" cho baseline:

| Nhóm | Story chuẩn |
|---|---|
| `Patterns/DataTable` | `Default`, `Grouped`, `20Rows`, `1000Rows`, `Loading`, `Empty`, `EmptyFiltered`, `Error`, `Pinned`, `Compact`, `Selected` |
| `Patterns/Pagination` | `Default` |
| `Patterns/FilterBar` | `Default`, `SavedFilters` |
| `Patterns/PageHeader` | `Default` |
| `Patterns/PageTabs` | `Badges` |
| `Patterns/BulkActionBar` | `Default`, `Running`, `Result` |
| `Patterns/ColumnChooser` | `Default` |
| `Patterns/EditableGrid` | `Default`, `ReadOnly`, `Invalid` |
| `Patterns/DetailLayout` | `Default`, `Narrow` |
| `Patterns/StatCard` | `Default`, `Delta`, `Sparkline`, `Loading` |
| `Patterns/ExportButton` | `Default` |
| `Patterns/Timeline` | `Default`, `Empty`, `Error` |
| `Patterns/TreeView` | `Default`, `MultiSelect` |
| `Patterns/TreeSelect` | `Default` |
| `Templates/CRUD/DanhSach` | `20Rows`, `1000Rows`, `Loading`, `Empty`, `EmptyFiltered`, `Error` |
| `Templates/ChiTiet` | `DonHang`, `PhieuKho`, `Loading`, `Error` |

- **Ánh xạ tên code hiện tại** (để `qa` không đếm nhầm `data-testid`): `Default` = export `MacDinh` (tên "Mặc định (sáng)" ở
  `DataTable`/`FilterBar`/`PageTabs`/`BulkActionBar`/`ColumnChooser`/`Pagination`); `SavedFilters` = export `DaLuu` ("Có bộ lọc
  đã lưu") của `FilterBar`; `Badges` = export `MacDinh` của `PageTabs`. `DataTable/Selected` **chưa có** trong code ở mốc N146
  (`U45-2b` còn đang dựng) — `ds` bổ sung khi chốt `U45-2b`.
- Story `Tối`/`Compact`/`AllStates` đang có trong code **không** là mục baseline riêng: theme/mật độ chụp qua toolbar trên story
  chuẩn ở trên.
- **Story cũ: 0 đổi** (không sửa `Table`/`Card`/`DescriptionList`/`Tabs`/`Dialog`; chỉ **dùng lại**).
- Ảnh token/semantic: 0 đổi.
- Mọi khác biệt ngoài danh sách trên ⇒ `qa` coi **đỏ**; `U45-3` cập nhật baseline **chỉ** cho story trong bảng này.

---

## §8. Câu hỏi mở (cho `decider`)

UI không thuộc danh sách đỏ ⇒ `decider` được **TẠM CHỐT** khi DOCREV `DOC-OK`. Các câu dưới đây **chưa** có `D-xx`; đặc tả đã
chọn **đề xuất** để `ds` dựng được, nhưng cần chốt trước `U45-2`.

| # | Câu hỏi | Lựa chọn | Đề xuất | Rủi ro nếu chọn sai | Chi phí lùi |
|---|---|---|---|---|---|
| **UI-45-Q1** | Nhớ cột lưu ở đâu? | (a) `localStorage` qua `columnStorageKey`; (b) cookie | **(a)** | (a) không đồng bộ thiết bị; (b) cookie gửi lên mỗi request + SSR lệch (FOUC) + giới hạn 4KB | (b): đổi 1 chỗ đọc/ghi + key; ~½ ngày |
| **UI-45-Q2** | Ngưỡng ảo hoá | (a) 200 dòng; (b) 100; (c) theo viewport | **(a) 200** | ngưỡng thấp ⇒ ảo hoá sớm, phức tạp vô ích; cao ⇒ 300 dòng có thể tụt fps máy yếu | đổi hằng số + đo lại; ~2 giờ |
| **UI-45-Q3** | Lưu bộ lọc v1 | (a) `localStorage`; (b) server API (như Nhanh) | **(a) v1**, API sau | (a) mất khi đổi máy/xoá cache; (b) cần endpoint + migration + quyền — ngoài `WP-45` | (b) cần API + `D-xx`; 2–3 ngày |
| **UI-45-Q4** | Ngữ nghĩa `PageTabs` | (a) `<nav>` + link + `aria-current`; (b) Radix `Tabs` `role=tab` | **(a)** | (b) sai mô hình (tab đổi route, không panel), lại tái phát A-09 | (b) đổi markup + a11y lại; ~1 ngày |
| **UI-45-Q5** | Cỡ trang | (a) 20/50/100 (mặc định 20); (b) thêm 30 như Nhanh | **(a)**, cân nhắc thêm 30 | (b) đổi mặc định ⇒ đổi request/ảnh route khi chuyển màn | thêm 1 option; ~1 giờ |
| **UI-45-Q6** | Ghim `@tanstack/react-table`, `@tanstack/react-virtual`, `nuqs` | bản chính xác + gzip + đường lùi | `decider` ghim; virtual **nạp động** | bản sai/beta vi phạm D7; virtual tĩnh làm phình bundle 20 dòng | đổi bản = lockfile; nạp động = 1 `import()` |
| **UI-45-Q7** | `EditableGrid` dùng `role=grid`? | (a) bảng native + input; (b) `role=grid` + 2D nav | **(a)** | (b) phải quản focus 2D, dễ sai `aria-*`; (a) không có mũi tên trái/phải giữa ô | (b) đặc tả lại + test; 2–3 ngày |
| **UI-45-Q8** | Xuất Excel thật (`.xlsx`)? | (a) CSV BOM `;`; (b) thêm thư viện | **(a)** | người dùng mong `.xlsx`; (b) thêm gói + `D-xx` + rủi ro bảo mật | (b) +1 gói, ~2 ngày |
| **UI-45-Q9** | "Chọn tất cả kết quả" (ngoài trang) | (a) tắt mặc định, chỉ bật khi caller có API bulk theo bộ lọc; (b) luôn bật | **(a)** | (b) thao tác lên dòng người dùng chưa thấy — nguy hiểm với xoá/đổi trạng thái | (b) cần API bulk theo filter; 1–2 ngày |

**Không** có câu nào về hướng thẩm mỹ (đã cố định `D-327`), về token (đã có `D-344`/`D-356`) hay về bản ghim đã có (`D-329`).

# Doc review — UI-48 «Chuyển màn đợt 1: Thông báo · Khuyến mại · Khách hàng · Nhân viên»

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/ui/08-chuyen-dot-1.md` (bản vòng 2, 1067 dòng) |
| Ngày · vòng | 02/12/2026 · vòng 2 (vòng cuối theo `ui-pipeline` §1.3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–1067 (toàn văn) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1 (3 lỗi — không áp dụng khung 16 mục, xem «Không kiểm được») · `check-agent-artifact.ps1 -Kind docreview` → exit 0 (P1=0, P2=11) · `kiem-link-tai-lieu.ps1` PASS · `check:mermaid` PASS (214 khối, 0 lỗi; UI-48 không có sơ đồ) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep các ràng buộc cấm/「giữ nguyên」/「không đổi」; đối chiếu §1.3, §3.1, §3.2, §3.13, §4.2, §5.1, §7.3; đối chiếu `D-371` | 4 phát hiện (P2 #3, #4, #8, #9; P3 #12) |
| D2 chéo tài liệu / code / D-xx | codegraph + Read `packages/ui/**`, 11 route + 13 component, `apps/admin-web/messages/vi.json`; đối chiếu `05` §6.1–§6.4, `03` §3.2/BR-10, `01` §13.1–13.2, `D-371` | 8 phát hiện (P2 #1, #2, #5, #7, #10, #11; P3 #13, #14) |
| D3 cơ chế thực thi | từng BR「phải/không được」→ cái gì đỏ; chạy thử `rg -U` (BR-18) và đọc script `check-i18n.mjs` | 4 phát hiện (P2 #1, #6, #7; P2 #5) |
| D4 SQL / lệnh chạy được | 0 khối `sql`; BR-01 bash: `git diff --diff-filter=DR ...` = 0; `rg -U -n '<input[^>]*type=\"checkbox\"'` khớp hiện trạng `PermissionMatrix.tsx:136-141` (sau vá phải 0); `ls` các tệp wrapper/loading chưa chạy được vì `U48-2/3` chưa dựng | 0 phát hiện |
| D5 test/probe/tệp có thật | 11 page + 13 component hiện có; `03-axe.spec.ts:98`, `axe-summary.json:222` slug `18-settings-staff`; `e2e/visual/playwright.visual.config.ts` có; `lib/table-state.ts` **không** có (đúng `D-371` Q3); 8 wrapper + 3 loading là tệp **kế hoạch**, chưa có (không phải lỗi) | 0 tệp hiện có sai; 0 tên test/probe sai |
| D6 nhãn tin cậy | đối chiếu §3.15 với `05` §3.15 / `02` §2.1/§3.10 / `04` §3.5; các số「chưa đo」ghi đúng chỗ | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #1 BR kiểm được, #2 ngưỡng số, #9 đếm≠dòng, #11–#14 Mermaid; mục §2 «Đối chiếu Nhanh» có thật; `01` §13.2/`05` §6.2 được ghi là ngoại lệ có `D-371` + inbox #2 | 2 phát hiện (P2 #7; P3 #16) |

## Bằng chứng đồ thị

- `graph: codegraph_explore "PageTabs FilterBar DataTable Pagination AlertDialog PageHeader FormField components props"` → `PageTabs` đã dùng `items: { value; … }[]` + prop `value` (khớp §6.1); `FilterBar` luôn render menu `Lưu bộ lọc` (`FilterBar.tsx:370-382`); `AlertDialog` không có prop `loading`; `DataTable` dùng `emptyVariant` + `labels.empty/emptyFiltered`.
- `graph: codegraph_explore "DataTableProps DataTableColumn DataTableLabels ColumnChooser visibleColumns empty emptyFiltered onRetry"` → `DataTable` render `labels.empty`/`labels.emptyFiltered` tại `DataTable.tsx:985-987`; tệp `"use client"`; không có prop `empty`/`emptyFiltered`.
- `graph: codegraph_explore "FilterBarLabels PaginationLabels AlertDialogProps TreeNode TreeViewProps"` → `TreeNode` không có slot sửa node (Q2 đúng); `FilterBarLabels` 20 khoá; `Pagination` có `pageSizeOptions`.
- `graph: codegraph_explore "ErrorState Props TimelineLabels DescriptionList Checkbox PageSkeleton client components"` → `ErrorState` chỉ có `onRetry` (hàm) + `retryLabel`, **không** có prop link/action; `TimelineLabels.tone` là **hàm** (`Timeline.tsx:40-47`); `DescriptionList` thuần, không `"use client"`.
- `graph: codegraph_explore "SelectProps Select items onValueChange InputProps MoneyInputProps QuantityInputProps ButtonProps loading BadgeProps tone"` → `Select = RadixSelect.Root` (`Select.tsx:16-18`), không có `items`; `Button` dùng class `ui-btn` (`Button.tsx:21`).
- Đọc trực tiếp: `node_modules/.pnpm/@radix-ui+react-select@2.4.*/.../index.mjs:1206-1208` (`shouldShowPlaceholder(value)` coi `""` là chưa chọn) — dùng cho P2 #10.

## Phát hiện (vòng 2 — chỉ còn/new)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §5.1.1, dòng 814–816 | `DataTable` labels **tái dùng `common.inventoryBill.table.*`** nhưng giá trị là của màn phiếu kho: `caption` "Danh sách phiếu kho", `empty` "Chưa có phiếu kho nào", `emptyFiltered` "Không có phiếu kho nào khớp bộ lọc", `error` "Không tải được danh sách phiếu", `selectRow` "Chọn phiếu {rowName}". `DataTable` render chính các nhãn này (`DataTable.tsx:985-987`) ⇒ 4 màn templates/promotion/customer/staff hiện sai chữ và sai caption. Trái BR-22 (dòng 228) đã liệt kê nhóm `common.dataTable.*`, và trái các khoá `*.empty` theo màn ở §5.1. | Định nghĩa `common.dataTable.*` dùng chung (caption/loading/selectAll/sort/clearFilters) + khoá `empty/emptyFiltered/error` **theo màn**; không tái dùng giá trị `inventoryBill`. |
| 2 | P2 | §5.1, dòng 682 và 693 | Khoá `common.notifications.batches.createSection` xuất hiện **hai lần** với hai giá trị: "Tạo lô gửi (chỉ Marketing)" và "Tạo lô gửi". JSON cuối cùng chỉ giữ một (thường bản sau) ⇒ tiêu đề hiện tại "Tạo lô gửi (chỉ Marketing)" (`BatchForm.tsx:138`) bị đổi, trái BR-22 "giữ nguyên văn". | Xoá bản trùng, giữ đúng chuỗi đang hiện. |
| 3 | P2 | §6.2, dòng 917–921 + §3.1 dòng 317 | `FilterForm` wrapper được mô tả là **dựng lại** `FilterBar`: `Card` + `<form>` + `children` + `Button primary` + `Button ghost` (`Xoá lọc`), chỉ để tránh menu `Lưu bộ lọc`. Việc này trái §3.1 "Không dựng lại pattern… không tự viết bản sao" và `ui-pipeline` D1 ("apps/admin-web không định nghĩa lại pattern đã có"); `rev` sẽ đỏ. | Hoặc chấp nhận `FilterBar` + menu (cập nhật §1.3/BR-03), hoặc thêm prop `FilterBar.showSavedFilters?` bằng `D-xx` (đúng hướng inbox đã ghi), không dựng bản sao cục bộ. |
| 4 | P2 | §6.2 dòng 918 / §1.2 dòng 69–72 / BR-04,07,09,13 vs §3.13 dòng 486, §4.1 dòng 545, §4.3 dòng 568, BR-26 dòng 244 | Không nhất quán `FilterForm`: (a) BR-04 templates cần **controlled state, không đổi URL**, còn §6.2 định nghĩa `FilterForm` là **form GET** `action`; (b) §6.2 nói "một trong 8 wrapper" nhưng 8 tệp chỉ có 3 `*FilterForm` (Promotion/Customer/Queue), templates không có tệp wrapper; (c) §3.13/§4.1/§4.3/BR-26 vẫn kiểm `FilterBar` — component **không render** trên 4 màn, nên ca 1024/wrap sẽ test sai đối tượng. BR-10/BR-17 không dùng FilterForm (không có gì để đối chiếu). | Chốt một hợp đồng `FilterForm` (props `mode: "get-form" | "controlled"`), ghi rõ templates dùng biến thể nào và nằm ở đâu; thay `FilterBar` bằng `FilterForm` ở §3.13/§4.1/§4.3/BR-26. |
| 5 | P2 | §3.1, dòng 318–320 | Câu "`ErrorState` render từ server chỉ được truyền prop serializable (link/nhãn)" **sai API**: `ErrorState` chỉ có `title/description/code/details` (serializable) và `onRetry: () => void` + `retryLabel`; **không** có prop link/action (`ErrorState.tsx:13-38,83-95`). Vì vậy nút "Thử lại" không thể nằm trong `ErrorState` render từ server; các trang lỗi cấp trang `promotion/[id]`, `templates/[id]`, `batches`, `customer/[id]` không nằm trong 8 wrapper. | Ghi rõ nút "Thử lại" là `<Link>` **sibling** (không phải prop của ErrorState), hoặc thêm wrapper client cho các trang lỗi cấp trang; nếu muốn `ErrorState` nhận link thì phải sửa gói + `D-xx`. |
| 6 | P2 | BR-01, dòng 122–127 | Check "không thêm component ngoài danh sách" chỉ chạy `git ls-files --others --exclude-standard` — chỉ thấy tệp **untracked**. Một wrapper thứ 9 đã `git add`/commit sẽ **lọt**; `git diff --diff-filter=DR` cũng chỉ bắt xoá/đổi tên, không bắt thêm. | Thêm `git diff --diff-filter=A --name-only origin/tich-hop/ui...HEAD -- apps/admin-web` và so với danh sách 8+3; hoặc chạy check trước `git add` và ghi rõ điều kiện. |
| 7 | P2 | §5.1.1, dòng 805–833 | Vẫn thiếu chuỗi người dùng thấy: 12 nhãn khối thông tin `promotion/[id]` (`promotion/[id]/page.tsx:87-125`), 8 nhãn `O` của `customer/[id]` (`:120-127`), header 3 bảng tab khách (`:175-180,228-235,301-307`), **nhãn 5 tab DS khách lấy từ API `dem.tabs`** (`customer/list/page.tsx:114-132` — phải map key→i18n, không có trong bảng), chuỗi lỗi/kết quả `BatchApprove`/`BatchForm` (`BatchApprove.tsx:48,117,134`; `BatchForm.tsx:72-85,242-274`). Ca kiểm `rg 'useTranslations|getTranslations'` chỉ chứng minh **có dùng**, không chứng minh **đủ**. | Bổ sung bảng khoá (hoặc nêu rõ map cho `dem.tabs`), thêm ca `rg` non-ASCII đã lọc comment và ca route `en` cho các tab/khối trên. |
| 8 | P2 | §3.2, dòng 336 | Hàng "Hành vi" vẫn ghi "bấm hàng → … | **giữ**; thêm nút `Soạn version`", trái BR-04 (dòng 153–154: "chỉ qua link/nút … không biến `<tr>` thành vùng bấm") và §4.2 (dòng 563). Hiện `TemplateTable` không có `onClick` dòng (`TemplateTable.tsx:167`), chỉ có Link cột cuối (`:208-218`). | Sửa §3.2 thành "mở chi tiết **chỉ** qua link/nút `Soạn version`"; không giữ/không thêm row-click. |
| 9 | P2 | §3.13, dòng 490 | Bảng trạng thái vẫn ghi `AlertDialog` "khi pending / confirm loading", trái §6.6 (dòng 992–997: không `Promise`, không prop `loading`) và `D-371` Q4 ("không có prop `loading`, caller tự giữ single-flight"). | Sửa dòng `AlertDialog` thành "caller tự disable/nút confirm; không prop loading"; bỏ "confirm loading". |
| 10 | P2 | §6.5, dòng 977 | Ví dụ `<SelectItem value="">{t('common.customers.segment.auto')}</SelectItem>`: `Select` là Radix Root (`Select.tsx:16-18`), Radix Select 2.4 coi `value=""` là **chưa chọn** (`shouldShowPlaceholder`, `dist/index.mjs:1206-1208`) ⇒ mục "— tự động —" không hiển thị ở trigger/không giữ được như `<option value="">` hiện tại (`SegmentForm.tsx:90-97`). Cùng lỗi cho mọi mục "Tất cả" dùng `value=""` trong `FilterForm`/`Select`. | Dùng giá trị sentinel (`"auto"`/`"all"`) + map sang `null`/rỗng, hoặc giữ `<select>` native cho ô có mục rỗng; ghi rõ trong §6.5/§6.2. |
| 11 | P2 | §3.2, dòng 334 + §5.1.1, dòng 829 | Danh sách cột đích của templates bỏ cột **"Ngôn ngữ"** đang có (`TemplateTable.tsx:133-143`: Mã, Tên, Kênh, **Ngôn ngữ**, Mục đích, Trạng thái, Version, thao tác). Bảng i18n §5.1/§5.1.1 cũng không có khoá cho cột này. Làm theo sẽ **mất một cột**, không còn "chỉ đổi lớp trình bày". | Thêm "Ngôn ngữ" vào danh sách cột đích + khoá `common.notifications.templates.list.columnLanguage`. |
| 12 | P3 | Dòng 16, 21, 79, 246, 570–571 | Còn câu "Câu mở cho decider ở §1.5", "Q4 còn mở", "Drawer <1024 (Q4) — chưa chốt", "(chờ Q4 §1.5)", "Nếu decider chốt (a)", trong khi `D-371` Q1=(b) đã chốt và §1.5/§8 ghi "không còn chờ decider". | Thay bằng "đã chốt bởi `D-371` Q1=(b): hoãn `WP-51`"; bỏ mọi "chưa chốt/còn mở". |
| 13 | P3 | §6.1, dòng 869 | Citation `05` **§6.3** cho `PageHeader`/`PageTabs`, nhưng `05` §6.3 là `FilterBar`; `PageHeader`/`PageTabs` là `05` §6.4 (dòng 865–881). | Sửa citation thành `05` §6.4. |
| 14 | P3 | §6.1, dòng 890 | Ví dụ `actions={<Link className="ui-button" …>}`: gói Button dùng class `ui-btn` (`Button.tsx:21`), **không** có `ui-button` trong `packages/ui`; link sẽ không có style. | Dùng `<Button asChild><Link …></Button>` hoặc `className="ui-btn"`. |
| 15 | P3 | §3.11 dòng 455 + BR-14 dòng 197 | `Timeline` nhận `labels` có `tone: (tone) => string` và `onRetry` (`Timeline.tsx:40-47`) — hàm, không truyền được từ server page `customer/[id]` nếu không có wrapper. Đặc tả có lựa chọn "Timeline/danh sách" nhưng chưa nói rõ chọn danh sách để tránh biên RSC. | Ghi rõ `TabChamSoc` giữ **danh sách** server-rendered (không `Timeline`), hoặc thêm wrapper client. |
| 16 | P3 | BR-03 dòng 143 + §1.1 dòng 42 | `customer/list pageSize=30` được ghi như tham số, nhưng API thực gửi `maxResultCount=30` + `skipCount` (`customer/list/page.tsx:58-59`), không có tham số `pageSize` trên URL. | Ghi "Pagination `pageSize=30`" (prop) và "API `maxResultCount=30`/`skipCount`" để không lẫn hợp đồng URL. |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14` → exit 1 (3 lỗi)**: tài liệu UI-48 dùng khung `ui-pipeline` §4 (8 mục), không phải mẫu 16 mục của WP-14 (`docs/features/**`); mục "Đối chiếu Nhanh" có thật ở §2. Ba lỗi (`thiếu heading 0–15`, `không thấy BR ở §1`, `thiếu mục Đối chiếu mô hình Nhanh`) là do khung, không phải nội dung.
- **D4**: 0 khối `sql`; BR-01 bash: `git diff --diff-filter=DR ...` = 0; `rg -U` BR-18 khớp hiện trạng (đúng kỳ vọng sau vá = 0); `ls` 8 wrapper + 3 loading **chưa chạy được** vì `U48-2/3` chưa dựng các tệp đó — không phải lỗi tài liệu.
- **`check:i18n`**: chưa chạy với khoá mới vì phiên N161 0 tệp code/messages đổi; đã đọc `check-i18n.mjs:20` xác nhận 6 namespace và key pattern — các khoá `common.*` đề xuất khớp.
- **Radix Select**: xác nhận hành vi `value=""` bằng source package cài (`@radix-ui/react-select` 2.4, `shouldShowPlaceholder`), không chạy trình duyệt.
- **Mermaid**: `check:mermaid` PASS 214 khối/0 lỗi; UI-48 không có khối Mermaid.

## Vòng trước

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — §6.1 đã dùng `items[].value` + prop `value` | P1 |
| 2 | đã đóng — §6.2 đã theo `children/onSubmit/onReset/appliedCount` + 20 khoá | P1 |
| 3 | đã đóng — §5.1 chỉ 6 namespace, khoá dưới `common.*` | P1 |
| 4 | đã đóng — §1.2 thêm 8 wrapper client + 3 loading; (còn P2 #5 về ErrorState) | P1 |
| 5 | còn một phần — §6.6 đã bỏ `loading`, nhưng §3.13 còn "confirm loading" (P2 #9) | P2 |
| 6 | đã đóng — §6.3 dùng `emptyVariant` + labels | P2 |
| 7 | đã đóng — §6.5 bỏ `items`, ghép Radix Select đúng | P2 |
| 8 | còn một phần — §5.1.1 thêm khoá nhưng vẫn thiếu; DataTable tái dùng nhãn phiếu kho (P2 #1, #7) | P2 |
| 9 | đã đóng — giá trị `vi` đã giữ nguyên văn; (phát sinh khoá trùng P2 #2) | P2 |
| 10 | đã đóng — 4 màn không dùng FilterBar; (phát sinh FilterForm dựng lại pattern P2 #3) | P2 |
| 11 | đã đóng — BR-18 dùng `rg -U`, đã thử khớp `PermissionMatrix.tsx:136-141` | P2 |
| 12 | còn — §3.2 dòng 336 vẫn ghi "bấm hàng … giữ" (P2 #8) | P2 |
| 13 | đã đóng — BR-06 ghi đúng khoá `placeholders` | P2 |
| 14 | đã đóng — `D-371` Q3 + inbox #2; `lib/table-state.ts` không tồn tại | P2 |
| 15 | đã đóng — §6.1 `PageHeader` đúng `BreadcrumbEntry[]`, `backHref`, `labels`; (còn citation §6.3 → P3 #13) | P3 |
| 16 | đã đóng — §5.3 số lượng `1.234,567` / `1,234.567` | P3 |
| 17 | đã đóng — BR-28 dùng lệnh Playwright thật, `playwright.visual.config.ts` có | P3 |
| 18 | đã đóng — `common.staff.matrix.cell(permission, role)`, `permission = p.displayName` | P3 |
| 19 | còn một phần — bảng §1.5 đã chốt, nhưng các dòng 16/21/79/246/570 còn "Q4 chưa chốt" (P3 #12) | P3 |
| 20 | đã đóng — §3.14 ghi rõ batches không có danh sách lô | P3 |
| 21 | đã đóng — BR-24 có ca `null` vs `0` | P3 |

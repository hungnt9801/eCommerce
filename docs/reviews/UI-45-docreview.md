# Doc review — «UI-45» «Pattern dữ liệu: bảng, lọc, phân trang, thanh hành động + mẫu trang danh sách/chi tiết»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/05-bang-loc.md` (1078 dòng, hàng `U45-1`) + phần kiến trúc mới `docs/ui/01-kien-truc-ui.md` **§13** (dòng 650–864) |
| Ngày · vòng | 30/11/2026 · **vòng 1** (kiểm độc lập trước cổng G1) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `05` dòng **1–1078** (toàn văn) + `01` §13 dòng 650–864 (toàn §13) |
| Máy | `check-agent-artifact.ps1 -Kind docreview` → **exit 0** (`verdict=DOC-OK · P1=0 · P2=2`) · `check-feature-doc.ps1 -WP14` **không áp** (`docs/ui/*` không theo khung 16 mục — như `04b` dòng 3 tuyên bố) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep các ràng buộc cấm (`không`/`cấm`/`chỉ`) + đối chiếu §1.4 BR ↔ §4.6 ↔ §6 API ↔ §6.14 ↔ §3 | 2 phát hiện (#3 BR-33 "state + `onStateChange`" lệch §6 prop-lẻ; #4 §3.4 số 4.34 gán nhầm nền). §4.6 ↔ §6.14 (pageSize giữ trang) **đã khớp** |
| D2 chéo tài liệu / code / `D-xx` | Đối chiếu `00b` §1.1–§1.3, `04b` §1.1/§1.2/§1.4/§6, `02` §2.1/§3.3/§3.10/§3.11, `01` §4.1/§4.5, `D-329`/`D-344`/`D-352`/`D-353`/`D-354`/`D-356`/`D-357` + đọc code thật | 3 phát hiện (#2 `01` §13.9 lỗi thời; #6 cite `04b` §1.2→§1.4; #7 `01` cite "§6.4.5" không có). 36 primitive (=24+12), tên `Table`/`Card`/`DescriptionList` (04b #25/#26/#34), bản ghim `react-table 9.3.1`/`react-virtual 3.14.28`/`nuqs 2.10.3 (chờ D-xx)` **khớp `D-329`**; tab 38/34 **khớp `D-354`**; `labels` **khớp `D-353`** |
| D3 cơ chế thực thi | Mỗi BR-01…BR-34 có "Kiểm:" bằng lệnh/Playwright/Vitest; kiểm lệnh BR-01 với cấu trúc §1.2 | 1 phát hiện (#1 BR-01 `wc -l >= 14` mâu thuẫn cấu trúc thư mục, thực tế 13 tệp) |
| D4 SQL / lệnh chạy được | Quét fence: **0** khối `sql`, **0** `mermaid`; **3** khối `bash` (BR-01 dòng 94, BR-25 dòng 216, BR-26 dòng 224) | 0 phát hiện — bash **chưa chạy** vì `packages/ui/src/patterns/` chưa tồn tại ở `U45-1` (tài liệu đã ghi dòng 89–90) |
| D5 test/probe/tệp có thật | Kiểm tên tệp/dòng được nhắc: `BillTable.tsx:173-215` (CSV), `BillTable.tsx:37` (`nh:bill-cols:v1`), `BillTable.tsx:78-95` (write-through), `product/item/page.tsx:43,49,50,59-63,101-111`, `SavedFilters.tsx:9,27-53,18`, `pos.ts:223` (IndexedDB), `pos/bill/list/page.tsx:8` + `customer/list/page.tsx:13` (PAGE_SIZE=30), `lib/api.ts:32-49` (`apiGet`), `format.ts` (`int/amount/qty/money/dateTime/dateOnly`), route `order/manage` | 0 phát hiện ở D5 — mọi file:dòng **đúng**; `format.ts` có **đủ 6 hàm** (§5.3). `tools/kiem-ngan-sach-bundle.ps1` được tự nhãn "hiện **chưa có**" (đúng) |
| D6 nhãn tin cậy | Tính lại WCAG 2.1 vài cặp trên giá trị `02`: `--text-muted`/`--surface-app` = 4.43, /`--surface-alt` = 4.34; `--danger-on-soft`/`--danger-soft` sáng 7.60 / tối 7.37; `--success-on-soft`/`--success-soft` sáng 7.29 / tối 7.58 | 2 phát hiện (#4 §3.4 ghi 4.34 cho "nền app" — đúng ra 4.43; #5 "16 hành động" so với nguồn 15). §3.15 nhãn "đã tính WCAG 2.1" **đúng hướng**, các con số chính khớp `02` |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14: BR kiểm được, NFR có ngưỡng (60 fps p95 ≤16.7ms; <200KB gzip; axe 0), PII (chỉ tên cột trong storage), token `decimal`/tabular, không hardcode endpoint; §2 ghi chỗ cố ý khác Nhanh kèm lý do | 0 phát hiện nặng — §2.1 bảng "Nhanh ↔ pattern" có nguồn (`01` §2.2/§4.1/§4.2, `04` §3); "Số BR: **34**" **đúng** (BR-01…BR-34, không trùng/thiếu) |

`graph: codegraph_explore "BillTable CSV export Blob BOM semicolon exportData"` → `BillTable.xuatCsv` @`BillTable.tsx:173-215` = BOM `﻿` + `;` + CRLF + bọc `"`/nhân đôi `"`; `Table`/`TableContainer`/`TableRow` là primitive thật (`packages/ui/src/primitives/Table/Table.tsx`), `TableRow.selected` = prop hiển thị (khớp `04b` BR-30). Xác nhận BR-20/§2.1 dẫn đúng quy ước CSV đang chạy và `DataTable` có nền thật.

## Phát hiện

| # | Mức | Nhóm | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|---|
| 1 | P2 | D3 | §1.4 BR-01 (dòng 92–98) | Lệnh kiểm `find packages/ui/src/patterns -maxdepth 2 -name '*.stories.tsx' \| wc -l # >= 14` (và `'*.test.tsx' # >= 14`) **không khớp** cấu trúc §1.2: `DataTable` `grouped` "cùng folder `DataTable`, story riêng" (mục 2) và `TreeView`+`TreeSelect` "có thể chung folder `TreeView` với 2 export" (mục 14); mỗi folder một `.stories.tsx`/`.test.tsx` (dòng 73). Đếm folder thực = **13** (DataTable, Pagination, FilterBar, PageHeader, PageTabs, BulkActionBar, ColumnChooser, EditableGrid, DetailLayout, StatCard, ExportButton, Timeline, TreeView) ⇒ `wc -l` trả **13** < 14 ⇒ BR **đỏ dù đúng thiết kế** | Nêu rõ tệp thứ 14 (vd `TreeSelect.stories.tsx`+`TreeSelect.test.tsx` cùng folder `TreeView`, hoặc `DataTableGrouped.stories.tsx`) và thêm câu cho `*.test.tsx`; hoặc hạ ngưỡng cả hai lệnh thành `>= 13` |
| 2 | P2 | D2 | `01-kien-truc-ui.md` §13.9 (dòng 853–862) | Bảng "Lệch phát hiện" còn liệt kê #2–#5 như lệch **chưa sửa**, nhưng `05` hiện tại đã sửa hết: §6.14 `onPageSizeChange` **giữ trang nếu hợp lệ** (dòng 979–982) khớp §4.6 (#2); mở đầu ghi "`ColumnChooser` **không** có `storageKey`" (dòng 22) khớp §6.6 (#3); §6.1/§6.3 **đã có** `storage?: UiStorage` (dòng 779, 832) (#4); §4.6 ghi "Đổi tab/bộ lọc/**sort** ⇒ reset `page=1`" (dòng 674) (#5). Đặc biệt nếu BA làm theo #4 ("ux thêm một dòng `storage`") sẽ **thêm dòng prop trùng** | Cập nhật §13.9: đánh dấu #2–#5 "đã đóng ở `05` vòng `U45-1`"; chỉ giữ #1 (BR-33 còn câu "state + `onStateChange`" → xem #3 bảng này) và #6 (`PAGE_SIZE=30` ở `WP-47`). Không để bảng lệch đã-đóng làm người duyệt hiểu nhầm |
| 3 | P3 | D1 | §1.4 BR-33 (dòng 250–252) | Câu đầu "controlled: `state` gồm {…} + `onStateChange`" trong khi §6 API **không có** prop `state`/`onStateChange` (chỉ prop lẻ `sort`/`onSortChange`, `page`…) và ghi chú §6 (dòng 761–763) nói "pattern **không** nhận cả object — chỉ nhận lát". Câu sau đã đính chính nhưng câu đầu dễ đọc thành mỗi pattern nhận `state`+`onStateChange` (đúng lệch `01` §13.9 #1) | Sửa câu đầu thành "**controlled**, nhận **lát** state (`page`, `sort`, `filters`…) + callback tương ứng; `TableState` là kiểu của app" |
| 4 | P3 | D1/D6 | §3.4 (dòng 385) | Ghi "không dùng `--text-muted` trên **nền app** (**4.34** < 4.5; §3.15)" — nhưng §3.15 (dòng 528) và `02-token.md` §2.1 E2 (dòng 109,169) ghi `--text-muted`/`--surface-app` = **4.43**; **4.34** là của `--surface-alt` (đã dùng đúng ở §3.5 dòng 400). Bảng §3.15 sáng cũng **thiếu** cặp `--text-muted`/`--surface-alt` (4.34) | Sửa 4.34 → **4.43** cho "nền app" (hoặc ghi rõ "app 4.43 / alt 4.34"); thêm cặp `--text-muted`/`--surface-alt` = 4.34 vào bảng §3.15 sáng |
| 5 | P3 | D6 | §2.1 (dòng 285) | "Bulk đơn hàng **16 hành động** (`01` §4.2)" — `01-khao-sat-nhanh-vn.md` §4.2 (dòng 143–146) liệt kê **15** mục ("Gắn/Gỡ nhãn" gộp 1); chỉ bằng 16 nếu tách "Gắn nhãn"+"Gỡ nhãn" | Khớp nguồn: ghi **15** (hoặc nêu "15 mục; tách Gắn/Gỡ = 16" nếu cố ý) |
| 6 | P3 | D2/D5 | Header (dòng 9) | Dẫn "`04b-primitive-bo-sung.md` **§1.2** (BR-30…BR-40)" — BR-30…BR-40 nằm ở **§1.4** của `04b`; §1.2 là bảng 12 primitive | Sửa "§1.2" → "**§1.4**" |
| 7 | P3 | D2 | `01-kien-truc-ui.md` §13.1 bảng (dòng 676) | Dẫn "`D-353`; 05 §5.1; **§6.4.5**" — `05` **không có** mục §6.4.5 (labels ở §5.1; §6.4 = PageHeader/PageTabs) | Sửa "§6.4.5" → bỏ (chỉ "§5.1") hoặc "§5.1 + §6.4" |

## Không kiểm được

- **D4 — 3 khối `bash` (BR-01/BR-25/BR-26) chưa chạy:** `packages/ui/src/patterns/` chưa tồn tại ở `U45-1` (tài liệu đã ghi dòng 89–90 và BR-01 nêu rõ lệnh "chỉ có nghĩa sau `U45-2`"). Không có khối `sql` nên D4 phần SQL = không áp.
- **Axe / Playwright thật:** 14 pattern + 2 mẫu trang chưa dựng (`U45-2`/`U45-2b`) nên chưa có DOM/story; các tỉ lệ §3.15 do docrev đối chiếu chéo `02-token.md` và tính lại bằng công thức WCAG 2.1 trên giá trị token (`--text-muted`/`--surface-app` 4.43, /`--surface-alt` 4.34; `--danger-on-soft`/`--danger-soft` 7.60/7.37).
- **`check:mermaid`:** `05` và `01` §13 không có ```mermaid (chỉ sơ đồ ASCII) ⇒ không áp.
- **`check-feature-doc.ps1 -WP14`:** `docs/ui/*` dùng `## §1.` chứ không theo khung 16 mục `## 0.`…`## 15.` (như `04b` dòng 3 tuyên bố) ⇒ không áp; DoD của `05` là `check-agent-artifact -Kind docreview`.

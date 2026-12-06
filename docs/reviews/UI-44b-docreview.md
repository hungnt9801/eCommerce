# Doc review — «UI-44b» «Primitive bổ sung (12): bảng, thẻ, thông báo, điều hướng, tiến trình, hiển thị dữ liệu»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/04b-primitive-bo-sung.md` (208 dòng, vòng `U44-k1`) + chỗ vá ở `docs/ui/04-primitive.md` (BR-19/§7.2/§2/§3.1/§1.1/§1.2) |
| Ngày · vòng | 29/11/2026 · **vòng 2** (kiểm độc lập sau vá `D-357`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | 04b dòng 1–208 (toàn văn) + diff/đọc `04` §1.1/§1.2/§2/§3.1/§3.5/BR-01/BR-03/BR-19/BR-23/§5.1/§7.2 + `02-token.md` §3.3/§3.4/§3.10/§3.11 + `00b` dòng 29 + `D-353`/`D-357`/`D-70` + code `packages/ui/src/tokens/*` |
| Máy | `check-agent-artifact.ps1 -Kind docreview` → **exit 0** (`verdict=DOC-OK · P1=0 · P2=2`) · `check-feature-doc.ps1 -WP14` → 3 LOI **cấu trúc** (04b dòng 3 đã tuyên bố tài liệu UI không áp khung 16 mục; không tính) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep toàn 04b: `chỉ-đọc`/`chế độ chọn`/`onValueChange`, `as`/`headingAs`, `onRowActivate`/`onActivate`, `labels.nav`, `chọn dòng`/`bulk-select`, `disabled` của `Link` | 1 P2 còn (#2 Rating "chỉ-đọc" ↔ chế độ chọn) + 1 P3 (#7 §8 còn dải `D-348…D-356`); các mục khác đã đóng |
| D2 chéo tài liệu / code / `D-xx` | đối chiếu `04` BR-01/BR-03/BR-19/BR-23/§1.1/§1.2/§2/§3.1/§7.2, `02` §3.3/§3.4/§3.10/§3.11, `00b` dòng 29, `D-353`/`D-357`/`D-70`; `grep` token và `git status` code | 2 P3 (#3 `00b` dòng 29 còn `rev-001`; #5 `04` §3.5 chưa có hàng mới); 36/whitelist/ảnh liên kết **khớp** |
| D3 cơ chế thực thi | mỗi BR-29…BR-40 có phép kiểm; `tokens.test.ts` cho S3–S5; `Link disabled` đã bỏ khỏi §3.1/§6 | 1 P3 (#4 `Table interactive` dùng `<tr tabIndex=0>` + `Enter`, chưa có role/aria cho hành động — có từ trước, xác nhận ở `U44-v3`) |
| D4 SQL / lệnh chạy được | không có khối `sql`; khối bash BR-29: `find … '*.stories.tsx' \| wc -l` = **24**, `'*.test.tsx'` = **24** | 0 phát hiện — đúng trước `U44-k2` (tài liệu ghi `= 36` sau) |
| D5 test/probe/tệp có thật | mã màn `chn-001/einv-002/rec-003/chn-004/cat-003/sign-001` trong `docs/features/README.md`; `radix-ui@1.8.1` có `progress/toggle-group/collapsible/slot/radio-group`; `packages/ui/src/index.ts` export 24 primitive hiện có; `tokens.test.ts:10` (`tokensCss`) đọc `tokens.css` | 0 phát hiện — điều kiện `tokens.css` S3–S5 nay đã ghi ở §3.2/§8 (code thực tế còn thiếu, đúng việc của `U44-k2`) |
| D6 nhãn tin cậy | tính lại WCAG 2.1 các cặp mới trên giá trị `02`: ToggleGroup `--border-strong` 4,76/3,07; Rating `--warning-on-soft` ~7,1/~10,1; Table vạch `--action-primary` **trên `--primary-soft`** 4,82/2,55 | 1 P2 (#1 bảng §3.2 đo vạch trên `--surface` thay vì `--primary-soft`; tối < 3) |
| D7 14 quy tắc + đối chiếu Nhanh | §2 04b ↔ `01` §2.1/§2.2 + `04-web` §6.1/§6.3 + `00-kiem-ke` M-08/M-09/M-10: 36px, 12/20↔8/20, `#F8FAFC`, F1/F3/F4/F6/F8/F9/F10 **khớp**; `04` §2 Table, `04` §3.1 literal 12px, `04` §7.2 tên 12 primitive | 1 P2 (#1) + 3 P3 (#4, #5, #7) |

`graph: codegraph_explore "tokens.css surface-card border-card font-variant-numeric tracking-tight density tokens.test"` → `tokensCss` (`tokens.test.ts:10`) đọc `tokens.css` (chỗ để thêm ca S3–S5); `Tokens.stories.tsx` khối SEMANTIC/SOFT vẫn **không** có `--surface-card`, `--border-card`, `--*-border-soft`, `--font-variant-numeric`, `--tracking-tight` — khớp việc code chưa khai (đúng tiên quyết §3.2/§8).

`grep` kiểm chốt (đã chạy): `surface-card|border-card|tracking-tight|font-variant-numeric|border-soft` trên `packages/ui/src` = **0**; `tokens.css` = 142 dòng, `git status` không đổi (lần cuối `b21fd38`/N126). Xác nhận **#3 vòng 1 đã đóng ở mức tài liệu**: 04b nay ghi điều kiện tiên quyết + `tokens.test.ts`; phần code thuộc `U44-k2`, không phải lỗi tài liệu.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §3.2 (dòng 146), BR-30 (dòng 63-64), §3 (dòng 111) | Vạch chọn của `Table` là `box-shadow: inset 2px 0 0 --action-primary`, vẽ **trên nền dòng chọn `--primary-soft`**; nhưng §3.2 đo cặp `--action-primary`/`--surface` (sáng 5,48) — sai nền đối chiếu. Đo đúng trên `--primary-soft`: sáng **4,82** (đạt), tối **2,55** (`--action-primary`) và **2,93** (`--border-strong` "dự phòng") — **đều < 3**. Vậy dòng "dự phòng `--border-strong` (3,07)" là số đo trên `--surface`, không đúng chỗ vạch nằm ⇒ chế độ tối vẫn trượt 1.4.11 | Đo lại trên `--primary-soft`; cho vạch **theme-aware** (vd `--action-primary` sáng, màu sáng đạt ≥3:1 ở tối như `--link` #60A5FA ≈ 5,49) hoặc đổi nền dòng chọn tối; ghi số tối vào §3.2 và đưa vào phép kiểm Playwright ở `U44-v3` |
| 2 | P2 | §1.2 (dòng 37, 42) ↔ BR-40 (dòng 91), §4 (dòng 164), §6 (dòng 189), §3.1 (dòng 137) | Cùng một tài liệu nói hai điều: §1.2 gọi `Rating` là "primitive thư viện **chỉ-đọc**", nhưng cùng hàng ghi "`RadioGroup` khi chọn" và BR-40/§4/§6/§3.1 đều định nghĩa **chế độ chọn** (`onValueChange?`, mũi tên, `RadioGroup`, trạng thái "chọn"). `ds` không biết có dựng chế độ chọn hay không | Sửa §1.2 (dòng 37/42) thành "hiển thị 0–5, có **chế độ chọn** (`RadioGroup`) và chỉ-đọc; hiện **chưa có màn tiêu thụ** — nợ theo `D-357`, người quyết `U44-vn`". Nếu thật chỉ muốn chỉ-đọc thì bỏ chế độ chọn ở BR-40/§4/§6/§3.1 (4 chỗ) |
| 3 | P3 | `docs/ui/00b-danh-muc-thanh-phan.md` dòng 29 | `D-357` ①(2) yêu cầu xoá mọi tham chiếu `rev-001` ở `04b` §1.2 **và `00b` dòng 29**; `00b` **không** được sửa (`git status` sạch), dòng 29 vẫn "duyệt đánh giá (`rev-001`)" — trái `D-70` ③ và 04b dòng 37/42 ("chưa có màn tiêu thụ") | Sửa ô dùng của `Rating` ở `00b` dòng 29 thành "chưa có màn tiêu thụ — nợ, người quyết `U44-vn` (`D-357`)"; không dùng `rev-001` |
| 4 | P3 | BR-30 (dòng 64), §4 (dòng 165) | `Table interactive` cho dòng `tabIndex=0` + `Enter` gọi `onActivate`, nhưng `<tr>` (role `row`) **không** có role/aria cho hành động; người dùng screen reader không biết dòng bấm được. Có từ trước, không do vá vòng 2 | Xác nhận ở `U44-v3`: hoặc thêm nút/link trong ô (ưu tiên), hoặc ghi rõ giới hạn "chỉ hỗ trợ bàn phím, không phải control độc lập"; giữ A-01 là nợ của pattern (`WP-48`) |
| 5 | P3 | §3.2 (dòng 142) ↔ `04` §3.5 | 04b ghi bảng tương phản "(bổ sung `04` §3.5)" nhưng `04` §3.5 **không** có hàng cho 12 primitive mới; bảng chỉ nằm ở 04b §3.2 — người đọc `04` không thấy | Thêm 1 dòng tham chiếu ở `04` §3.5: "trạng thái chọn của 12 primitive `04b` đo ở `04b` §3.2", hoặc chép 4 hàng sang `04` §3.5 |
| 6 | P3 | §8 (dòng 205) | Item 2 còn "xác nhận không xung đột `D-348`…`D-356`" trong khi §8 header và toàn tài liệu đã chốt `D-357` | Sửa dải thành `D-348`…`D-357` |

## Không kiểm được

- **Axe / Playwright thật:** 12 primitive chưa dựng (`U44-k2`) nên không có DOM/story; các tỉ lệ ở #1 do docrev tính lại bằng công thức WCAG 2.1 trên giá trị token `02` (đặc biệt `--action-primary` #047857 trên `--primary-soft` tối #172C4D).
- **`check-feature-doc.ps1 -WP14`:** chạy lại vẫn **KHÔNG ĐẠT, 3 LOI** (thiếu heading `## 0.`…`## 15.`, "không tìm thấy BR ở §1", thiếu "Đối chiếu mô hình Nhanh") — do `docs/ui/*` dùng `## §1.` và không theo khung 16 mục; 04b dòng 3 đã tuyên bố tài liệu UI **không** áp khung này. Nếu ORCH vẫn chạy cổng đó, cần đổi heading hoặc loại `docs/ui/**` khỏi phạm vi.
- **`check:mermaid` / `kiem-link-tai-lieu.ps1`:** 04b không có Mermaid; không chạy kiểm link (ngoài phạm vi docreview).
- **`radix-ui` render thật:** chỉ xác nhận có mặt trong `radix-ui@1.8.1` (`dist/`), chưa render primitive.

## Vòng trước (vòng 1 → vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (tương phản ToggleGroup/Table) | **còn một phần** — ToggleGroup đã đóng; Table tối còn sai nền đo (đã chép lên #1) | P2 |
| 2 (sao Rating `--warning` 2,51) | đã đóng — `--warning-on-soft` ~7,04/~10,02, ghi "chỉ báo ≠ trang trí" | P2 |
| 3 (token S3–S5 thiếu trong `tokens.css`) | đã đóng ở mức tài liệu — §3.2/§8 ghi tiên quyết `U44-v2` + `tokens.test.ts` | P2 |
| 4 (`onRowActivate`/`onActivate`) | đã đóng — §4/§6/BR-30 dùng `onActivate` | P2 |
| 5 (Table chọn dòng ↔ §1.3) | đã đóng — §1.3 nói `selected` là prop hiển thị, không state | P2 |
| 6 (`Breadcrumb.labels.nav` ↔ `D-353`) | đã đóng — BR-33/§5/§6 dùng `aria-label` rời | P2 |
| 7 (`Rating` chỉ dựa `rev-001`) | **còn một phần** — 04b đã bỏ `rev-001`; `00b` dòng 29 chưa xoá + nhãn "chỉ-đọc" trái chế độ chọn (đã chép #2, #3) | P2 |
| 8 (ảnh story ngoài BR-19/§7.2) | đã đóng — `04` BR-19 + §7.2 có ngoại lệ, liệt kê 12 tên, baseline `U44-k2` | P2 |
| 9 (`04` §2 "primitive không làm bảng") | đã đóng — `04` §2 nay ghi Table trình bày ở 04b, DataTable ở WP-45 | P2 |
| 10 (`Link disabled` không có prop) | đã đóng — bỏ hàng `disabled`, ghi "dùng `Button`" | P3 |
| 11 (Kbd `+` aria-hidden) | đã đóng — `+` đọc được hoặc visually-hidden cho AT | P3 |
| 12 (miscite M-23) | đã đóng — trích `04-web` §3.1 | P3 |
| 13 ("`02` §4 mật độ") | đã đóng — sửa thành `02` §3.11 | P3 |
| 14 (icon phụ 12px ngoài `04` §3.1) | đã đóng — thêm 12px vào danh sách hằng số literal `04` §3.1 | P3 |
| 15 (`as`/`headingAs`) | đã đóng — thống nhất `headingAs` | P3 |
| 16 (ma trận thiếu primitive tĩnh, readOnly) | đã đóng — có ghi chú 3 primitive tĩnh; `readOnly ≠ disabled` | P3 |
| 17 (`04` §1.1/§1.2 còn "24") | đã đóng — thêm "(+12 ở `04b` ⇒ tổng 36)" | P3 |
| 18 (khung 16 mục) | đã đóng — 04b dòng 3 tuyên bố tài liệu UI không áp `-WP14` | P3 |

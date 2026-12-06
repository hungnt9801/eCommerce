# Doc review — «UI-47» «Shell (AppShell · Topbar · Sidebar · CommandPalette) + thí điểm màn kho»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/07-shell-thi-diem.md` (697 dòng — bản vá vòng 2) |
| Ngày · vòng | 01/12/2026 · vòng 2 (`ui-pipeline` §1.3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `07`: dòng 1–697 (toàn văn, đọc lại từ đĩa sau khi `ux` vá) · kiểm lại tại chỗ: §1.2 (d.52–72), BR-05/07/11/12/14/16/19/21 (§1.4), §3.4 (d.298–310), §3.6 (d.332–343), §3.9 hàng 4 (d.370), §4.1 (d.434), §5.1 (d.480–516), §6.3–§6.6 (d.556–611) · đối chiếu `01` §15.1–§15.6 (d.1089–1264), `04b` §1.2/§6/BR-29, `00b` §1.1/§1.2, `02` §3.10, `03-i18n` BR-09/BR-10, `decisions.md` D-329/344/346/361 |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1 (3 LOI — khung `docs/features` 16 mục, không áp dụng `docs/ui`; cùng kết quả trên `05`/`06` đã `DOC-OK`, `04b` d.3 ghi rõ) · `check-agent-artifact.ps1 -Kind docreview` → exit 0 |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đọc lại toàn văn; đối chiếu BR-11 ↔ BR-21 ↔ §3.9 hàng 4; BR-16 ↔ §3.4/§6.4 (lazy); BR-07 ↔ §3.6 ↔ §6.6 (khoá thu gọn); §5.1 ↔ §6.3–§6.6 (khoá nhãn); đếm lại BR 1–22 | **0** mâu thuẫn chặn; 1 điểm nêu ở #3/#4 (nhãn/khoảng dòng) |
| D2 chéo tài liệu / code / D-xx | đối chiếu `01` §15.1–§15.6, `04b` §1.2 #30/#32 + §6 + BR-29, `00b` §1.1/§1.2, `02` §3.6/§3.10, `03-i18n` BR-09/BR-10, `D-329/344/346/361`; đọc lại `DropdownMenu.tsx`, `Dialog.tsx`, `Sidebar.tsx`, `Topbar.tsx`, `menu.ts`, `globals.css`, `messages/vi.json`, baseline ngân sách | **0** mâu thuẫn mới; bản vá khớp `01` §15.2/§15.4/§15.6 #7 (RadioItem d.69–72/565–566/597–598; lazy d.308–310/578–580; `collapsedStorageKey` d.132–135/605–607) |
| D3 cơ chế thực thi | mỗi BR gán oracle (grep/rg, Vitest/story, Playwright, axe, `check:i18n`, `contrast`, `kiem-ngan-sach-bundle.ps1`); chạy thật các lệnh sửa được trong vòng 2 | **2** phát hiện (#1, #2): hai lệnh kiểm không cho đúng kết quả/kết luận như tài liệu ghi |
| D4 SQL / lệnh chạy được | grep `sql`/`CREATE TABLE`; chạy: BR-12 (2 lệnh), BR-14 (đã bỏ `-E`), BR-19 (đã giới hạn phạm vi) | **0 khối sql**; BR-14 chạy 0 kết quả, BR-19 chạy nhanh 0 kết quả; BR-12 lỗi base ref — #2 |
| D5 test/probe/tệp có thật | mở đúng dòng các `file:dòng` còn dùng: `Sidebar.tsx:21` (đã sửa từ `:20`), `Topbar.tsx:9-10`, `layout.tsx:26-32,39`, `menu.ts:27-124` (8/20/3), `00-kiem-ke.md:199,301-313`, `e2e/support/ui.ts:11-12,16-18,20`, `globals.css:108-130`, `PosTerminal.tsx:547-585`, `05-in.spec.ts:32`, `nhanh/01` §2.2, `nhanh/04` §4.1/§4.3; đếm 8 spec E2E, 26 route `[business]`, 36 story/36 test primitive | **0** phát hiện D5 |
| D6 nhãn tin cậy | kiểm lại các số mới/cũ: 261–266 KB của 5 route `DangKy` khớp `tools/ngan-sach-bundle-baseline.ps1:33-41`; 14.21/15.19/12.97/14.39/7.67/7.74/6.92/7.58/9.85/4.76/3.07/5.48/4.82 khớp `02`/`04b`; "chờ đo ở U47-4" vẫn giữ đúng 2 cặp | **0** phát hiện nhãn sai |
| D7 14 quy tắc + đối chiếu Nhanh | đi #1–#14 `design-doc-guidelines.md` §5; mục đối chiếu Nhanh §2 có thật, alias `nhanh/01`/`nhanh/04` đã tách khỏi `01-kien-truc-ui`; 0 khối Mermaid; mục không áp dụng có lý do | **0** phát hiện D7 |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §1.4 BR-11 (d.155–156) | Lệnh kiểm `rg -n 'nh-table'` **không có đường dẫn** nay được ghi "còn **chỉ** ở `apps/admin-web/app/[business]/inventory/bill/print/page.tsx`", nhưng chạy từ gốc repo trả 18 dòng ngoài bản in: `BillTable.tsx:316`, `BillForm.tsx:391`, `BalancesTable.tsx:27`, `TemplateTable.tsx:132`, `QueueTable.tsx:73`, `report/revenue/page.tsx:230,284`, `promotion/page.tsx:128`, `product/item/page.tsx:129`, `globals.css:71,77,87,93`, `tokens.css:71` (các màn đó thuộc `WP-48`…`WP-51`, không đổi ở đây). Kết quả mong đợi trong tài liệu là sai ⇒ `qa` chạy lệnh không kết luận được BR-11 dù bản thân tiêu chí đã hết mâu thuẫn. | Giới hạn đường dẫn đúng 6 tệp thí điểm, vd `rg -n 'nh-table' apps/admin-web/app/'[business]'/inventory/bill apps/admin-web/app/'[business]'/product/inventory apps/admin-web/app/'[business]'/report/inventory apps/admin-web/components/inventory/{BillTable,BalancesTable,BillForm}.tsx` ⇒ chỉ còn `inventory/bill/print/page.tsx`. |
| 2 | P2 | §1.4 BR-12 (d.160–162) | `BASE=tich-hop/ui` không phân giải được trong cây làm việc: `git rev-parse --verify tich-hop/ui` → `fatal: Needed a single revision`; lệnh trong tài liệu `git diff --diff-filter=DR --name-only "tich-hop/ui"...HEAD …` → `fatal: bad revision 'tich-hop/ui...HEAD'`. Nhánh tích hợp chỉ có ở remote: `origin/tich-hop/ui` tồn tại (trỏ `d944f22`), và cùng lệnh với `origin/tich-hop/ui` chạy đúng (0 / exit 0). Vậy phần sửa "so `...HEAD`" đúng hướng nhưng lệnh vẫn không chạy như cam kết D4. | Đổi `BASE=origin/tich-hop/ui` (hoặc `BASE=$(git rev-parse --verify tich-hop/ui 2>/dev/null || echo origin/tich-hop/ui)`), kèm câu "fail nếu `git rev-parse --verify "$BASE"` đỏ". |
| 3 | P3 | §5.1 (d.480, 484, 506–508, 514–516) | Tiêu đề "Khoá i18n **mới**" và câu "bảng trên **chỉ liệt kê khoá mới**" mâu thuẫn với chính bảng: 4 dòng ghi "(đã có)" (`shell.businessLabel`, `shell.expandMenu`, `shell.collapseMenu`, `shell.logout`). | Đổi tiêu đề thành "Khoá i18n (`shell`)" và câu thành "khoá **mới** là các dòng không ghi '(đã có)'; 4 khoá đã có **dùng lại**, không tạo lại". |
| 4 | P3 | §1.4 BR-11 (d.153–154) vs §3.9 hàng 2 (d.368) | Câu "**5 tệp thân màn** thay `<table className="nh-table">` bằng `DataTable`" không đúng cho route 2: pattern đích là `EditableGrid`/`LineItems`, và `.nh-table` của route 2 nằm ở `apps/admin-web/components/inventory/BillForm.tsx:391` (không phải `page.tsx`); route 1 nằm ở `BillTable.tsx:316`. Người sửa theo câu này sẽ thay lưới dòng hàng bằng `DataTable` (sai pattern đã chốt). | Ghi "5 **màn**: route 1/3/5/6 thay `.nh-table` bằng `DataTable`; route 2 thay lưới trong `BillForm.tsx` bằng `EditableGrid`" — và phạm vi lệnh kiểm theo đúng các tệp đó. |
| 5 | P3 | §1.2 (d.69–72) | Bổ sung additive ghi "`RadioGroup`/`RadioItem` … + story + test". Cổng `04b` BR-29 kiểm `find packages/ui/src/primitives -name '*.stories.tsx' | wc -l` **= 36** (hiện đúng 36 story / 36 test / 36 thư mục). Nếu `ds` tạo **tệp** story/test mới (hoặc thư mục primitive mới) thì thành 37 ⇒ cổng `04b` đỏ dù đây là biến thể additive. | Ghi rõ "thêm **case** vào `DropdownMenu.stories.tsx`/`DropdownMenu.test.tsx` **hiện có**, không tạo tệp/thư mục primitive mới (giữ 36)". |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14`:** exit 1 với 3 LOI (thiếu `## 0.`…`## 15.`, không thấy BR ở §1, thiếu "Đối chiếu mô hình Nhanh") — bộ kiểm khung `docs/features` 16 mục, không áp dụng `docs/ui` (cùng 3 LOI trên `05`/`06` đã `DOC-OK`; `04b` d.3 ghi rõ). **Không tính là lỗi tài liệu.**
- **`pnpm --filter @ecommerce/ui contrast`:** hook của vai `docrev` chặn `pnpm`; chỉ xác nhận script tồn tại; số tương phản đã truy nguồn chéo `02`/`04b`.
- **Hành vi component/axe/story:** 7 pattern shell chưa dựng ở `U47-1` (đúng lộ trình `U47-2`); không render/Vitest/axe.
- **D4:** không có khối `sql`; 2 khối `bash` — BR-14/BR-19 (sau vá) chạy đúng; BR-12 lỗi base ref (ghi ở #2); BR-01 chưa chạy được vì thư mục đích chưa dựng (tài liệu đã ghi điều kiện này).

## Vòng trước (vòng 1 → vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 1 | Trạng thái | Mức lúc đó | Bằng chứng đóng (dòng hiện tại) |
|---|---|---|---|
| 1 | đã đóng | P1 | BR-11 (d.152–156) còn **5 tệp**, TRỪ `inventory/bill/print/page.tsx`; BR-21 (d.199–202) + §3.9 hàng 4 (d.370) chốt một đường `div.nh-card`/`Table` tĩnh, không `Card` bóng, không phụ thuộc JS — hết mâu thuẫn bản in. Lệnh kiểm của BR-11 còn lỗi phạm vi, ghi thành #1 vòng 2. |
| 2 | đã đóng | P2 | BR-14 (d.172) không còn `-E`; chạy `rg -n '#[0-9a-fA-F]{3,8}' packages/ui/src/patterns --glob '*.tsx' --glob '*.css'` → 0 kết quả. |
| 3 | đã đóng | P2 | BR-16 (d.178–184): `inventory/bill` **không** `DangKy` ⇒ so `NguongByte` 200 KiB; 5 route `DangKy` (261–266 KB) so `NganSachByte`; cấm nới không `D-xx`; cấm `D-xx` sai; khớp baseline `tools/ngan-sach-bundle-baseline.ps1:23-41`. |
| 4 | đã đóng | P2 | BR-05 (d.117–118) `Dialog.title = labels.title` + nút đóng `labels.close = shell.commandPalette.close`; §6.4 (d.576) `labels` có `close`; §5.1 (d.502) có khoá — khớp `Dialog.tsx:29-34`/`04` BR-24. |
| 5 | đã đóng | P2 | §1.2 (d.69–72) + §6.3 (d.565–566) + §6.5 (d.597–598): `RadioGroup`/`RadioItem` additive bọc Radix, render `menuitemradio`; khớp `01` §15.6 #3. Còn chi tiết story/test ghi ở #5 vòng 2. |
| 6 | đã đóng | P2 | BR-07 (d.132–135) + §3.6 (d.341) + §6.6 (d.605–607): `collapsedStorageKey` **do app cấp**, không mặc định, controlled thắng storage, SSR mở, `setItem` ném ⇒ bỏ qua; khớp `01` §15.2 d.1164–1167. |
| 7 | đã đóng | P2 | §3.4 (d.308–310) + §6.4 (d.578–580) + BR-16 (d.181–182): thân `CommandPaletteBody.tsx` nạp `React.lazy` + `Suspense`, hotkey/trigger eager, không export body, bỏ lazy phải có số đo — khớp `01` §15.4/R28. |
| 8 | còn (đã chép lên bảng Phát hiện #2) | P2 | Đã đổi sang `git diff "$BASE"...HEAD` (đúng hướng), nhưng `BASE=tich-hop/ui` không phân giải trong cây làm việc ⇒ lệnh lỗi `bad revision`; `origin/tich-hop/ui` mới chạy. |
| 9 | đã đóng | P3 | BR-07 (d.128), §3.6 (d.336–337) đã dùng `Sidebar.tsx:21` (đúng dòng `width: collapsed ? 64 : 256`). |
| 10 | đã đóng | P3 | Số đo Nhanh đã tách alias: `nhanh/01`/`nhanh/04` ở d.78, 128, 213–214, 228–243, 282–285, 340, 694; `01` trần còn lại chỉ trỏ `01-kien-truc-ui.md` có liên kết. |
| 11 | đã đóng | P3 | §2 d.238: "ngôn ngữ … mặc định **không** render theo Q1 (a)" — khớp `D-346`/§9.3. |
| 12 | đã đóng | P3 | §4.1 d.434 đã ghi "Drawer (<1024) — đề xuất — Q4". |
| 13 | đã đóng | P3 | BR-21 (d.199–202) + §3.9 hàng 4 (d.370): một đường duy nhất `div.nh-card`/`Table` tĩnh, không nhắc `Card` biến thể không bóng. |
| 14 | đã đóng | P3 | BR-16 (d.182): "7 tiền tố `01` §8 (`D-361`)". |
| 15 | đã đóng | P3 | BR-19 (d.194): giới hạn `apps/admin-web/app apps/admin-web/components` + `--exclude-dir=node_modules --exclude-dir=.next`; chạy nhanh, 0 kết quả. |
| 16 | đã đóng | P3 | §5.1 (d.506–507, 609): dùng lại `shell.expandMenu`/`shell.collapseMenu`; không còn `shell.sidebar.expand/collapse`; §6.6 map `expand`/`collapse` về khoá đã có. |

## Bằng chứng đồ thị

- `graph: codegraph_explore "DropdownMenu Dialog CommandPalette RadioItem primitives"` → `DropdownMenu.tsx:46-50` chỉ có item/checkbox/label/separator (vòng 1, cơ sở cho #5); `Dialog.tsx:29-34` bắt buộc `title` + `labels.close` (xác nhận #4 vòng 1 đã đóng đúng); `CommandPalette`/`RadioItem` chưa tồn tại trong chỉ mục (chưa dựng — đúng `U47-1`).
- `graph: codegraph_explore "Topbar Sidebar ThemeDensityControls shell layout menu.ts getGrantedPermissions"` → `Topbar.tsx:4-32` (không import `ThemeDensityControls`; `h-[52px]` ở `:9`), `Sidebar.tsx:11-90` (`useState` `:12`, `width: collapsed ? 64 : 256` ở `:21`), `MENU` `lib/menu.ts:27-124`, `getGrantedPermissions` `lib/api.ts:61`.
- Kiểm bằng lệnh/Read: `rg -n 'nh-table'` → 18 dòng (ghi ở #1); `git rev-parse --verify tich-hop/ui` → fatal và `git diff "tich-hop/ui"...HEAD` → `bad revision` trong khi `origin/tich-hop/ui` chạy 0 (ghi ở #2); `find packages/ui/src/primitives -name '*.stories.tsx' | wc -l` = 36 (ghi ở #5).

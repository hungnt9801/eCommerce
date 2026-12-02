# Review code `UI-50` — POS bán lẻ · DS hoá đơn · trả hàng + mẫu `Templates/POS` (N174, `U50-4`)

- **Nhánh:** `feat/ui-wp50-pos` · **base** `tich-hop/ui` = `7bc0182` · **head** `2e63ec8` + 4 tệp vòng vá a11y (working tree, chưa commit)
- **Diff:** `git diff 7bc0182...HEAD -- apps/admin-web packages/ui` = **37 tệp, +4780 / −1477** (0 migration; K-04 ~600 dòng **không áp** vì đây là chuỗi WP UI `D-216`: nhiều hàng gộp trên một nhánh)
- **SRS:** [`docs/ui/10-pos.md`](../ui/10-pos.md) §1.2, §1.4 **BR-01…BR-24**, §4, §6, §7 · `D-387`…`D-395` · testplan [`UI-50-testplan.md`](../tests/UI-50-testplan.md) · a11y [`UI-50-a11y.md`](UI-50-a11y.md)
- **Dải đo trong vai (máy, tự chạy):**
  - `pnpm typecheck` (admin-web) ⇒ **exit 0**
  - `pnpm test` (admin-web) ⇒ **162/162 ca, 10 tệp, exit 0** (không nới test)
  - `git diff --exit-code 7bc0182...HEAD -- packages/api-client/schema.d.ts` ⇒ **exit 0**
  - `git diff --exit-code 7bc0182...HEAD -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml` ⇒ **exit 0**

> **graph:** `mcp__codegraph__codegraph_explore "apiGetSafe toPage PosBillListPage pos bills list error state"` →
> `apiGetSafe` nuốt mọi lỗi trả `fallback`, `toPage(null)` = trang rỗng ⇒ nhánh `loi` (P3-1) không chạy; `Alert` tính `role`:
> `danger/warning`→`alert`, `info/success`→`status` (xác nhận 2 dải của `PosHeader` đúng BR-21).
> `mcp__codegraph__codegraph_explore "Alert component tone role status alert packages/ui"` → `Alert.tsx:73` map role theo `tone`.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| **D1** primitive dùng chung | `apps/admin-web/components/pos/**` ghép `@ecommerce/ui` (`Tabs`, `EditableGrid`, `Kbd`, `ToggleGroup`, `AlertDialog`, `DataTable`, `Pagination`); không định nghĩa lại primitive. **Đạt** |
| **D2** chỉ token | 0 hex/rgb trong 6 tệp phạm vi + 7 tệp `terminal/*` (ca BR-20 xanh). Chỉ `1px/2px/52px` hằng hình học được phép (`D-388`). **Đạt** |
| **D3** story/test/axe cho component đổi | `AppShell.fillViewport` có story `FillViewport` + 3 ca test (mặc định không class, bật giữ landmark, axe sáng/tối); `EditableGrid` 2 prop có story `CustomRows` + 3 ca (`rowProps` mọi `<tr>`, không `tfoot`, 1-based) + axe cũ; `Templates/POS` có story 5 biến thể + `POS.test.tsx` axe sáng/tối/`Narrow`. **Đạt** |
| **D4** i18n `vi`+`en` | `vi = en` cùng tập khoá (ca BR-19 xanh); 6 namespace giữ nguyên; khoá mới dưới `common.pos.*`. **Đạt** |
| **D5** selector/URL/query/thứ tự | `tr[data-pos-dong]`, `[data-pos-tab|tab-active|tab-moi|dong-bo]`, `div.nh-card`, placeholder, `Quầy:` giữ. E2E 04/07 **phải** đổi sang selector ngữ nghĩa (`getByLabel(/^SL dòng/)`, `getByRole("spinbutton",{name:"Tiền bàn giao"})`) — đã nêu ở P3-4. **Chấp nhận** (QA quyết theo D5, hành vi giữ) |
| **D6** 0 đổi hành vi/API/pageSize | Endpoint/query/payload giữ: `sessions/current|open|close`, `bills` (POST + `Idempotency-Key=clientBillId`), `products/lookup`, `products?pageSize=8`, `customer…maxResultCount=6`, list `skipCount/maxResultCount=30`, return `maxResultCount=20`/`returns`; `thanhPayload` (`lib/pos.ts`) 0 diff. **Đạt** |
| **D7** 0 gói mới | `package.json` + `pnpm-lock.yaml` 0 diff (exit 0); ca BR-24 (import + lockfile) xanh. **Đạt** |
| **D8** ngân sách bundle | Không đo được cục bộ (build `EPERM .next/standalone` — `D-335`); fail-closed ở CI Linux (P3-3). **Chấp nhận có điều kiện** |
| **BR-01/02** | Đúng 3 route + 3 component + 7 tệp `terminal/*` (không tệp lạ); `PosTerminal.tsx` = **149** dòng ≤ **160** (`D-394`), đúng 1 effect `keydown`. **Đạt** |
| **BR-03/04/05/06** | URL/query/API giữ; selector giữ; F1…F10 + `Ctrl+Enter`/`Ctrl+Shift+Enter` guard `ctrlKey&&!altKey&&!metaKey`, bỏ qua `contenteditable`, single-flight `saving`/`dangLuu` (ca tĩnh + test `162/162`). **Đạt** |
| **BR-07/08** | `ToggleGroup` 3 chế độ `scan/search/quantity` (`D-387`), barcode ưu tiên khi `scan/quantity`, trùng `sku` ⇒ `quantity + sl`. **Đạt** (đọc mã) |
| **BR-09/10/12/13/14** | IndexedDB tab/outbox, sắp `taoLuc`, đóng tab cuối tạo tab mới; p95 14,9 ms; `tienThua`/`conNo` loại trừ (`tinhTam` cũ); CK dòng↔tổng loại trừ; outbox idempotent `eCommerce:Pos:0026`. **Đạt** |
| **BR-15/16/17/18** | `Tabs` ngữ nghĩa + `TabsContent forceMount hidden` mỗi tab + `IconButton` đóng **ngoài** `tablist`; `EditableGrid` nhãn ô `labels.cell` + `rowLabel`; `AlertDialog` thay `window.prompt` (0 prompt) + `dangGui`; phím/`role="tab"` tự khai = 0. **Đạt** (axe `12/13/14` = 0/0/0/0 theo a11y) |
| **BR-19/20** | 0 ký tự Việt ngoài comment ở 3 route + 3 component + 7 khối; 0 hex/rgb; chuỗi E2E giữ nguyên văn. **Đạt** |
| **BR-21/22/23/24** | 3 trạng thái (trừ P3-1/P3-5); 1024 một cột, không tràn ngang (`scrollHeight=clientHeight=800`, `728px`); ảnh đổi đúng **3 route + 4 story**; 0 gói. **Đạt** |
| **Bảo mật A1–A2** | Không token/secret trong client (`/api/proxy/*` qua BFF), không `localStorage`, `schema.d.ts` 0 diff; `fillViewport` **chỉ là class** trên `AppShell`, `pathname` đọc ở `ShellChrome` (`"use client"`, `usePathname`), **không** đọc pathname phía server; chỉ bật đúng `/{business}/pos/bill`. **Đạt** |
| **Multi-tenant** | UI thuần, 0 endpoint/DTO mới, 0 tầng DB. **Không áp dụng** |
| **Test/negative control** | testplan 24/24 BR; 5 NC (`NC-UI50-1…3`, `NC-4`, `NC-5`) có dòng `exit` đỏ→xanh thật ghi trong testplan; test không bị nới; `162/162`. **Đạt** |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `apps/admin-web/components/pos/terminal/ProductSearchPanel.tsx:232-258` | Mỗi `div role="option"` bọc một `<button>` ⇒ interactive lồng trong `option` (axe `nested-interactive` serious khi popover mở). **Nợ đã biết `A-05`**, không đổi hành vi trong `WP-50`. | `node_modules` axe chưa có số đo khi popover mở (a11y §7 A-05) | `fe`/`qa` (theo dõi): cho chính `option` xử lý chọn hoặc thêm 1 ca axe mở popover; **không chặn merge** |
| 2 | P3 | `apps/admin-web/app/[business]/pos/bill/list/page.tsx:72-83` | Nhánh lỗi `loi` **không đạt được**: `apiGetSafe(..., null)` nuốt mọi lỗi, `toPage(null)` = trang rỗng ⇒ API 403/500 hiển thị `EmptyState` thay vì `ErrorState` (BR-21). Có **từ trước** `WP-50` (base giống hệt), D6 cấm đổi hành vi trong đợt này. | `lib/api.ts:52-58` + `lib/pos.ts:134-147` (graph ở trên) | `fe` mở việc riêng: dùng `apiGet` trong `try` (giữ `catch` → `loi`) để nhánh `ErrorState` sống; không sửa trong `WP-50` |
| 3 | P3 | `apps/admin-web/app/[business]/pos/bill/list/page.tsx:65-70` | `from`/`to` đọc từ URL, đi vào link phân trang nhưng **không** đưa vào `qs` gọi API ⇒ chia sẻ link có `from/to` không lọc. Có **từ trước** (base y hệt). | base `7bc0182` cùng `qs` | `fe`: thêm `from/to` vào `qs` khi cố định hợp đồng; không sửa trong `WP-50` |
| 4 | P3 | `apps/admin-web/e2e/tests/04-ban-le.spec.ts:58-64` · `07-ket-ca.spec.ts:33-37` | E2E **buộc** sửa selector (`input[type=number]`→`getByLabel(/^SL dòng/)`/`input[inputmode="decimal"]`; `label>input`→`getByRole("spinbutton")`) — lệch câu D5 "E2E không cần sửa". **Chấp nhận**: selector **ngữ nghĩa** hơn (không nới, `tr[data-pos-dong]` vẫn là selector gốc), QA đã quyết theo D5, ghi ở testplan §5 #10. | testplan §3.2, §5 #10 | Giữ; ghi nhận D5 đã được ORCH/QA xử lý; không cần vá |
| 5 | P3 | `apps/admin-web/components/pos/ReturnForm.tsx:319-369` | Trạng thái "chưa tìm ⇒ hướng dẫn" (BR-21/§3.4) không render câu hướng dẫn khi chưa tìm: chỉ có Card tìm + danh sách rỗng. Base cũng không có (không phải hồi quy). | `git show 7bc0182:…/ReturnForm.tsx` không có câu hướng dẫn | `fe` cân nhắc thêm câu hướng dẫn (thuần trình bày) ở đợt sau; không chặn |
| 6 | P3 | `apps/admin-web/components/pos/VoidBillButton.tsx:174` | `appliedCount` chỉ đếm `q/warehouseId/status`, bỏ `from/to` ⇒ khi chỉ có lọc ngày, bảng rỗng hiển thị `empty` thay vì `emptyFiltered`. | đọc mã | `fe`: thêm `from/to` vào `appliedCount` nếu cần phân biệt; nit |
| 7 | P3 | `apps/admin-web` (build) | Ngân sách bundle trang `pos/bill` (`D-361`/D8) **chưa đo cục bộ** do `pnpm build` exit 1 ở `EPERM .next/standalone` (`D-335`); testplan nói fail-closed ở CI Linux. | testplan §5 #5; a11y §7 | ORCH xác nhận số đo bundle trên CI trước merge; không tự nới |

- **P1 = 0.** Không có lỗi mất tiền/sai tồn/lộ dữ liệu/không chạy được trong diff.
- **Nợ đã biết (không tự sửa, đã ghi nhận):** E2E ⑥ flaky có sẵn (badge `Chờ/Đang xác nhận`); `#18/#27` visual đỏ do DB drift ngoài UI-50 (không update ẩn); a11y `A-06…A-08` (P3).
- **E2E 04/07:** chấp nhận thay selector ngữ nghĩa (mục P3-4) — QA quyết theo D5, hành vi nhập SL/tiền và các bước sau giữ nguyên.

## Kết luận

**VERDICT: PASS**

Lý do: P1 = 0; các phát hiện còn lại là P2/P3 đã ghi rõ vị trí + cách xử lý, không chặn merge. `U50-4` đã đo lại bằng máy: typecheck 0, test 162/162, `schema.d.ts`/package/lock 0 diff; axe route `12/13/14` = 0/0/0/0; BR-10 p95 14,9 ms; BR-11 `1280×800` không cuộn trang; BR-22 `1024` một cột.

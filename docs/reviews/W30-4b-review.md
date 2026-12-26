# Review code `W30-4b` — 26/12/2026

- Nhánh: `feat/gd3-wp30-rma` · phạm vi `4802fada..375be579` (head `375be579`)
- Diff: 7 tệp, +687/−27; mã sản phẩm 3 tệp, +97/−25; còn lại là test và testplan. Không có migration, BE, story, `tools/`, lockfile.
- Hợp đồng: `D-660`, `D-415`, `D-418`; `docs/ui/05-bang-loc.md` BR-02…BR-09, BR-29; `docs/ui/04-primitive.md` §3.2.6 và bảng API `Checkbox`.
  Hàng này không thuộc `SAL-006` và không có SRS riêng.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | Memo dòng không sinh dữ liệu cũ. `Checkbox` nhánh nhẹ tương đương `Root` khi nằm ngoài `<form>`. BR-02…BR-09 giữ nguyên. Lệch nhỏ về tài liệu API (#1) và chú thích (#2). |
| B. Tiền, tồn kho, dữ liệu | Không áp dụng: diff chỉ ở `packages/ui`. |
| C. Bảo mật & multi-tenant | Không áp dụng: không endpoint, DTO hay token. |
| D. Test & vận hành | 46 ca `ds` và 35 ca `qa` xanh khi rev chạy lại; `typecheck`, `lint` exit 0. Số đo bước 16 và so ảnh chưa có (mục "Điều kiện đóng hàng"). |

### Memo dòng (`DataTableVirtual.tsx:34`, `:71`)

- Trước diff, lượt render do cuộn chỉ chạy lại `DataTableVirtualBody` với **cùng** `renderRow` của lần render `DataTable` gần nhất.
  Memo chỉ bỏ các lời gọi có cùng `index` và cùng `renderRow`, nên kết quả chỉ khác nếu `column.cell` đọc dữ liệu đổi được mà không gây render.
- `renderRow` (`DataTable.tsx:695`) là hàm khai báo trong thân component, không `useCallback`; repo không bật React Compiler
  (chỉ thấy tên trong `pnpm-lock.yaml`). Mọi lần `DataTable` render đều đổi định danh `renderRow`, nên dòng đang hiện được dựng lại:
  selection, sort, ẩn cột, mật độ, nhãn, `onRowActivate`, state của caller.
- `toggleRow` đóng trên `selectedSet` của cùng lần render, như trước diff. Chọn liên tiếp nhiều dòng vẫn cộng dồn (có ca kiểm).
- `renderRow` đọc trực tiếp `column.cell`, không đi qua `tanstackColumns` (mảng này memo theo chữ ký cột), nên không dính bản cũ của mảng đó.
- `key` ngoài vẫn là `item.key`, `key` trong vẫn là mã dòng: quy tắc remount khi đổi thứ tự không đổi.
- BR-29: `memo` nằm trong chunk nạp muộn, không thêm import tĩnh.

### `Checkbox formControl={false}` so với `Root` (`radix-ui` ghim đúng `1.8.1`)

Đối chiếu `@radix-ui/react-checkbox/dist/index.mjs`:

| Điểm | `Root` | Nhánh nhẹ | Kết luận |
|---|---|---|---|
| Ghép thành phần | `Provider` + `Trigger` + `BubbleInput` khi `isFormControl` (:129–175) | `Provider` + `Trigger` | Đúng như chú thích |
| 8 prop tách cho `Provider` | `name, checked, defaultChecked, required, disabled, value, onCheckedChange, form` | Đủ 8, không prop nào rơi xuống nút | Giống |
| `value` không truyền | Mặc định `"on"` ở `Provider` (:29) | `undefined` ⇒ cùng mặc định | Giống |
| `role`, `aria-checked`, `data-state`, `data-disabled`, `type="button"` | Do `Trigger` đặt (:98–110) | Cùng `Trigger` | Giống |
| Bàn phím, ref | `Trigger` chặn `Enter`, ghép ref (:88, :111) | Cùng `Trigger` | Giống |
| Ngoài `<form>` | `BubbleInput` mount một nhịp rồi gỡ (:42, :165) | Không mount | Trạng thái cuối giống; đây là phần tiết kiệm |
| Trong `<form>`: gửi giá trị | Có `<input>` | Không | Khác, có chủ đích |
| Trong `<form>`: `reset` | `Trigger` nghe `reset` (:90–97) | **Vẫn nghe** | Hành vi giữ nguyên, chú thích nói khác (#2) |
| Trong `<form>`: click | Chặn click của nút, phát lại từ `<input>` | Click nổi thẳng từ nút | Vô hại với `DataTable`: cả hai đều nằm trong `.ui-datatable__select-cell`, `onClick` của dòng bỏ qua |

Nơi dùng thật: chỉ `BillTable.tsx:608` bật `selectable`, bảng đó không nằm trong `<form>`. Ba nơi dùng `Checkbox` trực tiếp trong app
(`PromotionForm`, `RevenueFilterForm`, `PermissionMatrix`) không truyền prop mới nên giữ mặc định `true`, vẫn gửi `isCumulative` và `theoThang`.

### Test có bắt được lỗi không

- Bỏ memo ⇒ ca "cuộn chỉ dựng dòng mới" đỏ vì `cell` bị gọi cho cả dòng còn hiển thị (ca này đòi hơn 10 dòng giữ lại, nên không xanh rỗng).
- Memo bỏ qua `renderRow` ⇒ ca "ô đóng trên state của caller" và `qa` TC-01/02/04 đỏ.
- Bỏ `formControl={false}` ⇒ ca "không dựng `<input>`" đỏ; ca này kiểm cả việc có `button` được tạo.
- Bỏ `disabled` ở `Provider` ⇒ ca markup "khoá" đỏ. Đổi mặc định thành `false` ⇒ ca `FormData` đỏ.
- Bảy dòng negative control của testplan khớp các suy luận trên. Rev không tự đột biến được vì vai chỉ đọc.

### `D-418`

Diff không chạm `tools/`, ngưỡng, story, viewport hay kịch bản đo. Hai thay đổi giảm việc thật trên mỗi khung cuộn, không phải mẹo môi trường.

### Lệnh rev đã chạy

| Lệnh | Kết quả |
|---|---|
| `pnpm -C packages/ui test src/patterns/DataTable src/primitives/Checkbox` | 2 tệp, 46 ca, xanh |
| `pnpm -C packages/ui test -c test/vitest.qa.config.ts` | 3 tệp, 35 ca, xanh |
| `pnpm -C packages/ui typecheck` · `pnpm -C packages/ui lint` | exit 0 · exit 0 |

- graph: `codegraph_explore "DataTableBody DataTable virtualized rows Checkbox formControl data-table"` → `renderRow` → `Checkbox`; nơi dùng `Checkbox`: `DataTable`, `ColumnChooser`, `PromotionForm`, `PermissionMatrix`, story.
- graph: `codegraph_explore "BillTable InventoryReportView"` → `BillTable` → `DataTable` với `selectable`, không có `<form>` bao quanh.
- graph: `codegraph_explore "TemplateTable BalancesTable InventoryReportView DataTable rows pageSize virtual"` → `NotificationTemplatesPage` → `TemplateTable` → `DataTable`.

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `docs/ui/04-primitive.md:690` | Prop công khai mới `formControl` của `Checkbox` chưa có trong bảng API. Người dùng primitive chỉ đọc tài liệu sẽ không biết có nhánh không gửi form. | Bảng chỉ có `checked/defaultChecked/onCheckedChange` và `invalid`; diff không sửa `docs/ui/**` (`CLAUDE.md` §6). | Thêm một dòng: `formControl` · `boolean` · `true` · khi `false` không dựng `<input>`, không gửi giá trị trong form; nhánh này dùng API `unstable_*` của Radix nên phải kiểm lại khi nâng `radix-ui`. |
| 2 | P3 | `packages/ui/src/primitives/Checkbox/Checkbox.tsx:14` | Chú thích "never takes part in a `<form>`" chưa đúng, và kiểu cho phép cặp prop mâu thuẫn. `<Checkbox name="x" formControl={false} />` trong form biên dịch được nhưng mất trường `x` khi gửi mà không báo. Khi form `reset`, ô vẫn gọi `onCheckedChange`. | `react-checkbox/dist/index.mjs:90–97` (nghe `reset`), `:165` (`<input>` chỉ có ở `Root`). Hiện không nơi nào trong repo rơi vào ca này. | Sửa câu chú thích thành "không gửi giá trị; vẫn nghe `reset`". Nên cấm bằng kiểu: khi `formControl: false` thì `name`, `form`, `required` là `never`. |

Không có P1, không có P2 do diff này gây ra.

## Lỗi có sẵn (không tính vào số phát hiện)

| Mã | Mức nếu mở việc riêng | Đánh giá | Diff có làm nặng thêm không |
|---|---|---|---|
| E1 — thân bảng ảo hoá trắng | **P2** | Khi chunk đã nạp, `DataTableVirtualBody` mount cùng commit với vùng cuộn; layout effect của con chạy trước khi ref của cha được gắn, `_willUpdate` thấy `null` và không đăng ký theo dõi. App có thể gặp: `/notifications/templates` tải `pageSize=200`, ngưỡng ảo hoá là 200. Nếu có đủ 200 mẫu, mở trang lần hai bằng điều hướng trong app ra bảng 0 dòng. Dữ liệu không mất, nhưng người dùng thấy bảng rỗng. | Không. Memo chỉ tác động lên dòng đã có trong `items`; ở lỗi này `items` rỗng. Điều kiện kích hoạt nằm ở phần mã diff không đổi. |
| E2 — cuộn bị kéo về cuối khi ô chọn đang focus | P3 | Cần `maxHeight`, ô chọn dòng đang focus và nhảy `scrollTop` xa. Chưa màn nào trong `apps/admin-web` truyền `maxHeight`; cuộn bánh xe không bị (QA đo). | Không thấy. Khoá, thứ tự mount và phần tử nhận focus không đổi; QA ghi hành vi y hệt trước và sau. |

E1 nên có một hàng việc riêng trước release. Hai hàm `renderVirtual` trong test gọi `rerender` để vượt qua E1, nên bộ test hiện tại
**không** phát hiện được lỗi này; khi sửa E1 cần bỏ lần `rerender` đó để có ca tái hiện.

## Điều kiện đóng hàng (chưa kiểm được ở lượt này)

Verdict dưới đây chỉ nói về mã. Hàng `W30-4b` trong `docs/agents/bang-phien-gd3-3.md` còn đòi hai bằng chứng mà testplan chưa có:

1. Bước 16 trên CI Linux tại SHA có diff này, in đủ 3 lượt của `templates-crud-danhsach--rows-1000` và `patterns-datatable--rows-1000`,
   kèm số lượt vượt trước và sau. Lấy nguyên một lượt CI, không chọn lượt và không ghép lượt (`D-418`). Chưa có số này thì **chưa** được
   kết luận rằng tối ưu đạt mục tiêu `D-660`.
2. So ảnh không đổi ngoài dự kiến (bước 27).

## Kết luận

VERDICT: PASS

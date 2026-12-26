# Testplan W30-4b — memo dòng ảo hoá và ô chọn dòng không `<input>` ẩn (`D-660`)

Commit kiểm: `1b4ba89b` (phiên N309, chuỗi `gd3-3`). Việc hiệu năng trong `packages/ui`, không có SRS/BR của `SAL-006`.
Hợp đồng liên quan: BR-08 (ảo hoá ≥ 200 dòng) ở `docs/ui/05-bang-loc.md`; tiêu chí bước 16 theo `D-415`, giữ nguyên.

## 1. Rủi ro và ca kiểm

`ds` = `packages/ui/src/**/*.test.tsx` · `qa` = `packages/ui/test/datatable-virtual-d660.test.tsx` ·
`trình duyệt` = Playwright trên `storybook-static` (story 1000 dòng, theme sáng và tối).

| Ca | Rủi ro | Kiểm bằng | Tầng |
|---|---|---|---|
| R1 | Dòng memo hiện dữ liệu cũ khi state của caller đổi | `ds` "ô đóng trên state của caller không hiện dữ liệu cũ" | UI |
| R2 | Ẩn cột mà dòng đang memo không đổi | `qa` TC-04; trình duyệt (ColumnChooser) | UI |
| R3 | Cuộn lại dựng mọi dòng (mất tác dụng tối ưu) | `ds` "cuộn chỉ dựng dòng mới vào cửa sổ" | UI |
| R4 | Ô chọn dòng lại dựng `<input>` ẩn | `ds` "cuộn không dựng input ẩn", "không dựng input ẩn lúc mount" | UI |
| R5 | Chọn dòng sai hoặc mất khi cuộn đi rồi về | `ds` "chọn lần lượt nhiều dòng cộng dồn"; trình duyệt | UI |
| R6 | Chọn tất cả / bỏ một / bỏ tất cả lệch khi cuộn | `qa` TC-01; trình duyệt | UI |
| R7 | Caller xoá selection mà dòng không đổi | `qa` TC-02; trình duyệt (nút "Bỏ chọn") | UI |
| R8 | Space / Enter / chuột / focus trên ô chọn và trên dòng | `ds` "Space và chuột bật/tắt"; `qa` TC-05; trình duyệt | UI |
| R9 | Sắp xếp khi ảo hoá: lựa chọn không theo mã | `qa` TC-03 (1000 dòng trên trình duyệt không có story sắp xếp) | UI |
| R10 | `aria-rowcount` / `aria-rowindex` sai sau cuộn | `qa` TC-03, `test/patterns.integration.test.tsx`; trình duyệt | UI |
| R11 | Bảng grouped hoặc dưới ngưỡng bị đổi hành vi | `qa` TC-06; trình duyệt (`Default`, `Grouped`, `20Rows`) | UI |
| R12 | Markup / ARIA ô chọn đổi (kể cả theme tối) | `ds` "markup giống hệt bản mặc định", "axe cả hai theme"; trình duyệt | UI |
| R13 | Ô chọn mặc định không còn gửi giá trị trong `<form>` | `ds` "mặc định vẫn gửi giá trị trong form" | UI |
| R14 | Ô khoá (`disabled`) bấm được ở nhánh `formControl={false}` | `ds` "markup giống hệt bản mặc định — khoá" | UI |

Tầng domain, app service, endpoint, OpenAPI: không áp dụng (không đổi BE, DTO hay API).

## 2. Lỗi có sẵn, ngoài phạm vi commit (không sửa, không thêm test đỏ)

- **E1** — chunk ảo hoá đã nạp, mount thêm bảng ≥ 200 dòng ⇒ thân bảng 0 dòng tới lần render sau của `DataTable`
  (cuộn không cứu được). Tái hiện y hệt trên bản dựng trước `1b4ba89b` và trên bản sau.
- **E2** — bảng có `maxHeight`, checkbox dòng đang focus, nhảy `scrollTop` xa (không phải bánh xe) ⇒ vị trí cuộn bị
  kéo về cuối. Y hệt trước và sau. Cuộn bánh xe từng nấc 200 px (10 nấc) không bị.

## 3. Số đo

| Lệnh (trong `packages/ui`) | Kết quả |
|---|---|
| `pnpm exec vitest run` (trước khi thêm ca `qa`) | 100 tệp, 910 ca, xanh |
| `pnpm exec vitest run src/patterns/DataTable src/primitives/Checkbox` | 46 ca, xanh |
| `pnpm exec vitest run -c test/vitest.qa.config.ts` | 29 ca có sẵn + 6 ca mới = 35, xanh |
| `pnpm build-storybook` | exit 0 |
| Playwright trên bản dựng (script tạm của QA, không commit) | 106 đạt, 0 trượt |
| `pnpm typecheck` · `pnpm lint` | exit 0 · exit 0 |
| `pnpm exec vitest run` (chạy lại sau khi thêm ca `qa`) | 910 ca, xanh |
| `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/05-bang-loc.md` | exit 1: "SRS khong co BR o §1" (tiêu đề `## §1.` script không đọc được) |

Console khi kiểm trình duyệt: 0 lỗi; script bỏ qua đúng một cảnh báo sẵn có "Runtime config is deprecated" của Next.
Bước 16 (`D-415`) không đo trong lượt kiểm này.

## Negative control

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-26 | NC-a | packages/ui/src/patterns/DataTable/DataTableVirtual.tsx:71 | renderRow doi dinh danh moi lan cuon (mat memo) | Set-Location packages/ui; pnpm exec vitest run src/patterns/DataTable src/primitives/Checkbox; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-b | packages/ui/src/patterns/DataTable/DataTable.tsx:729 | o chon dong lai dung input an | Set-Location packages/ui; pnpm exec vitest run src/patterns/DataTable src/primitives/Checkbox; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-c | packages/ui/src/primitives/Checkbox/Checkbox.tsx:28 | mac dinh formControl=false (mat gui form) | Set-Location packages/ui; pnpm exec vitest run src/patterns/DataTable src/primitives/Checkbox; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-d | packages/ui/src/primitives/Checkbox/Checkbox.tsx:82 | nhanh nhe bo qua disabled | Set-Location packages/ui; pnpm exec vitest run src/patterns/DataTable src/primitives/Checkbox; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-e | packages/ui/src/patterns/DataTable/DataTableVirtual.tsx:34 | memo bo qua renderRow (dong giu du lieu cu) | Set-Location packages/ui; pnpm exec vitest run src/patterns/DataTable src/primitives/Checkbox; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-qa1 | packages/ui/src/patterns/DataTable/DataTableVirtual.tsx:34 | memo bo qua renderRow (ca qa) | Set-Location packages/ui; pnpm exec vitest run -c test/vitest.qa.config.ts test/datatable-virtual-d660.test.tsx; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-26 | NC-qa2 | packages/ui/src/patterns/DataTable/DataTable.tsx:722 | aria-rowindex lech 1 (ca qa) | Set-Location packages/ui; pnpm exec vitest run -c test/vitest.qa.config.ts test/datatable-virtual-d660.test.tsx; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

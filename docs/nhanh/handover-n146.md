# Handover phiên N146 — `U45-2b` (WP-45, chuỗi `ui-1`): U2 dựng XONG 7 pattern bổ sung + 2 mẫu trang

- **Hàng:** `U45-2b` (loai `ui`, bước **U2 dựng**, vai `ds`; 3 batch) · **Nhánh:** `feat/ui-wp45-bang-loc` · **Phiên:** `N146`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U45-2b` (WP-45) · `docs/ui/05-bang-loc.md` §1.2 hàng 2/9–16, §3.8–§3.14, §4.1–§4.5, §5.1–§5.4, §6.7–§6.13, §7 · `D-329` (ghim gói) · `D-353` (nhãn) · `D-359` (12 câu U45-1) · `D-291` (vá cùng hàng/nhánh).
- **Tiền đề:** `U45-2` (`N145`) đã `xong` — 7 pattern lõi + 392 test; probe WP-45 **XANH**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N146, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` | 0 | XANH — "WP-45 không có mã tài liệu" |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1210** link · **2465** backtick · 0 chết |
| `pnpm --filter @ecommerce/ui test` | 0 | **392/392** (49 tệp) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm lint` | 0 | 0 error · **12 warning** (có sẵn, `apps/admin-web`) |
| `git status --short` · `docker compose ps` | — | sạch · postgres+redis running (5433/6380) |

### 1.2 `ds` batch 1 — DataTable `grouped` · EditableGrid · DetailLayout · StatCard (commit `35227fd`)
- **DataTable `mode="grouped"` (additive)** — BR-16: mỗi nhóm = một `<tbody>`, dòng đầu `<th scope="rowgroup">` + nút gập/mở `aria-expanded` + `labels.groupCount(n)`; header nhóm **không** checkbox; sort trong nhóm; chọn-tất-cả chọn dòng con; `tfoot` tổng toàn bộ; `mode` mặc định `"list"` giữ nguyên props cũ. Thêm `mode`/`groupBy`/`groupOrder` + type `DataTableGroup`.
- **Vá lỗi có sẵn `toggleAllOnPage`** (nhánh đảo) + **2 ca regression** (checked ⇒ `new Set()`, indeterminate ⇒ chọn mọi id trang) — decider `TIEN_LE` (D-291, trong cùng WP/nhánh).
- **EditableGrid** (BR-17): ô nhập có nhãn `aria-label`; giá trị **chuỗi** (`1,5`/`1.5`); `Enter`/`Tab`/`Shift+Tab`/`Esc`/`ArrowUp/Down`; `aria-invalid`; `lineKey`; `readOnly`; `tfoot` chỉ hiển thị `totals`. Prop additive `rowLabel?: (row, rowNumber) => string` (mặc định số dòng 1-based).
- **DetailLayout** (BR-18): grid `minmax(0,1fr) 320px`, rail sticky `overflow:auto`; ≤1024px 1 cột, rail xuống dưới; thứ tự DOM main trước.
- **StatCard** (BR-19): nhãn 13/500 `--text-muted-strong`; giá trị `--font-size-3xl/4xl` + tabular; delta chip tông + mũi tên + dấu + chữ; `href` ⇒ cả thẻ `<a>`; sparkline SVG `aria-hidden` + bảng số `visually-hidden`; `loading` skeleton; `error` "—" + chữ lỗi; `delta=0` "không đổi"; `labels` bắt buộc.
- Story mới; test: **392 → 423**.

### 1.3 `ds` batch 2 — ExportButton · Timeline · TreeView/TreeSelect (commit `fd129ac`)
- **ExportButton** (BR-20): CSV thuần (`csv.ts`) — **UTF-8 BOM**, phân cách **`;`**, **CRLF**, bọc **mọi** ô `"` + nhân đôi `"`; tên tệp `<screenSlug>-YYYY-MM-DD.csv` (Asia/Ho_Chi_Minh); `scope="filtered"|"selection"`; `disabled` khi 0 dòng; `loading` + `aria-busy`; `scopeHint(n)`; props additive `selectedRows`/`total`/`screenSlug` + `ExportPayload`; **không** `.xlsx`.
- **Timeline** (BR-21): `<ol>` + `<time dateTime>` (`dd/MM/YYYY HH:mm`), tông `info|success|warning|danger` kèm icon + nhãn chữ; `loading` skeleton 3 · `empty` · `error` `role=alert` + `onRetry`; `onLoadMore`. Thêm `timeOnly()` + `dateTimeDMY()` additive vào `src/lib/format.ts`.
- **TreeView/TreeSelect** (BR-22): `role=tree/treeitem`, `aria-level/expanded/selected`, `aria-checked` khi `checkable`; ma trận phím đủ (`↓/↑/→/←/Home/End/*`/typeahead/`Enter/Space`/`Ctrl+Space`); roving tabIndex; `loadChildren` async + Spinner + `aria-busy`; `TreeSelect` trong `Popover` (`modal=false` mặc định + prop `modal`), footer Xoá/Xong, Esc trả focus; dữ liệu qua props; 3 trạng thái riêng; `TreeNode.hasChildren` additive; **không** dùng `Combobox`.
- Story §7; test: **423 → 459**.

### 1.4 `ds` batch 3 — 2 mẫu trang + chuẩn hoá tên story §7 (commit `f80fc68`)
- `packages/ui/stories/Templates/CRUD/DanhSach.stories.tsx` (BR-23): `PageHeader` → `PageTabs` → `FilterBar` → toolbar (`1–20/N` · `Pagination` · `ColumnChooser`) → `BulkActionBar` (khi chọn) → `DataTable` (dòng tổng) → `Pagination` đáy; `ExportButton` + "Thêm mới"; story `20Rows`/`1000Rows`/`Loading`/`Empty`/`EmptyFiltered`/`Error`.
- `packages/ui/stories/Templates/ChiTiet.stories.tsx` (BR-24): `PageHeader` + tab động theo trạng thái + `DetailLayout` (main `DescriptionList`/`Card`; rail `Timeline` + hành động) + `Breadcrumb`; story `DonHang`/`PhieuKho`/`Loading`/`Error`.
- `.storybook/main.ts` thêm glob `../stories/**/*.stories.@(ts|tsx)`; axe cho mẫu trang ở `src/templates/{DanhSach,ChiTiet}.test.tsx` (sáng + tối).
- **Chuẩn hoá tên story về đúng §7** (decider, D-291): `Default`/`Grouped`/`20Rows`/`1000Rows`/`Pinned`/`Compact`/`Selected`; `SavedFilters`; `Badges`; bỏ `Toi`/`AllStates`/`Compact` (trừ DataTable) và story ngoài §7 (theme sáng/tối/compact do toolbar). Logic/test component **không** đổi.
- test: **459 → 487** (58 tệp).

### 1.5 `ux` — đặc tả additive khớp code (commit `0627cb9`, `docs/ui/05-bang-loc.md`)
- §3.14 (`TreeSelect` `modal=false` mặc định + `modal=true` trap); §5.1 (nhãn EditableGrid/StatCard/Timeline/TreeView add); §5.3 (`dateTimeDMY`/`timeOnly` + ghi nợ `dateTime()` lệch → WP-47); §6.7 (`rowLabel`); §6.9 (`labels` bắt buộc mọi instance); §6.10 (props ExportButton + `ExportPayload`); §6.12 (`TreeNode.hasChildren`, `TreeSelectLabels` confirm/search, `modal`, `TreeViewLabels`/`TreeSelectLabels`); §7 danh sách story chuẩn (+`DataTable/20Rows`). **34 BR** giữ nguyên.

### 1.6 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui test` | 0 | **487/487** (58 tệp; nền 392 → **+95**) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm lint` | 0 | 0 error · **12 warning** (không mới) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | Storybook build thành công — có `Templates/CRUD/DanhSach` + `Templates/ChiTiet` |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0/0 | 82/82 path · **0 drift** |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **78 = 78** khoá |
| `pnpm --filter @ecommerce/ui contrast` | 0 | **28/28** tối · **14/14** sáng AA; 4 WARN nợ E2–E5 (không mới) |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1210** link · **2465** backtick · 0 chết |
| BR greps (vi trong pattern · `next-intl` · hex/rgb · `var(--nh-` · `permission|...|Can` · `nuqs|next/navigation`) | — | **0 · 0 · 0 · 0 · 0 · 0** |
| BR-01 oracle (13 thư mục · 14 export · 2 template story) | 0 | đạt |
| `pwsh -File tools/kiem-tat-ca.ps1` (checkout chính) | **1** | bước 1–13 xanh; bước 14 `test-cong` **59/60**, ca hỏng **Y1** do 3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` dùng API Windows (`D-339`) — **0 tracked, 0 trong diff** |
| **`pwsh -File tools/kiem-tat-ca.ps1` (worktree sạch @ `0627cb9`)** | **0** | **14/14 bước · 432,9 s** — build 89,1 · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck+Vitest · lint · contrast · storybook 14,4 · i18n · `gen:api` 2,8 · DB **25/25** · test-cong **60/60** |

> **Worktree sạch:** đo tại `D:/Projects/Tools/eCommerce-n146` (nhánh đo tạm `wp45-n146-measure`, đã `git branch -D` + `git worktree prune`) đúng SHA `0627cb9`; bootstrap `pnpm install` (2m37) + `npm --prefix tools install` + `dotnet build` (0 error/9 warning) + `pnpm gen:api` trước cổng. Thư mục tạm còn 1 tệp bị khoá (`Invalid argument` khi xoá) — dọn sau khi tiến trình nguồn dừng (xem §5).

## 2. Chưa xong / cắt giữa

**Không có trong `U45-2b`** — 7/7 pattern bổ sung + 2 mẫu trang dựng xong, mọi cổng U2 xanh (kể cả `kiem-tat-ca` **exit 0** trên worktree sạch). Phần còn lại của WP-45 **đã có hàng riêng** (cắt có quyết định):

- `U45-3` — U3 kiểm: 1000 dòng cuộn 60 fps (p95 ≤ 16,7 ms), ngân sách bundle < 200 KB gzip, a11y vai trò bảng/sort cây, `rev`; phủ **toàn bộ** pattern `U45-2` + `U45-2b`; so ảnh theo id story §7.
- `U45-4` — F6 OPS + G6 `-DayDu` + tài liệu triển khai UI-45 (tạo ở U45-4) + FF `tich-hop/ui`.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema, không chạm DB. Chỉ thêm/đổi tệp trong `packages/ui` + `docs/ui/05-bang-loc.md`. Không có gói mới (`D-329`/`D-359` giữ nguyên: `@tanstack/*` đã ghim ở U45-2; **không** cài `nuqs`).

## 4. Quyết định mới

**Không có `D-xx` mới.** `decider` chốt **10 câu mở** (4 batch 1 + 6 batch 2) đều `TIEN_LE` (không ghi `D`):
- B1: nhãn additive thiếu §5.1 · `rowLabel(row, n)` · `StatCard.labels` bắt buộc · vá `toggleAllOnPage` trong WP-45.
- B2: props ExportButton additive · Timeline `labels.error/loading` · TreeView `confirm/search` + `TreeNode.hasChildren` · `TreeSelect modal=false` mặc định · **giữ additive `dateTimeDMY`/`timeOnly`** (không đổi `dateTime()` toàn cục; thống nhất ở **WP-47**) · tên story = id §7.

Căn cứ: `D-353`, `D-359` ⑥, `D-291`, tiền lệ `handover-n145` §4 (prop additive vào đặc tả, không `D`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `format.ts` `dateTime()` trả **giờ trước** ("14:20 04/11/2026") lệch §3.13/§5.3 ("dd/MM/YYYY HH:mm") | **WP-47** | WP-45 dùng additive `dateTimeDMY`/`timeOnly`; đổi toàn cục chạm ~14 tệp `apps/admin-web` (ngoài phạm vi WP-45). `rev` U45-3 chỉ ghi nhận. |
| 2 | Thư mục tạm `D:/Projects/Tools/eCommerce-n146` còn tệp bị khoá | ORCH/người | `git worktree prune` **đã gỡ metadata + xoá nhánh đo**; tệp bị khoá do hardlink/tiến trình — `Remove-Item -Recurse -Force` khi tiến trình nguồn dừng |
| 3 | Story `Toi`/`AllStates`/extra đã bỏ để khớp §7 | `U45-3` (qa) | QA so ảnh **chỉ** theo id §7; theme sáng/tối/compact qua toolbar Storybook |
| 4 | Đặc tả `05-bang-loc.md` thay đổi **additive sau** DOCREV `DOC-OK` của U1 | `U45-3` (rev) | §3.14/§5.1/§5.3/§6.7/§6.9/§6.10/§6.12/§7 — chỉ bổ sung/khớp API thật, giữ 34 BR |
| 5 | Ngân sách bundle + 60 fps 1000 dòng chưa đo | `U45-3` | BR-29/BR-08; virtual đã `import()` động |
| 6 | `pnpm build` gốc repo EPERM `.next/standalone` | người/CI | Nợ nền `D-335` (Windows); CI Linux xanh; **0 tệp `apps/admin-web`** đổi |
| 7 | Nợ cũ A-13/A-14/A-09 · `D-334` checker | `ds`/`ux`/`rev`/người | Nền, không chạm phiên này |
| 8 | `pnpm-lock.yaml` **không** đổi phiên này | — | 0 gói mới |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Đang chờ; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | `D-334` sửa regex checker testplan | **Sửa checker** | Đã ghi nợ | Phiên `ops`/người sửa `tools/agents/check-agent-artifact.ps1` |
| 3 | A-14 — gạch chân Link inline (P3) | **Gạch chân thường trực** | Primitive giữ BR-40 | `ux` cập nhật `04` BR-40 + `decider` `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U45-2b` (WP-45) → mở `U45-3` (WP-45).**

- Hàng kế `U45-3` (U3 kiểm, `qa`/`a11y`/`rev`): testplan UI-45 (tạo mới ở U45-3) phủ **34 BR** (gồm BR-16…BR-24 của U45-2b); so ảnh route **0 ảnh** + story theo **đúng id §7**; axis **60 fps** 1000 dòng (p95 ≤ 16,7 ms, Playwright `requestAnimationFrame`); **ngân sách** trang danh sách < 200 KB gzip JS; a11y theme sáng/tối (axe 0 serious/critical); `rev` review toàn bộ pattern U45-2 + U45-2b (D1–D8, BR-25…BR-33); negative control đỏ→xanh cho test mới.
- Sau đó `U45-4` (F6 OPS + G6 `-DayDu` + `UI-45-deploy.md` + FF `tich-hop/ui`).
- Bằng chứng vào: `probe-cong-tai-lieu -CheDo Code -WP WP-45` XANH (đã XANH ở N146).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp45-bang-loc` cắt từ `origin/tich-hop/ui` (`befcc92`); N145 thêm 4 commit code + 1 commit đóng phiên; N146 thêm **4 commit** — `35227fd` batch1 · `fd129ac` batch2 · `f80fc68` batch3 · `0627cb9` đặc tả — và commit đóng phiên N146 (handover + `07` §13 + registry). Nguồn sự thật `git log -1`.
- So với `origin/tich-hop/ui`: **77 tệp · +13563 / −21** (gồm N145 + N146; `pnpm-lock.yaml` +70 từ U45-2, **không đổi** ở N146).
- **Push** `origin/feat/ui-wp45-bang-loc` sau **từng** điểm xanh batch + sau commit đóng phiên. **Không** FF lên `tich-hop/ui` ở hàng `U45-2b` (chỉ ở `U45-4` khi G6 xanh). **Không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main` (người).

---

**Hàng rào agent** (phiên `N146`): `ds` **3 lượt** (batch1 84 tool · batch2 94 tool — chạm trần 70 turn, resume để sửa comment BR-32 + trả báo cáo · batch3 94 tool — chạm trần 70 turn, tệp đã đủ, ORCH tự chạy cổng) · `decider` **2 lượt** (4 câu batch1 + 6 câu batch2, đều `TIEN_LE`) · `ux` **1 lượt** (đặc tả additive). Hook báo "thiếu khối JSON cuối" ở `ds`/`ux`/`decider` — **dương tính giả** như N142–N145 (JSON có trong handback; `decider` thiếu khoá `agent/outcome/choice` theo khuôn cũ). `git status` cuối phiên đúng vùng ghi (`ds` → `packages/ui/**`; `ux` → `docs/ui/05-bang-loc.md`; ORCH → `docs/nhanh/**`, `docs/agents/**`, `agents/state/**`); **0 tệp `apps/admin-web`, `e2e`, `messages`, `schema.d.ts`, `.claude/**`**; 0 `.cs`, 0 migration.

# Review code `UI-45` — 2026-12-01 (N147, hàng `U45-3`, chuỗi `ui-1`)

- Nhánh: `feat/ui-wp45-bang-loc` · base `origin/tich-hop/ui` (`befcc92`) · head `25bdc56`
- Diff: **129 tệp / +15 280 −33** — 0 migration, 0 `.cs`, 0 `packages/api-client/schema.d.ts`. Đây là **3 hàng xếp chồng**
  `U45-2` (`N145`) + `U45-2b` (`N146`) + `U45-3` (`N147`), không phải một PR 600 dòng: sản phẩm là **14 pattern dữ liệu**
  (`DataTable`·`EditableGrid`·`FilterBar`·`Pagination`·`PageHeader`·`PageTabs`·`BulkActionBar`·`ColumnChooser`·`StatCard`·
  `Timeline`·`TreeView`·`TreeSelect`·`DetailLayout`·`ExportButton`) + **2 mẫu trang** (`Templates/CRUD/DanhSach`, `Templates/ChiTiet`)
  + harness story 46 ca + prop `maxHeight` (`D-360`).
- SRS: `docs/ui/05-bang-loc.md` (đọc §1.4 **BR-25…BR-34**, §2 vùng cấm, BR-27/29/32/33) · `docs/ui/01-kien-truc-ui.md` §4.3/§8 ·
  quyết định `D-329` (bản ghim, virtual nạp động) · `D-353` (nhãn qua props) · `D-359` (lưu bộ lọc/cột) · `D-360` (`maxHeight`).
- Đối chiếu: `docs/tests/UI-45-testplan.md` (34 BR) · `docs/reviews/UI-45-a11y.md` (a11y PASS 0 P1, `N147`).
- `graph: codegraph_explore "DataTable maxHeight TableContainer tabIndex scroll container" -> TableContainer primitive giữ nguyên
  (chỉ `className`+`...rest`, `Table.tsx:33-44`); `maxHeight` additive ở `DataTable.tsx:211-218` + :840-849 (`tabIndex` chỉ khi
  prop, không style khi `undefined`); `mode` mặc định `"list"` giữ nguyên (`DataTable.tsx:187-194`); `DataTable` gọi
  `DataTableBase` → `DataTableInner` (controlled: `sort`/`onSortChange`, `selection`/`onSelectionChange`, `visibleColumns`/`onVisibleColumnsChange`).`

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | 14 pattern + 2 mẫu trang đúng BR-01…BR-34. Hợp đồng controlled (BR-33): `DataTable` nhận prop lẻ + callback, `Pagination` (`page`/`onPageChange`/`onPageSizeChange`), `PageTabs` (`value`/`items`), `FilterBar` (`filters`/`onSubmit`/`onApplySaved`); pattern **không** sở hữu `TableState`. `...rest` forward (`FilterBar.tsx:169,342`; `PageTabs.tsx:53-58`; `Pagination.tsx:130,148`). |
| B. Tiền, tồn kho, dữ liệu | **Không áp dụng** — thư viện UI thuần: 0 entity, 0 app service, 0 migration, 0 `.cs`, 0 tiền/tồn. `DataTable.summary` dùng `int()`/phép cộng số hiển thị, không tính tiền nghiệp vụ. |
| C. Bảo mật & multi-tenant | **Không áp dụng** tenant/`[Authorize]` (0 endpoint). BR-32: `rg 'permission|requirePermission|Can' packages/ui/src/patterns` = **0**. 0 import `@/`, `@ecommerce/api-client`, `fetch`/`axios` (`wc -l` = 0). 0 secret/PII trong pattern. |
| D. Test & vận hành | 16 tệp test (14 pattern + 2 template) đều có `toHaveNoViolations` (axe sáng+tối). Testplan phủ **34/34 BR** (31 ✅ + 3 🟡 ghi nợ: BR-08·BR-29·BR-33). NC-U45-1..4 ghi `exit 1 (đỏ) → khôi phục → exit 0 (xanh)` ở §6 log. 0 test rỗng, 0 `.skip/.only/.todo`. |

## §1. Đối chiếu D1–D8 (`ui-pipeline`)

| # | Kết quả | Bằng chứng |
|---|---|---|
| **D1** | ĐẠT | Pattern dùng chung ở `packages/ui/src/patterns/**`; `git diff --name-only … -- apps/admin-web/app apps/admin-web/components apps/admin-web/messages packages/api-client` = **rỗng** (0 định nghĩa lại UI). |
| **D2** | ĐẠT | `rg '#[0-9a-fA-F]{3,8}|rgba?\(' packages/ui/src/patterns packages/ui/src/templates` = **0**; `rg 'var(--nh-'` = **0** (dùng token ngữ nghĩa). |
| **D3** | ĐẠT | 16 `*.stories.tsx` + 16 `*.test.tsx`; mỗi pattern có `jest-axe`/`toHaveNoViolations`; `build-storybook` exit 0 (testplan). |
| **D4** | ĐẠT | `rg` ký tự Việt trong `src/patterns` (bỏ `.stories`/`.test`) và `*.css` = **0**; `rg 'next-intl|useTranslations' packages/ui/src` = **0**; nhãn qua `labels` (D-353), Việt chỉ trong story/test data. |
| **D5** | ĐẠT | 0 tệp `apps/admin-web/{app,components,messages,test}`; chỉ `apps/admin-web/e2e/visual/**` (harness ảnh) đổi; selector/URL giữ nguyên (BR-27). |
| **D6** | ĐẠT | `git diff --stat … -- '*schema.d.ts'` = **rỗng**; 0 `.cs`, 0 `Migrations/`; không đổi API/nghiệp vụ. |
| **D7** | ĐẠT | `packages/ui/package.json`: `@tanstack/react-table 9.3.1` + `@tanstack/react-virtual 3.14.28` — **ghim chính xác** đúng `D-329` (cài ở `U45-2`), không beta/rc, không gói mới ngoài danh sách. Virtual **nạp động** `lazy(() => import("./DataTableVirtual"))` (`DataTable.tsx:59`) ⇒ story 20 dòng không kéo mã ảo hoá. |
| **D8** | ĐẠT (có ghi chú) | Chunk `DataTable` main **14 697 B** gzip-9 + lazy `DataTableVirtual` **11 061 B** gzip-9 (khớp testplan; 20Rows không request lazy). Ngân sách route <200 KB gzip **chưa đo** do `admin-web build` EPERM `.next/standalone` (`D-335`) ⇒ nợ `U45-4`/`WP-47`, không phải P1. |

## §2. Bất biến code / bảo mật / ranh giới gói

- **Controlled, không URL (BR-33):** `rg 'nuqs|next/navigation|useRouter|useSearchParams' packages/ui/src` = **0**. Pattern chỉ phát callback.
- **Không quyền (BR-32):** grep `permission|requirePermission|Can` = **0**; `BulkActionBar`/`ExportButton` không tự suy quyền từ dữ liệu.
- **Ranh giới gói:** 0 import `@/`, `@ecommerce/api-client`; 0 `fetch`/`axios`; pattern chỉ phụ thuộc `@ecommerce/ui` nội bộ + primitive + `D-329` pins.
- **`"use client"`:** 12/15 tệp pattern `.tsx` có directive; 3 tệp không có (`PageHeader`, `DetailLayout`, `PageTabs`) **không dùng hook** (chỉ props/`onClick` forward) — đúng, không cần directive.
- **LocalStorage (D-359 ③):** `FilterBar.storageKey` là **opt-in**, adapter injectable; `resolveDefaultStorage()` trả `null` khi SSR và bọc `try/catch` (`lib/storage.ts:17-20`); id bộ lọc sinh trong event handler (`FilterBar.tsx:285`), không sinh lúc render ⇒ không lệch hydration.
- **`maxHeight` (`D-360`) additive:** prop mặc định không set; `TableContainer` primitive **không đổi** (`maxHeight` trong `src/primitives` = 0); `style`/`tabIndex=0` chỉ khi prop có; test "omitted" khẳng định `style.maxHeight === ""` + `tabindex === null` (`DataTable.test.tsx:784-792`). 2 story `1000Rows` bỏ wrapper `70vh`, truyền `maxHeight="70vh"` trực tiếp (`DataTable.stories.tsx:192`, `DanhSach.stories.tsx:411`). Không còn `h-[70vh]`/wrapper.

## §3. Test + negative control

| Hạng mục | Kết quả |
|---|---|
| Vitest đơn vị | 490/490 (58 tệp) — testplan §bằng chứng; 16 tệp test có assertion thật (`it`/`test` 4–28 ca/tệp, tổng cơ sở 152 + `it.each`), 0 test rỗng. Không chạy lại được trong vai REV (hook `guard-shell` chặn `pnpm`) — ORCH chạy lại theo DoD. |
| Tích hợp QA | 9/9 `vitest.qa.config.ts` (`packages/ui/test/patterns.integration.test.tsx`, 9 ca). |
| Axe | 46 story × 2 theme = 92 lượt: critical 0 · serious 0 (`.run/axe-story-patterns-summary.json`). |
| Negative control | `NC-U45-1` (rowgroup), `NC-U45-2` (aria-rowcount), `NC-U45-3` (EditableGrid Enter), `NC-U45-4` (TreeView ArrowRight): log §6 ghi **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**. |
| Perf/ngân sách | p95 **17,80 / 19,10 ms** > ngưỡng 16,7 — ghi **đỏ trung thực**, BR-08 giữ 🟡, **không** đánh xanh. Route <200 KB gzip chưa đo (EPERM), nợ `U45-4`/`WP-47`. |

## §4. Phạm vi & migration

- `git diff --name-only origin/tich-hop/ui...HEAD` ngoài `packages/ui`, `apps/admin-web/e2e`, `docs/**`, `agents/state` chỉ có **`pnpm-lock.yaml`**.
  Lý do hợp lệ: `U45-2` cài đúng 2 gói **`D-329`** ghim chính xác (`@tanstack/react-table 9.3.1`, `@tanstack/react-virtual 3.14.28`),
  khai báo trong `packages/ui/package.json` — không thêm gói ngoài danh sách, không beta/rc. Đây là thay đổi **có chủ** của chuỗi
  `ui-1`, không phải sửa lockfile ngoài lề. Không đụng `eCommerce.slnx`, `Directory.Packages.props`, `.claude/**`, `ci.yml`.
- **Migration:** 0 `.cs`, 0 `Migrations/` — **không áp dụng** cho gói UI.

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `packages/ui/src/patterns/DataTable/DataTable.tsx` (perf) | BR-08 p95 vượt ngưỡng 16,7 ms trên headless Windows (17,80 / 19,10; median ~16,6) — nợ hiệu năng đã ghi đỏ, không đánh xanh. | `.run/perf-story-patterns-summary.json`; testplan §5 mục 1, BR-08 🟡 | `ops` đo lại trên CI/Windows có GPU hoặc nâng ngưỡng có duyệt (`D-360`); chủ nợ `U45-4`. Không chặn merge (P1=0). |
| 2 | P3 | `docs/tests/UI-45-testplan.md:163-166` | Bảng NC §6 còn dòng placeholder `chờ ORCH: đỏ exit __ → … xanh exit __` trong khi log `:212-215` đã điền `exit 1 → exit 0`. Văn bản cũ mâu thuẫn bằng chứng mới. | so `:163-166` với `:212-215` | QA xoá câu "chờ ORCH" / trỏ về bảng log; không ảnh hưởng code. |
| 3 | P3 | `docs/tests/UI-45-testplan.md:61,200` | Ngân sách route **<200 KB gzip** chưa đo được (`admin-web build` EPERM `.next/standalone`, `D-335`); BR-29 giữ 🟡. | testplan §5 mục 8 | Nợ `U45-4`/`WP-47` đo trên môi trường build được; không phải lỗi diff. |
| 4 | P3 | `tools/agents/check-agent-artifact.ps1` (`-Kind testplan`) `D-334` | Cổng testplan exit 1 vì không đọc heading `## §1.` của SRS; ORCH kiểm tay. | testplan §5 mục 10 | Nợ người sửa checker; không thuộc WP-45. |

## Kết luận

Không có **P1**. 14 pattern + 2 mẫu trang tuân thủ D1–D8 và BR-25…BR-34: controlled, 0 URL/nuqs, 0 quyền, 0 hex/rgb, 0 chuỗi tiếng
Việt ngoài story/test, 0 phụ thuộc ngoài `D-329`, `maxHeight` additive không đụng primitive. `pnpm-lock.yaml` chỉ thêm 2 gói ghim
`D-329` (hợp lệ). 4 phát hiện còn lại là **nợ có chủ** (P2 perf, P3 tài liệu/cổng), không chặn merge.

VERDICT: PASS

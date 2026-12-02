# Review code UI-49 — 02/12/2026 (vòng 2)

**VERDICT: PASS** — P1 = 0. Vòng 1 kết luận CHANGES với **P1-1** (BR-02 file-scope) đã **ĐÓNG** bằng `D-384` (TẠM CHỐT, choice a) + `ux` sửa `docs/ui/09` §1.4 BR-02 + §8 cùng PR; lệnh BR-02 **đã amend** in ra **0 tệp** ngoài danh sách. Không có lỗi tiền/tồn/trạng thái/bảo mật/migration. Nợ còn: **P2 = 1** (BR-17 no-JS skeleton) + **P3 = 7**, có chủ.

- **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · base `origin/tich-hop/ui` · head `69f3b19` (`N169`, hàng `U49-4`)
- **Diff:** 101 tệp, **+10555 / −1483** so với `origin/tich-hop/ui` (gồm docs, ảnh visual PNG, test; phần mã thật ở `apps/admin-web` + `packages/ui`).
- **SRS:** `docs/ui/09-chuyen-dot-2.md` (đã đọc §1.2, §1.4 BR-01…BR-30 **bản amend vòng 2**, §1.5, §3.10, §5.3, §6.1–§6.6, §7, §8). Quyết định: `D-376`…`D-384`; `D-353`/`D-359`/`D-361`/`D-380`/`D-381`/`D-382`/`D-383`.
- **Tham chiếu:** `docs/reviews/UI-49-a11y.md` (vòng 2 PASS), `docs/tests/UI-49-testplan.md`, `.claude/skills/code-review/SKILL.md`, `.claude/skills/nextjs-admin-rules/SKILL.md`.
- **Phạm vi tầng (K-06):** UI thuần trình bày — 0 domain/app-service/endpoint/DTO/migration. Tầng `200·401·403`, tiền/tồn (B) **không áp dụng**; vẫn soi `decimal`/format hiển thị.

## Vòng 1 → vòng 2

| # | Trạng thái | Nội dung |
|---|---|---|
| P1-1 | **ĐÃ ĐÓNG** | BR-02 file-scope: 6 tệp `packages/ui` (StatCard a11y A-01, 2 CSS cascade, 2 test `src/templates/`) nằm ngoài danh sách hẹp. Đóng bằng `D-384` (choice a — chấp nhận đúng 6 tệp, additive, 0 đổi API, chỉ WP-49) + `ux` amend §1.4 BR-02 + §8. Lệnh BR-02 đã amend → **0 tệp**. |
| — | Mới đo lại | `BASE=origin/tich-hop/ui; git diff --name-only "$BASE"...HEAD -- packages/ui \| grep -vE '<danh sách hẹp + 6 tệp D-384>'` → **rỗng** (grep exit 1); `git diff --exit-code … package.json/pnpm-lock/schema.d.ts` → **exit 0**. Code delta **không đổi** so vòng 1 ⇒ test giữ admin **121/121**, ui **869/869**. |

## Đã kiểm (D1–D8 · `ui-pipeline` §2)

| # | Kết quả | Bằng chứng máy (lệnh + số) |
|---|---|---|
| **D1** Component dùng chung ở `packages/ui` | **ĐẠT (ngoại lệ `D-384`)** | `Chart`/`PrintPreview`/`PrintTemplate` đúng thư mục mới + re-export `index.ts`; 6 tệp ngoài danh sách hẹp được `D-384` chấp nhận (additive, 0 đổi API) — lệnh BR-02 amend in **0 tệp**. |
| **D2** Chỉ token (0 hex/rgb) | **ĐẠT** | `rg -n '#[0-9a-fA-F]{3,8}\|rgba?\(' packages/ui/src/patterns/{Chart,PrintPreview,PrintTemplate}` → không match (exit 1). |
| **D3** Story + test + axe | **ĐẠT (dẫn lại)** | `pnpm -C packages/ui test` → **869/869** (99 tệp) exit 0; story `Patterns/Chart` 5 + `Templates/{Dashboard,BaoCao}` 8 = 13 ảnh baseline; axe story 118 lượt `serious 0` (dẫn `docs/reviews/UI-49-a11y.md` §2). |
| **D4** i18n `vi` = `en` | **ĐẠT (parity qua test)** | `pnpm -C apps/admin-web test` chạy ca **BR-22** (`flatten(vi).sort() == flatten(en).sort()`, 6 namespace, khoá ASCII) → xanh trong **121/121**. `check:i18n` không tự chạy được dưới guard `read+test` (không có `pnpm run`); đếm proxy dòng leaf hai tệp bằng nhau. |
| **D5** Giữ `data-testid`/URL/tham số | **ĐẠT** | 7 testid mới đủ: `order-list`, `order-detail`, `product-list`, `report-revenue`, `print-bill`, `dashboard`, `login-form` (`rg -n data-testid` 8 route + `LoginForm.tsx:35`). `pageSize` 20 + `pageSizeOptions=[pageSize]` ở `OrderListTable.tsx:265`, `ProductListTable.tsx:194`; endpoint/param giữ (`/api/v1/orders`, `/api/v1/products`, `/api/v1/reports/revenue`, `/api/v1/reports/orders/summary`). |
| **D6** Không đổi nghiệp vụ/API | **ĐẠT** | 2 server action/luồng auth giữ (`app/login/page.tsx:17-36`); 2 lời gọi dashboard `apiGetSafe` giữ (`page.tsx:46-49`); idempotency/transition payload `OrderActions` giữ (xem §“Kiểm thay đổi phiên này”). |
| **D7** 0 gói mới | **ĐẠT** | `git diff --exit-code origin/tich-hop/ui...HEAD -- packages/api-client/src/schema.d.ts apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml` → **exit 0**. |
| **D8** Ngân sách bundle | **Chưa đo trực tiếp** | `typecheck`/`test` hai gói xanh; bundle gate `tools/kiem-ngan-sach-bundle.ps1` **chưa chạy ở rev** — dẫn `D-361` baseline 261 KiB (testplan đã ghi xanh; chưa xác nhận lại phiên này). |

**Cổng tự chạy (số thật, không tin lời vai khác):**

| Lệnh | Kết quả |
|---|---|
| `pnpm -C apps/admin-web test` | **121/121** (9 tệp) exit 0 |
| `pnpm -C packages/ui test` | **869/869** (99 tệp) exit 0 |
| `pnpm -C apps/admin-web typecheck` | exit 0 |
| `pnpm -C packages/ui typecheck` | exit 0 |
| `pnpm -C apps/admin-web lint` | exit 0 (0 error · 5 warning **có sẵn** ở `pos/*`, `e2e/08-xuat-csv.spec.ts` — ngoài delta) |
| `pnpm -C packages/ui lint` | exit 0 (`--max-warnings=0`) |
| `git diff --exit-code … schema.d.ts/package.json/pnpm-lock.yaml` | exit 0 |
| `rg 'recharts\|chart\.js\|echarts\|d3-\|bwip\|qrcode' packages/ui/src …` | 0 match |
| `rg -l '"use client"' packages/ui/src/patterns/{Chart,PrintPreview,PrintTemplate}` | rỗng (0 tệp) |
| `rg -n 'aria-describedby' packages/ui/src/patterns/Chart` | ≥ 1 (`Chart.tsx:143`, `RatioChart.tsx:134` + test) |
| **BR-02 file-scope (amended §1.4)** | **0 tệp** (grep exit 1; 6 tệp `D-384` đã loại) |
| Playwright visual `-g "#(2\|3\|4\|6\|7\|11\|15\|19) \|en · E[12]"` | **chưa chạy được ở rev** (guard `read+test` không cho `pnpm … exec playwright`); dẫn testplan §3.1: rebaseline 10/10, clean 62/62 ×2, story 378/378. |

## Dò code bằng đồ thị (theo vai REV)

- `graph: codegraph_explore "ExportButton onExport columns rows filename csvValue buildCsv DashboardStats StatCard"` → `ExportButton.handleClick` tự dựng CSV (`packages/ui` `buildCsv`) rồi gọi `onExport(payload)` **nếu có**; `ExportCsvButton.xuat` tải blob từ `@/lib/report buildCsv` (BOM `﻿` + `;` + CRLF) ⇒ **BR-12 giữ nguyên** định dạng, call site `report/revenue:160` đổi sang `RevenueExport` (đúng danh sách wrapper) nhưng nội dung CSV không đổi.
- `graph: codegraph_explore "… DashboardStats StatCard"` → `DashboardStats` render `StatCard` **không** truyền `ariaLabel`; `StatCard.tsx:270` chỉ gắn `aria-label` khi có prop ⇒ tên truy cập lấy từ nội dung (A-01 đã đóng), API prop giữ.
- `graph: codegraph_explore` xác nhận `StackedBarChart` là adapter gọi `<Chart>` (server), `Chart.id="dashboard-revenue-chart"` / `"report-revenue-chart"` + `alternativeTableId="revenue-table"` trỏ `RevenueTable.tsx:90` (`id="revenue-table"` tồn tại) ⇒ **D-382/BR-14 đạt**.

## Rò rỉ token/secret phía client & ranh giới RSC/client

- Không thấy token/secret/PII mới trong 8 route + 12 wrapper: mọi lời gọi API đi qua BFF/`apiGet`/`apiGetSafe` phía server; client wrapper chỉ nhận **chuỗi đã format** + `labels`.
- `"use client"` đúng chỗ: 12 wrapper + `OrderActions` + `ExportCsvButton` là client; `Chart`/`ChartTable`/`PrintPreview`/`PrintTemplate`/`StackedBarChart` là **server** (`rg -l '"use client"'` trên 3 thư mục = rỗng).
- Không truyền hàm qua biên RSC: `cell`/`rowKey`/`onPageChange`/`csvValue`/`sparklineAlt` nằm trong wrapper (`OrderListTable`/`ProductListTable`/`RevenueStats`/`DashboardStats`); page server chỉ render wrapper.
- `[Authorize]`/multi-tenant không áp (UI thuần, không endpoint mới).

## Hợp đồng trọng tâm

| BR / D | Kết quả | Bằng chứng |
|---|---|---|
| **BR-02** ranh giới tầng + 0 gói + ngoại lệ `D-384` | ĐẠT | Lệnh BR-02 amended in **0 tệp**; manifest 0 diff; 6 tệp ngoại lệ đúng `D-384` (§1.4/§8). |
| **BR-03** URL/param/endpoint/`pageSize=20` | ĐẠT | Xem D5; `OrderActions` giữ `/v1/orders/${orderId}/transitions\|/cancel` (2 match); dashboard 2 lời gọi giữ. |
| **BR-04** 7 `data-testid` mới + selector E2E | ĐẠT | 7/7 hiện diện (D5); `input[name=username\|password]`, `h1`, `role=button` “Đăng nhập”/“In” giữ. |
| **BR-12** adapter `ExportCsvButton` BOM `;` CRLF | ĐẠT | `graph` ở trên; `ExportCsvButton` vẫn `export function ExportCsvButton`, `buildCsv` từ `@/lib/report` (BOM `﻿` + `;` + `\r\n`); nút tải 1 tệp. |
| **BR-16/BR-17** in server-render, không JS | **P2 (BR-17)** | `PrintPreview`/`PrintTemplate` server, `rg 'useEffect\|window\.'` 0; 2 route in giữ `data-testid="bill-print"`, khổ 380/A4, `?ids≤20`. Nhưng xem P2-1: no-JS lần tải đầu hiện **skeleton**, không thấy bản in. |
| **BR-29** không đổi nghiệp vụ/API | ĐẠT (một lưu ý P3) | `schema.d.ts` 0 diff; idempotency/optimistic giữ; 8 luồng E2E dẫn testplan 8/8; test không giảm (admin 121, ui 869). `reasonText` chuyển sang i18n chỉ đổi nội dung audit ở `en` (P3-4). |
| **BR-18** 0 Barcode/QR | ĐẠT | `PrintTemplate` chỉ có khe `barcodeSlot`/`qrSlot` (mặc định không render); `rg bwip\|qrcode` = 0; 2 route in không có QR. |
| **D-381** sentinel `null` dashboard | ĐẠT | `page.tsx:46-49` fallback `null`; `if (kpi === null \|\| doanhThu7Ngay === null)` → `ErrorState` + `Link` “Thử lại”; `daTongHop=false`/`ngayTongHopMoiNhat=null` vẫn `—` + không `role=alert`; `0` vẫn `0` (Vitest BR-24 xanh trong 121). |
| **D-382** `Chart.id` → `data-testid` → `"chart"` | ĐẠT | `Chart.tsx:63` `resolveChartId`; test khẳng định `chart-summary`/`x-summary`/`doanhThu-summary`; >1 Chart truyền id (`dashboard-revenue-chart`, `report-revenue-chart`). |
| **D-383** `grouped`/`aria-rowcount` hoãn | ĐẠT (không P1) | `OrderListTable.tsx:256` `mode="grouped"`; không truyền `aria-rowcount`; `th[scope=rowgroup]` do `DataTable` cấp; theo D-383 không coi thiếu là P1. |
| **D-384** ngoại lệ phạm vi tệp | ĐẠT | Amended BR-02 loại đúng 6 tệp; không có tệp thứ 7 (lệnh in 0 dòng); additive, 0 đổi API/tiền/trạng thái. |

## Kiểm thật các thay đổi phiên này

| Commit | Nội dung | Kết luận |
|---|---|---|
| `f36b147` | `FilterBar.css` thêm `.ui-app-shell .ui-filterbar{padding:0}` (0,2,0) + `EditableGrid.css` scoping `.ui-editable-grid …` (0,2,0) | Đúng mục đích ổn định cascade ảnh 0px (D-338); 2 tệp closed-pattern đã được `D-384` chấp nhận cùng SRS amend ⇒ **hợp lệ**. |
| `c41904b` | `StatCard` bỏ `aria-label` tự sinh + chèn phân cách; `order/manage/[id]` `--text-muted-strong`; `OrderActions` trigger luôn render + `aria-expanded`/`aria-controls` + focus; login `<main>` | Đóng đúng A-01..A-04; `StatCard.tsx` (closed-pattern) đã được `D-384` chấp nhận; API `ariaLabel?` giữ ⇒ **hợp lệ**. Các tệp `apps/admin-web` OK. |
| `05-in.spec.ts` | `đ` → `₫` | **Đúng §5.3** (“Tiền tổng … `₫`”); test-only, không nới lỏng (vẫn khẳng định đúng số tiền từ chứng từ). |
| `manhinh.ts` | 2 rule **hẹp** cho ảnh: #11 bảng in 7 cột ép `#` 40px + SKU phần dư; #6 14 tab ép badge `.ui-count-badge` 2.5rem | Test-harness-only, không mask nội dung; hợp lệ D-338/D-364 (mask hẹp có bằng chứng). Không ảnh hưởng production. |
| `06-br17-br30.spec.ts` | no-JS 2 route in + reduced-motion `.ui-chart` | Test thật (Chromium, `javaScriptEnabled:false`, `emulateMedia`), nhưng chính header ghi nhận nợ skeleton (P2-1). Chưa chạy lại ở rev — dẫn testplan. |

## Phát hiện (vòng 2)

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| P2-1 | P2 | `apps/admin-web/app/[business]/loading.tsx:9-11` (bọc mọi route con) + `e2e/visual/specs/06-br17-br30.spec.ts:12-16` | **BR-17 (in không phụ thuộc JS):** `loading.tsx` gốc `[business]` khiến lần tải đầu với JS tắt hiển thị **skeleton**; nội dung in nằm trong HTML server (`content()`) nhưng bị kẹt template stream ⇒ người in không-JS **thấy skeleton**, không thấy hoá đơn/phiếu. Test đã hạ từ “visible” xuống `toBeAttached`. | Header spec tự ghi nhận; nội dung đúng là có trong HTML (spec `content()` assert). Không mất tiền/tồn/trạng thái. | `fe` (+`ux` nếu phải sửa BR-01/BR-24 vì danh sách 5 `loading.tsx`): giới hạn `loading` vào route danh sách/chi tiết (route group) hoặc thêm loading cho 2 route in trả nội dung; nếu giữ, ghi `docDeviation` trong SRS. |
| P3-1 | P3 | `apps/admin-web/components/report/StackedBarChart.tsx` (`summary`, `formatValue`) | `toLocaleString("vi-VN")` hardcode: route `en` (`en-03-dashboard`) hiển thị nhóm số kiểu `1.470.000` thay vì `1,470,000` trong summary/bảng Chart. | Đọc diff; §5.3 yêu cầu theo `locale`. Chỉ hiển thị, không sai số tiền. | `fe`/`ds`: truyền `formatValue` theo `locale` (đã có `money/int` ở page) hoặc nhận `locale` prop. |
| P3-2 | P3 | `packages/ui/src/patterns/PrintTemplate/PrintTemplate.tsx:133` | Bảng `Lines` dùng `.ui-print-template__table`, **không** mang `.nh-table` ⇒ typography/viền bản in khác bảng app (nợ đã biết). | Đọc mã + ảnh #8/#11 đã rebaseline. | `ds`: bổ sung class token tương đương `.nh-table` trong phạm vi `PrintTemplate` (additive). |
| P3-3 | P3 | 2 route in — nhãn enum loại/chiều lấy `lib/stock.ts`/`lib/pos.ts` | Nhãn tiếng Việt cả ở locale `en` (ngoài phạm vi i18n của 8 route, nợ đã biết). | `rg` mẫu nhãn trong page in. | `fe`: đưa qua `next-intl` khi mở rộng phạm vi; ghi nợ có chủ. |
| P3-4 | P3 | `apps/admin-web/components/order/OrderActions.tsx` (transition `reasonText`) | `reasonText` chuyển sang `t("reasonConfirmed")/t("reasonReturned")`: `vi` trùng nguyên văn cũ, nhưng `en` gửi audit text tiếng Anh lên API (payload đổi nội dung tự do ở `en`). | vi: `Xác nhận đơn — chốt giữ chỗ và xuất kho.` khớp cũ; en: `Confirm the order — reserve stock and ship.` | `fe`: chấp nhận được (audit tự do) — ghi chú vào SRS §3.4 hoặc giữ hằng `vi` cho `reasonText`. |
| P3-5 | P3 | `06-doi-trang-thai-don` (E2E) | Flaky đã biết (không đo lại phiên này). | Nợ chuyển tiếp testplan. | `qa`: ổn định fixture/retry có kiểm soát; không nới ngưỡng. |
| P3-6 | P3 | `D-334` checker · `D-335` build Windows | Nợ hạ tầng đã biết, ngoài delta. | `decisions.md`. | `ops`/ORCH theo dõi. |
| P3-7 | P3 | A-05..A-08 (`docs/reviews/UI-49-a11y.md` §8) | Harness Storybook, tự in 400 ms, phủ `hep` 7 route, ca phím `<summary>`. | Dẫn a11y vòng 2. | `qa`/`ux`, không chặn. |

## Kết luận

- **P1 = 0.** P1-1 (BR-02 file-scope) **đã đóng** bởi `D-384` + `ux` amend `docs/ui/09` §1.4 BR-02 + §8; lệnh BR-02 amended **in 0 tệp**; manifest/schema 0 diff; code delta không đổi so vòng 1 nên test giữ **admin 121/121 · ui 869/869**.
- **P2 = 1** (BR-17 no-JS lần tải đầu hiện skeleton do `[business]/loading.tsx`).
- **P3 = 7** (nợ có chủ: format `vi-VN` hardcode, `.nh-table` bản in, enum `en`, `reasonText`, flaky E2E, D-334/D-335, A-05..A-08).
- Không phát hiện lỗi **tiền/tồn kho/quyền/bảo mật/idempotency/migration**; `schema.d.ts` + manifest 0 diff; typecheck/lint hai gói xanh; 6 tệp `packages/ui` ngoài danh sách hẹp đã được `D-384` phê duyệt (additive, 0 đổi API).

VERDICT: PASS

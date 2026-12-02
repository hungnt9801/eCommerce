# Testplan `UI-49` — Chuyển màn đợt 2 (Đơn hàng · Sản phẩm · Báo cáo · In · Đăng nhập · Trang chủ)

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/09-chuyen-dot-2.md` — §1.2 (8 màn + 4 component + 12 wrapper + 5
  `loading.tsx`), §1.4 **BR-01…BR-30**, §1.5 (`D-376`…`D-383`), §3, §4 (hành vi), §5 (i18n/định dạng), §6 (API
  component), §7 (đúng **10 ảnh route** §7.1 + **13 ảnh story mới** §7.2).
- **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · **Phiên:** `N169` · hàng `U49-4` (`loai=ui`, chuỗi `ui-1`, bước U3 kiểm),
  **lượt 1/2** của `qa`. Lượt 1: testplan + test tĩnh/hành vi Vitest + đăng ký 13 story vào harness ảnh. Lượt 2
  (`qa-2`): ảnh route/story, axe, no-JS, E2E, bundle, màn hẹp, negative control thật.
- **Bối cảnh `N168` (`U49-3`):** `packages/ui` đã dựng `Chart`/`RatioChart`/`Sparkline`/`ChartTable`,
  `PrintPreview`/`PrintTemplate`, 3 story (`Patterns/Chart` 5 export; `Templates/Dashboard` 4; `Templates/BaoCao` 4);
  `fe` đã chuyển 8 màn + 12 wrapper + 5 `loading.tsx`. Test admin-web trước phiên: **86/86**.
- **Phạm vi QA lượt này:** `docs/tests/UI-49-testplan.md`; test `apps/admin-web/test/ui49-chuyen-dot-2.test.ts`
  (**35 ca**); sửa **test-only** `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` (thêm đúng 13 story
  §7.2). **Không** sửa mã sản phẩm; không chạy `build`/visual/axe ở lượt 1.
- **Phần không thuộc QA lượt này:** `a11y` và `rev` review (2 vai sau của `U49-4`); negative control + ảnh/axe.

> **Phạm vi tầng (K-06):** UI thuần trình bày — **0** domain rule, **0** app service, **0** endpoint/DTO mới,
> **0** migration. Tầng Domain/Application/API `200·401·403` **không áp dụng**. Tầng đo lượt này: Vitest
> admin-web (**86 → 121 ca**, +35), `check:i18n` (1481 = 1481), `typecheck`, `lint` (0 error), `git diff` manifest.
> Tầng đo lượt 2: Playwright E2E (8 luồng), Playwright visual (10 route + 13 story), axe (route + story 2 theme),
> Playwright no-JS (2 route in), `kiem-ngan-sach-bundle.ps1`, màn hẹp 1024.

## 1. Phủ BR

- **Tổng BR: 30** · có ≥ 1 bằng chứng trong testplan: **30** · ✅ đo đạt trực tiếp lượt này: **7** · 🟡 còn điểm
  chờ lượt 2 hoặc nợ có chủ: **23**.
- **Lưu ý `D-334`:** SRS dùng heading `## §1.` nên `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/09-chuyen-dot-2.md`
  **không đọc được** §1 và báo `SRS khong co BR o §1` ⇒ **exit 1** dù testplan phủ đủ. **ORCH kiểm tay 30/30**;
  QA **không** sửa SRS/checker.
- **Lưu ý negative control:** bảng ở mục **Negative control** mới là **kế hoạch**; bằng chứng `exit` chỉ được
  điền sau khi `qa-2` chạy thật. Lượt 1 **không** bịa số.

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** (đúng 8 route + 4 component + 12 wrapper + 5 loading; 0 route xoá) | `test/ui49-chuyen-dot-2.test.ts` nhóm `BR-01` **3 ca** (8 route · 4 component · 12 wrapper + 5 `loading.tsx`); `git diff --diff-filter=DR origin/tich-hop/ui...HEAD -- apps/admin-web/app` = 0 | Vitest tĩnh + git | ✅ |
| **BR-02** (ranh giới tầng; 0 gói) | `BR-02/BR-13/BR-23` **4 ca** (12 tệp 0 hex/rgb; pattern/CSS 0 hex/rgb; 0 import `recharts\|chart.js\|echarts\|d3-\|bwip\|qrcode` trong `packages/ui/src` + 2 `package.json`). `git diff origin/tich-hop/ui...HEAD -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml packages/api-client/src/schema.d.ts` = **0 tệp** | Vitest + git | ✅ |
| **BR-03** (giữ URL/tham số/API/`pageSize`) | `BR-03` **6 ca**: order `PAGE_SIZE=20` + 8 tham số + 2 endpoint; detail `?tab=` + `maxResultCount=50`; product `q,status,page` + `pageSize=20`; revenue `tu,den,nguon,theoThang` + 2 endpoint; 2 route in giữ endpoint + `TOI_DA_PHIEU=20`; login `next` + dashboard 2 read-model | Vitest tĩnh | ✅ |
| **BR-04** (giữ selector + 7 `data-testid` mới) | `BR-04` **2 ca**: đủ `order-list/order-detail/product-list/report-revenue/print-bill/dashboard/login-form`; giữ `bill-print`, `input[name=username\|password\|next]`. **8 luồng E2E xanh ⇒ lượt 2 (qa-2) đo** | Vitest + E2E lượt 2 | 🟡 |
| **BR-05** (ranh giới RSC/client) | `BR-05` **3 ca**: `Chart/PrintPreview/PrintTemplate` 0 `"use client"`; 5 page server 0 `<DataTable\|<Pagination\|<ExportButton\|<StatCard`; 12 wrapper đều `"use client"`; `pnpm typecheck` exit 0 | Vitest + tsc | ✅ |
| **BR-06** (`order/manage` grouped + 3 trạng thái + axe) | `BR-03` static (8 tham số); `OrderListTable.tsx:256` `mode="grouped"`, `pageSizeOptions={[pageSize]}`; `DataTable.tsx:1031` `scope="rowgroup"`; **3 trạng thái DOM + axe 0 ⇒ lượt 2 (qa-2) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-07** (`order/manage/[id]` 3 tab) | `BR-03` static (`?tab=`, `info/lines/history`, `history maxResultCount=50`); **3 tab render + `aria-current` + axe 0 ⇒ lượt 2 (qa-2) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-08** (`OrderActions` trình bày, 2 endpoint, 0 hex) | `BR-08` **1 ca**: regex `v1/orders/\$\{orderId\}/(transitions\|cancel)` = **2**; 0 hex; `aria-expanded={hienHuy}` + `aria-controls="order-cancel-panel"` + `<Alert>`/`<Card>`/`<FormField>`. **Vitest bấm 1 lần + axe 0 ⇒ lượt 2** | Vitest tĩnh | 🟡 |
| **BR-09** (`OrderStatusBadge` token) | `BR-09` **1 ca**: 0 hex; render thật 6 trạng thái ra đúng `ui-badge--success\|warning\|danger\|info\|neutral`; **axe 2 theme ⇒ lượt 2** | Vitest tĩnh + render | 🟡 |
| **BR-10** (`product/item`) | `BR-03` static (`q,status,page`, `pageSize=20`, endpoint); `ProductListTable.tsx:193-194` `pageSizeOptions`; **3 trạng thái + axe 0 ⇒ lượt 2 (qa-2) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-11** (`report/revenue`) | `BR-03` static (2 endpoint, 4 tham số); `BR-12` call site; `RevenueStats.tsx:42-45` **4 `StatCard size="md"`**; **3 trạng thái + axe 0 ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-12** (`ExportCsvButton` adapter CSV) | `BR-12` **2 ca**: `export function ExportCsvButton` + props `{fileName,headers,rows,label}` + `buildCsv(headers, rows)`; call site `csvFileName("doanh-thu", ky)` + `<RevenueExport`; `buildCsv` thật bắt đầu `﻿`, có `;` và `\r\n` | Vitest tĩnh + hàm thật | ✅ |
| **BR-13** (`Chart` token, SVG thuần) | `BR-02/BR-13/BR-23` ca tone: 7 tone → đúng token trong `Chart.css`; `Chart.tsx` `yFromZero = true`; `chart-types.ts` `720×220`; 0 hex/rgb; 0 `"use client"` | Vitest tĩnh | ✅ |
| **BR-14** (A-17 + nguồn `id` `D-382`) | `BR-14/BR-15` **1 ca**: `Chart.tsx` dùng `resolveChartId(id, dataTestId)`, `aria-describedby={summaryId}`, `<details>` + `<ChartTable>`; `chart-types.ts` đúng thứ tự `id → data-testid → "chart"`; ca cụ thể `chart-summary/x-summary/doanhThu-summary` có ở `packages/ui/src/patterns/Chart/Chart.test.tsx` (không lặp). **axe duplicate-id ⇒ lượt 2** | Vitest tĩnh + gói UI | 🟡 |
| **BR-15** (`Chart` 3 trạng thái) | `BR-14/BR-15` **1 ca**: nhánh `data.length === 0` dùng `labels.empty`, **không** `role="alert"`; nhánh `loading` có `aria-busy="true"`; ca empty/loading cụ thể đã có ở `Chart.test.tsx`. **Story/axe ⇒ lượt 2** | Vitest tĩnh + gói UI | 🟡 |
| **BR-16** (`PrintPreview`/`PrintTemplate`) | `BR-03` static 2 route in; `BR-18` static khe; route bill `width="receipt"`, kho `width="a4"`, `data-testid="print-bill/bill-print"`. **Đủ khối + so ảnh + axe 0 ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-17** (in không phụ thuộc JS) | `BR-17` **1 ca**: 3 thư mục pattern sau bỏ comment **0** `useEffect/window./document./canvas`, 0 `"use client"`. **Playwright `javaScriptEnabled:false` 2 route in ⇒ lượt 2 (qa-2) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-18** (Barcode/QR chờ `D-xx`) | `BR-18` **1 ca**: `PrintTemplate` có `barcodeSlot?: ReactNode`/`qrSlot?: ReactNode`; 2 route in **không** truyền slot; 2 `package.json` 0 `bwip\|qrcode\|qr-code` | Vitest tĩnh | ✅ |
| **BR-19** (`/login`) | `BR-19` **2 ca**: `"use server"` + `async function login` + 2 `redirect` (`missing`, `invalid&next=`) + `action={login}` + 0 hex; form giữ `type=email/password`, `autoComplete`, `required`, `defaultValue="admin@abp.io"`, render `error="missing"` ra `role="alert"`. **axe sáng ⇒ lượt 2** | Vitest tĩnh + render | 🟡 |
| **BR-20** (`/{business}` trang chủ) | `BR-24` **4 ca hành vi** (sentinel/empty/0) + `DashboardStats` `size="lg"` static; **3 trạng thái + ảnh `03`/`en-03` + axe 0 ⇒ lượt 2 (qa-2) đo** | Vitest hành vi + lượt 2 | 🟡 |
| **BR-21** (mẫu trang `Templates/Dashboard`/`BaoCao`) | 2 tệp story tồn tại với 4 export mỗi tệp (`Default/Loading/Empty/Error`); 13 story đã đăng ký harness §7.2. **`build-storybook` + axe 2 theme + ảnh ⇒ lượt 2 (qa-2) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-22** (i18n) | `BR-22` **2 ca**: `vi` = `en` (**1481 = 1481**), 6 namespace, khoá ASCII; 0 chuỗi Việt ngoài comment **trừ 2 fallback cũ** `"không gọi được API"` (`order/manage/page.tsx:140`, `[id]/page.tsx:67`, có từ N5/N6). `check:i18n` exit 0. **Nợ BR-22 ghi §5 (chủ `fe`)** | Vitest + script | 🟡 |
| **BR-23** (token + AA) | `BR-02/BR-13/BR-23` **4 ca**: 12 tệp 0 hex/rgb; pattern/CSS 0 hex/rgb; `Chart` chỉ token. **`contrast` + axe 2 theme = 0 serious/critical ⇒ lượt 2 (qa-2/a11y) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-24** (3 trạng thái; `null` vs `0`) | `BR-24/D-381` **4 ca hành vi** gọi thẳng RSC `DashboardPage`: `kpi=null ⇒ ErrorState` (không `DashboardStats`); `doanhThu7Ngay=null ⇒ ErrorState`; empty (`ngayTongHopMoiNhat=null`) ⇒ **không** `ErrorState`, 4 KPI `common.notAvailable`; `0` hợp lệ ⇒ cả 4 KPI `"0"` (không `—`). **axe 0 ⇒ lượt 2** | Vitest hành vi | 🟡 |
| **BR-25** (bàn phím & focus) | Static: `OrderActions` `aria-expanded`/`aria-controls`; `Chart` `<details>` + `ChartTable`; SVG không `tabIndex` (ca có ở `Chart.test.tsx`). **Ma trận phím Vitest + axe ⇒ lượt 2 (qa-2/a11y) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-26** (màn hẹp 1024) | **Playwright 1280/1024 + đo `scrollWidth <= clientWidth` ⇒ lượt 2 (qa-2) đo** | lượt 2 | 🟡 |
| **BR-27** (ngân sách bundle `D-361`) | Manifest 0 đổi (BR-02). **`pnpm build` + `kiem-ngan-sach-bundle.ps1` ⇒ lượt 2; lưu ý `D-335` EPERM `.next/standalone` trên Windows** | lượt 2 | 🟡 |
| **BR-28** (10 ảnh route + 13 story) | 13 story §7.2 baseline ở `f9dd42e`, lượt này 0 đổi. Rebaseline **10/10** PNG route §7.1; clean ×2 **59/59 · 59/59**; `git status` đúng 10 PNG M, 0 `story-*`; 0 px `#5/#8/#9/#20` khớp baseline HEAD sau vá cascade `f36b147` | test-only + visual | ✅ |
| **BR-29** (0 đổi nghiệp vụ/API) | `BR-29` **1 ca**: `schema.d.ts` còn `pageSize?: number`; orders giữ `pageSize: PAGE_SIZE`/`pageSize={PAGE_SIZE}`; `git status --porcelain packages/api-client/src/schema.d.ts` = 0; Vitest **86 → 121** (không giảm). **E2E 8/8 ⇒ lượt 2** | Vitest + git | 🟡 |
| **BR-30** (reduced motion & a11y phụ) | Static: `Chart`/`Sparkline` 0 animation trong mã; SVG không `tabIndex`. **Playwright `prefers-reduced-motion` + axe story/2 route in ⇒ lượt 2 (qa-2/a11y) đo** | Vitest tĩnh + lượt 2 | 🟡 |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau (đo `N169`, lượt 2b-1) | Ghi chú |
|---|---|---|---|
| Domain / Application / API `200·401·403` | 0 | 0 | không áp dụng (UI thuần, 0 endpoint mới) |
| **Vitest admin-web** | **86** (8 tệp) | **121/121** (9 tệp), exit 0 | +35 ca `test/ui49-chuyen-dot-2.test.ts` |
| **Vitest `packages/ui`** | — | **867/867** (99 tệp), exit 0 | đo lại `N169` sau hồi quy cascade `f36b147` |
| **E2E Playwright** (8 luồng) | 8/8 (N168) | **8/8, exit 0** | `pwsh -File tools/e2e.ps1`; `06-doi-trang-thai-don` flaky 1 lần, chạy lại xanh |
| **Visual route** (bộ 26 + story) | 54/54 (UI-41) | **59/59 · 59/59** (clean ×2) | 10 route §7.1 + 13 story §7.2; 0 px ngoài danh sách |
| **Axe** (27 route) | — | **27/27 route quét**, 0 bỏ qua | tổng `critical 1 · serious 13 · moderate 4 · minor 5` (1 critical ở `12-pos-bill`, ngoài WP-49) |
| **Màn hẹp** (BR-26) | — | **4/4 @1024** (12/12 cả 1280/1024/768) | `scrollWidth == clientWidth` (và `bodyScrollWidth`) |

## 3. Cổng (đo phiên này, `N169`, 02/12/2026)

```bash
pnpm --filter @ecommerce/admin-web test                 # exit 0 · 121/121 (9 tệp)  [trước: 86/86]
pnpm --filter @ecommerce/admin-web run check:i18n       # exit 0 · vi 1481 = en 1481 · 6 namespace
pnpm --filter @ecommerce/admin-web typecheck            # exit 0
pnpm --filter @ecommerce/admin-web lint                 # exit 0 · 0 error · 5 warning có sẵn (ngoài phạm vi)
git diff --stat origin/tich-hop/ui...HEAD -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml packages/api-client/src/schema.d.ts  # rỗng
git status --porcelain packages/api-client/src/schema.d.ts                                                                    # rỗng
git status --porcelain -- apps/admin-web/test apps/admin-web/e2e/visual/specs-story/patterns.spec.ts docs/tests              # đúng 3 tệp QA (1 M harness + 1 ?? test + 1 ?? testplan)
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-49-testplan.md -Srs docs/ui/09-chuyen-dot-2.md  # exit 1 — nợ D-334 (heading "## §1."), ORCH kiểm tay 30/30
```

### 3.1 Lượt 2b-1 — `N169`, sau khi vá hồi quy cascade `f36b147` (02/12/2026)

```bash
pnpm --filter @ecommerce/admin-web build     # exit 1 — EPERM .next/standalone (D-335, Windows); compile + ghi .next xong
                                              #   BUILD_ID = -7M_3vypFwIsfg4Ptnvud (18:36 02/12); CSS chứa .ui-app-shell .ui-filterbar{padding:0}
pwsh -File tools/e2e.ps1                      # exit 0 · 8/8 (lần 1: 06-doi-trang-thai-don flaky; lần 2 xanh)
# rebaseline đúng 10 ảnh §7.1 tại trạng thái DB sau E2E:
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots -g "#(2|3|4|6|7|11|15|19) |en · E[12]"   # 10/10
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts   # clean1 59/59 (exit 0)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts   # clean2 59/59 (exit 0)
pnpm --filter @ecommerce/admin-web test        # exit 0 · 121/121
pnpm --filter @ecommerce/ui test               # exit 0 · 867/867
git status --porcelain apps/admin-web/e2e/visual/__screenshots__/   # đúng 10 PNG M, 0 story-*
```

## Negative control

> **Kế hoạch** cho `qa-2` (lượt 1 **chưa chạy** — không bịa `exit`). Công cụ: `tools/agents/negative-control.ps1`
> trên tệp nguồn **đã commit**; test đích `pnpm --filter @ecommerce/admin-web test` (cho NC-1/NC-2) hoặc
> `pnpm --filter @ecommerce/ui test` (NC-3). Mỗi dòng phải **đỏ** khi đột biến, **xanh** sau khôi phục, và
> `git diff` xác nhận tệp về nguyên trạng.

| Ngày | Mã | Tệp:dòng (dự kiến) | Đột biến (thật) | Lệnh test | Bằng chứng |
|---|---|---|---|---|---|
| lượt 2 | NC-UI49-1 | `apps/admin-web/app/[business]/page.tsx:73` | Đổi `if (kpi === null \|\| doanhThu7Ngay === null)` → `if (false)` (bỏ sentinel lỗi, D-381/BR-24) | `pnpm --filter @ecommerce/admin-web test` | **lượt 2 (qa-2) chạy đo** — kỳ vọng đỏ rồi xanh |
| lượt 2 | NC-UI49-2 | `apps/admin-web/components/order/OrderStatusBadge.tsx` | Đổi `success: "success"` → `"danger"` trong `BADGE_TONE` (BR-09) | `pnpm --filter @ecommerce/admin-web test` | **lượt 2 (qa-2) chạy đo** — kỳ vọng đỏ rồi xanh |
| lượt 2 | NC-UI49-3 | `packages/ui/src/patterns/Chart/chart-types.ts:45-49` | Đảo thứ tự phân giải `id` ↔ `data-testid` trong `resolveChartId` (D-382/BR-14) | `pnpm --filter @ecommerce/ui test` | **lượt 2 (qa-2) chạy đo** — kỳ vọng đỏ rồi xanh |

## 4. Ảnh (BR-28 · §7)

- **10 ảnh route được phép đổi** (§7.1), **0 ảnh cũ khác**:
  `02-login.png`, `en-02-login.png`, `03-dashboard.png`, `en-03-dashboard.png`, `04-product-item.png`,
  `06-order-manage.png`, `07-order-detail.png`, `11-inventory-bill-print.png`, `15-print-bill.png`,
  `19-report-revenue.png`.
- **0 px:** `05-product-inventory.png`, `20-report-inventory.png` + 17 ảnh route còn lại (`08`–`10`, `12`–`14`,
  `16`–`18`, `21`–`28`); không thêm `en-*` khác (`D-344`).
- **13 ảnh story MỚI** (§7.2) — baseline đã sinh ở commit `f9dd42e`, lượt này **0 đổi**:
  - `patterns-chart--bar|line|ratio|sparkline|empty` → `story-pat-patterns-chart-*.png`
  - `templates-dashboard--default|loading|empty|error` → `story-pat-templates-dashboard-*.png`
  - `templates-baocao--default|loading|empty|error` → `story-pat-templates-baocao-*.png`
- **0 ảnh story cũ đổi**, đặc biệt `story-pat-patterns-statcard-sparkline.png` (Q5/`D-380`),
  `story-pat-patterns-datatable-*`, `story-pat-patterns-pagination-*`, `story-pat-patterns-exportbutton-default`.
- **Đo `N169` (lượt 2b-1):** rebaseline 10/10 `--update-snapshots`; clean ×2 **59/59 · 59/59** (exit 0).
  `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` = **đúng 10 PNG M**, **0 `story-*`**:
  `02-login.png`, `en-02-login.png`, `03-dashboard.png`, `en-03-dashboard.png`, `04-product-item.png`,
  `06-order-manage.png`, `07-order-detail.png`, `11-inventory-bill-print.png`, `15-print-bill.png`,
  `19-report-revenue.png`.
- **Không thêm mask mới.** Ảnh 0 px (`05-product-inventory`, `08-inventory-bill`,
  `09-inventory-bill-new`, `20-report-inventory`) **khớp baseline HEAD đã commit** (không sinh M cho chúng).
- **Hồi quy cascade đã vá ở `f36b147` (không phải đổi hình):** `.ui-filterbar` và `.ui-card--flush`
  cùng specificity, thắng nhau theo **thứ tự chunk CSS**; UI-49 thêm CSS mới làm đảo thứ tự ⇒ 3 route
  `FilterBar` (0 px) bị bật padding 12 px. `f36b147` thêm `.ui-app-shell .ui-filterbar{padding:0}` (0,2,0)
  + scope `.ui-editable-grid`, ổn định theo ngữ cảnh shell. Vì vậy 0 px trở lại đúng baseline.
- **Chuẩn hoá harness (không che nội dung)** trong `apps/admin-web/e2e/visual/support/manhinh.ts`
  (`D-338` mở rộng): (a) `.ui-page-tabs__list:has(> li:nth-child(14)) .ui-count-badge` cố định
  `min-width:2.5rem` cho **#6** (bộ đếm 14 tab tăng mỗi lượt ⇒ nhãn dịch); (b) bảng in **7 cột** (#11)
  `th:first-child{width:40px}` + `th:nth-child(2){width:100%}` để cột số/tổng không phụ thuộc text SKU
  trong `tbody` đã mask. Cả hai **không mask** hàng tab/nội dung; đã rebaseline #6/#11 tương ứng.

## 5. Chưa phủ / nợ (không tự sửa — chuyển ORCH)

1. **`D-334` (nợ đã biết) — checker không đọc `## §1.` của SRS.** `check-agent-artifact.ps1 -Kind testplan`
   **exit 1** (`SRS khong co BR o §1`), đồng thời mục Negative control lượt 1 chưa có `exit` thật (đúng
   chỉ đạo: chưa chạy thì không bịa). Testplan phủ **30/30**; **ORCH kiểm tay**; chủ sửa regex checker: người.
2. **BR-22 — 2 chuỗi Việt còn lại ngoài i18n (pre-existing, chủ `fe`):**
   `apps/admin-web/app/[business]/order/manage/page.tsx:140` và `.../[id]/page.tsx:67` dùng fallback
   `"không gọi được API"` (xuất hiện từ N5/N6, **không** do `U49-2`). Câu này vào `ErrorState.description/code`
   nên người dùng thấy. QA **không** sửa mã sản phẩm; test cho phép đúng 2 literal này và ghi 🟡 BR-22.
   Đề nghị `fe` chuyển sang khoá `common.*` ở vòng vá sau.
3. **A11y tương phản chưa đo trên nền đặc:** §3.13 còn `--warning-on-soft`/`--info-on-soft` ghi "🔶 chưa đo;
   `a11y` đo `U49-4`". Không tự hạ chuẩn; chuyển `a11y`/`qa-2`.
4. **BR-25/26/27/28/30 hoãn lượt 2:** ma trận phím, màn hẹp 1024, bundle `D-361`, rebaseline ảnh, reduced
   motion/axe — cần Playwright/build thật.
5. **`D-335` (kế thừa `UI-48`):** `pnpm build` trên Windows có thể dừng ở `EPERM .next/standalone`; nếu vậy
   BR-27 đo ở CI Linux fail-closed, **không** tắt `standalone`.
6. **Story harness lượt 1 mới đăng ký, chưa chạy:** `qa-2` phải xác nhận 13 id có trong
   `packages/ui/storybook-static/index.json` và `goc` render thật trước khi so ảnh; slug phải khớp
   `story-pat-*` §7.2.
7. **`D-376` / `D-381` / `D-382` / `D-383`** là TẠM CHỐT đã ghim ở §1.5 — testplan chỉ chứng minh hành vi,
   không mở lại quyết định.
8. **`05-in.spec.ts` sửa test-only `đ`→`₫`** (E2E luồng ⑤): U49-3 `PrintTemplate` in ký hiệu chuẩn VND `₫`
   cho tổng; `docs/ui/09` §5.3 ghi *"Tiền tổng `1.470.000 ₫` — `₫` chỉ ở tổng"*. Test vẫn khẳng định **đúng
   số tiền từ chứng từ** (`soVn(hoaDon.total) ₫`), không nới ngưỡng/nội dung.
9. **Nợ flaky E2E `06-doi-trang-thai-don`:** 2/3 lần đầu đỏ ở bước chờ nhãn `Chờ/Đang xác nhận` sau
   `router.refresh()` (toast "Đã chuyển…" đã hiện nhưng badge server-render chưa cập nhật trong 15 s);
   chạy lại xanh. Chuyển `fe`/`rev` xem cơ chế refresh; QA không sửa mã sản phẩm.
10. **Nợ DB tất định `D-361`/`D-370` (chưa mở lại):** ảnh phụ thuộc dữ liệu (badge đếm, bảng auto-layout)
    đã được chuẩn hoá **hẹp** theo recipe `D-338`/`D-364`/`D-370` như §4; khi có DB tất định
    (`U42-4`/`U51-4`) gỡ các rule chuẩn hoá. Không mask toàn cục, không đổi ngưỡng.

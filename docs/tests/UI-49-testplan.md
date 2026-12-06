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

- **Tổng BR: 30** · có ≥ 1 bằng chứng trong testplan: **30** · ✅ đo đạt trực tiếp: **10** · 🟡 còn điểm chờ
  hoặc nợ có chủ: **20** (sau lượt 2b-2: BR-17 và BR-30 chuyển ✅; BR-25/BR-27 giữ 🟡 vì chưa có ca phím /
  chưa đo được bundle trên Windows).
- **Lưu ý `D-334`:** SRS dùng heading `## §1.` nên `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/09-chuyen-dot-2.md`
  **không đọc được** §1 và báo `SRS khong co BR o §1` ⇒ **exit 1** dù testplan phủ đủ. **ORCH kiểm tay 30/30**;
  QA **không** sửa SRS/checker.
- **Lưu ý negative control:** bảng ở mục **Negative control** mới là **kế hoạch**; bằng chứng `exit` chỉ được
  điền sau khi `qa-2` chạy thật. Lượt 1 **không** bịa số.

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** (đúng 8 route + 4 component + 12 wrapper + 5 loading; 0 route xoá) | `test/ui49-chuyen-dot-2.test.ts` nhóm `BR-01` **3 ca** (8 route · 4 component · 12 wrapper + 5 `loading.tsx`); `git diff --diff-filter=DR origin/tich-hop/ui...HEAD -- apps/admin-web/app` = 0 | Vitest tĩnh + git | ✅ |
| **BR-02** (ranh giới tầng; 0 gói) | `BR-02/BR-13/BR-23` **4 ca** (12 tệp 0 hex/rgb; pattern/CSS 0 hex/rgb; 0 import `recharts\|chart.js\|echarts\|d3-\|bwip\|qrcode` trong `packages/ui/src` + 2 `package.json`). **Lệnh BR-02 đã amend (`D-384`, SRS §1.4) — đo `N169`:** `git diff --name-only origin/tich-hop/ui...HEAD -- packages/ui \| grep -vE <5 thư mục + showcase/stories/index + 6 tệp ngoại lệ>` → **rỗng (0 tệp ngoài danh sách)**; 26 tệp `packages/ui` đổi gồm đúng **6 tệp ngoại lệ `D-384`** (`StatCard.tsx`+`StatCard.test.tsx`, `FilterBar.css`, `EditableGrid.css`, `templates/{Dashboard,BaoCao}.test.tsx`). `git diff --exit-code ... -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml packages/api-client/src/schema.d.ts` = **0** (exit 0); `rg` import thư viện chart/barcode = **0** | Vitest + git | ✅ |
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
| **BR-17** (in không phụ thuộc JS) | `BR-17` **1 ca tĩnh**: 3 thư mục pattern sau bỏ comment **0** `useEffect/window./document./canvas`, 0 `"use client"`. **`06-br17-br30.spec.ts` 2 ca Playwright `javaScriptEnabled:false`**: `print/bill/[id]` + `inventory/bill/print?ids=` — HTML server-render chứa **số chứng từ + tổng tiền + dòng hàng** (kiểm `toBeAttached` + `page.content()`); nút In render nhưng không cần chạy. Visual suite **62/62, exit 0**. ⚠️ Xem §5 mục 11: `[business]/loading.tsx` khiến lần tải đầu không-JS hiện skeleton dù nội dung đã có trong HTML | Vitest tĩnh + Playwright no-JS | ✅ |
| **BR-18** (Barcode/QR chờ `D-xx`) | `BR-18` **1 ca**: `PrintTemplate` có `barcodeSlot?: ReactNode`/`qrSlot?: ReactNode`; 2 route in **không** truyền slot; 2 `package.json` 0 `bwip\|qrcode\|qr-code` | Vitest tĩnh | ✅ |
| **BR-19** (`/login`) | `BR-19` **2 ca**: `"use server"` + `async function login` + 2 `redirect` (`missing`, `invalid&next=`) + `action={login}` + 0 hex; form giữ `type=email/password`, `autoComplete`, `required`, `defaultValue="admin@abp.io"`, render `error="missing"` ra `role="alert"`. **axe sáng ⇒ lượt 2** | Vitest tĩnh + render | 🟡 |
| **BR-20** (`/{business}` trang chủ) | `BR-24` **4 ca hành vi** (sentinel/empty/0) + `DashboardStats` `size="lg"` static; **3 trạng thái + ảnh `03`/`en-03` + axe 0 ⇒ lượt 2 (qa-2) đo** | Vitest hành vi + lượt 2 | 🟡 |
| **BR-21** (mẫu trang `Templates/Dashboard`/`BaoCao`) | 2 tệp story tồn tại với 4 export mỗi tệp (`Default/Loading/Empty/Error`); 13 story đã đăng ký harness §7.2. **`build-storybook` + axe 2 theme + ảnh ⇒ lượt 2 (qa-2) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-22** (i18n) | `BR-22` **2 ca**: `vi` = `en` (**1481 = 1481**), 6 namespace, khoá ASCII; 0 chuỗi Việt ngoài comment **trừ 2 fallback cũ** `"không gọi được API"` (`order/manage/page.tsx:140`, `[id]/page.tsx:67`, có từ N5/N6). `check:i18n` exit 0. **Nợ BR-22 ghi §5 (chủ `fe`)** | Vitest + script | 🟡 |
| **BR-23** (token + AA) | `BR-02/BR-13/BR-23` **4 ca**: 12 tệp 0 hex/rgb; pattern/CSS 0 hex/rgb; `Chart` chỉ token. **`contrast` + axe 2 theme = 0 serious/critical ⇒ lượt 2 (qa-2/a11y) đo** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-24** (3 trạng thái; `null` vs `0`) | `BR-24/D-381` **4 ca hành vi** gọi thẳng RSC `DashboardPage`: `kpi=null ⇒ ErrorState` (không `DashboardStats`); `doanhThu7Ngay=null ⇒ ErrorState`; empty (`ngayTongHopMoiNhat=null`) ⇒ **không** `ErrorState`, 4 KPI `common.notAvailable`; `0` hợp lệ ⇒ cả 4 KPI `"0"` (không `—`). **axe 0 ⇒ lượt 2** | Vitest hành vi | 🟡 |
| **BR-25** (bàn phím & focus) | Static: `OrderActions` `aria-expanded`/`aria-controls`; `Chart` `<details>` + `ChartTable`; SVG không `tabIndex` (ca có ở `Chart.test.tsx`). **Chưa có ma trận phím Playwright** (không thêm ca bàn phím ở lượt 2b-2) ⇒ giữ 🟡, chủ `a11y`/lượt sau | Vitest tĩnh | 🟡 |
| **BR-26** (màn hẹp 1024) | **Playwright 1280/1024 + đo `scrollWidth <= clientWidth` ⇒ lượt 2 (qa-2) đo** | lượt 2 | 🟡 |
| **BR-27** (ngân sách bundle `D-361`) | Manifest 0 đổi (BR-02). Đo `N169` (2b-2): `pwsh -File tools/kiem-ngan-sach-bundle.ps1` → **exit 0** nhưng trên Windows script in **`BO QUA DO (Windows, D-335 EPERM .next/standalone)`** — **không có số đo**. `.next` hiện có `BUILD_ID=-7M_3vypFwIsfg4Ptnvud`; đo thật fail-closed ở **CI Linux** (`D-361 (5)`). **Không bịa số** ⇒ giữ 🟡, chủ `ops`/CI | script (Windows skip) | 🟡 |
| **BR-28** (10 ảnh route + 13 story) | 13 story §7.2 baseline ở `f9dd42e`, lượt này 0 đổi. Rebaseline **10/10** PNG route §7.1 ở 2b-1; clean ×2 **59/59 · 59/59**. Chốt sau `c41904b`: rebaseline `-g` **10/10** nhưng **0 PNG M** (A-02 dưới ngưỡng 0.001), clean ×2 **62/62 · 62/62**, story **378/378**; `git status __screenshots__/` rỗng, 0 `story-*`; 0 px `#5/#8/#9/#20` khớp baseline HEAD sau vá cascade `f36b147` | test-only + visual | ✅ |
| **BR-29** (0 đổi nghiệp vụ/API) | `BR-29` **1 ca**: `schema.d.ts` còn `pageSize?: number`; orders giữ `pageSize: PAGE_SIZE`/`pageSize={PAGE_SIZE}`; `git status --porcelain packages/api-client/src/schema.d.ts` = 0; Vitest **86 → 121** (không giảm). **E2E 8/8 ⇒ lượt 2** | Vitest + git | 🟡 |
| **BR-30** (reduced motion & a11y phụ) | Static: `Chart`/`Sparkline` 0 animation trong mã; SVG không `tabIndex`. **`06-br17-br30.spec.ts` 1 ca Playwright**: `emulateMedia({ reducedMotion: "reduce" })` trên `/report/revenue` ⇒ `matchMedia` = true, `.ui-chart` + SVG con có `animation-name: none`, `transition-duration` ≤ 0.01ms (đo thật `1e-05s` do luật toàn cục `tokens.css`). Visual **62/62, exit 0** | Playwright reduced-motion | ✅ |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau (đo `N169`, lượt 2b-1 + 2b-2 + chốt sau `c41904b`) | Ghi chú |
|---|---|---|---|
| Domain / Application / API `200·401·403` | 0 | 0 | không áp dụng (UI thuần, 0 endpoint mới) |
| **Vitest admin-web** | **86** (8 tệp) | **121/121** (9 tệp), exit 0 | +35 ca `test/ui49-chuyen-dot-2.test.ts` |
| **Vitest `packages/ui`** | — | **867/867** (99 tệp), exit 0 | đo lại `N169` sau hồi quy cascade `f36b147` |
| **E2E Playwright** (8 luồng) | 8/8 (N168) | **8/8, exit 0** | chốt sau `c41904b` (build `mBvJd5mBME7y-6YKUz-WL`); không cần retry flaky |
| **Visual route** (bộ đầy đủ) | **59/59** (2b-1) | **62/62 · 62/62** (clean ×2, exit 0) | 59 ca cũ + 2 no-JS + 1 reduced-motion; **0 failed**, không `--update` |
| **Story visual + axe** (bộ đầy đủ) | — | **378/378, exit 0** | `playwright.story.config.ts`, không `--update`; 13 story §7.2 serious/critical **0** |
| **Playwright no-JS** (BR-17) | — | **2/2, exit 0** | `06-br17-br30.spec.ts` · `javaScriptEnabled:false` · 2 route in |
| **Playwright reduced-motion** (BR-30) | — | **1/1, exit 0** | `/report/revenue` · `.ui-chart` + SVG con |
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

### 3.2 Lượt 2b-2 — `N169`, BR-17/BR-27/BR-30 + negative control (02/12/2026)

```bash
# BR-17 + BR-30 — spec mới trong bộ visual chung (không --update, không so ảnh)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts -g "BR-17|BR-30"   # 4 passed (gồm 05-hep trùng tên), exit 0
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts                    # 62 passed, 0 failed, exit 0  [2b-1: 59/59]
git status --porcelain apps/admin-web/e2e/visual/__screenshots__/   # rỗng — lượt này KHÔNG đụng ảnh

# BR-27 — ngân sách bundle (D-361/D-335)
pwsh -File tools/kiem-ngan-sach-bundle.ps1          # exit 0 · Windows in "BO QUA DO (D-335 EPERM .next/standalone)" ⇒ KHÔNG có số đo; đo thật ở CI Linux
cat apps/admin-web/.next/BUILD_ID                   # -7M_3vypFwIsfg4Ptnvud (build hiện có, không build lại)

# Negative control thật (3 ca, test đích admin-web vitest)
pwsh -File tools/agents/negative-control.ps1 -File "apps/admin-web/app/[business]/page.tsx" -Find "if (kpi === null || doanhThu7Ngay === null) {" -Replace "if (false) {" -TestCommand "pnpm --filter @ecommerce/admin-web test" -Testplan docs/tests/UI-49-testplan.md -Id NC-UI49-1   # exit 0 (đỏ→xanh)
pwsh -File tools/agents/negative-control.ps1 -File "apps/admin-web/components/order/OrderStatusBadge.tsx" -Find 'success: "success"' -Replace 'success: "danger"' -TestCommand "pnpm --filter @ecommerce/admin-web test" -Testplan docs/tests/UI-49-testplan.md -Id NC-UI49-2   # exit 0 (đỏ→xanh)
pwsh -File tools/agents/negative-control.ps1 -File "apps/admin-web/lib/report.ts" -Find 'return `\uFEFF${lines.join("\r\n")}\r\n`;' -Replace 'return `${lines.join("\r\n")}\r\n`;' -TestCommand "pnpm --filter @ecommerce/admin-web test" -Testplan docs/tests/UI-49-testplan.md -Id NC-UI49-3   # exit 0 (đỏ→xanh)
git status --porcelain -- apps/admin-web/app apps/admin-web/components apps/admin-web/lib packages/ui/src   # rỗng — mã sản phẩm nguyên trạng
```

> 📌 **BR-17 — ghi nhận trung thực:** với JS tắt, nội dung in **có trong HTML server** (khẳng định
> `toBeAttached` + `page.content()` chứa số chứng từ, tổng tiền, dòng hàng). Tuy nhiên lần tải đầu hiển thị
> skeleton của `app/[business]/loading.tsx` (Next chỉ thay bằng nội dung qua inline script) — trái câu
> "không skeleton trước khi in" của §3.12. Nội dung in **không** phụ thuộc JS, nhưng trải nghiệm no-JS cần
> `fe`/`rev` xem (nợ §5 mục 11); QA **không** sửa mã sản phẩm.

### 3.3 Chốt sau vá a11y P1 `c41904b` — `N169` (02/12/2026)

```bash
pnpm --filter @ecommerce/admin-web build     # exit 1 — EPERM .next/standalone (D-335, Windows); compile + static gen xong
                                              #   BUILD_ID = mBvJd5mBME7y-6YKUz-WL (sau c41904b)
pwsh -File tools/e2e.ps1                      # exit 0 · 8/8 (1.0m), KHÔNG cần retry flaky
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots -g "#(2|3|4|6|7|11|15|19) |en · E[12]"   # 10/10, exit 0
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts   # clean1 62/62 (exit 0)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts   # clean2 62/62 (exit 0)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts    # 378/378 (exit 0, 20.1m, không --update)
git status --porcelain apps/admin-web/e2e/visual/__screenshots__/   # rỗng — 0 PNG M, 0 story-*
```

- **Axe story sau vá A-01 (`c41904b`):** `axe-story-patterns-summary.json` (`taoLuc 2026-12-02T13:40Z`, 118 lượt
  = 59 story × 2 theme) — tổng `critical 0 · serious 0 · moderate 230` (moderate chỉ là rule **harness**
  `landmark-one-main`/`page-has-heading-one`/`region` của iframe Storybook). **13 story §7.2 × 2 theme = 26 lượt:
  serious/critical = 0**, đặc biệt `templates-dashboard--default|loading` trước là 4 serious nay **0/0**;
  `duplicate-id = 0` trên cả 118 lượt.
- **Rebaseline 10 ảnh §7.1:** chạy `--update-snapshots` 10/10 nhưng **0 PNG đổi** — sai lệch màu A-02
  (`--text-muted` → `--text-muted-strong` ở 2 dòng header `order/manage/[id]`) nằm **dưới** ngưỡng
  `maxDiffPixelRatio 0.001`, nên Playwright không ghi lại ảnh. `git status __screenshots__/` = **rỗng**
  (0 ảnh ngoài danh sách, 0 `story-*`). Không bịa danh sách 10 PNG "M".

## Negative control

> **Đã chạy thật** bằng `tools/agents/negative-control.ps1` trên 3 tệp nguồn **đã commit** (kiểm
> `git status --porcelain <tệp>` = rỗng trước mỗi lần). Test đích `pnpm --filter @ecommerce/admin-web test`
> cho cả 3 ca; mỗi ca **đỏ** khi đột biến → khôi phục **xanh** → script kiểm lại `git status` và ghi dòng
> bằng chứng dưới đây. Sau cả 3 lần, `git status --porcelain` xác nhận **0 tệp mã sản phẩm bị đổi**.
>
> 📌 **NC-UI49-3 — vị trí BOM:** BOM U+FEFF nằm trong `buildCsv` ở `apps/admin-web/lib/report.ts:89`
> (không phải `ExportCsvButton.tsx` — tệp đó chỉ gọi `buildCsv(headers, rows)`). Đột biến nhắm đúng nơi BOM
> được sinh; ca BR-12 `buildCsv bắt đầu BOM` đỏ như kỳ vọng.

| Ngày | Mã | Tệp:dòng | Đột biến (thật) | Lệnh test | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-02 | NC-UI49-1 | apps/admin-web/app/[business]/page.tsx:73 | Bo sentinel D-381 (kpi/doanhThu null) thanh if (false) - BR-24 phai do | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-02 | NC-UI49-2 | apps/admin-web/components/order/OrderStatusBadge.tsx:10 | Doi tone success -> danger trong BADGE_TONE - BR-09 phai do | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-02 | NC-UI49-3 | apps/admin-web/lib/report.ts:89 | Bo BOM uFEFF khoi buildCsv - BR-12 phai do | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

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
- **Mask dữ liệu `#15`/`#19` (`D-385`, `U49-5`)** — recipe mask HẸP `09` §7.4, cùng tiền lệ
  `D-338`/`D-364`/`D-370` (chỉ che **giá trị biến động**, không che bố cục/nhãn):
  - `#15 print/bill/[id]` (`e2e/visual/specs/02-dong.spec.ts`): mask số hoá đơn (`hoaDon.number`), chuỗi
    `"<mã kho> — <tên kho>"` (mang `runId`), và **giá trị Meta item ĐẦU** (giờ in) bằng
    `page.locator(".ui-print-template__meta .ui-print-template__meta-value").first()`; kèm `addStyleTag`
    `white-space:nowrap;overflow:hidden;text-overflow:ellipsis` trên `.ui-print-template__meta-value` để
    chiều cao `PrintMeta` tất định (giờ in/fixture mới mỗi lượt làm `Meta` wrap đổi chiều cao ⇒ 18 932 px).
    Locator thật: `packages/ui/src/patterns/PrintTemplate/PrintTemplate.tsx:114-121`.
  - `#19 report/revenue` (`e2e/visual/specs/01-tinh.spec.ts`): thêm `main .ui-stat-card__value` (4 KPI) và
    `#report-revenue-chart-summary` (câu tổng hợp do `money()` sinh). Locator thật:
    `packages/ui/src/patterns/StatCard/StatCard.tsx:215` (`span.ui-stat-card__value`),
    `packages/ui/src/patterns/Chart/Chart.tsx:63,135` (`<p id="{id}-summary">`, route truyền
    `id="report-revenue-chart"`).
  - **2 PNG rebaseline (đúng):** `15-print-bill.png`, `19-report-revenue.png`; `git status --porcelain
    apps/admin-web/e2e/visual/__screenshots__/` = **đúng 2 PNG M**, **0 `story-*`**, **0 ảnh ngoài danh sách**.
  - **0 px:** `05-product-inventory.png`, `20-report-inventory.png` + 17 ảnh route còn lại (`08`–`10`, `12`–`14`,
    `16`–`18`, `21`–`28`); không thêm `en-*` khác (`D-344`).
- **Mở rộng `D-386` (`U49-5`, 03/12) — mask nút văn bản GHÉP ngày+tiền + chuẩn hoá bề rộng ô ngày**
  (cùng recipe HẸP `09` §7.4 / `D-338`/`D-364`/`D-370`, **test-only**):
  - `#3 dashboard` (`01-tinh.spec.ts`) + `en-03-dashboard` (`04-i18n.spec.ts` → `maskKpiEn`): dòng mô tả đầu
    trang và câu tổng hợp 7 ngày là **một nút văn bản ghép** ngày+tiền nên `maskChung`/`maskNgay`
    (regex `^\d{2}/\d{2}/\d{4}…$` khớp **nguyên nút**) KHÔNG che. Mask đúng 3 node:
    `main .ui-page-header__description` (`PageHeader.tsx:72`, `businessDay` = "Ngày kinh doanh <b>…</b> ·
    mốc tổng hợp <b>…</b>"), `#dashboard-revenue-chart-summary` (`Chart.tsx:63,135`, `<p id="{id}-summary">`
    câu `2026-11-26..12-02: <tiền> …`), và `.ui-card:has(#dashboard-revenue-chart) > div:first-child > span`
    (span `revenue7dSummary` "tổng … · N chứng từ" trong `Card` chứa chart — `page.tsx:153-160`).
    **Không** mask `h1`/`h2`/nhãn thẻ/`Card`/`main .grid.grid-cols-4`; giữ các mask hiện có.
  - `#19 report/revenue` (`01-tinh.spec.ts`): giữ mask `D-385` (`main .ui-stat-card__value`,
    `#report-revenue-chart-summary`); lệch còn lại là **bề rộng** ô `<input type="date">` — Chrome cho
    width theo **glyph ngày đang hiển thị** (đo 2 giá trị hôm nay: **153 px vs 152 px**) ⇒ hàng lọc lệch
    ~1 px khi sang ngày. Thêm `addStyleTag` HẸP **chỉ trang #19**:
    `main form input[type="date"]{width:153px}` (không mask nhãn/khung, không chạm `support/manhinh.ts`).
  - **Rebaseline ĐÚNG 3 PNG:** `03-dashboard.png`, `en-03-dashboard.png`, `19-report-revenue.png`;
    **giữ nguyên** `15-print-bill.png` (artifact `D-385`, không sinh lại thay đổi). Tổng
    `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` = **đúng 4 PNG M** (2 của `D-385`
    + 2 mới, `19` tái sinh), **0 `story-*`**, 0 ảnh ngoài danh sách; cả 4 đều nằm trong **10 ảnh §7.1**.
  - **Lý do:** baseline **ngày-phụ thuộc** — lỗi harness có sẵn (`maskNgay` regex khớp nguyên nút không phủ
    nút ghép; `input[type=date]` width theo glyph), không phải hồi quy `WP-49`; baseline N169 chụp cùng ngày
    nên chưa lộ. Recipe `09` §7.4 cho phép mask hẹp khi ảnh trôi do dữ liệu.
  - **Bằng chứng px (so HEAD ↔ ảnh mới, ngưỡng >8/255):** `#3` diff **28 778 px**, chỉ **2 px** ngoài vùng
    mask (biên trái span `revenue7dSummary`, x=1229, y=274–275); `en-03` **28 114 px**, **2 px** biên
    (x=1217). Toàn bộ còn lại nằm trong rectangle magenta của mask (desc 276–727×104–123; summary
    293–1402×297–316; span 1230–1402×268–285). `#19`: tái tạo baseline "trước D-386" (bỏ style) ↔ ảnh mới
    = **0 px** hôm nay ⇒ chuẩn hoá chỉ khoá bề rộng, không đổi hình hiện tại.
  - **Đo harness sạch 2 lượt cùng ngày 03/12:** lượt A **62/62** (exit 0, 3.6m, không `--update`) →
    `tools/e2e.ps1` **8/8** (exit 0, 58.1s) → lượt B **62/62** (exit 0, 3.7m). `-DayDu` do ORCH chạy.
- **Hồi quy cascade đã vá ở `f36b147` (không phải đổi hình):** `.ui-filterbar` và `.ui-card--flush`
  cùng specificity, thắng nhau theo **thứ tự chunk CSS**; UI-49 thêm CSS mới làm đảo thứ tự ⇒ 3 route
  `FilterBar` (0 px) bị bật padding 12 px. `f36b147` thêm `.ui-app-shell .ui-filterbar{padding:0}` (0,2,0)
  + scope `.ui-editable-grid`, ổn định theo ngữ cảnh shell. Vì vậy 0 px trở lại đúng baseline.
- **Chuẩn hoá harness (không che nội dung)** trong `apps/admin-web/e2e/visual/support/manhinh.ts`
  (`D-338` mở rộng): (a) `.ui-page-tabs__list:has(> li:nth-child(14)) .ui-count-badge` cố định
  `min-width:2.5rem` cho **#6** (bộ đếm 14 tab tăng mỗi lượt ⇒ nhãn dịch); (b) bảng in **7 cột** (#11)
  `th:first-child{width:40px}` + `th:nth-child(2){width:100%}` để cột số/tổng không phụ thuộc text SKU
  trong `tbody` đã mask. Cả hai **không mask** hàng tab/nội dung; đã rebaseline #6/#11 tương ứng.
- **Vá a11y P1 tại `c41904b` (chốt 2b-3):**
  - **A-01** — `StatCard` **bỏ `aria-label` tự sinh** (tên lấy từ nội dung hiển thị) ⇒
    `templates-dashboard--default|loading` 4 serious → **0** (2 theme); `03-dashboard` route serious → **0**.
  - **A-02** — `order/manage/[id]` 2 dòng `--text-muted` → `--text-muted-strong` (7.06:1) ⇒ `#7` đổi màu nhẹ.
    Lượt 2b-3 chạy rebaseline `-g` đúng 10 ảnh §7.1 → **10/10 exit 0**, nhưng **0 PNG đổi** vì lệch màu nằm
    dưới `maxDiffPixelRatio 0.001`; `git status __screenshots__/` **rỗng** (0 ngoài danh sách, 0 `story-*`).
  - **A-03** (`OrderActions` trigger luôn render + `aria-expanded`) và **A-04** (`/login` bọc `<main>`) P2
    cùng vá tại `c41904b`; không đổi hình.
  - Clean route sau rebaseline: **62/62 · 62/62**; story **378/378** — 13 story §7.2 serious/critical **0**,
    `duplicate-id` **0**.

## 5. Chưa phủ / nợ (không tự sửa — chuyển ORCH)

1. **`D-334` (nợ đã biết) — checker không đọc `## §1.` của SRS.** `check-agent-artifact.ps1 -Kind testplan`
   **exit 1** (`SRS khong co BR o §1`) dù testplan phủ **30/30** và mục Negative control nay đã có **3 dòng
   bằng chứng thật** (exit đỏ→xanh). **ORCH kiểm tay**; chủ sửa regex checker: người. QA không sửa
   SRS/checker.
2. **BR-22 — 2 chuỗi Việt còn lại ngoài i18n (pre-existing, chủ `fe`):**
   `apps/admin-web/app/[business]/order/manage/page.tsx:140` và `.../[id]/page.tsx:67` dùng fallback
   `"không gọi được API"` (xuất hiện từ N5/N6, **không** do `U49-2`). Câu này vào `ErrorState.description/code`
   nên người dùng thấy. QA **không** sửa mã sản phẩm; test cho phép đúng 2 literal này và ghi 🟡 BR-22.
   Đề nghị `fe` chuyển sang khoá `common.*` ở vòng vá sau.
3. **A11y tương phản nền đặc — ĐÃ đo (không còn nợ):** `a11y` (`docs/reviews/UI-49-a11y.md` §5) tính từ
   hex token theo WCAG 2.1: `--warning-on-soft`/`--surface` = **7.09:1** sáng · **10.14:1** tối;
   `--info-on-soft`/`--surface` = **8.72:1** · **10.09:1** — đạt ngưỡng chữ 4.5. Hai dòng 🔶 của §3.13
   chuyển ✓; A-02 (`--text-muted` 4.43) đã vá tại `c41904b`.
4. **BR-25 (bàn phím) vẫn 🟡:** chưa có ma trận phím Playwright (Tab/Enter/Escape trên `OrderActions`,
   `<details>` của `Chart`); chủ `a11y`/lượt sau. BR-26 (màn hẹp) đã đo **12/12**; BR-28 (ảnh) ✅;
   BR-30 (reduced motion) ✅ lượt 2b-2. BR-27 chờ `D-335`/CI Linux.
5. **`D-335` (kế thừa `UI-48`) — tái xác nhận ở bước chốt `c41904b`:** `pnpm build` exit 1 ở
   **EPERM `.next/standalone`** (compile + static gen xong); `BUILD_ID = mBvJd5mBME7y-6YKUz-WL`.
   `pwsh -File tools/kiem-ngan-sach-bundle.ps1` trên Windows in **`BO QUA DO`** + exit 0, **không đo**.
   BR-27 phải đo fail-closed ở **CI Linux**; **không** tắt `standalone`, **không** bịa số.
6. **Story harness — ĐÃ chạy đủ (chốt `c41904b`):** `playwright.story.config.ts` → **378/378 exit 0**
   (20.1m, không `--update`); 13 id §7.2 render thật; `axe-story-patterns-summary.json` serious/critical
   **0** ở 13 story (kể cả 2 Dashboard), `duplicate-id` **0**.
7. **`D-376` / `D-381` / `D-382` / `D-383`** là TẠM CHỐT đã ghim ở §1.5 — testplan chỉ chứng minh hành vi,
   không mở lại quyết định.
8. **`05-in.spec.ts` sửa test-only `đ`→`₫`** (E2E luồng ⑤): U49-3 `PrintTemplate` in ký hiệu chuẩn VND `₫`
   cho tổng; `docs/ui/09` §5.3 ghi *"Tiền tổng `1.470.000 ₫` — `₫` chỉ ở tổng"*. Test vẫn khẳng định **đúng
   số tiền từ chứng từ** (`soVn(hoaDon.total) ₫`), không nới ngưỡng/nội dung.
9. **Nợ flaky E2E `06-doi-trang-thai-don`:** 2/3 lần đầu đỏ ở bước chờ nhãn `Chờ/Đang xác nhận` sau
   `router.refresh()` (toast "Đã chuyển…" đã hiện nhưng badge server-render chưa cập nhật trong 15 s);
   chạy lại xanh. **Lần chốt sau `c41904b`: 8/8, không cần retry.** Chuyển `fe`/`rev` xem cơ chế refresh;
   QA không sửa mã sản phẩm.
10. **Nợ DB tất định `D-361`/`D-370` (chưa mở lại):** ảnh phụ thuộc dữ liệu (badge đếm, bảng auto-layout)
    đã được chuẩn hoá **hẹp** theo recipe `D-338`/`D-364`/`D-370` như §4; khi có DB tất định
    (`U42-4`/`U51-4`) gỡ các rule chuẩn hoá. Không mask toàn cục, không đổi ngưỡng. **Gỡ luôn mask dữ liệu
    `#15`/`#19` (`D-385`, `U49-5`) và mask nút ghép `#3`/`en-03` (`D-386`: `main .ui-page-header__description`,
    `#dashboard-revenue-chart-summary`, span `revenue7dSummary`) cùng chuẩn hoá bề rộng ô ngày `#19`
    (`main form input[type="date"]{width:153px}`) khi ảnh đã tất định.**
11. **MỚI (2b-2) — no-JS hiển thị skeleton của `app/[business]/loading.tsx` (chủ `fe`/`rev`):** đo BR-17
    thấy nội dung in **có** trong HTML server (2 ca xanh khi kiểm `toBeAttached` + `content()`), nhưng lần
    tải đầu với JS tắt vẫn hiện skeleton vì `[business]/loading.tsx` bọc **mọi** route con và Next chỉ thay
    bằng nội dung qua inline script. Trái §3.12 *"`print/bill/[id]`/`inventory/bill/print`: trang in
    server-rendered; **không skeleton trước khi in**"*. Đề nghị `fe`/`rev` tách route in khỏi ngữ cảnh
    `loading.tsx` (route group/segment riêng); QA **không** sửa mã sản phẩm.
12. **MỚI (2b-2) — vị trí BOM CSV (chủ `testplan`/`rev`, không phải lỗi):** BOM U+FEFF được sinh trong
    `buildCsv` ở `apps/admin-web/lib/report.ts:89`, **không** nằm trong `ExportCsvButton.tsx` (adapter chỉ
    gọi `buildCsv(headers, rows)`). NC-UI49-3 nhắm đúng nơi BOM sinh và làm ca BR-12 đỏ → xanh.
13. **Nhãn enum trên bản in (chủ `fe`):** `PrintTemplate`/route in hiện dùng nhãn suy từ `lib/stock`/
    `lib/pos` (thiên `vi`); nhánh locale `en` của các nhãn enum (`STATUS_LABEL`/`TYPE_LABEL`/`PAYMENT_LABEL`…)
    chưa được kiểm riêng — không đổi hình §7, nhưng cần xác nhận khi mở i18n bản in.
14. **`StackedBarChart` summary hardcode `toLocaleString("vi-VN")` (chủ `rev`):** ảnh hưởng phụ đề A-17 khi
    locale `en`; không đổi hình. Đã ghi ở handover `N168`; QA không sửa mã.
15. **`PrintTemplate.Lines` không mang `.nh-table` (chủ `ds`/`qa`):** bảng in dùng `.ui-print-template__table`
    riêng; rule `.nh-table tbody td {height:auto}` của `globals.css` không áp lên bảng in. Ảnh #8/#9/#11/#15
    0 px khớp baseline ⇒ chưa cần vá; nếu #8/#9 lệch chiều cao dòng khi in thì vá `PrintTemplate` + rebaseline
    đúng ảnh liên quan.
16. **Nợ a11y P2/P3 còn lại sau `c41904b` (nguồn `docs/reviews/UI-49-a11y.md` §7):** A-01 (StatCard
    `aria-label`), A-02 (`--text-muted` order detail), A-03 (`OrderActions` trigger/`aria-expanded`),
    A-04 (`/login` `<main>`) **đã vá tại `c41904b`** — đo lại: 2 Dashboard story 0/0, `03-dashboard` 0
    serious, axe story 13 story serious 0. **Còn nợ:**
    - **A-05 (P3, `qa`)** — 5 story `Patterns/Chart` có moderate `landmark-one-main`/`page-has-heading-one`/
      `region` do **harness iframe Storybook**, không phải lỗi pattern; đề nghị harness thêm `<main>`/`h1`
      (hiện 5 lượt moderate, 0 serious).
    - **A-06 (P3, `ux`)** — `PrintToolbar` tự bật hộp thoại in sau 400 ms khi mở trang (giữ theo BR-16);
      cân nhắc bỏ tự in hoặc chỉ in khi bấm.
    - **A-07 (P3, `qa`)** — `hep-summary.json` mới có 4 route; 7 route phạm vi `WP-49` (login, order
      list/detail, product item, report revenue, 2 route in) chưa có số hẹp; chưa có ca phím `Enter/Space`
      cho `<summary>` của `ChartTable`. (Không suy rộng từ 4/4.)
    - **BR-25 vẫn 🟡:** ma trận phím Playwright đầy đủ chưa có; `aria-expanded` của `OrderActions` đã có
      hành vi đúng ở mã sau `c41904b` nhưng chưa có ca bấm phím.
17. **`D-384` (TẠM CHỐT) — ngoại lệ phạm vi tệp BR-02 CHỈ cho `WP-49`, chờ người xem lại:**
    6 tệp `packages/ui` ngoài danh sách hẹp được chấp nhận một lần (`StatCard.tsx`+test — A-01;
    `FilterBar.css`+`EditableGrid.css` — ổn định cascade 0 px; `templates/{Dashboard,BaoCao}.test.tsx` —
    test story mẫu trang). Lệnh BR-02 **đã amend** trong SRS §1.4/§8 in **0 tệp ngoài danh sách** (đã trừ
    đúng 6 tệp); `D-384` ⑥: tệp thứ 7 ngoài danh sách ⇒ **đỏ**. Ngoại lệ **không lập tiền lệ**: WP
    `packages/ui` sau quay lại danh sách hẹp (5 thư mục + `src/index.ts`) trừ khi có `D-xx` mới.
    **Người xem lại trước release / merge `tich-hop/ui` → `main`**; QA chỉ ghi nhận, không mở rộng thêm.

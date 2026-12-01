# Testplan `UI-47` — Shell (AppShell · Topbar · Sidebar · CommandPalette) + thí điểm 6 màn kho

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/07-shell-thi-diem.md` — §1.4 **BR-01…BR-22**, §1.2 (8 thành phần + 6 route),
  §3.1–§3.9, §4 (hành vi), §7 (danh sách ảnh). Kèm `D-327`/`D-344`/`D-346`/`D-356`/`D-361`/`D-362`/`D-366`/`D-367`/`D-368`/`D-369`, `D-334`.
- **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N159` · hàng `U47-4` (`loai=ui`, chuỗi `ui-1`). Trước: `U47-2` (shell) + `U47-3` (6 màn kho).
- **Phạm vi QA:** sửa E2E theo `D-367` + `D-368`; sửa mask visual ca `#10`; thêm test tĩnh `ui47-shell.test.ts`; thêm spec
  `05-hep.spec.ts` (BR-17); re-baseline visual route; testplan + 2 negative control chạy thật. **Không** sửa mã sản phẩm.

> **Phạm vi tầng (K-06):** shell là **thư viện trình bày** + màn thí điểm — **0** domain rule, **0** app service mới, **0** endpoint,
> **0** DTO/OpenAPI, **0** migration. Tầng **Domain / Application / API 200·401·403** **không áp dụng**. Tầng đo: Vitest unit
> (`packages/ui/src/patterns/**` shell **50/50**) · Vitest QA tĩnh (`apps/admin-web/test/ui47-shell.test.ts` **3 ca**) ·
> Playwright route **8 luồng** · Playwright visual route (**58 ca**) · Playwright BR-17 (`05-hep`, 12 phép đo) · script rg/git.

## 1. Phủ BR

- **Tổng BR: 22** · có ≥ 1 bằng chứng máy: **22** · ✅ đo đạt trực tiếp: **19** · 🟡 còn nợ (environment/a11y, xem §6): **3**.
- **Trạng thái P1 cũ (đã gỡ bằng `D-368`):** trước phiên này E2E 0/8 vì `dangNhap` (`getByRole("heading",{name:"Tổng quan"})` substring)
  khớp 2 phần tử (`<h1>` dashboard + `<h3>` nhóm menu `overview`). `D-368` scope `level: 1` ⇒ **E2E 8/8 xanh** (§6).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** (8 thành phần + 6 route) | `apps/admin-web/test/ui47-shell.test.ts` `BR-01` (7 thư mục + index export) · `ls` 6 route §1.2 tồn tại | Vitest tĩnh + script | ✅ |
| **BR-02** (ranh giới tầng) | `ui47-shell.test.ts` `BR-02` (0 token cấm trong 7 thư mục shell) · `rg` forbidden trong `patterns` = 0; `rg` tiếng Việt = 14 dòng **toàn comment** | Vitest + rg | ✅ |
| **BR-03** (Topbar 52px, 0 dải công tắc) | `Topbar.test.tsx` 6 ca · `grep ThemeDensityControls` = 0 · E2E/visual route xanh (shell render thật) | Vitest + E2E | ✅ |
| **BR-04** (BusinessSwitcher) | `BusinessSwitcher.test.tsx` 5 ca (1 DN tĩnh / >1 menuitemradio / onSwitch / axe) | Vitest | ✅ |
| **BR-05** (Tìm kiếm + CommandPalette Ctrl/Cmd+K) | `CommandPalette.test.tsx` 11 ca (hotkey/Esc/focus trap/lazy/axe) | Vitest | ✅ |
| **BR-06** (Menu người dùng) | `UserMenu.test.tsx` 8 ca (mật độ/theme disabled/languageSlot/axe) | Vitest | ✅ |
| **BR-07** (Sidebar 2 cấp, nhớ thu gọn) | `Sidebar.test.tsx` 10 ca · E2E/visual route xanh | Vitest + E2E | ✅ |
| **BR-08** (lọc menu theo quyền) | `Sidebar.test.tsx` (0 nhóm ⇒ 0 mục) · `menu.ts` **8 nhóm / 20 mục** | Vitest + script | ✅ |
| **BR-09** (`<Can>` — 7 chỗ P-14) | `rg -n '<Can'` 7 tệp P-14 = 7 · `PermissionGate.test.tsx` 6 ca | Vitest + rg | ✅ |
| **BR-10** (Skip-link A-18) | `AppShell.test.tsx` 4 ca · E2E `dangNhap`/route xanh (layout có skip-link) | Vitest + E2E | ✅ |
| **BR-11** (ánh xạ 6 màn → pattern) | `rg 'nh-table'` 5 thân màn + 3 component = **chỉ** `inventory/bill/print/page.tsx:143` | rg | ✅ |
| **BR-12** (giữ selector/URL; D-367/D-368) | `git diff --diff-filter=DR … app` = 0 · **không bỏ selector §4.6/Phụ lục B**. Thay đổi E2E (chỉ selector heading đụng sidebar h3): `D-367` = `03-nhap-kho` ProductPicker (`role="option"`); `D-368` = `support/ui.ts:21` + `01-dang-nhap:28` + `01-tinh:39,137,182` + `04-i18n:152` thêm `level: 1` (không xoá/đổi tên selector nào) | git + E2E | ✅ |
| **BR-13** (i18n parity) | `check:i18n` = exit 0 · vi 509 = en 509 (có `shell`) | script | ✅ |
| **BR-14** (token + AA) | `rg '#[0-9a-fA-F]{3,8}' patterns` = 0 (sáng) · **axe @1280 có `color-contrast` serious ≥ 1** ⇒ AA **chưa** đạt đầy đủ (nợ `a11y`/`ds`, §6) | rg + axe | 🟡 |
| **BR-15** (3 trạng thái — X3) | `EmptyState`/`ErrorState`/`PageSkeleton` test `src/**`; `report/inventory` giữ `daCoDuLieu=false ⇒ "—"` | Vitest | ✅ |
| **BR-16** (ngân sách bundle D-361) | `pnpm build` = **exit 1 EPERM `.next/standalone`** (D-335, Windows) · `kiem-ngan-sach-bundle.ps1` in **"BỎ QUA ĐO (Windows, D-335)"** exit 0 · CI Linux đo fail-closed (D-361 ⑤) · **0 gói mới** (D-329/D-366) | build + script | 🟡 (env-skip) |
| **BR-17** (màn hẹp) | `05-hep.spec.ts` = **1 passed**: 4 route × 768/1024/1280 ⇒ `scrollWidth == clientWidth` (12/12, **không tràn**) · axe @1280 **serious > 0** (8 tổng) ⇒ a11y nợ (§6) | Playwright + axe | 🟡 (overflow ✅ / axe nợ) |
| **BR-18** (landmark & focus) | mọi pattern shell test có axe sáng+tối (jsdom) · `aria-current`/`aria-expanded` · real-browser axe serious > 0 ở route (nợ a11y) | Vitest + axe | ✅ (unit) |
| **BR-19** (theme tối tắt; mật độ) | `grep data-theme="dark"` app/components = 0 · `ShellChrome` theme="light" + themeEnabled={false} + cookie `nh-density` | script | ✅ |
| **BR-20** (0 đổi nghiệp vụ/API) | **E2E 8/8 xanh** (`tools/e2e.ps1` exit 0) — luồng nhập kho/bán lẻ/kết ca không đổi hành vi; shell presentation-only | E2E | ✅ |
| **BR-21** (route in `bill/print`) | `print/page.tsx` giữ `table.nh-table` tĩnh + `print:hidden` · **ảnh #11 main>32 diff = 0** (bản in 0 px) | rg + ảnh | ✅ |
| **BR-22** (dữ liệu menu trung thực) | `menu.ts` 8 nhóm/20 mục · `rg 'logo\|nhanh' patterns` = 14 dòng đều `logoutSlot`/comment/fixture ⇒ 0 asset Nhanh | rg | ✅ |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Domain / Application / API 200·401·403 | 0 | 0 | không áp dụng (UI, 0 endpoint) |
| **Vitest admin-web** (`apps/admin-web/test/**`) | **60** (6 tệp) | **63** (7 tệp) | +3 ca tĩnh `ui47-shell.test.ts` |
| **Vitest UI shell subset** | — | **50/50** (7 tệp) | AppShell 4·Topbar 6·BusinessSwitcher 5·CommandPalette 11·UserMenu 8·Sidebar 10·PermissionGate 6 |
| **E2E Playwright** (`e2e/tests`, 8 luồng) | 0/8 (P1) | **8/8 xanh** (exit 0) | sau `D-368` (§6) |
| **Visual route** (`e2e/visual/specs`) | — | **58/58 passed** | 27 ảnh cập nhật, tất cả trong §7.1 (§6) |
| **BR-17** (`05-hep.spec.ts`) | — | **1/1 passed** (12 phép đo) | overflow 0 · axe serious > 0 (nợ) |

## 3. Cổng (đo phiên này, `N159`, 01/12/2026)

```bash
pnpm --filter @ecommerce/admin-web test                 # exit 0 · 63/63 (7 tệp)  [trước: 60/60]
pnpm --filter @ecommerce/ui exec vitest run src/patterns/{7 shell}   # exit 0 · 50/50
pnpm --filter @ecommerce/admin-web run check:i18n       # exit 0 · vi 509 = en 509
pwsh -File tools/e2e.ps1                                # exit 0 · 8/8 luồng xanh (~1.1m)   [D-368]
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots  # 58/58 passed (3.7m)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts 05-hep             # 1/1 passed (42.6s)
pnpm --filter @ecommerce/admin-web build                # exit 1 · EPERM .next/standalone (D-335, Windows)
pwsh -File tools/kiem-ngan-sach-bundle.ps1             # exit 0 · "BỎ QUA ĐO (Windows, D-335)" — CI Linux fail-closed
rg -n 'nh-table' <5 thân màn + BillTable/BalancesTable/BillForm>  # chỉ print/page.tsx:143
git diff --diff-filter=DR --name-only origin/tich-hop/ui...HEAD -- 'apps/admin-web/app' | wc -l  # 0
rg -n '#[0-9a-fA-F]{3,8}' packages/ui/src/patterns --glob '*.tsx' --glob '*.css'  # 0
grep -REn 'data-theme="dark"' apps/admin-web/app apps/admin-web/components --include='*.tsx'  # 0
```

## Negative control

Chạy thật trên tệp nguồn **đã commit** (`packages/ui/src/index.ts`, `packages/ui/src/patterns/Topbar/Topbar.tsx`), test đích là
`pnpm --filter @ecommerce/admin-web test` (có ca tĩnh `ui47-shell.test.ts`). Mỗi dòng: đột biến **đỏ** → khôi phục → **xanh**;
script tự `git status` xác nhận tệp đích về nguyên trạng sau mỗi lượt.

| Ngày | Mã | Tệp:dòng | Đột biến | Lệnh test | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-01 | NC-UI47-1 | packages/ui/src/index.ts:285 | Topbar, ->   TopbarDISABLED, | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-UI47-2 | packages/ui/src/patterns/Topbar/Topbar.tsx:5 | from "../../lib/cn" -> from "next-intl" | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

## 4. Ảnh (BR-14 · BR-17 · §7)

- **Route visual** (`playwright.visual.config.ts`, `--update-snapshots`): **58 passed** (3.7m, exit 0). **27 ảnh cập nhật**:
  `03-dashboard`…`28-notifications-batches` (**đúng 26 route §7.1**) + `en-03-dashboard`. **KHÔNG đổi**: `02-login.png`,
  `en-02-login.png` (login không dùng shell `[business]` — 0 ảnh, đúng §7.1) và **toàn bộ 190 `story-*.png`** (không đụng §7.3 story).
- **Thân `<main>` — chứng minh không bị xê dịch do WP-47** (PIL, old-baseline vs new, 1440×900):
  - Khác biệt lớn ở **dải topbar (y<52) + sidebar (x<256)** — đó là thay đổi shell (Topbar mới, Sidebar Accordion/icon).
  - **Không có phép dịch toàn cục**: tìm dx,dy ∈ [−24..24] cho main ⇒ **best (dx=dy=0)**, không giảm diff ⇒ nội dung **không bị dời**.
  - Tint nền phẳng trong main = `#E2E6ED → #F5F7FA` (`SRS §2.5`, đổi token **trước** WP-47; baseline là bản WP-41 29/11) — không phải xê dịch.
  - Ngưỡng cao (>32): main diff các route **không thí điểm = 0 … 874 px** (≤0.09%, đều cục bộ); **#11 bản in main>32 = 0** (đúng §7.2 hàng 4).
  - 6 màn thí điểm (§7.2) main diff lớn hơn — **được phép** (Card shadow/tab/nhãn cột/`StatCard`… theo bảng §7.2).
- **Story** (`playwright.story.config.ts`): **chưa chạy lại** phiên này; 190 ảnh `story-*` **không đổi** (route harness không chạm).
  Story shell §7.3 (AppShell/Topbar/…) chưa nằm trong `specs-story/patterns.spec.ts` hiện có ⇒ **không có baseline mới** ở phiên này.

## 5. Chưa phủ / nợ (không tự sửa — chuyển ORCH)

1. **🔴 P1 cũ đã GỠ bằng `D-368`** — E2E **8/8 xanh**. Sửa **test-only** (không đụng sản phẩm): `support/ui.ts:21` + `01-dang-nhap:28`
   + `01-tinh:39,137,182` + `04-i18n:152` thêm `level: 1` cho heading trang (h1), tách khỏi `<h3>` nhóm menu `overview`.
   `Sidebar`/`Accordion` giữ nguyên. **Lưu ý D-367:** chỉ cần `level:1`, **không xoá/đổi tên** selector §4.6.
2. **🟡 BR-16 — `pnpm build` EPERM `.next/standalone` (D-335, Windows).** `kiem-ngan-sach-bundle.ps1` **tự bỏ qua đo** trên
   Windows (exit 0, in rõ lý do). Đo thật do **CI Linux** fail-closed (D-361 ⑤). **Không** tuyên bố xanh; **0 gói mới** (D-329/D-366).
3. **🟡 BR-17 — overflow ĐẠT, axe CHƯA 0.** `05-hep` (4 route × 768/1024/1280): `scrollWidth == clientWidth` **12/12**.
   axe @1280 serious>0 (dash 2 · bill 2 · product/inventory 3 · report/inventory 1 = **8**). Bản đồ nợ toàn bộ 27 route
   (`axe-summary.json`): serious `label-content-name-mismatch` **26**, `color-contrast` **24**, `scrollable-region-focusable` **2**;
   critical `label` **2**. ⇒ **chuyển `a11y`/`ds`** triage (có thể một phần do shell mới). **Không** hạ ngưỡng.
4. **BR-14 — AA/contrast** (`pnpm --filter @ecommerce/ui contrast`) chưa chạy phiên này; axe real-browser cho thấy `color-contrast`
   serious ⇒ cần `a11y` xác nhận cặp chữ/nền shell.
5. **D-334 (đã biết):** `check-agent-artifact.ps1 -Kind testplan` không đọc heading `## §1.` của SRS ⇒ **exit 1**; ORCH kiểm tay 22/22.
6. **R-9 (P3 nợ có chủ — rev):** `inventory/bill/new` lỗi tải kho → `ErrorState` (đúng 3 trạng thái) nhưng **E2E chưa phủ nhánh lỗi** (chỉ happy-path). Bổ sung ca lỗi (mock/probe) ở lượt sau; **không** hạ kiểm.

## 6. Cập nhật N159 — E2E/visual/BR-16/BR-17 (đo thật)

| Hạng mục | Lệnh | Kết quả |
|---|---|---|
| **E2E 8 luồng** | `pwsh -File tools/e2e.ps1` | **exit 0 · 8/8 passed (1.1m)** — gồm `03-nhap-kho` (ProductPicker `role="option"`) |
| **Visual route** | `... playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots` | **58/58 passed (3.7m)** · 27 ảnh cập nhật (§7.1) |
| **Ảnh ngoài danh sách** | `git status --porcelain __screenshots__` | login (`02`/`en-02`) + **190 story** **không đổi** |
| **BR-16 build** | `pnpm --filter @ecommerce/admin-web build` | **exit 1 · EPERM `.next/standalone`** (D-335) |
| **BR-16 bundle** | `pwsh -File tools/kiem-ngan-sach-bundle.ps1` | **exit 0 · BỎ QUA ĐO (Windows, D-335)** — CI Linux fail-closed |
| **BR-17** | `... playwright test -c e2e/visual/playwright.visual.config.ts 05-hep` | **1/1 passed (42.6s)** · 12 phép đo không tràn · axe serious 8 (nợ) |

- **Tệp QA thay đổi:** `M apps/admin-web/e2e/support/ui.ts` (1 dòng `level:1`) · `M e2e/tests/03-nhap-kho.spec.ts` (D-367) ·
  `M e2e/tests/01-dang-nhap.spec.ts` (`level:1`) · `M e2e/visual/specs/01-tinh.spec.ts` (3 dòng) ·
  `M e2e/visual/specs/04-i18n.spec.ts` (1 dòng) · `M e2e/visual/specs/02-dong.spec.ts` (mask #10) · `?? e2e/visual/specs/05-hep.spec.ts` ·
  `?? apps/admin-web/test/ui47-shell.test.ts` · `?? docs/tests/UI-47-testplan.md` · `M __screenshots__/*.png` (27 ảnh route).
  **Không** đổi mã sản phẩm (`packages/ui/src/**`, `apps/admin-web/{app,components,lib}/**`), không đổi config/port.

## 7. Vòng 2 — kiểm lại sau vá P1 A-01 (`ds`, aria-only) — N159

`ds` vá A-01 (aria-only): Topbar `aria-label` chứa hotkey; UserMenu `aria-label`=`labels.aria`; avatar initials qua `data-initials`+CSS (sha256 pixel-identical). QA recompile `.next` (21:47) rồi kiểm lại:

| Hạng mục | Lệnh | Kết quả |
|---|---|---|
| **E2E 8 luồng** | `pwsh -File tools/e2e.ps1` | **exit 0 · 8/8 passed (1.1m)** — vẫn xanh sau vá |
| **Visual route (KHÔNG --update)** | `... playwright test -c e2e/visual/playwright.visual.config.ts` | **59/59 passed (4.0m)** (58 route + 1 `05-hep`) · **0 PNG đổi** (md5 manifest trước/sau **giống hệt**; `git status __screenshots__` vẫn đúng 27 M cũ) |
| **Route axe** | `... playwright test -c e2e/visual/playwright.visual.config.ts 03-axe` | 27 passed · **`label-content-name-mismatch` serious = 0** (trước 26) ✅ · còn serious: `color-contrast` **24 viol / 946 node**, `scrollable-region-focusable` **2 viol / 2 node** · critical `label` **2 viol / 110 node** (nợ có sẵn) |
| **Story axe shell (A-05)** | `... playwright test -c e2e/visual/playwright.story.config.ts axe-shell` | 1 passed (21.1s) · **light serious=1 critical=0 · dark serious=1 critical=0 · compact serious=1 critical=0** · chỉ **`BusinessSwitcher`** (menu `--multi`) có 1 serious mỗi theme; **6/7 pattern shell = 0 serious/critical** |

- **A-05 harness:** `e2e/visual/specs-story/axe-shell.spec.ts` — 7 pattern shell §7.3 × light/dark/compact = **21 lượt axe**,
  **không chụp ảnh** (nên **không** cập nhật baseline). Storybook tĩnh `packages/ui/storybook-static` có 33 story shell. Route thật
  **chỉ sáng** (`D-344`: `data-theme="dark"` app-wide tắt tới WP-51) ⇒ theme tối + compact đo ở **story**, không ở route.
- **`nodeTargets`:** `axe-summary.json` (route) chỉ lưu **số node**, không lưu selector ⇒ chưa đối chiếu 1:1 được; story harness có lưu
  `nodeTargets` (5 target đầu) khi cần.
- **Kết luận BR-14:** LC-N-M đã về 0; **AA chưa đạt tuyệt đối** vì còn `color-contrast` serious (route 24 viol) + `BusinessSwitcher`
  story 1 serious ⇒ **giữ 🟡, chuyển `a11y`/`ds`** (không hạ ngưỡng, không bịa "0 serious").
- **Tệp QA vòng 2:** `?? apps/admin-web/e2e/visual/specs-story/axe-shell.spec.ts` · `M docs/tests/UI-47-testplan.md` ·
  `.run/axe-summary.json`, `.run/axe-story-shell-summary.json`, `.run/hep-summary.json` (gitignored). **0 PNG đổi**. **Delta U47-4 = aria-only** (A-01: `aria-label` Topbar/UserMenu + initials qua `data-initials`/CSS, pixel-identical) + test + `level:1` (`D-368`/`D-369`); **0 đổi hành vi/API/pixel**; phần mã shell chính đã xong ở `U47-2`/`U47-3`.

## 8. Cập nhật N160 — `U47-5`: mask `#20 report/inventory` (`D-370`, TẠM CHỐT)

**Thay đổi (test-only, đúng 1 dòng):** `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:175` — thêm
`page.locator("main .ui-stat-card__value")` vào mảng `mask` của ca `#20`; giữ nguyên `main input[type="date"]` +
`main form b`. **Không** sửa `support/manhinh.ts`, **không** mask toàn cục, **không** đổi
`maxDiffPixelRatio 0.001`/`fullPage:false`/danh sách ca, **không** sửa sản phẩm.

**Rebuild FE:** `pnpm --dir apps/admin-web build` → compile/static xong, dừng ở **EPERM `.next/standalone`**
(`D-335`, Windows, đúng dự kiến); `apps/admin-web/.next/BUILD_ID` **tồn tại** (mới, 02/12/2026 00:25).

**Rebaseline (đúng 1 ảnh):** `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts
--update-snapshots -g "#20 report/inventory"` ⇒ **1 passed (56.3s)**;
`git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` = **đúng 1**
`M apps/admin-web/e2e/visual/__screenshots__/20-report-inventory.png`.

**Đo cặp ảnh đỏ N160 trước rebaseline (artifact N160):** Playwright báo **2144 px (ratio 0.01)**.
Đếm lại bằng đúng thuật toán pixelmatch của Playwright (threshold 0.2, khử AA) trên cặp expected/actual:
**2144 px**, phân bố:

| Vùng | px đếm | Nguyên nhân |
|---|---|---|
| 4 ô giá trị `ui-stat-card__value` | **395** | **1.866 / 1.866 / 196·200 / 0 → 1.939 / 1.939 / 215·219** (DB dev tăng mỗi lượt) |
| hàng lọc phải (`Xem`/`Lưu bộ lọc`/`Ngày chụp`) | **1024** | cả nhóm dịch trái ~3 px do bề rộng chuỗi `<b>` (ngày chụp) đổi — mask che **chữ**, không khoá **bề rộng** |
| header bảng (`Số SKU`/`Tồn`/`Khả dụng`) | **725** | cột auto-layout dịch ~2 px do bề rộng `tbody` (đã mask) đổi |

⇒ Pixel khác **không chỉ** nằm trong 4 bbox giá trị: **1749/2144 px** ở hàng lọc + header bảng. Mask `#20`
chỉ ẩn 395 px giá trị; phần còn lại là hiệu ứng layout của mask bbox (ghi nhận để `decider`/ORCH quyết —
**không** tự nới mask).

**Chuỗi đo bắt buộc `D-370` ①(4) — số đo thật phiên N160:**

| Lượt | Lệnh | Kết quả |
|---|---|---|
| 1. visual sạch (không `--update`) | `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts` | **58 passed / 1 failed (4.1m)** — **`#20` PASSED** (2.8s); `#7 order/manage/[id]` **1338 px** (> 1296 = 0.001 × 1440 × 900) |
| 2. E2E (xen giữa) | `pwsh -File tools/e2e.ps1` | **exit 0 · 8/8 passed (1.3m)** |
| 3. visual sạch (không `--update`) | `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts` | **exit 0 · 59/59 passed (3.9m)** — **`#20` PASSED** (3.2s) sau khi DB đã đổi |

- **`#7` KHÔNG phải hồi quy từ `U47-5`:** lệch nằm ở **bề rộng mask** `main h1` (441 → 418 px) và số đơn
  trong breadcrumb (232 → 219 px) — số đơn `E2E-DH-<runId>-<nhan>` ngẫu nhiên mỗi lượt ⇒ bbox mask đổi
  (cùng lớp **F-02/F-03**). Chạy riêng `-g "#7 order/manage"` ⇒ **1 passed (39.3s)** ⇒ **không tất định**.
  **Không** nới mask/ngưỡng, **không** rebaseline `#7`.
- **Kết luận `#20`:** 2 lượt sạch (1 lượt E2E xen giữa) đều **`#20` xanh** — mask `main .ui-stat-card__value`
  ổn định khi DB đổi.
- **Cổng "cả 2 lượt 59/59" CHƯA đạt tuyệt đối:** lượt 1 = **58/59** do `#7` (ngoài `#20`, không tất định) ⇒
  **báo `blocked`/ORCH** theo `D-370` ⑥; **không** tự chữa bằng rebaseline ảnh trần/mask rộng hơn.
- **Nợ F-03** (DB/fixture tất định + mask bbox theo bề rộng chữ) → **`U42-4`/`U51-4`**.
- **Chưa chạy:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (bước ORCH). **Không chạy negative control** —
  `D-370` chỉ đổi mask + rebaseline, **không đổi ca test**.
- **Tệp QA thay đổi:** `M apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` (1 dòng) ·
  `M apps/admin-web/e2e/visual/__screenshots__/20-report-inventory.png` (1 ảnh) · `M docs/tests/UI-47-testplan.md`.
  **0** tệp sản phẩm · **0** `support/manhinh.ts` · **0** config/ngưỡng.

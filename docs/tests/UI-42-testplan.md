# Testplan `UI-42` — Token v2 (tầng gốc → ngữ nghĩa), theme tối, mật độ, so ảnh story + route (bước `U42-3`)

- **SRS:** `docs/ui/02-token.md` (§1.4 **BR-01…BR-17**, §3.10 theme tối, §7 ảnh dự kiến đổi) · **Kiến trúc harness:** `docs/ui/01-kien-truc-ui.md`
- **Nhánh:** `feat/ui-wp42-token` (tích hợp `tich-hop/ui`) · **Phiên:** `N127` / hàng `U42-3` (U3 kiểm, chuỗi `ui-1`, `bang-phien-ui-1.md`)
- **Quyết định áp:** `D-346` (gỡ dải `ThemeDensityControls` khỏi Topbar, commit `b3c29a1`) · `D-344` (Q1–Q5 + P2-#1/#2) · `D-343` (fixture idempotent) · `D-338`/`D-337` (mask/rule ổn định ảnh) · `D-331`/`D-332` (phép đo + kế thừa root config)
- **Bằng chứng thực thi:** `apps/admin-web/e2e/visual/` — ảnh route `__screenshots__/*.png` (27, commit), ảnh story `__screenshots__/story-*.png` (5, commit), kết quả `.run/` (gitignore)

> Đây là **testplan của lớp token/harness UI** (so ảnh Storybook + route + axe), không phải testplan nghiệp vụ. `WP-42`
> **không** thêm endpoint/domain/luật tiền-tồn-trạng thái ⇒ các tầng **Domain/Application/API** của K-06 **không áp dụng**.
> Tầng được đo: **Vitest tĩnh token** (`packages/ui/src/tokens/tokens.test.ts`, `src/lib/theme.test.ts`) + **E2E Playwright ảnh**
> (route + story) + **axe** + **script tương phản** (`packages/ui/scripts/check-contrast.mjs`).

## 1. Phủ BR

| BR | Test / bằng chứng (tệp · ca) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** Hex khai một lần | `tokens.test.ts` → "tầng ngữ nghĩa sau marker có 0 hex" · "mọi hex nằm trong khối primitive và không trùng" · "theme.css 0 hex"; lệnh thật: `awk '/@primitive:end/{f=1} f' tokens.css \| grep -E '#…' \| wc -l` = **0**; `grep -E '#…' theme.css \| wc -l` = **0** | Vitest + script | ✅ đạt |
| **BR-02** Đủ 6 nhóm ngữ nghĩa | `tokens.test.ts` → `it.each(required)` 30+ token: `--action-*` (6 nhóm), `--link*`, `--surface-*`, `--text-*`, `--border*`, `--*-soft/-on-soft` | Vitest | ✅ đạt |
| **BR-03** Tương thích `.nh-*` (20 legacy) | `tokens.test.ts` → "giữ đủ 20 legacy alias literal y hệt (BR-03)" (đủ 20 token) | Vitest | ✅ đạt |
| **BR-04** M-15 được vá | `tokens.test.ts` → "--brand:" khai; **E2E ảnh** `16-customer-list.png` + `17-customer-detail.png` cập nhật: pill tab active + chữ hiện **xanh `#0C83FF`** (mở ảnh kiểm, §7); `18-settings-staff` (ô `--surface`/`--surface-alt`) **dưới ngưỡng 0.001 ⇒ KHÔNG cập nhật** | Vitest + E2E ảnh | ✅ đạt |
| **BR-05** M-13/M-14 | `tokens.test.ts` → `--radius-sm:6px`, `--primary-active:`, `--success-active:`, `--table-cell-py:`, `--table-cell-px:` | Vitest | ✅ đạt |
| **BR-06** Thang chữ Inter 14px | `tokens.test.ts` → "thang chữ Inter gốc 14px (BR-06)" (11/12/13/16/18/20/24/26 + `--fw-bold:700`) | Vitest | ✅ đạt |
| **BR-07** Khoảng cách bội 4 | `tokens.test.ts` → "khoảng cách là bội số 4 (BR-07)" (`--space-1:4px` … `--space-12:48px`) | Vitest | ✅ đạt |
| **BR-08** Theme tối đạt AA | `node packages/ui/scripts/check-contrast.mjs` → **28/28 cặp tối PASS**, exit **0** (light E1–E5 = WARN nợ AA); `semantics-toi` axe **serious 0** (dark color-contrast đã hết); `story-semantics-dark.png` render đúng tối; `axe-story-summary.json` 0 `critical` | Script tương phản + story ảnh + axe | ✅ đạt |
| **BR-09** Mật độ | `tokens.test.ts` → "compact chỉ đổi `--row-h:40px` + `--control-h:32px`" (không đổi `--table-cell`/`--font-size`); `story-density.png` thấy dòng 52 vs 40 px | Vitest + story ảnh | ✅ đạt |
| **BR-10** Chuyển động | `tokens.test.ts` → "chuyển động + prefers-reduced-motion (BR-10)" (`--motion-fast:120ms`, `@media (prefers-reduced-motion: reduce)`) | Vitest | ✅ đạt |
| **BR-11** z-index thang tăng | `tokens.test.ts` → "bóng + z-index tăng nghiêm" (`0<100<1000<1100<1200<1300`) | Vitest | ✅ đạt |
| **BR-12** Focus ring một nguồn | `tokens.test.ts` khai `--focus-ring-color` + `--focus-ring`; `check-contrast.mjs` `--focus-ring-color` trên `--surface` tối = 5.75 (≥3). Tiêu thụ mọi `:focus-visible` **thuộc `WP-44`** (`.nh-*` giữ nguyên ở `WP-42` — §4.3 SRS) | Vitest + contrast | 🟡 nền (khai token; tiêu thụ `WP-44`) |
| **BR-13** Không phụ thuộc JS | Token là CSS thuần; `story-semantics-light/dark` render đúng màu sáng/tối **chỉ** bằng thuộc tính `data-theme` trên `<html>` (harness đặt qua `page.evaluate`, không logic JS trong token) | Story ảnh (gián tiếp) | ✅ đạt |
| **BR-14** Ảnh: sáng 0 px ngoài 3 route §7 | Lượt sạch route **54/54** (27 ảnh + 27 axe); `git status` ảnh = **đúng 2** route đổi `#16`/`#17` (M-15); `#18` **không** đổi; tối/compact **chỉ** trong story (5 ảnh `story-*.png`) | E2E ảnh | ✅ đạt |
| **BR-15** Cấm hex trong component | Phạm vi `WP-44`+ (component `packages/ui/src/**` ngoài `src/tokens/`); `WP-42` chỉ **tập trung hex vào primitive** (BR-01). Kiểm 0 hex component để `WP-44`/ESLint `WP-51` | nền (`WP-44`/`WP-51`) | 🟡 nền |
| **BR-16** Bóng/z-index/chuyển động có token | `tokens.test.ts` khai `--shadow-sm/md/overlay`, `--z-*`, `--motion-*`/`--ease-*` (3 ca riêng) | Vitest | ✅ đạt |
| **BR-17** Theme tối chỉ áp `packages/ui` | `theme.test.ts` → `DARK_THEME_ENABLED===false`, `resolveTheme("dark")==="light"`; grep thật `grep -REn 'data-theme="dark"' apps/admin-web --include='*.ts' --include='*.tsx' \| wc -l` = **0** | Vitest + script | ✅ đạt |

- **Tổng BR: 17** · có dòng/bằng chứng: **17** · đo **trực tiếp** bằng test/ảnh/script: **14** (BR-01…BR-11, BR-13/14/16/17) · là **nền** (tiêu thụ/bước sau): **3** (BR-12 tiêu thụ `WP-44`, BR-15 component `WP-44`/`WP-51`, và phần "9 điểm" của BR-04 trong `apps/admin-web` thuộc trang — ảnh đã xác nhận).
- **Negative control** cho nhóm luật quan trọng của `UI-42` (**ảnh = hợp đồng token**) ở §7: ≥ 2 recipe (route + story), ORCH chạy `tools/agents/negative-control.ps1` sau commit.

## 2. Harness route — 27 ảnh sáng (so ảnh Playwright)

| Hạng mục | Số đo (N127) |
|---|---|
| Route trang có giao diện | **27** (19 tĩnh `specs/01-tinh.spec.ts` + 8 động `specs/02-dong.spec.ts`) |
| Ảnh chuẩn | **27** tệp `apps/admin-web/e2e/visual/__screenshots__/<slug>.png` (commit) |
| Phép đo cố định (`D-331`) | viewport **1440×900** · `deviceScaleFactor 1` · `locale vi-VN` · `timezoneId Asia/Ho_Chi_Minh` · `animations:"disabled"` · `maxDiffPixelRatio **0.001**` · `fullPage:false` |
| Cấu hình | `playwright.visual.config.ts` **kế thừa** root config (`D-332`: **không** sửa root `playwright.config.ts`) |
| Baseline (sau gỡ dải `D-346`, không `--update`) | **52 passed / 2 failed** (2.7 m) — chỉ `#16 customer/list` + `#17 customer/[id]` (đúng M-15); `#3/#8/#9/#23/#24` **PASS** (0 px sau khi gỡ dải topbar) |
| Cập nhật **đúng 2** ảnh M-15 | `--update-snapshots -g "16 customer/list"` ⇒ **1 passed** (21.8 s); `--update-snapshots -g "17 customer/[id]"` ⇒ **1 passed** (27.8 s). Sau **mỗi** lượt `git status --porcelain __screenshots__/` chỉ có **tệp tương ứng** ⇒ không `--update` toàn bộ (nếu chạy `--update` sẽ ghi lại cả bộ) |
| Ảnh **KHÔNG** cập nhật | `#18 settings/staff` (dưới ngưỡng `0.001`) + 25 ảnh còn lại — `git status` xác nhận |
| Lượt sạch toàn bộ (không `--update`) | **54/54 passed** (2.6 m) |
| Lượt sạch sau khi E2E đổi dữ liệu | **54/54 passed** (2.6 m) ⇒ tất định qua thay đổi dữ liệu (fixture idempotent `D-343`) |

**Nguyên tắc ca không rỗng (Q5):** mỗi ca khẳng định **nội dung thật** (tiêu đề/nhãn/placeholder) **trước** `toHaveScreenshot`;
`chup()` chạy **GUARD CSS** (`kiemCss`) trên mọi ca ⇒ trang trần (CSS 404) đỏ ngay, không ghi ảnh xanh giả.

**Mặt nạ (`support/manhinh.ts`, `D-337`/`D-338`):** `maskChung` che `.tabular`, ngày/giờ, `main table tbody`, badge `(n)`,
pager; rule CSS cố định bề rộng ô đếm `#16` (`opacity-80` 3.25rem) + badge `.rounded-full` (2.5rem); 6 route đo **trôi `thead`**
(`#4/#6/#13/#19/#21/#24`) mask riêng `main table thead`. **Không** mask tiêu đề/tab/màu token ⇒ token đổi phải làm ảnh đỏ.

## 3. Fixture & tính idempotent (`D-343`)

- **Dữ liệu nền bằng API thật** (`support/fixtures.ts`, `support/api.ts`): kho, phiếu kho (tạo + ghi sổ), ca POS, hoá đơn bán lẻ,
  khách, khuyến mãi, mẫu thông báo — **không** mock/stub. Đơn hàng dùng **ngoại lệ SQL duy nhất `D-49`**.
- **Khách fixture idempotent** (`D-343`): `idempotencyKey:"kh-fixture-ui41-v1"`, `name:"Khách QA fixture UI41"`,
  `phone:"0900000041"` ⇒ `CustomerAppService.CreateAsync` trả khách **CŨ** qua lượt (không đẻ khách mồ côi); `customerId`
  truyền vào `POST /api/v1/pos/bills` ⇒ khách **có chứng từ** (`PosRetailBills`, `D-53` ①c). Đo 2 lượt sạch liên tiếp vẫn
  **54/54**, `conSong=2 · moCoi=0`, cùng `id` khách ⇒ `#16` tất định.
- **Route không dựng được dữ liệu** ⇒ `test.skip` + ghi `boQua`, **không** chụp ảnh giả. Hiện **0** route bỏ qua.

## 4. Story + axe 2 theme (`U42-3`, mới, test-only, KHÔNG thêm gói)

**Build:** `pnpm --filter @ecommerce/ui build-storybook` ⇒ **exit 0**. Story ids đọc từ `packages/ui/storybook-static/index.json`:
`tokens-catalog--palette · --semantics · --type-scale · --spacing-radius-shadow-motion · --density · --compare`.

**Harness (chỉ tệp test, không sửa root config theo `D-332`):**
- `apps/admin-web/e2e/visual/support/storybook-server.mjs` — static server **Node built-in** (`node:http`/`node:fs`) phục vụ
  `packages/ui/storybook-static` (cổng **6106**); MIME map + chặn path traversal. **KHÔNG** thêm gói.
- `apps/admin-web/e2e/visual/playwright.story.config.ts` — config **riêng**, **không kế thừa** root (story tĩnh không cần
  API/DB ⇒ bỏ `globalSetup/teardown`); `webServer` = `node support/storybook-server.mjs`; cùng phép đo `D-331`
  (1440×900, dsf 1, `maxDiffPixelRatio 0.001`, `animations:"disabled"`); `snapshotPathTemplate` → `__screenshots__/story-*.png`.
- `apps/admin-web/e2e/visual/specs-story/tokens.spec.ts` — mở `iframe.html?id=<story>&viewMode=story`, **ghi đè** `data-theme`/
  `data-density` trên `<html>` bằng `page.evaluate` **sau khi render** (ổn định hơn globals URL), chờ `document.fonts.ready`,
  tắt transition/scrollbar; chụp + chạy axe.

**Ảnh story (5, commit `__screenshots__/`):**

| # | Tệp | Story · theme · mật độ | Kiểm bằng mắt |
|---|---|---|---|
| 1 | `story-compare.png` | `--compare` (dựng **cả** sáng/tối × comfortable/compact bằng thuộc tính lồng) | Panel Sáng/Tối + hàng comfortable/compact hiện đúng |
| 2 | `story-semantics-light.png` | `--semantics` · light | Bề mặt trắng, nút xanh `#059669`, link `#0A6FD9` |
| 3 | `story-semantics-dark.png` | `--semantics` · **dark** | Nền `#0F172A`, surface `#1E293B`, primary tối `#047857`, link `#60A5FA` |
| 4 | `story-density.png` | `--density` | Dòng comfortable 52px vs compact 40px (thấy rõ) |
| 5 | `story-typescale.png` | `--type-scale` | Thang chữ Inter 11…26px |

**Axe 2 theme:** inject `axe-core@4.14.1` (có sẵn `packages/ui`, **không** cài mới) qua `support/axe.ts` → `duongAxe()`; quét
`Semantics` sáng/tối + `Compare` sáng/tối + `Density` compact. Ghi `apps/admin-web/e2e/visual/.run/axe-story-summary.json`
(schema `{taoLuc, stories[], tong{dem,soViPham,soRouteQuet}, boQua[]}`). Lượt chạy (sau vá **P1 dark** `--badge-count-bg-aa`
= `--nh-blue-300`): **5 story**, tổng `critical 0 · serious 3 · moderate 15 · minor 0`, `soViPham=18`; riêng `semantics-toi`
(dark) **serious 0** (color-contrast tối đã hết — trước vá serious 4/vi phạm 19). Vi phạm axe **không** làm đỏ ca này (bản đồ
nợ) — axe **phải chạy được** (assert `Array.isArray(violations)`).

> ⚠️ **`story-semantics-dark.png` KHÔNG đổi khi sinh lại** (`--update-snapshots`, kết quả **byte-identical**, `git status` sạch):
> ô `--badge-count-bg-aa` nằm ở mục "Trạng thái + nền nhạt (badge)" **dưới màn 900px** (ảnh chụp **viewport**, `fullPage:false`)
> ⇒ không lọt khung; token vẫn **có hiệu lực** (axe — quét toàn DOM — thấy dark color-contrast **đã hết**). Token này được canh
> bởi **cổng cứng** `check-contrast.mjs` (cặp tối #28) + **ui test** (khẳng định `--badge-count-bg-aa: var(--nh-blue-300)`),
> **không** phải ảnh — nên ảnh không đổi là **hợp lệ**, không phải hồi quy.

**Tất định story:** chạy **sạch 2 lần liên tiếp** ⇒ **10/10 passed** cả hai (14.2 s · 16.4 s) — 5 ảnh + 5 axe.

**Tương phản:** `node packages/ui/scripts/check-contrast.mjs` ⇒ **28/28 cặp tối PASS**, light E1–E5 = **WARN** (nợ AA, `D-344` Q1), **exit 0**.

## 5. Cổng (số đo thực thi — N127, 29/11/2026)

| Cổng | Lệnh | Kết quả |
|---|---|---|
| Lint | `pnpm lint` | **exit 0** · **0 error / 12 warning** (bằng nền `U42-2`, không tăng) |
| Typecheck | `pnpm -r --if-present typecheck` | **exit 0** (`packages/ui` + `apps/admin-web`) |
| Vitest admin | `pnpm --filter @ecommerce/admin-web test` | **60/60 passed** (6 tệp) |
| Vitest ui | `pnpm --filter @ecommerce/ui test` | **72/72 passed** (4 tệp — thêm ca `--badge-count-bg-aa` tối) |
| Build Storybook | `pnpm --filter @ecommerce/ui build-storybook` | **exit 0** |
| Link tài liệu | `pwsh -File tools/kiem-link-tai-lieu.ps1` | **PASS** — 359 tệp `.md`, 0 tham chiếu chết |
| Route visual baseline (không `--update`) | `playwright test -c e2e/visual/playwright.visual.config.ts` | **52/54** (chỉ `#16`/`#17` đỏ) — 2.7 m |
| Route visual sạch | (không `--update`) | **54/54 passed** — 2.6 m |
| Story visual sạch ×2 | `playwright test -c e2e/visual/playwright.story.config.ts` | **10/10 passed** × 2 (14.2 s · 16.4 s) |
| E2E toàn bộ | `pnpm --filter @ecommerce/admin-web e2e` | **8/8 passed** (50.4 s) |
| Route visual sau E2E | (không `--update`) | **54/54 passed** — 2.6 m (tất định qua đổi dữ liệu) |
| Route visual sau rebuild app (retest P1 dark) | rebuild `pnpm --filter @ecommerce/admin-web build` (✓ Compiled, BUILD_ID mới) rồi `playwright test -c e2e/visual/playwright.visual.config.ts` (không `--update`) | **54/54 passed** — 3.0 m (theme sáng **không đổi**; thay đổi chỉ ở theme tối) |
| Tương phản | `node packages/ui/scripts/check-contrast.mjs` | **exit 0** — **28/28** tối PASS (thêm cặp `--badge-count-bg-aa` tối = #93C5FD/#0F172A 9.90:1), E1–E5 WARN |
| BR-17 grep | `grep -REn 'data-theme="dark"' apps/admin-web --include='*.ts' --include='*.tsx' \| wc -l` | **0** |
| D-346 grep | `grep -n "ThemeDensityControls" apps/admin-web/components/shell/Topbar.tsx` | **0** (đã gỡ dải) |

## 6. Chưa phủ / nợ

- **Tầng Domain/Application/API (K-06): không áp dụng** — `WP-42` token là CSS thuần, không thêm luật nghiệp vụ/endpoint.
- **F-02 (mask `main table tbody` rộng) — P2 chấp nhận:** DB dev không reset, số dòng bảng tăng giữa các lượt ⇒ giữ mask
  cả `tbody` (lý do tất định, `UI-41` §2). Gốc (DB tất định) thuộc `U42-4`/`U51-4`.
- **F-03 (`fullPage:false`) — P2 chấp nhận:** `fullPage:true` gây nhiều ca đỏ do `tbody` dài biến đổi ⇒ giữ viewport 1440×900
  (hồi quy nội dung cuộn xử lý ở cổng visual CI `U42-4`/`U51-4`).
- **`D-334` — `check-agent-artifact.ps1 -Kind testplan` KHÔNG đạt vì nợ công cụ (không phải lỗi testplan):** regex tách SRS
  §1 là `^##\s+1\.`, còn `docs/ui/02-token.md` đánh số `## §1.` (có `§`) ⇒ script đọc §1 rỗng, báo
  `SRS khong co BR o §1`. Đây là **lệch định dạng công cụ ↔ tài liệu**; §1 ở trên vẫn phủ đủ **BR-01…BR-17**. Vá thuộc
  `tools/`/`docs/ui/**` — **ngoài vùng ghi QA**, ghi lại để chủ xử lý (không sửa `tools/`/`docs/ui/` trong phiên này).
- **Font Windows → Linux:** ảnh (route + story) sinh trên **Windows** (Inter/Segoe UI fallback). Khi cổng visual vào CI Linux
  (`U42-4`/`U51-4`) phải **tái sinh** toàn bộ ảnh trên Linux — lần đầu dự kiến đỏ đều, là chuyển nền tảng không phải hồi quy.
- **Ảnh tối/compact là story-only (`D-346` ⑤, SRS §7):** app `apps/admin-web` phát **sáng** tới `WP-51` (`D-344` P2-#1,
  `DARK_THEME_ENABLED=false`). Theme tối + compact **chỉ** chứng minh qua story (`story-*.png`), không nằm trong 27 ảnh sáng.
- **`D-346` — dải `ThemeDensityControls` đã gỡ khỏi Topbar app** (commit `b3c29a1`); công tắc theme/mật độ dời sang menu người
  dùng **`WP-47`**; `ThemeProvider`/cookie/Storybook toolbar **giữ**. Ảnh route `#3/#8/#9/#23/#24` (từng đỏ do dải) nay **0 px**.
  Nợ tiêu thụ `WP-47`: `ThemeDensityControls.tsx` + `setDensityAction`/`setThemeAction` còn nguyên, chưa có UI gắn.
- **P1 theme tối `--badge-count-bg-aa` đã vá ở `U42-3` (retest, `ds`):** trước vá badge đếm tab tối dùng `--nh-blue-700`
  `#0A6FD9` + chữ `#0F172A` = **3.65:1** (< 4.5 ⇒ `color-contrast` **serious** trên `semantics-toi`); vá = `[data-theme="dark"]`
  `--badge-count-bg-aa: var(--nh-blue-300)` `#93C5FD` ⇒ cặp với `--badge-count-fg` `#0F172A` = **9.90:1**. Bằng chứng:
  `check-contrast.mjs` bắt buộc **28 cặp** (exit 0) + `tokens.test.ts` khẳng định mapping (ui **72/72**) + axe `semantics-toi`
  **serious 0** (tổng serious 4→3, vi phạm 19→18). **KHÔNG** liên quan `D-346` (D-346 là gỡ dải UI, đây là token fix).
- **`#16`/`#17` đổi ảnh là M-15 hợp lệ** (pill tab active `--brand` + ô quyền `--surface`/`--surface-alt`); `#18` (mang ô quyền)
  **dưới ngưỡng 0.001** ⇒ **không** re-baseline (giữ đúng `D-346` ①(4)).
- **`D-338` mask `thead`:** 6 route vẫn **không** so header (mask) tới khi có DB tất định — nợ đã ghi ở `UI-41`; `UI-42` không đổi.

## 7. Negative control + danh sách ảnh/tệp thay đổi

> **Trạng thái:** ⏳ **recipe chốt — ORCH chạy `tools/agents/negative-control.ps1` SAU commit** (script từ chối tệp chưa commit).
> QA **không** tự ghi "đỏ/xanh" trước khi chạy (K-03). Cả 2 recipe chứng minh test **ảnh** thật sự so pixel (không phải ca rỗng).

| # | Tệp (đã commit) | Find → Replace (đột biến **thật**) | TestCommand (pwsh) | Kỳ vọng |
|---|---|---|---|---|
| **NC-1** (route) | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` (dòng 44) | `page.locator("main .grid.grid-cols-4"),` → `page.locator("main .grid.grid-cols-4"), page.locator("main"),` | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --project=visual --grep "#3 dashboard"` | **exit 1** (đỏ: mask `main` che toàn nội dung ⇒ lệch baseline) → khôi phục → **exit 0** (xanh) |
| **NC-2** (story) | `apps/admin-web/e2e/visual/specs-story/tokens.spec.ts` (ca `story-semantics-light`) | `caret: "hide",` → `caret: "hide", mask: [page.locator("body")],` | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts --grep "story-semantics-light"` | **exit 1** (đỏ: mask `body` che cả ảnh ⇒ lệch `story-semantics-light.png`) → khôi phục → **exit 0** (xanh) |

**Lệnh đầy đủ cho ORCH (sau commit):**

```powershell
pwsh -File tools/agents/negative-control.ps1 `
  -File apps/admin-web/e2e/visual/specs/01-tinh.spec.ts `
  -Find 'page.locator("main .grid.grid-cols-4"),' `
  -Replace 'page.locator("main .grid.grid-cols-4"), page.locator("main"),' `
  -TestCommand 'pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --project=visual --grep "#3 dashboard"' `
  -Testplan docs/tests/UI-42-testplan.md -Id NC-1

pwsh -File tools/agents/negative-control.ps1 `
  -File apps/admin-web/e2e/visual/specs-story/tokens.spec.ts `
  -Find 'caret: "hide",' `
  -Replace 'caret: "hide", mask: [page.locator("body")],' `
  -TestCommand 'pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts --grep "story-semantics-light"' `
  -Testplan docs/tests/UI-42-testplan.md -Id NC-2
```

- **NC-1 chứng minh** phép so ảnh **route** thật sự so pixel (thêm `main` vào mask ⇒ cả vùng nội dung bị tô ⇒ vượt `0.001` ⇒ đỏ).
  File `01-tinh.spec.ts:44` đã commit, `Find` xuất hiện **đúng 1 lần**.
- **NC-2 chứng minh** phép so ảnh **story** thật sự so pixel (mask `body` ⇒ toàn ảnh bị tô ⇒ lệch `story-semantics-light.png` ⇒ đỏ).
  File `specs-story/tokens.spec.ts` đã commit, `Find` (`caret: "hide",`) xuất hiện **đúng 1 lần**.
- Sau mỗi lượt, `git diff` phải xác nhận tệp nguồn **về nguyên trạng** (script tự kiểm qua `git status`).

**Ảnh thay đổi (chính xác — `git status --porcelain __screenshots__/`):**

| Loại | Tệp | Ghi chú |
|---|---|---|
| Sửa (route M-15) | `16-customer-list.png` | pill tab active + chữ `--brand` `#0C83FF` hiện đúng (ảnh **duy nhất** `--update -g "16…"`) |
| Sửa (route M-15) | `17-customer-detail.png` | 5 tab `--brand` + nhãn/chữ form hiện đúng (ảnh **duy nhất** `--update -g "17…"`) |
| Mới (story) | `story-compare.png` · `story-semantics-light.png` · `story-semantics-dark.png` · `story-density.png` · `story-typescale.png` | ảnh tối/compact/story — **không** thuộc 27 ảnh sáng |
| Retest P1 dark (`U42-3`) | `story-semantics-dark.png` | sinh lại **1 lần** (`--update-snapshots -g "story-semantics-dark"`, **1 passed** 2.6 s) ⇒ **byte-identical, KHÔNG đổi** (`git status __screenshots__/` sạch; `Compare/Density/TypeScale/Semantics-light` cũng không đổi) — ô `--badge-count-bg-aa` nằm dưới màn 900px, token canh bởi contrast + ui test, **không** bởi ảnh |
| **Không** đổi | `18-settings-staff.png` + 24 ảnh route còn lại | `#18` dưới ngưỡng `0.001`; 5 route `#3/#8/#9/#23/#24` về 0 px sau `D-346` |

**Tệp harness thêm/sửa (vùng QA, `apps/admin-web/e2e/**` + `docs/tests/**`):**
`e2e/visual/support/storybook-server.mjs` (mới) · `e2e/visual/playwright.story.config.ts` (mới) ·
`e2e/visual/specs-story/tokens.spec.ts` (mới) · `docs/tests/UI-42-testplan.md` (mới) · 2 PNG route sửa + 5 PNG story mới.
**Không** sửa mã sản phẩm, `packages/ui/src/**`, `docs/ui/**`, root `playwright.config.ts`.

## Negative control
| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-11-29 | NC-1 | apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:44 | page.locator("main .grid.grid-cols-4"), -> page.locator("main .grid.grid-cols-4"), page.locator("main"), | pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --project=visual --grep "#3 dashboard" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-2 | apps/admin-web/e2e/visual/specs-story/tokens.spec.ts:111 | caret: "hide", -> caret: "hide", mask: [page.locator("body")], | pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts --grep "story-semantics-light" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

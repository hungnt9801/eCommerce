# Review code `UI-51` — WP-51 · `U51-3` (U3 kiểm: bật theme tối app-wide + gỡ nốt `.nh-card` + audit 27 route × axe + E2E Radix)

- **Nhánh:** `feat/ui-wp51-quan-tri` · **base** `87cf117^` (đỉnh `U51-2` = `58590d7`) · **head** `a5d262e` (N178)
- **Diff phiên:** `git diff 87cf117^ HEAD` = **28 tệp, +532 / −83** (0 migration, 0 `.cs`). Trong đó **427 dòng là artifact kiểm** (ma trận axe `07-matrix.spec.ts` 295 + `UI-51-a11y.md` 132); **mã thực ~188 dòng** ⇒ trong ngưỡng K-04 (~600 dòng mã, `D-216` cho chuỗi WP UI).
- **SRS:** [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §18.2 (ESLint L1–L5) · §18.3 (gỡ `.nh-*`, `D-397`/`D-401`) · §18.4 (audit 27 route, cơ chế theme tối) · §18.7 (điều kiện xanh).
- **Quyết định áp:** `D-397` (giữ `.nh-card` ở `U51-2`, migrate ở `U51-3`) · `D-398` · `D-400` · `D-401` (bù hình học 0 pixel) · `D-402` (6 ảnh đỏ là drift `U51-2`; chốt (a) sửa hình học phía app, không rebaseline).
- **Artifact cùng phiên:** testplan [`docs/tests/UI-51-testplan.md`](../tests/UI-51-testplan.md) (qa, **chưa commit**) · a11y [`docs/reviews/UI-51-a11y.md`](UI-51-a11y.md) (**PASS · P1=0**).
- **Phạm vi tầng (K-06):** UI thuần trình bày — **0** domain/app-service/endpoint/DTO/migration. Tầng `200·401·403`, tiền/tồn (B), multi-tenant (C) **không áp dụng**; vẫn soi token/PII/ranh giới RSC.

## Cổng tự chạy trong vai (số thật, không tin lời vai khác)

| Lệnh | Kết quả |
|---|---|
| `pnpm -C apps/admin-web test` | **162/162** (10 tệp) exit 0 — không giảm |
| `pnpm -C packages/ui test` | **893/893** (100 tệp) exit 0 — `theme.test.ts` 9 ca xanh |
| `pnpm -C apps/admin-web lint` | exit 0 — **0 error / 1 warning** có sẵn (`e2e/tests/08-xuat-csv.spec.ts:3`, ngoài delta) |
| `pnpm -C apps/admin-web typecheck` | exit 0 |
| `pnpm -C packages/ui lint` | exit 0 (`--max-warnings=0`) |
| `pnpm -C packages/ui typecheck` | exit 0 |
| hex/rgb thêm vào `*.tsx` của diff | **0** |
| `nh-(card\|btn\|input\|table)` trong `apps/admin-web/app` + `components` | **0** (grep exit 1) |
| `.cs` / `*/Migrations/*` / `schema.d.ts` / `pnpm-lock.yaml` / `package.json` đổi | **rỗng** (0 tệp) |
| `e2e/visual/__screenshots__/` đổi | **rỗng** (không rebaseline) |
| artifact ma trận `axe-matrix-summary.json` | `taoLuc 2026-12-03T03:45:56Z` · **108 lượt** (27 route × 4) · `soRouteBoQua=0` · `critical=0` · `p1(critical+serious)=20` kế thừa |

> **Tuyên bố vai:** `rev` chạy được `lint/typecheck/test` nhưng **không** chạy được Playwright/axe (guard `read+test`). Số axe/ảnh/E2E dẫn artifact QA cùng phiên N178 và testplan; không claim đã tự đo Playwright.

## Đã kiểm (D1–D8 · `ui-pipeline` §2)

| # | Kết quả | Bằng chứng máy |
|---|---|---|
| **D1** component dùng chung ở `packages/ui` | **ĐẠT** | 8 chỗ `div.nh-card` → `Card` của `@ecommerce/ui` (`bill/print/page.tsx:88`, `pos/bill/page.tsx:42`, `PosTerminal.tsx:119,123`, `CartPanel.tsx:127`, `CashSessionBar.tsx:93`, `ProductSearchPanel.tsx:218`); app **không** định nghĩa lại primitive. |
| **D2** chỉ token (0 hex/rgb) | **ĐẠT** | `git diff … \| grep -cE '^\+.*(#[0-9a-fA-F]{3,8}\|rgba?\()'` → **0**. `style` mới chỉ `var(--border)`/`var(--radius)` + px bù hình học (`display`, bề rộng) — đúng `D-402` (D2 chỉ cấm hex/rgb). |
| **D3** story/test/axe cho component đổi | **ĐẠT (không cần story mới)** | `packages/ui` chỉ đổi `theme.ts` (cờ), `theme.test.ts` (kỳ vọng), `theme.css` (**chỉ comment header**, 0 token đổi) — **không** đổi primitive/pattern ⇒ không cần story. `theme.test.ts`: `DARK_THEME_ENABLED = true`, `resolveTheme("dark") → "dark"`, `resolveTheme("dark", false) → "light"` (đường lùi). |
| **D4** i18n `vi`=`en` | **ĐẠT** | Không thêm chuỗi hiển thị mới; testplan ghi `check:i18n` **1661 = 1661** đo N178 (kế thừa, 0 khoá mới trong diff). |
| **D5** giữ `data-testid`/URL/query/thứ tự | **ĐẠT** | `data-testid` cũ giữ (`bill-print` chuyển sang `Card`); **thêm** `data-testid="pos-cash-session"` (`CashSessionBar.tsx:94`); selector E2E `04-ban-le:41` đổi `.nh-card` → testid là bước **được hoạch định** `D-397`/`AQ1(a)`, không nới test. 5 `data-pos-*` giữ (ca `ui50-pos` 41/41 xanh). |
| **D6** 0 đổi nghiệp vụ/API/schema | **ĐẠT** | 0 lời gọi API đổi; `schema.d.ts` **0 diff**; `Card` render `div` (mặc định `as="div"`) ⇒ DOM/semantic giữ; `aria-busy` chuyển tiếp qua `...rest` (`PosTerminal.tsx:119`). |
| **D7** 0 gói mới | **ĐẠT** | `package.json` + `pnpm-lock.yaml` **0 diff** (exit 0). `@ecommerce/ui/theme.css` đã có trong `exports` (`packages/ui/package.json`) — không thêm phụ thuộc. |
| **D8** ngân sách bundle | **Chưa đo trực tiếp** | Delta là CSS token (`theme.css` ~vài KB) + import `Card` (primitive **đã** có trong bundle qua `StatCard`/`FilterBar`); không thêm chunk JS mới. Ngân sách 261 KiB (`D-361`) không bị ảnh hưởng đáng kể; `U51-4` đo lại bằng `kiem-ngan-sach-bundle.ps1`. |

### Bất biến & rủi ro ngoài UI

| Hạng mục | Kết quả |
|---|---|
| Tiền/tồn kho/máy trạng thái | **Không chạm** — 0 `.cs`, 0 domain/app-service; diff chỉ `apps/admin-web` + `packages/ui/src/{lib,tokens}`. |
| Multi-tenant / `[Authorize]` | **Không chạm** — 0 endpoint/DTO. |
| Migration | **0** — không `Migrations/`, không `DbMigrator`. |
| `.nh-card` còn sót | **0** trong `app`/`components` (grep exit 1); chỉ còn **comment lịch sử** ở `e2e/visual/specs/02-dong.spec.ts:190,216` và `07-matrix.spec.ts:5` — không chặn. |
| Nền/viền `Card` vs `.nh-card` | Tương đương: `--surface-card ≡ --surface`, `--border-card ≡ --border` cả 2 theme (`tokens.css:64-83`, `theme.css:13-25`) ⇒ không đổi màu, chỉ đổi hình học (đã bù `shadow-none!`/`p-*!`). |
| Rò rỉ token/secret phía client | **Không** — không thêm lời gọi API/log; theme đọc cookie server-side ở root layout (`app/layout.tsx:39,44`). |
| E2E không nới | **ĐẠT** — 0 dòng `-*` chứa `data-testid`/`timeout`/`expect`; không `timeout`, không `.only`; `03-nhap-kho` vẫn `expect(chonKho).toContainText(...)` sau thao tác bàn phím; `04-ban-le` vẫn click "Mở ca" + assert ca thật. |

## Dò code bằng đồ thị (theo vai REV)

- **graph:** `mcp__codegraph__codegraph_explore "Card primitive props padding className ui-card shadow"` → `Card` (`packages/ui/src/primitives/Card/Card.tsx:18-38`) nhận `padding?: "md"|"none"`, render `.ui-card` + `.ui-card--flush` (padding 0), chuyển tiếp `...rest` ⇒ `data-testid`/`aria-busy` giữ; `Card.css:3-16` `--surface-card`/`--border-card` + `--shadow-sm`, `.ui-card--flush{padding:0}` ⇒ 8 chỗ thay `div.nh-card` **không** đổi DOM/semantic, chỉ cần bù `p-*!`/`shadow-none!`.
- **graph:** `mcp__codegraph__codegraph_explore "SelectTrigger ui-select__trigger style display width SelectContent"` → `SelectTrigger` (`Select.tsx:62-78`) chuyển tiếp `className`/`...rest` xuống `RadixSelect.Trigger` ⇒ `style={{ display:"block" }}` inline **thắng** `.ui-select__trigger{display:inline-flex}` (`Select.css:3-4`) — cơ chế bù hình học của `D-402` đúng như đặc tả.
- Hệ quả CSS: primitive CSS (`.ui-card`, `.ui-select__trigger`) là CSS **unlayered**, thắng utility Tailwind ở `@layer utilities` cùng specificity ⇒ các `p-6!`/`shadow-none!` **bắt buộc** dùng `!important` để bù; hiện đúng (xem P3-2 về độ bền).

## Kiểm thật các thay đổi phiên này

| Commit | Nội dung | Kết luận |
|---|---|---|
| `87cf117` | `globals.css:3` `@import "@ecommerce/ui/theme.css"`; `theme.ts:17` `DARK_THEME_ENABLED = true`; 8 `.nh-card` → `Card padding="none"` + `p-*!`/`shadow-none!`; xoá `.nh-card`, `@media print` `.nh-card` → `.ui-card`; bù hình học 5 tệp filter/table; `04-ban-le` selector → `pos-cash-session`; `01-tinh` mask `.ui-select__trigger`; `D-402` | **Hợp lệ.** Theme tối chỉ kích hoạt khi cookie `nh-theme=dark` ⇒ ảnh sáng 0 px; `Card`/`Select` chuyển tiếp prop đúng. |
| `14ef20d` | `07-matrix.spec.ts` — 108 lượt axe 27 route × {light,dark} × {vi,en}; harness `toHaveAttribute("data-theme")`/`("lang")` trước khi tin số liệu; ghi `.run/axe-matrix-summary.json` (gitignored) | **Hợp lệ.** Không fail-open ở harness: sai theme/locale ⇒ **đỏ**; artifact đĩa khớp (108 lượt, 0 bỏ qua). |
| `a5d262e` | `03-nhap-kho` đổi `selectOption` → Radix combobox (click trigger + focus option + Enter) + assert `toContainText`; thêm `UI-51-a11y.md` (PASS, P1=0) | **Hợp lệ.** Thao tác người dùng thật, không skip/nới; a11y PASS P1=0 (P2 nợ có sẵn). |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Tiêu chí | Cách sửa |
|---|---|---|---|---|---|
| P3-1 | P3 | `docs/tests/UI-51-testplan.md` §0, §4.6 | Testplan trỏ tên cũ UI-51-rev.md; artifact thật theo `ui-pipeline` §0 là `UI-51-review.md` ⇒ tham chiếu lệch tên sau khi phiên đóng. | Nhất quán tên artifact | `qa`: sửa tham chiếu thành `UI-51-review.md` (không sửa tên tệp review). |
| P3-2 | P3 | `apps/admin-web/components/pos/*`, `app/[business]/{pos,inventory}/**` (8 chỗ `Card padding="none"` + `p-*!`/`shadow-none!`) | Bù hình học dựa vào `!important` của Tailwind để đè CSS primitive **unlayered**; nếu `packages/ui` chuyển CSS vào `@layer components` hoặc Tailwind đổi cách xử lý `!` thì `p-*!`/`shadow-none!` có thể thôi thắng ⇒ lệch pixel âm thầm. Hiện **đúng** (đã kiểm cơ chế qua đồ thị + CSS). | `D-401` (0 pixel) bền vững | `fe`/`ds`: ghi comment ở `globals.css` hoặc `Card` rằng bù `!` phụ thuộc thứ tự layer; cân nhắc `Card` prop `flush` không shadow (additive) nếu `ds` mở `packages/ui` (cần `D-xx`). |
| P3-3 | P3 | `apps/admin-web/e2e/visual/specs/07-matrix.spec.ts:174` | `test.skip(true, lyDo)` khi fixture động thiếu ⇒ phạm vi audit (108 lượt) có thể **giảm âm thầm**; có ghi `boQua` nhưng **không** assert số route/lượt kỳ vọng ⇒ artifact vẫn "xanh" dù thiếu route. | `01` §18.4 (27 route) + K-01 test integrity | `qa`: assert `soRouteBoQua === 0` (hoặc `routes.length === 108`) ở `afterAll` khi chạy CI, hoặc fail khi fixture thiếu; giữ `boQua` cho chạy cục bộ. |
| P3-4 | P3 | `apps/admin-web/components/shell/ShellChrome.tsx:156-157` → `UserMenu.tsx:115-135` | Công tắc theme vẫn `themeEnabled={false}` dù `DARK_THEME_ENABLED=true`; theme tối chỉ vào bằng cookie, menu hiển thị cứng "Sáng" khi cookie đang `dark` ⇒ trạng thái UI không khớp thực tế. Không phải lỗi AA (a11y A-07). | Hạn chế UI (BR-17) | `fe`: lấy `theme` thật từ `getThemeState` + nối `setThemeAction`, bật `themeEnabled`. |
| P3-5 | P3 | `apps/admin-web/components/shell/ThemeDensityControls.tsx` (N77, `D-346`) | Component **dead code** có chủ đích vẫn nằm trong cây; `U51-2` đã đổi `<button>`→`Button` để qua L1 nhưng chưa gỡ. Không do N178, ngoài delta. | Dọn mã chết | `fe`/`ds`: gỡ hoặc ghi `D-xx` giữ lại nếu còn kế hoạch dùng. |
| P3-6 | P3 | `BillTable.tsx:532,548,567,587,600` · `StockBalancesView.tsx:133,145` · `InventoryReportView.tsx:299` | `borderRadius: "var(--radius)"` inline trùng với `ui-input` (đã có `border-radius: var(--radius)`); dư thừa, không hại. | Vệ sinh hình học | `fe`: bỏ `borderRadius` inline (giữ `display`/`width`/`paddingInline`/`borderColor`). |

### Nợ môi trường (KHÔNG phải lỗi mã — không rebaseline)

- **#8 `08-inventory-bill` đỏ 3 142 px** do **DB drift** (`Tất cả 425→801`, `Nháp 0→1`, `Đã ghi sổ 425→800`); `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` **rỗng** ⇒ ảnh chuẩn **không** đổi. Cùng lớp `D-364`/`D-396`; chờ DB tất định (`U42-4`/`U51-4`) hoặc người quyết rebaseline có kiểm soát. **5 ảnh #5/#9/#19/#20/#24 đã về 0 px** nhờ `D-402(a)`.
- **Story axe là bằng chứng kế thừa** (`taoLuc` cũ hơn `87cf117`) — a11y A-08; `qa` chạy lại sau merge.

### Chờ ORCH xác nhận (không chặn verdict mã)

1. **Negative control:** testplan mục "Negative control" mới có kế hoạch `NC-UI51-1…3`, **chưa có dòng `exit N`** ⇒ **chờ ORCH chạy** `tools/agents/negative-control.ps1` (đột biến `DARK_THEME_ENABLED`, hạ luật L1–L5, trả `Card`→`div.nh-card`) rồi append bằng chứng.
2. **Testplan chưa commit:** `docs/tests/UI-51-testplan.md` đang `??` (untracked) — ORCH commit cùng phiên.
3. **`-DayDu` / Playwright / axe** không chạy trong vai `rev` (guard); dẫn artifact QA N178 + `U51-4`.

## Kết luận

- **P1 = 0.** Không có lỗi tiền/tồn kho/quyền/bảo mật/idempotency/migration; **0** `.cs`, **0** migration, `schema.d.ts` + `package.json` + `pnpm-lock.yaml` **0 diff**; ảnh chuẩn **không** đổi.
- Theme tối bật đúng cơ chế (`globals.css:3` import + `theme.ts:17` cờ), harness ma trận **108/108** đúng `data-theme`/`lang`, `critical=0`; 8 `.nh-card` migrate `Card` giữ DOM/semantic qua chuyển tiếp `...rest`; bù hình học `D-402` đúng token + px được phép.
- Test không nới: admin **162/162**, ui **893/893**, lint 0 error, typecheck 0.
- **P3 = 6** (tên artifact, độ bền `!`-comp, skip ma trận, công tắc theme tắt, dead code, `borderRadius` dư) — có chủ, không chặn merge. Nợ môi trường `#8` DB drift + negative control/testplan chờ ORCH như trên.

VERDICT: PASS

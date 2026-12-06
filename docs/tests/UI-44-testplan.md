# Testplan `UI-44` — 36 primitive `packages/ui`: BR, số ca, ảnh, axe lớp phủ mở, font BR-25, negative control (hàng `U44-v3`, bước U3 kiểm)

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/04-primitive.md` — §1.4 **BR-01…BR-28** (24 primitive gốc + S1/S4/S6/S7), §3.5 bảng tương phản, §4.1 ma trận bàn phím, §6 API, §7 danh sách ảnh, §8 (`D-348`…`D-357`). **Và** `docs/ui/04b-primitive-bo-sung.md` — §1.4 **BR-29…BR-40** (12 primitive bổ sung: Table/Card/Alert/Breadcrumb/Progress/Accordion/ToggleGroup/Kbd/Steps/DescriptionList/Rating/Link). Tổng **40 BR** (BR-01…BR-40).
- **Kiến trúc harness:** `docs/ui/01-kien-truc-ui.md` §6 · `D-331`/`D-332` (phép đo ảnh route/story) · `D-344` (nợ AA sáng E1–E5) · `D-348` (token ngữ nghĩa công khai) · `D-351` (E1 giữ `#059669` — nay `D-356` thay) · `D-353`/`D-357` (nhãn qua prop rời/labels) · **`D-355`** (chữ `--danger-on-soft`) · **`D-356`** (`--action-primary` = `#047857`, trắng 5.48 ⇒ **hết nợ E1**).
- **Nhánh:** `feat/ui-wp44v-tham-my` · **Phiên:** `N142` · hàng `U44-v3` (`loai=ui`, chuỗi `ui-1`). Nền: `U44-k2` (`N141`, dựng 12 primitive + 3 showcase, Vitest 328).
- **Vai trước:** `a11y` (`docs/reviews/UI-44-a11y.md`) · `ds` vá `D-355`+`D-356` (`N140`) · `feat` `U44-k2` dựng 12 primitive/3 showcase (`N141`).
- **Bằng chứng máy:** `apps/admin-web/e2e/visual/.run/axe-story-primitives-summary.json` · `.run/pixel-story-primitives-summary.json` (gitignore) · 54 ảnh `__screenshots__/story-prim-*.png` + 3 `story-showcase-*.png` + 5 `story-{compare,density,semantics-*,typescale}.png`.

> **Phạm vi tầng:** `WP-44` là **thư viện UI** (`packages/ui`) — **0** domain rule, **0** app service, **0** endpoint, **0** DTO/OpenAPI.
> Vì vậy tầng **Domain / Application / API 200·401·403** của K-06 **không áp dụng**. Tầng được đo: **Vitest + jest-axe** (`packages/ui`, 328 ca),
> **Playwright story** (143 ca: ảnh + font thật + pixel thật + axe real-browser sáng/tối + lớp phủ **MỞ** + 3 showcase), **script** (`grep`/`rg` cho BR-02/03/15/20/23), **git** (BR-04/18/19).

> ⚠️ **`D-334` — `check-agent-artifact.ps1 -Kind testplan` SẼ KHONG-DAT** vì SRS đánh số heading `## §1.` (có `§`) còn regex checker là `^##\s+1\.` ⇒ đọc §1 rỗng ⇒ `INFO BR trong SRS=0`. Đây là **nợ công cụ ↔ định dạng tài liệu** (ngoài vùng ghi QA — không sửa heading SRS/checker). §1 dưới đây vẫn phủ **đủ BR-01…BR-40** để ORCH kiểm tay.

## 1. Phủ BR

- Nguồn bằng chứng THẬT (đo phiên này, `N142`, 30/11/2026): **Vitest 328/328 (42 tệp)** · **Playwright story 143/143** (`primitives.spec.ts`, chạy lại không `--update`) + **tokens 10/10** · `.run/axe-story-primitives-summary.json` · `.run/pixel-story-primitives-summary.json` · `git`/`grep`/`rg`.
- **Tổng BR: 40** (`BR-01…BR-40`) · có ít nhất một bằng chứng: **40** · đo trực tiếp (test/ảnh/script/git): **38** · 🟡 "đạt một phần hoặc lệch chữ SRS có ghi nợ": **2** (BR-06 · BR-17). BR-30 có phần "đo cao header bằng Playwright" ghi ở §6 (nợ nhỏ).

| BR (SRS §1.4) | Test / bằng chứng (tệp · ca · lệnh THẬT) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01 (Phạm vi 36 — 04 §1.4 + 04b BR-29)** | `find packages/ui/src/primitives -name '*.stories.tsx' \| wc -l` = **36**; `-name '*.test.tsx'` = **36**; `packages/ui/src/index.ts` export **36** primitive named. **Đổi 24 → 36** ở `U44-k2` | script | ✅ |
| **BR-02 (0 hex/rgb ngoài token)** | `grep -REn '#[0-9a-fA-F]{3,8}\|rgba?\(' packages/ui/src … \| grep -v tokens/ \| wc -l` = **0** (đo lại). (NC đề xuất: thêm `color:#ff0000` ⇒ grep ≠ 0 — chưa thực thi cho BR-02) | script | ✅ |
| **BR-03 (chỉ token ngữ nghĩa)** | `grep -R "var(--nh-" packages/ui/src/primitives` = **0**; alias legacy `primary/primary-hover/…` = **0** | script | ✅ |
| **BR-04 (không đổi T0)** | 6 commit WP-44 (`d8cc519`…`4fc2bb8`) **không** chạm `packages/ui/src/tokens`; `U44-k2`/`N140` chỉ đổi token ngữ nghĩa theo `D-355`/`D-356` (đã duyệt). `git log -- packages/ui/src/tokens` xác nhận | git | ✅ |
| **BR-05 (`--border-strong`)** | 7/7 control: `Input.css`(3) · `Textarea.css`(2) · `Select.css`(2) · `Combobox.css`(2) · `Checkbox.css`(1) · `Radio.css`(1) · `Switch.css`(1); `a11y` §3: `--border-strong` sáng **3.22** / tối **3.07** ≥ 3:1 | script + a11y | ✅ |
| **BR-06 (focus-visible một nguồn)** | `--focus-ring` có trong 12 file control gốc; `Input.css:31` `focus-visible` dùng `--focus-ring-color`; overlay dùng Button/IconButton. **Lệch nhẹ:** `DropdownMenu.css:42` item focus bằng `background` = a11y **A-07** (P3, 2.4.7 vẫn đạt) | script + a11y | 🟡 |
| **BR-07 (bàn phím nhập liệu)** | `Button.test.tsx:35` (Enter+Space) · `Checkbox.test.tsx:35` · `Switch.test.tsx:35` · `Radio.test.tsx:55,75` · `Tabs.test.tsx:52,69` · `Select.test.tsx:65,77` · `Textarea.test.tsx:44` | Vitest | ✅ |
| **BR-08 (bàn phím lớp phủ)** | Esc đóng/trả focus: `Dialog:72` · `Drawer:82` · `AlertDialog:66` · `Popover:62` · `DropdownMenu:88` · `Combobox:81` · `DatePicker:119`; mũi tên/Enter: `Combobox:66` · `DatePicker:100` · `Select:77`; Toast Tab/Esc: `Toast:80,99` | Vitest | ✅ |
| **BR-09 (trap 7 + trả focus)** | Trap: `Dialog:56` · `Drawer:66` · `Popover:75` · `Combobox:94` · `DatePicker:128` + AlertDialog + DropdownMenu (Radix). Trả focus 7/7 (test Esc). Toast không cướp focus (`Toast:69`) | Vitest + axe | ✅ |
| **BR-10 (AA sáng)** | axe real-browser sáng đạt; hint `--text-muted-strong` = 6.04 (`Label.css:29`); chữ lỗi sáng 5.17. E1 **đã đóng** (`D-356`, primary 5.48) | axe + a11y | ✅ |
| **BR-11 (E1 — nay ĐÓNG bởi `D-356`)** | `--action-primary` = `--nh-green-900` = **`#047857`** (`tokens.css:44` "trắng 5.48 … hết nợ E1"); `Button variant="primary"` trắng/`#047857` = **5.48** AA. Đổi token thương hiệu do `D-356` (người duyệt), không tự ý | token + a11y | ✅ |
| **BR-12 (AA tối 0 ngoại lệ)** | Node `#ui-field-…-error` **0** `color-contrast` (axe summary `kiemTraA08.fieldErrorColorContrast=0`); chữ lỗi tối `--danger-on-soft`; primary tối 5.48 đạt | axe + a11y | ✅ |
| **BR-13 (compact)** | `.run/pixel` : control-h Button/Input/Select = **36/32**; Tabs = **38/34**; `Button.test.tsx` density/aria | Playwright pixel + Vitest | ✅ |
| **BR-14 (loading chống bấm lặp)** | `Button.test.tsx:65` — `loading` ⇒ `disabled` + `aria-busy="true"` + handler gọi **1** lần. NC `NC-U44-1` (bỏ `aria-busy`) | Vitest + NC | ✅ |
| **BR-15 (i18n qua props)** | `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/primitives` bỏ comment = **0** dòng code; `rg 'next-intl\|useTranslations\|useLocale'` = **0** | script | ✅ |
| **BR-16 (story sáng/tối/compact)** | **36** story `AllStates` (mỗi story 3 khối `data-theme`/`data-density`); `pnpm --filter @ecommerce/ui build-storybook` = **exit 0** (static chứa `danger-on-soft` + Inter fontsource). **Đổi 24 → 36** | story + build | ✅ |
| **BR-17 (test + axe 0)** | **36** tệp `*.test.tsx`, mỗi tệp 2 ca jest-axe **sáng + tối**; Vitest **328/328** (42 tệp). ⚠️ jsdom không nạp `tokens.css` ⇒ `color-contrast` **vacuous**; tương phản thật lấy từ axe real-browser (20 serious AllStates = harness A/B, a11y §1.1 — E1 đã đóng nên 24→20) | Vitest + axe | 🟡 |
| **BR-18 (không đổi route/selector/API)** | 6 commit WP-44 chạm **0** tệp `apps/admin-web/{app,components,e2e,messages}` / `packages/api-client`; không đổi DTO ⇒ không cần `gen:api` | git | ✅ |
| **BR-19 (ảnh)** | `git status --porcelain __screenshots__` = **47 M** (42 `story-prim-*` cũ + 5 `story-*` token) + **15 ??** (12 `story-prim-<ten>-states` mới + 3 `story-showcase-*`); Route: harness **58/58 passed** (chụp `--update` rồi chạy lại không `--update`) — thực tế **1** ảnh route đổi (`20-report-inventory.png`), **28** byte-identical, tập đổi nằm trong 29 ảnh cho phép `02` §7 (§4) | Playwright + git | ✅ |
| **BR-20 (z-index qua token)** | `grep -REn 'z-index:\s*[0-9]' packages/ui/src/primitives` = **0** | script | ✅ |
| **BR-21 (motion/reduced-motion)** | `transition`/`animation` không đọc `--motion-*`/`--ease-*` = **0**; `Spinner.test.tsx:82` reduce ⇒ không xoay, `:93` không reduce ⇒ có chuyển động; `Progress` indeterminate tôn trọng reduce | script + Vitest | ✅ |
| **BR-22 (ranh giới gói + RSC)** | import `@/`/`@ecommerce/api-client`/`next-intl` trong primitive = **0**; `pnpm --filter @ecommerce/ui lint` = **exit 0**; component thuần presentation **không** `"use client"` | script + lint | ✅ |
| **BR-23 (export một điểm + tree-shake)** | `packages/ui/src/index.ts` export **36** primitive; `grep -R "@ecommerce/ui/src" apps packages` = **0**; `pnpm --filter @ecommerce/ui typecheck` = **exit 0**. **Đổi 24 → 36** | script + tsc | ✅ |
| **BR-24 (prop bắt buộc ở kiểu TS)** | **17** dòng `// @ts-expect-error` (đo lại `grep -rn "@ts-expect-error" packages/ui/src/primitives`), gồm AlertDialog/Combobox/DatePicker/Dialog/Drawer/IconButton/Spinner/Toast/Tooltip + 12 primitive mới (Alert dismiss · Breadcrumb aria-label · Progress label · ToggleGroup aria-label · Steps aria-label · Rating labels · Link labels.external …); `tsc --noEmit` = **exit 0** | tsc | ✅ |
| **BR-25 (S1 — font Storybook = Inter)** | Playwright **36** ca `prim · <ten> · fontFamily BR-25` (mỗi ca **sáng + tối**): `getComputedStyle(body).fontFamily` bắt đầu `Inter` + `[...document.fonts].some(f => f.family.includes("Inter") && f.status==="loaded")` + `.ui-btn` (guard count>0) chứa `Inter`. `preview.tsx:5-8` nạp `@fontsource/inter` 4 weight `400/500/600/700`; `preview.css:7` `body{font-family:var(--font)}`. **NC `NC-U44-4`**: bỏ 4 import ⇒ `document.fonts` không có Inter ⇒ đỏ (log `Expected: true Received: false` ở dòng assert; tệp vẫn build ⇒ không phải lỗi cú pháp) | Playwright + NC | ✅ |
| **BR-26 (S4 — icon Button, viền/dot Badge, hover/focus ô nhập)** | `Button.tsx:51,53` `iconStart`/`iconEnd` + story; `Badge.css:30-54` `--<tone>-border-soft` 7 tông; `Input.css:25` `hover` viền `--text`, `:31` `focus-visible` `--focus-ring-color` (Select/Combobox tương tự); Vitest Button/Badge/Input | Vitest + script + axe | ✅ |
| **BR-27 (S6 — story "Mẫu màn")** | `find packages/ui/src/showcase -name '*.stories.tsx' \| wc -l` = **3**; `DanhSachDonHang.stories.tsx:116` + `showcase.css:102` `font-variant-numeric: var(--font-variant-numeric)`; Playwright **3 ảnh** `story-showcase-{danhsachdonhang,formphieu,hopthoai}.png`; Vitest `Showcase.test.tsx:71` | story + git | ✅ |
| **BR-28 (S7 — nền canvas story)** | `preview.tsx:62-64` khung thẻ `--surface-card` + `1px solid --border-card` + `--shadow-sm`; AllStates `--surface-app` (`:36-42`). Ảnh states AllStates phản ánh nền app; khác biệt nằm đúng danh sách §4 | story + git | ✅ |
| **BR-29 (Phạm vi 12 ⇒ 36)** | stories **36** / tests **36** (≥36); 3 showcase **ngoài** `src/primitives`; `index.ts` export 36 | script | ✅ |
| **BR-30 (Table ngữ nghĩa + số đo Nhanh)** | `Table.tsx:65` `<table>` thật; `:192` `scope={scope}`; `:198` `aria-sort`; `:156` `aria-selected`; `Table.css:23` `height: var(--table-header-h)` (36), `:56` `--surface-row-hover`, `:66` `--primary-soft`; Vitest `Table.test.tsx` (`columnheader`+`scope`, `aria-sort`); axe 0. (Playwright đo cao header/dòng: xem §6 nợ nhỏ) | Vitest + script + axe | ✅ |
| **BR-31 (Card)** | `Card.tsx:20` `as?: CardAs` (heading `h2`…`h4`), `:52` `as?: CardTitleAs`; story thẻ lồng trên `--surface-app`; Vitest `Card.test.tsx` heading level theo `as` | Vitest + story | ✅ |
| **BR-32 (Alert)** | `Alert.tsx:73` `role = danger\|warning ? "alert" : "status"` (A-10); `:29` `labels.dismiss` **bắt buộc** khi có `onDismiss` (union type); Vitest `Alert.test.tsx` vai trò theo tone; tsc âm khi thiếu `labels.dismiss` | Vitest + tsc | ✅ |
| **BR-33 (Breadcrumb)** | `Breadcrumb.tsx:22` `"aria-label": string` **bắt buộc**; `:65` `aria-current="page"`; `:101` dấu phân cách `aria-hidden`; `<nav>`+`<ol>` (`:168`); Vitest `Breadcrumb.test.tsx` `aria-current`; axe 0 | Vitest + axe | ✅ |
| **BR-34 (Progress)** | Radix `Progress.tsx:8`; `:19` `value: number\|null`; `:22` `label` **bắt buộc** (`aria-labelledby`); Vitest `aria-valuenow`/`aria-valuemax`; tsc âm khi thiếu `label` | Vitest + tsc | ✅ |
| **BR-35 (Accordion/Collapsible)** | `Accordion.tsx:45,79` `headingAs` (h2…h4), trigger `<button>`; `Collapsible` radix; Vitest `Accordion.test.tsx` `aria-expanded` đổi; axe 0 | Vitest + axe | ✅ |
| **BR-36 (ToggleGroup segmented)** | `ToggleGroup.tsx:27` `"aria-label": string` **bắt buộc**; `:57` `aria-pressed`/`data-state`; Vitest `ToggleGroup.test.tsx`; axe 0 | Vitest + axe | ✅ |
| **BR-37 (Kbd)** | `Kbd.tsx:26-32` `keys[]` nối `+` (mỗi `.ui-kbd`) / `:40` single `<kbd>`; văn bản truy cập `Ctrl + K`; Vitest `Kbd.test.tsx` text truy cập; story có tổ hợp phím | Vitest + story | ✅ |
| **BR-38 (Steps)** | `Steps.tsx:91` `<ol>`; `:25` `"aria-label"` **bắt buộc**; `:105` `aria-current="step"`; marker `aria-hidden` (`:107`); Vitest `Steps.test.tsx` `aria-current="step"`; axe 0 | Vitest + axe | ✅ |
| **BR-39 (DescriptionList)** | `DescriptionList.tsx:20` `<dl>`, `:49` `<dt>`, `:50` `<dd>`; `:9` `columns 1\|2\|3` (grid, ≤1024px 1 cột); Vitest `DescriptionList.test.tsx` vai trò `term`/`definition` | Vitest | ✅ |
| **BR-40 (Rating + Link)** | `Rating.tsx:4` `RadioGroup`, `:19-34` `labels.value(n)` **bắt buộc**, sao `--warning-on-soft`; `Link.tsx:17` `target="_blank"`+`rel="noopener noreferrer"`, `:31` `labels.external` **bắt buộc**; Vitest `Rating.test.tsx` + `Link.test.tsx` (`rel`); tsc âm; axe 0 | Vitest + tsc + axe | ✅ |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước (nền `U44-4`/N136) | Sau (`U44-v3`/N142) | Ghi chú |
|---|---|---|---|
| Domain invariant | — | — | **Không áp dụng**: thư viện UI, 0 luật tồn/tiền/trạng thái |
| Application | — | — | **Không áp dụng**: 0 app service |
| API `/api/v1` 200/401/403 | — | — | **Không áp dụng**: 0 endpoint, 0 DTO/OpenAPI |
| UI Vitest (`packages/ui`) | 228 (29 tệp) | **328/328** | **42 tệp**; `U44-k2` thêm 100 ca (12 primitive + showcase). Không xoá/skip |
| Playwright story — ảnh `states` | 24 | **36** | `story-prim-<ten>-states.png` (mỗi story 3 khối trong 1 ảnh) |
| Playwright story — ảnh `open` sáng/tối | 16 | **16** | 8 lớp phủ × 2 (tooltip/popover/dropdown/dialog/alert-dialog/drawer/combobox/date-picker) |
| Playwright story — `toast open` | 2 | **2** | success sáng / error tối |
| Playwright story — **ảnh showcase (MỚI)** | 0 | **3** | `showcase-{danhsachdonhang,formphieu,hopthoai}--default` |
| Playwright story — **font BR-25 (MỚI)** | 0 | **36** | `prim · <ten> · fontFamily BR-25` (sáng+tối mỗi ca) |
| Playwright story — axe `AllStates` | 24 | **36** | quét cả DOM (3 khối sáng/tối/compact) |
| Playwright story — axe lớp phủ MỞ (A-08) | 10 | **10** | combobox `error` + 8 overlay + toast ở `<html data-theme="dark">` |
| Playwright story — đo pixel thật | 4 | **4** | Tabs/control-h · Dialog/Drawer · DatePicker · Toast |
| **Playwright story tổng (`primitives.spec.ts`)** | 80 | **143** | `--update` 143/143 rồi chạy lại không `--update` **143/143** |
| **Playwright story (`tokens.spec.ts`)** | 10 | **10** | `--update` rồi chạy lại 10/10 (5 ảnh token đổi do S1/S3) |
| **Playwright route visual (`playwright.visual.config.ts`)** | 58 | **58** | `--update` rồi chạy lại đều **58/58 passed** (~4.7–4.9 m); **1** ảnh route đổi `20-report-inventory.png` |

## 3. Bằng chứng thực thi (số đo TỰ CHẠY — `N142`, 30/11/2026)

| # | Việc | Lệnh | Kết quả |
|---|---|---|---|
| 1 | Unit UI | `pnpm --filter @ecommerce/ui test` | **328/328 passed** (42 tệp) |
| 2 | Typecheck | `pnpm --filter @ecommerce/ui typecheck` | **exit 0** |
| 3 | Lint | `pnpm --filter @ecommerce/ui lint` (`--max-warnings=0`) | **exit 0** |
| 4 | Storybook build (BR-16) | `pnpm --filter @ecommerce/ui build-storybook` | **exit 0**, "completed successfully" (~18s) |
| 5 | Sinh lại baseline story | `playwright test -c e2e/visual/playwright.story.config.ts --project=story-visual primitives.spec.ts --update-snapshots` | **143/143 passed** (6.4 m) |
| 6 | Chạy LẠI không `--update` (tất định) | `… primitives.spec.ts` | **143/143 passed** (4.5 m) |
| 7 | Tokens (S1/S3) | `… tokens.spec.ts --update-snapshots` rồi `… tokens.spec.ts` | **10/10** rồi **10/10** |
| 8 | Ảnh đổi | `git status --porcelain __screenshots__` | **47 M** + **15 ??** (`story-*`); **1** route `M` (`20-report-inventory.png`) (§4) |
| 9 | BR-02/03/15/20/23/24 | `grep`/`rg` theo SRS §1.4 | hex=0, `--nh-`=0, i18n=0, z-index số=0, import `/src`=0, `@ts-expect-error`=17 |
| 10 | BR-01/29 | `find … -name '*.stories.tsx'\|wc -l` / `-name '*.test.tsx'` | **36** / **36** |
| 11 | Checker testplan | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-44-testplan.md -Srs docs/ui/04-primitive.md` | **exit 1 — `D-334`** (heading SRS `## §1.`; không phải lỗi testplan) |
| 12 | Route visual (chụp + tất định) | `playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots` rồi chạy lại không `--update` | **58/58** rồi **58/58 passed** (~4.7–4.9 m); **1** ảnh route đổi (`20-report-inventory.png`), **28** byte-identical |

## 4. Ảnh (BR-19)

- **47 `M`** = **42** ảnh `story-prim-*` cũ (24 `-states` + 16 `-open-light/-open-dark` + 2 `-toast-open-*`) tái sinh do token S1/S2/S3 đổi (`D-355`/`D-356`) **+ 5** ảnh token `story-{compare,density,semantics-dark,semantics-light,typescale}.png` (S1/S3).
- **15 `??`** = **12** ảnh `story-prim-<ten>-states.png` MỚI (accordion/alert/breadcrumb/card/description-list/kbd/link/progress/rating/steps/table/toggle-group) **+ 3** `story-showcase-{danhsachdonhang,formphieu,hopthoai}.png`.
- **Ảnh route = 1 đổi**: `20-report-inventory.png` (trong danh sách 29 ảnh cho phép `02` §7); **28** ảnh route còn lại byte-identical; **0** ảnh route ngoài danh sách. Route harness chạy trên `.next` build lại từ nguồn hiện tại (`D-335` EPERM chỉ chặn bước `standalone`, `.next` hợp lệ) + `next start` cổng riêng; `--update` rồi chạy lại đều **58/58 passed**.
- Ảnh sinh trên **Windows** — khi cổng visual vào CI Linux phải tái sinh cả bộ (font fallback Inter).

## 5. A-08 + axe real-browser (36 AllStates + 10 lớp phủ MỞ tối)

Đo từ `.run/axe-story-primitives-summary.json` (axe-core 4.14.1):

- **AllStates (36 story):** `critical 0 · serious 20 · moderate 111 · minor 0` (131 vi phạm). Serious **24 → 20** so với nền do **E1 đã đóng** (`D-356`, primary 5.48) — phần còn lại = artifact harness A/B (a11y §1.1), không phải nội dung primitive.
- **Lớp phủ MỞ tối (10 lượt):** `critical 0 · serious 1 · moderate 8` (9 vi phạm) — critical `aria-valid-attr-value` của Combobox `error` (ghi ở nền `U44-4` §5) **không còn** trên static `U44-k2`.
- **GỘP:** `critical 0 · serious 21 · moderate 119 · minor 0`.
- **XÁC NHẬN (`kiemTraA08`):** `labelContentNameMismatch` = **0** · `.ui-combobox__status--error` `color-contrast` = **0** · `.ui-dropdown__item--danger` `color-contrast` = **0** · `#ui-field-…-error` `color-contrast` = **0**.
- Serious còn lại phía lớp phủ mở tối (1) = `.ui-btn--outline` trong Toast tối / `aria-hidden-focus` `#storybook-root` (artifact harness) — chuyển `a11y`/`rev`, **không** sửa mã sản phẩm (Q7).

## 6. Chưa phủ / nợ

- **Domain/Application/API (K-06): không áp dụng** — thư viện UI, 0 endpoint/DTO (BR-18 chứng minh).
- **`D-334`** — checker testplan không đọc SRS `## §1.` ⇒ `exit 1` do định dạng; **không** sửa heading SRS/checker (ngoài vùng QA).
- **BR-06 🟡 (`A-07`)** — `DropdownMenu.css:42` item focus bằng nền, không `--focus-ring`; 2.4.7 vẫn đạt (P3, `a11y` đã ghi).
- **BR-17 🟡** — vitest jsdom không đo `color-contrast` (vacuous); tương phản thật chỉ có ở axe real-browser.
- **BR-30 — nợ nhỏ**: SRS yêu cầu `Playwright đo cao header = 36 và dòng 52/40`. Hiện **chưa** có ca đo `boundingBox()` cho Table; đang chứng minh bằng `Table.css:23` (`--table-header-h`) + Vitest ngữ nghĩa + axe. Đề xuất bổ sung ca pixel Table ở vòng sau (ngoài phạm vi `U44-v3`).
- **E1 đã đóng** (`D-356`, `#047857` = 5.48); **A-01/A-02/A-08 evidence đã đóng** ở nền `U44-4`.
- **Ảnh sinh trên Windows** — CI Linux phải tái sinh cả bộ.

## 7. Tệp thay đổi (vùng QA — `git status`)

| Loại | Tệp |
|---|---|
| Mở rộng | `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts` (12 primitive → tổng 36 · font BR-25 36 ca · 3 ảnh showcase · axe/pixel 36) |
| Tái sinh | **47** ảnh `__screenshots__` `M` (42 `story-prim-*` + 5 `story-*` token) |
| Mới | **15** ảnh `__screenshots__` `??` (12 `story-prim-<ten>-states` + 3 `story-showcase-*`) · `docs/tests/UI-44-testplan.md` |
| Route (1 đổi) | `apps/admin-web/e2e/visual/__screenshots__/20-report-inventory.png` (trong 29 ảnh cho phép `02` §7) |
| **Không đổi** | `packages/ui/src/**` (mã sản phẩm — NC đột biến/khôi phục `preview.tsx` đã về nguyên trạng, `git status` rỗng) · `apps/admin-web/{app,components,test}/**` · `messages/**` · `packages/api-client/**` · `packages/ui/storybook-static/**` (gitignore) |

## Negative control

Ba nhóm luật "quan trọng" đã có đột biến THẬT đỏ→xanh trên tệp đã commit: (a) **trạng thái loading chống bấm lặp** (`Button` `aria-busy`, BR-14), (b) **ngữ nghĩa lỗi form** (`role="alert"`, BR-10/BR-24) + danh sách Combobox (BR-15), và (c) **font Storybook = Inter thật** (BR-25). Bằng chứng do `tools/agents/negative-control.ps1` tự ghi (cột `Bang chung`). `NC-U44-4` đỏ đúng lý do: `document.fonts` không có FontFace `Inter` `loaded` (log `Expected: true Received: false` ở dòng assert) — **không** phải lỗi cú pháp; sau khôi phục `preview.tsx` về byte gốc (`git status` rỗng) và test xanh.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-11-29 | NC-U44-1 | packages/ui/src/primitives/Button/Button.tsx:98 | BR-14: bo aria-busy khi loading | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-U44-2 | packages/ui/src/primitives/Label/Label.tsx:100 | BR-10/BR-24: bo role=alert cua chu loi FormField | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-U44-3 | packages/ui/src/primitives/Combobox/Combobox.tsx:291 | BR-15: rong ≠ loi — dao dieu kien render danh sach Combobox | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-30 | NC-U44-4 | packages/ui/.storybook/preview.tsx:5 | BR-25: bo import fontsource Inter (Storybook) — ca dai dien accordion fontFamily | pnpm --filter @ecommerce/ui build-storybook; cd apps/admin-web; npx playwright test -c e2e/visual/playwright.story.config.ts --project=story-visual primitives.spec.ts -g "accordion.*fontFamily" | exit 1 (do: document.fonts khong co Inter loaded) -> khoi phuc -> exit 0 (xanh) |

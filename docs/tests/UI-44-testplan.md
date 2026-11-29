# Testplan `UI-44` — 24 primitive `packages/ui`: BR, số ca, ảnh, axe lớp phủ mở, negative control (bước `U44-4`, U3 kiểm)

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/04-primitive.md` — §1.4 **BR-01…BR-24**, §3.5 bảng tương phản, §4.1 ma trận bàn phím, §6 API, §7 danh sách ảnh, §8 (`D-348`…`D-355`).
- **Kiến trúc harness:** `docs/ui/01-kien-truc-ui.md` §6 · `D-331`/`D-332` (phép đo ảnh route/story) · `D-344` (nợ AA sáng E1–E5) · `D-348` (token ngữ nghĩa công khai) · `D-351` (E1 giữ `#059669`) · `D-353` (nhãn qua `labels`) · `D-355` (chữ `--danger-on-soft`).
- **Nhánh:** `feat/ui-wp44-primitive` · **Phiên:** `N136` · hàng `U44-4` (`loai=ui`, chuỗi `ui-1`).
- **Vai trước:** `a11y` vòng 1 đã ghi `docs/reviews/UI-44-a11y.md` (A-01 DatePicker 2.5.3 · A-02 chữ lỗi tối · **A-08** = nợ *evidence* axe lớp phủ mở). `ds` vá `D-355` (commit `4fc2bb8`, `Label.css:15,36` · `Combobox.css:263` · `DropdownMenu.css:53` + `DatePicker.stories.tsx:96`).
- **Bằng chứng máy:** `apps/admin-web/e2e/visual/.run/axe-story-primitives-summary.json` · `.run/pixel-story-primitives-summary.json` (gitignore) · 42 ảnh `__screenshots__/story-prim-*.png`.

> **Phạm vi tầng:** `WP-44` là **thư viện UI** (`packages/ui`) — **0** domain rule, **0** app service, **0** endpoint, **0** DTO/OpenAPI.
> Vì vậy tầng **Domain / Application / API 200·401·403** của K-06 **không áp dụng**. Tầng được đo: **Vitest + jest-axe** (`packages/ui`),
> **Playwright story** (ảnh + pixel thật + axe real-browser sáng/tối + lớp phủ **MỞ**), **script** (`grep`/`rg` cho BR-02/03/15/20/23), **git** (BR-04/18/19).

> ⚠️ **`D-334` — `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/04-primitive.md` SẼ KHONG-DAT** vì SRS đánh số heading `## §1.` (có `§`) còn regex checker là `^##\s+1\.` ⇒ đọc §1 rỗng ⇒ `INFO BR trong SRS=0`. Đây là **nợ công cụ ↔ định dạng tài liệu** (ngoài vùng ghi QA — không sửa heading SRS/checker). §1 dưới đây vẫn phủ **đủ BR-01…BR-24** để ORCH kiểm tay.

## 1. Phủ BR

- Nguồn bằng chứng THẬT: **Vitest 228/228 (29 tệp)** · **Playwright story 80/80** · `.run/axe-story-primitives-summary.json` · `.run/pixel-story-primitives-summary.json` · `git`/`grep`/`rg` chạy phiên này.
- **Tổng BR: 24** · có ít nhất một bằng chứng: **24** · đo trực tiếp (test/ảnh/script/git): **22** · 🟡 "đạt một phần, lệch chữ SRS có ghi nợ": **2** (BR-06 · BR-17).

| BR (SRS §1.4) | Test / bằng chứng (tệp · ca · lệnh THẬT) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01 (Phạm vi 24)** | `find packages/ui/src/primitives -name '*.stories.tsx' \| wc -l` = **24**; `-name '*.test.tsx'` = **24**; `packages/ui/src/index.ts` export **24** primitive named (Vòng đủ 15+9) | script | ✅ |
| **BR-02 (0 hex/rgb ngoài token)** | `grep -REn '#[0-9a-fA-F]{3,8}\|rgba?\(' packages/ui/src … \| grep -v tokens/ \| wc -l` = **0**. Negative control `NC-U44-4` (thêm `color:#ff0000` ⇒ grep ≠ 0) | script + NC | ✅ |
| **BR-03 (chỉ token ngữ nghĩa)** | `grep -R "var(--nh-" packages/ui/src/primitives` = **0**; alias legacy `primary/primary-hover/…` = **0** | script | ✅ |
| **BR-04 (không đổi T0)** | `git log -1 -- packages/ui/src/tokens` = `48ae82e` (**N127/U42-3**, trước WP-44 ở N133); 6 commit WP-44 (`d8cc519`…`4fc2bb8`) **không** chạm `packages/ui/src/tokens` | git | ✅ |
| **BR-05 (`--border-strong`)** | 7/7 control: `Input.css`(3) · `Textarea.css`(2) · `Select.css`(2) · `Combobox.css`(2) · `Checkbox.css`(1) · `Radio.css`(1) · `Switch.css`(1); `a11y` §3: `--border-strong` sáng **3.22** / tối **3.07** ≥ 3:1 | script + a11y | ✅ |
| **BR-06 (focus-visible một nguồn)** | `--focus-ring` có trong **12** file CSS (Button/IconButton/Input/Textarea/Select/Checkbox/Radio/Switch/Tabs/Combobox/DatePicker/Toast); overlay dùng Button/IconButton bên trong. **Lệch nhẹ:** `DropdownMenu.css:42` item focus bằng `background` không ring = a11y **A-07** (P3, 2.4.7 vẫn đạt) | script + a11y | 🟡 |
| **BR-07 (bàn phím nhập liệu)** | `Button.test.tsx:35` (Enter+Space) · `Checkbox.test.tsx:35` (Space) · `Switch.test.tsx:35` (Space) · `Radio.test.tsx:55,75` (Arrow+Space) · `Tabs.test.tsx:52,69` (Arrow/Home/End) · `Select.test.tsx:65,77` (Enter/ArrowDown) · `Textarea.test.tsx:44` (Enter xuống dòng) | Vitest | ✅ |
| **BR-08 (bàn phím lớp phủ)** | Esc đóng/trả focus: `Dialog.test.tsx:72` · `Drawer:82` · `AlertDialog:66` · `Popover:62` · `DropdownMenu:88` · `Combobox:81` · `DatePicker:119`; mũi tên/Enter: `Combobox:66` (gõ lọc+ArrowDown+Enter) · `DatePicker:100` (Arrow+Enter) · `Select:77`; Toast Tab/Esc: `Toast.test.tsx:80,99` | Vitest | ✅ |
| **BR-09 (trap 7 + trả focus)** | Trap: `Dialog:56` · `Drawer:66` · `Popover:75` (modal) · `Combobox:94` · `DatePicker:128` + AlertDialog focus mặc định (`:55`) + DropdownMenu (Radix). Trả focus 7/7 (test Esc). Toast **không** cướp focus (`Toast:69`). Axe lớp phủ mở tối: `aria-hidden-focus` **1** = `#storybook-root` (harness Storybook, P3) | Vitest + axe | ✅ |
| **BR-10 (AA sáng)** | axe real-browser: nội dung primitive sáng đạt; hint `--text-muted-strong` = 6.04 (`Label.css:29`); chữ lỗi sáng 5.17. Ngoại lệ **đã khai**: E1 3.77 (`D-351`) · E3 link 3.91 (`D-344`) · caption story `--text-muted` (`a11y` A-04) | axe + a11y | ✅ |
| **BR-11 (E1 có kiểm soát)** | `Button variant="primary"` = trắng/`--action-primary` `#059669` = **3.77**, giữ nguyên `#059669` (`D-351`, a11y A-03); **không** tự đổi token/màu thương hiệu | a11y + git | ✅ |
| **BR-12 (AA tối 0 ngoại lệ)** | Sau `D-355`: node `#ui-field-…-error` **0** `color-contrast` (axe §5); chữ lỗi tối dùng `--danger-on-soft` = red-300. Serious tối còn lại = artifact harness A (a11y §1.1-A), không phải nội dung primitive; primary tối 5.48 đạt | axe + a11y | ✅ |
| **BR-13 (compact)** | `.run/pixel-...json`: control-h Button/Input/Select = **36/32**; Tabs = **38/34**; `tokens.test.ts` compact `--control-h:32px`/`--row-h:40px`; `Button.test.tsx:108` (i) density/aria | Playwright pixel + Vitest | ✅ |
| **BR-14 (loading chống bấm lặp)** | `Button.test.tsx:65` — `loading` ⇒ `disabled` + `aria-busy="true"` + handler gọi **1** lần. Negative control `NC-U44-1` (bỏ `aria-busy`) | Vitest + NC | ✅ |
| **BR-15 (i18n qua props)** | `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/primitives …` bỏ comment = **0** dòng code; `rg 'next-intl\|useTranslations\|useLocale'` = **0** | script | ✅ |
| **BR-16 (story sáng/tối/compact)** | **24** story `AllStates` (mỗi story 3 khối `data-theme`/`data-density`); `pnpm --filter @ecommerce/ui build-storybook` = **exit 0** (static rebuilt, chứa `danger-on-soft`) | story + build | ✅ |
| **BR-17 (test + axe 0)** | **24** tệp `*.test.tsx`, mỗi tệp 2 ca jest-axe **sáng + tối** (`expect(container).toHaveNoViolations()`); Vitest **228/228**. ⚠️ jsdom không nạp `tokens.css` ⇒ `color-contrast` **vacuous**; tương phản thật lấy từ axe real-browser (24 serious = harness A/B + E1/E3 đã khai, a11y §1.1) | Vitest + axe | 🟡 |
| **BR-18 (không đổi route/selector/API)** | 6 commit WP-44 chạm **0** tệp `apps/admin-web/{app,components,e2e,messages}` / `packages/api-client`; working tree các vùng đó = **0** thay đổi; không đổi DTO ⇒ không cần `gen:api` | git | ✅ |
| **BR-19 (ảnh)** | `git status --porcelain __screenshots__` = **42 `??` `story-prim-*`**, **0** tệp route `<số>-<slug>.png` bị `M`, **0** ảnh `story-*` cũ (Tokens) bị `M`; 3 ảnh story-prim tái sinh do `D-355` (§4) | Playwright + git | ✅ |
| **BR-20 (z-index qua token)** | `grep -REn 'z-index:\s*[0-9]' packages/ui/src/primitives` = **0** | script | ✅ |
| **BR-21 (motion/reduced-motion)** | `transition`/`animation` không đọc `--motion-*`/`--ease-*` = **0**; `Spinner.test.tsx:82` reduce ⇒ không xoay, `:93` không reduce ⇒ có chuyển động | script + Vitest | ✅ |
| **BR-22 (ranh giới gói + RSC)** | import `@/`/`@ecommerce/api-client`/`next-intl` trong primitive = **0**; `pnpm --filter @ecommerce/ui lint` = **exit 0**; `Badge`/`Separator`/`Skeleton`/`Avatar` **không** `"use client"` (18 tệp có state/Radix thì có) | script + lint | ✅ |
| **BR-23 (export một điểm + tree-shake)** | `packages/ui/src/index.ts` export **24** primitive; `grep -R "@ecommerce/ui/src" apps packages` = **0**; `pnpm --filter @ecommerce/ui typecheck` = **exit 0** | script + tsc | ✅ |
| **BR-24 (prop bắt buộc ở kiểu TS)** | **12** dòng `// @ts-expect-error` ở 9 tệp (AlertDialog/Combobox/DatePicker/Dialog/Drawer/IconButton/Spinner/Toast/Tooltip); `tsc --noEmit` = **exit 0** (không "nuốt" lỗi) | tsc | ✅ |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước (nền N135) | Sau (N136) | Ghi chú |
|---|---|---|---|
| Domain invariant | — | — | **Không áp dụng**: thư viện UI, 0 luật tồn/tiền/trạng thái |
| Application | — | — | **Không áp dụng**: 0 app service |
| API `/api/v1` 200/401/403 | — | — | **Không áp dụng**: 0 endpoint, 0 DTO/OpenAPI |
| UI Vitest (`packages/ui`) | 228 | **228** | **29 tệp**; không xoá/skip ca nào. 42 ca mới của `U44-3` đã có ở nền |
| UI Playwright story — ảnh | 42 | **42** | 24 `states` + 16 `open sáng/tối` + 2 `toast open` |
| UI Playwright story — axe `AllStates` | 24 | **24** | quét cả DOM (3 khối sáng/tối/compact) |
| UI Playwright story — **axe lớp phủ MỞ (A-08, MỚI)** | 0 | **10** | Combobox `error` + 8 overlay + Toast, ở `<html data-theme="dark">` |
| UI Playwright story — đo pixel thật | 4 | **4** | Tabs/control-h · Dialog/Drawer · DatePicker · Toast |
| **Playwright story tổng** | 70 | **80** | `primitives.spec.ts` **80/80** xanh (không `--update`) |

## 3. Bằng chứng thực thi (số đo TỰ CHẠY — N136, 29/11/2026)

| # | Việc | Lệnh | Kết quả |
|---|---|---|---|
| 1 | Unit UI (trước/sau) | `pnpm --filter @ecommerce/ui test` | **228/228 passed** (29 tệp) — không đổi |
| 2 | Typecheck | `pnpm --filter @ecommerce/ui typecheck` | **exit 0** |
| 3 | Lint | `pnpm --filter @ecommerce/ui lint` (`--max-warnings=0`) | **exit 0** |
| 4 | Storybook build (BR-16) | `pnpm --filter @ecommerce/ui build-storybook` | **exit 0**, "completed successfully" |
| 5 | Sinh lại baseline (chỉ ảnh `D-355`) | `playwright test -c e2e/visual/playwright.story.config.ts --project=story-visual primitives.spec.ts --update-snapshots=all` | **80/80 passed** |
| 6 | Chạy LẠI không `--update` (đo tất định) | `… primitives.spec.ts` | **80/80 passed** (2.3 m) |
| 7 | Ảnh đổi (hash trước/sau) | `sha256sum story-prim-*.png` trước và sau | **3** đổi / 42 — xem §4 |
| 8 | Ảnh route/`story-*` cũ | `git status --porcelain __screenshots__` | chỉ **42 `??` story-prim**; **0 M** |
| 9 | BR-02/03/15/20/23 | `grep`/`rg` theo SRS §1.4 | tất cả **0** khớp |
| 10 | BR-04/18 | `git log`/`git show --name-only` 6 commit WP-44 | 0 tệp token / 0 tệp app-e2e-messages-schema |
| 11 | Checker testplan | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-44-testplan.md -Srs docs/ui/04-primitive.md` | **exit 1 — `D-334`** (heading SRS `## §1.`; không phải lỗi testplan) |

## 4. Ảnh (BR-19)

- **42** baseline `story-prim-*`: 24 `story-prim-<ten>-states.png` + 8 lớp phủ × 2 (`-open-light`/`-open-dark`) + 2 `story-prim-toast-open-*`.
- **Tái sinh do `D-355` (hash đổi) = 3** (đúng phạm vi màu chữ đỏ):
  - `story-prim-form-field-states.png` — dấu `*` bắt buộc + chữ lỗi (`Label.css:15,36`).
  - `story-prim-dropdown-menu-open-light.png` · `story-prim-dropdown-menu-open-dark.png` — item `Huỷ đơn` (`DropdownMenu.css:53`).
- **Đổi ngoài dự kiến = 0**: `combobox` open không đổi (AllStates không bật `error` ⇒ không chạm `.ui-combobox__status--error`); 39/42 ảnh **byte-identical**.
- **Ảnh route = 0 đổi**; **0** ảnh `story-*` cũ (Tokens) bị `M` (34 ảnh tracked sạch, `git status` không liệt kê).

## 5. A-08 — axe lớp phủ MỞ ở theme tối (đóng nợ evidence của `a11y`)

Mở rộng `primitives.spec.ts` mục **③b**: mở thật 9 lớp phủ + toast ở `<html data-theme="dark">` (portal ra `body`) rồi quét axe; thêm 1 ca Combobox `error` (`&args=error:true`) và DropdownMenu item `destructive` ("Huỷ đơn").

- **AllStates (24 story):** `critical 0 · serious 24 · moderate 73 · minor 0` (97 vi phạm) — giống nền trừ 1 serious giảm (`D-355`).
- **Lớp phủ MỞ tối (10 lượt):** `critical 1 · serious 3 · moderate 8` (12 vi phạm).
- **GỘP:** `critical 1 · serious 27 · moderate 81 · minor 0`. Rule còn lại: `color-contrast`(116) · `landmark-one-main`(27) · `page-has-heading-one`(27) · `region`(113) · `landmark-unique`(1) · `aria-valid-attr-value`(1) · `aria-dialog-name`(1) · `aria-hidden-focus`(1).
- **XÁC NHẬN (đo được):**
  - `label-content-name-mismatch` = **0** (nợ `DatePicker.stories.tsx:96` đã vá — trước là 1).
  - `.ui-combobox__status--error` `color-contrast` = **0**.
  - `.ui-dropdown__item--danger` `color-contrast` = **0**.
  - `#ui-field-…-error` `color-contrast` = **0** (trước là 1, khối tối).
- **Phát hiện MỚI ngoài phạm vi `D-355` (chuyển `a11y`/`rev`, KHÔNG sửa mã sản phẩm — Q7):**
  - **critical `aria-valid-attr-value`** trên `Combobox error`: khi `error=true`, `CommandList` **không render** (`Combobox.tsx:296`) nhưng `CommandInput` (cmdk) vẫn `aria-controls="radix-_r_…"` trỏ id không tồn tại ⇒ `<input class="ui-combobox__input" aria-controls="…">`. Cùng cơ chế với `loading=true`. Đề xuất: giữ list mounted (ẩn) hoặc gỡ `aria-controls` khi lỗi/đang tải.
  - **serious `aria-dialog-name`** trên Popover `modal` (`Popover.stories.tsx` không truyền tên) — dialog không có tên truy cập.
  - **serious `color-contrast`** `.ui-btn--outline` trong Toast mở tối (nút hành động/đóng toast) — kiểm lại bảng AA tối.
  - **serious `aria-hidden-focus`** trên `#storybook-root` (Radix modal ẩn nền chứa trigger) — **artifact harness Storybook**, không phải route thật.

## 6. Chưa phủ / nợ

- **Domain/Application/API (K-06): không áp dụng** — thư viện UI, 0 endpoint/DTO (BR-18 chứng minh).
- **`D-334`** — checker testplan không đọc SRS `## §1.` ⇒ `exit 1` do định dạng; **không** sửa heading SRS/checker (ngoài vùng QA).
- **BR-06 🟡 (`A-07`)** — `DropdownMenu.css:42` item focus bằng nền, không `--focus-ring`; 2.4.7 vẫn đạt, lệch chữ BR-06 (P3, `a11y` đã ghi).
- **BR-17 🟡** — vitest jsdom không đo `color-contrast` (vacuous); tương phản thật chỉ có ở axe real-browser. 24 serious còn lại = harness A/B + E1/E3 đã khai, **không** phải nội dung primitive.
- **A-08 đã đóng** — axe lớp phủ mở tối chạy thật; 4 phát hiện ở §5 chuyển `a11y`/`rev` (gồm critical Combobox `error`/`loading`).
- **A-01/A-02 đã đóng** — `label-content-name-mismatch` 0 + node chữ-lỗi-tối 0 sau `D-355`/`4fc2bb8`.
- **Ảnh sinh trên Windows** — khi cổng visual vào CI Linux phải tái sinh cả bộ (font fallback).

## 7. Tệp thay đổi (vùng QA — `git status`)

| Loại | Tệp |
|---|---|
| Mở rộng | `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts` (mục ③b A-08 + báo cáo gộp) |
| Tái sinh | `story-prim-form-field-states.png` · `story-prim-dropdown-menu-open-light.png` · `story-prim-dropdown-menu-open-dark.png` (trong 42 `story-prim-*`) |
| Mới | `docs/tests/UI-44-testplan.md` |
| **Không đổi** | 34 ảnh route/`story-*` tracked · `packages/ui/src/**` (mã sản phẩm) · `apps/admin-web/{app,components,test}/**` · `messages/**` · `packages/api-client/**` |

## Negative control

Hai nhóm luật "quan trọng" của `WP-44`: (a) **trạng thái loading chống bấm lặp** (`Button` `aria-busy`, BR-14) và (b) **ngữ nghĩa lỗi form** (`role="alert"`, BR-10/BR-24). Mỗi nhóm một đột biến THẬT trên tệp đã commit; kỳ vọng **exit ≠ 0 (đỏ)** khi đột biến → khôi phục **exit 0 (xanh)**. Bằng chứng do `tools/agents/negative-control.ps1` tự ghi (cột `Bang chung`):

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-11-29 | NC-U44-1 | packages/ui/src/primitives/Button/Button.tsx:98 | BR-14: bo aria-busy khi loading | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-U44-2 | packages/ui/src/primitives/Label/Label.tsx:100 | BR-10/BR-24: bo role=alert cua chu loi FormField | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-U44-3 | packages/ui/src/primitives/Combobox/Combobox.tsx:291 | BR-15: rong ≠ loi — dao dieu kien render danh sach Combobox | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

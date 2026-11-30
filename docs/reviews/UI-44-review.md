# Review code `UI-44` — 2026-11-30 (N142, hàng `U44-v3`, chuỗi `ui-1`)

- Nhánh: `feat/ui-wp44v-tham-my` · base `origin/tich-hop/ui` · HEAD `63f3e29` + hồ sơ QA chưa commit (phiên `N142`).
- Diff commit: **91 tệp / +7.878 −337** — 0 migration, 0 `.cs`, 0 `packages/api-client/schema.d.ts`; `pnpm-lock.yaml` **+8** / `packages/ui/package.json` **+1** (`@fontsource/inter@5.3.0`, xem D7).
  Sản phẩm: **12 primitive mới** (`Table`·`Card`·`Alert`·`Breadcrumb`·`Progress`·`Accordion`/`Collapsible`·`ToggleGroup`·`Kbd`·`Steps`·`DescriptionList`·`Rating`·`Link`) + **3 story `showcase`** + `index.ts` export **36** + token S1–S5 (`D-355`/`D-356`, đã duyệt).
- Chưa commit (vùng QA + hồ sơ): `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts` (**24 → 36** primitive · **36 ca `fontFamily` BR-25** · **3 ảnh showcase**) · `docs/tests/UI-44-testplan.md` · `docs/reviews/UI-44-a11y.md` · **47 ảnh `M`** (42 `story-prim-*` + 5 `story-{compare,density,semantics-*,typescale}`) + **15 ảnh `??`** (12 `story-prim-<ten>-states` + 3 `story-showcase-*`) + **1 ảnh route `M`** (`20-report-inventory.png`, #19 trong 29 ảnh `02` §7).
- **`packages/ui/src/**` + `.storybook/**` SẠCH** (`git status` rỗng) — NC-U44-4 đột biến/khôi phục `preview.tsx` đã về byte gốc; `schema.d.ts` rỗng; 0 `.cs`/migration.
- SRS: `docs/ui/04-primitive.md` BR-01…BR-28 · `docs/ui/04b-primitive-bo-sung.md` BR-29…BR-40 · `docs/ui/02-token.md`. Đối chiếu `docs/tests/UI-44-testplan.md` (40 BR, 143 ca story), `docs/reviews/UI-44-a11y.md` (P1 do WP-44 = 0). Quyết định: `D-344`·`D-348`·`D-349`·`D-351`·`D-353`·`D-355`·`D-356`·`D-357`·`D-358`.
- `graph: codegraph_explore "Table TableRow TableHead Rating Link Steps Accordion ToggleGroup Breadcrumb Progress Alert Card DescriptionList Kbd" -> Table render `<table>` thật (Table.tsx:63); `TableHead` `scope="col"`+`aria-sort` (:184-203); `TableRow` `aria-selected` display-only + `Enter`→`onActivate` (:147-162); `Rating` Radix `RadioGroup` (:122) / readOnly `<span role=img>` (:144); `Steps` `<ol>`+`aria-current="step"` (:91,105); `Link` `Slot`/`asChild`+`target/rel` (:86-95)`.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| **A. Hợp đồng & đúng đắn** | 12 primitive đúng BR-29…BR-40. `find *.stories.tsx`=**36**, `*.test.tsx`=**36**, showcase stories=**3**; `index.ts` export **36** named + subcomponent. Ngữ nghĩa: `<table>` thật + `scope`/`aria-sort`/`aria-selected`; `<nav aria-label>`+`aria-current="page"`; `<ol aria-label>`+`aria-current="step"`; `<dl>/<dt>/<dd>` (SP-cho phép `<div>` bọc); `Rating` = `RadioGroup` khi chọn, `span role=img` khi chỉ-đọc; `Link external` ⇒ `target="_blank" rel="noopener noreferrer"`; prop bắt buộc ở kiểu TS: `Alert.labels.dismiss` · `Breadcrumb/Steps/ToggleGroup["aria-label"]` · `Progress.label` · `Rating.labels.value` · `Link.labels.external` (**17** `// @ts-expect-error`, `tsc --noEmit` exit 0). **Hành vi chỉ-hiển-thị**: `Table.selected`/`TableHead.sort` không tự quản state; `Steps` chỉ chỉ báo; `Rating` controlled qua `value`+`onValueChange`. |
| **B. Tiền, tồn kho, dữ liệu** | **Không áp dụng** — thư viện UI thuần, 0 entity/0 app service/0 migration/0 `.cs`; không `double`/`float`/tính tiền. |
| **C. Bảo mật & multi-tenant** | **Không áp dụng** tenant/`[Authorize]` (0 endpoint). 0 rò token client: primitive + showcase **không** import `next-intl`/`@ecommerce/api-client`/`@/` (grep exit 1); 0 secret/PII; 0 endpoint. |
| **D. Test & vận hành** | Vitest **328/328** (42 tệp) · Playwright story **143/143** + route **58/58** + tokens **10/10** (testplan §3, `.run/*.json`) · `build-storybook` exit 0 · `lint`/`typecheck` exit 0. Testplan phủ **40/40 BR** + `## Negative control` **4 dòng `exit`** (`NC-U44-1/2/3/4`). **0** `.skip/.only/.todo` (`grep` exit 1). |

## Đối chiếu D1–D8 (`ui-pipeline`)

| # | Kết quả | Bằng chứng |
|---|---|---|
| **D1** | ĐẠT | 12 primitive ở `packages/ui/src/primitives/**`; showcase chỉ import `../primitives/*`; 0 tệp route `apps/admin-web`. |
| **D2** | ĐẠT | `grep -rE '#[0-9a-fA-F]{3,8}\|rgba?\('` trên `src/primitives` + `src/showcase` (ngoài `tokens/`) = **0** (exit 1). |
| **D3** | ĐẠT | Mỗi primitive `.css` + `.stories.tsx` + `.test.tsx` (axe sáng+tối); 3 showcase có `Showcase.test.tsx`. |
| **D4** | ĐẠT | `grep` ký tự Việt trong **source** (bỏ `.stories`/`.test`) chỉ còn **comment** `ToggleGroup.tsx:13` ("theo mật độ") — **0 chuỗi hiển thị vi**; nhãn qua props. `rg next-intl\|useTranslations\|useLocale` = 0. |
| **D5** | ĐẠT | 0 tệp `apps/admin-web/{app,components,messages,test}` đổi (commit + chưa commit); chỉ `e2e/visual` + `__screenshots__` đổi. |
| **D6** | ĐẠT | `git diff origin/tich-hop/ui...HEAD -- '*.cs' '**/Migrations/**' schema.d.ts` = **rỗng**; 0 DTO/OpenAPI ⇒ không cần `gen:api`. |
| **D7** | ĐẠT (1 ngoại lệ đã duyệt) | **1 devDependency mới**: `@fontsource/inter@5.3.0` — **duyệt bởi `D-356` ①(b)**, CHỈ Storybook nạp (`packages/ui/.storybook/preview.tsx:5-8`, 4 weight 400/500/600/700); **app 0 px** (`next/font` giữ nguyên `--font-inter`). Không gói **runtime** mới; `radix-ui 1.8.1` (đã có `D-329`) cung cấp Progress/Accordion/ToggleGroup/RadioGroup/Slot. |
| **D8** | ĐẠT (có ghi chú) | `build-storybook` exit 0 + 328/328 test + axe real-browser; ngân sách bundle vẫn chưa đo chính thức do `pnpm build` **EPERM** (nợ môi trường `D-335`, không phải lỗi diff). |

## Đã xác nhận riêng (theo yêu cầu phiên)

- **Table (BR-30):** `Table.tsx:63` `<table>` thật (không `div role=grid`); `:186` `scope="col"` mặc định; `:198` `aria-sort` map `asc/desc/none`→`ascending/descending/none` (**chỉ hiển thị**, không sort); `:156` `aria-selected={selected?true:undefined}` (**không** tự chọn); `:157` `tabIndex=0` chỉ khi `interactive`. `Table.css:65-74` dòng chọn `--primary-soft` + vạch `inset 2px 0 0 var(--action-primary)` sáng / `[data-theme="dark"]` → `var(--link)` (**theme-aware**); `:23` `height: var(--table-header-h)`=36; `:48` sticky `z-index: var(--z-sticky)`. a11y §5: vạch chọn tối `--link`/`--primary-soft` = **5.49** ≥ 3 (chốt `U44-v3` đạt).
- **Rating (BR-40):** chọn = `RadixRadioGroup.Root` 5 item `aria-label=labels.value(star)`; chỉ-đọc/không `onValueChange` = `<span role="img" aria-label=labels.value(n)>`; nửa sao chỉ-đọc (`fillFor`). Sao tô `--warning-on-soft` (7.04/10.02), rỗng `--border-strong` (4.76/3.07).
- **Link (BR-40):** `external` ⇒ `target/_blank`+`rel=noopener noreferrer` + icon 12px `aria-hidden` + `labels.external` cho SR; `asChild` dùng `Slot` merge props; `external`+`asChild` chỉ đặt `target/rel` (ghi rõ trong JSDoc).
- **Steps (BR-38):** `<ol>`; `aria-current="step"` ở `<li>` bước hiện tại; marker `aria-hidden`; trạng thái không chỉ bằng màu (icon check/×/số + `labels.status*`); `.ui-steps__status-sr` **visually-hidden** (`Steps.css:157-164` `clip: rect(0 0 0 0)`).
- **D-356 đã áp:** `tokens.css:44` `--action-primary: var(--nh-green-900)` (#047857, chú thích "5.48 … hết nợ E1"); hover/active `#065F46`/`#064E3B`; `--success` giữ `#059669`. S3 `--surface-card`/`--border-card` (`:65,83`), S4 6 `--<tone>-border-soft` (`:95-101`), S5 `--font-variant-numeric`/`--tracking-tight` (`:124-125`), `--table-header-h/cell-py/cell-px` (`:159`) — đủ cho 12 primitive; `tokens.test.ts:213-289` khẳng định tên có mặt.
- **NC-U44-4 (font BR-25):** đột biến bỏ 4 import `@fontsource` ⇒ ca `accordion.*fontFamily` đỏ (`document.fonts` không có Inter `loaded`); khôi phục `preview.tsx` về byte gốc → `git status packages/ui/**` rỗng → xanh.
- **Bất biến:** 0 đụng tiền/tồn/quyền/tenant/idempotency/endpoint/migration.

## Phát hiện

> Cột 2 = mức. `P1 (nền)`/`P2 (nền)`/`P3` = nợ có trước, harness story, hoặc spec (checker chỉ đếm ô **đúng bằng** `P1`). **P1 do WP-44 = 0.**

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| R-01 | Đã đóng | `docs/ui/04-primitive.md:159,371,404,542,558,817` | Chữ lỗi **đã** chuyển `--danger-on-soft` (theme-aware, `D-355`); các `--action-danger` còn lại là **nền nút danger** (E5, 6.47) đúng phạm vi `D-355`. | `grep "danger-on-soft"` = nhiều dòng; `a11y` A-02 "Đã đóng", `fieldErrorColorContrast=0`. | Không cần — R-01 cũ (N136) đã xử lý. |
| R-02 | P3 | `packages/ui/src/primitives/Combobox/Combobox.tsx:224` | `Combobox` root `<div>` **không** spread `...rest` (cả tệp 0 `{...rest}`) ⇒ bên gọi không truyền được `data-testid`/`id`/`name` xuống gốc (BR-18). Ngoài 12 primitive của phiên — **chưa vá**. | `grep '{...rest}' Combobox.tsx` = 0; root `<div>` chỉ nhận ref/className/data. | Mở rộng `ComboboxProps extends HTMLAttributes<HTMLDivElement>` + spread root/trigger. P3, không chặn. |
| R-03 | P3 | `packages/ui/src/primitives/Combobox/Combobox.test.tsx` | Chưa có ca vitest `render(<Combobox error …/>)` mở popup + `axe` (bản vá `aria-valid-attr-value` chỉ có bằng chứng real-browser). | `grep "error"` chỉ ra `@ts-expect-error` labels. | Thêm ca axe `error` (chạy được dưới jsdom). P3. |
| R-04 | P3 | `apps/admin-web/postcss.config.mjs` | Đổi `plugins` mảng → object map — **ngoài `packages/ui`**, cần cho Vitest import CSS `@ecommerce/ui`; nợ môi trường đã ghi handover-n134. **0 ảnh route đổi do nó.** | `git log 31dc846`; ảnh route chỉ 1 đổi (`20-report-inventory`) do S2/S3. | Giữ; ghi "chủ tệp đã xác nhận". P3. |
| R-05 | P3 | `primitives.spec.ts` + `docs/tests/UI-44-testplan.md` + `docs/reviews/UI-44-a11y.md` + 62 ảnh `__screenshots__` | Đang `M`/`??` chưa commit. Testplan §7 gọi spec là "Mở rộng" (đúng — tệp đã track từ N136). Cần commit đủ baseline + hồ sơ trước merge để CI Linux tái dùng (font fallback). | `git status --short`. | ORCH `git add` đường dẫn cụ thể; tái sinh ảnh trên CI Linux. P3. |
| R-06 | P3 | toàn WP-44 | Diff ≈ **+7.878 / 91 tệp** (commit) + QA ≫ K-04 (~600 dòng). Đây là WP **thư viện 36 primitive** trải nhiều phiên (`U44-1…k2`,`v2`,`v3`), mỗi phiên có handover — phạm vi lớn là **bản chất** WP. | `git diff --stat origin/tich-hop/ui...HEAD`. | Ghi nhận; PR xếp chồng / ghi rõ chuỗi (như `D-358`). P3. |
| R-07 | Đã đóng | `packages/ui/src/tokens/tokens.css:44` | **E1 hết nợ**: trắng/`#047857` = **5.48** ≥ 4.5 (`D-356`, người duyệt). a11y A-03 "Đã đóng"; không còn node primary `color-contrast`. | `tokens.css:44` "5.48 … hết nợ E1"; `a11y` §5 5.48. | Không cần — R-07 cũ (P1 nền) đã đóng bằng `D-356`. |
| R-08 | P3 | `packages/ui/src/primitives/Breadcrumb/Breadcrumb.tsx:116-137` | `maxItems` gộp giữa thành `…` **tĩnh**, không phải `DropdownMenu` như `04b` §6 ("maxItems? gộp giữa thành `…` DropdownMenu"). Minimal impl có chú thích; **chưa có consumer**. | JSDoc "minimal implementation — no dropdown yet, BR-33/§6". | Ghi `docDeviation` trong `04b` §6 **hoặc** dùng `DropdownMenu` khi có consumer. P3. |
| R-09 | P2 (nền) | `Accordion.stories.tsx:89` · `DescriptionList.stories.tsx:81` · `Steps.stories.tsx:91` | 3 story dùng `<section data-theme="dark">` **trơn không `background`** ⇒ khối tối trong suốt lộ nền `panel` sáng, nội dung primitive (màu tối-theme = sáng) ≈ 1.1:1 → axe `color-contrast` (accordion 9 · description-list 18 · steps 7). **Primitive đúng** (cùng node khối sáng không báo; CSS token AA). | `a11y` A-13 §1.1(D). | **Sửa story**: thêm `background: var(--surface-app)` cho `<section data-theme="dark">` (đồng bộ `StateBlock`). Không đụng primitive. |
| R-10 | P2 (nền) | `Link/Link.css:8,13-16` · `04b:93` (BR-40) | `link-in-text-block` (1.4.1): `Link` inline trong câu, **tối** `--link-text` `#60A5FA` vs `--text` `#E2E8F0` = **2.03** < 3 + không gạch chân ⇒ chỉ khác màu. Sáng 3.65 đạt. `ds` trung thành BR-40 (gạch chân chỉ hover); ngữ cảnh đặc tả (ô bảng, breadcrumb) không kích hoạt ⇒ gốc **spec + token tối**. | `a11y` A-14 §1.2. | `ux`/`decider`: gạch chân thường trực / variant `--underline` cho inline-prose / chỉnh `--link-text` tối. **Không** sửa code ở vai này. |
| R-11 | P2 | `DropdownMenu.tsx` (Radix modal) | `aria-hidden-focus` (serious) ở `dropdown-menu-mo-toi`: Radix **modal menu** gắn `aria-hidden` lên nền chứa trigger focus được; axe tĩnh không thấy focus guard. Esc trả focus có ca. | `a11y` A-09 §1.3. | **Không** đặt `modal={false}` (mất trap, hỏng BR-09); `rev` xác nhận mô hình Radix modal + `qa` thêm ca Tab-trap (mẫu `Popover.test.tsx:75`). |
| R-12 | P3 | `primitives.spec.ts` · `Accordion/ToggleGroup.test.tsx` | Nợ evidence nhỏ: (a) BR-30 chưa có ca đo `boundingBox()` Table (header 36 / dòng 52/40); (b) BR-02 (hex) **NC đề xuất chưa thực thi**; (c) Accordion/ToggleGroup chưa ca tường minh `Arrow*`/`Home/End` (Radix lo hành vi). | testplan §6; `a11y` §3.1, §6.5. | Bổ sung vòng sau (ngoài `U44-v3`). P3. |
| R-13 | P3 | `packages/ui/src/primitives/Table/Table.tsx:148-161` | `<tr tabIndex=0>` `interactive` **không phải** control ngữ nghĩa (SR đọc là row); A-01 nợ pattern `WP-48` — ưu tiên nút/link trong ô. Hợp đồng đã ghi nhận. | `04b` §1.4 BR-30 note + §4; `a11y` §3.1 Table. | Giữ; chuyển `DataTable`/`WP-48` khi có consumer. P3. |
| R-14 | P2 (nền) | 16 story caption + iframe Storybook | `--text-muted` `#64748B` trên `--surface-app` `#F5F7FA` = **4.43** (E2 `D-344`, caption trang trí story) + `landmark-one-main`/`region`/`page-has-heading-one` (iframe best-practice). KHÔNG phải primitive. | `a11y` A-04/A-06 §1.1(A/B), §5. | Harness story; route app đã có landmark. Không chặn. |

## Kết luận

- **P1 do WP-44 = 0.** 12 primitive mới đúng ngữ nghĩa HTML/ARIA BR-29…BR-40 và hành vi **chỉ-hiển-thị** (Table `selected`/`sort`, Steps chỉ-báo, Rating controlled). `D-356` (S2 `#047857`) đóng hẳn nợ **E1**; S3 làm `--surface-app` ⇒ `--link-text` **4.56** đóng **E3**; `D-355` đóng chữ-lỗi tối. 0 rò token client, 0 `.cs`/migration/`schema.d.ts`, 0 endpoint.
- **D7 có đúng 1 ngoại lệ đã duyệt**: `@fontsource/inter@5.3.0` (devDependency, Storybook-only, `D-356` ①(b)) — không phải gói runtime, app 0 px; **không** phải vi phạm "0 gói mới" theo tinh thần D7.
- Nợ ghi nhận **không chặn merge**: **P2 (nền)** R-09/A-13 (3 story tối chưa tô nền → `ds`), R-10/A-14 (link inline-tối 1.4.1 → `ux`/`decider`), R-11/A-09 (Radix modal → `rev` xác nhận + `qa` Tab-trap), R-14/A-04+A-06 (harness). **P3**: R-02…R-08, R-12, R-13.
- Test xanh không thay review: đã đọc diff + mã thật 12 primitive + CSS token + test + testplan + a11y (đối chiếu JSON `.run/*`), xác nhận NC-U44-1…4 có `exit` đỏ→xanh và **0** `.skip/.only`.

VERDICT: PASS

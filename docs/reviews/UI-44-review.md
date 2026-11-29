# Review code `UI-44` — 2026-11-29 (N136, hàng `U44-4`, chuỗi `ui-1`)

- Nhánh: `feat/ui-wp44-primitive` · base `origin/tich-hop/ui` · head `4fc2bb8` + 3 vá chưa commit (`Combobox.tsx`, `Popover.stories.tsx`, `DropdownMenu.stories.tsx`) + hồ sơ QA (`docs/tests/UI-44-testplan.md`, `docs/reviews/UI-44-a11y.md`, `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts`, 42 ảnh `story-prim-*`).
- Diff: **112 tệp / +14.030 −524** (không có migration; `pnpm-lock.yaml` ≈ 2.736 dòng). Diff chưa commit: 5 tệp / +32 −15. **0 `.cs`, 0 migration, 0 `packages/api-client/schema.d.ts`.**
- SRS: `docs/ui/04-primitive.md` — §1.4 **BR-01…BR-24**, §3 (3.1–3.6), §5.1, §6.1/§6.3, §7; đối chiếu `docs/tests/UI-44-testplan.md`, `docs/reviews/UI-44-a11y.md`, `D-355`·`D-348`…`D-351`.
- `graph: codegraph_explore "Combobox CommandList CommandInput aria-controls hidden loading error" -> Combobox root `<div>` chỉ nhận ref/className/data-disabled (KHÔNG spread `...rest`); `CommandList` mount `hidden={loading||error}`; `Popover` nhận `...rest` (aria-label lan truyền)`.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| **A. Hợp đồng & đúng đắn** | 24 primitive đúng §1.2 (`find *.stories.tsx`=24, `*.test.tsx`=24). `index.ts` export **24 named** + subcomponent. `D-355` đổi đúng **4 dòng `color`** (`Label.css:15,36` · `Combobox.css:263` · `DropdownMenu.css:53`) → `--danger-on-soft`; token có ở cả 2 theme (`tokens.css:86`, `theme.css:38`). Viền lỗi **giữ** `--danger` (`Input/Textarea/Checkbox/Radio.css`). Nền/hover danger giữ `--action-danger`. BR-24: 12 `// @ts-expect-error` + `tsc` exit 0 (theo testplan). |
| **B. Tiền, tồn kho, dữ liệu** | **Không áp dụng** — thư viện UI thuần, 0 entity/0 app service/0 migration/0 `.cs`. Không có `double`/`float`/tính tiền. |
| **C. Bảo mật & multi-tenant** | **Không áp dụng** tenant/`[Authorize]` (0 endpoint). 0 rò token client: primitive không import `next-intl`/`@ecommerce/api-client`/`@/` (grep = 0); không log/PII; 0 secret. |
| **D. Test & vận hành** | Vitest **228/228** (29 tệp); Playwright story **90/90** (ORCH); `build-storybook` exit 0; `lint`/`typecheck` exit 0 (testplan §3). `docs/tests/UI-44-testplan.md` phủ 24/24 BR + `## Negative control` 3 dòng `exit` (`NC-U44-1/2/3`). Không nới/skip test (`grep .skip/.only` = 0). |

## Đối chiếu D1–D8 (`ui-pipeline`)

| # | Kết quả | Bằng chứng |
|---|---|---|
| **D1** | ĐẠT | Toàn bộ primitive nằm ở `packages/ui/src/primitives/**`; 0 tệp trong `apps/admin-web` route. |
| **D2** | ĐẠT | `grep '#[0-9a-fA-F]{3,8}\|rgba?\('` ngoài `tokens/` = **0**. |
| **D3** | ĐẠT | Mỗi primitive có `.css` + `.stories.tsx` (24) + `.test.tsx` (24) với axe sáng+tối. `--danger-on-soft` ở `Badge.css:39`/`Toast.css:89` là dùng token ngữ nghĩa hợp lệ. |
| **D4** | ĐẠT | `rg -nP '[\x{00C0}-\x{1EF9}]' … -g '!*.stories.tsx' -g '!*.test.tsx'` = **0** (rg exit 1); `rg 'next-intl\|useTranslations\|useLocale'` = **0**. Nhãn qua `labels`/prop rời (`D-353`). |
| **D5** | ĐẠT | Commit WP-44 chạm **0** `apps/admin-web/{app,components,messages,test}`/`packages/api-client`; primitive forward `...rest` (22/24; xem P3-2 cho `Combobox`). |
| **D6** | ĐẠT | `git diff origin/tich-hop/ui...HEAD -- '*.cs' '**/Migrations/**' packages/api-client/schema.d.ts` = **rỗng**; 0 DTO/OpenAPI ⇒ không cần `gen:api`. |
| **D7** | ĐẠT | Ghim chính xác, không beta/rc: `radix-ui 1.8.1` · `cmdk 1.1.1` · `sonner 2.0.8` · `react-day-picker 10.0.2`; **không** khai `date-fns` (`D-349`). |
| **D8** | ĐẠT (có ghi chú) | Ngân sách bundle chưa đo chính thức do `pnpm build` **EPERM** (nợ môi trường `D-335`, đã ghi handover-n134/135); thay bằng `build-storybook` exit 0 + 228/228 test. |

## Đã xác nhận riêng (theo yêu cầu phiên)

- **BR-04:** `git diff --exit-code packages/ui/src/tokens` = **rỗng** (exit 0); nhánh không chạm `packages/ui/src/tokens`.
- **D-355:** `grep "color:[[:space:]]*var(--action-danger)" packages/ui/src/primitives` = **0** (chỉ còn `border-color: var(--action-danger)` ở `Button.css:107`/`IconButton.css:111` — **không đổi** theo `D-355`). 4 dòng chuyển sang `--danger-on-soft` đúng `D-355` ①(a).
- **Fix ARIA Combobox:** `CommandList` luôn mount, `hidden={loading || error}`; option chỉ render khi `!loading && !error`; `CommandEmpty` giữ guard `!loading && !error`; `selectItem` không đổi ⇒ **không phá logic items/empty/chọn**. `.ui-combobox__list` **không** đặt `display` ⇒ `hidden` (UA `display:none`) có hiệu lực "0 pixel". `CommandInput` `aria-controls` trỏ `listId` của `Command` (cmdk), id tồn tại khi list mount ⇒ hết `aria-valid-attr-value`.
- **Popover:** chỉ đổi **story** (`aria-label`); primitive `Popover.tsx` không đổi, `...rest` chuyển `aria-label` xuống `RadixPopover.Content`. `DropdownMenu.stories.tsx` chỉ thêm **comment** (0 dòng code).
- **Bất biến:** 0 đụng tiền/tồn/quyền/tenant/idempotency/endpoint/migration.

## Phát hiện

> Cột 2 = mức. `P1 (nền)`/`P2 (nền)` = nợ có trước, checker chỉ đếm ô **đúng bằng** `P1`. **P1 do WP-44 = 0.**

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| R-01 | P2 | `docs/ui/04-primitive.md:140,314,345,404,460,480` | Tài liệu vẫn ghi **"chữ lỗi = `--action-danger` trên `--surface` (6.47)"** ở §1.4 BR-10 · §3.2.3 · §3.2.9 · §3.3.3 · §3.4 · §3.5 — **lệch code** sau `D-355` (code dùng `--danger-on-soft`; tối cặp cũ 2.76 < 4.5). `D-355` ①(c) yêu cầu `ux` cập nhật **cùng nhánh/PR trước merge**. | `grep "action-danger\|6.47" docs/ui/04-primitive.md` còn 6 dòng chữ-lỗi cũ; `Label.css:15,36` đã đổi. | `ux` cập nhật §1.4/§3.2.3/§3.2.9/§3.3.3/§3.4/§3.5 + §8 Q9 theo số `a11y` vòng 2 (8.31/6.64 sáng · 7.71/9.41 tối; cặp cũ 5.17 sáng/2.76 tối). **Không chặn** nếu `ux` làm cùng nhánh (theo D-355). |
| R-02 | P3 | `packages/ui/src/primitives/Combobox/Combobox.tsx:224-228` | `Combobox` root `<div>` **không** spread `...rest`; `ComboboxProps` là interface đóng ⇒ bên gọi **không** truyền được `data-testid`/`id`/`name` xuống phần tử gốc (BR-18 "mọi primitive forward `...rest`"). 22/24 primitive có `...rest`; `Toast` là Provider nên N/A. Chưa có bên gọi thật nên **chưa gây lỗi**. | `graph: codegraph_explore ... -> root div chỉ ref/className/data-disabled`; `find` so `...rest` còn thiếu đúng `Combobox.tsx`. | Cho `ComboboxProps` mở rộng `HTMLAttributes<HTMLDivElement>` (hoặc thêm `data-testid`/`id`/`name`) và spread xuống root/trigger. P3 — không chặn. |
| R-03 | P3 | `packages/ui/src/primitives/Combobox/Combobox.test.tsx` | Bản vá `aria-valid-attr-value` **không có ca vitest tái hiện** (chỉ có bằng chứng axe real-browser `combobox-error` trong `primitives.spec.ts`). `aria-valid-attr-value` chạy được dưới jsdom nên rẻ. | testplan §5/R-03; `Combobox.test.tsx` không render `error`. | Thêm 1 ca `render(<Combobox error …/>)` mở popup + `axe(container)` để giữ hồi quy trong `pnpm test`. P3. |
| R-04 | P3 | `apps/admin-web/postcss.config.mjs` | Đổi `plugins: ["@tailwindcss/postcss"]` → object map — **ngoài `packages/ui`**, cần cho Vitest import CSS `@ecommerce/ui`. Đã ghi nợ ở `handover-n134`/`07`. Xác nhận: **0 ảnh route đổi** (42 ảnh chỉ là `story-prim-*` mới; BR-19). | `git log 31dc846`; `git status __screenshots__` = 42 `?? story-prim-*`, 0 `M`. | Giữ; ghi 1 dòng "chủ tệp đã xác nhận" ở handover. P3, không chặn. |
| R-05 | P3 | `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts` + 42 ảnh + `docs/tests/UI-44-testplan.md` + `docs/reviews/UI-44-a11y.md` | Đang là tệp **chưa track** (`??`). Testplan §7 gọi spec là "mở rộng" nhưng là tệp **mới**. Cần commit đủ baseline + hồ sơ trước merge để CI Linux tái dùng (font fallback). | `git status --short` (5 tệp sửa + `??` spec/ảnh/testplan/a11y). | ORCH `git add` đường dẫn cụ thể + đổi nhãn testplan "Mở rộng" → "Mới". P3. |
| R-06 | P3 | toàn WP-44 | Tổng diff ≈ **14.030 dòng / 112 tệp** ≫ K-04 (~600 dòng). Đây là WP thư viện 24 primitive trải **4 phiên** (`U44-1…U44-4`), mỗi phiên có handover riêng — phạm vi lớn là **bản chất** WP, không phải phình việc. | `git diff --stat origin/tich-hop/ui...HEAD` | Ghi nhận; khi merge dùng PR xếp chồng/ghi rõ chuỗi. P3. |
| R-07 | P1 (nền) | `.ui-btn--primary` (Button trong dialog/drawer/toast) | **E1** trắng/`#059669` = **3.77** (< 4.5) — ngoại lệ **đã khai** `D-351`/BR-11, chờ `U44-n`/DEC. Tối 5.48 đạt. | `UI-44-a11y.md` A-03 | **Chấp nhận** theo BR-11; **không** tự đổi `#059669`. Không phải P1 do WP-44. |

## Kết luận

- **P1 do WP-44 = 0.** Không có lỗi ra production: 0 domain/tiền/tồn/quyền/tenant/idempotency; `D-355` đúng phạm vi (4 dòng `color`, token rỗng); fix ARIA `Combobox` đúng và không phá hành vi; `Popover` story-only; 0 `.cs`/migration/`schema.d.ts`; 0 rò token client.
- Nợ ghi nhận: **R-01** (tài liệu `ux` cập nhật theo `D-355`, không chặn nếu cùng nhánh) + 5 P3 (không chặn). Nợ nền **R-07** = E1 `D-351` (chờ `U44-n`).
- Test xanh không thay review: đã đọc diff đầy đủ (kể cả vá chưa commit), đối chiếu từng BR, xác nhận negative control 3 dòng `exit`.

VERDICT: PASS

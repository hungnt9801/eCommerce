# Handover N134 — chuỗi `ui-1` · `U44-2` (WP-44 U2 dựng) — **XONG: 15 primitive + 163 test UI + Storybook + cổng nhẹ `exit 0`**

- **Ngày:** 29/11/2026 · **WP:** WP-44 · **Hàng:** `U44-2` (`loai = ui`, bước `U2 dựng`, vai `ds`) · **Phiên:** N134
- **Nhánh WP:** `feat/ui-wp44-primitive` · **Nhánh tích hợp:** `tich-hop/ui` (đỉnh `98ae6cc`; **chưa** FF — hàng `U44-2` không phải `dong-wp`)
- **Trạng thái hàng:** ✅ **XONG** — `packages/ui/src/primitives/**` có **15 primitive** (mỗi cái `.tsx` + `.css` + `.stories.tsx` + `.test.tsx`), **163 test** UI (nền 81 → **+82**), `build-storybook` xanh, cổng nhẹ `kiem-tat-ca.ps1` **exit 0**; **0 tệp `.cs`, 0 migration**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N134)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp44-primitive` = `9496fbb` (N133) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` — healthy (5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | **0** | XANH — "WP-44 không có mã tài liệu" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1124 link · 2310 backtick |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U44-2` | 0 | **`PHIEN=N134`** |

### 1.2 Sản phẩm U2 (15 primitive nhóm nhập liệu + hiển thị)

`packages/ui/src/primitives/**` (**60 tệp** mới: 15 × 4):

| # | Primitive | Ghi chú triển khai |
|---|---|---|
| 1 | `Button` | 6 variant, 3 cỡ (`var(--control-h)`/32/30), `loading` ⇒ `disabled` + `aria-busy` + chặn `onClick` lần hai, `labels.loading`, `asChild` |
| 2 | `IconButton` | `aria-label` **bắt buộc ở type**; vuông `var(--control-h)` |
| 3 | `Input` | viền `--border-strong`, focus recipe ô nhập, `invalid` ⇒ `aria-invalid` + viền `--danger` |
| 4 | `Textarea` | như `Input`, `rows` mặc định 3, `resize: vertical` |
| 5 | `Label` / `FormField` | `useId` + `htmlFor` + `aria-describedby`; error `role="alert"` + `aria-invalid` |
| 6 | `Checkbox` | Radix; 18×18, `--border-strong`, chọn `--action-primary`; vùng chạm 32×32 |
| 7 | `Radio` / `RadioGroup` | Radix; 18×18; mũi tên di chuyển + chọn |
| 8 | `Switch` | Radix; rãnh 36×20, `--border-strong` → `--action-primary` |
| 9 | `Select` | Radix; trigger như `Input`, content `--surface-overlay`/`--z-dropdown` |
| 10 | `Badge` (+ `CountBadge`) | 7 tông `-soft`/`-on-soft`; `CountBadge` dùng **`--badge-count-bg-aa`** (`D-352`), 0 vẫn hiện |
| 11 | `Avatar` | Radix; 24/32/40, `alt` bắt buộc khi có `src`, fallback 2 ký tự |
| 12 | `Separator` | Radix; `decorative` mặc định `role="none"` |
| 13 | `Skeleton` | `aria-hidden` mặc định; shimmer `--motion-slow`; reduce ⇒ tĩnh |
| 14 | `Spinner` | `role="status"`; **`label` bắt buộc ở type** trừ `decorative`; reduce ⇒ tĩnh |
| 15 | `Tabs` (+ `CountBadge`) | Radix; cao **`calc(var(--control-h) + 2px)`** = 38/34 (`D-354`), gạch chân `2px var(--link)`, `count` render `CountBadge` |

- Cài **`radix-ui 1.8.1`** runtime đúng `D-349`; CSS thuần + `cva` + `var(--token)` đúng `D-350`; nhãn qua `labels` đúng `D-353`; **không** `shadcn` CLI.
- Export **named** qua `packages/ui/src/index.ts` (thêm 60 dòng).
- **Sửa nợ đặc tả (ux, cùng phiên):** 5 P3 của `docs/ui/04-primitive.md` (thứ tự tông §3.5 · BR-13(i) bỏ "provider mật độ" · §3.1 cần `D-xx` nếu thêm Tailwind · whitelist gỡ `--badge-count-bg` · §5.1 ngoại lệ `DatePicker.labels.ariaLabel`) + 1 dòng chú thích `docs/ui/02-token.md` §3.3 (cách đọc theo §6 + `D-348`).
- **Sửa hồi quy test (fe):** `apps/admin-web/postcss.config.mjs` đổi `plugins: ["@tailwindcss/postcss"]` → **object map** `{ "@tailwindcss/postcss": {} }`. Vì `src/index.ts` bắt đầu re-export primitive có `import "./*.css"`, `test/format.test.ts` (qua `lib/format.ts` → `@ecommerce/ui`) chạm CSS; `postcss-load-config` của Vite/Vitest **không** load chuỗi trong mảng (Next thì có) ⇒ suite đỏ. Object map được cả hai loader hỗ trợ; **hành vi CSS của app không đổi** (cùng plugin).

### 1.3 DoD hàng — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm -r --if-present lint` | **0** | 0 error · **12 warning** (đều ở `apps/admin-web`, có sẵn từ trước; UI gói `--max-warnings=0` sạch) |
| `pnpm -r --if-present typecheck` | **0** | `packages/ui` + `apps/admin-web` — 0 lỗi |
| `pnpm -r --if-present test` | **0** | `packages/ui` **163/163** (nền 81 → **+82**) · `apps/admin-web` **60/60** |
| `pnpm --filter @ecommerce/ui build-storybook` | **0** | 15 story `Primitives/*`, mỗi story có `Default` + `AllStates` (sáng/tối/compact) |
| `pnpm gen:api` rồi `git diff --exit-code packages/api-client/src/schema.d.ts` | **0** | **0 diff** |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | **0** | vi **78** = en **78** |
| `pnpm --filter @ecommerce/ui run contrast` | **0** | tối **28/28** đạt AA |
| `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **14/14 bước · 503,6 s** (`TAT CA PHEP KIEM DAT`): build **0 error · 9 warning** · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck/lint/contrast/storybook/i18n/gen:api · DB **25/25** · test-cong **60/60** (tạm ẩn 2 tệp local `Y1`, hoàn lại ngay) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **377** tệp `.md` · 1124 link · 2310 backtick |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision` | 0 | DAT — 127 dòng |
| BR-02 grep hex/rgb ngoài token | 0 dòng | **0** |
| BR-03 `var(--nh-*)` / alias cấm | 0 dòng | **0 / 0** |
| BR-15 chuỗi Việt ngoài story/test + `next-intl` | 0 dòng | **0 / 0** |
| BR-20 `z-index` số thô | 0 dòng | **0** |
| BR-01/16/17 đếm | — | **15** `*.stories.tsx` · **15** `*.test.tsx` · axe **sáng + tối** trong mọi test |
| BR-24 type-âm | — | `IconButton` (`aria-label`) + `Spinner` (`label`) — `tsc` tiêu thụ `@ts-expect-error`, exit 0 |
| BR-13 tầng (i)+(ii) | — | (i) test density wrapper ở `Button.test.tsx`; (ii) `tokens.test.ts:182-187`; (iii) để `U44-4` |
| `git diff --exit-code packages/ui/src/tokens` | 0 | **rỗng** — BR-04 đạt |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U44-2`.**
- **Chuyển sang hàng sau (không phải việc dở):** `U44-3` (`ds` dựng 9 lớp phủ: Tooltip, Popover, DropdownMenu, Dialog, AlertDialog, Drawer, Toast, Combobox, DatePicker; cài `cmdk 1.1.1` + `sonner 2.0.8` + `react-day-picker 10.0.2` theo `D-349`). Sau đó `U44-4` (qa/a11y/rev), `U44-5` (F6/G6 + FF `tich-hop/ui`), `U44-n` (người xem Storybook + duyệt AA `D-351`).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên áp đúng `D-348`…`D-354` (N133) + `D-327`/`D-329`/`D-344`/`D-350`/`D-352`/`D-353`/`D-354`.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **`pnpm build` (Next) exit 1 — `EPERM symlink`** ở bước copy `output: "standalone"` (`.next/standalone/node_modules/**`); **compile + 4/4 static + lint + typecheck đều xanh**. Nợ **môi trường Windows** có sẵn (`D-335`, N121/N130, ghi ở `docs/ops/UI-43-deploy.md:64`), không do phiên này; chỉ hết khi bật Developer Mode hoặc CI Linux. | 🟡 | người/CI |
| 2 | **`apps/admin-web/postcss.config.mjs` đổi ngoài `packages/ui`** (object map) — bắt buộc để `pnpm -r test` xanh sau khi barrel re-export primitive có CSS; hành vi Next không đổi. Cần `U44-4` xác nhận ảnh route **0 đổi**. | 🟢 | `fe`/`qa` (`U44-4`) |
| 3 | **`pnpm-lock.yaml` +1.931/−267** — `radix-ui 1.8.1` kéo ~30 `@radix-ui/react-*`; phần còn lại là pnpm **sắp xếp lại** entry cùng phiên bản (không nâng cấp ngoài dự kiến). `pnpm install` bắt buộc khi triển khai. | 🟢 | `ops` (`U44-5`) |
| 4 | 5 P3 đặc tả đã sửa; **không** còn P3 của UI-44 (docreview vòng 2). | 🟢 | — |
| 5 | `Tabs` cao 38/34 đã đúng `D-354`; **pixel thật** chỉ đo ở `U44-4` (Playwright). | 🟢 | `qa` (`U44-4`) |
| 6 | Theme tối TẮT tới `WP-51`; 9 lớp phủ + `DatePicker` locale `vi`/`en` (`D-349`) chưa dựng — `U44-3`. | 🟠 | `ds` (`U44-3`) |
| 7 | Quyết định thẩm mỹ của người: biến thể AA nút chính (`D-351`) — vẫn mở. | 🟠 | người (`U44-n`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-2 → mở U44-3.**

- `PH next` ⇒ `U44-3` (`loai = ui`, bước `U2 dựng`, vai `ds`): dựng **9 lớp phủ** (Tooltip, Popover, DropdownMenu, Dialog, AlertDialog, Drawer, Toast, Combobox, DatePicker) trong `packages/ui/src/primitives/**`, mỗi cái story sáng/tối/compact + test Vitest + axe 0.
- Cài đúng 3 gói đã ghim `D-349`: `cmdk 1.1.1` (Combobox), `sonner 2.0.8` (Toast), `react-day-picker 10.0.2` (DatePicker) — **không** khai `date-fns` thủ công; kiểm `react-day-picker/locale` có `vi`/`en` không (nếu không, `Intl`/`labels`).
- Lớp phủ: `--z-dropdown`/`--z-overlay`/`--z-dialog`/`--z-toast`; focus trap + trả focus (BR-09); `Toast` không trap (BR-08); `Combobox` rỗng ≠ lỗi.
- Chạy trọn bộ cổng U2 + `kiem-tat-ca.ps1` exit 0; cổng `pnpm build` vẫn chạm nợ #1.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44-primitive` — commit `N134` (sản phẩm U2) + commit đóng phiên (handover + `agents/state/**` + `docs/agents/bang-phien-ui-1.md` + `07` §13) push ngay sau; `git log -1` để lấy SHA.
- **Không** push `tich-hop/ui` (chỉ hàng `dong-wp` mới FF); **không** mở PR (PR xếp chồng mở cuối chuỗi); **không** merge `main`.
- Diff so với `origin/tich-hop/ui`: **68 tệp · +7.256/−278** (trong đó `pnpm-lock.yaml` +1.931/−267; 60 tệp primitive mới; 15 là story, 15 test).

---

**Hàng rào agent** (phiên `N134`): `ux` **1 lượt** (5 P3 + 1 dòng `02` §3.3) · `ds` **3 lượt** (batch 1 = 8 primitive + cài `radix-ui`; batch 2 = 7 primitive; +2 ca test BR-13/BR-24; **2 lượt đầu chạm trần 70 turn nhưng sản phẩm đã đủ, ORCH tự đo lại toàn bộ**) · `fe` **1 lượt** (postcss object map). Hook báo "thiếu khối JSON cuối"/thiếu khoá = **dương tính giả đã biết** (N128–N133); mọi lượt đều có khối JSON. `git status` cuối: 68 tệp thuộc phạm vi WP; **0** tệp `.cs`; 0 migration.

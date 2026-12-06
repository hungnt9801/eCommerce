# Handover N135 — chuỗi `ui-1` · `U44-3` (WP-44 U2 dựng) — **XONG: 9 lớp phủ + 228 test UI + Storybook + cổng nhẹ `exit 0`**

- **Ngày:** 29/11/2026 · **WP:** WP-44 · **Hàng:** `U44-3` (`loai = ui`, bước `U2 dựng`, vai `ds`) · **Phiên:** N135
- **Nhánh WP:** `feat/ui-wp44-primitive` · **Nhánh tích hợp:** `tich-hop/ui` (đỉnh `98ae6cc`; **chưa** FF — hàng `U44-3` không phải `dong-wp`)
- **Trạng thái hàng:** ✅ **XONG** — `packages/ui/src/primitives/**` có **24 primitive** (15 của U44-2 + **9 lớp phủ** của U44-3), **228 test UI** (nền 163 → **+65**), 24 story / 24 test file, `build-storybook` xanh, cổng nhẹ `kiem-tat-ca.ps1` **exit 0**; **0 tệp `.cs`, 0 migration**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N135)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp44-primitive` = `d27aca4` (N134), khớp `origin` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` — healthy (5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | **0** | XANH — "WP-44 không có mã tài liệu" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 378 tệp · 1125 link · 2314 backtick |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U44-3` | 0 | **`PHIEN=N135`** |

### 1.2 Sản phẩm U2 — nhóm lớp phủ (9 primitive)

`packages/ui/src/primitives/**` thêm **36 tệp** (9 × 4):

| Nhóm | # | Primitive | Ghi chú triển khai |
|---|---|---|---|
| Batch 1 | 1 | `Tooltip` | Radix; `content` bắt buộc ở kiểu TS; nền `--surface-topbar` / chữ `--topbar-text`; delay 300/100; `Esc` đóng; focus trigger hiện |
| | 2 | `Popover` | Radix; `aria-expanded`; `modal` ⇒ trap + trả focus + khoá cuộn; Esc/click ngoài đóng |
| | 3 | `DropdownMenu` | Radix; API `items: MenuItem[]` + `closeOnSelect`; item cao `--control-h`; destructive `--action-danger`; separator dùng `Separator` |
| | 4 | `Dialog` | Radix; `title` + `labels.close` bắt buộc; sizes 400/520/720; trap + khoá cuộn + trả focus; `dismissible` mặc định true |
| | 5 | `AlertDialog` | Radix; `title`/`description`/`labels.confirm`/`labels.cancel` bắt buộc; focus mặc định vào Cancel; Esc = Cancel; **không** đóng bằng click overlay |
| Batch 2 | 6 | `Drawer` | Radix Dialog dạng sheet (không `vaul`); `side` right/left; `width` 400; trap + khoá cuộn + trả focus |
| | 7 | `Toast` | `sonner 2.0.8`; 5 tone; dải nhấn trái `--<tone>`; chip icon `--<tone>-soft`/`-on-soft`; `aria-live` polite, error assertive; 4000/8000ms; tối đa 3; **không trap, không cướp focus** |
| | 8 | `Combobox` | `cmdk 1.1.1`; trigger như `Input`; `labels.empty`+`labels.clear` bắt buộc; `loading`/`error`; single/multiple (chip + nút xoá `aria-label`); trap + trả focus; **không tự fetch** |
| | 9 | `DatePicker` | `react-day-picker 10.0.2` trong `Popover` modal; single/range; `labels.ariaLabel`+`prevMonth`+`nextMonth` bắt buộc; trigger `dd/MM/YYYY` cả `vi`/`en` bằng `Intl`; `min`/`max` bằng matcher `{before|after}` |

- Cài **đúng `D-349`** bằng `pnpm --filter @ecommerce/ui add --save-exact cmdk@1.1.1 sonner@2.0.8 react-day-picker@10.0.2`; **không** khai `date-fns` trực tiếp (`grep package.json` = 0). `react-day-picker 10.0.2` export `vi` + `enUS` (không có `en`) ⇒ DatePicker mặc định `vi`, `en*` → `enUS`.
- `src/test/setup.ts` thêm polyfill tối thiểu cho Radix/sonner: `ResizeObserver`, pointer capture, `scrollIntoView` (batch 1) + `matchMedia`, `requestAnimationFrame`/`cancelAnimationFrame` (batch 2).
- Export named qua **duy nhất** `src/index.ts`; 24 story `Primitives/*` + 24 `*.test.tsx`.
- **Sửa hồi quy gốc:** `Toast.tsx` có JSX cấp module (`TONE_ICONS`) làm `apps/admin-web` (vitest `environment: "node"`, JSX classic) nổ `React is not defined` khi barrel được nạp; đổi thành factory `createToneIcons()` gọi trong thân `ToastProvider` — đúng quy ước repo (không `import React`).

### 1.3 DoD hàng — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui typecheck` | **0** | 0 lỗi |
| `pnpm --filter @ecommerce/ui lint` | **0** | `--max-warnings=0` sạch |
| `pnpm --filter @ecommerce/ui test` | **0** | **228/228** · 29 tệp (nền 163 → **+65**: batch 1 +33, batch 2 +32) |
| `pnpm --filter @ecommerce/admin-web test` | **0** | **60/60** · 6 tệp (sau khi sửa `Toast.tsx`) |
| `pnpm -r --if-present lint` (gốc) | **0** | 0 error · **12 warning** (đều ở `apps/admin-web`, có sẵn từ trước) |
| `pnpm -r --if-present typecheck` (gốc) | **0** | `packages/ui` + `apps/admin-web` — 0 lỗi |
| `pnpm --filter @ecommerce/ui build-storybook` | **0** | 24 story `Primitives/*`; cảnh báo `MODULE_LEVEL_DIRECTIVE` của deps Radix là vô hại |
| `pnpm gen:api` rồi `git diff --exit-code packages/api-client/src/schema.d.ts` | **0** | **0 diff** — 82/82 path |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | **0** | vi **78** = en **78** |
| `pnpm --filter @ecommerce/ui run contrast` | **0** | tối **28/28** đạt AA (5 WARN sáng E1–E5 là nợ `D-344` có sẵn) |
| `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **14/14 · 409,7 s** (`TAT CA PHEP KIEM DAT`): dotnet build **0 lỗi** · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck/lint/contrast/storybook/i18n/`gen:api` · DB **25/25** · test-cong **60/60** (tạm dời 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` rồi hoàn lại ngay) |
| `pnpm build` (gốc) | **1** | `EPERM symlink` **chỉ** ở bước copy `output: "standalone"`; **compile 16,3 s + 4/4 static xanh** — nợ môi trường Windows có sẵn `D-335`, không do phiên |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS (đo sau khi viết handover) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision` | 0 | DAT |
| BR-02 grep hex/rgb ngoài token | 0 dòng | **0** |
| BR-03 `var(--nh-*)` / alias cấm | 0 dòng | **0 / 0** |
| BR-15 chuỗi Việt ngoài story/test + `next-intl` | 0 dòng | **0 / 0** |
| BR-20 `z-index` số thô | 0 dòng | **0** |
| BR-23 deep import `@ecommerce/ui/src` | 0 dòng | **0** |
| BR-01/16/17 đếm | — | **24** `*.stories.tsx` · **24** `*.test.tsx` · axe **sáng + tối** trong mọi test |
| BR-24 type-âm | — | `Tooltip.content`, `Dialog.title`+`labels.close`, `AlertDialog` 4 prop, `Combobox.labels.empty/clear`, `DatePicker.labels.*` — `tsc` tiêu thụ `@ts-expect-error` |
| `git diff --exit-code packages/ui/src/tokens` | 0 | **rỗng** — BR-04 đạt |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U44-3`.**
- **Chuyển sang hàng sau (không phải việc dở):** `U44-4` (`qa`·`a11y`·`rev`): testplan phủ mọi BR của `04-primitive`, bàn phím từng primitive, so ảnh story, xác nhận **0 ảnh route** đổi, đo pixel `Tabs` 38/34 và các lớp phủ. Sau đó `U44-5` (F6/G6 + FF `tich-hop/ui`), `U44-n` (người xem Storybook + duyệt AA `D-351`).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên áp đúng `D-348`…`D-354` (N133), đặc biệt `D-349` (4 gói runtime ghim chính xác, không `date-fns` thủ công), `D-350` (CSS thuần + `cva`), `D-353` (nhãn qua `labels`).

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **`pnpm build` (Next) exit 1 — `EPERM symlink`** ở bước copy `output: "standalone"`; compile + 4/4 static + lint + typecheck đều xanh. Nợ môi trường Windows có sẵn (`D-335`, N121/N130, `docs/ops/UI-43-deploy.md:64`). | 🟡 | người/CI |
| 2 | **`pnpm-lock.yaml` tăng** do 3 gói runtime `D-349` (`cmdk 1.1.1`, `sonner 2.0.8`, `react-day-picker 10.0.2` + transitive `date-fns`/`@date-fns/tz`). `pnpm install` **bắt buộc** khi triển khai. | 🟢 | `ops` (`U44-5`) |
| 3 | **`tools/ecommerce-{run-chung,start}.ps1`** (local, gitignored) dùng API chỉ-Windows ⇒ test-cong `Y1` đỏ nếu có mặt; cổng chạy bằng cách dời tạm rồi hoàn lại (đúng tiền lệ N126–N134). | 🟢 | môi trường |
| 4 | Nhãn tháng/thứ `DatePicker`: `react-day-picker/locale` v10.0.2 chỉ có `enUS` (không `en`) ⇒ map `en*`→`enUS`; `a11y` cần xác nhận nhãn `vi`/`en` đúng ở `U44-4`. | 🟢 | `a11y` (`U44-4`) |
| 5 | `Toast` chuyển `aria-live` sang `assertive` khi có toast error bằng provider (giới hạn sonner) — `a11y` kiểm lại hành vi screen reader ở `U44-4`. | 🟢 | `a11y` (`U44-4`) |
| 6 | Overlay portal ra `body` nên trong Storybook nội dung popup theo theme toolbar, không theo khối `AllStates`; `qa`/`a11y` xác nhận ảnh + axe sáng/tối ở `U44-4`. | 🟢 | `qa`/`a11y` (`U44-4`) |
| 7 | Quyết định thẩm mỹ của người: biến thể AA nút chính (`D-351`) — vẫn mở. | 🟠 | người (`U44-n`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-3 → mở U44-4.**

- `PH next` ⇒ `U44-4` (`loai = ui`, bước `U3 kiểm`, vai `qa`·`a11y`·`rev`): viết testplan `UI-44-testplan.md` (sinh ở hàng này) phủ **24 BR** của `docs/ui/04-primitive.md` (mỗi primitive ≥ 1 ca); bàn phím từng primitive; so ảnh **story** (24 × 3 trạng thái) và xác nhận **0 ảnh route** đổi; đo pixel `Tabs` 38/34 + kích thước lớp phủ; axe story sáng/tối; rev đối chiếu D1–D8 + `D-348`…`D-354`.
- Chạy trọn bộ cổng U3 + `kiem-tat-ca.ps1` exit 0; cổng `pnpm build` vẫn chạm nợ #1 (`D-335`).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44-primitive` — `9ab98bc` (batch 1: 5 lớp phủ + 33 test) · `35e1724` (batch 2: 4 lớp phủ + 31 test + 3 gói `D-349`) · `604ce74` (fix JSX cấp module của `Toast`) · commit đóng phiên (handover + `agents/state/**` + `docs/agents/bang-phien-ui-1.md` + `07` §13) push ngay sau; `git log -1` để lấy SHA.
- **Không** push `tich-hop/ui` (chỉ hàng `dong-wp` mới FF); **không** mở PR (PR xếp chồng mở cuối chuỗi); **không** merge `main`.
- Diff so với `origin/tich-hop/ui`: 9 thư mục primitive mới (36 tệp) + `index.ts` + `test/setup.ts` + `package.json` + `pnpm-lock.yaml`.

---

**Hàng rào agent** (phiên `N135`): `ds` **3 lượt** (batch 1 = 5 primitive; batch 2 = 4 primitive + 3 gói, chạm trần 70 turn rồi tiếp 2 lượt để sửa 6 ca đỏ + hồi quy root). Hook báo "thiếu khối JSON cuối" ở lượt batch 1 = **dương tính giả đã biết** (N128–N134); các lượt còn lại đều có khối JSON. `git status` cuối: 0 tệp ngoài phạm vi; **0** tệp `.cs`; 0 migration.

# Handover N126 — chuỗi `ui-1` · `U42-2` (WP-42 U2 dựng) — **XONG: token v2 + theme tối + mật độ + ThemeProvider + Storybook + script tương phản; `D-345`**

- **Ngày:** 29/11/2026 · **WP:** WP-42 · **Hàng:** `U42-2` (`loai = ui`, bước `U2 dựng`, vai `ds`) · **Phiên:** N126
- **Nhánh WP:** `feat/ui-wp42-token` (đỉnh `9828de0` + 3 commit tài liệu N125; phiên này thêm code) · **Nhánh tích hợp:** `tich-hop/ui`
- **Trạng thái hàng:** ✅ **XONG** — DoD U2 đạt (mọi cổng sản phẩm xanh; 1 mục `kiem-tat-ca` đỏ **chỉ** vì 2 tệp local gitignored của máy dev — xem §5).

## 1. Đã xong

### 1.1 Baseline mở phiên (N126)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch` · `git status --short` · `git branch --show-current` | 0 | cây sạch; nhánh `feat/ui-wp42-token` (HEAD = `origin/feat/ui-wp42-token` @ `2740bf7`; 0 behind / 3 ahead `origin/tich-hop/ui` @ `9828de0`) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy) |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-42` | **0** | XANH — "WP-42 không có mã tài liệu" |
| `pnpm lint` | 0 | 0 error · 12 warning (nền, không đổi) |
| `pnpm -r --if-present typecheck` | 0 | `packages/ui` + `apps/admin-web` Done |
| `pnpm test` (admin) | 0 | **60/60** |
| `pnpm --filter @ecommerce/ui test` | 0 | **4/4** |
| `pnpm build` | 1 | `✓ Compiled successfully 13.1s` + `✓ Generating static pages (4/4)`; đỏ **chỉ** pha copy `output:"standalone"` `EPERM symlink` (Windows — env, `D-339`/`D-340`) |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — 357 tệp `.md` · 1084 link · 2180 backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

### 1.2 Sản phẩm U2 (vai `ds`, N126)

| Tệp | Nội dung |
|---|---|
| `packages/ui/src/tokens/tokens.css` | Tầng gốc `/* @primitive:begin */…/* @primitive:end */` (hex một lần, gồm `--nh-yellow-300 #FDE047`/`--nh-yellow-950 #422006` theo `D-344` P2#2); tầng ngữ nghĩa sáng đủ 6 nhóm + M-13/M-14/M-15 + **20 legacy alias** literal y hệt `globals.css` cũ; thang chữ Inter 14px; khoảng cách 4px; bo góc/bóng/z-index/chuyển động + `@media (prefers-reduced-motion)`; mật độ (§3.11) |
| `packages/ui/src/tokens/theme.css` | **Chỉ** `[data-theme="dark"]` theo bảng `02-token` §3.10 (0 hex; đủ mọi token ngữ nghĩa kể cả `--warning-soft-2`/`--warning-on-soft-2`; `--action-primary #047857`) |
| `packages/ui/src/tokens/Tokens.stories.tsx` | Catalog token (palette/semantic/type/space/radius/shadow/motion/density + story Compare sáng×tối×comfortable/compact), inline `var(--…)` |
| `packages/ui/src/lib/theme.ts` | `resolveTheme`/`resolveDensity` + hằng **`DARK_THEME_ENABLED=false`** (thuần, không import `next`) |
| `packages/ui/scripts/check-contrast.mjs` | WCAG 2.1 trên bảng §3.10 (bắt buộc) + §2.1 E1–E5 (chỉ WARN, nợ AA) — exit 1 nếu cặp tối nào dưới ngưỡng |
| `packages/ui/.storybook/{main,preview}.tsx` | Framework `@storybook/nextjs-vite`; addon a11y + themes; toolbar theme (sáng/tối) + mật độ + ngôn ngữ (affordance) |
| `packages/ui/package.json` | +5 devDep **ghim chính xác** (`storybook`/`@storybook/nextjs-vite`/`@storybook/addon-a11y`/`@storybook/addon-themes` `10.6.9`; `vite 8.4.0`) + script `storybook`/`build-storybook`/`contrast` |
| `apps/admin-web/app/globals.css` | Bỏ khối `:root` cũ; viết lại `.nh-btn/.nh-btn-primary/.nh-input/.nh-table/.nh-card` **trên token** giữ literal y hệt (0 pixel sáng); `.nh-input:focus` dùng `--focus-ring`; height qua `--control-h`/`--row-h`/`--table-header-h`; giữ `body`/`.tabular`/`@media print` |
| `apps/admin-web/lib/theme.ts` + `app/layout.tsx` | ThemeProvider **server** đọc cookie `nh-theme`/`nh-density` ⇒ `<html lang data-theme data-density>` (không nháy); cờ tối TẮT ⇒ luôn `light` |
| `apps/admin-web/lib/theme-actions.ts` | Server Action ghi cookie `nh-density` (thật) + `nh-theme` (dành tương lai) |
| `apps/admin-web/components/shell/{ThemeDensityControls,Topbar}.tsx` | Công tắc **mật độ chạy thật** + công tắc **theme disabled** ("Áp dụng từ WP-51"); **giữ** `userName`/`business`/form "Đăng xuất" |
| `apps/admin-web/package.json` | +`@ecommerce/ui: workspace:*` (gói đã dùng qua `@import`/`transpilePackages` nhưng chưa khai ⇒ tsc không resolve) |

### 1.3 DoD U2 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` | 0 | 0 error · 12 warning (nền, không tăng) |
| `pnpm -r --if-present typecheck` | 0 | 2 gói Done |
| `pnpm --filter @ecommerce/ui test` | 0 | **71/71** (baseline 4 → **+67**) |
| `pnpm test` (admin) | 0 | **60/60** (không giảm) |
| `pnpm --filter @ecommerce/ui build-storybook` | **0** | "Storybook build completed successfully" |
| `node packages/ui/scripts/check-contrast.mjs` | **0** | theme tối **27/27** cặp đạt AA (text/surface 11.87; action-primary-fg 5.48/7.68/9.72; warning-soft-2 tối 11.06; border-strong 3.07; focus-ring 5.75); E1–E5 sáng chỉ WARN (nợ AA `D-344` Q1) |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 82/82 path, **0 diff** |
| BR-01 semantic hex (sau `@primitive:end`) | — | **0** |
| BR-01 `theme.css` hex | — | **0** |
| BR-15 hex trong `packages/ui/src/**/*.tsx` (trừ `/tokens/`) | — | **0** |
| BR-17 `grep -REn 'data-theme="dark"' apps/admin-web --include='*.ts' --include='*.tsx' \| wc -l` | — | **0** (mã app; ca test gói đã đổi sang regex để lệnh hợp đồng không bắt nhầm qua symlink `node_modules`) |
| `pnpm build` | 1 | `✓ Compiled successfully 14.0s` + `4/4 static`; đỏ **chỉ** `EPERM symlink` pha standalone (env, `D-339`/`D-340`) — KHÔNG đổi `output` |
| `pwsh -File tools/kiem-tat-ca.ps1` | 1 | Bước **[0]–[10] XANH**: `dotnet build exit=0 · 0 lỗi` (141,5s) · unit (25,3s) · integration (31,7s) · mermaid (31s) · FE typecheck 0 · FE lint 0 error/12 warning · `gen:api` 0 · DB **25/25 DAT**. Step **[11]** `test-cong-kiem` 59/60 — Y1 đỏ do **2 tệp local gitignored** (xem §5) |
| `tools/test-cong-kiem.ps1` (khi tạm ẩn 2 tệp local, hoàn lại ngay) | **0** | **60/60 DAT · 0 HỎNG** |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U42-2`.** 0 tệp đang sửa dở; cây chỉ có thay đổi của phiên.
- Không có phần nào của `hang.noiDung` bị bỏ: token/theme/ThemeProvider/Topbar switch/Storybook/story/script tương phản đều xong.
- `U42-3` (U3 kiểm: so ảnh 27 route sáng 0 khác + bộ ảnh tối/compact + a11y 2 theme + rev) là **hàng kế**, không thuộc phiên này.

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 `.cs`. (`pnpm-lock.yaml` đổi do thêm 5 devDep Storybook/vite — không phải migration.)

## 4. Quyết định mới

| `D-xx` | Trạng thái | Tóm tắt |
|---|---|---|
| **`D-345`** | TẠM CHỐT (DEC, N126) | ① Thêm **`vite 8.4.0`** devDependency (`packages/ui`) — peer bắt buộc của `@storybook/nextjs-vite@10.6.9`/`builder-vite` (0 KB runtime, MIT; giữ `@vitejs/plugin-react 6.3.0`; vitest giữ vite 7.3.7 lồng). ② Topbar: `ThemeProvider` đọc cookie `nh-theme`/`nh-density` nhưng **`DARK_THEME_ENABLED=false`** ⇒ app luôn `data-theme="light"` tới WP-51 (bật = 1 dòng); **mật độ thật** — bind `.nh-btn`/`.nh-input`/`.nh-table` vào `--control-h`/`--row-h`/`--table-header-h` (comfortable 0 pixel); công tắc theme **disabled** "Áp dụng từ WP-51". `reviewBefore = U42-3 · WP-51 · merge tich-hop/ui → main · release`. |

`D-345` đã có dòng trong `docs/agents/hang-doi-xem-lai.md`. `storybook` + addon đã ghim ở `D-329` (không lặp).

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **Theme tối phải MẶC ĐỊNH TẮT tới WP-51** (`BR-17`): `.nh-*` hardcode `#fff` ⇒ bật tối app-wide vỡ AA (trắng/`#34D399`=1.92, trắng/`#60A5FA`=2.54, `#E2E8F0`/`#fff`≈1.23). `DARK_THEME_ENABLED=false` giữ đúng; bật ở `WP-51` sau khi gỡ `.nh-*` | 🟠 | `ds`/`fe` (`WP-51`) |
| 2 | **Ngoại lệ AA theme sáng E1–E5** giữ màu thương hiệu Nhanh (nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86) — chuyển biến thể AA ở `U44-n` (`D-344` Q1) | 🟠 | người xem + `qa`/`a11y` (`U44-n`) |
| 3 | **`kiem-tat-ca.ps1` step [11] Y1 đỏ do 2 tệp LOCAL gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` (`.git/info/exclude:13-14`) dùng API chỉ-Windows; Y1 quét mọi script `tools/`. Khi tạm ẩn 2 tệp ⇒ **60/60 DAT (exit 0)**. **Không** do WP-42 (0 tệp `tools/` trong diff). Ảnh hưởng `-DayDu` ở `U42-4` trên chính máy này | 🟡 | người/local env (dời/xoá 2 tệp trước `-DayDu`) |
| 4 | `pnpm build` đỏ `EPERM symlink` pha standalone trên Windows (env, `D-339`/`D-340`); `✓ Compiled successfully` OK. CI/Linux xanh | 🟡 | người/CI |
| 5 | Storybook build in warning rolldown "module level directive (`'use client'`) may not be preserved" — **không** fatal, build exit 0 | 🟢 | `ds`/`WP-44` (khi có primitive `"use client"`) |
| 6 | Nợ mang từ N124 (không do phiên này): `Nfr001` flaky (`D-341`, chủ `qa`/`W18-4`); harness so ảnh phụ thuộc DB dev (F-03 → `U42-4`/`U51-4`); checker testplan `## §1.` (`D-334`, chủ người) | 🟠 | `qa`/người |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-42 U2 (`U42-2` đạt) → mở `U42-3`.**

- `PH next` ⇒ hàng kế `U42-3` (U3 kiểm, vai `qa · a11y · rev`): so ảnh 27 route theme **sáng 0 khác** so ảnh chuẩn WP-41, **trừ** đúng 3 route M-15 (`customer/list`, `customer/[id]`, `settings/staff`); thêm bộ ảnh **tối/compact** + ảnh story; a11y tương phản **cả 2 theme**; rev.
- Đọc `docs/ui/02-token.md` §7 (danh sách ảnh dự kiến đổi = 3 route) + `docs/ui/02-token.md` §3.10 (bảng AA tối) + `docs/reviews/UI-42-docreview.md`.
- Không làm lại U1/U2; theme sáng **chỉ** 3 route M-15 được đổi ảnh.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp42-token` cắt từ `origin/tich-hop/ui` @ `9828de0`; phiên N126 thêm commit **code + docs + state** (`packages/ui/**`, `apps/admin-web/**`, `pnpm-lock.yaml`, `docs/**`, `agents/state/**`) ⇒ **SHA cuối ghi ở câu trả lời / `git log -1`**. Nhánh WP push `origin` sau commit.
- **Chưa** đẩy FF lên `tich-hop/ui` (U2 chỉ dựng; FF thực hiện ở hàng `U42-4` `dong-wp` khi G6 xanh, phương án B).

---

**Hàng rào agent** (phiên `N126`): `decider` ×1 (`D-345`; hook báo "thiếu khối JSON cuối" = **dương tính giả** đã biết, JSON có trong hand-back; `check-agent-artifact -Kind decision -Id D-345` = **DAT**) · `ds` ×2 (vòng 1 dựng toàn bộ; vòng 2 sửa 1 dòng `tokens.test.ts` cho BR-17 grep = 0) · ORCH tự chạy mọi cổng (không tin số vai báo). `git status` cuối: đúng phạm vi `ds` + ORCH, 0 tệp ngoài vùng.

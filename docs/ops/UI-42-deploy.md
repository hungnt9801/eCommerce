# Triển khai `UI-42` — token v2 + theme sáng/tối + mật độ + Storybook, bước F6 OPS (29/11/2026)

> Phiên `N128`, nhánh `feat/ui-wp42-token`, chuỗi `ui-1`, WP-42 hàng `U42-4`. Quyết định liên quan: `D-327` (chuỗi nền tảng UI),
> `D-329` (Storybook + `nextjs-vite`), `D-330`/`D-336` (ESLint/Vitest/axe + `plugin-react`), `D-344` (5 câu token + nợ AA sáng E1–E5),
> `D-345` (ghim `vite 8.4.0`; cờ tối tắt + mật độ thật), `D-346` (gỡ dải công tắc khỏi Topbar), `D-335` (`dotnet` env-blocked),
> `D-334` (nợ checker testplan). Đây là WP **THUẦN FE** — **0 migration, 0 biến môi trường mới, 0 thay đổi .NET**.

## 1. Phạm vi

- Nhánh/PR: `feat/ui-wp42-token` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④; `tich-hop/ui` xếp trên `tich-hop/gd3`).
- **`packages/ui`:**
  - Token v2 `src/tokens/tokens.css` + `src/tokens/theme.css`: primitive hex-một-lần + ngữ nghĩa 6 nhóm + 20 legacy literal y hệt;
    `@theme` (Tailwind 4) · `[data-theme=dark]` (0 hex, chỉ `var()`) · `[data-density=compact]` (`--control-h`/`--row-h`/`--table-header-h`);
    thang chữ/space/radius/shadow/z/motion/reduced-motion.
  - `ThemeProvider` **server-side**: `apps/admin-web/lib/theme.ts` (`getThemeState`; dùng `resolveTheme`/`resolveDensity` —
    hai hàm nằm ở `packages/ui`) + `apps/admin-web/lib/theme-actions.ts` (ghi cookie `nh-theme`/`nh-density`); hằng
    **`DARK_THEME_ENABLED=false`** sống ở `packages/ui/src/lib/theme.ts:17` và được `@ecommerce/ui` re-export — `apps/admin-web`
    chỉ nhận lại, không định nghĩa lại.
    `apps/admin-web/app/layout.tsx` đặt `data-theme`/`data-density` **ngay HTML đầu** ⇒ không nháy (FOUC), 0 KB JS,
    `<html>` là server component.
  - Storybook **10.6.9**: `.storybook/main.ts` + `.storybook/preview.tsx` (`@storybook/nextjs-vite` + `addon-a11y` + `addon-themes`),
    story catalog `src/tokens/Tokens.stories.tsx` (sáng + tối + compact), script `storybook` · `build-storybook` · `contrast`.
  - `scripts/check-contrast.mjs` — tính WCAG cho **28 cặp** token theme tối trực tiếp từ `tokens.css`/`theme.css`; `exit 0` khi **28/28** AA.
  - Test: `src/tokens/tokens.test.ts` (**59 ca**) · `src/lib/theme.test.ts` (9 ca) · tổng `@ecommerce/ui` **72/72** (thêm `cn` 3 + `stack` 1).
- **`apps/admin-web`:** lớp `.nh-*` trong `app/globals.css` ánh xạ sang token (D2); **theme sáng KHÔNG đổi** — đo bằng ảnh chuẩn route:
  **0 px ngoài danh sách M-15**; chỉ **2 ảnh M-15** (`16-customer-list.png`, `17-customer-detail.png`) đổi đúng "danh sách ảnh dự kiến đổi"
  của đặc tả; `18-settings-staff.png` dưới ngưỡng `maxDiffPixelRatio 0.001` ⇒ **không** đổi (`D-346` ①(4)).
- **`D-346`:** gỡ dải `ThemeDensityControls` khỏi `apps/admin-web/components/shell/Topbar.tsx` (gỡ `<ThemeDensityControls density={density} />`
  + import + `getThemeState`/`density` nếu không còn dùng); **giữ** tệp component, `setDensityAction`/`setThemeAction`, `ThemeProvider`,
  cookie, và Storybook toolbar — công tắc dời sang menu người dùng ở `WP-47` (hàng `U47-1`). App **luôn** phát `data-theme="light"`
  với `DARK_THEME_ENABLED=false` tới `WP-51` (BR-17; `.nh-*` hardcode `#fff` ⇒ bật tối app-wide vỡ AA).
- **Phụ thuộc (đổi `pnpm-lock.yaml`):** Storybook `10.6.9` (`storybook`, `@storybook/nextjs-vite`, `@storybook/addon-a11y`,
  `@storybook/addon-themes`) + **`vite 8.4.0`** (devDependency — peer bắt buộc của `nextjs-vite`, `D-345` Q1), toàn bộ **build-time,
  0 KB runtime**; `@ecommerce/ui` trở thành workspace dependency của `apps/admin-web`. **Không có gói runtime mới.**
- **Cổng máy (OPS, `U42-4`):** `tools/kiem-tat-ca.ps1` thêm **2 bước** chạy ở **cổng mặc định** (không chỉ `-DayDu`), ngay sau
  `FE: lint (pnpm lint)`:
  - `FE: tuong phan token (check-contrast)` — `node packages/ui/scripts/check-contrast.mjs` tại gốc repo, log `fe-contrast.log`,
    `throw` khi exit != 0 (`D-344` Q1: 5 WARN theme sáng E1–E5 **không** làm đỏ).
  - `FE: build Storybook (build-storybook)` — `pnpm --filter @ecommerce/ui build-storybook` tại gốc repo, log `fe-storybook.log`,
    `throw` khi exit != 0 (`D-329`, `D-345`).
  - `tools/test-cong-kiem.ps1` NHÓM 1c: thêm 2 khoá `fe-contrast.log` + `fe-storybook.log` vào `$buocBatBuoc` (15 → **17 khoá**) để
    "cổng của cổng" bắt buộc 2 bước mới (chống "bước bị xoá mà cổng vẫn xanh").
- **Migration:** **0** (không `migrations add`, không chạm schema). `DbMigrator` không áp gì mới; **không** cần `pg_dump`.
- **Biến môi trường:** **0** mới (§2). **.NET:** **0** thay đổi (không đổi C#, không đổi `eCommerce.slnx`/`Directory.Packages.props`).
- **KHÔNG sửa** `.github/workflows/ci.yml` (bản vá CI cho chuỗi là việc của `U51-4`/người).

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- **`DARK_THEME_ENABLED`** là **hằng số trong mã nguồn** (`packages/ui/src/lib/theme.ts:17`), **không phải** biến môi trường;
  `false` tới `WP-51` (BR-17). Bật tối = sửa 1 dòng + `D-xx`/kiểm lại AA (không phải đổi `.env`).
- Cookie `nh-theme` / `nh-density` là **sở thích hiển thị của trình duyệt** (không bí mật, không lưu server); `nh-theme` bị kẹp `light`
  khi cờ tắt.
- `E2E_WEB` (tuỳ chọn sẵn có của harness/`tools/e2e.ps1`) **không** phải biến của Host — chỉ dùng khi cổng 3000 bị chiếm (`D-335`).
- `.next/BUILD_ID` + Host DLL là **điều kiện chạy** của harness so ảnh (đã bật ở `tools/e2e.ps1`), không phải biến môi trường.
- Không khai gì mới ở `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (PR `feat/ui-wp42-token` → `tich-hop/ui`): `packages/ui` (token v2, theme, Storybook, `check-contrast`) +
   `apps/admin-web` (ánh xạ `.nh-*`, `lib/theme*`, `app/layout.tsx`, `Topbar.tsx` theo `D-346`) + 2 bước cổng. Không có migration
   ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — BẮT BUỘC:** `pnpm-lock.yaml` **đã đổi** trong WP-42 vì thêm Storybook `10.6.9` + `vite 8.4.0` (devDependency,
   `D-345` Q1) và `@ecommerce/ui` là workspace dep của `apps/admin-web`. Đây là **gói build-time, 0 KB runtime**; **không** có gói
   runtime mới, không đổi `apps/admin-web` runtime dependency. Chạy ở gốc repo.
3. **Build FE** ở gốc repo: `pnpm build` (tạo `.next/BUILD_ID` cho `next start` của harness) — phải xanh.
4. **Build Storybook:** `pnpm --filter @ecommerce/ui build-storybook` — đầu ra `packages/ui/storybook-static/` **đã gitignore**
   (`packages/ui/.gitignore` dòng 2); xanh = story + addon + vite biên dịch được.
5. **Cổng đầy đủ:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` — phải xanh, gồm 2 bước mới (`FE: tuong phan token`,
   `FE: build Storybook`) + `Web Admin: so anh 27 route` (cần Host DLL + cổng 3000 trống). **Đã chạy xanh trong `N128`** (ORCH,
   `exit 0` · 24/24 · 937,5 s — §5), khi tạm ẩn 2 tệp local gitignored (`Y1` — môi trường) và hoàn lại ngay sau lượt chạy.
6. **Ảnh chuẩn là artefact commit:** 27 PNG route trong `apps/admin-web/e2e/visual/__screenshots__/` + **5 PNG story**
   (`story-compare`, `story-semantics-light`, `story-semantics-dark`, `story-density`, `story-typescale`) — **git commit**, không gitignore
   (chỉ `.run/` và `packages/ui/storybook-static/` là gitignore). WP-42 cập nhật **đúng** 2 ảnh route M-15 (`16`, `17`) + thêm **5** ảnh
   story; ảnh ngoài danh sách ⇒ **phục hồi**, không nhận (`ui-pipeline` §3, `D-346`).
7. Harness story (`apps/admin-web/e2e/visual/playwright.story.config.ts` + `specs-story/tokens.spec.ts`) là **test-only** chạy tay bởi
   `qa` (không phải bước cổng); cần `storybook-static/` bước 4.
8. **Không** chạy `dotnet ef database update` (cấm); **không** tắt bước CI nào để xanh (K-03).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi | Ghi chú |
|---|---|---|
| 2 bước cổng mới (`FE: tuong phan token`, `FE: build Storybook`) | `git checkout <sha-trước-U42-4> -- tools/kiem-tat-ca.ps1 tools/test-cong-kiem.ps1` (hoặc `git revert <sha commit U42-4>`) | Cổng trở về trước `U42-4`. Không chạm dữ liệu/`.NET`. |
| Dải `ThemeDensityControls` ở Topbar (`D-346`) | `git revert <sha commit U42-3>` hoặc thêm lại **3 dòng** ở `apps/admin-web/components/shell/Topbar.tsx` (import · `getThemeState`/`density` · `<ThemeDensityControls density={density} />`) | Khôi phục dải công tắc trên Topbar; 0 migration/0 dữ liệu/0 API. Nếu đã cập nhật 2 ảnh M-15 thì revert kèm 2 PNG đó. |
| Tắt/tháo theme tối | Cờ tối **đã tắt** (`DARK_THEME_ENABLED=false`); muốn tháo hẳn token tối: `git checkout <sha-trước-U42-2> -- packages/ui/src/tokens/ apps/admin-web/lib/theme.ts apps/admin-web/lib/theme-actions.ts apps/admin-web/app/layout.tsx` | App vẫn sáng vì `resolveTheme` luôn trả `light`; cookie `nh-theme` trên trình duyệt không gây hiệu ứng xấu khi cờ tắt (không cần dọn phía client). |
| Storybook + `vite 8.4.0` (devDep, `D-345` Q1) | Xoá 4 dòng `@storybook/*` + `storybook` + `vite` khỏi `packages/ui/package.json` + `pnpm install`; hoặc `git revert <sha commit U42-2>` | Build-time, **0 KB runtime**; gỡ không ảnh hưởng app chạy. |
| Ảnh chuẩn route/story | `git checkout <sha> -- apps/admin-web/e2e/visual/__screenshots__/` (7 PNG: `16`, `17` route + 5 `story-*.png`) | Ảnh chuẩn là artefact commit ⇒ khôi phục = lấy lại đúng bộ PNG/bản config trước. |
| Dữ liệu | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`; **không** cần `pg_dump`. |

- Không revert migration (không có migration). Không tắt bước CI nào để xanh (K-03).

## 5. Cổng (số đo)

> Số dưới đây **đã đo được** trên `feat/ui-wp42-token`. Nguồn chính: `docs/nhanh/handover-n127.md` — **số của `U42-3`** (bước U3 kiểm),
> trừ các dòng ghi rõ "đo trong `N128`". Không bịa số; dòng `-DayDu` là số ORCH đo cuối `N128`.

| Lệnh | Kết quả |
|---|---|
| Route visual (`playwright test -c e2e/visual/playwright.visual.config.ts`, không `--update`) | `exit 0` · **54/54** (27 ảnh + 27 axe) · 2,6 m — lượt sạch sau rebuild app; lặp lại sau E2E vẫn **54/54** |
| Story visual (`playwright test -c e2e/visual/playwright.story.config.ts`, không `--update`) | `exit 0` · **10/10 ×2** lượt (14,2 s · 16,4 s) |
| E2E root (`tools/e2e.ps1`) | `exit 0` · **8/8** · 50,4 s |
| `node packages/ui/scripts/check-contrast.mjs` | `exit 0` · **28/28** cặp tối AA (badge `-aa` `#93C5FD`/`#0F172A` = 9.90); sáng **E1–E5 WARN** (nợ `D-344` Q1, không làm đỏ) |
| `pnpm --filter @ecommerce/ui test` (`tokens.test.ts` + `theme.test.ts`) | `exit 0` · **72/72** |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **60/60** |
| `pnpm lint` (gốc) | `exit 0` · **0 error / 12 warning** (warning nền của `apps/admin-web`; `packages/ui` `--max-warnings=0` sạch) |
| `pnpm typecheck` (gốc) | `exit 0` · **0** lỗi |
| `pwsh -File tools/kiem-tat-ca.ps1` (N127, 2 tệp local gitignored tạm ẩn) | `exit 0` · **11/11 DAT · 347,4 s** — build 72,9 s · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck 0 · FE lint **0 error/12 warning** · `gen:api` **0 diff** · DB **25/25** · `test-cong-kiem` **60/60** |
| `node packages/ui/scripts/check-contrast.mjs` (đo trong `N128`) | `exit 0` · **28/28** cặp tối AA · 5 WARN sáng E1–E5 |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (đo trong `N128`, sau khi thêm 2 khoá) | **`exit 1` · 53/54 DAT · 1 HONG** — NHÓM 1c **W1 ✅** (0 bước thiếu, gồm 2 khoá mới `fe-contrast.log`/`fe-storybook.log`); 1 HỎNG **môi trường**: `Y1)` hai tệp **local gitignored** `tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1` dùng API chỉ-Windows (rác môi trường, không thuộc diff). Khi tạm ẩn 2 tệp đó: **`exit 0` · 54/54 DAT** (đo lại, hoàn lại ngay) |
| `pnpm --filter @ecommerce/ui build-storybook` (đo trong `N128`) | `exit 0` · Storybook `10.6.9` biên dịch xong (Vite **built in 1,21 s**); đầu ra `packages/ui/storybook-static/` (gitignore) |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (N128, ORCH) | `exit 0` · **24/24 bước · 937,5 s** — 2 bước mới: `FE: tuong phan token` **0,1 s** (28/28 cặp tối, 5 WARN sáng) · `FE: build Storybook` **6,5 s** (Vite built in 1,13 s); build 77,9 s · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck 0 · FE lint **0 error/12 warning** · `gen:api` **0 diff** · DB **25/25** · `test-cong-kiem` **60/60** · E2E co phien + 5 probe + outbox/oversell/giu cho ĐẠT · Playwright **8/8** (56,7 s) · visual route **54/54** (2,6 m) |

- `-DayDu` chạy khi **tạm ẩn 2 tệp local gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` (`Y1` — môi trường,
  không thuộc diff; đã hoàn lại ngay sau lượt chạy).

**7 ảnh chuẩn thay đổi trong WP-42** (`apps/admin-web/e2e/visual/__screenshots__/`):

- Đổi (2, M-15 — `D-346` ①(4)): `16-customer-list.png` · `17-customer-detail.png`.
- Thêm (5, story tối/compact — test-only harness `U42-3`): `story-compare.png` · `story-semantics-light.png` ·
  `story-semantics-dark.png` · `story-density.png` · `story-typescale.png`.

- Ghi chú: `#18-settings-staff.png` (M-15) dưới ngưỡng ⇒ **không** đổi; 5 route từng đỏ vì dải Topbar (`#3/#8/#9/#23/#24`) về **0 px** sau
  `D-346`.
- `pwsh -File tools/kiem-link-tai-lieu.ps1` (đo trong `N128`): **PASS** · 363 tệp `.md` · 1086 link markdown · 2223 đường dẫn backtick ·
  **0 tham chiếu chết**.
- DoD: `-DayDu` **đã chạy xanh trong `N128`** (`exit 0` · 24/24 · 937,5 s) ⇒ điều kiện trước push/merge đã đạt trên máy này
  (khi tạm ẩn 2 tệp local gitignored; CI Linux vẫn phải xanh độc lập — `D-335`).

## 6. Khi hỏng — ai gọi

- **`FE: tuong phan token` đỏ** (cặp < ngưỡng AA): **ds** sửa token (`packages/ui/src/tokens/**`); nếu do **đấu dây bước cổng**
  (đường dẫn/log/regex) ⇒ **OPS**. ⚠️ WARN sáng E1–E5 **không** phải lỗi cổng: đó là nợ `D-344` Q1 (chủ `ds`, hàng sau) — **không**
  biến WARN thành lỗi để "sửa".
- **`FE: build Storybook` đỏ** (story/addon/vite/config): **ds** (`packages/ui/.storybook/*`, `Tokens.stories.tsx`, `package.json`);
  thiếu `vite` ⇒ kiểm `D-345` Q1 (phải còn `vite 8.4.0` devDependency). **OPS** chỉ khi lỗi ở khối `Buoc`.
- **`Web Admin: so anh 27 route` đỏ** (ảnh khác ảnh chuẩn): **qa** đối chiếu "danh sách ảnh dự kiến đổi" của đặc tả — ngoài danh sách
  ⇒ **fe**/**ds** sửa mã (KHÔNG cập nhật ảnh chuẩn); trong danh sách ⇒ **qa** cập nhật ảnh chuẩn (`ui-pipeline` §3).
- **Story visual đỏ** (`playwright.story.config.ts`): **qa** (harness test-only, cần `storybook-static/`) — ảnh story sinh trên Windows
  phải tái sinh trên CI Linux trước khi nhận (khác biệt font khử răng cưa).
- **Ảnh đỏ do TRÔI DỮ LIỆU ngoài tab/`thead`** (DB dev không tất định): **KHÔNG** thêm mask/cấu hình để xanh — nâng nợ **DB tất định**
  lên `U51-4` (`D-338`). **Ảnh đỏ do MÃ**: `qa`/`fe` xử theo "danh sách ảnh dự kiến đổi" (`ui-pipeline` §3).
- **`-DayDu` đỏ do host giữ DLL / cổng 3000 bị chiếm**: **người/CI** (`D-335`); OPS **không** kill host/PID, **không** tắt bước để xanh.
- **`test-cong-kiem` đỏ vì 2 khoá mới** (`fe-contrast.log`, `fe-storybook.log`): ai xoá/đổi tên bước trong `tools/kiem-tat-ca.ps1`
  ⇒ **OPS** khôi phục đúng khối `Buoc '...'`; thiếu dòng trong NHÓM 1c ⇒ **OPS** thêm lại.

**Nợ đang mở liên quan (không tự xử trong WP-42):**

- **`D-334`** — `check-agent-artifact.ps1 -Kind testplan` đỏ vì regex công cụ `^## 1.` vs SRS `## §1.` (chủ người; tiền lệ `U41-3`).
- **2 tệp local gitignored** `tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1` (API chỉ-Windows) làm bước `[11]`
  (`test-cong-kiem`) đỏ khi chạy trên máy này — **chủ môi trường** (tạm ẩn ⇒ 60/60); không thuộc diff.
- Theme tối **phải** tắt tới `WP-51` (BR-17); AA sáng E1–E5 → `U44-n`.

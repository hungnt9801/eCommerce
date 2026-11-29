# Testplan `UI-43` — i18n `vi`/`en`: chuỗi shell/menu/login/home + định dạng theo locale (bước `U43-3`, U3 kiểm)

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/03-i18n.md` — §1.4 **BR-01…BR-14**, §5.3 định dạng, §7.1 (`vi` **0 ảnh**) + §7.2 (bộ ảnh `en` MỚI E1/E2)
- **Kiến trúc harness:** `docs/ui/01-kien-truc-ui.md` §6.4 (i18n no-routing) · `D-331`/`D-332` (phép đo ảnh) · `D-329` (`next-intl 4.16.2`) · `D-347` (AQ1–AQ4) · `D-346` (công tắc ngôn ngữ dời `WP-47`)
- **Nhánh:** `feat/ui-wp43-i18n` (tích hợp `tich-hop/ui`) · **Phiên:** `N131` · hàng `U43-3` (`loai=ui`, chuỗi `ui-1`)
- **Bằng chứng thực thi:** `apps/admin-web/e2e/visual/` ảnh vi `__screenshots__/*.png` (27, **không đổi**) + **ảnh en mới** `__screenshots__/en-02-login.png` · `en-03-dashboard.png` · kết quả `.run/` (gitignore)

> **Phạm vi tầng:** `WP-43` là **i18n lớp trình bày** (đổi **nơi lấy chuỗi** + tham số `locale`, không đổi luật nghiệp vụ/route/endpoint).
> Vì vậy các tầng **Domain / Application / API** của K-06 **không áp dụng** (0 domain rule, 0 app service, 0 endpoint mới).
> Tầng được đo: **Vitest** (`format` vi/en · app bất biến) · **Visual Playwright** (27 route `vi` + 2 route `en`) · **axe** (27 `vi` + 2 `en`) ·
> **script** (`check:i18n`, `gen:api`, `rg` BR-07) · **smoke HTTP** (cookie `en`/`vi`/`zz`/none).

> ⚠️ **`D-334` — `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/03-i18n.md` SẼ KHONG-DAT** vì SRS đánh số `## §1.` (có `§`) còn
> regex của checker là `^##\s+1\.` ⇒ script đọc §1 rỗng. Đây là **nợ công cụ ↔ định dạng tài liệu** (chủ người, ngoài vùng ghi QA —
> **không** sửa heading SRS, **không** sửa checker). §1 dưới đây vẫn phủ **đủ BR-01…BR-14** để ORCH kiểm tay.

## 1. Phủ BR

| BR (SRS §1.4) | Test / bằng chứng (tệp · ca · lệnh THẬT) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** Không đổi route/URL/selector | `git diff --diff-filter=DR --name-only origin/tich-hop/ui...HEAD -- 'apps/admin-web/app'` = **rỗng** (0 route xoá/đổi tên; `login/page.tsx`+`[business]/page.tsx` chỉ **sửa**, hợp lệ) · `git diff --exit-code -- apps/admin-web/e2e/tests apps/admin-web/e2e/support` = **rỗng (exit 0)** · E2E **8/8** (`tools/e2e.ps1`, 51.8 s, không sửa test) · spec en dùng `dangNhap`/`duong("")` + `/login` (không tiền tố locale) | git + E2E | ✅ đạt |
| **BR-02** `<html lang>` theo locale | **Smoke HTTP thật** trên `next start` (`/login`, in `HTTP STATUS`): `NEXT_LOCALE=en` → **200 · `lang="en"` · "Sign In"×3**; `vi`/không cookie → **200 · `lang="vi"` · "Đăng nhập"×4**; `zz` → **200 · `lang="vi"`** (fallback). Spec en E1+E2 `toHaveAttribute("lang","en")` (**2/2 xanh**) | smoke HTTP + Playwright | ✅ đạt |
| **BR-03** Thiếu khoá = 0 | `pnpm --filter @ecommerce/admin-web run check:i18n` → **exit 0**, in `vi 78 keys = en 78 keys`. Script `scripts/check-i18n.mjs` (parity khoá + regex) | script | ✅ đạt |
| **BR-04** `vi` gốc; `en` phủ 100% | Cùng `check:i18n` **78 = 78** (0 khoá chỉ-có-một-bên), 6 namespace `common/shell/menu/auth/dashboard/format` | script | ✅ đạt |
| **BR-05** Tiền VND, số/ngày theo locale | `packages/ui/src/lib/format.test.ts` **9 ca**: `money(1470000)=="1.470.000"` (vi) · `money(1470000,"en")=="1,470,000"` · `qty/amount/int` cả 2 · ngày `dd/MM/YYYY`+24h cả 2 (`en-GB`) · locale lạ⇒vi. Chạy `pnpm --filter @ecommerce/ui test` → **81/81**. `apps/admin-web/test/format.test.ts` **BẤT BIẾN** (`git diff --name-only origin/tich-hop/ui...HEAD -- apps/admin-web/test/format.test.ts` = **UNCHANGED**), admin **60/60** | Vitest | ✅ đạt |
| **BR-06** `vi` 0 pixel | Harness route SẠCH toàn bộ **58/58** (2.7 m): 27 ảnh `vi` + 27 axe `vi` + 2 ảnh `en` + 2 axe `en`; `git status --porcelain __screenshots__` = **chỉ 2 tệp `en-*` MỚI**, **0** ảnh `vi` đổi (`grep -vE "en-0[23]-" \| wc -l` = **0**) | Visual Playwright | ✅ đạt |
| **BR-07** 0 chuỗi nghiệp vụ trong `packages/ui` | `rg -n 'next-intl\|useTranslations\|useLocale' packages/ui/src` → **0 khớp**; `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src …` sau khi lọc dòng comment (`//`,`*`,`/**`) → **0** dòng code (các dòng trúng đều là comment `theme.ts`/`cn.ts`/`test/*.ts`) | script | ✅ đạt |
| **BR-08** Giữ chữ ký `format` | `packages/ui/src/lib/format.ts` 6 hàm `(value, locale: string = "vi")`; `format.test.ts` ui khẳng định mặc định `vi` (gọi 1 tham số vẫn `vi-VN`). `apps/admin-web/test/format.test.ts` **không sửa** (UNCHANGED) + xanh `60/60`; dashboard truyền `locale`, 22 caller khác giữ 1 tham số (không trong diff test) | Vitest + git | ✅ đạt |
| **BR-09** Nhãn `vi` nguyên văn | Chứng minh **qua ảnh**: BR-06 = 27 ảnh `vi` **byte-identical** (0 pixel) ⇒ mọi nhãn tiếng Việt giữ nguyên từng chữ. (`check-i18n.mjs` **không** so nội dung — không viện cho BR-09) | Visual Playwright | ✅ đạt |
| **BR-10** Khoá ASCII, không dấu, namespace ∈ 6 | `check:i18n` ép regex `^[a-z][a-zA-Z0-9.]*$` + namespace ∈ `{common,shell,menu,auth,dashboard,format}` → **exit 0** | script | ✅ đạt |
| **BR-11** Fallback an toàn | Smoke HTTP `NEXT_LOCALE=zz` → **200 · `lang="vi"` · "Đăng nhập"** (không lỗi, không key thô); không cookie ⇒ `vi`. Spec en E2 assert **0** khoá thô `^(shell\|menu\|dashboard\|auth\|common\|format)\.` (count 0). `getMessageFallback` tra `vi` trong `i18n/request.ts` | smoke HTTP + Playwright | ✅ đạt |
| **BR-12** Không đụng `middleware.ts` | `git diff --exit-code apps/admin-web/middleware.ts` → **rỗng (exit 0)** | git | ✅ đạt |
| **BR-13** Provider + client | `app/layout.tsx` bọc `NextIntlClientProvider`; E2 (Sidebar client) render en **không** có chuỗi `shell.logout`-dạng (assert 0); axe chạy được (mảng violations) trên cả E1/E2 | Playwright + axe | ✅ đạt |
| **BR-14** A11y tên truy cập được theo locale | axe **en** chạy thật trên E1+E2 (`.run/axe-en-summary.json`): `lang=en`; tổng **critical 0 · serious 2 · moderate 3 · minor 0**. 2 `serious` = `color-contrast` (AA sáng E1–E5, nợ **`D-344` Q1** — **không** do i18n, cùng lớp với baseline `vi`); E1 thêm `landmark-one-main`/`page-has-heading-one`/`region` (moderate). Tên `aria-label` (Mở rộng/Thu gọn menu) + "Đăng xuất" có bản `en` (`shell.expandMenu`/`collapseMenu`/`logout`) | axe | 🟡 nền (axe chạy 0 lỗi harness; `serious` = nợ AA `D-344`, **không** do WP-43 — vai `a11y` đọc) |

- **Tổng BR: 14** · phủ đủ dòng/bằng chứng: **14** · đo **trực tiếp** (test/ảnh/script/smoke HTTP): **13** · "nền/không áp dụng đầy đủ": **1** (BR-14 — `serious` là nợ AA `D-344`, harness axe chạy đúng).
- **Negative control** cho nhóm luật "ảnh = hợp đồng" + "parity khoá i18n" + "format locale": §7 + bảng `## Negative control` (≥ 2 dòng `exit N`). `NC-U43-2-1` (format) và `NC-U43-3-1` (check:i18n) **đã chạy thật phiên này**; `NC-U43-3-2` đã chạy sau commit — xem `## Negative control`.

## 2. Số ca theo tầng (K-06)

| Tầng | Trước (nền N127/N130) | Sau (N131) | Ghi chú |
|---|---|---|---|
| Domain invariant | — | — | **Không áp dụng**: `WP-43` không thêm luật tồn/tiền/trạng thái |
| Application | — | — | **Không áp dụng**: không có app service mới |
| API 200/401/403 | — | — | **Không áp dụng**: không thêm endpoint; i18n là lớp hiển thị (route/URL giữ nguyên — BR-01) |
| UI Vitest — `packages/ui` (`format` vi/en) | 72 | **81** (+9) | `packages/ui/src/lib/format.test.ts` (9 ca `format` locale; đã có từ `U43-2`, QA chạy lại xanh) |
| UI Vitest — `apps/admin-web` | 60 | **60** | `test/format.test.ts` **bất biến** (BR-08); không thêm ca app |
| Visual Playwright — route `vi` | 27 | **27** | **0 ảnh `vi` đổi** (BR-06/BR-09) |
| Visual Playwright — route `en` (**MỚI**) | 0 | **2** | `en-02-login.png` (E1) + `en-03-dashboard.png` (E2) |
| axe — route `vi` | 27 | **27** | `03-axe.spec.ts` giữ nguyên |
| axe — route `en` (**MỚI**) | 0 | **2** | `04-i18n.spec.ts` (E1+E2), ghi `.run/axe-en-summary.json` |
| E2E luồng người dùng | 8 | **8** | `tools/e2e.ps1` 8/8, không sửa test (BR-01) |

**Harness visual tổng:** trước **54/54** (27 route + 27 axe) → sau **58/58** (+2 ảnh en + 2 axe en), **2.7 m** không `--update`.

## 3. Ảnh `en` mới (`04-i18n.spec.ts`, test-only)

- **Locale qua cookie `NEXT_LOCALE`** (SRS BR-01/§3.5): một hằng `const LOCALE_EN = "en";` duy nhất; `page.context().addCookies([{ name: "NEXT_LOCALE", value: LOCALE_EN, url: WEB }])`.
- **E1 `/login`** — KHÔNG đăng nhập: assert `lang="en"` + `getByText("Multi-channel sales management")` + `getByRole(button, "Sign In")` → `chup("en-02-login.png", [])`.
- **E2 `/{business}`** — `dangNhap` (vi, lấy phiên) → cookie `en` → `goto(duong(""))`: assert `lang="en"` + heading `"Overview"` + heading `"Revenue (7 Days)"` + 0 khoá thô; mask `maskChung` + KPI `main .grid.grid-cols-4` · `main svg[role="img"]` · `main p b` · `/^total .* documents?$\|^not aggregated$/` (giá trị biến động; giữ nhãn/khung) → `chup("en-03-dashboard.png", …)`.
- **Axe en:** quét E1+E2, ghi `.run/axe-en-summary.json` (`{taoLuc, phamVi, routes[{slug,url,lang,dem,viol}], tong}`); **không** đỏ vì vi phạm axe, chỉ đỏ nếu axe không chạy (`expect(Array.isArray(tho))`). Đọc `lang` mỗi route = `en` để vai `a11y` dùng.
- ⚠️ **Tên tệp phẳng `en-*.png` (không phải `en/`):** `snapshotPathTemplate` chèn `{arg}` và Playwright **chuẩn hoá `/` → `-`** trong tên snapshot ⇒ `"en/02-login.png"` ra `en-02-login.png`. Không sửa `playwright.visual.config.ts` (ngoài vùng QA) ⇒ dùng thẳng tiền tố `en-`; **vẫn là tệp RIÊNG, 0 đụng ảnh `vi`** (đúng bất biến SRS §7.2).
- ⚠️ **Không dùng `-g "en"` để sinh ảnh:** `grep "en"` khớp cả tiêu đề `vi` chứa `inventory`/`revenue` (18 ca, gồm 7 ảnh `vi`) ⇒ `--update-snapshots -g "en"` có thể **ghi đè ảnh `vi`**. QA dùng **lọc tệp** `04-i18n.spec.ts` (đúng 4 ca en) — cùng ý định, an toàn hơn.

## 4. Bằng chứng thực thi (số đo TỰ CHẠY — N131, 29/11/2026)

| # | Việc | Lệnh | Kết quả |
|---|---|---|---|
| 1 | Sinh baseline `en` (chỉ 4 ca en) | `playwright test 04-i18n.spec.ts -c e2e/visual/playwright.visual.config.ts --project=visual --update-snapshots=all` | **4 passed (41.6 s)**; tạo `en-02-login.png` + `en-03-dashboard.png` |
| 2 | `git status` ảnh sau sinh | `git status --porcelain __screenshots__` | chỉ **`?? en-02-login.png`** + **`?? en-03-dashboard.png`** — **0** tệp `vi` |
| 3 | Harness route sạch toàn bộ | `playwright test -c e2e/visual/playwright.visual.config.ts --project=visual` | **58/58 passed (2.7 m)** |
| 4 | `vi` 0 pixel | `git status --porcelain __screenshots__ \| grep -vE "en-0[23]-" \| wc -l` | **0** |
| 5 | Parity khoá i18n | `pnpm --filter @ecommerce/admin-web run check:i18n` | **exit 0** · `vi 78 = en 78` · 6 namespace |
| 6 | Unit `packages/ui` (`format` vi/en) | `pnpm --filter @ecommerce/ui test` | **81/81 passed** |
| 7 | Unit `apps/admin-web` (bất biến) | `pnpm --filter @ecommerce/admin-web test` | **60/60 passed** |
| 8 | OpenAPI drift | `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | **0 diff (exit 0)** · `82/82 path` |
| 9 | E2E 8 luồng | `pwsh -File tools/e2e.ps1` | **8/8 xanh (51.8 s)**, không sửa test |
| 10 | BR-07 `packages/ui` | `rg -n 'next-intl\|useTranslations\|useLocale' packages/ui/src` | **0** khớp |
| 11 | BR-07 chữ Việt trong code (bỏ comment) | `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src -g '*.ts' -g '*.tsx' -g '!*.stories.tsx' -g '!*.test.ts' -g '!*.test.tsx'` → lọc comment | **0** dòng code |
| 12 | BR-12 middleware | `git diff --exit-code apps/admin-web/middleware.ts` | **rỗng (exit 0)** |
| 13 | BR-01 route | `git diff --diff-filter=DR --name-only origin/tich-hop/ui...HEAD -- 'apps/admin-web/app'` | **rỗng** |
| 14 | BR-01 helper/test | `git diff --exit-code -- apps/admin-web/e2e/tests apps/admin-web/e2e/support` | **rỗng (exit 0)** |
| 15 | Smoke HTTP cookie (BR-02/BR-11) | `Invoke-WebRequest` trên `next start` `/login` | `en`: **200·lang=en·"Sign In"**; `vi`/none: **200·lang=vi·"Đăng nhập"**; `zz`: **200·lang=vi**; key thô `auth.submit` = **0** mọi lượt |
| 16 | Axe en | harness `04-i18n.spec.ts` → `.run/axe-en-summary.json` | 2 route · **lang=en** cả 2 · `critical 0 · serious 2 · moderate 3` |

## 5. Chưa phủ / nợ

- **Domain/Application/API (K-06): không áp dụng** — `WP-43` không thêm luật nghiệp vụ/endpoint; BR-01 chứng minh route/URL không đổi.
- **BR-14 `serious 2` (axe en)** = `color-contrast` (AA sáng E1–E5, nợ **`D-344` Q1**) — **không** phải do i18n (`en` dùng cùng token `vi`); axe harness **chạy đúng** (0 lỗi inject). `a11y` xử ở biến thể `WP-44+`.
- **Body màn ngoài shell/menu/login/home vẫn `vi` ở chế độ `en`** — **có chủ** (`03-i18n` §7.2): chỉ E1/E2 nằm trong phạm vi; **không** coi là lỗi, **không** baseline `en` cho route khác.
- **Ảnh sinh trên Windows** (font Inter/Segoe fallback) — khi cổng visual vào CI Linux (`U51-4`) phải **tái sinh** bộ ảnh (cả `vi` lẫn `en`), lần đầu đỏ đều là chuyển nền tảng.
- **`NC-U43-3-2` ĐÃ CHẠY sau commit**: đột biến `value: LOCALE_EN` → `value: "vi"` ⇒ E2 en **ĐỎ (exit 1)** → khôi phục **XANH (exit 0)**, bằng chứng ở bảng `## Negative control`.
- **`D-334`** (checker testplan vs SRS `## §1.`): KHONG-DAT do định dạng, **không** phải lỗi testplan — xem cảnh báo đầu tệp.

## 6. Tệp thay đổi (vùng QA — `git status`)

| Loại | Tệp |
|---|---|
| Mới | `apps/admin-web/e2e/visual/specs/04-i18n.spec.ts` |
| Mới | `apps/admin-web/e2e/visual/__screenshots__/en-02-login.png` · `en-03-dashboard.png` |
| Mới | `docs/tests/UI-43-testplan.md` |
| **Không đổi** | 27 ảnh `vi` + 5 ảnh `story-*` · `e2e/tests/**` · `e2e/support/**` · `e2e/visual/support/**` · `playwright.visual.config.ts` · `messages/**` · `src/**` · `packages/ui/src/**` |

## 7. Negative control (bắt buộc — đột biến THẬT ⇒ ĐỎ ⇒ khôi phục ⇒ XANH)

> Ba nhóm luật "quan trọng" của `WP-43`: (a) **định dạng theo locale** (format en-US), (b) **parity khoá i18n** (không thiếu khoá), (c) **ảnh `en` thật đọc locale**. Mỗi nhóm có ≥ 1 đột biến thật.

**`NC-U43-2-1`** — format bỏ nhánh `en-US` (nhóm **định dạng**, tệp đã commit `packages/ui/src/lib/format.ts`):

```powershell
pwsh -File tools/agents/negative-control.ps1 `
  -File packages/ui/src/lib/format.ts `
  -Find '? "en-US" : "vi-VN"' -Replace '? "vi-VN" : "vi-VN"' `
  -TestCommand 'pnpm --filter @ecommerce/ui test' `
  -Testplan docs/tests/UI-43-testplan.md -Id NC-U43-2-1
```

Kỳ vọng: `format.test.ts` en (`money(1470000,"en")=="1,470,000"`) **ĐỎ (exit 1)** → khôi phục → **XANH (exit 0)**.

**`NC-U43-3-1`** — `en.json` mất khoá `shell.logout` (nhóm **parity khoá**, tệp đã commit `apps/admin-web/messages/en.json`):

```powershell
pwsh -File tools/agents/negative-control.ps1 `
  -File apps/admin-web/messages/en.json `
  -Find '"logout":' -Replace '"logoutX":' `
  -TestCommand 'pnpm --filter @ecommerce/admin-web run check:i18n' `
  -Testplan docs/tests/UI-43-testplan.md -Id NC-U43-3-1
```

Kỳ vọng: `check:i18n` báo thiếu khoá **ĐỎ (exit 1)** → khôi phục → **XANH (exit 0)**.

**`NC-U43-3-2`** — ĐÃ CHẠY sau commit (ORCH), exit 1→0 — hằng `LOCALE_EN` `"en"`→`"vi"` qua `value: LOCALE_EN` (nhóm **ảnh `en` thật đọc locale**):

```powershell
pwsh -File tools/agents/negative-control.ps1 `
  -File apps/admin-web/e2e/visual/specs/04-i18n.spec.ts `
  -Find 'value: LOCALE_EN' -Replace 'value: "vi"' `
  -TestCommand 'pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --project=visual 04-i18n.spec.ts --grep "E2"' `
  -Testplan docs/tests/UI-43-testplan.md -Id NC-U43-3-2
```

Kỳ vọng: cookie thành `vi` ⇒ E2 render `vi` ⇒ assert `lang="en"`/heading `"Overview"` **ĐỎ (exit 1)** → khôi phục → **XANH (exit 0)**.
*(Biến thể mạnh hơn chứng minh **pixel**: đột biến `maskKpiEn` thêm `page.locator("main"),` ⇒ `toHaveScreenshot` so `en-03-dashboard.png` đỏ dù assert nội dung vẫn qua — cùng khuôn `NC-1` của `UI-42`.)*

## Negative control
| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-11-29 | NC-U43-2-1 | packages/ui/src/lib/format.ts:23 | ? "en-US" : "vi-VN" -> ? "vi-VN" : "vi-VN" | pnpm --filter @ecommerce/ui test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-U43-3-1 | apps/admin-web/messages/en.json:15 | "logout": -> "logoutX": | pnpm --filter @ecommerce/admin-web run check:i18n | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-11-29 | NC-U43-3-2 | apps/admin-web/e2e/visual/specs/04-i18n.spec.ts:40 | value: LOCALE_EN -> value: "vi" | pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --project=visual 04-i18n.spec.ts --grep=E2 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

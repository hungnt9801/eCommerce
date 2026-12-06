# Handover N130 — chuỗi `ui-1` · `U43-2` (WP-43 U2 dựng) — **XONG: `next-intl 4.16.2` + `messages/{vi,en}.json` 78 khoá + `format` theo locale + shell/menu/login/home dịch; E2E 8/8, `vi` giữ nguyên văn; G6 chưa chạy (hàng `U43-4`)**

- **Ngày:** 29/11/2026 · **WP:** WP-43 · **Hàng:** `U43-2` (`loai = ui`, bước `U2 dựng`, vai `ds · fe`) · **Phiên:** N130
- **Nhánh WP:** `feat/ui-wp43-i18n` · **Nhánh tích hợp:** `tich-hop/ui` (chưa FF — FF ở `U43-4`)
- **Trạng thái hàng:** ✅ **XONG** — DoD U2 đạt: `check:i18n` **78 = 78** · UI test **81/81** (+9) · admin test **60/60** · lint **0 error** · typecheck **0** · Storybook **xanh** · `gen:api` **0 diff** · `kiem-tat-ca` **13/13 (358,7 s)** · E2E **8/8** · negative control **DAT**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N130)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp43-i18n` (= `origin`, `75a90c4`) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy, 5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` | **0** | **XANH** — "WP-43 không có mã tài liệu" |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (nền) · 97,7 s |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1096** link · **2255** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `apps/admin-web`: `pnpm lint` · `pnpm typecheck` · `pnpm test` | 0 | **0 error / 12 warning** · 0 · **60/60** |
| `packages/ui`: `pnpm test` | 0 | **72/72** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U43-2` | 0 | **`PHIEN=N130`** |

### 1.2 Sản phẩm U2

**`ds`** — hạ tầng i18n + định dạng:

| Việc | Kết quả |
|---|---|
| Gói | `next-intl` **ghim đúng `4.16.2`** (khớp `D-329`); **không** cài `dayjs` (`D-347` AQ3). Lockfile +450 dòng: `next-intl@4.16.2`, `use-intl@4.15.1`, `intl-messageformat@12.2.1`, `icu-minify@4.15.3`, `next-intl-swc-plugin-extractor@4.15.1`, `po-parser`, `negotiator`, `content-type`, `node-addon-api` |
| `apps/admin-web/messages/{vi,en}.json` | **78 khoá mỗi bên**, đúng 6 namespace `common/shell/menu/auth/dashboard/format`; `vi` là bản gốc, `en` phủ 100 %; menu 8 nhóm / 20 mục / 2 note; ICU plural `lowStockHint`/`revenue7dSummary`; rich `<b>`/`<code>` ở `businessDay`, `flow.*`, `auth.devHint` |
| `apps/admin-web/i18n/request.ts` | cookie `NEXT_LOCALE` (chỉ `vi`/`en`, mặc định `vi`), luôn nạp `vi` cho fallback, `Asia/Ho_Chi_Minh`, `onError` dev, `getMessageFallback` tra `vi` (không render khoá thô) |
| `apps/admin-web/next.config.ts` | `createNextIntlPlugin()` (cần để alias `next-intl/config`) |
| `apps/admin-web/app/layout.tsx` | `getLocale()`/`getMessages()`, `<html lang={locale} dir="ltr">`, `NextIntlClientProvider`; `metadata` → `generateMetadata()` qua `getTranslations("common.meta")` (vi nguyên văn) |
| `packages/ui/src/lib/format.ts` | thuần; `TIME_ZONE` + `qty/amount/int/money/dateTime/dateOnly` chữ ký `(value, locale: string = "vi")`; số `vi-VN`/`en-US`, ngày `vi-VN`/`en-GB` (`dd/MM/YYYY` + `HH:mm` 24h); cache `Intl`; VND bất biến; `vi` **y hệt** bản cũ (0 pixel) |
| `packages/ui/src/lib/format.test.ts` | **9 ca** mới (`money` vi/en, ngày cả 2 locale, `qty`/`amount`/`int`, locale lạ ⇒ `vi`) |
| `apps/admin-web/lib/format.ts` | re-export mỏng 6 hàm + `TIME_ZONE`; giữ `vnDateToUtcIso`/`todayVn`; **22 tệp gọi 1 tham số không sửa**; `test/format.test.ts` không sửa |
| `apps/admin-web/scripts/check-i18n.mjs` + `check:i18n` | parity khoá + regex `^[a-z][a-zA-Z0-9.]*$` + namespace ∈ 6 |
| `packages/ui/eslint.config.mjs` | cấm `next-intl` trong gói |

**`fe`** — chuyển chuỗi (chỉ lớp trình bày):

| Tệp | Kết quả |
|---|---|
| `lib/menu.ts` | mang **khoá** `groupKey`/`labelKey`/`noteKey`; `MENU_PERMISSIONS` + logic gom quyền nguyên |
| `components/shell/Sidebar.tsx` | `useTranslations("shell"|"menu")`; giữ `slice(0,2)` trên nhãn đã dịch, 64/256, màu/vạch active, `title` tooltip |
| `components/shell/Topbar.tsx` | `getTranslations("shell")` cho `businessLabel`/`logout` |
| `app/login/page.tsx` | `getTranslations("auth")`, `devHint` qua `t.rich` `<code>` |
| `app/[business]/page.tsx` | `getLocale()` + `getTranslations("dashboard")`; mọi `money/int/qty` truyền `locale`; `businessDay`/`flow.*` qua `t.rich` |
| `app/[business]/layout.tsx` | **không cần sửa** — type suy ra đã khớp `MenuGroupDef[]` |

### 1.3 DoD U2 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/admin-web run check:i18n` | **0** | **vi 78 = en 78** · 6 namespace |
| `pnpm --filter @ecommerce/ui test` | 0 | **81/81** (nền 72, **+9**) |
| `pnpm --filter @ecommerce/ui lint` · typecheck | 0 | 0 warning · sạch |
| `apps/admin-web` `pnpm typecheck` · `pnpm lint` · `pnpm test` | 0 | 0 · **0 error / 12 warning** (= nền) · **60/60** |
| `pnpm lint` (gốc repo, mọi gói) | 0 | 0 error / 12 warning |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | tối **28/28** · 5 WARN sáng E1–E5 (nợ `D-344` Q1) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build OK |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | 0 | **0 diff** |
| `pnpm build` (admin-web) | 1 | **Compiled successfully 12,3 s · static pages 4/4**; lỗi **chỉ** ở bước copy `output:"standalone"`: `EPERM symlink` — nợ môi trường Windows (CI/Linux xanh), đã có từ N121; cấu hình **không** sửa |
| `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **13/13 bước · 358,7 s** — build · unit · integration · mermaid **214/0** · cổng tài liệu · FE typecheck/lint/contrast/storybook · `gen:api` · DB **25/25** · `test-cong` **60/60** |
| `pwsh -File tools/e2e.ps1` | **0** | **8/8 luồng · 1,2 m** (không sửa test) |
| Smoke locale (`next start` + curl `/login`) | 0 | `vi` → `lang="vi"` + "Đăng nhập"; cookie `en` → `lang="en"` + "Sign In"; cookie `zz` → **rơi về `vi`**; **0** rò khoá thô |
| BR-01: `git diff --diff-filter=DR --name-only -- apps/admin-web/app` | — | **rỗng** (0 route đổi/xoá) |
| BR-01: `git diff --exit-code -- apps/admin-web/e2e/tests apps/admin-web/e2e/support` | 0 | **rỗng** (helper/test không sửa) |
| BR-12: `git diff --exit-code apps/admin-web/middleware.ts` | 0 | **rỗng** |
| BR-07: `rg -n 'next-intl|useTranslations|useLocale' packages/ui/src` | 1 | **0 khớp** |
| BR-07: `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src …` (lọc comment) | 1 | **0 dòng** |
| `tools/agents/negative-control.ps1` (`NC-U43-2-1`) | **0** | đột biến `numberLocale` bỏ nhánh `en-US` ⇒ test **ĐỎ** (exit 1) → khôi phục ⇒ **XANH** (exit 0) |

Ghi chú: lần chạy `kiem-tat-ca` đầu **đỏ ở bước 13** vì `test-cong` Y1 bắt 2 tệp local **gitignored** (`tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1`, tạo 28/11/2026) dùng API chỉ-Windows — **nợ kế thừa** từ N124/N128, không do phiên này. Theo tiền lệ N128: tạm ẩn 2 tệp khi chạy cổng (`test-cong` **54/54 DAT** khi ẩn; **60/60 DAT** trong cổng) rồi **khôi phục ngay** (đã kiểm `ls`).

### 1.4 Commit

- **`db7923e`** — `feat(ui): N130 - WP-43 U43-2 next-intl infra + locale format + shell/menu/login/home strings` (19 tệp: 12 sửa + 7 mới, gồm `pnpm-lock.yaml`).

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U43-2`.** Cây làm việc sạch sau commit (chỉ còn `agents/state/**` + `docs/agents/bang-phien-ui-1.md` chờ commit đóng phiên).
- **Chưa làm (đúng phạm vi hàng):** ảnh `en` E1/E2 (chỉ tạo ở `U43-3`), cổng `check:i18n` trong `kiem-tat-ca.ps1` (thêm ở `U43-4`), tài liệu deploy `UI-43-deploy.md` (`U43-4`).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên áp đúng `D-347` (AQ1 chữ ký `(value, locale = "vi")`; AQ2 `common.meta.*`; AQ3 hoãn `dayjs`) và `D-329` (`next-intl 4.16.2`).

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | `pnpm build` chạm `EPERM symlink` ở bước standalone copy (Windows thiếu quyền symlink) — **nợ môi trường**, compile + static gen 4/4 + E2E 8/8 đã chứng minh build dùng được; CI/Linux xanh | 🟡 | `ops`/người (env) |
| 2 | 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` làm `test-cong` **Y1** đỏ (nợ kế thừa N124/N128) | 🟡 | người |
| 3 | `vi` 0 pixel chỉ được chứng minh **một phần**: nhãn `vi` giữ nguyên văn trong code + smoke `vi` xanh; **so ảnh 27 route** chạy ở `U43-3` (danh sách đổi `vi` = rỗng) | 🟠 | `qa` (`U43-3`) |
| 4 | Ảnh `en` E1 `/login` + E2 `/{business}` **chưa tạo** — `U43-3`; sinh trên Windows phải tái sinh CI Linux | 🟠 | `qa`/`ops` (`U43-3`/`U51-4`) |
| 5 | Chưa có công tắc ngôn ngữ (`D-346`): chỉ đọc cookie `NEXT_LOCALE`; affordance dời menu người dùng `WP-47` | 🟡 | `fe` (`WP-47`) |
| 6 | Body màn ngoài shell/menu/login/home vẫn `vi` ở chế độ `en` **có chủ** (`03-i18n` §7.2) — `U43-3` **không** được coi là lỗi | 🟠 | `qa` (`U43-3`) |
| 7 | `check-agent-artifact -Kind testplan` với SRS `docs/ui/*` vẫn KHONG-DAT vì SRS dùng `## §1.` (`D-334`, chủ người) — sẽ chạm `U43-3` | 🟡 | người (`D-334`) |
| 8 | AA sáng E1–E5 (nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86) — nợ `D-344` Q1, chuyển biến thể ở `U44-n` | 🟠 | người + `qa`/`a11y` |
| 9 | Theme tối vẫn TẮT tới `WP-51` (`BR-17`, `D-344`) | 🟠 | `ds`/`fe` (`WP-51`) |
| 10 | 2 P3 docreview N129 (câu "23 tệp" ở `01` §3.3/AQ1; BR-01 `git diff` thiếu base ref) — không chặn | 🟡 | `ux`/`arch` (WP sau) |
| 11 | Thuật ngữ `en` nhỏ: `menu.item.stockInOut` = "Stock In/Out" trong khi bảng §5.1 ghi "Stock in/out" — nhất quán nội bộ, không chặn | 🟢 | `ux` (khi tiện) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-43 U2 (`U43-2` đạt) → mở `U43-3`.**

- `PH next` ⇒ `U43-3` (`loai = ui`, bước **U3 kiểm**, vai `qa · a11y · rev`): `lang` đúng theo ngôn ngữ, thiếu khoá = 0, E2E (`vi`) xanh, so ảnh `vi` **0 khác ngoài danh sách** (danh sách `vi` = rỗng), **tạo bộ ảnh `en` mới** E1 `/login` + E2 `/{business}` (cookie `NEXT_LOCALE=en`) trong thư mục riêng, không ghi đè `vi`.
- Dùng lại bằng chứng N130: `check:i18n` 78=78, E2E **8/8**, smoke `en`/`zz` xanh; `BUILD_ID` hiện có (build EPERM chỉ ở standalone copy) nên `pnpm start`/harness ảnh chạy được.
- Negative control đã có **`NC-U43-2-1`** (`packages/ui/src/lib/format.ts:23`) — chép dòng bằng chứng vào testplan `U43-3`.
- Không **re-baseline** ảnh `vi`; `en` chỉ 2 ảnh; không coi body màn khác còn `vi` là lỗi.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp43-i18n` — feature commit **`db7923e`** (19 tệp) đã push `origin`; commit đóng phiên (handover + `agents/state/**` + `docs/agents/bang-phien-ui-1.md` + `07` §13) push ngay sau.
- **Chưa** FF lên `tich-hop/ui` (FF ở `U43-4` khi G6 `-DayDu` xanh, phương án B). **Không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N130`): `ds` ×1 (chạm **trần 70 lượt**, được gọi tiếp 1 lượt để gửi báo cáo + cổng còn thiếu) · `fe` ×1 (45 lượt). Hook báo "thiếu khối JSON cuối" cho `ds`/`fe` = **dương tính giả đã biết** (khối JSON vẫn có trong hand-back), đúng như N128/N129. `git status` cuối: chỉ tệp thuộc phạm vi; 0 tệp ngoài vùng; 0 migration.

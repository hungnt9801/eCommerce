# Triển khai `UI-43` — i18n `vi`/`en` (next-intl) cho shell · menu · login · home + định dạng theo locale, bước F6 OPS (29/11/2026)

> Phiên `N132`, nhánh `feat/ui-wp43-i18n`, chuỗi `ui-1`, WP-43 hàng `U43-4`. Quyết định liên quan: `D-327` ⑤ (chuỗi nền tảng UI,
> i18n `vi` gốc + `en` ngay), `D-329` (bản ghim; `next-intl 4.16.2`), `D-347` (i18n `vi` gốc, cookie `NEXT_LOCALE`, chữ ký
> `(value, locale = "vi")`), `D-344` (nợ AA sáng E1–E5), `D-346` (công tắc ngôn ngữ dời `WP-47`), `D-334` (nợ checker testplan),
> `D-335` (env `.NET`/Windows). Đây là WP **THUẦN FE** — **0 migration, 0 biến môi trường ứng dụng mới, 0 thay đổi .NET**
> (không đổi `.cs`, `eCommerce.slnx`, `Directory.Packages.props`).

## 1. Phạm vi

- Nhánh/PR: `feat/ui-wp43-i18n` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④; `tich-hop/ui` xếp trên `tich-hop/gd3`). Không mở PR riêng
  (PR xếp chồng mở cuối chuỗi); `U43-4` fast-forward nhánh WP lên `tich-hop/ui` khi G6 `-DayDu` xanh (phương án B).
- Lấy từ `git diff --stat origin/tich-hop/ui...HEAD`: **35 tệp — +2.777 / −213 dòng** (trong đó `pnpm-lock.yaml` **+450**,
  **2 PNG** binary `en-*`; **0 `.cs`, 0 migration, 0 `schema.d.ts`, 0 `eCommerce.slnx`/`Directory.Packages.props`, 0 `.github/**`**).
- **`apps/admin-web` (i18n lớp trình bày):**
  - `package.json`: thêm **`next-intl` ghim đúng `4.16.2`** (dependency **runtime**, khớp `D-329`) + script `check:i18n`.
  - `messages/{vi,en}.json`: **78 khoá mỗi bên**, đúng **6 namespace** `common/shell/menu/auth/dashboard/format`; `vi` là bản gốc,
    `en` phủ 100%; ICU plural (`lowStockHint`/`revenue7dSummary`), rich `<b>`/`<code>` (`businessDay`, `flow.*`, `auth.devHint`).
  - `i18n/request.ts`: cookie **`NEXT_LOCALE`** (chỉ `vi`/`en`, mặc định `vi`), luôn nạp `vi` cho fallback, `Asia/Ho_Chi_Minh`,
    `getMessageFallback` tra `vi` (không render khoá thô).
  - `next.config.ts`: `createNextIntlPlugin()`; `app/layout.tsx`: `NextIntlClientProvider` + `<html lang={locale} dir="ltr">`
    + `generateMetadata()` qua `getTranslations("common.meta")`.
  - Chuỗi shell/menu/login/dashboard qua `next-intl`: `components/shell/{Sidebar,Topbar}.tsx`, `app/login/page.tsx`,
    `app/[business]/page.tsx`, `lib/menu.ts` (mang **khoá** `groupKey`/`labelKey`/`noteKey`).
- **`packages/ui`:**
  - `src/lib/format.ts` — `TIME_ZONE` + `qty/amount/int/money/dateTime/dateOnly` chữ ký **`(value, locale: string = "vi")`**
    (thuần, không React/Next; số `vi-VN`/`en-US`, ngày `dd/MM/YYYY` + giờ 24h, VND bất biến); `format.test.ts` **9 ca**;
    export qua `src/index.ts`; `apps/admin-web/lib/format.ts` là **re-export mỏng** (22 tệp gọi 1 tham số không sửa).
  - `eslint.config.mjs`: **cấm** `next-intl` trong gói (BR-07, ép bằng máy).
- **Kiểm (test-only, không phải bước cổng):** `apps/admin-web/scripts/check-i18n.mjs` (parity khoá + regex + 6 namespace);
  `apps/admin-web/e2e/visual/specs/04-i18n.spec.ts` (4 ca: ảnh + axe `en`); 2 PNG `en-02-login.png`/`en-03-dashboard.png`.
- **Cổng máy (OPS, `U43-4`):**
  - `tools/kiem-tat-ca.ps1` thêm **1 bước** ở **cổng mặc định** (không chỉ `-DayDu`), **ngay sau** `FE: build Storybook`:
    `FE: i18n keys (check:i18n)` — `pnpm --filter @ecommerce/admin-web run check:i18n` tại gốc repo, log `fe-i18n.log`,
    `throw` khi exit != 0 (`D-347`; DoD `ui-pipeline` §2 "kiểm thiếu khoá i18n exit 0 từ `WP-43`").
  - `tools/test-cong-kiem.ps1` NHÓM 1c: thêm khoá `fe-i18n.log` vào `$buocBatBuoc` (**17 → 18 khoá**) để "cổng của cổng"
    bắt buộc bước mới (chống "bước bị xoá mà cổng vẫn xanh").
- **Migration:** **0** (không `migrations add`, không chạm schema). `DbMigrator` không áp gì mới; **không** cần `pg_dump`.
- **Biến môi trường:** **0** ứng dụng mới (§2). **.NET:** **0** thay đổi.
- **KHÔNG sửa** `.github/workflows/**` lần này (bản vá CI cho chuỗi là việc của `U51-4`/người).

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- **`NEXT_LOCALE`** là **cookie** của trình duyệt (chỉ `vi`/`en`, app đọc trong `i18n/request.ts`) — **không** phải biến môi trường,
  **không bí mật, không lưu server**. Giá trị thiếu/không hợp lệ ⇒ rơi về `vi` (`BR-11`, `D-347`). Không khai gì ở `.env`/secret store.
- Công tắc ngôn ngữ (UI đổi cookie) **chưa** có, dời sang menu người dùng ở `WP-47` (`D-346`); trước đó chỉ đổi được bằng cookie tay.
- `.next/BUILD_ID` + Host DLL là **điều kiện chạy** của harness so ảnh (đã bật ở `tools/e2e.ps1`), không phải biến môi trường;
  `E2E_WEB` (tuỳ chọn) chỉ dùng khi cổng 3000 bị chiếm (`D-335`).

## 3. Thứ tự triển khai

1. **Merge FE** (PR `feat/ui-wp43-i18n` → `tich-hop/ui`): `apps/admin-web` (i18n, `messages/*`, `lib/format.ts`, shell/menu/login/home)
   + `packages/ui` (format thuần theo locale, cấm `next-intl`) + `check-i18n.mjs` + 1 bước cổng + 1 khoá `test-cong-kiem`.
   Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — BẮT BUỘC:** `pnpm-lock.yaml` **đã đổi** vì thêm **`next-intl 4.16.2`** và phụ thuộc
   (`use-intl 4.15.1`, `intl-messageformat 12.2.1`, `icu-minify 4.15.3`, `next-intl-swc-plugin-extractor 4.15.1`, `po-parser`,
   `negotiator`, `content-type`, `node-addon-api`). Đây là **gói RUNTIME** (khác `UI-42` toàn build-time) ⇒ máy/bước nào bỏ `pnpm install`
   sẽ **hỏng lúc chạy** (thiếu alias `next-intl/config`, `NextIntlClientProvider`), không chỉ lúc build. Chạy ở gốc repo.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh (tạo `.next/BUILD_ID`). Ghi chú: trên Windows bước copy
   `output:"standalone"` có thể chạm `EPERM symlink` **sau** khi compile + static gen xong (nợ môi trường `D-335`, đã có từ N121/N130);
   CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Cổng:** `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, gồm bước mới); trước push/merge `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`.
5. **Ảnh `en` là artefact commit:** 2 PNG `apps/admin-web/e2e/visual/__screenshots__/en-02-login.png` + `en-03-dashboard.png`
   **git commit** (tệp riêng, **0** đụng 27 ảnh `vi`). Sinh trên Windows ⇒ **phải tái sinh trên CI Linux** cùng bộ `vi` trước khi nhận
   chuẩn cuối (`U51-4`, khác biệt font khử răng cưa).
6. **Không** chạy `dotnet ef database update` (cấm); **không** tắt bước CI nào để xanh (K-03).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi | Ghi chú |
|---|---|---|
| 1 bước cổng mới (`FE: i18n keys`) + khoá `fe-i18n.log` | `git checkout <sha-trước-U43-4> -- tools/kiem-tat-ca.ps1 tools/test-cong-kiem.ps1` (hoặc `git revert <sha commit U43-4>`) | Cổng trở về trước `U43-4`. Không chạm dữ liệu/`.NET`. |
| Toàn bộ i18n (gỡ `next-intl`) | `git revert db7923e` (U2 dựng) + `git revert 379a356` (U3 harness/ảnh `en`); **hoặc** `git checkout <sha-trước-U43-2> -- apps/admin-web/messages apps/admin-web/i18n apps/admin-web/next.config.ts apps/admin-web/app/layout.tsx` + gỡ `next-intl` khỏi `apps/admin-web/package.json` + `pnpm install` | App trở về literal `vi` như trước `WP-43`. Nhớ xoá luôn `scripts/check-i18n.mjs` + script `check:i18n` nếu revert chọn tay; 0 migration/0 dữ liệu/0 API. |
| Ảnh `en` | Xoá 2 PNG `apps/admin-web/e2e/visual/__screenshots__/en-02-login.png`, `en-03-dashboard.png` (và `04-i18n.spec.ts` nếu gỡ harness) | Ảnh `vi` **không** bị ảnh hưởng; bộ chuẩn `vi` giữ nguyên. |
| Dữ liệu | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`; **không** cần `pg_dump`. |

- Không revert migration (không có migration). Không tắt bước CI nào để xanh (K-03).
- Bước cổng mới là **một khối `Buoc` độc lập** ⇒ revert riêng nó không động vào 4b-3/4b-4 (contrast/Storybook) hay 4c (`gen:api`).

## 5. Cổng (số đo)

> Số dưới đây **đã đo được** trên `feat/ui-wp43-i18n`. Nguồn: `docs/nhanh/handover-n130.md` (U2) + `docs/nhanh/handover-n131.md` (U3),
> trừ các dòng ghi rõ "đo trong `N132`". Không bịa số; dòng `-DayDu` là **G6 do ORCH đo trong `N132`**.

| Lệnh | Kết quả |
|---|---|
| `pnpm --filter @ecommerce/admin-web run check:i18n` (N130/N131) | `exit 0` · **vi 78 = en 78** · 6 namespace |
| `pnpm --filter @ecommerce/admin-web run check:i18n` (đo trong `N132`, sau khi thêm bước) | `exit 0` · `check:i18n OK - vi 78 keys = en 78 keys; namespaces: common, shell, menu, auth, dashboard, format` |
| Visual harness route (`playwright.visual.config.ts`, không `--update`) | `exit 0` · **58/58** (2,7–2,9 m) — 27 ảnh `vi` **0 đổi** + 2 ảnh `en` mới + 27 axe `vi` + 2 axe `en` |
| `04-i18n.spec.ts` lượt sạch | `exit 0` · **4/4** (30 s) · axe-en 2 route `lang=en`, serious 2 = `color-contrast` (cùng lớp AA sáng `D-344`) |
| `tools/e2e.ps1` (root, `vi`) | `exit 0` · **8/8** (51,8 s), không sửa test |
| `pnpm --filter @ecommerce/ui test` | `exit 0` · **81/81** (nền 72, **+9** `format.test.ts`) |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **60/60** |
| `pnpm lint` (gốc) · `pnpm typecheck` | `exit 0` · **0 error / 12 warning** (= nền) · **0** type error |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | `exit 0` · **0 diff** |
| `pwsh -File tools/kiem-tat-ca.ps1` (N131, 2 tệp local gitignored tạm ẩn) | `exit 0` · **13/13 bước · 497,5 s** (build 0/9 · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck/lint/contrast/storybook · `gen:api` 0 · DB **25/25** · `test-cong` **60/60**). ⚠️ Lượt này **chưa có** bước `FE: i18n keys`; thêm 1 bước ⇒ lượt cổng nhẹ kế tiếp kỳ vọng **14/14** (`-DayDu` ở dòng G6 nhiều bước hơn, gồm cả E2E/probe) |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (đo trong `N132`, sau khi thêm khoá) | `exit 1` · **53/54 DAT · 1 HONG** — NHÓM 1c **W1 ✅** (0 bước thiếu, gồm khoá mới `fe-i18n.log`) · **W2 ✅**; 1 HỎNG **môi trường**: `Y1)` hai tệp **local gitignored** `tools/ecommerce-run-chung.ps1`, `ecommerce-start.ps1` dùng API chỉ-Windows (rác môi trường, không thuộc diff). Khi tạm ẩn 2 tệp đó ⇒ **54/54 DAT** (tiền lệ N128/N130) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (đo trong `N132`, sau tài liệu này) | **PASS** · 373 tệp `.md` · 1101 link markdown · 2280 đường dẫn backtick · **0 tham chiếu chết** |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6, đo trong `N132`) | `exit 0` · **25/25 bước · 1.196,7 s** (`TAT CA PHEP KIEM DAT`) — build **106 s** · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck+Vitest **13,5 s** · lint **0 error/12 warning** · contrast **28/28 tối** · storybook **7,8 s** · **`FE: i18n keys` 0,7 s · vi 78 = en 78** · `gen:api` **0 diff** · DB **25/25** · `test-cong` **216,3 s** (W1/W2 ✅ gồm khoá `fe-i18n.log`) · E2E co phiên + 5 probe + outbox/oversell/giữ chỗ ĐẠT · Playwright **8/8** (69,9 s) · visual **58/58** (187,6 s: 27 ảnh `vi` 0 đổi + 2 ảnh `en` + 27 axe `vi` + 2 axe `en`). Tạm ẩn 2 tệp local gitignored (`Y1`) rồi hoàn lại; stderr rỗng |

**Ảnh chuẩn thay đổi trong WP-43** (`apps/admin-web/e2e/visual/__screenshots__/`):

- Thêm (2, `en` — test-only harness `U43-3`): `en-02-login.png` · `en-03-dashboard.png`.
- Ảnh `vi` (**27 route**): **0 đổi** — danh sách "ảnh `vi` dự kiến đổi" của đặc tả = **rỗng**.

- `-DayDu` (G6) chạy khi **tạm ẩn 2 tệp local gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` (`Y1` — môi trường,
  không thuộc diff; hoàn lại ngay sau lượt chạy).
- DoD: điều kiện trước push/merge = `-DayDu` `exit 0` — **đã đạt** (dòng `-DayDu` ở bảng trên, G6 `N132`). CI Linux vẫn phải xanh độc lập (`D-335`).

## 6. Khi hỏng — ai gọi

- **`FE: i18n keys (check:i18n)` đỏ** (khoá lệch/không đúng regex/namespace lạ): **`fe`** thêm/sửa khoá trong `apps/admin-web/messages/*`
  (`vi` là gốc — `D-347`); nếu khoá là của hàm/chuỗi ở `packages/ui` ⇒ **`ds`**. Nếu lỗi do **đấu dây bước cổng** (tên script/log/regex,
  `fe-i18n.log` thiếu) ⇒ **OPS** khôi phục đúng khối `Buoc '...'` / dòng NHÓM 1c.
- **`FE: build Storybook` / `FE: tuong phan token` đỏ**: giữ như `UI-42` §6 — `ds` sửa `packages/ui`; OPS chỉ khi lỗi ở khối `Buoc`.
- **`Web Admin: so anh 27 route` / `04-i18n.spec.ts` đỏ** (ảnh khác chuẩn): **`qa`** đối chiếu "danh sách ảnh dự kiến đổi" (`vi` = rỗng);
  ảnh `en` sinh trên Windows phải tái sinh CI Linux trước khi nhận. **KHÔNG** thêm mask/`--update` để xanh.
- **`test-cong-kiem` đỏ vì khoá `fe-i18n.log`**: ai xoá/đổi tên bước `FE: i18n keys` trong `tools/kiem-tat-ca.ps1` ⇒ **OPS** khôi phục
  khối `Buoc`; thiếu dòng trong NHÓM 1c ⇒ **OPS** thêm lại.
- **`-DayDu` đỏ do host giữ DLL / cổng 3000 bị chiếm**: **người/CI** (`D-335`); OPS **không** kill host/PID, **không** tắt bước để xanh.
- **Hỏng lúc chạy `next start` vì thiếu gói** (alias `next-intl/config`, `NextIntlClientProvider`): chưa chạy `pnpm install` sau khi lockfile
  đổi ⇒ **người triển khai** chạy `pnpm install` ở gốc repo (§3 bước 2).

**Nợ đang mở liên quan (không tự xử trong WP-43; nguồn `handover-n131.md` §5):**

- **`D-334`** — `check-agent-artifact.ps1 -Kind testplan` với SRS `docs/ui/*` vẫn KHONG-DAT vì heading `## §1.` (chủ người sửa regex);
  lần này đúng **1 lỗi**, không thiếu BR/NC. Bằng chứng thay thế: kiểm tay phủ **14/14 BR** (`UI-43-testplan.md`).
- **AA sáng E1–E5** (nút chính 3.77 · link 3.68 · badge 3.68 · danger 3.76 · text-muted 3.86) + `en` E2 **19 node** `color-contrast`
  = cùng lớp nợ `D-344` Q1, chuyển biến thể ở `U44-n`; axe `vi` **43 vi phạm = parity khít `UI-42`** (0 rule mới, P1 do WP-43 = 0).
- **D8 ngân sách bundle chưa đo chính thức** — `pnpm build` chạm `EPERM symlink` standalone (Windows); raw route danh sách 443 KB /
  gzip ước ~140 KB < 200 KB; cần số CI Linux (`U51-4`).
- **Ảnh `en` sinh trên Windows** — phải tái sinh CI Linux cùng bộ `vi` (`U51-4`).
- **F-04** `check-i18n.mjs` chỉ kiểm parity khoá + regex, chưa so placeholder/giá trị rỗng. **F-06** `soSkuSapHet ?? 0` đổi "—"→"0"
  ở biên hẹp (dashboard). **F-07** `auth.devHint` nay nằm trong RSC payload mọi route (gợi ý dev, không phải token) — nên ẩn ngoài dev.
- **Theme tối tắt tới `WP-51`** (`BR-17`, `D-344`). Body màn ngoài shell/menu/login/home vẫn `vi` ở chế độ `en` **có chủ**
  (`docs/ui/03-i18n.md` §7.2) — **không** phải lỗi. Công tắc ngôn ngữ dời `WP-47` (`D-346`).
- **2 tệp local gitignored** `tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1` (API chỉ-Windows) làm `test-cong` `Y1` đỏ trên
  máy này — **chủ môi trường** (tạm ẩn ⇒ 54/54); không thuộc diff.

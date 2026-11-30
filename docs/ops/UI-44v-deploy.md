# Triển khai `UI-44v` — vòng vá thẩm mỹ v2 cho nền tảng UI Web Admin (12 primitive mới + token S2/S3 + font Storybook), bước F6 OPS (30/11/2026)

> Phiên `N143`, nhánh `feat/ui-wp44v-tham-my`, chuỗi `ui-1`, WP-44 hàng `U44-v4`. Base `origin/tich-hop/ui` @ `6d392e9`,
> `git rev-list --count origin/tich-hop/ui..HEAD` = **16 commit**. Quyết định liên quan: `D-356` (người chốt `--action-primary`
> `#047857` + ghim `@fontsource/inter@5.3.0` cho Storybook) · `D-357` (12 primitive bổ sung, tổng **36**) · `D-358` (người duyệt
> Storybook; sau `U44-v4` người merge `tich-hop/ui` → `main`) · `D-355` (`--danger-on-soft`) · `D-335` (nợ `.NET`/Windows `EPERM`) ·
> `D-334` (nợ checker testplan). Đây là **vòng vá v2** sau WP-44 gốc (đã đóng ở `U44-5`/`N137`, tài liệu cũ
> [UI-44-deploy.md](UI-44-deploy.md)). **Thuần FE** — **0 migration, 0 biến môi trường ứng dụng mới, 0 thay đổi .NET**
> (không đổi `.cs`, `eCommerce.slnx`, `Directory.Packages.props`). Đặc tả: [04b-primitive-bo-sung.md](../ui/04b-primitive-bo-sung.md)
> (12 primitive) · [04-primitive.md](../ui/04-primitive.md) (24 primitive gốc) · [02-token.md](../ui/02-token.md) §7.

## 1. Phạm vi

- Nhánh/PR: `feat/ui-wp44v-tham-my` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④; `tich-hop/ui` xếp trên `tich-hop/gd3`). `U44-v4`
  **fast-forward** nhánh WP lên `tich-hop/ui` khi G6 `-DayDu` xanh; người merge `tich-hop/ui` → `main` sau đó (`D-358`).
- Lấy từ `git diff --stat origin/tich-hop/ui...HEAD`: **159 tệp — +8.332 / −541 dòng**. Trong đó:
  - **60 tệp** dưới `packages/ui/src/primitives/` — **12 thư mục MỚI** + **5 thư mục cũ vá** (`Badge`, `Button`, `Combobox`, `Input`,
    `Select` — S4 tinh chỉnh `Badge` size/viền, `Button` icon slot, `Input` hover/focus);
  - **12 primitive MỚI** (mỗi cái `.tsx` + `.css` + `.stories.tsx` + `.test.tsx`, `Accordion` thêm `Collapsible.tsx`):
    `Accordion`, `Alert`, `Breadcrumb`, `Card`, `DescriptionList`, `Kbd`, `Link`, `Progress`, `Rating`, `Steps`, `Table`,
    `ToggleGroup` — tổng **36** primitive; UI test **328** ca (42 tệp);
  - **3 story showcase** mới `packages/ui/src/showcase/{DanhSachDonHang,FormPhieu,HopThoai}.stories.tsx` + `showcase.css` +
    `Showcase.test.tsx`;
  - **Token** `packages/ui/src/tokens/`: `tokens.css` (+50/−…), `theme.css` (+1 dòng `--surface-card`/`--border-card` tối),
    `tokens.test.ts` (+59), `Tokens.stories.tsx`;
  - **Font/Storybook** `packages/ui/.storybook/preview.tsx` + `preview.css` — nạp `@fontsource/inter` **4 weight** 400/500/600/700;
    `packages/ui/package.json` thêm **devDependency** `@fontsource/inter 5.3.0` (`D-356` ①b); `packages/ui/scripts/check-contrast.mjs`;
  - **`apps/admin-web/e2e/visual/specs-story/primitives.spec.ts`** mở rộng **24 → 36** primitive + **36 ca `fontFamily` BR-25** +
    3 ảnh showcase (test-only harness, không phải bước cổng mặc định);
  - **63 PNG** dưới `apps/admin-web/e2e/visual/__screenshots__/`: **54** `story-prim-*` (36 `*-states.png` gồm 12 primitive mới +
    18 `*-open-{light,dark}.png`), **3** ảnh showcase mới, **5** ảnh `story-*` token cập nhật (`story-compare.png`/`story-density.png`/
    `story-typescale.png`…), và **đúng 1 ảnh route** `20-report-inventory.png`;
  - **20 tệp** dưới `docs/` (đặc tả `04b`/`00b`/`02`, testplan, a11y/review/2 docreview, biên bản duyệt Storybook v2, 5 handover
    `N138`–`N142`, `decisions.md`, `07`, `bang-phien-ui-1.md`, `hang-doi-xem-lai.md`);
  - `pnpm-lock.yaml` **+8 dòng** (devDep font transitive);
  - **0 `.cs`, 0 migration, 0 `packages/api-client/schema.d.ts`, 0 `eCommerce.slnx`/`Directory.Packages.props`, 0 `.github/**`,
    0 `tools/**`**.
- **Token S2** — `packages/ui/src/tokens/tokens.css:44-46`: `--action-primary` = `var(--nh-green-900)` (#047857), hover `green-950`,
  active `green-960` (trắng trên nền = **5.48**, hết nợ E1). Giá trị **N137 cũ** (đường lùi): `var(--nh-green-600)` /
  `var(--nh-green-700)` / `var(--nh-green-800)`. (`D-356` ghi dòng `43-45` vì gộp dòng chú thích `:43`; tệp thật: `--action-primary`
  ở `:44`, hover `:45`, active `:46`.)
- **Token S3** — thêm họ `--nh-slate-75/100`; `--surface-card` mới; `--surface-alt`→slate-100, `--surface-app`→slate-75 (#F5F7FA),
  `--surface-sidebar`→slate-100; `--text`/`--text-muted`/`--text-muted-strong`/`--text-disabled` và `--border`/`--border-strong` đổi
  sang họ **slate**; thêm `--border-card`; 7 token `--<tone>-border-soft`; `--font-variant-numeric`/`--tracking-tight`; `theme.css` thêm
  `--surface-card`/`--border-card` tối.
- **Migration:** **0** (không `migrations add`, không chạm schema). `DbMigrator` không áp gì mới; **không** cần `pg_dump`.
- **Biến môi trường:** **0** ứng dụng mới (§2). **.NET:** **0** thay đổi. **Cổng:** WP-44v **không** sửa `tools/**` — số bước cổng giữ
  nguyên; **không** có khoá mới ở `tools/test-cong-kiem.ps1`.

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- `@fontsource/inter@5.3.0` là **devDependency** của `packages/ui`, nạp **cục bộ** trong `packages/ui/.storybook/preview.tsx` — **không**
  đọc biến môi trường, **không** bí mật, **không** phải asset thời gian chạy của app.
- **App KHÔNG đổi font:** `apps/admin-web/app/layout.tsx` vẫn dùng `next/font` Inter; gói fontsource chỉ phục vụ **Storybook**.
- Cổng **6106** của harness ảnh story là hằng trong `apps/admin-web/e2e/visual/playwright.story.config.ts`, **không** phải biến môi
  trường (chỉ dùng khi chạy tay so ảnh story). `E2E_WEB` (tuỳ chọn, có sẵn từ trước) chỉ dùng khi cổng 3000 bị chiếm (`D-335`).
- Không khai gì ở `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (PR `feat/ui-wp44v-tham-my` → `tich-hop/ui`, hoặc FF khi `U44-v4`): `packages/ui` (12 primitive + 5 thư mục vá +
   `index.ts` + `showcase/*` + `tokens/*` + `.storybook/*` + `package.json` + `scripts/check-contrast.mjs`) + spec story + 63 PNG +
   tài liệu. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — BẮT BUỘC:** `pnpm-lock.yaml` **đã đổi** (+8 dòng) vì thêm **devDependency** `@fontsource/inter 5.3.0` (và
   transitive). Máy/bước nào bỏ `pnpm install` sẽ **hỏng lúc chạy Storybook / `pnpm --filter @ecommerce/ui test`** (không chỉ lúc
   build) — `preview.tsx` import trực tiếp `@fontsource/inter/{400,500,600,700}.css`. Chạy ở **gốc repo**.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh; bước cổng `FE: build Storybook` (`build-storybook`) cũng phải xanh
   (36 story primitive + 3 showcase). Ghi chú: trên Windows bước copy `output:"standalone"` có thể đỏ `EPERM` **sau** khi compile +
   static gen xong (nợ môi trường `D-335`, có từ N121/N130); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Cổng:** `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ); trước push/FF: `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`.
5. **Ảnh story là artefact commit:** 63 PNG `apps/admin-web/e2e/visual/__screenshots__/` **git commit** — gồm 54 `story-prim-*`,
   3 showcase, 5 `story-*` token và **1** ảnh route `20-report-inventory.png` (tập con của danh sách ảnh cho phép `02` §7). Ảnh sinh
   trên **Windows** ⇒ **phải tái sinh trên CI Linux** cùng bộ baseline trước khi nhận chuẩn cuối (khác biệt khử răng cưa font Inter).
6. **Không** chạy `dotnet ef database update` (cấm); **không** tắt bước CI nào để xanh (K-03).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Hệ quả / ghi chú |
|---|---|---|
| **(a) Gỡ `@fontsource/inter`** (devDep + 4 import trong `preview.tsx`) | `git revert 7f0c23d` — hoặc gỡ dòng `@fontsource/inter` khỏi `packages/ui/package.json` + lùi `packages/ui/.storybook/preview.tsx` (4 import) + `pnpm install`. | Storybook **mất font Inter tự host** ⇒ rơi về font fallback; test `fontFamily` **BR-25** (36 ca) **ĐỎ**; **app 0 ảnh hưởng** (vẫn `next/font`). 0 migration/0 dữ liệu. |
| **(b) Hoàn token S2/S3 về giá trị N137** | `git revert 26bca52` (token S1–S5). Cụ thể: `--action-primary` về `var(--nh-green-600)` / `--nh-green-700` / `--nh-green-800` (`tokens.css:44-46`); gỡ `--surface-card`/`--border-card`/họ slate/`--*-border-soft`/`--font-variant-numeric`/`--tracking-tight`. | **Trở lại nợ E1** (trắng trên #059669 = **3.77 < 4.5**) ⇒ `tokens.test.ts` + `FE: tuong phan token` đỏ; ảnh `story-prim-*`/`story-compare`/`story-density` lệch ⇒ phải sinh lại ảnh. Chỉ lùi khi có lý do, **không** để CI xanh. |
| **(c) Gỡ 12 primitive mới + showcase** | Xoá `packages/ui/src/primitives/{Accordion,Alert,Breadcrumb,Card,DescriptionList,Kbd,Link,Progress,Rating,Steps,Table,ToggleGroup}` + 3 showcase `packages/ui/src/showcase/*` + ảnh `story-prim-*-states.png` của 12 primitive + 3 ảnh `story-showcase-*.png`, và gỡ export tương ứng trong `packages/ui/src/index.ts`. | Về 24 primitive gốc (`UI-44`); test/story phải khớp lại 24; ảnh route **0** đổi (đã có trước). 0 migration/0 dữ liệu. |
| **(d) Toàn bộ vòng v2** | `git checkout 6d392e9 -- packages/ui apps/admin-web/e2e pnpm-lock.yaml` rồi `pnpm install`. | Đưa về đúng đỉnh `tich-hop/ui` **trước** v2 (`6d392e9`). **0** migration / **0** dữ liệu / **0** API. |
| **(e) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`; **không** cần `pg_dump`. Không revert migration (không có migration). |

- Lưu ý ghi chép: `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-35x` đã chốt; nếu lùi thì ghi
  dòng quyết định **mới** thay vì sửa dòng cũ.
- Gói font nằm trong **một** khối `devDependencies` của `packages/ui/package.json` ⇒ nhánh (a) = **một** lần sửa + `pnpm install`,
  không đụng gói khác.
- Không tắt bước CI nào để xanh (K-03).

## 5. Cổng (số đo)

> Số dưới đây **đã đo** ở `N143` trên `feat/ui-wp44v-tham-my` (log `artifacts/agent-tmp/g6-daydu-N143-r3.out.log`). Baseline `U44-v3` (N142) xem [handover-n142.md](../nhanh/handover-n142.md) §1.5. **Không bịa số.**

| Lệnh | Kết quả |
|---|---|
| G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (N143) | `exit 0` · **25/25 bước · 1.387,1 s** — build 150,9 s (**0 error / 9 warning** nền) · unit **2691/2691** · integration **171/171** · mermaid **214/0** · cổng tài liệu WP-44 **XANH** · FE typecheck **0** + Vitest **60/60** · lint **0 error / 12 warning** nền · contrast **28/28 tối** · Storybook 17,3 s · i18n **78=78** · `gen:api` **0 diff** · DB **25/25** · test-cong **60/60** · E2E có phiên **DAT** (143,7 s) · ADDR 32,6 · CUS 39,1 · PAY 38 · SAL 63,7 · oversell **11/0** · outbox **9/0** · outbox-2 **9/0** · giữ-chỗ-2 **18/0/0** · Playwright **8/8** (87,7 s) · so ảnh **58 passed** = 27 route + 27 axe (198,5 s) |
| `pnpm --filter @ecommerce/ui test` (N143, ORCH tái lập) | `exit 0` · **328/328** (42 tệp) — **không giảm** so `U44-v3` |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (N143) | **PASS** · 396 tệp · 1188 link · 2435 đường dẫn backtick · 0 tham chiếu chết |

- Hai sự cố **môi trường** đã xử lý trong `N143` (không do mã nguồn UI-44v): (i) 1 dòng `AbpEventOutbox` **sót từ phiên trước** làm `probe-outbox` tiền đề `O00` đỏ ở lượt 1 — relay của probe xả nốt, lượt 3 `O00 DAT | outbox = 0`; (ii) `.next` (build cũ) hỏng webpack runtime (`TypeError: a[d] is not a function`) ⇒ **xoá `.next` + `next build` sạch** rồi cổng lại (vẫn dính `EPERM standalone` `D-335` ở bước copy, `.next` hợp lệ) — E2E **8/8** + visual **58/58** xanh trên build sạch.

## 6. Khi hỏng — ai gọi

- **`FE: build Storybook` / `FE: tuong phan token` đỏ, hoặc token trong primitive sai**: **`ds`** sửa `packages/ui/src/primitives/**`
  + `packages/ui/src/tokens/**`; OPS chỉ khi lỗi ở khối `Buoc` của `tools/kiem-tat-ca.ps1` (WP-44v **không** sửa cổng lần này).
- **`pnpm --filter @ecommerce/ui test` / axe đỏ**: **`ds`** sửa primitive/test; **`a11y`** khi là phân loại tương phản/nhãn/bàn phím.
  **KHÔNG** nới test, **không** `.skip`/`.only` để xanh.
- **`fontFamily` BR-25 đỏ** (Storybook thiếu Inter): chưa `pnpm install` sau khi lockfile đổi, hoặc `preview.tsx` mất 4 import
  `@fontsource/inter` ⇒ **người triển khai** chạy `pnpm install` ở gốc repo / khôi phục import (§3 bước 2, §4 nhánh (a)).
- **`specs-story/primitives.spec.ts` đỏ** (ảnh story khác baseline): **`qa`** đối chiếu danh sách ảnh dự kiến đổi (`02` §7 +
  [04-primitive.md](../ui/04-primitive.md) §7.2 + [04b-primitive-bo-sung.md](../ui/04b-primitive-bo-sung.md) §7). Ảnh sinh trên
  Windows phải tái sinh CI Linux trước khi nhận. **KHÔNG** thêm mask/`--update` để xanh.
- **Ảnh route khác ngoài `20-report-inventory.png`**: ngoài danh sách cho phép ⇒ **`ux`/`qa`** đối chiếu; khác biệt ngoài danh sách
  là **đỏ** (`D-356` ⑥).
- **`-DayDu` đỏ do host giữ DLL / cổng 3000 bị chiếm / `pnpm build` chạm `EPERM standalone`**: **người/CI** (`D-335`); OPS **không**
  kill host/PID, **không** tắt bước để xanh.
- **`test-cong-kiem` `Y1` đỏ vì 2–3 tệp local gitignored `tools/ecommerce-{run-chung,start,stop}.ps1`**: **chủ môi trường** — tạm
  dời rồi hoàn lại (không thuộc diff).
- **`check-agent-artifact -Kind testplan` `exit 1` vì `D-334`**: checker regex chưa đọc `## §1.` của `docs/ui/**` — chủ **người** sửa
  regex; bằng chứng thay thế = kiểm tay 40/40 BR + negative control ([UI-44-testplan.md](../tests/UI-44-testplan.md)).

**Nợ đang mở liên quan (không tự xử trong WP-44v; nguồn [handover-n142.md](../nhanh/handover-n142.md) §5):**

- **`D-334`** — checker testplan không đọc heading `## §1.` của `docs/ui/**` (chủ ops/người).
- **A-13** — 3 story tối (accordion/description-list/steps) chưa tô `--surface-app` ⇒ `color-contrast` artifact (chủ `ds`; sửa story).
- **A-14** — `link-in-text-block` tối (`--link-text`/`--text` = 2.03 < 3, không gạch chân; BR-40 chỉ gạch chân khi hover) — chủ
  `ux`/`decider`.
- **A-09** — `aria-hidden-focus` `DropdownMenu` (Radix modal) — chủ `rev`/`qa`.
- **`D-335`** — `pnpm build` (Next) chạm `EPERM standalone` trên Windows; compile + static gen xanh, CI Linux xanh.
- **Ảnh sinh trên Windows** — cổng visual CI Linux phải tái sinh cả bộ (font fallback Inter) trước khi nhận chuẩn cuối.

# Triển khai `UI-44` — 24 UI primitive (2 nhóm: nhập liệu/hiển thị + lớp phủ) cho nền tảng UI Web Admin, bước F6 OPS (29/11/2026)

> Phiên `N137`, nhánh `feat/ui-wp44-primitive`, chuỗi `ui-1`, WP-44 hàng `U44-5`. Quyết định liên quan: `D-327` ⑤ (chuỗi nền tảng UI),
> `D-329` (bản ghim), `D-349` (đúng 4 gói runtime ghim chính xác; không `shadcn` CLI, không khai `date-fns`), `D-350` (CSS thuần + `cva`,
> không thêm Tailwind), `D-351` (E1 nút chính 3.77 giữ ở WP-44, người quyết ở `U44-n`), `D-355` (chữ đỏ ngữ nghĩa dùng `--danger-on-soft`),
> `D-335` (nợ môi trường `.NET`/Windows), `D-334` (nợ checker testplan). Đây là WP **THUẦN FE** — **0 migration, 0 biến môi trường ứng dụng mới,
> 0 thay đổi .NET** (không đổi `.cs`, `eCommerce.slnx`, `Directory.Packages.props`). Đặc tả: [04-primitive.md](../ui/04-primitive.md) §1.2 (24 primitive,
> 2 nhóm) · §7 (danh sách ảnh story dự kiến đổi).

## 1. Phạm vi

- Nhánh/PR: `feat/ui-wp44-primitive` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④; `tich-hop/ui` xếp trên `tich-hop/gd3`). Không mở PR riêng
  (PR xếp chồng mở cuối chuỗi); `U44-5` **fast-forward** nhánh WP lên `tich-hop/ui` khi G6 `-DayDu` xanh.
- Lấy từ `git diff --stat origin/tich-hop/ui...HEAD`: **159 tệp — +15.083 / −531 dòng**. Trong đó:
  - **96 tệp** dưới `packages/ui/src/primitives/` (**24 thư mục**, mỗi thư mục `.tsx` + `.css` + `.stories.tsx` + `.test.tsx`);
  - **42 PNG** binary `apps/admin-web/e2e/visual/__screenshots__/story-prim-*.png` (**42 baseline** = 24 ảnh `AllStates` + 18 ảnh lớp phủ mở sáng/tối);
  - `pnpm-lock.yaml` **+2.236 / −500** (4 gói runtime, `D-349`);
  - **14 tệp** dưới `docs/` (đặc tả, testplan, 2 biên bản kiểm, 4 handover, `decisions.md`, kế hoạch, sổ phiên);
  - **0 `.cs`, 0 migration, 0 `packages/api-client/schema.d.ts`, 0 `eCommerce.slnx`/`Directory.Packages.props`, 0 `.github/**`, 0 `tools/**`**.
- **`packages/ui` — 24 primitive, 2 nhóm** (đúng §1.2):
  - **Nhóm `U44-2` (15 — nhập liệu + hiển thị):** `Button`, `IconButton`, `Input`, `Textarea`, `Select`, `Checkbox`, `Radio`/`RadioGroup`,
    `Switch`, `Label`/`FormField`, `Badge`/`CountBadge`, `Avatar`, `Separator`, `Skeleton`, `Spinner`, `Tabs`/`CountBadge`.
  - **Nhóm `U44-3` (9 — lớp phủ):** `Tooltip`, `Popover`, `DropdownMenu`, `Dialog`, `AlertDialog`, `Drawer`, `Toast`, `Combobox`, `DatePicker`.
  - Mỗi primitive có story `Default`/`AllStates` (sáng/tối/compact qua toolbar) + test Vitest/axe sáng+tối; xuất qua **một** điểm
    `packages/ui/src/index.ts` (24 named + subcomponent).
- **Gói runtime thêm (ghim chính xác, `D-349`):** `radix-ui 1.8.1` (nhóm `U44-2`), `cmdk 1.1.1`, `sonner 2.0.8`, `react-day-picker 10.0.2`
  (nhóm `U44-3`) — khai trực tiếp trong `packages/ui/package.json`; `date-fns`/`@date-fns/tz` chỉ **kéo transitive**, **không** khai trực tiếp.
  Style = CSS thuần + `cva` + `var(--token)` (`D-350`), không thêm Tailwind cho `packages/ui`/Storybook.
- **`apps/admin-web` (chỉ 2 tệp nguồn + 1 spec + 42 ảnh):**
  - `apps/admin-web/postcss.config.mjs`: `plugins` từ **mảng chuỗi** sang **object map** — để `postcss-load-config` (Vite/Vitest) nạp
    `@tailwindcss/postcss`; cần cho test Vitest import CSS từ `@ecommerce/ui`. Không đổi kết quả CSS của Next.
  - `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts`: harness ảnh story (Playwright + `playwright.story.config.ts` +
    `storybook-server.mjs`, cổng 6106) — **test-only, không phải bước cổng mặc định**.
- **Tài liệu (14 tệp):** [04-primitive.md](../ui/04-primitive.md) (mới, đặc tả 24 BR), `docs/ui/02-token.md` (1 dòng), [UI-44-testplan.md](../tests/UI-44-testplan.md)
  (24/24 BR + 3 negative control), [UI-44-a11y.md](../reviews/UI-44-a11y.md) (PASS), [UI-44-review.md](../reviews/UI-44-review.md) (PASS),
  handover [n133](../nhanh/handover-n133.md)/[n134](../nhanh/handover-n134.md)/[n135](../nhanh/handover-n135.md)/[n136](../nhanh/handover-n136.md),
  [decisions.md](../nhanh/decisions.md) (`D-348`…`D-355`), [07-ke-hoach-trien-khai.md](../nhanh/07-ke-hoach-trien-khai.md),
  [bang-phien-ui-1.md](../agents/bang-phien-ui-1.md).
- **Migration:** **0** (không `migrations add`, không chạm schema). `DbMigrator` không áp gì mới; **không** cần `pg_dump`.
- **Biến môi trường:** **0** ứng dụng mới (§2). **.NET:** **0** thay đổi.
- **Cổng:** WP-44 **không** sửa `tools/**` — số bước cổng giữ nguyên (14 bước cổng nhẹ), **không** có khoá mới ở `tools/test-cong-kiem.ps1`.

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- 4 gói runtime mới khai **version cứng** trong `packages/ui/package.json` — **không** đọc biến môi trường, **không** bí mật.
- Cổng **6106** của harness ảnh story là hằng trong `apps/admin-web/e2e/visual/playwright.story.config.ts`, **không** phải biến môi trường
  (chỉ dùng khi chạy tay so ảnh story). `E2E_WEB` (tuỳ chọn, có sẵn từ trước) chỉ dùng khi cổng 3000 bị chiếm (`D-335`).
- Không khai gì ở `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (PR `feat/ui-wp44-primitive` → `tich-hop/ui`, hoặc FF khi `U44-5`): `packages/ui` (24 primitive + `index.ts` + `package.json`
   + `test/setup.ts`) + `apps/admin-web/postcss.config.mjs` + spec story + 42 PNG + tài liệu. Không có migration ⇒ `DbMigrator` không có gì để áp;
   **không** cần `pg_dump`.
2. **`pnpm install` — BẮT BUỘC:** `pnpm-lock.yaml` **đã đổi** (+2.236 / −500) vì thêm **4 gói RUNTIME** `radix-ui 1.8.1`, `cmdk 1.1.1`,
   `sonner 2.0.8`, `react-day-picker 10.0.2` (và transitive `date-fns`/`@date-fns/tz`). Máy/bước nào bỏ `pnpm install` sẽ **hỏng lúc chạy**
   (không chỉ lúc build): primitive import trực tiếp `radix-ui`/`cmdk`/`sonner`/`react-day-picker`. Chạy ở **gốc repo**.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Bước cổng `FE: build Storybook` (`build-storybook`) cũng phải xanh.
   Ghi chú: trên Windows bước copy `output:"standalone"` có thể chạm `EPERM symlink` **sau** khi compile + static gen xong (nợ môi trường
   `D-335`, có từ N121/N130); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Cổng:** `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ); trước push/FF: `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`.
5. **Ảnh story là artefact commit:** 42 PNG `apps/admin-web/e2e/visual/__screenshots__/story-prim-*.png` **git commit** (tệp riêng,
   **0** đụng 27 ảnh route — xem §5). Sinh trên Windows ⇒ **phải tái sinh trên CI Linux** cùng bộ baseline trước khi nhận chuẩn cuối
   (khác biệt font khử răng cưa, như `UI-43`).
6. **Không** chạy `dotnet ef database update` (cấm); **không** tắt bước CI nào để xanh (K-03).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-44** (24 primitive + 4 gói + 42 ảnh + `postcss` + tài liệu) | `git revert 16974ee 107cda9 5515183 4fc2bb8 347eaff 604ce74 35e1724 9ab98bc d27aca4 31dc846 d8cc519 9496fbb c39d9c2` (13 commit `U44-1`…`U44-4`, mới→cũ) — hoặc `git checkout 98ae6cc -- packages/ui apps/admin-web/postcss.config.mjs apps/admin-web/e2e/visual pnpm-lock.yaml` rồi gỡ 4 gói khỏi `packages/ui/package.json` và `pnpm install`. | App trở về trước `WP-44` (đỉnh `tich-hop/ui` = `98ae6cc`). `98ae6cc` là mốc **trước** commit `U44-1` (`c39d9c2`). **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ `D-355`** (chữ đỏ ngữ nghĩa → `--danger-on-soft`) | `git revert 4fc2bb8` — đổi lại **4 dòng** `color` ở `Label.css:15,36`, `Combobox.css:263`, `DropdownMenu.css:53` về `--action-danger`; hoàn lại dòng `labels.ariaLabel` của `DatePicker.stories.tsx` nếu muốn giữ A-01 (cùng commit). Kèm commit `ux` cập nhật [04-primitive.md](../ui/04-primitive.md) theo `D-355`. | Viền lỗi `--danger` và nền nút danger `--action-danger` **không** đổi theo `D-355`. Lùi `D-355` đưa **A-02** về lại (chữ lỗi tối 2.76 < 4.5) ⇒ chỉ lùi khi có lý do, không để CI xanh. |
| **(c) Ảnh story `story-prim-*`** | Xoá **42 PNG** dưới `apps/admin-web/e2e/visual/__screenshots__/story-prim-*.png` (+ `specs-story/primitives.spec.ts` nếu gỡ harness so ảnh). | 27 ảnh **route** (`.png` dạng `<số>-<slug>`) **không** bị ảnh hưởng — WP-44 **0** ảnh route đổi. Story `Tokens/Catalog` cũ **0** đổi. |
| **(d) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`; **không** cần `pg_dump`. Không revert migration (không có migration). |

- Lưu ý ghi chép: `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-34x`/`D-35x` đã chốt; nếu lùi `D-355`
  thì ghi dòng quyết định **mới** thay vì sửa dòng cũ.
- Gói nằm trong **một** khối dependency của `packages/ui/package.json` ⇒ gỡ 4 gói là **một** lần sửa + `pnpm install`, không đụng gói khác.
- Không tắt bước CI nào để xanh (K-03).

## 5. Cổng (số đo)

> Số dưới đây **đã đo được** trên `feat/ui-wp44-primitive`. Nguồn: handover `N133`–`N136`, trừ dòng `-DayDu` ghi rõ
> "G6 — đo trong `N137`" (log `artifacts/g6-daydu-N137.out.log`). Không bịa số.

| Lệnh | Kết quả |
|---|---|
| `pnpm --filter @ecommerce/ui test` (N136, tái lập độc lập) | `exit 0` · **228/228** · 29 tệp · 51,30 s |
| `pnpm --filter @ecommerce/ui exec playwright test -c e2e/visual/playwright.story.config.ts` (N136) | `exit 0` · **90/90** (2,5 m; primitives 80 + `Tokens` 10) |
| `build-storybook` (bước `FE: build Storybook`, N136) | `exit 0` · 15,4 s · 24 story mới |
| `pnpm lint` (gốc) · `pnpm typecheck` | `exit 0` · **0 error / 12 warning** (= nền) · **0** type error |
| `FE: tuong phan token` (contrast) | `exit 0` · **28/28** tối |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | `exit 0` · **0 diff** |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **60/60** |
| `negative-control.ps1` × 3 (`NC-U44-1/2/3`, N136) | mỗi ca `exit 1` (đỏ) → khôi phục → `exit 0` (xanh); tệp sản phẩm khôi phục sạch |
| `pwsh -File tools/kiem-tat-ca.ps1` (N135) | `exit 0` · **14/14 bước · 409,7 s** (unit 2691 · integration 171 · DB 25/25 · test-cong 60/60) |
| `pwsh -File tools/kiem-tat-ca.ps1` (N136) | `exit 0` · **14/14 bước · 594 s** — build 105,6 s · unit 35,1 · integration 37,4 · mermaid 16,3 · cổng tài liệu 1,4 · FE typecheck+vitest 37 · FE lint 24,8 · contrast 0,1 · build-storybook 15,4 · i18n 1,1 · `gen:api` 3,9 (0 diff) · DB **25/25** · test-cong **60/60**. E2E bỏ qua (cần `-DayDu` — hàng `U44-5`). |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (N136) | **PASS** · 1.126 link · 2.335 đường dẫn backtick · 0 tham chiếu chết |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/04-primitive.md` (N136) | `exit 1` · **KHONG-DAT chỉ vì `D-334`** (checker regex `^##\s+1\.` không đọc heading `## §1.` của `docs/ui/**`); **kiểm tay 24/24 BR + 3 dòng `exit` NC** |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (**G6 — đo trong `N137`**) | `exit 0` · **25/25 bước · 1.283 s** — build 119,6 · unit **2691/2691** · integration **171/171** · mermaid **214/0** · FE typecheck 0 lỗi + Vitest **60/60** · lint 0 error/12 warning · contrast **28/28 tối** · Storybook 14,2 · i18n **78=78** · `gen:api` 0 diff · DB **25/25** · test-cong 230,5 · E2E có phiên 146,4 · 4 probe HTTP + oversell/outbox/outbox-2/giữ-chỗ-2 · Playwright **8/8** 74,7 · visual **58 passed** = 27/27 ảnh route + 27 axe 202,8. Log: `artifacts/g6-daydu-N137.out.log` (kết thúc `TAT CA PHEP KIEM DAT (1283s)` + `TONG SO BUOC DAT: 25`). |

**Ảnh chuẩn thay đổi trong WP-44** (`apps/admin-web/e2e/visual/__screenshots__/`):

- Thêm (**42**, story — test-only harness `U44-4`): 24 ảnh `story-prim-<tên>-states.png` + 18 ảnh `story-prim-<tên>-open-{light,dark}.png`.
- Ảnh **route** (`<số>-<slug>.png`): **0 đổi** — danh sách "ảnh route dự kiến đổi" của [04-primitive.md](../ui/04-primitive.md) §7.1 = **rỗng**.
- Story cũ `Tokens/Catalog`: **0 đổi** (§7.2).

- `-DayDu` (G6) chạy khi **tạm dời** 2–3 tệp local gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` (`Y1` — môi trường, không thuộc diff;
  hoàn lại ngay sau lượt chạy; tiền lệ N126–N136).
- DoD: điều kiện trước push/FF = `-DayDu` `exit 0` — **đã đạt** (dòng `-DayDu` ở bảng trên, G6 `N137`: 25/25 · 1.283 s).
  CI Linux vẫn phải xanh độc lập (`D-335`).

## 6. Khi hỏng — ai gọi

- **`FE: build Storybook` / `FE: tuong phan token` đỏ, hoặc token trong primitive sai**: **`ds`** sửa `packages/ui/src/primitives/**`;
  OPS chỉ khi lỗi ở khối `Buoc` của `tools/kiem-tat-ca.ps1` (WP-44 **không** sửa cổng lần này).
- **`pnpm --filter @ecommerce/ui test` / axe đỏ**: **`ds`** sửa primitive/test; **`a11y`** khi là phân loại tương phản/nhãn/bàn phím.
  **KHÔNG** nới test, **không** `.skip`/`.only` để xanh.
- **`Web Admin: so anh ...` / `specs-story/primitives.spec.ts` đỏ** (ảnh story khác baseline): **`qa`** đối chiếu danh sách ảnh dự kiến đổi
  (§7 của đặc tả: route = rỗng, chỉ story mới). Ảnh sinh trên Windows phải tái sinh CI Linux trước khi nhận. **KHÔNG** thêm mask/`--update` để xanh.
- **`-DayDu` đỏ do host giữ DLL / cổng 3000 bị chiếm / `pnpm build` chạm `EPERM symlink`**: **người/CI** (`D-335`); OPS **không** kill host/PID,
  **không** tắt bước để xanh (K-03).
- **`test-cong-kiem` `Y1` đỏ vì 2–3 tệp local gitignored `tools/ecommerce-{run-chung,start,stop}.ps1`**: **chủ môi trường** — tạm dời rồi
  hoàn lại (không thuộc diff); không xoá vĩnh viễn.
- **`check-agent-artifact -Kind testplan` `exit 1` vì `D-334`**: checker regex chưa đọc `## §1.` của `docs/ui/**` — chủ **người** sửa regex;
  bằng chứng thay thế = kiểm tay **24/24 BR** + 3 negative control ([UI-44-testplan.md](../tests/UI-44-testplan.md)).
- **E1 nút chính** `#059669`/chữ trắng = **3.77** (< 4.5): ngoại lệ **đã khai** `D-351`/BR-11 — **người** quyết biến thể AA ở `U44-n`;
  **không** tự đổi `#059669` để "cho xanh".
- **Hỏng lúc chạy vì thiếu gói** (`radix-ui`/`cmdk`/`sonner`/`react-day-picker` không resolve): chưa chạy `pnpm install` sau khi lockfile đổi
  ⇒ **người triển khai** chạy `pnpm install` ở gốc repo (§3 bước 2).
- **`postcss.config.mjs` bị đổi ngược về mảng chuỗi**: test Vitest import CSS `@ecommerce/ui` đỏ lại ⇒ **`fe`/chủ `apps/admin-web`** khôi phục
  object map (R-04); OPS không tự sửa ngoài vùng.

**Nợ đang mở liên quan (không tự xử trong WP-44; nguồn [handover-n136.md](../nhanh/handover-n136.md) §5):**

- **`D-334`** — checker testplan không đọc heading `## §1.` của `docs/ui/**` (chủ người); bằng chứng tay 24/24 BR + 3 NC.
- **`D-351`** — E1 nút chính 3.77 (ngoại lệ đã khai); người quyết biến thể AA ở `U44-n`.
- **`D-335`** — `pnpm build` (Next) chạm `EPERM symlink` ở copy `standalone` trên Windows; compile + static gen xanh, CI Linux xanh.
- **Theme tối TẮT tới `WP-51`** (`D-344`/`BR-17`): Storybook chỉ phủ sáng/tối/compact trong harness; app thật phát `data-theme="light"`.
- **2–3 tệp local gitignored** `tools/ecommerce-{run-chung,start,stop}.ps1` làm `test-cong` `Y1` đỏ nếu có mặt — môi trường, không thuộc diff.
- **P3 còn mở:** R-02 `Combobox` root chưa forward `...rest`; R-03 thiếu ca vitest cho fix ARIA `CommandList hidden`; A-09 `aria-hidden-focus`
  của `DropdownMenu` (axe tĩnh, mô hình Radix modal + trap BR-09) — hàng sau/`U44-n`.

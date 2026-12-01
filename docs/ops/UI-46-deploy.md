# Triển khai UI-46 — form kit + trạng thái + pattern bổ sung, bước F6 OPS (01/12/2026)

> Phiên `N153`, nhánh `feat/ui-wp46-form`, chuỗi `ui-1`, WP-46 hàng `U46-4` (F6 OPS + G6). Quyết định liên quan:
> `D-327` ④/⑤/⑥ (chuỗi nền tảng UI), `D-329` (3 bản ghim form của WP-46: `react-hook-form 7.92.0` · `zod 4.6.7` ·
> `@hookform/resolvers 7.0.9`), `D-362` (ratify [`01`](../ui/01-kien-truc-ui.md) §14.1–§14.7; tiền `vi` giữ `D-347`),
> `D-363` (`FormItem.control` **bắt buộc**), `D-347` (tiền `vi` dấu chấm; ngày `dd/MM/YYYY`, 24h), `D-353` (nhãn qua object
> `labels`; 0 `next-intl`/0 chuỗi Việt trong `*.tsx` primitive), `D-355` (chữ đỏ ngữ nghĩa trên nền thường dùng
> `--danger-on-soft`), `D-356` (nút chính sáng `#047857`; font Inter tự host), `D-361` (cổng ngân sách bundle theo baseline
> đóng băng 204 800 B), `D-335` (nợ `.next/standalone` EPERM trên Windows), `D-339` (đo cổng trên worktree sạch; CRLF),
> `D-334` (nợ checker testplan), `D-364` (re-baseline 1 ảnh route `#8` do mask `thead`, test-only; áp recipe `D-338`). Đặc tả: [`docs/ui/06-form-trang-thai.md`](../ui/06-form-trang-thai.md) §1–§7 (**38 BR**;
> §7.1 **0 route đổi**) · [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §8 (ngân sách · 7 tiền tố route) · §14.

## 1. Phạm vi

- **Nhánh/PR:** `feat/ui-wp46-form` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). Không mở PR riêng (PR xếp chồng mở cuối chuỗi);
  `U46-4` **fast-forward** nhánh WP lên `tich-hop/ui` khi G6 `-DayDu` xanh. **Không** merge `main` (việc người, `D-358` ③).
- **WP-46 THUẦN FE + test + tài liệu** — 201 tệp, **+20 749 / −44** dòng so với đỉnh `origin/tich-hop/ui` trước WP (`8b649bf`):

  | Nhóm | Số tệp | Nội dung |
  |---|---:|---|
  | `packages/ui/**` | 101 | 81 `src/patterns/**` (20 thư mục: 14 lõi `U46-2` + 6 bổ sung `U46-2b`; colocate `.css`/`.stories.tsx`/`.test.tsx`, `Form` thêm `FormDisabledContext.ts`) · 5 `stories/Templates` (story 5 mẫu trang) · 5 `src/templates` (test 5 mẫu trang) · **4 `src/primitives`** (vá P1 a11y `U46-3`: `DatePicker`, `Combobox.{tsx,css}` — chỉ accessible name + hit-target, xem §7) · 3 `src/lib` · `test/forms.integration.test.tsx` · `src/index.ts` · `package.json` |
  | `apps/admin-web/**` | 83 | **toàn bộ** `e2e/visual/**` (harness story, ảnh chuẩn, ca axe/pixel — **test-only**), gồm re-baseline ảnh `#8`: `e2e/visual/specs/01-tinh.spec.ts` + `e2e/visual/__screenshots__/08-inventory-bill.png` (`D-364`); **0** `app/**`/`components/**`/`lib/**` ⇒ **0 route/trang đổi do sản phẩm** |
  | `docs/**` | 15 | đặc tả `06`, `01` §14, `00b`; DOCREV/a11y/review; testplan; handover; `07` §13; registry |
  | `pnpm-lock.yaml` | 1 | +117 dòng, **từ `U46-2`** (3 bản ghim `D-329` + transitive `@standard-schema/utils@0.3.0`); phiên này **không** đổi |
  | `agents/state/**` | 1 | registry phiên (ORCH) |

- **0 migration, 0 tệp `.cs`, 0 schema DB, 0 chạm DB** (`handover-n149/n150/n151/n152` §3). `DbMigrator` **không có gì để áp**;
  **không** cần `pg_dump`; **không** có chủ migration nào bị chạm.
- **0 gói mới ở `U46-4`.** 3 bản ghim đã thêm ở `U46-2` (`D-329`/`D-362`); `packages/ui/package.json` thêm **đúng 3 dòng**,
  `pnpm-lock.yaml` đổi từ `U46-2` ⇒ điều kiện `pnpm install` ghi ở §3 bước 2.
- **0 biến môi trường ứng dụng mới** (§2).
- **0 sửa `.github/workflows/**` và 0 sửa `tools/**`:** WP-46 không chạm hai vùng này. Cổng chạy qua `tools/kiem-tat-ca.ps1`
  mà CI đã gọi `-DayDu` (`.github/workflows/ci.yml:207`, sau `pnpm build` ở `:135`) ⇒ **tự có hiệu lực trên CI Linux**.
- **Không đổi ngân sách bundle:** WP-46 không chuyển route, không thêm chunk vào route nào ⇒ baseline `D-361` giữ nguyên
  (5 route 260,9–265,1 KiB vẫn `DangKy`, chủ `WP-47`).

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- `STORY_PORT` (mặc định `6106`) là biến của **harness cổng story** (`apps/admin-web/e2e/visual/playwright.story.config.ts:19`),
  **không** phải biến môi trường ứng dụng; không khai ở `.env`/secret store.
- `NguongByte = 204800` (200 × 1024) là **hằng trong** `tools/ngan-sach-bundle-baseline.ps1`, **không** đọc môi trường.
- Không `echo` biến, không token trong tham số dòng lệnh (`O1`).

## 3. Thứ tự triển khai

1. **Merge FE** (FF `feat/ui-wp46-form` → `tich-hop/ui` khi G6 `-DayDu` xanh): `packages/ui/**` + `apps/admin-web/e2e/visual/**`
   + `docs/**` + `pnpm-lock.yaml`. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install --frozen-lockfile` — CÓ ĐIỀU KIỆN.** Phiên `U46-4` không đổi lockfile, nhưng WP-46 đổi lockfile ở `U46-2`
   (`+117` dòng, đúng 3 bản ghim `D-329`). **Bắt buộc chạy** ở gốc repo nếu môi trường triển khai chưa từng cài sau commit
   `399a2bd` (`U46-2`) — bao gồm **mọi lượt FF từ `8b649bf` lên `tich-hop/ui`**; dùng `--frozen-lockfile` để pnpm không tự sửa
   lockfile. Đã có `node_modules` đúng lockfile ⇒ bỏ qua. **Không** đổi `Dockerfile`/`docker-compose.yml`: `COPY packages/ui`
   đã có từ `WP-41` (`handover-n149` §5 #4).
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** `pnpm --filter @ecommerce/ui build-storybook` phải xanh — ca Playwright story/axe/pixel dùng
   `packages/ui/storybook-static`.
5. **Cổng nhẹ:** `pwsh -File tools/kiem-tat-ca.ps1` (gồm bước ngân sách bundle); **trước push/FF:**
   `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6). Theo `D-339`, đo trên **worktree sạch ở đúng SHA**; nếu checkout CRLF làm ca
   tự kiểm `B2`/`Y1` đỏ, **LF-hoá riêng** `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (tệp dùng một lần, **không**
   commit) — xem §6.
6. **Cấm:** `dotnet ef database update` (deny, `D-75`); tắt/bỏ bước CI để xanh (K-03); nới `16,7 ms` (`D-360` ②) hoặc
   `204.800 B` (`D-361`) không có `D-xx`.

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-46** (101 `packages/ui` + 83 `e2e/visual` + 15 `docs` + lockfile + registry + `docs/ops/UI-46-deploy.md`) | `git revert` các commit `N153` (`U46-4`) **và** 13 commit WP-46 (mới→cũ): `fe6ce24 84dc666 d984db6 3c68342 95b7b42 ff5ace6 864afaf 9a93488 dad893f 399a2bd ca511dc cc1a732 c57a375`; hoặc trên nhánh WP **chưa FF**: `git checkout 8b649bf -- packages/ui apps/admin-web/e2e/visual docs/ui docs/reviews docs/tests docs/nhanh docs/agents agents/state pnpm-lock.yaml` rồi commit. | Đỉnh `origin/tich-hop/ui` **trước** WP-46 = **`8b649bf`**. App/gói trở về trước WP-46. **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ commit `U46-4`** (phiên `N153`: tệp này + 1 dòng `07` §13 + handover + registry) | `git revert <commit U46-4>` — xoá `docs/ops/UI-46-deploy.md`, dòng `U46-4` trong [`07`](../nhanh/07-ke-hoach-trien-khai.md) §13, handover `N153`, cập nhật registry. | Không chạm mã/tệp cổng ⇒ `-DayDu` vẫn xanh. Nếu `07`/handover đã có dòng phiên sau, revert có thể xung đột ⇒ resolve tay, **không** xoá dòng người khác. **0** dữ liệu. |
| **(c) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`, 0 chạm DB; **không** cần `pg_dump`. Không revert migration (không có migration). |
| **(d) Ảnh `#8` re-baseline (test-only, `D-364`)** | `git checkout -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/__screenshots__/08-inventory-bill.png` (hoặc `git revert` commit `U46-4`) | Mask `main table thead` cho `#8` (đúng recipe `D-338`); ảnh route **DUY NHẤT** đổi do harness, **0** route đổi do sản phẩm. CI DB trống vẫn có thể đỏ `#8` = nợ có sẵn F-03 (`U42-4`/`U51-4`). **0** dữ liệu/0 migration. |

- **Sau khi đã FF vào `tich-hop/ui`:** **không** `git reset --hard`/`push --force` trên nhánh dùng chung — dùng `git revert`
  (đường lùi (a)); lịch sử nhánh tích hợp là của mọi luồng `ui-1`.
- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-329`/`D-347`/`D-353`/`D-355`/`D-356`/
  `D-361`/`D-362`/`D-363` đã ghi; đổi chính sách ⇒ ghi dòng quyết định **mới**.
- **2 dòng bắt buộc của cổng ngân sách (`D-361` ⑦ — áp nguyên trạng cho UI-46):**
  - **Điều kiện Linux:** WP-46 **không** đổi route và **không** sửa `tools/ngan-sach-bundle-baseline.ps1` ⇒ baseline giữ
    `NguongByte = 204800`, 5 route `DangKy` nguyên vẹn. Bước ngân sách bundle chạy ở **cổng mặc định**; trên **Linux
    fail-closed** (`.next` thiếu/cũ ⇒ exit 2; vượt ngưỡng/`NganSachByte` ⇒ exit 1); trên **Windows** in
    `⚠️ BỎ QUA ĐO (Windows, D-335 EPERM .next/standalone)` + **exit 0**. Bước hiệu năng DataTable (`BR-08`) **chỉ chạy Linux
    trong `-DayDu`**; Windows in `── [BO QUA]`. **Không** nới `16,7 ms`/`204.800 B` không có `D-xx`.
  - **Đường lùi:** xem hàng (b) — `git revert` commit `U46-4`, **0** dữ liệu/0 migration.
- **Ghi chú `D-339` (CRLF):** `kiem-tat-ca.ps1` trên **checkout chính** đỏ `Y1` do CRLF + 3 launcher gitignored; bằng chứng
  là **worktree sạch** ở đúng SHA (`N152`: 15/15). **Không** sửa ca kiểm/launcher để xanh.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**. Nguồn: `docs/nhanh/handover-n149.md`…`handover-n152.md` §1 và G6 `N153` do ORCH chạy (log
> `artifacts/n153/n153-g6-run3-green.log`). Không bịa số.

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet test test/eCommerce.Tests --no-build` | `exit 0` · **2691/2691** (WP-46: 0 `.cs` ⇒ không đổi) | N152 §1.1 |
| `pnpm --filter @ecommerce/ui test` | `exit 0` · **749/749** (84 tệp; nền 490) | N152 §1.6 |
| `… exec vitest run --config test/vitest.qa.config.ts` (QA suite) | `exit 0` · **29/29** (2 tệp; 20 ca tích hợp mới) | N152 §1.2/§1.6 |
| `pnpm --filter @ecommerce/ui typecheck` · `pnpm -r --if-present typecheck` | `exit 0` · 0 type error | N152 §1.6 |
| `pnpm --filter @ecommerce/ui lint` · `pnpm lint` (root) | `exit 0` · 0 error · **12 warning có sẵn** (admin-web) | N152 §1.6 |
| `pnpm --filter @ecommerce/ui build-storybook` | `exit 0` | N152 §1.6 |
| `pnpm --filter @ecommerce/ui contrast` | `exit 0` · **14/14** sáng · **28/28** tối AA (WARN E2–E5 nợ cũ) | N152 §1.6 |
| `pnpm --filter @ecommerce/admin-web check:i18n` | `exit 0` · vi **78** = en **78** (0 khoá mới — nhãn qua props `D-353`) | N152 §1.6 |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | `exit 0` · **82/82** path · **0 diff** | N152 §1.6 |
| Playwright story `forms` (`specs-story/forms.spec.ts`) | `exit 0` · **95/95** (rebuild Storybook → `--update-snapshots` 95/95 → chạy lại 95/95) | N152 §1.2 |
| axe story (82 ảnh × 2 theme) | **164 lượt** · critical **0** · serious **0** (sau vá P1; moderate 292 = iframe harness) | N152 §1.3 |
| So ảnh story (pixel) | **36/32** (số của harness; 5 ảnh re-baseline sau vá P1, 77 ảnh byte-identical) | N152 §1.2 |
| `check-agent-artifact.ps1 -Kind review` (review + a11y) | `exit 0` · cả hai **ĐẠT · PASS · P1 = 0** | N152 §1.3/§1.5/§1.6 |
| `check-agent-artifact.ps1 -Kind testplan` | `exit 1` · **chỉ `D-334`** (heading `## §1.` của SRS); ORCH kiểm tay **38/38 BR** | N152 §1.6 |
| `negative-control.ps1` `NC-U46-1..4` | **4/4 đỏ → khôi phục → xanh**; `git status packages/ui/src` sạch | N152 §1.6 |
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, worktree sạch @ `84dc666`) | `exit 0` · **15/15 bước · 432,5 s** | N152 §1.6 |
| **G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (N153)** | `exit 0` · **26/26 bước · 1.134,8 s** — build 0 error · unit **2691/2691** · integration **171/171** · DB **25/25** · `test-cong-kiem` **63/63** · E2E **8/8** · visual **58 passed** · perf DataTable Windows bỏ qua đúng thiết kế (`D-360` ②/`D-335`) | ORCH N153 — log `artifacts/n153/n153-g6-run3-green.log` |

- **DoD trước push/FF:** `-DayDu` `exit 0` — **đã đạt** (G6 `N153`: **26/26 · 1.134,8 s**, log
  `artifacts/n153/n153-g6-run3-green.log`).
- **WP-46 không đổi route** ([`06`](../ui/06-form-trang-thai.md) §7.1; `apps/admin-web` chỉ có `e2e/visual/**`) ⇒ ngân sách
  bundle theo `D-361` **không xấu đi**; 5 route `DangKy` vẫn là nợ `WP-47`, `BR-29` vẫn 🟡 tới khi `DangKy` rỗng.
- **`BR-08`** p95 17,80/19,10 ms trên Windows (N147) vẫn 🟡 — không thuộc WP-46; **không** nới 16,7 ms.

## 6. Khi hỏng — ai gọi

- **`pnpm build` chạm `EPERM symlink` `.next/standalone` / host giữ DLL / cổng 3000 bị chiếm:** **người/CI** (`D-335`);
  `ops` **không** kill host/PID, **không** tắt `standalone`, **không** bỏ bước để xanh (K-03).
- **`test-cong-kiem` `Y1` đỏ vì 3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` / ca `B2` lệch mỏ neo do CRLF:**
  **chủ môi trường** tạm dời launcher rồi hoàn lại; **LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` **trong worktree đo**
  (`D-339`, tiền lệ N150–N152). **Không** xoá vĩnh viễn, **không** sửa ca kiểm.
- **`FE: ngan sach bundle trang danh sach` đỏ trên CI Linux (exit 1/2):** đọc bảng `B/KiB/KB` trong log — route vượt ngưỡng mà
  chưa `DangKy` ⇒ **`ops`** mở `D-xx` (hoặc chủ `WP-47` giảm chunk); `.next` thiếu/cũ ⇒ **người/CI** kiểm thứ tự job
  (`pnpm build` ngay trước `-DayDu`). **KHÔNG** nới `NguongByte`/`NganSachByte`, **không** xoá `DanhSach`.
- **`Web Admin: hieu nang DataTable 60fps` đỏ (exit 1):** **`qa`** đo lại + **`ds`** tối ưu `DataTable`; `ops` chỉ sửa
  khối `Buoc`/script cổng. Exit 2 = thiếu `storybook-static`/Playwright/Chromium ⇒ **người/CI** cài
  `pnpm exec playwright install --with-deps chromium`.
- **Playwright story/axe/pixel đỏ:** `qa`/`rev` xác định ảnh đổi **thật** hay hồi quy; re-baseline **chỉ** ảnh story trong
  [`06`](../ui/06-form-trang-thai.md) §7.2, kèm lý do + người duyệt; **không** nới ngưỡng `0.001`/xa ảnh.
- **`check-agent-artifact -Kind testplan` exit 1 (`D-334`):** **người** sửa regex checker; bằng chứng thay thế = kiểm tay
  [`docs/tests/UI-46-testplan.md`](../tests/UI-46-testplan.md) **38/38 BR**.
- **Hỏng lúc chạy vì thiếu gói:** chỉ xảy ra khi môi trường chưa cài sau `U46-2`; **người triển khai** chạy
  `pnpm install --frozen-lockfile` ở gốc repo (§3 bước 2). **Không** nâng `@hookform/resolvers` 7.0.9 → 7.0.10 (`D-362`).
- **`contrast` WARN E2–E5:** nợ thiết kế **có sẵn** (không mới, không chặn); chủ `ds`/`ux` trước `WP-47`.

## 7. Nợ đang mở liên quan (không tự xử trong WP-46)

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | P2 a11y theme tối: `Progress` **2.28** · drag-over **2.55** (< 3, 1.4.11) | `ds`/`ux` | Trước `WP-47`; đổi token/ảnh phải có quyết định; **không** hạ chuẩn |
| 2 | Vòng vá P1 chạm primitive `DatePicker`/`Combobox` (`WP-44`) | `rev`/`docrev` | Chấp nhận (chỉ accessible name + hit-target 24×24); cần `docDeviation` BR-35 vào tài liệu |
| 3 | Hợp đồng nhãn/prop ngoài §5.1/§6.4 (`fileLabels`, nhãn optional, `unknown`, `CascadeSelect.name`, cột trùng) | `docrev`/`ux` | Cập nhật đặc tả; `TemplateEditor.labels.insert` chết sau A-02 (K-09) |
| 4 | `D-334` checker testplan không đọc `## §1.` | người sửa cổng | ORCH kiểm tay 38/38 |
| 5 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | CI Linux fail-closed đo route/gzip; **không** tắt `standalone` |
| 6 | `D-339` `kiem-tat-ca` checkout chính đỏ `Y1` do CRLF | chủ môi trường | Worktree sạch + LF-hoá tệp baseline ⇒ 15/15 |
| 7 | `BR-08` p95 Windows · `BR-29` 5 route 260,9–265,1 KiB (`DangKy`) · First Load JS chưa xác nhận | `qa`/`WP-47`/`ops` | `D-361` giữ 204 800 B; bootstrap `linux-ci` ở lượt CI Linux đầu (`D-361` ④⑥) |
| 8 | `docLoiApi` giữ 48 caller; schema app `apps/admin-web/lib/schemas/**` chưa tồn tại | `WP-47` | `D-362`: hợp nhất adapter + tạo schema ở màn form đầu tiên |
| 9 | `#8 inventory/bill` trôi theo dữ liệu DB (`InvStockDocuments` tích luỹ) — nợ có sẵn **F-03** | `qa`/`U42-4`/`U51-4` | Đã áp mask `main table thead` + re-baseline 1 ảnh (`D-364`, đúng recipe `D-338`); CI **DB trống** vẫn có thể đỏ `#8`; **không** tắt bước so ảnh, **không** nới `0.001` |

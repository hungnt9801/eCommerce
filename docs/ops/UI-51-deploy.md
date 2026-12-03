# Triển khai UI-51 — quản trị nền UI: ESLint mức lỗi · gỡ `.nh-*` · theme tối · audit 108 lượt · bản vá CI, bước F6 OPS (03/12/2026)

> Phiên `N179`, nhánh `feat/ui-wp51-quan-tri`, chuỗi `ui-1`, WP-51 hàng `U51-4` (**F6 OPS + G6**). Quyết định liên quan:
> `D-327` ④/⑤/⑥ (chuỗi nền tảng UI, `UX` do agent, stack `04` §1) · `D-397` (giữ `.nh-card` alias ở `U51-2`, `qa` migrate
> selector ở `U51-3` rồi xoá) · `D-398` (không nâng `jsx-a11y`/`react-hooks`, giữ `warn`) · `D-399` (sửa `04` §1 theo thực tế,
> người làm ở `U51-n`) · `D-400` (native `<select>` trong `<form method="get">` được miễn trừ L3) · `D-401` (bù hình học về
> 0 pixel, không rebaseline) · `D-402` (6 ảnh drift `U51-2`: bù hình học phía app) · `D-403` (mask badge `PageTabs` ca `#8`,
> **test-only**, sinh lại **đúng 1 PNG**).
> Đặc tả: [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §18 · hướng dẫn dùng DS: [`docs/ui/README.md`](../ui/README.md) ·
> testplan: [`docs/tests/UI-51-testplan.md`](../tests/UI-51-testplan.md) · review: [`docs/reviews/UI-51-review.md`](../reviews/UI-51-review.md) ·
> a11y: [`docs/reviews/UI-51-a11y.md`](../reviews/UI-51-a11y.md) · docreview: [`docs/reviews/UI-51-docreview.md`](../reviews/UI-51-docreview.md) ·
> bản vá CI: [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) · hàng chuỗi:
> [`docs/agents/bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md) · handover nguồn số đo:
> [`docs/nhanh/handover-n178.md`](../nhanh/handover-n178.md). Nợ nền kế thừa: `D-334`, `D-335`, `D-339`, `D-344`, `D-346`,
> `D-361`, `D-385`/`D-386`, `D-396`.

## 1. Phạm vi

- **Nhánh/PR:** `feat/ui-wp51-quan-tri` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). `U51-4` **fast-forward** nhánh WP lên
  `tich-hop/ui` khi G6 `-DayDu` xanh (`git push origin feat/ui-wp51-quan-tri:tich-hop/ui`, **chỉ FF**; bị từ chối ⇒
  `PH dodang`, **không** force/merge). **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi, `D-216`). **Không** merge `main` —
  việc người (`D-358` ③).
- **Trạng thái nhánh:** đỉnh `origin/tich-hop/ui` **trước** WP-51 = **`2bc865b`** (cha của commit đầu `9723df3`); nhánh WP
  không có commit sau đỉnh tích hợp ⇒ fast-forward được.
- **12 commit** (`origin/tich-hop/ui..HEAD`, cũ→mới):
  `9723df3` (`U51-1` — README UI + `01` §18, `D-397`…`D-401`) · `076a363` (handover `N176`) · `5365784` (`U51-2` — ESLint
  L1–L5 `warn`) · `d6fc7a9` (`U51-2` — thay control thô, gỡ `.nh-*`) · `58590d7` (`U51-2` — nâng L1–L5 `error`) ·
  `eea7a1b` (handover `N177`) · `87cf117` (`U51-3` — bật theme tối, gỡ `.nh-card`, `D-402`) · `14ef20d` (ma trận
  `07-matrix.spec.ts`) · `a5d262e` (E2E 03 Radix combobox + a11y) · `59c5323` (testplan + review) · `0771098` (handover
  `N178`) · `7631962` (`U51-4` — mask badge `#8`, `D-403`, **test-only**).
- **Diff `2bc865b..HEAD`:** **53 tệp, +2 446 / −358** dòng (đo `git diff --stat origin/tich-hop/ui...HEAD` tại `N179`;
  tệp `docs/ops/UI-51-deploy.md` + `docs/ops/UI-51-ci-patch.md` là tệp **mới** của `U51-4`, **ngoài** diff trên).

  | Nhóm | Số tệp | Nội dung |
  |---|---:|---|
  | `apps/admin-web/**` | 35 | 7 `page.tsx` (inventory/pos/print/product) + 2 `layout.tsx` · 16 component (inventory, pos/terminal, notification, promotion, report, shell) · `globals.css` + `app/layout.tsx` (theme tối) · `eslint.config.mjs` + `eslint-rules/no-raw-ui.mjs` (L1–L5) · `lib/theme.ts` · `test/ui50-pos.test.ts` · `e2e/tests/{03,04}` + `e2e/visual/specs/{01-tinh,07-matrix}` + `08-inventory-bill.png` (`D-403`) |
  | `packages/ui/**` | 3 | `src/lib/theme.ts` (`DARK_THEME_ENABLED=true`) + `theme.test.ts` · `src/tokens/theme.css` |
  | `docs/**` | 14 | `ui/01` §18 + `ui/README.md` · `decisions` (`D-397`…`D-403`) · `inbox/UI-51-de-xuat-04.md` · `tests/UI-51-testplan.md` · `reviews/UI-51-{review,a11y,docreview}.md` · handover `N176`/`N177`/`N178` · `07` · `bang-phien-ui-1` · `hang-doi-xem-lai` |
  | `agents/state` | 1 | registry phiên (ORCH) |
  | **Tổng** | **53** | **+2 446 / −358** (2 tệp `docs/ops/UI-51-*.md` của `U51-4` nằm ngoài diff) |

- **Phạm vi việc:** luật ESLint L1–L5 mức **error** cho `apps/admin-web` (cấm `<button>/<input>/<select>` thô, mã màu
  hex/`rgb`/`style` màu, deep-import) · gỡ toàn bộ `.nh-*` cũ (`.nh-btn/.nh-input/.nh-table`, `.nh-card` sau khi `qa`
  migrate selector — `D-397`) · bật theme tối app-wide (`@import "@ecommerce/ui/theme.css"` + `DARK_THEME_ENABLED=true`) ·
  ma trận audit 27 route × {sáng,tối} × {vi,en} · tài liệu đóng góp UI · **bản vá CI viết dạng tài liệu** (không sửa `ci.yml`).
- **0 tệp `.cs` · 0 `.csproj` · 0 migration · 0 schema DB · 0 chạm DB.** `DbMigrator` **không có gì để áp**; **không** cần
  `pg_dump`; **không** có chủ migration nào bị chạm (`ef-migration-postgres` M2/M9 không kích hoạt).
- **0 diff `schema.d.ts` · 0 diff `package.json`/`pnpm-lock.yaml` · 0 diff `Directory.Packages.props`/`eCommerce.slnx` ·
  0 diff `.github/**`/`tools/**`.** ⇒ **0 gói mới**, **không** cần `pnpm install` cho WP-51 (§3 bước 2).
- **0 biến môi trường ứng dụng mới** (§2).
- **Phạm vi ảnh (`D-403`, test-only):** đổi **đúng 1 PNG** `08-inventory-bill.png` (che **giá trị** badge đếm
  `PageTabs`/`CountBadge` bằng mask theo ca + chuẩn hoá bề rộng badge; **không** che hàng tab, **không** đổi ngưỡng
  `0,001`, **không** bỏ ca). 26 PNG route còn lại + toàn bộ ảnh story = **0 px**. Ngoài PNG, diff visual còn spec
  `01-tinh.spec.ts` (`D-403`) + `07-matrix.spec.ts` + E2E `03-nhap-kho.spec.ts`/`04-ban-le.spec.ts` — **test-only**.

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- Theme tối là **mã**, không phải biến môi trường: cờ `DARK_THEME_ENABLED = true` trong `packages/ui/src/lib/theme.ts:17`
  và cookie `nh-theme` do người dùng/UI đặt. Không khai ở `.env`/secret store.
- `STORY_PORT` (cổng harness story, `playwright.story.config.ts`) là biến của **harness cổng**, **không** phải biến môi trường
  ứng dụng; không khai ở `.env`/secret store.
- Không `echo` biến, không token trong tham số dòng lệnh (`O1`). WP-51 **0** thay đổi `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (FF `feat/ui-wp51-quan-tri` → `tich-hop/ui` khi G6 `-DayDu` xanh): `apps/admin-web/**` + `packages/ui/**` +
   `docs/**` + registry. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — KHÔNG bắt buộc cho WP-51.** 0 diff `pnpm-lock.yaml`/`package.json` ⇒ nếu môi trường đã có
   `node_modules` khớp lockfile thì bỏ qua. Chỉ khi môi trường **chưa từng cài** ở trạng thái lockfile hiện tại thì chạy
   `pnpm install --frozen-lockfile` ở gốc repo (để pnpm không tự sửa lockfile). **Không** đổi `Dockerfile`/`docker-compose.yml`.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** `pnpm --filter @ecommerce/ui build-storybook` phải xanh — ca Playwright story/axe/pixel dùng
   `storybook-static`. WP-51 đổi `packages/ui/**` (3 tệp: theme + token) nên phải build lại trước khi so ảnh story.
5. **Cổng nhẹ:** `pwsh -File tools/kiem-tat-ca.ps1`; **trước push/FF:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6).
   Theo `D-339`, đo trên **worktree sạch ở đúng SHA**; nếu checkout CRLF làm ca tự kiểm `B2`/`Y1` đỏ, **LF-hoá riêng**
   `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (tệp dùng một lần, **không** commit) — xem §6. `-DayDu` cần
   `.next/BUILD_ID` và Host DLL đã build.
6. **Cấm:** `dotnet ef database update` (deny, `D-75`); tắt/bỏ/nới bước CI để xanh (K-03); rebaseline ảnh **ngoài** danh sách
   `01` §18.3/§18.4 + `D-403` mà không có `D-xx`; nới hạn chờ/ngưỡng so ảnh.

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-51** (53 tệp: `apps/admin-web` + `packages/ui` + `docs` + registry + 2 tệp `docs/ops` của `U51-4`) | `git revert` 12 commit **mới→cũ**: `git revert 7631962 0771098 59c5323 a5d262e 14ef20d 87cf117 eea7a1b 58590d7 d6fc7a9 5365784 076a363 9723df3`; hoặc trên nhánh WP **chưa FF**: `git checkout 2bc865b -- apps packages docs agents` rồi commit. | Đỉnh `origin/tich-hop/ui` **trước** WP-51 = **`2bc865b`**. `git revert` là đường **đầy đủ** (xoá cả tệp mới `eslint-rules/no-raw-ui.mjs`, `07-matrix.spec.ts`, `docs/ui/README.md`, testplan/review/a11y/docreview, handover `N176`…`N179`, 2 tệp `docs/ops/UI-51-*.md`); `git checkout` chỉ phục hồi tệp **đã có** ở `2bc865b`, **để lại** tệp mới. App trở về trước WP-51 (ESLint về `warn`, `.nh-*` còn, theme tối tắt). **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ commit `U51-4`** (phiên `N179`: `docs/ops/UI-51-ci-patch.md` + tệp này + 1 dòng `U51-4` ở `07` §13 + handover `N179` + registry) | `git revert <commit U51-4>` — xoá 2 tệp `docs/ops/UI-51-*.md`, dòng `U51-4` trong [`docs/nhanh/07-ke-hoach-trien-khai.md`](../nhanh/07-ke-hoach-trien-khai.md) §13, handover `N179`, cập nhật registry. | Không chạm mã/tệp cổng ⇒ `-DayDu` vẫn xanh. Nếu `07`/handover đã có dòng phiên sau, revert có thể xung đột ⇒ resolve tay, **không** xoá dòng người khác. **0** dữ liệu. `<commit U51-4>` do ORCH tạo khi đóng phiên; **chưa tồn tại** ở thời điểm viết tệp. |
| **(c) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`, 0 chạm DB; **không** cần `pg_dump`. Không revert migration (không có migration). |
| **(d) Lớp visual test-only `D-403`** (1 spec + 1 PNG + testplan) | Trước khi commit: `git checkout -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/__screenshots__/08-inventory-bill.png docs/tests/UI-51-testplan.md` (bỏ thay đổi **chưa** commit). Sau khi đã commit `7631962`: `git checkout 7631962^ -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/__screenshots__/08-inventory-bill.png docs/tests/UI-51-testplan.md` hoặc `git revert 7631962`. | **Test-only**: mask 4 badge `#8` + chuẩn hoá bề rộng badge + sinh lại **đúng 1 PNG**; **không** đổi ngưỡng/bỏ ca/mask hàng tab. Lùi **cùng nhau**: revert riêng ảnh mà giữ spec ⇒ so ảnh lệch; lùi spec mà giữ ảnh ⇒ ảnh mới mồ côi. **0** dữ liệu/0 migration. |

- **Sau khi đã FF vào `tich-hop/ui`:** **không** `git reset --hard`/`git push --force` trên nhánh dùng chung — dùng `git revert`
  (đường lùi (a)/(d)); lịch sử nhánh tích hợp là của mọi luồng `ui-1`.
- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-397`…`D-403` đã ghi; đổi chính sách ⇒ ghi
  dòng quyết định **mới**.
- **Cổng ngân sách bundle:** WP-51 **không** thêm chunk route riêng ⇒ baseline giữ nguyên; bước bundle chạy ở cổng mặc định
  (Linux fail-closed; Windows in `BỎ QUA ĐO` + `exit 0` theo `D-335`). Đường lùi: hàng (b) — `git revert` commit `U51-4`, **0** dữ liệu.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**, không bịa số. Nguồn: [`docs/nhanh/handover-n178.md`](../nhanh/handover-n178.md) §1 (baseline `N178` +
> cổng máy `U51-3`, đo tại `59c5323`) · baseline `N179` do ORCH đo khi mở phiên · testplan §3–§4 · review/a11y `N178`.
> Dòng G6 `U51-4` do **ORCH `N179`** đo trên worktree sạch `D:/Projects/Tools/eCommerce-n179` tại `7631962` (log
> `artifacts/agents/tu-dong/g6-n179/gate.log`).

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error · 9 warning** (có sẵn, ngoài phạm vi; WP-51: 0 `.cs`) — baseline `N179` 1:40 | ORCH `N179` baseline |
| `dotnet test test/eCommerce.Tests` | `exit 0` · **2691/2691** | ORCH `N179` baseline |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **162/162 · 10 tệp** | `N178` §1 |
| `pnpm --filter @ecommerce/ui test` | `exit 0` · **893/893 · 100 tệp** (theme.test 9 ca cập nhật) | `N178` §1 |
| `pnpm --filter @ecommerce/admin-web typecheck` | `exit 0` · **0 error** | `N178` §1 |
| `pnpm lint` (`pnpm -r --if-present lint`) | `exit 0` · app **0 error / 1 warning** có sẵn (`e2e/tests/08-xuat-csv.spec.ts:3`); gói UI `max-warnings=0` | `N178` §1 |
| `pnpm --filter @ecommerce/admin-web check:i18n` | `exit 0` · **vi 1 661 = en 1 661** | `N178` §1 |
| `pnpm --filter @ecommerce/ui contrast` | `exit 0` · tối **28/28** · sáng **14/14** (3 WARN E3/E4/E5 nợ thiết kế) | `N178` §1 |
| `pnpm --filter @ecommerce/ui build-storybook` | `exit 0` · build completed | `N178` §1 |
| `pnpm build` (Windows) | `exit 1` **EPERM `.next/standalone`** (`D-335`); `✓ Compiled successfully` + static xong; CI Linux xanh; **KHÔNG** sửa cấu hình | `N178` §1 |
| `pnpm gen:api` + `git diff --exit-code …schema.d.ts` | `exit 0` · **82/82 path, 0 drift** | `N178` §1 |
| `pnpm --filter @ecommerce/admin-web e2e` (8 luồng) | `exit 0` · **8/8** (58,0 s); ⑥ `06-doi-trang-thai-don` flaky có sẵn ở lần 1, lần 2 xanh | `N178` §1 |
| Visual route (`playwright.visual.config.ts`, không `--update`) | `exit 1` · **64 passed / 1 failed** — `#8 inventory/bill` DB drift (3 142 px; `425→801`); `git status …/__screenshots__/` **rỗng**; **trước** `D-403` | `N178` §1 |
| Ma trận `07-matrix.spec.ts` | `exit 0` · **27/27 route · 108/108 lượt · 0 bỏ qua · 0 critical**; en ≡ vi, dark ⊂ light ⇒ **0 P1 mới** | `N178` §1 |
| axe route `03-axe.spec.ts` (27 route) | **0 critical** (light-vi/en 8 serious · 2 moderate · 4 minor; dark 2 serious · 2 moderate · 4 minor — đều **nợ token/DataTable có sẵn**) | `N178` §1; a11y §1 |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** `D:/Projects/Tools/eCommerce-n178`) | `exit 0` · **15/15 bước** · test-cổng **63/63** · DB **25/25** · schema 0 drift · storybook OK · contrast tối **28/28**, sáng **14/14** | `N178` §1 |
| `negative-control.ps1` | **NC-UI51-1** (`data-theme` harness) và **NC-UI51-2** (`DARK_THEME_ENABLED`) đỏ→xanh (`exit 1 → 0`) | `N178` §1; testplan |
| `check-agent-artifact.ps1 -Kind review` (review + a11y) | Hai artifact **PASS · P1 = 0**; **chưa có log checker** trong handover `N178` ⇒ ORCH chạy lại nếu cần bằng chứng máy | `N178` §1 |
| `check-agent-artifact.ps1 -Kind testplan` | **Nợ `D-334`**: checker không đọc BR kiểu `- **BR-01 (…).**` ⇒ có thể đỏ dù phủ **8/8 BR**; ORCH kiểm tay | `N178` §5 nợ #8 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS · **3 088 backtick** ở baseline `N179` (3 126 sau khi thêm 2 tệp `docs/ops` này) | ORCH `N179` baseline |
| `npm --prefix tools run check:mermaid` | `exit 0` · **214 khối · 0 lỗi** | ORCH `N179` baseline |
| `node --test .claude/hooks/test/hooks.test.mjs` | `exit 0` · **49/49** | ORCH `N179` baseline |
| `D-403` — mask badge `#8` (test-only) | Trước mask: `#8` đỏ **1 525 px** (ratio 0,01; khác duy nhất chữ số 4 badge `425/0/425/0` chuẩn vs `525/1/524/0` DB dev). Đã mask `main .ui-count-badge` + `style` bề rộng `main .ui-page-tabs__count{width:2.5rem}` + sinh lại **đúng 1 PNG**; điều kiện đo: 2 lượt sạch + 1 lượt E2E xen giữa + `-DayDu` exit 0 | `D-403` ①/④; `N178` §2 |
| **G6 U51-4 (`-DayDu`) — ORCH N179** | `exit 0` · **26/26 bước · 1 202 s** trên worktree sạch `D:/Projects/Tools/eCommerce-n179` tại **`7631962`** (nhánh `gate/wp51-n179`): build **0 error** (60,9 s; mốc build **134 tệp ĐỔI**) · unit **2691/2691** (10 s) · integration **171/171** (2 s) · mermaid **214/0** · typecheck **0** · admin test **162** (24,3 s) · lint **0 error / 1 warning** có sẵn (15 s) · contrast tối **28/28** (sáng 3 WARN E2/E3/E4: 4,43/3,68/3,68 — nợ thiết kế) · storybook **exit 0** (13,9 s) · i18n **1 661 = 1 661** · bundle **BỎ QUA ĐO** (Windows, `D-335`) · gen:api **0 drift** · DB **25/25** · test-cổng **63/63** (148,2 s) · E2E **8/8** (54,7 s) · visual **92 passed** (6,8 m; **0 failed**, `#8` xanh sau `D-403`; 27/27 ảnh chuẩn + 27 axe) | log `artifacts/agents/tu-dong/g6-n179/gate.log`; ORCH `N179` |

- **Ghi chú đo cổng:** bản nhẹ trên **cây chính** có thể hỏng `Y1` vì **2 launcher gitignored** (`tools/ecommerce-start.ps1`,
  `tools/ecommerce-run-chung.ps1`, chỉ-Windows) — đúng `D-339`; đo lại trên **worktree sạch ngoài repo** sau
  `pnpm install --frozen-lockfile` + `npm --prefix tools install` + `dotnet build` + `pnpm gen:api` một lần.
- **Lượt 1 G6 `N179` (log `gate-run1.log`):** đỏ **bước 15** vì `tools/ngan-sach-bundle-baseline.ps1` checkout **CRLF**
  (môi trường worktree, `D-339`); đã **LF-hoá trong worktree, không commit** rồi chạy lại ⇒ lượt 2 (**`gate.log`**)
  **26/26 · 1 202 s**. Không sửa ca kiểm, không nới bước.
- **Trung thực:** `pnpm build` vẫn `exit 1` cục bộ trên Windows do `EPERM .next/standalone` (`D-335`; compile + static xong);
  visual `#8` từng đỏ do **dữ liệu** (DB drift), đã xử lý **test-only** bằng `D-403` — G6 `N179` xác nhận visual **92 passed ·
  0 failed**. Đây **không** phải hồi quy mã; không đổi ngưỡng/không bỏ ca.
- **DoD trước push/FF:** G6 `-DayDu` `exit 0` — **đã đạt** (lượt 2 `N179`: **26/26 · 1 202 s**, log
  `artifacts/agents/tu-dong/g6-n179/gate.log`, worktree `7631962`).

## 6. Khi hỏng — ai gọi

- **`pnpm build` chạm `EPERM symlink` `.next/standalone` / host giữ DLL / cổng 3000 bị chiếm:** **người/CI** (`D-335`); `ops`
  **không** kill host/PID, **không** tắt `standalone`, **không** bỏ bước để xanh (K-03). Trên CI Linux bước này fail-closed bình thường.
- **`kiem-tat-ca` `Y1` đỏ vì launcher gitignored (`tools/ecommerce-start.ps1`, `tools/ecommerce-run-chung.ps1`):** **chủ môi
  trường** đo trên **worktree sạch** (`D-339`); **không** xoá vĩnh viễn launcher, **không** sửa ca kiểm.
- **Playwright visual đỏ, ảnh lệch ngoài danh sách `D-403`/`01` §18.3–§18.4:** `qa`/`rev` xác định ảnh đổi **thật** hay hồi quy
  rồi mới re-baseline; **chỉ** ảnh `08-inventory-bill.png` được phép sinh lại (theo `D-403`). Nếu ảnh trôi do DB/fixture ⇒
  recipe mask **hẹp** `D-385`/`D-386`, ghi bằng chứng, **không** reset DB trong phiên, **không** rebaseline ẩn.
- **Ảnh `#18 settings/staff` / `#27 notifications/queue` / `#8` đỏ (DB drift):** đã xử lý **test-only** bằng `D-396`/`D-403`;
  gốc rễ vẫn chờ DB tất định (`D-361`/`D-370`); **không** update ẩn, **không** tính là hồi quy WP-51.
- **`check-agent-artifact.ps1 -Kind testplan` `exit 1`:** **chỉ vì `D-334`**; bằng chứng thay thế = ORCH kiểm tay
  [`docs/tests/UI-51-testplan.md`](../tests/UI-51-testplan.md) **8/8 BR**; **không** sửa checker trong phiên.
- **E2E ⑥ `06-doi-trang-thai-don` flaky (badge `Chờ/Đang xác nhận` không cập nhật):** `fe`/`qa`; chạy lại để xác nhận,
  **không** bỏ ca hay tăng timeout che lỗi.
- **`-DayDu` báo thiếu `.next/BUILD_ID` / Host DLL:** **ORCH/người** build lại đúng SHA trên worktree sạch (`D-339`); không
  chế `BUILD_ID`, không dùng binary cũ.
- **Bản vá CI mới đỏ vì ảnh Linux khác Windows:** người áp xem [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) §5 #1 —
  tái sinh ảnh trên Linux (`U51-n`/CI) trước khi bật required; **không** `continue-on-error`.

## 7. Nợ đang mở liên quan (không tự xử trong WP-51)

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `U51-n` — **người**: áp bản vá CI vào `ci.yml`, sửa `04` §1 theo `D-399` (`docs/inbox/UI-51-de-xuat-04.md`), ký biên bản `D-365`…`D-403`, merge `tich-hop/ui` → `main` (`D-115` ⑤) | người | Sau `U51-4`; xem [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) |
| 2 | `D-334` checker testplan không đọc BR kiểu `- **BR-01 (…).**` | người/`ops` | `check-agent-artifact -Kind testplan` đỏ dù phủ **8/8**; ORCH kiểm tay |
| 3 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | Compile + static xong; bundle đo CI Linux fail-closed |
| 4 | `D-339` + Y1 launcher gitignored trên cây chính | `ops`/người | Đo trên worktree sạch tránh được; không xoá launcher |
| 5 | E2E ⑥ `06-doi-trang-thai-don` flaky có sẵn | `fe`/`qa` | `N169`/`N172`/`N178`; không do WP-51; không bỏ ca/tăng timeout |
| 6 | a11y P2: `color-contrast` serious ở 6 route sáng (`A-01`) + `scrollable-region-focusable` `05`/`10` (`A-02`) + `heading-order` (`A-03`) + `aria-hidden-focus` story (`A-04`) | `ds`/`ux`/`fe` | **P1 = 0**; đều **nợ token/DataTable có sẵn** (UI-41/UI-47/UI-48), không nới ngưỡng |
| 7 | rev P3 × 6 | `fe`/`qa` | Tên artifact testplan; độ bền `p-*!` phụ thuộc Tailwind important; `07-matrix` skip khi thiếu fixture (P3-3, đã chặn ở đề xuất CI); công tắc theme tắt; `ThemeDensityControls` dead code; `borderRadius` inline dư |
| 8 | `UserMenu` vẫn `themeEnabled={false}` (`D-346`) | `fe`/`U51-n`/WP-47 | Theme tối chỉ vào bằng cookie; bật công tắc sau khi người xem |
| 9 | `ThemeDensityControls.tsx` dead code **có chủ đích** (`D-346`) | `fe`/`ds` | `U51-2` đã đổi `<button>`→`Button` để qua L1 nhưng chưa gỡ |
| 10 | `D-403` mask badge `#8` (test-only) | `U51-4`/`U42-4` | Gỡ mask + chuẩn hoá khi DB tất định; xem lại trước release; **không** đổi ngưỡng/bỏ ca |
| 11 | Ảnh `#18`/`#27` (`D-396`) + `D-385`/`D-386` DB drift | người/`qa` | Test-only; gốc rễ chờ DB tất định `D-361`/`D-370`; không update ẩn |
| 12 | Diff WP-51 **53 tệp, +2 446 / −358** | ORCH | Đúng hàng WP-51 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi (`D-216`) |

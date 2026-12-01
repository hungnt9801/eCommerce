# Triển khai UI-47 — shell dùng chung + thí điểm 6 màn kho, bước F6 OPS (01/12/2026)

> Phiên `N160`, nhánh `feat/ui-wp47-thi-diem`, chuỗi `ui-1`, WP-47 hàng `U47-5` (**F6 OPS + G6**). Quyết định liên quan:
> `D-327` ④/⑤/⑥ (chuỗi nền tảng UI, UX do agent, stack `04` §1), `D-344` (token theme sáng/tối; nút chính giữ `#059669` ở
> `WP-42`, đổi sắc độ chuyển `U44-n`), `D-346` (gỡ dải công tắc khỏi Topbar; mật độ/theme vào `UserMenu` từ `WP-47`; ngôn ngữ
> **chỉ** Storybook), `D-361` (ngân sách bundle theo baseline đóng băng `NganSachByte`), `D-365` (chốt `UI-47-Q1…Q6`: **0 gói mới**
> theo `D-329`; ảnh theo `07` §7; `DropdownMenu` thêm `RadioItem`/`RadioGroup` additive), `D-366` (`inventory/bill/new` giữ
> `FormField` thay `Form`+`FormItem`; `apps/admin-web` **không** thêm `react-hook-form`), `D-367` (`ProductPicker` chuyển ruột sang
> `Combobox`; `qa` cập nhật selector E2E), `D-368`/`D-369` (E2E trùng heading "Tổng quan" ⇒ chỉ thêm `level: 1`, **test-only**),
> `D-370` (mask ca `#20 report/inventory` + sinh lại đúng 1 PNG; **test-only**).
> Nợ nền: `D-334` (checker testplan), `D-335` (`next build` EPERM Windows), `D-339` (đo cổng trên worktree sạch).
> Đặc tả: [`docs/ui/07-shell-thi-diem.md`](../ui/07-shell-thi-diem.md) (**22 BR**; §7 danh sách ảnh; §8 đánh giá thí điểm) ·
> kiến trúc: [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §15 (ranh giới shell T2/T3, hợp đồng props, luồng dữ liệu).

## 1. Phạm vi

- **Nhánh/PR:** `feat/ui-wp47-thi-diem` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). `U47-5` **fast-forward** nhánh WP lên `tich-hop/ui`
  khi G6 `-DayDu` xanh. **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi). **Không** merge `main` — việc người (`D-358` ③).
- **WP-47 THUẦN FE + test + tài liệu:** **116 tệp, +10 730 / −1 877** dòng so với đỉnh `origin/tich-hop/ui` trước WP-47 (`d944f22`);
  **25 commit** từ `d944f22` tới `e1dd4d3`.

  | Nhóm | Số tệp | Nội dung |
  |---|---:|---|
  | `apps/admin-web/**` | 65 | **32** `e2e/visual` (27 PNG baseline + spec/ảnh chuẩn; **test-only**, `D-368`/`D-369`/`D-370`) · **14** `app/[business]` (layout + 6 màn kho + các trang dùng shell) · **7** `components/inventory` · **1** `components/report` · **4** `components/shell` · **2** `e2e/tests` (`D-367`) · **1** `e2e/support` (`D-368`) · `lib/auth-actions.ts` · `messages/{vi,en}.json` · `test/ui47-shell.test.ts` |
  | `packages/ui/**` | 32 | **28** `src/patterns` (8 thành phần shell §15.1 + colocate `.css`/`.stories.tsx`/`.test.tsx`) · **3** `src/primitives` (`DropdownMenu` thêm `RadioItem`/`RadioGroup` — additive, `D-365`) · `src/index.ts` |
  | `docs/**` | 18 | đặc tả `07` (§3.9, §4.6, §7.1/§7.4, §8; `D-370` BR-12), `01` §15, DOCREV/a11y/review, testplan `UI-47-testplan.md`, handover `N154`–`N159`, `D-370`, tệp này, registry |
  | `agents/state/**` | 1 | registry phiên (ORCH) |

- **`D-370` (test/tài liệu, 0 sản phẩm):** 1 dòng spec mask ca `#20` (`apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`) + sinh lại
  **1** PNG (`apps/admin-web/e2e/visual/__screenshots__/20-report-inventory.png`) + testplan + 1 dòng `07` BR-12 — **test-only**,
  0 đổi mã sản phẩm.

- **0 tệp `.cs` · 0 migration · 0 schema DB · 0 chạm DB.** `DbMigrator` **không có gì để áp**; **không** cần `pg_dump`; **không**
  có chủ migration nào bị chạm (`ef-migration-postgres` M2/M9 không kích hoạt).
- **0 diff `pnpm-lock.yaml` · 0 diff `package.json` (gói + app) · 0 diff `tools/**` · 0 diff `.github/workflows/**`** (kiểm
  `git diff --name-only d944f22...HEAD`). ⇒ **0 gói mới** (`D-329`/`D-365`), **không** cần `pnpm install` vì WP-47 (§3 bước 2).
- **0 biến môi trường ứng dụng mới** (§2).
- **Không đổi ngân sách bundle:** WP-47 **không** sửa `tools/ngan-sach-bundle-baseline.ps1`; 5 route 260,9–265,1 KiB vẫn `DangKy`
  (`D-361`), `BR-29` vẫn 🟡 tới khi `DangKy` rỗng.
- **Phạm vi ảnh:** shell đổi khung **26 route** `/{business}/**` + thân **6 màn kho** mục tiêu **0 px** (`07` §7.1/§7.2); **27
  baseline** visual = đúng 26 route + `en-03-dashboard` (bản `en` cùng route dashboard).

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- `STORY_PORT` (mặc định `6106`) là biến của **harness cổng story** (`apps/admin-web/e2e/visual/playwright.story.config.ts:19`),
  **không** phải biến môi trường ứng dụng; không khai ở `.env`/secret store.
- `NguongByte = 204800` (200 × 1024) là **hằng trong** `tools/ngan-sach-bundle-baseline.ps1`, **không** đọc môi trường.
- Không `echo` biến, không token trong tham số dòng lệnh (`O1`).

## 3. Thứ tự triển khai

1. **Merge FE** (FF `feat/ui-wp47-thi-diem` → `tich-hop/ui` khi G6 `-DayDu` xanh): `packages/ui/**` + `apps/admin-web/**` + `docs/**`
   + registry. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — KHÔNG bắt buộc cho WP-47.** 0 diff `pnpm-lock.yaml`/`package.json` ⇒ nếu môi trường đã có `node_modules`
   khớp lockfile thì bỏ qua. Chỉ khi môi trường **chưa từng cài** ở trạng thái lockfile hiện tại thì chạy
   `pnpm install --frozen-lockfile` ở gốc repo (để pnpm không tự sửa lockfile). **Không** đổi `Dockerfile`/`docker-compose.yml`.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** `pnpm --filter @ecommerce/ui build-storybook` phải xanh — ca Playwright story/axe/pixel dùng
   `packages/ui/storybook-static`.
5. **Cổng nhẹ:** `pwsh -File tools/kiem-tat-ca.ps1`; **trước push/FF:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6). Theo
   `D-339`, đo trên **worktree sạch ở đúng SHA**; nếu checkout CRLF làm ca tự kiểm `B2`/`Y1` đỏ, **LF-hoá riêng**
   `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (tệp dùng một lần, **không** commit) — xem §6.
6. **Cấm:** `dotnet ef database update` (deny, `D-75`); tắt/bỏ bước CI để xanh (K-03); nới `16,7 ms` (`D-360` ②) hoặc
   `204.800 B` (`D-361`) không có `D-xx`.

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-47** (65 `apps/admin-web` + 32 `packages/ui` + 18 `docs` + registry + tệp này) | `git revert` các commit `N160` (`U47-5`: `fdae2e2`, `e1dd4d3`) **và** 23 commit WP-47 (mới→cũ): `043a48d a83abc7 673ae5a a72627a bdb692b 9a0fd87 602cf64 56086e6 30ab929 2f94b5e 69fdc6b 44716e9 ae4a392 4da327c 55a9af0 a95f18c 22aef11 fb00565 e493158 ea776fd ce6c0cf 33d70f3 6027434`; hoặc trên nhánh WP **chưa FF**: `git checkout d944f22 -- packages/ui apps/admin-web docs/ui docs/reviews docs/tests docs/nhanh docs/agents agents/state` rồi commit. | Đỉnh `origin/tich-hop/ui` **trước** WP-47 = **`d944f22`**. `git revert` là đường đầy đủ (xoá cả tệp mới `docs/nhanh/handover-n154..n159`, `docs/tests/UI-47-testplan.md`, tệp này); `git checkout` chỉ phục hồi tệp đã có ở `d944f22`, để lại tệp mới. App/gói trở về trước WP-47. **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ commit `U47-5`** (phiên `N160`: tệp này + 1 dòng `07` §13 + handover `N160` + registry) | `git revert <commit U47-5>` — xoá `docs/ops/UI-47-deploy.md`, dòng `U47-5` trong [`docs/nhanh/07-ke-hoach-trien-khai.md`](../nhanh/07-ke-hoach-trien-khai.md) §13, handover `N160`, cập nhật registry. | Không chạm mã/tệp cổng ⇒ `-DayDu` vẫn xanh. Nếu `07`/handover đã có dòng phiên sau, revert có thể xung đột ⇒ resolve tay, **không** xoá dòng người khác. **0** dữ liệu. |
| **(c) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`, 0 chạm DB; **không** cần `pg_dump`. Không revert migration (không có migration). |
| **(d) Lớp visual test-only (27 ảnh baseline + spec/E2E phụ trợ)** | Ảnh: `git checkout -- apps/admin-web/e2e/visual/__screenshots__`. Riêng `#20` (`D-370`): `git checkout -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/__screenshots__/20-report-inventory.png`. Hoàn tác cả lớp: `git revert` các commit chạm `apps/admin-web/e2e/visual` + `apps/admin-web/e2e/tests` + `apps/admin-web/e2e/support` (`D-367` selector, `D-368`/`D-369` `level: 1`, mask `#8` recipe `D-364`, mask `#20` recipe `D-370`). | **Test-only**: 27 PNG baseline (26 route + `en-03-dashboard`), **0** route đổi do sản phẩm. `20-report-inventory.png` sinh lại theo `D-370` (mask `main .ui-stat-card__value` ca `#20`; 4 giá trị `StatCard` phụ thuộc DB dev) — vẫn **27 PNG**. Ảnh + spec/mask phải lùi **cùng nhau** (revert rời ảnh mà giữ mask ⇒ so ảnh lệch). **0** dữ liệu/0 migration. |

- **Sau khi đã FF vào `tich-hop/ui`:** **không** `git reset --hard`/`push --force` trên nhánh dùng chung — dùng `git revert`
  (đường lùi (a)); lịch sử nhánh tích hợp là của mọi luồng `ui-1`.
- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-344`/`D-346`/`D-361`/`D-365`/`D-366`/
  `D-367`/`D-368`/`D-369`/`D-370` đã ghi; đổi chính sách ⇒ ghi dòng quyết định **mới**.
- **Cổng ngân sách (`D-361` ⑦ — áp nguyên trạng cho UI-47):** WP-47 **không** đổi route và **không** sửa
  `tools/ngan-sach-bundle-baseline.ps1` ⇒ baseline giữ `NguongByte = 204800`, 5 route `DangKy` nguyên vẹn. Bước bundle chạy ở **cổng
  mặc định**; trên **Linux fail-closed** (`.next` thiếu/cũ ⇒ exit 2; vượt ngưỡng/`NganSachByte` ⇒ exit 1); trên **Windows** in
  `⚠️ BỎ QUA ĐO (Windows, D-335 EPERM .next/standalone)` + **exit 0**. Bước hiệu năng DataTable (`BR-08`) chỉ chạy Linux trong
  `-DayDu`. **Không** nới `16,7 ms`/`204.800 B` không có `D-xx`. Đường lùi: hàng (b) — `git revert` commit `U47-5`, **0** dữ liệu.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**. Nguồn: [`docs/nhanh/handover-n159.md`](../nhanh/handover-n159.md) §1 (U3),
> [`docs/ui/07-shell-thi-diem.md`](../ui/07-shell-thi-diem.md) §8, và G6 `N160` do ORCH chạy trên worktree sạch
> (`artifacts/n160/n160-g6-run5.log`). Không bịa số.

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error · 9 warning** (có sẵn; WP-47: 0 `.cs` ⇒ không đổi) | N159 §1.1 |
| `dotnet test test/eCommerce.Tests --no-build` | `exit 0` · **2691/2691** | N159 §1.1 |
| `pnpm --filter @ecommerce/ui test` | `exit 0` · **804/804** (shell pattern **50/50**) | N159 §1.4 |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **63/63** (60 → +3) | N159 §1.4 |
| `pnpm lint` · `pnpm typecheck` · `pnpm build` | `exit 0` (CI Linux; Windows `pnpm build` có thể EPERM `D-335`) | N159 §1.4/§1.8 |
| `pnpm --filter @ecommerce/admin-web check:i18n` | `exit 0` · vi **509** = en **509** | N159 §1.4 |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | `exit 0` · **0 drift** | N159 §1.4 |
| `pnpm --filter @ecommerce/ui contrast` | `exit 0` · **14/14** sáng · **28/28** tối AA | N159 §1.4 |
| `pwsh -File tools/e2e.ps1` (Playwright 8 luồng) | `exit 0` · **8/8** (~1,1 m) | N159 §1.4 |
| Visual route (`playwright.visual.config.ts`) | **59/59** · **27 baseline** = 26 route §7.1 + `en-03-dashboard` · thân `<main>` **0 px** | N159 §1.4 |
| axe route `label-content-name-mismatch` | serious **26 → 0** sau vá A-01 (aria-only) | N159 §1.5 |
| `check-agent-artifact.ps1 -Kind review` (review + a11y) | `exit 0` · cả hai **ĐẠT · PASS · P1 = 0** | N159 §1.5/§1.7 |
| `check-agent-artifact.ps1 -Kind testplan` | `exit 1` · **chỉ `D-334`** (SRS heading `## §1.`); ORCH kiểm tay **22/22 BR** | N159 §1.4/§1.8 |
| `negative-control.ps1` `NC-UI47-1/2` | **2/2 đỏ → khôi phục → xanh**; mã sản phẩm sạch | N159 §1.4 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | `exit 0` · PASS 430 tệp · 1 274 link · 2 675 backtick · 0 chết | N159 §1.8 |
| `node --test .claude/hooks/test/hooks.test.mjs` | `exit 0` · **49/49** | N159 §1.1 |
| `pwsh -File tools/test-cong-kiem.ps1` | `exit 0` · **63/63** | N159 §1.8 |
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, worktree sạch `a83abc7`) | `exit 0` · **15/15 bước · 536,8 s** | N159 §1.8 |
| **G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (N160)** | `exit 0` · **26/26 bước · 1.451,7 s** | ORCH — log `artifacts/n160/n160-g6-run5.log` |
| **`D-370` — rebaseline `#20` (N160)** | sinh lại **đúng 1 PNG** (`20-report-inventory.png`, 1 passed); harness sạch lượt 1 **58/59** — `#20` PASS, 1 đỏ `#7 order/manage/[id]` **flake có sẵn** 1 338 px > 1 296 do số đơn ngẫu nhiên mỗi lượt (chạy riêng `#7` 1 passed; **không** phải hồi quy `U47-5`); E2E **8/8** xen giữa; harness sạch lượt 2 **59/59** (DB đã đổi); G6 cuối **59/59** | ORCH `N160` — log `artifacts/n160/…` |

- **G6 `N160` chi tiết:** build 0 error/9 warning · unit **2691/2691** · integration **171/171** · mermaid **214/0** · doc-gate XANH ·
  FE typecheck 0 + Vitest **63/63** · lint 0e/12w · contrast **14/14 + 28/28** · Storybook OK · i18n **509=509** · bundle **BỎ QUA**
  (Windows, `D-335`) · gen:api **0 drift** · DB **25/25** · test-cổng **63/63** · E2E HTML + Playwright **8/8** (79,4 s) · so ảnh
  **59/59** (4,0 phút).

- **DoD trước push/FF:** G6 `-DayDu` `exit 0` — **đã đạt** (G6 `N160`: **26/26 · 1.451,7 s**, log
  `artifacts/n160/n160-g6-run5.log`).
- **WP-47 đổi khung 26 route nhưng không thêm chunk riêng cho route** ⇒ ngân sách bundle theo `D-361` không xấu đi; 5 route `DangKy`
  vẫn là nợ `WP-47`, `BR-29` vẫn 🟡 tới khi `DangKy` rỗng.
- **`BR-08`** p95 Windows (cổng hiệu năng DataTable) vẫn 🟡 — đo Linux trong `-DayDu`; **không** nới `16,7 ms`.

## 6. Khi hỏng — ai gọi

- **`pnpm build` chạm `EPERM symlink` `.next/standalone` / host giữ DLL / cổng 3000 bị chiếm:** **người/CI** (`D-335`); `ops`
  **không** kill host/PID, **không** tắt `standalone`, **không** bỏ bước để xanh (K-03).
- **`test-cong-kiem` `Y1` đỏ vì 3 launcher gitignored, hoặc ca `B2` lệch mỏ neo do CRLF:** **chủ môi trường** tạm dời launcher rồi
  hoàn lại; **LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` **trong worktree đo** (`D-339`, tiền lệ N150–N152). **Không** xoá vĩnh
  viễn, **không** sửa ca kiểm.
- **`contrast` WARN / P2 a11y còn nợ (color-contrast, scrollable-region-focusable, `label`, `BusinessSwitcher --multi`):**
  nợ **có sẵn có chủ** — gọi `ds`/`ux` (a11y Radix `--multi` thuộc `ds`/`rev`); **không** hạ chuẩn; đổi token phải có `D-xx` + đo ảnh.
- **Playwright visual / axe / story đỏ:** `qa`/`rev` xác định ảnh đổi **thật** hay hồi quy; re-baseline **chỉ** ảnh trong
  [`07`](../ui/07-shell-thi-diem.md) §7, kèm lý do + người duyệt; **không** nới ngưỡng `0.001`/xa ảnh.
- **`#7 order/manage/[id]` đỏ flake (số đơn ngẫu nhiên mỗi lượt):** `qa` đo lại / `rev` xác định flake hay hồi quy; **không** nới
  ngưỡng, **không** mask không có `D-xx`; nợ dữ liệu nền F-03 chủ `U42-4`/`U51-4`.
- **`check-agent-artifact -Kind testplan` exit 1 (`D-334`):** **người** sửa regex checker; bằng chứng thay thế = kiểm tay
  [`docs/tests/UI-47-testplan.md`](../tests/UI-47-testplan.md) **22/22 BR**.
- **`BR-29` (ngân sách bundle) / `BR-08` (p95 DataTable) đỏ:** `qa`/chủ `WP-47`/`ops` — route vượt ngưỡng chưa `DangKy` ⇒ **`ops`**
  mở `D-xx` (hoặc chủ `WP-47` giảm chunk); `.next` thiếu/cũ ⇒ **người/CI** kiểm thứ tự job (`pnpm build` ngay trước `-DayDu`).
  **KHÔNG** nới `NguongByte`/`NganSachByte`/`16,7 ms`, không xoá `DangKy`.
- **Hỏng lúc chạy vì thiếu gói:** WP-47 **0 gói mới** nên chỉ xảy ra khi môi trường chưa cài đúng lockfile hiện tại; **người triển
  khai** chạy `pnpm install --frozen-lockfile` ở gốc repo (§3 bước 2).

## 7. Nợ đang mở liên quan (không tự xử trong WP-47)

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | P2 a11y color-contrast **24 viol/946 node** (`inventory/bill`, `product/inventory`) | `ds`/`ux` | Nợ token UI-41; không hạ chuẩn; đổi token phải có `D-xx` + đo ảnh |
| 2 | P2 a11y scrollable-region-focusable **2** (DataTable) | `ds` | Nợ có sẵn |
| 3 | P2 a11y critical `label` **110 node** (`settings/staff`, `pos/bill`) | `fe`/`WP-48` | **Ngoài 6 màn** thí điểm; nợ UI-41 |
| 4 | P2 a11y `aria-hidden-focus` `BusinessSwitcher --multi` **1 serious/theme** | `ds`/`rev` | Nợ Radix UI-44 A-09; 1 DN chưa dùng ⇒ không phải hồi quy WP-47 |
| 5 | Drawer <1024 (Q4) **chưa dựng** | `ux`/`decider` | 768 px không tràn; BR-17 là "đề xuất"; chốt trước `WP-48` |
| 6 | `D-334` checker testplan không đọc `## §1.` | người sửa cổng | ORCH kiểm tay 22/22 |
| 7 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | CI Linux fail-closed đo route/gzip; **không** tắt `standalone` |
| 8 | `D-339` `kiem-tat-ca` checkout chính đỏ `Y1` do CRLF | chủ môi trường | Worktree sạch + LF-hoá tệp baseline ⇒ 15/15 |
| 9 | `BR-29` 5 route 260,9–265,1 KiB (`DangKy`, `D-361`) · `BR-08` p95 Windows | `qa`/`WP-47`/`ops` | `D-361` giữ 204 800 B; bootstrap `linux-ci` ở lượt CI Linux đầu |
| 10 | `docLoiApi` giữ **48 caller**; schema app `apps/admin-web/lib/schemas/**` **chưa tồn tại** | `WP-47` | `D-362`: hợp nhất adapter + tạo schema ở màn form đầu tiên |
| 11 | `bill/new` nhánh lỗi tải kho **chưa phủ E2E** | `qa` | P3; lượt sau, không hạ kiểm |
| 12 | `#8 inventory/bill` trôi theo dữ liệu DB (`InvStockDocuments` tích luỹ) — nợ có sẵn **F-03** | `qa`/`U42-4`/`U51-4` | Đã áp mask `main table thead` + recipe `D-364`; CI **DB trống** vẫn có thể đỏ `#8`; **không** tắt bước so ảnh, **không** nới `0.001` |
| 13 | `OAUTH_CLIENT_SECRET` fallback hard-code `apps/admin-web/lib/config.ts` (server-only) | `ops` | Có sẵn **ngoài diff** WP-47; ghi nhận, không sửa trong WP này |
| 14 | Diff WP-47 **116 tệp, +10 730 / −1 877** > K-04 | ORCH | Đúng hàng WP-47 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi |
| 15 | `D-370`/F-03: 4 giá trị `StatCard` `report/inventory` phụ thuộc DB dev (mask `main .ui-stat-card__value` ca `#20` đã che) | `U42-4`/`U51-4` | Fix bền = DB tất định; khi đó **gỡ mask + re-baseline `#20`**; **không** reset DB trong phiên, không nới `0.001` |

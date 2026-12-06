# Triển khai UI-50 — POS bán lẻ · danh sách hoá đơn · trả hàng + mẫu `Templates/POS`, bước F6 OPS (03/12/2026)

> Phiên `N175`, nhánh `feat/ui-wp50-pos`, chuỗi `ui-1`, WP-50 hàng `U50-5` (**F6 OPS + G6**). Quyết định liên quan:
> `D-327` ④/⑤/⑥ (chuỗi nền tảng UI, `UX` do agent, stack `04` §1) · `D-387` (3 chế độ quét `scan`/`search`/`quantity`,
> tên/ngữ nghĩa Nhanh chưa đo ⇒ nợ khảo sát) · `D-388` (giữ shell `WP-47`, POS lấp đầy `main`; bỏ shell cần WP riêng + `D-xx`)
> · `D-389` (`Tabs` hoá đơn **38** comfortable / **34** compact; ảnh `12-pos-bill.png` rebaseline **đúng 1 lần**) ·
> `D-390` (**2 prop additive** `rowProps` + `showRowNumber` vào `EditableGrid`, mặc định y hệt) · `D-391` (`Ctrl+Enter` = Lưu,
> `Ctrl+Shift+Enter` = Lưu + in) · `D-392` (form GET mỏng thay `FilterBar`; `TabsContent` `forceMount`+`hidden`; `PosBillListTable`
> cùng tệp `VoidBillButton.tsx`; khoá i18n ngoài bảng §5.1; nhãn ô `tfoot`) · `D-393` (đồng bộ `10-pos` §7.1 dòng ảnh `13` + câu
> BR-15 theo `D-392`) · `D-394` (ngưỡng BR-02 `≤ 160` dòng cho mốc `U50-4`, đo **149**; vá 5 literal Việt bằng `next-intl`) ·
> `D-395` (`AppShell.fillViewport?: boolean` additive, default `false`, chỉ bật `/{business}/pos/bill`).
> Đặc tả: [`docs/ui/10-pos.md`](../ui/10-pos.md) (**24 BR**; §7 danh sách ảnh) · testplan:
> [`docs/tests/UI-50-testplan.md`](../tests/UI-50-testplan.md) · review: [`docs/reviews/UI-50-review.md`](../reviews/UI-50-review.md) ·
> a11y: [`docs/reviews/UI-50-a11y.md`](../reviews/UI-50-a11y.md) · docreview: [`docs/reviews/UI-50-docreview.md`](../reviews/UI-50-docreview.md) ·
> hàng chuỗi: [`docs/agents/bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md) · handover nguồn số đo:
> [`docs/nhanh/handover-n174.md`](../nhanh/handover-n174.md). Nợ nền kế thừa: `D-334`, `D-335`, `D-339`, `D-344`,
> `D-361`/`D-370`, `D-385`/`D-386`.

## 1. Phạm vi

- **Nhánh/PR:** `feat/ui-wp50-pos` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). `U50-5` **fast-forward** nhánh WP lên
  `tich-hop/ui` khi G6 `-DayDu` xanh (`git push origin feat/ui-wp50-pos:tich-hop/ui`, **chỉ FF**; bị từ chối ⇒ `PH dodang`,
  **không** force/merge). **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi). **Không** merge `main` — việc người (`D-358` ③).
- **Trạng thái nhánh:** đỉnh `origin/tich-hop/ui` **trước** WP-50 = **`7bc0182`**;
  `git merge-base --is-ancestor origin/tich-hop/ui HEAD` = **0** ⇒ fast-forward được, nhánh WP **không có commit sau** đỉnh tích hợp.
- **17 commit** (`7bc0182..HEAD`, cũ→mới): `2a1781e` (`U50-1` đặc tả `10-pos` + `01` §17) · `9f1b52f` (`U50-2` tách
  `PosTerminal` 7 khối) · `c427750` · `63bbd75` · `7f35d0e` · `59e8cf0` · `4b0f4af` · `6afb430` · `ac069ed` (7 commit `U50-3`) ·
  `12f5c49` (handover `N173` + `D-392`) · `371cef3` · `2e9e842` · `17a50a8` · `2e63ec8` · `fa812ac` · `9391a9a`
  (6 commit `U50-4` + `D-393`…`D-395`) · `0e81d4b` (`U50-5`/`N175` — `D-396` chuẩn hoá ảnh `#18`/`#27`, **test-only**).
- **Diff `7bc0182..HEAD`:** **55 tệp, +7 159 / −1 508** dòng.

  | Nhóm | Số tệp | Nội dung |
  |---|---:|---|
  | `apps/admin-web/**` | 31 | 3 route POS (`pos/bill`, `pos/bill/list`, `pos/return`) + 7 tệp `components/pos/terminal/*` + `VoidBillButton`/`ReturnForm` + `test/ui50-pos.test.ts` (**41 ca**) + `messages/{vi,en}.json` + `e2e/visual/**` + `e2e/tests/{04,07}` + `D-396` (`specs/01-tinh.spec.ts` + 2 PNG `#18`/`#27`) (**test-only**) |
  | `packages/ui/**` | 9 | `Templates/POS` (story + test) · `AppShell.fillViewport` (`D-395`) · `EditableGrid` 2 prop (`D-390`) + test/story |
  | `docs/**` | 14 | đặc tả `10-pos` + `01` §17 · testplan · review · a11y · docreview · handover `N173`/`N174` · `decisions` · `07` · `bang-phien-ui-1` |
  | `agents/state` | 1 | registry phiên (ORCH) |
  | **Tổng** | **55** | **+7 159 / −1 508** (tệp `docs/ops/UI-50-deploy.md` này là tệp **mới** của `U50-5`, ngoài diff trên) |

- **Phạm vi màn:** **3 route** POS — bán lẻ `/{business}/pos/bill` · danh sách hoá đơn `/{business}/pos/bill/list` · trả hàng
  `/{business}/pos/return`; **3 component nghiệp vụ** (`PosTerminal` đã tách 7 tệp, `VoidBillButton`, `ReturnForm`); mẫu trang
  `Templates/POS` trong `packages/ui`; `AppShell.fillViewport` additive (`D-395`).
- **0 tệp `.cs` · 0 `.csproj` · 0 migration · 0 schema DB · 0 chạm DB.** `DbMigrator` **không có gì để áp**; **không** cần
  `pg_dump`; **không** có chủ migration nào bị chạm (`ef-migration-postgres` M2/M9 không kích hoạt).
- **0 diff `schema.d.ts` · 0 diff `package.json`/`pnpm-lock.yaml` · 0 diff `Directory.Packages.props`/`eCommerce.slnx` ·
  0 diff `.github/**`/`tools/**`.** ⇒ **0 gói mới**, **không** cần `pnpm install` cho WP-50 (§3 bước 2).
- **0 biến môi trường ứng dụng mới** (§2).
- **Phạm vi ảnh (`10-pos` §7, test-only):** đổi đúng **3 PNG route** `12-pos-bill.png`, `13-pos-bill-list.png`,
  `14-pos-return.png`; **4 PNG story mới** `story-pat-templates-pos-{default,loading,empty,error}.png`; **24 ảnh route còn lại
  của bộ 27 = 0 px**; **ảnh story cũ = 0 px**. Riêng `D-396` (test-only) sinh lại đúng **2 PNG** `18-settings-staff.png`,
  `27-notifications-queue.png` (chuẩn hoá hình học vùng dữ liệu, ngoài phạm vi route POS); sau đó `12/13/14` + 24 ảnh route còn
  lại + story đều **0 px** so baseline. Ngoài PNG, diff visual còn spec `specs/06-pos-do-luong.spec.ts` +
  `specs-story/patterns.spec.ts` + E2E `04-ban-le.spec.ts`/`07-ket-ca.spec.ts` + `specs/01-tinh.spec.ts` (`D-396`) — **test-only**.

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- `STORY_PORT` (cổng harness cổng story, `apps/admin-web/e2e/visual/playwright.story.config.ts`) là biến của **harness cổng**,
  **không** phải biến môi trường ứng dụng; không khai ở `.env`/secret store.
- Không `echo` biến, không token trong tham số dòng lệnh (`O1`). WP-50 **0** thay đổi `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (FF `feat/ui-wp50-pos` → `tich-hop/ui` khi G6 `-DayDu` xanh): `apps/admin-web/**` + `packages/ui/**` +
   `docs/**` + registry. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — KHÔNG bắt buộc cho WP-50.** 0 diff `pnpm-lock.yaml`/`package.json` ⇒ nếu môi trường đã có `node_modules`
   khớp lockfile thì bỏ qua. Chỉ khi môi trường **chưa từng cài** ở trạng thái lockfile hiện tại thì chạy
   `pnpm install --frozen-lockfile` ở gốc repo (để pnpm không tự sửa lockfile). **Không** đổi `Dockerfile`/`docker-compose.yml`.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** `pnpm --filter @ecommerce/ui build-storybook` phải xanh — ca Playwright story/axe/pixel dùng
   `packages/ui/storybook-static`. WP-50 đổi `packages/ui/**` (9 tệp) và thêm **4 baseline story** mới (§1).
5. **Cổng nhẹ:** `pwsh -File tools/kiem-tat-ca.ps1`; **trước push/FF:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6). Theo
   `D-339`, đo trên **worktree sạch ở đúng SHA**; nếu checkout CRLF làm ca tự kiểm `B2`/`Y1` đỏ, **LF-hoá riêng**
   `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (tệp dùng một lần, **không** commit) — xem §6. `-DayDu` cần
   `.next/BUILD_ID` và Host DLL đã build (handover `N174` ghi `BUILD_ID I6cYW71EcrPWmPRAHF4ck`; lượt đo `U50-5` dùng
   `BUILD_ID YngJuqrUt0K2RhzHgZpRT` trên worktree `n175`).
6. **Cấm:** `dotnet ef database update` (deny, `D-75`); tắt/bỏ/nới bước CI để xanh (K-03); rebaseline ảnh **ngoài** danh sách
   `10-pos` §7 không có `D-xx`; nới hạn chờ/ngưỡng so ảnh.

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-50** (55 tệp: `apps/admin-web` + `packages/ui` + `docs` + registry + tệp này) | `git revert` 17 commit **mới→cũ**: `git revert 0e81d4b 9391a9a fa812ac 2e63ec8 17a50a8 2e9e842 371cef3 12f5c49 ac069ed 6afb430 4b0f4af 59e8cf0 7f35d0e 63bbd75 c427750 9f1b52f 2a1781e`; hoặc trên nhánh WP **chưa FF**: `git checkout 7bc0182 -- apps/admin-web packages/ui docs agents/state` rồi commit. | Đỉnh `origin/tich-hop/ui` **trước** WP-50 = **`7bc0182`**. `git revert` là đường **đầy đủ** (xoá cả tệp mới `test/ui50-pos.test.ts`, `docs/tests/UI-50-testplan.md`, `docs/reviews/UI-50-*.md`, `docs/ops/UI-50-deploy.md`, 4 PNG story mới + 2 PNG `D-396`); `git checkout` chỉ phục hồi tệp **đã có** ở `7bc0182`, **để lại** tệp mới. App trở về trước WP-50. **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ commit `U50-5`** (phiên `N175`: tệp này + 1 dòng `U50-5` ở `07` §13 + handover `N175` + registry) | `git revert <commit U50-5>` — xoá `docs/ops/UI-50-deploy.md`, dòng `U50-5` trong [`docs/nhanh/07-ke-hoach-trien-khai.md`](../nhanh/07-ke-hoach-trien-khai.md) §13, handover `N175`, cập nhật registry. | Không chạm mã/tệp cổng ⇒ `-DayDu` vẫn xanh. Nếu `07`/handover đã có dòng phiên sau, revert có thể xung đột ⇒ resolve tay, **không** xoá dòng người khác. **0** dữ liệu. `<commit U50-5>` do ORCH tạo khi đóng phiên; **chưa tồn tại** ở thời điểm viết tệp. |
| **(c) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`, 0 chạm DB; **không** cần `pg_dump`. Không revert migration (không có migration). |
| **(d) Lớp visual test-only** (3 PNG route + 4 PNG story + spec/measure + E2E 04/07 + 2 PNG `D-396`) | `git checkout 7bc0182 -- apps/admin-web/e2e/visual apps/admin-web/e2e/tests`; riêng `D-396`: `git checkout -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/__screenshots__/18-settings-staff.png apps/admin-web/e2e/visual/__screenshots__/27-notifications-queue.png` | **Test-only**: 3 PNG route `12/13/14` + 4 PNG story `story-pat-templates-pos-*` + `specs/06-pos-do-luong.spec.ts` + `specs-story/patterns.spec.ts` + E2E `04-ban-le.spec.ts`/`07-ket-ca.spec.ts` (selector ngữ nghĩa theo D5-QA) + `D-396` (`specs/01-tinh.spec.ts` + 2 PNG `#18`/`#27`). Lùi **cùng nhau**: revert riêng ảnh mà giữ spec ⇒ so ảnh lệch; lùi spec mà giữ ảnh ⇒ ảnh mới mồ côi. **0** dữ liệu/0 migration. |

- **Sau khi đã FF vào `tich-hop/ui`:** **không** `git reset --hard`/`git push --force` trên nhánh dùng chung — dùng `git revert`
  (đường lùi (a)); lịch sử nhánh tích hợp là của mọi luồng `ui-1`.
- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-387`…`D-395` đã ghi; đổi chính sách
  ⇒ ghi dòng quyết định **mới**.
- **Cổng ngân sách bundle:** WP-50 **không** thêm chunk route riêng ⇒ baseline giữ nguyên; bước bundle chạy ở cổng mặc định
  (Linux fail-closed; Windows in `BỎ QUA ĐO` + `exit 0` theo `D-335`). Đường lùi: hàng (b) — `git revert` commit `U50-5`, **0** dữ liệu.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**, không bịa số. Nguồn: [`docs/nhanh/handover-n174.md`](../nhanh/handover-n174.md) §1 (baseline `N174`
> + cổng máy đóng phiên, đo tại `9391a9a`) · testplan §3–§4 · review/a11y `N174`. Dòng G6 `U50-5` do **ORCH `N175`** đo trên
> worktree sạch `D:/Projects/Tools/eCommerce-n175` tại **`0e81d4b`** (log `artifacts/agents/tu-dong/g6-n175-run3.log`).

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error · 9 warning** (có sẵn, ngoài phạm vi; WP-50: 0 `.cs`) | N174 baseline |
| `dotnet test test/eCommerce.Tests` | `exit 0` · **2691 passed** | N174 baseline |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **162/162 · 10 tệp** (baseline 121/9 ⇒ **+41 ca**, gồm 41 ca `ui50-pos.test.ts`) | N174 §1 |
| `pnpm --filter @ecommerce/ui test` | `exit 0` · **893/893 · 100 tệp** (baseline 869/99 ⇒ **+24**) | N174 §1 |
| `pnpm typecheck` (admin-web) | `exit 0` · **0 error** | N174 §1 |
| `pnpm exec eslint .` (admin-web) | `exit 0` · **0 error / 9 460 warning** (có sẵn) | N174 §1 |
| `pnpm check:i18n` | `exit 0` · **vi 1 661 = en 1 661** · 6 namespace | N174 §1 |
| `pnpm --filter @ecommerce/ui contrast` | `exit 0` · sáng **14/14** · tối **28/28** (WARN E5 `--danger` 3,76 có sẵn) | N174 §1 |
| `pnpm --filter @ecommerce/ui build-storybook` | `exit 0` · build completed | N174 §1 |
| `pnpm build` (Windows) | `exit 1` **EPERM `.next/standalone`** (`D-335`); `✓ Compiled successfully` + static **4/4** xong; CI Linux xanh; **KHÔNG** sửa cấu hình | N174 §1 |
| Visual route (`playwright.visual.config.ts`) | Trước `D-396`: `exit 1` · **63 passed / 2 failed** — `12/13/14` xanh (không rebaseline vòng 3); 2 đỏ `#18`/`#27` do **DB drift ngoài UI-50**. Sau `D-396` (G6 lượt 3): **65 passed** | N174 §1; log `g6-n175-run3.log` |
| Story visual `-g "templates-pos"` | `exit 0` · **8 passed** (4 ảnh + 4 axe), 0 ảnh đổi | N174 §1 |
| axe route `12/13/14` | **0 critical · 0 serious · 0 moderate · 0 minor** (`viol: []`); story POS 8 lượt (4 × sáng/tối) **0/0/0/0** | N174 §1; a11y §1 |
| `tools/e2e.ps1` (Playwright 8 luồng) | **7 passed / 1 failed** — xanh ①②③④⑤⑦⑧; ⑥ `06-doi-trang-thai-don` **flaky có sẵn** (`N169`/`N172`). G6 lượt 3 chạy lại: **8/8** (53,1 s) | N174 §1; log `g6-n175-run3.log` |
| BR-10 đo hiệu năng | p95 **14,7 ms** (< 100 ms; min 8,1 · median 14,1 · max 15,4; 0 gọi mạng, 20 lượt warm). a11y/review ghi 14,9 ms — lượt đo khác, cùng kết luận | N174 §1 |
| BR-11 / BR-22 | `1280×800` `scrollHeight = clientHeight = 800` (không cuộn) · `1024` một cột (`728px`), rail dưới, không Drawer | N174 §1 |
| `negative-control.ps1` | `exit 0` · **5/5 đỏ → khôi phục → xanh** (`NC-UI50-1..3`, `NC-4`, `NC-5`) | N174 §1; testplan |
| `check-agent-artifact.ps1 -Kind review` (review + a11y) | `exit 0` · cả hai **PASS · P1 = 0** | N174 §1 |
| `check-agent-artifact.ps1 -Kind testplan` | `exit 1` · **chỉ `D-334`** (regex BR sai kiểu `- **BR-01 (…).**`); ORCH kiểm tay **24/24 BR** | N174 §1; testplan §5 |
| `pwsh -File tools/kiem-tat-ca.ps1` | `exit 1` · **62/63 ĐẠT**; 1 HỎNG **Y1** có sẵn (2 launcher gitignored) | N174 §1 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS · **1 393 link · 2 977 backtick** | N174 §1 |
| `npm --prefix tools run check:mermaid` | `exit 0` · **214 khối · 0 lỗi** | N174 §1 |
| `node --test .claude/hooks/test/hooks.test.mjs` | `exit 0` · **49/49** | N174 §1 |
| `D-396` — chuẩn hoá test-only ảnh `#18`/`#27` | Lượt 1 G6: visual **63 passed / 2 failed** (`#18` 215 797 px ratio 0,17; `#27` 52 206 px ratio 0,05) → chuẩn hoá hình học vùng dữ liệu bằng `style` trong `specs/01-tinh.spec.ts` + sinh lại 2 PNG ⇒ **65 passed** (lượt 3). 2 lượt sạch + 1 lượt sau `tools/e2e.ps1` (8/8) đều **2/2 pass**; `12/13/14` + 24 ảnh còn lại + story **0 px**; không đổi ngưỡng/không bỏ ca | `D-396`; testplan; log `g6-n175-run3.log` |
| **G6 U50-5 (`-DayDu`) — ORCH N175** | `exit 0` · **26/26 bước · 1 093,4 s** trên worktree sạch `D:/Projects/Tools/eCommerce-n175` tại **`0e81d4b`**: build **0 error / 9 warning** · unit **2691** · integration **171** · mermaid **214/0** · admin test **162** · contrast **14/14 sáng + 28/28 tối** (WARN E2–E5 có sẵn) · storybook **exit 0** · i18n **1 661 = 1 661** · bundle **BỎ QUA** (Windows `D-335`) · gen:api **0 diff** · DB **25/25** · test-cổng **63/63** · E2E **8/8** (53,1 s) · visual **65 passed** (3,8 m) = 27 ảnh route (19 tĩnh `01-tinh` + 8 động `02-dong`) + 27 axe `03-axe` + 4 i18n `04-i18n` + 1 màn hẹp `05-hep` + 3 BR-17/BR-30 `06-br17-br30` + 3 đo POS `06-pos-do-luong` = 65 | log `artifacts/agents/tu-dong/g6-n175-run3.log`; ORCH N175 |

- **Ba lượt G6 `N175`:** lượt 1 (log `g6-n175.log`) đỏ bước 26 — visual **63 passed / 2 failed** (`#18`/`#27`); lượt 2
  (log `g6-n175-run2.log`) đỏ bước 25 — E2E ⑥ `06-doi-trang-thai-don` **7 passed / 1 failed** (flaky có sẵn
  `N169`/`N172`/`N174`, **không** do WP-50); lượt 3 (log `g6-n175-run3.log`) **xanh 26/26 · 1 093,4 s** sau `D-396`, E2E chạy
  lại **8/8**.

- **Ghi chú đo cổng:** bản nhẹ trên **cây chính** hỏng `Y1` vì **2 launcher gitignored** (`tools/ecommerce-start.ps1`,
  `tools/ecommerce-run-chung.ps1`, chỉ-Windows) — đúng `D-339`; đo lại trên **worktree sạch ngoài repo** (nhánh tạm để `Suy-Wp`
  đọc WP=50) sau `pnpm install --frozen-lockfile` + `npm --prefix tools install` + `dotnet build` + `pnpm gen:api` một lần.
- **Trung thực:** `pnpm build` vẫn `exit 1` cục bộ do `EPERM .next/standalone` (`D-335`; compile + static 4/4 xong), visual
  route xanh sau `D-396` (2 PNG `#18`/`#27` chuẩn hoá **test-only**). G6 `N175` chạy 3 lượt: 2 lượt đầu đỏ đúng nợ môi trường
  đã biết, lượt 3 xanh **26/26 · 1 093,4 s**; **không** tắt/nới bước nào.
- **DoD trước push/FF:** G6 `-DayDu` `exit 0` — **đã đạt** (lượt 3 `N175`: **26/26 · 1 093,4 s**, log
  `artifacts/agents/tu-dong/g6-n175-run3.log`, worktree `0e81d4b`).

## 6. Khi hỏng — ai gọi

- **`pnpm build` chạm `EPERM symlink` `.next/standalone` / host giữ DLL / cổng 3000 bị chiếm:** **người/CI** (`D-335`); `ops`
  **không** kill host/PID, **không** tắt `standalone`, **không** bỏ bước để xanh (K-03). Trên CI Linux bước này fail-closed bình thường.
- **`kiem-tat-ca` `Y1` đỏ vì launcher gitignored (`tools/ecommerce-start.ps1`, `tools/ecommerce-run-chung.ps1`):**
  **chủ môi trường** đo trên **worktree sạch** (`D-339`); **không** xoá vĩnh viễn launcher, **không** sửa ca kiểm.
- **Playwright visual đỏ, ảnh lệch ngoài danh sách `10-pos` §7:** `qa`/`rev` xác định ảnh đổi **thật** hay hồi quy rồi mới
  re-baseline; **chỉ** ảnh trong [`docs/ui/10-pos`](../ui/10-pos.md) §7.1/§7.2. Nếu ảnh trôi do DB/fixture ⇒ recipe mask **hẹp**
  `D-385`/`D-386`, ghi bằng chứng, **không** reset DB trong phiên, **không** rebaseline ẩn.
- **Ảnh `#18 settings/staff` / `#27 notifications/queue` đỏ (DB drift):** đã xử lý **test-only** bằng `D-396` (chuẩn hoá hình học
  vùng dữ liệu + sinh lại 2 PNG; 2 lượt sạch + 1 lượt sau E2E đều 2/2 pass). Gốc rễ vẫn chờ DB tất định (`D-361`/`D-370`);
  **không** update ẩn, **không** tính là hồi quy UI-50.
- **`check-agent-artifact.ps1 -Kind testplan` `exit 1`:** **chỉ vì `D-334`**; bằng chứng thay thế = ORCH kiểm tay
  `docs/tests/UI-50-testplan.md` **24/24 BR**; **không** sửa checker trong phiên.
- **E2E ⑥ `06-doi-trang-thai-don` flaky (badge `Chờ/Đang xác nhận` không cập nhật):** `fe`/`qa`; chạy lại để xác nhận,
  **không** bỏ ca hay tăng timeout che lỗi.
- **`-DayDu` báo thiếu `.next/BUILD_ID` / Host DLL:** **ORCH/người** build lại đúng SHA trên worktree sạch (`D-339`); không
  chế `BUILD_ID`, không dùng binary cũ.
- **Hỏng lúc chạy vì thiếu gói:** WP-50 **0 gói mới** nên chỉ xảy ra khi môi trường chưa cài đúng lockfile hiện tại; **người triển
  khai** chạy `pnpm install --frozen-lockfile` ở gốc repo (§3 bước 2).

## 7. Nợ đang mở liên quan (không tự xử trong WP-50)

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan không đọc BR kiểu `- **BR-01 (…).**` | người/`ops` | `check-agent-artifact -Kind testplan` đỏ dù phủ **24/24**; ORCH kiểm tay |
| 2 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | Compile + static 4/4 xong; bundle đo CI Linux fail-closed |
| 3 | `Y1` launcher gitignored trên cây chính | `ops`/người | `D-339`; đo trên worktree sạch tránh được |
| 4 | E2E ⑥ `06-doi-trang-thai-don` flaky có sẵn | `fe`/`qa` | `N169`/`N172`; không do UI-50; không bỏ ca/tăng timeout |
| 5 | Ảnh `#18`/`#27` DB drift | người | Đã xử lý **test-only** bằng `D-396`; gốc rễ còn chờ DB tất định `D-361`/`D-370`; không update ẩn |
| 6 | a11y A-05 (P2) + A-06…A-08 (P3) | `fe`/`qa`/`ds` | A-05 option lồng `button` (popover đóng nên chưa có số axe); P3 harness/story/dialog — không chặn PASS (P1=0) |
| 7 | rev P3 × 6 | `fe`/`qa` | Nhánh lỗi `pos/bill/list` do `apiGetSafe` nuốt lỗi (có trước); `from/to` không vào `qs` (có trước); selector E2E 04/07 (D5-QA, chấp nhận); thiếu câu hướng dẫn chưa-tìm ở return (có trước); `appliedCount` bỏ `from/to`; bundle chưa đo cục bộ (`D-335`) |
| 8 | `D-365`…`D-395` chờ người duyệt lô | người | Đã ở `hang-doi-xem-lai.md`; duyệt theo khuyến nghị trước release |
| 9 | Diff WP-50 **55 tệp, +7 159 / −1 508** > K-04 | ORCH | Đúng hàng WP-50 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi (`D-216`) |
| 10 | `D-396` chuẩn hoá **test-only** ảnh `#18`/`#27` | `U42-4`/`U51-4` | Che hình học vùng dữ liệu bằng `style` trong `specs/01-tinh.spec.ts` + sinh lại 2 PNG; gỡ khi DB tất định (`D-361`/`D-370`); xem lại trước release; không đổi ngưỡng/không bỏ ca |

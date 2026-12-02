# Triển khai UI-48 — chuyển đổi UI đợt 1 (Thông báo · Khuyến mại · Khách hàng · Nhân viên), bước F6 OPS (02/12/2026)

> Phiên `N165`, nhánh `feat/ui-wp48-chuyen-dot-1`, chuỗi `ui-1`, WP-48 hàng `U48-5` (**F6 OPS + G6**). Quyết định liên quan:
> `D-327` ④/⑤/⑥ (chuỗi nền tảng UI, `UX` do agent, stack `04` §1) · `D-371` (hoãn Drawer <1024 sang `WP-51`; giữ `TreeBuilder`
> đệ quy; cỡ trang 30/50/200; dùng `AlertDialog`; **0 gói mới**) · `D-372` (6 chỗ `apiGetSafe` trả sentinel `null` ⇒ `ErrorState`,
> không render bảng/form) · `D-373`/`D-374`/`D-375` (mask visual + rebaseline `09-inventory-bill-new.png` + bằng chứng thay thế `#9`,
> **test-only**). Nợ nền: `D-334` (checker testplan), `D-335` (`next build` EPERM Windows), `D-339` (đo cổng trên worktree sạch).
> Đặc tả: [`docs/ui/08-chuyen-dot-1.md`](../ui/08-chuyen-dot-1.md) (**29 BR**; §7 danh sách ảnh) · testplan:
> [`docs/tests/UI-48-testplan.md`](../tests/UI-48-testplan.md) · review: [`docs/reviews/UI-48-review.md`](../reviews/UI-48-review.md) ·
> a11y: [`docs/reviews/UI-48-a11y.md`](../reviews/UI-48-a11y.md) · hàng chuỗi: [`docs/agents/bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md).

## 1. Phạm vi

- **Nhánh/PR:** `feat/ui-wp48-chuyen-dot-1` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). `U48-5` **fast-forward** nhánh WP lên
  `tich-hop/ui` khi G6 `-DayDu` xanh (`git push origin feat/ui-wp48-chuyen-dot-1:tich-hop/ui`, **chỉ FF**; bị từ chối ⇒ `PH dodang`,
  **không** force/merge). **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi). **Không** merge `main` — việc người (`D-358` ③).
- **Trạng thái nhánh:** đỉnh `origin/tich-hop/ui` **trước** WP-48 = **`db01ce8`**; nhánh WP hơn **đúng 10 commit**, **0 commit sau**
  (fast-forward được). Diff `db01ce8..HEAD` (chưa gồm 2 commit đóng phiên `U48-5` sẽ thêm sau): **76 tệp, +8 219 / −2 823** dòng.

  | Nhóm | Số tệp | Nội dung |
  |---|---:|---|
  | `apps/admin-web/**` (ngoài `e2e/visual`) | 46 | +6 062 / −2 789 — 11 route màn (`app/[business]/**`, 20 tệp) · `components/{notification,notifications,promotion,customer,settings}` · `messages/{vi,en}.json` · `lib/**` · `test/ui48-customer-staff.test.ts` |
  | `apps/admin-web/e2e/visual/**` | 15 | +20 / −5 — **12 PNG** baseline + 2 spec (`01-tinh`, `02-dong`) + `support/fixtures.ts` (**test-only**) |
  | `docs/**` | 14 | +2 104 / −4 — đặc tả `08` · testplan · 3 review · handover `N161`–`N164` · `decisions` · `07` · `bang-phien-ui-1` · `hang-doi-xem-lai` · `inbox/UI-48-ngoai-pham-vi` |
  | `agents/state/**` | 1 | +33 / −25 — registry phiên (ORCH) |
  | **Tổng** | **76** | **+8 219 / −2 823** (tệp `docs/ops/UI-48-deploy.md` này là tệp **mới** của `U48-5`, ngoài diff trên) |

- **10 commit WP-48** (cũ→mới): `38d22ca` (`U48-1` spec `08` + `D-371`) · `d46d402` (note SHA) · `d5c626e` + `48183e9` + `1214af0`
  (`U48-2` Thông báo/Khuyến mại) · `ca12f26` + `f40e490` + `c44bb4f` (`U48-3` Khách hàng/Nhân viên + `D-372`) · `dec4045` + `0db8607`
  (`U48-4` testplan/ảnh/E2E/a11y/rev + `D-373`/`D-374`/`D-375`).
- **Phạm vi 4 màn đợt 1 = 11 route** (`08` §7.1): Thông báo ×5 (`notifications/queue`, `notifications/batches`,
  `notifications/templates`, `notifications/templates/new`, `notifications/templates/[id]`) · Khuyến mại ×3 (`promotion`,
  `promotion/new`, `promotion/[id]`) · Khách hàng ×2 (`customer/list`, `customer/[id]`) · Nhân viên ×1 (`settings/staff`).
  5 component lớn theo `08`; **0 diff `packages/ui/**`** (mọi pattern dùng lại từ `WP-47`).
- **`D-373`/`D-374`/`D-375` (test/tài liệu, 0 sản phẩm):** mask per-case `#9`/`#28`/`#24` khi trôi + sinh lại
  `24-templates.png`/`28-notifications-batches.png` trong 11 ảnh §7.1, và `09-inventory-bill-new.png` (ngoài 11 ảnh §7.1) **chỉ** để áp
  mask `Số phiếu` — **test-only**, 0 đổi mã sản phẩm route `inventory` + `packages/ui`.
- **0 tệp `.cs` · 0 `.csproj` · 0 migration · 0 schema DB · 0 chạm DB.** `DbMigrator` **không có gì để áp**; **không** cần `pg_dump`;
  **không** có chủ migration nào bị chạm (`ef-migration-postgres` M2/M9 không kích hoạt).
- **0 diff `pnpm-lock.yaml` · 0 diff `package.json` (gói + app) · 0 diff `tools/**` · 0 diff `.github/workflows/**` · 0 diff
  `packages/ui/**` · 0 diff `packages/api-client/schema.d.ts`** (kiểm `git diff --name-only db01ce8..HEAD`). ⇒ **0 gói mới**, **không**
  cần `pnpm install` vì WP-48 (§3 bước 2).
- **0 biến môi trường ứng dụng mới** (§2).
- **Phạm vi ảnh:** **12 PNG** đổi nội dung, **0 PNG mới** (`git diff --diff-filter=A` = 0). Gồm **11 ảnh** ứng 11 route SRS §7.1
  (`16`, `17`, `18`, `21`, `22`, `23`, `24`, `25`, `26`, `27`, `28`) + **1 ngoại lệ hẹp** `09-inventory-bill-new.png`
  (`inventory/bill/new`, **ngoài** 11 ảnh §7.1; `D-373`/`D-374`/`D-375`). 15 route còn lại của bộ 26 route `07` §7.1 **0 px**;
  **0 ảnh story**.

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- `STORY_PORT` (mặc định `6106`) là biến của **harness cổng story** (`apps/admin-web/e2e/visual/playwright.story.config.ts`),
  **không** phải biến môi trường ứng dụng; không khai ở `.env`/secret store.
- Không `echo` biến, không token trong tham số dòng lệnh (`O1`). WP-48 **0** thay đổi `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (FF `feat/ui-wp48-chuyen-dot-1` → `tich-hop/ui` khi G6 `-DayDu` xanh): `apps/admin-web/**` + `docs/**` + registry.
   Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — KHÔNG bắt buộc cho WP-48.** 0 diff `pnpm-lock.yaml`/`package.json` ⇒ nếu môi trường đã có `node_modules` khớp
   lockfile thì bỏ qua. Chỉ khi môi trường **chưa từng cài** ở trạng thái lockfile hiện tại thì chạy
   `pnpm install --frozen-lockfile` ở gốc repo (để pnpm không tự sửa lockfile). **Không** đổi `Dockerfile`/`docker-compose.yml`.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** `pnpm --filter @ecommerce/ui build-storybook` phải xanh — ca Playwright story/axe/pixel dùng
   `packages/ui/storybook-static`. WP-48 **0 diff `packages/ui/**`** nên **0** ảnh story đổi.
5. **Cổng nhẹ:** `pwsh -File tools/kiem-tat-ca.ps1`; **trước push/FF:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6). Theo `D-339`,
   đo trên **worktree sạch ở đúng SHA**; nếu checkout CRLF làm ca tự kiểm `B2`/`Y1` đỏ, **LF-hoá riêng**
   `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (tệp dùng một lần, **không** commit) — xem §6.
6. **Cấm:** `dotnet ef database update` (deny, `D-75`); tắt/bỏ/nới bước CI để xanh (K-03); rebaseline ảnh **ngoài** danh sách `08` §7
   không có `D-xx`; nới hạn chờ/ngưỡng so ảnh (`0.001`).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-48** (76 tệp: `apps/admin-web` + `docs` + registry + tệp này) | `git revert` 10 commit WP-48 **mới→cũ**: `git revert 0db8607 dec4045 c44bb4f f40e490 ca12f26 1214af0 48183e9 d5c626e d46d402 38d22ca`; hoặc trên nhánh WP **chưa FF**: `git checkout db01ce8 -- apps/admin-web docs/ui docs/reviews docs/tests docs/nhanh docs/agents agents/state` rồi commit. | Đỉnh `origin/tich-hop/ui` **trước** WP-48 = **`db01ce8`**. `git revert` là đường **đầy đủ** (xoá cả tệp mới `docs/tests/UI-48-testplan.md`, `docs/reviews/UI-48-*.md`, `docs/nhanh/handover-n161..n164`, `docs/inbox/UI-48-ngoai-pham-vi.md`, tệp này); `git checkout` chỉ phục hồi tệp **đã có** ở `db01ce8`, **để lại** tệp mới. App trở về trước WP-48. **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ commit `U48-5`** (phiên `N165`: tệp này + 1 dòng `07` §13 + handover `N165` + registry) | `git revert <commit U48-5>` — xoá `docs/ops/UI-48-deploy.md`, dòng `U48-5` trong [`docs/nhanh/07-ke-hoach-trien-khai.md`](../nhanh/07-ke-hoach-trien-khai.md) §13, handover `N165`, cập nhật registry. | Không chạm mã/tệp cổng ⇒ `-DayDu` vẫn xanh. Nếu `07`/handover đã có dòng phiên sau, revert có thể xung đột ⇒ resolve tay, **không** xoá dòng người khác. **0** dữ liệu. `<commit U48-5>` do ORCH tạo khi đóng phiên; chưa tồn tại ở thời điểm viết tệp. |
| **(c) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`, 0 chạm DB; **không** cần `pg_dump`. Không revert migration (không có migration). |
| **(d) Lớp visual test-only (12 PNG + spec/fixtures)** | Ảnh: `git checkout -- apps/admin-web/e2e/visual/__screenshots__`. Kèm mask/spec: `git checkout -- apps/admin-web/e2e/visual/specs/01-tinh.spec.ts apps/admin-web/e2e/visual/specs/02-dong.spec.ts apps/admin-web/e2e/visual/support/fixtures.ts`. Hoàn tác cả lớp: `git revert` các commit chạm `apps/admin-web/e2e/visual` (`D-373`/`D-374`/`D-375`). | **Test-only**: 12 PNG = 11 ảnh §7.1 + `09-inventory-bill-new.png` (ngoại lệ hẹp, mask `Số phiếu`); **0 PNG mới**. Ảnh + spec/mask phải lùi **cùng nhau** (revert rời ảnh mà giữ mask ⇒ so ảnh lệch). **0** dữ liệu/0 migration. |

- **Sau khi đã FF vào `tich-hop/ui`:** **không** `git reset --hard`/`git push --force` trên nhánh dùng chung — dùng `git revert`
  (đường lùi (a)); lịch sử nhánh tích hợp là của mọi luồng `ui-1`.
- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-371`/`D-372`/`D-373`/`D-374`/`D-375` đã ghi;
  đổi chính sách ⇒ ghi dòng quyết định **mới**.
- **Cổng ngân sách bundle:** WP-48 **không** sửa `tools/ngan-sach-bundle-baseline.ps1` và **không** thêm chunk route riêng ⇒ baseline
  giữ nguyên; bước bundle chạy ở cổng mặc định (Linux fail-closed; Windows in `⚠️ BỎ QUA ĐO` + `exit 0` theo `D-335`). Đường lùi:
  hàng (b) — `git revert` commit `U48-5`, **0** dữ liệu.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**. Nguồn: [`docs/nhanh/handover-n164.md`](../nhanh/handover-n164.md) §1.1/§1.2/§1.5 (worktree sạch tại
> `dec4045`) và G6 `N165` trên worktree sạch `D:/Projects/Tools/eCommerce-n165` tại commit `6e5ef4e` (log
> `artifacts/n165/n165-g6-run2.log`). Không bịa số.

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error · 9 warning** (có sẵn, ngoài phạm vi; WP-48: 0 `.cs`) | N164 §1.1 |
| `dotnet test test/eCommerce.Tests --no-build` | `exit 0` · **2691/2691** | N164 §1.1 |
| `dotnet test test/eCommerce.IntegrationTests` | `exit 0` · **171/171** | G6 `N165` |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **86/86** (8 tệp; 63 → +23) | N164 §1.2 |
| `pnpm lint` · `pnpm typecheck` | `exit 0` · lint **0 error / 5 warning** có sẵn · typecheck **0** | N164 §1.2 |
| `pnpm --filter @ecommerce/admin-web check:i18n` | `exit 0` · vi **1110** = en **1110** (6 namespace) | N164 §1.2 |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | `exit 0` · **0 drift** | N164 §1.5 |
| `pnpm build` (Windows) | `exit 1` **EPERM `.next/standalone`** (`D-335`; `BUILD_ID` mới `FU6FKM1_ECmhVnp8XPamV`); CI Linux xanh | N164 §1.2 |
| `pnpm --filter @ecommerce/ui contrast` | **14/14** sáng · **28/28** tối AA (trong cổng 15/15; `packages/ui` 0 đổi) | N164 §1.5 |
| `pwsh -File tools/e2e.ps1` (Playwright 8 luồng) | `exit 0` · **8/8** (3 lượt: đầu phiên + xen giữa 2 lượt ảnh) | N164 §1.2 |
| Visual route (`playwright.visual.config.ts`) | **59/59 ×2** lượt sạch; **12 PNG** đổi = 11 ảnh §7.1 + `09` (ngoại lệ); **0 ảnh story**; 15 route còn lại **0 px** | N164 §1.2/§1.5 |
| axe 27 route (sáng) | `critical 1 · serious 19 · moderate 8 · minor 5` (33); **3 route trọng tâm `16`·`17`·`18` = 0/0/0/0**; `label` **110 → 0** (BR-20 đóng); critical còn lại `12-pos-bill` (`label` 3), **ngoài phạm vi, hoãn `WP-50`** | N164 §1.2 |
| Màn hẹp (12 route) | **12/12** `scrollWidth == clientWidth` (chỉ 4 route `WP-47`; a11y P3 A-06) | N164 §1.2 |
| `negative-control.ps1` `NC-UI48-1/2` | **2/2 đỏ → khôi phục → xanh**; 0 tệp sản phẩm còn đổi | N164 §1.2 |
| `check-agent-artifact.ps1 -Kind review` (review + a11y) | `exit 0` · cả hai **PASS · P1 = 0** | N164 §1.5 |
| `check-agent-artifact.ps1 -Kind testplan` | `exit 1` · **chỉ `D-334`** (heading `## §1.`); ORCH kiểm tay **29/29 BR** | N164 §1.5 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | `exit 0` · **1313** link · **2764** backtick · 0 chết | N164 §1.5 |
| `npm --prefix tools run check:mermaid` | `exit 0` · **214** khối · 0 lỗi | N164 §1.5 |
| `node --test .claude/hooks/test/hooks.test.mjs` | `exit 0` · **49/49** | N164 §1.1 |
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, worktree sạch `dec4045`) | `exit 0` · **15/15 bước · 354,5 s** | N164 §1.5 |
| **G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (N165)** | `exit 0` · **26/26 bước · 1 029,6 s** (~17 ph 10 s) trên worktree sạch `6e5ef4e` | ORCH `N165` — log `artifacts/n165/n165-g6-run2.log` |

- **G6 `N165` chi tiết:** build 0 error/9 warning · unit **2691/2691** · integration **171/171** · mermaid **214/0** · doc-gate WP-48
  **XANH** · FE typecheck 0 + Vitest bước 7 exit 0 · lint **0 error / 5 warning** · contrast sáng PASS + tối **28/28** · Storybook OK ·
  i18n **1110=1110** · bundle **BỎ QUA** (Windows, `D-335`) · `gen:api` **schema.d.ts không đổi** · DB **25/25** · test-cổng **63/63** ·
  E2E HTML **167/167** + Playwright **8/8** (58,7 s) · so ảnh **59/59** (3,4 ph) — **27/27 ảnh chuẩn khớp, 0 ảnh ngoài danh sách dự
  kiến đổi** + 27 ca axe.
- **Trung thực 2 lượt G6:** lượt 1 (`n165-g6-run1.log`) dừng ở bước 25 vì worktree chưa có `.next/BUILD_ID`; đã chạy `pnpm build`
  (compile xong, ghi `BUILD_ID`, kết thúc EPERM `.next/standalone` đúng `D-335`) rồi chạy lại **toàn bộ** lượt 2 xanh — **không**
  tắt/nới bước nào.
- **DoD trước push/FF:** G6 `-DayDu` `exit 0` — **đã đạt** (G6 `N165`: **26/26 · 1 029,6 s**, log
  `artifacts/n165/n165-g6-run2.log`, worktree `6e5ef4e`).
- **WP-48 đổi thân 11 route nhưng không thêm chunk riêng màn** ⇒ ngân sách bundle không xấu đi; nợ `BR-29`/`BR-08` và F-02/F-03 (§7)
  không đóng trong WP này.

## 6. Khi hỏng — ai gọi

- **`pnpm build` chạm `EPERM symlink` `.next/standalone` / host giữ DLL / cổng 3000 bị chiếm:** **người/CI** (`D-335`); `ops`
  **không** kill host/PID, **không** tắt `standalone`, **không** bỏ bước để xanh (K-03). Trên CI Linux bước này fail-closed bình thường.
- **`test-cong-kiem` `Y1` đỏ vì 3 launcher gitignored, hoặc ca `B2` lệch mỏ neo do CRLF:** **chủ môi trường** tạm dời launcher rồi
  hoàn lại; **LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` **trong worktree đo** (`D-339`, tiền lệ N150–N164). **Không** xoá vĩnh
  viễn, **không** sửa ca kiểm.
- **`color-contrast` P2 ở `21-promotion` (49 node) / `24-templates` (199 node):** nợ **token có sẵn có chủ** — gọi `ds`/`ux` (nợ
  `UI-41` F-03/`UI-47` A-02); **không** hạ chuẩn; đổi token phải có `D-xx` + đo ảnh.
- **`heading-order` h1→h3 ở `26-template-detail` (`TemplateVersionEditor.tsx:209,280,350`) + `23-promotion-detail` (cần
  `nodeTargets`):** **`fe`** — P2 do WP-48; sửa `h3`→`h2`, **không** mask/ngưỡng.
- **Lỗi mức trường chưa wire `aria-describedby`/`aria-invalid` (`CareForm`/`SegmentForm`/`ScopeSelect`):** **`fe`**.
- **Playwright visual / axe / story đỏ:** `qa`/`rev` xác định ảnh đổi **thật** hay hồi quy; re-baseline **chỉ** ảnh trong
  [`docs/ui/08-chuyen-dot-1.md`](../ui/08-chuyen-dot-1.md) §7, kèm lý do + người duyệt; **không** nới ngưỡng `0.001`/xa ảnh. Riêng
  `#9` (`09-inventory-bill-new.png`) trôi **11.023 px** ở bảng "Hàng hoá" là **F-02/F-03** — chủ `U42-4`/`U51-4`, **không** reset DB
  trong phiên.
- **`check-agent-artifact -Kind testplan` exit 1 (`D-334`):** **người** sửa regex checker; bằng chứng thay thế = kiểm tay
  [`docs/tests/UI-48-testplan.md`](../tests/UI-48-testplan.md) **29/29 BR**.
- **`BR-26` axe thiếu `nodeTargets` / mới đo 4 route `WP-47`:** `qa` (P3 bằng chứng) — thêm 11 route §1.2 vào `05-hep`; **không** hạ kiểm.
- **Hỏng lúc chạy vì thiếu gói:** WP-48 **0 gói mới** nên chỉ xảy ra khi môi trường chưa cài đúng lockfile hiện tại; **người triển
  khai** chạy `pnpm install --frozen-lockfile` ở gốc repo (§3 bước 2).
- **Axe theme tối route chưa đo:** `a11y`/`qa` — app phát `light` tới `WP-51` (`D-344`); bộ token `UI-46` (14 sáng + 28 tối) còn hiệu
  lực vì `packages/ui` 0 đổi; **không** kết luận PASS tối cho 11 route.

## 7. Nợ đang mở liên quan (không tự xử trong WP-48)

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | DB/fixture chưa tất định (**F-02/F-03**): `#9` vs HEAD **11.023 px** (bảng Hàng hoá auto-layout), `#24`/`#28` mốc 200, nhóm fixture `0A-` trần ~200 lượt | `U42-4`/`U51-4` | Mask `D-373`/`D-374`/`D-375` đã che; fix bền = DB tất định; **không** reset DB trong phiên, **không** nới `0.001` |
| 2 | Trang chi tiết mẫu chỉ tìm trong **200 bản ghi đầu** (`taiMot`, `pageSize=200`, sort `Code`; DB dev 209 mẫu) | `be`/`NOT-001` | Nợ có sẵn (`origin/tich-hop/ui` y hệt); fixture `0A-` chỉ né ngưỡng, **không** phải fix gốc |
| 3 | P2 a11y `color-contrast` `21-promotion` (49 node) + `24-templates` (199 node) | `ds`/`ux` | Nợ token `UI-41` F-03/`UI-47` A-02; **không** hạ ngưỡng |
| 4 | P2 `heading-order` `26-template-detail` (h1→h3) + `23-promotion-detail` (cần `nodeTargets`) | `fe` | Hồi quy do WP-48; sửa `h3`→`h2` |
| 5 | Lỗi mức trường chưa wire `aria-describedby`/`aria-invalid` (`CareForm`/`SegmentForm`/`ScopeSelect`) | `fe` | `FormField` đã hỗ trợ |
| 6 | `D-334` checker testplan không đọc `## §1.` | người sửa cổng | ORCH kiểm tay **29/29** |
| 7 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | CI Linux fail-closed; **không** tắt `standalone` |
| 8 | `D-339` `kiem-tat-ca` checkout chính đỏ `Y1` do CRLF | chủ môi trường | Worktree sạch + LF-hoá tệp baseline ⇒ 15/15 |
| 9 | Drawer <1024 hoãn `WP-51` | `fe`/`ds` | `D-371` Q1; 768 px không tràn |
| 10 | `BR-26` axe thiếu `nodeTargets`, mới đo 4 route `WP-47` | `qa` | P3 bằng chứng; thêm 11 route §1.2 vào `05-hep` |
| 11 | `BR-12`/`BR-25` chưa có ca mới (logic cây / ma trận phím) | `qa` | Delta U48-4 không đổi logic; ghi testplan §5 |
| 12 | Mock HTTP 500 ở E2E không khả thi (RSC fetch server-side) | `qa` | `D-372` phủ bằng test hành vi tầng page; testplan §5 |
| 13 | Axe theme tối 11 route chưa đo | `a11y`/`qa` | `D-344` app phát `light` tới `WP-51`; bộ token `UI-46` còn hiệu lực |
| 14 | Critical `label` 3 node ở `12-pos-bill` (ngoài 11 route) | `WP-50` | Hoãn có chủ; **không** tính là hồi quy WP-48 |
| 15 | Diff WP-48 **76 tệp, +8 219 / −2 823** > K-04 | ORCH | Đúng hàng WP-48 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi |

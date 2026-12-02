# Triển khai UI-49 — chuyển đổi UI đợt 2 (Đơn hàng · Sản phẩm · Báo cáo · In · Đăng nhập · Trang chủ), bước F6 OPS (02/12/2026)

> Phiên `N170`, nhánh `feat/ui-wp49-chuyen-dot-2`, chuỗi `ui-1`, WP-49 hàng `U49-5` (**F6 OPS + G6**). Quyết định liên quan:
> `D-327` ④/⑤/⑥ (chuỗi nền tảng UI, `UX` do agent, stack `04` §1) · `D-376`…`D-383` (chốt câu hỏi `U49-1`…`U49-2`:
> 0 gói mã vạch/QR chỉ giữ khe `barcodeSlot`/`qrSlot`; Chart/RatioChart/Sparkline/ChartTable; PrintPreview/PrintTemplate in
> không JS; sentinel `null` dashboard; `aria-rowcount` cho `DataTable grouped` hoãn) · `D-384` (ngoại lệ **đúng 6 tệp**
> `packages/ui` ngoài danh sách hẹp BR-02, **chỉ WP-49**, không lập tiền lệ) · `D-385`/`D-386` (mask hẹp dữ liệu động cho
> ảnh visual #3/`en-03`/`#15`/`#19`; **test-only**, không đổi ngưỡng/skip/mã sản phẩm; xem lại trước release +
> `U42-4`/`U51-4`). Nợ nền: `D-334` (checker testplan), `D-335`
> (`next build` EPERM Windows), `D-339` (đo cổng trên worktree sạch), `D-361`/`D-370` (DB/fixture chưa tất định).
> Đặc tả: [`docs/ui/09-chuyen-dot-2.md`](../ui/09-chuyen-dot-2.md) (**30 BR**; §7 danh sách ảnh) · testplan:
> [`docs/tests/UI-49-testplan.md`](../tests/UI-49-testplan.md) · review: [`docs/reviews/UI-49-review.md`](../reviews/UI-49-review.md) ·
> a11y: [`docs/reviews/UI-49-a11y.md`](../reviews/UI-49-a11y.md) · docreview: [`docs/reviews/UI-49-docreview.md`](../reviews/UI-49-docreview.md) ·
> hàng chuỗi: [`docs/agents/bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md) · handover nguồn số đo:
> [`docs/nhanh/handover-n169.md`](../nhanh/handover-n169.md).

## 1. Phạm vi

- **Nhánh/PR:** `feat/ui-wp49-chuyen-dot-2` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). `U49-5` **fast-forward** nhánh WP lên
  `tich-hop/ui` khi G6 `-DayDu` xanh (`git push origin feat/ui-wp49-chuyen-dot-2:tich-hop/ui`, **chỉ FF**; bị từ chối ⇒ `PH dodang`,
  **không** force/merge). **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi). **Không** merge `main` — việc người (`D-358` ③).
- **Trạng thái nhánh:** đỉnh `origin/tich-hop/ui` **trước** WP-49 = **`e5c2195`**
  (`e5c21955f22053ae744deba3b5f2026aaf8f852a`); nhánh WP hơn **đúng 25 commit**, **0 commit sau**
  (`git merge-base --is-ancestor origin/tich-hop/ui HEAD` = 0 ⇒ fast-forward được).
- **Lưu ý commit đầu:** `7d88971` là commit đóng phiên `N165` của **WP-48/`U48-5`** (handover `N165` + `07` + registry +
  `bang-phien`; 4 tệp `docs`/registry) **chưa FF** vào `tich-hop/ui` — `U49-5` mang theo. **24 commit còn lại** gồm
  **23 commit WP-49** (`U49-1`…`U49-4`) và `3ba02e8` (`U49-5`: mask dữ liệu động ảnh visual + rebaseline 4 PNG §7.1 + amend testplan).
- **Diff `e5c2195..HEAD`:** **106 tệp, +10 910 / −1 488** dòng.

  | Nhóm | Số tệp | Nội dung |
  |---|---:|---|
  | `apps/admin-web/**` | 63 | 8 route màn + 12 wrapper + 5 `loading.tsx` + 4 component nghiệp vụ + `messages/{vi,en}.json` + `lib/**` + `test/ui49-chuyen-dot-2.test.ts` (35 ca) + `e2e/visual/**` (**test-only**: 23 PNG, 1 spec mới, 5 tệp spec/support đổi) |
  | `packages/ui/**` | 26 | **11** `patterns/Chart` (Chart/RatioChart/Sparkline/ChartTable) · **3** `PrintPreview` · **3** `PrintTemplate` · **2** `StatCard` (vá a11y `D-384`) · **2** `FilterBar.css`/`EditableGrid.css` (ổn định cascade `D-384`) · **2** `src/templates/*.test.tsx` · **2** `stories/Templates` · `src/index.ts` |
  | `docs/nhanh` | 7 | `handover-n165`…`n169` · `decisions` · `07` |
  | `docs/reviews` | 3 | `UI-49-review` · `UI-49-a11y` · `UI-49-docreview` |
  | `docs/ui` | 2 | đặc tả `09` + `01` §16 (arch) |
  | `docs/agents` | 2 | `bang-phien-ui-1` · `hang-doi-xem-lai` |
  | `docs/tests` | 1 | `UI-49-testplan` (phủ 30 BR) |
  | `docs/inbox` | 1 | `UI-49-ngoai-pham-vi` |
  | `agents/state` | 1 | registry phiên (ORCH) |
  | **Tổng** | **106** | **+10 910 / −1 488** (tệp `docs/ops/UI-49-deploy.md` này là tệp **mới** của `U49-5`, ngoài diff trên) |

- **25 commit** (cũ→mới): `7d88971` (đóng `N165`/WP-48 mang theo) · `fac259d` (`U49-1` đặc tả `09` + `D-376`…`D-382`) ·
  `69a4b17` · `c038441` · `c2e1cea` · `598c8b6` · `d4c87cb` · `5646768` (`U49-2` Đơn hàng + Sản phẩm + `D-383`) ·
  `c9b95b9` · `a603ef2` · `4bee87a` · `4e9531e` · `75f9814` · `5897e76` · `ef0db73` (`U49-3` 6 pattern + 5 màn còn lại) ·
  `7a919d8` · `f9dd42e` · `f36b147` · `4769ba1` · `aacd947` · `c41904b` · `69f3b19` · `509528b` · `a78d59f`
  (`U49-4` testplan/ảnh/E2E/a11y/rev + `D-384`) · `3ba02e8` (`U49-5` mask dữ liệu động ảnh visual `D-385`/`D-386` +
  rebaseline 4 PNG §7.1 + amend testplan).
- **Phạm vi màn:** **6 nhóm màn / 10 route-slug** (8 route theo [`docs/ui/09`](../ui/09-chuyen-dot-2.md) §1.2, thêm 2 bản `en`):
  Đơn hàng (`order/manage`, `order/manage/[id]`) · Sản phẩm (`product/item`) · Báo cáo (`report/revenue`) · In
  (`print/bill/[id]`, `inventory/bill/print`) · Đăng nhập (`/login`, `en`) · Trang chủ (`/{business}` dashboard, `en`).
  2 màn `WP-47` (`product/inventory`, `report/inventory`) chỉ kiểm hồi quy **0 px**.
- **`packages/ui` thêm mới:** `Chart`/`RatioChart`/`Sparkline`/`ChartTable` (SVG thuần, không gói chart) ·
  `PrintPreview`/`PrintTemplate` (Header/Meta/Lines/Totals/Signatures, in không JS) · 2 mẫu trang story
  (`Templates/Dashboard`, `Templates/BaoCao`) · vá a11y `StatCard` (A-01) + 2 CSS cascade (giữ ảnh 0 px) theo `D-384`.
- **0 tệp `.cs` · 0 `.csproj` · 0 migration · 0 schema DB · 0 chạm DB.** `DbMigrator` **không có gì để áp**; **không** cần
  `pg_dump`; **không** có chủ migration nào bị chạm (`ef-migration-postgres` M2/M9 không kích hoạt).
- **0 diff `pnpm-lock.yaml` · 0 diff mọi `package.json` · 0 diff `packages/api-client/schema.d.ts` · 0 diff
  `Directory.Packages.props` · 0 diff `eCommerce.slnx` · 0 diff `tools/**` · 0 diff `.github/**`** (kiểm
  `git diff --name-only e5c2195..HEAD`). ⇒ **0 gói mới**, **không** cần `pnpm install` vì WP-49 (§3 bước 2).
- **0 biến môi trường ứng dụng mới** (§2).
- **Phạm vi ảnh:** **23 PNG** (test-only) = **13 PNG mới** story (`story-pat-patterns-chart-*` 5 + `story-pat-templates-*` 8)
  + **10 PNG đổi** route §7.1 (`02-login`, `en-02-login`, `03-dashboard`, `en-03-dashboard`, `04-product-item`,
  `06-order-manage`, `07-order-detail`, `11-inventory-bill-print`, `15-print-bill`, `19-report-revenue`). Trong phiên `N170`,
  **4 ảnh** (`03-dashboard`, `en-03-dashboard`, `15-print-bill`, `19-report-revenue`) được rebaseline lần cuối sau mask hẹp
  dữ liệu động `D-385`/`D-386` (commit test-only `3ba02e8`; **0 ảnh story đổi**). Tất cả nằm trong
  danh sách dự kiến đổi của [`docs/ui/09`](../ui/09-chuyen-dot-2.md) §7 (hoặc `D-384` cho 6 tệp `packages/ui`);
  **0 ảnh ngoài danh sách**, 19 ảnh route còn lại và 2 ảnh `WP-47` **0 px**. Ngoài PNG, diff visual còn **1 spec mới**
  (`specs/06-br17-br30.spec.ts`) + **5 tệp đổi** (`specs/01-tinh.spec.ts`, `specs/02-dong.spec.ts`, `specs/04-i18n.spec.ts`,
  `specs-story/patterns.spec.ts`, `support/manhinh.ts`) — **test-only**.

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- `STORY_PORT` (cổng harness cổng story, `apps/admin-web/e2e/visual/playwright.story.config.ts`) là biến của **harness
  cổng**, **không** phải biến môi trường ứng dụng; không khai ở `.env`/secret store.
- Không `echo` biến, không token trong tham số dòng lệnh (`O1`). WP-49 **0** thay đổi `.env`/secret store.

## 3. Thứ tự triển khai

1. **Merge FE** (FF `feat/ui-wp49-chuyen-dot-2` → `tich-hop/ui` khi G6 `-DayDu` xanh): `apps/admin-web/**` + `packages/ui/**`
   + `docs/**` + registry. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install` — KHÔNG bắt buộc cho WP-49.** 0 diff `pnpm-lock.yaml`/`package.json` ⇒ nếu môi trường đã có
   `node_modules` khớp lockfile thì bỏ qua. Chỉ khi môi trường **chưa từng cài** ở trạng thái lockfile hiện tại thì chạy
   `pnpm install --frozen-lockfile` ở gốc repo (để pnpm không tự sửa lockfile). **Không** đổi `Dockerfile`/`docker-compose.yml`.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** `pnpm --filter @ecommerce/ui build-storybook` phải xanh — ca Playwright story/axe/pixel dùng
   `packages/ui/storybook-static`. WP-49 đổi `packages/ui/**` (26 tệp) và thêm **13 baseline story** mới (§1).
5. **Cổng nhẹ:** `pwsh -File tools/kiem-tat-ca.ps1`; **trước push/FF:** `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (G6). Theo
   `D-339`, đo trên **worktree sạch ở đúng SHA**; nếu checkout CRLF làm ca tự kiểm `B2`/`Y1` đỏ, **LF-hoá riêng**
   `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (tệp dùng một lần, **không** commit) — xem §6.
6. **Cấm:** `dotnet ef database update` (deny, `D-75`); tắt/bỏ/nới bước CI để xanh (K-03); rebaseline ảnh **ngoài** danh sách
   `09` §7 không có `D-xx`; nới hạn chờ/ngưỡng so ảnh (`0.001`).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-49** (106 tệp: `apps/admin-web` + `packages/ui` + `docs` + registry + tệp này) | `git revert` 25 commit **mới→cũ**: `git revert 3ba02e8 a78d59f 509528b 69f3b19 c41904b aacd947 4769ba1 f36b147 f9dd42e 7a919d8 ef0db73 5897e76 75f9814 4e9531e 4bee87a a603ef2 c9b95b9 5646768 d4c87cb 598c8b6 c2e1cea c038441 69a4b17 fac259d 7d88971`; hoặc trên nhánh WP **chưa FF**: `git checkout e5c2195 -- apps/admin-web packages/ui docs agents/state` rồi commit. | Đỉnh `origin/tich-hop/ui` **trước** WP-49 = **`e5c2195`**. `git revert` là đường **đầy đủ** (xoá cả tệp mới `docs/tests/UI-49-testplan.md`, `docs/reviews/UI-49-*.md`, `docs/inbox/UI-49-ngoai-pham-vi.md`, `docs/ops/UI-49-deploy.md`, 13 PNG story mới); `git checkout` chỉ phục hồi tệp **đã có** ở `e5c2195`, **để lại** tệp mới. App trở về trước WP-49. **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ commit `U49-5`** (phiên `N170`: tệp này + 1 dòng `U49-5` ở `07` §13 + handover `N170` + registry) | `git revert <commit U49-5>` — xoá `docs/ops/UI-49-deploy.md`, dòng `U49-5` trong [`docs/nhanh/07-ke-hoach-trien-khai.md`](../nhanh/07-ke-hoach-trien-khai.md) §13, handover `N170`, cập nhật registry. | Không chạm mã/tệp cổng ⇒ `-DayDu` vẫn xanh. Nếu `07`/handover đã có dòng phiên sau, revert có thể xung đột ⇒ resolve tay, **không** xoá dòng người khác. `3ba02e8` (mask/test, đầu hàng `U49-5`) là commit **riêng**, không nằm trong `<commit U49-5>`; muốn lùi cả hàng `U49-5` thì revert thêm `3ba02e8` (hàng (d)). **0** dữ liệu. `<commit U49-5>` do ORCH tạo khi đóng phiên; **chưa tồn tại** ở thời điểm viết tệp. |
| **(c) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`, 0 chạm DB; **không** cần `pg_dump`. Không revert migration (không có migration). |
| **(d) Lớp visual test-only** (23 PNG + spec/fixtures + 2 CSS cascade) | Ảnh: `git checkout -- apps/admin-web/e2e/visual/__screenshots__`. Kèm spec/support: `git checkout -- apps/admin-web/e2e/visual/specs/ apps/admin-web/e2e/visual/support/`. Hoàn tác cả lớp: `git revert 3ba02e8 aacd947 4769ba1 f36b147 f9dd42e` (**mới→cũ**). | **Test-only**: `f9dd42e` = 13 PNG story mới · `4769ba1` = 10 PNG route + `support/manhinh.ts` · `aacd947` = spec `06-br17-br30.spec.ts` · `f36b147` = 2 CSS cascade (`FilterBar.css`/`EditableGrid.css`, `D-384`) + E2E `05-in.spec.ts` · `3ba02e8` = rebaseline **4 PNG** §7.1 (`03-dashboard`, `en-03-dashboard`, `15-print-bill`, `19-report-revenue`, đều trong 10 ảnh §7.1) + mask hẹp 3 spec (`01-tinh`, `02-dong`, `04-i18n`) + amend testplan; **0 ảnh story đổi**. Ảnh + spec/mask + 2 CSS cascade phải lùi **cùng nhau** (revert rời ảnh mà giữ mask ⇒ so ảnh lệch; lùi CSS mà giữ ảnh ⇒ 3 route 0 px đỏ). **0** dữ liệu/0 migration. |

- **Sau khi đã FF vào `tich-hop/ui`:** **không** `git reset --hard`/`git push --force` trên nhánh dùng chung — dùng `git revert`
  (đường lùi (a)); lịch sử nhánh tích hợp là của mọi luồng `ui-1`.
- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-376`…`D-384` đã ghi; đổi chính sách
  ⇒ ghi dòng quyết định **mới**.
- **Cổng ngân sách bundle:** WP-49 **không** sửa `tools/ngan-sach-bundle-baseline.ps1` và **không** thêm chunk route riêng ⇒
  baseline giữ nguyên; bước bundle chạy ở cổng mặc định (Linux fail-closed; Windows in `BỎ QUA ĐO` + `exit 0` theo `D-335`).
  Đường lùi: hàng (b) — `git revert` commit `U49-5`, **0** dữ liệu.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**, không bịa số. Nguồn: [`docs/nhanh/handover-n169.md`](../nhanh/handover-n169.md)
> §1.2/§1.6 (cổng nhẹ trên worktree sạch `D:/Projects/Tools/eCommerce-n169` tại `509528b`, 15/15 · 551,0 s) và báo cáo
> `qa`/`a11y`/`rev` trong cùng handover; đo tại HEAD `a78d59f`. Dòng G6 `U49-5` do **ORCH `N170`** đo trên worktree sạch
> `D:/Projects/Tools/eCommerce-n170` tại `3ba02e8` (log `artifacts/agents/tu-dong/g6-n170.log`).

| Lệnh | Kết quả | Nguồn |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | `exit 0` · **0 error · 9 warning** (có sẵn, ngoài phạm vi; WP-49: 0 `.cs`) | N169 §1.6 |
| `dotnet test test/eCommerce.Tests --no-build` | `exit 0` · **2691/2691** | N169 §1.6 (log cổng nhẹ) |
| `dotnet test test/eCommerce.IntegrationTests` | `exit 0` · **171/171** | N169 §1.6 (log cổng nhẹ) |
| `pnpm --filter @ecommerce/admin-web test` | `exit 0` · **121/121** (86 → 121, **+35 ca** `UI-49`) | N169 §1.2/§1.6 |
| `pnpm --filter @ecommerce/ui test` | `exit 0` · **869/869** (867 → 869, +2 ca `StatCard`) | N169 §1.3/§1.6 |
| `pnpm typecheck` / `pnpm lint` | `exit 0` · typecheck **0 error** · lint **0 error / 5 warning** có sẵn | N169 §1.6 |
| `pnpm --filter @ecommerce/admin-web check:i18n` | `exit 0` · **1 481 = 1 481** · 6 namespace | N169 §1.6 |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/schema.d.ts` | `exit 0` · **0 drift** | N169 §1.6 (log cổng nhẹ) |
| `pnpm build` (Windows) | `exit 1` **EPERM `.next/standalone`** (`D-335`); compile + static gen xong; CI Linux xanh; **KHÔNG** sửa cấu hình | N169 §2/§5; N168 §1.6 |
| Visual route (`playwright.visual.config.ts`, sạch ×2) | `exit 0` · **62/62 · 62/62** (59 + 2 no-JS + 1 reduced-motion); **10 PNG** đổi §7.1; **0 ảnh ngoài danh sách** | N169 §1.2/§1.6 |
| Visual story (sạch) | `exit 0` · **378/378**; **13 PNG mới**; 0 ảnh story cũ đổi | N169 §1.2/§1.6 |
| axe route | **27/27** route, 0 bỏ qua; 8 route phạm vi **0/0/0/0**; ngoài phạm vi còn `critical 1` ở `12-pos-bill` (`WP-50`) | N169 §1.2 |
| axe story | **118** lượt (59 story × 2 theme): **critical 0 · serious 0**; `duplicate-id` 0 | N169 §1.2 |
| `tools/e2e.ps1` (Playwright 8 luồng) | `exit 0` · **8/8** (05 sửa **test-only** `đ`→`₫`; 06 flaky 1 lần rồi xanh) | N169 §1.2 |
| `negative-control.ps1` | `exit 0` · **3/3 đỏ → khôi phục → xanh** (`NC-UI49-1/2/3`) | N169 §1.2/§1.6 |
| Màn hẹp `hep-summary` | **4/4** @1024 `scrollWidth == clientWidth` (**12/12** ca 1280/1024/768) | N169 §1.2 |
| `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, worktree sạch `509528b`) | `exit 0` · **15/15 bước · 551,0 s**; self-test cổng **63/63** · DB **25/25** | N169 §1.6 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS · **455** tệp · **1 354** link · **2 870** backtick | N169 §1.6 |
| `npm --prefix tools run check:mermaid` | `exit 0` · **214** khối · 0 lỗi | N169 §1.6 |
| `node --test .claude/hooks/test/hooks.test.mjs` | `exit 0` · **49/49** | N169 §1.6 |
| `check-agent-artifact.ps1 -Kind review` (review + a11y) | `exit 0` · cả hai **PASS · P1 = 0** | N169 §1.3/§1.4 |
| `check-agent-artifact.ps1 -Kind testplan` | `exit 1` · **chỉ `D-334`**; ORCH kiểm tay **30/30 BR** | N169 §1.6 |
| Lượt so ảnh A (sạch, không `--update`) | `exit 0` · **62/62** · **3,6 phút** | testplan §4; `D-385`/`D-386` |
| E2E giữa 2 lượt | `exit 0` · **8/8** · **58,1 s** | testplan §4; `D-385`/`D-386` |
| Lượt so ảnh B (sạch, không `--update`) | `exit 0` · **62/62** · **3,7 phút** | testplan §4; `D-385`/`D-386` |
| **G6 U49-5 (`-DayDu`) — ORCH N170** | `exit 0` · **26/26 bước · 1 111,6 s** trên worktree sạch `D:/Projects/Tools/eCommerce-n170` tại `3ba02e8`: build 0 error · unit **2691/2691** · integration **171/171** · mermaid **214/0** · DB **25/25** · test-cổng **63/63** · E2E **8/8** (59,7 s) · so ảnh **62/62** (219 s) · i18n/typecheck/lint/gen:api đều xanh · bundle bỏ qua Windows (`D-335`) | log `artifacts/agents/tu-dong/g6-n170.log` |

- **Ghi chú đo cổng:** bản nhẹ trên **cây chính** dừng ở bước 15 với `Y1` đỏ vì **3 launcher gitignored** của người dùng
  (`tools/ecommerce-{run-chung,start,stop}.ps1`, chỉ-Windows) — đúng `D-339`; đo lại trên **worktree sạch ngoài repo**
  `D:/Projects/Tools/eCommerce-n169` (nhánh tạm để `Suy-Wp` đọc WP=49) sau `pnpm install --frozen-lockfile` +
  `npm --prefix tools install` + `dotnet build` + `pnpm gen:api` một lần + `sed -i 's/\r$//' tools/ngan-sach-bundle-baseline.ps1`;
  xanh xong đã `git worktree remove --force` + `branch -D`. Khớp bài học `ui-chain-clean-worktree-gate`.
- **Trung thực:** G6 `U49-5` do ORCH `N170` chạy **một lượt đầy đủ** trên worktree sạch `3ba02e8` — `exit 0`,
  **26/26 bước · 1 111,6 s**; không tắt/nới bước nào. Hai lượt so ảnh A/B sạch (không `--update`) + E2E xen giữa là đo
  **bổ sung** của phiên `N170` để xác nhận mask `D-385`/`D-386` ổn định (testplan §4), không thay cổng G6.
- **DoD trước push/FF:** G6 `-DayDu` `exit 0` — **đã đạt** (G6 `N170`: **26/26 · 1 111,6 s**, log
  `artifacts/agents/tu-dong/g6-n170.log`, worktree `3ba02e8`).

## 6. Khi hỏng — ai gọi

- **`pnpm build` chạm `EPERM symlink` `.next/standalone` / host giữ DLL / cổng 3000 bị chiếm:** **người/CI** (`D-335`); `ops`
  **không** kill host/PID, **không** tắt `standalone`, **không** bỏ bước để xanh (K-03). Trên CI Linux bước này fail-closed bình thường.
- **`kiem-tat-ca` `Y1` đỏ vì 3 launcher gitignored (`tools/ecommerce-{run-chung,start,stop}.ps1`), hoặc ca `B2` lệch mỏ neo do
  CRLF:** **chủ môi trường** đo trên **worktree sạch** (`D-339`) và **LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` **trong
  worktree đo**; **không** xoá vĩnh viễn launcher, **không** sửa ca kiểm.
- **Playwright visual đỏ, ảnh lệch ngoài danh sách `09` §7:** `qa`/`rev` xác định ảnh đổi **thật** hay hồi quy rồi mới
  re-baseline; **chỉ** ảnh trong [`docs/ui/09`](../ui/09-chuyen-dot-2.md) §7.1/§7.2, kèm lý do + người duyệt; **không** nới
  ngưỡng `0.001`/xa ảnh. Nếu ảnh trôi do DB/fixture ⇒ recipe mask hẹp `D-361`/`D-370`, ghi bằng chứng, **không** reset DB trong phiên.
- **Baseline ảnh ngày-phụ thuộc:** đã vá bằng mask nút ghép ngày+tiền + chuẩn hoá bề rộng `input[type=date]` (`D-386`,
  test-only, không đổi mã sản phẩm). Nếu sang ngày mới còn ảnh đỏ **ngoài vùng mask** ⇒ `qa` xác định + mở `D-xx`;
  **không** rebaseline ảnh trần, **không** mở rộng mask toàn cục.
- **`check-agent-artifact.ps1 -Kind testplan` `exit 1`:** **chỉ vì `D-334`** (SRS heading `## §1.`); bằng chứng thay thế =
  ORCH kiểm tay [`docs/tests/UI-49-testplan.md`](../tests/UI-49-testplan.md) **30/30 BR**; **không** sửa checker trong phiên.
- **`axe` còn `critical 1` ở `12-pos-bill`:** **ngoài phạm vi** WP-49 → `WP-50`; **không** tính là hồi quy WP-49, **không** hạ chuẩn.
- **Hỏng lúc chạy vì thiếu gói:** WP-49 **0 gói mới** nên chỉ xảy ra khi môi trường chưa cài đúng lockfile hiện tại; **người triển
  khai** chạy `pnpm install --frozen-lockfile` ở gốc repo (§3 bước 2).
- **BR-17 no-JS lần tải đầu hiện skeleton (P2-1):** `fe`/`ux` — `apps/admin-web/app/[business]/loading.tsx` bọc route in;
  nội dung HTML server **có**, chỉ chưa hiển thị khi tắt JS. Không tự sửa phạm vi BR-01/BR-24 trong phiên đóng WP.
- **Flaky E2E `06-doi-trang-thai-don` (1 lần đỏ/4 lần chạy):** `fe`/`qa` — toast hiện nhưng badge chưa refresh; chạy lại để
  xác nhận, **không** bỏ ca hay tăng timeout che lỗi.
- **Nhãn enum bản in `en` / `PrintTemplate.Lines` / `StackedBarChart` locale:** `qa`/`rev` WP sau (kế thừa `N168`); **không**
  sửa ngoài phạm vi WP-49.

## 7. Nợ đang mở liên quan (không tự xử trong WP-49)

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan không đọc `## §1.` | người | ORCH kiểm tay 30/30; không sửa checker trong phiên |
| 2 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | CI | Compile + static gen xong; bundle đo CI Linux fail-closed |
| 3 | BR-17 no-JS skeleton lần tải đầu (P2-1) | `fe`/`ux` | `[business]/loading.tsx` bọc route in; nội dung HTML server có |
| 4 | A-05…A-08 (P3) | `qa`/`ux` | harness Storybook, tự in 400 ms, bằng chứng hẹp 7/8 route, ca phím `<summary>` |
| 5 | Flaky E2E `06-doi-trang-thai-don` | `fe`/`qa` | toast hiện nhưng badge chưa refresh; 1 lần đỏ/4 lần chạy phiên này |
| 6 | `D-361`/`D-370` DB/fixture chưa tất định | `U42-4`/`U51-4` | Ảnh có thể trôi; QA đã ổn định bằng rebaseline 10 ảnh + 2 rule chuẩn hoá hẹp trong `manhinh.ts` (không che nội dung) |
| 7 | Nhãn enum bản in `en` + `PrintTemplate.Lines` + `StackedBarChart` locale | `qa`/`rev` WP sau | Kế thừa `N168` |
| 8 | `D-384` ngoại lệ file-scope chờ người duyệt trước release | người | Ngoại lệ chỉ WP-49; tệp thứ 7 ngoài danh sách ⇒ đỏ |
| 9 | Diff WP-49 **106 tệp, +10 910 / −1 488** > K-04 | ORCH | Đúng hàng WP-49 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi |
| 10 | Mask dữ liệu động #3/`en-03`/`#15`/`#19` + chuẩn hoá width ô ngày | `U42-4`/`U51-4` | Gỡ khi `U42-4`/`U51-4` có DB/đồng hồ tất định (`D-385`/`D-386`); test-only, không đổi ngưỡng/skip/mã sản phẩm |

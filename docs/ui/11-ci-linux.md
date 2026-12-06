# Đặc tả UI-52 — ảnh chuẩn so ảnh trên Linux · dạng bản vá CI · PR xếp chồng `tich-hop/ui` → `main`

> Phiên `N181` · chuỗi `ui-2` · WP-52 · hàng `U52-1` (U1 thiết kế) · nhánh `feat/ui-wp52-ci-linux` · 03/12/2026.
> Quyết định liên quan: `D-404` ①–⑤ (đóng `ui-1`, mở `ui-2`, **hoãn** bản vá CI, đường merge = PR xếp chồng theo WP) ·
> `D-331` (sinh ảnh Windows trước, **tái sinh trên Linux** khi cổng visual vào) · `D-403` (mask badge `#8`, test-only) ·
> `D-327` (chuỗi nền tảng UI) · `D-361` (ngân sách bundle) · `D-335`/`D-339` (nợ môi trường Windows) ·
> `D-115` ⑤ (merge `main` là việc **người**) · `D-216` (tiền lệ PR xếp chồng) ·
> **`D-405` ①/②/③** (chốt 3 câu: container `v1.64.1-noble`; chỉ bước `11b`; 13 PR + backport ảnh thác nước) ·
> **`D-406` ①/②/③** (hiệu chỉnh `D-405` ②③ theo DOCREV vòng 2: matrix chỉ bắt buộc khi `07-matrix.spec.ts` có mặt;
> alias WP-44v tiến một commit ảnh + BR-12 kiểm tổ tiên; danh sách mã GĐ3 = hợp 3 nguồn).
> Nguồn: [`docs/ops/UI-51-ci-patch.md`](../ops/UI-51-ci-patch.md) §0–§7 ·
> [`docs/ui/01-kien-truc-ui.md`](01-kien-truc-ui.md) §7.2/§7.3/§8/§18.5–§18.7 ·
> [`docs/agents/bang-phien-ui-2.md`](../agents/bang-phien-ui-2.md) · code `apps/admin-web/e2e/visual/**`,
> `.github/workflows/**`, `tools/**`.
>
> **Trạng thái:** ba câu (1)(2)(3) **đã chốt tại `D-405` ①/②/③**; `D-406` hiệu chỉnh đúng 3 điểm của ②③ (matrix theo
> nhánh, alias/BR-12, c1 hợp ba nguồn). Đặc tả này thực thi `D-405` + `D-406`, không mở lại câu nào.
> Không mục nào ở đây sửa `ci.yml`, branch protection hay `main`.
> **DoD U1:** `check-agent-artifact -Kind docreview` (`ui-pipeline` §1); `check-feature-doc` là mẫu cho tài liệu
> **feature**, không áp cho đặc tả CI/merge này.

---

## 1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. **Một bộ ảnh chuẩn so ảnh sinh trên Linux** cho **236 PNG** hiện có (27 route + 2 `en-*` + 207 `story-*`), tái sinh
   đúng tại chỗ, **không** hậu tố nền tảng (`D-331`). Bộ Windows hiện tại là **danh sách ảnh dự kiến đổi duy nhất**.
2. **Dạng bản vá CI đã chốt tại `D-405` ② / `D-406` ①** — chỉ thêm bước `11b` trong `cong-15-buoc`, ngưỡng
   `critical = 0` **và** `soRouteBoQua = 0` cho `axe-summary.json` (**luôn**) và `axe-matrix-summary.json` (**chỉ khi**
   `07-matrix.spec.ts` có trong cây); thiếu tệp bắt buộc ⇒ `exit 2`.
3. **Kế hoạch PR xếp chồng** `tich-hop/ui` → `main` theo **13 PR** (WP-41…WP-52, gồm WP-44v), nhánh nguồn mang `wp-NN`
   để cổng tài liệu suy được WP, base từng PR theo bảng §3.3; **backport ảnh Linux vào cây từng nhánh WP** theo thác
   nước dưới→trên; merge **bottom-up + retarget base**; biên bản người ký GĐ3 là **cổng riêng** (`D-405` ③, `D-115` ⑤),
   **không** dựa vào `MergeMain`.

### 1.2 Trong phạm vi

- Tệp này (`docs/ui/11-ci-linux.md`) — đặc tả viết, **0 tệp code**.
- Ba câu (1)(2)(3) ở §3; runbook U52-2 ở §4; tham số ở §6; danh sách ảnh ở §7.
- Ranh giới với các vai khác: `ops` + `qa` **thi công** ở `U52-2`; `qa`/`a11y`/`rev` kiểm ở `U52-3`; `ops`/ORCH chạy
  G6 ở `U52-4`; **người** áp CI + ký biên bản + merge ở `U52-n1`/`U52-n2`.

### 1.3 Ngoài phạm vi (làm ở hàng khác hoặc việc người)

- **Không** sửa `.github/workflows/ci.yml` trong hàng này; **không** đổi branch protection; **không** merge `main`
  (`CLAUDE.md` §5; `D-115` ⑤).
- **Không** đổi `maxDiffPixelRatio 0.001`, viewport `1440×900`, `deviceScaleFactor 1`, `locale vi-VN`,
  `timezone Asia/Ho_Chi_Minh`, `animations: "disabled"`, `fullPage: false`.
- **Không** bỏ ca, `test.skip`, `continue-on-error`, nới hạn chờ để xanh (`K-03`).
- **Không** sửa mã sản phẩm (`apps/admin-web/{app,components,lib}`, `packages/ui`), `schema.d.ts`, `package.json`,
  `pnpm-lock.yaml`, migration/DB.
- **Không** sửa `docs/ui/01-kien-truc-ui.md` — `arch` cập nhật sau (hàng ghi `arch`).
- **Không** thêm job story vào CI: theo `D-405` ②, story vẫn là **cổng tay có bằng chứng** (§3.1, §4); thêm vào CI
  phải có `D-xx` mới.

### 1.4 Tiêu chí chấp nhận (BR)

- **BR-01** — Bộ ảnh Linux **đủ 236 PNG** trong `apps/admin-web/e2e/visual/__screenshots__/` ở **nhánh
  `feat/ui-wp52-ci-linux`/`tich-hop/ui` sau WP-52**: **29** ảnh không phải story (27 route `02`–`28` + `en-02`, `en-03`) +
  **207** `story-*.png`; không thiếu, không thừa. Các nhánh WP trung gian giữ **đúng tập ảnh đang track của nhánh** (có
  thể < 236 — story sinh dần từ WP-42; BR-08 áp theo tập nhánh).
  **Kiểm:** trên nhánh đích `find apps/admin-web/e2e/visual/__screenshots__ -name '*.png' | wc -l` = `236`;
  `git ls-files ... | wc -l` = `236`; manifest §5.3 có đúng 236 dòng.
- **BR-02** — Mọi ảnh được sinh/kiểm bằng **Linux + `@playwright/test` đúng `1.64.1`** (bản ghim của lockfile), không
  dùng Chromium Windows. **Kiểm:** `pnpm --filter @ecommerce/admin-web exec playwright --version` = `1.64.1`; log ghi
  digest image `mcr.microsoft.com/playwright:v1.64.1-noble`; không còn PNG nào mang mtime/log của lượt Windows sau
  `f486072` (`origin/tich-hop/ui`).
- **BR-03** — **Ảnh story cũng sinh/kiểm trên Linux**, không chỉ 27 route: 207 `story-*.png`; bộ story chạy **2 lượt sạch**
  (không `--update`) `exit 0`. **Kiểm:** log 2 lượt + đếm `story-*.png`; nếu story không vào CI thì ghi rõ "cổng tay" ở
  tệp `UI-52-deploy.md` (thư mục `docs/ops/`, tạo ở U52-2) — không được im lặng bỏ. **Phạm vi "CI Linux xanh" theo
  `D-405` ②:** CI kiểm **toàn bộ config visual** (27 route + axe + i18n/hẹp/br17/pos + `07-matrix` 108 lượt); **207 ảnh
  story là cổng tay có bằng chứng** ở U52-2/U52-3, **không** phải required check; **không** tuyên bố "toàn bộ 236 PNG
  được CI Linux kiểm".
- **BR-04** — **Không đổi phép đo**: `git diff f486072 -- apps/admin-web/e2e/visual/playwright.visual.config.ts
  apps/admin-web/e2e/visual/playwright.story.config.ts apps/admin-web/e2e/visual/support/manhinh.ts` **rỗng**; các giá trị
  §6.3 giữ nguyên. **Kiểm:** lệnh diff trên `exit 0` + không có dòng thay đổi.
- **BR-05** — **Không bỏ ca, không nới ngưỡng**: số ca config visual = **92** (đo `N179`: 27 route + 27 axe + i18n/hẹp/
  br17/pos + 2 ca matrix 108 lượt), số ca story = số `--list` ghi ở U52-2 (tham chiếu **386** ở `UI-50`), không thêm
  `test.skip`/`fixme`; `maxDiffPixelRatio` vẫn `0.001`.
  **Kiểm:** `playwright test --list` trước/sau khớp (**92** ca, không đổi); `git diff f486072 -- apps/admin-web/e2e/visual/specs/**`
  = **rỗng TRỪ đúng hai hunk** ở `specs/01-tinh.spec.ts`: ca `#5` thêm `mask: (page) => [page.locator("main table thead")]`
  (`D-408`) và ca `#13` thêm `style: "main form select[name='warehouseId']{width:200px!important}"` ép bề rộng select lọc
  kho (`D-409`); `specs-story/**` vẫn rỗng; **hunk thứ ba** hoặc ca khác trong `specs/**` (ngoài `#5`/`#13`) ⇒ **đỏ**.
- **BR-06** — `--update-snapshots` **chỉ dùng đúng một lượt sinh ảnh Linux** của U52-2, giới hạn thư mục
  `__screenshots__`; mọi lượt kiểm sau (2 lượt sạch U52-3 + CI) **không** `--update`. **Kiểm:** lệnh trong log có/không
  `--update-snapshots`; lần sinh ghi rõ run id; lần kiểm không có cờ này.
- **BR-07** — **0 lệch sau khi sinh**: sau lượt sinh, `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/`
  = **đúng 236 dòng `M`** (không `A`/`D`/tệp lạ); **commit 236 PNG (một commit ảnh-only)** rồi chạy 2 lượt sạch liên tiếp
  cho route + 2 lượt cho story đều `exit 0`; sau lượt 2, `git status --porcelain …/__screenshots__/` **rỗng**.
  **Kiểm:** mốc `236 M` + tập đường dẫn khớp **danh sách 236 đường dẫn** (§7; manifest SHA-256 sinh **sau** lượt 2, §5.3)
  + hai log + lệnh `git status` rỗng. Trên nhánh WP trung gian,
  thay `236` bằng **|C(n)|** (tập ảnh đang track của nhánh, §3.3.3).
- **BR-08** — **Danh sách ảnh dự kiến đổi = đúng 236 PNG của `f486072` (`origin/tich-hop/ui`)** (§7). Ở mốc sinh trên
  `feat/ui-wp52-ci-linux`, `git status` chỉ có **`M`**, không `A`/`D`; **tập đường dẫn** phải **bằng** danh sách 236
  đường dẫn (§7) — so lúc sinh, **không phải** manifest hash (§5.3, sinh sau lượt 2).
  Trên nhánh WP trung gian, áp theo **tập ảnh đang track C(n)**: không thêm đường dẫn mới, không xoá đường dẫn cũ; tái
  sinh cục bộ phải ⊆ C(n). **Kiểm:** so tập `git status --porcelain` với **danh sách 236 đường dẫn** (§7; không dùng
  "diff rỗng" ở mốc sinh); một tệp ngoài danh sách hoặc tệp mới ⇒ **đỏ**.
- **BR-09** — **Axe P1 = 0** (`D-405` ②, `D-406` ①): `apps/admin-web/e2e/visual/.run/axe-summary.json` **luôn** bắt buộc —
  `tong.dem.critical = 0` **và** `tong.soRouteBoQua = 0`; thiếu tệp ⇒ `exit 2` (fail-closed); `critical > 0` hoặc
  `soRouteBoQua > 0` ⇒ `exit 1`. `axe-matrix-summary.json` **chỉ bắt buộc khi**
  `apps/admin-web/e2e/visual/specs/07-matrix.spec.ts` **tồn tại trong cây checkout** — khi có: `tong.tongDem.critical = 0`
  **và** `tong.soRouteBoQua = 0` (**đúng tên trường `tong.tongDem`, không phải `tong.dem`**), thiếu tệp ⇒ `exit 2`, vi phạm
  ⇒ `exit 1`; khi spec **vắng** (WP < 51 — hợp đồng matrix chưa tồn tại ở WP đó) ⇒ **bỏ qua có ghi log**, không phải nới
  cổng. Từ WP-51 trở đi bắt buộc đủ **hai** tệp. **Kiểm:** đọc `axe-summary.json` (luôn) + `axe-matrix-summary.json` (khi
  spec có mặt) + in số; `U52-n2` xác nhận spec vắng ở wp41…wp50 bằng
  `git ls-tree -r origin/<nhánh> -- apps/admin-web/e2e/visual/specs/07-matrix.spec.ts`; nếu spec có sớm hơn thì quy tắc tự
  áp (matrix bắt buộc từ nhánh đó).
- **BR-10** — **Bản vá CI đúng `D-405` ② + `D-406` ①**: `git diff ci.yml` **chỉ** thêm **một step `11b`** ngay sau step
  10 của `cong-15-buoc` (`if: always()`, `shell: pwsh`, đọc `axe-summary.json` **luôn** và `axe-matrix-summary.json`
  **chỉ khi** `07-matrix.spec.ts` có trong cây checkout, `exit 2` khi thiếu tệp bắt buộc, `exit 1` khi vi phạm); **không**
  `continue-on-error`, không thêm job, không đổi tên/required check, **một commit riêng** do người áp.
  **Kiểm:** `git diff` trên `ci.yml` đúng một step + `git log` một commit.
- **BR-11** — **Kế hoạch PR đủ 13 PR** theo thứ tự WP-41 → WP-52 (gồm WP-44v), head/base đúng bảng §3.3; **không** có PR
  gộp `tich-hop/ui` → `main`. **Kiểm:** **trước** merge, `git log --oneline origin/main..origin/<head-n>` = đúng số commit
  riêng đã khai; **sau** merge, `git merge-base --is-ancestor origin/<head-n> origin/main` = `0`, rồi kiểm head kế tiếp.
- **BR-12** — **Nhánh nguồn suy được WP** (`D-406` ②): mỗi head khớp regex `(?i)(?:^|[-_/])wp[-_]?(\d{1,2})(?:[-_/]|$)` và
  trả đúng số; `feat/ui-wp44v-tham-my` trả **`null`** (không khớp regex), nên WP-44v dùng **nhánh alias**
  `feat/ui-wp44-tham-my`: alias **khởi tạo** tại `befcc92`, sau backport thác nước tiến thêm **một commit ảnh-only
  `C(44v)`** (§3.3.3-A); alias trả **`44`**; nhánh `feat/ui-wp44v-tham-my` **giữ nguyên `befcc92`** làm bằng chứng;
  `befcc92` là **tổ tiên** của alias; **không** đổi tên/force-push/xoá nhánh cũ.
  **Kiểm:** `probe-cong-tai-lieu.ps1` trên từng nhánh hoặc đối chiếu regex;
  `git merge-base --is-ancestor befcc92 feat/ui-wp44-tham-my` = `0` (**không** so SHA hai nhánh bằng nhau).
- **BR-13** — **Biên bản người ký GĐ3 là cổng riêng, không dựa `MergeMain`** (`D-405` ③, `D-406` ③): `MergeMain` trả `0`
  **trước** khối kiểm ký khi `07` ghi "Không có tài liệu feature" (`probe:458-466`, CA13) ⇒ **xanh không phải bằng chứng
  ký GĐ3**. Trước khi merge **bất kỳ** PR nào vào `main`, cổng người/máy ở U52-n2 phải: (c1) chạy
  `git log --format=%B e481094..9828de0 | grep -oE '\b[A-Z]{2,4}-[0-9]{3}\b' | sort -u` để **gợi ý** mã GĐ3; (c1') danh
  sách mã GĐ3 **chốt = hợp ba nguồn**: (i) mã ở c1, (ii) mã của các WP < 41 trong `07` mục `### WP-15+`, (iii) mã trong
  `docs/bien-ban-tam-duyet-gd3-*` — mục đích chống **âm tính giả** (mã không ghi trong commit message vẫn phải có chữ ký);
  danh sách chốt lấy từ **(ii)+(iii)**, c1 **chỉ là gợi ý**; (c2) mỗi mã có dòng `Đã duyệt` + `Người ký` khác rỗng trong
  `docs/bien-ban-duyet-gd3-*-<ngày>.md`; (c3) chỉ merge PR-1 khi **mọi** mã đạt; thiếu ⇒ **không merge**; ghi rõ
  `cong-tai-lieu` hiện tại **không** làm việc đó (bổ sung vào probe là nợ có chủ `ops`, việc riêng, không chặn U52).
  Agent **không** merge `main`. **Kiểm:** danh sách mã (hợp ba nguồn) + biên bản + log; dùng `MergeMain` xanh làm bằng
  chứng ký ⇒ **đỏ**; bỏ qua mã chỉ vì không có trong commit message ⇒ **đỏ**.
- **BR-14** — **Đường lùi đo được**: khôi phục bộ Windows bằng
  `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__`; gỡ workflow tạm (nếu dùng) bằng xoá tệp + commit;
  lùi `ci.yml` bằng `git revert` **một** commit; ghi cả ba vào tệp `UI-52-deploy.md` (thư mục `docs/ops/`).
  **Kiểm:** chạy thử trên nhánh
  nháp hoặc đọc lệnh trong deploy doc; không force-push, không đổi branch protection.
- **BR-15** — **Bằng chứng đầy đủ**: manifest SHA-256 **236 dòng**, phiên bản
  (`node -v`, `pnpm -v`, `dotnet --version`, `pnpm --filter @ecommerce/admin-web exec playwright --version`), digest image
  **và** `fc-match`, 2 log lượt sạch, log lượt sinh, log tái sinh cục bộ từng nhánh; lưu trong tệp `UI-52-deploy.md`
  (thư mục `docs/ops/`) và `UI-52-testplan.md` (thư mục `docs/tests/`).
  **Kiểm:** các tệp bằng chứng tồn tại và ORCH chạy lại được lệnh trong §5.

---

## 2. Hiện trạng đo

### 2.1 Bộ ảnh và harness

| Hạng mục | Số đo / hiện trạng | Nguồn |
|---|---|---|
| Tổng PNG | **236** = 27 route (`02`–`28`) + 2 `en-02`/`en-03` + **207** `story-*.png` | đo `N180`; `01` §7.3 xác nhận 236 |
| 27 route | 28 `page.tsx` − `app/page.tsx` chỉ `redirect` | `01` §7.3; `00-kiem-ke` §2 |
| Ảnh route | `apps/admin-web/e2e/visual/__screenshots__/<slug>.png` | `playwright.visual.config.ts:42` |
| Ảnh story | cùng thư mục, tiền tố `story-` | `playwright.story.config.ts:32` |
| Harness route | kế thừa root config; `webServer` bật Host DLL + `next start`; `workers: 1` | `playwright.visual.config.ts:24-80`; root `playwright.config.ts:62-89` |
| Harness story | **không** kế thừa root; `webServer` = `node support/storybook-server.mjs`, cổng **6106** | `playwright.story.config.ts:22-78`; `support/storybook-server.mjs:18-19` |
| Phép đo cố định | `maxDiffPixelRatio 0.001`, `1440×900`, `dsf 1`, `vi-VN`, `Asia/Ho_Chi_Minh` (2 config); `animations: disabled`, `caret: hide`, `fullPage: false` (`manhinh.ts:154-164`) | 2 config; `support/manhinh.ts:154-164` |
| Số ca config visual | **92 ca config visual** (27 route + 27 axe + i18n/hẹp/br17/pos + 2 ca matrix 108 lượt; G6 `N179`, 6,8 phút, 0 failed) | `handover-n179` §1 |
| Số ca story | **386 passed** (UI-50, 13,6 phút) / 378 (UI-49, 20,1 phút) — **cần đo `--list` ở U52-2** | `UI-50-testplan` §4; `UI-49-testplan` §3 |
| Story trong `-DayDu` | **KHÔNG** chạy; chỉ chạy tay bằng `-c e2e/visual/playwright.story.config.ts` | `kiem-tat-ca.ps1` không có tham chiếu `specs-story`; `UI-42-deploy` §3/§5 |
| `-DayDu` | **26/26 bước · 1 202 s** (G6 `N179`, worktree sạch) | `handover-n179` §1 |

### 2.2 Phiên bản / môi trường

| Hạng mục | Giá trị | Nguồn |
|---|---|---|
| `@playwright/test` | **1.64.1** (khai `^1.64.1`, lockfile ghim `1.64.1`) | `apps/admin-web/package.json:28`; `pnpm-lock.yaml:1241,5500` |
| Image container tương ứng | `mcr.microsoft.com/playwright:v1.64.1-noble` | đo `N180` |
| Node CI | **24** | `ci.yml:97` |
| pnpm | **10.22.0** | `ci.yml:133` |
| .NET SDK | **10.0.400** theo `global.json` | `ci.yml:84` |
| PostgreSQL / Redis | `postgres:17-alpine` / `redis:7-alpine`; dev cổng ngoài **5433/6380**, CI mặc định **5432/6379** | `docker-compose.yml:15-47`; đo `N180` |
| Biến DB/Redis | `ConnectionStrings__Default`, `Redis__Configuration` | đo `N180` |
| Font | `next/font/google` tự host Inter, `subsets: latin, vietnamese`, weight 300–700, `variable: --font-inter`; **token dùng chung không đổi** (`--font: var(--font-inter, "Inter"), system-ui, …`); **app** ghim fallback **family list** thuần CSS tại `apps/admin-web/app/globals.css` khối `body`: `Inter → "Noto Color Emoji" → "Liberation Sans" → "FreeSans" → system-ui/…` — `"Noto Color Emoji"` đứng **trước** để emoji giữ **màu**; `"Liberation Sans"` phủ `← → ≥` (U+2190/2192/2265), `"FreeSans"` phủ `⇒ ⚠` (U+21D2/26A0) (glyph ngoài subset Inter) ⇒ font tất định ở **cả** CI (Ubuntu) và image sinh ảnh 24.04; token gốc để Storybook (`@fontsource/inter`, không có subset vietnamese) **không đổi ảnh** (`D-416` lớp C, `U52-b6`/N195) | `apps/admin-web/app/layout.tsx:14-19`; `apps/admin-web/app/globals.css:18-23`; `packages/ui/src/tokens/tokens.css:123` |
| Rủi ro font Windows ↔ Linux | **hinting/rasterization**, không phải thiếu font (Inter tự host) | đo `N180` |

### 2.3 Hiện trạng `ci.yml` (3 job) và khoảng trống bản vá

`ci.yml` có **3 job** cùng workflow `ci` (`ci.yml:52-385`):

| Job | `runs-on` | `timeout` | Việc |
|---|---|---:|---|
| `cong-15-buoc` | `ubuntu-latest` | 30 phút | step 10 gọi `tools/kiem-tat-ca.ps1 -DayDu` (một lệnh, không ống dẫn); step 11 link; step 12 khẳng định; step 13 artifact 90 ngày (`ci.yml:53-264`) |
| `openapi-drift` | `ubuntu-latest` | 20 phút | `schema.d.ts` không đổi (`ci.yml:276-316`) |
| `e2e-playwright` | `ubuntu-latest` | 30 phút | DB trống + migrate/seed + `pnpm build` + 8 luồng (`ci.yml:328-385`) |

- Trigger: `pull_request`, `push` nhánh `main`, `schedule` hằng đêm, `workflow_dispatch` bắt buộc `lyDo` (`ci.yml:21-34`).
- **Khoảng trống thật** (bản vá §1): (i) axe **không chặn** — `03-axe.spec.ts` tự ghi "vi phạm axe không làm đỏ ca", chỉ
  đỏ khi harness không chạy (`03-axe.spec.ts:16-17`); (ii) visual **chưa từng chạy trên CI Linux** cho chuỗi `ui-1`; (iii)
  không có job/steps đọc **số** từng cổng UI.
- **Điểm đã có trong `-DayDu`:** lint, `build-storybook` (`kiem-tat-ca.ps1:394-416`), bundle (`:448-464`), E2E 8 luồng
  (`:811-833`), config visual đầy đủ **92 ca** (`:836-865`). Vì vậy bản vá tối thiểu chỉ cần **khẳng định** axe, không
  cần chạy lại visual.
- **`D-404` ③:** bản vá **bị hoãn** sang WP-52 vì ảnh chuẩn đang sinh trên Windows; áp khi ảnh còn Windows là biến nợ môi
  trường thành job đỏ thường trực.
- **`D-404` ⑤:** `ci.yml` **không** chạy khi push `tich-hop/ui`; lần chạy duy nhất (PR nháp) đỏ vì cổng tài liệu. Bộ tự động
  chạy `-KhongKiemCI` tới khi `tich-hop/ui` có lần `ci` xanh; cổng thật vẫn là `kiem-tat-ca -DayDu` ở hàng `dong-wp`.

### 2.4 Cổng tài liệu và topology nhánh

- `probe-cong-tai-lieu.ps1` suy WP bằng regex `(?i)(?:^|[-_/])wp[-_]?(\d{1,2})(?:[-_/]|$)` (`:348`), đọc bảng `07`
  mục `### WP-15+` (`:251-270`); `Code` chạy trong `kiem-tat-ca`, `MergeMain` chạy ở workflow `cong-tai-lieu` **chỉ với
  PR base `main`** (`cong-tai-lieu.yml:16-41`).
- `07` đã có hàng **WP-41…WP-52**, cột "Cổng tài liệu" = **"Không có tài liệu feature"** ⇒ `Code` và `MergeMain` **xanh**
  cho các WP này khi không có mã tài liệu (`07:769-781`; CA13 của probe; `probe:458-466`).
- **CẢNH BÁO ĐO ĐƯỢC:** nhánh `feat/ui-wp44v-tham-my` **không khớp** regex (sau `wp44` là `v`, không phải `-`, `_`, `/`
  hay hết chuỗi) ⇒ `Suy-Wp` trả **`null`**; `Kiem-KhongSuyDuocWp` trả `1` (diff chạm mã nguồn) hoặc `2` (không xác định
  diff), chỉ `0` khi diff chỉ tài liệu. Kế hoạch §3.3 xử lý bằng **nhánh alias** `feat/ui-wp44-tham-my` (trả **`44`**),
  **không** đổi tên/force-push nhánh cũ.
- Topology (đo `N180`): `main` = `e481094`; `tich-hop/gd3` = `15c46a3` (chứa `main`); chuỗi tuyến tính
  `wp41 ⊂ wp42 ⊂ … ⊂ wp51` = `origin/tich-hop/ui` = **`f486072`**. Commit luỹ kế kể từ `gd3`: wp41 **13**, wp42 **28**,
  wp43 **38**, wp44 **53**, wp44v **70**, wp45 **93**, wp46 **109**, wp47 **137**, wp48 **151**, wp49 **176**,
  wp50 **196**, wp51 **212**; `main..feat/ui-wp41-nen` = **149** commit (136 GĐ3 + 13 WP-41, đo `N180`).

### 2.5 Đối chiếu Nhanh — không áp dụng

Đặc tả này là **cổng CI + kế hoạch merge**, không đổi giao diện: không có số đo px/màu/cỡ chữ để đối chiếu Nhanh.
Số đo giao diện (mật độ, token, 27 route) giữ nguyên theo [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §7.3 và
[`docs/nhanh/01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2; WP-52 **0 pixel giao diện** (ảnh chỉ đổi do
renderer Linux, không do thiết kế).

---

## 3. Giải phẫu

### 3.1 (1) Cách sinh ảnh chuẩn so ảnh trên Linux

#### 3.1.1 Nguyên tắc chung

- **Một bộ ảnh dùng chung, không hậu tố nền tảng** (`D-331`; `playwright.visual.config.ts:41-42`): tệp vẫn là
  `__screenshots__/<slug>.png` và `story-*.png`; nền tảng ghi trong **manifest bằng chứng**, không ghi trong tên tệp.
- **Tái sinh đúng tại chỗ** bằng `--update-snapshots`, **giới hạn** hai config và thư mục ảnh; không sinh bộ thứ hai, không
  đổi `snapshotPathTemplate`.
- **Phải tái sinh cả 236**, không chỉ 27 route: story cũng là ảnh chuẩn và cũng chịu rasterization khác Windows/Linux.
- **DB phải sạch** (migrate + seed, không dùng DB dev tích luỹ) để fixture tất định và `soRouteBoQua = 0`; nếu dùng DB dev,
  `#8`/`#16`/`#27` có thể trôi (`D-403`, `D-385`/`D-386`) và làm bộ chuẩn Linux nhiễm dữ liệu.
- **Không `--update` ở lượt kiểm**: sau khi sinh, chạy lại **2 lượt sạch** không `--update`; `git status` ảnh rỗng.
- **Giữ nguyên phép đo** §6.3. Không thêm `--workers`, không đổi viewport/dsf/locale/tz.
- **Không sửa test/spec** để ảnh khớp; nếu ảnh lệch do dữ liệu, áp recipe mask/style **hẹp** đã có (`D-337`/`D-338`/`D-364`/
  `D-385`/`D-386`/`D-403`/`D-408`/`D-409`) **chỉ khi** có `D-xx`/phạm vi; ngoài ra ⇒ đỏ, dừng. Riêng `D-408`: **ca `#5`
  (`product/inventory`)** thêm mask `main table thead` trong `specs/01-tinh.spec.ts` — lượt sinh 92/92, nhưng lượt kiểm
  sạch trên DB chuẩn 91/92: ca `#5` lệch **2445 px (ratio 0.01 = 0,19%)** > `0.001` do `thead` dịch khi bảng auto-layout
  co theo `tbody` chứa `runId` mới mỗi lượt (`maskChung` chỉ che `tbody`); gỡ mask khi có DB tất định (`U42-4`/`U51-n`).
  Riêng `D-409`: **ca `#13` (`pos/bill/list`)** thêm `style: "main form select[name='warehouseId']{width:200px!important}"`
  trong `specs/01-tinh.spec.ts` — `<select>` lọc kho lấy bề rộng max-content của option dài nhất (`{code} — {name}`, mang
  `runId` 17 chữ số mới mỗi lượt; Inter không tabular) nên bề rộng đổi theo glyph và khối lọc dịch ngang ~12 px; ép
  `width:200px!important` ⇒ bbox tất định (tái sinh hẹp **một** PNG `13-pos-bill-list.png`). Gỡ khi CSS sản phẩm cố định
  bề rộng select hoặc có DB tất định (`U42-4`/`U51-n`).

#### 3.1.2 Phương án (a) — container Linux ghim đúng bản Playwright — **ĐÃ CHỌN (`D-405` ①)**

**Base:** `mcr.microsoft.com/playwright:v1.64.1-noble` (tag khớp **chính xác** `@playwright/test 1.64.1`). Ghi digest
(`docker image inspect --format '{{.Id}}'`) + `fc-match` vào bằng chứng.

**Ai chạy:** `ops` dựng/điều khiển container; `qa` sinh + **commit ảnh**; **bộ chạy tự động không cần người bấm**.
**Phép thử chấp nhận:** lần `ci` Linux **đầu tiên** ở `U52-n1` (PR `feat/ui-wp52-ci-linux` → `tich-hop/ui`) phải xanh bước
visual; **đỏ do font/rasterization ⇒ chuyển (b) §3.1.3 và tái sinh đúng một lần**, không `continue-on-error`, không nới
`maxDiffPixelRatio`.

**Vì sao cần image dẫn xuất:** image Playwright chỉ có Node/Chromium, **không** có .NET SDK 10, pnpm 10.22.0, docker CLI.
Cần dựng image dẫn xuất (Dockerfile do `ops` viết ở U52-2, **không** commit vào sản phẩm nếu không cần):

| Thành phần | Cách làm | Ghi chú |
|---|---|---|
| .NET SDK 10.0.400 | `dotnet-install.sh --version 10.0.400` | khớp `global.json`; build + `DbMigrator` trong Linux |
| Node 24 | cài từ tarball/NodeSource **nếu** image có Node < 24 | ghi `node -v`; Next 15 cần ≥ 18.18 nhưng CI dùng 24 |
| pnpm 10.22.0 | `corepack prepare pnpm@10.22.0 --activate` | khớp `ci.yml:133` |
| docker CLI | tải static binary, **không** cần daemon | để `e2e/support/psql.ts:21-42` gọi `docker exec` |
| git, curl, unzip | apt | cần cho checkout/copy |

**Chuẩn bị hạ tầng (trên máy dev, Linux engine):**

1. `docker compose up -d --wait` (Postgres 17 + Redis 7) — **không** dùng DB dev đang tích luỹ.
2. Tạo **DB sạch riêng** trong cùng container, ví dụ `ecommerce_u52`:
   `docker exec ecommerce-postgres psql -U ecommerce -d postgres -c 'CREATE DATABASE ecommerce_u52'`.
3. Container chạy với:
   - `--add-host=host.docker.internal:host-gateway` (Linux engine) hoặc dùng `host.docker.internal` của Docker Desktop;
   - `-v /var/run/docker.sock:/var/run/docker.sock` (để `docker exec` trong `psql.ts` hoạt động);
   - env: `ConnectionStrings__Default=Host=host.docker.internal;Port=5433;Database=ecommerce_u52;Username=ecommerce;Password=…`
     (không ghi mật khẩu vào log/commit), `Redis__Configuration=host.docker.internal:6380`,
     `E2E_PG_CONTAINER=ecommerce-postgres`, `E2E_PG_DATABASE=ecommerce_u52`, `E2E_PG_USER=ecommerce`,
     `E2E_API=http://localhost:54275`, `E2E_WEB=http://localhost:3000`, `E2E_BUSINESS=230222`.
4. **Copy mã nguồn vào container** (không build trên bind mount Windows): `git archive`/`docker cp` **trừ**
   `node_modules`, `.next`, `storybook-static`; làm việc ở `/work`. Lý do: pnpm dùng symlink/hardlink, bind mount Windows
   dễ `EPERM`; copy vào filesystem Linux rồi `docker cp` **chỉ** `__screenshots__`, `axe-summary.json`,
   `axe-matrix-summary.json` + log ra ngoài.
5. `next/font/google` cần **mạng** ở bước `pnpm build` (tải Inter); container phải có mạng hoặc `.next/cache` đã có font.

**Thứ tự chạy trong container (một lượt sinh):**

```bash
cd /work
corepack enable && corepack prepare pnpm@10.22.0 --activate
pnpm install --frozen-lockfile
dotnet build eCommerce.slnx
(cd src/eCommerce.DbMigrator && dotnet run --no-build -c Debug)   # DB sạch ecommerce_u52
pnpm build
pnpm --filter @ecommerce/ui build-storybook
# Image Playwright đã có Chromium đúng 1.64.1; nếu base ubuntu:24.04 thì:
# pnpm --filter @ecommerce/admin-web exec playwright install --with-deps chromium

# 1) sinh toàn bộ 236 ảnh (lượt DUY NHẤT được --update)
pnpm --filter @ecommerce/admin-web exec playwright test \
  -c e2e/visual/playwright.visual.config.ts --update-snapshots
pnpm --filter @ecommerce/admin-web exec playwright test \
  -c e2e/visual/playwright.story.config.ts --update-snapshots

# 2) kiểm 2 lượt sạch (KHÔNG --update)
pnpm --filter @ecommerce/admin-web exec playwright test \
  -c e2e/visual/playwright.visual.config.ts
pnpm --filter @ecommerce/admin-web exec playwright test \
  -c e2e/visual/playwright.story.config.ts
```

**Sao chép ra:** `docker cp <container>:/work/apps/admin-web/e2e/visual/__screenshots__/. apps/admin-web/e2e/visual/__screenshots__/`
(hoặc tar), rồi `docker cp` **thêm** `apps/admin-web/e2e/visual/.run/axe-summary.json` và
`apps/admin-web/e2e/visual/.run/axe-matrix-summary.json`; `git status` trên host. **Không** copy `node_modules`/`.next`/log
rác vào repo.

**Thời gian (đề xuất — cần đo U52-2):** dựng image 5–10 phút (một lần); install + build .NET/Next + DbMigrator cold
15–25 phút, warm 5–10; route 5–8 phút; story 12–20 phút; **một lượt sinh + 2 lượt kiểm ≈ 45–70 phút** (cold),
**35–50 phút** (warm).

**Rủi ro chính:**

| # | Rủi ro | Dấu hiệu | Giảm thiểu |
|---|---|---|---|
| a1 | **Font/rasterization khác `ubuntu-latest`** (image Playwright có bộ font curated khác runner) | CI đỏ dù container xanh; diff tập trung ở chữ | Chấp nhận là rủi ro có ghi; nếu CI đỏ ⇒ chuyển (b) và tái sinh **một** lần |
| a2 | pnpm symlink trên bind mount Windows | `EPERM`/`EINVAL` khi install | Copy repo vào filesystem container (đã quy định) |
| a3 | `docker exec` trong `psql.ts` không có docker CLI/socket | globalSetup đỏ "Không chạy được psql" | Cài docker CLI + mount socket; hoặc dùng (b) |
| a4 | `.NET SDK 10`/Node 24 không có trong image | `dotnet: not found`, `node -v` < 24 | Image dẫn xuất (bảng trên) + ghi phiên bản |
| a5 | `next/font/google` không có mạng | build đỏ ở bước font | Cấp mạng hoặc mount `.next/cache` |
| a6 | DB dev tích luỹ làm ảnh trôi | `#8`/`#16`/`#27` lệch | DB sạch riêng + seed; không dùng DB dev |

#### 3.1.3 Phương án (b) — job `workflow_dispatch` tạm trên `ubuntu-latest` — **DỰ PHÒNG**

**Chỉ dùng khi** `U52-n1` CI Linux đỏ do font/rasterization (phép thử chấp nhận của `D-405` ①), **đúng một lần**; không
phải đường chính. **Bản chất:** thêm **một workflow tạm** (tệp mới, **không** sửa `ci.yml`) chỉ có `on: workflow_dispatch`,
chạy đúng runner `ubuntu-latest` và đúng các bước của job `e2e-playwright` + `build-storybook`, rồi:
- chế độ `sinh`: chạy hai config với `--update-snapshots`, upload `__screenshots__` + log thành artifact;
- chế độ `xac-nhan`: chạy hai config **không** `--update`, `exit 0` là bằng chứng 0 lệch.

**Ràng buộc chưa chứng minh:** `workflow_dispatch` cần tệp workflow có trên **nhánh mặc định `main`** (hoặc người đưa lên
`main` — vùng cấm của agent) và cần **quyền Actions/`gh`**; hiện **chưa chứng minh** chạy được trên nhánh feature. Vì vậy
`D-405` ① không đặt dây chuyền vào năng lực này. Tệp tạm **phải bị xoá** trước U52-4 (một commit riêng) và **không** được
thêm trigger nào ngoài `workflow_dispatch`.

**Khung tối thiểu (để `ops` viết ở U52-2, không phải nội dung cuối):**

```yaml
name: sinh-anh-linux
on:
  workflow_dispatch:
    inputs:
      cheDo:
        type: choice
        options: [sinh, xac-nhan]
        required: true
      lyDo:
        type: string
        required: true
permissions:
  contents: read
jobs:
  sinh-anh:
    runs-on: ubuntu-latest
    timeout-minutes: 90
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { global-json-file: global.json }
      - uses: actions/setup-node@v4
        with: { node-version: '24' }
      - run: docker compose up -d --wait
      - run: |
          corepack enable
          corepack prepare pnpm@10.22.0 --activate
          pnpm install --frozen-lockfile
      - run: dotnet build eCommerce.slnx
      - working-directory: src/eCommerce.DbMigrator
        run: dotnet run --no-build -c Debug
      - run: pnpm build
      - run: pnpm --filter @ecommerce/ui build-storybook
      - run: pnpm --filter @ecommerce/admin-web exec playwright install --with-deps chromium
      - if: inputs.cheDo == 'sinh'
        run: |
          pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots
          pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts --update-snapshots
      - if: inputs.cheDo == 'xac-nhan'
        run: |
          pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts
          pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts
      - if: always()
        uses: actions/upload-artifact@v4
        with:
          name: anh-linux-${{ inputs.cheDo }}-${{ github.sha }}
          retention-days: 30
          path: |
            apps/admin-web/e2e/visual/__screenshots__
            apps/admin-web/e2e/visual/.run/axe-summary.json
            apps/admin-web/e2e/visual/.run/axe-matrix-summary.json
```

- Chạy: `gh workflow run sinh-anh-linux.yml --ref feat/ui-wp52-ci-linux -f cheDo=sinh -f lyDo="U52-2 sinh ảnh Linux"`.
- Tải: `gh run download <run-id> -n anh-linux-sinh-<sha> -D <thư-mục>`; copy **đúng** 236 PNG vào repo; commit bởi `qa`.
- Sau đó chạy lại `cheDo=xac-nhan` để có bằng chứng 0 lệch **trên đúng runner CI**.
- **Thời gian (đề xuất):** 40–60 phút/lượt; hai lượt ≈ **80–120 phút**. **Không** cần Docker-in-Docker, không bind mount,
  không cài .NET/Node thủ công.
- **Rủi ro font:** **thấp nhất** vì đúng `ubuntu-latest` + đúng `playwright install --with-deps chromium` như `ci.yml`.
  Vẫn ghi `ImageOS`/`ImageVersion` (runner image có thể đổi theo thời gian) vào bằng chứng.

#### 3.1.4 So sánh (a) ↔ (b)

| Tiêu chí | (a) container `v1.64.1-noble` | (b) workflow tạm `ubuntu-latest` |
|---|---|---|
| Trung thực với môi trường CI | Cao (cùng Chromium 1.64.1) nhưng **khác bộ font/fontconfig** của runner | **Rất cao** — đúng runner, đúng `--with-deps` |
| Ai chạy được | `ops` trên máy dev (Docker Linux engine) | `ops` soạn tệp + `gh`/ORCH bấm chạy; cần quyền Actions |
| Thời gian | 45–70 phút cold; lặp lại nhanh | 80–120 phút cho 2 lượt; một lượt 40–60 |
| Rủi ro kỹ thuật | symlink pnpm, docker socket, .NET/Node trong image, font parity | artifact tải/giải nén, workflow tạm phải gỡ, ít lặp |
| Chi phí lùi | Xoá image/volume + `git checkout f486072 -- __screenshots__` | Xoá tệp workflow + `git checkout f486072 -- __screenshots__` |
| Khi CI đỏ vì font | Phải làm lại (b) ⇒ **tái sinh lần 2** | Gần như không xảy ra; nếu có, chạy lại `sinh` |

**Đã chốt — `D-405` ①: chọn (a).** `ops` + `qa` sinh 236 PNG bằng container dẫn xuất `mcr.microsoft.com/playwright:v1.64.1-noble`
trên **Linux engine của máy dev**, chạy trên bản sao mã trong filesystem Linux, DB sạch `ecommerce_u52`, mount docker socket;
`qa` commit ảnh. **Phép thử chấp nhận** là lần `ci` Linux đầu tiên ở `U52-n1`: xanh bước visual ⇒ xong; **đỏ do
font/rasterization ⇒ chuyển (b) đúng một lần** (ràng buộc `workflow_dispatch` ở §3.1.3), không `continue-on-error`, không
nới `maxDiffPixelRatio`. (b) không phải đường chính vì chưa chứng minh chạy được trên nhánh feature; (c) = (a)+(b) thừa
hưởng ràng buộc đó.

### 3.2 (2) Dạng bản vá CI

#### 3.2.1 Hai dạng theo `UI-51-ci-patch.md` §3 — **chọn (B), `D-405` ②**

| | (A) Job `ui-cong` — loại | (B) Chỉ bước `11b` trong `cong-15-buoc` — **ĐÃ CHỌN** |
|---|---|---|
| Vị trí | Job mới cuối `jobs:`; `name: ui-cong`; `runs-on: ubuntu-latest`; `timeout-minutes: 50` | Step mới **sau step 10** (gate `-DayDu`), trước step 11 (link) |
| Nội dung | Lặp install/build/**lint**/migrate/Next/storybook/visual + step 11b + bundle + artifact | Đọc `axe-summary.json` (**luôn**: `tong.dem.critical = 0`, `tong.soRouteBoQua = 0`) + `axe-matrix-summary.json` (**khi `07-matrix.spec.ts` có trong cây**: `tong.tongDem.critical = 0`, `tong.soRouteBoQua = 0`); `if: always()`; thiếu tệp bắt buộc ⇒ `exit 2`; vi phạm ⇒ `exit 1` |
| Thời gian thêm/PR | **+25–35 phút** (ước tính bản vá §3) | **~giây** (visual đã chạy trong `-DayDu`) |
| Tín hiệu | Job riêng, số tách khỏi `gate.log`; đỏ độc lập | Nằm trong job 15 bước; số in trong log step 11b |
| Required check | Chỉ người bật trên GitHub (`O2`: hiện **đúng 2** required; **không** tự đổi) | Không đổi tên/required của `cong-15-buoc` |
| Rủi ro | Nhân đôi 20+ phút × **13 PR** của chuỗi; trùng lặp môi trường | Job 30 phút có thể sát trần nếu `-DayDu` phình; không có job riêng để đọc số |
| Đường lùi | `git revert` commit `ci.yml` | `git revert` commit `ci.yml` |

- Bản vá **không** `continue-on-error`, **không** bỏ/nới bước; fail-closed khi thiếu báo cáo (`UI-51-ci-patch` §3).
- Bước `11b` phải chặn `soRouteBoQua > 0` (P3-3): 03-axe `test.skip` khi fixture thiếu có thể thu hẹp audit trong im lặng
  (`UI-51-ci-patch` §5 #6). `axe-summary.json` **luôn** bắt buộc; `axe-matrix-summary.json` **chỉ** khi
  `07-matrix.spec.ts` có trong cây checkout (`D-406` ①) — với `-DayDu` trên nhánh WP < 51, spec vắng nên bước `11b` ghi
  log bỏ qua phần matrix, vẫn fail-closed trên `axe-summary.json`; từ WP-51 trở đi bắt buộc đủ hai tệp (đúng trường
  `tong.tongDem.critical`, **không** phải `tong.dem`).
- **Phạm vi "CI Linux xanh" theo `D-405` ②:** toàn bộ config visual (27 route + axe + i18n/hẹp/br17/pos + `07-matrix` 108
  lượt); **207 ảnh story là cổng tay có bằng chứng**, không phải required check.
- Bundle vẫn là bước `4b-6` của `-DayDu` (`kiem-tat-ca.ps1:448-464`), Linux fail-closed (`D-361`); bản vá không đổi ngưỡng.

#### 3.2.2 Ngưỡng axe — định nghĩa P1

- Trong **bản vá này**, "P1" = **`critical`** (`UI-51-ci-patch` §2 dòng axe, §3 bước 11b). Ngưỡng: `critical = 0` và
  `soRouteBoQua = 0`. `serious/moderate/minor` **ghi nợ**, không chặn.
- `ui-pipeline` §3 định nghĩa **P1 = critical + serious**. Nếu áp định nghĩa đó, **8 `serious`** đang có trên route sáng
  (`UI-51-deploy` §5) sẽ làm đỏ ngay. **WP-52 không đổi định nghĩa/ngưỡng**; muốn P1 = critical+serious phải xử lý 8
  serious trước — ngoài phạm vi, cần `D-xx` mới. Ghi rõ cách gọi trong commit `ci.yml` để người đọc không hiểu nhầm.
- Số đo hiện tại: route axe **0 critical**; story axe `critical = 0` (serious 1/theme ở `BusinessSwitcher`, P2 nợ).
- **Phân biệt hai định nghĩa P1:** cổng CI dùng **P1 = `critical`-only**; `U52-3 a11y` giữ **P1 = critical + serious**
  theo `ui-pipeline` §3.2 — **8 `serious` đang sáng là nợ kế thừa** (P2/chấp nhận), **không phải hồi quy WP-52**; không
  dùng "CI xanh" để kết luận a11y PASS.

#### 3.2.3 Known-red phải nêu (không giấu)

| # | Điều kiện | Hệ quả | Xử lý |
|---|---|---|---|
| 1 | Ảnh chuẩn Windows | Lần Linux đầu có thể đỏ dù mã đúng | Chính WP-52 sinh lại Linux **trước** khi áp; với (B), visual nằm trong **required** `cong-15-buoc` (2 required check theo `O2`), **không** advisory — vì vậy phải backport ảnh trước khi mở PR (§3.3.3-A); chỉ (A) `ui-cong` mới là job riêng/advisory |
| 2 | `D-403` mask badge `#8` | Ảnh `08-inventory-bill.png` đã sinh lại 1 lần | Không đổi ngưỡng/bỏ ca/mask cả hàng tab; gỡ khi DB tất định |
| 3 | `D-335` EPERM `.next/standalone` trên Windows | Máy dev `pnpm build` có thể `exit 1` sau compile | CI Linux xanh; không tắt `standalone` |
| 4 | `D-339` launcher gitignored | **Chỉ đúng (A)** job `ui-cong` (không gọi `kiem-tat-ca`); (B) nằm trong `cong-15-buoc` đã chạy `-DayDu` trên worktree sạch nên không áp | Đo trên worktree sạch; không xoá launcher |
| 5 | `D-334` checker testplan | Nếu thêm `check-agent-artifact -Kind testplan` vào job ⇒ đỏ oan | **Không** thêm bước đó vào bản vá |
| 6 | `07-matrix.spec.ts` skip khi thiếu fixture | Audit thu hẹp im lặng | Bước 11b chặn `soRouteBoQua > 0`; khi spec có mặt, đọc `axe-matrix-summary.json` (`tong.tongDem.critical`, `tong.soRouteBoQua`) |
| 7 | `pnpm-lock.yaml` | Thiếu `--frozen-lockfile` ⇒ pnpm tự sửa | Luôn `pnpm install --frozen-lockfile` trước mọi bước FE |
| 8 | `#8` DB drift | Badge `425` chuẩn vs `525/801` DB dev | Không reset DB trong job; seed tất định là nợ `U42-4`/`U51-n` |

**Đã chốt — `D-405` ② chọn (B) chỉ bước `11b`; `D-406` ① hiệu chỉnh phạm vi tệp** — rẻ, không nhân đôi 20+ phút × 13 PR,
và biến "axe 0 P1" thành hợp đồng ngay trong cổng thật. Bước `11b` **luôn** đọc `axe-summary.json`
(`tong.dem.critical`, `tong.soRouteBoQua`); đọc `axe-matrix-summary.json` (`tong.tongDem.critical`,
`tong.soRouteBoQua`) **khi `07-matrix.spec.ts` có trong cây**; thiếu tệp bắt buộc ⇒ `exit 2`; `critical > 0` hoặc
`soRouteBoQua > 0` ⇒ `exit 1`; spec vắng (WP < 51) ⇒ bỏ qua phần matrix **có ghi log**.

**Phạm vi "CI Linux xanh" (`D-405` ②):** **toàn bộ config visual** (27 route + axe + i18n/hẹp/br17/pos + `07-matrix` 108
lượt); **207 ảnh story** là **cổng tay có bằng chứng** ở U52-2/U52-3, không phải required check. Không được tuyên bố
"toàn bộ 236 PNG được CI Linux kiểm" khi story không vào CI; nếu người muốn story thành cổng CI thì phải có `D-xx` riêng
(thêm thời gian và đổi `ci.yml`).

### 3.3 (3) Kế hoạch PR xếp chồng `tich-hop/ui` → `main`

> ⚠️ **Đã thay bởi `D-407` (người, 03/12/2026):** merge `main` bằng **một PR gộp** sau khi người ký GĐ3; **không** mở 13 PR xếp chồng, **không** backport ảnh. Mục này giữ làm bản ghi.

#### 3.3.1 Tiền đề

1. **Ảnh Linux phải có trong cây của TỪNG nhánh WP**, không chỉ ở `feat/ui-wp52-ci-linux`: làm **backport thác nước**
   dưới→trên ở §3.3.3-A trước khi mở/merge PR. Nếu thiếu, visual của nhánh đó đỏ.
2. **Biên bản người ký GĐ3 là cổng riêng** (`D-405` ③, `D-115` ⑤): `MergeMain` xanh **không** phải bằng chứng ký GĐ3 vì
   `07` ghi "Không có tài liệu feature" ⇒ probe trả `0` **trước** khối kiểm ký (`probe:458-466`, CA13). Cổng c1/c2/c3 ở
   §3.3.3-C phải xanh trước khi merge bất kỳ PR nào.
3. **Không** đổi branch protection; **không** merge `main` bằng agent; **không** force-push nhánh dùng chung (`D-216`).
4. `07` đã có hàng WP-41…WP-52 với "Không có tài liệu feature" ⇒ `Code`/`MergeMain` xanh cho các WP này (CA13).

#### 3.3.2 Bảng 13 PR (thứ tự mở và merge)

| # | WP | Nhánh nguồn (head) | Đỉnh đo `N180` | Base của PR | Commit luỹ kế từ `gd3` | Commit riêng của PR (đo ở U52-n2) |
|---:|---|---|---|---|---:|---:|
| 1 | WP-41 | `feat/ui-wp41-nen` | `9828de0` | `main` | 13 | 13 + **136** GĐ3 = **149**; + **1 commit ảnh** |
| 2 | WP-42 | `feat/ui-wp42-token` | `7e0fbdb` | `feat/ui-wp41-nen` | 28 | 15 + **1 commit ảnh + 1 merge** |
| 3 | WP-43 | `feat/ui-wp43-i18n` | `98ae6cc` | `feat/ui-wp42-token` | 38 | 10 + **1 commit ảnh + 1 merge** |
| 4 | WP-44 | `feat/ui-wp44-primitive` | `6d392e9` | `feat/ui-wp43-i18n` | 53 | 15 + **1 commit ảnh + 1 merge** |
| 5 | WP-44v | `feat/ui-wp44-tham-my` (**alias**) | `befcc92` (**khởi tạo**) | `feat/ui-wp44-primitive` | 70 | 17 + **1 commit ảnh C(44v) + 1 merge** (alias tiến sau backport) |
| 6 | WP-45 | `feat/ui-wp45-bang-loc` | `8b649bf` | `feat/ui-wp44-tham-my` | 93 | 23 + **1 commit ảnh + 1 merge** |
| 7 | WP-46 | `feat/ui-wp46-form` | `d944f22` | `feat/ui-wp45-bang-loc` | 109 | 16 + **1 commit ảnh + 1 merge** |
| 8 | WP-47 | `feat/ui-wp47-thi-diem` | `9aacd06` | `feat/ui-wp46-form` | 137 | 28 + **1 commit ảnh + 1 merge** |
| 9 | WP-48 | `feat/ui-wp48-chuyen-dot-1` | `7d88971` | `feat/ui-wp47-thi-diem` | 151 | 14 + **1 commit ảnh + 1 merge** |
| 10 | WP-49 | `feat/ui-wp49-chuyen-dot-2` | `7bc0182` | `feat/ui-wp48-chuyen-dot-1` | 176 | 25 + **1 commit ảnh + 1 merge** |
| 11 | WP-50 | `feat/ui-wp50-pos` | `2bc865b` | `feat/ui-wp49-chuyen-dot-2` | 196 | 20 + **1 commit ảnh + 1 merge** |
| 12 | WP-51 | `feat/ui-wp51-quan-tri` | `f486072` (= `origin/tich-hop/ui`) | `feat/ui-wp50-pos` | 212 | 16 + **1 commit ảnh + 1 merge** |
| 13 | WP-52 | `feat/ui-wp52-ci-linux` | HEAD sau U52-4 | `feat/ui-wp51-quan-tri` | 212 + N | N + **1 merge** (0 ảnh mới) |

- Cột "commit riêng" = hiệu hai cột luỹ kế **+ 1–2 commit ảnh/merge** của backport thác nước (§3.3.3-A); số chính xác
  **đo ở U52-n2** sau khi backport, không đoán. Dùng để kiểm `git log --oneline origin/main..origin/<head>` **trước** merge.
  **PR-1** là ngoại lệ: base `main` nên diff gồm **136 commit `gd3`** + 13 WP-41 = **149** (đo `N180`) + 1 commit ảnh.
- **Tập ảnh mỗi nhánh:** C(n) = `git ls-files apps/admin-web/e2e/visual/__screenshots__` tại tip nhánh n; **có thể < 236** vì
  story sinh dần từ WP-42; BR-08 áp theo C(n), không áp 236 cho nhánh trung gian.
- **WP-44v alias:** `git branch feat/ui-wp44-tham-my befcc92` rồi push; **không** đổi tên/force-push/xoá
  `feat/ui-wp44v-tham-my` (giữ làm bằng chứng). Alias **khởi tạo** tại `befcc92`, sau backport thác nước tiến thêm **một
  commit ảnh-only `C(44v)`** (§3.3.3-A); nhánh `feat/ui-wp44v-tham-my` **giữ nguyên `befcc92`**; `befcc92` là **tổ tiên**
  của alias (kiểm bằng `git merge-base --is-ancestor`, BR-12). `Suy-WpTuChuoi` trả **`null`** cho
  `feat/ui-wp44v-tham-my` và **`44`** cho alias; `07` hàng WP-44 "Không có tài liệu feature" ⇒ cổng xanh. **Không** gộp
  WP-44 và WP-44v thành một PR (mất lịch sử thẩm mỹ).
- **WP-52** base là `feat/ui-wp51-quan-tri` (đang = `f486072` = `origin/tich-hop/ui`); không mở PR gộp `tich-hop/ui` → `main`.

#### 3.3.3 Quy trình: backport ảnh thác nước → merge bottom-up + retarget

**A. Backport ảnh Linux vào cây từng nhánh WP (trước khi mở/merge PR)** — `D-405` ③ (i), P1 #1:

1. **(b1)** Trên `feat/ui-wp52-ci-linux`: làm đúng thứ tự BR-07/§4.1 6b–9 — **sinh** 236 PNG → kiểm mốc **`236 M`** + so
   **tập đường dẫn** (§7) → **commit 236 PNG (một commit ảnh-only)** → chạy **2 lượt sạch** (không `--update`) route + story
   → `git status` ảnh **rỗng** (commit **trước** 2 lượt sạch, không đặt commit sau).
2. **(b2)** Với **n = 41…51**, tăng dần; **chèn chặng 44v giữa n = 44 và n = 45** (gạch đầu dòng cuối):
   - xác định **tập ảnh đang track C(n)** tại tip nhánh n (`git ls-files …/__screenshots__`); C(n) **có thể < 236** vì story
     sinh dần từ WP-42;
   - copy đè từ `wp52` các đường dẫn **trùng** (không thêm đường dẫn mới);
   - chạy visual + story; **tái sinh cục bộ** (`--update-snapshots` giới hạn đúng ca/tệp lệch do mã WP tip đó). "Thiếu"
     nghĩa là đường dẫn **đã có trong C(n)** nhưng lệch/không khớp; test có đường dẫn **chưa có trong C(n)** ⇒ **đỏ, dừng**
     — **không** `--update` để sinh đường dẫn mới (BR-08);
   - commit **đúng C(n)** — không thêm đường dẫn mới, không xoá đường dẫn cũ; BR-08 áp theo C(n);
   - chạy **2 lượt sạch** (không `--update`) + `git status` ảnh **rỗng**.
   - **(b2b — chặng 44v, giữa n = 44 và n = 45)** chuỗi thật `wp44 → alias(44v) → wp45`: trước hết merge **`wp44 →
     alias`** (`--no-ff`) để alias nhận commit ảnh của cha; **rồi** tái sinh cục bộ trên **alias** `feat/ui-wp44-tham-my`
     (như b2) và **commit `C(44v)`** (tập ảnh đang track của alias); **rồi** merge **`alias → wp45`** (`--no-ff`).
     `feat/ui-wp44v-tham-my` **giữ nguyên `befcc92`** làm bằng chứng; alias tiến khỏi `befcc92` đúng **một** commit ảnh +
     một merge (nhận `wp44`).
3. **(b3)** Trước khi sang nhánh kế, **merge `wp(n)` vào `wp(n+1)`** bằng `git merge --no-ff` (không rebase/force-push) để
   commit ảnh của cha là **tổ tiên** của con; nếu không, retarget PR sẽ xung đột đúng các tệp ảnh. **Quy ước xung đột khi
   `git merge --no-ff` cha→con:** xung đột **trong** `apps/admin-web/e2e/visual/__screenshots__/` ⇒ lấy **ours** (nhánh
   con) để giữ giao diện WP con, rồi b2 tái sinh cục bộ; xung đột **ngoài** thư mục đó ⇒ **dừng, báo ORCH** (không tự
   resolve).
4. **(b4)** Lặp tới `wp51`, rồi **merge `wp51` vào `wp52`** (`--no-ff`); `wp52` đã có ảnh, kiểm byte khớp `C51`; nếu byte
   **không khớp** ⇒ **dừng, không merge (PR-13)**, đo lại nguồn dữ liệu (cùng DB sạch `ecommerce_u52`) trước khi tiếp;
   PR-13 chỉ còn docs/CI.
5. **Hệ quả:** PR-1 **+1 commit ảnh**; **PR-2…12 +1 ảnh +1 merge** (gồm **PR-5 WP-44v**: alias khởi tạo tại `befcc92` rồi
   tiến thêm `C(44v)`); PR-13 **+1 merge (0 ảnh mới)**. Chứng minh bằng 2 log lượt sạch/nhánh + `git status` rỗng + tập
   tái sinh **⊆ C(n)**.

**B. Mở và merge PR bottom-up**

1. Mở **cả 13 PR** theo bảng (base đúng cột; head **đã có ảnh của nhánh** sau bước A).
2. Merge **PR-1** (WP-41) vào `main` khi: `ci` xanh, `cong-tai-lieu` (`MergeMain`) xanh, **cổng ký GĐ3 riêng xanh** (mục C),
   người duyệt.
3. **Retarget PR-2** từ `feat/ui-wp41-nen` sang `main` (Edit base). Trước merge, kiểm
   `git log --oneline origin/main..origin/<head-n>` = đúng số commit riêng đã khai ở bảng (+ ảnh/merge); lớn hơn ⇒ **dừng**.
4. Merge; **sau** merge kiểm `git merge-base --is-ancestor origin/<head-n> origin/main` = `0`, rồi mới kiểm head kế tiếp.
   Lặp cho PR-3…PR-13.
5. **Không** merge PR nào khi `ci` đỏ, `cong-tai-lieu` đỏ, **cổng ký GĐ3 đỏ**, hoặc diff vượt WP của nó.
6. Sau PR-13, `main` chứa toàn bộ chuỗi; `tich-hop/ui` giữ nguyên làm nhánh tích hợp; ký biên bản đóng chuỗi `ui-2`.

**C. Cổng người/máy cho biên bản GĐ3 (P1 #3, `D-405` ③)**

- `MergeMain` trả `0` **trước** khối kiểm ký khi `07` ghi "Không có tài liệu feature" (`probe:458-466`, CA13) ⇒ **xanh
  không phải bằng chứng ký GĐ3**. Cổng riêng ở U52-n2:
  - (c1) `git log --format=%B e481094..9828de0 | grep -oE '\b[A-Z]{2,4}-[0-9]{3}\b' | sort -u` (bỏ dương tính giả) để
    **gợi ý** mã GĐ3 trong PR-1 — **không** phải danh sách chốt;
  - (c1') danh sách mã GĐ3 **chốt = hợp ba nguồn**: (i) mã ở c1, (ii) mã của các WP < 41 trong `07` mục `### WP-15+`,
    (iii) mã trong `docs/bien-ban-tam-duyet-gd3-*`; danh sách chốt lấy từ **(ii)+(iii)**, c1 chỉ là gợi ý — mục đích chống
    **âm tính giả**: mã GĐ3 không xuất hiện trong commit message vẫn phải có chữ ký, nếu chỉ quét `%B` thì cổng ký có thể
    **xanh thiếu**;
  - (c2) mỗi mã phải có dòng `Đã duyệt` + `Người ký` khác rỗng trong `docs/bien-ban-duyet-gd3-*-<ngày>.md`;
  - (c3) chỉ merge PR-1 khi **mọi** mã đạt; thiếu ⇒ **không merge PR-1**; ghi rõ trong biên bản/deploy doc rằng
    `cong-tai-lieu` hiện tại **không** làm việc đó (bổ sung vào probe là nợ có chủ `ops`, việc riêng, không chặn U52).
- **PR-1 mang 136 commit GĐ3** là hệ quả topology (`main` ⊂ `gd3` ⊂ `wp41`); không tách PR `tich-hop/gd3` → `main` được vì
  nhánh không mang `wp-NN` mà diff đụng mã nguồn ⇒ `Kiem-KhongSuyDuocWp` trả **`1`** (diff chạm mã nguồn) hoặc **`2`**
  (không xác định diff), chỉ `0` khi diff chỉ tài liệu (`probe:420-438`). Ghi rõ trong mô tả PR-1.

**Đã chốt — `D-405` ③: chọn (i)** đúng bảng 13 PR + alias + backport thác nước + retarget bottom-up; lý do: tôn trọng
`D-404` ②/D-216, giữ lịch sử từng WP, cổng tài liệu suy được WP, không phải viết lại lịch sử.

---

## 4. Hành vi

### 4.1 Runbook U52-2 (sinh ảnh Linux)

**Điều kiện tiên quyết:**

1. Nhánh `feat/ui-wp52-ci-linux` tại đúng commit sẽ đo; `pnpm install --frozen-lockfile` xanh.
2. `docker compose up -d --wait` (Postgres 17 + Redis 7) — **DB sạch riêng** cho lượt sinh (không dùng DB dev).
3. `dotnet build eCommerce.slnx` xanh (build trong container — `D-405` ① đã chọn (a)).
4. `.next/BUILD_ID` và `packages/ui/storybook-static/index.json` tồn tại **trước** khi chạy visual.
5. Quyền: `qa` ghi `apps/admin-web/e2e/**` (ảnh); `ops` ghi `tools/*.ps1`/`docs/ops/**`/`.github/**`; **không** ai sửa
   `apps/admin-web/{app,components}` trong hàng này.

**Thứ tự (một lượt sinh + một commit ảnh + hai lượt kiểm):**

```text
0. Ghi môi trường: node -v · pnpm -v · dotnet --version · pnpm --filter @ecommerce/admin-web exec playwright --version · docker digest · fc-match
1. DB sạch: tạo database riêng + DbMigrator (migrate + seed)
2. pnpm install --frozen-lockfile
3. dotnet build eCommerce.slnx
4. pnpm build
5. pnpm --filter @ecommerce/ui build-storybook
6. LƯỢT SINH: route --update-snapshots → story --update-snapshots   (DUY NHẤT)
6b. KIỂM MỐC: git status --porcelain __screenshots__/ = đúng 236 dòng `M` (không A/D/tệp lạ)
    → so TẬP ĐƯỜNG DẪN với DANH SÁCH 236 đường dẫn (§7; git ls-tree -r f486072 --
      apps/admin-web/e2e/visual/__screenshots__) — KHÔNG phải manifest hash (manifest SHA-256
      sinh SAU lượt sạch 2 để phục vụ BR-15) → COMMIT 236 PNG (một commit ảnh-only)
7. LƯỢT SẠCH 1: route (không --update) → story (không --update)
8. LƯỢT SẠCH 2: route (không --update) → story (không --update)
9. git status --porcelain apps/admin-web/e2e/visual/__screenshots__/   (sau lượt 2 phải RỖNG)
10. Đếm 236 + manifest SHA-256 + lưu log 3 lượt + axe-summary.json + axe-matrix-summary.json
```

**Cách chứng minh 0 lệch:** bước 6b chốt `236 M` rồi **commit ảnh** trước khi kiểm; hai lượt 7–8 đều `exit 0`; giữa hai
lượt có thể chèn **một** lượt E2E (8 luồng, hoặc đúng spec `03-nhap-kho.spec.ts` như `D-403` ④) để chứng minh ảnh không
phụ thuộc dữ liệu lượt trước; sau lượt 8 `git status` ảnh **rỗng**. Nếu lượt 7 xanh, lượt 8 đỏ ⇒ ảnh còn phụ thuộc dữ
liệu/thời gian ⇒ **dừng**, tìm mask hẹp (chỉ khi có `D-xx`), không `--update` để xanh. Trên nhánh WP trung gian, thay
`236` bằng **|C(n)|** và lặp quy trình backport §3.3.3-A.

### 4.2 Khi ảnh đổi ngoài danh sách

- `git status` có tệp ngoài **C(n)** (nhánh đích: 236) — hoặc tệp mới, hoặc `.png` lạ ⇒ **đỏ**: dừng, không commit ảnh
  đó, báo ORCH kèm `git status`, ảnh expected/actual và tên ca.
- Ảnh lệch do **dữ liệu** (ngày, số đếm, `runId`) ⇒ áp recipe mask/style **hẹp** đã có (`D-337`/`D-338`/`D-364`/`D-385`/`D-386`/
  `D-403`/`D-408`/`D-409`) **test-only**, ghi testplan; không mask toàn cục, không đổi ngưỡng.
- Ảnh lệch do **giao diện thật** ⇒ đặc tả WP phải có ảnh đó trong danh sách + `D-xx`; ngoài ra **đỏ**.
- Không bao giờ “sửa” bằng `--update` toàn bộ hoặc `test.skip`.

### 4.3 Khi chạy lại sau thay đổi mã

- Thay đổi **không** chạm giao diện ⇒ chạy lại 2 lượt sạch; ảnh phải 0 đổi.
- Thay đổi **chạm giao diện** trong cùng WP-52 ⇒ phải có trong danh sách ảnh dự kiến đổi (cập nhật §7 + `D-xx`), rồi mới
  tái sinh đúng ảnh đó; không tái sinh cả bộ để tiện.
- Sau U52-4, mọi thay đổi UI mới thuộc WP khác; WP đó phải tự khai danh sách ảnh.

### 4.4 Khi CI đỏ sau U52-n1

- Phân loại: (i) mã/test thật; (ii) môi trường (font/runner); (iii) báo cáo thiếu. Ghi log + ảnh diff.
- (ii) ⇒ chuyển phương án (b) §3.1.3, tái sinh **một** lần, cập nhật manifest; **không** `continue-on-error`.
- (iii) ⇒ sửa thứ tự bước/đường dẫn trong workflow, không nới ngưỡng.

---

## 5. Nội dung

### 5.1 Lệnh, biến, đường dẫn, phiên bản

| Hạng mục | Giá trị / lệnh | Nguồn |
|---|---|---|
| Cài FE | `pnpm install --frozen-lockfile` | `ci.yml:134`; `K-10` |
| Lint | `pnpm -r --if-present lint` | `UI-51-ci-patch` §2 |
| Build .NET | `dotnet build eCommerce.slnx` (CI dùng `-v m --no-incremental` cho cổng) | `ci.yml:166` |
| Migrate/seed | `(cd src/eCommerce.DbMigrator && dotnet run --no-build -c Debug)` | `ci.yml:178-180` |
| Build Next | `pnpm build` | `ci.yml:135` |
| Storybook | `pnpm --filter @ecommerce/ui build-storybook` | `kiem-tat-ca.ps1:403` |
| Chromium | `pnpm --filter @ecommerce/admin-web exec playwright install --with-deps chromium` | `ci.yml:142` |
| Ảnh route | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts` | `01` §18.5; `kiem-tat-ca.ps1:847-848` |
| Ảnh story | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts` | `playwright.story.config.ts`; `UI-50-testplan` §4 |
| Tái sinh (một lượt) | thêm `--update-snapshots` vào **hai** lệnh trên | BR-06 |
| Ảnh chuẩn | `apps/admin-web/e2e/visual/__screenshots__/` | 2 config |
| Báo cáo axe route | `apps/admin-web/e2e/visual/.run/axe-summary.json` — trường `tong.dem.critical` | `03-axe.spec.ts:35` |
| Báo cáo axe matrix | `apps/admin-web/e2e/visual/.run/axe-matrix-summary.json` — trường `tong.tongDem.critical` | `UI-51-ci-patch` §3; `07-matrix.spec.ts:280-286` |
| Báo cáo axe story | `apps/admin-web/e2e/visual/.run/axe-story-*-summary.json` | `.run/` hiện có |
| Cổng đầy đủ | `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` | `ci.yml:207` |
| Bundle | `pwsh -File tools/kiem-ngan-sach-bundle.ps1` | `kiem-tat-ca.ps1:456` |
| E2E 8 luồng | `pwsh -File tools/e2e.ps1` | `ci.yml:371` |
| Cổng tài liệu | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code|MergeMain` | `cong-tai-lieu.yml:41` |
| Image container | `mcr.microsoft.com/playwright:v1.64.1-noble` | đo `N180` |
| Playwright | `1.64.1` | `pnpm-lock.yaml:1241,5500` |

### 5.2 Thông điệp lỗi (fail-closed)

| Tình huống | Thông điệp / mã | Xử lý |
|---|---|---|
| Thiếu `axe-summary.json` (**luôn** bắt buộc) | `KHONG THAY … — harness axe khong chay, khong ket luan xanh` · `exit 2` | Chạy lại visual; không bỏ bước |
| `07-matrix.spec.ts` **có mặt** mà thiếu `axe-matrix-summary.json` | `KHONG THAY … — harness matrix khong chay` · `exit 2` | Chạy lại config visual; không bỏ bước |
| `07-matrix.spec.ts` **vắng** (WP < 51) nên không có `axe-matrix-summary.json` | log `… 07-matrix.spec.ts vang — bo qua matrix …`; vẫn fail-closed trên `axe-summary.json` | **Không** phải lỗi (hợp đồng matrix chưa tồn tại); từ WP-51 trở đi bắt buộc đủ hai tệp |
| `critical > 0` hoặc `soRouteBoQua > 0` | `DO: co N vi pham P1 (critical)` / `DO: N route bi bo qua` · `exit 1` (route: `tong.dem.critical`; matrix: `tong.tongDem.critical`; **cả hai**: `tong.soRouteBoQua`) | Sửa a11y/fixture hoặc ghi nợ có `D-xx`; không nới ngưỡng |
| Ảnh lệch ngoài danh sách | Playwright `toHaveScreenshot` fail + `git status` tệp lạ | Dừng, báo ORCH; không `--update` |
| Thiếu `.next/BUILD_ID` / Host DLL | `Thieu: …` · `exit 2` | Build đúng SHA; không chế BUILD_ID |
| Thiếu `storybook-static` | `THIẾU build tĩnh … — chạy build-storybook trước` (`storybook-server.mjs:42-45`) | Build storybook |
| Sai phiên bản Playwright | log `Version` ≠ `1.64.1` | Dùng đúng lockfile/image; không tự nâng |
| `git status` ảnh sau lượt 2 ≠ rỗng | danh sách tệp | Ảnh còn phụ thuộc dữ liệu/thời gian ⇒ dừng, tìm mask hẹp |

**Yêu cầu chuyển tiếp `UI-52-testplan` (U52-3):** testplan **phải** có ca **negative control** "matrix có 1 `critical` ⇒
`exit 1`" (đọc đúng `tong.tongDem.critical`), cùng ca "thiếu `axe-summary.json` ⇒ `exit 2`" và ca "spec vắng ⇒ bỏ qua
matrix có ghi log". Tệp `UI-52-testplan.md` (thư mục `docs/tests/`) **chưa tồn tại** ở `U52-1` — đây là **yêu cầu**,
`qa` dựng ở `U52-3` và chứng minh bằng `tools/agents/negative-control.ps1` (đỏ → xanh).

### 5.3 Bằng chứng cần lưu

1. **Manifest 236 dòng** `sha256sum` của mọi PNG (đường dẫn tương đối + hash), sinh **sau** lượt sạch 2 để phục vụ
   BR-15. Lưu ý: bước **6b** so với **danh sách 236 đường dẫn** (§7 /
   `git ls-tree -r f486072 -- apps/admin-web/e2e/visual/__screenshots__`), **không phải** manifest hash — ở 6b manifest
   chưa tồn tại.
2. **Đếm:** 236 tổng · 29 non-story · 207 story; `git ls-files` khớp.
3. **Phiên bản:** `node -v`, `pnpm -v`, `dotnet --version`,
   `pnpm --filter @ecommerce/admin-web exec playwright --version`, digest image + `fc-match` (container), log tái sinh cục
   bộ từng nhánh WP.
4. **Log:** lượt sinh (`--update`), lượt sạch 1, lượt sạch 2; `axe-summary.json` + `axe-matrix-summary.json`.
5. **Môi trường:** digest image (a) hoặc run id `sinh`/`xac-nhan` (b); `git status --porcelain` cuối cùng.
6. **`git status --porcelain`** cuối cùng: đúng tập ảnh trong danh sách, không tệp lạ.

---

## 6. API / tham số

### 6.1 Biến môi trường

| Tên | Mặc định | Dùng ở | Ghi chú |
|---|---|---|---|
| `E2E_API` | `http://localhost:54275` | `e2e/support/env.ts:8` | Host API; `webServer` tự bật |
| `E2E_WEB` | `http://localhost:3000` | `env.ts:7` | `next start` |
| `E2E_BUSINESS` | `230222` | `env.ts:9` | route `/{business}` |
| `E2E_ADMIN_EMAIL` / `E2E_ADMIN_PASSWORD` | seed dev | `env.ts:12-13` | không ghi vào log |
| `E2E_PG_CONTAINER` | `ecommerce-postgres` | `env.ts:21`; `psql.ts:26` | phải khớp tên container |
| `E2E_PG_USER` / `E2E_PG_DATABASE` | `ecommerce` | `env.ts:22-23` | DB sạch riêng khi sinh ảnh |
| `ConnectionStrings__Default` | dev | Host | DB sạch `ecommerce_u52` khi sinh |
| `Redis__Configuration` | dev | Host | 6380 khi dùng dev |
| `STORY_PORT` | `6106` | `playwright.story.config.ts:19` | cổng harness story, **không** phải env ứng dụng |
| `ASPNETCORE_URLS` | `http://localhost:54275` | `playwright.config.ts:73` | do config đặt |
| `NH_VISUAL` | — | **không có trong code** | docs cũ nhắc; config hiện gọi bằng `-c`, không đọc env này |

### 6.2 Cổng

| Cổng | Dịch vụ | Ghi chú |
|---:|---|---|
| 3000 | `next start` | `webServer` thứ 2 |
| 54275 | Host API | `webServer` thứ 1 |
| 5432 / **5433** | PostgreSQL | CI mặc định 5432; dev 5433 (đo `N180`) |
| 6379 / **6380** | Redis | CI mặc định 6379; dev 6380 |
| 6106 | harness story | tránh 6006 của `storybook dev` |

### 6.3 Tham số Playwright (cố định — không đổi)

- `maxDiffPixelRatio: 0.001` · `animations: "disabled"` · `caret: "hide"` · `scale: "css"` ·
  `viewport 1440×900` · `deviceScaleFactor: 1` · `locale vi-VN` · `timezoneId Asia/Ho_Chi_Minh` · `fullPage: false`.
- `snapshotPathTemplate: "{testDir}/../__screenshots__/{arg}{ext}"` — **không** hậu tố nền tảng (`D-331`).
- `workers: 1`, `fullyParallel: false`; route `reuseExistingServer: true`, story server Node built-in.

### 6.4 Cái **không** hỗ trợ (trong WP-52)

- Không có bộ ảnh thứ hai `*-win32.png`/`*-linux.png`; không đổi `snapshotPathTemplate`.
- Không `--update` trong cổng kiểm; không `test.skip`/`continue-on-error`; không nới ngưỡng.
- Không chạy `windows-latest` để “khớp ảnh Windows” (trái `D-331`, mất Docker Linux).
- Theo `D-405` ②, story là **cổng tay có bằng chứng**; thêm vào CI phải có `D-xx` mới.
- Không đổi branch protection, không merge `main`, không sửa `ci.yml` trong hàng `U52-1`.
- Không dùng DB dev tích luỹ để sinh ảnh; không reset DB dev.

---

## 7. Danh sách ảnh dự kiến đổi

**Khẳng định:** danh sách ảnh dự kiến đổi của WP-52 = **toàn bộ 236 PNG** trong
`apps/admin-web/e2e/visual/__screenshots__/` tại commit **`f486072`** (`origin/tich-hop/ui`, bộ Windows). Đây là **căn cứ
duy nhất** để `qa`
chấp nhận khác biệt ảnh ở `U52-3`; ảnh ngoài danh sách đổi ⇒ **đỏ**.

### 7.1 29 ảnh route (27 route + 2 `en-*`)

`02-login.png` · `03-dashboard.png` · `04-product-item.png` · `05-product-inventory.png` · `06-order-manage.png` ·
`07-order-detail.png` · `08-inventory-bill.png` · `09-inventory-bill-new.png` · `10-inventory-bill-detail.png` ·
`11-inventory-bill-print.png` · `12-pos-bill.png` · `13-pos-bill-list.png` · `14-pos-return.png` · `15-print-bill.png` ·
`16-customer-list.png` · `17-customer-detail.png` · `18-settings-staff.png` · `19-report-revenue.png` ·
`20-report-inventory.png` · `21-promotion.png` · `22-promotion-new.png` · `23-promotion-detail.png` · `24-templates.png` ·
`25-templates-new.png` · `26-template-detail.png` · `27-notifications-queue.png` · `28-notifications-batches.png` ·
`en-02-login.png` · `en-03-dashboard.png`.

### 7.2 207 ảnh story

Toàn bộ tệp khớp `story-*.png` (207 tệp) trong cùng thư mục. Tập chính xác lấy bằng:

```bash
git ls-tree -r --name-only f486072 -- apps/admin-web/e2e/visual/__screenshots__ | grep 'story-.*\.png$'
```

Manifest §5.3 phải liệt kê đủ **207** dòng; không dùng danh sách “khoảng” trong testplan.

### 7.3 Lý do và quy ước tái sinh

- **Lý do:** ảnh Windows được render bằng Chromium trên Windows; Linux dùng FreeType/rasterization khác ⇒ **mọi** ảnh có
  thể đổi byte (kể cả khi bố cục/màu không đổi). Vì vậy cả 236 nằm trong danh sách, không chỉ 27 route. Một số ảnh có thể
  trùng byte; điều đó **không** làm ảnh ra khỏi danh sách.
- **Quy ước:** tái sinh **đúng đường dẫn cũ**, không hậu tố; một bộ duy nhất trong repo; nền tảng ghi ở manifest, không ghi
  ở tên tệp (`D-331`; `playwright.visual.config.ts:41-42`).
- **Giới hạn:** không tạo tệp mới, không xoá tệp, không đổi tên; trên nhánh đích (`feat/ui-wp52-ci-linux`), `git status`
  chỉ được có `M` trên đúng 236 đường dẫn. Trên nhánh WP trung gian, áp theo **C(n)** (§3.3.3-A) — có thể < 236.
- **QA U3:** chỉ chấp nhận khác biệt trong 236 ảnh này (nhánh đích) / trong C(n) (nhánh trung gian); khác biệt ngoài
  danh sách hoặc ảnh mới ⇒ **đỏ**, dừng, báo ORCH.
  `37` là số **kế hoạch** của Nhanh, không phải số route đã dựng (`01` §7.3; `00-kiem-ke` §2.4); không dùng 37 để mở rộng
  danh sách.

---

## Quyết định đã chốt — `D-405` ①/②/③

> Ba câu (1)(2)(3) **đã chốt** tại `D-405`; mục này ghi lựa chọn + rủi ro + chi phí lùi. Không còn câu mở.

### Q1 — Sinh 236 ảnh chuẩn Linux → **chốt (a)**, `D-405` ①

- **Chốt (a):** `ops` + `qa` sinh **236 PNG** bằng container dẫn xuất từ
  `mcr.microsoft.com/playwright:v1.64.1-noble` trên **Linux engine máy dev**; chạy trên bản sao mã trong filesystem Linux
  (không bind mount Windows), DB sạch `ecommerce_u52`, mount docker socket; `qa` commit ảnh. **Lần `ci` Linux đầu tiên ở
  `U52-n1` là phép thử chấp nhận**; đỏ do font/rasterization ⇒ chuyển (b) **đúng một lần**, không nới ngưỡng.
- **Vì sao không (b) làm đường chính:** `workflow_dispatch` cần tệp trên **nhánh mặc định `main`** (hoặc người đưa lên
  `main` — vùng cấm của agent) và cần quyền Actions/`gh`; **chưa chứng minh** chạy được trên nhánh feature. (c) = (a)+(b)
  thừa hưởng ràng buộc đó.
- **Rủi ro (a):** font/fontconfig khác runner ⇒ CI đỏ ⇒ một lượt (b); symlink pnpm/Docker socket/`next/font` mạng.
- **Chi phí lùi:** `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` + xoá image/volume `ecommerce_u52`;
  0 dữ liệu/0 migration.

### Q2 — Dạng bản vá CI và ngưỡng axe → **chốt (B)**, `D-405` ②

- **Chốt (B):** chỉ thêm **một step `11b`** ngay sau step 10 (`-DayDu`) trong `cong-15-buoc`; `if: always()`,
  `shell: pwsh`; **luôn** đọc `axe-summary.json` (`tong.dem.critical = 0`, `tong.soRouteBoQua = 0`) và đọc
  `axe-matrix-summary.json` (`tong.tongDem.critical = 0`, `tong.soRouteBoQua = 0`) **khi `07-matrix.spec.ts` có trong
  cây** (`D-406` ①); thiếu tệp bắt buộc ⇒ `exit 2`, vi phạm ⇒ `exit 1`; spec vắng ⇒ bỏ qua matrix **có ghi log**. Không
  `continue-on-error`, không thêm job, không đổi tên/required check; người áp ở `U52-n1`, **một commit riêng**.
- **Phạm vi CI xanh:** toàn bộ config visual (27 route + axe + i18n/hẹp/br17/pos + `07-matrix` 108 lượt); **207 ảnh story**
  là cổng tay có bằng chứng, không phải required check.
- **P1:** cổng CI dùng **`critical`-only**; `U52-3 a11y` giữ **critical + serious** — 8 `serious` sáng là **nợ kế thừa**,
  không phải hồi quy WP-52.
- **Rủi ro:** job 30 phút sát trần nếu `-DayDu` phình. **Chi phí lùi:** `git revert` một commit `ci.yml`.

### Q3 — PR xếp chồng → **chốt (i)**, `D-405` ③

- **Chốt (i):** 13 PR theo bảng §3.3.2 + alias `feat/ui-wp44-tham-my` **khởi tạo** tại `befcc92` (sau backport tiến thêm
  một commit ảnh `C(44v)`; `feat/ui-wp44v-tham-my` giữ `befcc92`) + **backport ảnh Linux vào cây từng
  nhánh WP** theo thác nước dưới→trên (`merge --no-ff` cha vào con, không rebase/force-push), rồi merge bottom-up +
  retarget base về `main`; người mở/merge PR, agent không mở/merge PR base `main`.
- **Hệ quả:** PR-1 +1 commit ảnh; PR-2…12 +1 ảnh +1 merge; PR-13 +1 merge (0 ảnh mới); mỗi nhánh giữ đúng tập ảnh đang
  track (có thể < 236). Số commit chính xác đo ở `U52-n2`.
- **Cổng GĐ3:** là cổng **người/máy riêng** (c1/c2/c3 ở §3.3.3-C), **không** dựa `MergeMain`.
- **Rủi ro:** PR-1 lớn (149 commit + 1 ảnh); 13 lần CI; quên retarget ⇒ merge vào nhánh WP không vào `main`; backport sai
  tập C(n) ⇒ visual nhánh đỏ. **Chi phí lùi:** đóng PR, `git revert` từng commit ảnh/merge trên từng nhánh WP; không
  force-push; 0 dữ liệu/0 migration.

---

*(Hết đặc tả. Mọi số chưa đo ghi "đề xuất/cần đo ở U52-2"; không số nào ở đây được coi là bằng chứng thay cho log.)*

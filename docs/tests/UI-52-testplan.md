# Testplan `UI-52` — Sinh 236 ảnh chuẩn Linux + bản vá CI + kế hoạch merge `tich-hop/ui` → `main`

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/11-ci-linux.md` §1.4 (BR-01…BR-15), §3.1 (cách sinh ảnh Linux),
  §4.1 (runbook U52-2), §5.3 (bằng chứng cần lưu), §7 (danh sách 236 ảnh). SRS là tài liệu **kiến trúc/triển khai**,
  §1.4 **có** mã `BR-` nên checker testplan đối chiếu được (khác `UI-51`/`D-334`).
- **SRS thứ hai (hàng `U52-b3`, N189):** `docs/ui/12-bundle.md` §1.4 (**`BUNDLE-BR-01…12`**), §3.6 (bảng trước/sau),
  §7 (**route/CI 0 ảnh**; **story 4 ảnh empty** re-baseline `D-413`). Bằng chứng của đặc tả bundle ghi dưới nhãn
  **`BUNDLE-BR-xx`** ở **§6** để không trùng dải `BR-01…BR-15` của `11-ci-linux.md` (§1).
- **Nhánh:** `feat/ui-wp52-ci-linux` · **Phiên:** `N185` (§1–§5, hàng `U52-3`) + **`N189` (§6, hàng `U52-b3`)** · **hàng:** `U52-3` (`loai=ui`, chuỗi `ui-2`,
  `docs/agents/bang-phien-ui-2.md`) gồm `qa` (tệp này) · `a11y` (`docs/reviews/UI-52-a11y.md` — **VERDICT: PASS · P1=0**)
  · `rev` (báo cáo `UI-52-review.md`, cùng hàng `U52-3` — chưa có ở thời điểm QA viết tệp này).
- **Phiên `N191` (§7, hàng `U52-b4`):** `D-414` đổi `BR-08` perf sang **median ≤ 16,7 ms VÀ max ≤ 25 ms** (p95 theo dõi,
  không chặn) + E2E ⑥ + seed E2E chạy lại được. QA chỉ sửa harness perf + seed; `fe` vá `OrderActions.tsx`.
- **Quyết định áp:** `D-405` ① (sinh 236 ảnh bằng container Linux ghim `playwright 1.64.1`; lần CI Linux đầu ở `U52-n1`
  là phép thử chấp nhận) · `D-405` ② (CI kiểm toàn bộ config visual; **207 ảnh story là cổng tay có bằng chứng**,
  không phải required check) · `D-406` ① (đọc `axe-matrix-summary.json` đúng trường `tong.tongDem`) · `D-407`
  (merge `main` bằng **một PR gộp** `tich-hop/ui` → `main` sau khi người ký GĐ3 — thay `D-405` ③/`D-406` (2)(3)) ·
  `D-408` (mask `main table thead` ca `#5`, test-only) · `D-409` (style ép bề rộng `<select name="warehouseId">`
  ca `#13`, test-only) · `D-413` (giữ vá bỏ `padding` trùng của `.ui-datatable__empty`; re-baseline **hẹp 4 ảnh story empty**,
  route/CI **0 ảnh**).
- **Phạm vi tầng (K-06):** WP **hạ tầng CI + ảnh chuẩn**, **0** domain rule, **0** app service, **0** endpoint/DTO mới,
  **0** migration, **0** dòng mã sản phẩm. Tầng Domain/Application/API `200·401·403` **không áp dụng**. Tầng đo phiên này:
  visual route (92 ca) · visual story (386 ca) · axe route (27 route) · axe matrix (108 lượt = 27 × {sáng,tối} × {vi,en})
  · E2E Playwright (8 luồng) · cổng tài liệu + negative control.
- **Nguồn số đo (ghi trung thực):** các lượt visual/axe/E2E do **ORCH chạy** trong `N185` và **`N189`**; QA **chỉ đọc
  log/artefact** (`artifacts/agents/sinh-anh-linux/run/N185-*`, `artifacts/agents/n189/…`, `/work/.logs/n189d-*` trong
  container `u52-sinh-anh`, `axe-summary.json`, `axe-matrix-summary.json`, `e2e-n185*.log`,
  `artifacts/agents/u52/manifest-sha256.txt`) và chạy lại **các lệnh nhẹ** (`git status`, `git diff`, đếm tệp, phiên bản).
  Không có dòng nào dưới đây nhận QA đã chạy Playwright/axe nặng.
- **Số đo story CUỐI (sau `D-413`):** bằng chứng story cũ (lượt 386/386 dùng `packages/ui/storybook-static` build **trước**
  khi mã `U52-b2` vào `/work`) **không hợp lệ** và đã được thay bằng: **build lại storybook từ mã cuối** (bỏ barrel + vá CSS)
  → **2 lượt story sạch liên tiếp `386/386` (14,7m và 13,7m), exit 0** sau re-baseline hẹp **4 ảnh story empty** (`D-413`).

## 1. Phủ BR

- **Tổng BR của SRS §1.4: 15** · có **≥ 1 bằng chứng thật: 15** · 🟢 đo đạt: **9** (BR-01…BR-09) · 🟡 chưa đủ/khác SRS:
  **1** (BR-15) · 👤 kế hoạch / việc người `U52-n1`/`U52-n2`: **5** (BR-10…BR-14; BR-14 có tài liệu đường lùi, chạy thử là
  việc người).
- **Mốc N184 vs N185:** mốc **`236 M`** khi sinh + **2 lượt sạch liên tiếp route (92×2) + story (386×2)** là **N184**
  (`docs/ops/UI-52-deploy.md` §5). **N185** chạy lại **1 lượt route + 1 lượt story sạch** (92/386, exit 0) và xác nhận
  `git status` ảnh **rỗng**; không nhận N185 là lượt sinh mới.

| BR (SRS §1.4) | Nội dung ngắn | Bằng chứng THẬT (tệp · lệnh · số đo) | Tầng | Trạng thái |
|---|---|---|---|---|
| **BR-01** | Bộ ảnh Linux đủ **236 PNG** = 29 non-story (27 route + `en-02`, `en-03`) + 207 `story-*`; không thiếu/thừa | **QA đếm lại N185:** `find apps/admin-web/e2e/visual/__screenshots__ -name '*.png' \| wc -l` = **236**; `git ls-files … \| grep -c '\.png$'` = **236**; `artifacts/agents/u52/manifest-sha256.txt` = **236 dòng**, trong đó `grep -c 'story-'` = **207** (⇒ 29 non-story). Ảnh sinh/commit ở `N183`/`N184` (deploy doc §3.1) | Ảnh chuẩn (đếm) | 🟢 |
| **BR-02** | Mọi ảnh sinh/kiểm bằng **Linux + `@playwright/test` đúng 1.64.1** | Image `ecommerce-sinh-anh-linux:u52` (`sha256:0d0045e2…`) trên nền `mcr.microsoft.com/playwright:v1.64.1-noble` (`sha256:2f05f8a7…`); `fc-match` = `wqy-zenhei.ttc` (deploy doc §2). **QA chạy:** `pnpm --filter @ecommerce/admin-web exec playwright --version` = **1.64.1**. Log các lượt N185 đều chạy trong container `/work`; không PNG nào ngoài bộ Linux sau `f486072` (BR-08) | Môi trường đo | 🟢 |
| **BR-03** | Ảnh **story** cũng sinh/kiểm trên Linux; 207 `story-*.png`; bộ story **2 lượt sạch** exit 0; nếu không vào CI phải ghi "cổng tay" | **Số đo CUỐI (sau `D-413`, N189):** **build lại storybook từ mã cuối** (bỏ barrel `U52-b2` + vá CSS) — log `n189d-storybook-build.log` kết `Storybook build completed successfully`; `--update` hẹp **4 ảnh story empty** — log `n189d-story-update.log` = **8 passed (23.9s)** (chỉ 4 tệp `story-pat-*` được `re-generated, writing actual`); rồi **2 lượt sạch liên tiếp** `/work/.logs/n189d-story-r1.log` = **386 passed (14.7m) exit 0**, `n189d-story-r2.log` = **386 passed (13.7m) exit 0**. Lượt story cũ ở N184/N185 (13,5–13,6m) dùng storybook build **trước** `U52-b2` ⇒ **không dùng làm bằng chứng cuối**. Story **không vào CI** — ghi rõ "cổng tay có bằng chứng" tại `docs/ops/UI-52-deploy.md` §7 (`D-405` ②) | Story visual | 🟢 |
| **BR-04** | **Không đổi phép đo**: diff 2 config + `support/manhinh.ts` so `f486072` **rỗng**; §6.3 giữ nguyên | **QA chạy N185:** `git diff --stat f486072 -- apps/admin-web/e2e/visual/playwright.visual.config.ts apps/admin-web/e2e/visual/playwright.story.config.ts apps/admin-web/e2e/visual/support/manhinh.ts` = **rỗng**. Đọc file: `VIEWPORT {1440,900}` (`playwright.visual.config.ts:24`), `maxDiffPixelRatio: 0.001` (`:52`), `locale vi-VN`, `timezoneId Asia/Ho_Chi_Minh`, `deviceScaleFactor: 1` — không đổi | Cấu hình visual | 🟢 |
| **BR-05** | Không bỏ ca/không nới ngưỡng: config visual **92** ca, story **386**; không `test.skip`/`fixme`; `maxDiffPixelRatio 0.001`; `specs/**` chỉ đúng **2 hunk** `#5`/`#13` | **N185:** route `--list` = **92** (log `N184-qa-list.log:94`; ORCH đo lại N185 = 92), `92 passed (6.6m)`; story `--list` = **386** (số lịch sử N185; số cuối sau `D-413` ở §6.3). **QA chạy:** `git diff --stat f486072 -- …/specs …/specs-story` = `01-tinh.spec.ts` **1 tệp +6 dòng**; `git diff … \| grep -c "test.skip\|fixme"` = **0**; `maxDiffPixelRatio 0.001` còn nguyên. 2 hunk đúng `D-408` (`#5` mask `thead`) + `D-409` (`#13` style `<select>`) | Visual config | 🟢 |
| **BR-06** | `--update-snapshots` chỉ một lượt sinh của U52-2, giới hạn thư mục ảnh; mọi lượt kiểm sau **không** `--update` | Lượt sinh đầy đủ **duy nhất** ở `N183` (`-CheDo Chay -Phase sinh`, deploy doc §3). `N184` sinh lại **hẹp đúng 1 ảnh** `13-pos-bill-list.png` theo `D-409` (deploy doc §5.1; **không** `--update` toàn bộ). **N185:** `N185-route-round1.log`/`N185-story-round1.log` là lượt **sạch, không `--update`** (`92 passed`/`386 passed`, exit 0) | Runbook visual | 🟢 |
| **BR-07** | Sau sinh: `git status` = **đúng 236 `M`**, commit ảnh-only, 2 lượt sạch route + 2 lượt story exit 0; sau lượt 2 `git status` **rỗng** | **N184:** mốc **236 `M`** trước commit, commit ảnh-only, 4 lượt sạch (route #1/#2 92×2, story #1/#2 386×2) exit 0 (deploy doc §5). **QA chạy N185:** `git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__/` = **0 dòng**; N185 route/story exit 0 ⇒ không phát sinh ảnh đổi | Visual + git | 🟢 |
| **BR-08** | Danh sách ảnh dự kiến đổi = **đúng 236 PNG của `f486072`**; chỉ `M`, không `A`/`D`; tập đường dẫn = danh sách §7 | **QA chạy N185:** `git diff --name-status f486072 -- …/__screenshots__` = **163 `M`**, **0 `A`/`D`** (73 ảnh byte-identical, đúng §7.3); tập track = **236** = manifest **236** dòng; **0 tệp ngoài danh sách**. Ở mốc sinh (`N184`) `git status` có **236 `M`** (deploy doc §3.1/§5) | Ảnh chuẩn | 🟢 |
| **BR-09** | Axe **P1 = 0**: `axe-summary.json` `tong.dem.critical = 0` **và** `tong.soRouteBoQua = 0`; `axe-matrix-summary.json` `tong.tongDem.critical = 0` **và** `tong.soRouteBoQua = 0` (khi `07-matrix.spec.ts` có mặt) | `artifacts/agents/sinh-anh-linux/run/axe-summary.json` (`taoLuc 2026-12-04T03:58:19.398Z`): `tong.dem = {critical:0, serious:8, moderate:2, minor:4}`, `soRouteQuet=27`, `soRouteBoQua=0`, `boQua=[]`. `axe-matrix-summary.json` (`04:01:54.788Z`): `tong.tongDem = {critical:0, serious:20, moderate:8, minor:16}`, `soLuot=108`, `soRouteBoQua=0`, `soLuotBoQua=0`. `07-matrix.spec.ts` có trong cây ⇒ **bắt buộc cả hai tệp**, cả hai đều có. `a11y` kết luận **P1=0 · PASS** | Axe route + matrix | 🟢 |
| **BR-10** | Bản vá CI đúng `D-405` ② + `D-406` ①: **chỉ** thêm step `11b` sau step 10, fail-closed, **một commit riêng do người** | **Kế hoạch / việc người `U52-n1`** — chưa áp. **QA chạy:** `git diff --stat f486072 -- .github/workflows/ci.yml` = **rỗng** (bản vá chưa có trên nhánh); `docs/ops/UI-52-deploy.md` §7 ghi rõ đây là việc người ở `U52-n1`, không phải required check/không đổi branch protection. **Không nhận đã đạt** | CI workflow (người) | 👤 |
| **BR-11** | Kế hoạch PR + head/base + kiểm merge; **không** PR gộp `tich-hop/ui` → `main` | **Kế hoạch / việc người `U52-n2`.** SRS §1.4 viết theo `D-405` ③ (13 PR xếp chồng), nhưng **`D-407` đã thay** bằng **một PR gộp** `tich-hop/ui` → `main` sau khi ký GĐ3 (decisions.md dòng `D-407`). Vì vậy dòng BR-11 phải đọc kèm `D-407`; **không** nhận đã đạt ở phiên QA | PR/merge (người) | 👤 |
| **BR-12** | Nhánh nguồn suy được WP (regex `wp-NN`), alias `feat/ui-wp44-tham-my`, `feat/ui-wp44v-tham-my` giữ `befcc92` | **Kế hoạch / việc người `U52-n2`** (kiểm `probe-cong-tai-lieu.ps1` trên từng nhánh). Ghi chú: `D-407` bỏ backport ảnh vào từng nhánh WP nên phần "backport thác nước" không còn áp; alias/`befcc92` vẫn là bằng chứng lịch sử. **Không** nhận đã kiểm ở phiên này | Nhánh/alias (người) | 👤 |
| **BR-13** | Biên bản người ký GĐ3 là **cổng riêng**, `MergeMain` trả 0 **không** phải bằng chứng ký; danh sách mã = hợp 3 nguồn; thiếu ⇒ không merge | **Kế hoạch / việc người `U52-n2`.** **QA kiểm sự tồn tại:** hiện chỉ có `docs/bien-ban-duyet-gd3-wp17-2026-11-28.md`; **chưa có** biên bản GĐ3 ngày 2026-12-03 (tên tệp `bien-ban-duyet-gd3-2026-12-03.md`, nháp ở `artifacts/agents/gd3-ky/` theo `D-407` ②) và chưa có biên bản CI của UI-2. Không dùng `MergeMain` xanh thay chữ ký. **Không nhận đã đạt** | Cổng người (GĐ3) | 👤 |
| **BR-14** | Đường lùi đo được: khôi phục bộ Windows, gỡ workflow tạm, `git revert` `ci.yml`; ghi cả ba vào `UI-52-deploy.md` | Đường lùi ghi đủ 3 mục tại `docs/ops/UI-52-deploy.md` §6 (`git checkout f486072 -- …/__screenshots__`; dọn image/container; `git revert` commit ảnh/`D-408`/`D-409`; không force-push, không đổi branch protection). **Chạy thử là việc người** khi cần (lùi phá hủy); QA chỉ đọc lệnh | Tài liệu vận hành | 👤 |
| **BR-15** | Bằng chứng đầy đủ: manifest **236 dòng**, phiên bản, digest + `fc-match`, 2 log lượt sạch, log sinh, log tái sinh cục bộ từng nhánh; lưu ở `UI-52-deploy.md` + `UI-52-testplan.md` | Manifest **236 dòng** (`artifacts/agents/u52/manifest-sha256.txt`); phiên bản node `v24.16.0` · pnpm `10.22.0` · dotnet `10.0.400` (trong image; host QA `10.0.404`) · playwright `1.64.1`; digest image + `fc-match` (deploy doc §2); 2 log lượt sạch route/story (deploy doc §5; log N185 liệt kê ở §3). **Thiếu đúng 1 hạng mục:** "log tái sinh cục bộ từng nhánh" — **N/A** vì `D-407` bỏ backport từng nhánh; không phải lỗi che giấu | Bằng chứng | 🟡 |

**Kết luận §1:** 15/15 BR có ít nhất một bằng chứng thật; **không** BR nào bị bỏ trống. Các BR 👤 là **kế hoạch/việc người
`U52-n1`/`U52-n2`** theo SRS (`D-407`), **không** được tính là đã đạt trong phiên QA.

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau (đo `N185`; mốc 2 lượt sạch `N184`) | Ghi chú |
|---|---|---|---|
| Domain invariant | 0 | 0 | không áp dụng (0 mã sản phẩm) |
| Application | 0 | 0 | không áp dụng |
| API `200·401·403` | 0 | 0 | không áp dụng (0 endpoint/DTO) |
| Migration / schema | 0 | 0 | 0 `.cs`, 0 migration (QA chạy `git diff --stat f486072 -- packages apps/admin-web/app apps/admin-web/components apps/admin-web/lib src test shared` = **rỗng**) |
| **Visual route** (config visual) | 92 | **92 ca · 92 passed (6.6m) · exit 0** | `N185-route-round1.log`; `--list` = **92**; N184 có thêm 2 lượt 92/92 |
| **Visual story** | 386 | **386 ca · 2 lượt sạch 386/386 (14,7m · 13,7m) · exit 0 sau `D-413`** | `/work/.logs/n189d-story-r1.log`, `n189d-story-r2.log`; `--list` = **386**; N184/N185 là số lịch sử (storybook cũ), thay bằng §6.3 |
| **E2E Playwright** (8 luồng) | 8 | **8/8 passed (53.4s) · exit 0** | lượt 2 trên DB sạch mới; lượt 1 **7/8** do ca ⑥ flaky có sẵn — ghi ở §3.4/§4 |
| **Axe route** | 27 route | **27 route · critical 0 · soRouteBoQua 0** | `axe-summary.json` |
| **Axe matrix** | 108 lượt | **108 lượt · critical 0 · soRouteBoQua 0 · soLuotBoQua 0** | `axe-matrix-summary.json`, trường `tong.tongDem` |
| **Negative control** | — | **2 ca: đỏ (exit 1) → xanh (exit 0)** | `NC-UI52-1` + `NC-UI52-2`, mục `## Negative control` |

- **0 ca mới, 0 test bị nới:** phiên QA **không** sửa test/spec/ngưỡng. Bằng chứng: `git diff f486072 -- …/specs`
  chỉ **+6 dòng** (2 hunk `D-408`/`D-409` test-only, có từ U52-2); **0** dòng `test.skip`/`fixme` mới;
  `maxDiffPixelRatio 0.001` giữ nguyên; **0** dòng mã sản phẩm đổi.
- **Số ca không giảm:** route 92→92; story 386→386; E2E 8→8.
- **N189 (`U52-b3`, hàng bundle):** số ca đo trên container Linux ghi ở **§6.3** — bundle **9/9** · route **92/92** ·
  story **2 lượt sạch 386/386 (14,7m/13,7m)** · E2E **8/8** · axe route **27** · axe matrix **108** · Vitest `packages/ui`
  **893/893**. Story cuối chạy sau **build lại storybook** + re-baseline hẹp **4 ảnh story empty** (`D-413`).
  **Không ca nào bị nới/bỏ**: không `test.skip`/`fixme` mới, **không `--update` toàn bộ** (duy nhất một lượt `--update` hẹp
  4 ảnh story theo `D-413`), `maxDiffPixelRatio 0.001` giữ nguyên.

## 3. Cổng đã đo phiên `N185` (04/12/2026)

> Ghi chú nguồn: các lượt dưới đây do **ORCH chạy**; QA đọc log/artefact và **kiểm lại các lệnh nhẹ** ở §3.6.
> Không có lệnh nặng nào do QA chạy lại.

### 3.1 Visual route — sạch, không `--update`

```bash
# Log: artifacts/agents/sinh-anh-linux/run/N185-route-round1.log
# Exit: artifacts/agents/sinh-anh-linux/run/N185-route-round1.exit  -> 0
#   ... 92 passed (6.6m)
#   [ma-tran] 108 lượt · bỏ qua 0 route · ghi .../axe-matrix-summary.json
#   [ma-tran] P1 (critical+serious)=20
```

- **`--list` = 92** (ORCH đo cùng phiên; tệp `N184-qa-list.log:94` cho cùng config: `Total: 92 tests in 8 files`).
- Không có `--update-snapshots` trong log.

### 3.2 Visual story — sạch, không `--update`

```bash
# Log: artifacts/agents/sinh-anh-linux/run/N185-story-round1.log
# Exit: artifacts/agents/sinh-anh-linux/run/N185-story-round1.exit  -> 0
#   [axe-story] đã quét 5 story · TỔNG {"critical":0,"serious":2,"moderate":15,"minor":0}
#   [axe-story-primitives] GỘP {"critical":0,"serious":21,...}
#   ... 386 passed (13.6m)
```

- Story là **cổng tay có bằng chứng** (`D-405` ②), không phải required check; đã ghi tại `UI-52-deploy.md` §7.
- **Lưu ý lịch sử:** lượt `N185` trên chạy **trước** `U52-b2` (N188) và dùng storybook build thời điểm đó; **không** dùng làm
  bằng chứng cuối cho mã hiện tại. Số đo cuối (build lại storybook + 2 lượt 386/386 sau `D-413`) ở **§6.3**.

### 3.3 Axe route + matrix

```text
axe-summary.json        (taoLuc 2026-12-04T03:58:19.398Z)
  phamVi 27 route (19 tĩnh + 8 động) · boQua=[] · soRouteQuet=27 · soRouteBoQua=0
  tong.dem = critical 0 · serious 8 · moderate 2 · minor 4 · soViPham 14
axe-matrix-summary.json (taoLuc 2026-12-04T04:01:54.788Z)
  soLuot=108 · soRouteBoQua=0 · soLuotBoQua=0
  tong.tongDem = critical 0 · serious 20 · moderate 8 · minor 16 · p1 20
  theoToHop: light-vi(0/8/2/4) light-en(0/8/2/4) dark-vi(0/2/2/4) dark-en(0/2/2/4)
axe-en-summary.json     (taoLuc 2026-12-03T05:11:40.822Z — CŨ HƠN, kế thừa)
  2 route · 0/0/0/0 · soViPham 0
```

- `soRouteBoQua = 0` và `soLuotBoQua = 0` ⇒ không route/lượt nào bị bỏ qua audit.
- `serious` còn lại là **nợ kế thừa** (xem §4), không phải P1 do WP-52 (`a11y` PASS · P1=0).

### 3.4 E2E Playwright — ghi trung thực cả 2 lượt

```text
Lượt 1 — DB ecommerce_u52_n185 (log e2e-n185.log):
  06-doi-trang-thai-don.spec.ts:38  expect(getByText("Chờ/Đang xác nhận")).toBeVisible()  -> timeout 15s
    dù toast 'Đã chuyển sang "Chờ xác nhận"' đã hiện; retry đỏ do seed trùng khoá
    (IX_OrdOrders_TenantId_Number, E2E-DH-20261204035225500)
  => 1 failed · 7 passed (1.2m) · exit 1
Lượt 2 — DB sạch mới ecommerce_u52_n185b (log e2e-n185-r2.log):
  => 8 passed (53.4s) · exit 0
```

- Lượt 1 **không bị che**: ca ⑥ là **flaky có sẵn** (đã ghi ở `docs/tests/UI-51-testplan.md` §2 "⑥ flaky có sẵn").
  Số đo dùng làm bằng chứng cổng E2E là **lượt 2 = 8/8**, kèm ghi chú lượt 1 = 7/8.

### 3.5 Negative control

- `NC-UI52-1`: đột biến **1 pixel viewport** `900 → 901` tại `apps/admin-web/e2e/visual/playwright.visual.config.ts:24`
  ⇒ ca `#3 dashboard` **lệch kích thước ảnh ⇒ đỏ** (exit 1) → khôi phục → **xanh** (exit 0), `KET QUA: DAT`.
  Chi tiết dòng bằng chứng ở mục `## Negative control`.
- `NC-UI52-2` (hàng `U52-b3`, N189): hồi quy **thứ tự CSS empty-state** → **#20** đỏ do CSS (new 332850 vs old 294022 px), **#16/#21**
  đỏ do dữ liệu/ảnh chuẩn (54707/415651 px **y hệt** old/new) → `ds` bỏ padding + DB sạch → **92/92 xanh**;
  chi tiết ở mục `## Negative control` và §6.4 mục 5–6.

### 3.6 QA kiểm lại bằng lệnh nhẹ (chạy thật trong phiên này)

```bash
git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__/   # 0 dòng
find apps/admin-web/e2e/visual/__screenshots__ -name '*.png' | wc -l   # 236
git ls-files apps/admin-web/e2e/visual/__screenshots__ | grep -c '\.png$'  # 236
wc -l artifacts/agents/u52/manifest-sha256.txt                          # 236
grep -c 'story-' artifacts/agents/u52/manifest-sha256.txt              # 207
git diff --stat f486072 -- <2 config visual + support/manhinh.ts>      # rỗng (BR-04)
git diff --stat f486072 -- …/specs …/specs-story                        # 01-tinh.spec.ts | 6 ++++++ (BR-05)
git diff f486072 -- …/specs | grep -c "test.skip\|fixme"                # 0
git diff --name-status f486072 -- …/__screenshots__ | cut -c1 | sort | uniq -c  # 163 M (BR-08)
git diff --stat f486072 -- packages apps/admin-web/{app,components,lib} src test shared  # rỗng
git diff --stat f486072 -- .github/workflows/ci.yml                    # rỗng (BR-10 chưa áp)
pnpm --filter @ecommerce/admin-web exec playwright --version           # 1.64.1
node -v                                                                # v24.16.0
pnpm -v                                                                # 10.22.0
dotnet --version                                                       # 10.0.404 (host; image ghi 10.0.400)
cat artifacts/agents/sinh-anh-linux/run/N185-route-round1.exit         # 0
cat artifacts/agents/sinh-anh-linux/run/N185-story-round1.exit         # 0
```

### 3.7 Checker testplan (chạy thật)

```bash
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan \
  -Path docs/tests/UI-52-testplan.md -Srs docs/ui/11-ci-linux.md
# Kiem artifact [testplan]: docs/tests/UI-52-testplan.md
# INFO BR trong SRS=15 · chua co trong testplan=0
# KET QUA: DAT
# exit 0
# (console Git Bash hiển thị dấu `·` thành `�` do mã hoá; nội dung dòng không đổi)
```

### 3.8 Cổng tài liệu (QA chạy thật)

```bash
pwsh -File tools/kiem-link-tai-lieu.ps1      # PASS — 0 tham chieu chet · 493 tệp .md · exit 0
node tools/check-mermaid.mjs .               # Tổng: 214 khối mermaid · lỗi: 0 · exit 0
```

## 4. Nợ / rủi ro (không tự sửa — chuyển ORCH / chủ sở hữu)

1. **Story là cổng tay (`D-405` ②).** 207 ảnh story / 386 ca **không** vào CI, không phải required check; bằng chứng là
   2 lượt sạch `N184` + 1 lượt xác nhận `N185` (`386 passed`). Muốn đưa story vào CI phải có `D-xx` mới; không được
   tuyên bố "toàn bộ 236 PNG được CI Linux kiểm".
2. **Axe serious là nợ kế thừa, không hạ ngưỡng.** Route **8 serious** (light/vi) + matrix **20 serious** (light-vi 8,
   light-en 8, dark-vi 2, dark-en 2) — gốc `color-contrast` (nợ token `UI-41 F-03`/`UI-47 A-02`/`UI-48 A-02`) và
   `scrollable-region-focusable` (`DataTable`, `UI-41 F-04`). Chủ `ds`/`ux`/`fe`; giữ ngưỡng AA; `a11y` xếp **P2**,
   **P1=0**. Không dùng "CI xanh" thay kết luận a11y.
3. **Ca E2E ⑥ `06-doi-trang-thai-don` flaky có sẵn.** Lượt 1 `N185` = 7/8 (timeout 15 s + retry đỏ do seed trùng khoá),
   lượt 2 trên DB sạch mới = 8/8. Không sửa test trong WP này (0 dòng mã/test sản phẩm); nợ chủ `fe`/`qa` của WP UI
   sau, cần seed/dọn DB theo `runId` thay vì khoá cố định.
4. **Cổng nhẹ `tools/kiem-tat-ca.ps1` có thể đỏ do môi trường (Y1).** Tiền lệ `U52-2`: 62/63 do 3 launcher bị gitignore,
   57/57 khi ẩn 3 launcher (`docs/agents/bang-phien-ui-2.md` dòng `U52-2`). QA **không** chạy `-DayDu` phiên này; nếu ORCH
   chạy và đỏ, ghi số thật + lý do môi trường, **không** tắt cổng/nới ngưỡng.
5. **CI Linux lần đầu ở `U52-n1` là phép thử chấp nhận.** Nếu đỏ do font/rasterization ⇒ chuyển phương án (b) §3.1.3 và
   tái sinh **đúng một** lần (`D-405` ①); **không** `continue-on-error`, không nới `maxDiffPixelRatio`.
6. **DB/Redis phiên này:** E2E lượt 1 dùng `ecommerce_u52_n185` (log `psql`), lượt 2 + negative control dùng
   `ecommerce_u52_n185b` (runner `artifacts/agents/nc-ui52-run.ps1`); Redis cổng **6380**, db riêng (runner dùng
   `defaultDatabase=14`; ORCH ghi db13/14 cho các lượt). **Không** xoá DB cũ/dùng chung DB dev, **không** `FLUSHALL db0`.
7. **Nợ CSS sản phẩm có chủ (từ `D-409`):** `.ui-input{width:100%}` lấn `w-[200px]` của `<select>` trong flex; khi CSS cố
   định bề rộng select (hoặc `packages/ui`) ⇒ **gỡ** dòng `style` ca `#13` + sinh lại đúng `13-pos-bill-list.png`
   (`UI-52-deploy.md` §5.1). Tương tự `D-408` gỡ mask `thead` ca `#5` khi DB tất định (`U42-4`/`U51-n`).
8. **BR-15 thiếu "log tái sinh cục bộ từng nhánh"** — **N/A** do `D-407` bỏ backport; các hạng mục còn lại (manifest 236,
   phiên bản, digest/`fc-match`, 2 log lượt sạch, log sinh) đều có. Không bịa log cho đủ chữ.
9. **Giới hạn vai:** QA không sửa mã/test/spec/ngưỡng; không chạy lại Playwright/axe nặng; `rev`/`a11y` giữ verdict riêng,
   testplan này **không** thay verdict của họ.

## Negative control
| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-04 | NC-UI52-1 | apps/admin-web/e2e/visual/playwright.visual.config.ts:24 | doi 1 pixel viewport 900->901 (phep do BR-04) => anh lech kich thuoc => do | pwsh -File artifacts/agents/nc-ui52-run.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-05 | NC-UI52-2 | packages/ui/src/patterns/DataTable/DataTable.css:170 (`.ui-datatable__empty { padding: var(--space-8) var(--space-4) }`) | thu tu nap CSS sau bo barrel (U52-b2): padding `space-8` (32px) thang `.ui-table__td` (8px) => o bang rong cao **97px** vs **49px** baseline (anh huong tat dinh ca #20) | container `u52-sinh-anh`, cung DB: `n189-old-visual3.log` (ma cu `7bd290d`) vs `n189-new-visual3b.log` (ma moi) | #16 = **54707px** va #21 = **415651px** Y HET old/new (du lieu/anh chuan, KHONG do U52-b2); #20 old **294022** -> new **332850** px (+38828, tat dinh, do thu tu CSS) => exit 1 (do) -> `ds` bo padding -> DB sach `n189d` route **92/92** exit 0 (xanh) |
| 2026-12-06 | NC-UI52-B7-1 | tools/probe-cong-tai-lieu.ps1:738 | empty WP list guard disabled => CA18 must red | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-06 | NC-UI52-B7-2 | tools/probe-cong-tai-lieu.ps1:766 | one red WP ignored => CA17 must red | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-06 | NC-UI52-B7-3 | tools/probe-cong-tai-lieu.ps1:579 | empty-signer guard disabled => CA26 must red | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-06 | NC-UI52-B7-4 | tools/probe-cong-tai-lieu.ps1:633 | case-insensitive branch => CA19 Tich-Hop must red | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-06 | NC-UI52-B7-5 | tools/probe-cong-tai-lieu.ps1:671 | malformed dot silently ignored => CA23 must red | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-06 | NC-UI52-B8-1 | apps/admin-web/lib/navigation.ts:57 | bo dieu kien pathname, luon hard-nav (`if (true)`) => ca "pathname da doi => KHONG goi assign" phai do | cd apps/admin-web && pnpm vitest run test/navigation.test.ts | exit: cho ORCH chay sau commit (du kien 1 -> khoi phuc -> 0) |
| 2026-12-06 | NC-UI52-B8-2 | apps/admin-web/e2e/support/api.ts:125 | bo kiem ma 0003, nuot moi 403 (`return status === 403`) => ca "403 ma KHAC => false" phai do | cd apps/admin-web && pnpm vitest run test/tao-kho-idempotent.test.ts | exit: cho ORCH chay sau commit (du kien 1 -> khoi phuc -> 0) |

- **Công cụ:** `tools/agents/negative-control.ps1` (ORCH chạy) trên tệp **đã commit**; lệnh test hẹp chạy ca `#3 dashboard`
  trong container `u52-sinh-anh` (copy `playwright.visual.config.ts` đã đột biến vào `/work`), runner
  `artifacts/agents/nc-ui52-run.ps1`.
- **Nhóm luật phủ:** **phép đo ảnh** (`BR-04`/`BR-05`) — đột biến **thật** đổi viewport 1 px làm ảnh khác kích thước
  ⇒ so ảnh **phải đỏ**; khôi phục ⇒ **phải xanh**.
- **Kết quả:** **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**, `KET QUA: DAT`; ngày `2026-12-04`, mã `NC-UI52-1`.
- **Khôi phục:** sau khi chạy, `git status`/`git diff` xác nhận `playwright.visual.config.ts` về nguyên trạng (không còn
  dòng `901`); §3.6 đọc lại config cho `1440×900`.
- **NC-UI52-2 — hồi quy thứ tự CSS empty-state (N189, hàng `U52-b3`):**
  - **Nhóm luật phủ:** phép đo ảnh + giữ baseline DOM (BUNDLE-BR-09) — `.ui-datatable__empty` là `TableCell` đồng thời mang
    `.ui-table__td`; khi bỏ barrel đổi **thứ tự nạp CSS**, khai báo `padding: var(--space-8)` (32px) **thắng** padding ô bảng
    (8px) ⇒ ô rỗng cao **97 px** thay vì **49 px** baseline. Ảnh hưởng **tất định** là ca **#20 `report/inventory`**; #16/#21
    đỏ vì **dữ liệu/ảnh chuẩn**, không do U52-b2 (xem đối chứng dưới).
  - **Đỏ (mã mới):** `visual-fail/.last-run.json` và `visual-fail2/.last-run.json` = `status: failed`, **3 failed**;
    `n189-visual-retry3.log` và `n189-new-visual3b.log` đều **3 failed** (#16/#20/#21), trong đó **#20 lệch 332850 px** ⇒ **exit 1**.
  - **Đối chứng mã cũ `7bd290d` cùng DB (`n189-old-visual3.log`):** **cả 3 ca #16/#20/#21 đều đỏ trước khi vá**;
    **#16 = 54707 px** và **#21 = 415651 px** — **Y HỆT** giữa mã cũ và mã mới ⇒ do **dữ liệu/ảnh chuẩn**, **không** do U52-b2;
    **#20: mã cũ 294022 px vs mã mới 332850 px (+38828 px, tất định)** ⇒ **do thứ tự CSS** của U52-b2. (`n189-old-visual20b.log`
    chỉ còn #20 khi chạy riêng — củng cố #20 là ca do CSS.)
  - **Xanh (khôi phục):** `ds` bỏ khai báo `padding` khỏi `.ui-datatable__empty` (`DataTable.css:170`) ⇒ DB sạch mới
    `ecommerce_u52_n189d`: `n189d-visual-route.log` = **92 passed (8.1m) · exit 0**, **không** `--update`; tại lượt route đó
    `git status __screenshots__` rỗng (sau re-baseline story `D-413` chỉ còn đúng 4 `M` story — §6.3).
  - **Kết quả:** **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**; ngày `2026-12-05`, mã `NC-UI52-2`. Bằng chứng: `artifacts/agents/n189/`
    (`visual-fail/`, `visual-fail2/`, `visual-old/`, `host-norm.txt`/`container-norm.txt`, log nêu trên).
  - **Khôi phục chứng minh:** `git diff` chỉ còn fix **bỏ padding** (không còn `padding: var(--space-8)` trong `.ui-datatable__empty`);
    thay đổi này đang ở **cây làm việc** (`git status` = ` M packages/ui/src/patterns/DataTable/DataTable.css`) — ORCH phải commit
    cùng WP (§6.4 mục 6).
  - **`D-413` không phải "re-baseline cho xanh":** sản phẩm/route giữ **49 px**, **0 px lệch** so baseline `7bd290d` (padding ô
    `8/20` px của `.ui-table__td`); baseline story cũ (~80 px, `--space-8`) là **outlier do Vite**, không phải chuẩn sản phẩm.
    `D-413` chỉ cho re-baseline **hẹp 4 ảnh story empty** (cổng tay `D-405` ②) để đưa story về đúng trạng thái sản phẩm —
    **không** đụng ảnh route/CI, **không** đổi `maxDiffPixelRatio`/ngưỡng (xem §6.3/§6.4 mục 5).
- **Số negative control:** WP-52 **không** có nhóm luật tiền/tồn/trạng thái/quyền/idempotency (0 domain/app-service/endpoint);
  2 ca hiện có phủ hai nhóm **phép đo ảnh** (NC-UI52-1: viewport; NC-UI52-2: thứ tự CSS/DOM). Không dựng ca giả để đủ số.
- **NC-UI52-3 (N191, hàng `U52-b4`) — tiêu chí perf `D-414`:** bộ ca `P1–P7` của `tools/test-cong-kiem.ps1` (nhóm
  `kiem-hieu-nang-datatable.ps1`) là **negative control** cho chính cổng `BR-08` perf: max 26,0 ms ⇒ **exit 1** (P2),
  median 16,8 ms ⇒ **exit 1** (P3), `tatCaDat=false` ⇒ **exit 1** (P5); median/max đạt ⇒ **exit 0** (P1/P4/P6); thiếu tệp
  ⇒ **exit 2** (P7). Lệnh thật: `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` → P1–P7 PASS 7/7; chi tiết §7.2.
- **`NC-UI52-B8-1` / `NC-UI52-B8-2` (N199, hàng `U52-b8`) — nhóm luật MỚI: idempotency harness + lưới điều hướng:** từ `U52-b8`,
  WP-52 **có** thêm một nhóm **idempotency** ở tầng harness (`taoKho` nhận đúng `403 + Inventory:0003` là "đã tạo") và một
  nhóm **điều hướng an toàn** (`dieuHuongSauKhiTao` không `assign` khi pathname đã đổi). Hai dòng bằng chứng tương ứng ở
  bảng trên; kế hoạch đột biến + lệnh ở **§9.4**; **ORCH chạy sau commit** (tool từ chối tệp chưa commit) rồi điền exit thật.

## 5. Quyết định áp (đã ghim — testplan chỉ chứng minh, không mở lại)

- **`D-405` ①** — sinh 236 ảnh bằng container Linux ghim `playwright 1.64.1`; lần CI Linux đầu `U52-n1` là phép thử chấp
  nhận. Bằng chứng: image/digest + `playwright 1.64.1` + 236 PNG (§1 BR-01/BR-02).
- **`D-405` ② / `D-406` ①** — CI kiểm toàn bộ config visual; matrix đọc `tong.tongDem`; story là cổng tay. Bằng chứng:
  `axe-summary.json` + `axe-matrix-summary.json` critical 0, `soRouteBoQua` 0; `UI-52-deploy.md` §7.
- **`D-407`** — merge `main` bằng **một PR gộp** sau khi người ký GĐ3; thay `D-405` ③/`D-406` (2)(3). Ảnh hưởng BR-11/BR-12
  (👤, việc người `U52-n2`) và BR-15 (bỏ log backport từng nhánh).
- **`D-408`** — mask `main table thead` ca `#5` (test-only). Bằng chứng: diff `specs/01-tinh.spec.ts` đúng 2 hunk.
- **`D-409`** — style `main form select[name='warehouseId']{width:200px!important}` ca `#13` (test-only). Bằng chứng:
  cùng diff trên; 2 lượt sạch N184 + N185 92/386.
- **`D-413`** — (A) giữ vá bỏ khai báo `padding` trùng của `.ui-datatable__empty` (sản phẩm/route **49 px**, đúng baseline
  `7bd290d`) + **re-baseline hẹp đúng 4 ảnh story empty** (cổng tay `D-405` ②, `--update` một lượt có `-g`), **route/CI
  0 ảnh**; không đổi `maxDiffPixelRatio`/ngưỡng/bundle. Bằng chứng: §6.2 (BUNDLE-BR-09), §6.3, mục `## Negative control`.

## 6. Hàng `U52-b3` (N189, 05/12/2026) — đối chiếu `docs/ui/12-bundle.md` §1.4

> **Nhãn:** mọi bằng chứng của đặc tả bundle ghi dưới **`BUNDLE-BR-xx`** (đúng §1.4 của `12-bundle.md`) để không trùng dải
> `BR-01…BR-15` của `11-ci-linux.md` (§1). **Nguồn số đo:** ORCH chạy trong container Linux `u52-sinh-anh`; QA **chỉ đọc
> log/artefact** (`artifacts/agents/n189/…`, `/work/.logs/n189d-*`) và chạy lệnh nhẹ (`grep`, `git diff`, `wc`, `eslint`).
> Không dòng nào dưới đây nhận QA đã chạy lại Playwright/axe/dotnet nặng.
> **Story hợp lệ:** lượt story trước đó dùng `packages/ui/storybook-static` build **trước** khi mã `U52-b2` vào `/work` ⇒
> **không hợp lệ**. Đã **build lại storybook từ mã cuối** (bỏ barrel + vá CSS), **re-baseline hẹp 4 ảnh story empty** theo
> `D-413` (cổng tay `D-405` ②), rồi chạy **2 lượt sạch liên tiếp 386/386**. Route/CI **0 ảnh** đổi.

### 6.1 Môi trường đo + DB + thời lượng

| Hạng mục | Giá trị |
|---|---|
| Container | Linux Ubuntu 24.04 · image `ecommerce-sinh-anh-linux:u52` · playwright **1.64.1** · node **v24.16.0** · pnpm **10.22.0** |
| DB / Redis | DB sạch mới **`ecommerce_u52_n189d`** + Redis **db12** |
| Thứ tự chạy | E2E → visual route → visual story; bundle: `pnpm --filter @ecommerce/admin-web build` **ngay trước** cổng ngân sách (`.next` không cũ) |
| Thời lượng | route **8.1m** · story **2 lượt sạch: 14.7m + 13.7m** (sau `D-413`) · E2E **1.8m** |
| Log gốc | `artifacts/agents/n189/container-logs/n189d-{bundle,visual-route,e2e}.log`; story: `/work/.logs/n189d-storybook-build.log`, `n189d-story-update.log`, `n189d-story-r1.log`, `n189d-story-r2.log` |

### 6.2 Phủ BR (`BUNDLE-BR-01…12`)

| Mã | Nội dung ngắn | Bằng chứng THẬT (tệp · lệnh · số đo) | Trạng thái |
|---|---|---|---|
| **BUNDLE-BR-01** | 9/9 route danh sách < **204800 B** First Load JS, đo trên **Linux** sau `U52-b2`/`b3` | `n189d-bundle.log` (exit 0, **không** in `BỎ QUA ĐO`): 9 dòng cột `B` = product/item **183866** · inventory/bill **200006** · order/manage **185738** · customer/list **184200** · pos/bill/list **188867** · promotion **185487** · notifications/queue **187847** · notifications/batches **173211** · notifications/templates **185148** — **9/9 ≤ 204800**; max `inventory/bill` còn **4794 B**. `.next` build ngay trước (`n189-next-build.log`). Bảng 9 dòng ở §6.2.1 | 🟢 |
| **BUNDLE-BR-02** | Không nới phép đo: `NguongByte` **204800**, `DanhSach` **9 khoá**, không thêm/nâng `NganSachByte`/`DangKy`; không `continue-on-error`/`test.skip`/`--update-snapshots` | QA đọc `tools/ngan-sach-bundle-baseline.ps1`: `NguongByte = 204800` (dòng 20), `DanhSach` 9 khoá (dòng 23), `DangKy` 5 khoá **không đổi**. QA chạy: `git status --porcelain -- tools/ngan-sach-bundle-baseline.ps1 .github/workflows/ci.yml` = **rỗng**; `grep -c 'update-snapshots\|--update' n189d-visual-route.log` = **0**; `git status --porcelain -- apps/admin-web/e2e` **chỉ có 4 PNG story** re-baseline `D-413`, **0 tệp `.ts`/`.spec`** (không thêm skip/fixme) | 🟢 |
| **BUNDLE-BR-03** | 0 gói mới, 0 analyzer; `package.json` chỉ thêm `exports`; `pnpm-lock.yaml` **0 đổi** | QA chạy: `git status --porcelain -- pnpm-lock.yaml package.json apps/admin-web/package.json` = **rỗng**; `git diff 7bd290d..HEAD -- packages/ui/package.json` chỉ **+10 dòng `exports`** (5 khoá glob + 6 entry con), **0** dòng `dependencies`/`devDependencies`/`sideEffects`; `grep -rn '@next/bundle-analyzer' --include=package.json --exclude-dir=node_modules .` = **0**; script module một lần `kiem-module-firstload.mjs` **không thêm dependency** | 🟢 |
| **BUNDLE-BR-04** | 0 barrel `@ecommerce/ui`, 0 `from "radix-ui"`; dùng entry con + `radix-ui/<primitive>`; ESLint `error` | QA chạy: `grep -rn 'from "@ecommerce/ui"' apps/admin-web --include='*.ts' --include='*.tsx' --exclude-dir=node_modules` = **0**; `grep -rn 'from "radix-ui"' packages/ui/src` = **0**; `grep -rln 'from "radix-ui/' packages/ui/src \| wc -l` = **21**; `grep -rn '@ecommerce/ui/src/' apps packages --include='*.ts' --include='*.tsx'` = **0**; `eslint.config.mjs` đặt `no-restricted-imports: ["error", … regex ^@ecommerce/ui$ …]`; **`pnpm --filter @ecommerce/admin-web lint` exit 0** (0 error · 1 warning có sẵn `e2e/tests/08-xuat-csv.spec.ts` unused var) | 🟢 |
| **BUNDLE-BR-05** | Giữ `sideEffects` + entry gốc; chỉ **thêm** khoá `exports` | QA chạy: `node -e "console.log(require('./packages/ui/package.json').sideEffects)"` → `[ '**/*.css' ]`; diff `7bd290d..HEAD` `packages/ui/package.json` **không** có dòng `-` cho `sideEffects`/`"."`/`./tokens.css`/`./theme.css` (chỉ `+` khoá mới) | 🟢 |
| **BUNDLE-BR-06** | 7 gói form/overlay + 8 primitive chết = **0** trong First Load 9 route | Script một lần `artifacts/agents/n189/kiem-module-firstload.mjs` (không thêm dependency): **24 tệp First Load**; 7 gói (`react-hook-form`,`zod`,`@hookform/resolvers`,`sonner`,`react-day-picker`,`date-fns`,`cmdk`) = **0**; 8 primitive (`NavigationMenu`,`ScrollArea`,`Slider`,`HoverCard`,`OneTimePasswordField`,`PasswordToggleField`,`Toolbar`,`AspectRatio` — loại trừ `preserveAspectRatio`) = **0** (`n189d-dead-primitive.txt` = `DEAD_PRIMITIVES_ZERO`); dấu vết `data-sonner-toaster`/`invalid_type`/`rdp-`/`cmdk-`/`shouldUnregister`/`criteriaMode`/`zodResolver`/`Invalid time value` = **0** trong First Load; `cmdk-` chỉ ở **1 chunk lazy** (`n189d-module-trace.json` `chunkTraceCounts={"cmdk-":1}`). Script đã dùng **regex** cho `AspectRatio` (loại `preserveAspectRatio`) ⇒ `n189d-module-trace.json` mới: `ok=true`, **24 tệp First Load**, mọi route `hits={}`; `n189d-dead-primitive.txt` = `DEAD_PRIMITIVES_ZERO`. Không tuyên bố 0 khi chưa đo | 🟢 |
| **BUNDLE-BR-07** | `CommandPalette`: hotkey/trigger/`Kbd` **eager**, `Dialog` + body `cmdk` **lazy**; hotkey phản hồi ngay; mở lại không nạp lại | Code: `packages/ui/src/patterns/CommandPalette/CommandPalette.tsx:27` `const CommandPaletteDialog = lazy(() => import("./CommandPaletteDialog"))`; `CommandPaletteDialog.tsx` chứa Radix `Dialog` + body `cmdk` (một chunk, không nest lazy thứ hai); shell eager import ở `apps/admin-web/components/shell/ShellChrome.tsx:10`. Bằng chứng bundle: `cmdk-` **0** trong First Load, chỉ **1 chunk lazy** (§6.2 BR-06) — đúng kỳ vọng `D-412` ①(2) ≈ **1,7 KiB** rời First Load (khung palette **222 B** vẫn eager). Test focus/Esc/hotkey xem `CommandPalette.test.tsx` (nạp lazy, không ở chunk đầu); route/story exit 0 | 🟢 |
| **BUNDLE-BR-08** | Lazy `ColumnChooser` **có điều kiện** — chỉ thử sau khi (A)+(B) xanh và đã đo | **Không áp dụng** (đúng điều kiện): 9/9 đã đạt **sau A/B/D** nên **không** cần đòn lazy `ColumnChooser`. Code xác nhận `ColumnChooser` vẫn **eager** (`DataTable.tsx:27` import tĩnh; không `lazy(() => import("…/ColumnChooser"))`). Vì không bật lazy ⇒ không phát sinh rủi ro 1 px; route **92/92** xanh không `--update` (§6.3). Ghi rõ để không nhận nhầm "đã lazy" | 🟢 (không kích hoạt) |
| **BUNDLE-BR-09** | 0 lệch ảnh Linux, 0 đổi hợp đồng; E2E 8/8 | Route **92/92 passed (8.1m) exit 0**, không `--update`; story **2 lượt sạch 386/386 (14.7m · 13.7m) exit 0** sau **build lại storybook từ mã cuối** + re-baseline hẹp **đúng 4 ảnh story empty** (`D-413`): `story-pat-patterns-datatable-empty-filtered.png`, `story-pat-templates-crud-danhsach-empty.png`, `story-pat-templates-crud-danhsach-empty-filtered.png`, `story-pat-templates-baocao-empty.png` — **0 ảnh route** (tệp không tiền tố `story-`); `story-pat-patterns-datatable-empty.png` **không đỏ, không đổi**; `git status --porcelain …/__screenshots__/` = **đúng 4 dòng ` M` story**, 0 `A`/`D`/tệp lạ; **236/236 md5 khớp** host ⇔ container (`diff host-norm.txt container-norm.txt` = **rỗng**); `git diff --exit-code packages/api-client/src/schema.d.ts` **exit 0**; đếm `data-testid` app **48 → 48** (`git grep -h data-testid -- apps/admin-web ':!apps/admin-web/e2e'`, không giảm); E2E **8/8 passed (1.8m) exit 0**; axe `soRouteBoQua=0` | 🟢 |
| **BUNDLE-BR-10** | p95 DataTable không hồi quy; ngưỡng giữ **16,7 ms** (tiêu chí p95 tại thời điểm N189; đã được **§7.1 / D-414** thay bằng median ≤ 16,7 ms và max ≤ 25 ms — p95 chỉ theo dõi) | **Chưa kết luận.** Số **DataTable** thật ở `n189d-story-clean.log`: `patterns-datatable--rows-1000 · p95=18.40ms median=16.70ms max=51.50ms frames=121 · pass=false`; `templates-crud-danhsach--rows-1000 · p95=29.50ms median=17.40ms max=33.30ms frames=110 · pass=false`; `[perf-patterns] tatCaDat=false`. **Cảnh báo:** con số **16,30 ms** trong `n189d-visual-route.log` là **`[UI-50 BR-10]` POS** ("mở tab HĐ mới", ngưỡng 100 ms) — **không phải DataTable**, không dùng. Đo trong container Docker Desktop **chỉ tham khảo** (`D-410` ①(2)); số **thẩm quyền** là p95 CI Linux `U52-n1`, **chưa đo** ⇒ không đổi ngưỡng/bỏ bước | 👤 (chưa kết luận — chờ CI Linux) |
| **BUNDLE-BR-11** | Đường dừng: chỉ kích hoạt nếu còn route > 204800 sau **mọi** đòn | **Không kích hoạt** — 9/9 đạt, `max = inventory/bill 200006 B ≤ 204800` (§6.2.1). Không route nào vượt sau đòn A/B/D; không cần `PH blocked`, không ngoại lệ/nới ngưỡng/re-baseline | 🟢 (không kích hoạt) |
| **BUNDLE-BR-12** | Số Linux thẩm quyền + báo cáo trung thực: bảng byte trước/sau + môi trường + run id; "9/9 đạt" chỉ khi BR-01 xanh bằng số Linux | Bảng trước/sau 9 dòng ở §6.2.2: **trước** = CI Linux run **47340026603** (U52-b1, PR #24), **sau** = container Linux `u52-sinh-anh` N189 (`n189d-bundle.log`). Ước tính §3.6 là **7/9** (queue ~200,4 KiB, bill ~202,6 KiB); số đo thực là **9/9** và **thấp hơn cả cận dưới** khoảng tin cậy §3.6 ở nhiều route ⇒ "9/9 đạt" được nói **chỉ vì** BR-01 xanh bằng số Linux. **Re-baseline 4 ảnh story `D-413` là lớp story (cổng tay), không đổi byte bundle**: 9/9 vẫn là số Linux container N189, không lấy số ước tính thay số đo. **Thiếu:** tên chunk đầy đủ từng route (trace chỉ ghi chunk trúng dấu vết/primitive) + **run id CI** cho lượt N189 (đo container, không phải CI) | 🟡 |

**Kết luận §6.2:** 12/12 `BUNDLE-BR` có **≥ 1 bằng chứng thật**; **10 🟢** (BR-01…09, 11 — BR-08/11 ghi "không kích hoạt"),
**1 👤** (BR-10 **chưa kết luận** — p95 story 18,40/29,50 ms trong container không thẩm quyền, chờ CI Linux), **1 🟡** (BR-12
thiếu tên chunk từng route + run id CI). Không BR nào bỏ trống.

#### 6.2.1 Bảng byte 9 route — `BUNDLE-BR-01`

| # | Route | First Load JS (B) | KiB | KB(1000) | Ngân sách | Còn lại (B) |
|---:|---|---:|---:|---:|---|---:|
| 1 | `product/item` | 183866 | 179.6 | 183.9 | 200 KB (D-361) | 20934 |
| 2 | `inventory/bill` | 200006 | 195.3 | 200.0 | 200 KB (D-361) | **4794** (sát ngưỡng) |
| 3 | `order/manage` | 185738 | 181.4 | 185.7 | DangKy 267264 B | 19062 |
| 4 | `customer/list` | 184200 | 179.9 | 184.2 | DangKy 267264 B | 20600 |
| 5 | `pos/bill/list` | 188867 | 184.4 | 188.9 | DangKy 269312 B | 15933 |
| 6 | `promotion` | 185487 | 181.1 | 185.5 | DangKy 267264 B | 19313 |
| 7 | `notifications/queue` | 187847 | 183.4 | 187.8 | DangKy 272384 B | 16953 |
| 8 | `notifications/batches` | 173211 | 169.2 | 173.2 | 200 KB (D-361) | 31589 |
| 9 | `notifications/templates` | 185148 | 180.8 | 185.1 | 200 KB (D-361) | 19652 |

- **Đọc cột `B` (không chỉ exit 0):** exit 0 của script **chưa đủ** (5 route còn `DangKy` 267–272 KB nên script có thể xanh dù
  route > 204800). Cả 9 giá trị cột `B` đều **≤ 204800**; max `inventory/bill = 200006` còn **4794 B**.

#### 6.2.2 Trước/sau 9 route — `BUNDLE-BR-12`

| Route | Trước — CI run 47340026603 (B) | Sau — N189 container Linux (B) | Giảm (B) |
|---|---:|---:|---:|
| `product/item` | 317494 | 183866 | 133628 |
| `inventory/bill` | 322489 | 200006 | 122483 |
| `order/manage` | 319382 | 185738 | 133644 |
| `customer/list` | 317936 | 184200 | 133736 |
| `pos/bill/list` | 319993 | 188867 | 131126 |
| `promotion` | 319591 | 185487 | 134104 |
| `notifications/queue` | 321385 | 187847 | 133538 |
| `notifications/batches` | 320905 | 173211 | 147694 |
| `notifications/templates` | 319916 | 185148 | 134768 |

- **Trung thực:** ước tính §3.6 dự kiến **7/9** (queue ~200,4 KiB, bill ~202,6 KiB **trên** ngưỡng) với khoảng tin cậy **bất đối
  xứng ≈ −5/+8 KiB**; số đo thực là **9/9** và **thấp hơn cận dưới** khoảng §3.6 ở nhiều route (ví dụ `product/item` 179,6 KiB
  so khoảng 191–204; `inventory/bill` 195,3 KiB so 198–211). Vì vậy "9/9 đạt" chỉ được nói **sau** khi BR-01 xanh bằng số Linux,
  **không** lấy số ước tính thay số đo.
- **Thiếu (giữ 🟡):** bảng trên không kèm **tên chunk** đầy đủ từng route (byte lấy từ manifest; trace chỉ liệt kê chunk trúng
  dấu vết/primitive) và lượt N189 **không có run id CI** (đo container). Khi CI Linux `U52-n1` chạy bước bundle, bổ sung tên
  chunk + run id là đủ.

### 6.3 Số ca N189 theo tầng

| Tầng | Số ca | Kết quả N189 | Nguồn |
|---|---:|---|---|
| Bundle ngân sách | 9 route | **9/9 ≤ 204800 B** | `n189d-bundle.log` |
| Visual route | 92 | **92/92 passed (8.1m) · exit 0** · không `--update` | `n189d-visual-route.log` |
| Visual story | 386 | **2 lượt sạch 386/386 · 14.7m và 13.7m · exit 0** (sau re-baseline `D-413`) | `/work/.logs/n189d-story-r1.log`, `n189d-story-r2.log`; build lại `n189d-storybook-build.log`; update hẹp `n189d-story-update.log` |
| E2E Playwright | 8 | **8/8 passed (1.8m) · exit 0** | `n189d-e2e.log` |
| Axe route | 27 route | critical **0** · `soRouteQuet=27` · `soRouteBoQua=0` | `n189d-visual-route.log` |
| Axe matrix | 108 lượt | critical **0** · `soLuot=108` · `soRouteBoQua=0` · `soLuotBoQua=0` · serious **20** (nợ kế thừa) | `n189d-visual-route.log` |
| Vitest UI (`packages/ui`) | 100 tệp / 893 ca | **893 passed** | `ui-test.log` |
| Negative control | 2 ca (NC-UI52-1, NC-UI52-2) | đỏ (exit 1) → xanh (exit 0) | `## Negative control` |

- **Không ca nào bị nới/bỏ:** route 92→92; story 386→386; E2E 8→8; không `test.skip`/`fixme` mới; **không `--update` toàn bộ**
  (duy nhất **một** lượt `--update` **hẹp đúng 4 ảnh story** theo `D-413`); `maxDiffPixelRatio 0.001` giữ nguyên. Thay đổi mã
  sản phẩm duy nhất trong hàng này là **bỏ khai báo `padding`** của `.ui-datatable__empty` (fix CSS khôi phục baseline 49 px do
  hồi quy thứ tự CSS — xem NC-UI52-2 và §6.4 mục 6), **không** đổi `data-testid`/URL/API/`schema.d.ts` (BR-09).
- **Vì sao phải build lại storybook + re-baseline 4 ảnh story (`D-413`):** lượt story 386/386 trước đó dùng
  `packages/ui/storybook-static` build **trước** khi mã `U52-b2` vào `/work` ⇒ **không phản ánh mã cuối**. Build lại
  storybook từ mã cuối (bỏ barrel + vá CSS) rồi chạy: phát hiện **4 ảnh story empty** lệch (1 647–4 895 px, ratio 0.01) —
  baseline story cũ do **Vite** dùng `padding: var(--space-8)` (~80 px), còn sản phẩm/route **Next** dùng padding ô
  `8/20` px ⇒ ô empty **49 px**. `D-413` ①(2) cho phép **một** lượt `--update` **hẹp đúng 4 ca** (log
  `n189d-story-update.log` = 8 passed/23.9s, chỉ 4 tệp `story-pat-*` `re-generated, writing actual`); ảnh thứ 5
  `story-pat-patterns-datatable-empty.png` **không đỏ, không đổi**. Đây **không phải** "re-baseline cho xanh" — sản phẩm/route
  **0 px lệch** so baseline `7bd290d`; chỉ baseline story Vite (outlier) được đưa về đúng trạng thái sản phẩm.
- **Sau re-baseline:** 2 lượt story sạch (không `--update`, không DB) đều **386/386** (14.7m, 13.7m), exit 0;
  `git status --porcelain …/__screenshots__/` = **đúng 4 `M` story, 0 ảnh route**; md5 **236/236** khớp host ⇔ container.

### 6.4 Nợ / rủi ro (N189 — không tự sửa, chuyển ORCH / chủ sở hữu)

1. **Story là cổng tay (`D-405` ②).** 386 ca story **không** vào CI; muốn vào CI phải có `D-xx` mới. Bằng chứng cuối là
   **build lại storybook từ mã cuối + 2 lượt sạch 386/386** sau `D-413` (§6.3). Không tuyên bố "toàn bộ 236 PNG được CI
   Linux kiểm".
2. **Axe `serious=20` là nợ kế thừa (P2), không phải P1.** Matrix: light-vi **8**, light-en **8**, dark-vi **2**, dark-en **2**;
   route critical **0**, `soRouteBoQua=0`, `soLuotBoQua=0`. Gốc `color-contrast`/`scrollable-region-focusable`; chủ `ds`/`ux`/`fe`,
   giữ ngưỡng AA. Không dùng "bundle xanh" thay kết luận a11y.
3. **`CostEngineService` không resolve `ICostFeedLookup` — lỗi có sẵn**, không do `U52-b2`: đã ghi ở `artifacts/demo/BAO-CAO-DEMO.md`
   (`D-325`); chủ `be`/`ops`, **không chặn** WP UI.
4. **p95 DataTable chưa kết luận** (BR-10 👤): story ghi `patterns-datatable--rows-1000 p95=18.40 ms` (median 16.70, `pass=false`) và
   `templates-crud-danhsach--rows-1000 p95=29.50 ms` (`pass=false`), `tatCaDat=false` (log `n189d-story-clean.log`); đo trong
   container Docker Desktop **không thẩm quyền** (`D-410` ①(2)). Con số **16,30 ms** là **`[UI-50 BR-10]` POS** (mở tab HĐ,
   ngưỡng 100 ms) — **không phải DataTable**. Số thẩm quyền chờ CI Linux `U52-n1`; không đổi ngưỡng/bỏ bước.
5. **Re-baseline 4 ảnh story empty (`D-413`) — không phải "re-baseline cho xanh".** Sản phẩm/route dùng padding ô
   `.ui-table__td` `8/20` px (`Table.css:35-36`) ⇒ ô empty **49 px**, **0 px lệch** so baseline route `7bd290d`; baseline
   story cũ (Vite, `padding: var(--space-8)` ~80 px) là **outlier** so sản phẩm. `ds` bỏ khai báo `padding` trùng của
   `.ui-datatable__empty` (`DataTable.css:170-173`) để chỉ còn một nguồn padding; `D-413` ①(2) cho phép **một** lượt
   `--update` **hẹp 4 ca** story (cổng tay `D-405` ②), **0 ảnh route**, **không** đổi `maxDiffPixelRatio`/ngưỡng. Đối chứng
   mã cũ `7bd290d` **cùng DB** (`n189-old-visual3.log`): #16/#21 diff **y hệt** old/new ⇒ do dữ liệu/ảnh chuẩn; #20 old
   **294022** → new **332850 px** (+38828, tất định) ⇒ do thứ tự CSS. Sau vá, route DB sạch `ecommerce_u52_n189d` =
   **92/92**, không `--update`.
6. **Thay đổi chưa commit của hàng này ở cây làm việc:** (i) fix CSS `.ui-datatable__empty` bỏ `padding: var(--space-8)`
   (`git status` = ` M packages/ui/src/patterns/DataTable/DataTable.css`) — ORCH **phải commit cùng WP**; nếu không, 92/92
   trên host/CI sẽ đỏ lại (hồi quy 97 px vs 49 px); (ii) **đúng 4 PNG story empty** re-baseline `D-413`
   (`git status` = 4 ` M` dưới `__screenshots__/`, tên ở §6.2 BUNDLE-BR-09) — commit **PNG-only**, **một** commit, đúng 4 tệp;
   **không** ảnh route. Đường lùi: `git revert` commit ảnh story (PNG-only) + thêm lại dòng `padding` nếu muốn trả CSS
   (`D-413` ④).
7. **`kiem-tat-ca.log` bước [4] IntegrationTests đỏ do môi trường Docker/Testcontainers** (171 fail, `ResourceReaperException:
   Initialization has been cancelled`) trong container; unit `eCommerce.Tests` **2691/2691 xanh**. Không phải hồi quy WP-52;
   **không** tắt/nới cổng — ghi số thật, chuyển `ops`/`be` khi chạy `-DayDu` trên máy có Docker.
8. **Module trace đã hết dương tính giả:** script `kiem-module-firstload.mjs` dùng **regex** cho `AspectRatio` (loại
   `preserveAspectRatio`) ⇒ `n189d-module-trace.json` mới: `ok=true`, **24 tệp First Load**, mọi route `hits={}`,
   `chunkTraceCounts={"cmdk-":1}`; `n189d-dead-primitive.txt` = `DEAD_PRIMITIVES_ZERO` (BR-06). Không còn bullet `ok:false` cũ.
9. **Giới hạn vai:** QA không sửa mã/test/spec/ngưỡng; không chạy lại Playwright/axe/dotnet nặng; `rev`/`a11y` giữ verdict riêng.

## 7. Hàng `U52-b4` (N191, 05/12/2026) — `D-414`: perf median/max, E2E ⑥, seed chạy lại được

> **Phạm vi:** chỉ harness/đo (`apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` phần perf) và seed E2E
> (`apps/admin-web/e2e/support/don-hang.ts`). **Không** đổi tệp ảnh/visual nào, **không** nới hạn chờ/ngưỡng nào khác.
> **Mã trùng:** `BR-08` ở đây là **perf DataTable của `docs/ui/05-bang-loc.md`** (sửa bởi `D-414`), **khác** `BR-08`
> "danh sách ảnh" của `docs/ui/11-ci-linux.md` §1 — cùng số, khác đặc tả, ghi rõ để không lẫn khi đối chiếu.

### 7.1 `BR-08` perf — tiêu chí `D-414`

**Căn cứ (người chốt `D-414` ①):** CI Linux `ubuntu-latest` run **`47436595759`** (PR #24, bước 16 `-DayDu`):

| Story | p95 | median | max |
|---|---:|---:|---:|
| `patterns-datatable--rows-1000` | 17,20 ms | **16,70 ms** | **22,70 ms** |
| `templates-crud-danhsach--rows-1000` | 18,70 ms | **16,60 ms** | **21,20 ms** |

- **Tiêu chí mới:** mỗi story **median ≤ 16,7 ms** **VÀ** **max ≤ 25 ms** (không khung nào trễ quá 1,5 khung 60 fps).
  p95 **vẫn in** để theo dõi nhưng **không chặn**; khung > 25 ms = giật thật ⇒ vẫn đỏ. Số khung tối thiểu, kịch bản
  cuộn, 1000 dòng, viewport giữ nguyên.
- **Harness đã sửa (`patterns.spec.ts`, QA):**
  - `pass = kq.median <= 16.7 && kq.max <= 25` (thay `pass = kq.p95 <= 16.7`).
  - Báo cáo `perf-story-patterns-summary.json` giữ `p95`, thêm `nguongMedianMs: 16.7`, `nguongMaxMs: 25`, vẫn giữ
    `nguongP95Ms` (theo dõi); `tatCaDat = perfResults.every(r => r.pass)`.
  - `pass` tính từ **cùng giá trị đã làm tròn 2 chữ số** ghi vào báo cáo (`median`/`max` đã `toFixed(2)`), **không** tính
    từ giá trị thô — tránh trường hợp thô `16,7001 ms` cho `pass=false` trong khi JSON ghi `16,70 ms` khiến công cụ đọc
    in `[dat]` mà `tatCaDat=false`. Ngưỡng 16,7 / 25 ms **không đổi**, chỉ bỏ sai lệch làm tròn 0,0001 ms.
  - Log `[perf]` in `median`/`max`/`p95` + `pass`. Giữ warm-up 30 frame, cửa sổ ≥ 2000 ms, `frames > 30`, viewport
    1440×900, `VIRTUAL_IDS` 2 story — **không** nới/bỏ ca. Đổi tiêu đề/comment perf `D-360` → `D-414`.
- **Khớp bước 16:** `tools/kiem-hieu-nang-datatable.ps1` (`D-414`, `ops`) đọc đúng tệp trên, tự đánh giá median/max
  từng story và vẫn đòi `tatCaDat === true`; harness giờ sinh đúng cờ đó nên hai đầu không còn lệch.
- **Số Linux thẩm quyền cho run N191:** **ORCH điền** (QA không chạy Playwright/CI).

### 7.2 Negative control cho tiêu chí perf — `P1–P7` (đỏ → xanh)

`ops` thêm nhóm `P1–P7` trong `tools/test-cong-kiem.ps1` (mục "NHOM 1c-3") dùng `-ChiDocBaoCao` để kiểm **logic**
cổng bằng JSON tất định, chạy được cả Windows. **QA đã chạy thật:**

```bash
pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc
# nhóm "kiem-hieu-nang-datatable.ps1 - BR-08 median <= 16,7 + max <= 25 (D-414)": P1–P7 PASS 7/7
# tổng script 63/64 — ca Y1 đỏ do môi trường Windows (đã ghi §4 mục 4), KHÔNG liên quan D-414
```

| Ca | Kịch bản | Exit khẳng định (đã chạy) |
|---|---|---:|
| P1 | median 16,6/16,7 · max 24,9/25,0 | **exit 0** (xanh) |
| P2 | một story max 26,0 (dù `tatCaDat=true`) | **exit 1** (đỏ) |
| P3 | một story median 16,8 | **exit 1** (đỏ) |
| P4 | p95 18,7 nhưng median/max đạt | **exit 0** (p95 không còn chặn) |
| P5 | `tatCaDat=false` dù mọi story đạt | **exit 1** (fail-closed) |
| P6 | `-NguongMaxMs 30` ⇒ story max 26,0 đạt | **exit 0** (ngưỡng tham số hoá thật) |
| P7 | `-ChiDocBaoCao` thiếu tệp | **exit 2** (lỗi cấu hình, khác exit 1) |

- **Đỏ → xanh:** P2/P3/P5 (đỏ, exit 1) chứng minh cổng **bắt được** median/max vượt và mất nhất quán; P1/P4/P6 (xanh,
  exit 0) chứng minh cổng **không luôn đỏ** và p95 đã ngừng chặn. P7 tách lỗi cấu hình (exit 2) khỏi "không đạt" (exit 1).
- **Không nới ngưỡng:** 16,7 / 25 ms là hợp đồng `D-414`; P6 chỉ chứng minh tham số hoạt động, mặc định vẫn 25.

### 7.3 E2E ⑥ `06-doi-trang-thai-don` — nguyên nhân gốc + seed chạy lại được

Hai lỗi **tách biệt** (đừng gộp):

1. **Sản phẩm — `router.refresh()` đôi khi không commit** (React issue **37805**, transition không commit). Toast
   "Đã chuyển sang ..." hiện nhưng nhãn "Chờ/Đang xác nhận" không cập nhật trong 15 s; `net::ERR_ABORTED` trong log
   là **red herring** (request bị huỷ do điều hướng, không phải lỗi mạng). Trace CI: `artifacts/ci/47436595759/...`.
   Workaround ở `OrderActions.tsx` (**`fe`** vá, QA **không** sửa tệp đó): 2 tick 1 s/2,5 s để buộc commit trước khi assert.
2. **Seed — retry gọi lại cùng `runId`** ⇒ `number = E2E-DH-${runId}` và `CheckoutIdempotencyKey = e2e-${runId}` trùng,
   vi phạm **hai** unique index (`TenantId, Number`) và (`TenantId, CheckoutIdempotencyKey`, filter `IS NOT NULL`)
   tại `modules/Sales/eCommerce.Sales.EntityFrameworkCore/SalesDbContextModelCreatingExtensions.cs:28-31,40`.
   - **Sửa (`e2e/support/don-hang.ts`):** **bỏ hậu tố nội bộ**, trả lại đúng công thức theo `runId` caller truyền —
     `number = E2E-DH-${runId}`, `checkoutIdempotencyKey = e2e-${runId}`, `concurrencyStamp = e2e-${runId}`.
     Guard: `Number` ≤ 64 (chỉ chữ/số/gạch — test dùng `new RegExp(don.number)`) · `ConcurrencyStamp` ≤ 40 ·
     `CheckoutIdempotencyKey` ≤ 128. **Tính duy nhất do caller** (hai mục dưới).
   - **Độ dài số đơn khớp baseline theo từng ca** (`maskChuoi` chỉ che **chuỗi**, KHÔNG che chiều cao/wrap):
     - **E2E ⑥** (`06-doi-trang-thai-don.spec.ts`): `runIdDon = runId.slice(0,11) + 6 hex` (**17 ký tự**, mới mỗi lần
       chạy/retry) ⇒ `number` = **24** = baseline #6 (list); retry không trùng `IX_OrdOrders_TenantId_Number` /
       `CheckoutIdempotencyKey`.
     - **Fixture visual** (`visual/support/fixtures.ts`): `gieoDonHang(sku, `${runId}-${nhan}`)` (26; `nhan` 8 hex random
       mỗi `taoFixture()`) ⇒ `number` = **33** = baseline #7 (chi tiết).
     - Số đo: bản thêm hậu tố `Date.now()` từng làm E2E 06 **47** / fixture **56**; bỏ hậu tố nhưng để E2E 06 **33** thì
       #6 vẫn lệch **21 935 px (ratio 0,02)** do pagination dịch ~18 px. Nay E2E 06 = **24**, fixture = **33**. Bài học:
       **độ dài số đơn ảnh hưởng layout visual** — giữ đúng 24/33 như baseline.
   - **`ConcurrencyStamp` chỉ `varchar(40)`:** `e2e-${runId}` = 4+17=**21** (E2E ⑥) hoặc 4+26=**30** (fixture) — đều ≤40;
     guard ba cột vẫn bật. Bài học: **không** đổi cả hai chỗ `e2e-${runId}` cũ sang khoá checkout dài hơn 40.
   - **Không** `ON CONFLICT DO UPDATE` — retry phải tạo **đơn MỚI** (test cần trạng thái `Mới` và lịch sử `totalCount = 1`);
     không đổi dòng đơn/tiền/trạng thái.
3. **Không nới:** giữ hạn chờ 15 s, không bỏ ca, không `test.skip`/`fixme`, không đổi dữ liệu khẳng định.

**Bằng chứng Linux (ORCH điền số — QA không chạy Playwright nặng):**

- E2E: **8/8 × 2 lượt** exit 0 — ORCH điền số/log run.
- Visual route: **92/92** exit 0 — ORCH điền số/log run.

### 7.4 Cổng nhẹ QA đã chạy thật (N191)

```bash
pnpm --filter @ecommerce/admin-web lint        # exit 0 · 0 error · 1 warning có sẵn (08-xuat-csv.spec.ts)
pnpm --filter @ecommerce/admin-web typecheck   # exit 0
pnpm --filter @ecommerce/admin-web test        # exit 0 · 10 tệp · 162 ca passed
pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc  # P1–P7 PASS 7/7 (tổng 63/64; Y1 đỏ môi trường)
git diff --exit-code packages/api-client/src/schema.d.ts     # exit 0 (không đổi DTO)
```

- **Không thêm/bớt ca Vitest:** 10 tệp / 162 ca — harness perf là E2E nên không vào Vitest; con số không đổi.
- **Không đổi ảnh:** `git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__/` rỗng.

## 8. Hàng `U52-b5` (N193, 05/12/2026) — `D-415`: 3 lượt/story + seed Nfr001

> **Phạm vi:** chỉ harness đo `BR-08` perf (`apps/admin-web/e2e/visual/specs-story/patterns.spec.ts`) và seed
> `test/eCommerce.IntegrationTests/Nfr001AddressP95Tests.cs`. **Không** đổi tệp ảnh/visual, **không** đổi ngưỡng.
> **Mã trùng:** `BR-08` ở đây là **perf DataTable của `docs/ui/05-bang-loc.md`** (sửa tiếp bởi `D-415`), **khác**
> `BR-08` "danh sách ảnh" của `docs/ui/11-ci-linux.md` §1 — cùng số, khác đặc tả.

### 8.1 Tiêu chí mới — `D-415` (người chốt 05/12/2026)

- **MỖI story `1000Rows` chạy 3 LƯỢT ĐỘC LẬP** (`lan = 1..3`), mỗi lượt đo lại từ đầu (mở story, warm-up 30
  frame, cửa sổ đo ≥ 2000 ms, cuộn `.ui-datatable__scroll`, viewport 1440×900).
- **Mỗi lượt** xét **median ≤ 16,7 ms VÀ max ≤ 25 ms**; **story ĐẠT khi ≥ 2/3 lượt đạt**.
- **In đủ số cả 3 lượt** (median, max, p95) vào log `[perf]` và vào báo cáo JSON.
- **p95 vẫn in nhưng KHÔNG chặn** (giữ `D-414`); **16,7 / 25 ms giữ nguyên — KHÔNG nới**.
- **Fail-closed:** thiếu lượt (không đúng 3) ⇒ `tatCaDat = false`, không được coi là đạt.

### 8.2 Thay đổi harness (`patterns.spec.ts`)

- Vòng lặp perf: mỗi `id ∈ VIRTUAL_IDS` sinh **3 test riêng** (`lan = 1..3`); tiêu đề ghi rõ `lượt <lan>/3`;
  trường `lan: number` thêm vào `PerfKq` và mỗi phần tử `perfResults`.
- `pass` mỗi lượt = `median ≤ 16.7 && max ≤ 25`, tính trên **giá trị ĐÃ làm tròn 2 chữ số** (giữ nguyên `D-414`).
- `afterAll` giữ tệp `perf-story-patterns-summary.json` và trường cũ; **THÊM** `soLanMoiStory: 3`,
  `soLanDatToiThieu: 2`; `stories` là **mảng phẳng 6 phần tử** (2 story × 3 lượt), mỗi phần tử có
  `id, lan, median, max, p95, frames, … , pass`. Chuỗi `phamVi` ghi rõ 3 lượt/story, đạt khi ≥ 2/3 (`D-415`).
- `tatCaDat = true` **chỉ khi** `VIRTUAL_IDS.every(id => sốLượt(id) === 3 && sốLượtPass(id) >= 2)`;
  thiếu lượt ⇒ `false`.
- **Không** đổi `playwright.story.config.ts` (`workers: 1`, `fullyParallel: false` ⇒ 6 test perf chạy tuần tự),
  không đổi ngưỡng, không đổi tên tệp report.
- **Hợp đồng JSON** (ops đọc đúng dạng này):
  `{ "taoLuc", "nguongMedianMs": 16.7, "nguongMaxMs": 25, "nguongP95Ms": 16.7, "soLanMoiStory": 3, "soLanDatToiThieu": 2, "stories": [ {id, lan, median, max, p95, frames, …, pass} × 6 ], "tatCaDat": bool }`.

### 8.3 Seed Nfr001 (`Nfr001AddressP95Tests.cs`) — tự chạy lại được / cô lập

- **Nguyên nhân 23505:** mã cũ dùng 201 mã 5 ký tự random trong không gian `16^5` ⇒ xác suất tự đụng ~2%/lượt
  (cộng mã random của test khác cùng fixture DB). CI run `47481875211` attempt 1 đỏ `23505` trên
  `IX_AddrAdministrativeUnits_TenantId_SchemaVersion_Level_Code`.
- **Sửa seed (D-415):**
  - Sinh **một tiền tố 3 ký tự hex** mỗi lượt (từ `Guid`), **KIỂM TRA** chưa dùng bằng
    `select count(*) from "AddrAdministrativeUnits" where "TenantId" is null and "SchemaVersion" = 2 and "Level" = 2 and "Code" like $1`
    (`$1 = tiền tố + "%"`); đã dùng thì sinh lại, tối đa **20 lần**, vẫn đụng ⇒ **ném lỗi rõ** (`InvalidOperationException`).
  - **200 xã:** `Code = tiền tố + 2 ký tự hex của chỉ số 0..199` (`X2` ⇒ `00..C7`, **200 mã phân biệt tuyệt đối**).
    **Tỉnh:** `Code = tiền tố + "FF"` (không trùng 200 xã).
  - Ghi lại **mọi `Id` đã chèn**; trong `finally` **xoá đúng các `Id` đó** (`where "Id" = any($1::uuid[])`),
    **kể cả khi Assert đỏ** ⇒ lượt sau sạch (đã chạy thật, xem §8.4).
- **Giữ nguyên:** câu SQL đo, 10 lượt khởi động + 100 lượt đo, khẳng định **p95 < 100 ms**, số ca, tên class/ca.
  **Không nới 100 ms, không bỏ ca**, không sửa mã sản phẩm.

### 8.4 Số đo THẬT (ORCH chạy trong N193)

```bash
dotnet build eCommerce.slnx --no-incremental            # 0 error / 9 warning (9 warning là CŨ, không có warning mới)
dotnet test test/eCommerce.Tests --no-build             # 2691/2691 passed (12 s)
dotnet test test/eCommerce.IntegrationTests --no-build  # lượt 1: 171/171 passed (3 s)
dotnet test test/eCommerce.IntegrationTests --no-build  # lượt 2: 171/171 passed (3 s) — toàn bộ suite, KHÔNG filter
pnpm --filter @ecommerce/admin-web typecheck            # exit 0
pnpm --filter @ecommerce/admin-web lint                 # 0 error · 1 warning CŨ (e2e/tests/08-xuat-csv.spec.ts, ngoài diff)
```

- **Nfr001 (`D-415`) — đường đo filter (2 lượt liền, cả hai 1/1 pass):** lượt 2 in
  `NFR-001 NGUỘI (DB thật, 200 xã × 100 lượt): p95 = 1.433 ms · max = 4.894 ms` (≪ 100 ms).
  Sau đó ORCH chạy **toàn bộ `eCommerce.IntegrationTests` KHÔNG filter, 2 lượt liền: 171/171 mỗi lượt (3 s/lượt)**
  ⇒ seed mới **không còn 23505**, chạy lại được trên cùng fixture DB.
- `finally` xoá theo `Id` chạy ở mọi lượt mà **không lỗi** ⇒ đường dọn sạch đã được chạy thật.
- Playwright `--list` (story config): đúng **6 test perf** (`lượt 1/3`, `2/3`, `3/3` × 2 story).
- Tài liệu: `pwsh -File tools/kiem-link-tai-lieu.ps1` **PASS** (524 tệp · 1559 link · 3386 backtick);
  `node tools/check-mermaid.mjs .` **214 khối / 0 lỗi**. Không nới ngưỡng nào.

### 8.5 Negative control perf — `P1–P10` ĐÃ CHẠY (ops dựng, ORCH chạy)

`D-415` thay mô hình `D-414` (`P1–P7`, mỗi story 1 lượt) bằng mô hình **3 lượt/story, ≥ 2/3**. `ops` đã dựng lại
`P1–P10` trong `tools/kiem-hieu-nang-datatable.ps1` / `tools/test-cong-kiem.ps1`; **ORCH đã chạy thật** — nhóm
`1c-3` **10/10 ĐẠT**, exit thật ghi ở bảng dưới:

| Ca | Kịch bản | Exit kỳ vọng | Exit THẬT |
|---|---|---:|---:|
| **P1** | Cả 3 lượt đạt (median/max trong ngưỡng) | 0 | **0** |
| **P2** | **3/3 lượt vượt** ngưỡng | 1 | **1** |
| **P3** | **2/3 lượt vượt** (chỉ 1 lượt đạt < 2) | 1 | **1** |
| **P4** | **1/3 lượt vượt** (2/3 đạt ⇒ story ĐẠT) | 0 | **0** |
| **P5** | median một lượt vượt 16,7 (max đạt) | 1 | **1** |
| **P6** | p95 vượt nhưng median/max đạt | 0 | **0** |
| **P7** | `tatCaDat=false` dù các lượt có vẻ đạt | 1 | **1** |
| **P8** | Tham số ngưỡng (`-NguongMaxMs`) hoạt động thật | 0 | **0** |
| **P9** | `-ChiDocBaoCao` thiếu tệp | 2 | **2** |
| **P10** | **Thiếu lượt** (story chỉ có 1–2 phần tử) | 1 | **1** |

- **Đỏ (negative control, đỏ→xanh khi quy tắc đúng):** **P2/P3/P5/P7/P10** exit **1** — cổng bắt được 3/3 vượt,
  2/3 vượt, median vượt, mất nhất quán `tatCaDat`, và thiếu lượt (fail-closed). **P9** exit **2** tách lỗi cấu hình
  khỏi "không đạt".
- **Xanh (chứng minh cổng không luôn đỏ):** **P1** exit 0; **P4** exit 0 chứng minh quy tắc **≥ 2/3** (1/3 lượt vượt
  vẫn ĐẠT); **P6** exit 0 chứng minh **p95 không chặn**; **P8** exit 0 chứng minh tham số ngưỡng hoạt động.
- **Tổng script:** `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` → **66/67 ĐẠT**; 1 HỎNG duy nhất là
  **Y1** — 2 launcher gitignored `ecommerce-run-chung.ps1`/`ecommerce-start.ps1` chỉ có trên máy dev (nợ local đã
  biết, **không do N193**).
- **Không nới ngưỡng:** 16,7 / 25 ms (perf) và 100 ms (Nfr001) là hợp đồng; P8 chỉ chứng minh tham số hoạt động,
  mặc định vẫn 25 ms. Không dựng ca giả để đủ số.

## 9. Hàng `U52-b8` (N199, 06/12/2026) — `D-423`: lưới hard-nav + `taoKho` idempotent

> **Phạm vi vai `qa`:** sửa **harness E2E** (`apps/admin-web/e2e/support/api.ts`), thêm **unit test** trong
> `apps/admin-web/test/**`, và tệp này. **Không** sửa `apps/admin-web/lib/navigation.ts` (việc `fe`), 3 component
> `BillForm`/`PromotionForm`/`TemplateForm`, `playwright.config.ts`, `.github/**`, backend, `package.json`/`pnpm-lock.yaml`.
> **BR riêng:** §1.4 của `docs/ui/11-ci-linux.md` **không** có BR cho flake E2E; mục này là **hồi quy cho `D-423`**,
> phục vụ **BR-05** (không bỏ ca/không nới ngưỡng) và `D-423` ⑥(4)(5) — không tự sinh BR mới.

### 9.1 Nguyên nhân thật (đo được — `D-423` ①(1)(3))

- **Tầng sản phẩm:** trace `03-nhap-kho` attempt 1 — `POST /api/proxy/v1/stock/bills` → **201** (body có `id`); client
  gọi `router.push('/<business>/inventory/bill/<id>')`; request RSC trả **200** (chunk `[id]/page-*.js` cũng **200**)
  nhưng **URL không đổi trong 15 s** — trang vẫn ở `/…/bill/new`.
- **Gốc framework:** bundle Next `15.5.28` nhúng React `19.2.0-canary-0bdb9206-20250818`; app có **14** `loading.tsx`
  (boundary `<Suspense>`) ⇒ khớp điều kiện lỗi reconciler "transition suspend trên Flight/RSC wakeable resolve đồng bộ
  ⇒ mất ping, payload về mà không commit" (`facebook/react#35821`, sửa ở `#36134`; Next 15.5.x **chưa** có bản sửa).
- **Triệu chứng retry (thứ phát):** lượt retry tạo lại kho cùng `code` (seed `E2E-${runId}-Q`) ⇒ ABP trả **403**
  `eCommerce:Inventory:0003`; harness cũ **ném** ⇒ báo sai "403" thay vì "đã tồn tại".
- **Nguồn:** `D-423` ①(1)(3)(4); CI run **`47594970393`** + **`47546869970` attempt 1**; trace `03-nhap-kho`;
  `apps/admin-web/e2e/tests/03-nhap-kho.spec.ts:63-71`; `apps/admin-web/e2e/support/api.ts:91-94` (trước sửa);
  `modules/Inventory/eCommerce.Inventory.Application/WarehouseAppService.cs:40` (`GetListAsync`), `:52` (`CreateAsync`);
  `src/eCommerce.Domain.Shared/InventoryErrorCodes.cs:44` (`MaKhoDaTonTai`).

### 9.2 Thay đổi của `qa` (không đụng mã sản phẩm)

| Tệp | Thay đổi |
|---|---|
| `apps/admin-web/e2e/support/api.ts` | Tách `goiKemLoi()` (không ném) khỏi `goi()` (giữ nguyên hành vi cho lời gọi khác); thêm hàm thuần `maLoiAbp` · `laLoiMaKhoDaTonTai` · `timKhoTheoMa`; `taoKho` **chỉ** coi `403 + eCommerce:Inventory:0003` là "đã tạo" rồi `GET /api/app/warehouse` tìm `code` **khớp chính xác**. 403 khác / lỗi khác / không thấy kho ⇒ **NÉM lại lỗi gốc**. Chữ ký `taoKho(code, name): Promise<KhoDto>` giữ nguyên ⇒ `03-nhap-kho.spec.ts` không phải sửa. |
| `apps/admin-web/test/navigation.test.ts` | 4 ca Vitest cho `dieuHuongSauKhiTao` (hàm của `fe`): SSR không `assign`; pathname nguồn ⇒ `assign` **đúng một lần** sau 3000 ms; pathname đã đổi ⇒ **không** `assign`; `timeoutMs` 500 nổ ở 500 chứ không ở 499. |
| `apps/admin-web/test/tao-kho-idempotent.test.ts` | 9 ca Vitest cho logic nhận diện: đúng 403 + mã 0003; 403 mã khác; mã gần giống (không `includes`); status 401/400/500; body không phải JSON; `timKhoTheoMa` khớp chính xác/không có. |

### 9.3 Số ca + lệnh chạy thật (QA chạy trên máy)

| Tầng | Trước | Sau | Lệnh / kết quả THẬT |
|---|---:|---:|---|
| Vitest `apps/admin-web` | 162 ca / 10 tệp | **175 ca / 12 tệp** | `cd apps/admin-web && pnpm test` → **12 files / 175 tests passed · exit 0** |
| Typecheck | exit 0 | exit 0 | `cd apps/admin-web && pnpm typecheck` → **exit 0** |
| E2E Playwright | 8 luồng | 8 luồng (không đổi) | **ORCH chạy** trong container Linux, 2 lượt 8/8 (`D-423` ⑥(1)); QA không chạy Playwright nặng |

- **Tăng ca, không giảm:** 162 → **175** (+13 = 4 navigation + 9 `taoKho`); 10 → **12** tệp.
- **Chi tiết từng tệp (QA chạy thật):** `pnpm vitest run test/navigation.test.ts` → **4 passed · exit 0**;
  `pnpm vitest run test/tao-kho-idempotent.test.ts` → **9 passed · exit 0**.
- **Không nới ngưỡng / không bỏ ca:** không sửa `playwright.config.ts` (`timeout` 60 000, `expect.timeout` 15 000,
  `retries` 1), không `test.skip`/`fixme`, không `--update`, không đổi `schema.d.ts`/`package.json`/`pnpm-lock.yaml`.
- 📌 Các ca Vitest **chạy ngay trên máy QA** (lệnh ở trên); E2E/CI là việc ORCH/ops — **không** nhận đã chạy.

### 9.4 Negative control — kế hoạch đột biến (ORCH chạy sau commit)

Hai đột biến **thật** dưới đây chứng minh test không rỗng. `tools/agents/negative-control.ps1` **từ chối tệp chưa
commit** (exit 3) ⇒ QA ghi **kế hoạch + lệnh**; ORCH chạy và điền exit thật vào cột cuối bảng `## Negative control`.

| Mã | Tệp:dòng | Đột biến | Ca phải ĐỎ | Lệnh test |
|---|---|---|---|---|
| `NC-UI52-B8-1` | `apps/admin-web/lib/navigation.ts:57` | `if (window.location.pathname === pathnameNguon)` → `if (true)` (luôn hard-nav, bỏ điều kiện pathname) | `navigation.test.ts` → "pathname ĐÃ ĐỔI … KHÔNG gọi `assign`" | `pnpm vitest run test/navigation.test.ts` |
| `NC-UI52-B8-2` | `apps/admin-web/e2e/support/api.ts:125` | `return status === 403 && maLoiAbp(raw) === MA_KHO_DA_TON_TAI;` → `return status === 403;` (nuốt mọi 403) | `tao-kho-idempotent.test.ts` → "403 mã KHÁC ⇒ false" | `pnpm vitest run test/tao-kho-idempotent.test.ts` |

Lệnh đầy đủ ORCH chạy:

```powershell
pwsh -File tools/agents/negative-control.ps1 -File apps/admin-web/lib/navigation.ts `
  -Find 'if (window.location.pathname === pathnameNguon) {' -Replace 'if (true) {' `
  -TestCommand 'pnpm --filter @ecommerce/admin-web exec vitest run test/navigation.test.ts' `
  -Testplan docs/tests/UI-52-testplan.md -Id NC-UI52-B8-1

pwsh -File tools/agents/negative-control.ps1 -File apps/admin-web/e2e/support/api.ts `
  -Find 'return status === 403 && maLoiAbp(raw) === MA_KHO_DA_TON_TAI;' -Replace 'return status === 403;' `
  -TestCommand 'pnpm --filter @ecommerce/admin-web exec vitest run test/tao-kho-idempotent.test.ts' `
  -Testplan docs/tests/UI-52-testplan.md -Id NC-UI52-B8-2
```

- **Vì sao ca đỏ được:** (3) test đặt `location.pathname = HREF` trước `advanceTimersByTime(3000)`; đột biến `true`
  ⇒ `assign` chạy ⇒ `expect(...).not.toHaveBeenCalled()` **đỏ**. (4) test khẳng định 403 + mã khác phải `false`; đột
  biến bỏ kiểm code ⇒ `true` ⇒ **đỏ**.
- **QA tự kiểm tay NC-UI52-B8-2 trên cây CHƯA commit (không thay bằng công cụ):** áp đột biến dòng `api.ts:125` ⇒
  `pnpm vitest run test/tao-kho-idempotent.test.ts` = **3 failed / 9 · exit 1** (đỏ); khôi phục ⇒ **9 passed · exit 0**
  (xanh), `grep` xác nhận dòng 125 về nguyên trạng (`return status === 403 && maLoiAbp(raw) === MA_KHO_DA_TON_TAI;`).
  **Bằng chứng chính thức** vẫn là `negative-control.ps1` do ORCH chạy sau commit (`NC-UI52-B8-1` + `NC-UI52-B8-2`), điền exit thật.
- **Khôi phục chứng minh:** sau mỗi lượt, `git diff -- apps/admin-web/lib/navigation.ts apps/admin-web/e2e/support/api.ts`
  xác nhận **không còn** chuỗi đột biến; `git status` chỉ còn thay đổi thật của `U52-b8`.
- **Nhãn:** dùng `NC-UI52-B8-1` / `NC-UI52-B8-2` theo khuôn `NC-UI52-B7-1…5` và để **không** trùng `NC-UI52-3` mà §7.2
  đã dùng cho nhóm perf `P1–P7` (`D-414`); nội dung bằng chứng/exit dự kiến không đổi.

## Checker

```bash
# 1) Testplan vs SRS CI Linux (BR-01…BR-15) — chạy lại N189, kết quả THẬT:
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan \
  -Path docs/tests/UI-52-testplan.md -Srs docs/ui/11-ci-linux.md
# Kiem artifact [testplan]: docs/tests/UI-52-testplan.md
# INFO BR trong SRS=15 · chua co trong testplan=0
# KET QUA: DAT
# EXIT11=0

# 2) Testplan vs SRS bundle (`BUNDLE-BR-01…12`, hàng U52-b3) — kết quả THẬT:
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan \
  -Path docs/tests/UI-52-testplan.md -Srs docs/ui/12-bundle.md
# Kiem artifact [testplan]: docs/tests/UI-52-testplan.md
# INFO BR trong SRS=12 · chua co trong testplan=0
# KET QUA: DAT
# EXIT12=0

# 3) Cổng tài liệu — kết quả THẬT:
pwsh -File tools/kiem-link-tai-lieu.ps1
# Cong kiem LINK TAI LIEU - goc: D:\Projects\Tools\eCommerce
# Tep .md duoc quet: 520
# Link markdown da kiem : 1555
# Duong dan backtick    : 3345
# PASS - 0 tham chieu chet.
# LINK_EXIT=0
```

- Console Git Bash hiển thị dấu `·` thành `�` do mã hoá; nội dung dòng không đổi.
- **Lint bổ sung cho `BUNDLE-BR-04`** (QA chạy thật): `pnpm --filter @ecommerce/admin-web lint` → **exit 0**
  (`✖ 1 problem (0 errors, 1 warning)` — warning có sẵn `08-xuat-csv.spec.ts` unused var).

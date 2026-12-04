# Testplan `UI-52` — Sinh 236 ảnh chuẩn Linux + bản vá CI + kế hoạch merge `tich-hop/ui` → `main`

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/11-ci-linux.md` §1.4 (BR-01…BR-15), §3.1 (cách sinh ảnh Linux),
  §4.1 (runbook U52-2), §5.3 (bằng chứng cần lưu), §7 (danh sách 236 ảnh). SRS là tài liệu **kiến trúc/triển khai**,
  §1.4 **có** mã `BR-` nên checker testplan đối chiếu được (khác `UI-51`/`D-334`).
- **Nhánh:** `feat/ui-wp52-ci-linux` · **Phiên:** `N185` · **hàng:** `U52-3` (`loai=ui`, chuỗi `ui-2`,
  `docs/agents/bang-phien-ui-2.md`) gồm `qa` (tệp này) · `a11y` (`docs/reviews/UI-52-a11y.md` — **VERDICT: PASS · P1=0**)
  · `rev` (báo cáo `UI-52-review.md`, cùng hàng `U52-3` — chưa có ở thời điểm QA viết tệp này).
- **Quyết định áp:** `D-405` ① (sinh 236 ảnh bằng container Linux ghim `playwright 1.64.1`; lần CI Linux đầu ở `U52-n1`
  là phép thử chấp nhận) · `D-405` ② (CI kiểm toàn bộ config visual; **207 ảnh story là cổng tay có bằng chứng**,
  không phải required check) · `D-406` ① (đọc `axe-matrix-summary.json` đúng trường `tong.tongDem`) · `D-407`
  (merge `main` bằng **một PR gộp** `tich-hop/ui` → `main` sau khi người ký GĐ3 — thay `D-405` ③/`D-406` (2)(3)) ·
  `D-408` (mask `main table thead` ca `#5`, test-only) · `D-409` (style ép bề rộng `<select name="warehouseId">`
  ca `#13`, test-only).
- **Phạm vi tầng (K-06):** WP **hạ tầng CI + ảnh chuẩn**, **0** domain rule, **0** app service, **0** endpoint/DTO mới,
  **0** migration, **0** dòng mã sản phẩm. Tầng Domain/Application/API `200·401·403` **không áp dụng**. Tầng đo phiên này:
  visual route (92 ca) · visual story (386 ca) · axe route (27 route) · axe matrix (108 lượt = 27 × {sáng,tối} × {vi,en})
  · E2E Playwright (8 luồng) · cổng tài liệu + negative control.
- **Nguồn số đo (ghi trung thực):** các lượt visual/axe/E2E do **ORCH chạy** trong `N185`; QA **chỉ đọc log/artefact**
  (`artifacts/agents/sinh-anh-linux/run/N185-*`, `axe-summary.json`, `axe-matrix-summary.json`, `e2e-n185*.log`,
  `artifacts/agents/u52/manifest-sha256.txt`) và chạy lại **các lệnh nhẹ** (`git status`, `git diff`, đếm tệp, phiên bản).
  Không có dòng nào dưới đây nhận QA đã chạy Playwright/axe nặng.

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
| **BR-03** | Ảnh **story** cũng sinh/kiểm trên Linux; 207 `story-*.png`; bộ story **2 lượt sạch** exit 0; nếu không vào CI phải ghi "cổng tay" | **N184:** story sạch #1 **386 passed (13,5m)** exit 0, #2 **386 passed (13,6m)** exit 0 (deploy doc §5). **N185:** `N185-story-round1.log` kết **`386 passed (13.6m)`**, `N185-story-round1.exit` = **`0`**; `--list` = **386** (ORCH đo cùng phiên). Story **không vào CI** — ghi rõ "cổng tay có bằng chứng" tại `docs/ops/UI-52-deploy.md` §7 (`D-405` ②) | Story visual | 🟢 |
| **BR-04** | **Không đổi phép đo**: diff 2 config + `support/manhinh.ts` so `f486072` **rỗng**; §6.3 giữ nguyên | **QA chạy N185:** `git diff --stat f486072 -- apps/admin-web/e2e/visual/playwright.visual.config.ts apps/admin-web/e2e/visual/playwright.story.config.ts apps/admin-web/e2e/visual/support/manhinh.ts` = **rỗng**. Đọc file: `VIEWPORT {1440,900}` (`playwright.visual.config.ts:24`), `maxDiffPixelRatio: 0.001` (`:52`), `locale vi-VN`, `timezoneId Asia/Ho_Chi_Minh`, `deviceScaleFactor: 1` — không đổi | Cấu hình visual | 🟢 |
| **BR-05** | Không bỏ ca/không nới ngưỡng: config visual **92** ca, story **386**; không `test.skip`/`fixme`; `maxDiffPixelRatio 0.001`; `specs/**` chỉ đúng **2 hunk** `#5`/`#13` | **N185:** route `--list` = **92** (log `N184-qa-list.log:94`; ORCH đo lại N185 = 92), `92 passed (6.6m)`; story `--list` = **386**, `386 passed (13.6m)`. **QA chạy:** `git diff --stat f486072 -- …/specs …/specs-story` = `01-tinh.spec.ts` **1 tệp +6 dòng**; `git diff … \| grep -c "test.skip\|fixme"` = **0**; `maxDiffPixelRatio 0.001` còn nguyên. 2 hunk đúng `D-408` (`#5` mask `thead`) + `D-409` (`#13` style `<select>`) | Visual config | 🟢 |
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
| **Visual story** | 386 | **386 ca · 386 passed (13.6m) · exit 0** | `N185-story-round1.log`; `--list` = **386**; N184 có thêm 2 lượt 386/386 |
| **E2E Playwright** (8 luồng) | 8 | **8/8 passed (53.4s) · exit 0** | lượt 2 trên DB sạch mới; lượt 1 **7/8** do ca ⑥ flaky có sẵn — ghi ở §3.4/§4 |
| **Axe route** | 27 route | **27 route · critical 0 · soRouteBoQua 0** | `axe-summary.json` |
| **Axe matrix** | 108 lượt | **108 lượt · critical 0 · soRouteBoQua 0 · soLuotBoQua 0** | `axe-matrix-summary.json`, trường `tong.tongDem` |
| **Negative control** | — | **1 ca: đỏ (exit 1) → xanh (exit 0)** | `NC-UI52-1`, mục `## Negative control` |

- **0 ca mới, 0 test bị nới:** phiên QA **không** sửa test/spec/ngưỡng. Bằng chứng: `git diff f486072 -- …/specs`
  chỉ **+6 dòng** (2 hunk `D-408`/`D-409` test-only, có từ U52-2); **0** dòng `test.skip`/`fixme` mới;
  `maxDiffPixelRatio 0.001` giữ nguyên; **0** dòng mã sản phẩm đổi.
- **Số ca không giảm:** route 92→92; story 386→386; E2E 8→8.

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

- **Công cụ:** `tools/agents/negative-control.ps1` (ORCH chạy) trên tệp **đã commit**; lệnh test hẹp chạy ca `#3 dashboard`
  trong container `u52-sinh-anh` (copy `playwright.visual.config.ts` đã đột biến vào `/work`), runner
  `artifacts/agents/nc-ui52-run.ps1`.
- **Nhóm luật phủ:** **phép đo ảnh** (`BR-04`/`BR-05`) — đột biến **thật** đổi viewport 1 px làm ảnh khác kích thước
  ⇒ so ảnh **phải đỏ**; khôi phục ⇒ **phải xanh**.
- **Kết quả:** **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**, `KET QUA: DAT`; ngày `2026-12-04`, mã `NC-UI52-1`.
- **Khôi phục:** sau khi chạy, `git status`/`git diff` xác nhận `playwright.visual.config.ts` về nguyên trạng (không còn
  dòng `901`); §3.6 đọc lại config cho `1440×900`.
- **Vì sao không có negative control thứ 2:** WP-52 **không** có nhóm luật tiền/tồn/trạng thái/quyền/idempotency
  (0 domain/app-service/endpoint); nhóm "phép đo ảnh" là nhóm quan trọng duy nhất của WP. Không dựng ca giả để đủ số.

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

## Checker

```bash
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan \
  -Path docs/tests/UI-52-testplan.md -Srs docs/ui/11-ci-linux.md
# → exit 0 (kết quả thật ở §3.7)
```

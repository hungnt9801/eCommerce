# Triển khai WP-52 — sinh 236 ảnh chuẩn Linux (chuỗi `ui-2`, phiên N183 sinh + N184 `D-409`, 04/12/2026)

> Phiên `N183` (sinh ảnh) + `N184` (`D-409`, bằng chứng 2 lượt sạch), nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`,
> WP-52 hàng `U52-2` (sinh ảnh Linux + commit).
> Căn cứ: `D-405` ①(a) (sinh bằng container `mcr.microsoft.com/playwright:v1.64.1-noble` trên Linux engine máy dev)
> và `D-405` ② (hợp đồng UI = 27 route + axe + matrix; **207 ảnh story là cổng tay có bằng chứng**, không phải
> required check). Đặc tả: [`docs/ui/11-ci-linux.md`](../ui/11-ci-linux.md) · hàng chuỗi:
> [`docs/agents/bang-phien-ui-2.md`](../agents/bang-phien-ui-2.md) · khuôn hình thức:
> [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) · quyết định: [`docs/nhanh/decisions.md`](../nhanh/decisions.md)
> (`D-405`, `D-408`, `D-409`). Đây là **hàng `U52-2`**: sinh ảnh + commit ảnh; **không** sửa `ci.yml`, **không** đổi mã sản phẩm.

## 0. Cảnh báo phạm vi — đọc trước

- **Chỉ sinh lại ảnh chuẩn** trong `apps/admin-web/e2e/visual/__screenshots__/`, không hậu tố nền tảng (`D-331`).
  **0 dòng mã sản phẩm** bị đổi; thay đổi duy nhất ngoài ảnh là **hai hunk test-only**: `D-408` (một dòng `mask` ở ca
  `#5`) và `D-409` (một dòng `style` ép bề rộng `<select>` ở ca `#13`, dưới đây).
- Bộ 236 ảnh là **ảnh chuẩn dùng chung**; sinh một lần trên Linux này để lần chạy CI Linux đầu tiên ở `U52-n1`
  là **phép thử chấp nhận**, không phải lượt sinh.
- **Story (207 ảnh) không vào CI** — là **cổng tay có bằng chứng** (`D-405` ②). Bản vá `ci.yml` (step `11b`) là việc
  **người** ở `U52-n1`; tệp này **không** chứa và **không** áp bản vá đó.
- **CHẶN ĐÃ GỠ bằng `D-409`** (xem §5): N183 chưa đạt 2 lượt sạch; `N184` xử lý `#13` bằng `D-409` và đo lại
  **2 lượt route + 2 lượt story sạch liên tiếp ĐẠT**.

## 1. Mục đích + phạm vi

- Sinh **236 PNG** chuẩn so ảnh bằng **Linux engine** của máy dev, đúng `D-405` ①(a):
  **29 ảnh non-story** (27 route + 2 `en-*`) + **207 ảnh `story-*`** = **236**.
- Tái sinh **đúng tại chỗ** trong `apps/admin-web/e2e/visual/__screenshots__/`, **không** thêm hậu tố nền tảng,
  **không** thêm/không xoá đường dẫn (BR-08: tập đường dẫn = manifest 236 dòng).
- **Không** đổi mã sản phẩm, **không** đổi ngưỡng `maxDiffPixelRatio 0.001`, viewport `1440×900`, `deviceScaleFactor 1`,
  `locale vi-VN`, `timezone Asia/Ho_Chi_Minh`, `animations: disabled`, **không** `test.skip`/`fixme`, **không**
  `continue-on-error`.
- Story là **cổng tay có bằng chứng**, **không** phải required check (`D-405` ②). Muốn đưa story vào CI phải có `D-xx` mới.

## 2. Môi trường đo được (dùng lại được, không suy đoán)

| Thành phần | Giá trị đo `N183` |
|---|---|
| Image dẫn xuất | `ecommerce-sinh-anh-linux:u52` (commit từ container `u52-build`), dung lượng **5,10 GB**, id `sha256:0d0045e23f87294ecfac329df1ca86ce208af6225b9bef02f0b9bf1b77663470` |
| Image nền | `mcr.microsoft.com/playwright:v1.64.1-noble`, digest `sha256:2f05f8a734509a7b3f26a912639488ee08f58a7b292d14d62271bcff9038768f` |
| Node | `node v24.16.0` |
| pnpm | `10.22.0` |
| .NET | `10.0.400` |
| Playwright | `1.64.1` |
| `fc-match Inter` | `wqy-zenhei.ttc: "WenQuanYi Zen Hei"` (Inter do `next/font` tự host — không lấy từ font hệ thống) |
| Nhân | `uname` → `Linux 6.18.40.1-microsoft-standard-WSL2 x86_64` |
| Bản phân phối | Ubuntu `24.04.5 LTS` |

- Image dựng **một lần**; các lượt sinh/kiểm đều chạy trong cùng image để phép đo tái lập.
- Container làm việc: `u52-sinh-anh`; DB sạch riêng: `ecommerce_u52`; mount `/var/run/docker.sock` cho
  `e2e/support/psql.ts`.
- **Font khi tái hiện runner CI (đo `N196`):** khi cài `fonts-dejavu-core` trong container để giả font runner CI, phải gỡ **cả gói phụ thuộc tự động
  `fonts-dejavu-mono`** (`apt-get remove -y fonts-dejavu-mono`) rồi chạy `fc-cache -f` **trước** khi chạy cổng story; nếu không, `fc-match monospace` đổi sang DejaVu Sans Mono
  ⇒ 3 ảnh story token (`story-semantics-light`, `story-semantics-dark`, `story-typescale`) đỏ **103 896 / 93 177 / 20 306 px** (line box của `<code>` label dùng generic `monospace`).
  Trả font về như image gốc ⇒ story **390 passed (15,5 phút)**, exit 0, **không** `--update`, không đổi baseline; cổng route không bị ảnh hưởng (font app ghim trong `apps/admin-web/app/globals.css`).

## 3. Quy trình tái lập (đã chạy thật, theo thứ tự)

1. **Chuẩn bị** — `pwsh -File tools/sinh-anh-linux.ps1 -CheDo ChuanBi`
   - Tạo container `u52-sinh-anh`, mount `/var/run/docker.sock`, copy `git archive HEAD` vào `/work`, DB sạch `ecommerce_u52`.
2. **Dựng môi trường trong container** — `-CheDo Chay -Phase prepare`
   - `pnpm install --frozen-lockfile` · `dotnet build` · chạy `DbMigrator` · `pnpm build` · `build-storybook`
     (kết thúc **exit 0**).
3. **Trước MỖI lượt đo** (bắt buộc):
   - `docker exec ecommerce-redis redis-cli FLUSHALL` **rồi** drop/create DB `ecommerce_u52`.
   - Vì sao: nếu không xoá Redis, cache OpenIddict giữ application của DB cũ ⇒ **mọi luồng** đỏ
     `EntityNotFoundException OpenIddictApplication` (đã đo). Reset Redis + DB là điều kiện để 8 luồng E2E xanh.
4. **E2E trên DB sạch** — `pnpm --filter @ecommerce/admin-web e2e` (8 luồng) → **8/8 xanh**.
   - Đúng thứ tự của `tools/kiem-tat-ca.ps1 -DayDu`: **E2E trước visual**.
5. **Sinh ảnh** — `-CheDo Chay -Phase sinh` (lượt `--update` **duy nhất**):
   - Route: **92/92 xanh** (**6,8 phút**).
   - Story: **386/386 xanh** (**15,0 phút**).
6. **Kéo ảnh ra** — `-CheDo CopyRa`, rồi kiểm mốc trước khi commit:
   - **163/236 PNG đổi byte**, **73 byte trùng** (đúng cho phép §7.3 của `docs/ui/11-ci-linux.md`).
   - **0 `A`/`D`/tệp lạ**; tập đường dẫn đổi **⊆** danh sách 236 của `f486072` (BR-08).
   - Commit ảnh (một commit ảnh-only) — xem §6.
7. **Báo cáo axe** (đi kèm lượt sinh):
   - Route: `tong.dem.critical = 0`, `soRouteBoQua = 0`.
   - Matrix: `tong.tongDem.critical = 0`, `soRouteBoQua = 0`.
   - Đây là số của **lượt sinh**, dùng làm bằng chứng cổng tay; **không** phải kết luận a11y PASS (`D-405` ②:
     8 `serious` là nợ kế thừa; P1 của `U52-3 a11y` = critical + serious).

### 3.1 Manifest SHA-256

- **236 dòng** (29 route + 207 story) tại `artifacts/agents/u52/manifest-sha256.txt`.
- `artifacts/` **gitignored** — không commit; đây là bằng chứng cục bộ của lượt sinh, kèm dòng tóm tắt trong tài liệu
  (không dán 236 dòng vào đây).
- Tóm tắt: **236 tệp / 163 đổi byte / 73 trùng byte / 0 thêm / 0 xoá**.

## 4. Sự cố đã xử lý trong U52-2 (ghi lại để lần sau không lặp)

1. **Cờ ngắn của `docker` bị PowerShell nuốt** — trong `tools/sinh-anh-linux.ps1`, `Invoke-Docker` là **advanced function**
   nên cờ ngắn `-d/-v/-f/-p` bị hiểu thành common parameter, không tới `docker`. Đã đổi sang cờ dài
   `--detach/--volume/--tag/--file/--parents`.
2. **Container không có `/work`** — image commit tay (không build từ Dockerfile) không sẵn `/work`; script tạo `/work`
   trước khi giải nén `git archive`.
3. **`D-408`** — ca `#5 product/inventory` lệch vì bảng auto-layout co bề rộng cột theo `tbody` (chứa `runId` mới mỗi lượt;
   đo **2 445 px**, ratio **0.01** > `0.001`). Áp recipe `D-338`: thêm **một** dòng mask hẹp `main table thead` cho ca `#5`
   (cùng hình thức các ca `#4/#6/#8/#13/#19/#21/#24`), sinh lại **duy nhất** `05-product-inventory.png`. Không đổi
   `support/manhinh.ts`, không nới ngưỡng, không bỏ ca.

## 5. CHẶN ĐÃ GỠ — 2 lượt sạch liên tiếp route + 2 lượt story ĐẠT (`D-409`, N184)

N183 ghi `#13 pos/bill/list` đỏ trên DB sạch. Nguyên nhân gốc đã xác định và xử lý bằng `D-409` (phiên `N184`, cùng
nhánh/chuỗi): `<select name="warehouseId">` lấy bề rộng **`max-content` của option dài nhất** (`QA-<runId>-<8hex> — Kho QA …`
mang `runId` 17 chữ số mới mỗi lượt, Inter không tabular) vì `.ui-input{width:100%}` **lấn** utility `w-[200px]` trong
flex; bề rộng đổi theo glyph ⇒ khối lọc (`Trạng thái` + `Lọc`) dịch ngang ~12 px.

- **Cơ chế sửa:** thêm **một** dòng `style: "main form select[name='warehouseId']{width:200px!important}"` **test-only** ở ca
  `#13` (qua cửa có sẵn `Ca.style`, áp trước `chup`), ép bề rộng select ⇒ bounding box tất định; tái sinh **hẹp** đúng
  `13-pos-bill-list.png` (không lượt `--update` toàn bộ, xem §5.1). Không đổi `maxDiffPixelRatio 0.001`, không bỏ/skip ca,
  không sửa `support/manhinh.ts`, **0 dòng mã sản phẩm**.

Số đo `N184` (trên DB chuẩn `ecommerce_u52`; giữa hai lượt route reset DB + `FLUSHALL` + chạy lại 8 luồng E2E ⇒ `runId` mới):

| Lượt | Chuẩn bị trước lượt | Kết quả |
|---|---|---|
| Route sạch #1 | `FLUSHALL` + drop/create DB + `DbMigrator` (144 bảng) + E2E **8/8** (53,2 s) | **92 passed (6,6 phút)**, exit 0 |
| Route sạch #2 | `FLUSHALL` + drop/create DB + `DbMigrator` (144 bảng) + E2E **8/8** (52,3 s) | **92 passed (6,7 phút)**, exit 0 |
| Story sạch #1 | (story không cần DB) | **386 passed (13,5 phút)**, exit 0 |
| Story sạch #2 | (story không cần DB) | **386 passed (13,6 phút)**, exit 0 |

- **Kết luận: 2 lượt sạch liên tiếp route + 2 lượt story ĐẠT** — hết phụ thuộc glyph/trạng thái DB ở `#13`.
- **Ghi trung thực:** lần E2E đầu của lượt route #1 (`e2e-n184-r1.log`) đỏ 5 ca do **trạng thái cũ** (`03-nhap-kho` không
  điều hướng sau lưu dù server đã tạo chứng từ `PN-20261204-5154`); sau reset đầy đủ (`e2e-n184-r1b.log`) **8 passed 53,2 s**
  — lần thử đỏ đó **bị loại**, không dùng làm số đo.
- Sau `-CheDo CopyRa`, `git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__/` = **đúng 1 dòng ` M` cho
  `13-pos-bill-list.png`** (thay đổi `D-409` có từ trước); **235 ảnh còn lại byte-identical** qua 4 lượt (không `A`/`D`/tệp lạ).
- Axe (lượt route cuối): route `tong.dem.critical = 0`, `soRouteBoQua = 0`; matrix `tong.tongDem.critical = 0`,
  `soRouteBoQua = 0`, `soLuotBoQua = 0`. `serious = 20` (matrix) là **nợ kế thừa** `D-405` ②, không phải P1 của `U52-2`.
- **Story (386) là cổng tay có bằng chứng** (`D-405` ②), **không** vào CI/không phải required check.
- Log từng lượt (gitignored): `artifacts/agents/sinh-anh-linux/run/N184-route-round{1,2}.log`,
  `N184-story-round{1,2}.log` (+ `e2e-n184-r1b.log`, `e2e-n184-r2.log`).
- **Nợ CSS sản phẩm (có chủ, WP UI sau):** `.ui-input{width:100%}` lấn `w-[200px]`/`w-[150px]` của `<select>` trong flex.
  Khi CSS cố định bề rộng `<select>` (hoặc `packages/ui`) ⇒ **gỡ** dòng `style` của `D-409` + sinh lại đúng `#13` (§5.1).

### 5.1 Sinh lại hẹp — D-409 (một ảnh route) và D-413 (4 ảnh story empty)

**D-409 — tái sinh đúng một ảnh route `#13`.** Dùng khi phải tái sinh **đúng một** ảnh (ví dụ sau khi gỡ `D-409` hoặc chỉnh ca `#13`). **KHÔNG** chạy
`-CheDo Chay -Phase sinh` cho việc này — lượt `sinh` sẽ `--update` **toàn bộ** 92 route + 386 story.

1. Sinh lại hẹp, giới hạn đúng ca `#13` (trong container chuẩn `u52-sinh-anh`):
```bash
docker exec u52-sinh-anh bash -lc 'cd /work && CI=true pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots -g "13 pos/bill/list"'
```
2. Kéo đúng **một** PNG ra host:
```bash
docker cp u52-sinh-anh:/work/apps/admin-web/e2e/visual/__screenshots__/13-pos-bill-list.png apps/admin-web/e2e/visual/__screenshots__/13-pos-bill-list.png
```
Kiểm: `git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__/` phải **đúng 1 ` M`**; rồi chạy **2 lượt kiểm
sạch** route (không `--update`) để xác nhận tất định.

**D-413 — re-baseline hẹp 4 ảnh story empty (cổng tay `D-405` ②, không vào CI).** Dùng **một lần** sau `U52-b2`.
Lý do: thứ tự CSS Vite (Storybook) khác Next nên khai báo `padding` trùng của `.ui-datatable__empty` thắng ở Vite
⇒ ảnh story empty cũ (~80 px) **lệch sản phẩm**; `D-413` ①(1) bỏ khai báo trùng, `.ui-table__td` (`Table.css`,
`padding: var(--table-cell-py) var(--table-cell-px)` = 8/20 px) là **nguồn padding duy nhất** ⇒ route giữ **49 px**
đúng baseline `7bd290d`. Chỉ ảnh story empty phải re-baseline, **0 ảnh route** đổi. Tập ảnh (đo N189, đúng tiền tố
`story-`):

- `story-pat-patterns-datatable-empty-filtered.png`
- `story-pat-templates-crud-danhsach-empty.png`
- `story-pat-templates-crud-danhsach-empty-filtered.png`
- `story-pat-templates-baocao-empty.png`

Ca `story-pat-patterns-datatable-empty` (cùng `renderTable({ rows: [] })`, cùng cell `.ui-datatable__empty`) đã kiểm —
**không** đỏ, **không** nằm trong commit.

1. **Một** lượt `--update-snapshots` **giới hạn đúng ca**, config **story** (trong container chuẩn `u52-sinh-anh`):
```bash
docker exec u52-sinh-anh bash -lc 'cd /work && CI=true pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts --update-snapshots -g "patterns-datatable--empty-filtered|templates-crud-danhsach--empty|templates-baocao--empty"'
```
   **Cấm** `--update` trên `playwright.visual.config.ts` (route) và **cấm** `--update` toàn bộ (không `-g`); **cấm**
   đổi `maxDiffPixelRatio 0.001` hay bất kỳ ngưỡng nào (`D-413` ⑥(3)(5)).
2. Kéo **đúng 4** PNG ra host (không kéo ảnh khác):
```bash
docker cp u52-sinh-anh:/work/apps/admin-web/e2e/visual/__screenshots__/story-pat-patterns-datatable-empty-filtered.png apps/admin-web/e2e/visual/__screenshots__/story-pat-patterns-datatable-empty-filtered.png
docker cp u52-sinh-anh:/work/apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-crud-danhsach-empty.png apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-crud-danhsach-empty.png
docker cp u52-sinh-anh:/work/apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-crud-danhsach-empty-filtered.png apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-crud-danhsach-empty-filtered.png
docker cp u52-sinh-anh:/work/apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-baocao-empty.png apps/admin-web/e2e/visual/__screenshots__/story-pat-templates-baocao-empty.png
```
3. **Bằng chứng bắt buộc** (thiếu ⇒ `blocked`, không tuyên bố xong — `D-413` ⑥(7)):
   - `git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__/` = **đúng 4 dòng ` M`** đúng 4 tệp trên;
     **0** ảnh route (tệp không tiền tố `story-`), **0** `A`/`D`/tệp lạ.
   - **2 lượt story sạch** liên tiếp (không `--update`, không cần DB) đều **386/386**:
```bash
docker exec u52-sinh-anh bash -lc 'cd /work && CI=true pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.story.config.ts'
```
   - **Route 92/92** (một lượt, không `--update`; chuẩn bị DB sạch như §3 — `FLUSHALL` + drop/create + `DbMigrator` + E2E 8/8):
```bash
docker exec u52-sinh-anh bash -lc 'cd /work && CI=true pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts'
```
   - Sau lượt 2, `git status` ảnh **rỗng**; commit **PNG-only**, **một** commit, đúng 4 tệp.
   - Cặp expected/actual từng ảnh phải chứng minh khác biệt **chỉ** là padding dọc ô empty (~24 px); lệch chrome/nhãn/
     màu/hình học ⇒ **dừng, báo `blocked`**, không `--update` ảnh đó (`D-413` ①(2)/⑥(4)). Số đo + cặp ảnh ghi ở
     `docs/tests/UI-52-testplan.md`.
- **Đường lùi `D-413`:** `git revert` **đúng commit ảnh story N189** (PNG-only, 4 tệp) — trả 4 ảnh story empty về mốc
  cũ; nếu muốn trả cả khai báo CSS, thêm lại `padding: var(--space-8) var(--space-4);` vào `.ui-datatable__empty`.
  **Không** đụng ảnh route/bundle; 0 DB · 0 migration · 0 gói.

## 6. Đường lùi

- **Ảnh**: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` — trả đúng tập 236 ảnh về mốc trước chuỗi
  (`f486072` = "đóng chuỗi ui-1 + mở chuỗi ui-2"). Ảnh chỉ là dữ liệu đo, không có dữ liệu nghiệp vụ.
- **Image/container**: `-CheDo Don` để dọn container, rồi `docker rmi ecommerce-sinh-anh-linux:u52` (và container
  `u52-build` nếu còn). Không ảnh hưởng môi trường dev khác.
- **DB `ecommerce_u52`**: chỉ chứa fixture, **không có dữ liệu thật** ⇒ drop được. Không đụng DB dev/production.
- **`D-408`**: lùi bằng cách xoá **đúng một dòng** `mask: (page) => [page.locator("main table thead")]` (+ comment)
  trong ca `#5` của `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`, rồi sinh lại `05-product-inventory.png`
  trong môi trường Linux chuẩn. `git revert` commit `D-408` (test-only) nếu cần.
- **`D-409`**: xoá **đúng một dòng** `style: "main form select[name='warehouseId']{width:200px!important}"` (+ comment)
  trong ca `#13` của `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`, sinh lại **đúng một** `13-pos-bill-list.png`
  theo §5.1, trả BR-05 về câu "một hunk"; `git revert` commit `D-409` (test-only) nếu cần. 0 DB · 0 migration.
- **Commit ảnh**: `git revert` đúng commit ảnh (một commit ảnh-only, không gộp việc khác); không `force-push`.
- **`ci.yml` (BR-14)**: lùi bằng `git revert` **đúng một** commit áp bản vá `ci.yml` (step `11b`, việc người ở `U52-n1`).
  Không sửa tay ngược, không `force-push`; `ops` không đụng `.github/workflows/ci.yml` trong WP-52.
- **Workflow tạm (BR-14)**: **không dùng** — `D-405` ① chọn (a) (container Linux trên máy dev), nên **không có tệp
  workflow tạm nào** phải gỡ. Nếu sau này dùng cách (b) thì gỡ bằng xoá tệp + **một** commit riêng.
- **Branch protection**: **không** đổi tên/required check, **không** đổi branch protection, **không** `force-push`.
  Ba đường lùi trên (ảnh · image/DB · `ci.yml`/workflow tạm) là toàn bộ phạm vi BR-14.

## 7. Ghi rõ ranh giới việc

- **Story không vào CI** — 207 ảnh `story-*` là **cổng tay có bằng chứng** ở `U52-2`/`U52-3`, không phải required check
  (`D-405` ②).
- **Bản vá `ci.yml` step `11b`** (đọc `axe-summary.json` + `axe-matrix-summary.json`, `critical = 0` và
  `soRouteBoQua = 0`, fail-closed khi thiếu báo cáo) là việc **người** ở **`U52-n1`**, **một commit riêng**; **không**
  thuộc tệp này và `ops` không sửa `.github/workflows/ci.yml`.
- **Không** đổi branch protection, **không** đổi tên/required check.

## 8. Liên kết

- Đặc tả: [`docs/ui/11-ci-linux.md`](../ui/11-ci-linux.md) — §1.4 (BR-01/02/06/07/08/09/10/12/13), §3.1, §3.2, §4.
- Hàng chuỗi: [`docs/agents/bang-phien-ui-2.md`](../agents/bang-phien-ui-2.md) — `U52-2`/`U52-n1`.
- Khuôn hình thức: [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) · [`docs/ops/UI-51-deploy.md`](UI-51-deploy.md).
- Quyết định: [`docs/nhanh/decisions.md`](../nhanh/decisions.md) — `D-405` (①(a) sinh Linux, ② story là cổng tay),
  `D-408` (mask `thead` ca `#5`), `D-409` (`style` ép bề rộng `<select>` ca `#13`, 2 lượt sạch N184), `D-331`
  (một bộ ảnh, không hậu tố nền tảng), `D-338`/`D-364` (recipe mask hẹp).
- Công cụ: `tools/sinh-anh-linux.ps1` (các chế độ `ChuanBi`/`Chay`/`CopyRa`/`Don`) · `tools/kiem-tat-ca.ps1 -DayDu`
  (thứ tự E2E trước visual).

## 9. G6 N186 — đo trong container Linux (`D-410`)

> Phiên `N186`, hàng `U52-4` (G6, nhánh `feat/ui-wp52-ci-linux`). **F6 ops**: xác nhận đường lùi BR-14 + ghi số đo
> G6 trung thực. Bằng chứng: `artifacts/agents/n186-g6/` và `artifacts/agents/n186-e2e-manual.log` (gitignored).

### 9.1 Môi trường cổng đầy đủ từ WP-52 là **Linux** (`D-410`)

- Sau khi bộ ảnh chuẩn chuyển sang Linux (`D-331`/`D-405` ①), `kiem-tat-ca.ps1 -DayDu` chỉ **hợp lệ** trong Linux:
  container đúng image sinh ảnh (`ecommerce-sinh-anh-linux:u52` / `u52-sinh-anh`, Ubuntu 24.04) **hoặc** CI
  `ubuntu-latest` ở `U52-n1`.
- **Windows không còn là cổng đầy đủ**: đo N186 chạy riêng `01-tinh.spec.ts` trên Windows → **19/19 failed**, ca tĩnh
  `/login` lệch **3318 px (ratio 0.01)** do font/rasterization (không phải dữ liệu); Windows còn **bỏ qua** bước bundle
  (`D-361` ①(5)) và perf (`D-360` ②/`D-335`) nên là cổng **yếu hơn**. Log: `artifacts/agents/n186-visual-win-probe.log`.

### 9.2 Số đo N186 trong container `u52-sinh-anh`

Môi trường: Ubuntu 24.04, image `ecommerce-sinh-anh-linux:u52`, DB sạch riêng `ecommerce_u52_n186`, Redis db15.

| Bước | Kết quả đo | Nguồn |
|---|---|---|
| 1–11 (dọn · build · unit · integration · mermaid · cổng tài liệu · typecheck · lint · contrast · storybook · i18n) | **xanh**: unit **2691**, integration **171**, mermaid **214 khối/0 lỗi**, FE typecheck **0 lỗi**, Vitest **162**, i18n **1661 = 1661** | `g6c-committed-baseline.log` |
| 12 — ngân sách bundle | **ĐỎ 9/9 route 317–322 KB > 200 KB**; **5 route vượt baseline đăng ký 261–272 KB** (`order/manage`, `customer/list`, `pos/bill/list`, `promotion`, `notifications/queue`) ⇒ **G6 chưa xanh** | `g6c-committed-baseline.log` |
| 12–15 — với baseline **tạm chỉ trong bản sao container** | **xanh** (bundle + gen:api + bất biến DB + test cổng kiểm) | `fe-bundle-diag.log` |
| 16 — p95 DataTable (2 story) | **p95 28,20 / 17,90 ms** (median 16,70 / 16,60; ngưỡng 16,7) — container Docker Desktop chia CPU ⇒ **chưa kết luận**, chờ CI Linux `U52-n1` | `fe-perf-datatable.log` |
| 17 — E2E Playwright (chạy tay) | **8/8 xanh (52,2 s)** | `n186-e2e-manual.log` |
| 18 — so ảnh 27 route + matrix (chạy tay) | **92/92 passed (6,7 m)**; axe matrix `critical = 0`, `soRouteBoQua = 0` | `visual-linux.log` |

- **Kết luận trung thực:** G6 **chưa xanh** — bước bundle đỏ trên baseline đã commit; p95 **chưa kết luận** (số đo
  container không thẩm quyền). E2E **8/8** và visual **92/92** là số đo **đạt** trong container.

### 9.3 Không làm gì để "cho xanh"

- **Không** đổi ngưỡng `200 KB` / `16,7 ms` / `maxDiffPixelRatio 0.001`, không bỏ/tắt bước, không `continue-on-error`.
- **Không** ghi baseline bundle Linux (317–322 KB) vào repo — chỉ là **số đo trong container**; `D-361` ①(6): lệch
  **> 16 KiB/route** so số Windows đã commit ⇒ **dừng, báo ORCH**, không tự sửa cho xanh.
- **Không** sửa `.github/workflows/ci.yml` (bản vá step `11b` là việc người ở `U52-n1`).

### 9.4 Trạng thái + câu chuyển người

- `U52-4` = **`PH blocked`**; **không** fast-forward `tich-hop/ui` khi G6 chưa xanh (`M3`/`D-410` ⑥(5)).
- Câu chuyển người: **(a)** hướng xử lý bundle sau khi có số CI Linux; **(b)** xác nhận `D-410`; **(c)** chạy
  `U52-n1` để lấy số thẩm quyền (bundle + p95 + visual trên `ubuntu-latest`).
- **Đường lùi phần này**: `git revert` dòng `D-410`; chạy lại G6 trên Windows sau khi khôi phục bộ ảnh Windows
  (`git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__`) hoặc trên CI Linux. **0** dòng mã · **0** DB ·
  **0** migration.

## 10. G6 N190 — đo trong container Linux (`D-410`)

> Phiên `N190`, chuỗi `ui-2`, hàng `U52-4` (**F6 OPS + G6**), nhánh `feat/ui-wp52-ci-linux`. Mã đo = `bab11f0`
> (HEAD nhánh WP). Mục này **chỉ ghi số đo + điều kiện tái lập + đường lùi**; **không** đổi ngưỡng, **không** sửa
> `.github/workflows/ci.yml`, **không** đụng mã sản phẩm, **không** tuyên bố G6 xanh. §9 (N186) giữ nguyên làm lịch sử.
> Bằng chứng (gitignored, không commit): `artifacts/agents/n190-g6h.log` (exit 1), `n190-test-cong.log`,
> `n190-fe-perf-datatable.log`, `n190-e2e.log` (8/8), `n190-visual.log` (92/92), `n190-axe-summary.json`,
> `n190-axe-matrix-summary.json`.

### 10.1 Môi trường đo (`N190`)

| Thành phần | Giá trị đo `N190` |
|---|---|
| Container / image | `u52-sinh-anh` / `ecommerce-sinh-anh-linux:u52` |
| Bản phân phối | Ubuntu `24.04` |
| .NET | `10.0.400` |
| Node | `v24.16.0` |
| pnpm | `10.22.0` |
| DB sạch riêng | `ecommerce_u52_n190` — **144 bảng** sau `DbMigrator` |
| Redis | db**12** (`redis-cli -n 12 FLUSHDB` trước lượt) |
| Mã nguồn `/work` | `git -c core.autocrlf=false -c core.eol=lf archive HEAD` — **LF**, khớp blob/CI |
| `.next` / storybook | `.next` build từ đúng mã `bab11f0`; storybook do chính cổng build lại |

### 10.2 Số đo `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` trong container

Lượt cổng chạy trong container `u52-sinh-anh`: bước **1–15 xanh**, bước **16 đỏ**, **exit 1**.

| Bước | Kết quả đo `N190` |
|---|---|
| 1 — dọn | xanh |
| 2 — build | `dotnet build eCommerce.slnx --no-incremental /nodeReuse:false` exit 0, **0 lỗi**, **162,5 s** (9 warning có sẵn, **không** mới) |
| 3 — unit | **2691/2691** (9,9 s) |
| 4 — integration | **171/171** (24,3 s) — PostgreSQL Testcontainers thật |
| 5 — mermaid | **214 khối / 0 lỗi** |
| 6 — cổng tài liệu WP-52 | **xanh** (07 ghi "Không có tài liệu feature") |
| 7 — FE typecheck + Vitest | xanh |
| 8 — lint | xanh |
| 9 — contrast | xanh |
| 10 — build-storybook | xanh |
| 11 — i18n | **1661 = 1661** |
| 12 — ngân sách bundle | **9/9 < 204 800 B** (xem bảng dưới) |
| 13 — gen:api | **0 diff** |
| 14 — bất biến DB | **25/25** |
| 15 — test-cổng | **63/63** |
| 16 — p95 DataTable (2 story) | **ĐỎ** — xem §10.3 ⇒ **exit 1** |

- Bundle route (byte, ngưỡng **204 800 B**): `product/item` **183 868** · `inventory/bill` **200 008** ·
  `order/manage` **185 740** · `customer/list` **184 202** · `pos/bill/list` **188 869** · `promotion` **185 489** ·
  `notifications/queue` **187 849** · `notifications/batches` **173 213** · `notifications/templates` **185 150**.

### 10.3 Bước 16 đỏ — p95 DataTable (chưa kết luận)

| Story | p95 | median | max | frame |
|---|---|---|---|---|
| `patterns-datatable--rows-1000` | **17,10 ms** | 16,70 | 19,70 | 122 |
| `templates-crud-danhsach--rows-1000` | **18,20 ms** | 16,70 | 24,70 | 121 |

- Ngưỡng **16,7 ms**: cả hai p95 vượt ⇒ cổng **exit 1** và dừng.
- Theo **`D-410` ①(2)**: số p95 trong **Docker Desktop không có thẩm quyền** (CPU chia sẻ) ⇒ ghi
  **"chưa kết luận, chờ CI Linux `U52-n1`"**. **Không** đổi ngưỡng `16,7 ms`, **không** bỏ/tắt bước, **không**
  `continue-on-error` để xanh.

### 10.4 E2E + visual chạy tay sau lượt cổng

Do bước 16 dừng cổng, bước **17 (E2E)** và **18 (visual)** **không chạy trong lượt cổng**; ORCH chạy tay ngay sau
trên **cùng DB mới reset**, đúng thứ tự tài liệu (**E2E trước visual**):

| Bước | Kết quả đo `N190` |
|---|---|
| 17 — E2E `tools/e2e.ps1` | **8/8 passed (1,2 m)** |
| 18 — visual route `playwright.visual.config.ts` | **92/92 passed (6,8 m)**, **không `--update`** |
| axe route / matrix | route + matrix `critical = 0`, `soRouteBoQua = 0`; matrix `serious = 20` là **nợ kế thừa** `D-405` ② |

### 10.5 Điều kiện môi trường bắt buộc đã dùng (để tái lập)

Đây là **thích ứng Docker-in-Docker**, **không** nới cổng, **không** bỏ test nào; ghi rõ để lượt sau tái lập đúng:

1. Giải nén mã bằng `git -c core.autocrlf=false -c core.eol=lf archive HEAD` (máy dev có `core.autocrlf=true` ⇒ archive
   mặc định ra CRLF; CRLF làm `gen:api` báo drift giả và `test-cong-kiem` ca **B2** không khớp). Trước khi build:
   `dotnet build-server shutdown` + xoá `src/eCommerce.Web/obj|bin` (Razor từng báo **RZ1021 giả** khi cache/CRLF cũ).
2. `TESTCONTAINERS_RYUK_DISABLED=true` và `TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal` (Ryuk không bind được
   socket Docker Desktop từ trong container; cổng công bố chỉ tới được qua `host.docker.internal`). Integration vẫn chạy
   **thật** trên PostgreSQL Testcontainers, **171/171**.
3. Copy `tools/node_modules` (jsdom, mermaid) vào `/work/tools` — image không có sẵn; thiếu thì bước mermaid
   `ERR_MODULE_NOT_FOUND`.
4. `MSBUILDDISABLENODEREUSE=1` + `UseSharedCompilation=false` khi chạy cổng (ổn định build Razor trong container;
   **không** đổi kết quả kiểm).
5. Reset trước lượt: drop/create DB `ecommerce_u52_n190` + `DbMigrator` (**144 bảng**) + `redis-cli -n 12 FLUSHDB`.

### 10.6 Kết luận trung thực

- **G6 CHƯA XANH** — chỉ đỏ ở **bước 16 p95** (số container **không thẩm quyền** theo `D-410` ①(2)); bước 1–15 xanh.
- `U52-4` = **`PH blocked`**; **KHÔNG** fast-forward `tich-hop/ui` (`M3`, `D-410` ⑥(5)).
- Phép thử **thẩm quyền** là **CI Linux `U52-n1`** (hàng **người**, **2 lượt**): đây mới là số dùng để kết luận
  bundle + p95 + visual trên `ubuntu-latest`. E2E **8/8** và visual **92/92** là số đo **đạt** trong container.

### 10.7 Đường lùi (xác nhận §6 vẫn đúng, bổ sung)

- **Ảnh**: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` (trả tập 236 ảnh về mốc trước chuỗi).
- **Image/container**: `-CheDo Don` dọn container, rồi `docker rmi ecommerce-sinh-anh-linux:u52` (và `u52-build` nếu còn).
- **DB `ecommerce_u52_n190`**: chỉ chứa fixture, **không** có dữ liệu thật ⇒ drop được.
- **Trong `N190`: 0 dòng mã sản phẩm · 0 migration · 0 gói · 0 thay đổi `ci.yml` · 0 ảnh baseline đổi.**
- **Không** đụng DB dev/production, **không** `DROP DATABASE` ngoài DB fixture, **không** `FLUSHALL` toàn cục
  (chỉ `FLUSHDB` **db12**).

## 11. N191 — BR-08 đổi sang median/max (`D-414`)

> Phiên `N191`, hàng `U52-b4`, nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`. `ops` chỉ sửa `tools/*.ps1` +
> mục này; **không** sửa `.github/workflows/**`, **không** đụng `apps/admin-web/**`, **không** commit.
> `D-414` (người chốt, 05/12/2026) thay tiêu chí `BR-08` cũ *"p95 ≤ 16,7 ms"* (`D-360` ②).

### 11.1 Tiêu chí mới

- Mỗi story `1000Rows` phải có **median ≤ 16,7 ms** **và** **max ≤ 25 ms**.
- **p95 vẫn in** trong dòng kết quả để theo dõi nhưng **KHÔNG** quyết định đỏ/xanh.
- Giữ nguyên: số frame tối thiểu (harness bắt `frames > 30` và cửa sổ đo ≥ 2000 ms), kịch bản cuộn
  `.ui-datatable__scroll` liên tục, 1000 dòng, viewport 1440×900, `tatCaDat === true` và ≥ 2 story.
- Ngưỡng tham số hoá: `-NguongMedianMs` (mặc định **16,7**) · `-NguongMaxMs` (mặc định **25**).
  **Không** nới ngưỡng để cho xanh.

### 11.2 Vì sao

CI Linux run `47436595759` đo:

| Story | p95 | median | max |
|---|---|---|---|
| `patterns-datatable--rows-1000` | 17,20 ms | **16,70 ms** | 22,70 ms |
| `templates-crud-danhsach--rows-1000` | 18,70 ms | **16,60 ms** | 21,20 ms |

Median = đúng một khung 60 fps; p95 vượt 16,7 ms do lượng tử nhịp màn hình, **không phải giật nhìn thấy**.
Khung > 25 ms mới là giật thật ⇒ `D-414` chuyển cổng sang median/max.

### 11.3 Lệnh kiểm

- **CI Linux (thật)** — bước 16 của `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (chỉ chạy Linux):
  `pwsh -File tools/kiem-hieu-nang-datatable.ps1` — đọc `apps/admin-web/e2e/visual/.run/perf-story-patterns-summary.json`
  do harness Playwright sinh (kiểm mtime + chạy `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts
  --grep 'perf.*60fps'`).
- **Tất định (Windows/Linux, không cần Playwright/storybook)**:
  `pwsh -File tools/kiem-hieu-nang-datatable.ps1 -ChiDocBaoCao -TepBaoCao <tep.json>` — đọc đúng tệp chỉ định,
  đánh giá y hệt, exit 0/1; exit 2 = thiếu tệp/cấu hình.
- **Test của cổng**: `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` — nhóm `P1`–`P7` (`D-414`) gồm negative
  control bắt buộc (max 26,0 ⇒ 1; median 16,8 ⇒ 1; p95 18,7 + median/max đạt ⇒ 0).

### 11.4 Phụ thuộc harness (không thuộc `ops`)

`tatCaDat`/`pass` do `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` sinh; `qa` sửa
`pass = median <= 16.7 && max <= 25` trong lượt của họ. Cổng PowerShell **vẫn tự** đánh giá median/max từng story
(theo `stories[]`), `tatCaDat === true` chỉ là kiểm nhất quán fail-closed — không phụ thuộc mù vào cờ do harness sinh.

### 11.5 Đường lùi

- `git revert` **đúng commit** đổi tiêu chí (`tools/kiem-hieu-nang-datatable.ps1`, `tools/kiem-tat-ca.ps1`,
  `tools/test-cong-kiem.ps1`, mục §11 này) — trả `BR-08` về `p95 ≤ 16,7 ms` cũ; `qa` revert sửa harness tương ứng.
- **0** DB · **0** migration · **0** gói · **0** ảnh baseline · **không** đổi `ci.yml` / branch protection.
- Khi hỏng: báo `ORCH` chuỗi `ui-2` và người chốt `D-414` (không tự nới ngưỡng, không tắt bước).

## 12. N192 — G6 trong container Linux: bước 1–15 xanh, bước 16 đỏ do nhiễu máy (`D-410` ①(2))

> Phiên `N192`, hàng `U52-4` (**F6 OPS + G6**), nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`. Mã nguồn = HEAD
> `030d683` (mã code khớp `dc90bb4`; N191–N192 chỉ thêm tài liệu/registry). Mục này **chỉ ghi số đo + điều kiện
> tái lập + đường lùi**; **không** đổi ngưỡng, **không** sửa `.github/workflows/ci.yml`, **không** đụng mã sản
> phẩm, **không** tuyên bố G6 xanh. §9 (N186), §10 (N190), §11 (N191) giữ nguyên làm lịch sử.

### 12.1 Môi trường đo (`N192`)

| Thành phần | Giá trị đo `N192` |
|---|---|
| Container / image | `u52-sinh-anh` / `ecommerce-sinh-anh-linux:u52` |
| Bản phân phối | Ubuntu `24.04` |
| .NET / Node / pnpm / pwsh | `10.0.400` / `v24.16.0` / `10.22.0` / PowerShell `7.4.6` |
| DB sạch riêng | `ecommerce_u52_n192` — **144 bảng**, **66** migration sau `DbMigrator` (không xoá DB nào) |
| Redis | **db10** (đo `DBSIZE = 0` trước lượt; **không** `FLUSHDB`/`FLUSHALL` DB có dữ liệu) |
| Mã nguồn `/work` | `git -c core.autocrlf=false -c core.eol=lf archive HEAD` — **LF** |
| Biến môi trường | `GITHUB_HEAD_REF=feat/ui-wp52-ci-linux` · `TESTCONTAINERS_RYUK_DISABLED=true` · `TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal` · `MSBUILDDISABLENODEREUSE=1` · `UseSharedCompilation=false` |
| `tools/node_modules` | có (copy từ máy dev theo §10.5) |

### 12.2 Điều kiện bắt buộc trước cổng — `.next` phải build NGAY trước cổng

Lượt 1 (`04:39–04:43`) dừng ở **bước 12** với `exit 2`: `.next` cũ hơn mã nguồn vừa đồng bộ (`mtime(BUILD_ID) <
mtime mới nhất của app/components/lib, packages/ui/src, pnpm-lock.yaml`) — đúng `D-361` ①(5). Đã chạy lại
`pnpm build` trong container (`exit 0`, `BUILD_ID` mới `04:44Z`) rồi chạy lại cổng. **Không** sửa cổng, **không**
bỏ bước; đây là điều kiện tái lập, không phải nới ngưỡng.

### 12.3 Số đo lượt cổng đầy đủ (`04:45:30–04:55:49`)

Bước **1–15 XANH**, bước **16 ĐỎ**, **exit 1**.

| Bước | Kết quả đo `N192` |
|---|---|
| 1 — dọn | xanh |
| 2 — build | `dotnet build ... --no-incremental /nodeReuse:false` exit 0, **0 lỗi**, **169,5 s** (9 warning có sẵn) |
| 3 — unit | **2691/2691** (10,6 s) |
| 4 — integration | **171/171** (22,8 s) — PostgreSQL Testcontainers thật |
| 5 — mermaid | **214 khối / 0 lỗi** |
| 6 — cổng tài liệu WP-52 | **XANH** (`07` ghi "Không có tài liệu feature") |
| 7 — FE typecheck + Vitest | typecheck **0 lỗi** |
| 8 — lint | **0 error / 1 warning** |
| 9 — contrast | theme tối **28/28**; 5 WARN theme sáng là nợ `D-344` Q1 |
| 10 — build-storybook | xanh (20,3 s) |
| 11 — i18n | **1661 = 1661** |
| 12 — ngân sách bundle | **9/9 < 204 800 B** (max `inventory/bill` **200 007 B**) |
| 13 — gen:api | **0 diff** |
| 14 — bất biến DB | **25/25** |
| 15 — test-cổng | **xanh** (344,4 s; 63/63) |
| 16 — p95 DataTable (2 story) | **ĐỎ** — xem §12.4 ⇒ **exit 1** |

- Bundle route (byte, ngưỡng **204 800 B**): `product/item` **183 867** · `inventory/bill` **200 007** ·
  `order/manage` **185 739** · `customer/list` **184 201** · `pos/bill/list` **188 868** · `promotion` **185 488** ·
  `notifications/queue` **187 848** · `notifications/batches` **173 212** · `notifications/templates` **185 149**.

### 12.4 Bước 16 đỏ — max spike trên Docker Desktop (không kết luận)

| Lượt | Story | median | max | p95 | frame | Kết luận |
|---|---|---|---|---|---|---|
| Cổng lượt 2 | `patterns-datatable--rows-1000` | 16,70 | **32,90** | 17,20 | 122 | **VƯỢT** |
| Cổng lượt 2 | `templates-crud-danhsach--rows-1000` | 16,70 | 21,40 | 18,70 | 122 | đạt |
| Perf riêng #1 | `patterns-datatable--rows-1000` | 16,70 | 21,30 | 17,40 | 122 | đạt |
| Perf riêng #1 | `templates-crud-danhsach--rows-1000` | 16,70 | **32,60** | 19,60 | 120 | **VƯỢT** |
| Perf riêng #2 | `patterns-datatable--rows-1000` | 16,70 | **31,20** | 18,40 | 121 | **VƯỢT** |
| Perf riêng #2 | `templates-crud-danhsach--rows-1000` | 16,70 | **27,70** | 19,80 | 121 | **VƯỢT** |
| Perf riêng #3 | `patterns-datatable--rows-1000` | 16,70 | **219,20** | 18,70 | 109 | **VƯỢT** |
| Perf riêng #3 | `templates-crud-danhsach--rows-1000` | 16,75 | **33,50** | 29,70 | 115 | **VƯỢT** |
| Perf riêng #4 | `patterns-datatable--rows-1000` | 17,20 | **54,60** | 32,20 | 105 | **VƯỢT** |
| Perf riêng #4 | `templates-crud-danhsach--rows-1000` | **32,30** | **47,20** | 46,00 | 62 | **VƯỢT** |

- Median đạt **16,70 ms** ở đa số lượt; các khung **> 25 ms** (tới **219,20 ms**) là **spike scheduler/GC** của
  Docker Desktop khi máy host bận (đo host: 4 vCPU chia sẻ, nhiều trình duyệt của người dùng, RAM trống ~2 GB).
  Đây **chưa** phải kết luận về sản phẩm: `D-410` ①(2) quy ước **số container Docker Desktop không thẩm quyền**
  cho hiệu năng; **số thẩm quyền là CI Linux `ubuntu-latest` máy rảnh ở `U52-n1` (2 lượt)**.
- **Không** nới `16,7`/`25`, **không** bỏ/tắt bước, **không** `continue-on-error`, **không** đổi kịch bản/1000 dòng/viewport.
- E2E và visual **không chạy trong lượt cổng** (cổng dừng ở bước 16). Ở **cùng mã code** (`dc90bb4`), N191 đã đo
  E2E **8/8 × 2 lượt** trên DB sạch và visual route **92/92** + **236/236 PNG byte-identical**; N192 không tuyên bố
  lại các số đó là của mình.

### 12.5 Kết luận trung thực

- **G6 CHƯA XANH trong container**: bước 1–15 xanh, bước 16 đỏ do nhiễu máy.
- `U52-4` = **`PH blocked`**; **KHÔNG** fast-forward `tich-hop/ui` (`M3`, `D-410` ⑥(5)).
- **Phép thử thẩm quyền** là **CI Linux `U52-n1`** (hàng **người**, **2 lượt**).
- **Trong `N192`: 0 dòng mã sản phẩm · 0 migration · 0 gói · 0 thay đổi `ci.yml` · 0 ảnh baseline đổi.**
- **Không** đụng DB dev/production; **không** `DROP DATABASE`; **không** `FLUSHALL`; DB `ecommerce_u52_n192`
  chỉ chứa fixture (144 bảng, 0 dữ liệu thật) ⇒ drop được khi cần.

### 12.6 Đường lùi (xác nhận §6/§10.7/§11.5 vẫn đúng)

- **Ảnh**: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` (trả tập 236 ảnh về mốc trước chuỗi).
- **Image/container**: `pwsh -File tools/sinh-anh-linux.ps1 -CheDo Don`, rồi `docker rmi ecommerce-sinh-anh-linux:u52`.
- **DB `ecommerce_u52_n192`** + Redis **db10**: chỉ fixture/cache của lượt đo, **không** dữ liệu thật ⇒ drop/flush được.
- **Mã N191/N192** (nếu cần): `git revert` theo nhóm commit `feat`/`test`/`chore`/`docs`; **0** DB · **0** migration ·
  **0** gói · **0** ảnh baseline đổi.

## 13. N193 — D-415: mỗi story 3 lượt, đạt ≥ 2/3

> Phiên `N193`, hàng `U52-b5`, nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`. `ops` chỉ sửa
> `tools/kiem-hieu-nang-datatable.ps1`, `tools/test-cong-kiem.ps1`, chú thích bước 16 của `tools/kiem-tat-ca.ps1`
> và mục này; **không** sửa `apps/admin-web/**`, `test/**`, `docs/ui/**`, `docs/tests/**`, **không** đổi lệnh/ngưỡng
> của cổng. `D-415` (người chốt, 05/12/2026) thay quy tắc `BR-08` của `D-414` (**một lượt/story**) bằng **3 lượt độc
> lập/story, story ĐẠT khi ≥ 2/3 lượt đạt**.

### 13.1 Tiêu chí (không đổi ngưỡng)

- Mỗi story `1000Rows` chạy **đúng 3 lượt độc lập**; mỗi lượt xét **median ≤ 16,7 ms VÀ max ≤ 25 ms**.
- Story **ĐẠT** khi **≥ 2/3 lượt đạt**. Thiếu/thừa lượt ⇒ **KHÔNG ĐẠT** (fail-closed).
- **16,7 ms / 25 ms KHÔNG đổi**; **p95 vẫn in** (median, max, p95, frames) nhưng **không chặn**.
- Cổng tổng chỉ ĐẠT khi: mọi story ĐẠT, ≥ 2 story phân biệt, `tatCaDat === true`, Playwright exit 0.
- Lý do: một lượt đơn lẻ có thể dính spike scheduler/GC (Docker Desktop từng đo max 219,20 ms — §12.4); 3 lượt +
  quy tắc ≥ 2/3 vẫn bắt được giật thật (2/3 lượt vượt là ĐỎ) mà không phải nới bất kỳ ngưỡng nào.

### 13.2 Thay đổi harness + công cụ

- **Harness (`qa`, không thuộc `ops`)** — `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` sinh
  `perf-story-patterns-summary.json` dạng **mảng phẳng 2 story × 3 lượt**:
  `{ taoLuc, nguongMedianMs:16.7, nguongMaxMs:25, nguongP95Ms:16.7, soLanMoiStory:3, soLanDatToiThieu:2,
  stories:[{id, lan, median, max, p95, frames, …, pass} × 6], tatCaDat:bool }`.
- **Công cụ (`ops`)** — `tools/kiem-hieu-nang-datatable.ps1`:
  - `DanhGia-BaoCaoPerf` **nhóm `stories` theo `id`** (giữ thứ tự xuất hiện), mỗi story phải **đúng 3 lượt**
    (thiếu/thừa ⇒ exit 1, in `CAN DUNG 3 luot`).
  - In **đủ 3 lượt/story** (median, max, p95, frames, `dat`/`VUOT`; dùng `lan` nếu có, không thì 1..3), rồi dòng
    `=> x/3 luot dat [DAT|VUOT]`; dòng kết luận ghi rõ quy tắc ≥ 2/3 (`D-415`).
  - Giữ nguyên exit 2 (môi trường/cấu hình), `-ChiDocBaoCao`, `-TepBaoCao`, `-NguongMedianMs`, `-NguongMaxMs`,
    `-SoStoryToiThieu`; SYNOPSIS/DESCRIPTION cập nhật `D-415`. **Không** nới ngưỡng.
- `tools/kiem-tat-ca.ps1`: **chỉ chú thích** bước 16 thêm `D-415`; **không** đổi lệnh/ngưỡng/thứ tự bước.
- `tools/test-cong-kiem.ps1` nhóm `1c-3`: dựng lại P1–P10 trên JSON tạm đúng shape (3 lượt/story).

### 13.3 Kết quả THẬT của nhóm `1c-3` (N193, Windows, `-ChiKiemMoc`)

Lệnh: `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` → **nhóm `1c-3` 10/10 ĐẠT**.

| Ca | Dữ liệu (một story đích) | Kỳ vọng | Exit thật |
|---|---|---|---|
| P1 | 2 story × 3/3 lượt đạt (median 16,6/16,7 · max 24,9/25,0) | 0 | **0** |
| P2 | 3/3 lượt max 26,0 (cả 3 lượt vượt) | 1 | **1** |
| P3 | 2/3 lượt max 26,0 (chỉ 1 lượt đạt) | 1 | **1** |
| P4 | 1/3 lượt max 26,0 (2 lượt đạt) | 0 (quy tắc D-415) | **0** |
| P5 | 2/3 lượt median 16,8 (max đạt) | 1 (median chặn) | **1** |
| P6 | p95 18,7 cả 3 lượt, median/max đạt | 0 (p95 không chặn) | **0** |
| P7 | `tatCaDat=false` dù mọi lượt đạt | 1 (fail-closed) | **1** |
| P8 | `-NguongMaxMs 30`, max 26,0 cả 3 lượt | 0 (tham số hoạt động) | **0** |
| P9 | `-ChiDocBaoCao` thiếu tệp | 2 | **2** |
| P10 | story chỉ có 2 lượt (thiếu 1) | 1 (fail-closed) | **1** |

Kiểm trực tiếp công cụ (tệp JSON tạm, không chạm báo cáo thật):

- tệp **6 lượt** (2 story × 3, đều đạt) → `-ChiDocBaoCao -TepBaoCao <tep>` **exit 0**, in đủ 3 lượt/story +
  `=> 3/3 luot dat [DAT]`.
- tệp **2 lượt** (một story thiếu 1 lượt) → **exit 1**, in `=> 2/3 luot dat [VUOT]` +
  `CAN DUNG 3 luot doc lap (D-415)`.

Tổng `test-cong-kiem -ChiKiemMoc`: **66/67 ĐẠT, 1 HỎNG** — ca đỏ duy nhất là **Y1** (`nen-tang.ps1`: hai launcher
`tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1` nằm trong `.git/info/exclude`, chỉ có trên máy dev, dùng
API chỉ-Windows). Đây là **điều kiện máy local**, **không** phải hồi quy của `N193`; **không** sửa Y1, **không** đổi
cổng để xanh. Trên cây sạch (CI/bản clone) Y1 không thấy hai tệp đó.

### 13.4 Không làm gì để "cho xanh"

- **Không** đổi `16,7`/`25`, không đổi `maxDiffPixelRatio`, không bỏ/tắt bước, không `continue-on-error`.
- **Không** nới `SoStoryToiThieu`; thiếu lượt là **ĐỎ** (P10 chứng minh).
- **Không** sửa `.github/workflows/ci.yml` / branch protection; perf vẫn chỉ đo trên CI Linux (`D-335`/`D-410`).

### 13.5 Đường lùi

- `git revert` **đúng commit** đổi quy tắc 3 lượt (`tools/kiem-hieu-nang-datatable.ps1`, `tools/test-cong-kiem.ps1`,
  chú thích `tools/kiem-tat-ca.ps1`, mục §13 này) — trả `BR-08` về **một lượt/story của `D-414`**
  (median ≤ 16,7 + max ≤ 25); `qa` revert sửa harness tương ứng (`stories` phẳng 6 phần tử → 2 phần tử).
- **0** DB · **0** migration · **0** gói · **0** ảnh baseline · **không** đổi `ci.yml` / branch protection.
- Khi hỏng: báo `ORCH` chuỗi `ui-2` và người chốt `D-415` (không tự nới ngưỡng, không tắt bước).

## 14. N194 — G6 container (bước 16 nhiễu) vs CI thẩm quyền (bước 27 đỏ); mở `U52-b6` (`D-416`–`D-418`)

> Phiên `N194`, hàng `U52-4` (**F6 OPS + G6**), nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`. Mã = HEAD
> `4f5309b` (đã có `D-415`). Mục này **chỉ ghi số đo + đường lùi**; **không** đổi ngưỡng, **không** sửa
> `.github/workflows/ci.yml`, **không** đụng mã sản phẩm, **không** tuyên bố G6 xanh. §9–§13 giữ nguyên lịch sử.

### 14.1 G6 trong container Linux (`u52-sinh-anh`)

Môi trường: Ubuntu 24.04 · image `ecommerce-sinh-anh-linux:u52` · .NET `10.0.400` · Node `v24.16.0` ·
pnpm `10.22.0` · DB mới `ecommerce_u52_n194` (**144 bảng / 66 migration**) · Redis **db10** (trống trước lượt) ·
`/work` = `git -c core.autocrlf=false -c core.eol=lf archive HEAD` (LF) · `.next` build ngay trước cổng
(`pnpm build` exit 0, `BUILD_ID` 09:54Z).

| Bước | Kết quả đo `N194` |
|---|---|
| 1–15 | **XANH**: build 0 lỗi/9 warning (214,3 s) · unit **2691** (17,8 s) · integration **171** · mermaid **214/0** · cổng tài liệu WP-52 xanh · FE typecheck/Vitest/lint/contrast/storybook · i18n **1661=1661** · bundle **9/9 < 204 800 B** · gen:api **0 diff** · DB **25/25** · test-cổng xanh (239,3 s) |
| 16 — p95 DataTable (2 story × 3 lượt) | **ĐỎ, exit 1** — `patterns`: lượt đạt 1/3 (max 160,60 · 44,40 · 23,40; median 16,70 cả 3) · `crud-danhsach`: 0/3 (max 26,30 · 26,10 · 25,10; median 16,70/16,60/16,70). Host lúc chạy: 20 GB RAM còn ~2,3 GB, CPU load 20 %, nhiều trình duyệt của người dùng ⇒ **nhiễu Docker Desktop, không thẩm quyền** (`D-410` ①(2)) |

- Cổng dừng ở bước 16 (exit 1) nên bước 17/18 **không chạy trong lượt cổng**.

### 14.2 CI Linux `ubuntu-latest` — phép thử thẩm quyền

Run **`47505661081`** (PR #24, commit `4f5309b`; artifact `bang-chung-…` đã tải về `artifacts/agents/n194-ci-evidence/`):

| Bước | Kết quả đo |
|---|---|
| 1–26 | **XANH** (E2E 8/8 trong 32,8 s) |
| 16 — DataTable 3 lượt (D-415) | **XANH 3/3 CẢ 2 STORY**: `patterns` median 16,70/16,70/16,60 · max 21,80/19,70/22,00; `crud-danhsach` median 16,70/16,70/16,70 · max 22,90/23,90/23,20; p95 17,20–18,00 (chỉ theo dõi) |
| 12 — bundle | 9/9 < 204 800 B |
| 27 — so ảnh route | **ĐỎ: 4 failed · 1 flaky · 87 passed (4,6 m)**. `#19 report/revenue` **1416 px** (ratio 0,01, cả 2 lượt) · `#20 report/inventory` **3650 px** · `#7 order/manage/[id]` **3479 px** · `#11 inventory/bill/print` **2113 px**; `#23 promotion/[id]` **flaky** (đỏ lượt 1, qua retry). **Số px y hệt qua retry ⇒ tất định**, không phải flake ngẫu nhiên |

Log: `artifacts/agents/n194-ci-failed.log` (các bước đỏ) và `artifacts/agents/n194-ci-evidence/tools/_tam-kiem/visual.log` (chi tiết 4 ảnh).

### 14.3 Tái hiện trong container chuẩn — **không** tái hiện

Cùng mã `4f5309b`, DB sạch mới (`drop/create` + `DbMigrator` + `FLUSHDB` db10) + `tools/e2e.ps1` **8/8** rồi mới so ảnh:
`playwright test -c e2e/visual/playwright.visual.config.ts` → **92/92 passed (8,2 m), exit 0** (log
`/work/.logs/n194-repro-visual.log`). Ảnh chuẩn 236 PNG sinh trong chính image này (`D-405` ①(a)); N184/N191 đã
92/92 nhiều lượt trên 05/12. ⇒ Lệch 4 ảnh **chỉ xuất hiện trên runner CI**, chưa phải lỗi sản phẩm đã chứng minh.

### 14.4 Kết luận trung thực + việc kế

- **G6 CHƯA XANH**: container đỏ bước 16 vì nhiễu máy (không thẩm quyền); CI đỏ bước 27 (thẩm quyền).
- Theo **`D-417`**: bước 16 CI 3/3 là bằng chứng **đạt BR-08 "do CI cung cấp"**, nhưng **không** làm G6 xanh —
  G6 chỉ xanh khi **một** lượt `-DayDu` trọn trên CI có **mọi** bước exit 0 (gồm bước 27).
- Theo **`D-416`**: mở **`U52-b6`** (`qa · ops · rev`) chẩn đoán 4 ảnh tất định + 1 flaky bằng cặp
  expected/actual/diff + `fc-list`/phiên bản hai bên; phân lớp (A) lỗi sản phẩm · (B) trôi dữ liệu/bề rộng ⇒
  mask/CSS hẹp `D-338`/`D-386`/`D-408`/`D-409` · (C) khác biệt renderer đã chứng minh ⇒ đóng khe bằng cấu hình
  repo + sinh lại **hẹp đúng** ảnh lớp C. `U52-4.dependsOn → U52-b6`; thứ tự `U52-b6 → U52-4 → U52-n1 → U52-n2`.
- Theo **`D-418`**: **cấm** mọi mẹo môi trường để "G6 exit 0" (lặp container chọn lượt, bỏ bước 16, `--update`,
  retry che flaky, ghép lượt, nới ngưỡng).
- `U52-4` = **`PH blocked`**; **KHÔNG** fast-forward `tich-hop/ui` (`M3`/`D-410` ⑥(5)).
- **Trong `N194`: 0 dòng mã sản phẩm · 0 migration · 0 gói · 0 thay đổi `ci.yml` · 0 ảnh baseline đổi.**

### 14.5 Đường lùi

- **Ảnh**: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` (trả tập 236 ảnh về mốc trước chuỗi).
- **Image/container**: `pwsh -File tools/sinh-anh-linux.ps1 -CheDo Don`, rồi `docker rmi ecommerce-sinh-anh-linux:u52`.
- **DB `ecommerce_u52_n194`** + Redis **db10**: chỉ fixture/cache của lượt đo, không dữ liệu thật ⇒ drop/flush được.
- **Quyết định**: `git revert` đúng commit docs `D-416`–`D-418`; xoá hàng `U52-b6` khỏi
  `agents/state/phien-ui-2.json` + `pwsh -File tools/agents/phien.ps1 -Chuoi ui-2 sync`; trả `U52-4.dependsOn = ["U52-b5"]`.
- **0** DB · **0** migration · **0** gói · **0** ảnh baseline · không đổi `ci.yml`/branch protection.

## 15. N197 — G6 XANH trên CI Linux thật (run 47546869970, `-DayDu` 27/27)

> Phiên `N197`, hàng `U52-4` (F6 OPS + G6), nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`. Mục này **chỉ ghi số đo
> của lượt CI đã chạy + xác nhận đường lùi**; **không** đổi ngưỡng, **không** sửa `.github/workflows/ci.yml`,
> **không** đụng mã sản phẩm hay ảnh baseline. §0–§14 giữ nguyên lịch sử.

### 15.1 Môi trường + run/commit/ref

- Run **`47546869970`** (PR #24, `feat/ui-wp52-ci-linux` → `tich-hop/ui`), event `pull_request`,
  runner **Linux `ubuntu-latest`**, .NET **`10.0.404`**, Node **`v24.22.3`**, `pwsh` 7.
- Head **`e520810a134aad357457fb321587bd5dfc1aac32`** · ref **`refs/pull/24/merge`** — bản CI checkout là merge
  commit **`613edc95031f0b239400ee812b00d8cb1de5131d`** (giá trị `commitSha` trong `Evidence.json`, cũng là hậu tố
  tên artifact `bang-chung-613edc9…`).
- Run chạy **2 attempt**: attempt 1 `17:16:32–17:31:52Z`, attempt 2 `17:33:44–17:38:24Z`; kết luận cuối của run
  là `success`. Attempt 2 **chỉ chạy lại job `e2e-playwright`**; hai job còn lại giữ kết quả và mốc giờ của attempt 1.

### 15.2 Ba job

| Job | Attempt chạy | Giờ UTC | Kết quả |
|---|---|---|---|
| `cong-15-buoc` | 1 | 17:16:34–17:31:51 | **success** — `-DayDu` **27/27 bước**, tổng **685 s** |
| `openapi-drift` | 1 | 17:16:34–17:19:15 | **success** |
| `e2e-playwright` | 1 | 17:16:34–17:22:13 | **failure** — `5 failed · 3 passed`: SETUP `POST /api/app/warehouse` → **HTTP 403** `eCommerce:Inventory:0003` (marker `E2E-20261205172045147-Q`), kéo đỏ luồng ③④⑤⑦⑧ |
| `e2e-playwright` (chạy lại) | 2 | 17:33:46–17:38:24 | **success** — **8/8 luồng (42,0 s)** trên **đúng** head `e520810` |

- Trạng thái cuối của run: **3/3 job `success`** (e2e-playwright xanh ở attempt 2).
- Cùng 8 luồng đó **đã xanh trong chính job `cong-15-buoc`** của attempt 1 (bước 26: `8 passed (30.6s)`); job
  `e2e-playwright` là job **riêng**, chạy song song, DB riêng, nên lỗi 403 ở đây **không** làm lượt `-DayDu` đỏ.
- Nguyên nhân gốc của 403 `Inventory:0003` trong E2E SETUP **chưa chẩn đoán** trong `N197`; ghi lại cho `rev`/`ORCH`,
  **không** kết luận là lỗi sản phẩm.

### 15.3 Số đo `-DayDu` (job `cong-15-buoc`, attempt 1)

Nguồn: `artifacts/agents/n196-ci/final/Evidence.json` + `artifacts/agents/n196-ci/final/gate.log` (gitignored, tải từ
artifact `bang-chung-613edc9…` của chính run này).

| Bước / nhóm | Kết quả đo |
|---|---|
| Tổng | `════ TAT CA PHEP KIEM DAT (685s) ════` · `TONG SO BUOC DAT: 27` |
| 2 — build | 0 lỗi · mốc nhị phân 134 tệp đều đổi (36,8 s) |
| 3 — unit | **2691/2691** (7,5 s) |
| 4 — integration | **171/171** (10,4 s) |
| 5 — mermaid | **214 khối · 0 lỗi** (3,7 s) |
| 14 — bất biến DB | **25/25 DAT · 0 HỎNG** (4,6 s) |
| 15 — test cổng | **73/73 DAT · 0 HỎNG** (84,9 s) |
| 16 — DataTable 3 lượt (`D-415`) | `patterns`: median 16,70/16,70/16,60 · max 22,10/20,90/19,30 → **3/3**; `crud-danhsach`: median 16,70/16,60/16,65 · max 20,00/22,60/23,40 → **3/3**; p95 17,0–18,1 chỉ theo dõi (23,7 s) |
| 17 — E2E có phiên đăng nhập | **167/167 ca DAT** (44,3 s) |
| 18/19/20/21 — probe HTTP | địa chỉ **17/17** · khách hàng **26/26** · thanh toán **30/30** · đơn sàn **49/49** |
| 26 — Playwright 8 luồng | **8/8** (30,6 s) |
| 27 — so ảnh route + axe | **92 passed (4,2 m)** · **27/27 ảnh chuẩn khớp** (0 khác ngoài danh sách dự kiến) · **27 ca axe** (255 s) |

### 15.4 Kết luận trung thực

- **G6 XANH** theo đúng định nghĩa `D-410` ①(3) + `D-417` ①(2)(3): **một** lượt `-DayDu` trọn trong môi trường
  thẩm quyền (CI Linux `ubuntu-latest`) với **mọi** bước exit 0, gồm bước 16 (đạt `D-415`) và bước 27
  (đạt `D-416`/`D-420`: 27/27 ảnh khớp, 0 khác ngoài danh sách dự kiến). Đó là job `cong-15-buoc` attempt 1;
  `Evidence.json` ghi `verdict: Passed`, `soBuocDat: 27`, `runId: 47546869970`, `runAttempt: 1`.
- **Không** dùng số p95/DataTable của container Docker Desktop cho kết luận (`D-410` ①(2)); số container vẫn là
  **"không thẩm quyền / không kết luận"**.
- **Không** nới ngưỡng nào (`16,7`/`25` ms, `204 800` B, `maxDiffPixelRatio 0.001`); **không** bỏ/tắt bước;
  **không** `continue-on-error`; **không** `--update` ảnh.
- **Trong `N197`: 0 sửa `ci.yml` · 0 dòng mã sản phẩm · 0 ảnh baseline · 0 DB · 0 migration · 0 gói.**
- Ghi để người đọc tự đánh giá: job `e2e-playwright` **riêng** đỏ ở attempt 1 rồi xanh khi chạy lại ở attempt 2
  trên **cùng** head `e520810` (§15.2). Lượt `-DayDu` 27/27 **không** phụ thuộc job này nên **không** phải
  "ghép lượt" theo `D-418` ①(d); nhưng vì 403 chưa được chẩn đoán, **không** tuyên bố job E2E đã ổn định —
  chuyển `rev`/`ORCH`.

### 15.5 Đường lùi (xác nhận §6 vẫn đúng)

- **Ảnh**: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` — trả đúng **tập 236 ảnh** về mốc
  trước chuỗi (`f486072` = "đóng chuỗi ui-1 + mở chuỗi ui-2").
- **`D-420`**: `git revert e520810` — hoàn hunk mask `main .ui-stat-card__value-row` trong
  `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` + **1 PNG** `20-report-inventory.png` (commit này còn mang
  phần docs/tools của `N196`); sau revert chạy lại bước 27 trên Linux để xác nhận.
- **Image/container**: `pwsh -File tools/sinh-anh-linux.ps1 -CheDo Don`, rồi
  `docker rmi ecommerce-sinh-anh-linux:u52`.
- **DB fixture `ecommerce_u52_n*`** (n192/n194/…): chỉ chứa fixture của lượt đo, **không** dữ liệu thật ⇒ drop được.
- **0** DB · **0** migration · **0** gói · **0** thay đổi `ci.yml`/branch protection.

### 15.6 Nguồn

- CI run **`47546869970`** — `gh run view` / REST API cho attempt 1, attempt 2 và từng job.
- `artifacts/agents/n196-ci/final/Evidence.json` · `artifacts/agents/n196-ci/final/gate.log` (gitignored — bằng chứng
  của chính run này).
- `docs/nhanh/decisions.md` `D-410` ①(2)(3) · `D-415` · `D-417` ①(2)(3) · `D-418` ①(d) · `D-420`.

## 16. N199 — U52-b8: E2E 8/8 hai lượt liền trên DB sạch + Redis sạch trong container Linux (`D-423`)

> Phiên `N199`, hàng `U52-b8` (chuỗi `ui-2`), nhánh `feat/ui-wp52-ci-linux`, HEAD `b3173b7`. Mục này **chỉ ghi
> bằng chứng DoD** của `D-423`: **hai lượt E2E liền** trên DB `ecommerce_u52` + Redis sạch trong container
> `u52-sinh-anh`; **không** đổi ngưỡng/retry, **không** bỏ ca, **không** `--update`, **không** sửa
> `.github/workflows/ci.yml`, **không** sửa mã sản phẩm/test. §0–§15 giữ nguyên lịch sử.

### 16.1 Môi trường đo

| Thành phần | Giá trị đo `N199` |
|---|---|
| Image | `ecommerce-sinh-anh-linux:u52`, id `sha256:0d0045e23f87…`, **5,10 GB** — đúng image của §2 |
| Container | `u52-sinh-anh`, **tạo lại từ đầu** bằng `-CheDo ChuanBi` (container cũ đã bẩn ⇒ `docker rm -f`) |
| OS | Ubuntu `24.04.5 LTS`; `uname` → `Linux 6.18.40.1-microsoft-standard-WSL2 x86_64` |
| Node / pnpm | `node v24.16.0` / `pnpm 10.22.0` |
| .NET / Playwright | `dotnet 10.0.400` / `1.64.1` |
| `pwsh` (host) | `7.7.0` |
| DB | `ecommerce_u52` (fixture, PostgreSQL 17 trong `ecommerce-postgres`); **144 bảng** sau `DbMigrator` |
| Redis | `ecommerce-redis` (6380) — `FLUSHALL` trước **mỗi** lượt |
| Mã nguồn | `git archive HEAD` tại `b3173b7` (gồm `8427685`) |

- **Ghi trung thực về `ChuanBi`:** bước `-CheDo ChuanBi` tạo container + DB mới OK, nhưng container tạo lại **không có
  `/work`** (di sản image commit tay, §4 #2); script `ChuanBi` chỉ `mkdir` `/work/.logs` **sau** khi `tar -xf` nên
  bước giải nén dừng với `tar: /work: Cannot open: No such file or directory` (exit 2). Xử lý tại chỗ, đúng nội dung
  script: `docker exec u52-sinh-anh mkdir -p /work` → `tar -xf /tmp/src.tar -C /work` → `rm /tmp/src.tar` →
  `mkdir -p /work/.logs` → copy `run.sh` → `chmod +x`; sau đó chạy `-CheDo Chay -Phase prepare` bình thường.
  **Không** sửa `tools/sinh-anh-linux.ps1` trong phiên này (sửa script = việc riêng có ca `test-cong-kiem`).
- `-CheDo Chay -Phase prepare` → **exit 0**, **33 phút 43 giây** (04:59:49Z → 05:33:32Z), gồm
  `pnpm install --frozen-lockfile` · `dotnet build` · `DbMigrator` (**144 bảng**) · `pnpm build` (Next) ·
  `build-storybook`. DB `ecommerce_u52` kiểm lại bằng `information_schema.tables` = **144**.

### 16.2 Hai lượt E2E trên DB sạch + Redis sạch

Chuẩn bị **giống hệt nhau** trước mỗi lượt (đúng §3 bước 3 + §5): `docker exec ecommerce-redis redis-cli FLUSHALL`
+ drop/create DB `ecommerce_u52` + `DbMigrator` (`cd /work/src/eCommerce.DbMigrator && dotnet run --no-build -c Debug`,
**144 bảng**). Lệnh E2E mỗi lượt:

```bash
docker exec u52-sinh-anh bash -lc 'cd /work && CI=true pnpm --filter @ecommerce/admin-web e2e'
```

| Lượt | Chuẩn bị trước lượt | Kết quả | Thời lượng |
|---|---|---|---|
| #1 | `FLUSHALL` + DB mới (vừa `DbMigrator` của `prepare`) | **8 passed**, exit 0; `03-nhap-kho` ✓ (14,3 s) | **3,4 m** (đồng hồ 3 m 27 s, gồm khởi động `webServer`) |
| #2 | `FLUSHALL` + drop/create DB + `DbMigrator` (144 bảng) | **8 passed**, exit 0; `03-nhap-kho` ✓ (11,5 s) | **1,3 m** (đồng hồ 1 m 21 s) |

- Cả 8 luồng `①…⑧` xanh **cả hai** lượt (`✓ 1…8`).
- `grep -c "Inventory:0003"` trên **cả hai** log = **0**.
- **Không** có dòng `retry`/`flaky`; `retries: 1` của CI **không** được dùng để che lỗi (không ca nào chạy lại).
- Log từng lượt (gitignored): `artifacts/agents/n199-e2e-r1.log` · `artifacts/agents/n199-e2e-r2.log`.
- **Ghi trung thực:** vì DB được drop/create mỗi lượt, `taoKho` đi **nhánh tạo mới** (server log: `Đã tạo kho
  E2E-20261206053445334-Q` / `E2E-20261206053924643-Q`) — nhánh idempotent `403 Inventory:0003` **không** được
  kích hoạt ở hai lượt này (đã có unit test riêng trong commit `b3173b7`). Hai lượt đo chứng minh **8/8 tất định
  trên DB sạch**, đúng phạm vi `D-423` ⑥(1).

### 16.3 Nguyên nhân thật + phạm vi `D-423`

- **Nguyên nhân (đo được):** lưu phiếu xong URL đứng ở `/bill/new` — lỗi **reconciler của React canary nhúng trong
  Next `15.5.28`** (`facebook/react#35821`, sửa ở `#36134`; Next 15.5.x **không** có bản sửa). `POST` trả **201** có
  `id`; RSC của URL đích trả **200** nhưng transition không commit ⇒ pathname không đổi (kẹt ≥ 15 s).
- **Sửa sản phẩm (`8427685`):** thêm `apps/admin-web/lib/navigation.ts` với
  `dieuHuongSauKhiTao(router, href, { timeoutMs: 3000 })` — SPA `router.push` bình thường; **chỉ**
  `window.location.assign(href)` sau **3 000 ms** nếu pathname vẫn **chưa** đổi (lưới an toàn; đã đổi thì no-op,
  không cướp điều hướng). Áp cho **3** form tạo mới: `BillForm`, `PromotionForm`, `TemplateForm`.
- **Sửa harness:** `taoKho` (`e2e/support/api.ts`) coi **đúng** `403` + code `eCommerce:Inventory:0003` là "đã tạo":
  `GET /api/app/warehouse`, khớp `code` **chính xác**, trả kho đó; không thấy/403 khác ⇒ **ném lại** lỗi gốc.
- **Không** nâng Next trong WP · **không** bỏ `loading.tsx` (14 tệp) · **không** tăng `retries`/`expect.timeout`
  (`15 000`)/`timeout` (`60 000`) · **không** `--update` · **0** thay đổi `.github/workflows/ci.yml`.

### 16.4 Đường lùi

- **Mã:** `git revert 8427685 b3173b7` — hoặc `git checkout <sha-trước> -- apps/admin-web/lib/navigation.ts
  apps/admin-web/components/inventory/BillForm.tsx apps/admin-web/components/promotion/PromotionForm.tsx
  apps/admin-web/components/notification/TemplateForm.tsx apps/admin-web/e2e/support/api.ts apps/admin-web/test/`
  (helper + unit test). Gỡ helper khỏi 3 form vẫn giữ `taoKho` idempotent (harness tốt độc lập); sau revert chạy
  lại **2 lượt** 8/8 trong container để xác nhận.
- **Container/image:** `pwsh -File tools/sinh-anh-linux.ps1 -CheDo Don`, rồi
  `docker rmi ecommerce-sinh-anh-linux:u52` (và `u52-build` nếu còn).
- **DB fixture `ecommerce_u52`:** chỉ chứa fixture của lượt đo, **không** có dữ liệu thật ⇒ `DROP DATABASE` được;
  **không** chạm DB dev/production.
- **Trong `N199`: 0** thay đổi `ci.yml` · **0** DB ngoài fixture · **0** migration mới · **0** gói · **0** ảnh
  baseline. Không đổi branch protection, không `force-push`, không merge `main`.

### 16.5 Nguồn

- `docs/nhanh/decisions.md` `D-423` (① nguyên nhân + ② phạm vi vai · `fe`/`qa`/`ops`/`rev`).
- Log lượt đo: `artifacts/agents/n199-e2e-r1.log` · `artifacts/agents/n199-e2e-r2.log` (gitignored).
- `apps/admin-web/lib/navigation.ts` · `apps/admin-web/e2e/support/api.ts` · commit `8427685`/`b3173b7`.

## 17. N218 — tái hiện đỏ `#7` (`D-485`) trong container `u52-sinh-anh`

Chỉ ghi phần cần để tái lập; DB thử `ecommerce_u52`, Redis **db11** (`Redis__Configuration=host.docker.internal:6380,defaultDatabase=11`,
chỉ `FLUSHDB` db11, không `FLUSHALL`).

- **Dừng hết tiến trình cũ trước khi reset DB** (Host/`next-server`/`playwright` còn sống sau một lượt bị ngắt ⇒ mọi luồng E2E đỏ
  `/login?error=invalid`).
- `pnpm build` tải Inter từ Google (`next/font/google`); đã gặp 1 lần đỏ `Cannot read properties of null (reading '1')`, chạy lại thì xanh.
- Số px của một ca: chạy với config tạm đặt `maxDiffPixelRatio: 0`, `updateSnapshots: "none"`, `retries: 0` (không ghi ảnh chuẩn).
- `#7` đỏ do hai thứ cộng lại: (a) ảnh chuẩn `07-order-detail.png` (04/12) cũ hơn đổi font fallback `N195` (05/12) — mũi tên lệch cố định
  **690 px**; (b) bề rộng mask `h1` theo glyph của số đơn `E2E-DH-<runId>-<8 hex>` (Inter: `1`, `f` hẹp ~5 px) — mỗi px thêm ~39 px lệch,
  ngưỡng 1 296 px.
- Đối chứng nhân quả: ghim số đơn trong **bản `/work`** (không phải repo) — `…-20261204083025475-3a9c4b7e` 690 px;
  `…-20261211083025475-3a9c4b7e` 1 080 px; `…-20261204111125111-3a9c4b7e` 2 016 px; `…-20261204083025475-1f1f1f1f` 1 860 px.
- Đường lùi: mục này chỉ là tài liệu (`git revert` commit tài liệu); không đổi cổng, ảnh chuẩn, `ci.yml`.

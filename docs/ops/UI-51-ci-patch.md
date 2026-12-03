# Bản vá CI cho WP-51 — **đề xuất cho NGƯỜI áp** (chưa sửa `ci.yml`, 03/12/2026)

> Phiên `N179`, nhánh `feat/ui-wp51-quan-tri`, chuỗi `ui-1`, WP-51 hàng `U51-4` (**F6 OPS + G6**).
> Đặc tả: [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §18.5/§18.6 · hàng chuỗi:
> [`docs/agents/bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md) · triển khai:
> [`docs/ops/UI-51-deploy.md`](UI-51-deploy.md) · testplan: [`docs/tests/UI-51-testplan.md`](../tests/UI-51-testplan.md) ·
> review: [`docs/reviews/UI-51-review.md`](../reviews/UI-51-review.md) · a11y:
> [`docs/reviews/UI-51-a11y.md`](../reviews/UI-51-a11y.md).

## 0. Cảnh báo phạm vi — đọc trước khi áp

- **Đây là ĐỀ XUẤT, không phải thay đổi đã áp.** `ops` **không** sửa `.github/workflows/ci.yml`: tệp đó thuộc vùng
  **người/ORCH**, và `ops` cũng **không** đổi branch protection (vùng cấm của vai). Tệp này là **bản ghi** để người áp.
- **Chỉ áp sau khi `U51-4` G6 `-DayDu` exit 0** (`R51` trong `01` §18.6). Áp khi cổng còn đỏ là biến một nợ môi trường
  thành một job đỏ thường trực — người ta sẽ bỏ qua màu đỏ (bài học `K-03`).
- **Không** `continue-on-error`, **không** bỏ/nới bước để xanh. Nếu job đỏ vì lý do môi trường chưa xử lý được, đừng áp;
  ghi `blocked` thay vì xanh giả.
- Đường lùi: người áp `git revert` đúng commit `ci.yml`; tệp này giữ làm bản ghi (xem §6).

## 1. Hiện trạng `.github/workflows/ci.yml` (đo `N179`)

Tệp hiện có **3 job**, cùng thuộc workflow `ci`:

| Job (`name:`) | `runs-on` | `timeout` | Việc |
|---|---|---:|---|
| `cong-15-buoc` | `ubuntu-latest` | 30 phút | Bước 10 gọi `tools/kiem-tat-ca.ps1 -DayDu` (**một lệnh, không ống dẫn**), bước 11 link, bước 12 khẳng định đầu ra + `Evidence.json`, bước 13 artifact 90 ngày |
| `openapi-drift` | `ubuntu-latest` | 20 phút | Bật Host, `tools/kiem-openapi-drift.ps1` — `schema.d.ts` phải không đổi |
| `e2e-playwright` | `ubuntu-latest` | 30 phút | DB trống + migrate/seed + `pnpm build` + 8 luồng `tools/e2e.ps1` |

- **Trigger** (mức workflow): `pull_request` · `push` nhánh `main` · `schedule` hằng đêm `0 18 * * *` · `workflow_dispatch`
  (bắt buộc `lyDo`, `BR-015`). Job mới **kế thừa** các trigger này, không cần khối `on:` riêng.
- **Node 24 + pnpm 10.22.0** (`corepack prepare pnpm@10.22.0 --activate`), .NET theo `global.json` (10.0.400),
  Docker engine **Linux** (integration test ghim `postgres:17-alpine`).
- **Required check không đọc được từ repo** (cấu hình ở GitHub Settings). Luật `O2`: CI giữ **đúng 2 required check** —
  người áp **xác nhận trên GitHub** trước khi thêm job; **không** tự đổi branch protection.
- **Điểm quan trọng đã đo:** phần lớn lệnh trong bảng `01` §18.5 **đã chạy bên trong `-DayDu`** (lint, `build-storybook`,
  `kiem-ngan-sach-bundle.ps1`, visual 27 route + 27 axe ở bước 18, E2E). Khoảng trống thật của bản vá là:
  1. **axe hiện KHÔNG chặn** — `03-axe.spec.ts` là **bản đồ nợ**, tự ghi "vi phạm axe **không** làm đỏ ca"; nó chỉ đỏ khi
     harness không chạy được. Muốn "ngưỡng 0 P1" phải thêm **bước khẳng định** trên `axe-summary.json` (§3 bước 11).
  2. **Visual chưa từng chạy trên CI Linux** cho chuỗi `ui-1` (PR xếp chồng mở cuối chuỗi, `D-216`). Ảnh chuẩn đang sinh
     trên **Windows**; `playwright.visual.config.ts` đã ghi cảnh báo font khác Linux ⇒ lần chạy Linux đầu tiên có thể đỏ
     dù mã đúng (§5).
  3. Không có job riêng để đọc **số** của từng cổng UI; số nằm trong log `gate.log` dài.

## 2. Bảng bước theo `01` §18.5 (kèm đính chính so với mã hiện tại)

| Bước | Lệnh đề xuất | Chặn khi | Ghi chú `N179` |
|---|---|---|---|
| lint | `pnpm -r --if-present lint` | app `error > 0` · gói `warning > 0` | `packages/ui` dùng `eslint src --max-warnings=0`; app `eslint .` (1 warning có sẵn ở `e2e/tests/08-xuat-csv.spec.ts:3`, **không** làm đỏ) |
| storybook | `pnpm --filter @ecommerce/ui build-storybook` | build lỗi | Đầu ra `storybook-static/` (gitignore); cần cho ca story/axe/pixel |
| so ảnh | `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts` (không `--update`) | ảnh lệch (`maxDiffPixelRatio 0.001`) | Cần Host DLL + `.next/BUILD_ID` + DB đã migrate; harness tự bật Host + `next start` (`reuseExistingServer`) |
| axe | **chạy trong visual** rồi **khẳng định** `axe-summary.json`: `tong.dem.critical = 0` | P1 (critical) > 0 | **Đính chính:** config hiện **không có project tên `axe`** — `03-axe.spec.ts` nằm trong project `visual` và **không** fail theo vi phạm. Bước khẳng định là phần **bắt buộc thêm** |
| bundle | `pwsh -File tools/kiem-ngan-sach-bundle.ps1` (sau `pnpm build`) | route danh sách > **200 KB gzip** (`D-361`; `01` §8) | Linux fail-closed (`exit 2` khi `.next` thiếu/cũ); Windows in `BỎ QUA ĐO` + `exit 0` (`D-335`) |

- **Ngưỡng bundle** (`01` §8): JS trang danh sách **< 200 KB gzip**; 9 khoá danh sách chuẩn trong
  `tools/ngan-sach-bundle-baseline.ps1`; route mới > 200 KB ⇒ `exit 1`; thiếu khoá ⇒ `exit 2` (chống thu hẹp lặng lẽ).
- **`pnpm install --frozen-lockfile`** phải chạy **trước** mọi bước FE: lockfile là hợp đồng (`K-10`); không để pnpm tự sửa.

## 3. Đoạn YAML đề xuất — thêm **một job** `ui-cong`

Chèn **sau** job `e2e-playwright` (cuối khối `jobs:`). Không chép lại phần còn lại của `ci.yml`.
Job chạy độc lập (`needs:` không đặt) để một job đỏ không che job khác; đặt `name:` tường minh vì **tên job là
required-check name** nếu sau này người bật.

```yaml
  # ══════════════════════════════════════════════════════════════════════════════════════════════════════
  # JOB `ui-cong` (WP-51, `U51-4`) — CỔNG UI NHÌN THẤY ĐƯỢC: lint · storybook · ảnh · axe P1 · bundle.
  #
  # 🚨 VÌ SAO JOB RIÊNG: `-DayDu` ở `cong-15-buoc` đã chạy các lệnh này nhưng số nằm trong `gate.log` dài,
  #    và **axe không chặn** (03-axe chỉ là bản đồ nợ). Job này tách số ra + thêm khẳng định P1 = 0.
  # 📌 CHỈ job `ubuntu-latest`: integration ghim Docker Linux; ảnh chuẩn phải tái sinh trên Linux (§5).
  # ⚠️ CHƯA phải required check — người áp xác nhận branch protection trên GitHub (O2), KHÔNG tự đổi.
  # ══════════════════════════════════════════════════════════════════════════════════════════════════════
  ui-cong:
    name: ui-cong
    runs-on: ubuntu-latest
    timeout-minutes: 50
    steps:
      - name: '0. Checkout'
        uses: actions/checkout@v4

      - name: '1. .NET SDK theo global.json'
        uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json

      - name: '2. Node 24'
        uses: actions/setup-node@v4
        with:
          node-version: '24'

      - name: '3. Ha tang (PostgreSQL 17 + Redis 7) cho Host + fixture'
        run: docker compose up -d --wait

      - name: '4. Thu vien FE (lockfile dong bang)'
        run: |
          corepack enable
          corepack prepare pnpm@10.22.0 --activate
          pnpm install --frozen-lockfile

      - name: '5. Build .NET (Host DLL cho harness visual)'
        run: dotnet build eCommerce.slnx

      - name: '6. Migrate + seed (DB TRONG)'
        working-directory: src/eCommerce.DbMigrator
        run: dotnet run --no-build -c Debug

      - name: '7. Build Web Admin (next start + so bundle)'
        run: pnpm build

      - name: '8. Chromium + thu vien he thong'
        run: pnpm --filter @ecommerce/admin-web exec playwright install --with-deps chromium

      - name: '9. Lint (app 0 error · goi 0 warning)'
        run: pnpm -r --if-present lint

      - name: '10. Storybook (token/pattern cho ca story)'
        run: pnpm --filter @ecommerce/ui build-storybook

      - name: '11. So anh 27 route + axe (KHONG --update)'
        shell: pwsh
        run: |
          # Khong `--update`, khong ong danh: giu exit THAT cua Playwright.
          pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts
          exit $LASTEXITCODE

      - name: '11b. Axe - P1 (critical) PHAI bang 0'
        if: always()
        shell: pwsh
        run: |
          # 03-axe ghi bao cao nhung KHONG fail theo vi pham ⇒ buoc nay bien "0 P1" thanh hop dong.
          # LUON doc axe-summary.json (fail-closed): thieu ⇒ exit 2, critical/boQua ≠ 0 ⇒ exit 1.
          $tep = 'apps/admin-web/e2e/visual/.run/axe-summary.json'
          if (-not (Test-Path $tep)) {
            Write-Output "KHONG THAY $tep — harness axe khong chay, khong ket luan xanh."
            exit 2
          }
          $bao = Get-Content $tep -Raw -Encoding utf8 | ConvertFrom-Json
          $critical = [int]$bao.tong.dem.critical
          $boQua = [int]$bao.tong.soRouteBoQua
          Write-Output ("Axe: critical={0} · serious={1} · boQua={2} · route={3}" -f `
            $critical, [int]$bao.tong.dem.serious, $boQua, [int]$bao.tong.soRouteQuet)
          if ($critical -ne 0) {
            Write-Output "DO: co $critical vi pham P1 (critical). Khong noi nguong."
            exit 1
          }
          # P3-3: 03-axe khong duoc thieu route trong im lang.
          if ($boQua -ne 0) {
            Write-Output "DO: $boQua route bi bo qua o 03-axe — pham vi audit khong day du."
            exit 1
          }
          Write-Output 'PASS: 0 P1, 0 route bo qua (03-axe).'

          # Matrix axe CHI bat buoc khi 07-matrix.spec.ts co mat trong cay checkout (D-406 (1)).
          $specMatrix = 'apps/admin-web/e2e/visual/specs/07-matrix.spec.ts'
          if (-not (Test-Path $specMatrix)) {
            Write-Output '07-matrix.spec.ts vang — bo qua matrix (axe-summary.json van fail-closed).'
            exit 0
          }
          $tepMatrix = 'apps/admin-web/e2e/visual/.run/axe-matrix-summary.json'
          if (-not (Test-Path $tepMatrix)) {
            Write-Output "KHONG THAY $tepMatrix — 07-matrix co mat ma khong sinh bao cao, khong ket luan xanh."
            exit 2
          }
          # Truong DUNG cua matrix la tong.tongDem.critical (KHONG phai tong.dem).
          $baoMatrix = Get-Content $tepMatrix -Raw -Encoding utf8 | ConvertFrom-Json
          $criticalMatrix = [int]$baoMatrix.tong.tongDem.critical
          $boQuaMatrix = [int]$baoMatrix.tong.soRouteBoQua
          Write-Output ("Axe matrix: critical={0} · boQua={1}" -f $criticalMatrix, $boQuaMatrix)
          if ($criticalMatrix -ne 0) {
            Write-Output "DO: co $criticalMatrix vi pham P1 (critical) o matrix. Khong noi nguong."
            exit 1
          }
          if ($boQuaMatrix -ne 0) {
            Write-Output "DO: $boQuaMatrix route bi bo qua o 07-matrix — pham vi audit khong day du."
            exit 1
          }
          Write-Output 'PASS: 0 P1, 0 route bo qua (07-matrix).'

      - name: '12. Ngan sach bundle (< 200 KB gzip moi route danh sach)'
        shell: pwsh
        run: |
          & pwsh -NoProfile -File tools/kiem-ngan-sach-bundle.ps1
          exit $LASTEXITCODE

      - name: '13. Bang chung visual + axe (30 ngay)'
        if: always()
        uses: actions/upload-artifact@v4
        with:
          name: ui-bang-chung-${{ github.sha }}
          retention-days: 30
          if-no-files-found: warn
          path: |
            apps/admin-web/e2e/visual/.run/html-report
            apps/admin-web/e2e/visual/.run/axe-summary.json
```

- **Bước 11:** gọi đúng tệp config của `01` §18.5, **không** `--update`, **không** ống dẫn (giữ `exit` thật). Nếu muốn
  chạy rẻ bằng đúng tập `54` ca của `D-403` ④(4) (27 ảnh + 27 axe), thêm bộ lọc tệp: `01-tinh.spec.ts 02-dong.spec.ts
  03-axe.spec.ts`. Chạy **toàn bộ** config hiện còn gồm `04-i18n`, `05-hep`, `06-*` và **`07-matrix.spec.ts`**
  (108 lượt audit) ⇒ thời gian dài hơn; chọn một cách và ghi rõ trong commit `ci.yml`.
- **Bước 11b:** `if: always()` để vẫn đọc được báo cáo khi bước 11 đỏ; bản thân job vẫn đỏ vì bước 11. `exit 2` khi thiếu
  báo cáo là **fail-closed** (không có số ≠ xanh). **Luôn** đọc `axe-summary.json`: `tong.dem.critical -ne 0` hoặc
  `tong.soRouteBoQua -ne 0` ⇒ `exit 1`. **Matrix (`D-406` ①):** chỉ bắt buộc khi `07-matrix.spec.ts` **có mặt** trong cây
  checkout; khi có, thiếu `axe-matrix-summary.json` ⇒ `exit 2`, đọc đúng `tong.tongDem.critical` (không phải `tong.dem`) +
  `tong.soRouteBoQua`, vi phạm ⇒ `exit 1`; khi vắng (WP < 51) ghi log `07-matrix.spec.ts vang — bo qua matrix` và vẫn
  fail-closed trên `axe-summary.json`. Từ WP-51 trở đi bắt buộc đủ hai tệp.
- **Bước 12:** cần `.next` vừa sinh ở bước 7; chạy trên Linux là chế độ **fail-closed** (`D-361`).
- **Thời gian ước tính:** ~**25–35 phút** (install/build/migrate ~8–10, storybook ~2, visual 27 ảnh + 27 axe ~5–7,
  nếu gồm `07-matrix` 108 lượt +~8–10, bundle/lint ~1). `timeout-minutes: 50` để không cắt oan.
- **Phương án rẻ hơn (không thêm job):** chèn đúng **bước 11b** vào `cong-15-buoc` **ngay sau bước 10** (bước 10 đã chạy
  visual và sinh `axe-summary.json`). Khi đó **không** chạy lại build/migrate/visual lần hai. Đây là vá tối thiểu nếu người
  áp không muốn +20 phút CI; nội dung khẳng định giữ nguyên.

## 4. Điều kiện Linux

- Job **chỉ** `ubuntu-latest`: Docker engine Linux cho `postgres:17-alpine`; `pnpm build` xanh (EPERM `.next/standalone`
  chỉ xảy ra trên Windows, `D-335`); ảnh chuẩn phải là **một bộ dùng chung, tái sinh theo nền tảng** (`D-331`).
- `maxDiffPixelRatio 0.001`, viewport `1440×900`, `deviceScaleFactor 1`, `locale vi-VN`, `timezone Asia/Ho_Chi_Minh`,
  `animations: disabled` là **cố định phép đo** — không đổi trong bản vá.
- Không thêm `windows-latest` để "cho khớp ảnh Windows": làm vậy mất điều kiện Docker Linux của cổng khác và trái `D-331`.

## 5. Known-red / điều kiện phải nêu (không được giấu)

| # | Điều kiện | Hệ quả cho job | Xử lý |
|---|---|---|---|
| 1 | **Ảnh chuẩn sinh trên Windows** (`playwright.visual.config.ts` cảnh báo font Segoe UI/Inter fallback khác Linux) | Lần chạy Linux **đầu tiên** có thể đỏ dù mã đúng | **Tái sinh ảnh trên CI Linux** một lần (`U51-n`/CI), giới hạn đúng danh sách 27 route + có `D-xx`/người duyệt thị giác; **trước đó job là advisory**, không required, không `continue-on-error` |
| 2 | **`D-403`** mask badge `PageTabs`/`CountBadge` ở ca `#8` (test-only) | Ảnh `08-inventory-bill.png` đã sinh lại 1 lần; mask **chỉ che giá trị** badge, không che bố cục | **Không** đổi ngưỡng/bỏ ca/mask cả hàng tab; gỡ mask khi DB tất định (`U42-4`/`U51-n`) |
| 3 | **`D-335`** `pnpm build` EPERM `.next/standalone` trên **Windows** | CI Linux xanh; máy dev Windows có thể `exit 1` **sau** compile + static | **Không** tắt `output: standalone`, không bỏ bước; trên Windows ghi rõ là nợ môi trường |
| 4 | **`D-339`** Y1 launcher gitignored (`tools/ecommerce-start.ps1`, `tools/ecommerce-run-chung.ps1`) | Chỉ cây dev; job này **không** chạy `kiem-tat-ca` nên không chạm | Đo trên worktree sạch; không xoá launcher, không sửa ca kiểm |
| 5 | **`D-334`** checker testplan không đọc BR kiểu `- **BR-01 (…).**` | Nếu ai thêm `check-agent-artifact -Kind testplan` vào job ⇒ đỏ dù phủ đủ BR | **Không** thêm bước đó vào bản vá này; ORCH kiểm tay; sửa checker ở việc riêng |
| 6 | **`07-matrix.spec.ts`** `test.skip` khi thiếu fixture (P3-3) | Có thể giảm phạm vi audit trong im lặng | Bước 11b chặn `soRouteBoQua > 0`; nếu muốn tách audit khỏi cổng, lọc tệp như §3 |
| 7 | **`pnpm-lock.yaml`** | Không có `--frozen-lockfile` ⇒ pnpm tự sửa lockfile, `K-10` | Luôn `pnpm install --frozen-lockfile` trước job |
| 8 | **`#8` DB drift** (badge đếm `425` chuẩn vs `525`/`801` DB dev) | Trước `D-403` là 1 ca đỏ; sau `D-403` được mask test-only | Không reset DB trong job; seed tất định là nợ `U42-4`/`U51-n` |

## 6. Đường lùi

- **Người áp** `git revert` **đúng commit** đã sửa `ci.yml` (một commit riêng, không gộp việc khác) ⇒ workflow trở về
  3 job hiện có. Không `force-push` nhánh dùng chung.
- Nếu job mới đỏ vì nợ môi trường đã biết (§5 #1): **gỡ job khỏi `ci.yml`** (revert) và giữ tệp này làm bản ghi; **không**
  `continue-on-error`, không xoá ca, không nới ngưỡng.
- `ops` **không** giữ quyền áp; sau khi người áp, mọi thay đổi tiếp theo vẫn qua người/ORCH.

## 7. Liên kết

- Đặc tả: [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §18.5 (bản vá CI) · §18.6 (`R46…R52`, nhất là `R51`) ·
  §18.7 (điều kiện xanh) · §8 (ngân sách bundle).
- Kế hoạch: [`docs/nhanh/07-ke-hoach-trien-khai.md`](../nhanh/07-ke-hoach-trien-khai.md) WP-51 · hàng `U51-4`.
- Vận hành/triển khai: [`docs/ops/UI-51-deploy.md`](UI-51-deploy.md) · tiền lệ hình thức:
  [`docs/ops/UI-50-deploy.md`](UI-50-deploy.md).
- Kiểm: [`docs/tests/UI-51-testplan.md`](../tests/UI-51-testplan.md) · [`docs/reviews/UI-51-review.md`](../reviews/UI-51-review.md) ·
  [`docs/reviews/UI-51-a11y.md`](../reviews/UI-51-a11y.md).
- Quyết định: `D-331`/`D-332` (harness ảnh), `D-333` (axe là bản đồ nợ), `D-335` (EPERM), `D-339` (worktree sạch),
  `D-334` (checker testplan), `D-361` (ngân sách bundle), `D-403` (mask badge `#8`).

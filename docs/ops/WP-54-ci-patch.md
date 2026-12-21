# Bản vá CI cho WP-54 — **đề xuất cho NGƯỜI áp** (chưa sửa `ci.yml`, 21/12/2026)

> Phiên `N278`, nhánh `feat/gd3-wp54-ci-nhanh`, chuỗi `gd3-3`, WP-54 hàng `W54-2a` (vai `ops`); người áp ở hàng `W54-n`
> ([`docs/agents/bang-phien-gd3-3.md`](../agents/bang-phien-gd3-3.md)). Khuôn: [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md).
> Căn cứ: [`docs/inbox/WP-54-arch.md`](../inbox/WP-54-arch.md) §2 (bảng "Giảm trùng lặp"), §5 (Chromium), §8 (cách đo) ·
> `D-591` (4)(6) trong [`docs/nhanh/decisions.md`](../nhanh/decisions.md) · số đo:
> [`docs/ops/WP-54-do-thoi-gian.md`](WP-54-do-thoi-gian.md) (§1–§2, § Bước 0, § Thi công W54-2a).
>
> Nhãn: ✅ đã thấy trong repo/log · 🔶 ước tính/suy từ tài liệu công cụ (chưa đo) · ❓ chưa kiểm.
> **Mọi con số "tiết kiệm" ở đây là ước tính 🔶**; số đo thật chỉ có ở `WP-54-do-thoi-gian.md` §1–§2.

## 0. Cảnh báo phạm vi — đọc trước khi áp

- **Đây là ĐỀ XUẤT, không phải thay đổi đã áp.** `ops` **không** sửa `.github/workflows/ci.yml` (vùng **người/ORCH**) và
  **không** đổi branch protection (vùng cấm của vai). Tệp này là bản ghi để người áp trong **một commit riêng**.
- Bản vá **chỉ gồm 2 hạng mục cache** (§2, §3). Hạng mục retry Chromium (§4) **KHÔNG áp** ở bản vá này.
- **Không** đổi: tên job `cong-15-buoc` (và `openapi-drift`, `e2e-playwright`) · số/tên check bắt buộc · `timeout-minutes` ·
  không tách job · không `continue-on-error` · không bỏ/nới bước nào · `pnpm install --frozen-lockfile` **vẫn chạy**
  · `playwright install --with-deps chromium` **vẫn chạy**.
- **Điều kiện trước khi áp** (ORCH/người xác nhận):
  1. `tools/shard-integration.ps1` (tệp **mới**, hiện chưa theo dõi bởi git) đã được commit cùng `tools/kiem-tat-ca.ps1`,
     `tools/ci-khang-dinh.ps1`, `tools/test-cong-kiem.ps1` — vì `ci.yml` bước 10 và 12 nạp chúng từ cây checkout (§6).
  2. Điều kiện áp shard của `D-591` (4) đã được ORCH xác nhận (xem §6 và §10).
- Đường lùi: người áp `git revert` đúng commit `ci.yml` (xem §7).

## 1. Hiện trạng `.github/workflows/ci.yml` (đọc ở HEAD `0ea51178`)

| Job (`name:`) | `timeout` | Chỗ có `pnpm install --frozen-lockfile` | Chỗ có `playwright install --with-deps chromium` |
|---|---:|---|---|
| `cong-15-buoc` | 45 phút | bước `6b` (dòng 126–135, cùng `pnpm build`) | bước `6c` (dòng 137–142) |
| `openapi-drift` | 20 phút | bước `4` (dòng 350–354) | — |
| `e2e-playwright` | 30 phút | bước `4` (dòng 402–406) | bước `8` (dòng 418–419) |

- **Có 3 job có `pnpm install`** (yêu cầu nói "hai job"; `openapi-drift` là job thứ ba). Bản vá §2 áp cho **hai** job nằm trong
  yêu cầu (`cong-15-buoc`, `e2e-playwright`); `openapi-drift` **không** nằm trên đường găng (arch §2, [do-thoi-gian §4b]) ⇒
  ghi ở §2.3 như phương án tuỳ chọn, **không** đưa vào diff mặc định.
- Cache hiện có: NuGet (`ci.yml` bước 3 của `cong-15-buoc`, dòng 101–106), npm của `tools/` (`setup-node` bước 2). **Chưa có** cache pnpm store,
  **chưa có** cache Chromium.
- Số đo nền ([do-thoi-gian §1–§2], ✅): `cong-15-buoc` trung bình **2068 s**; bước CI `6b` (install + `pnpm build`) **66–76 s**;
  bước `6c` Chromium **18–19 s**; `e2e-playwright` bước Chromium **16–29 s**.
- Số dòng trong tệp này theo `ci.yml` ở HEAD `0ea51178`; **áp các hunk từ dưới lên trên** (hunk `e2e-playwright` trước) để số dòng không trượt.

## 2. Hạng mục 1 — cache pnpm store (`actions/cache@v4`)

### 2.1 Thiết kế

- `path` = đầu ra của `pnpm store path` (không đoán đường dẫn cứng ⇒ không vỡ khi pnpm đổi thư mục store).
- `key` = `pnpm-store-${{ runner.os }}-${{ hashFiles('pnpm-lock.yaml') }}` (tệp `pnpm-lock.yaml` ở gốc repo ✅).
  Có `restore-keys` theo tiền tố vì store của pnpm là **content-addressed** và `pnpm install --frozen-lockfile` kiểm lại tính toàn vẹn từng gói 🔶 —
  store cũ chỉ thiếu gói (tải bù), không thể làm sai gói.
- `pnpm store path` cần pnpm đã sẵn ⇒ thêm **một bước** làm `corepack enable` + `corepack prepare pnpm@10.22.0 --activate` trước bước cache.
  Bước `6b`/`4` hiện có **không bị sửa** (vẫn tự `corepack enable/prepare` — chạy lại là idempotent). Giữ nguyên tên, đường dẫn bước cũ.
- Bước mới đặt tên `6a`, `6a1` (cong-15-buoc) và `3b`, `3c` (e2e-playwright) để **không đổi số của bước cũ**.

### 2.2 Diff đề xuất

`cong-15-buoc` — chèn **sau** bước `6` (dòng 124), **trước** bước `6b` (dòng 126):

```diff
       - name: '6. Thu vien npm cua tools (mermaid) - npm ci tu lock DA COMMIT (F4)'
         run: npm ci --prefix tools
 
+      - name: '6a. pnpm store path (corepack + pnpm 10.22.0 - dau vao cua cache)'
+        id: pnpm-store
+        run: |
+          corepack enable
+          corepack prepare pnpm@10.22.0 --activate
+          echo "path=$(pnpm store path --silent)" >> "$GITHUB_OUTPUT"
+
+      - name: '6a1. Cache pnpm store (khoa = pnpm-lock.yaml; 6b van chay pnpm install --frozen-lockfile)'
+        uses: actions/cache@v4
+        with:
+          path: ${{ steps.pnpm-store.outputs.path }}
+          key: pnpm-store-${{ runner.os }}-${{ hashFiles('pnpm-lock.yaml') }}
+          restore-keys: pnpm-store-${{ runner.os }}-
+
       - name: '6b. Thu vien + BUILD Web Admin (WP-09: cong co buoc FE)'
         run: |
```

`e2e-playwright` — chèn **sau** bước `3` (dòng 400), **trước** bước `4` (dòng 402):

```diff
       - name: '3. Ha tang (PostgreSQL 17 + Redis 7)'
         run: docker compose up -d --wait
 
+      - name: '3b. pnpm store path (corepack + pnpm 10.22.0 - dau vao cua cache)'
+        id: pnpm-store
+        run: |
+          corepack enable
+          corepack prepare pnpm@10.22.0 --activate
+          echo "path=$(pnpm store path --silent)" >> "$GITHUB_OUTPUT"
+
+      - name: '3c. Cache pnpm store (khoa = pnpm-lock.yaml; buoc 4 van chay pnpm install --frozen-lockfile)'
+        uses: actions/cache@v4
+        with:
+          path: ${{ steps.pnpm-store.outputs.path }}
+          key: pnpm-store-${{ runner.os }}-${{ hashFiles('pnpm-lock.yaml') }}
+          restore-keys: pnpm-store-${{ runner.os }}-
+
       - name: '4. Thu vien FE'
         run: |
```

### 2.3 Phương án tuỳ chọn — `openapi-drift`

Cùng hai bước (`3b`, `3c` như trên) chèn trước bước `4` dòng 350 của `openapi-drift`. **Không** vào diff mặc định: job này ~160 s, không nằm trên đường găng,
và arch §2 không liệt kê. Người muốn áp thì dùng đúng khối `e2e-playwright` ở trên; cùng khoá cache nên không tốn thêm dung lượng.

### 2.4 Tiết kiệm, đường lùi, kiểm sau khi áp

| | |
|---|---|
| Tiết kiệm 🔶 | ~**10–20 s** mỗi job trên phần tải gói của `pnpm install` (phần của 20–30 s ở arch §2 / [do-thoi-gian §4c], chưa đo). Lần chạy **đầu tiên** sau khi áp là *cache miss* (bước post `Cache saved`), không có lợi — lợi chỉ thấy từ lần thứ hai |
| Đường lùi | `git revert` đúng commit `ci.yml` (hoặc xoá bốn bước `6a`/`6a1`/`3b`/`3c`); không có trạng thái lâu dài; cache tự hết hạn (GitHub xoá sau 7 ngày không truy cập) |
| Người kiểm | log CI: bước `6a1`/`3c` ghi `Cache restored from key: pnpm-store-Linux-…` (hit) hoặc `Cache not found` (miss, lần đầu); so **thời gian bước `6b`** (cong-15-buoc) và bước `4` (e2e-playwright) với nền 66–76 s / [do-thoi-gian §1] — lệnh ở §8 |

## 3. Hạng mục 2 — cache `~/.cache/ms-playwright`

### 3.1 Thiết kế

- `path` = `~/.cache/ms-playwright`; `key` = `playwright-${{ runner.os }}-<phiên bản @playwright/test>`.
- Phiên bản đọc bằng đúng lệnh arch §2: `pnpm --filter @ecommerce/admin-web exec playwright --version` (in dạng `Version 1.64.1` 🔶;
  `pnpm-lock.yaml` hiện ghi `@playwright/test@1.64.1` ✅). Lệnh cần `node_modules` ⇒ bước đọc phiên bản đặt **sau** bước cài pnpm, **trước** bước Chromium.
- **Không** có `restore-keys` — bản trình duyệt gắn chặt với phiên bản Playwright; khôi phục bản cũ là sai.
- Bước đọc phiên bản **fail-closed**: không ra số dạng `x.y.z` ⇒ `exit 1` (không để khoá cache thành chuỗi rỗng và dùng chung mọi phiên bản).
- Bước `playwright install --with-deps chromium` (`6c` / `8`) **vẫn chạy nguyên văn**: khi cache hit, nó chỉ kiểm tệp có sẵn và cài thư viện hệ thống (apt) —
  bỏ phần tải trình duyệt. Không sửa bước này ở hạng mục 2.

### 3.2 Diff đề xuất

`e2e-playwright` — chèn **sau** bước `7` (dòng 416), **trước** bước `8` (dòng 418):

```diff
       - name: '7. Build Web Admin (next start = ban production)'
         run: pnpm build
 
+      - name: '7b. Phien ban @playwright/test (khoa cache trinh duyet)'
+        id: pw-ver
+        shell: bash
+        run: |
+          # `playwright --version` in "Version 1.64.1" => lay cot 2. Fail-closed neu khong ra so phien ban.
+          ver="$(pnpm --filter @ecommerce/admin-web exec playwright --version | tail -n 1 | awk '{print $2}')"
+          [[ "$ver" =~ ^[0-9]+\.[0-9]+\.[0-9]+ ]] || { echo "Khong doc duoc phien ban Playwright: '$ver'"; exit 1; }
+          echo "version=$ver" >> "$GITHUB_OUTPUT"
+
+      - name: '7c. Cache trinh duyet Playwright (buoc 8 van chay playwright install --with-deps)'
+        uses: actions/cache@v4
+        with:
+          path: ~/.cache/ms-playwright
+          key: playwright-${{ runner.os }}-${{ steps.pw-ver.outputs.version }}
+
       - name: '8. Chromium + thu vien he thong'
         run: pnpm --filter @ecommerce/admin-web exec playwright install --with-deps chromium
```

`cong-15-buoc` — chèn **sau** bước `6b` (dòng 135), **trước** bước `6c` (dòng 137):

```diff
           pnpm install --frozen-lockfile
           pnpm build
 
+      - name: '6b1. Phien ban @playwright/test (khoa cache trinh duyet)'
+        id: pw-ver
+        shell: bash
+        run: |
+          # `playwright --version` in "Version 1.64.1" => lay cot 2. Fail-closed neu khong ra so phien ban.
+          ver="$(pnpm --filter @ecommerce/admin-web exec playwright --version | tail -n 1 | awk '{print $2}')"
+          [[ "$ver" =~ ^[0-9]+\.[0-9]+\.[0-9]+ ]] || { echo "Khong doc duoc phien ban Playwright: '$ver'"; exit 1; }
+          echo "version=$ver" >> "$GITHUB_OUTPUT"
+
+      - name: '6b2. Cache trinh duyet Playwright (6c van chay playwright install --with-deps)'
+        uses: actions/cache@v4
+        with:
+          path: ~/.cache/ms-playwright
+          key: playwright-${{ runner.os }}-${{ steps.pw-ver.outputs.version }}
+
       - name: '6c. Chromium cho Playwright (8 luong Web Admin — WP-09)'
         run: |
```

(`shell: bash` tường minh ⇒ GitHub chạy `bash -eo pipefail`, nên lỗi của `pnpm` trong ống `| tail | awk` làm bước đỏ thay vì bị nuốt.)

### 3.3 Tiết kiệm, đường lùi, kiểm sau khi áp

| | |
|---|---|
| Tiết kiệm 🔶 | ~**10 s** mỗi job (bỏ phần tải trình duyệt; `--with-deps`/apt vẫn chạy) — arch §2, [do-thoi-gian §4c]. Cùng hạng mục 1, tổng đường găng `cong-15-buoc` ước tính **20–30 s ≈ 1–1,5 % của 2068 s**: bản vá này **không** tự đạt mục tiêu 1620 s (đòn lớn là shard ở `tools/`, arch §1) |
| Đường lùi | `git revert` commit `ci.yml`; hoặc xoá bốn bước `6b1`/`6b2`/`7b`/`7c`. Bước `playwright install` còn nguyên nên gỡ cache không đổi hành vi nào khác |
| Người kiểm | log CI: bước `6b2`/`7c` ghi `Cache restored from key: playwright-Linux-1.64.1` (hit) hoặc `Cache not found` (miss, lần đầu); so **thời gian bước `6c`** (nền 18–19 s) và bước `8` (nền 16–29 s) — lệnh ở §8; bước `6c`/`8` vẫn phải **xanh** |
| Rủi ro còn lại | cache hit nghĩa là không tải lại trình duyệt ⇒ không phát hiện nếu CDN tải bị hỏng; bù bằng `playwright install` vẫn chạy mỗi lần (kiểm tệp) và `pnpm install --frozen-lockfile` vẫn kiểm toàn vẹn. Cron hằng đêm (`ci.yml` dòng 25–28) **cũng** dùng cache nên không còn là phép thử "sạch hoàn toàn" cho hai khoản này — chấp nhận, ghi lại ở đây |

## 4. Hạng mục 3 — retry quanh `playwright install` (**KHÔNG áp ở bản vá này**)

**Quyết định (`D-591` (6), `WP-54-AQ6`):** chưa có sự cố tái hiện ở bước cài Chromium ✅ — run đỏ `50323139350` có bước 8 "Chromium + thu vien he thong"
**thành công** (17 s), `cong-15-buoc` bước `6c` 18–19 s ở 3 run xanh ([do-thoi-gian §1, §3], arch §5). Thêm retry phòng ngừa là che lỗi hạ tầng bằng cơ chế chưa có căn cứ ⇒ **không áp**.

### 4.1 Điều kiện áp (cả bốn phải đúng)

1. Có **link một run đỏ thật** mà bước đỏ là bước tải/cài Chromium (`playwright install`), không phải bước chạy test.
2. Link đó được ghi vào ô căn cứ dưới đây **trong cùng commit** áp retry.
3. Retry **chỉ bao quanh lệnh `playwright install`** (≤ 3 lần). **Không bao giờ** bao quanh lệnh chạy test/build; **không** `continue-on-error`.
4. Sau 3 lần thất bại bước **vẫn đỏ** (`exit 1`) — không nuốt lỗi.

| Căn cứ | Giá trị |
|---|---|
| Link run đỏ làm căn cứ (bắt buộc điền khi áp) | `<CHƯA CÓ — điền URL run đỏ ở bước cài Chromium>` |
| Ngày / job / bước đỏ | `<điền>` |
| Người áp / commit | `<điền>` |

### 4.2 Đoạn mã sẵn để áp (thay thân `run:` của bước `6c` và bước `8`; giữ nguyên `name:`)

```yaml
        shell: bash
        run: |
          # Retry <= 3 CHI quanh `playwright install` (D-591 (6)). Can cu: <URL run do — xem docs/ops/WP-54-ci-patch.md §4.1>.
          # KHONG retry lenh chay test/build; KHONG continue-on-error; that bai lan 3 => buoc DO.
          for lan in 1 2 3; do
            if pnpm --filter @ecommerce/admin-web exec playwright install --with-deps chromium; then
              exit 0
            fi
            echo "playwright install that bai lan $lan/3"
            if [ "$lan" -lt 3 ]; then sleep $((lan * 15)); fi
          done
          echo "playwright install that bai sau 3 lan - buoc DO (khong nuot loi)."
          exit 1
```

- Đường lùi khi đã áp: `git revert` commit đó (trở về một lệnh `playwright install`). Không ảnh hưởng hạng mục 1–2.
- Tiết kiệm: **0 s** (đây là hạng mục ổn định, không phải tốc độ). Chi phí: thêm tối đa 45 s chờ + 2 lần cài lại khi lỗi thật.

## 5. Bất biến không đổi (cổng của người áp, kiểm bằng `git diff`)

| # | Bất biến | Cách kiểm sau khi áp bản vá §2–§3 |
|--:|---|---|
| 1 | Tên job `cong-15-buoc` giữ nguyên (tên = check bắt buộc, `D-422` ④) | `git diff -- .github/workflows/ci.yml` không có dòng `-`/`+` chứa `name: cong-15-buoc` |
| 2 | Không thêm/bớt job, không `needs:` mới | số khoá dưới `jobs:` vẫn là 3 (`cong-15-buoc`, `openapi-drift`, `e2e-playwright`) |
| 3 | `timeout-minutes` giữ 45 / 20 / 30 | diff không đụng dòng `timeout-minutes` |
| 4 | Không `continue-on-error` mới | `git diff … \| grep continue-on-error` rỗng |
| 5 | Bước cũ không bị sửa/đổi tên | diff chỉ có dòng `+` (thuần thêm), không có dòng `-` |
| 6 | Bước 10 vẫn **một lệnh `-DayDu`, không ống dẫn** (bài học 1 của đầu `ci.yml`) | dòng `& pwsh … kiem-tat-ca.ps1 -DayDu *> gate.log` giữ nguyên |
| 7 | Không đổi branch protection / required check | người xác nhận trên GitHub Settings (O2); bản vá không cần đổi gì ở đó |
| 8 | Không secret trong diff | bản vá chỉ dùng `${{ runner.os }}`, `hashFiles`, `steps.*.outputs`; không `secrets.*`, không `echo` biến nhạy cảm |

## 6. Ghi chú về shard (`kiem-tat-ca.ps1 -SoShardSongSong`) — **ci.yml KHÔNG cần đổi**

- ✅ `tools/kiem-tat-ca.ps1` (đã sửa ở `W54-2a`, dòng 71–74): tham số `-SoShardSongSong`, `ValidateRange(1,64)`, **mặc định
  `min(3, ProcessorCount − 1)`, tối thiểu 1**; bước `[4]` gọi `Chay-IntegrationShard … --no-build … -SoSongSong $SoShardSongSong` (dòng ~254–260).
- ✅ `ci.yml` bước 10 gọi **`& pwsh -NoProfile -File tools/kiem-tat-ca.ps1 -DayDu *> gate.log`** (dòng 207) — **không** truyền `-SoShardSongSong` ⇒
  dùng mặc định. Bước 12 gọi `tools/ci-khang-dinh.ps1 -Log gate.log -ThuMucLog tools/_tam-kiem -BatDauUtc … -MaCong … -LinkLog … -SoBuocToiThieu 12 -XuatBangChung Evidence.json` (dòng 282–284);
  điều kiện **A8** mới nằm **bên trong** script (chỉ bật khi `integration.log` có dòng `INTEGRATION SHARD`), **không** thêm tham số ⇒ **không đổi gì ở `ci.yml` cho shard**.
- Hệ quả trên runner: `ubuntu-latest` 4 vCPU ⇒ mặc định = `min(3, 4−1)` = **3 shard song song** 🔶 (số vCPU runner **chưa kiểm** trong log — người kiểm dòng `INTEGRATION SHARD: n/n shard` ở `gate.log`;
  nếu runner chỉ có 2 vCPU, mặc định = 1 ⇒ chạy tuần tự cùng ba filter, không lỗi và không có lợi).
- Không đổi nhãn bước, tên job, đường dẫn artifact: `integration.log` vẫn nằm trong `tools/_tam-kiem/*.log` (đã có ở bước 13 `upload-artifact`).
- **Hai điều kiện thuộc ORCH, không thuộc bản vá này** (xem §10): (a) `tools/shard-integration.ps1` là tệp mới — phải commit trước/cùng lúc, nếu không bước 10 và 12
  đỏ ngay vì không nạp được; (b) `D-591` (4) yêu cầu "5 lần xanh liên tiếp" trước khi áp shard mặc định > 1 — số đo hiện có 3 lần cục bộ ([do-thoi-gian § B0.5]).
- Công tắc lùi shard không cần revert code: `-SoShardSongSong 1` (nhưng truyền cờ này từ CI **là một sửa `ci.yml`** — làm bằng commit riêng, hoặc `git revert` commit `tools/`).

## 7. Đường lùi

- **Người áp** `git revert` **đúng commit** sửa `ci.yml` (một commit riêng, không gộp việc khác) ⇒ workflow trở về hiện trạng §1 (không cache). Không `force-push` nhánh dùng chung.
- Hạng mục 1 và 2 độc lập: có thể gỡ riêng bằng xoá cặp bước tương ứng (`6a`/`6a1`/`3b`/`3c` hoặc `6b1`/`6b2`/`7b`/`7c`) mà không ảnh hưởng nhau.
- Cache hỏng/độc: xoá cache trong GitHub (Actions → Caches) hoặc đổi tiền tố `key` (`pnpm-store-` → `pnpm-store-v2-`) bằng một commit; không cần đổi gì khác.
- `ops` **không** giữ quyền áp; mọi thay đổi `ci.yml` tiếp theo vẫn qua người/ORCH.

## 8. Kiểm sau khi áp

**Phải đúng:**

1. Job **`cong-15-buoc` vẫn 27/27 bước đạt** — `gate.log` (artifact `bang-chung-<sha>`) có bảng "TAT CA PHEP KIEM DAT" 27 dòng và dòng `TONG SO BUOC DAT: 27`;
   `ci-khang-dinh.ps1` (bước 12) `exit 0`; **số ca không giảm** (unit 5198 · integration Σ ≥ 825 · so ảnh 27/27 + 92 ca Playwright visual · E2E 8/8 — [do-thoi-gian §2]).
   Bước 12 vẫn nhận `-SoBuocToiThieu 12`.
2. Hai job còn lại (`openapi-drift`, `e2e-playwright`) vẫn xanh; tên 3 job không đổi; PR vẫn hiện đúng các check bắt buộc đã cấu hình (người xác nhận trên GitHub).
3. Bước `6c` và `8` (`playwright install --with-deps chromium`) và bước `6b`/`4` (`pnpm install --frozen-lockfile`) vẫn **chạy và xanh** (không bị bỏ qua).

**Đo (theo arch §8 — mục tiêu của cả WP-54, không riêng bản vá này):**

- Lấy **≥ 3 run CI xanh sau `W54-n`**, ưu tiên `schedule` + 1 PR (cùng loại sự kiện như bảng nền `50537215517` / `50391479749` / `50316288075`);
  **bỏ lần chạy đầu sau khi áp** (cache miss) khi đánh giá phần cache.
- Thời gian job: `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` ⇒ `completed_at − started_at` của job `cong-15-buoc`; báo **trung vị và max**.
- Thời gian từng bước CI (để quy phần giảm về đúng bước): cùng lệnh trên, đọc `jobs[].steps[]` các bước `6b`, `6c` (cong-15-buoc) và `4`, `8` (e2e-playwright);
  so với nền §1: `6b` 66–76 s · `6c` 18–19 s · e2e Chromium 16–29 s.
- Bảng 27 bước: `gh api --allow-escape-sequences repos/{owner}/{repo}/actions/jobs/<job-id>/logs` ⇒ bảng "TAT CA PHEP KIEM DAT" (cùng cách [do-thoi-gian §2]); so bước [4] với 801,2 s.
- **Đạt (arch §8):** trung vị ≤ **1620 s** **và** max ≤ **1755 s**, 27/27, số ca không giảm, không bước nào bị nới. 1620–1782 s ⇒ chưa đạt, mở `WP-54-AQ2` (tách job) theo `D-591` (2); > 1782 s ⇒ ghi nguyên nhân (nproc/RAM).
- Kỳ vọng thực tế: hai cache cộng ~20–30 s 🔶 — chỉ khoảng 1 % của 2068 s; **phần giảm đáng kể phải đến từ shard** (§6). Nếu trung vị còn > 1620 s thì **không** kết luận bản vá cache "không tác dụng": nó đúng thiết kế, chỉ là đòn nhỏ.

## 9. Ngoài phạm vi bản vá này (nêu để không nhầm)

- Cache `.next/cache` và tự host font Inter (`W54-2c`, vai `fe`, `D-591` (3); cơ chế thực hiện theo `D-593`: `@font-face` tự viết trong `apps/admin-web/app/fonts/inter.css`): bản vá `ci.yml` riêng nếu phải cache `.next/cache` — **không** nằm ở tệp này.
- Tách job `cong-15-buoc` (`D-591` (2), chỉ mở sau 3 run): không làm; nếu mở, thiết kế ở arch §3, người áp.
- Nâng phiên bản action/Node (dòng mô tả hàng `W54-n` có nhắc "action phiên bản Node 24"): arch §2 **không** liệt kê ⇒ không đưa vào bản vá này; nếu người muốn làm thì tách commit riêng.
- Cache NuGet cho `openapi-drift`/`e2e-playwright` ([do-thoi-gian §4c]): không có trong arch §2 ⇒ không đưa vào.

## 10. Câu hỏi mở (cho ORCH — không chặn bản vá cache)

| Mã | Câu hỏi | Ghi chú |
|---|---|---|
| `W54-2a-Q1` | `D-591` (4) nói dưới ngưỡng (5 lần xanh liên tiếp, lợi thực ≥ 200 s) ⇒ **mặc định 1**; nhưng `kiem-tat-ca.ps1` hiện có mặc định `min(3, ProcessorCount−1)` ⇒ CI sẽ shard ngay khi `tools/` được merge. Số đo: lợi 509 s (3 lần xanh cục bộ), **chưa đủ 5 lần**, chưa đo trên runner Linux ([do-thoi-gian § B0.5]) | ORCH chạy đủ 5 lần xanh **trước** khi gộp `tools/`, hoặc đổi mặc định về 1 và để người truyền cờ ở `W54-n`. Không thuộc quyền `ops` quyết |
| `W54-2a-Q2` | `tools/shard-integration.ps1` là tệp mới chưa commit; `ci-khang-dinh.ps1` nạp nó ở đầu tệp | Phải vào cùng commit với các sửa `tools/`, trước khi người áp bản vá này |

## 11. Liên kết

- Thiết kế: [`docs/inbox/WP-54-arch.md`](../inbox/WP-54-arch.md) §1 (shard), §2 (giảm trùng lặp), §5 (Chromium), §8 (cách đo), §9 `WP-54-AQ6`.
- Số đo + thi công: [`docs/ops/WP-54-do-thoi-gian.md`](WP-54-do-thoi-gian.md) §1–§2, § Bước 0, § Thi công W54-2a.
- Khuôn hình thức: [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md). Bảng phiên: [`docs/agents/bang-phien-gd3-3.md`](../agents/bang-phien-gd3-3.md) (hàng `W54-2a`, `W54-n`).
- Quyết định: `D-591` (2)(4)(6), `D-561` ④, `D-422` ④ (tên check bắt buộc), `D-496`.

# WP-54 — Đo thời gian CI `cong-15-buoc` và đề xuất giảm (hàng `W54-1`, phiên N277)

> Vai `ops`, chuỗi `gd3-3`, nhánh `feat/gd3-wp54-ci-nhanh`, 21/12/2026. Căn cứ: `D-561` ④, `D-422`, `D-496`.
> Phạm vi: **chỉ đo + khảo sát + đề xuất**. Không sửa `.github/**`, `tools/*.ps1`. Bản vá `ci.yml` (nếu có) do người áp ở hàng `W54-n`,
> theo khuôn `docs/ops/UI-51-ci-patch.md`.
> Mọi số lấy từ lệnh đã chạy (ghi ở §7). Chỗ **ước tính** ghi rõ; chỗ **CHƯA ĐO** ghi lệnh cần chạy.

## 1. Tổng thời gian từng job (3 run xanh)

Lệnh: `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` (trường `started_at`/`completed_at`).

| Job | 50537215517 (schedule 19/12) | 50391479749 (schedule 18/12) | 50316288075 (PR 18/12) | Trung bình |
|---|---:|---:|---:|---:|
| `cong-15-buoc` | 2149 s | 1949 s | 2105 s | **2068 s = 34 phút 28 giây = 76,6 % trần 45 phút** |
| `e2e-playwright` | 291 s | 364 s | 396 s | 350 s |
| `openapi-drift` | 171 s | 154 s | 156 s | 160 s |

- Ba job **không có `needs`**, chạy song song từ đầu. **Đường găng = `cong-15-buoc`** (gấp ~6 lần job dài thứ hai).
- Trong `cong-15-buoc`: bước CI số 10 (`kiem-tat-ca.ps1 -DayDu`) = 1839 / 1669 / 1807 s (trung bình 1772 s = 85,7 %);
  phần còn lại ~296 s là chuẩn bị (checkout, npm, `pnpm install + build` 66–76 s, Chromium 18–19 s, `abp install-libs` 20–25 s,
  build làm nóng 106–119 s, migrate+seed 17–19 s).
- Run đỏ `50323139350` (xem §2): `cong-15-buoc` 2113 s (xanh), `e2e-playwright` 437 s (đỏ), `openapi-drift` 217 s.

**Đối chiếu số trong `D-561`:**
- "37 phút 20 giây = 83 % trần" (= 2240 s): **không tái hiện** trong 4 run đã đo (cao nhất 2149 s = 35 phút 49 giây = 79,6 % trần).
  Nguồn là handover N259 (không tìm thấy chuỗi "37 phút 20" trong các handover N27x); coi 2240 s là một lần đo cao, **trung bình thật ~2068 s (76,6 %)**.
- "integration 855 s": đo được **768–825 s** (log gate: 824,8 / 767,7 / 811,1 s; xunit tự báo `Duration: 13 m 24 s` = 804 s cho 825 ca).
  Trung bình **801 s**; 855 s không gặp trong 3 run. Vẫn là bước lớn nhất (45,3 % tổng bước).
- Trần `timeout-minutes` của `cong-15-buoc` trong `ci.yml` hiện là **45** (đúng như `D-561`); mục tiêu W54-5 ≤ 60 % = **27 phút = 1620 s**.

## 2. Từng bước của `kiem-tat-ca.ps1 -DayDu` (27 bước)

Nguồn: bảng "TAT CA PHEP KIEM DAT" ở cuối `gate.log` (log job, `gh api .../actions/jobs/<id>/logs`). Tổng bước: 1837,3 / 1667,3 / 1805,6 s.
Cột `%` = trung bình / trung bình tổng (1770,1 s).

| # | Bước | 50537215517 | 50391479749 | 50316288075 | TB (s) | % |
|--:|---|---:|---:|---:|---:|---:|
| 1 | Dọn tiến trình cũ + chờ cổng trống | 2,3 | 2,2 | 0,6 | 1,7 | 0,1 |
| 2 | Build (và kiểm mốc nhị phân) | 61,6 | 52,0 | 60,3 | 58,0 | 3,3 |
| 3 | Unit test (5198 ca) | 20,0 | 17,9 | 21,0 | 19,6 | 1,1 |
| 4 | **Integration test (825 ca)** | 824,8 | 767,7 | 811,1 | **801,2** | **45,3** |
| 5 | Mermaid | 5,0 | 4,4 | 5,0 | 4,8 | 0,3 |
| 6 | Cổng tài liệu (WP đang code) | 0,5 | 0,4 | 0,5 | 0,5 | 0,0 |
| 7 | FE typecheck + Vitest | 15,5 | 13,0 | 14,9 | 14,5 | 0,8 |
| 8 | FE lint | 9,1 | 7,4 | 8,6 | 8,4 | 0,5 |
| 9 | FE tương phản token | 0 | 0 | 0 | 0,0 | 0,0 |
| 10 | FE build Storybook | 8,0 | 6,7 | 7,9 | 7,5 | 0,4 |
| 11 | FE i18n | 0,4 | 0,3 | 0,4 | 0,4 | 0,0 |
| 12 | FE ngân sách bundle | 0,7 | 0,7 | 0,7 | 0,7 | 0,0 |
| 13 | FE `gen:api` không đổi schema | 1,4 | 1,2 | 1,4 | 1,3 | 0,1 |
| 14 | Bất biến DB | 5,6 | 4,3 | 5,6 | 5,2 | 0,3 |
| 15 | **Test cho chính các cổng kiểm chứng** (`test-cong-kiem.ps1`) | 189,1 | 153,4 | 177,8 | **173,4** | **9,8** |
| 16 | Hiệu năng DataTable 60fps | 24,7 | 24,1 | 24,8 | 24,5 | 1,4 |
| 17 | E2E có phiên đăng nhập (HTML thật) | 51,9 | 44,4 | 51,8 | 49,4 | 2,8 |
| 18 | Sổ địa chỉ HTTP thật | 17,7 | 15,6 | 17,7 | 17,0 | 1,0 |
| 19 | Khách hàng HTTP thật | 20,1 | 17,6 | 19,7 | 19,1 | 1,1 |
| 20 | Thanh toán HTTP thật | 17,4 | 15,0 | 17,3 | 16,6 | 0,9 |
| 21 | Đơn sàn đường chạy thật | 28,0 | 25,6 | 28,2 | 27,3 | 1,5 |
| 22 | Oversell hai request đồng thời | 18,8 | 15,9 | 18,8 | 17,8 | 1,0 |
| 23 | Outbox process chết | 29,1 | 26,1 | 28,8 | 28,0 | 1,6 |
| 24 | Outbox 2 instance | 36,8 | 31,7 | 35,7 | 34,7 | 2,0 |
| 25 | Giữ chỗ 2 instance | 29,6 | 25,7 | 28,6 | 28,0 | 1,6 |
| 26 | Web Admin E2E 8 luồng Playwright | 124,9 | 115,0 | 126,0 | 122,0 | 6,9 |
| 27 | **Web Admin so ảnh 27 route** | 294,2 | 279,1 | 292,4 | **288,6** | **16,3** |

Ba bước lớn nhất = [4] + [27] + [15] = 1263 s = **71,4 %** tổng. Nhóm [16]–[27] (cần Host/DB/Next, chạy tuần tự vì dùng chung cổng 5000/5001/3000) = ~673 s = 38 %.

Nhận xét thêm (từ đọc mã, không phải đo):
- Số ca: unit 5198, integration 825, so ảnh 27/27 + 92 ca Playwright visual, E2E 8/8 (log run 50537215517). Không đề xuất giảm số ca.
- Build chạy **hai lần** trong job: bước CI 8 (`dotnet build --no-incremental`, 106–126 s) rồi bước [2] của gate (`--no-incremental`, 52–62 s).
  Lần hai là **cố ý** (kiểm mốc nhị phân phải thấy tệp đổi mtime — `kiem-moc-build.ps1`), nên **không** nên bỏ.
- Bước [3] unit dùng `--no-build`; bước [4] integration **không** có `--no-build` (`tools/kiem-tat-ca.ps1` dòng 246) ⇒ `dotnet test` tính lại đồ thị build.
- Bước [26] chạy lại đúng 8 luồng mà job `e2e-playwright` (99–130 s) cũng chạy ⇒ trùng lặp có chủ đích (một trong cổng bắt buộc, một ở job riêng).

## 3. Run đỏ `50323139350` (push `main`, 18/12/2026)

Lệnh: `gh api repos/{owner}/{repo}/actions/jobs/155230971090/logs --allow-escape-sequences` (job `e2e-playwright`).

- Job đỏ: **`e2e-playwright`** (437 s), bước `9. E2E - 8 luong` đỏ sau 223 s (bình thường 99–130 s). `cong-15-buoc` và `openapi-drift` **xanh**.
- Trước bước đỏ: bước 8 "Chromium + thu vien he thong" **thành công** (17 s) ⇒ **lần đỏ này không phải lỗi cài Chromium**.
- Dòng kết quả Playwright trong log: `33 passed (1.4m)` rồi
  `✘ 1 [luot-1] › e2e/host-log/tc-23-token-khong-lo.spec.ts:134:5 › TC-23 lượt 1 — token và mật khẩu không lộ ra URL/HTML/storage/log BFF/log Host (2.0m)` và `1 failed`.
  Ca đỏ là **TC-23 (host-log)**, chạy 2,0 phút (gần chạm hạn chờ của ca) — dấu hiệu **hết hạn chờ/khởi động chậm**, không có dòng lỗi `next/font`.
- **CHƯA ĐO** (hết lượt): thân lỗi của TC-23 (assertion hay timeout) và có phải cùng một nguyên nhân lần đỏ thứ hai mà `D-561` gọi là `next/font` hay không.
  Lệnh cần chạy: `gh api repos/{owner}/{repo}/actions/jobs/155230971090/logs --allow-escape-sequences | sed -n '880,960p'` rồi
  `grep -nE 'font|Failed to fetch|TC-23|Timeout' ` trên cùng log.
  Kết luận tạm: **`D-561` ④ nói "2 lần đỏ hạ tầng: cài Chromium và `next/font`" — chưa xác nhận được từ run này**; run này là đỏ ở ca TC-23.
- Tần suất đỏ toàn workflow `ci` (60 run gần nhất, `gh run list --workflow ci --limit 60`): phần lớn đỏ nằm ở PR `tich-hop/gd3-2` và các lần `workflow_dispatch`
  trên nhánh WP (đỏ thật theo từng WP). **CHƯA PHÂN LOẠI** nguyên nhân từng run đỏ (cần mở log từng run).

## 4. Khảo sát ứng viên giảm thời gian (không nới kiểm)

### (a) Integration chạy song song theo nhóm

Đã đọc: `test/eCommerce.IntegrationTests` (53 tệp `.cs`, không có `xunit.runner.json`, không `[assembly: CollectionBehavior]`).

| Collection xunit | Fixture | Hạ tầng | `DisableParallelization` | Số `[Fact]/[Theory]` (đếm nguồn) |
|---|---|---|:-:|---:|
| `postgres` | `PostgreSqlSchemaFixture` | **một** container `postgres:17-alpine` + `Assets/schema.sql` | không | ~230 (21 lớp) |
| `loyalty-host` | `LoyaltyHostFixture` | PG + Redis container riêng (qua `Wp53MoiTruongFixture`), DbMigrator thật, **Host chạy trong tiến trình test** | **có** | ~190 (14 lớp, lớn nhất: `ShippingHubW212dHostTests` 49, `ShippingHubWebhookB2HostTests` 32) |
| `loyalty-http` | `LoyaltyHttpHostFixture` | PG + Redis riêng, **Host tiến trình con**, cổng ngẫu nhiên (`TcpListener` cổng 0) | **có** | ~44 |
| `chuanhoa` | `ChuanHoaHostFixture` | PG + Redis riêng, Host trong tiến trình | **có** | ~86 (4 tệp partial: `AddressRenormalizeTests` 30, `AddressReviewTests` 26, `AddressNormalizationTests` 17, `AddressNormalizationHttpTests` 13) |
| `anhxa` | `AnhXaHostFixture` | PG + Redis riêng | **có** | 14 |
| `wp53` | `Wp53MoiTruongFixture` | PG + Redis riêng, DB tên `wp53_<guid>` | **có** | ~13 |

Kết luận khảo sát:
- **Đang ép tuần tự:** xunit v2 chạy mọi test **trong cùng collection** tuần tự; 5/6 collection có `DisableParallelization = true` ⇒ chúng chạy **sau** nhóm song song và **lần lượt từng cái**.
  Thực tế cả bộ chạy **hoàn toàn tuần tự** (6 collection nối đuôi), trên runner 4 vCPU chỉ dùng ~1 lõi cho phần test.
- **Cô lập đã có sẵn:** mỗi collection (trừ `postgres`) dựng **PG + Redis container riêng**, DB tên ngẫu nhiên, cổng Host ngẫu nhiên ⇒ không dùng chung DB/cổng giữa collection.
  Tên DB không trùng (guid).
- **Rủi ro dùng chung trạng thái:** `loyalty-host` và `chuanhoa` dựng `eCommerceHttpApiHostModule` **trong tiến trình test** (`WebApplication.CreateBuilder` + `AddApplicationAsync`):
  hai Host ABP cùng một tiến trình song song có thể đụng **trạng thái tĩnh** (logger toàn cục, cache cấu hình ABP, biến môi trường tiến trình). Không tìm thấy `Environment.SetEnvironmentVariable` trong test,
  nhưng chưa kiểm hết trạng thái tĩnh của ABP ⇒ **không nên chỉ bỏ cờ `DisableParallelization`**.
- **Hướng an toàn (đề xuất):** chia theo **tiến trình**, không theo luồng: chạy `dotnet test --no-build --filter "<tên lớp>"` thành 2–3 shard song song trong `kiem-tat-ca.ps1` bước [4]
  (mỗi shard một tiến trình, container riêng ⇒ không dùng chung tĩnh), cộng tổng số ca phải = 825 (khẳng định "số ca chỉ tăng").
  Cân bằng tải gợi ý: shard A = `postgres` (~230 ca, một container, ca SQL nhẹ); shard B = `loyalty-host`; shard C = `loyalty-http` + `chuanhoa` + `anhxa` + `wp53`.
- **Thời gian từng collection: CHƯA ĐO.** Đã khởi chạy đo cục bộ (Docker Linux, 4 CPU, 10 GB) bằng
  `dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --nologo --logger "trx;LogFileName=integ.trx"` với thư mục kết quả ngoài repo (`/tmp/w54/trx`);
  phiên bị cắt trước khi đọc kết quả. Cách đọc: parse `integ.trx` lấy `duration` theo `className`, cộng theo collection ở bảng trên.
  Số ước tính ở §5 vì vậy **chưa dựa trên thời gian từng collection**.

### (b) Dùng lại build

- Trong `.github/workflows/ci.yml` job `cong-15-buoc`: build .NET **một lần** ở bước 8 (`--no-incremental`), `pnpm install --frozen-lockfile` + `pnpm build` một lần ở bước 6b, rồi `kiem-tat-ca.ps1` build lần hai (cố ý, §2).
- Trong `kiem-tat-ca.ps1`: `dotnet build` **1 lần** (bước [2]); unit `--no-build`; integration **không `--no-build`** (dòng 246). Thêm `--no-build` ở [4] tiết kiệm ước tính **10–20 s** (chưa đo; đo bằng so hai lần chạy `dotnet test --filter` trên một lớp nhỏ).
- Hai job `openapi-drift` và `e2e-playwright` mỗi job build lại `eCommerce.slnx` (85–136 s) — **không nằm trên đường găng**, nên không ưu tiên.
- Bước [26] (`tools/e2e.ps1`) và [27] (visual) có build Next lại hay không: **CHƯA ĐO**. Lệnh: đọc `tools/e2e.ps1` tìm `pnpm build`/`next build`, và `grep -n "BUILD_ID" tools/e2e.ps1`.

### (c) Cache trình duyệt Playwright, pnpm, NuGet

- NuGet: `actions/cache@v4` có ở `cong-15-buoc` (bước 3, `~/.nuget/packages`, khoá theo `Directory.Packages.props`); **thiếu** ở `openapi-drift` và `e2e-playwright`.
- npm của `tools/`: `setup-node` có `cache: npm`. **pnpm**: không có cache store (bước 6b `pnpm install --frozen-lockfile` mỗi lần; cả bước 6b = 66–76 s gồm cả `pnpm build`).
- Chromium: **không cache** — `playwright install --with-deps chromium` chạy mỗi job: `cong-15-buoc` 18–19 s, `e2e-playwright` 16–29 s. Cache `~/.cache/ms-playwright` (khoá theo phiên bản `@playwright/test` trong `pnpm-lock.yaml`)
  chỉ bỏ phần tải trình duyệt (~10 s ước tính); `--with-deps` (apt) vẫn chạy.
- Ước tính tổng cache pnpm + Chromium trên đường găng: **20–30 s** (ước tính, chưa đo).

### (d) `next/font` — CHƯA ĐO

Hết lượt trước khi đọc `apps/admin-web`. Lệnh cần chạy: `grep -rn "next/font" apps/admin-web/src apps/admin-web/app` (nếu có `src`), `ls apps/admin-web/public/fonts`, đọc `layout.tsx`.
Điều đã biết: `next/font/google` tải font lúc `next build` (cần mạng tới Google Fonts, có thể làm đỏ build trên runner); `next/font/local` đọc tệp trong repo (không cần mạng).
Rủi ro đổi sang `next/font/local`: font file phải đúng subset `vietnamese`; ảnh chuẩn visual 27 route có thể đổi nếu font render khác (đối chiếu `D-331`/`D-332`: ảnh chuẩn chỉ cập nhật có chủ đích).
Run `50323139350` **không** cho thấy lỗi font (§3) nên mức khẩn của mục này phụ thuộc kết quả §3.

### (e) Tách job song song

- Đồ thị `needs` hiện tại: **không có** (3 job độc lập). Thêm phụ thuộc chỉ làm chậm thêm.
- Có thể tách `cong-15-buoc` thành hai job: **job 1** = bước [1]–[15] (build, unit, integration, FE, test cổng) và **job 2** = [16]–[27] (Host/DB/Next: hiệu năng, E2E, probe HTTP, Playwright, so ảnh), mỗi job tự dựng hạ tầng.
  Ước tính (§5): job 1 ~1395 s, job 2 ~673 s + chuẩn bị ~300 s = ~970 s.
- **Chạm O2/required check:** tách job làm đổi tên/số check bắt buộc; `D-422` ④ liệt kê `cong-15-buoc`, `docker-build`, `openapi-drift`, `e2e-playwright` — cấu hình thật nằm ở GitHub Settings,
  người phải xác nhận. Gate phải giữ 27 bước (`TONG SO BUOC DAT` + `ci-khang-dinh.ps1` đếm bước) ⇒ cần tham số nhóm trong `kiem-tat-ca.ps1` và sửa `ci-khang-dinh`; **không** bỏ/nới bước.

## 5. Khe `D-422` / `D-496` — danh sách WP của chế độ PR gộp

**Mã hiện hành:** `tools/probe-cong-tai-lieu.ps1`, hàm đọc `phien-*.json` (khối bắt đầu dòng ~636): vòng lặp `foreach ($hang in @($du.rows))` (dòng **659**),
điều kiện `if ([string]$hang.status -ne 'xong') { continue }` (dòng **661**), rồi `$dot = [string]$hang.dot` (dòng **663**) — **chỉ** lọc theo `status = 'xong'`,
không xét trường `loai`. Bước [6] của `tools/kiem-tat-ca.ps1` (dòng 282) chỉ gọi probe với `-CheDo Auto`.

**Đề xuất sửa (W54-2, thuộc `tools/**`):** ngay sau dòng 661 thêm điều kiện
`if ($hang.PSObject.Properties['loai'] -and [string]$hang.loai -ne 'dong-wp') { continue }` — chỉ nhận hàng `loai = dong-wp` ở `status = xong`.
- Chuỗi **cũ không có trường `loai`** (ví dụ chuỗi sớm): hàng không có `loai` thì **giữ hành vi cũ** (nhận theo `status`) để không làm rỗng danh sách; ghi cảnh báo `Write-Output` "chuỗi X không có `loai` — dùng `status`".
  Phương án chặt hơn (fail-closed): hàng thiếu `loai` ⇒ bỏ qua và nếu cả tệp không có hàng `dong-wp` ⇒ `Loi`. Chọn phương án nào là việc của `decider`/W54-1 (quyết `D-xx`).
- Ca tự kiểm cần thêm (`-TuKiem` + `test-cong-kiem.ps1`): hàng `xong` loại `doc-gate`/`nguoi`/`code` **không** vào danh sách; hàng `dong-wp` `xong` vào; tệp không `loai` giữ hành vi cũ; không còn `dong-wp` nào ⇒ danh sách rỗng ⇒ đỏ (negative control).

**Hệ quả với số liệu thật** (đọc các tệp `phien-*.json` trong `agents/state/`, đếm hàng `status = xong`):

| Tệp | Hàng `xong` theo `loai` |
|---|---|
| `phien-gd3-1.json` | code 33 · dong-wp 8 · doc-gate 5 · thao-luan 1 · nguoi 1 · duyet-dec 1 |
| `phien-gd3-2.json` | code 24 · dong-wp 8 · doc-gate 5 · nguoi 4 |
| `phien-gd3-3.json` | doc-gate 6 · dong-wp 1 |
| `phien-ui-1.json` | ui 45 · dong-wp 12 · nguoi 4 |
| `phien-ui-2.json` | ui 11 · dong-wp 1 · nguoi 2 |
| `phien-wp14.json` | doc-gate 13 · dong-wp 1 · các loại khác |

- Tập WP (`dot` dạng `WP-n`) có hàng `xong` **bất kỳ loại** (bộ lọc hiện hành, tính trên cây hôm nay): 16–26, 28–34, 41–53 (31 WP).
- Tập WP có hàng **`dong-wp` xong**: 16–26, 28, 31, 41–53 (26 WP).
- **Lệch (có hàng xong nhưng không có `dong-wp` xong):** **WP-29, 30, 32, 33, 34** — các WP của chuỗi `gd3-3` mới có `doc-gate` xong, **chưa có code** ⇒ bộ lọc hiện hành sẽ đưa chúng vào PR gộp và (vì WP đỏ cứng chưa ký) làm cổng đỏ — đúng khe `D-496` (WP-20/WP-31 trước đây).
- Bộ so sánh của `D-407` / `D-422` (WP 16, 17, 18, 22–26, 41–52): **mọi WP trong bộ đó đều có hàng `dong-wp` xong** ⇒ sau khi sửa vẫn nằm trong danh sách (cộng thêm 19, 20, 21, 28, 31, 53 đã đóng sau `D-407`). Không WP nào của bộ cũ bị rơi.
  Tham số tự kiểm cũ ghi sẵn danh sách 16, 17, 18, 22–26, 41–52 (xem `tools/probe-cong-tai-lieu.ps1`, khối ca `-TuKiem`) cần cập nhật theo tập mới nếu ca so sánh cứng danh sách.

## 6. Đề xuất có số (ước tính, thứ tự áp)

Cơ sở: trung bình `cong-15-buoc` = **2068 s**; mục tiêu ≤ **1620 s** (60 % của 45 phút) ⇒ cần giảm **≥ 448 s**.

| # | Đòn bẩy | Tiết kiệm ước tính | Rủi ro | Tệp phải sửa | Ai |
|--:|---|---:|---|---|---|
| 1 | Chia integration thành 2–3 shard tiến trình song song (`--no-build --filter`), tổng ca = 825 | **250–400 s** (chưa có thời gian từng collection; trần lý thuyết ~550 s nếu 3 shard cân bằng, thực tế bị 4 vCPU/Docker/I-O giới hạn) | Cạnh tranh CPU/RAM Docker làm ca timeout; phải gộp exit code và tổng số ca; mất cô lập nếu hai shard dùng chung cổng (đã dùng cổng ngẫu nhiên) | `tools/kiem-tat-ca.ps1` bước [4] (+ ca trong `tools/test-cong-kiem.ps1`) | W54-2 |
| 2 | `--no-build` cho integration ([4]) | 10–20 s | Thấp (build đã xong ở [2]) | `tools/kiem-tat-ca.ps1` dòng 246 | W54-2 |
| 3 | Cache pnpm store + `~/.cache/ms-playwright` | 20–30 s | Thấp; cache cũ che lỗi tải (đã có cron hằng đêm) | `.github/workflows/ci.yml` bước 6b/6c | **bản vá cho người** (W54-n) |
| 4 | Tách [16]–[27] sang job thứ hai (xem §4e) | **~670 s** khỏi `cong-15-buoc`; tổng thời gian tường (wall) có thể còn ~970 s ở job phụ | Đổi số/tên check bắt buộc (O2), cần `ci-khang-dinh` đếm đủ 27 bước theo nhóm; tăng phút runner | `tools/kiem-tat-ca.ps1` (tham số nhóm), `tools/ci-khang-dinh.ps1`, `ci.yml` | `tools/**` = W54-2; `ci.yml` = bản vá cho người; quyết required check = người/`decider` |
| 5 | `test-cong-kiem.ps1` [15] 173 s: tách nhóm không DB chạy song song | CHƯA ĐO (tối đa ~100 s) | Cần đọc cấu trúc script; ca DB cần Docker chung | `tools/test-cong-kiem.ps1` | W54-2 sau khi đo |
| 6 | Visual [27] 289 s: số worker/hạn chờ | CHƯA ĐO | Đụng ảnh chuẩn nếu đổi tiêu chí (cấm nới) | cấu hình Playwright (khảo sát `workers`) | W54-2 sau khi đo |
| 7 | Sửa khe `D-422`/`D-496` (§5) | 0 s (sửa độ đúng, không phải tốc độ) | Thấp | `tools/probe-cong-tai-lieu.ps1` (+ ca tự kiểm) | W54-2 |
| 8 | Ổn định Chromium/`next/font` | 0 s (độ ổn định) | `next/font/local` có thể đổi ảnh chuẩn | `apps/admin-web` (`fe`), không phải `ops` | CHƯA ĐO (§4d) — cần xác nhận lỗi thật trước |

**Nói thẳng về đủ hay không:**
- **Chỉ đòn bẩy 1+2+3** (đều không đổi cấu trúc job): 2068 − (250…400) − (10…20) − (20…30) ≈ **1620–1790 s ⇒ 60–66 % trần.** Chỉ đạt mục tiêu 60 % ở **đầu trên** của khoảng ước tính (shard hiệu quả nhất). **Không đảm bảo.**
- **Thêm đòn bẩy 4 (tách job)** ⇒ `cong-15-buoc` ≈ 2068 − 670 − … ≈ **~1000–1100 s (~37–41 % trần)** — đạt mục tiêu thoải mái, nhưng phải qua người vì đổi check bắt buộc.
- Khuyến nghị thứ tự: 7 (khe, độc lập) → đo lại thời gian từng collection (lệnh §4a) → 1 + 2 → 3 (bản vá `ci.yml`) → quyết 4 nếu sau 1–3 vẫn > 60 %. Đo lại bằng ba run CI sau khi áp, so với **2068 s** của bảng §1.
- Mọi con số ở cột "tiết kiệm" là **ước tính**; chỉ §1–§2 và §5 (đếm WP) là số đo.

## 7. Lệnh đã chạy (bằng chứng)

- `gh run list --workflow ci --limit 60 --json databaseId,conclusion,createdAt,headBranch,event` — danh sách run.
- `gh api repos/{owner}/{repo}/actions/runs/{50537215517,50391479749,50316288075,50323139350}/jobs` — thời gian job và bước CI (§1).
- `gh api --allow-escape-sequences repos/{owner}/{repo}/actions/jobs/{155936715577,155470316532,155207117612,155230971237}/logs` — bảng "TAT CA PHEP KIEM DAT" 27 bước (§2).
- `gh api .../actions/jobs/155230971090/logs --allow-escape-sequences` — log job đỏ `e2e-playwright` (§3).
- `gh api .../actions/artifacts/17330847084/zip` — artifact `bang-chung` run 50537215517: `integration.log` (825 ca, 13 m 24 s), `unit.log` (5198 ca, 15 s).
- Đọc mã: `tools/kiem-tat-ca.ps1`, `.github/workflows/ci.yml`, `tools/probe-cong-tai-lieu.ps1`, `test/eCommerce.IntegrationTests/*` (đếm `[Fact]/[Theory]`, collection, fixture).
- `node` đếm hàng `status = xong` theo `loai` trong các tệp `phien-*.json` (§5).
- Chưa chạy: `pwsh -File tools/kiem-tat-ca.ps1` (không cần cho phiên đo); đo cục bộ trx của integration bị cắt (§4a).

## 8. Đường lùi

Tệp này chỉ là tài liệu mới: `git rm docs/ops/WP-54-do-thoi-gian.md` (một commit). Không có thay đổi hạ tầng, biến môi trường, migration hay secret.

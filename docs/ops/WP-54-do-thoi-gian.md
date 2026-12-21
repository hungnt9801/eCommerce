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

## § Bước 0 — đo cục bộ N278 (hàng `W54-2a`, vai `ops`, 21/12/2026)

Phạm vi: chỉ đo; không sửa `tools/*.ps1`, `.github/**`, test. Mọi log/trx nằm ở `artifacts/w54/` (gitignore). Nhãn: ✅ đã đo · 🔶 suy ra · ❓ chưa đo.

### B0.1 Máy đo (✅) — KHÁC runner CI

- Windows 10 Pro, Intel Xeon E3-1226 v3 @ 3,30 GHz, **4 lõi / 4 luồng** (`ProcessorCount` = 4), RAM vật lý **19,9 GB** (trống ~5,6 GB lúc bắt đầu).
- Docker Desktop, máy chủ Linux 29.9.3: `NCPU=4`, `MemTotal` ≈ **10,4 GB** (cấu hình giống container 4 CPU / 10 GB của mục 4a).
- Khác runner `ubuntu-latest`: CPU cũ hơn, Docker chạy trong VM, ổ đĩa khác ⇒ **số tuyệt đối không dùng được cho CI** (tổng integration cục bộ 1109 s so với 801 s trên CI). Lợi thực dưới đây chỉ là ước lượng cục bộ; tỉ lệ mới là thứ đáng tham khảo.
- Binary: `dotnet build eCommerce.slnx` (1 m 34 s, 0 lỗi, 8 cảnh báo cũ) rồi mọi lần chạy đều `--no-build`.

### B0.2 Cú pháp lọc xunit v2 + VSTest (✅ chạy thật, `--list-tests --no-build`)

`N0` = `dotnet test test/eCommerce.IntegrationTests --no-build --list-tests --nologo` ⇒ **825** ca (khớp 825 của CI), mất ~4 s mỗi lần liệt kê (ước tính 5–15 s của arch §1.3 là quá cao ⇒ giữ được bất biến N0 = N1+N2+N3 ở cổng).

| Filter (`--filter`) | Ca đếm được |
|---|---:|
| `FullyQualifiedName~.PostgreSqlSchemaTests.` | 52 |
| `FullyQualifiedName~.PostgreSqlLoyaltyHttpTests.` | 24 |
| `FullyQualifiedName~PostgreSqlLoyaltyHttp` (không dấu chấm) | 32 (khớp nhầm cả `PostgreSqlLoyaltyHttpGhiTests`) ⇒ **dấu chấm hai đầu là bắt buộc** |
| `…~.PostgreSqlSchemaTests.\|…~.PostgreSqlLoyaltyHttpTests.` (toán tử `\|`) | 76 = 52 + 24 |
| `…~.PostgreSqlSchemaTests.&FullyQualifiedName!~.TC1` (toán tử `&`, `!~`) | 52 (cú pháp được chấp nhận; không có ca nào tên chứa `.TC1`) |

Kết luận: `~`, `!~`, `|`, `&` đều hoạt động; Theory đếm theo từng bộ dữ liệu (số ca = số dòng `--list-tests`, khớp số `Passed` khi chạy). Chiều dài filter: 725–1338 ký tự — không chạm giới hạn dòng lệnh Windows. 🔶 Không có thuộc tính `Collection` để lọc ⇒ danh sách lớp lấy từ `[Collection]` trong nguồn (script `artifacts/w54/map.mjs`, `cls.mjs`) rồi đối chiếu với `--list-tests`.

Số ca theo collection (✅ từ `--list-tests`, **khác** số đếm nguồn `[Fact]/[Theory]` ở §4a vì Theory nở theo dữ liệu):

| Collection | Lớp | Ca |
|---|---:|---:|
| `postgres` | 21 | 395 |
| `loyalty-host` | 15 | 230 |
| `loyalty-http` | 6 | 49 |
| `chuanhoa` | 1 (`AddressNormalizationTests`, partial nhiều tệp) | 101 |
| `anhxa` | 1 | 18 |
| `wp53` | 4 | 20 |
| không có `[Collection]` (`Wp53LaMoiTruongPhatTrienTests`, hàm thuần) | 1 | 12 |
| **Tổng** | | **825** |

Lớp thứ bảy không thuộc collection nào là bằng chứng cho thiết kế "S1 = phần bù": lớp loại này tự rơi vào S1 mà không cần liệt kê.

### B0.3 Phân hoạch ban đầu của arch §1.3 (3 shard) — ✅ đã đo

| Shard | Nội dung | Filter | N | Tuần tự `seq1` | Song song `par1` |
|---|---|---|---:|---:|---:|
| S1 | phần bù (postgres + lớp chưa gán) | `!~` mọi lớp của S2, S3 (27 lớp) | **407** | 39 s | 65 s |
| S2 | `loyalty-host` | `~` 15 lớp | **230** | 195 s | 222 s |
| S3 | `loyalty-http`+`chuanhoa`+`anhxa`+`wp53` | `~` 12 lớp | **188** | **875 s** | 907 s |

- N1 + N2 + N3 = 407 + 230 + 188 = **825 = N0** (✅), không lớp nào xuất hiện ở hai shard (`uniq -d` = 0).
- `T1+T2+T3` = **1109 s** (tuần tự, 1 lần); `T_par` = **908 s** (1 lần) ⇒ lợi thực = **201 s** — chỉ vừa đủ ngưỡng 200 s, vì S3 một mình chiếm 875 s.
- Chạy: 3/3 shard `exit 0`, `Passed` 407 / 230 / 188, `Failed` 0, `Skipped` 0.

Nguyên nhân mất cân bằng (✅ từ trx `seq1`, tổng `duration` ca theo collection): `wp53` **484,6 s** (riêng `Wp53SeedBuocDoiMatKhauTests` 309,8 s; `PostgreSqlShippingHubSeedTests` 86,4 s; `PostgreSqlLoyaltySeedTests` 85,6 s — mỗi ca chạy DbMigrator tiến trình con), `chuanhoa` 149,1 s, `loyalty-host` 140,1 s, `loyalty-http` 58,3 s, `postgres` 15,2 s, `anhxa` 10,3 s. Ước giả thuyết "S1 ~230 ca là nặng nhất" của arch §1.3 **sai**: S1 là shard nhẹ nhất, `wp53` (20 ca) mới là nặng nhất. 🔶 Mỗi collection có thêm ~40 s dựng fixture (PG + Redis + DbMigrator).

### B0.4 Cân lại một lần (§1.6 mục 4) — phân hoạch `G1/G2/G3` (✅ đã đo 3 lần)

| Shard | Nội dung | Filter | N | Wall `rb1` / `rb2` / `rb3` |
|---|---|---|---:|---|
| G1 | phần bù: `postgres` + `chuanhoa` + `loyalty-http` + `anhxa` + lớp không collection | `!~` 19 lớp (15 `loyalty-host` + 4 `wp53`), 942 ký tự | **575** | 498 / 511 / 523 s |
| G2 | `loyalty-host` | `~` 15 lớp | **230** | 251 / 256 / 258 s |
| G3 | `wp53` | `~` 4 lớp | **20** | 600 / 598 / 605 s |

- N = 575 + 230 + 20 = **825 = N0** (✅ `--list-tests`); mọi lần `exit 0`, `Passed` 575 / 230 / 20, `Failed` 0, `Skipped` 0 (cả 9 tiến trình).
- `T_par` = **600 / 598 / 605 s**, trung vị **600 s**. Lợi thực so với tuần tự hiện nay (`T1+T2+T3` = 1109 s) = **509 s** (thấp nhất trong 3 lần: 504 s) ≈ 46 % tổng; ⇒ vượt ngưỡng 200 s gấp > 2,5 lần.
- G3 (`wp53`) là đường găng: không thể chia nhỏ hơn mà không cắt collection `DisableParallelization`. 🔶 Giới hạn dưới của T_par ≈ 600 s trên máy này; thêm shard chỉ có ích nếu tách được `wp53` (việc của `qa`, ngoài phạm vi).
- Sau mọi lượt đo: `docker ps -aq` từ 8 (nền) lên 9 container — 1 container Ryuk của Testcontainers còn lại (✅ quan sát; đúng rủi ro "container mồ côi" §1.5); không có tiến trình `dotnet test` nào của lượt này còn chạy.

### B0.5 Kết luận theo `D-591` (4) (ngưỡng: lợi thực ≥ 200 s + 5 lần xanh liên tiếp + Σ ca ≥ 825 + tổng `--list-tests` khớp)

| Điều kiện | Kết quả |
|---|---|
| Lợi thực ≥ 200 s | ✅ phân hoạch ban đầu 201 s (sát ngưỡng, 1 lần); phân hoạch cân lại **509 s** (3 lần) |
| Σ `Passed` ≥ 825, `Failed` = 0 | ✅ mọi lần (825 mỗi lần) |
| N0 = N1+N2+N3 bằng `--list-tests` | ✅ cả hai phân hoạch (825) |
| 5 lần xanh liên tiếp | ❓ **chưa đạt**: cục bộ có 3 lần xanh liên tiếp cho phân hoạch G (1 lần cho phân hoạch ban đầu); còn thiếu 2 lần + chưa chạy trên runner/Docker Linux thật |
| 0 ca chạm > 80 % hạn chờ (§1.5) | ❓ chưa đo (cần thanh tra trx/log theo ca; chưa làm) |

**Khuyến nghị: chưa đủ số đo để áp** (`chua-du-so-do`) — chỉ còn thiếu tiêu chí ổn định (2 lần xanh nữa + kiểm hạn chờ + 1 lần đo trên CI Linux); lợi thực không phải vấn đề. Nếu áp, dùng phân hoạch **G1/G2/G3** (phần bù + `loyalty-host` + `wp53`), **không** dùng S1/S2/S3 của arch §1.3. Đề xuất sửa arch §1.3: S3 → chỉ `wp53`; `loyalty-http` + `chuanhoa` + `anhxa` về phần bù. Số ca trên đã dùng đơn vị `--list-tests` (825), thay cho "~230/~190/~157" đếm nguồn.

### B0.6 [15] `test-cong-kiem.ps1` và [27] so ảnh — chưa đo (❓), lý do và cách đo

- **Chưa đo** [15] và [27] ở lượt này: máy dev chỉ có 4 lõi và mọi lượt đo shard cần độc quyền CPU/Docker (chạy chồng sẽ làm sai T_par); lượt đo shard đã chiếm ~2 giờ. Không có số để bịa.
- [15] (khảo sát nguồn, ✅): tệp 1964 dòng, 76 ca `It`, hàm `It` (dòng 67–80) là điểm chung duy nhất bọc mỗi ca ⇒ đo từng ca chỉ cần thêm `Stopwatch` quanh `& $Than` và in bảng `Nhom/Ten/giây` (việc sửa `tools/test-cong-kiem.ps1` của `W54-2b`/`2a` sau, không làm ở lượt chỉ đo). Có thể đo ngay không sửa tệp bằng bản sao tạm trong `tools/` rồi xoá.
- [27] (khảo sát nguồn, ✅): `tools/kiem-tat-ca.ps1:849-861` chạy `playwright test -c e2e/visual/playwright.visual.config.ts`; `workers: 1`, `timeout: 90_000` (`apps/admin-web/e2e/visual/playwright.visual.config.ts:44-46`); khởi động Host DLL + `next start` qua `webServer`/`reuseExistingServer`. Ảnh chuẩn chỉ hợp lệ trên Linux ⇒ phân bổ khởi động/27 route phải **đo trên CI Linux** (dispatch `ci.yml` trên nhánh WP, đọc `--reporter=list` hoặc json từng ca).

### B0.7 Lệnh đã chạy (✅ bằng chứng)

- `dotnet build eCommerce.slnx --nologo -v q`
- `dotnet test test/eCommerce.IntegrationTests --no-build --list-tests --nologo [--filter "<f>"]` (N0, các filter ở B0.2, S1–S3, G1–G3)
- `dotnet test test/eCommerce.IntegrationTests --no-build --nologo --filter "<f>" --logger "trx;LogFileName=<tag>.trx" --results-directory artifacts/w54/trx` — tuần tự `seq1` (S1→S2→S3), song song `par1` (3 tiến trình cùng lúc), và `rb1`…`rb3` (G1/G2/G3 cùng lúc); thời gian đo bằng `date +%s` quanh từng tiến trình. Kịch bản: `artifacts/w54/run.sh`, `run2.sh`.
- Phân tích trx: `artifacts/w54/trx.mjs seq1` (tổng `duration` theo collection).
- Ghi chú trung thực: `par1` chỉ đo 1 lần (kịch bản gốc dự kiến `par1`–`par3` + `seq2`, bị tôi dừng sau `par1` để dành thời gian cho phân hoạch cân lại); `seq` chỉ đo 1 lần (không có lần 2) ⇒ không có trung vị cho `T1`–`T3`.

## § Thi công W54-2a (N278, vai `ops`, 21/12/2026)

Phạm vi: shard integration (`G1/G2/G3` của B0.4) trong cổng cục bộ; chưa đụng `.github/**`. Nhãn: ✅ đã chạy · ❓ chưa làm.

### T1. Tệp đổi

| Tệp | Thay đổi |
|---|---|
| `tools/shard-integration.ps1` (mới, chỉ hàm) | `Lay-LopTheoCollection` (quét `[Collection("…")]` theo ranh giới LỚP, bỏ chú thích, partial dedupe, đối số không phải chuỗi hằng ⇒ throw) · `Tao-BoLocShard` (G1 = phần bù, dấu chấm hai đầu) · `Dem-SoCaListTests` · `Kiem-TongSoCaListTests` · `Gop-KetQuaShard` · `Phan-Tich-LogIntegration` · `Chay-CacShard` (tiến trình riêng/shard, `-SoSongSong`, chờ MỌI shard, khởi động shard nặng trước) · `Chay-IntegrationShard` (điều phối) · `Lay-NguongPassedIntegration` (=825, một chỗ, chỉ tăng) |
| `tools/kiem-tat-ca.ps1` | tham số `-SoShardSongSong` (`ValidateRange(1,64)`, mặc định `min(3, ProcessorCount-1)` tối thiểu 1); bước [4] gọi `Chay-IntegrationShard` với `--no-build`; chú thích bước [6] ⇒ "hàng dong-wp `status=xong`". Không đổi hạn chờ nào |
| `tools/ci-khang-dinh.ps1` | cộng mọi dòng `Passed!/Failed!` khi có dòng `INTEGRATION SHARD`; điều kiện mới **A8** (M=N, số dòng = N, Σ khớp dòng tổng, Failed=0); log cũ một dòng giữ nguyên |
| `tools/test-cong-kiem.ps1` | nhóm 1h, 13 ca `SH1`–`SH13` (tiến trình `dotnet` GIẢ, không chạy bộ integration thật) |

Quy tắc cổng: đếm `--list-tests` N0 và N1+N2+N3 (sai ⇒ đỏ, KHÔNG chạy test); sau chạy: mỗi shard exit=0 + có dòng `Passed!|Failed!`, Failed=0, Σ Passed ≥ 825; log nối thứ tự G1,G2,G3 vào `integration.log` + dòng `INTEGRATION SHARD: n/n shard, Passed Σ, Failed Σ, Skipped Σ`; danh sách lớp G2/G3 in vào đầu log mỗi shard.

### T2. `test-cong-kiem.ps1` (✅ chạy `pwsh -File tools/test-cong-kiem.ps1`)

- Trước: 76 `It` (89 sau khi thêm). Sau: **+13 ca** (SH1–SH13). Nhóm 1h chạy riêng (bản trích tạm, đã xoá): 13/13 DAT.
- Ca đỏ có sẵn, KHÔNG do thay đổi này (lượt 1, tệp không bị đụng): `B2)` của `kiem-ngan-sach-bundle` (khối cũ không khớp vì `ngan-sach-bundle-baseline.ps1` ra CRLF ở working copy) và `Y1)` (hai launcher gitignored `ecommerce-start.ps1`/`ecommerce-run-chung.ps1`, đã biết).

### T3. Negative control (✅ đột biến thủ công → chạy nhóm 1h → khôi phục từ bản sao, `cmp` khớp)

| # | Đột biến | Ca đỏ | Khôi phục xanh |
|---|---|---|---|
| M1 | bỏ kiểm shard exit≠0 | SH4, SH5, SH8, SH10 | ✅ 13/13 |
| M2 | bỏ kiểm thiếu dòng `Passed!/Failed!` | SH5, SH9 | ✅ |
| M3 | bỏ kiểm N1+N2+N3 = N0 | SH6, SH7 | ✅ |
| M4 | `Phan-Tich-LogIntegration` bỏ kiểm số dòng = số shard | SH12 | ✅ |
| M5 | `-SoSongSong` luôn 1 (ép tuần tự) | SH10 | ✅ |
| M6 | `-SoSongSong 1` bị bỏ qua (luôn song song) | SH10 | ✅ |
| M7 | bỏ ngưỡng Σ Passed | SH5, SH11 | ✅ |
| M8 | G1 không phủ định lớp của G3 | SH3 | ✅ |
| M9 | `ci-khang-dinh` A8 không ghi lỗi | SH12 | ✅ |
| M10 | `ci-khang-dinh` in số shard đầu làm tổng | SH12 | ✅ |
| M11 | bước [4] bỏ `--no-build` | SH13 | ✅ |
| M12 | bước [4] không truyền `-SoShardSongSong` | SH13 | ✅ |
| M13 | quét nguồn không bỏ khối `/* */` | SH2 | ✅ |
| M14 | partial không dedupe | SH1, SH2, SH10 | ✅ |
| M15 | bỏ dòng `SoShardSongSong=<n> ProcessorCount=<p>` (M15a: không `$dongIn.Add` ⇒ SH14 đỏ “DongIn thiếu dòng”; M15b: không ghi vào log gộp ⇒ SH14 đỏ “integration.log thiếu dòng”) | SH14 | ✅ 22/22 nhóm 1d+1h, `cmp` khớp bản sao |

D-592 (a) (N278, W54-2a): `Chay-IntegrationShard` in dòng `SoShardSongSong=<n> ProcessorCount=<p>` (n = `max(1, -SoSongSong)` thực dùng; p = `[Environment]::ProcessorCount`) vào `DongIn` (⇒ stdout bước [4] ⇒ `gate.log`) và đầu `integration.log` (kể cả nhánh đếm lệch). Ca `SH14` (3 giá trị 2/1/0→1, nhánh đếm lệch, bước [4] in `$r.DongIn`). Test: nhóm 1d+1h chạy riêng (bản trích tạm đã xoá) 22/22; `pwsh -NoProfile -File tools/test-cong-kiem.ps1` 88/90 (B2, Y1 đỏ sẵn, không liên quan).

Ghi chú trung thực: lần đầu M13 (bỏ cắt `//`) **không** đỏ vì `[Collection]` trong dòng `//` vốn không khớp neo đầu dòng ⇒ đổi mẫu thử sang khối `/* */` có `[Collection]` ở đầu dòng rồi đột biến đúng nhánh đó (M13). Ca `SH9` ban đầu đỏ thật vì `Doc-KetQuaShard` không nhận log rỗng ⇒ sửa `AllowEmptyString` (đúng lỗi fail-closed cần bắt). Số đếm 9/13, 11/13… đã được đối chiếu với tên ca đỏ (không chỉ số).

### T4. Lệnh

- Chạy riêng bước [4]: **không có** tham số (không thêm theo yêu cầu). Cách cô lập: `pwsh -NoProfile -Command ". tools/shard-integration.ps1; Chay-IntegrationShard -ThamSoCoSo @('test','test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj','--nologo','--no-build') -ThuMucNguon test/eCommerce.IntegrationTests -ThuMucLog artifacts/shard -LogGop artifacts/shard/integration.log -SoSongSong 3"` (sau khi `dotnet build`); chạy tuần tự cùng ba filter: `-SoShardSongSong 1` của `kiem-tat-ca.ps1` hoặc `-SoSongSong 1` ở trên.
- ❓ Chưa làm: chạy shard thật qua `kiem-tat-ca.ps1` (ORCH chạy 5 lần xanh), đo trên CI Linux, `.github/**` (W54-2c).
- Đường lùi: `-SoShardSongSong 1` (cùng ba filter, tuần tự); hoặc `git checkout -- tools/kiem-tat-ca.ps1 tools/ci-khang-dinh.ps1` và xoá `tools/shard-integration.ps1` để về một lệnh `dotnet test` cũ.

## § Chạy thật 3 lần qua Chay-IntegrationShard (ORCH, N278)

ORCH chạy thật hàm điều phối của `tools/shard-integration.ps1` (không qua `kiem-tat-ca.ps1`), 3 lần liên tiếp, sau `dotnet build`. Nguồn số: `artifacts/shard-n278/summary.txt`, `artifacts/shard-n278/run<i>.out` (thư mục `artifacts/` bị gitignore, chỉ để dẫn đường; VPS/CI không có). Đã kiểm lại bằng đọc `summary.txt` và grep `DongTong` trong `run*.out` trước khi ghi.

### R1. Lệnh (✅)

```text
pwsh -NoProfile -Command ". tools/shard-integration.ps1; Chay-IntegrationShard -ThamSoCoSo @('test','test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj','--nologo','--no-build') -ThuMucNguon test/eCommerce.IntegrationTests -ThuMucLog artifacts/shard-n278/run<i> -LogGop artifacts/shard-n278/run<i>/integration.log -SoSongSong 3"
```

Kịch bản: `artifacts/shard-n278/run.sh`; log: `artifacts/shard-n278/run<i>.out`; tổng hợp: `artifacts/shard-n278/summary.txt`.

### R2. Số đo (✅ đọc từ `summary.txt` và `run*.out`)

| Lần | Exit | Wall | Dòng tổng `DongTong` |
|---|---:|---:|---|
| run1 | 0 | 664 s | `INTEGRATION SHARD: 3/3 shard, Passed 825, Failed 0, Skipped 0` |
| run2 | 0 | 609 s | `INTEGRATION SHARD: 3/3 shard, Passed 825, Failed 0, Skipped 0` |
| run3 | 0 | 613 s | `INTEGRATION SHARD: 3/3 shard, Passed 825, Failed 0, Skipped 0` |

- Trung vị wall = **613 s** (664 / 609 / 613). Khoảng 609-664 s, chênh 55 s.
- `docker ps -aq` sau 3 lần = **8**, bằng nền trước đó ⇒ không còn container mồ côi (✅ quan sát; khác lần đo B0.4 là 9 container, nay không còn Ryuk sót).

### R3. Đối chiếu `D-591` (4)

| Điều kiện | Kết quả | Nhãn |
|---|---|---|
| Lợi thực cục bộ ≥ 200 s | tuần tự 1109 s (B0.3, 1 lần) − trung vị 613 s ≈ **496 s** ≥ 200 | ✅ |
| Số lần xanh liên tiếp phân hoạch G1/G2/G3 ≥ 5 | 3 đo thủ công (B0.4) + 3 chạy thật qua `Chay-IntegrationShard` = **6** ≥ 5 | ✅ |
| Σ `Passed` ≥ 825, `Failed` = 0 | 825 / 0 mỗi lần (3/3 shard) | ✅ |
| N0 = N1+N2+N3 | `Chay-IntegrationShard` đếm `--list-tests` trước khi chạy, mỗi lần đều qua (nếu lệch thì đỏ, không chạy test) | ✅ |
| 0 ca chạm > 80 % hạn chờ (§1.5) | chưa quét theo ca | ❓ |
| Đo trên runner Linux/Docker thật | chưa dispatch `ci.yml` | ❓ |

Ghi chú: lợi thực 496 s dùng mẫu tuần tự 1 lần (không có trung vị cho `T1`-`T3`, xem B0.7), và 6 lần xanh gộp hai cách chạy (B0.4 chạy tay từng filter, 3 lần sau qua hàm điều phối); độ tin cậy của con số 496 s vì vậy thấp hơn con số wall 613 s. Hai mục ❓ còn lại thuộc W54-2c (`.github/**`) và việc quét hạn chờ; chưa có số để ghi.

## § Quét thời gian so với hạn chờ (`D-592` (b), `N280`, vai `qa`)

Chép từ [`docs/tests/WP-54-testplan.md`](../tests/WP-54-testplan.md) §4.3 (`D-592` (b)). Mục này đóng dòng ❓ "0 ca chạm > 80 % hạn chờ" của bảng R3 ở trên; dòng đo trên runner Linux/Docker thật không đổi.

Máy dev Windows, `ProcessorCount=4`, RAM 19,9 GB; gọi đúng `Chay-IntegrationShard -SoSongSong 3` của bước [4] thêm `--logger trx`; tiến trình con đo bằng cách lấy mẫu
(`Win32_Process` + `netstat`, chu kỳ ~1–2 s, chỉ đọc). Kết quả: `--list-tests` N₀ = 829 = 579 + 230 + 20; `INTEGRATION SHARD: 3/3 shard, Passed 829, Failed 0, Skipped 0`;
tường **672,9 s** (gồm 4 lượt `--list-tests`).

| Hạn chờ | Ngưỡng 80 % | Đo được (max) | Vượt |
|---|---:|---:|---:|
| DbMigrator 5 phút (`Wp53MoiTruongTienTrinh.cs:140`) | 240 s | 46,9 s thời gian sống tiến trình (29 tiến trình, trung vị 20,8) | 0 |
| Health Host 3 phút (`:180`) | 144 s | 27,8 s từ khởi chạy tới lúc mở cổng nghe (8 tiến trình, trung vị 6,8) — **số thay thế** cho thời điểm `/health-status` 200 | 0 |
| Ca test (xUnit không đặt `Timeout`; so với hạn chặt nhất 144 s) | 144 s | 95,2 s (`TC21_a` `development`) | 0 |
| `HttpClient` 60 s mỗi request | 48 s | 3 ca dài hơn 48 s (95,2 · 53,9 · 49,2 s) nhưng phần lớn là DbMigrator + khởi động Host; phần còn lại sau khi Host mở cổng ≲ 20 s | 0 (suy ra, không đo từng request) |

**Số ca vượt 80 % hạn chờ: 0** ⇒ không đổi mặc định `-SoShardSongSong`, không đổi hạn chờ, không skip ca.

| Shard | Ca | Σ duration (s) | Tường trx (s) | Ca chậm nhất (s · lớp · ca rút gọn) |
|---|---:|---:|---:|---|
| G1 | 579 | 300,3 | 550,3 | 35,4 `ShippingHubW212eDbHttpTests.Hai_tien_trinh_Host_Redis_that…` · 19,8 `ShippingHubW212eHttpTests.W212e_HTTP_ma_tran_8_route…` · 13,2 `AddressNormalizationTests.D476_lo_giu_dich…` · 12,4 `…TC44_BR007_NoMapping…` · 11,2 `ShippingHubW212eHttpTests…IsConfirmedByCarrier…` |
| G2 | 230 | 184,8 | 301,8 | 36,0 `ShippingHubWebhookB1HostTests.TC02…1000_lan_trung_TUAN_TU` · 19,5 `…1000_lan_trung_SONG_SONG` · 10,3 `ShippingHubD532HostTests.TC88…` · 10,1 `PostgreSqlLoyaltyCongTests.A1_that…` · 10,1 `…A2_A3_that…` |
| G3 | 20 | 602,6 | 656,1 | 95,2 `Wp53SeedBuocDoiMatKhauTests.TC21_a (development)` · 53,9 `…TC21_b` · 49,2 `…TC21_a (" Development ")` · 44,8 `…TC21_a (Development)` · 33,5 `…TC22_b (null)` |

`G3` vẫn là đường găng. Bốn ca của `ShardBaoPhuTests` tổng ~2,1 s. Trx và log nằm ngoài repo (không commit).

## § Thời gian từng ca của bước [15] `test-cong-kiem.ps1` (`BR-18`, TC-WP54-31 — `W54-5`, N282, vai `ops`)

Thay mục "chưa đo" của B0.6 cho phần [15]. Harness giờ tự in bảng `THOI GIAN TUNG CA` (chậm nhất trước) và dòng `TONG` trước dòng kết luận
`TEST CONG KIEM`; chỉ thêm phép đo, không đổi phán định. Thời gian mỗi ca là phần thân `It`; phần chuẩn bị ở cấp `Describe` không tính.

**Máy đo:** máy dev Windows 10 Pro, Xeon E3-1226 v3, 4 lõi (B0.1), `pwsh` 7.7.1, Docker đang chạy. Lệnh: `pwsh -NoProfile -File tools/test-cong-kiem.ps1`
(cả bộ, 1 lượt). Kết quả: 89/91 đạt, 2 đỏ có sẵn (`B2`, `Y1`); tổng 91 ca **324,4 s**, toàn script **326,8 s**. Số tuyệt đối không dùng được cho runner CI.

| # | Ca | Nội dung rút gọn | Giây |
|---:|---|---|---:|
| 1 | `A` | GhiNho → build → Kiem (có build thật) | 140,6 |
| 2 | `SH14` | dòng `SoShardSongSong`/`ProcessorCount` (4 lượt tiến trình giả) | 28,0 |
| 3 | `G` | `kiem-db` trên DB sạch | 23,8 |
| 4 | `SH10` | tuần tự so với song song | 14,1 |
| 5 | `J` | dòng probe GUID ở bảng ngoài danh sách | 10,1 |
| 6 | `H` | dòng xoá mềm ở bảng phải rỗng | 9,8 |
| 7 | `I` | cờ bảo mật `admin = false` | 9,4 |
| 8 | `K` | DB sạch lại sau các ca tiêm | 9,0 |
| 9 | `Y9` | cổng tài liệu `-TuKiem` + repo thật | 6,6 |
| 10 | `Y10` | PR gộp `-CheDo Auto` | 6,0 |
| 11 | `SH8` | shard G2 `exit 1` | 4,6 |
| 12 | `SH15` | tiến trình giả không dùng cache `pwsh` chung (mới) | 4,5 |
| 13 | `SH9` | shard G3 thiếu dòng `Passed!` | 4,5 |
| 14 | `SH11` | ngưỡng `Passed` | 4,5 |
| 15 | `L2` | `Invoke-KhongCoDoiMatKhau` tắt rồi bật lại | 3,1 |
| 16 | `C1` | negative control đỏ → xanh | 2,5 |
| 17 | `SH12` | `ci-khang-dinh` cộng shard | 2,3 |
| | **Tổng 91 ca** | | **324,4** |

**Theo CI (runner `ubuntu`)** — đọc từ `tools/_tam-kiem/test-cong.log` trong bằng chứng của từng run; cả hai run `91/91 DAT`:

| Run | SHA | Tổng 91 ca (s) | 5 ca chậm nhất (ca: giây) |
|---|---|---:|---|
| `50874449884` (G6) | `182570e3` | 133,4 (toàn script 133,6) | `A` 36,5 · `SH14` 23,0 · `SH10` 11,6 · `J` 4,1 · `I` 4,0 (`G` cũng 4,0) |
| `50870627276` | `0e02765c` | 152,9 (toàn script 153,2) | `A` 42,2 · `SH14` 23,8 · `SH10` 12,5 · `H` 5,2 · `J` 5,1 |

## § `BR-15` — thời gian job `cong-15-buoc` sau bản vá cache `610273a2` (`W54-5`, N282)

Bốn run xanh sau bản vá; trần job 45 phút = 2700 s.

| Run | SHA | `cong-15-buoc` (s) | % trần |
|---|---|---:|---:|
| `50812891231` | `80baad0e` | 1239 | 45,9 |
| `50835901680` lượt 2 | `9aaede3c` | 1689 | 62,6 |
| `50870627276` | `0e02765c` | 1529 | 56,6 |
| `50874449884` | `182570e3` | 1311 | 48,6 |

| Chỉ số | Sau (4 run) | Mục tiêu | Kết luận |
|---|---:|---:|---|
| Trung vị | 1420 s (52,6 %) | ≤ 1620 s | ĐẠT |
| Max | 1689 s (62,6 %) | ≤ 1755 s | ĐẠT |

- Trước bản vá: trung bình **2068 s** (76,6 %, §1).
- Bốn run ở **bốn head khác nhau**, không phải lặp lại cùng một mã; biên dao động max − min = **450 s**.

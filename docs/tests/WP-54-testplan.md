# Testplan `WP-54` — kế hoạch kiểm hạ tầng CI `cong-15-buoc` (21/12/2026)

> **Hàng `W54-1` (WP-54, chuỗi `gd3-3`, phiên `N277`, nhánh `feat/gd3-wp54-ci-nhanh`, vai `qa`)** — giai đoạn **LẬP KẾ HOẠCH KIỂM**.
> Chưa viết/sửa test, `tools/**`, `.github/**`, code sản phẩm. Mọi ô "Bằng chứng" và "Số đo" bên dưới là **kế hoạch — CHƯA CHẠY**;
> W54-2a/2b/2c/4 điền bằng exit code + output thật.
> Nguồn: [`docs/inbox/WP-54-arch.md`](../inbox/WP-54-arch.md) (thiết kế `arch`, gọi tắt **[arch §n]**),
> [`docs/ops/WP-54-do-thoi-gian.md`](../ops/WP-54-do-thoi-gian.md) (số đo `ops`, gọi tắt **[ops §n]**), `D-561` ④, `D-422` ②, `D-496` ③.
>
> - **Hàng hạ tầng, không có SRS/tài liệu feature** ⇒ không có `BR-*` thật; yêu cầu do chính thiết kế khai ở §1 (mã `R-WP54-nn`; tiền lệ
>   `docs/tests/W52-y9-testplan.md`). `check-agent-artifact.ps1 -Kind testplan` đòi `-Srs` có `**BR-NN**` ⇒ mỗi yêu cầu khai thêm bí danh `BR-nn`
>   (cùng số) và chạy cổng với **chính tệp này** làm `-Srs` — phép kiểm này **không độc lập**; bằng chứng thật là §3–§6.
> - **Tầng K-06:** Domain/Application/API/OpenAPI = **N/A** (không đổi module ABP, không DTO, không endpoint). UI lõi = **N/A** (chỉ đổi khai báo font).
>   Tầng áp dụng: tự kiểm cổng `-TuKiem` · `test-cong-kiem.ps1` · test reflection .NET (`eCommerce.IntegrationTests`) · so ảnh visual · đo CI.

## 1. Yêu cầu

Cột nguồn: `D-561` ④ (giảm thời gian + ổn định, không nới kiểm) · `D-422` ② / `D-496` ③ (danh sách WP chế độ PR gộp) · [arch §n].

- **R-WP54-01** (= **BR-01**) — Shard integration **không bỏ, không trùng ca**: N₁ + N₂ + N₃ = N₀ (`--list-tests`); sau chạy Σ `Passed` ≥ 825, `Failed` = 0 [arch §1.3 #3].
- **R-WP54-02** (= **BR-02**) — Mỗi lớp test integration thuộc **đúng một** shard; shard `S1-con-lai` là phần bù (lớp mới luôn chạy ở S1);
  collection lạ chưa có trong quy tắc ⇒ test bảo vệ **đỏ** [arch §1.3 #1, #2].
- **R-WP54-03** (= **BR-03**) — Fail-closed khi gộp: bất kỳ shard `exit ≠ 0` ⇒ cổng đỏ; shard thiếu dòng `Passed!|Failed!` (testhost chết) ⇒ đỏ; chờ **mọi** shard xong [arch §1.4].
- **R-WP54-04** (= **BR-04**) — `ci-khang-dinh.ps1` **cộng mọi dòng `Passed!`** và đòi số dòng = số shard; không in số của shard đầu như tổng [arch §1.4; hiện `tools/ci-khang-dinh.ps1:291`].
- **R-WP54-05** (= **BR-05**) — Bước [4] có `--no-build` (điều kiện của shard) [arch §2; hiện `tools/kiem-tat-ca.ps1:246`].
- **R-WP54-06** (= **BR-06**) — Đường lùi `-SoShardSongSong 1` chạy **tuần tự cùng ba filter**, kết quả tổng như song song [arch §1.4].
- **R-WP54-07** (= **BR-07**) — Không nới hạn chờ (DbMigrator `TimeSpan.FromMinutes(5)`, hạn chờ health Host, hạn chờ ca), không bỏ/skip ca, không hạ ngưỡng ảnh 0 [arch §1.4, §2; `D-561` ④].
- **R-WP54-08** (= **BR-08**) — Probe PR gộp chỉ nhận hàng `status = xong` **và** `loai = dong-wp`: `doc-gate`/`code`/`nguoi`/`ui`/… không vào [`D-496` ③; arch §6.2 bước 2].
- **R-WP54-09** (= **BR-09**) — Hàng `xong` **thiếu `loai` hoặc `loai` rỗng** ⇒ `Loi` ≠ rỗng (fail-closed), danh sách rỗng ⇒ PrGop `exit 1` [arch §6.2 bước 1; AQ1].
- **R-WP54-10** (= **BR-10**) — So `loai` **phân biệt hoa thường** (`Dong-WP` không nhận); `dong-wp` nhưng `status ≠ xong` không nhận [arch §6.3 K4, K6].
- **R-WP54-11** (= **BR-11**) — Không còn hàng `dong-wp` `xong` nào ⇒ danh sách rỗng ⇒ PrGop `exit 1` (đỏ, không xanh nhầm) [arch §6.3 K5].
- **R-WP54-12** (= **BR-12**) — Bộ so sánh `D-407`/`D-422` ② (WP 16, 17, 18, 22–26, 41–52) **vẫn nằm** trong danh sách thật dựng từ `agents/state/phien-*.json`; tập mới tính lại và ghi số
  (ops ước 26 WP: 16–26, 28, 31, 41–53 [ops §5]; WP-29, 30, 32, 33, 34 chưa có code ⇒ **không** vào) [arch §6.2 cuối].
- **R-WP54-13** (= **BR-13**) — `next/font/local` tự host **đúng tệp woff2** Google đang trả: so ảnh 27 route ở **ngưỡng 0**, `skipped = 0`, 0 tệp ảnh chuẩn đổi; build không còn gọi mạng Google [arch §4].
- **R-WP54-14** (= **BR-14**) — Cache `pnpm store` + `~/.cache/ms-playwright` chỉ là **bản vá cho người** (`ci.yml` không do vai sửa); `pnpm install --frozen-lockfile` và `playwright install --with-deps` **vẫn chạy**;
  bản vá không đổi tên check `cong-15-buoc`, không đổi số bước (27) [arch §2, §3].
- **R-WP54-15** (= **BR-15**) — Mục tiêu thời gian: trung vị `cong-15-buoc` ≤ **1620 s** và max ≤ 1755 s trên ≥ 3 run CI xanh sau `W54-n` (trước: TB 2068 s) [arch §8]. **Không tự động kiểm được** (§4).
- **R-WP54-16** (= **BR-16**) — Số ca **chỉ tăng**: unit ≥ 5198, integration ≥ 825 (+ ca reflection mới), so ảnh 27/27, E2E 8/8, 27/27 bước cổng; `-TuKiem` ≥ 49 + 6; không giảm `test-cong-kiem.ps1` [`CLAUDE.md` §3].
- **R-WP54-17** (= **BR-17**) — TC-23 (`e2e/host-log/tc-23-token-khong-lo.spec.ts:134`) là nghi vấn flake **riêng**, ngoài WP-54: phân loại (timeout/assertion) từ artifact, **không** đổi ca, **không** tăng hạn chờ [arch §5; ops §3].
- **R-WP54-18** (= **BR-18**) — Bước [15] (`test-cong-kiem.ps1`) và [27] (so ảnh) **chỉ đo**: có bảng đo, **không** giảm ca/route, không nới ngưỡng, không cập nhật ảnh chuẩn [arch §2].

Tổng: **18** yêu cầu.

## 2. Bảng yêu cầu → ca → tầng

Quy ước mã ca `TC-WP54-xx`. "Hạng mục" theo [arch §7]: **2a** (`ops`: `kiem-tat-ca.ps1`, `ci-khang-dinh.ps1`, `test-cong-kiem.ps1`) · **2b** (`qa`: probe + test bảo vệ) · **2c** (`fe`: font) · **n** (người: `ci.yml`).

| Yêu cầu | Ca | Hạng mục | Tầng | Số ca tối thiểu |
|---|---|---|---|---:|
| R-WP54-01 | TC-WP54-01, 02 | shard (2a) | `test-cong-kiem.ps1` + chạy thật | 2 |
| R-WP54-02 | TC-WP54-03, 04, 05 | shard (2b) | test reflection .NET | 3 |
| R-WP54-03 | TC-WP54-06, 07, 08 | shard (2a) | `test-cong-kiem.ps1` (+ chạy thật) | 3 |
| R-WP54-04 | TC-WP54-09, 10 | `ci-khang-dinh` (2a) | `test-cong-kiem.ps1` | 2 |
| R-WP54-05 | TC-WP54-11 | `--no-build` (2a) | `test-cong-kiem.ps1` (chốt tĩnh) | 1 |
| R-WP54-06 | TC-WP54-12 | shard (2a) | chạy thật (đo) | 1 |
| R-WP54-07 | TC-WP54-13 | mọi lát | chốt tĩnh (`git diff`) | 1 |
| R-WP54-08 | TC-WP54-14 (K1), 15 (K2) | probe (2b) | `-TuKiem` | 2 |
| R-WP54-09 | TC-WP54-16 (K3) | probe (2b) | `-TuKiem` | 1 |
| R-WP54-10 | TC-WP54-17 (K4), 18 (K6) | probe (2b) | `-TuKiem` | 2 |
| R-WP54-11 | TC-WP54-19 (K5) | probe (2b) | `-TuKiem` | 1 |
| R-WP54-12 | TC-WP54-20, 21 | probe (2b) | `-TuKiem` + `test-cong-kiem.ps1` (`Y10`) | 2 |
| R-WP54-13 | TC-WP54-22, 23, 24 | font (2c) | so ảnh visual (CI Linux) + build chặn mạng | 3 |
| R-WP54-14 | TC-WP54-25, 26 | `ci.yml` (n) | chốt tĩnh bản vá | 2 |
| R-WP54-15 | TC-WP54-27 | đo (W54-5) | đo CI | 1 (≥ 3 run) |
| R-WP54-16 | TC-WP54-28, 29 | mọi lát | cổng đầy đủ + đếm | 2 |
| R-WP54-17 | TC-WP54-30 | TC-23 | phân loại artifact | 1 |
| R-WP54-18 | TC-WP54-31 | đo (2a) | chốt tĩnh + bảng đo | 1 |

Phủ kế hoạch: **18/18** yêu cầu có ≥ 1 ca. Riêng R-WP54-15 và R-WP54-17 **không tự động hoá** được (xem §4, §5).

### 2.1 Chi tiết ca

Mọi lệnh chạy qua **Git Bash**, đường dẫn dùng `/`. `<csproj>` = `test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj`.

| Ca | Mô tả | Kết quả mong đợi | Lệnh chính xác |
|---|---|---|---|
| **TC-WP54-01** | Tổng `--list-tests` các filter = không filter (N₁+N₂+N₃ = N₀) | cổng in `N0 = N1+N2+N3`; lệch ⇒ đỏ. Nếu `--list-tests` ×4 > 40 s (arch 1.3 #3) ⇒ ghi lý do và chỉ giữ TC-WP54-03/04 + TC-WP54-02 | `dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --no-build --list-tests --filter "<f>"` (từng filter); ca cổng: `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| **TC-WP54-02** | Sau chạy thật: Σ `Passed` các shard ≥ 825, `Failed` = 0, số dòng `Passed!` = số shard, có dòng tổng `INTEGRATION SHARD: 3/3 shard, Passed <Σ>, Failed 0, Skipped <Σ>` | exit 0; Σ = 825 + số ca reflection mới | `pwsh -File tools/kiem-tat-ca.ps1` rồi `grep -c "Passed!" <log>/integration-*.log` và `grep "INTEGRATION SHARD" <log>/integration.log` |
| **TC-WP54-03** | Test bảo vệ: mọi lớp có `[Fact]/[Theory]` có `[Collection]` thuộc tập 6 tên (`postgres`, `loyalty-host`, `loyalty-http`, `chuanhoa`, `anhxa`, `wp53`) | xanh với cây thật | `dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --no-build --filter "FullyQualifiedName~.ShardBaoPhuTests."` |
| **TC-WP54-04** | Test bảo vệ: mỗi lớp được gán **đúng một** shard theo quy tắc collection→shard; hai lớp cùng tệp khác collection (`ShippingHubW212eDbTests.cs:74/:504`, `ShippingHubW212eHostTests.cs:116/:350`) rơi đúng shard theo **lớp**, không theo tệp | xanh | như TC-WP54-03 |
| **TC-WP54-05** | Test bảo vệ: collection lạ (chưa có trong quy tắc) ⇒ **đỏ** | xanh với cây thật; đỏ khi thêm lớp tạm (NC-3) | như TC-WP54-03 |
| **TC-WP54-06** | Một shard `exit ≠ 0` (ca đỏ thật hoặc log giả) ⇒ tổng đỏ, **các shard còn lại vẫn chạy xong** (log đủ) | cổng exit ≠ 0, có đủ `integration-<shard>.log` của mọi shard | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (ca gọi hàm gộp kết quả với log giả — **đề nghị W54-2a tách hàm thuần**, xem §6) |
| **TC-WP54-07** | Shard thiếu dòng `Passed!\|Failed!` (testhost chết) ⇒ đỏ | cổng exit ≠ 0, thông điệp nêu shard | như TC-WP54-06 |
| **TC-WP54-08** | Shard giả `Passed` nhưng shard khác `Failed` ⇒ không bị "cộng bù" thành xanh | đỏ | như TC-WP54-06 |
| **TC-WP54-09** | `ci-khang-dinh` cộng mọi dòng `Passed!` (3 dòng 230+190+405 ⇒ in 825, không in 230) | đếm = Σ | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (ca với `integration.log` giả) |
| **TC-WP54-10** | `ci-khang-dinh` đòi số dòng `Passed!` = số shard; thiếu một dòng ⇒ **đỏ** | exit ≠ 0 | như TC-WP54-09 |
| **TC-WP54-11** | Chốt tĩnh: lệnh `dotnet test` của integration trong `kiem-tat-ca.ps1` bước [4] chứa `--no-build` (mẫu như ca `Y12` cho bước 4a) | xanh; xoá cờ ⇒ đỏ | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| **TC-WP54-12** | `-SoShardSongSong 1` chạy tuần tự cùng ba filter, tổng = tổng song song | cùng Σ `Passed` | `pwsh -File tools/kiem-tat-ca.ps1 -SoShardSongSong 1` (đo, ghi bảng §4) |
| **TC-WP54-13** | Không nới hạn chờ: `git diff main...HEAD` không đổi `TimeSpan.FromMinutes(5)` (`Wp53MoiTruongTienTrinh.cs:140`), hạn chờ health, `timeout`, ngưỡng ảnh | diff rỗng ở các dòng đó | `git diff main...HEAD -- test/eCommerce.IntegrationTests apps/admin-web/e2e apps/admin-web/playwright.config.ts` rồi `grep -nE "FromMinutes|timeout|maxDiffPixel|threshold"` trên diff |
| **TC-WP54-14** (K1) | WP-90 chỉ có hàng `xong` loại `doc-gate`, `nguoi`, `code` ⇒ **không** trong danh sách | `Lay-DanhSachWpXong` không chứa 90 | `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` |
| **TC-WP54-15** (K2) | WP-91 có hàng `dong-wp` `xong` ⇒ trong danh sách | chứa 91 | như TC-WP54-14 |
| **TC-WP54-16** (K3) | Hàng `xong` thiếu `loai` (và biến thể `loai = ""`) ⇒ `Loi` ≠ rỗng, danh sách rỗng ⇒ PrGop `exit 1` | `Loi` nêu tệp + `id`; exit 1 | như TC-WP54-14 |
| **TC-WP54-17** (K4) | `loai = "Dong-WP"` ⇒ không nhận | danh sách không chứa | như TC-WP54-14 |
| **TC-WP54-18** (K6) | `dong-wp` nhưng `status = dang-lam` ⇒ không nhận | danh sách không chứa | như TC-WP54-14 |
| **TC-WP54-19** (K5) | Mọi tệp không còn `dong-wp` `xong` ⇒ danh sách rỗng ⇒ PrGop `exit 1` | exit 1 | như TC-WP54-14 |
| **TC-WP54-20** | Fixture mô phỏng trạng thái thật: các hàng `dong-wp` `xong` của WP 16, 17, 18, 22–26, 41–52 ⇒ danh sách **chứa đủ** bộ `D-407` | tập con đủ | như TC-WP54-14 |
| **TC-WP54-21** | `Y10` của `test-cong-kiem.ps1` (dựng tập từ `agents/state/*.json` **thật**): bộ `D-407` vẫn là tập con; số WP mới ghi lại; WP-29/30/32/33/34 không vào | `Y10(2)` xanh; số WP = số W54-2b tính lại | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (đọc dòng `Y10`) |
| **TC-WP54-22** | So ảnh 27 route ở ngưỡng 0 sau đổi font: `27/27`, `skipped = 0`, 0 tệp dưới thư mục ảnh chuẩn đổi | xanh nguyên văn trên CI Linux | `gh workflow run ci.yml --ref feat/gd3-wp54-ci-nhanh` rồi `gh run watch <id>`; `git diff --stat -- <thư mục ảnh chuẩn>` rỗng |
| **TC-WP54-23** | `pnpm build` không còn gọi mạng Google Fonts (container chặn mạng sau `pnpm install`; cách chặn chọn ở W54-2c) | exit 0, log không có `fonts.googleapis.com`/`fonts.gstatic.com` | trong `apps/admin-web`: `pnpm build` (sau khi chặn mạng); `grep -rn "next/font/google" apps/admin-web/app` ⇒ 0 dòng |
| **TC-WP54-24** | Cổng FE: lint/typecheck/test/build + `pnpm gen:api` không đổi `schema.d.ts`; tệp font có `sha256` ghi chú + `OFL.txt` cạnh tệp | tất cả exit 0 | `pnpm --prefix apps/admin-web lint` · `typecheck` · `test` · `build`; `pwsh -File tools/kiem-tat-ca.ps1` (bước 13) |
| **TC-WP54-25** | Chốt tĩnh bản vá `ci.yml` (W54-n, một commit riêng): chỉ thêm khối `actions/cache@v4` (pnpm, ms-playwright); các bước `pnpm install --frozen-lockfile` và `playwright install --with-deps chromium` còn nguyên | diff chỉ là khối cache | `git show <commit W54-n> -- .github/workflows/ci.yml` |
| **TC-WP54-26** | Tên job/check `cong-15-buoc` không đổi; không thêm `needs`; `TONG SO BUOC DAT` vẫn 27 | `grep -n "cong-15-buoc" .github/workflows/ci.yml` ⇒ giữ; log CI 27/27 | `git diff main...HEAD -- .github/workflows/ci.yml`; `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` |
| **TC-WP54-27** | Đo thời gian trên CI (§4) | trung vị ≤ 1620 s, max ≤ 1755 s, 27/27 | `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` ×≥ 3 run |
| **TC-WP54-28** | Số ca không giảm: unit ≥ 5198; integration Σ ≥ 825 + reflection; `-TuKiem` ≥ 49 + 6 | đếm đúng | `dotnet test test/eCommerce.Tests --no-build` · `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` (dòng `TU KIEM: n/n ca DAT`) |
| **TC-WP54-29** | Cổng đầy đủ: 27/27 bước, exit 0 | exit 0 | `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (CI Linux — G6; Windows đỏ tất yếu ở so ảnh) |
| **TC-WP54-30** | TC-23: mở artifact `e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2` của run `50323139350`, phân loại **timeout** hay **assertion**, ghi vào `docs/ops/` hoặc nợ; **không đổi ca** | ghi được phân loại | `gh run download 50323139350 -n e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2 -D <thư mục tạm ngoài repo>` |
| **TC-WP54-31** | [15]/[27] chỉ đo: có bảng thời gian từng ca/phân bổ; `git diff` không giảm ca `test-cong-kiem.ps1`, không đổi ngưỡng ảnh 0, không đổi ảnh chuẩn | số `It` không giảm | `git diff main...HEAD -- tools/test-cong-kiem.ps1` (chỉ có dòng thêm); đếm `It '` trước/sau |

## 3. Negative control (kế hoạch — CHƯA CHẠY)

Công cụ: `pwsh -File tools/agents/negative-control.ps1 -File <tệp> -Find <chuỗi> -Replace <chuỗi> -TestCommand "<lệnh>" -Testplan docs/tests/WP-54-testplan.md -Id NC-<n>`.
Script từ chối tệp chưa commit ⇒ mỗi đột biến chạy **sau khi lát tương ứng đã commit**. Chuỗi `-Find` ghi dạng mẫu; W54-2a/2b chốt **chuỗi chính xác** theo mã thật.

> ⚠ **Đỏ giả từ Git Bash:** chuỗi có `//` trong `-Replace` bị đổi thành `/` ⇒ lỗi biên dịch/parse, **đỏ vì sai lý do** (bài học `negative-control-gitbash-do-gia`).
> Luôn **mở log đỏ** (`artifacts/negative-control/*-do.log`) xác nhận thông điệp khẳng định đúng (không phải `ParserError`/`CS....`). Ưu tiên đột biến không chứa `//`, `\` hay dấu nháy lồng.
> ⚠ **So ảnh chỉ lấy được ở Linux:** NC-9 (font) chạy qua **CI dispatch** trên nhánh WP (G6), không đo ở Windows.
> ⚠ `test-cong-kiem.ps1 -ChiKiemMoc` ≈ 3 phút 25 giây mỗi lượt (không có tham số lọc ca) ⇒ mỗi NC ≈ 7 phút; gom đột biến thật cẩn thận. Sau mỗi NC: `git diff` xác nhận tệp về nguyên trạng (B4).

| NC | Ca bảo vệ | Tệp · đột biến (Find ⇒ Replace) | Lệnh test | Đỏ mong đợi (lý do đúng) | Xanh sau khôi phục |
|---|---|---|---|---|---|
| **NC-1** (a) | TC-WP54-01, 03, 04 | `tools/kiem-tat-ca.ps1` (bảng shard của bước [4]) · bỏ **một** lớp khỏi filter S2 (mẫu `FullyQualifiedName~.<LopX>.\|` ⇒ rỗng) **đồng thời** thêm lớp đó vào danh sách loại trừ của S1 ⇒ lớp rơi giữa hai shard | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (ca tổng-ca) và `dotnet test <csproj> --no-build --filter "FullyQualifiedName~.ShardBaoPhuTests."` | cổng tổng-ca báo `N0 ≠ N1+N2+N3` (hoặc Σ `Passed` < 825) | exit 0, N0 = ΣNi |
| **NC-2** (b) | TC-WP54-06, 08 | `tools/kiem-tat-ca.ps1` · khối gộp exit code: `if ($ma -ne 0) { $loi = $true }` ⇒ `if ($false) { … }` (nuốt exit ≠ 0). Cách chạy thật bổ sung: chèn `Assert.Fail("NC-2")` tạm vào **một lớp mỗi shard** (làm lần lượt 3 lần, `negative-control.ps1` áp/khôi phục) | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` / `pwsh -File tools/kiem-tat-ca.ps1` | cổng **ĐỎ** dù shard khác xanh; log nêu shard lỗi; các shard còn lại vẫn có log đủ | cổng xanh |
| **NC-3** (c) | TC-WP54-05 | thêm vào `test/eCommerce.IntegrationTests/` một lớp tạm `[Collection("khong-co-trong-quy-tac")]` có một `[Fact]` (tệp tạm, commit nháp để script chấp nhận) — hoặc đổi `[Collection("wp53")]` của một lớp thật sang tên lạ | `dotnet test <csproj> --no-build --filter "FullyQualifiedName~.ShardBaoPhuTests."` (build lại: **không** `--no-build` ở lần đỏ vì có mã mới) | test reflection **ĐỎ** nêu tên lớp + collection lạ | xanh sau xoá lớp tạm; `git status` sạch |
| **NC-4** (d) | TC-WP54-09, 10 | `tools/ci-khang-dinh.ps1` · khối đếm integration: phiên bản cộng mọi dòng ⇒ quay về `Lay-SoDem … 'Passed!…'` chỉ lấy **dòng đầu** (đúng hành vi cũ dòng 291) | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | ca với `integration.log` giả 3 dòng `Passed!` báo `mong doi 825 nhung do duoc <số của shard đầu>` | xanh |
| **NC-5** (e1) | TC-WP54-14 (K1) | `tools/probe-cong-tai-lieu.ps1` · xoá/vô hiệu điều kiện lọc `loai` (mẫu `[string]$hang.loai -cne 'dong-wp'` ⇒ `$false`) | `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` | `[DO ]` ở K1 (WP-90 lọt vào danh sách) | `TU KIEM: n/n ca DAT`, exit 0 |
| **NC-6** (e2) | TC-WP54-16 (K3) | cùng tệp · xoá nhánh fail-closed "thiếu `loai`" (mẫu `-not $hang.PSObject.Properties['loai']` ⇒ `$false`) | như NC-5 | `[DO ]` ở K3 (`Loi` rỗng, danh sách khác rỗng) | xanh |
| **NC-7** (e3) | TC-WP54-17 (K4), 18 (K6), 19 (K5) | cùng tệp · `-cne` ⇒ `-ne` (so không phân biệt hoa thường) ⇒ K4 đỏ; bỏ điều kiện `status -ne 'xong'` ⇒ K6 đỏ; làm danh sách rỗng không trả `exit 1` ⇒ K5 đỏ (ba đột biến riêng, ba dòng bằng chứng) | như NC-5 | mỗi đột biến làm **đúng** ca tương ứng đỏ | xanh |
| **NC-8** (e4) | TC-WP54-15 (K2), 20, 21 | cùng tệp · lọc ngược: `-cne 'dong-wp'` ⇒ `-ceq 'dong-wp'` (loại đúng hàng cần nhận) ⇒ K2 đỏ + ca bộ `D-407` đỏ + `Y10(2)` đỏ | `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` và `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | K2/TC-WP54-20 đỏ; `Y10(2)` báo `WP cu (D-422 ②) KHONG con trong tap tu state` | xanh |
| **NC-9** (f) | TC-WP54-22 | `apps/admin-web/app/layout.tsx` (hoặc khai báo `next/font/local`) · bỏ khai báo subset `vietnamese` (tệp woff2 vietnamese khỏi `src`) ⇒ ký tự có dấu rơi về font dự phòng | `gh workflow run ci.yml --ref <nhánh đột biến>` (ảnh 27 route, ngưỡng 0, **Linux**) | so ảnh **ĐỎ** ở các route có chữ Việt, `skipped = 0`; mở diff ảnh xác nhận lệch glyph (không phải lỗi build) | dispatch lại trên nhánh khôi phục ⇒ 27/27 xanh |
| **NC-10** | TC-WP54-11 | `tools/kiem-tat-ca.ps1` dòng 246 vùng · xoá `--no-build` khỏi lệnh integration ⇒ ca chốt tĩnh đỏ | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | ca chốt tĩnh đỏ | xanh |
| **NC-11** | TC-WP54-04 | `test/eCommerce.IntegrationTests/ShardBaoPhuTests.cs` · đổi quy tắc gán một collection sang shard khác nhưng giữ nguyên filter ở `kiem-tat-ca.ps1` ⇒ lớp bị gán hai/không shard | như NC-3 | test gán-đúng-một-shard **ĐỎ** | xanh |

Điều kiện chấp nhận mỗi NC: đỏ **đúng lý do** (đã mở log) → khôi phục → xanh → `git diff -- <tệp>` rỗng → ghi dòng bằng chứng vào §6.

## 4. Đo-trước bắt buộc (W54-2a bước 0) và đo thời gian trên CI

### 4.1 Đo trước khi áp shard (`ops`, W54-2a)

Mục đích: quyết định áp shard hay không [arch §1.6]. Ngưỡng: **lợi thực cục bộ ≥ 200 s** **và** **5 lần liên tiếp xanh** (0 ca chạm > 80 % hạn chờ của nó) — đề xuất AQ4, chờ `D-xx`.

1. **Thời gian ca theo collection (trx):**
   `dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --no-build --nologo --logger "trx;LogFileName=integ.trx" --results-directory <thư mục ngoài repo>`;
   parse `integ.trx` lấy `duration` theo `className`, cộng theo collection (quy tắc collection→lớp từ `[Collection]`).
2. **Thời gian tường từng shard** (gồm dựng container + DbMigrator + Host, **không** nằm trong `duration` ca): chạy riêng từng filter, tuần tự, **2 lần** ⇒ T₁, T₂, T₃.
3. **Song song 3 shard 3 lần** ⇒ T_par (trung vị). **Lợi thực = T_tuần-tự-hiện-nay − T_par** (cùng máy, cùng phiên; mốc tuần tự hiện nay ≈ 801 s theo [ops §2], đo lại cục bộ).
4. Ghi `nproc` + `free -g` + `docker ps -a` cuối bước (Ryuk/container mồ côi). Dưới ngưỡng ⇒ cân lại một lần; vẫn dưới ⇒ **không áp**, để `-SoShardSongSong 1`, ghi số vào `docs/ops/`.
5. Cú pháp filter chưa xác nhận (🔶 [arch §1.2]): bước 0 chạy `dotnet test <csproj> --no-build --list-tests --filter "FullyQualifiedName~.PostgreSqlSchemaTests."` trước khi đo.

Bảng ghi (điền ở W54-2a — **CHƯA ĐO**):

| Collection / shard | Số ca (list-tests) | Σ duration ca (trx, s) | Thời gian tường chạy riêng T (s, lần 1 / lần 2) | Ghi chú |
|---|---:|---:|---|---|
| `postgres` (S1) | — | — | — | — |
| `loyalty-host` (S2) | — | — | — | — |
| `loyalty-http` + `chuanhoa` + `anhxa` + `wp53` (S3) | — | — | — | — |
| Tuần tự hiện nay (một lệnh) | 825 (nguồn ops §2) | — | — | mốc |
| Song song 3 shard, 3 lần (T_par) | — | — | — | lợi thực = mốc − T_par |
| 5 lần liên tiếp xanh | — | — | lần 1…5: — | tiêu chí ổn định |

Đo thêm (chỉ đo, [arch §2]): bảng thời gian từng ca của `test-cong-kiem.ps1` ([15]) và phân bổ khởi động Host/Next vs 27 route ([27]); ghi `workers` hiện dùng.

### 4.2 Đo trên CI (R-WP54-15 — không tự động kiểm được)

- Sau `W54-n`: **≥ 3 run CI xanh** (ưu tiên `schedule` + 1 PR, cùng loại sự kiện như bảng trước).
- Lệnh: `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` ⇒ `completed_at − started_at` của job `cong-15-buoc`; kèm bảng 27 bước từ `gate.log`
  (`gh api repos/{owner}/{repo}/actions/jobs/<id>/logs --allow-escape-sequences`) để quy phần giảm về đúng bước.
- Báo **trung vị và max**. Đạt: trung vị ≤ 1620 s **và** max ≤ 1755 s, 27/27, số ca không giảm. 1620–1782 s ⇒ AQ2 (tách job); > 1782 s ⇒ ghi nguyên nhân (`nproc`/RAM).
- Trước: 2068 s (3 run 50537215517 / 50391479749 / 50316288075). **CHƯA ĐO sau.**

## 5. Yêu cầu không tự động kiểm được

| Yêu cầu | Vì sao | Cách có bằng chứng |
|---|---|---|
| R-WP54-15 (thời gian ≤ 1620 s) | phụ thuộc runner thật, nhiễu mạng/Docker | ≥ 3 run CI xanh sau `W54-n`, `gh api .../jobs`, trung vị + max (§4.2) |
| R-WP54-02/03 trên runner thật | `nproc` runner chưa biết (4 hay 2 vCPU) | ghi `nproc` + `free -g` từ log CI trước khi chọn N; 5 lần xanh cục bộ + ≥ 3 run CI |
| R-WP54-13 (0 đổi ảnh) | so ảnh chỉ đúng ở Linux | CI dispatch trên nhánh WP (G6): 27/27, `skipped = 0`, `git diff --stat` thư mục ảnh chuẩn rỗng |
| R-WP54-17 (TC-23) | cần artifact CI | TC-WP54-30: tải artifact, phân loại, ghi nợ |
| R-WP54-14 (bản vá `ci.yml`) | người áp, vai không sửa `.github/**` | TC-WP54-25/26 chốt tĩnh `git show` commit `W54-n` |

## 6. Quy tắc áp dụng cho W54-2 … W54-5

- **Số ca chỉ tăng.** Mốc kỳ vọng hiện tại (nguồn **[ops §2]**, log run 50537215517): unit **5198**, integration **825**, so ảnh 27/27 (+ 92 ca Playwright visual), E2E 8/8, 27 bước.
  Sau shard: Σ integration = **825 + số ca reflection mới** (ghi số cụ thể ở W54-2b). `-TuKiem` hiện ≥ 49 ⇒ sau W54-2b ≥ **55** (49 + 6 ca K1–K6) — nếu các ca K1–K6 gộp ít hơn 6 `Ca` phải ghi lý do.
  `test-cong-kiem.ps1`: số `It` không giảm; `-ChiKiemMoc` hiện còn 2 HỎNG nợ cũ (`B2`, `Y1`, theo `docs/tests/W52-y9-testplan.md` §3) — **không** tính là lỗi mới nhưng cũng không được thêm HỎNG.
- **Không nới:** không tăng hạn chờ, không skip/xoá ca, không hạ ngưỡng ảnh 0, không cập nhật ảnh chuẩn, không `continue-on-error`, không retry bao `pnpm build` hoặc lệnh test.
- **Đề nghị với W54-2a (để test được không cần Docker):** tách phần **gộp kết quả shard** (đọc exit code + dòng `Passed!|Failed!`, cộng, so số shard) và phần **sinh/đếm filter** thành hàm thuần trong `tools/kiem-tat-ca.ps1` hoặc tệp `tools/` riêng, để `test-cong-kiem.ps1` gọi bằng log giả
  (khuôn của `Giai-CheDo`, hàm thuần trong probe). Nếu không tách được, TC-WP54-06…10 chỉ chứng minh bằng chạy thật + NC-2 (chèn `Assert.Fail`) — ghi rõ lý do vào §7.
- **Gọi vai lần lượt** khi cùng cây làm việc (bài học hook báo ghi ngoài vùng giả). `W54-2b` chạy **sau** `W54-2a` nếu test bảo vệ đọc quy tắc shard của 2a.
- **Vùng ghi QA:** `tools/probe-*.ps1`, `test/**`, `docs/tests/**`. `tools/kiem-tat-ca.ps1`, `tools/ci-khang-dinh.ps1`, `tools/test-cong-kiem.ps1` là vùng `ops` (W54-2a) — chỉ đột biến tạm qua `negative-control.ps1`, khôi phục ngay.
- **TC-23:** việc cần làm (TC-WP54-30): mở artifact `e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2` của run `50323139350` (trace + thân lỗi), phân loại timeout/assertion, ghi nợ;
  **không** đổi ca, **không** tăng hạn chờ. [`ops §3`] đã ghi: ca chạy 2,0 phút ≈ hạn chờ; nguyên nhân **chưa xác nhận**; không có dòng `next/font` ở run này.
- **G6:** `kiem-tat-ca.ps1 -DayDu` đủ chỉ lấy được trên Linux (CI dispatch trên nhánh WP); Windows đỏ tất yếu ở so ảnh (bài học `dong-wp-g6-chi-linux`).

## 7. Bằng chứng negative control

> **CHƯA CHẠY — đây là kế hoạch (phiên N277, `W54-1`).** Để trống có tiêu đề cho W54-2a/2b/2c/4 điền bằng `negative-control.ps1` (đỏ → khôi phục → xanh, exit code + đường dẫn log).

| Id | Tệp | Đột biến | Đỏ (exit) | Xanh (exit) | Log đỏ / xanh | `git diff` sau khôi phục |
|---|---|---|---|---|---|---|
| NC-1 | — | — | — | — | — | — |
| NC-2 | — | — | — | — | — | — |
| NC-3 | — | — | — | — | — | — |
| NC-4 | — | — | — | — | — | — |
| NC-5 | — | — | — | — | — | — |
| NC-6 | — | — | — | — | — | — |
| NC-7 | — | — | — | — | — | — |
| NC-8 | — | — | — | — | — | — |
| NC-9 | — | — | — | — | — | — |
| NC-10 | — | — | — | — | — | — |
| NC-11 | — | — | — | — | — | — |

## 8. Số đo trước / sau

| Chỉ số | Trước (nguồn) | Sau |
|---|---|---|
| Unit (`dotnet test test/eCommerce.Tests`) | 5198 ([ops §2]) | CHƯA ĐO |
| Integration | 825 ([ops §2]) | CHƯA ĐO |
| `-TuKiem` | ≥ 49 (chú thích `tools/probe-cong-tai-lieu.ps1:66`) | CHƯA ĐO (≥ 55) |
| `cong-15-buoc` | TB 2068 s ([ops §1]) | CHƯA ĐO (đích ≤ 1620 s) |
| So ảnh / E2E / bước | 27/27 · 8/8 · 27 | CHƯA ĐO |

## 9. Cổng tài liệu

`pwsh -File tools/kiem-link-tai-lieu.ps1` · `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/WP-54-testplan.md -Srs docs/tests/WP-54-testplan.md` — kết quả ghi bên dưới khi chạy.

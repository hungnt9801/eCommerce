# Testplan `WP-54` — kiểm hạ tầng CI `cong-15-buoc` (21/12/2026)

> **Hàng `W54-1` (WP-54, chuỗi `gd3-3`, phiên `N277`, nhánh `feat/gd3-wp54-ci-nhanh`, vai `qa`)** — giai đoạn **LẬP KẾ HOẠCH KIỂM**.
> Chưa viết/sửa test, `tools/**`, `.github/**`, code sản phẩm. Mọi ô "Bằng chứng" và "Số đo" bên dưới là **kế hoạch — CHƯA CHẠY**;
> W54-2a/2b/2c/4 điền bằng exit code + output thật.
>
> **Cập nhật `N280` (`W54-2b`, vai `qa`):** đã viết và chạy phần `2b` (probe `K1`–`K6`, `ShardBaoPhuTests`, hai ca font của `D-593`, quét hạn chờ §4.3).
> Số đo ở §8. **Negative control:** 12 đột biến đỏ → khôi phục xanh (§7). `Y10` đã được `ops` sửa (§6.1).
>
> **Cập nhật `N281` (`W54-4`, vai `qa`):** chạy thêm `NC-2`, `NC-4`, `NC-4b`, `NC-9`, `NC-10`, `NC-14a`–`c`; bằng chứng theo từng `BR-` và nợ còn lại ở §10.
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
- **R-WP54-02** (= **BR-02**) — Mỗi lớp test integration thuộc **đúng một** shard theo `D-592` (1): `loyalty-host` → `G2`, `wp53` → `G3`, mọi thứ khác → `G1` (phần bù, lớp mới
  luôn chạy ở `G1`); collection lạ chưa có trong quy tắc ⇒ test bảo vệ **đỏ** [arch §1.3 #1, #2]. Lớp không `[Collection]` chỉ được qua bằng **danh sách miễn đích danh**
  (`Wp53LaMoiTruongPhatTrienTests`, `ShardBaoPhuTests`: hàm thuần, không Docker; gắn `wp53` sẽ kéo container và dồn vào shard găng `G3`).
  collection lạ chưa có trong quy tắc ⇒ test bảo vệ **đỏ** [arch §1.3 #1, #2].
- **R-WP54-03** (= **BR-03**) — Fail-closed khi gộp: bất kỳ shard `exit ≠ 0` ⇒ cổng đỏ; shard thiếu dòng `Passed!|Failed!` (testhost chết) ⇒ đỏ; chờ **mọi** shard xong [arch §1.4].
- **R-WP54-04** (= **BR-04**) — `ci-khang-dinh.ps1` **cộng mọi dòng `Passed!`** và đòi số dòng = số shard; không in số của shard đầu như tổng [arch §1.4; hiện `tools/ci-khang-dinh.ps1:291`].
- **R-WP54-05** (= **BR-05**) — Bước [4] có `--no-build` (điều kiện của shard) [arch §2; hiện `tools/kiem-tat-ca.ps1:246`].
- **R-WP54-06** (= **BR-06**) — Đường lùi `-SoShardSongSong 1` chạy **tuần tự cùng ba filter**, kết quả tổng như song song [arch §1.4].
- **R-WP54-07** (= **BR-07**) — Không nới hạn chờ (DbMigrator `TimeSpan.FromMinutes(5)`, hạn chờ health Host, hạn chờ ca), không bỏ/skip ca, không hạ ngưỡng ảnh 0 [arch §1.4, §2; `D-561` ④].
- **R-WP54-08** (= **BR-08**) — Probe PR gộp chỉ nhận hàng `status = xong` **và** `loai = dong-wp`: `doc-gate`/`code`/`nguoi`/`ui`/… không vào [`D-496` ③; arch §6.2 bước 2].
- **R-WP54-09** (= **BR-09**) — Hàng `xong` **thiếu `loai` hoặc `loai` rỗng** ⇒ `Loi` ≠ rỗng (fail-closed), danh sách rỗng ⇒ PrGop `exit 1` [arch §6.2 bước 1; AQ1].
- **R-WP54-10** (= **BR-10**) — So `loai` **phân biệt hoa thường** (`Dong-WP` không nhận); `dong-wp` nhưng `status ≠ xong` không nhận [arch §6.3 K4, K6].
  `D-595`: hàng `xong` có `loai` **ngoài tập 9 giá trị hợp lệ** (`chuan-bi-uy-quyen`, `code`, `doc-gate`, `dong-wp`, `duyet-dec`, `nguoi`, `thao-luan`, `tong-hop`, `ui`; so nguyên văn,
  không `Trim`) ⇒ `Loi` nêu tệp + `id` + giá trị, danh sách rỗng, PrGop `exit 1`; hàng chưa `xong` không xét.
- **R-WP54-11** (= **BR-11**) — Không còn hàng `dong-wp` `xong` nào ⇒ danh sách rỗng ⇒ PrGop `exit 1` (đỏ, không xanh nhầm) [arch §6.3 K5].
- **R-WP54-12** (= **BR-12**) — Bộ so sánh `D-407`/`D-422` ② (WP 16, 17, 18, 22–26, 41–52) **vẫn nằm** trong danh sách thật dựng từ `agents/state/phien-*.json`.
  Danh sách tính lại ở `N280` (21/12/2026) theo `D-496` ③ / `D-591` (1): **26 WP = 16–26, 28, 31, 41–53**. So với cách lọc cũ (32 WP) bớt **29, 30, 32, 33, 34, 54** vì các WP này
  mới có hàng `code`/`doc-gate`… `xong`, chưa có hàng `dong-wp` `xong`. **WP-28 có mặt** do hàng `T-5` (`loai = dong-wp`, đóng nhánh tài liệu — `D-561` ③, `D-591` (5)) ⇒
  PR gộp `tich-hop/gd3-3` → `main` **đỏ cứng** (25/26 `DAT`, `WP-28` `DO`) tới khi người + kế toán ký; không lọc, không sửa lịch sử trạng thái.
- **R-WP54-13** (= **BR-13**) — Inter tự host bằng **`@font-face` thủ công** (`apps/admin-web/app/fonts/inter.css`, 7 woff2 byte-giống tệp Google, thay `next/font/local` theo `D-593`):
  so ảnh theo **hai lớp** (`D-594`): **(a1)** đối chứng chênh lệch ngưỡng 0 một lần trong container Linux (tham chiếu `next/font/google` + A/A; route đạt khi A/B = 0 px, hoặc mọi pixel A/B nằm trong nhiễu A/A qua ≥ 3 lượt mỗi bên); **(a2)** hồi quy CI Linux 27/27 ở cấu hình repo `0.001`, `skipped = 0`, 0 tệp ảnh chuẩn/config so ảnh đổi; không còn tham chiếu `next/font/google`/`fonts.googleapis`/`fonts.gstatic`; build không gọi mạng Google;
  trọng số chữ chỉ 300/400/500/600/700 hoặc `normal`/`bold`/`bolder`/`lighter` (`D-593` (c)); preload đúng hai tệp `latin` + `vietnamese`
  (`as=font`, `woff2`, `crossOrigin`; `D-593` (2)).
- **R-WP54-14** (= **BR-14**) — Cache `pnpm store` + `~/.cache/ms-playwright` chỉ là **bản vá cho người** (`ci.yml` không do vai sửa); `pnpm install --frozen-lockfile` và `playwright install --with-deps` **vẫn chạy**;
  bản vá không đổi tên check `cong-15-buoc`, không đổi số bước (27) [arch §2, §3].
- **R-WP54-15** (= **BR-15**) — Mục tiêu thời gian: trung vị `cong-15-buoc` ≤ **1620 s** và max ≤ 1755 s trên ≥ 3 run CI xanh sau `W54-n` (trước: TB 2068 s) [arch §8]. **Không tự động kiểm được** (§4).
- **R-WP54-16** (= **BR-16**) — Số ca **chỉ tăng**: unit ≥ 5198, integration ≥ 825 (+ ca reflection mới), so ảnh 27/27, E2E 8/8, 27/27 bước cổng; `-TuKiem` ≥ 61 (49 + 12); không giảm `test-cong-kiem.ps1` [`CLAUDE.md` §3].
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
| R-WP54-13 | TC-WP54-22, 23, 24, 32, 33, 34 | font (2c, ca máy ở 2b) | so ảnh visual (CI Linux) + build chặn mạng + Vitest | 5 |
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
| **TC-WP54-17** (K4, `D-595`) | `loai` ngoài tập hợp lệ: `Dong-WP` (`CA32`), `dong_wp` (`CA36`), `"dong-wp "` (`CA37`); chặn tập quá hẹp: đủ 9 giá trị hợp lệ (`CA38`) và `agents/state` thật (`CA39`) | `Dong-WP`/`dong_wp`/`"dong-wp "`: `Loi` nêu `id` + giá trị, không nhận, PrGop `exit 1`; `CA38`, `CA39`: `Loi = ''` (`CA39` thêm danh sách khác rỗng) | như TC-WP54-14 |
| **TC-WP54-18** (K6) | `dong-wp` nhưng `status = dang-lam` ⇒ không nhận | danh sách không chứa | như TC-WP54-14 |
| **TC-WP54-19** (K5) | Mọi tệp không còn `dong-wp` `xong` ⇒ danh sách rỗng ⇒ PrGop `exit 1` | exit 1 | như TC-WP54-14 |
| **TC-WP54-20** | Fixture: hàng `dong-wp` `xong` của WP 16, 17, 18, 22–26, 41–52 + hàng `code` của WP 29, 30 ⇒ danh sách **đúng bằng** bộ `D-407` (ca `CA35`) | đủ, không thừa | như TC-WP54-14 |
| **TC-WP54-21** | `Y10` của `test-cong-kiem.ps1` (dựng tập từ `agents/state/*.json` **thật**): bộ `D-407` vẫn là tập con; số WP mới ghi lại; WP-29/30/32/33/34 không vào | `Y10(2)` xanh; số WP = số W54-2b tính lại | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (đọc dòng `Y10`) |
| **TC-WP54-22** | So ảnh 27 route sau đổi font, **hai lớp** (`D-594`): **(a1)** 0 pixel do font ở ngưỡng 0; **(a2)** hồi quy ở cấu hình repo `0.001` | (a1) 27/27 route: A/B = 0 px **hoặc** pixel A/B ⊆ hợp bbox nhiễu A/A (≥ 3 lượt A/A + ≥ 3 A/B xen kẽ, `D-507` (4) Loại 2). (a2) bước [27] 27/27, `skipped = 0`, `git diff --stat` ảnh chuẩn + `playwright.visual.config.ts` rỗng | (a1) container `ecommerce-sinh-anh-linux:u52`, ngưỡng 0 chỉ sửa trong bản sao, `--retries=0`, DB khôi phục từ template trước mỗi lượt (§10.2.1). (a2) `gh workflow run ci.yml --ref feat/gd3-wp54-ci-nhanh`, `gh run watch <id>`, `git diff --stat c12306ee..HEAD -- apps/admin-web/e2e/visual/__screenshots__ apps/admin-web/e2e/visual/playwright.visual.config.ts` |
| **TC-WP54-23** | `pnpm build` không còn gọi mạng Google Fonts (container chặn mạng sau `pnpm install`; cách chặn chọn ở W54-2c) | exit 0, log không có `fonts.googleapis.com`/`fonts.gstatic.com` | trong `apps/admin-web`: `pnpm build` (sau khi chặn mạng); 0 tham chiếu trong **mã** (TC-WP54-32; `grep` thô vẫn thấy 1 chú thích ở `inter.css` và vài dòng trong `fonts/README.md`, có chủ đích) |
| **TC-WP54-24** | Cổng FE: lint/typecheck/test/build + `pnpm gen:api` không đổi `schema.d.ts`; tệp font có `sha256` ghi chú + `OFL.txt` cạnh tệp | tất cả exit 0 | `pnpm --prefix apps/admin-web lint` · `typecheck` · `test` · `build`; `pwsh -File tools/kiem-tat-ca.ps1` (bước 13) |
| **TC-WP54-25** | Chốt tĩnh bản vá `ci.yml` (W54-n, một commit riêng): chỉ thêm khối `actions/cache@v4` (pnpm, ms-playwright); các bước `pnpm install --frozen-lockfile` và `playwright install --with-deps chromium` còn nguyên | diff chỉ là khối cache | `git show <commit W54-n> -- .github/workflows/ci.yml` |
| **TC-WP54-26** | Tên job/check `cong-15-buoc` không đổi; không thêm `needs`; `TONG SO BUOC DAT` vẫn 27 | `grep -n "cong-15-buoc" .github/workflows/ci.yml` ⇒ giữ; log CI 27/27 | `git diff main...HEAD -- .github/workflows/ci.yml`; `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` |
| **TC-WP54-27** | Đo thời gian trên CI (§4) | trung vị ≤ 1620 s, max ≤ 1755 s, 27/27 | `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` ×≥ 3 run |
| **TC-WP54-28** | Số ca không giảm: unit ≥ 5198; integration Σ ≥ 825 + reflection; `-TuKiem` ≥ 49 + 6 | đếm đúng | `dotnet test test/eCommerce.Tests --no-build` · `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` (dòng `TU KIEM: n/n ca DAT`) |
| **TC-WP54-29** | Cổng đầy đủ: 27/27 bước, exit 0 | exit 0 | `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (CI Linux — G6; Windows đỏ tất yếu ở so ảnh) |
| **TC-WP54-30** | TC-23: mở artifact `e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2` của run `50323139350`, phân loại **timeout** hay **assertion**, ghi vào `docs/ops/` hoặc nợ; **không đổi ca** | ghi được phân loại | `gh run download 50323139350 -n e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2 -D <thư mục tạm ngoài repo>` |
| **TC-WP54-31** | [15]/[27] chỉ đo: có bảng thời gian từng ca/phân bổ; `git diff` không giảm ca `test-cong-kiem.ps1`, không đổi ngưỡng ảnh 0, không đổi ảnh chuẩn | số `It` không giảm | `git diff main...HEAD -- tools/test-cong-kiem.ps1` (chỉ có dòng thêm); đếm `It '` trước/sau |
| **TC-WP54-32** | Không còn tham chiếu `next/font/google`, `fonts.googleapis`, `fonts.gstatic` trong nguồn `apps/admin-web` (`app`, `components`, `lib`, `i18n`, `types`, `middleware.ts`, `next.config.ts`) + `packages/ui/src`, và trong `.next/static` + `.next/server` nếu đã có; chú thích không tính (kèm ca chứng minh bộ dò bắt được) | 0 tệp vi phạm | `pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts` (nằm trong `pnpm test` = bước Vitest của cổng) |
| **TC-WP54-33** | Quét tĩnh `font-weight` / `fontWeight` / `--fw-*` / `--font-weight-*` / `font:` / lớp Tailwind `font-*`: chỉ 300–700 chẵn trăm hoặc `normal`/`bold`/`bolder`/`lighter`; `@font-face` `300 700` là dải hợp lệ; nhận thêm `inherit`/`initial`/`unset`/`revert` (không đưa giá trị mới; `DataTable.css`, `Accordion.css` đang dùng `inherit`); giá trị không đọc được tĩnh ⇒ đỏ. Kèm 12 ca đỏ + 4 ca xanh tổng hợp | 0 vi phạm, > 100 khai báo được quét | như TC-WP54-32 |
| **TC-WP54-34** | Preload (`D-593` (2)): `preloadInter()` gọi `preload` đúng hai tệp `inter-latin.woff2`, `inter-vietnamese.woff2` có trong `inter.css`, tuỳ chọn `as=font`/`font/woff2`/`anonymous`; `RootLayout` gọi `preloadInter()` | 2 ca xanh | như TC-WP54-32 |

## 3. Negative control (kết quả ở §7)

Công cụ: `pwsh -File tools/agents/negative-control.ps1 -File <tệp> -Find <chuỗi> -Replace <chuỗi> -TestCommand "<lệnh>" -Testplan docs/tests/WP-54-testplan.md -Id NC-<n>`.
Script từ chối tệp chưa commit ⇒ mỗi đột biến chạy **sau khi lát tương ứng đã commit**. Chuỗi `-Find` ghi dạng mẫu; W54-2a/2b chốt **chuỗi chính xác** theo mã thật.

> ⚠ **Đỏ giả từ Git Bash:** chuỗi có `//` trong `-Replace` bị đổi thành `/` ⇒ lỗi biên dịch/parse, **đỏ vì sai lý do** (bài học `negative-control-gitbash-do-gia`).
> Luôn **mở log đỏ** (`artifacts/negative-control/*-do.log`) xác nhận thông điệp khẳng định đúng (không phải `ParserError`/`CS....`). Ưu tiên đột biến không chứa `//`, `\` hay dấu nháy lồng.
> ⚠ **So ảnh chỉ lấy được ở Linux:** NC-9 (font) chạy qua **CI dispatch** trên nhánh WP (G6), không đo ở Windows.
> ⚠ `test-cong-kiem.ps1 -ChiKiemMoc` ≈ 3 phút 25 giây mỗi lượt (không có tham số lọc ca) ⇒ mỗi NC ≈ 7 phút; gom đột biến thật cẩn thận. Sau mỗi NC: `git diff` xác nhận tệp về nguyên trạng (B4).

| NC | Ca bảo vệ | Tệp · đột biến (Find ⇒ Replace) | Lệnh test | Đỏ mong đợi (lý do đúng) | Xanh sau khôi phục |
|---|---|---|---|---|---|
| **NC-1** (a) | TC-WP54-04 | `tools/shard-integration.ps1` · `$bangG2 = ($g2 \| ForEach-Object` ⇒ `$bangG2 = ($g2 \| Select-Object -Skip 1 \| ForEach-Object` (một lớp `loyalty-host` rơi giữa hai shard) | `dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --nologo --no-build --filter FullyQualifiedName~.ShardBaoPhuTests.` | `TC_WP54_04_moi_ca_…` đỏ, liệt kê ca có bộ lọc `[]` | exit 0 |
| **NC-2** (b) | TC-WP54-06, 08 | `tools/kiem-tat-ca.ps1` · khối gộp exit code: `if ($ma -ne 0) { $loi = $true }` ⇒ `if ($false) { … }` (nuốt exit ≠ 0). Cách chạy thật bổ sung: chèn `Assert.Fail("NC-2")` tạm vào **một lớp mỗi shard** (làm lần lượt 3 lần, `negative-control.ps1` áp/khôi phục) | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` / `pwsh -File tools/kiem-tat-ca.ps1` | cổng **ĐỎ** dù shard khác xanh; log nêu shard lỗi; các shard còn lại vẫn có log đủ | cổng xanh |
| **NC-3** (c) | TC-WP54-03, 05 | `test/eCommerce.IntegrationTests/D439HostLoggerProviderTests.cs` · `[Collection("wp53")]` ⇒ `[Collection("khong-co-trong-quy-tac")]` | `dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --nologo --filter FullyQualifiedName~.ShardBaoPhuTests.` (**không** `--no-build`) | `TC_WP54_03_…` đỏ nêu `D439HostLoggerProviderTests` + collection lạ | xanh |
| **NC-4** (d) | TC-WP54-09, 10 | `tools/ci-khang-dinh.ps1` · khối đếm integration: phiên bản cộng mọi dòng ⇒ quay về `Lay-SoDem … 'Passed!…'` chỉ lấy **dòng đầu** (đúng hành vi cũ dòng 291) | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | ca với `integration.log` giả 3 dòng `Passed!` báo `mong doi 825 nhung do duoc <số của shard đầu>` | xanh |
| **NC-5** (e1) | TC-WP54-14 (K1) | `tools/probe-cong-tai-lieu.ps1` · `if ($loai -cne 'dong-wp') { continue }` ⇒ `if ($false) { continue }` | `pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem` | `[DO ]` ở `CA28 (K1)` | `TU KIEM: 61/61`, exit 0 |
| **NC-6** (e2) | TC-WP54-16 (K3) | cùng tệp · `[string]::IsNullOrWhiteSpace($loai)` ⇒ `$false` | như NC-5 | `[DO ]` ở `CA30`, `CA31 (K3)` | xanh |
| **NC-7** (e3) | TC-WP54-17 (K4), 18 (K6), 19 (K5) | cùng tệp, ba đột biến riêng: **7a** `$loai -cne 'dong-wp'` ⇒ `$loai -ne 'dong-wp'` (bằng chứng `N280`, trước `D-595`; sau `D-595` là đột biến tương đương — mọi giá trị tới dòng này đã thuộc tập chữ thường — nên phân biệt hoa thường nay do `NC-17` canh); **7b** `if ([string]$hang.status -ne 'xong') { continue }` ⇒ `if ($false) { continue }`; **7c** `if ($ds.So -eq 0) {` ⇒ `if ($false) {` | như NC-5 | 7a: `CA32 (K4)`; 7b: `CA34 (K6)`; 7c: `CA33 (K5)` đỏ | xanh |
| **NC-8** (e4) | TC-WP54-15 (K2), 20 | cùng tệp · `$loai -cne 'dong-wp'` ⇒ `$loai -ceq 'dong-wp'` | như NC-5 | `CA29 (K2)`, `CA35` đỏ | xanh |
| **NC-15** (`D-595`) | TC-WP54-17 (K4) | `tools/probe-cong-tai-lieu.ps1` · `$loai -cnotin $loaiHopLe` ⇒ `$false` | như NC-5 | `CA32`, `CA36`, `CA37` đỏ | xanh |
| **NC-16** (`D-595`) | TC-WP54-17 (`CA38`, `CA39`) | cùng tệp · `'tong-hop', 'ui')` ⇒ `'tong-hop')` (bỏ `ui` khỏi hằng) | như NC-5 | `CA39` (state thật) và `CA38` đỏ | xanh |
| **NC-17** (`D-595`) | TC-WP54-17 (K4) | cùng tệp · `$loai -cnotin $loaiHopLe` ⇒ `$loai -notin $loaiHopLe` (mất phân biệt hoa thường) | như NC-5 | `CA32` đỏ | xanh |
| **NC-9** (f) | TC-WP54-22 | `apps/admin-web/app/fonts/inter.css` · **bỏ mặt `vietnamese`** (`D-593`): `url("./inter-vietnamese.woff2")` ⇒ `url("./inter-latin.woff2")` ⇒ ký tự riêng tiếng Việt rơi về font dự phòng | `N281`: container Linux trên máy dev (không tạo nhánh tạm) — so 27 route ở ngưỡng 0 với ảnh tham chiếu dựng cùng container (§10.2) | so ảnh **ĐỎ** ở các route có chữ Việt, `skipped = 0`; mở diff ảnh xác nhận lệch glyph (không phải lỗi build) | khôi phục `inter.css`, build lại ⇒ 27/27 đạt theo (i)/(ii) của `D-594` |
| **NC-10** | TC-WP54-11 | `tools/kiem-tat-ca.ps1` dòng 246 vùng · xoá `--no-build` khỏi lệnh integration ⇒ ca chốt tĩnh đỏ | `pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | ca chốt tĩnh đỏ | xanh |
| **NC-11** | TC-WP54-04 | `tools/shard-integration.ps1` · `@($bang['wp53'])` ⇒ `@($bang['wp53']) + @($bang['chuanhoa'])` (script xếp `chuanhoa` sang `G3`, lệch quy tắc `D-592` (1)) | như NC-1 | `TC_WP54_04_moi_ca_…` đỏ: quy tắc = `G1`, bộ lọc = `[G3]` | xanh |
| **NC-12** | TC-WP54-32 | `apps/admin-web/app/layout.tsx` · `import "./fonts/inter.css";` ⇒ `import "./fonts/inter.css"; import "next/font/google";` | `pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts` | ca "nguồn … không tham chiếu Google Fonts" đỏ nêu `app/layout.tsx` | 19/19 |
| **NC-13** | TC-WP54-33 | **13a** `packages/ui/src/patterns/EmptyState/EmptyState.css` · `font-weight: 600;` ⇒ `font-weight: 450;` · **13b** `apps/admin-web/components/pos/ReturnForm.tsx` · `fontWeight: manh ? 600 : 400` ⇒ `fontWeight: manh ? 650 : 400` | như NC-12 | ca "mọi font-weight …" đỏ nêu tệp + giá trị | 19/19 |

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

### 4.3 Quét thời gian so với hạn chờ — một lượt 3 shard SONG SONG (`D-592` (b), `N280`)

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
`ops` chép bảng này sang `docs/ops/WP-54-do-thoi-gian.md` (`D-592` (b)).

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

### 6.1 Việc đã chuyển `ops` (`N280`) — đã xong

- `tools/test-cong-kiem.ps1` ca `Y10`: tập mong đợi theo `D-591` (1) (`loai = dong-wp`).
- `tools/shard-integration.ps1`: `Lay-NguongPassedIntegration` 825 → 829 (số ca chỉ tăng).
- ORCH chạy lại: `test-cong-kiem.ps1 -ChiKiemMoc` 82/84 (còn `B2`, `Y1` cũ).

## Negative control — bằng chứng (§7)

> Chạy ở `N280` sau commit `bb90ad4d`, bằng `negative-control.ps1`: **12/12** đỏ → khôi phục → xanh, `git diff` của tệp đích rỗng sau mỗi ca. Đã mở log đỏ: không có
> `ParserError`/`error CS`; đỏ đúng ca khẳng định (`NC-1`/`11`: `TC_WP54_04`; `NC-3`: `TC_WP54_03` nêu `D439HostLoggerProviderTests` + collection lạ; `NC-5` 56/61, `NC-6` 56/61,
> `NC-7a` 60/61, `NC-7b` 55/61, `NC-7c` 59/61, `NC-8` 46/61; `NC-12`: `app/layout.tsx`; `NC-13a`: `450`; `NC-13b`: `650`). `NC-3` build lại ở cả hai lượt; sau khôi phục chạy thêm
> `--no-build` trên DLL hiện có: 4/4. Log ở `artifacts/negative-control/` (không commit).
>
> `N281`, sau commit `d60e42c5` (`D-595`): `NC-15` 62/69 (đỏ `CA32`, `CA36`, `CA37`), `NC-16` 67/69 (đỏ `CA38`, `CA39`; `CA39` nêu `phien-ui-1.json`, id `U41-1`), `NC-17` 66/69
> (đỏ ba ca `CA32`); cả ba khôi phục 69/69, `git diff -- tools/` rỗng, log đỏ không có `ParserError`.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-21 | NC-1 | tools/shard-integration.ps1:105 | $bangG2 = ($g2 \| ForEach-Object -> $bangG2 = ($g2 \| Select-Object -Skip 1 \| ForEach-Object | dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --nologo --no-build --filter FullyQualifiedName~.ShardBaoPhuTests. | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-11 | tools/shard-integration.ps1:349 | @($bang['wp53']) -> @($bang['wp53']) + @($bang['chuanhoa']) | dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --nologo --no-build --filter FullyQualifiedName~.ShardBaoPhuTests. | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-3 | test/eCommerce.IntegrationTests/D439HostLoggerProviderTests.cs:15 | [Collection("wp53")] -> [Collection("khong-co-trong-quy-tac")] | dotnet test test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj --nologo --filter FullyQualifiedName~.ShardBaoPhuTests. | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-5 | tools/probe-cong-tai-lieu.ps1:680 | if ($loai -cne 'dong-wp') { continue } -> if ($false) { continue } | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-6 | tools/probe-cong-tai-lieu.ps1:671 | [string]::IsNullOrWhiteSpace($loai) -> $false | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-7a | tools/probe-cong-tai-lieu.ps1:680 | $loai -cne 'dong-wp' -> $loai -ne 'dong-wp' | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-7b | tools/probe-cong-tai-lieu.ps1:667 | if ([string]$hang.status -ne 'xong') { continue } -> if ($false) { continue } | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-7c | tools/probe-cong-tai-lieu.ps1:758 | if ($ds.So -eq 0) { -> if ($false) { | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-8 | tools/probe-cong-tai-lieu.ps1:680 | $loai -cne 'dong-wp' -> $loai -ceq 'dong-wp' | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-12 | apps/admin-web/app/layout.tsx:7 | import "./fonts/inter.css"; -> import "./fonts/inter.css"; import "next/font/google"; | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-13a | packages/ui/src/patterns/EmptyState/EmptyState.css:35 | font-weight: 600; -> font-weight: 450; | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-13b | apps/admin-web/components/pos/ReturnForm.tsx:487 | fontWeight: manh ? 600 : 400 -> fontWeight: manh ? 650 : 400 | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-14a | apps/admin-web/app/fonts/preload-inter.ts:17 | bo tep vietnamese khoi danh sach preload | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-14b | apps/admin-web/app/fonts/preload-inter.ts:20 | bo crossOrigin khoi tuy chon preload | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-14c | apps/admin-web/app/layout.tsx:25 | RootLayout khong goi preloadInter | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-2 | tools/shard-integration.ps1:185 | nuot exit khac 0 cua shard (Gop-KetQuaShard) | pwsh -NoProfile -File tools/probe-wp54-test-cong.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-4 | tools/ci-khang-dinh.ps1:308 | ci-khang-dinh quay ve chi lay dong Passed! dau tien | pwsh -NoProfile -File tools/probe-wp54-test-cong.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-4b | tools/shard-integration.ps1:234 | bo doi so dong Passed! = so shard (A8) | pwsh -NoProfile -File tools/probe-wp54-test-cong.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-10 | tools/kiem-tat-ca.ps1:257 | bo --no-build khoi lenh integration o buoc 4 | pwsh -NoProfile -File tools/probe-wp54-test-cong.ps1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-9 | apps/admin-web/app/fonts/inter.css | url("./inter-vietnamese.woff2") -> url("./inter-latin.woff2") | so anh nguong 0 trong container Linux (10.2.1; khong qua negative-control.ps1) | do 27/27 route (Playwright exit 1) -> khoi phuc -> 27/27 dat theo D-594 (i)/(ii) (Playwright exit 1 do nhieu du lieu, khong phai font) |
| 2026-12-21 | NC-15 | tools/probe-cong-tai-lieu.ps1:688 | $loai -cnotin $loaiHopLe -> $false | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-16 | tools/probe-cong-tai-lieu.ps1:657 | 'tong-hop', 'ui') -> 'tong-hop') | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-21 | NC-17 | tools/probe-cong-tai-lieu.ps1:688 | $loai -cnotin $loaiHopLe -> $loai -notin $loaiHopLe | pwsh -NoProfile -File tools/probe-cong-tai-lieu.ps1 -TuKiem | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-22 | NC-18 | tools/test-cong-kiem.ps1:949 | W54-5: ha DOTNET_MultiCoreJitMinNumCpus cua tien trinh gia ve 1 => SH15 do | $o = @(pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc); $o[-10..-1]; if (($o -match "\] SH15\)") -or -not ($o -match "SH15\)")) { exit 1 }; exit 0 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-22 | NC-19 | tools/test-cong-kiem.ps1:950 | W54-5: bo XDG_CACHE_HOME rieng cua tien trinh gia => SH15 do | $o = @(pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc); $o[-10..-1]; if (($o -match "\] SH15\)") -or -not ($o -match "SH15\)")) { exit 1 }; exit 0 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-22 | NC-20 | apps/admin-web/app/layout.tsx:8 | W54-5: tham chieu next/font/google trong layout => ca quet font (doc song song) do | pnpm --filter @ecommerce/admin-web exec vitest run test/wp54-font.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-22 | NC-1b | tools/shard-integration.ps1:145 | W54-5 (no NC-1 bien the goc): bo chan truong hop tong nho hon N0 => SH6/SH7 do | $o = @(pwsh -NoProfile -File tools/test-cong-kiem.ps1 -ChiKiemMoc); $o[-14..-1]; if (($o -match "\] SH[67]\)") -or -not ($o -match "SH6\)")) { exit 1 }; exit 0 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

**Còn lại không chạy riêng** (cập nhật `N281`):

| NC | Ghi chú |
|---|---|
| NC-1 (biến thể gốc: phá phép đếm `N0 = ΣNi`) | ca `SH6`/`SH7` canh, đã có trong `test-cong-kiem.ps1`; **chưa** chạy đột biến riêng — nợ `qa` · `W54-5` |
| NC-2 (biến thể chạy thật: `Assert.Fail` tạm ở mỗi shard) | **chưa chạy** (3 lượt cổng ≈ 10 phút/lượt); đột biến hàm gộp đã đỏ → xanh ở bảng trên |

`NC-2`/`4`/`4b`/`10` chạy qua `tools/probe-wp54-test-cong.ps1`: máy dev Windows có sẵn hai ca hỏng cũ `B2`, `Y1` nên probe exit 0 chỉ khi **không** có ca hỏng nào
ngoài hai ca đó và tổng ≥ 84. Đã mở log đỏ: `NC-2` đỏ `SH4`+`SH8`; `NC-4` đỏ `SH12` («Phai in TONG 829»); `NC-4b` đỏ `SH12` («Thieu mot dong shard phai exit 1»);
`NC-10` đỏ `SH13` («Buoc [4] phai chay integration voi --no-build»). Log xanh: 82/84, chỉ `B2`, `Y1`.
`NC-14a` đỏ ở ca danh sách preload, `NC-14b` ở ca tuỳ chọn, `NC-14c` ở ca `RootLayout gọi preloadInter`; `NC-12` chạy lại sau khi thêm lọc thô vẫn đỏ → xanh.

## 8. Số đo trước / sau

| Chỉ số | Trước (nguồn) | Sau (`N280`, máy dev Windows) |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | — | exit 0, 0 error, 8 warning `CS8604` đều ở `modules/**` (không thuộc diff) |
| Unit (`dotnet test test/eCommerce.Tests`) | 5198 ([ops §2]) | 5198/5198, exit 0 |
| Integration | 825 ([ops §2]) | **829**/829 (+4 ca `ShardBaoPhuTests`), 3/3 shard, exit 0; ngưỡng cổng 829 |
| `-TuKiem` | 49/49 | **61/61**, exit 0 (ngưỡng số ca trong probe nâng 49 → 61); `N281` sau `D-595`: **69/69**, exit 0 (ngưỡng 61 → 69) |
| Vitest `apps/admin-web` | 341 (ORCH `N279`, `D-593` ③) | **360**/360 (+19 ca `wp54-font.test.ts`), 21 tệp; `typecheck` exit 0; `lint` exit 0 (0 error, 1 warning có sẵn ở `e2e/tests/08-xuat-csv.spec.ts`) |
| `test-cong-kiem.ps1 -ChiKiemMoc` | 82/84 (`B2`, `Y1`) | **82/84** (ORCH chạy lại sau khi `ops` sửa `Y10`): `B2`, `Y1` cũ |
| Danh sách WP PR gộp | 32 (lọc `status`) | 26: 16–26, 28, 31, 41–53; 25 `DAT`, `WP-28` `DO` |
| `cong-15-buoc` | TB 2068 s ([ops §1]) | chưa đủ ≥ 3 run (đích ≤ 1620 s) — §10.1 `BR-15` |
| So ảnh / E2E / bước | 27/27 · 8/8 · 27 | không chạy ở hàng này |

## 9. Cổng tài liệu

`pwsh -File tools/kiem-link-tai-lieu.ps1` · `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/WP-54-testplan.md -Srs docs/tests/WP-54-testplan.md` — kết quả ghi bên dưới khi chạy.

## 10. Bằng chứng theo BR — `N281` (`W54-4`)

Ký hiệu: **ĐẠT** = có bằng chứng nêu đích danh · **MỘT PHẦN** / **CHƯA** = còn nợ (§10.3), không coi là đạt.
Run CI dùng: `50706216466` (SHA `f9920c5f`, xanh, **trước** bản vá cache và preload) và `50794599081` (SHA `5748837f`, **ĐỎ ở bước [16]** perf DataTable
`templates-crud-danhsach--rows-1000` 1/3 lượt, max 28,8 / 25,4 ms > 25 ms ⇒ bước [17]–[27] **không chạy**; `openapi-drift`, `e2e-playwright` xanh).
Run đỏ này chỉ được dùng cho bước [1]–[15] và bước dựng môi trường.
Hai run xanh sau bản vá cache và preload: `50812891231` (SHA `80baad0e`, trước `D-595`) và `50835901680` lượt 2 (SHA `9aaede3c`, mã cuối). Lượt 1 của `50835901680` **đỏ ở [15]** (§10.3).

### 10.1 Bảng

| BR | Kết luận | Bằng chứng |
|---|---|---|
| BR-01 | ĐẠT | run `50794599081` bước [4]: `shard G1 579 · G2 230 · G3 20`, `INTEGRATION SHARD: 3/3 shard, Passed 829, Failed 0, Skipped 0` (537,3 s; nền 801,2 s) |
| BR-02 | ĐẠT | `ShardBaoPhuTests` 4/4 (nằm trong 829 ca CI); `NC-1`, `NC-3`, `NC-11` |
| BR-03 | ĐẠT | `SH4`/`SH5`/`SH8`/`SH9` (CI: `TEST CONG KIEM: 90/90`); `NC-2` |
| BR-04 | ĐẠT | `SH12` (CI xanh); `NC-4`, `NC-4b` |
| BR-05 | ĐẠT | `SH13` (CI xanh); `NC-10` |
| BR-06 | ĐẠT | `SH10`; `N281` chạy thật bước [4] với `-SoSongSong 1` (cùng hàm, cùng đối số như `kiem-tat-ca.ps1`, máy dev Windows): `SoShardSongSong=1 ProcessorCount=4`, `N0 = 829`, G1/G2/G3 = 579/230/20, `INTEGRATION SHARD: 3/3 shard, Passed 829, Failed 0, Skipped 0`, 1 292 s (TC-WP54-12; không chạy cả `kiem-tat-ca.ps1` vì cổng đỏ do môi trường Windows) |
| BR-07 | ĐẠT | `git diff c12306ee..HEAD -- test apps/admin-web/e2e apps/admin-web/playwright.config.ts packages tools .github`: không đổi hạn chờ/ngưỡng/retry/skip hiện có (dòng `FromMinutes(2)` duy nhất là hạn chờ của ca **mới** `ShardBaoPhuTests`); 0 tệp `apps/admin-web/e2e/**` đổi; `It` của `test-cong-kiem.ps1` 76 → 90; integration `Skipped 0` |
| BR-08 → BR-11 | ĐẠT | `-TuKiem` 61/61 (`N280`), `NC-5`–`NC-8`; `D-595` (`N281`): `-TuKiem` 69/69 (`CA32`, `CA36`–`CA39`), `-CheDo Code -WP WP-54` exit 0; `NC-15`, `NC-16`, `NC-17` đỏ → xanh |
| BR-12 | ĐẠT | `-TuKiem` `CA35`; `Y10` xanh trong run `50794599081` (`test-cong.log` 90/90) |
| BR-13 | ĐẠT | nguồn/`.next` 0 tham chiếu Google, trọng số, preload: `wp54-font.test.ts` (`NC-12`, `NC-13`, `NC-14`); build chặn mạng Linux exit 0; **(a1)** 27/27 route «0 pixel do font» theo (i)/(ii) của `D-594` (§10.2.1); `NC-9` đỏ 27/27 ở ngưỡng 0; **(a2)** CI `50812891231` và `50835901680` lượt 2: 27/27 ảnh ở ngưỡng repo 0,001 (§10.2.1). Khe độ nhạy 0,001 còn ở §10.3 |
| BR-14 | ĐẠT | commit `610273a2`: 58 dòng thêm, 0 dòng xoá; `pnpm install --frozen-lockfile` và `playwright install --with-deps chromium` vẫn chạy; tên job `cong-15-buoc` không đổi; run `50812891231` và `50835901680` lượt 2: **trúng** cache (node, nuget, pnpm-store, playwright-Linux-1.64.1) và `TONG SO BUOC DAT: 27` |
| BR-15 | CHƯA (thuộc `W54-5`) | job `cong-15-buoc` xanh sau bản vá cache: `50812891231` 1239 s, `50835901680` lượt 2 1689 s (hai run, chênh 450 s). Trước bản vá: `50696665063` ≈ 1909 s, `50706216466` 1617 s. Chưa có trung vị ≥ 3 run |
| BR-16 | ĐẠT | run `50835901680` lượt 2 (mã cuối): 27/27 bước, unit 5198, integration 829 (3/3 shard, `Skipped 0`), Vitest 362, test cổng 90/90, ảnh 27/27. Lượt 1 đỏ ở [15] là flake còn nợ (§10.3), không tính là đạt |
| BR-17 | ĐẠT (phân loại) | artifact run `50323139350` (`e2e-playwright-run.log`): **timeout**, không phải assertion — `Test timeout of 120000ms exceeded`; dòng `console.log` cuối thân ca (`tc-23-token-khong-lo.spec.ts`) đã in trước `✘` ⇒ mọi `expect` đã qua, ca hết ngân sách 120 s. Không đổi ca, không tăng hạn chờ. Nợ §10.3 |
| BR-18 | MỘT PHẦN | bảng đo theo bước ở `docs/ops/WP-54-do-thoi-gian.md` §2 ([15] 173,4 s · [27] 288,6 s); CI [15] 237,5 s (run `50794599081`), [27] 278,4 s (run `50706216466`); không giảm ca/route, ngưỡng và ảnh chuẩn không đổi. **Chưa** có bảng thời gian **từng ca** của [15] (ops B0.6) |

### 10.2 Font: build chặn mạng và so ảnh trong container Linux (`N281`)

Bảng và đoạn văn ngay dưới là **lượt đo đầu**; kết luận hiện hành ở §10.2.1.

**Đính chính (`D-594` (3a)):** log và ảnh diff của lượt đầu đã mất cùng container (`artifacts/n281/` không giữ) nên **không** đối chiếu lại được cặp route ↔ px của các dòng `HEAD`, khôi phục và A/A.
Ba số «264 / 145 / 20» gán nhãn theo thứ tự `#12 #15 #17` mâu thuẫn với đoạn văn (`#15` = 20 px); đo lại cho thấy `#15` luôn là một vạch dọc rộng 0–4 px cao 20 px (0/20/60/80 px),
nên **không** dùng nhãn route của các số lượt đầu làm bằng chứng.

Môi trường: container tạm từ image `ecommerce-sinh-anh-linux:u52` (Playwright 1.64.1), mã `git archive` của `5748837f`, DB thử riêng khôi phục từ template trước **mỗi** lượt so;
đã xoá container và DB sau khi đo. Không tạo/đẩy nhánh.

**Build chặn mạng** (ngắt container khỏi mạng Docker, `rm -rf .next`, `pnpm build`): đối chứng `layout.tsx` cũ (`087e8907~1`) **exit 1** (`EAI_AGAIN fonts.googleapis.com`);
`HEAD` **exit 0**, `Generating static pages (4/4)`; 0 tệp trong `.next/static` + `.next/server` chứa `fonts.googleapis`/`fonts.gstatic`; preload trỏ đúng hai tên băm
`inter-latin.586e57b3.woff2`, `inter-vietnamese.67d05234.woff2` mà CSS dùng.

**So ảnh 27 route ngưỡng 0** (`maxDiffPixelRatio 0`, `maxDiffPixels 0`, `threshold 0` — sửa trong bản sao ở container; `--retries=0`), ảnh tham chiếu dựng tại chỗ từ bản
`next/font/google` cũ. **Không** so với ảnh chuẩn đã commit: trên DB dựng tại chỗ, lượt đủ 92 ca ở ngưỡng repo còn đỏ 9 ca + 1 flaky ở route phụ thuộc dữ liệu (82 đạt).

| Lượt | Kết quả | Pixel khác |
|---|---|---|
| Dựng tham chiếu (`next/font/google`) | 27/27 | — |
| `HEAD` (tự host + preload) | **24/27** | #12: 284 · #15: 145 · #17: 140 (thứ tự trong log: #12 #15 #17) |
| `NC-9` đột biến: `url("./inter-vietnamese.woff2")` → `inter-latin.woff2` | **0/27 (đỏ cả 27)** | 956 – 13 306; ảnh diff `#5` lệch đúng các ký tự có dấu tiếng Việt |
| `NC-9` khôi phục | **24/27** | #12 #15 #17: 264 / 145 / 20 |
| Đối chứng A/A (`next/font/google` dựng lại, so với chính tham chiếu của nó) | **25/27** | #12, #17: 267 / 1833 |

Ba route còn lại: `#12`, `#17` đỏ cả khi so bản cũ với chính nó ⇒ nhiễu dữ liệu. `#15` (đạt ở A/A): đo lượt khôi phục được 20 pixel, một vạch 1 px ở mép ô che ngày
(`x = 828`), không phải nét chữ; lượt `HEAD` đầu không giữ ảnh diff. **Không** kết luận «27/27 ở ngưỡng 0».

Kết luận `NC-9` của lượt đầu (**MỘT PHẦN**) đã được thay bằng §10.2.1.

⚠ **Lệch giữa `D-593` (a) và cổng:** `playwright.visual.config.ts` đang đặt `maxDiffPixelRatio: 0.001` (≤ 1296 px ở 1440×900), không phải ngưỡng 0. Đột biến `NC-9` ở
`#2 /login` chỉ lệch **956 px** ⇒ ở ngưỡng repo route này **không đỏ**. Các lượt «27/27» trên CI là ở ngưỡng 0,001. Không sửa cấu hình ở hàng này (`D-594` (4), xem §10.3).

**Vitest:** lượt `pnpm test` đầu ngay sau khi chạy container: **361/362**, ca quét Google Fonts vượt hạn 5000 ms (16 019 ms); hai lượt đủ sau đó **362/362** (ca quét 662 / 694 ms,
cùng `.next` 312 tệp / 7,3 MB). `typecheck` exit 0; `lint` 0 error, 1 warning có sẵn.

#### 10.2.1 Đối chứng (a1) theo `D-594` (vòng 2, `N281`)

Cùng khuôn lượt đầu (image `u52`, ngưỡng 0 chỉ trong bản sao ở container, `--retries=0`, DB khôi phục từ template `DbMigrator` sạch và `flushdb` Redis riêng trước mỗi lượt).
Ba bản dựng trong **một** container, chỉ khác `apps/admin-web/app`: **R** = `087e8907~1` (`654c8b96`, `next/font/google`) · **H** = `HEAD` `37f0fc1d` · **P** = `9e0b51b6~1` (`479e908e`, tự host chưa preload).
Đã kiểm HTML `/login` từng bản: R và H preload hai tệp latin + vietnamese (cùng mã băm `586e57b3…`, `67d05234…`), P không preload.
Lượt 3 route chỉ chạy `#12`/`#15`/`#17` (`02-dong.spec.ts -g`), tham chiếu dựng từ R, thứ tự xen kẽ A/A → H → P, năm vòng.

Mỗi ô: `A/A (R)` · `A/B HEAD` · `A/B P`, dạng px `[x1,y1,x2,y2]` (0 px = ca xanh).

| Vòng | `#12` | `#15` | `#17` |
|---|---|---|---|
| 1 | 208 `[1198,829,1247,836]` · 252 `[1193,829,1247,836]` · 253 `[1198,829,1240,836]` | 80 `[821,213,824,232]` · 20 `[824,213,824,232]` · 0 | 1791 `[575,112,894,148]` · 1791 `[575,112,894,148]` · 0 |
| 2 | 231 `[1193,829,1247,836]` · 265 `[1193,829,1240,836]` · 280 `[1193,829,1247,836]` | 0 · 0 · 0 | 0 · 1766 `[575,112,888,148]` · 1766 `[575,112,888,148]` |
| 3 | 262 `[1192,829,1247,836]` · 262 `[1192,829,1239,836]` · 225 `[1198,829,1240,836]` | 20 `[825,213,825,232]` · 60 `[822,213,824,232]` · 0 | 1791 `[575,112,894,148]` · 1791 `[575,112,894,148]` · 1766 `[575,112,888,148]` |
| 4 | 271 `[1193,829,1249,836]` · 245 `[1193,829,1247,836]` · 260 `[1192,829,1247,836]` | 0 · 20 `[825,213,825,232]` · 20 `[825,213,825,232]` | 1766 `[575,112,888,148]` · 1791 `[575,112,894,148]` · 1791 `[575,112,894,148]` |
| 5 | 273 `[1193,829,1239,836]` · 164 `[1199,829,1240,836]` · 274 `[1192,829,1240,836]` | 0 · 80 `[821,213,824,232]` · 0 | 1766 `[575,112,888,148]` · 1791 `[575,112,894,148]` · 1766 `[575,112,888,148]` |

| Route | Hợp bbox nhiễu A/A | Pixel A/B (H và P, 10 lượt) ngoài hợp A/A | Kết luận |
|---|---|---|---|
| `#12` | dải `y 829–836`, `x 1192–1249` | **0** (không cần dung sai 4 px) | đạt (ii) |
| `#15` | `[821,213,824,232]`, `[825,213,825,232]` — mép phải mask ngày (ảnh diff: vạch dọc ở ô `Ngày`; lớp `D-510`) | **0** | đạt (ii); A/A **có** đỏ (80, 20 px) nên không rơi vào nhánh «A/A luôn 0» |
| `#17` | `x 883–894, y 112–127` và `x 575–893, y 136–148` | **0** | đạt (ii) |

**Không có pixel nào do font hoặc preload** ⇒ không bisect, không revert, không cập nhật ảnh chuẩn.

**`NC-9` và khôi phục, đủ 27 route** (tham chiếu R dựng cùng container): lượt `run ref` đủ bộ đạt 26/27; `#8` đỏ vì DB template trống làm `getByRole('link', { name: '+ Tạo phiếu' })` khớp 2 phần tử (lỗi độ bền của ca, không phải ảnh),
nên `#8` đo riêng trên template đã có phiếu kho (tham chiếu R; A/A 0 px · `NC-9` 8360 px · `HEAD` 0 px).

- **`NC-9` (ngưỡng 0): đỏ 27/27 route.** Ở ngưỡng repo (px > 1 296): **26/27** route sẽ đỏ; lọt **duy nhất** `#2 /login` (956 px).
  Px theo route: #2 956 · #3 3840 · #4 4089 · #5 16757 · #6 13256 · #7 6898 · #8 8360 · #9 5832 · #10 3853 · #11 11003 · #12 11093 · #13 4420 · #14 3006 · #15 3443 · #16 6395 · #17 5410 · #18 13709 · #19 10959 · #20 20078 · #21 4116 · #22 12340 · #23 7281 · #24 7910 · #25 6317 · #26 16293 · #27 8164 · #28 10247.
- **Khôi phục (`HEAD`): 24 route = 0 px** (23 trong lượt đủ bộ + `#8`); ba route còn lại đạt (ii) theo bảng trên. Trong chính lượt đủ bộ (trạng thái dữ liệu khác lượt 3 route): `#12` 282 px `[1192,829,1248,836]`, `#17` 1791 px (đúng hai vùng nhiễu),
  `#15` 60 px `[825,213,827,232]` — mép phải vượt hợp A/A của lượt 3 route 2 px (trong dung sai 4 px của `D-507` (4)).

Bằng chứng cục bộ (gitignored, không commit): tóm tắt `artifacts/n281/tom-tat-a1.txt` (px, bbox, các vùng, đường dẫn diff); ảnh diff mọi lượt `artifacts/n281/qa2/out/<lượt>/<ca>/<slug>-diff.png` với lượt `AA1`–`AA5`, `ABH1`–`ABH5`, `ABP1`–`ABP5`, `NC9`, `NC9r8`, `H27`; script `artifacts/n281/qa2/loop.sh`, `r8.sh`, `bbox.js`, `ptich.js`.
Container và ba DB thử của vòng này đã xoá.

**(a2) cổng hồi quy CI: ĐẠT.** Run `50812891231` (SHA `80baad0e`, chứa `9e0b51b6`) và `50835901680` lượt 2 (SHA `9aaede3c`): `TONG SO BUOC DAT: 27` · bước [27] `27/27 anh chuan khop` + 27 ca axe ở ngưỡng repo 0,001 (**không phải** ngưỡng 0) · `skipped` 0 · `git diff --stat c12306ee..HEAD` thư mục ảnh chuẩn + `playwright.visual.config.ts` rỗng.

### 10.3 Nợ còn lại

| Nợ | Chủ · hạn |
|---|---|
| Perf DataTable [16] đỏ một lần (run `50794599081`, `templates-crud-danhsach--rows-1000` 1/3 lượt); hai run sau xanh bước này. **Không** nới ngưỡng `D-414`; đỏ lặp lại thì mở lỗi riêng | ORCH · theo dõi ở `W54-5` |
| **Flake ở [15], phải sửa trước G6:** run `50835901680` lượt 1: `TEST CONG KIEM: 62/90`, đỏ từ `SH10` trở đi; `pwsh` con sập exit 134 `FileLoadException ... given assembly name was invalid` (cùng một chuỗi hỏng 12 lần); chạy lại cùng SHA 90/90. **Giả thuyết chưa tái hiện:** `Chay-ShardGia` mở 3 `pwsh` song song (`SH7`–`SH10`, `-SoSongSong 3`) làm hỏng tệp `StartupProfileData` dùng chung. Hướng xét: cho tiến trình giả thư mục cache riêng (`XDG_CACHE_HOME`) | `ops` · `W54-5` (trước G6) |
| Khe độ nhạy `0.001` của cổng so ảnh (≤ 1 296 px không đỏ; `NC-9` ở `#2` chỉ 956 px nên lọt; bài học `D-510`). Gợi ý: ca ngưỡng 0 riêng cho route tất định không dữ liệu (`#2 /login`) sau khi đo 0 px trên `ubuntu-latest` | người chọn chuỗi/WP (`D-594` (4)) |
| Ca `#8` (`01-tinh.spec.ts`) đỏ trên DB chưa có phiếu kho: `getByRole('link', { name: '+ Tạo phiếu' })` khớp 2 phần tử (strict mode); CI không gặp vì DB đã có dữ liệu. Không sửa ở hàng này | `qa` · WP riêng ngoài `WP-54` |
| Ngưỡng ảnh: (a2) đã đạt ở 0,001; không nơi nào được ghi «27/27 ở ngưỡng 0» cho CI (`D-594` (1)) | ORCH · đã ghi |
| Trung vị/max `cong-15-buoc` ≥ 3 run (`BR-15`) | ORCH · `W54-5` |
| `TC-WP54-12` mới chạy bước [4] (829/829); chưa chạy cả `kiem-tat-ca.ps1 -SoShardSongSong 1` | `ops` · `W54-5` |
| Đo từng request so hạn `HttpClient` 60 s và thời điểm `/health-status` 200 thật (§4.3 còn số thay thế) — `N281` **không** đo: cần gắn đo vào mã tiến trình G3 rồi chạy lại shard ≈ 11 phút | `qa` · `W54-5` |
| `TC-23` hết hạn chờ 120 s (run `50323139350`): tìm phần chậm; không tăng hạn chờ để che | `qa` · WP riêng ngoài `WP-54` |
| Bảng thời gian từng ca của `test-cong-kiem.ps1` (`BR-18`, TC-WP54-31) | `ops` · `W54-5` |
| Ca quét Google Fonts vượt hạn 5000 ms khi đĩa lạnh: **đã sửa** ở `W54-5` (§10.4), hạn chờ không đổi. Còn lại: chưa đo sau khi khởi động lại máy (metadata NTFS lạnh) hoặc dưới tải đĩa nặng như lần 16 019 ms; đỏ lại thì mở lại | `qa` · theo dõi |

### 10.4 Ca quét Google Fonts khi đĩa lạnh (`N282`, `W54-5`)

**Nguyên nhân:** ca mở lần lượt 836 tệp trên HDD (`D:` = WDC WD6400AAKS); thời gian nằm ở số lần mở tệp, không ở parse.
**Sửa** (chỉ `apps/admin-web/test/wp54-font.test.ts`): `docSongSong` đọc trong một tiến trình `node` con có `UV_THREADPOOL_SIZE=64`, vẫn **trong** thân ca.
Không đổi hạn chờ, không chuyển sang hook/bước thu thập, không retry. Tập tệp và chuỗi cấm giữ nguyên: 524 tệp nguồn + 312 tệp `.next`, **9 678 274 byte, trước = sau**.

**Cách mô phỏng đĩa lạnh:** trước mỗi lượt mở từng tệp trong tập quét bằng cờ `FILE_FLAG_NO_BUFFERING` (`0x20000000`) để đẩy nội dung khỏi cache của Windows.
Metadata (liệt kê thư mục) vẫn ấm.

| Phép đo | Trước | Sau |
|---|---|---|
| Ca quét, đĩa lạnh, chạy riêng tệp | **đỏ 3/3**: 6056 · 6105 · 6819 ms | xanh 7/7: 2217–3412 ms |
| Ca quét, đĩa lạnh, `pnpm vitest run` đủ bộ | chưa đo theo cách này (log `n282-fe-unit.log`: đỏ, 361/362) | xanh 3/3: 2965 · 3147 · 3191 ms; 362/362 |
| Ca quét, ấm | 287 · 293 ms | 488 · 494 · 1052 ms (thêm chi phí dựng tiến trình con) |

Phân rã (script đo riêng, ngoài vitest): liệt kê ≈ 26 ms · đọc lạnh tuần tự 5,7–6,0 s · song song với 4 luồng libuv 4,0–4,8 s · 64 luồng 2,5–2,6 s · đọc ấm ≈ 0,1 s.
Chỉ đổi sang `fs.promises` (4 luồng) **không đủ**: ca đỏ 2/5 (5038 · 5039 ms).

**Kiểm bộ dò sau khi sửa** (`N282`): `import "next/font/google"` vào `app/layout.tsx` qua `negative-control.ps1` ⇒ đỏ nêu `app/layout.tsx`, khôi phục ⇒ xanh;
tệp tạm chứa `fonts.gstatic.com` ở `.next/static/chunks/` và ở `.next/server/` ⇒ mỗi lần đỏ, nêu đúng tệp; gỡ ⇒ 21/21.
`pnpm test` 362/362 · `pnpm lint` 0 error (1 warning có sẵn) · `pnpm typecheck` exit 0.

# WP-54 — Thiết kế giảm thời gian + ổn định CI `cong-15-buoc` (hàng `W54-1`, phiên N277)

> Vai `arch`, chuỗi `gd3-3`, nhánh `feat/gd3-wp54-ci-nhanh`, 21/12/2026. Căn cứ: `D-561` ④, `D-422`, `D-496`.
> Nguồn số đo: [`docs/ops/WP-54-do-thoi-gian.md`](../ops/WP-54-do-thoi-gian.md) (vai `ops`, ORCH đã kiểm) — dưới đây gọi tắt **[ops §n]**.
> Khuôn bản vá CI: [`docs/ops/UI-51-ci-patch.md`](../ops/UI-51-ci-patch.md). Bảng phiên: [`docs/agents/bang-phien-gd3-3.md`](../agents/bang-phien-gd3-3.md).
> WP này **không** chạm module ABP, schema hay hợp đồng công khai ⇒ không có bảng/migration; luật A1–A8 của vai `arch` chỉ áp ở A8 (đường lùi).
>
> **Nhãn tin cậy** cho khẳng định về hành vi công cụ: ✅ đã thấy trong repo/log · 🔶 suy từ tài liệu công cụ · ❓ chưa kiểm.
> Mọi số "tiết kiệm" là **ước tính** trừ khi ghi nguồn đo.

## 0. Tóm tắt quyết định đề xuất

| # | Mục | Quyết định đề xuất | Ai/hàng | Cần `decider`? |
|--:|---|---|---|:-:|
| 1 | Shard integration | 3 shard **tiến trình** `dotnet test --no-build --filter` song song ở bước [4], phân hoạch **đã đo** `G1/G2/G3` (§1.3); shard "phần còn lại" `G1` = filter **phủ định**; chỉ áp khi đo giảm ≥ 200 s | `ops` W54-2a + `qa` W54-2b | AQ4 |
| 2 | Giảm trùng lặp | `--no-build` ở [4] (bắt buộc khi shard); cache pnpm store + `~/.cache/ms-playwright` = **bản vá** cho người; [15]/[27] **chỉ đo**, không đổi | `ops` W54-2a, người W54-n | — |
| 3 | Tách job | **Chưa làm**; chỉ mở khi 3 run sau W54-n vẫn > 1620 s; nếu làm thì job gom giữ tên `cong-15-buoc` | người + `decider` | AQ2 |
| 4 | `next/font` | `next/font/local` tự host **đúng tệp woff2 Google đang trả** (ghi sha256), chứng minh 0 đổi ảnh; đổi ảnh ⇒ lùi về (b). _Ghi chú N281: cơ chế = `@font-face` thủ công theo `D-593`; lý do: `next/font/local` không có `unicode-range` riêng từng `src`; preload hai tệp đã khôi phục bằng `apps/admin-web/app/fonts/preload-inter.ts` (commit `9e0b51b6`)._ | `fe` W54-2c | AQ3 |
| 5 | Chromium | Chưa có sự cố tái hiện ⇒ chỉ cache, **không** thêm retry; TC-23 là nghi vấn flake riêng | người W54-n; `qa` mở artifact | — |
| 6 | Khe `D-422`/`D-496` | Lọc `loai = dong-wp`; hàng `xong` **thiếu `loai` ⇒ `Loi` (fail-closed)** — hôm nay 0 hàng thiếu | `qa` W54-2b | AQ1, AQ5 |

## 1. Shard integration (đòn lớn nhất, TB 801,2 s = 45,3 % tổng bước — [ops §2])

### 1.1 Hiện trạng (đã kiểm)

- ✅ `test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj:15-16` — `xunit` **2.9.3** + `xunit.runner.visualstudio` 3.1.4; dòng 14 `Microsoft.NET.Test.Sdk` 17.14.1 (VSTest).
- ✅ Sáu collection, định nghĩa: `postgres` (`PostgreSqlSchemaFixture.cs:57`, **không** `DisableParallelization`) ·
  `loyalty-host` (`PostgreSqlLoyaltyCongTests.cs:100`) · `loyalty-http` (`PostgreSqlLoyaltyHttpTests.cs:113`) · `chuanhoa` (`AddressNormalizationTests.cs:139`) ·
  `anhxa` (`AddressUnitMappingImportTests.cs:124`) · `wp53` (`Wp53MoiTruongTienTrinh.cs:426`) — năm cái sau đều `DisableParallelization = true`.
- ✅ Một tệp có thể chứa lớp của **hai** collection: `ShippingHubW212eDbTests.cs:74` `ShippingHubW212eDbHostTests` (`loyalty-host`) và `:504`
  `ShippingHubW212eDbHttpTests` (`loyalty-http`); `ShippingHubW212eHostTests.cs:116` `ShippingHubW212eHttpTests` (`loyalty-http`) và `:350`
  `ShippingHubW212eHostTests` (`loyalty-host`) ⇒ ranh giới shard phải theo **lớp**, không theo **tệp**.
- ✅ Tiến trình con của fixture chạy **DLL đã build** (`Wp53MoiTruongTienTrinh.cs:236-254`: `dotnet <bin>/<dự án>.dll`), cổng Host ngẫu nhiên
  (`:167` `CongTrong()`), DB tên ngẫu nhiên ⇒ hai shard **không** dùng chung cổng/DB và không build lại khi chạy.
- ✅ `tools/kiem-tat-ca.ps1:246-247` — integration **không** có `--no-build`; một lệnh, một `integration.log`.
- ✅ `tools/ci-khang-dinh.ps1:291` — đọc **một** dòng `Passed!  - Failed: n, Passed: n` đầu tiên của `integration.log` để in số đếm.

### 1.2 Lọc theo collection — xunit v2 + VSTest

- 🔶 Bộ chuyển VSTest của xunit v2 chỉ hỗ trợ lọc theo `FullyQualifiedName`, `DisplayName` và **tên trait** (`--filter "Ten=GiaTri"`);
  **không** có thuộc tính `Collection` để lọc. ❓ Chưa chạy thử trong repo — W54-2a bước 0 chạy
  `dotnet test ... --no-build --list-tests --filter "FullyQualifiedName~.PostgreSqlSchemaTests."` để xác nhận cú pháp.
- 🔶 Toán tử: `~` = chứa, `!~` = không chứa, `|` = hoặc, `&` = và. Lọc đúng **một lớp** bằng `FullyQualifiedName~.<TenLop>.` (dấu chấm hai đầu
  để `PostgreSqlLoyaltyHttpTests` không khớp nhầm `PostgreSqlLoyaltyHttpGhiTests`).
- **Quyết định đề xuất — lọc theo `FullyQualifiedName` từ một tệp dữ liệu, không thêm `[Trait]`:**
  - Danh sách lớp của mỗi shard **sinh tự động** từ `[Collection("…")]` trên lớp (đọc metadata của DLL đã build, hoặc từ nguồn `test/**`), ghi vào
    log shard để người đọc thấy; **không** chép tay danh sách vào `kiem-tat-ca.ps1`.
  - Nếu không sinh tự động được trong 1 phiên ⇒ phương án dự phòng: tệp `tools/integration-shards.json` (vùng `ops`) liệt kê lớp theo shard +
    test bảo vệ ở mục 1.3.
- **Phương án loại:**
  - Thêm `[Trait("Shard", …)]` vào ~50 lớp: chạm > 5 tệp `test/**` ngoài phạm vi, dễ quên khi thêm lớp mới, và 🔶 trait đặt ở lớp
    `CollectionDefinition` **không** lan xuống lớp test.
  - Bỏ `DisableParallelization` để xunit tự song song trong **một** tiến trình: [ops §4a] đã nêu `loyalty-host` và `chuanhoa` dựng Host ABP **trong tiến trình**
    ⇒ rủi ro trạng thái tĩnh dùng chung; loại.

### 1.3 Phân shard và bảo đảm "mọi ca thuộc đúng một shard"

| Shard | Collection | Filter | Ca (`--list-tests`, [ops § Bước 0 B0.4]) |
|---|---|---|---:|
| `G1-con-lai` | phần bù: `postgres` + `chuanhoa` + `loyalty-http` + `anhxa` + lớp không có `[Collection]` | `FullyQualifiedName!~.<L1>.&FullyQualifiedName!~.<L2>.&…` (phủ định mọi lớp của G2, G3 — 19 lớp) | 575 |
| `G2-loyalty-host` | `loyalty-host` (15 lớp) | `FullyQualifiedName~.<Lớp a>.\|FullyQualifiedName~.<Lớp b>.\|…` | 230 |
| `G3-wp53` | `wp53` (4 lớp) | như G2 | 20 |
| **Tổng** | | | **825 = N₀** |

Cột ca dùng **đơn vị `--list-tests`** (Theory nở theo bộ dữ liệu; khớp số `Passed` khi chạy), N₀ = 825 — thay cho số đếm nguồn "~230/~190/~157" của bản N277.

Ranh giới trên **đã chốt sau khi đo bước 0** (mục 1.6; số đo: [`docs/ops/WP-54-do-thoi-gian.md`](../ops/WP-54-do-thoi-gian.md) § Bước 0 B0.3–B0.5 và § Thi công W54-2a).

**Cập nhật N278:** phân hoạch ban đầu `S1/S2/S3` (S3 = `loyalty-http` + `chuanhoa` + `anhxa` + `wp53` chung một shard) đo lợi thực chỉ **201 s**
vì shard thứ ba một mình **875 s** (riêng `wp53` 484,6 s tổng `duration` ca) [ops B0.3]. Cân lại một lần theo §1.6 điểm 4 ⇒ `G1/G2/G3`: trung vị `T_par` **600 s**
so với tuần tự **1109 s** (lợi **509 s**, 3 lần đo) [ops B0.4]. Sau đó 3 lần chạy thật qua `Chay-IntegrationShard` (`tools/shard-integration.ps1`) xanh
**825/825** (wall 664 / 609 / 613 s; số đo của ORCH phiên N278). Đối chiếu tên cũ: S1 → G1 (vẫn là phần bù, nay gồm thêm `chuanhoa`, `loyalty-http`, `anhxa`),
S2 = G2, S3 → G3 (chỉ còn `wp53`). `G3` là đường găng (`wp53` không chia được mà không cắt collection `DisableParallelization`).

Ba bảo đảm, mỗi cái có negative control:

1. **Không bỏ sót (cấu trúc):** G1 là **phần bù** của G2 ∪ G3 ⇒ lớp mới (của bất kỳ collection nào, kể cả lớp không có `[Collection]`) **luôn** chạy ở G1.
   Hệ quả xấu nhất là lệch tải, không phải mất ca.
2. **Không trùng, không lệch (test bảo vệ, `qa`):** test reflection trong `test/eCommerce.IntegrationTests` (đặt tên ví dụ `ShardBaoPhuTests`, chạy trong G1) —
   mọi lớp có `[Fact]/[Theory]` phải có `[Collection]` thuộc tập 6 tên đã biết; mỗi lớp được gán **đúng một** shard theo quy tắc collection→shard ở trên
   (`loyalty-host` → G2, `wp53` → G3, còn lại → G1). Collection mới chưa có trong quy tắc ⇒ **đỏ** (buộc người thêm cập nhật quy tắc, không âm thầm dồn tải).
   ❓ Hôm nay đã có một lớp **không** `[Collection]` (`Wp53LaMoiTruongPhatTrienTests`, hàm thuần, 12 ca — [ops B0.2]); nó chạy ở G1 theo bảo đảm 1,
   nhưng sẽ làm test bảo vệ đỏ nếu viết đúng câu chữ trên ⇒ `qa` ở W54-2b phải xử lý ca này (danh sách miễn đích danh hoặc gắn collection) và ghi lại; ARCH không tự chọn.
3. **Tổng ca không đổi (đếm ở cổng):** trước khi chạy, cổng gọi `--list-tests` không filter (N₀) và với từng filter (N₁, N₂, N₃) — ✅ cùng đơn vị đếm [ops B0.2]
   ⇒ yêu cầu N₁ + N₂ + N₃ = N₀; sai ⇒ **đỏ**. Sau khi chạy: tổng `Passed` các shard ≥ 825 (số ca chỉ tăng — `CLAUDE.md` §3) và `Failed` = 0.
   ✅ Thời gian `--list-tests` đo ~4 s mỗi lần [ops B0.2] ⇒ giữ đủ ba bảo đảm (ngưỡng bỏ bất biến 3 "> 40 s tổng" không chạm).

### 1.4 Thi công trong `kiem-tat-ca.ps1` bước [4] (vai `ops`)

- Mỗi shard một tiến trình `dotnet test <csproj> --nologo --no-build --filter "<f>" --results-directory <log>/integ-<shard>` ⇒ log
  `integration-<shard>.log` riêng; chờ **mọi** shard kết thúc (không dừng sớm, để log đủ).
- **Gộp exit code:** bất kỳ shard `exit ≠ 0` ⇒ `throw` như dòng 257 hiện nay. Shard thiếu dòng `Passed!|Failed!` (testhost chết) ⇒ đỏ (fail-closed).
- **Gộp log:** nối các log shard theo thứ tự cố định (G1, G2, G3) vào `integration.log` (giữ tên tệp mà `ci-khang-dinh.ps1` và artifact đang dùng) rồi thêm một dòng
  tổng `INTEGRATION SHARD: 3/3 shard, Passed <Σ>, Failed 0, Skipped <Σ>`. `ci-khang-dinh.ps1:291` phải đổi sang **cộng mọi dòng `Passed!`** và đòi
  số dòng = số shard — không được để nó in số của shard đầu như tổng (vùng `ops`).
- **Giới hạn song song:** tham số `-SoShardSongSong` mặc định `min(3, ProcessorCount − 1)`, tối thiểu 1; bằng 1 ⇒ chạy tuần tự **cùng ba filter**
  (đường lùi không cần sửa mã). ❓ Runner `ubuntu-latest` của repo có 4 vCPU hay 2 vCPU phụ thuộc loại repo — W54-2a ghi `nproc` + `free -g` từ log CI trước khi chọn N.
  Trên runner còn chạy PG + Redis của `docker-compose` (ci.yml bước 5) ⇒ mỗi shard thêm 1 PG + 1 Redis + có thể 1 Host con.
- **Cô lập:** đã có sẵn (mục 1.1). Bước [1] (`tools/kiem-tat-ca.ps1:118`) dọn tiến trình eCommerce cũ **trước** [4] — không được chạy lại giữa các shard.
- **Không nới hạn chờ:** cấm đổi `TimeSpan.FromMinutes(5)` của DbMigrator (`Wp53MoiTruongTienTrinh.cs:140`), hạn chờ health của Host, hạn chờ ca.
  Shard song song làm ca chậm tới hạn chờ ⇒ **giảm N** hoặc bỏ shard, không tăng hạn.

### 1.5 Rủi ro flake

| Rủi ro | Dấu hiệu | Xử lý |
|---|---|---|
| Tranh CPU/RAM/IO Docker | ca chạm hạn chờ chỉ khi song song | giảm N; không nới |
| Ryuk/Testcontainers ba phiên cùng lúc | container mồ côi sau job | 🔶 mỗi tiến trình có Ryuk riêng; kiểm `docker ps -a` cuối bước |
| Ca phụ thuộc thứ tự giữa collection (ngầm) | đỏ chỉ khi tách | ca đó là lỗi test — sửa test (`qa`), không gộp lại |
| Log xen nhau | khó đọc | mỗi shard một tệp; chỉ nối sau khi xong |

Tiêu chí ổn định trước khi áp: **5 lần liên tiếp** cục bộ trong container Linux chuẩn (4 CPU, 10 GB như [ops §4a]) xanh, 0 ca chạm > 80 % hạn chờ của nó.

### 1.6 Đo trước bắt buộc (W54-2a bước 0) và ngưỡng quyết định

1. Một lần chạy đủ có trx: `dotnet test <csproj> --no-build --logger "trx;LogFileName=integ.trx" --results-directory <ngoài repo>` — lấy `duration` theo
   `className`, cộng theo collection ⇒ bảng thời gian **test** từng collection.
2. 🔶 Thời gian dựng collection fixture (container + DbMigrator + Host) **không** nằm trong `duration` của ca ⇒ đo thêm **thời gian tường** từng shard bằng
   chạy riêng từng filter, tuần tự, 2 lần: T₁, T₂, T₃.
3. Chạy song song 3 lần: T_par (trung vị). **Lợi thực = T_tuần-tự-hiện-nay − T_par**, đo trên cùng máy, cùng phiên.
4. **Ngưỡng áp:** lợi thực cục bộ ≥ **200 s** (≈ 25 % của 801 s) **và** tiêu chí ổn định 1.5 đạt. Dưới ngưỡng ⇒ thử cân lại shard một lần;
   vẫn dưới ⇒ **không áp**, ghi số đo vào `docs/ops/` và chuyển sang mục 3 (tách job). Ngưỡng là đề xuất — AQ4.

**Đường lùi:** `-SoShardSongSong 1` (tuần tự) trong một commit; hoặc `git revert` commit bước [4] + `ci-khang-dinh.ps1`. Không có trạng thái lâu dài.

## 2. Giảm trùng lặp không nới kiểm

| Việc | Quyết định đề xuất | Tiết kiệm (ước tính, [ops §6]) | Tệp | Cách lùi |
|---|---|---:|---|---|
| `--no-build` ở [4] | **Làm** — và là **điều kiện** của shard (nhiều `dotnet test` cùng build một `obj/` sẽ tranh khoá 🔶). Build đã xong và đã kiểm mốc ở [2] ✅ (`kiem-tat-ca.ps1:172`) | 10–20 s | `tools/kiem-tat-ca.ps1:246` | bỏ cờ |
| Cache pnpm store | **Bản vá** `actions/cache@v4` với `path` = kết quả `pnpm store path`, khoá `hashFiles('pnpm-lock.yaml')`, chèn trước bước 6b (`ci.yml:126`); `pnpm install --frozen-lockfile` **vẫn chạy** | phần của 20–30 s | bản vá WP-54-ci-patch.md trong docs/ops (tệp mới, chưa có) | người `git revert` |
| Cache `~/.cache/ms-playwright` | **Bản vá** khoá `playwright-${{ runner.os }}-<phiên bản @playwright/test>` (đọc bằng `pnpm --filter @ecommerce/admin-web exec playwright --version`); bước `playwright install --with-deps chromium` (`ci.yml:142`, `:419`) **vẫn chạy** để kiểm tệp + cài apt 🔶 | ~10 s mỗi job | như trên | như trên |
| Build .NET hai lần (bước CI 8 + [2]) | **Giữ** — lần hai cố ý cho kiểm mốc nhị phân [ops §2] | 0 | — | — |
| Bước [26] trùng job `e2e-playwright` | **Giữ** — trùng có chủ đích (một nằm trong check bắt buộc) | 0 | — | — |
| [15] `test-cong-kiem.ps1` (173,4 s) | **Chỉ đo** ở W54-2a: thời gian từng ca (bọc đo quanh từng ca, in bảng). Chỉ đề xuất song song khi có ≥ 60 s ca **không** dùng Docker/cổng chung. **Không** giảm ca | ❓ | `tools/test-cong-kiem.ps1` | — |
| [27] so ảnh (288,6 s) | **Chỉ đo** phân bổ: khởi động Host/Next vs thời gian 27 route; ghi `workers` hiện dùng ❓. **Không** nới ngưỡng (giữ 0), **không** giảm route, **không** cập nhật ảnh chuẩn | ❓ | — | — |

Phương án loại: bỏ bước [26] vì trùng; giảm ca `test-cong-kiem`; tăng ngưỡng so ảnh; bỏ build lần hai — tất cả là nới kiểm (`D-561` ④).

## 3. Tách job `cong-15-buoc` ([16]–[27] sang job 2)

- **Quyết định đề xuất: chưa làm ở W54-2.** Chỉ mở lại khi 3 run CI sau W54-n có trung vị `cong-15-buoc` > **1620 s** (mục 8).
- **Nếu làm (thiết kế để decider/người chọn):**
  - `kiem-tat-ca.ps1` thêm tham số `-Nhom A|B|TatCa` (mặc định `TatCa` = hành vi hôm nay): A = [1]–[15], B = [16]–[27] (B cũng cần build/migrate riêng).
    Mỗi nhóm in `TONG SO BUOC DAT: n` riêng.
  - **Job gom** `needs: [nhom-a, nhom-b]`, `if: always()`, **giữ tên `cong-15-buoc`** ⇒ tên check bắt buộc (`D-422` ④) không đổi. Job gom tải hai artifact,
    chạy `ci-khang-dinh.ps1` ở chế độ gộp: hợp hai log phải đủ **27** bước, mỗi nhóm `exit 0`; một nhóm `result ≠ success` ⇒ job gom **đỏ**.
    🔶 Lý do `if: always()` + tự kiểm `needs.*.result`: job bị bỏ qua vì `needs` đỏ báo trạng thái "skipped", có thể được tính là đạt với check bắt buộc.
  - Đánh đổi: thêm ~300 s chuẩn bị cho job 2 (ước tính theo [ops §1]) ⇒ **tăng phút runner** ~15 %; thời gian tường của check ≈ max(A, B) + job gom
    (ước tính A ~1395 s, B ~970 s theo [ops §4e]).
- **Việc của người:** áp bản vá `ci.yml`; xác nhận trong GitHub Settings rằng required check vẫn là `cong-15-buoc` (job gom) và **không** thêm/bớt check khác.
- **Phương án loại:** tách mà đổi tên check (buộc sửa branch protection — vùng cấm); tách mà bỏ bước khỏi đếm 27.
- **Cách lùi:** `-Nhom TatCa` mặc định giữ hành vi cũ; người `git revert` commit `ci.yml` là về một job.

## 4. Ổn định `next/font`

Sự kiện (ORCH xác minh): ✅ `apps/admin-web/app/layout.tsx` dùng `Inter` từ `next/font/google` (latin + vietnamese, weight 300–700, `display: swap`,
`--font-inter`); ✅ một lần đỏ thật — run `49619804834`, job `e2e-playwright` bước 7 "Build Web Admin", `nextFontGoogleFontLoader`
`TypeError: Cannot read properties of null (reading '1')` (nguồn `docs/nhanh/handover-n263.md`); không tái hiện ở lần sau. Mọi bước build Next
(`ci.yml:135`, `:416`, Dockerfile của job `docker-build` ❓) đều cần mạng tới Google Fonts.

| | (a) `next/font/local` tự host | (b) giữ google + cache `.next/cache` + retry build | (c) kết hợp |
|---|---|---|---|
| Gỡ gốc rễ (phụ thuộc mạng) | **Có** — build không gọi mạng | Không — cache trượt (đổi lockfile) vẫn tải | Có |
| Rủi ro ảnh chuẩn (27 route, ngưỡng 0, `D-331`/`D-332`) | Có, nếu tệp/khai báo khác — kiểm được | Không đổi | Như (a) |
| Che lỗi khác | Không | **Có** — retry cả `pnpm build` che lỗi build thật (trái tinh thần `D-422` ③ "không tăng retry") | Như (b) |
| Giấy phép | 🔶 Inter = SIL OFL 1.1 — kèm `OFL.txt` cạnh tệp font | — | — |
| Kích thước repo | ước tính < 300 KB (woff2 biến thiên, 2 subset) | 0 | ước tính < 300 KB |

- **Quyết định đề xuất: (a)**, với ràng buộc để "0 đổi ảnh":
  1. Lấy **đúng các tệp woff2 mà Google Fonts đang trả** cho cấu hình hiện tại (CSS API, subset latin + vietnamese, trục weight 300–700) — đây là tệp CI đang render
     và đang khớp ảnh chuẩn ở ngưỡng 0 ✅ (run xanh [ops §1]); ghi URL + `sha256` vào chú thích `layout.tsx` hoặc `README` thư mục font.
  2. Khai báo `next/font/local` cùng `variable: '--font-inter'`, `display: 'swap'`, `weight: '300 700'`; ❓ khác biệt `unicode-range` và fallback metric
     (`adjustFontFallback`) giữa loader google và local chưa kiểm — W54-2c đối chiếu CSS sinh ra trong `.next/static/css` trước/sau.
     > **Ghi chú sau triển khai (N281):** cơ chế = `@font-face` thủ công theo `D-593`; lý do: `next/font/local` không có `unicode-range` riêng từng `src`.
     > Preload hai tệp (latin + vietnamese) đã khôi phục bằng `apps/admin-web/app/fonts/preload-inter.ts` (commit `9e0b51b6`).
  3. **Chứng minh:** so ảnh 27 route ở ngưỡng 0, `skipped = 0`, **không** cập nhật tệp nào dưới thư mục ảnh chuẩn (`git diff --stat` thư mục ảnh chuẩn = rỗng)
     trên CI Linux (G6 — Windows đỏ tất yếu ở so ảnh); cộng `pnpm build` trong container chặn mạng sau `pnpm install` ❓ (cách chặn chọn ở W54-2c) để chứng minh
     không còn gọi Google.
  4. Bất kỳ pixel nào đổi ⇒ **không** cập nhật ảnh chuẩn; quay về (b-không-retry): chỉ cache `.next/cache` trong bản vá, và mở lại AQ3.
- **Ai làm:** `apps/admin-web/**` là vùng `fe` (`.claude/scopes.json`) ⇒ hàng mới **W54-2c (`fe`)**; ORCH thêm hàng vào bảng phiên. `ops`/`qa` không sửa `layout.tsx`.
- **Cách lùi:** `git revert` commit W54-2c (một commit: `layout.tsx` + thư mục font + `OFL.txt`).

## 5. Ổn định Chromium

- **Nói thẳng: chưa có sự cố tái hiện.** Trong dữ liệu đã đo không có lần đỏ nào ở bước cài Chromium: run đỏ `50323139350` có bước 8 "Chromium + thu vien he thong"
  **thành công** (17 s) [ops §3]; `cong-15-buoc` bước 6c 18–19 s ở 3 run xanh [ops §1].
- **Quyết định đề xuất:** chỉ cache `~/.cache/ms-playwright` (mục 2), **không** thêm retry. Nếu sau này có log đỏ thật ở bước tải ⇒ retry **có giới hạn (≤ 3 lần) chỉ quanh lệnh
  `playwright install`**, không bao giờ quanh lệnh chạy test — kèm link run đỏ làm căn cứ.
- **Phương án loại:** retry cả job/bước test; `continue-on-error`.
- **TC-23** (`e2e/host-log/tc-23-token-khong-lo.spec.ts:134`, 2,0 phút ≈ hạn chờ của ca): **nghi vấn flake riêng**, ngoài WP-54. Việc của `qa`: mở artifact
  `e2e-bang-chung-558d44d87acbb6cbf3e3078b1d032b8a3ab47ac2` của run `50323139350` (trace + thân lỗi), phân loại assertion hay hết hạn chờ, ghi nợ. **Không** tăng hạn chờ.
- **Cách lùi:** gỡ khối cache trong bản vá.

## 6. Khe `D-422` / `D-496` — danh sách WP chế độ PR gộp

### 6.1 Hiện trạng và số kiểm lại

- ✅ `tools/probe-cong-tai-lieu.ps1:659-663` — `Lay-DanhSachWpXong` chỉ lọc `status = 'xong'` (dòng 661), không xét `loai`.
- ✅ **Kiểm lại "chuỗi thiếu `loai`":** đếm khoá trong 6 tệp `agents/state/phien-*.json` (mỗi khoá một dòng): số `"status"` = số `"loai"` ở **cả 6 tệp**
  (gd3-1 49/49 · gd3-2 41/41 · gd3-3 45/45 · ui-1 61/61 · ui-2 14/14 · wp14 23/23). ⇒ **Hôm nay không có hàng nào thiếu `loai`.**
  "6 tệp" trong [ops §5] là 6 tệp được đếm, không phải 6 tệp thiếu `loai`.
- ✅ Khe còn sót sau khi lọc `dong-wp`: hàng `T-5` của `phien-gd3-3.json:159-161` có `dot = WP-28`, `loai = dong-wp` (đóng nhánh **tài liệu**, `D-561` ③) ⇒
  WP-28 vào danh sách dù chưa có code. Xem AQ5.

### 6.2 Quyết định đề xuất — fail-closed

Sau điều kiện `status` (dòng 661), thứ tự kiểm:

1. Hàng `xong` **không có thuộc tính `loai`** hoặc `loai` rỗng ⇒ trả `Loi` (danh sách rỗng ⇒ cổng **đỏ**) với thông điệp nêu tệp + `id` hàng — cùng khuôn
   fail-closed của nhánh "dot sai định dạng" ngay bên dưới (dòng ~670).
2. `loai` khác `dong-wp` (so **phân biệt hoa thường**, `-cne`) ⇒ `continue`.
3. Phần còn lại giữ nguyên (regex `^WP-\d{1,3}$`, dedupe, sắp xếp).

- **Lý do chọn fail-closed:** nguyên tắc dự án (`CLAUDE.md` §7 "sự kiện mang dữ liệu thì fail-closed"; probe đã fail-closed với `dot` sai); chi phí **0** hôm nay vì không hàng nào thiếu
  `loai` (6.1); phương án "giữ hành vi cũ + cảnh báo" mở lại đúng khe `D-496` cho bất kỳ tệp trạng thái nào thiếu trường — cảnh báo trong log CI không ai đọc.
- **Phương án loại:** điều kiện `if ($hang.PSObject.Properties['loai'] -and …)` của [ops §5] — nhận im lặng hàng thiếu `loai`.
- Cập nhật chú thích hàm (dòng ~636) và chú thích bước [6] của `kiem-tat-ca.ps1:286` ("MOI WP co hang `status=xong`" ⇒ "hàng `dong-wp` xong"); `D-422` ② "hôm nay phải bằng
  WP 16, 17, 18, 22–26, 41–52" được thay bằng tập mới — W54-2b tính lại và ghi số (ops ước 26 WP: 16–26, 28, 31, 41–53).

### 6.3 Ca tự kiểm (`-TuKiem`) + negative control

Thêm vào `Invoke-TuKiem` (`tools/probe-cong-tai-lieu.ps1:960`), fixture thư mục tạm như ca hiện có:

| Ca | Fixture | Kỳ vọng |
|---|---|---|
| K1 | WP-90 chỉ có hàng `xong` loại `doc-gate`, `nguoi`, `code` | WP-90 **không** trong danh sách |
| K2 | WP-91 có hàng `dong-wp` `xong` | WP-91 trong danh sách |
| K3 | hàng `xong` **thiếu `loai`** | `Loi` ≠ rỗng, danh sách rỗng ⇒ PrGop `exit 1` |
| K4 | `loai = "Dong-WP"` (sai hoa thường) | không nhận |
| K5 | mọi tệp không còn `dong-wp` xong | danh sách rỗng ⇒ PrGop `exit 1` |
| K6 | `dong-wp` nhưng `status = dang-lam` | không nhận |

Negative control (`tools/agents/negative-control.ps1`): xoá điều kiện bước 2 của 6.2 ⇒ K1 **đỏ**; xoá bước 1 ⇒ K3 **đỏ**; khôi phục ⇒ xanh; ghi bằng chứng vào testplan. Số ca
`-TuKiem` chỉ tăng (hiện ≥ 49 theo chú thích dòng 66–67). Nếu ca so sánh cứng danh sách `D-407` tồn tại thì cập nhật cùng commit.

- **Vùng ghi:** `tools/probe-*.ps1` thuộc vai **`qa`** (`.claude/scopes.json` `qa.write`), **không** thuộc `ops` (`ops.write` chỉ có `tools/*.ps1` — glob này về hình thức khớp cả `probe-*.ps1`,
  nhưng phân vai `D-422` ② đã giao probe cho `qa`) ⇒ giao **W54-2b (`qa`)**; chú thích dòng 286 của `kiem-tat-ca.ps1` do `ops` sửa ở W54-2a.
- **Cách lùi:** `git revert` commit W54-2b — trở về lọc theo `status`.

## 7. Chia việc W54-2 … W54-5

W54-2 chạm > 5 tệp ở ba vùng vai ⇒ tách ba lát, mỗi lát ≤ 1 phiên. ORCH thêm `W54-2a/b/c` vào bảng phiên (thay `W54-2`).

| Hàng | Vai | Tệp được sửa | DoD (lệnh → exit/số) | Phụ thuộc |
|---|---|---|---|---|
| `W54-2a` | `ops` | `tools/kiem-tat-ca.ps1` (bước [4], chú thích [6]), `tools/ci-khang-dinh.ps1` (cộng dòng `Passed!`), `tools/test-cong-kiem.ps1` (ca cho shard: 1 shard đỏ ⇒ cổng đỏ; tổng `--list-tests` lệch ⇒ đỏ), `docs/ops/WP-54-do-thoi-gian.md` (bảng đo bước 0, [15], [27]), WP-54-ci-patch.md trong docs/ops (tệp mới, chưa có) (bản vá mới: cache pnpm + Playwright) | bước 0 đo xong, ghi số; `pwsh -File tools/kiem-tat-ca.ps1` exit 0 với integration Σ Passed ≥ 825, Failed 0; `pwsh -File tools/test-cong-kiem.ps1` exit 0, số ca tăng; negative control: chèn `Assert.Fail` tạm vào một lớp mỗi shard (G1/G2/G3, §1.3) ⇒ cổng **đỏ**, khôi phục ⇒ xanh; 5 lần liên tiếp xanh (1.5); lợi thực ≥ ngưỡng AQ4, nếu không ⇒ để `-SoShardSongSong 1` và ghi số | W54-1 + `D-xx` của AQ4 |
| `W54-2b` | `qa` | `tools/probe-cong-tai-lieu.ps1` (6.2, 6.3), `test/eCommerce.IntegrationTests/<ShardBaoPhu>Tests.cs` (1.3 #2), WP-54-testplan.md trong docs/tests (tệp mới) | `pwsh -File tools/probe-cong-tai-lieu.ps1 -TuKiem` exit 0, số ca ≥ 49 + 6; negative control 6.3 đỏ→xanh có bằng chứng; test bảo vệ: thêm lớp tạm với collection lạ ⇒ đỏ | W54-1 + `D-xx` của AQ1/AQ5; chạy **sau** W54-2a nếu test bảo vệ đọc quy tắc shard của 2a |
| `W54-2c` | `fe` | `apps/admin-web/app/layout.tsx`, thư mục font mới dưới `apps/admin-web/` + `OFL.txt` | `pnpm lint` · `pnpm typecheck` · `pnpm test` · `pnpm build` exit 0 (trong `apps/admin-web`); so ảnh 27 route ngưỡng 0, `skipped = 0`, 0 tệp ảnh chuẩn đổi — **trên CI Linux** (dispatch `ci.yml` trên nhánh WP); build chặn mạng xanh | W54-1 + `D-xx` của AQ3; độc lập 2a/2b |
| `W54-n` | người | `.github/workflows/ci.yml` theo WP-54-ci-patch.md trong docs/ops (tệp mới, chưa có), **một commit riêng** | diff = đúng bản vá | W54-2a |
| `W54-4` | `qa` → `rev` | `docs/tests/**`, WP-54-review.md trong docs/reviews (tệp mới) | F4: mọi thay đổi có ca + negative control; F5 `VERDICT: PASS`, P1 = 0 | W54-n, W54-2b, W54-2c |
| `W54-5` | `ops` · ORCH | `docs/ops/WP-54-do-thoi-gian.md` (§ sau) | G6 `kiem-tat-ca.ps1 -DayDu` CI Linux exit 0, 27/27; bảng đo mục 8 | W54-4 |

Thứ tự: `W54-2a` ∥ `W54-2c` (khác vùng, khác tệp) → `W54-2b` → `W54-n` → `W54-4` → `W54-5`. Gọi vai **lần lượt** khi cùng cây làm việc (bài học hook báo ghi ngoài vùng giả).
Không lát nào sửa `eCommerce.slnx`, `Directory.Packages.props`, `pnpm-lock.yaml`.

## 8. Mục tiêu và cách đo

- **Trước:** trung bình `cong-15-buoc` = **2068 s** (3 run xanh 50537215517 / 50391479749 / 50316288075, [ops §1]) = 76,6 % trần 45 phút.
- **Mục tiêu:** ≤ **1620 s** (60 % của 2700 s) ⇒ giảm ≥ 448 s.
- **Phương pháp sau:** ≥ 3 run CI xanh **sau W54-n** (ưu tiên `schedule` + 1 PR, cùng loại sự kiện như bảng trước), lệnh
  `gh api repos/{owner}/{repo}/actions/runs/<id>/jobs` lấy `completed_at − started_at` của job `cong-15-buoc`; kèm bảng 27 bước từ `gate.log`
  (cùng cách [ops §2]) để quy phần giảm về đúng bước. Báo **trung vị và max**, không chỉ trung bình.
- **Đạt:** trung vị ≤ 1620 s **và** max ≤ 1755 s (65 %), 27/27 bước, số ca unit/integration/visual không giảm, không bước nào bị nới.
- **60–66 % (1620–1782 s):** chưa đạt ⇒ mở AQ2 (tách job theo mục 3) ở chuỗi kế tiếp; WP-54 vẫn đóng được nếu decider chấp nhận "đạt một phần" và ghi `D-xx`.
- **> 66 %:** shard không hiệu quả trên runner thật ⇒ ghi nguyên nhân (nproc/RAM), đề xuất tách job là đòn chính.

## 9. Câu hỏi mở cho `decider`

| Mã | Câu hỏi | Khuyến nghị (đứng đầu) | Phương án khác | Lý do |
|---|---|---|---|---|
| `WP-54-AQ1` | Hàng `xong` thiếu `loai` trong `phien-*.json`? | **fail-closed (`Loi` ⇒ đỏ)** | giữ hành vi cũ + cảnh báo | 0 hàng thiếu hôm nay (6.1); cảnh báo mở lại khe `D-496` |
| `WP-54-AQ2` | Tách job `cong-15-buoc` ngay ở W54-2? | **Không — chỉ khi 3 run sau W54-n có trung vị > 1620 s**; nếu tách thì job gom giữ tên `cong-15-buoc` | tách ngay | Tách tăng phút runner và chạm required check (người); shard chưa đo |
| `WP-54-AQ3` | `next/font`? | **(a) `next/font/local` với đúng tệp Google đang trả + chứng minh 0 đổi ảnh; đổi ảnh ⇒ lùi (b) không retry**. _Ghi chú N281: cơ chế = `@font-face` thủ công theo `D-593`; lý do: `next/font/local` không có `unicode-range` riêng từng `src`; preload hai tệp đã khôi phục bằng `apps/admin-web/app/fonts/preload-inter.ts` (commit `9e0b51b6`)._ | (b) cache + retry; (c) kết hợp | Gỡ gốc rễ phụ thuộc mạng; retry build che lỗi thật |
| `WP-54-AQ4` | Ngưỡng áp shard? | **Lợi thực cục bộ ≥ 200 s + 5 lần liên tiếp xanh** | ≥ 100 s; luôn áp | Dưới 200 s không đủ đưa 2068 s về gần 1620 s, mà thêm độ phức tạp |
| `WP-54-AQ5` | Hàng `T-5` (`dong-wp`, `WP-28`, chỉ tài liệu) đưa WP-28 vào danh sách PR gộp? | **Giữ** — `tich-hop/gd3-3` thật sự chứa thay đổi tài liệu WP-28 chưa ký; `MergeMain` đỏ tới khi ký là đúng nghĩa; ghi rõ trong `D-xx` | đổi `loai` của `T-5`; lọc thêm theo mẫu `id` | Lọc theo `id` giòn; đổi `loai` sửa lịch sử trạng thái |
| `WP-54-AQ6` | Chromium: thêm retry tải ngay? | **Không** — chỉ cache; retry ≤ 3 quanh `playwright install` khi có log đỏ thật | thêm retry phòng ngừa | Chưa có sự cố tái hiện (mục 5) |

## 10. Đường lùi tổng

Tệp này chỉ là tài liệu: `git rm docs/inbox/WP-54-arch.md` (một commit). Mỗi lát W54-2a/b/c và bản vá W54-n lùi độc lập bằng `git revert` commit của nó
(mục 1.6, 2, 3, 4, 6.3); shard (G1/G2/G3) còn có công tắc `-SoShardSongSong 1` (cùng ba filter, tuần tự) không cần revert. Không migration, không secret, không đổi branch protection.

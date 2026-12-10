# Doc review — WEB-001 UI admin: khung, đăng nhập, menu, phân quyền (delta v1.11 → v1.12, `D-436`/`D-437` — WP-53)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.12 chưa commit, 3744 dòng) — so với `HEAD` (v1.11, commit `4c02832`) bằng `git diff HEAD --` |
| Ngày · vòng | 10/12/2026 · vòng 4 (vòng 3 cùng ngày: DOC-OK, 0 P1 · 2 P2 · 4 P3 #20–#25; vòng 2: DOC-OK; vòng 1: DOC-CHANGES) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Kiểm **nhanh trên delta** theo yêu cầu ORCH: toàn bộ `git diff HEAD` của tài liệu (15 hunk, 36 dòng đổi: dòng 11, 91, 97, 150, 168–169, 612, 652–653, 667–668, 767, 799, 874, 908, 915, 948, 960–961, mỗi hunk kèm 3 dòng ngữ cảnh) + đọc lại nguyên văn dòng 13–30 (banner LỊCH SỬ), 648–669 (§10.4.3 `D-435`), 940–962 (§15.4, §15.5). Grep toàn văn 3744 dòng: `-- --Logging`, `mọi category`, `Default=Trace`, `appsettings.json:38-43`, `chưa có trong code`, `lượt E2E thứ hai`, `reuseExistingServer`, `G3`/`D-438`. `docs/nhanh/decisions.md` dòng 464–466 (`D-436`…`D-438`, nguyên văn); `git diff` của `docs/agents/hang-doi-xem-lai.md` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 ("KET QUA: DAT": 16/16 heading, 32/32 BR có test, mục đối chiếu Nhanh dòng 3734, §15 còn 7 dòng `Open`) · `npm --prefix tools run check:mermaid` → exit 0, 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → exit 1, **1** tham chiếu chết `docs/nhanh/handover-n204.md` từ `decisions.md` (dòng `D-438`) — handover chưa viết, ORCH đã báo trước, **không** tính là lỗi tài liệu |

Trọng tâm vòng 4: (1) #20–#25 của vòng 3 đã đóng thật chưa; (2) delta áp `D-436`/`D-437` có đúng và đủ mục "📌 BA" không, có sinh
mâu thuẫn mới không; (3) mọi dòng dẫn code/cấu hình mới trong delta có thật không; (4) `D-438` có chạm tài liệu không.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep các cụm của bản cũ (`-- --Logging`, `Default=Trace`, `mọi category`, `appsettings.json:38-43`, `lượt E2E thứ hai`): còn ở dòng 908 (đề Q19 — câu hỏi lịch sử, cột chốt đã trỏ `D-436`/`D-437`), 948 (dạng `dotnet run -- --Logging:…` đúng `D-436` ①(2); `Default=Trace` chỉ là phần tử đầu của tập), 960 (hàng v1.11 lịch sử). So NFR-015 §1 dòng 97 ↔ §13 dòng 767 ↔ `TC-23` dòng 799 ↔ §15.4 #7 dòng 948 (tập khoá, hai tệp thực nạp, dạng DLL không `--`, đối chứng dương): khớp. §3 sơ đồ dòng 150 + hàng 3/3a ↔ §1 bước 4 ↔ §4.1: khớp. `chưa có trong code` (19 dòng): về `eCommerce.Web` chỉ còn trong banner LỊCH SỬ (dòng 14–27) và các chỗ đã gắn nhãn 📜 (91, 874, 915); còn lại là Account/theme/menu/mã lỗi đề xuất — đúng | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | Đối chiếu từng mục "📌 BA" của `D-436` (NFR-015 §1+§13, `TC-23` (b), §15.4 #7 theo ①(1)–(4), nơi đo ①(5)) và `D-437` (`TC-23` tên cấu hình, hai lượt, tệp log, tiền điều kiện tài khoản, bỏ `-- --…` cho DLL; NFR-015 trỏ cơ chế) — đủ. Code/cấu hình: đồ thị (dòng `graph:` dưới) + `sed` các tệp JSON/PS1/YAML (không phải ký hiệu đồ thị) | 0 phát hiện (ghi chú cho ORCH ở cuối mục "Không kiểm được") |
| D3 cơ chế thực thi | NFR-015/BR-020 lượt 2 → `TC-23` (b)(i) tập đè ⊇ tập đọc độc lập, (b)(ii) đối chứng dương; chạy ở đâu → script `e2e` → `tools/e2e.ps1:101` (`& pnpm --filter '@ecommerce/admin-web' e2e`, lấy `$LASTEXITCODE`) → CI job `e2e-playwright` bước 9 `tools/e2e.ps1` (`.github/workflows/ci.yml:418-421`); `D-435` (ii) → tập quét có khẳng định không rỗng | 2 phát hiện (#26, #27) |
| D4 SQL / lệnh chạy được | Không có khối `sql`. Lệnh mới (Host DLL với tập `--Logging:…=Trace`, script `e2e` hai lượt, `Dat-CoBuocDoiMatKhau -TaiKhoan`) **chưa chạy** — khởi Host/Playwright/ghi DB dev ngoài quyền DOCREV; đã kiểm tĩnh chữ ký hàm `tools/nen-tang.ps1:356-389` | 1 phát hiện (#26 — lệnh mẫu thiếu tham số bắt buộc) |
| D5 test/probe/tệp có thật | `appsettings.json:38-44` (khối `Logging`, `Default`/`Microsoft.AspNetCore`/`…Database.Command`) ✅ · `appsettings.Development.json:15-22` (`Volo.Abp: Information` dòng 18) ✅ · cả hai tệp có trong `bin/Debug/net10.0` ✅ · `Properties/launchSettings.json` hai profile `Development` (dòng 7, 15) ✅ · `playwright.config.ts:22` `HOST_BIN`, `:25` `testDir: "./e2e/tests"`, `:71-75` env, `:72` Development ✅ (graph) · `.gitignore:96` = `apps/admin-web/e2e/.run/` ✅ · `package.json:13` `"e2e": "playwright test"` ✅ · `tools/nen-tang.ps1:356-389` có `-TaiKhoan` (`:361`, mặc định `ADMIN`) ✅ · `components/login/LoginForm.tsx` ✅ (graph), `app/login/` chỉ `page.tsx` ✅ · `src/eCommerce.Web/Program.cs` 30 dòng ✅ · `vitest.config.ts` include `test/**`, `lib/**` ⇒ spec `e2e/host-log/*.spec.ts` không bị Vitest nhặt ✅ · `playwright.host-log.config.ts` ghi "kế hoạch — chưa có" (đúng: không tồn tại) | 0 phát hiện |
| D6 nhãn tin cậy | `TC-23` "🔶 chưa xác minh API" cho đặt cờ tài khoản thử (đúng `D-437` ①(5)); §15.4 #7 "🔶 suy luận, chưa chạy" giữ; `D-437` ghi 🔶 hai điểm chưa chạy (dừng cây tiến trình webServer trên Windows giữa hai lượt; đặt biến lượt chạy được trên cả hai hệ) mà `TC-23` không mang theo | 1 phát hiện (#28) |
| D7 14 quy tắc + đối chiếu Nhanh | #1 BR-020 kiểm chứng được qua `TC-23` (a)/(b) · #2 NFR-015 ngưỡng 0 + cách đo + nơi chạy (G6/CI) · #3 guard §3 #3/#3a phạm vi nhánh rõ · #10 · #11–#14 mermaid PASS (nhãn §3 dòng 150 không `;`, không `<…>`) · §15.1 Q19 trỏ `D-436`/`D-437` · mục "Đối chiếu mô hình Nhanh" không đổi, máy PASS | 0 phát hiện |

Truy vấn đồ thị vòng 4 (bắt buộc cho kết luận về code thật):

- `graph: mcp__codegraph__codegraph_explore "apps/admin-web/playwright.config.ts webServer HOST_BIN testDir; apps/admin-web/components/login/LoginForm.tsx"` → `playwright.config.ts:22` `HOST_BIN = …/src/eCommerce.HttpApi.Host/bin/Debug/net10.0`, `:25` `testDir: "./e2e/tests"`, `:62-78` webServer Host `dotnet eCommerce.HttpApi.Host.dll` `reuseExistingServer: true`, env `:71-75` (`ASPNETCORE_ENVIRONMENT: "Development"` `:72`), `stdout: "pipe"`; `LoginForm.tsx:1-76` là component màn đăng nhập dưới `components/login/` — khớp tiền lệ dẫn ở §10.4.3 (2) và mọi dòng dẫn của `TC-23`.
- Cấu hình/script không phải ký hiệu đồ thị (`appsettings*.json`, `launchSettings.json`, `.gitignore`, `package.json`, `tools/nen-tang.ps1`, `tools/e2e.ps1`, `ci.yml`, `vitest.config.ts`) — đọc bằng `sed`/`cat`, số dòng ghi ở D5.
- Vòng 3 (giữ để đối chiếu): `codegraph_explore` cho `HttpApi.Host/Program.cs` (`CreateBuilder(args)` dòng 11, không Serilog/`AddFilter`) và `middleware.ts` + `Link.tsx` (`asChild ? Slot : "a"`).

## Phát hiện

Vòng 4: **0 P1 · 0 P2 · 3 P3** — #20–#25 của vòng 3 đều đã đóng (bảng "Vòng trước"); #26–#28 mới, đều ở `TC-23` (phần thêm theo `D-437`).

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 26 | P3 | `TC-23` dòng 799, cột "Dữ liệu/tiền điều kiện" (`Dat-CoBuocDoiMatKhau -TaiKhoan «user»`) | Lệnh mẫu không chạy được nguyên văn: `-Bat` là tham số **bắt buộc** (`tools/nen-tang.ps1:358` `[Parameter(Mandatory)][bool]$Bat`) ⇒ gọi từ `globalSetup` không có `-Bat $true` thì `pwsh` hỏi tương tác/ném lỗi; và hàm so `"NormalizedUserName" = '$TaiKhoan'` (`:368`) nên `«user»` phải là tên chuẩn hoá (chữ hoa), truyền email thường ⇒ `count ≠ 1` ⇒ ném lỗi (`:386-388`). Fail-closed (đỏ), không xanh giả. | Ghi đúng lệnh: `. tools/nen-tang.ps1; Dat-CoBuocDoiMatKhau -Bat $true -TaiKhoan «NORMALIZED_USERNAME»` (giá trị `NormalizedUserName` của tài khoản thử). |
| 27 | P3 | `TC-23` dòng 799 ("tạo/đặt cờ trong `globalSetup` của cấu hình riêng") | Lượt 1 đi hết luồng đổi mật khẩu ⇒ mật khẩu tài khoản thử đã đổi; lượt 2 (và mọi lần chạy `pnpm e2e` sau trên DB dev `ecommerce`, nơi tài khoản còn tồn tại) chạy lại `globalSetup` chỉ "tạo/đặt cờ" thì đăng nhập bằng "mật khẩu hiện tại" sẽ sai ⇒ `TC-23` đỏ vì lý do không liên quan lộ token (dễ bị "sửa" bằng cách nới test). | Ghi rõ `globalSetup` mỗi lượt **đặt lại** mật khẩu hiện tại đã biết (hoặc xoá-tạo lại tài khoản thử) **rồi** bật cờ; mật khẩu mới đánh dấu khác nhau giữa hai lượt. |
| 28 | P3 | `TC-23` dòng 799 (biến lượt "vd `TC23_LUOT=1\|2`", "cây tiến trình Host dừng hết sau mỗi lượt", `reuseExistingServer: false` cho cả Next) | `D-437` ①(4) và ③ ghi 🔶 **chưa chạy**: đặt biến lượt chạy được trên cả Windows (pnpm chạy script qua `cmd`) lẫn Linux CI, và dừng cây tiến trình webServer trên Windows giữa hai lượt; `TC-23` chép cơ chế mà bỏ hai lưu ý đó. FE làm theo nguyên văn `TC23_LUOT=1 playwright test …` trong `package.json` ⇒ đỏ trên máy dev Windows, xanh trên CI — lệch giữa hai nơi đo. | Mang lưu ý 🔶 của `D-437` vào `TC-23`: cách đặt biến phải chạy trên cả hai hệ (vd hai script con hoặc chọn lượt qua `--project`), và cây tiến trình **cả** Host lẫn Next dừng hết giữa hai lượt — FE đo trên cả hai hệ, ghi vào testplan. |

## Thay đổi quy phạm so với v1.11 (đối chiếu `D-xx`)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # | Thay đổi | Vị trí trong v1.12 | `D-xx` đỡ? | Ghi chú |
|---|---|---|---|---|
| Q17 | Lượt 2 đè **mọi** khoá `Logging:LogLevel:«cat»` / `Logging:«Provider»:LogLevel:«cat»` của `appsettings.json` + `appsettings.«Env».json` trong thư mục nội dung Host thực chạy (+ `Default`), tập tính từ tệp lúc chạy; sửa câu sai "đè `Default` là đè mọi mức" | NFR-015 §1 dòng 97, §13 dòng 767; `TC-23` dòng 799; §15.4 #7 dòng 948; §10.4.2 dòng 612; Q19 dòng 908 | **Có** — `D-436` ①(1)(2) | Tập "hôm nay" (`Default`, `Volo.Abp`, `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore.Database.Command`) khớp hai tệp |
| Q18 | `TC-23` (b): bỏ khẳng định "`Default=Trace`", thay (i) tập đè ⊇ tập spec đọc độc lập, (ii) đối chứng dương (≥ 1 dòng `trce`/`dbug` + dấu vết hai lời gọi `/connect/token`) | `TC-23` dòng 799; NFR-015 §13 | **Có** — `D-436` ①(3) | Mẫu dấu vết "QA đo rồi ghi vào đây" — còn trống, đúng `D-436` |
| Q19 | §15.4 #7 lượt 1 nạp **cả** `appsettings.Development.json`; ghi tập khoá + tham số cạnh số đo; nơi đo = DB tạm có rào | §15.4 #7 dòng 948 | **Có** — `D-436` ①(4)(5) | Rào (a)–(e) dẫn sang `D-436`, không chép lại — chấp nhận được |
| Q20 | `TC-23` chạy bằng `apps/admin-web/playwright.host-log.config.ts` (kế hoạch), hai lượt, spec ngoài `testDir`, Host + Next `reuseExistingServer: false`, log Host ra tệp dưới `e2e/.run/host-log/`, nối vào script `e2e` ⇒ `tools/e2e.ps1` ⇒ G6/CI; tiền điều kiện tài khoản thử riêng có cờ, không đổi mật khẩu `admin`; bỏ `-- --…` cho DLL | `TC-23` dòng 799; NFR-015 §1/§13 | **Có** — `D-437` ①(1)–(5) | Thiếu lưu ý 🔶 + lệnh mẫu chưa đúng ⇒ #26–#28 |
| Q21 | §3 sơ đồ + hàng 3/3a chỉ cho nhánh BFF grant `password`; nhãn lịch sử ở §1 Pre-Condition, §14.4 DoR, §15.2 F1; tách hàng v1.11 N202/N203; tập quét `D-435` (2)/(ii) + khẳng định không rỗng | dòng 150, 168–169, 91, 874, 915, 960, 652–653, 667–668 | Làm rõ (P3 vòng 3), không quy phạm — căn cứ `D-430` ②(ii), `D-435` | — |

Không đổi: văn BR, số BR (24), số TC (32). `D-438` không chạm tài liệu (grep `G3`/`D-438`/`W53-2`: chỉ ở hàng §15.5 v1.12) — đúng như hàng lịch sử ghi.

## Không kiểm được

- D4: lệnh Host DLL với tập `--Logging:…=Trace`, phép đo §15.4 #7 trên DB tạm, script `e2e` hai lượt và `Dat-CoBuocDoiMatKhau -TaiKhoan` **chưa chạy** — khởi Host/Playwright, tạo/xoá DB, ghi DB dev đều ngoài quyền DOCREV. Không có khối `sql`.
- Biến môi trường `Logging__*` kế thừa từ tiến trình cha và user-secrets: `D-436` ①(2) đòi đè cả `Logging__*` nếu có; `TC-23` (b)(i) chỉ so với khoá đọc từ hai tệp. Đã kiểm: Host csproj **không** có `UserSecretsId` (grep 0); CI không đặt `Logging__*`. Rủi ro còn lại chỉ ở máy dev đặt biến tay — không thành phát hiện.
- Tập quét `D-435` (2) không phủ component dùng riêng cho màn đặt **ngoài** `components/login/` (vd `components/auth/`) — thấp, chấp nhận theo cách BA chọn; ghi để `rev` để ý khi review code `W53-3`.
- Ghi chú cho ORCH (không phải lỗi tài liệu, DOCREV không sửa dòng `D-xx`): `D-437` ①(3) dẫn "đã gitignore theo `playwright.config.ts:44`" — dòng đó là reporter; nguồn đúng là `.gitignore:96` (tài liệu đã dẫn đúng).
- Dòng ngoài các hunk và ngoài các đoạn đọc lại ở mục "Đã đọc": không đọc lại vòng này.

## Vòng trước (chỉ vòng 3)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng 3 (10/12/2026, delta v1.10 → v1.11): DOC-OK — 0 P1 · 2 P2 · 4 P3 (#20–#25). Vòng 2: DOC-OK (#10–#19 đóng ở vòng 3). Vòng 1: DOC-CHANGES (#1–#9 đóng ở vòng 2).

| # vòng 3 | Trạng thái | Mức lúc đó | Vấn đề vòng 3 (tóm tắt) | Bằng chứng đóng (vòng 4) |
|---|---|---|---|---|
| 20 | đã đóng | P2 | Lượt 2 không đè khoá cụ thể hơn `Default` (`Volo.Abp: Information` của `appsettings.Development.json:18`) | `D-436` áp ở NFR-015 dòng 97/767, `TC-23` dòng 799, §15.4 #7 dòng 948: tập = mọi khoá thực nạp tính từ tệp; câu sai được gọi tên là sai; `TC-23` (b)(i)(ii) thay khẳng định `Default=Trace` |
| 21 | đã đóng | P2 | `TC-23` (b) không có cơ chế chạy trong harness E2E | `D-437` áp ở `TC-23` dòng 799: cấu hình riêng, hai lượt, Host tiến trình mới, log ra tệp, nối script `e2e` ⇒ `tools/e2e.ps1:101` ⇒ CI `ci.yml:418-421`; vế (a) dùng cùng đường đọc log. Chi tiết còn sót ⇒ P3 mới #26–#28 |
| 22 | đã đóng | P3 | §3 hàng 3/3a gắn `changePasswordToken` vào luồng PKCE | Sơ đồ dòng 150 + hàng 3/3a dòng 168–169 chỉ cho nhánh BFF grant `password` (`D-430`) |
| 23 | đã đóng | P3 | Ba chỗ còn khẳng định "`eCommerce.Web` chưa có trong code" | Dòng 91, 874 (bỏ ✅, thành 📜), 915 gắn nhãn lịch sử 13/10/2026; grep: phần còn lại nằm trong banner LỊCH SỬ dòng 14–27 |
| 24 | đã đóng | P3 | Hàng v1.11 nói "không đổi BR/mã lỗi…" trong khi có thay đổi quy phạm | Dòng 960 tách N202 (làm rõ) / N203 (quy phạm `D-433`…`D-435`) |
| 25 | đã đóng | P3 | Phạm vi quét tĩnh `D-435` (ii) không có glob | Dòng 652–653 + 667–668: tập quét = `app/login/change-password/**` ∪ `components/login/ChangePassword*` ∪ tệp `components/login/` được import; khẳng định không rỗng (chứa `page.tsx`) |

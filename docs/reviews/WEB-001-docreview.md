# Doc review — WEB-001 UI admin: khung, đăng nhập, menu, phân quyền (phần `D-424` ② — WP-53)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.10, 3702 dòng) |
| Ngày · vòng | 10/12/2026 · vòng 2 (vòng 1 cùng ngày: DOC-CHANGES, 0 P1 · 6 P2 · 8 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–923 (§0–§15 toàn văn, gồm mọi mục BA đổi: header, §1, §3 #3a, §6.3, §10.4.2/.3/.5, §11, §12, §13, §14.1, §15.1, §15.4 #7, §15.5) + dòng 3688–3702 (mục "Đối chiếu mô hình Nhanh"); `docs/nhanh/decisions.md` dòng 454, 457–460 (`D-426`, `D-429`…`D-432`). §16–§99 (nhật ký Razor 15–17/10/2026) không đổi từ vòng 1, không đọc lại |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 32/32 BR có test, mục đối chiếu Nhanh dòng 3692, "§15 còn 7 dòng Open" = Q1–Q3, Q5–Q8 thuộc Razor) · `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi, exit 0 · `kiem-link-tai-lieu.ps1` → exit 0 |

Trọng tâm vòng 2: (1) 6 P2 của vòng 1 (#1–#6) đã hết thật chưa; (2) chỗ BA sửa (v1.9 + v1.10, áp `D-426`…`D-432`) có sinh mâu thuẫn mới
với phần còn lại hoặc với `D-424`…`D-432` không.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep "xoá"/"giữ token"/`0021`/`0023`/"Lỗi kết thúc"/`Q1[0-7]`/`launchSettings`/"log" trên §1–§15; so BR-021 ↔ §3 #3a ↔ §6.3 ↔ §10.4.2 ↔ §10.4.3 ↔ §10.4.5 ↔ §12 ↔ `TC-25`; so BR-020 ↔ NFR-015 ↔ `TC-23` ↔ §15.4 #7 | 1 phát hiện (#18). Hành vi xoá cookie sau `0021`/`0023` nay **một** nghĩa ở 8 chỗ; Q12 không còn khuyến nghị `launchSettings.json` |
| D2 chéo tài liệu / code / D-xx | đọc `D-429` ① (a)(e), `D-431` ①, `D-432` ①(1)–(5) và từng mục "📌 BA" đối chiếu thân tài liệu; code bằng đồ thị (dòng `graph:` dưới đây) + `Read` các tệp `.ps1`/`appsettings.json` (đồ thị không đánh chỉ mục) | 0 phát hiện mới. `D-431` 4 bước khớp §11; `D-432` (1)–(5) khớp §10.4.5/§3 #3a/§6.3/§12/`TC-25` (a)–(d); `D-429` ① (e) khớp BR-021 |
| D3 cơ chế thực thi | BR-019…024 + BR-008 → ca đỏ; kiểm từng ca có tái hiện được không | 1 phát hiện còn từ vòng 1 (#10) + 1 mới (#17) |
| D4 SQL chạy được | không có khối `sql`; lệnh §11 (DbMigrator Development, `Dat-CoBuocDoiMatKhau -Bat $true`, `kiem-tat-ca.ps1 -DayDu`, `kiem-db.ps1`) **chưa chạy**: ghi vào DB dev / chạy cổng đầy đủ — ngoài quyền DOCREV | 0 phát hiện (xem "Không kiểm được") |
| D5 test/probe/tệp có thật | `apps/admin-web/middleware.ts:31-33` ✅ (graph) · `src/eCommerce.DbMigrator/Program.cs:98-101` ✅ (graph) · `IdentityDataSeedContributor.cs:140` `LogInformation` ✅, `:136-154` ✅ (graph) · `src/eCommerce.HttpApi.Host/appsettings.json:38-43` khối `Logging` ✅ (`Read`) · `tools/kiem-db.ps1:305-316` nhóm ② ✅ (`Read`) · `tools/kiem-tat-ca.ps1:515-522` BƯỚC 5 `kiem-db` trước `:578` BƯỚC 8 ✅ (grep) · `tools/nen-tang.ps1:461-468` ❌ là `BatLai-CoDoiMatKhau`, không phải `Dat-CoBuocDoiMatKhau` (`:356`) · `WEB-001-Q15`/`Q16`/`Q17` nay có ở §15.1 ✅ | 1 phát hiện (#15) |
| D6 nhãn tin cậy | §10.4.3 "🔶 chưa tra lại" nguồn Next 15 `cookies` — đúng nhãn; §15.4 #7 log Host "🔶 suy luận, chưa chạy" — đúng nhãn | 0 phát hiện mới |
| D7 14 quy tắc + đối chiếu Nhanh | #1 BR kiểm chứng được · #2 NFR-015 ngưỡng 0 + cách đo · #3 guard sai §3 #3a có hành vi cho `0020`/`0021`/`0022`/`0023` · #10 mục không áp dụng có lý do · #11–#14 mermaid PASS (sơ đồ §10.4.2 đổi ghi chú, không `;`, không `<…>`) · mục "Đối chiếu mô hình Nhanh" hàng `D-12` nay nhắc `D-430`, `TC-28a`/`TC-28b`, hạn · §15.1 Q10–Q17 đổi trạng thái theo `feature-doc-rules` §5 | 2 phát hiện (#16, #19) |

Truy vấn đồ thị vòng 2 (bắt buộc cho kết luận về code thật):

- `graph: mcp__codegraph__codegraph_explore "apps/admin-web/middleware.ts middleware config matcher auth redirect /login"` → `middleware` (`middleware.ts:8-29`) **chỉ** đổi link kiểu Nhanh `?businessId=` (308), không kiểm phiên, nhánh thường `NextResponse.next()` :12-14; `config.matcher` :31-33 `/((?!api|_next/static|_next/image|favicon.ico).*)` phủ cả `/login` lẫn `/login/change-password`; server action `login` `app/login/page.tsx:17-36`, `LoginPage` Server Component `force-dynamic` :15 — khớp bảng điểm xoá §10.4.3; dùng cho #19.
- `graph: mcp__codegraph__codegraph_explore "IdentityDataSeedContributor BatBuocDoiMatKhauAsync _logger LogInformation; src/eCommerce.DbMigrator/Program.cs Main AbpApplicationFactory"` → `IdentityDataSeedContributor.cs:140` là `_logger.LogInformation` (khớp §11 "như `:140`"), `:143` đọc `ASPNETCORE_ENVIRONMENT`, `:145-154` `Console.Error`; `Program.cs:61-64` `AbpApplicationFactory.CreateAsync`, `:98-101` chú thích "app console không đăng ký logging provider nào" — khớp §11 + `TC-21` (đóng #4).
- Vòng 1 (giữ để đối chiếu): `codegraph_explore "apps/admin-web/lib/auth.ts requestToken authorize AUTH_SECRET Credentials"`, `"IdentityDataSeedContributor … ASPNETCORE_ENVIRONMENT"`, `"apps/admin-web/app/login/page.tsx login LoginPage LoginForm.tsx apps/admin-web/middleware.ts"`, `"eCommerce.HttpApi.Host Program.cs Serilog MinimumLevel Override OpenIddict logging configuration"`.

## Phát hiện

Vòng 2: **0 P1 · 0 P2 · 10 P3** (5 P3 còn từ vòng 1 — #10–#14, mục không nằm trong changedSections trừ #10/#14 nằm ở mục có đổi; 5 P3 mới — #15–#19).

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 10 | P3 | `TC-24` (b), dòng 763 (còn từ vòng 1) | Vẫn "(a)(b) Host từ chối ⇒ `302 /login` + `0020`": token quá hạn không tái hiện được qua Host vì cookie `Max-Age` = `exp` = min(hạn token, 600 s) (§10.4.3 dòng 614) ⇒ cookie/JWE hết trước, BFF trả `0020` mà **không** gọi Host. | Tách (b1) JWE quá `exp` ⇒ `0020`, **0** lời gọi Host; (b2) Host từ chối token còn hạn (giả lập `fetch`) ⇒ `0020` + `Set-Cookie` xoá. |
| 11 | P3 | §1 Basic Flow bước 4 (dòng 89); §4.1 `alt` (dòng 197–198) (còn từ vòng 1, mục không đổi) | Màn đổi mật khẩu BFF §10.4 (`changePasswordToken` qua grant `password`) vẫn gắn vào luồng `authorization_code` + PKCE qua trang Account của Host; với PKCE BFF không nhận `changePasswordToken` (`D-430` ② (ii)). | Ghi §10.4 chỉ áp cho BFF dùng grant `password` (ngoại lệ `D-430`); luồng PKCE trỏ sang trang Account của Host. |
| 12 | P3 | §6.3 dòng 365–366 + ghi chú dòng 377–378 (còn từ vòng 1, dòng không đổi) | `WEB-001` dùng `eCommerce:Web:0001`/`0002` trong khi ghi chú nói `0001`–`0004` đã dùng ở `WEB-002` ⇒ một mã hai nghĩa (cả hai còn "đề xuất"). | Chuyển `0001`/`0002` của `WEB-001` sang dải chưa dùng (vd `0030`+), sửa BR-010, §3 #5, §7.4, §12, `TC-18`. |
| 13 | P3 | Header dòng 6; banner dòng 14–23 (còn từ vòng 1) | "`src/eCommerce.Web` chưa có trong code" — `src/eCommerce.Web/Program.cs` tồn tại (graph vòng 1 và vòng 2: namespace `eCommerce.Web` import `eCommerce.Observability`). | Gắn nhãn LỊCH SỬ (13/10/2026) cho banner hoặc sửa câu hiện trạng. |
| 14 | P3 | §10.4.3 dòng 615 ("**Đặt** cookie ở server action đăng nhập …") (còn từ vòng 1) | Vẫn không nêu kênh đưa `changePasswordToken` từ `authorize` (`lib/auth.ts:49-77`, chạy bên trong `signIn`) về server action `login` (`page.tsx:28-35`); kênh lỗi mặc định Auth.js v5 Credentials là `code`, có thể vào URL redirect ⇒ rủi ro BR-020 (`TC-23` bắt được, nhưng thiết kế nên chặn trước). | Ghi: truyền trong tiến trình (lỗi riêng bắt ở `catch` của `login`), **cấm** truyền qua `code`/query/`redirectTo`. |
| 15 | P3 | §11 dòng 671 ("một cửa `D-56` ②, `tools/nen-tang.ps1:461-468`") | Dòng dẫn trỏ `BatLai-CoDoiMatKhau` (wrapper :461-469), không phải hàm được gọi trong lệnh `Dat-CoBuocDoiMatKhau` (định nghĩa `tools/nen-tang.ps1:356`, `-Bat` bắt buộc :358). Bằng chứng: grep `function (Dat-CoBuocDoiMatKhau\|BatLai-CoDoiMatKhau)` → `:356`, `:461`. | Sửa thành `tools/nen-tang.ps1:356-…` (hoặc ghi cả hai: hàm `:356`, wrapper `:461-469`). |
| 16 | P3 | §11 dòng 671, bước **(1)** ("ghi **giá trị cờ trước khi bật**") | Không có lệnh đọc giá trị trước; `Dat-CoBuocDoiMatKhau` chỉ `UPDATE` rồi đếm bản ghi khớp giá trị **mới** (`nen-tang.ps1:367-370`) ⇒ OPS làm theo đúng thứ tự (1) sẽ không có số "trước", hoặc đọc sau khi bật và luôn ghi `ADMIN\|true`. | Thêm lệnh đọc trước bước (1) (vd chạy `pwsh -File tools/kiem-db.ps1` và chép dòng `ADMIN = …` của nhóm ②, chấp nhận exit ≠ 0 ở lượt đọc này), hoặc ghi rõ nguồn đọc. |
| 17 | P3 | §10.4.3 dòng 629–630 ("🔶 chưa tra lại …, `TC-24` c phát hiện nếu sai") | `TC-24` (c) (dòng 763) chỉ khẳng định "không token ⇒ `302 /login`, không render form" — không chạm điểm ghi cookie (Server Component vs middleware) ⇒ không phát hiện được nếu nguồn Next 15 sai. Ca bắt đúng là Vitest helper của `D-429` ⑥ (middleware `GET /login` gắn `Set-Cookie` xoá) mà chính câu sau đó nêu. | Đổi "`TC-24` c phát hiện" thành ca Vitest middleware của `D-429` ⑥ (hoặc thêm vế vào `TC-24` c: phản hồi `GET /login` kế tiếp có `Set-Cookie` xoá đúng `Path`). |
| 18 | P3 | BR-020 dòng 92 ("log **mọi mức** (BFF **và** Host)") ↔ NFR-015 dòng 730 ("log Host (mức `Information` trở lên …)") ↔ §15.4 #7 dòng 908 (chặn bằng `OpenIddict.Server` = `Warning`) | BR cấm ở mọi mức, còn ngưỡng đo và cách chặn đề xuất chỉ phủ mức đang bật: hạ `OpenIddict.Server` lên `Warning` làm `TC-23` xanh nhưng bật `Debug` khi chẩn đoán vẫn ghi token/mật khẩu mới ⇒ BR-020 nguyên văn không có cơ chế đỏ. Ảnh hưởng hẹp vì grant `password` cấm production (`D-430`). | Thống nhất một phạm vi: hoặc BR-020 ghi "ở mức log mà cấu hình repo bật (`Information`+)", hoặc §15.4 #7/`TC-23` đo thêm một lượt với `OpenIddict*` = `Debug`. |
| 19 | P3 | §10.4.3 bảng điểm xoá, hàng "Mở `/login` mới" dòng 623 (xoá **không điều kiện** ở `GET /login`) | Middleware chạy cả cho request **prefetch** của `next/link` (matcher `middleware.ts:31-33` không loại header prefetch — graph). Nếu FE đặt `<Link href="/login">` (vd "Quay lại đăng nhập") trên màn ở trạng thái "Sẵn sàng", prefetch `GET /login` sẽ xoá cookie token khi người dùng còn đang nhập ⇒ gửi đi ra `0020` không rõ lý do. 🔶 Chưa đo (suy từ hành vi middleware Next 15; tài liệu hiện **không** đặt liên kết `/login` ở "Sẵn sàng", liên kết ở "Lỗi kết thúc" xuất hiện khi cookie đã xoá ⇒ chưa có đường tới lỗi theo nguyên văn). | Ghi một trong hai: middleware bỏ qua request prefetch (header `next-router-prefetch`/`purpose: prefetch`), **hoặc** cấm `next/link` tới `/login` trên màn đổi mật khẩu khi token còn (dùng `<a>` thường). Thêm vào ca Vitest middleware `D-429` ⑥. |

## Không kiểm được

- D4: lệnh §11 (Git Bash `(cd src/eCommerce.DbMigrator && ASPNETCORE_ENVIRONMENT=Development dotnet run)`, PowerShell tương đương,
  `. tools/nen-tang.ps1; Dat-CoBuocDoiMatKhau -Bat $true`, `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`, `pwsh -File tools/kiem-db.ps1`) **chưa chạy**:
  ghi vào DB dev (gỡ/bật cờ) hoặc chạy cổng đầy đủ — ngoài quyền DOCREV (chỉ `psql` `BEGIN…ROLLBACK`). Đã kiểm tĩnh: cú pháp hợp lệ;
  thứ tự BƯỚC 5 (`kiem-db`, `kiem-tat-ca.ps1:515-522`) trước BƯỚC 8 (E2E, `:578`) khớp lập luận bước (3) của `D-431`. Không có khối `sql`.
- §15.4 #7 (hình dạng phản hồi buộc đổi, tên tham số, hạn, một lần, log Host) và #9 (`IConfiguration` của `AbpApplicationFactory` đọc biến môi trường) —
  cần chạy Host/DbMigrator; tài liệu ghi "chưa đo" + phép đo + phương án, không phát hiện thêm.
- #19: hành vi middleware Next 15 với request prefetch — chưa chạy; mức P3 dựa trên cấu hình matcher đọc được.
- §16–§99: không đổi từ vòng 1, không đọc lại.

## Vòng trước (chỉ vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng 1 (10/12/2026, đọc dòng 1–3680 toàn văn): kết luận DOC-CHANGES — 0 P1 · 6 P2 (#1–#6) · 8 P3 (#7–#14).

| # vòng 1 | Trạng thái | Mức lúc đó | Vấn đề vòng 1 (tóm tắt) | Bằng chứng đóng / còn (vòng 2) |
|---|---|---|---|---|
| 1 | đã đóng | P2 | Q12 `Open` + khuyến nghị `launchSettings.json`, trái §11/`D-427` | Q12 dòng 864: `Đã chốt (tạm) — D-427`, "**không** thêm `launchSettings.json`, **không** thêm/sửa `tools/*.ps1`"; grep `launchSettings` §1–§15 chỉ còn ở §11 (cấm) + `TC-21` (không qua) + F3 (Host) |
| 2 | đã đóng | P2 | `WEB-001-Q15`/`Q16` được dẫn nhưng không có ở §15.1 | Q15 dòng 867 (`Closed (D-431)`), Q16 dòng 868 (`Đã chốt (tạm) — D-429` ① (e)), thêm Q17 dòng 869 (`Closed (D-432)`) |
| 3 | đã đóng | P2 | Điểm xoá cookie sau `0021` lệch `D-429` ① (e); `TC-25` không phân định | Một hành vi "xoá sau mọi phản hồi" ở BR-021, §3 #3a, §6.3 `0021`/`0023`, §10.4.2 ghi chú, §10.4.3 bảng, §10.4.5 "Lỗi kết thúc", §12; `TC-25` (c) gửi lại POST ⇒ `0020`, **0** lời gọi Host; khớp `D-429` ① (e) + `D-432` (5) |
| 4 | đã đóng | P2 | §11/`TC-21` kỳ vọng log `Information` không quan sát được (DbMigrator không có logging provider) | §11 dòng 671 "không quan sát được … kết quả chỉ kiểm qua DB"; `TC-21` dòng 760 đo qua cờ + `ConcurrencyStamp`, "**không** dựa vào log" (graph: `Program.cs:98-101`) |
| 5 | đã đóng | P2 | Xoá cookie khi render Server Component sẽ ném lỗi; không nói xoá ở đâu | §10.4.3 bảng 4 hàng: server action POST / không xoá ở `0022` / middleware chỉ `GET /login` / Server Component chỉ `redirect`; Vitest helper `D-429` ⑥ thêm ca middleware (graph: matcher `middleware.ts:31-33`) |
| 6 | đã đóng | P2 | 0 token trong log Host nhưng không có cơ chế; mật khẩu mới không được nêu | BR-020, NFR-015, `TC-23` thêm mật khẩu mới + log Host với cấu hình `appsettings.json:38-43`; §15.4 #7 có phép đo log Host + phương án cấu hình (`OpenIddict.Server` = `Warning`) + ai chốt (DEC/người); §10.4.2 "cách chặn là cấu hình". Phần còn lệch phạm vi mức log ⇒ P3 mới #18 |
| 7 | đã đóng | P3 | Q10/Q11/Q13/Q14 còn `Open`; Q13 nhắc `TC-28` | Q10–Q14 dòng 862–866 `Đã chốt (tạm) — D-xx`; Q13 trỏ `TC-28a`/`TC-28b` |
| 8 | đã đóng | P3 | Hàng `D-12` mục Đối chiếu lỗi thời | Dòng 3702 nhắc `D-430`, `TC-28a` + `TC-28b` (`it.fails`), hạn "khi bật PKCE / trước release" |
| 9 | đã đóng | P3 | Lịch sử/header chưa ghi sửa 10/12 | Header dòng 11 `v1.10 — 10/12/2026`; §15.5 dòng 918–919 có v1.9 + v1.10 |
| 10 | còn (chép lên bảng Phát hiện #10) | P3 | `TC-24` (b) không tái hiện được qua Host | `TC-24` dòng 763 không đổi |
| 11 | còn (chép lên bảng Phát hiện #11) | P3 | Basic Flow bước 4 / §4.1 gắn §10.4 vào luồng PKCE | Dòng 89, 197–198 không đổi |
| 12 | còn (chép lên bảng Phát hiện #12) | P3 | `eCommerce:Web:0001`/`0002` trùng nghĩa với `WEB-002` | §6.3 dòng 365–366, 377–378 không đổi |
| 13 | còn (chép lên bảng Phát hiện #13) | P3 | Banner "`src/eCommerce.Web` chưa có trong code" | Dòng 6, 14–23 không đổi |
| 14 | còn (chép lên bảng Phát hiện #14) | P3 | Không nêu kênh đưa token từ `authorize` về server action `login` | §10.4.3 dòng 615 vẫn chỉ "Đặt cookie ở server action đăng nhập" |

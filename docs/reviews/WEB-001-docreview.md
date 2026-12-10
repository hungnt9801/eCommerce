# Doc review — WEB-001 UI admin: khung, đăng nhập, menu, phân quyền (delta v1.10 → v1.11, `D-433`…`D-435` — WP-53)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.11 chưa commit, 3742 dòng) — so với `HEAD` (v1.10, người đã duyệt §10.4/§11) bằng `git diff HEAD --` |
| Ngày · vòng | 10/12/2026 · vòng 3 (vòng 2 cùng ngày: DOC-OK, 0 P1 · 0 P2 · 10 P3 #10–#19; vòng 1: DOC-CHANGES) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Kiểm **nhanh trên delta** theo yêu cầu ORCH: toàn bộ `git diff HEAD` (94 dòng đổi, 16 hunk) + dòng 1–100, 141–235, 362–461, 558–962 (mọi mục có hunk và mục kề: header, banner, §0, §1, §3, §4.1, §6.3, §7.4, §8, §10.4, §11, §12, §13, §14, §15). Grep toàn văn 3742 dòng cho `Web:00\d\d`, `` `0001` ``/`` `0002` ``. Dòng 100–140, 235–361, 462–557, 963–3742 không có hunk, không đọc lại. `docs/nhanh/decisions.md` dòng 458 (`D-430`), 461–463 (`D-433`…`D-435`) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 32/32 BR có test, mục đối chiếu Nhanh dòng 3732, §15 còn 7 dòng `Open` = Q1–Q3, Q5–Q8 thuộc Razor) · `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → "PASS - 0 tham chiếu chết" |

Trọng tâm vòng 3: (1) 10 P3 của vòng 2 (#10–#19) đã đóng thật chưa; (2) delta áp `D-433`…`D-435` có sinh mâu thuẫn mới
(mã lỗi cũ còn sót, tầng TC, lệnh/đường dẫn code) không; (3) liệt kê mọi thay đổi quy phạm so với v1.10 và `D-xx` đỡ từng cái.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep `Web:00\d\d` + `` `0001` ``/`` `0002` `` toàn văn: `0001`/`0002` của `WEB-001` chỉ còn ở header dòng 11, BR-010 "trước v1.11", §6.3 dòng 370–371/383–386, Q18 dòng 906, §15.5 dòng 959 (đều là trích lịch sử/phân dải — đúng `D-433` ①); dòng 3212/3233/3249 là mã tồn kho `0001` của module khác, không phải `eCommerce:Web`. So §1 bước 4 ↔ §4.1 ↔ §3 #3; header ↔ §1 Pre-Condition ↔ §14.4 DoR ↔ §15.2 F1; §15.5 v1.11 ↔ thân | 3 phát hiện (#22, #23, #24) |
| D2 chéo tài liệu / code / D-xx | đối chiếu từng mục "📌 BA" của `D-433`/`D-434`/`D-435` với thân; `WEB-002` dòng 431–434 (`0001`–`0004`), `WEB-003` dòng 79/455 (ADR-08); `git grep` toàn repo `Web:00[3-9]\d` ngoài `WEB-001` = chỉ `decisions.md`/`hang-doi-xem-lai.md` (không trùng mã). Code: đồ thị (dòng `graph:` dưới) + `Read` `appsettings*.json`, `launchSettings.json`, `playwright.config.ts`, `tools/e2e.ps1`, mã `next-auth`/`@auth/core` trong `node_modules/.pnpm` | 1 phát hiện (#20). `D-433` ① đủ 10 chỗ thay; `D-434` 📌 đủ NFR-015 (§0, §13), `TC-23` (a)/(b), §15.4 #7, Q19; `D-435` 📌 đủ §10.4.3 (1)(2)(3), §10.4.5, vế (i)(ii), Q20 |
| D3 cơ chế thực thi | BR-010 → `TC-18` (`0030`); BR-020 → `TC-23` (a)/(b) — có tái hiện được trong harness E2E hiện có không; `D-435` → vế (i)(ii) Vitest — phạm vi quét | 2 phát hiện (#21, #25) |
| D4 SQL / lệnh chạy được | không có khối `sql`. Lệnh mới: `-- --Logging:LogLevel:Default=Trace …` (§15.4 #7, `TC-23` b) **chưa chạy** (khởi Host + gọi `/connect/token` ngoài quyền DOCREV); đã kiểm tĩnh thứ tự nguồn cấu hình và tập khoá `Logging:LogLevel:*` thực nạp | 1 phát hiện (#20 — lệnh không đạt điều tài liệu cam kết) |
| D5 test/probe/tệp có thật | `src/eCommerce.HttpApi.Host/Program.cs:11` `CreateBuilder(args)` ✅ (graph) · `appsettings.json:38-43` ✅ · `apps/admin-web/middleware.ts:31-33` matcher ✅ (graph) · `packages/ui/src/primitives/Link/Link.tsx:72-114` `asChild` ⇒ `Slot`, không ⇒ `<a>` ✅ (graph) · `apps/admin-web/app/layout.tsx` 0 `href`/`Link` ✅ (grep) · `app/login/` chỉ có `page.tsx` ✅ (Glob) · `tools/nen-tang.ps1:356-389` `Dat-CoBuocDoiMatKhau`, `-Bat` Mandatory `:358`, `UPDATE`+đếm giá trị mới `:367-370`, wrapper `:461-469` ✅ · `tools/kiem-db.ps1:308-312` dòng `ADMIN = …` ✅ · `next-auth/lib/actions.js:44` ✅ · `@auth/core/index.js:122-125`, `:130-140` ✅ · `callback/index.js:385-388` ✅ · `errors.js:169` `this.code = "credentials"` ✅ · `logger.js:7-21` in `name: message` + stack, **không** in trường riêng của lỗi ✅ · `package.json:19-20` ✅ | 0 phát hiện |
| D6 nhãn tin cậy | §10.4.3 "🔶 Chưa chạy thử — đọc mã nguồn" (đúng: đã đọc lại cùng tệp, khớp); `D-435` (3) "đo 10/12/2026" (đúng: grep 0 liên kết); header "✅ có trong code" (đúng — nhưng chỗ khác còn ✅ ngược lại ⇒ #23) | 0 phát hiện riêng (xem #23) |
| D7 14 quy tắc + đối chiếu Nhanh | #1 BR kiểm chứng được (BR-010 mã mới có `TC-18`) · #2 NFR-015 ngưỡng 0 + cách đo hai lượt · #3 guard sai §3 #5 đổi mã nhất quán §7.4/§8.2/§12 · #10 · #11–#14 mermaid PASS (§4.1 `alt` mới: không `;`, không `<…>`, `<br/>` như các ghi chú khác) · §15.1 Q18–Q20 đổi trạng thái theo `feature-doc-rules` §5 · mục "Đối chiếu mô hình Nhanh" không đổi, máy PASS | 0 phát hiện |

Truy vấn đồ thị vòng 3 (bắt buộc cho kết luận về code thật):

- `graph: mcp__codegraph__codegraph_explore "src/eCommerce.HttpApi.Host/Program.cs Main WebApplication.CreateBuilder args logging"` → `Program.cs:9-23`: `WebApplication.CreateBuilder(args)` dòng 11, `UseAutofac`, `AddApplicationAsync`, **không** Serilog/`AddFilter`; (grep `AddFilter|SetMinimumLevel|ClearProviders|UseSerilog|AddSerilog` trong `src/` = 0) ⇒ mức log chỉ do khoá `Logging:LogLevel:*` quyết; dùng cho #20.
- `graph: mcp__codegraph__codegraph_explore "apps/admin-web/middleware.ts middleware config matcher; packages/ui/src/primitives/Link/Link.tsx Link asChild"` → `middleware.ts:8-29` chỉ đổi link `?businessId=` (chưa có bước xoá cookie — kế hoạch WP-53), `config.matcher` :31-33 phủ `/login`; `Link.tsx:86` `const Comp = asChild ? Slot.Slot : "a"` — khớp `D-435` (2) và §10.4.5.
- Vòng 1–2 (giữ để đối chiếu): `codegraph_explore` cho `lib/auth.ts`, `IdentityDataSeedContributor`, `DbMigrator/Program.cs`, `app/login/page.tsx`, `middleware.ts`.

## Phát hiện

Vòng 3: **0 P1 · 2 P2 · 4 P3** — #10–#19 của vòng 2 đều đã đóng (bảng "Vòng trước"); #20–#25 mới, đều nằm ở delta hoặc chỗ delta chạm tới.

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 20 | P2 | §15.4 #7 dòng 947 (lượt 2); `TC-23` (b) dòng 798; NFR-015 dòng 97/766 (nguồn `D-434` ①(2)) | Lượt 2 không đè được khoá cụ thể hơn `Default`, trái câu "đè mọi mức kể cả cấu hình chặn của lượt 1; phủ `Volo.Abp.*` gồm `Volo.Abp.OpenIddict`". Bằng chứng: chạy Host "trong thư mục" (`dotnet run`) nạp `Properties/launchSettings.json` — **cả hai** profile đặt `ASPNETCORE_ENVIRONMENT=Development` (dòng 7, 15), Playwright cũng đặt Development (`playwright.config.ts:72`) ⇒ nạp `appsettings.Development.json:18` `"Volo.Abp": "Information"`; quy tắc lọc của `Microsoft.Extensions.Logging` chọn khoá có tiền tố category dài nhất ⇒ mọi `Volo.Abp.*` (nơi `D-428` ③ ghi có log `ChangePassword failed …`) vẫn ở `Information`; tham số chỉ ghi đè đúng 3 khoá `Default`, `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore.Database.Command`. Tương tự, nếu lượt 1 > 0 và DEC thêm `OpenIddict.Server` = `Warning` vào `appsettings.json` (cách chặn khuyến nghị), lượt 2 **không** đè khoá đó. Hệ quả: BE đo đúng lệnh ⇒ 0 khớp ở `Volo.Abp.*` `Debug`/`Trace` vì không có dòng nào được ghi ⇒ `TC-23` (b) xanh giả, BR-020 "log mọi mức" vẫn không có cái đỏ ở đúng category nghi lộ. Ảnh hưởng thực tế hẹp vì grant `password` cấm production (`D-430`) ⇒ P2, không P1. | (1) Lệnh lượt 2 đè **mọi** khoá `Logging:LogLevel:*` có trong `appsettings*.json` của Host lúc đo (hôm nay thêm `--Logging:LogLevel:Volo.Abp=Trace`; nếu lượt 1 thêm khoá chặn thì đè cả khoá đó). (2) `TC-23` (b) thay khẳng định "tham số chứa `Default=Trace`" bằng: tập khoá được đè ⊇ tập khoá `Logging:LogLevel:*` đọc từ `appsettings.json` + `appsettings.Development.json` lúc chạy test. (3) Sửa câu "đè mọi mức … phủ `Volo.Abp.*`" ở §15.4 #7/`TC-23`; ghi chú lượt 1 thực nạp cả `appsettings.Development.json` (không chỉ `appsettings.json:38-43`). Câu trong `D-434` ①(2) cùng lỗi ⇒ ORCH chuyển DEC/BA sửa dòng `D-xx` (DOCREV không sửa). |
| 21 | P2 | `TC-23` (b) dòng 798 ("lượt E2E thứ hai", "Host chạy trong thư mục … với tham số `-- --Logging…`") | Không có cơ chế để vế (b) chạy thật trong harness E2E hiện có. Bằng chứng: Host của E2E do `apps/admin-web/playwright.config.ts:62-78` bật bằng `dotnet eCommerce.HttpApi.Host.dll` trong `bin/` (không `dotnet run`, không tham số), `reuseExistingServer: true`, `stdout: "pipe"` (vào reporter, spec không đọc được); cổng `tools/e2e.ps1` không nhận tham số log và §11 cấm WP-53 sửa `tools/*.ps1`. Làm theo nguyên văn: spec (b) chạy cùng lượt E2E thường ⇒ dùng lại Host mức mặc định, không có tệp log Host để quét ⇒ 0 khớp (xanh giả); "khẳng định tham số khởi chạy chứa `Default=Trace`" không có nguồn để đọc tham số của Host đang chạy. Dạng `-- --…` chỉ đúng cho `dotnet run`, không đúng cho DLL. | Ghi rõ cơ chế của vế (b): vd một config Playwright riêng (tên tệp cụ thể) có `webServer` Host `dotnet eCommerce.HttpApi.Host.dll --Logging:LogLevel:…=Trace` (không `--`), `reuseExistingServer: false`, stdout Host ghi ra tệp mà spec đọc và khẳng định không rỗng; nêu ai chạy, ở bước nào (cổng nào / hàng `dong-wp`) và cái gì đỏ khi không chạy — hoặc chuyển (b) sang tầng Integration tự khởi Host (`D-434` 📌 cho phép). Áp cùng cách đọc log Host cho vế (a) (cùng thiếu đường đọc stdout từ v1.10). |
| 22 | P3 | §3 sơ đồ dòng 150 + bảng hàng 3/3a dòng 168–169 (mục không có hunk, chạm bởi #11 đã sửa) | Máy trạng thái "một phiên đăng nhập" (có `DoiMaUyQuyen` = luồng PKCE) vẫn ghi `ChoDangNhap → DoiMatKhau`: "Host trả lỗi kèm `changePasswordToken` … BFF giữ token phía server", trong khi §1 bước 4 (dòng 93) và §4.1 `alt` (dòng 202–203) nay nói luồng PKCE **không** nhận `changePasswordToken`, chỉ BFF grant `password` (`D-430`) mới có. | Ghi hàng 3/3a (và nhãn sơ đồ) chỉ áp nhánh BFF grant `password` (`D-430`); nhánh PKCE: trang Account của Host, không phát `code` (như §4.1). |
| 23 | P3 | §1 Pre-Condition dòng 91; §14.4 DoR dòng 873; §15.2 F1 dòng 914 (sót của #13) | Còn khẳng định hiện trạng "`eCommerce.Web` chưa có trong code" — DoR còn mang ✅ "Đã kiểm: `WEB-001` chưa có trong code (0 project Web …)" — trái header dòng 6 "✅ có trong code từ 15/10/2026 (`src/eCommerce.Web/Program.cs:1-30`)" và banner LỊCH SỬ dòng 14–16. | Gắn "(13/10/2026, lịch sử)" hoặc sửa ba chỗ theo §16; DoR bỏ ✅ cho mệnh đề đã sai. |
| 24 | P3 | §15.5 hàng v1.11 dòng 959, câu đầu | "Làm rõ … **không** đổi BR/mã lỗi/hành vi/phạm vi `D-430`/số TC" trong khi cùng hàng (phần N203) đổi số mã `0001`→`0030`/`0002`→`0031`, thêm vế `TC-23` (b), thêm luật cấm `next/link`/`prefetch(` — người duyệt đọc câu đầu sẽ tưởng không có thay đổi quy phạm. | Giới hạn câu "không đổi …" cho phần N202, hoặc tách hai dòng lịch sử (N202 làm rõ / N203 quy phạm `D-433`…`D-435`). |
| 25 | P3 | §10.4.3 dòng 652–653 + vế (ii) dòng 666–667 (`D-435` (2)) | Phạm vi ca quét tĩnh (ii) là "cây `app/login/change-password/` và mọi component chỉ dùng cho màn này" — không nêu glob quét; tiền lệ repo đặt component màn đăng nhập ở `apps/admin-web/components/login/` (`LoginForm.tsx`), nên một `ChangePasswordForm` đặt ở đó (nơi có liên kết "Đăng nhập lại") nằm ngoài glob `app/login/change-password/**` ⇒ ca (ii) xanh dù vi phạm. | Ghi đúng tập quét: vd `app/login/change-password/**` + `components/login/ChangePassword*` (hoặc bao đóng import từ `page.tsx` của màn), và khẳng định tập quét không rỗng. |

## Thay đổi quy phạm so với v1.10 (đối chiếu `D-xx`)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # | Thay đổi | Vị trí trong v1.11 | `D-xx` đỡ? | Ghi chú |
|---|---|---|---|---|
| Q1 | Mã lỗi BR-010 `eCommerce:Web:0001` → `0030` (nghĩa/HTTP/log/UI giữ) | §1 E4 + BR-010, §3 #5, §6.3, §7.4, §8.2 #1, §12, `TC-18`, §14.2 | **Có** — `D-433` ① | Đủ 10 chỗ `D-433` ① liệt kê; lịch sử/Q18 giữ số cũ đúng ý `D-433` |
| Q2 | Mã lỗi BR-006 `0002` → `0031` | §6.3 dòng 371 (BR-006 không ghi mã) | **Có** — `D-433` ① | — |
| Q3 | Phân dải mã Web: `WEB-001` = `0020`–`0039`, `0032`–`0039` để trống | §6.3 dòng 384–387 | **Có** — `D-433` ① | Khớp `WEB-002` dòng 431–434 và `WEB-003` ADR-08 |
| Q4 | NFR-015: log Host đo **hai lượt** (lượt 2 mọi category `Trace`), số dòng khớp theo category + mức + EventId bắt buộc trước `dong-wp` | §1 NFR-015 dòng 97, §13 dòng 766 | **Có** — `D-434` ①(2)(4) ⑤ | Phép đo không phủ `Volo.Abp.*` như tuyên bố ⇒ #20 |
| Q5 | `TC-23` tách (a) cấu hình repo / (b) lượt thứ hai `Trace`; (b) khẳng định tham số chứa `Default=Trace`; cấm `it.skip`/xoá vế/hạ mức; thêm **mật khẩu hiện tại** vào đối tượng quét log | `TC-23` dòng 798 | **Có** — `D-434` 📌, ⑥ (mật khẩu hiện tại: BR-020 v1.10 nguyên văn + `D-434` ①(2)) | Tầng "E2E lượt thứ hai" nằm trong lựa chọn `D-434` cho BA; cơ chế chạy thiếu ⇒ #21 |
| Q6 | §15.4 #7 lượt 2 + quy tắc "> 0 khớp ⇒ không nới BR/TC, FE làm phần không phụ thuộc, ORCH gọi DEC trước `dong-wp`; thiếu số đo ⇒ `rev` trả lỗi"; BFF bật debug nếu không cần sửa mã | §15.4 #7 dòng 947; §10.4.2 dòng 611–612 | **Có** — `D-434` ①(2)(3)(4) ⑤ ⑥ | Đã tra: `next-auth 5.0.0-beta.32`/`@auth/core 0.41.3` **không** có biến môi trường bật debug (`config.debug` trong mã) ⇒ phần BFF sẽ là "không áp dụng" |
| Q7 | Middleware `GET /login` xoá cookie token **không điều kiện**, **không** đọc header prefetch | §10.4.3 dòng 649–651 | **Có** — `D-435` ①(1) | — |
| Q8 | Cấm `import … from "next/link"` và `prefetch(` trong cây màn đổi mật khẩu; liên kết `/login` là `<a>` hoặc `Link` của `packages/ui` không `asChild`; `redirect()`/`router.push` không bị cấm; luật áp cho layout chung sau này | §10.4.3 dòng 652–657; §10.4.5 hàng "Lỗi kết thúc" dòng 686 | **Có** — `D-435` ①(2)(3) | Phạm vi quét chưa chính xác ⇒ #25 |
| Q9 | Ca Vitest helper `D-429` ⑥ thêm vế (i) `GET /login` có `next-router-prefetch: 1` vẫn xoá, (ii) quét tĩnh 0 `next/link`/0 `prefetch(` — số TC giữ 32 | §10.4.3 dòng 664–667 | **Có** — `D-435` 📌 ⑥ | — |
| Q10 | `TC-24` (b) tách (b1) JWE quá `exp` ⇒ `0020`, **0** lời gọi Host / (b2) Host từ chối token còn hạn ⇒ `0020` + `Set-Cookie` xoá; (a) thêm khẳng định `Set-Cookie` xoá | `TC-24` dòng 799 | **Không có `D-xx` riêng** — sửa theo docreview P3 #10; căn cứ `D-429` ① (TTL `Max-Age` = `exp`, xoá sau mọi phản hồi) + BR-021 | Kỳ vọng của TC đổi (b1 không còn gọi Host) — trong phạm vi `D-429`, không trái `D-xx` nào |
| Q11 | Luồng PKCE: đổi mật khẩu ở **trang Account của Host**, BFF **không** nhận `changePasswordToken`; §10.4 chỉ áp cho BFF grant `password` | §1 bước 4 dòng 93; §4.1 `alt` dòng 202–203 | **Một phần** — dẫn `D-430` ② (ii), là câu **lý do** (vế "Vì") chứ không phải mục chốt ①; hệ quả của `D-430` ① (ngoại lệ chỉ ở `lib/auth.ts`) | Chưa kéo tới §3 ⇒ #22 |
| Q12 | Kênh đưa token `authorize` → server action `login`: lớp lỗi riêng kế thừa `CredentialsSignin`, token ở trường riêng; cấm token trong `message`/`cause`/`code`/query/`redirectTo`; `code` giữ `credentials`; cấm ném `Error` thường; route `[...nextauth]` không đặt cookie | §10.4.3 dòng 625–639 | **Không có `D-xx` riêng** — sửa theo docreview P3 #14; căn cứ BR-020 + `D-429` ① (đặt cookie ở server action đăng nhập) | Ràng buộc thiết kế mới cho FE; DOCREV đã đối chiếu từng dòng dẫn mã `node_modules` — khớp (🔶 chưa chạy, đúng nhãn). Người duyệt nên biết đây là lựa chọn của BA, không qua DEC |
| Q13 | §11 bước (1) của `dong-wp`: đọc giá trị cờ **trước** bằng `pwsh -File tools/kiem-db.ps1` (chỉ đọc), chấp nhận exit ≠ 0 ở lượt đọc này, không thay bước (3); dòng dẫn `nen-tang.ps1:356-389`/`:358`/`:461-469` | §11 dòng 707 | **Một phần** — thực thi yêu cầu "ghi giá trị trước" của `D-431` ①; cách đọc + luật "chấp nhận exit ≠ 0" là BA thêm (theo docreview P3 #16), không có `D-xx` | Không trái `D-431` (bước (3) vẫn đòi exit 0) |
| Q14 | Điểm phát hiện sai nguồn Next 15 `cookies` đổi từ `TC-24` c sang ca Vitest middleware `D-429` ⑥ | §10.4.3 dòng 662–664 | **Có** — `D-429` ⑥ (ca đã có); sửa theo docreview P3 #17 | — |
| Q15 | Q18/Q19/Q20 thêm và `Closed` | §15.1 dòng 906–908 | **Có** — `D-433`/`D-434`/`D-435` | Q20 ghi rõ DEC chọn (b) khác khuyến nghị (a) của BA |
| Q16 | Header/banner: `src/eCommerce.Web` **có** trong code (nhãn LỊCH SỬ cho banner 13/10) | header dòng 6, 11; banner dòng 14–16 | Không cần `D-xx` — sự thật as-built (§16) | Sót 3 chỗ ⇒ #23 |

Không đổi: văn BR (trừ số mã ở BR-010), số BR (24), số TC (32), BR-020 nguyên văn, phạm vi `D-430`.

## Không kiểm được

- D4: lệnh lượt 2 (`dotnet run -- --Logging:LogLevel:…=Trace` trong `src/eCommerce.HttpApi.Host`) và phép đo §15.4 #7 **chưa chạy** — phải khởi Host + gọi `/connect/token` với user có cờ; ngoài quyền DOCREV. Kết luận #20 dựa trên đọc `launchSettings.json`, `appsettings*.json`, `Program.cs:11` và quy tắc chọn khoá dài nhất của `Microsoft.Extensions.Logging` (chưa đo thực tế dòng nào `Volo.Abp.*` ghi ở `Debug`/`Trace`).
- Lệnh §11 (seed Development, `Dat-CoBuocDoiMatKhau -Bat $true`, `kiem-tat-ca.ps1 -DayDu`, `kiem-db.ps1`) **chưa chạy** — ghi DB dev / cổng đầy đủ; dòng dẫn đã kiểm bằng đọc tệp. Không có khối `sql`.
- §10.4.3 kênh lỗi `authorize` → `login`: đã đọc mã `next-auth`/`@auth/core` bản cài, **chưa chạy**; ghi nhận thêm điều kiện `!isRedirect` ở `@auth/core/index.js:124` (header `X-Auth-Return-Redirect` của request vào server action) — nếu có header đó lỗi **không** bị ném lại mà thành URL `?error=CredentialsSignin&code=credentials` (fail-closed, không cookie token, không lộ token) ⇒ không thành phát hiện.
- Dòng 100–140, 235–361, 462–557, 963–3742: không có hunk, không đọc lại vòng này.

## Vòng trước (chỉ vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng 2 (10/12/2026, đọc dòng 1–923 + 3688–3702): DOC-OK — 0 P1 · 0 P2 · 10 P3 (#10–#19). Vòng 1: DOC-CHANGES (#1–#9 đã đóng ở vòng 2).

| # vòng 2 | Trạng thái | Mức lúc đó | Vấn đề vòng 2 (tóm tắt) | Bằng chứng đóng (vòng 3) |
|---|---|---|---|---|
| 10 | đã đóng | P3 | `TC-24` (b) không tái hiện được qua Host | `TC-24` dòng 799 tách (b1) 0 lời gọi Host / (b2) giả lập `fetch` Host từ chối + `Set-Cookie` xoá |
| 11 | đã đóng | P3 | §1 bước 4 / §4.1 gắn §10.4 vào luồng PKCE | Dòng 93, 202–203 chỉ áp §10.4 cho grant `password` (`D-430`); phần §3 còn sót ⇒ P3 mới #22 |
| 12 | đã đóng | P3 | `eCommerce:Web:0001`/`0002` trùng `WEB-002` | `D-433`: `0030`/`0031` ở 10 chỗ; grep toàn văn không còn dùng mã cũ ngoài trích lịch sử |
| 13 | đã đóng | P3 | Banner "`src/eCommerce.Web` chưa có trong code" | Header dòng 6 + nhãn LỊCH SỬ dòng 14–16; 3 chỗ khác còn sót ⇒ P3 mới #23 |
| 14 | đã đóng | P3 | Không nêu kênh đưa token từ `authorize` về `login` | §10.4.3 dòng 625–639; mọi dòng dẫn `node_modules` khớp khi đọc lại |
| 15 | đã đóng | P3 | §11 dẫn `nen-tang.ps1:461-468` (wrapper) | Dòng 707: hàm `:356-389`, `-Bat` `:358`, wrapper `:461-469` — khớp tệp |
| 16 | đã đóng | P3 | Không có nguồn giá trị cờ trước khi bật | Dòng 707: chạy `kiem-db.ps1` trước, chép `ADMIN = …` (`:308-312` — khớp tệp) |
| 17 | đã đóng | P3 | "`TC-24` c phát hiện" sai ca | Dòng 662–664 trỏ ca Vitest middleware `D-429` ⑥ |
| 18 | đã đóng | P3 | BR-020 "mọi mức" ↔ đo chỉ `Information`+ | `D-434` lượt 2 ở NFR-015/`TC-23`/§15.4 #7; lệnh lượt 2 chưa phủ `Volo.Abp.*` ⇒ P2 mới #20 |
| 19 | đã đóng | P3 | Prefetch `next/link` có thể xoá cookie token | `D-435` ở §10.4.3/§10.4.5 + vế (i)(ii); phạm vi quét ⇒ P3 mới #25 |

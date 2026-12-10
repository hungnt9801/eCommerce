# Doc review — WEB-001 UI admin: khung, đăng nhập, menu, phân quyền (delta v1.12 → v1.13, `D-439`/`D-440` — WP-53)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.13 chưa commit, 3858 dòng) — so với `HEAD` (v1.12, commit `77d3320`) bằng `git diff HEAD --` |
| Ngày · vòng | 10/12/2026 · vòng 5 (vòng 4 cùng ngày: DOC-OK, 0 P1 · 0 P2 · 3 P3 #26–#28; vòng 3: DOC-OK; vòng 2: DOC-OK; vòng 1: DOC-CHANGES) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Kiểm **nhanh trên delta** theo yêu cầu ORCH: toàn bộ `git diff HEAD` của tài liệu (13 hunk: dòng 11, 96, 250, 586–590, 610–656, 701–702, 716–723, 741–742, 758, 832–833, 926, 981–983, 995, 3776, 3789, 3847–3857, mỗi hunk kèm 3 dòng ngữ cảnh) + đọc lại nguyên văn dòng 370–376 (§6.3 mã `0020`…`0024`), 612–623 (§10.4.2 câu chặn log) và 3782–3858 (§100 toàn bộ). `docs/nhanh/decisions.md` dòng 467–468 (`D-439`, `D-440`, nguyên văn). Code: `src/eCommerce.Application/Observability/DemLoiGhiLog.cs` (toàn tệp 1–223), `src/eCommerce.HttpApi.Host/Program.cs` 1–24, `eCommerceHttpApiHostModule.cs` 158–171, `src/eCommerce.DbMigrator/IdentityDataSeedContributor.cs` 1–177, `tools/nen-tang.ps1` 350–391, `apps/admin-web/e2e/global-teardown.ts` 1–34 |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 ("KET QUA: DAT": 16/16 heading, 32/32 BR có test, mục đối chiếu Nhanh dòng 3768, §15 còn 7 dòng `Open`) · `npm --prefix tools run check:mermaid` → exit 0, 215 khối, 0 lỗi (gồm sơ đồ §10.4.2 khối dòng 576 đã sửa nhãn) |

Trọng tâm vòng 5 (theo ORCH): (1) cơ chế che giá trị trong lớp bọc logger (`D-439`) có thực thi được với code thật không; (2) bảng ánh xạ
lỗi §10.4.2 (c) (`D-440`) có khớp BR/§6.3/§100.2 không; (3) `TC-23` sau khi gộp #26–#28 và thêm đối chứng giữ log; (4) #26–#28 vòng 4 đã đóng chưa.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Với ràng buộc "mọi `invalid_grant` khác ⇒ `0020`" (BR-022 dòng 96) grep `0021`/`0023`/`invalid_grant` toàn tài liệu: so BR-022 ↔ §10.4.2 (c) dòng 624–638 ↔ §6.3 dòng 372–375 ↔ §12 dòng 758 ↔ §100.4 dòng 3851–3856. "BFF không giữ mật khẩu" ↔ sơ đồ dòng 586/590 (mật khẩu hiện tại lấy từ form, không từ cookie) ↔ §10.4.3 payload dòng 655 (`username`, cấm mật khẩu): khớp. "Host project 0 dòng" (§10.4.2) ↔ `D-428` ↔ `D-439` ①(1): khớp (đổi nằm ở `eCommerce.Application`) | 3 phát hiện (#29, #32, #33) |
| D2 chéo tài liệu / code / D-xx | Đối chiếu từng mục "📌 BA" của `D-439` (§10.4.2 câu chặn log, §15.4 #7 cột cách kiểm, §100.4, `TC-23` ca đơn vị + đối chứng giữ log, BR-020 giữ văn) — đủ; của `D-440` (bảng 5 nhánh + nguồn §100.2; BR-022 giữ văn **+ thêm trỏ `D-440`**; §6.3 `0021` giữ) — **thiếu trỏ `D-440` ở BR-022** (gộp vào #29). Code thật qua đồ thị (dòng `graph:` dưới): **cơ chế `D-439` thực thi được** — xem ghi chú dưới bảng | 0 phát hiện riêng (thiếu trỏ ⇒ #29) |
| D3 cơ chế thực thi | BR-020 ở Host → ca đơn vị `D-439` ①(2) (a)–(f) + đối chứng âm + `TC-23` (a)/(b) + đối chứng giữ log; ngưỡng đối chứng ở §15.4 #7 dòng 981 / §100.4 dòng 3855 tính lại theo số đo §100.3; BR-022/`D-440` → `TC-24`, `TC-25` (a), `TC-26` b (Host thật) + Vitest #4/#5 | 2 phát hiện (#30, #35) |
| D4 SQL / lệnh chạy được | Delta không có khối `sql`. Lệnh mới `. tools/nen-tang.ps1; Dat-CoBuocDoiMatKhau -Bat $true -TaiKhoan «NORMALIZED_USERNAME»` kiểm tĩnh với `tools/nen-tang.ps1:356-389` (`-Bat` Mandatory `:358`, so `NormalizedUserName` `:368`, ném `:387`) — đúng chữ ký; **chưa chạy** (ghi DB dev ngoài quyền DOCREV). Chuỗi `globalSetup` riêng ↔ `e2e/global-teardown.ts:17` (bật lại cờ `admin`) | 1 phát hiện (#36) |
| D5 test/probe/tệp có thật | `DemLoiGhiLog.cs:26-170` = lớp `DemLoiGhiLogProvider` ✅ · `:181-201` = `ThemDemLoiGhiLog` ✅ · `eCommerceHttpApiHostModule.cs:167` = `context.Services.ThemDemLoiGhiLog();` ✅ · `test/eCommerce.Tests/Observability/S16MetricTests.cs` ✅ · `tools/agents/negative-control.ps1` ✅ · `IdentityDataSeedContributor.cs` `:112`, `:129-169`, `:131`, `:140`, `:142-153`, `:145-150`, `:149`, `:155-160`, `:162-168`, `:175-176` — từng số khớp thân hàm ✅ · `tools/nen-tang.ps1:358`, `:368`, `:387` ✅ · `playwright.host-log.config.ts` ghi "kế hoạch — chưa có" (đúng) | 0 phát hiện |
| D6 nhãn tin cậy | ✅ mới ở §10.4.2 (tên tham số `ChangePasswordToken`/`NewPassword`), §10.4.3 (`username` cần, Host vô hiệu token đã dùng), §15.4 #7/#9 — đều có số đo §100.1–§100.3 đi kèm. 🔶 hạn token, biến lượt Windows/Linux, dừng cây tiến trình — giữ đúng. Câu trạng thái trong BR-020 "Log Host chưa đo" đã lỗi thời | 1 phát hiện (#31) |
| D7 14 quy tắc + đối chiếu Nhanh | #1 BR-022 kiểm chứng được qua bảng (c) + TC · #2 không có ngưỡng chi phí cho lớp che mới chạy ở mọi mức · #3 guard: bảng (c) có thứ tự + nhánh fail-closed (#4, #5), tầng 2 fail-closed · #11–#14 mermaid PASS · mục "Đối chiếu mô hình Nhanh" dòng 3776 cập nhật số dòng, máy PASS | 2 phát hiện (#34, #37) |

**Kết luận về cơ chế che giá trị (`D-439`) với code thật — thực thi được**, căn cứ:

- Điểm bọc nằm sau mọi provider mặc định: `Program.cs:11` `WebApplication.CreateBuilder(args)` (đăng ký console/debug/event source/event log
  vào `IServiceCollection` ngay khi dựng builder) → `:15` `AddApplicationAsync` chạy `ConfigureServices` của module → `eCommerceHttpApiHostModule.cs:167`
  `ThemDemLoiGhiLog()` thay **mọi** descriptor `ILoggerProvider` (`DemLoiGhiLog.cs:183-198`). `Program.cs` không thêm provider/Serilog sau
  bước đó (24 dòng). Rủi ro provider đăng ký muộn hơn đã được `D-439` ⑥ giao QA (ca "mọi `ILoggerProvider` là `DemLoiGhiLogProvider`").
- Chỗ chèn hàm che có thật: `Logger.Log<TState>` `DemLoiGhiLog.cs:142-168` chuyển thẳng `state` + `formatter` xuống provider bên trong ở `:151`;
  vì `ILogger.Log<TState>` là generic, lớp bọc gọi được `_benTrong.Log` với kiểu state thay thế + formatter mới — không cần đổi chữ ký.
- Nhánh dự phòng hiện in thông điệp **chưa che** (`:159` `formatter(state, exception)`, `:163` `state?.ToString()`, `:74` `message=`) — `D-439` ①(1)
  đã nêu sửa nhánh này và ca (c) phủ; tài liệu §10.4.2 dòng 615 trỏ đúng `:26-170`.
- Giá trị lộ ở §100.3 nằm trong đối tượng request/response của OpenIddict; mật khẩu/`access_token` bị OpenIddict tự che (0 khớp) còn tham số
  riêng của ABP thì không — phù hợp với che theo tên tham số. Định dạng chuỗi chính xác ở EventId 6075/6142 vẫn 🔶 chưa xác minh
  (`D-439` ③ tự ghi), tầng 2 fail-closed phủ trường hợp sai.

Truy vấn đồ thị vòng 5 (bắt buộc cho kết luận về code thật):

- `graph: mcp__codegraph__codegraph_explore "DemLoiGhiLogProvider Logger.Log GhiLoi ThemDemLoiGhiLog DemLoiGhiLog.cs"` → nguyên văn `DemLoiGhiLog.cs:1-223`:
  lớp `DemLoiGhiLogProvider` `:26-170`, `Logger.Log` `:142-168`, `GhiLoi` `:67-91` (in `message={thongDiep}` `:74`), `ThemDemLoiGhiLog` `:181-201`,
  `TaoBenTrong` `:203-222`; caller `ConfigureServices` của Host và Web; test `S16MetricTests.cs` gọi `CreateLogger`.
- `graph: mcp__codegraph__codegraph_explore "eCommerce.HttpApi.Host Program.cs Main CreateBuilder UseSerilog AddApplicationAsync eCommerceHttpApiHostModule ConfigureServices ThemDemLoiGhiLog"` →
  `Program.cs:1-24` (không Serilog, không `builder.Logging` sau `AddApplicationAsync`); `UseSerilog` "Not in the index" (không có trong repo);
  `eCommerceWebModule.cs:96` cũng gọi `ThemDemLoiGhiLog` (khớp `D-439` "tiến trình Web hưởng cùng lớp che"). Dòng `:167` xác nhận lại bằng `Read`.
- `graph: mcp__codegraph__codegraph_explore "eCommerceIdentityDataSeedContributor BatBuocDoiMatKhauAsync LaMoiTruongPhatTrien"` → nguyên văn
  `IdentityDataSeedContributor.cs:1-177`; mọi số dòng mới trong delta (BR-011, BR-019, §5.2, §11, §12, `TC-22`, Q4, §15.4 #9, mục đối chiếu) khớp.

## Phát hiện

Vòng 5: **0 P1 · 2 P2 · 7 P3** — #26–#28 của vòng 4 đều đã đóng (bảng "Vòng trước"); #29–#37 mới.

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 29 | P2 | §1 BR-022 dòng 96 ↔ §10.4.2 (c) hàng #3 dòng 631 | Hai quy tắc trái nhau cho `invalid_grant` có mô tả **lạ** (vd khoá tài khoản, user bị vô hiệu — §10.4.2 dòng 635–638 tự ghi "chưa đo"): BR-022 (giữ nguyên văn) "mọi `invalid_grant` khác ⇒ `0020` + xoá token", bảng `D-440` #3 "mô tả không rỗng ngoài tập ⇒ `0021`" (BR-022 xác định nhánh chính sách bằng **dương tính**, bảng xác định bằng **loại trừ**). `D-440` 📌 yêu cầu "BR-022 … chỉ thêm trỏ `D-440`" — chưa thêm. Hệ quả: QA viết Vitest "mô tả lạ ⇒ `0021`" theo `D-440` ⑥, `rev`/FE đọc BR-022 thì đòi `0020` — một trong hai đỏ; token đều bị xoá nên không lộ/không sai dữ liệu, chỉ sai mã + thông điệp | BA sửa vế ánh xạ trong BR-022 cho khớp bảng (c): "ánh xạ theo bảng §10.4.2 (c) (`D-440`): tập đóng 3 chuỗi đo được ⇒ `0020`; `invalid_grant` mô tả khác không rỗng ⇒ `0021`; rỗng ⇒ `0020`; còn lại ⇒ `0023`" — là đổi văn BR, ghi vào hàng v1.13 phần quy phạm (người duyệt xem lại); hoặc ORCH gọi DEC nếu muốn giữ nguyên văn BR-022 |
| 30 | P2 | §15.4 #7 dòng 981 ("số dòng mang dấu che **≥** 3 + 6 + 7") · §100.4 dòng 3855 | Ngưỡng đối chứng giữ log không đạt được nếu đếm theo **dòng**: 3/6/7 ở §100.3 là số dòng khớp **theo từng giá trị**, một dòng 6075 của lời gọi đổi chứa **cả** `ChangePasswordToken` lẫn `NewPassword` — chính §100.3 lượt 2 cho thấy một lời gọi đổi duy nhất được đếm 1 + 1. Lượt 1 có tối đa 3 dòng 6142 + 7 dòng 6075 = 10 dòng phân biệt < 16 ⇒ `be` đo lại đúng nguyên văn sẽ báo "đối chứng giữ log hỏng" ⇒ dừng code BFF + gọi lại DEC dù lớp che chạy đúng (hoặc người đo tự nới ngưỡng) | Ghi lại ngưỡng theo **lần xuất hiện theo tên**: số dòng 6142 chứa `"changePasswordToken": «dấu che»` ≥ 3, số dòng 6075 chứa `"ChangePasswordToken": «dấu che»` ≥ 6, chứa `"NewPassword": «dấu che»` ≥ 7 (tầng 1 giữ tên khoá nên đếm được); dòng tầng 2 đếm riêng |
| 31 | P3 | §1 BR-020 dòng 96 ("Log Host chưa đo — phép đo + phương án nếu lộ ở §15.4 #7") | Câu trạng thái đã sai sau §100.3 (đã đo: lộ ở lượt 1 và lượt 2, chặn theo `D-439`). Không đổi quy phạm nhưng người đọc BR sẽ tưởng chưa có số đo; `D-439` 📌 cho phép BA cập nhật câu này khi DOCREV yêu cầu | Thay bằng "Log Host đã đo §100.3 (lộ ở cả hai lượt) — chặn bằng che giá trị `D-439` (§10.4.2), đo lại §15.4 #7", giữ nguyên phần quy phạm của BR-020 |
| 32 | P3 | §6.3 hàng `eCommerce:Web:0023` dòng 375, cột điều kiện | Cột ghi "Host không truy cập được / `5xx`", trong khi bảng (c) #5 dòng 633 xếp thêm vào `0023`: 4xx có `error` ≠ `invalid_grant` (`invalid_request`, `invalid_client`), body không đọc được, hết giờ. Người tra §6.3 để viết test/hướng dẫn vận hành sẽ thiếu các ca này | Sửa cột điều kiện hàng `0023` theo #5 (hoặc trỏ "bảng §10.4.2 (c) #5") |
| 33 | P3 | §6.3 hàng `0021` dòng 373 ("Mật khẩu mới chưa đạt yêu cầu:" + nguyên văn lý do) ↔ bảng (c) #3 dòng 631 | #3 là nhánh **loại trừ** (mọi `invalid_grant` mô tả lạ), nên một mô tả không phải chính sách (khoá tài khoản — §10.4.2 ghi "rơi vào #3 hoặc #5") sẽ hiện "Mật khẩu mới chưa đạt yêu cầu: «mô tả khoá tài khoản»" — thông điệp sai bản chất | Đổi tiền tố hàng `0021` sang câu trung tính (vd "Máy chủ từ chối đổi mật khẩu:" + nguyên văn), hoặc ghi rõ chấp nhận sai lệch này ở §10.4.2 (c) cạnh dòng "⚠️ Chưa đo" |
| 34 | P3 | §10.4.2 (c) #2 dòng 630 (`Invalid username or password!` ⇒ `0020`) ↔ §6.3 dòng 372 | Người dùng gõ sai **mật khẩu hiện tại** ở màn đổi nhận "Phiên đổi mật khẩu đã hết hạn. Vui lòng đăng nhập lại." — không biết mình gõ sai, đăng nhập lại (đúng mật khẩu ở `/login`) rồi có thể gõ sai lại ở màn đổi; số lần sai này có cộng vào khoá tài khoản của Identity không — chưa đo | Hoặc thêm thông báo riêng cho hằng này (cùng mã `0020`, khoá `?error=` khác — không vi phạm BR-024 vì Host đã xác nhận tài khoản trước đó), hoặc ghi rõ đây là lựa chọn UX đã chấp nhận của `D-440` |
| 35 | P3 | `TC-23` dòng 832, "Đối chứng giữ log" ("≥ 1 dòng … EventId 6075 **và** ≥ 1 dòng EventId 6142, các dòng đó mang **dấu che**") | Hai chỗ đọc được theo cách làm test đỏ sai: (i) "các dòng đó" dễ hiểu là **mọi** dòng 6075/6142 — nhưng 6075 của lời gọi đăng nhập đầu và 6142 của phản hồi thành công không chứa tên nhạy cảm nên **không** có dấu che; (ii) câu thay thế tầng 2 (`D-439` ①(1): "câu cố định nêu category + EventId") không nói có chứa dấu che — nếu tầng 2 kích hoạt, đối chứng đỏ dù không lộ | Ghi: "≥ 1 dòng 6075 chứa `"ChangePasswordToken": «dấu che»` và ≥ 1 dòng 6142 chứa `"changePasswordToken": «dấu che»`"; nêu câu tầng 2 mang một dấu che cố định riêng và được tính (hoặc tính là đỏ có chủ đích — chọn một, ghi ra) |
| 36 | P3 | `TC-23` dòng 832, tiền điều kiện `globalSetup` của cấu hình riêng ("tạo tài khoản … **đặt lại** mật khẩu … 🔶 chưa xác minh API") | Nếu dùng API Identity của ABP để tạo/đặt lại mật khẩu tài khoản thử thì cần token `admin`; nhưng `apps/admin-web/e2e/global-teardown.ts:17` của cấu hình chính **bật lại** cờ buộc đổi của `admin` khi lượt chính kết thúc — script `e2e` nối hai lượt host-log **sau** `playwright test` ⇒ xin token `admin` nhận `changePasswordToken` ⇒ `globalSetup` đỏ vì lý do môi trường (fail-closed, không xanh giả) | Ghi rõ `globalSetup`/`globalTeardown` riêng tự tắt rồi bật lại cờ `admin` như `e2e/global-setup.ts:28` / `global-teardown.ts:17`, **hoặc** làm toàn bộ việc chuẩn bị tài khoản thử bằng `apps/admin-web/e2e/support/psql.ts` (đã có) — không phụ thuộc token `admin` |
| 37 | P3 | §10.4.2 câu "độc lập với mức log" (dòng 612–618) + `D-439` ①(1) "với **mọi** category và **mọi** mức: tính thông điệp đã format" | Lớp bọc nằm **trên từng** provider (`DemLoiGhiLog.cs:190-198`), nên làm đúng nguyên văn thì mỗi bản ghi bị format + quét một lần **cho mỗi** provider (console, debug, event source, event log) kể cả provider bên trong đang tắt — không có ngưỡng chi phí (quy tắc #2); lượt 2 đã đo 11 339 dòng | Ghi thêm: chỉ che khi `_benTrong.IsEnabled(logLevel)` đúng (provider tắt thì không ghi gì, không làm yếu BR-020), hoặc nêu ngưỡng chi phí chấp nhận được + cách đo |

## Thay đổi quy phạm so với v1.12 (đối chiếu `D-xx`)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # | Thay đổi | Vị trí trong v1.13 | `D-xx` đỡ? | Ghi chú |
|---|---|---|---|---|
| Q22 | Chặn lộ log Host bằng che giá trị theo tên tham số trong `DemLoiGhiLogProvider` (+ lớp tĩnh cùng thư mục), thay câu "cách chặn là cấu hình log, không phải mã"; bỏ khuyến nghị `OpenIddict.Server = Warning` | §10.4.2 dòng 612–618; §15.4 #7 dòng 981; §100.4 dòng 3847–3850 | **Có** — `D-439` ①(1)(4) | Cơ chế thực thi được với code thật (mục "Đã kiểm"); ngưỡng đối chứng ⇒ #30 |
| Q23 | `TC-23` thêm đối chứng giữ log (EventId 6075/6142 mang dấu che) + ca đơn vị kèm (không tính vào 32) + ca "mọi `ILoggerProvider` là `DemLoiGhiLogProvider`" | `TC-23` dòng 832 | **Có** — `D-439` ①(2)(3), ⑥ | Diễn đạt đối chứng ⇒ #35 |
| Q24 | Bảng ánh xạ 5 nhánh phản hồi lời gọi đổi; 3 hằng chuỗi đo được | §10.4.2 (c) dòng 624–638; §100.4 dòng 3851–3856 | **Có** — `D-440` ① | BR-022 chưa khớp + thiếu trỏ ⇒ #29; §6.3 ⇒ #32, #33 |
| Q25 | `D-428` (a) đã xảy ra ⇒ màn "Sẵn sàng" 3 ô (thêm "Mật khẩu hiện tại"); payload cookie gồm `username`; sơ đồ gửi `username` + mật khẩu hiện tại + `ChangePasswordToken` + `NewPassword` | §10.4.5 dòng 716, 723; §10.4.3 dòng 655; sơ đồ dòng 586, 590 | **Có** — `D-428` (a), `D-429`, số đo §100.2 | Khớp §100.2 (thiếu `password` ⇒ `400 invalid_request`) |
| Q26 | Bảng "Hành vi Host đã đo" (thu hồi token trước mỗi grant, đổi thất bại không tiêu token, đổi thành công tiêu token, hạn chưa đo) | §10.4.2 dòng 640–649 | Số đo §100.2 (không cần `D-xx`) | Mỗi hàng có dòng nguồn tương ứng ở §100.2 dòng 3808–3819 |

Không đổi: số BR (24), số TC (32); văn BR-020/BR-022 giữ (chính điều này sinh #29, #31). Số dòng `IdentityDataSeedContributor.cs` cập nhật đúng.

## Không kiểm được

- D4: lệnh `Dat-CoBuocDoiMatKhau -Bat $true -TaiKhoan «…»`, phép đo lại lượt 1/lượt 2 (`D-439` ①(3)), script `e2e` hai lượt — **chưa chạy**: ghi DB dev, khởi Host/Playwright, tạo/xoá DB tạm đều ngoài quyền DOCREV. Delta không có khối `sql`.
- Định dạng chuỗi OpenIddict ghi ở EventId 6075/6142 (dạng `"tên": giá trị`) — không có mã nguồn OpenIddict trong repo; `D-439` ③ tự ghi 🔶, tầng 2 fail-closed phủ. Không thành phát hiện.
- `kiem-link-tai-lieu.ps1` không chạy vòng này (shell của vai chỉ đọc); đường dẫn backtick mới trong delta đã kiểm từng tệp ở D5.
- `docs/agents/hang-doi-xem-lai.md` và phần `decisions.md` ngoài `D-439`/`D-440`: không thuộc phạm vi kiểm vòng này.
- Dòng ngoài các hunk và ngoài các đoạn đọc lại ở mục "Đã đọc": không đọc lại vòng này.

## Vòng trước (chỉ vòng 4)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng 4 (10/12/2026, delta v1.11 → v1.12): DOC-OK — 0 P1 · 0 P2 · 3 P3 (#26–#28). Vòng 3: DOC-OK (#20–#25 đóng ở vòng 4). Vòng 2: DOC-OK. Vòng 1: DOC-CHANGES.

| # vòng 4 | Trạng thái | Mức lúc đó | Vấn đề vòng 4 (tóm tắt) | Bằng chứng đóng (vòng 5) |
|---|---|---|---|---|
| 26 | đã đóng | P3 | Lệnh mẫu `Dat-CoBuocDoiMatKhau -TaiKhoan «user»` thiếu `-Bat`, sai dạng tên | `TC-23` dòng 832: `. tools/nen-tang.ps1; Dat-CoBuocDoiMatKhau -Bat $true -TaiKhoan «NORMALIZED_USERNAME»` + dẫn `:358`, `:368`, `:387` — khớp `tools/nen-tang.ps1` |
| 27 | đã đóng | P3 | `globalSetup` không đặt lại mật khẩu giữa hai lượt | `TC-23` dòng 832: `globalSetup` **mỗi lượt** tạo nếu chưa có, đặt lại mật khẩu (hoặc xoá-tạo lại) rồi bật cờ; mật khẩu mới khác nhau giữa hai lượt; đăng nhập buộc-đổi đúng một lần mỗi lượt. Phụ thuộc token `admin` còn sót ⇒ #36 mới |
| 28 | đã đóng | P3 | `TC-23` thiếu lưu ý 🔶 của `D-437` (biến lượt trên Windows, dừng cây tiến trình) | `TC-23` dòng 832: 🔶 chưa chạy cho cách đặt biến lượt (nêu `cmd` làm hỏng dạng `TC23_LUOT=1 …`) và dừng cây tiến trình cả Host lẫn Next trên hai hệ; FE đo, ghi testplan |

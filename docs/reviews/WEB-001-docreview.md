# Doc review — WEB-001 UI admin: khung, đăng nhập, menu, phân quyền (delta v1.13 → v1.14, code FE N207 + `D-443` — WP-53 `W53-3`)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` (v1.14 chưa commit, 3924 dòng) — so với `HEAD` (v1.13, commit `bf70cf0`) bằng `git diff --` |
| Ngày · vòng | 11/12/2026 · vòng 6, kiểm nhanh trên delta (vòng 5 10/12/2026: DOC-OK, 0 P1 · 2 P2 · 7 P3 #29–#37; vòng 4/3/2: DOC-OK; vòng 1: DOC-CHANGES) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ `git diff` của tài liệu (17 hunk: dòng 11, 168, 327, 372–376, 563–580, 595–596, 617–627, 641, 667–670, 681, 687–701, 722–727, 739–743, 855–859, 967–968, 1007–1010, 1022–1023, 3805–3806, kèm 1–3 dòng ngữ cảnh) + đọc lại dòng 96 (§1 BR-008/BR-020/BR-022), 3873–3924 (§100.4, §100.5), dòng 326, 661, 700–703, 957, 964. `docs/nhanh/decisions.md` dòng 468 (`D-440`), 471 (`D-443`). Code: 9 tệp FE (toàn tệp, qua đồ thị) + `DemLoiGhiLog.cs` 1–296, `CheBiMatLog.cs` 1–70, `password-change.test.ts` 122–315, `password-change-guards.test.ts` 30–50, `messages/vi.json` 2010–2030 |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 ("KET QUA: DAT": 16/16 heading, 32/32 BR có test, mục đối chiếu Nhanh dòng 3796, §15 còn 10 dòng `Open`) · `npm --prefix tools run check:mermaid` → exit 0, 215 khối, 0 lỗi (gồm sơ đồ §10.4.2 đổi nhánh `alt`) |

Trọng tâm vòng 6 (theo ORCH): (a) các đoạn sửa ở v1.14 khớp code FE N207 + `D-440`/`D-443` không; (b) P2 #29, #30 của vòng 5 đã đóng chưa.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | BR-022 (dòng 96) ↔ §10.4.2 (c) ↔ §6.3 `0020`–`0024` ↔ §3 #3/#3a ↔ §10.4.5 ↔ `TC-24`/`TC-25`: khớp. Ngoại lệ "lượt render sau server action" (§10.4.3 dòng 692–698) ↔ hàng "Rỗng" §10.4.5 dòng 740 ↔ `TC-24` (c): cùng nêu ngoại lệ, khớp. `D-443` "GET trang không log" ↔ `TC-24` (c) "0 dòng log `0020`" ↔ `TC-25` (c) "1 dòng": khớp. §15.4 #7 "Còn lại" ↔ §10.4.2 dòng 625 (cùng v1.14) | 2 phát hiện (#38, #39) |
| D2 chéo tài liệu / code / D-xx | Từng câu as-built mới đối chiếu với code qua đồ thị (dòng `graph:` dưới): `sendPasswordChange` (`password-change.ts:69-93`) đúng 5 nhánh `D-440` (trim, tập đóng 3 hằng `:59-63`, rỗng ⇒ `0020`, log `0020 status=` `:83`, `0023` `:91`, lỗi mạng/hết giờ bắt ở `:88-90`); `requestPasswordChange` hạn 15 s `auth.ts:61`; `0024` chỉ khi `error_description = ShouldChangePasswordOnNextLogin` không token (`auth.ts:93-103`, log `:101`) ⇒ `page.tsx:47-49`; `PasswordChangeRequired` `#held` + `of` (`auth.ts:68-80`); `login` thứ tự bắt lỗi `page.tsx:35-51`; middleware `:10-12`, matcher `:44-46`; `AUTH_SECRET` `config.ts:31` dùng ở `auth.ts:108`, `password-change.ts:30`, `:40`; `Secure` theo `NODE_ENV` `:20`; trang `page.tsx:13-20` bỏ redirect khi có `next-action`/`multipart/form-data`, không log; action `:23-27` log hằng rồi xoá + redirect (`D-443` ①: literal, trước `clearToken`/`redirect` — đúng). Chuỗi §6.3 khớp `messages/vi.json:2012-2029` | 3 phát hiện (#41, #42, #43) |
| D3 cơ chế thực thi | `D-443` (1 dòng hằng, 0 nội suy) → Vitest `password-change.test.ts:256-268` so **nguyên mảng** đối số `console.warn` (hai ca: không cookie, cookie rác) + `:308-314` "GET không log"; `D-440` → `:199-247`; TC-28a N = 1 → `password-change-guards.test.ts:42-45` (`auth.ts:46` là chỗ khớp duy nhất) | 0 phát hiện |
| D4 SQL / lệnh chạy được | Delta không có khối `sql`/`powershell`/`bash` mới | 0 phát hiện |
| D5 test/probe/tệp có thật | `app/login/change-password/{page.tsx,actions.ts}`, `components/login/ChangePasswordForm.tsx`, `lib/password-change{,.test,-guards.test}.ts` ✅ (chưa commit) · `CheBiMatLog.cs:15-69` ✅ · `DemLoiGhiLog.cs:145-237` (Logger.Log + `TimBanChe`), `:251-273` (`ThemDemLoiGhiLog`) ✅ · `test/eCommerce.Tests/Observability/D439CheBiMatLogTests.cs` ✅ · `test/eCommerce.IntegrationTests/Wp53SeedBuocDoiMatKhauTests.cs` ✅, commit `726859b` ✅ · `password-change.test.ts:176-196`, `:256-268`, `:308-314` ✅ · `:299` ✗ | 1 phát hiện (#40) |
| D6 nhãn tin cậy | Mọi nhãn "kế hoạch WP-53" đổi thành "code N207 — chưa đo Host thật (`W53-4`)" / 🔶 — đúng mức (chỉ có Vitest `fetch` giả). §6.2 🔶 đúng. §15.4 #9 ✅ có commit + tệp test. §15.4 #7 ✅ "đã đo lại" có số §100.5 (3 · 8 · 7; 1 · 1 · 1; tầng 2 = 0) — khớp bảng dòng 3911–3916 | 0 phát hiện riêng (nhãn lỗi thời ⇒ #39) |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard: bảng (c) đủ 5 nhánh + ngoại lệ render có phân tích "client giả header" (không mở thêm đường vào — đối chiếu code: trang không truyền token/email xuống form, action không token ⇒ `0020`, 0 lời gọi Host) · #11–#14 mermaid PASS · mục đối chiếu Nhanh dòng 3805 cập nhật `D-424` ② (b); dòng `D-12` chưa cập nhật (⇒ #42) | 0 phát hiện riêng |

Truy vấn đồ thị vòng 6 (bắt buộc cho kết luận về code thật):

- `graph: mcp__codegraph__codegraph_explore "apps/admin-web/lib/password-change.ts sendPasswordChange apps/admin-web/app/login/change-password/actions.ts page.tsx"` →
  nguyên văn `password-change.ts:1-93`, `actions.ts:1-55`; `changePasswordAction → requestPasswordChange → passwordGrant → postToken`, `→ sendPasswordChange`, `→ clearToken`.
- `graph: mcp__codegraph__codegraph_explore "auth.ts postToken passwordGrant requestPasswordChange PasswordChangeRequired PasswordChangeContactAdmin authorize; login/page.tsx login LoginPage; ChangePasswordPage"` →
  nguyên văn `auth.ts:1-193`, `app/login/page.tsx:1-94`, `app/login/change-password/page.tsx:1-32`; `requestToken` chỉ còn caller `jwt` (refresh, `:168`).
- `graph: mcp__codegraph__codegraph_explore "middleware.ts middleware config matcher; ChangePasswordForm ChangePasswordState FIELDS; LoginForm; config.ts AUTH_SECRET"` + `"LoginForm.tsx LoginForm"` →
  nguyên văn `middleware.ts:1-46`, `config.ts:1-42`, `ChangePasswordForm.tsx:1-85`, `LoginForm.tsx:1-85`.
- `graph: mcp__codegraph__codegraph_explore "DemLoiGhiLogProvider Logger.Log IsEnabled ThemDemLoiGhiLog CheBiMatLog"` → nguyên văn `DemLoiGhiLog.cs:1-296`
  (`Log` `:145-191` có `DaTat` `:153-156` trả sớm khi provider bên trong tắt mức), `CheBiMatLog.cs:1-70`; test `D439CheBiMatLogTests.cs` (tên ca (a)–(f), `:403` IsEnabled false, `:438` mọi `ILoggerProvider`).

## Phát hiện

Vòng 6: **0 P1 · 0 P2 · 6 P3** — #29, #30 (P2 vòng 5) **đã đóng** (bảng "Vòng trước"); #38–#43 mới.

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 38 | P3 | §10.4.2 dòng 625 ("Chi phí format + quét lặp lại ở **mỗi** provider được bọc (kể cả provider đang tắt mức đó) … nợ Q23") · §15.1 Q23 dòng 967 (`DemLoiGhiLog.cs:142-168`, `:190-198`, "`Log` chuyển tiếp không kiểm `IsEnabled`", "trả lời trước khi `be` code lớp che") | Trái code đã có: `DemLoiGhiLog.cs:152-156` `if (DaTat(logLevel)) return;` — provider tắt mức thì không format/không quét (chính §100.5 dòng 3895 ghi "chạm nợ Q23 hướng (a)"); số dòng trỏ vào thân cũ. Q23 vẫn `Open` dù code đã chọn (a) | Đóng Q23 theo as-built (a) (qua DEC/`D-xx` nếu coi là quyết định, hoặc ghi "giải bằng code `W53-2`, §100.5"); bỏ vế "kể cả provider đang tắt" ở §10.4.2; cập nhật số dòng `:145-191`, `:251-273` |
| 39 | P3 | §15.4 #7 dòng 1007 ("**Còn lại:** ca đơn vị `D-439` ①(2) + đối chứng âm (§100.5)") · §100.4 dòng 3881–3887 ("⛔ Code BFF **vẫn dừng**…", "`TC-21`/`TC-22`: chờ QA") · §100.5 dòng 3924 | Lỗi thời và trái §10.4.2 dòng 625 (cùng v1.14) — ca đơn vị đã có trong `test/eCommerce.Tests/Observability/D439CheBiMatLogTests.cs` (commit `726859b`: (a)–(f), IsEnabled false `:403`, mọi `ILoggerProvider` `:438`); `TC-21`/`TC-22` đã có (§15.4 #9 tự ghi); code BFF đã viết. Người đọc §15.4/§100 sẽ tưởng `W53-2` chưa xong | Sửa "Còn lại" thành: ca đơn vị đã có (`726859b`); đối chứng âm — ghi trạng thái thật (đã chạy/chưa, kèm nguồn); §100.4 thêm một dòng "đã giải ở §100.5" thay vì để ⛔ |
| 40 | P3 | §10.4.3 dòng 698 ("Ca Vitest: `apps/admin-web/lib/password-change.test.ts:299`") | Dòng 299 thuộc ca "0022 giữ form; lỗi kết thúc gỡ form" (`:295-306`), không phải ca lượt render sau server action | Trỏ `:308-314` (render có `next-action` không redirect, không log) + `:256-268` (gửi không token ⇒ `0020`, 0 lời gọi Host) |
| 41 | P3 | §6.3 hàng `0022` dòng 374 (`actions.ts:33-34`) · §10.4.3 dòng 687 (`:32-34`) · §10.4.5 hàng `missing` dòng 741 (`actions.ts:33`) · §6.2/§10.4.1 (`actions.ts:15-54`) | Lệch một dòng: `missing` ở `actions.ts:34`, `mismatch` (`0022`) ở `:35`, `:33` là chú thích; hàm kết thúc ở `:55` | Sửa thành `:34-35` (§6.3, §10.4.3), `:34` (§10.4.5), `:15-55` |
| 42 | P3 | §6.2 dòng 326 (`login/page.tsx:17-36`, `auth.ts:57-64`) · §10.4.3 dòng 661 (secret "mà `auth.ts:39` đang dùng") · mục đối chiếu dòng 3806 (`D-12`: `auth.ts:18-20`, `:57-64`) | Hàng v1.14 §15.5 ghi "cập nhật số dòng `auth.ts`/`page.tsx`" nhưng các chỗ này còn trỏ thân cũ: `login` nay ở `page.tsx:24-52`, grant `password` ở `auth.ts:44-52` (literal `:46`), secret ở `config.ts:31` (dòng 723 đã ghi đúng) | Cập nhật ba chỗ; dòng 661 có thể giữ văn lịch sử nhưng thêm "(nay `config.ts:31`)" |
| 43 | P3 | §1 BR-008 (a) dòng 96 ("lời gọi đổi mật khẩu `D-428`, đi qua `requestToken` sẵn có") | Trái as-built: đăng nhập và lời gọi đổi đi qua `passwordGrant` + `postToken` (`auth.ts:44-62`, `:126`); `requestToken` nay chỉ còn nhánh refresh (`:168`). Phạm vi một tệp vẫn giữ (TC-28a xanh) nên không sai hành vi, nhưng `rev` đọc BR có thể đòi refactor ngược | Thay "đi qua `requestToken` sẵn có" bằng "dựng tại một chỗ `passwordGrant` (`auth.ts:44-52`)" — là chữ trong BR ⇒ ghi vào hàng v1.14 §15.5 phần "làm rõ, không quy phạm" để người duyệt thấy |

## Không kiểm được

- D4: delta không có khối lệnh mới; không chạy Host/Next/Playwright (ngoài quyền DOCREV). Câu "FE đã đo" về việc Next render lại trang sau server action xoá cookie (§10.4.3 dòng 692–694) — **chưa đo** bởi DOCREV; chỉ có ca Vitest giả header.
- Đối chứng âm `D-439` ①(2) (`tools/agents/negative-control.ps1`) đã chạy hay chưa — không có bằng chứng trong tài liệu hay testplan đã đọc (gộp vào đề nghị #39).
- `kiem-link-tai-lieu.ps1` không chạy (shell chỉ đọc); đường dẫn backtick mới trong delta đã kiểm từng tệp ở D5.
- Dòng ngoài các hunk và ngoài các đoạn đọc lại ở mục "Đã đọc": không đọc lại vòng này.

## Vòng trước (chỉ vòng 5)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Vòng 5 (10/12/2026, delta v1.12 → v1.13): DOC-OK — 0 P1 · 2 P2 · 7 P3 (#29–#37). Vòng 4: DOC-OK (#26–#28 đóng ở vòng 5).

| # vòng 5 | Trạng thái | Mức lúc đó | Vấn đề vòng 5 (tóm tắt) | Bằng chứng (vòng 6) |
|---|---|---|---|---|
| 29 | đã đóng | P2 | BR-022 "mọi `invalid_grant` khác ⇒ `0020`" trái bảng (c) #3 | BR-022 dòng 96 nay: "tập đóng 3 chuỗi ⇒ `0020`; mô tả khác không rỗng ⇒ `0021` + nguyên chuỗi; rỗng/thiếu ⇒ `0020`; còn lại ⇒ `0023`", trỏ `D-440` — khớp §10.4.2 (c) và code `password-change.ts:80-91`; hàng v1.13 §15.5 ghi "người duyệt đặc tả xem lại" |
| 30 | đã đóng | P2 | Ngưỡng đối chứng giữ log đếm theo dòng không đạt được | §15.4 #7 dòng 1007, §100.4 dòng 3883–3884, `TC-23`: đếm **lần che theo tên** (6142 `changePasswordToken` ≥ 3, 6075 `ChangePasswordToken` ≥ 6, `NewPassword` ≥ 7; lượt 2 mỗi tên ≥ 1; tầng 2 đếm riêng); số đo §100.5 dòng 3911–3916 đạt (3 · 8 · 7) |
| 31 | đã đóng | P3 | Câu trạng thái BR-020 "Log Host chưa đo" | BR-020 dòng 96: "đã đo §100.3 … che giá trị `D-439` … đo lại §15.4 #7" |
| 32 | đã đóng | P3 | §6.3 `0023` thiếu các ca nhánh #5 | §6.3 dòng 375 liệt kê đủ nhánh #5 + hạn 15 s |
| 33 | đã đóng | P3 | Tiền tố `0021` sai bản chất với mô tả lạ | Chuyển thành nợ có chủ Q21 (§6.3 dòng 373 ghi) |
| 34 | đã đóng | P3 | Sai mật khẩu hiện tại ở màn đổi nhận "phiên hết hạn" | Chuyển thành nợ Q22 |
| 35 | đã đóng | P3 | Đối chứng giữ log `TC-23` mơ hồ | `TC-23` dòng 854: chứa theo tên, không đòi mọi dòng, tầng 2 không tính (đỏ có chủ đích) |
| 36 | đã đóng | P3 | `globalSetup` phụ thuộc token `admin` sau `global-teardown.ts:17` | `TC-23` dòng 854: chọn (i) tắt/bật cờ bằng `psql` hoặc (ii) `support/psql.ts` |
| 37 | đã đóng | P3 | Chi phí che ở provider tắt mức | Thành Q23; code `W53-2` đã làm hướng (a) — văn chưa theo ⇒ #38 mới |

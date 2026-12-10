# Review code `WEB-001` (WP-53, đổi mật khẩu lần đầu) — 11/12/2026

- Phiên N208, hàng `W53-4` bước F5 (chuỗi `gd3-2`) · vai REV
- Nhánh: `feat/gd3-wp53-doi-mat-khau` · base `origin/tich-hop/gd3-2` · head `ea4a1ec`
- Diff (`git diff --numstat origin/tich-hop/gd3-2...HEAD`): 46 tệp, +4447/−128. Không có migration.
  - Mã chạy thật: ~667 dòng (FE `app/login/**`, `components/login/*`, `lib/auth.ts`, `lib/password-change.ts`, `lib/config.ts`,
    `middleware.ts`, `messages/*.json`, `package.json`; BE `CheBiMatLog.cs`, `DemLoiGhiLog.cs`, `IdentityDataSeedContributor.cs`;
    `Directory.Packages.props`), cộng 74 dòng `tools/test-cong-kiem.ps1`
  - Test: ~2 593 dòng · Tài liệu + state: ~1 260 dòng
- SRS: `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` v1.14 (đã đọc §1 BR, §10.4, §11, §14.1)
- Quyết định đối chiếu: `D-424` … `D-443`. Testplan: `docs/tests/WEB-001-testplan.md`

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | Luồng §10.4.2 khớp code: `authorize` ném `PasswordChangeRequired` (token ở trường private `#held`, không vào `message`/`code`), `login` bắt trước nhánh `invalid`, cookie JWE `salt` = tên cookie, so `exp` không dung sai; `sendPasswordChange` đúng bảng (c) `D-440` (tập đóng 3 chuỗi, rỗng ⇒ `0020`, khác ⇒ `0021` nguyên văn, còn lại ⇒ `0023`); mọi nhánh gọi Host đều xoá cookie (`actions.ts:47`), `missing`/`0022` giữ token; `D-443` một dòng log hằng; middleware xoá cookie ở `GET /login` không điều kiện (`D-435`). Seed BR-019 (`IdentityDataSeedContributor.cs`): một nguồn môi trường, chỉ `Development` (trim, không phân biệt hoa thường) gỡ cờ, ghi chỉ khi đổi; còn lại bật cờ + `stderr`. Mã lỗi đúng dải `0020`–`0024` (`D-433`). |
| B. Tiền, tồn kho, dữ liệu | Không chạm tiền/tồn kho/migration. Seed chỉ đổi cờ của đúng `admin@abp.io`. Test tích hợp seed chạy trên DB tạm của container (`Wp53MoiTruongTienTrinh.cs:18-21`, chặn chuỗi kết nối DB dev); E2E dùng tài khoản thử riêng `e2e_pw_*`, không đụng cờ hay mật khẩu `admin`. |
| C. Bảo mật & multi-tenant | Token chỉ ở cookie `HttpOnly`/`SameSite=Strict`/`Path=/login/change-password`; không qua URL/props/hidden input; log BFF chỉ mã + status + `error` đã lọc `[a-z_]{1,64}`. Host: che theo tên khoá ở lớp bọc provider (`D-439`), tầng 2 fail-closed, lỗi khi che ⇒ bỏ bản ghi, không in exception. Grant `password` chỉ ở `passwordGrant` (`lib/auth.ts:44-52`, `D-430`). Không thêm endpoint/`[AllowAnonymous]` ở Host. Không có `MapInboundClaims`/`AddAlwaysAllowAuthorization`. |
| D. Test & vận hành | Tự chạy: `pnpm test` (admin-web) 14 tệp / **202 passed**; `pnpm typecheck` không lỗi; `dotnet test test/eCommerce.Tests --no-build --filter FullyQualifiedName~Observability` **52/52 passed**. Không chạy lại E2E/integration (giữ cờ `admin` trên DB dev = true). Testplan có 11 dòng negative control đỏ→xanh (NC-5…NC-15) + 4 + 4 dòng của `W53-2`/`W53-3`; không thấy `skip`/`only`/`todo` trong test mới. Mọi BR thuộc WP-53 (008, 011, 019–024) đã có ca. |

Chưa soi (hết lượt): chưa đọc từng dòng `e2e/support/bff-rieng.ts`, `e2e/host-log/tc-23-token-khong-lo.spec.ts`,
`test/eCommerce.IntegrationTests/Wp53SeedBuocDoiMatKhauTests.cs`, `test/eCommerce.Tests/Observability/D439CheBiMatLogTests.cs`
(chỉ dò theo từ khoá); chưa đọc diff `tools/test-cong-kiem.ps1` (`D-442`); chưa chạy `dotnet build --no-incremental`, E2E, `kiem-tat-ca.ps1`.

graph: `codegraph_explore "middleware redirectBusinessId config matcher apps/admin-web/middleware.ts; authorize signIn callbacks redirect apps/admin-web/lib/auth.ts"` -> matcher `middleware.ts:45` phủ `/login`; `authorize` -> `throwIfPasswordChangeRequired` (`auth.ts:86-104`), grant `password` duy nhất ở `passwordGrant` `:44-52`.
graph: `codegraph_explore "DemLoiGhiLogProvider Logger Log TimBanChe DaTat GhiLoi ThemDemLoiGhiLog TaoBenTrong CheBiMatLog.Che"` -> `Log` (`DemLoiGhiLog.cs:145`) -> `TimBanChe` (`:210`) -> `Che` (`CheBiMatLog.cs:52`); `ThemDemLoiGhiLog` bọc mọi descriptor `ILoggerProvider` (`:253-273`).
graph: `codegraph_explore "FallbackPolicy RequireAuthenticatedUser AddAuthorization eCommerceWebModule ConfigureServices"` -> không có ký hiệu nào trong index; `git grep FallbackPolicy|RequireAuthenticatedUser` ở `HEAD`, `origin/tich-hop/gd3-2`, `main` (`src`, `modules`) = 0 ⇒ có từ trước WP-53.

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | toàn diff `origin/tich-hop/gd3-2...HEAD` | Phạm vi vượt trần K-04 (~600 dòng, trừ migration): mã chạy thật ~667 dòng + 74 dòng `tools/`, cộng ~2 593 dòng test. WP gom 4 hàng (`W53-1`…`W53-4`) vào một nhánh nên PR gộp sẽ khó review một lượt. | `git diff --numstat` (bảng ở đầu) | Không cần tách code. Khi mở PR xếp chồng (`D-216`), mô tả PR liệt kê commit theo lớp (BE che log `1ec903f` · seed `77d3320` · gói `380ea2d` · FE `ec7531e` · test `726859b`/`ea4a1ec` · `Y10` `8f9610c`) để người review đi theo commit; ghi phần vượt trần + lý do vào PR. |
| 2 | P2 | `apps/admin-web/package.json:13`, `apps/admin-web/playwright.host-log.config.ts:132-162` | `TC-23` mới chạy trên Windows. `D-437` ③ và §14.1 `TC-23` đòi FE đo cả cách chọn lượt lẫn dừng cây tiến trình (Host + Next) trên **Linux CI**. Script `e2e` nay nối hai lượt host-log ⇒ G6 `-DayDu`/CI Linux sẽ chạy nhánh chưa từng chạy. Hỏng ở đó (sót tiến trình ⇒ cổng bận, chuyển hướng `>` qua `sh`) thì `W53-5` đỏ và bằng chứng BR-020 của Linux thiếu. | testplan §3 "Linux: chưa đo", §6 | `W53-5`: lấy run CI Linux có `luot-1`/`luot-2` passed làm điều kiện đóng WP, ghi số đo vào testplan §3. Đỏ thì quay lại `fe`/DEC, **không** gỡ lượt khỏi script `e2e`. |
| 3 | P3 | `apps/admin-web/app/login/change-password/page.tsx:15-19` | (Điểm soi #2) Bỏ qua redirect khi có header `next-action` hoặc `content-type: multipart/form-data`. Client tự đặt header đó có thể `GET` trang không token và thấy form rỗng. Không mở đường vào: `held = null` nên không có token/email trong HTML, gửi form ⇒ action thiếu token ⇒ xoá cookie + `/login?error=pwchange-expired`, 0 lời gọi Host (`actions.ts:22-27`). Đã ghi ở §10.4.3 + ca Vitest `password-change.test.ts:307-313`. | Đọc code + Vitest | Chấp nhận. Có thể siết sau: chỉ miễn khi có **cả hai** điều kiện, hoặc trả trạng thái "Lỗi kết thúc" trực tiếp từ action mà không phụ thuộc lượt render lại. |
| 4 | P3 | `apps/admin-web/lib/password-change.ts:20` | (Điểm soi #3) `secure: NODE_ENV === "production"`. `next start`/image `docker-compose.yml` `admin-web` (HTTP cổng 3000) mở bằng host khác `localhost` (IP LAN) ⇒ trình duyệt bỏ cookie ⇒ luồng đổi luôn ra `0020`. Hỏng theo hướng an toàn (không lộ token), đã ghi §10.4.3 / §15.4 #10. Cookie phiên Auth.js lại chọn `Secure` theo giao thức URL nên đăng nhập thường vẫn chạy, chỉ màn này hỏng ⇒ dễ chẩn đoán nhầm. | `docker-compose.yml:49-75` (HTTP 3000); E2E chạy `localhost`/`127.0.0.1` (secure context) nên không bắt được | Để `ops` ghi vào hướng dẫn chạy `admin-web` ngoài `localhost` (HTTPS hoặc chỉ `localhost`). Hoặc sau này chọn `secure` theo giao thức request, giống Auth.js. Không cần sửa trong WP-53. |
| 5 | P3 | `src/**` (không có tệp) | (Điểm soi #4) BR-WEB-001-001 đòi fallback policy `RequireAuthenticatedUser`, nhưng `src/`/`modules/` không có. Có từ **trước** WP-53, diff này không gây ra. BR-001 nhắm UI Razor `eCommerce.Web`, mà WP-53 không chạm Razor. Route mới `/login/change-password` của BFF cố ý ẩn danh (trước khi có phiên). | graph + `git grep` ở `HEAD`/base/`main` = 0 (dòng `graph:` ở trên) | Ghi nợ cho WP bật PKCE/`eCommerce.Web` (`arch`/`be` quyết), kèm `TC-01`/`TC-03`. Không chặn WP-53. |
| 6 | P3 | `docs/tests/WEB-001-testplan.md:36-43` | (Điểm soi #5) Chưa có test: BR-010, 012–017. Một phần: 001, 003, 004. Đã đối chiếu: đều là luật của khung Razor/menu/phân quyền/tiền/sổ cái, nằm **ngoài** phạm vi WP-53. Mọi BR WP-53 tạo hoặc chạm (008, 011, 019–024) đều có ca, kèm negative control đỏ→xanh. Chuỗi mới đều đi qua `next-intl` (BR-017 không bị diff làm xấu thêm). | testplan §1, §6 | Giữ bảng nợ. Gán chủ ở `07` khi mở WP làm khung/menu/phân quyền. |
| 7 | P3 | SRS §10.4.1 dòng 563-565, §10.4.2 dòng 581, §10.4.3 dòng 681, §14.1 `TC-23` dòng 854 | SRS vẫn ghi "chưa đo Host thật", "`TC-23` … kế hoạch — **chưa có**", "🔶 chưa chạy", dù `W53-4` đã có E2E Host thật + `TC-23` hai lượt. Testplan §4 cũng lệch §14.1 mà chưa sửa SRS: `TC-24` (b2) dùng Host thật thay cho `fetch` giả; `TC-24`/`25`/`26` khẳng định đích điều hướng thay cho mã `302`. Đây là `docDeviation` (K-09). | testplan §4; SRS v1.14 | `ba` cập nhật §10.4.1–§10.4.3, §14.1 (`TC-23`…`TC-26`), §15.4 #7 theo số đo N208 trước `dong-wp` (`W53-5`), trong cùng PR. |
| 8 | P3 | `src/eCommerce.Application/Observability/DemLoiGhiLog.cs:216-233`, `:179`/`:184` | (a) Mỗi bản ghi có tham số gọi `ToString()` lần hai cho từng tham số, ở **mỗi** provider được bọc (ngoài lượt format). Chi phí chưa có ngưỡng (nợ Q23 chỉ nêu format + quét). (b) `exception` và scope chuyển xuống sink **không che**. Comment ở class và `D-439` đã ghi điều này; `TC-23` lượt 2 (Trace) đo 0 khớp. | Đọc code; testplan §3 | Thêm (a) vào Q23 khi đo hiệu năng log. Giữ (b) là giới hạn đã biết; nếu sau này thấy exception mang token thì mở rộng che sang `exception.Message`. |
| 9 | P3 | `apps/admin-web/lib/password-change.ts:73` | Phản hồi `200` không đọc/huỷ body (cố ý bỏ `access_token`). Kết nối undici chỉ được giải phóng khi GC thu body, tác động không đáng kể với lưu lượng đổi mật khẩu. | Đọc code | Có thể gọi `res.body?.cancel()` khi `status === 200`. Không bắt buộc. |

## Kết luận

Không có P1. Luồng đổi mật khẩu lần đầu (BFF), che bí mật trong log Host (`D-439`) và seed Development (`D-426`) đều khớp
hợp đồng §10.4/§11 và `D-424`…`D-443`. Hai P2 về phạm vi và bằng chứng Linux CI của `TC-23` không chạm tiền/tồn/quyền/idempotency,
nên không chặn merge. Cả hai phải xử lý ở `W53-5`/lúc mở PR.

VERDICT: PASS

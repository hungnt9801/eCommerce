# Testplan `WEB-001` — N208 (`WP-53`, hàng `W53-4`, bước F4)

- SRS: [web-001-ui-admin-khung-dang-nhap-phan-quyen.md](../features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md) (v1.14)
- Nhánh: `feat/gd3-wp53-doi-mat-khau` · đo ngày 11/12/2026 trên Windows 10, cây làm việc chính (test chưa commit)

## 1. Phủ BR

Viết tắt tệp:

| Ký hiệu | Tệp |
|---|---|
| `E09` | `apps/admin-web/e2e/tests/09-doi-mat-khau-lan-dau.spec.ts` (BFF thật + Host thật) |
| `H23` | `apps/admin-web/e2e/host-log/tc-23-token-khong-lo.spec.ts` (hai lượt) |
| `PC` | `apps/admin-web/lib/password-change.test.ts` (Vitest) |
| `PCG` | `apps/admin-web/lib/password-change-guards.test.ts` (Vitest) |
| `ALW` | `test/eCommerce.Tests/Authorization/AllowlistCongKhaiTests.cs` |
| `BBQ` | `test/eCommerce.Tests/Authorization/BatBienPhanQuyenTests.cs` |
| `MDH` | `test/eCommerce.Tests/Web/MenuDieuHuongTests.cs` (UI Razor `eCommerce.Web`) |
| `SEED` | `test/eCommerce.IntegrationTests/Wp53SeedBuocDoiMatKhauTests.cs` |
| `CHE` | `test/eCommerce.Tests/Observability/D439CheBiMatLogTests.cs` |
| `CHEH` | `test/eCommerce.IntegrationTests/D439HostLoggerProviderTests.cs` |

Trạng thái: **đủ** = có ca khẳng định luật; **một phần** = còn vế chưa có ca (ghi rõ); **chưa có test** = không ánh xạ.

| BR | Test (tệp · tên ca) | Tầng | Trạng thái |
|---|---|---|---|
| `BR-WEB-001-001` (`BR-001`) | `E09` · `mật khẩu đúng ⇒ màn đổi mật khẩu, 0 cookie phiên, route nghiệp vụ về /login` (3 route `admin-web` chưa đăng nhập) · `ALW` · `MOI_AllowAnonymous_phai_nam_trong_allowlist__va_nguoc_lai` | E2E, Unit | **một phần**. Vế "bắt buộc fallback policy" và "100 % route" (`TC-01`, `TC-03`) chưa có test; `src/` hiện **không** có `FallbackPolicy`/`RequireAuthenticatedUser` (xem §6). Chủ: `arch`/`be` quyết, `qa` viết ca |
| `BR-WEB-001-002` (`BR-002`) | `ALW` · `MOI_AllowAnonymous_phai_nam_trong_allowlist__va_nguoc_lai`, `Phep_quet_KHONG_rong__neu_khong_thi_test_xanh_vo_nghia`, `Endpoint_map_TAY_cong_khai__phai_duoc_khai_tuong_minh` | Unit | đủ |
| `BR-WEB-001-003` (`BR-003`) | `BBQ` · `TC02_moi_permission_dung_trong_Authorize_phai_DUOC_DINH_NGHIA`, `TC02b_chieu_NGUOC_lai_hang_so_va_dinh_nghia_phai_KHOP_NHAU` · `MDH` · `MOI_quyen_khai_trong_menu_PHAI_la_quyen_THAT_da_dinh_nghia` | Unit | **một phần**. Chưa có ca quét magic string trong UI (`TC-09`). Chủ `qa` |
| `BR-WEB-001-004` (`BR-004`) | `MDH` · `Bo_loc_FAIL_CLOSED__bat_exception_va_AN_muc` (quét nguồn) | Unit | **một phần**. Chưa có ca lọc menu theo hai người dùng (`TC-05`), cả Razor lẫn `admin-web`. Chủ `qa` |
| `BR-WEB-001-005` (`BR-005`) | `BBQ` · `TC01_moi_app_service_phai_co_Authorize_o_cap_CLASS` | Unit | đủ |
| `BR-WEB-001-006` (`BR-006`) | `MDH` · `MOI_Url_trong_menu_PHAI_co_controller_THAT` | Unit | đủ (menu Razor; menu `admin-web` `lib/menu.ts` chưa có ca) |
| `BR-WEB-001-007` (`BR-007`) | `H23` · `TC-23 lượt 1/2` · `PC` · `thuộc tính: HttpOnly, SameSite=Strict, Path riêng, Max-Age <= 600, Secure ở production` · `apps/admin-web/e2e/tests/01-dang-nhap.spec.ts` (`document.cookie` không thấy `session-token`) | E2E, Unit | đủ cho token đổi mật khẩu; thuộc tính cookie phiên (`SameSite=Lax`, `Secure` production — `TC-15`) chưa có ca |
| `BR-WEB-001-008` (`BR-008`) | `PCG` · `TC-28a — chỉ lib/auth.ts, tối đa 1 chỗ (chỉ được giảm)`, `TC-28b — BR-008 nguyên văn: 0 grant password (đỏ khi D-430 hết lý do)` | Unit | đủ (ngoại lệ tạm `D-430`) |
| `BR-WEB-001-009` (`BR-009`) | `E09` · `đăng nhập với next=https://evil.example/lay-phien ⇒ ở lại origin của BFF`, `đăng nhập với next=//evil.example/lay-phien ⇒ ở lại origin của BFF` | E2E | đủ cho `admin-web` (`NC-11`); `redirect_uri`/`post_logout_redirect_uri` chưa dùng (grant `password`) |
| `BR-WEB-001-010` (`BR-010`) | — | — | **chưa có test**. `admin-web` chưa có callback `authorization_code` + PKCE (`D-430`) nên không có guard để đo (`TC-18`). Chủ: WP bật PKCE (`D-430` ⇒ `TC-28b` tự đỏ) |
| `BR-WEB-001-011` (`BR-011`) | `E09` · `mật khẩu đúng ⇒ màn đổi mật khẩu, 0 cookie phiên, route nghiệp vụ về /login`, `Host trả body thiếu token (giả lập) ⇒ eCommerce:Web:0024, vẫn 0 phiên` (`TC-07`) | E2E | đủ (`NC-5`) |
| `BR-WEB-001-012` (`BR-012`) | — | — | **chưa có test** (`TC-29`). Ngoài phạm vi `WP-53`. Chủ `qa` ở WP làm màn phân quyền |
| `BR-WEB-001-013` (`BR-013`) | — | — | **chưa có test** ở tầng UI (`TC-10`). `test/eCommerce.Tests/Money/MoneyTests.cs` chỉ kiểm kiểu `Money`, không kiểm ViewModel/View. Ngoài phạm vi `WP-53`. Chủ `qa` |
| `BR-WEB-001-014` (`BR-014`) | — | — | **chưa có test** (`TC-30`). Ngoài phạm vi `WP-53`. Chủ `qa` |
| `BR-WEB-001-015` (`BR-015`) | — | — | **chưa có test** (`TC-16`, hiện `X-Correlation-Id`). Ngoài phạm vi `WP-53`. Chủ `qa` |
| `BR-WEB-001-016` (`BR-016`) | — | — | **chưa có test** ở UI (`TC-11`, `TC-12`). Ngoài phạm vi `WP-53`. Chủ `qa` |
| `BR-WEB-001-017` (`BR-017`) | — | — | **chưa có test** (`TC-13`). Cổng `pnpm check:i18n` (khớp khoá `vi`/`en` của `admin-web`) không bắt chuỗi viết cứng. Ngoài phạm vi `WP-53`. Chủ `qa` |
| `BR-WEB-001-018` (`BR-018`) | `MDH` · `Menu_phai_doc_tu_MOT_nguon__khong_rai_trong_view` | Unit | đủ (Razor) |
| `BR-WEB-001-019` (`BR-019`) | `SEED` · `TC21_a_BR019_DB_moi_o_Development__khong_buoc_doi_va_grant_password_ra_access_token`, `TC21_b_BR019_DB_co_san_co_true__Development_go_co_mot_lan_roi_0_UPDATE`, `TC22_a_BR019_DB_moi_ngoai_Development__buoc_doi_va_canh_bao`, `TC22_b_BR019_DB_da_seed_Development__chay_lai_ngoai_Development_bat_lai_co` | Integration | đủ |
| `BR-WEB-001-020` (`BR-020`) | `H23` · `TC-23 lượt 1/2` · `CHE` · các ca `D439_a_…` đến `D439_f_…` · `CHEH` · `D439_BR020_moi_ILoggerProvider_cua_Host_la_DemLoiGhiLogProvider` · `PC` (khẳng định chung ở `afterEach`: log BFF không chứa token/mật khẩu) | E2E, Unit, Integration | đủ (`NC-12`…`NC-15`) |
| `BR-WEB-001-021` (`BR-021`) | `E09` · `(a) token bị sửa 1 ký tự trong JWE hợp lệ`, `(b2) JWE còn hạn nhưng Host từ chối token (đã bị thu hồi bởi lần cấp sau)`, `(c) không có token, mở thẳng URL ⇒ /login, không form, không log 0020` (`TC-24`) · `PC` · `TC-24 (b1) — quá exp ⇒ không có token, kể cả trong 15 s dung sai của decode` | E2E, Unit | đủ (`NC-6`, `NC-9`) |
| `BR-WEB-001-022` (`BR-022`) | `E09` · `(a) 0021 + lý do nguyên văn, lỗi kết thúc; (c) gửi lại ⇒ 0020, 0 lời gọi Host` (`TC-25` a, c) · `PC` · `#3 mô tả khác ⇒ 0021 kèm nguyên chuỗi, xoá cookie`, `TC-25 (b) xác nhận lệch ⇒ 0022, 0 lời gọi Host, cookie còn`, `#5 %s ⇒ 0023, xoá cookie, log chỉ mã + status + error` (`TC-25` b, d) | E2E, Unit | đủ (`NC-7`) |
| `BR-WEB-001-023` (`BR-023`) | `E09` · `(a) bấm nhanh hai lần ⇒ nút khoá, đúng 1 request`, `(b) gửi lại cùng token sau khi đã đổi ⇒ 0020, mật khẩu giữ giá trị lần một` (`TC-26`) | E2E | đủ (`NC-8`, `NC-6`) |
| `BR-WEB-001-024` (`BR-024`) | `E09` · `email không tồn tại và mật khẩu sai cho cùng kết quả; màn đổi mật khẩu không mở` (`TC-27`) | E2E | đủ (`NC-9`, `NC-10`) |

- Tổng BR: **24** · đủ: **14** (002, 005, 006, 007, 008, 009, 011, 018–024) · một phần: **3** (001, 003, 004) · chưa có test: **7** (010, 012–017). Phần chưa phủ: nợ có chủ theo `D-444` (§6).

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Lệnh · ghi chú |
|---|---|---|---|
| Unit .NET | 2719 | 2719 | `dotnet test test/eCommerce.Tests --no-build` exit 0 |
| Integration .NET | 195 | 195 | `dotnet test test/eCommerce.IntegrationTests` exit 0 (Docker) |
| UI Vitest | 202 | 202 | `pnpm test` exit 0 |
| E2E chính | 8 | 19 | `pwsh -File tools/e2e.ps1` exit 0 (11 ca mới ở `E09`) |
| E2E host-log | 0 | 2 | trong cùng lệnh: `luot-1` 1 passed, `luot-2` 1 passed |

Không thêm service hay endpoint mới trong WP-53 (BFF gọi `/connect/token` sẵn có).

## Negative control

Mỗi dòng: `tools/agents/negative-control.ps1` (đột biến ⇒ đỏ do ca trượt; khôi phục byte gốc ⇒ xanh). `nc.ps1` là script tạm ngoài repo:
đột biến FE ⇒ `pnpm build` (đòi có `.next/BUILD_ID` và bước sinh trang chạy xong) rồi `playwright test` (`-Che fe-09 -Loc <grep>` hoặc
`-Che fe-tc23`); đột biến Host (`-Che host-tc23`) ⇒ `dotnet build src/eCommerce.HttpApi.Host` rồi chạy lượt `-Luot`. Log đỏ/xanh ở
`artifacts/negative-control/` (không commit); đã mở từng log đỏ.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-11 | NC-5 | apps/admin-web/lib/auth.ts:129 | authorize phát phiên khi Host trả lỗi (kể cả buộc đổi) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'TC-07' -Nhan NC-5; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-6 | apps/admin-web/lib/password-change.ts:60 | hằng chuỗi lỗi token của Host sai 1 ký tự (D-440 #2) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'TC-24\|TC-26' -Nhan NC-6; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-7 | apps/admin-web/lib/password-change.ts:86 | cắt lý do chính sách Host trả (mất nguyên văn, BR-022) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'TC-25' -Nhan NC-7; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-8 | apps/admin-web/components/login/ChangePasswordForm.tsx:77 | bỏ khoá nút khi đang gửi (BR-023) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'TC-26.*\(a\)' -Nhan NC-8; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-9 | apps/admin-web/app/login/change-password/page.tsx:19 | GET không token vẫn render form (BR-021/BR-024) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'TC-24.*\(c\)\|TC-27' -Nhan NC-9; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-10 | apps/admin-web/app/login/page.tsx:50 | URL lỗi mang theo email đã nhập ⇒ hai ca không còn giống nhau (BR-024) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'TC-27' -Nhan NC-10; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-11 | apps/admin-web/lib/auth.ts:146 | Auth.js nhận mọi URL đích (open redirect, BR-009) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-09 -Loc 'BR-WEB-001-009' -Nhan NC-11; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-12 | apps/admin-web/app/login/change-password/actions.ts:31 | BFF ghi token đổi mật khẩu ra console (BR-020) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-tc23 -Luot 1 -Nhan NC-12; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-13 | src/eCommerce.Application/Observability/CheBiMatLog.cs:54 | Host không che log (D-439), TC-23 lượt 1 | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che host-tc23 -Luot 1 -Nhan NC-13; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-14 | src/eCommerce.Application/Observability/CheBiMatLog.cs:54 | Host không che log (D-439), TC-23 lượt 2 | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che host-tc23 -Luot 2 -Nhan NC-14; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-11 | NC-15 | apps/admin-web/app/login/change-password/page.tsx:25 | token đổi mật khẩu vào HTML/RSC (BR-020) | pwsh -NoProfile -File $env:TEMP/n208-nc/nc.ps1 -Che fe-tc23 -Luot 1 -Nhan NC-15; exit $LASTEXITCODE | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | NC-15 (đo lại, `D-649`) | apps/admin-web/app/login/change-password/page.tsx:28 | token đổi mật khẩu vào HTML/RSC (BR-020) | `tools/agents/negative-control.ps1`; lệnh test: `pnpm build` rồi `TC-23` lượt 1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-23 | NC-TREO (`D-649`) | apps/admin-web/e2e/host-log/tc-23-token-khong-lo.spec.ts (trước `nhin.xong()`) | chèn tạm một phản hồi có header, body không kết thúc | `pnpm exec playwright test -c playwright.host-log.config.ts --project=luot-1` | exit 1 (do) -> khoi phuc (cùng SHA-256) -> exit 0 (xanh) |
| 2026-12-28 | NC-15 (đo lại, `D-715`) | apps/admin-web/app/login/change-password/page.tsx:28 | token đổi mật khẩu vào HTML/RSC (BR-020) | `tools/agents/negative-control.ps1`; lệnh test: `pnpm build` rồi `TC-23` lượt 1 | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-28 | NC-LANG (`D-715`) | apps/admin-web/e2e/host-log/tc-23-token-khong-lo.spec.ts (trước lần đăng nhập lại) | chèn tạm một request không bao giờ kết thúc ngay trước khi rời trang | `pnpm exec playwright test -c playwright.host-log.config.ts --project=luot-1` | exit 1 (do) -> khoi phuc (cùng SHA-256) -> xanh ở lượt 2 kế tiếp |

Lý do đỏ đọc từ log:

| Ma | Ca đỏ · lý do |
|---|---|
| NC-5 | cả hai ca `TC-07`: tới `/230222` (có phiên) thay vì màn đổi mật khẩu / `?error=pwchange-contact` |
| NC-6 | `TC-24` (a), (b2), `TC-26` (b): chuỗi Host thật `Invalid authenticator code!` không còn ra `0020`; `TC-24` (c), `TC-26` (a) vẫn xanh |
| NC-7 | `TC-25`: không thấy phần tử có đúng nguyên văn `error_description` |
| NC-8 | `TC-26` (a): nút vẫn `enabled` sau khi bấm |
| NC-9 | `TC-24` (c), `TC-27`: ở lại `/login/change-password` thay vì `/login?error=pwchange-expired` |
| NC-10 | `TC-27`: URL lỗi có thêm `&u=<email>` |
| NC-11 | ca `https://evil.example`: origin thành `https://evil.example`. Ca `//evil.example` vẫn xanh (Auth.js nối vào origin) |
| NC-12 | `TC-23` lượt 1: `token (đoạn n) lộ ở log BFF` |
| NC-13, NC-14 | `TC-23` lượt 1 / lượt 2: `token (đoạn n)` và `mật khẩu mới` lộ ở log Host (không có dòng nào cho mật khẩu hiện tại — suy ra OpenIddict tự che `password`) |
| NC-15 | `TC-23` lượt 1: `token (đoạn n) lộ ở HTML/RSC/storage/document.cookie` (đo lại 23/12/2026: cùng lý do, đoạn 1–6) |
| NC-TREO | `TC-23` lượt 1: `sau 15 s còn 1/70 phản hồi chưa đọc xong`, nêu `GET 200 fetch /tam-n295-treo (requestfinished/requestfailed: chưa thấy)`; query không bị in; ca dài 26,7 s (lượt xanh 12,0–15,8 s) |
| NC-LANG | `TC-23` lượt 1: `sau 15 s mạng chưa lặng trước khi rời trang, còn 1 request: GET fetch /login`. Request chèn tạm (`/tam-n318-treo?…`) không khớp mẫu chặn nên lên Next, bị chuyển hướng về `/login` và trang không đọc body; query không bị in |

### Từ `W53-2` (chép từ `docs/nhanh/handover-n206.md` §1)

| Ma | Dot bien | Do o |
|---|---|---|
| W53-2 NC-1 | `IdentityDataSeedContributor.cs` đảo `if (LaMoiTruongPhatTrien(moiTruong))` | 11/11 ca `Wp53SeedBuocDoiMatKhauTests` |
| W53-2 NC-1b | cùng tệp, `?? "Production"` → `?? "Development"` | 3/11 ca |
| W53-2 NC-2 | `CheBiMatLog.Che` trả nguyên chuỗi | 18/28 ca `D439CheBiMatLogTests` |
| W53-2 NC-3 | bỏ `context.Services.ThemDemLoiGhiLog()` | ca mọi `ILoggerProvider` của Host |
| W53-2 NC-Y10-1/2/3/3b | `Y10` (cổng tài liệu, `D-442`): thêm WP 99 / ẩn state `ui-2` / probe bỏ WP cuối / probe dán nhãn sai | khẳng định (3)/(2)/(3)/(4) |

### Từ `W53-3` (chép từ `docs/nhanh/handover-n207.md` §1)

| Ma | Dot bien | Do o |
|---|---|---|
| W53-3 NC-1 | `password-change.ts`: bỏ vế `EXPIRED_DESCRIPTIONS.includes(...)` | 3 ca bảng `D-440` #2 |
| W53-3 NC-2 | `actions.ts`: bỏ dòng `console.warn` của `D-443` | 2 ca "không có cookie / cookie rác" |
| W53-3 NC-3 | `middleware.ts`: xoá cookie ở `POST` thay vì `GET` | 2 ca middleware |
| W53-3 NC-4 | `password-change.ts`: bỏ kiểm `exp` | `TC-24` (b1) |

## 3. `TC-23` — cách chạy và số đo

- Lệnh: `playwright test -c playwright.host-log.config.ts --project=luot-1` rồi `--project=luot-2` (nối trong script `e2e`).
- Tiền điều kiện tài khoản: lựa chọn **(ii)** của §14.1 — tài khoản thử dựng hoàn toàn bằng `e2e/support/psql.ts`
  (`e2e/support/tai-khoan-thu.ts`): nhân dòng `ADMIN`, `PasswordHash` V3 tự băm, bật cờ ngay khi tạo. **Không** cần token `admin`, **không**
  chạm cờ/mật khẩu `admin`. Mỗi lượt một tài khoản mới (`e2e_pw_tc23_l<N>_…`), xoá ở `globalTeardown`. Mật khẩu hiện tại và mật khẩu mới là
  chuỗi đánh dấu ASCII riêng mỗi lượt.
- Token đã biết: giải cookie `ecommerce.pwchange` bằng `AUTH_SECRET` mà `next start` đang nạp; quét theo các đoạn chữ-số dài (≥ 12 ký tự)
  sau khi giải `\uXXXX`, `%XX`, entity HTML, ANSI.
- Debug `next-auth`/`@auth/core`: **không áp dụng** — `@auth/core` 0.41.3 mặc định `debug: false`, không có biến môi trường bật, `lib/auth.ts`
  không truyền `debug`.

| Số đo (Windows 10, 11/12/2026) | Lượt 1 | Lượt 2 |
|---|---|---|
| Log Host | 33 716 ký tự, 116 bản ghi | 2 256 817 ký tự, 7163 bản ghi |
| Bản ghi `trce`/`dbug` | 0 | 6791 |
| Tham số `--Logging:…=Trace` | 0 | 4 |
| `6075` / `6142` | 3 / 5 | 3 / 5 |
| Dòng tầng 2 `[CHE-TOAN-BO]` | 0 | 0 |
| Cổng 3000/54275 sau lượt | trống | trống |

**Linux: chưa đo** (cả cách chọn lượt lẫn dừng cây tiến trình) — `D-446`.

**Mẫu dấu vết hai lời gọi `/connect/token` đo được** (category `OpenIddict.Server.OpenIddictServerDispatcher`, bản ghi nhiều dòng):

| Lời gọi | `6075` (yêu cầu) | `6142` (phản hồi) |
|---|---|---|
| 1 — đăng nhập bị buộc đổi | `"username": "<email của lượt>"`, `"password": "[DA-CHE]"`, **không** có `ChangePasswordToken` | `"error": "invalid_grant"`, `"error_description": "ShouldChangePasswordOnNextLogin"`, `"changePasswordToken": "[DA-CHE]"` |
| 2 — đổi mật khẩu | như trên + `"ChangePasswordToken": "[DA-CHE]"`, `"NewPassword": "[DA-CHE]"` | `"access_token": "[redacted]"`, `"refresh_token": "[redacted]"` |

## 4. Ca khác của §14.1 do hàng này thêm

- `E09` chạy một BFF riêng (`next start` cổng ngẫu nhiên, `e2e/support/bff-rieng.ts`) với `AUTH_ISSUER` trỏ vào proxy đứng trước Host thật. Proxy
  mặc định chuyển nguyên văn; chỉ giả lập khi ca yêu cầu: gỡ token (`TC-07`), sửa 1 ký tự token (`TC-24` a), trả chậm 1,5 s (`TC-26` a).
- `TC-24` (b2) dùng **Host thật** từ chối (token bị thu hồi bởi lần cấp sau), không giả lập `fetch` như §14.1 ghi.
- `TC-26` (b) gửi lại đúng request server action: (1) trình duyệt không còn cookie ⇒ 0 lời gọi Host; (2) ép lại cookie cũ và bật lại cờ ⇒ Host
  thật trả `Invalid authenticator code!` ⇒ `0020`, mật khẩu giữ giá trị lần một.
- `TC-24`/`TC-25`/`TC-26`: khẳng định đích điều hướng của server action, **không** khẳng định mã HTTP `302` mà §14.1 ghi.

## 5. Cổng

```powershell
dotnet build eCommerce.slnx --no-incremental       # exit 0 · 0 error · 9 warning
dotnet test test/eCommerce.Tests --no-build        # exit 0 · 2719/2719
dotnet test test/eCommerce.IntegrationTests        # exit 0 · 195/195
pnpm typecheck; pnpm lint; pnpm test; pnpm check:i18n   # trong apps/admin-web, exit 0
pnpm build                                         # exit 1 trên Windows (D-335, bước standalone); .next/BUILD_ID có
pwsh -File tools/e2e.ps1                           # exit 0 · 19 + 1 + 1 passed
pwsh -File tools/kiem-db.ps1                       # exit 0 · 25/25 · ADMIN|true
```

`tools/kiem-tat-ca.ps1` **chưa chạy** ở bước này (cây chính trên Windows không đo được xanh — nợ ghi ở handover N206/N207).

## 6. Chưa phủ / nợ

- `BR-WEB-001-010`, `012`–`017` chưa có test; `001`, `003`, `004` một phần (bảng §1).
- `BR-WEB-001-001` đòi fallback policy `RequireAuthenticatedUser`; tìm trong `src/**/*.cs` không có kết quả. Có từ trước `WP-53`.
- `TC-23` trên Linux/CI: run `51334345157` đỏ vì hết 120 s ở lượt 1; chỗ sửa và phần còn hở ở §8.
- `tools/e2e.ps1` còn in "8/8 luồng" trong khi bộ chính nay có 19 ca. Chủ `ops`.
- `BR-WEB-001-010`, `012`–`017` và phần còn thiếu của `001`, `003`, `004` là **nợ có chủ theo `D-444`** (chặn release, không chặn `W53-5`);
  fallback policy của `BR-WEB-001-001` xem thêm `D-445`.

## 7. Cổng so ảnh — hàng ảnh #20 `report/inventory` (N211, `D-450`/`D-451`)

- **Nguyên nhân đỏ** (run `48666447484`, 1357 px): `<b>{ngayChup}</b>` ở nhóm phải hàng lọc rộng theo glyph của ngày (83 px so với 76 px)
  nên nút "Xem" và hai nhãn bên cạnh dịch ngang. Cùng cơ chế `D-386`.
- **Sửa (chỉ test):** `e2e/visual/specs/01-tinh.spec.ts`, ca `#20` — `style` `tabular-nums` cho đúng `main form b`, thêm
  `toHaveCount(1)`, giữ 4 mask; sinh lại đúng một ảnh `20-report-inventory.png`
  (sha256 `118e75977dfd7117215eb672ec5e0e8cc4335f2dd28d5ab807ef451b38602d6a`; mask ngày 88 px).
- **Ba ngày xanh** (container `u52-sinh-anh`, DB thử `ecommerce_u52`, không `--update`, trên đúng ảnh trên): `2026-12-11`, `2026-12-25`,
  `2027-02-28` đều `1 passed`, 0 px khác thô.
- **Đối chứng âm** (bỏ dòng `style` chỉ trong bản của container, ngày `2026-12-11`): `1 failed`, **1746 px** (ngưỡng khoảng 1296 px), vùng
  khác `x1065–1342`, `y160–195` (hàng lọc); khôi phục bản của container thì `1 passed`.
- **Đối chứng thiếu lực, giữ lại theo `D-451` (5):** đối chứng ở `2027-02-28` vẫn `passed` (1051 px, vì ngày này rộng 86 px, chỉ lệch 2 px
  so ảnh chuẩn 88 px) — log ở `artifacts/agents/n211-ve/qa-doi-chung-am.log` và `qa-doi-chung-am/dem-px.log`.
- Log lượt này: `artifacts/agents/n211-ve/qa2/` (`artifacts/` không nằm trong git). Chưa đo trên CI.

## 8. `TC-23` hết 120 s trên CI — tái hiện và sửa (N295, `D-649`)

**Triệu chứng** (run `51334345157`, head `85542336`, lượt 1): `Test timeout of 120000ms exceeded.`, không kèm `Tearing down`; dòng
`TC-23 lượt 1: log Host …` vẫn in (177 bản ghi).

**Tái hiện trên máy dev** (Windows 10, spec ở `718ce17c` + mã tạm): một máy chủ tạm trả header và 1 byte rồi giữ kết nối, trang `fetch` nó
ngay trước `nhin.xong()`. Kết quả: cùng thông điệp, 0 lần `Tearing down`, dòng log vẫn in (198 bản ghi). Đã gỡ mã tạm.
Điều này chứng minh chỗ chờ đó **tạo ra được** đúng dấu hiệu; **chưa** chứng minh trên CI cũng treo ở đó.

**Sửa** (chỉ spec):

- `xong()` chờ tối đa 15 s (bằng `expect.timeout`). Hết hạn ⇒ ca **đỏ**, mỗi phản hồi chưa đọc xong một dòng: phương thức, mã HTTP,
  loại tài nguyên, `pathname`, đã thấy `requestfinished`/`requestfailed` chưa. Không in query, header, body.
- Dòng cuối của ca in thêm `không đọc được body=N (trong đó 3xx=M)`. Chỉ là thông tin, không làm ca đỏ.
- **Không** đổi cách đọc trước khi rời trang: 20 lượt `--project=luot-1` không lượt nào treo, chưa chỉ được phản hồi thật.

**20 lượt tìm phản hồi treo** (23/12/2026, spec đã sửa, mỗi lượt một lần gọi Playwright): cả 20 `exit 0`.

| Lượt | Thời lượng ca (s), theo thứ tự | Bản ghi log Host | Không đọc được body (3xx = 3 ở mọi lượt) |
|---|---|---|---|
| 1–10 | 12,6 · 13,2 · 15,8 · 13,3 · 13,4 · 14,3 · 12,7 · 12,7 · 12,5 · 12,1 | 142–151 | 8–12 |
| 11–20 | 12,8 · 13,5 · 12,5 · 13,1 · 13,1 · 12,6 · 12,6 · 12,3 · 12,0 · 13,1 | 144–152 | 9–12 |

**Phần còn hở (có từ trước, nay đếm được):** một lượt chẩn đoán tạm (`luot-1`, đã gỡ) cho 10 phản hồi không đọc được: 3 redirect `303`,
3 phông `woff2`, 4 `GET 200 fetch /230222` kết thúc bằng `requestfailed`. Body của chúng **không** được quét trong `TC-23`; log BFF và
log Host vẫn được quét.

**Cổng trước dispatch** (23/12/2026, Windows 10):

| Lệnh | Kết quả |
|---|---|
| `pwsh -File tools/e2e.ps1` | exit 0 · 43 + 1 (lượt 1) + 1 (lượt 2) passed, 285 s |
| `pnpm lint` (trong `apps/admin-web`) | exit 0 · 0 error, 1 warning ở `e2e/tests/08-xuat-csv.spec.ts`, ngoài phạm vi |
| `pnpm typecheck` | exit 0 |

**Linux/CI:** chưa đo cho bản sửa này.

## 9. `TC-23` phản hồi `GET 200 fetch /230222` treo — nguyên nhân và sửa (N318, `D-715` ①(4))

**Triệu chứng** (run `52163337618`, head `2ef13fa4`, lượt 2): `sau 15 s còn 1/71 phản hồi chưa đọc xong`, phản hồi
`GET 200 fetch /230222`, không thấy `requestfinished`/`requestfailed`. Run `52169248518` (head `bc322504`) đạt.

**Nguyên nhân:** rời tài liệu (`page.goto`) đúng lúc prefetch RSC của `next/link` còn đang bay thì Playwright không
nhận `requestfinished` lẫn `requestfailed` cho request đó, nên `Response.text()` chờ mãi. Trong luồng `TC-23`, chỗ duy
nhất rời tài liệu khi đã có prefetch là lần `goto("/login")` thứ hai, ngay sau `/login?notice=password-changed`
(liên kết "Đến cửa hàng" ở trang đó prefetch `/230222`).

**Tái hiện** (Windows 10, chỉ `next start`, không cần Host, script tạm ở `e2e/.run/`, không commit): 60 vòng mỗi nhánh,
mở `/login?notice=password-changed`, chờ request prefetch, trễ 0–29 ms rồi `goto("/login")`.

| Nhánh | Phản hồi `GET 200 fetch /230222` treo (không finished/failed, `text()` quá 15 s hoặc chưa xong) |
|---|---|
| `goto` ngay, lần đo 1 | 6/60 (các lần trễ 1–6 ms) |
| `goto` ngay, lần đo 2 | 7/60 |
| chờ mạng lặng 500 ms, đọc xong rồi mới `goto` | 0/60 |

**Sửa** (chỉ spec, đúng `D-649` ①(3)(c) — đọc trọn trước khi rời trang): `docXongTruocKhiRoiTrang()` chạy trước mỗi
`goto("/login")`: chờ không còn request dở và không có sự kiện mới trong 500 ms, rồi `xong()`. Quá 15 s ⇒ ca **đỏ**,
liệt kê phương thức, loại tài nguyên, `pathname`. Không bỏ qua phản hồi nào, không đổi 15 s/120 s, không `retries`.

**Lượt chạy** (DB riêng `ecommerce_tc23_n318`, không dùng DB dev): lượt 2 trước khi sửa (kèm ghi vết) 1 passed — 4
prefetch `/230222`, 3 cái kết thúc bằng `net::ERR_ABORTED`; lượt 1 sau sửa xanh (nhánh khôi phục của `NC-15`); lượt 2
sau sửa 1 passed (9,1 s, không đọc được body=9). `pnpm typecheck` exit 0; `eslint` trên spec exit 0.

**Giới hạn của bằng chứng:**

- Việc chính request này treo trên CI là **suy ra**: cùng dấu hiệu, và số đếm khớp (CI: 9 không đọc được + 1 treo;
  máy dev: 10 không đọc được, gồm 3 redirect, 3 phông, 4 prefetch). Chưa đo trên Linux/CI.
- Chưa tách được sự kiện mất ở Chromium hay ở Playwright.
- Chạy `pwsh -File tools/e2e.ps1` trọn bộ: chưa chạy ở lượt này.
- Phần hở ở §8 (body của prefetch bị huỷ không được quét) vẫn còn.

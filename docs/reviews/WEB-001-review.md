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

---

# Review bổ sung 23/12/2026 — N295, `D-649` (hạn đọc phản hồi trong `TC-23`)

- Phiên N295, WP-28, hàng `W28-5` · vai REV · nhánh `feat/gd3-wp28-cod`, head `718ce17c`, diff **chưa commit**
- Diff (`git diff --numstat`): `apps/admin-web/e2e/host-log/tc-23-token-khong-lo.spec.ts` +59/−12 · `docs/tests/WEB-001-testplan.md` +42/−2.
  `git status --short` chỉ có hai tệp này: không có `ci.yml`, `tools/**`, `playwright.host-log.config.ts`, mã sản phẩm.
- Hợp đồng: `D-649` ①(2)–(5); SRS §14.1 `TC-23`

## Đã kiểm (N295)

| Điểm | Kết quả |
|---|---|
| Phép quét có yếu đi không | **Không.** `noi`, `biMat`, `chuanHoa`, vòng so khớp và `expect(lo).toEqual([])` không đổi. `trang` vẫn nhận đúng những gì nhận trước đây (`res.text()`, lỗi ⇒ `""`), `url` vẫn nhận mọi URL + `location` + `x-action-redirect`. |
| `xong()` hết hạn | Ném lỗi ⇒ ca đỏ; không có nhánh nào bỏ qua phản hồi treo rồi đi tiếp (`:146-162`). `viec` bị từ chối (`allHeaders()` hỏng) vẫn làm `Promise.race` từ chối ⇒ đỏ như cũ. Chặt hơn trước: trước đây chỉ dừng nhờ hạn 120 s của ca. |
| Danh sách cấm `D-649` ①(3) | Giữ 120 s, `expect.timeout` 15 s, `retries: 0`, `trace`/`screenshot`/`video: "off"` (`playwright.host-log.config.ts:121-137`). `HAN_DOC_MS = 15_000` đúng số quyết định nêu. Không bỏ lượt, không thêm `skip`. |
| Dữ liệu nhạy cảm vào log | **Không.** `moTaPhanHoi` (`:97-105`) chỉ in phương thức, mã HTTP, loại tài nguyên, `pathname`, trạng thái kết thúc; `data:`/`blob:` chỉ in giao thức. Log đỏ của NC-TREO: URL có `?bi-mat-query=KHONG-DUOC-IN`, thông điệp chỉ có `/tam-n295-treo`. Dòng cuối ca chỉ thêm hai số đếm. |
| Mã tạm còn sót | Không: `git diff --no-index` giữa bản lưu của `qa` và tệp trên cây không khác; không còn `TAM-N295`. `page.tsx` (NC-15) sạch theo `git status`. |
| Tái hiện (①(2)) | `tai-hien.log`: `Test timeout of 120000ms exceeded.`, không có `Tearing down`, dòng `TC-23 lượt 1: log Host …` in 198 bản ghi. Log CI `51334345157` (`e2e-playwright-run.log:2464`, `:2470`): 177 bản ghi, cùng thông điệp, 0 `Tearing down`. Testplan §8 nói đúng mức: chưa chứng minh CI treo ở đó. |
| 20 lượt | Đọc cả 20 log: đều `1 passed`; thời lượng, dải bản ghi (142–151, 144–152), dải không đọc được body (8–12, 9–12), 3xx = 3 khớp bảng §8. |
| Negative control (①(4)) | NC-TREO đỏ, 26,7 s, `1/70`, đúng `pathname`. NC-15 đỏ với 6 dòng `token (đoạn 1–6) lộ ở HTML/RSC/storage/document.cookie`, dựng lại rồi xanh (12,5 s). |
| Cổng | `e2e.log`: 43 + 1 + 1 passed. `lint.log`: 0 error, 1 warning ngoài phạm vi. `pnpm typecheck`: tự chạy lại, không lỗi. |

Log đọc ở `%TEMP%/n295-qa/`, `artifacts/negative-control/20261223-204457-*.log`, `artifacts/agents/n294-ci/51334345157/`.
Không tự chạy lại E2E, `TC-23` hay lint.

graph: `codegraph_explore "tc-23-token-khong-lo.spec.ts theoDoi moTaPhanHoi xong playwright.host-log.config.ts"` -> `theoDoi` (`:108`) có 1 nơi gọi, chính là ca `TC-23`; không tệp nào khác phụ thuộc.

## Phát hiện (N295)

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 10 | P3 | `tc-23-token-khong-lo.spec.ts:127-131` | Body không đọc được vẫn thành `""` và ca vẫn xanh: mỗi lượt 5–9 phản hồi không phải 3xx không được quét, trong đó có 4 payload RSC `/230222`. Có từ trước, diff không gây ra mà làm nó đếm được; `D-649` ①(3)(b) chốt chỉ là thông tin. Bù một phần: `chup()` quét DOM ở từng bước, log BFF/Host quét trọn. | `chandoan.log`; testplan §8 "Phần còn hở" | Không sửa trong hàng này. Ghi thành nợ có chủ ở testplan §6 (hiện chỉ nằm ở §8), để sau xét đọc body qua `page.route` hoặc đặt trần cho phản hồi HTML/RSC không đọc được. |
| 11 | P3 | `docs/tests/WEB-001-testplan.md:145`, `:181` | Hai dòng về Linux lệch nhau và thiếu: §3 vẫn ghi "Linux: chưa đo", §6 chỉ nêu run đỏ. `D-649` ② ghi 15 run khác có lượt 1 xanh. Người đọc sẽ hiểu là Linux chưa từng xanh. SRS §14.1 `TC-23` cũng còn "Linux chưa đo". | Đọc tệp; `D-649` ② (tám) (ii) | Sau lượt dispatch, cập nhật §3 + §6 bằng số đo của run đó (cả hai lượt); `ba` sửa SRS §14.1. |
| 12 | P3 | `docs/tests/WEB-001-testplan.md:87`, `:201-236` | Bằng chứng của §8 và hai dòng negative control nằm trong `%TEMP%/n295-qa`, testplan không dẫn đường dẫn. Dòng NC-TREO ghi tay (không qua `negative-control.ps1`) và "cùng SHA-256" không có trong log nào. `%TEMP%` bị dọn là mất hết. | `artifacts/negative-control/20261223-204457-*.log` chỉ trỏ sang `%TEMP%` | ORCH chép thư mục sang `artifacts/agents/n295-qa/`, ghi đường dẫn vào testplan §8 hoặc handover. |
| 13 | P3 | `docs/tests/WEB-001-testplan.md:103` | "lượt xanh 12,0–15,8 s" chỉ đúng cho 20 lượt lặp; trong `e2e.ps1` cùng ngày lượt 1 mất 9,2 s, lượt 2 mất 9,4 s. | `e2e-playwright-run.log:2619`, `:2626` | Ghi "20 lượt lặp: 12,0–15,8 s". |

## Kết luận (N295)

P1 = 0, P2 = 0, P3 = 4. Diff **không nới** phép kiểm nào: phản hồi chưa đọc xong nay làm ca đỏ sau 15 s và có tên, thay vì chờ hết 120 s.
Khớp `D-649` ①(3), không vi phạm mục cấm nào. Điều kiện ①(4) đủ để commit rồi dispatch đúng một lần. Diff chưa có số đo Linux: run đó mới là bằng chứng G6.

VERDICT: PASS

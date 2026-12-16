# Triển khai `WEB-001` (WP-53, đổi mật khẩu lần đầu) — 11/12/2026

## 1. Phạm vi

- Nhánh: `feat/gd3-wp53-doi-mat-khau` → FF `tich-hop/gd3-2`. Đặc tả: `docs/features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md` §10.4, §11.
  Review: `docs/reviews/WEB-001-review.md` (`VERDICT: PASS`).
- **Web Admin** (`apps/admin-web`, BFF): màn đổi mật khẩu lần đầu `/login/change-password`.
- **API Host**: che token và mật khẩu mới trong log (`D-439`). Không thêm hay đổi endpoint.
- **DbMigrator**: môi trường `Development` gỡ cờ buộc đổi mật khẩu của `admin@abp.io` (`D-426`); mọi môi trường khác giữ hành vi cũ.
- Gói: ghim bản vá `Microsoft.Bcl.Cryptography` và `Microsoft.Extensions.Identity.Core` 10.0.16 (`D-441`).
- **Migration: không có.** Diff không chạm `docker-compose.yml`, Dockerfile, `.github/`.

## 2. Biến môi trường

**Không có biến mới cần đặt khi triển khai** (đối chiếu diff `origin/tich-hop/gd3-2...HEAD`). Biến có sẵn cần chú ý:

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| `AUTH_SECRET` (admin-web) | `dev-only-auth-secret-doi-o-production` | **Có** — kiểm trước release (`D-429`) | Nay mã hoá thêm cookie đổi mật khẩu |
| `NODE_ENV` (admin-web) | image đặt `production` | — | `production` ⇒ cookie đổi mật khẩu có `Secure` (§5.1) |
| `ASPNETCORE_ENVIRONMENT` (DbMigrator) | không đặt ⇒ Production | Không đặt `Development` | Chỉ `Development` mới gỡ cờ; dev đặt theo từng lượt chạy (`D-427`) |

Các biến `TC23_*` chỉ dùng cho test, `apps/admin-web/playwright.host-log.config.ts` tự đặt.

## 3. Thứ tự triển khai

1. Kiểm `AUTH_SECRET` production đã đặt; người dùng mở Web Admin qua HTTPS (§5.1).
2. Giữ bản đang chạy để lùi, ví dụ `docker tag ecommerce-admin-web:local ecommerce-admin-web:truoc-wp53`, và giữ bản build Host cũ.
3. **Deploy API Host trước.** Màn mới gửi token và mật khẩu mới tới `/connect/token`; Host bản cũ ghi cả hai vào log ở mức `Information`.
4. Deploy `admin-web` sau khi Host đã sống: `docker compose up -d --build admin-web`.
5. `DbMigrator`: bản này **không bắt buộc** chạy (0 migration). Nếu chạy ngoài `Development`, nó bật lại cờ của `admin@abp.io` kể cả khi
   người này đã đổi mật khẩu (hành vi có từ trước WP-53) ⇒ lần đăng nhập sau `admin` phải đổi lần nữa.
6. Không có job, worker hay cờ tính năng mới.

**Kiểm sau triển khai:**

- Host `/health-status` trả 200; `admin-web` `/api/health` trả 200.
- Dùng **tài khoản thử** đang bị buộc đổi mật khẩu: đăng nhập ⇒ sang `/login/change-password` ⇒ đổi ⇒ đăng nhập lại bằng mật khẩu mới.
- Tìm trong log Host đúng mật khẩu thử vừa đặt: **0** dòng. Dòng của `/connect/token` ở mức `Information` hiện `[DA-CHE]`.

**Người xử lý khi hỏng:** người vận hành triển khai báo chủ dự án; không sửa tay bảng `AbpUsers` trên production.

## 4. Đường lùi

Không có cờ tính năng, không có migration, không phải khôi phục DB.

### 4.1 Lùi bản đang chạy

Lùi `admin-web` **trước** (image đã giữ ở §3 bước 2), rồi mới lùi Host nếu cần. Không lùi Host khi màn đổi mật khẩu còn chạy (log sẽ lộ
token và mật khẩu mới). Sau khi lùi: tài khoản đã đổi vẫn dùng mật khẩu mới; tài khoản còn cờ lại không đăng nhập được qua `admin-web` như
trước WP-53.

### 4.2 Lùi mã (trên nhánh vá, qua PR)

| Phần | Commit | Cách lùi |
|---|---|---|
| Màn FE | `ea4a1ec` (E2E, `TC-23`, testplan), `ec7531e` (mã) | `git revert --no-edit ea4a1ec ec7531e` |
| Test BE | `726859b` | `git revert --no-edit 726859b` |
| Che log Host | `1ec903f` | `git revert --no-edit 1ec903f` — chỉ sau khi đã lùi màn FE và test BE |
| Seed Development | `77d3320` | `git revert --no-edit 77d3320` — xem dưới |

- **Lùi cả tính năng**, mới trước cũ sau: `git revert --no-edit ea4a1ec ec7531e 726859b 1ec903f 77d3320`.
- Xung đột chỉ nằm ở `docs/**` (mô phỏng lại bằng `git merge-tree` tại đỉnh `69fafde`; chưa diễn tập revert thật, chưa build/test sau lùi).
  Testplan (modify/delete): `git add docs/tests/WEB-001-testplan.md`. Đặc tả: `git checkout HEAD -- <tệp>`. Rồi `git revert --continue`.
- **Chỉ lùi seed:** `git rm` hai tệp `test/eCommerce.IntegrationTests/Wp53SeedBuocDoiMatKhauTests.cs` và
  `test/eCommerce.IntegrationTests/Wp53LaMoiTruongPhatTrienTests.cs`, commit, rồi revert `77d3320`. Giữ `Wp53MoiTruongTienTrinh.cs`
  (test `D439HostLoggerProviderTests` dùng chung).
- **DB dev sau khi lùi seed** (`D-426`): `. tools/nen-tang.ps1; Dat-CoBuocDoiMatKhau -Bat $true`. Production không đi nhánh Development
  nên không phải làm gì.
- Giữ `380ea2d` (bản vá lỗ hổng) và `8f9610c` (cổng `Y10`).
- Lùi làm **số ca test giảm** ⇒ ghi lý do và cần người duyệt (`CLAUDE.md` §3).

### 4.3 Commit test-only (không nằm trong lệnh lùi tính năng)

Hai commit dưới chỉ sửa phép đo, không đổi bản triển khai. **Giữ nguyên** khi lùi tính năng; chỉ lùi khi chính phép đo bị sai.

| Commit | Tệp | Cách lùi | Hệ quả khi lùi |
|---|---|---|---|
| `74245c8` (`D-450`, `D-451`) | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`, ảnh chuẩn `20-report-inventory.png` | `git revert --no-edit 74245c8` (cả hai tệp cùng lúc) | Ảnh #20 lại phụ thuộc chữ số của ngày chụp ⇒ có thể đỏ trên CI |
| `2522f77` (`D-448`) | `tools/kiem-e2e.ps1` | `git revert --no-edit 2522f77` | `S8-P10` về hạn khoảng 3 s, thấp hơn số đo CI 3,3 s ⇒ có thể đỏ |

Mô phỏng `git merge-tree` tại đỉnh `69fafde`: revert hai commit này không xung đột (chưa diễn tập thật). Lùi một trong hai là đổi mã ⇒ số đo
G6 ở §7 không còn áp dụng, phải đo lại bằng một lượt CI mới.

## 5. Lưu ý vận hành

### 5.1 Cookie `Secure`: HTTP qua IP LAN thì không đổi được mật khẩu

Image `admin-web` của `docker-compose.yml` chạy HTTP cổng 3000 với `NODE_ENV=production` ⇒ cookie giữ token đổi mật khẩu có `Secure`.
Mở bằng host khác `localhost` (ví dụ IP LAN) thì trình duyệt bỏ cookie, mọi lượt đổi ra `eCommerce:Web:0020` ("phiên hết hạn") và tài khoản
bị buộc đổi không vào được. Đăng nhập thường vẫn chạy nên dễ chẩn đoán nhầm (`docs/reviews/WEB-001-review.md` #4, đặc tả §15.4 #10).

- Xử lý: đặt `admin-web` sau **HTTPS** (reverse proxy), hoặc chỉ mở bằng `http://localhost`.
- Chưa đo trên môi trường triển khai thật.

### 5.2 `TC-23` đã đo trên Linux (`D-446`, `D-447`)

- `TC-23` (token không lộ ra URL và log) đo trên Linux trong job `cong-15-buoc` của run `48679069386` (§7): `luot-1` 1 passed, `luot-2`
  1 passed, `pnpm e2e` đạt. G6 và `TC-23` Linux lấy từ lượt `workflow_dispatch` này (`D-447`); Windows `-DayDu` chỉ tham khảo.
- Điều kiện `D-446` trước `dong-wp` WP-19 coi là đạt khi mã đẩy vào `tich-hop/gd3-2` trùng head đã đo. Commit sau `69fafde` trước khi FF chỉ
  được chạm `docs/**`, `agents/state/**`, `artifacts/agents/**`; chạm tệp khác ⇒ dispatch lại trên head mới (`D-447`).
- Lần CI đầu của PR nháp `tich-hop/gd3-2` → `main` (người mở) vẫn phải đọc: đỏ ⇒ dừng chuỗi. Mã không đổi thì lượt đó không còn là điều
  kiện mở khoá `dong-wp` WP-19.
- Còn nợ: `qa` chép số đo Linux vào `docs/tests/WEB-001-testplan.md` §3 (muộn nhất trước merge `main`).
- Về sau đỏ thì sửa; **cấm** gỡ lượt khỏi script `e2e`, `test.skip` theo hệ điều hành, `continue-on-error`, tăng hạn chờ.

## 6. Bốn bước `dong-wp` trên DB dev (`D-431`)

Chỉ cho **DB dev**. Làm đúng thứ tự, không chạy song song build/test khác. Tắt container `admin-web` nếu đang chạy
(`tools/e2e.ps1` giết tiến trình giữ cổng 3000).

**(1)** Đọc giá trị cờ trước khi bật (chép dòng `ADMIN = …` của nhóm ②; lượt đọc này được phép exit khác 0), rồi bật:

```powershell
pwsh -File tools/kiem-db.ps1
. tools/nen-tang.ps1; Dat-CoBuocDoiMatKhau -Bat $true
```

**(2)** Cổng đầy đủ. G6 **chỉ hợp lệ trên Linux**: một lượt `ci.yml` qua `workflow_dispatch` trên nhánh WP (`D-410`, `D-447`); số đo
`TC-23` Linux lấy từ cùng lượt đó. Lượt `-DayDu` trên máy dev Windows chỉ **tham khảo**, không thay G6:

```powershell
pwsh -File tools/kiem-tat-ca.ps1 -DayDu
```

**(3)** Ngay sau lượt trên máy dev, phải **exit 0** (bắt "probe quên bật lại cờ"):

```powershell
pwsh -File tools/kiem-db.ps1
```

**(4)** Muốn vào web dev lại thì seed `Development` (`D-427`), chọn một trong hai:

```bash
(cd src/eCommerce.DbMigrator && ASPNETCORE_ENVIRONMENT=Development dotnet run)
```

```powershell
Push-Location src/eCommerce.DbMigrator; $env:ASPNETCORE_ENVIRONMENT='Development'; try { dotnet run } finally { Remove-Item Env:ASPNETCORE_ENVIRONMENT; Pop-Location }
```

Sau bước (4), nhóm ② của `tools/kiem-db.ps1` đỏ **có chủ đích** cho tới lần bật lại cờ. Không tắt hay nới nhóm ②, không đưa bước (1) vào
script cổng.

## 7. Cổng

**G6 ĐẠT (`D-447`).** G6 chỉ hợp lệ trên Linux (`D-410`, `D-447`).

### 7.1 Lượt G6

`ci.yml`, run `48679069386`, `workflow_dispatch`, attempt 1, head `69fafded0a33e8c23fc1a3b8d093517b16e28ff0`. Ba job success:
`openapi-drift`, `e2e-playwright`, `cong-15-buoc`.

| Mục (job `cong-15-buoc`) | Kết quả |
|---|---|
| `Evidence.json` | `verdict` `Passed`, `soBuocDat` 27 (đủ 27 bước, không bước nào bỏ qua; ngân sách bundle và hiệu năng đều chạy và đạt) |
| Unit · integration | 2719 passed · 195 passed |
| E2E HTML | 167/167 |
| `S8-P10` · `S8-P14` | 3,3 s · 3,8 s (hạn 7 s) |
| E2E Playwright | 8/8 luồng (19 ca passed, chưa kể `TC-23`) |
| `TC-23` | `luot-1` 1 passed, `luot-2` 1 passed |
| So ảnh | visual 92 passed, gồm 27/27 ảnh chuẩn và 27 ca axe |

Bằng chứng (không commit): `artifacts/agents/n211-ci/bang-chung-69fafded0a33e8c23fc1a3b8d093517b16e28ff0/`.

### 7.2 Hai lượt CI đỏ trước đó (không rerun, không dispatch lại cùng head)

| Run | Head | Đỏ ở đâu | Xử lý |
|---|---|---|---|
| `48660648816` | `bdbd909` | Bước 17, `S8-P10` (hạn khoảng 3 s ngắn hơn đường outbox/inbox) | `D-448`: chờ tới 7 s theo hợp đồng `XC-002`, sửa `tools/kiem-e2e.ps1` |
| `48666447484` | `d8ee717` | Bước 27, ảnh #20 `report/inventory` (1 357 px, ngưỡng 1 296 px) | `D-449` → `D-451`: bề rộng chữ số của ngày chụp; sửa test-only (`74245c8`) |

### 7.3 Số đo trên máy dev Windows (tham khảo, không thẩm quyền)

| Bước | Lệnh | Kết quả |
|---|---|---|
| Cờ trước khi bật (§6 bước 1) | `pwsh -File tools/kiem-db.ps1` | exit 0, `ADMIN\|true` |
| Bật cờ (§6 bước 1) | `Dat-CoBuocDoiMatKhau -Bat $true` | exit 0 |
| Cổng đầy đủ trên Windows, worktree sạch tại `723bfe9` (**tham khảo**) | `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` | exit 1. Bước 1–25 xanh: unit 2719/2719, integration 195/195, Vitest 202/202, E2E 8 luồng + 19 ca + `TC-23`. Bước 26 so ảnh 29 failed / 63 passed (ảnh chuẩn Linux) |
| `TC-23` hai lượt trên Windows (**tham khảo**) | trong log E2E của lượt Windows: `luot-1`, `luot-2` | `luot-1` 1 passed, `luot-2` 1 passed |
| Hậu kiểm cờ (§6 bước 3) | `pwsh -File tools/kiem-db.ps1` | exit 0 |

Dòng tổng kết "8/8 luong" của `tools/e2e.ps1` liệt kê cố định, đã cũ; số ca lấy từ các dòng `passed` trong log.

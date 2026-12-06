# Handover N132 — chuỗi `ui-1` · `U43-4` (WP-43 F6 OPS + G6) — **XONG: cổng có bước `FE: i18n keys` + `UI-43-deploy.md` đủ đường lùi; G6 `-DayDu` `exit 0` · 25/25 · 1.196,7 s; FF `tich-hop/ui`**

- **Ngày:** 29/11/2026 · **WP:** WP-43 · **Hàng:** `U43-4` (`loai = dong-wp`, bước `F6-G6`, vai `ops · ORCH`) · **Phiên:** N132
- **Nhánh WP:** `feat/ui-wp43-i18n` · **Nhánh tích hợp:** `tich-hop/ui` (đã FF — §1.4)
- **Trạng thái hàng:** ✅ **XONG** — F6 xong (1 bước cổng + 1 khoá "cổng của cổng" + `UI-43-deploy.md`) · G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` **`exit 0` · 25/25 · 1.196,7 s** (`TAT CA PHEP KIEM DAT`, stderr rỗng).

## 1. Đã xong

### 1.1 Baseline mở phiên (N132)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp43-i18n` = `origin` (`64091b0`) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy, 5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` | **0** | **XANH** — "WP-43 không có mã tài liệu" (`07` ghi WP-41…51 không có tài liệu feature) |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (nền) · 77,3 s |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** · 12 s |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **372** tệp `.md` · **1101** link · **2277** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` | 1 | **53/54 DAT · 1 HONG = `Y1`** (2 tệp local gitignored `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1`, nợ môi trường N124/N128) |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U43-4` | 0 | **`PHIEN=N132`** |

### 1.2 Sản phẩm F6 (`ops`)

| Việc | Kết quả |
|---|---|
| `tools/kiem-tat-ca.ps1` | Thêm **1 bước cổng mặc định** `FE: i18n keys (check:i18n)` ngay sau `FE: build Storybook`, trước `BUOC 4c` — `pnpm --filter @ecommerce/admin-web run check:i18n` tại gốc repo, log `fe-i18n.log`, in dòng `check:i18n OK…`, `throw` khi exit ≠ 0 (fail-closed). Comment khối nêu BR-03/04/10 của `docs/ui/03-i18n.md` + `D-347` |
| `tools/test-cong-kiem.ps1` | NHÓM 1c `$buocBatBuoc`: thêm `'fe-i18n.log'` (**17 → 18 khoá**) — bước bị xoá thì "cổng của cổng" đỏ |
| `docs/ops/UI-43-deploy.md` (MỚI) | Đủ 6 mục như `UI-42-deploy.md`: phạm vi (35 tệp, +2.777/−213; 0 `.cs`, 0 migration) · biến môi trường (**0** ứng dụng mới; `NEXT_LOCALE` là **cookie**) · thứ tự triển khai (**`pnpm install` bắt buộc** — `next-intl 4.16.2` là gói **runtime**, `pnpm-lock.yaml` đổi) · **đường lùi** (bước cổng · gỡ i18n/`next-intl` · 2 ảnh `en` · 0 migration ⇒ không `pg_dump`) · cổng số đo (đã điền dòng G6) · khi hỏng — ai gọi + nợ đang mở |

### 1.3 DoD hàng — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/admin-web run check:i18n` | **0** | `check:i18n OK - vi 78 keys = en 78 keys; namespaces: common, shell, menu, auth, dashboard, format` |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (sau khi thêm khoá) | 1 | **53/54 DAT · 1 HONG = `Y1`** (môi trường, không thuộc diff); **W1 ✅** (0 bước thiếu, gồm `fe-i18n.log`) · **W2 ✅**; tạm ẩn 2 tệp Y1 ⇒ **54/54** (tiền lệ N128/N130), hoàn lại ngay |
| **G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`** | **0** | **25/25 bước · 1.196,7 s** (`════ TAT CA PHEP KIEM DAT (1196.7s) ════`; wall 1.228,4 s; **stderr 0 byte**) — build **106 s** · unit **2691/2691** (32,3 s) · integration **171/171** (33,8 s) · mermaid **214/0** (11,8 s) · cổng tài liệu (1 s) · FE typecheck+Vitest (13,5 s) · lint (13 s) · contrast **28/28 tối** (0,2 s) · storybook (7,8 s) · **`FE: i18n keys` 0,7 s · vi 78 = en 78** · `gen:api` **0 diff** (2,8 s) · DB **25/25** (12,5 s) · `test-cong` (216,3 s, W1/W2 ✅) · E2E co phiên (130,6 s, mọi ca DAT) · 5 probe HTTP + outbox/oversell/giữ chỗ ĐẠT · Playwright **8/8** (69,9 s) · visual **58/58** (187,6 s: 27 ảnh `vi` 0 đổi + 2 ảnh `en` + 27 axe `vi` + 2 axe `en`) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (sau tài liệu mới) | **0** | PASS — **373** tệp `.md` · **1101** link · **2280** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` (đo lại) | 0 | **49/49** |
| `git diff --stat origin/tich-hop/ui...HEAD` | 0 | 35 tệp (gồm 2 PNG `en-*`); **0 `.cs`**, **0 migration**, 0 `schema.d.ts` |

### 1.4 Đưa vào nhánh tích hợp

- Trước: `origin/tich-hop/ui` = **`7e0fbdb`** (`N128` U42-4). FF thực hiện **sau commit đóng phiên** (`git push origin feat/ui-wp43-i18n:tich-hop/ui`, fast-forward, **không** `--force`); xem §7.

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U43-4`.** Cây làm việc sạch sau commit đóng phiên.
- **Chuyển sang hàng sau (không phải việc dở):** `WP-44` (`U44-n` — UI primitive shadcn/Radix), rồi `WP-47` (công tắc ngôn ngữ, `D-346`), `WP-51` (bật theme tối, `BR-17`).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration. `-DayDu` chạy khi **tạm ẩn** 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` (`Y1`, môi trường) rồi **hoàn lại ngay** (đã kiểm kích thước 4036/7797 byte).

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên áp đúng `D-327` (chuỗi nền tảng UI), `D-329` (`next-intl 4.16.2` ghim, gói runtime), `D-347` (i18n `vi` gốc, cookie `NEXT_LOCALE`), `D-344` (nợ AA sáng), `D-334` (checker testplan), `D-346` (công tắc ngôn ngữ dời `WP-47`), `D-335` (env `.NET`/Windows).

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | `check-agent-artifact -Kind testplan` với SRS `docs/ui/*` vẫn KHONG-DAT vì heading `## §1.` (`D-334`) — đúng **1 lỗi**, không thiếu BR/NC | 🟡 | người (`D-334`) |
| 2 | AA sáng E1–E5 (nút 3.77 · link 3.68 · badge 3.68 · danger 3.76 · text-muted 3.86) + `en` E2 19 node `color-contrast` — nợ `D-344` Q1, chuyển biến thể ở `U44-n` | 🟠 | người + `qa`/`a11y` |
| 3 | D8 ngân sách bundle chưa đo chính thức (`EPERM` standalone trên Windows); raw 443 KB / gzip ước ~140 KB < 200 KB; cần số CI Linux | 🟡 | `ops`/người (`U51-4`) |
| 4 | Ảnh `en` (`en-02-login.png`, `en-03-dashboard.png`) sinh trên **Windows** — phải tái sinh CI Linux cùng bộ `vi` | 🟠 | `ops`/`qa` (`U51-4`) |
| 5 | F-04 `check-i18n.mjs` chỉ parity khoá + regex, chưa so placeholder/giá trị rỗng · F-06 `soSkuSapHet ?? 0` · F-07 `auth.devHint` trong RSC payload (P3) | 🟡 | `qa`/`fe` (WP sau) |
| 6 | Theme tối TẮT tới `WP-51` (`BR-17`); công tắc ngôn ngữ dời `WP-47` (`D-346`); body màn ngoài shell/menu/login/home vẫn `vi` **có chủ** (`03-i18n` §7.2) | 🟠/🟢 | `ds`/`fe` (`WP-51`/`WP-47`) |
| 7 | **`pnpm install` bắt buộc** khi triển khai nhánh này: `next-intl 4.16.2` là gói **runtime** (`pnpm-lock.yaml` +450 dòng) — bỏ qua ⇒ hỏng lúc `next start`, không chỉ lúc build | 🟠 | người triển khai |
| 8 | 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` làm `test-cong` `Y1` đỏ trên máy này (nợ N124/N128); `-DayDu` phải tạm ẩn rồi hoàn lại | 🟡 | người (môi trường) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-43 → mở WP-44.**

- `PH next` ⇒ `U44-1` (`loai = ui`, bước **U1 thiết kế**): `ux` viết đặc tả UI primitive (số `04` trong `docs/ui/`) — shadcn/Radix: nhập liệu, hiển thị, lớp phủ + người xem trước trong Storybook; `docrev` kiểm, `decider` nếu thêm gói (mỗi thư viện **luôn** cần `D-xx`: tên gói + bản ghim + kích thước gzip + đường lùi).
- Dùng lại bằng chứng `N132`: G6 **25/25**, visual **58/58**, E2E **8/8**, `check:i18n` **78=78**; ảnh `en` đã có baseline (đừng `--update` toàn bộ).
- `-DayDu` vẫn cần tạm ẩn 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` (`Y1`) rồi hoàn lại; bước `FE: i18n keys` giờ **bắt buộc** trong cổng (khoá `fe-i18n.log` ở NHÓM 1c).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp43-i18n` — commit `N132`: **`942d6c4`** (`chore(ui): N132 - U43-4 F6 add check:i18n gate step, UI-43 deploy doc`, 5 tệp) + **`3f916f3`** (`docs(ops): N132 - U43-4 fill measured G6 DayDu row in UI-43 deploy`), rồi **commit đóng phiên** (handover + `docs/nhanh/07-ke-hoach-trien-khai.md` §13 + `agents/state/**` + `docs/agents/bang-phien-ui-1.md`) push ngay sau (`git log -1` để lấy SHA).
- **Đã push** `origin/feat/ui-wp43-i18n` (`64091b0..3f916f3`); **FF** `tich-hop/ui` (`7e0fbdb`) thực hiện **sau commit đóng phiên** (fast-forward, **không** `--force`, không merge `main`). **Không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N132`): `ops` **2 lượt** (F6 ×1 — 26 lượt công cụ; điền dòng G6 ×1 — nối phiên, 1 lượt ghi). Hook báo "thiếu khối JSON cuối" cho cả 2 lượt = **dương tính giả đã biết** (N128–N131); `git status` cuối: chỉ tệp thuộc phạm vi; **0** tệp ngoài vùng; 0 migration.

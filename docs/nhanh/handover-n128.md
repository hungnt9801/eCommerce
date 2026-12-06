# Handover N128 — chuỗi `ui-1` · `U42-4` (WP-42 F6 OPS + G6) — **XONG: `-DayDu` 24/24 XANH, đóng WP-42, FF `tich-hop/ui`**

- **Ngày:** 29/11/2026 · **WP:** WP-42 · **Hàng:** `U42-4` (`loai = dong-wp`, vai `ops · ORCH`) · **Phiên:** N128
- **Nhánh WP:** `feat/ui-wp42-token` · **Nhánh tích hợp:** `tich-hop/ui` (FF ở cuối phiên này)
- **Trạng thái hàng:** ✅ **XONG** — G6 `-DayDu` exit 0 · **24/24 bước · 937,5 s**; 2 bước cổng mới xanh; deploy doc có đường lùi; `07` §13 một dòng; FF `tich-hop/ui`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N128)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch` · `git status --short` · `git branch --show-current` | 0 | cây sạch; nhánh `feat/ui-wp42-token` (HEAD `86022c8` = `origin/...`) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy, 5433/6380) |
| `dotnet build eCommerce.slnx` | 0 | **0 error · 9 warning** (nền, không đổi) · 64,8 s |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 362 tệp `.md` · 1086 link · 2222 backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | **28/28** cặp tối · 5 WARN sáng E1–E5 (nợ `D-344` Q1) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | Storybook build OK (Vite built in 6,40 s lượt đầu) |

### 1.2 Sản phẩm U42-4 (F6 OPS)

| Việc | Kết quả |
|---|---|
| **2 bước cổng mặc định** (`tools/kiem-tat-ca.ps1`, ngay sau `FE: lint`) | ① `FE: tuong phan token (check-contrast)` — `node packages/ui/scripts/check-contrast.mjs` tại gốc repo, log `fe-contrast.log`, `throw` khi exit != 0; comment ghi rõ 5 WARN sáng E1–E5 là nợ `D-344` Q1 **không** làm đỏ. ② `FE: build Storybook (build-storybook)` — `pnpm --filter @ecommerce/ui build-storybook`, log `fe-storybook.log`, `throw` khi exit != 0; `packages/ui/storybook-static/` đã gitignore. |
| **"Cổng của cổng"** (`tools/test-cong-kiem.ps1` NHÓM 1c) | thêm 2 khoá bắt buộc `fe-contrast.log` + `fe-storybook.log` (15 → **17 khoá**) — xoá/đổi tên bước trong cổng ⇒ W1 đỏ. |
| **Tài liệu deploy** `docs/ops/UI-42-deploy.md` | 6 mục: phạm vi (token v2 · theme · Storybook · `.nh-*` 0 px sáng · `D-346`) · 0 env/0 .NET · thứ tự triển khai (`pnpm install` **bắt buộc** — lock đổi ở U42-2 do Storybook 10.6.9 + `vite 8.4.0` devDep, **0 gói runtime mới**) · **đường lùi** từng dòng có lệnh · số đo · khi hỏng ai gọi + nợ. |
| **`07` §13** | một dòng `WP-42/U42-4 (N128)` sau dòng `N127`. |

### 1.3 DoD — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` | **0** | **24/24 bước · 937,5 s** — build 77,9 s · unit **2691/2691** · integration **171/171** · mermaid **214/0** · cổng tài liệu XANH (WP-42 không mã) · FE typecheck 0 · FE lint **0 error/12 warning** · **contrast 0,1 s (28/28 tối)** · **storybook 6,5 s** · `gen:api` **0 diff** · DB **25/25** · `test-cong` **60/60** · E2E có phiên + 5 probe + outbox/oversell/giữ chỗ ĐẠT · Playwright **8/8** 56,7 s · visual route **54/54** 2,6 m |
| `tools/test-cong-kiem.ps1 -ChiKiemMoc` (tạm ẩn 2 tệp local gitignored) | 0 | **54/54 DAT** — W1 xanh gồm 2 khoá mới; tệp local hoàn lại ngay |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 364 tệp `.md` · 1088 link · 2227 backtick · 0 chết |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `git status` sau cổng | — | chỉ tệp thuộc phạm vi (tools ×2, docs/ops, docs/nhanh/07, agents/state + bảng chuỗi, handover); 0 tệp ngoài vùng; 0 migration |

- `-DayDu` chạy khi **tạm ẩn** 2 tệp **local gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` (Y1 — API chỉ-Windows, không thuộc diff); đã **hoàn lại ngay** sau lượt chạy.

### 1.4 FF nhánh tích hợp

- Sau commit đóng phiên: `git push origin feat/ui-wp42-token` → `tich-hop/ui` (**fast-forward**, không force, không merge). Nếu bị từ chối ⇒ không force, ghi `PH dodang` (không xảy ra kỳ vọng).

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U42-4`.** 0 tệp đang sửa dở; cây sạch sau commit đóng phiên.
- WP-42 **đóng** ở cả 4 hàng (`U42-1…U42-4` ✅). Hàng 👤 của chuỗi: `U44-n` (người xem primitive, ~10 phút) — không thuộc WP-42.

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 `.cs`.

## 4. Quyết định mới

**Không có `D-xx` mới trong N128.** `D-346` (N127) vẫn hiệu lực; `D-344`/`D-345` giữ phần còn lại.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **`D-334`** — `check-agent-artifact.ps1 -Kind testplan` tách SRS bằng `^##\s+1\.`, tài liệu `docs/ui/*` dùng `## §1.` ⇒ `-Kind testplan` luôn KHONG-DAT cho `docs/ui/**`. Tiền lệ `U41-3`/`U42-3`; sửa checker (nhận `§`) hoặc đổi heading là việc **người/`ops`** | 🟠 | người (`D-334`) |
| 2 | **Theme tối phải TẮT tới `WP-51`** (`BR-17`): `.nh-*` hardcode `#fff` ⇒ bật tối app-wide vỡ AA (1.92/2.54/1.23). `DARK_THEME_ENABLED=false` giữ đúng; công tắc dời `WP-47`; bật ở `WP-51` sau khi gỡ `.nh-*` | 🟠 | `ds`/`fe` (`WP-47`/`WP-51`) |
| 3 | **AA sáng E1–E5** (nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86) — giữ màu thương hiệu Nhanh, `D-344` Q1; chuyển biến thể AA ở `U44-n` (người xem) | 🟠 | người xem + `qa`/`a11y` (`U44-n`) |
| 4 | **2 tệp local gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` làm `test-cong-kiem` Y1 đỏ trên máy này; `-DayDu` N128 đã tạm ẩn rồi hoàn lại. Không phải nợ WP-42 — nợ **môi trường** | 🟡 | người/local env |
| 5 | `pnpm build` đỏ `EPERM symlink` pha `output:"standalone"` trên Windows (env, `D-339`/`D-340`); CI/Linux xanh | 🟡 | người/CI |
| 6 | Story `Compare` dưới toolbar Tối: panel `data-theme="light"` lồng nhau không khôi phục token sáng ⇒ nhãn "Sáng" sai; **chỉ story** (a11y A-14/rev F-02) | 🟡 | `ds` (story-only) |
| 7 | `ThemeDensityControls.tsx` **dead code có chủ đích** (giữ cho `WP-47`, `D-346`); chuỗi chưa i18n | 🟢 | `ds`/`fe` (`WP-43`/`WP-47`) |
| 8 | F-02/F-03 mask `tbody`/`fullPage:false` (UI-41) — độ phủ cổng ảnh; gốc DB tất định `U51-4`; ảnh sinh trên Windows phải tái sinh CI Linux (kể cả 5 ảnh story mới) | 🟡 | `qa`/`ops` (`U51-4`) |
| 9 | `-DayDu` nay **24 bước · 937,5 s** (+2 bước mới ~6,6 s so với 22 bước); CI cần bộ nhớ/đĩa tương ứng khi vá CI ở `U51-4` | 🟢 | `ops` (`U51-4`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-42 (`U42-4` đạt, G6 24/24, FF `tich-hop/ui`) → mở `U43-1`.**

- `PH next` ⇒ hàng kế `U43-1` (`loai = ui`, WP-43 bước **U1 thiết kế**, vai `ux · arch · docrev · decider`): `ux` viết đặc tả i18n số 03 (tạo mới ở `U43-1`: bảng thuật ngữ vi/en — kho, bán, tiền, trạng thái + quy ước định dạng theo locale; tiền luôn VND); `arch` chốt `next-intl` **không** tiền tố locale trên URL (cookie) để giữ route `/[business]/…` + E2E; `decider` ghim `next-intl` + `dayjs`.
- Trước khi mở: đọc handover này §5 + đặc tả UI đã có trong `docs/ui/`; **không** làm lại WP-42. Điều kiện vào: `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` exit 0 (`07` ghi "Không có tài liệu feature").
- Cổng mới đã bật: mọi lượt `-DayDu` từ giờ chạy **24 bước** (gồm 2 bước mới). WP sau thêm bước cổng thì cập nhật `$buocBatBuoc` NHÓM 1c trong `tools/test-cong-kiem.ps1` **cùng commit**.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp42-token` cắt từ `origin/tich-hop/ui` @ `9828de0`; N128 thêm commit **`81c79c8`** (`chore(ui): N128 - U42-4 F6 gate contrast+storybook, UI-42 deploy doc` — 4 tệp: `tools/kiem-tat-ca.ps1`, `tools/test-cong-kiem.ps1`, `docs/ops/UI-42-deploy.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`) + commit đóng phiên (handover + bảng chuỗi + `agents/state`).
- **Đã push** `origin/feat/ui-wp42-token` (`86022c8..81c79c8`); **đã FF** `tich-hop/ui` sau commit đóng phiên (fast-forward, không force). **Không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N128`): `ops` ×2 lượt (lượt 1 chạm trần 30 lượt sau khi đã sửa xong; lượt 2 vá tài liệu + điền số G6). Hook báo "thiếu khối JSON cuối" ở lượt 1 là dương tính giả đã biết; lượt 2 trả JSON. ORCH tự chạy mọi cổng: `-DayDu` 24/24 · `test-cong` 54/54 (ẩn tệp local) · link PASS · hooks 49/49. `git status` cuối: đúng phạm vi, 0 tệp ngoài vùng, 0 migration.

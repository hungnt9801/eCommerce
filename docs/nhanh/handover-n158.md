# Handover phiên N158 — `U47-3` (WP-47, chuỗi `ui-1`): ĐÓNG DoD U2 — khôi phục cờ bảo mật `ADMIN` qua `DbMigrator` (sau `pg_dump`) + `kiem-tat-ca.ps1` **exit 0 · 15/15 · 518,4 s** trên worktree sạch

- **Hàng:** `U47-3` (loai `ui`, bước **U2 dựng**, vai `fe`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N158`.
- **Nguồn:** `.claude/skills/ui-pipeline/SKILL.md` §2 · `D-327`, `D-335`, `D-339`, `D-340`, `D-366`, `D-367` · `docs/ui/07-shell-thi-diem.md` §1.2–§1.4.
- **Tiền đề:** `N156` đã xong **toàn bộ phần dựng** của U47-3 (6 màn kho + `next-intl` + `data-testid`, mọi cổng FE xanh). `N157` chỉ còn đóng DoD U2 nhưng **bị chặn ngoài** ở bước DB (`ADMIN.ShouldChangePasswordOnNextLogin=false`). Phiên này **không làm lại** phần đã xong; chỉ gỡ điểm chặn + chạy cổng + đóng hàng.

## 1. Đã xong

### 1.1 Baseline mở phiên (N158, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | cây bẩn **đúng 2 tệp** `agents/state/phien-ui-1.json` + `docs/agents/bang-phien-ui-1.md` (vùng cho phép; do `PH release`/`PH start`) · `feat/ui-wp47-thi-diem`, tip `56086e6` (= `origin`) |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up 2 days (healthy)** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49 pass** (14,8 s) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | **PASS** — 426 tệp `.md` · 1273 link · 2662 đường dẫn backtick · **0 chết** |

> **Cây mã không đổi so với N156:** tip `56086e6` chỉ gồm commit **docs** sau commit mã cuối `2f94b5e` (`30ab929`, `56086e6`); `git status` sạch ngoài 2 tệp registry/bảng ⇒ **không** làm lại các bước đã đo ở N156.

### 1.2 Gỡ điểm chặn N157 — khôi phục cờ bảo mật `ADMIN` (đo được, có pre-image)
| Bước | Lệnh | Exit | Số đo |
|---|---|---|---|
| Đo trước | `psql -tAc "SELECT \"NormalizedUserName\", \"ShouldChangePasswordOnNextLogin\" …"` | 0 | `ADMIN\|f` 🚨 |
| Sao lưu | `mkdir -p artifacts/pg-dump && docker exec ecommerce-postgres pg_dump -U ecommerce -Fc ecommerce > artifacts/pg-dump/N158-u47-3-before-dbmigrator.dump` | 0 | **2 189 279 byte** · magic `PGDMP` · `pg_restore --list` **exit 0** |
| Khôi phục | `dotnet run --project src/eCommerce.DbMigrator` | 0 | chạy **seeder**, **0 migration pending**; `IdentityDataSeedContributor.BatBuocDoiMatKhauAsync` (`src/eCommerce.DbMigrator/IdentityDataSeedContributor.cs:126-141`) bật cờ về `true` (idempotent; cấp lại permission cho role `admin` cũng idempotent) |
| Đo sau | cùng câu `psql` | 0 | `ADMIN\|t` ✅ |
| Cổng DB | `pwsh -NoProfile -File tools/kiem-db.ps1` | 0 | **25/25 bất biến ĐẠT · 0 HỎNG** |

- **Vì sao đi đường này:** đây là **một cờ vận hành boolean** mà seeder production sở hữu (`XC-004` Q2), không phải dữ liệu nghiệp vụ; `D-340` (TẠM CHỐT, DEC) đã cho phép khôi phục đúng cờ này trên DB dev sau `pg_dump` + đo lại `kiem-db` ② — phiên này dùng **đúng seeder production** thay cho hàm `Dat-CoBuocDoiMatKhau` (cùng tác dụng, ít bước hơn, 0 dòng nghiệp vụ bị chạm). **Không** viết `.ps1` mới trong `tools/`, **không** sửa `kiem-db.ps1`.
- ⚠️ DbMigrator in cảnh báo `MÔI TRƯỜNG: Production` vì shell không đặt `ASPNETCORE_ENVIRONMENT` — chỉ ảnh hưởng **nhánh in cảnh báo**, cờ vẫn được bật; kết nối vẫn là DB dev (`ConnectionStrings__Default` = `localhost:5433`).
- Pre-image giữ tại `artifacts/pg-dump/N158-u47-3-before-dbmigrator.dump` (gitignored) — lùi = dump lại hoặc đặt cờ `false` nếu người muốn.

### 1.3 Cổng U2 DoD — `kiem-tat-ca.ps1` exit 0 trên worktree sạch
**Lượt 1 (checkout chính) — exit 1 ở bước 15, KHÔNG do mã:** bước 1–14 **xanh** (gồm DB **25/25**); bước 15 tự-kiểm cổng báo `Y1` đỏ vì **2 launcher gitignored của người** (`tools/ecommerce-run-chung.ps1`, `tools/ecommerce-start.ps1` — `.git/info/exclude`) dùng API chỉ-Windows. `D-339` ①(ii) **cấm** di chuyển/sửa/xoá 3 tệp của người ⇒ đo lại trên **worktree sạch** ngoài repo.

**Worktree sạch `D:/Projects/Tools/eCommerce-n158` @ `56086e6`, nhánh tạm `feat/ui-wp47-gate-n158`** (Suy-Wp đọc `wp47` từ tên nhánh ⇒ WP-47):
| Bước | Lệnh | Exit | Số đo |
|---|---|---|---|
| Cài đặt | `pnpm install --frozen-lockfile` · `npm --prefix tools install` | 0 · 0 | 4 m 20,3 s · xong |
| Build | `dotnet build eCommerce.slnx` | 0 | **0 error · 9 warning** (có sẵn) |
| Chuẩn bị drift | `pnpm gen:api` (một lần, trước cổng) | 0 | 82/82 path |
| Lượt 1 | `pwsh -File tools/kiem-tat-ca.ps1` | **1** | đỏ bước 15 ca `B2` — `tools/ngan-sach-bundle-baseline.ps1` checkout **CRLF** trong worktree, khối tiêm của test dùng `\n`; checkout chính là **LF** |
| Sửa môi trường đo | `sed -i 's/\r$//' tools/ngan-sach-bundle-baseline.ps1` | 0 | nội dung **y hệt** checkout chính (`diff` = 0); sau đó `test-cong-kiem.ps1` ⇒ **63/63 DAT · 0 HONG**, exit 0 |
| Lượt 2 (bằng chứng) | `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **TẤT CẢ PHÉP KIỂM ĐẠT · 15/15 · 518,4 s** |

Số đo từng bước của lượt 2: build **mốc 0 lỗi** · unit **2691/2691** (18 s) · integration **171/171** (4 s) · mermaid **214/0** · cổng tài liệu WP-47 **XANH** ("không có mã tài liệu") · FE typecheck **0 lỗi** · admin-web Vitest **60/60** · lint **0 error / 10 warning** (có sẵn) · tương phản **tối 28/28 AA** (4 WARN E2–E5 = nợ thiết kế) · Storybook **build xong** (18,5 s) · i18n **vi 509 = en 509** · ngân sách bundle **BỎ QUA do Windows `D-335`** (CI Linux đo) · `gen:api` **0 drift** · DB **25/25** · tự-kiểm cổng **63/63** (241,8 s).

Đo bổ sung trong worktree: `pnpm --filter @ecommerce/ui test` exit 0 — **91 tệp / 803 ca**. `pnpm build` (`next build`) vẫn **EPERM `.next/standalone` trên Windows = `D-335`** (kế thừa N156; CI Linux fail-closed) — không lách cấu hình.

**Dọn:** `git worktree prune` + xoá nhánh tạm `feat/ui-wp47-gate-n158`; thư mục worktree còn bị khoá 1 tệp ⇒ `rm -rf` **exit 0**; không kill tiến trình ngoài phạm vi.

### 1.4 Phạm vi thay đổi của phiên
**0 tệp mã** (`.cs`, `.tsx`, `messages/*`): U47-3 đã xong mã từ N156. Phiên này chỉ sinh **tài liệu**: handover `n158`, dòng `07` §13, registry + bảng phiên (`PH done`). **0 migration**, **0 đổi schema**.

## 2. Chưa xong / cắt giữa

**Không có.** DoD U2 của `U47-3` **đạt**: mọi cổng FE (N156) + `kiem-tat-ca.ps1` exit 0 (N158). Phần còn lại của **WP-47** thuộc các hàng khác và đã có nhận chủ:

- `U47-4` (qa · a11y · rev · ux): sửa E2E `D-367`, mask visual `.nh-card`→`.ui-card`, `ux` vá `07`, đánh giá thí điểm §8.
- `U47-5` (ops · ORCH): F6 + G6 `-DayDu` + tài liệu deploy UI-47 (đường lùi) ⇒ FF `tich-hop/ui`.
- `U47-n` (người): xem thẩm mỹ.

## 3. Migration đã áp

**Không có migration.** `DbMigrator` chạy seeder, **0 migration pending** ⇒ 0 thay đổi schema. Pre-image DB dev trước lần chạy: `artifacts/pg-dump/N158-u47-3-before-dbmigrator.dump` — **2 189 279 byte**, `PGDMP`, `pg_restore --list` exit 0 (gitignored). Không cần `pg_dump` mới cho phiên sau vì phiên này không đổi schema.

## 4. Quyết định mới

**Không có `D-xx` mới** trong N158. `D-366`, `D-367` (N156) giữ **TẠM CHỐT (DEC, M2)**, chờ người duyệt lô trước release (`docs/agents/hang-doi-xem-lai.md`). Khôi phục cờ theo tiền lệ `D-340` (đã ghi ở §1.2), không cần dòng mới.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-366`/`D-367` còn TẠM CHỐT | người | duyệt lô trước release |
| 2 | `ux` vá `07`: §3.9 hàng 2 (`D-366`), BR-12 + §4.6 (`D-367`), + 2 P2 doc-only | `ux` | trước `U47-4`, cùng nhánh |
| 3 | `qa` cập nhật E2E ở `U47-4`: `03-nhap-kho.spec.ts:38-39` (`D-367`) + mask `main .nh-card`→`.ui-card` của `02-dong.spec.ts` ca `#10` | `qa` | 8 luồng E2E vẫn xanh; không bỏ selector §4.6 |
| 4 | a11y `ProductPicker`/`Combobox` cần axe + bàn phím ở `U47-4` (A-12) | `a11y` | — |
| 5 | `pnpm build` EPERM `.next/standalone` (`D-335`) | người/CI | CI Linux fail-closed; không nới cấu hình |
| 6 | **`Y1` đỏ trên checkout chính** vì 2 launcher gitignored của người | ORCH | mọi phiên đo cổng phải dùng **worktree sạch** ngoài repo (`D-339`); không đụng 3 tệp của người |
| 7 | Worktree mới có `tools/ngan-sach-bundle-baseline.ps1` **CRLF** ⇒ test `B2` đỏ | ORCH | trước cổng chạy `sed -i 's/\r$//' tools/ngan-sach-bundle-baseline.ps1` (nội dung không đổi); checkout chính đã LF |
| 8 | Khôi phục cờ đi qua **`DbMigrator`** thay vì `Dat-CoBuocDoiMatKhau` (`D-340`/`D-56`) | người xem lại | cùng tác dụng, 0 dòng nghiệp vụ; nếu muốn đúng cửa `D-56` thì lần sau dùng hàm đó |

**Chờ người** (gom một lần; kế thừa N150–N157):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365` + `D-366` + `D-367` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) — chấp nhận chờ CI Linux? | **Chấp nhận** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |
| 5 | Ghi nhận việc khôi phục cờ qua `DbMigrator` (§5 #8) | **Chấp nhận** (đã đo `ADMIN\|t` + `kiem-db` 25/25) | Không cần làm lại | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U47-3` (WP-47) → mở `U47-4` (WP-47).**

- Chạy `/chay-phien-code chuoi=ui-1` (hàng kế `U47-4`: **qa · a11y · rev · ux**).
- `qa`: sửa E2E `D-367` + mask visual `.nh-card`→`.ui-card`; `a11y`: axe + bàn phím `ProductPicker`/`Combobox`; `rev`: đối chiếu D1–D8; `ux`: vá `07` + đánh giá thí điểm §8.
- Không mở `U47-5` trước khi `U47-4` xanh; không FF `tich-hop/ui` trước G6.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` — tip trước commit phiên `56086e6` (= `origin`, không lệch). Commit N158: **chỉ tài liệu** (handover `n158` + `07` §13 + registry/bảng phiên); **0 tệp mã**.
- **Đã push** `origin/feat/ui-wp47-thi-diem` (sau commit đóng phiên). **Không** FF `tich-hop/ui` (chỉ `U47-5` khi G6 xanh); **không** mở PR; **không** merge `main`.
- Nhánh tạm đo cổng `feat/ui-wp47-gate-n158` + worktree `D:/Projects/Tools/eCommerce-n158` **đã xoá**; không còn worktree lạ.

---

**Hàng rào agent** (phiên `N158`): **0 lượt vai** (mã đã xong từ N156; ORCH tự đo + đóng cổng). Lệnh bị classifier từ chối: **0**. Cảnh báo ngoài vùng ghi: **0**.

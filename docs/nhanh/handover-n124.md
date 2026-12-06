# Handover N124 — chuỗi `ui-1` · `U41-4` (WP-41 F6 OPS + G6) — **XONG: G6 `-DayDu` XANH 22/22**

- **Ngày:** 29/11/2026 · **WP:** WP-41 · **Hàng:** `U41-4` (`loai = dong-wp`, bước `F6-G6`) · **Phiên:** N124
- **Nhánh WP:** `feat/ui-wp41-nen` @ **`605bc6a`** (commit đo cổng) · **Nhánh tích hợp:** `tich-hop/ui`
- **Trạng thái hàng:** ✅ **XONG** — G6 đạt, đã fast-forward `feat/ui-wp41-nen` → `tich-hop/ui`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N124)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` | 0 | chỉ `agents/state/**` + `docs/agents/**` (đúng vùng) |
| `git branch --show-current` | — | `feat/ui-wp41-nen` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy 7 h) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 353 tệp `.md`, 1078 link, 2131 đường dẫn backtick, 0 chết |
| `tools/kiem-db.ps1` (đầu phiên) | 1 | 24/25 — HỎNG ② `ADMIN|false`; `CusCustomers conSong=1 · moCoi=0` (người đã xoá 45 khách mồ côi, `D-53`) |
| `dotnet build` tại checkout chính | blocked | **env**: dev server người giữ DLL + cổng 3000/54275 (PID mới 4744/4736 + 23208/11468) ⇒ dùng **worktree sạch** (`D-339`/`D-340`) |

### 1.2 G6 — thông số cuối (bằng chứng)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (worktree `D:/Projects/Tools/eCommerce-g6-n124` @ `605bc6a`, `GITHUB_HEAD_REF=feat/ui-wp41-nen`) | **0** | **22/22 bước DAT · 1050,4 s** |
| — unit test | 0 | **2691/2691** |
| — integration test (Testcontainers PG17) | 0 | **171/171** |
| — `test-cong-kiem` (gồm **Y1 xanh** trên cây sạch) | 0 | **60/60** |
| — DB bất biến (`kiem-db.ps1`) | 0 | **25/25** (`ADMIN|true`, `CusCustomers conSong=2 · moCoi=0 · xoaMem=0`) |
| — E2E Playwright 8 luồng | 0 | **8/8** (50,1 s) |
| — so ảnh UI-41 (27 ảnh + 27 axe) | 0 | **54/54** (2,7 phút, **không** `--update`) |
| `pwsh -File tools/kiem-db.ps1` sau cổng | 0 | **25/25** · `conSong=2 · moCoi=0` · `ADMIN|true` |

Log giữ ở `artifacts/agents/tu-dong/g6-n124/`: `gate.log` (lượt xanh), `gate-lan1-do.log` (đỏ bước ④), `gate-lan2.log` + `visual-lan2-do16.log` + `anh-16-do/` (đỏ bước ⑱), `setup.exit`, `gen-api.log`.

### 1.3 Vì sao 2 lượt đầu đỏ (đo được, không phải mã WP-41)

1. **Lượt 1 — bước ④ integration 1/171**: `Nfr001AddressP95Tests` ném `23505` trên `IX_AddrAdministrativeUnits_TenantId_SchemaVersion_Level_Code`. Nguyên nhân: test sinh 201 mã 5-hex ngẫu nhiên (`Ma5`), unique index bỏ `ParentCode` ⇒ xác suất trùng trong lô ≈ 1,9 %/lượt; fixture dùng **Testcontainers mới mỗi lượt** (không phải rác DB). Chạy riêng 3/3 pass. ⇒ `D-341` (chạy lại 1 lượt, **không** sửa test — nợ có chủ).
2. **Lượt 2 — bước ⑱ so ảnh 53/54**: `#16 customer/list` lệch **639 431 px (ratio 0,50)**. Nguyên nhân: DB đổi 46→1 khách (người xoá 45 khách mồ côi, `D-53`); chrome trang giống hệt từng pixel, chỉ bề cao vùng mask `tbody` co theo số dòng. ⇒ `D-342` (sinh lại 1 ảnh) — nhưng tiền đề "E2E không tạo khách" **SAI**.

### 1.4 Gốc thật của bước ⑱ (đã vá — `D-343`)

- `apps/admin-web/e2e/visual/support/fixtures.ts` tạo `Khách QA <runId>` **mỗi lượt** (khoá/ĐT ngẫu nhiên) và **không xoá** (`global-teardown.ts` chỉ bật lại cờ admin; không có API DELETE khách; `D-333` ⑥ cấm thêm `psql` ghi). Khi tổng khách < page size **30**, `tbody` đổi bề cao **mỗi lượt** ⇒ `#16` trôi; đồng thời rác khách vi phạm `D-53` ⇒ bước ⑩ của cổng **kế tiếp** đỏ (gate tự đầu độc DB).
- Vá (`D-343`, A′): `fixtures.ts` tạo khách **TRƯỚC** hoá đơn với định danh **cố định** (`kh-fixture-ui41-v1` / `Khách QA fixture UI41` / `0900000041`) ⇒ `CustomerAppService.CreateAsync` trả khách **CŨ** (idempotent, API-only, 0 SQL mới); truyền `customerId` vào `POST /api/v1/pos/bills` để khách có chứng từ (không mồ côi). Sinh lại **đúng 1** PNG: `16-customer-list.png` (68 201 → 67 943 B); `#13`/`#15` đo **không** đổi.
- Xoá **một lần** 2 dòng mồ côi đã đo (`Khách QA 20261129001959440`, `Khách QA 20261129003349810`) trong 1 transaction, không CASCADE, sau **`pg_dump` tươi** `artifacts/pg-dump/n124-U41-4-truoc-xoa-khach.dump` = **1 522 804 byte** (magic `PGDMP`, `pg_restore --list` exit 0, 849 TOC); `conSong` 3→1; không đụng khách có hoá đơn.
- Chứng minh ổn định (qa): **2 lượt harness liên tiếp đều 54/54**, sau mỗi lượt `kiem-db` **moCoi=0**, `conSong=2` không đổi, id khách fixture **trùng** `3a2536f6-dadf-d5e3-d74b-d649b39381b7` (7 `PosRetailBills`). Typecheck **0** · lint **0 error/12 warning**.

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của WP-41.** Không có tệp mã nguồn sản phẩm nào đang sửa dở.
- Dọn (tuỳ chọn, ngoài repo): `D:/Projects/Tools/eCommerce-g6-n124` (worktree) và `D:/Projects/Tools/eCommerce-g6-n123` (dư ~142 MB, 1 tệp bị handle hệ thống) — `git worktree remove --force` sau khi FF; log đã copy vào `artifacts/agents/tu-dong/g6-n124/`. **2 dev server của người đã bị cổng dừng** (bước ⑰/⑱) — khởi động lại bằng launcher sẵn có.

## 3. Migration đã áp

**Không có migration, 0 thay đổi schema.** `pg_dump` chỉ để backup trước thao tác dữ liệu: `artifacts/pg-dump/n124-U41-4-truoc-co.dump` (1 454 600 B, trước bật cờ admin) và `n124-U41-4-truoc-xoa-khach.dump` (1 522 804 B, trước xoá 2 khách mồ côi). Đường lùi: `pg_restore --data-only --table=...` vào DB tạm (không restore đè DB dev).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Tóm tắt |
|---|---|---|
| **`D-340`** | TẠM CHỐT (DEC) | pg_dump tươi + `UPDATE` một cột boolean `ShouldChangePasswordOnNextLogin` của dòng ADMIN (qua cửa `D-56` `Dat-CoBuocDoiMatKhau`) khôi phục bất biến ② (24/25 → 25/25); coi việc dừng 2 dev server đã khởi động lại (≤2 PID nghe 3000/54275) là trong phạm vi `D-339`. |
| **`D-341`** | TẠM CHỐT (DEC) | `-DayDu` đỏ bước ④ vì test flaky **có sẵn** `Nfr001AddressP95Tests` (trùng khoá 5-hex ngẫu nhiên ~1,9 %/lượt) ⇒ chạy lại **đúng 1 lượt** cùng SHA, **không** sửa test trong phiên WP-41; nợ có chủ (`qa`/`W18-4`). |
| **`D-342`** | TẠM CHỐT (DEC, **bị `D-343` thay tiền đề**) | Sinh lại duy nhất `16-customer-list.png` vì `#16` đỏ 639 431 px do DB 46→1 khách; tiền đề "E2E không tạo customer" **sai**. |
| **`D-343`** | TẠM CHỐT (DEC) | **(A′)** Làm fixture khách visual **idempotent qua lượt** (định danh cố định) + gắn `customerId` vào hoá đơn bán lẻ (API-only, 0 SQL mới) để khách có chứng từ (`D-53`); xoá một lần 2 dòng mồ côi sau dump; sinh lại 1 PNG; chứng minh 2 lượt 54/54 + `moCoi=0`; đúng 1 lượt `-DayDu` cuối. |

`D-340…D-343` đã có dòng trong `docs/agents/hang-doi-xem-lai.md`. `check-agent-artifact -Kind decision -Id D-343` = **DAT**.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | `Nfr001AddressP95Tests` flaky ~1,9 %/lượt (trùng 5-hex trong lô; unique bỏ `ParentCode`) — chưa sửa (ngoài phạm vi WP-41) | 🟠 | `qa`/`W18-4` (`D-341`) |
| 2 | Harness so ảnh vẫn **phụ thuộc DB dev** (F-03): nhiều route danh sách dùng `tbody` mask theo bounding box; nếu tổng dòng < page size thì trôi. Đã vá riêng khách (fixture idempotent + có chứng từ) nhưng gốc vẫn ở DB tất định | 🟠 | `U42-4`/`U51-4` (CI Linux DB tất định) |
| 3 | Ảnh chuẩn sinh trên **Windows** (font) — tái sinh CI Linux ở `U42-4`/`U51-4` | 🟡 | `U42-4`/`U51-4` |
| 4 | `check-agent-artifact -Kind testplan` vẫn KHONG DAT chỉ vì SRS `docs/ui/00-kiem-ke.md` dùng `## §1.` (không phải `## 1.`); nội dung testplan đã đạt | 🟠 | người (`D-334`) |
| 5 | `test-cong-kiem` **Y1** xanh **chỉ trên cây sạch**: máy dev có 2–3 tệp launcher gitignored `tools/ecommerce-*.ps1`; clean clone/CI xanh | 🟡 | người/CI (`D-339` ④) |
| 6 | Worktree `eCommerce-g6-n123` (~142 MB) + `eCommerce-g6-n124` còn trên đĩa (ngoài repo) | 🟡 | người dọn |
| 7 | `@vitejs/plugin-react 6.3.0` peer Vite 8 (`D-336`) | 🟡 | `WP-42`/`WP-51` |
| 8 | Sau cổng, DB dev còn khách fixture `Khách QA fixture UI41` (`conSong=2`) — **đúng chủ ý** (idempotent, có 7 hoá đơn); sau khi `e2e` đăng nhập trình duyệt có thể bị **buộc đổi mật khẩu** (cờ `ADMIN|true`, trạng thái mặc định sau `DbMigrator`) | 🟡 | người (biết trước) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-41 (U41-4 đạt, G6 xanh) → mở WP-42.**

- `PH next` ⇒ hàng kế của chuỗi `ui-1` (WP-42). Không làm lại phần WP-41.
- (Tuỳ chọn) gỡ worktree `D:/Projects/Tools/eCommerce-g6-n124`; khởi động lại 2 dev server bằng launcher của người.
- Nợ #1 (`Nfr001` flaky) và #2/#3 (DB tất định + ảnh CI Linux) theo chủ đã ghi ở §5.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp41-nen` @ commit đo cổng **`605bc6a`** (`test(ui): N124 - U41-4 visual fixture idempotent customer bill D-343`), đã push `origin`.
- Commit kết phiên (handover + `07` §13 + state) = **docs-only** (`docs/**`, `agents/state/**`) ⇒ SHA cuối ghi ở câu trả lời / `git log -1`.
- Đã **fast-forward** `feat/ui-wp41-nen` → `origin/tich-hop/ui` (chỉ FF; SHA ghi ở câu trả lời). **Không** merge/`--force`/PR/`main`.

---

**Hàng rào agent** (phiên `N124`): `decider` ×4 (`D-340`, `D-341`, `D-342`, `D-343`) · `qa` ×2 (lượt `D-342` trả `KHONG_DAT` vì phát hiện fixture leak; lượt `D-343` vá + chứng minh 54/54 ×2). Cảnh báo hook "thiếu khối JSON" cho `decider`/`qa` = **dương tính giả đã biết** (khối JSON vẫn có). `git status` cuối: `agents/state/phien-ui-1.json`, `docs/agents/bang-phien-ui-1.md` (state) — đúng vùng.

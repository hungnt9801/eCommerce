# Handover N137 — chuỗi `ui-1` · `U44-5` (WP-44 F6/G6) — **XONG: `UI-44-deploy.md` + G6 `-DayDu` 25/25 + FF `tich-hop/ui`; ĐÓNG WP-44**

- **Ngày:** 29/11/2026 · **WP:** WP-44 · **Hàng:** `U44-5` (`loai = dong-wp`, bước `F6-G6`, vai `ops`·ORCH) · **Phiên:** N137
- **Nhánh WP:** `feat/ui-wp44-primitive` · **Nhánh tích hợp:** `tich-hop/ui` (đỉnh cũ `98ae6cc`; **đã FF** sau commit đóng phiên — `git log -1` / `git rev-parse tich-hop/ui`)
- **Trạng thái hàng:** ✅ **XONG** — `docs/ops/UI-44-deploy.md` có đường lùi 4 nhánh; `07` §13 một dòng; G6 `-DayDu` **25/25 · 1.283 s**; FF `tich-hop/ui`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N137)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp44-primitive` = `16974ee` (N136), khớp `origin` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` — healthy (5433/6380) |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | OK: bảng khớp registry |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 next` | 0 | `U44-5` |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U44-5` | 0 | **`PHIEN=N137`** |
| `origin/tich-hop/ui` là tổ tiên của `HEAD` | 0 | `98ae6cc`; ahead 13 / behind 0 ⇒ FF hợp lệ |

### 1.2 F6 — nợ tài liệu `D-355` ①(c) (`ux`)

- `docs/ui/04-primitive.md`: **1 tệp, +14 / −10**. Chữ đỏ ngữ nghĩa trên nền thường → `--danger-on-soft` **theme-aware**:
  - §1.4 BR-10, §3.2.3 Input, §3.2.9 Label/FormField, §3.3.3 DropdownMenu destructive, §3.3.8 Combobox error, §3.4 cột `invalid`;
  - §3.5 bảng **sáng**: `--danger-on-soft`/`--surface` **8.31** (+ `--surface-app` **6.64**); khối **tối**: `--surface` **7.71** / `--surface-app` **9.41**;
    ghi chú cặp cũ `--action-danger` = 6.47 sáng trên `--surface` / 5.17 trên `--surface-app` nhưng **2.76 tối** (không đạt);
  - §8 thêm **UI-44-Q9** = `D-355`; tiêu đề §8 `D-348`…`D-355`.
- Số đo lấy từ `docs/reviews/UI-44-a11y.md` §5 (a11y, không tự đặt). Giữ viền lỗi `--danger`, nền nút danger `--action-danger`, **0 token mới** (BR-04).

### 1.3 F6 — tài liệu triển khai (`ops`)

- Tạo mới `docs/ops/UI-44-deploy.md` — 6 mục theo khuôn `UI-43-deploy`: phạm vi (`git diff --stat origin/tich-hop/ui...HEAD`: **159 tệp**, +15.083/−531;
  0 `.cs`/0 migration/0 `schema.d.ts`), biến môi trường (**0** mới), thứ tự triển khai (`pnpm install` bắt buộc), **đường lùi 4 nhánh (a) toàn WP-44 /
  (b) riêng `D-355` / (c) ảnh story `story-prim-*` / (d) dữ liệu = không cần**, cổng (số đo N133–N136 + G6 N137), khi hỏng ai gọi.
- 13 SHA rollback khớp `git log origin/tich-hop/ui..HEAD` (đã đối chiếu).

### 1.4 DoD — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | **0** | XANH — "WP-44 không có mã tài liệu" |
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-44-review.md` | **0** | DAT · `verdict=PASS · P1=0` |
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-44-a11y.md` | **0** | DAT · `verdict=PASS · P1=0` |
| `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/04-primitive.md` | **1** | **KHONG-DAT chỉ vì `D-334`** (checker regex `^##\s+1\.` không đọc heading `## §1.` của `docs/ui/**`); kiểm tay **24/24 BR** + 3 dòng `exit` NC (N136) |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | sau `PH done` — OK |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | **0** | PASS — xem §7 (đo sau handover) |

### 1.5 G6 — `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`

Log đầy đủ: `artifacts/g6-daydu-N137.out.log`. Kết thúc `════ TAT CA PHEP KIEM DAT (1283s) ════` + `TONG SO BUOC DAT: 25`.
Script chỉ có `exit 0` **sau** khối tổng kết (`tools/kiem-tat-ca.ps1:857`); mọi lỗi `throw` dừng **trước** đó ⇒ **exit 0**.
(Chạy tách tiến trình để vượt trần 600 s của công cụ; log là bằng chứng, không bắt thêm được mã trả về của tiến trình đã tách.)

| # | Bước | Giây |
|---|---|---|
| 1 | Dọn tiến trình cũ + cổng trống | 1,6 |
| 2 | Build + kiểm mốc nhị phân (134 tệp, build **đã vào**) | 119,6 |
| 3 | Unit test **2691/2691** | 33,2 |
| 4 | Integration **171/171** | 40,5 |
| 5 | Mermaid **214 khối · 0 lỗi** | 16,4 |
| 6 | Cổng tài liệu — WP-44 XANH | 1,0 |
| 7 | FE typecheck **0 lỗi** + Vitest **60/60** | 23,2 |
| 8 | FE lint **0 error / 12 warning** (= nền) | 15,8 |
| 9 | Contrast token **28/28 tối** (WARN E1–E5 nợ AA có sẵn) | 0,2 |
| 10 | Build Storybook | 14,2 |
| 11 | i18n **vi 78 = en 78** (6 namespace) | 0,8 |
| 12 | `gen:api` — `schema.d.ts` **0 diff** | 2,9 |
| 13 | Bất biến DB **25/25** | 12,2 |
| 14 | Test cho chính cổng kiểm — DAT | 230,5 |
| 15 | E2E có phiên (HTML thật) — mọi ca DAT | 146,4 |
| 16 | Sổ địa chỉ HTTP thật | 34,5 |
| 17 | Khách hàng HTTP thật | 36,8 |
| 18 | Thanh toán HTTP thật | 31,3 |
| 19 | Đơn sàn đường chạy thật | 65,2 |
| 20 | Oversell 2 request đồng thời | 33,9 |
| 21 | Outbox chết-sau-commit | 42,6 |
| 22 | Outbox 2 instance | 52,0 |
| 23 | Giữ chỗ 2 instance | 50,3 |
| 24 | Web Admin E2E Playwright **8/8** | 74,7 |
| 25 | Ảnh 27 route — **58 passed · 27/27 ảnh + 27 axe** | 202,8 |

- **Tổng 25/25 bước · 1.283 s**. Stderr rỗng. 2–3 tệp local gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` được dời tạm (`Y1`) rồi **hoàn lại** ngay sau lượt chạy.
- G4/G5 của WP vẫn xanh: testplan **24/24 BR** + 3 NC (N136); `rev` **PASS P1=0** · `a11y` **PASS P1=0** (N136).

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U44-5`.** WP-44 **ĐÓNG**.
- Chuyển hàng sau: `U44-n` (**người** xem trước 24 primitive trong Storybook ~10 phút; ghi `docs/bien-ban-duyet-ui-1-primitive-<ngày>.md`; AA `D-351` người quyết) → `U45-1` (WP-45 U1 đặc tả DataTable/FilterBar…).
- **P3 hàng sau (không chặn):** R-02 `Combobox` root chưa forward `...rest`; R-03 thêm ca vitest cho fix ARIA `CommandList hidden`; A-09 `aria-hidden-focus` của `DropdownMenu` (Radix modal + trap BR-09).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới

- **Không có `D-xx` mới.** Phiên áp `D-355` ①(c) (chữ đỏ ngữ nghĩa `--danger-on-soft` theme-aware) — nợ tài liệu `ux` đã đóng.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **E1 nút chính** #059669/trắng = 3.77 (`D-351`) — ngoại lệ đã khai | 🟠 | người (`U44-n`) |
| 2 | **`D-334`** — checker testplan không đọc `## §1.`; bằng chứng tay 24/24 BR + 3 NC | 🟡 | người |
| 3 | **`pnpm build` (Next) `EPERM symlink`** ở copy `standalone` — nợ Windows có sẵn (`D-335`); compile + static xanh | 🟡 | người/CI |
| 4 | `aria-hidden-focus` DropdownMenu (axe tĩnh) + P3 R-02/R-03 | 🟡 | `rev`/hàng sau |
| 5 | Theme tối TẮT tới `WP-51` (`D-344`) | 🟢 | `WP-51` |
| 6 | 2–3 tệp local gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` làm `test-cong Y1` đỏ nếu có mặt | 🟢 | môi trường |
| 7 | Ảnh story 42 `story-prim-*` sinh trên Windows — cần tái sinh CI Linux cùng bộ trước chuẩn cuối | 🟡 | `U51-4`/CI |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-5 → hàng 👤 `U44-n` (người xem trước primitive + duyệt AA `D-351`), rồi mở `U45-1`.**

- **Người:** `U44-n` — `git switch tich-hop/ui; git pull; pnpm install; pnpm --filter @ecommerce/ui storybook`; xem ~24 primitive sáng/tối/compact, ghi biên bản duyệt. Có sửa ⇒ ORCH thêm hàng vá **trước** WP-45.
- Sau khi người duyệt: `/chay-phien-code chuoi=ui-1 U45-1` (WP-45 U1: DataTable/FilterBar/Pagination/PageTabs/BulkActionBar/ColumnChooser + ghim TanStack Table/`nuqs`).
- FF `feat/ui-wp44-primitive` → `tich-hop/ui` **đã xong**; không mở PR (PR xếp chồng mở cuối chuỗi).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44-primitive` — commit đóng phiên N137 (deploy doc + `04-primitive.md` vá `D-355` + `07` §13 + handover + registry) push ngay sau handover; **`git log -1` lấy SHA**.
- **Đã** push FF lên `tich-hop/ui` (từ `98ae6cc`, ahead 13 → thêm commit N137). **Không** merge `main`; **không** mở PR.
- `pwsh -File tools/kiem-link-tai-lieu.ps1` — **PASS** (đo sau khi tạo tài liệu này).

---

**Hàng rào agent** (phiên `N137`): `ux` 1 lượt (vá 6 mục + §3.5 + Q9; 1 tệp) · `ops` 1 lượt (deploy doc 6 mục, đường lùi 4 nhánh) · 0 `decider`/`docrev` (không có câu mở mới). Hook "thiếu khối JSON cuối" báo cho `ux`/`ops` = **dương tính giả đã biết** (N128–N137; cả hai đều trả JSON ở cuối báo cáo). `git status` cuối: đúng vùng ghi (`ux` → `docs/ui/**`; `ops` → `docs/ops/**`; ORCH → `docs/nhanh/**`, `docs/agents/**`, `agents/state/**`); **0** `.cs`, 0 migration.

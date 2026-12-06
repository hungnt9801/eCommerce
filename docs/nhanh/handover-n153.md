# Handover phiên N153 — `U46-4` (WP-46, chuỗi `ui-1`): F6 OPS + G6 XONG — `UI-46-deploy.md` + cổng ảnh `#8` theo `D-364`; G6 **26/26 · 1.134,8 s**; FF `tich-hop/ui`

- **Hàng:** `U46-4` (loai `dong-wp`, bước **F6 OPS + G6**, vai `ops → ORCH`, thêm `decider` · `qa` · `ux`) · **Nhánh:**
  `feat/ui-wp46-form` · **Phiên:** `N153`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U46-4` · `docs/ui/06-form-trang-thai.md` (38 BR) ·
  `.claude/skills/chay-phien-code/SKILL.md` §3 `dong-wp` · `D-327` · `D-329` · `D-338` · **`D-364`** · `D-335` · `D-339` · `D-361`.
- **Tiền đề:** `U46-3` (`N152`) `xong` (testplan 38/38 BR · a11y/rev PASS P1=0 · cổng nhẹ 15/15). Phiên này **không** làm lại
  bước nào của `U46-1..U46-3`; chỉ F6/G6 và đóng nợ ảnh `#8` do dữ liệu DB dev.

## 1. Đã xong

### 1.1 Baseline mở phiên (N153, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp46-form` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running/healthy** |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-46` | 0 | **XANH** — WP không có mã tài liệu feature |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) · 97,4 s |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** passed · 12 s |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1234** link markdown · **2597** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

`origin/tich-hop/ui` = `8b649bf` (là **tổ tiên** của nhánh WP ⇒ FF hợp lệ).

### 1.2 `ops` — F6: `docs/ops/UI-46-deploy.md` (mới, 155 dòng, 7 mục)
- Phạm vi: 201 tệp / **+20 749 −44** so `8b649bf`; `packages/ui/**` (101) · `apps/admin-web/**` (83, **toàn bộ `e2e/visual`**
  test-only) · `docs` (15) · `pnpm-lock.yaml` (+117, **từ `U46-2`**) · `agents/state` (1). **0 migration · 0 `.cs` · 0 schema DB ·
  0 chạm DB · 0 biến môi trường mới · 0 gói mới ở `U46-4`.**
- §3 thứ tự triển khai (FF → `pnpm install --frozen-lockfile` **có điều kiện** sau `U46-2` → `pnpm build` (`D-335` Windows) →
  Storybook → cổng nhẹ → `-DayDu` trước FF; cấm `dotnet ef database update`, cấm tắt bước CI). §4 **đường lùi** (a) toàn WP-46
  (`git revert` commit `U46-4` + 13 commit `fe6ce24 … c57a375`; đỉnh trước WP = `8b649bf`) · (b) chỉ commit `U46-4` · (c) dữ liệu =
  không cần · **(d) ảnh `#8` re-baseline (`D-364`)** = `git checkout --` spec + PNG. §5 bảng cổng (số N150–N152 + G6 N153).
  §7 nợ kế thừa (P2 theme tối, `docDeviation` vá primitive, `D-334`/`D-335`/`D-339`, `BR-08`/`BR-29`).
- 2 dòng bắt buộc `D-361` ⑦ (Linux fail-closed / Windows `⚠️ BỎ QUA ĐO` + exit 0; perf DataTable chỉ Linux trong `-DayDu`).

### 1.3 `decider` — `D-364` (TẠM CHỐT)
- **Vấn đề:** G6 lượt 2 xanh **25/26** bước; bước ⑱ visual **`57 passed, 1 failed`** — `#8 inventory/bill` lệch **1300 px**
  (ratio 0.01), ảnh chuẩn ghi tổng **227**, thực tế **409**; `InvStockDocuments` trên DB dev đã tích luỹ **413** dòng (E2E bước 25 +
  fixture visual tạo thêm dòng mỗi lượt); **UI giống hệt**, chỉ bảng auto-layout trôi `thead` + chữ số tổng.
- **`D-364`** chọn **recipe `D-338`** thay vì (A) sinh lại ảnh trần / (B) block: `qa` thêm **một** dòng
  `mask: (page) => [page.locator("main table thead")]` cho `#8` + sinh lại **DUY NHẤT** `08-inventory-bill.png` (test-only);
  **không** đổi `support/manhinh.ts`, ngưỡng `0.001`, `fullPage`, danh sách ca. **Chặn cứng:** còn lệch > ngưỡng ngoài
  `thead`/tab ⇒ dừng/báo `blocked`, không thêm mask. Lý do loại (A): mỗi lượt cổng lại thêm dòng ⇒ ảnh trần lại đỏ (không bền) và
  bake dữ liệu dev (trái `D-346`). Lý do loại (B): việc người được đề nghị (khôi phục DB dev về 227) **không có đường lùi sạch**
  (`artifacts/pg-dump/` chỉ có 283/293 dòng). Ghi dòng hàng đợi `docs/agents/hang-doi-xem-lai.md`, `reviewBefore = release`.

### 1.4 `qa` · `ux` — tài liệu theo `D-364`
- `qa`: `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts` **+2 dòng** (mask `thead` cho `#8`, cùng cơ chế `#4`/`#6`/`#13`/`#24`);
  `docs/tests/UI-46-testplan.md` +14/−1 — thêm "**Lượt 4 (N153/D-364)**: ảnh route dự kiến đổi = **`08-inventory-bill.png`**
  DUY NHẤT, do harness, 0 route đổi do sản phẩm" + BR-35 cập nhật.
- `ux`: `docs/ui/06-form-trang-thai.md` +14/−1 — §7.2 thêm ảnh route re-baseline (`D-364`) + BR-35
  "**0** ảnh route đổi **do sản phẩm**; **1** ảnh route re-baseline do mask `thead` của harness (test-only)".
- Hook ghi 2 cảnh báo "GHI NGOAI VUNG" (qa↔ux) do hai vai chạy **song song** và hook so `git status` chung; kiểm tay:
  `git diff` **đúng** vùng từng vai (qa = spec + testplan; ux = `docs/ui/06`), **không** có ghi chéo thật.

### 1.5 G6 — `-DayDu` (ORCH tự chạy trên **worktree sạch**)
- **Lượt 1:** đỏ bước 25 `E2E` vì worktree thiếu `apps/admin-web/.next/BUILD_ID` — cổng **không** tự `pnpm build` (CI build trước
  `:135`). Khắc phục môi trường: `pnpm build` (compile + static xong rồi **EPERM** `.next/standalone` = `D-335`; `BUILD_ID` **có**).
- **Lượt 2 (trước `D-364`):** **25/26** — build 0 error · unit 2691 · integration 171 · DB 25/25 · test-cổng 63/63 · E2E 8/8 ·
  probes đủ · perf bỏ qua Windows; **chỉ** bước 26 đỏ `#8` (1300 px).
- **Sửa theo `D-364` rồi xác nhận:** ① `--update-snapshots -g "#8 inventory/bill"` ⇒ **1 passed** (27,1 s);
  `git status --porcelain __screenshots__` = **đúng 1** tệp `08-inventory-bill.png` · ② lượt sạch `#8` ⇒ **1 passed** (23,3 s) ·
  ③ chạy **E2E đầy đủ** `tools/e2e.ps1` ⇒ **8/8 XANH** (53,5 s, có `03-nhap-kho`) · ④ lượt sạch `#8` sau E2E ⇒ **1 passed** (25,0 s).
- **Lượt 3 (G6 cuối): `exit 0 · 26/26 bước · 1.134,8 s`** — build 0 error · unit **2691/2691** · integration **171/171** ·
  mermaid 214/0 · DB **25/25** · test-cổng **63/63** · E2E **8/8** (64,1 s) · **visual 58 passed** (186,8 s) · probe 17/26/30/… ·
  perf DataTable Windows `[BO QUA]` (đúng `D-360` ②/`D-335`). Log `artifacts/n153/n153-g6-run3-green.log`.

### 1.6 Cổng tài liệu + FF
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (sau sửa docs) | 0 | PASS — **1241** link · **2607** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `git push origin feat/ui-wp46-form` | 0 | `fe6ce24..7f84fa0` |
| `git push origin feat/ui-wp46-form:tich-hop/ui` | 0 | **FF** `8b649bf..7f84fa0` |

Commit đóng phần mã/tài liệu: **`7f84fa0`** (`feat(ui): N153 - WP-46 U46-4 deploy doc and D-364 visual mask` — 7 tệp, +188/−2).

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U46-4` đạt DoD.** Các mục dưới là **nợ có chủ**, không phải việc dở:
- **Ảnh chuẩn `#8` gắn với dữ liệu DB dev:** mask `thead` đã áp (`D-364`) nên bền với trôi `tbody`; **CI Linux DB trống vẫn có thể
  đỏ `#8`** vì ảnh chuẩn lịch sử ghi tổng 227 mà DB trống + E2E chỉ có vài dòng — **nợ có sẵn F-03**, chủ `U42-4`/`U51-4`
  (DB tất định; đồng thời gỡ mask `thead` của `#4`/`#6`/`#13`/`#24`/`#8`). **Không** nới `0.001`/bỏ bước so ảnh trong N153.
- **`D-334`:** `check-agent-artifact -Kind testplan` vẫn exit 1 do heading `## §1.` của SRS; ORCH kiểm tay **38/38 BR** (N152).
- **`D-335`/`D-339`:** `pnpm build` EPERM `.next/standalone` (Windows) là nợ môi trường; `-DayDu` đo trên **worktree sạch**
  (checkout chính đỏ `Y1`/`B2` do 3 launcher gitignored + CRLF) — đúng tiền lệ N150–N152.
- **Đóng góp `U46-4`:** ngoài tài liệu/cổng, 1 dòng spec + 1 PNG (test-only, `D-364`) — **0** thay đổi sản phẩm.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB thật. Không cần `pg_dump` (`K-01`). DB dev chỉ bị E2E/probe tạo
dữ liệu thử như mọi lượt `-DayDu`; **không** xoá/sửa dữ liệu để xanh.

## 4. Quyết định mới

- **`D-364` — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2), phiên N153, hàng `U46-4`:** bước ⑱ đỏ DUY NHẤT `#8` do bảng
  auto-layout trôi theo `tbody` trên DB dev ⇒ áp `D-338` (mask `thead` per-route) + sinh lại **duy nhất** `08-inventory-bill.png`
  (test-only), chứng minh 2 lượt sạch + 1 lượt E2E xen giữa + 1 lượt `-DayDu` xanh; **không** sinh ảnh trần, không đổi ngưỡng/bỏ ca.
  Ghi `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md` (`reviewBefore = release`).
- Không có `D-xx` nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Ảnh chuẩn `#8` vẫn gắn dữ liệu DB dev (CI DB trống có thể đỏ) | `U42-4`/`U51-4` | F-03; mask `thead` đã áp; gỡ khi có DB tất định; **không** nới `0.001`/bỏ ca |
| 2 | P2 a11y theme tối: `Progress` 2.28 · drag-over 2.55 (< 3, 1.4.11) | `ds`/`ux` | Trước `WP-47`; đổi token/ảnh phải có quyết định |
| 3 | Vòng vá P1 chạm primitive `DatePicker`/`Combobox` (WP-44) | `rev`/`docrev` | Cần `docDeviation` BR-35 vào tài liệu |
| 4 | Hợp đồng nhãn/prop ngoài §5.1/§6.4 (`fileLabels`, nhãn optional, `unknown`, `CascadeSelect.name`, cột trùng) | `docrev`/`ux` | `TemplateEditor.labels.insert` chết sau A-02 (K-09) |
| 5 | `D-334` checker testplan không đọc `## §1.` | người sửa cổng | ORCH kiểm tay 38/38 |
| 6 | `D-335` `pnpm build` EPERM `.next/standalone` Windows · `D-339` CRLF checkout chính | người/CI | CI Linux fail-closed; worktree sạch + LF-hoá tệp baseline |
| 7 | `BR-08` p95 Windows · `BR-29` 5 route 260,9–265,1 KiB (`DangKy`) · First Load JS chưa xác nhận Linux | `qa`/`WP-47`/`ops` | `D-361` giữ 204.800 B; bootstrap `linux-ci` ở lượt CI đầu |
| 8 | `docLoiApi` giữ 48 caller; schema app `apps/admin-web/lib/schemas/**` chưa tồn tại | `WP-47` | `D-362`: hợp nhất adapter + tạo schema ở màn form đầu tiên |

**Chờ người** (gom một lần — không câu nào chặn `U47-1`; kế thừa N150–N152 + 1 câu mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **Ảnh chuẩn `#8` và CI DB trống** (F-03): chấp nhận nợ tới `U42-4`/`U51-4` hay dựng DB tất định trước? | **Giữ nợ có chủ** (mask `thead` đã áp; không nới ngưỡng) | `D-364` + testplan §7.2 + deploy §4(d) | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy như Nhanh? | **Giữ dấu chấm** (0 pixel) | `MoneyInput` theo `D-347` | Dán ở phiên kế |
| 4 | **Lượt CI Linux đầu** sau khi có PR: xác nhận đơn vị gzip Next + số route Linux | **Đọc bảng route trong log `next build`; lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci`** | Cổng bundle fail-closed đã có | Dán log ở phiên kế |
| 5 | BR-08 trên CI Linux đạt? | **QA đo lại**; đạt ⇒ đóng, vượt ⇒ mở hàng vá | Cổng đã có | Kết quả CI / phiên kế |
| 6 | P2 theme tối `Progress`/drag-over: sửa token ngay hay để `WP-47`? | **Để `ds`/`ux` quyết cùng `WP-47`** | Đã ghi nợ #2 | Phiên kế / `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U46-4` (WP-46) → mở `U47-1` (WP-47).**

- `U47-1` là hàng **`ui`**, bước **U1 thiết kế**: `ux` viết đặc tả shell + màn kho (tệp mới trong `docs/ui/`; shell Topbar 52px · BusinessSwitcher ·
  CommandPalette `Ctrl+K` · Sidebar 2 cấp ~256px + bản đồ chuyển màn kho `inventory/bill`, `bill/new`, `bill/[id]`, `bill/print`,
  `product/inventory`, `report/inventory`; bổ sung `PermissionGate` `<Can>` (P-14) + skip-link `<main>` (A-18)); `arch` cập nhật
  `docs/ui/01-kien-truc-ui.md`; `docrev` kiểm; `decider` chốt câu mở. Điều kiện: probe Code WP-47 XANH.
- Không nới `D-361`; không thêm gói ngoài `D-329`; **không** sửa primitive/pattern `WP-44`/`WP-45` thêm.
- Nợ §5 chuyển `WP-47`/`U42-4`/`U51-4` theo đúng chủ; không tự mở rộng phạm vi.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp46-form` — commit đóng phiên: **`7f84fa0`** (`feat(ui): N153 - WP-46 U46-4 deploy doc and D-364 visual mask`) +
  commit handover/registry cuối phiên (nguồn sự thật `git log -1`).
- **Push** `origin/feat/ui-wp46-form` (`fe6ce24..7f84fa0`); **FF** `origin/tich-hop/ui` **`8b649bf..7f84fa0`** (và lượt FF thứ hai
  cho commit handover/registry). **Không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`.
- Worktree đo cổng `D:/Projects/Tools/eCommerce-n153` (nhánh tạm `feat/ui-wp46-gate-n153`) **đã xoá** — không còn trong
  `git worktree list` (chỉ còn worktree cũ `eCommerce-g6-n124` của phiên trước, không thuộc N153).

---

**Hàng rào agent** (phiên `N153`): `ops` 1 lượt (28 tool) · `decider` 1 lượt (chạm trần 40 turn → `SendMessage` chạy nốt; `D-364` đã
ghi) · `qa` 1 lượt (18 tool) + 1 lượt `SendMessage` · `ux` 1 lượt (15 tool); 2 cảnh báo "GHI NGOAI VUNG" qa↔ux là **dương tính giả**
do chạy song song (kiểm tay `git diff` đúng vùng). `git status` cuối mỗi vai đúng vùng ghi.

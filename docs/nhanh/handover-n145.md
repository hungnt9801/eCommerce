# Handover phiên N145 — `U45-2` (WP-45, chuỗi `ui-1`): U2 dựng XONG 7 pattern lõi `packages/ui` — DataTable · Pagination · FilterBar · PageHeader · PageTabs · BulkActionBar · ColumnChooser

- **Hàng:** `U45-2` (loai `ui`, bước **U2 dựng**, vai `ds`, 3 batch + vá `ux`) · **Nhánh:** `feat/ui-wp45-bang-loc` · **Phiên:** `N145`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U45-2` (WP-45) · `docs/ui/05-bang-loc.md` (§1.2 hàng 1, 3–8; §3.2–§3.7; §4; §5; §6.1–§6.6) · `docs/ui/01-kien-truc-ui.md` §13 · `D-329` (ghim gói) · `D-359` (12 câu U45-1).
- **Tiền đề:** `U45-1` (`N144`) đã `xong` — đặc tả 1084 dòng/34 BR + kiến trúc §13 + DOCREV `DOC-OK`; probe WP-45 **XANH**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N145, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` | 0 | XANH — "WP-45 không có mã tài liệu" |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1209** link · **2459** đường dẫn backtick · 0 chết |
| `pnpm --filter @ecommerce/ui test` | 0 | **328/328** (42 tệp) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm lint` | 0 | 0 error · **12 warning** (có sẵn, `apps/admin-web`) |
| `git status --short` · `docker compose ps` | — | sạch · postgres+redis healthy (5433/6380) |

### 1.2 `ds` batch 1 — `DataTable` (+ ghim TanStack)
- Tệp mới: `packages/ui/src/patterns/DataTable/{DataTable.tsx, DataTable.css, DataTable.stories.tsx, DataTable.test.tsx, DataTableVirtual.tsx}` + `packages/ui/src/lib/storage.ts` (adapter `UiStorage`); export `src/index.ts`; `packages/ui/package.json` + `pnpm-lock.yaml`.
- Phủ BR-02…BR-09: sort một cột + `aria-sort`; chọn dòng 3 trạng thái + giữ theo `rowKey` qua trang, xoá khi đổi bộ lọc; ẩn/hiện + nhớ cột qua `columnStorageKey` + `storage`, không ẩn hết, cột ghim không ẩn; cột `pinned` sticky; dòng tổng `<tfoot>`; mật độ 52/40; **virtual ≥ 200** với `@tanstack/react-virtual` **chỉ nạp bằng `import()` động**; 3 trạng thái `loading/empty/emptyFiltered/error`.
- Ghim chính xác `@tanstack/react-table 9.3.1` + `@tanstack/react-virtual 3.14.28` (`D-329`/`D-359`); **không** cài `nuqs`.
- Story `20Rows` + `1000Rows` (dữ liệu giả) + `Loading/Empty/EmptyFiltered/Error`, sáng/tối/compact. Test: **328 → 341**.

### 1.3 `ds` batch 2 — `Pagination` · `FilterBar` · `PageHeader` · `PageTabs`
- BR-10: cỡ trang **20/50/100** (mặc định 20), `labels.range(from,to,total)`, Trước/Sau `disabled` thật ở biên (vá A-08), `aria-live="polite"`, `0 / 0` khi rỗng.
- BR-11/BR-12: FilterBar một hàng flex-wrap, pill/select/khoảng ngày, `Lọc` + `Xoá lọc` + `Lưu bộ lọc`; **Enter/bấm Lọc mới gửi**, không tự gửi khi gõ; `onSubmit` nhận giá trị pending; bộ lọc đã lưu qua `Dialog`/`AlertDialog` + `storageKey` (dùng lại `src/lib/storage.ts`).
- BR-13: PageHeader (breadcrumb + tiêu đề + hành động phải); PageTabs `<nav aria-label>` + `aria-current="page"` đúng 1 mục (vá A-09), badge `CountBadge` kể cả count=0.
- Test: **341 → 367**.

### 1.4 `ds` batch 3 — `BulkActionBar` · `ColumnChooser`
- BR-14: chỉ render khi `selectedCount > 0`; `Đã chọn N` + `Bỏ chọn`; hành động phá huỷ qua `AlertDialog`; đang chạy disable + `aria-busy`; kết quả 3 loại; `Esc` ⇒ `onClear`.
- BR-15: `Popover` danh sách `Checkbox` theo thứ tự cột; `Đặt lại`; trả focus về trigger; cột ghim disabled; ô tìm khi > 10 cột; không cho ẩn hết.
- Test: **367 → 386**.

### 1.5 Vá theo đối chiếu — BR-04 end-to-end + lệch đặc tả
- `ux` đối chiếu code ↔ đặc tả phát hiện `DataTable.onVisibleColumnsChange` khai mà **không bao giờ gọi**; nhánh `columnStorageKey` chỉ đọc, **không có đường ghi** khi người dùng đổi cột ⇒ BR-04 chưa đạt end-to-end.
- `ds` vá: state hiện-cột nội bộ + controlled; gọi callback thật khi đổi cột; ghi `string[]` key đang hiện vào `storage`; mount đọc + chuẩn hoá (bỏ key lạ, giữ ≥ 1 cột); thêm prop additive `columnChooser?: DataTableColumnChooserOptions` + story `DataTableWithColumnChooser`; test storage/remount/hỏng dữ liệu/không ẩn hết/Đặt lại. Test: **386 → 392**.
- `ds` sửa comment `BulkActionBar.tsx` chứa chữ "permissions" (oracle BR-32 grep phải = 0).
- `ux` vá đặc tả additive: §3.5 (`count=0` dùng `--text-muted-strong`, AA 6.92), §5.1 (`BulkActionBar.labels.actionsMenu`), §6.1 (5 prop bổ sung + `columnChooser` + ngữ nghĩa controlled/storage), §6.3 (20 khoá `FilterBarLabels`), §6.4 (`PageHeader` labels `breadcrumb`/`back`), BR-10 (`range(0,0,0)` ⇒ `0 / 0`), BR-13/BR-14 (chữ khớp API thật, giữ tiêu chí, vẫn **34 BR**).

### 1.6 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui test` | 0 | **392/392** (49 tệp; nền 328 → **+64**) |
| `pnpm test` (gốc repo = admin-web) | 0 | **60/60** (6 tệp) |
| `pnpm lint` | 0 | 0 error · **12 warning** (không phát sinh mới) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | Storybook build thành công |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 0 drift (main checkout) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **78 = 78** khoá (vi/en) |
| `pnpm --filter @ecommerce/ui contrast` | 0 | **28/28** tối · **14/14** sáng AA; 4 WARN nợ E2/E3/E4/E5 (không mới) |
| `rg` BR-25 (chuỗi vi trong pattern) · BR-25 (`next-intl`) · BR-26 (hex/rgb) · BR-26 (`var(--nh-)`) · BR-27 (import next/nuqs/api-client) · BR-32 (`permission`) | — | **0 · 0 · 0 · 0 · 0 · 0** |
| `pwsh -File tools/kiem-tat-ca.ps1` (worktree sạch `771c994`) | 0 | **14/14 bước · 399,5 s** — build 88,2 · unit **2691/2691** · integration **171/171** · mermaid **214/0** · cổng tài liệu WP-45 XANH · FE typecheck+Vitest 23 · lint 13,8 · contrast 0,1 · Storybook 12,3 · i18n 0,6 · `gen:api` 2,6 · DB **25/25** · test-cong **60/60** |
| `pnpm build` (gốc repo = `next build`) | 1 | **EPERM symlink `.next/standalone`** — nợ nền `D-335` (Windows; CI Linux xanh); **0 tệp `apps/admin-web`** đổi trong phiên |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `git diff --stat origin/tich-hop/ui...HEAD` | — | **42 tệp · +7713 / −12** (gồm `pnpm-lock.yaml` +70) |

> **Vì sao đo `kiem-tat-ca` trên worktree sạch:** test cổng `Y1` quét **mọi** `tools/*.ps1` trong checkout, gồm **3 launcher gitignored của người** (`tools/ecommerce-run-chung.ps1`, `ecommerce-start.ps1`, `ecommerce-stop.ps1` — `.git/info/exclude`); measurement tại checkout chính đỏ Y1 **không do mã** (đúng `D-339`). `D-339` cấm di chuyển/sửa/xoá 3 tệp đó ⇒ đo trên worktree ngoài repo tại đúng SHA (`D:/Projects/Tools/eCommerce-n145`, nhánh tạm `feat/ui-wp45-bang-loc-n145`), `dotnet build` + `npm --prefix tools install` trước; **không** bỏ/nới bước nào. Worktree metadata đã `git worktree prune`; thư mục tạm còn 1 tệp `esbuild.exe` bị khoá (hardlink tới tiến trình esbuild của checkout chính) — xem §5.

## 2. Chưa xong / cắt giữa

**Không có trong `U45-2`** — 7/7 pattern lõi dựng xong, mọi cổng của bước U2 xanh (trừ `pnpm build` EPERM nợ nền `D-335`). Các phần còn lại của WP-45 **đã có hàng riêng** (cắt có quyết định, không phải dở dang):

- `U45-2b` — 7 pattern bổ sung (`DataTable grouped`, `EditableGrid/LineItems`, `DetailLayout`, `StatCard`, `ExportButton`, `Timeline/ActivityLog`, `TreeView/TreeSelect`) + 2 mẫu `Templates/CRUD/DanhSach` (20/1000 dòng; tải/rỗng/lỗi) và `Templates/ChiTiet` + test + axe.
- `U45-3` — U3 kiểm: 1000 dòng cuộn 60 fps, ngân sách bundle < 200 KB gzip, a11y vai trò bảng/sort, rev; phủ cả pattern của `U45-2b`.
- `U45-4` — F6 OPS + G6 `-DayDu` + tài liệu triển khai UI-45-deploy.md (tạo ở U45-4) + FF `tich-hop/ui`.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema, không chạm DB. Chỉ thêm tệp trong `packages/ui` + `pnpm-lock.yaml` (2 gói TanStack đã ghim).

## 4. Quyết định mới

**Không có `D-xx` mới.** Áp đúng `D-329` (ghim `@tanstack/react-table 9.3.1`, `@tanstack/react-virtual 3.14.28`; **không** cài `nuqs`) và `D-359` (ngưỡng virtual 200, PageTabs `<nav>`, CSV BOM `;`, "chọn tất cả kết quả" mặc định tắt). Các prop bổ sung của `DataTable` là **additive** và đã đưa vào đặc tả §6.1 (không đổi hợp đồng hay thêm gói).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Thư mục tạm `D:/Projects/Tools/eCommerce-n145` còn 1 tệp `esbuild.exe` bị khoá | ORCH/người | `git worktree prune` **đã gỡ metadata**; tệp bị khoá do **hardlink** tới tiến trình esbuild của checkout chính. Không kill tiến trình ngoài phạm vi; dọn bằng `Remove-Item -Recurse -Force` khi esbuild của checkout chính dừng |
| 2 | `pnpm-lock.yaml` +70 dòng do 2 gói TanStack | người/CI | Bắt buộc bởi `D-329`; CI `pnpm install --frozen-lockfile` phải dùng lock mới |
| 3 | `nuqs` ghim nhưng **chưa cài** (chờ `WP-47`) | `fe`/ORCH | Đúng `D-359`/`D-329` "tránh gói không bên gọi" |
| 4 | `pnpm build` gốc repo EPERM `.next/standalone` | người/CI | Nợ nền `D-335` (Windows); **0 tệp `apps/admin-web`** đổi trong phiên; CI Linux xanh |
| 5 | Đặc tả `05-bang-loc.md` thay đổi **additive sau** DOCREV `DOC-OK` của U1 | `U45-3` (rev/a11y) | §3.5/§5.1/§6.1/§6.3/§6.4/BR-10/BR-13/BR-14 — chỉ bổ sung/khớp API thật, giữ 34 BR; U45-3 đối chiếu lại khi review |
| 6 | Ngân sách bundle + 60 fps 1000 dòng chưa đo | `U45-3` | BR-29 nói đo ở U45-3; virtual đã dùng `import()` động |
| 7 | Nợ cũ A-13/A-14/A-09 (từ `N143` §5) | `ds`/`ux`/`rev` | Chưa chạm trong phiên này |
| 8 | `D-334` checker testplan regex (`^##\s+1\.`) · `D-335` | người/ops | Nền; U45-3 phải kiểm BR tay |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) — agent **không** merge `main` | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Đang chờ; registry `nhanhGoc` vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | `D-334` sửa regex checker testplan | **Sửa checker** (một regex) | Đã ghi nợ | Phiên `ops`/người sửa `tools/agents/check-agent-artifact.ps1` |
| 3 | A-14 — gạch chân Link inline (P3) | **Gạch chân thường trực** | Primitive giữ BR-40 | `ux` cập nhật `04` BR-40 + `decider` `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U45-2 (WP-45) → mở U45-2b (WP-45).**

- Hàng kế `U45-2b`: `ds` dựng 7 pattern bổ sung (`DataTable grouped`, `EditableGrid/LineItems`, `DetailLayout`, `StatCard`, `ExportButton`, `Timeline/ActivityLog`, `TreeView/TreeSelect`) + 2 mẫu trang, theo `docs/ui/05-bang-loc.md` §1.2 hàng 2/9–16, §3.8–§3.14, §6.7–§6.13 + `D-359`; vẫn chia **batch ≤ 4 pattern/lượt** (kinh nghiệm N134/N141/N145) và commit + push sau mỗi batch xanh.
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` XANH (đã XANH ở N145).
- `U45-3` sau đó đo 60 fps + ngân sách bundle + a11y/rev cho **toàn bộ** pattern của `U45-2` + `U45-2b`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp45-bang-loc` cắt từ `origin/tich-hop/ui` (`befcc92`); phiên N145 thêm 4 commit code (`e379b2b` batch1 · `32418f7` batch2 · `c5b968c` batch3 · `771c994` vá BR-04 + đặc tả) và commit đóng phiên N145 (handover + `07` §13 + registry) — nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp45-bang-loc` sau **từng** điểm xanh batch và sau commit đóng phiên. **Không** FF lên `tich-hop/ui` ở hàng `U45-2` (chỉ ở `U45-4` khi G6 xanh). **Không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main` (người).

---

**Hàng rào agent** (phiên `N145`): `ds` **4 lượt** (batch1 72 tool · batch2 66 · batch3 44 · vá BR-04 54; hook báo "thiếu khối JSON cuối" ở batch3 — **dương tính giả** như N142–N144, JSON có trong handback) · `ux` **3 lượt** (vá đặc tả additive · BR-13/BR-14 · §6.1 `columnChooser`). `git status` cuối phiên: đúng vùng ghi (`ds` → `packages/ui/**`, `package.json`, `pnpm-lock.yaml`; `ux` → `docs/ui/05-bang-loc.md`; ORCH → `docs/nhanh/**`, `docs/agents/**`, `agents/state/**`); **0 tệp `apps/admin-web`, `e2e`, `messages`, `schema.d.ts`, `.claude/**`**; 0 `.cs`, 0 migration.

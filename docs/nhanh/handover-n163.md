# Handover phiên N163 — `U48-3` (WP-48, chuỗi `ui-1`): U2 dựng XONG Khách hàng + Nhân viên — 3 route, 5 component + 4 wrapper, 3 `loading.tsx`, `D-372`; cổng sạch 15/15

- **Hàng:** `U48-3` (loai `ui`, bước **U2 dựng**, vai `fe`) · **Nhánh:** `feat/ui-wp48-chuyen-dot-1` (tiếp từ `N162`) · **Phiên:** `N163`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U48-3` · `.claude/skills/ui-pipeline/SKILL.md` §0/§2 · `docs/ui/08-chuyen-dot-1.md` §1.2/§1.4/§3.10–§3.14/§5.1.1/§6/§8 · `D-371` · `D-372` · `D-329`/`D-347`/`D-359`.
- **Tiền đề:** `U48-2` (`N162`) `XONG` — cổng sạch 15/15; nhánh `48183e9`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N163, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp48-chuyen-dot-1` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up (healthy)** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-48` | 0 | **XANH** — "WP-48 không có mã tài liệu" |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (CS8604 có sẵn, ngoài phạm vi) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** passed |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1311** link · **2733** backtick · 0 chết |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

### 1.2 `fe` — dựng 3 route + 5 component + 4 wrapper + 3 `loading.tsx`
- **Khách hàng (`fe` phần 1):** `customer/list` (`PageHeader` + `PageTabs` 5 tab từ `dem.tabs` + `CountBadge` kể cả `count=0` + `CustomerFilterForm` GET + `CustomerListTable` (`DataTable` + `Pagination` `pageSize=30`, `pageSizeOptions=[30]`, bỏ trống `onPageSizeChange`)); `customer/[id]` (`PageHeader` + `Alert tone="danger"` vượt hạn mức + `PageTabs` `?tab=` + `DescriptionList` + 3 bảng tab qua `CustomerTabTables` + tab chăm sóc **server-rendered**, không `Timeline` + `CareForm`/`SegmentForm`); 2 `loading.tsx` (`PageSkeleton` `list`/`detail`).
- **Nhân viên (`fe` phần 2):** `settings/staff` (`PageHeader` + `Alert tone="info"` + `StaffForm` + Card `StaffListTable` 8 cột + Card `ScopeSelect` + `RoleScopeTable` + `PermissionMatrix`); `StaffForm`/`PermissionMatrix`/`ScopeSelect` → `Card`/`FormField`/primitive/`Alert`; **BR-20**: mọi checkbox ma trận dùng primitive `Checkbox` có `aria-label` = `common.staff.matrix.cell(permission, role)`; `rg '<input[^>]*type="checkbox">'` = **0**; 1 `loading.tsx` (`PageSkeleton list`).
- **Đúng 8 wrapper của §1.2:** `U48-2` 4 + `U48-3` 4 (`CustomerFilterForm`, `CustomerListTable`, `CustomerTabTables`, `StaffListTable` — 1 tệp chứa 2 bảng, không tạo wrapper thứ hai). **Đúng 3 `loading.tsx`** cho `customer/list`, `customer/[id]`, `settings/staff`.
- **i18n:** `common.customers.*`, `common.staff.*`, `common.staff.table.*`, `common.pageHeader.*`, `common.pageTabs.*`, `common.dataTable.*`; **không** thêm namespace; `vi` giữ nguyên văn chuỗi đang hiện; `en` phủ 100%; `null/undefined` → `—`, `0` vẫn render `0`.
- **Giữ:** URL/tham số (`q,tab,type,levelId,conNo,page`; `?tab=`; 6 `apiGetSafe`), endpoint/payload, `pageSize`, `data-testid`, `<Can>`, optimistic rollback ma trận, `PUT /settings/permissions` + `/settings/data-scopes`, `POST /customers/{id}/care` + `PUT /customers/{id}/segment`, UTC conversion, `name` ô form; 0 hex/rgb; 0 `<table>` tự viết; 0 `Form`/`FormItem`/`useForm`/`FilterBar`/`parseTableState`; 0 gói mới.

### 1.3 `D-372` — vá "empty ≠ error" (BR-24)
`decider` ra `D-372` (TẠM CHỐT, uỷ quyền `D-327` ⑥/M2) cho mâu thuẫn §3.12/BR-17 ("giữ 6 lời gọi `apiGetSafe`") ↔ BR-24/§3.14 (error = `ErrorState`):
- `settings/staff`: **giữ đúng 6** `apiGetSafe`; fallback 5 nguồn bắt buộc (`nhanVien`, `cuaHang`, `phongBan`, `phamVi`, `maTran`) → `null` sentinel; `loi` ⇒ `ErrorState` + "Thử lại" (`Button asChild` + `Link`, sibling), ẩn 4 khối dữ liệu; `cuaToi` `null` hợp lệ, không tính lỗi; sau guard `?? []`.
- `customer/list`: bỏ `try/catch` bọc `apiGetSafe` (dead code) → cùng sentinel `null` + `ErrorState` render được; `customer/[id]` đã đúng mẫu.
- `ux` sửa cùng phiên: BR-03 tách "cấm đổi lời gọi/URL" khỏi "cho phép đổi đối số fallback `apiGetSafe` sang `null`"; BR-17 + §3.12 thêm bullet sentinel; §3.14 ghi chú `customer/list`; giữ **29 BR**.

### 1.4 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/admin-web lint` | 0 | **0 error · 5 warning** (có sẵn, ngoài phạm vi) |
| `pnpm --filter @ecommerce/admin-web typecheck` | 0 | — |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **7 tệp / 63 ca** (không đổi) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **vi 1110 = en 1110** · 6 namespace |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 82/82 path · **0 drift** |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | **28/28 tối · 14/14 sáng** AA |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build completed |
| **`pwsh -File tools/kiem-tat-ca.ps1` trên worktree sạch `f40e490`** | **0** | **15/15 · 360,4 s** — build 0 error/9 warning · unit 2691 · integration 171 · DB 25/25 · test-cổng 63/63 · FE typecheck/unit · lint · contrast · storybook · i18n · bundle (bỏ qua do `D-335`) · gen:api 0 drift |
| `rg -n '#[0-9a-fA-F]{3,8}\|rgba?\('` trên tệp phạm vi | — | **0** |
| `rg '<table\|nh-table\|nh-btn\|nh-card'` trên tệp phạm vi | — | **0** |
| `rg 'FormItem\|useForm\|react-hook-form'` trên tệp phạm vi | — | **0** |
| `rg '<input[^>]*type="checkbox">' PermissionMatrix.tsx` | — | **0** |
| `rg -nP '[\x{00C0}-\x{1EF9}]'` (bỏ comment) trên tệp phạm vi | — | **0** |
| `rg -c 'apiGetSafe<' settings/staff/page.tsx` · `rg 'apiGet(\|allSettled'` | — | **6** lời gọi · **0** |
| Tệp đổi | — | commit `ca12f26` **19 tệp** (3 route + 5 component + 4 wrapper + 3 `loading.tsx` + 2 `messages` + 2 registry) · commit `f40e490` **5 tệp** (2 page + `D-372`/hàng đợi + `08`); **0 `.cs` · 0 migration · 0 gói/lockfile/schema** |

> Cổng đo trên **worktree sạch ngoài repo** tại đúng `f40e490` (quy trình `N162`/`N158`): `pnpm install --frozen-lockfile` · `npm --prefix tools install` · `dotnet build` · `pnpm gen:api` 1 lần · chuẩn hoá LF `tools/ngan-sach-bundle-baseline.ps1`. Log sao lưu `artifacts/n163/` (và `artifacts/n163/f40e490/`). Worktree đã xoá. Bước FE build + bundle bỏ qua do `D-335` (EPERM `.next/standalone` trên Windows); CI Linux fail-closed.

### 1.5 Lệch đã xét và **chấp nhận**
| # | Điểm | Kết luận |
|---|---|---|
| 1 | `settings/staff` thiếu `ErrorState` do `apiGetSafe` nuốt lỗi | **Đã vá** theo `D-372` (sentinel `null`), cùng lớp ở `customer/list` |
| 2 | `next build` EPERM `.next/standalone` | `D-335` — nợ môi trường Windows; CI Linux xanh; **không** tắt `standalone` |
| 3 | `StaffListTable` chứa 2 export (DS + phạm vi vai trò) | Đúng BR-01 "đúng 1 wrapper Nhân viên"; không tạo tệp thứ hai |

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — `U48-3` đạt DoD U2 (cổng sạch 15/15). Các hàng còn lại của WP-48 đã có nhận chủ:

- `U48-4` (qa · a11y · rev): testplan, so 11 ảnh, E2E 8/8, axe sáng/tối (**BR-20** `label` = 0), xác nhận 11 P2 + 5 P3 docreview; **ca `D-372`**: mock 500 ⇒ `ErrorState` `role="alert"` + "Thử lại", mock rỗng ⇒ `EmptyState`/hướng dẫn 0 `role="alert"`.
- `U48-5` (F6 + G6 `-DayDu` + FF `tich-hop/ui`).

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB dữ liệu. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-372`** — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2), phạm vi `settings/staff` (+ cùng lớp `customer/list`), `reviewBefore = release`, mốc sớm `U48-4`: giữ đủ **6 lời gọi `apiGetSafe`**, đổi fallback 5 nguồn bắt buộc sang `null` sentinel ⇒ `ErrorState` + "Thử lại"; 0 `apiGet`/`allSettled`, 0 đổi endpoint/URL/payload/thứ tự, 0 khoá i18n mới. Đã ghi `docs/nhanh/decisions.md` + một dòng `docs/agents/hang-doi-xem-lai.md`.
- `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` → **exit 0** (ux chạy; ORCH xác nhận dòng `D-372`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm build` EPERM `.next/standalone` | người/CI | `D-335`; CI Linux xanh; không lách cấu hình |
| 2 | `kiem-tat-ca` bỏ qua bước FE build + bundle trên Windows | người/CI | Hệ quả `D-335`; CI Linux fail-closed |
| 3 | `D-372` chưa có test RSC tự động | `qa` | `U48-4`: ca mock 500 vs rỗng; trước khi vá `customer/list` ca 500 đỏ |
| 4 | BR-20 (`critical label` = 0) chưa chạy axe | `qa`/`a11y` | `U48-4` chạy `03-axe.spec.ts`, đọc `axe-summary.json` slug `18-settings-staff` |
| 5 | 11 ảnh route + E2E 8/8 chưa đo | `qa` | `U48-4`; ngoài danh sách §7 ⇒ đỏ |
| 6 | 11 P2 + 5 P3 docreview vòng 2 (áp hậu kiểm) | `rev`/`ux` | `U48-4` xác nhận lần cuối |
| 7 | `D-371` Q3: cỡ trang 30/200 là ngoại lệ `01` §13.2/`05` §6.2 | `ux`/ORCH | Hàng vá tài liệu sau (inbox #2) |
| 8 | Drawer <1024 hoãn `WP-51` | `fe`/`ds` | `D-371` Q1 |
| 9 | P2 a11y có sẵn: color-contrast 24 viol/946 node, scrollable-region-focusable 2, `BusinessSwitcher --multi` `aria-hidden-focus` | `ds`/`ux`/`rev` | Nợ UI-41/UI-44; không hạ chuẩn |
| 10 | `#7`/`#20` flake visual (dữ liệu DB dev) | `qa` | `D-370` mask `#20` |
| 11 | `D-334` checker testplan không đọc `## §1.` | người | Testplan UI-48 kiểm tay |
| 12 | Ràng buộc `FormField`/`Pagination`/`DataTable` vào `05`/`06` chưa ghi | `ux` | Inbox #1/#3 |
| 13 | `TreeView` không có slot sửa node | `ds` | Inbox #4 |

**Chờ người** (gom một lần; kế thừa `N162`):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-372` (và `D-365`…`D-372`) trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |
| 5 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-48 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U48-3` (WP-48 U2) → mở `U48-4` (WP-48 U3: `qa` · `a11y` · `rev`).**

- `U48-4`: testplan UI-48 (tạo trong `docs/tests/` ở bước này) phủ 29 BR (đặc biệt **BR-20** `label`, **BR-24** + `D-372` ca 500 vs rỗng), so 11 ảnh route §7, E2E 8/8, axe sáng/tối, a11y + rev `PASS P1=0`; negative control đỏ→xanh cho test mới.
- Probe `-CheDo Code -WP WP-48` vẫn XANH; đọc đặc tả **hiện tại** (đã có `D-372`); lệch ⇒ `docDeviation`, không tự sửa `05`/`06`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp48-chuyen-dot-1` (cắt từ `origin/tich-hop/ui` @ `db01ce8`; tiếp từ `N162` `48183e9`).
- Commit nội dung: **`ca12f26`** (`feat(ui): N163 - WP-48 U48-3 chuyen khach hang va nhan vien`; 19 tệp, +2209/−821).
- Commit vá + tài liệu: **`f40e490`** (`fix(ui): N163 - WP-48 U48-3 sentinel loi ErrorState va D-372 docs`; 5 tệp, +72/−41). **Đỉnh nhánh = `f40e490`.**
- **Đã push** `origin/feat/ui-wp48-chuyen-dot-1` → `f40e490`. **Chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U48-5`). **Không** mở PR riêng; **không** merge `main`.

---

**Hàng rào agent** (phiên `N163`): `fe` **3 lần gọi** — phần Khách hàng (`a343…`, 93 tool; chạm trần 60 turn rồi resume), phần Nhân viên (`ae4c…`, 64 tool), vá `D-372` (`a197…`, 26 tool). `decider` 1 lần (44 tool, ghi `D-372`). `ux` 1 lần (18 tool, sửa `08`). Chặn dừng: **0**. Ghi ngoài vùng ghi: **0**.

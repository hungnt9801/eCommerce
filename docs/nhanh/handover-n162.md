# Handover phiên N162 — `U48-2` (WP-48, chuỗi `ui-1`): U2 dựng XONG Thông báo + Khuyến mại — 8 route, 4 wrapper, 2 `AlertDialog`, `TreeBuilder`; cổng sạch 15/15

- **Hàng:** `U48-2` (loai `ui`, bước **U2 dựng**, vai `fe`) · **Nhánh:** `feat/ui-wp48-chuyen-dot-1` (tiếp từ `N161`, cắt từ `origin/tich-hop/ui` @ `db01ce8`) · **Phiên:** `N162`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U48-2` · `.claude/skills/ui-pipeline/SKILL.md` §0/§2 · `docs/ui/08-chuyen-dot-1.md` (đặc tả hiện tại, 1.138 dòng) · `D-371` · `D-365` Q5 · `D-329` · `D-347` · `D-359`.
- **Tiền đề:** `U48-1` (`N161`) đã `DOC-OK` (P1=0) + `D-371`; probe Code WP-48 **XANH** ("Không có tài liệu feature").

## 1. Đã xong

### 1.1 Baseline mở phiên (N162, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp48-chuyen-dot-1` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up (healthy)** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-48` | 0 | **XANH** — "WP-48 không có mã tài liệu" |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (CS8604 có sẵn, ngoài phạm vi) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** passed |

### 1.2 `fe` — dựng 8 route + 6 component + 4 wrapper (2 commit)
- **Thông báo:** `notifications/templates` (danh sách + `FilterForm` client trong `TemplateTable`), `templates/new` (`TemplateForm`), `templates/[id]` (`TemplateVersionEditor`), `notifications/queue` (`QueueTable`), `notifications/batches` (`BatchForm`, `BatchApprove`).
- **Khuyến mại:** `promotion` (danh sách), `promotion/new` (`PromotionForm`), `promotion/[id]` (+ **`TreeBuilder`** giữ nguyên logic đệ quy `themNhom/themLa/xoaNode/doiNhom/doiRule/luuCay/duyet/doiTrangThai`, chỉ đổi lớp trình bày — `D-371` Q2).
- **4 wrapper `"use client"` mới (đúng §1.2):** `components/notifications/QueueFilterForm.tsx`, `QueuePager.tsx`; `components/promotion/PromotionFilterForm.tsx`, `PromotionListTable.tsx`. Không tạo wrapper/`loading.tsx` nào khác.
- **2 hộp thoại tự viết → `AlertDialog`** (`D-371` Q4): `BatchApprove` (duyệt lô gửi ra người thật) + `TemplateVersionEditor` (publish version bất biến); **không** prop `loading`, caller tự giữ **single-flight** bằng ref, lỗi **không** đóng hộp.
- **Giữ nguyên:** `pageSize` 50 (`queue`, `promotion`) / 200 (`templates`, `batches`) qua `pageSize`+`pageSizeOptions` (`D-371` Q3), không `parseTableState`; URL/tham số/endpoint/payload/`data-testid`; che PII `D-191`; 0 hex/rgb trong `.tsx` (kiểm `rg` = 0); `TreeBuilder` 0 `TreeView`/`TreeSelect`; 0 gói mới; 0 diff `schema.d.ts`/`package.json`/`pnpm-lock.yaml`.
- **i18n (§5.1/§5.1.1):** 6 `loading.tsx` thay bằng `PageSkeleton` (`list`/`form`/`detail`) + `getTranslations`; nhãn enum qua `common.notifications.enums.*` / `common.promotions.enums.*` (thêm tham số `t` tuỳ chọn cho `nhan*`, không truyền ⇒ giữ nhãn `vi` cũ, test lib không đổi) — route `en` hết tiếng Việt cho enum.

### 1.3 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/admin-web lint` | 0 | 0 error · 6 warning (e2e có sẵn) |
| `pnpm --filter @ecommerce/admin-web typecheck` | 0 | — |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **7 tệp / 63 ca** (không đổi) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **vi 904 = en 904** · 6 namespace |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 82/82 path · **0 drift** |
| `node packages/ui/scripts/check-contrast.mjs` | 0 | **28/28 tối · 14/14 sáng** AA |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build completed |
| `pnpm --filter @ecommerce/admin-web build` | **1** | compile + static pages 4/4 OK; **EPERM `.next/standalone`** (`D-335`, nợ môi trường Windows, không lách cấu hình) |
| **`pwsh -File tools/kiem-tat-ca.ps1` trên worktree sạch** `48183e9` | **0** | **15/15 · 416,4 s** — build 0 error/9 warning · unit 2691 · integration · DB 25/25 · test-cổng 63/63 · FE typecheck/unit · lint · contrast · storybook · i18n · bundle · gen:api 0 drift |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1310** link · **2729** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| Tệp code đổi | — | 8 route + 6 component + 4 wrapper + 6 `loading.tsx` + 2 `lib/*.ts` + 2 `messages/*.json`; **0 `.cs` · 0 migration · 0 gói/lockfile/schema** |

> Cổng trên **checkout chính** đỏ bước 15 `Y1` do 2 launcher gitignored của người (`ecommerce-run-chung.ps1`, `ecommerce-start.ps1` — `D-339` cấm đụng) ⇒ đo lại trên **worktree sạch ngoài repo** ở đúng `48183e9` (quy trình như `N158`/`N160`): `pnpm install --frozen-lockfile` · `npm --prefix tools install` · `dotnet build` · `pnpm gen:api` 1 lần · chuẩn hoá LF `tools/ngan-sach-bundle-baseline.ps1` ⇒ **exit 0**. Log sao lưu `artifacts/n162/`. Worktree đã xoá.

### 1.4 Lệch đã xét và **chấp nhận** (không cần sửa đặc tả)
| # | Điểm | Kết luận |
|---|---|---|
| 1 | `QueueTable`: `DataTable` không có API dòng mở rộng nội tuyến ⇒ nút `aria-expanded`/`aria-controls` ở cột đầu + panel chi tiết ở `footer` (một dòng mở) | **Đúng BR-07** (chỉ buộc nút + `aria-*`, cấm `<tr onClick>`); `U48-4` QA xác nhận |
| 2 | `QueuePager` chỉ render khi `total > pageSize=50` | Giữ hành vi gốc, tránh thanh phân trang rỗng; đặc tả không buộc luôn render |
| 3 | `TemplateTable` lọc client áp dụng khi bấm **Lọc** (không live như code cũ) | Đúng `FilterForm` `mode="controlled"` §6.2/BR-04; `U48-4` QA xác nhận |
| 4 | `next build` EPERM `.next/standalone` | `D-335` — nợ môi trường Windows; CI Linux xanh; **không** tắt `standalone` |

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — `U48-2` đạt DoD U2 (cổng sạch 15/15). Các hàng còn lại của WP-48 **đã có nhận chủ**:

- `U48-3` (fe: Khách hàng ×2 + `CareForm`/`SegmentForm`, Nhân viên + `PermissionMatrix`/`ScopeSelect`; **bắt buộc BR-20** `critical label`; 4 wrapper còn lại + 3 `loading.tsx`).
- `U48-4` (qa · a11y · rev: testplan, so 11 ảnh, E2E, axe, xác nhận 11 P2 + 5 P3 docreview đã áp; kiểm 3 lệch §1.4).
- `U48-5` (F6 + G6 `-DayDu` + FF `tich-hop/ui`).

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB dữ liệu. Không cần `pg_dump`.

## 4. Quyết định mới

- **Không có `D-xx` mới.** Áp đúng `D-371` (Q1 hoãn Drawer <1024 sang `WP-51`; Q2 `TreeBuilder` đệ quy; Q3 cỡ trang 30/50/200; Q4 `AlertDialog` không `loading`; Q5 0 gói).
- `check-agent-artifact -Kind decision` không cần chạy lại (không thêm dòng); `decisions.md` không đổi.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm build` EPERM `.next/standalone` | người/CI | `D-335`; CI Linux xanh; không lách cấu hình |
| 2 | `kiem-tat-ca` checkout chính đỏ bước 15 `Y1` do 2 launcher gitignored | chủ môi trường | `D-339`; đã đo trên worktree sạch `48183e9` |
| 3 | 3 lệch đã chấp nhận §1.4 (panel footer, pager có điều kiện, lọc khi bấm) | `qa` | `U48-4` xác nhận theo BR-04/BR-07 |
| 4 | 11 P2 + 5 P3 docreview vòng 2 (áp hậu kiểm) | `rev`/`ux` | `U48-4` xác nhận lần cuối |
| 5 | `D-371` Q3: cỡ trang 30/200 là ngoại lệ `01` §13.2/`05` §6.2 | `ux`/ORCH | Hàng vá tài liệu sau (inbox #2) |
| 6 | Drawer <1024 hoãn `WP-51` | `fe`/`ds` | `D-371` Q1; giữ thiết kế `D-365` Q4 |
| 7 | P2 a11y có sẵn: color-contrast 24 viol/946 node, scrollable-region-focusable 2, `BusinessSwitcher --multi` `aria-hidden-focus` | `ds`/`ux`/`rev` | Nợ UI-41/UI-44; không hạ chuẩn; `U48-4` |
| 8 | `#7`/`#20` flake visual (dữ liệu DB dev) | `qa` | `D-370` mask `#20`; fix bền `U42-4`/`U51-4` |
| 9 | `D-334` checker testplan không đọc `## §1.` | người | Testplan UI-48 kiểm tay |
| 10 | Ràng buộc `FormField`/`Pagination`/`DataTable` vào `05`/`06` chưa ghi | `ux` | Inbox #1/#3; `08` là nguồn cho đợt 1 |
| 11 | `TreeView` không có slot sửa node | `ds` | Inbox #4; muốn thay `TreeBuilder` ⇒ hàng `ds` riêng |

**Chờ người** (gom một lần; kế thừa `N161`):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-371` (và `D-365`…`D-371`) trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |
| 5 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-48 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U48-2` (WP-48 U2) → mở `U48-3` (WP-48 U2: `fe` chuyển Khách hàng + Nhân viên).**

- `U48-3` là hàng `fe`: chuyển 2 màn Khách hàng (`customer/list`, `customer/[id]` + `CareForm`/`SegmentForm`) + `settings/staff` (+ `PermissionMatrix`/`ScopeSelect`) theo `docs/ui/08-chuyen-dot-1.md` §8; giữ URL/API/`pageSize=30`; thêm đúng 4 wrapper còn lại + 3 `loading.tsx` (`customer/list`, `customer/[id]`, `settings/staff`); **bắt buộc BR-20** (`critical label`); theo `D-371`.
- Probe `-CheDo Code -WP WP-48` vẫn XANH; đọc đặc tả **hiện tại**; lệch ⇒ `docDeviation`, không tự sửa `05`/`06`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp48-chuyen-dot-1` (cắt từ `origin/tich-hop/ui` @ `db01ce8`).
- Commit nội dung: **`d5c626e`** (`feat(ui): N162 - WP-48 U48-2 chuyen thong bao va khuyen mai`; 24 tệp, +3074/−1826).
- Commit vá: **`48183e9`** (`fix(ui): N162 - WP-48 U48-2 loading PageSkeleton + i18n enum labels`; 21 tệp, +299/−185). **Đỉnh nhánh = `48183e9`.**
- **Đã push** `origin/feat/ui-wp48-chuyen-dot-1` → `48183e9`. **Chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U48-5` mới đẩy fast-forward). **Không** mở PR riêng; **không** merge `main`.

---

**Hàng rào agent** (phiên `N162`): `fe` **2 lần gọi** — lần 1 (`a822…`) chạm trần 60 turn rồi resume, lần 2 (`a876…`, vá 2 lệch) 104 tool. Chặn dừng: **0**. Cảnh báo hook "thiếu khối JSON cuối": **2** (harness handback không đọc được khối JSON; báo cáo thực tế **có** JSON). Ghi ngoài vùng ghi: **0** (fe chỉ sửa `apps/admin-web/**` trừ `e2e/`/`test/` + `messages`/`lib`; `docs/agents` + `agents/state` do PH/ORCH).

# Handover phiên N167 — `U49-2` (WP-49, chuỗi `ui-1`): U2 DỰNG XONG ĐƠN HÀNG (danh sách · chi tiết · `OrderActions` · `OrderStatusBadge`) + SẢN PHẨM (`product/item`) — `D-383` · cổng `kiem-tat-ca` 15/15

- **Hàng:** `U49-2` (loai `ui`, bước **U2 dựng**, vai `fe`) · **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · **Phiên:** `N167`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U49-2` · `.claude/skills/ui-pipeline/SKILL.md` §2 · `docs/ui/09-chuyen-dot-2.md` §1.2/§1.4/§3.1–§3.5/§4.6/§5/§6.8/§8 · handover `N166` · `D-376`…`D-383`.
- **Tiền đề:** `U49-1` xong ở `N166` (`fac259d`). Nhánh WP-49 tiếp tục trên đỉnh `fac259d`.

## 1. Đã xong

### 1.1 Chuẩn bị + baseline (đầu phiên)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · nhánh sẵn có `feat/ui-wp49-chuyen-dot-2` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up (healthy)** |
| `docker compose ps` lock `artifacts/agents/tu-dong/chay-tu-dong.lock` | — | có, nhưng `CHAY_TU_DONG_PHIEN=1` ⇒ đang là bộ chạy, hợp lệ |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-49` | 0 | **XANH** — WP-49 không có mã tài liệu (`07` ghi "Không có tài liệu feature") |
| `PH check` (đầu phiên) | 0 | `OK: bang khop registry` · `PH start` ⇒ `PHIEN=N167` |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (đều có sẵn trước phiên) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691 pass · 0 fail** |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — **450** tệp · **1 351** link · **2 837** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

### 1.2 `fe` — chuyển 3 màn + 2 component nghiệp vụ (chỉ lớp trình bày)
- **Batch 1 — Đơn hàng danh sách** (commit `69a4b17`):
  `app/[business]/order/manage/page.tsx` → `PageHeader` + `PageTabs`/`CountBadge` (14 tab, `tab.key` + fallback `tab.label`, `aria-current`) + `OrderFilterForm` + `OrderListTable` + `EmptyState`/`ErrorState`; tạo `components/order/OrderFilterForm.tsx` (client, form GET `tab,q,type,source,warehouseId,from,to`, `Xoá lọc`), `components/order/OrderListTable.tsx` (client: `DataTable grouped` nhóm theo ngày + `Pagination` `pageSize=20`/`[20]`/`disabled` thật), `app/[business]/order/manage/loading.tsx` (`PageSkeleton list`); `OrderStatusBadge.tsx` bỏ `TONE_STYLE` hex → `Badge` (`success/warning/danger/info/neutral`).
- **Batch 2 — Đơn hàng chi tiết + `OrderActions`** (commit `c038441`):
  `app/[business]/order/manage/[id]/page.tsx` → `Breadcrumb` + `PageHeader` + `PageTabs` (`?tab=`, `info/lines/history`) + `DescriptionList` + `OrderLinesTable` + `Timeline` + `DetailLayout` (main + rail 320); `components/order/OrderActions.tsx` chỉ đổi lớp (`Card`/`Button`/`FormField`/`Select`/`Input`/`Alert`), giữ nguyên 2 endpoint + payload + `sortTransitions` + `router.refresh()` + single-flight + `canCancel`/`isCancelled`, panel huỷ `aria-expanded`/`aria-controls`/`role="group"`; tạo `components/order/OrderLinesTable.tsx` (client, kèm `OrderHistoryTimeline` trong cùng tệp vì `Timeline.labels.tone` là hàm — RSC không truyền hàm) + `app/[business]/order/manage/[id]/loading.tsx`.
- **Batch 3 — Sản phẩm danh sách** (commit `598c8b6`):
  `app/[business]/product/item/page.tsx` → `PageHeader` + `PageTabs` (4 tab, `count` chỉ "Tất cả") + `ProductFilterForm` + `ProductListTable` + `EmptyState`/`ErrorState`; tạo `components/product/ProductFilterForm.tsx` (client, GET `q` + hidden `status`), `components/product/ProductListTable.tsx` (client, `DataTable` + `Pagination` `20`/`[20]`), `app/[business]/product/item/loading.tsx`; thay `money` cục bộ bằng `money`/`dateOnly` từ `@/lib/format`.
- **i18n:** khoá mới dưới `common.orders.*`/`common.products.*`, cập nhật **cả** `messages/vi.json` + `messages/en.json`; `vi = en` sau 3 batch (**1 349 = 1 349** khoá). 0 namespace mới.
- **`product/inventory` (WP-47):** `git diff --stat -- "apps/admin-web/app/[business]/product/inventory" apps/admin-web/components/inventory` = **rỗng** (0 px, đúng §1.2).

### 1.3 `decider` + `ux` — `D-383` và amend BR-06
- `fe` báo `DataTable` chế độ `grouped` không phát `aria-rowcount` (chỉ `isVirtual` — `DataTable.tsx:893`), trong khi BR-06 đòi vá A-16; `D-380` cấm sửa `packages/ui/src/patterns/DataTable/**`.
- `decider` xác minh bằng đồ thị + đọc mã ⇒ **`D-383` `TẠM CHỐT (DEC)`**: giữ `D-380`, chấp nhận `grouped` như hiện có (A-16 đạt bằng `th[scope="rowgroup"]` `DataTable.tsx:1029-1032` + nhãn đếm nhóm `:1068-1070`, có test `DataTable.test.tsx:638-659`); `aria-rowcount`/`aria-rowindex` cho `grouped` hoãn thành nợ A-16 (chủ WP `packages/ui` kế tiếp / `U51-4`); `U49-4` không coi thiếu `aria-rowcount` là P1; `ux` amend BR-06 cùng PR.
- `ux` amend đúng BR-06 của `docs/ui/09-chuyen-dot-2.md` (**+5 / −2** dòng), không đụng BR khác, không đụng `01-kien-truc-ui.md` (commit `d4c87cb`).
- Ghi `D-383` vào `docs/nhanh/decisions.md` + một dòng nợ trong `docs/agents/hang-doi-xem-lai.md` (commit `c2e1cea`).

### 1.4 DoD U2 (ORCH tự chạy lại)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm typecheck` (admin-web) | 0 | 0 lỗi |
| `pnpm lint` (admin-web) | 0 | **0 error · 5 warning** (cũ: `PosTerminal`/`ReturnForm`/`e2e/08`) |
| `pnpm test` (admin-web) | 0 | **86 pass / 86** — không giảm so với trước phiên |
| `pnpm check:i18n` | 0 | **1 349 = 1 349** · 6 namespace |
| `pnpm --filter @ecommerce/ui build-storybook` (qua cổng) | 0 | 13.1 s |
| `pnpm gen:api` + `git diff --exit-code schema.d.ts` | 0 | **0 diff** (82/82 path) |
| `check-contrast` (qua cổng) | 0 | tối 28/28 AA; sáng còn **1 WARN E5** (`--nh-white`/`--danger` = 3.76 — nợ thiết kế có sẵn) |
| `pnpm build` (admin-web, chạy tay) | 1 | **EPERM symlink** ở "Collecting build traces" (standalone) — `D-335` Windows; compile + static gen **đã xong** |
| `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **15/15 bước** · build 0 error · test 2691 + 171 · mermaid 214/0 · i18n · DB **25/25** · test cổng **63/63** |
| `git diff --diff-filter=DR ... -- apps/admin-web` | — | **0** tệp xoá/đổi tên |
| Tệp mới (`apps/admin-web`) | — | **5 wrapper + 3 `loading.tsx`** — đúng tập con danh sách BR-01 (12 + 5) |
| `rg '#hex\|rgba'` trên 10 tệp phạm vi | 1 | **0 match** (BR-23) |
| `rg 'aria-disabled'` trên `order/manage` + `product/item` | 1 | **0 match** (BR-06/BR-10) |
| `rg 'v1/orders/\$\{orderId\}/(transitions\|cancel)'` `OrderActions.tsx` | 0 | **2** (BR-08) |
| Endpoint/param (BR-03) | — | giữ `orders?`, `orders/tabs`, `orders/{id}`, `history?maxResultCount=50`, `?tab=`, `products?` `pageSize=20`, `q/status/type/source/warehouseId/from/to/page` |

> **Ghi chú đo cổng:** checkout này có **3 launcher gitignored** trong `tools/` (`ecommerce-run-chung.ps1`, `ecommerce-start.ps1`, `ecommerce-stop.ps1`) dùng API chỉ-Windows ⇒ ca `Y1` của `test-cong-kiem` đỏ **không do mã sản phẩm**. Đã tạm chuyển 3 tệp ra ngoài, chạy `kiem-tat-ca.ps1` (**exit 0**), rồi trả lại nguyên vị trí (không commit, `git status --ignored` xác nhận đủ 3 tệp). Khớp bài học `ui-chain-clean-worktree-gate`.

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — DoD U2 đạt qua `kiem-tat-ca` exit 0; `pnpm build` cục bộ chỉ hỏng vì `D-335` (EPERM standalone trên Windows), đã chấp nhận chờ CI Linux.

Việc **của `U49-3`** (không làm ở đây):
- `ds`: dựng `Chart`/`RatioChart`/`Sparkline`/`ChartTable`, `PrintPreview`/`PrintTemplate` (+ story `Templates/Dashboard`, `Templates/BaoCao`); **không** dựng `Barcode`/`QrCode` (`D-376`).
- `fe`: chuyển `report/revenue`, `print/bill/[id]`, `inventory/bill/print`, `/login`, `/{business}`; tạo **7 wrapper còn lại** (`RevenueFilterForm`, `RevenueTable`, `RevenueExport`, `RevenueStats`, `DashboardStats`, `LoginForm`, `PrintToolbar`) và **2 `loading.tsx` còn lại** (`report/revenue`, `[business]`) — tổng WP-49 phải đúng 12 wrapper + 5 loading (BR-01).

Điểm cần `rev`/`a11y` soi ở `U49-4`:
- `OrderHistoryTimeline` đặt **trong** `components/order/OrderLinesTable.tsx` (không tạo tệp ngoài danh sách wrapper) — kiểm đặt tên/tách tệp nếu cần, không đổi hành vi.
- `product/item`: mã SP vẫn là **text** màu `--link-text` (bản gốc cũng là text; §3.5 chữ "link mã SP" là mô tả cũ) — **không** tạo link 404.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-383`** — `TẠM CHỐT (DEC, uỷ quyền D-327 ⑥ / hồ sơ §2.1 M2)`: BR-06 phần `aria-rowcount` cho `DataTable grouped` hoãn thành nợ A-16; giữ `D-380` (0 diff `DataTable/**`); `U49-4` không P1. Đã thêm dòng "Đang chờ" vào `docs/agents/hang-doi-xem-lai.md`.
- Không có câu `CHUYEN_NGUOI`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm build` EPERM Windows (`D-335`) | CI | Compile OK; cổng `kiem-tat-ca` bỏ qua đo bundle trên Windows, CI Linux đo fail-closed (`D-361`) |
| 2 | `U49-3` còn 7 wrapper + 2 `loading.tsx` + toàn bộ pattern Chart/Print | `U49-3` | BR-01 chỉ đạt đủ khi `U49-3` xong |
| 3 | `OrderHistoryTimeline` nằm chung tệp `OrderLinesTable.tsx` | `rev` `U49-4` | Giữ đúng danh sách tệp mới; cân nhắc tách khi review |
| 4 | §3.5 chữ "link mã SP" lệch bản gốc (text) | `ux` | Sửa câu chữ ở lượt rà tài liệu kế/PR đóng WP-49 |
| 5 | `aria-rowcount` cho `grouped` | WP `packages/ui` kế / `U51-4` | Theo `D-383`; `D-383` đã ghi hàng đợi |
| 6 | 1 WARN tương phản sáng `E5` (`--nh-white`/`--danger` = 3.76) | thiết kế | Nợ có sẵn, không do phiên này |
| 7 | `D-376`…`D-383` (8 dòng `TẠM CHỐT DEC`) chờ người duyệt trước release | người | Xem bảng Chờ người |
| 8 | DB/fixture chưa tất định (F-02/F-03) | `U42-4`/`U51-4` | Nợ có sẵn |

**Chờ người** (gom một lần; kế thừa `N166`):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-383` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** | Không đổi | Dán ở phiên kế |
| 5 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-49 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U49-2 → mở U49-3.**

- `U49-3` (vai `ds · fe`): `ds` dựng pattern còn thiếu (`Chart`/`RatioChart`/`Sparkline`/`ChartTable`, `PrintPreview`/`PrintTemplate`, story `Templates/Dashboard`, `Templates/BaoCao`; **không** `Barcode`/`QrCode` — `D-376`); `fe` chuyển `report/revenue`, 2 route in, `/login`, `/{business}`, tạo 7 wrapper + 2 `loading.tsx` còn lại.
- Đọc `docs/ui/09-chuyen-dot-2.md` §3.6–§3.10, BR-11…BR-21, `D-377`…`D-382`; giữ BR-03/04/05/22/23/24/29; 0 gói mới.
- Điều kiện vào: probe `-CheDo Code -WP WP-49` XANH; `docs/ui/09` đã `DOC-OK` (amend BR-06 theo `D-383`).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp49-chuyen-dot-2` — **5 commit** trong phiên: `69a4b17` (đơn hàng danh sách) · `c038441` (đơn hàng chi tiết) · `c2e1cea` (D-383) · `598c8b6` (sản phẩm danh sách) · `d4c87cb` (amend BR-06). Đỉnh: **`d4c87cb`**.
- **Đã push** `origin/feat/ui-wp49-chuyen-dot-2` (tới `d4c87cb`). **Không** push `tich-hop/ui`, **không** mở PR, **không** merge `main`.
- Commit đóng phiên (handover + registry + `07`/tiến độ) là **commit kế tiếp sau `d4c87cb`**.

---

**Hàng rào agent** (phiên `N167`): `fe` **5 lần gọi** liên tiếp cùng transcript (batch 1 chạm trần 60 turn ở 91 tool-use ⇒ resume vá `aria-disabled` + báo cáo; batch 2; batch 3) · `decider` **1 lần** · `ux` **1 lần**. Hook ghi **3 cảnh báo** "thiếu khối JSON cuối" (2 lần `fe` + 1 lần `decider` do chạm trần/format) — `chanDungKhiThieuJson=false` nên chỉ ghi nhật ký; các lần sau đã trả JSON. **0** chặn dừng, **0** ghi ngoài vùng.

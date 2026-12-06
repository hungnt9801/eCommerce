# Handover phiên N168 — `U49-3` (WP-49, chuỗi `ui-1`): U2 DỰNG XONG Chart/Print patterns + 5 màn Báo cáo · In · Đăng nhập · Trang chủ — `ds` 3 batch + `fe` 3 batch · cổng `kiem-tat-ca` 15/15

- **Hàng:** `U49-3` (loai `ui`, bước **U2 dựng**, vai `ds · fe`) · **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · **Phiên:** `N168`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U49-3` · `.claude/skills/ui-pipeline/SKILL.md` §2 · `docs/ui/09-chuyen-dot-2.md` §3.6–§3.10/§6/§7.2/§8 · handover `N167` · `D-376`…`D-383`.
- **Tiền đề:** `U49-2` xong ở `N167` (đỉnh `5646768`). Nhánh WP-49 tiếp tục trên đỉnh đó.

## 1. Đã xong

### 1.1 Chuẩn bị + baseline (đầu phiên)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · nhánh `feat/ui-wp49-chuyen-dot-2` |
| `docker compose ps` | — | `ecommerce-postgres` + `ecommerce-redis` **running** |
| lock `artifacts/agents/tu-dong/chay-tu-dong.lock` | — | có, `CHAY_TU_DONG_PHIEN=1` ⇒ đang là bộ chạy, hợp lệ |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-49` | 0 | **XANH** — WP-49 không có mã tài liệu (`07` ghi "Không có tài liệu feature") |
| `PH check` (đầu phiên) | 0 | `OK: bang khop registry` · `PH start` ⇒ `PHIEN=N168` |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (đều có sẵn trước phiên) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691 pass · 0 fail** |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — **451** tệp · **1 351** link · **2 847** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

### 1.2 `ds` — 3 batch pattern (mỗi batch commit + push ngay)
| Batch | Nội dung | Cổng (ORCH đo lại) | Commit |
|---|---|---|---|
| 1 | `packages/ui/src/patterns/Chart/`: `Chart` (bar xếp chồng/line) · `RatioChart` (donut/bar) · `Sparkline` · `ChartTable` (server, `formatValue` phía server → chuỗi cho `Table`) + `chart-types.ts` + `Chart.css` + story `Patterns/Chart` 5 export `Bar/Line/Ratio/Sparkline/Empty` + 4 tệp test (**23 ca**) | typecheck 0 · lint 0 · test **827/95 tệp** · build-storybook 0 | `c9b95b9` |
| 2 | `patterns/PrintPreview/` + `patterns/PrintTemplate/` (Header/Meta/Lines/Totals/Signatures/Note/Footer + khe `barcodeSlot?`/`qrSlot?`) + 2 tệp test (**14 ca**); **không** story `Patterns/Print` (BR-28 chỉ cho 13 ảnh story mới) | typecheck 0 · lint 0 · test **841/97** · build-storybook 0 | `a603ef2` |
| 3 | `stories/Templates/Dashboard.stories.tsx` + `BaoCao.stories.tsx` (`Default/Loading/Empty/Error`) + `src/templates/Dashboard.test.tsx` + `BaoCao.test.tsx` (**26 ca**: axe sáng/tối/compact, cấu trúc BR-21, empty ≠ error) | typecheck 0 · lint 0 · test **867/99** · build-storybook 0 · **8 story id** khớp §7.2 | `4bee87a` |

- **Đúng API §6.1–§6.6**: `labels` bắt buộc (`D-353`); `Chart.id` phân giải `id` → `data-testid` → `"chart"` (`D-382`); A-17 (`summary` + `<details>`/`ChartTable`/`alternativeTableId`); trục Y từ 0; tone token đúng BR-13; `Sparkline` không `tabIndex`; `RatioChart` >5 mục tự chuyển bar.
- **In không-JS**: 0 `"use client"`, 0 `useEffect`/`window` trong 3 thư mục pattern mới; `Barcode`/`QrCode` **không dựng** (`D-376`), khe mặc định rỗng.
- **0 gói mới**; 0 recharts/chart.js/echarts/d3/bwip/qrcode; `package.json`/`pnpm-lock.yaml` **0 diff**.

### 1.3 `fe` — 3 batch màn hình (mỗi batch commit + push ngay)
| Batch | Nội dung | Cổng (ORCH đo lại) | Commit |
|---|---|---|---|
| 1 | `report/revenue/page.tsx` (§3.6: `PageHeader` + `RevenueFilterForm` GET `tu,den,nguon,theoThang` + `RevenueStats` 4 `StatCard size="md"` + `Chart` bar 2 series `primary/secondary` + `alternativeTableId` + `RevenueTable`/`RevenueOrderTable` + `RevenueExport` + `Alert tone="info"` khi `daTongHop=false` + `ErrorState`) + `loading.tsx`; **`ExportCsvButton` → adapter `ExportButton`** (BR-12, giữ props/BOM `;`/CRLF) và **`StackedBarChart` → adapter async trên `Chart`** (giữ tên/props cũ cho dashboard) | admin: typecheck 0 · lint 0 error/5 warning cũ · test **86/86** · i18n **1 416 = 1 416** · `gen:api` **0 diff** | `4e9531e` |
| 2 | `print/bill/[id]` (§3.7: `PrintPreview width="receipt"` 380px, `Alert tone="danger"` cho "*** ĐÃ HUỶ ***" in được, `Lines` 4 cột, `Totals strong` "PHẢI TRẢ") + `inventory/bill/print` (§3.8: `width="a4"` + `break-after: page`, `Lines` 7 cột + 3 dòng tổng, `Signatures` 3 vai trò, `?ids=` ≤20, `data-testid="bill-print"` cả 2 nhánh) + **`components/print/PrintToolbar.tsx`** (client, `window.print()` + tự in sau 400 ms một lần) + 1 rule `@media print` cho `.ui-print-template__header` trong `globals.css` | typecheck 0 · lint 0/5 cũ · test **86/86** · i18n **1 472 = 1 472** · `gen:api` **0 diff** | `75f9814` |
| 3 | `/login` (§3.9: `Card` + `LoginForm` + `FormField`/`Input`/`Button` + `Alert role="alert"`, giữ server action `login`, 2 nhánh redirect, `data-testid="login-form"`) + `/{business}` (§3.10 + `D-381`: **2 fallback `apiGetSafe` → `null`**, `kpi===null || doanhThu7Ngay===null` ⇒ `ErrorState` + "Thử lại" **vô điều kiện**, empty `—` + "chưa tổng hợp" ≠ lỗi) + **`DashboardStats`** + `app/[business]/loading.tsx` | typecheck 0 · lint 0/5 cũ · test **86/86** · i18n **1 481 = 1 481** · `gen:api` **0 diff** | `5897e76` |

- **BR-01 đủ**: đúng **12 wrapper** + **5 `loading.tsx`**; `git diff --diff-filter=DR $BASE...HEAD -- apps/admin-web/app` = **0**; tệp mới ngoài danh sách = **0**; `product/inventory` + `report/inventory` = **0 px**.
- **BR-05**: page server không render trực tiếp `<StatCard|<DataTable|<ExportButton|<Pagination`; hàm nằm trong wrapper (`RevenueStats`/`DashboardStats`/`RevenueTable`/…).
- **BR-22/23**: i18n `vi = en`; 0 hex/rgb trong toàn bộ `.tsx` phạm vi; 0 chuỗi tiếng Việt ngoài comment ở 8 route.
- **Giữ hợp đồng**: 2 lời gọi `apiGet`/`apiGetSafe` mỗi màn; endpoint/tham số/`pageSize`/`csvFileName`/`?ids=`/`data-testid` giữ nguyên; `schema.d.ts` **0 diff**.

### 1.4 DoD U2 (ORCH tự chạy lại — không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui typecheck` / `lint` / `test` / `build-storybook` | 0 | test **867 ca / 99 tệp** (baseline trước phiên: 804) · storybook OK |
| `pnpm --filter @ecommerce/admin-web typecheck` / `lint` | 0 | 0 error · **5 warning có sẵn** (`PosTerminal`×3, `ReturnForm`, `e2e/08`) |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **86/86** — không giảm |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **1 481 = 1 481** · 6 namespace |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | 0 | **0 diff** (82/82 path) |
| `pnpm --filter @ecommerce/ui contrast` (qua cổng) | 0 | 14/14 sáng + 28/28 tối; WARN E2–E5 là nợ cũ |
| `pnpm build` (admin-web, chạy tay) | 1 | **EPERM symlink** ở "Collecting build traces" (standalone) — `D-335` Windows; compile + static generation **đã xong** |
| **`pwsh -File tools/kiem-tat-ca.ps1` trên worktree sạch `5897e76`** | **0** | **15/15 bước · 359,9 s** (build 69,2 s · unit 21,8 s · integration 33 s · mermaid 10,2 s · cổng tài liệu 1,1 s · FE typecheck+Vitest 27,3 s · lint 17 s · contrast 0,1 s · storybook 16 s · i18n 0,6 s · ngân sách bundle 0,6 s · `gen:api` 2,4 s · DB 25/25 10,9 s · test cổng 63/63 148,1 s) |
| `git diff --diff-filter=DR ... -- apps/admin-web/app` | — | **0** |
| Tệp mới (`apps/admin-web`) | — | **12 wrapper + 5 `loading.tsx`** — đúng BR-01 |
| `rg '#hex|rgba'` trên toàn bộ `.tsx` phạm vi | 1 | **0 match** (BR-23) |
| `"use client"` trong Chart/PrintPreview/PrintTemplate | — | **0** |
| `useEffect|window.` trong PrintPreview/PrintTemplate | — | **0** (BR-17) |
| `recharts|chart.js|echarts|bwip|qrcode` | — | **0** |
| `package.json`/`pnpm-lock.yaml`/`schema.d.ts` | — | **0 diff** |

> **Ghi chú đo cổng:** theo `D-339` (không di chuyển/sửa/xoá 3 launcher gitignored của người), cổng được đo trên **worktree sạch ngoài repo** `D:/Projects/Tools/eCommerce-n168` tại đúng `5897e76` (nhánh tạm `feat/ui-wp49-n168-check` để `Suy-Wp` đọc WP=49), có `pnpm install --frozen-lockfile` + `npm --prefix tools install` + `dotnet build` + `pnpm gen:api` một lần + `sed -i 's/\r$//' tools/ngan-sach-bundle-baseline.ps1`; sau khi xanh đã `git worktree remove --force` + `prune` + xoá nhánh tạm. Khớp bài học `ui-chain-clean-worktree-gate`.

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — DoD U2 đạt qua `kiem-tat-ca` exit 0; `pnpm build` cục bộ chỉ hỏng vì `D-335` (EPERM standalone trên Windows), đã chấp nhận chờ CI Linux.

Việc **của `U49-4`** (không làm ở đây):
- `qa`: viết testplan UI-49 (tạo ở `U49-4`) phủ 30 BR (nhất là BR-11…BR-21, BR-24, BR-28), so ảnh **10 ảnh route §7.1** + **13 baseline story §7.2**, E2E 8/8; test tải CSV 1 tệp (BOM `﻿` + `;`) — `fe` không thêm được vì vùng `apps/admin-web/test/**` thuộc `qa` và vitest admin dùng môi trường `node`.
- `a11y`: axe 2 theme cho story `Patterns/Chart` + 2 Templates + 2 route in; đo cặp màu `--warning-on-soft`/`--info-on-soft` (§3.13 còn 🔶).
- `rev`: D1–D8 + BR-12 (adapter), BR-16/17 (in), D-381 (sentinel), D-382 (id).

Điểm cần `qa`/`rev` soi:
- `inventory/bill/print` **bỏ** link "← Danh sách" + dòng summary cũ đúng §3.8 (toolbar thay bằng `PrintToolbar`) — ảnh `11-inventory-bill-print.png` **đổi theo §7.1 #8**, không phải hồi quy.
- `StackedBarChart` adapter dùng `getTranslations("common.chart")` và `toLocaleString("vi-VN")` cho `summary` — cần xác nhận với locale `en`.
- `PrintTemplate.Lines` render `.ui-print-template__table` (không mang `.nh-table`); rule `.nh-table tbody td { height:auto }` trong `globals.css` vì thế không áp lên bảng in mới — CSS của `PrintTemplate` tự đặt kiểu bảng.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

- **Không có `D-xx` mới.** Áp đúng `D-353`, `D-376` (không Barcode/QR), `D-377` (SVG thuần), `D-378` (CSS print), `D-379`, `D-380`, `D-381` (sentinel `null`), `D-382` (`Chart.id`), `D-383` (`grouped`/`aria-rowcount`).
- **Không có câu `CHUYEN_NGUOI`**, không cần gọi `decider`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm build` EPERM Windows (`D-335`) | CI | Compile + static generation OK; cổng `kiem-tat-ca` bỏ qua đo bundle trên Windows, CI Linux đo fail-closed (`D-361`) |
| 2 | Nhãn enum loại/chiều/kiểu/đối tượng/phương thức thanh toán ở bản in vẫn lấy map `lib/stock.ts`/`lib/pos.ts` (tiếng Việt cả ở `en`) | `qa`/`rev` `U49-4` | Bảng khoá `common.print.*` của đặc tả không có khoá cho chúng; là chuỗi có sẵn trước phiên. Nếu coi BR-22 áp cả `en` cho bản in ⇒ cần hàng vá i18n |
| 3 | `PrintTemplate.Lines` không mang `.nh-table` | `qa` `U49-4` | Ảnh in là căn cứ; nếu thiếu chiều cao dòng khi in thì vá `PrintTemplate` (ds) + rebaseline đúng #8/#9 |
| 4 | `StackedBarChart` summary hardcode `toLocaleString("vi-VN")` | `rev` `U49-4` | Ảnh hưởng phụ đề mô tả A-17 khi locale `en`; không đổi hình |
| 5 | Ảnh `11-inventory-bill-print.png` đổi do bỏ link/summary cũ | `qa` | Nằm trong §7.1 #8 ⇒ được rebaseline; 0 ảnh ngoài danh sách |
| 6 | `D-376`…`D-383` (8 dòng `TẠM CHỐT DEC`) chờ người duyệt trước release | người | Xem bảng Chờ người |
| 7 | DB/fixture chưa tất định (F-02/F-03) | `U42-4`/`U51-4` | Nợ có sẵn |
| 8 | `07` §13 thiếu dòng `N167` (phiên trước) | ORCH | Đã bổ sung dòng `N167` + `N168` trong phiên này |

**Chờ người** (gom một lần; kế thừa `N167`):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-383` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** | Không đổi | Dán ở phiên kế |
| 5 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-49 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U49-3 → mở U49-4.**

- `U49-4` (vai `qa · a11y · rev`): testplan đợt 2 phủ 30 BR; so ảnh **10 route §7.1** + **13 story §7.2**; E2E 8/8; axe 2 theme; review D1–D8.
- Đọc `docs/ui/09-chuyen-dot-2.md` §7, BR-01…BR-30, `D-376`…`D-383`; giữ ngưỡng/ca, không nới test.
- Điều kiện vào: probe `-CheDo Code -WP WP-49` XANH; `docs/ui/09` đã `DOC-OK`.

```text
Đọc `docs/nhanh/README.md`, `docs/nhanh/decisions.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-49
và handover gần nhất `docs/nhanh/handover-n168.md`. Chạy baseline 6 lệnh ở `docs/nhanh/08-session-protocol.md`
§4, ghi số, rồi làm **đúng U49-4** (phiên N169). Không mở rộng phạm vi. Kết thúc bằng đo lại + handover.
```

## 7. Trạng thái nhánh

- `feat/ui-wp49-chuyen-dot-2` — **6 commit** trong phiên: `c9b95b9` (chart patterns) · `a603ef2` (print patterns) · `4bee87a` (page templates) · `4e9531e` (report revenue) · `75f9814` (print screens) · `5897e76` (login + dashboard). Đỉnh: **`5897e76`**.
- **Đã push** `origin/feat/ui-wp49-chuyen-dot-2` (tới `5897e76`). **Không** push `tich-hop/ui`, **không** mở PR, **không** merge `main` (FF `tich-hop/ui` là việc của `U49-5`).
- Commit đóng phiên (handover + registry + `07` tiến độ) là **commit kế tiếp sau `5897e76`**.

---

**Hàng rào agent** (phiên `N168`): `ds` **3 lượt** (72 · 41 · 84 tool-use) · `fe` **3 lượt** (80 · 71 · 45 tool-use). Hook ghi **2 cảnh báo** "thiếu khối JSON cuối" (`fe` batch 1 + batch 3) — đều là **dương tính giả** (khối JSON nằm trong handback; `chanDungKhiThieuJson=false`). **0** chặn dừng, **0** ghi ngoài vùng (`ngoaiVung: []` mọi bản ghi), **0** sửa `e2e/**`/`test/**`/`schema.d.ts`.

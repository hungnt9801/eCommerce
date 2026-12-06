# Doc review — UI-49 «Chuyển màn đợt 2: Đơn hàng · Sản phẩm · Báo cáo · In · Đăng nhập · Trang chủ»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/09-chuyen-dot-2.md` (kèm `docs/ui/01-kien-truc-ui.md` §16, `D-382`) |
| Ngày · vòng | 02/12/2026 · vòng 2 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | vòng 1: toàn văn 1–1070; vòng 2: đọc lại các đoạn đã vá trong `09` (§1.1–§1.5, §2, BR-01…BR-27, §3.6–§3.13, §5.1, §6.1–§6.8, §8) + `01` §16 (1267–1404) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1 (3 LOI) — **không áp dụng** cho đặc tả `docs/ui/**`; `check-agent-artifact.ps1 -Kind docreview` → exit 0 |

## Đã kiểm (vòng 2 — chỉ phần đã vá)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đối chiếu lại các cặp từng mâu thuẫn: wrapper KPI ↔ BR-01/BR-05; loading 0/5/7; ChartTable client/server; Pagination server/client; `**` ↔ `<b>` | 0 phát hiện mới |
| D2 chéo tài liệu / code / D-xx | đọc `D-376`–`D-382` (decisions 398–404), `01` §16.2/§16.4/§16.6, đối chiếu code đã dẫn | 0 phát hiện mới |
| D3 cơ chế thực thi | kiểm 30 BR vẫn có lệnh/thao tác; BR-01 thêm `comm -23` cho tệp mới; BR-14 thêm ca `id`/`data-testid` | 0 phát hiện mới |
| D4 SQL / lệnh chạy được | tài liệu **không có** khối `sql`; 3 khối `bash` (BR-01/02/03) **chưa chạy** (hook vai chỉ cho đọc; `git`/`node` bị chặn); đã kiểm tay cú pháp + đường dẫn | 0 phát hiện D4 |
| D5 test / probe / tệp có thật | đối chiếu lại 6 `file:dòng` đã sửa (`OrderAppService.cs:56-109`, `lib/order.ts:50-157`, `03-nhap-kho.spec.ts:45`, baseline bundle, call site `dashboard:150`/`revenue:226`, payload `OrderActions.tsx:235-242`) | 0 phát hiện mới |
| D6 nhãn tin cậy | 2 cặp `--warning-on-soft`/`--info-on-soft` đã hạ ✓ → 🔶 "chưa đo"; A4 ghi "chưa đo trên máy in thật" | 0 phát hiện mới |
| D7 14 quy tắc + Đối chiếu Nhanh | BR kiểm được, NFR/ngưỡng, mục §2 "Đối chiếu Nhanh" vẫn đầy đủ | 0 phát hiện mới |

### Bằng chứng đồ thị (vòng 1, còn hiệu lực)

- `graph: codegraph_explore "StatCard StatCardProps labels sparklineAlt"` → `StatCard.tsx:1 "use client"`, `labels.sparklineAlt: (days) => string` (`:38-43`) — đã vá bằng wrapper `RevenueStats` (§1.2 dòng 97, BR-05 dòng 202–203, `01` §16.4 dòng 1351).
- `graph: codegraph_explore "StackedBarChart ExportCsvButton OrderStatusBadge OrderActions PrintButton …"` → `StackedBarChart.tsx:8-9`, `OrderStatusBadge.tsx:3-9`, `OrderActions.tsx:235-242` — các dẫn chứng trong `09` khớp.
- `Read`/`awk` vòng 2: `Pagination.tsx:162-172` (chỉ `onClick`) — `09` đã buộc Pagination nằm trong `OrderListTable`/`ProductListTable` (§1.2 dòng 111–112, §3.2/§3.5); `OrderAppService.cs:56-109` đủ 14 tab; `lib/order.ts:138-155` nằm trong `:50-157`.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| — | — | — | Không còn phát hiện mở sau vòng 2 | — |

## Vòng trước

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng (RevenueStats trong §1.2, BR-05, §3.6, §6.8, `01` §16.4) | P1 |
| 2 | đã đóng (§1.5 + header + §8 dẫn `D-376`–`D-382`) | P2 |
| 3 | đã đóng (dashboard `null` sentinel vô điều kiện: §3.10, §3.12, BR-24) | P2 |
| 4 | đã đóng (`Chart.id?` + `D-382`/`UI-49-AQ1`: §6.1, BR-14) | P2 |
| 5 | đã đóng (`common.chart.imgAlt`) | P2 |
| 6 | đã đóng (`ChartTable` là server, gọi `formatValue` phía server: §6, §6.4) | P2 |
| 7 | đã đóng (phiếu kho `a4`, ghi "chưa đo trên máy in thật") | P2 |
| 8 | đã đóng (đúng 5 `loading.tsx`; §3.12 trang in = "—") | P2 |
| 9 | đã đóng (giá trị i18n dùng `<b>`, không còn `**`) | P2 |
| 10 | đã đóng (BR-02 cho phép `src/showcase/`/`stories/`) | P2 |
| 11 | đã đóng (Pagination trong `OrderListTable`/`ProductListTable`) | P2 |
| 12 | đã đóng (BR-01 thêm lệnh `comm -23` cho tệp mới) | P3 |
| 13 | đã đóng (thêm `packages/ui/package.json`) | P3 |
| 14 | đã đóng (§2 dẫn hex ở call site, bỏ `StackedBarChart:20-26`) | P3 |
| 15 | đã đóng (BR-23 dẫn §3.13) | P3 |
| 16 | đã đóng (`lib/order.ts:50-157`) | P3 |
| 17 | đã đóng (`OrderAppService.cs:56-109`) | P3 |
| 18 | đã đóng (`03-nhap-kho.spec.ts:45`) | P3 |
| 19 | đã đóng (`NganSachByte = 267264` B = 261 KiB) | P3 |
| 20 | đã đóng (hạ ✓ → 🔶 "chưa đo") | P3 |
| 21 | đã đóng (`Barcode`/`QrCode` không dựng ở `U49-3`) | P3 |
| 22 | đã đóng (redirect tách 2 nhánh `missing`/`invalid`) | P3 |
| 23 | đã đóng (payload theo từng call site, có `cancelledBy`/`businessReason`) | P3 |

## Không kiểm được

- **D4 (SQL/lệnh):** không có khối `sql`; 3 khối `bash` (BR-01, BR-02, BR-03) **chưa chạy** — shell của vai `docrev` bị `guard-shell.mjs` giới hạn đọc, `git`/`node` không được phép. Đã kiểm tay cú pháp, `BASE=origin/tich-hop/ui` tồn tại, các script/npm script được dẫn đều có.
- **axe / Playwright / Storybook / bundle:** chưa chạy — đây là bước thiết kế (0 tệp code đổi); thuộc `U49-4`.
- **`check-feature-doc.ps1 -WP14`:** exit 1 với 3 LOI theo khuôn 16 mục của `docs/features/**`; **không áp dụng** cho đặc tả `docs/ui/**` (khung `ui-pipeline` §4 là §1–§7; DoD U1 chỉ gọi `check-agent-artifact`). Mục "Đối chiếu Nhanh" có thật ở §2.

## Kết luận

- 0 P1, 0 P2, 0 P3 ⇒ **DOC-OK**. 23/23 phát hiện vòng 1 đã đóng; không có mâu thuẫn mới trong các đoạn vá.
- Chuyển `ux`/ORCH: đặc tả sẵn sàng cho `U49-3` (`ds`) và `U49-2` (`fe`); các cổng đo (axe/Playwright/bundle) thực thi ở `U49-4`.

# Handover phiên N166 — `U49-1` (WP-49, chuỗi `ui-1`): U1 THIẾT KẾ XONG — `docs/ui/09-chuyen-dot-2.md` (1 125 dòng · 30 BR) + `01` §16 · DOCREV 2 vòng `DOC-OK` · `D-376`…`D-382`

- **Hàng:** `U49-1` (loai `ui`, bước **U1 thiết kế**, vai `ux · arch · docrev · decider`) · **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · **Phiên:** `N166`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U49-1` · `.claude/skills/ui-pipeline/SKILL.md` §1 · khuôn `docs/ui/08-chuyen-dot-1.md` · `docs/ui/00b-danh-muc-thanh-phan.md` · `D-327` · handover `N165`.
- **Tiền đề:** `U48-5` xong ở `N165`. `origin/tich-hop/ui` = `e5c2195`; **commit đóng phiên N165 `7d88971` (registry đánh dấu U48-5 `xong`) chưa được FF vào `tich-hop/ui`** ⇒ nhánh WP-49 cắt từ `7d88971` (chứa đủ WP-48 + commit đóng) thay vì `e5c2195`; khi `U49-5` FF, commit này đi cùng. Không push `tich-hop/ui` ở phiên này (ngoài hàng `dong-wp`).

## 1. Đã xong

### 1.1 Chuẩn bị + baseline
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · tạo `feat/ui-wp49-chuyen-dot-2` từ `7d88971` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up (healthy)** |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-49` | 0 | **XANH** — WP-49 không có mã tài liệu (`07` ghi "Không có tài liệu feature") |
| `PH check` (đầu phiên) | 0 | `OK: bang khop registry` |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — **446** tệp · **1 325** link · **2 798** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

Build/test .NET **bỏ qua có lý do**: U1 là bước thiết kế, **0 tệp code** đổi (DoD `ui-pipeline` §1).

### 1.2 `ux` — đặc tả `docs/ui/09-chuyen-dot-2.md` (1 125 dòng · 30 BR · 6 câu mở)
- Phạm vi đợt 2: **Đơn hàng** (`order/manage`, `order/manage/[id]`, `OrderActions`, `OrderStatusBadge`), **Sản phẩm** (`product/item`), **Báo cáo** (`report/revenue`, `ExportCsvButton`), **In** (`print/bill/[id]`, `inventory/bill/print`), **Đăng nhập** (`/login`), **Trang chủ** (`/{business}`).
- Primitive/pattern mới trong `packages/ui` (đặc tả cho `U49-3`): `Chart` (bar/line), `RatioChart` (donut/thanh tỉ lệ), `Sparkline`, `ChartTable` (bảng thay thế a11y A-17), `PrintPreview`, `PrintTemplate`; `Barcode`/`QrCode` **không dựng** (chỉ khe `barcodeSlot`/`qrSlot`).
- In: CSS `@media print` + 2 route in sẵn có + `window.print()` chỉ ở `PrintButton`; in **không phụ thuộc JS**.
- Wrapper client đợt 2: `DashboardStats`, `RevenueStats` (4 KPI), `OrderListTable`, `OrderDetailTable`, `ProductListTable`, ... + **đúng 5 `loading.tsx`** (§1.2/BR-01).
- Story mẫu trang: `Templates/Dashboard`, `Templates/BaoCao`; §7: **10 ảnh route** dự kiến đổi + **13 ảnh story mới**.
- Inbox: [`docs/inbox/UI-49-ngoai-pham-vi.md`](../inbox/UI-49-ngoai-pham-vi.md) — 6 mục (QR cần dữ liệu ngân hàng, in tem mã vạch, `07` cần cập nhật, dọn adapter `WP-51`, `00b` §1.2).

### 1.3 `decider` — 7 dòng `D-376`…`D-382` (TẠM CHỐT DEC)
`D-376` 0 gói mã vạch/QR · `D-377` Chart SVG thuần server-render + A-17 · `D-378` in CSS `@media print` không JS · `D-379` login/home chỉ lớp trình bày · `D-380` chỉ additive `packages/ui` · `D-381` dashboard `null` sentinel ⇒ `ErrorState` · `D-382` `Chart.id?` cho `aria-describedby`.

### 1.4 `arch` + `docrev` 2 vòng
- `arch` thêm **§16** (142 dòng, thuần thêm) vào `docs/ui/01-kien-truc-ui.md`: ranh giới gói, hợp đồng Chart/A-17, luồng in không JS, ánh xạ 8 màn → pattern, phụ thuộc/đường lùi, rủi ro R31–R37.
- `docrev` **vòng 1**: `DOC-CHANGES` · **P1=1 · P2=10 · P3=12** (`docs/reviews/UI-49-docreview.md`). P1: `StatCard` là client + `labels.sparklineAlt` là hàm nhưng thiếu wrapper KPI cho `report/revenue`.
- `ux` vá **23/23** mục (thêm `RevenueStats`, đồng bộ `D-376`…`D-382`, dashboard `null`, `Chart.id?`, `common.chart.imgAlt`, `ChartTable` server, khổ in `a4`, 5 `loading.tsx`, `<b>` thay `**`, ...).
- `docrev` **vòng 2**: **`DOC-OK` · P1=0 · P2=0 · P3=0** (23/23 đã đóng, không mâu thuẫn mới).

### 1.5 DoD U1 (ORCH tự chạy)
| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-49-docreview.md` | 0 | **DAT** — `verdict=DOC-OK · P1=0 · P2=0` |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | **DAT** — **134** dòng `D-xx` |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — **450** tệp · **1 351** link · **2 837** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `git status --porcelain` | — | **0 tệp code** (chỉ `docs/**`, `agents/state/**`) |

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — DoD U1 đạt: docreview `DOC-OK` (vòng 2) · decision DAT · link PASS · **0 tệp code**. `docrev` đúng **2 vòng** (trần), vòng 2 sạch.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-376`…`D-382`** — 7 dòng `TẠM CHỐT (DEC, uỷ quyền D-327 ⑥ / hồ sơ §2.1 M2)`; UI ngoài danh sách đỏ; không đảo dòng `ĐÃ CHỐT` nào. Đã thêm 7 dòng "Đang chờ" vào `docs/agents/hang-doi-xem-lai.md`.
- Không có câu `CHUYEN_NGUOI`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `7d88971` (đóng N165) chưa FF vào `tich-hop/ui` | `U49-5`/ORCH | Nhánh WP-49 đã cắt từ `7d88971`; FF ở `U49-5` sẽ mang theo |
| 2 | Inbox #4 còn câu điều kiện Q6=(a) | `ux` | Q6 đã chốt (b) bởi `D-381`; dòng inbox là ghi chú lịch sử, rà lại khi đóng WP-49 |
| 3 | `07-shell-thi-diem.md` §7.1/§7.2 nói login/in 0 ảnh; `UI-49` thay 2 bề mặt | `ux` | Cập nhật `07` ở lượt rà soát tài liệu kế/PR đóng WP-49 |
| 4 | `00b` §1.2 còn câu `TreeView` thay `TreeBuilder` | `ux` | Nợ đợt 1 (`D-371` Q2), ngoài UI-49 |
| 5 | DB/fixture chưa tất định (F-02/F-03) | `U42-4`/`U51-4` | Nợ có sẵn |
| 6 | 7 `TẠM CHỐT DEC` mới chờ người duyệt trước release | người | `D-376`…`D-382` |

**Chờ người** (gom một lần; kế thừa `N165`):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-382` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** | Không đổi | Dán ở phiên kế |
| 5 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-49 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U49-1 → mở U49-2.**

- `U49-2` (vai `fe`): chuyển **Đơn hàng** (`order/manage`, `order/manage/[id]`, `OrderActions`, `OrderStatusBadge`) + **Sản phẩm** (`product/item`) theo `docs/ui/09-chuyen-dot-2.md` §3.2–§3.5 + §8; đọc `D-376`…`D-382`.
- Điều kiện vào: probe `-CheDo Code -WP WP-49` XANH (vẫn XANH); `docs/ui/09` đã `DOC-OK`.
- Giữ `data-testid`/URL/tham số/lời gọi API; 0 gói; wrapper client + 5 `loading.tsx` đúng §1.2; kết thúc bằng cổng G3/G4 và handover.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp49-chuyen-dot-2` (cắt từ `7d88971` = đỉnh nhánh WP-48; `origin/tich-hop/ui` ở `e5c2195`).
- Commit đóng phiên (handover + registry + `07` §13 + `09` + `01` §16 + docreview + decisions + inbox): **commit kế tiếp sau `7d88971`**.
- **Đã push** `origin/feat/ui-wp49-chuyen-dot-2` (sau commit). **Không** push `tich-hop/ui`, **không** mở PR, **không** merge `main`.

---

**Hàng rào agent** (phiên `N166`): `ux` **3 lần gọi** (viết 09 → trả JSON → vá 23 mục), 1 lần chạm trần 40 turn khi viết (artifact đã đủ); `decider` **2 lần** (6 câu → 1 câu, mỗi lần 1 lần chạm trần 40 turn trước khi trả JSON); `arch` **2 lần** (thêm §16 → đồng bộ `D-382`); `docrev` **2 lần** (vòng 1 chạm trần 60 turn trước khi ghi → ghi DOC-CHANGES; vòng 2 DOC-OK). 0 chặn dừng, 0 ghi ngoài vùng (hook chỉ cảnh báo "thiếu khối JSON cuối" ở các lần chạm trần — đã khắc phục bằng lần gọi tiếp).

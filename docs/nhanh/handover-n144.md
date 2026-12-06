# Handover phiên N144 — `U45-1` (WP-45, chuỗi `ui-1`): U1 thiết kế XONG — đặc tả bảng/lọc + mẫu trang, kiến trúc §13, docreview DOC-OK, `D-359`

- **Hàng:** `U45-1` (loai `ui`, bước **U1 thiết kế**, vai `ux · arch · docrev · decider`) · **Nhánh:** `feat/ui-wp45-bang-loc` (cắt từ `origin/tich-hop/ui` = `befcc92`) · **Phiên:** `N144`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U45-1` (WP-45) · `docs/ui/00b-danh-muc-thanh-phan.md` (§1.2 mã A-16/A-04/A-05/P-12/P-11/P-08, §1.3 mẫu trang) · `D-327` (chuỗi `ui-1`) · `D-329` (bản ghim).
- **Tiền đề:** `U44-v4` (`N143`) đã `xong`, FF vào `tich-hop/ui`; probe Code WP-45 **XANH** (07 ghi "Không có tài liệu feature").

## 1. Đã xong

### 1.1 Baseline mở phiên (N144, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` | 0 | XANH — "WP-45 không có mã tài liệu" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 397 tệp · 1190 link · 2440 đường dẫn backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `PH check` (`phien.ps1 -Chuoi ui-1 check`) | 0 | OK — bảng khớp registry |
| `git status --short` · `docker compose ps` | — | sạch · postgres+redis đang chạy (healthy) |

> Build/test **bỏ qua có lý do**: bước **U1 thiết kế** chỉ đổi tài liệu (0 `.cs`, 0 code); build/test đã xanh cuối `N143`.

### 1.2 `ux` — đặc tả `docs/ui/05-bang-loc.md` (MỚI, 1084 dòng, 8 mục, **34 BR**)
- Phủ **14 pattern + 2 mẫu trang** đúng `hang.noiDung`: `DataTable` (sort/`aria-sort`, chọn dòng, ẩn-hiện + nhớ cột, cột cố định, dòng tổng, mật độ, virtual ≥ 200, 3 trạng thái), `Pagination` kiểu Nhanh 20/50/100, `FilterBar` (ô pill/select/khoảng ngày/Lọc/Lưu bộ lọc), `PageHeader` + `PageTabs` có badge, `BulkActionBar`, `ColumnChooser`; **bổ sung `00b`**: `DataTable grouped` (A-16), `EditableGrid/LineItems` (nhãn A-04/A-05, Enter/Tab), `DetailLayout` (P-12), `StatCard` (P-11), `ExportButton` (P-08, CSV BOM `;`), `Timeline/ActivityLog`, `TreeView/TreeSelect`; + 2 mẫu `Templates/CRUD/DanhSach` và `Templates/ChiTiet`.
- Khung 7+1 mục `ui-pipeline` §4: §1 BR (`BR-01…BR-34`) · §2 đối chiếu Nhanh (số đo `01` §2) · §3 giải phẫu + ma trận trạng thái + tương phản sáng/tối/compact · §4 hành vi (bàn phím/chuột/màn hẹp/quyền/a11y vai trò bảng/URL) · §5 nội dung i18n/định dạng · §6 API + ví dụ + "cái KHÔNG hỗ trợ" · §7 danh sách ảnh dự kiến đổi (**0 ảnh route**; ~19 nhóm story mới) · §8 câu hỏi mở (Q1–Q9).

### 1.3 `arch` — `docs/ui/01-kien-truc-ui.md` **§13** (thêm 233→237 dòng)
- §13.1 một nguồn state URL 4 tầng (app giữ `searchParams`, pattern controlled) · §13.2 `TableState` thuộc app + R1–R8 · §13.3 nhớ cột + adapter `UiStorage` + hệ quả SSR/hydration · §13.4 bộ lọc đã lưu · §13.5 ảo hoá **nạp động** `import()` giữ ngân sách 200 KB · §13.6 ranh giới gói · §13.7 phụ thuộc/đường lùi · §13.8 rủi ro · §13.9 lệch phát hiện. Sửa nhỏ §3.2, §5.2, §10.2, §12 (`UI-45-AQ1…AQ3`).

### 1.4 `docrev` — `docs/reviews/UI-45-docreview.md` (MỚI, 44 dòng)
- **VERDICT: DOC-OK** · P1=0 · P2=2 · P3=5. Đã xác nhận khớp `D-329` (react-table 9.3.1 / react-virtual 3.14.28 / nuqs 2.10.3 chờ `D-xx`), `D-352/353/354/356/357`, 36 primitive, mọi `file:dòng` được nhắc có thật; số BR=34 đúng.
- **Vá sau review:** `ux` sửa **P2#1** (oracle BR-01 đếm 13 folder + 14 export thay vì đếm tệp story) + P3#3/4/5/6; `arch` sửa **P2#2** (đánh dấu §13.9 #1–#5 **Đã đóng**, giữ #6 WP-47) + P3#7 (cite `§6.4.5`→`§6.4`).

### 1.5 `decider` — `D-359` (TẠM CHỐT, M2, uỷ quyền `D-327` ⑥)
- Chốt **12 câu** (Q1–Q9 + AQ1–AQ3): nhớ cột/bộ lọc qua `UiStorage` adapter (`localStorage` mặc định, SSR không đọc); ngưỡng ảo hoá **200**; `PageTabs` = `<nav>`+`aria-current` (không Radix `role=tab`); cỡ trang **20/50/100 mặc định 20**; `EditableGrid` bảng native + input (không `role=grid`); xuất **CSV BOM `;`** v1; "chọn tất cả kết quả" **tắt mặc định**; `parseTableState` ở **app** (WP-47); **ghim xác nhận `D-329`** — react-table/react-virtual cài `U45-2`, **nuqs** ghim ngay nhưng cài `WP-47` (tránh gói không bên gọi). Dòng hàng đợi thêm vào `docs/agents/hang-doi-xem-lai.md`.

### 1.6 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-45-docreview.md` | 0 | **DAT** — verdict=DOC-OK · P1=0 · P2=2 |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | **DAT** — 127 dòng; `-Id D-359` **DAT** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1205 link · 2445 backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| Tệp code đổi (`.cs/.ts/.tsx/.js`) | — | **0** (chỉ `docs/**` + `agents/state/**`) |

## 2. Chưa xong / cắt giữa

**Không có** — `U45-1` hoàn thành ở điểm xanh (U1 đủ 4 vai). Việc còn lại của WP-45 thuộc các hàng sau: `U45-2` (dựng pattern + story 20/1000 dòng + test + axe, vai `ds`), `U45-2b` (phần bổ sung), `U45-3` (qa·a11y·rev), `U45-4` (F6+G6, FF `tich-hop/ui`).

## 3. Migration đã áp

**Không có** (0 `.cs`, 0 migration, 0 schema). Không chạm DB.

## 4. Quyết định mới

- **`D-359`** — `TẠM CHỐT (DEC, uỷ quyền D-327 ⑥, N144)`: 12 câu mở của U45-1 (9 Q của `05` §8 + 3 AQ của `01` §12); xác nhận bản ghim `D-329` không đổi (`@tanstack/react-table 9.3.1` ~12–18 KB gzip · `@tanstack/react-virtual 3.14.28` ~4–6 KB gzip · `nuqs 2.10.3`); cài react-table/react-virtual ở `U45-2`, `nuqs` ở `WP-47`; `reviewBefore = U45-2`.
- Không có quyết định nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | **Cỡ hàng `U45-2` lớn (14 pattern + story/test/axe một lượt)** | `ds`/ORCH | Bài học chuỗi `ui-1`: `ds` chạm trần turn khi dựng 7–8 primitive/lượt ⇒ cân nhắc tách **batch ≤ 5 pattern**/lượt hoặc mở hàng `…b`; `00b` §2 đã cho phép tách khi PR > ~600 dòng |
| 2 | `nuqs` ghim nhưng **chưa cài** (chờ `WP-47`) | `fe`/ORCH | Đúng `D-359`/`D-329` "tránh gói không bên gọi"; khi `WP-47` chuyển màn thì cài |
| 3 | docreview P3 còn mở (không chặn): line-24 mở đầu dùng gloss "`state` + `onStateChange`" (BR-33 chuẩn đã là prop lẻ) | `ux` (khi chạm 05) | P3 nền; không ảnh hưởng `U45-2` |
| 4 | `D-334` checker testplan regex (`^##\s+1\.`) | người/ops | Nền, chưa sửa — U45-3 sẽ phải kiểm BR tay |
| 5 | `D-335` `pnpm build` EPERM `.next/standalone` (Windows) | người/CI | Nền; CI Linux xanh |
| 6 | Nợ cũ A-13/A-14/A-09 (từ `N143` §5) | ds/ux/rev | Chưa chạm trong phiên này |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) — agent **không** merge `main` | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Đang chờ; registry `nhanhGoc` vẫn `tich-hop/ui` | PR do người mở/merge; sau đó đổi `agents/state/phien-ui-1.json` `nhanhGoc` = `main` |
| 2 | `D-334` sửa regex checker testplan | **Sửa checker** (một regex) | Đã ghi nợ | Phiên `ops`/người sửa `tools/agents/check-agent-artifact.ps1` |
| 3 | A-14 — gạch chân Link inline (P3) | **Gạch chân thường trực** | Primitive giữ BR-40 | `ux` cập nhật `04` BR-40 + `decider` `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U45-1 (WP-45) → mở U45-2 (WP-45).**

- Hàng kế `U45-2`: `ds` dựng các pattern dữ liệu trong `packages/ui` + story dữ liệu giả 20 / 1000 dòng + test + axe (đặc tả `docs/ui/05-bang-loc.md`, kiến trúc `01` §13, quyết định `D-359`). Cài `@tanstack/react-table 9.3.1` + `@tanstack/react-virtual 3.14.28` (ghim `D-329`); **không** cài `nuqs` (để `WP-47`). **Cân nhắc tách batch ≤ 5 pattern/lượt** (§5 nợ #1).
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` XANH (đã XANH ở N144) — probe lại trước khi code.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp45-bang-loc` cắt từ `origin/tich-hop/ui` (`befcc92`); commit đóng phiên `N144` (đặc tả `05-bang-loc.md` mới + `01` §13 + `docs/reviews/UI-45-docreview.md` + `D-359` + hàng đợi + handover + `07` §13 + registry) trên nền `befcc92`; nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp45-bang-loc` sau commit. **Không** FF lên `tich-hop/ui` ở hàng `U45-1` (`loai=ui`, không phải `dong-wp`); FF chỉ ở `U45-4` (G6 xanh). **Không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main` (người).

---

**Hàng rào agent** (phiên `N144`): `ux` **2 lượt** (lượt 1 chạm trần **40 turn** giữa chừng — tệp `05` đã ghi đủ 1084 dòng, gửi `SendMessage` hoàn tất + vá 5 lệch arch; lượt 2 vá P2/P3 docrev) · `arch` **2 lượt** (lượt 1 chạm trần **30 turn** — §13 đã ghi xong 864 dòng, `SendMessage` vá P2#2/P3#7) · `docrev` 1 lượt (hook báo "thiếu khối JSON cuối" — **dương tính giả** như N142/N143; JSON có trong handback) · `decider` 1 lượt. `git status` cuối: đúng vùng ghi (`ux` → `docs/ui/05-bang-loc.md`; `arch` → `docs/ui/01-kien-truc-ui.md`; `docrev` → `docs/reviews/UI-45-docreview.md`; `decider` → `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`; ORCH → `docs/nhanh/**`, `agents/state/**`); **0 tệp code**, 0 `.cs`, 0 migration, 0 `pnpm-lock.yaml`.

# Handover N133 — chuỗi `ui-1` · `U44-1` (WP-44 U1 thiết kế) — **XONG: đặc tả 24 primitive + DOCREV `DOC-OK` (P1=0, P2=0) + 7 `D-xx` (D-348…D-354)**

- **Ngày:** 29/11/2026 · **WP:** WP-44 · **Hàng:** `U44-1` (`loai = ui`, bước `U1 thiết kế`, vai `ux · docrev · decider`) · **Phiên:** N133
- **Nhánh WP:** `feat/ui-wp44-primitive` (cắt từ đỉnh `origin/tich-hop/ui` = `98ae6cc`) · **Nhánh tích hợp:** `tich-hop/ui` (chưa push — hàng `U44-1` không phải `dong-wp`)
- **Trạng thái hàng:** ✅ **XONG** — `docs/ui/04-primitive.md` 766 dòng/24 BR; `docs/reviews/UI-44-docreview.md` **DOC-OK**; `decisions.md` +**D-348…D-354**; **0 tệp code đổi**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N133)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; nhánh mới `feat/ui-wp44-primitive` cắt từ `origin/tich-hop/ui` (`98ae6cc`) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` — healthy (5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | **0** | **XANH** — "WP-44 khong co ma tai lieu" (`07` ghi WP-41…51 không có tài liệu feature) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1103** link · **2285** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U44-1` | 0 | **`PHIEN=N133`** |

### 1.2 Sản phẩm U1

| Vai | Sản phẩm | Kết quả |
|---|---|---|
| `ux` | `docs/ui/04-primitive.md` (**MỚI**, 766 dòng) | Đúng khung 7 mục + §8 câu hỏi mở: **24 primitive**, chia `U44-2` = 15 (Button…Tabs) / `U44-3` = 9 (Tooltip…DatePicker); **24 BR** kiểm được; §2 số đo Nhanh có nguồn; §3 giải phẫu + bảng tương phản sáng/tối trích `02`; §6 props từng primitive; §7 **0 route** đổi ảnh, chỉ 24 story mới × 3 trạng thái |
| `docrev` | `docs/reviews/UI-44-docreview.md` (**MỚI**, 61 dòng) | Vòng 1 **DOC-CHANGES** (3 P1 + 3 P2 + 6 P3) → `ux` sửa → vòng 2 **DOC-OK** (**P1=0, P2=0**, 5 P3 không chặn) |
| `decider` | `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md` | **7 dòng `D-348…D-354`** (TẠM CHỐT DEC, M2) — xem §4 |

**3 P1 vòng 1 đã đóng:** ① viền lỗi dùng `--danger` vs BR-03 cấm alias (chốt lại danh sách cấm, `D-348`); ② Toast viền theo token trạng thái (đổi sang dải nhấn trang trí + icon `-soft`/`-on-soft`); ③ Tooltip `--surface-topbar` + `--text-inverse` tối ≈1.05:1 (đổi sang `--topbar-text` = 15.19 tối).
**3 P2 đã đóng:** ④ BR-13 compact không đo được trong jsdom (viết lại 3 tầng kiểm); ⑤ Tabs 36px trái `D-329` (chốt 38/34, `D-354`); ⑥ BR-23 `grep` quét `node_modules` (thêm `--exclude-dir=…`).

### 1.3 DoD hàng — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-44-docreview.md` | **0** | **DAT** — `verdict=DOC-OK · P1=0 · P2=0` |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | **0** | **DAT** — 127 dòng kiểm |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (sau tài liệu mới) | 0 | PASS — **1124** link · **2301** backtick · 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` (sau tài liệu mới) | 0 | **214** khối · 0 lỗi |
| `git diff --stat -- '*.cs' '*.ts' '*.tsx' '*.css'` | 0 | **0 tệp code** (chỉ `agents/state/phien-ui-1.json` = registry) |
| `grep -cE '^\s*[-*] \*\*BR-[0-9]+' docs/ui/04-primitive.md` | 0 | **24** BR |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U44-1`.**
- **Chuyển sang hàng sau (không phải việc dở):** `U44-2` (`ds` dựng nhóm nhập liệu + hiển thị: Button…Spinner, Tabs — story sáng/tối/compact + test + axe). Sau đó `U44-3` (nhóm lớp phủ), `U44-4` (qa/a11y/rev), `U44-5` (F6/G6 + FF `tich-hop/ui`), `U44-n` (người xem Storybook).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới (DEC, M2 — UI ngoài danh sách đỏ)

| Mã | Nội dung chốt |
|---|---|
| **D-348** | `--success`/`--warning`/`--danger`/`--info`/`--secondary` là **token ngữ nghĩa công khai** (theo `02` §6) cho chữ/viền/icon; danh sách cấm chỉ còn 11 alias mỏng (`--primary*`, `--success-hover/-active`, `--bg-*`, `--sidebar-*`, `--topbar-bg`). Viền lỗi `--danger` (3.76 sáng / 5.29 tối); chữ lỗi `--action-danger` (6.47). |
| **D-349** | Cài **4 gói runtime** đã ghim ở `D-329`: `radix-ui 1.8.1` (U44-2) · `cmdk 1.1.1` · `sonner 2.0.8` · `react-day-picker 10.0.2` (U44-3). **Không** dùng `shadcn` CLI; **không** khai `date-fns` thủ công (RDP kéo transitive `date-fns ^4.1.0` + `@date-fns/tz ^1.4.1`). Locale lịch kiểm ở `U44-3`. |
| **D-350** | Primitive viết **CSS thuần + `cva` + `var(--token)`**, **không** thêm Tailwind cho `packages/ui`/Storybook (bảo đảm sáng == Storybook == app). |
| **D-351** | Nợ AA E1 nút chính sáng: **giữ `#059669`** + khai ngoại lệ BR-11 ở WP-44; **người** quyết biến thể AA (`#047857` hoặc chữ `#0F172A`) tại `U44-n`. |
| **D-352** | Badge đếm tab dùng `--badge-count-bg-aa` + `--badge-count-fg` (4.90 sáng / 9.90 tối). |
| **D-353** | Hợp đồng nhãn: primitive nhận **object `labels`** + prop rời; **0** import `next-intl`, **0** chuỗi Việt hardcode. |
| **D-354** | Cao `Tabs` = `calc(var(--control-h) + 2px)` = **38** comfortable / 34 compact; **không** thêm token T0. |

Ngoài ra `UI-44-Q7` (chữ phụ `--text-muted-strong` trên nền app) chốt bằng **tiền lệ BR-10**, không tạo `D-xx` mới.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **5 P3** còn lại của đặc tả (docreview vòng 2, không chặn): ① thứ tự tông↔tỉ lệ ở §3.5 lệch `02` (đều ≥ 4.5, không đổi hành vi); ② BR-13(i) "provider mật độ" không tồn tại (thực tế là decorator `withDensityAndLocale`); ③ §3.1 thiếu "Tailwind sau này cần `D-xx` mới"; ④ whitelist §3.1 còn `--badge-count-bg` (không `-aa`) trái `D-352`; ⑤ §5.1 "aria-label là prop rời" mâu thuẫn `DatePicker.labels.ariaLabel` | 🟡 | `ds`/`ux` (`U44-2`, sửa khi dựng) |
| 2 | `02-token.md` §3.3 ("legacy alias") vs §6 (công khai) mâu thuẫn cách đọc — `D-348` đã chốt theo §6; nên thêm **1 dòng chú thích** ở §3.3 để `ds`/`a11y`/`qa` khỏi lệch | 🟡 | `ux` (`U44-2`) |
| 3 | `react-day-picker/locale` v10 **chưa xác minh** (có xuất `vi`/`en` không) — `D-349` đã ghi điều kiện xử ở `U44-3` | 🟡 | `ds` (`U44-3`) |
| 4 | Quyết định thẩm mỹ của người: biến thể AA nút chính (`D-351`) | 🟠 | người (`U44-n`) |
| 5 | Theme tối TẮT tới `WP-51` (`BR-17`); công tắc ngôn ngữ/theme dời `WP-47` (`D-346`) | 🟠/🟢 | `ds`/`fe` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-1 → mở U44-2.**

- `PH next` ⇒ `U44-2` (`loai = ui`, bước `U2 dựng`, vai `ds`): dựng nhóm **nhập liệu + hiển thị** (Button, IconButton, Input, Textarea, Select, Checkbox, Radio, Switch, Label/FormField, Badge/CountBadge, Avatar, Separator, Skeleton, Spinner, Tabs) tại `packages/ui/src/primitives/**` — mỗi cái story sáng/tối/compact + test Vitest + axe 0.
- Dựng **theo `docs/ui/04-primitive.md`** + `D-348…D-354`; cài `radix-ui 1.8.1` (`D-349`); CSS thuần + `cva` (`D-350`); `Tabs` 38/34 (`D-354`); nhãn qua `labels` (`D-353`).
- Sửa 5 P3 + 1 dòng chú thích `02` §3.3 (nợ #1/#2) khi dựng.
- Chạy trọn bộ cổng U2 (`ui-pipeline` §2): `pnpm lint/typecheck/test/build`, `build-storybook`, `gen:api` 0 diff, `check:i18n`, contrast, `kiem-tat-ca.ps1`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44-primitive` — commit `N133`: **`c39d9c2`** (`docs(ui): N133 - WP-44 U44-1 primitive spec 24 BR + docreview DOC-OK + D-348..D-354`, 6 tệp, +848/−5), rồi **commit đóng phiên** (handover + `agents/state/**` + `docs/agents/bang-phien-ui-1.md`) push ngay sau (`git log -1` để lấy SHA).
- **Không** push `tich-hop/ui` (chỉ hàng `dong-wp` mới FF); **không** mở PR (PR xếp chồng mở cuối chuỗi); **không** merge `main`.

---

**Hàng rào agent** (phiên `N133`): `ux` **3 lượt** (viết đặc tả · sửa 3 P1 + 3 P2 + 6 P3 · nối §8 với `D-348…D-354` + sửa 1 link chết) · `docrev` **2 lượt** (vòng 1 DOC-CHANGES · vòng 2 DOC-OK) · `decider` **1 lượt** (7 câu → `D-348…D-354`). Hook báo "thiếu khối JSON cuối" cho cả 5 lượt = **dương tính giả đã biết** (N128–N132); mọi lượt đều có khối JSON ở cuối. `git status` cuối: chỉ tệp thuộc phạm vi; **0** tệp code; 0 migration.

# Handover phiên N139 — `U44-k1` (WP-44, chuỗi `ui-1`): đối chiếu + vá đặc tả `UI-44b` (12 primitive bổ sung)

- **Hàng:** `U44-k1` (loai `ui`, bước **U1 thiết kế**) · **Nhánh:** `feat/ui-wp44v-tham-my` · **Nguồn:** rà soát toàn bộ thành phần UI 29/11/2026 (người yêu cầu) + [`docs/ui/04b-primitive-bo-sung.md`](../ui/04b-primitive-bo-sung.md).

## 1. Đã xong

### 1.1 Baseline mở phiên (N139)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH — "WP-44 không có mã tài liệu (`07` ghi 'Không có tài liệu feature')" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 389 tệp · 1163 link · 2388 đường dẫn backtick |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối mermaid · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `dotnet build` / `dotnet test` | — | **Bỏ qua có lý do**: WP thuần tài liệu (0 tệp `.cs`) — `D-71`/`08` §4 |

### 1.2 Việc U1 (thiết kế — 0 tệp code)

| Vai | Lượt | Kết quả |
|---|---|---|
| `ux` vòng 1 | 1 | Đối chiếu + vá `04b`; thêm 12 **tên** token (đã có trong `02`) vào whitelist `04` §3.1 theo nhóm mật độ/S4/S5; đổi tiêu đề §3.1 "áp cho cả **36**"; vá 8 lệch (aria-sort vào BR-30, chuẩn hoá dải Progress, `labels.statusUpcoming`, ảnh §7, ghi chú icon phụ 12px, tham chiếu BR-02…BR-28). |
| `docrev` vòng 1 | 1 | **DOC-CHANGES** — P1=0 / P2=9 / P3=9; `docs/reviews/UI-44b-docreview.md`. |
| `decider` | 1 | **`D-357`** (TẠM CHỐT, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2): 6 câu `04b` §8 + 2 P2 tương phản. |
| `ux` vòng 2 | 1 | Vá 9 P2 + 9 P3 theo docrev + D-357. |
| `docrev` vòng 2 | 1 | **DOC-OK** — P1=0 / P2=2 / P3=4 (2 P2 dưới ngưỡng chặn). |
| `ux` vòng đóng | 1 | Vá nốt 2 P2 + 4 P3 (doc-only, không đổi verdict). |

### 1.3 Nội dung chốt (theo `D-357`)

- **0 gói mới** — Accordion/Collapsible/Progress/ToggleGroup/RadioGroup/Slot đều có trong `radix-ui 1.8.1` (ghim `D-329`; docrev xác nhận `dist/` đủ).
- **Giữ `Rating`, tổng 36**; xoá mọi tham chiếu `rev-001` (`D-70` ③ đã bỏ REV-001); ghi nợ "chưa có màn tiêu thụ — người quyết giữ/bỏ ở `U44-vn`". KHÔNG đổi số ở `04` BR-01/BR-23/§1.1/§1.2/§3.1.
- **Whitelist 12 token** (đã có trong `02`): `--table-header-h`, `--table-cell-py`, `--table-cell-px` (mật độ §3.11); 7 `--<tone>-border-soft` (S4); `--font-variant-numeric`, `--tracking-tight` (S5) — thêm tên vào `04` §3.1 BR-03, **không token mới**.
- **Điều kiện tiên quyết:** `ds` khai đủ S3 (`--surface-card`/`--border-card`) + S4 + S5 vào `packages/ui/src/tokens/tokens.css` ở `U44-v2` **trước** `U44-k2`, kèm ca `tokens.test.ts` (thiếu ⇒ đỏ).
- **Progress** dải: `primary` = `--action-primary`, `success` = `--success`, `danger` = `--action-danger`; 0 token mới.
- **Breadcrumb** dùng prop rời `aria-label` (đúng `D-353`), bỏ `labels.nav`.
- **Tương phản trạng thái chọn:** ToggleGroup mục chọn `box-shadow: inset 0 0 0 1px var(--border-strong)`; Table dòng chọn vạch trái `inset 2px 0 0 --action-primary` (sáng **4,82** trên `--primary-soft`, đạt); Rating sao tô `--warning-on-soft` (sáng 7,04 / tối 10,02 ≥3:1), không còn "trang trí". Theme tối của vạch Table đo chốt ở `U44-v3`.
- **Ngoại lệ ảnh `04` BR-19/§7.2:** 12 primitive `04b` có ảnh story riêng; baseline chốt ở `U44-k2`, chụp lại ở `U44-v3`.
- **`04` §2** sửa "Table (trình bày) ở `04b` §1.2/BR-30; sort/chọn/lọc/phân trang của `DataTable` ở `WP-45`".

### 1.4 DoD U1 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-44b-docreview.md` | 0 | **DAT** — `verdict=DOC-OK · P1=0 · P2=2` |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-357` | 0 | **DAT** — 1 dòng |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1176 link · 2399 backtick (đo lại sau khi sửa) |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `git diff --name-only` (code) | — | **0 tệp code** (chỉ `docs/**` + `agents/state/**`) |

## 2. Chưa xong / cắt giữa

**Không có** — `U44-k1` hoàn thành ở điểm xanh. Các hàng sau là việc của phiên kế (không phải cắt giữa): `U44-v2` (ds dựng S1–S5 + khai S3–S5 vào `tokens.css`), `U44-k2` (ds dựng 12 primitive), `U44-vn` (người duyệt Storybook), `U44-v3` (qa/a11y/rev), `U44-v4` (ops G6 + FF `tich-hop/ui`).

## 3. Migration đã áp

**Không có** (WP thuần tài liệu).

## 4. Quyết định mới

- **`D-357`** — **TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2)**: 0 gói mới; giữ `Rating`/tổng 36 + bỏ nguồn `rev-001`; whitelist 12 token đã có + tiên quyết `tokens.css` S3–S5; Progress không token mới; ngoại lệ ảnh baseline `U44-k2`; Breadcrumb `aria-label` rời; vá tương phản trạng thái chọn/sao. **Lùi:** 1 commit docs (chi tiết trong dòng `D-357`). **Xem lại trước:** `U44-k2` · `U44-v3` · `U44-vn` · merge `tich-hop/ui`→`main` · release. Thêm 1 dòng hàng đợi `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` **người chốt** trong phiên.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Token S3–S5 chưa có trong `packages/ui/src/tokens/tokens.css` | `ds` (U44-v2) | Khai đủ trước `U44-k2` + `tokens.test.ts` (`D-357` ruling 3); thiếu ⇒ `var()` rỗng (Card mất nền, Alert/Badge mất viền, số không tabular). |
| 2 | Tương phản vạch chọn Table ở **theme tối** chưa đo | `ds` (U44-k2) / `a11y` (U44-v3) | Đo trên `--primary-soft` cả 2 theme; sáng **4,82** đạt; tối dùng `--link`, nếu <3:1 đổi nền dòng chọn tối. Ghi trong `04b` §3.2. |
| 3 | `Rating` chưa có màn tiêu thụ | người (U44-vn) | Nợ `D-357`; giữ/bỏ quyết ở `U44-vn`. |
| 4 | Table `interactive` thiếu role/aria cho hành động dòng | `a11y` (U44-v3) | Ưu tiên nút/link trong ô; A-01 là nợ pattern `WP-48`. |
| 5 | Ảnh story 12 primitive mới | `qa` (U44-k2/v3) | Baseline chốt `U44-k2`; khác biệt ngoài danh sách `04` §7.2 + `04b` §7 ⇒ đỏ. |
| 6 | **Chờ người** (bảng dưới) | | `U44-vn` bắt buộc trước `U44-v3`. |

**Chờ người** (gom một lần; không có câu nào chặn phiên này — `U44-k1` đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt Storybook bản vá S1–S7 + 12 primitive (U44-vn) | Duyệt nếu đúng cảm giác Nhanh | Đã ghi nợ + baseline ảnh ở `U44-k2`/`U44-v3` chờ | Sau khi xem: `/chay-phien-code chuoi=ui-1 U44-vn đã duyệt, biên bản ở <tệp>` |
| 2 | `D-357` (TẠM CHỐT) — đặc biệt: **giữ hay bỏ `Rating`** (tổng 36 hay 35) | **Giữ** (rẻ nhất, đã ghi nợ) | Đã giữ 36 + ghi "chưa có màn tiêu thụ" | Xem lại ở `U44-vn` hoặc release (dòng `D-357`, `docs/agents/hang-doi-xem-lai.md`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-k1 → mở `U44-v2`** (ds dựng S1–S5 + `D-356`/`D-357`, khai S3–S5 vào `tokens.css`).

- `U44-v2`: `tokens.css`/`theme.css` (S1–S3, S5) — `--action-primary #047857`/hover/active, slate + `--surface-card`/`--border-card`, `--font-variant-numeric`/`--tracking-tight`; S4 7 `--<tone>-border-soft` + Badge/Button/Input/Select/Combobox; `.storybook/preview.tsx` + `@fontsource/inter@5.3.0` (4 weight) + nền `body`; story `Showcase/*` (S6); khung canvas (S7). Mỗi thay đổi: Vitest + axe; `pnpm --filter @ecommerce/ui contrast` AA cả sáng; `tokens.test.ts` khẳng định S3–S5 có mặt.
- Sau đó `U44-k2` (ds dựng 12 primitive `04b`) → `U44-vn` (người) → `U44-v3` (qa/a11y/rev) → `U44-v4` (ops G6 + FF).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44v-tham-my`, parent `aafe11b`; commit đóng phiên N139 tạo **ngay sau** tệp này — lấy SHA bằng `git log -1`.
- **Đã** push `origin/feat/ui-wp44v-tham-my`; **chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U44-v4` mới FF); **không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N139`): `ux` 3 lượt (vòng 1 · vòng 2 · vòng đóng; 3 tệp) · `docrev` 2 lượt (vòng 1 DOC-CHANGES · vòng 2 DOC-OK; 1 tệp) · `decider` 1 lượt (`D-357`; 2 tệp). Hook "thiếu khối JSON cuối" trên `ux`/`docrev` = dương tính giả đã biết (N128–N139; vai trả JSON ở cuối handback). `git status` cuối: đúng vùng ghi (`ux` → `docs/ui/**`; `docrev` → `docs/reviews/UI-44b-docreview.md`; `decider` → `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`; ORCH → `docs/nhanh/handover-n139.md`, `docs/agents/bang-phien-ui-1.md`, `agents/state/**`); **0** `.cs`, 0 migration.

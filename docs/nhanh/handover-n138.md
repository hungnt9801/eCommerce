# Handover phiên N138 — `U44-v1` (WP-44, chuỗi `ui-1`): vá thẩm mỹ primitive S1–S7

- **Hàng:** `U44-v1` (loai `ui`, bước **U1 thiết kế**) · **Nhánh:** `feat/ui-wp44v-tham-my` · **Nguồn:** `docs/bien-ban-duyet-ui-1-primitive-2026-11-29.md` (S1–S7) + `D-356`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N138)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH — "WP-44 không có mã tài liệu (`07` ghi 'Không có tài liệu feature')" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 386 tệp · 1150 link · 2365 đường dẫn backtick |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối mermaid · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `dotnet build` / `dotnet test` | — | **Bỏ qua có lý do**: WP thuần tài liệu (0 tệp `.cs`) — `D-71`/`08` §4 |

### 1.2 Việc U1 (thiết kế — 0 tệp code)

| Vai | Lượt | Kết quả |
|---|---|---|
| `decider` | 1 | **`D-356`** (ĐÃ CHỐT — người): ghi lại `D-344` Q1=(b) (`--action-primary` sáng `#047857`; hover `#065F46`, active `#064E3B`; hết nợ E1) + ghim `@fontsource/inter@5.3.0` (devDependency `packages/ui`, chỉ Storybook). Thêm 1 dòng `docs/agents/hang-doi-xem-lai.md`. |
| `ux` | 3 (2 lần chạm trần 40 lượt) | Sửa `docs/ui/02-token.md` (S1–S5) + `docs/ui/04-primitive.md` (S1–S7 + ảnh). 02: 584→673 dòng, **18 BR** (thêm BR-18 AA sau S2/S3). 04: 773→817 dòng, **28 BR** (thêm BR-25 S1, BR-26 S4, BR-27 S6, BR-28 S7). |
| `docrev` | 3 (vòng 3 + 2 lượt kiểm lại) | **VERDICT: DOC-OK** — 0 P1 / 0 P2 / 0 P3 sau khi vá. `docs/reviews/UI-44-docreview.md` 53 dòng. |

### 1.3 Nội dung vá (đối chiếu biên bản S1–S7)

- **S1 (P1) font Storybook:** `--font: var(--font-inter, "Inter"), system-ui, …`; app `--font-inter` từ `next/font` (`layout.tsx:2,18`) ⇒ 0 px; Storybook nạp `@fontsource/inter@5.3.0` (4 weight 400/500/600/700) + `preview.tsx` đặt `body {font-family; font-size; color; background}`; **BR-25** (Playwright `body` + guard `.ui-btn`).
- **S2 (P2) nút chính AA:** `--action-primary` sáng `#047857` (5.48), hover `#065F46`, active `#064E3B`; `--success` **giữ `#059669`**; tối không đổi; BR-10/BR-11 **hết ngoại lệ E1**; §8 Q3 = `D-356` (b).
- **S3 (P2) trung tính slate + tầng nổi:** `--nh-slate-75 #F5F7FA`, `--nh-slate-100 #F1F5F9`; `--surface-app #F5F7FA`, `--surface-alt`/`--sidebar-bg #F1F5F9`, `--text #0F172A`, `--text-muted #64748B`, `--text-muted-strong #475569`, `--border #E2E8F0`, `--border-strong #64748B`; thêm `--surface-card`/`--border-card` (sáng/tối + §3.10 + §6); hex mới **chỉ** khối `@primitive`.
- **S4 (P2) Badge/Button/Input:** 7 token `--<tone>-border-soft`; Badge viền 1px, cao 20/22, 12px/500, chấm 6px; Button `iconStart`/`iconEnd` 16px gap 6px (bỏ cấm icon slot §6.3); Input/Select/Combobox hover viền `--text`, focus `--focus-ring-color` + vòng 3px; **BR-26**.
- **S5 (P3) chữ số:** `--font-variant-numeric: tabular-nums`, `--tracking-tight: -0.01em`; thang cỡ chữ **không đổi** (BR-06); cột tiền story S6 căn phải + tabular-nums.
- **S6 (P2) Showcase:** `Showcase/DanhSachDonHang`, `Showcase/FormPhieu`, `Showcase/HopThoai` (chỉ primitive + token; chuỗi trong story); **BR-27**.
- **S7 (P2) nền canvas:** story đơn lẻ trên `--surface` có khung `--surface-card` + `--border-card` + `--shadow-sm`; `AllStates` giữ `--surface-app`; **BR-28**.

**Ảnh dự kiến đổi:** `02` §7 = **29 ảnh route** (27 route + `en-02-login`/`en-03-dashboard`) do S2/S3, có người chấp nhận (biên bản §2); `04` §7 = 42 ảnh story primitive + 5 ảnh token/semantic đổi + 3 ảnh `Showcase/*` mới.

**Dọn nợ tài liệu:** 5 P3 vòng 2 (#13–#17 docreview cũ) đã đóng; vòng 3 đóng thêm 2 P2 + 7 P3 (số tương phản 04 theo S3, `--surface-alt #F1F5F9`, refs `globals.css`, hàng `--text-muted-strong` tối, `warning2 = yellow-300`, guard BR-25).

### 1.4 DoD U1 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-44-docreview.md` | 0 | **DAT** — `verdict=DOC-OK · P1=0 · P2=0` |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-356` | 0 | **DAT** — 1 dòng |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 386 tệp · 1150 link · 2365 backtick (đo lại sau khi sửa) |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `git diff --name-only` | — | **0 tệp code** (chỉ `docs/**` + `agents/state/**`) |

## 2. Chưa xong / cắt giữa

**Không có** — `U44-v1` hoàn thành ở điểm xanh. Các hàng sau là việc của phiên kế (không phải cắt giữa): `U44-v2` (ds dựng token S1–S5 + primitive S4 + story Showcase), `U44-v3` (qa/a11y/rev + so ảnh), `U44-v4` (ops/G6 + FF), `U44-vn` (người xem lại).

## 3. Migration đã áp

**Không có** (WP thuần tài liệu).

## 4. Quyết định mới

- **`D-356`** — **ĐÃ CHỐT (người, biên bản `U44-n` 29/11/2026)**: `D-344` Q1=(b) → `--action-primary` sáng `#047857`/hover `#065F46`/active `#064E3B` (5.48, hết nợ E1); DEC ghim `@fontsource/inter@5.3.0` cho Storybook. `D-351`/ngoại lệ BR-11 hết hiệu lực. Đường lùi: 3 dòng `tokens.css` + gỡ 1 dependency.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `--text-muted` `#64748B` trên `--surface-app` `#F5F7FA` = **4.43 < 4.5** | `ds` (U44-v2) / `a11y` (U44-v3) | Luật đã ghi: trên app/nhạt **bắt buộc** `--text-muted-strong` (7.06). `a11y`/axe phải xác nhận không còn chữ muted trên nền app. |
| 2 | `@fontsource/inter@5.3.0` **chưa cài** | `ds` (U44-v2) | Thêm devDependency `packages/ui` + import 4 weight trong `preview.tsx`; `--font` fallback đã sẵn. |
| 3 | Ảnh route đổi 29 + story 47 (42 prim + 5 token) + 3 Showcase | `qa` (U44-v3) | Re-baseline **chỉ** danh sách `02` §7 / `04` §7; ngoài danh sách ⇒ đỏ. |
| 4 | BR-03 ngoại lệ S2/S3 (token legacy đổi giá trị theo người duyệt) | `ds` (U44-v2) | Chỉ đổi đúng token liệt kê trong `02` BR-04/BR-18; token legacy khác giữ literal. |
| 5 | `07` §13 không thêm dòng tiến độ | — | U44-v1 không phải `dong-wp`; nguồn tiến độ là `docs/agents/bang-phien-ui-1.md` (PH sync). |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-v1 → mở `U44-v2`** (ds dựng theo S1–S7 + `D-356`).

- `U44-v2`: `tokens.css`/`theme.css` (S1–S3, S5), Badge/Button/Input/Select/Combobox (S4), `.storybook/preview.tsx` + `@fontsource/inter@5.3.0` (S1, S7), story `Showcase/*` (S6) — mỗi thay đổi có test Vitest + axe; `pnpm --filter @ecommerce/ui contrast` đạt AA cả sáng.
- Sau đó `U44-v3` (qa/a11y/rev) → `U44-v4` (ops G6 + FF `tich-hop/ui`) → `U44-vn` (người xem lại).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44v-tham-my`, cắt từ `origin/tich-hop/ui` @ `6d392e9`; commit đóng phiên N138 push ngay sau handover — **`git log -1` lấy SHA**.
- **Chưa** merge/push `main`; **chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U44-v4` mới FF); **không** mở PR (PR xếp chồng mở cuối chuỗi).
- `pwsh -File tools/kiem-link-tai-lieu.ps1` — **PASS** (đo sau khi tạo tài liệu này).

---

**Hàng rào agent** (phiên `N138`): `decider` 1 lượt (323,8 s) · `ux` 3 lượt (2 lần chạm trần 40 lượt tool được nối lại bằng SendMessage; 2 tệp) · `docrev` 3 lượt (kiểm + 2 lượt xác nhận sau vá; 1 tệp). Hook "thiếu khối JSON cuối" trên `ux` = dương tính giả đã biết (N128–N138; `ux` trả JSON ở cuối). `git status` cuối: đúng vùng ghi (`ux` → `docs/ui/**`; `docrev` → `docs/reviews/*-docreview.md`; `decider` → `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`; ORCH → `docs/nhanh/handover-n138.md`, `docs/agents/bang-phien-ui-1.md`, `agents/state/**`); **0** `.cs`, 0 migration.

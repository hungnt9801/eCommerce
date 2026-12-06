# Handover N125 — chuỗi `ui-1` · `U42-1` (WP-42 U1 thiết kế) — **XONG: đặc tả token v2 + DOCREV 2 vòng `DOC-OK` + `D-344`**

- **Ngày:** 29/11/2026 · **WP:** WP-42 · **Hàng:** `U42-1` (`loai = ui`, bước `U1 thiết kế`, vai `ux · docrev · decider`) · **Phiên:** N125
- **Nhánh WP:** `feat/ui-wp42-token` (cắt từ `origin/tich-hop/ui` @ `9828de0`) · **Nhánh tích hợp:** `tich-hop/ui`
- **Trạng thái hàng:** ✅ **XONG** — DoD U1 đạt; **0 tệp code đổi** (chỉ `docs/**` + `agents/state/**`).

## 1. Đã xong

### 1.1 Baseline mở phiên (N125) — biến thể tài liệu

`U42-1` là bước **U1 thiết kế** của `ui-pipeline` (DoD: docreview + decision + link + **0 tệp code**) ⇒ chạy baseline tài liệu;
`dotnet build/test` **bỏ qua có lý do** "U1 thiết kế, 0 tệp code" (và máy dev còn nợ env build từ N124, `D-339`/`D-340`).

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; nhánh `feat/ui-wp41-nen` → tạo `feat/ui-wp42-token` từ `origin/tich-hop/ui` @ `9828de0` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy 8 h) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-42` | **0** | **XANH** — "WP-42 không có mã tài liệu (07 ghi 'Không có tài liệu feature')" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 354 tệp `.md`, 1079 link, 2151 đường dẫn backtick, 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối mermaid · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |

### 1.2 Sản phẩm U1

| Vai | Kết quả | Số đo |
|---|---|---|
| `ux` vòng 1 | Viết mới **`docs/ui/02-token.md`** (580 dòng, **BR-01…BR-16**): kiến trúc 2 tầng (primitive `--nh-*` hex-một-lần + ngữ nghĩa hành động/link/bề mặt/chữ/viền/trạng thái); thang chữ Inter 14px; lưới 4px; bo góc/bóng/z-index/chuyển động; **theme tối** có bảng ánh xạ từng token + tỉ lệ tương phản **tự tính** (25/25 cặp tối đạt, 26/27 mốc sáng khớp); **mật độ** comfortable 52/40 · compact 40/32 + giữ ô bảng 8/20; **3 route ảnh đổi** (M-15: `customer/list`, `customer/[id]`, `settings/staff`) | 16 BR · 3 route · 0 tệp code |
| `docrev` vòng 1 | **`docs/reviews/UI-42-docreview.md`** — `VERDICT: DOC-OK` **P1=0 · P2=2 · P3=5**; tự tính lại **52** tỉ lệ WCAG (25/25 tối khớp tuyệt đối). P2: (1) theme tối tái ánh xạ `--success/--primary/--brand` nhưng `.nh-*` hardcode `#fff` ⇒ bật tối app-wide sẽ vỡ tương phản; (2) `--warning-soft-2` thiếu ở tối | exit 0 · 2 P2 |
| `decider` | **`D-344`** (TẠM CHỐT, N125) — chốt Q1–Q5 + 2 P2 (xem §4) | `-Kind decision -Id D-344` = **DAT** |
| `ux` vòng 2 | Áp `D-344` vào `02-token.md`; thêm **BR-17** (tối chỉ `packages/ui`, `.nh-*` light-only tới WP-51); thêm `--nh-yellow-300 #FDE047`/`--nh-yellow-950 #422006` + dòng §3.10 (**11.06**); vá 5 P3 (số dòng `globals.css`, "9 điểm", tách M-14, lệnh grep chạy được, `--border-strong` là ràng buộc WP-44) | 17 BR · 580 dòng |
| `docrev` vòng 2 | Cập nhật cùng tệp — `VERDICT: DOC-OK` **P1=0 · P2=0 · P3=4**; tự tính lại vàng tối **11.06** (d=0.00); 2 P2 cũ **đã đóng** | exit 0 · 0 P2 |

### 1.3 DoD U1 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-42-docreview.md` | **0** | DAT — `DOC-OK` P1=0 · P2=0 |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-344` | **0** | DAT (1 dòng cần kiểm) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (cuối, sau khi viết handover + `07` §13 + hàng đợi) | 0 | PASS — **356** tệp `.md`, **1084** link, **2180** backtick, 0 chết |
| `git status --porcelain` | — | chỉ `docs/**` + `agents/state/**`; **0** `.cs/.ts/.tsx/.css` |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | **OK: bang khop registry** |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U42-1`.** Không tệp mã nguồn nào đang sửa dở.
- `U42-2` (U2 dựng: token CSS thật + Storybook + ThemeProvider, vai `ds`) là **hàng kế tiếp** của chuỗi — không thuộc phiên này.
- 4 **P3** còn trong docreview (không chặn): (1) §4.2 ghi `#E2E8F0`/trắng `≈1.15` (tính lại 1.23, có "≈"); (2) câu "phủ từng token (0 thiếu)" ở §3.10 chưa đúng nghĩa đen (mapping đủ ở khối `theme.css`); (3) gán chỗ dẫn M-16 hơi lệch (`Badges:66`/`TemplateTable:183` dùng `#FFF7ED`, chỉ `promotion:225` dùng `#FEFCE8`; `TreeBuilder:399` chưa liệt kê); (4) dòng `D-344` ghi "**21** legacy alias" trong khi `globals.css:10-29` có **20** (tài liệu đúng 20 — chủ `decider`, đính chính ở lô duyệt).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 `.cs`.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Tóm tắt |
|---|---|---|
| **`D-344`** | TẠM CHỐT (DEC, N125) | **Q1=(a)** WP-42 giữ nền nút chính `#059669` + chữ trắng (**3.77**, nợ AA), (b)/(c) chuyển **`U44-n`** (người xem thẩm mỹ); **Q2=(b)** chữ link/ID dùng `--link-text #0A6FD9` (4.90), `--link` chỉ gạch chân/accent; **Q3=(a)** theme tối `--action-primary #047857`/hover `#065F46`/active `#064E3B` (trắng 5.48); **Q4=(a)** giữ 2 tầng `--nh-*` + legacy alias, không `--color-*`; **Q5=(a)** không thêm `--radius-md/lg`; **P2#1=(a)** theme tối **chỉ** `packages/ui`, `.nh-*` **light-only tới WP-51**, **KHÔNG** bật `data-theme=dark` app-wide trên `<html>` trước WP-51, ThemeProvider mặc định light; **P2#2=(a)** thêm vàng tối `--nh-yellow-300 #FDE047`/`--nh-yellow-950 #422006` + mapping (§3.10 11.06). `reviewBefore = U44-n · WP-51 · merge tich-hop/ui → main · release` |

`D-344` đã có dòng trong `docs/agents/hang-doi-xem-lai.md`. **Storybook + addon** và **AQ3/AQ8/AQ9** đã ghim ở **`D-329`** (không lặp bản ghim): `storybook 10.6.9` + `@storybook/nextjs-vite 10.6.9` + `addon-a11y 10.6.9` + `addon-themes 10.6.9` (không essentials); AQ3=(b) định nghĩa `--brand`/`--surface` ở WP-42; AQ8=(a) nextjs-vite; AQ9=(b) giữ ô bảng 8px.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **Theme tối phải MẶC ĐỊNH TẮT tới WP-51** (`BR-17`): nếu bật app-wide, `.nh-*` hardcode `#fff` ⇒ trắng/`#34D399`=**1.92**, trắng/`#60A5FA`=**2.54**, chữ `#E2E8F0`/`#fff`≈**1.23**. `U42-2` dựng ThemeProvider nhưng app luôn phát light | 🟠 | `ds` (`U42-2`) |
| 2 | **Ngoại lệ AA theme sáng E1–E5** giữ màu thương hiệu Nhanh (`01` §2.1): nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86 — chuyển sang biến thể AA ở **`U44-n`** (`Q1 (b)/(c)`) | 🟠 | người xem + `qa`/`a11y` (`U44-n`) |
| 3 | 4 **P3** docreview (xem §2) — trong đó `D-344` ghi "21" thay vì 20 legacy | 🟡 | `ux`/`decider` |
| 4 | Xác minh `npm view` peer `vite`/`next` của `@storybook/nextjs-vite 10.6.9`; đường lùi `react-vite` (`D-329`) | 🟡 | `ds` (`U42-2`) |
| 5 | Nợ mang từ N124 (không do phiên này): `Nfr001` flaky (`D-341`, chủ `qa`/`W18-4`); harness so ảnh phụ thuộc DB dev (F-03 → `U42-4`/`U51-4`); checker testplan `## §1.` (`D-334`, chủ người) | 🟠 | `qa`/người |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-42 U1 (`U42-1` đạt) → mở `U42-2`.**

- Đọc handover này + `docs/nhanh/decisions.md` `D-344` + `docs/ui/02-token.md` + `docs/reviews/UI-42-docreview.md`.
- `PH next` ⇒ hàng kế `U42-2` (U2 dựng, vai `ds`): dựng `packages/ui/src/tokens/{tokens,theme}.css` theo đặc tả; Storybook (`D-329` ghim `10.6.9`) + `ThemeProvider` **mặc định light**; giữ `BR-17`; cổng `build-storybook` + script tương phản.
- Không làm lại phần U1; ảnh sáng **0 px khác** ngoài 3 route M-15 khi `ds` dựng.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp42-token` cắt từ `origin/tich-hop/ui` @ `9828de0`; commit kết phiên = **docs-only** (`docs/ui/02-token.md`, `docs/reviews/UI-42-docreview.md`, `docs/nhanh/decisions.md`, `docs/nhanh/handover-n125.md`, `docs/nhanh/07-...` §13, `docs/agents/hang-doi-xem-lai.md`, `agents/state/**`, `docs/agents/bang-phien-ui-1.md`) ⇒ **SHA cuối ghi ở câu trả lời / `git log -1`**.
- **Chưa** đẩy FF lên `tich-hop/ui` (U1 chỉ thiết kế; FF thực hiện ở hàng `U42-4` (`dong-wp`) khi G6 xanh, theo phương án B). Nhánh WP push `origin` sau commit.

---

**Hàng rào agent** (phiên `N125`): `ux` ×2 (vòng 1 viết spec, vòng 2 áp `D-344`) · `docrev` ×2 (vòng 1 `DOC-OK P1=0/P2=2`, vòng 2 `DOC-OK P1=0/P2=0/P3=4`) · `decider` ×1 (`D-344`). Cảnh báo hook "thiếu khối JSON cuối" cho `ux`/`docrev`/`decider` = **dương tính giả đã biết** (khối JSON vẫn có trong hand-back). `git status` cuối: chỉ `docs/**` + `agents/state/**`.

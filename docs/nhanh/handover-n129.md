# Handover N129 — chuỗi `ui-1` · `U43-1` (WP-43 U1 thiết kế) — **XONG: đặc tả i18n `03-i18n.md` (14 BR) + cơ chế `next-intl` không routing + DOCREV 2 vòng `DOC-OK` + `D-347`; 0 tệp code**

- **Ngày:** 29/11/2026 · **WP:** WP-43 · **Hàng:** `U43-1` (`loai = ui`, bước `U1 thiết kế`, vai `ux · arch · docrev · decider`) · **Phiên:** N129
- **Nhánh WP:** `feat/ui-wp43-i18n` (cắt từ `origin/tich-hop/ui` @ `7e0fbdb`) · **Nhánh tích hợp:** `tich-hop/ui`
- **Trạng thái hàng:** ✅ **XONG** — DoD U1 đạt: `check-agent-artifact -Kind docreview` **DAT** · `-Kind decision -Id D-347` **DAT** · `kiem-link` **PASS** · **0 tệp code đổi**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N129) — biến thể tài liệu

`U43-1` là bước **U1 thiết kế** của `ui-pipeline` (DoD: docreview + decision + link + **0 tệp code**) ⇒ chạy baseline tài liệu;
`dotnet build/test` **bỏ qua có lý do** "U1 thiết kế, 0 tệp code" (như `N125`).

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp42-token` → tạo `feat/ui-wp43-i18n` từ `origin/tich-hop/ui` @ `7e0fbdb` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy, 5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` | **0** | **XANH** — "WP-43 không có mã tài liệu (07 ghi 'Không có tài liệu feature')" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **364** tệp `.md` · **1088** link · **2227** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · **0** lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | OK: bảng khớp registry; `PH start` ⇒ **`PHIEN=N129`** |

### 1.2 Sản phẩm U1

| Vai | Kết quả | Số đo |
|---|---|---|
| `ux` | Viết mới **`docs/ui/03-i18n.md`** (416 dòng, **BR-01…BR-14**): 6 namespace (`common/shell/menu/auth/dashboard/format`), khoá ASCII camelCase, ICU plural, `t.rich`; **bảng thuật ngữ `vi`/`en` 4 nhóm bắt buộc** (kho · bán · tiền · trạng thái); **bảng định dạng theo locale** (tiền **VND** — `vi` `1.470.000` dấu chấm, `en` `1,470,000`; ngày `dd/MM/YYYY`, `HH:mm` 24h; số lượng 3 lẻ; điện thoại raw); **đo thật `menu.ts` = 8 nhóm / 20 mục** (không chép "180/9" của Nhanh); kiểm kê chuỗi trong phạm vi shell/menu/login/home + metadata; §7 **`vi` 0 ảnh** + **`en` 2 ảnh MỚI** (E1 `/login`, E2 `/{business}`) | 14 BR · `expectedSnapshotChanges=[]` · 0 tệp code |
| `arch` | Cập nhật **`docs/ui/01-kien-truc-ui.md`** §6.1 + **§6.4.1–6.4.8** + §9.3 hàng 43 + §10.2 + R9 + §12 (`UI-43-AQ1…AQ4`): next-intl **không routing** (cookie `NEXT_LOCALE`, không `[locale]`/`localePrefix`), `getRequestConfig` nạp `../messages/{vi,en}.json` + fallback `vi`, provider trong root layout (đã dynamic do `getThemeState()` ⇒ **0 trang tĩnh mất**), **không** đụng `middleware.ts` (giữ 308), `packages/ui` **0** chuỗi / **0** `next-intl` (nhận `labels` props), `format(value, locale = "vi")` (**22/23** tệp giữ 1 tham số, chỉ dashboard truyền locale; `test/format.test.ts` bất biến), `menu.ts` mang **khoá** + `Sidebar` dịch, Storybook không đổi | 186 dòng diff · 4 AQ · 0 migration |
| `docrev` | **`docs/reviews/UI-43-docreview.md`** — vòng 1 `DOC-CHANGES` **P1=0 · P2=6 · P3=6** (số tệp `format` 23/20/22 mâu thuẫn; bản ghim `D-329`; BR-01 kiểm `git diff` đỏ oan; "6 luồng" vs 8; `grep -P` Unicode không chạy; test `en` vs test bất biến) → `ux` vá 6 P2 + 4 P3, `arch` vá 3 chỗ → **vòng 2 `DOC-OK` P1=0 · P2=0 · P3=2** | exit 0 · 2 vòng |
| `decider` | **`D-347`** (TẠM CHỐT N129 — M2, hồ sơ §2.1): **Q1=(a)** giữ dấu chấm tiền `vi` (`1.470.000`, 0 pixel, 27 ảnh không re-baseline; phẩy = `D-xx` người ở `U44-n`); **Q3/AQ4=(a)** `dd/MM/YYYY` + `HH:mm` 24h cả 2 locale (`en` ngày `en-GB`, số `en-US`); **AQ1=(a)** chữ ký `(value, locale: string = "vi")`; **AQ2=(a)** metadata `common.meta.title/description` (giữ 6 namespace); **AQ3=(a)** hoãn `dayjs` (0 bên dùng); **Q2** xác nhận bản ghim `D-329` (`next-intl 4.16.2`, `dayjs 1.11.23`) — không ghim lại | `-Kind decision -Id D-347` = **DAT** |

- `ux` vòng 2+3 áp **6 điểm lệch** từ `arch` (import `../messages`, `common.meta.*`, `e2e/support/ui.ts:11-12,20`, chữ ký `format`, fallback `vi`, 23 tệp) rồi thêm truy vết `D-347` ở header/§8; `arch` thêm `D-347` ở §6.4.3/§6.4.6/§10.2/§12.

### 1.3 DoD U1 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-43-docreview.md` | **0** | **DAT** — `verdict=DOC-OK` · P1=0 · P2=0 |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-347` | **0** | **DAT** (1 dòng cần kiểm) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` (đóng phiên) | 0 | **XANH** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (đóng phiên) | 0 | PASS — **366** tệp `.md` · **1095** link · **2239** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · **0** lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `git status --porcelain` | — | chỉ `docs/**` + `agents/state/**`; **0** `.cs/.ts/.tsx/.css/.mjs` |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | OK: bảng khớp registry |

### 1.4 Commit

- **`1bd9f2f`** — `docs(ui): N129 - WP-43 U43-1 i18n spec + DOC-OK + D-347` (6 tệp: `docs/ui/03-i18n.md` **mới**, `docs/ui/01-kien-truc-ui.md`, `docs/reviews/UI-43-docreview.md` **mới**, `docs/nhanh/decisions.md`, `docs/agents/hang-doi-xem-lai.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`).

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U43-1`.** 0 tệp đang sửa dở; 0 tệp code.
- **2 P3** docreview vòng 2 (không chặn, không cần vá trong N129): (1) `01` §3.3/AQ1 còn câu "23 tệp gọi không sửa" (là câu hệ quả, hợp đồng chuẩn ở §6.4.6 đã đúng "1 dashboard / 22 còn"); (2) BR-01 lệnh (1) `git diff` thiếu base ref — E2E 8 luồng là chốt.
- `U43-2` (U2 dựng, vai `ds`/`fe`) là **hàng kế tiếp** — không thuộc phiên này.

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 `.cs`, 0 migration.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Tóm tắt |
|---|---|---|
| **`D-347`** | TẠM CHỐT (DEC, N129; uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2) | Chốt 7 câu i18n UI-43: **Q1=(a)** giữ dấu chấm tiền `vi` (0 pixel; phẩy = `D-xx` người ở `U44-n`); **Q3/AQ4=(a)** `dd/MM/YYYY` + `HH:mm` 24h cả 2 locale (`en` ngày `en-GB`, số `en-US`); **AQ1=(a)** `format(value, locale: string = "vi")` — 22/23 tệp không sửa; **AQ2=(a)** metadata dịch ở WP-43 dưới `common.meta.*` (6 namespace); **AQ3=(a)** hoãn cài `dayjs`; **Q2** xác nhận bản ghim `D-329` (`next-intl 4.16.2` cài ở `U43-2`) — không tạo bản ghim trùng. `reviewBefore = U43-2 · U43-3 · U44-n · WP-47 · merge tich-hop/ui → main · release` |

`D-347` đã có dòng trong `docs/agents/hang-doi-xem-lai.md` (bảng "Đang chờ", mức ưu tiên CAO). **Không** sửa dòng `ĐÃ CHỐT` cũ.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **Hợp đồng `U43-2` chưa tồn tại** — `messages/{vi,en}.json`, `i18n/request.ts`, `scripts/check-i18n.mjs`, `next.config.ts` wrapper, `packages/ui/src/lib/format.ts` mới chỉ là **hợp đồng** trong `03-i18n.md` §3.1/§6.2 + `01` §6.4.2/§6.4.6. Nếu `U43-2` không dựng đúng, cổng parity (BR-03) và ảnh `en` (E1/E2) ở `U43-3` vô nghĩa | 🟠 | `ds`/`fe` (`U43-2`) |
| 2 | **`next-intl 4.16.2` chưa cài** (cài ở `U43-2`); **`dayjs` hoãn** theo `D-347` AQ3 — bản ghim `1.11.23` giữ ở `D-329` cho WP sau. Peer `next-intl` = `next ^12–^16`/`react ^19` đo N129 khớp `next 15.5.28`/`react 19.3.1` | 🟡 | `ds` (`U43-2`) |
| 3 | **2 P3 docreview** (xem §2): `01` §3.3/AQ1 "23 tệp không sửa"; BR-01 `git diff` thiếu base ref | 🟡 | `ux`/`arch` (WP sau, khi tiện) |
| 4 | **Không có công tắc ngôn ngữ ở WP-43** (`D-346`): `WP-43` chỉ đọc/ghi cookie `NEXT_LOCALE` + provider; affordance dời **menu người dùng `WP-47`**. `ds`/`fe` đừng thêm nút vào shell | 🟠 | `fe` (`WP-43`/`WP-47`) |
| 5 | **Chỉ shell/menu/login/home + metadata được dịch**; body màn khác vẫn `vi` ở chế độ `en` **có chủ** (§7.2). `U43-3` **không** được coi ảnh lẫn ngôn ngữ ngoài E1/E2 là lỗi; `en` chỉ 2 ảnh mới | 🟠 | `qa` (`U43-3`) |
| 6 | **Theme tối vẫn TẮT tới `WP-51`** (`BR-17`, `D-344`): `.nh-*` hardcode `#fff`. i18n **không** được kéo bật tối app-wide | 🟠 | `ds`/`fe` (`WP-51`) |
| 7 | **AA sáng E1–E5** (nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86) — `D-344` Q1, chuyển biến thể AA ở `U44-n` | 🟠 | người xem + `qa`/`a11y` (`U44-n`) |
| 8 | Ảnh sinh trên Windows phải tái sinh CI Linux (cả 2 ảnh `en` mới ở `U43-3`) | 🟡 | `qa`/`ops` (`U51-4`) |
| 9 | `check-agent-artifact -Kind testplan` với `docs/ui/*` vẫn **KHONG-DAT** vì SRS dùng `## §1.` (`D-334`, chủ người) — sẽ chạm `U43-3` | 🟡 | người (`D-334`) |
| 10 | Nợ mang từ N124/N128 (không do phiên này): `Nfr001` flaky (`D-341`); 2 tệp local gitignored làm `test-cong` Y1 đỏ; `pnpm build` EPERM standalone Windows (env); story `Compare` nested-light (story-only) | 🟡 | `qa`/người/`ds` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-43 U1 (`U43-1` đạt) → mở `U43-2`.**

- Đọc handover này + `docs/ui/03-i18n.md` (§3–§6, §8 đã chốt `D-347`) + `docs/ui/01-kien-truc-ui.md` §6.4.1–6.4.8 + `docs/reviews/UI-43-docreview.md` (vòng 2).
- `PH next` ⇒ hàng kế `U43-2` (`loai = ui`, bước **U2 dựng**, vai `ds · fe`): `ds` cài **`next-intl 4.16.2`** (không cài `dayjs`), `messages/{vi,en}.json` + `i18n/request.ts` + `next.config.ts` wrapper + `NextIntlClientProvider` + `generateMetadata` + `packages/ui/src/lib/format.ts` (chữ ký `(value, locale = "vi")`) + script `check-i18n.mjs`; `fe` chuyển chuỗi shell/menu (`menu.ts` mang **khoá**)/đăng nhập/trang chủ.
- **Không** đụng `middleware.ts`, **không** thêm công tắc ngôn ngữ (`D-346`), **không** đổi route/URL/selector, **`vi` 0 pixel** (ảnh `en` E1/E2 chỉ tạo ở `U43-3`).
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` exit 0 (đã XANH ở N129).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp43-i18n` cắt từ `origin/tich-hop/ui` @ `7e0fbdb`; feature commit **`1bd9f2f`** (6 tệp, docs-only) + commit đóng phiên (handover + `agents/state/**` + `docs/agents/bang-phien-ui-1.md`) — **SHA cuối ở câu trả lời / `git log -1`**.
- **Chưa** FF lên `tich-hop/ui` (U1 chỉ thiết kế; FF thực hiện ở hàng `U43-4` (`dong-wp`) khi G6 xanh, theo phương án B). Nhánh WP **đã push** `origin` sau commit đóng phiên.
- **Không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N129`): `ux` ×3 lượt (viết spec; áp 6 lệch từ `arch`; áp 6 P2 + 4 P3 DOCREV; thêm `D-347`) · `arch` ×3 lượt (viết §6.4 — **chạm trần 30 lượt**, lượt 2 giao báo cáo + vá 1 dòng `e2e/support`; lượt 3 vá 3 chỗ + thêm `D-347`) · `docrev` ×2 (vòng 1 `DOC-CHANGES 0/6/6`; vòng 2 `DOC-OK 0/0/2`) · `decider` ×1 (`D-347`). Hook báo "thiếu khối JSON cuối" cho `ux`/`docrev` = **dương tính giả đã biết** (khối JSON vẫn có trong hand-back) — đúng như `N128`. `git status` cuối: chỉ `docs/**` + `agents/state/**`; 0 tệp ngoài vùng; 0 migration.

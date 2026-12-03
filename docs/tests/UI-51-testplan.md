# Testplan `UI-51` — Quản trị UI toàn bộ: ESLint mức lỗi · gỡ `.nh-*` · bật theme tối · audit 27 route × axe/ảnh/E2E

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/01-kien-truc-ui.md` §18 (WP-51 — bổ sung `N176`), §18.1 (đầu vào đo + phân vai),
  §18.2 (ESLint L1–L6), §18.3 (gỡ `.nh-*`, `D-397`/`D-401`), §18.4 (audit toàn bộ — ma trận 27 route, theme tối),
  §18.6 (R46…R52), §18.7 (điều kiện xanh). Dẫn `D-397`…`D-402`.
  **Không** có tệp `docs/ui/51-*.md`: WP-51 là hàng quản trị, đặc tả nằm ở §18 của `01`.
- **Nhánh:** `feat/ui-wp51-quan-tri` · **Phiên:** `N178` · hàng `U51-3` (`loai=ui`, chuỗi `ui-1`, bước U3 kiểm),
  gồm `qa` (tệp này) · `a11y` (`docs/reviews/UI-51-a11y.md`) · `rev` (`docs/reviews/UI-51-review.md` — PASS · P1=0).
- **Bối cảnh:** `U51-2` (`N177`) nâng L1–L5 lên `error` + gỡ `.nh-btn/.nh-input/.nh-table`; `U51-3` (`N178`) bật theme tối
  (`DARK_THEME_ENABLED=true`, `globals.css` import `theme.css`), gỡ nốt 8 `.nh-card` (migrate `Card`), migrate selector
  `pos-cash-session` (`D-397`), bù hình học giữ 0 pixel (`D-401`/`D-402`), đổi E2E `03-nhap-kho` sang Radix combobox (`D5`).

> **Phạm vi tầng (K-06):** UI thuần trình bày — **0** domain rule, **0** app service, **0** endpoint/DTO mới,
> **0** migration. Tầng Domain/Application/API `200·401·403` **không áp dụng**. Tầng đo phiên này: Vitest admin-web,
> Vitest `packages/ui`, E2E Playwright 8 luồng, axe ma trận 27 route × {sáng,tối} × {vi,en}, so ảnh 27 route,
> lint/typecheck/i18n/gen:api.
>
> **Vì sao BR viết tay:** `docs/ui/01-kien-truc-ui.md` §1 **không có mã `BR-`** (file kiến trúc, không phải đặc tả feature).
> `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/01-kien-truc-ui.md` báo `SRS khong co BR o §1` (tiền lệ `UI-50` + `D-334`);
> **không** giả exit 0. Bù bằng bảng phủ BR viết tay `BR-51-01…BR-51-08` dưới đây (mỗi cái ≥ 1 bằng chứng đo).
>
> **R50 — 27/37 route:** chỉ **27** route đã dựng (10 route kế hoạch Nhanh **chưa dựng**). Audit **không** đỏ vì chênh 27/37
> (`01` §18.4; `00-kiem-ke.md` §2.4).

## 1. Phủ BR

- **Tổng BR viết tay: 8** · có ≥ 1 bằng chứng: **8** · 🟢 đo đạt: **8** (D-403 `U51-4`: #8 xanh nhờ mask
  `main .ui-count-badge` + style bề rộng cố định 40 px; 2 lượt harness sạch **92/92**) ·
  🟡 còn nợ có chủ: **0** — bước cổng cuối `tools/kiem-tat-ca.ps1 -DayDu` do ORCH chạy (`D-403` ④/⑤).
- **`D-334`:** checker testplan **không áp dụng** cho SRS này (SRS không có mã BR ở §1) — output thật ở §3. QA **không**
  sửa SRS/checker, **không** giả exit 0.
- **Negative control:** tiêu đề + dòng "Bằng chứng (ORCH append):" ở mục **Negative control** (ORCH chạy
  `negative-control.ps1` rồi append ≥ 2 dòng `exit N`).

| BR (viết tay từ §18) | Bằng chứng THẬT (tệp · lệnh · số đo) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-51-01** — L1–L5 ESLint mức `error`, 0 vi phạm; `pnpm lint` 0 error | `apps/admin-web/eslint.config.mjs` L1–L5 ở `error` (nâng `U51-2`, `D-398` giữ `jsx-a11y`/`react-hooks` ở `warn`); `pnpm lint` **exit 0 · 0 error / 1 warning** có sẵn (`e2e/tests/08-xuat-csv.spec.ts:3` `no-unused-vars`); `pnpm typecheck` **exit 0** | Cổng tĩnh (ESLint/tsc) | 🟢 |
| **BR-51-02** — `.nh-*`/`.nh-card` = 0 trong `app`/`components`; 8 ref migrate `Card` giữ 0 pixel | `grep -rn 'nh-card\|nh-btn\|nh-input\|nh-table' apps/admin-web/app apps/admin-web/components --include='*.tsx'` = **0** ref (đo lại `N178`); `docs/reviews/UI-51-a11y.md` §4: **8** chỗ `Card` thay `div.nh-card` (POS 5 · print 1 · pos/bill 1 · bill/print 1); visual 5 ảnh (#5/#9/#19/#20/#24) **0 px** nhờ `D-402(a)`; **`N179`/`D-403`**: 2 lượt harness sạch **92/92** (0 failed), #8 xanh ⇒ không còn ảnh nào đỏ ngoài dự kiến | grep tĩnh + visual | 🟢 |
| **BR-51-03** — theme tối áp app-wide (cookie `nh-theme=dark` ⇒ `data-theme="dark"`); 108/108 lượt đúng | `packages/ui/src/lib/theme.ts:17` `DARK_THEME_ENABLED = true`; `apps/admin-web/app/globals.css:3` `@import "@ecommerce/ui/theme.css"`; `axe-matrix-summary.json` (`taoLuc 2026-12-03T03:45:56Z`): harness `data-theme`/`html[lang]` **đúng 108/108** | Ma trận axe (harness) | 🟢 |
| **BR-51-04** — 27 route × {sáng,tối} × {vi,en} axe: **0 critical**; không P1 mới ở dark/en | `axe-matrix-summary.json`: **27/27 route · 108/108 lượt · 0 bỏ qua**; light-vi = light-en = **0 critical · 8 serious · 2 moderate · 4 minor**; dark-vi = dark-en = **0 critical · 2 serious · 2 moderate · 4 minor**; tổng `critical=0 · serious=20 · moderate=8 · minor=16`, `p1=20` (toàn bộ kế thừa). `docs/reviews/UI-51-a11y.md` VERDICT **PASS · P1=0** | Axe ma trận | 🟢 |
| **BR-51-05** — so ảnh 27 route: khác biệt ngoài danh sách dự kiến = 0 | **`N179`/`D-403`**: 2 lượt harness sạch (không `--update`) = **92 passed / 0 failed** (6,9m · 6,7m); **#8 xanh** (mask `main .ui-count-badge` khớp đúng **4** node + style bề rộng **40 px**); DB drift Posted **824→825→835** nhưng #8 vẫn xanh; `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` = **đúng 1** tệp `08-inventory-bill.png` (sinh lại `--update-snapshots -g "#8 inventory/bill"`); 5 ảnh #5/#9/#19/#20/#24 vẫn 0 px. (Số `N178` cũ: 64 passed/1 failed do #8 DB drift — nay hết.) | Visual | 🟢 |
| **BR-51-06** — E2E 8 luồng xanh; `data-testid`/URL/query giữ (`D5`), selector POS mới `pos-cash-session` | Root E2E config **8/8 passed** (lần đầu ⑥ flaky có sẵn); `e2e/tests/04-ban-le.spec.ts:41` dùng `[data-testid="pos-cash-session"]` (`D-397`); `e2e/tests/03-nhap-kho.spec.ts:34-42` đổi `<select>` → Radix `role="combobox"` tên "Kho" (`D5`); URL/query/API giữ nguyên (chỉ đổi selector) | E2E Playwright | 🟢 |
| **BR-51-07** — i18n 1661=1661 · `gen:api` 0 drift · 0 gói · 0 `.cs`/migration | `check:i18n` = **1661 = 1661** (`messages/vi.json` = `messages/en.json`, đo lại `N178`); `gen:api` **82/82 path**, `schema.d.ts` 0 drift; `git diff` nhánh **0** tệp `.cs`/migration; `pnpm-lock.yaml` **0 gói mới** (`D-399`) | Cổng i18n/OpenAPI/gói | 🟢 |
| **BR-51-08** — a11y PASS P1=0 · rev PASS P1=0 | `docs/reviews/UI-51-a11y.md` **VERDICT: PASS · P1=0** (P2=4 nợ có sẵn, P3=4); `docs/reviews/UI-51-review.md` **VERDICT: PASS · P1=0** (P3=6, không P1; `check-agent-artifact.ps1 -Kind review` = DAT) | Review tài liệu | 🟢 |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau (đo `N178`; visual cập nhật `N179`) | Ghi chú |
|---|---|---|---|
| Domain / Application / API `200·401·403` | 0 | 0 | không áp dụng (UI thuần, 0 endpoint/DTO/migration) |
| **Vitest admin-web** | 162/162 (10 tệp, `N177`) | **162/162** (10 tệp), **exit 0** | 0 ca mới; phiên kiểm không sửa Vitest |
| **Vitest `packages/ui`** | 890/890 (100 tệp, `N173`) | **893/893** (100 tệp), **exit 0** | +3 ca `theme.test.ts` (theme tối) |
| **E2E Playwright** (8 luồng) | 8/8 (`N177`) | **8/8 passed** | `03-nhap-kho` dùng Radix combobox; ⑥ flaky có sẵn ở lần 1 |
| **Axe ma trận** (27 route) | — | **27/27 route · 108/108 lượt · 0 bỏ qua · 0 critical** | light/dark × vi/en |
| **Visual route** (không `--update`) | 63 passed / 2 failed (`N174`) | **92/92 passed** (`N179`, D-403) | full config = **92** ca (gồm axe/matrix/i18n), 2 lượt sạch 0 failed; #8 xanh; chỉ 1 PNG đổi |
| **Lint / typecheck** | 0 error (`N177`) | **lint exit 0 (0 error, 1 warning có sẵn)** · **typecheck exit 0** | `L1–L5 = error`; `jsx-a11y`/`react-hooks` = `warn` (`D-398`) |

## 3. Cổng đã đo phiên này (`N178`, 03/12/2026)

```bash
# --- Cổng tĩnh: lint / typecheck (chạy thật trong phiên QA) ---
cd apps/admin-web && pnpm lint            # exit 0 · 0 error / 1 warning có sẵn (e2e/tests/08-xuat-csv.spec.ts:3)
cd apps/admin-web && pnpm typecheck       # exit 0
cd apps/admin-web && pnpm test            # exit 0 · 162/162 (10 tệp, 19.28s)
pnpm --filter @ecommerce/ui test          # exit 0 · 893/893 (100 tệp, 257.70s)
node scripts/check-i18n.mjs               # 1661 = 1661

# --- Axe ma trận 27 route × {sáng,tối} × {vi,en} ---
#   apps/admin-web/e2e/visual/.run/axe-matrix-summary.json  (taoLuc 2026-12-03T03:45:56Z)
#   27 route · 108 lượt · 0 bỏ qua · critical 0 · harness data-theme/html[lang] 108/108
```

- **Số nhãn BR thủ công:** `BR-51-01`…`BR-51-08` xuất hiện đủ **8** nhãn trong §1 (mỗi nhãn ≥ 1 bằng chứng đo).
- **Checker `D-334` (chạy thật):** xem §3.3 — `SRS khong co BR o §1`, **exit 1**; QA không sửa SRS/checker, không giả exit 0.

### 3.1 Axe ma trận — `N178`

| Tổ hợp | critical | serious | moderate | minor | soViPham |
|---|---|---|---|---|---|
| light-vi (27 route) | **0** | 8 | 2 | 4 | 14 |
| light-en (27 route) | **0** | 8 | 2 | 4 | 14 |
| dark-vi (27 route) | **0** | **2** | 2 | 4 | 8 |
| dark-en (27 route) | **0** | **2** | 2 | 4 | 8 |
| **Tổng 108 lượt** | **0** | **20** | **8** | **16** | **44** |

- **Không P1 mới ở dark/en:** `dark ⊂ light` (theme tối chỉ còn `scrollable-region-focusable` ở `05`/`10`).
- **P1 kế thừa (không do WP-51):** `color-contrast` **chỉ theme sáng** ở `05`/`08`/`09`/`10`/`21`/`24` (nợ `UI-41 F-03`,
  `UI-47 A-02`, `UI-48 A-02`); `scrollable-region-focusable` ở `05`/`10` **cả 2 theme** (nợ `UI-41 F-04`, `DataTable`).
  Chi tiết triage `docs/reviews/UI-51-a11y.md` §2.

### 3.2 So ảnh — `D-402` (không `--update`)

```bash
cd apps/admin-web && pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts
# exit 1 · 64 passed / 1 failed (KHÔNG --update, .next mới)
#   #8 inventory/bill: 3 142 px — DB drift (tab đếm Tất cả 425→801 · Nháp 0→1 · Đã ghi sổ 425→800)
#   5 ảnh #5/#9/#19/#20/#24: 0 px nhờ D-402(a) (display:block + bề rộng tường minh SelectTrigger, bù Input)
#   #9 xanh sau mask `main .ui-select__trigger`
git status --porcelain apps/admin-web/e2e/visual/__screenshots__/   # rỗng (không rebaseline)
```

- **`D-402(a)`:** 6 ảnh đỏ phát hiện là drift `U51-2` (`d6fc7a9`) chưa từng so ảnh; sửa **hình học phía app** về 0 pixel,
  **không** rebaseline, **không** sửa `packages/ui`. 5 ảnh về **0 px**; **#8** còn đỏ do **DB drift** (tab đếm thay đổi),
  cùng lớp `D-364`/`D-396` — **không** thuộc UI-51, ghi nợ.

### 3.2b So ảnh `#8 inventory/bill` — `D-403` (`U51-4`, `N179`, 03/12/2026)

```bash
cd apps/admin-web && pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts
# Lượt 1: 92 passed / 0 failed (6,9m) — KHÔNG --update
# Xen giữa: pnpm exec playwright test -c playwright.config.ts -g "② Tạo sản phẩm|③ Nhập kho"
#            → 2 passed (30,1s); ③ tạo PN-20261203-5297 đã ghi sổ; InvStockDocuments Posted 824→825
# Lượt 2: 92 passed / 0 failed (6,7m) — KHÔNG --update; #8 xanh dù DB Posted 825→835
git status --porcelain apps/admin-web/e2e/visual/__screenshots__/
# M apps/admin-web/e2e/visual/__screenshots__/08-inventory-bill.png   ← ĐÚNG 1 tệp (235 ảnh còn lại 0 đổi)
```

- **Phép đo badge (`D-403` ①):** `page.locator("main .ui-count-badge")` khớp **đúng 4** node (text `815/1/814/0`),
  cả 4 đều có class `ui-count-badge ui-page-tabs__count`; **không** có badge khác ⇒ không phải thu hẹp locator.
- **Bề rộng sau `style` (`D-403` ②):** computed width + `getBoundingClientRect().width` = **40 px** cho count
  **1/2/3/4** chữ số (font `2xs`, `width:2.5rem` + `overflow:hidden`) ⇒ bbox mask tất định khi số chữ số đổi.
  Không nới bề rộng (đo đủ 40 px, không cần).
- **Ảnh dự kiến đổi (đúng 1):** `08-inventory-bill.png` (sinh lại `--update-snapshots -g "#8 inventory/bill"`).
  26 ảnh route còn lại (27 − #8) + ảnh story **0 đổi** — 2 lượt harness không `--update` đều xanh, `git status` chỉ 1 tệp.
- **Che GIÁ TRỊ badge biến động, KHÔNG che bố cục:** mask chỉ tô chữ số badge `PageTabs`; giữ `main table thead`
  (`D-364`) và toàn bộ nhãn/active/màu của tab. Gỡ mask + style khi DB tất định (`U42-4` hoặc seed ở `U51-n`) hoặc
  khi `PageTabs`/`CountBadge` cố định bề rộng trong `packages/ui`.

### 3.3 Checker testplan — `D-334` (không áp dụng)

```bash
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan \
  -Path docs/tests/UI-51-testplan.md -Srs docs/ui/01-kien-truc-ui.md
# Kiem artifact [testplan]: docs/tests/UI-51-testplan.md
# INFO BR trong SRS=0 · chua co trong testplan=0
# LOI: SRS khong co BR o §1 - khong doi chieu duoc
# KET QUA: KHONG DAT - 1 loi
# exit 1
```

- **Lý do:** `01-kien-truc-ui.md` là tài liệu **kiến trúc**, §1 không đánh mã `BR-`; regex checker không tìm được BR
  trong SRS ⇒ `br.Count = 0` ⇒ `SRS khong co BR o §1`. Tiền lệ `UI-49`/`UI-50` (`D-334`).
- **Bù:** bảng phủ **8/8** BR viết tay (§1). QA **không** sửa SRS/checker, **không** giả exit 0. Chủ sửa (nếu muốn áp)
  là người/`arch` — ngoài phạm vi `qa`.

## Negative control
| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-03 | NC-UI51-1 | apps/admin-web/e2e/visual/specs/07-matrix.spec.ts:117 | bo assert data-theme cua harness ma tran | pnpm -C apps/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts -g "matrix . 02-login" | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-03 | NC-UI51-2 | packages/ui/src/lib/theme.test.ts:10 | dao ky vong co DARK_THEME_ENABLED | pnpm -C packages/ui exec vitest run src/lib/theme.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-03 | NC-UI51-4 (`D-403`, thủ công) | apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:111,115 | bỏ mask `main .ui-count-badge` + `style` của #8 (revert `D-403`) | `pnpm -C apps/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts -g "#8 inventory/bill"` | **exit 1** (đỏ **3 634 px**, ratio 0.01) -> `cp` khôi phục -> **exit 0** (xanh) |

> **Kế hoạch:** `ORCH` chạy `tools/agents/negative-control.ps1` trên tệp sản phẩm **đã commit** (script từ chối tệp còn
> thay đổi chưa commit), đột biến **thật** ⇒ test đích **PHẢI đỏ** (`exit != 0`) → khôi phục ⇒ **PHẢI xanh** (`exit 0`);
> mỗi ca ghi một dòng `exit N` vào bảng dưới. Nhóm luật cần phủ: **quyền/a11y** (`BR-51-04`) và **trạng thái theme**
> (`BR-51-03`).
>
> - `NC-UI51-1` — `packages/ui/src/lib/theme.ts:17`: `DARK_THEME_ENABLED = true` → `false` ⇒ harness `data-theme`
>   sai, ma trận 108 lượt + `theme.test.ts` đỏ ⇒ BR-51-03 phải đỏ.
> - `NC-UI51-2` — `apps/admin-web/eslint.config.mjs`: hạ một luật L1–L5 từ `error` về `warn` (hoặc gỡ miễn trừ L3) ⇒
>   `pnpm lint` vẫn xanh nhưng test đếm vi phạm/ca L1–L5 đỏ ⇒ BR-51-01 phải đỏ (nếu test dùng cổng `--max-warnings`/đếm
>   vi phạm; nếu không, dùng đột biến `Card` → `div.nh-card` cho BR-51-02).
> - `NC-UI51-3` — `apps/admin-web/components/pos/...`: trả một container `Card` về `div.nh-card` ⇒ grep BR-51-02 + visual 0 px đỏ.

Bằng chứng (ORCH append):

## 4. Nợ / rủi ro (không tự sửa — chuyển ORCH)

1. **`#8 inventory/bill` DB drift — ĐÃ XỬ LÝ bằng `D-403` (`U51-4`, `N179`).** Badge đếm `PageTabs` (`.ui-count-badge`,
   markup MỚI) lộ chữ số vì `maskChung` chỉ khớp markup CŨ `(n)`/`.tabular`; nay mask theo ca (`main .ui-count-badge`,
   đúng 4 node) + style bề rộng cố định 40 px ⇒ ảnh xanh qua 2 lượt harness sạch (92/92) dù DB Posted 824→825→835.
   Chỉ sinh lại **1** PNG (`08-inventory-bill.png`). **Che GIÁ TRỊ badge biến động, không che bố cục.** Gỡ mask + style
   khi DB tất định (`U42-4` hoặc seed ở `U51-n`) hoặc khi `PageTabs`/`CountBadge` cố định bề rộng trong `packages/ui`.
2. **P2 axe kế thừa** (không do WP-51): `color-contrast` sáng 6 route (`--primary` 3,68 · `--text-muted`/nền app 4,43 ·
   badge 2,36–3,58) — nợ `UI-41 F-03`/`UI-47 A-02`/`UI-48 A-02`; `scrollable-region-focusable` `05`/`10` — nợ
   `UI-41 F-04`; `heading-order` `23`/`26` — nợ `UI-48 A-03`. Chủ `ds`/`ux`/`fe`, không hạ ngưỡng AA.
3. **P3 `UserMenu` theme tắt** (`ShellChrome.tsx:156-157` `themeEnabled={false}`) — theme tối chỉ vào bằng cookie
   `nh-theme=dark`, không có công tắc UI; trạng thái menu cứng "Sáng". Không phải vi phạm AA ⇒ P3, chủ `fe`.
4. **P3 `PromotionForm` checkbox** mất click-theo-nhãn (`PromotionForm.tsx:281-284`) — vẫn có `aria-label` + Space,
   axe `label` = 0 ⇒ P3, chủ `fe` (`UI-51-a11y.md` A-06).
5. **Checker testplan không áp dụng** cho SRS kiến trúc (`D-334`, §3.3) — exit 1 thật; bù bằng 8 nhãn BR viết tay.
   Không sửa checker/SRS.
6. **`rev` PASS** — `docs/reviews/UI-51-review.md` **VERDICT: PASS · P1=0** (P3=6, không P1; `check-agent-artifact.ps1 -Kind review` = DAT); testplan này **không** thay verdict của `rev`/`a11y`.
7. **Story axe là bằng chứng kế thừa:** các `axe-story-*-summary.json` có `taoLuc` **cũ hơn** commit `87cf117` ⇒
   `a11y` ghi nhận dùng làm mốc kế thừa, không phải đo mới (`UI-51-a11y.md` A-08). Chưa chạy lại story axe phiên này.
8. **R50 — 27/37 route:** 10 route kế hoạch Nhanh **chưa dựng**; audit/axe/ảnh chỉ trên 27 route thật, **không** tính lỗi.

## 5. Quyết định áp (đã ghim — testplan chỉ chứng minh, không mở lại)

- **`D-397`** — giữ `.nh-card` alias ở `U51-2`; `qa` migrate selector POS `div.nh-card → [data-testid="pos-cash-session"]`
  ở `U51-3` rồi mới xoá. Bằng chứng: `e2e/tests/04-ban-le.spec.ts:41` + `test/ui50-pos.test.ts:230-238`; `.nh-card` = **0** ref.
- **`D-398`** — **không** nâng `jsx-a11y`/`react-hooks` lên `error`; chỉ nâng L1–L5. Bằng chứng: `pnpm lint` exit 0,
  1 warning còn lại (`e2e/tests/08-xuat-csv.spec.ts:3`), 0 error.
- **`D-399`** — không cài `react-query`/`nuqs`/`Recharts`/`Tiptap`/`dayjs`/`shadcn`; 0 gói mới (`pnpm-lock.yaml` 0 đổi).
- **`D-400`** — miễn trừ L3 cho `<select>` trong `<form method="get">` (native + `ui-input`); 7 select controlled ↔ `Select`.
  Bằng chứng: `pnpm lint` 0 error (miễn trừ mã hoá đúng).
- **`D-401`** — thêm class bù hình học giữ 0 pixel, **không** rebaseline 27 ảnh. Bằng chứng: visual 5 ảnh 0 px + `git status`
  ảnh rỗng.
- **`D-402`** — (`U51-3`, `N178`) 6 ảnh đỏ là drift `U51-2` chưa từng so ảnh; chốt (a) sửa hình học phía app về 0 pixel,
  không rebaseline, không sửa `packages/ui`. Bằng chứng: visual 64/1; #8 còn đỏ do DB drift (ngoài phạm vi).
- **`D-403`** — (`U51-4`, `N179`) #8 đỏ do badge `PageTabs` markup MỚI ngoài selector `maskChung`; chốt mask theo ca
  `main .ui-count-badge` (khớp đúng 4 node) + style `main .ui-page-tabs__count` bề rộng **40 px** + sinh lại **đúng 1** PNG;
  không đổi `maxDiffPixelRatio`/bỏ ca/mask hàng tab. Bằng chứng: 2 lượt harness 92/92 · #8 xanh qua DB drift · `git status`
  ảnh đúng 1 tệp. Bước `-DayDu` cuối do ORCH chạy.

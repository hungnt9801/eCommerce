# Testplan `UI-50` — POS: bán lẻ tại quầy · DS hoá đơn bán lẻ · trả hàng + mẫu trang `Templates/POS`

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/10-pos.md` — §1.2 (3 route + 3 component + 7 tệp tách + `Templates/POS`),
  §1.4 **BR-01…BR-24**, §1.5 (`D-387`…`D-391`, `D-392`), §4.1 (ma trận phím), §4.5 (selector X4), §7 (3 ảnh route
  + 4 ảnh story), §8.3 (bàn giao `U50-4`).
- **Nhánh:** `feat/ui-wp50-pos` · **Phiên:** `N174` · hàng `U50-4` (`loai=ui`, chuỗi `ui-1`, bước U3 kiểm),
  **lượt 1/2** của `qa`. Lượt 1: testplan + test Vitest/node + negative control thật. Lượt 2: ảnh route/story,
  axe, E2E 8 luồng, BR-10 p95, BR-11 1280×800, BR-22 1024, `kiem-tat-ca`.
- **Bối cảnh `N173` (`U50-3`):** `ds` thêm `rowProps`/`showRowNumber` + `Templates/POS` (4 story + `Narrow`);
  `fe` chuyển 3 màn POS sang `Tabs`/`EditableGrid`/`AlertDialog`, `Ctrl+Enter` (`D-391`), i18n `common.pos.*`.
  Test admin-web trước phiên: **121/121** (9 tệp); `packages/ui` **890/890** (100 tệp, đo `N173`).
- **Phạm vi QA lượt này:** `docs/tests/UI-50-testplan.md` + `apps/admin-web/test/ui50-pos.test.ts` (**40 ca**).
  **Không** sửa mã sản phẩm; không chạy visual/Playwright/E2E/build/`kiem-tat-ca`.

> **Phạm vi tầng (K-06):** UI thuần trình bày — **0** domain rule, **0** app service, **0** endpoint/DTO mới,
> **0** migration. Tầng Domain/Application/API `200·401·403` **không áp dụng**. Tầng đo lượt này: Vitest
> admin-web (**121 → 161 ca**, +40), `packages/ui` không đổi mã (test cũ 890/100 — không chạy lại phiên này).
> Tầng đo lượt 2: Playwright E2E (8 luồng), visual (3 route + 4 story), axe (3 route sáng + story 2 theme),
> màn hẹp 1024, bundle.
>
> **Vì sao nhiều BR còn 🟡:** `apps/admin-web` chạy Vitest `environment: "node"` (xem `vitest.config.ts`:
> `include: ["test/**/*.test.ts", "lib/**/*.test.ts"]`, không jsdom). Test **hành vi bàn phím/DOM thật**
> (F1…F10, `Ctrl+Enter`, `ArrowRight`, focus trap, p95, scrollWidth) **không** chạy được ở tầng này ⇒ thuộc
> lượt 2 (Playwright). Lượt này phủ bằng **đọc mã + SSR** (`renderToStaticMarkup`) và **không bịa số đo**.

## 1. Phủ BR

- **Tổng BR: 24** · có ≥ 1 ca trong testplan: **24** · 🟢 đo đạt: **9** (BR-01, 03, 04, 10, 11, 12, 15, 20, 22) ·
  🔴 đo KHÔNG đạt: **0** · 🟡 còn điểm ảnh/axe/DB: **15** (BR-23 giữ 🟡 vì #18/#27 DB drift).
- **Lưu ý `D-334`:** `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/10-pos.md` **đỏ** vì SRS đánh BR
  kiểu `- **BR-01 (Phạm vi).**` nên regex `**BR-NN**` của checker không khớp (UI-49 cũng đỏ y vậy). Bù bằng
  bằng chứng tay: 24 nhãn BR trong tệp này (xem §3). **Không** giả exit 0.
- **Negative control:** bằng chứng `exit` thật ở mục **Negative control** dưới (3 ca, script tự ghi).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** (đúng 3 route + 3 component + 7 tệp terminal + `Templates/POS`) | `test/ui50-pos.test.ts` nhóm `BR-01` **3 ca**: 3 route/3 component/7 tệp tồn tại · `terminal/` đúng 7 tệp (0 tệp lạ) · story+test mẫu trang tồn tại + `PosTerminal` import đủ 7 khối | Vitest tĩnh | 🟢 |
| **BR-02** (tách = 0 px, 0 hành vi; `PosTerminal` ≤ **160** dòng — `D-394`) | `BR-02` **2 ca**: `PosTerminal` không định nghĩa lại `Row`/panel, không có `TotalsRow.tsx`, `Row` ở `PaymentPanel` · **`D-394`**: `PosTerminal.tsx` = **149** dòng **≤ 160** (đo 03/12/2026; mốc ≤120 là lịch sử `U50-2`), 7 tệp terminal còn đủ, **đúng 1** effect `keydown`. Ảnh 12/13/14 **0 px ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-03** (giữ URL/query/API/pageSize) | `BR-03` **5 ca**: bill (`warehouseId`, warehouse, sessions/current) · list (`PAGE_SIZE=30`, `skipCount`/`maxResultCount`, 5 filter, endpoint, void) · return (`maxResultCount=20`, 3 lời gọi) · tìm/quét `pageSize=8` + lookup barcode + khách `maxResultCount=6` + mở/kết ca · `thanhPayload` 0 `totalPayment/paidAmount/debtAmount` + `Idempotency-Key` | Vitest tĩnh + hàm thật | 🟢 |
| **BR-04** (giữ selector E2E) | `BR-04` **2 ca** tĩnh (đủ `data-pos-dong|tab|tab-active|tab-moi|dong-bo` + `nh-card`; chuỗi E2E còn nguyên `vi.json`). **2c:** E2E ④/⑤/⑦ **xanh** sau khi QA sửa selector theo D5 — `04-ban-le` dùng `getByLabel(/^SL dòng/)` (fallback `input[inputmode="decimal"]`), `07-ket-ca` dùng `getByRole("spinbutton", { name: "Tiền bàn giao" })`. ⑥ flaky có sẵn (badge), xem §5 | Vitest tĩnh + E2E | 🟢 |
| **BR-05** (F1/F3/F4/F6/F8/F9/F10) | `BR-05` **1 ca**: đủ 7 `case "F1"…"F10"`, `preventDefault`, focus đúng ref, `luu(e.key==="F10")`. **Bắn `keydown` thật ⇒ lượt 2** (node, không DOM) | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-06** (phạm vi phím + chống bấm lặp, `D-391`) | `BR-06` **2 ca**: `e.key==="Enter" && e.ctrlKey && !e.altKey && !e.metaKey` + `luu(e.shiftKey)` + `if (e.ctrlKey‖e.altKey‖e.metaKey) return` + `isContentEditable` · 2 guard `saving` + `dangLuu` Set. **Bấm 2 lần ⇒ 1 fetch ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-07** (quét 3 chế độ, `D-387`) | `BR-07` **1 ca**: `scan/search/quantity`, `ToggleGroup`, `aria-label={t("search.mode")}`, `cheDo !== "search"` bỏ nhánh barcode. **Playwright quét barcode thật ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-08** (quét trùng ⇒ SL + 1) | `BR-08` **1 ca**: `findIndex`, `quantity: d.quantity + sl`, Enter chọn `chiSoChon ?? [0]`. **Playwright quét 2 lần ⇒ 1 dòng SL 2 ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-09** (đa tab + F5 không mất) | `BR-09` **1 ca**: `posBills`/`posOutbox`, sắp `taoLuc`, đóng tab cuối tạo tab mới, IndexedDB lỗi ⇒ `loiHeThong` + `finally setDangTai(false)`. **F5 Playwright ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-10** (mở tab p95 < 100 ms) | `BR-10` **1 ca** tĩnh (`setTabs` trước `void luuTab`); **đo thật 2c:** 3 warm + **20 lần** `performance.mark/measure` → **p95 = 14,9 ms** (min 12,2 · median 14,05 · max 15,7), **0 lời gọi mạng** ⇒ đạt. Số ở `e2e/visual/.run/pos-do-luong-BR-10.json` | Vitest + Playwright đo | 🟢 |
| **BR-11** (toàn màn hình `D-388`) | `BR-11` **3 ca** tĩnh OK (root 708 px + `overflow:hidden`; cột giỏ `overflow-y:auto` + `min-height:0`; tab ngoài vùng cuộn; `ShellChrome` **chỉ** bật `fillViewport` khi `pathname === \`/${business}/pos/bill\``, không `pos/bill/list`; `AppShell` mặc định `false`). **Đo 2c:** `scrollHeight = clientHeight = 800`, `body = 800` (D-395 `fillViewport` clamp); `main` 968 nhưng `overflow:hidden`; không tràn ngang (1280 = 1280) ⇒ **đạt** | Vitest + Playwright đo | 🟢 |
| **BR-12** (đa phương thức + ghi công nợ) | `BR-12` **1 ca**: `tinhTam` thật — thừa 470.000/nợ 0 và thừa 0/nợ 20.000 (loại trừ) · `conNo ⇒ FormField hạn thanh toán` · `payments[]` thêm dòng. Ca `tinhTam` cũ: `test/pos.test.ts` 6 ca (giữ nguyên) | Vitest hành vi | 🟢 |
| **BR-13** (CK chỉ 1 trong 2) | `BR-13` **1 ca**: `coCkDong = lines.some(discountAmount>0)` ⇒ `disabled={coCkDong}` + `discount.lineLocked`; `coCkBill = discountAmount>0` ⇒ `readOnly: coCkBill` + `discount.billLocked`. **Playwright nhập cả hai ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-14** (offline outbox idempotent) | `BR-14` **1 ca**: `dayVaoOutbox`/`xoaOutbox`, nhánh `status>=500`, `Idempotency-Key = clientBillId`, `eCommerce:Pos:0026` ⇒ xoá. **Playwright offline ⇒ badge `Đồng bộ 1` ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-15** (A-02 — tab ngữ nghĩa `tab`) | `BR-15` **2 ca**: `Tabs/TabsList/TabsTrigger` + `forceMount className="hidden"` + `data-pos-tab(-active)` trên trigger + 0 `role="tab"` tự khai · **SSR**: 3 trigger `role="tab"`, mọi `aria-controls` trỏ tới `id` có thật, đúng 1 active. **Vòng 3:** axe route `12-pos-bill` = **0/0/0/0** (A-01 vá: `IconButton` ngoài `tablist`); `ArrowRight` có ca `Tabs.test.tsx` (a11y) | Vitest + SSR + axe | 🟢 |
| **BR-16** (A-05 — ô giỏ có nhãn) | `BR-16` **1 ca**: `labels.cell(cột, dòng)`, `rowLabel`, `quantity/money`, `enterCreatesRow=false`, `minRows=0`, `rowProps data-pos-dong`, giỏ rỗng do app. Ca pattern thật (nhãn/`tfoot`/rowProps) ở `packages/ui/src/patterns/EditableGrid/EditableGrid.test.tsx` (đã có). **axe ⇒ lượt 2** | Vitest tĩnh + gói UI | 🟡 |
| **BR-17** (A-03 + A-07 — nhãn thanh toán, dialog huỷ) | `BR-17` **1 ca**: `window.prompt` = **0**; `AlertDialog` + `Textarea` `aria-label` lý do + `role="alert"` + `if (dangGui) return` + ẩn khi `daHuy||caDaKet`; nhãn `payment.method/amount`, `htmlFor` chiết khấu. **Vòng 3:** A-03 `aria-keyshortcuts` F8/F9/F10, A-04 `Escape` đóng gợi ý khách; **focus trap/Esc/trả focus** có ca `AlertDialog.test.tsx` (a11y), chưa có Playwright riêng | Vitest tĩnh + a11y | 🟡 |
| **BR-18** (Esc/Tab/mũi tên/focus) | `BR-18` **1 ca**: `EditableGrid` Enter/ArrowUp/ArrowDown/Escape + **0** `role="grid"` (sau bỏ comment); ca bấm phím thật có ở `EditableGrid.test.tsx` (gói UI); `Tabs` dùng Radix (`activationMode`). **Ma trận phím Playwright ⇒ lượt 2/a11y** | Vitest tĩnh + gói UI | 🟡 |
| **BR-19** (i18n) | `BR-19` **3 ca** (`D-394`): `vi = en` (**1661 = 1661**), 6 namespace, **180** khoá `common.pos.*` · **3 route** + 3 component + 7 khối qua `common.pos.*` · **0 ký tự Việt ngoài comment** trong 3 route + 3 component (không ngoại lệ) · `noWarehouse.title/hint/inventoryLink` + `list.networkError` có ở **cả** `vi` và `en`. `check:i18n`/`axe` ⇒ lượt 2 | Vitest tĩnh | 🟡 |
| **BR-20** (token + AA, không hex) | `BR-20` **1 ca**: **0** hex/rgb trong 6 tệp phạm vi + 7 tệp terminal (sau bỏ comment). **Vòng 3:** axe route `12/13/14` = **0/0/0/0**; A-02 đổi `--text-muted-strong` (7,06 trên `--surface-app`, đo ở `UI-50-a11y.md` §5) ⇒ hết 4 node `color-contrast`. `pnpm contrast` không chạy trong vai QA | Vitest + axe | 🟢 |
| **BR-21** (ba trạng thái — X3) | `BR-21` **2 ca**: chưa kho (`Chưa có KHO…`) / chưa mở ca (`session.needTitle`) / giỏ rỗng / `tab.loi` + `loiHeThong` (`role="alert"`) / đang khôi phục · list `EmptyState` ≠ `ErrorState`, return notFound info + success `role="status"`. **axe/route ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-22** (màn hẹp) | `BR-22` **1 ca** tĩnh (grid `grid-cols-1` mặc định → `xl:grid-cols-[…340px]`, 0 `Drawer`, story `Narrow`). **Đo 2c:** viewport 1024 `gridTemplateColumns = "728px"` = **1 cột**, `railDuoiMain = true` (D-395 `lg:`→`xl:`), `scrollWidth = clientWidth = 1024`, 0 Drawer ⇒ **đạt** | Vitest + Playwright đo | 🟢 |
| **BR-23** (ảnh đúng §7) | `BR-23` **1 ca** tĩnh (§7.1 đúng 3 slug + §7.2 đúng 4 id) · **đo 2a:** 3 ảnh route `12/13/14` **đã cập nhật đúng + xanh**; 4 ảnh story mới xanh, story full **386 passed**; **22/24 ảnh route còn lại xanh**. ⚠️ **#18/#27 đỏ do mask-bbox DB drift** (không thuộc UI-50, không update) ⇒ chưa claim 24/24; chờ DB tất định `D-361`/`D-370` | Vitest tĩnh + visual thật | 🟡 |
| **BR-24** (0 gói mới + ngân sách + cổng) | `BR-24` **2 ca**: import POS chỉ từ `react/next/@ecommerce/ui/@/./` · 2 `package.json` + `pnpm-lock.yaml` 0 gói chart/mã vạch/QR; `schema.d.ts` còn `pageSize`. **`git diff` base + budget + build/lint/typecheck ⇒ lượt 2** | Vitest tĩnh + cổng lượt 2 | 🟡 |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau (đo `N174`: lượt 1 + 2a + 2b + 2c + vòng 3) | Ghi chú |
|---|---|---|---|
| Domain / Application / API `200·401·403` | 0 | 0 | không áp dụng (UI thuần, 0 endpoint/DTO/migration) |
| **Vitest admin-web** | **121** (9 tệp) | **162/162** (10 tệp), exit 0 | +41 ca `test/ui50-pos.test.ts` (thêm ca ShellChrome `fillViewport`) |
| **Vitest `packages/ui`** | 890/890 (100 tệp, `N173`) | **D-395 thêm ca `AppShell`** (không chạy lại ở đây) | `AppShell.test.tsx` ds đã có ca `fillViewport` + axe |
| **E2E Playwright** (8 luồng) | 8/8 (`N173`) | **7 passed / 1 failed** (vòng 3) | ①②③④⑤⑦⑧ xanh; ⑥ flaky có sẵn (badge) |
| **Visual route** (3 ảnh §7.1) | — | ✅ **12/13/14 xanh, KHÔNG update**; 63 passed / 2 failed | #18/#27 đỏ do DB drift (ngoài UI-50, không update) |
| **Story visual** (4 ảnh §7.2) | — | ✅ `-g templates-pos` **8 passed** (4 ảnh + 4 axe) | ảnh không đổi (story không dùng InvoiceTabs/token app) |
| **Axe route POS** (vòng 3) | 2b: `12` **1 critical + 1 serious** | ✅ `12/13/14` = **0/0/0/0** mọi mức | A-01 `aria-required-children`, A-02 `color-contrast` đã vá |
| **Axe story** (2 theme) | — | ✅ 4 story POS **0/0/0/0** | chạy kèm `-g templates-pos` |
| **Màn hẹp 1024** (BR-22) | — | ✅ **1 cột** (`728px`), rail dưới main | không tràn ngang, 0 Drawer |
| **BR-10 p95** (20 lần warm) | — | ✅ **p95 = 14,7 ms** (min 8,1 · median 14,1 · max 15,4) · 0 gọi mạng | `pos-do-luong-BR-10.json` |
| **BR-11 1280×800** | — | ✅ `scrollHeight = clientHeight = 800`, body 800 | D-395 `fillViewport`; root 708/overflow hidden |

## 3. Cổng đã đo phiên này (`N174`, 03/12/2026)

```bash
cd apps/admin-web && pnpm exec vitest run test/ui50-pos.test.ts   # exit 0 · 40/40 (6.8 s)
cd apps/admin-web && pnpm test                                    # exit 0 · 161/161 (10 tệp, 12.83 s) [trước: 121/121]
git status --porcelain -- apps/admin-web/test docs/tests           # đúng 2 đường dẫn QA (1 ?? test + 1 ?? testplan)
grep -oE "BR-[0-9]{2}" docs/tests/UI-50-testplan.md | sort -u | wc -l   # = 24 (BR-01…BR-24, bằng chứng tay D-334)
pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-50-testplan.md -Srs docs/ui/10-pos.md
#   exit 1 · "INFO BR trong SRS=0 · KET QUA: KHONG DAT - 1 loi"
#   nợ D-334 — regex `**BR-NN**` không khớp `- **BR-01 (…).**`; ORCH kiểm tay 24/24
```

- **Số nhãn BR thủ công:** `BR-01`…`BR-24` xuất hiện đủ **24** nhãn trong §1 (mỗi nhãn ≥ 1 ca).
- **Checker `D-334`:** chạy thật ở trên cho **exit 1**; QA **không** sửa SRS/checker, **không** giả exit 0.

### 3.1 Lượt 2b — E2E + đo động (`N174`, 03/12/2026)

```bash
cd apps/admin-web && pnpm e2e                                # exit 1 · 4 passed / 4 failed (2.2m)
#   ①②③⑧ xanh · ④ 60 s timeout tại `tr[data-pos-dong="…"] input[type="number"]` (EditableGrid render
#   <input> không type, chỉ inputMode="decimal") · ⑤⑦ "Thiếu hoaDon trong state.json" (cascade ④) ·
#   ⑥ badge "Chờ/Đang xác nhận" không hiện (flaky có sẵn N169/N172)
cd apps/admin-web && pnpm exec playwright test e2e/tests/06-doi-trang-thai-don.spec.ts   # exit 1 —
#   chạy lẻ KHÔNG hợp lệ: globalSetup xoá `state.json` ⇒ "Thiếu sanPham"; muốn retry phải chạy cả bộ
cd apps/admin-web && pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts -g "UI-50 POS do luong"
#   exit 1 · BR-10 passed; BR-11/BR-22 failed có chủ (số đo bên dưới)
```

- **Spec đo:** `apps/admin-web/e2e/visual/specs/06-pos-do-luong.spec.ts`; số ghi
  `e2e/visual/.run/pos-do-luong-{BR-10,BR-11,BR-22}.json` + `pos-do-luong-summary.json`.
- **BR-10 (đạt):** p95 **16,5 ms** (min 9,9 · median 13,9 · max 16,8; lượt đo trước 15), 3 warm + 20 lần, **0** `fetch`/XHR.
- **BR-11 (đỏ):** 1280×800 `scrollHeight 1020 > clientHeight 800`; root POS 708 px/`overflow:hidden` OK,
  cột giỏ `overflow-y:auto` + `min-height:0` OK, tab ngoài vùng cuộn OK; `<main>` cao **968 px**
  (sidebar shell đẩy hàng) ⇒ `body` 1020. Không tràn ngang (1280 = 1280).
- **BR-22 (đỏ):** viewport 1024 `gridTemplateColumns = "376px 340px"` = **2 cột** (rail bên cạnh, không
  xuống dưới); `scrollWidth = clientWidth = 1024`; 0 Drawer. Nguyên nhân: breakpoint `lg` mặc định = 1024 px,
  SRS §4.3 yêu cầu 1024–1279 **1 cột**.

### 3.2 Vòng vá 2c — `D-394`/`D-395` (`N174`, 03/12/2026)

```bash
cd apps/admin-web && pnpm exec vitest run test/ui50-pos.test.ts   # exit 0 · 41/41 (6.5s)
cd apps/admin-web && pnpm test                                    # exit 0 · 162/162 (10 tệp, 13.2s)
cd apps/admin-web && pnpm typecheck                               # exit 0
cd apps/admin-web && pnpm build                                   # exit 1 — CHỈ EPERM .next/standalone (D-335)
#   sau "✓ Compiled successfully in 25.2s" + static 4/4 · BUILD_ID = 4osRCQR_FXL-D561ECKso (mtime 05:22:17)
pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts   # exit 1 · 63 passed / 2 failed (#18/#27)
#   12/13/14 POS XANH, KHÔNG update lại; spec đo BR-10/11/22 cũng xanh trong lượt này
pnpm exec playwright test -c e2e/visual/playwright.story.config.ts -g "templates-pos"   # exit 0 · 8 passed
pnpm e2e                                                          # exit 1 · 7 passed / 1 failed (1.2m)
#   ①②③④⑤⑦⑧ xanh; ⑥ flaky badge "Chờ/Đang xác nhận" (có sẵn) — 1/3 lần 2c xanh
```

- **Sửa Vitest theo `D-395`:** `lg:overflow-hidden` → `xl:overflow-hidden`, `lg:grid-cols-[…340px]` →
  `xl:grid-cols-[…340px]`; thêm ca `ShellChrome` chỉ bật `fillViewport` khi `pathname === /{business}/pos/bill`
  (không `pos/bill/list`) + `AppShell` mặc định `false`.
- **Sửa E2E theo D5 (QA quyết):** `04-ban-le.spec.ts` → `dongHang.getByLabel(/^SL dòng/)` fallback
  `input[inputmode="decimal"]`; `07-ket-ca.spec.ts` → `getByRole("spinbutton", { name: "Tiền bàn giao" })`
  (khối kết ca dùng `FormField` liên kết qua `htmlFor`, không bọc `<label>`).
- **BR-10:** p95 **14,9 ms** (min 12,2 · median 14,05 · max 15,7), **0** gọi mạng.
- **BR-11 (đạt):** `scrollHeight = clientHeight = 800`, `body = 800`; `main` vẫn 968 nhưng `overflow:hidden`
  (D-395 `fillViewport`); root 708/`overflow:hidden`; giỏ `auto`/`min-height:0`; tab ngoài vùng cuộn.
- **BR-22 (đạt):** 1024 `gridTemplateColumns = "728px"` = **1 cột**, `railDuoiMain = true`, 0 Drawer,
  `scrollWidth = clientWidth = 1024`.

### 3.3 Vòng 3 — vá a11y P1/P2 (`A-01`…`A-04`, `N174`, 03/12/2026)

```bash
cd apps/admin-web && pnpm build                                   # exit 1 — CHỈ EPERM .next/standalone (D-335)
#   sau "✓ Compiled successfully in 25.5s" + static 4/4 · BUILD_ID = I6cYW71EcrPWmPRAHF4ck (mtime 05:45:45)
pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts -g "axe · (12-pos-bill|13-pos-bill-list|14-pos-return)"
#   exit 0 · 3 passed · 12/13/14 = critical 0 · serious 0 · moderate 0 · minor 0
pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts            # exit 1 · 63 passed / 2 failed (#18/#27)
#   12/13/14 XANH; 12 KHÔNG đổi quá ngưỡng 0.001 ⇒ không cần rebaseline (routeVisualPos = pass)
pnpm exec playwright test -c e2e/visual/playwright.story.config.ts -g "templates-pos"   # exit 0 · 8 passed
pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts -g "UI-50 POS do luong"   # exit 0 · 3 passed
pnpm e2e                                                          # exit 1 · 7 passed / 1 failed (⑥ flaky)
```

- **A-01 (P1) vá:** `InvoiceTabs` đặt `TabsTrigger` trực tiếp trong `TabsList` (`display:contents`) và đưa
  `IconButton` đóng tab **ra ngoài** `role="tablist"` (giữ `aria-label="Đóng tab HĐ {n}"`, `order` xen kẽ) ⇒
  axe `aria-required-children` **0**.
- **A-02 (P1) vá:** `PosHeader.tsx:37`, `CartPanel.tsx:105,109` đổi `--text-muted` → **`--text-muted-strong`**
  (7,06 trên `--surface-app`) ⇒ axe `color-contrast` **0**; ảnh 12 vẫn xanh (lệch dưới ngưỡng 0.001).
- **A-03 (P2) vá:** `PaymentPanel` thêm `aria-keyshortcuts` `F8` · `F9 Control+Enter` · `F10 Control+Shift+Enter`.
- **A-04 (P2) vá:** ô khách có `onKeyDown` `Escape` đóng gợi ý + giữ focus.
- **Đo lại vòng 3:** BR-10 p95 **14,7 ms** (min 8,1 · median 14,1 · max 15,4 · 0 gọi mạng); BR-11
  `scrollHeight = clientHeight = 800`, body 800; BR-22 1024 một cột `"728px"`, rail dưới main, 0 Drawer.
- **E2E:** ④⑤⑦ xanh; ⑥ flaky có sẵn (badge `Chờ/Đang xác nhận`), xem §5 #13.

## Negative control

> **Kế hoạch (lượt 1):** chạy thật bằng `tools/agents/negative-control.ps1` trên 3 tệp sản phẩm **đã commit**
> (`git status --porcelain <tệp>` rỗng trước mỗi lần). Test đích `pnpm --filter @ecommerce/admin-web exec
> vitest run test/ui50-pos.test.ts`. Mỗi ca **phải đỏ** khi đột biến (`exit != 0`) → khôi phục **xanh**
> (`exit 0`) → script kiểm lại `git status` và tự ghi dòng bằng chứng vào bảng dưới. Sau cả 3 lần, `git status`
> xác nhận **0 tệp mã sản phẩm bị đổi**.
>
> - `NC-UI50-1` — `InvoiceTabs.tsx`: bỏ `forceMount` ⇒ `aria-controls` không có panel đích + test BR-15 đỏ.
> - `NC-UI50-2` — `PosTerminal.tsx`: bỏ `|| e.metaKey` khỏi guard phím tắt ⇒ `Cmd+*` lọt + test BR-06 đỏ.
> - `NC-UI50-3` — `CartPanel.tsx`: `readOnly: coCkBill` → `readOnly: false` ⇒ mất khoá CK dòng + test BR-13 đỏ.

| Ngày | Mã | Tệp:dòng | Đột biến (thật) | Lệnh test | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-03 | NC-UI50-1 | apps/admin-web/components/pos/terminal/InvoiceTabs.tsx:70 | Bo forceMount khoi TabsContent - BR-15 phai do | pnpm --filter @ecommerce/admin-web exec vitest run test/ui50-pos.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-03 | NC-UI50-2 | apps/admin-web/components/pos/PosTerminal.tsx:66 | Bo guard metaKey khoi phim tat - BR-06 phai do | pnpm --filter @ecommerce/admin-web exec vitest run test/ui50-pos.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-03 | NC-UI50-3 | apps/admin-web/components/pos/terminal/CartPanel.tsx:89 | Bo khoa CK dong khi co CK tong - BR-13 phai do | pnpm --filter @ecommerce/admin-web exec vitest run test/ui50-pos.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-03 | NC-4 | apps/admin-web/components/pos/PosTerminal.tsx:1 | them 15 dong => 164 > 160 | pnpm --filter @ecommerce/admin-web exec vitest run test/ui50-pos.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-03 | NC-5 | apps/admin-web/app/[business]/pos/bill/page.tsx:28 | doi namespace i18n => BR-19 do | pnpm --filter @ecommerce/admin-web exec vitest run test/ui50-pos.test.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

- **Đã chạy thật 5 ca** (`NC-UI50-1..3` lượt 1 + `NC-4/NC-5` bổ sung), cả 5 **đỏ → khôi phục xanh**; sau mỗi
  lần script kiểm `git status` tệp đích = rỗng. Đo tại thời điểm chạy:
  `git status --porcelain -- apps/admin-web/components apps/admin-web/app packages/ui` = **rỗng** (mã sản phẩm
  nguyên trạng).

## 4. Ảnh (đo `N174` lượt 2a — 03/12/2026)

**Build trước khi chụp (bắt buộc — server phục vụ code mới):**

```bash
cd apps/admin-web && pnpm build
# exit 1 — CHỈ lỗi EPERM symlink .next/standalone (D-335), SAU:
#   "✓ Compiled successfully in 26.2s" + "✓ Generating static pages (4/4)"
# BUILD_ID = QEBnoPZ8M8Hi9ku5SUWTq (mtime 2026-12-03 04:32:40) — build mới, không lỗi TS/webpack
```

**Route visual (§7.1 / BR-23):**

```bash
# 1) Lần đầu KHÔNG --update: 62 ca · 57 passed · 5 failed.
#    Đúng kỳ vọng POS: 12-pos-bill.png, 13-pos-bill-list.png, 14-pos-return.png.
#    THÊM 2 ảnh NGOÀI danh sách: #18 settings/staff (215 797 px, ratio 0.17),
#    #27 notifications/queue (52 206 px, ratio 0.05) — mask `main table tbody` cao hơn baseline
#    do DB dev tích luỹ dòng (D-361/D-370), KHÔNG do UI-50: `git diff 7bc0182..HEAD` không chạm
#    2 route này; retry đơn lẻ vẫn đỏ y hệt ⇒ KHÔNG update 2 ảnh đó.
# 2) Cập nhật ĐÚNG 3 ảnh POS:
pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots -g "#1[234] pos"   # 3 passed
git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__   # đúng 3 PNG M (12/13/14)
# 3) Chạy lại TOÀN BỘ không --update:
pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts   # 60 passed · 2 failed (#18/#27 nêu trên)
```

- **3 ảnh route đổi đúng** (§7.1): `12-pos-bill.png`, `13-pos-bill-list.png`, `14-pos-return.png` — xanh sau cập nhật.
- **22/24 ảnh route còn lại xanh**; **2 ảnh #18/#27** đỏ do mask-bbox DB drift (không thuộc UI-50, **không**
  update ẩn) — chờ DB tất định (`D-361`/`D-370`). `15-print-bill.png` **0 px** (route in không đổi).

**Story visual (§7.2 / BR-23):**

- Thêm **đúng 4** entry vào `STORIES` (`e2e/visual/specs-story/patterns.spec.ts`), `goc` chứng minh render thật:
  `templates-pos--default` → `main tr[data-pos-dong]` · `--loading` → `main .ui-editable-grid__scroll[aria-busy="true"]`
  · `--empty` → `main .ui-editable-grid` · `--error` → `main [role="alert"]`. `Narrow` **không** thêm ảnh.

```bash
pnpm exec playwright test -c e2e/visual/playwright.story.config.ts --update-snapshots -g "templates-pos"
# exit 0 · 8 passed (4 ảnh + 4 axe sáng/tối; axe POS serious/critical = 0)
pnpm exec playwright test -c e2e/visual/playwright.story.config.ts
# exit 0 · 386 passed (13.6 phút) · 0 failed — không --update
git status --porcelain -- apps/admin-web/e2e/visual/__screenshots__
# đúng 4 PNG MỚI story-pat-templates-pos-{default,loading,empty,error}.png + 0 ảnh story cũ đổi
```

- **4 ảnh story MỚI**: `story-pat-templates-pos-default|loading|empty|error.png`; ảnh story cũ **0 px**.
- **E2E 8 luồng / axe route / BR-10 / BR-11 / BR-22 = lượt 2b** (chưa chạy theo chỉ đạo).

## 5. Chưa phủ / nợ (không tự sửa — chuyển ORCH)

1. **`D-334` (nợ đã biết) — checker không đọc BR của SRS.** `check-agent-artifact.ps1 -Kind testplan -Srs
   docs/ui/10-pos.md` **exit 1**, in `INFO BR trong SRS=0` / `SRS khong co BR o §1` dù testplan phủ **24/24**.
   Nguyên nhân: SRS dùng `- **BR-01 (Phạm vi).**` (không phải `**BR-01**`). UI-49 đỏ y vậy. QA **không** sửa
   SRS/checker; ORCH kiểm tay 24 nhãn. Chủ sửa regex: người.
2. **BR-02 — ĐÃ chốt `D-394` (N174): nới ngưỡng ≤ 160 dòng.** `PosTerminal.tsx` = **149** dòng (đo 03/12/2026).
   Lý do: `U50-2` đã tách xuống ≤ 120, nhưng `BR-06` buộc effect phím tắt và `BR-11` buộc wrapper nằm trong
   đúng tệp này ⇒ vượt 120. Test giữ ca `≤ 160` (đỏ được nếu vượt) + 7 tệp terminal + **đúng 1** effect
   `keydown`; mốc ≤120 ghi là lịch sử `U50-2`. Không sửa mã sản phẩm.
3. **BR-19 — ĐÃ vá `D-394` (chủ `fe`, cùng nhánh):** `pos/bill/page.tsx` dùng `common.pos.noWarehouse.title/
   hint/inventoryLink`, `pos/bill/list/page.tsx` dùng `common.pos.list.networkError`; **0 ký tự Việt ngoài
   comment** trong 3 route + 3 component; `noWarehouse.*` + `list.networkError` có ở cả `vi` và `en`
   (`vi = en` 1661). Test không còn ngoại lệ literal Việt.
4. **F6 khi có CK dòng** — ô "Chiết khấu tổng" `disabled` nên F6 không focus được (ref vẫn gắn). **Đúng BR-13**
   (handover `N173` #2); QA ghi nhận, không coi là lỗi.
5. **`D-335` (kế thừa `UI-48/UI-49`) — `pnpm build` exit 1 ở EPERM `.next/standalone` (Windows).** Đo 2a:
   exit 1 **chỉ** sau `✓ Compiled successfully` + `✓ Generating static pages (4/4)`; 2a `BUILD_ID =
   QEBnoPZ8M8Hi9ku5SUWTq` (04:32:40), **2c `4osRCQR_FXL-D561ECKso` (05:22:17)** — build mới dùng cho visual.
   Không lật `standalone`; ngân sách
   BR-24 vẫn đo fail-closed ở **CI Linux**. **`Y1`** (2 launcher gitignored) có sẵn trên cây chính.
6. **MỚI (2a) — `#18 settings/staff` + `#27 notifications/queue` đỏ visual do DB drift, không thuộc UI-50.**
   Lần chạy đầu 57/62: ngoài 3 ảnh POS đúng danh sách, 2 ảnh này đỏ vì mask `main table tbody` cao hơn baseline
   (DB dev tích luỹ dòng — `D-361`/`D-370`); `git diff 7bc0182..HEAD` **không chạm** 2 route; retry đơn lẻ đỏ
   y hệt ⇒ **không update ẩn**. Chờ DB tất định (`U42-4`/`U51-4`) hoặc người quyết rebaseline có kiểm soát.
7. **`packages/ui` không chạy lại test đơn vị phiên này** — số ca 890/100 lấy từ `N173`; mã `packages/ui` phiên
   này **0 đổi** (chỉ đọc). Story visual dùng `packages/ui/storybook-static` (đã build `N173`).
8. **`a11y` và `rev`** là 2 vai tiếp theo của cùng hàng `U50-4` (biên bản riêng); testplan này **không** thay
   verdict của họ.
9. **`D-387`…`D-394`** là quyết định đã ghim; testplan chỉ chứng minh hành vi, không mở lại.
10. **ĐÃ VÁ (2c) — E2E ④/⑦ selector theo D5 (QA quyết).** `04-ban-le.spec.ts` đổi
    `input[type="number"]` → `getByLabel(/^SL dòng/)` (fallback `input[inputmode="decimal"]`), vì
    `EditableGrid` render `<input inputMode="decimal">`. `07-ket-ca.spec.ts` đổi `label > input` →
    `getByRole("spinbutton", { name: "Tiền bàn giao" })`, vì khối kết ca dùng `FormField` liên kết `htmlFor`
    (không bọc `<label>`). Hành vi gõ SL/tiền và mọi bước sau giữ nguyên; ⑤ hết cascade. Không sửa mã sản phẩm.
11. **ĐÃ VÁ (2c) — BR-11 đạt nhờ `D-395` (`AppShell.fillViewport` + `ShellChrome` bật đúng POS).**
    Đo lại 1280×800: `scrollHeight = clientHeight = 800`, `body = 800`; `main` 968 nhưng `overflow:hidden`;
    root 708/`overflow:hidden`, giỏ `auto`/`min-height:0`, tab ngoài vùng cuộn.
12. **ĐÃ VÁ (2c) — BR-22 đạt nhờ `D-395` (`lg:`→`xl:`).** Đo lại 1024: `gridTemplateColumns = "728px"` =
    **1 cột**, `railDuoiMain = true`, 0 Drawer, không tràn ngang.
13. **CÒN LẠI — E2E ⑥ `06-doi-trang-thai-don` flaky có sẵn** (N169/N172): toast chuyển trạng thái hiện nhưng
    badge server-render `Chờ/Đang xác nhận` không cập nhật trong 15 s. 2c: 1/3 lần toàn bộ xanh; **vòng 3:
    đỏ lại đúng bước badge** (không phải do UI-50). Chạy lẻ để retry **không hợp lệ** — `globalSetup` xoá
    `state.json` ⇒ "Thiếu sanPham"; muốn retry phải chạy cả bộ. Chủ `fe`/`rev` xem cơ chế `router.refresh()`.
14. **CÒN LẠI — `#18/#27` visual đỏ do DB drift** (mask `tbody` cao hơn baseline; `D-361`/`D-370`), không
    thuộc UI-50; **không** update ẩn. Chờ DB tất định (`U42-4`/`U51-4`) hoặc người quyết rebaseline.
15. **ĐÃ VÁ (vòng 3) — a11y P1/P2 `A-01`…`A-04` (chủ `fe`, 4 tệp `terminal/*`):** A-01 `InvoiceTabs`
    (`TabsTrigger` trực tiếp trong `TabsList` `display:contents`, `IconButton` đóng tab ra **ngoài** tablist);
    A-02 `--text-muted` → `--text-muted-strong` (`PosHeader:37`, `CartPanel:105,109`); A-03
    `aria-keyshortcuts` F8/F9/F10 (`PaymentPanel`); A-04 `Escape` đóng gợi ý khách. Đo lại: axe `12/13/14`
    **0/0/0/0**, story POS 8 lượt **0/0/0/0**. Ca `Templates/POS` không chứa nút đóng tab nên story không bắt
    được A-01 (A-08 là nợ bằng chứng của `a11y`, không chặn).

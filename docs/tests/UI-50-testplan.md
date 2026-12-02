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

- **Tổng BR: 24** · có ≥ 1 ca trong testplan: **24** · 🟢 đo đạt trực tiếp bằng Vitest lượt này: **3**
  (BR-01, BR-03, BR-12) · 🟡 còn điểm đo/ảnh/E2E/axe ở lượt 2: **21**.
- **Lưu ý `D-334`:** `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/10-pos.md` **đỏ** vì SRS đánh BR
  kiểu `- **BR-01 (Phạm vi).**` nên regex `**BR-NN**` của checker không khớp (UI-49 cũng đỏ y vậy). Bù bằng
  bằng chứng tay: 24 nhãn BR trong tệp này (xem §3). **Không** giả exit 0.
- **Negative control:** bằng chứng `exit` thật ở mục **Negative control** dưới (3 ca, script tự ghi).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** (đúng 3 route + 3 component + 7 tệp terminal + `Templates/POS`) | `test/ui50-pos.test.ts` nhóm `BR-01` **3 ca**: 3 route/3 component/7 tệp tồn tại · `terminal/` đúng 7 tệp (0 tệp lạ) · story+test mẫu trang tồn tại + `PosTerminal` import đủ 7 khối | Vitest tĩnh | 🟢 |
| **BR-02** (tách = 0 px, 0 hành vi; `PosTerminal` ≤ **160** dòng — `D-394`) | `BR-02` **2 ca**: `PosTerminal` không định nghĩa lại `Row`/panel, không có `TotalsRow.tsx`, `Row` ở `PaymentPanel` · **`D-394`**: `PosTerminal.tsx` = **149** dòng **≤ 160** (đo 03/12/2026; mốc ≤120 là lịch sử `U50-2`), 7 tệp terminal còn đủ, **đúng 1** effect `keydown`. Ảnh 12/13/14 **0 px ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-03** (giữ URL/query/API/pageSize) | `BR-03` **5 ca**: bill (`warehouseId`, warehouse, sessions/current) · list (`PAGE_SIZE=30`, `skipCount`/`maxResultCount`, 5 filter, endpoint, void) · return (`maxResultCount=20`, 3 lời gọi) · tìm/quét `pageSize=8` + lookup barcode + khách `maxResultCount=6` + mở/kết ca · `thanhPayload` 0 `totalPayment/paidAmount/debtAmount` + `Idempotency-Key` | Vitest tĩnh + hàm thật | 🟢 |
| **BR-04** (giữ selector E2E) | `BR-04` **2 ca**: đủ `data-pos-dong|tab|tab-active|tab-moi|dong-bo` + `nh-card` · chuỗi E2E (`Bán lẻ tại quầy`, `Mở ca`, `Lưu (F9)`, `+ HĐ mới`, `Quầy:`) còn nguyên trong `messages/vi.json`. **E2E 8 luồng ⇒ lượt 2** | Vitest tĩnh + E2E lượt 2 | 🟡 |
| **BR-05** (F1/F3/F4/F6/F8/F9/F10) | `BR-05` **1 ca**: đủ 7 `case "F1"…"F10"`, `preventDefault`, focus đúng ref, `luu(e.key==="F10")`. **Bắn `keydown` thật ⇒ lượt 2** (node, không DOM) | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-06** (phạm vi phím + chống bấm lặp, `D-391`) | `BR-06` **2 ca**: `e.key==="Enter" && e.ctrlKey && !e.altKey && !e.metaKey` + `luu(e.shiftKey)` + `if (e.ctrlKey‖e.altKey‖e.metaKey) return` + `isContentEditable` · 2 guard `saving` + `dangLuu` Set. **Bấm 2 lần ⇒ 1 fetch ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-07** (quét 3 chế độ, `D-387`) | `BR-07` **1 ca**: `scan/search/quantity`, `ToggleGroup`, `aria-label={t("search.mode")}`, `cheDo !== "search"` bỏ nhánh barcode. **Playwright quét barcode thật ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-08** (quét trùng ⇒ SL + 1) | `BR-08` **1 ca**: `findIndex`, `quantity: d.quantity + sl`, Enter chọn `chiSoChon ?? [0]`. **Playwright quét 2 lần ⇒ 1 dòng SL 2 ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-09** (đa tab + F5 không mất) | `BR-09` **1 ca**: `posBills`/`posOutbox`, sắp `taoLuc`, đóng tab cuối tạo tab mới, IndexedDB lỗi ⇒ `loiHeThong` + `finally setDangTai(false)`. **F5 Playwright ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-10** (mở tab p95 < 100 ms) | `BR-10` **1 ca**: `setTabs` trước `void luuTab(moi)` (bất đồng bộ) + focus `onTabCreated`. **p95 20 lần `performance.mark` ⇒ lượt 2** | Vitest tĩnh + đo lượt 2 | 🟡 |
| **BR-11** (toàn màn hình `D-388`) | `BR-11` **2 ca**: `calc(100dvh - 52px - 2*var(--space-5))` + `min-h-0`/`overflow` + 0 `pos/layout.tsx` · rail 340 + DOM main trước rail. **1280×800 đo scroll ⇒ lượt 2** | Vitest tĩnh + đo lượt 2 | 🟡 |
| **BR-12** (đa phương thức + ghi công nợ) | `BR-12` **1 ca**: `tinhTam` thật — thừa 470.000/nợ 0 và thừa 0/nợ 20.000 (loại trừ) · `conNo ⇒ FormField hạn thanh toán` · `payments[]` thêm dòng. Ca `tinhTam` cũ: `test/pos.test.ts` 6 ca (giữ nguyên) | Vitest hành vi | 🟢 |
| **BR-13** (CK chỉ 1 trong 2) | `BR-13` **1 ca**: `coCkDong = lines.some(discountAmount>0)` ⇒ `disabled={coCkDong}` + `discount.lineLocked`; `coCkBill = discountAmount>0` ⇒ `readOnly: coCkBill` + `discount.billLocked`. **Playwright nhập cả hai ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-14** (offline outbox idempotent) | `BR-14` **1 ca**: `dayVaoOutbox`/`xoaOutbox`, nhánh `status>=500`, `Idempotency-Key = clientBillId`, `eCommerce:Pos:0026` ⇒ xoá. **Playwright offline ⇒ badge `Đồng bộ 1` ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-15** (A-02 — tab ngữ nghĩa `tab`) | `BR-15` **2 ca**: `Tabs/TabsList/TabsTrigger` + `forceMount className="hidden"` + `data-pos-tab(-active)` trên trigger + 0 `role="tab"` tự khai · **SSR**: 3 trigger `role="tab"`, mọi `aria-controls` trỏ tới `id` có thật, đúng 1 active. **ArrowRight/axe ⇒ lượt 2** | Vitest + SSR | 🟡 |
| **BR-16** (A-05 — ô giỏ có nhãn) | `BR-16` **1 ca**: `labels.cell(cột, dòng)`, `rowLabel`, `quantity/money`, `enterCreatesRow=false`, `minRows=0`, `rowProps data-pos-dong`, giỏ rỗng do app. Ca pattern thật (nhãn/`tfoot`/rowProps) ở `packages/ui/src/patterns/EditableGrid/EditableGrid.test.tsx` (đã có). **axe ⇒ lượt 2** | Vitest tĩnh + gói UI | 🟡 |
| **BR-17** (A-03 + A-07 — nhãn thanh toán, dialog huỷ) | `BR-17` **1 ca**: `window.prompt` = **0**; `AlertDialog` + `Textarea` `aria-label` lý do + `role="alert"` + `if (dangGui) return` + ẩn khi `daHuy||caDaKet`; nhãn `payment.method/amount`, `htmlFor` chiết khấu. **Focus trap/Esc/trả focus ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-18** (Esc/Tab/mũi tên/focus) | `BR-18` **1 ca**: `EditableGrid` Enter/ArrowUp/ArrowDown/Escape + **0** `role="grid"` (sau bỏ comment); ca bấm phím thật có ở `EditableGrid.test.tsx` (gói UI); `Tabs` dùng Radix (`activationMode`). **Ma trận phím Playwright ⇒ lượt 2/a11y** | Vitest tĩnh + gói UI | 🟡 |
| **BR-19** (i18n) | `BR-19` **3 ca** (`D-394`): `vi = en` (**1661 = 1661**), 6 namespace, **180** khoá `common.pos.*` · **3 route** + 3 component + 7 khối qua `common.pos.*` · **0 ký tự Việt ngoài comment** trong 3 route + 3 component (không ngoại lệ) · `noWarehouse.title/hint/inventoryLink` + `list.networkError` có ở **cả** `vi` và `en`. `check:i18n`/`axe` ⇒ lượt 2 | Vitest tĩnh | 🟡 |
| **BR-20** (token + AA, không hex) | `BR-20` **1 ca**: **0** hex/rgb trong 6 tệp phạm vi + 7 tệp terminal (sau bỏ comment). **`contrast` + axe sáng/tối ⇒ lượt 2/a11y** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-21** (ba trạng thái — X3) | `BR-21` **2 ca**: chưa kho (`Chưa có KHO…`) / chưa mở ca (`session.needTitle`) / giỏ rỗng / `tab.loi` + `loiHeThong` (`role="alert"`) / đang khôi phục · list `EmptyState` ≠ `ErrorState`, return notFound info + success `role="status"`. **axe/route ⇒ lượt 2** | Vitest tĩnh + lượt 2 | 🟡 |
| **BR-22** (màn hẹp) | `BR-22` **1 ca**: grid `grid-cols-1` → `lg:grid-cols-[…340px]`, 0 `Drawer` (D-371), story `Narrow`. **Playwright 1280/1024 đo `scrollWidth` ⇒ lượt 2** | Vitest tĩnh + đo lượt 2 | 🟡 |
| **BR-23** (ảnh đúng §7) | `BR-23` **1 ca**: §7.1 đúng 3 slug route (`12/13/14`) + §7.2 đúng 4 id story; story export `Default/Loading/Empty/Error/Narrow`. **So ảnh chỉ 3 PNG route + 4 story, 24 ảnh còn lại 0 px ⇒ lượt 2** | Vitest tĩnh + visual lượt 2 | 🟡 |
| **BR-24** (0 gói mới + ngân sách + cổng) | `BR-24` **2 ca**: import POS chỉ từ `react/next/@ecommerce/ui/@/./` · 2 `package.json` + `pnpm-lock.yaml` 0 gói chart/mã vạch/QR; `schema.d.ts` còn `pageSize`. **`git diff` base + budget + build/lint/typecheck ⇒ lượt 2** | Vitest tĩnh + cổng lượt 2 | 🟡 |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau (đo `N174`, lượt 1) | Ghi chú |
|---|---|---|---|
| Domain / Application / API `200·401·403` | 0 | 0 | không áp dụng (UI thuần, 0 endpoint/DTO/migration) |
| **Vitest admin-web** | **121** (9 tệp) | **161/161** (10 tệp), exit 0 | +40 ca `test/ui50-pos.test.ts` |
| **Vitest `packages/ui`** | 890/890 (100 tệp, `N173`) | không đổi mã | không chạy lại phiên này; ca `EditableGrid` (phím/`rowProps`/`tfoot`) + `Templates/POS` (axe/story) đã có |
| **E2E Playwright** (8 luồng) | 8/8 (`N173`) | **lượt 2** | `04-ban-le` giữ `tr[data-pos-dong]`, `Lưu (F9)`, `Mở ca` |
| **Visual route** (3 ảnh §7.1) | — | **lượt 2** | `12/13/14`, 24 ảnh còn lại 0 px |
| **Story visual** (4 ảnh §7.2) | — | **lượt 2** | `story-pat-templates-pos-*` |
| **Axe** (3 route sáng + story 2 theme) | — | **lượt 2/a11y** | 0 serious/critical |
| **Màn hẹp 1024** (BR-22) | — | **lượt 2** | `scrollWidth <= clientWidth` |
| **BR-10 p95** / **BR-11 1280×800** | — | **lượt 2** | ghi số thật, không suy đoán |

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

- **Đã chạy thật 3 ca**, cả 3 **đỏ → khôi phục xanh**; sau mỗi lần script kiểm `git status` tệp đích = rỗng.
  Xác nhận cuối phiên: `git status --porcelain -- apps/admin-web/components apps/admin-web/app packages/ui` = **rỗng**
  (mã sản phẩm nguyên trạng). Chỉ 2 tệp QA mới: `?? apps/admin-web/test/ui50-pos.test.ts`,
  `?? docs/tests/UI-50-testplan.md`.

## 4. Ảnh / E2E / axe (lượt 2 — chưa đo)

- **3 ảnh route được phép đổi** (§7.1): `12-pos-bill.png`, `13-pos-bill-list.png`, `14-pos-return.png`;
  **24 ảnh route còn lại + mọi ảnh story cũ 0 px** (đặc biệt `15-print-bill.png` — route in không đổi).
- **4 ảnh story MỚI** (§7.2): `story-pat-templates-pos-default|loading|empty|error.png`; `Narrow` chạy test/axe,
  **không** thêm ảnh baseline.
- **E2E 8 luồng**: `04-ban-le` phải giữ `tr[data-pos-dong]`, `Lưu (F9)`, `Mở ca`, heading `Bán lẻ tại quầy`;
  `02-dong` kiểm mask `main span` chứa `Quầy:`.
- **Axe**: 3 route (sáng) + 4 story (sáng + tối) 0 serious/critical; BR-18 ma trận phím; focus trap/trả focus dialog.
- **BR-10**: Playwright 20 lần `performance.mark/measure` ⇒ **p95 < 100 ms**; **BR-11**: 1280×800
  `scrollHeight <= clientHeight` + `scrollWidth <= clientWidth`; **BR-22**: 1024 grid 1 cột, không vỡ.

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
5. **`D-335` (kế thừa `UI-48/UI-49`) — `pnpm build` exit 1 ở EPERM `.next/standalone` (Windows).** Lượt 1
   **không** chạy build; BR-24 ngân sách/cổng thật đo fail-closed ở **CI Linux**. Không lật `standalone`,
   không bịa số. **`Y1`** (2 launcher gitignored) cũng có sẵn trên cây chính.
6. **`packages/ui` không chạy lại phiên này** — số ca 890/100 lấy từ `N173`; mã `packages/ui` phiên này
   **0 đổi** (chỉ đọc). Ca `EditableGrid` (Enter/Arrow/Esc, `rowProps` không lên `tfoot`) + `Templates/POS`
   (axe 2 theme) đã có ở gói UI, không lặp.
7. **`a11y` và `rev`** là 2 vai tiếp theo của cùng hàng `U50-4` (biên bản riêng); testplan này **không** thay
   verdict của họ.
8. **`D-387`…`D-392`** là quyết định đã ghim; testplan chỉ chứng minh hành vi, không mở lại.

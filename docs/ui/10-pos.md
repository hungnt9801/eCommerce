# UI-50 — POS: bán lẻ tại quầy · DS hoá đơn bán lẻ · trả hàng + mẫu trang `Templates/POS`

- **Mã:** `UI-50` · **Trạng thái:** `Draft` (chờ `docrev` `DOC-OK` — `ui-pipeline` §1.3)
- **Ngày:** 03/12/2026 · **Người soạn:** vai `ux` (phiên N171, nhánh `feat/ui-wp50-pos`, hàng `U50-1`, chuỗi `ui-1`)
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`) · `D-329` (bảng gói ghim; **0 gói mới**) · `D-347` (tiền `vi` giữ dấu chấm;
  ngày `dd/MM/YYYY`, giờ `HH:mm`) · `D-354` (`Tabs` cao `calc(var(--control-h) + 2px)` = **38 comfortable / 34 compact**;
  `PageTabs` dùng lại) · `D-356` (nút chính `--action-primary`
  `#047857`, AA) · `D-359` (pattern bảng/lọc; `PageTabs` là **link** + `aria-current`) · `D-361` (cổng ngân sách bundle) ·
  `D-365` (shell `WP-47`) · `D-371` (hoãn Drawer `<1024`) · `D-376` (0 gói mã vạch/QR, chỉ khe) ·
  `D-385`–`D-386` (recipe mask ảnh hẹp theo dữ liệu/ngày — **không** xin ngoại lệ phạm vi tệp) ·
  `D-387` (3 chế độ quét) · `D-388` (giữ shell, lấp đầy `main`) · `D-389` (`Tabs` 38/34) ·
  `D-390` (2 prop additive `EditableGrid`) · `D-391` (`Ctrl+Enter`) · kiến trúc [`01-kien-truc-ui.md`](01-kien-truc-ui.md)
  §3 §5 §9 §17 (chỉ ĐỌC) ·
  token [`02-token.md`](02-token.md) §2.1 §3.3 §3.10 §3.11 · i18n [`03-i18n.md`](03-i18n.md) §3.2 §5.3 §6 ·
  primitive [`04-primitive.md`](04-primitive.md) · [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §3.2 §6 (`Kbd`,
  `ToggleGroup`) · bảng/lọc [`05-bang-loc.md`](05-bang-loc.md) §3.9 §6.7 (`EditableGrid`) · form/trạng thái
  [`06-form-trang-thai.md`](06-form-trang-thai.md) §3.4 §6.3 · shell [`07-shell-thi-diem.md`](07-shell-thi-diem.md) §4.6 §7 ·
  khuôn đợt 2 [`09-chuyen-dot-2.md`](09-chuyen-dot-2.md) §1–§8 · danh mục
  [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) §1.2 §1.3 · kiểm kê [`00-kiem-ke.md`](00-kiem-ke.md) §4 §6 §7 ·
  số đo Nhanh [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 §2.2 §4.3 §4.4 ·
  [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §5 #12–#14 §6.3 §10 · hàng `U50-1`…`U50-4` của
  [`bang-phien-ui-1.md`](../agents/bang-phien-ui-1.md).
- **Phạm vi dùng:** `fe` tách `PosTerminal` ở `U50-2`; `ds`/`fe` dựng `Templates/POS` + chuyển màn ở `U50-3`;
  `qa`/`a11y`/`rev` kiểm ở `U50-4`.
- ⚠️ **Đặc tả, không phải mã.** Phiên N171 **0 tệp code đổi**. Mọi `file:dòng` dưới đây đã đọc trên cây làm việc 03/12/2026
  (codegraph + `Read`). Số **chưa đo** ghi rõ "đề xuất — chưa đo".
- 🔒 **Chuyển màn = chỉ đổi lớp trình bày** (`ui-pipeline` D5/D6): giữ `data-pos-*`, URL/query, tên tham số, lời gọi API/BFF,
  `Idempotency-Key`, IndexedDB, luồng nghiệp vụ. E2E **không** phải sửa.
- 🔒 **Phạm vi đợt này là 3 màn + tách `PosTerminal`**, khác 2 đợt trước: `U50-2` **0 pixel** (tách cấu trúc), `U50-3` mới đổi
  giao diện. Ảnh `12`/`13`/`14` **chỉ** được đổi ở `U50-3`; đổi ở `U50-2` ⇒ **đỏ**.
- 🔒 **0 gói mới.** `Kbd`, `ToggleGroup`, `EditableGrid`, `Tabs`, `AlertDialog` đã có trong `packages/ui`
  (`packages/ui/src/index.ts:73-81` `Tabs`, `:109-112` `AlertDialog`, `:209-215` `ToggleGroup`/`Kbd`, `:335-341` `EditableGrid`;
  `04b` §6, `05` §6.7). Nếu `U50-3` buộc thêm gói ⇒ **dừng, báo ORCH**
  (§8 `openQuestions`).

Cách đọc: mỗi mục là **hợp đồng** để `fe`/`ds` dựng. Màu/cỡ/khoảng cách chỉ dẫn **tên token**; hex chỉ xuất hiện khi trích
số đo Nhanh hoặc bảng tương phản ở [`02`](02-token.md). Danh sách BR §1.4 là nguồn **duy nhất** cho testplan (`U50-4`).

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. **Tách** `PosTerminal` (1134 dòng; `PosTerminal` tại `components/pos/PosTerminal.tsx:49`, `Row` tại `:1125`) thành các khối
   trình bày nhỏ (tab hoá đơn · tìm/quét · giỏ · khách · thanh toán · ca · phím tắt) **không đổi hành vi, 0 pixel**.
2. **Chuyển 3 màn** POS (`pos/bill`, `pos/bill/list`, `pos/return`) sang pattern/primitive `@ecommerce/ui`, dùng token, giữ
   nguyên URL/query/API/selector.
3. Vá nợ a11y trong phạm vi: **A-02** (tab hoá đơn là `div` bấm được), **A-03** (ô thanh toán không nhãn chương trình),
   **A-05** (ô SL/Đơn giá/CK trong giỏ không nhãn), **A-07** (`window.prompt` lý do huỷ), **A-12** (kết quả tìm SP không
   `listbox`/mũi tên), **A-15** (phím tắt toàn cục không giới hạn ngữ cảnh).
4. Dựng **mẫu trang** `Templates/POS` trong Storybook (ghép tab hoá đơn + tìm/quét + `EditableGrid` giỏ + rail thanh toán +
   `Kbd` + `ToggleGroup` chế độ quét) làm khung tham chiếu cho `U50-3`; dữ liệu giả, **0** gọi API.
5. Đưa toàn bộ chuỗi hiển thị của 3 route + 3 component qua `next-intl` (`vi` gốc, đủ `en`), **giữ nguyên văn** các chuỗi
   E2E đang bám.
6. Bảo đảm ngưỡng đo được: mở tab mới **< 100 ms**, quét 2 lần ⇒ SL 2, F5 **không** mất tab, offline **không** tạo bill trùng.

### 1.2 Trong phạm vi

**3 route (đúng danh sách):**

| # | Route | Tệp chính (số dòng đo 03/12/2026) | Ảnh hiện có |
|---|---|---|---|
| 1 | `/{business}/pos/bill` | `app/[business]/pos/bill/page.tsx` (66); **`components/pos/PosTerminal.tsx`** (1134); `lib/pos.ts` (328) | `12-pos-bill.png` |
| 2 | `/{business}/pos/bill/list` | `app/[business]/pos/bill/list/page.tsx` (261); **`components/pos/VoidBillButton.tsx`** (83) | `13-pos-bill-list.png` |
| 3 | `/{business}/pos/return` | `app/[business]/pos/return/page.tsx` (26); **`components/pos/ReturnForm.tsx`** (356) | `14-pos-return.png` |

**3 component nghiệp vụ (in đậm):** `PosTerminal` (tách), `VoidBillButton` (vá A-07), `ReturnForm` (trình bày + nhãn ô).

**Tách `PosTerminal` ở `U50-2` — đúng 7 tệp mới dưới `components/pos/terminal/` (không hơn, không kém):**

| Tệp | Chứa | Nguồn hiện tại |
|---|---|---|
| `terminal/usePosTabs.ts` | state `tabs/activeId/outbox/thongBao/loiHeThong` **+ `dangTai`** (`useState(true)`, `false` trong `finally` của effect khôi phục IndexedDB — `01` §17.2/§17.3), `capNhat`, `themTab`, `dongTab`, khôi phục IndexedDB, `luu`, `luuOffline`, `dongBo` | `PosTerminal.tsx:60-168,351-492` |
| `terminal/PosHeader.tsx` | `h1` + dòng "Quầy/Ca" + `Đồng bộ` + `Mở ca/Kết ca` + link DS/Trả hàng; 2 dải thông báo | `:602-649` |
| `terminal/CashSessionBar.tsx` | khối mở ca / kết ca (giữ `div.nh-card`) | `:652-710` |
| `terminal/InvoiceTabs.tsx` | dải tab hoá đơn + nút `+ HĐ mới` | `:713-753` |
| `terminal/ProductSearchPanel.tsx` | ô tìm/quét + danh sách gợi ý | `:761-815` |
| `terminal/CartPanel.tsx` | bảng giỏ (dòng + ô SL/Đơn giá/CK) + dải phím tắt | `:817-908` |
| `terminal/PaymentPanel.tsx` | khối khách hàng + tổng tiền + thanh toán + nút Lưu/Lưu+in | `:913-1117` |

`Row` cục bộ (`:1125-1134`) **ở lại trong `PaymentPanel.tsx`** — **không** tạo `terminal/TotalsRow.tsx` (arch §17.2; giữ
đúng 7 tệp). `PosTerminal.tsx` còn lại **≤ 120 dòng** (ghép 7 khối + gọi hook).

**Mẫu trang mới (story, dựng ở `U50-3`):**

| Thành phần | Thư mục đích | Ai dựng |
|---|---|---|
| `Templates/POS` (story `stories/Templates/POS.stories.tsx` + test `src/templates/POS.test.tsx`) | `packages/ui` | `ds` |

Mẫu **ghép**: tab hoá đơn (`Tabs`) + tìm/quét (`Combobox`/`Input` + `Kbd`) + `EditableGrid` giỏ + rail thanh toán
(`Card` + `Button` + `Select`/`Combobox`) + `ToggleGroup` chế độ quét. **Không** chứa logic gọi API, **không** đọc IndexedDB.

**Được thêm (additive) vào `packages/ui` ở `U50-3` — tối thiểu, không phá API:**

- `patterns/EditableGrid/EditableGrid.tsx`: thêm **2 prop tuỳ chọn** (`D-390`), chữ ký theo `01` §17.4:
  `rowProps?: (row: Row, rowNumber: number) => React.HTMLAttributes<HTMLTableRowElement> & Record<string, string | number | undefined>`
  và `showRowNumber?: boolean` (mặc định `true`). `rowNumber` **1-based**, gắn mọi `<tr>` dữ liệu, **không** gắn `<tfoot>`.
  Lý do: `EditableGrid` hiện **không** cho gắn `data-pos-dong` lên `<tr>` (`EditableGrid.tsx:406-411` chỉ đặt `key`/`className`)
  ⇒ dùng nguyên sẽ mất selector E2E (X4). Đây là **thêm**, mặc định y hệt; `ds` cập nhật test + story hiện có
  (`Default`/`ReadOnly`/`Invalid`), **không** đổi ảnh story cũ. **Không** thêm prop thứ 3 (`max`, `emptyMessage`).
- `src/index.ts` re-export nếu cần (type mới).

### 1.3 Ngoài phạm vi

- Đổi cấu trúc route/layout POS (bỏ shell, route group riêng) — **không làm ở `WP-50`** (`D-388` (b); cần WP riêng + `D-xx`).
- `pos/bill/list` đổi `PAGE_SIZE` (đang **30**, `list/page.tsx:8`); đổi endpoint/cột/lọc.
- In hoá đơn (`print/bill/[id]`) và QR chuyển khoản — `WP-49` (`D-376` hoãn QR); POS chỉ mở route in như hiện tại.
- Thanh toán trả góp/điểm: chỉ **hiển thị** theo hợp đồng `PAYMENT_OPTIONS` (`lib/pos.ts:37-44`); không thêm nghiệp vụ.
- Quản trị ca/doanh thu, báo cáo POS, quyền chi tiết theo vai trò; Drawer `<1024` (`D-371`).
- Sửa `docs/ui/01-kien-truc-ui.md` (của `arch`) hoặc `decisions.md`.
- Thêm gói (mã vạch, QR, chart, thanh toán) — **0 gói**.

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**; lệnh chạy từ gốc repo (Git Bash). Số BR: **24**.

- **BR-01 (Phạm vi).** Đúng 3 route §1.2 + đúng 7 tệp tách dưới `components/pos/terminal/` + `Templates/POS`; **không** thêm
  route/màn, **không** xoá `page.tsx`, **không** thêm tệp ngoài danh sách (trừ test/story của chính chúng). Kiểm:
  ```bash
  for f in "apps/admin-web/app/[business]/pos/bill/page.tsx" \
           "apps/admin-web/app/[business]/pos/bill/list/page.tsx" \
           "apps/admin-web/app/[business]/pos/return/page.tsx" \
           apps/admin-web/components/pos/PosTerminal.tsx \
           apps/admin-web/components/pos/ReturnForm.tsx \
           apps/admin-web/components/pos/VoidBillButton.tsx; do test -f "$f" || exit 1; done
  comm -23 <(git diff --diff-filter=A --name-only "$BASE"...HEAD -- apps/admin-web | rg -v '\.(test|spec)\.' | sort) \
           <(printf '%s\n' apps/admin-web/components/pos/terminal/usePosTabs.ts \
               apps/admin-web/components/pos/terminal/PosHeader.tsx \
               apps/admin-web/components/pos/terminal/CashSessionBar.tsx \
               apps/admin-web/components/pos/terminal/InvoiceTabs.tsx \
               apps/admin-web/components/pos/terminal/ProductSearchPanel.tsx \
               apps/admin-web/components/pos/terminal/CartPanel.tsx \
               apps/admin-web/components/pos/terminal/PaymentPanel.tsx | sort)  # rỗng
  ```
- **BR-02 (Tách = 0 pixel, 0 hành vi — `U50-2`).** Sau `U50-2`, `PosTerminal.tsx` ≤ **120** dòng (đã đạt ở `U50-2`);
  7 tệp `terminal/*` tồn tại; DOM/ảnh 3 route **0 px ở `U50-2`**; `data-pos-*` còn đủ; `pnpm test` không giảm.
  **Nghiệm thu `U50-4` (`D-394`):** `wc -l apps/admin-web/components/pos/PosTerminal.tsx` **≤ 160** — số đo thực **149 dòng
  ngày 03/12/2026**; phần tăng so với 120 do **đúng một** effect `keydown` (BR-06/§8.1) + wrapper
  `calc(100dvh - 52px - 2*var(--space-5))` (BR-11) + 3 nhánh render (đang tải / rỗng / lưới) buộc ở tệp này — tách tệp thứ 8
  sẽ trái BR-01. Kiểm: `wc -l apps/admin-web/components/pos/PosTerminal.tsx` ≤ 160;
  `pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts` ⇒ `12/13/14` khớp
  baseline **không** `--update`; `rg -n "data-pos-(dong|tab|tab-active|tab-moi|dong-bo)" apps/admin-web/components/pos`.
- **BR-03 (Giữ URL/query/API/pageSize — X4/D5/D6).** Bảng giữ nguyên:
  | Route | Tham số / lời gọi giữ nguyên |
  |---|---|
  | `pos/bill` | `?warehouseId=`; `GET /api/app/warehouse`; `GET /api/v1/pos/sessions/current?warehouseId=`; `POST /api/v1/pos/sessions/open`; `POST /api/v1/pos/sessions/{id}/close`; `POST /api/v1/pos/bills` (`Idempotency-Key: clientBillId`); `GET /api/v1/products/lookup?barcode=`; `GET /api/v1/products?q=&pageSize=8`; `GET /api/app/customer/danh-sach-phan-trang?keyword=&maxResultCount=6` |
  | `pos/bill/list` | `q,warehouseId,status,from,to,page`; `skipCount`, `maxResultCount=30` (**giữ 30**); `GET /api/v1/pos/bills`; `GET /api/app/warehouse`; `POST /api/v1/pos/bills/{id}/void` |
  | `pos/return` | `GET /api/v1/pos/bills?q=&maxResultCount=20`; `GET /api/v1/pos/bills/{id}`; `POST /api/v1/pos/returns` |
  Payload `thanhPayload` (`lib/pos.ts:302-328`) **không đổi**: không gửi `totalPayment/paidAmount/debtAmount`. Kiểm:
  `git diff -U0 "$BASE"...HEAD -- apps/admin-web/app apps/admin-web/components apps/admin-web/lib/pos.ts` không có dòng `-`
  đổi endpoint/query/tên tham số/`fetch(`/`pageSize`; `pnpm gen:api` rồi `git diff --exit-code packages/api-client/schema.d.ts`.
- **BR-04 (Giữ selector E2E).** Không bỏ: `tr[data-pos-dong="<sku>"]` (E2E `04-ban-le.spec.ts:58`), `[data-pos-tab]`,
  `[data-pos-tab-active]`, `[data-pos-tab-moi]`, `[data-pos-dong-bo]` (`PosTerminal.tsx:621,720-721,750`), `div.nh-card`
  chứa "Mở ca" (`04-ban-le.spec.ts:41-43`), heading `Bán lẻ tại quầy`, nhãn `Mở ca`, `Lưu (F9)`, `label` "Tiền đầu ca",
  `main span` chứa `Quầy:` (mask ảnh `02-dong.spec.ts:44-45`). Khối ca **giữ class `nh-card`** trên container kể cả khi bọc
  `Card` (tới `WP-51`). Kiểm: `rg -n "data-pos-dong|data-pos-tab|data-pos-tab-active|data-pos-tab-moi|data-pos-dong-bo|nh-card" apps/admin-web/components/pos`; 8 luồng E2E xanh.
- **BR-05 (Phím tắt F1/F3/F4/F6/F8/F9/F10 đúng Nhanh).** Bảng đầy đủ ở §4.1; `preventDefault` như hiện tại
  (`PosTerminal.tsx:547-585`). F1 mở tab · F3 focus ô tìm · F4 focus ô khách · F6 focus chiết khấu tổng · F8 focus ô tiền mặt ·
  F9 lưu · F10 lưu + in. Kiểm: Vitest bắn từng `keydown` và khẳng định đích (tab tăng 1, `document.activeElement` đúng ô,
  `fetch` gọi 1 lần với F9).
- **BR-06 (Phạm vi phím tắt + chống bấm lặp — vá A-15, `D-391`).** Chỉ xử lý khi **không** có `Ctrl/Alt/Meta`, **trừ đúng 2
  tổ hợp** `Ctrl+Enter` = Lưu (F9) và `Ctrl+Shift+Enter` = Lưu + in (F10) với guard `ctrlKey && !altKey && !metaKey`;
  **không** khi focus trong `contenteditable`; F9/F10 khi tab đang `saving` ⇒ **bỏ qua** (single-flight), không phát 2 POST;
  `Esc` đóng gợi ý tìm SP/khách, đóng dialog huỷ, **không** đóng tab. Kiểm: Vitest gõ `F1` khi focus `input` vẫn mở tab
  (đúng Nhanh), `Ctrl+F1` **không** mở tab, `Ctrl+Enter` phát 1 lần lưu, `Ctrl+Shift+Enter` mở route in, bấm F9 2 lần liên
  tiếp ⇒ 1 `fetch`; Playwright `Esc` đóng gợi ý. **BR-06 chỉ thi công ở `U50-3`** (U50-2 giữ nguyên hành vi cũ — §8.1).
- **BR-07 (Quét mã 3 chế độ — `D-387`).** `ToggleGroup` chọn chế độ, `aria-label` bắt buộc; 3 chế độ **định nghĩa tạm**
  (tên/ngữ nghĩa Nhanh **chưa đo** ⇒ ghi nợ khảo sát, không phải "đề xuất" mở):
  1. `scan` (mặc định) — ưu tiên `barcode` khi chuỗi khớp `/^[0-9A-Za-z._-]{6,}$/` (`:184`), thêm dòng/SL+1, xoá ô, focus lại.
  2. `search` — gõ ≥ 2 ký tự, debounce 250 ms, gọi `/products?q&pageSize=8`, chọn bằng mũi tên/Enter.
  3. `quantity` — nhập SL trước, lần quét kế tiếp thêm đúng SL đó.
  Chế độ **không** đổi payload/API. Kiểm: Vitest 3 chế độ; Playwright quét `barcode` thật (fixture) ⇒ thêm dòng; đổi chế độ ⇒
  `aria-pressed`/`data-state="on"` đúng 1 mục. Tên/ngữ nghĩa chưa khớp Nhanh ⇒ ghi nợ; **BR-07 chỉ ở `U50-3`**.
- **BR-08 (Quét trùng ⇒ SL + 1).** Cùng `sku` đã có dòng ⇒ `quantity + 1`, **không** thêm dòng thứ hai (`:233-240`); Enter khi
  danh sách gợi ý có kết quả ⇒ chọn kết quả **đầu** (`:768-773`). Kiểm: Vitest gọi `themDong` 2 lần ⇒ 1 dòng, `quantity = 2`;
  Playwright quét 2 lần ⇒ `tr[data-pos-dong]` = 1, ô SL = 2.
- **BR-09 (Đa tab + F5 không mất hoá đơn).** Tab lưu IndexedDB `posBills` khoá `clientBillId` (`lib/pos.ts:217-286`); khôi phục
  sắp theo `taoLuc` (`:102-122`); đóng tab cuối ⇒ luôn còn ≥ 1 tab mới; IndexedDB lỗi ⇒ hiện `loiHeThong` **không** sập màn
  (`:112-116,130-131`). `clientBillId` = khoá idempotency, **không** đổi giữa các lần gửi. Kiểm: Vitest/fake-indexeddb thêm 2
  tab ⇒ reload ⇒ đúng thứ tự; Playwright F5 sau khi thêm dòng ⇒ dòng còn; chặn IndexedDB ⇒ có cảnh báo, không `throw`.
- **BR-10 (Mở tab < 100 ms — đo được).** Từ click `+ HĐ mới`/F1 tới khi tab mới `data-pos-tab-active="1"` và con trỏ ở ô tìm
  **p95 < 100 ms** trên máy dev, **không** gọi mạng; đo bằng `performance.mark/measure` trong Playwright 20 lần (fixture, warm).
  Ghi số đo vào testplan `U50-4`. Nguồn ngưỡng: [`04`](../nhanh/04-web-admin-nextjs.md) §10 "POS mở tab mới < 100ms".
  Không đạt ⇒ tối ưu (đã đúng: `setState` trước, `luuTab` bất đồng bộ `:138-144`).
- **BR-11 (Toàn màn hình — `D-388`, định nghĩa đo được).** POS dùng **toàn bộ vùng nội dung** của shell hiện tại: wrapper gốc
  cao `calc(100dvh - 52px - 2*var(--space-5))` (52px là hằng hình học được phép — `01` §17.5 A), cột giỏ `overflow:auto` +
  `min-height:0`; không cuộn **trang** ở `1280×800` (`document.scrollingElement.scrollHeight <= clientHeight`);
  dải tab + đầu trang dính trong vùng nội dung; `scrollWidth <= clientWidth`. **Giữ shell** — bỏ shell/route group riêng
  **không** làm ở `WP-50` (cần WP riêng + `D-xx`; `D-388` (b)).
  Kiểm: Playwright 1280×800 đo 3 chỉ số; ảnh §7.
- **BR-12 (Thanh toán đa phương thức + thiếu tiền ghi công nợ).** Nhiều dòng thanh toán (`payments[]`), nút thêm "số còn lại"
  (`tong.phaiTra - tong.daTra`, `:1076`); `tienThua` và `conNo` loại trừ nhau (`lib/pos.ts:199-200`); `conNo > 0` ⇒ hiện
  "Hạn thanh toán (bắt buộc khi ghi nợ)" (`:1020-1032`) và **không** chặn lưu ở UI (server quyết). Không đổi cách gửi
  `customerGivenAmount/pointsUsed/dueDateUtc`. Kiểm: Vitest `tinhTam` 2 nhánh; Playwright thu thiếu ⇒ hiện "Còn nợ" + ô hạn;
  payload có `payments` nhiều mục.
- **BR-13 (Chiết khấu: chỉ 1 trong 2).** Có chiết khấu **dòng** ⇒ ô "Chiết khấu tổng (F6)" **disabled** + giải thích; có chiết
  khấu **tổng** ⇒ các ô CK dòng **disabled** + giải thích; server vẫn chặn (`0004` — chú thích `lib/pos.ts:115`). Không tự
  sửa số; lỗi server hiện mã. Kiểm: Vitest nhập CK dòng ⇒ ô tổng `disabled`; Playwright cố nhập cả hai ⇒ UI chặn/lỗi mã.
- **BR-14 (Offline outbox idempotent).** Mất mạng/`5xx` ⇒ `dayVaoOutbox` (`lib/pos.ts:288-293`), thông báo "MẤT MẠNG…"
  (`:427-447`); nút `Đồng bộ n` (`data-pos-dong-bo`) gửi lại **đúng** `Idempotency-Key = clientBillId`; thành công hoặc
  `eCommerce:Pos:0026` ⇒ xoá outbox, không tạo bill thứ hai (`:449-492`). Không lưu token/localStorage (chỉ dữ liệu hoá đơn).
  Kiểm: Vitest mock `fetch` ném ⇒ outbox 1 mục; gửi lại 2 lần ⇒ 1 POST hiệu lực/không nhân đôi; Playwright offline ⇒ badge
  `Đồng bộ 1` rồi online ⇒ biến mất.
- **BR-15 (A-02 — tab hoá đơn ngữ nghĩa `tab`).** Dùng `Tabs`/`TabsList`/`TabsTrigger` (`D-389`: cao **38 comfortable /
  34 compact** theo `D-354`; `packages/ui/src/primitives/Tabs/Tabs.tsx:10-66`,
  Radix giữ `role=tab`, `aria-selected`, `aria-controls`, `←/→/Home/End`); tab hiện tại `aria-selected=true`; nút đóng là
  `IconButton` **riêng** (không lồng trong trigger) có `aria-label="Đóng tab HĐ {n}"`; `data-pos-tab` + `data-pos-tab-active`
  đặt trên **trigger**. Mỗi `TabsTrigger` có `TabsContent` panel **rỗng** `forceMount className="hidden"` để `aria-controls`
  trỏ tới phần tử có thật; nội dung thật của **mọi** tab vẫn nằm trong state/không unmount dữ liệu; **không** đưa nội dung
  thật vào `TabsContent`.
  Kiểm: axe 0; Vitest `getByRole("tab")` + `ArrowRight` đổi tab; `rg -n 'role="tab"' apps/admin-web/components/pos` = 0
  (không tự khai). **Chỉ ở `U50-3`.**
- **BR-16 (A-05 — ô giỏ có nhãn).** `EditableGrid` với `labels.cell(cột, dòng)` (`EditableGrid.tsx:196`), `rowLabel` = tên SP
  hoặc `SKU`; **không** placeholder-only; ô SL `type="quantity"`, đơn giá `type="money"`, CK dòng `type="money"`; `enterCreatesRow={false}`
  (không tự thêm dòng rỗng), `minRows={0}`, `rowProps` gắn `data-pos-dong`. Giỏ rỗng: **app** render "Chưa có món nào…"
  cạnh grid khi `rows.length === 0` (pattern không có `emptyMessage`). Kiểm: `getByLabelText(/Số lượng.*Áo thun/)` thấy ô;
  axe 0; Vitest 0 input thiếu tên. **Chỉ ở `U50-3`.**
- **BR-17 (A-03 + A-07 — nhãn thanh toán, huỷ bằng dialog).** Mỗi dòng thanh toán: chọn phương thức có `FormField`/`aria-label`
  "Phương thức thanh toán dòng {n}", ô tiền có nhãn "Số tiền dòng {n}"; ô "Tiền khách đưa", "Chiết khấu tổng", "Điểm tiêu",
  "Hạn thanh toán" có nhãn chương trình (không chỉ `span`/`placeholder`). Huỷ hoá đơn (`VoidBillButton.tsx:38`) thay
  `window.prompt` bằng `AlertDialog` + `Textarea` lý do: `aria-labelledby`, focus trap, `Esc`, trả focus về nút `Huỷ`, lỗi
  `role="alert"`, single-flight `dangGui`. Kiểm: axe 0; Vitest mở dialog ⇒ focus trong dialog, `Esc` đóng, focus về trigger;
  `rg -n "window.prompt" apps/admin-web/components/pos` = 0. **Chỉ ở `U50-3`.**
- **BR-18 (Esc/Tab/mũi tên/focus nhìn thấy).** Ma trận §4.1; ring `--focus-ring-color` thấy ở mọi control; `Esc` đóng
  popover/dialog (không đóng tab); `Tab/Shift+Tab` theo thứ tự DOM; trong `EditableGrid` `Enter` xuống dòng cùng cột,
  `ArrowUp/Down` đổi dòng, `Esc` hoàn nguyên ô; `Tabs` `←/→`; dialog giữ focus. Kiểm: Vitest ma trận phím; axe 0.
  **Không** dùng `role="grid"`. **Chỉ ở `U50-3`.**
- **BR-19 (i18n).** Mọi chuỗi 3 route + 3 component qua `next-intl`; **không** thêm namespace (giữ 6); khoá mới dưới
  `common.pos.*` (§5.1); `vi` gốc, `en` phủ **100%**; **giữ nguyên văn** các chuỗi E2E: `Bán lẻ tại quầy`, `Mở ca`,
  `Quét mã vạch hoặc gõ tên/mã/SKU…`, `Lưu (F9)`, `Đã thu`, `Đã lưu hoá đơn`, `Chưa có món nào`, `+ HĐ mới`, `Quầy:`.
  Kiểm: `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0; `rg -nP '[\x{00C0}-\x{1EF9}]'` trên 3 route + 3 component
  (`-g '!*.test.*'`, bỏ comment) = 0.
- **BR-20 (Token + AA, không hex).** Chỉ token `02` cho màu/cỡ/khoảng cách/bo góc; **0** hex/rgb trong tệp `.tsx` phạm vi.
  Cặp AA (số `09` §3.13): `--text`/`--surface` 17.85 · `--text-muted-strong`/`--surface` 7.58 · `--link-text` 4.90 ·
  trắng/`--action-primary` 5.48 · `--border-strong` 4.76 (UI ≥ 3) · `--focus-ring-color` 4.90 (UI). Theme tối **chỉ**
  Storybook tới `WP-51` (`D-344`). Kiểm: `rg -n '#[0-9a-fA-F]{3,8}|rgba?\('` trên 3 route + 3 component = 0;
  `pnpm --filter @ecommerce/ui contrast` xanh; axe sáng + tối (story) = 0 serious/critical.
- **BR-21 (Ba trạng thái — X3).** `pos/bill`: chưa có kho ⇒ khối "Chưa có KHO đang hoạt động" + link tồn (`pos/bill/page.tsx:35-50`);
  chưa mở ca ⇒ khối mở ca (`!session`); giỏ rỗng ⇒ **app** render "Chưa có món nào…" **cạnh** `EditableGrid` khi
  `rows.length === 0` (giữ `02-dong.spec.ts:37`); lỗi lưu ⇒ `tab.loi` + `role="alert"`; lỗi hệ thống ⇒
  dải `--danger-soft` + `role="alert"`. `pos/bill/list`: rỗng ⇒ "Chưa có hoá đơn nào khớp bộ lọc" (**empty ≠ error**); lỗi tải ⇒
  dải lỗi kèm mã + `role="alert"`. `pos/return`: chưa tìm ⇒ hướng dẫn; không khớp ⇒ "Không thấy hoá đơn nào khớp số hoá đơn";
  lỗi API ⇒ mã + thông điệp; thành công ⇒ dải xanh `role="status"`. Kiểm: route/story 3 trạng thái; Vitest empty không
  `role=alert`; axe 0.
- **BR-22 (Màn hẹp).** ≥ 1280 là chính; **1024 không vỡ**: grid POS chuyển 1 cột (rail xuống dưới, thứ tự DOM main trước),
  bảng giỏ cuộn ngang, `document.scrollingElement.scrollWidth <= clientWidth`; **< 1024** không dựng Drawer (`D-371`).
  `Templates/POS` có biến thể hẹp trong story. Kiểm: Playwright 1280/1024 chụp + đo `scrollWidth`; axe 0.
- **BR-23 (Ảnh dự kiến đổi — đúng §7).** `U50-2`: **0 ảnh**. `U50-3`: đúng **3 ảnh route** `12-pos-bill.png`,
  `13-pos-bill-list.png`, `14-pos-return.png` + **4 ảnh story mới** `Templates/POS`. 24 ảnh route còn lại + mọi ảnh story cũ
  **0 px**. Khác biệt ngoài danh sách ⇒ `qa` coi **đỏ**. Kiểm: Playwright visual chỉ 3 PNG route đổi; harness story thêm đúng 4.
- **BR-24 (0 gói mới + ngân sách + cổng).** `package.json`/`pnpm-lock.yaml` **0 diff**; không import thư viện mới; route
  `pos/bill` không vượt ngân sách `D-361`; `pnpm lint`/`typecheck`/`test`/`build` + `build-storybook` xanh; số ca test **không
  giảm**. Kiểm: `git diff --exit-code "$BASE"...HEAD -- apps/admin-web/package.json packages/ui/package.json pnpm-lock.yaml`;
  `pwsh -File tools/kiem-ngan-sach-bundle.ps1` exit 0; các cổng `U2` (`ui-pipeline` §2).

> **Phân kỳ thi công (bắt buộc):** `U50-2` = **chỉ** tách cơ học, **0 hành vi** — **không** làm BR-06, BR-07, BR-15, BR-16,
> BR-17, BR-18 (đây là hành vi/vá a11y mới, thuộc `U50-3`; `01` §17.1 #2, §17.7 #5). `U50-2` giữ nguyên `luu` hiện tại
> (không thêm guard `saving`). Test của BR-06/07/15–18 chạy ở `U50-4` sau `U50-3`.

### 1.5 Câu hỏi đã chốt (`D-387`…`D-391`) — giữ để tra cứu

| # | Câu hỏi | Đã chốt | Hệ quả |
|---|---|---|---|
| **UI-50-Q1** | 3 chế độ quét của Nhanh tên/ngữ nghĩa gì? | **`D-387`:** nhận `scan`/`search`/`quantity` là định nghĩa tạm cho BR-07; dựng + test ở `U50-3`; **không** thêm gói; tên/ngữ nghĩa Nhanh **chưa đo ⇒ ghi nợ khảo sát**. | §1.4 BR-07, §4.1–§4.2 |
| **UI-50-Q2** | Toàn màn hình: bỏ shell hay lấp đầy `main`? | **`D-388`:** (a) **giữ shell**, POS lấp đầy `main`; (b) bỏ shell/route group riêng **không** làm ở `WP-50` — cần WP riêng + `D-xx`. | BR-11, §3.2, §8.4 |
| **UI-50-Q3** | Cao dải tab + số đo POS chưa có? | **`D-389`:** `Tabs` **38 comfortable / 34 compact** theo `D-354`; route POS = **38**; ảnh `12-pos-bill.png` rebaseline **đúng 1 lần** ở `U50-3`; **không** override 34. Số còn lại (rail 340, chữ giỏ 13, dòng 48/40) là "đề xuất — chưa đo". | §2, §3.2, §3.5, §7.1 |
| **UI-50-Q4** | 2 prop additive cho `EditableGrid`? | **`D-390`:** đúng `rowProps` + `showRowNumber`, chữ ký `01` §17.4 (`& Record<string,string\|number\|undefined>`), `rowNumber` 1-based, mọi `<tr>` dữ liệu, **không** `<tfoot>`, mặc định `true`; **không** thêm `max`/`emptyMessage`; giỏ rỗng do **app** render. | §1.2, §6.4, BR-16/BR-21 |
| **UI-50-Q5** | `Ctrl+Enter` gán nghĩa gì? | **`D-391`:** `Ctrl+Enter` = Lưu (F9); `Ctrl+Shift+Enter` = Lưu + in (F10); guard `ctrlKey && !altKey && !metaKey`; giữ single-flight `saving`; F9/F10 nguyên; đây là **bổ sung của ta** (Nhanh không có). | BR-06, §4.1 |
| **UI-50-Q6** | QR chuyển khoản trên hoá đơn in? | **Ngoài phạm vi** `WP-50`; giữ `D-376` (không mở lại), route in `WP-49` không đổi. | §1.3, §2 |

Không còn câu **mở** cho `decider`; `Q1`/`Q3` còn **nợ đo** (ghi ở §7.3/§8.4), không chặn `U50-2`. 

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện tại ↔ đích

Nguồn Nhanh: [`01`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1 (token), §2.2 (khung nhìn: topbar 52px, header bảng 36px, body
14px), §4.3 (7 pattern, POS đa tab + F1–F10), §4.4 (nhãn vi, tiền, ngày); [`04`](../nhanh/04-web-admin-nextjs.md) §5 #12–#14
(mô tả + AC), §6.3 (sơ đồ bố cục POS, bắt buộc đa tab/quét/thanh toán/chiết khấu), §10 (hiệu năng). **Không có ảnh/HTML đo
pixel POS** trong `evidence/` ⇒ mọi số POS của Nhanh ghi "chưa đo".

| Hạng mục | Nhanh (nguồn) | Hiện tại (đo N171) | Đích `WP-50` | Xử lý |
|---|---|---|---|---|
| Khung màn | full-screen (sơ đồ `04` §6.3; `04` §5 #12 ghi "full-screen") | trong `ShellChrome`, `main` có padding (`[business]/layout.tsx:38-48`; không có `pos/layout.tsx`) | lấp đầy `main` bằng wrapper `calc(100dvh - 52px - 2*var(--space-5))`, giỏ tự cuộn; **giữ shell** | **cố ý** (`D-388`) |
| Topbar / Sidebar | 52px `#252B36`; ~256/64 (`01` §2.2) | shell `WP-47` | giữ | 0 |
| Nền app / thẻ | `#E2E6ED`; card trắng viền `#DEE2E6` (`01` §2.1, `04` §3.1) | `--surface-app` / `Card` (`02` S3) | token | cố ý (S3) |
| Dải tab hoá đơn | **chưa đo**; sơ đồ `[HĐ 1 ×][HĐ 2 ×][+]` | `div` cao **34px**, chữ 12px, gạch chân 2px `--primary` (`PosTerminal.tsx:713-753`) | `Tabs` + `role=tab`, cao **38 comfortable / 34 compact** (`D-354`, `D-389`); route POS = **38**; ảnh `12` rebaseline **1 lần** ở `U50-3` | vá A-02; **không** override 34 |
| Rail thanh toán | **chưa đo**; cột phải trong sơ đồ | `1fr 340px` (`:758`), 3 thẻ dọc | 340px, `Card`, sticky trong `main` | giữ số đo |
| Giỏ — dòng | hàng 48–56px (`04` §3.1) | không đặt cao; input 36px trong ô `py-2`, chữ 12px (`:817-903`) | dòng ≥ 48 (compact 40), chữ **13px**, input 36/32 (đề xuất — chưa đo) | `EditableGrid` |
| Giỏ — ô SL/Giá/CK | **chưa đo**; sơ đồ cột `SP ĐVT SL Giá CK Tổng` | 3 input `width 80/110/90`, **không nhãn** (`:854-884` — A-05) | 3 cột số + nhãn chương trình; cột STT 40px của pattern (ẩn bằng `showRowNumber={false}` nếu cần — `D-390`) | vá A-05 |
| Ô tìm/quét | ô đầu trang, F3 (`04` §6.3; `01` §4.3) | input full-width, placeholder có "(F3)" (`:762-774`) | input + `Kbd F3` + `ToggleGroup` 3 chế độ | BR-07 |
| Nút chính | xanh lá `#059669` (`01` §2.1) | `.nh-btn` (nền trắng), nút Lưu cũng `.nh-btn` (`:1105-1112`) | `Button variant="primary"` = `--action-primary` `#047857` (`D-356`, 5.48) | 0 (đã duyệt) |
| Link/ID | `#0C83FF` (`01` §2.1) | `--primary` (3.68) | `--link-text` `#0A6FD9` (4.90) | AA |
| Phương thức thanh toán | 4 icon (tiền mặt/CK/quẹt/điểm) + trả góp/khác (`04` §5 #13) | 6 mục `PAYMENT_OPTIONS` (`lib/pos.ts:37-44`) | giữ 6 mục (hợp đồng dữ liệu `D-33/D-38`) | **cố ý** |
| Tiền | `150,000` (`01` §4.4) | `money()` → `1.470.000` (dấu chấm) | giữ dấu chấm (`D-347`) | **cố ý** |
| Ngày/giờ | `09:56 18/11` (`01` §4.4) | `dateTime()` → `18/11/2026 09:56` | giữ `dd/MM/YYYY HH:mm` (`D-347`) | **cố ý** |
| Cỡ trang DS | **chưa đo** | `PAGE_SIZE = 30` (`list/page.tsx:8`) | giữ 30 | **cố ý** (D6) |
| Mở tab mới | < 100 ms (`04` **§10**) | `setState` + IDB async (`:138-144`) | đo p95 < 100 ms | BR-10 |
| QR trên hoá đơn | có (`04` §6.3) | `WP-49` hoãn (`D-376`) | không đổi route in | Q6 |

**Chỗ cố ý khác Nhanh + lý do:**

1. **Giữ shell** thay vì full-screen tuyệt đối — `D-388` (bỏ shell cần WP riêng + `D-xx`).
2. **Tiền `vi` dấu chấm** (`D-347`) — đổi sang phẩy phá 0 pixel và re-baseline mọi ảnh.
3. **Tab hoá đơn 38px** (comfortable), không giữ 34px của `div` cũ — `D-389` áp `D-354` cho `Tabs`; ảnh `12` rebaseline **một lần**
   ở `U50-3`; **không** override 34 tại call site.
4. **6 phương thức thanh toán** — số là hợp đồng dữ liệu server; Nhanh chỉ hiện 4 icon.
5. **Không QR** trên bản in — `D-376`, `WP-49`.
6. **Không thêm trả góp/điểm nghiệp vụ** — chỉ hiển thị đúng hợp đồng hiện có.

---

## §3. Giải phẫu

### 3.1 Quy ước chung (kế thừa `09` §3.1 — bắt buộc)

- **Token, không hex:** mọi màu/khoảng cách/bo góc/bóng đọc `var(--…)`; hằng hình học literal chỉ `1px` viền, `2px`
  gạch chân/offset focus, icon `16/20px`.
- **Component ở đâu** (`01` §3.2–§3.3): `Templates/POS` là **story T2**; tìm SP/gọi API/IndexedDB là **T3** ở
  `apps/admin-web/components/pos/**`; `packages/ui` **0** gọi API, **0** chuỗi nghiệp vụ (nhận `labels`).
- **Không dựng lại primitive:** màn **ghép** `Tabs`, `EditableGrid`, `Kbd`, `ToggleGroup`, `Button`, `Input`, `Select`,
  `FormField`, `Card`, `Alert`, `AlertDialog`, `EmptyState`, `ErrorState` — đã có.
- **Nhãn qua `labels`** (`D-353`): app đọc `useTranslations`/`getTranslations` rồi truyền; story/test được phép chuỗi mẫu.
- **Trạng thái chung:** `default · hover · focus-visible · disabled · loading · error/empty`; nút gửi async dùng
  `Button loading` + single-flight.
- **Theme tối:** app phát `light` tới `WP-51`; ảnh tối **chỉ** Storybook. **Compact:** chỉ Storybook.

### 3.2 Khung màn `pos/bill` (5 khối)

| Khối | Nội dung | Nguồn hiện tại | Đích |
|---|---|---|---|
| **Đầu trang** (`PosHeader`) | `h1` "Bán lẻ tại quầy" 20/600 · dòng "Quầy: {kho} · Ca {số} · mở {tiền} · {n} hoá đơn" 12px `--text-muted-strong` · phải: `Đồng bộ n` (`data-pos-dong-bo`) · `Mở ca/Kết ca` · link `DS hoá đơn` · `Trả hàng` · **2 dải** thông báo `thongBao`/`loiHeThong` | `:602-649` | `Button` secondary/ghost; `Badge` trạng thái ca; dòng "Quầy:" **giữ chữ** (mask ảnh); 2 dải `Alert` `role=status/alert` |
| **Ca thu ngân** (`CashSessionBar`) | chưa ca: "Chưa mở ca ⇒ không bán được…" + "Tiền đầu ca" + nút `Mở ca`; có ca: "Kết ca {số}…" + "Tiền bàn giao" + "Chi phí khác" + nút `Kết ca (không quay ngược được)` + `Đóng` | `:652-710` | `Card` **giữ class `nh-card`**; `FormField` + `Input type=number`; nút primary cho `Mở ca`/`Kết ca` |
| **Dải tab** (`InvoiceTabs`) | tab `HĐ {i}` + dấu `⏳`/`⚠` theo `trangThai`; nút đóng `×`; nút `+ HĐ mới (F1)` | `:713-753` | `Tabs` (`role=tablist`), cao **38** comfortable / 34 compact (`D-389`); `Badge`/icon trạng thái kèm **chữ** cho AT; `Kbd` bên nút |
| **Cột trái** | ô tìm/quét + popover kết quả; bảng giỏ; dải gợi ý phím | `:761-908` | `ProductSearchPanel` + `CartPanel`; `ToggleGroup` chế độ quét; `Kbd` |
| **Cột phải (rail 340)** | khách hàng (F4) + gợi ý; tổng tiền (Tiền hàng/VAT/CK tổng/Điểm/Phải trả/Tiền khách đưa/Đã thu/Thối/Nợ/hạn); thanh toán nhiều dòng + nút thêm; nút `Lưu (F9)` / `Lưu + in (F10)`; mã chống trùng | `:913-1117` | `PaymentPanel` (**gồm khối khách + `Row` cục bộ**); `Card`; `FormField`; `Button` primary; `Alert` lỗi `role="alert"` |

Bố cục: `grid-template-columns: minmax(0,1fr) 340px; gap: var(--space-3); align-items:start`. `≤1024`: 1 cột, rail xuống
dưới. Wrapper POS gốc cao `calc(100dvh - 52px - 2*var(--space-5))`; vùng giỏ `overflow:auto` + `min-height:0` để **trang không
cuộn** ở 1280×800 (`D-388`; 52px là hằng hình học, không thêm token).

### 3.3 `pos/bill/list` (261 dòng)

| Phần | Hiện tại (`list/page.tsx`) | Đích |
|---|---|---|
| Header | `:88-102` `h1` "Hoá đơn bán lẻ" + `{n} hoá đơn` + 2 link | `PageHeader` (description = tổng) + `Button` secondary |
| Lọc | `:105-135` form GET 3 ô + `Lọc` | **Form GET mỏng** (`Card` + `FormField` + `Input`/`<select>` + `Button`), `method="get"` + `action=/{business}/pos/bill/list`, đúng **3 ô** `q`/`warehouseId`/`status` (giữ `from`/`to` ẩn, `page` về 1) — **không** dùng `FilterBar` (nó luôn render menu "lưu bộ lọc" `FilterBar.tsx:320-322,370-382` và `onSubmit` luôn `preventDefault` `:239-242` ⇒ trái "GET round-trip + không menu lưu") |
| Bảng | `:143-233` 12 cột, `text-[12px]`, tiền `tabular`, icon thanh toán | `DataTable` (wrapper client nếu cần) + `Badge` trạng thái; nhãn cột 13px; **giữ cột + icon** |
| Rỗng/lỗi | `:137-141,162-168` | `ErrorState` + mã (`eCommerce.Pos`) / `EmptyState` "Chưa có hoá đơn nào khớp bộ lọc" |
| Thao tác | `In` (link tab mới) + `VoidBillButton` | `Link` + `Button` ghost mở `AlertDialog` (BR-17) |
| Phân trang | `:235-258` `aria-disabled` + `pointerEvents:none` | `Pagination` biên `disabled` thật (giữ `PAGE_SIZE=30`) |

### 3.4 `pos/return` (356 dòng)

| Phần | Hiện tại (`ReturnForm.tsx`) | Đích |
|---|---|---|
| Tìm HĐ gốc | `:146-190` input + `Tìm` + select kết quả | `FormField` + `Input` + `Combobox`/`Select`; nhãn chương trình; `Kbd` gợi ý (nếu có) |
| Lỗi/kết quả | `:192-204` hex `#ecfdf5`/`#065f46` | `Alert tone="danger"` `role="alert"` / `tone="success"` `role="status"` |
| Tóm tắt HĐ | `:206-215` 4 ô | `DescriptionList` (`columns={3}` — 4 mục tự xuống dòng; kiểu chỉ 1/2/3) hoặc 4 ô `Card` lưới |
| Dòng trả | `:217-270` bảng 7 cột, ô SL trả | `EditableGrid` (`type="quantity"`, `readOnly` cột tính); **không** có prop `max` — chặn bằng `invalid` + kẹp `toiDa` trong `onChange` (BR-16, `D-390`) |
| Phí/phương thức/ghi chú | `:272-311` | `FormField` + `Input`/`Select`; nhãn |
| Tổng + lưu | `:313-328` | `Card` + `Row` cục bộ (như hiện tại, **không** tạo `TotalsRow`); `Button primary` "Lưu phiếu trả" + single-flight; câu "số LƯU do server tính" |
| Breadcrumb | `return/page.tsx:13-19` | `Breadcrumb` ("Bán hàng / Trả hàng") |

**Giữ:** trả **chỉ từ hoá đơn** (`D-42`), `toiDa = quantity − returnedQuantity`, công thức ước tính
`hàng trả − phí ⇒ trừ nợ ⇒ hoàn tiền` (`:97-101`), payload `{retailBillId, returnFeeAmount, refundMethod, note, lines}`,
`router.refresh()`.

### 3.5 Trạng thái theo thành phần

| Thành phần | default | hover | focus-visible | active/chọn | disabled | loading | lỗi |
|---|---|---|---|---|---|---|---|
| `Button` (Lưu/Lưu+in/Mở ca) | primary/secondary | `--action-primary-hover`/`--surface-alt` | ring | — | `dangGui`/`dangMoCa` | nhãn "Đang…" + spinner | — |
| `Input` giỏ/SL/giá/CK | 36px, `--border` | — | ring 3px `--focus-ring-color` | — | theo `readOnly` | — | `aria-invalid` + chữ `--danger-on-soft` |
| `Tabs` hoá đơn | tab **38** (compact 34) | `--surface-alt` | ring | `aria-selected`, gạch 2px `--link` (`Tabs.css:39`) | — | dấu `⏳` | dấu `⚠` + `Alert` |
| `ToggleGroup` chế độ | rãnh `--surface-alt` | nền nhạt | ring | nền `--surface` + viền trong `--border-strong` (4.76) | — | — | — |
| `Kbd` | tĩnh 20px | — | — | — | — | — | — |
| `EditableGrid` | dòng ≥48 | `--surface-row-hover` | ring ô | — | `readOnly` | 3 skeleton | khối lỗi + `Thử lại` |
| `AlertDialog` huỷ | — | — | ring | — | `dangGui` | "Đang huỷ…" | `role="alert"` |
| `DataTable` DS | 52px | hover dòng | ring | — | — | `PageSkeleton` | `role=alert` + retry |

### 3.6 Theme tối, compact, tương phản

- **Tối/compact chỉ story** `Templates/POS` (`D-344`); route app phát sáng tới `WP-51`.
- Compact: `--row-h` 52→40, `--control-h` 36→32; ô giỏ 32 vẫn vừa dòng 40; tỉ lệ **không đổi**.
- Cặp AA dự kiến (nguồn `09` §3.13 / `02` §2.1 §3.10): `--text`/`--surface` **17.85** · `--text-muted-strong`/`--surface` **7.58** ·
  `--link-text`/`--surface` **4.90** · trắng/`--action-primary` **5.48** · `--border-strong`/`--surface` **4.76** (UI) ·
  `--focus-ring-color`/`--surface` **4.90** (UI) · `--danger-on-soft`/`--danger-soft` **7.60** · `--success-on-soft` **≥ 7.29** ·
  `--warning-on-soft` **≥ 6.68** (🔶 `a11y` đo lại `U50-4`). **Cấm** `--text-muted` trên `--surface-app` (4.43).

### 3.7 Ba trạng thái theo route (X3)

| Route | loading | empty | error |
|---|---|---|---|
| `pos/bill` | không skeleton; `dangTai` (state của `usePosTabs`) ⇒ `aria-busy` + "Đang mở quầy…" — **chỉ render ở `U50-3`**; `U50-2` **không** render khối này (0 pixel) | chưa có kho ⇒ khối kho; chưa ca ⇒ khối mở ca; giỏ rỗng ⇒ app render "Chưa có món nào…" cạnh grid | lỗi lưu ⇒ `tab.loi`; lỗi ca/đồng bộ ⇒ dải `role="alert"` |
| `pos/bill/list` | `PageSkeleton list` (server render) | "Chưa có hoá đơn nào khớp bộ lọc" | dải lỗi + mã; nút `Lọc` giữ để thử lại |
| `pos/return` | nút `Tìm`/`Lưu` loading | chưa tìm / không khớp ⇒ câu hướng dẫn | `Alert role="alert"` + mã lỗi |

> **`null` vs `0`:** `null`/`undefined` ⇒ `—` (`common.notAvailable`); `0` hợp lệ (nợ 0, đã thu 0) vẫn hiện `0`.

---

## §4. Hành vi

### 4.1 Bàn phím (ma trận — mỗi dòng là yêu cầu test)

| Bề mặt | Phím | Hành vi |
|---|---|---|
| Toàn màn POS | `F1` | Mở tab hoá đơn mới, chuyển sang tab mới, focus ô tìm (`:550-553`) |
| Toàn màn POS | `F3` | Focus ô tìm/quét (`:554-556`) |
| Toàn màn POS | `F4` | Focus ô khách hàng (`:558-560`) |
| Toàn màn POS | `F6` | Focus ô chiết khấu tổng (`:562-564`) |
| Toàn màn POS | `F8` | Focus ô "số tiền mặt khách đưa" (`:566-568`) |
| Toàn màn POS | `F9` | Lưu hoá đơn (không in) (`:570-572`) |
| Toàn màn POS | `F10` | Lưu + mở route in tab mới (`:574-576`; `:416-418`) |
| Toàn màn POS | `Ctrl+Enter` | **Lưu** = F9 (`D-391`); guard `ctrlKey && !altKey && !metaKey` |
| Toàn màn POS | `Ctrl+Shift+Enter` | **Lưu + in** = F10 (`D-391`); cùng guard, `shiftKey` bắt buộc |
| Dải tab | `←/→`, `Home/End`; `Enter/Space` | Radix `Tabs` đổi tab; `Tab` tới nút đóng; nút đóng có tên |
| Ô tìm/quét | `Enter` | Có gợi ý ⇒ thêm kết quả **đầu** (`:768-773`); ô trống/không gợi ý ⇒ không làm gì |
| Kết quả tìm (A-12) | `↑/↓`; `Enter`; `Esc` | Di chuyển `option` (roving), chọn, đóng + trả focus về ô tìm |
| Giỏ `EditableGrid` | `Tab/Shift+Tab`; `Enter`; `↑/↓`; `Esc` | Theo thứ tự ô; Enter xuống ô cùng cột dòng kế (dòng cuối: **không** thêm dòng — `enterCreatesRow=false`); mũi tên đổi dòng; Esc hoàn nguyên ô |
| Rail thanh toán | `Tab`; `Enter` | Tới ô phương thức/số tiền/nút thêm; Enter ở ô "tiền mặt" thêm dòng (giữ `:1090-1096`) |
| `AlertDialog` huỷ | `Tab/Shift+Tab`; `Esc`; `Enter` | Focus trap trong dialog; Esc đóng + trả focus về `Huỷ`; Enter submit khi hợp lệ |
| Toàn màn | `Esc` | Đóng gợi ý tìm SP/khách; đóng dialog; **không** đóng tab hoá đơn |
| Mọi control | `Tab` | Focus ring `--focus-ring-color` thấy rõ (`:focus-visible`) |

Phím tắt toàn cục: **đúng một** effect `window.addEventListener("keydown", …)` đặt trong `PosTerminal.tsx` (hàm cục bộ
trong cùng tệp nếu cần tên — **không** thêm hook/tệp thứ 8); **bỏ qua** khi `Ctrl/Alt/Meta`, **trừ đúng** `Ctrl+Enter` và
`Ctrl+Shift+Enter` (`D-391`), và bỏ qua F9/F10 khi tab `saving` (BR-06 — **chỉ** ở `U50-3`). Mỗi dòng là ca Vitest
`user-event`/Playwright; `a11y` chạy lại `U50-4`.

### 4.2 Quét mã / tìm sản phẩm

1. Gõ ≥ 2 ký tự ⇒ debounce **250 ms** (`:171-227`).
2. Chuỗi khớp `/^[0-9A-Za-z._-]{6,}$/` ⇒ `GET /api/v1/products/lookup?barcode=` **trước**; có `sku` ⇒ 1 kết quả.
3. Không có ⇒ `GET /api/v1/products?q=&pageSize=8`; lọc bỏ dòng thiếu `sku`.
4. Chọn (chuột/Enter) ⇒ `themDong`: trùng `sku` ⇒ `quantity + 1`; mới ⇒ dòng `quantity=1`, `unitPrice=price ?? 0`,
   `discountAmount=0`, `vatPercent=null`; xoá ô, đóng gợi ý, focus lại ô tìm (`:229-259`).
5. Chế độ `quantity` (BR-07): số trong ô SL nhỏ cạnh ô tìm được dùng làm lượng thêm; sau khi thêm, reset về 1.
6. Lỗi mạng/tìm lỗi ⇒ danh sách rỗng + câu "Không thấy sản phẩm…" (`:787-790`), **không** `role=alert` (không phải lỗi chặn).

### 4.3 Màn hẹp

- **≥ 1280:** chính; rail 340px; giỏ cuộn trong; không cuộn trang ở 1280×800.
- **1024–1279:** grid 1 cột (rail xuống dưới, DOM main trước rail); bảng giỏ cuộn ngang; tab cuộn ngang; `scrollWidth <= clientWidth`.
- **< 1024:** không Drawer (`D-371`); vẫn dùng được bằng cuộn dọc, không hứa tối ưu.
- `Templates/POS` có story `Narrow` ở 1024 để chụp/axe.

### 4.4 Quyền (ẩn ≠ kiểm quyền)

- Route `pos/bill` cần `eCommerce.Pos` (đọc); `Lưu` cần `eCommerce.Pos.Sell`; mở/kết ca cần `eCommerce.Pos.Session.Manage`;
  huỷ cần `eCommerce.Pos.Void` (chú thích `pos/bill/page.tsx:15-16`, `VoidBillButton.tsx:8`). Server là cửa chặn; UI chỉ
  **hiện mã lỗi** (`401/403` map qua `docLoiApi`).
- Không thêm `<Can>` mới trong `WP-50`; không ẩn nút theo quyền nếu hiện tại đang hiện — giữ hành vi (tránh đổi luồng).
- `VoidBillButton` **không render** nút khi `daHuy` hoặc `caDaKet` (giữ `:29-35`).

### 4.5 Selector/URL **không được bỏ** (X4)

| Selector / URL | Dùng ở | Nguồn |
|---|---|---|
| `tr[data-pos-dong="<sku>"]` | giỏ POS | `e2e/tests/04-ban-le.spec.ts:58`; `PosTerminal.tsx:843` |
| `[data-pos-tab]`, `[data-pos-tab-active]`, `[data-pos-tab-moi]`, `[data-pos-dong-bo]` | POS | `PosTerminal.tsx:621,720-721,750`; `00-kiem-ke` Phụ lục B |
| `div.nh-card` + chứa "Mở ca" | POS | `04-ban-le.spec.ts:41-43` |
| `heading "Bán lẻ tại quầy"` | POS | `04-ban-le.spec.ts:32`; `02-dong.spec.ts:32` |
| Placeholder `/Quét mã vạch hoặc gõ tên\/mã\/SKU/` | POS | `04-ban-le.spec.ts:54` |
| `role=button` tên `Mở ca`, `Lưu (F9)` | POS | `04-ban-le.spec.ts:43,67` |
| Text `Đã thu {tiền} đ`, `Đã lưu hoá đơn POS-…` | POS | `04-ban-le.spec.ts:64,69-71` |
| `main span` chứa `Quầy:` | mask ảnh | `02-dong.spec.ts:44` |
| URL/query ở BR-03 | 3 route | `00-kiem-ke` §2.2 |

- Được **thêm** `data-testid` mới (`pos-terminal`, `pos-cart`, `pos-payment`, `pos-return-form`) — không thay selector cũ.
  Buộc đổi một mục ⇒ **dừng, báo ORCH** (D5).

### 4.6 Reduced motion

- Không animation nghiệp vụ; nếu có transition (tab, dialog) thì `prefers-reduced-motion: reduce` ⇒ ~0.
- Không auto-focus cưỡng bức khi khách đang gõ ô khác (chỉ F1/F3/F4/F6/F8 và sau khi thêm dòng).

---

## §5. Nội dung

### 5.1 Khoá i18n (`common.pos.*`; `vi` là bản gốc)

> Không thêm namespace thứ 7 (`03` §3.2). Khoá camelCase ASCII, dưới `common.*`. Giá trị `vi` **giữ nguyên văn** chuỗi đang
> hiện; chuỗi E2E bám **không đổi**. `packages/ui` **0** chuỗi Việt (story/test được phép).

**Màn bán hàng**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.title` | Bán lẻ tại quầy | In-store checkout |
| `common.pos.counter` | Quầy: <b>{warehouse}</b> | Counter: <b>{warehouse}</b> |
| `common.pos.loading` | Đang mở quầy… | Opening counter… |
| `common.pos.currency` | đ | ₫ |
| `common.pos.session.line` | Ca <b>{number}</b> · mở {openingCash} đ · {billCount} hoá đơn | Session <b>{number}</b> · opened {openingCash} đ · {billCount} invoices |
| `common.pos.session.none` | CHƯA MỞ CA | NO SESSION |
| `common.pos.sync` | Đồng bộ {count} hoá đơn chờ | Sync {count} pending invoices |
| `common.pos.session.open` | Mở ca | Open session |
| `common.pos.session.close` | Kết ca | Close session |
| `common.pos.link.list` | DS hoá đơn | Invoice list |
| `common.pos.link.return` | Trả hàng | Return |
| `common.pos.billsSaved` | Đã lưu hoá đơn {number} | Saved invoice {number} |
| `common.pos.billsSavedAgain` | Hoá đơn {number} ĐÃ được lưu trước đó (gửi lại) — không tạo hoá đơn thứ hai. | Invoice {number} was already saved (retry) — no duplicate created. |
| `common.pos.billNumberUnknown` | (không có số) | (no number) |

**Ca thu ngân**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.session.needTitle` | Chưa mở ca ⇒ <b>không bán được</b> (tiền mặt phải có ca để đối chiếu khi kết ca). | No session ⇒ <b>cannot sell</b> (cash needs a session for reconciliation). |
| `common.pos.session.openingCash` | Tiền đầu ca | Opening cash |
| `common.pos.session.opening` | Đang mở… | Opening… |
| `common.pos.session.closeTitle` | Kết ca {number} — nhập <b>tiền bàn giao thực tế</b> (đếm két). | Close session {number} — enter the <b>actual handover cash</b>. |
| `common.pos.session.handover` | Tiền bàn giao | Handover cash |
| `common.pos.session.otherExpense` | Chi phí khác (tiền mặt) | Other cash expense |
| `common.pos.session.closeConfirm` | Kết ca (không quay ngược được) | Close session (irreversible) |
| `common.pos.session.dismiss` | Đóng | Dismiss |
| `common.pos.session.opened` | Đã MỞ CA với tiền đầu ca {amount} đ. | Session opened with {amount} đ. |
| `common.pos.session.closed` | ĐÃ KẾT CA {number} · tiền cuối ca {cash} đ · chênh lệch {variance} đ. | Session {number} closed · cash {cash} đ · variance {variance} đ. |

**Tab hoá đơn**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.tabs.label` | Hoá đơn đang mở | Open invoices |
| `common.pos.tabs.item` | HĐ {number} | Bill {number} |
| `common.pos.tabs.close` | Đóng tab HĐ {number} | Close bill {number} |
| `common.pos.tabs.new` | + HĐ mới (F1) | + New bill (F1) |
| `common.pos.tabs.empty` | Chưa có tab hoá đơn — bấm <b>F1</b> để mở. | No open bill — press <b>F1</b>. |
| `common.pos.tabs.offline` | Chờ đồng bộ | Pending sync |
| `common.pos.tabs.error` | Lỗi lưu | Save error |

**Tìm/quét + giỏ**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.search.placeholder` | Quét mã vạch hoặc gõ tên/mã/SKU (F3)… | Scan a barcode or type name/code/SKU (F3)… |
| `common.pos.search.label` | Tìm hoặc quét sản phẩm | Find or scan a product |
| `common.pos.search.mode` | Chế độ nhập | Input mode |
| `common.pos.search.modeScan` | Quét mã | Scan |
| `common.pos.search.modeSearch` | Tìm tên/mã | Search |
| `common.pos.search.modeQuantity` | Quét theo SL | Scan by qty |
| `common.pos.search.loading` | Đang tìm… | Searching… |
| `common.pos.search.noResult` | Không thấy sản phẩm có SKU khớp “{q}”. | No product matches “{q}”. |
| `common.pos.search.barcode` | Barcode {code} | Barcode {code} |
| `common.pos.search.noPrice` | CHƯA có giá | NO PRICE |
| `common.pos.cart.product` | Sản phẩm | Product |
| `common.pos.cart.quantity` | SL | Qty |
| `common.pos.cart.unitPrice` | Đơn giá | Unit price |
| `common.pos.cart.lineDiscount` | CK dòng | Line disc. |
| `common.pos.cart.amount` | Thành tiền | Amount |
| `common.pos.cart.empty` | Chưa có món nào — quét mã vạch hoặc gõ tên sản phẩm. | No items yet — scan a barcode or type a product name. |
| `common.pos.cart.delete` | Xoá {sku} | Delete {sku} |
| `common.pos.shortcuts.hint` | <b>F1</b> hoá đơn mới · <b>F3</b> tìm SP · <b>F4</b> khách hàng · <b>F6</b> chiết khấu tổng · <b>F8</b> tiền mặt · <b>F9</b> lưu · <b>F10</b> lưu + in. Quét 2 lần = SL 2. | <b>F1</b> new bill · <b>F3</b> find product · <b>F4</b> customer · <b>F6</b> bill discount · <b>F8</b> cash · <b>F9</b> save · <b>F10</b> save + print. Scan twice = qty 2. |

**Lưới giỏ — nhãn `EditableGrid` (`cart.grid.*`, đủ 12 khoá)**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.cart.grid.caption` | Các dòng hàng trong giỏ | Cart item lines |
| `common.pos.cart.grid.rowNumber` | Dòng | Row |
| `common.pos.cart.grid.actions` | Thao tác | Actions |
| `common.pos.cart.grid.addRow` | + Thêm dòng | + Add row |
| `common.pos.cart.grid.deleteRow` | Xoá dòng {row} | Delete row {row} |
| `common.pos.cart.grid.cell` | {column} dòng {row} | {column} row {row} |
| `common.pos.cart.grid.cellInvalid` | Giá trị không hợp lệ | Invalid value |
| `common.pos.cart.grid.totalRow` | Tổng | Total |
| `common.pos.cart.grid.minRowsHint` | Cần ít nhất {min} dòng | At least {min} row required |
| `common.pos.cart.grid.loading` | Đang tải… | Loading… |
| `common.pos.cart.grid.error` | Không tải được dòng hàng | Could not load the cart lines |
| `common.pos.cart.grid.retry` | Thử lại | Retry |

**Khách + thanh toán**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.customer.title` | Khách hàng (F4) | Customer (F4) |
| `common.pos.customer.placeholder` | Tên / SĐT / email… | Name / phone / email… |
| `common.pos.customer.chosen` | Đã chọn: <b>{name}</b> {clear} | Selected: <b>{name}</b> {clear} |
| `common.pos.customer.clear` | bỏ | clear |
| `common.pos.customer.walkIn` | Khách vãng lai (bắt buộc chọn khách nếu ghi nợ). | Walk-in (customer required for credit). |
| `common.pos.totals.goods` | Tiền hàng | Subtotal |
| `common.pos.totals.vat` | VAT | VAT |
| `common.pos.totals.discount` | Chiết khấu tổng (F6) | Bill discount (F6) |
| `common.pos.totals.points` | Điểm tiêu ({rate}đ/điểm) | Points ({rate}đ/point) |
| `common.pos.totals.due` | Phải trả | Amount due |
| `common.pos.totals.given` | Tiền khách đưa | Customer paid |
| `common.pos.totals.paid` | Đã thu | Paid |
| `common.pos.totals.change` | Tiền thối | Change |
| `common.pos.totals.debt` | Còn nợ | Outstanding |
| `common.pos.totals.dueDate` | Hạn thanh toán (bắt buộc khi ghi nợ) | Due date (required for credit) |
| `common.pos.payment.title` | Thanh toán ({count} phương thức) | Payment ({count} methods) |
| `common.pos.payment.method` | Phương thức thanh toán dòng {n} | Payment method, row {n} |
| `common.pos.payment.amount` | Số tiền dòng {n} | Amount, row {n} |
| `common.pos.payment.add` | Thêm {method} với số còn lại | Add {method} for the remaining amount |
| `common.pos.payment.cashInput` | F8: số tiền mặt khách đưa (Enter = thêm) | F8: cash received (Enter = add) |
| `common.pos.payment.delete` | Xoá dòng thanh toán {n} | Delete payment row {n} |
| `common.pos.save` | Lưu (F9) | Save (F9) |
| `common.pos.savePrint` | Lưu + in (F10) | Save + print (F10) |
| `common.pos.idempotency` | Khoá chống trùng: {key}… | Idempotency key: {key}… |
| `common.pos.discount.lineLocked` | Đã có chiết khấu dòng — xoá CK dòng trước khi nhập chiết khấu tổng. | Line discounts exist — clear them before a bill discount. |
| `common.pos.discount.billLocked` | Đã có chiết khấu tổng — xoá CK tổng trước khi nhập chiết khấu dòng. | A bill discount exists — clear it before line discounts. |

**Phương thức thanh toán + trạng thái hoá đơn** (nhãn thay chuỗi cứng `PAYMENT_OPTIONS`/`BILL_STATUS_LABEL`)

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.payment.cash` | Tiền mặt | Cash |
| `common.pos.payment.bankTransfer` | Chuyển khoản | Bank transfer |
| `common.pos.payment.card` | Quẹt thẻ | Card |
| `common.pos.payment.points` | Tiêu điểm | Points |
| `common.pos.payment.installment` | Trả góp | Installment |
| `common.pos.payment.other` | Khác | Other |
| `common.pos.status.completed` | Đã bán | Completed |
| `common.pos.status.voided` | Đã huỷ | Voided |

**Offline/đồng bộ**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.offline.saved` | MẤT MẠNG — hoá đơn đã lưu trên MÁY và xếp hàng đồng bộ. Bấm “Đồng bộ” khi có mạng (không tạo trùng). | OFFLINE — the invoice is saved locally and queued. Press “Sync” when online (no duplicates). |
| `common.pos.offline.writeFailed` | KHÔNG lưu được vào IndexedDB ⇒ hoá đơn CHƯA được ghi ở đâu cả. Báo quản lý NGAY. | Could not write IndexedDB ⇒ the invoice is saved nowhere. Tell a manager NOW. |
| `common.pos.offline.tabsWriteFailed` | Không ghi được IndexedDB ⇒ tab có thể mất khi F5. | Could not write IndexedDB ⇒ open tabs may be lost on F5. |
| `common.pos.offline.idbUnavailable` | Không đọc được IndexedDB ⇒ tab hoá đơn KHÔNG được lưu trên máy. | Could not read IndexedDB ⇒ bills are not persisted locally. |
| `common.pos.offline.none` | Không có hoá đơn nào đang chờ đồng bộ. | No invoices waiting to sync. |
| `common.pos.offline.done` | Đồng bộ xong: {ok} thành công · {fail} còn chờ (mất mạng lại). | Sync done: {ok} succeeded · {fail} still pending. |

**DS hoá đơn + trả hàng + lỗi**

| Khoá | `vi` | `en` |
|---|---|---|
| `common.pos.list.title` | Hoá đơn bán lẻ | Retail invoices |
| `common.pos.list.total` | {count} hoá đơn | {count} invoices |
| `common.pos.list.search` | Tìm số hoá đơn | Find invoice number |
| `common.pos.list.warehouse` | Kho | Warehouse |
| `common.pos.list.status` | Trạng thái | Status |
| `common.pos.list.empty` | Chưa có hoá đơn nào khớp bộ lọc. | No invoices match the filters. |
| `common.pos.list.error` | {message} — kiểm tra quyền <code>eCommerce.Pos</code>. | {message} — check the <code>eCommerce.Pos</code> permission. |
| `common.pos.list.all` | Tất cả | All |
| `common.pos.list.filter` | Lọc | Filter |
| `common.pos.list.print` | In | Print |
| `common.pos.list.viewPos` | Bán hàng (POS) | Sell (POS) |
| `common.pos.list.page` | Trang {page} / {total} | Page {page} / {total} |
| `common.pos.list.prev` | ← Trước | ← Previous |
| `common.pos.list.next` | Sau → | Next → |
| `common.pos.list.range` | {from}–{to} / {total} | {from}–{to} / {total} |
| `common.pos.list.pageSize` | Số dòng | Rows per page |
| `common.pos.list.tableError` | Không tải được danh sách hoá đơn. | Could not load invoices. |
| `common.pos.list.columns.number` | Số HĐ | Number |
| `common.pos.list.columns.time` | Thời gian | Time |
| `common.pos.list.columns.warehouse` | Kho | Warehouse |
| `common.pos.list.columns.products` | Sản phẩm | Products |
| `common.pos.list.columns.subtotal` | Tiền hàng | Subtotal |
| `common.pos.list.columns.discount` | Chiết khấu | Discount |
| `common.pos.list.columns.total` | Phải trả | Amount due |
| `common.pos.list.columns.paid` | Đã thu | Paid |
| `common.pos.list.columns.debt` | Còn nợ | Outstanding |
| `common.pos.list.columns.payment` | Thanh toán | Payment |
| `common.pos.list.columns.status` | Trạng thái | Status |
| `common.pos.list.columns.actions` | Thao tác | Actions |
| `common.pos.list.void` | Huỷ | Void |
| `common.pos.void.title` | Huỷ hoá đơn {number} | Void invoice {number} |
| `common.pos.void.description` | Huỷ hoá đơn sẽ đảo tồn kho và đảo doanh thu. Thao tác không quay ngược được. | Voiding an invoice reverses stock and revenue. This cannot be undone. |
| `common.pos.void.reason` | Lý do huỷ (bắt buộc) | Void reason (required) |
| `common.pos.void.reasonNeeded` | Huỷ hoá đơn phải nêu LÝ DO. | A void reason is required. |
| `common.pos.void.confirm` | Xác nhận huỷ | Confirm void |
| `common.pos.void.dismiss` | Thôi | Dismiss |
| `common.pos.void.done` | Đang huỷ… | Voiding… |
| `common.pos.void.networkError` | Không gọi được API (mất mạng?). | Could not reach the API (offline?). |
| `common.pos.void.locked` | đã huỷ / ca đã kết | voided / session closed |
| `common.pos.return.title` | Trả hàng | Returns |
| `common.pos.return.breadcrumbSell` | Bán hàng | Sell |
| `common.pos.return.find` | Tìm hoá đơn gốc (số hoá đơn) | Find the original invoice |
| `common.pos.return.search` | Tìm | Find |
| `common.pos.return.pick` | Chọn hoá đơn ({count}) | Choose invoice ({count}) |
| `common.pos.return.selectPlaceholder` | — chọn — | — select — |
| `common.pos.return.notFound` | Không thấy hoá đơn nào khớp số hoá đơn. | No invoice matches that number. |
| `common.pos.return.findError` | Tìm hoá đơn lỗi {code}: {message} | Find invoice failed {code}: {message} |
| `common.pos.return.openError` | Mở hoá đơn lỗi {code}: {message} | Open invoice failed {code}: {message} |
| `common.pos.return.network` | Không gọi được API (mất mạng?). | Could not reach the API (offline?). |
| `common.pos.return.noLines` | Chưa chọn dòng nào để trả (SL > 0). | No return lines selected (qty > 0). |
| `common.pos.return.saveError` | Tạo phiếu trả lỗi {code}: {message} | Create return failed {code}: {message} |
| `common.pos.return.fee` | Phí trả hàng | Return fee |
| `common.pos.return.refundMethod` | Phương thức hoàn tiền | Refund method |
| `common.pos.return.note` | Ghi chú | Note |
| `common.pos.return.notePlaceholder` | Lý do trả / tình trạng hàng… | Return reason / item condition… |
| `common.pos.return.summary.invoice` | Hoá đơn | Invoice |
| `common.pos.return.columns.product` | Sản phẩm | Product |
| `common.pos.return.columns.purchased` | Đã mua | Purchased |
| `common.pos.return.columns.returned` | Đã trả | Returned |
| `common.pos.return.columns.returnable` | Trả được | Returnable |
| `common.pos.return.columns.unitPrice` | Đơn giá | Unit price |
| `common.pos.return.columns.quantity` | SL trả | Return qty |
| `common.pos.return.columns.amount` | Tiền trả | Return amount |
| `common.pos.return.goods` | Tiền hàng trả | Returned goods |
| `common.pos.return.debtFirst` | Trừ công nợ TRƯỚC | Deduct debt first |
| `common.pos.return.refund` | Hoàn tiền khách | Refund to customer |
| `common.pos.return.save` | Lưu phiếu trả | Save return |
| `common.pos.return.saving` | Đang lưu… | Saving… |
| `common.pos.return.saved` | Đã tạo phiếu trả {number} · hàng trả {goods} đ · giảm nợ {debt} đ · hoàn tiền {refund} đ ({method}). | Return {number} created · goods {goods} đ · debt reduced {debt} đ · refund {refund} đ ({method}). |
| `common.pos.return.serverWins` | Số tiền LƯU do server tính (hàng trả − phí ⇒ trừ nợ ⇒ hoàn tiền). Nếu lệch với ước tính trên, kết quả server là số đúng. | Amounts are computed by the server (goods − fee ⇒ debt ⇒ refund). If they differ, the server is correct. |
| `common.pos.error.noWarehouseTitle` | Chưa có KHO đang hoạt động | No active warehouse |
| `common.pos.error.noWarehouseBody` | POS phải gắn một kho/quầy (trừ tồn kho + đối chiếu tiền mặt theo ca). Tạo kho trước rồi quay lại. | POS needs a warehouse/counter (stock and cash reconciliation). Create one first. |
| `common.pos.error.noWarehouseLink` | Xem tồn kho | View stock |
| `common.pos.error.emptyBill` | Hoá đơn CHƯA có dòng hàng — quét mã hoặc tìm sản phẩm trước (F3). | The bill has no lines — scan or find a product first (F3). |
| `common.pos.error.bff` | Không gọi được BFF (/api/proxy). Kiểm tra Next đang chạy. | Could not reach the BFF (/api/proxy). Check that Next is running. |

Nhãn phương thức thanh toán: POS map `value → common.pos.payment.*` **tại khối** (`PaymentPanel`, `ReturnForm`) bằng
`useTranslations`; **giữ nguyên** `PAYMENT_OPTIONS` và `paymentLabel`/`paymentIcon` trong `lib/pos.ts` vì route in
`app/[business]/print/bill/[id]/page.tsx:13,106` vẫn dùng `paymentLabel` (WP-49; ảnh `15-print-bill` phải **0 px**).
Nếu cần hàm thuần dùng chung thì thêm **`paymentKey(value)` additive** — **không xoá** `paymentLabel`; dọn hợp nhất để **WP-49
sau** (ghi nợ). `BILL_STATUS_LABEL` (`:76-79`) thay bằng map `status → common.pos.status.*` **trong 3 route POS** (giữ
`Completed`/`Voided` là **giá trị dữ liệu**, không dịch; route khác không đụng). `en` phủ 100% cả 8 khoá trên và toàn bộ bảng §5.1.

### 5.2 Thông điệp rỗng/lỗi

- **Empty ≠ error:** giỏ rỗng ⇒ `cart.empty` (không `role=alert`); DS rỗng ⇒ `list.empty`; chưa tìm HĐ ⇒ hướng dẫn;
  không khớp ⇒ `return.notFound` (thông tin, không phải sự cố); lỗi API ⇒ `role="alert"` + mã.
- Lỗi lưu bill: 5xx/mất mạng ⇒ **outbox** (không phải lỗi chặn); 401/403/4xx ⇒ `tab.loi` + mã.
- Không hiện stack/URL nội bộ/`traceId`; mã lỗi dạng `eCommerce:Pos:00xx` hiện kèm câu tra cứu.

### 5.3 Định dạng (giữ nguyên `WP-43`/`D-347`)

| Loại | `vi` | `en` | Nguồn |
|---|---|---|---|
| Tiền | `1.470.000` | `1,470,000` | `D-347`, `03` §5.3 |
| Tiền tổng | `1.470.000 ₫` (chỉ ở tổng) | `1,470,000 ₫` | `03` §5.3 |
| Số lượng | 3 lẻ `1.234,567` / `1,5` | `1,234.567` / `1.5` | `03` §5.3 |
| Ngày | `dd/MM/YYYY` | `dd/MM/YYYY` | `D-347` |
| Giờ | `HH:mm` (Asia/Ho_Chi_Minh) | `HH:mm` | `D-347` |
| Điện thoại | raw `0943396829` | raw | `04` §9 |

- Dùng `money/int/qty/dateTime/dateOnly` từ `@/lib/format` (đã nhận `locale`); `EditableGrid` nhận `formatCell` gọi các hàm này.
- `EditableGrid` giữ giá trị **chuỗi** khi gõ (`1,5`/`1.5`), format khi blur; app parse `Number` khi đưa vào `TabHoaDon`.

### 5.4 Không có chuỗi trong gói

- `packages/ui` **0** `next-intl`, **0** chuỗi Việt trong `Templates/POS` (trừ story/test — `D-353`); mọi nhãn qua `labels`.

---

## §6. API component

> `Templates/POS` là **story T2** (`packages/ui/stories/Templates/POS.stories.tsx` + test
> `packages/ui/src/templates/POS.test.tsx`), dựng **sau** khi `EditableGrid` có 2 prop additive (**`D-390`**/§1.2). Story **0** gọi
> API/IndexedDB; dữ liệu giả tất định; mọi chuỗi qua `labels`/hằng trong story (D-353).

### 6.1 `Templates/POS` (mẫu trang)

| Prop / biến | Kiểu | Ghi chú |
|---|---|---|
| `state` | `"default" \| "loading" \| "empty" \| "error"` | `empty` = giỏ rỗng (không phải lỗi); `error` = `ErrorState`/`Alert` lỗi |
| `mode` | `"scan" \| "search" \| "quantity"` | giá trị `ToggleGroup` (khớp BR-07) |
| `narrow` | `boolean` | render 1024 (1 cột) — story riêng |
| `invoices` | `{ key; label }[]` + `activeKey` | 2–3 tab giả; tab active có dữ liệu, tab khác rỗng/offline |
| `rows` | `CartRow[]` (`{ sku; name; quantity; unitPrice; discountAmount }`) | 2–4 dòng; `EditableGrid` hiển thị, **không** tính tổng nghiệp vụ |
| `totals` | `Record<string, ReactNode>` | caller (story) tính; pattern chỉ render `<tfoot>` |
| `labels` | `PosTemplateLabels` | nhãn tab/search/cart/payment/shortcut; **bắt buộc** |

- Bố cục §3.2: header → tabs → grid `1fr 340px` → trái (search + `ToggleGroup` + `EditableGrid` + `Kbd` hint) → phải
  (`Card` khách/tổng/thanh toán + 2 `Button`). **0** import `@/lib/*`, **0** `fetch`, **0** `indexedDB`.
- Story id (dự kiến): `templates-pos--default`, `--loading`, `--empty`, `--error`, `--narrow`. Tối/compact chạy bằng toolbar
  + axe, **không** thêm ảnh route tối/compact.

### 6.2 `Kbd` (đã có — `packages/ui/src/primitives/Kbd/Kbd.tsx:6-44`)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `keys?` | `string[]` | tổ hợp, render `kbd` nối bằng ` + ` (đọc được "F9") |
| `children?` | `ReactNode` | một phím đơn |
| `className?` / rest | `HTMLAttributes<HTMLElement>` | tĩnh, không tương tác |

- Dùng **trang trí + đọc được** trong dải gợi ý phím và cạnh nút (`Lưu <Kbd>F9</Kbd>`). Nút vẫn **phải** có
  `aria-keyshortcuts="F9"`/`"F10"` để AT biết phím tắt; `Kbd` **không** thay `aria-keyshortcuts`.
- Không dùng `Kbd` làm nhãn duy nhất của một hành động.

### 6.3 `ToggleGroup` (đã có — `packages/ui/src/primitives/ToggleGroup/ToggleGroup.tsx:25-77`)

| Prop | Kiểu | Ghi chú |
|---|---|---|
| `type` | `"single" \| "multiple"` | POS dùng **`single`** |
| `value` / `onValueChange` | `string` / `(v: string) => void` | chế độ quét |
| `aria-label` | `string` | **bắt buộc** ở kiểu TS (BR-36) — "Chế độ nhập" |
| `size?` | `"sm" \| "md"` | `sm` 32px, `md` 36/32 theo mật độ |
| `ToggleGroupItem.value` | `string` | `scan`/`search`/`quantity` |
| `ToggleGroupItem.icon?` | `ReactNode` | icon Phosphor (trang trí, `aria-hidden`) |

- Chọn được chỉ báo bằng nền `--surface` + viền trong `--border-strong` (≥ 3:1, `04b` §3.2), **không** chỉ màu; Radix phát
  `aria-pressed`/`data-state`. Bàn phím `←/→/Home/End`, `Space/Enter`.
- **Không** dùng `ToggleGroup` cho lựa chọn form một-lần (dùng `RadioGroup`); **không** đặt > 3 mục ở POS (chật rail).

### 6.4 `EditableGrid` (đã có — `packages/ui/src/patterns/EditableGrid/EditableGrid.tsx:47-113`)

Dùng cho **giỏ POS** và **dòng trả**:

| Prop | Giá trị POS | Ghi chú |
|---|---|---|
| `rows` | `DongDraft[]` / `DongTra[]` | |
| `lineKey` | `(r) => r.sku` | ổn định focus |
| `columns` | `product` (`custom` + `renderCell`), `quantity` (`type:"quantity"`, width 80), `unitPrice` (`money`, 110), `discountAmount` (`money`, 90), `amount` (`custom`, readOnly) | nhãn cột từ i18n |
| `onChange` | `(rowKey, col, raw) => suaDong(sku, parse(raw))` | **raw là chuỗi** |
| `onDeleteRow` | `xoaDong` / đặt SL trả = 0 | |
| `rowLabel` | `(r) => r.productName ?? r.sku` | dùng trong `labels.cell(...)` (vá A-05) |
| `totals` | `{ amount: <tổng> }` | caller tính (BR-12) |
| `minRows` | **0** (giỏ) / 0 (trả) | cho phép rỗng |
| `enterCreatesRow` | **false** | không tự thêm dòng rỗng |
| `loading` / `error` / `onRetry` | theo màn | 3 trạng thái |
| `labels` | đủ 12 khoá `EditableGridLabels` | `caption`, `rowNumber`, `actions`, `addRow`, `deleteRow(n)`, `cell(col,row)`, `cellInvalid`, `totalRow`, `minRowsHint(n)`, `loading`, `error`, `retry` |

**2 prop additive (`D-390`; `ds` làm ở `U50-3`; chữ ký theo `01` §17.4):**

| Prop | Kiểu | Mặc định | Lý do |
|---|---|---|---|
| `rowProps?` | `(row: Row, rowNumber: number) => React.HTMLAttributes<HTMLTableRowElement> & Record<string, string \| number \| undefined>` | — | gắn `data-pos-dong={sku}` (và `className` nếu cần) lên **mọi** `<tr>` dữ liệu; `rowNumber` **1-based**; **không** gắn `<tfoot>`; hiện `:411` chỉ có `key`/`className` |
| `showRowNumber?` | `boolean` | `true` | giỏ POS không có cột STT như Nhanh; `false` ⇒ bỏ **cả** `<th>` STT, `<td>` số dòng **và ô nhãn trong `tfoot`** (giữ ô đó thì `tfoot` thừa 1 ô ⇒ lệch cột); số dòng trong `rowProps` **không** đổi; mặc định `true` giữ nguyên 100% |

- Test bắt buộc: mặc định render **y hệt** hiện tại (ảnh story `Default`/`ReadOnly`/`Invalid` cũ **0 px**); `showRowNumber={false}`
  bỏ đúng 1 cột; `rowProps` gắn thuộc tính (kể cả `className`) lên mọi `<tr>` dữ liệu, không lên `tfoot`; caller dùng
  `data-pos-dong` **không** cần `as`.
- **Bất biến:** khi `showRowNumber={false}`, **số ô mỗi hàng `header`/`body`/`tfoot` bằng nhau** — bỏ ô nhãn `tfoot`
  **cùng lúc** với `<th>`/`<td>`; không thêm prop thứ 3 (`D-390` giữ nguyên).
- **Giỏ rỗng:** `EditableGrid` **không** có `emptyMessage`/`labels.empty` (`D-390`: không thêm prop thứ 3) ⇒ **app** render câu
  "Chưa có món nào…" **cạnh** grid khi `rows.length === 0` (BR-21, giữ `02-dong.spec.ts:37`).
- **Không** hỗ trợ (hiện tại): virtual hoá > 200 dòng; `role="grid"`; tính tổng/VAT/chiết khấu; nhãn cột tự sinh;
  `max`/`step`/`inputMode` tự đặt theo nghiệp vụ (chỉ `type` số); tuỳ biến vị trí cột Thao tác.

### 6.5 Pattern/primitive khác dùng lại (không đổi API)

| Component | Dùng ở | Ghi chú |
|---|---|---|
| `Tabs`/`TabsList`/`TabsTrigger`/`TabsContent` | dải tab hoá đơn | Radix giữ `role=tab`, `aria-selected`, `←/→/Home/End` (`Tabs.tsx:10-66`); **không** dùng `PageTabs` (link) cho tabset này |
| `Button` | mọi hành động | primary = `--action-primary`; `loading` + single-flight |
| `Input` / `FormField` / `Select` | ca, khách, thanh toán, trả hàng | nhãn chương trình bắt buộc |
| `Card` | rail, ca, giỏ | `padding="none"` cho giỏ; khối ca giữ `nh-card` |
| `Alert` | thông báo/lỗi | `tone` + `role="status"`/`role="alert"` |
| `AlertDialog` | huỷ hoá đơn | focus trap, Esc, trả focus (vá A-07) |
| `Badge` | trạng thái ca/HĐ | tone token |
| `EmptyState` / `ErrorState` | DS, trả hàng | `ErrorState` cấp trang không `onRetry`; dùng `<Link>` sibling |
| `DataTable` / `Pagination` | `pos/bill/list` | Bảng + phân trang: `Pagination` `pageSize=30`, `pageSizeOptions=[30]` |
| Form GET mỏng (`Card` + `FormField` + `Input`/`<select>` + `Button`) | lọc `pos/bill/list` | `method="get"` + `action` route, 3 ô `q`/`warehouseId`/`status`, `from`/`to` ẩn; **không** `FilterBar` (luôn có menu lưu bộ lọc + `preventDefault`; xem §3.3) |
| `DescriptionList` | tóm tắt HĐ trả | `columns={3}` (kiểu chỉ 1/2/3; 4 mục tự xuống dòng) |
| `Breadcrumb` | `pos/return` | 2 mục |
| `Combobox` (nếu có) | tìm SP/HĐ | `Combobox` phải phát `role=listbox/option` (A-12) |

### 6.6 Cái **KHÔNG** hỗ trợ (ghi để khỏi hứa)

- **Không** sinh mã vạch/QR, không tích hợp máy quét phần cứng (máy quét = bàn phím, gõ + Enter).
- **Không** lưu IndexedDB trong `packages/ui`; không có hook offline dùng chung ở gói — việc của app (`lib/pos.ts`).
- **Không** tính tiền nghiệp vụ trong component; server là nguồn sự thật (`D-42`).
- **Không** đa tiền tệ/đa ngôn ngữ trong `Templates/POS`; không `next-intl` trong gói.
- **Không** virtual hoá giỏ; không `role="grid"`; không drag-and-drop dòng.
- **Không** đổi payload/endpoint/`pageSize`/idempotency; không thêm cột nghiệp vụ ngoài §3.3.
- **Không** bỏ shell/đổi cấu trúc route (`D-388`); không Drawer `<1024` (`D-371`).

---

## §7. Danh sách ảnh dự kiến đổi

> Căn cứ **duy nhất** để `qa` chấp nhận khác biệt ảnh. Ngoài danh sách ⇒ **đỏ**. `U50-2` **0 ảnh**; `U50-3` đổi đúng 3 route
> + thêm 4 story. Ảnh tối/compact **không** nằm trong baseline route (`D-344`).

### 7.1 Route — đúng 3 ảnh (chỉ ở `U50-3`)

| # | Slug (`apps/admin-web/e2e/visual/__screenshots__/`) | Route | Lý do |
|---|---|---|---|
| 1 | `12-pos-bill.png` | `pos/bill` | `Tabs` ngữ nghĩa (A-02) **cao 38 comfortable** (`D-389`; rebaseline **đúng 1 lần**), `EditableGrid` giỏ + nhãn ô (A-05), `ToggleGroup` chế độ quét, `Kbd`, `Card` bóng, nút primary, nhãn thanh toán (A-03), rail 340 giữ |
| 2 | `13-pos-bill-list.png` | `pos/bill/list` | `PageHeader`/form GET mỏng (`q,warehouseId,status`)/`DataTable`/`Pagination`, nhãn cột 13px, `Badge` trạng thái, dialog huỷ thay prompt (A-07) |
| 3 | `14-pos-return.png` | `pos/return` | `Breadcrumb` + `FormField` + `DescriptionList` + `EditableGrid` dòng trả + `Alert` + `Card` bóng |

**0 px (không được đổi):** 24 ảnh route còn lại của bộ 27 (`02`–`11`, `15`–`28`, `en-*`) — đặc biệt `15-print-bill.png`
(route in không đổi). Ảnh story cũ **0 px** (kể cả `EditableGrid`/`Tabs`/`Kbd`/`ToggleGroup` nhờ mặc định không đổi).

### 7.2 Story — 4 ảnh **mới** (baseline lần đầu)

| # | Slug story | Story id | Ghi chú |
|---|---|---|---|
| 1 | `story-pat-templates-pos-default.png` | `templates-pos--default` | sáng, 3 tab, 3 dòng giỏ, rail thanh toán |
| 2 | `story-pat-templates-pos-loading.png` | `templates-pos--loading` | skeleton giỏ + nút loading |
| 3 | `story-pat-templates-pos-empty.png` | `templates-pos--empty` | giỏ rỗng + "Chưa có món nào" (**không** lỗi) |
| 4 | `story-pat-templates-pos-error.png` | `templates-pos--error` | `ErrorState`/`Alert` + thử lại |

- `--narrow` (1024) chạy trong test/axe; **không** thêm ảnh baseline (tránh phụ thuộc viewport máy chụp; nếu `qa` muốn, thêm
  đúng 1 ảnh và ghi vào testplan — không tự thêm).
- Tối/compact: chạy axe 2 theme, **không** ảnh route.

### 7.3 Mask & dữ liệu lượt chạy (theo `D-385`/`D-386`)

- Mask **hẹp**, đúng locator: `main span` chứa `Quầy:` (tên kho + số ca + tiền đầu ca + số bill), `main select` (nếu còn),
  mã chống trùng `<code>{uuid8}…</code>`, số tab/đồng bộ nếu đổi theo dữ liệu.
- **Không** mask cả `<main>`/cả bảng; **không** mask toàn cục; **không** đổi ngưỡng. Ảnh trôi do dữ liệu ⇒ sửa fixture/locator,
  không rebaseline ẩn.
- Ảnh baseline sinh bằng dữ liệu fixture tất định; nếu chạy qua nửa đêm, xử lý theo đúng recipe `D-386` (mask phần ngày/giờ
  nếu thật cần) và ghi bằng chứng.

### 7.4 Không phải nguồn khác biệt

- Chuỗi `vi` giữ nguyên văn ⇒ không tính; không có baseline `en` cho POS.
- Hover/focus/mở gợi ý/mở dialog không nằm trong ảnh tĩnh (kiểm bằng test).
- Shell đã đổi ở `WP-47` ⇒ không tính.

---

## §8. Bàn giao

### 8.1 `U50-2` (`fe`) — tách `PosTerminal`, **0 pixel / 0 hành vi**

- Tạo đúng 7 tệp `components/pos/terminal/*` (§1.2); `PosTerminal.tsx` ≤ 120 dòng ghép khối + hook; `Row` ở lại
  `PaymentPanel.tsx` (**không** tạo `TotalsRow.tsx`). Phím tắt: **đúng một** effect `keydown` trong `PosTerminal.tsx`
  (không thêm hook/tệp).
- **Không** đổi JSX/CSS nhìn thấy, **không** đổi state/API/IndexedDB/selector, **không** đổi chuỗi.
- Giữ `div.nh-card`, `data-pos-*`, `h1`, placeholder, nhãn nút. Ảnh `12/13/14` **0 px**; `pnpm test` không giảm.
- **Không** làm BR-06 (single-flight), BR-07 (3 chế độ), BR-15–BR-18 (Tabs/EditableGrid/nhãn/dialog) — các BR này thuộc
  `U50-3`; `U50-2` giữ nguyên `luu` hiện tại.
- Cấm: sửa `packages/ui`, i18n, endpoint, `pageSize`, `lib/pos.ts`, `app/[business]/pos/**/page.tsx`.
- Props khối theo `01` §17.2 + 2 bổ sung `arch` đã ghi: `PaymentPanel` nhận **`capNhat`** (ghi tab) và `CashSessionBar` nhận
  **`warehouseId`** (cho `POST /sessions/open`); `dangTai` do `usePosTabs` trả ra (`01` §17.2/§17.3) nhưng **`U50-2` không
  render** khối "Đang mở quầy…" — giữ DOM hiện tại (0 pixel); `U50-3` mới dùng (§3.7).

### 8.2 `U50-3` (`ds` + `fe`) — `Templates/POS` + chuyển 3 màn

- **`ds` trước:** thêm `rowProps`/`showRowNumber` vào `EditableGrid` theo **chữ ký `D-390`** (+ test/story `Default`/`ReadOnly`/`Invalid`,
  mặc định y hệt); dựng `stories/Templates/POS.stories.tsx` + `src/templates/POS.test.tsx` + 4 story ảnh §7.2; axe sáng/tối
  0 serious/critical.
- **`fe` sau:** chuyển 3 route theo §3; dùng `Tabs` cao **38** (A-02, `D-389`), `EditableGrid` (A-05), nhãn thanh toán (A-03),
  `AlertDialog` huỷ (A-07), `Combobox` kết quả SP (A-12), phím tắt có phạm vi + `Ctrl+Enter` (A-15, `D-391`); i18n
  `common.pos.*` (§5.1), gồm nhãn `PAYMENT_OPTIONS`/`BILL_STATUS_LABEL` map **tại khối POS**; **giữ nguyên** `lib/pos.ts`
  (`PAYMENT_OPTIONS`, `paymentLabel` cho route in `print/bill`, ảnh `15` 0 px) — nếu cần `paymentKey` thì **additive**, nợ dọn
  ở `WP-49` sau; giỏ rỗng do **app** render "Chưa có món nào…" cạnh grid (`D-390`).
- Giữ BR-03/04/05/09/10/12/13/14; **không** đổi ảnh ngoài §7.1; **không** bỏ shell (`D-388`).
- Nếu buộc thêm gói hoặc đổi cấu trúc route ⇒ **dừng, báo ORCH** (`D-388`).

### 8.3 `U50-4` (`qa` + `a11y` + `rev`)

- `qa`: testplan UI-50 (tệp của `U50-4`), mỗi BR ≥ 1 ca; ≥ 2 negative control có `exit`; đo **BR-10** (p95 < 100 ms)
  và ghi số; so ảnh chỉ 3 route + 4 story; E2E 8 luồng xanh; `kiem-tat-ca.ps1`.
- `a11y`: biên bản a11y UI-50 (tệp của `U50-4`) — axe story (sáng + tối) + 3 route (sáng) 0 serious/critical; ma trận phím §4.1;
  focus trap/trả focus dialog; nhãn form; AA §3.6; verdict `PASS|CHANGES`.
- `rev`: biên bản review UI-50 (tệp của `U50-4`) — D1–D8, đặc tả, rò rỉ token client (A1–A2), 0 hex, 0 gói; P1 ⇒ vá vòng 2 (trần 2 vòng).

### 8.4 Việc cần `arch`/`docrev` chú ý (câu hỏi đã chốt)

- **Đã chốt:** `D-387` (3 chế độ quét) · `D-388` (giữ shell) · `D-389` (`Tabs` 38/34) · `D-390` (2 prop additive) ·
  `D-391` (`Ctrl+Enter`). Không còn câu **mở** cho `decider`.
- **`arch`:** `01` §17.2–§17.4 đã có hợp đồng props/state; `ux` đã đồng bộ theo (7 tệp, `Row` trong `PaymentPanel`,
  `rowProps` có `Record<string, …>`; `dangTai` do hook trả, chỉ dùng ở `U50-3`). Việc bỏ shell (nếu sau này) cần WP riêng + `D-xx`.
- **`docrev`:** 2 nợ **đo** còn lại — tên/ngữ nghĩa 3 chế độ quét của Nhanh (Q1) và số đo POS chưa có (rail 340, chữ giỏ 13,
  dòng 48/40 — Q3); `Tabs` 38/34 và `rowProps` đã chốt. Không chặn `U50-2`.
- **Không** sửa `docs/ui/01-kien-truc-ui.md`, `decisions.md`, code/test trong phiên này.

---

*Hết đặc tả `UI-50` (N171). 0 tệp code đổi; việc ngoài phạm vi (nếu có) ghi vào thư mục `docs/inbox/` với mã UI-50.*

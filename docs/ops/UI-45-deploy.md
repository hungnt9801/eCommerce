# Triển khai `UI-45` — bảng lọc danh sách (DataTable/EditableGrid/TreeView) + cổng ngân sách bundle & hiệu năng, bước F6 OPS (01/12/2026)

> Phiên `N148`, nhánh `feat/ui-wp45-bang-loc`, chuỗi `ui-1`, WP-45 hàng `U45-4` (F6 OPS + G6). Quyết định liên quan:
> `D-327` ⑤/⑥ (chuỗi nền tảng UI), `D-360` (đo 60 fps bằng Playwright Chromium headless, **không nới** p95 16,7 ms; ngân sách route
> < 200 KB thuộc `U45-4`/`WP-47`), `D-361` (cổng ngân sách bundle theo **baseline đóng băng có `D-xx`**), `D-335` (nợ môi trường
> `.next/standalone` EPERM trên Windows), `D-334` (nợ checker testplan). Đặc tả: [`docs/ui/01-kien-truc-ui.md`](../ui/01-kien-truc-ui.md) §8
> (ngân sách · 7 tiền tố route) · [`docs/ui/05-bang-loc.md`](../ui/05-bang-loc.md) §1.4 (BR-08/BR-29/BR-33).

## 1. Phạm vi

- Nhánh/PR: `feat/ui-wp45-bang-loc` → `tich-hop/ui` (chuỗi `ui-1`, `D-327` ④). Không mở PR riêng (PR xếp chồng mở cuối chuỗi);
  `U45-4` **fast-forward** nhánh WP lên `tich-hop/ui` khi G6 `-DayDu` xanh. **Không** merge `main` (người).
- **WP-45 THUẦN FE + tài liệu + công cụ cổng:**
  - `packages/ui/src/patterns/**` — `DataTable` thêm prop **additive** `maxHeight?: number | string` (inline style + `overflow-y:auto`
    + `tabIndex=0`; undefined = hành vi cũ), story `1000Rows` truyền `maxHeight="70vh"`; `EditableGrid`/`TreeView` theo đặc tả.
  - `apps/admin-web/e2e/visual/**` — harness story + ảnh chuẩn + ca perf 60 fps + ca axe/pixel (test-only).
  - `docs/**` — đặc tả, testplan, biên bản a11y/review, handover.
  - **`U45-4` (phiên này) thêm công cụ cổng:** `tools/kiem-ngan-sach-bundle.ps1`, `tools/ngan-sach-bundle-baseline.ps1`,
    `tools/kiem-hieu-nang-datatable.ps1`, sửa `tools/kiem-tat-ca.ps1`, `tools/test-cong-kiem.ps1`, `docs/ops/UI-45-deploy.md`.
- **0 migration, 0 `.cs`, 0 schema, 0 chạm DB** (`docs/nhanh/handover-n147.md` §3). `DbMigrator` không có gì để áp;
  **không** cần `pg_dump`.
- **0 gói mới:** `pnpm-lock.yaml` **không đổi** phiên này (handover N147 §5 #7) ⇒ **không** bắt buộc `pnpm install`.
- **0 biến môi trường ứng dụng mới** (§2).
- **0 sửa `.github/workflows/**`:** hai bước mới nằm trong `tools/kiem-tat-ca.ps1` mà CI đã gọi `-DayDu` (`ci.yml:207`), sau
  `pnpm build` (`ci.yml:135`) ⇒ **tự có hiệu lực trên CI Linux** (tệp CI là tệp bảo vệ, đổi là việc người).

## 2. Biến môi trường

| Tên | Mặc định dev | Bắt buộc production | Ghi chú |
|---|---|---|---|
| — | — | — | **Không có biến môi trường ứng dụng mới.** |

- Cổng story `6106` là hằng trong `apps/admin-web/e2e/visual/playwright.story.config.ts`, **không** phải biến môi trường.
- `NguongByte = 204800` (200 × 1024) là **hằng trong** `tools/ngan-sach-bundle-baseline.ps1`, **không** đọc môi trường.
- Không khai gì ở `.env`/secret store. Không `echo` biến, không token trong tham số dòng lệnh.

## 3. Thứ tự triển khai

1. **Merge FE** (PR `feat/ui-wp45-bang-loc` → `tich-hop/ui`, hoặc FF khi `U45-4` G6 xanh): `packages/ui/**` + `apps/admin-web/e2e/visual/**`
   + `docs/**` + `tools/**`. Không có migration ⇒ `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
2. **`pnpm install`:** **BỎ QUA** — phiên này **không** đổi `pnpm-lock.yaml` (0 gói mới). Chỉ chạy nếu một commit khác trong PR
   chạm lockfile.
3. **Build FE** ở gốc repo: `pnpm build` — phải biên dịch xanh. Ghi chú: trên **Windows** bước copy `output:"standalone"` có thể chạm
   `EPERM symlink` **sau** compile + static gen (nợ môi trường `D-335`); CI Linux xanh. **Không** sửa cấu hình để né lỗi này.
4. **Storybook:** bước `FE: build Storybook` (trong cổng mặc định) phải xanh — ca perf/axe dùng `packages/ui/storybook-static`.
5. **Cổng:** `pwsh -File tools/kiem-tat-ca.ps1` (cổng nhẹ, **đã gồm** bước ngân sách bundle); trước push/FF:
   `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (thêm bước hiệu năng DataTable **trên Linux**).
6. **Không** chạy `dotnet ef database update` (cấm); **không** tắt bước CI nào để xanh (K-03).

## 4. Đường lùi (bắt buộc)

| Thay đổi | Đường lùi (lệnh cụ thể) | Ghi chú |
|---|---|---|
| **(a) Toàn bộ WP-45** (patterns + story + ảnh + docs + 2 tệp `tools` mới + 2 tệp cổng sửa) | `git revert` các commit của `U45-4` (ops, N148) **và** các commit N147: `523340f 8c94b51 25bdc56 8ddd421 c0945c5 cb34b5b eb41e08 5feb40e` (mới→cũ) — hoặc `git checkout befcc92 -- packages/ui apps/admin-web/e2e/visual docs/ui docs/tests tools` rồi khôi phục `docs/nhanh`. | Đỉnh `origin/tich-hop/ui` **trước** WP-45 = **`befcc92`**. App trở về trước `WP-45`. **0** migration/0 dữ liệu/0 API. |
| **(b) Chỉ cổng ngân sách bundle (`D-361`)** | `git revert <commit U45-4>` — xoá `Buoc 'FE: ngan sach bundle...'` trong `tools/kiem-tat-ca.ps1`, 2 tệp `tools/kiem-ngan-sach-bundle.ps1` + `tools/ngan-sach-bundle-baseline.ps1`, nhóm ca `B1–B3` trong `tools/test-cong-kiem.ps1`, dòng liên quan trong tệp này. | Cổng về trước `U45-4`; `-DayDu` vẫn xanh (không còn bước bundle). **0** dữ liệu. |
| **(c) Chỉ cổng hiệu năng (`BR-08`)** | Trong cùng commit `U45-4`: xoá `Buoc 'Web Admin: hieu nang DataTable 60fps...'` + nhánh Windows `── [BO QUA]` trong khối `if ($DayDu ...)` và xoá `tools/kiem-hieu-nang-datatable.ps1`. | BR-08 trở lại 🟡 có chủ (`D-360` ②); **không** đổi ngưỡng 16,7 ms. **0** dữ liệu. |
| **(d) Dữ liệu** | **Không cần** | 0 migration, 0 `UPDATE`/`DELETE`; **không** cần `pg_dump`. Không revert migration (không có migration). |

- `docs/nhanh/decisions.md` là **sổ append-only** — lùi code **không** xoá/đổi dòng `D-360`/`D-361` đã ghi; nếu đổi chính sách thì ghi
  dòng quyết định **mới**.
- **2 dòng bắt buộc của `D-361` ⑦:**
  - **Điều kiện Linux:** bước ngân sách bundle chạy ở **cổng mặc định**; trên **Linux fail-closed** (`.next` thiếu/cũ ⇒ exit 2, route
    vượt ngưỡng/ngân sách ⇒ exit 1). Trên **Windows** bước in `⚠️ BỎ QUA ĐO (Windows, D-335 EPERM .next/standalone)` + **exit 0**
    (bước vẫn hoàn tất). Bước hiệu năng DataTable **chỉ chạy Linux trong `-DayDu`**; Windows in `── [BO QUA]` và không chạy.
  - **Đường lùi:** xem hàng (b) và (c) — `git revert` commit `U45-4`, **0** dữ liệu/0 migration.

## 5. Cổng (số đo)

> Số dưới đây **đã đo**. Nguồn: `docs/nhanh/handover-n147.md` §1.6 (N147), phiên này (`N148`), và G6 `-DayDu` N148
> (`artifacts/n148/g6-daydu.log`). Không bịa số.

| Lệnh | Kết quả |
|---|---|
| `pnpm --filter @ecommerce/ui test` (N147) | `exit 0` · **490/490** (58 tệp; nền 487 → +3) |
| Playwright story `patterns` (N147, sau rebuild) | `exit 0` · **103/103** · 46 story · axe 92 lượt 0 serious/critical |
| `pnpm --filter @ecommerce/ui build-storybook` (N147) | `exit 0` |
| `pnpm -r --if-present typecheck` · `pnpm lint` (N147) | `exit 0` · 0 type error · **0 error / 12 warning** (không mới) |
| `pnpm --filter @ecommerce/ui contrast` (N147) | `exit 0` · **28/28** tối; 4 WARN nợ E2–E5 (không mới) |
| `pnpm gen:api` (N147) | `exit 0` · **0 diff** `schema.d.ts` |
| `pwsh -File tools/kiem-tat-ca.ps1` (N147, worktree sạch @ `523340f`) | `exit 0` · **14/14 bước · 441,2 s** (build 88 s; unit 2691/2691; integration 171/171; DB 25/25; test-cong 60/60) |
| `pwsh -File tools/kiem-ngan-sach-bundle.ps1 -TuKiem` (**N148**) | `exit 0` · 9 khoá · 5 `DangKy` · `NenTang=win-dev` |
| `pwsh -File tools/kiem-ngan-sach-bundle.ps1` (**N148, Windows**) | `exit 0` · `⚠️ BỎ QUA ĐO (Windows, D-335 EPERM .next/standalone)` (đúng `D-361` (5)) |
| `pwsh -File tools/kiem-ngan-sach-bundle.ps1 -GhiBaseline` (**N148**, `.next` 05:49:07) | `exit 0` · đo gzip mức 9, 9 route (bảng dưới) |
| `pwsh -File tools/kiem-hieu-nang-datatable.ps1` (**N148, Windows**) | `exit 0` · `⚠️ BỎ QUA (Windows — đo trên CI Linux, D-360 ②/D-335)` |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (**N148**) | `exit 1` · **56/57** — `B1/B2/B3` xanh; **`Y1` đỏ vì 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1`** (nợ môi trường có sẵn, không thuộc diff; xem §6) |
| `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (**G6 — N148**, log `artifacts/n148/g6-daydu.log`) | `exit 0` · **26/26 bước · 1.308,6 s** — dọn tiến trình 1,3 s · build 113,9 s (0 error) · unit **2691/2691** 35,7 · integration **171/171** 50,2 · mermaid **214/0** 28,9 · cổng tài liệu 0,8 · FE typecheck+Vitest 47,2 · lint 39 · tương phản **28/28 tối** 0,2 · Storybook 36,7 · i18n 0,8 · **ngân sách bundle 0,8 s** (Windows: `⚠️ BỎ QUA ĐO (Windows, D-335)` — đúng `D-361` ⑤) · `gen:api` 5,2 (0 diff) · DB **25/25** 16 · `test-cong-kiem` **63/63** 222,6 (gồm `B1–B3` mới) · E2E 136,9 · probe địa chỉ 17/17 · khách hàng 26/26 · thanh toán 30/30 · oversell 11/0 · outbox 9/0 · outbox-2 9/0 · giữ-chỗ-2 18/0 · Playwright **8/8** 75,5 · visual **58 passed = 27/27 ảnh + 27 axe** 187,4. Bước perf DataTable: `── [BO QUA] hieu nang DataTable 60fps (CI Linux — D-360 ②/D-335)` (Windows; CI Linux chạy thật). 3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1` tạm dời rồi hoàn lại. |

**Ngân sách bundle — số đo N148** (`Do` = tổng byte gzip mức 9 của mọi `.js` thuộc "First Load JS" của route, từ
`.next/app-build-manifest.json` + `.next/build-manifest.json`; `NguongByte` = 200 × 1024 = 204 800 B):

| Route | B (gzip-9) | KiB | KB (1000) | Trạng thái |
|---|---:|---:|---:|---|
| `product/item` | 106 122 | 103,6 | 106,1 | dưới ngưỡng |
| `inventory/bill` | 112 750 | 110,1 | 112,8 | dưới ngưỡng |
| `order/manage` | 267 156 | 260,9 | 267,2 | **`DangKy` 267 264 B** (`D-361`, chủ `WP-47`) |
| `customer/list` | 267 156 | 260,9 | 267,2 | **`DangKy` 267 264 B** |
| `pos/bill/list` | 268 380 | 262,1 | 268,4 | **`DangKy` 269 312 B** |
| `promotion` | 267 156 | 260,9 | 267,2 | **`DangKy` 267 264 B** |
| `notifications/queue` | 271 482 | 265,1 | 271,5 | **`DangKy` 272 384 B** |
| `notifications/batches` | 111 224 | 108,6 | 111,2 | dưới ngưỡng |
| `notifications/templates` | 109 813 | 107,2 | 109,8 | dưới ngưỡng |

- **DoD trước push/FF:** `-DayDu` `exit 0` — **đã đạt** (G6 N148: **26/26 · 1.308,6 s**); CI Linux vẫn phải xanh độc lập
  cho ngân sách bundle + hiệu năng DataTable.
- **5 route > 200 KB** (`order/manage`, `customer/list`, `pos/bill/list`, `promotion`, `notifications/queue`) nằm trong `DangKy` với
  `NganSachByte` làm tròn **LÊN** bội 1 024 B ⇒ **nợ có chủ `WP-47`**, không phải "đã đạt BR-29".
- **`BR-29` vẫn 🟡:** chỉ đóng khi **mọi** route danh sách đo < 200 KB **thật** và `DangKy` rỗng (`D-361` ⑤).
- **`BR-08` vẫn 🟡 trên Windows:** p95 **17,80 / 19,10 ms** > 16,7 (N147, headless Windows; median ~16,6). **Không** nới ngưỡng;
  cổng CI Linux đo lại (bước perf), QA kết luận.
- **Chưa xác nhận đơn vị Next trên Windows:** `pnpm --filter @ecommerce/admin-web build` chạy N148 (`artifacts/n148/fe-build.log`)
  dừng bằng **EPERM symlink `.next/standalone`** (`D-335`) **TRƯỚC khi Next in bảng route** (`Size`/`First Load JS`). Vì vậy
  `FirstLoadNextKB` **để trống** (không bịa số). `-TuKiem`/mode đo đã có logic: khi baseline có `FirstLoadNextKB` cho ≥ 3 route,
  lệch `Do` (KiB) > **1 KiB** ⇒ `exit 2` in cả hai số. **Bootstrap ở lượt CI Linux ĐẦU:** đọc bảng route trong log `next build`,
  điền `FirstLoadNextKB`; nếu số Linux lệch số Windows đã commit **≤ 16 KiB/route** ⇒ `ops` ghi lại baseline `NenTang='linux-ci'`
  **không cần `D-xx` mới** (`D-361` (6)); lệch **> 16 KiB** hoặc phát sinh route > 200 KB **chưa** `DangKy` ⇒ **dừng, báo ORCH**.

## 6. Khi hỏng — ai gọi

- **`FE: ngan sach bundle trang danh sach` đỏ trên CI Linux (exit 1/2)**: đọc bảng `B/KiB/KB` trong log — route vượt ngưỡng mà
  chưa `DangKy` ⇒ **`ops`** mở `D-xx` (hoặc chủ `WP-47` giảm chunk); `.next` thiếu/cũ ⇒ **người/CI** kiểm thứ tự job (`pnpm build`
  ngay trước `-DayDu`). **KHÔNG** nới `NguongByte`/`NganSachByte` không có `D-xx`, **không** xoá `DanhSach`.
- **`scripts/kiem-ngan-sach-bundle.ps1 -TuKiem` đỏ (exit 2)**: schema baseline hỏng (thiếu khoá, `LyDo` sai, ngưỡng ≤ 0) ⇒
  **`ops`** sửa `tools/ngan-sach-bundle-baseline.ps1`; ca `B1–B3` của `test-cong-kiem.ps1` là lưới chống tái diễn.
- **`Web Admin: hieu nang DataTable 60fps` đỏ (exit 1)**: p95 > 16,7 ms hoặc báo cáo thiếu/cũ ⇒ **`qa`** đo lại + **`ds`** tối ưu
  `DataTable`; **`ops`** chỉ sửa khối `Buoc`/script cổng. **KHÔNG** nới 16,7 ms (`D-360` ②). Exit 2 = thiếu `storybook-static` /
  Playwright / Chromium ⇒ **người/CI** cài (`pnpm exec playwright install --with-deps chromium`) — **không** bỏ bước.
- **`pnpm build` chạm `EPERM symlink` / host giữ DLL / cổng 3000 bị chiếm**: **người/CI** (`D-335`); `ops` **không** kill host/PID,
  **không** tắt bước để xanh (K-03).
- **`test-cong-kiem` `Y1` đỏ vì `tools/ecommerce-{run-chung,start}.ps1`** (2 tệp local gitignored, `D-319`): **chủ môi trường** tạm
  dời rồi hoàn lại (không thuộc diff; tiền lệ N126–N148). **Không** xoá vĩnh viễn, **không** sửa ca kiểm.
- **`test-cong-kiem` `Y1` báo script cổng mới dùng API chỉ-Windows**: kiểm `tools/kiem-ngan-sach-bundle.ps1` /
  `tools/kiem-hieu-nang-datatable.ps1` có dot-source `tools/nen-tang.ps1` và dùng `$script:LaWindows` (không `Get-*` chỉ-Windows).
- **`D-334`** checker testplan `exit 1` (heading `## §1.` của `docs/ui/**`): **người** sửa regex
  `tools/agents/check-agent-artifact.ps1`; bằng chứng thay thế = kiểm tay trong [`docs/tests/UI-45-testplan.md`](../tests/UI-45-testplan.md).
- **Hỏng lúc chạy vì thiếu gói**: chỉ khi một commit khác chạm `pnpm-lock.yaml`; khi đó **người triển khai** chạy `pnpm install` ở
  gốc repo (§3 bước 2).

## 7. Nợ đang mở liên quan (không tự xử trong WP-45)

- **`BR-08`** p95 17,80/19,10 ms (headless Windows) — **`ops`** dựng cổng CI Linux (đã có), **`qa`** đo lại trên Linux. Chỉ đóng khi
  CI Linux ≤ 16,7 ms; nếu vẫn vượt ⇒ giữ 🟡 + mở hàng vá (**không** nới ngưỡng).
- **`BR-29`** ngân sách route < 200 KB — **`WP-47`** đo route thật; 5 route trong `DangKy` là nợ có chủ; **còn `DangKy` ⇒ chặn
  release** (`D-361` ⑤).
- **`BR-33`** URL (`?page/?sort`, reset `page=1`) — **`WP-47`**.
- **`D-334`** checker testplan không đọc `## §1.` — **người** sửa regex.
- **`D-335`** `pnpm build` EPERM `.next/standalone` trên Windows — **CI Linux** là nơi đo/cổng; không sửa cấu hình để né.
- **2 tệp local gitignored** `tools/ecommerce-{run-chung,start}.ps1` làm `test-cong` `Y1` đỏ — môi trường, không thuộc diff.

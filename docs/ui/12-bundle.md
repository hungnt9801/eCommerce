# Đặc tả UI-52 — Tối ưu ngân sách bundle 9 route danh sách (< 200 KiB First Load JS, đo trên Linux)

> Phiên `N187` · chuỗi `ui-2` · WP-52 · hàng `U52-b1` (bước U1 thiết kế) · nhánh `feat/ui-wp52-ci-linux` · 04/12/2026.
> Quyết định: **`D-412`** ①(1)–(5) (chốt `AQ1`–`AQ3`; **không** analyzer/dev-dependency; luật `B1–B5` của `01` §8.1 hiệu lực
> từ `U52-b2`) · **`D-411`** ③④ (ba hàng `U52-b1…b3` trước `U52-4`; vẫn vượt ⇒ dừng, hỏi người) · **`D-361`** ①
> (cổng 200 KiB baseline đóng băng; chỉ siết tự do, nới phải có `D-xx`) · **`D-410`** ⑥(3)(4) (không nâng ngưỡng/re-baseline;
> G6 chỉ Linux) · **`D-413`** ① (giữ vá cell-padding: sản phẩm/route **49 px**, 0 px lệch; re-baseline **hẹp 4 ảnh story empty**,
> cổng tay `D-405` ②; route/CI **0 ảnh**; phạm vi hoá `D-412` ⑥(3)(4) cho đúng lớp này) · `D-327` (hướng thẩm mỹ cố định) ·
> `D-329` (0 gói mới).
> Nguồn số đo: [bản phân tích bundle](../inbox/UI-52-bundle-analysis.md) (`arch`, N187) · số CI Linux thẩm quyền run
> `47340026603` (`D-411` ②) · `artifacts/agents/n187-bundle-modules.json`.
> Nguồn luật: [01-kien-truc-ui.md](01-kien-truc-ui.md) §8/§8.1 · [07-shell-thi-diem.md](07-shell-thi-diem.md) BR-05/BR-16/BR-18 ·
> [11-ci-linux.md](11-ci-linux.md) BR-04/BR-05.
>
> **Trạng thái:** `Draft` (`U52-b1`; cập nhật `N189`/`U52-b3` theo `D-413` ở §1.1/§1.3/BR-09/§7/§9). Tệp này **0 dòng code**;
> `U52-b2` (`ds`/`fe`) thi công, `U52-b3` (`qa`/`a11y`/`rev`) đo và phủ từng `BR-NN`. Không mục nào ở đây nâng ngưỡng,
> re-baseline **bundle/route**, sửa `ci.yml`, `package.json`, `pnpm-lock.yaml` hay merge `main`; ngoại lệ duy nhất là re-baseline
> **hẹp 4 ảnh story empty** theo `D-413` ①(2) (cổng tay, không vào CI).

---

## 1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. **9/9 route danh sách có First Load JS < 204800 B** (200 KiB, đo gzip mức 9 đúng thuật toán
   `tools/kiem-ngan-sach-bundle.ps1`, `D-361` ①(4)) **trong môi trường Linux** — container dẫn xuất
   `mcr.microsoft.com/playwright:v1.64.1-noble` (`ecommerce-sinh-anh-linux:u52`) hoặc CI `ubuntu-latest` (`D-410` ①(1)).
2. Tối ưu bằng ba đòn đảo ngược được, đúng thứ tự chi phí: (A) `exports` con cho `@ecommerce/ui` + cấm import barrel
   trong app; (B) import Radix theo subpath `radix-ui/<primitive>`; (D) `next/dynamic` **chỉ** cho thứ không cần first paint
   (`D-412` ①; bản phân tích §4.1–§4.4). (C) là **giữ nguyên** `sideEffects` — không phải một thay đổi (xem §3.5).
3. **0 pixel giao diện sản phẩm thay đổi; ảnh chuẩn: route/CI = 0 ảnh đổi, story = đúng tập ảnh empty của `D-413`;
   0 đổi `data-testid`/URL/tham số/hành vi/API/DB/`schema.d.ts`** (D5/D6, `D-412` ①(5), `D-413` ①). Sản phẩm (Next) giữ **đúng**
   baseline route `7bd290d`: ô empty **49 px** vì `.ui-table__td` (`padding` 8/20) là nguồn padding **duy nhất** (`D-413` ①(1)).
4. Báo cáo **trung thực**: ước tính trung tâm của bản phân tích là **7/9 route đạt**; `notifications/queue` ~200,4 KiB và
   `inventory/bill` ~202,6 KiB sát/trên ngưỡng. Không tuyên bố 9/9 khi chưa có số đo Linux `U52-b3` (`D-412` ⑥(5)).

### 1.2 Trong phạm vi

- Tệp này (`docs/ui/12-bundle.md`) — đặc tả viết, **0 tệp code**.
- Đối tượng thi công ở `U52-b2` (chỉ **đường import + điểm nạp**):
  - `packages/ui/package.json` — thêm entry con vào `exports` (giữ `"."`, `./tokens.css`, `./theme.css`).
  - `packages/ui/src/**` — `index.ts` một dòng cho từng thư mục component; đổi 21 tệp import Radix meta → subpath.
  - `apps/admin-web/{app,components}/**` — đổi `@ecommerce/ui` → entry con; điểm `next/dynamic` cho `CommandPalette`
    (phần `Dialog`+body), `ColumnChooser` (panel), `Timeline` (queue), `Select` (bộ lọc templates).
  - `apps/admin-web/lib/format.ts`, `apps/admin-web/lib/theme.ts` — **bắt buộc** chuyển sang entry con
    `@ecommerce/ui/lib/format`, `@ecommerce/ui/lib/theme` (DOCREV P1: 2 tệp này còn import barrel; `lib/format.ts` được
    **36** tệp dùng qua `@/lib/format`, trong đó **7/9** route danh sách ⇒ barrel lọt vào First Load dù grep `app`+`components`
    xanh). Đây là phần của đòn (A), không phải việc phụ.
  - ESLint của app + gói — bật `no-restricted-imports` khớp **chính xác** (`D-412` ①(2)(5), `01` §8.1 B5).
- Đo/kiểm ở `U52-b3`: số Linux 9 route, **ảnh route 0 lệch** (story: 4 ảnh empty theo `D-413`), a11y/focus, p95 DataTable,
  E2E 8/8, `-DayDu`.

### 1.3 Ngoài phạm vi

- **Không** nâng `NguongByte` 204800/`NganSachByte`, **không** thêm `DangKy`, **không** re-baseline **bundle/route**,
  **không** bỏ route khỏi `DanhSach`, **không** `continue-on-error`/`test.skip`/`--update-snapshots` **toàn bộ** để xanh
  (`D-361`, `D-410` ⑥(3)(4), `D-412` ⑥). **Ngoại lệ duy nhất:** **một** lượt `--update-snapshots` **giới hạn đúng 4 ca story
  empty** (config `playwright.story.config.ts`; **không** route, **không** `playwright.visual.config.ts`) theo `D-413` ①(2);
  ảnh route **92/92** không `--update`.
- **Không** thêm dependency/analyzer; `package.json`/`pnpm-lock.yaml` **0 đổi** ngoài hunk `exports` (`D-412` ①(1)).
- **Không** đơn giản hoá shell (thay Radix `Tooltip`/`Accordion`, −4,3 KB) — đổi BR-07/BR-18, việc của người (`D-412` ①(4)).
- **Không** sửa `.github/workflows/ci.yml`, branch protection, `docs/nhanh/**`, `docs/features/**`, `ci.yml` (`D-412` ⑥(6)).
- **Không** đổi API, DB, migration, `schema.d.ts`, chuỗi hiển thị, token, mật độ, kích thước, màu **của sản phẩm** (ô empty của
  route giữ **49 px**, `D-413` ①(1)).

### 1.4 Tiêu chí chấp nhận (BR)

> **Nhãn trong testplan:** `docs/tests/UI-52-testplan.md` đã dùng dải `BR-01…BR-15` cho [11-ci-linux.md](11-ci-linux.md);
> mọi bằng chứng của tệp này ghi dưới tiền tố **`BUNDLE-BR-xx`** (ví dụ `BUNDLE-BR-01`) để không trùng dải số.

- **BR-01** — **9/9 route danh sách < 204800 B First Load JS**, đo trên **Linux** sau `U52-b2`/`U52-b3` bằng
  `tools/kiem-ngan-sach-bundle.ps1`. Script **không** được in `BỎ QUA ĐO (Windows)` và `.next` không cũ. **Kiểm:** trong
  container Linux/CI chạy `pnpm --filter @ecommerce/admin-web build` rồi `pwsh -File tools/kiem-ngan-sach-bundle.ps1`;
  đọc **cột `B`** của đủ 9 route (`product/item`, `inventory/bill`, `order/manage`, `customer/list`, `pos/bill/list`,
  `promotion`, `notifications/queue`, `notifications/batches`, `notifications/templates`), mỗi giá trị **≤ 204800**; chép
  bảng 9 dòng dưới nhãn **`BUNDLE-BR-01`** trong `docs/tests/UI-52-testplan.md` + handover. **Exit 0 của script chưa đủ**: 5 route
  còn `DangKy` (`NganSachByte` **261–266 KiB** = 267264×3 / 269312 / 272384 B, `tools/ngan-sach-bundle-baseline.ps1`) nên
  script có thể xanh dù route > 200 KiB — phải đối
  chiếu cột `B`.
- **BR-02** — **Không nới phép đo**: `NguongByte` giữ **204800**; không tăng `NganSachByte` nào; không thêm `DangKy`;
  `DanhSach` giữ **9 khoá**; không có `continue-on-error`/`test.skip`/`--update-snapshots` trong **lượt kiểm** (lượt
  re-baseline story **một lần** theo `D-413` ①(2) là lượt riêng, ghi chứng cứ riêng). **Kiểm:**
  `git diff tools/ngan-sach-bundle-baseline.ps1` không có dòng `NguongByte`/`NganSachByte`/`DanhSach` bị nâng/thêm/xoá
  (hạ/xoá `DangKy` là việc của `ops`, tự do theo `D-361` ①(1) — ghi số sau khi đo);
  `git diff <mốc trước U52-b2> -- .github/workflows/ci.yml` rỗng; log **2 lượt kiểm sạch** không chứa `--update-snapshots`;
  `grep -rn 'test\.skip\|test\.fixme' apps/admin-web/e2e` không tăng so mốc.
- **BR-03** — **0 gói mới, 0 analyzer**: không thêm `@next/bundle-analyzer` hay dependency/devDependency nào; `package.json`
  (gốc, app, gói) chỉ đổi đúng hunk `exports` của `packages/ui`; `pnpm-lock.yaml` **0 đổi**. **Kiểm:**
  `git diff --exit-code pnpm-lock.yaml` = 0; `git diff package.json apps/admin-web/package.json` rỗng; `git diff packages/ui/package.json`
  chỉ có `+` trong `exports` (không dòng nào trong `dependencies`/`devDependencies`);
  `grep -rn '@next/bundle-analyzer' --include=package.json --exclude-dir=node_modules .` = 0.
- **BR-04** — **Cấm barrel + cấm Radix meta**: **toàn** `apps/admin-web/**` (gồm `app`, `components` **và** `lib`) **0**
  `from "@ecommerce/ui"` (mốc N187: **96** dòng = 39 `app` + 55 `components` + 2 `lib`); mọi import gói là entry con
  `@ecommerce/ui/{primitives|patterns|lib}/…` (tên thư mục **đúng hoa/thường**, xem §6) hoặc CSS khai trong `globals.css`;
  `packages/ui/src/**` **0** `from "radix-ui"` (mốc: **21** tệp), dùng `radix-ui/<primitive>`; ESLint `no-restricted-imports`
  bật mức **error**, khớp **chính xác** `@ecommerce/ui` và `radix-ui` (không khớp entry con). **Kiểm:**
  `grep -rn 'from "@ecommerce/ui"' apps/admin-web --include='*.ts' --include='*.tsx' --exclude-dir=node_modules` = **0**
  (gồm cả `lib/format.ts`, `lib/theme.ts`);
  `grep -rno 'from "@ecommerce/ui/[^"]*"' apps/admin-web --include='*.ts' --include='*.tsx' --exclude-dir=node_modules` — mọi
  kết quả khớp `@ecommerce/ui/(primitives|patterns|lib)/…` với **đúng tên thư mục** (`primitives/Button`,
  `patterns/DataTable`, `lib/format`);
  `grep -rn 'from "radix-ui"' packages/ui/src` = **0**; `grep -rln 'from "radix-ui/' packages/ui/src | wc -l` ≥ **21**;
  `grep -rn '@ecommerce/ui/src/' apps packages --include='*.ts' --include='*.tsx'` = 0; `pnpm lint` exit 0. Negative control:
  thêm tạm một import `@ecommerce/ui` trong app (kể cả `lib/`) và một `from "radix-ui"` trong gói ⇒ lint **error** (không
  phải `warn`).
- **BR-05** — **Giữ `sideEffects` và entry gốc**: `"sideEffects": ["**/*.css"]` giữ nguyên; `"." : "./src/index.ts"`,
  `./tokens.css`, `./theme.css` giữ nguyên; chỉ **thêm** khoá vào `exports`. **Kiểm:** `git diff packages/ui/package.json` —
  hunk `sideEffects` và 3 khoá cũ của `exports` không có dòng `-`; `node -e "console.log(require('./packages/ui/package.json').sideEffects)"`
  in `[ '**/*.css' ]`.
- **BR-06** — **Form kit + overlay không vào First Load 9 route**: `react-hook-form`, `zod`, `@hookform/resolvers`,
  `sonner`, `react-day-picker`, `date-fns`, `cmdk` **không** có trong First Load của **bất kỳ** route danh sách nào; các
  primitive Radix chết cũng **0**: `NavigationMenu`, `ScrollArea`, `Slider`, `HoverCard`, `OneTimePasswordField`,
  `PasswordToggleField`, `Toolbar`, `AspectRatio`. **Kiểm:** sau build Linux, sinh danh sách module của các chunk First Load
  9 route theo **cùng cách đã sinh** `artifacts/agents/n187-bundle-modules.json` — `U52-b3` viết **một script một lần**
  (không thêm dependency, không phải analyzer) và ghi **lệnh + kết quả** vào testplan dưới `BUNDLE-BR-06` — rồi grep 7 tên gói
  + 8 primitive trên ⇒ **0**. Nếu không tái lập được danh sách module: kiểm **bao đóng import** (mọi entry con mà 9 route
  import, cộng file chúng import, không chứa 7 gói) **và** grep dấu vết trên chính tệp chunk First Load = 0, gồm ít nhất:
  `data-sonner-toaster` (sonner), `invalid_type` (zod), `rdp-` (react-day-picker), `cmdk-` (cmdk), `shouldUnregister` +
  `criteriaMode` (react-hook-form), `zodResolver` (`@hookform/resolvers`), `Invalid time value` (date-fns); ghi cả hai bằng
  chứng. Không tuyên bố 0 khi chưa đo.
- **BR-07** — **`CommandPalette` lazy đúng `D-412` ①(2)**: **eager** = listener `Ctrl/Cmd+K`, trigger/nút tìm kiếm trong
  `Topbar`, `Kbd`; **lazy** (nạp lần đầu khi mở) = `Dialog` (Radix: focus trap, `role="dialog"`, `aria-modal`, `Esc`, trả
  focus) + body `cmdk`. Hotkey phản hồi **ngay**, không phụ thuộc mạng; mở lần hai không nạp lại. `BR-05`/`BR-16`/`BR-18`
  của `07` **không đổi**. Nếu ca a11y/focus/hotkey hoặc ảnh đổi ⇒ bỏ lazy `Dialog` (Dialog eager, body lazy như hiện trạng),
  **không** hỏi lại (`D-412` ①(2)). **Kiểm:** Vitest/Playwright: `Control>k` mở, `Escape` đóng + focus về trigger, `Tab` kẹp,
  `Enter` chọn; axe 0; `grep` xác nhận `Kbd` và listener nằm ở module eager, `Dialog`+body ở module nạp động; số cắt thật ghi
  ở handover. **Kỳ vọng đúng:** khung palette (222 B) **vẫn eager** để giữ listener/trigger ⇒ chỉ `Dialog` (1 741 B) rời first
  load, tức **≈1,7 KiB**, không phải 5,5 KiB (con số 5,5 KB của `D-412` là cận trên nếu lazy cả khung — không áp dụng).
- **BR-08** — **Lazy `ColumnChooser` có điều kiện**: chỉ thử ở `U52-b2`, **chỉ sau** khi (A)+(B) xanh và đã đo; trigger eager
  giữ nguyên DOM (`IconButton` + `aria-label` y hệt, vẫn trong `ui-datatable__toolbar`), panel (Radix `Popover` + `ColumnChooser`)
  nạp khi mở. Điều kiện giữ: ảnh Linux **92/92** pass **không** `--update`, `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/`
  **rỗng**, BR-04 của `05` (không ẩn hết cột, `Esc`/focus trả trigger) còn test. **1 px lệch ở bất kỳ ca ⇒ bỏ đòn lazy ngay**,
  giữ entry con + `ColumnChooser` eager (chấp nhận +2,75 KB), không `--update`, không hỏi lại. **Kiểm:** log 92/92 + `git status`
  rỗng + test bàn phím; nếu bỏ lazy: diff chỉ còn thay đổi import, ghi lý do vào testplan dưới `BUNDLE-BR-08`.
- **BR-09** — **Route/CI 0 lệch ảnh, story đúng tập `D-413`, 0 đổi hợp đồng**: ảnh **route/CI** dự kiến đổi = **RỖNG** (§7);
  92/92 ca visual **route** pass không `--update`, không PNG **route** (`M`/`A`/`D`) trong `__screenshots__/`; **story**: đúng
  **4 ảnh empty** của `D-413` ①(2) (+ ảnh thứ 5 **chỉ khi** `qa` chứng minh diff chỉ là padding dọc — §7), 2 lượt story sạch
  **386/386** không `--update`; **0** đổi `data-testid`/selector/URL/tham số query/thứ tự luồng; **0** đổi API, server action,
  DB, `schema.d.ts`; E2E 8/8 xanh. **Kiểm:** 2 lượt sạch `-DayDu` Linux + `git status` ảnh **rỗng sau** commit ảnh story;
  `git diff --exit-code packages/api-client/src/schema.d.ts`; `git diff apps/admin-web/e2e` chỉ còn PNG story trong danh sách;
  đếm `data-testid` trước/sau không giảm.
- **BR-10** — **Hiệu năng DataTable không hồi quy (tiêu chí `D-414`)**: ngưỡng cổng **median frame ≤ 16,7 ms và max ≤ 25 ms**
  trên mỗi story perf (giữ nguyên số dòng 1000, kịch bản cuộn, viewport); **p95** vẫn in để theo dõi xu hướng nhưng **không**
  chặn; nếu CI Linux đỏ ở bước perf thì sửa trong `U52-b2` (`D-411` ④), **không** đổi ngưỡng/bỏ bước. **Kiểm:** log perf CI
  Linux ghi median ≤ 16,7 ms **và** max ≤ 25 ms (kèm p95 để theo dõi) 2 lượt; số trung thực ghi vào testplan
  dưới `BUNDLE-BR-10` (kể cả "chưa kết luận" nếu đo trong Docker Desktop — `D-410` ①(2)).
- **BR-11** — **Đường dừng**: sau `U52-b3` (số Linux + 2 lượt sạch + ảnh) nếu còn route > 204800 B sau **mọi** đòn đảo ngược
  được (A/B/D, lazy `ColumnChooser`/`Select`/`Timeline`, lazy logic `ExportButton`/`BulkActionBar` nếu giữ DOM trigger) ⇒
  **dừng**, `U52-4` = **`PH blocked`**, ghi số thật từng route + đòn đã áp, **trình người** ngoại lệ **có thời hạn** (mở merge
  `main`, **chặn release**). Không tự cho ngoại lệ, không nâng ngưỡng, không re-baseline **bundle/route**, không đổi shell
  (`D-412` ①(4) ⑥(5)).
  **Kiểm:** bảng số + danh sách đòn + trạng thái `PH blocked` trong handover; không có `D-xx`/commit nới ngưỡng.
- **BR-12** — **Số đo có thẩm quyền + báo cáo trung thực**: mọi tuyên bố đạt/không đạt dùng số **Linux** (`U52-b3` hoặc CI), không
  dùng số Windows (script bỏ đo trên Windows — `D-361` ①(5)); bảng trước/sau ghi **byte** từng route + tên chunk, kèm khoảng
  tin cậy **bất đối xứng ≈ −5/+8 KiB** của bảng §3.6 (không phải ±8) và ghi rõ 7/9 dự kiến (queue ~200,4 KiB, bill ~202,6 KiB).
  **Kiểm:** testplan/handover có bảng 9 dòng byte trước/sau dưới `BUNDLE-BR-12` + môi trường đo + run id; câu "9/9 đạt" chỉ
  xuất hiện khi BR-01 xanh bằng số Linux.

---

## 2. Đối chiếu Nhanh

**Không áp dụng số đo px/màu.** Hàng này **không** đổi bố cục, mật độ, cỡ chữ, màu, nhãn hay bất kỳ pixel nào — chỉ đổi
**đường import** và **điểm nạp** JavaScript. Vì vậy:

- Không dẫn `docs/nhanh/01-khao-sat-nhanh-vn.md` §2 và không dùng số đo Nhanh làm tiêu chí; tiêu chí duy nhất là ngân sách
  First Load JS (byte) và 0 lệch ảnh.
- Hướng thẩm mỹ giữ nguyên `D-327` (nút chính xanh lá, topbar `#252B36`, Inter 14px, Phosphor). Không chép asset/HTML/CSS/JS
  của Nhanh (`nextjs-admin-rules` U4) — hàng này không chạm tài nguyên nào.
- Hệ quả kiểm được: ảnh chuẩn **route** Linux 92/92 phải **giống hệt** trước tối ưu (BR-09); mọi lệch 1 px ở **route** là lỗi,
  không phải "khác biệt thẩm mỹ". Ảnh **story** empty: re-baseline hẹp **4 ảnh** theo `D-413` — khác biệt **chỉ** padding dọc ô
  empty (story cũ ~80 px → đúng 49 px của sản phẩm), route/CI không đổi.

---

## 3. Giải phẫu

### 3.1 Hiện trạng đo được (số CI Linux thẩm quyền)

Run `47340026603`, commit thử `fe05c8f`, bước `[12] -DayDu`, ngưỡng 204800 B (`D-411` ②; bản phân tích §1.1):

| Route | First Load JS (B) | Vượt ngưỡng (B) |
|---|---:|---:|
| `product/item` | 317 494 | +112 694 |
| `inventory/bill` | 322 489 | +117 689 |
| `order/manage` | 319 382 | +114 582 |
| `customer/list` | 317 936 | +113 136 |
| `pos/bill/list` | 319 993 | +115 193 |
| `promotion` | 319 591 | +114 791 |
| `notifications/queue` | 321 385 | +116 585 |
| `notifications/batches` | 320 905 | +116 105 |
| `notifications/templates` | 319 916 | +115 116 |

9 route chênh nhau **≤ 5 KiB** ⇒ phần dùng chung chiếm gần hết; tối ưu cục bộ từng màn vô nghĩa.

### 3.2 Phân bổ chunk (build Windows cục bộ — chỉ dùng **tỉ lệ**, bản phân tích §1.2)

`product/item` Windows = 317 999 B ≈ CI 317 494 B (lệch 0,16%). Tổng chunk gzip:

| Nhóm | Byte | Tỉ lệ |
|---|---:|---:|
| Framework/infra (react-dom 54 248 · app-router 46 186 · next-intl client 12 439 · twMerge+cva+clsx 10 575 · nav 3 478 · webpack+main 2 227) | 129 153 | 40,7 % |
| Chunk `9793` — barrel `@ecommerce/ui` (primitive + thư viện) | 140 971 | 44,4 % |
| Chunk `2441` — barrel `@ecommerce/ui` (pattern/template) | 45 557 | 14,4 % |
| Route ripple | 2 318–5 063 | ~1 % |
| **Hai barrel cộng lại** | **186 528** | **58,8 %** |

### 3.3 Module lớn trong hai barrel (estGz, B — bản phân tích §1.2)

| Module | estGz (B) | Có bên gọi hợp lệ trên 9 route? |
|---|---:|---|
| `react-hook-form` | 12 212 | Không (chỉ `/new`, `/edit`) |
| `sonner` | 10 538 | Không (app **không** mount `ToastProvider`) |
| `react-day-picker` | 10 404 | Không |
| `@floating-ui` | 8 180 | Có (Tooltip/Popover) — không cắt hết |
| TanStack Table | 7 590 | Có ở **8 route** (tất cả trừ `notifications/batches`) |
| date-fns | ~5 000 | Không |
| Radix Select | 6 499 | Chỉ `batches`, `templates` |
| Radix NavigationMenu | 4 622 | **Không** — dấu vết index meta |
| Radix ScrollArea | 4 373 | **Không** |
| Radix Menu/Dropdown | 4 374 | Có (BusinessSwitcher/UserMenu) |
| Radix Toast | 3 621 | Không |
| `cmdk` | 3 591 | Chỉ body palette (lazy) |
| Radix Slider | 3 338 | **Không** |
| Radix Form | 2 620 | Không |
| Radix Tooltip | 2 641 | Có (Sidebar) |
| HoverCard / OTP / PasswordToggle | 1 441 + 4 219 | **Không** |
| Checkbox / Switch / Tabs / Collapsible / Avatar / RadioGroup / Progress / Toolbar / AspectRatio | 1 300 / 1 189 / 817 / 764 / 752 / 1 802 / 610 / 617 / 261 | Chỉ Checkbox (DataTable) là có |

Chunk `2441` (pattern): DataTable 3 222 · ImportWizard 2 818 · FileUpload 1 976 · TemplateEditor 1 703 · TreeView 1 696 ·
EditableGrid 1 635 · ImageGallery 1 427 · FilterBar 1 267 · CascadeSelect 1 256 · Combobox 1 109 · Timeline 968 ·
QuantityInput 957 · DatePicker 892 · StatCard 889 · BulkActionBar 859 · MoneyInput 835 · Select 831 · Wizard 803 ·
DropdownMenu 783 · SelectAsync 767 · ColumnChooser 758 · TreeSelect 755 · … (bản phân tích §1.2).

Tổng **chắc chắn thừa ở cả 9 route** ≈ **75,6 KB**; pattern kit dùng chung thêm ≈ **24,3 KB**; phần còn lại biến thiên theo
route (bản phân tích §3.3).

### 3.4 Nguyên nhân gốc — không phải "Next tree-shake kém"

- **R1 — CSS giữ cả module.** `packages/ui/src/index.ts` re-export **582 dòng** (T1/T2/T3); mỗi component tự
  `import "./X.css"` (ví dụ `Form.tsx:30`, `DataTable.tsx:46`, `Sidebar.tsx:19`). Webpack coi module có side effect (CSS) là
  **không thể bỏ**, kể cả khi export không được dùng ⇒ mọi thứ trong barrel thành reachable từ `ShellChrome`.
- **R2 — index `radix-ui` dùng `import * as`.** `radix-ui/dist/index.mjs:1-36` import **toàn bộ** primitive bằng namespace;
  chỉ cần `{ Slot } from "radix-ui"` ở `Button`/`Link` (21 tệp) là tất cả Radix vào graph. Gói `radix-ui@1.8.1` **đã có**
  subpath `./*` (`dist/<primitive>.mjs`) ⇒ sửa được **không thêm gói**.
- **R3 — form kit bị kéo theo.** `patterns/Form/Form.tsx:12-22` import `react-hook-form`, `@hookform/resolvers`, `zod`;
  `patterns/FormItem/FormItem.tsx:17` import RHF. Route danh sách không dùng form kit nhưng barrel giữ lại.
- **Kết luận:** `"sideEffects": ["**/*.css"]` **đúng và cần giữ**, nhưng **không đủ** — vấn đề ở barrel + index Radix, không ở
  khai báo `sideEffects` (bản phân tích §2). Đây là lý do `D-412` ①(5) đặt luật `B1–B5` thay vì trông chờ tree-shake.

### 3.5 Phương án tách (giữ nguyên thứ tự chi phí/độ hiệu quả — `D-412`)

| Mã | Việc | Kết quả kỳ vọng | Ghi chú |
|---|---|---|---|
| **A** | `exports` con + cấm barrel trong app | Module không dùng **không vào graph** | Bắt buộc; hiệu quả lớn nhất; `"./..."` giữ cho Storybook/test |
| **B** | Radix subpath `radix-ui/<primitive>` | Nhả NavigationMenu/ScrollArea/Slider/HoverCard/… | Điều kiện tiên quyết; không có B thì A vô hiệu |
| **C** | Giữ `sideEffects` | CSS không mất | Không đổi gì; giải thích tại BR-05 |
| **D** | `next/dynamic` cho thứ không cần first paint | Palette `Dialog`+body, panel `ColumnChooser`, `Timeline` (queue), `Select` (templates) | `ssr: false` chỉ cho component thuần client, không cần HTML đầu |
| **E** | Form kit chỉ ở `/new`, `/edit` | Tự xảy ra sau A | Kiểm bằng grep manifest (BR-06) |
| **F** | Phụ (chỉ khi vẫn vượt) | Lazy logic `ExportButton`/`BulkActionBar` giữ DOM trigger | **Không** đơn giản hoá shell (`D-412` ①(4)) |

### 3.6 Ước lượng trước/sau từng route (bản phân tích §5; đơn vị KiB = 1024 B)

Giả định trung tâm: (A)+(B) nhả 75,6 KB module tên + ~8 KB phụ thuộc chuyển tiếp; (D) gồm lazy palette + `ColumnChooser`;
các khoản cắt theo route ở §3.3. Khoảng tin cậy trong bảng là **bất đối xứng ≈ −5/+8 KiB** quanh số trung tâm (không phải
±8 KiB); cột "Sau" là số trung tâm, chưa phải số đo.

| Route | Trước (CI, B) | Cắt chung (A+B+D) | Cắt theo route | Sau — trung tâm (KiB) | Khoảng tin cậy (KiB) |
|---|---:|---:|---:|---:|---:|
| `product/item` | 317 494 | ~86,3 | ~11,3 | **~195,6** | 191–204 |
| `inventory/bill` | 322 489 | ~86,3 | ~8,9 | **~202,6** | 198–211 |
| `order/manage` | 319 382 | ~86,3 | ~11,3 | **~197,5** | 193–206 |
| `customer/list` | 317 936 | ~86,3 | ~11,3 | **~196,0** | 192–205 |
| `pos/bill/list` | 319 993 | ~86,3 | ~11,0 | **~198,4** | 194–207 |
| `promotion` | 319 591 | ~86,3 | ~11,6 | **~197,4** | 193–206 |
| `notifications/queue` | 321 385 | ~89,1 | ~11,0 | **~200,4** | 196–209 |
| `notifications/batches` | 320 905 | ~100,7 | ~16,9 | **~196,3** | 191–204 |
| `notifications/templates` | 319 916 | ~89,1 | ~14,8 | **~197,4** | 193–206 |

**Đọc bảng:** 7/9 dự kiến **< 200 KiB**; `queue` ~200,4 KiB (≈200,4 × 1024 = **205 210 B**, sát/trên 204 800) và
`inventory/bill` ~202,6 KiB (≈**207 462 B**, trên ngưỡng). Bảng đã tính `ColumnChooser` lazy (−2,75 KiB cho 8 route có
DataTable), `Timeline` lazy ở queue (−0,97 KiB), `Select` lazy ở templates (−7,33 KiB). **Lưu ý trung thực:** hai cột "Cắt
chung" và "Cắt theo route" trong bản phân tích §5 **không cộng trực tiếp** ra cột "Sau": phần chênh lệch (**≈17 KiB ở
8 route, ≈0 ở `batches`**) **chưa được đối chiếu hết** trong bản phân tích (cột "Sau" đã gồm phần cắt không tách riêng
trong hai cột). Đặc tả này **dẫn nguyên số "Sau"**, không dựng tiêu chí từ phép cộng và không dùng chênh lệch đó làm số
liệu. **Số thật và cách đo lại:** build Linux + `tools/kiem-ngan-sach-bundle.ps1`, ghi byte từng route vào testplan dưới
`BUNDLE-BR-12` (`U52-b3`); mọi ước tính ở đây **không** thay được số đo.

### 3.7 Cái không làm (đã chốt)

- Không đơn giản hoá shell (Radix `Tooltip`/`Accordion` → native, −4,3 KB) dù nó đưa 9/9 đạt: đổi BR-07/BR-18 ⇒ `D-412` ①(4).
- Không nâng ngưỡng, không re-baseline **bundle/route**, không bỏ route khỏi `DanhSach`, không thêm `DangKy`, không thêm
  gói/đổi thư viện bảng. (Re-baseline **story** hẹp theo `D-413` ①(2) — chỉ ảnh empty, cổng tay, không vào CI.)
- Không lazy hotkey/palette toàn bộ: trái BR-16 và làm hotkey trễ phụ thuộc mạng (`D-412` ②).

---

## 4. Hành vi

Chỉ đổi **đường import** và **điểm nạp**; hành vi quan sát được giữ nguyên (D5/D6, `D-412` ①(5)).

### 4.1 `CommandPalette` (`D-412` ①(2))

| Khía cạnh | Trước | Sau |
|---|---|---|
| Listener `Ctrl/Cmd+K` | eager trong `CommandPalette` | **eager** ở wrapper nhỏ (giữ `open`/keydown), phản hồi ngay, không mạng |
| Trigger + `Kbd` ở `Topbar` | eager | **eager**, DOM first paint y hệt |
| `Dialog` (Radix) | eager | **lazy**, nạp lần đầu khi mở |
| Body `cmdk` | lazy | **lazy** (giữ nguyên) |
| `Esc`/focus trap/`role="dialog"`/`aria-modal`/trả focus | có | **giữ nguyên** khi mở; a11y không đổi |
| Mở lần 2 | — | dùng chunk đã cache, không nháy |

- Nếu dynamic import lỗi: giữ hiện trạng (palette không mở), **không** thêm toast/provider mới, trang không vỡ.
- Nếu ca a11y/hotkey hoặc ảnh đổi: bỏ lazy `Dialog` (Dialog eager, body lazy) — **không** hỏi lại (`D-412` ①(2)).
- `07` BR-05/BR-16/BR-18 **không đổi**; câu chữ §3.4 của `07` đã đồng bộ theo quyết định này.

### 4.2 `ColumnChooser`, `Timeline`, `Select`

- `ColumnChooser` (`DataTable`): trigger eager giữ **đúng** DOM (`IconButton` + `aria-label`, trong `ui-datatable__toolbar`);
  panel Radix `Popover` nạp khi mở. Mở/đóng, chọn cột, `Esc`, trả focus: không đổi. Điều kiện ảnh: BR-08.
- `Timeline` (`notifications/queue`): chỉ render trong dòng mở rộng; nạp động **khi mở dòng**. Dòng đóng (first paint) không đổi.
- `Select` (bộ lọc `notifications/templates`): nạp động khối bộ lọc; trigger/DOM first paint giữ nguyên. Ảnh lệch ⇒ bỏ lazy,
  giữ entry con (cùng quy tắc BR-08/`D-412` ⑥(4)).

### 4.3 Bàn phím, focus, màn hẹp, theme/mật độ

- Bàn phím: Tab/Shift+Tab giữ thứ tự; `Esc` đóng lớp phủ **và trả focus**; `Enter`/Space kích hoạt; mũi tên trong menu/tabs/
  combobox; focus ring 3px `--focus-ring`. Không thêm/bớt focusable ở first paint.
- Màn hẹp: ≥1280px chính, 1024px không vỡ (BR-17 của `07`) — hàng này không đổi kích thước/điểm ngắt nào.
- Theme/mật độ: không đổi `data-theme`/`data-density`, không đổi token; story sáng/tối/compact không đổi.
- Trạng thái dữ liệu: loading/empty/error giữ nguyên ở cả 9 màn (X3); lỗi nạp chunk không được biến empty thành error.

---

## 5. Nội dung

### 5.1 Chuỗi hiển thị

- **0 chuỗi mới, 0 nhãn đổi**, 0 khoá i18n thêm/bớt. `vi` là bản gốc; `en` không đổi. **Kiểm:**
  `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0; `git diff apps/admin-web/messages` rỗng.
- Không đổi định dạng tiền/số/ngày; không đổi aria-label hiện có (kể cả nút đóng palette và trigger `ColumnChooser`).

### 5.2 Lệnh đo và kiểm (dùng ở `U52-b2`/`U52-b3`)

Môi trường: **Linux** — container dẫn xuất `mcr.microsoft.com/playwright:v1.64.1-noble` (`D-410` ①(1)) hoặc CI
`ubuntu-latest`. Không dùng số Windows (script tự bỏ đo trên Windows, `D-361` ①(5)).

```powershell
# 1) Build ngay trước cổng (D-361 ①(5): .next không cũ)
pnpm --filter @ecommerce/admin-web build

# 2) Ngân sách: in bảng B / KiB / KB(1000) cho 9 route + route mới
pwsh -File tools/kiem-ngan-sach-bundle.ps1

# 3) Manifest dùng để đối chiếu First Load
#    apps/admin-web/.next/app-build-manifest.json
#    apps/admin-web/.next/build-manifest.json
```

- **Module phải rời graph** (BR-06): `U52-b3` viết một script một lần (không thêm dependency) sinh danh sách module của
  chunk First Load 9 route (cùng cách đã sinh `artifacts/agents/n187-bundle-modules.json`), ghi **lệnh + kết quả** vào testplan
  dưới `BUNDLE-BR-06`, rồi grep 0 cho: `react-hook-form`, `zod`, `@hookform/resolvers`, `sonner`, `react-day-picker`,
  `date-fns`, `cmdk`, `NavigationMenu`, `ScrollArea`, `Slider`, `HoverCard`, `OneTimePasswordField`, `PasswordToggleField`,
  `Toolbar`, `AspectRatio`. Dấu vết dự phòng trên tệp chunk First Load: `data-sonner-toaster`, `invalid_type`, `rdp-`,
  `cmdk-`, `shouldUnregister`+`criteriaMode` (RHF), `zodResolver`, `Invalid time value` (date-fns) = 0.
- **Barrel/Radix** (BR-04):
  `grep -rn 'from "@ecommerce/ui"' apps/admin-web --include='*.ts' --include='*.tsx' --exclude-dir=node_modules` = 0
  (gồm `lib/`); `grep -rn 'from "radix-ui"' packages/ui/src` = 0;
  `grep -rn '@ecommerce/ui/src/' apps packages` = 0.
- **Cổng FE** (không hồi quy): `pnpm lint` · `pnpm test` · `pnpm build` · `pnpm -r --if-present typecheck` (gốc repo **không** có
  script `typecheck`; nếu cần hẹp: `pnpm --filter @ecommerce/ui typecheck` + `pnpm --filter @ecommerce/admin-web typecheck`) ·
  `pnpm --filter @ecommerce/ui test` · `pnpm --filter @ecommerce/ui build-storybook` ·
  `pnpm --filter @ecommerce/admin-web run check:i18n` · `pnpm gen:api` rồi
  `git diff --exit-code packages/api-client/src/schema.d.ts`.
- **`U52-b3`**: `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` trong Linux, **2 lượt sạch**; DataTable **median ≤ 16,7 ms và
  max ≤ 25 ms** (p95 in để theo dõi, không chặn — `D-414`);
  E2E 8/8; `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` **rỗng sau khi commit** ảnh story — trước commit
  chỉ đúng các `M` ảnh `story-` trong §7, không ảnh route (`D-413` ①(4): 2 lượt story **386/386**, route **92/92**).

---

## 6. API component

**0 đổi props/API component, 0 đổi hành vi export.** Thay đổi công khai duy nhất là **bổ sung entry con** vào `exports` của
`packages/ui/package.json` (giữ nguyên 3 khoá cũ):

```json
"exports": {
  ".": "./src/index.ts",
  "./primitives/*": "./src/primitives/*/index.ts",
  "./patterns/*": "./src/patterns/*/index.ts",
  "./lib/*": "./src/lib/*.ts",
  "./tokens.css": "./src/tokens/tokens.css",
  "./theme.css": "./src/tokens/theme.css"
}
```

- Mỗi thư mục component có `index.ts` một dòng `export * from "./<Ten>";` (việc của `ds` ở `U52-b2`). Thư mục nhiều component
  (`Accordion/` có `Collapsible.tsx`; `Chart/` có ChartTable/RatioChart/Sparkline…) thêm **entry tường minh**, ví dụ
  `"./primitives/Accordion/collapsible": "./src/primitives/Accordion/Collapsible.tsx"`,
  `"./patterns/Chart/ratio-chart": "./src/patterns/Chart/RatioChart.tsx"`.
- Đường import mục tiêu dùng **đúng tên thư mục thật** (Linux **phân biệt hoa/thường** — kebab-case sẽ module-not-found):
  `@ecommerce/ui/primitives/Button`, `@ecommerce/ui/patterns/DataTable`, `@ecommerce/ui/lib/format`,
  `@ecommerce/ui/lib/theme`. Wildcard `./primitives/*` giữ nguyên chữ `*` = tên thư mục PascalCase; file trong `lib/` là
  chữ thường (`format.ts`, `theme.ts`).
  CSS vẫn qua `globals.css` (`@import "@ecommerce/ui/tokens.css"`), không import CSS từ component.
- **Không hỗ trợ:** deep import `@ecommerce/ui/src/**` hoặc đường dẫn tệp nội bộ (`@ecommerce/ui/primitives/Button/Button` — sai
  vì thiếu `index.ts`; `@ecommerce/ui/primitives/button` — sai vì sai hoa/thường); không default export mới; không đổi
  tên/tham số của bất kỳ component nào.
- Storybook/test nội bộ của gói vẫn được dùng đường tương đối `../../src/index` và `"."`; chỉ `apps/admin-web` chuyển sang
  entry con (rủi ro R4 ở §9).

---

## 7. Danh sách ảnh dự kiến đổi

**Tách hai lớp — kết luận khác nhau:**

| Lớp | Ảnh dự kiến đổi | Căn cứ |
|---|---|---|
| **Route/CI** (`__screenshots__/` **không** tiền tố `story-`) | **0 ảnh** — 92/92 pass, không `--update`, không `M`/`A`/`D` | `D-413` ①(1)(4) ⑥(1); BR-09 |
| **Story** (cổng tay `D-405` ②, **không** vào CI) | **4 ảnh** empty dưới đây (+ ảnh thứ 5 **có điều kiện**) | `D-413` ①(2) |

**4 ảnh story đổi** (đo `N189`, container Linux `u52-sinh-anh`, config `e2e/visual/playwright.story.config.ts`):

1. `story-pat-patterns-datatable-empty-filtered.png`
2. `story-pat-templates-crud-danhsach-empty.png`
3. `story-pat-templates-crud-danhsach-empty-filtered.png`
4. `story-pat-templates-baocao-empty.png`

**Ảnh thứ 5 — có điều kiện:** `story-pat-patterns-datatable-empty.png` (cùng `renderTable({ rows: [] })`, cùng cell
`.ui-datatable__empty`) **chỉ** đổi nếu `qa` đo đỏ **và** cặp expected/actual chứng minh khác biệt **chỉ** là padding dọc ô
empty; khi đó nằm trong **cùng** commit (`D-413` ①(2)). Không đỏ ⇒ **không** đổi.

**Vì sao (và vì sao chỉ 4):** baseline story cũ chụp bằng **Vite** với padding `--space-8` (ô empty ~80 px) — **outlier** so với
sản phẩm **Next** dùng padding ô `8/20` px (`--table-cell-py`/`--table-cell-px`, `Table.css:35-36`) ⇒ ô empty **49 px**, đúng
baseline route `7bd290d`. `U52-b2` đổi thứ tự CSS làm khai báo `padding` **trùng** của `.ui-datatable__empty`
(`DataTable.css:170-173`) thắng ⇒ Next 97 px; `D-413` ①(1) bỏ khai báo trùng (giữ `ds` vá) ⇒ sản phẩm/route về **49 px**,
**0 px lệch sản phẩm**. Vì vậy chỉ **4 ảnh story** phải re-baseline **một lần** về đúng trạng thái sản phẩm.

**Điều kiện thực thi (thiếu một điều ⇒ đỏ, `D-413` ⑥):**

- **Chỉ 4 ảnh** (+ ảnh thứ 5 có điều kiện); **không** ảnh route, **không** `A`/`D`/tệp lạ. Sau lượt,
  `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` = **đúng các `M` ảnh `story-`** trong danh sách.
- **Một** lượt `--update-snapshots` **giới hạn đúng ca**, container Linux `u52-sinh-anh`, config `playwright.story.config.ts`,
  `-g` hẹp (`D-413` ①(2)); **không** `--update` toàn bộ, **không** chạy `playwright.visual.config.ts` (route) (`D-413` ⑥(3)).
- Mỗi ảnh có **cặp expected/actual** chứng minh khác biệt **chỉ** padding dọc ô empty (route 49 px vs story cũ ~80 px). Diff
  khác chrome/nhãn/màu/hình học ⇒ **dừng, `blocked`**, **không** `--update` ảnh đó (`D-413` ①(2)(4), `D-408` ①(4)).
- **Không** đổi `maxDiffPixelRatio 0.001`, ngưỡng ảnh, `NguongByte`/`NganSachByte`, `11-ci-linux.md` BR-04/BR-05.
- Sau commit: **2 lượt story sạch liên tiếp** (không `--update`, không DB) đều **386/386**; **route 92/92** (một lượt, không
  `--update`); `git status` ảnh **rỗng** sau lượt 2 (`D-413` ①(4) ⑥(6)).
- **Đường lùi:** `git revert` commit ảnh story (**PNG-only**, 4–5 tệp) — **không** đụng ảnh route/bundle (`D-413` ④).

---

## 8. Truy vết / tham chiếu

| Nguồn | Dùng cho |
|---|---|
| `D-412` (N187) | Chốt `AQ1`–`AQ3`; không analyzer; lazy `Dialog`; điều kiện lazy `ColumnChooser`; ngoại lệ có thời hạn; luật `B1–B5`; các cổng đỏ ⑥ |
| `D-413` ① (N189) | Phạm vi ảnh: route/CI **0 ảnh**; story re-baseline **hẹp** 4 ảnh empty (cổng tay); giữ cell-padding sản phẩm 49 px; điều kiện/cổng đỏ ⑥ |
| `D-411` ③④ | Chuỗi `U52-b1 → b2 → b3` trước `U52-4`; vẫn vượt ⇒ dừng, hỏi người; p95 đỏ ⇒ gộp vào `b2` (tiêu chí p95 đã được `D-414` thay bằng median/max) |
| `D-361` ①(1)(4)(5)(6) | Ngưỡng 200 KiB/204800 B, cách đo gzip-9 từ manifest, Windows bỏ đo, cấm nới/re-baseline |
| `D-410` ①(2) ⑥(3)(4) | Linux là môi trường cổng; p95 Docker Desktop "chưa kết luận"; cấm nâng ngưỡng/tắt bước |
| [`../inbox/UI-52-bundle-analysis.md`](../inbox/UI-52-bundle-analysis.md) | Số CI, phân bổ chunk/module, phương án A–F, ước lượng, rủi ro, `AQ1`–`AQ3` |
| [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §8 | Ngân sách, 2 mức đo, 7 tiền tố route danh sách |
| [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §8.1 | Luật `B1–B5` (cấm barrel, entry con theo tầng, cấm Radix meta, giữ `sideEffects`, ESLint) |
| [`11-ci-linux.md`](11-ci-linux.md) BR-04/BR-05 | Phép đo ảnh không đổi; 92 ca / không nới ngưỡng ảnh |
| [`07-shell-thi-diem.md`](07-shell-thi-diem.md) BR-05/BR-16/BR-18, §3.4 | Palette/hotkey/a11y; ngân sách; hành vi shell — chỉ đọc, **không** đổi BR |
| `docs/tests/UI-52-testplan.md` (U52-b3) | Nơi ghi bằng chứng dưới nhãn **`BUNDLE-BR-xx`** (bảng byte 9 route, module = 0, ảnh 92/92, p95, negative control) — không trùng dải `BR-01…BR-15` của `11-ci-linux.md` |

---

## 9. Rủi ro & đường lùi

| # | Rủi ro | Phát hiện / đường lùi |
|---|---|---|
| R1 | Entry con vẫn kéo cả gói (Next 15 + `transpilePackages`) | (A) không dựa vào tree-shake: mỗi entry chỉ reachable đúng file. Đo manifest ở `U52-b2`; còn kéo cả gói ⇒ tìm `exports` map/import barrel sót, **không** đổi kiến trúc |
| R2 | Đổi Radix sang `radix-ui/*` sai tên | `tsc --noEmit` + `pnpm --filter @ecommerce/ui test` bắt ngay; build fail-closed |
| R3 | Thứ tự CSS khi component lazy | Token/theme ở root layout; so ảnh + kiểm 4 trạng thái (mở/đóng/loading/empty) |
| R4 | Storybook/test vỡ vì `exports` con | Storybook/test dùng đường tương đối; chỉ app đổi. Chạy `pnpm --filter @ecommerce/ui test` + `build-storybook` |
| R5 | Đổi `data-testid`/URL/tham số/hành vi | Cấm trong `U52-b2`; E2E 8/8 + so ảnh phải xanh (BR-09) |
| R6 | Ảnh **route** Linux lệch do lazy | Danh sách ảnh **route/CI** dự kiến đổi **RỖNG**; lệch ⇒ **dừng**, bỏ đòn lazy, không `--update` (BR-08, `D-412` ①(3)(4)). Story: đúng 4 ảnh empty của `D-413`; lệch ngoài tập hoặc khác ngoài padding dọc ⇒ **dừng**, báo `blocked` |
| R7 | Lazy `ColumnChooser`/`Select` đổi DOM first paint | 1 px lệch ⇒ bỏ lazy, giữ entry con, chấp nhận +2,75/+7,33 KiB và đo lại |
| R8 | Vẫn vượt sau tối ưu | `D-412` ①(4): dừng, `U52-4` = `PH blocked`, trình người ngoại lệ có thời hạn; **không** nâng ngưỡng/re-baseline **bundle/route**/đổi shell |
| R9 | Hotkey trễ do lazy cả palette | Wrapper hotkey/trigger/`Kbd` eager (BR-07); lazy **chỉ** `Dialog`+body |

**Đường lùi tổng:** `git revert` commit `U52-b2`/`U52-b3` theo hàng, hoặc `git checkout <commit trước U52-b2> --
packages/ui/package.json packages/ui/src apps/admin-web`; tắt từng đòn bằng một thay đổi (bỏ `dynamic()`, bỏ entry con, trả
`radix-ui/<primitive>` → `radix-ui`). Baseline ảnh **route** **không đổi** nên **không** sinh lại ảnh route; ảnh **story** được
re-baseline **một lần** theo `D-413` (lùi: `git revert` commit PNG-only của ảnh story). 0 DB · 0 migration · 0 gói ·
0 `schema.d.ts`.

---

## 10. Câu mở còn lại

**Không.** `AQ1`–`AQ3` của bản phân tích đã chốt trong `D-412` ①(2)(3)(4). `AQ3` **không** phải câu mở ở `U52-b1` — nó là
**điều kiện chuyển người** ở `U52-b3`: nếu sau mọi đòn đảo ngược được mà `inventory/bill`/`notifications/queue` vẫn > 200 KiB
thì dừng, `U52-4` = `PH blocked`, trình người (BR-11). Không có câu nào cần `D-xx` mới trong hàng này.

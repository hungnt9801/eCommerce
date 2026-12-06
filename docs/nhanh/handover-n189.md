# Handover N189 — WP-52 / hàng `U52-b3` (chuỗi `ui-2`, U3 kiểm) — XONG

> Phiên `N189` · chuỗi `ui-2` · WP-52 · hàng `U52-b3` (`qa · rev`) · nhánh `feat/ui-wp52-ci-linux`
> · đỉnh trước phiên `0dff1c2` · ngày 04–05/12/2026.
> Kết quả: **bundle Linux 9/9 route < 204 800 B** (max `inventory/bill` 200 006 B) · **route 92/92** ·
> **story 386/386 ×2 lượt sạch** sau `D-413` · **E2E 8/8** · **rev PASS · P1=0** · phát hiện + vá một
> **hồi quy CSS thật của U52-b2** (ô bảng rỗng 97 px → 49 px) · `D-413` re-baseline **hẹp 4 ảnh story**
> (route/CI **0 ảnh**).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline phiên | build **0 error / 9 warning** (1 m 16,77 s) · unit **2 691/2 691** · link **PASS** (520 tệp · 1 555 link · 3 333 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** · probe **WP-52 exit 0** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` · `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` |
| Điều kiện vào | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` **exit 0** (`07` ghi "Không có tài liệu feature") | cùng lệnh |
| **Bundle Linux** (`tools/kiem-ngan-sach-bundle.ps1`, exit 0, `.next` build ngay trước, không in `BỎ QUA ĐO`) | `product/item` **183 866** · `inventory/bill` **200 006** · `order/manage` **185 738** · `customer/list` **184 200** · `pos/bill/list` **188 867** · `promotion` **185 487** · `notifications/queue` **187 847** · `notifications/batches` **173 211** · `notifications/templates` **185 148** B — **9/9 < 204 800**; max còn **4 794 B** | container `u52-sinh-anh` (Ubuntu 24.04, image `ecommerce-sinh-anh-linux:u52`, playwright 1.64.1, node v24.16.0, pnpm 10.22.0) · `artifacts/agents/n189/container-logs/n189d-bundle.log` |
| **Module First Load** (BUNDLE-BR-06, script một lần, không thêm dependency) | **24 tệp** First Load · **7 gói** (`react-hook-form`, `zod`, `@hookform/resolvers`, `sonner`, `react-day-picker`, `date-fns`, `cmdk`) + **8 primitive chết** (`NavigationMenu`, `ScrollArea`, `Slider`, `HoverCard`, `OneTimePasswordField`, `PasswordToggleField`, `Toolbar`, `AspectRatio` — regex loại `preserveAspectRatio`) = **0**; `cmdk-` chỉ **1 chunk lazy**; `ok=true` | `artifacts/agents/n189/kiem-module-firstload.mjs` → `.../container-logs/n189d-module-trace.json`, `n189d-dead-primitive.txt` |
| Barrel/Radix | `from "@ecommerce/ui"` app = **0** · `from "radix-ui"` gói = **0** · tệp dùng `radix-ui/<primitive>` = **21** · `@ecommerce/ui/src/` = **0** · `sideEffects = ["**/*.css"]` | `grep` (ORCH đo lại) |
| **Route visual** | **92/92 passed (8,1 phút)** exit 0, **không `--update`**; **236 PNG host ⇔ container md5 khớp**; axe route `critical=0`, `soRouteBoQua=0` (27 route) | `artifacts/agents/n189/container-logs/n189d-visual-route.log` |
| **Story visual** | build lại **storybook từ mã cuối** (exit 0) → phát hiện 4 ảnh empty lệch → `D-413` re-baseline hẹp **đúng 4 ảnh story** → **2 lượt sạch 386/386 (14,7 phút · 13,7 phút)** exit 0; **0 ảnh route** đổi | `.../n189d-storybook-build.log` · `n189d-story-update.log` · `n189d-story-r1.log` · `n189d-story-r2.log` |
| **E2E** | **8/8 passed (1,8 phút)** exit 0 trên DB sạch `ecommerce_u52_n189d` | `.../n189d-e2e.log` |
| **Axe** | route `tong.dem.critical=0`, `soRouteQuet=27`, `soRouteBoQua=0`; matrix `tongDem.critical=0`, `soLuot=108`, `soRouteBoQua=0`, `soLuotBoQua=0`; `serious=20` là **nợ kế thừa** (P2) | `axe-summary.json` · `axe-matrix-summary.json` |
| **p95 DataTable** | `patterns-datatable--rows-1000` **18,40 ms** (median 16,70 · max 51,50 · `pass=false`); `templates-crud-danhsach--rows-1000` **29,50 ms** (`pass=false`); `tatCaDat=false`. **16,30 ms là `[UI-50 BR-10]` POS** ("mở tab HĐ mới"), **không phải DataTable**. Container Docker Desktop **không thẩm quyền** (`D-410` ①(2)) ⇒ **BUNDLE-BR-10 = 👤 chưa kết luận**, chờ CI Linux `U52-n1` | `.../n189d-visual-route.log:2657` · `n189d-story-r2.log` |
| **Hồi quy U52-b2 phát hiện + vá** | bỏ barrel đổi **thứ tự CSS** ⇒ `.ui-datatable__empty` (padding `--space-8`=32px) thắng `.ui-table__td` (8/20px) ⇒ ô bảng **rỗng** cao **97 px** thay vì **49 px** baseline. Đối chứng mã cũ `7bd290d` **cùng DB**: #16 **54 707 px** và #21 **415 651 px** *y hệt* mã mới (do dữ liệu/ảnh chuẩn); #20 cũ **294 022 px** vs mới **332 850 px** (+38 828, tất định) = do CSS. `ds` bỏ khai báo padding trùng ⇒ route **92/92** | `artifacts/agents/n189/` (`visual-fail/`, `visual-old/`, `visual-fail2/`, `so-anh.mjs`, `container-logs/n189-old-visual3.log`, `n189-new-visual3b.log`) |
| **D-413** | baseline route (webpack, 49 px) và story (Vite, ~80 px) **vốn khác nhau** cho cùng DOM; `D-413` (TẠM CHỐT, A) giữ cell-padding cho sản phẩm/route (0 px lệch vs `7bd290d`) + re-baseline **hẹp 4 ảnh story** (`story-pat-patterns-datatable-empty-filtered`, `story-pat-templates-crud-danhsach-empty`, `story-pat-templates-crud-danhsach-empty-filtered`, `story-pat-templates-baocao-empty`); `story-pat-patterns-datatable-empty` **không** đổi | `docs/nhanh/decisions.md` `D-413` · `check-agent-artifact -Kind decision -Id D-413` **DAT** |
| Kiểm máy | testplan `-Srs docs/ui/12-bundle.md` **DAT** (12 BR, thiếu 0) · `-Srs docs/ui/11-ci-linux.md` **DAT** (15 BR, thiếu 0) · review **DAT** (`PASS · P1=0`) · decision `D-413` **DAT** · link **PASS** (520 tệp/1 555 link/3 345 backtick) | các lệnh trong `docs/tests/UI-52-testplan.md` §Checker |
| Cổng nhẹ host `kiem-tat-ca.ps1` | bước **1–14 XANH** (unit 2 691 · integration 171 · mermaid 214/0 · typecheck · lint · contrast · storybook · i18n · gen:api 0 diff · DB 25/25); bước 12 bundle **bỏ đo trên Windows** (`D-335`, Linux là thẩm quyền); bước **15: 62/63** — 1 đỏ **Y1** do launcher cục bộ gitignored (tiền lệ `D-339`), **không phải** thay đổi phiên | `artifacts/agents/n189/kiem-tat-ca.log` · `tools/_tam-kiem/test-cong.log` |
| Phạm vi git | **0 `.cs` · 0 migration · 0 gói · 0 `pnpm-lock.yaml` · 0 `.github/workflows/ci.yml` · 0 `schema.d.ts` · 0 `messages`**; thay đổi: **1 CSS** (`DataTable.css` bỏ padding trùng + comment `D-413`) · **4 PNG story** · docs (testplan/review/12-bundle/deploy/decisions/hàng đợi/handover) · state | `git diff --stat` |

### 1.5. Chi tiết đối chứng cũ/mới (quan trọng cho người kiểm sau)

- **Cùng DB `ecommerce_u52_n189`** (1 khách, 5 KM, 7 snapshot sau lượt visual đầu):
  - #16 = **54 707 px**, #21 = **415 651 px** — **y hệt** giữa mã cũ `7bd290d` và mã HEAD ⇒ do **dữ liệu/ảnh chuẩn**, không do U52-b2.
  - #20 = mã cũ **294 022 px** vs mã mới **332 850 px** — **tất định**, do **thứ tự CSS** (empty-state).
- **DB sạch mới `ecommerce_u52_n189d`** (144 bảng + E2E 8/8): sau vá CSS route **92/92**; empty tbody về **49 px** đúng baseline.
- Không `--update` route, không đổi `maxDiffPixelRatio 0.001`, không re-baseline route; 4 ảnh story re-baseline có `D-413` + một commit PNG-only.

## 2. Chưa xong / cắt giữa

- **BUNDLE-BR-10 (p95)** = 👤 **chưa kết luận**: DataTable trong container 18,40/29,50 ms `pass=false`; số thẩm quyền phải là CI Linux `U52-n1` (2 lượt). Không được tuyên bố "đạt p95".
- **BUNDLE-BR-12** còn 🟡: thiếu **tên chunk từng route + run id CI** cho lượt Linux (đo container); bổ sung khi `U52-n1` chạy bước bundle.
- **`U52-4`** (F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` Linux) là hàng kế; chưa FF `tich-hop/ui`.
- Cổng nhẹ host `kiem-tat-ca.ps1`: bước **1–14 XANH**, bước **15 62/63** — 1 đỏ **Y1** do launcher cục bộ gitignored (`D-339`), tiền lệ N188, **không phải** thay đổi phiên; bước 12 bundle bỏ đo Windows (`D-335`), số Linux là thẩm quyền. Log `artifacts/agents/n189/kiem-tat-ca.log`.

## 3. Migration đã áp

**Không có.** 0 `.cs`, 0 migration, không chạm schema/DB dev. Hai DB **mới tạo additive** cho lượt kiểm: `ecommerce_u52_n189`, `ecommerce_u52_n189d` (fixture, không dữ liệu thật); Redis db11/db12. **Không** `DROP DATABASE`, **không** `FLUSHALL`, **không** đụng `ecommerce_u52`/Redis db0/13/14/15.

## 4. Quyết định mới

- **`D-413`** (TẠM CHỐT, DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, 05/12/2026, N189) — phương án **A**: giữ vá bỏ padding trùng của `.ui-datatable__empty` (sản phẩm/route 0 px lệch vs `7bd290d`), **re-baseline hẹp đúng 4 ảnh story** (cổng tay `D-405` ②), route/CI **0 ảnh** và mọi ngưỡng không đổi; `reviewBefore = U52-4 · merge main · release`. Đã thêm dòng hàng đợi `docs/agents/hang-doi-xem-lai.md`.
- Áp `D-412`: **không** analyzer/dev-dependency; **không** thử lazy `ColumnChooser`/`Select`/`Timeline` (A+B đã 9/9); lazy `CommandPalette Dialog` giữ nguyên.
- Tôn trọng `D-361`/`D-410` ⑥: không nâng ngưỡng/re-baseline bundle/route; p95 container không kết luận.

## 5. Nợ / rủi ro

1. **p95 DataTable** 18,40/29,50 ms `pass=false` trong container; chủ **CI Linux `U52-n1`** (BR-10 👤). Không sửa ngưỡng.
2. **Story là cổng tay** (`D-405` ②): 386 ca không vào CI; 4 ảnh empty đã re-baseline theo `D-413`, 2 lượt sạch 386/386.
3. **Axe serious 20 (matrix) / 8 (route)** là nợ kế thừa (token `color-contrast`, `DataTable scrollable-region-focusable`), `critical=0`; chủ `ds`/`ux`/`fe`.
4. **`CostEngineService` không resolve `ICostFeedLookup`** — lỗi **có sẵn** (đã ghi `artifacts/demo/BAO-CAO-DEMO.md`, `D-325`), API DLL y hệt old/new, **không** do U52-b2; chủ `be`/`ops`.
5. **DB/Redis kiểm**: `ecommerce_u52_n189` (đã có fixture) + `ecommerce_u52_n189d` (sạch + E2E) + Redis db11/db12; dọn khi không cần (fixture, không dữ liệu thật). Container `u52-sinh-anh` giữ `/work` + log; bản sao log ở `artifacts/agents/n189/container-logs/`.
6. **Cổng nhẹ host `kiem-tat-ca.ps1`**: kết quả thật ở `artifacts/agents/n189/kiem-tat-ca.log` (ghi khi đóng phiên; đỏ do Y1 launcher cục bộ `D-339` nếu có — không phải thay đổi phiên).
7. **Cảnh báo hook "ghi ngoài vùng"** khi chạy `ds`/`ux`/`ops` **song song**: mỗi vai đọc chung `git status` nên thấy tệp của vai khác; nội dung từng tệp đúng phạm vi (đã kiểm diff). Phiên sau: **chạy tuần tự** các vai ghi khác vùng.
8. **`ci.yml`**: commit `96fc399 ci: U52-n1 ...` (bản vá CI của **hàng người**) đã có trên nhánh từ trước N187; U52-b2/b3 **không** sửa `ci.yml` (`git diff 7bd290d -- .github/workflows/ci.yml` rỗng). Hàng `U52-n1` vẫn 👤 (xác nhận required check + PR thử của người).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-52 hàng `U52-b3` → mở hàng `U52-4`** (chuỗi `ui-2`, WP-52, F6 OPS + G6).

- `U52-4` (`ops · ORCH`): `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` **trong container Linux** (`D-410`), `docs/ops/UI-52-deploy.md` có đường lùi, `07` §13 một dòng; G6 xanh ⇒ commit + **push fast-forward** nhánh WP lên `tich-hop/ui` (chỉ FF; bị từ chối ⇒ `PH dodang`, không force/merge).
- **BR-10 p95**: dùng số CI Linux `U52-n1` (2 lượt) để kết luận; nếu đỏ ⇒ chủ `U52-b2`/perf (không nới ngưỡng).
- **BR-12**: bổ sung tên chunk từng route + run id CI khi có.
- Sau `U52-4`: người `U52-n1` (áp/xác nhận CI — bản vá đã có ở `96fc399`, còn xác nhận required check + PR thử) → người `U52-n2` (ký GĐ3 + một PR gộp `tich-hop/ui → main`).

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `0dff1c2`.
- Commit của phiên: **(a)** `e585ff5` — `fix(ui): N189 - WP-52 U52-b3 bo padding trung .ui-datatable__empty (D-413)` (CSS + 4 PNG story) · **(b)** `6c714af` — `docs(ui): N189 - WP-52 U52-b3 testplan/review D-413 handover` (tài liệu + state + `07` §13). **Chưa** đưa vào `tich-hop/ui`; **chưa** có PR (PR gộp mở ở `U52-n2` theo `D-407`).
- **Đã push** nhánh WP sau commit (nếu push lỗi, ghi ở câu trả lời cuối).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `ds` (vá CSS) | 1 | 0 | bỏ padding trùng + comment `D-413`; vitest DataTable **28/28**, typecheck 0 |
| `qa` (testplan) | 2 | 0 | testplan 12+15 BR DAT; sửa p95/NC/module-trace theo REV |
| `rev` (review) | 2 | 0 | PASS · P1=0; P2 F-8 (p95), F-10 (diff > K-04), F-11 (axe nợ); F-9/F-12 đã đóng |
| `decider` | 1 | 0 | `D-413` (A) + dòng hàng đợi |
| `ux` | 1 | 0 | `12-bundle.md` §7 route 0 / story 4 ảnh |
| `ops` | 1 | 0 | `UI-52-deploy.md` §5.1 recipe `D-413` |
| **ORCH** | — | **0** | baseline, container Linux (build/bundle/module/route/story/E2E/axe), đối chứng old/new, re-baseline hẹp, checker, handover, commit/push |

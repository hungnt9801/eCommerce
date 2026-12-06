# Handover N190 — WP-52 / hàng `U52-4` (chuỗi `ui-2`, F6 OPS + G6) — DỞ DANG (G6 đỏ bước 16)

> Phiên `N190` · chuỗi `ui-2` · WP-52 · hàng `U52-4` (`ops · ORCH`) · nhánh `feat/ui-wp52-ci-linux`
> · đỉnh trước phiên `bab11f0` · ngày 05/12/2026.
> Kết quả: **G6 `-DayDu` trong container Linux — bước 1–15 XANH, bước 16 ĐỎ (p95), exit 1**; E2E **8/8** và
> route visual **92/92** chạy tay đạt; **G6 CHƯA XANH** ⇒ `U52-4 = PH blocked`, **không** FF `tich-hop/ui`
> (`D-410` ⑥(5)); phép thử thẩm quyền là **CI Linux `U52-n1`** (hàng người).

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline phiên | build **0 error / 9 warning** (1 m 19,34 s) · unit **2 691/2 691** (12 s) · link **PASS** · hooks **pass** · mermaid **214 khối / 0 lỗi** · probe **WP-52 exit 0** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `pwsh -File tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` · `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` |
| Điều kiện vào | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` **exit 0** (`07` ghi "Không có tài liệu feature") | cùng lệnh |
| **G6 `-DayDu` trong container Linux** (`D-410`) | container `u52-sinh-anh` (Ubuntu 24.04 · .NET 10.0.400 · node v24.16.0 · pnpm 10.22.0) · mã **`bab11f0`** · DB sạch `ecommerce_u52_n190` (**144 bảng**) · Redis db12 · `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` **bước 1–15 XANH, bước 16 ĐỎ, exit 1** | `artifacts/agents/n190-g6h.log` |
| Bước 1–15 XANH | build **0 lỗi** (162,5 s, 9 warning có sẵn) · unit **2 691/2 691** · integration **171/171** (Testcontainers thật) · mermaid **214/0** · cổng tài liệu WP-52 **XANH** · FE typecheck+Vitest · lint · contrast · build-storybook · i18n **1661 = 1661** · bundle **9/9 < 204 800 B** (max `inventory/bill` **200 008**) · gen:api **0 diff** · DB **25/25** · test-cổng **63/63** | `n190-g6h.log` · `n190-test-cong.log` |
| **Bước 16 ĐỎ — p95** | `patterns-datatable--rows-1000` **17,10 ms** (median 16,70 · max 19,70 · 122 frame) · `templates-crud-danhsach--rows-1000` **18,20 ms** (median 16,70 · max 24,70 · 121 frame) > **16,7 ms** ⇒ exit 1. **Không thẩm quyền** (Docker Desktop chia CPU, `D-410` ①(2)) ⇒ ghi "chưa kết luận, chờ CI Linux `U52-n1`"; **không** đổi ngưỡng/bỏ bước | `artifacts/agents/n190-fe-perf-datatable.log` |
| E2E (chạy tay, cùng DB mới reset) | **8/8 passed (1,2 m)** trên DB sạch 144 bảng sau `DbMigrator` | `tools/e2e.ps1` → `artifacts/agents/n190-e2e.log` |
| Visual route (chạy tay sau E2E) | **92/92 passed (6,8 m)**, **không `--update`**; axe route/matrix `critical = 0`, `soRouteBoQua = 0`; matrix `serious = 20` là nợ kế thừa `D-405` ② | `playwright.visual.config.ts` → `artifacts/agents/n190-visual.log`, `n190-axe-*.json` |
| **F6 OPS** | `docs/ops/UI-52-deploy.md` thêm **§10** (N190): bảng bước 1–16, số bundle, p95, E2E/visual, điều kiện môi trường, kết luận "G6 chưa xanh", đường lùi §6 xác nhận | `ops` (1 lượt, 0 chặn) |
| Sửa môi trường để cổng chạy được (ghi trong deploy §10.5) | **(1)** giải nén LF `git -c core.autocrlf=false -c core.eol=lf archive` (CRLF làm `gen:api` drift giả + test-cổng B2 sai) · **(2)** `dotnet build-server shutdown` + xoá `eCommerce.Web/obj|bin` (Razor RZ1021 giả khi cache/CRLF) · **(3)** `TESTCONTAINERS_RYUK_DISABLED=true` + `TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal` · **(4)** copy `tools/node_modules` (jsdom/mermaid) · **(5)** `MSBUILDDISABLENODEREUSE=1 UseSharedCompilation=false` | `docs/ops/UI-52-deploy.md` §10.5 · log `n190-*.log` |
| Phạm vi git | **0 `.cs` · 0 migration · 0 gói · 0 lock · 0 `ci.yml` · 0 `schema.d.ts` · 0 ảnh baseline đổi**; thay đổi: `docs/ops/UI-52-deploy.md` (§10) · handover + `07` §13 · state/hàng chuỗi | `git status --short` |

## 2. Chưa xong / cắt giữa

- **`U52-4` chưa đạt DoD**: G6 exit **1** ở bước 16 (p95). Không FF `tich-hop/ui` (`M3`, `D-410` ⑥(5)).
- **p95 DataTable** = **chưa kết luận**: số container 17,10/18,20 ms **không thẩm quyền**; phải dùng **CI Linux `U52-n1` (2 lượt)**. Không nới 16,7 ms.
- **`U52-n1`** (người): áp/xác nhận bản vá CI (đã có `96fc399` trên nhánh), mở PR thử để lấy số CI Linux thẩm quyền cho bundle + p95 + visual, xác nhận required check.
- **`U52-n2`** (người): ký GĐ3 + một PR gộp `tich-hop/ui → main` (`D-407`).
- Sau khi có số `U52-n1`: **mở lại `U52-4`** để chạy/đối chiếu G6; nếu CI xanh ⇒ FF `tich-hop/ui`; nếu p95 đỏ trên CI ⇒ chủ `U52-b2`/perf (không nới ngưỡng).

## 3. Migration đã áp

**Không có.** 0 `.cs`, 0 migration. DB **mới tạo additive** cho lượt kiểm: `ecommerce_u52_n190` (fixture, 144 bảng, không dữ liệu thật); Redis **db12** (đã `FLUSHDB` trước lượt). **Không** `DROP DATABASE` ngoài DB fixture, **không** `FLUSHALL` toàn cục, không đụng `ecommerce_u52`/`ecommerce`/production.

## 4. Quyết định mới

- **0 `D-xx` mới.** Áp `D-410` (G6 Linux; p95 container không kết luận; không FF khi G6 chưa xanh) và `D-413` (giữ vá CSS empty-state, route 0 ảnh đổi).
- Các thích ứng môi trường ở §1 là việc **F6 OPS** (đảo ngược được, đã ghi deploy §10.5), không phải quyết định sản phẩm.

## 5. Nợ / rủi ro

1. **p95 DataTable**: 17,10/18,20 ms trong container; **chờ CI Linux `U52-n1`** (2 lượt). Không sửa ngưỡng.
2. **G6 chưa có lượt xanh trọn**: bước 17/18 chỉ chạy tay (do bước 16 dừng cổng); E2E 8/8 + visual 92/92 là số đo đạt trong container.
3. **Môi trường container** cần 5 thích ứng ở deploy §10.5 — lượt sau phải làm lại (LF archive, Testcontainers env, tools/node_modules, build-server shutdown, cờ build). Image gốc chưa vá các điểm này.
4. **Story là cổng tay** (`D-405` ②): N190 không chạy lại 386 story; N189 đã 2 lượt sạch 386/386.
5. **Axe serious 20 (matrix) / 8 (route)** là nợ kế thừa (token contrast, `DataTable` scrollable-region-focusable), `critical = 0`; chủ `ds`/`ux`/`fe`.
6. **`CostEngineService` không resolve `ICostFeedLookup`** — lỗi có sẵn (`D-325`), không do WP-52; chủ `be`/`ops`.
7. **`ci.yml`**: không sửa trong N190; bản vá step `11b` vẫn là việc người ở `U52-n1`.
8. **DB/Redis kiểm**: `ecommerce_u52_n190` + Redis db12 (fixture) — dọn khi không cần.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-52 hàng `U52-4` (G6 đỏ bước 16 p95) — chờ người `U52-n1` lấy số CI Linux thẩm quyền rồi mở lại `U52-4`.**

- Người `U52-n1`: xác nhận bản vá CI + mở PR thử `feat/ui-wp52-ci-linux → tich-hop/ui`, lấy **2 lượt** CI Linux cho bundle + p95 + visual; xác nhận required check.
- Sau đó mở lại `U52-4`: nếu G6/CI xanh ⇒ FF `tich-hop/ui` (chỉ FF, bị từ chối ⇒ `PH dodang`, không force/merge); nếu p95 đỏ trên CI ⇒ chủ `U52-b2`/perf, **không nới ngưỡng**.
- Tái lập môi trường theo `docs/ops/UI-52-deploy.md` §10.5 (LF archive + Testcontainers env + tools/node_modules + build-server shutdown).

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `bab11f0`.
- Commit của phiên: **(a)** `966a35a` — `docs(ui): N190 - WP-52 U52-4 G6 Linux do p95 + handover` (deploy §10 + handover + `07` §13 + state). **Chưa** đưa vào `tich-hop/ui` (G6 chưa xanh — `D-410` ⑥(5)); **chưa** có PR (PR gộp mở ở `U52-n2` theo `D-407`).
- **Đã push** nhánh WP sau commit (nếu push lỗi, ghi ở câu trả lời cuối).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `ops` (F6) | 1 | 0 | `docs/ops/UI-52-deploy.md` §10 (N190) + đường lùi |
| **ORCH** | — | **0** | baseline, dựng môi trường container, chạy G6 (8 lượt do lỗi môi trường), E2E/visual tay, checker, handover, commit/push |

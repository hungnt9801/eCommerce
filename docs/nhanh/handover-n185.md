# Handover N185 — WP-52 / hàng `U52-3` (chuỗi `ui-2`, U3 kiểm) — XONG

> Phiên `N185` · chuỗi `ui-2` · WP-52 · hàng `U52-3` (`qa · a11y · rev`) · nhánh `feat/ui-wp52-ci-linux`
> (đỉnh trước phiên `58ebc92`) · ngày 04/12/2026.
> Kết quả: testplan `UI-52` (15/15 BR) · `a11y` PASS P1=0 · `rev` PASS P1=0 · negative control đỏ→xanh ·
> cổng nhẹ **15/15 exit 0**. **0 tệp mã sản phẩm, 0 migration, 0 `D-xx` mới.**

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Điều kiện vào | **XANH** — WP-52 không có mã tài liệu | `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-52` → exit 0 |
| Baseline link | **PASS** — 491 tệp · 1 531 link · 3 241 backtick · **0** chết | `pwsh -File tools/kiem-link-tai-lieu.ps1` → exit 0 |
| Baseline mermaid | **214 khối · 0 lỗi** | `npm --prefix tools run check:mermaid` → exit 0 |
| Baseline hooks | **49/49 pass** | `node --test .claude/hooks/test/hooks.test.mjs` → exit 0 |
| `qa` — testplan | `docs/tests/UI-52-testplan.md`: **15/15 BR** (9 🟢 đo được · 1 🟡 BR-15 N/A log backport do `D-407` · 5 👤 BR-10…BR-14 việc người `U52-n1`/`U52-n2`), không nhận đạt phần chưa làm | `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/11-ci-linux.md` → **DAT** exit 0 |
| `qa` — route sạch | **92 passed (6.6m)**, exit **0**, không `--update`; `--list` = **92** | `N185-route-round1.log` / `.exit` (container `u52-sinh-anh`) |
| `qa` — story sạch | **386 passed (13.6m)**, exit **0**, không `--update`; `--list` = **386**; vẫn là **cổng tay** (`D-405` ②) | `N185-story-round1.log` / `.exit` |
| Bất biến ảnh | Sau 2 lượt: `git status --porcelain -- …/__screenshots__/` = **rỗng**; **236 PNG** (`find` = `git ls-files` = manifest **236 dòng**); so `f486072`: **163 `M`, 0 `A`/`D`** | `git status` · `git diff --name-status` |
| BR-04 / BR-05 | Config + `support/manhinh.ts` so `f486072` = **rỗng**; `specs/**` chỉ `01-tinh.spec.ts` **+6 dòng = 2 hunk** (`D-408` `#5`, `D-409` `#13`); 0 `test.skip` mới | `git diff --stat f486072 -- …` |
| 0 mã sản phẩm | `git diff --stat f486072..HEAD -- packages apps/admin-web/{app,components,lib} src test shared` = **rỗng**; 0 `.cs`, 0 migration, `schema.d.ts`/`package.json`/`pnpm-lock.yaml` 0 đổi | `git diff --stat` |
| Axe route | 27 route light/vi: `critical=0`, `serious=8`, `moderate=2`, `minor=4`, `soRouteBoQua=0`, `soRouteQuet=27` | `axe-summary.json` (`taoLuc 2026-12-04T03:58:19Z`) |
| Axe matrix | 108 lượt = 27×{light,dark}×{vi,en}: `tong.tongDem.critical=0`, `serious=20`, `moderate=8`, `minor=16`, `soRouteBoQua=0`, `soLuotBoQua=0` | `axe-matrix-summary.json` (`04:01:54Z`) |
| `a11y` | `docs/reviews/UI-52-a11y.md` — **VERDICT: PASS · P1=0** (P2=8 nợ kế thừa token/DataTable; P3=2); 0 serious mới do WP-52 (0 dòng DOM/CSS sản phẩm) | `check-agent-artifact.ps1 -Kind review` → **DAT** exit 0 |
| `rev` | `docs/reviews/UI-52-review.md` — **VERDICT: PASS · P1=0** (P2=2 tài liệu; P3=5); xác nhận 0 mã sản phẩm, 2 hunk test-only, ảnh/axe đúng | `check-agent-artifact.ps1 -Kind review` → **DAT** exit 0 |
| Negative control | `NC-UI52-1`: đột biến **1 px viewport** `900→901` tại `playwright.visual.config.ts:24` ⇒ ca `#3 dashboard` **exit 1 (đỏ)** → khôi phục ⇒ **exit 0 (xanh)**; `KET QUA: DAT` | `tools/agents/negative-control.ps1` + `artifacts/agents/nc-ui52-run.ps1` |
| E2E | Lượt 1 trên DB `ecommerce_u52_n185`: **7/8 (1.2m)** — ca ⑥ `06-doi-trang-thai-don` flaky có sẵn (toast có, nhãn "Chờ/Đang xác nhận" không lên sau 15 s); retry đỏ do seed trùng khoá. Lượt 2 trên DB sạch mới `ecommerce_u52_n185b`: **8/8 passed (53.4s)**, exit 0. Ghi trung thực cả hai; số dùng = 8/8 | `e2e-n185.log`, `e2e-n185-r2.log` |
| Cổng nhẹ — hiện trạng | `test-cong-kiem.ps1 -ChiKiemMoc` = **56/57**, đỏ **Y1** do 3 launcher local gitignored (`tools/ecommerce-{start,run-chung,stop}.ps1`) | `artifacts/agents/test-cong-n185-asis.log` |
| Cổng nhẹ — chuẩn hoá | Ẩn tạm 3 launcher (có backup, **đã khôi phục**) ⇒ `kiem-tat-ca.ps1` **exit 0 · 15/15**: build **68.5 s** · unit **2691/2691** · integration **171/171** · mermaid **214/0** · typecheck **0 lỗi** · lint **0 error/1 warning** · contrast PASS · storybook **38.6 s** · i18n **1661 = 1661** · bundle 0.6 s (Windows bỏ qua, `D-335`) · `gen:api` **0 diff** · DB **25/25** · test-cổng **63/63** | `artifacts/agents/kiem-tat-ca-n185.log` / `.exit` (`EXITCODE=0`) |
| Checker khác | decision `docs/nhanh/decisions.md` = **DAT** (136 dòng); link sau handover = xem §7 | `check-agent-artifact.ps1 -Kind decision` → exit 0 |

## 2. Chưa xong / cắt giữa

- **Không còn phần dở của `U52-3`.** DoD đạt: testplan DAT · a11y + rev DAT (P1=0 cả hai) · negative control đỏ→xanh · `kiem-tat-ca.ps1` exit 0 (sau chuẩn hoá môi trường).
- **2 P2 tài liệu của `rev` (không chặn, chuyển chủ):**
  1. **F-1** — `docs/ui/11-ci-linux.md` BR-07/BR-08 ghi "**đúng 236 dòng `M`**" nhưng §7.3 cho phép trùng byte; số thật **163 `M` + 73 byte-identical** ⇒ câu chữ BR không thể đạt. Chủ `ba`/`ux` sửa BR ("`M` ⊆ 236 đường dẫn; 0 `A`/`D`; 163 `M` + 73 trùng byte"), `qa` đồng bộ testplan.
  2. **F-2** — BR-11/BR-12 còn yêu cầu 13 PR xếp chồng + backport, **mâu thuẫn `D-407`** (một PR gộp, bỏ backport). Chủ `ba`/`arch`/`ux` cập nhật BR kèm `D-407`.
- **P3 `F-7`** — `UI-52-a11y.md` ghi "không có marker `N185-route-round1.exit`", nhưng marker **đã có** (nội dung `0`) sau khi ORCH copy; là ghi chú cũ, không phải lỗi WP.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`. DB dùng cho kiểm: `ecommerce_u52_n185` (E2E lượt 1) + `ecommerce_u52_n185b` (E2E lượt 2 + negative control) tạo mới; Redis db13/14 (trống, không `FLUSHALL db0`); **không** xoá DB cũ `ecommerce_u52`/`ecommerce`, không chạm DB dev/production. Container `u52-sinh-anh` + image giữ nguyên cho `U52-4`.

## 4. Quyết định mới

- **0 `D-xx` mới** trong phiên (không gọi `decider`). Các quyết định áp: `D-405` ①/②, `D-406` ①, `D-407`, `D-408`, `D-409`.

## 5. Nợ / rủi ro

1. **Story là cổng tay** (`D-405` ②): 207 ảnh / 386 ca không vào CI, không phải required check; 2 lượt N184 + 1 lượt N185 là bằng chứng tay.
2. **Axe serious kế thừa:** route 8 + matrix 20 (`color-contrast` token, `scrollable-region-focusable` DataTable) — a11y **P2**, chủ `ds`/`ux`/`fe`; **không** hạ ngưỡng AA. Story axe serious 20 (primitives all-states) cũng kế thừa.
3. **E2E ⑥ flaky có sẵn** — chủ `fe`/`qa` WP UI sau; cần seed/dọn theo `runId` thay khoá cố định.
4. **Y1 môi trường:** 3 launcher local gitignored làm test-cổng 56/57; ẩn tạm ⇒ 63/63, **đã khôi phục**. Không sửa cổng, không xoá tệp người dùng.
5. **P2 F-1/F-2** (mục §2) + **P3 F-3…F-6** của `rev`: cảnh báo mount `docker.sock`, chặn `DROP DATABASE` ngoài tiền tố `ecommerce_u52`, checksum tải Node/docker trong Dockerfile, `D-409` override che nợ CSS `<select>` (điều kiện gỡ ở `UI-52-deploy.md` §5.1) — chủ `ops`/`ds`/`fe`.
6. **CI Linux lần đầu (`U52-n1`)** là phép thử chấp nhận (`D-405` ①(a)); nếu đỏ do font/rasterization ⇒ xử lý theo `D-405`, không nới `maxDiffPixelRatio`/`continue-on-error`.
7. **BR-15** thiếu "log tái sinh cục bộ từng nhánh" — **N/A** do `D-407` bỏ backport; không bịa log.
8. **Môi trường còn chạy:** container `u52-sinh-anh`, image `ecommerce-sinh-anh-linux:u52` (5,1 GB), DB `ecommerce_u52`/`ecommerce_u52_n185`/`n185b`. Giữ cho `U52-4`; dọn bằng `-CheDo Don` khi đóng chuỗi.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-52 (hàng `U52-3` XONG) → mở hàng `U52-4`**

- `U52-4` (`ops · ORCH`): F6 + **G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`** (chạy **một mình**, không song song build/test khác — N69); xác nhận `docs/ops/UI-52-deploy.md` có đường lùi; thêm **một dòng** `07` §13; G6 xanh ⇒ commit + push nhánh WP rồi **fast-forward** `git push origin feat/ui-wp52-ci-linux:tich-hop/ui`; bị từ chối ⇒ **không** force/merge, `PH dodang`.
- Dùng lại môi trường container/DB đã giữ; **không** chạy `-Phase sinh` (sẽ `--update` toàn bộ 92 + 386). Không làm lại 236 PNG, `D-408`, `D-409`, testplan/a11y/review.
- Sau `U52-4` là **việc người**: `U52-n1` áp bản vá CI step `11b`, `U52-n2` ký GĐ3 + mở một PR gộp `tich-hop/ui` → `main` (`D-407`).

```text
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `58ebc92`. Commit đóng phiên N185 (testplan + a11y + review + handover + state + dòng `07` §13) nằm **trên** `58ebc92` — SHA thực: `git log -1`.
- **Đã push** `origin` (SHA thực: `git log -1`). **Chưa** đưa vào `tich-hop/ui` (chỉ FF ở `U52-4`/`dong-wp` khi G6 xanh). **Chưa** có PR (PR gộp mở ở `U52-n2` theo `D-407`).

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| `qa` | 1 | 0 | viết testplan; 0 tệp ngoài `docs/tests`; checker DAT |
| `a11y` | 1 | 0 | `docs/reviews/UI-52-a11y.md`; PASS P1=0; không chạy Playwright nặng |
| `rev` | 1 | 0 | `docs/reviews/UI-52-review.md`; PASS P1=0; không sửa code |
| **ORCH** | — | **0** | 0 tệp ngoài vùng; container/DB, negative control, cổng, commit |
| Hook | — | 0 chặn | 3 cảnh báo "thiếu khối JSON cuối" (a11y/qa/rev) do bộ đọc transcript, dù hand-back có JSON; `ngoaiVung` = 0 cho cả 3 |

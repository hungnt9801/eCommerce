# Handover N199 — WP-52 / hàng `U52-b8` (chuỗi `ui-2`) — XONG: NGUYÊN NHÂN THẬT 403 `Inventory:0003` + LƯU PHIẾU KHÔNG ĐIỀU HƯỚNG (`D-423`)

> Phiên `N199` · chuỗi `ui-2` · WP-52 · hàng `U52-b8` (`loai=ui`, `buoc=U2 dựng`) · nhánh
> `feat/ui-wp52-ci-linux` · đỉnh trước phiên `6c3b255` · ngày 06/12/2026.
> Kết quả: **`D-423`** — nguyên nhân thật là lỗi reconciler của React canary **nhúng trong Next `15.5.28`**
> (`facebook/react#35821`, sửa ở `#36134`; Next 15.5.x không có bản sửa): `POST` lưu phiếu trả **201** có `id`,
> `router.push` phát RSC **200** nhưng transition **không commit** ⇒ URL đứng ở `/bill/new`; retry sau đó báo
> sai `403 eCommerce:Inventory:0003` vì `taoKho` không idempotent. Vá: helper `dieuHuongSauKhiTao` (SPA + hard-nav
> sau 3 000 ms nếu pathname chưa đổi) cho **3 form tạo mới** + `taoKho` idempotent **chỉ** đúng 403 + mã 0003.
> **E2E 8/8 HAI LƯỢT LIỀN** trong container Linux (`u52-sinh-anh`, DB + Redis sạch mỗi lượt) · **+13 ca** (162→175) ·
> 2 negative control đỏ→xanh · rev **PASS P1=0** · **0** `.cs` · **0** migration · **0** `ci.yml` · **0** gói.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline host | build **0 error / 9 warning** (141,8 s) · unit **2691/2691** (20 s) · link **PASS** (542 tệp · 1 574 link · 3 428 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi** · `test-cong-kiem.ps1 -ChiKiemMoc` **69/70** (Y1 đỏ do 2 launcher gitignored — nợ có sẵn `D-339`) | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `tools/kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` · `tools/test-cong-kiem.ps1 -ChiKiemMoc` |
| Chẩn đoán CI (ORCH) | Tải artifact run `47594970393` (`artifacts/ci/47594970393/`, gitignored); trace `03-nhap-kho` attempt 1: `POST /api/proxy/v1/stock/bills` → **201** body có `id`; client `router.push('/230222/inventory/bill/<id>')`; RSC tới đúng URL → **200** (header 7,7 ms, chunk `[id]/page-*.js` 200) nhưng URL **không đổi 15 s**; trang vẫn `/bill/new`. Retry #1: `SETUP POST /api/app/warehouse → 403 eCommerce:Inventory:0003` (kho đã tạo ở attempt 1) ⇒ ③④⑤⑦⑧ đỏ = **5 failed / 3 passed**. Cùng chữ ký run `47546869970` attempt 1. | `/tmp/e2e-run-47594970393.log`; `artifacts/ci/47594970393/tools/_tam-kiem/e2e-playwright-run.log`; trace `.../03-nhap-kho-.../trace.zip` |
| Nguyên nhân gốc | Next `15.5.28` nhúng React **`19.2.0-canary-0bdb9206-20250818`** trong bundle client (`.next/static/chunks/framework-896374dc0bcfa0ff.js`); app có **14** `loading.tsx` (boundary `<Suspense>`) ⇒ khớp lỗi reconciler “transition suspend trên Flight/RSC wakeable resolve đồng bộ ⇒ mất ping, payload về mà không commit”. Lỗi tầng framework; `D-423` chọn workaround sản phẩm, **không** nâng Next trong WP. | `grep` bundle; `find apps/admin-web/app -name loading.tsx` = 14; `facebook/react#35821` / `#36134`; `vercel/next.js#86151` |
| `decider` | **`D-423`** TẠM CHỐT (DEC, M2): phương án **A** — helper `dieuHuongSauKhiTao` + `taoKho` idempotent; áp **3 form**; `fe` thay `be` cho `apps/admin-web/**`; `check-agent-artifact -Kind decision -Id D-423` **DAT** | `docs/nhanh/decisions.md`; `docs/agents/hang-doi-xem-lai.md` |
| `fe` — mã sản phẩm | Thêm `apps/admin-web/lib/navigation.ts`; thay `router.push` tại `BillForm.tsx` (261), `PromotionForm.tsx` (101), `TemplateForm.tsx` (81). `pnpm lint` **0 error/1 warning có sẵn** · `pnpm typecheck` **0** · `pnpm test` **175/175 (12 tệp)** · `pnpm gen:api` **0 diff** (82/82 path). `pnpm build` trên **Windows** exit 1 **chỉ** ở copy `.next/standalone` **EPERM symlink** (nợ môi trường `D-335`/`D-361` ①(5); compile + prerender xanh, `BUILD_ID` mới `cIMctWITDyJ2LwK9aH6NF`) — Linux/CI là môi trường thẩm quyền. | `apps/admin-web/{lint,typecheck,test,build}`; `pnpm gen:api` |
| `qa` — harness + test | `taoKho` chỉ coi **đúng** `403` + `error.code === "eCommerce:Inventory:0003"` là “đã tạo”: `GET /api/app/warehouse`, khớp `code` **chính xác**, trả kho; lỗi khác/403 khác/không thấy ⇒ ném lại. Thêm `apps/admin-web/test/navigation.test.ts` (4 ca) + `test/tao-kho-idempotent.test.ts` (9 ca). `pnpm test` **175/175 (12 tệp)** (baseline 162/10 ⇒ **+13**, không giảm) · `typecheck` 0 · `lint` 0 (1 warning có sẵn) · testplan checker **DAT** (15/15 BR và 12/12 `BUNDLE-BR`) | `apps/admin-web/e2e/support/api.ts`; `apps/admin-web/test/*`; `docs/tests/UI-52-testplan.md` §9 |
| Negative control | **`NC-UI52-B8-1`** (`navigation.ts:57`, `if (true)`) và **`NC-UI52-B8-2`** (`api.ts:125`, bỏ kiểm mã 0003): mỗi ca **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**, `negative-control.ps1` **DAT**; mutation residue = 0; bằng chứng trong bảng `## Negative control` của testplan. | `tools/agents/negative-control.ps1`; `artifacts/negative-control/20261206-*` |
| `ops` — DoD E2E Linux | Container `u52-sinh-anh` tạo lại từ đầu; `-Phase prepare` **exit 0** (33 m 43 s, 144 bảng); **lượt #1 8 passed (3,4 m)** · **lượt #2 8 passed (1,3 m)** trên DB `ecommerce_u52` + Redis sạch mỗi lượt; **0** `Inventory:0003`; **không** ca nào retry/flaky. `docs/ops/UI-52-deploy.md` §16 (môi trường, số đo, nguyên nhân, đường lùi). | `docker exec u52-sinh-anh bash -lc 'cd /work && CI=true pnpm --filter @ecommerce/admin-web e2e'`; log `artifacts/agents/n199-e2e-r1.log` · `r2.log` |
| `rev` | **VERDICT: PASS · P1=0 · P2=0 · P3=6**; `check-agent-artifact -Kind review` **DAT**. P3: timer không clear (người dùng quay lại đúng pathname nguồn trong 3 s), nhánh `taoKho` idempotent không kích hoạt trên DB mới (có unit test), `timKhoTheoMa` chưa `trim`, hàng registry còn ghi `be`, `finally setDangGui(false)` có sẵn, `BillActions` còn `router.push` ngoài phạm vi — đều không chặn merge. | `docs/reviews/UI-52-review.md` §U52-b8 |
| Cổng nhẹ host | `kiem-tat-ca.ps1` bước **1–14 XANH**: build 0 lỗi/9 warning (386,7 s) · unit **2691** (44,8 s) · integration **171/171** (63,5 s) · mermaid **214/0** · cổng tài liệu WP-52 XANH · FE typecheck/lint/contrast/storybook/i18n **1661=1661** · bundle **bỏ qua trên Windows** (`D-335`/`D-361` ①(5), CI Linux đo) · gen:api **0 diff** · DB **25/25**. Bước **15: 75/76** — đỏ duy nhất **Y1** (2 launcher gitignored trên máy dev, `D-339`), **không** do phiên này; gate exit 1 vì Y1, không phải hồi quy. | `pwsh -File tools/kiem-tat-ca.ps1` (log `artifacts/agents/n199-gate.log`) |
| Kiểm tài liệu + artifact | link **PASS** (542 tệp · 1 574 link · 3 432 backtick) · mermaid **214/0** · testplan **DAT** (15 BR + 12 BUNDLE-BR) · decision `D-423` **DAT** · review **DAT** | các checker |
| Phạm vi git | **4 tệp mã/test** + 3 testplan/docs + decisions/registry; **0** `.cs` · **0** migration · **0** `ci.yml` · **0** gói/lock · **0** `schema.d.ts` · **0** PNG | `git diff --stat 6c3b255..HEAD` |

## 2. Chưa xong / cắt giữa

- **`U52-b8` đã hết việc agent.** Hàng kế là **`U52-n2`** (hàng **người**): fast-forward `tich-hop/ui` ⇒ CI PR #25 chạy lại; ký biên bản GĐ3; merge `main` chỉ khi `cong-15-buoc`, `docker-build`, `openapi-drift`, `e2e-playwright` đều xanh (`D-422` ④). Bộ chạy tự động **dừng** trước hàng `nguoi`.
- **Nợ P3 không chặn (chủ `fe`/`qa`, `reviewBefore = lần sửa kế tiếp`):**
  1. `lib/navigation.ts:54-60` — timer không lưu id/không `clearTimeout`; nếu người dùng quay lại **đúng** pathname nguồn trong 3 s thì hard-nav vẫn xảy ra.
  2. `e2e/support/api.ts` — nhánh idempotent của `taoKho` không được kích hoạt trong 2 lượt E2E DB mới (đã có 9 unit test); `timKhoTheoMa` chưa `trim` (caller hiện không có khoảng trắng).
  3. `BillForm`/`PromotionForm`/`TemplateForm` vẫn `finally setDangGui(false)` ngay sau helper (hành vi có sẵn; helper bù).
  4. `BillActions.tsx:75` còn `router.push` sau huỷ phiếu — cùng lớp rủi ro reconciler, **ngoài** `D-423`; theo dõi WP sau.
- **Nợ kỹ thuật đã biết:** khi nâng Next ≥ 16.3.x (có React đã sửa) ⇒ **gỡ** helper hard-nav, việc xếp WP là của người (`D-423` ⑤). Không nâng Next trong WP này.
- **Lỗi môi trường `ChuanBi`:** container tạo lại **không có `/work`**; `tools/sinh-anh-linux.ps1` `mkdir /work/.logs` **sau** `tar -xf` ⇒ `tar: /work: Cannot open` (exit 2). `ops` xử lý tại chỗ (mkdir → tar → run.sh) và ghi ở deploy §16.1; **không sửa** `tools/*.ps1` trong phiên (sửa script = việc riêng có ca `test-cong-kiem`).
- **Y1 local** — 2 launcher gitignored (`ecommerce-run-chung.ps1`, `ecommerce-start.ps1`) dùng API chỉ-Windows (`D-339`); gate bước 15 vì thế **75/76** ⇒ exit 1. Trên CI Linux (cây sạch) không thấy hai tệp này.

## 3. Migration đã áp

**Không có.** 0 migration, 0 `.cs`, 0 đổi schema; không chạm DB dev/production. DB `ecommerce_u52` chỉ là fixture của container (drop được).

## 4. Quyết định mới

- **`D-423`** (TẠM CHỐT DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, 06/12/2026, N199): nguyên nhân + chọn **helper điều hướng có lưới an toàn** (`router.push` + `window.location.assign` sau **3 000 ms** nếu pathname chưa đổi) cho **3 form** + **`taoKho` idempotent** chỉ đúng 403 `eCommerce:Inventory:0003`; `fe` thay `be` cho `apps/admin-web/**`; không nâng Next, không bỏ `loading.tsx`, không tăng retry/nới ngưỡng; `reviewBefore = merge main · release · U52-n1`.
- **0 `D-xx` người chốt** trong phiên. Các chốt kỹ thuật nằm trong khuôn `D-423` (không cần dòng quyết định mới): timeout 3 000 ms < `expect.timeout` 15 000; hard-nav **chỉ** khi pathname còn bằng nguồn; `taoKho` chỉ nuốt đúng cặp 403+0003 và phải thấy kho khớp `code`.
- Hàng đợi xem lại: `docs/agents/hang-doi-xem-lai.md` có dòng `D-423`.

## 5. Nợ / rủi ro

1. **P3 #1** — timer không clear (hẹp); chủ `fe`; `reviewBefore` lần sửa helper kế tiếp.
2. **P3 #2** — `timKhoTheoMa` chưa `trim`; chủ `qa`; sửa khi có caller mới.
3. **P3 #4** — `BillActions` còn `router.push` sau huỷ phiếu; chủ `fe`; WP sau (cùng lớp reconciler).
4. **Nợ Next/React** — workaround còn sống tới khi nâng Next ≥ 16.3.x; chủ người (xếp WP); `reviewBefore = release`.
5. **`ChuanBi` thiếu `/work`** — chủ `ops`; sửa script + ca `test-cong-kiem` khi có WP hạ tầng.
6. **Y1 local 75/76** — 2 launcher gitignored (`D-339`); không phải sản phẩm, không mới.
7. **CI thẩm quyền chưa chạy lại** trên HEAD mới: sau khi người FF `tich-hop/ui`, PR #25 phải xanh `e2e-playwright` ít nhất một lượt (bằng chứng flake đã đóng bằng 2 lượt Linux, nhưng chỉ CI Linux là thẩm quyền).

**Chờ người:** bảng ở câu trả lời cuối — FF `tich-hop/ui`, ký GĐ3, merge `main`; quyết định mở WP nâng Next (gỡ helper).

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U52-b8` → mở `U52-n2` (hàng người — bộ chạy tự động dừng trước hàng này).**

- `PH next` của chuỗi `ui-2` trả **`U52-n2`** (`nguoi`). Việc người: FF `tich-hop/ui` lên đúng HEAD, chạy lại CI PR #25, ký biên bản GĐ3, merge `main` khi 4 required check xanh (`D-422` ④).
- Giữ nguyên cấm: không nới `16,7`/`25` ms, `204 800` B, `0.001`; không `--update`; không sửa `ci.yml`/`cong-tai-lieu.yml`/branch protection; không merge `main` từ agent.
- Nếu mở phiên agent kế (WP hạ tầng/Next): đọc `D-423` ⑤ và mục §2/§5 ở trên trước.

```text
Trạng thái phiên: XONG U52-b8 → mở U52-n2 (hàng người).
/chay-phien-code chuoi=ui-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/ui-wp52-ci-linux`; đỉnh trước phiên `6c3b255`.
- Commit mã phiên: **`8427685`** (`fix(admin-web): N199 - WP-52 U52-b8 hard-nav fallback after create and idempotent taoKho`) · **`b3173b7`** (`test(ui): N199 - WP-52 U52-b8 negative controls red->green evidence`) · **`1044c8d`** (`docs(ops): N199 - WP-52 U52-b8 two clean E2E rounds in Linux container`) · **`92b946c`** (`docs(reviews): N199 - WP-52 U52-b8 review PASS P1=0`) + commit docs/handover/registry ngay sau (xem `git log -1`).
- Đã push `origin/feat/ui-wp52-ci-linux` tới `b3173b7`; commit docs cuối phiên push ngay sau handover. **Chưa** fast-forward `tich-hop/ui`: `U52-b8` là hàng `ui`, không phải `dong-wp`; theo `D-422` ④, **người** FF sau khi hàng này xong rồi CI PR #25 chạy lại.
- **Không** mở/merge PR trong phiên; PR xếp chồng mở một lần cuối chuỗi (`U52-n2`, người).
- **Đường lùi:** `git revert 8427685 b3173b7` (hoặc `git checkout 6c3b255 -- apps/admin-web/lib/navigation.ts apps/admin-web/components/inventory/BillForm.tsx apps/admin-web/components/promotion/PromotionForm.tsx apps/admin-web/components/notification/TemplateForm.tsx apps/admin-web/e2e/support/api.ts apps/admin-web/test/`); gỡ helper khỏi 3 form vẫn giữ `taoKho` idempotent. **0** DB · **0** migration · **0** gói · **0** `ci.yml`. Container/image: `tools/sinh-anh-linux.ps1 -CheDo Don` + `docker rmi ecommerce-sinh-anh-linux:u52`; DB `ecommerce_u52` chỉ fixture ⇒ drop được.

**Hàng rào agent**

| Vai | Lượt | Chặn | Ghi chú |
|---|---:|---:|---|
| **ORCH** | — | **0** | baseline, tải/chẩn đoán artifact CI, chạy 2 NC, gate nhẹ, checkers, commit/push, handover/registry, `07` §13 |
| `decider` | 1 | 0 | **`D-423`** (phương án A, 3 form, `taoKho` idempotent, `fe` thay `be`); 1 cảnh báo hook “thiếu khối JSON cuối” (handback có JSON) |
| `fe` | 2 | 0 | viết `lib/navigation.ts` + 3 form; chạm trần 60 lượt, lượt 2 chạy nốt cổng và báo cáo; `pnpm build` Windows EPERM là nợ môi trường |
| `qa` | 3 | 0 | `taoKho` idempotent + 13 ca test + testplan §9 + đổi nhãn NC `B8-1/2`; 2 cảnh báo hook “thiếu khối JSON cuối” (nhưng handback có JSON) |
| `ops` | 2 | 0 | tạo lại container, `prepare` 33 m 43 s, 2 lượt E2E 8/8, deploy §16; chạm trần 30 lượt, lượt 2 chạy nốt; 1 cảnh báo hook “thiếu khối JSON cuối” |
| `rev` | 2 | 0 | review P1=0 P2=0 P3=6; chạm trần 30 lượt, lượt 2 ghi file + báo cáo JSON |
| `be` | 0 | 0 | **không gọi** — `D-423` chuyển phần `apps/admin-web/**` cho `fe` (không đổi backend) |
| ngoài vùng | — | 0 | `git status` chỉ tệp thuộc vùng `fe`/`qa`/`ops`/`rev`/ORCH; **0** lần ghi ngoài vùng |

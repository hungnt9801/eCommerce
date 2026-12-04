# Review code `UI-52` — WP-52 · `U52-3` (U3 kiểm: hạ tầng CI Linux + sinh 236 ảnh chuẩn Linux, **0 dòng mã sản phẩm**)

- **Nhánh:** `feat/ui-wp52-ci-linux` · **base** `f486072` (`origin/tich-hop/ui`, đóng chuỗi `ui-1`/mở `ui-2`) · **head** `58ebc92` (N184)
- **Diff:** `git diff --stat f486072..HEAD` = **181 tệp, +1952 / −30 dòng văn bản** + **163 PNG nhị phân đổi** (73 byte-identical). Trong 181 tệp: **163 PNG** + **18 tệp văn bản/tool**. **Delta mã + tool = ~275 dòng** (`tools/sinh-anh-linux.ps1` 227 · `Dockerfile` 42 · `01-tinh.spec.ts` +6) ⇒ trong ngưỡng K-04 (~600 dòng); phần còn lại là đặc tả/ops/handover.
- **SRS (hợp đồng DUY NHẤT):** [`docs/ui/11-ci-linux.md`](../ui/11-ci-linux.md) §1.4 **BR-01…BR-15** · §1.3 (ngoài phạm vi) · §3.1–§3.3 · §5 · §6 · §7.3.
- **Triển khai/đường lùi:** [`docs/ops/UI-52-deploy.md`](../ops/UI-52-deploy.md) §0, §3, §5, §5.1, §6, §7.
- **Quyết định áp:** `D-405` ①(a) (container `v1.64.1-noble`, lần CI đầu `U52-n1` là phép thử chấp nhận) · `D-405` ② (`ci.yml` chỉ thêm step `11b`, story là cổng tay) · `D-406` ① (matrix theo nhánh, đúng trường `tong.tongDem`) · **`D-407` (thay `D-405` ③/`D-406`(2)(3): một PR gộp `tich-hop/ui` → `main`)** · `D-408` (mask `thead` ca `#5`, test-only) · `D-409` (style `<select>` ca `#13`, test-only) · `D-331` (một bộ ảnh, không hậu tố nền tảng) · `D-216`/`D-327` (chuỗi). 
- **Artifact cùng phiên:** testplan [`docs/tests/UI-52-testplan.md`](../tests/UI-52-testplan.md) (qa, `??`) · a11y [`docs/reviews/UI-52-a11y.md`](UI-52-a11y.md) (**PASS · P1=0**, `??`) · docreview `UI-52-docreview.md` (tracked).
- **Phạm vi tầng (K-06):** **hạ tầng CI + ảnh chuẩn** — **0** domain rule, **0** app-service, **0** endpoint/DTO, **0** `.cs`, **0** migration, **0** dòng mã sản phẩm. Tầng `200·401·403`, tiền/tồn (B), multi-tenant (C), idempotency **không áp dụng**; vẫn soi rủi ro môi trường/bảo mật/secret của container và script sinh ảnh.

## Cổng tự chạy trong vai (số thật — không tin lời vai khác)

| Lệnh / phép kiểm (rev tự chạy, lệnh nhẹ) | Kết quả |
|---|---|
| `git diff --stat f486072..HEAD -- packages apps/admin-web/app apps/admin-web/components apps/admin-web/lib src test shared` | **rỗng** — **0** dòng mã sản phẩm |
| `git diff --name-only … -- '*.cs'` · migration · `schema.d.ts` · `package.json` · `pnpm-lock.yaml` | **rỗng** (0 tệp) |
| **BR-04:** `git diff --stat f486072 -- …/playwright.visual.config.ts …/playwright.story.config.ts …/support/manhinh.ts` | **rỗng** — phép đo giữ nguyên (`1440×900`, `maxDiffPixelRatio 0.001`, `dsf 1`, `vi-VN`, `Asia/Ho_Chi_Minh`; đọc lại file xác nhận) |
| **BR-05:** `git diff --stat f486072 -- …/specs …/specs-story` | `01-tinh.spec.ts` **1 tệp +6 dòng = đúng 2 hunk** (`#5` `mask` `D-408`; `#13` `style` `D-409`); `grep '^+' \| grep -E 'test\.skip\|fixme\|\.only'` = **0**; `specs-story` rỗng |
| **BR-01/08:** `find …/__screenshots__ -name '*.png' \| wc -l` · `git ls-files \| grep -c '\.png$'` · `grep -c 'story-'` manifest | **236** · **236** · **207** (⇒ 29 non-story) |
| `git diff --name-status f486072..HEAD -- …/__screenshots__ \| cut -c1 \| sort \| uniq -c` | **163 `M`**, **0 `A`**, **0 `D`** (73 ảnh byte-identical — §7.3 cho phép) |
| `git status --porcelain -- …/__screenshots__/` (sau 2 lượt sạch) | **rỗng** |
| **BR-10:** `git diff --stat f486072..HEAD -- .github/workflows/ci.yml` | **rỗng** — bản vá `11b` **chưa áp**; là việc **người** ở `U52-n1` (đúng §1.3/§7) |
| `axe-summary.json` (`03:58Z`) | `tong.dem.critical=0` · serious 8 · `soRouteQuet=27` · `soRouteBoQua=0` · `boQua=[]` |
| `axe-matrix-summary.json` (`04:01Z`) | `tong.tongDem.critical=0` · serious 20 · `soLuot=108` · `soRouteBoQua=0` · `soLuotBoQua=0` |
| `N185-route-round1.exit` / `N185-story-round1.exit` | **0** / **0** (log: route `92 passed (6.6m)`, story `386 passed (13.6m)`) |
| Negative control `NC-UI52-1` — log thật `artifacts/negative-control/20261204-111747-{do,xanh}.log` | **đỏ**: `Expected an image 1440px by 900px, received 1440px by 901px` ⇒ `1 failed`, exit 1 → **xanh**: `1 passed (18.8s)` ⇒ exit 0 |
| E2E (dẫn artefact QA N185) | lượt 1 **7/8** (ca ⑥ flaky, seed trùng khoá `IX_OrdOrders_TenantId_Number` — log thật) · lượt 2 DB sạch mới **8/8 (53.4s)** exit 0 |
| `check-agent-artifact -Kind testplan -Srs docs/ui/11-ci-linux.md` · `-Kind review UI-52-a11y.md` (dẫn QA/a11y N185) | **DAT exit 0** · **DAT exit 0** |

> **Tuyên bố vai:** `rev` chỉ chạy lệnh nhẹ (git/grep/đọc artefact); **không** chạy lại Playwright/axe/dotnet. Số visual/axe/E2E dẫn artefact QA cùng phiên N185 + deploy doc §3/§5; riêng negative control tôi **đọc log đỏ/xanh thật** và xác nhận đúng cơ chế `900 → 901`.

## D1–D8 (`ui-pipeline` §2) — áp phần liên quan

| # | Kết quả | Bằng chứng |
|---|---|---|
| **D1** component dùng chung | **N/A** | WP-52 không đổi `packages/ui`/component; diff `apps/admin-web/{app,components,lib}` rỗng |
| **D2** chỉ token (0 hex/rgb) | **N/A** | 0 dòng CSS sản phẩm; `D-409` là `style` **test-only** (`200px!important` trong file spec), không vào sản phẩm |
| **D3** story/test/axe cho component đổi | **N/A** | Không đổi primitive/pattern ⇒ không cần story mới; axe chạy lại làm bằng chứng (BR-09) |
| **D4** i18n `vi`=`en` | **N/A** | 0 chuỗi hiển thị mới; matrix `en ≡ vi` (light/dark) |
| **D5** giữ `data-testid`/URL/query/thứ tự | **ĐẠT** | 0 đổi selector E2E/URL sản phẩm; chỉ 2 hook test-only `mask`/`style` trong `01-tinh.spec.ts` |
| **D6** 0 đổi nghiệp vụ/API/schema | **ĐẠT** | `schema.d.ts` 0 diff; 0 lời gọi API sản phẩm đổi |
| **D7** 0 gói mới | **ĐẠT** | `package.json` + `pnpm-lock.yaml` 0 diff |
| **D8** ngân sách bundle | **N/A (không đo)** | 0 dòng mã sản phẩm ⇒ delta bundle = 0; đo lại ở `U52-4` (`-DayDu`) nếu cần |

## Kiểm thật từng commit / hunk

| Commit | Nội dung | Kết luận |
|---|---|---|
| `9328fb2` | Sinh 236 PNG chuẩn Linux (**163/236 đổi byte, 73 trùng**) | **Hợp lệ.** 0 `A`/`D`, tập đổi ⊆ danh sách 236 (§7), không hậu tố nền tảng (`D-331`); đúng "một lượt `--update`" (BR-06) |
| `50499b0` | `D-408`: thêm **1 dòng** `mask: main table thead` ca `#5` + sinh lại **1** PNG `05-product-inventory.png` | **Hợp lệ, test-only.** Đúng recipe `D-338` (cùng #4/#6/#13/#19); không đổi ngưỡng/bỏ ca/`manhinh.ts`; điều kiện gỡ ghi ở deploy §6 |
| `588f847` | Tooling fix (`Invoke-Docker` advanced-function nuốt cờ ngắn `-d/-v/-f` ⇒ đổi cờ dài), D-408 doc, deploy doc | **Hợp lệ.** Sửa đúng nguyên nhân (PowerShell common-parameter binding); không nới phép đo |
| `58ebc92` | `D-409`: thêm **1 dòng** `style: main form select[name='warehouseId']{width:200px!important}` ca `#13` + sinh lại **1** PNG + 2 lượt sạch | **Hợp lệ, test-only (override có chủ).** `Ca.style` là cửa có sẵn (`D-386`), áp qua `page.addStyleTag` **trước** `chup`; gỡ khi CSS sản phẩm cố định bề rộng select (deploy §5.1) |
| `e8c9034` | `D-407`: thay `D-405` ③/`D-406`(2)(3) — **một PR gộp** `tich-hop/ui` → `main` sau ký GĐ3 | **Quyết định người.** Đúng thẩm quyền; nhưng **SRS BR-11/BR-12 chưa cập nhật** (xem F-2) |
| `20e7f62`+`d4b0bb4`+`fa816e3`+`aab2596` | U52-1 đặc tả + docreview + arch/01 cập nhật + tooling + fix dead link | **Hợp lệ.** `arch` cập nhật `01-kien-truc-ui.md` ở N180 (đúng "hàng ghi arch" của §1.3), 0 mã sản phẩm |

**Đọc `git diff` đủ (cái diff không nói):** không có hàm bị xoá, guard bị bỏ, migration đổi kiểu, test bị `skip`/`fixme`, hay `continue-on-error` mới. `ci.yml`, 2 config visual, `support/manhinh.ts`, `package.json`, `pnpm-lock.yaml`, `schema.d.ts`, `src/**`, `test/**` **0 diff**.

## Dò code bằng đồ thị

- **graph:** `mcp__codegraph__codegraph_explore "Ca style mask addStyleTag chup toHaveScreenshot 01-tinh.spec.ts manhinh.ts"` → `Ca.style?: string` là **trường tuỳ chọn test-only** (`01-tinh.spec.ts:15-24`), được áp bằng `page.addStyleTag({content})` **trước** `chup()` (dòng 305-309); `chup()` (`support/manhinh.ts:109`) gọi `expect(page).toHaveScreenshot(...)`. Blast radius: `chup` chỉ được 3 spec visual gọi (`01-tinh`, `02-dong`, `04-i18n`) ⇒ hai hunk `D-408`/`D-409` **không** chạm mã sản phẩm, chỉ đổi đầu vào phép đo ảnh.

## Rủi ro / bảo mật

| Hạng mục | Đánh giá |
|---|---|
| Mount `/var/run/docker.sock` vào container sinh ảnh | **Rủi ro cao về bản chất** (điều khiển Docker daemon ≈ quyền root trên host). Nhưng đây là **môi trường dev**, image dẫn xuất **không** nằm trong build path/deploy/docker-compose sản phẩm; chỉ chạy trên máy dev có Docker Linux engine. **Chấp nhận** kèm P3-1 (thêm cảnh báo + không chạy trên host chia sẻ). |
| DB/Redis | Dùng **DB sạch riêng** `ecommerce_u52` (fixture, không dữ liệu thật) + Redis DB riêng; không đụng DB dev/production. `DROP DATABASE` theo tham số là footgun ⇒ P3-3. |
| Secret | Mật khẩu `ecommerce_dev_only` **đã công khai sẵn** trong `docker-compose.yml:20` (dev-only) ⇒ **không** phát sinh lộ mới; `container.env` nằm trong `artifacts/` (gitignored). E2E log che `access_token`/`refresh_token`. |
| Gọi API production | **0** — Playwright chạy stack local; không thanh toán/HĐĐT/SMS/đối tác. |
| PII trong ảnh | Ảnh chụp dữ liệu **fixture** (`QA-<runId>`, `E2E-DH-…`) — không PII thật. |
| Supply chain Dockerfile | Tải Node/docker static từ internet **không kiểm checksum** ⇒ P3-4 (image dev-only). |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Cách sửa |
|---|---|---|---|---|
| F-1 | P2 | `docs/ui/11-ci-linux.md` BR-07 (`:89-94`), BR-08 (`:95-100`) · `docs/tests/UI-52-testplan.md` §1 BR-07/BR-08 | Hợp đồng ghi **“`git status` = đúng 236 dòng `M`”**, nhưng §7.3 (`:808-809`) cho phép **một số ảnh trùng byte**, và số đo trung thực là **163 `M` + 73 byte-identical** (deploy §3.6/§5). Tiêu chí như viết **không thể đạt** (73 ảnh trùng byte không hiện `M`); người kiểm theo BR-07 dễ kết luận đỏ oan. | `ba`/`ux` sửa BR-07/BR-08 thành “`M` **⊆** đúng 236 đường dẫn; 0 `A`/`D`; **163 `M` + 73 byte-identical**”; `qa` đồng bộ testplan. Không đổi kết luận ảnh đúng. |
| F-2 | P2 | `docs/ui/11-ci-linux.md` BR-11 (`:116-118`), BR-12 (`:119-125`) | SRS vẫn yêu cầu **13 PR xếp chồng + backport ảnh** và “**không** có PR gộp `tich-hop/ui` → `main`” — **mâu thuẫn trực tiếp** `D-407` (một PR gộp, merge commit). SRS là “hợp đồng DUY NHẤT” của testplan nhưng chưa ghi nhận việc `D-407` thay `D-405` ③/`D-406`(2)(3). | `ba`/`arch`/`ux` cập nhật BR-11/BR-12 nêu rõ `D-407` thay thế (một PR gộp; bỏ backport); giữ phần ký GĐ3 (BR-13) áp cho PR gộp. Không chặn U52-2/U52-3. |
| F-3 | P3 | `tools/sinh-anh-linux.ps1:168-172` · `tools/sinh-anh-linux/Dockerfile:1-4` | Mount docker socket cấp quyền tương đương root host nhưng chưa có **cảnh báo bảo mật tường minh** (chỉ ghi mục đích kỹ thuật). | `ops`: thêm comment cảnh báo “chỉ chạy trên máy dev tin cậy; KHÔNG chạy trên host chia sẻ/CI công khai”; có thể dùng socket proxy nếu cần. |
| F-4 | P3 | `tools/sinh-anh-linux.ps1:37,151-152` | `DROP DATABASE IF EXISTS $Database` chạy theo tham số, không kiểm tên là DB fixture; gõ nhầm `-Database ecommerce` có thể xoá DB dev. | `ops`: chặn nếu `$Database` không khớp tiền tố `ecommerce_u52` (hoặc thêm `-WhatIf`/xác nhận). |
| F-5 | P3 | `tools/sinh-anh-linux/Dockerfile:22-39` | Tải `.NET`/Node/docker static từ mạng, **không kiểm checksum** (image dev-only). | `ops`: thêm `sha256sum -c` cho Node/docker tarball (hoặc ghim digest). |
| F-6 | P3 | `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts:149-150` | `D-409` là **override test-only** che **nợ CSS sản phẩm** (`.ui-input{width:100%}` lấn `w-[200px]` của `<select>` trong flex). Nếu CSS đổi mà không gỡ `style`, ảnh `#13` có thể che lỗi bố cục thật. | `ds`/`fe`: sửa CSS cố định bề rộng `<select>` (hoặc `packages/ui`); khi xong **gỡ** dòng `style` + sinh lại đúng `13-pos-bill-list.png` (deploy §5.1). Điều kiện gỡ đã ghi — chấp nhận. |
| F-7 | P3 | `docs/reviews/UI-52-a11y.md` §1.1, §6 (ghi chú) | a11y viết “không có tệp marker `N185-route-round1.exit`”, nhưng marker **đã tồn tại** (nội dung `0`) tại thời điểm review ⇒ nhận định bằng chứng trong artifact a11y đã cũ (không phải lỗi WP-52). | `a11y`: cập nhật ghi chú (marker có, exit 0) khi mở lại artifact. Không chặn. |

## Điểm trung thực (bắt buộc nêu)

1. **Story là cổng tay có bằng chứng** (`D-405` ②): 207 ảnh / 386 ca **không** vào CI, không phải required check; bằng chứng là 2 lượt sạch N184 + 1 lượt N185 (`386 passed`). **Không** tuyên bố “toàn bộ 236 PNG được CI Linux kiểm”.
2. **Axe serious 20 (matrix) / 8 (route) là nợ kế thừa** (token `color-contrast`, `DataTable` `scrollable-region-focusable`) — `a11y` xếp **P2**, **P1=0**; không hạ ngưỡng, không dùng “CI xanh” thay kết luận a11y.
3. **Ca E2E ⑥ `06-doi-trang-thai-don` flaky có sẵn** (lượt 1 = 7/8, retry đỏ do seed trùng khoá); số đo cổng E2E dùng **lượt 2 = 8/8 trên DB sạch mới**. Không sửa test trong WP này (0 dòng mã/test sản phẩm).
4. **`D-409` là override test-only** che nợ CSS bề rộng `<select>`; có chủ (`ds`/`fe`) và **điều kiện gỡ** ở deploy §5.1. Tương tự `D-408` gỡ mask `thead` khi DB tất định (`U42-4`/`U51-n`).
5. **CI Linux lần đầu ở `U52-n1` là phép thử chấp nhận** (`D-405` ①): nếu đỏ do font/rasterization ⇒ chuyển phương án (b) **đúng một lần**, không `continue-on-error`, không nới `maxDiffPixelRatio`.
6. **`D-407` thay kế hoạch PR xếp chồng của `D-405` ③** — SRS chưa cập nhật (F-2). Merge `main` vẫn là **việc người**, sau ký GĐ3; agent không merge.
7. **BR-15** thiếu “log tái sinh cục bộ từng nhánh” — **N/A** do `D-407` bỏ backport; các hạng mục còn lại (manifest 236, phiên bản, digest/`fc-match`, 2 log sạch, log sinh) đều có (testplan 🟡, ghi trung thực).

## Kết luận

- **P1 = 0.** Không có lỗi tiền/tồn kho/quyền/bảo mật/idempotency/migration; **0** `.cs`, **0** migration; `schema.d.ts` + `package.json` + `pnpm-lock.yaml` 0 diff; **0 dòng mã sản phẩm**.
- **BR-01…BR-09, BR-14, BR-15 (phần áp dụng) đạt bằng số đo thật:** 236 PNG (29+207), 163 `M`/0 `A`/0 `D`, config/phép đo 0 diff, 92/386 ca không đổi, 2 hunk test-only, axe `critical=0`/`soRouteBoQua=0`, negative control **đỏ→xanh** thật. **BR-10…BR-13 là việc người `U52-n1`/`U52-n2`** (chưa áp — đúng phạm vi).
- **2 P2 (F-1, F-2) là lệch tài liệu/hợp đồng**, không chạm tiền/tồn/quyền/idempotency và **không** làm ảnh/mã sai ⇒ không chặn merge; cần `ba`/`ux`/`arch` sửa SRS/testplan trước `U52-n2`. **5 P3** là hardening/ghi chú có chủ.
- Bộ ảnh Linux, tooling sinh ảnh và 2 hunk test-only đúng `D-405`①/`D-408`/`D-409`; đường lùi đo được (deploy §6).

VERDICT: PASS

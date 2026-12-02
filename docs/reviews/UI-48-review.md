# Review code `UI-48` — WP-48 (chuyển đợt 1: Thông báo · Khuyến mại · Khách hàng · Nhân viên), phiên N164, hàng `U48-4`

- **Nhánh:** `feat/ui-wp48-chuyen-dot-1` · base `origin/tich-hop/ui` · HEAD `c44bb4f` + cây làm việc chưa commit của `U48-4`.
- **Phạm vi:** toàn bộ WP-48 (`git diff origin/tich-hop/ui...HEAD`) + delta `U48-4` (working tree, **test-only**):
  `apps/admin-web/test/ui48-customer-staff.test.ts` (23 ca) · `e2e/visual/specs/01-tinh.spec.ts` (mask #9/#28) ·
  `02-dong.spec.ts` (mask `.nh-card`→`.ui-card`, assertion #26) · `support/fixtures.ts` (`QA-`→`0A-`) · **12 PNG**
  (11 §7.1 + `09-inventory-bill-new`) · `docs/tests/UI-48-testplan.md` · `docs/reviews/UI-48-a11y.md` · `docs/ui/08` (§7.4).
- **SRS:** `docs/ui/08-chuyen-dot-1.md` — §1.2, §1.4 **BR-01…BR-29**, §3.10–§3.15, §4, §5.1.1, §6, §7. DOCREV
  `docs/reviews/UI-48-docreview.md` = `DOC-CHANGES` vòng 2 (P1=0), `ux` đã vá trong cùng PR (SRS giờ 1163 dòng).
- **Quyết định áp:** `D-327`, `D-329`, `D-334`, `D-335`, `D-347`, `D-359`, `D-361`, `D-366`, `D-371`, `D-372` (TẠM CHỐT),
  `D-373`/`D-374`/`D-375` (mask ảnh).
- **Diff (đo):** **56 tệp / +7.204 / −2.811** (`git diff --stat origin/tich-hop/ui...HEAD`); riêng mã `app`+`components`+`lib`:
  **43 tệp / +4.121 / −2.789**. Không có migration. Lớn hơn K-04 (~600) nhưng đúng một hàng `WP-48` của chuỗi `ui-1`
  (11 màn + 5 component + 8 wrapper + 3 `loading.tsx` + messages) — ghi ở R-1, không phải lỗi sản phẩm.
- **Tầng:** UI thuần trình bày — **0** domain rule / app service / endpoint / DTO / migration. Tầng Domain/Application/API
  200·401·403 **không áp dụng** (K-06).
- **Xác nhận U48-4 test-only:** `git status --porcelain | grep -vE 'docs/|__screenshots__|e2e/|/test/|agents/state'` → **rỗng**
  (0 thay đổi mã sản phẩm trong phiên này).

## Đã kiểm (D1–D8 — bằng chứng máy)

| Luật | Kết quả | Bằng chứng (lệnh · số) |
|---|---|---|
| **D1** component dùng chung ở `packages/ui` | **ĐẠT** | 11 route + 5 component import pattern/primitive từ `@ecommerce/ui`; `grep -nE 'radix-ui\|cmdk\|sonner'` trên 16 tệp phạm vi → **0**. Đúng **8 wrapper `"use client"`** + **3 `loading.tsx`**; `git diff --diff-filter=A --name-only origin/tich-hop/ui...HEAD -- apps/admin-web` = đúng 11 tệp trong danh sách §1.2 (không có tệp mới ngoài). |
| **D2** token màu/cỡ/khoảng/bo góc | **ĐẠT** | `grep -nE '#[0-9a-fA-F]{3,8}\|rgba?\('` trên **16 tệp** → **0**; ca `BR-23` (bỏ comment) cũng 0; `git diff … -- packages/ui` = **0**. |
| **D3** test + axe + i18n | **ĐẠT** (còn nợ a11y có chủ) | `pnpm --dir apps/admin-web test` → **exit 0 · 86/86 (8 tệp)**; ca `BR-18/20` render thật **4/4** checkbox có `aria-label` không rỗng. Axe 3 route trọng tâm `16/17/18` = **0/0/0/0**, `label` = **0**. Còn `color-contrast` (R-3) + `heading-order` (R-4). |
| **D4** chuỗi qua `next-intl`, parity vi/en | **ĐẠT** (script chưa chạy — xem dưới) | Đúng **6 namespace** (`common, shell, menu, auth, dashboard, format`); đếm dòng lá `grep -c '^\s*"[^"]*": '` → **vi 1245 = en 1245**. `pnpm --filter … run check:i18n` **bị guard chặn** (verb script ngoài allowlist của vai `rev`); QA báo `exit 0 · vi 1110 = en 1110`. Không thêm namespace. |
| **D5** giữ URL/tham số/endpoint; E2E | **ĐẠT** | `git diff --diff-filter=DR --name-only … app` = **0**, `… components` = **0** (không xoá/đổi tên màn). So cặp dòng `-`/`+` có `apiGet/apiPost/fetch(/href/pageSize/skipCount/maxResultCount`: chỉ đổi **fallback** `apiGetSafe(... , [])` → `null` đúng ngoại lệ hẹp `D-372` (5 nguồn bắt buộc ở `settings/staff`; `customer/list` `null`); endpoint/tham số giữ nguyên. E2E 8/8 theo QA (rev không chạy lại — xem «Chưa chạy được»). |
| **D6** 0 đổi API; `schema.d.ts` 0 diff | **ĐẠT** | `git diff --exit-code packages/api-client/schema.d.ts` → **exit 0** (0 diff). `settings/staff` vẫn **6** lời gọi `apiGetSafe`, đúng endpoint; payload `POST /care`, `PUT /segment`, `PUT /settings/permissions` giữ. |
| **D7** 0 gói mới | **ĐẠT** | `git diff --stat origin/tich-hop/ui...HEAD -- packages/ui pnpm-lock.yaml apps/admin-web/package.json` → **rỗng**; test `BR-02` xác nhận `package.json` 0 `react-hook-form`/`jsdom`/`@testing-library`. |
| **D8** ngân sách bundle | **ĐẠT (env-skip)** | `pnpm --dir apps/admin-web build` dừng ở **EPERM `.next/standalone`** (`D-335`, Windows); QA ghi `BUILD_ID` mới chứng minh compile xong. **Không** tuyên bố build/bundle xanh; CI Linux đo fail-closed (`D-361` ⑤). |

## Rò rỉ token/secret phía client (`nextjs-admin-rules` A1–A2)

| Kiểm | Kết quả |
|---|---|
| Token lưu server-side, không `localStorage`/`sessionStorage` | **ĐẠT** — `grep localStorage\|sessionStorage` trên 16 tệp phạm vi → **0**; `apiGetSafe`/`apiGet` chỉ dùng trong server component (`settings/staff`, `customer/list`, `customer/[id]`, `templates/[id]`). Wrapper `"use client"` chỉ nối props + `fetch("/api/proxy/…")` qua BFF. |
| Không secret tiền tố `NEXT_PUBLIC_` | **ĐẠT** — chỉ `NEXT_PUBLIC_APP_NAME` (`lib/public-config.ts`), đúng `D-12`; diff WP-48 không thêm biến. |
| Không log/PII/secret trong DTO | **ĐẠT** — `git diff -U0` không thêm `console.log/debug`; PII hàng đợi vẫn `recipientMasked` (`D-191`). |
| **Kết luận** | **tokenLeak = none.** |

## Kiểm tay phủ BR (D-334)

- `check-agent-artifact.ps1 -Kind testplan` **exit 1** vì checker không đọc heading `## §1.` của SRS `08` (đúng `D-334`).
- Testplan phủ tay **29/29** (`docs/tests/UI-48-testplan.md` §1); 21 BR ✅ đo trực tiếp, 8 BR 🟡 nợ có chủ (không giả xanh).
  Đây là **nợ checker**, không phải lỗi của WP-48 — ghi R-7.

## Test thật đã chạy (N164)

| Lệnh | Kết quả |
|---|---|
| `pnpm --dir apps/admin-web test` | **exit 0 · 86/86 passed (8 tệp)**, gồm `ui48-customer-staff.test.ts` 23 ca |
| `pnpm --dir apps/admin-web typecheck` | **exit 0** |
| i18n parity (thay `check:i18n`) | `grep -c` dòng lá → **vi 1245 = en 1245**; 6 namespace đúng. `check:i18n` chưa chạy được (guard). |
| `git diff --exit-code packages/api-client/schema.d.ts` | **exit 0 · 0 diff** |
| `git status --porcelain __screenshots__` | **12 PNG**: 11 §7.1 (`16,17,18,21,22,23,24,25,26,27,28`) + `09-inventory-bill-new` (`D-374`) |
| `git diff --diff-filter=DR … app` / `… components` | **0 / 0** |
| `git diff --stat -- packages/ui pnpm-lock.yaml apps/admin-web/package.json` | **rỗng** |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| R-1 | P3 | toàn WP-48 | Diff **56 tệp / +7.204 / −2.811** (mã 43 tệp / +4.121 / −2.789) > K-04 (~600). Một hàng `WP-48` của chuỗi `ui-1`; không có tệp ngoài phạm vi WP, 0 migration. | `git diff --stat origin/tich-hop/ui...HEAD` | Khi mở PR xếp chồng cuối chuỗi: cân nhắc tách theo `U48-2` (Thông báo+KM) / `U48-3` (KH+NV) / `U48-4` (test+ảnh). Không phải lỗi code. |
| R-2 | P2 | `apps/admin-web/app/[business]/notifications/templates/[id]/page.tsx:110-118` (`taiMot`) · BE `GET /templates?page=1&pageSize=200` sort `Code` ordinal | Trang chi tiết mẫu **chỉ tìm trong 200 bản ghi đầu**: tải 1 trang `pageSize=200` rồi `find(id)`. DB dev >200 mẫu (207 theo testplan §4; coordinator ghi 209) ⇒ mẫu ngoài 200 bản ghi đầu mở URL chi tiết sẽ render `EmptyState` "Không tìm thấy mẫu" **dù mẫu tồn tại**. **Nợ có sẵn**: `git show origin/tich-hop/ui:…/[id]/page.tsx` có **cùng** `taiMot`/`PAGE_SIZE=200`; không do WP-48 gây ra. Fixture `0A-` (`D-374`) chỉ né ngưỡng, **không phải fix gốc**. | `git show origin/tich-hop/ui:…` (đối chiếu) + testplan §4/§5 | `be`/`NOT-001` (WP sau): thêm `GET /templates/{id}` hoặc lọc server theo `id`; `qa` ghi rõ fixture chỉ là workaround. Không chặn merge WP-48 (0 hồi quy). |
| R-3 | P2 | `21-promotion` (49 node) · `24-templates` (199 node) — `TemplateTable.tsx:107-112`, `PromotionListTable.tsx:119-123` | `color-contrast` serious: chữ ô mã dùng `--primary` trên trắng ≈ **3.69:1** (< 4.5). **Nợ token có sẵn** `UI-41` F-03 / `UI-47` A-02 — mã y hệt trước `WP-48`; số node tăng theo số dòng DB, không phải phần tử mới. | `UI-48-a11y.md` A-02 + `axe-summary.json` | `ds`/`ux`: ô mã dùng `--link-text`/`--text-muted-strong` hoặc đậm token `--primary`; **không** nới ngưỡng. |
| R-4 | P2 | `TemplateVersionEditor.tsx:209,280,350` (`26-template-detail`) · `23-promotion-detail` (chưa rõ node) | `heading-order` moderate: `PageHeader` `<h1>` → `<h3>` (nhảy bậc) trên màn đã chuyển ⇒ **hồi quy do WP-48** (bản `origin/tich-hop/ui` không có thẻ heading). `23` chưa xác định phần tử do `axe-summary.json` không lưu `nodeTargets`. | `UI-48-a11y.md` A-03 | `fe`: đổi `h3`→`h2` (hoặc thêm `h2` mục); `qa` lưu `nodeTargets` để triage `23`. |
| R-5 | P3 | `apps/admin-web/e2e/visual/specs/05-hep.spec.ts:24-29` | Bằng chứng BR-26 **chưa phủ phạm vi**: `hep-summary.json` 12/12 chỉ đo **4 route `WP-47`** (dashboard, inventory/bill, product/inventory, report/inventory); **0 route trong 11 route WP-48** được đo ⇒ chưa chứng minh 1024 không tràn cho phạm vi này. | `UI-48-a11y.md` §5 (A-06) | `qa`: thêm 11 route §1.2 vào `ROUTES` của `05-hep.spec.ts`. |
| R-6 | P3 | `.run/axe-summary.json` | Harness chỉ lưu số node, **không** lưu `nodeTargets` ⇒ `heading-order` ở `23-promotion-detail` phải suy đoán (R-4). | `UI-48-a11y.md` §5 (A-07) | `qa`: lưu `id` + `nodeTargets` như `patterns.spec.ts`. |
| R-7 | P3 | `docs/tests/UI-48-testplan.md` §1 (`D-334`) | `check-agent-artifact -Kind testplan` **exit 1** (`SRS khong co BR o §1`) vì checker không đọc heading `## §1.`; testplan vẫn phủ tay **29/29**. Không phải lỗi WP-48. | `D-334` + testplan §1/§5 | Người sửa regex `tools/agents/check-agent-artifact.ps1` (+1 ca `tools/test-cong-kiem.ps1`); ORCH kiểm tay. |
| R-8 | P3 | `CareForm.tsx:59-63,117-119` · `SegmentForm.tsx` · `ScopeSelect.tsx:55-57,138` | Lỗi mức trường hiện qua `<Alert role="alert">` nhưng **không** gắn `aria-describedby`/`aria-invalid` vào ô lỗi (FormField đã hỗ trợ `error`). Screen reader vẫn đọc `role=alert`; đây là best-practice. | `UI-48-a11y.md` A-04 (xếp P2) | `fe`: truyền `error` vào `FormField` để wire `aria-describedby` + `aria-invalid`. |

## Kết luận

- **P1 = 0** · P2 = 3 (R-2 hồi quy **có sẵn** chủ `be`/WP sau; R-3 nợ token chủ `ds`/`ux`; R-4 a11y hồi quy `fe`) · P3 = 5.
- Không thấy lỗi sẽ ra production **do WP-48 gây ra**: 0 đổi URL/tham số/endpoint/payload (ngoại lệ hẹp `D-372` đúng hợp
  đồng); `schema.d.ts` 0 diff; 0 gói mới; 0 đổi `packages/ui`; token không rò client; máy trạng thái/idempotency/PII/che
  dữ liệu giữ nguyên; `settings/staff` 6 `apiGetSafe` + sentinel `null` đúng `D-372` (test render chứng minh `null` ⇒
  `ErrorState`, rỗng ⇒ bảng).
- **U48-4 test-only:** 0 mã sản phẩm đổi; 12 PNG = 11 §7.1 + `09` (`D-374`/`D-375`); mask `#9` `getByLabel("Số phiếu")`,
  `#28` dòng cảnh báo 200, `#26` assertion mã; fixture `0A-` là né ngưỡng — **fix gốc là R-2**.
- **Nợ chuyển chủ:** R-2 → `be`/`NOT-001` (WP sau) · R-3 → `ds`/`ux` · R-4/R-8 → `fe` · R-5/R-6 → `qa` · R-7 → người sửa
  checker. `D-372` vẫn là **TẠM CHỐT chờ duyệt trước release** (testplan §5 #7) — không chặn merge.
- **Chưa chạy được trong vai `rev`** (guard `.claude/hooks/guard-shell.mjs`, shell `read+test`): `pnpm … check:i18n`
  (verb script), `pnpm … exec playwright` (E2E + visual + axe). Số E2E 8/8, visual 59/59 ×2, axe 27 route lấy từ
  testplan/a11y do QA sinh **cùng phiên**; không bịa số.

VERDICT: PASS

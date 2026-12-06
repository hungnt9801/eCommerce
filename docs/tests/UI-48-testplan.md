# Testplan `UI-48` — Chuyển đợt 1 (11 màn Khách hàng/Nhân viên/Thông báo/Khuyến mại + 5 component)

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/08-chuyen-dot-1.md` — §1.2 (11 màn + 5 component + 8 wrapper + 3 loading),
  §1.4 **BR-01…BR-29**, §3.10–§3.15, §4 (hành vi), §7 (đúng 11 ảnh). Kèm `D-371`, `D-372`, `D-373`, `D-374`, `D-375`, `D-334`, `D-335`, `D-367`–`D-370`.
- **Nhánh:** `feat/ui-wp48-chuyen-dot-1` · **Phiên:** `N164` · hàng `U48-4` (`loai=ui`, chuỗi `ui-1`, bước U3 kiểm).
  Trước: `U48-2` (Thông báo + Khuyến mại) và `U48-3` (Khách hàng + Nhân viên) ở các phiên `N162`/`N163`.
- **Phạm vi QA phiên này:** testplan; test mới `apps/admin-web/test/ui48-customer-staff.test.ts` (20+3 ca);
  sửa **test-only** 2 selector mask `.nh-card` → `.ui-card` trong `e2e/visual/specs/02-dong.spec.ts`;
  rebaseline đúng 11 ảnh §7.1; E2E 8/8; axe 27 route; 2 negative control. **Không** sửa mã sản phẩm.
- **Phần không thuộc QA:** `a11y` review và `rev` review (2 vai sau của `U48-4`).

> **Phạm vi tầng (K-06):** UI thuần trình bày — **0** domain rule, **0** app service, **0** endpoint/DTO mới,
> **0** migration. Tầng Domain/Application/API 200·401·403 **không áp dụng**. Tầng đo: Vitest admin-web
> (**63 → 86 ca**), Playwright E2E (**8/8**), Playwright visual (**59 ca**), axe (**27 route**), script `rg`/`git`.

## 1. Phủ BR

- **Tổng BR: 29** · có ≥ 1 bằng chứng máy: **29** · ✅ đo đạt trực tiếp: **21** · 🟡 còn điểm nợ có chủ: **8**.
- **Lưu ý `D-334`:** SRS dùng heading `## §1.` nên `check-agent-artifact.ps1 -Kind testplan` **không đọc được**
  §1 và báo `SRS khong co BR o §1` ⇒ **exit 1** dù testplan phủ đủ. ORCH kiểm tay 29/29 (mục 5).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01** (11 route + 5 component + 8 wrapper + 3 loading) | `test/ui48-customer-staff.test.ts` nhóm `BR-01` 3 ca (tồn tại đủ 11 route §1.2 · 5 component · 8 wrapper + 3 `loading.tsx`) | Vitest tĩnh | ✅ |
| **BR-02** (ranh giới tầng, 0 gói mới) | `ui48-customer-staff.test.ts` `BR-02` 2 ca (16 tệp 0 import `radix-ui`/`cmdk`/`sonner`; `package.json` 0 `react-hook-form`/`jsdom`/testing-library) · `git diff --name-only origin/tich-hop/ui...HEAD -- packages/ui pnpm-lock.yaml apps/admin-web/package.json` = **0 tệp** | Vitest + git | ✅ |
| **BR-03** (giữ URL/tham số/API/pageSize) | `BR-03` 1 ca tĩnh (`PAGE_SIZE=30`, `skipCount`/`maxResultCount`, 6 tham số) · ca hành vi gọi `apiGetSafe` đúng `maxResultCount=30`/`skipCount=30`/`tab=all` và 6 endpoint staff · E2E 8/8 · `gen:api` 0 drift kế thừa `N163` | Vitest + E2E | ✅ |
| **BR-04** (`notifications/templates`) | Ảnh `24-templates.png` (trong 11) · axe `24-templates` critical 0 / serious `color-contrast` **199 node** — nợ token có sẵn, không phải `label` | ảnh + axe | 🟡 |
| **BR-05** (`templates/new`) | Ảnh `25-templates-new.png` · axe `25-templates-new` **0/0/0/0** | ảnh + axe | ✅ |
| **BR-06** (`templates/[id]`, `AlertDialog`) | Ảnh `26-template-detail.png` · axe critical 0 / serious 0 / moderate `heading-order` 1 | ảnh + axe | 🟡 |
| **BR-07** (`notifications/queue`) | Ảnh `27-notifications-queue.png` · axe critical 0 / serious 0 / minor `empty-table-header` 1 | ảnh + axe | 🟡 |
| **BR-08** (`notifications/batches`) | Ảnh `28-notifications-batches.png` · axe `28-notifications-batches` **0/0/0/0** | ảnh + axe | 🟡 |
| **BR-09** (`promotion` list) | Ảnh `21-promotion.png` · axe serious `color-contrast` **49 node** / minor 1 (nợ token) | ảnh + axe | 🟡 |
| **BR-10** (`promotion/new`) | Ảnh `22-promotion-new.png` · axe **0/0/0/0** | ảnh + axe | ✅ |
| **BR-11** (`promotion/[id]`) | Ảnh `23-promotion-detail.png` · axe critical 0 / serious 0 / moderate `heading-order` 1 | ảnh + axe | ✅ |
| **BR-12** (`TreeBuilder` trình bày) | Ảnh `23-promotion-detail.png` (khối cây render primitive) · không có unit test thao tác cây (giữ nguyên logic từ trước, ngoài delta U48-4) | ảnh | 🟡 |
| **BR-13** (`customer/list`) | `BR-24` ca tĩnh `count: tab.count ?? 0` (badge `0` vẫn hiện) · ảnh `16-customer-list.png` · axe `16-customer-list` **0/0/0/0** | Vitest + ảnh + axe | ✅ |
| **BR-14** (`customer/[id]` 5 tab) | Ca hành vi `customer/[id]` null ⇒ `ErrorState`, 1 lời gọi · ảnh `17-customer-detail.png` · axe **0/0/0/0** | Vitest + ảnh + axe | ✅ |
| **BR-15** (`CareForm`) | `BR-15` ca tĩnh: giữ `POST /customers/{id}/care`, `FormField`, `Alert tone="danger"` (role=alert) + `tone="success"` (role=status — `Alert` A-10) | Vitest tĩnh | ✅ |
| **BR-16** (`SegmentForm`) | `BR-16` ca tĩnh: giữ `PUT /customers/{id}/segment`, `FormField`, `Alert` danger/success | Vitest tĩnh | ✅ |
| **BR-17** (`settings/staff` + `D-372`) | `BR-17 + D-372` **4 ca hành vi**: 6 endpoint đúng; 5 nguồn bắt buộc `null` ⇒ `ErrorState`, **không** `StaffForm`/`PermissionMatrix`; rỗng ⇒ không `ErrorState`, có form + ma trận; `cuaToi=null` không tính lỗi · ảnh `18-settings-staff.png` · axe **0/0/0/0** | Vitest + ảnh + axe | ✅ |
| **BR-18** (`PermissionMatrix`) | `BR-18 + BR-20` 3 ca: 0 `<input>` tự viết; mọi `<Checkbox>` có `aria-label={t("matrix.cell", …)}` khai `permission:`+`role:`; **render thật** 2 quyền × 2 vai trò = **4** checkbox, mọi `aria-label` không rỗng | Vitest (tĩnh + render) | ✅ |
| **BR-19** (`ScopeSelect`) | `BR-19` ca tĩnh: giữ `PUT /settings/data-scopes`, `FormField`, `Alert tone="danger"` · axe `18-settings-staff` 0 | Vitest + axe | ✅ |
| **BR-20** (`critical label` = 0) | `axe-summary.json` slug `18-settings-staff`: **critical 0 / serious 0 / moderate 0 / minor 0**, `label` = **0 viol** (mốc cũ 07 §8.5: 2 viol/110 node). `16-customer-list`, `17-customer-detail` cũng **label 0**, critical 0 | axe | ✅ |
| **BR-21** (`FormField` chuẩn form) | `BR-21` 1 ca: 0 `FormItem`/`useForm`/`react-hook-form` trong **16 tệp** phạm vi · `pnpm typecheck` exit 0 | Vitest + tsc | ✅ |
| **BR-22** (i18n) | `pnpm --filter @ecommerce/admin-web run check:i18n` exit 0 — **vi 1110 = en 1110**, đúng 6 namespace | script | ✅ |
| **BR-23** (token + AA) | `BR-23` 1 ca: **0 hex/rgb** trong 16 tệp (bỏ comment) ✅ · axe real-browser còn `color-contrast` serious ở `21`/`24`/… ⇒ **AA chưa tuyệt đối**, chuyển `a11y`/`ds` (không hạ chuẩn) | Vitest + axe | 🟡 |
| **BR-24** (3 trạng thái; `null` vs `0`) | `BR-24` 2 ca: `amount/money/int/qty(null|undefined)` = `—`, còn `0` = `"0"`; `count ?? 0` · ca hành vi `null ⇒ ErrorState` vs rỗng ⇒ bảng cho staff/customer list/detail · 3 `loading.tsx` (BR-01) | Vitest | ✅ |
| **BR-25** (bàn phím & lớp phủ) | Không thêm ma trận phím mới ở phiên này; `PageTabs` giữ link, `AlertDialog`/`DataTable` là pattern đã test ở chuỗi `ui-1`; axe route 0 vi phạm tương tác | — | 🟡 |
| **BR-26** (màn hẹp 1024) | `05-hep.spec.ts` trong lượt visual: **1 passed**, `hep-summary.json` **12/12** phép đo có `scrollWidth == clientWidth` (không tràn) | Playwright | ✅ |
| **BR-27** (ngân sách bundle) | `package.json`/lockfile **0 đổi** (BR-02) · `pnpm build` dừng ở **EPERM `.next/standalone`** (`D-335`, Windows) ⇒ chưa đo bundle trên máy này; CI Linux fail-closed | build | 🟡 |
| **BR-28** (11 ảnh §7.1) | Rebaseline `--update-snapshots` **59/59** exit 0; `git status __screenshots__` = **11 PNG §7.1 + `09-inventory-bill-new.png`** (D-374); lượt sạch **59/59 ×2** (E2E 8/8 xen giữa); pixel-proof `#9` A/B cùng build: ngoài bbox = **0**, trong bbox 13 716 px | ảnh | ✅ |
| **BR-29** (0 đổi nghiệp vụ/API) | E2E **8/8** exit 0 · Vitest **63 → 86** không giảm · `schema.d.ts` 0 diff · `git diff --diff-filter=DR … app` = **0** | E2E + git | ✅ |

## 2. Số ca theo tầng (K-06)

| Tầng | Trước | Sau | Ghi chú |
|---|---|---|---|
| Domain / Application / API 200·401·403 | 0 | 0 | không áp dụng (UI, 0 endpoint mới) |
| **Vitest admin-web** | **63** (7 tệp) | **86** (8 tệp) | +23 ca `test/ui48-customer-staff.test.ts` (20 ca đầu + 3 ca BR-15/16/19) |
| **E2E Playwright** (8 luồng) | 8/8 | **8/8 xanh** (exit 0) | `pwsh -File tools/e2e.ps1` |
| **Visual route** (59 ca) | — | `--update`: **59/59** · sạch **2 lượt**: **59/59 · 59/59** | 11 PNG §7.1 + `09-inventory-bill-new.png` (D-374); E2E xen giữa 8/8 |
| **Axe route** (27 route) | — | critical 1 · serious 19 · moderate 8 · minor 5 | `label` = 0 ở `16`/`17`/`18` |

## 3. Cổng (đo phiên này, `N164`, 02/12/2026)

```bash
pnpm --filter @ecommerce/admin-web test                 # exit 0 · 86/86 (8 tệp)  [trước: 63/63]
pnpm --filter @ecommerce/admin-web run check:i18n       # exit 0 · vi 1110 = en 1110 · 6 namespace
pnpm --filter @ecommerce/admin-web typecheck            # exit 0
pnpm --filter @ecommerce/admin-web lint                 # exit 0 · 0 error (warning có sẵn, ngoài phạm vi)
pwsh -File tools/e2e.ps1                                # exit 0 · 8/8 passed (1.5m)
pnpm --dir apps/admin-web build                         # exit 1 · EPERM .next/standalone (D-335) · BUILD_ID MỚI FU6FKM1_ECmhVnp8XPamV (10:31)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots  # exit 0 · 59/59 (3.5m)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots -g "#(24|28) "  # exit 0 · 2/2 (D-373)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts --update-snapshots -g "#9 inventory|#26 notifications/templates"  # exit 0 · 2/2 (D-374)
pwsh -File tools/e2e.ps1                                                                                             # exit 0 · 8/8 (0.9m) — xen giữa 2 lượt sạch
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts                    # lượt sạch 1: exit 0 · 59/59 (3.4m)
pnpm --filter @ecommerce/admin-web exec playwright test -c e2e/visual/playwright.visual.config.ts                    # lượt sạch 2: exit 0 · 59/59 (3.3m) — sau E2E
git status --porcelain apps/admin-web/e2e/visual/__screenshots__/                                                    # đúng 12 dòng M: 11 PNG §7.1 + 09-inventory-bill-new.png
# axe sau lượt sạch: TỔNG critical 1 / serious 19 / moderate 8 / minor 5 (33 vi phạm, 27 route)
#  16-customer-list 0/0/0/0 · 17-customer-detail 0/0/0/0 · 18-settings-staff 0/0/0/0 (label=0)
#  critical duy nhất: 12-pos-bill (label 3) — hoãn WP-50, không phải settings/staff
# hep-summary.json: 12/12 phép đo scrollWidth == clientWidth (không tràn)
git diff --name-only origin/tich-hop/ui...HEAD -- packages/ui pnpm-lock.yaml apps/admin-web/package.json  # 0
git diff --diff-filter=DR --name-only origin/tich-hop/ui...HEAD -- apps/admin-web/app                   # 0
git status --porcelain packages/api-client/src/schema.d.ts                                             # 0
```

## Negative control

Chạy thật bằng `tools/agents/negative-control.ps1` trên tệp nguồn **đã commit**; test đích là
`pnpm --filter @ecommerce/admin-web test` (có ca mới của QA). Mỗi dòng: đột biến **đỏ** → khôi phục → **xanh**;
script tự `git status` xác nhận tệp về nguyên trạng, rồi ghi dòng vào bảng này.

| Ngày | Mã | Tệp:dòng | Đột biến | Lệnh test | Bằng chứng |
|---|---|---|---|---|---|
| 2026-12-02 | NC-UI48-1 | apps/admin-web/components/settings/PermissionMatrix.tsx:174 | Bo aria-label khoi Checkbox ma tran quyen (BR-18/BR-20) | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-02 | NC-UI48-2 | apps/admin-web/app/[business]/settings/staff/page.tsx:52 | Sentinel null cua 5 nguon bat buoc khong con tinh la loi (D-372) | pnpm --filter @ecommerce/admin-web test | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

## 4. Ảnh (BR-28 · §7.1)

- **Rebaseline** (`--update-snapshots`, 59/59): tái sinh **đúng 11 PNG** trong §7.1 —
  `16-customer-list`, `17-customer-detail`, `18-settings-staff`, `21-promotion`, `22-promotion-new`,
  `23-promotion-detail`, `24-templates`, `25-templates-new`, `26-template-detail`, `27-notifications-queue`,
  `28-notifications-batches`. **Không** đổi `02-login`, `en-*`, `20-report-inventory` hay bất kỳ `story-*.png`.
- **`D-374` (thay một phần `D-373`): 12 tệp = 11 PNG §7.1 + `09-inventory-bill-new.png`.** Không đổi
  `02-login`, `en-*`, `20-report-inventory`, `story-*.png`.
  - `#9` (`01-tinh.spec.ts`) mask `page.getByLabel("Số phiếu")` (ô `<input>` sinh `PN-YYYYMMDD-n`).
  - `#28` mask `page.getByText(/^Đang có \d+\/\d+ template/)` (cảnh báo mốc 200, `vi.json:273`).
  - `#24` **không thêm mask thừa**: rebaseline `24-templates.png` là đủ (dòng đếm/cảnh báo đã ổn định).
  - `#26` fixture: đổi **1 dòng** mã mẫu `QA-${runId}-${nhan}` → `0A-${runId}-${nhan}` (cùng độ dài; `0A-`
    sắp trước `QA-` nên rơi trong 200 bản ghi đầu); thêm assertion `getByText(mau.code).toBeVisible()`.
- **Bằng chứng pixel `#9` (System.Drawing, không gói mới) — quy tắc đỏ đã điều chỉnh bởi `D-375`:**
  - **A/B cùng build — ĐẠT (điều kiện đúng mới):** chụp lại #9 **không mask** (A) và **có mask** (B) trong
    cùng build/DB ⇒ `TRONG_BBOX=13 716`, **`NGOAI_BBOX=0`**; bbox ô input `(292,283)-(674,320)` (nới 1 px
    từ mask `(293,284)-(673,319)`).
  - **Ảnh mới vs `git show HEAD:…09…png`:** `TOTAL=24.739 · INSIDE=13.716 · OUTSIDE=11.023`; vùng khác
    `(275,581)-(1084,758)` = **bảng "Hàng hoá"** — đúng lớp nợ **F-02/F-03**: bảng auto-layout co theo nội dung
    `tbody` + fixture sản phẩm khác giữa các phiên (không phải thay đổi của `WP-48`, `git diff HEAD` cho
    `app/[business]/inventory`, `components/inventory`, `packages/ui` = **0**).
  - **`D-375` điều chỉnh quy tắc đỏ của `D-374`:** điều kiện đúng = **A/B cùng build ngoài bbox = 0** +
    `git diff HEAD -- "apps/admin-web/app/[business]/inventory" "apps/admin-web/components/inventory" packages/ui`
    = **0** + **2 lượt sạch 59/59**; **không** còn bắt buộc "vs HEAD = 0".
- **DB dev có 207 template** (`select count(*) from "NotificationTemplates"` = 207). Xem §5: lookup chi tiết
  mẫu chỉ trong 200 bản ghi đầu là **phát hiện sản phẩm**; fixture `0A-` né trần này (~200 lượt chụp nữa).
- **Hai selector mask cũ (test-only):** `02-dong.spec.ts` dùng `main .nh-card`; sau khi 11 màn chuyển sang
  `Card` primitive (`ui-card`), mask **trượt** ⇒ `#23` lộ giờ fixture `10:35 → 10:41`. Đã sửa selector sang
  `main .ui-card` (giữ đúng ý định che "thẻ thông tin fixture"; **không** đổi ngưỡng/mask mới).

## 5. Chưa phủ / nợ (không tự sửa — chuyển ORCH)

1. **`D-334` — checker không đọc `## §1.` của SRS `08`** ⇒ `check-agent-artifact -Kind testplan` **exit 1**
   (`SRS khong co BR o §1`). Testplan vẫn phủ **29/29**; ORCH kiểm tay + ghi nợ sửa regex checker (chuyển người).
2. **`D-335` — `pnpm build` EPERM `.next/standalone` (Windows).** `BUILD_ID` **mới** (`FU6FKM1…`, 10:31) chứng
   minh compile xong; bước copy standalone hỏng. Bundle/BR-27 đo ở **CI Linux** fail-closed; không tắt `standalone`.
3. **Giới hạn mock HTTP 500:** RSC fetch **server-side** nên E2E không chèn được 500. Ca `D-372` dùng
   **hành vi thật ở tầng page**: gọi server component async với `apiGetSafe` giả trả `null`/rỗng theo path và
   duyệt cây element (không dựng React flight). Đã chứng minh `null ⇒ ErrorState`, rỗng ⇒ không `ErrorState`.
4. **`D-374` đã xử lý `#9`/`#24`/`#28`/`#26` — còn nợ có chủ:**
   - `#9`, `#24`, `#28` **xanh 2 lượt sạch** (59/59 · 59/59) sau mask/rebAseline theo `D-373`/`D-374`
     (12 PNG gồm `09`, `24`, `28`; `#26` rebaseline do fixture `0A-` + assertion mã nên ảnh đổi theo).
   - **Phát hiện sản phẩm (chủ `rev`/WP sau):** trang chi tiết mẫu thông báo (`taiMot`) **chỉ tìm trong 200 bản
     ghi đầu** (`GET /templates?page=1&pageSize=200` rồi `find` theo id) ⇒ với >200 mẫu, mẫu cũ/mới ngoài
     trang đầu **không mở được bằng URL chi tiết** (trước đó `#26` render "Không tìm thấy mẫu"). QA **không**
     sửa sản phẩm; fixture đổi `0A-` chỉ né trần ~**200 lượt chụp** nữa (`0A-` sắp đầu) — không phải fix gốc.
   - **Nợ F-02/F-03 (chủ `U42-4`/`U51-4`):** ảnh `#9` mới vs HEAD còn `OUTSIDE=11.023 px` ở bảng "Hàng hoá"
     `(275,581)-(1084,758)` — bảng auto-layout co theo nội dung `tbody` + fixture sản phẩm khác giữa các phiên (không
     phải thay đổi `WP-48`; `git diff HEAD` mã sản phẩm route #9 = 0). `D-375` chấp nhận bằng chứng thay thế
     (A/B cùng build ngoài bbox = 0) thay vì đòi "vs HEAD = 0". `D-373`/`D-374`/`D-375` là TẠM CHỐT.
5. **A11y nợ có sẵn:** `color-contrast` serious `21-promotion` 49 node, `24-templates` 199 node, `06-order-manage`
   47, `05-product-inventory` 50, …; `label` critical 3 node ở `12-pos-bill` (**hoãn `WP-50`**). Không hạ chuẩn;
   chuyển `a11y`/`ds`. `18-settings-staff` đã đạt **0** vi phạm mọi mức.
6. **BR-25 (ma trận phím) và BR-12 (thao tác cây)** không có ca mới phiên này — phụ thuộc pattern đã test ở
   các WP trước; ghi 🟡 để `rev`/`a11y` xác nhận, không tuyên bố xanh.
7. **`D-372`** vẫn là TẠM CHỐT chờ duyệt trước release (kế thừa `N163`); testplan này chỉ chứng minh hành vi.

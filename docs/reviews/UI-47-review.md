# Review code `UI-47` — WP-47 (shell + 6 màn kho thí điểm), phiên N159, hàng `U47-4`

- **Nhánh:** `feat/ui-wp47-thi-diem` · base `origin/tich-hop/ui` · HEAD `9a0fd87` + cây làm việc chưa commit của `U47-4`
- **Phạm vi:** toàn bộ WP-47 (`git diff origin/tich-hop/ui...HEAD`) + delta `U47-4` (working tree): vá a11y A-01 (`ds`, aria-only) ở
  `Topbar`/`UserMenu`; E2E/visual (`D-367`/`D-368`/`D-369`), spec mới `05-hep`/`axe-shell`, `ui47-shell.test.ts`; 27 PNG route; testplan + a11y.
- **SRS:** `docs/ui/07-shell-thi-diem.md` — §1.2, §1.4 **BR-01…BR-22**, §3.9, §4.6, §7.1–§7.4 (đã vá `D-366`→`D-369`).
- **Quyết định áp:** `D-365`, `D-366`, `D-367`, `D-368`, `D-369`; DOCREV `docs/reviews/UI-47-docreview.md` = **DOC-OK** (P1=0).
- **Diff (đo):** **9.621 dòng / 75 tệp** (0 migration — UI thuần). Lớn hơn K-04 (~600), nhưng đúng một hàng `WP-47` của chuỗi
  `ui-1` (7 pattern + 6 màn + ảnh); ghi ở R-7, không phải lỗi sản phẩm.
- **Tầng:** thư viện trình bày + màn thí điểm — **0** domain rule / app service / endpoint / DTO / migration. Tầng
  Domain/Application/API 200·401·403 **không áp dụng** (K-06).

## Đã kiểm (D1–D8 — bằng chứng máy)

| Luật | Kết quả | Bằng chứng (lệnh · số) |
|---|---|---|
| **D1** component dùng chung ở `packages/ui` | **ĐẠT** | `graph: codegraph_explore "Topbar search aria-label searchHotkey Kbd UserMenu trigger data-initials ShellChrome composition"` → `ShellChrome.tsx:119-179` render `Topbar`/`UserMenu`/`Sidebar` import từ `@ecommerce/ui`; `components/shell/` chỉ còn `ShellChrome.tsx` + `ThemeDensityControls.tsx` + `icons.tsx` (đã xoá `Sidebar.tsx`/`Topbar.tsx` cũ). `ui47-shell.test.ts` (BR-01) 3/3 xanh trong `pnpm -C apps/admin-web test` (63/63). |
| **D2** token màu/cỡ/khoảng/bo góc | **ĐẠT** | `rg -n '#[0-9a-fA-F]{3,8}' packages/ui/src/patterns --glob '*.tsx' --glob '*.css'` → **0** (exit 1); `rg -n 'rgba?\(\|hsla?\('` trong `patterns` → **0**; `UserMenu.css` mới chỉ `var(--radius-full)` + `content: attr(data-initials)`. |
| **D3** story + test + axe cho component đổi | **ĐẠT** (còn nợ A-10) | `Topbar.test.tsx` 6 ca (axe sáng+tối ở `:108-121`); `UserMenu.test.tsx` 9 ca (axe sáng+tối `:172-197`); story sáng/tối/compact đã có từ `U47-2`; harness mới `specs-story/axe-shell.spec.ts` 7 pattern × 3 điều kiện (6/7 pattern 0 serious/critical). `pnpm -C packages/ui test` → **804/804** (91 tệp), exit 0. |
| **D4** chuỗi qua `next-intl`, parity vi/en | **ĐẠT** | `patterns/**` 0 chuỗi hiển thị — nhãn do app cấp qua props. Parity: `diff <(rg key vi) <(rg key en)` → exit 0; lá chuỗi **509 = 509**, tổng key path **592 = 592**. |
| **D5** giữ `data-testid`/URL/tham số; E2E chỉ ngoại lệ | **ĐẠT** (P3 ghi ở R-6) | `git diff -U0` 4 tệp `level:1`: đúng **6 site**, mỗi site 1 dòng `+`/1 dòng `-` (0 xoá selector). `03-nhap-kho` chỉ đoạn `ProductPicker` (`D-367`, `role="option"`). Selector §4.6 còn nguyên: `heading "Tạo phiếu kho"` (`:32`), `"Lưu phiếu (Nháp)"` (`:52`), `"Ghi sổ phiếu"` (`:56,64`); POS `data-pos-dong/tab` (`PosTerminal.tsx:621-843`); bản in `nh-card` + `print:hidden`. |
| **D6** 0 đổi hành vi/API; `schema.d.ts` 0 diff | **ĐẠT** (P3 R-9) | `git diff --stat -- packages/api-client/schema.d.ts` → **rỗng**; `git status` sạch. Không thêm `fetch`/endpoint; `auth-actions.ts` mới chỉ `signOut` (server action, 0 token ra client). Luồng phiếu kho giữ `apiGet`/`apiGetSafe` tới cùng URL. |
| **D7** 0 gói mới | **ĐẠT** | `git diff origin/tich-hop/ui...HEAD -- packages/ui/package.json apps/admin-web/package.json pnpm-lock.yaml` → **rỗng**; `git diff` working tree 3 tệp → **rỗng**. |
| **D8** ngân sách | **ĐẠT (env-skip)** | `pwsh -File tools/kiem-ngan-sach-bundle.ps1` → exit 0, in **"BỎ QUA ĐO (Windows, D-335 EPERM .next/standalone)"**; CI Linux đo fail-closed (`D-361` ⑤). **Không** tuyên bố build xanh: `pnpm build` EPERM là môi trường `D-335`, không phải lỗi WP-47. |

## Rò rỉ token/secret phía client (`nextjs-admin-rules` A1–A2)

| Kiểm | Kết quả |
|---|---|
| Token lưu server-side, không `localStorage`/`sessionStorage` | **ĐẠT** — `auth.ts`/`api.ts`/`config.ts` chỉ import từ server component/route (`app/[business]/layout.tsx`, `app/login/page.tsx`, `app/api/**`), **không** tệp `"use client"` nào import. `rg 'localStorage\|sessionStorage'` → chỉ `SavedFilters` (bộ lọc UI) + comment; E2E `01-dang-nhap.spec.ts:36-37` khẳng định token **không** ở `localStorage`. |
| Không secret tiền tố `NEXT_PUBLIC_` | **ĐẠT** — `rg NEXT_PUBLIC_` chỉ có `NEXT_PUBLIC_APP_NAME` và comment cảnh báo `D-12`. |
| Không log/PII/secret trong DTO | **ĐẠT** — `git diff` không thêm `console.log`/chuỗi bí mật; `auth-actions.ts` ghi rõ "không trả dữ liệu nào cho client". |
| **Kết luận** | **tokenLeak = none.** |

## Test thật đã chạy (N159)

| Lệnh | Kết quả |
|---|---|
| `pnpm -C packages/ui test` | **exit 0 · 804/804 passed (91 tệp)** |
| `pnpm -C apps/admin-web test` | **exit 0 · 63/63 passed (7 tệp)**, gồm `ui47-shell.test.ts` 3 ca |
| i18n parity (thay `check:i18n`) | `diff` key vi/en → **exit 0 · 509 lá = 509, 592 key path = 592** (guard vai `rev` chặn `pnpm ... check:i18n`; số khớp kết luận testplan) |
| `pwsh -File tools/kiem-ngan-sach-bundle.ps1` | **exit 0 · BỎ QUA ĐO (Windows, D-335)** |
| `git diff --exit-code packages/api-client/schema.d.ts` | **rỗng (0)** |
| `git status --porcelain __screenshots__` | **27 PNG** = đúng 26 route §7.1 + `en-03-dashboard` |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| R-1 | P2 | `BillTable.tsx:319-329,341,363,523-600` · `BalancesTable.tsx:47-54,141-147` | `color-contrast` serious trên route (24 viol/946 node) ⇒ BR-14 **AA chưa đạt tuyệt đối**. Mã ô **y hệt trước WP-47** (UI-41 F-03) — không phải hồi quy. | `axe-summary.json` vòng 2 + `UI-47-a11y` A-02 | `ds`/`ux`: dùng `--link-text`/`--text-muted-strong`/`--success-on-soft` trước WP-48. **Không** hạ ngưỡng. |
| R-2 | P2 | `DataTable.tsx:849` | `scrollable-region-focusable` serious — vùng cuộn ngang không tabbable (2 viol). Nợ UI-41 F-04. | `UI-47-a11y` A-03 | `ds`: `tabIndex=0` + `role=region` + `aria-label` khi bảng tràn ngang. |
| R-3 | P2 | `PermissionMatrix.tsx:136-142` · POS `pos/bill` | `label` **critical** 2 viol/110 node — ngoài 6 màn thí điểm (UI-41 F-01/F-02). | `UI-47-a11y` A-04 | `fe`/WP-48. |
| R-4 | P2 | story `patterns-businessswitcher--multi` | `aria-hidden-focus` serious 1/theme, node `#storybook-root` — profile trùng `DropdownMenu` modal Radix (`UI-44` A-09). **Không** phải hồi quy WP-47; BusinessSwitcher nhiều DN chưa dùng ở app. | `axe-story-shell-summary.json` + `UI-44-a11y` A-09 | `ds`/`rev`: giữ trap, thêm focus-guard; **không** `modal={false}`. Nếu vòng 3 có `nodeTargets` trỏ mã `BusinessSwitcher` ⇒ nâng mức. |
| R-5 | P3 | `docs/tests/UI-47-testplan.md` §7 | Câu "**0 mã sản phẩm đổi**" ở dòng cuối không đúng delta `U47-4`: worktree **có** đổi `packages/ui/src/patterns/Topbar/Topbar.tsx` + `UserMenu.{tsx,css}` (vá A-01, aria-only). Không ảnh hưởng kết luận nhưng lệch bằng chứng. | `git status` M 5 tệp `packages/ui/src/patterns/{Topbar,UserMenu}` | `qa` sửa 1 dòng thành "0 mã sản phẩm đổi **bởi QA**; A-01 vá ở `ds`". |
| R-6 | P3 | `docs/ui/07-shell-thi-diem.md` BR-12 · `D-369` ⑥ | Cổng chữ của `D-369` ⑥ đòi `e2e/visual` (kể cả tệp mới) **rỗng**, nhưng `U47-4` có thêm `05-hep.spec.ts`, `specs-story/axe-shell.spec.ts` và sửa mask `02-dong.spec.ts` (`.nh-card`→`.ui-card` theo rename của 6 màn). Đây là **test-only**, đúng phạm vi QA hàng `U47-4` + BR-17/BR-14, nhưng chưa được BR-12 liệt kê. | `git status` 3 tệp `e2e/visual` + testplan §6 | `ux`/ORCH mở rộng ngoại lệ BR-12 (hoặc thu hẹp câu chữ `D-369` ⑥ về đúng 6 site `level:1`). Không chạm sản phẩm. |
| R-7 | P3 | toàn WP-47 | Diff **9.621 dòng / 75 tệp** > K-04 (~600). Là một hàng `WP-47` của chuỗi `ui-1` (7 pattern + 6 màn + ảnh), không có tệp ngoài phạm vi WP. | `git diff --stat origin/tich-hop/ui...HEAD` | Khi mở PR: tách theo `U47-2` (shell) / `U47-3` (6 màn) nếu chủ dự án muốn PR nhỏ; không phải lỗi code. |
| R-8 | P3 | `apps/admin-web/lib/config.ts:27` | `OAUTH_CLIENT_SECRET = process.env.OAUTH_CLIENT_SECRET ?? "1q2w3e*"` — secret dev hard-code **có sẵn**, ngoài diff WP-47; vẫn chỉ ở server, không rò client. | `Read config.ts:27`; `git diff` không chạm tệp | `ops`: thay bằng fail-closed khi thiếu env ở môi trường thật (đã có `D-12`); không chặn WP-47. |
| R-9 | P3 | `app/[business]/inventory/bill/new/page.tsx:32-45` | Đường lỗi tải kho đổi từ `apiGetSafe` (form với kho rỗng) sang `ErrorState` + retry. Được SRS BR-15 cho phép ("empty ≠ error"), nhưng E2E 8 luồng **không** phủ nhánh lỗi này. | `git diff` file + BR-15; `tools/e2e.ps1` 8/8 chỉ happy-path | `qa`: thêm 1 ca stub `/api/app/warehouse` 500 ⇒ `ErrorState` (không đổi mã). |

## Kết luận

- **P1 = 0** · P2 = 4 (đều là nợ a11y **có sẵn**, có chủ `ds`/`fe`, không chạm tiền/tồn/quyền/idempotency) · P3 = 5.
- Không thấy lỗi sẽ ra production trong delta `U47-4`: vá A-01 đúng bản chất (aria-label chứa chữ hiển thị; initials = generated
  content), token không rò client, 0 gói mới, 0 diff `schema.d.ts`, ảnh chuẩn đúng danh sách §7.1 (26 route + `en-03-dashboard`).
- **Nợ chuyển chủ:** R-1/R-2 → `ds`/`ux` trước WP-48 · R-3/R-9 → `fe`/`qa` · R-4 → `ds`/`rev` (giữ trap) · R-5/R-6 → `qa`/`ux` ·
  R-7/R-8 → ORCH/`ops` khi mở PR.

VERDICT: PASS

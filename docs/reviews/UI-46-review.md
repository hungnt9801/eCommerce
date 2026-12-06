# Review code `UI-46` — 2026-12-01 (N152, hàng `U46-3`, chuỗi `ui-1`)

- Nhánh: `feat/ui-wp46-form` · base `origin/tich-hop/ui` · head commit `d984db6` (`N151`) **+ working tree `N152` chưa commit**.
- Diff commit: **109 tệp / +18 542 −28** — 0 `.cs`, 0 migration, 0 `packages/api-client/schema.d.ts`. Đây là **3 hàng xếp chồng**
  `U46-2` (`N150`) + `U46-2b` (`N151`) + `U46-3` (`N152`), không phải một PR 600 dòng. Sản phẩm: **20 thư mục pattern** trong
  `packages/ui/src/patterns/**` (form kit + 6 ô nhập + 4 trạng thái + `useApiErrorToast` + 6 pattern bổ sung) + **5 mẫu trang**
  (`packages/ui/stories/Templates/**` + `packages/ui/src/templates/**`) + export `packages/ui/src/index.ts`.
- Working tree `N152` (chưa commit): **8 tệp `M`** (vá P1 a11y ở `DatePicker`/`Combobox`/`TemplateEditor`/`FormErrorSummary` + test) +
  **4 tệp mới** (`apps/admin-web/e2e/visual/specs-story/forms.spec.ts`, `packages/ui/test/forms.integration.test.tsx`,
  `docs/tests/UI-46-testplan.md`, `docs/reviews/UI-46-a11y.md`) + **82 ảnh** `story-pat-*.png` (đều `??`).
- SRS: `docs/ui/06-form-trang-thai.md` (tên tệp thật; vé ghi `06-form-trạng-thai.md`) — §1.4 **BR-01…BR-38**, §3.2–§3.6, §4, §5.1,
  §6.4, §7.2 · `docs/ui/01-kien-truc-ui.md` §6 · quyết định `D-329`/`D-347`/`D-352`/`D-353`/`D-355`/`D-356`/`D-363`.
- Đối chiếu: `docs/tests/UI-46-testplan.md` (38/38 BR, 4 NC) · `docs/reviews/UI-46-a11y.md` (vòng 2 **PASS P1=0**).
- `graph: codegraph_explore "DatePicker trigger aria-label Combobox trigger aria-labelledby ui-combobox__clear" -> 2 primitive KHÔNG đổi props`
  (`DatePicker` vẫn `forwardRef` + `...rest`, chỉ `aria-label={triggerName}` tại `DatePicker.tsx:195-202,247`; `Combobox` thêm `useId` +
  `aria-labelledby` tại `Combobox.tsx:163-165,226-295`; clear vẫn chỉ render khi `hasValue`, `Combobox.tsx:362-371`).
- `graph: codegraph_explore "Form shouldUnregister false zodResolver single-flight normalizeApiFailure applyFieldErrors" -> Form.tsx:227`
  `shouldUnregister:false`; `FormShell` chặn lặp bằng `inFlight` ref (`Form.tsx:127-145`); `api-failure.ts:83-148` xử lý đủ 3 envelope
  (`details[]` / `error.validationErrors[].members` / `body.errors`); `applyFieldErrors` (`:203-238`) `setError` + focus ô khớp đầu.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | 20 pattern + 5 mẫu trang bám BR-01…BR-38. `Form` union XOR `form` ∨ (`schema`+`defaultValues`) (`Form.tsx:239-266`); `shouldUnregister:false` (BR-28, `:227`); single-flight (`:127-145`); `normalizeApiFailure` đúng thứ tự 3 envelope + `member`/`members` (BR-09). Mẫu trang chỉ là **story** + test, không export component mới (đúng §1.2). |
| B. Tiền, tồn kho, dữ liệu | **Không áp dụng** — thư viện UI thuần: 0 entity, 0 app service, 0 migration, 0 `.cs`, 0 tiền/tồn. `MoneyInput`/`QuantityInput` chỉ giữ **chuỗi thô** trong form (BR-11/12), hiển thị qua `lib/format.ts`. |
| C. Bảo mật & multi-tenant | **Không áp dụng** tenant/`[Authorize]` (0 endpoint). 0 import `@/`/`@ecommerce/api-client`/`next/*`/`nuqs`/`fetch`/`XMLHttpRequest`/`localStorage` trong **20 thư mục WP-46** (tôi grep). 0 secret/PII. |
| D. Test & vận hành | Vitest **749/749** (84 tệp) — **tôi chạy lại được**; lint **exit 0** — tôi chạy lại. QA tích hợp 29/29, Playwright story 95/95 ×2, axe real-browser 164 lượt critical 0 · serious 0 (đọc JSON, xác nhận 0 dòng `critical/serious` khác 0). 0 `.skip/.only/.todo` (tôi grep). |

## §1. Đối chiếu D1–D8 (`ui-pipeline`)

| # | Kết quả | Bằng chứng |
|---|---|---|
| **D1** | ĐẠT | Toàn bộ pattern mới ở `packages/ui/src/patterns/**`; `git diff --name-only origin/tich-hop/ui...HEAD -- apps/admin-web packages/api-client` = **rỗng** (0 định nghĩa lại UI ở app). |
| **D2** | ĐẠT | `grep -REn '#[0-9a-fA-F]{3,8}\|rgba?\('` trên `packages/ui/src/patterns` = **0**; `grep -R 'var(--nh-'` = **0**. |
| **D3** | ĐẠT | 20 thư mục pattern đều có `.tsx`+`.css`+`.stories.tsx`+`.test.tsx`; 5 mẫu trang có story + test; `build-storybook` exit 0 (QA, testplan §5 #5). |
| **D4** | ĐẠT | `rg` ký tự Việt trên pattern `.ts/.tsx` (bỏ story/test) = **9 hit toàn comment** (`ImportWizard.tsx:153,169,184,202`, `Wizard.tsx:42,60,62,64`, `PageSkeleton.tsx:21`) ⇒ **0 chuỗi hiển thị**; `next-intl|useTranslations|useLocale` = **0**; nhãn qua `labels` (D-353). |
| **D5** | ĐẠT (có ghi chú) | Diff commit `apps/admin-web/**` **rỗng**; harness `e2e/visual/specs-story/forms.spec.ts` + 82 ảnh là **working tree chưa commit** (đúng phạm vi `e2e/visual/**`, không chạm `app/**`/`components/**`/`messages/**`). |
| **D6** | ĐẠT | `git diff --stat -- packages/api-client` **rỗng**; 0 `.cs`, 0 `Migrations/`; không đổi API/nghiệp vụ. |
| **D7** | ĐẠT | `packages/ui/package.json` đúng **3** dòng: `react-hook-form 7.92.0`, `zod 4.6.7`, `@hookform/resolvers 7.0.9` — **ghim chính xác** đúng `D-329`/BR-38, không beta/rc. |
| **D8** | ĐẠT (có ghi chú) | WP-46 **0 route** ⇒ baseline ngân sách `D-361` không đổi; `build` (tsc) + `build-storybook` exit 0. Cổng ngân sách **chưa đo lại** (không có route mới) — không phải P1. |

## §2. Bất biến code / ranh giới gói / vòng vá primitive WP-44

- **Controlled, không URL:** `rg 'nuqs|next/navigation|useRouter|useSearchParams' packages/ui/src` = **0**. Pattern chỉ phát callback.
- **Không quyền (BR-32/§4.4):** 0 import quyền trong pattern; ẩn UI không phải kiểm quyền.
- **Ranh giới gói (BR-05):** 20 thư mục WP-46 **0** import cấm/`fetch`/`localStorage` (tôi grep). 4 hit toàn repo pattern còn lại là **comment** của
  WP-45 (`ColumnChooser.tsx:23`, `FilterBar.tsx:38,96,98`), không phải code.
- **z-index (BR-36):** `grep 'z-index:\s*[0-9]'` trên **20 thư mục WP-46** = **0**; 3 hit còn lại ở `DataTable.css` (WP-45, ngoài phạm vi).
  `transition/animation` không có thời lượng thô trong các thư mục mới (dùng `--motion-*`/`--ease-*`); `PageSkeleton` tĩnh dưới reduce.
- **`dangerouslySetInnerHTML`:** **0** trong `packages/ui/src` (BR-30).
- **`aria-describedby`:** `FormField` gộp hint + error, lỗi thay hint, `aria-invalid` + `role="alert"` (`Label.tsx:72-107`); QA pixel đo `aria.invalidCount 2`,
  `describedByResolved true`, `hasRoleAlert true`.
- **Vòng vá P1 a11y chạm primitive WP-44 — kết luận: CHẤP NHẬN ĐƯỢC.** Đọc mã đã vá:
  - `DatePicker.tsx:189-202,247`: `triggerName` = `labels.ariaLabel` khi đã chứa visible text, ngược lại `${ariaLabel}: ${displayText}`.
    **Không đổi props công khai**, không đổi hành vi chọn ngày; chỉ **tên truy cập** (token đầu = `ariaLabel` để test/consumer cũ vẫn khớp tiền tố).
  - `Combobox.tsx:163-165,226-295`: thêm `aria-labelledby` + 2 `useId`, giữ `aria-label` khi đã chứa giá trị; **không đổi `ComboboxProps`**.
  - `Combobox.css:124-157`: `.ui-combobox__clear` 20→24 (2.5.8) + span `__sr`; clear vẫn chỉ render khi `hasValue`.
  - **Test primitive cũ xanh:** `Combobox.test.tsx` 8/8, `DatePicker.test.tsx` 9/9 nằm trong 749/749 (tôi chạy lại). Test được cập nhật sang
    regex (token-first) — **không** xoá ca.
  - **Ảnh story primitive cũ KHÔNG đổi:** `git status --porcelain __screenshots__ | grep -v story-pat-` = **rỗng**; 54 baseline `story-prim-*`
    nguyên trạng. Lý do: story primitive `Combobox/AllStates` không chọn giá trị ⇒ **không render** nút clear; thay đổi tên truy cập là **DOM-only**.
  - **0 consumer app:** `apps/admin-web` **không** import `DatePicker`/`Combobox`; e2e primitive dùng **CSS selector** (`.ui-combobox__trigger`,
    `.ui-datepicker__trigger`), không dùng tên truy cập.
  - Tuy nhiên BR-35 câu chữ nói "không sửa primitive/pattern cũ" ⇒ **cần một dòng `docDeviation` + ghi chú §7** (phát hiện #1). Không cần tách PR.

## §3. Test + negative control

| Hạng mục | Kết quả |
|---|---|
| Vitest đơn vị | **749/749** (84 tệp) — **tôi chạy lại** `pnpm -C packages/ui test` ⇒ `84 passed (84) · 749 passed (749)`, exit 0. |
| Lint | **exit 0** — **tôi chạy lại** `pnpm -C packages/ui lint` (`eslint src --max-warnings=0`, 0 error/0 warning). |
| Tích hợp QA | **29/29** (`test/vitest.qa.config.ts`, 2 tệp: 9 cũ + 20 `forms.integration.test.tsx`) — số QA, tôi không tự chạy (guard shell). |
| Playwright story | `forms.spec.ts` **95/95** (`--update` rồi verify không `--update`) exit 0 — số QA (JSON/log testplan §2). |
| Axe real-browser | **82 story × 2 theme = 164 lượt**: critical **0**, serious **0** — **tôi xác nhận JSON**: `grep '"serious": [1-9]'` = 0, `'"critical": [1-9]'` = 0; `demRule` chỉ còn `landmark-one-main 108`/`page-has-heading-one 108`/`region 196` (harness iframe). |
| Pixel / màn hẹp | control **36/32** cho 6/6 ô nhập; `Tao`/`CaiDat`/`TemplateEditor` 2 cột→1 cột @1024; `@1024` `scrollWidth == clientWidth == 1024` — **tôi đọc JSON**. |
| Negative control | `NC-U46-1..4` (`api-failure.ts:106` member→members · `Form.tsx:137` bỏ single-flight · `MoneyInput.tsx:124` nhận 1 lẻ · `BarcodeInput.tsx:99` chặn Enter rỗng): log testplan ghi **exit 1 (đỏ) → khôi phục → exit 0 (xanh)**. Tôi **không** tự chạy lại (guard); đọc log. |
| `.skip/.only/.todo` | **0** trong `packages/ui/src` + `packages/ui/test` + `forms.spec.ts` (tôi grep). |
| Ảnh | **82** ảnh `story-pat-*` mới; **0** ảnh route/`story-prim-*` cũ đổi (`git status ... | grep -v story-pat-` rỗng). |
| Giới hạn axe unit | `toHaveNoViolations()` ở jsdom **không** chứng minh `color-contrast` (`setup.ts` không nạp token) — **vacuous cho contrast**; bằng chứng tương phản lấy từ axe real-browser + đo tay (a11y §5). Ghi đúng, không nâng thành bằng chứng. |

**Giới hạn bằng chứng vai `rev`:** shell `read+test` — **không** chạy Playwright/axe real-browser/`build-storybook`; số 95/95, 164 lượt, 29/29 lấy từ
JSON/log của QA (`taoLuc 2026-12-01T05:25:00Z`), đã đọc và đối chiếu ngưỡng (không chép lời). Vitest + lint tôi tái lập trực tiếp.

## §4. Phạm vi & migration

- Ngoài `packages/ui`, `apps/admin-web/e2e`, `docs/**`, `agents/state` chỉ có **`packages/ui/package.json`** (3 dòng) + **`pnpm-lock.yaml`**
  (+117 dòng = đúng 3 gói `D-329`). Không đụng `eCommerce.slnx`, `Directory.Packages.props`, `.claude/**`, `ci.yml`.
- **Migration:** 0 `.cs`, 0 `Migrations/` — không áp dụng cho gói UI.
- **K-04 (≤ ~600 dòng):** 18,5k dòng là **3 hàng xếp chồng** của chuỗi `ui-1` (giống ngoại lệ `UI-45`), không phải một PR đơn; ghi nhận,
  không phải P1.
- **Chưa commit:** vá P1 a11y (`DatePicker`/`Combobox`/`TemplateEditor`/`FormErrorSummary` + test), `forms.spec.ts`, `forms.integration.test.tsx`,
  testplan, a11y, **82 ảnh** đều ở working tree ⇒ **phải commit trước khi mở PR**, nếu không vá P1 (axe serious 34→0) sẽ **mất** khỏi nhánh.

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `packages/ui/src/primitives/DatePicker/DatePicker.tsx:189-202,247` · `Combobox/Combobox.tsx:163-165,226-295` · `Combobox/Combobox.css:124-157` | Vá P1 a11y chạm **primitive WP-44**, BR-35 câu chữ nói "không sửa primitive/pattern cũ". Kỹ thuật **chấp nhận được**: chỉ đổi tên truy cập + hit-target 24×24, **0 đổi props/hành vi**, 0 consumer app, test primitive xanh, 0 ảnh primitive đổi. | diff §2; 749/749; `git status` 0 ảnh `story-prim-*` đổi | `docrev` thêm `docDeviation` 1 dòng vào BR-35 §1.4/§7 ("vá a11y accessible-name-only ở primitive WP-44, không đổi hợp đồng"); `qa` (tuỳ chọn) chạy lại spec `primitives` để khoá 54 baseline. Không cần tách PR/đường lùi. |
| 2 | P2 | `Progress.css:24-27` · `FileUpload.css:33-35` | Nợ **theme tối** 1.4.11: `--action-primary`/`--surface-alt` = **2.28** và viền kéo-qua = **2.55** (<3). Axe không bắt (dưới ngưỡng/pseudo-state). **Không** hạ chuẩn, **không** đánh xanh. | `docs/reviews/UI-46-a11y.md` §5.2 (A-04/A-05) | Chủ nợ `ds`/`ux` vá token trước `WP-47` (đề xuất `--success` 3.32 / `--primary` 5.49); nếu sửa `tokens/theme.css` ⇒ `decider` ghim `D-xx`. Không chặn `WP-46`. |
| 3 | P2 | `packages/ui/src/patterns/ImportWizard/ImportWizard.tsx:194-199` | `fileLabels: FileUploadLabels` là prop **bắt buộc** nhưng **không có** trong §6.4 (SRS chỉ ghi `labels`); nhiều nhãn optional ngoài §5.1 (`selectColumn`, `stepsAriaLabel`, `stepStatus`, `parsing`/`validating`/`committing`, `rowStatus`, `rowColumn`, `statusColumn`, `stepOf`). `FileUploadLabels` cũng thêm `selected`/`done`/`removeLabel` ngoài §5.1. | đọc interface `ImportWizard.tsx:132-201`, `FileUpload.tsx:49-67` | `docrev` chốt bổ sung `fileLabels` + các khoá optional vào §6.4/§5.1 **trước `WP-47`** (nếu không, caller form nghiệp vụ bị buộc truyền object ngoài hợp đồng). Không phải lỗi runtime. |
| 4 | P2 | `packages/ui/src/patterns/TemplateEditor/TemplateEditor.tsx:429-444,59` | Sau A-02 **bỏ `aria-label`** nút chèn biến; §3.5.6 (`06:748`) vẫn ghi `aria-label labels.insert(variable.label)`; hệ quả `labels.insert` **khai báo nhưng không còn được đọc** (A-11), app vẫn phải dịch chuỗi chết. | diff `TemplateEditor.tsx` (bỏ dòng `aria-label`); `rg 'labels.insert'` chỉ còn khai báo `:59` + test/story | `rev`/`docrev` sửa §3.5.6 + §5.1 theo K-09: tên truy cập = **text hiển thị** (`{{token}} + label`), hoặc đánh dấu `insert` deprecated + xoá khỏi kiểu. Không ảnh hưởng a11y (axe serious về 0). |
| 5 | P2 | `packages/ui/src/patterns/ImportWizard/ImportWizard.tsx` (bước 2) | §3.5.3 (`06:707`) yêu cầu "trùng một cột nguồn cho 2 trường đích ⇒ **cảnh báo**" — **chưa dựng**, và §5.1 không có khoá nhãn cho nó ⇒ không thể dựng mà không thêm hợp đồng. | testplan §6 #4; đọc `ImportWizard.tsx` không có nhánh cảnh báo trùng cột | `ds`/`decider` + `docrev`: hoặc thêm khoá nhãn + vẽ cảnh báo, hoặc ghi `openQuestion`/`docDeviation` chuyển `WP-47`. Không chặn merge. |
| 6 | P2 | working tree `N152` | Vá P1 a11y + `forms.spec.ts` + `forms.integration.test.tsx` + testplan + a11y + **82 ảnh** **chưa commit**; `git status` còn 86 mục `??`. | `git status --porcelain` | ORCH **commit theo đường dẫn cụ thể** trước khi mở PR; nếu PR từ `HEAD` hiện tại, vá `color-contrast`/`label-content-name-mismatch`/`target-size` **mất** ⇒ axe serious **34→0** tái phát. |
| 7 | P3 | `docs/ui/06-form-trang-thai.md` §1.4/BR-01 (`:49,115-127`) | SRS ghi `patterns = 30` / "17 thư mục mới"; thực tế `find ... | wc -l` = **33** (13 WP-45 + **20** WP-46). Số của WP-46 là **20**, không phải 17. | đếm 33 thư mục (tôi chạy) | `docrev` sửa 1 dòng BR-01 (30→33, 17→20). Chỉ tài liệu. |
| 8 | P3 | `packages/ui/src/patterns/TemplateEditor/TemplateEditor.tsx:64-65` | `labels.unknown` kiểu `(names: string)` (nối `", "`) — SRS §5.1 mơ hồ, testplan muốn `(string[])`. | interface `:57-68`; gọi `labels.unknown(names)` | `rev`/`docrev` chốt: giữ `string` (ổn) hoặc đổi `(string[])` 1 dòng kiểu; không phải lỗi. |
| 9 | P3 | `packages/ui/src/patterns/CascadeSelect/CascadeSelect.tsx:312-313` | `name` sinh `input type=hidden` `${name}[${i}]`/cấp — §6.4 chỉ liệt kê `name`, **không** quy định quy ước; chưa đối chiếu app/BE. | `CascadeSelect.tsx:85,312-313` | `rev`/`arch` xác nhận quy ước `Ten[i]` (binding mảng) và bổ sung 1 dòng §6.4. Không phải lỗi (additive, chỉ khi truyền `name`). |
| 10 | P3 | `packages/ui/src/test/setup.ts` | Vitest `jest-axe` không nạp token ⇒ `color-contrast` **vacuous**; 749 xanh **không** chứng minh tương phản. | a11y §1 ghi chú; đọc JSON axe real-browser | Giữ axe real-browser (QA) làm nguồn tương phản; 1 dòng comment trong `setup.ts` (không sửa lúc này). |

## Kết luận

**P1 = 0.** 20 pattern + 5 mẫu trang tuân D1–D8 và BR-01…BR-38: controlled, 0 URL/nuqs, 0 quyền, 0 hex/rgb, 0 `var(--nh-)`,
0 chuỗi tiếng Việt ngoài comment/story/test, 0 import cấm trong 20 thư mục WP-46, `shouldUnregister:false`, single-flight, `normalizeApiFailure`
đủ 3 envelope, `aria-describedby` nối đúng, z-index thô 0, không `dangerouslySetInnerHTML`. `pnpm-lock.yaml` chỉ thêm 3 gói ghim `D-329`
(hợp lệ). Vá P1 a11y chạm primitive WP-44 là **chấp nhận được** (accessible-name + hit-target only, 0 đổi props/hành vi, test xanh, 0 ảnh primitive đổi) —
cần một dòng `docDeviation`. Các phát hiện còn lại là **P2/P3 có chủ** (`ds`/`ux`/`docrev`/ORCH commit), **không** hạ cổng, **không** đánh xanh cho nợ;
**không** chặn merge khi đã commit working tree.

VERDICT: PASS

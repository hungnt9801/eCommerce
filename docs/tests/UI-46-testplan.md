# Testplan `UI-46` — form kit + 6 pattern bổ sung + 5 mẫu trang `packages/ui`: 38 BR, nhãn/ARIA, bàn phím, lỗi field, negative control

- **SRS (hợp đồng DUY NHẤT):** `docs/ui/06-form-trang-thai.md` (tên tệp thật; đặc tả ghi `06-form-trạng-thai.md`) — §1.4 **BR-01…BR-38**,
  §3.2 (form kit), §3.3 (ô nhập), §3.4 (trạng thái), §3.5 (phần bổ sung), §4.1 (ma trận bàn phím), §5.1 (hợp đồng nhãn), §6 (API), §7.2 (story).
  Kèm `docs/ui/01-kien-truc-ui.md` §6 (harness), `D-329`/`D-347`/`D-353`/`D-363`.
- **Nhánh:** `feat/ui-wp46-form` · **Phiên:** `N152` · hàng `U46-3` (`loai=ui`, chuỗi `ui-1`). Trước: `U46-2` (`N150`) + `U46-2b` (`N151`).
  **Lượt 1/2/3 của QA trong cùng phiên** (lượt 2 = harness Playwright story: ảnh/axe/pixel; **lượt 3 = kiểm lại sau vòng vá P1 a11y
  của `ds`** — A-01/A-02/A-03, tệp chưa commit trên nhánh).
- **Phạm vi:** lượt 1 lập testplan 38 BR + 20 ca tích hợp QA mới trong `packages/ui/test/` + 4 negative control chạy thật (đỏ → xanh).
  **Lượt 2 (đã xong):** harness Playwright story `e2e/visual/specs-story/forms.spec.ts` — **95 ca**, **82 ảnh** chuẩn §7.2,
  axe **2 theme × 82 story = 164 lượt**, pixel **36/32** + **2 cột→1 cột @1024**, màn hẹp **0 tràn**, `aria-describedby`.
  **Lượt 3 (đã xong):** rebuild Storybook từ vá `ds` rồi chạy lại harness — axe **164 lượt: critical 0 · serious 0** (P1 đã hết),
  re-baseline **5** ảnh thật đổi (xem §2), verify **95/95 exit 0**; Vitest **749/749** + QA tích hợp **29/29**.
  **Không** sửa `packages/ui/src/**`, `apps/admin-web/**`, `packages/api-client/**`, `docs/ui/**`.
- **Bằng chứng máy (đo phiên này, `N152`, 01/12/2026 — lượt 3):**
  `pnpm --filter @ecommerce/ui test` = **749/749** (84 tệp) · `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts`
  = **29/29** (2 tệp: 9 cũ `patterns.integration` + 20 mới `forms.integration`) · `build-storybook` **exit 0** (chứa vá:
  `--danger-on-soft`, clear 24×24) · `contrast` **14/14 sáng + 28/28 tối** (lượt 1).
  **Lượt 3 — Playwright story** (`pnpm exec playwright test -c e2e/visual/playwright.story.config.ts forms`):
  `--update-snapshots` = **95/95 pass** (3,7 phút) → chạy lại **không** `--update` = **95/95 pass** (3,5 phút, exit **0**).
  axe **164 lượt: critical 0 · serious 0 · moderate 292 · minor 0** · re-baseline **5** ảnh thật đổi · **0** ảnh route đổi.
  Cổng nền phiên (ORCH): `dotnet build` **0 error / 9 warn** · `dotnet test test/eCommerce.Tests` **2691/2691** · hooks **49/49**.
- **Storybook index (đo lại lượt 2):** WP-46 = **66** story pattern + **21** story template. **§7.2 liệt kê 82** (61 pattern + 21 template);
  **5** story pattern WP-46 **ngoài** §7.2 (`Form/AllStates`, `FormItem/{Default,AllStates}`, `FormErrorSummary/{Default,AllStates}`) +
  `useApiErrorToast` **không** đưa vào bộ ảnh chuẩn (theo lệnh `U46-3`). Vé ghi “84 story” là số làm tròn — **bảng §7.2 thực tế 82**.

> **Phạm vi tầng (K-06):** `WP-46` là **thư viện UI** (`packages/ui`) — **0** domain rule, **0** app service, **0** endpoint,
> **0** DTO/OpenAPI, **0** migration. Tầng **Domain / Application / API 200·401·403** **không áp dụng**.
> Tầng được đo: **Vitest + Testing Library + jest-axe** (`packages/ui/src`, 749 ca) · **Vitest tích hợp QA** (`packages/ui/test/`, 29 ca) ·
> **Playwright story** (`e2e/visual/specs-story/forms.spec.ts`, **95 ca** — ảnh 82 + axe 164 lượt + pixel/màn hẹp/aria) ·
> **script grep/find/git** cho BR-01/02/03/04/05/34/36/38.

## 1. Phủ BR

- **Tổng BR: 38** (`BR-01…BR-38`) · có ≥ 1 bằng chứng thật: **38** · ✅ đo trực tiếp đạt: **38** · 🟡 nợ ghi rõ: **0**.
  Lượt 2 đã lật **BR-35 → ✅** (82 ảnh, 0 route đổi). **Lượt 3** lật **BR-24 → ✅** (axe real-browser `color-contrast` về **0** sau vá
  A-01) và **BR-33 → ✅** (axe **serious 0 · critical 0** sau vá A-01/A-02/A-03) — xem §3; **P2** theme tối `Progress` 2.28 +
  drag-over 2.55 **vẫn treo thành nợ có chủ** `ds`/`ux` (KHÔNG hạ chuẩn, KHÔNG đánh PASS cho P2).
- **Lệch tài liệu đã biết (không tự sửa SRS):** BR-01 ghi `patterns = 30` / “17 thư mục mới”; thực tế **33 thư mục**
  (**13** WP-45 + **14** `U46-2` + **6** `U46-2b` = **20** của WP-46). Chuyển `rev`/`docrev` (P3).

| BR (SRS §1.4) | Bằng chứng THẬT (tệp · ca · lệnh) | Tầng | Trạng thái |
|---|---|---|---|
| **BR-01 (phạm vi pattern + 5 mẫu trang)** | `find packages/ui/src/patterns -mindepth 1 -maxdepth 1 -type d \| wc -l` = **33**; vòng lặp **19** tên export trong `packages/ui/src/index.ts` in **rỗng**; `ls` 5 story mẫu `Templates/CRUD/{Tao,Sua,Xoa}.stories.tsx` + `Templates/{NhapExcel,CaiDat}.stories.tsx` exit 0; **34** `.stories.tsx` + **34** `.test.tsx` trong patterns, **7** story + **7** test templates. SRS ghi “30”/“17” là số cũ ⇒ lệch tài liệu P3 | script | ✅ |
| **BR-02 (0 hex/rgb)** | `grep -REn '#[0-9a-fA-F]{3,8}\|rgba?\(' packages/ui/src/patterns --include='*.ts' --include='*.tsx' --include='*.css' \| wc -l` = **0** (cả 20 thư mục WP-46 và toàn bộ patterns) | script | ✅ |
| **BR-03 (chỉ token ngữ nghĩa)** | `grep -R "var(--nh-" packages/ui/src/patterns \| wc -l` = **0**; alias legacy (`--primary*`, `--success-hover/active`, `--bg-*`, `--sidebar-*`, `--topbar-bg`) = **0** | script | ✅ |
| **BR-04 (i18n — 0 chuỗi, 0 next-intl)** | `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/patterns -g '*.tsx' -g '*.ts' -g '!*.stories.tsx' -g '!*.test.tsx'` = **9** hit, **toàn bộ là comment** (`Wizard.tsx:42,60,62,64` · `ImportWizard.tsx:153,169,184,202` · `PageSkeleton.tsx:21`) ⇒ sau lọc comment **0** chuỗi hiển thị; `rg 'next-intl\|useTranslations\|useLocale'` = **0** | script | ✅ |
| **BR-05 (ranh giới gói)** | Grep import cấm/`fetch`/`localStorage` trên **20 thư mục WP-46** = **0**; toàn patterns còn **4** hit đều là **comment** của `ColumnChooser.tsx:23`/`FilterBar.tsx:38,96,98` (WP-45). `SelectAsync`/`CascadeSelect`/`ImportWizard`/`FileUpload` nhận loader qua props — ca `loadOptions`/`parseFile` mock trong test `src/**` | script + Vitest | ✅ |
| **BR-06 (RHF + Zod, một schema)** | `Form.test.tsx` “creates the form from a schema and passes parsed values to onValid” (`.transform` ⇒ `{ amount: 42 }`) · “requires either form or schema…” (type-âm) · **mới** `forms.integration.test.tsx` “onValid chỉ chạy khi schema parse được, nhận giá trị .transform và khớp schema.safeParse của server”; `typecheck` exit **0** | Vitest + tsc | ✅ |
| **BR-07 (validate 2 lớp)** | `forms.integration.test.tsx` cùng ca trên: `onValid` chỉ gọi khi parse thành công, `onInvalid` **không** chạy; `ORDER_SCHEMA.safeParse` (server) cho `data` **bằng** giá trị client; ca “schema fail ⇒ không onValid, onInvalid 1 lần…” | Vitest tích hợp | ✅ |
| **BR-08 (lỗi client — chặn gửi, focus, tóm tắt)** | `forms.integration.test.tsx` “schema fail ⇒ … focus ô lỗi đầu, aria-invalid + tóm tắt role=alert” (`document.activeElement` = ô `Mã đơn`; `aria-invalid=true`; tiêu đề tóm tắt hiện) · `Form.test.tsx` “does not call onValid … focuses the first field” · `FormErrorSummary.test.tsx` “announces as an alert and moves focus to the chosen field” | Vitest + tích hợp | ✅ |
| **BR-09 (lỗi server 3 envelope + `applyFieldErrors`)** | `forms.integration.test.tsx`: 4 ca `normalizeApiFailure` (mảng `details[]`; ABP `validationErrors[].members` + `error.details` chuỗi chỉ làm message; ASP.NET `errors` gộp `" · "`; **`member` viết sai không bị nuốt**) + 1 ca `applyFieldErrors` (gắn field, focus ô khớp đầu, `formErrors` vào `root`). `src/lib/api-failure.test.ts` 11 ca bổ trợ | Vitest + tích hợp | ✅ |
| **BR-10 (single-flight)** | `forms.integration.test.tsx`: Form **3** `fireEvent.submit` khi pending ⇒ `onValid` **1** lần + `aria-busy`; ConfirmDialog `dblClick` xác nhận khi pending ⇒ **1** lần; Wizard bước cuối `dblClick` ⇒ `onSubmit` **1** lần. `Form.test.tsx`, `ConfirmDialog.test.tsx`, `Wizard.test.tsx`, `ImportWizard.test.tsx` “commits once on a double click” | Vitest + tích hợp | ✅ |
| **BR-11 (`MoneyInput` VND nguyên)** | `forms.integration.test.tsx` “nhóm nghìn hợp lệ lưu raw; phần lẻ bị chặn, giữ giá trị cũ và báo role=alert” (`1.470.000` → `"1470000"`; `1.470,5` → vẫn `"1470000"` + thông điệp); `MoneyInput.test.tsx` **17** ca (bảng §3.3.1: rỗng≠0, âm, 16 số, `abc`, `en`) | Vitest + tích hợp | ✅ |
| **BR-12 (`QuantityInput` 3 lẻ)** | `QuantityInput.test.tsx` **16** ca (bảng §3.3.2: `1.250`→`1250`, `1,25`→`1.25`, `1,250`→`1.25`, 4 lẻ lỗi, trộn dấu, `en`, `unitLabel`) | Vitest | ✅ |
| **BR-13 (`BarcodeInput` quét + Enter)** | `forms.integration.test.tsx` “Enter có giá trị ⇒ onScan 1 lần, xoá ô, không submit; Enter rỗng ⇒ form submit”; `BarcodeInput.test.tsx` 8 ca (“scans once on Enter with a value…”, “lets the form submit…”, “does not scan a pasted code…”, Escape, nút quét) | Vitest + tích hợp | ✅ |
| **BR-14 (`PhoneInput`)** | `PhoneInput.test.tsx` **9** ca (`+84` → `0`, 10–11 số, sai không cắt, rỗng hợp lệ, `inputMode=tel`, forward rest) | Vitest | ✅ |
| **BR-15 (`DateRange`)** | `DateRange.test.tsx` **6** ca (`dd/MM/YYYY` vi/en, `to < from` lỗi không hoán đổi, xoá cặp, preset, chọn bằng lịch) | Vitest | ✅ |
| **BR-16 (`SelectAsync`)** | `SelectAsync.test.tsx` **9** ca (nạp trang đầu, loading/empty/error + retry, bỏ phản hồi cũ, `loadSelected`, `multiple`, `minChars`); **mới** `forms.integration.test.tsx` “chọn option ⇒ phát giá trị, đóng popup và trả focus về trigger” | Vitest + tích hợp | ✅ |
| **BR-17 (rỗng ≠ lỗi ≠ tải)** | `EmptyState.test.tsx` “is not announced as an alert”; `ErrorState.test.tsx` “announces as an alert…”, “calls onRetry once per click and blocks repeats”; `PageSkeleton.test.tsx` “is a labelled status region marked busy” | Vitest | ✅ |
| **BR-18 (`PageSkeleton` variant + role)** | `forms.integration.test.tsx` “PageSkeleton là role=status + aria-busy + label đọc lên, không phải alert”; `PageSkeleton.test.tsx` 7 ca (≤ 12 khối `aria-hidden`, 8 dòng mặc định, reduce, rest, axe) | Vitest + tích hợp | ✅ |
| **BR-19 (`ConfirmDialog`)** | `ConfirmDialog.test.tsx` 11 ca (focus Cancel, Esc 1 lần + trả trigger, overlay không đóng, danger/primary, gõ đúng mới bật, loading chặn lặp, lỗi ở lại hộp, rest, axe) | Vitest | ✅ |
| **BR-20 (`ApiError` → Toast)** | `useApiErrorToast.test.tsx` 6 ca (1 toast tone error, không toast khi chỉ có field, chỉ tóm tắt form khi có field, `toastId` gộp, nhãn `close`, user-event) | Vitest | ✅ |
| **BR-21 (nhãn + ARIA mọi ô)** | `forms.integration.test.tsx` “FormItem nối label + hint + required…” (`aria-required`, `aria-describedby` → hint id, `*` `aria-hidden`); `FormItem.test.tsx` 6 ca (id ổn định, hint/error/alert, disabled); mọi test pattern có ca axe sáng + tối | Vitest + tích hợp | ✅ |
| **BR-22 (bàn phím §4.1)** | `forms.integration.test.tsx`: Barcode Enter (BR-13), ImageGallery `Alt+ArrowRight`, Wizard giữ dữ liệu + `Bước i/n`, TemplateEditor chèn tại caret; `src/**` có ca `user-event`: Form Enter submit, SelectAsync/DateRange/CascadeSelect/ConfirmDialog/FileUpload/ImageGallery/TemplateEditor (danh sách ca ở các tệp tương ứng) | Vitest + tích hợp | ✅ |
| **BR-23 (focus lớp phủ + trả focus)** | `ConfirmDialog.test.tsx` focus Cancel + Esc trả trigger; `ImageGallery.test.tsx` “opens the preview dialog and closes it with Escape”; `CascadeSelect.test.tsx` “moves focus to the child after its options load”; **mới** `forms.integration.test.tsx` SelectAsync chọn option ⇒ `document.activeElement` = trigger | Vitest + tích hợp | ✅ |
| **BR-24 (tối + compact + AA)** | `pnpm --filter @ecommerce/ui contrast` = **exit 0** (14/14 sáng + 28/28 tối); Playwright real-browser (`.run/pixel-story-forms-summary.json`): `boundingBox().height` = **36** comfortable / **32** compact cho **6/6** thành phần — `MoneyInput`·`QuantityInput`·`PhoneInput`·`BarcodeInput` (`input.ui-input`) · `SelectAsync` trigger (`.ui-combobox__trigger`) · `DateRange` trigger (`.ui-datepicker__trigger`); ép compact bằng `[data-density=compact]` trên `<html>`. **`axe` contrast (P1 — đã vá lượt 3):** trước 11 node `color-contrast` ở `.ui-form-error-summary__link` (chỉ sáng); sau vá `--danger-on-soft` (`06` §3.7 = 7.60 sáng / 7.37 tối) ⇒ axe real-browser **`color-contrast` về 0** trên 164 lượt (§3) | Playwright + contrast | ✅ |
| **BR-25 (`FileUpload`)** | `FileUpload.test.tsx` 11 ca (chọn không upload, sai loại/quá cỡ/quá số giữ tệp hợp lệ, progress + done, lỗi + thử lại, Delete hàng đang focus, `aria-live`, disabled, type-âm, axe) | Vitest | ✅ |
| **BR-26 (`ImageGallery`)** | `ImageGallery.test.tsx` 10 ca (thứ tự + Badge, `Alt+Arrow` giữ focus, nút biên disabled, cover, xoá có xác nhận, sửa alt, xem lớn + Esc, rỗng + thêm, readOnly); **mới** `forms.integration.test.tsx` Alt+Arrow đổi thứ tự + focus | Vitest + tích hợp | ✅ |
| **BR-27 (`ImportWizard` 5 bước)** | `ImportWizard.test.tsx` 7 ca (quay lại giữ tệp/mapping, lỗi **mọi** dòng + chặn all-or-nothing, double-click commit 1 lần + tách ok/skipped/failed, parse lỗi, chặn khi thiếu trường bắt buộc, Huỷ, type-âm, axe). Story bước > 1 dùng **play** ⇒ ảnh ở **lượt 2** | Vitest; Playwright lượt 2 | ✅ |
| **BR-28 (`Wizard`)** | `Wizard.test.tsx` 12 ca (bước hiện tại + `Bước i/n`, giữ giá trị, focus tiêu đề, `canGoNext=false`, gọi 1 lần khi pending, `stepErrors`, `allowStepClick`, `onSubmit` 1 lần, Huỷ, type-âm); **mới** `forms.integration.test.tsx` giữ dữ liệu qua bước + double-click Hoàn tất 1 lần | Vitest + tích hợp | ✅ |
| **BR-29 (`CascadeSelect`)** | `CascadeSelect.test.tsx` 10 ca (nạp cấp 0, cấp con disabled, cắt cấp sâu, focus cấp con, lỗi + retry, empty, abort request cũ, bỏ phản hồi cũ, hidden input, type-âm); **mới** `forms.integration.test.tsx` đổi tỉnh ⇒ cấp con về `null` + nạp lại | Vitest + tích hợp | ✅ |
| **BR-30 (`TemplateEditor`)** | `TemplateEditor.test.tsx` 10 ca (chèn tại caret, fallback trường đầu, biến lạ, `{{` chưa đóng, preview text + token lạ, ô dữ liệu mẫu chỉ biến đã dùng, `renderPreview`, readOnly, type-âm); **mới** `forms.integration.test.tsx` chèn caret + cảnh báo/lỗi, không `dangerouslySetInnerHTML` | Vitest + tích hợp | ✅ |
| **BR-31 (5 mẫu trang)** | `src/templates/{Tao,Sua,Xoa,NhapExcel,CaiDat}.test.tsx` — cấu trúc §3.6 + story trạng thái + axe sáng/tối mỗi tệp; **mới lượt 2 (Playwright)**: `Tao@1280` = **2 cột + rail 320**, `Tao@1024` = **1 cột**; `CaiDat@1280` = **2 cột + nav 240**, `CaiDat@1024` = **1 cột** (nav → Select); `TemplateEditor` `.ui-template-editor__grid` **2 → 1 cột**; `body.scrollWidth == clientWidth == 1024` cho **Tao/CaiDat/NhapExcel** (3/3) — `.run/pixel-story-forms-summary.json` | Vitest + Playwright | ✅ |
| **BR-32 (story + build)** | Storybook index (đo lại): WP-46 = **66** story pattern + **21** story template (`AllStates`/`FormItem`/`FormErrorSummary`/`useApiErrorToast` là story bổ sung hợp BR-32); `pnpm --filter @ecommerce/ui build-storybook` = **exit 0** (“Storybook build completed successfully”); Playwright chụp **82** story §7.2 (61 pattern + 21 template), 2 lần chạy cùng hash | story + Playwright | ✅ |
| **BR-33 (test + axe)** | **Unit:** `pnpm --filter @ecommerce/ui test` = **749/749** (84 tệp) exit 0; mỗi pattern mới có ca `toHaveNoViolations()` sáng+tối; QA tích hợp **29/29**. **Real-browser axe (82 story × 2 theme = 164 lượt):** lượt 2 có serious **34 lượt / 73 node** (P1); **lượt 3 sau vá `ds` A-01/A-02/A-03 ⇒ critical 0 · serious 0** · moderate **292** · minor **0**. 3 rule P1 đã về **0**: `color-contrast` (link dùng `--danger-on-soft`) · `label-content-name-mismatch` (`DatePicker` aria-label chứa visible text; `Combobox` `aria-labelledby` + span ẩn; `TemplateEditor` bỏ `aria-label`) · `target-size` (`.ui-combobox__clear` 24×24). Moderate chỉ `landmark-one-main`/`page-has-heading-one`/`region` khung iframe Storybook (không phải lỗi component). **P2 còn treo (không hạ chuẩn):** theme tối `Progress` `--action-primary`/`--surface-alt` = **2.28** + nền kéo-qua `[data-dragging]` = **2.55** (<3, 1.4.11) — đo tay `docs/reviews/UI-46-a11y.md` §5.2 (axe không bắt vì dưới ngưỡng/pseudo-state); nợ có chủ `ds`/`ux` trước `WP-47` | Vitest + jest-axe + axe real-browser | ✅ |
| **BR-34 (0 route/API; spread rest)** | WP-46 range `399a2bd^..HEAD`: `git diff --stat … -- apps/admin-web packages/api-client` **rỗng**; chỉ `packages/ui/package.json` (**3** dòng) + `pnpm-lock.yaml` (+117 từ 3 gói) ngoài `packages/ui`; `gen:api` 0 diff (N151). Spread rest: `EmptyState.test.tsx` · `PageSkeleton.test.tsx` “spreads rest attributes onto the root” · `ConfirmDialog.test.tsx` “spreads rest props (data-testid)…” · `PhoneInput.test.tsx` “forwards rest props” | git + script + Vitest | ✅ |
| **BR-35 (ảnh)** | Playwright story: **82** ảnh mới `story-pat-*` (61 pattern + 21 template §7.2), chụp 2 lần (update + verify) cùng hash ⇒ tất định; **0** ảnh route đổi **do sản phẩm**; **1** ảnh route re-baseline do mask `thead` của harness (test-only, `D-364`) — `08-inventory-bill.png`, repo `#8` trôi vì DB dev tích luỹ `InvStockDocuments` (§2, lượt 4); **7** story ngoài §7.2 **không** baseline (`Form/AllStates`; `FormItem/{Default,AllStates}`; `FormErrorSummary/{Default,AllStates}`; `useApiErrorToast/{Default,AllStates}`); play ImportWizard/NhapExcel chụp đúng bước qua `goc` `[data-step=…]` | Playwright story + Playwright route | ✅ |
| **BR-36 (z-index + chuyển động token)** | `grep -REn 'z-index:\s*[0-9]'` trên 20 thư mục WP-46 = **0** (3 hit toàn patterns là `DataTable.css` của WP-45); `transition`/`animation` đọc `var(--motion-*)`/`var(--ease-*)` (`FormErrorSummary.css:26`, `PageSkeleton.css:89,95` `none` dưới reduce, `FileUpload.css:24`); `PageSkeleton.test.tsx` “freezes under prefers-reduced-motion: reduce” | script + Vitest | ✅ |
| **BR-37 (prop bắt buộc ở kiểu TS)** | `pnpm --filter @ecommerce/ui typecheck` (`tsc --noEmit`) = **exit 0** với các ca `@ts-expect-error`: `Form` (thiếu cả hai nhánh), `ConfirmDialog` (title/description/labels), `FileUpload` labels, `ImageGallery` labels + `alt`, `ImportWizard` parseFile/validateRows/onCommit, `Wizard` steps/labels, `CascadeSelect` levels/labels, `TemplateEditor` fields/variables/labels | tsc | ✅ |
| **BR-38 (gói + ngân sách)** | `git diff 399a2bd^..HEAD -- packages/ui/package.json` = **3** dòng: `react-hook-form 7.92.0`, `zod 4.6.7`, `@hookform/resolvers 7.0.9`; `pnpm-lock.yaml` chỉ thêm phần 3 gói; `build` (tsc) **0**; `build-storybook` **0**; WP-46 **0 route** ⇒ baseline `D-361` không đổi | git + tsc + story | ✅ |

## 2. Ảnh (BR-35 — đo lượt 2 + re-baseline lượt 3)

- **Bộ ảnh chuẩn = 82 story §7.2** (61 pattern + 21 mẫu trang) → `__screenshots__/story-pat-<slug>.png`
  (slug = story id thay `--` bằng `-`). Sáng + comfortable, 1440×900, dsf 1, `animations: disabled`, fullPage, `maxDiffPixelRatio 0.001`.
- **Lượt 2:** `--update-snapshots` → **95/95 pass** (3,7 phút) ghi **82** ảnh; chạy lại **không** `--update` → **95/95 pass** (exit **0**) ⇒ tất định.
- **Lượt 3 (sau vá P1):** rebuild Storybook rồi re-baseline — **5** ảnh đổi **thật** (byte/hash khác; 77 ảnh còn lại byte-identical):
  1. `story-pat-patterns-form-validation-errors.png` · 2. `story-pat-patterns-form-server-field-errors.png` · 3. `story-pat-patterns-selectasync-multiple.png` ·
  4. `story-pat-templates-crud-tao-server-error.png` · 5. `story-pat-templates-crud-tao-validation-error.png`.
  Nguyên nhân: 4 nhóm Form/Tao đổi màu link tóm tắt lỗi (`--link-text` → `--danger-on-soft`, A-01); `SelectAsync Multiple` đổi nút clear 20→24 (A-03).
  `DatePicker`/`TemplateEditor`/`Combobox` nhãn là thay đổi DOM-only (không đổi pixel). Verify lại **không** `--update` → **95/95 pass** (exit **0**).
- **Không đổi ảnh ngoài danh sách:** `git status --porcelain apps/admin-web/e2e/visual/__screenshots__ | grep -v 'story-pat-'` **rỗng** ⇒
  **0** ảnh route / `story-*` / `story-prim-*` cũ bị sửa (đúng BR-34/§7.1 “0 route đổi”); **82** ảnh forms đều `??` `story-pat-`.
- **7 story WP-46 ngoài §7.2 KHÔNG đưa vào baseline** (theo lệnh `U46-3`): `Patterns/Form/AllStates`;
  `Patterns/FormItem/{Default,AllStates}`; `Patterns/FormErrorSummary/{Default,AllStates}`; `Patterns/useApiErrorToast/{Default,AllStates}`.
- **Story có play function:** `ImportWizard` (`MapColumns`/`PreviewErrors`/`Confirm`/`Result`) và `NhapExcel`
  (`MapColumns`/`PreviewErrors`/`Result`) — Storybook **chạy play trong iframe tĩnh**; `goc` = `[data-step="map|preview|confirm|result"]`
  chứng minh ảnh đúng bước (không phải bước Upload). Play chạy **thật** — không bịa ảnh, không sửa story.
- `ConfirmDialog` Default/RequireTyped/Error khởi đầu đóng sau nút trigger ⇒ harness bấm nút (`goc` `.ui-confirm-dialog`) để ảnh đúng trạng thái dialog §7.2.
- **Lượt 4 (`N153` / `U46-4` — `D-364`, ảnh route dự kiến đổi):**
  - **`08-inventory-bill.png`** — ảnh route **DUY NHẤT** re-baseline ở `N153`, **do harness** (mask `main table thead`,
    test-only) vì DB dev tích luỹ `InvStockDocuments` làm bảng auto-layout trôi; **không phải** thay đổi UI do `WP-46`,
    **0** route đổi. Mask thêm đúng một dòng cho ca `#8` (`apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`), cùng cơ chế
    `D-338` của `#4`/`#6`/`#13`/`#24`; `support/manhinh.ts`, ngưỡng `0.001`, `fullPage`, danh sách ca **không** đổi.
  - **Bằng chứng `D-364` ①(3):** 2 lượt sạch **lọc ca `#8`** (không `--update`) = **1 passed/lượt**
    (27,1 s và 25,0 s, đo trên DB dev có `InvStockDocuments` tích luỹ); **giữa 2 lượt** chạy **1 lượt E2E đầy đủ**
    `tools/e2e.ps1` = **8/8 luồng xanh** (53,5 s; có chạy `03-nhap-kho.spec.ts`); sau đó
    `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` **đúng 1 lượt** trên worktree sạch = **exit 0 · 26/26 bước ·
    1.134,8 s** (bước 25 E2E **8/8** · bước 26 visual **58 passed**, 3,1 m — **toàn bộ suite**, không chỉ ca `#8`).
    Không sinh lại ảnh trần, không đổi ngưỡng/bỏ ca.
  - **Kiểm ảnh:** `git status --porcelain apps/admin-web/e2e/visual/__screenshots__/` = **đúng 1** tệp `08-inventory-bill.png`;
    cặp ảnh xác nhận chrome/tiêu đề/tab/bộ lọc giống hệt, khác biệt chỉ ở **hàng tiêu đề bảng bị ẩn**
    (mask `thead`). Nếu còn lệch > ngưỡng ở vùng **khác** `thead`/tab ⇒ **dừng, báo `blocked`** (đúng `D-338` ④), **không** thêm mask.

## 3. axe (BR-33 — unit + real-browser; lượt 3 sau vá P1)

- **Lớp unit (giữ nguyên):** 20 tệp `.test.tsx` pattern mới + 5 tệp test template đều có ca `toHaveNoViolations()` cho **sáng + tối**;
  nằm trong **749/749** pass. Khẳng định là “no violations” ở jsdom (jsdom **không** đo `color-contrast`).
- **Lớp real-browser (lượt 3 — `e2e/visual/.run/axe-story-forms-summary.json`):** **82 story × 2 theme = 164 lượt** (axe-core 4.14.1, Chromium thật,
  `data-theme=light|dark`, build Storybook chứa vá `ds`). Tổng (đếm theo **lượt/rule**, `node` trong ngoặc):

| Mức | Lượt | Node | Rule (node) | Kết luận |
|---|---|---|---|---|
| **critical** | **0** | 0 | — | đạt |
| **serious** | **0** | **0** | — (lượt 2 có 34 lượt/73 node: `color-contrast` 11 · `label-content-name-mismatch` 60 · `target-size` 2 → **đã vá hết**) | **đạt** |
| moderate | 292 | 412 | `landmark-one-main` 108 · `page-has-heading-one` 108 · `region` 196 | khung iframe Storybook (không phải lỗi component — cho phép) |
| minor | 0 | 0 | — | đạt |

- **3 nhóm serious lượt 2 → 0 sau vá `ds` (A-01/A-02/A-03):**
  1. `color-contrast` 11 node `.ui-form-error-summary__link` (chỉ sáng) ⇒ link nay dùng `--danger-on-soft` (`06` §3.7 = 7.60 sáng / 7.37 tối), **0 node**.
  2. `label-content-name-mismatch` 60 node ⇒ `DatePicker` accessible name chứa visible text; `Combobox` `aria-labelledby` + span ẩn; `TemplateEditor` bỏ `aria-label` chèn biến, **0 node**.
  3. `target-size` 2 node `.ui-combobox__clear` 20×20 ⇒ nâng **24×24** (2.5.8), **0 node**.
- **Vòng vá đã qua:** P1 A-01/A-02/A-03 **qua** (axe critical 0 · serious 0). **Còn lại (nợ có chủ, KHÔNG PASS):**
  **P2** A-04 `Progress` tối `--action-primary`/`--surface-alt` = **2.28** · A-05 drag-over tối `--action-primary`/`--primary-soft` = **2.55**
  (<3, 1.4.11 — đo tay `docs/reviews/UI-46-a11y.md` §5.2; thuộc `ds`/`ux` vá token, có thể cần `D-xx`, **trước `WP-47`**).
  **P3** A-06…A-10 (khoảng trống bằng chứng bàn phím `user-event`, `SelectTrigger` Radix, `chip-remove` 18×18, moderate harness, vitest không nạp token).
- **Kết luận:** BR-33 `axe 0 serious/critical` **ĐẠT** ở real-browser (164 lượt) ⇒ **✅**; P2 còn treo **không** bị tính là PASS — `ds`/`ux` xử lý trước `WP-47`.
  **Không** hạ cổng, **không** sửa `packages/ui/src/**` (Q7).

## 4. Pixel / màn hẹp (BR-24 · BR-31 — đo lượt 2, `.run/pixel-story-forms-summary.json`)

- **BR-24 — chiều cao control thật (`boundingBox().height`, Chromium, KHÔNG jsdom):**

| Thành phần | Selector | comfortable | compact |
|---|---|---|---|
| `MoneyInput` | `.ui-money-input input.ui-input` | **36** | **32** |
| `QuantityInput` | `.ui-quantity-input input.ui-input` | **36** | **32** |
| `PhoneInput` | `.ui-phone-input input.ui-input` | **36** | **32** |
| `BarcodeInput` | `.ui-barcode-input input.ui-input` | **36** | **32** |
| `SelectAsync` trigger | `.ui-select-async .ui-combobox__trigger` | **36** | **32** |
| `DateRange` trigger | `.ui-date-range .ui-datepicker__trigger` | **36** | **32** |

  compact ép bằng `[data-density="compact"]` trên `<html>` (token `--control-h` 36→32). **6/6 đúng.**
- **BR-31 — bố cục 2 cột → 1 cột (đo `getComputedStyle().gridTemplateColumns` + `boundingBox`):**
  `Tao@1280` = **2 cột + rail 320** / `Tao@1024` = **1 cột** (rail về full);
  `CaiDat@1280` = **2 cột + nav 240** / `CaiDat@1024` = **1 cột** (nav thay bằng `Select`);
  `TemplateEditor@1280` = **2 cột** / `@1024` = **1 cột** (media query `max-width:1024px`).
- **BR-31 — màn hẹp 1024×800 không tràn:** `body.scrollWidth == clientWidth == 1024` và `documentElement` tương tự cho
  `Templates/CRUD/Tao`, `Templates/CaiDat`, `Templates/NhapExcel` → **3/3 đạt**.
- **BR-21 — ARIA lỗi field (story `Patterns/Form ValidationErrors`, DOM thật):** **2** ô `aria-invalid="true"`; mọi `aria-describedby`
  trỏ phần tử lỗi **tồn tại** (`ui-form-item-code-error`, `ui-form-item-unitPrice-error`) ⇒ `describedByResolved=true`; có `role="alert"`.

## 5. Số ca, lệnh chạy & tệp thay đổi

| # | Việc | Lệnh | Kết quả |
|---|---|---|---|
| 1 | Unit UI | `pnpm --filter @ecommerce/ui test` | **749/749 passed** (84 tệp) — exit **0** (~167 s) |
| 2 | Tích hợp QA | `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts` | **29/29 passed** (2 tệp) — exit **0** (~8 s) |
| 3 | Typecheck | `pnpm --filter @ecommerce/ui typecheck` | exit **0** (`tsc --noEmit`) |
| 4 | Lint | `pnpm --filter @ecommerce/ui lint` | exit **0** (0 error · 0 warning; `eslint src --max-warnings=0`) |
| 5 | Storybook | `pnpm --filter @ecommerce/ui build-storybook` | exit **0**; index WP-46 = 66 pattern + 21 template (lượt 2); **lượt 3 rebuild chứa vá** (`danger-on-soft`, clear 24×24) |
| 6 | Contrast | `pnpm --filter @ecommerce/ui contrast` | exit **0** — **14/14** sáng · **28/28** tối (4 WARN E2–E5 nợ cũ; đo lượt 1) |
| 7 | Playwright story (`--update`) | `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts forms --update-snapshots` | **95/95 passed** (3,7 phút) — re-baseline **5** ảnh thật đổi (lượt 3) |
| 8 | Playwright story (verify) | `pnpm exec playwright test -c e2e/visual/playwright.story.config.ts forms` | **95/95 passed** (3,5 phút) — exit **0**, 0 ảnh đỏ (tất định) |
| 8b | axe real-browser | (trong lần chạy forms trên) `.run/axe-story-forms-summary.json` | **164 lượt: critical 0 · serious 0** · moderate 292 · minor 0 (lượt 3) |
| 9 | Script BR | `find`/`grep`/`rg` theo §1.4 | 33 thư mục · 19 export · hex **0** · `--nh-` **0** · alias **0** · i18n code **0** · import cấm WP-46 **0** · z-index WP-46 **0** |
| 10 | Phạm vi | `git diff --stat 399a2bd^..HEAD -- apps/admin-web packages/api-client` | **rỗng**; `packages/ui/package.json` đúng **3** dòng |
| 11 | Ảnh route | `git status --porcelain apps/admin-web/e2e/visual/__screenshots__ \| grep -v 'story-pat-'` | **rỗng** (0 ảnh route/story cũ đổi); **82** dòng `??` mới đều `story-pat-` |
| 12 | Checker testplan | `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-46-testplan.md -Srs docs/ui/06-form-trang-thai.md` | **exit 1 — chỉ vì `D-334`** (checker tìm `## 1.`, SRS dùng `## §1.`); ORCH kiểm tay như WP-44/45 |

- **Số ca theo tầng:** Vitest `src/**` **749** (84 tệp) · Vitest tích hợp QA **29** (2 tệp: 9 cũ + 20 mới) ·
  **Playwright story `forms.spec.ts` 95 ca** (82 ảnh+axe + 6 control + 3 layout + 3 narrow + 1 aria) · **axe real-browser 164 lượt** (82×2 theme).
- **Tệp QA thay đổi (lượt 2 + lượt 3):** `?? apps/admin-web/e2e/visual/specs-story/forms.spec.ts` · `?? apps/admin-web/e2e/visual/__screenshots__/story-pat-*.png` (**82**; lượt 3 re-baseline **5** ảnh trong đó) ·
  `apps/admin-web/e2e/visual/.run/axe-story-forms-summary.json` · `apps/admin-web/e2e/visual/.run/pixel-story-forms-summary.json` (báo cáo, gitignored) · `M docs/tests/UI-46-testplan.md`.
  **Không** đổi `packages/ui/src/**` (vá A-01/A-02/A-03 do `ds`), `apps/admin-web/**` (trừ `e2e/**`), `packages/api-client/**`, `docs/ui/**`.

## 6. Câu hỏi mở / nợ chuyển (ghi nhận — không tự sửa)

1. **BR-01 lệch tài liệu:** SRS ghi `30`/“17 thư mục mới”; thực tế **33** thư mục (**20** của WP-46). Đề nghị `docrev`/`rev` vá 1 dòng §1.4 (P3).
2. **`ImportWizard.fileLabels`** là prop **bắt buộc** ngoài bảng §6.4 (tái dùng `FileUpload` bước 1) + pass-through `accept`/`maxSizeBytes` — `docrev`/`rev` đối chiếu.
3. **Nhãn optional ngoài §5.1** (0 chuỗi trong gói): `FileUpload` `selected/done/removeLabel`; `CascadeSelect` `clear/searchPlaceholder`;
   `ImageGallery` `close` bắt buộc + `onAdd`; `Wizard`/`ImportWizard` `parsing/validating/committing/selectColumn/rowColumn/statusColumn/rowStatus/stepOf`
   — đề nghị `docrev` chốt bổ sung hợp đồng.
4. **`§3.5.3` cảnh báo trùng cột nguồn** (2 trường đích cùng cột) **chưa dựng** — không có nhãn §5.1; giữ `openQuestions` của `ds`.
5. **`TemplateEditor.labels.unknown`** đang là `(string)` (nối `", "`); muốn `(string[])` ⇒ đổi 1 dòng kiểu — `rev` quyết.
6. **`CascadeSelect.name`** sinh `input type=hidden` `${name}[i]`/cấp (Radix `Select` không sinh cho đa cấp) — `rev` xác nhận quy ước app/BE.
7. **`D-334`:** checker testplan không đọc heading `## §1.` của SRS ⇒ `-Kind testplan` vẫn exit 1; ORCH kiểm tay (nợ người sửa cổng).
8. **`D-335`:** `pnpm build` admin-web **EPERM** `.next/standalone` trên Windows; **`D-339`:** `kiem-tat-ca` trên checkout chính đỏ `Y1` do CRLF
   (đo bằng worktree sạch trong N151). Không hạ cổng để xanh.
9. **Lượt 2 — ĐÃ XONG:** harness Playwright story `forms.spec.ts` (95 ca): 82 ảnh `story-pat-*` (BR-35 ✅), axe 2 theme real-browser
   (164 lượt), pixel control **36/32** + 2 cột→1 cột @1024 (BR-24/BR-31 ✅), play story `ImportWizard`/`NhapExcel` chụp đúng bước.
10. **`axe` real-browser P1 — ĐÃ VÁ (BR-33 ✅, lượt 3):** lượt 2 có 34 lượt serious / 73 node —
    `color-contrast` 11 node (`.ui-form-error-summary__link`, sáng) · `label-content-name-mismatch` 60 node (`DatePicker`/`CascadeSelect`
    trigger + `TemplateEditor` nút “Chèn biến …”) · `target-size` 2 node (`.ui-combobox__clear`). Vòng vá `ds` A-01/A-02/A-03 (tệp chưa commit)
    ⇒ chạy lại `playwright ... forms` + rebuild Storybook = **serious 0 · critical 0** trên 164 lượt. **P2 còn treo** (A-04 `Progress` tối 2.28 ·
    A-05 drag-over tối 2.55) thuộc `ds`/`ux` vá token trước `WP-47` — **không** hạ chuẩn, **không** đánh PASS cho P2.
11. **§7.2 liệt kê 82 story, vé ghi “84”:** bảng thật **82** (61 pattern + 21 template). Đề nghị `docrev` sửa số trong vé/handover (P3).
12. **Lượt 3 — ĐÃ XONG (vòng kiểm lại sau vá P1):** rebuild Storybook từ vá `ds` (chưa commit) ⇒ axe **164 lượt serious 0/critical 0**;
    re-baseline **5** ảnh thật đổi (`form--validation-errors`, `form--server-field-errors`, `selectasync--multiple`, `templates-crud-tao--{server,validation}-error`),
    **77** ảnh còn lại byte-identical; verify **95/95 exit 0**; Vitest **749/749** + QA **29/29**. `DatePicker`/`Combobox`/`TemplateEditor` đổi nhãn là DOM-only, không đổi pixel.

## Negative control

Chạy thật trên tệp nguồn **đã commit** của WP-46, test đích là bộ tích hợp QA (29 ca). Mỗi dòng: đột biến **đỏ** → khôi phục → **xanh**;
sau mỗi lượt script tự `git status` xác nhận tệp đích về nguyên trạng.

| Ngay | Ma | Tep:dong | Dot bien | Lenh test | Bang chung |
|---|---|---|---|---|---|
| 2026-12-01 | NC-U46-1 | packages/ui/src/lib/api-failure.ts:106 | ABP: doc 'member' thay 'members' => mat fieldErrors | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-U46-2 | packages/ui/src/patterns/Form/Form.tsx:137 | bo guard single-flight cua Form => onValid goi 3 lan | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-U46-3 | packages/ui/src/patterns/MoneyInput/MoneyInput.tsx:124 | MoneyInput nhan nhom le 1 chu so (1.470,5) thay vi chan phan le | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |
| 2026-12-01 | NC-U46-4 | packages/ui/src/patterns/BarcodeInput/BarcodeInput.tsx:99 | BarcodeInput chan ca Enter rong => form khong submit | pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts | exit 1 (do) -> khoi phuc -> exit 0 (xanh) |

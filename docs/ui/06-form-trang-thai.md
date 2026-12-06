# UI-46 — Form kit, trạng thái trang và mẫu trang CRUD

- **Mã:** `UI-46` · **Trạng thái:** `Draft` (chờ `docrev` `DOC-OK` — `ui-pipeline` §1.4)
- **Ngày:** 01/12/2026 · **Người soạn:** vai `ux` (phiên N149, nhánh `feat/ui-wp46-form`, hàng `U46-1`, chuỗi `ui-1`)
- **Nguồn:** `D-327` (hướng thẩm mỹ + chuỗi `ui-1`) · **`D-329`** (ghim `react-hook-form 7.92.0`, `zod 4.6.7`,
  `@hookform/resolvers 7.0.9` cho `WP-46`; tệp này **không** ghim lại) · `D-347` (định dạng tiền/ngày theo locale; `vi` giữ dấu chấm)
  · `D-348`…`D-357` (cách đọc token/primitive/nhãn) · `D-359`/`D-360`/`D-361` (pattern bảng, đo, cổng ngân sách bundle) ·
  token [`02-token.md`](02-token.md) §3.3 §3.10 §3.11 §6 · primitive [`04-primitive.md`](04-primitive.md) §3.1 §3.2.3 §3.2.9 §3.3
  và [`04b-primitive-bo-sung.md`](04b-primitive-bo-sung.md) §1.2 §3 (Steps/Progress/Dialog/AlertDialog/Alert) ·
  pattern [`05-bang-loc.md`](05-bang-loc.md) §1.4 §3.9 §5.1 §6.14 §7 · i18n [`03-i18n.md`](03-i18n.md) §3.2 §5.1 §5.3 §6.1 ·
  kiến trúc [`01-kien-truc-ui.md`](01-kien-truc-ui.md) §3 §4.5 §5.1 §6.4.5 §10.2 §12 §13 · danh mục
  [`00b-danh-muc-thanh-phan.md`](00b-danh-muc-thanh-phan.md) §1.2 §1.3 · số đo Nhanh
  [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2.2 §4.2b ·
  [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §3.1 §3.2 §6.1 §6.2 §6.3 §9 ·
  luật FE [`nextjs-admin-rules`](../../.claude/skills/nextjs-admin-rules/SKILL.md) F4–F9, U2–U4 ·
  đặc tả nghiệp vụ `cat-003`, `rec-003`, `chn-001`, `sign-001`, `addr-001/003/004`, `not-001` (`docs/features/**`).
- **Đặc tả, không phải mã.** Phiên N149 **0 tệp code đổi**. Mọi `file:dòng` đã `Read`/`codegraph_explore` trên cây làm việc 01/12/2026.
- **Phạm vi dựng:** `U46-2` (form kit lõi + trạng thái) và `U46-2b` (phần bổ sung + 5 mẫu trang); `qa`/`a11y`/`rev` kiểm ở `U46-3`;
  `U46-4` vận hành. **`WP-46` không chuyển route nào.**
- **Bản ghim gói:** `D-329` đã chốt 3 gói form. Tệp này **không** đề xuất gói nào khác; mọi nhu cầu thêm gói (parser tệp, thư viện soạn thảo,
  kéo-thả) ghi ở §8, **không** tự nhận.
- **Ranh giới gói:** `packages/ui` **0** chuỗi nghiệp vụ, **0** gọi API, **0** import `@/`, `@ecommerce/api-client`, `next-intl`
  (`01` §3.1 §5.1). `SelectAsync`/`CascadeSelect`/`ImportWizard`/`FileUpload` nhận **dữ liệu và hàm** qua props.
- **Hợp đồng lỗi field (§1 BR-09) đọc đúng hiện trạng:** vé `U46-1` ghi “`problem+json details[].field`”, nhưng `Read`
  `apps/admin-web/lib/api-error.ts` ngày 01/12/2026 cho thấy Host **chưa** trả `details[]` dạng mảng: envelope ABP là
  `{ error: { code, message, details: string, validationErrors: [{ message, members[] }] } }`, và ASP.NET `[ApiController]` trả
  `{ errors: { "Property": ["…"] } }`. Đặc tả này **không** nhận Host đã trả chuẩn; nó nêu **hợp đồng đích** + **đường tương thích**
  và chỉ rõ phần nào là việc của app/arch/BE (§3.2.4, §8 AQ3).

Cách đọc: mọi số đo Nhanh ghi kèm nguồn; số chưa đo ghi **“chưa đo”**, không suy đoán. Màu trong §3–§6 chỉ dẫn token `var(--…)`.
Tỉ lệ tương phản lấy từ bảng đã đo của [`02-token.md`](02-token.md) §2.1/§3.10; cặp chưa có trong bảng ghi “cần `a11y` đo ở `U46-3`”.

---

## §1. Mục tiêu, phạm vi & tiêu chí chấp nhận

### 1.1 Mục tiêu

1. Dựng **form kit T2** đủ để các form nghiệp vụ `WP-47…WP-50` không tự viết lại ô nhập/lỗi/chống bấm lặp: RHF + Zod một schema,
   `FormItem` nối lỗi field (client **và** server), 6 ô nhập chuyên biệt (tiền, số lượng, mã vạch, điện thoại, khoảng ngày, chọn bất đồng bộ).
2. Dựng **bộ trạng thái trang** dùng chung: `EmptyState` (rỗng), `ErrorState` (lỗi + thử lại), `PageSkeleton` (tải theo trang),
   `ConfirmDialog` (xác nhận phá huỷ), `ApiError → Toast` — để “rỗng ≠ lỗi ≠ đang tải” (`ui-pipeline` X3, `nextjs-admin-rules` F6).
3. Dựng **6 pattern bổ sung** mà `00b` §1.2 xếp vào `WP-46`: tệp/ảnh, nhập Excel nhiều bước, wizard nhiều bước, chọn phân cấp địa chỉ,
   soạn mẫu có biến. **Mặc định bản không thư viện** (textarea + chèn biến; đổi thứ tự ảnh bằng nút/phím).
4. Dựng **5 mẫu trang** (`Templates/CRUD/Tao`, `Sua`, `Xoa`, `Templates/NhapExcel`, `Templates/CaiDat`) làm khuôn cho `WP-47…WP-50`.
5. Đo được: mỗi component có story sáng/tối/compact + test Vitest + axe 0; 0 đổi route/URL/`data-testid`/API; 0 gói mới ngoài `D-329`;
   mọi nhãn qua props (`D-353`).

### 1.2 Trong phạm vi — đúng 17 thư mục pattern + 5 mẫu trang

**`U46-2` — form kit lõi + trạng thái (11 thư mục, 15 thành phần):**

| # | Thành phần | Loại | Dùng ở |
|---|---|---|---|
| 1 | `Form` (+ `FormProvider`) | component | mọi form nghiệp vụ; `Templates/CRUD/Tao`, `Sua` |
| 2 | `FormItem` (RHF-aware, bọc primitive `FormField`) | component | thay cặp `FormField` + `register` thủ công |
| 3 | `FormErrorSummary` | component | tóm tắt lỗi đầu form (`role="alert"`) |
| 4 | `applyFieldErrors` | hàm thuần | gắn lỗi server vào RHF theo `name` |
| 5 | `normalizeApiFailure` | hàm thuần | chuẩn hoá `problem+json`/ABP/ASP.NET (§3.2.4) |
| 6 | `MoneyInput` | component | giá nhập/bán, chiết khấu, thanh toán |
| 7 | `QuantityInput` | component | dòng phiếu kho, giỏ POS, kiểm kho, cân đo |
| 8 | `BarcodeInput` | component | POS, form sản phẩm, nhập nhanh theo mã vạch |
| 9 | `PhoneInput` | component | khách hàng, nhân viên, người nhận |
| 10 | `DateRange` | component | `FilterBar` (`05` §1.2 #4), báo cáo, lọc chứng từ |
| 11 | `SelectAsync` | component | chọn SP/KH/NCC/NV khi danh sách lớn (gọi BFF do app cấp) |
| 12 | `EmptyState` | component | danh sách rỗng, sổ địa chỉ rỗng, kết quả tìm rỗng |
| 13 | `ErrorState` | component | tải lỗi trang/khối, có thử lại |
| 14 | `PageSkeleton` | component | danh sách/chi tiết/form/dashboard khi tải |
| 15 | `ConfirmDialog` | component | xoá, huỷ, duyệt lô (gõ tên để xác nhận) |
| — | `useApiErrorToast` | hook | `ApiError` → `Toast` (không dùng cho lỗi field) |

**`U46-2b` — phần bổ sung (6 thư mục) + 5 mẫu trang:**

| # | Thành phần | Nguồn nghiệp vụ |
|---|---|---|
| 16 | `FileUpload` (Dropzone) | ảnh SP/biến thể (`cat-003`), chứng từ đính kèm |
| 17 | `ImageGallery` | `cat-003` (nhiều ảnh, ảnh đại diện, đổi thứ tự) |
| 18 | `ImportWizard` | đối soát COD (`rec-003`), nhập SP/IMEI, mã địa chỉ (`addr-002`) |
| 19 | `Wizard` (+ `WizardStep`) | kết nối sàn (`chn-001`), ký 2 bước (`sign-001`), phát hành HĐĐT |
| 20 | `CascadeSelect` | địa chỉ 2 cấp Tỉnh → Phường/Xã (`addr-001/003/004`) |
| 21 | `TemplateEditor` | mẫu thông báo (`not-001`), mẫu in (`04` §5 #18) |
| 22 | `Templates/CRUD/Tao` | `00b` §1.3 |
| 23 | `Templates/CRUD/Sua` | `00b` §1.3 |
| 24 | `Templates/CRUD/Xoa` | `00b` §1.3 |
| 25 | `Templates/NhapExcel` | `00b` §1.3 |
| 26 | `Templates/CaiDat` | `00b` §1.3 |

Cấu trúc: `packages/ui/src/patterns/<Tên>/<Tên>.tsx` + `.css` + `.stories.tsx` + `.test.tsx` (colocate — `01` §4.5);
mẫu trang là **story** `packages/ui/stories/Templates/{CRUD/Tao,CRUD/Sua,CRUD/Xoa,NhapExcel,CaiDat}.stories.tsx`
(không export component mới — cùng khuôn `05` §6.13), test đặt `packages/ui/src/templates/{Tao,Sua,Xoa,NhapExcel,CaiDat}.test.tsx`.
Xuất qua **một** điểm `packages/ui/src/index.ts` (`04` BR-23).

### 1.3 Ngoài phạm vi

- `AppShell`, `Topbar`, `Sidebar`, `CommandPalette`, `PermissionGate`, skip-link — `WP-47`.
- Màn nghiệp vụ cụ thể (sản phẩm, phiếu kho, đơn, POS…) — `WP-47…WP-50`. Tệp này **không** chuyển `BillForm`, `CareForm`,
  `SegmentForm`, `TemplateForm`, `TemplateVersionEditor`, `PromotionForm`, `app/login/page.tsx`; chúng chỉ là **bằng chứng hiện trạng**
  cho §2/§3.
- `DataTable`/`FilterBar`/`PageHeader`/`PageTabs`/`EditableGrid` — `WP-45` đã dựng; `WP-46` **dùng lại**, không sửa.
- Thư viện soạn thảo rich-text, kéo-thả ảnh, parser Excel/CSV, uploader, date library, chart — **không** thêm ở `WP-46` (§8 AQ4).
- Token mới: **0** (chỉ dùng whitelist `04` §3.1 + S3/S4/S5 `02`).
- Không đổi hướng thẩm mỹ: nút chính `--action-primary`, link/tab `--link-text`, Inter 14px, Phosphor.
- Không bật theme tối app-wide (`D-344` P2-#1).

### 1.4 Tiêu chí chấp nhận (BR)

Mỗi BR kiểm được bằng **lệnh chạy** hoặc **một thao tác cụ thể**. Lệnh dùng Git Bash, chạy từ gốc repo. Các lệnh kiểm
`packages/ui/src/patterns/**` chỉ có nghĩa **sau khi** `U46-2`/`U46-2b` dựng xong (thư mục chưa tồn tại ở `U46-1`).
Số BR: **38**. Danh mục để đối chiếu máy (mỗi mã dưới đây có mục tương ứng ngay sau):
**BR-01** · **BR-02** · **BR-03** · **BR-04** · **BR-05** · **BR-06** · **BR-07** · **BR-08** · **BR-09** · **BR-10** ·
**BR-11** · **BR-12** · **BR-13** · **BR-14** · **BR-15** · **BR-16** · **BR-17** · **BR-18** · **BR-19** · **BR-20** ·
**BR-21** · **BR-22** · **BR-23** · **BR-24** · **BR-25** · **BR-26** · **BR-27** · **BR-28** · **BR-29** · **BR-30** ·
**BR-31** · **BR-32** · **BR-33** · **BR-34** · **BR-35** · **BR-36** · **BR-37** · **BR-38**.

- **BR-01 (Phạm vi 17 thư mục + 5 mẫu trang).** Đúng 17 thư mục pattern mới (11 ở §1.2 lõi + 6 ở `U46-2b`) và đúng 5 story mẫu trang;
  không component/pattern ngoài danh sách. Kiểm:
  ```bash
  find packages/ui/src/patterns -mindepth 1 -maxdepth 1 -type d | wc -l   # = 30 sau U46-2b (13 của WP-45 + 17)
  for n in Form FormItem FormErrorSummary MoneyInput QuantityInput BarcodeInput PhoneInput DateRange SelectAsync \
           EmptyState ErrorState PageSkeleton ConfirmDialog FileUpload ImageGallery ImportWizard Wizard CascadeSelect TemplateEditor; do
    grep -q "\b$n\b" packages/ui/src/index.ts || { echo "thiếu export $n"; exit 1; }
  done
  ls packages/ui/stories/Templates/CRUD/Tao.stories.tsx packages/ui/stories/Templates/CRUD/Sua.stories.tsx \
     packages/ui/stories/Templates/CRUD/Xoa.stories.tsx packages/ui/stories/Templates/NhapExcel.stories.tsx \
     packages/ui/stories/Templates/CaiDat.stories.tsx
  ```
  Kỳ vọng: `30`, vòng lặp không in gì, `ls` exit 0. Số tệp story/test **không** dùng làm oracle phạm vi (mỗi thư mục vẫn phải có ≥ 1).
- **BR-02 (0 hex/rgb ngoài token).** Ngoài `packages/ui/src/tokens/` **0** màu hex/rgb/rgba trong mọi `.ts/.tsx/.css` mới của pattern:
  ```bash
  grep -REn '#[0-9a-fA-F]{3,8}|rgba?\(' packages/ui/src/patterns \
    --include='*.ts' --include='*.tsx' --include='*.css' | grep -v '/tokens/' | wc -l   # = 0
  ```
  Negative control (`U46-3`): thêm `color:#ff0000` vào `MoneyInput.css` ⇒ lệnh trên `> 0` ⇒ **đỏ**.
- **BR-03 (Chỉ token ngữ nghĩa).** Pattern mới **0** `var(--nh-*)`; **0** alias legacy thật (`--primary*`, `--success-hover`,
  `--success-active`, `--bg-*`, `--sidebar-*`, `--topbar-bg`). Được dùng token ngữ nghĩa công khai (`--success`/`--warning`/`--danger`/
  `--info`/`--secondary`/`--topbar-text`) cho chữ/viền/icon theo `02` §6 và `D-348`:
  ```bash
  grep -R "var(--nh-" packages/ui/src/patterns | wc -l                                                        # = 0
  grep -RE "var\(--(primary|primary-hover|primary-active|success-hover|success-active|bg-app|bg-surface|bg-subtle|sidebar-bg|sidebar-text|topbar-bg)\)" \
    packages/ui/src/patterns | wc -l                                                                          # = 0
  ```
- **BR-04 (i18n — 0 chuỗi vi, 0 `next-intl`).** Pattern mới **0** chuỗi hiển thị tiếng Việt (trừ `*.stories.tsx`/`*.test.tsx`) và **0**
  import `next-intl`/`useTranslations`/`useLocale`; mọi nhãn qua object `labels` (`D-353`), prop nội dung/ARIA của một instance là prop rời:
  ```bash
  rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src/patterns -g '*.tsx' -g '*.ts' \
     -g '!*.stories.tsx' -g '!*.test.tsx' -g '!*.test.ts'    # sau lọc comment = 0
  rg -n 'next-intl|useTranslations|useLocale' packages/ui/src/patterns   # 0
  ```
- **BR-05 (Ranh giới gói — 0 API, 0 phụ thuộc app).** Trong `packages/ui/src/patterns/**` mới: **0** import `@/`, `@ecommerce/api-client`,
  `next/*`, `nuqs`; **0** `fetch(`/`XMLHttpRequest`/`localStorage` trực tiếp (storage/network đi qua props); `SelectAsync`, `CascadeSelect`,
  `ImportWizard`, `FileUpload` chỉ gọi hàm do bên gọi truyền. Kiểm:
  ```bash
  grep -RIn --include='*.ts' --include='*.tsx' -E 'from "(@/|@ecommerce/api-client|next/|nuqs)|fetch\(|XMLHttpRequest|localStorage' \
    packages/ui/src/patterns | wc -l   # = 0
  ```
  `pnpm --filter @ecommerce/ui lint` exit 0 (đã chặn `@/`, `next-intl` ở `eslint.config.mjs`).
- **BR-06 (RHF + Zod — một schema, một `zodResolver`).** `Form` dùng `useForm` + `zodResolver` từ `@hookform/resolvers/zod`; `onValid(values)`
  nhận **giá trị đã parse** (sau `.transform`), `onInvalid` tuỳ chọn. **Bắt buộc ở kiểu TS theo nhánh:** nhánh (b)
  `schema` + `defaultValues` — thiếu `schema` ⇒ `tsc` đỏ; nhánh (a) `form` — app tự cấu hình `resolver` trong `useForm`, `Form`
  **không** nhận `schema` (đúng union §6.1, cần cho `Wizard`/BR-28). Không tự định nghĩa lại kiểu dữ liệu; không validate bằng tay
  trong component. Kiểm: Vitest dựng `Form` nhánh (b) với schema có `.transform((v) => Number(v))` ⇒ `onValid` nhận `number`;
  `tsc` âm khi **nhánh (b)** thiếu `schema`; nhánh (a) biên dịch được **không** có `schema`; `axe` 0.
- **BR-07 (Hai lớp validate — cùng schema client + server action).** Đặc tả **bắt buộc**: app dùng **cùng** schema ở client — nhánh (a)
  `useForm({ resolver: zodResolver(schema) })`, nhánh (b) truyền `schema` + `defaultValues` cho `Form` — và ở server action
  (`schema.safeParse` trước khi gọi API); schema sống **ở app** (không ở gói — §8 AQ1). `Form`
  **không** gọi server; **không** tự đổi dữ liệu trước khi validate. Kiểm: test `onValid` chỉ chạy khi parse thành công;
  `onInvalid` không chạy `onSubmit`; story `ValidationErrors` chứng minh không có request (không có trong gói).
- **BR-08 (Lỗi client — chặn gửi, focus, tóm tắt).** Submit khi `schema` fail ⇒ **không** gọi `onValid`; focus vào **ô lỗi đầu tiên**
  theo thứ tự DOM/registration; `FormErrorSummary` render `role="alert"` + danh sách lỗi dạng liên kết tới `id` ô (bấm ⇒ focus ô);
  mỗi ô lỗi có `aria-invalid="true"` + `aria-describedby` trỏ tới phần tử lỗi `role="alert"`. Kiểm: Vitest 2 ô lỗi ⇒ `document.activeElement`
  là ô đầu; bấm mục tóm tắt thứ hai ⇒ focus ô thứ hai; `axe` 0.
- **BR-09 (Lỗi server — hợp đồng `problem+json` + tương thích ABP/ASP.NET).** `normalizeApiFailure(body, status)` trả
  `{ status, code, message, fieldErrors: Record<string, string>, formErrors: string[] }` — **mỗi field một chuỗi**, nhiều thông điệp
  cùng field gộp bằng `" · "` (cùng khuôn `docLoiApi`), theo **đúng thứ tự ưu tiên**:
  1. **Hợp đồng đích (project extension, không phải RFC 7807):** `body.details` là **mảng** `{ field, message }[]` ⇒ mỗi phần tử
     vào `fieldErrors[field]`. Đây là hợp đồng cần BE phát ở tương lai; **không** khẳng định Host hiện đã trả.
  2. **ABP hiện tại:** `body.error.validationErrors[]` với `{ message, members: string[] }` ⇒ mỗi `members[i]` vào `fieldErrors`.
     `body.error.details` là **chuỗi** (không phải mảng) ⇒ chỉ dùng làm `message`, **không** parse thành field.
  3. **ASP.NET `ValidationProblemDetails`:** `body.errors` là `Record<string, string[]>` ⇒ mỗi khoá vào `fieldErrors`.
  4. Không khớp khoá nào ⇒ `formErrors` (hiện ở `FormErrorSummary` + Toast), **không bỏ im lặng**.
  Khoá field được chuẩn hoá `Foo.Bar[0].Baz` → `foo.bar.0.baz` (bỏ `[`/`]` thành `.`, Pascal → camel từng đoạn); khớp chính xác trước,
  rồi không phân biệt hoa/thường, rồi qua `fieldMap` do app truyền; còn lại vào `formErrors`. `applyFieldErrors(form, failure, { fieldMap })`
  gọi `setError` cho từng khoá đã khớp + `setError("root", …)` cho `formErrors`; focus ô lỗi **đầu tiên** sau khi gắn.
  Kiểm: 3 fixture JSON (mảng `details`, ABP `validationErrors`, ASP.NET `errors`) ⇒ `fieldErrors`/`formErrors` đúng; `members` đổi thành
  `member` ⇒ test **đỏ**; khoá lạ ⇒ `formErrors`, không mất.
- **BR-10 (Chống bấm lặp — single-flight).** `Form` chặn submit khi đang chạy (`pending`/`isSubmitting`): nút gửi `loading` +
  `aria-busy="true"`, `onSubmit`/`onValid` **chỉ** gọi **một** lần cho mỗi lượt; `ConfirmDialog`, `Wizard` (bước cuối), `ImportWizard`
  (bước ghi) cùng luật. Kiểm: Vitest double-click trong lúc pending ⇒ handler gọi **1** lần; `axe` 0. Không dựa vào `disabled` của
  `<button>` đơn thuần — chặn cả đường `Enter` trong form.
- **BR-11 (`MoneyInput` — số nguyên VND).** Giá trị form là **chuỗi chữ số thô** (`"150000"`), `null` khi rỗng; **không** lưu số thực.
  Hiển thị qua `format.money(Number(raw), locale)` (`packages/ui/src/lib/format.ts`); `vi` hiện **dấu chấm** `1.470.000` theo `D-347` Q1
  (xem §2.2 #1, §8 AQ2 — vé ghi `150,000` là dấu phẩy Nhanh, **chưa** có `D-xx` đổi). Nhập: chỉ chữ số + dấu nhóm nghìn hợp lệ của locale;
  có phần lẻ (sau dấu tách còn 1–2 chữ số) ⇒ **lỗi** “Chỉ nhập số nguyên (VND)”, **không** làm tròn; dán chữ ⇒ giữ giá trị cũ + lỗi;
  rỗng ⇒ `null` (khác `0`); `0` hợp lệ khi `allowZero` (mặc định `true`); âm chỉ khi `allowNegative` (mặc định `false`); vượt 15 chữ số
  ⇒ lỗi. `₫` **không** hiện trong ô (chỉ ở tổng — `nextjs-admin-rules` U2). Kiểm: bảng ca biên ở §3.3.1 chạy thành test; `axe` 0.
- **BR-12 (`QuantityInput` — 3 chữ số lẻ, `decimal(18,3)`).** Giá trị form chuẩn hoá **dấu `.`** làm dấu lẻ, không nhóm nghìn
  (`"1250.5"`); hiển thị qua `format.qty` (vi `1.250,5`). Phân tách theo **locale**: `vi` `.` = nhóm nghìn, `,` = dấu lẻ; `en` ngược lại;
  dấu không thuộc locale ⇒ **lỗi**, **không** đoán. Tối đa **3** chữ số lẻ; quá 3 ⇒ lỗi “Tối đa 3 chữ số thập phân”, không làm tròn.
  Rỗng ⇒ `null` (≠ `0`); `0` hợp lệ khi `allowZero` (mặc định `true`); âm chỉ khi `allowNegative` (dòng điều chỉnh/kiểm kho);
  dán chữ ⇒ giữ giá trị cũ + lỗi. `min`/`max` tuỳ chọn do app truyền. Kiểm: bảng ca biên §3.3.2; `axe` 0.
- **BR-13 (`BarcodeInput` — quét + Enter).** Ô nhập + nút quét (IconButton `aria-label` qua props); **`Enter` khi ô có giá trị** ⇒
  `preventDefault` + `onScan(code)` **một** lần + xoá ô (nếu `clearOnScan`, mặc định `true`) + giữ focus; **`Enter` khi ô rỗng** ⇒
  **không** chặn submit form (để form gửi bình thường). Dán mã dài **không** tự quét (cần Enter); **không** tự tăng số lượng/không gọi API
  (bên gọi quyết). `autoFocus?`; máy quét không gửi Enter ⇒ **không hỗ trợ** v1. Kiểm: `user-event.type("893…{Enter}")` gọi `onScan` 1 lần,
  `onSubmit` form **0** lần; Enter rỗng ⇒ form nhận submit; `axe` 0.
- **BR-14 (`PhoneInput` — 10–11 số, bắt đầu `0`).** Giá trị **raw** (không định dạng lại — `03` §5.3): chỉ chữ số; khi nhập, bỏ khoảng
  trắng/`.`/`-`/`(`/`)`; `+84` đầu chuỗi ⇒ chuẩn hoá `0` + phần còn lại (một lần, khi `normalize` mặc định `true`); hợp lệ `^0\d{9,10}$`
  (10–11 chữ số); sai ⇒ `invalid` + thông điệp ở `FormItem`, **không** tự cắt. Rỗng hợp lệ trừ khi `required`. `inputMode="tel"`,
  `autoComplete="tel"`. Không có chọn mã quốc gia. Kiểm: bảng ca §3.3.4; `axe` 0.
- **BR-15 (`DateRange` — khoảng ngày, `dd/MM/YYYY`).** Giá trị `{ from: Date|null; to: Date|null }`; hiển thị `dd/MM/YYYY` cả `vi`/`en`
  (`03` §5.3, `D-347` AQ4); dùng primitive `DatePicker mode="range"` (kế thừa bàn phím/focus); `to < from` ⇒ `aria-invalid` +
  `labels.invalidRange`, **không** tự hoán đổi; `clear` đưa cả hai về `null`; **không** tính múi giờ/nghiệp vụ biên ngày (việc app:
  `vnDateToUtcIso`/`todayVn` ở `apps/admin-web/lib/format.ts`); presets tuỳ chọn, nhãn do app truyền, mặc định **không** có.
  Kiểm: Vitest chọn from/to, đảo thứ tự ⇒ lỗi; `dd/MM/YYYY` đúng; `axe` 0.
- **BR-16 (`SelectAsync` — dữ liệu qua props, không gọi API).** Dựng trên `Combobox` (cmdk) để thừa hưởng `role=combobox`/`listbox`
  + mũi tên (`04` §3.3.8). Props bắt buộc: `loadOptions(query, { signal, cursor })`, `labels` (`loading`, `empty`, `error`, `retry`,
  `clear`); tuỳ chọn `loadSelected`, `multiple`, `debounceMs=300`, `minChars=0`, `cache` (Map theo instance). Hủy request cũ bằng
  `AbortSignal`; phản hồi về **sau** khi query đổi ⇒ **bỏ** (so số thứ tự request). Trạng thái `loading`/`empty`/`error` **khác** nhau;
  `error` có “Thử lại”; `empty` không phải lỗi. **0** `fetch` trong gói (BR-05). Kiểm: mock `loadOptions` resolve chậm/đổi query ⇒
  chỉ kết quả mới nhất hiện; 3 trạng thái; `axe` 0.
- **BR-17 (Rỗng ≠ lỗi ≠ đang tải).** `EmptyState` **không** dùng `role="alert"`; `ErrorState` dùng `role="alert"` + `aria-live` ngầm +
  hiện `code` (nếu có) ở cỡ 11px `--text-muted-strong` + nút “Thử lại” (`onRetry`, `retrying` chặn bấm lặp); `PageSkeleton` là trạng thái
  **tải**, không phải rỗng/lỗi. 3 trạng thái có **nội dung và vai trò khác nhau**; không dùng câu “Chưa có dữ liệu” cho lỗi và ngược lại.
  Rỗng-do-lọc dùng câu riêng của `05` §5.2 (“Không có kết quả khớp bộ lọc”). Kiểm: Vitest 3 trạng thái; `axe` 0.
- **BR-18 (`PageSkeleton` theo trang).** `variant`: `list` (header + filter + đầu bảng + N dòng, `rows` mặc định 8), `detail`
  (header + grid 2 cột + rail), `form` (header + nhãn/ô 2 cột), `dashboard` (4 KPI + khối chart). Gốc `role="status"` +
  `aria-busy="true"` + nhãn `label` **bắt buộc** (đọc lên); mọi khối `Skeleton` `aria-hidden`; dưới `prefers-reduced-motion` **tĩnh**
  (BR-36); số khối hiển thị ≤ 12 để không nhấp nháy. Kiểm: Vitest vai trò + `label`; Playwright (U46-3) `aria-busy`; `axe` 0.
- **BR-19 (`ConfirmDialog` — xác nhận phá huỷ).** Dựng trên primitive `AlertDialog` (`04` §3.3.5): focus mặc định **Cancel**, `Esc` =
  Cancel, click overlay **không** đóng; `tone="danger"` ⇒ nút xác nhận `Button variant="danger"`; `requireTypedText` (tuỳ chọn) ⇒
  hiện ô nhập có nhãn `labels.typeToConfirm` + nút xác nhận **disabled** tới khi gõ **đúng** chuỗi; `onConfirm` async ⇒ `loading` +
  `aria-busy` + chặn bấm lặp; lỗi khi xác nhận **ở lại trong hộp** (`error` prop) và mở lại nút; đóng ⇒ trả focus về trigger.
  Kiểm: Vitest gõ sai ⇒ disabled; Esc gọi `onCancel` 1 lần; double-click ⇒ `onConfirm` 1 lần; `axe` 0.
- **BR-20 (`ApiError` → `Toast`).** `useApiErrorToast()` trả hàm `show(failure, opts?)` dùng `useToast()`; **chỉ** dùng cho lỗi
  **không** thuộc field: tone `error` (`aria-live` assertive theo `04` §3.3.7), nội dung = `message`; có `code` ⇒ hiện mã ở dòng 11px
  `--text-muted-strong`, **không** hiện stack/URL; nếu `failure.fieldErrors` có phần tử ⇒ **không** toast các lỗi đó (đã ở `FormItem`),
  chỉ toast `formErrors`/tóm tắt. Cho phép `toastId` để gộp lặp cùng một lỗi trong một lượt (mặc định tắt). Kiểm: Vitest mock
  `useToast` ⇒ gọi đúng 1 lần, tone `error`, không gọi khi chỉ có lỗi field; `axe` 0.
- **BR-21 (Nhãn + ARIA cho mọi ô).** Mỗi ô nhập có tên truy cập: `FormItem` nối `Label` (`htmlFor`/`id`), `aria-describedby` gộp
  `hint` + `error`, `aria-invalid` khi lỗi, `required`/`aria-required` khi bắt buộc; dấu `*` `aria-hidden` (primitive `FormField`
  `04` §3.2.9). Lỗi có `role="alert"`; tóm tắt lỗi `role="alert"`. **0** axe vi phạm serious/critical ở sáng và tối cho mọi
  story mới. Kiểm: Vitest mỗi ô lấy `getByLabelText`; `axe` 0.
- **BR-22 (Bàn phím).** Ma trận §4.1: `Tab`/`Shift+Tab` tới mọi control; `Enter`/`Space` kích hoạt nút/checkbox; `Esc` đóng lớp phủ;
  `Arrow*` trong danh sách/lịch/`CascadeSelect`; `Home`/`End`; `Enter` trong `BarcodeInput` **không** submit (BR-13); `Enter` trong
  `Textarea` xuống dòng. Mỗi component mới có ≥ 1 ca `user-event` khẳng định hành vi; `a11y` chạy lại ở `U46-3`. Kiểm: Vitest.
- **BR-23 (Focus lớp phủ + trả focus).** `ConfirmDialog` (AlertDialog), hộp xem ảnh của `ImageGallery` (Dialog), popover biến của
  `TemplateEditor` (Popover) và `SelectAsync`/`CascadeSelect` (Combobox/Popover): mở ⇒ focus vào trong; `Tab`/`Shift+Tab` không thoát
  (trừ popover không modal); đóng ⇒ `document.activeElement` = trigger. Dùng primitive (`04` BR-09), **không** tự viết trap.
  Kiểm: Vitest `document.activeElement` trước/sau; `axe` 0 `aria-hidden-focus`/`focus-trap`.
- **BR-24 (Tối + compact + AA).** Mọi pattern mới đọc token; chiều cao control **chỉ** `var(--control-h)` (36 → 32 compact);
  **không** hardcode 36. Bảng cặp tương phản §3.7: chữ/nền ≥ 4.5, UI ≥ 3, **cả 2 theme**; cặp chưa có trong `02` ⇒ `a11y` đo ở
  `U46-3` (không suy đoán). Story tối/compact qua toolbar Storybook; **không** story “Tối” riêng cho baseline. Kiểm: `pnpm --filter
  @ecommerce/ui contrast` xanh; Playwright đo `boundingBox().height` = 36/32 ở `U46-3`; `axe` 0 sáng + tối.
- **BR-25 (`FileUpload`/`Dropzone`).** Vùng thả + bấm chọn (input `type=file` ẩn nhưng **liên kết nhãn**); `accept` (MIME/đuôi),
  `maxSizeBytes` (mặc định 5 MB — “đề xuất, chưa đo”), `maxFiles` (mặc định 1); từ chối **từng tệp** với lý do (`wrongType`, `tooLarge`,
  `tooMany`), không làm mất tệp hợp lệ khác; danh sách tệp có `Progress` (khi `upload` cấp) + trạng thái + “Thử lại” + “Xoá”
  (`IconButton` có `aria-label`); `aria-live="polite"` cho thay đổi trạng thái; **không** upload khi không có `upload` prop; **0** gọi API
  (BR-05). Bàn phím: `Tab` tới vùng thả, `Enter`/`Space` mở hộp chọn, `Delete` trên mục đang focus ⇒ xoá (nếu cho phép).
  Kiểm: Vitest sai định dạng/quá cỡ/bấm xoá; `axe` 0.
- **BR-26 (`ImageGallery` — đổi thứ tự không thư viện).** Danh sách ảnh `ul`/`li`; mỗi ảnh có: ảnh (alt **bắt buộc**), nhãn “Ảnh đại diện”
  khi `isCover`, nút **sang trái/sang phải** (`IconButton` `aria-label` có vị trí), nút “Đặt làm ảnh đại diện”, nút “Xoá” + xác nhận
  (`ConfirmDialog`), ô `alt` (có nhãn); **bàn phím**: nút trái/phải hoạt động, `Alt+ArrowLeft/Right` trên mục đang focus đổi thứ tự;
  **không** kéo-thả (cần `D-xx` — §8); ảnh bấm mở `Dialog` xem lớn (focus trap + Esc); rỗng ⇒ `EmptyState` + nút thêm; `readOnly` ẩn
  nút. Kiểm: Vitest đổi thứ tự bằng nút và bằng phím; ảnh đầu không sang trái; `axe` 0.
- **BR-27 (`ImportWizard` — 5 bước, lỗi từng dòng).** Bước: (1) chọn tệp → (2) ghép cột → (3) xem trước + lỗi dòng → (4) xác nhận →
  (5) kết quả; dùng primitive `Steps` (bước hiện tại `aria-current="step"`) + `Progress` (tải/parse; không xác định ⇒ dải chạy);
  `parseFile`, `validateRows`, `onCommit` **do bên gọi truyền** (BR-05), gói **không** parse tệp. Ghép cột: mỗi trường đích chọn cột
  nguồn, trường `required` chưa ghép ⇒ **chặn** sang bước 3; xem trước: hiện **mọi** dòng lỗi (số dòng do caller cấp, 1-based như
  `rec-003` `SourceRowNumber`) + “Tải danh sách lỗi” qua `downloadErrors`; `allOrNothing` (mặc định `true`) + còn lỗi ⇒ nút ghi
  **disabled** + câu “Có N dòng lỗi — chưa ghi dòng nào”; quay lại **giữ** tệp/mapping/kết quả; bước 5 tách **thành công / bỏ qua / lỗi**
  (không gộp). Ghi: `loading` + chống bấm lặp (BR-10). Kiểm: story 5 bước; Vitest quay lại giữ mapping; double-click ghi 1 lần; `axe` 0.
- **BR-28 (`Wizard` — nhiều bước, giữ dữ liệu).** `Wizard` **không** sở hữu state form: caller giữ **một** `Form`/`useForm` ngoài các bước;
  `Form` đặt `shouldUnregister: false` để giá trị không mất khi ẩn bước. Props `steps`, `current`, `onStepChange`, `canGoNext` (sync/async),
  `onSubmit`; `Quay lại` luôn bật trừ bước 1; `Tiếp` chạy `canGoNext` (pending chặn lặp); bước cuối `Hoàn tất` (loading, BR-10); lỗi bước
  (`stepErrors`) hiện `Alert tone="danger"`; đổi bước ⇒ focus tiêu đề bước + thông báo `aria-live="polite"` “Bước i/n”. Không điều hướng URL.
  Kiểm: Vitest nhập bước 1 → sang 2 → quay lại ⇒ giá trị còn; `canGoNext=false` chặn; `axe` 0.
- **BR-29 (`CascadeSelect` — địa chỉ 2 cấp qua props).** `levels` 2 **hoặc** 3 cấp: mỗi cấp `{ key, label, placeholder, searchable?, loadOptions(parentValue, { signal }) }`;
  `value` là **mảng** giá trị theo cấp; chọn cấp cha ⇒ **xoá** giá trị + option các cấp con rồi nạp lại; mỗi cấp có `loading`/`empty`/`error`
  (thử lại) riêng; huỷ request cũ bằng `AbortSignal`; gói **0** gọi API (BR-05); app đóng gói `schemaVersion`/BFF trong closure `loadOptions`.
  Bàn phím: `Tab` qua từng cấp; `Enter`/`Space` mở; mũi tên chọn (Select/Combobox). ≥ 1280 hiện các cấp một hàng; ≤ 1024 xếp dọc.
  Kiểm: Vitest đổi tỉnh ⇒ xã reset; lỗi cấp 2 có “Thử lại”; `axe` 0; `tsc` âm khi thiếu `levels`/`labels`.
- **BR-30 (`TemplateEditor` — bản không thư viện).** Mỗi trường là `Textarea` (không `contenteditable`, không rich-text); danh sách biến
  **whitelist** do app truyền (`variables`), bấm biến ⇒ chèn `{{name}}` tại `selectionStart` của trường đang focus, đặt lại caret sau chèn;
  quét nội dung: `{{…}}` **ngoài** whitelist ⇒ cảnh báo liệt kê tên (mặc định **chặn** khi `blockUnknown` với `not-001`, chống mã `0015`);
  `{{` chưa đóng ⇒ lỗi; **không** thay `{{…}}` bằng HTML, **không** `dangerouslySetInnerHTML`; xem trước = văn bản thay biến bằng
  `sampleData` (hoặc hàm `renderPreview` do app truyền — app chịu trách nhiệm sanitize nếu render HTML); ô dữ liệu mẫu cho từng biến đang
  dùng; `readOnly` ẩn nút chèn. **0** gói soạn thảo; điều kiện thay bằng thư viện: `decider` ghim `D-xx` (tên gói + bản chính xác + gzip
  + đường lùi) thì thay **ruột**, **không** đổi props. Kiểm: Vitest chèn đúng vị trí caret; biến lạ ⇒ cảnh báo; chưa đóng ⇒ lỗi; `axe` 0.
- **BR-31 (5 mẫu trang — nội dung + trạng thái).**
  `Templates/CRUD/Tao`: `PageHeader` + `Breadcrumb` + form **2 cột** (main 2/3 + rail 1/3) + `Card`/`Accordion` section + thanh lưu cố định
  đáy + `Form`; story `Default`, `ValidationError`, `ServerError`, `Submitting`.
  `Templates/CRUD/Sua`: như `Tao` + giá trị ban đầu + `Dirty` (rời trang khi chưa lưu ⇒ `ConfirmDialog`) + `Conflict` (409/lạc hậu) +
  `DeleteAction` (`ConfirmDialog`); story `Default`, `Dirty`, `Conflict`, `DeleteAction`.
  `Templates/CRUD/Xoa`: `ConfirmDialog` gõ tên (`04` §6.1) + `Toast` thành công; story `Default`, `RequireTyped`, `Pending`, `Error`.
  `Templates/NhapExcel`: `ImportWizard`; story `Upload`, `MapColumns`, `PreviewErrors`, `Result`, `AllOrNothing`.
  `Templates/CaiDat`: menu trái + `Card` từng mục; story `Default`, `Dirty`, `Saved`, `Loading`.
  Mọi dữ liệu **giả trong story**; không gọi API; không thêm route. Kiểm: 5 story render; `axe` 0 mỗi story.
- **BR-32 (Story sáng/tối/compact + build).** Mỗi component mới có story `Default` + `AllStates` (hoặc các story trạng thái ở §7);
  sáng/tối/compact chuyển bằng toolbar `preview.tsx`; `pnpm --filter @ecommerce/ui build-storybook` exit 0; 0 lỗi import CSS.
- **BR-33 (Test + axe 0).** Mỗi component/pattern mới có `*.test.tsx` Vitest + Testing Library + `jest-axe`; `toHaveNoViolations()`
  cho **sáng và tối**; 0 vi phạm serious/critical. Số ca test **chỉ tăng** (không sửa/xoá ca cũ để xanh). Kiểm:
  `pnpm --filter @ecommerce/ui test`; đếm ca trước/sau.
- **BR-34 (0 đổi route/selector/API).** `WP-46` chỉ thêm tệp trong `packages/ui`; **0** tệp `apps/admin-web/**` (gồm `app/**`,
  `components/**`, `lib/**`, `e2e/**`, `messages/**`) và `packages/api-client/schema.d.ts` đổi; việc sửa `docLoiApi`/adapter lỗi field
  thuộc `WP-47` (ghi ở §3.2.4, §8 AQ3), **không** làm ở `WP-46`; `pnpm gen:api` rồi
  `git diff --exit-code packages/api-client/schema.d.ts` **rỗng**. Mọi component spread `...rest` (gồm `data-testid`, `aria-*`, `id`, `name`)
  xuống phần tử gốc.
- **BR-35 (Ảnh).** **0** ảnh route đổi **do sản phẩm** (không chuyển màn); **1** ảnh route re-baseline do mask `thead` của harness
  (test-only, `D-364`) — `08-inventory-bill.png` (§7.2); ảnh **mới** chỉ là story mới liệt kê ở §7; story cũ của `WP-44`/`WP-45` **0 đổi**
  (không sửa primitive/pattern cũ). Khác biệt ảnh ngoài §7 ⇒ `qa` coi **đỏ**.
- **BR-36 (z-index + chuyển động qua token).** Lớp phủ dùng `--z-*`; **0** `z-index` thô; `transition`/`animation` đọc `--motion-*`/`--ease-*`;
  dưới `prefers-reduced-motion: reduce` chuyển động ~0; `Progress` không xác định **tĩnh** dưới reduce. Kiểm:
  `grep -REn 'z-index:\s*[0-9]' packages/ui/src/patterns | wc -l` = 0; test `matchMedia` reduce.
- **BR-37 (Prop bắt buộc + “không hỗ trợ” đúng §6).** Bắt buộc ở kiểu TS (thiếu ⇒ `tsc` đỏ): `Form` là **union có phân biệt** —
  `form` **XOR** (`schema` + `defaultValues`); ca kiểu âm `<Form />` thiếu **cả hai**; `FormItem["name"|"label"|"control"]`;
  `SelectAsync["loadOptions"|"labels"]`; `ImportWizard["parseFile"|"validateRows"|"onCommit"|"labels"]`; `Wizard["steps"|"labels"]`;
  `CascadeSelect["levels"|"labels"]`; `TemplateEditor["fields"|"variables"|"labels"]`; `ConfirmDialog["title"|"description"|"labels.confirm"|"labels.cancel"]`;
  `FileUpload["labels"]`; `ImageGallery["labels"]`; `EmptyState["title"]`; `ErrorState["title"]`; `PageSkeleton["variant"|"label"]`.
  Viết 1 ca type-âm (`// @ts-expect-error`) mỗi prop bắt buộc; `rev` đối chiếu §6.3.
- **BR-38 (Gói + ngân sách).** **0** gói mới ngoài `react-hook-form 7.92.0`/`zod 4.6.7`/`@hookform/resolvers 7.0.9` (`D-329`);
  `git diff packages/ui/package.json` chỉ thêm đúng 3 dòng; **0** đổi `pnpm-lock.yaml` ngoài phần 3 gói (do `ds` cài);
  `pnpm --filter @ecommerce/ui build` (tsc `--noEmit`) exit 0; `pnpm --filter @ecommerce/ui build-storybook` exit 0; cổng ngân sách
  `tools/kiem-ngan-sach-bundle.ps1` (D-361) **không xấu đi** — `WP-46` không đổi route nào, baseline route giữ nguyên; `ImportWizard`/
  `TemplateEditor` chỉ vào chunk của màn dùng thật, không kéo vào danh sách.

---

## §2. Đối chiếu Nhanh — số đo nguồn ↔ hiện trạng ↔ `WP-46`

Nguồn Nhanh: [`01-khao-sat-nhanh-vn.md`](../nhanh/01-khao-sat-nhanh-vn.md) §2.1–§2.2 (token, khung nhìn, mật độ đo từ DOM) và
§4.2b (phiếu xuất nhập kho, đo 03/11/2026); [`04-web-admin-nextjs.md`](../nhanh/04-web-admin-nextjs.md) §3.1 (ba luật thị giác),
§3.2 (typography), §6.1 (bảng 20 cột + xoá gõ tên), §6.2 (form sản phẩm 2 cột, 9 section), §6.3 (POS quét mã), §9 (định dạng VN).
Hiện trạng: `apps/admin-web/app/globals.css` (`.nh-*`), các form đã đọc (`CareForm`, `SegmentForm`, `BillForm`, `TemplateForm`,
`TemplateVersionEditor`, `PromotionForm`, `app/login/page.tsx`) và `packages/ui/src/primitives` (`04`, `04b`).

### 2.1 Bảng số đo

| Hạng mục | Nhanh (nguồn) | Hiện trạng (đo 01/12/2026) | `WP-46` | Ghi chú |
|---|---|---|---|---|
| Bố cục form | 2 cột: trái thông tin chung + giá/ĐVT; phải trạng thái, danh mục, ảnh, SEO, tồn (`04` §6.2) | Form 1 cột `max-w-[720px]` (`TemplateForm:78`), form trong `nh-card` (`CareForm:67`, `SegmentForm:73`) | `Templates/CRUD/Tao`/`Sua`: main 2/3 + rail 1/3; form nghiệp vụ có thể 1 hoặc 2 cột | rail 320px lấy từ `DetailLayout` (`05` §3.10) |
| Mật độ ô nhập | chưa đo riêng (M-21); viền `#DEE2E6` | `.nh-input` cao 36, viền `--border` (`globals.css:54-68`) | `--control-h` 36 / 32 compact (`02` §3.11); viền `--border-strong` (`04` BR-05) | ranh giới control ≥ 3:1 — `--border-strong` 4.76 sáng / 3.07 tối |
| Nhãn form | nhãn cột bảng 13px/600 (`04` §3.2); nhãn form Nhanh **chưa đo** | `text-[12px]` + `color: var(--text-muted)` (`SegmentForm:79-80`, `TemplateVersionEditor:202-203`) | `Label` 13px/600 `--text` (`04` §3.2.9) | chữ phụ dùng `--text-muted-strong` khi đặt trên nền app/nhạt (`02` E2) |
| Thứ tự nhãn | nhãn trên ô (form Nhanh quan sát qua ảnh — **chưa đo**) | `label` bọc `div` nhãn trên `input` | `FormItem`: label trên → control → hint/error dưới (`04` §3.2.9) | — |
| Khoảng cách | lưới 4px (`02` §3.5) | `space-y-2`/`gap-2` (8px) | dọc giữa field `--space-4` (16); giữa section `--space-6` (24); trong field 4–8 | "đề xuất — chưa đo Nhanh" cho khoảng field/section |
| Thang chữ | body 14px, bảng 14/400, tiêu đề 18–20/600 (`01` §2.2, `04` §3.2) | 14px body; form dùng 12–13px | thân 14; nhãn 13/600; lỗi 13; mã lỗi 11 | không đổi thang (`AQ9`) |
| Nút chính | xanh lá `#059669` (`01` §2.1) | `.nh-btn-primary` = `--action-primary` | `--action-primary` `#047857` + `--action-primary-fg` (5.48) | `D-356`; không đổi ở `WP-46` |
| Thanh lưu | Nhanh: `Lưu (F9) · Lưu và in (F10) · Xem chi tiết · Tiếp tục thêm` (`01` §4.2b) | `BillForm` có nút gửi/lưu trong form | thanh lưu **cố định đáy** cao **đề xuất** 56 comfortable / 48 compact; nút chính phải, phụ trái | "đề xuất — chưa đo" chiều cao thanh |
| Xoá nguy hiểm | phải gõ tên để xác nhận (`04` §6.1) | chưa có `ConfirmDialog` dùng chung | `ConfirmDialog` + `requireTypedText`; `Templates/CRUD/Xoa` | — |
| Quét mã | gõ/scan → tìm `barcode` ưu tiên → thêm dòng/SL+1 (`04` §6.3) | `ProductPicker` không phải ô quét; `BillForm` nhập SKU tay | `BarcodeInput`: Enter ⇒ `onScan`, không tự tăng SL | bên gọi quyết định thêm dòng/tăng SL |
| Điện thoại | 10–11 số bắt đầu `0`, giữ raw (`04` §9) | `input` text thường, không validate | `PhoneInput` validate + giữ raw | — |
| Khoảng ngày | bộ lọc có `Ngày` = khoảng ngày (`01` §4.2b) | `FilterBar` có ô ngày (chưa dùng `DateRange`) | `DateRange` = `DatePicker mode="range"` | thay `DateRange` tối thiểu của `05` khi `WP-47` chuyển màn |
| Định dạng tiền | `150,000` (dấu phẩy) ở ô tiền (`04` §6.1) | `format.money` `vi` = `1.470.000` (dấu chấm, `test/format.test.ts:31`); `D-347` Q1 giữ dấu chấm | `MoneyInput` dùng `format.money` ⇒ `vi` dấu chấm | **xung đột vé/`D` — §2.2 #1, §8 AQ2** |
| Định dạng số lượng | 3 chữ số lẻ (U3) | `format.qty` `1.234,567` (vi) | `QuantityInput` 3 lẻ, chuẩn hoá `.` | — |
| Ngày | `dd/MM/YYYY` (`03` §5.3, `D-347` AQ4) | `input type=date`/`input` text tuỳ form | `DateRange` hiển thị `dd/MM/YYYY` | `Date`/ISO do bên gọi quyết định |
| Form nhập Excel | `Nhập từ file` (`01` §4.2b); đối soát COD báo lỗi theo dòng, all-or-nothing (`rec-003` ADR-05) | chưa có wizard | `ImportWizard` 5 bước; lỗi **mọi** dòng; all-or-nothing mặc định | — |
| Wizard | ký 2 bước, kết nối sàn OAuth, HĐĐT (`00b` §1.2) | chưa có | `Wizard` dùng `Steps`, giữ dữ liệu | — |
| Chọn địa chỉ | 2 cấp Tỉnh → Xã (luật 01/7/2025), 3 cấp cũ chỉ đọc (`addr-001` D2/D3) | chưa có | `CascadeSelect` 2–3 cấp, dữ liệu qua props | `schemaVersion` do app đóng gói trong loader |
| Mẫu thông báo | placeholder `{{Tenant.Total}}`; **whitelist** chống `0015`; engine tự viết (`not-001` Q7/`D-258`) | `TemplateVersionEditor`: textarea + nút chèn whitelist + xem trước server (`:75-88`, `:229-260`) | `TemplateEditor` khái quát hoá đúng mô hình này; **không** rich-text | 0 thư viện |
| Rỗng / lỗi / tải | Nhanh **chưa đo** trạng thái rỗng/lỗi/skeleton | Ba trạng thái rải rác, không đồng nhất | `EmptyState`/`ErrorState`/`PageSkeleton` | "chưa đo" — không bịa số |
| Ô ảnh | ảnh SP/biến thể (`cat-003`); Nhanh **chưa đo** kích thước dropzone | chưa có | `FileUpload` + `ImageGallery` | kích thước "đề xuất" ở §3.5 |

### 2.2 Chỗ cố ý khác Nhanh và lý do

1. **Tiền `vi` hiển thị dấu chấm (`1.470.000`) thay vì dấu phẩy Nhanh (`150,000`).** `D-347` Q1=(a) đã chốt giữ dấu chấm để `vi`
   **0 pixel** và không re-baseline ảnh; `03` §5.3 + `05` §5.3 cùng ghi. Vé `U46-1` ghi “hiển thị `150,000`” là ví dụ dấu phẩy của
   Nhanh/`nextjs-admin-rules` U2, **chưa** có `D-xx` đổi. Không tự đổi ở `WP-46`; câu chốt ở §8 AQ2.
2. **Form 2 cột + rail 1/3 thay vì bố cục Nhanh “2 cột đều”.** `DetailLayout` của `WP-45` đã chốt grid `minmax(0,1fr) 320px`
   (`05` BR-18); dùng lại để rail hành động/ảnh/trạng thái đứng yên khi cuộn — cùng cảm giác “cột phụ bên phải” của Nhanh.
3. **Ranh giới ô nhập đậm hơn (`--border-strong`)** thay `--border` như `.nh-input`: WCAG 1.4.11 (control ≥ 3:1), `04` §2.1 #1.
   `WP-46` chưa chuyển màn nên chỉ thấy trong story; app đổi khi `WP-47+` chuyển form.
4. **Không dùng `window.prompt`/`window.confirm`** cho xoá: `ConfirmDialog` (AlertDialog) + `requireTypedText` — vá A-06/A-07.
5. **`ImportWizard` không parse tệp trong gói.** Nhanh xử lý ở server; `rec-003` cũng chốt parse ở app service (all-or-nothing).
   Gói chỉ trình bày bước + lỗi dòng, nhận `parseFile`/`validateRows` qua props — tránh gói parser trong `packages/ui` (§8 AQ4).
6. **`TemplateEditor` không rich-text.** `not-001` Q7/`D-258` chốt engine tự viết, placeholder whitelist; rich-text mở đường XSS
   và thêm gói. Điều kiện thay bằng thư viện ghi ở §8.
7. **Ảnh đổi thứ tự bằng nút/phím**, không kéo-thả: kéo-thả cần thư viện + `D-xx`; nút/phím kiểm được bằng bàn phím và test.
8. **Nhanh không có số đo cho form field/empty/error/upload/wizard** ⇒ các kích thước đó là “đề xuất”, ghi rõ, không nhận là số Nhanh.

---

## §3. Giải phẫu

### 3.1 Quy ước chung (kế thừa `04` §3.1 — bắt buộc)

- **Token, không hex:** mọi màu/khoảng cách/bo góc/bóng đọc `var(--…)`; hằng hình học literal chỉ dùng đúng danh sách `04` §3.1
  (độ dày viền `1px`, gạch chân `2px`, offset focus `2px`, icon trong control `16/20px`).
- **Focus một nguồn:** phần tử không phải ô nhập `:focus-visible { outline: 2px solid var(--focus-ring-color); outline-offset: 2px; }`;
  ô nhập `:focus-visible { outline: none; border-color: var(--focus-ring-color); box-shadow: var(--focus-ring); }` (`04` §3.1).
- **Trạng thái dùng chung:** `default · hover · focus-visible · active · disabled · loading · invalid` (chi tiết từng thành phần dưới).
- **Nhãn qua props:** `labels` object cho bộ nhãn dùng lại; `title`/`description`/`placeholder`/`aria-label` của **một instance** là prop rời
  (`D-353`). Story/test được chứa chuỗi Việt mẫu; `*.tsx` của gói **không**.
- **Chống bấm lặp:** mọi nút gửi async dùng `Button loading` (`04` BR-14) + chặn ở lớp form (`BR-10`).
- **`...rest`:** mọi component `forwardRef` khi bọc phần tử, nhận `className`, spread `...rest` xuống gốc (giữ `data-testid`/`aria-*`/`id`/`name`).
- **Kích thước control:** cao `var(--control-h)` (36/32); **không** hardcode 36. Ô trong `EditableGrid`/bảng do `WP-45` quyết, không đổi ở đây.
- **Nền/thẻ:** form đặt trên `--surface`; section trong `Card` (`--surface-card` + `--border-card` + `--shadow-sm`); nền trang `--surface-app`.

### 3.2 Form kit lõi

#### 3.2.1 `Form` + `FormProvider`

- **Giải phẫu:** bọc `FormProvider` của RHF + `<form noValidate onSubmit={form.handleSubmit(onValid, onInvalid)}>`; `noValidate` để
  thông điệp của ta thay thông điệp trình duyệt. `children` là các `FormItem`/`WizardStep`. Không tự vẽ khung/thẻ.
- **Props chính (union có phân biệt — §6.1):** nhánh (a) `form: UseFormReturn<TSchema>` (app đã cấu hình `zodResolver`); nhánh (b)
  `schema: z.ZodType` + `defaultValues` (bắt buộc cả hai) để `Form` tự tạo; thêm `onValid(values)`, `onInvalid?(errors)`, `labels?`,
  `disabled?`, `className?`, `id?`, `aria-label?`.
- **Hành vi:** submit (nút `type=submit` hoặc Enter trong ô không phải `Textarea`) ⇒ resolver đã cấu hình (`zodResolver` ở nhánh (a);
  `Form` tạo từ `schema` ở nhánh (b)) chạy `safeParse`; fail ⇒ focus ô đầu
  (BR-08); pass ⇒ `onValid` **một lần**; đang chạy ⇒ `isSubmitting`/`pending` chặn lặp (BR-10). `shouldUnregister: false` **bắt buộc**
  (BR-28 — giữ giá trị khi ẩn bước wizard).
- **Phân biệt lỗi:** lỗi client hiện ngay dưới ô; lỗi server (từ API) gắn bằng `applyFieldErrors`; lỗi không thuộc field ⇒
  `FormErrorSummary` + `useApiErrorToast`. **Không** đưa lỗi field vào Toast.
- **Mặc định:** `mode: "onSubmit"` (không validate khi gõ lần đầu — tránh đỏ cả form khi mở); sau lần submit đầu, `reValidateMode: "onChange"`.
  Lý do: khớp form Nhanh (chỉ báo lỗi khi lưu) và tránh nháy lỗi; "đề xuất" — chưa đo Nhanh.

#### 3.2.2 `FormItem`

- **Giải phẫu:** `useController({ control, name })` (hoặc `useFormState` cho lỗi) → render `FormField` primitive (`04` §3.2.9) với
  `label`, `hint`, `error`, `required`; `children` là **hàm** nhận `field` để bên gọi gắn vào control cụ thể. Component gọi
  `useFormContext()` **phải** nằm trong `FormProvider` (nhánh (b) đã bọc sẵn), nên nhánh (b) render các `FormItem` qua **component con**
  đọc `control` từ context:
  ```tsx
  <FormItem name="unitPrice" label={t("unitPrice")} control={form.control} required>
    {(field) => (
      <MoneyInput
        value={field.value}
        onValueChange={(v) => field.onChange(v)}
        onBlur={field.onBlur}
        name={field.name}
        id={field.id}
        invalid={field["aria-invalid"]}
        ref={field.ref}
        locale={locale}
      />
    )}
  </FormItem>
  ```
  **Không** dùng `{...field}` cho control có `onValueChange`/`onChange(DateRangeValue)`; map tường minh như trên (BR-37 ca kiểm).
  Kiểu của `field` là **`FormItemField`**:
  ```ts
  type FormItemField = ControllerRenderProps & {
    id: string;
    "aria-describedby"?: string;
    "aria-invalid"?: boolean;
  };
  ```
  (tên kiểu do `arch` chốt ở `01` §14; `FormItem` tính `id` ổn định từ `name` — không dùng `useId` ngẫu nhiên cho field có `name` — để
  lỗi server gắn đúng và `FormErrorSummary` trỏ đúng).
- **Kiểu render-prop** (không clone `register()` vào mọi control) vì `Select`, `MoneyInput`, `DateRange` có chữ ký `onChange` khác `Input`;
  clone mù sẽ làm mất `onValueChange`/`onChange(Date)`.
- **Trạng thái:** `error` từ `formState.errors[name]`; `required` từ schema/app; `disabled` truyền xuống control; `hint` ẩn khi có lỗi
  (`FormField` đã xử lý). Lỗi `role="alert"` + `aria-invalid` (do `FormField`).
- **Không hỗ trợ:** validate trong `FormItem`; đổi kiểu dữ liệu; tự dịch nhãn; tự fetch option.

#### 3.2.3 `FormErrorSummary`

- **Giải phẫu:** khối `Alert tone="danger"` (`04b` BR-32) đặt đầu form; `role="alert"`; tiêu đề `labels.summaryTitle`
  (“Không lưu được — kiểm tra các trường được đánh dấu”); danh sách `ul` mỗi lỗi là `<button type="button">` trỏ tới `id` ô (bấm ⇒ focus ô,
  cuộn tới). Hiện khi `errors` có phần tử **sau** lần submit hoặc sau lỗi server; ẩn khi form sạch.
- **Giới hạn:** tối đa **5** mục hiển thị + dòng “và N lỗi khác” (đề xuất — chưa đo); ô vẫn có lỗi riêng đầy đủ.
- **Không** dùng cho lỗi field đơn lẻ (đã có dưới ô) và không thay `ErrorState` (lỗi tải trang).

#### 3.2.4 Hợp đồng lỗi server — chuẩn đích + đường tương thích

**Hợp đồng đích của dự án (đề xuất, cần BE/arch xác nhận — §8 AQ3).** `problem+json` (RFC 7807) + **phần mở rộng** `details[].field`
(không phải trường chuẩn của RFC; phải thống nhất với BE):

```json
{
  "type": "https://ecommerce.local/errors/validation",
  "title": "Dữ liệu không hợp lệ",
  "status": 400,
  "code": "eCommerce:Inventory:0010",
  "details": [
    { "field": "lines[0].quantity", "message": "Số lượng phải lớn hơn 0." },
    { "field": "warehouseId", "message": "Kho không hợp lệ." }
  ]
}
```

**Envelope ABP đang chạy (đo `apps/admin-web/lib/api-error.ts:13-26`, 01/12/2026):**

```json
{
  "error": {
    "code": "eCommerce:Inventory:0010",
    "message": "…",
    "details": "…",
    "validationErrors": [
      { "message": "Số lượng phải lớn hơn 0.", "members": ["Lines[0].Quantity"] }
    ]
  }
}
```

**ASP.NET `ValidationProblemDetails` (`[ApiController]` tự trả 400):**

```json
{ "title": "One or more validation errors occurred.", "status": 400, "errors": { "Code": ["Mã là bắt buộc."] } }
```

**Chuẩn hoá (`normalizeApiFailure`)** — thứ tự ưu tiên, không trộn:

| # | Nguồn | Cách đọc | Đích |
|---|---|---|---|
| 1 | `body.details` **mảng** `{field,message}` | mỗi phần tử | `fieldErrors[field]` gộp bằng `" · "` |
| 2 | `body.error.validationErrors[]` | mỗi `members[i]` nhận `message` | `fieldErrors[members[i]]` gộp bằng `" · "` |
| 3 | `body.errors` (object) | mỗi khoá nhận mảng message | `fieldErrors[key]` gộp bằng `" · "` |
| 4 | `body.error.message` / `body.message` / `body.title` / `body.error.details` (chuỗi) | chuỗi đầu tiên không rỗng | `message` (không phải field) |
| 5 | không khớp | — | `formErrors` chứa `message`, **không** nuốt |

- **Kiểu chốt (`01` §14.4):** `fieldErrors` là `Record<string, string>` — **không** phải `string[]`; `setError(name, { message })` dùng
  trực tiếp. Thứ tự gộp ổn định theo thứ tự nguồn để test so chuỗi được.

- **Khoá field** chuẩn hoá: bỏ `[`/`]` thành `.`, gộp `.` lặp, Pascal → camel từng đoạn (`Lines[0].Quantity` → `lines.0.quantity`).
  Ghép theo thứ tự: **chính xác** → **không phân biệt hoa/thường** → **`fieldMap` của app** (`{ "Quantity": "lines.0.quantity" }`).
  Không khớp ⇒ `formErrors` + hiện trong tóm tắt; **không** bỏ. `code` lấy `body.error.code` rồi `body.code`.
- **Hiện trạng phải sửa ở app (không phải `WP-46`):** `docLoiApi` hiện **gộp** message và **bỏ `members`** (`api-error.ts:43-46`),
  nên chưa gắn được lỗi field. Khi `WP-47+` chuyển form, app phải: gọi `normalizeApiFailure` (từ `@ecommerce/ui`) **hoặc** mở rộng
  `docLoiApi` trả thêm `fieldErrors`; server action trả `{ fieldErrors, message, code }` cho client. Việc này thuộc app/arch — ghi §8 AQ3.
- **Bảo mật/nội dung:** không hiện stack/URL nội bộ; `detail`/`traceId` không đưa lên UI; message do API trả có thể chứa tiếng Anh —
  UI hiện nguyên văn + `code` để tra cứu, **không** tự dịch message nghiệp vụ.

#### 3.2.5 Ma trận trạng thái form

| Thành phần | default | hover | focus-visible | active | disabled | loading | invalid |
|---|---|---|---|---|---|---|---|
| `Form` | — | — | — | — | `disabled` chặn control con | `isSubmitting` chặn submit | hiện tóm tắt |
| `FormItem` | nhãn + hint | — | ring của control | — | control disabled | — | `aria-invalid` + lỗi `role=alert` |
| `FormErrorSummary` | ẩn | mục hover gạch chân | outline mục | — | — | — | `role=alert` |
| `MoneyInput`/`QuantityInput` | `--surface` + viền `--border-strong` | viền `--text` | `--focus-ring-color` + `--focus-ring` | — | `--surface-alt` + `--text-disabled` | — | viền `--danger` + lỗi `--danger-on-soft` |
| `BarcodeInput` | như `Input` + nút quét | như `Input` | ring | — | nút quét disabled | — | như `Input` |
| `PhoneInput` | như `Input` | viền `--text` | ring | — | như `Input` | — | như `Input` |
| `DateRange` | trigger như `Input` | viền `--text` | ring | lịch chọn | ngày `--text-disabled` | — | `labels.invalidRange` |
| `SelectAsync` | trigger như `Input` | viền `--text` | ring | mục active | disabled | spinner trong popup | `labels.error` |

### 3.3 Ô nhập chuyên biệt

#### 3.3.1 `MoneyInput`

- **Giải phẫu:** bọc `Input` primitive (`04` §3.2.3) + `inputMode="numeric"` + `autoComplete="off"`; nội dung hiển thị = chuỗi đã nhóm;
  `text-align: right` + `font-variant-numeric: var(--font-variant-numeric)` (tiền căn phải — `04` §3.2, `05` §3.15); không icon mặc định.
- **Cách nhập (đề xuất, kiểm bằng test):** giữ **raw** = chữ số; khi render, chèn dấu nhóm theo locale (`format.money`) và đặt lại caret
  bằng cách đếm số chữ số trước caret cũ; khi focus, vẫn hiện nhóm (không nhảy sang raw) để người dùng thấy số lớn.
- **Dấu nhóm:** `vi` `.`; `en` `,`. Chấp nhận **cả** `.`/`,`/khoảng trắng làm nhóm khi nhóm đúng 3 chữ số; dấu không đúng nhóm ⇒ lỗi.
- **Ca biên (mỗi dòng là ca test):**

| Nhập | Kết quả | Ghi chú |
|---|---|---|
| rỗng | `null` | khác `0`; placeholder `labels.placeholder` |
| `0` | `"0"` hợp lệ | `allowZero` mặc định true |
| `150000` | `"150000"`; hiện `150.000` (`vi`) | `D-347` Q1 |
| `1.470.000` | `"1470000"` | nhóm đúng |
| `1.470,5` | lỗi | có phần lẻ |
| `1,5` | lỗi | nhóm không đủ 3 (không đoán 1500/1,5) |
| `-5000` | lỗi | âm bị chặn mặc định |
| `abc` | giữ giá trị cũ + lỗi | dán/gõ chữ |
| `1234567890123456` (16 số) | lỗi | vượt 15 chữ số |
| ` 12 000 ` | `"12000"` | bỏ khoảng trắng nhóm |

- **API/giá trị:** `value: string | null`, `onValueChange(raw: string | null)`; app chuyển `Number(raw)` hoặc chuỗi thập phân khi gọi API.
  Không gửi chuỗi có dấu nhóm.
- **Không hỗ trợ:** phần thập phân (VND 0 lẻ — `rec-003` BR-005); đa tiền tệ; quy đổi tỷ giá; `₫` trong ô (chỉ tổng).

#### 3.3.2 `QuantityInput`

- **Giải phẫu:** như `MoneyInput`; `inputMode="decimal"`; căn phải + tabular; hiển thị qua `format.qty` (3 lẻ); có thể kèm đơn vị (`unitLabel`
  prop, chữ `--text-muted-strong` 13px) — **không** tự lấy ĐVT từ API.
- **Phân tách theo locale:** `vi` `.` = nhóm nghìn, `,` = thập phân; `en` `,` = nhóm, `.` = thập phân. Dấu **không thuộc locale** ⇒ lỗi;
  không tự đảo để tránh hiểu sai.
- **Chuẩn hoá giá trị:** chuỗi dùng `.` làm dấu lẻ, không nhóm (`"1250.5"`, `"0.001"`); tối đa 3 chữ số lẻ (bỏ `0` thừa cuối: `1,2500` ⇒ lỗi
  vì 4 chữ số lẻ; `1,200` ⇒ `"1.2"`).
- **Ca biên:**

| Nhập (locale vi) | Kết quả | Ghi chú |
|---|---|---|
| rỗng | `null` | khác `0` |
| `0` | `"0"` | `allowZero` mặc định |
| `1.250` | `"1250"` | nhóm nghìn |
| `1,25` | `"1.25"` | 2 lẻ |
| `1,250` | `"1.25"` | **3 lẻ ở vi** — không phải 1250 |
| `1,2500` | lỗi | 4 lẻ |
| `1.2,5` | lỗi | trộn dấu |
| `-2,5` | lỗi trừ khi `allowNegative` | dòng điều chỉnh |
| `abc` | giữ cũ + lỗi | — |

- **Không hỗ trợ:** làm tròn tự động; quy đổi ĐVT (kg↔g); tính tổng (bên gọi/`EditableGrid`).

#### 3.3.3 `BarcodeInput`

- **Giải phẫu:** `Input` + `IconButton` quét (icon Phosphor `Barcode`, `aria-label` qua props) ở cuối; `autoFocus?`; `clearOnScan` mặc định true.
- **Hành vi:** `Enter` có giá trị ⇒ `preventDefault` + `onScan(value)` + xoá + focus; Enter rỗng ⇒ để form submit; `Escape` xoá ô (nếu
  `clearOnEscape`, mặc định true). **Không** debounce, **không** tự quét khi dán. Mã trùng quét 2 lần ⇒ `onScan` 2 lần (bên gọi +1 SL).
- **Không hỗ trợ:** máy quét không gửi Enter (cần heuristic thời gian/thư viện — không làm v1); camera quét; sinh mã vạch (`WP-49`).

#### 3.3.4 `PhoneInput`

- **Giải phẫu:** `Input` + `inputMode="tel"` + `autoComplete="tel"`; hiển thị raw (không nhóm đẹp — `03` §5.3).
- **Chuẩn hoá:** bỏ khoảng trắng/`.`/`-`/`(`/`)`; `+84` đầu ⇒ `0` + phần còn lại (một lần); giữ các chữ số còn lại.
- **Hợp lệ:** `^0\d{9,10}$` (10–11 chữ số, bắt đầu `0`); sai ⇒ lỗi “Số điện thoại phải có 10–11 chữ số và bắt đầu bằng 0”; rỗng hợp lệ
  trừ khi `required`. **Không** tự cắt chuỗi dài; hiện lỗi.
- **Không hỗ trợ:** chọn mã quốc gia; định dạng theo nhà mạng; tách đầu số.

#### 3.3.5 `DateRange`

- **Giải phẫu:** trigger giống `Input` (cao `--control-h`) hiển thị `from – to` (`dd/MM/YYYY`) hoặc `placeholder`; mở `Popover` chứa lịch
  `DatePicker mode="range"`; nút “Xoá” (`IconButton`, `labels.clear`). Kích thước popover theo `DatePicker` (`04` §3.3.9); không tự đặt.
- **Giá trị:** `{ from: Date | null, to: Date | null }`; `onChange` phát **cả cặp** khi chọn đủ hoặc khi xoá; chọn một đầu ⇒ trạng thái
  “đang chọn” nội bộ. `to < from` ⇒ `invalid` + `labels.invalidRange`; **không** hoán đổi; vẫn phát để schema chặn.
- **Presets (tuỳ chọn):** `presets?: { label: string; days: number }[]`, bấm ⇒ tính ngày trong **component** theo ngày lịch (không múi giờ),
  gọi `onChange`; mặc định **không** có (Nhanh chưa đo danh sách preset).
- **Không hỗ trợ:** chọn giờ; múi giờ; nghiệp vụ biên ngày (`todayVn`, `vnDateToUtcIso` ở app); khoảng mở vô hạn (dùng `null`).

#### 3.3.6 `SelectAsync`

- **Giải phẫu:** dùng `Combobox` primitive (`04` §3.3.8): trigger giống `Input` + nút mở; popup `--surface-overlay`, `--shadow-md`,
  `--z-dropdown`, radius `--radius`, cao tối đa 320 (đề xuất); item cao `--control-h`; loading = `Spinner` + `labels.loading`; rỗng =
  `labels.empty`; lỗi = chữ `--danger-on-soft` + `labels.retry`.
- **Dòng dữ liệu:** `SelectAsyncOption = { value: string; label: string; description?: string; disabled?: boolean }`;
  `loadOptions(query, { signal, cursor })` trả `{ items, hasMore?, nextCursor? }`; `loadSelected(value)` trả option để hiện nhãn ban đầu.
- **Hành vi:** mở ⇒ nạp `query=""` nếu `loadOnOpen` (mặc định true); gõ ⇒ debounce `300ms`; request cũ bị `abort()`; phản hồi có
  `requestId` cũ ⇒ bỏ; `hasMore` + cuộn cuối/`onLoadMore` nạp tiếp; chọn ⇒ đóng (trừ `multiple`), trả focus trigger; `multiple` ⇒ chip
  chỉ đọc + nút xoá `aria-label`.
- **Cache:** mặc định `Map` trong instance theo `query`; **không** đọc/ghi `localStorage` (BR-05); app có thể truyền `cache` để chia sẻ.
- **Không hỗ trợ:** tự gọi API/BFF; tự tạo option “Tạo mới”; phân trang server tự động ngoài `hasMore`; search tiếng Việt không dấu
  (server/BFF quyết).

### 3.4 Bộ trạng thái trang

#### 3.4.1 `EmptyState`

- **Giải phẫu:** khối căn giữa, padding dọc `--space-10` (40), `max-width` 480 (đề xuất — chưa đo); icon tuỳ chọn 32px `--text-muted-strong`;
  tiêu đề `--font-size-lg` (16)/`--fw-semibold` `--text`; mô tả `--font-size-sm` (13) `--text-muted-strong`; hành động dưới (thường 1 nút
  `Button variant="primary"` hoặc `secondary`). Tiêu đề mặc định `h3` (`titleAs` đổi được). **Không** `role="alert"`, **không** icon lỗi.
- **Rỗng ≠ rỗng-do-lọc:** component không tự biết; app truyền tiêu đề/mô tả khác (`05` §5.2). Story minh hoạ cả hai.
- **Compact:** giảm padding dọc `--space-6`; cỡ chữ giữ nguyên (`AQ9`).

#### 3.4.2 `ErrorState`

- **Giải phẫu:** khối `role="alert"`; icon `WarningCircle` 32 `--danger`; tiêu đề `labels.title` (“Có lỗi xảy ra”); mô tả `description`
  (app truyền, đã lọc nội dung nội bộ); **mã lỗi** `code` (nếu có) ở `--font-size-2xs` (11) `--text-muted-strong` + `font-variant-numeric`;
  danh sách `details` (nếu nhiều lỗi) dạng `ul` 13px; nút “Thử lại” `Button variant="secondary"` + `retrying` ⇒ `loading`/chặn lặp.
  Không hiện stack/URL/`traceId`.
- **Phân biệt:** lỗi **tải** khối/trang dùng `ErrorState`; lỗi **gửi form** dùng `FormErrorSummary`/`Toast`; lỗi field ở `FormItem`.

#### 3.4.3 `PageSkeleton`

- **Giải phẫu theo `variant`:**
  - `list`: khối tiêu đề (rộng 240, cao 24) + 3 tab (rộng 96, cao 34) + hàng lọc 4 ô (cao `--control-h`) + đầu bảng (cao `--table-header-h`)
    + `rows` dòng (mặc định 8, cao `--row-h`), mỗi dòng 5 khối cột.
  - `detail`: header + grid `minmax(0,1fr) 320px` + 3 khối description + rail 3 khối (giống `DetailLayout`).
  - `form`: header + 2 cột, 6 cặp nhãn (13) + ô (cao `--control-h`) + 1 khối textarea 3 dòng + thanh lưu đáy.
  - `dashboard`: 4 thẻ KPI (cao 96) + khối chart (cao 220) + bảng 5 dòng.
- **Trạng thái:** gốc `role="status"` + `aria-busy="true"` + `<span class="visually-hidden">{label}</span>`; mỗi `Skeleton` `aria-hidden`;
  dưới reduce → tĩnh; không nhấp nháy > 3 Hz (`04` BR-21).
- **Không** dùng `PageSkeleton` cho khối nhỏ (dùng `Skeleton` primitive hoặc `Spinner` có nhãn).

#### 3.4.4 `ConfirmDialog`

- **Giải phẫu:** `AlertDialog` primitive (`04` §3.3.5), rộng `sm` 400 (đề xuất); tiêu đề 16/600; mô tả 14 `--text`; nếu
  `requireTypedText` ⇒ `Label` (`labels.typeToConfirm(requireTypedText)`) + `Input` (so khớp **chính xác**, phân biệt hoa/thường) + gợi ý
  chuỗi cần gõ ở `--text-muted-strong`; `error` (nếu có) hiện `Alert tone="danger"` trong hộp; footer: `Cancel` trái (`Button secondary`),
  `Confirm` phải (`Button danger` khi `tone="danger"`, `primary` khi `default`), `loading` khi pending.
- **Hành vi:** focus mặc định **Cancel**; `Esc` = Cancel (AlertDialog không đóng bằng overlay); click overlay **không** đóng; đóng ⇒ trả focus
  trigger; `onConfirm` async lỗi ⇒ hộp **không** đóng + `error` + mở lại nút; double-click ⇒ 1 lần (BR-10).
- **Không hỗ trợ:** form dài trong hộp (dùng `Dialog`); `requireTypedText` cho hành động không phá huỷ (không cấm, nhưng không khuyến nghị).

#### 3.4.5 `ApiError → Toast`

- `useApiErrorToast()` gọi `useToast()` (`04` §3.3.7); toast tone `error`, `aria-live="assertive"`, tự đóng **8000ms** (đề xuất theo `04`),
  tối đa 3 cùng lúc; nội dung = `message`; mã lỗi 11px `--text-muted-strong`; nút đóng `labels.close`.
- **Không** toast khi `failure.fieldErrors` có phần tử (lỗi đã ở ô); khi vừa có field vừa có form-error ⇒ toast **chỉ** phần form-error.
- `status` 401 ⇒ app điều hướng đăng nhập (không toast); 403 nghiệp vụ ⇒ toast **kèm `code`** để tra cứu (không chỉ “403” — `api-error.ts:8-9`).

### 3.5 Phần bổ sung

#### 3.5.1 `FileUpload` (Dropzone)

- **Giải phẫu vùng thả:** viền nét đứt `2px var(--border-strong)`, radius `--radius`, nền `--surface`, padding `--space-6` (24), căn giữa;
  icon 24 `--text-muted-strong`; dòng chính 14/500 `--text` (`labels.dropzone`); dòng phụ 12 `--text-muted-strong` (định dạng + cỡ tối đa);
  nút “Chọn tệp” `Button variant="secondary" size="sm"`. Khi kéo qua: viền `--action-primary`, nền `--primary-soft` (**kèm** đổi viền — không
  chỉ màu). `:focus-visible` ring chuẩn. Ẩn `input[type=file]` bằng `sr-only`, nối `id` với vùng bấm (`Label`/`htmlFor`) để bàn phím dùng được.
- **Danh sách tệp:** mỗi tệp một hàng: thumbnail (nếu ảnh) 40×40 radius `--radius-sm`; tên 14 (cắt `…` + `title`); meta 12 `--text-muted-strong`
  (cỡ/loại); trạng thái `Badge` (`neutral`/`success`/`danger`); `Progress` khi đang tải; nút “Thử lại”/“Xoá” là `IconButton` có `aria-label`.
- **Trạng thái:** `idle` · `drag-over` · `uploading` (Progress + `aria-busy`) · `error` (Badge danger + lý do) · `done` (Badge success) ·
  `disabled` (nền `--surface-alt`, chặn chọn).
- **Giới hạn (đề xuất — chưa đo Nhanh):** `maxSizeBytes` 5 MB/tệp; `maxFiles` 1 (đặt `multiple` để nhiều); ảnh: `image/png`, `image/jpeg`,
  `image/webp`; chứng từ: `application/pdf`. App truyền `accept` thay vì mặc định nghiệp vụ.
- **Không** upload/đọc nội dung nếu không có `upload`; **0** API (BR-05); không nén ảnh (việc app/BE).

#### 3.5.2 `ImageGallery`

- **Giải phẫu:** `ul` grid `repeat(auto-fill, minmax(160px, 1fr))`, gap `--space-3`; mỗi `li` thẻ tỉ lệ 1:1, `object-fit: cover`, viền
  `--border-card`, radius `--radius`, `--shadow-sm`; góc trên trái: số thứ tự (`Badge neutral`) + “Ảnh đại diện” (`Badge primary`) khi `isCover`;
  dưới ảnh: hàng nút `IconButton size="sm"` (sang trái, sang phải, đặt đại diện, xoá) + ô `alt` (nhãn `labels.alt`) khi `editableAlt`.
- **Đổi thứ tự:** nút trái/phải; `Alt+ArrowLeft/Right` khi mục đang focus; ảnh đầu không có nút trái bật, ảnh cuối không có nút phải bật;
  sau đổi, focus giữ ở nút tương ứng của ảnh đã di chuyển (tránh mất focus).
- **Xem lớn:** bấm ảnh mở `Dialog` (focus trap + Esc + trả focus) — ảnh `img` có `alt` bắt buộc; không tự tải bản lớn khác.
- **Rỗng:** `EmptyState` (`Image` icon, `labels.empty`) + nút “Thêm ảnh” (app mở `FileUpload`/hộp chọn); `readOnly` ẩn nút nhưng giữ xem.
- **Không:** kéo-thả; upload; xoá cứng tệp server (chỉ phát `onRemove`).

#### 3.5.3 `ImportWizard`

- **Khung:** `max-width` 960 (đề xuất); `Steps` ngang ≥ 1280 / dọc ≤ 1024; thân trong `Card`; footer cố định đáy: `Quay lại` trái,
  `Tiếp`/`Hoàn tất` phải (chính), `Huỷ` ghost trái ngoài cùng; `Progress` ở bước 1–3 khi parse/validate (không xác định ⇒ dải chạy).
- **Bước 1 — Chọn tệp:** `FileUpload` 1 tệp + `accept` (app truyền: `.csv`, `.xlsx`); link “Tải tệp mẫu” (`downloadTemplate`) nếu có;
  chọn xong ⇒ `parseFile` chạy, hiện số dòng + tên cột; lỗi parse ⇒ `Alert danger` + giữ tệp để chọn lại.
- **Bước 2 — Ghép cột:** bảng 2 cột “Trường đích” / “Cột trong tệp”; `required` có dấu `*` + `Select` placeholder “Chọn cột”; nút “Tự động ghép”
  (`suggestMapping`); trùng một cột nguồn cho 2 trường đích ⇒ cảnh báo (không chặn nếu app cho phép); thiếu trường bắt buộc ⇒ `Tiếp` disabled + lý do.
- **Bước 3 — Xem trước + lỗi dòng:** bảng `Table` primitive 50 dòng đầu (đề xuất) với cột “Dòng” (số do caller cấp) + cột trạng thái
  (`Badge success`/`danger`) + các cột đã ghép; tóm tắt “X dòng hợp lệ · Y dòng lỗi”; danh sách **mọi** lỗi (không chỉ dòng đầu) mỗi mục
  “Dòng {n} · {field} · {message}”; nút “Tải danh sách lỗi” (`downloadErrors`). `allOrNothing` + lỗi > 0 ⇒ `Tiếp` disabled + câu
  “Có {n} dòng lỗi — chưa ghi dòng nào”.
- **Bước 4 — Xác nhận:** tóm tắt số dòng/số cột + nhắc all-or-nothing; nút `Hoàn tất` (loading, chống lặp); `Huỷ` trở về (giữ dữ liệu nếu
  `canResume`).
- **Bước 5 — Kết quả:** 3 khối tách **thành công / bỏ qua / lỗi** (Badge tông + số, **không** gộp); danh sách lỗi còn lại + tải CSV lỗi;
  “Làm lại” (reset) / “Đóng” (`onClose`). Lỗi toàn lượt ⇒ `Alert danger` + mã lỗi.
- **Bàn phím/a11y:** mỗi bước focus tiêu đề bước (`tabIndex=-1`) + `aria-live="polite"` “Bước {i}/{n}: {title}”; `Steps` `aria-current="step"`;
  bảng vai trò bảng thật; lỗi dòng có chữ (không chỉ màu).
- **Không:** parse/đọc tệp trong gói; ghi DB; tự sinh CSV lỗi (caller); điều hướng route.

#### 3.5.4 `Wizard` (+ `WizardStep`)

- **Khung:** `Steps` + vùng nội dung `Card` + footer như `ImportWizard`; `Progress` chỉ khi có bước async dài (tuỳ chọn).
- **Giải phẫu bước:** `WizardStep` nhận `id` + `children`; ẩn bước không hiện (`hidden`/không render) nhưng **giá trị form vẫn ở `useForm`
  ngoài** (`shouldUnregister: false` — BR-28). Trạng thái bước do `stepErrors`/`canGoNext` quyết; bước lỗi hiện `Alert danger` đầu bước.
- **Hành vi:** `Quay lại` (trừ bước 1); `Tiếp` gọi `canGoNext` (sync/async; pending chặn lặp); `Hoàn tất` chỉ ở bước cuối; `Huỷ` gọi
  `onCancel`; đổi bước focus tiêu đề + thông báo; **không** đổi URL (app có thể sync `?step=` ngoài component).
- **Không:** tự giữ state form; tự validate schema (dùng `canGoNext` của app/schema); tự submit API.

#### 3.5.5 `CascadeSelect`

- **Giải phẫu:** một hàng các cấp (`display: grid; grid-template-columns: repeat(n, minmax(0, 1fr)); gap: var(--space-3)`), mỗi cấp là
  `Label` + (`Select` hoặc `Combobox` khi `searchable`) + hint/error; ≤ 1024 xếp **một cột**. Placeholder từng cấp (`levels[i].placeholder`).
- **Trạng thái cấp:** `disabled` (chưa có cha) · `loading` (Spinner trong trigger/popup) · `empty` (“Không có lựa chọn”) · `error` (chữ
  `--danger-on-soft` + “Thử lại”) · `selected`.
- **Hành vi:** nạp cấp 0 khi mount; chọn cấp i ⇒ `onChange` mảng mới (cắt các cấp sau về `null`), xoá option cũ, nạp cấp i+1, focus cấp i+1
  sau khi nạp xong (nếu có option); huỷ request cũ bằng `AbortSignal`; đổi cha nhanh ⇒ chỉ kết quả mới nhất áp.
- **Địa chỉ 2 cấp:** app truyền `levels` = Tỉnh, Phường/Xã; `loadOptions` đóng gói `schemaVersion` + BFF. **3 cấp**: chỉ khi app truyền
  (dữ liệu cũ — `addr-001` D3 cấm dùng huyện cho địa chỉ mới; component không tự quyết).
- **Không:** tự gọi API; tự chọn mặc định; nhập tay; mã trần không `schemaVersion`.

#### 3.5.6 `TemplateEditor`

- **Khung:** 2 cột `minmax(0,1fr) minmax(0,1fr)` gap `--space-4` ≥ 1280; ≤ 1024 xếp dọc (soạn trên, xem trước dưới). Trái: các trường
  (`fields`, mặc định 1 `body` nhiều dòng) + thanh biến; phải: `Card` xem trước + ô dữ liệu mẫu.
- **Trường soạn:** mỗi `field` là `Label` + `Textarea` (`rows` mặc định 8; `maxLength`); **không** `contenteditable`/rich-text; chèn biến vào
  trường **đang focus** tại `selectionStart` (nếu chưa focus trường nào ⇒ trường đầu), đặt caret sau chuỗi chèn và giữ focus.
- **Thanh biến:** nhóm theo `variables[].group` (nếu có); mỗi biến `Button variant="secondary" size="sm"` chứa `{{name}}` (mono) + nhãn;
  `aria-label` `labels.insert(variable.label)`; tooltip `Tooltip content="{{name}}"`. Biến **bắt buộc** có dấu `*` (chỉ báo, không chặn chèn).
- **Kiểm nội dung:** quét `{{…}}`: token ngoài whitelist ⇒ `Alert tone="warning"` liệt kê `labels.unknown(names)`; `{{` chưa đóng ⇒
  `Alert tone="danger"` `labels.unclosed`; `blockUnknown` (mặc định `true` khi có `variables`) ⇒ nút gửi/xem trước của **app** cần kiểm
  `editorState.valid` (component phát `onValidityChange`). Không tự sửa nội dung người dùng.
- **Xem trước:** mặc định **cục bộ**: thay `{{name}}` bằng `sampleData[name]` (hoặc `variables[].sample`), render dạng **text** (`white-space: pre-wrap`),
  token lạ/chưa đóng bọc `<span>` cảnh báo (nền `--danger-soft`, chữ `--danger-on-soft`); **không** `dangerouslySetInnerHTML`.
  Nếu app truyền `renderPreview` ⇒ component gọi hàm và render `ReactNode` trả về (app chịu trách nhiệm sanitize nếu là HTML).
- **Ô dữ liệu mẫu:** một ô cho mỗi biến **đang dùng** (không phải toàn bộ whitelist), nhãn `{{name}}`; chỉ để xem trước, không gửi.
- **Không:** thư viện soạn thảo; kéo-thả biến; chèn ảnh/nhúng HTML; tự publish/gọi API.

### 3.6 Mẫu trang

#### 3.6.1 `Templates/CRUD/Tao`

- **Bố cục:** `PageHeader` (Breadcrumb + tiêu đề 20/600 + mô tả 13 + hành động phải) → `Form` → grid `minmax(0,1fr) 320px` gap `--space-4`:
  main = các `Card` section (mỗi section tiêu đề 16/600 + nội dung `--space-4`), rail = trạng thái/ảnh/tóm tắt (sticky `top: --space-4`);
  footer = thanh lưu **cố định đáy** (nền `--surface`, viền trên `--border`, padding `--space-3 --space-6`, cao đề xuất 56/48) với
  `Huỷ` (ghost) trái, `Lưu nháp` (secondary) + `Lưu` (primary) phải.
- **Trường:** `FormItem` + `Input`/`Select`/`MoneyInput`/`QuantityInput`/`DatePicker`/`FileUpload`/`ImageGallery`/`EditableGrid` (dòng hàng).
  Section dài (form sản phẩm 9 loại) dùng `Accordion` (`04b` BR-35), mở section bắt buộc theo `Type`.
- **Trạng thái:** `loading` ban đầu (nếu sửa) = `PageSkeleton variant="form"`; `submitting` = nút loading + control disabled; `serverError` =
  lỗi field + `FormErrorSummary`; `dirty` = chỉ báo cạnh tiêu đề; rời trang khi dirty ⇒ `ConfirmDialog`.
- **Story:** `Default`, `ValidationError`, `ServerError`, `Submitting` (dữ liệu giả; không API).

#### 3.6.2 `Templates/CRUD/Sua`

- Như `Tao` + `defaultValues` từ dữ liệu; hiện `updatedAt`/`RowVersion` (nếu có) ở rail; `Conflict` (409/lạc hậu) ⇒ `Alert danger` +
  nút “Tải lại” (app cấp) — component chỉ hiện; `Dirty` ⇒ `ConfirmDialog` khi rời; `DeleteAction` trong rail ⇒ `ConfirmDialog` (gõ tên nếu app đặt).
- **Story:** `Default`, `Dirty`, `Conflict`, `DeleteAction`.

#### 3.6.3 `Templates/CRUD/Xoa`

- **Bố cục:** trang chi tiết ngắn + nút `Xoá` (danger) mở `ConfirmDialog` `requireTypedText` (tên bản ghi) → xác nhận ⇒ `Toast` thành công
  (tone success) → app điều hướng danh sách. Lỗi ⇒ hộp còn mở + `Alert danger` + mã lỗi; double-click ⇒ 1 lần.
- **Story:** `Default` (hộp mở), `RequireTyped`, `Pending`, `Error`.

#### 3.6.4 `Templates/NhapExcel`

- `PageHeader` + `ImportWizard` (5 bước); dữ liệu giả cho `parseFile`/`validateRows`/`onCommit` (không API). Story `Upload`, `MapColumns`,
  `PreviewErrors` (có ≥ 3 lỗi dòng, all-or-nothing), `Result` (tách 3 loại), `AllOrNothing`.

#### 3.6.5 `Templates/CaiDat`

- **Bố cục:** 2 cột `240px minmax(0,1fr)` gap `--space-6`; menu trái là danh sách mục (mục chọn nền `--primary-soft` + vạch trái 2px
  `--action-primary`, chữ `--text`, không chọn `--text-muted-strong`); phải là các `Card` cài đặt (tiêu đề + mô tả + trường + nút lưu).
  ≤ 1024 menu thành hàng ngang cuộn hoặc select (đề xuất: select) — không tràn.
- **Thanh lưu:** mỗi Card có nút lưu riêng (không thanh toàn trang) để tránh lưu nhầm mục; `dirty` chỉ báo trong Card.
- **Story:** `Default`, `Dirty`, `Saved` (Toast), `Loading` (PageSkeleton form).

### 3.7 Theme tối, compact và tương phản

- **Tối:** mọi component đọc token ngữ nghĩa; đổi nhờ `[data-theme="dark"]` của `packages/ui` (`02` §3.10); **không** component nào kiểm theme
  hay hardcode màu sáng. Story tối chạy trong iframe Storybook; app `apps/admin-web` vẫn phát sáng tới `WP-51` (`D-344` P2-#1).
- **Compact:** chỉ `--control-h` 36→32 và `--row-h` 52→40 (`02` §3.11); form không đổi thang chữ/padding (`AQ9`); thanh lưu 56→48 (đề xuất);
  `PageSkeleton` đọc `--row-h` nên tự nén.
- **Bảng cặp tương phản (nguồn `02` §2.1/§3.10; riêng cặp chữ lỗi `--danger-on-soft` lấy `04` §3.5 theo `D-355`):**

| Cặp dùng trong `WP-46` | Sáng | Tối | Đạt |
|---|---|---|---|
| Chữ thường `--text` / `--surface` | 17.85 | 11.87 | 4.5 ✓ |
| Nhãn/hint `--text-muted-strong` / `--surface` | 7.06 trên app | 9.85 | 4.5 ✓ |
| Hint trên nền nhạt `--text-muted-strong` / `--surface-alt` | 6.92 | 8.43 | 4.5 ✓ |
| Chữ lỗi `--danger-on-soft` / `--surface` | **8.31** (trên app 7.74) | **7.71** (trên app 9.41) | 4.5 ✓ (`D-355`) |
| Viền lỗi `--danger` / `--surface` | 3.76 | 5.29 | UI 3 ✓ |
| Viền control `--border-strong` / `--surface` | 4.76 (trên app 4.43) | 3.07 | UI 3 ✓ |
| Focus ring `--focus-ring-color` / `--surface` | 4.90 | 5.75 | UI 3 ✓ |
| Nút chính `--action-primary-fg` / `--action-primary` | **5.48** | **5.48** | 4.5 ✓ (`D-356`) |
| Nút nguy hiểm `--action-danger-fg` / `--action-danger` | 6.47 | 6.47 | 4.5 ✓ |
| Badge trạng thái `--<tone>-on-soft` / `--<tone>-soft` | 7.29 / 7.60 / 6.68 / 8.01 | 7.58 / 7.37 / 8.85 / 8.36 | 4.5 ✓ |
| Mã lỗi `--text-muted-strong` / `--surface-app` | 7.06 | 12.02 | 4.5 ✓ |
| Vùng thả `--border-strong` / `--surface` | 4.76 | 3.07 | UI 3 ✓ |
| Nền kéo-qua `--primary-soft` + viền `--action-primary` | 4.82 (vạch/nền tương tự `04b` §3.2) | cần `a11y` đo ở `U46-3` | chờ đo |
| `Progress` `--action-primary` / `--surface-alt` | cần `a11y` đo ở `U46-3` | cần đo | chờ đo |
| `Skeleton` `--surface-alt` / `--surface` | trang trí (`aria-hidden`) | trang trí | — |

- Cặp **chưa** có trong bảng `02` (nền kéo-qua, `Progress`, viền `--border-card` trên `--surface-app`) ⇒ `a11y` đo ở `U46-3`, không suy đoán.
- **Không** dùng `--text-muted` trên `--surface-app`/`--surface-alt` (4.43 < 4.5 — `02` E2); hint/nhãn phụ dùng `--text-muted-strong`.

---

## §4. Hành vi

### 4.1 Bàn phím (ma trận — mỗi dòng là yêu cầu test)

| Thành phần | Phím | Hành vi |
|---|---|---|
| `Form` | `Enter` trong `Input`/`Select` | submit form (trừ `Textarea`, `BarcodeInput` có giá trị — BR-13) |
| | `Tab`/`Shift+Tab` | theo thứ tự DOM qua mọi ô/nút; không bỏ qua ô disabled |
| `FormErrorSummary` | `Tab` tới từng mục; `Enter`/`Space` | focus ô lỗi tương ứng + cuộn tới |
| `MoneyInput`/`QuantityInput` | chữ số, `,`/`.`, `Backspace`; `Tab` rời | caret giữ vị trí theo số chữ số; `Escape` khôi phục giá trị trước khi sửa (nếu `revertOnEscape`, mặc định false) |
| `BarcodeInput` | `Enter` có giá trị | `onScan` + xoá + focus; **không** submit |
| | `Escape` | xoá ô (mặc định) |
| `PhoneInput` | chữ số; `Tab` rời | chuẩn hoá khi blur |
| `DateRange` | `Enter`/`Space` mở; mũi tên chọn ngày; `PageUp/Down` đổi tháng; `Home/End`; `Esc` đóng | theo `DatePicker` (`04` §4.1); trả focus trigger |
| `SelectAsync` | `Enter`/`Space`/`ArrowDown` mở; gõ lọc; `ArrowUp/Down`; `Home/End`; `Enter` chọn; `Esc` đóng | theo `Combobox` (`04` §4.1); trả focus trigger |
| `ConfirmDialog` | `Tab`/`Shift+Tab` trong hộp; `Esc` = Cancel; `Enter` kích hoạt nút focus | focus mặc định Cancel; trả focus trigger |
| `FileUpload` | `Tab` tới vùng thả; `Enter`/`Space` mở hộp chọn; `Tab` tới từng nút tệp; `Delete` xoá mục đang focus (nếu cho phép) | không trap focus |
| `ImageGallery` | `Tab` qua nút từng ảnh; `Enter`/`Space` kích hoạt; `Alt+ArrowLeft/Right` đổi thứ tự mục đang focus | focus giữ trên nút tương ứng sau khi di chuyển |
| `ImportWizard` | `Tab` qua các nút; `Enter` `Tiếp`/`Hoàn tất`; `Esc` **không** đóng giữa chừng (tránh mất dữ liệu) | đổi bước focus tiêu đề bước |
| `Wizard` | như `ImportWizard` | như trên |
| `CascadeSelect` | `Tab` qua từng cấp; `Enter`/`Space` mở; mũi tên chọn | focus sang cấp con sau khi nạp |
| `TemplateEditor` | `Tab` tới trường/biến/nút; `Enter` chèn biến khi nút focus; gõ tự do trong `Textarea` | không phím tắt rich-text |

Mọi dòng trên là **yêu cầu test** (`user-event`); `a11y` chạy lại ở `U46-3`.

### 4.2 Chuột / cảm ứng

- Hover đổi **nền hoặc viền** (không chỉ đổi chữ); vùng bấm tối thiểu 32×32 cho icon button, 36 cao cho nút/ô.
- `FileUpload`: kéo tệp qua vùng thả (drag-enter/over/leave) không làm nháy; thả ngoài vùng ⇒ bỏ qua; cảm ứng dùng nút chọn (không có kéo).
- `ImageGallery`: bấm ảnh mở xem lớn; nút trái/phải/đại diện/xoá độc lập; không kéo.
- `ConfirmDialog`: click overlay **không** đóng; click nút/`Esc` theo §3.4.4.
- `ImportWizard`/`Wizard`: click bước trên `Steps` chỉ khi `allowStepClick`; mặc định không.

### 4.3 Màn hẹp

- Chuẩn chính **≥ 1280px**: form 2 cột + rail 320; `CascadeSelect` một hàng; `TemplateEditor` 2 cột; mẫu `CaiDat` 2 cột.
- **1024px không vỡ:** form/`DetailLayout`/`CaiDat`/`TemplateEditor` về **một cột**; `ImportWizard` `Steps` dọc; bảng xem trước cuộn ngang
  trong `TableContainer`; `DateRange` popover dùng collision không tràn; `SelectAsync` popup max-height theo viewport.
- Không đổi kích thước control theo viewport (luôn `--control-h`); không ẩn nhãn ở 1024 (không dùng placeholder thay nhãn).

### 4.4 Quyền (ẩn ≠ kiểm quyền)

- `packages/ui` **không** biết quyền (`F9` `nextjs-admin-rules`): component nhận `disabled`/`readOnly`/`canEdit` **do app quyết**.
  Ẩn nút là trải nghiệm, **không** phải kiểm quyền — server action/API **vẫn** kiểm (`requirePermission`).
- `FileUpload`/`ImageGallery`/`TemplateEditor` `readOnly`: ẩn hành động ghi, vẫn xem được; không tự gọi API.
- `ImportWizard` không tự quyết quyền nhập; app kiểm `eCommerce.Reconciliation.Import` (ví dụ `rec-003`) trước khi mở.

### 4.5 Focus, cuộn, chuyển động, URL

- Mở lớp phủ ⇒ focus vào trong; đóng ⇒ trả trigger (BR-23). `Dialog`/`AlertDialog` khoá cuộn nền; `Popover` không modal không khoá.
- Không auto-focus gây nhảy trang khi tải; chỉ focus khi người dùng mở lớp phủ hoặc sau submit lỗi (BR-08).
- Chuyển động vào/ra `--motion-fast`/`--motion-base` + `--ease-*`; dưới reduce ~0; `Progress` không xác định tĩnh dưới reduce (BR-36).
- **URL/state:** form **không** đọc/ghi URL, không thêm tham số (`F4` dành cho danh sách; `D6`). `Wizard`/`ImportWizard` là **controlled**;
  app có thể đồng bộ `?step=` ngoài component — component không tự `router.push`. Không đổi `data-testid`/route/tham số hiện có.

---

## §5. Nội dung

### 5.1 Hợp đồng nhãn (`D-353`)

Pattern **0 chuỗi hiển thị**; app lấy từ `next-intl` rồi truyền `labels`. Để **không thêm namespace thứ 7** ngoài 6 namespace đã chốt ở
`03` §3.2, mọi khoá mới của `WP-46` nằm **trong `common`** dưới các nhánh `form`, `state`, `upload`, `import`, `wizard`, `template`
(ví dụ `common.form.required`, `common.state.empty`, `common.upload.tooLarge`). Khoá **camelCase, ASCII** (`03` §3.2).

| Thành phần | `labels` (khoá → ví dụ `vi` / `en`) |
|---|---|
| `Form` | `summaryTitle` “Không lưu được — kiểm tra các trường được đánh dấu.” / “Could not save — check the highlighted fields.” · `summaryMore(n)` “và {n} lỗi khác” / “and {n} more errors” · `submitting` “Đang lưu…” / “Saving…” |
| `FormItem` (qua app) | `required` “Bắt buộc nhập” / “Required” (dùng ở message; dấu `*` là ký hiệu) |
| `MoneyInput` | `placeholder` “Nhập số tiền” / “Enter amount” · `invalidInteger` “Chỉ nhập số nguyên (VND)” / “Enter a whole number (VND)” · `tooLarge` “Số tiền quá lớn” / “Amount is too large” |
| `QuantityInput` | `placeholder` “Nhập số lượng” / “Enter quantity” · `tooManyDecimals` “Tối đa 3 chữ số thập phân” / “At most 3 decimal places” · `invalid` “Số lượng không hợp lệ” / “Invalid quantity” |
| `BarcodeInput` | `scan` “Quét mã vạch” / “Scan barcode” · `placeholder` “Quét hoặc nhập mã vạch rồi Enter” / “Scan or type a barcode, then press Enter” |
| `PhoneInput` | `placeholder` “Số điện thoại” / “Phone number” · `invalid` “Số điện thoại phải có 10–11 chữ số và bắt đầu bằng 0” / “Phone must have 10–11 digits starting with 0” |
| `DateRange` | `placeholder` “Chọn khoảng ngày” / “Select date range” · `clear` “Xoá” / “Clear” · `invalidRange` “Ngày kết thúc phải sau hoặc bằng ngày bắt đầu” / “End date must be on or after start date” · `from` “Từ ngày” / “From” · `to` “Đến ngày” / “To” |
| `SelectAsync` | `loading` “Đang tải…” / “Loading…” · `empty` “Không tìm thấy kết quả” / “No results” · `error` “Không tải được danh sách” / “Could not load options” · `retry` “Thử lại” / “Retry” · `clear` “Xoá” / “Clear” · `placeholder` “Chọn” / “Select” |
| `EmptyState` | nội dung qua props (`title`, `description`, `action`), không có bộ nhãn mặc định |
| `ErrorState` | `retry` “Thử lại” / “Retry” · `retrying` “Đang thử lại…” / “Retrying…” (title/description/code qua props) |
| `PageSkeleton` | `label` “Đang tải…” / “Loading…” (**bắt buộc**) |
| `ConfirmDialog` | `confirm` “Xác nhận” / “Confirm” · `cancel` “Huỷ” / “Cancel” · `typeToConfirm(text)` “Gõ “{text}” để xác nhận” / “Type “{text}” to confirm” · `confirmMismatch` “Chưa khớp” / “Does not match” · `close` “Đóng” / “Close” |
| `useApiErrorToast` | `close` “Đóng” / “Close” · `errorTitle?` “Có lỗi xảy ra” / “Something went wrong” (nếu app muốn tiêu đề) |
| `FileUpload` | `dropzone` “Kéo tệp vào đây hoặc bấm để chọn” / “Drop files here or click to browse” · `browse` “Chọn tệp” / “Browse” · `hint(max)` “Tối đa {max}” / “Up to {max}” · `remove(name)` “Xoá {name}” / “Remove {name}” · `retry(name)` “Thử lại {name}” / “Retry {name}” · `wrongType(name)` “Định dạng tệp không hỗ trợ: {name}” / “Unsupported file type: {name}” · `tooLarge(name,max)` “Tệp vượt quá {max}: {name}” / “File exceeds {max}: {name}” · `tooMany(max)` “Chỉ chọn tối đa {max} tệp” / “Select at most {max} files” · `uploading` “Đang tải lên…” / “Uploading…” · `failed` “Tải lên thất bại” / “Upload failed” |
| `ImageGallery` | `empty` “Chưa có ảnh” / “No images” · `add` “Thêm ảnh” / “Add image” · `cover` “Ảnh đại diện” / “Cover image” · `setCover` “Đặt làm ảnh đại diện” / “Set as cover” · `moveLeft(n)` “Chuyển ảnh {n} sang trái” / “Move image {n} left” · `moveRight(n)` “Chuyển ảnh {n} sang phải” / “Move image {n} right” · `remove(n)` “Xoá ảnh {n}” / “Remove image {n}” · `alt` “Mô tả ảnh” / “Image description” · `removeTitle` “Xoá ảnh” / “Remove image” · `removeDescription` “Ảnh này sẽ bị xoá khỏi danh sách.” / “This image will be removed.” · `confirm`/`cancel` như `ConfirmDialog` |
| `ImportWizard` | `steps` `[1]` “Chọn tệp”/“Choose file”, `[2]` “Ghép cột”/“Map columns”, `[3]` “Xem trước”/“Preview”, `[4]` “Xác nhận”/“Confirm”, `[5]` “Kết quả”/“Result” · `next` “Tiếp”/“Next” · `back` “Quay lại”/“Back” · `cancel` “Huỷ”/“Cancel” · `commit` “Hoàn tất”/“Finish” · `downloadTemplate` “Tải tệp mẫu”/“Download template” · `autoMap` “Tự động ghép”/“Auto-map” · `targetField` “Trường đích”/“Target field” · `sourceColumn` “Cột trong tệp”/“Source column” · `requiredUnmapped` “Còn trường bắt buộc chưa ghép”/“Required fields are not mapped” · `validSummary(ok,err)` “{ok} dòng hợp lệ · {err} dòng lỗi” / “{ok} valid · {err} invalid” · `rowError(row,field,msg)` “Dòng {row} · {field} · {msg}” / “Row {row} · {field} · {msg}” · `downloadErrors` “Tải danh sách lỗi”/“Download errors” · `allOrNothing(n)` “Có {n} dòng lỗi — chưa ghi dòng nào.” / “{n} invalid rows — nothing was saved.” · `resultOk(n)` “{n} thành công” / “{n} succeeded” · `resultSkipped(n)` “{n} bỏ qua” / “{n} skipped” · `resultFailed(n)` “{n} lỗi” / “{n} failed” · `restart` “Làm lại”/“Start over” · `close` “Đóng”/“Close” |
| `Wizard` | `next` “Tiếp”/“Next” · `back` “Quay lại”/“Back” · `submit` “Hoàn tất”/“Finish” · `cancel` “Huỷ”/“Cancel” · `stepOf(i,n)` “Bước {i}/{n}” / “Step {i} of {n}” · `stepError` “Bước này còn lỗi” / “This step has errors” |
| `CascadeSelect` | `loading` “Đang tải…”/“Loading…” · `empty` “Không có lựa chọn”/“No options” · `error` “Không tải được danh sách”/“Could not load options” · `retry` “Thử lại”/“Retry” (nhãn cấp qua `levels[].label/placeholder`) |
| `TemplateEditor` | `insert(label)` “Chèn biến {label}” / “Insert {label}” · `variables` “Biến có thể dùng” / “Available variables” · `preview` “Xem trước” / “Preview” · `previewEmpty` “Chưa có nội dung để xem trước” / “Nothing to preview” · `sampleData` “Dữ liệu mẫu (chỉ để xem trước)” / “Sample data (preview only)” · `unknown(names)` “Biến ngoài danh mục: {names}” / “Unknown variables: {names}” · `unclosed` “Có dấu `{{` chưa đóng” / “Unclosed `{{`” · `readOnly` “Chỉ đọc” / “Read-only” |

**Bắt buộc ở kiểu TS** (BR-37): `PageSkeleton.label`, `ConfirmDialog.labels.confirm/cancel`, `SelectAsync.labels`, `ImportWizard.labels`,
`Wizard.labels`, `CascadeSelect.labels`, `FileUpload.labels`, `ImageGallery.labels`, `TemplateEditor.labels`. Các nhãn khác có mặc định **không** (trừ `retry`/`cancel`/`close`
có thể lấy từ `common` nếu app truyền) — không hardcode tiếng Việt trong gói.

### 5.2 Thông điệp rỗng / lỗi

- Rỗng do chưa có dữ liệu: “Chưa có dữ liệu” (+ gợi ý tạo mới nếu app truyền hành động).
- Rỗng do lọc/tìm: “Không có kết quả khớp bộ lọc” / “Không tìm thấy kết quả” (khác câu trên — X3, `05` §5.2).
- Lỗi tải khối: “Có lỗi xảy ra” + mã (`eCommerce:…`) 11px + “Thử lại”; không hiện stack/URL nội bộ.
- Lỗi gửi form: tóm tắt “Không lưu được — kiểm tra các trường được đánh dấu.” + lỗi từng ô; lỗi ngoài field ⇒ Toast tone error.
- Lỗi field cụ thể: dùng câu ở §5.1 (`invalidInteger`, `tooManyDecimals`, `invalid`, `invalidRange`…); mỗi câu nêu **việc xảy ra** + **cách sửa**,
  không dùng “đẹp/hợp lý/nhanh”.
- Kết quả nhập Excel **tách** thành công / bỏ qua / lỗi — không gộp bỏ qua vào lỗi (tiền lệ `BillTable`, `05` §5.2).

### 5.3 Định dạng (theo `03` §5.3, `D-347`, `nextjs-admin-rules` U2–U3)

| Loại | `vi` | `en` | Không đổi |
|---|---|---|---|
| Tiền trong ô | `1.470.000` (dấu chấm — `D-347` Q1) | `1,470,000` | VND; không ký hiệu trong ô; `₫` chỉ ở tổng |
| Số tiền ở tổng | `1.470.000 ₫` | `1,470,000 ₫` | VND |
| Số lượng | `1.234,567` · `1.000` | `1,234.567` · `1,000` | 3 chữ số lẻ |
| Số nguyên/đếm | `1.234` | `1,234` | — |
| Ngày | `04/11/2026` | `04/11/2026` | `dd/MM/YYYY` cả 2 |
| Giờ | `00:30` | `00:30` | `HH:mm`, `Asia/Ho_Chi_Minh` |
| Điện thoại | `0943396829` (raw) | `0943396829` (raw) | giữ raw, không định dạng lại |
| Phần trăm | `12,5%` | `12.5%` | theo locale khi có |

- Dùng `packages/ui/src/lib/format.ts` (`money`, `qty`, `int`, `dateOnly`, `dateTime`, `timeOnly`) — **không** rải `toLocaleString` (P-15).
  `MoneyInput`/`QuantityInput` là **ô nhập**, giá trị form là chuỗi thô/chuẩn hoá; chỉ phần **hiển thị** đi qua `format`.
- **`150,000` (dấu phẩy) không dùng cho `vi`** ở `WP-46`: xem §2.2 #1 và §8 AQ2. Nếu `decider`/người chốt đổi, chỉ đổi hàm `format.money`
  + ảnh baseline, **không** đổi `MoneyInput` API.

### 5.4 Không có chuỗi trong gói

`packages/ui/src/patterns/**` **0** chuỗi tiếng Việt (trừ `*.stories.tsx`/`*.test.tsx` minh hoạ) và **0** `next-intl` — kiểm ở BR-04.
Chuỗi mẫu trong story **không** được dùng làm mặc định trong `*.tsx`.

---

## §6. API component

Quy ước chung: `forwardRef` khi bọc phần tử; nhận `className`; spread `...rest` xuống gốc (giữ `data-testid`/`aria-*`/`id`/`name`);
controlled (`value`/`onChange`) — **không** giữ state song song với app; `labels` **bắt buộc** ở component có chuỗi; không deep import.

### 6.1 Form kit

| Component | Props chính | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Form` | `form` | `UseFormReturn<T>` | — | nhánh (a) của **union có phân biệt**; loại trừ `schema`/`defaultValues` |
| | `schema` | `z.ZodType<T>` | — | nhánh (b); **bắt buộc** cùng `defaultValues` khi không có `form` |
| | `defaultValues` | `DefaultValues<T>` | — | **bắt buộc** cùng `schema` (nhánh b) |
| | `onValid` | `(values: T) => void \| Promise<void>` | — | nhận giá trị **đã parse** |
| | `onInvalid` | `(errors: FieldErrors<T>) => void` | — | tuỳ chọn |
| | `labels` | `{ summaryTitle; summaryMore?; submitting? }` | — | app truyền |
| | `disabled` | `boolean` | `false` | chặn mọi control con |
| | `mode`/`reValidateMode` | RHF mode | `"onSubmit"`/`"onChange"` | không mở rộng |
| `FormItem` | `name` | `string` (path) | **bắt buộc** | hỗ trợ `lines.0.quantity` |
| | `label` | `ReactNode` | **bắt buộc** | |
| | `control` | `Control<T>` | **bắt buộc** | từ `useForm` |
| | `hint`/`error?` | `ReactNode` | — | `error` thường lấy từ `formState` |
| | `required` | `boolean` | `false` | dấu `*` + `aria-required` |
| | `children` | `(field: FormItemField) => ReactNode` | **bắt buộc** | render-prop; `FormItemField` định nghĩa ở §3.2.2 |
| `FormErrorSummary` | `errors` | `{ name: string; message: string }[]` | — | |
| | `labels` | `{ summaryTitle; summaryMore? }` | — | |
| `applyFieldErrors` | `(form, failure, options?)` | hàm | — | `options.fieldMap` |
| `normalizeApiFailure` | `(body: unknown, status: number)` | hàm → `UiApiFailure` (`fieldErrors: Record<string, string>`) | — | §3.2.4 |

**Không thêm adapter vào `FormItemField`:** `FormItemField` chỉ mở rộng `ControllerRenderProps` bằng `id`/`aria-*`, **không** có
`onValueChange`. Với control có chữ ký khác (`MoneyInput`/`QuantityInput`/`DateRange`/`SelectAsync`), bên gọi map **tường minh**
`value` + `onChange` (hoặc `onValueChange`), **không** spread `{...field}` (ví dụ §6.5).

**Hai nhánh của `Form` = union có phân biệt (XOR):** (a) app `useForm` (cần đọc `formState` ở ngoài) rồi truyền **`form`**; (b) truyền
**`schema` + `defaultValues`** để `Form` tự tạo (đơn giản cho mẫu trang). Truyền cả hai hoặc thiếu cả hai ⇒ `tsc` đỏ; ca kiểu âm là
`<Form />`. `Wizard` **bắt buộc** (a) vì state phải sống ngoài các bước.

### 6.2 Ô nhập

| Component | Props | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|---|
| `MoneyInput` | `value` | `string \| null` | — | chữ số thô, không dấu nhóm |
| | `onValueChange` | `(raw: string \| null) => void` | — | phát raw |
| | `locale` | `string` | `"vi"` | `format.money` |
| | `allowZero`/`allowNegative` | `boolean` | `true`/`false` | ca biên §3.3.1 |
| | `min`/`max` | `number` | — | kiểm sau parse |
| | `invalid` | `boolean` | `false` | `aria-invalid` + viền `--danger` |
| | `placeholder` | `string` | — | app truyền |
| | `revertOnEscape` | `boolean` | `false` | `Escape` khôi phục giá trị trước khi sửa (BR-22) |
| `QuantityInput` | `value` | `string \| null` | — | chuẩn hoá `.` |
| | `onValueChange` | `(raw: string \| null) => void` | — | |
| | `locale` | `string` | `"vi"` | quyết dấu nhóm/lẻ |
| | `allowZero`/`allowNegative`/`min`/`max` | như trên | | |
| | `unitLabel` | `string` | — | hiện sau ô, không lấy từ API |
| | `revertOnEscape` | `boolean` | `false` | như `MoneyInput` |
| | `invalid`/`placeholder` | | | |
| `BarcodeInput` | `value`/`onValueChange` | `string` | — | raw |
| | `onScan` | `(code: string) => void` | — | Enter khi có giá trị |
| | `clearOnScan`/`clearOnEscape`/`autoFocus` | `boolean` | `true`/`true`/`false` | |
| | `scanLabel` | `string` | **bắt buộc** (aria-label nút quét) | |
| `PhoneInput` | `value`/`onValueChange` | `string` | — | raw |
| | `normalize` | `boolean` | `true` | `+84` → `0` |
| | `invalid`/`placeholder` | | | |
| `DateRange` | `value` | `{ from: Date \| null; to: Date \| null }` | — | |
| | `onChange` | `(v: DateRangeValue) => void` | — | phát cả cặp |
| | `presets` | `{ label: string; days: number }[]` | `[]` | app truyền |
| | `labels` | `{ placeholder; clear; invalidRange; from; to }` | **bắt buộc** | |
| | `invalid`/`disabled` | `boolean` | `false` | |
| `SelectAsync` | `value` | `string \| string[] \| null` | — | theo `multiple` |
| | `onValueChange` | `(v: string \| string[] \| null) => void` | — | |
| | `loadOptions` | `(query, { signal, cursor }) => Promise<SelectAsyncPage>` | **bắt buộc** | **không** gọi API nội bộ |
| | `loadSelected` | `(value) => Promise<SelectAsyncOption \| null>` | — | hiện nhãn ban đầu |
| | `labels` | `{ loading; empty; error; retry; clear; placeholder? }` | **bắt buộc** | |
| | `multiple`/`debounceMs`/`minChars`/`cache` | | `false`/`300`/`0`/— | |
| | `disabled`/`name`/`id` | | | |

Mọi component trong bảng là `forwardRef` + spread `...rest`: `name`/`id`/`onBlur`/`ref`/`aria-*`/`data-testid` đi xuống phần tử gốc
(không liệt kê lại từng dòng). `MoneyInput`/`QuantityInput` **không** hiện ký hiệu `₫` — `₫` chỉ ở tổng (§5.3).

### 6.3 Trạng thái

| Component | Props | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|---|
| `EmptyState` | `title` | `ReactNode` | **bắt buộc** | |
| | `description`/`icon`/`action` | `ReactNode` | — | |
| | `size` | `"sm" \| "md"` | `"md"` | `sm` = compact |
| | `titleAs` | `"h2"\|"h3"\|"h4"` | `"h3"` | |
| `ErrorState` | `title` | `ReactNode` | **bắt buộc** | `role="alert"` |
| | `description`/`code`/`details` | `ReactNode`/`string`/`string[]` | — | code 11px |
| | `onRetry`/`retryLabel`/`retrying` | `() => void`/`string`/`boolean` | —/—/`false` | chặn lặp |
| `PageSkeleton` | `variant` | `"list"\|"detail"\|"form"\|"dashboard"` | **bắt buộc** | |
| | `label` | `string` | **bắt buộc** | đọc lên (role=status) |
| | `rows` | `number` | `8` | chỉ `list` |
| `ConfirmDialog` | `open`/`onOpenChange` | `boolean` | — | |
| | `title`/`description` | `ReactNode` | **bắt buộc** | |
| | `labels.confirm`/`labels.cancel` | `ReactNode` | **bắt buộc** | |
| | `tone` | `"danger" \| "default"` | `"danger"` | confirm = Button danger |
| | `requireTypedText` | `string` | — | gõ đúng mới xác nhận |
| | `onConfirm` | `() => void \| Promise<void>` | — | async ⇒ loading |
| | `pending`/`error` | `boolean`/`ReactNode` | `false`/— | lỗi ở trong hộp |
| `useApiErrorToast` | trả `show(failure, opts?)` | hook | — | `opts.toastId?` |

### 6.4 Phần bổ sung

| Component | Props | Kiểu | Mặc định | Ghi chú |
|---|---|---|---|---|
| `FileUpload` | `value` | `UploadFile[]` | `[]` | `{ id, name, size, type, status, progress?, url?, error? }` |
| | `onChange` | `(files: UploadFile[]) => void` | — | |
| | `upload` | `(file, { signal, onProgress }) => Promise<UploadFile>` | — | **không** có ⇒ chỉ chọn, không gửi |
| | `accept`/`maxSizeBytes`/`maxFiles`/`multiple` | | —/5 MB/1/`false` | |
| | `labels` | object §5.1 | **bắt buộc** | |
| | `disabled`/`readOnly` | `boolean` | `false` | |
| `ImageGallery` | `images` | `{ id; src; alt; isCover? }[]` | — | `alt` bắt buộc |
| | `onChange` | `(images) => void` | — | đổi thứ tự/xoá/alt/đại diện |
| | `onSetCover`/`onRemove` | `(id) => void` | — | tuỳ chọn; mặc định qua `onChange` |
| | `labels` | object §5.1 | **bắt buộc** | |
| | `readOnly`/`editableAlt`/`maxImages` | | `false`/`true`/— | |
| `ImportWizard` | `steps` | `WizardStepDef[]` | 5 bước mặc định | app đổi nhãn qua `labels` |
| | `file`/`onFileChange` | `File \| null` | — | |
| | `parseFile` | `(file, { signal }) => Promise<ParsedFile>` | **bắt buộc** | gói **không** parse |
| | `targetFields` | `{ key; label; required?; type? }[]` | — | |
| | `suggestMapping` | `(columns) => Record<string,string>` | — | tự ghép |
| | `validateRows` | `(rows, mapping, { signal }) => Promise<ImportRowResult[]>` | **bắt buộc** | lỗi **mọi** dòng |
| | `onCommit` | `(rows, mapping) => Promise<ImportResult>` | **bắt buộc** | |
| | `downloadTemplate`/`downloadErrors` | `() => void` | — | app cấp |
| | `allOrNothing` | `boolean` | `true` | còn lỗi ⇒ chặn ghi |
| | `labels` | object §5.1 | **bắt buộc** | |
| `Wizard` | `steps` | `{ id; title; description? }[]` | **bắt buộc** | |
| | `current`/`onStepChange` | `string`/`(id) => void` | — | controlled |
| | `canGoNext` | `(id) => boolean \| Promise<boolean>` | — | chặn `Tiếp` |
| | `onSubmit`/`onCancel` | `() => void \| Promise<void>` | — | bước cuối |
| | `stepErrors` | `Record<string, string>` | — | `Alert danger` đầu bước |
| | `labels` | object §5.1 | **bắt buộc** | |
| | `allowStepClick` | `boolean` | `false` | |
| `CascadeSelect` | `levels` | `{ key; label; placeholder; searchable?; loadOptions(parent, {signal}) }[]` | **bắt buộc** | 2–3 cấp |
| | `value` | `(string \| null)[]` | — | theo cấp |
| | `onChange` | `(value, meta) => void` | — | `meta = { level, option }` |
| | `labels` | object §5.1 | **bắt buộc** | |
| | `disabled`/`required`/`name` | | | |
| `TemplateEditor` | `fields` | `{ key; label; multiline?; maxLength?; rows? }[]` | **bắt buộc** | mặc định 1 `body` |
| | `value`/`onChange` | `Record<string, string>` | — | |
| | `variables` | `{ name; label; group?; required?; sample? }[]` | **bắt buộc** | whitelist |
| | `sampleData`/`onSampleDataChange` | `Record<string,string>` | — | |
| | `renderPreview` | `(value, sampleData) => ReactNode \| Promise<ReactNode>` | — | app chịu sanitize |
| | `blockUnknown` | `boolean` | `true` | chặn biến lạ |
| | `onValidityChange` | `(v: { valid; unknown; unclosed }) => void` | — | |
| | `labels` | object §5.1 | **bắt buộc** | |
| | `readOnly` | `boolean` | `false` | |

### 6.5 Ví dụ dùng

```tsx
// Form nghiệp vụ — app giữ schema (không ở gói) và truyền labels đã dịch
const schema = z.object({
  code: z.string().min(1, t("form.required")),
  unitPrice: z.string().refine((v) => v === "" || /^\d+$/.test(v), t("form.invalidInteger")),
  quantity: z.string().refine((v) => v === "" || /^\d+(\.\d{1,3})?$/.test(v), t("form.tooManyDecimals")),
});

// Nhánh (b): `FormItem` bắt buộc `control` (BR-37) ⇒ các ô nằm trong component con
// đọc `control` qua `useFormContext()`; component này phải render bên trong `FormProvider`.
function ProductFields() {
  const { control } = useFormContext<z.input<typeof schema>>();
  return (
    <>
      <FormItem name="code" label={t("product.code")} control={control} required>
        {(field) => <Input {...field} />}
      </FormItem>
      <FormItem name="unitPrice" label={t("product.unitPrice")} control={control}>
        {(field) => (
          <MoneyInput
            value={field.value}
            onValueChange={(v) => field.onChange(v)}
            onBlur={field.onBlur}
            name={field.name}
            id={field.id}
            invalid={field["aria-invalid"]}
            ref={field.ref}
            locale={locale}
          />
        )}
      </FormItem>
      <FormItem name="quantity" label={t("product.quantity")} control={control}>
        {(field) => (
          <QuantityInput
            value={field.value}
            onValueChange={(v) => field.onChange(v)}
            onBlur={field.onBlur}
            name={field.name}
            id={field.id}
            invalid={field["aria-invalid"]}
            ref={field.ref}
            locale={locale}
            unitLabel="kg"
          />
        )}
      </FormItem>
    </>
  );
}

<Form schema={schema} defaultValues={{ code: "", unitPrice: "", quantity: "" }} onValid={luu} labels={formLabels}>
  <ProductFields />
</Form>
```

```tsx
// Lỗi server sau khi gọi API: gắn field + toast phần form-error
const failure = normalizeApiFailure(body, res.status);
applyFieldErrors(form, failure, { fieldMap: { Code: "code" } });
if (failure.formErrors.length > 0) showApiErrorToast(failure);
```

```tsx
// Xoá có gõ tên
<ConfirmDialog
  open={mo} onOpenChange={setMo}
  title="Xoá sản phẩm" description="Thao tác không hoàn tác được."
  labels={{ confirm: "Xoá", cancel: "Không", typeToConfirm: (x) => `Gõ “${x}” để xác nhận` }}
  requireTypedText={sanPham.ten}
  onConfirm={xoa}
/>
```

```tsx
// Chọn địa chỉ 2 cấp — app đóng gói schemaVersion trong loader, gói không gọi API
<CascadeSelect
  levels={[
    { key: "province", label: "Tỉnh/Thành", placeholder: "Chọn tỉnh", searchable: true,
      loadOptions: (_, { signal }) => api.getProvinces(signal) },
    { key: "ward", label: "Phường/Xã", placeholder: "Chọn phường/xã", searchable: true,
      loadOptions: (provinceCode, { signal }) => api.getWards(provinceCode!, signal) },
  ]}
  value={diaChi} onChange={setDiaChi} labels={cascadeLabels}
/>
```

### 6.6 Cái **KHÔNG** hỗ trợ (cứng)

1. **Gọi API / `fetch` / import `@/`, `@ecommerce/api-client`, `next-intl`, `nuqs`** trong gói — BR-05.
2. **Chuỗi hiển thị nghiệp vụ** trong `*.tsx` của gói — BR-04; nhãn qua props.
3. **Hex/rgb, `--nh-*`, alias legacy** — BR-02/BR-03.
4. **Thư viện soạn thảo rich-text / kéo-thả ảnh / parser tệp / uploader / date library** — chưa có `D-xx`; mặc định không thư viện.
5. **Tính nghiệp vụ** (VAT, tổng tiền, tồn, đổi ĐVT, chuẩn hoá địa chỉ 3↔2 cấp, parse tiền Excel) — app/BE; component chỉ hiển thị/kiểm định dạng.
6. **Tự quyết quyền / tự ẩn theo role** — app truyền `disabled`/`readOnly`; server vẫn kiểm.
7. **Tự điều hướng / đọc URL** — form không đổi URL; `Wizard` controlled.
8. **Tự upload/đọc/xoá tệp server** — `FileUpload` chỉ phát `onChange`/gọi `upload` do app cấp.
9. **Rich text trong mẫu** — `TemplateEditor` là textarea; muốn HTML/rich text cần `D-xx` + sanitizer.
10. **Đổi thứ tự cột/bảng, chọn dòng, lọc** — `WP-45` (DataTable); `WP-46` chỉ dùng lại.
11. **Deep import** (`@ecommerce/ui/src/...`) — chỉ entry `@ecommerce/ui`.
12. **z-index / transition / màu viết thô** — BR-02/BR-36.

---

## §7. Danh sách ảnh dự kiến đổi

### 7.1 `apps/admin-web` — **0 route đổi**

`WP-46` **không** chuyển màn, **không** sửa `.nh-*`, **không** sửa form hiện có; ảnh route giữ nguyên toàn bộ (đối chiếu baseline `WP-41`/`WP-42`
sau các danh sách `02` §7 và `04` §7.1). Khác biệt ảnh route ngoài danh sách này ⇒ `qa` coi **đỏ**.

### 7.2 Storybook — **ảnh mới = story mới**, không sửa story cũ

Chụp baseline ở `U46-3`; sáng/tối/compact chuyển bằng **toolbar** trên cùng story (không tạo story “Tối”/“Compact” riêng cho baseline).

| Nhóm | Story chuẩn (ảnh mới) |
|---|---|
| `Patterns/Form` | `Default`, `ValidationErrors`, `ServerFieldErrors`, `Submitting` |
| `Patterns/MoneyInput` | `Default`, `EdgeCases`, `Invalid` |
| `Patterns/QuantityInput` | `Default`, `EdgeCases`, `Invalid` |
| `Patterns/BarcodeInput` | `Default`, `ScanEnter` |
| `Patterns/PhoneInput` | `Default`, `Invalid` |
| `Patterns/DateRange` | `Default`, `InvalidRange`, `Empty` |
| `Patterns/SelectAsync` | `Default`, `Loading`, `Empty`, `Error`, `Multiple` |
| `Patterns/EmptyState` | `Default`, `WithAction`, `Compact` |
| `Patterns/ErrorState` | `Default`, `WithCode`, `Retrying` |
| `Patterns/PageSkeleton` | `List`, `Detail`, `Form`, `Dashboard` |
| `Patterns/ConfirmDialog` | `Default`, `RequireTyped`, `Pending`, `Error` |
| `Patterns/FileUpload` | `Default`, `Multiple`, `Progress`, `Error`, `Compact` |
| `Patterns/ImageGallery` | `Default`, `Reorder`, `Empty`, `Preview` |
| `Patterns/ImportWizard` | `Upload`, `MapColumns`, `PreviewErrors`, `Confirm`, `Result` |
| `Patterns/Wizard` | `Default`, `MidStep`, `StepError` |
| `Patterns/CascadeSelect` | `Default`, `Loading`, `EmptyChild`, `Error` |
| `Patterns/TemplateEditor` | `Default`, `InsertVariable`, `UnknownVariable`, `Preview` |
| `Templates/CRUD/Tao` | `Default`, `ValidationError`, `ServerError`, `Submitting` |
| `Templates/CRUD/Sua` | `Default`, `Dirty`, `Conflict`, `DeleteAction` |
| `Templates/CRUD/Xoa` | `Default`, `RequireTyped`, `Pending`, `Error` |
| `Templates/NhapExcel` | `Upload`, `MapColumns`, `PreviewErrors`, `Result`, `AllOrNothing` |
| `Templates/CaiDat` | `Default`, `Dirty`, `Saved`, `Loading` |

- **Story cũ: 0 đổi** — `WP-46` không sửa `packages/ui/src/primitives/**`/`patterns/**` của `WP-44`/`WP-45`; chỉ **dùng lại**.
- **Ảnh token/semantic: 0 đổi.**
- Ánh xạ tên code hiện tại (để `qa` không đếm nhầm): story Việt hoá có thể đặt tên export khác; tên hiển thị phải khớp bảng trên.
- Mọi khác biệt ngoài bảng trên ⇒ `qa` coi **đỏ**; `U46-3` cập nhật baseline **chỉ** cho story trong bảng.

**Ảnh route re-baseline do harness (test-only, `N153`/`D-364`)** — **không** do thay đổi UI của `WP-46`: `qa` thêm mask
`main table thead` cho ca `#8` (đúng recipe `D-338` đã áp cho `#4`/`#6`/`#13`/`#24`) để bảng auto-layout không trôi theo bề rộng
`tbody` khi `InvStockDocuments` tích luỹ trên DB dev, rồi sinh lại **đúng một** ảnh:

| Ảnh route (re-baseline) | Route | Lý do |
|---|---|---|
| `apps/admin-web/e2e/visual/__screenshots__/08-inventory-bill.png` | `#8 inventory/bill` | mask `main table thead` (test-only, `D-364`) — **0** thay đổi UI sản phẩm |

- **0 route đổi do sản phẩm**: chrome, tiêu đề, tab, bộ lọc của `#8` giống hệt ảnh chuẩn cũ; khác biệt chỉ ở hàng tiêu đề bảng bị mask.
- **Nợ có sẵn (không sửa ở `N153`)**: CI DB trống vẫn có thể đỏ `#8` vì `tbody` dài/ngắn — cùng lớp **F-03**, chủ `U42-4`/`U51-4`
  (DB tất định ⇒ gỡ mask `thead` cùng `#4`/`#6`/`#13`/`#24`).

---

## §8. Câu hỏi mở (cho `decider` / `arch`)

UI không thuộc danh sách đỏ ⇒ `decider` được **TẠM CHỐT** khi DOCREV `DOC-OK` (`ui-pipeline` §1.4). Các câu dưới **chưa** có `D-xx`;
đặc tả đã chọn đề xuất để `ds` dựng được, nhưng cần chốt trước `U46-2`.

| # | Câu hỏi | Lựa chọn | Đề xuất | Tin cậy | Cần |
|---|---|---|---|---|---|
| **UI-46-AQ1** | Schema Zod “dùng chung client/server action” đặt **ở đâu**? `packages/ui` **không** được chứa nghiệp vụ (`01` §3.1); hiện chưa có `packages/contracts`. | (a) `apps/admin-web/lib/schemas/**` (mỗi module một tệp), cả client và server action import; (b) tạo `packages/contracts` mới (cần `D-xx` + gói + build); (c) đặt trong `packages/ui` (loại — phá ranh giới T2) | **(a)** — 0 gói mới, 1 nguồn trong app, server action cùng app; nếu `WP-47+` có bên dùng ngoài app mới mở (b) | Cao | arch + DEC nếu (b) |
| **UI-46-AQ2** | Định dạng tiền `vi` trong `MoneyInput`: `D-347` Q1=(a) giữ **dấu chấm** `1.470.000` (0 pixel); vé `U46-1` ghi ví dụ `150,000` (dấu phẩy Nhanh); `nextjs-admin-rules` U2 cũng ghi phẩy. | (a) giữ `D-347` (dấu chấm) — `MoneyInput` dùng `format.money`; (b) đổi sang dấu phẩy (cần `D-xx` người + re-baseline **mọi** ảnh `vi` có tiền); (c) chỉ đổi trong ô nhập, bảng giữ dấu chấm (hai định dạng — không khuyến nghị) | **(a)** — tôn trọng quyết định đã chốt; (b) là việc thẩm mỹ/ảnh của người, không tự làm ở `WP-46` | Cao | **DEC (người)** |
| **UI-46-AQ3** | Ai sở hữu adapter lỗi field? Host hiện trả ABP (`error.validationErrors[].members`), chưa phải `problem+json details[].field`; `docLoiApi` hiện **bỏ `members`**. | (a) app (`apps/admin-web/lib/api-error.ts`) mở rộng trả `fieldErrors` + dùng `normalizeApiFailure` của gói, server action trả `{ fieldErrors, message, code }`; (b) BE đổi sang `problem+json` + `details[].field` (việc BE, không thuộc `WP-46`); (c) gói tự parse envelope ABP (như hàm thuần đề xuất) **và** app chỉ chuyển tiếp body | **(a)+(c)** — gói giữ hàm chuẩn hoá thuần (không gọi API), app là nơi nối HTTP/server action; (b) làm sau, khi có `D-xx` của BE/arch; **không** nhận Host đã đúng chuẩn | Trung bình | arch |
| **UI-46-AQ4** | `ImportWizard` parse tệp ở đâu? `rec-003` chốt parse **server-side** all-or-nothing; gói `packages/ui` không nên mang parser. | (a) `parseFile`/`validateRows` do app cấp (BFF/BE parse; gói chỉ trình bày); (b) thêm `papaparse`/`xlsx` vào gói (cần `D-xx` + gzip + đường lùi + rủi ro bundle); (c) parse ở BE hoàn toàn, client chỉ gửi tệp | **(a)** — 0 gói mới, khớp `rec-003`; (c) là biến thể của (a) nếu app chọn gửi tệp lên BE | Cao | DEC nếu (b) |

---



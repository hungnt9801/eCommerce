# Handover phiên N150 — `U46-2` (WP-46, chuỗi `ui-1`): U2 dựng XONG **14 đơn vị** form kit + bộ trạng thái trong `packages/ui` — UI test **490 → 624** (+134) · `D-363` · Storybook exit 0 · `kiem-tat-ca` **15/15** trên worktree sạch

- **Hàng:** `U46-2` (loai `ui`, bước **U2 dựng**, vai `ds`) · **Nhánh:** `feat/ui-wp46-form` (cắt từ `origin/tich-hop/ui` = `8b649bf`) · **Phiên:** `N150`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U46-2` · `docs/ui/06-form-trang-thai.md` (§1.2 lõi #1–#15 + hook, §3.2–§3.6, §6.1–§6.3, BR-02…BR-24/33/34/36/37/38) · `docs/ui/01-kien-truc-ui.md` **§14** · **`D-329`**/`D-362` (ghim 3 gói) · **`D-363`**.
- **Tiền đề:** `U46-1` (`N149`) `xong`; nhánh WP-46 đã có đặc tả + DOCREV `DOC-OK`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N150, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-46` | 0 | **XANH** — WP không có mã tài liệu feature |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết (**2.554** đường dẫn backtick) |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass · 0 fail |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **healthy** |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** passed |
| `pnpm --filter @ecommerce/ui test` | 0 | **490/490** (58 tệp) |
| `pnpm test` (root = admin-web) | 0 | **60/60** (6 tệp) |

### 1.2 `ds` — 5 batch ≤ 5 đơn vị/lượt (khuôn `testCount` tăng dần)
| Batch | Đơn vị | UI test sau |
|---|---|---|
| 1 | Cài đúng **3 bản ghim** `D-329` (`react-hook-form 7.92.0` · `zod 4.6.7` · `@hookform/resolvers 7.0.9`, `npm view` xác nhận peer trước khi cài) · `Form` (union phân biệt `form` **XOR** `schema`+`defaultValues`, `zodResolver`, single-flight/`aria-busy`, focus ô lỗi đầu) · `FormItem` (`control`/`name`/`label` bắt buộc, `aria-describedby` gộp hint+lỗi, `role="alert"`) · `FormErrorSummary` (liên kết focus tới ô) · `lib/api-failure.ts` (`normalizeApiFailure` 3 envelope + `applyFieldErrors`, chuẩn hoá khoá, gộp `" · "`) | **519** |
| 2 | `MoneyInput` (chuỗi thô, `D-347` dấu chấm, chặn phần lẻ không làm tròn, dán chữ giữ cũ + lỗi, ≤ 15 chữ số) · `QuantityInput` (3 lẻ, tách nhóm/lẻ theo locale vi/en, dấu trộn ⇒ lỗi) · `BarcodeInput` (Enter có giá trị ⇒ `onScan` 1 lần + xoá ô + giữ focus; Enter rỗng ⇒ form submit) | **561** |
| 3 | `PhoneInput` (raw, `+84`→`0` một lần, `^0\d{9,10}$`, không tự cắt) · `DateRange` (`DatePicker mode="range"`, `dd/MM/YYYY`, `to<from` ⇒ `aria-invalid` không hoán, clear cặp `null`) · `SelectAsync` (debounce 300, `AbortSignal` + số thứ tự request bỏ phản hồi cũ, cache theo instance, 3 trạng thái + “Thử lại”) | **585** |
| 4 | `EmptyState` (không `role=alert`) · `ErrorState` (`role=alert`, `code` 11px, retry chặn lặp) · `PageSkeleton` (4 variant, `role=status` + `aria-busy`, ≤ 12 khối, tĩnh dưới reduced-motion) · `useApiErrorToast` (chỉ lỗi không thuộc field, `toastId` tuỳ chọn) | **613** |
| 5 | `ConfirmDialog` (focus Cancel, Esc = Cancel, overlay không đóng, `requireTypedText`, `onConfirm` async chặn lặp, lỗi ở lại hộp, trả focus trigger) + rà đủ 15 tên lõi trong `src/index.ts` + `build-storybook` | **624** |

Mọi pattern: `.tsx` + `.css` + `.stories.tsx` + `.test.tsx` colocate; test Vitest + Testing Library + `jest-axe` **sáng + tối**; ≥ 1 ca `user-event`; story `Default` + trạng thái theo §7; xuất qua **một** điểm `packages/ui/src/index.ts`.

### 1.3 `decider` — **`D-363`** (TẠM CHỐT, M2 / `D-327` ⑥) + `ux` vá đặc tả
- Câu mở: §6.5 ví dụ nhánh (b) bỏ `control` trong khi §6.1/BR-37 bắt buộc. **Kết luận: giữ `control` bắt buộc** (BR-37/§6.1 đã DOC-OK + `01` §14 ratify bằng `D-362`); sửa **minh hoạ**, không nới kiểu.
- `ux`: §6.5 nhánh (b) ⇒ component con `ProductFields()` đọc `useFormContext()` + `control={control}` trên 3 `FormItem`; §3.2.2 thêm 1 câu về `FormProvider`. 0 đổi BR-37/§6.1/§6.3/API.
- `ds`: thêm 3 ca type-âm `// @ts-expect-error` cho `FormItem` thiếu `control`/`name`/`label`.

### 1.4 Cổng máy — ORCH tự chạy
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` (root, mọi gói) | 0 | 0 error · **12 warning có sẵn** (admin-web) |
| `pnpm --filter @ecommerce/ui typecheck` | 0 | `tsc --noEmit` sạch |
| `pnpm --filter @ecommerce/ui test` | 0 | **624/624** (73 tệp) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build thành công |
| `pnpm --filter @ecommerce/ui contrast` | 0 | 14/14 sáng · 28/28 tối AA (WARN E2–E5 là nợ thiết kế cũ) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | vi **78** = en **78** |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | 0 | **0 diff** |
| `pnpm test` (admin-web) | 0 | **60/60** (không đổi) |
| Grep BR trên **thư mục mới**: hex/rgb · import cấm · `z-index` thô · `next-intl` | — | **0 · 0 · 0 · 0** (1 hit BR-04 là **comment** `"Đang tải…"` trong `PageSkeleton.tsx:21`, lọc comment = 0) |
| `git status -- apps/` · `schema.d.ts` | — | **0 tệp** · **0 diff** |
| `pnpm build` (admin-web `next build`) | 1 | **EPERM symlink** ở bước copy `.next/standalone` **sau** compile — **env debt `D-335`** (như `U44-2`), không do WP |
| `pwsh -File tools/kiem-tat-ca.ps1` (**checkout chính**) | 1 | 62/63 · **Y1** đỏ do 3 launcher gitignored (`D-339`) — **không** do mã |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** `dad893f`, nhánh `feat/ui-wp46-gate`) | **0** | **15/15 bước** (build 79,8 s · unit 23,3 s · integration 34,9 s · mermaid 10,6 s · FE vitest 18,7 s · test cổng 179,3 s) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (sau đóng) | 0 | PASS — 0 chết (**2.557** backtick) |
| `npm --prefix tools run check:mermaid` (sau đóng) | 0 | 214 khối · 0 lỗi |

Quy trình worktree theo bộ nhớ chuỗi (`D-339`): `git worktree add --detach` + nhánh `feat/ui-wp46-gate` (Suy-Wp đọc `wp46`) · `pnpm install --frozen-lockfile` · `npm --prefix tools install` · `dotnet build` · `pnpm gen:api` một lần. **Cần LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` trong worktree (checkout CRLF làm ca tự kiểm `B2` không khớp mỏ neo) — tệp worktree dùng một lần, **không** commit. Dọn: `git worktree remove` + `rm -rf` thư mục (đã xong).

Tệp đổi/ thêm: `packages/ui/package.json` (**đúng 3 dòng**) · `pnpm-lock.yaml` (+117, chỉ 3 gói + transitive `@standard-schema/utils@0.3.0`) · `packages/ui/src/index.ts` · `packages/ui/src/lib/{api-failure.ts,api-failure.test.ts,caret.ts}` · **14 thư mục** `packages/ui/src/patterns/{Form,FormItem,FormErrorSummary,MoneyInput,QuantityInput,BarcodeInput,PhoneInput,DateRange,SelectAsync,EmptyState,ErrorState,PageSkeleton,ConfirmDialog,useApiErrorToast}/` · `docs/ui/06-form-trang-thai.md` · `docs/nhanh/decisions.md` · `docs/agents/hang-doi-xem-lai.md` · `docs/nhanh/07-ke-hoach-trien-khai.md` §13 · registry `docs/agents/bang-phien-ui-1.md` + `agents/state/phien-ui-1.json` · handover này.

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U46-2` đạt DoD U2.** Các mục còn lại đều **cắt có quyết định / có chủ**:
- `SelectAsync` nạp trang đầu lúc **mount** (primitive `Combobox` không có `onOpenChange`) và **chưa** tự nạp tiếp `hasMore`/`nextCursor` (không có móc cuộn) → **`U46-2b`**.
- `DateRange` phải mở rộng `DateRangeLabels` thêm `ariaLabel`/`prevMonth`/`nextMonth` vì primitive `DatePicker` cần — lệch nhỏ so với đặc tả, `rev`/`a11y` đối chiếu ở `U46-3`.
- `ConfirmDialog` dựng trên **các part Radix `AlertDialog`** + dùng lại `AlertDialog.css` thay vì component primitive (footer primitive cố định, không biểu đạt được `disabled`/`loading`; BR-35 cấm sửa primitive cũ) → `rev` xác nhận ở `U46-3`.
- `MoneyInput`/`QuantityInput`: `labels` **tuỳ chọn** (đúng danh sách bắt buộc BR-37/§5.1) — không có `labels` thì vẫn `aria-invalid` nhưng không hiện câu lỗi; app `WP-47` phải truyền.
- BR-07 phía **server action** (cùng schema ở server) thuộc **app `WP-47`** — gói chỉ làm phía client.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-363` — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, phiên N150, hàng `U46-2`):** `FormItem.control` **giữ bắt buộc** (BR-37/§6.1 + `01` §14 đã ratify `D-362`); mâu thuẫn nằm ở **ví dụ** `06` §6.5 ⇒ `ux` sửa minh hoạ (component con đọc `useFormContext`) + 1 câu §3.2.2; `ds` thêm ca type-âm BR-37. Đường lùi: hoàn `06` §6.5/§3.2.2 + xoá ca `@ts-expect-error`; nếu sau này chốt `control` tuỳ chọn ⇒ đổi 1 dòng kiểu + sửa BR-37/§6.1/§6.3/`01` §14.1. `reviewBefore = U46-3`. Hàng đợi: `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `next build` **EPERM `standalone` symlink** trên Windows (sau compile) | người/CI | Env debt `D-335` (cùng lỗi `U44-2`); CI Linux fail-closed đo route/gzip (`D-361`). **Không** hạ cấp bằng cách tắt `standalone`. |
| 2 | `kiem-tat-ca` đỏ `Y1` trên **checkout chính** | chủ môi trường | 3 launcher gitignored `tools/ecommerce-*.ps1` (`D-339` cấm sửa); đo bằng **worktree sạch** — quy trình ghi ở §1.4. |
| 3 | Ca tự kiểm `B2` (budget baseline) **nhạy CRLF** | `ops` (nếu CI đỏ) | Worktree checkout CRLF ⇒ mỏ neo không khớp; trên CI Linux LF nên không nổ. Nếu gặp lại: LF-hoá `tools/ngan-sach-bundle-baseline.ps1`. |
| 4 | `SelectAsync` chưa phân trang / chưa có `onOpenChange` | `ds` (`U46-2b`) | Đặc tả BR-16 cho phép `cursor`; primitive `Combobox` chưa có móc cuộn. |
| 5 | `ConfirmDialog` không dùng component primitive `AlertDialog` | `rev` (`U46-3`) | Dùng chung part Radix + `AlertDialog.css`; lý do: primitive footer cố định + BR-35. |
| 6 | `DateRangeLabels` mở rộng 3 nhãn DatePicker | `rev`/`a11y` (`U46-3`) | Không đổi API công khai khác; app truyền nhãn. |
| 7 | `@hookform/resolvers` **7.0.10** tồn tại | `decider` nếu ai nâng | `D-329`/`D-362`/`D-363` giữ **7.0.9**; nâng cần `D-xx` + đo gzip. |
| 8 | `docLoiApi` (48 caller) chưa dùng adapter mới | `WP-47` | `D-362`: hợp nhất ở `WP-47`; gói đã có `normalizeApiFailure` + fixture 3 envelope. |
| 9 | Schema app `apps/admin-web/lib/schemas/**` chưa tồn tại | `WP-47` | `D-362`: tạo ở màn form đầu tiên. |
| 10 | **Kế thừa N148/N149:** BR-08 perf p95 Windows 17,80/19,10 ms · 5 route 260,9–265,1 KiB (`DangKy`) · đơn vị First Load JS chưa xác nhận | `qa`/`WP-47`/`ops` | Cổng `kiem-hieu-nang-datatable.ps1` chỉ chạy CI Linux trong `-DayFull`; **không** nới 16,7 ms; `D-361` giữ 204.800 B. |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy như Nhanh? | **Giữ dấu chấm** (0 pixel); muốn đổi ⇒ người ký `D-xx` + re-baseline ảnh `vi` | `MoneyInput` theo `D-347`; `D-362` AQ2 `CHUYEN_NGUOI` | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **Lượt CI Linux đầu** sau khi có PR: xác nhận đơn vị gzip Next + số route Linux | **Đọc bảng route trong log `next build`; lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci`** | Cổng bundle fail-closed đã có | Dán log ở phiên kế |
| 4 | BR-08 trên CI Linux đạt? | **QA đo lại**; đạt ⇒ đóng, vượt ⇒ mở hàng vá | Cổng đã có | Kết quả CI / phiên kế |
| 5 | `next build` EPERM trên máy dev: dừng Host/Next đang giữ `.next` rồi build lại, hay để CI Linux đo? | **Để CI Linux đo** (fail-closed), máy dev ghi env-blocked | Đã ghi nợ #1 | Phiên kế / CI |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U46-2` (WP-46) → mở `U46-2b` (WP-46).**

- `U46-2b` (U2 dựng phần bổ sung, vai `ds`): `FileUpload`/`ImageGallery`, `ImportWizard`, `Wizard`, `CascadeSelect`, `TemplateEditor` + 5 story `Templates/{CRUD/Tao,CRUD/Sua,CRUD/Xoa,NhapExcel,CaiDat}` + test (lỗi từng dòng ImportWizard, giữ dữ liệu giữa bước Wizard) + axe; **bản không thư viện** (0 parser/uploader/rich-text/drag-drop).
- Chia batch ≤ 5 đơn vị/lượt; tiếp tục dùng `Form`/`FormItem`/`ConfirmDialog`/`EmptyState` đã có (không sửa API); `control` **bắt buộc** (`D-363`).
- Không nới ngân sách `D-361`; không thêm gói ngoài `D-329`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp46-form` — commit đóng phiên `N150`: (A) `feat(ui): N150` — 14 đơn vị + 3 bản ghim + lockfile (`399a2bd`); (B) `docs(ui): N150` — `06` §6.5/§3.2.2 + `D-363` + hàng đợi (`dad893f`); (C) `chore(agents): N150` — handover + `07` §13 + registry `U46-2` done. Nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp46-form`; **không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`; **không** đẩy vào `tich-hop/ui` (hàng `dong-wp` `U46-4` mới FF).
- Worktree đo cổng `D:/Projects/Tools/eCommerce-n150` (nhánh tạm `feat/ui-wp46-gate`) **đã xoá** — không còn trong `git worktree list`.

---

**Hàng rào agent** (phiên `N150`): `ds` **5 lượt** (lượt 1 chạm trần **70 turn**/92 tool — tệp đã ghi xong, `SendMessage` cho chạy nốt cổng + giao JSON; lượt 2–5 bình thường 68/80/55/65 tool) · `decider` **1 lượt** (28 tool, ghi `D-363`) · `ux` **1 lượt** (12 tool, sửa 2 chỗ). `git status` cuối phiên đúng vùng ghi: `ds` → `packages/ui/**` + `packages/ui/package.json` + `pnpm-lock.yaml`; `ux` → `docs/ui/06-form-trang-thai.md`; `decider` → `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`; ORCH → `docs/agents/bang-phien-ui-1.md` + `agents/state/**` + `docs/nhanh/07-ke-hoach-trien-khai.md` + handover này. `artifacts/agents/canh-bao.jsonl`: **8 cảnh báo "thiếu khối JSON cuối" đều dương tính giả** (JSON có trong handback); `ngoaiVung: []` ở **mọi** dòng — 0 lần ghi ngoài vùng.

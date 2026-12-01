# Handover phiên N151 — `U46-2b` (WP-46, chuỗi `ui-1`): U2 dựng XONG **6 pattern + 5 mẫu trang** bổ sung trong `packages/ui` — UI test **624 → 749** (+125) · `kiem-tat-ca` **15/15** trên worktree sạch

- **Hàng:** `U46-2b` (loai `ui`, bước **U2 dựng**, vai `ds`) · **Nhánh:** `feat/ui-wp46-form` · **Phiên:** `N151`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U46-2b` · `docs/ui/06-form-trang-thai.md` (§1.2 nhóm `U46-2b`, §3.5.1–§3.5.6, §3.6.1–§3.6.5, §4.1, §5.1, §6.4–§6.6, §7.2) · `docs/ui/00b-danh-muc-thanh-phan.md` §1.3 · **`D-329`/`D-353`/`D-363`**.
- **Tiền đề:** `U46-2` (`N150`) `xong`; nhánh WP-46 đã có form kit lõi + bộ trạng thái + 3 bản ghim.

## 1. Đã xong

### 1.1 Baseline mở phiên (N151, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-46` | 0 | **XANH** — WP không có mã tài liệu feature |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 chết (**1.233** link markdown · **2.572** backtick) |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running** |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** passed |
| `pnpm --filter @ecommerce/ui test` | 0 | **624/624** (73 tệp) |
| `pnpm test` (root = admin-web) | 0 | **60/60** (6 tệp) |

### 1.2 `ds` — 4 batch (≤ 5–6 đơn vị/lượt), mỗi batch một điểm xanh commit + push
| Batch | Đơn vị | UI test sau | Commit |
|---|---|---|---|
| 1 | `FileUpload` (Dropzone: input `sr-only`+Label, kéo-thả đếm depth, từ chối từng tệp `wrongType`/`tooLarge`/`tooMany`, `Progress`+`Badge`, `aria-live`; không `upload` ⇒ chỉ chọn) · `ImageGallery` (`ul` grid, Badge số thứ tự + Ảnh đại diện, đổi thứ tự nút + `Alt+Arrow` giữ focus, `ConfirmDialog` xoá, `Dialog` xem lớn, rỗng ⇒ `EmptyState`, `readOnly`) · `CascadeSelect` (nạp cấp 0 khi mount, chọn cấp i cắt cấp sau về `null`, `AbortController`+`requestId`, `Select`/`Combobox` khi `searchable`, focus cấp con, ≥1280 một hàng / ≤1024 một cột) | **657** (+33) | `864afaf` |
| 2 | `Wizard` (+ `WizardStep`: controlled `current`/`onStepChange`, `Steps` `aria-current`, `canGoNext` sync/async single-flight, bước cuối loading, `stepErrors` ⇒ `Alert danger`, focus tiêu đề + live `Bước i/n`, `WizardStep` `hidden` nhưng giá trị ở `useForm` ngoài) · `ImportWizard` (5 bước, tái dùng `FileUpload`, `parseFile`/`validateRows`/`onCommit` bắt buộc, ghép cột chặn `Tiếp`, preview 50 dòng + lỗi mọi dòng + `downloadErrors`, `allOrNothing` chặn ghi, kết quả tách ok/skipped/failed, quay lại giữ dữ liệu, `Progress` indeterminate) | **677** (+20) | `ff5ace6` |
| 3 | `TemplateEditor` (bản không thư viện: `Textarea` + chèn `{{name}}` tại caret trường đang focus, khôi phục caret/focus, thanh biến nhóm theo `group` + `Tooltip`, quét token ngoài whitelist ⇒ `Alert warning`, `{{` chưa đóng ⇒ `Alert danger`, `onValidityChange`, preview text `pre-wrap` + `sampleData`/`renderPreview`, 0 `dangerouslySetInnerHTML`) | **687** (+10) | `95b7b42` |
| 4 | 5 mẫu trang (story + test, **không** export component mới): `Templates/CRUD/Tao` (PageHeader+Breadcrumb+Form 2 cột+Card/Accordion+thanh lưu đáy; Default/ValidationError/ServerError/Submitting) · `Sua` (+defaultValues, Dirty/Conflict/DeleteAction) · `Xoa` (ConfirmDialog `requireTypedText` + Toast; Default/RequireTyped/Pending/Error) · `NhapExcel` (PageHeader+ImportWizard; Upload/MapColumns/PreviewErrors/Result/AllOrNothing) · `CaiDat` (2 cột 240px + Card từng mục; Default/Dirty/Saved/Loading) | **749** (+62) | `3c68342` |

Mọi pattern: `.tsx` + `.css` + `.stories.tsx` + `.test.tsx` colocate; story đúng tên §7.2; test Vitest + Testing Library + `jest-axe` **sáng + tối** (0 vi phạm) + ≥1 ca `user-event` theo §4.1; ca type-âm `@ts-expect-error` cho prop bắt buộc (BR-37); xuất qua **một** điểm `packages/ui/src/index.ts` (19/19 tên lõi). Mẫu trang import story qua `../../../src/index`; test import **module story** rồi render từng export + axe sáng/tối (khuôn `DanhSach.test.tsx`).

### 1.3 Cổng máy — ORCH tự chạy lại
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui typecheck` | 0 | `tsc --noEmit` sạch |
| `pnpm --filter @ecommerce/ui lint` | 0 | 0 error · 0 warning |
| `pnpm lint` (root, mọi gói) | 0 | 0 error · **12 warning có sẵn** (admin-web) |
| `pnpm -r --if-present typecheck` | 0 | ui + admin-web sạch |
| `pnpm --filter @ecommerce/ui test` | 0 | **749/749** (84 tệp) |
| `pnpm test` (admin-web) | 0 | **60/60** (không đổi) |
| `pnpm --filter @ecommerce/ui build` (tsc) | 0 | sạch |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build thành công |
| `pnpm --filter @ecommerce/ui contrast` | 0 | 14/14 sáng · 28/28 tối AA (WARN E2–E5 là nợ thiết kế cũ) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | vi **78** = en **78** (0 khoá mới — nhãn qua props `D-353`) |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | 0 | 82/82 path · **0 diff** |
| grep BR trên 6 thư mục pattern mới | — | hex/rgb **0** · `var(--nh-)` **0** · alias legacy **0** · import cấm (`@/`/`next/`/`@ecommerce/api-client`/`nuqs`) **0** · `z-index` thô **0** · chuỗi Việt trong `.tsx` component **0** |
| `git status -- apps/` · `schema.d.ts` | — | **0 tệp** · **0 diff** |
| `pnpm build` (root `next build`) | 1 | **EPERM symlink** `.next/standalone` **sau** compile — env debt **`D-335`** (như `U44-2`/`U46-2`), không do WP |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** `3c68342`) | **0** | **15/15 bước** (test-cổng 186,6 s · Storybook 14,8 s · …) |

Quy trình worktree (bộ nhớ chuỗi, `D-339`): `git worktree add -b feat/ui-wp46-gate-n151 <dir> 3c68342` · `pnpm install --frozen-lockfile` (4m15) · `npm --prefix tools install` · `dotnet build` (1m57) · `pnpm gen:api` · **LF-hoá** `tools/ngan-sach-bundle-baseline.ps1` trong worktree (checkout CRLF làm ca tự kiểm `B2` không khớp mỏ neo — lần 1 đỏ `62/63`, sau LF-hoá **15/15**) — tệp worktree dùng một lần, **không** commit. Dọn: `git worktree remove` + `rm -rf` + xoá nhánh tạm (đã xong).

Kiểm phạm vi BR-01: `packages/ui/src/patterns` = **33** thư mục (13 WP-45 + 14 lõi `U46-2` + 6 `U46-2b`; đặc tả ghi “= 30” là **số đếm cũ** — lệch tài liệu P3 cho `rev`/`docrev` ở `U46-3`); 5 story mẫu trang + 5 test template có đủ; vòng lặp export 19 tên **không thiếu**.

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U46-2b` đạt DoD U2.** Các mục dưới là **cắt có quyết định / có chủ**, chuyển `U46-3`:
- **`ImportWizard`/`NhapExcel`**: §6.4 không có prop điều khiển bước công khai ⇒ 5 story dùng **play function** của `storybook/test` để tới đúng bước; test khuôn template chỉ axe ở bước Upload — hành vi đổi bước do play của Storybook phủ ở `U46-3`. QA chụp ảnh cần chạy play (test-runner).
- **ImportWizard** nhận thêm prop **bắt buộc** `fileLabels: FileUploadLabels` (tái dùng `FileUpload` bước 1) + pass-through optional `accept`/`maxSizeBytes` — ngoài bảng §6.4 (đề nghị `docrev`/`rev` đối chiếu).
- **§3.5.3** yêu cầu “trùng một cột nguồn cho 2 trường đích ⇒ cảnh báo (không chặn)”; §5.1 không có nhãn ⇒ **chưa dựng** (ghi `openQuestions` của `ds`).
- **Nhãn bổ sung optional** giữ 0 chuỗi trong gói: `FileUpload` (`selected`/`done`/`removeLabel`), `CascadeSelect` (`clear`/`searchPlaceholder`), `ImageGallery` (`close` bắt buộc + `onAdd`), `Wizard`/`ImportWizard` (`parsing`/`validating`/`committing`/`selectColumn`/`rowColumn`/`statusColumn`/`rowStatus`/`stepOf`) — đề nghị `docrev` chốt bổ sung hợp đồng §5.1.
- `TemplateEditor.labels.unknown(names)` đang là `(string)` (tên nối `", "`); muốn `(string[])` ⇒ đổi 1 dòng kiểu.
- `CascadeSelect.name` dựng bằng `input hidden` `${name}[i]`/cấp (Radix `Select` không sinh cho đa cấp) — `rev` xác nhận quy ước với app/BE.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

**Không có `D-xx` mới.** Không câu nào chặn `U46-2b`; các điểm ở §2 (nhãn bổ sung optional, `fileLabels`, cảnh báo cột trùng, kiểu `unknown`) là **đề nghị `docrev`/`rev` đối chiếu ở `U46-3`**, không cần `decider` để code tiếp (đảo ngược được, đặc tả đã DOC-OK).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `next build` **EPERM `standalone` symlink** trên Windows (sau compile) | người/CI | Env debt `D-335`; CI Linux fail-closed đo route/gzip (`D-361`). **Không** hạ cấp bằng cách tắt `standalone`. |
| 2 | `kiem-tat-ca` đỏ **1/63** trên **checkout chính** (ca tự kiểm `B2` do CRLF của `tools/ngan-sach-bundle-baseline.ps1`) | chủ môi trường | Đo bằng **worktree sạch + LF-hoá tệp worktree** ⇒ **15/15**; trên CI Linux LF nên không nổ. Đã đo ở §1.3. |
| 3 | Ca tự kiểm `B2` (budget baseline) **nhạy CRLF** | `ops` (nếu CI đỏ) | Worktree checkout CRLF ⇒ mỏ neo không khớp; LF-hoá tệp dùng một lần. |
| 4 | Đặc tả BR-01 ghi `patterns = 30` (thực tế **33**) | `docrev` (`U46-3`) | Số đếm cũ (đặc tả tính 17 thư mục WP-46 nhưng lõi `U46-2` có 14). Vá 1 dòng §1.4. |
| 5 | Story `ImportWizard`/`NhapExcel` cần **play** để tới bước >1 | `qa` (`U46-3`) | Test template chỉ axe bước Upload; chụp ảnh cần test-runner. |
| 6 | Nhãn/`fileLabels`/cột trùng ngoài §5.1–§6.4 | `docrev`/`rev` (`U46-3`) | Xem §2; không hardcode chuỗi, chỉ optional prop. |
| 7 | `@hookform/resolvers` **7.0.10** tồn tại | `decider` nếu ai nâng | `D-329`/`D-362`/`D-363` giữ **7.0.9**. |
| 8 | Kế thừa `N148`/`N150`: BR-08 perf p95 Windows · 5 route 260,9–265,1 KiB (`DangKy`) · First Load JS chưa xác nhận | `qa`/`WP-47`/`ops` | `D-361` giữ 204.800 B; **không** nới 16,7 ms. |

**Chờ người** (kế thừa `N150`, gom một lần — không câu nào chặn):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy như Nhanh? | **Giữ dấu chấm** (0 pixel); muốn đổi ⇒ người ký `D-xx` + re-baseline ảnh `vi` | `MoneyInput` theo `D-347` | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **Lượt CI Linux đầu** sau khi có PR: xác nhận đơn vị gzip Next + số route Linux | **Đọc bảng route trong log `next build`; lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci`** | Cổng bundle fail-closed đã có | Dán log ở phiên kế |
| 4 | BR-08 trên CI Linux đạt? | **QA đo lại**; đạt ⇒ đóng, vượt ⇒ mở hàng vá | Cổng đã có | Kết quả CI / phiên kế |
| 5 | `next build` EPERM trên máy dev: dừng Host/Next đang giữ `.next` rồi build lại, hay để CI Linux đo? | **Để CI Linux đo** (fail-closed), máy dev ghi env-blocked | Đã ghi nợ #1 | Phiên kế / CI |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U46-2b` (WP-46) → mở `U46-3` (WP-46).**

- `U46-3` (U3 kiểm, vai `qa` · `a11y` · `rev`): testplan UI-46 dưới `docs/tests` phủ **38 BR** của `06` (+ phủ pattern `U46-2b`); báo cáo a11y UI-46 dưới `docs/reviews` (axe story + route sáng/tối, bàn phím §4.1, nhãn/`aria-describedby`); review UI-46 dưới `docs/reviews` (D1–D8, đối chiếu §2/§5 nợ của handover này); **negative control** đỏ→xanh cho test mới (`tools/agents/negative-control.ps1`).
- Đối chiếu các **đề nghị** ở §2/§5 (nhãn optional, `fileLabels`, cột trùng, kiểu `unknown`, BR-01 count 33) — `rev`/`docrev` quyết; cần đổi đặc tả thì `ux`/`docrev` sửa trong cùng PR.
- Không nới ngân sách `D-361`; không thêm gói ngoài `D-329`; không sửa primitive/pattern `WP-44`/`WP-45`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp46-form` — 4 commit đóng phiên `N151`: `864afaf` (batch 1: `FileUpload`/`ImageGallery`/`CascadeSelect`) · `ff5ace6` (batch 2: `Wizard`/`ImportWizard`) · `95b7b42` (batch 3: `TemplateEditor`) · `3c68342` (batch 4: 5 mẫu trang). Nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp46-form` (đến `3c68342`); **không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`; **không** đẩy vào `tich-hop/ui` (hàng `dong-wp` `U46-4` mới FF).
- Worktree đo cổng `D:/Projects/Tools/eCommerce-n151` (nhánh tạm `feat/ui-wp46-gate-n151`) **đã xoá** — không còn trong `git worktree list`.

---

**Hàng rào agent** (phiên `N151`): `ds` **4 lượt** — lượt 1 dựng 3 pattern chạm trần **70 turn**/105 tool (tệp đã ghi xong; `SendMessage` cho chạy nốt cổng + giao JSON); lượt 2 (89 tool) · lượt 3 (41 tool) · lượt 4 (81 tool) bình thường. `git status` cuối mỗi batch đúng vùng ghi: `ds` → `packages/ui/**` + `packages/ui/src/index.ts`; ORCH → `agents/state/**` + `docs/agents/bang-phien-ui-1.md` + `docs/nhanh/07-…` + handover này. `artifacts/agents/canh-bao.jsonl`: cảnh báo “thiếu khối JSON cuối” **dương tính giả** (JSON có trong handback) ở các lượt 2/4; `ngoaiVung: []` ở **mọi** dòng — 0 lần ghi ngoài vùng.

# Handover phiên N149 — `U46-1` (WP-46, chuỗi `ui-1`): U1 thiết kế XONG — đặc tả `docs/ui/06-form-trang-thai.md` (1.251 dòng · **38 BR**) + `01` **§14** luồng form + DOCREV **2 vòng `DOC-OK`** + **`D-362`**; **0 tệp code**

- **Hàng:** `U46-1` (loai `ui`, bước **U1 thiết kế**, vai `ux · arch · docrev · decider`) · **Nhánh:** `feat/ui-wp46-form` (cắt từ `origin/tich-hop/ui` = `8b649bf`) · **Phiên:** `N149`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U46-1` · `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-46 · `docs/ui/00b-danh-muc-thanh-phan.md` §1.2/§1.3 · `docs/ui/01-kien-truc-ui.md` §3/§4/§5/§10/§12/§13 · **`D-329`** (ghim 3 gói form) · `D-347` · `D-353` · `D-361`.
- **Tiền đề:** `U45-4` (`N148`) `xong`; nhánh WP-46 cắt từ đỉnh `tich-hop/ui` `8b649bf` (đã chứa WP-45).

## 1. Đã xong

### 1.1 Baseline mở phiên (N149, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-46` | 0 | **XANH** — WP không có mã tài liệu feature (đúng `07`) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **408** tệp `.md` · **1.216** link · **2.522** đường dẫn backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `dotnet build` / `dotnet test` | — | **Bỏ qua có lý do**: U1 là bước **thiết kế**, DoD U1 đòi **0 tệp code đổi** (`ui-pipeline` §1.DoD); build/test thuộc `U46-2`/`U46-3` |
| `docker compose ps` | — | `ecommerce-postgres` + `ecommerce-redis` đang chạy (không cần cho WP thuần tài liệu) |

### 1.2 `ux` — đặc tả **`docs/ui/06-form-trang-thai.md`** (MỚI, **1.251 dòng**, 8 mục, **38 BR**)
- **Phạm vi đúng `hang.noiDung`:** form kit (`Form`/`FormItem`/`FormErrorSummary`, RHF + Zod, `FormField` + lỗi field), ô nhập chuyên biệt (`MoneyInput` số nguyên, `QuantityInput` 3 lẻ, `BarcodeInput` quét + Enter, `PhoneInput`, `DateRange`, `SelectAsync`), bộ trạng thái (`EmptyState`, `ErrorState` thử lại, `Skeleton` theo trang, `ConfirmDialog`, `ApiError` → Toast), phần bổ sung (`FileUpload/Dropzone` + `ImageGallery`, `ImportWizard`, `Wizard`, `CascadeSelect`, `TemplateEditor` biến `{{…}}`), 5 mẫu trang (`Templates/CRUD/{Tao,Sua,Xoa}`, `Templates/NhapExcel`, `Templates/CaiDat`).
- **Khung 7 mục** `ui-pipeline` §4: §1 mục tiêu + **BR-01…BR-38** (liên tục); §2 đối chiếu Nhanh (số đo dẫn `01` §2/§4 và `04` §3.3/§5/§6.2, số chưa đo ghi "chưa đo"); §3 giải phẫu + theme tối/compact; §4 bàn phím/màn hẹp/quyền; §5 nhãn vi/en + định dạng; §6 API component + cái không hỗ trợ; **§7 ảnh dự kiến đổi: 0 route đổi, ảnh mới = story mới** (liệt kê tên story — căn cứ QA ở `U46-3`).
- **§8 câu hỏi mở** `UI-46-AQ1…AQ4` — đã được `arch`/`decider` chốt (xem §1.3/§1.5).
- Bản **không thư viện** cho `TemplateEditor`/`ImageGallery` (textarea + chèn biến; đổi thứ tự ảnh bằng nút/phím) theo đúng vé hàng + `00b` §2.

### 1.3 `arch` — `docs/ui/01-kien-truc-ui.md` **§14** (thêm **223 dòng**, 14.1–14.9)
- **§14.1 `UI-46-AQ1`:** schema Zod ở **`apps/admin-web/lib/schemas/**`** (client + server action cùng import); **0** `packages/contracts` (hoãn tới khi có bên dùng ngoài app); **không** trong `packages/ui`. Gói chỉ nhận `schema`/`form` qua props.
- **§14.2:** `packages/ui` T2 dùng **RHF trực tiếp** (`FormProvider` + `useController`), ô nhập vẫn **controlled** (`value`/`onValueChange`), không import RHF; pattern cấm gọi API/đọc URL/server action/nhãn cứng.
- **§14.3:** hợp đồng server action `{ ok:true } | { ok:false; fieldErrors?: Record<string,string>; message?; code? }`; validate **hai lớp cùng schema**; lỗi field → `form.setError`, lỗi chung → Toast; action không ném lỗi nghiệp vụ dự kiến.
- **§14.4 `UI-46-AQ3`:** hàm **thuần** `normalizeApiFailure`/`applyFieldErrors` ở `packages/ui/src/lib/api-failure.ts`; nối HTTP ở `apps/admin-web/lib/api-error.ts`; **0 đổi BE**, `docLoiApi` giữ nguyên (48 caller), một nguồn ở `WP-47`. Đọc theo thứ tự `problem+json details[].field` → ABP `error.validationErrors[].members` → `errors` object → message chung → `formErrors` (không nuốt).
- **§14.5 `UI-46-AQ4`:** `ImportWizard`/`FileUpload` parse/upload do **app/BFF/BE** cấp qua props; **0** `papaparse`/`xlsx`/uploader.
- **§14.6:** ngân sách theo **`D-361`** (204.800 B/route danh sách, gzip-9, CI Linux fail-closed); 3 gói (~23–29 KB ước lượng `D-329`) chỉ vào route có form; WP-46 **không đổi route** ⇒ baseline không xấu đi.
- **§14.7:** bảng phụ thuộc/đường lùi — `react-hook-form 7.92.0` · `zod 4.6.7` · `@hookform/resolvers 7.0.9` (nguồn `D-329`), cài **đúng 3 dòng** `packages/ui/package.json` ở `U46-2`; app khai `zod` ở `WP-47`.
- **§14.9:** 3 lệch `arch` phát hiện trong `06` (BR-37/union, kiểu `FormItemField`, BR-34 thiếu `lib/**`) — `ux` đã vá, ghi **Đã đóng**.

### 1.4 `docrev` — `docs/reviews/UI-46-docreview.md` (MỚI, 59 dòng)
- **Vòng 1:** `DOC-CHANGES` · P1=0 · **P2=3** · P3=9 — (1) BR-09 `fieldErrors` `string[]` vs `Record<string,string>`; (2) BR-06 còn "schema bắt buộc" phá union `form` XOR `schema`; (3) ví dụ `{...field}` mất `onValueChange` của ô nhập.
- **Vòng 2:** `DOC-OK` · **P1=0 · P2=0 · P3=0** — xác nhận 3 P2 + 9 P3 + 2 P3 của `01` §14 đã đóng (BR-09 d.173/§3.2.4 d.502–509; BR-06 d.158–162; §3.2.2 d.419–434 + §6.1 d.980–982 + §6.5; `§2.3`→`§2.2 #1`; `CareForm:67`; 3 server action ở `01` §14.3; `01` §14.9 Đã đóng; `TemplateEditor.labels`; bỏ `showCurrency`; nguồn `04` §3.5/`D-355`; `revertOnEscape`; `00b` §1.2 4 tên mới).
- Đã kiểm và **không** phát hiện: 38 BR liên tục; 0 SQL/0 migration; `D-329` khớp đúng 3 bản ghim; `D-347` giữ dấu chấm (`150,000` chỉ ở cột nguồn Nhanh + `§2.2 #1`); `D-361` đơn vị 204.800 B; `00b` đủ mọi thành phần được giao.

### 1.5 `decider` — **`D-362`** (TẠM CHỐT, M2 / `D-327` ⑥)
- Xác nhận 3 bản ghim `D-329` — `react-hook-form 7.92.0` · `zod 4.6.7` · `@hookform/resolvers 7.0.9` (**giữ 7.0.9, không nâng 7.0.10**); cài đúng **3 dòng** `packages/ui/package.json` ở `U46-2`, app khai `zod` ở `WP-47`; gzip vẫn là **ước lượng** (chưa đo route).
- Ratify `01` §14.1–§14.7: AQ1 schema ở app (0 `packages/contracts`); AQ3 hàm thuần trong gói + nối HTTP ở app (`docLoiApi` 0 sửa tới `WP-47`); AQ4 parse/upload qua props (0 parser); TemplateEditor/ImageGallery **bản không thư viện**; ngân sách theo `D-361`.
- **AQ2:** giữ **`D-347`** (dấu chấm `1.470.000`); đổi sang dấu phẩy = **`CHUYEN_NGUOI`** (re-baseline mọi ảnh `vi` có tiền) — không tự làm.
- Nguồn đo ORCH (`npm view`, 01/12/2026): `react-hook-form` **7.92.0** (peer `react ^16.8||^17||^18||^19`) · `zod` **4.6.7** · `@hookform/resolvers@7.0.9` = **7.0.9** (peer `zod ^3.25||^4`; bản mới nhất 7.0.10 — không nâng).
- Hàng đợi xem lại: `docs/agents/hang-doi-xem-lai.md` thêm dòng `D-362` (nhóm `U46-2`, tin cậy VỪA · lùi THẤP); `reviewBefore = U46-2`.

### 1.6 Cổng máy — ORCH tự chạy
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-46-docreview.md` | 0 | **DAT** — verdict=DOC-OK · P1=0 · P2=0 |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | **DAT** — **127** dòng; `-Id D-362` **DAT** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **410** tệp · **1.231** link · **2.529** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-46` | 0 | **XANH** |
| `git status --short` | — | **0 tệp code** · 0 `.cs` · 0 migration · 0 `pnpm-lock.yaml` · 0 `.github/**` · 0 `.claude/**` |

Tệp đổi: `docs/ui/06-form-trang-thai.md` (MỚI) · `docs/reviews/UI-46-docreview.md` (MỚI) · `docs/ui/01-kien-truc-ui.md` (+223) · `docs/ui/00b-danh-muc-thanh-phan.md` (+2/−2) · `docs/nhanh/decisions.md` (+1) · `docs/agents/hang-doi-xem-lai.md` (+1) · `docs/agents/bang-phien-ui-1.md` + `agents/state/phien-ui-1.json` (registry, ORCH) · handover này.

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U46-1` đạt DoD U1.** Các mục còn lại đều **cắt có quyết định**:
- **Đổi định dạng tiền sang dấu phẩy (`UI-46-AQ2` (b))** — `CHUYEN_NGUOI` (`D-362`): việc thẩm mỹ/ảnh, cần `D-xx` người + re-baseline.
- **`TemplateEditor`/`ImageGallery` có thư viện soạn thảo/kéo-thả** — chỉ khi có `D-xx` riêng (`D-362`); `U46-2b` dựng bản không thư viện.
- **`docLoiApi` hợp nhất adapter** — chủ **`WP-47`** (`D-362`); `WP-46` giữ 48 caller nguyên trạng.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema, không chạm DB. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-362` — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2), phiên N149, hàng `U46-1`:** xác nhận 3 bản ghim `D-329` cho form kit; ratify `01` §14.1–§14.7 (schema ở app; RHF trong gói; server-action contract; adapter lỗi thuần ở gói + nối HTTP ở app; parse/upload qua props; bản không thư viện cho TemplateEditor/ImageGallery; ngân sách `D-361`). AQ2 giữ `D-347` (dấu chấm); đổi dấu phẩy = `CHUYEN_NGUOI`. `reviewBefore = U46-2`. Hàng đợi: `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `@hookform/resolvers` bản mới **7.0.10** tồn tại | `decider` (`U46-2`) | `D-329`/`D-362` giữ **7.0.9** đã khớp peer; nâng cần `D-xx` + đo gzip — **không** nâng ngầm |
| 2 | `docLoiApi` vẫn **bỏ `error.validationErrors[].members`** (48 caller) | `WP-47` | `WP-46` chỉ dựng hàm thuần + fixture 3 envelope; hợp nhất adapter ở `WP-47` (`D-362`) |
| 3 | Schema app `apps/admin-web/lib/schemas/**` **chưa tồn tại** | `WP-47` | `D-362`: tạo ở màn form đầu tiên; `WP-46` không tạo (BR-34) |
| 4 | `pnpm-lock.yaml` sẽ đổi ở `U46-2` (3 gói) | `ds` (`U46-2`) | Đúng **3 dòng** `packages/ui/package.json` (BR-38, `D-362`); Docker `COPY packages/ui` đã có từ `WP-41` |
| 5 | **Kế thừa N148:** BR-08 perf p95 Windows 17,80/19,10 ms | `qa` (đo CI Linux) | Cổng `tools/kiem-hieu-nang-datatable.ps1` chỉ chạy CI Linux trong `-DayDu`; **không** nới 16,7 ms |
| 6 | **Kế thừa N148:** BR-29 5 route 260,9–265,1 KiB trong `DangKy` | `WP-47` | `D-361`: chỉ đóng khi mọi route < 200 KB thật + `DangKy` rỗng |
| 7 | **Kế thừa N148:** đơn vị First Load JS chưa xác nhận | `ops` (CI Linux đầu) | Bootstrap theo `D-361` ④⑥; `FirstLoadNextKB` để trống, không bịa |
| 8 | **Kế thừa:** `D-334` checker testplan (`## §1.`), `D-335` EPERM Windows, 3 launcher gitignored | người/CI/chủ môi trường | Không chạm trong phiên này |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy `150,000` như Nhanh? | **Giữ dấu chấm** (0 pixel); muốn đổi ⇒ người ký `D-xx` + cho phép re-baseline mọi ảnh `vi` có tiền | `MoneyInput` theo `D-347`; UI-46-AQ2 đánh dấu `CHUYEN_NGUOI` trong `D-362` | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **Lượt CI Linux đầu** sau khi có PR: xác nhận đơn vị gzip Next + số route Linux | **Đọc bảng route trong log `next build`; lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci`** | Cổng bundle fail-closed đã có | Dán log ở phiên kế |
| 4 | BR-08 trên CI Linux đạt? | **QA đo lại**; đạt ⇒ đóng, vượt ⇒ mở hàng vá | Cổng đã có | Kết quả CI / phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U46-1` (WP-46) → mở `U46-2` (WP-46).**

- `U46-2` (U2 dựng, vai `ds`): dựng **form kit + bộ trạng thái** trong `packages/ui` theo `docs/ui/06-form-trang-thai.md` + `01` §14 + `D-362`; cài **đúng 3 gói** (`react-hook-form 7.92.0` · `zod 4.6.7` · `@hookform/resolvers 7.0.9`) vào `packages/ui/package.json`; mỗi component có story (sáng/tối/compact) + Vitest + axe; `MoneyInput`/`QuantityInput` **bắt buộc ca biên** (0, âm, rỗng, dán chữ, 3 lẻ); **chia batch ≤ 5 primitive/lượt** để không chạm trần turn; **0 tệp `apps/admin-web`** (BR-34).
- Không cài `papaparse`/`xlsx`/uploader/rich-text (AQ4/`D-362`); không nới ngân sách `D-361`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp46-form` cắt từ `origin/tich-hop/ui` (`8b649bf`); commit đóng phiên `N149` gồm: (A) `docs(ui): N149` — đặc tả `06-form-trang-thai.md` (mới) + `01` §14 + `00b` cập nhật; (B) `docs(reviews): N149` — `UI-46-docreview.md` + `D-362` + hàng đợi + handover + `07` §13; (C) `chore(agents): N149` — registry `U46-1` done. Nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp46-form`; **không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`; **không** đẩy vào `tich-hop/ui` (hàng `dong-wp` `U46-4` mới FF).

---

**Hàng rào agent** (phiên `N149`): `ux` **3 lượt** (lượt 1 chạm trần **40 turn**/59 tool — tệp `06` đã đủ 1.183 dòng, phải `SendMessage` để giao báo cáo; lượt 2 vá 3 lệch `arch`; lượt 3 vá 3 P2 + 9 P3 docrev) · `arch` **3 lượt** (lượt 1 chạm trần **30 turn**/50 tool — §14 đã ghi xong 203 dòng, `SendMessage` giao báo cáo; lượt 2 vá 2 P3) · `docrev` **2 lượt** (53 tool; hook báo "thiếu khối JSON cuối" là **dương tính giả** — JSON có trong handback) · `decider` **1 lượt** (19 tool, ghi `D-362`). `git status` cuối phiên đúng vùng ghi: `ux` → `docs/ui/06…` + `docs/ui/00b…`; `arch` → `docs/ui/01-kien-truc-ui.md`; `docrev` → `docs/reviews/UI-46-docreview.md`; `decider` → `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`; ORCH → `docs/agents/bang-phien-ui-1.md` + `agents/state/**` + `docs/nhanh/07…` + handover này; **0 tệp `packages/**`, `apps/**`, `.github/**`, `.claude/**`; 0 `.cs`, 0 migration; 0 secret**.

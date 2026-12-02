# Handover phiên N161 — `U48-1` (WP-48, chuỗi `ui-1`): U1 thiết kế XONG — đặc tả chuyển đợt 1 (1.138 dòng · 29 BR), `D-371`, Nợ P2 hậu kiểm

- **Hàng:** `U48-1` (loai `ui`, bước **U1 thiết kế**, vai `ux · docrev · decider`) · **Nhánh:** `feat/ui-wp48-chuyen-dot-1` (cắt từ `origin/tich-hop/ui` = `db01ce8`) · **Phiên:** `N161`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U48-1` (WP-48) · `.claude/skills/ui-pipeline/SKILL.md` §0–§4 · `docs/ui/00b-danh-muc-thanh-phan.md`, `05-bang-loc.md`, `06-form-trang-thai.md`, `04-primitive.md`, `04b-primitive-bo-sung.md`, `02-token.md`, `03-i18n.md`, `01-kien-truc-ui.md`, `07-shell-thi-diem.md` §8.5/§8.6 · `D-327`, `D-347`, `D-356`, `D-357`, `D-359`, `D-362`, `D-365`–`D-371`.
- **Tiền đề:** `U47-5` (`N160`) đã đóng WP-47 + FF `tich-hop/ui`; `U47-n` **người duyệt thẩm mỹ** `docs/bien-ban-duyet-ui-1-thi-diem-2026-12-02.md` (`Hình thức: DUYỆT`, NTH ký) ⇒ điều kiện mở `U48-1` đã thoả. Probe Code WP-48 **XANH** (`07` ghi "Không có tài liệu feature").

## 1. Đã xong

### 1.1 Baseline mở phiên (N161, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · `tich-hop/ui` @ `db01ce8` |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up (healthy)** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-48` | 0 | **XANH** — "WP-48 không có mã tài liệu" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **434** tệp · **1284** link · **2705** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

> Build/test **bỏ qua có lý do**: bước **U1 thiết kế** chỉ đổi tài liệu (0 `.cs`, 0 tệp code/lockfile); build/test đã xanh cuối `N160` (`-DayDu` 26/26).

### 1.2 `ux` — đặc tả MỚI `docs/ui/08-chuyen-dot-1.md` (1.138 dòng · 29 BR · 8 mục)
- Phủ đúng `hang.noiDung`: **11 màn + 5 component** — Thông báo (`notifications/templates`, `templates/new`, `templates/[id]`, `queue`, `batches`; 2 hộp thoại tự viết → `AlertDialog`), Khuyến mại (`promotion`, `promotion/new`, `promotion/[id]`, `TreeBuilder`), Khách hàng (`customer/list`, `customer/[id]`, `CareForm`, `SegmentForm`), Nhân viên (`settings/staff`, `PermissionMatrix`, `ScopeSelect`).
- Khung `ui-pipeline` §4: §1 BR `BR-01…BR-29` · §2 đối chiếu Nhanh (số đo `01` §2) · §3 giải phẫu + trạng thái + tương phản · §4 hành vi (bàn phím/màn hẹp/quyền/reduced motion) · §5 nội dung i18n (chỉ **6 namespace** hiện có) + định dạng · §6 API component + cái KHÔNG hỗ trợ · §7 **đúng 11 ảnh route** dự kiến đổi · §8 bàn giao `fe`.
- **8 client wrapper + 3 `loading.tsx`** trong §1.2/BR-01 (DataTable/Pagination/FilterForm/ErrorState là `"use client"`; server page không truyền hàm — `01` §13.1).
- 11 ảnh dự kiến đổi: `16-customer-list`, `17-customer-detail`, `18-settings-staff`, `21-promotion`, `22-promotion-new`, `23-promotion-detail`, `24-templates`, `25-templates-new`, `26-template-detail`, `27-notifications-queue`, `28-notifications-batches`.
- Việc ngoài phạm vi ghi `docs/inbox/UI-48-ngoai-pham-vi.md` (7 mục: ràng buộc `FormField`/`Pagination`/`DataTable` vào `05`/`06`, `TreeView` thiếu slot sửa node, Drawer <1024, nhãn `pos/bill`, …) — **không** sửa tài liệu đã `DOC-OK`.

### 1.3 `docrev` — `docs/reviews/UI-48-docreview.md` (2 vòng)
| Vòng | Verdict | P1 | P2 | P3 | Xử lý |
|---|---|---|---|---|---|
| 1 | **DOC-CHANGES** | **4** | 10 | 7 | `ux` vá: `PageTabs` (`value`), `FilterBar` (children/onSubmit/appliedCount/20 khoá), i18n 6 namespace, 8 client wrapper + 3 `loading.tsx`, `AlertDialog` không `loading`, DataTable `emptyVariant`, Select ghép Root, BR-18 `rg -U`, … |
| 2 | **DOC-CHANGES** (P1=0) | **0** | 11 | 5 | `ux` áp đủ **11 P2 + 5 P3** đích danh trong `mustFix` vòng 2 (`common.dataTable.*`, bỏ khoá trùng, `FilterForm` adapter mỏng, `ErrorState` chỉ `onRetry`, `git diff --diff-filter=A`, bổ sung khoá i18n còn thiếu, bỏ "bấm hàng"/"confirm loading", sentinel Select, giữ cột "Ngôn ngữ", dẫn `05` §6.4, `ui-btn`, `maxResultCount`) |
- **Không chạy vòng 3** theo trần 2 vòng/vai (`ui-pipeline` §1.3): artifact vòng 2 vẫn ghi `verdict=DOC-CHANGES · P1=0 · P2=11` (snapshot trước khi áp 11 P2). ORCH kiểm bằng grep rằng 11 P2 + 5 P3 **có mặt** trong đặc tả; `U48-4` (`rev`/`a11y`) xác nhận lần cuối.

### 1.4 `decider` — `D-371` (TẠM CHỐT, M2, uỷ quyền `D-327` ⑥, `reviewBefore = release`)
- **Q1=(b)** hoãn **Drawer <1024** sang `WP-51`; WP-48 giữ shell WP-47 (D-365 Q4 vẫn là thiết kế, chỉ dời thời điểm).
- **Q2=(a)** `TreeBuilder` giữ **editor đệ quy**, chỉ đổi primitive/token; **không** dùng `TreeView`/`TreeSelect`, không thêm `renderNode`/`editable` vào gói.
- **Q3=(a)** giữ cỡ trang **30/50/200** (`customer/list=30`, `promotion`+`queue=50`, `templates`+`batches=200`) qua `pageSize`+`pageSizeOptions`, không `parseTableState`; ngoại lệ có chủ với `01` §13.2/`05` §6.2 (hàng vá tài liệu sau, ghi inbox).
- **Q4=(a)** `AlertDialog` cho cả 2 hộp thoại; **không** prop `loading`, caller tự single-flight.
- **Q5=(a)** **0 gói mới**; `package.json`/`pnpm-lock.yaml`/`schema.d.ts` 0 diff.
- Đã thêm dòng `D-371` vào `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact -Kind decision -Id D-371` **DAT**.

### 1.5 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-48-docreview.md` | 0 | **DAT** — `verdict=DOC-CHANGES` · **P1=0** · P2=11 (snapshot vòng 2; 11 P2 đã áp hậu kiểm) |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-371` | 0 | **DAT** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **437** tệp · **1309** link · **2719** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| Tệp code đổi (`.cs/.ts/.tsx/.js/lockfile`) | — | **0** (chỉ `docs/**` + `agents/state/**`) |

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — `U48-1` đạt DoD U1: đặc tả tồn tại · docreview 2 vòng **P1=0** · `check-agent-artifact` exit 0 · `D-371` DAT · link PASS · **0 tệp code**. Các hàng còn lại của WP-48 thuộc phiên sau: `U48-2` (fe: Thông báo + Khuyến mại + `TreeBuilder`), `U48-3` (fe: Khách hàng + Nhân viên), `U48-4` (qa · a11y · rev), `U48-5` (F6 + G6 + FF `tich-hop/ui`).

- **Nợ hậu kiểm**: 11 P2 + 5 P3 của docreview vòng 2 đã được `ux` áp vào đặc tả **sau** vòng 2; **không** có vòng 3 (trần 2 vòng). `U48-2`/`U48-3` phải làm theo bản đặc tả **hiện tại** (1.138 dòng), `U48-4` `rev` xác nhận lại; nếu `fe` phát hiện lệch ⇒ `docDeviation`, sửa đặc tả trước trong cùng PR.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB dữ liệu. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-371`** — `TẠM CHỐT (DEC, uỷ quyền D-327 ⑥ / hồ sơ §2.1 M2, N161; reviewBefore = release)`: chốt 5 câu mở `UI-48-Q1…Q5` — hoãn Drawer <1024 sang WP-51; `TreeBuilder` giữ editor đệ quy; giữ cỡ trang 30/50/200 (ngoại lệ `01` §13.2/`05` §6.2 có chủ); `AlertDialog` cho cả 2 hộp thoại; 0 gói mới. Đã ghi `decisions.md` + hàng đợi xem lại.
- Không có quyết định nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Artifact docreview vòng 2 ghi `DOC-CHANGES · P2=11` (snapshot) | `ux`/`rev` | 11 P2 + 5 P3 đã áp hậu kiểm; không vòng 3 (trần 2 vòng); `U48-4` xác nhận |
| 2 | `D-371` Q3: cỡ trang 30/200 là ngoại lệ `01` §13.2/`05` §6.2 | `ux`/ORCH | Hàng vá tài liệu sau (inbox #2); WP-48 dùng `pageSizeOptions`, không đổi request |
| 3 | Ràng buộc `FormField`/`Pagination`/`DataTable` vào `05`/`06` chưa ghi (doc đã `DOC-OK`) | `ux` | Inbox #1/#3; `08` là nguồn cho đợt 1 |
| 4 | `TreeView` không có slot sửa node | `ds` | Inbox #4; muốn thay `TreeBuilder` ⇒ hàng `ds` riêng + story/test/a11y |
| 5 | Drawer <1024 (Q4) hoãn `WP-51` | `fe`/`ds` | `D-371` Q1; D-365 Q4 giữ thiết kế |
| 6 | `critical label` `pos/bill` (còn lại sau vá `settings/staff`) | `WP-50` | `07` §8.5; không hạ chuẩn |
| 7 | P2 a11y có sẵn: color-contrast 24 viol/946 node, scrollable-region-focusable 2, `BusinessSwitcher --multi` `aria-hidden-focus` | `ds`/`ux`/`rev` | Nợ UI-41/UI-44; không hạ chuẩn |
| 8 | `#7`/`#20` flake visual (dữ liệu DB dev) | `qa` | `D-370` mask `#20`; fix bền `U42-4`/`U51-4` |
| 9 | `D-334` checker testplan không đọc `## §1.` | người | Testplan UI-48 kiểm tay |
| 10 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | CI Linux xanh; không tắt `standalone` |
| 11 | `D-339` `kiem-tat-ca` checkout chính đỏ `Y1`/`B2` do CRLF + launcher gitignored | chủ môi trường | Đo trên worktree sạch |
| 12 | `BR-29` bundle 5 route 260,9–265,1 KiB · `BR-08` p95 Windows | `qa`/`ops` | `D-361`; đo Linux ở CI |

**Chờ người** (gom một lần; kế thừa N150–N160):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-371` (5 ruling thiết kế đợt 1) trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | Duyệt `D-365`…`D-371` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 3 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 4 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |
| 6 | Drawer <1024 (Q4) — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-48 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U48-1` (WP-48 U1) → mở `U48-2` (WP-48 U2: `fe` chuyển Thông báo + Khuyến mại).**

- `U48-2` là hàng `fe`: chuyển 5 màn Thông báo + 3 màn Khuyến mại + `TreeBuilder` theo `docs/ui/08-chuyen-dot-1.md` §8; giữ `data-testid`/URL/API; 8 client wrapper + 3 `loading.tsx`; 0 gói mới; theo `D-371`.
- Đọc handover này + đặc tả **hiện tại** (1.138 dòng; 11 P2 + 5 P3 đã áp hậu kiểm); nếu lệch ⇒ `docDeviation`, sửa đặc tả trước trong cùng PR.
- Điểm vào chain: `PH next` trả `U48-2`; nhánh `feat/ui-wp48-chuyen-dot-1` đã có trên origin (sau phiên này).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp48-chuyen-dot-1` cắt từ `origin/tich-hop/ui` @ `db01ce8`.
- Commit nội dung phiên: **`38d22ca`** (`docs(ui): N161 - WP-48 U48-1 spec chuyen dot 1 + D-371`; 9 tệp, +1375/−8); commit ghi chú SHA là commit kế tiếp trên nhánh (đỉnh nhánh ghi ở câu trả lời cuối).
- **Đã push** `origin/feat/ui-wp48-chuyen-dot-1` — **chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U48-5` mới đẩy fast-forward).
- **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi); **không** merge `main` (`D-358` ③).

---

**Hàng rào agent** (phiên `N161`): `ux` 1 lượt chính + 3 lượt vá (chạm trần 40 turn 2 lần, đã resume) · `docrev` **2 vòng** · `decider` **1 lượt**. Chặn dừng: **0**. Cảnh báo hook "thiếu khối JSON cuối": **1** khi `ux` chạm trần turn, đã khắc phục bằng resume + handback JSON. Ghi ngoài vùng ghi: **0**.

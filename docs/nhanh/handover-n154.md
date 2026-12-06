# Handover phiên N154 — `U47-1` (WP-47, chuỗi `ui-1`): U1 THIẾT KẾ XONG — đặc tả `UI-47` shell + thí điểm màn kho `DOC-OK` (P1=0); `D-365` chốt 8 câu mở (M2)

- **Hàng:** `U47-1` (loai `ui`, bước **U1 thiết kế**, vai `ux · arch · docrev · decider`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N154`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U47-1` · `.claude/skills/ui-pipeline/SKILL.md` §1 · `docs/ui/07-shell-thi-diem.md` (mới) · `D-327` · `D-346` · `D-329` · `D-361` · **`D-365`**.
- **Tiền đề:** `U46-4` (`N153`) `xong` (WP-46 đóng, FF `tich-hop/ui` tới `7f84fa0`). Phiên này **không** làm lại bước nào của WP-46; chỉ U1 của WP-47.

## 1. Đã xong

### 1.1 Baseline mở phiên (N154, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git status --short` · `git branch --show-current` | — | sạch · cắt `feat/ui-wp47-thi-diem` từ `origin/tich-hop/ui` (`d944f22`) |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **running/healthy** |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-47` | 0 | **XANH** — `07` ghi "Không có tài liệu feature" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1243** link markdown · **2617** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

`build`/`test` .NET **bỏ qua có lý do**: hàng **U1 thiết kế**, DoD U1 đòi **0 tệp code đổi** (chỉ tài liệu). Baseline code gần nhất: `N153` build **0 error/9 warning** · unit **2691/2691**.

### 1.2 `ux` — đặc tả `docs/ui/07-shell-thi-diem.md` (mới, **696 dòng**, **22 BR**)
- Khung `ui-pipeline` §4 đủ 7 mục + **§8 stub** (đánh giá thí điểm, điền ở `U47-4`): §1 mục tiêu/BR-01…BR-22 · §2 đối chiếu Nhanh · §3 giải phẫu (AppShell/Topbar 52px/BusinessSwitcher/CommandPalette/UserMenu/Sidebar 2 cấp 256/64/`Can`/skip-link + **ánh xạ 6 màn kho**) · §4 hành vi/bàn phím/quyền/selector không được bỏ · §5 i18n `vi` gốc + `en` · §6 API component · §7 ảnh dự kiến đổi.
- Phạm vi đúng `hang.noiDung`: 8 thành phần shell + **PermissionGate `<Can>` 7 nơi P-14** + skip-link `<main>` A-18 + **6 route kho** (`inventory/bill`, `bill/new`, `bill/[id]`, `bill/print`, `product/inventory`, `report/inventory`). Ngoài phạm vi ghi `docs/inbox/UI-47-ngoai-pham-vi.md` (18 dòng).

### 1.3 `arch` — `docs/ui/01-kien-truc-ui.md` **+181 dòng** (mục **§15**)
- §15.1 ranh giới 8 thành phần (T2 `packages/ui` vs ở lại `apps/admin-web`; điểm ghép layout server → `ShellChrome` client) · §15.2 hợp đồng props + luồng dữ liệu (`Sidebar` qua `UiStorage` như §13.3; `Can` fail-closed; `CommandPalette` listener chỉ `Ctrl/Cmd+K`, không đè POS `F1–F10`) · §15.3 ánh xạ 6 màn → pattern giữ selector/URL · §15.4 0 gói mới + `CommandPalette` body nạp động (giữ `D-361`) + 5 đường lùi · §15.5 rủi ro R23–R30 · §15.6 **7 mục lệch** chuyển `ux`/ORCH (arch không sửa `07`).
- **0 vi phạm ranh giới gói** (`boundaryViolations=[]`); 3 câu `DEC` (`AQ1` nguồn DN, `AQ2` ngôn ngữ, `AQ3` `RadioItem`).

### 1.4 `docrev` — 2 vòng → `DOC-OK`
| Vòng | VERDICT | P1 | P2 | P3 | Ghi chú |
|---|---|---|---|---|---|
| 1 | DOC-CHANGES | **1** | 7 | 8 | P1 = BR-11 buộc bỏ `.nh-table` khỏi **cả 6** màn, mâu thuẫn BR-21/§3.9 (bản in không JS) |
| 2 | **DOC-OK** | **0** | 2 | 3 | `ux` vá **16** mục (#1 P1 + #2–#8 P2 + #9–#16 P3); còn 2 P2 **doc-only** (lỗi lệnh kiểm) |

- 2 P2 còn lại (doc-only, không chặn dựng): #1 lệnh `rg 'nh-table'` của BR-11 thiếu đường dẫn (kết quả thật gồm `BillTable.tsx:316`, `BillForm.tsx:391`…); #2 BR-12 `BASE=tich-hop/ui` không resolve, phải `origin/tich-hop/ui`. → **nợ chuyển `U47-4`**.

### 1.5 `decider` — **`D-365`** (TẠM CHỐT, M2, uỷ quyền `D-327` ⑥)
8 ruling: (Q1/AQ2) **không** công tắc ngôn ngữ ở app, giữ `D-346`; (Q2/AQ1) BusinessSwitcher trái Topbar, **1 DN = nhãn tĩnh**, nhiều DN hoãn (cần `D-xx` + BE/FE); (Q3) CommandPalette v1 = **điều hướng** từ `MENU` lọc quyền (`cmdk 1.1.1`), body lazy; (Q4) <1024 = drawer phủ; (Q5) **0 gói mới**; (Q6) chấp nhận shell đổi khung **26 route `/{business}/**`**, thân 6 màn **0 px** + ngoại lệ §7.2, không nới `0.001`; (AQ3) thêm **additive** `RadioItem` vào `DropdownMenu` (giữ 36 tệp primitive); (8) xác nhận `D-346` theme/mật độ trong UserMenu. Ghi `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md` (`reviewBefore = release`).

### 1.6 Cổng đóng phiên (đo lại)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-47-docreview.md` | 0 | **DOC-OK · P1=0 · P2=2** |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-365` | 0 | **DAT** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1270** link · **2625** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `git status --porcelain` ngoài `docs/**`, `agents/state/**` | — | **0 tệp code/lockfile** đổi (DoD U1) |

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U47-1` đạt DoD U1.** Các mục dưới là **nợ có chủ**, không phải việc dở:
- **2 P2 doc-only** của DOCREV (`07`): BR-11 giới hạn đường dẫn `rg` ở **đúng 6 tệp thí điểm**; BR-12 đổi `BASE=origin/tich-hop/ui` — chủ `ux`, **vá trước `U47-4`** để `qa` kết luận được BR-11/BR-12.
- **3 P3 doc-only** (tiêu đề §5.1, BR-11 route 2 dùng `EditableGrid`/`.nh-table` trong `BillForm.tsx:391`, ghi thêm case `DropdownMenu` giữ BR-29=36) — dọn cùng lượt vá trên.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema DB, không chạm DB. Không cần `pg_dump` (`K-01`).

## 4. Quyết định mới

- **`D-365` — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2), phiên N154, hàng `U47-1`:** gộp 8 ruling cho WP-47 (ngôn ngữ · BusinessSwitcher · CommandPalette · Sidebar <1024 · 0 gói · phạm vi ảnh · `RadioItem` · xác nhận `D-346`). Có ④ Lùi + ⑤ Xem lại trước (`release`); ghi `docs/nhanh/decisions.md` + `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | 2 P2 + 3 P3 doc-only của `07` (lệnh kiểm BR-11/BR-12) | `ux` | Vá **trước `U47-4`** (testplan); không chặn dựng `U47-2` |
| 2 | BusinessSwitcher **nhiều DN** hoãn (chưa có endpoint danh sách DN) | `D-xx` + BE/FE | `D-365` ruling Q2; WP-47 chỉ nhãn tĩnh 1 DN |
| 3 | Công tắc **ngôn ngữ** trong UserMenu chưa làm | `D-xx` mới | `D-365` ruling Q1 giữ `D-346` (Storybook); `languageSlot` khai không render |
| 4 | `D-365` ở trạng thái **TẠM CHỐT** — cần người duyệt lại trước release | người | `docs/agents/hang-doi-xem-lai.md`, `reviewBefore=release` |
| 5 | Ảnh chuẩn `#8` gắn dữ liệu DB dev (CI DB trống có thể đỏ) | `U42-4`/`U51-4` | F-03; mask `thead` đã áp (`D-364`); không nới `0.001`/bỏ ca |
| 6 | P2 a11y theme tối `Progress`/drag-over (< 3:1) | `ds`/`ux` | Trước đây đã ghi nợ; đổi token cần `D-xx` |
| 7 | `docDeviation` vá primitive `DatePicker`/`Combobox` (WP-44) | `rev`/`docrev` | Cần BR-35 vào tài liệu |
| 8 | `D-334` checker testplan không đọc `## §1.` · `D-335` `pnpm build` EPERM Windows · `D-339` CRLF checkout chính | người/CI | CI Linux fail-closed; worktree sạch |
| 9 | `BR-08` p95 Windows · `BR-29` 5 route 260,9–265,1 KiB · First Load JS Linux chưa xác nhận | `qa`/`WP-47`/`ops` | `D-361` giữ 204.800 B |

**Chờ người** (gom một lần — không câu nào chặn `U47-2`; kế thừa N150–N153 + 1 câu mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Agent không merge `main`; registry vẫn `tich-hop/ui` | PR do người mở/merge |
| 2 | **`D-365` (8 ruling WP-47)** — duyệt lại trước release? | **Duyệt theo khuyến nghị** (không ngôn ngữ, 1 DN nhãn tĩnh, 0 gói, shell đổi 26 route khung, `RadioItem` additive) | Đã ghi `decisions.md` + hàng đợi `reviewBefore=release` | Dán sau `/chay-phien-code chuoi=ui-1` ở phiên kế |
| 3 | **BusinessSwitcher nhiều DN**: có mở endpoint danh sách DN ở WP sau không? | **Hoãn** tới khi có yêu cầu đa DN thật (0 đổi API ở WP-47) | `D-365` ruling Q2; EP + FE cần `D-xx` | Phiên kế / `D-xx` nếu cần |
| 4 | **Định dạng tiền `vi`**: giữ dấu chấm (`D-347`) hay đổi dấu phẩy như Nhanh? | **Giữ dấu chấm** (0 pixel) | `MoneyInput` theo `D-347` | Dán ở phiên kế |
| 5 | **Lượt CI Linux đầu** sau khi có PR: xác nhận đơn vị gzip Next + số route Linux | **Đọc bảng route `next build`; lệch ≤ 16 KiB/route ⇒ `ops` ghi baseline `linux-ci`** | Cổng bundle fail-closed đã có | Dán log ở phiên kế |
| 6 | P2 theme tối `Progress`/drag-over: sửa token ngay hay để `ds`/`ux` cùng `U47-2`? | **`ds`/`ux` quyết cùng WP-47** | Đã ghi nợ #6 | Phiên kế / `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U47-1` (WP-47) → mở `U47-2` (WP-47).**

- `U47-2` là hàng **`ui`**, bước **U2 dựng** (vai `fe`): chuyển shell (Topbar, Sidebar, CommandPalette, `AppShell` slot) sang `@ecommerce/ui` theo đặc tả `docs/ui/07-shell-thi-diem.md` + `01` §15; **giữ `data-testid`/URL/tham số** (`01` §9.1); `DropdownMenu` thêm **additive** `RadioItem` (D-365 AQ3, giữ 36 tệp primitive); CommandPalette body **nạp động** (giữ `D-361`).
- Điều kiện: probe Code WP-47 **XANH** (đã XANH ở N154). Vá **2 P2 doc-only** của `07` (BR-11/BR-12) trước hoặc cùng `U47-4`.
- Không nới `D-361`; **0 gói mới**; không sửa primitive/pattern `WP-44`/`WP-45`/`WP-46` thêm ngoài `RadioItem` additive.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` — cắt từ `origin/tich-hop/ui` (`d944f22`); commit đóng phiên sẽ có SHA sau commit (nguồn sự thật `git log -1`).
- **Push** `origin/feat/ui-wp47-thi-diem`. **Không** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U47-5` khi G6 xanh mới đưa vào nhánh tích hợp); **không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main`.
- Diff phiên: `docs/ui/07-shell-thi-diem.md` (mới 696) · `docs/reviews/UI-47-docreview.md` (mới 69) · `docs/inbox/UI-47-ngoai-pham-vi.md` (mới 18) · `docs/ui/01-kien-truc-ui.md` (+181) · `docs/nhanh/decisions.md` (+1) · `docs/agents/hang-doi-xem-lai.md` (+1) · `agents/state/phien-ui-1.json` · `docs/agents/bang-phien-ui-1.md`.

---

**Hàng rào agent** (phiên `N154`): `ux` 3 lượt (viết 50 tool + vá 16 mục) · `arch` 1 lượt (38 tool) · `docrev` 2 lượt (vòng 1: 76 tool chạm trần 60 turn → `SendMessage` ghi báo cáo; vòng 2: kiểm lại sau vá) · `decider` 1 lượt (26 tool). Cảnh báo hook "thiếu khối JSON cuối" cho `ux`/`arch`/`decider` là **dương tính giả** (báo cáo có khối JSON qua `SendMessage`); 1 cảnh báo `qa` là **tồn đọng phiên trước**. `git status` cuối mỗi vai đúng vùng ghi; **0 tệp code** đổi.

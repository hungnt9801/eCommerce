# Handover N136 — chuỗi `ui-1` · `U44-4` (WP-44 U3 kiểm) — **XONG: testplan 24 BR + 42 ảnh story + a11y/rev PASS; vá 2 P1 (`D-355`) + 2 lỗi ARIA**

- **Ngày:** 29/11/2026 · **WP:** WP-44 · **Hàng:** `U44-4` (`loai = ui`, bước `U3 kiểm`, vai `qa`·`a11y`·`rev`) · **Phiên:** N136
- **Nhánh WP:** `feat/ui-wp44-primitive` · **Nhánh tích hợp:** `tich-hop/ui` (đỉnh `98ae6cc`; **chưa** FF — hàng `U44-4` không phải `dong-wp`)
- **Trạng thái hàng:** ✅ **XONG** — `docs/tests/UI-44-testplan.md` phủ **24/24 BR**; **42 ảnh story** mới (`story-prim-*`), **0 ảnh route đổi**; `a11y` **PASS** (P1 do WP-44 = 0) · `rev` **PASS** (P1 = 0); **3 ca negative control** đỏ→xanh; `kiem-tat-ca.ps1` **14/14 exit 0**.

## 1. Đã xong

### 1.1 Baseline mở phiên (N136)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp44-primitive` = `347eaff` (N135), khớp `origin` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` — healthy (5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | **0** | XANH — "WP-44 không có mã tài liệu" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 379 tệp · **1126** link · 2317 backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U44-4` | 0 | **`PHIEN=N136`** |

### 1.2 Sản phẩm U3 — kiểm 24 primitive

| Nhóm | Kết quả |
|---|---|
| **qa** — testplan `docs/tests/UI-44-testplan.md` | **24/24 BR** (bảng `## 1. Phủ BR`), 228 ca vitest + script grep + Playwright story; số ca theo tầng ghi Domain/Application/API = không áp dụng (thư viện UI). |
| **qa** — harness ảnh story | `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts` (dùng `playwright.story.config.ts` + `storybook-server.mjs`, cổng 6106): **42 baseline** `story-prim-*` = 24 ảnh `AllStates` (mỗi ảnh nhúng sáng/tối/compact) + 18 ảnh lớp phủ **mở** sáng/tối (9 overlay × 2). Story Playwright **90/90** (2,5 m; gồm primitives 80 + Tokens 10). |
| **qa** — đo pixel thật (`boundingBox`) | Tabs **38/34** · control-h Button/Input/Select **36/32** · Dialog **400/520/720** · Drawer **400** · DatePicker `15/11/2026` + nhãn `vi` ("Tháng Mười Một 2026"/"Th 2") + `en` ("November 2026"/"Su") · Toast `aria-live` polite (success/info) / assertive (error), width 356. |
| **qa** — axe story | `AllStates` 24 story: **crit 0 · serious 24 (toàn `color-contrast`, artifact `StateBlock`+E1) · moderate 73**; lớp phủ **mở** tối 10: **crit 0 · serious 2 · moderate 8**; `label-content-name-mismatch = 0`; kiểm A-08 (combobox error / dropdown destructive / field error) = **0**. |
| **a11y** — `docs/reviews/UI-44-a11y.md` | **VERDICT: PASS** · **P1 do WP-44 = 0** · P2 = 2 (`aria-hidden-focus` Radix modal menu — BR-09 trap, P2; `.ui-btn--outline` toast = artifact nền iframe trắng) · E1 = `P1 (nền)` `D-351`. |
| **rev** — `docs/reviews/UI-44-review.md` | **VERDICT: PASS** · **P1 = 0** · P2 = 1 (nợ tài liệu `ux` cập nhật `04-primitive.md` theo `D-355`) · P3 = 5 (R-02 Combobox root thiếu `...rest`; R-03 thiếu ca vitest cho fix ARIA; R-04 `postcss.config.mjs` ngoài gói; R-05 evidence; R-06 diff 4 phiên). |

### 1.3 Vá 2 P1 (a11y vòng 1) + 2 lỗi ARIA (axe mở-overlay)

- **`D-355`** (decider TẠM CHỐT): màu **chữ** `--action-danger` → **`--danger-on-soft`** (theme-aware: sáng #991B1B, tối #FCA5A5) — **4 dòng/3 tệp**: `Label.css:15,36` · `Combobox.css:263` · `DropdownMenu.css:53`. **0 token mới** (`git diff packages/ui/src/tokens` rỗng — BR-04); giữ viền `--danger` và nền nút danger `--action-danger`.
- **A-01** DatePicker 2.5.3: `DatePicker.stories.tsx:96` thêm `labels={{ …labels, ariaLabel: "Chọn khoảng" }}` (0 pixel).
- **Combobox** `aria-valid-attr-value` (critical): `CommandList` luôn mount `hidden={loading||error}` ⇒ id listbox tồn tại (0 pixel).
- **Popover** `aria-dialog-name` (serious): story thêm `aria-label="Bộ lọc nhanh"` (primitive đã spread `...rest`; `Popover.tsx` không đổi).
- Commit vá: **`4fc2bb8`** (D-355); fix ARIA nằm trong commit đóng phiên dưới đây.

### 1.4 DoD — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact -Kind review -Path docs/reviews/UI-44-review.md` | **0** | DAT · `verdict=PASS · P1=0` |
| `check-agent-artifact -Kind review -Path docs/reviews/UI-44-a11y.md` | **0** | DAT · `verdict=PASS · P1=0` |
| `check-agent-artifact -Kind decision -Id D-355` | **0** | DAT |
| `check-agent-artifact -Kind testplan -Srs docs/ui/04-primitive.md` | **1** | **KHONG-DAT chỉ vì `D-334`** (checker regex `^##\s+1\.` không đọc heading `## §1.` của `docs/ui/**`); **kiểm tay: 24/24 BR có mặt, 3 dòng `exit` NC** |
| `pnpm --filter @ecommerce/ui exec playwright test -c e2e/visual/playwright.story.config.ts` | **0** | **90/90** (2,5 m) |
| `pnpm --filter @ecommerce/ui test` | **0** | **228/228** (29 tệp) |
| `negative-control.ps1` × 3 (NC-U44-1/2/3) | **0** | mỗi ca `exit 1` (đỏ) → khôi phục → `exit 0` (xanh); tệp sản phẩm khôi phục sạch |
| `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **14/14 · 594 s** — build 105,6 s · unit 35,1 · integration 37,4 · mermaid 16,3 · cổng tài liệu 1,4 · FE typecheck+vitest 37 · FE lint 24,8 · contrast 0,1 · build-storybook 15,4 · i18n 1,1 · gen:api 3,9 (0 diff) · DB 25/25 · test-cong 60/60. E2E bỏ qua (cần `-DayDu` — hàng `U44-5`). |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1126 link · 2335 backtick |
| Ảnh route | — | **0** ảnh `<số>-<slug>.png` bị sửa; `git status __screenshots__` chỉ 42 tệp `story-prim-*` mới |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U44-4`.**
- **Nợ tài liệu (P2, `ux` — PHẢI làm trước FF ở `U44-5`, cùng nhánh/PR):** cập nhật `docs/ui/04-primitive.md` theo **`D-355` ①(c)**: §1.4 BR-10 (câu "chữ lỗi = `--action-danger` trên `--surface` 6.47"), §3.2.3, §3.2.9, §3.3.3, §3.3.8, §3.4 cột invalid, §3.5 bảng **sáng** dòng "Chữ lỗi" + **khối tối** (thêm cặp `--danger-on-soft`: sáng 8.31/6.64, tối 9.41/7.71), §8 thêm **Q9** = `D-355`. Dùng số đo a11y (không tự đặt số).
- **P3 (rev):** R-02 `Combobox` root chưa forward `...rest` (spec §6 "mọi primitive forward `...rest`" — hàng sau); R-03 thêm ca vitest cho fix ARIA `CommandList hidden` (hiện chỉ có Playwright/axe mở-overlay phủ).
- **Chuyển hàng sau:** `U44-5` (`ops`·ORCH, F6/G6 + FF `tich-hop/ui`) → `U44-n` (người xem Storybook + duyệt AA `D-351`).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới

- **`D-355`** (TẠM CHỐT DEC, phiên N136): chữ đỏ ngữ nghĩa trên nền thường dùng **`--danger-on-soft`** thay `--action-danger` (0 token mới, AA cả 2 theme); A-01 sửa story; `ux` cập nhật spec cùng nhánh. Ghi ở `docs/nhanh/decisions.md`; hàng đợi `docs/agents/hang-doi-xem-lai.md`.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **Nợ tài liệu `D-355`** — `docs/ui/04-primitive.md` còn ghi "chữ lỗi `--action-danger`"; **phải sửa trước FF `tich-hop/ui`** | 🟠 | `ux` (đầu `U44-5`) |
| 2 | `aria-hidden-focus` của DropdownMenu (RRadix modal menu + focus trap BR-09) — axe tĩnh; **không** đặt `modal={false}` (phá trap) | 🟡 | `rev` xác nhận; `U44-n`/hàng sau |
| 3 | `.ui-btn--outline` toast = artifact harness (nền iframe trắng + ép dark), **không** phải lỗi primitive | 🟢 | `qa`/`a11y` (đã ghi) |
| 4 | **E1 nút chính** #059669/trắng = 3.77 (`D-351`) — ngoại lệ đã khai, chờ người quyết `U44-n` | 🟠 | người (`U44-n`) |
| 5 | **`D-334`** — checker testplan không đọc `## §1.`; dùng bằng chứng tay (24 BR + 3 NC). Nợ 1 regex, chủ người | 🟡 | người |
| 6 | **`pnpm build` (Next) `EPERM symlink`** ở copy `standalone` — nợ môi trường Windows có sẵn (`D-335`); compile+static xanh | 🟡 | người/CI |
| 7 | `tools/ecommerce-{run-chung,start,stop}.ps1` (local, gitignored) làm test-cong `Y1` đỏ nếu có mặt; cổng chạy bằng cách dời tạm rồi hoàn lại (tiền lệ N126–N135) | 🟢 | môi trường |
| 8 | `git add`-chưa: 42 PNG + spec + 3 tài liệu mới + 3 tệp nguồn ARIA nằm trong **commit đóng phiên** ngay sau handover | 🟢 | ORCH |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-4 → mở U44-5.**

- `PH next` ⇒ `U44-5` (`ops`·ORCH): F6 + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`; `docs/ops/UI-44-deploy.md` có đường lùi; `07` §13 một dòng; xanh ⇒ FF `feat/ui-wp44-primitive` → `tich-hop/ui`.
- **TRƯỚC FF:** gọi `ux` cập nhật `docs/ui/04-primitive.md` theo **`D-355`** (mục §2 trên) — nợ P2 bắt buộc, cùng nhánh/PR.
- Cổng `pnpm build` vẫn chạm nợ #6 (`D-335`); `-DayDu` cần Docker + API/Web cho E2E.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44-primitive` — `4fc2bb8` (D-355: danger-on-soft + DatePicker aria) + commit đóng phiên (testplan + 42 ảnh + a11y/review + Combobox/Popover ARIA + handover + registry) push ngay sau; `git log -1` lấy SHA.
- **Không** push `tich-hop/ui` (chỉ `dong-wp` mới FF); **không** mở PR; **không** merge `main`.
- So `origin/tich-hop/ui...HEAD`: 24 thư mục primitive + `index.ts` + `test/setup.ts` + `package.json` + `pnpm-lock.yaml` (WP-44, 4 phiên) + testplan/2 review/spec story/42 PNG.

---

**Hàng rào agent** (phiên `N136`): `qa` 3 lượt (vòng 1 harness; vòng 2 testplan+NC chạm trần 60 turn rồi tiếp 1 lượt; 1 lượt re-run ORCH) · `a11y` 2 lượt (vòng 1 CHANGES 2 P1; vòng 2 PASS chạm trần 40 turn rồi tiếp) · `decider` 1 (`D-355`) · `ds` 2 (D-355; ARIA) · `rev` 1 (chạm trần 30 turn rồi tiếp). Hook "thiếu khối JSON cuối" = dương tính giả đã biết (N128–N136). `git status` cuối: đúng vùng ghi từng vai; **0** `.cs`; 0 migration.

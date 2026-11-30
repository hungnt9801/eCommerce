# Handover phiên N142 — `U44-v3` (WP-44, chuỗi `ui-1`): qa · a11y · rev cho 36 primitive + vá S1–S7 + chụp lại ảnh

- **Hàng:** `U44-v3` (loai `ui`, bước **U3 kiểm**, vai `qa → a11y → rev`) · **Nhánh:** `feat/ui-wp44v-tham-my` · **Phiên:** `N142`.
- **Nguồn:** `docs/ui/04-primitive.md` (BR-01…28) + `docs/ui/04b-primitive-bo-sung.md` (BR-29…40) + `docs/ui/02-token.md` §7 · `D-355`/`D-356`/`D-357`/`D-358`.
- **Tiền đề:** `U44-vn` (người duyệt Storybook v2) + `U44-k2` (12 primitive + 3 showcase, Vitest 328/328) đã xong và push trên cùng nhánh.

## 1. Đã xong

### 1.1 Baseline mở phiên (N142, trước khi sửa)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH — "WP-44 không có mã tài liệu" |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1179 link · 2427 đường dẫn backtick |
| `pnpm --filter @ecommerce/ui test` | 0 | **328/328** (42 tệp) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm lint` | 0 | 0 error · 12 warning (có sẵn, `apps/admin-web`) |
| `git status --short` | — | sạch · nhánh `feat/ui-wp44v-tham-my` khớp `origin` (0/0) |

### 1.2 Việc `qa` (N142) — harness story 24→36 + font BR-25 + 3 showcase + chụp lại ảnh
- Mở rộng `apps/admin-web/e2e/visual/specs-story/primitives.spec.ts`: **24 → 36** primitive `AllStates` (selector gốc đọc từ CSS thật), thêm **36 ca `fontFamily BR-25`** (body bắt đầu `Inter` + `document.fonts` có FontFace `Inter` `loaded` + `.ui-btn` chứa `Inter`, sáng/tối) và **3 ảnh showcase** (`showcase-{danhsachdonhang,formphieu,hopthoai}--default`).
- **Playwright story (primitives):** `--update-snapshots` **143/143** → chạy lại không `--update` **143/143** (tất định). **Tokens:** `--update` rồi chạy lại **10/10**.
- **Ảnh:** `git status __screenshots__` = **48 M** (47 story: 42 `story-prim-*` cũ + 5 `story-*` token; **1 route**: `20-report-inventory.png`) + **15 ??** (12 `story-prim-<ten>-states` mới + 3 showcase). Tập đổi **nằm trong** danh sách ảnh cho phép `02` §7 (route dự đoán 29 > quan sát 1; **0** ảnh ngoài danh sách).
- **Route visual** (`playwright.visual.config.ts`, build lại `.next` từ nguồn hiện tại + `next start` cổng riêng): `--update-snapshots` **58/58** → chạy lại không `--update` **58/58** (~4.7–4.9 m).
- **Negative control `NC-U44-4`** (`tools/agents/negative-control.ps1`): bỏ 4 import `@fontsource/inter/*` trong `.storybook/preview.tsx` ⇒ test fontFamily **ĐỎ** đúng lý do (`document.fonts` không có Inter `loaded`) → khôi phục byte-gốc ⇒ **XANH**. Dòng bằng chứng tự ghi vào testplan.
- **Testplan** `docs/tests/UI-44-testplan.md` viết lại: phủ **BR-01…BR-40** (40/40), số ca theo tầng, ảnh, nợ, negative control.
- **Sự cố đã xử lý:** lần chạy NC đầu bị Bash 10-phút kill giữa chừng ⇒ script không kịp `finally` khôi phục; `preview.tsx` đã khôi phục **byte-identical với HEAD** (`git status` rỗng) rồi rebuild `storybook-static`. Đã kiểm `packages/ui/src/**` + `.storybook/**` sạch.

### 1.3 Việc `a11y`
- `docs/reviews/UI-44-a11y.md` cập nhật cho **36 primitive**. Số đo máy (axe-core 4.14.1): `AllStates` 36 → `critical 0 · serious 20 · moderate 111`; lớp phủ MỞ tối 10 → `critical 0 · serious 1`; gộp `critical 0 · serious 21`; `kiemTraA08` cả 4 = 0; `boQua=[]`. Tái lập `pnpm -C packages/ui test` = **328/328**.
- **E1 đóng** (`--action-primary` #047857 = 5.48), **E3 đóng** (`--surface-app` #F5F7FA ⇒ link/app 4.56). **Table dòng chọn tối** (`--link`/`--primary-soft`) = **5.49** ≥3:1 (việc `04b` §3.2 giao `U44-v3`). ToggleGroup 4.76/3.07 · Rating 7.04/10.02 · rỗng 4.76/3.07.
- `--text-muted` còn lại trong primitive chỉ ở placeholder/icon trang trí/phân cách (trên `--surface` trắng) — **không** có hint trên `--surface-app` (E2 đóng). Bàn phím 12 primitive mới đọc test thật: đạt.
- **`VERDICT: PASS`, P1 do WP-44 = 0.** Nợ chuyển tiếp: A-13 (story tối chưa tô nền) → `ds`; A-14 (`link-in-text-block` tối 2.03, spec BR-40 hover-only) → `ux`/`decider`; A-09 (Radix modal `aria-hidden-focus`) → `rev`/`qa`.

### 1.4 Việc `rev`
- `docs/reviews/UI-44-review.md` cập nhật. 12 primitive mới đúng ngữ nghĩa/ARIA + hành vi chỉ-hiển-thị (BR-29…40); **D1–D6 ĐẠT**; **D7** có 1 devDependency mới `@fontsource/inter@5.3.0` — **đã duyệt `D-356` ①(b)**, chỉ Storybook nạp. 0 `.cs`/migration/`schema.d.ts`; 0 tệp route đổi. **`VERDICT: PASS`, P1 do WP-44 = 0.**

### 1.5 DoD U3 (`ui-pipeline` §3) — ORCH tự chạy
| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-44-a11y.md` | 0 | DAT — `verdict=PASS · P1=0` |
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-44-review.md` | 0 | DAT — `verdict=PASS · P1=0` |
| `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/04-primitive.md` | **1** | **KHONG DAT** — `D-334` (SRS heading `## §1.` có `§`; checker regex `^##\s+1\.` đọc §1 rỗng). Nợ công cụ↔định dạng; §1 testplan vẫn phủ tay đủ BR-01…40 |
| `tools/agents/negative-control.ps1` (NC-U44-4) | 0 | đỏ→xanh, ghi testplan |
| `pwsh -File tools/kiem-tat-ca.ps1` (default, `GITHUB_HEAD_REF=wp44`, Y1 workaround) | **0** | **14/14 bước · 1168,4 s** — build 0 lỗi (342,6 s) · unit **2691** · integration **171** · mermaid **214/0** · doc-gate XANH · FE typecheck+Vitest · lint · contrast · storybook · i18n 78=78 · `gen:api` 0 · **DB 25/25** · **test-cong 60/60** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1179 link · 2427 đường dẫn |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `pnpm --filter @ecommerce/ui test` | 0 | **328/328** (42 tệp) — không giảm |
| `pnpm -r --if-present typecheck` · `pnpm lint` | 0 | 0 error · 12 warning nền |

**Hai thao tác môi trường (đã hoàn lại/ghi rõ):**
- **Y1:** tạm dời 3 tệp local git-ignored `tools/ecommerce-{run-chung,start,stop}.ps1` sang `artifacts/agent-tmp/y1-backup/` trong lúc chạy cổng rồi **hoàn lại** (tiền lệ N126…N141). Không sửa tệp nào trong `tools/`.
- **Suy WP của probe [6]:** regex không khớp nhánh `feat/ui-wp44v-tham-my` (`v` sau số) ⇒ chạy cổng với `GITHUB_HEAD_REF=wp44` (probe đọc biến này trước tên nhánh) ⇒ XANH.
- **`pnpm build` (Next) EPERM standalone** (`D-335`): chặn bước copy `.next/standalone`; `.next` (không standalone) vẫn hợp lệ. Đã build lại admin-web (page generation xong, chỉ standalone lỗi), serve `.next` bằng `next start` cổng riêng để chụp lại 29 ảnh route. Không sửa mã nguồn.

## 2. Chưa xong / cắt giữa

**Không có** — `U44-v3` hoàn thành ở điểm xanh. Hàng kế:
- `U44-v4` (F6 OPS + G6 `kiem-tat-ca.ps1 -DayDu` + FF `tich-hop/ui`) — **sau** `U44-v3`.
- Nợ **có chủ** (không phải việc dở): `D-334` (ops/người), A-13 (`ds`), A-14 (`ux`/`decider`), A-09 (`rev`/`qa`), `D-335` (người/CI).

## 3. Migration đã áp

**Không có** (0 `.cs`, 0 migration, 0 thay đổi schema). Không chạm DB dữ liệu (cổng chỉ đọc 25/25 bất biến; route visual tạo dữ liệu fixture có `runId`).

## 4. Quyết định mới

- **Không có `D-xx` mới.** Áp `D-355` (`--danger-on-soft`), `D-356` (`--action-primary` #047857 = 5.48; fontsource Inter cho Storybook), `D-357` (36 primitive + whitelist token), `D-358` (merge sớm `tich-hop/ui` → `main` sau `U44-v4` — người chốt ở `U44-vn`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `check-agent-artifact.ps1 -Kind testplan` exit 1 (`D-334`) | ops/người | Regex checker `^##\s+1\.` không đọc SRS `## §1.`; không sửa SRS/checker trong vai QA. |
| 2 | A-13 — 3 story tối (accordion/description-list/steps) chưa tô `--surface-app` ⇒ `color-contrast` artifact | `ds` | Sửa **story**, không đụng primitive. P2 nền. |
| 3 | A-14 — `link-in-text-block` tối: `--link-text` #60A5FA trên `--text` = **2.03** (<3) + không gạch chân; BR-40 chỉ gạch chân khi hover | `ux`/`decider` | Gốc **spec + token tối** (1.4.1); cần gạch chân thường trực/variant inline hoặc đổi `--link-text` tối. P2 nền. |
| 4 | A-09 — `aria-hidden-focus` `#storybook-root` (Radix modal `DropdownMenu`) | `rev`/`qa` | Mô hình Radix modal; Esc trả focus có ca; đề nghị thêm ca Tab-trap. P2. |
| 5 | `pnpm build` EPERM `.next/standalone` (`D-335`) | người/CI | Nợ môi trường Windows; `.next` hợp lệ, route images chụp qua `next start` cổng riêng. |
| 6 | Ảnh sinh trên **Windows** | người/CI | Cổng visual CI Linux phải tái sinh cả bộ (font fallback Inter). |
| 7 | Route visual: chỉ **1/29** ảnh route đổi (`20-report-inventory.png`) | `ux` (ghi nhận) | Thực tế < dự đoán `02` §7 (29); tập đổi là **tập con** của danh sách cho phép, 0 ngoài danh sách. |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `D-334` — sửa regex checker testplan (hoặc chuẩn hoá heading SRS) để `-Kind testplan` xanh | **Sửa checker** (một regex, rẻ; không đụng nội dung SRS) | Đã ghi nợ; không sửa ngoài vùng QA | Phiên `ops`/người sửa `tools/agents/check-agent-artifact.ps1` |
| 2 | A-14 (1.4.1 inline-link tối) — gạch chân thường trực hay variant inline/đổi token? | **Gạch chân cho Link inline** (rẻ, không đổi màu thương hiệu) | Đã ghi A-14; primitive giữ BR-40 | `ux` cập nhật `04` BR-40 + `decider` `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U44-v3 (WP-44) → mở U44-v4.**

- Hàng kế `U44-v4`: F6 `ops` + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (gồm E2E + so ảnh 29 route) + tài liệu deploy `UI-44v-deploy.md` (U44-v4 tạo trong `docs/ops/`) có đường lùi + `07` §13 một dòng; xanh ⇒ commit + push nhánh WP rồi **FF** `feat/ui-wp44v-tham-my` → `tich-hop/ui` (`git push origin <nhanh>:tich-hop/ui`, chỉ fast-forward).
- Sau `U44-v4` xanh: người merge `tich-hop/ui` → `main` theo `D-358` (PR do người mở).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44v-tham-my`: commit đóng phiên (handover + registry + spec + testplan + a11y/rev + ảnh) — nguồn sự thật `git log -1`. **Đã push** `origin/feat/ui-wp44v-tham-my`; **chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U44-v4`); **không** mở PR.

---

**Hàng rào agent** (phiên `N142`): `qa` **2 lượt** (lượt 1 chạm trần 60 turn sau khi đã xong harness + ảnh + NC, lượt 2 hoàn thiện testplan + sửa route claim; NC lần đầu bị Bash 10-phút kill — đã khôi phục `preview.tsx` byte-gốc) · `a11y` **1 lượt** (50 tool) · `rev` **1 lượt** (51 tool). Hook báo "thiếu khối JSON cuối" cho `qa`/`a11y`/`rev` — **dương tính giả đã biết** (JSON ở cuối handback). `git status` cuối: đúng vùng ghi (`qa` → `apps/admin-web/e2e/**` + `docs/tests/**`; `a11y`/`rev` → `docs/reviews/**`; ORCH → `docs/nhanh/**`, `agents/state/**`); **0** `.cs`, 0 migration, 0 `package.json`/`pnpm-lock.yaml` mới (devDep `@fontsource/inter` đã có từ `U44-v2`, `D-356`).

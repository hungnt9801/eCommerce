# Handover N127 — chuỗi `ui-1` · `U42-3` (WP-42 U3 kiểm) — **XONG: ảnh sáng 0 px ngoài M-15 + 5 ảnh story tối/compact + a11y/rev PASS; `D-346`**

- **Ngày:** 29/11/2026 · **WP:** WP-42 · **Hàng:** `U42-3` (`loai = ui`, bước `U3 kiểm`, vai `qa · a11y · rev`) · **Phiên:** N127
- **Nhánh WP:** `feat/ui-wp42-token` · **Nhánh tích hợp:** `tich-hop/ui` (chưa FF — làm ở `U42-4` `dong-wp`)
- **Trạng thái hàng:** ✅ **XONG** — DoD U3 đạt (route 54/54 · story 10/10 · E2E 8/8 · NC đỏ→xanh · a11y/rev PASS · `kiem-tat-ca` exit 0), **trừ** `check-agent-artifact -Kind testplan` chỉ đỏ vì `D-334` (regex công cụ `^## 1.` vs SRS `## §1.` — nợ đã biết, chủ người; tiền lệ `U41-3`).

## 1. Đã xong

### 1.1 Baseline mở phiên (N127)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch` · `git status --short` · `git branch --show-current` | 0 | cây sạch; nhánh `feat/ui-wp42-token` (HEAD `b21fd38` = `origin/...`) |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy) |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-42` | **0** | XANH — "WP-42 không có mã tài liệu" |
| `pnpm lint` | 0 | 0 error · 12 warning (nền) |
| `pnpm -r --if-present typecheck` | 0 | 2 gói Done |
| `pnpm test` (admin) | 0 | **60/60** |
| `pnpm --filter @ecommerce/ui test` | 0 | **71/71** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1085 link · 2188 backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

### 1.2 Sản phẩm U3

| Việc | Kết quả / số đo |
|---|---|
| **P1 hợp đồng ảnh — `D-346`** | Phát hiện dải `ThemeDensityControls` (U42-2) hiện trên **mọi route shell** ⇒ 5 route ngoài danh sách M-15 đỏ (`#3` 1473 · `#8` 1667 · `#9` 1311 · `#23` 1784 · `#24` 1437 px > ngưỡng 1296) trái `docs/ui/02-token.md` §7/BR-14. `decider` **`D-346`**: gỡ dải khỏi `Topbar.tsx` (giữ component + `ThemeProvider`/cookie + Storybook toolbar; **dời công tắc mật độ/theme sang menu người dùng `WP-47`**). Sau gỡ: **52/54**, chỉ còn `#16`/`#17` (M-15). |
| **QA — route visual** | Testplan `docs/tests/UI-42-testplan.md` (17/17 BR). Lượt sạch **54/54** (27 ảnh + 27 axe; 2.6 m) sau khi cập nhật **đúng 2** ảnh M-15 `16-customer-list.png` + `17-customer-detail.png`; `#18` **không** đổi (dưới ngưỡng `0.001`); 5 route từng đỏ về **0 px**. |
| **QA — story tối/compact** | Harness mới test-only: `playwright.story.config.ts` + `support/storybook-server.mjs` (Node built-in, 0 gói mới) + `specs-story/tokens.spec.ts`; **5 ảnh** `story-{compare,semantics-light,semantics-dark,density,typescale}.png`; browser-story **10/10 ×2** (14.2 s · 16.4 s). |
| **QA — E2E + NC** | E2E **8/8** (50.4 s). Negative control: **NC-1** route (`#3 dashboard`, mask `main`) và **NC-2** story (`story-semantics-light`, mask `body`) ⇒ đột biến **exit 1** → khôi phục **exit 0**; `negative-control.ps1` **DAT** cả 2; bằng chứng đã ghi vào testplan. |
| **A11y** | `docs/reviews/UI-42-a11y.md` — axe **27/27 route sáng = 43 vi phạm** (critical 2 · serious 27 · moderate 8 · minor 6) **parity khít UI-41** ⇒ WP-42 thêm **0** vi phạm route; axe story **5** = **0/3/15/0 = 18** (3 serious **chỉ light** thuộc E1/E2/E4 đã chấp nhận `D-344` Q1; **tối serious 0**); `check-contrast` **28/28** tối PASS; `VERDICT: PASS`, **P1 do WP-42 = 0**. |
| **P1 theme tối phát hiện ở U3** | `--badge-count-bg-aa` tối không được remap ⇒ `#0A6FD9` + `#0F172A` = **3.65** (< 4.5, axe serious). `ds` vá `theme.css` `--badge-count-bg-aa: var(--nh-blue-300)` (#93C5FD) ⇒ **9.90**; `check-contrast.mjs` thêm cặp bắt buộc (**28 cặp**); `tokens.test.ts` +1 ca (**72/72**); `docrev` vòng 3 `DOC-OK`; đặc tả §3.10/§6 cập nhật mapping tối. |
| **Rev** | `docs/reviews/UI-42-review.md` — D1–D8, BR-01…BR-17 spot-check, ranh giới gói, rò token client, phạm vi; **VERDICT: PASS**, P1 do WP-42 = 0; F-01/F-05/F-06 P3, F-02 (Compare story nested light) P2 story-only. |
| **Tài liệu** | `docs/ui/02-token.md` v3 (thêm `--badge-count-bg-aa` tối) + `docs/reviews/UI-42-docreview.md` v3 **DOC-OK P1=0/P2=0**; `check-agent-artifact -Kind docreview` **DAT**. |

### 1.3 DoD U3 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-42-a11y.md` | **0** | PASS · P1=0 · DAT |
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-42-review.md` | **0** | PASS · P1=0 · DAT |
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-42-docreview.md` | **0** | DOC-OK · P1=0 · P2=0 · DAT |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-346` | **0** | DAT |
| `check-agent-artifact.ps1 -Kind testplan -Path docs/tests/UI-42-testplan.md -Srs docs/ui/02-token.md` | **1** | **KHONG DAT — chỉ `D-334`**: `INFO BR trong SRS=0` do checker tách `^##\s+1\.` còn SRS dùng `## §1.`; testplan vẫn phủ **17/17 BR** (kiểm tay). Nợ công cụ chủ **người**; tiền lệ `U41-3`. |
| `tools/agents/negative-control.ps1` NC-1 + NC-2 | **0** | đột biến **exit 1** → khôi phục **exit 0** (cả 2) |
| `pwsh -File tools/kiem-tat-ca.ps1` (tạm ẩn 2 tệp local gitignored, hoàn lại ngay) | **0** | **11/11 DAT · 347,4 s** — build 72,9 s · unit **2691/2691** · integration **171/171** · mermaid **214/0** · probe WP-42 XANH · FE typecheck 0 · FE lint **0 error/12 warning** · `gen:api` **0 diff** · DB **25/25** · `test-cong-kiem` **60/60** |
| `pwsh -File tools/kiem-tat-ca.ps1` (không ẩn) | 1 | bước **[11]** 59/60 — **Y1** đỏ do 2 tệp **local gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` (dùng API chỉ-Windows; `.git/info/exclude:13-14`), **không** do WP-42 |
| Route visual (không `--update`) | 0 | **54/54** · 2.6 m (sau rebuild app; lặp lại sau E2E **54/54**) |
| Story visual (không `--update`) | 0 | **10/10** ×2 · 14.2 s / 16.4 s |
| E2E root | 0 | **8/8** · 50,4 s |
| `node packages/ui/scripts/check-contrast.mjs` | **0** | **28/28** cặp tối PASS (badge `-aa` #93C5FD/#0F172A **9.90**); sáng E1–E5 WARN (nợ `D-344` Q1) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U42-3`.** 0 tệp đang sửa dở; cây sạch sau commit đóng phiên.
- Ngoại lệ **có quyết định**: `check-agent-artifact -Kind testplan` đỏ vì `D-334` (công cụ, chủ người) — không phải testplan thiếu BR (đã phủ 17/17, mục negative-control PASS kiểm).
- `U42-4` (`dong-wp`: F6 OPS + G6 `-DayDu` + tài liệu deploy UI-42 trong `docs/ops` + FF `tich-hop/ui`) là **hàng kế**, không thuộc phiên này.

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 `.cs`.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Tóm tắt |
|---|---|---|
| **`D-346`** | TẠM CHỐT (DEC, N127; uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2) | **Gỡ dải `ThemeDensityControls` khỏi Topbar app** để theme sáng về **0 px ngoài 3 route M-15** (khớp `docs/ui/02-token.md` §7/BR-14 + DoD `U42-3`); **giữ** `ThemeProvider`/cookie `nh-theme`/`nh-density`, `ThemeDensityControls.tsx`, `setDensityAction`/`setThemeAction`, `DARK_THEME_ENABLED=false`, Storybook toolbar; **dời công tắc mật độ/theme sang menu người dùng `WP-47`** (hàng `U47-1`). **Thay thế một phần `D-345`** (chỉ vị trí dải; giữ Q1 `vite` + Q2 cờ tối/mật độ thật). `reviewBefore = U42-3 · WP-47 · merge tich-hop/ui → main · release`. |

`D-346` đã có dòng trong `docs/agents/hang-doi-xem-lai.md`. `D-344`/`D-345` vẫn hiệu lực phần còn lại.

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | **`D-334`** — checker testplan tách SRS bằng `^##\s+1\.`, tài liệu `docs/ui/*` dùng `## §1.` ⇒ `-Kind testplan` luôn KHONG-DAT cho `docs/ui/**`. DoD U3 đạt theo tiền lệ `U41-3`; sửa checker (nhận `§`) hoặc đổi heading là việc **người/`ops`** — không tự sửa trong U3 | 🟠 | người (D-334) |
| 2 | **Theme tối phải TẮT tới `WP-51`** (`BR-17`): `.nh-*` hardcode `#fff` ⇒ bật tối app-wide vỡ AA (1.92/2.54/1.23). `DARK_THEME_ENABLED=false` giữ đúng; công tắc dời `WP-47`; bật ở `WP-51` sau khi gỡ `.nh-*` | 🟠 | `ds`/`fe` (`WP-47`/`WP-51`) |
| 3 | **AA sáng E1–E5** (nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86) — giữ màu thương hiệu Nhanh, `D-344` Q1; chuyển biến thể AA ở `U44-n` (người xem) | 🟠 | người xem + `qa`/`a11y` (`U44-n`) |
| 4 | **2 tệp local gitignored** `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` làm bước [11] Y1 đỏ; `-DayDu` ở `U42-4` trên máy này phải **dời/xoá** chúng trước (không phải nợ WP-42) | 🟡 | người/local env |
| 5 | `pnpm build` đỏ `EPERM symlink` pha `output:"standalone"` trên Windows (env, `D-339`/`D-340`); `✓ Compiled successfully` + `4/4 static` OK. CI/Linux xanh | 🟡 | người/CI |
| 6 | Story `Compare` dưới **toolbar Tối**: panel `data-theme="light"` lồng nhau không khôi phục token sáng (không có khối `[data-theme="light"]`) ⇒ nhãn "Sáng" sai; **chỉ story**, bằng chứng sáng vẫn đủ qua `compare-sang`/`story-compare.png`. Sửa trong story (không đổi `theme.css`) — a11y A-14/rev F-02 | 🟡 | `ds` (story-only) |
| 7 | `ThemeDensityControls.tsx` **dead code có chủ đích** (giữ cho `WP-47`, `D-346`); docstring "trên topbar" lỗi thời; chuỗi chưa i18n | 🟢 | `ds`/`fe` (`WP-43`/`WP-47`) |
| 8 | F-02/F-03 mask `tbody`/`fullPage:false` (UI-41) — độ phủ cổng ảnh; gốc DB tất định `U42-4`/`U51-4`; ảnh sinh trên Windows phải tái sinh CI Linux | 🟡 | `qa`/`ops` (`U42-4`/`U51-4`) |
| 9 | `docs/agents/bang-phien-ui-1.md` §4 ghi "37 route" (số kế hoạch) trong khi ảnh chuẩn thực tế **27** (28 `page.tsx` − 1 redirect; `D-329` AQ1 + `01` §7.3) — chỉ là nhãn kế hoạch, không sửa số | 🟢 | người/`ux` khi rà tài liệu |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-42 U3 (`U42-3` đạt) → mở `U42-4`.**

- `PH next` ⇒ hàng kế `U42-4` (`dong-wp`, vai `ops · ORCH`): F6 OPS + G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`, thêm `build-storybook` + kiểm tương phản vào cổng, viết tài liệu deploy UI-42 trong thư mục `docs/ops` (tạo ở `U42-4`) có đường lùi, `07` §13 một dòng, rồi **FF** `feat/ui-wp42-token` → `tich-hop/ui` khi G6 xanh.
- **Trước `-DayDu`**: dời/xoá 2 tệp local gitignored `tools/ecommerce-run-chung.ps1`/`ecommerce-start.ps1` (Y1) — nếu không bước [11] đỏ dù không do WP-42.
- Đọc `D-346` + `docs/tests/UI-42-testplan.md` §5/§6 + `docs/reviews/UI-42-a11y.md` + `docs/reviews/UI-42-review.md`; không làm lại U1/U2/U3.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp42-token` cắt từ `origin/tich-hop/ui` @ `9828de0`; phiên N127 thêm 6 commit: `b3c29a1` (D-346 gỡ dải) · `d1a152d` (QA testplan/harness/ảnh) · `5aebddc` (NC) · `48ae82e` (badge AA tối) · `e84da98` (doc v3) · `0dd59a8` (testplan 3.65) · `7fa1419` (a11y) · `6e4591d` (rev) + commit đóng phiên (handover + `07` §13 + bảng chuỗi + state).
- **Đã push** `origin/feat/ui-wp42-token` sau từng mốc; **chưa** FF `tich-hop/ui` (thực hiện ở `U42-4` `dong-wp` khi G6 xanh, phương án B). **Không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N127`): `decider` ×1 (`D-346`) · `ds` ×2 (gỡ dải Topbar; vá `--badge-count-bg-aa` tối) · `qa` ×1 + 2 lần tiếp (retest dark + sửa 3.65) · `ux` ×1 (đặc tả v3) · `docrev` ×1 (vòng 3) · `a11y` ×1 · `rev` ×1. Hook báo "thiếu khối JSON cuối" ở hầu hết vai = **dương tính giả** đã biết (JSON có trong hand-back; các checker `check-agent-artifact` đều DAT, trừ testplan vì `D-334`). ORCH tự chạy mọi cổng (không tin số vai báo): route 54/54 · story 10/10×2 · E2E 8/8 · NC đỏ→xanh · `kiem-tat-ca` exit 0. `git status` cuối: đúng phạm vi (`packages/ui/**`, `apps/admin-web/{components,app}`, `apps/admin-web/e2e/**`, `docs/**`, `agents/state/**`), 0 tệp ngoài vùng, 0 migration.

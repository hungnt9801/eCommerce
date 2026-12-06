# Handover phiên N147 — `U45-3` (WP-45, chuỗi `ui-1`): U3 kiểm XONG — harness 46 story + 103 ca Playwright, a11y PASS, rev PASS; BR-08 perf đỏ (nợ `U45-4`)

- **Hàng:** `U45-3` (loai `ui`, bước **U3 kiểm**, vai `qa → a11y → rev`) · **Nhánh:** `feat/ui-wp45-bang-loc` · **Phiên:** `N147`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U45-3` · `docs/ui/05-bang-loc.md` (34 BR) · `D-329` (ghim TanStack, virtual nạp động) · `D-353` (nhãn) · `D-359` (12 câu U45-1) · **`D-360`** (maxHeight + cách đo perf/bundle + NC).
- **Tiền đề:** `U45-2` (`N145`) + `U45-2b` (`N146`) `xong` — 487 test UI, probe WP-45 XANH.

## 1. Đã xong

### 1.1 Baseline mở phiên (N147, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` | 0 | XANH — "WP-45 không có mã tài liệu" |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1211** link · **2471** backtick · 0 chết |
| `pnpm --filter @ecommerce/ui test` | 0 | **487/487** (58 tệp) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm lint` | 0 | 0 error · **12 warning** (có sẵn, `apps/admin-web`) |
| `git status --short` · `docker compose ps` | — | sạch · postgres+redis running (5433/6380) |

### 1.2 `decider` — `D-360` (TẠM CHỐT) + `ds` vá ảo hoá + `ux` bổ sung đặc tả
- **Phát hiện (QA lượt 1):** story `DataTable/1000Rows` + `Templates/CRUD/DanhSach/1000Rows` render **đủ 1000/1000 dòng**, KHÔNG có cửa sổ ảo hoá: `.ui-datatable__scroll` không có chiều cao giới hạn nên virtualizer render hết.
- **`D-360`** (TẠM CHỐT, `ds`/`ux`/`qa`/`ops`): (1) `ds` thêm prop **additive** `maxHeight?: number | string` — khi có ⇒ `.ui-datatable__scroll` nhận `max-height` (số ⇒ px) + `overflow-y:auto` + `tabIndex={0}`; không truyền ⇒ hành vi cũ y hệt; story `1000Rows` truyền `maxHeight="70vh"`. (2) Đo 60 fps bằng rAF thật, **giữ** ngưỡng p95 ≤ 16,7 ms, vượt ⇒ ghi đỏ + nợ CI Linux `U45-4` (không nới, không CPI). (3) U45-3 đo chunk Storybook raw+gzip; ngân sách route < 200 KB gzip = nợ `U45-4`/`WP-47`. (4) BR-05/BR-18 = QA lượt 2; BR-33 = `WP-47`. (5) NC = Vitest tích hợp + đột biến mã đã commit.
- **`ds`:** 4 tệp `packages/ui` — `DataTable.tsx` (prop + style/tabIndex), `DataTable.stories.tsx` (bỏ wrapper `70vh`, `maxHeight="70vh"`), `DataTable.test.tsx` (+3 ca: 560 / "70vh" / không prop), `Templates/CRUD/DanhSach.stories.tsx` (thread `maxHeight`). Test **487 → 490**; lint/typecheck/test/storybook 0.
- **`ux`:** `docs/ui/05-bang-loc.md` §3.2 (container cuộn) + §6.1 (hàng prop `maxHeight`) — additive, **giữ 34 BR**.

### 1.3 `qa` — harness story 46 story §7 + testplan 34 BR (commit `c0945c5`)
- `apps/admin-web/e2e/visual/specs-story/patterns.spec.ts` (mới): 46 story pattern/template §7 — ảnh baseline `story-pat-*.png` (sáng, comfortable) + **axe 2 theme** + đo pixel BR-07 + màn hẹp 1024 BR-31. 96/96 xanh lần đầu.
- 46 ảnh mới `__screenshots__/story-pat-*.png`; `.run/{axe,pixel}-story-patterns-summary.json` (gitignore).
- `docs/tests/UI-45-testplan.md` phủ **BR-01…BR-34** (nền 29 đầy đủ + 5 một phần).

### 1.4 `qa` lượt 2 — perf + chunk + BR-05/BR-18 + tích hợp + NC (commit `8ddd421`)
- **Ảo hoá sau `maxHeight`:** 2 story `1000Rows` render **19/1000** dòng, `1` dòng đệm `aria-hidden`, `aria-rowcount=1001`, `aria-rowindex` đầu = 2, container `max-height 70vh (630px)` + `overflow-y:auto` + `tabindex=0`. **Chỉ 1 ảnh đổi byte** (`Templates/CRUD/DanhSach/1000Rows`); **45 ảnh byte-identical**; route **0 ảnh đổi**.
- **Perf rAF** (Chromium headless `156.0.8078.4`, 1440×900, warm-up 30 frame, ≥ 2 s): `patterns-datatable--rows-1000` p95 **17,80 ms** (median 16,65, max 20,00); `templates…rows-1000` p95 **19,10 ms** (median 16,60, max 27,30) ⇒ **VƯỢT 16,7 ms, BR-08 CHƯA ĐẠT** (ghi đỏ, không nới, không CPI; nợ `ops` CI Linux `U45-4`).
- **Chunk Storybook (gzip-9):** DataTable chính `DataTable-DzS-UptR.js` **47 048 B raw / 14 697 B**; lazy `DataTableVirtual-gv8EqXmq.js` **37 530 B / 11 061 B**. Story `20Rows` **không** request chunk lazy; `1000Rows` **có** ⇒ `import()` tải muộn đúng (BR-29 phần gói). `pnpm --filter @ecommerce/admin-web build` = **exit 1 EPERM** `.next/standalone` (`D-335`) ⇒ không đo route, nợ `U45-4`/`WP-47`.
- **BR-05:** cuộn `scrollLeft` 242; cột ghim trái x 50→50, phải 593→593 (sticky đứng yên). **BR-18:** rail DetailLayout **320 px** ở cả 1280 và 1440.
- `packages/ui/test/vitest.qa.config.ts` (esbuild JSX automatic — lý do `D-329`/plugin hiện tại) + `packages/ui/test/patterns.integration.test.tsx` **9/9** (grouped `scope=rowgroup` + `aria-rowcount/rowindex`, EditableGrid Enter/Tab/Esc, TreeView ↑/↓/→/←, `maxHeight`).
- **Negative control 4/4 đỏ→xanh** (ORCH chạy `tools/agents/negative-control.ps1` trên mã đã commit; `TestCommand` = vitest config QA): NC-U45-1 bỏ `scope="rowgroup"` · NC-U45-2 `aria-rowcount` thiếu +1 · NC-U45-3 tắt `Enter` EditableGrid · NC-U45-4 tắt `ArrowRight` TreeView — mỗi ca `exit 1` → khôi phục → `exit 0`.

### 1.5 `a11y` PASS + `rev` PASS (commit `25bdc56` · `8c94b51`)
- **`a11y`** `docs/reviews/UI-45-a11y.md`: axe real-browser **92 lượt** (46 story × sáng/tối) — **0 critical · 0 serious**; 202 moderate toàn `landmark-one-main`/`page-has-heading-one`/`region` do iframe Storybook (2 template 0 vi phạm). `scrollable-region-focusable` đạt nhờ `tabIndex=0` (`D-360`). Bàn phím 12/12 pattern ngữ nghĩa đúng, 7/12 có ca tường minh (P3). Tương phản AA `color-contrast` 0 cả 2 theme. Màn hẹp 1024 không tràn. **`VERDICT: PASS`, P1 0/P2 0/P3 6.**
- **`rev`** `docs/reviews/UI-45-review.md`: D1–D8 đạt; `maxHeight` additive, primitive `TableContainer` không đổi; BR-32 0 quyền, BR-33 0 `nuqs`/`next/navigation`; D2 0 hex/rgb + 0 `var(--nh-`; D4 0 chuỗi vi + 0 `next-intl`; D6 `schema.d.ts` 0 đổi + 0 `.cs`; D7 ghim chính xác `@tanstack/react-table 9.3.1` + `@tanstack/react-virtual 3.14.28` nạp động. **`VERDICT: PASS`, P1 0/P2 1 (perf BR-08 nợ)/P3 3.**

### 1.6 Đo lại cuối phiên (ORCH tự chạy, không tin số vai báo)
| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm --filter @ecommerce/ui test` | 0 | **490/490** (58 tệp; nền 487 → **+3**) |
| `pnpm --filter @ecommerce/ui exec vitest run --config test/vitest.qa.config.ts` | 0 | **9/9** |
| Playwright story `patterns` (sau rebuild) | 0 | **103/103** · 46 story · axe 92 lượt 0 serious/critical |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | Storybook build thành công |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm lint` | 0 | 0 error · **12 warning** (không mới) |
| `pnpm --filter @ecommerce/ui contrast` | 0 | **28/28** tối · **14/14** sáng AA; 4 WARN nợ E2–E5 (không mới) |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1211** link · **2485** backtick · 0 chết |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind review` (a11y + rev) | 0/0 | DAT — `verdict=PASS · P1=0` |
| `… -Kind decision -Id D-360` | 0 | DAT |
| `… -Kind testplan -Srs docs/ui/05-bang-loc.md` | **1** | **D-334** — checker không đọc heading `## §1.` (nợ người); BR phủ kiểm tay 34/34 |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-45` | 0 | XANH |
| **`pwsh -File tools/kiem-tat-ca.ps1` (worktree sạch @ `523340f`)** | **0** | **14/14 bước · 441,2 s** — build 88 s (0 error/9 warning) · unit **2691/2691** · integration **171/171** · mermaid 214/0 · FE Vitest · lint · contrast · storybook 14,6 · `gen:api` 2,9 · DB **25/25** · test-cong **60/60** |

> **Worktree sạch:** `D:/Projects/Tools/eCommerce-n147` (nhánh đo tạm `feat/ui-wp45-n147-measure`, `git worktree prune` đã gỡ metadata) đúng SHA `523340f`; bootstrap `pnpm install` (3m12) + `npm --prefix tools install` + `dotnet build` (0 error/9 warning) + `pnpm gen:api` (82/82) trước cổng. Thư mục tạm còn 1 tệp bị khoá (`Invalid argument` khi xoá — xem §5).

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — mọi bước `qa → a11y → rev` xong, U3 DoD xanh trừ 2 nợ có chủ:
- **BR-08 perf 🟡:** p95 **17,80/19,10 ms** > 16,7 trên headless Windows (median ~16,6). Theo `D-360` ②, **không** đánh xanh, **không** nới ngưỡng; `ops` đưa phép đo vào CI Linux `U45-4`, QA đo lại.
- **BR-29 ngân sách route 🟡:** chunk Storybook đã đo; ngân sách route < 200 KB gzip + `admin-web build` EPERM `.next/standalone` (`D-335`) ⇒ nợ `U45-4`/`WP-47`.
- **BR-33 URL 🟡:** hành vi `?page/?sort/reset page=1` thuộc `WP-47` (`D-360` ④).
- **`D-334`:** checker `-Kind testplan` exit 1 do SRS heading `## §1.`; ORCH kiểm tay 34/34 (nợ người sửa regex).

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 schema, không chạm DB. Chỉ thêm/đổi `packages/ui/**`, `apps/admin-web/e2e/visual/**`, `docs/**`, `agents/state/**`. Không có gói mới (`D-329`/`D-360` giữ nguyên).

## 4. Quyết định mới

- **`D-360` — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2)**, phiên N147, hàng `U45-3`: DataTable thêm `maxHeight?: number | string` (additive; inline style + `overflow-y:auto` + `tabIndex=0`; undefined = cũ) + story `1000Rows` `maxHeight="70vh"`; đo 60 fps bằng rAF thật giữ ngưỡng p95 ≤ 16,7 ms (vượt ⇒ đỏ + nợ CI Linux `U45-4`); U45-3 đo chunk Storybook raw/gzip, ngân sách route < 200 KB gzip = `U45-4`/`WP-47`; BR-05/BR-18 = QA lượt 2, BR-33 = `WP-47`; NC = Vitest tích hợp + đột biến mã đã commit (`packages/ui/test/`, `-TestCommand` vitest config QA). `reviewBefore = merge tich-hop/ui → main`. Hàng đợi: `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` nào khác.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | **BR-08 perf** p95 17,80/19,10 ms > 16,7 (headless Windows) | `ops` + `qa` | `U45-4` dựng cổng CI Linux; QA đo lại. **Không** nới ngưỡng, **không** đánh xanh (D-360 ②). |
| 2 | **BR-29 ngân sách route** < 200 KB gzip chưa đo; `admin-web build` EPERM | `ops` `U45-4` / `WP-47` | `tools/kiem-ngan-sach-bundle.ps1` chưa có (ops tạo ở U45-4); `D-335` nền Windows. |
| 3 | **BR-33 URL** (`?page/?sort`, reset `page=1`) | `WP-47` | Pattern controlled đã đạt; hành vi URL thuộc app. |
| 4 | **`D-334`** checker testplan không đọc `## §1.` | người | Nợ công cụ; `kiểm tay` 34/34 đã ghi trong testplan. |
| 5 | 5 pattern chưa có ca bàn phím tường minh (Pagination/PageTabs/StatCard/ExportButton/Timeline) + DataTable sort/Shift+Space + TreeSelect Tab-không-trap | `qa`/`ds` (hàng sau) | P3 a11y A-01/A-02/A-03; hành vi đã đúng theo mã. |
| 6 | Thư mục tạm `D:/Projects/Tools/eCommerce-n147` còn tệp khoá | ORCH/người | `git worktree prune` đã gỡ metadata; `Remove-Item -Recurse -Force` khi tiến trình nguồn dừng (không kill tiến trình ngoài phạm vi). |
| 7 | `pnpm-lock.yaml` không đổi phiên này (0 gói mới) | — | — |

**Chờ người** (gom một lần; không câu nào chặn việc đã xong):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp `tich-hop/ui` → `main` và tự merge** | Đang chờ; registry vẫn `tich-hop/ui`; U45-3 **không** FF lên `tich-hop/ui` (chỉ `U45-4` khi G6 xanh) | PR do người mở/merge |
| 2 | `D-334` sửa regex checker testplan | **Sửa checker** | Đã ghi nợ; ORCH kiểm tay 34/34 | Phiên `ops`/người sửa `tools/agents/check-agent-artifact.ps1` |
| 3 | A-14 — gạch chân Link inline (P3) | **Gạch chân thường trực** | Primitive giữ BR-40 | `ux` cập nhật `04` BR-40 + `decider` `D-xx` nếu đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U45-3` (WP-45) → mở `U45-4` (WP-45).**

- `U45-4` (F6 OPS + G6): `ops` chạy `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (**không** chạy song song build/test khác — N69); viết tài liệu triển khai (thư mục `docs/ops/`, tên tệp UI-45-deploy.md) có đường lùi; **thêm kiểm ngân sách bundle** (`tools/kiem-ngan-sach-bundle.ps1` + bước `kiem-tat-ca`) và **cổng perf CI Linux** cho BR-08; `07` §13 một dòng; G6 xanh ⇒ **FF `feat/ui-wp45-bang-loc` → `tich-hop/ui`** (fast-forward, không merge `main`).
- QA đo lại BR-08 trên cổng CI Linux; nếu đạt ⇒ đóng BR-08; nếu vẫn vượt ⇒ `PH dodang` + mở hàng vá.
- `D-334` vẫn chờ người; `admin-web build` EPERM `D-335` chờ CI Linux (route budget WP-47).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp45-bang-loc` cắt từ `origin/tich-hop/ui` (`befcc92`); N145 + N146 đã có; **N147 thêm 8 commit**: `5feb40e` (D-360 + state) · `eb41e08` (feat `maxHeight`) · `cb34b5b` (docs/ui spec) · `c0945c5` (test harness 46 story) · `8ddd421` (perf/chunk/NC/integration + ảnh 1000Rows) · `25bdc56` (a11y PASS) · `8c94b51` (rev PASS) · `523340f` (điền NC vào testplan). Nguồn sự thật `git log -1`.
- **Push** `origin/feat/ui-wp45-bang-loc` sau từng điểm xanh tới `523340f`. **Không** FF lên `tich-hop/ui` ở hàng `U45-3` (chỉ `U45-4` khi G6 xanh). **Không** mở PR (PR xếp chồng cuối chuỗi); **không** merge `main` (người).

---

**Hàng rào agent** (phiên `N147`): `qa` **3 lượt** (lượt 1 harness 46 story 62 tool; lượt 2 perf/chunk/integration 40+ tool; lượt 3 sửa placeholder NC) · `decider` **1 lượt** (5 câu, ghi `D-360`) · `ds` **1 lượt** (30 tool) · `ux` **1 lượt** (20 tool) · `a11y` **2 lượt** (chạm trần 40 turn lượt 1, resume ghi báo cáo) · `rev` **1 lượt** (43 tool). Hook báo "thiếu khối JSON cuối" ở `qa`/`a11y`/`rev` — **dương tính giả** như N142–N146 (JSON có trong handback; `qa` lượt 1 gửi dạng message sau hook). `git status` cuối phiên đúng vùng ghi (`ds` → `packages/ui/**`; `qa` → `apps/admin-web/e2e/**`, `docs/tests/**`, `packages/ui/test/**`; `a11y`/`rev` → `docs/reviews/**`; `ux` → `docs/ui/05-bang-loc.md`; `decider` → `docs/nhanh`, `docs/agents`; ORCH → `docs/nhanh/**`, `docs/agents/**`, `agents/state/**`); **0 tệp `apps/admin-web/app|components`, `e2e/tests`, `messages`, `schema.d.ts` (nội dung), `.claude/**`**; 0 `.cs`, 0 migration.

# Handover phiên N169 — `U49-4` (WP-49, chuỗi `ui-1`): U3 KIỂM XONG — testplan đợt 2 · ảnh route/story · E2E · axe · negative control · a11y PASS · rev PASS (`D-384`)

- **Hàng:** `U49-4` (loai `ui`, bước **U3 kiểm**, vai `qa · a11y · rev`) · **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · **Phiên:** `N169`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U49-4` · `.claude/skills/ui-pipeline/SKILL.md` §3 · `docs/ui/09-chuyen-dot-2.md` §1.4/§7 · handover `N168` · `D-376`…`D-384`.
- **Tiền đề:** `U49-3` xong ở `N168` (đỉnh `5897e76`). Nhánh WP-49 tiếp tục trên đỉnh đó.

## 1. Đã xong

### 1.1 Chuẩn bị + baseline (đầu phiên)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · nhánh `feat/ui-wp49-chuyen-dot-2` |
| `docker compose ps` | — | `ecommerce-postgres` + `ecommerce-redis` **running** |
| lock `artifacts/agents/tu-dong/chay-tu-dong.lock` | — | có, `CHAY_TU_DONG_PHIEN=1` ⇒ đang là bộ chạy, hợp lệ |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-49` | 0 | **XANH** — WP-49 không có mã tài liệu |
| `PH check` (đầu phiên) | 0 | `OK: bang khop registry` · `PH start` ⇒ `PHIEN=N169` |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (đều có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691 pass · 0 fail** |
| `kiem-link-tai-lieu.ps1` (đầu phiên) | 0 | PASS — **452** tệp · **1 353** link · **2 856** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |

### 1.2 `qa` — testplan + test + ảnh + E2E + axe + negative control
| Việc | Bằng chứng (ORCH đo lại) |
|---|---|
| `docs/tests/UI-49-testplan.md` | phủ **đủ 30 BR** (BR-01…BR-30); checker `-Kind testplan` exit 1 **chỉ vì `D-334`** (SRS heading `## §1.`), ORCH kiểm tay 30/30 |
| `apps/admin-web/test/ui49-chuyen-dot-2.test.ts` | **35 ca** mới; admin test **86 → 121/121** (9 tệp) |
| Story | build-storybook 0 · **13 PNG mới** §7.2 (`story-pat-patterns-chart-*` 5 + `story-pat-templates-*` 8) · **0 ảnh story cũ đổi** · clean **378/378** |
| Route | rebaseline **10 PNG** §7.1 (`02-login`, `en-02-login`, `03-dashboard`, `en-03-dashboard`, `04-product-item`, `06-order-manage`, `07-order-detail`, `11-inventory-bill-print`, `15-print-bill`, `19-report-revenue`) · **0 ảnh ngoài danh sách** · 0px `#5/#8/#9/#20` khớp baseline HEAD · clean **62/62 ×2** |
| E2E | `tools/e2e.ps1` **8/8 exit 0** (05-in sửa **test-only** `đ`→`₫` theo §5.3; 06 flaky 1 lần rồi xanh) |
| axe route | 27/27 route, 0 bỏ qua: 8 route phạm vi **0/0/0/0** sau vá; ngoài phạm vi còn critical 1 ở `12-pos-bill` (`WP-50`) |
| axe story | 118 lượt (59 story × 2 theme): **critical 0 · serious 0** · `duplicate-id` **0**; moderate 230 chỉ là rule harness iframe |
| Màn hẹp | `hep-summary`: **4/4** @1024 `scrollWidth == clientWidth` (12/12 ca 1280/1024/768) |
| BR-17 no-JS | spec `06-br17-br30.spec.ts`: **2/2** route in (`print/bill/[id]`, `inventory/bill/print?ids=`) render số chứng từ + tổng tiền + dòng hàng khi `javaScriptEnabled:false` |
| BR-30 reduced motion | **1/1** `.ui-chart` + SVG `animation-name:none`, `transition-duration` ≤ 0,01 ms |
| BR-27 bundle | **BO QUA DO** trên Windows (`D-335` EPERM `.next/standalone`); đo ở CI Linux (fail-closed) |
| Negative control | **3/3 đỏ→xanh** bằng `tools/agents/negative-control.ps1`: NC-UI49-1 sentinel dashboard `page.tsx:73` · NC-UI49-2 `OrderStatusBadge` tone · NC-UI49-3 bỏ BOM `buildCsv` (`lib/report.ts:89`) |

### 1.3 `a11y` — 2 P1 đã vá, review PASS
| Mã | Mức | Nội dung | Vá |
|---|---|---|---|
| A-01 | P1 | `StatCard` tự sinh `aria-label` không chứa unit/delta ⇒ `label-content-name-mismatch` (story Dashboard 4/1 node, route `03-dashboard` 3/4 node) | `c41904b`: bỏ `aria-label` tự sinh (chỉ gắn khi có prop `ariaLabel?` — prop vốn có, **0 đổi API công khai**), thêm text node phân cách vô hình; +2 ca test (UI **867 → 869**) |
| A-02 | P1 | `order/manage/[id]` 2 nhãn `--text-muted` trên `--surface-app` = **4,43:1** < 4,5 | `c41904b`: `--text-muted-strong` (**7,06:1**) |
| A-03 | P2 | `OrderActions` trigger unmount khi mở ⇒ `aria-expanded` luôn false, mất focus | `c41904b`: trigger luôn render + `aria-expanded`/`aria-controls`, focus vào panel/trả về trigger |
| A-04 | P2 | `/login` thiếu `<main>` | `c41904b`: bọc `<main>` |

- **`docs/reviews/UI-49-a11y.md`: `VERDICT: PASS`, P1 = 0, P2 = 0, P3 = 4** (A-05 harness Storybook · A-06 tự in 400 ms · A-07 bằng chứng hẹp 7/8 route · A-08 thiếu ca phím `<summary>`). Checker `-Kind review` **DAT**.

### 1.4 `rev` — P1 BR-02 đóng bằng `D-384`, review PASS
- REV vòng 1: **P1-1** — lệnh BR-02 in ra **6 tệp** `packages/ui` ngoài danh sách: `StatCard.tsx`+test (vá A-01), `FilterBar.css`+`EditableGrid.css` (vá cascade giữ ảnh 0 px — xem §1.5), `src/templates/{Dashboard,BaoCao}.test.tsx` (test story Templates).
- `decider` → **`D-384` (TẠM CHỐT, choice a)** — chấp nhận **đúng 6 tệp**, ngoại lệ **chỉ WP-49**, không lập tiền lệ; `ux` amend `docs/ui/09` §1.4 BR-02 + §8 (lệnh kiểm amended → **0 tệp** ngoài danh sách).
- **`docs/reviews/UI-49-review.md`: `VERDICT: PASS`, P1 = 0, P2 = 1, P3 = 7.** P2-1 = BR-17 no-JS lần tải đầu hiện skeleton do `[business]/loading.tsx` (chủ `fe`/`ux`). Checker `-Kind review` **DAT**.

### 1.5 Hồi quy cascade CSS phát hiện & vá (giữ BR-28 0 px)
- WP-49 thêm `Chart.css`/`PrintPreview.css`/`PrintTemplate.css` ⇒ **đổi thứ tự chunk CSS**; `.ui-card--flush{padding:0}` và `.ui-filterbar{padding:12px}` cùng specificity đổi bên thắng ⇒ 3 route **0 px** (`#5 product/inventory`, `#8 inventory/bill`, `#20 report/inventory`) cao thêm 12–25 px, `#9 inventory/bill/new` lệch 1 652 px (EditableGrid vs `.ui-table__td/th`).
- Vá `f36b147` (không mask/không đổi ngưỡng): `.ui-app-shell .ui-filterbar{padding:0}` (0,2,0) + nâng specificity nội bộ `.ui-editable-grid`. Sau vá 0px khớp **chính xác** baseline HEAD; story FilterBar độc lập (không `.ui-app-shell`) giữ 12 px. Đây là **bug fix**, không phải đổi hình.

### 1.6 DoD U3 (ORCH tự chạy lại)
| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact -Kind review` cho `UI-49-review.md` + `UI-49-a11y.md` | 0 | **DAT · verdict=PASS · P1=0** (cả hai) |
| `check-agent-artifact -Kind testplan -Srs docs/ui/09…` | 1 | **chỉ `D-334`** (`SRS khong co BR o §1.`) — negative control đạt; ORCH kiểm tay 30/30 |
| Negative control (`negative-control.ps1`) | 0 | **3/3** đỏ→xanh |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **121/121** (86 → 121) |
| `pnpm --filter @ecommerce/ui test` | 0 | **869/869** (867 → 869) |
| `pnpm --filter @ecommerce/admin-web typecheck` / `lint` | 0 | 0 error · **5 warning có sẵn** |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | 0 | **1 481 = 1 481** · 6 namespace |
| Visual route (sạch ×2) | 0 | **62/62 · 62/62** (59 + 2 no-JS + 1 reduced-motion) |
| Visual story (sạch) | 0 | **378/378** |
| `lkệnh BR-02 amended` (ORCH chạy) | — | **0 tệp** ngoài danh sách; `git diff --exit-code` manifest/lock/schema = **0** |
| **`pwsh -File tools/kiem-tat-ca.ps1` trên worktree sạch `D:/Projects/Tools/eCommerce-n169` tại `509528b`** | **0** | **15/15 bước · 551,0 s** · self-test cổng **63/63** · test-cổng 63/63 · DB **25/25** · integration **171** · mermaid 214/0 · build 0 error · `gen:api` 0 diff · bundle **BO QUA DO** (`D-335`) |
| `kiem-link-tai-lieu.ps1` (cuối phiên) | 0 | PASS — **455** tệp · **1 354** link · **2 870** backtick |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · **0 lỗi** |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

> **Ghi chú đo cổng:** bản nhẹ chạy trên cây chính dừng ở bước 15 với **Y1 đỏ** vì **3 launcher gitignored của người dùng** (`tools/ecommerce-{run-chung,start,stop}.ps1`) dùng API chỉ-Windows — đúng `D-339` (không di chuyển/sửa/xoá). Đo lại trên **worktree sạch ngoài repo** `D:/Projects/Tools/eCommerce-n169` (nhánh tạm `feat/ui-wp49-n169-check` để `Suy-Wp` đọc WP=49) sau `pnpm install --frozen-lockfile` + `npm --prefix tools install` + `dotnet build` + `pnpm gen:api` một lần + `sed -i 's/\r$//' tools/ngan-sach-bundle-baseline.ps1`; xanh xong đã `git worktree remove --force` + `branch -D`. Khớp bài học `ui-chain-clean-worktree-gate`.

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — DoD U3 đạt trên worktree sạch (15/15), 2 review PASS, negative control đủ. Các mục còn lại là **nợ có chủ** (không phải việc dở):

- **`D-334`** — checker `-Kind testplan` không đọc `## §1.` ⇒ exit 1 cho mọi SRS UI. ORCH kiểm tay 30/30. Chủ: người (sửa regex checker) — không tự sửa trong phiên.
- **BR-27 bundle** — Windows bỏ qua đo (`D-335`); chờ CI Linux.
- **P2-1 (rev)** — BR-17 no-JS lần tải đầu hiện skeleton do `apps/admin-web/app/[business]/loading.tsx` bọc mọi route con; nội dung in có trong HTML server nhưng chưa hiển thị khi tắt JS. Chủ `fe` (`ux` nếu phải sửa BR-01/BR-24).
- **A-05…A-08 (P3)** — harness Storybook moderate, tự in 400 ms, thiếu bằng chứng hẹp 7/8 route, thiếu ca phím `<summary>`.
- **Nợ cũ N168** — nhãn enum bản in lấy `lib/stock.ts`/`lib/pos.ts` (Việt cả `en`); `PrintTemplate.Lines` không mang `.nh-table`; `StackedBarChart` summary hardcode `vi-VN`; flaky E2E `06-doi-trang-thai-don`; F-02/F-03 (DB/fixture chưa tất định).

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, không chạm DB (chỉ đọc/seed qua probe). Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-384`** — **TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2)**: chấp nhận **đúng 6 tệp** `packages/ui` ngoài danh sách BR-02 cho **WP-49** (StatCard a11y A-01 · 2 CSS cascade 0 px · 2 test `src/templates/`) + `ux` amend §1.4/§8; **không lập tiền lệ**; xem lại trước release. Đã thêm dòng hàng đợi `docs/agents/hang-doi-xem-lai.md`.
- Không có `D-xx` khác. Không có câu `CHUYEN_NGUOI`.
- `ux` đã amend `docs/ui/09` §1.4 BR-02 + §8 theo `D-384` (lệnh kiểm → **0 tệp**).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan không đọc `## §1.` | người | ORCH kiểm tay 30/30; không sửa checker trong phiên |
| 2 | `D-335` `pnpm build` EPERM Windows | CI | Compile + static gen xong; bundle đo CI Linux fail-closed |
| 3 | BR-17 no-JS skeleton lần tải đầu (P2-1) | `fe`/`ux` | `[business]/loading.tsx` bọc route in; nội dung HTML server có |
| 4 | A-05…A-08 (P3) | `qa`/`ux` | harness Storybook, tự in 400 ms, hep 7/8 route, ca phím `<summary>` |
| 5 | Flaky E2E `06-doi-trang-thai-don` | `fe`/`qa` | toast hiện nhưng badge chưa refresh; 1 lần đỏ/4 lần chạy phiên này |
| 6 | `D-361`/`D-370` DB/fixture chưa tất định | `U42-4`/`U51-4` | Ảnh có thể trôi; QA đã ổn định bằng rebaseline 10 ảnh + 2 rule chuẩn hoá hẹp trong `manhinh.ts` (không che nội dung) |
| 7 | Nhãn enum bản in `en` + `PrintTemplate.Lines` + `StackedBarChart` locale | `qa`/`rev` WP sau | Kế thừa N168 |
| 8 | `D-384` ngoại lệ file-scope chờ người duyệt trước release | người | Ngoại lệ chỉ WP-49; tệp thứ 7 ⇒ đỏ |

**Chờ người** (gom một lần; kế thừa N167/N168):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-384` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Sửa checker `D-334` (regex `## §1.`) | **Sửa sớm để cổng testplan tự động** | ORCH kiểm tay 30/30 | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) | **Giữ dấu chấm** | Không đổi | Dán ở phiên kế |
| 6 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-49 | Dán ở phiên kế nếu muốn đổi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U49-4 → mở U49-5 (đóng gói WP-49).**

- `U49-5` (loai `dong-wp`): F6 `ops` + G6 — `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (không chạy song song build/test khác) · tệp deploy `UI-49` trong `docs/ops/` (tạo ở `U49-5`) có đường lùi · `07` §13 một dòng · xanh ⇒ push **fast-forward** `feat/ui-wp49-chuyen-dot-2` → `tich-hop/ui` (không merge `main`).
- Điều kiện vào: probe `-CheDo Code -WP WP-49` XANH; `docs/ui/09` đã `DOC-OK` (có amend `D-384`).
- Giữ ngưỡng/ca, không nới test; nợ P2/P3 ở §5 có chủ.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp49-chuyen-dot-2` — **8 commit** trong phiên: `7a919d8` (testplan + 35 ca) · `f9dd42e` (13 ảnh story) · `f36b147` (vá cascade + E2E `₫`) · `4769ba1` (10 ảnh route + testplan) · `aacd947` (BR-17/30 + negative control) · `c41904b` (vá a11y P1) · `69f3b19` (a11y review PASS + testplan) · `509528b` (D-384 + rev PASS + testplan). Đỉnh: **`509528b`**.
- **Đã push** `origin/feat/ui-wp49-chuyen-dot-2` (tới `509528b`). **Không** push `tich-hop/ui`, **không** mở PR, **không** merge `main` (FF `tich-hop/ui` là việc của `U49-5`).
- Commit đóng phiên (handover + registry + `07` tiến độ) là **commit kế tiếp sau `509528b`**.

---

**Hàng rào agent** (phiên `N169`): `qa` **4 lượt** · `a11y` **3 lượt** · `ds` **2 lượt** · `fe` **1 lượt** · `decider` **1 lượt** · `ux` **1 lượt** · `rev` **2 lượt**. Nhiều lượt chạm trần turn (`qa` 60, `ds` 70, `a11y` 40, `rev` 30) nhưng đều hoàn tất sau khi nhắc; **0** ghi ngoài vùng (trừ 6 tệp nháp QA đã xoá), **0** sửa `e2e/`/`test/` ngoài phạm vi QA, **0** sửa `schema.d.ts`/`package.json`/lockfile.

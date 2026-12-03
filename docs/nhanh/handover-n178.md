# Handover N178 — WP-51 · `U51-3` (U3 kiểm: theme tối + gỡ `.nh-card` + audit 108 lượt + a11y + rev)

- **Chuỗi:** `ui-1` · **WP:** WP-51 · **Hàng:** `U51-3` (loai `ui`, bước `U3 kiểm`, vai `qa · a11y · rev · fe`) · **Nhánh:** `feat/ui-wp51-quan-tri`
- **Nền:** `origin/tich-hop/ui` (đỉnh WP-50) · **Phiên:** N178 · **Ngày:** 03/12/2026
- **Điều kiện vào:** `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-51` **XANH** (exit 0; `07` ghi WP-51 "Không có tài liệu feature").

**Baseline mở phiên (cây sạch):** `dotnet build` **0 error / 9 warning** (1:06) · `dotnet test` **2691/2691** · link **PASS** (474 tệp · 1 458 link · 3 058 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi**.

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| **A. Bật theme tối app-wide** — `globals.css` thêm `@import "@ecommerce/ui/theme.css"`; `DARK_THEME_ENABLED=true` (`packages/ui/src/lib/theme.ts:17`); `theme.test.ts` cập nhật kỳ vọng (9 ca, tổng UI **893/893**); sửa comment đã sai (`app/layout.tsx`, `app/[business]/layout.tsx`, `lib/theme.ts`, `tokens/theme.css`) | `fe` | Cookie `nh-theme=dark` ⇒ `<html data-theme="dark">`; harness ma trận xác nhận **108/108** lượt đúng theme/locale |
| **B. Gỡ 8 `.nh-card`** — `Card padding="none"` + bù hình học `p-6!/p-3!/shadow-none!/shadow-lg!`; xoá CSS `.nh-card`, đổi selector `@media print` sang `.ui-card`; `.nh-card` trong `app`/`components` = **0** | `fe` | `test/ui50-pos.test.ts` BR-04 giữ 5 `data-pos-*` + `data-testid="pos-cash-session"`; admin **162/162** |
| **C. Phục hồi 0 pixel cho 6 route drift của U51-2** (`D-402 a`) — `inline-block` + `borderRadius:var(--radius)` cho control trong filter/table; `SelectTrigger` #24 `display:block` + width **99/175/116** đo từ ảnh chuẩn | `fe` | #5/#8/#9/#19/#20/#24 về **0 px**; visual **64 passed / 1 failed** (chỉ #8 DB drift, §5) |
| **D. Ma trận audit 27 route × {sáng,tối} × {vi,en}** — spec mới `07-matrix.spec.ts`, harness assert `data-theme`/`html[lang]` | `qa` | **27/27 route · 108/108 lượt · 0 bỏ qua · 0 critical**; light-vi/en: 8 serious · 2 moderate · 4 minor; dark-vi/en: 2 serious · 2 moderate · 4 minor; **en ≡ vi, dark ⊂ light ⇒ 0 P1 mới** |
| **E. E2E 8 luồng** — `03-nhap-kho` đổi `selectOption` → Radix combobox (click + option + Enter) | `qa` | **8/8 passed** (58,0 s); ⑥ flaky có sẵn ở lần chạy 1, lần 2 xanh |
| **F. A11y** `docs/reviews/UI-51-a11y.md` | `a11y` | `VERDICT: PASS · P1=0` (P2=4 nợ token/DataTable có sẵn; P3=4) |
| **G. Review** `docs/reviews/UI-51-review.md` | `rev` | `VERDICT: PASS · P1=0` (P3=6) |
| **H. Testplan** `docs/tests/UI-51-testplan.md` | `qa` | 8/8 BR viết tay; **NC-UI51-1** (`data-theme` harness) và **NC-UI51-2** (`DARK_THEME_ENABLED`) đỏ→xanh, exit 1 → 0 |

**Cổng máy (ORCH tự chạy):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` | 0 | 0 error / 1 warning có sẵn (`e2e/tests/08-xuat-csv.spec.ts:3`) |
| `pnpm --filter @ecommerce/admin-web typecheck` | 0 | 0 lỗi |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **162/162** (10 tệp) |
| `pnpm --filter @ecommerce/ui test` | 0 | **893/893** (100 tệp) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **1 661 = 1 661** |
| `pnpm gen:api` + `git diff --exit-code …schema.d.ts` | 0 | **82/82 path, 0 drift** |
| `pnpm --filter @ecommerce/admin-web e2e` | 0 | **8/8** luồng |
| `playwright test -c e2e/visual/playwright.visual.config.ts` (không `--update`) | 1 | **64 passed / 1 failed** — #8 DB drift (3142 px); `git status --porcelain …/__screenshots__/` **rỗng** |
| `playwright … 07-matrix.spec.ts` | 0 | **27/27 test · 108/108 lượt · 0 critical** |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** `D:/Projects/Tools/eCommerce-n178`, log `gate-n178.log`) | 0 | **15/15 bước** · test-cổng **63/63** · DB **25/25** · schema 0 drift · storybook OK · contrast tối **28/28**, sáng **14/14** (3 WARN E3/E4/E5 nợ thiết kế) |

**Commit:** `87cf117` (fe/qa + D-402) · `14ef20d` (ma trận) · `a5d262e` (E2E + a11y) · `59c5323` (testplan + review).

**Tệp đổi:** 25 tệp ở `87cf117` (app/components/packages/ui + test/e2e + docs DEC) · 1 spec ma trận · 1 E2E + 1 a11y · 2 docs (testplan/review). **0 `.cs`, 0 migration, 0 `schema.d.ts`, 0 `pnpm-lock.yaml`, 0 gói, 0 ảnh chuẩn.**

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U51-3` đạt DoD bước U3**, trừ 1 điểm dữ liệu môi trường:

- **`#8 inventory/bill` visual đỏ 3 142 px do DB drift** — ảnh chuẩn ghi tab đếm `Tất cả 425 · Nháp 0 · Đã ghi sổ 425`; DB dev hiện `801 · 1 · 800` (tích luỹ qua các phiên). `git status …/__screenshots__/` **rỗng**, không rebaseline. Cùng lớp `D-364`/`D-396`; chờ DB tất định (`U51-4`/`U42-4`). Đây **không** phải hồi quy mã: bố cục/mask trùng khớp, khác biệt chỉ ở số đếm.
- **`UserMenu` vẫn `themeEnabled={false}`** (`ShellChrome.tsx:156-157`): theme tối chỉ vào được bằng cookie; công tắc trong menu còn tắt (P3, `D-346` dời sang menu). Bake vào `U51-n`/`WP-47` nếu muốn người dùng bật tay.
- **`ThemeDensityControls.tsx`** vẫn là dead code có chủ đích (`D-346`), P3 ở review.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB; `DbMigrator` không có gì để áp. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-402`** (TẠM CHỐT DEC, M2) — 6 ảnh visual đỏ do drift U51-2 (`d6fc7a9`): chọn **(a)** `fe` bù hình học về **0 px** tại call site (không rebaseline, không sửa `packages/ui`, không đổi ngưỡng); (b) chỉ sau ≤ 2 vòng và cần người duyệt thị giác. Đã áp xong; 5/6 route 0 px, route #8 còn lại do DB drift (dữ liệu, không phải mã). `reviewBefore = release`.
- Phiên **áp** `D-397` (gỡ `.nh-card`), `D-398` (không nâng jsx-a11y/react-hooks), `D-400` (native select trong GET form), `D-401` (0 pixel).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `#8` visual đỏ do DB drift (425→801) | `qa`/`U51-4` | **Không rebaseline**; chờ DB tất định (`D-364`/`D-396`) |
| 2 | `color-contrast` serious (sáng) ở 05/08/09/10/21/24 + `scrollable-region-focusable` 05/10 | `ds`/`ux` | P2 **nợ token/DataTable có sẵn** (UI-41 F-03/F-04, UI-47 A-02/A-03, UI-48 A-02); dark tốt hơn (2 serious) |
| 3 | `UserMenu` theme tắt dù cờ bật | `fe`/`U51-n` | P3 hạn chế UI; theme vẫn vào bằng cookie |
| 4 | `p-*!/shadow-none!` phụ thuộc Tailwind important đè CSS unlayered | `ds` | P3 review; nếu `Card.css` được bọc `@layer` thì gỡ bù |
| 5 | `07-matrix.spec.ts` skip khi thiếu fixture | `qa` | P3 review (không assert 108 lượt trong spec) |
| 6 | `pnpm build` EPERM `.next/standalone` Windows | người/CI | `D-335`; compile + static 4/4 xanh |
| 7 | `Y1` + self-test CRLF trên checkout chính | `ops`/người | `D-339` + autocrlf; gate đúng = worktree sạch (**63/63**) |
| 8 | Checker testplan không đọc SRS §18 (không có mã BR ở §1) | `ops`/`D-334` | Đã ghi thật trong testplan; không giả exit 0 |

**Chờ người** (gom một lần; kế thừa N167–N177 + mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-402` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③, `D-115` ⑤) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | DB dev tất định cho ảnh `#8`/`#18`/`#27` | **`U51-4`/`U42-4`** | `D-396` test-only; không rebaseline | Dán ở phiên kế |
| 4 | Bật công tắc theme trong `UserMenu`? | **Bật ở `U51-n` sau khi người xem** | Theme đã chạy bằng cookie | Dán ở phiên kế |
| 5 | `D-399`: sửa `04` §1 theo inbox | **Áp nguyên bản 12 dòng** | Bản đề xuất đã có | `U51-n` |
| 6 | Xác nhận `D-397`…`D-402` (TẠM CHỐT M2) | **Duyệt theo khuyến nghị** | Đủ lý do + đường lùi + cổng đỏ | Trước release |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U51-3` → WP-51 còn `U51-4` (ops + G6 `-DayDu` + FF `tich-hop/ui`) và `U51-n` (người).**

- `U51-4` (loai `dong-wp`, vai `ops`+ORCH): `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (gồm visual + E2E — chuẩn bị DB tất định để #8 xanh), `docs/ops/UI-51-ci-patch` (đuôi .md; đề xuất job lint/storybook/visual/axe/bundle — **không** sửa `ci.yml`), `docs/ops/UI-51-deploy` (đuôi .md) có đường lùi, `07` §13 một dòng; xanh ⇒ push FF `feat/ui-wp51-quan-tri` → `tich-hop/ui`.
- Kế thừa nợ §5; `U51-n` = người áp CI + sửa `04` §1 + ký biên bản + merge `main`.
- Trước `U51-4`: nếu muốn visual xanh, cần DB tất định (xem nợ #1/#3) hoặc chấp nhận #8 đỏ có ghi chú.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp51-quan-tri` — 4 commit phiên (`87cf117` · `14ef20d` · `a5d262e` · `59c5323`) trên đỉnh WP-50 của `origin/tich-hop/ui`. **0 `.cs`, 0 migration, 0 lockfile, 0 `schema.d.ts`, 0 gói, 0 ảnh chuẩn.**
- **Push:** `feat/ui-wp51-quan-tri` lên `origin` (không force). **Chưa** đưa lên `tich-hop/ui` (FF chỉ ở `U51-4` khi G6 xanh). **Không** merge `main`, **không** mở PR.

---

**Hàng rào agent** (phiên `N178`):

| Vai | Lượt | LanChan | Cảnh báo | Ghi chú |
|---|---|---|---|---|
| `fe` | 3 lần gọi | 0 | 2 lần thiếu khối JSON cuối (hook cảnh báo, không chặn) | Mọi tệp trong `apps/admin-web/**` + `packages/ui/**` (đúng scope) |
| `qa` | 5 lần gọi | 0 | 2 lần thiếu khối JSON cuối | `e2e/**`, `test/**`, `docs/tests/**` |
| `decider` | 1 | 0 | 0 | `docs/nhanh/decisions.md` + hàng đợi |
| `a11y` | 1 (chạm trần 40 lượt, resume 1) | 0 | 0 | `docs/reviews/UI-51-a11y.md` |
| `rev` | 1 | 0 | 1 cảnh báo "ghi ngoài vùng" do chạy song song với `qa` (tệp `docs/tests/UI-51-testplan.md` của qa) | `docs/reviews/UI-51-review.md` |
| ORCH | baseline 6 + cổng + worktree sạch | 0 | 0 | Gate đúng = worktree `D:/Projects/Tools/eCommerce-n178` (đã xoá sau khi đo) |

**0 lần chặn dừng vai thực; 0 ghi lọt vùng thực.** Build/test .NET chạy tuần tự (N69); FE test/lint chạy song song.

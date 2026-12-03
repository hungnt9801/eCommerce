# Handover N179 — WP-51 · `U51-4` (F6 OPS + G6 `-DayDu` + FF `tich-hop/ui` + `D-403`)

- **Chuỗi:** `ui-1` · **WP:** WP-51 · **Hàng:** `U51-4` (loai `dong-wp`, bước `F6-G6`, vai `ops` + ORCH) · **Nhánh:** `feat/ui-wp51-quan-tri`
- **Nền:** `origin/tich-hop/ui` (đỉnh WP-50) = `2bc865b` · **Phiên:** N179 · **Ngày:** 03/12/2026
- **Điều kiện vào:** `PH next` = `U51-4`, `PH check` OK; hạ tầng `ecommerce-postgres`/`ecommerce-redis` healthy.

**Baseline mở phiên (cây sạch):** `dotnet build` **0 error / 9 warning** (1:40) · `dotnet test` **2691/2691** · link **PASS** (3 088 backtick) · hooks **49/49** · mermaid **214 khối / 0 lỗi**.

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| **A. `D-403` — ảnh `#8 inventory/bill` xanh (test-only)** — mask `main .ui-count-badge` + `style` bề rộng `main .ui-page-tabs__count{width:2.5rem}` cho **riêng ca `#8`**; sinh lại **đúng 1 PNG** | `qa` | Locator khớp **đúng 4** badge `PageTabs` (không có badge khác) · computed + `getBoundingClientRect().width` = **40 px** cho count **1/2/3/4** chữ số · harness sạch **92/92** lượt 1 (6,9 m) → E2E ②+③ **2/2** (30,1 s; PN ghi sổ `Posted 824→825`) → harness **92/92** lượt 2 (6,7 m; `Posted 825→835`), **#8 xanh cả 2 lượt** · NC-UI51-4: bỏ mask/style ⇒ **đỏ 3 634 px (ratio 0,01)**, khôi phục ⇒ xanh · `git status __screenshots__` **đúng 1** tệp `M 08-inventory-bill.png` (235 ảnh khác 0 đổi) · testplan `UI-51` cập nhật BR-51-02/05 + §3.2b + §4/§5 |
| **B. Bản vá CI (đề xuất, KHÔNG sửa `ci.yml`)** — `docs/ops/UI-51-ci-patch.md` **226 dòng** | `ops` | Hiện trạng 3 job (`cong-15-buoc`/`openapi-drift`/`e2e-playwright`); job `ui-cong` đề xuất (lint · storybook · so ảnh · **khẳng định `axe-summary.json` critical=0** · bundle · artifact, ước 25–35 phút); **đính chính `01` §18.5**: config **không có project `axe`**, `03-axe.spec.ts` chỉ là bản đồ nợ (phần P1 phải thêm bước khẳng định); known-red nêu đủ `D-335`/`D-339`/`D-334`/`D-403` + ảnh Windows chưa từng chạy CI Linux; đường lùi revert commit `ci.yml` |
| **C. Tài liệu triển khai** — `docs/ops/UI-51-deploy.md` **178 dòng** (7 mục) | `ops` | 12 commit + 2 tệp mới; **53 tệp · +2 446 / −358**; bảng nhóm 35 `apps/admin-web` + 3 `packages/ui` + 14 `docs` + 1 `agents/state`; **0 `.cs`/`.csproj`/migration/schema/DB/`schema.d.ts`/lockfile/`package.json`/`Directory.Packages.props`/`eCommerce.slnx`/`.github`/`tools`/gói mới/env mới**; đường lùi (a) revert 12 commit, (b) revert `U51-4`, (c) 0 dữ liệu, (d) `D-403` 1 spec + 1 PNG; §5 điền số G6 N179; §6/§7 đủ nợ |
| **D. `07` §13** một dòng `U51-4` | ORCH | Dòng cuối bảng §13; trỏ 2 tệp `docs/ops` + `D-403` + số G6 |
| **E. G6 `-DayDu`** | ORCH | **exit 0 · 26/26 bước · 1 202 s** (chi tiết dưới) |

**Cổng máy (ORCH tự chạy):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` (baseline) | 0 | **0 error / 9 warning** (1:40); gate build 60,9 s · 134 tệp mốc đổi |
| `dotnet test test/eCommerce.Tests --no-build` (baseline) | 0 | **2691/2691** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (baseline) | 0 | PASS — 0 tham chiếu chết · **3 088 backtick** |
| `npm --prefix tools run check:mermaid` | 0 | **214 khối · 0 lỗi** |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** (fail 0) |
| `pnpm exec playwright test -c e2e/visual/playwright.visual.config.ts -g "#4|#6|#8"` (chẩn đoán) | 1 | **#4 PASS · #6 PASS · #8 FAIL 1 525 px** (đúng chữ số 4 badge; cơ sở `D-403`) |
| **G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu`** (worktree sạch `D:/Projects/Tools/eCommerce-n179` @ `7631962`, log `artifacts/agents/tu-dong/g6-n179/gate.log`) | **0** | **26/26 · 1 202 s** — build **0 error** (60,9 s) · unit **2691** · integration **171** · mermaid **214/0** · FE typecheck **0** · admin test **162** · lint **0 error / 1 warning** có sẵn · contrast tối **28/28** (4 WARN sáng có sẵn: E2 4,43 · E3 3,68 · E4 3,68 · E5 3,76) · storybook **0** · i18n **1 661 = 1 661** · bundle **BỎ QUA** (Windows `D-335`) · gen:api **0 drift** · DB **25/25** · test-cổng **63/63** · E2E có phiên + 5 probe + outbox/oversell/giữ chỗ ĐẠT · Playwright **8/8** (54,7 s) · visual **92 passed** (6,8 m; 0 failed) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (đóng phiên) | 0 | PASS — **481 tệp · 1 492 link · 3 134 backtick** · 0 tham chiếu chết |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |

**Lượt 1 G6 (log `gate-run1.log`):** đỏ bước 15 vì `tools/ngan-sach-bundle-baseline.ps1` checkout ra **CRLF** trên worktree (ca tự kiểm `B2` tiêm khối LF) — **môi trường**, không phải mã; `sed -i 's/\r$//'` trong worktree (**không commit**) rồi chạy lại, xanh toàn bộ. Không tắt/nới bước nào.

**Tệp đổi:** `7631962` (qa: `01-tinh.spec.ts` + 1 PNG + testplan; decider: `D-403` + hàng đợi) · commit tài liệu `U51-4` (2 `docs/ops/UI-51-*.md` + `07` §13 + handover này + registry). **0 `.cs`, 0 migration, 0 `schema.d.ts`, 0 `pnpm-lock.yaml`, 0 gói, 0 ảnh ngoài `D-403`.**

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U51-4` đạt DoD (G6 exit 0) và WP-51 đóng phần máy.** Còn lại **chỉ việc của người** (`U51-n`):

- Áp bản vá CI (`docs/ops/UI-51-ci-patch.md`) — **người**, sau khi xem; không đổi branch protection.
- Sửa `docs/nhanh/04-web-admin-nextjs.md` §1 theo `D-399` + `docs/inbox/UI-51-de-xuat-04.md` (người xác nhận).
- Bật công tắc theme trong `UserMenu` (`D-346`) nếu muốn người dùng tự chuyển theme (hiện chỉ vào được bằng cookie).
- Ký/duyệt lô `D-365`…`D-403` (TẠM CHỐT M2) + mở PR nháp `tich-hop/ui → main` và tự merge (`D-115` ⑤).
- Tái sinh ảnh chuẩn trên **CI Linux** ở lần chạy đầu (ảnh đang sinh trên Windows).

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB; `DbMigrator` không có gì để áp. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-403`** (TẠM CHỐT DEC, M2) — ca so ảnh `#8 inventory/bill` đỏ 1 525 px vì badge `PageTabs`/`CountBadge` (`.ui-count-badge`, markup MỚI) không khớp `maskChung` (markup CŨ `(n)`/`.tabular`) nên chữ số 4 badge lộ. Chốt **test-only, phạm vi hẹp**: mask `main .ui-count-badge` + `style` `width:2.5rem` cho **riêng ca `#8`** + sinh lại **đúng 1 PNG**; **không** đổi ngưỡng `0,001`, **không** bỏ ca, **không** mask hàng tab; `reviewBefore = release + khi DB tất định`; gỡ khi có seed tất định (`U42-4`/`U51-n`) hoặc `PageTabs` cố định bề rộng.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-403` mask badge `#8` | `U42-4`/`U51-n` | Gỡ khi DB tất định hoặc `PageTabs` cố định bề rộng; **không** đổi ngưỡng; xem lại trước release |
| 2 | `D-334` checker testplan không đọc BR kiểu `- **BR-01 (…).**` | người/`ops` | `check-agent-artifact -Kind testplan` đỏ dù phủ 8/8; ORCH kiểm tay; không giả exit 0 |
| 3 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | Compile + static xong; bundle bỏ qua cục bộ, CI Linux fail-closed |
| 4 | `Y1`/`D-339` launcher gitignored trên cây chính | `ops`/người | Gate đúng = worktree sạch (đã dùng `D:/Projects/Tools/eCommerce-n179`); worktree checkout CRLF cần LF-hoá 1 tệp không commit |
| 5 | `D-346` công tắc theme trong `UserMenu` tắt | `fe`/`U51-n` | Theme vào được bằng cookie `nh-theme=dark`; bật tay là việc người xem |
| 6 | a11y P2 nợ token/DataTable (P1=0) | `ds`/`ux` | `color-contrast` sáng 05/08/09/10/21/24, `scrollable-region-focusable` 05/10 (UI-41/47/48) |
| 7 | rev P3 × 6 (N178) | `fe`/`qa` | Xem `docs/reviews/UI-51-review.md`; không chặn PASS |
| 8 | Ảnh chuẩn sinh trên Windows | người/CI | Tái sinh CI Linux trước khi bật required check visual |
| 9 | `D-365`…`D-403` chờ người duyệt lô | người | Đã ở `docs/agents/hang-doi-xem-lai.md`; duyệt theo khuyến nghị trước release |
| 10 | PR xếp chồng mở cuối chuỗi (`D-216`) | người | `tich-hop/ui` đã chứa WP-51; PR nháp → `main` do người mở |

**Chờ người** (gom một lần; kế thừa N167–N178 + mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-403` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③, `D-115` ⑤) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Áp bản vá CI + bật required check? | **Áp sau khi xem; không đổi branch protection** | Bản đề xuất đã có | `U51-n` |
| 4 | Sửa `04` §1 theo `D-399`? | **Áp nguyên bản 12 dòng** | Bản đề xuất `docs/inbox/UI-51-de-xuat-04.md` | `U51-n` |
| 5 | Bật công tắc theme trong `UserMenu`? | **Bật sau khi người xem** | Theme chạy bằng cookie | `U51-n` |
| 6 | Tái sinh ảnh chuẩn trên CI Linux? | **Làm ở lần chạy CI đầu** | Ảnh hiện sinh trên Windows | Người/CI |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-51 (`U51-4` đạt DoD) → chỉ còn `U51-n` (người). Chuỗi `ui-1` hết hàng máy.**

- Không còn hàng agent: `PH next` sẽ trỏ `U51-n` (loai `nguoi`). Người làm 6 mục ở §2/§5 (áp CI, sửa `04` §1, bật theme, ký biên bản, ký `D-403`, PR → `main`).
- Muốn mở chuỗi mới ⇒ người lập kế hoạch ghi §WP mới vào `07` trước (`08` §5.1 luật 5).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp51-quan-tri` — **12 commit** của WP-51 (`2bc865b..7631962`) + commit tài liệu `U51-4` (phiên này). **0 `.cs`, 0 migration, 0 lockfile, 0 `schema.d.ts`, 0 gói, 0 ảnh ngoài `08-inventory-bill.png` (`D-403`).**
- **Push:** `feat/ui-wp51-quan-tri` lên `origin` (không force). **FF `tich-hop/ui`** ngay sau commit tài liệu khi G6 xanh (`git push origin feat/ui-wp51-quan-tri:tich-hop/ui`, chỉ fast-forward; bị từ chối ⇒ không force/merge, `PH dodang`).
- **Không** merge `main`, **không** mở PR.

---

**Hàng rào agent** (phiên `N179`):

| Vai | Lượt | LanChan | Cảnh báo | Ghi chú |
|---|---|---|---|---|
| `decider` | 1 | 0 | 0 | `D-403` + hàng đợi; checker `-Kind decision` **DAT** |
| `qa` | 1 | 0 | 1 thiếu khối JSON cuối (hook cảnh báo, không chặn) | `e2e/visual/**`, `docs/tests/**` đúng scope; NC-UI51-4 đỏ→xanh |
| `ops` | 2 (1 + SendMessage) | 0 | 0 | `docs/ops/**` đúng scope; tạo 2 tệp + điền G6 |
| ORCH | baseline 6 + G6 + FF | 0 | 0 | Gate đúng = worktree `D:/Projects/Tools/eCommerce-n179` (giữ lại để tái lập; remove sau) |

**0 lần chặn dừng vai thực; 0 ghi lọt vùng thực.** Build/test .NET chạy tuần tự (N69).

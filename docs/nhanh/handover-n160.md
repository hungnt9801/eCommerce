# Handover phiên N160 — `U47-5` (WP-47, chuỗi `ui-1`): F6 OPS + G6 **XANH** — `UI-47-deploy.md` + `D-370`; G6 **26/26 · 1.451,7 s**; FF `tich-hop/ui`

- **Hàng:** `U47-5` (loai `dong-wp`, bước **F6 OPS + G6**, vai `ops` · `decider` · `qa` · `ux` → `ORCH`) · **Nhánh:** `feat/ui-wp47-thi-diem` · **Phiên:** `N160`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U47-5` · `.claude/skills/chay-phien-code/SKILL.md` §3 `dong-wp` · `docs/ui/07-shell-thi-diem.md` (22 BR) · `docs/ops/UI-46-deploy.md` (mẫu) · **`D-370`** · `D-327`/`D-361`/`D-365`–`D-369` · nợ `D-334`/`D-335`/`D-339`.
- **Tiền đề:** `U47-4` (`N159`) đóng U3 (testplan 22/22 BR · E2E 8/8 · visual 59/59 · a11y/rev **PASS P1=0**). Phiên này **không** làm lại mã/ca của U47-1…U47-4; chỉ F6/G6, một vá **test-only** theo `D-370` và đóng WP-47.

## 1. Đã xong

### 1.1 Baseline mở phiên (N160, trước khi làm)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · `feat/ui-wp47-thi-diem` @ `043a48d` (= `origin`) |
| `docker compose ps` | — | `ecommerce-postgres` (5433) + `ecommerce-redis` (6380) **Up 2 days (healthy)** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-47` | 0 | **XANH** — WP không có mã tài liệu feature |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 431 tệp `.md` · 1275 link · 2683 backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

### 1.2 `ops` — F6: `docs/ops/UI-47-deploy.md` (mới, 7 mục)
- Phạm vi: **116 tệp / +10 730 / −1 877** so đỉnh `origin/tich-hop/ui` trước WP-47 (`d944f22`); **25 commit** (`d944f22..e1dd4d3`).
  Nhóm: `apps/admin-web` 65 (32 `e2e/visual` = **27 PNG** + spec; 14 `app/[business]`; 7 `components/inventory`; 4 `components/shell`; …) ·
  `packages/ui` 32 (28 `src/patterns` shell, 3 `src/primitives`) · `docs` 18 · `agents/state` 1.
- **0 `.cs` · 0 migration · 0 schema DB · 0 chạm DB · 0 diff `pnpm-lock.yaml`/`package.json`/`tools/**`/`.github/**` · 0 biến môi trường mới · 0 gói mới**;
  `DbMigrator` không có gì để áp; **không** cần `pg_dump`.
- §3 thứ tự triển khai (FF → `pnpm install` **không bắt buộc** vì 0 lockfile diff → `pnpm build` (Windows EPERM `D-335`, CI Linux xanh) →
  Storybook → cổng nhẹ → `-DayDu` trên **worktree sạch đúng SHA** (`D-339`); cấm `dotnet ef database update`/tắt bước/nới ngưỡng).
- §4 đường lùi: (a) toàn WP-47 (revert 25 commit `d944f22..e1dd4d3` hoặc `git checkout d944f22 -- …`) · (b) chỉ commit `U47-5` · (c) dữ liệu
  không cần · (d) lớp visual test-only (**27 PNG**, gồm `20-report-inventory.png` sinh lại theo `D-370`). Sau FF **không** `reset --hard`/`push --force`;
  `decisions.md` append-only. §5 cổng ghi **G6 26/26 · 1.451,7 s** (log `artifacts/n160/n160-g6-run5.log`) + hàng `D-370` trung thực.
- Không đổi ngân sách bundle (`D-361`): 5 route `DangKy` 260,9–265,1 KiB vẫn của `WP-47`; `BR-29` vẫn 🟡.

### 1.3 G6 `-DayDu` — các lượt và **sửa môi trường** (không sửa mã/ca để xanh)
| Lượt | Kết quả | Nguyên nhân / xử lý |
|---|---|---|
| 1 (`23:16`) | **exit 2** bước 2 | Worktree sạch **chưa có `bin/`** ⇒ `kiem-moc-build.ps1 -GhiNho` exit 2 (`MOI TRUONG`) ⇒ build nóng `dotnet build eCommerce.slnx` (0 error/9 warning) rồi chạy lại |
| 2 (`23:22`) | đỏ bước 5 | `tools/node_modules` thiếu trong worktree (`jsdom` không tìm thấy) ⇒ `npm ci` trong `tools/` (**153 gói, 48 s**) |
| 3 (`23:30`) | đỏ bước 15 | `test-cong` **62/63** — `B2` không khớp mỏ neo do `tools/ngan-sach-bundle-baseline.ps1` bị checkout **CRLF** trong worktree ⇒ **LF-hoá riêng tệp trong worktree** (nội dung y hệt, hash khớp checkout chính; **không commit**; đúng tiền lệ `D-339`) ⇒ `test-cong` **63/63** |
| 4 (`23:47`) | đỏ bước 26 | Visual **58 passed / 1 failed**: **`#20 report/inventory`** 2144 px (ratio 0,01) — **chỉ 4 giá trị `StatCard`** `1.866/1.866/196·200/0 → 1.939/1.939/215·219` (E2E + fixture visual tạo thêm kho/SKU mỗi lượt; 0 đổi mã) ⇒ **`D-370`** |
| 5 (`00:42`) | **exit 0 · 26/26** | Sau `D-370` (mask `#20` + sinh lại 1 PNG) |

- Trước lượt E2E cần `.next`: `pnpm build` trong worktree (compile + static **xong**, dừng `EPERM .next/standalone` = `D-335`; `BUILD_ID` **có**) — cổng **không** tự build FE.

### 1.4 `decider` — `D-370` (TẠM CHỐT, uỷ quyền `D-327` ⑥ / M2)
- Ảnh `#20` phụ thuộc dữ liệu DB dev ⇒ chọn **mask hẹp theo ca**: thêm **một** `page.locator("main .ui-stat-card__value")` vào `mask` ca `#20`
  (`01-tinh.spec.ts:175`) + `qa` sinh lại **đúng** `20-report-inventory.png`; **không** re-baseline ảnh trần, **không** mask `StatCard` toàn cục,
  **không** đổi ngưỡng `0,001`/`fullPage`/danh sách ca, **không** đổi sản phẩm, **không** reset DB.
- `qa`: rebaseline 1 ảnh (`git status __screenshots__` = **đúng 1**); harness sạch **lượt 1 = 58/59** — **`#20` PASS**, 1 đỏ là **`#7 order/manage/[id]` flake có sẵn**
  (1338 px > 1296 do bề rộng mask `main h1` 441→418 + số đơn ngẫu nhiên mỗi lượt; chạy riêng `#7` **1 passed**, không phải hồi quy U47-5); **E2E 8/8** xen giữa;
  **lượt 2 = 59/59** (DB đã đổi) ⇒ mask ổn định khi dữ liệu đổi. `qa` ghi testplan §4/§6/§7/§8, gồm cảnh báo **trung thực**: cặp ảnh đỏ có **1749/2144 px**
  ngoài 4 bbox giá trị (hàng lọc + header bảng dịch ~2–3 px do mask không khoá bề rộng) — mask chỉ che phần chữ số; residual chưa vượt ngưỡng sau rebaseline.
- `ux`: 1 dòng vào `docs/ui/07-shell-thi-diem.md` §1.4 **BR-12 (R-6 iv)** — hunk thứ 4 (mask `#20`) + `__screenshots__` đúng `20-report-inventory.png`.

### 1.5 G6 cuối — `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` (worktree sạch `D:/Projects/Tools/eCommerce-n160` @ `e1dd4d3`)
**`exit 0 · 26/26 bước · 1.451,7 s`**, stderr **rỗng**, log `artifacts/n160/n160-g6-run5.log`:
build 144,7 s (0 error/9 warning) · unit **2691/2691** (30,2 s) · integration **171/171** (41,9 s) · mermaid **214/0** · cổng tài liệu XANH ·
FE typecheck 0 + Vitest **63/63** · lint **0e/12w** · contrast **14/14 + 28/28** · Storybook OK · i18n **509=509** · bundle **BỎ QUA** (Windows, `D-335`) ·
`gen:api` **0 drift** · DB **25/25** · test-cổng **63/63** (261,4 s) · E2E HTML + **8/8 Playwright** (79,4 s) · **so ảnh 59/59** (239,5 s);
perf DataTable bỏ qua Windows đúng `D-360` ②.

### 1.6 Cổng tài liệu & đóng phiên
| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md -Id D-370` (decider chạy) | 0 | **DAT** |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (sau mọi sửa docs) | 0 | PASS — **433** tệp · **1284** link · **2704** backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214** khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 check` | 0 | `OK: bang khop registry` |

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U47-5` đạt DoD F6+G6, WP-47 đóng.** Việc còn lại **không** thuộc phiên: `U47-n` (hàng 👤 **người xem thẩm mỹ**, ~20 phút:
Storybook + 6 màn kho sáng/tối/compact, vi/en, đối chiếu Nhanh; ghi `docs/bien-ban-duyet-ui-1-thi-diem-<ngày>.md`). Sau `U47-n` mới mở `U48-1`.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, 0 đổi schema DB, không chạm DB dữ liệu. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-370`** (TẠM CHỐT DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2; `reviewBefore = release`): bước so ảnh `-DayDu` đỏ duy nhất `#20 report/inventory`
  do 4 giá trị `StatCard` phụ thuộc DB dev ⇒ **mask riêng ca `#20`** `main .ui-stat-card__value` + sinh lại **đúng 1** PNG; `ux` ghi BR-12 (R-6 iv);
  không đổi ngưỡng/ca/sản phẩm/DB; nợ F-03 → `U42-4`/`U51-4`. Đã ghi `docs/agents/hang-doi-xem-lai.md`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `#7 order/manage/[id]` flake visual (1338 px > 1296) | `qa`/`rev` | Số đơn ngẫu nhiên mỗi lượt + bề rộng mask `main h1`/breadcrumb; chạy riêng pass; **không** nới ngưỡng/mask không có `D-xx`; cùng lớp F-03 |
| 2 | `#20` + F-03: ảnh phụ thuộc dữ liệu DB dev | `qa`; fix bền `U42-4`/`U51-4` | Mask `main .ui-stat-card__value` đã che 4 giá trị; residual hàng lọc/header ~2–3 px chưa vượt ngưỡng sau rebaseline; DB tất định ⇒ gỡ mask + rebaseline |
| 3 | P2 a11y có sẵn: color-contrast 24 viol/946 node, scrollable-region-focusable 2, `label` 110 node (ngoài 6 màn), `BusinessSwitcher --multi` `aria-hidden-focus` | `ds`/`ux`/`fe`/`rev` | Nợ UI-41/UI-44; **không** hạ chuẩn; đổi token phải có `D-xx` + đo ảnh |
| 4 | Drawer <1024 (Q4) chưa dựng | `ux`/`decider` | 768 px không tràn; chốt trước `WP-48` |
| 5 | `D-334` checker testplan không đọc `## §1.` | người | Testplan UI-47 **22/22 BR** kiểm tay |
| 6 | `D-335` `pnpm build` EPERM `.next/standalone` trên Windows | người/CI | CI Linux xanh; **không** tắt `standalone` |
| 7 | `D-339` `kiem-tat-ca` checkout chính đỏ `Y1`/`B2` do CRLF + launcher gitignored | chủ môi trường | Đo trên worktree sạch + LF-hoá `tools/ngan-sach-bundle-baseline.ps1` **trong worktree** (không commit) |
| 8 | `BR-29` 5 route 260,9–265,1 KiB (`D-361`) · `BR-08` p95 Windows | `qa`/`ops` | `D-361` giữ 204 800 B; **WP-47 không gỡ** vì không đổi route; đo Linux ở CI |
| 9 | `OAUTH_CLIENT_SECRET` fallback hard-code `apps/admin-web/lib/config.ts` (server-only) | `ops` | Có sẵn ngoài diff WP-47 |
| 10 | Diff WP-47 **116 tệp / +10 730 / −1 877** > K-04 | ORCH | Đúng hàng WP-47 chuỗi `ui-1`; PR xếp chồng mở cuối chuỗi |

**Chờ người** (gom một lần; kế thừa N150–N159):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **`U47-n` — xem thẩm mỹ WP-47** (Storybook + 6 màn kho sáng/tối/compact, vi/en, đối chiếu Nhanh) | **Duyệt** (a11y/rev PASS P1=0) | WP-47 đã đóng F6/G6, FF `tich-hop/ui` | Ghi `docs/bien-ban-duyet-ui-1-thi-diem-<ngày>.md` (`Hình thức: DUYỆT` hoặc danh sách cần sửa) |
| 2 | Duyệt `D-365`…`D-370` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 3 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 4 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) hay đổi? | **Giữ dấu chấm** (0 pixel) | Không đổi | Dán ở phiên kế |
| 6 | Drawer <1024 (Q4) dựng trước `WP-48`? | **Để `U48-n`/`WP-48` quyết** (768 hiện không tràn) | Ghi nợ #4 | Dán ở phiên kế |
| 7 | `#7`/`#20` flake visual — xử lý bằng DB tất định (`U42-4`/`U51-4`) trước release? | **Để `U51-4`** (mask `#20` đã che phần chính) | Ghi nợ #1–#2 | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U47-5` (WP-47) → chờ `U47-n` (người xem thẩm mỹ) trước khi mở `U48-1`.**

- `U47-n` là hàng **👤 người**: mở Storybook (`pnpm --filter @ecommerce/ui storybook`) + 6 màn kho (`/{business}/inventory/bill`, `bill/new`, `bill/[id]`,
  `product/inventory`, `report/inventory`, `bill/print`) ở **sáng/tối/compact**, vi/en; đối chiếu Nhanh; ghi biên bản `docs/bien-ban-duyet-ui-1-thi-diem-<ngày>.md`.
  Có danh sách cần sửa ⇒ ORCH thêm hàng vá **trước** `WP-48`.
- Bộ chạy tự động sẽ **dừng** ở `U47-n` (exit 3) — không tự đánh dấu xong.
- Phiên sau khi `U47-n` xong: mở `U48-1` (WP-48 U1 đặc tả UI chuyển đợt 1: Thông báo, Khuyến mại, Khách hàng, Nhân viên).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp47-thi-diem` @ **`c7c9ca6`** — commit phiên: `fdae2e2` (`docs(ops)`: `UI-47-deploy.md`) · `e1dd4d3` (`test(ui)`: `D-370` mask `#20` + 1 PNG + testplan + `07` BR-12) ·
  `c7c9ca6` (`docs(nhanh)`: đóng phiên — tệp này + `07` §13 + deploy doc §5 + registry).
- **Đã push** `origin/feat/ui-wp47-thi-diem`: `043a48d..c7c9ca6` (exit 0).
- **Đã FF `tich-hop/ui`**: `d944f22..c7c9ca6` (exit 0; fast-forward thuần, **không** force/merge). Cả hai ref hiện = `c7c9ca67e69fba39d5f72f09be7fbdc6e5762ee5`.
- **Không** mở PR riêng (PR xếp chồng mở cuối chuỗi); **không** merge `main` (`D-358` ③).
- Worktree đo `D:/Projects/Tools/eCommerce-n160`: **đã xoá khỏi danh sách `git worktree`** và **nhánh tạm `feat/ui-wp47-gate-n160` đã xoá**;
  **thư mục trên đĩa còn lại** do tệp bị khoá (Windows; tiền lệ `N159`) — `git worktree list` sạch, dọn thư mục sau (không ảnh hưởng cổng/CI).

---

**Hàng rào agent** (phiên `N160`): `ops` **3 lượt** · `decider` **1 lượt** · `qa` **1 lượt** · `ux` **1 lượt**. Chặn dừng: **0** (G6 đỏ 4 lượt do môi trường/dữ liệu, đã xử lý đúng `D-335`/`D-339`/`D-370`). Cảnh báo hook "thiếu khối JSON cuối": **dương tính giả đã biết** (JSON có trong handback). Ghi ngoài vùng ghi: **0**.

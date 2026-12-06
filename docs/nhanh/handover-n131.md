# Handover N131 — chuỗi `ui-1` · `U43-3` (WP-43 U3 kiểm) — **XONG: testplan 14/14 BR + bộ ảnh `en` E1/E2 mới + axe cả `vi`/`en` + a11y PASS + rev PASS (P1=0); `vi` 0 ảnh đổi, E2E 8/8; G6 chưa chạy (hàng `U43-4`)**

- **Ngày:** 29/11/2026 · **WP:** WP-43 · **Hàng:** `U43-3` (`loai = ui`, bước `U3 kiểm`, vai `qa · a11y · rev`) · **Phiên:** N131
- **Nhánh WP:** `feat/ui-wp43-i18n` · **Nhánh tích hợp:** `tich-hop/ui` (chưa FF — FF ở `U43-4`)
- **Trạng thái hàng:** ✅ **XONG** — DoD U3 đạt: `check-agent-artifact -Kind review` **DAT** cho `UI-43-review.md` + `UI-43-a11y.md` · negative control **3 nhóm đỏ→xanh** · `kiem-tat-ca.ps1` **exit 0 · 13/13 · 497,5 s** · testplan **KHONG-DAT đúng 1 lỗi `D-334`** (kiểm tay phủ **14/14 BR** + NC).

## 1. Đã xong

### 1.1 Baseline mở phiên (N131)

| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | 0 | cây sạch; `feat/ui-wp43-i18n` |
| `docker compose ps` | 0 | `ecommerce-postgres` + `ecommerce-redis` (healthy, 5433/6380) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-43` | **0** | **XANH** — "WP-43 không có mã tài liệu" |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (nền) · 77,1 s |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691/2691** · 11 s |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — **1097** link · **2258** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |
| `pnpm --filter @ecommerce/ui test` · `@ecommerce/admin-web test` | 0 | **81/81** · **60/60** |
| `pwsh -File tools/agents/phien.ps1 -Chuoi ui-1 start -Id U43-3` | 0 | **`PHIEN=N131`** |

### 1.2 Sản phẩm U3 (3 vai)

**`qa`** — testplan + harness ảnh `en`:

| Việc | Kết quả |
|---|---|
| `docs/tests/UI-43-testplan.md` | Phủ **14/14 BR** (13 đo trực tiếp, BR-14 nền `D-344`); bảng K-06; mục Negative control **3 dòng `exit N`**; ghi nợ `D-334` |
| `apps/admin-web/e2e/visual/specs/04-i18n.spec.ts` (MỚI) | **4 ca**: E1 `/login` en · E2 `/{business}` en (cookie `NEXT_LOCALE` qua 1 hằng `LOCALE_EN`) · axe en E1 · axe en E2 → `.run/axe-en-summary.json`; assert nội dung **thật** tiếng Anh trước `toHaveScreenshot`; GUARD CSS qua `chup()` |
| Ảnh `en` MỚI | `__screenshots__/en-02-login.png` + `en-03-dashboard.png` (tệp RIÊNG, **0** đụng ảnh `vi`) |
| Negative control chạy thật | **NC-U43-2-1** (`packages/ui/src/lib/format.ts`, bỏ nhánh `en-US`) exit 1→0 · **NC-U43-3-1** (`messages/en.json` mất `shell.logout`) exit 1→0 |

**`a11y`** — `docs/reviews/UI-43-a11y.md`:

| Việc | Kết quả |
|---|---|
| axe `vi` 27 route | **43** vi phạm (critical 2 · serious 27 · moderate 8 · minor 6) — **parity khít `UI-42`**, 0 rule mới |
| axe `en` E1+E2 | `lang=en` cả 2; serious 2 = `color-contrast` (E2 19 node = `vi` dashboard y hệt) ⇒ **cùng lớp AA sáng `D-344`**, **không** do i18n |
| Bàn phím / tên truy cập | `Expand menu`/`Collapse menu`/`Sign Out` (en) + `Mở rộng`/`Thu gọn`/`Đăng xuất` (vi); giữ nguyên hành vi `WP-41/42`; theme tối không áp dụng (`BR-17`) |
| Verdict | **`VERDICT: PASS`** — **P1 do WP-43 = 0** |

**`rev`** — `docs/reviews/UI-43-review.md`:

| Việc | Kết quả |
|---|---|
| D1–D8 (ui-pipeline §2) | D1–D7 đạt; **D8 chưa đo chính thức** (build `EPERM` standalone — env); raw route danh sách 443.013 B, gzip ước ~140 KB < 200 KB |
| Bảo mật | `NextIntlClientProvider` chỉ nhận `locale`+`messages`; 0 token/secret trong client props; `devHint` = gợi ý dev có trước, không phải token |
| Phát hiện | P1 do WP-43 = 0 · 0 P2 mới · 10 P3 (F-01/F-02/F-03 = bằng chứng đã dọn; F-04…F-07 + D8 = nợ ghi §5) |
| Verdict | **`VERDICT: PASS`** — **P1 = 0** |

### 1.3 DoD U3 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-43-review.md` | **0** | **DAT** · verdict=PASS · P1=0 |
| `check-agent-artifact.ps1 -Kind review -Path docs/reviews/UI-43-a11y.md` | **0** | **DAT** · verdict=PASS · P1=0 |
| `check-agent-artifact.ps1 -Kind testplan -Srs docs/ui/03-i18n.md` | 1 | **KHONG-DAT 1 lỗi = `D-334`** ("SRS khong co BR o §1" do heading `## §1.`); KHÔNG thiếu BR, KHÔNG thiếu NC ⇒ kiểm tay phủ **14/14 BR** |
| `check-agent-artifact.ps1 -Kind decision` | 0 | **DAT** (127 dòng) |
| `tools/agents/negative-control.ps1` (`NC-U43-3-2`) | **0** | đột biến `value: LOCALE_EN` → `value: "vi"` ⇒ E2 `en` **ĐỎ (exit 1)** → khôi phục ⇒ **XANH (exit 0)** |
| `pnpm --filter @ecommerce/admin-web run check:i18n` | 0 | **vi 78 = en 78** · 6 namespace |
| Visual harness route (`playwright.visual.config.ts`) | 0 | **58/58** (2,7–2,9 m) · 27 ảnh `vi` **0 đổi** + 2 ảnh `en` mới + 27 axe `vi` + 2 axe `en` |
| `04-i18n.spec.ts` lượt sạch | 0 | **4/4** (30 s) · axe-en **2 route** `lang=en`, serious 2 `color-contrast` |
| `pwsh -File tools/e2e.ps1` (qa) | 0 | **8/8** (51,8 s), không sửa test |
| `pnpm gen:api` + `git diff --exit-code .../schema.d.ts` | 0 | **0 diff** |
| BR-01: `git diff --diff-filter=DR --name-only origin/tich-hop/ui...HEAD -- apps/admin-web/app` | — | **rỗng** (0 route xoá/đổi tên) |
| BR-01: `git diff --exit-code -- apps/admin-web/e2e/tests apps/admin-web/e2e/support` | 0 | **rỗng** (test/helper không sửa) |
| BR-12: `git diff --exit-code apps/admin-web/middleware.ts` | 0 | **rỗng** |
| BR-07: `rg -n 'next-intl\|useTranslations\|useLocale' packages/ui/src` | 1 | **0 khớp** |
| `pwsh -File tools/kiem-tat-ca.ps1` | **0** | **13/13 bước · 497,5 s** (build 0/9 · unit 2691 · integration 171 · mermaid 214/0 · FE typecheck/lint/contrast/storybook · `gen:api` 0 · DB 25/25 · test-cong **60/60**, tạm ẩn 2 tệp local Y1 rồi hoàn lại) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (sau tài liệu mới) | 0 | PASS — **1097** link · **2272** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** |

## 2. Chưa xong / cắt giữa

- **Không còn việc dở của `U43-3`.** Cây làm việc sạch sau commit đóng phiên.
- **Chưa làm (đúng phạm vi các hàng sau):** thêm bước `check:i18n` vào `kiem-tat-ca.ps1` + `UI-43-deploy.md` + FF `tich-hop/ui` (hàng `U43-4`); công tắc ngôn ngữ (`D-346`, `WP-47`).

## 3. Migration đã áp

**Không có** — 0 thay đổi schema, 0 `pg_dump`, 0 tệp `.cs`, 0 migration.

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên áp đúng `D-347` (i18n `vi` gốc, `next-intl 4.16.2`), `D-329` (bản ghim), `D-344` (nợ AA sáng), `D-346` (công tắc dời `WP-47`), `D-334` (checker testplan `## §1.` — dùng bằng chứng thay thế), `D-333` (axe là bản đồ nợ).

## 5. Nợ / rủi ro

| # | Nợ / rủi ro | Mức | Chủ |
|---|---|---|---|
| 1 | `check-agent-artifact -Kind testplan` với SRS `docs/ui/*` vẫn KHONG-DAT vì SRS heading `## §1.` (`D-334`, người sửa regex) — lần này đúng **1 lỗi**, không thiếu BR/NC | 🟡 | người (`D-334`) |
| 2 | AA sáng E1–E5 (nút chính 3.77, link 3.68, badge 3.68, danger 3.76, text-muted 3.86) — gồm `en` E2 19 node `color-contrast`; nợ `D-344` Q1, chuyển biến thể ở `U44-n` | 🟠 | người + `qa`/`a11y` |
| 3 | **D8 ngân sách bundle chưa đo chính thức** — `pnpm build` chạm `EPERM symlink` standalone (Windows); raw 443 KB / gzip ước ~140 KB < 200 KB; cần số CI Linux | 🟡 | `ops`/người (`U51-4`) |
| 4 | Ảnh `en` (`en-02-login.png`, `en-03-dashboard.png`) sinh trên **Windows** — phải tái sinh CI Linux cùng bộ `vi` (`U51-4`) | 🟠 | `ops`/`qa` (`U51-4`) |
| 5 | Rev F-06 P3: `soSkuSapHet ?? 0` đổi "—"→"0" ở biên hẹp (dashboard) — ngoài phạm vi U43-3, ghi nợ | 🟡 | `fe` (WP sau) |
| 6 | Rev F-07 P3: `auth.devHint` nay nằm trong RSC payload mọi route (gợi ý tài khoản dev, **không** phải token) — nên ẩn ngoài production | 🟡 | `fe`/`ops` (WP sau) |
| 7 | Rev F-04 P3: `check-i18n.mjs` chỉ kiểm parity khoá + regex, **không** so placeholder/giá trị rỗng | 🟢 | `qa`/`fe` (khi tiện) |
| 8 | Body màn ngoài shell/menu/login/home vẫn `vi` ở chế độ `en` **có chủ** (`03-i18n` §7.2) — **không** là lỗi | 🟢 | — |
| 9 | Theme tối vẫn TẮT tới `WP-51` (`BR-17`, `D-344`) | 🟠 | `ds`/`fe` (`WP-51`) |
| 10 | 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` làm `test-cong` Y1 đỏ nếu không ẩn (nợ kế thừa N124/N128); phiên này tạm ẩn rồi hoàn lại | 🟡 | người |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-43 U3 (`U43-3` đạt) → mở `U43-4`.**

- `PH next` ⇒ `U43-4` (`loai = ui`, **F6 OPS + G6**): `ops` thêm bước `check:i18n` vào `tools/kiem-tat-ca.ps1`; viết `UI-43-deploy.md` có đường lùi; `07` §13 một dòng; G6 `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` exit 0 ⇒ push fast-forward `feat/ui-wp43-i18n` → `tich-hop/ui` (phương án B).
- Dùng lại bằng chứng N131: visual **58/58**, E2E **8/8**, `check:i18n` **78=78**, `kiem-tat-ca` **13/13**; ảnh `en` đã có baseline (đừng `--update` toàn bộ).
- `-DayDu` cần tạm ẩn 2 tệp local gitignored `tools/ecommerce-{run-chung,start}.ps1` (Y1) rồi hoàn lại (tiền lệ N128/N130).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp43-i18n` — commit U3: **`379a356`** (`test(ui): N131 - WP-43 U43-3 en visual spec + testplan + axe-en`, 6 tệp) + **`1569a23`** (`docs(ui): N131 - WP-43 U43-3 testplan + a11y review + code review`, 4 tệp). Commit đóng phiên (handover + `agents/state/**` + `docs/agents/bang-phien-ui-1.md` + `07` §13) push ngay sau.
- **Chưa** FF lên `tich-hop/ui` (FF ở `U43-4` khi G6 `-DayDu` xanh, phương án B). **Không** mở PR (PR xếp chồng mở cuối chuỗi).

---

**Hàng rào agent** (phiên `N131`): `qa` ×2 (ban đầu 63 lượt + sửa F-01/F-02/F-03) · `a11y` ×1 (37 lượt) · `rev` ×1 (chạm **trần 30 lượt**, được gọi tiếp 1 lượt để ghi tệp + báo cáo). Hook báo "thiếu khối JSON cuối" cho cả 4 lượt = **dương tính giả đã biết** (khối JSON vẫn có trong hand-back), đúng như N128–N130. `git status` cuối: chỉ tệp thuộc phạm vi; **0** tệp ngoài vùng (`ngoaiVung:[]` cả 5 bản ghi `canh-bao.jsonl`); 0 migration.

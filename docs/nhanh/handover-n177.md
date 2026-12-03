# Handover N177 — WP-51 · `U51-2` (U2 dựng: ESLint L1–L5 mức lỗi + gỡ `.nh-btn`/`.nh-input`/`.nh-table` + kiểm kê gói + bundle)

- **Chuỗi:** `ui-1` · **WP:** WP-51 · **Hàng:** `U51-2` (loai `ui`, bước `U2 dựng`, vai `ds`) · **Nhánh:** `feat/ui-wp51-quan-tri`
- **Nền:** `origin/tich-hop/ui` (đỉnh WP-50 = `184129a`…) · **Phiên:** N177 · **Ngày:** 03/12/2026
- **Điều kiện vào:** `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-51` **XANH** (exit 0; 07 ghi WP-51 "Không có tài liệu feature").

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| **A. Luật ESLint L1–L5 ở mức `warn`** — plugin local `apps/admin-web/eslint-rules/no-raw-ui.mjs` (2 rule: `no-raw-ui-elements` = L1+L2+L3 xét ancestor `<form method="get">` + `type="hidden"/checkbox`; `no-color-literals` = L4) đăng ký ở khối `files ["app/**/*.tsx","components/**/*.tsx"]`, KHÔNG áp e2e/test | `ds` | Đo `eslint -f json`: **L1=10 · L2=5 · L3=7 · L4=4 · L5=0** (đúng §18.2). `pnpm lint` **0 error / 27 warn** (26 vi phạm + 1 `no-unused-vars` e2e có sẵn). typecheck 0 · test **162/162** |
| **B. Sửa hết vi phạm + gỡ lớp tương thích** | `ds` | 21 tệp: hex `Badges.tsx:38,40,65,66` → `var(--success-soft/--danger-soft/--warning-soft)`; **10** `<button>`→`Button`/`IconButton`; **4** input thường→`Input` + **1** checkbox ngoài GET→`Checkbox`; **7** select controlled→`Select`; **13** ref `.nh-btn`→`Button`/`Button asChild`; **13** ref `.nh-input`→`Input`/`Select`/`ui-input`; xoá CSS `.nh-btn*`/`.nh-input*`/`.nh-table*` trong `globals.css`, **giữ `.nh-card`** (8 ref, D-397). Bù hình học: `.nh-btn`→`paddingInline:14px`; `.nh-input`→`paddingInline:10px` + `borderColor:var(--border)` (D-401 i) |
| **C. Nâng L1–L5 lên `error`** | `ds` | `local/no-raw-ui-elements` = **2**, `local/no-color-literals` = **2**, `no-restricted-imports` (deep-import) = **2**; `jsx-a11y/*` + `react-hooks/*` giữ **1 (warn)** — D-398. `pnpm lint` **0 error / 1 warn** · UI lint **0** |
| **Kiểm kê gói thừa** | ORCH | Mọi dep của `apps/admin-web` + `packages/ui` có **≥1 import** ⇒ **0 gói thừa**, **không đổi** `package.json`/`pnpm-lock.yaml` (khớp §18.5 "0 gói mới") |
| **Báo cáo bundle** | ORCH | Bước `FE: ngân sách bundle` của cổng: **BỎ QUA ĐÓ (Windows, `D-335` EPERM `.next/standalone`)** — exit 0; compile `next build` **18,0 s**, static **4/4** rồi EPERM (nợ môi trường có sẵn) |

**Baseline mở phiên (cây sạch):** `dotnet build` **0 error / 9 warning** (1:53) · `dotnet test` **2691/2691** · link **PASS** (473 tệp · 1 457 link · 3 057 backtick) · hooks **49/49** · admin lint **0 error / 1 warning** (177 tệp) · admin test **162/162** · UI test **893/893**.

> Ghi chú đo: §18.1 ghi "N174 lint 9 460 warning"; đo lại N177 bằng chính `eslint . -f json` chỉ **1 warning**. Đây là khác biệt cách đo cũ (không tái hiện), **không** ảnh hưởng L1–L5 vì cổng đúng là "số vi phạm ESLint của L1–L5 = 0" (D-398 vẫn cấm nâng `jsx-a11y`/`react-hooks`).

**Cổng máy đóng phiên (ORCH tự chạy):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` (gốc, mọi gói) | 0 | admin **0 error / 1 warn** · ui **0** (max-warnings=0) |
| `pnpm --filter @ecommerce/admin-web typecheck` | 0 | 0 lỗi |
| `pnpm --filter @ecommerce/admin-web test` | 0 | **162/162** (10 tệp) |
| `pnpm --filter @ecommerce/ui test` | 0 | **893/893** (100 tệp) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build OK |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/src/schema.d.ts` | 0 | **82/82 path, 0 drift** |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | **1 661 = 1 661** |
| `pnpm --filter @ecommerce/ui contrast` | 0 | tối **28/28** · sáng **14/14** (3 WARN E3/E4/E5 nợ thiết kế) |
| `pnpm build` | 1 | compile **18,0 s** + static **4/4**, đỏ **chỉ** EPERM `D-335` (CI/Linux xanh) |
| `dotnet test test/eCommerce.IntegrationTests` | 0 | **171/171** (lượt 1 lỡ 170/171 do p95 latency flaky, chạy lại 171/171) |
| `pwsh -File tools/kiem-tat-ca.ps1` (checkout chính) | 1 | **62/63** — 1 hỏng **Y1** do 3 launcher gitignored (D-339), không do mã |
| `pwsh -File tools/kiem-tat-ca.ps1` (**worktree sạch** `D:/Projects/Tools/eCommerce-n177`, log `gate-n177.log`) | 0 | **15/15 bước · 375,7 s** · test-cổng **63/63** · DB **25/25** · gen:api khớp · E2E bỏ qua (chỉ `-DayDu`) |

**Tệp đổi của phiên (mã):** `apps/admin-web/eslint.config.mjs` · `apps/admin-web/eslint-rules/no-raw-ui.mjs` (mới) · **21 tệp** app/components (7 page + 14 component) + `app/globals.css`. **0 `.cs`, 0 migration, 0 e2e/test, 0 `schema.d.ts`, 0 `pnpm-lock.yaml`, 0 gói, 0 `packages/ui/**`.**

**Commit:** `5365784` (A luật warn) · `d6fc7a9` (B sửa code + gỡ `.nh-*` CSS) · `58590d7` (C nâng error).

## 2. Chưa xong / cắt giữa

**Không cắt giữa — `U51-2` đạt DoD bước U2.** Việc cố ý để ngoài phiên (không phải dở):

- **So ảnh Playwright + E2E 8 luồng + axe** thuộc **`U51-3` (U3 kiểm: `qa`/`a11y`/`rev`)** — `ui-pipeline` §3; `-DayDu` (gồm visual/E2E) chạy ở `U51-4`.
- **Bù hình học "0 pixel" (D-401 i) đã áp nhưng CHƯA so ảnh** — rủi ro: 7 chỗ native `<select>`→Radix `Select` có thể lệch pixel (mũi tên/trigger) ngoài padding/border đã bù; `qa` so ảnh ở `U51-3`. Nếu lệch ngoài danh sách dự kiến ⇒ **không** rebaseline, escalate `decider`.
- **`PromotionForm` checkbox**: `<label>` → `<span>` (Radix `Checkbox` có `aria-label`, nhưng bấm chữ không còn toggle) — `a11y` rà ở `U51-3`.
- **`ThemeDensityControls.tsx`** (dead code có chủ đích từ `D-346`) đã đổi `<button>`→`Button` để qua L1.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB; `DbMigrator` không có gì để áp. Không cần `pg_dump`.

## 4. Quyết định mới

**Không có `D-xx` mới.** Phiên **áp** các quyết định có sẵn: `D-397` (giữ `.nh-card` alias tới `U51-3`), `D-398` (không nâng `jsx-a11y`/`react-hooks`), `D-400` (miễn trừ select trong `<form method="get">`), `D-401` (bù hình học giữ pixel, không rebaseline).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Chưa so ảnh: 7 `Select` Radix thay native có thể lệch pixel | `qa` (`U51-3`) | D-401 vẫn yêu cầu 0 pixel; lệch ⇒ escalate, **không** rebaseline |
| 2 | `PromotionForm` checkbox mất click-theo-nhãn | `a11y` (`U51-3`) | Đã có `aria-label`; rà AA |
| 3 | `pnpm build` EPERM `.next/standalone` Windows | người/CI | `D-335` kế thừa; **compile + static 4/4 xanh** |
| 4 | `Y1` cổng tự-kiểm đỏ trên checkout chính | người/`ops` | `D-339` + 3 launcher gitignored `tools/ecommerce-{run-chung,start,stop}.ps1`; cách đúng = worktree sạch (đã dùng, **63/63**) |
| 5 | Integration test p95 latency flaky dưới tải | `qa`/CI | Lượt 1 `Nfr001_p95…duoi_100ms` lỡ 123 ms; chạy lại **171/171** |
| 6 | `D-334` checker testplan không đọc BR kiểu `- **BR-01 (…).**` | người/`ops` | Kế thừa; ORCH kiểm tay |
| 7 | `D-396` chuẩn hoá test-only `#18`/`#27` | `qa` | Gỡ khi `U42-4`/`U51-4` có DB tất định |
| 8 | 9 460 warning của §18.1 không tái hiện (đo lại 1 warning) | `arch`/`docrev` | Không ảnh hưởng D-398/§18.2 |

**Chờ người** (gom một lần; kế thừa N167–N176 + mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-401` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Sửa checker `D-334` + gỡ `Y1` (3 launcher gitignored) | **Sửa sớm để cổng tự động xanh** | Đo bằng worktree sạch **63/63** | Dán ở phiên kế |
| 4 | Gốc rễ ảnh `#18`/`#27` (DB tất định) | **`U42-4`/`U51-4`** | `D-396` test-only | Dán ở phiên kế |
| 5 | `D-399`: sửa `04` §1 theo inbox | **Áp nguyên bản 12 dòng** | Bản đề xuất đã có | `U51-n` |
| 6 | Xác nhận `D-397`…`D-401` (TẠM CHỐT M2) | **Duyệt theo khuyến nghị** | Đủ lý do + đường lùi + cổng đỏ | Trước release |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U51-2` → WP-51 còn `U51-3`…`U51-n`; phiên kế mở `U51-3` (U3 kiểm, vai `qa · a11y · rev`).**

- `U51-3` (loai `ui`, bước `U3 kiểm`): đọc `01` §18.4 + `ui-pipeline` §3. `qa` viết testplan `UI-51-testplan.md` (sẽ tạo ở `U51-3`; mỗi component/màn trong phạm vi ≥1 ca), **so ảnh Playwright** route + story (khác biệt ngoài danh sách dự kiến ⇒ đỏ, **không** rebaseline — `D-401`), E2E 8 luồng; `a11y` artifact `UI-51-a11y.md` (sẽ tạo ở `U51-3`) cả sáng/tối, P1=0; `rev` `UI-51-rev.md` D1–D8, P1=0. Mở đầu là bước theme tối: `fe` nạp `@import "@ecommerce/ui/theme.css"` vào `app/globals.css` + flip `DARK_THEME_ENABLED` (`packages/ui/src/lib/theme.ts:17`) — registry đã bổ sung vai `fe` cho `U51-3`.
- Kế thừa nợ §5; `U51-4` = F6 `ops` + G6 `-DayDu` + FF `tich-hop/ui`; `U51-n` = người sửa `04` §1 + ký biên bản + merge `main`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp51-quan-tri` — 3 commit phiên (`5365784` A · `d6fc7a9` B · `58590d7` C) trên đỉnh WP-50 của `origin/tich-hop/ui`. **0 `.cs`, 0 migration, 0 lockfile, 0 `schema.d.ts`, 0 gói.**
- **Push:** `feat/ui-wp51-quan-tri` lên `origin` (không force). **Chưa** đưa lên `tich-hop/ui` (FF chỉ ở `U51-4` khi G6 xanh). **Không** merge `main`, **không** mở PR.

---

**Hàng rào agent** (phiên `N177`):

| Vai | Lượt | LanChan | Cảnh báo | Ghi chú |
|---|---|---|---|---|
| `ds` | 3 lần gọi (A: 40 tool; B: chạm trần 70 turn giữa chừng nhưng **hoàn tất 21 tệp**, không kịp báo cáo; C: báo cáo) | 0 | 0 (các dòng `canh-bao.jsonl` cuối là `arch`/`ux` của N176) | **0 ghi lọt vùng** — mọi tệp trong `apps/admin-web/**` + `eslint-rules/**` (đúng `.claude/scopes.json` `ds`) |
| ORCH | baseline 6 lệnh + toàn bộ cổng + worktree sạch | 0 | 1 lệnh di chuyển launcher bị **classifier chặn** (đúng — không bypass Y1); chuyển sang worktree sạch | Dùng đúng quy trình memory `ui-chain-clean-worktree-gate` |

**0 lần chặn dừng vai; 0 ghi lọt vùng thực.** Build/test song song: **không** — build/test .NET chạy tuần tự (N69).

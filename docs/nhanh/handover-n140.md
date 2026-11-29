# Handover phiên N140 — `U44-v2` (WP-44, chuỗi `ui-1`): dựng phần vá S1–S7 (token, font, primitive S4, showcase)

- **Hàng:** `U44-v2` (loai `ui`, bước **U2 dựng**, vai `ds`) · **Nhánh:** `feat/ui-wp44v-tham-my` · **Nguồn:** `docs/bien-ban-duyet-ui-1-primitive-2026-11-29.md` S1–S7 + `D-356`/`D-357`.

## 1. Đã xong

### 1.1 Baseline mở phiên (N140, trước khi sửa)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH — "WP-44 không có mã tài liệu" |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 391 tệp · 1177 link · 2409 đường dẫn backtick |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `pnpm lint` (gói ui) · `pnpm typecheck` · `pnpm --filter @ecommerce/ui build` | 0 | 0 error |
| `pnpm --filter @ecommerce/ui test` | 0 | **228/228** (29 tệp) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | OK (24 story) |
| `pnpm --filter @ecommerce/ui contrast` | 0 | tối 28/28 · sáng **chỉ cảnh báo** (5 WARN) |
| `pnpm test` gốc (admin-web) | 0 | 60/60 |
| `pnpm build` gốc | 1 | **EPERM symlink `.next/standalone`** — nợ môi trường `D-335`, tái hiện trước khi sửa |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | 0 error · 9 warning (có sẵn) |

### 1.2 Việc U2 (4 batch `ds`, 0 câu hỏi mở)

| Batch | Tệp | Nội dung |
|---|---|---|
| 1 — token | `tokens.css`, `theme.css`, `tokens.test.ts`, `scripts/check-contrast.mjs`, `Tokens.stories.tsx` | **S1** `--font: var(--font-inter, "Inter"), …`; **S2** `--action-primary` → `--nh-green-900` (#047857), hover green-950, active green-960, `--success` **giữ** green-600 (#059669); **S3** primitive `--nh-slate-75:#F5F7FA`/`--nh-slate-100:#F1F5F9`, `--surface-card`/`--border-card`, `--surface-app` slate-75, `--surface-alt`/`--surface-sidebar` slate-100, `--text` slate-900, `--text-muted` slate-500, `--text-muted-strong` slate-600, `--border` slate-200, `--border-strong` slate-500; **S4** 7 `--<tone>-border-soft`; **S5** `--font-variant-numeric`/`--tracking-tight`; `theme.css` thêm `--surface-card`/`--border-card` tối. `tokens.test.ts` +6 ca; `check-contrast` **buộc AA sáng 14 cặp** (5 WARN nợ thiết kế giữ nguyên); `Tokens.stories.tsx` thêm mục chữ số/tiêu đề. |
| 2 — font + canvas | `packages/ui/package.json`, `pnpm-lock.yaml`, `.storybook/preview.tsx`, `.storybook/preview.css` | **S1**: `@fontsource/inter@5.3.0` (devDep ghim chính xác, `D-356`) + import 4 weight 400/500/600/700; `body` CSS thuần (`font-family: var(--font)`, `font-size`, `color`, `background`). **S7**: decorator `withStoryCanvas` — story đơn lẻ trên `--surface` + khung `--surface-card`/`--border-card`/`--shadow-sm`; `AllStates` giữ `--surface-app`. |
| 3 — S4 primitive | `Badge/*`, `Button/*`, `Input/Input.css`, `Select/Select.css`, `Combobox/Combobox.css` | `Badge` thêm `size="sm"\|"md"` (20/22px), chữ 12px/500, viền 1px `--<tone>-border-soft`, `dot` 6px; `Button` thêm `iconStart`/`iconEnd` (slot `<span class="ui-btn__icon">` 16px, `aria-hidden`), gap 6px, `secondary:hover` viền `--border-strong`; `Input`/`Select`/`Combobox` hover viền `--text`, focus `--focus-ring-color` + `box-shadow: var(--focus-ring)`. |
| 4 — S6 showcase | `src/showcase/{DanhSachDonHang,FormPhieu,HopThoai}.stories.tsx`, `showcase.css`, `Showcase.test.tsx` | 3 story "Mẫu màn": danh sách đơn (tiêu đề + `Tabs`/`CountBadge` + ô tìm/bộ lọc + bảng HTML có `Badge` + phân trang tĩnh; cột tiền căn phải + `font-variant-numeric: var(--font-variant-numeric)`), form phiếu (`FormField`/`Select`/`Textarea`), hộp thoại (`Dialog defaultOpen`); mỗi tệp export `Default`/`Dark`/`Compact`; +9 ca Vitest axe sáng/tối. |

### 1.3 DoD U2 — ORCH tự chạy (không tin số vai báo)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` gốc (mọi gói) | 0 | 0 error |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm --filter @ecommerce/ui test` | 0 | **245/245** (30 tệp; 228 → +17, chỉ tăng) |
| `pnpm test` gốc (admin-web) | 0 | 60/60 |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | OK — có đủ 3 title `Showcase/*` |
| `pnpm --filter @ecommerce/ui contrast` | 0 | tối **28/28** · sáng bắt buộc **14/14** |
| BR-01: hex sau `@primitive:end` · hex `theme.css` | — | **0** · **0** |
| `grep -REn hex packages/ui/src/primitives` · `src/showcase` | — | **0** · **0** |
| `grep -c 'font-variant-numeric: var(--font-variant-numeric)' DanhSachDonHang.stories.tsx` | — | **1** |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 0 diff |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | 78 = 78 |
| `git diff --exit-code apps/admin-web/app/layout.tsx` | 0 | rỗng (app 0 px) |
| `pwsh -File tools/kiem-tat-ca.ps1` | 0 | **14/14 bước · 527,6 s** — build 0 lỗi/9 warn · unit **2691** · integration **171** · mermaid 214/0 · doc-gate XANH · FE typecheck+Vitest · lint · contrast · storybook · i18n · `gen:api` 0 · **DB 25/25** · **test-cong 60/60** |
| `pnpm build` gốc | 1 | **chỉ** EPERM standalone (`D-335`, env — tái hiện ở baseline, không do phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS |

**Hai thao tác môi trường đã làm và đã hoàn lại/ghi rõ:**
- Cổng `Y1` quét **mọi** `*.ps1` trong `tools/` nên bắt 2 tệp local **git-ignored** `tools/ecommerce-{run-chung,start}.ps1` ⇒ tạm dời sang `artifacts/agent-tmp/` trong lúc chạy cổng rồi **hoàn lại** (đúng tiền lệ N126/N127/N134/N135). Không sửa tệp nào trong `tools/`.
- Lượt cổng đầu tiên đỏ `[Đ] Bất biến DB`: `AbpUsers.ShouldChangePasswordOnNextLogin` của `admin` = **false** (một probe trước đó tắt cờ rồi không bật lại). Đã bật lại bằng hàm chuẩn `Dat-CoBuocDoiMatKhau -Bat $true` trong `tools/nen-tang.ps1` (ghi + xác nhận 1 dòng), sau đó DB **25/25**. Không đụng bảng khác.

## 2. Chưa xong / cắt giữa

**Không có** — `U44-v2` hoàn thành ở điểm xanh. Các hàng sau là việc của phiên kế: `U44-k2` (12 primitive `04b`), `U44-vn` (người duyệt Storybook), `U44-v3` (qa/a11y/rev + chụp lại ảnh), `U44-v4` (ops G6 + FF `tich-hop/ui`).

## 3. Migration đã áp

**Không có** (0 tệp `.cs`, 0 migration). Chỉ một lần `UPDATE` cờ bảo mật admin trên DB dev (mục 1.3) — không phải migration, không cần `pg_dump` (bảng hệ thống, 1 dòng, đã xác nhận).

## 4. Quyết định mới

- **Không có `D-xx` mới.** Áp `D-356` (S1/S2: `@fontsource/inter@5.3.0`, `--action-primary` #047857) và `D-357` (giữ 36 primitive; whitelist token).
- Không có câu hỏi mở nào phải gửi `decider`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm-lock.yaml` đổi (`@fontsource/inter` devDep) | mọi phiên/CI | Bắt buộc `pnpm install` sau khi pull; gói **chỉ** devDependency của `packages/ui`, Storybook nạp. |
| 2 | Ảnh story (42 cũ + 3 showcase) và **29 ảnh route** sẽ đổi | `qa` (`U44-v3`) | Danh sách chuẩn: `02` §7 (29 route) + `04` §7.2 (42 story + 5 token + 3 Showcase); khác ngoài danh sách ⇒ đỏ. Baseline ảnh chốt ở `U44-k2` theo `D-357`. |
| 3 | Tương phản vạch chọn dòng Table ở **theme tối** chưa đo | `ds` (`U44-k2`) / `a11y` (`U44-v3`) | Nợ `D-357`; sáng 4.82 đạt. |
| 4 | `Rating` chưa có màn tiêu thụ | người (`U44-vn`) | Giữ/bỏ quyết ở `U44-vn`. |
| 5 | `pnpm build` EPERM standalone | `D-335` (người/CI) | Nợ môi trường Windows; không do phiên. |
| 6 | 2 tệp local git-ignored `tools/ecommerce-{run-chung,start}.ps1` làm `Y1` đỏ | người | Đã tạm dời + hoàn lại khi chạy cổng; muốn hết hẳn thì người quyết chuyển khỏi `tools/`. |
| 7 | **Chờ người** (bảng dưới) | | `U44-vn` bắt buộc trước `U44-v3`. |

**Chờ người** (gom một lần; không có câu nào chặn phiên này):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt Storybook bản vá S1–S7 + 12 primitive (`U44-vn`) | Duyệt nếu đúng cảm giác Nhanh | Đã dựng đủ S1–S7 + 3 Showcase; baseline ảnh chờ ở `U44-k2`/`U44-v3` | Sau khi xem: `/chay-phien-code chuoi=ui-1 U44-vn đã duyệt, biên bản ở <tệp>` |
| 2 | `D-357` (TẠM CHỐT) — giữ hay bỏ `Rating` (tổng 36 hay 35) | **Giữ** (rẻ nhất, đã ghi nợ) | Đã giữ 36 + ghi "chưa có màn tiêu thụ" | Xem lại ở `U44-vn` hoặc release (`docs/agents/hang-doi-xem-lai.md`) |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-v2 → mở `U44-k2`** (ds dựng 12 primitive `04b`).

- `U44-k2`: dựng `Table`, `Card`, `Alert`, `Breadcrumb`, `Progress`, `Accordion/Collapsible`, `ToggleGroup`, `Kbd`, `Steps`, `DescriptionList`, `Rating`, `Link` theo `docs/ui/04b-primitive-bo-sung.md` BR-29…BR-40; export `src/index.ts` (BR-23 = 36); story `Default`/`AllStates` sáng/tối/compact; test Vitest + axe; chuyển `Showcase/DanhSachDonHang` sang primitive mới.
- Sau đó `U44-vn` (người duyệt Storybook) → `U44-v3` (qa/a11y/rev + chụp lại ảnh) → `U44-v4` (ops G6 + FF).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44v-tham-my`, đỉnh trước commit đóng phiên: `fb86aa7` (4 commit: `26bca52` token · `7f0c23d` font+canvas · `2412717` S4 · `fb86aa7` showcase).
- **Đã** push `origin/feat/ui-wp44v-tham-my`; **chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U44-v4` mới FF); **không** mở PR.

---

**Hàng rào agent** (phiên `N140`): `ds` **4 lượt** (batch 1–4; 22 tệp). Hook "thiếu khối JSON cuối" báo cho cả 4 lượt `ds` + 2 lượt `ux`/1 `docrev` của phiên cũ trong `canh-bao.jsonl` — **dương tính giả đã biết** (vai trả JSON ở cuối handback). `git status` cuối: đúng vùng ghi (`ds` → `packages/ui/**` + `package.json`/`pnpm-lock.yaml`; ORCH → `docs/nhanh/handover-n140.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`, `docs/agents/bang-phien-ui-1.md`, `agents/state/**`); **0** `.cs`, 0 migration.

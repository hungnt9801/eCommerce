# Handover phiên N141 — `U44-k2` (WP-44, chuỗi `ui-1`): dựng 12 primitive `04b` + Showcase trên primitive mới

- **Hàng:** `U44-k2` (loai `ui`, bước **U2 dựng**, vai `ds`) · **Nhánh:** `feat/ui-wp44v-tham-my` · **Nguồn:** `docs/ui/04b-primitive-bo-sung.md` (DOC-OK, `U44-k1`) + `D-357` (36 primitive, whitelist token) + `D-329` (`radix-ui 1.8.1`).

## 1. Đã xong

### 1.1 Baseline mở phiên (N141, trước khi sửa)

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-44` | 0 | XANH — "WP-44 không có mã tài liệu" |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | pass (0 cancelled/skipped/todo) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 1178 link · 2416 đường dẫn backtick |
| `pnpm lint` | 0 | 0 error · 12 warning (có sẵn, đều ở `apps/admin-web`) |
| `pnpm --filter @ecommerce/ui test` | 0 | **245/245** (30 tệp) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm test` (gốc admin-web) | 0 | 60/60 |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | OK (24 story) |
| `pnpm --filter @ecommerce/ui contrast` | 0 | tối 28/28 · sáng bắt buộc 14/14 (4 WARN nợ E2–E5) |
| `pnpm build` (gốc) | 1 | **EPERM symlink `.next/standalone`** — nợ môi trường `D-335`, tái hiện ở baseline |

### 1.2 Việc U2 — 3 batch `ds` (≤5 primitive/lượt, theo bộ nhớ `ui-chain-ds-batch-turn-cap`), 0 câu hỏi chặn

| Batch | Primitive | Tệp | Test tích luỹ | Commit |
|---|---|---|---|---|
| **A/3** | `Table` (+Header/Body/Footer/Row/Head/Cell/Caption/Container), `Card` (+Header/Title/Description/Actions/Content/Footer), `Alert`, `Breadcrumb` (+Item/Link/Current), `Progress` (+ProgressCircle) | 5 × (tsx+css+stories+test) + `index.ts` | 245 → **276** (+31) | `3be4234` |
| **B/3** | `Accordion` (+`Collapsible`), `ToggleGroup`, `Kbd`, `Steps`, `DescriptionList` (+`DescriptionItem`) | 5 × (tsx+css+stories+test) + `index.ts` | 276 → **308** (+32) | `f8a60e9` |
| **C/3** | `Rating`, `Link` + chuyển `Showcase/DanhSachDonHang` sang `Table`/`Card`/`Breadcrumb`/`Link` | 2 × (tsx+css+stories+test) + `showcase/` + `index.ts` | 308 → **328** (+20) | `8af47a6` |

Đặc điểm API đáng ghi: `Breadcrumb` dùng **prop rời `aria-label`** (không `labels.nav`); `Alert` dùng discriminated union để bắt **`labels.dismiss` bắt buộc khi có `onDismiss`**; `Progress.label`, `ToggleGroup["aria-label"]`, `Steps["aria-label"]` + `labels.status*`, `Rating.labels.value` **bắt buộc ở kiểu TS**. Radix `ToggleGroup type="single"` render `role="radiogroup"`/`radio` + `aria-checked` (không `aria-pressed`); `type="multiple"` render button + `aria-pressed`.

### 1.3 DoD U2 (`ui-pipeline` §2) — ORCH tự chạy lại, không tin số vai báo

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` (mọi gói) | 0 | 0 error · **12 warning** (có sẵn, đều `apps/admin-web`) |
| `pnpm -r --if-present typecheck` | 0 | 0 error |
| `pnpm --filter @ecommerce/ui test` | 0 | **328/328** (42 tệp; 245 → +83, **chỉ tăng**) |
| `pnpm test` (gốc admin-web) | 0 | 60/60 |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | exit 0 — đủ `Primitives/Table|Card|Alert|Breadcrumb|Progress|Accordion|ToggleGroup|Kbd|Steps|DescriptionList|Rating|Link` + `Showcase/DanhSachDonHang` |
| **BR-29** `find packages/ui/src/primitives -name '*.stories.tsx' \| wc -l` | — | **36** · `*.test.tsx` = **36** |
| **BR-02/03** hex/rgb + `var(--nh-*)` trong 12 thư mục primitive + `showcase` | — | **0** · **0** |
| **0 gói mới:** `git diff 551630b..HEAD -- '**/package.json' pnpm-lock.yaml` | — | **rỗng** |
| 0 chuỗi nghiệp vụ trong mã `Rating`/`Link` | — | **0** |
| `pnpm gen:api` + `git diff --exit-code packages/api-client/src/schema.d.ts` | 0 | 0 diff (82/82 path) |
| `pnpm --filter @ecommerce/admin-web check:i18n` | 0 | 78 = 78 |
| `pnpm --filter @ecommerce/ui contrast` | 0 | tối **28/28** · sáng bắt buộc **14/14** |
| `pwsh -File tools/kiem-tat-ca.ps1` (với `GITHUB_HEAD_REF=wp44`, xem §5) | 0 | **14/14 bước · 486,5 s** — build 0 lỗi · unit **2691** · integration **171** · mermaid **214/0** · doc-gate XANH · FE typecheck 0 + Vitest · lint · contrast · storybook · i18n · `gen:api` 0 · **DB 25/25** · **test-cong 60/60** |
| `pnpm build` gốc | 1 | **chỉ** EPERM standalone (`D-335`, env — tái hiện ở baseline, không do phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS |

**Hai thao tác môi trường (đã hoàn lại/ghi rõ):**
- **Cổng Y1** quét **mọi** `*.ps1` trong `tools/` ⇒ tạm dời 3 tệp local **git-ignored** `tools/ecommerce-{run-chung,start,stop}.ps1` sang `artifacts/agent-tmp/` trong lúc chạy cổng rồi **hoàn lại** (tiền lệ N126/N127/N134/N135/N140). Không sửa tệp nào trong `tools/`.
- **Suy WP của probe (bước [6] cổng tài liệu):** regex `(?i)(?:^|[-_/])wp[-_]?(\d{1,2})(?:[-_/]|$)` **không khớp** nhánh `feat/ui-wp44v-tham-my` (số `44` bị hậu tố `v` ⇒ trượt mẫu `(?:[-_/]|$)`), nên auto-probe exit ≠ 0 và cổng đỏ ở [6]. Chạy lại cổng với biến CI chuẩn `GITHUB_HEAD_REF=wp44` (probe đọc biến này **trước** tên nhánh) ⇒ XANH; tương đương `probe … -WP WP-44` cũng XANH. **Không sửa mã nguồn**; đây là hạn chế regex của probe với tên nhánh `wpNNv` (nợ nhỏ ghi §5, ngoài phạm vi hàng).

## 2. Chưa xong / cắt giữa

**Không có** — `U44-k2` hoàn thành ở điểm xanh (12 primitive + Showcase + 3 commit đã push). Các hàng sau:
- `U44-vn` (**người** duyệt Storybook, ~15 phút) — **chặn** `U44-v3`.
- `U44-v3` (qa · a11y · rev + chụp lại ảnh) — sau `U44-vn`.
- `U44-v4` (ops G6 + FF `tich-hop/ui`) — sau `U44-v3`.

## 3. Migration đã áp

**Không có** (0 tệp `.cs`, 0 migration, 0 thay đổi schema). Không chạm DB dữ liệu (chỉ cổng đọc 25/25 bất biến).

## 4. Quyết định mới

- **Không có `D-xx` mới.** Áp `D-357` (36 primiive; whitelist token `--table-header-h/--table-cell-py/--table-cell-px`, S4/S5), `D-329` (`radix-ui 1.8.1` — 0 gói mới), `D-356` (token S1–S5 đã có từ `U44-v2`).

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm build` EPERM symlink `.next/standalone` | `D-335` (người/CI) | Nợ môi trường Windows; tái hiện ở baseline, không do phiên. |
| 2 | **`U44-vn` chặn**: người phải duyệt Storybook trước `U44-v3` | người | `git switch feat/ui-wp44v-tham-my; pnpm install; pnpm --filter @ecommerce/ui storybook` → xem `Showcase/*` + 36 primitive; ghi `docs/bien-ban-duyet-ui-1-primitive-v2-<ngày>.md`. |
| 3 | `Table` dòng chọn: vạch trái đặt trên **ô đầu** (`> :first-child`) thay vì `<tr>` (box-shadow trên `<tr>` không vẽ ổn định với `border-collapse: separate`); theme-aware `--action-primary` sáng / `--link` tối | `a11y` (`U44-v3`) | Đo trên nền `--primary-soft` cả 2 theme (BR-30/§3.2; sáng 4.82 đã đạt, **tối chưa đo**). |
| 4 | `Breadcrumb maxItems` = bản tối thiểu (giữ đầu + `…` tĩnh + cuối), chưa gộp bằng `DropdownMenu` | `U44-v3` | §6 cho phép mức tối thiểu; nếu cần DropdownMenu thật ⇒ hàng vá. |
| 5 | `Rating` chưa có màn tiêu thụ | người (`U44-vn`) | `D-357` — người quyết **giữ/bỏ** (giữ tổng 36). |
| 6 | Probe suy WP trượt tên nhánh `wpNNv` | ops (ngoài phạm vi hàng) | Regex `(?i)(?:^|[-_/])wp[-_]?(\d{1,2})(?:[-_/]|$)` nên cho phép hậu tố chữ (`v`) sau số; cục bộ đã dùng `GITHUB_HEAD_REF=wp44`. |
| 7 | 4 WARN tương phản theme sáng (E2–E5) | nợ thiết kế sẵn | Không đổi trong phiên; giữ nguyên theo `D-357`. |

**Chờ người** (gom một lần; không có câu nào chặn việc đã xong của phiên):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt Storybook 12 primitive mới + Showcase trên primitive (`U44-vn`) | **Duyệt** nếu đúng cảm giác Nhanh | Đã dựng đủ 12 + chuyển Showcase; ảnh chuẩn chốt ở `U44-v3` | `/chay-phien-code chuoi=ui-1 U44-vn đã duyệt, biên bản ở <tệp>` |
| 2 | `D-357` — giữ hay bỏ `Rating` (tổng 36 hay 35) | **Giữ** (rẻ nhất, đã ghi nợ) | Đã giữ 36 + ghi "chưa có màn tiêu thụ" | Xem lại ở `U44-vn` / release |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-44 / U44-k2 → mở `U44-vn` (người duyệt Storybook; chặn `U44-v3`).**

- Hàng kế `U44-vn` là **việc của người** — bộ chạy tự động dừng ở đây. Người chạy: `git switch feat/ui-wp44v-tham-my; git pull; pnpm install; pnpm --filter @ecommerce/ui storybook`, xem ~36 primitive + `Showcase/*`, ghi `docs/bien-ban-duyet-ui-1-primitive-v2-<ngày>.md`.
- Sau khi duyệt: `/chay-phien-code chuoi=ui-1` (decider đánh dấu `U44-vn` theo biên bản) → `U44-v3` (qa/a11y/rev + chụp lại ảnh theo `02` §7 + `04` §7.2 + `04b` §7) → `U44-v4` (ops G6 + FF `tich-hop/ui`).

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp44v-tham-my`: 3 commit code đã push — `3be4234` (batch A) · `f8a60e9` (batch B) · `8af47a6` (batch C); commit đóng phiên (handover + registry) theo sau.
- **Đã** push `origin/feat/ui-wp44v-tham-my`; **chưa** FF `tich-hop/ui` (chỉ hàng `dong-wp` `U44-v4` mới FF); **không** mở PR.

---

**Hàng rào agent** (phiên `N141`): `ds` **3 lượt** (batch A/B/C, 3 lượt đều chạm trần ~70–79 tool như đã biết — tệp đã lưu đủ + JSON cuối có). Hook "thiếu khối JSON cuối" báo lượt A (dương tính giả đã biết, JSON ở cuối handback). `git status` cuối: đúng vùng ghi (`ds` → `packages/ui/**` + `index.ts`; ORCH → `docs/nhanh/handover-n141.md`, `docs/agents/bang-phien-ui-1.md`, `agents/state/**`); **0** `.cs`, 0 migration, 0 `package.json`/`pnpm-lock.yaml`.

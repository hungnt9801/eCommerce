# Handover N172 — WP-50 · `U50-2` (U2 dựng: tách `PosTerminal`)

- **Chuỗi:** `ui-1` · **WP:** WP-50 · **Hàng:** `U50-2` (loai `ui`, bước `U2 dựng`, vai `fe`) · **Nhánh:** `feat/ui-wp50-pos`
- **Nền:** `tich-hop/ui` = `7bc0182` (đỉnh WP-49) · **Phiên:** N172 · **Ngày:** 03/12/2026

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| Tách `PosTerminal` | `fe` | **1134 → 114 dòng** (`wc -l`), ghép 6 khối + hook + **đúng một** effect `keydown` F1–F10 |
| 7 tệp mới `components/pos/terminal/` | `fe` | `usePosTabs.ts` (283) · `PosHeader.tsx` (77) · `CashSessionBar.tsx` (143) · `InvoiceTabs.tsx` (62) · `ProductSearchPanel.tsx` (189) · `CartPanel.tsx` (132) · `PaymentPanel.tsx` (338, `Row` ở lại) — **0 tệp thứ 8** |
| Bất biến 0 pixel | `fe`/ORCH | Đa tập token HEAD ↔ mới **khớp tuyệt đối**: `className` 96/96 · hex 5/5 · `placeholder` 3/3 · `aria-label` 1/1 · `title` 3/3 · `width` 12/12; `data-pos-*` 5/5 (+4 lần chỉ nằm trong comment JSDoc) |
| IndexedDB một cửa | ORCH | `rg "docTabs|luuTab|xoaTab|docOutbox|dayVaoOutbox|xoaOutbox"` = **1 tệp** `terminal/usePosTabs.ts`; `PosTerminal.tsx` 0 |
| Phím tắt một chỗ | ORCH | `rg 'addEventListener\("keydown"' components/pos` = **1** (PosTerminal `:61`) |
| Scope | ORCH | `git status -uall` = đúng 7 tệp mới + `PosTerminal.tsx` + 2 tệp registry/PH; **0** `packages/**`, `lib/pos.ts`, `page.tsx`, test/e2e, schema, lockfile |

**Baseline N172 (6 lệnh, đo trước khi sửa):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error / 9 warning** · 1:33.81 |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691 passed** / 0 failed (13 s) |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — 1392 link · 2943 backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| FE baseline (`pnpm lint` / `typecheck` / `test`) | 0 | 0 error/5 warning · typecheck 0 · **121 passed / 9 files** |

**Cổng máy đóng phiên (ORCH tự chạy, không tin số vai báo):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` (admin-web) | 0 | **0 error / 4 warning** (giảm 1 so baseline, không thêm) |
| `pnpm typecheck` | 0 | sạch |
| `pnpm test` | 0 | **121 passed / 9 files** — không giảm |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client` | 0 | 82/82 path · `schema.d.ts` **không đổi** |
| `pnpm check:i18n` | 0 | vi 1481 = en 1481 |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build completed successfully |
| **Visual POS không `--update`** | 0 | **3 passed (58.7 s)** — `12-pos-bill` · `13-pos-bill-list` · `14-pos-return`; `git status __screenshots__/` **rỗng** |
| **E2E POS** `tools/e2e.ps1` | 1 | 3 lượt: **4/8** (③ nhập kho đỏ → cascade ④⑤⑦) · **7/8** (⑥) · **7/8** (⑥). **Luồng ④ Bán lẻ XANH ở lượt 2–3**; ③④⑤⑦ xanh lượt 2–3. ⑥ là flake đã biết (xem §5 #1) |
| `pnpm build` | 1 | `✓ Compiled successfully in 19.8s` + static 4/4, rồi **EPERM symlink** ở copy `.next/standalone` — **`D-335`** (Windows), không lỗi TS/webpack |
| `pwsh -File tools/kiem-tat-ca.ps1` | 1 | **62/63 test cổng ĐẠT**; 1 HỎNG **Y1** (xem §5 #2). Các bước build/mốc/unit/integration/mermaid/storybook/i18n/bundle/gen:api/DB 25/25 **XANH** |

**Tệp đổi:** `PosTerminal.tsx` (**−1081 dòng**) + 7 tệp mới (1 224 dòng) · `agents/state/phien-ui-1.json` (PH) ·
`docs/agents/bang-phien-ui-1.md` (PH). **0** `.cs`, 0 migration, 0 lockfile/gói, 0 test/e2e, 0 `schema.d.ts`.

## 2. Chưa xong / cắt giữa

**Không cắt giữa.** `U50-2` đạt DoD `ui-pipeline` §2 (lint/typecheck/test/storybook/gen:api/i18n/0 pixel/không giảm ca);
các lệnh đỏ còn lại đều là **hạ tầng có sẵn** ghi ở §5, không do phiên này gây ra. `U50-3`…`U50-5` là việc kế tiếp của WP-50.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB, không cần `pg_dump`.

## 4. Quyết định mới

**Không có `D-xx` mới.** Áp đúng `D-387`…`D-391` đã chốt ở N171.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Flaky E2E `06-doi-trang-thai-don` (toast hiện, badge chưa refresh) | `fe`/`qa` | **Có sẵn**: `handover-n169` §5 #5, `handover-n170` §5 #5. 3 lượt phiên này: ③ một lần, ⑥ hai lần; POS ④ xanh lượt 2–3. Không do tách khối |
| 2 | `kiem-tat-ca.ps1` HỎNG **Y1** — 2 launcher gitignored (`ecommerce-start.ps1`, `ecommerce-run-chung.ps1`) dùng API chỉ-Windows | `ops`/người | **Có sẵn** trên cây chính (memory `ui-chain-clean-worktree-gate`); 62/63 còn lại ĐẠT. Worktree sạch tránh được |
| 3 | `pnpm build` **EPERM** copy `.next/standalone` | người/CI | **`D-335`** — compile + static gen thành công; CI Linux đo thật (fail-closed) |
| 4 | `conNo` tính trong `PaymentPanel` (`tong.conNo > 0`) thay vì root | `arch`/`rev` (`U50-4`) | `01` §17.2 bảng props **khép kín** không truyền `conNo`, §17.3 lại ghi root ⇒ code theo hợp đồng mạnh hơn (props). DOM/ảnh **không đổi**. Đề nghị docrev/arch siết lại §17.3 một dòng |
| 5 | Bấm-ra-ngoài tách 2 effect cục bộ | `rev` (`U50-4`) | Đúng §17.3 (`ProductSearchPanel` đóng gợi ý SP; `PaymentPanel` đóng gợi ý khách). Bản HEAD đóng **cả hai** từ `hopTim`; arch đã chấp nhận là thay đổi cấu trúc, không đổi hành vi người dùng thấy. DOM/ảnh 0 px |
| 6 | 4 hex cũ (`#eff6ff/#1e40af/#fef2f2/#f8fafc`) được **giữ nguyên** trong JSX chuyển sang | `fe` (`U50-3`/`WP-51`) | R38 cấm "dọn" khi tách (0 pixel); không phải hex mới. Kiểm D2 ở `U50-4` |
| 7 | `D-365`…`D-391` chờ người duyệt lô | người | Đã ở hàng đợi xem lại |

**Chờ người** (gom một lần; kế thừa N167–N171):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-391` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Sửa checker `D-334` (regex `## §1.`) và Y1 launcher | **Sửa sớm để cổng tự động xanh trên cây chính** | ORCH kiểm tay | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U50-2` → chuyển sang `U50-3` (WP-50).**

- `U50-3` (loai `ui`, bước `U2 dựng`, vai **`ds` + `fe`**): `ds` **trước** — thêm `rowProps`/`showRowNumber` vào `EditableGrid`
  đúng chữ ký **`D-390`** (+ test/story `Default`/`ReadOnly`/`Invalid`, mặc định y hệt) · dựng `stories/Templates/POS.stories.tsx`
  + `src/templates/POS.test.tsx` + 4 story ảnh §7.2 · axe sáng/tối 0 serious/critical. `fe` **sau** — chuyển 3 route theo `10-pos` §3:
  `Tabs` **38 comfortable** (`D-389`, rebaseline `12-pos-bill.png` **đúng một lần**), `EditableGrid` (`D-390`), nhãn thanh toán,
  `AlertDialog` huỷ (A-07), `Combobox` kết quả SP (A-12), phím tắt có phạm vi + `Ctrl+Enter`/`Ctrl+Shift+Enter` (`D-391`),
  i18n `common.pos.*`; **giữ** `lib/pos.ts` và ảnh `15` 0 px.
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-50` **XANH** (đã XANH N171/N172).
- Đọc `docs/ui/10-pos.md` §8.2 + §6.4/§5.1 + `docs/ui/01-kien-truc-ui.md` §17.4.

```text
Đọc `docs/nhanh/README.md`, `docs/nhanh/decisions.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-50
và handover gần nhất `docs/nhanh/handover-n172.md`. Chạy baseline 6 lệnh ở `docs/nhanh/08-session-protocol.md`
§4, ghi số, rồi làm **đúng WP-50** (phiên N173). Không mở rộng phạm vi. Kết thúc bằng đo lại + handover.
```

## 7. Trạng thái nhánh

- `feat/ui-wp50-pos` — cắt từ `origin/tich-hop/ui` = **`7bc0182`** (đỉnh WP-49); commit đóng phiên (code tách + handover + registry)
  là commit **kế tiếp**, sau đó push `origin/feat/ui-wp50-pos`.
- **Không** merge `main`, **không** mở PR (PR xếp chồng mở cuối chuỗi).
- Diff phiên: **8 tệp code** (7 mới + `PosTerminal.tsx`) + 3 tệp docs/registry; `PosTerminal.tsx` −1081 dòng; **0** `.cs`,
  0 migration, 0 lockfile/gói.

---

**Hàng rào agent** (phiên `N172`): `fe` **1 lượt** (42 tool call, ~7,7 phút; không chạm trần). **0** ghi ngoài vùng, **0** sửa
test/e2e/schema/lockfile; ORCH đo lại toàn bộ cổng và đối chiếu đa tập token HEAD ↔ mới.

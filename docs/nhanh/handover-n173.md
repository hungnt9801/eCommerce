# Handover N173 — WP-50 · `U50-3` (U2 dựng: `EditableGrid` + `Templates/POS` + chuyển 3 màn POS)

- **Chuỗi:** `ui-1` · **WP:** WP-50 · **Hàng:** `U50-3` (loai `ui`, bước `U2 dựng`, vai `ds · fe`) · **Nhánh:** `feat/ui-wp50-pos`
- **Nền:** `tich-hop/ui` = `7bc0182` · **Phiên:** N173 · **Ngày:** 03/12/2026 · **Điều kiện vào:** `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-50` XANH

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| `EditableGrid` + 2 prop additive (`D-390` / `01` §17.4) | `ds` | `rowProps` (mọi `<tr>` dữ liệu, 1-based, không `tfoot`, `className` merge, `key` vẫn `lineKey`) + `showRowNumber` (mặc định `true`); mặc định DOM/ảnh story cũ 0 px; story `CustomRows`; test +3 ca |
| `Templates/POS` (T2, 0 API/IndexedDB/next-intl/hex) | `ds` | `stories/Templates/POS.stories.tsx` (629 dòng) + `src/templates/POS.test.tsx` (185 dòng); story `default/loading/empty/error/narrow`; axe sáng+tối 0 vi phạm; ghép `Tabs` 38/34 · `ToggleGroup` 3 chế độ · `EditableGrid` · `Kbd` · `Card` rail 340 |
| POS root + header + ca + tab + i18n (A-02/A-15/BR-06/BR-11/BR-21) | `fe` | `Tabs` thay `div` 34px (`D-389`, không override); `TabsContent forceMount hidden` cho `aria-controls` (D-392 ④); `Ctrl+Enter`=Lưu, `Ctrl+Shift+Enter`=Lưu+in (`D-391`); single-flight `useRef<Set>` theo `clientBillId`; wrapper `calc(100dvh - 52px - 2*var(--space-5))`; 122 khoá `common.pos.*` |
| Tìm/quét + giỏ (A-05/A-12/BR-07/BR-08/BR-16) | `fe` | `ToggleGroup` `scan/search/quantity` (`D-387`, không đổi payload/`pageSize=8`); `role=combobox/listbox/option` + `aria-activedescendant` + `↑/↓/Enter/Esc`; mỗi kết quả có `<button>` (E2E ④); giỏ = `EditableGrid` (`showRowNumber=false`, `rowProps` `data-pos-dong`, `enterCreatesRow=false`, `minRows=0`, cột 80/110/90), giỏ rỗng do app render |
| Thanh toán + chiết khấu (A-03/BR-12/BR-13) | `fe` | Nhãn chương trình cho phương thức/số tiền/dòng xoá/ô tổng; `PAYMENT_OPTIONS` + `paymentLabel` giữ nguyên; `conNo` + hạn thanh toán; CK dòng ⇔ CK tổng loại trừ nhau (disable + giải thích); `Alert role=alert` |
| DS hoá đơn + huỷ (A-07/BR-17) | `fe` | `PageHeader` + form GET mỏng (`q/warehouseId/status`, `from/to` ẩn, `skipCount/maxResultCount=30`) + `DataTable` 12 cột + `Pagination`; `VoidBillButton` = `AlertDialog` + `Textarea` (focus trap/Esc/trả focus/`role=alert`/single-flight); `window.prompt` = **0** |
| Trả hàng (BR-16/BR-21) | `fe` | `Breadcrumb` + `PageHeader`; `DescriptionList` 4 mục; dòng trả = `EditableGrid` (7 cột, `toiDa` kẹp trong `onChange`, không prop `max`); `Alert` success/danger/info; công thức + payload + `router.refresh()` giữ nguyên |
| i18n `common.pos.*` | `fe` | `vi` 1657 = `en` 1657; 0 chuỗi Việt ngoài comment trong 3 route + 3 component; hậu tố `đ` qua khoá `common.pos.currency` |
| Quyết định 5 điểm lệch/khép kín | `decider` | **`D-392`** (FilterBar→form GET mỏng; adapter cùng `VoidBillButton.tsx`; khoá i18n ngoài §5.1; `TabsContent forceMount`; `showRowNumber=false` bỏ ô nhãn `tfoot`) + dòng hàng đợi |

**Baseline N173 (6 lệnh, đo trước khi sửa):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error / 9 warning** · 1:10.97 |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691 passed** / 0 failed (12 s) |
| `kiem-link-tai-lieu.ps1` | 0 | PASS — 2952 backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | 214 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| FE baseline (`pnpm lint` / `typecheck` / `test`) | 0 | 0 error / **9463 warning** · typecheck 0 · **121 passed / 9 files** |

**Cổng máy đóng phiên (ORCH tự chạy, không tin số vai báo):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm lint` (admin-web) | 0 | **0 error / 9460 warning** (giảm 3, không thêm error) |
| `pnpm typecheck` (admin-web) | 0 | sạch |
| `pnpm test` (admin-web) | 0 | **121 passed / 9 files** — không giảm |
| `pnpm --filter @ecommerce/ui lint` / `typecheck` | 0 | sạch |
| `pnpm --filter @ecommerce/ui test` | 0 | **890 passed / 100 files** (baseline 869/99; +21: EditableGrid +3, POS +18) |
| `pnpm gen:api` + `git diff --exit-code -- packages/api-client/schema.d.ts` | 0 | 82/82 path · **schema.d.ts không đổi** |
| `pnpm check:i18n` | 0 | **vi 1657 = en 1657** |
| `pnpm --filter @ecommerce/ui contrast` | 0 | sáng **14/14** · tối **28/28** cặp AA |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build completed successfully |
| `pnpm build` (root) | 1 | compile + **static 4/4** OK, rồi **EPERM symlink** `.next/standalone` — **`D-335`** (Windows), không lỗi TS/webpack |
| `pwsh -File tools/kiem-tat-ca.ps1` | 1 | **62/63 test cổng ĐẠT**; 1 HỎNG **Y1** (2 launcher gitignored) có sẵn |
| `kiem-link` / `check:mermaid` / `hooks.test.mjs` | 0 | PASS 1392 link · 2954 backtick · 214 khối/0 lỗi · 49/49 |

**Tệp đổi (so `9f1b52f`):** **21 tệp**, +2 781 / −796 — 7 tệp `packages/ui` · 10 tệp `apps/admin-web` (9 code + 2 messages) · 2 tệp registry/PH · 2 tệp docs (D-392/hàng đợi). **0** `.cs`, 0 migration, 0 `schema.d.ts`, 0 lockfile/gói, 0 e2e/test.

## 2. Chưa xong / cắt giữa

**Không cắt giữa phần code.** DoD `U2` của `ui-pipeline` §2 đạt (trừ 2 mục hạ tầng có sẵn `D-335`/`Y1`). Các việc **cố ý giao `U50-4`** (không phải dở):

- **Ảnh:** chưa sinh **4 ảnh story** `story-pat-templates-pos-{default,loading,empty,error}.png` (§7.2) và chưa rebaseline **3 ảnh route** `12/13/14` (§7.1, `D-389` cho `12` **đúng một lần**) — `qa` `U50-4` làm (harness `e2e/visual/specs-story` + `specs`; `ds`/`fe` bị deny `apps/admin-web/e2e/**`).
- **Đo:** BR-10 (mở tab p95 < 100 ms), BR-11 (1280×800 không cuộn trang), BR-06/07/15–18 (Vitest/Playwright), E2E 8 luồng, testplan + negative control, axe route/story 2 theme — `U50-4`.
- **Tài liệu (D-392 ⑤):** `ux`/`ba` sửa `10-pos` §3.3/§5.1/§6.4, `arch` sửa `01` §17.4 (vế ô nhãn `tfoot`) **cùng nhánh** trước release.
- **F6 khi có CK dòng:** ô "Chiết khấu tổng" `disabled` nên F6 không focus được (ref vẫn gắn) — đúng BR-13; `qa` ghi nhận, không coi là lỗi.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB, không cần `pg_dump`.

## 4. Quyết định mới

- **`D-392`** — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, 03/12/2026, N173): chấp nhận 5 điểm lệch/khép kín của `U50-3` (form GET mỏng thay `FilterBar`; `PosBillListTable` cùng tệp `VoidBillButton.tsx`; khoá i18n thêm ngoài §5.1 dưới `common.pos.*`; `TabsContent forceMount hidden`; `showRowNumber={false}` bỏ cả ô nhãn `tfoot`) — kèm nghĩa vụ sửa `10-pos` §3.3/§5.1/§6.4 + `01` §17.4 cùng nhánh. `check-agent-artifact.ps1 -Kind decision` = **DAT**. `reviewBefore = U50-4 + release`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `pnpm build` **EPERM** copy `.next/standalone` | người/CI | **`D-335`** — compile + static 4/4 xong; CI Linux fail-closed đo thật |
| 2 | `kiem-tat-ca.ps1` HỎNG **Y1** — 2 launcher gitignored (`ecommerce-start.ps1`, `ecommerce-run-chung.ps1`) | `ops`/người | **Có sẵn** trên cây chính (N172 §5 #2); 62/63 còn lại ĐẠT; worktree sạch tránh được |
| 3 | Ảnh `12/13/14` **chưa rebaseline** + 4 ảnh story chưa sinh | `qa` (`U50-4`) | `D-389` cho phép rebaseline `12` đúng 1 lần; ảnh ngoài §7.1 phải 0 px |
| 4 | `PosBillListTable`/`PosBillListFilters` nằm cùng `VoidBillButton.tsx` | `rev`/`arch` | **`D-392` ②** — giữ BR-01 (0 tệp mới); đề xuất tách đợt sau, **không** lập tiền lệ |
| 5 | `FilterBar` không dùng ở `pos/bill/list` (form GET mỏng) | `ux`/`rev` | **`D-392` ①** — `FilterBar` luôn render menu lưu bộ lọc; sửa `10-pos` §3.3/§6.5 |
| 6 | 5 nhóm khoá i18n thêm ngoài bảng §5.1 | `ux`/`ba` | **`D-392` ③** — additive `common.pos.*`, `vi=en` 100%; bổ sung §5.1 cùng nhánh |
| 7 | `TabsContent forceMount hidden` + bỏ ô nhãn `tfoot` khi `showRowNumber=false` | `a11y`/`rev` | **`D-392` ④/⑤** — `qa` khoá `getElementById(aria-controls) != null` cho mọi `[role=tab]`; test số ô header/body/tfoot bằng nhau |
| 8 | Flaky E2E `06-doi-trang-thai-don` | `fe`/`qa` | **Có sẵn** (N169/N172 §5 #1), không do phiên này |
| 9 | `D-365`…`D-392` chờ người duyệt lô | người | Đã ở hàng đợi xem lại |

**Chờ người** (gom một lần; kế thừa N167–N172):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-392` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Sửa checker `D-334` và Y1 launcher | **Sửa sớm để cổng tự động xanh trên cây chính** | ORCH kiểm tay | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U50-3` → chuyển sang `U50-4` (WP-50).**

- `U50-4` (loai `ui`, bước `U3 kiểm`, vai **`qa` · `a11y` · `rev`**): testplan `UI-50` (tạo ở `U50-4`) phủ 24 BR (mỗi BR ≥ 1 ca; ≥ 2 negative control có `exit`); đo **BR-10** (p95 < 100 ms), **BR-11** (1280×800); so ảnh — rebaseline **đúng 3 route** `12/13/14` + sinh **4 ảnh story** `Templates/POS`, 24 ảnh route còn lại + story cũ **0 px**; E2E 8 luồng; `a11y` axe story (sáng+tối) + 3 route + ma trận phím §4.1 + focus trap dialog; `rev` D1–D8 + `D-392`; kèm sửa tài liệu `D-392` ⑤ (`ux`/`ba`/`arch` cùng nhánh).
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-50` **XANH**.
- Đọc `docs/ui/10-pos.md` §7/§8.3, `docs/ui/01-kien-truc-ui.md` §17.4, `D-392`.

```text
Đọc `docs/nhanh/README.md`, `docs/nhanh/decisions.md`, `docs/nhanh/07-ke-hoach-trien-khai.md` §WP-50
và handover gần nhất `docs/nhanh/handover-n173.md`. Chạy baseline 6 lệnh ở `docs/nhanh/08-session-protocol.md`
§4, ghi số, rồi làm **đúng WP-50** (phiên N174). Không mở rộng phạm vi. Kết thúc bằng đo lại + handover.
```

## 7. Trạng thái nhánh

- `feat/ui-wp50-pos` — 7 commit code kể từ `9f1b52f` (`c427750` → `ac069ed`), commit docs/registry đóng phiên là commit **kế tiếp**; đã **push** `origin/feat/ui-wp50-pos` sau từng điểm xanh.
- **Không** merge `main`, **không** mở PR (PR xếp chồng mở cuối chuỗi). Chưa FF `tich-hop/ui` (việc của `U50-5` khi G6 xanh).

---

**Hàng rào agent** (phiên `N173`): `ds` **1 lượt** (75 tool, ~15,4 phút) · `fe` **5 lượt/batch** — A (3 lượt, trần 60 turn lần đầu), B (2 lượt), C (40 tool), D1 (52 tool), D2 (64 tool) · `decider` 1 lượt (37 tool). **0** ghi ngoài vùng (mọi tệp đổi thuộc `packages/ui/**`, `apps/admin-web/**`, `docs/agent*`, `agents/state/**`); **0** sửa e2e/test/schema/lockfile; 3 cảnh báo hook "thiếu khối JSON cuối" (fe-B/D1/D2 — đã có JSON, cảnh báo muộn).

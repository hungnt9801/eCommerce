# Handover N174 — WP-50 · `U50-4` (U3 kiểm: qa · a11y · rev)

- **Chuỗi:** `ui-1` · **WP:** WP-50 · **Hàng:** `U50-4` (loai `ui`, bước `U3 kiểm`, vai `qa · a11y · rev`) · **Nhánh:** `feat/ui-wp50-pos`
- **Nền:** `tich-hop/ui` = `7bc0182` · **Phiên:** N174 · **Ngày:** 03/12/2026 · **Điều kiện vào:** `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-50` XANH

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| Testplan `UI-50` phủ 24 BR + 2 bộ test mới | `qa` | `docs/tests/UI-50-testplan.md` (24/24 BR; 🟢 9 / 🔴 0 / 🟡 15); `apps/admin-web/test/ui50-pos.test.ts` **41 ca**; negative control **5** (NC-1…NC-5, đỏ→xanh thật, ghi `exit`) |
| Ảnh route + story (§7.1/§7.2) | `qa` | rebaseline đúng **3** PNG `12/13/14`; thêm **4** PNG story `story-pat-templates-pos-{default,loading,empty,error}`; story POS axe 2 theme **0/0/0/0**; ảnh story cũ **0 px** |
| Đo BR-10/BR-11/BR-22 | `qa` | **BR-10 p95 = 14,7 ms** (min 8,1 · median 14,1 · max 15,4; **0** gọi mạng, 20 lượt warm) · **BR-11** `1280×800` `scrollHeight = clientHeight = 800` · **BR-22** `1024` `gridTemplateColumns = "728px"` = **1 cột**, rail dưới |
| E2E 8 luồng | `qa` | **7 passed / 1 failed** — xanh ①②③④⑤⑦⑧; ⑥ `06-doi-trang-thai-don` **flaky có sẵn** (N169/N172); 04/07 đổi selector ngữ nghĩa theo D5-QA (không nới assertion) |
| a11y | `a11y` | `docs/reviews/UI-50-a11y.md` **VERDICT: PASS (P1=0, P2=1, P3=3)**; axe route `12/13/14` **0/0/0/0**, story POS 8 lượt **0/0/0/0**; vá A-01..A-04 cùng phiên |
| rev | `rev` | `docs/reviews/UI-50-review.md` **VERDICT: PASS (P1=0, P2=1, P3=6)**; D1–D8 + BR-01…BR-24; `schema.d.ts`/`package.json`/lockfile **0 diff** |
| Tài liệu bắt buộc `D-392` ⑤ | `ux`/`arch` | `10-pos` §3.3/§5.1 (57 khoá)/§6.4/§6.5 + BR-15/§7.1 (`D-393`); `01` §17.4 (ô nhãn `tfoot`) + §17.5 (hợp đồng `fillViewport`) |
| Sửa P1 hợp đồng | `ds`/`fe` | `AppShell.fillViewport` additive (`D-395`, default `false`, chỉ `/{business}/pos/bill`); `PosTerminal` `lg:`→`xl:` (BR-22); BR-19 vá 5 literal Việt bằng `next-intl` (`D-394`); BR-02 hai mốc ≤120/≤160 (`D-394`) |
| Sửa P1 a11y | `fe` | A-01 `InvoiceTabs`: `TabsList` chỉ còn trigger + `IconButton` đóng là sibling ngoài (`display:contents` + `order`) ⇒ axe critical→0; A-02 `--text-muted-strong` (3 chỗ); A-03 `aria-keyshortcuts` F8/F9/F10; A-04 `Escape` đóng gợi ý khách |

**Baseline N174 (6 lệnh, đo trước khi sửa):** build **0 error / 9 warning** (1:10,60) · `dotnet test` **2691 passed** (12 s) · link PASS (1 393 link · 2 962 backtick) · mermaid **214 khối / 0 lỗi** · hooks **49/49** · FE lint **0 error / 9 460 warning** · typecheck 0 · test **121 passed / 9 tệp**.

**Cổng máy đóng phiên (ORCH tự chạy):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `pnpm test` (admin-web) | 0 | **162 passed / 10 tệp** (baseline 121/9 ⇒ +41, không giảm) |
| `pnpm --filter @ecommerce/ui test` | 0 | **893 passed / 100 tệp** (baseline 869/99 ⇒ +24) |
| `pnpm typecheck` (admin-web) | 0 | sạch |
| `pnpm exec eslint .` (admin-web) | 0 | 0 error / 9 460 warning |
| `pnpm check:i18n` | 0 | **vi 1 661 = en 1 661**; 6 namespace |
| `pnpm --filter @ecommerce/ui contrast` | 0 | sáng **14/14** · tối **28/28** (WARN E5 `--danger` 3,76 có sẵn) |
| `pnpm --filter @ecommerce/ui build-storybook` | 0 | build completed |
| `check-agent-artifact -Kind review` (UI-50-review + a11y) | 0 | **DAT** — PASS, P1=0 cả hai |
| `check-agent-artifact -Kind testplan -Srs docs/ui/10-pos.md` | 1 | **HỎNG vì `D-334`** (SRS đánh BR kiểu `- **BR-01 (…).**` ⇒ regex `**BR-NN**` = 0); bù tay **24/24** BR |
| `pnpm build` (admin-web) | 1 | EPERM `.next/standalone` **`D-335`** sau `✓ Compiled successfully` + static **4/4**; `BUILD_ID = I6cYW71EcrPWmPRAHF4ck` |
| `pwsh -File tools/kiem-tat-ca.ps1` | 1 | **62/63 ĐẠT**; 1 HỎNG **Y1** có sẵn (2 launcher gitignored `ecommerce-start.ps1`, `ecommerce-run-chung.ps1`) |
| `kiem-link` / `check:mermaid` / `hooks.test.mjs` | 0 | PASS 1 393 link · 2 977 backtick · 214 khối/0 lỗi · **49/49** |
| Route visual | 1 | **63 passed / 2 failed** — 12/13/14 xanh (không rebaseline vòng 3); 2 đỏ `#18`/`#27` do **DB drift** ngoài UI-50 |
| Story visual `-g "templates-pos"` | 0 | **8 passed** (4 ảnh + 4 axe), 0 ảnh đổi |

**Tệp đổi (so `12f5c49`):** **35 tệp**, +1 780 / −52 · **0** `.cs`, 0 migration, 0 `schema.d.ts`, 0 `package.json`/`pnpm-lock.yaml`, 0 gói mới.

## 2. Chưa xong / cắt giữa

**Không cắt giữa.** Các việc **cố ý** để ngoài phiên (không phải dở):

- **E2E ⑥** `06-doi-trang-thai-don` flaky **có sẵn** (badge `Chờ/Đang xác nhận` không cập nhật trong 15 s sau `router.refresh`); retry lẻ không hợp lệ vì `globalSetup` xoá `state.json`.
- **Ảnh `#18 settings/staff` / `#27 notifications/queue`** đỏ do **DB dev tích luỹ dòng** (mask `tbody` cao hơn baseline, `D-361`/`D-370`); `git diff 7bc0182..HEAD` không chạm 2 route — **không** update ẩn.
- **a11y A-05** (P2): `ProductSearchPanel` `role="option"` bọc `<button>` (popover đóng nên chưa có số axe).
- **a11y A-06…A-08** (P3): dialog huỷ đóng khi lỗi; harness không lưu `nodeTargets`; thiếu story/ca phím thật cho `PosTerminal`.
- **rev P3** (6): nhánh lỗi `pos/bill/list` do `apiGetSafe` nuốt lỗi (có trước); `from/to` không vào `qs` (có trước); selector E2E 04/07 (D5-QA, chấp nhận); thiếu câu hướng dẫn chưa-tìm ở return (có trước); `appliedCount` bỏ `from/to`; bundle chưa đo cục bộ (`D-335`).

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB, không cần `pg_dump`.

## 4. Quyết định mới

- **`D-393`** — TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2, 03/12/2026, N174): cho `ux` sửa `10-pos` §7.1 dòng ảnh `13` (bỏ `FilterBar`) + câu BR-15 theo `D-392` ④, giữ số BR/không nới tiêu chí. `check-agent-artifact -Kind decision` = **DAT**.
- **`D-394`** — TẠM CHỐT (DEC, M2): (Q1) BR-02 hai mốc — ≤120 sau `U50-2` (lịch sử) + nghiệm thu `U50-4` `wc -l PosTerminal.tsx ≤ 160` (đo **149**); giữ đúng 7 tệp `terminal/*`, 1 effect `keydown`, không tách tệp thứ 8. (Q2) `fe` vá **5 literal Việt** có sẵn ở 2 server component POS bằng `next-intl` (3 khoá `noWarehouse.*` + `list.networkError`), `vi` nguyên văn, 0 ảnh đổi. `reviewBefore = release`.
- **`D-395`** — TẠM CHỐT (DEC, M2): `AppShell.fillViewport?: boolean` additive (default `false`) + class `ui-app-shell--fill`, chỉ bật `/{business}/pos/bill`; CSS clamp `100dvh`/`overflow:hidden` cho shell/body/main; không đụng `EditableGrid`; lùi = bỏ call site/class. `check-agent-artifact` = **DAT**.
- Kế thừa: `D-387`…`D-392`, `D-335`, `D-334`, `D-344`, `D-361`, `D-388`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan không đọc được BR kiểu `- **BR-01 (…).**` | người/`ops` | `check-agent-artifact -Kind testplan` đỏ dù phủ **24/24**; UI-49 cũng đỏ y vậy; ORCH kiểm tay |
| 2 | `pnpm build` EPERM `.next/standalone` | người/CI | **`D-335`**; compile + static 4/4 xong; CI Linux fail-closed |
| 3 | `kiem-tat-ca` HỎNG **Y1** — 2 launcher gitignored | `ops`/người | Có sẵn trên cây chính; 62/63 còn lại ĐẠT; worktree sạch tránh được |
| 4 | E2E ⑥ flaky có sẵn | `fe`/`qa` | N169/N172; không do UI-50 |
| 5 | Ảnh `#18`/`#27` DB drift | người | Cần DB tất định (`D-361`/`D-370`) hoặc rebaseline có kiểm soát |
| 6 | a11y A-05 P2 + A-06…A-08 P3 | `fe`/`qa`/`ds` | Không chặn PASS (P1=0) |
| 7 | rev P3 ×6 | `fe`/`qa` | Có trước/không chặn; xem `UI-50-review.md` |
| 8 | `D-365`…`D-395` chờ người duyệt lô | người | Đã ở `hang-doi-xem-lai.md` |

**Chờ người** (gom một lần; kế thừa N167–N173):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-395` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Sửa checker `D-334` + Y1 launcher | **Sửa sớm để cổng tự động xanh** | ORCH kiểm tay 24/24 | Dán ở phiên kế |
| 4 | Ảnh `#18`/`#27` DB drift | **DB tất định hoặc rebaseline có kiểm soát** | Không update ẩn | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U50-4` → chuyển sang `U50-5` (WP-50, `dong-wp`: F6 OPS + G6).**

- `U50-5` (loai `dong-wp`, vai `ops · ORCH`): `ops` viết tài liệu deploy UI-50 trong thư mục docs/ops (có đường lùi) + `07` §13 một dòng; ORCH chạy `pwsh -File tools/kiem-tat-ca.ps1 -DayDu` **không song song** build/test khác; xanh ⇒ commit + push nhánh WP rồi **FF** `feat/ui-wp50-pos` → `tich-hop/ui` (chỉ fast-forward; bị từ chối ⇒ `PH dodang`, không force/merge).
- Đọc `docs/ui/10-pos.md` §7/§8.3, `docs/tests/UI-50-testplan.md`, `docs/reviews/UI-50-a11y.md` + `docs/reviews/UI-50-review.md`, `D-392`…`D-395`.
- Lưu ý: `-DayDu` cần `.next/BUILD_ID` (hiện `I6cYW71EcrPWmPRAHF4ck`, mtime 05:45) và Host DLL đã build; ảnh `#18/#27` + E2E ⑥ vẫn có thể đỏ do nợ môi trường — ghi số, không ẩn.

```text
Chạy `/chay-phien-code chuoi=ui-1` — hàng kế `U50-5` (WP-50 đóng WP: F6 ops + G6 `-DayDu`,
FF nhánh `feat/ui-wp50-pos` vào `tich-hop/ui`). Không mở rộng phạm vi.
```

## 7. Trạng thái nhánh

- `feat/ui-wp50-pos` — commit cuối `fa812ac` (a11y P1 + U3 reports); các commit N174: `371cef3` (docs D-392 ⑤/D-393), `2e9e842` (testplan + BR-19 i18n), `17a50a8` (NC-4/NC-5), `2e63ec8` (BR-11/BR-22/E2E selector/ảnh), `fa812ac` (a11y P1). Đã **push** `origin/feat/ui-wp50-pos` sau từng điểm xanh.
- **Không** merge `main`, **không** mở PR. **Chưa** FF `tich-hop/ui` — việc của `U50-5` khi G6 xanh.

---

**Hàng rào agent** (phiên `N174`): `ux` 3 lượt · `arch` 3 lượt · `decider` 4 lượt · `qa` 5 lượt (batch 1, 2a, 2b, 2c, vòng 3) · `ds` 1 lượt · `fe` 3 lượt · `a11y` 2 lượt · `rev` 1 lượt (chạm trần 30 turn, chạy tiếp 1 lượt). Cảnh báo hook "ghi ngoài vùng" đều do **ghi song song** hai vai vào `docs/ui/**` hoặc `docs/nhanh/**` (arch/ux, decider/fe) — kiểm `git diff --stat` xác nhận đúng vùng từng vai; **0** ghi lọt thật. 3 cảnh báo "thiếu khối JSON cuối" (decider, a11y, fe) — báo cáo muộn, JSON đã có.

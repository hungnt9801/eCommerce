# Doc review — UI-43 «i18n `vi`/`en`: chuỗi trong shell/menu/login/home + định dạng theo locale» (vòng 2)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/03-i18n.md` + phần i18n của `docs/ui/01-kien-truc-ui.md` (§6.4.1–6.4.8, §9.3, §10.2, R9, §12 `UI-43-AQ1…AQ4`) |
| Ngày · vòng | 29/11/2026 · **vòng 2** (vòng 1 = DOC-CHANGES: P1=0, P2=6, P3=6 — xem "Đóng phát hiện vòng 1") |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc (tập trung) | `03-i18n.md:1-60` (header + BR), `:84-93` (§2.2), `:186-192` (§3.5), `:300-420` (§5.2–§8 + Phụ lục A) · `01-kien-truc-ui.md:89-100` (§3.3), `:232-246` (§6.1), `:316-396` (§6.4.3–6.4.8), `:501-540` (§9.3 + §10), `:598-606` (R9), `:624-630` (§12 `AQ1–AQ4`). Không đọc lại toàn văn (theo yêu cầu vòng 2). |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1, 3 lỗi cấu trúc (**N/A**: `docs/ui/*` dùng khung 7 mục `ui-pipeline` §4) · `check-agent-artifact.ps1 -Kind docreview` → exit 0 · `kiem-link-tai-lieu.ps1` → **PASS** (0 chết) · `check:mermaid` → **N/A** (0 khối Mermaid) |

Bằng chứng đồ thị (vòng 2; code 0 đổi — `git status` không có tệp `apps/**`/`packages/ui/**`): `graph: codegraph_explore "format.ts qty money dateOnly menu.ts MENU Sidebar Topbar"` → 28 ký hiệu/3 tệp; `MENU` `menu.ts:19` (8 nhóm/20 mục), `dateOnly` `format.ts:71` (13 caller), `Sidebar` client được `AdminLayout` render — khớp `Read`/`rg` vòng 2.

## Đã kiểm (vòng 2 — tập trung 6 P2 + 6 P3 vòng 1)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | `grep '20 tệp'/'23 tệp'/'6 luồng'` trên 2 tệp; đọc BR-05/BR-08/§6.2 | **0 P1/P2 mới**; 1 P3 còn (01:98, 01:627) |
| D2 chéo tài liệu / D-xx | đọc `03:12`, `03:403`, `01:528-532`; `D-329` dòng gốc; `grep next-intl/dayjs` | **P2-2 đã đóng**: dẫn đúng `next-intl 4.16.2`/`dayjs 1.11.23`, không hỏi lại bản ghim |
| D3 cơ chế thực thi | chạy 3 lệnh BR-01; `rg -nP` BR-07; `packages/ui/vitest.config.ts` `include` | P2-3/5/6 đóng — (1)(2) exit 0, (3) E2E chưa chạy; 1 P3 (BR-01 lệnh 1 thiếu base ref) |
| D4 lệnh/SQL chạy được | `grep -P` → lỗi đúng cảnh báo; `rg -nP` → 0; `rg next-intl` → 0 | **P2-5 đã đóng**; **0 khối `sql`** |
| D5 tên/test/tệp có thật | `ls apps/admin-web/e2e/tests` = 8 spec; `grep '6 luồng'` = 0; `ls packages/ui/src/lib` | **P2-4 đã đóng** ("8 luồng") |
| D6 nhãn tin cậy | đối chiếu số tự chạy: 23 import; `§5.3` `1.000`/`1,000`; 27 ảnh; 8 nhóm/20 mục | **0 P1/P2**; 1 P3 (01:98/627) |
| D7 14 luật + khung | 7 mục `ui-pipeline` §4; BR-01…BR-14 liên tục; §7 ảnh; §8 Q1–Q3 | **0 phát hiện** |

**Số đo vòng 2 (tự chạy, không tin lời):**

- `grep -rn '6 luồng' docs/ui/03-i18n.md docs/ui/01-kien-truc-ui.md` → **0** (BR-01 nay "**8** luồng"); `ls apps/admin-web/e2e/tests` = **8** spec `01…08`.
- `grep -rn '20 tệp\|23 tệp'` → **không còn "20 tệp"**. "23 tệp" còn ở: (a) `03:52` (BR-08), `03:358` (§6.2), `01:381` (§6.4.6) — **đúng chuẩn** "23 import · 1 dashboard · 22 còn"; (b) `01:98` (§3.3) + `01:627` (AQ1) — còn câu cũ (P3 #1).
- BR-01: (1) `git diff --diff-filter=DR --name-only -- 'apps/admin-web/app'` → **rỗng, exit 0**; (2) `git diff --exit-code -- apps/admin-web/e2e/tests apps/admin-web/e2e/support` → **rỗng, exit 0**; (3) E2E 8 luồng → **chưa chạy** (cần app + DB; vai đọc không chạy Playwright).
- BR-07: `rg -nP '[\x{00C0}-\x{1EF9}]' packages/ui/src …` (loại comment) → **0** dòng; `rg -n 'next-intl|useTranslations|useLocale' packages/ui/src` → **0**; `grep -P` → `character value in \x{} or \o{} is too large` (đúng cảnh báo `01` §6.4.5).
- `packages/ui/vitest.config.ts` `include: ["src/**/*.test.{ts,tsx}"]` ⇒ tệp mới `packages/ui/src/lib/format.test.ts` (BR-05) **sẽ được `pnpm --filter @ecommerce/ui test` chạy**; `ls packages/ui/src/lib` = `cn.ts`/`theme.ts`/2 test (chưa có `format.ts`/`format.test.ts` — hợp đồng `U43-2`).
- `menu.ts` vẫn **8 nhóm/20 mục**, `enabled:false` = 3 (`:28,:29,:37`); `git status` = 0 tệp code đổi.

## Đóng phát hiện vòng 1

| # vòng 1 | Trạng thái | Mức lúc đó | Bằng chứng vòng 2 |
|---|---|---|---|
| 1 — 23/20/22 tệp | **đã đóng** ở vị trí chuẩn; còn vết tóm tắt tại `01:98`/`01:627` | P2 | `03:52` "23 import; chỉ dashboard đổi; **22 còn lại**"; `03:358` + `01:381` "**22** tệp còn lại"; vết còn lại xếp P3 #1 |
| 2 — bản ghim `D-329` | **đã đóng** | P2 | `03:12` "Bản ghim gói đã có (`D-329`)"; `03:403` Q2 "đã có (`D-329`: 4.16.2 / 1.11.23) — chỉ xác nhận/thu hẹp"; `01:528-532` cùng nội dung, "không ghim lại 2 gói" |
| 3 — BR-01 kiểm route-path | **đã đóng** | P2 | `03:45` thay `git diff` cả nội dung bằng 3 lệnh; (1)(2) chạy **exit 0**; còn P3 #2 (thiếu base ref) |
| 4 — "6 luồng" | **đã đóng** | P2 | `03:45` "chạy **8** luồng E2E"; `grep '6 luồng'` = **0**; `e2e/tests` = 8 |
| 5 — BR-07 `grep -P` | **đã đóng** | P2 | `03:51` dùng `rg -nP` + cảnh báo `grep -P` không chạy; chạy thật = **0** |
| 6 — test `en` | **đã đóng** | P2 | `03:49` "tệp MỚI `packages/ui/src/lib/format.test.ts`"; `03:52` `test/format.test.ts` **bất biến**; vitest `include` khớp |
| 7 — `1,250` | **đã đóng** | P3 | `03:321` "vi `1.000` · en `1,000`" + nguồn `format.test.ts:16-18` (dòng 16: `qty(1000)="1.000"`) |
| 8 — dòng dẫn vào `01` | **đã đóng** | P3 | `03:416` = §6.4 `:263` · §9.3 `:501` · §10.2 `:547` · R9 `:602` (grep xác nhận); `03:353` §7.1 `:429`; `03:56` §6.1 `:246`; `03:191` §6.4.3 `:318-320`; §3.5 dùng §6.4.1 |
| 9 — `01` §6.4.3 "cần bổ sung khoá" | **đã đóng** | P3 | `01:338` "khoá **đã có** trong §3.3 (`common.meta`)" |
| 10 — `cn.ts`/`theme.ts` | **đã đóng** | P3 | `01:351` "`cn.ts` + `theme.ts` (+ `cn.test.ts`/`theme.test.ts`)" |
| 11 — BR-09 "script" | **đã đóng** | P3 | `03:53` bỏ "script", dùng so ảnh/diff + cảnh báo `check-i18n.mjs` **không** so nội dung chuỗi |
| 12 — M-22 | **đã đóng** | P3 | `03:88` "`00:231` còn ghi 'chưa kiểm' — đo N129 ra 8/20; cập nhật `00` khi tiện" (không còn tự nhận "đã kiểm") |

## Phát hiện (vòng 2)

| # | Mức | Nhóm D | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|---|
| 1 | P3 | D1, D6 | `01:98` (§3.3), `01:627` (§12 UI-43-AQ1) | Còn câu tóm tắt "**23 tệp gọi không sửa**" (§3.3) và "**0 sửa điểm gọi**" (AQ1) — trái với bản chuẩn vừa vá (BR-08/§6.2/`01` §6.4.6: 23 import, **1** dashboard truyền `locale`, **22** giữ 1 tham số). Là câu *lý do/hệ quả*, không phải hợp đồng, nên **không chặn** thi công; nhưng đọc rời sẽ thấy 23 vs 22. | §3.3 → "23 tệp gọi **không phải sửa** (chỉ dashboard **thêm** `locale`; 22 giữ 1 tham số)"; AQ1 → "(a) chỉ **1** điểm gọi (dashboard) đổi, 22 + test giữ nguyên" |
| 2 | P3 | D3 | `03:45` (BR-01, lệnh 1) | `git diff --diff-filter=DR --name-only -- 'apps/admin-web/app'` **không có base ref** ⇒ so working-tree với index; sau commit thì luôn rỗng dù WP xoá/đổi route (chốt thật là E2E 8 luồng, vẫn phủ). Trên cây hiện tại chạy **rỗng/exit 0** (đúng). | Thêm mốc so (`origin/tich-hop/ui...HEAD` hoặc SHA gốc WP), hoặc ghi "chạy **trước** commit `U43-2`" |

**P1: 0 · P2: 0 · P3: 2.** 6 P2 vòng 1 đã đóng ở đúng vị trí chuẩn (BR-08/§6.2/`01` §6.4.6/§10.2/BR-01/BR-05/BR-07); 2 P3 còn lại là câu tóm tắt/lệnh kiểm phụ, **không** khiến người làm theo ra code sai hay phá cam kết ảnh/E2E.

## Không kiểm được (vòng 2)

- **BR-01 lệnh (3) — E2E 8 luồng:** **chưa chạy** (cần `next dev` + DB/seed; vai đọc không chạy Playwright) ⇒ chưa xác nhận "xanh không sửa test". Hai lệnh git (1)(2) đã chạy thật, exit 0.
- **`Intl` runtime `en-US`/`en-GB`:** `node` bị hook `guard-shell` chặn ⇒ `1,000` (en) chỉ đối chiếu quy ước + `format.test.ts:16` (`1.000` vi), **chưa đo** bằng `Intl` runtime.
- **`npm view`** (peer/gzip `next-intl`/`dayjs`): vẫn bị chặn ⇒ chưa xác nhận peer; không thuộc phạm vi lần vá này.
- **D4/SQL:** 2 tệp **0 khối `sql`** ⇒ không có gì chạy `psql … BEGIN; … ROLLBACK;`.
- **`check-feature-doc.ps1 -WP14`:** N/A như vòng 1 (khung feature 16 mục ≠ `docs/ui/*` khung 7 mục).

## Vòng trước

Bảng "Đóng phát hiện vòng 1" ở trên là bảng vòng trước (cột 2 = **Trạng thái**, đúng mẫu `docreview.md`); 12/12 phát hiện vòng 1 đã đóng, không có phát hiện còn mở nào chép sang bảng "Phát hiện" trừ 2 P3 mới ở trên.

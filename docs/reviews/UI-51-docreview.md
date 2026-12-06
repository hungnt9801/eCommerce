# Doc review — UI-51 «README nền tảng UI + §18 quản trị UI + đề xuất sửa `04` §1»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/README.md` (338 dòng) · `docs/ui/01-kien-truc-ui.md` (§18 + các mục §2, §4.2, §5.3, §7.3, §9.2, §10.1; đối chiếu §4–§12 cũ) · `docs/inbox/UI-51-de-xuat-04.md` (62 dòng) |
| Ngày · vòng | 03/12/2026 · **vòng 2 — sau vá** (vòng 1 `DOC-CHANGES`: 5 P2 + 4 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, phiên N176, hàng `U51-1`, nhánh `feat/ui-wp51-quan-tri`) |
| Đã đọc | README 1–338 (đọc lại §2.3, §5.2–§5.3); inbox 1–62 (đọc lại §3); `01` 529–553, 1752–1922 (toàn bộ §18 + §9.2), đối chiếu §1–§12; đo lại code/CSS: `globals.css`, `Button|Input|Card|Checkbox`, `theme.ts`, `tokens.css`, `theme.css`, 2 `eslint.config.mjs`, `FilterBar`, các filter form, `scopes.json`, `bang-phien-ui-1.md` |
| Máy | `check-agent-artifact.ps1 -Kind docreview` → **exit 0**; `kiem-link-tai-lieu.ps1` → **PASS** (1 456 link · 3 023 backtick, 0 chết); `check-feature-doc.ps1 -WP14` → exit 1 (3 LOI, **không áp dụng** `docs/ui/**`); `node --test .claude/hooks/test/hooks.test.mjs` → **chưa chạy: hook chặn** (shell vai `docrev` = `read+psql-rollback`, không có `test`) |
| Bằng chứng đồ thị | `graph: codegraph_explore "Button buttonVariants Input Card resolveTheme DARK_THEME_ENABLED"` → `theme.ts:17` (`DARK_THEME_ENABLED=false`), `Button.tsx:21-41` (variant `secondary` mặc định), `Input.tsx:14-27` (server-safe), `Card.tsx:18-38` (`padding` md/flush). Khớp các sửa của vòng 2 |

## Vòng trước — 9 phát hiện vòng 1

> Cột 2 là **trạng thái** (không phải `Mức`) để `check-agent-artifact.ps1` chỉ đếm mức ở bảng "Phát hiện".

| # vòng 1 | Trạng thái | Mức lúc đó | Vị trí | Bằng chứng đóng |
|---|---|---|---|---|
| P2-1 | **ĐÓNG** | P2 | §18.2 | Dòng 1802–1804 + bước 2 dòng 1809 ghi **7** select controlled, thêm `TemplateTable.tsx:190,206,222`; khớp 16 GET + 7 controlled = 23 select thật (đã kiểm các form GET) |
| P2-2 | **ĐÓNG** | P2 | §18.2 | Cổng dòng 1811 đổi thành "**số vi phạm ESLint** của L1–L5 = 0 (miễn trừ đã mã hoá)"; dòng 1816–1818 ghi raw kỳ vọng 0 button / 0 hex / 8 input / 16 select; R46 dòng 1891 đồng bộ |
| P2-3 | **ĐÓNG** | P2 | README §2.3 + `01` §18.4/§18.7 | README dòng 99–102 và `01` dòng 1861–1864 nêu **hai** việc (import `theme.css` + flip `DARK_THEME_ENABLED`), làm ở `U51-3` sau `.nh-card` migrate theo AQ1(a); §18.7 dòng 1906–1908 đồng bộ |
| P2-4 | **ĐÓNG** | P2 | §9.2 | Bảng dòng 534–539 + câu 551–552 đã theo đo N176: btn 25–51, primary 43–51 `--action-primary #047857` (D-356), input 54–69, table 71–95, card 98–102, tabular 104–106; ghi rõ 118–122 là `@media print`; §2 dòng 47 đổi 71–95 |
| P2-5 | **ĐÓNG** | P2 | §18.3 | Bảng dòng 1837–1839 nêu hình học thật (padding/viền/bóng, token nền/viền **bằng nhau**), dòng 1849–1854 bỏ giả định "0 ảnh", thêm `UI-51-AQ5` (i)/(ii) |
| P3-6 | **ĐÓNG** | P3 | §9.2/§18.3 | `.nh-input` sửa thành **6** tệp (dòng 547, 1838) |
| P3-7 | **ĐÓNG** | P3 | README §2.3/§5.2/§5.3 | Dòng 97, 328, 335–337 ghi "toàn bộ `.nh-*` (U51-2; `.nh-card` có thể tới U51-3 theo AQ1(a))" — hết mâu thuẫn với §18.3/§18.4/§18.7 |
| P3-8 | **ĐÓNG** | P3 | inbox §3 | Thêm dòng 12: Test `6 luồng` → **8 luồng** (`01–08`), đúng `e2e/tests/01…08`; bỏ Test khỏi danh sách "đã khớp" |
| P3-9 | **ĐÓNG** | P3 | `01` §8/§18.5 | §8 dòng 503–504 thành "**đã có**, `D-361`, đo N176 = 21 981 B"; §18.5 dòng 1881 dùng `tools/kiem-ngan-sach-bundle.ps1` (`D-361`), bỏ "(nếu đã có)" |

## Đã kiểm (vòng 2)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đối chiếu 9 mục đã vá với bảng §9.2/§18.2/§18.3; soát cặp "miễn trừ ↔ cổng", "token nền/viền ↔ R49", "qa/fe ↔ phân vai" | 3 P3 mới (dưới), 0 mâu thuẫn chặn |
| D2 chéo tài liệu / code / D-xx | `README` ↔ `01` §18 ↔ inbox ↔ `package.json`/CSS/`scopes.json`/`bang-phien`; `D-356`, `D-361`, `D-344` | 2 P3 mới (P3-1, P3-3) + 1 P3 (P3-2) |
| D3 cơ chế thực thi | Theme tối: import `theme.css` + flip cờ đã có người/thứ tự; cổng ESLint thay raw; 7 select controlled đủ danh sách | 0 phát hiện chặn; 1 P3 phân vai |
| D4 SQL / lệnh chạy được | 3 tệp **không có** khối `sql`; lệnh `rg` trong tài liệu đã chạy khớp (10/13/23·46/4/0; 7 GET+7 controlled); `pnpm` chưa chạy do hook | 0 phát hiện D4 |
| D5 test/probe/tệp có thật | `TemplateTable.tsx:190,206,222`, 6 form GET, `e2e/visual/specs/03-axe.spec.ts`, `tools/kiem-ngan-sach-bundle.ps1` (21 981 B), `theme.ts:17`, `format.ts`, `check-i18n.mjs` | 0 phát hiện D5 |
| D6 nhãn tin cậy | "đo N176" có lệnh; 9 460 warning có `handover-n174`; `04b = DOC-OK` có `UI-44b-docreview.md`; tệp bundle "đã có" đúng | 0 phát hiện D6 |
| D7 14 quy tắc + đối chiếu Nhanh | Ngưỡng 200 KB/AA có số; Mermaid (lần trước 214/0); không SQL/DTO; AQ1–AQ5 có khuyến nghị + `needs` | 0 phát hiện D7 |

## Phát hiện (vòng 2 — không chặn)

| # | Mức | Vị trí | Vấn đề | Vì sao gây lỗi khi làm theo | Đề nghị |
|---|---|---|---|---|---|
| 1 | P3 | `01` §18.4 dòng 1864; đối chiếu §18.1 dòng 1773, README §5.2 dòng 329, `bang-phien-ui-1.md` dòng 136, `.claude/scopes.json` | Ghi "Ai làm: `qa`/`fe` ở `U51-3`", nhưng hàng `U51-3` chỉ có `qa · a11y · rev`; `qa` chỉ được ghi `test/**`, `apps/admin-web/e2e/**`, `apps/admin-web/test/**`, `packages/ui/test/**` — **không** có `apps/admin-web/app/globals.css` / `packages/ui/src/lib/theme.ts`; `a11y`/`rev` cũng không; chỉ `fe` ghi `apps/admin-web/**` + `packages/ui/**`. | Nếu `qa` làm đúng câu này sẽ bị hook vùng ghi chặn; nếu ORCH không bổ sung `fe` thì bước bật tối của `U51-3` không chạy được (ma trận tối bị chặn). | ORCH bổ sung `fe` vào hàng `U51-3` (hoặc giao rõ `ds`/`fe`), ghi "qa migrate selector; fe nạp `theme.css` + flip cờ"; sửa §18.1/§18.4 cho khớp. |
| 2 | P3 | `01` §18.6 dòng 1894 (R49) | R49 vẫn ghi "`.nh-card` → `Card` **đổi nền/viền** ⇒ ảnh lệch", trong khi §18.3 dòng 1839 và §9.2 dòng 538 đã chốt token nền/viền **bằng nhau**; khác biệt thật là padding 16px + `--shadow-sm`. | Người đọc R49 hiểu sai nguyên nhân (tưởng đổi màu) và dễ rebaseline theo hướng sai thay vì bù hình học/đưa vào danh sách AQ5. | Sửa R49: "khác hình học (padding `--space-4` + `--shadow-sm`)" và dẫn `UI-51-AQ5` (i)/(ii). |
| 3 | P3 | `01` §18.3/§18.4/§18.7; README §2.3; `UI-51-AQ1`(b) | Toàn bộ cơ chế bật tối đặt điều kiện "sau khi `.nh-card` migrate theo `AQ1(a)`"; nếu DEC chọn `AQ1(b)` (giữ `.nh-card` tới `U51-n`), `U51-3` **không** bật được tối (`.nh-*` light-only) ⇒ ma trận "27 route × tối" bị chặn, nhưng tài liệu chưa ghi đường xử lý cho nhánh (b). | Chỉ thành lỗi khi DEC chốt (b); khi đó `U51-3` không đạt điều kiện xanh tối mà không có ngoại lệ/hoãn được ghi trước. | Thêm một câu ở §18.4/§18.8: "nếu `AQ1=(b)`: hoãn audit tối tới `U51-n` hoặc tách `.nh-card` khỏi điều kiện bật tối"; khuyến nghị vẫn (a). |

## Đã xác nhận đúng (vòng 2)

| # | Điểm đã kiểm | Bằng chứng |
|---|---|---|
| 1 | `UI-51-AQ5` không tự quyết thay người | §18.8 dòng 1920 có đủ 2 lựa chọn (i)/(ii), **khuyến nghị (i)**, **Cần `DEC`**; §18.3 dòng 1849–1851 chỉ nêu "chọn một — AQ5", bước 4/§18.7 dùng câu điều kiện "nếu chọn (ii)" |
| 2 | Cổng ESLint khớp miễn trừ + R46 | Bảng L2/L3 (dòng 1793–1794) giữ miễn trừ hidden/checkbox GET/select GET; raw kỳ vọng 0 button/0 hex/8 input/16 select (1816–1818); R46 (1891) dùng "số vi phạm ESLint = 0" |
| 3 | Mốc `theme.css`/`.nh-card` giữa README và `01` | README 97–102, 335–337 ↔ `01` 1831, 1861–1864, 1906–1908 cùng nói: import `theme.css` + flip cờ ở `U51-3`, sau `.nh-card` migrate theo AQ1(a); không còn câu "bật sau U51-2" vô điều kiện |
| 4 | Danh sách chuyển `.nh-*` | §9.2 + §18.3: btn `secondary`/`primary` (padding 14→12), input padding 10→12 + `--border-strong`, card padding 0→16 + shadow, token nền/viền bằng nhau — khớp CSS (`Button.css:35-37,80-85`, `Input.css:5-14`, `Card.css:4-12`) |
| 5 | `file:dòng` §9.2 | `rg -n '^\.nh-|^\.tabular|^@media print' apps/admin-web/app/globals.css` → 25/43/54/71/98/104/112; bảng 534–539 + câu 551–552 + §2 dòng 47 khớp; 118–122 đúng là rule in |
| 6 | Token `D-356` | `tokens.css:44` `--action-primary=var(--nh-green-900)`; `--nh-green-900:#047857`; `--nh-green-600:#059669`; bảng §9.2 dòng 535 đúng |
| 7 | Inbox đối chiếu mới | Dòng 35 thêm Test 6→8 luồng; `pnpm-lock.yaml` 0 `react-query/nuqs/recharts/tiptap/dayjs/shadcn`; 2 tệp test Recharts; lock `next 15.5.28`/`react 19.3.1` |
| 8 | Phạm vi phiên | `git status --porcelain` chỉ 3 tệp tài liệu + `agents/state/phien-ui-1.json` + `docs/agents/bang-phien-ui-1.md` (PH) + `docs/reviews/UI-51-docreview.md` ⇒ **0 tệp code đổi** |

## Không kiểm được

- **`node --test .claude/hooks/test/hooks.test.mjs`:** hook `guard-shell.mjs` chặn — vai `docrev` có `shell: read+psql-rollback`, không có `test` (khác ghi chú "read/test" của ORCH). Cần ORCH chạy hoặc nới scope.
- **`pnpm lint/typecheck/test/build`, Playwright/axe/visual:** chưa chạy (vai chỉ đọc; bước code thuộc `U51-2…U51-4`).
- **`check-feature-doc.ps1 -WP14`:** exit 1 do khuôn 16 mục chỉ áp `docs/features/**`; 3 tệp là quản trị/kiến trúc UI.

## Kết luận

- **0 P1 · 0 P2 · 3 P3 (không chặn) ⇒ `DOC-OK`.**
- 9/9 phát hiện vòng 1 đã đóng đúng vị trí, có bằng chứng đo lại; không phát sinh mâu thuẫn chặn. `UI-51-AQ5` đúng khuôn (2 lựa chọn + khuyến nghị + `DEC`), không tự quyết; cổng ESLint mới khớp bảng miễn trừ và R46; mốc `theme.css`/`.nh-card` giữa README và `01` khớp nhau (theo AQ1(a)).
- 3 P3 còn lại là phân vai `qa/fe` ở `U51-3` (cần ORCH thêm `fe`), câu R49 còn nói "đổi nền/viền", và nhánh `AQ1(b)` chưa có đường hoãn audit tối — không chặn `U51-2`; nên vá cùng lúc với cập nhật bảng phiên.

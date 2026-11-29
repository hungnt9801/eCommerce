# Doc review — UI-42 «Token v2: tầng gốc → ngữ nghĩa, thang chữ, mật độ, theme tối» (vòng 3)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/02-token.md` |
| Ngày · vòng | 29/11/2026 · vòng 3 (vòng 2 = DOC-OK, P1=0, P2=0, P3=4) |
| Lý do vòng 3 | **vá P1 dark `--badge-count-bg-aa`** (commit `48ae82e`, `U42-3`): `ux` sửa **3 chỗ** để khớp code — §3.10 **bảng** (hàng `--badge-count-bg-aa` sáng `#0A6FD9`/tối `#93C5FD`, cặp `--badge-count-fg` trên nền **9.90**), §3.10 **khối `theme.css`** (`--badge-count-bg-aa: var(--nh-blue-300);`), §6 **hàng badge** (`-bg-aa` sáng `#0A6FD9`/tối `#93C5FD`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng **1–582** (toàn văn, bản vòng 3) + `packages/ui/src/tokens/{tokens,theme}.css`, `packages/ui/scripts/check-contrast.mjs`, `packages/ui/src/tokens/tokens.test.ts`, `docs/tests/UI-42-testplan.md` §6, `decisions.md` `D-344`/`D-346` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1, "KHONG DAT - 3 loi" (**không áp dụng**: công cụ đòi mẫu feature 16 mục; `docs/ui/*` dùng khung 7 mục `ui-pipeline` §4 — y hệt vòng 1/2) · `check-agent-artifact.ps1 -Kind docreview` → exit 0 |
| Tiêu chí vòng 3 | (a) 9.90 tự tính lại · (b) khớp `theme.css` nguyên văn · (c) cặp mới trong `check-contrast.mjs` · (d) ca test thật · (e) §7 = 3 route / `expectedSnapshotChanges=3` · (f) không mâu thuẫn §3.10/§6/§8/BR-08 · (g) rà "0 thiếu" |

Bằng chứng đồ thị (bắt buộc): `graph: codegraph_explore "badge-count-bg-aa badge count story semantics dark theme tokens consumer"` → `Tokens.stories.tsx:166` tiêu thụ `<Pill bg="--badge-count-bg-aa" fg="--badge-count-fg" />` (chỉ trong story); `theme.ts:17` `DARK_THEME_ENABLED=false`. `grep -rn "badge-count-bg-aa" packages apps` → **chỉ** `check-contrast.mjs:120`, `theme.css:44`, `tokens.css:92`, `Tokens.stories.tsx:166`, `tokens.test.ts:210-211` (+ CSS build tĩnh của storybook) ⇒ **không** route nào của `apps/admin-web` tiêu thụ ⇒ theme sáng **0 pixel**, khớp §7 dòng 542. Con số hex (9.90/4.90/1.23) là **giá trị**, không phải ký hiệu code — tính lại bằng `awk` WCAG độc lập, không tin số tài liệu.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đọc toàn văn; rà mọi kết luận "đạt/0/duy nhất/cấm"; đối chiếu §3.10 bảng ↔ §3.10 khối `theme.css` ↔ §6 hàng badge ↔ §3.3 (sáng) ↔ §2.1 E4 ↔ §8 | **0 phát hiện mới** về badge: dark `--badge-count-bg-aa` = `#93C5FD` nhất quán ở §3.10 bảng (dòng 362), §3.10 khối (dòng 403), §6 (dòng 493), `theme.css:44`; sáng `#0A6FD9` nhất quán §3.10/§6/§2.1 E4/`tokens.css:92` (`--nh-blue-700`). "0 thiếu" còn (xem #2) |
| D2 chéo tài liệu / code / D-xx | `Read` `theme.css` + `tokens.css`; so nguyên văn khối §3.10 ↔ `theme.css:10-46`; đọc `D-344`/`D-346` dòng gốc; đối chiếu `check-contrast.mjs` + testplan | **0 phát hiện mới**. Mapping `theme.css` khớp §3.10 **từng dòng** (kể cả `--badge-count-bg-aa: var(--nh-blue-300)`); `tokens.css` sáng khớp §3.3; `D-346` "KHÔNG SỬA ĐẶC TẢ" chỉ cấm đổi **§7/BR-14** (chống re-baseline 19 ảnh, mục "Loại (b)"), **không** cấm vá badge vào §3.10/§6 — việc đồng bộ code→doc đúng CLAUDE.md §6, §7 vẫn nguyên 3 route. 1 P3 còn (#4, `D-344` "21 legacy") |
| D3 cơ chế thực thi | chạy lại 2 lệnh BR-01 + lệnh BR-17 trong tài liệu; kiểm cặp mới trong gate | **0 phát hiện**. BR-01: `awk …/tokens.css` = **0**, `grep …/theme.css` = **0**; BR-17: `grep -REn 'data-theme="dark"' apps/admin-web` = **0**. Cổng `check-contrast.mjs` `DARK_PAIRS` có **28** cặp, gồm `["--badge-count-fg","--badge-count-bg-aa",4.5]` (dòng 120) — đúng cơ chế BR-08 |
| D4 lệnh/SQL chạy được | tài liệu **0 khối `sql`**; 2 khối `bash` (BR-01/BR-17) chạy thật | **0 phát hiện SQL**; 2 khối bash in `0` đúng tài liệu. Tự tính lại WCAG (`awk`, công thức `(L1+0.05)/(L2+0.05)`): `#0F172A` trên `#93C5FD` = **9.90006** (khớp 9.90, d=0.00); đối chứng sáng `#fff` trên `#0A6FD9` = **4.89667** (khớp E4 4.90) ⇒ công thức + số badge **đúng**. 1 P3 còn (#1, "≈1.15") |
| D5 tên/test/tệp có thật | mở `tokens.test.ts`, `check-contrast.mjs`, `theme.css`; `codegraph_explore` + grep nơi tiêu thụ | **0 phát hiện mới**. `tokens.test.ts:210-212` khẳng định thật `--badge-count-bg-aa: var(--nh-blue-300)`; `check-contrast.mjs:120` cặp thật; `theme.css:44` đúng; `Tokens.stories.tsx:166` khớp lời khai. 1 P3 còn (#3, chú thích M-16 dòng 260) |
| D6 nhãn tin cậy | đối chiếu mọi "0 ngoại lệ"/"9.90"/"đạt" với số đo | "**0 ngoại lệ**" AA §3.10 **đúng** sau khi thêm hàng badge (9.90 ≥ 4.5, tính lại); nhãn ✅/🔶 trung thực. "**0 thiếu**" còn sai nghĩa đen (#2) |
| D7 14 luật + khung | khung 7 mục `ui-pipeline` §4 + §8; BR-01…BR-17 liên tục; §7 ảnh; NFR; Mermaid | **0 phát hiện**. BR-01…BR-17 liên tục (17, "Số BR: 17" đúng); mỗi BR có grep/script/so ảnh; **§7 đúng 3 route** (list · `[id]` · `settings/staff`, dòng 535-537) + `expectedSnapshotChanges` = 3 (dòng 548); `--badge-count-bg-aa` nằm trong danh sách "mới, chưa tiêu thụ ⇒ 0 px" (dòng 542); **0 khối Mermaid** ⇒ `check:mermaid` N/A |

**Đối chiếu 3 chỗ `ux` sửa — kết quả: khớp code (bắt buộc vòng 3):**

- **§3.10 bảng (dòng 362):** hàng `--badge-count-bg-aa` · sáng `#0A6FD9` · tối `#93C5FD` · "`--badge-count-fg` (#0F172A) trên nền: **9.90**". Tính lại `#0F172A` trên `#93C5FD` = **9.90006** ⇒ số đúng; `--badge-count-fg` tối = `--nh-slate-900` = `#0F172A` (theme.css:43) đúng; tối `--nh-blue-300` = `#93C5FD` (tokens.css:13) đúng.
- **§3.10 khối `theme.css` (dòng 403):** `--badge-count-bg-aa: var(--nh-blue-300);` — **khớp nguyên văn** `theme.css:44`.
- **§6 hàng badge (dòng 493):** `--badge-count-bg` / `-fg` / `-bg-aa` · sáng `#0C83FF` / `#fff` / `#0A6FD9` · tối `#60A5FA` / `#0F172A` / `#93C5FD` — đúng `tokens.css:91-92` + `theme.css:43-44`.

**Cặp mới có trong cổng bắt buộc:** `check-contrast.mjs:120` `["--badge-count-fg","--badge-count-bg-aa",4.5]` trong `DARK_PAIRS` (28 cặp) ⇒ cặp badge AA chặn cổng nếu tụt < 4.5; `--badge-count-fg` trên `--badge-count-bg` (dòng 119) tính lại `#0F172A`/`#60A5FA` = **7.02** ≥ 4.5.

**Test thật:** `tokens.test.ts:210-212` (`it("ánh xạ badge-count-bg-aa tối sang blue-300 (BR-08, 0 ngoại lệ)")` → `expect(themeCss).toContain("--badge-count-bg-aa: var(--nh-blue-300)")`) — có thật.

**Không hồi quy:** §7 vẫn **đúng 3 route** ảnh sáng (`expectedSnapshotChanges` = 3); badge AA là token mới chưa gán vào route nào ⇒ **0 pixel sáng**; §8 "Không còn câu mở" giữ nguyên; header/BR-01…BR-17 không đổi.

## Phát hiện

| # | Mức | Nhóm D | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|---|
| 1 | P3 | D4, D6 | §4.2 (dòng 449) | Số minh hoạ "`.nh-btn`/`.nh-input`/`thead th` nền `#fff` + chữ `--text` `#E2E8F0` ≈ **1.15**" — tính lại WCAG = **1.23** (lệch +0.08). Có "≈" nên không đổi kết luận (cả hai đều vi phạm nặng). **Còn từ vòng 2** | Ghi "≈ **1.23**" (hoặc bỏ con số, giữ "≈ 1.2") |
| 2 | P3 | D1, D6 | §3.10 (dòng 336, 367) | Câu "Bảng này phủ **từng** token ngữ nghĩa ở §3.3 (**0 thiếu**)" không đúng nghĩa đen: bảng nay có hàng `--badge-count-bg-aa` nhưng **thiếu** hàng riêng cho `--badge-count-bg`/`-fg`, `--action-danger*`, `--surface-overlay`, `--surface-row-hover`, `--text-muted-strong`, `--text-inverse`, `--text-disabled`, `--brand`, alias…; mapping đầy đủ nằm ở khối `theme.css` ngay dưới (mọi cặp tính lại đều ≥ 4.5 / ≥ 3, `check-contrast.mjs` 28 cặp). **Còn từ vòng 2** | Đổi thành "bảng phủ mọi cặp **chữ/nền + UI** cần đo; mapping đầy đủ ở khối `theme.css` dưới" — để `ds` không đọc bảng như danh sách đóng token |
| 3 | P3 | D5 | §3.3 (dòng 260) | Chú thích M-16 "Badges:66, promotion:222,225, TemplateTable:183" gán cả 2 biến thể vàng cho mọi điểm: thực tế `Badges:66`/`TemplateTable:183` dùng `#fff7ed` (biến thể 1), chỉ `promotion:225` dùng `#FEFCE8` (biến thể 2). **Còn từ vòng 2** | Ghi rõ điểm nào dùng biến thể nào — không đổi kết luận "giữ cả 2 biến thể" |
| 4 | P3 | D2 | BR-03 (dòng 66-69), §3.1 (dòng 170) ↔ `decisions.md` `D-344` (dòng 364) | `D-344` Q4 ghi "**21** legacy alias", trong khi `globals.css:10-29` và tài liệu liệt kê/đếm đúng **20**. Tài liệu **đúng**; chỉ `D-344` lệch. **Còn từ vòng 2 (thuộc DEC, không sửa tài liệu)** | `decider`/ORCH đính chính `D-344` (21 → 20) khi có cửa sổ DEC; **không** sửa `docs/ui/02-token.md` |

**P1 còn lại: 0. P2 còn lại: 0.** 4 P3 ở trên đều là số minh hoạ / câu mô tả / con số trong văn bản (không phải hợp đồng giá trị token), **không** chặn thi công; phần badge vòng này **đúng và khớp code**.

## Không kiểm được

- **D4/SQL:** tài liệu **không có khối `sql`** ⇒ không có gì để chạy `psql BEGIN…ROLLBACK`. Hai khối `bash` (BR-01/BR-17) là lệnh grep/awk — **đã chạy thật**, in `0`.
- **`check-feature-doc.ps1 -WP14`:** 3 LOI cấu trúc (`## 0.`…`## 15.`, BR ở §1, mục "Đối chiếu mô hình Nhanh"). Công cụ dành cho tài liệu feature 16 mục; `docs/ui/*` dùng khung 7 mục `ui-pipeline` §4 ⇒ **không áp dụng**, không tính P1 (y hệt vòng 1/2).
- **Theme tối/compact bằng mắt:** kiểm bằng **tính tương phản** (tính lại từng cặp có sửa) + đọc token + nơi tiêu thụ; kiểm trực quan ảnh để `qa`/`a11y` ở `U42-3` (testplan §5/§6 đã ghi 28/28 tối PASS).
- **Ghi chú ngoài phạm vi (không tính P cho tài liệu này):** `docs/tests/UI-42-testplan.md` §6 ghi cặp **trước vá** `#0F172A` trên `#0A6FD9` = **3.5:1**; tính lại = **3.65:1** (d≈0.15). Thuộc tệp testplan, không phải `02-token.md` — ghi để QA/ORCH biết.

## Vòng trước (vòng 2 — trạng thái đóng)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 ("≈ 1.15" nên là 1.23, §4.2) | còn — đã chép lên bảng Phát hiện (#1) | P3 |
| 2 ("0 thiếu" sai nghĩa đen, §3.10) | còn — đã chép lên bảng Phát hiện (#2) | P3 |
| 3 (chú thích M-16 gán sai điểm, §3.3) | còn — đã chép lên bảng Phát hiện (#3) | P3 |
| 4 (`D-344` "21 legacy" vs 20 thật — DEC lệch, tài liệu đúng) | còn — đã chép lên bảng Phát hiện (#4) | P3 |

Vòng 1 (2 P2 + 5 P3) đã đóng ở vòng 2; vòng 3 **không phát sinh** P1/P2 mới, chỉ xác nhận 3 chỗ vá badge khớp code.

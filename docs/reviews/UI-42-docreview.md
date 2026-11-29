# Doc review — UI-42 «Token v2: tầng gốc → ngữ nghĩa, thang chữ, mật độ, theme tối» (vòng 2)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/02-token.md` |
| Ngày · vòng | 29/11/2026 · vòng 2 (vòng 1 = DOC-OK, P1=0, P2=2, P3=5) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–580 (toàn văn, bản vòng 2) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1, "KHONG DAT - 3 loi" (**không áp dụng**: công cụ đòi mẫu feature 16 mục; `docs/ui/*` dùng khung 7 mục `ui-pipeline` §4 — y hệt vòng 1) · `kiem-link-tai-lieu.ps1` → PASS · `check-agent-artifact.ps1 -Kind docreview` → exit 0 |
| Tiêu chí vòng 2 | áp `D-344` (Q1–Q5 + P2-#1/#2), vá 2 P2 + 5 P3 vòng 1, không hồi quy |

Bằng chứng đồ thị (bắt buộc): `graph: codegraph_explore "CareForm SegmentForm StaffForm PermissionMatrix customer list page customer detail page staff settings page var(--brand) var(--surface) var(--surface-alt)"` → luồng render `CustomerDetailPage → CareForm/SegmentForm` và `StaffSettingsPage → StaffForm/PermissionMatrix`; xác nhận 4 component chỉ render ở 2 trang, khớp 3 route §7. Ca thử token (giá trị hex, không phải ký hiệu code): `graph` không áp dụng — tính bằng `awk` WCAG 2.1 độc lập (không tin số tài liệu) + `grep`/`Read` nguyên văn `globals.css` và các điểm tiêu thụ.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đọc toàn văn; grep mọi "cấm/không được/phải/duy nhất"; đối chiếu §3.10 (tối) ↔ §2.1 (sáng) ↔ §4.2 ↔ §4.3 ↔ §7 ↔ §8 | 0 phát hiện mới. `D-344` Q1=(a) giữ `#059669` (nợ AA) ở §3.3/§2.1/§6 nhất quán; Q2=(b) `--link` không-chữ ↔ `--link-text` chữ nhất quán (§2.1 E3/§3.3/§6/§8); Q5=(a) "KHÔNG thêm `--radius-md/lg`" chỉ xuất hiện ở dạng cấm (§3.6, §8) |
| D2 chéo tài liệu / code / D-xx | `Read` `apps/admin-web/app/globals.css` (1–152); đối chiếu 20 token legacy BR-03 với `:root` `:10-29`; đọc dòng gốc `D-344`; đối chiếu `D-329` | 1 phát hiện (#4, P3): `D-344` ghi "21 legacy alias" trong khi `globals.css` có đúng **20** và tài liệu liệt kê đúng 20 — tài liệu **đúng**, DEC cần đính chính. 20/20 token legacy khớp literal y hệt; `--nh-yellow-300 #FDE047` + `--nh-yellow-950 #422006` đúng `D-344` P2-#2 |
| D3 cơ chế thực thi | chạy thử 2 lệnh BR-01 + lệnh BR-17; rà từng BR "kiểm bằng gì" | 0 phát hiện. BR-01: `awk …/tokens.css` + `grep …/theme.css` chạy thật, in `0` (tệp đang rỗng — sẽ đo đúng khi `ds` điền); BR-17: `grep -REn 'data-theme="dark"' apps/admin-web` = **0**; BR-03/04/05/09/14 dựa so ảnh + "chưa tiêu thụ ⇒ 0 px"; BR-08 script WCAG |
| D4 số liệu chạy được | tự tính **50** tỉ lệ WCAG 2.1 bằng `awk` (WCAG `(L1+0.05)/(L2+0.05)`); so từng số tài liệu | 0 phát hiện ở cặp trọng yếu. **49/50 khớp tuyệt đối** (d≤0.02), gồm `#FDE047` trên `#422006` = **11.06** (khớp, d=0.00). 1 lệch: `#E2E8F0` trên `#fff` = **1.23** vs tài liệu "≈ 1.15" (xem #1, P3). **0 khối SQL** ⇒ không có gì để chạy `psql` |
| D5 tên/test/tệp có thật | `codegraph_explore` + `grep -rn` các `file:dòng`; kiểm `PermissionMatrix:94,111`, `CareForm:109`, `SegmentForm:132`, `StaffForm:131`, `list:126`, `[id]:108,289,356` | 1 phát hiện (#3, P3): dẫn chứng M-16 ở §3.3 gán sai chỗ. 9/9 điểm `var(--brand)`/`var(--surface)`/`var(--surface-alt)` **đúng nguyên văn** (riêng `PermissionMatrix:111` là `var(--surface-alt, transparent)` — có fallback, không đổi kết luận "đang trong suốt") |
| D6 nhãn tin cậy | đối chiếu mọi ✅/"0 thiếu"/"0 ngoại lệ" với số đo; rà `file:dòng` | 2 phát hiện (#1, #2 — P3). "0 ngoại lệ" AA §3.10 **đúng** (tính lại); "0 thiếu" phủ token **chưa đúng theo nghĩa đen** (xem #2). Các tuyên bố "chưa xác minh peer `vite`" trung thực |
| D7 14 luật chất lượng + khung | 7 mục `ui-pipeline` §4 (§1 BR · §2 Đối chiếu Nhanh · §3 Giải phẫu · §4 Hành vi · §5 Nội dung · §6 API · §7 Ảnh) + §8; BR-01…BR-17 liên tục, mỗi BR có cơ chế | 0 phát hiện. BR-01..BR-17 liên tục (17, tuyên bố "Số BR: 17" đúng); mọi BR kiểm được bằng grep/script/so ảnh; NFR có ngưỡng số + cách đo; mục không áp dụng có lý do (§4 token không có hành vi, §5 không có chuỗi); **0 khối Mermaid** ⇒ `check:mermaid` N/A |

**Đối chiếu `D-344` (bắt buộc vòng 2) — kết quả:**

- **Q1=(a):** §3.3 `--action-primary: var(--nh-green-600)` = `#059669` + chữ trắng, ghi nợ AA 3.77; (b)/(c) chuyển `U44-n` — §2.1 E1, §8 Q1. Khớp.
- **Q2=(b):** §3.3 `--link-text: var(--nh-blue-700)` `#0A6FD9` cho **chữ**, `--link` chỉ accent không-chữ; §2.1 E3, §6, §8 Q2. Khớp.
- **Q3=(a):** `[data-theme="dark"]` `--action-primary #047857` / hover `#065F46` / active `#064E3B` — theme.css §3.10 + 3 hàng bảng + §6 + §8 Q3. Khớp.
- **Q4=(a):** 2 tầng `--nh-*` + ngữ nghĩa; **20** legacy alias trỏ primitive; không `--color-*` — §3.1/§3.2/§3.3/§8 Q4. Khớp (xem #4 về con số trong `D-344`).
- **Q5=(a):** chỉ `--radius-sm:6px`/`--radius:8px`/`--radius-full`; **không** `--radius-md/lg` — §3.6/§8 Q5. Khớp.
- **§8:** Q1–Q5 ghi **`D-344`**; `AQ3/AQ8/AQ9` ghi **`D-329` (xác nhận bởi `D-344`)**; **không** còn câu "Đã có D-329" cho Q1–Q5 (grep = 0 khớp). Khớp.

**Hai P2 vòng 1 — đã đóng:**

- **P2-#1 (theme tối vs `.nh-*`):** header dòng 14–15, §1.1 mục 4, §4.2 (3 luật + lý do + cách kiểm), §6 dòng 474, **BR-17** — đủ: tối **chỉ** `packages/ui`; `.nh-*` light-only tới `WP-51`; **KHÔNG** bật `data-theme="dark"` app-wide; `ThemeProvider` cờ tối mặc định TẮT (app luôn `light`); `theme.css` vẫn khai đủ `[data-theme="dark"]` cho Storybook. Lý do khớp hardcode thật: `.nh-btn-primary` `color:#fff` (`globals.css:64-67`) + `--success` tối `#34D399` → **1.92**; tab `color:#fff` + `--brand` `#60A5FA` → **2.54**; `.nh-btn`/`.nh-input`/`thead th` `background:#fff` (`:54,81,104`) + `--text` `#E2E8F0` → **1.23**. BR-17 chạy được, hiện **0** tệp đặt cờ tối.
- **P2-#2 (`--warning-soft-2` thiếu ở tối):** §3.2 có `--nh-yellow-300 #FDE047` + `--nh-yellow-950 #422006`; §3.3 giữ cả 2 biến thể vàng; `[data-theme="dark"]` có `--warning-soft-2: var(--nh-yellow-950)` + `--warning-on-soft-2: var(--nh-yellow-300)`; §3.10 có **1 dòng** (chữ `#FDE047` trên nền `#422006`). **Tự tính lại = 11.06** (khớp tuyệt đối, d=0.00).

**5 P3 vòng 1 — đã đóng:** (#3 cũ) số dòng `globals.css` đúng hiện tại — `:9-30`, `:29,41`, `:50,76`, `:110`, `:133-151`, `:54,67,81,104`, `:53,79,105,111` đều khớp tệp thật; (#4 cũ) BR-04 = §7 = **9 điểm** (7 `--brand` + 1 `--surface` + 1 `--surface-alt`), khớp thực tế; (#5 cũ) `--primary-active`/`--success-active` đã tách khỏi nhóm legacy literal, ghi rõ "M-14 **MỚI** (không có trong globals.css)"; (#6 cũ) BR-01 dùng 2 lệnh cụ thể **chạy được**, in `0`; (#7 cũ) §4.3 mới: `--border-strong` là ràng buộc `WP-44`, **`WP-42` không đổi `.nh-input`** (0 pixel), đính chính lập luận 1.4.11.

**Không hồi quy:** §7 vẫn **đúng 3 route** ảnh đổi (list · `[id]` · `settings/staff`), `expectedSnapshotChanges` = 3; không token mới nào bị tiêu thụ làm đổi pixel sáng (`--nh-yellow-*` chỉ dùng trong `theme.css`); bảng §3.10 tối **0 cặp chữ < 4.5** (thấp nhất `--text-muted` trên `--surface-alt` = 4.88; `--border-strong` 3.07 ≥ 3 cho UI) — đã tính lại từng dòng có sửa.

## Phát hiện

| # | Mức | Nhóm D | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|---|
| 1 | P3 | D4, D6 | §4.2 (dòng 447) | Số minh hoạ "`.nh-btn`/`.nh-input`/`thead th` nền `#fff` + chữ `--text` `#E2E8F0` ≈ **1.15**" — tính lại WCAG = **1.23** (lệch +0.08). Có dấu "≈" nên không đổi kết luận (cả hai đều vi phạm nặng), nhưng là số chưa đo đúng | Ghi "≈ **1.23**" (hoặc bỏ con số, giữ "≈ 1.2") |
| 2 | P3 | D6 | §3.10 (dòng 335, 366) | Câu "Bảng này phủ **từng** token ngữ nghĩa ở §3.3 (**0 thiếu**)" không đúng theo nghĩa đen: bảng thiếu dòng cho `--action-danger*`, `--surface-overlay`, `--surface-row-hover`, `--text-muted-strong`, `--text-inverse`, `--text-disabled`, `--badge-count-*`, `--brand` và các alias. Các token này **có** trong khối `theme.css` ngay dưới (tính lại đều ≥ 4.5 / ≥ 3) nên không có lỗ hổng thật | Đổi thành "bảng phủ mọi cặp **chữ/nền và UI** cần đo; mapping đầy đủ ở khối `theme.css` dưới" — để `ds` không đọc bảng như danh sách đóng token |
| 3 | P3 | D5 | §3.3 (dòng 260) | Chú thích M-16 "Badges:66, promotion:222,225, TemplateTable:183" gán cả 2 biến thể vàng cho mọi điểm: thực tế `Badges:66` và `TemplateTable:183` dùng `#fff7ed` (biến thể 1), chỉ `promotion:225` dùng `#FEFCE8` (biến thể 2); chữ ở các điểm là `var(--warning)` `#F58646`, **không** phải `#854D0E`; còn `TreeBuilder:399` cũng dùng `#fff7ed` nhưng không được liệt kê | Ghi rõ điểm nào dùng biến thể nào (`promotion:225` = `#FEFCE8`; `Badges:66`/`TemplateTable:183`/`TreeBuilder:399` = `#FFF7ED`) — không đổi kết luận "giữ cả 2 biến thể" |
| 4 | P3 | D2 | BR-03 (dòng 66-69), §3.1 (dòng 170) ↔ `decisions.md` `D-344` | `D-344` Q4 ghi "**21** legacy alias", trong khi `globals.css:10-29` có đúng **20** token legacy và tài liệu liệt kê/đếm đúng **20**. Tài liệu **đúng**; chỉ `D-344` lệch | ORCH/`decider` đính chính `D-344` (21 → 20) khi có cửa sổ DEC; **không** sửa `docs/ui/02-token.md` |

**P1 còn lại: 0. P2 còn lại: 0.** 4 P3 ở trên không đổi hành vi thi công (đều là số minh hoạ / câu mô tả / con số trong văn bản, không phải hợp đồng giá trị token). Cả 2 P2 và 5 P3 vòng 1 đã đóng.

## Không kiểm được

- **D4/SQL:** tài liệu không có khối `sql`/`powershell`/`bash` SQL nào ⇒ không có gì để chạy `psql BEGIN…ROLLBACK`. Hai khối `bash` của BR-01/BR-17 là lệnh grep — **đã chạy thật** (in `0`).
- **`check-feature-doc.ps1 -WP14`:** 3 LOI cấu trúc (`## 0.`…`## 15.`, BR ở §1, mục "Đối chiếu mô hình Nhanh"). Công cụ dành cho tài liệu feature 16 mục; `docs/ui/*` dùng khung 7 mục `ui-pipeline` §4 ⇒ **không áp dụng**, không tính P1. DoD = `check-agent-artifact -Kind docreview` + `kiem-link-tai-lieu.ps1` + 0 tệp code.
- **Theme tối/compact bằng mắt:** chưa có Storybook/ảnh (thuộc `U42-3`, theo `D-329`); chỉ kiểm bằng **tính tương phản** (đã làm 50 cặp) + đọc token. Kiểm trực quan để `qa`/`a11y` ở U3.

## Vòng trước (vòng 1 — trạng thái đóng)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (theme tối vs `.nh-*`, 1.92/2.54/1.15) | đã đóng — §4.2 + BR-17 + header/§1/§6; lệnh BR-17 chạy = 0 | P2 |
| 2 (`--warning-soft-2` thiếu ở tối) | đã đóng — 2 primitive vàng + mapping tối + hàng §3.10; tính lại 11.06 khớp | P2 |
| 3 (số dòng `globals.css` lệch +1) | đã đóng — mọi `file:dòng` khớp tệp hiện tại | P3 |
| 4 ("7 điểm" → 9 điểm) | đã đóng — BR-04 và §7 ghi 9 điểm | P3 |
| 5 (gộp `--primary-active`/`--success-active` vào legacy) | đã đóng — tách "M-14 MỚI" | P3 |
| 6 (BR-01 placeholder, chưa chạy được) | đã đóng — 2 lệnh cụ thể, chạy in 0 | P3 |
| 7 (phạm vi `--border-strong` đọc như việc WP-42) | đã đóng — §4.3: thuộc `WP-44`, WP-42 không đổi `.nh-input` | P3 |

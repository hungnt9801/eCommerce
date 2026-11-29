# Doc review — «UI-44» «Primitive: nhập liệu, hiển thị, lớp phủ (shadcn/Radix)»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/04-primitive.md` |
| Ngày · vòng | 29/11/2026 · vòng 2 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–767 (toàn văn, 2 lượt) |
| Máy | `check-feature-doc.ps1 -WP14` → không áp dụng (tài liệu UI, không phải feature 16 mục); `check-agent-artifact.ps1 -Kind docreview` → exit 0 |
| Vòng 1 | kết luận `DOC-CHANGES` — 3 P1 · 3 P2 · 6 P3; đối chiếu đóng/mở ở mục **Vòng trước** cuối tệp |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | grep toàn văn ràng buộc cấm của BR-02/BR-03/BR-13/BR-24 rồi đối chiếu thân §3/§3.5/§5.1/§6 | **1** P3 (câu "aria-label là prop rời" vs DatePicker `labels.ariaLabel`) |
| D2 chéo tài liệu / code / D-xx | đối chiếu `02` §2.1/§3.10/§4.3/§6, `03` §5.3/§6.1, `01` §4.2/§4.5/§6.4.5, `00-kiem-ke` §3–§6, `D-329`/`D-344`/`D-348`…`D-354` | **3** P3 (thứ tự tông↔tỉ lệ §3.5; whitelist `--badge-count-bg` vs D-352; Tailwind thiếu `D-xx`) — 0 P1/P2 |
| D3 cơ chế thực thi | 24 BR "phải/không được" → cái gì đỏ; đọc lại BR-13 3 tầng | **1** P3 (tầng (i) nêu "provider mật độ" không tồn tại) |
| D4 SQL / lệnh chạy được | chạy lại mọi lệnh §1.4/BR-15/BR-23 trên cây hiện tại (Git Bash); không có khối `sql` | **0** phát hiện (BR-23 trả `0` tức thời; `find primitives` = 0 không treo; `rg` Unicode chạy) |
| D5 test/probe/tệp có thật | `codegraph_explore` + Read `tokens.test.ts:182-187`, `tokens.css:142-150`, `preview.tsx:1-70`, `theme.ts:38`, `globals.css` | **1** P3 (`DensityProvider` không tồn tại) — mọi `file:dòng` khác có thật |
| D6 nhãn tin cậy | rà nhãn "đề xuất — chưa đo"; đối chiếu số tương phản `02` §2.1/§3.10 | 0 phát hiện (nhãn "chưa đo" trung thực; số tương phản khớp `02` trừ thứ tự tông đã nêu ở D2) |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14; mục "Đối chiếu Nhanh" §2 + §2.1; BR-03 khớp D-348; Tabs 38/34 khớp D-354 | 0 phát hiện (BR-03 cấm đúng 11 alias D-348; Tabs = `calc(var(--control-h)+2px)` = 38/34) |

`graph: codegraph_explore "withDensityAndLocale resolveDensity DensityProvider preview.tsx tokens.test compact density"` → **`DensityProvider` KHÔNG có trong index**; cơ chế mật độ thật = decorator `withDensityAndLocale` (`preview.tsx:11-22`) đặt `data-density` lên `<html>` + `resolveDensity` (`theme.ts:38`); `tokens.test.ts:182-187` khẳng định `[data-density="compact"]` chứa `--row-h:40px`/`--control-h:32px`; `tokens.css:148-150` khớp.

## Phát hiện (vòng 2)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 13 | P3 | §3.5 (dòng 481) | Thứ tự **tông ↔ tỉ lệ** sai so `02`: `02` §2.1 gán `success 7.29 · danger 7.60 · warning 6.68 · warning2 6.62 · info 8.01 · primary 7.67`; §3.10 tối `success 7.58 · danger 7.37 · warning 8.85 · warning2 11.06 · info 8.36 · primary 7.74`. Tài liệu lại xếp nhãn `success/warning/warning2/danger/…` trên dãy số của `02` ⇒ đọc theo vị trí ra `warning=7.60`, `warning2=6.68`, `danger=6.62` (và tối `warning=7.37`, `warning2=8.85`, `danger=11.06`). Toàn bộ ≥ 4.5 nên không đổi hành vi. | Sắp lại nhãn tông cho khớp dãy số nguồn (danger=7.60, warning=6.68, warning2=6.62 · tối danger=7.37, warning=8.85, warning2=11.06), hoặc sắp lại dãy số theo thứ tự nhãn. |
| 14 | P3 | BR-13 (i) (dòng 150) | "test jsdom … khi bọc trong **provider mật độ**" — `DensityProvider` **không tồn tại** (codegraph: not in index); cơ chế mật độ là decorator Storybook + `data-density` trên `<html>` (`preview.tsx:16-17`, `layout.tsx:44`) hoặc wrapper `<div data-density="compact">` (`Tokens.stories.tsx:274,277`). | Đổi thành "dựng wrapper `<div data-density="compact">`" hoặc "đặt `document.documentElement[data-density]`"; bỏ chữ "provider". |
| 15 | P3 | §3.1 (dòng 257-258) | Câu "Nếu `arch`/`ds` sau này bổ sung Tailwind … cũng hợp lệ (D2)" thiếu yêu cầu **`D-xx` mới** mà `D-350` ① đặt ra ("nếu sau này thêm ⇒ phải ánh xạ token + `D-xx` mới"). | Thêm "… hợp lệ **và cần một `D-xx` mới**". |
| 16 | P3 | §3.1 whitelist (dòng 266) | Whitelist BR-03 có `--badge-count-bg` (bản **không** `-aa`) trong khi `D-352` ⑥ cấm dùng trong primitive (`CountBadge` chỉ `--badge-count-bg-aa`); người đọc whitelist có thể dùng nhầm. | Gỡ `--badge-count-bg` khỏi whitelist (hoặc ghi rõ "chỉ `-aa` cho `CountBadge`"; `-bg` không dùng). |
| 17 | P3 | §5.1 (dòng 558–560) vs bảng §5.1 (574) / §6.1 (665) | Câu "thuộc tính ARIA của một instance (`aria-label`) … là prop **rời**" mâu thuẫn với DatePicker `labels: { ariaLabel, prevMonth, nextMonth }` (đặt ARIA trong `labels`). `D-353` có liệt kê `{ariaLabel,prevMonth,nextMonth}` như ví dụ `labels`, nên cần phân biệt rõ. | Ghi rõ "`labels.ariaLabel` của DatePicker là bộ nhãn phức hợp (theo `D-353`), khác `aria-label` của một instance đơn". |

## Không kiểm được

- **D4/SQL:** tài liệu không có khối `sql`. Các lệnh `bash` §1.4/BR-15/BR-23 đã chạy lại trên cây hiện tại (Git Bash). `packages/ui/src/primitives/` **chưa tồn tại** ở `U44-1` ⇒ `find`/`rg` trả `0`/lỗi "not found" (không treo, đúng như §1.4 ghi); BR-23 grep trả `0` tức thời.
- **Cổng `pwsh -File tools/kiem-link-tai-doc.ps1`:** hook `docrev` (chỉ đọc) chặn lệnh `pwsh`; ORCH đã chạy **PASS**. Docrev kiểm tay: mọi tệp tài liệu được trỏ (`02/01/03/00-kiem-ke`, `01-khao-sat-nhanh-vn`, `04-web-admin-nextjs`, `nextjs-admin-rules`/`ui-pipeline/SKILL.md`, `bang-phien-ui-1.md`) đều **tồn tại** — không có forward-reference chết.
- **Axe / tương phản chạy thật:** chưa có mã primitive (`U44-2/U44-3` chưa làm) nên chưa chạy được `jest-axe`/`addon-a11y`; các tỉ lệ đã đối chiếu `02` (khớp, trừ thứ tự tông #13).

## Vòng trước (vòng 1 — `DOC-CHANGES`)

| # vòng 1 | Trạng thái | Mức lúc đó | Vị trí · vấn đề vòng 1 | Kết quả vòng 2 |
|---|---|---|---|---|
| 1 | đã đóng | P1 | §3.2.3/§3.2.6/§3.4/§3.5: viền `invalid` dùng `--danger` nhưng BR-03 cấm ⇒ cổng đỏ | BR-03 thu hẹp theo `D-348` (cấm 11 alias mỏng); `--danger` là token ngữ nghĩa công khai cho viền lỗi (sáng 3.76 / tối 5.29); BR-03 grep không còn đếm `danger` |
| 2 | đã đóng | P1 | §3.3.7: Toast viền theo `--success/--danger/--warning/--info` (alias cấm) ⇒ BR-03 đỏ | `D-348`: dải nhấn trái `--<tone>` là **trang trí** (không tính 1.4.11); trạng thái qua icon `-on-soft`/`-soft` + chữ `--text` |
| 3 | đã đóng | P1 | §3.3.1: Tooltip nền `--surface-topbar` + chữ `--text-inverse` ⇒ tối ≈ 1.05:1, hỏng BR-12 | Đổi sang chữ `--topbar-text` trên `--surface-topbar` (sáng 14.21 / tối 15.19); ghi rõ "không dùng `--text-inverse`" |
| 4 | đã đóng | P2 | BR-13: test jsdom đọc chiều cao control (jsdom không layout) | BR-13 viết lại 3 tầng: (i) thuộc tính, (ii) đọc `tokens.css` (`tokens.test.ts:182-187` có thật), (iii) Playwright `boundingBox().height`. Còn P3 #14 về chữ "provider mật độ" |
| 5 | đã đóng | P2 | §8 Q5/§3.2.15: tab 36px trái `D-329` (38px) | Chốt 38px comfortable / 34 compact = `calc(var(--control-h)+2px)` theo `D-354` (§2, §3.2.15, §8 Q5) |
| 6 | đã đóng | P2 | BR-23: `grep -R` không loại `node_modules` ⇒ treo > 2 phút | Thêm `--exclude-dir=node_modules/.next/dist/coverage -I`; chạy lại trả `0` tức thời |
| 7 | đã đóng | P3 | §3.2.10: "5 tông" nhưng liệt kê 6 tỉ lệ | Đã sửa "6 tông". Còn P3 #13 về **thứ tự** tông↔tỉ lệ |
| 8 | đã đóng | P3 | §3.1: "hằng hình học dưới 4px" liệt kê icon 16/20px | Đã tách nhóm "kích thước icon (thành phần)" khỏi "khoảng cách ≥ 4px đọc `--space-*`" |
| 9 | đã đóng | P3 | BR-09: "8 lớp phủ" nhưng trap chỉ 7 | Đã sửa "9 lớp phủ, 7 trap" |
| 10 | đã đóng | P3 | §1.4: thiếu câu "chạy sau `U44-2/U44-3`" | Đã thêm (dòng 88–89) |
| 11 | đã đóng | P3 | §1.2: vá nợ gán nhầm Select→P-03, Radio→A-13, DropdownMenu→P-07 | Đã sửa 3 dòng thành "hỗ trợ"/"`P-07` là `Dialog`, không phải menu" |
| 12 | đã đóng | P3 | §5.1/§6.1 lệch hình thức nhãn (prop rời vs object `labels` của `03` §6.1) | Chốt object `labels` theo `D-353` (BR-15/BR-24/§5.1/§6.1). Còn P3 #17 về `labels.ariaLabel` của DatePicker |

**VERDICT: DOC-OK** — 0 P1, 0 P2; 5 P3 không chặn (đã liệt kê để sửa khi tiện).

# Doc review — «UI-44» «Token T0 (`02`) + Primitive T1 (`04`) — kiểm lại sau vá S1–S7»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/02-token.md` (671 dòng) · `docs/ui/04-primitive.md` (811 dòng) |
| Ngày · vòng | 29/11/2026 · vòng 3 — **kiểm lại lần cuối sau vá** (hàng `U44-v1`, N138) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | toàn văn vòng 3 (`02`: 1–671 · `04`: 1–811) + Grep đối chiếu 9 mục vá + ref; tính lại `awk` (WCAG 2.1) |
| Máy | hook `docrev` chặn `pwsh`/`npm` ⇒ ORCH chạy `check-agent-artifact.ps1 -Kind docreview`, `kiem-link-tai-lieu.ps1`, `check:mermaid` |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep lại `--surface-alt` §3.3/§2/§6/§3.10/§7 ↔ BR-04; `warning2` §6 ↔ §3.3/theme.css; Q3 ↔ BR-11 | 0 phát hiện (BR-04 nay `#F1F5F9`/`var(--nh-slate-100)` từ S3) |
| D2 chéo tài liệu / code / D-xx | so 04 §3.5 ↔ 02 §2.1/§3.10 bằng `awk`: 17.85 / 16.64 / 4.76 / 4.76 / 7.06-6.92 / 7.74 / 6.03 **khớp**; `--surface-alt` = `#F1F5F9` khớp §3.3/§6/§3.10/§7 | 0 phát hiện |
| D3 cơ chế thực thi | BR-25 có guard `el && getComputedStyle(el)` cho story không có `.ui-btn`; BR-01/02/03/20/23 chạy | 0 phát hiện |
| D4 SQL / lệnh chạy được | không có khối `sql`; lệnh Git Bash: `stories`=**24**, `tests`=**24**, `var(--nh-`=**0**, alias=**0**, `z-index` thô=**0**, deep-import=**0**, hex ngoài tokens=**0** | 0 phát hiện |
| D5 test/probe/tệp có thật | ref `globals.css` đúng: `tokens.css` 156/`theme.css` 46/`globals.css` 130; `.tabular:104-106`; `#fff:114`; `border:32,58,100`; print `:112-130`; §2 `:87-89`/`:87-88`/`:29`/`:55`/`:19-20`; `grep '101-103'` = **0** | 0 phát hiện |
| D6 nhãn tin cậy | §3.10 có hàng `--text-muted-strong` = **9.85/12.02/8.43** (tính lại đúng); §6 tách `warning2 = yellow-300` | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | "Số BR" 18/28; header `D-356`; §2.1 E1; ảnh thật 29 route + 42 `story-prim-*` + 5 token | 0 phát hiện |

`graph: codegraph_explore "withDensityAndLocale preview tokens.css Button ui-btn resolveDensity tokens.test"` → `withDensityAndLocale` (`preview.tsx:11-22`), `resolveDensity` (`theme.ts:38`), `Button` dùng class `ui-btn`/`ui-btn--primary`. Không có `DensityProvider`.

`grep` kiểm chốt (đã chạy, kỳ vọng 0): `(^|[^0-9])(14\.68|11\.73|4\.83|3\.22|6\.04|6\.87|6\.64|5\.17|17\.74|1\.28)` trên 2 tài liệu = **0**; `101-103` = **0**; `104-106` có **2** chỗ.

## Phát hiện

Không còn phát hiện P1/P2/P3 — 9 mục `ux` đã vá đều đóng (xem **Vòng trước**).

## Không kiểm được

- **Axe / Playwright chạy thật:** hook `docrev` chặn `pwsh`/`npm` → ORCH chạy; tỉ lệ tương phản do docrev tính lại bằng `awk` (WCAG 2.1).
- **Cổng máy:** ORCH chạy `check-agent-artifact.ps1 -Kind docreview`, `kiem-link-tai-lieu.ps1`, `check:mermaid`.
- **Khối `sql`:** không có.

## Vòng trước (các mục đã vá — tất cả **đã đóng**)

| Mục | Trạng thái | Bằng chứng |
|---|---|---|
| P2-1 (04 §3.5 số trước S3) | đã đóng | ghost `--text/--surface-app` = **16.64**, separator `--border/--surface` = **1.23**; các số còn lại khớp 02 |
| P2-2 (02 `--surface-alt`) | đã đóng | §2 dòng 134/147 = `var(--nh-slate-100)` `#F1F5F9` + "S3 đổi"; **BR-04 = `#F1F5F9` (`var(--nh-slate-100)` từ S3)** |
| P3-3 (Q3 "khai ngoại lệ") | đã đóng | Q3 "Đề xuất" = **(b) `#047857`** (5.48) |
| P3-4 (`#4B5563`, "giữ màu gốc") | đã đóng | `--text-muted-strong:#475569`; "nút chính đã đổi màu, không còn cam kết 0 pixel" |
| P3-5 (refs globals.css / "đang rỗng") | đã đóng | header bỏ "đang rỗng"; `.tabular:104-106` (2 chỗ); `#fff:114`; `border:32,58,100`; print `:112-130`; §2 `:87-89`/`:87-88`/`:29`/`:55`/`:19-20` |
| P3-6 (§3.10 thiếu hàng) | đã đóng | có hàng `--text-muted-strong` = 9.85/12.02/8.43 |
| P3-7 (`--border` 1.28) | đã đóng | 02 §4.3 = **1.23**; 04 §3.5 = **1.23** |
| P3-8 (`warning2` bậc 400) | đã đóng | §6 = "`warning2 = yellow-300`" |
| P3-9 (BR-25 `.ui-btn` null) | đã đóng | BR-25 = "story **có** `.ui-btn` (guard `el && getComputedStyle(el)`)" |

**VERDICT: DOC-OK** — 0 P1 · 0 P2 · 0 P3. S1–S7 khớp biên bản `U44-n`/`D-356`; không còn mâu thuẫn D1/D2; cổng máy còn lại do ORCH chạy.

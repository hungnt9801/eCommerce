# Doc review — UI-52-bundle «Đặc tả tối ưu ngân sách bundle 9 route danh sách (< 200 KiB First Load JS, Linux)»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/12-bundle.md` |
| Ngày · vòng | 04/12/2026 · vòng 2 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–451 (toàn văn, bản vòng 2) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1 (3 LOI) — **không áp** cho đặc tả UI (xem «Không kiểm được») |
| Đồ thị | `codegraph_explore "CommandPalette DataTable ColumnChooser Form FormItem Sidebar radix-ui import css package exports"` → xác nhận `CommandPalette.tsx:25` body lazy, `CommandPalette.tsx:107-123` Dialog eager, `ColumnChooser.tsx:125` Popover, `DataTable.tsx:30` import + `:788` render ColumnChooser, `Sidebar.tsx:19` CSS, `Form.tsx:30` CSS |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đọc toàn văn vòng 2; đối chiếu ký hiệu đòn A–F giữa §1.1, §3.5, §3.6, BR-11; đối chiếu bảng §3.6 (byte ↔ KiB) và ghi chú cuối bảng | 0 phát hiện mở (P3 #4, #5, #11 vòng 1 đã đóng) |
| D2 chéo tài liệu / code / `D-xx` | Đọc lại `D-361`, `D-410`, `D-411`, `D-412`; `01` §8.1 B1–B5, `07` BR-05/16/18, `11` BR-04/05; chạy lệnh BR-04 thật trên `apps/admin-web` | 0 phát hiện mở (P1 #1, P2 #2/#3, P3 #4 vòng 1 đã đóng) |
| D3 cơ chế thực thi | 12 BR → lệnh/số đo; BR-04 grep toàn `apps/admin-web`; `exports` explicit key cho thư mục nhiều component; `pnpm -r --if-present typecheck` | 0 phát hiện mở |
| D4 SQL | Tài liệu **không có khối `sql`**; khối `powershell` §5.2 là danh sách lệnh, 0 DB | 0 phát hiện — không áp dụng |
| D5 tên test/probe/tệp/lệnh | Chạy `grep -rn 'from "@ecommerce/ui"' apps/admin-web --include='*.ts' --include='*.tsx' --exclude-dir=node_modules` = **96** (39 `app` + 55 `components` + 2 `lib`); kiểm `packages/api-client/src/schema.d.ts`, `Accordion/Collapsible.tsx`, `Chart/RatioChart.tsx`, `docs/tests/UI-52-testplan.md`, 236 PNG, `radix-ui/dist/index.mjs:1-36`, 21 tệp `from "radix-ui"`, `index.ts` 582 dòng | 0 phát hiện mở (P2 #3, P3 #6/#7/#9 vòng 1 đã đóng) |
| D6 nhãn tin cậy | Số CI run `47340026603` (`gate.log:83-91`) khớp bảng §3.1 đúng từng byte; §3.6 ghi «bất đối xứng ≈ −5/+8 KiB (không phải ±8)»; số Windows chỉ tỉ lệ | 0 phát hiện mở (P3 #5 vòng 1 đã đóng) |
| D7 14 quy tắc + khung 7 mục | Đi #1–#14; cấu trúc §1–§7 khớp `ui-pipeline` §4; mỗi BR có «Kiểm:»; §2 nêu N/A có lý do; 0 khối Mermaid; không hứa 9/9 (ghi 7/9); nhãn `BUNDLE-BR-xx` không trùng dải `BR-01…BR-15` | 0 phát hiện mở (P3 #9 vòng 1 đã đóng) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| — | — | — | Không còn phát hiện mở sau vòng 2 | — |

## Không kiểm được

- **D4:** Tài liệu 0 DB và không có khối `sql`; khối `powershell` §5.2 là danh sách lệnh, nên D4 không áp dụng. Không có PostgreSQL nào để chạy.
- **Đo lại trên Linux:** Phiên này không có container `ecommerce-sinh-anh-linux:u52`/CI; số bundle chỉ đọc từ `artifacts/ci/47340026603/.../gate.log` (khớp bảng §3.1) và `artifacts/agents/n187-bundle-modules.json` (179 module, chunk `9793` = 92), không tự đo lại.
- **`check-feature-doc.ps1 -WP14` exit 1 (3 LOI):** (a) thiếu heading `## 0.`/`## 11.`…`## 15.`; (b) 12/12 BR chưa có test ở §14; (c) thiếu mục «Đối chiếu mô hình Nhanh». Đây là khuôn **16 mục của tài liệu feature**; theo tiền lệ `docs/ui/11-ci-linux.md:19-20` («`check-feature-doc` là mẫu cho tài liệu feature, không áp cho đặc tả CI/merge này») và `ui-pipeline` §4 (khung 7 mục), **không áp** cho `docs/ui/12-bundle.md`. Tài liệu đã đúng khung 7 mục §1–§7 (+§8–§10), và §2 «Đối chiếu Nhanh» tương đương mục đối chiếu.

## Vòng trước (vòng 1 → vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — §1.2 dòng 41-44 thêm `lib/format.ts`/`lib/theme.ts`; BR-04 dòng 82-95 grep toàn `apps/admin-web`, mốc **96** (39+55+2); chạy lệnh thật = 96 | P1 |
| 2 | đã đóng — §6 dòng 378-389 dùng `primitives/Button`, `patterns/DataTable`, `lib/format`, `lib/theme`; ghi rõ Linux phân biệt hoa/thường; explicit key cho `Accordion/Collapsible.tsx`, `Chart/RatioChart.tsx` (tệp có thật) | P2 |
| 3 | đã đóng — §5.2 dòng 356 và BR-09 dòng 127-128 dùng `packages/api-client/src/schema.d.ts`; tệp tồn tại | P2 |
| 4 | đã đóng — BR-01 dòng 68 ghi `261–266 KiB` = 267264×3 / 269312 / 272384 B (khớp baseline và `07` BR-16) | P3 |
| 5 | đã đóng — §3.6 dòng 248-249 ghi «bất đối xứng ≈ −5/+8 KiB (không phải ±8)»; dòng 266-268 ghi chênh lệch ≈17 KiB/≈0 | P3 |
| 6 | đã đóng — §3.3 dòng 199 ghi TanStack 8 route (trừ `notifications/batches`) | P3 |
| 7 | đã đóng — §5.2 dòng 352-353 dùng `pnpm -r --if-present typecheck` + đường hẹp theo filter | P3 |
| 8 | đã đóng — BR-06 dòng 108-109 bổ sung chữ ký `shouldUnregister`+`criteriaMode` (RHF), `zodResolver`, `Invalid time value` (date-fns); dòng 104-105 nêu script một lần ở `U52-b3` | P3 |
| 9 | đã đóng — nhãn `BUNDLE-BR-xx` khắp §1.4/§5.2/§8; `docs/tests/UI-52-testplan.md` (tệp có thật) dùng nhãn riêng, không còn đường dẫn testplan thứ hai | P3 |
| 10 | đã đóng — BR-07 dòng 117-118 ghi khung palette 222 B vẫn eager, chỉ `Dialog` 1 741 B rời first load ≈1,7 KiB | P3 |
| 11 | đã đóng — §1.1 dòng 25-27 dùng A/B/D cho ba đòn và nêu C = giữ `sideEffects` (không phải thay đổi); BR-11 dòng 133 dùng A/B/D | P3 |

## Vòng 2 — xác nhận độc lập (bằng chứng)

- **P1:** chạy đúng lệnh BR-04 vòng 2 — `grep -rn 'from "@ecommerce/ui"' apps/admin-web --include='*.ts' --include='*.tsx' --exclude-dir=node_modules | wc -l` = **96**; tách = **39** (`app`) + **55** (`components`) + **2** (`lib`: `format.ts:11`, `theme.ts:2`). Khớp mốc 96 và khớp B1 `apps/admin-web/**`.
- **P2-1:** `@ecommerce/ui/primitives/Button`, `patterns/DataTable`, `lib/format`, `lib/theme` đúng tên thư mục/tệp thật; `packages/ui/src/primitives/Accordion/Collapsible.tsx` và `packages/ui/src/patterns/Chart/RatioChart.tsx` tồn tại; wildcard `./primitives/*` + explicit key tách bạch.
- **P2-2:** `packages/api-client/src/schema.d.ts` tồn tại (324 358 B); root `package.json` không có script `typecheck` nhưng `pnpm -r --if-present typecheck` là lệnh hợp lệ.
- **P3-1..8:** `ngan-sach-bundle-baseline.ps1` = 267264×3 / 269312 / 272384 B (261/261/261/263/266 KiB); §3.6 ranges product 191–204, bill 198–211 (≈ −5/+8); §3.3 8 route; BR-06 chữ ký 3 gói; nhãn `BUNDLE-BR-xx`; BR-07 ≈1,7 KiB; A/B/D.
- **Không phát hiện mới:** đọc toàn văn 451 dòng, không thấy mâu thuẫn mới trong §1–§10; `D-412` ①(1)-(5)/⑥, `D-361` ①, `D-410` ⑥, `D-411` ③④, `01` §8.1 B1–B5, `07` BR-05/16/18 vẫn khớp.

# Doc review — «UI-46» «Form kit, trạng thái trang và mẫu trang CRUD»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/06-form-trang-thai.md` (1.251 dòng) + `docs/ui/01-kien-truc-ui.md` §14 |
| Ngày · vòng | 01/12/2026 · vòng 2 (vòng cuối — `ui-pipeline` §1.3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `06`: dòng 1–1199 (vòng 1) + 155–186, 405–450, 499–512, 801–808, 912–915, 976–985, 1112–1135 (điểm vá) · `01`: §14 dòng 877–1083 |
| Máy | `check-feature-doc.ps1 -WP14` → exit 1 (3 LOI — khung `docs/features`, không áp dụng `docs/ui`) · `check-agent-artifact.ps1 -Kind docreview` → exit 0 |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đếm lại BR; đối chiếu §1.4 ↔ §3.2.1/§3.2.2/§3.2.4 ↔ §4.1 ↔ §6.1/§6.2/§6.5; grep `fieldErrors`, `schema`, `onValueChange`, `{...field}`, `§2.3` | **0** phát hiện — 38 BR liên tục `BR-01…BR-38`; 3 mâu thuẫn vòng 1 đã đóng |
| D2 chéo tài liệu / code / D-xx | đối chiếu `D-329`/`D-347`/`D-355`/`D-356`/`D-361`, `00b` §1.2/§1.3, `02`/`04`/`04b`/`05`/`03`, `api-error.ts`, `format.ts`; codegraph_explore | **0** phát hiện — `fieldErrors` khớp `01` §14.4; `D-329` khớp `7.92.0`/`4.6.7`/`7.0.9`; `00b` §1.2 đã có `Form`/`FormItem`/`FormErrorSummary`/`applyFieldErrors` |
| D3 cơ chế thực thi | mỗi BR → lệnh/axe/story/type-âm; kiểm `pnpm contrast`, `eslint.config.mjs`, `tools/kiem-ngan-sach-bundle.ps1` | **0** phát hiện — mọi BR có oracle; script `contrast`, cổng `D-361` có thật |
| D4 SQL chạy được | grep `sql`/`migration`/`CREATE TABLE` trong `06` | **0** phát hiện — **0 khối sql, 0 migration** |
| D5 test/probe/tệp có thật | đọc/Grep mọi `file:dòng` + script + tên story/test | **0** phát hiện — `CareForm:67` đã sửa; `01` §14.3 đã liệt kê đúng 3 server action; story mới là kế hoạch `U46-3` (hợp lệ) |
| D6 nhãn tin cậy | mọi số Nhanh/AA có nguồn; số chưa đo ghi "đề xuất/chưa đo" | **0** phát hiện — cặp chữ lỗi đã ghi đúng nguồn `04` §3.5 / `D-355` |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14; `§2` đối chiếu Nhanh; UI-46-AQ2 | **0** phát hiện — thân đặc tả dùng dấu chấm theo `D-347`; `150,000` chỉ ở cột nguồn Nhanh + §2.2 #1 + §8 AQ2 |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| — | — | — | Không còn phát hiện mở. 3 P2 + 9 P3 của vòng 1 đã đóng (bảng dưới). | — |

## Vòng trước (vòng 1 → vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

| # vòng 1 | Trạng thái | Mức lúc đó | Bằng chứng đóng (dòng hiện tại) |
|---|---|---|---|
| 1 | đã đóng | P2 | `06` BR-09 (d.173) + §3.2.4 (d.502–509) đã chốt `fieldErrors: Record<string, string>`, gộp `" · "`; khớp `01` §14.4 (d.981) |
| 2 | đã đóng | P2 | `06` BR-06 (d.158–162) đã ghi "bắt buộc **theo nhánh**": (b) `schema`+`defaultValues`; (a) `form` không nhận `schema` — khớp union §6.1/Wizard BR-28 |
| 3 | đã đóng | P2 | `06` §3.2.2 ví dụ (d.419–434) map `value`+`onValueChange={(v)=>field.onChange(v)}`, cấm `{...field}`; §6.1 (d.980–982) + §6.5 (d.1118, 1132) đồng bộ |
| 4 | đã đóng | P3 | `06` BR-11 (d.192) + §2.1 (d.351) đã trỏ `§2.2 #1`; grep `§2.3` = 0 |
| 5 | đã đóng | P3 | `06` §2.1 (d.339) đã sửa `CareForm:67` (khớp `CareForm.tsx:67`) |
| 6 | đã đóng | P3 | `01` §14.3 (d.963–965) đã liệt kê 3 server action: `login/page.tsx:16-35`, `Topbar.tsx:19-24`, `lib/theme-actions.ts:1` |
| 7 | đã đóng | P3 | `01` §14.9 (d.1075–1079) đã đổi 3 trạng thái thành "Đã đóng" + ghi chú "vòng 2 không cần báo lại" |
| 8 | đã đóng | P3 | `06` BR-37 (d.316) + §5.1 (d.914) đã thêm `TemplateEditor["labels"]`/`TemplateEditor.labels` |
| 9 | đã đóng | P3 | `06` §6.2 không còn `showCurrency`; d.1028 ghi "`MoneyInput`/`QuantityInput` **không** hiện ký hiệu `₫`" |
| 10 | đã đóng | P3 | `06` §3.7 (d.801) đã tách nguồn: "`02` §2.1/§3.10; riêng cặp chữ lỗi `--danger-on-soft` lấy `04` §3.5 theo `D-355`" |
| 11 | đã đóng | P3 | `06` §6.2 (d.999, 1005) đã thêm `revertOnEscape` (mặc định `false`) cho `MoneyInput`/`QuantityInput`, khớp §4.1 |
| 12 | đã đóng | P3 | `00b` §1.2 (d.44) đã thêm `Form`, `FormItem` (bọc FormField), `FormErrorSummary`, `applyFieldErrors` |

## Không kiểm được

- **`check-feature-doc.ps1 -WP14`:** exit 1 (3 LOI) vì đây là bộ kiểm khung `docs/features` 16 mục; `docs/ui/06` theo khung `§1–§8` của chuỗi `ui-1` (cùng khuôn `02`/`04`/`05`). **Không tính là lỗi tài liệu**; mục đối chiếu Nhanh có thật ở `06` §2.
- **3 gói `react-hook-form`/`zod`/`@hookform/resolvers` chưa có trong `packages/ui/package.json` + `pnpm-lock.yaml`:** đúng thiết kế (`U46-2` cài); chỉ đối chiếu tên + bản với `D-329` — khớp `7.92.0` / `4.6.7` / `7.0.9`.
- Không chạy được component/axe/story: `packages/ui/src/patterns/<mới>` chưa tồn tại ở `U46-1` (đúng lộ trình).

## Bằng chứng đồ thị

- `graph: codegraph_explore "format money qty dateOnly docLoiApi api-error normalizeApiFailure useToast Combobox AlertDialog FormField DatePicker Skeleton Steps Progress Badge"` → `packages/ui/src/lib/format.ts` có `money:111`, `qty:96`, `int:106`, `dateOnly:128`, `dateTime:123`, `timeOnly:133`; `apps/admin-web/lib/api-error.ts` có `docLoiApi:64`, gộp message bỏ `members` tại `gopThongDiep:40–46`; primitive `Combobox`/`AlertDialog`/`DatePicker`/`FormField`/`Skeleton`/`Steps`/`Progress`/`Badge`/`useToast` đều có; `normalizeApiFailure` chưa có trong chỉ mục (chưa dựng — đúng `U46-1`).
- `find packages/ui/src/patterns -maxdepth 1 -type d | wc -l` = **13** (khớp "13 của WP-45"); `packages/ui/stories/Templates/CRUD/DanhSach.stories.tsx` + `src/templates/DanhSach.test.tsx` xác nhận khuôn mẫu trang `06` §1.2 dùng lại.

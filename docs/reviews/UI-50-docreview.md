# Doc review — UI-50 «POS: bán lẻ tại quầy · DS hoá đơn bán lẻ · trả hàng + mẫu trang `Templates/POS`»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/ui/10-pos.md` (toàn văn) + `docs/ui/01-kien-truc-ui.md` §17 (dòng 1413–1682) + `D-387`…`D-391` |
| Ngày · vòng | 03/12/2026 · vòng 2 + **xác nhận sửa cuối** |
| Người kiểm | agent `docrev` (ngữ cảnh sạch, phiên N171) |
| Đã đọc | `10-pos.md` dòng 1–879; `01` §17 dòng 1458–1682; `D-387`…`D-391`; mã dẫn chứng: `print/bill/[id]/page.tsx`, `Tabs.css`, `EditableGrid.tsx`, `Table.tsx`, `src/index.ts`, `bang-phien-ui-1.md` U50-1…U50-4 |
| Máy | `check-agent-artifact.ps1 -Kind docreview` → **exit 0** (`DOC-OK`, P1=0, P2=0). `kiem-link-tai-lieu.ps1` → **PASS** (0 tham chiếu chết). `check-feature-doc.ps1 -WP14` → exit 1 (3 LOI) — **không áp dụng** cho `docs/ui/**` |

**Bằng chứng đồ thị (D2/D5):**
`graph: codegraph_explore "PosTerminal usePosTabs EditableGrid Tabs Kbd ToggleGroup ReturnForm VoidBillButton lib/pos"` → `PosTerminal.tsx:49/1125`, `EditableGrid.tsx:411`, `Tabs.tsx:18-66`, `lib/pos.ts:37-44`, `ReturnForm.tsx:27`; `usePosTabs` **chưa có** (tệp kế hoạch). Đọc thêm `print/bill/[id]/page.tsx:13,106` (dùng `paymentLabel`), `Tabs.css:18,39` (`calc(var(--control-h)+2px)`, active `var(--link)`), `apps/admin-web/package.json:12`, `packages/ui/package.json:21`.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | soát "7 tệp" ↔ `TotalsRow`/hook/`CustomerPanel`/`dangTai`; `minRows=0` ↔ empty; `max`; `Ctrl+Enter`; `paymentLabel` ↔ phạm vi route in | 0 phát hiện mở |
| D2 chéo tài liệu / code / D-xx | đọc `D-387`…`D-391`, `01` §17.2–§17.8, `Tabs.css`, `print/bill/[id]`, `bang-phien-ui-1.md`, `src/index.ts`; đối chiếu 25 phát hiện vòng 1 + 7 phát hiện vòng 2 | 0 phát hiện mở (7/7 đã đóng — xem "Xác nhận sửa cuối") |
| D3 cơ chế thực thi | BR-01 `comm`/`rg -v`; điều kiện xanh `01` §17.8; phím tắt single-flight phân kỳ U50-2/U50-3; BR-10 p95 có cách đo | 0 phát hiện mở |
| D4 SQL / lệnh chạy được | toàn văn **không có** khối `sql`; 3 khối `bash` **chưa chạy** (hook vai chỉ đọc, `git`/`rg`/`pnpm` bị chặn) | 0 phát hiện D4 |
| D5 test/probe/tệp có thật | `EditableGrid.stories.tsx` (`Default`/`ReadOnly`/`Invalid`), `src/index.ts:73-81,109-112,209-215,335-341`, `04` §10 dòng 346, `04-ban-le.spec.ts:54,64,69-71`, `print/bill/[id]/page.tsx:13,106` | 0 phát hiện D5 |
| D6 nhãn tin cậy | số "đề xuất — chưa đo" (§1.5 Q3; rail 340, chữ giỏ 13, dòng 48/40) đúng nhãn; số dòng tệp 328 | 0 phát hiện D6 |
| D7 14 quy tắc + đối chiếu Nhanh | BR kiểm được; NFR có ngưỡng (BR-10 p95); §2 dẫn `04` §10; không có Mermaid | 0 phát hiện D7 |

## Xác nhận sửa cuối (3 P2 + 4 P3 của vòng 2 — đã đóng)

| # | Nội dung đã kiểm | Kết quả | Bằng chứng |
|---|---|---|---|
| P2-1 | `dangTai` thống nhất giữa `10-pos` và `01` §17 | **ĐÃ ĐÓNG** | `10-pos` §1.2 dòng 74 (hook sở hữu `dangTai`), §3.7 dòng 390 (dùng `dangTai`, chỉ render U50-3), §8.1 dòng 847–848, §8.4 dòng 876; `01` §17.2 dòng 1467, §17.3 dòng 1524, §17.7 #6 dòng 1638. Không còn câu "không thêm cờ"/"suy từ `tabs.length`" |
| P2-2 | `paymentLabel` giữ cho route in, POS map `common.pos.payment.*` | **ĐÃ ĐÓNG** | `10-pos` §5.1 dòng 642–647 ("**giữ nguyên** `PAYMENT_OPTIONS` và `paymentLabel`", `paymentKey` **additive**, nợ dọn WP-49 sau), §8.2 dòng 857–859; `print/bill/[id]/page.tsx:13,106` vẫn dùng được; ảnh `15` 0 px |
| P2-3 | `01` §17.8 lọc test khỏi điều kiện "đúng 7 tệp" | **ĐÃ ĐÓNG** | `01` §17.8 dòng 1668–1670: `… | rg -v '\.(test|spec)\.'` = đúng 7 tệp `terminal/*`, kèm ghi chú test/spec được phép |
| P3-4 | `10-pos` §6 intro dẫn đúng `D-390` | **ĐÃ ĐÓNG** | `10-pos` dòng 679: "(**`D-390`**/§1.2)" |
| P3-5 | Token gạch chân `Tabs` khớp primitive | **ĐÃ ĐÓNG** | `10-pos` §3.5 dòng 370: "gạch 2px `--link` (`Tabs.css:39`)"; `Tabs.css:39` = `border-bottom-color: var(--link)` |
| P3-6 | `01` mô tả đúng trạng thái `TotalsRow` | **ĐÃ ĐÓNG** | `01` §17.2 dòng 1482–1483: "10-pos §1.2 **đã chốt** … vế 'hoặc TotalsRow' của vòng 1 đã bị `ux` xoá"; §17.7 #1 dòng 1633 |
| P3-7 | `01` §17.7 #8 đóng | **ĐÃ ĐÓNG** | `01` dòng 1640: "Đóng — docrev vòng 2 P3 #7"; `10-pos` §3.2 dòng 327 = `:602-649` |

Không phát sinh mâu thuẫn mới ở các chỗ sửa: `PAYMENT_OPTIONS.label` (vi) còn cho route in nhưng POS không dùng `label` (map khoá tại khối); `BILL_STATUS_LABEL` chỉ thay trong 3 route POS; `dangTai` thêm vào hook nhưng U50-2 không render (0 pixel).

## Phát hiện

| # | Mức | Nhóm | Vị trí | Vấn đề | Vì sao gây lỗi khi làm theo | Cách sửa đề xuất |
|---|---|---|---|---|---|---|
| — | — | — | — | **Không còn phát hiện mở** sau xác nhận sửa cuối | — | — |

## Vòng trước (25 phát hiện vòng 1 — trạng thái cuối)

> Cột 2 là **trạng thái** (không phải `Mức`) để `check-agent-artifact.ps1` chỉ đếm mức ở bảng "Phát hiện".

| # vòng 1 | Trạng thái cuối | Mức vòng 1 | Vị trí | Ghi chú kiểm lại |
|---|---|---|---|---|
| 1 | ĐÃ ĐÓNG | P2 | §1.2; BR-01 | Bỏ `TotalsRow`; `Row` trong `PaymentPanel` (`10-pos` 82–83; `01` §17.2 1482–1483) |
| 2 | ĐÃ ĐÓNG | P2 | §4.1 | Một effect `keydown` trong `PosTerminal.tsx` (422–424; `01` §17.3 1545–1548) |
| 3 | ĐÃ ĐÓNG | P2 | §3.2 | Chỉ `PaymentPanel` (gồm khách + `Row`), không `CustomerPanel` (331) |
| 4 | ĐÃ ĐÓNG | P2 | Header/§2/§3.5 | `Tabs` 38/34 theo `D-389`; ảnh 12 rebaseline 1 lần (6, 282, 300, 370, 795) |
| 5 | ĐÃ ĐÓNG | P2 | §3.4/§6.5 | `DescriptionList columns={3}` (354, 770) |
| 6 | ĐÃ ĐÓNG | P2 | §3.4 | Bỏ `max`; kẹp `toiDa` bằng `invalid`/`onChange` (355; `D-390`) |
| 7 | ĐÃ ĐÓNG | P2 | BR-16/BR-21/§6.4 | App render "Chưa có món nào…" cạnh grid (210–211, 234–235, 752–753) |
| 8 | ĐÃ ĐÓNG | P2 | §5.1 | 8 khoá `payment.*`/`status.*`; giữ `paymentLabel` cho route in, `paymentKey` additive (580–591, 642–647, 857–859) |
| 9 | ĐÃ ĐÓNG | P2 | `bang-phien` U50-3 | Vai `ds · fe` (dòng 131) |
| 10 | ĐÃ ĐÓNG | P2 | BR-01 | `rg -v '\.(test|spec)\.'` (127); `01` §17.8 1668–1670 đồng bộ |
| 11 | ĐÃ ĐÓNG | P2 | §1.2/§6.4 | Chữ ký `& Record<string, string \| number \| undefined>` khớp `01` §17.4 (96–98, 746, 1577) |
| 12 | ĐÃ ĐÓNG | P3 | §4.5 | Placeholder `:54`; "Đã thu" `:64`; "Đã lưu" `:69-71` (460, 462) |
| 13 | ĐÃ ĐÓNG | P3 | §1.2 | Bỏ "AllStates"; dùng `Default`/`ReadOnly`/`Invalid` (100–101, 749) |
| 14 | ĐÃ ĐÓNG | P3 | Header | `index.ts:73-81` `Tabs`, `:109-112` `AlertDialog` (31–32) |
| 15 | ĐÃ ĐÓNG | P3 | §3.4 | `Card` + `Row` cục bộ, không `TotalsRow` (357) |
| 16 | ĐÃ ĐÓNG | P3 | Header/§2/BR-10 | Dẫn `04` **§10** (21, 274, 293, 180) |
| 17 | ĐÃ ĐÓNG | P3 | §4.1/BR-06/Q5 | `Ctrl+Enter`/`Ctrl+Shift+Enter` chốt `D-391` (158–163, 411–412, 263) |
| 18 | ĐÃ ĐÓNG (vòng 2) | P3 | §3.7 | `dangTai` tường minh, hai tài liệu khớp — xem xác nhận P2-1 |
| 19 | ĐÃ ĐÓNG | P3 | `01` §17.2 | Thêm `capNhat`/`warehouseId` (1469, 1473; `10-pos` 846–847) |
| 20 | ĐÃ ĐÓNG | P3 | §3.6 | `--danger-on-soft`/`--danger-soft` 7.60 (383) |
| 21 | ĐÃ ĐÓNG | P3 | BR-02/BR-06 | Phân kỳ "BR-06/07/15–18 ở U50-3" (251–253, 163, 841–842) |
| 22 | ĐÃ ĐÓNG | P3 | §6.4 | `rowProps` được phép `className` (746, 750; `01` §17.4 1585) |
| 23 | ĐÃ ĐÓNG | P3 | §3.2 | `PosHeader` `:602-649` (327) |
| 24 | ĐÃ ĐÓNG | P3 | Header | Bỏ `D-384`; chỉ `D-385`–`D-386` và ghi "không xin ngoại lệ phạm vi tệp" (10) |
| 25 | ĐÃ ĐÓNG | P3 | §1.2 | `lib/pos.ts` 328 (64) |

## Đã xác nhận đúng (còn hiệu lực)

| # | Điểm đã kiểm | Bằng chứng |
|---|---|---|
| 1 | "Đúng 7 tệp" khép kín | `10-pos` §1.2 chỉ 7 tệp; `Row` trong `PaymentPanel` (82–83); §8.1 836–838; `01` §17.2 1462–1483 |
| 2 | 38px vs ảnh §7.1 | `D-389`; `Tabs.css:18`; `10-pos` §7.1 dòng 795 "38 comfortable, rebaseline đúng 1 lần"; 24 ảnh còn lại 0 px |
| 3 | 8 khoá i18n khớp §5.1 | 6 khoá `payment.*` ứng 6 `PAYMENT_OPTIONS` (1/2/3/4/5/20); 2 khoá `status.*` ứng `Completed`/`Voided`; đủ `en` (580–591, 647) |
| 4 | `rowProps` khớp `01` §17.4 | Cùng chuỗi kiểu (10-pos 97, 746; `01` 1577); `rowNumber` 1-based, mọi `<tr>` dữ liệu, không `tfoot` |
| 5 | Phân kỳ U50-2/U50-3 | `10-pos` 251–253, 841–842; `01` §17.1 #2, §17.7 #5, §17.8 1656–1659 |
| 6 | `D-387`…`D-391` | Decisions 409–413 khớp `10-pos` §1.5 (Q1–Q5); `D-389` 38/34; `D-390` 2 prop; `D-391` Ctrl+Enter |
| 7 | Q6 ngoài phạm vi | `10-pos` §1.5 Q6 + §1.3 dòng 108 + §2 dòng 294: giữ `D-376`, route in `WP-49` không đổi |
| 8 | Primitive additive | `EditableGrid.tsx:90-113` chưa có 2 prop; `TableRow` forward `...rest` (`Table.tsx:117-130`); STT cứng `:384-386`, ô số `:412-414` |
| 9 | Không có SQL/migration | Toàn văn không có khối `sql`/DDL |

## Không kiểm được

- **D4 (lệnh):** 3 khối `bash` BR-01/02/03 **chưa chạy** — hook vai chỉ đọc, `git`/`rg`/`pnpm` bị chặn. Đã kiểm tay cú pháp; `rg -v`/`comm`/process substitution hợp lệ trong Git Bash.
- **axe / Playwright / Storybook / bundle / `pnpm test`:** chưa chạy (bước đặc tả, 0 tệp code đổi) — thuộc `U50-4`.
- **`check-feature-doc.ps1 -WP14`:** exit 1 (3 LOI) do khuôn 16 mục `docs/features/**` không áp cho `docs/ui/**`; `10-pos` theo khung §1–§8 `ui-pipeline`, mục "Đối chiếu Nhanh" có thật ở §2.

## Kết luận

- **0 P1 · 0 P2 · 0 P3 còn mở ⇒ `DOC-OK`.**
- 25/25 phát hiện vòng 1 đã đóng; 3 P2 + 4 P3 của vòng 2 đã được `ux`/`arch` sửa đúng vị trí, không phát sinh mâu thuẫn mới. Hai nợ **đo** (tên/ngữ nghĩa 3 chế độ quét của Nhanh — Q1; số đo POS rail/chữ/dòng — Q3) đã ghi rõ "chưa đo", không chặn `U50-2`.
- Đặc tả sẵn sàng cho `U50-2` (`fe`, tách 0 pixel) và `U50-3` (`ds` + `fe`); các cổng đo/axe/visual thực thi ở `U50-4`.

<!-- check-agent-artifact -->

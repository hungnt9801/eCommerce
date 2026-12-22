# Doc review — SHP-003 COD: thu hộ, đổi COD (GHN cần OTP)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (v0.12 — 22/12/2026, 1459 dòng) |
| Ngày · vòng | 22/12/2026 · kiểm nhanh F1b (`W28-1`) sau chữ ký người (biên bản `gd3-3` :10). Phạm vi do ORCH giao: **chỉ phần đổi v0.11 → v0.12** (`git diff HEAD`, 68 dòng thêm / 62 dòng bỏ): `D-599` (về `0` luôn `PendingApproval`), `D-624` (trần số lần kiểm trước ngưỡng, về `0` vẫn `0304`), `D-596`…`D-608` (bỏ nhãn "chưa duyệt kế toán"), `D-601` (Setting đặt tay), `D-606` (SLA F9), `D-608` (AC cho qa §14.3), header + §15.4 + Đối chiếu |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | toàn bộ diff (các hunk quanh dòng 16-24, 65-98, 116-125, 163-200, 373-380, 514-521, 605-612, 682-690, 773-817, 975-982, 1053-1060, 1130-1137, 1150-1157, 1183-1190, 1306-1333, 1338-1380, 1385-1407, 1416-1427, 1450-1459) + ngữ cảnh: 186-211 (§3.2), 761-830 (§6.3, §6.4), 972-1137 (§9–§13), 1296-1335 (§14.3, §14.4). Ngoài tài liệu: `decisions.md` dòng 624-636 (`D-596`…`D-608`), 648-652 (`D-620`…`D-624`); `docs/bien-ban-duyet-gd3-3-2026-12-22.md` (toàn văn, 49 dòng) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 23/23 BR có test, mục đối chiếu Nhanh dòng 1427, 9 câu `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → exit 0, 215 khối, 0 lỗi · đếm `^\| \*\*TC-\d+\*\*` ⇒ 68 (khớp "68 test case" ở §14.3/§15.4) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep cả tài liệu `bất kể\|vượt ngưỡng\|chưa duyệt\|đề xuất\|DEC duyệt` rồi đối chiếu từng chỗ nêu điều kiện vào `PendingApproval` và thứ tự bước 2. **Khớp:** D5 (68), Actor (85), bước 2 (90: trần "kiểm **trước** ngưỡng; áp cả yêu cầu về `0`"), E4 (92: về `0` không miễn trần, `TC-43` (e)), §3.1 sơ đồ (166), §3.2 #1 (192: "bất kể giá trị ngưỡng, trần có giá trị hay trống … vượt trần số lần vẫn NÉM `0304` ở bước 2, trước guard này"), §5.2 `ApprovedBy`, §6.1 (517, 608), §6.2 route approve (685), §6.3 (807), §9 (978), §12 (1056 "bất kể ngưỡng"), §13 log (1133), Q6, Q17 (1358), K4 (1369). **Lệch:** BR-007 (93) và A3 (91) viết "bất kể ngưỡng/**trần**" không kèm giới hạn `D-624` — đọc riêng là miễn trần, trái E4 cùng hàng (#1, #2). §3.2 #2 ↔ §6.3 ↔ §9 ↔ §12 về `D-601` (guard chỉ đọc Setting, không đếm) khớp nhau. Bộ đếm TC 68 / BR 23 không đổi, khớp §14.3 + §15.4 v0.12 | 2 phát hiện (#1 P2, #2 P3) + #3, #4, #5, #6 (P3) |
| D2 chéo tài liệu / code / D-xx | **Giá trị số ↔ D-xx ↔ biên bản** (biên bản :22-34): K1 trần hãng GHN `5.000.000` ⇒ E2/§6.3 JSON (`D-596`) ✓ · K2 `2.000.000` ⇒ D5/BR-007/§6.3 (`D-597`) ✓ · K3 một ngưỡng ⇒ §3.2 #1/BR-007 (`D-598`) ✓ · K4 (b) ⇒ guard + `TC-43` (d) (`D-599` ① ⑥) ✓ · K5 `3`, UTC+7, đếm cả `Rejected`/`OtpExpired`/`Failed` ⇒ §6.3 (`D-600`) ✓ · K6 (c) ⇒ D5/§3.2 #2/§6.3/§9/§12 (`D-601`) ✓ · K7 `300` + "không dài hơn hạn hãng" ⇒ §6.3 (`D-602`) ✓ · K8 `5` ⇒ §6.3 (`D-603`) ✓ · K9 `15` / K10 `900` ⇒ §6.3, NFR-010 §1 (`D-604`/`D-605`) ✓ · K11 ≤ 1 ngày làm việc ⇒ F9 (`D-606`) ✓ · K12 `10` ⇒ §15.1a (`D-607`) ✓ · K13 (a) ⇒ §15.3 #6, §14.3 (`D-608`) ✓. **`D-624`** (4): §3.2 #1 + §1 bước 2 + E4 trích `D-624`, `TC-43` (e) đúng kịch bản (ngưỡng `2.000.000`, trần `3` đủ, thứ 4 `300.000 → 0` ⇒ `0304`, 0 dòng, 0 lời gọi hãng), Q17 `Closed — D-624` TẠM CHỐT — đủ. **Header** (19) "dòng 10: Đã duyệt" và §6.3 "biên bản dòng 6, 10" — đúng biên bản :6, :10. **Code:** graph: `codegraph_explore "LoyaltySettingDefinitionProvider.Define AdjustApprovalRequireDifferentUser LoyaltySettingNames"` ⇒ `LoyaltySettingDefinitionProvider.cs:18` hằng `AdjustApprovalRequireDifferentUser`, `:54` `new SettingDefinition(…, "false")` — đúng trích dẫn §6.3 (809). graph: `codegraph_explore "ShipmentCodAdjustment CodAdjustment RequireDistinctApprover ApprovalThresholdAmount MaxAdjustmentsPerShipmentPerDay"` ⇒ cả 5 tên "Not in the index" — đúng nhãn ⬜ kế hoạch ở dòng Đối chiếu (1458) | 0 phát hiện |
| D3 cơ chế thực thi | Nhánh mới của BR-007: về `0` ⇒ `PendingApproval` ⇒ `TC-43` (d) đỏ nếu đi thẳng `OtpSent`/`Confirmed`; về `0` vượt trần ⇒ `TC-43` (e) đỏ nếu ghi dòng/gọi hãng; khác `0` vượt trần ⇒ `TC-15`; guard Setting người duyệt ⇒ `TC-13` (đúng `D-601` ⑥). `D-606` (quy trình tay) và `D-608` (ca qa, chưa có TC) — tài liệu ghi đúng "kiểm ở UAT" / "giao `qa`, ghi testplan WP-28", khớp `D-606` ⑥ và `D-608` ⑥; không phải lỗ hổng của tài liệu. Ca biên mới lộ ra: `OldCodAmount = 0`, `NewCodAmount = 0` (#7) | 1 phát hiện (#7 P3) |
| D4 SQL chạy được | Diff **không** thêm/sửa khối `sql`/`powershell`/`bash` nào (khối SQL §5.2 đã chạy ở vòng 18/12/2026) | không có khối sql mới — không chạy |
| D5 test/probe/tệp có thật | `LoyaltySettingDefinitionProvider.cs:18,54` — đồ thị, đúng (D2). `TC-43` (d)(e), `TC-13`, `TC-15`, `TC-10`, `TC-16` là TC kế hoạch trong §14.1 (dòng 1186 và lân cận) — có thật trong tài liệu. Biên bản `bien-ban-duyet-gd3-3-2026-12-22.md` có thật, dòng 10 = `SHP-003` "Đã duyệt" | 0 phát hiện |
| D6 nhãn tin cậy | Nhãn "chưa xác minh với hãng" giữ đúng chỗ: E2 + JSON `MaxCodAmount` (Q2), A2 + §6.3 + TC-10 + Q3 (`300`/`5`, Q3), §6.3 + K5/K10 + Q4 (quota, Q4); `StaleRequestMinutes`/`ReconcilePeriodSeconds` giữ "chưa đo". Grep `DEC duyệt\|DEC đã duyệt\|decider duyệt` ⇒ 0; header ghi "chữ ký người", Q17 ghi `D-624` TẠM CHỐT (đúng cột trạng thái của `D-624`). Còn chữ "đề xuất" lỗi thời cho số đã chốt ở 2 chỗ ngoài diff (#3, #4) | 2 phát hiện (#3, #4 — P3) |
| D7 14 quy tắc + đối chiếu Nhanh | Trên phần đổi: không NFR mới; guard sai ⇒ `0304` NÉM, nhánh `PendingApproval` ghi rõ "không ném" (A3/§12); tiền so qua `QuyDong()` (§3.2 #1 "`NewCodAmount = 0` (so bằng `QuyDong()`)"), không `==`; không endpoint NCC mới; Mermaid nhãn mới `«vượt ngưỡng duyệt, Setting trống, hoặc COD mới bằng 0»` không `;`/`<…>` (`check:mermaid` 0 lỗi). Mục Đối chiếu có dòng `D-596…D-608, D-624` (1458) khớp thân. §13 log không phân biệt lý do vào `PendingApproval` (#8) | 1 phát hiện (#8 P3) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §1 BR-SHP-003-007 (dòng 93) | BR viết "**`NewCodAmount = 0` ⇒ LUÔN `PendingApproval`**, bất kể ngưỡng/trần (`D-599`)" — đọc riêng là **miễn trần số lần**, trái E4 cùng hàng ("kể cả khi `NewCodAmount = 0` … `D-624`") và §3.2 #1. BR là luật BE/QA viết test theo; `D-624` ② ghi chữ ký người (biên bản :25) chỉ nói "bất kể **ngưỡng**". Đường tới lỗi: BE cài theo BR ⇒ bỏ kiểm trần cho ca về `0` ⇒ `TC-43` (e) đỏ (không tới production, nhưng hợp đồng tự mâu thuẫn) | Sửa BR-007 thành "… LUÔN `PendingApproval`, bất kể **giá trị ngưỡng** và trần có giá trị hay trống; vượt trần số lần vẫn NÉM `0304` ở bước 2 (`D-624`)" |
| 2 | P3 | §1 A3 (dòng 91); §15.4 v0.12 (dòng 1423) | Cùng cụm "về `0` **bất kể** ngưỡng/trần — `D-599`" không kèm giới hạn `D-624` (bước 2 và E4 cùng §1 đã nói đúng nên ít rủi ro hơn #1) | A3: thêm "(trần số lần vẫn áp — E4, `D-624`)"; §15.4 đổi "bất kể ngưỡng/trần" thành "bất kể ngưỡng" |
| 3 | P3 | §13 bảng NFR, NFR-SHP-003-010 (dòng 1096) | Còn "(đề xuất **15 phút**)" trong khi NFR-010 ở §1 đã đổi thành "`900` — `D-605`" | Đổi thành "15 phút = `ShippingHub.Cod.ReconcilePeriodSeconds` `900` (`D-605`)" |
| 4 | P3 | §6.3 heading (dòng 761) | Tiêu đề "Cấu hình (đề xuất)" nay chứa bảng Setting đã có giá trị go-live người chốt (`D-596`…`D-605`) | Bỏ "(đề xuất)" hoặc ghi "(JSON hãng: chưa xác minh — Q1/Q2; Setting: đã chốt)" |
| 5 | P3 | §14.3 AC "Chặn release" (dòng 1309) | AC chỉ nêu "`TC-43` xanh — gồm ca (d)", không nêu ca (e) của `D-624` | Thêm "và (e) về `0` vượt trần ⇒ `0304` (`D-624`)" |
| 6 | P3 | §14.1 `TC-43` ca (c) (dòng 1186) | Ca (c) "ngưỡng `X`, chênh lệch ≤ `X`, `NewCodAmount ≠ 0` ⇒ không vào `PendingApproval`" không cố định trần có giá trị; nếu trần để trống thì theo ca (b)/§3.2 #1 phải vào `PendingApproval` — kỳ vọng của (c) phụ thuộc fixture ngầm | Ghi rõ "(trần `Cod.MaxAdjustmentsPerShipmentPerDay` có giá trị, chưa vượt)" |
| 7 | P3 | §1 bước 2 / §3.2 #1 / §12 | Không có guard cho `NewCodAmount = OldCodAmount` (grep `New = Old\|mới = cũ\|NoChange` ⇒ 0). Với `D-599`, yêu cầu `0 → 0` (vận đơn COD `0`) vào `PendingApproval`, chiếm chỗ BR-022, được duyệt rồi gọi hãng cho một thay đổi rỗng và đếm vào trần | Hoặc thêm kiểm "số mới = số cũ (so `QuyDong()`) ⇒ NÉM `0308`/mã riêng, 0 dòng", hoặc ghi rõ chấp nhận + một ca test; câu đổi hành vi ⇒ hỏi `decider` |
| 8 | P3 | §13 bảng log, dòng "Vào `PendingApproval`" (1133) | Trường log chỉ có `Threshold`; ca về `0` và ca Setting trống không dùng ngưỡng ⇒ log không cho biết vì sao yêu cầu chờ duyệt (người xử lý SLA `D-606` cần lý do) | Thêm trường `Reason` hữu hạn (`threshold_exceeded`/`setting_empty`/`zero_cod`) |
| 9 | P3 | D8 (dòng 71), §6.4 (dòng 824), §8.1 | Còn từ vòng 18/12 #1 (dòng không đổi ở v0.12): trích dẫn số dòng trôi `eCommerceHttpApiHostModule.cs:94`, `eCommerceDbContext.cs:35,378` | Cập nhật một lượt hoặc trích tên symbol |
| 10 | P3 | §0 Phạm vi, §3.3 `Pending → Cancelled`, §7.2 | Còn từ vòng 18/12 #2: không có ETO vào nào cho cạnh `Pending → Cancelled` sau backfill | Thêm handler + chống trùng vào §7.2, hoặc ghi ai/khi nào chạy cạnh này |
| 11 | P3 | §6.2 `0101` | Còn từ vòng 18/12 #3: thông điệp khác bản của chính mã này ở `SHP-001` | Dùng đúng thông điệp `SHP-001` |
| 12 | P3 | §7.2 "Job nhặt lại yêu cầu COD treo" | Còn từ vòng 18/12 #4: "`AttemptCount` tăng" — bảng không có cột này | Bỏ hoặc nêu cột thật |
| 13 | P3 | §8.2 #6 | Còn từ vòng 18/12 #5: so-và-đặt B3 dựa `RowVersion` (`xmin`) ⇒ webhook đổi `Status` cùng lúc bị hiểu là E17 | Ghi B3 chỉ so `CodAmount` |
| 14 | P3 | §3.2 #18, §6.1 `CloseUnknownAsync`, `IShipmentCodReconciler` | Còn từ vòng 18/12 #6: không nói `ReconcileAsync` có tự giành `shipping:cod-adjust` không (lồng cùng tên ⇒ `Lock:0001`) | Ghi rõ khoá nào do ai giành |
| 15 | P3 | §8.2 #2 | Còn từ vòng 18/12 #7: `WHERE Status = 'OtpSent'` (cột `int`; lần thử lại xuất phát từ `OtpFailed`) | Viết `WHERE "Status" = @expected` |
| 16 | P3 | §3.3 bước 1, §6.2 `0310` | Còn từ vòng 18/12 #8: so cả `Declared` lẫn `Ledger` chỉ đúng khi dung sai `REC-003` = 0 (`rec-003` Q10 còn mở) | Ghi một câu nối với `rec-003` Q10 |
| 17 | P3 | §5.2 hàng index `D-125` | Còn từ vòng 18/12 #9: "không sort" chỉ đúng khi `TenantId = @uuid`; `TenantId IS NULL` có nút `Sort` (đã đo) | Ghi rõ điều kiện |
| 18 | P3 | §5.2 câu SQL theo kỳ, §6.1 "Thứ tự + trang" | Còn từ vòng 18/12 #10: con trỏ dạng `OR` nằm ở `Filter` (đã đo); dạng so hàng vào `Index Cond` | Đổi sang so hàng hoặc ghi chấp nhận |
| 19 | P3 | §14.1 `TC-65` ca (6) | Còn từ vòng 18/12 #11: fixture `Delivered` + `ConfirmedAtUtc = NULL` vi phạm `CK_ShpShipments_BR004` (đã đo `23514`) | Đổi thành `OutForDelivery` + `PendingConfirmStatus = 7` |
| 20 | P3 | §11 mục 12 | Còn từ vòng 18/12 #12: "Kèm `TC-65`/`TC-66`" thiếu `TC-67` | Thêm `TC-67` |

## Không kiểm được

- Phần thân ngoài diff v0.11 → v0.12: không đọc lại theo lời gọi ORCH (kiểm nhanh F1b). P3 #9–#20 chép lại từ vòng 18/12/2026 vì các dòng đó **không** nằm trong diff (không đổi), không đo lại.
- D4: v0.12 không thêm khối lệnh/SQL nào — không chạy PostgreSQL ở vòng này.
- Hành vi GHN/GHTK (OTP, trần, quota) — nguồn ngoài, đã gắn 🔶/`Open` (Q1–Q4, Q9); giá trị go-live người chốt không thay cho xác minh với hãng.
- Ca QA `D-608` (`CodCollected` ⇒ 0 fact/0 dòng tiền về) và SLA `D-606` — không có cổng máy theo chính `D-606` ⑥/`D-608` ⑥; kiểm ở testplan WP-28/UAT.

## Vòng trước (kiểm nhanh v0.11 — 18/12/2026, DOC-OK, 0 P1 · 0 P2 · 12 P3)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lại vào bảng "Phát hiện". -->

| # vòng 18/12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn — chép lên #9 | P3 |
| 2 | còn — chép lên #10 | P3 |
| 3 | còn — chép lên #11 | P3 |
| 4 | còn — chép lên #12 | P3 |
| 5 | còn — chép lên #13 | P3 |
| 6 | còn — chép lên #14 | P3 |
| 7 | còn — chép lên #15 | P3 |
| 8 | còn — chép lên #16 | P3 |
| 9 | còn — chép lên #17 | P3 |
| 10 | còn — chép lên #18 | P3 |
| 11 | còn — chép lên #19 | P3 |
| 12 | còn — chép lên #20 | P3 |

Các vòng trước nữa (v0.7–v0.9): mọi P1/P2 đã đóng (xem lịch sử git của tệp này).

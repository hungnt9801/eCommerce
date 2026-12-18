# Doc review — SHP-003 COD: thu hộ, đổi COD (GHN cần OTP)

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (v0.9 — 18/12/2026, 1327 dòng) |
| Ngày · vòng | 18/12/2026 · vòng kiểm nhanh sau vòng 2 (kiểm 11 phát hiện vòng 2 trên thân v0.9 + hồi quy các mục BA đổi: header, §1 E10, §3.2 #10, §3.3, §5.2, §6.1 `CodProviderOutcome.Unknown`, §6.2 `0309`, §7.1, §7.2, §8.1 #7, §11 mục 11 + backfill, §12, §14.1 TC-19/21/63/64, §14.3, §15.4 v0.9, mục Đối chiếu) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 14–97 (header, §0, §1), 187–239 (§3.2, §3.3), 242–309 (§4), 380–439 (§5.2 `ShpCodRecords` + index/CHECK), 495–534 (§6.1 `ICodProviderClient`, `CodProviderOutcome`), 618–637 (§6.2 mã lỗi), 719–760 (§7.1, §7.2), 801–825 (§8.1), 908–957 (§11, §12), 1022–1092 (§14.1), 1176–1197 (§14.3), 1282–1327 (§15.4, Đối chiếu). Vòng kiểm nhanh, chỉ các mục đã đổi (theo lời gọi ORCH); phần còn lại kế thừa vòng 2 (dòng 1–1311 của v0.8) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (0 lỗi; 16/16 heading, 22/22 BR có test, mục đối chiếu Nhanh dòng 1299, 9 câu `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | **P2 #1 vòng 2 (timeout/5xx):** grep `timeout`/`0309`/`status=Unknown` cả tài liệu ⇒ E10 (dòng 91), §3.2 #10 (200), §6.1 `Unknown = 6` (530), §6.2 `0309` (631), §12 (950), §13 log `ErrorCode = 0309` (1015), TC-19 (1046, kỳ vọng HTTP `409`) đều nói "ghi `Unknown` + `CodAdjustUnknown` (commit) rồi NÉM `0309` `409`"; `200` + `status=Unknown` chỉ còn ở §12 dòng 949 (ca hãng **có** trả `200` mà đọc lại không khớp — §3.2 #11 không NÉM) ⇒ khớp. **CHECK mới ↔ §3.3/§8.1:** reset `ReconLineId = NULL` chỉ `WHERE Status = Pending` (dòng 224) ⇒ không đụng CHECK `Status NOT IN (1,2,3) OR ReconLineId IS NOT NULL`; dòng backfill chỉ `Status` 0/4 ⇒ hợp CHECK; §8.1 #7 (813) và §7.2 ghi chú (758) nêu đúng hai CHECK. **Bộ đếm TC:** grep `^\| \*\*TC-` ⇒ đúng 64 dòng, liền `TC-01`…`TC-64`; §14.3 "64", §15.4 v0.9 "64" khớp; "Phủ" TC-63 (BR-14/12/13), TC-64 (BR-14/13). Ngoài phạm vi đổi: §4.1 sequence (dòng 278) lệch `Kind` (#10) | 1 phát hiện (#10) |
| D2 chéo tài liệu / code / D-xx | graph: `codegraph_explore "ShipmentDeliveredEto ShipmentDeliveryEtos ShipmentEtoFactory INotificationEvent CodLineMatchedEto"` ⇒ `ShipmentDeliveredEto : INotificationEvent` ở `ShipmentDeliveryEtos.cs:41`; `ShipmentEtoFactory.Delivered` `:145-167` + `RequireConfirmed` `:223-228` (chỉ dựng khi `Delivered` + `StatusSource = Reconciliation` + `ConfirmedAtUtc`) — khớp §3.3 dòng 227, §7.2 dòng 752, mục Đối chiếu dòng 1315; `CodLineMatchedEto` **không có trong index** ⇒ đúng nhãn ⬜ kế hoạch. graph: `codegraph_explore "INotificationEvent interface definition …"` ⇒ `shared/eCommerce.Kernel/Events/INotificationEvent.cs:31` — marker "mất không mất dữ liệu" ⇒ lập luận "mất ETO thì job quét bù" đúng nghĩa. `grep ProjectReference modules/Reconciliation/*/*.csproj modules/ShippingHub/*/*.csproj` ⇒ `Reconciliation.Application.Contracts.csproj:9` chỉ tham chiếu `Reconciliation.Domain`; Domain chỉ Kernel + Domain.Shared; 0 tham chiếu ShippingHub ⇒ `ShippingHub.Application → Reconciliation.Application.Contracts` không vòng (§11 mục 11, TC-64 (d)) — khớp. **Hợp đồng `CodLineMatchedEto` ↔ `REC-003`:** `rec-003` §7.1 dòng 612 (trường `LineId`, `DeclaredAmountMinorUnits`, `LedgerAmountMinorUnits`, `Currency`, `OccurredAtUtc`…), §8 dòng 711 khoá `CodLineRecon:{tenantId}:{lineId}:{loại}` ⇒ `SHP-003` §7.2 dùng `CodLineRecon:{tenantId}:{lineId}:Matched`, đọc đúng tên trường — khớp. **`D-123`** (`decisions.md:137`): (3) chỉ nghe `CodLineMatchedEto`, cột nullable `ReconLineId`/`ReconMatchedAtUtc`, khớp sớm giữ `Pending` không DLQ, tiền ETO ≠ `Amount` ⇒ `0310`; (4) bỏ `REC-003` khỏi người nhận `CodCollectedEto` — thân v0.9 áp đủ (§3.3, §5.2, §7.1 dòng 728, §7.2 dòng 751, TC-63/64, Đối chiếu dòng 1315). **`D-124`** (`:138`): không chạm (parse ô tiền của `REC-003`); điểm (5) dung sai chỉ ở bước so khớp ⇒ xem #12. **`D-125`** (`:139`) giao `SHP-003` hợp đồng đọc sổ COD theo hãng + khoảng `ConfirmedAtUtc` (theo trang) + index; `rec-003` dòng 90, 1085 ghi "nợ `SHP-003`, F13 (b)" — grep `SHP-003` (`hợp đồng đọc`, `MissingInFile`, `D-125`, `theo trang`) ⇒ 0 kết quả; §6.1 (dòng 457-545) không có method đọc `ShpCodRecords` | 2 phát hiện (#1, #12) |
| D3 cơ chế thực thi | BR-14 tầng DB: 2 CHECK mới ⇒ TC-64 (a)(b) `23514`; khớp sớm/đánh giá lại/mất ETO ⇒ TC-63 (a)(e); reset khi đổi COD ⇒ TC-63 (f); người nhận ETO ⇒ TC-64 (c) `EventCoverageScanTests`; timeout ⇒ TC-19 qua host ra `409`. Cửa 2 (`ShipmentDeliveredEto`) + quét bù tả bằng `UPDATE` hàng loạt, không nói phát `CodCollectedEto` và đi qua hàm miền nào | 1 phát hiện (#11) |
| D4 SQL chạy được | **Đã chạy 1 khối** trong `docker exec ecommerce-postgres psql -U ecommerce -d postgres -c 'BEGIN; … ROLLBACK;'` (PostgreSQL 17.12): bảng tạm theo §5.2 `ShpCodRecords` + 4 CHECK + UNIQUE `NULLS NOT DISTINCT` + index partial `WHERE "Status" = 0 AND "ReconLineId" IS NOT NULL` ⇒ tạo được; backfill §11 (`Id = gen_random_uuid()`, `CASE` → 4/0, `WHERE ProviderTrackingCode IS NOT NULL`, `ON CONFLICT DO NOTHING`) chạy hai lần ⇒ `INSERT 0 3` rồi `INSERT 0 0` (đúng 3 dòng, 1 `Cancelled`, dòng chưa có mã hãng 0 dòng — khớp TC-60 (d)); `Status = 1` thiếu `ReconLineId` ⇒ `23514 ck_recon`; `ReconLineId` có mà `ReconMatchedAtUtc` trống ⇒ `23514 ck_pair`; `Status = 2` thiếu `ReconLineId` ⇒ `23514`; dòng `Collected` đủ cột / `Pending` đã khớp ⇒ nhận; `UPDATE … SET ReconLineId = NULL … WHERE Status = 0` và `UPDATE … SET Status = 1, CollectedAtUtc = ReconMatchedAtUtc WHERE Status = 0 AND ReconLineId IS NOT NULL` ⇒ chạy, không vi phạm CHECK. Số `int` của `ShipmentStatus` (`Returned`) giả định 8 trong bảng tạm — tài liệu đã ghi lấy từ enum | 0 phát hiện (vòng 2 #5 đóng) |
| D5 test/probe/tệp có thật | `file:dòng` mới của v0.9: `ShipmentDeliveryEtos.cs:41`, `ShipmentEtoFactory.cs:145-167,223-228` (đồ thị, trên), `eCommerce.Reconciliation.Application.Contracts.csproj:9` (grep) — đúng. `rec-003` TC-31 (dòng 919) có thật, TC-63 ghi "= `REC-003` `TC-31`" khớp nội dung. Trích dẫn cũ vẫn trôi (dòng 70, 710, 818 `eCommerceHttpApiHostModule.cs:94`; 739 `eCommerceDbContext.cs:35,378`) | 1 phát hiện (#2, còn từ vòng 2) |
| D6 nhãn tin cậy | Phần `D-123` gắn ⬜ kế hoạch (§3.3 dòng 225, §7.2 dòng 751, §11 mục 11); "chưa chạy" ở §11 dòng 912, 917, 919 — nay **đã chạy** biểu thức CHECK/backfill ở mục D4 (không đổi được nhãn tài liệu; BA có thể dẫn docreview này) | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Trên phần đổi: guard sai thì làm gì (§3.3 thứ tự kiểm có nhánh NÉM/no-op/giữ `Pending`), chống trùng cửa vào mới (inbox + `IIdempotencyGuard` khoá chính xác + hàng rào `WHERE Status = Pending` + CHECK), tên khoá, tiền so bằng `QuyDong()`, Mermaid (`check:mermaid` 0 lỗi). Mục Đối chiếu có dòng `D-123` (1315) + "Nội bộ (v0.9)" (1324) khớp thân; **không** có dòng `D-125` (nợ #1) | 0 phát hiện riêng (thiếu `D-125` ghi ở #1) |

**Ba lựa chọn BA tự chốt (yêu cầu ORCH):**

- `ShipmentDeliveredEto` đánh giá lại + job quét bù: đúng ý `D-123` (3) "đánh giá lại guard khi vận đơn được xác nhận, không để DLQ làm cơ chế chờ". ETO chỉ dựng khi `Delivered` + `Reconciliation` + `ConfirmedAtUtc` (`ShipmentEtoFactory.cs:223-228`) ⇒ đúng điều kiện guard §3.3; là `INotificationEvent` nên quét bù là cần. Không trái `D-123`/`D-124`/`D-125`. Phần mô tả cách ghi còn mơ hồ (#11).
- Đổi COD `Confirmed` ⇒ `ReconLineId = NULL` (chỉ dòng `Pending`): khớp `D-123` (4) (`REC-003` ghi `LedgerChangedAfterImport` khi nhận `CodAdjustmentConfirmedEto`); SQL chạy được, không vi phạm CHECK (D4). Không trái.
- So cả `DeclaredAmountMinorUnits` lẫn `LedgerAmountMinorUnits` với `QuyDong(Amount)`: `D-123` (3) chỉ nói "số tiền ETO ≠ `Amount` ⇒ `0310`" — chọn cả hai là chặt hơn, không trái. `D-124` (5) cho dung sai `ToleranceMinorUnits` ở bước so khớp của `REC-003` (mặc định 0, `rec-003` Q10 `Open`) ⇒ nếu dung sai > 0, dòng `Matched` có `Declared ≠ Ledger` sẽ luôn vào DLQ ở `SHP-003` (#12 — P3, phụ thuộc câu hỏi còn mở).

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §6.1 (dòng 457-545), §7.2, mục Đối chiếu (dòng 1299-1327) | `D-125` (TẠM CHỐT, `decisions.md:139`) giao `SHP-003` "hợp đồng đọc sổ COD theo hãng + khoảng `ConfirmedAtUtc` (theo trang) + index hỗ trợ — docrev kiểm"; `rec-003` dòng 90 + 1085 ghi đây là nợ `SHP-003` (F13 (b)) cho snapshot `MissingInFile`. Thân `SHP-003` không có method/DTO đọc nào trên `ShippingHub.Application.Contracts` (grep `hợp đồng đọc`/`MissingInFile`/`D-125` ⇒ 0), mục Đối chiếu không có dòng `D-125`. Theo tài liệu, BE `SHP-003` không dựng hợp đồng ⇒ WP code `REC-003` hoặc bị chặn, hoặc đọc thẳng `ShpShipments`/`ShpCodRecords` (trái ranh giới module) | Thêm vào §6.1 một hợp đồng đọc (vd `IShipmentCodLedgerReader.GetConfirmedAsync(carrierCode, fromUtc, toUtc, page)` trả `ShipmentId`, `OrderId`, `TrackingCode`, `CodAmount`, `Currency`, `ShpCodRecords.Status`, `ConfirmedAtUtc`; lọc `Delivered`, COD > 0, khác `Cancelled`; nửa khoảng `[from, to)`), index hỗ trợ ở §5.2, một TC, và một dòng `D-125` ở mục Đối chiếu — hoặc ghi rõ "nợ có chủ" kèm hàng `T-n` nếu để sau |
| 2 | P3 | D8 (dòng 70), §6.4 (dòng 710), §7.1 ghi chú (dòng 739), §8.1 #12 (dòng 818), §8.2/F3/F4 | Còn từ vòng 2 #3 (vòng 1 #11): trích dẫn số dòng trôi (`eCommerceHttpApiHostModule.cs:94` là khai báo class, thật `:103`; `eCommerceDbContext.cs:378` → `:453-454`…); §14.3 + Đối chiếu dùng số mới, các mục này dùng số cũ | Cập nhật một lượt hoặc trích tên symbol |
| 3 | P3 | §0 Phạm vi (dòng 56), §3.3 `Pending → Cancelled` (dòng 216), §7.2 (dòng 745-752) | Còn từ vòng 2 #4: không có ETO vào nào cho cạnh `Pending → Cancelled` sau backfill (`ShipmentCancelledEto`/`ShipmentReturnedEto` có trong code, tài liệu 0 lần nhắc) | Thêm handler + chống trùng vào §7.2, hoặc ghi ai/khi nào chạy cạnh này |
| 4 | P3 | §6.2 `0101` (dòng 622) | Còn từ vòng 2 #6: thông điệp khác bản của chính mã này ở `SHP-001` | Dùng đúng thông điệp `SHP-001` (hoặc sửa `SHP-001` trước) |
| 5 | P3 | §6.2 `0305` (dòng 627) so với §3.2 #18 + §12 (dòng 205, 952) | Còn từ vòng 2 #7: sai trạng thái khi duyệt/từ chối ⇒ `409`, khi đóng thủ công ⇒ `0302` `400` | Ghi lý do hoặc thống nhất |
| 6 | P3 | §7.2 "Job nhặt lại yêu cầu COD treo" (dòng 749) | Còn từ vòng 2 #8: "`AttemptCount` tăng" — `ShpCodAdjustments` không có cột này | Bỏ hoặc nêu cột thật |
| 7 | P3 | §8.2 #6 (dòng 832) | Còn từ vòng 2 #9: so-và-đặt B3 dựa `RowVersion` (`xmin`) ⇒ webhook đổi `Status` cùng lúc bị hiểu là E17 | Ghi B3 chỉ so `CodAmount` |
| 8 | P3 | §3.2 #18 (dòng 205), §6.1 `CloseUnknownAsync` (dòng 477), `IShipmentCodReconciler` (dòng 542-545) | Còn từ vòng 2 #10: không nói `ReconcileAsync` có tự giành `shipping:cod-adjust` không (lồng cùng tên ⇒ `Lock:0001`) | Ghi rõ khoá nào do ai giành |
| 9 | P3 | §8.2 #2 (dòng 828) | Còn từ vòng 2 #11: `WHERE Status = 'OtpSent'` (cột `int`; lần thử lại xuất phát từ `OtpFailed`) | Viết `WHERE "Status" = @expected` |
| 10 | P3 | §4.1 sequence (dòng 277-278) | Nhánh "không khớp hoặc không đọc được" ghi `Discrepancy AmountMismatch`, trong khi §3.2 #11 + §5.2 (dòng 405) dùng `CodAdjustNotApplied`; sơ đồ cũng không có nhánh timeout ⇒ `CodAdjustUnknown` + NÉM `0309` (E10 mới) | Sửa nhãn nhánh thành `CodAdjustNotApplied` và thêm nhánh timeout/5xx ⇒ `Unknown` + `CodAdjustUnknown` + `409 0309` |
| 11 | P3 | §3.3 khối "`Pending → Collected`" (dòng 225-227), §7.2 dòng 752 | Nói "**một** hàm miền duy nhất `GhiNhanDongDoiSoatKhop(…)` gọi từ hai cửa", nhưng cửa 2 (`ShipmentDeliveredEto`) và quét bù của job tả bằng `UPDATE … SET Status = Collected … WHERE …` hàng loạt — không nói đi qua hàm miền nào, không nói phát `CodCollectedEto` (outbox) chỉ khi đúng dòng đổi. BE làm `ExecuteUpdate` theo chữ ⇒ `Collected` mà không có `CodCollectedEto` (Sales/ACC-001 không nhận) | Ghi cửa 2 + quét bù nạp entity và gọi một hàm miền (tên riêng, vd `DanhGiaLaiKhiVanDonXacNhan`) phát `CodCollectedEto` cùng UoW chỉ khi chuyển trạng thái; hai cửa cùng chạy ⇒ một bên `0` dòng ⇒ không phát lần hai; thêm kỳ vọng "đúng 1 `CodCollectedEto`" cho TC-63 (e) |
| 12 | P3 | §3.3 bước 1 (dòng 226), §7.2 dòng 751 | So **cả** `DeclaredAmountMinorUnits` lẫn `LedgerAmountMinorUnits` với `QuyDong(Amount)` ⇒ đúng khi dung sai `REC-003` = 0; nếu kế toán đặt `ToleranceMinorUnits` > 0 (`rec-003` Q10 `Open`, `D-124` (5)), mọi dòng `Matched` có `Declared ≠ Ledger` trong dung sai sẽ NÉM `0310` → DLQ, không bao giờ `Collected` | Ghi một câu nối với `rec-003` Q10: dung sai > 0 ⇒ phải đổi luật so (chỉ `Ledger`) trước, cùng PR |
| 13 | P3 | §6.2 `0309` (dòng 631) | Một thông điệp "Không xác định được trạng thái…; hệ thống sẽ đối soát lại." dùng cho cả ca `UPDATE … 0 dòng` (TC-17, hai `Verify` đồng thời) — ở ca này không có đối soát nào chạy, yêu cầu có thể đã `Confirmed` bởi luồng kia | Đổi thông điệp trung tính ("Yêu cầu vừa thay đổi; vui lòng tải lại để xem trạng thái.") hoặc tách nghĩa trong cột "Khi nào" |

## Không kiểm được

- Phần thân ngoài các mục BA đổi ở v0.9: không đọc lại (vòng kiểm nhanh theo lời gọi ORCH); dựa vào vòng 2 (toàn văn v0.8).
- D4: số `int` thật của `ShipmentStatus.Returned` không tra lại (bảng tạm giả định 8); tài liệu đã ghi lấy từ enum lúc viết migration.
- Hành vi GHN/GHTK (OTP, trần, quota) — nguồn ngoài, đã gắn 🔶/`Open` (Q1–Q4, Q9).

## Vòng trước (chỉ vòng 2)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lại vào bảng "Phát hiện". -->

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — một hợp đồng "ghi `Unknown` rồi NÉM `0309` `409`" ở E10, §3.2 #10, §6.1, §6.2, §12, §13, TC-19 (thêm kỳ vọng HTTP `409`) | P2 |
| 2 | đã đóng — `D-123` áp đủ: §3.3, §5.2 (2 cột + 2 CHECK + index, SQL chạy được), §7.1 bỏ `REC-003`, §7.2 hai dòng mới, §11 mục 11, TC-63/64, Đối chiếu dòng 1315 (mô tả cửa 2: mới #11) | P2 |
| 3 | còn — chép lên #2 | P3 |
| 4 | còn — chép lên #3 | P3 |
| 5 | đã đóng — `Id = gen_random_uuid()`; đã chạy trong `BEGIN…ROLLBACK` (D4) | P3 |
| 6 | còn — chép lên #4 | P3 |
| 7 | còn — chép lên #5 | P3 |
| 8 | còn — chép lên #6 | P3 |
| 9 | còn — chép lên #7 | P3 |
| 10 | còn — chép lên #8 | P3 |
| 11 | còn — chép lên #9 | P3 |

Vòng 1 (v0.7, 20 phát hiện): trạng thái đã ghi ở vòng 2 — 1 P1 + 8 P2 đóng; các P3 còn lại đã chuyển thành vòng 2 #3, #8–#11 (nay #2, #6–#9).

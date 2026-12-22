# Doc review — SHP-003 COD: thu hộ, đổi COD (GHN cần OTP)

**VERDICT: DOC-OK** (vòng 2 — kiểm phần đổi v0.13 → v0.14: **0 P1 · 1 P2 · 20 P3** còn mở/mới; vòng 1: 7/8 phát hiện mới của v0.12 đã đóng)

> v0.14 áp đúng S1–S12 của `SHP-003-arch.md` §9.1 và `D-626`…`D-630`: ghi thẳng `PendingApproval` lúc INSERT nhất quán ở §1 bước 4, §3.1, §3.2 #1, §7.1, §12 (`200`);
> `IShipmentCodRepository`/`TryApplyTransitionAsync` đã thay bằng entity + `xmin` và `IShipmentCodLedgerRepository.TrySetCodAmountAsync`; `RunId = "adj:" + N` = 36 ≤ 40 (đo `ShippingHubConsts.cs:38`);
> nhãn WP-29 đủ ở §3.3, §7.2, §11, TC-21/TC-63/TC-64, §14.3; 68 TC; `D-628`/`D-629`/`D-630` có thân + test. P2 duy nhất (#21) là lỗi thứ tự kiểm ở §1 bước 2 (dòng đổi trong v0.14):
> POST lặp cùng `RequestKey` có thể nhận `0304`/`0302` thay vì bản ghi cũ. Các P3 mới là chữ còn sót của S1/S3/S5/S8.

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (**v0.14** — 22/12/2026, 1475 dòng, commit `ca1211d0`) |
| Ngày · vòng | 22/12/2026 · **vòng 2** (F2b `W28-1`). Phạm vi do ORCH giao: **chỉ phần đổi v0.13 → v0.14** (`git diff HEAD~1 HEAD`, 37 hunk: dòng 21, 70, 90, 92, 166, 192, 224, 227, 439, 501-503, 552-596, 741-758, 807-808, 844-857, 873-874, 943-962, 1030-1040, 1067, 1083-1085, 1177-1220, 1311, 1404, 1438, 1474) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của BA/ARCH) |
| Đã đọc | SRS dòng 66–95 (§0.1 D3–D11, §1 toàn bộ), 159–240 (§3), 495–619 (§6.1), 736–765 (§6.2 mã lỗi), 842–865 (§7.1), 946–967 (§8.2), 1216 (TC-60); các dòng còn lại của diff qua `git diff -U0 --word-diff` + grep `30 s\|TTL 30\|202\|IShipmentCodRepository\|TryApplyTransition\|CodDiscrepancyFoundEto\|cod-provider-config\|WHERE Status =\|namespace eCommerce.ShippingHub`. Ngoài tài liệu: `SHP-003-arch.md` 1–438 (toàn văn — xem `SHP-003-arch-docreview.md`), `decisions.md` 654–658 (`D-626`…`D-630`) |
| Máy | `check-feature-doc.ps1 -Path docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md -WP14` → **exit 0** (16/16 heading, 23/23 BR có test, mục đối chiếu Nhanh dòng 1442, 9 câu `Open`, 0 TODO) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** · grep `^\| \*\*TC-\d+\*\*` ⇒ **68** |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | **Khoá bỏ TTL (S1):** D7 :70, §1 bước 3 :90, §8.2 :950/:962 đã đổi; còn "TTL" ở §8.2 :963-965 (#23) và khoá `ShipmentOverride` không ai dùng (#24). **"8 điều" §1 bước 2 :90:** đếm quyền · `RequestKey` · trạng thái · số tiền (i)–(iv) · Setting parse · trần · ngưỡng · `Reason` = 8 ✓. **INSERT thẳng `PendingApproval` (S10):** §1 bước 4 :90, §3.1 :166 (`[*] --> PendingApproval`), §3.2 #1 :192, §7.1 :846, §12 :1067 `200 + status=PendingApproval` ✓; grep `Requested → PendingApproval\|Requested --> PendingApproval` ⇒ 0. **`RunId` (S11)** :439 36 ký tự ✓. **`ICodProviderClient` ở Domain (S8):** bảng §6.1 :502 ✓, khối code :507 vẫn một `namespace eCommerce.ShippingHub.Cod` cho cả cổng Domain lẫn `IShipmentCodAdjuster` (#25). **S5:** :503, :587-596 ✓; grep `TryApplyTransition\|IShipmentCodRepository` ⇒ 0; chữ "`UPDATE … WHERE Status = @expected`" còn ở §3.2 #16/#18/#19, §5 :386, §7.2 :872, §8.1 #6 :935 (#26, ngoài #15 cũ). **S3:** §7.1 :850 ✓, TC-23 :1179 còn `CodDiscrepancyFoundEto` (#22). **Thứ tự bước 2 ↔ bước 3 ↔ D6:** trần/trạng thái đứng trước tra phát lại (#21) | 1 P2 (#21) · 5 P3 (#22–#26) |
| D2 chéo tài liệu / code / D-xx | `D-626`: §7.1 :854-860 (lát `W28-2f`, CR `sal-003` §7.5, mã `0013`), §11, §15.2 N2 :1404, Đối chiếu :1474 ✓ — `sal-003` :619/:694 `0013` = `409` khớp. `D-627`: §3.3 :227, §7.2 :873-874, TC-21/63/64, §14.3 :1311 nhãn 🔶 WP-29 ✓. `D-628`: §7.1 cột "Phân loại" 4/4 `INotificationEvent`, tập bao đóng `EventId`/`OccurredOn`/`CorrelationId` của `CodCollectedEto` :852 khớp arch §3.3 :167 ✓; cột `CorrelationId` có ở §5.2 :380 ✓. `D-629`: §3.3 :224 + TC-60 (f) :1216 ✓ (phạm vi tenant của ca (f) mơ hồ — #28). `D-630`: §6.1 :502, §6.2 :741, §6.3 :807-808, §10 ✓. AQ4 (`D-504`/`D-515` (1)): E12 :92, §6.2 :758 ✓. 15 mã §6.2 :741-757 ↔ arch §3.6: 15/15 cùng HTTP ✓. **Code:** `CanChangeCodInStatus(ShipmentStatus)` — `ShipmentStatus` ở `Domain.Shared` (`ShipmentEnums.cs:9-25`, `Delivered = 7`, `Returned = 8`, `Cancelled = 9`) ✓; `Order.cs:300-305` (`DatVanChuyen` âm ⇒ `0011`) ✓; `OrderErrorCodes.cs:13`, `:55` (`0011`) ✓; khuôn `OrderPaymentStatusHandler` (§7.1 :855) không NÉM (#27). Csproj: Sales ↔ ShippingHub chỉ qua Contracts, không vòng (đo — xem `SHP-003-arch-docreview.md` D2) ✓ | 2 P3 (#27, #28) |
| D3 cơ chế thực thi | `D-628` "TC-38 build-time ≥ 1 handler": `EventCoverageScan.Quet` trả `PhuSong.SuKienCoNguoiNhan` độc lập với marker (`EventCoverageScanTests.cs:33-42`) ⇒ đỏ được dù ETO là thông báo ✓. `D-630` có 2 cổng máy (quét 0 hiện thực ngoài `test/`; Host Dev ⇒ `0101`) ✓. `D-629` "không SQL thô xuyên tenant" ⇐ TC-60 (f) ✓. BR-012/D6 "POST lặp ⇒ bản ghi cũ" không có ca test cho lần lặp khi đã chạm trần (#21) | 0 phát hiện mới ngoài #21 |
| D4 SQL chạy được | Diff **không** thêm/sửa khối `sql`/`powershell`/`bash` (hunk :501-503 là bảng §6.1; :552-596 là khối `csharp`). Câu backfill (§11, không phải khối) đo trên bảng tạm khi kiểm arch: `ON CONFLICT` trên index NND chạy được, lần 2 `INSERT 0 0` (PostgreSQL 17.12, `ROLLBACK`) | không có khối sql mới — 0 phát hiện |
| D5 test/probe/tệp có thật | `EventCoverageScanTests` ở `test/eCommerce.Tests/EventCoverage/EventCoverageScanTests.cs` (TC-38 :1194) ✓ · `OrderPaymentStatusHandler.cs:12-51` ✓ · `ShipmentAppService.cs:538-540` (§3.2 #17) — trích từ v0.13, không đổi · `PosController.cs:28-30,75-86` (D6) ✓ (`:28` doc, `:75-86` header ≠ body ⇒ NÉM) · `ShippingMoney.cs:15-28`, `:17-18` ✓ · `MessagingErrorCodes`/`IdempotencyGuard.cs:115-116` ✓ | 0 phát hiện |
| D6 nhãn tin cậy | Phần mới mang ⬜ kế hoạch / 🔶 WP-29 / "chưa đối chiếu" (lease Redis mặc định); E2E đổi COD + OTP ghi 🔶 nợ có chủ `fe`/`qa` (R3-2); không ✅ mới chưa đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai: §12 thêm 2 hàng (tiền tệ lệch ⇒ `0308`, Setting không parse ⇒ `0101`) :1083-1085 ✓ · #4/#5 chống trùng: quét bù dùng UNIQUE `UX_ShpCodRecords_TenantId_ShipmentId` + `23505` theo tên ✓ · #6 tên khoá: 3 khoá chính xác §8.2 :962-964 ✓ · #7 tiền: CAS so `numeric`, so `long` qua `QuyDong()` ✓ · #8 0 endpoint NCC mới ✓ · #11–#14: nhãn Mermaid mới :166 dùng `«…»` và `-`, 0 `;` (`check:mermaid` 0 lỗi) ✓. Đối chiếu Nhanh: dòng `D-626…D-630` :1474 khớp thân | 0 phát hiện |

graph: `codegraph_explore "OrderPaymentStatusHandler OrderErrorCodes SalesModuleKienTrucTests"` → `OrderPaymentStatusHandler.cs:155-163` không thấy đơn ⇒ `LogWarning` + `return`; `:168-187` lệch tiền ⇒ `LogError` + `return` (căn cứ #27); `OrderErrorCodes` ở `src/eCommerce.Domain.Shared/Orders/OrderErrorCodes.cs:13`, `DuLieuDonKhongHopLe = Nhom + "0011"` :55.
graph: `codegraph_explore "EventCoverageScanTests INotificationEvent handler coverage scan"` → `INotificationEvent.cs:17-19` marker chỉ hạ mức log khi thiếu người nhận; danh sách `SuKienCoNguoiNhan` đủ cho TC-38 (D3).
graph: `codegraph_explore "ShippingHubErrorCodes ShippingHubLockKeys ShippingMoney ToVndMinorUnits ShipmentDiscrepancy RunIdMaxLength"` → ctor `ShipmentDiscrepancy` :92 dùng `ShippingHubConsts.RunIdMaxLength` (= 40, `ShippingHubConsts.cs:38`) ⇒ S11 `"adj:" + N` 36 ký tự hợp lệ.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 21 | P2 | §1 bước 2 (dòng 90) trước bước 3; E4, E18 (dòng 92) | Trần số lần đổi/ngày và "trạng thái vận đơn cho phép" kiểm ở bước 2, **trước** bước 3 tra phát lại theo `IdempotencyKey`. Trần đếm cả dòng của chính `RequestKey` đó ⇒ với trần `3` (`D-600`): yêu cầu thứ 3 đã ghi dòng, BFF retry khi timeout (đúng kịch bản D6 nêu) ⇒ `0304` (`429`) thay vì "trả lại bản ghi cũ" (D6, BR-012); vận đơn đã chuyển trạng thái ⇒ `0302` giả. Trái chính lý do E18 đặt `D-625` ở bước 3 ("để POST lặp … vẫn nhận bản ghi cũ"). 0 dòng thừa, 0 lời gọi hãng — không sai tiền, nhưng CSKH thấy "vượt trần" cho yêu cầu đang chờ OTP | Chuyển "trạng thái vận đơn", "trần", "ngưỡng" sang bước 3 **sau** kiểm phát lại/`0313` (giữ kiểm đầu vào thuần ở bước 2), hoặc thêm tra phát lại chỉ-đọc trước bước 2. Sửa E4/E18 cho khớp; thêm ca vào `TC-57`/`TC-58`: trần `3`, yêu cầu thứ 3 lặp cùng `RequestKey` ⇒ cùng `AdjustmentId`, 0 lời gọi hãng |
| 6 | P3 | §14.1 `TC-43` ca (c) (dòng 1199) | Còn từ vòng 1: ca (c) không cố định trần có giá trị; trần trống ⇒ theo §3.2 #1 phải vào `PendingApproval` | Ghi "(trần có giá trị, chưa vượt)" |
| 9 | P3 | D8 (dòng 71), §6.4, §7.1 (dòng 862) | Còn từ vòng 18/12 #1 (không đo lại): số dòng trích dẫn trôi `eCommerceHttpApiHostModule.cs:94`, `eCommerceDbContext.cs:35,378` | Cập nhật một lượt hoặc trích tên symbol |
| 10 | P3 | §0 Phạm vi, §3.3 `Pending → Cancelled`, §7.2 | Còn từ vòng 18/12 #2 (không đo lại): không có ETO vào cho cạnh `Pending → Cancelled` sau backfill (quét bù `D-629` (c) của arch có, SRS §3.3 chưa nêu) | Ghi cạnh này do job đối soát COD quét (arch §5.5 (c)) |
| 11 | P3 | §6.2 `0101` | Còn từ vòng 18/12 #3 (không đo lại): thông điệp khác bản của chính mã này ở `SHP-001` | Dùng đúng thông điệp `SHP-001` |
| 12 | P3 | §7.2 "Job nhặt lại yêu cầu COD treo" (dòng 872) | Còn từ vòng 18/12 #4 (thấy lại ở v0.14): "`AttemptCount` tăng" — bảng không có cột này | Bỏ hoặc nêu cột thật |
| 13 | P3 | §8.2 #6 (dòng 955) | Còn từ vòng 18/12 #5 (thấy lại): "dựa vào `RowVersion` + `UPDATE WHERE`" — nay trái S5 (CAS theo giá trị chính là để webhook cùng hàng **không** xung đột) | Ghi B3 so `CodAmount` (S5), `RowVersion` chỉ cho `ShpCodAdjustments` |
| 14 | P3 | §3.2 #18, §6.1 `CloseUnknownAsync`, `IShipmentCodReconciler` | Còn từ vòng 18/12 #6 (không đo lại): SRS không nói `ReconcileAsync` có tự giành `shipping:cod-adjust` không (arch §3.7 đã chốt "không") | Chép câu của arch §3.7 vào §8.2 |
| 15 | P3 | §8.2 #2 (dòng 951) | Còn từ vòng 18/12 #7 (thấy lại): `WHERE Status = 'OtpSent'` (cột `int`; lần thử lại xuất phát từ `OtpFailed`) | Viết theo S5: nạp entity + `xmin` |
| 16 | P3 | §3.3 bước 1, §6.2 `0310` | Còn từ vòng 18/12 #8 (không đo lại): so cả `Declared` lẫn `Ledger` chỉ đúng khi dung sai `REC-003` = 0 | Một câu nối với `rec-003` Q10 |
| 17 | P3 | §5.2 hàng index `D-125` | Còn từ vòng 18/12 #9 (không đo lại): "không sort" chỉ đúng khi `TenantId = @uuid` | Ghi rõ điều kiện |
| 18 | P3 | §5.2 câu SQL theo kỳ, §6.1 "Thứ tự + trang" | Còn từ vòng 18/12 #10 (không đo lại): con trỏ dạng `OR` nằm ở `Filter` | Đổi sang so hàng hoặc ghi chấp nhận |
| 19 | P3 | §14.1 `TC-65` ca (6) | Còn từ vòng 18/12 #11 (không đo lại): fixture `Delivered` + `ConfirmedAtUtc = NULL` vi phạm `CK_ShpShipments_BR004` | Đổi thành `OutForDelivery` + `PendingConfirmStatus = 7` |
| 20 | P3 | §11 mục 12 | Còn từ vòng 18/12 #12 (không đo lại): "Kèm `TC-65`/`TC-66`" thiếu `TC-67` | Thêm `TC-67` |
| 22 | P3 | §14.1 `TC-23` kỳ vọng (dòng 1179) | Còn "**1** `CodDiscrepancyFoundEto`" — S3 (§7.1 :850) đã bỏ ETO này, dùng lại `ShipmentDiscrepancyFoundEto` | Đổi thành "**1** `ShipmentDiscrepancyFoundEto` (`Kind = AmountMismatch`)" |
| 23 | P3 | §8.2 bảng khoá, cột "TTL" (dòng 963-965) | Sau S1 ("`IAbpDistributedLock` không có tham số TTL"), hai khoá job vẫn ghi "**300 s**" và `ShipmentOverride` "**30 s**" | Đổi tiêu đề cột thành "Chờ giành / giữ" và ghi `SkipIfBusy` (chờ 0) cho hai khoá job |
| 24 | P3 | §8.2 hàng `shipping:shipment:{tenantId}:{shipmentId}` (dòng 965) | Ghi `SHP-003` "**dùng lại**" `ShipmentOverride`, nhưng không luồng nào của SRS/arch (§3.7 thứ tự khoá) giành khoá này | Bỏ hàng, hoặc nêu luồng nào giành và ở vị trí nào trong thứ tự khoá |
| 25 | P3 | §6.1 khối `csharp` (dòng 507) | Một `namespace eCommerce.ShippingHub.Cod;` bao cả `IShipmentCodAdjuster` (Application), `ICodProviderClient` + `IShipmentCodLedgerRepository` (Domain) — trái bảng :501-502 (S8: `eCommerce.ShippingHub.Carriers.Cod` ở Domain) | Tách khối hoặc ghi chú namespace/tầng của từng interface |
| 26 | P3 | §3.2 #16 (:210), #18 (:206), #19 (:207); §5 (:386); §7.2 (:872); §8.1 #6 (:935) | Sau S5 (entity + `xmin`, bỏ `TryApplyTransitionAsync`), các chỗ này vẫn mô tả cơ chế là "`UPDATE … SET Status … WHERE Status = @expected`" — `be` theo chữ sẽ viết `ExecuteUpdate` bỏ qua method máy trạng thái | Đổi thành "nạp entity, method máy trạng thái NÉM nếu sai cạnh, `UpdateAsync` + `xmin`; xung đột ⇒ `0309`" (như §6.1 :503) |
| 27 | P3 | §7.1 khối `D-117` mục 1 (dòng 855) | "khuôn `OrderPaymentStatusHandler`" — lớp đó không `Begin(requiresNew)`, không guard, và nuốt lỗi (không thấy đơn ⇒ `LogWarning` + `return`, `:155-163`; lệch tiền ⇒ `LogError` + `return`, `:168-187`), ngược mục 3 "NÉM ⇒ DLQ" | Ghi "khuôn chỉ ở cấu trúc lớp; **khác**: NÉM khi không thấy đơn/lệch" |
| 28 | P3 | §14.1 `TC-60` ca (f) (dòng 1216) | "job đối soát COD chạy 2 nhịp **cho tenant A** … tenant B **0** dòng bị chạm": theo `D-629`/§3.3 :224 job quét **từng tenant** ⇒ chạy job thật sẽ bù cả tenant B; kỳ vọng chỉ đúng khi gọi lõi quét bù trong `CurrentTenant.Change(A)` | Ghi rõ đơn vị gọi (lõi theo tenant), hoặc đổi kỳ vọng: tenant B được bù đúng dòng của B, 0 dòng chéo tenant |

## Không kiểm được

- **Thân ngoài diff v0.13 → v0.14:** không đọc lại theo lời gọi ORCH. P3 #9–#20 chép từ vòng 1 (gốc vòng 18/12/2026); #12, #13, #15 thấy lại khi đọc §7.2/§8.2 ở v0.14, các mục khác **không** đo lại.
- **D4:** v0.14 không thêm khối lệnh/SQL. Câu backfill §11 chỉ đo trên bảng tạm (migration EF chưa sinh — `W28-2a`).
- **CR-1 `sal-003` §7.5:** chỉ đối chiếu chữ ký hàm, mã `0013`, HTTP `409`; nội dung CR do DOCREV riêng của `SAL-003` kiểm.
- Hành vi GHN/GHTK (OTP, trần, quota) — nguồn ngoài, đã gắn 🔶/`Open` (Q1–Q4, Q9).

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lại vào bảng "Phát hiện". -->

### Vòng 1 — kiểm nhanh F1b v0.11 → v0.12 (22/12/2026): DOC-OK, 0 P1 · 1 P2 · 19 P3. Kiểm lại trên v0.14

| # vòng 1 | Trạng thái (v0.14) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | đã đóng | P2 | BR-007 (:93) có "vượt trần số lần vẫn NÉM `0304` ở bước 2 (`D-624`)" |
| 2 | đã đóng | P3 | A3 (:91) có "vượt trần số lần vẫn NÉM `0304` — E4, `D-624`" |
| 3 | đã đóng | P3 | §13 NFR-010 (:1109) "15 phút = `ReconcilePeriodSeconds` `900` (`D-605`)" |
| 4 | đã đóng | P3 | §6.3 tiêu đề (:766) "JSON hãng (chưa xác minh — Q1/Q2) và Setting (giá trị go-live người đã chốt)" |
| 5 | đã đóng | P3 | §14.3 (:1322) có ca (e) `D-624` |
| 6 | còn — chép lên #6 | P3 | `TC-43` (c) (:1199) không đổi |
| 7 | đã đóng | P3 | `D-625` — E18 (:92), §6.2 `0308` (:749), `TC-62` (b)–(d) |
| 8 | đã đóng | P3 | §13 log (:1146) có `PendingReason` ∈ {`ZeroAmount`, `ThresholdUnset`, `DailyCapUnset`, …} |
| 9–20 | còn — chép lên #9–#20 | P3 | gốc vòng 18/12/2026 #1–#12; xem cột "Vấn đề" từng dòng |

### Vòng 1 — bảng "Đã kiểm" (nguyên văn, v0.12)

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep cả tài liệu `bất kể\|vượt ngưỡng\|chưa duyệt\|đề xuất\|DEC duyệt` rồi đối chiếu từng chỗ nêu điều kiện vào `PendingApproval` và thứ tự bước 2. **Khớp:** D5 (68), Actor (85), bước 2 (90), E4 (92), §3.1 sơ đồ (166), §3.2 #1 (192), §5.2 `ApprovedBy`, §6.1 (517, 608), §6.2 route approve (685), §6.3 (807), §9 (978), §12 (1056), §13 log (1133), Q6, Q17 (1358), K4 (1369). **Lệch:** BR-007 (93) và A3 (91) | 2 phát hiện (#1 P2, #2 P3) + #3, #4, #5, #6 (P3) |
| D2 chéo tài liệu / code / D-xx | Giá trị số ↔ D-xx ↔ biên bản K1–K13 (`D-596`…`D-608`); `D-624` (4); header biên bản :6, :10; `LoyaltySettingDefinitionProvider.cs:18`, `:54` (graph) | 0 phát hiện |
| D3 cơ chế thực thi | Nhánh mới BR-007 ⇒ `TC-43` (d)(e), `TC-15`, `TC-13`; ca biên `0 → 0` | 1 phát hiện (#7 P3) |
| D4 SQL chạy được | Diff không thêm khối lệnh | không có khối sql mới — không chạy |
| D5 test/probe/tệp có thật | `LoyaltySettingDefinitionProvider.cs:18,54`; TC-43 (d)(e), TC-13, TC-15, TC-10, TC-16; biên bản `gd3-3` dòng 10 | 0 phát hiện |
| D6 nhãn tin cậy | Nhãn "chưa xác minh với hãng" (Q2, Q3, Q4); chữ "đề xuất" lỗi thời | 2 phát hiện (#3, #4 — P3) |
| D7 14 quy tắc + đối chiếu Nhanh | Không NFR mới; `0304` NÉM; `QuyDong()`; Mermaid; dòng Đối chiếu `D-596…D-608, D-624` | 1 phát hiện (#8 P3) |

### Vòng kiểm nhanh v0.11 (18/12/2026): DOC-OK, 0 P1 · 0 P2 · 12 P3 — cả 12 còn, đã chép thành #9–#20 ở vòng 1 và vòng này

Các vòng trước nữa (v0.7–v0.9): mọi P1/P2 đã đóng (xem lịch sử git của tệp này).

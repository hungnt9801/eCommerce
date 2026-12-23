# SHP-003 — `ba` không ghi được `SHP-003-arch.md` (N290, 23/12/2026)

> **Đã đóng (N290):** nội dung đã áp vào SHP-003-arch.md; giữ làm lịch sử vì handover và review trỏ tới (D-647).

- **Chặn ở đâu:** vùng ghi của `ba` loại `docs/features/**/*-arch.md` (`.claude/scopes.json`). Phần arch của việc N290 **chưa** sửa.
- **Đã đọc:** `SHP-003-arch.md` toàn văn trừ §4; code các lát `72a03451` (2d2), `1865313e` (2e), `7d9aeaef` (2f); `D-637`…`D-642`.
- **Cần gì:** `arch` thay các đoạn dưới đây rồi xoá tệp này. Chỉ sửa chữ cho khớp code, không áp `D-638`, `D-640`, `D-641`, `D-642`.
- **Đã làm trong lúc chờ:** mục "Trạng thái triển khai" của SRS, nhãn `kind` của `XC-005`.

Số dòng là của `SHP-003-arch.md` tại `a1c69978`.

## Đầu tệp — thêm sau dòng 9

> N290 (sau lát `W28-2d2` `72a03451`, `W28-2e` `1865313e`, `W28-2f` `7d9aeaef`) — **chỉ sửa chữ cho khớp code**: §3.1, §3.2, §3.5, §3.7, §5.1, §5.4–§5.6, §6; §5.5 ghi `D-639` (3)–(6). `D-638`, `D-640`, `D-641`, `D-642` còn đề xuất, **không** áp; vẫn là vòng 4.

## §3.1 — thay đoạn "Hiện trạng" (dòng 141)

**Hiện trạng (N290, sau `W28-2d2` `72a03451`):** đủ **8** method của bảng dưới, đều có hiện thực (`IShipmentCodAppService.cs:11-45`; test đếm `ShippingHubCodAdjusterTests.cs:1128`).

## §3.2 — thay cả đoạn (dòng 163)

**Hiện trạng (N290):** đủ 8 route đúng SRS §6.2 (`close-unknown` và `cod-reconcile` — `ShipmentController.cs:216-228`). `ShippingHubLat2f2Tests.cs:61` đếm **27** action controller; `:63` giữ `19` (đếm method `IShipmentAppService`). Ma trận `401`/`403`/đúng quyền đủ 8 dòng (`ShippingHubCodHostTests.cs:567-594`); ba `POST` cần hãng (yêu cầu, xác thực, duyệt) với đúng quyền dừng ở `400` `0101` vì chưa có adapter.

## §3.5 — sửa một cụm (dòng 193)

`AsNoTracking, LINQ join …` ⇒ `LINQ join … chiếu thẳng ra cột cần đọc (không theo dõi entity)`. Thêm cuối đoạn: "✅ `W28-2e` (`CodLedgerReader.cs:29-66`)."

## §3.7 — thay phần hiện trạng của gạch đầu dòng "Metric" (dòng 234)

**Hiện trạng (N290):** cả 6 tên đã đăng ký và **đều có điểm phát**, `ChuaCoNoiPhat` không còn tên `shipping_cod_*`. `shipping_cod_collected_amount_total` phát ở hai nơi chuyển `Collected`: handler `ShipmentDeliveredEto` (`ShipmentCodRecordHandlers.cs:121`) và quét bù (`CodReconcileJob.cs:333`). `shipping_cod_pending_amount` ghi cuối mỗi nhịp `CodReconcileJob`, là tổng `Pending` của mọi tenant (`CodReconcileJob.cs:158-166`); không tính được ⇒ không ghi, giữ số cũ. Trước WP-29 không dòng nào đạt `Collected` (`D-627`) nên counter đứng ở 0.

## §5.1 — khối "Luật khoá + ngắt kết nối" (dòng 289–291)

- Tiêu đề: `(code W28-2b2, W28-2c đã theo; W28-2d1/W28-2d2 PHẢI theo)` ⇒ `(mọi lát đã theo)`.
- (i) `ShipmentCodAdjuster.cs:137-139` ⇒ `:140-142`.
- (ii) `ShipmentCodAdjuster.cs:135`, `:259`, `:320` ⇒ `:138`, `:262`, `:323`, `:365`; thêm "hai job: `CodReconcileJob.cs:285`, `CodStaleRequestJob.cs:189`; đối soát tay: `ShipmentCodReconciler.cs:92`".

## §5.4 — thay gạch đầu dòng "CloseUnknown" (dòng 341)

- **CloseUnknown** (`ShipmentCodAdjuster.CloseUnknownAsync(Guid adjustmentId, string? reason, IShipmentCodReconciler reconciler)`, `ShipmentCodAdjuster.cs:357-382`; bộ đối soát truyền qua tham số vì chỉ đường này cần): `Reason` ⇒ `0312`; không `Unknown` ⇒ `0302`; giành `CodAdjustment` (chờ `LockWaitSeconds`; hết ⇒ `Lock:0001`); đọc lại trong khoá, job đã kết luận trong lúc chờ ⇒ `0302`; gọi `ReconcileCoreAsync(shipmentId, "man:yyyyMMddHHmm")` **một** lần. Yêu cầu hết `Unknown` (#12/#13) ⇒ giữ kết quả đó và trả; vẫn `Unknown` (#17) ⇒ UoW `→ Failed` + `ClosedBy/At` + `FailureReason` + `CodAdjustmentFailedEto`. **Không** sửa `CodAmount`, **không** đóng `Discrepancy`. Cả hai nhánh ghi dấu vết audit.

Số dòng cùng mục đã dịch: Verify `:248-285` ⇒ `:251-288`, `:255-256` ⇒ `:258-259`, `:274-275` ⇒ `:277-278`; Approve `:304-334` ⇒ `:307-337`.

## §5.5 — thay cả mục (dòng 345–349)

✅ `W28-2d2` (`72a03451`).

- **`ReconcileCoreAsync(Guid shipmentId, string runId)` → `CodReconcileResultDto`** (`ShipmentCodReconciler.cs:101-165`): bên gọi **đã** giữ khoá `CodAdjustment`, hàm không giành khoá. `runId` do bên gọi đưa: job = `yyyyMMddHHmm`, đối soát tay và đóng tay = `man:yyyyMMddHHmm`; giá trị này ghi vào dòng lệch. Ba bên gọi: `CodReconcileJob`, `ReconcileAsync(Guid shipmentId)` (đối soát tay, tự giành khoá; `0301` khi vận đơn không có hoặc chưa có mã hãng), `CloseUnknownAsync` (§5.4). Kết quả `CodReconcileOutcome`:

  | Hãng trả | Ghi | Kết quả |
  |---|---|---|
  | (không có yêu cầu `Unknown`) | 0 ghi, 0 gọi hãng | `NothingToReconcile` |
  | số mới, so-và-đặt §5.3 thành công (#12, gồm luật "thiếu dòng" `D-629`) | `→ Confirmed` + ETO | `Confirmed` |
  | số mới, so-và-đặt lệch (#17 (c)) | giữ `Unknown` + `AmountMismatch` | `LedgerChanged` |
  | số cũ (#13) | `→ Failed` + `CodAdjustmentFailedEto` | `Failed` |
  | khác cả hai, hoặc khác loại tiền (#17 (a)) | giữ `Unknown` + `AmountMismatch` | `AmountMismatch` |
  | không đọc được (#17 (b)) | giữ `Unknown`, **0** dòng lệch mới | `NotReadable` |

- **Không đọc được số hãng (`D-639` (5)):** gồm hãng chưa cấu hình đủ (`0101` từ `CodProviderGate`, kể cả `SupportsReadBackCod != true`), client ném lỗi, hoặc hãng không trả số tiền. Log `Warning` + `shipping_reconcile_failed_total`, **không** ném. Không ghi `AmountMismatch` vì dòng này bắt buộc hai số tiền; yêu cầu vào `Unknown` theo §3.2 #10/#11 đã có sẵn một dòng lệch.
- **`CodReconcileJob`** (nhịp Setting `ShippingHub.Cod.ReconcilePeriodSeconds`): liệt kê cặp tenant × hãng **còn việc**; mỗi cặp giành `CodReconcileRun` (`SkipIfBusy`; bận ⇒ log `Warning` + `lock_skipped_total{module="shipping"}`), rồi theo thứ tự:
  1. Đối soát yêu cầu `Unknown`, mới trước; mỗi vận đơn giành `CodAdjustment` chờ 0, bận ⇒ bỏ lượt.
  2. Quét bù (a): dòng `Pending` có `ReconLineId`, vận đơn `Delivered` + `ConfirmedAtUtc` ⇒ `DanhGiaLaiKhiVanDonXacNhan`, mỗi dòng một UoW.
  3. Quét bù (b) (`D-629`): vận đơn có `ProviderTrackingCode` mà thiếu dòng `ShpCodRecords` ⇒ `DamBaoDongAsync`, mỗi vận đơn một UoW `requiresNew` bọc bằng `RetryOnInsertRaceAsync` (§5.6); không SQL thô xuyên tenant.
  4. Quét bù (c): vận đơn `Cancelled`/`Returned` còn dòng `Pending` ⇒ `Cancelled`.

  Lỗi một vận đơn hay một cặp không chặn phần còn lại. Trần `MaxMoiNhip = 100` cho **mỗi** loại việc / cặp / nhịp; trần này với yêu cầu `Unknown` là nợ P3 `D-639` (7).
- **`CodStaleRequestJob`** (khoá `CodAdjustRetry` `SkipIfBusy`; mỗi yêu cầu giành `CodAdjustment` chờ 0 và đọc lại trong khoá; 0 gọi hãng; trần 100/tenant/nhịp), đích chọn ở **một** chỗ (`ChonDich`, `D-637` (1)):
  - `Requested` quá `StaleRequestMinutes` ⇒ `Unknown` + `CodAdjustUnknown`. Mốc tính là `ApprovedAtUtc ?? RequestedAtUtc` (`D-639` (3)): yêu cầu phải duyệt chỉ vào `Requested` lúc được duyệt.
  - `OtpSent`/`OtpFailed` quá `OtpExpiresAtUtc` ⇒ `OtpExpired` + `CodAdjustmentFailedEto`, 0 dòng lệch.
  - **Không** đụng `PendingApproval`.
  - Dùng chung nhịp `ReconcilePeriodSeconds` với job đối soát, không có Setting riêng (`D-639` (4)). OTP quá hạn vì vậy đóng trễ tối đa một nhịp; `VerifyAsync` vẫn tự đóng ngay.
- **Guard trong hai job:** `IIdempotencyGuard` không gán tenant cho bản ghi (§5.6) ⇒ guard chạy ở ngữ cảnh host, khoá mang tenant: `CodReconcile:{tenant|host}:{provider}:{runId}` và `CodAdjustRetry:{tenant|host}:{adjustmentId}:{runId}`; phần ghi đổi sang tenant trong UoW riêng.
- **Mức log (`D-639` (6)):** đường người gọi `Information`. Trong vòng lặp job, việc thành công ghi `Debug`; việc cần chú ý ghi `Warning`/`Error`. `CodReconcileJob` ghi **một** dòng `Information` tổng cho nhịp có việc. Hai worker còn ghi `Information` lúc bắt đầu và kết thúc mỗi nhịp, kể cả nhịp rỗng, theo khuôn các worker ShippingHub khác.
- Hai worker `CodReconcileWorker`, `CodStaleRequestWorker` đăng ký ở `ShippingHubApplicationModule.cs:89-90`, sau cùng cờ `ShippingHub:Workers:Enabled` (`D-534`).
- **Chưa áp, chờ người ký:** `D-638` (lượt OTP dở dang), `D-641` (chờ đủ lâu mới kết luận từ số cũ).

## §5.6 — hai chỗ (dòng 353, 355)

- `(đã bọc: handler Created, xác nhận §5.3; quét bù W28-2d2 cũng phải bọc)` ⇒ `(đã bọc: handler Created, xác nhận §5.3, quét bù §5.5)`.
- `Chạy ở host chỉ là né tại handler này` ⇒ `Chạy ở host chỉ là né tại handler này, hai job §5.5 và handler Sales`.

## §6 — bảng chia lát (dòng 369–371, 373)

- `W28-2d2`: thêm "✅ **xong** (N290: `72a03451`; hai ca `D-639` (3)(5): `a1c69978`)". Bỏ cụm "**Nợ P3:** …" và thay bằng "Nợ P3 log sai của `TryMarkUnknownAfterWriteFailureAsync` đã trả (`ShipmentCodProviderStep.cs:163-170`)".
- `W28-2e`: thêm "✅ **xong** (N290: `1865313e`)".
- `W28-2f`: thêm "✅ **xong** (N290: `7d9aeaef`; `OrderCodAdjustmentHandler`). Handler NÉM đúng `TC-36`; hệ quả chặn inbox là nợ chặn phát hành (`D-639` (1), đề xuất `D-640`)".
- Dòng 373: thay cả đoạn bằng "Mọi lát `W28-2a`…`W28-2f` đã xong. Nợ còn lại: mục "Trạng thái triển khai" của SRS."

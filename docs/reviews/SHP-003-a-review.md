# Review code `SHP-003` — lát A/3: đường ghi tiền — 23/12/2026

- Nhánh: `feat/gd3-wp28-cod` · base `15434a72` · head `6bbda497`
- Diff lát A: 25 tệp, +2339/-8 dòng (0 migration trong lát; WP nhiều lát theo `D-216`, không tính là vượt phạm vi)
- SRS: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (đã đọc §3.1–§3.3, §12) · arch `SHP-003-arch.md` §5 · `D-637`…`D-643`
- Ngoài lát, chỉ đọc để lần đường lỗi: `CodStaleRequestJob.cs`, `ShipmentCodReconciler.cs`, `CodReconcileJob.cs` (`QuetHuyAsync`), `ShipmentCodRecordProvisioner.cs`, `ShipmentCodRecordHandlers.cs`, `IdempotencyGuard.cs`
- Cách kiểm: đọc code. Lượt này **không** chạy build, test hay ca tái hiện nào.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | 15 cạnh của máy trạng thái khớp §3.2; chuyển sai đều ném; thứ tự kiểm khớp arch §5.1/§5.4. Lệch BR-011 ở #1 |
| B. Tiền | `decimal` + số nguyên đồng; không so `decimal` bằng `==`; so-và-đặt `CodAmount`, sổ COD và ETO nằm trong một UoW |
| B. Idempotency + khoá | Phát lại tra theo dòng trước guard; khoá giữ suốt lời gọi hãng; job và người bấm dùng chung `cod-adjust`; duyệt/từ chối đồng thời do `xmin` chặn. Lỗ còn lại: #1 |
| C. Quyền + tenant | `[Authorize]` cấp class và từng method, ở cả controller lẫn app service; 5 quyền đã định nghĩa; đọc qua bộ lọc tenant, không có `IgnoreQueryFilters` |
| C. OTP | `[DisableAuditing]` trên DTO; không vào khoá, payload guard, log, DB, ETO; thông điệp hãng bị che đúng chuỗi OTP đã gửi trước khi đi tiếp |
| D. Test | Có ca cho lỗi ghi một lần/hai lần và `xmin` trên dòng yêu cầu; **không** có ca `xmin` trên dòng `ShpCodRecords` lúc xác nhận (#1) |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodAdjustmentWriter.cs:45-48` · `ShipmentCodProviderStep.cs:140`, `:282` | Xung đột `xmin` của **dòng khác** (`ShpCodRecords`) bị đổi thành "luồng khác đã ghi yêu cầu này" ⇒ lưới `D-637` (2) bỏ qua. Hãng đã áp số mới, yêu cầu vẫn `OtpSent`, không `Unknown`, không dòng lệch | Xem "Đường tới lỗi #1" | Xem "Đề nghị #1" |
| 2 | P3 | `ShipmentCodProviderStep.cs:97-103` | Hãng đã gửi OTP mà lần ghi `OtpSent` lỗi thì không có lưới bắt như `ChangeAsync`: yêu cầu kẹt `Requested`, khách có OTP nhưng `verify` ra `0302`. Vận đơn bị chặn (`0313`) tới khi job treo rồi job đối soát đóng. Chưa đổi tiền ở bước này | `RunAsync` → `RequestOtpAsync`: `try/catch` chỉ bọc lời gọi hãng (`:81-89`) | Dùng chung lưới của `ChangeAsync`, hoặc ghi rõ giới hạn này vào arch §5.2 |
| 3 | P3 | `ShipmentCodAdjuster.cs:313-326` | Duyệt không so lại `NewCodAmount` với trần hãng hiện hành. Trần bị hạ trong lúc chờ duyệt ⇒ vẫn gọi hãng, dựa vào hãng từ chối | `EnsureAmount` chỉ chạy ở `RequestAsync` (`:130`); `ApproveAsync` đã có `provider.MaxCodAmountMinorUnits` nhưng không dùng | Vượt trần ⇒ ném `0308` trước `Approve`, 0 gọi hãng; cần `ba` thêm vào §3.2 #2 |
| 4 | P3 | `docs/nhanh/decisions.md:665` (`D-637` (3)), `:666` (`D-638` (3)) | Bản ghi đang chờ ký mô tả chưa đúng phạm vi lỗ hở; người ký nên biết trước | Xem "Ghi chú cho người ký" | `decider`/`ba` bổ sung một câu; không đổi khuyến nghị ký |

### Đường tới lỗi #1

1. Yêu cầu có OTP đang `OtpSent`, COD 300.000 → 200.000. CSKH nhập đúng OTP. Hãng trả `Success`, đọc lại ra 200.000.
2. `TryConfirmAsync` (`ShipmentCodProviderStep.cs:246-264`) nạp dòng `ShpCodRecords` ở `:274`, đánh dấu sửa ở `:282`; câu ghi chỉ chạy ở `CodAdjustmentWriter.cs:41`.
3. Giữa hai thời điểm đó, một luồng khác commit cùng dòng `ShpCodRecords`. Có thật trong code hôm nay: `CodReconcileJob.QuetHuyAsync` (`:374`) khi vận đơn vừa sang `Cancelled`/`Returned`. Luồng này **không** giành khoá `cod-adjust`. Từ WP-29 thêm `ShipmentCodRecordDeliveredHandler` và handler `CodLineMatchedEto`.
4. EF ném `AbpDbConcurrencyException` cho dòng `ShpCodRecords`. `CodAdjustmentWriter.cs:45-47` không phân biệt dòng nào ⇒ `BusinessException 0309 (ConcurrencyConflict)`. UoW huỷ, `CodAmount` còn 300.000.
5. `ShipmentCodProviderStep.cs:140` chỉ bắt ngoại lệ **không** phải `BusinessException` ⇒ không ghi `Unknown`, không ghi `CodAdjustUnknown`. Yêu cầu vẫn `OtpSent`.
6. Hậu quả:
   - Guard đã ghi `ThatBai` (`IdempotencyGuard.cs:161`) và `OtpAttemptCount` chưa tăng ⇒ nhập OTP lại dùng cùng khoá, guard cho chạy (`:125`) ⇒ **gọi hãng lần hai** nếu vận đơn còn ở trạng thái cho đổi, trái BR-011.
   - Không nhập lại ⇒ quá hạn, `CodStaleRequestJob` đóng `OtpExpired` (hấp thụ), 0 dòng lệch. `CodReconcileJob` chỉ xét `Unknown` nên không xem lại.
   - Hãng giữ 200.000, sổ ta và đơn hàng giữ 300.000, luồng COD không báo ai.
   - Luồng không OTP tự lành: `Requested` treo ⇒ `Unknown` ⇒ đối soát.

Vì sao chưa phải P1: cửa sổ đua rất hẹp (giữa một lần đọc và một lần ghi DB), và hiện 0 adapter COD thật nên mọi yêu cầu dừng ở `0101`.

Vì sao không trùng `D-638`: `D-637` (2) giữ nguyên nhánh `xmin` với lý do "luồng kia đã ghi yêu cầu", ca `D637_2_xung_dot_xmin_giu_nhu_cu` khoá đúng giả định đó. Giả định sai khi dòng xung đột là `ShpCodRecords`. Khi khoá còn hiệu lực, không luồng nào khác ghi yêu cầu đang `OtpSent`, nên `ShpCodRecords` là nguồn xung đột dễ xảy ra nhất ở bước này. `D-638` nếu được ký và làm sẽ đỡ hậu quả (job đưa về `Unknown`), nhưng không sửa nguyên nhân.

### Đề nghị #1

Sửa được trong phạm vi `D-637`/BR-011, không cần chờ ký `D-638`:

- Trong `ChangeAsync`, gặp `0309` có `reason = ConcurrencyConflict` **sau khi hãng đã trả lời** thì cũng gọi `TryMarkUnknownAfterWriteFailureAsync`. Hàm đó đã an toàn: `EnsureInFlight` đọc lại yêu cầu ở UoW mới; yêu cầu đã có kết quả ⇒ trả `null` ⇒ ném lại lỗi gốc, không ghi đè.
- Ca `D637_2_xung_dot_xmin_giu_nhu_cu` đòi đúng **một** lần ghi nên sẽ đỏ sau khi sửa: `qa` viết lại theo hành vi mới (thử ghi `Unknown` một lần; vẫn xung đột ⇒ ném `0309` gốc). Ca `TC17_dong_da_bi_luong_khac_ghi…` phải giữ xanh nguyên vẹn. Đây là đổi chữ `D-637` (2) và arch §5.2 ("xung đột `xmin` giữ như cũ") ⇒ sửa cả hai trong cùng PR.
- `qa` thêm ca đường OTP: `CodRecordsMoc.TruocSua` ném `AbpDbConcurrencyException` đúng một lần, hãng trả `Success` + đọc lại số mới ⇒ `Unknown`, đúng một `CodAdjustUnknown`, ném `0309`, hãng giả đếm 1 lời gọi; đối soát sau đó ⇒ `Confirmed`, `CodAmount` = số mới. Theo đọc code, ca này đỏ với bản hiện tại.

### Ghi chú cho người ký (#4)

- `D-637` (3) nói phần còn hở chỉ là "tiến trình chết hoặc DB mất hẳn". Còn thêm đường #1, xảy ra khi tiến trình và DB đều bình thường. Mô tả hiện tại **nhẹ hơn** thực tế.
- `D-638` (3) nói nhập OTP lại khi còn hạn sẽ gọi hãng lần hai. Điều đó chỉ đúng khi guard kịp ghi `ThatBai`. Tiến trình chết thì bản ghi guard còn `DangXuLy` ⇒ lần nhập lại ra `eCommerce:Messaging:0002`, 0 lời gọi (`IdempotencyGuard.cs:119-122`). Hậu quả `OtpExpired` im lặng vẫn đúng.

## Đồ thị

- `graph: codegraph_explore "CodAdjustmentWriter.Conflict ConcurrencyConflict callers TryTransitionAsync TryConfirmAsync UpdateCodRecordAsync QuetHuyAsync ShipmentCodRecord writers"` → `TryConfirmAsync → TryTransitionAsync → Conflict`; `Conflict` được gọi từ 3 tệp.
- `graph: codegraph_explore "Shipment CodAmount writers TrySetCodAmountAsync CapNhatAmountKhiDoiCod HuyTheoVanDon callers ShipmentCodAdjuster"` → `TrySetCodAmountAsync` chỉ có một nơi gọi trong code sản phẩm (`TryConfirmAsync`): đúng "một cửa" D9.

## Kết luận

0 P1 · 1 P2 · 3 P3. P2 #1 chạm tiền và idempotency nên theo luật vai REV là `CHANGES`.

VERDICT: CHANGES

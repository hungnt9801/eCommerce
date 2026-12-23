# Review code `SHP-003` — báo cáo tổng, vòng 2 — 23/12/2026

- Nhánh: `feat/gd3-wp28-cod` · base `15434a72` · head `da9253d4`
- Vòng 1 (head `6bbda497`), ba lát: [`a`](SHP-003-a-review.md) đường ghi tiền · [`b`](SHP-003-b-review.md) đối soát, job, sổ, Sales, schema · [`c`](SHP-003-c-review.md) Web Admin. Kết quả: 0 P1, 4 P2, 13 P3
- Vòng 2 đọc: `git diff 1a3fd31d HEAD` (12 tệp, +368/-42) và code quanh chỗ sửa. **Không** đọc lại toàn bộ diff của WP
- SRS: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` ("Trạng thái triển khai", §3.2, §6.2) · arch `SHP-003-arch.md` §5.2, §5.6 · `D-645`, `D-646`
- Tự chạy: `dotnet test test/eCommerce.Tests --no-build --filter "FullyQualifiedName~ShippingHubCod"` ⇒ 373/373. Các số khác trong báo cáo là số của `qa`/ORCH ở testplan, **không** đo lại

## Bốn P2 của vòng 1

| Phát hiện | Nội dung | Bản sửa | Trạng thái |
|---|---|---|---|
| a#1 | Xung đột `xmin` của `ShpCodRecords` sau khi hãng đã áp số mới ⇒ không `Unknown`, không dòng lệch | `D-645`: `ShipmentCodProviderStep.cs:141`, `:150-151` | **Hết** |
| b#1 | Lỗi thoáng qua để lại guard `DangXuLy`, đứng inbox tới 7 ngày | `D-646`: `ShipmentCodRecordHandlers.cs:45-62` | **Hết** |
| c#1 | Sau `0308`, gửi lại cùng form ra `Messaging:0001` mà màn không chỉ cách thoát | `S0308`, `M0001` (vi, en) + ca e2e | **Hết** ở form yêu cầu; câu mới lệch ngữ cảnh ở hộp duyệt, xem #1 |
| c#2 | Ca e2e nhấn `Escape` khi lời gọi chưa xong | `11-cod-thu-ho.spec.ts:148` chờ nút bật lại | **Hết** |

## Đã kiểm ở bản sửa

| Nhóm | Kết quả |
|---|---|
| `D-645`: ghi đè nhầm kết quả đã có | Không. `MarkUnknownAsync` nạp lại yêu cầu ở UoW mới; `EnsureInFlight` (`:365-369`) ném khi yêu cầu đã rời `Requested`/`OtpSent`; ghi xen giữa lúc nạp và lúc lưu thì `xmin` của chính yêu cầu chặn. Cả hai trường hợp ném lại `0309` gốc, 0 dòng lệch |
| `D-645`: bắt quá rộng | Không. Chỉ nhận `0309` có `reason = ConcurrencyConflict`; `0309` của `Unknown` đã ghi xong không có `reason` nên không vào lưới lần hai. Không có đường nào gọi hãng lần nữa. `RequestOtpAsync` và `BeginOtpAttempt` không đổi |
| `D-645`: hãng báo OTP sai hoặc từ chối mà lần ghi xung đột | Cũng thành `Unknown`: thận trọng hơn thực tế nhưng đối soát đọc số cũ rồi đóng `Failed`. Không sai tiền |
| `D-646`: lỗi hoặc chết giữa chừng | Guard và dòng sổ cùng transaction, ném trước `CompleteAsync` ⇒ huỷ cả hai. Đo trên PostgreSQL, host và có tenant: 0 bản ghi guard, 0 dòng sổ, giao lại được |
| `D-646`: thua đua chèn dòng sổ | `RetryOnInsertRaceAsync` bọc ngoài cả UoW ⇒ lần hai chạy từ đầu, thấy dòng của luồng kia. Ca `23505` thật xanh, không sửa ca |
| `D-646`: `ThatBai` che lỗi gốc | Không làm hỏng nhánh chạy lại đã đo. Trường hợp "che bằng `23505` cùng tên" mà arch ghi chưa đo là vô hại: `LaTrungTheoTen` chỉ xét tên index nên vẫn chạy lại. Lỗi che loại khác ⇒ ném ra, UoW huỷ, inbox giao lại |
| `D-646`: đua chèn bản ghi guard | Khoá phân tán nhả trước khi commit, nên hai lần giao song song có thể cùng chèn guard. UNIQUE chặn lần sau ⇒ ném, giao lại thì thấy `HoanThanh`. Tự lành, cùng khuôn handler Sales |
| `D-646`: tenant | Guard ở host, khoá mang tenant; phần ghi đổi sang tenant của sự kiện trong cùng UoW, bộ lọc theo tenant hiện hành |
| Chuỗi FE | `khoaLoiCod` có ba nơi hiện: `CodActions` (form, hộp thoại, ngoài hộp) và `DiscrepancyTable`. `0001` chỉ tới được từ form yêu cầu: payload của `verify` suy ra từ chính khoá, duyệt/từ chối không có guard. Ô nhập quá dài dùng chuỗi riêng |
| Test | Không nới. `D637_2_…` đổi 1 thành 2 lần ghi đúng theo `D-645`; khẳng định "0 dòng lệch" chuyển sang PostgreSQL vì UoW giả không rollback. Số UoW 3 thành 2 đúng theo `D-646`, vẫn so bằng. Ca integration dùng trigger làm UPDATE chạm 0 hàng: đúng đường EF báo xung đột. Negative control NC-13…NC-15b: 6/6 đỏ rồi xanh, có ghi khẳng định đỏ |
| Tài liệu | Arch §5.2, §5.6 khớp code; SRS không cần đổi chữ vì hành vi vẫn đúng BR-011 và §3.3 |

## Phát hiện mới của vòng 2

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P3 | `apps/admin-web/components/shipping/CodActions.tsx:260`, `:406-441` · `messages/vi.json:1886` | Câu mới của `S0308` hiện cả ở hộp **duyệt**. Hãng không cần OTP mà từ chối số tiền lúc duyệt ⇒ người duyệt đọc "Đóng hộp thoại và mở lại để gửi số mới", trong khi hộp này không có ô nhập và yêu cầu đã `Failed` | `ApproveAsync` → `RunAsync` → `CloseAsync` (`AmountInvalid`) ⇒ `0308`; `KhoiLoiCod` dùng một câu cho mọi hộp | `fe`: ở hộp duyệt và OTP, báo "yêu cầu đã đóng, tạo yêu cầu mới". Trước khi bật adapter |
| 2 | P3 | `ShipmentCodRecordHandlers.cs:45-55` · `IdempotencyGuard.cs:157` | Thua đua chèn dòng sổ rồi tự lành vẫn cộng 1 vào `messaging_inbox_failed_total`, vì vòng chạy lại nay nằm ngoài guard | Trước `D-646` vòng này ở trong `xuLy` nên guard không thấy lỗi. Tìm trong `*.md`, `*.yml`, `*.json`: chưa có cảnh báo nào dùng metric này | `ops` ghi vào runbook `W28-5`: cộng lẻ tẻ là bình thường |
| 3 | P3 | `shp-003-cod-thu-ho-doi-cod.md:1518`, `:1526`, `:1531` · `docs/inbox/SHP-003-blocked.md` | Bảng nợ đã cũ: dòng 8 (`IIdempotencyGuard`) không có dấu 🔴 và không có mốc dù là nợ chặn phát hành; dòng 16 và 21 ghi chưa qua QA/REV, chưa có test tương tác. Tệp inbox yêu cầu sửa arch còn nằm trong cây, chưa theo dõi | Đọc SRS; đầu arch đã ghi phần N290 | `ba` cập nhật ba dòng; `arch` đối chiếu rồi xoá tệp inbox. Trước khi đóng WP-28 |

## P3 còn mở từ vòng 1

Đã đóng: a#4 (`D-645` (5) đính chính cho người ký), b#4 (`D-646` (5)). Còn 11 mục:

| Mục | Nội dung | Chủ đề xuất · mốc |
|---|---|---|
| [a#2](SHP-003-a-review.md) | Hãng đã gửi OTP mà lần ghi `OtpSent` lỗi ⇒ kẹt `Requested` | `be` · trước khi bật adapter |
| [a#3](SHP-003-a-review.md) | Duyệt không so lại trần của hãng | `ba` + `be` · trước khi bật adapter |
| [b#2](SHP-003-b-review.md) | Câu liệt kê của `CodReconcileJob` không dùng được index theo `ShipmentId`; chưa đo kế hoạch | `be` + `qa` (`EXPLAIN`) · **trước phát hành** (job chạy cả khi chưa có adapter) |
| [b#3](SHP-003-b-review.md) | Dòng lệch cũ còn mở che số của lần lệch sau | `ba`/`arch` · trước khi bật adapter |
| [c#3](SHP-003-c-review.md) | `500` không mã báo "không thực hiện được" dù lệnh có thể đã tới hãng | `fe` · trước khi bật adapter |
| [c#4](SHP-003-c-review.md) | OTP quá hạn mà hộp OTP vẫn bấm được | `fe` · trước khi bật adapter |
| [c#5](SHP-003-c-review.md) | Bấm Từ chối, vòng xoay hiện ở nút Duyệt | `fe` · trước khi bật adapter |
| [c#6](SHP-003-c-review.md) | Hộp thoại thiếu `description`; ô OTP không gửi bằng Enter | `fe` · trước phát hành |
| [c#7](SHP-003-c-review.md) | Ca OTP không quét log BFF; `0302` giả lập sai mã HTTP | `qa` · `W28-5` |
| [c#8](SHP-003-c-review.md) | Màn lệch mặc định một loại, không báo còn hai loại khác | `fe`, CR của `D-643` · trước khi bật adapter |
| [c#9](SHP-003-c-review.md) | `COD_E2E_DEV=1` ghi đè `.next` | `qa` · khi chạm tệp |

## Nợ chặn phát hành đã ghi (không phải phát hiện mới)

| Nợ | Nội dung | Chờ |
|---|---|---|
| `D-638` | Lượt OTP đã mở mà chưa có kết quả vẫn đóng `OtpExpired` (tiến trình chết hoặc mất DB). `D-645` **không** phủ trường hợp này | chữ ký người |
| `D-640` | Handler Sales gặp lỗi tất định thì chặn cả inbox. Handler tạo dòng sổ cũng vậy với `0301` (`D-639` (2)) | chữ ký người; `XC-002` DLQ |
| `D-641` | Đọc thấy số cũ là đóng `Failed` ngay, sai khi hãng áp trễ | chữ ký người |
| `D-642` | Tạo lại vận đơn khi đổi COD còn dở ⇒ mang COD cũ | chữ ký người |
| `IdempotencyGuard` | Không gán tenant cho bản ghi (module `Messaging`); guard của yêu cầu và `verify` còn dính, các nơi khác né bằng ngữ cảnh host | người |

**Cấm bật adapter COD thật** khi `D-638`, `D-640`, `D-641`, `D-642` chưa có kết luận. Chưa có cổng máy giữ điều này.

## Chưa đo, phải có trước khi đóng WP-28 (`W28-5`/G6)

- Cả bộ integration sau bản sửa: mới chạy tập lọc COD 95/95. WP có migration nên phải chạy nguyên bộ (948 ca theo số tính).
- Playwright nguyên bộ 43 ca: sau bản sửa chỉ chạy cấu hình COD, 30/30 (10 ca × 3).
- Ảnh chuẩn, axe và `pnpm build` trên Linux.

## Đồ thị

- `graph: codegraph_explore "ShipmentCodProviderStep ChangeAsync TryMarkUnknownAfterWriteFailureAsync TryConfirmAsync CodAdjustmentWriter Conflict EnsureInFlight"` → `ChangeAsync → TryMarkUnknownAfterWriteFailureAsync → MarkUnknownAsync → EnsureInFlight → Conflict`; `ChangeAsync` chỉ được gọi trong chính lớp này.
- `graph: codegraph_explore "ShipmentCodRecordCreatedHandler HandleEventAsync IdempotencyGuard ThucThiAsync RetryOnInsertRaceAsync DamBaoDongAsync"` → `HandleEventAsync → RetryOnInsertRaceAsync`, `→ ThucThiAsync → ProvisionAsync → DamBaoDongAsync`; không còn UoW thứ hai.
- `graph: codegraph_explore "ShipmentCodAdjuster ApproveAsync RunOnceAsync FindReplayAsync VerifyAsync"` → `ApproveAsync → RunAsync`, không qua `RunOnceAsync`: `0308` tới được hộp duyệt, `0001` thì không.

## Kết luận

Cả 4 P2 đã hết, bản sửa không sinh P1 hay P2 mới. Còn 14 P3 (3 mới, 11 cũ), không mục nào chặn merge. `PASS` là cho code của `SHP-003`; nợ chặn phát hành và các phép đo ở trên giữ nguyên.

VERDICT: PASS

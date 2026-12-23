# Review code `SHP-003` — lát B/3: đối soát, job, sổ COD, Sales, schema — 23/12/2026

- Nhánh: `feat/gd3-wp28-cod` · base `15434a72` · head `6bbda497`
- Diff lát B: 31 tệp, khoảng 2.150 dòng trừ migration (WP nhiều lát theo `D-216`, không tính là vượt phạm vi)
- SRS: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` (§3.3, §7.1, §8, "Trạng thái triển khai") · arch `SHP-003-arch.md` §5.5, §5.6 · `D-606`…`D-643`
- Ngoài lát, chỉ đọc để lần đường lỗi: `IdempotencyGuard.cs`, `EfCoreIdempotencyStore.cs`, `eCommerceEntityFrameworkCoreModule.cs`, `ShipmentCodProviderStep.cs`, `CodAdjustmentWriter.cs`, `ShipmentReconciler.cs`
- Cách kiểm: đọc code. Lượt này **không** chạy build, test, `EXPLAIN` hay ca tái hiện nào.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| Đua job ↔ người bấm | Hai job giành `cod-adjust` chờ 0 cho mỗi vận đơn và đọc lại yêu cầu trong khoá; mất khoá giữa chừng ⇒ `EnsureUnknown`/`ChonDich` + `xmin` chặn ghi đè. Xung đột khi job xác nhận hoặc đóng yêu cầu ⇒ huỷ cả UoW, nhịp sau làm lại, tự lành |
| Hai thể hiện job | Khoá `cod-reconcile`/`cod-adjust-retry` (bỏ nhịp khi bận) + guard theo kỳ phút; có ca 4 thể hiện cùng kỳ (`TC23_4_the_hien_job_cung_ky…`) |
| UoW + tenant trong job | Mỗi dòng một UoW `requiresNew`; chỉ bước liệt kê và gauge tắt bộ lọc tenant, phần ghi chạy trong tenant của nhóm; setting hạn treo đọc trong tenant |
| Đua chèn dòng sổ | Handler, xác nhận, quét bù cùng qua `DamBaoDongAsync` + chạy lại cả UoW khi `23505`; `CodAmount` đổi trước khi đọc/chèn dòng nên không còn dòng mang số cũ |
| Handler Sales | Guard và đơn trong **một** transaction ⇒ lỗi ở bất kỳ bước nào cũng huỷ cả hai; có ca `Guard_khong_chot_duoc…`. So-và-đặt dùng `Money`, không `==` |
| Handler tạo dòng sổ | **Lỗi #1** |
| Sổ đọc `ICodLedgerReader` | Hai method đúng `D-125`/`D-563`; keyset theo `(ConfirmedAtUtc, Id)`; có ca host `TenantId NULL`, ca 1 câu SQL cho 1.000 mã. Vận đơn commit muộn có thể sót: đã ghi nợ (`handover-n290` §5 #7) |
| Schema | Expand-only: 2 bảng mới, 1 cột nullable, index; cả 4 unique mới có `NULLS NOT DISTINCT`; tiền `numeric(18,4)`; backfill chạy lại được; `Down()` đủ |
| Ranh giới, mã lỗi | `Sales.Application` chỉ thêm tham chiếu `ShippingHub.Application.Contracts`; 15 mã `03xx` + `Order:0013` đã map ở Host |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodRecordHandlers.cs:44-52` | Một lỗi DB **thoáng qua** hoặc tiến trình chết trong lúc handler `ShipmentCreatedEto` chạy để lại bản ghi guard `DangXuLy`. Mọi lần giao lại đều ném `Messaging:0002`, tới 7 ngày ⇒ đứng cả inbox của hệ thống. **Không** cần adapter COD | Xem "Đường tới lỗi #1" | Xem "Đề nghị #1" |
| 2 | P3 | `modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/CodReconcileJob.cs:405-412` | Câu liệt kê nhóm quét mọi vận đơn mọi thời kỳ, với 3 truy vấn con chỉ so `ShipmentId`. Mọi index của `ShpCodRecords`/`ShpCodAdjustments` (trừ khoá chính) bắt đầu bằng `TenantId` ⇒ không dò index theo `ShipmentId` được. Bảng lớn: có thể quét lặp, câu lệnh quá hạn ⇒ `[SHP-COD-RECON-LOI]`, cả ba quét bù và đối soát không chạy | Migration `20261222161346`, các `CreateIndex`; PostgreSQL 17 không có skip scan. **Chưa đo** kế hoạch truy vấn | `EXPLAIN` trên ~200.000 vận đơn; nếu xấu, liệt kê tenant × hãng rồi để từng nhóm tự thấy "không có việc", hoặc thêm điều kiện `TenantId` vào truy vấn con. Trả trước phát hành |
| 3 | P3 | `ShipmentDiscrepancyWriter.cs:65-71` · `ShipmentCodReconciler.cs:138-160` | Dòng lệch `CodAdjustUnknown`/`AmountMismatch` vẫn mở sau khi job đã kết luận yêu cầu. Lần đổi COD sau của cùng vận đơn lại thành `Unknown` hay lệch số ⇒ chỉ dời `LastSeenAtUtc`: 0 ETO, 0 metric, dòng vẫn mang số tiền và `adj:{id}` của lần **trước**. Kế toán đọc số cũ | Khoá "một dòng mở mỗi loại" của BR-013 (`SHP-002`) áp cho hai loại mới gắn với từng yêu cầu. Yêu cầu vẫn ở `Unknown` nên không mất dấu hoàn toàn | `ba`/`arch` chọn trước khi bật adapter: hiện số của yêu cầu đang mở trên màn lệch, hoặc cập nhật số tiền khi "thấy lại" |
| 4 | P3 | `docs/nhanh/decisions.md:667` (`D-639` (2)) · `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md:1512` | Bản ghi nợ nói handler chặn inbox khi "ném lỗi **tất định**". Handler tạo dòng sổ còn chặn inbox vì lỗi thoáng qua (#1) ⇒ mô tả **nhẹ hơn** thực tế, và wrapper DLQ của `XC-002` chưa có | #1 | Sửa #1 thì câu cũ đúng lại; không sửa thì phải bổ sung bản ghi |

### Đường tới lỗi #1

1. Tạo vận đơn thành công ⇒ `ShipmentCreatedEto` vào inbox. `HandleEventAsync` mở UoW **không** transaction (`:44`) nên `ThemAsync` (`autoSave`) commit ngay bản ghi `DangXuLy`, hạn 7 ngày (`IdempotencyGuard.cs:53`, `:138-141`).
2. Một trong ba việc xảy ra:
   - (a) Câu ghi `HoanThanh` (`IdempotencyGuard.cs:150`) lỗi **một lần**. Đối tượng trong bộ nhớ đã là `HoanThanh`, nên `ThatBai()` ở `:161` tự ném `Messaging:0004` (`IdempotencyRecord.cs:117-124`). DB giữ `DangXuLy`. Hành vi này đã được ghi ngay trong test Sales: "Guard hiện có che lỗi gốc bằng lỗi chuyển trạng thái của chính nó" (`SalesCodAdjustmentHostTests.cs`).
   - (b) DB rớt đủ lâu để cả phần chèn dòng sổ lẫn câu ghi `ThatBai` (`:162`) cùng lỗi.
   - (c) Tiến trình bị dừng cứng giữa bước 1 và câu ghi `HoanThanh`.
3. Inbox giao lại. Guard thấy `DangXuLy` còn hiệu lực ⇒ trả lỗi (`:119-122`) ⇒ handler ném `Messaging:0002` (`ShipmentCodRecordHandlers.cs:51-52`). Không có đường nào chuyển bản ghi khỏi `DangXuLy` trước hạn.
4. `InboxProcessorFailurePolicy.Retry` (`eCommerceEntityFrameworkCoreModule.cs:107`) giữ sự kiện ở đầu hàng. Theo số đo N290 ghi ở `D-639` (1)/`D-640`, một sự kiện luôn ném làm đứng cả inbox ⇒ thanh toán, đơn sàn, metric, COD đều dừng tới khi có người sửa tay `MsgIdempotencyRecords`, hoặc hết 7 ngày.

Dòng sổ thường đã chèn xong ở (a), nên việc bị chặn chỉ là lần giao lại vô hại.

Vì sao khác nợ đã ghi: `D-639` (2) và SRS dòng nợ #2 chỉ nói lỗi tất định (không thấy vận đơn). `D-640` chỉ sửa handler Sales, vốn không dính vì guard và đơn cùng transaction. Handler này là handler inbox **duy nhất** chạy guard trong UoW không transaction.

Vì sao chưa phải P1: cửa sổ mỗi sự kiện ngắn, không mất dữ liệu, sửa được bằng tay. Nhưng chạy với mọi vận đơn tạo thành công và không bị điều kiện "cấm bật adapter COD" che.

Hai job không dính: khoá guard có kỳ phút, kỳ sau là bản ghi mới.

### Đề nghị #1

- `be`: làm như `OrderCodAdjustmentHandler`: một UoW `requiresNew` **có** transaction bao cả guard lẫn `DamBaoDongAsync`; phần ghi đổi sang tenant của sự kiện trong cùng UoW đó. Lỗi hay chết giữa chừng ⇒ huỷ cả hai, lần giao lại chạy từ đầu. `23505` ⇒ huỷ cả UoW rồi chạy lại: bọc `RetryOnInsertRaceAsync` quanh **cả** UoW mới, không bên trong `xuLy`. Giữ guard nên không đổi chữ SRS §3.3; 0 migration.
- `arch`: sửa `SHP-003-arch.md` §5.6 gạch đầu dòng `ShipmentCreatedEto` cùng PR. §2.2 (dòng 118) vốn đã ghi handler tự mở UoW `isTransactional: true`, code hiện lệch dòng đó.
- `qa`: thêm ca theo khuôn `StoreHongKhiChot` của Sales cho handler này, trên PostgreSQL: ghi `HoanThanh` hỏng một lần ⇒ có ném, **0** bản ghi guard, 0 dòng sổ; giao lại ⇒ một dòng, `HoanThanh`. Theo đọc code, ca này đỏ với bản hiện tại (lần giao lại ra `Messaging:0002`). Hai ca phải giữ xanh: `ShipmentCreated_thua_dua_chen…`, `ShipmentCreated_giao_lai_khi_da_o_trong_tenant…`.

### Về phát hiện P2 của lát A

Trong lát B không có đường ghi nào khác cho cùng hậu quả. Job đối soát hay job treo gặp xung đột `xmin` đều huỷ UoW và làm lại nhịp sau. Nguồn đua ở phía lát B vẫn là ba nơi ghi `ShpCodRecords` không giữ `cod-adjust`: `QuetHuyAsync`, `QuetDaKhopAsync`, `ShipmentCodRecordDeliveredHandler`. Hai nơi sau chỉ chạy tới được từ WP-29. Sửa ở phía ghi kết quả (đề nghị của lát A) phủ cả ba.

## Đồ thị

- `graph: codegraph_explore "ShipmentCodRecordCreatedHandler HandleEventAsync ThucThiAsync ShipmentCreatedEto publish ShipmentEtoFactory.Created callers"` → `Created` được gọi từ `ShipmentSubmitPipeline.cs` (3 nơi): mọi vận đơn tạo thành công đều qua handler này.
- `graph: codegraph_explore "IdempotencyRecord ConHieuLuc BatDau DangXuLy EfCoreIdempotencyStore ThemAsync CapNhatAsync …"` → `ThatBai()` ném khi đã `HoanThanh`; `ThemAsync`/`CapNhatAsync` đều `autoSave: true`; `DangXuLy` chỉ hết hiệu lực theo `ExpiresAtUtc`.
- `gitnexus context ShipmentCodRecordCreatedHandler` → không có trong chỉ mục; dùng codegraph thay.

## Kết luận

0 P1 · 1 P2 · 3 P3. P2 #1 thuộc idempotency nên theo luật vai REV là `CHANGES`.

VERDICT: CHANGES

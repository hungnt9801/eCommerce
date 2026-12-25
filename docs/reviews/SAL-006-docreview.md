# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 12: 0 P1 · 1 P2 · 14 P3)

> Phần vừa sửa khớp code đã commit (`471c9457`, `28dfcc3a`, `980fcf97`) và khớp `D-667`…`D-672`. Ba P3 của vòng 11 đã đóng (#6, #9, #12). P2 duy nhất nằm ở arch §5.8, không chặn commit tài liệu này nhưng phải sửa **trước khi code lát `W30-2h`**. Bốn luật đổi sau khi người ký (`D-668`…`D-671`) đều ghi rõ là TẠM CHỐT; cờ hoàn qua cổng vẫn tắt mặc định.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (v1.12, bổ sung sau khi ký) · `docs/features/sales/SAL-006-arch.md` · `docs/features/cross-cutting/XC-005-observability-log-metric.md` §5.1 |
| Ngày · vòng | 25/12/2026 · vòng 12 (kiểm nhanh, chỉ phần sửa chưa commit: `git diff -- docs/features`, HEAD `980fcf97`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của ba tệp (so theo từ). Đọc thêm quanh hunk: `sal-006` 86–361, 514–819, 840–939, 1118–1141, 2855–2862, 2905–2932; arch 1–72, 105–204, 280–494, 555–576, 676–721. `decisions.md`: `D-666`…`D-672` |
| Máy | `check-feature-doc.ps1 -WP14`: `sal-006` đạt, 16/16 mục, 23/23 BR có test · `check:mermaid` 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` đạt (1892 link + 4540 backtick, 0 chết) |

graph: `codegraph_explore "ReturnRefundReconcileJob ReturnRefundReconcileWorker OrderReturnService HoanQuaCongAsync PaymentRefundPort RefundAsync OrderReturnAppService.HoanQuaCongAsync LoiChuaRoKetQua"` → `HoanQuaCongAsync` chỉ trả về khi `Succeeded`, `Failed` ⇒ `Return:0016`, còn lại ⇒ `Return:0009`; job hỏi trước rồi mới ghi, không gọi `ExecuteAsync`. Khớp arch §5.6 và SRS §3.3, §6.2, §12.
graph: `codegraph_explore "OrderRefund.GhiKetQuaCong OrderRefund.QuaCong OrderReturn.GhiKetQuaHoanQuaCong PaymentRefundRecorder GhiKetQuaCongAsync LuatGhiNhanHoanTien.Quyet VnPayRequestBuilder.DocPhanHoi"` → `Failed` thiếu mã ⇒ NÉM `Sales:0010`; thiếu mã hoàn ⇒ `PayRefunds:{id}`; phản hồi sai chữ ký vẫn ra "từ chối" và có thể kèm mã. Khớp `D-670`, `D-671`, điều kiện (vi), R13.
graph: `codegraph_explore "ReturnRefundReconcileWorker HoanQuaCongInput OrderReturnEtoBase OrderReturnEventPublisher"` → chú thích ETO đúng luật `D-668`; ETO cắt mã tương quan 64 ký tự bằng cùng hàm với phiếu (`D-666`).
graph: `codegraph_explore "OrderReturnDto GatewayRefundEnabled Refunds LastRefundAttemptNo MaxRefundAttempts LaySoLanHoanToiDaAsync"` → trần số lần đọc từ Setting, mỗi tenant có thể khác; không có trường nào trong DTO (xem #2).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So từng luật mới ở mọi nơi nhắc tới nó: "trả về nghĩa là tiền đã ra" (§1 E9/E18, §3.3, §6.1, §6.2, §7.3, §10, §12, TC-51, arch §3.5, §3.6, §5.6, §7); "không DLQ" (§1 E10, §7.1, §8.3 #8, §12, Q24, Q26); "một lần mỗi nhịp" (§3.3 #5, §7.3, Q8, arch §5.6) | 1 phát hiện (#15) |
| D2 chéo tài liệu / code / D-xx | So với code: thứ tự kiểm UoW 1, 5 method của port, bảng trả lời, dịch `Payment:0002`, job, hai nhãn metric, map Host dòng 586–601, DTO, quyền, 6 ETO. So từng khoản của `D-666`…`D-672` | 7 phát hiện (#1, #2, #6, #8, #9, #10, #13) |
| D3 cơ chế thực thi | Mỗi luật mới có test đỏ khi vi phạm; ngoại lệ đã ghi rõ là nợ: assert log `[SAL-006-HET-LUOT-CONG]`, TC-25 (iii). Việc đếm trước phát hành chưa nằm đủ trong §11 | 1 phát hiện (#14) |
| D4 SQL chạy được | Phần sửa không có khối `sql`, `bash`, `powershell` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mọi test dẫn đích danh ở TC-14, 17, 19, 25, 36, 43, 49, 50, 51, 54, 56 và arch §3.1, §11 đều có thật, đúng lớp. Số dòng mới dẫn trong `XC-005` (`:120`, `:125`, `:577`, `:585`, `:686`, `:794`, `:798`, job `:245`) đều đúng | 1 phát hiện (#4) |
| D6 nhãn tin cậy | Đếm lại: registry 68 tên; commit `980fcf97` thêm 1.024, bỏ 50 dòng không tính test: khớp. Tài liệu ghi đúng rằng bằng chứng chỉ ở mức cổng giả | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Hàng `D-666`…`D-671` có trong bảng đối chiếu và thân đã sửa đúng chỗ bảng ghi | 5 phát hiện (#3, #5, #7, #11, #12) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | arch §5.8 (dòng 409–420), §11 | **Mới.** `D-666` (3) bắt mỗi lượt job tự mở `ICorrelationIdProvider.Change(<mã mới>)` vì ngoài HTTP không ai đặt mã. §5.8 (job phiếu quá hạn, lát `2h`) không nói điều này, §11 không có hàng `D-666`. Làm đúng theo §5.8 thì `OrderReturnService.CatMaTuongQuan(null)` trả chuỗi rỗng, dòng lịch sử `NotReturned` không có mã, không lỗi nào báo: đúng lỗi `BR-SAL-006-014` mà `471c9457` vừa sửa | §5.8 thêm một câu "mỗi lượt đặt mã tương quan mới, khuôn `ReturnRefundReconcileJob.ChayAsync`"; §11 thêm hàng `D-666` (đã có: `OrderReturnCorrelationTests`; `2h`: lịch sử do job quá hạn ghi có mã khác rỗng). Sửa trước khi mở lát `2h` |
| 2 | P3 | arch §7 (dòng 460, 463), `sal-006` §10 "Hoàn tiền" (dòng 851) | **Mới.** Màn hình phải ẩn nút khi "hết lượt qua cổng", nhưng danh sách trường DTO của `2g` không có trần số lần. `MaxRefundAttempts` là Setting nên Web Admin không tự tính được; viết cứng số 3 thì sai khi shop đổi | Thêm vào danh sách trường của `2g` một trường, ví dụ `gatewayAttemptsExhausted` (server tính bằng cùng phép đếm của `KiemConLuotQuaCongAsync`) |
| 3 | P3 | `sal-006` Phiên bản (dòng 11), "Đối chiếu mô hình Nhanh" (dòng 2933 và bảng) | **Mới.** Danh sách đã đối chiếu dừng ở `D-671`; `D-672` đã áp vào E10, §12, Q8, Q26 và §15.4 nhưng không có trong danh sách, trong bảng, hay ở dòng Phiên bản | Đổi thành `D-661`…`D-672`, thêm một hàng `D-672`, nhắc ở dòng 11 |
| 4 | P3 | `sal-006` §0 (dòng 49), §8.3 bảng khoá (dòng 768, 769), §12 (dòng 914) | Còn từ vòng 11 #14, nay thêm chỗ. Số dòng dẫn đã lệch: `eCommerceMetrics.cs` tên metric nay ở `:16-258`, nhãn `:508-535`, cho phép `:537`, cấm `:544`; khoá tạo phiếu ở `OrderReturnService.cs:115`, `KhoaVaLayAsync` ở `:963`; `querydr` ở `PaymentAppService.cs:447` | Dẫn theo tên: `eCommerceMetricNames`, `eCommerceMetricTags.Allowed`/`Forbidden`, `KhoaVaLayAsync`, `PostTruyVanTrangThaiAsync` |
| 5 | P3 | `sal-006` Q17 (dòng 1125) | Còn từ vòng 11 #1 (TC-49 đã sửa): CR-2 vẫn ghi "kế hoạch code `W30-2a`" trong khi đã có code | Đổi sang "✅ `W30-2a`" |
| 6 | P3 | `sal-006` §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) (dòng 1002) | Còn từ vòng 11 #2: luật "dòng `0` + `Unset` hoặc không gửi vẫn là khớp khi gửi lại đợt" ghi nguồn `D-661`, nhưng `D-661` chỉ nói về form và controller | Ghi nguồn là "cách hiểu `D-137` (5) theo code" |
| 7 | P3 | `sal-006` §11 nhóm 4 (dòng 882) | Còn từ vòng 11 #3: 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`"; ca đổi cách xử lý từ `Restock` sang `Damaged` thì `OnHand` đã đủ, người đọc có thể bù thừa | Thêm một câu cho ca này; danh sách hiện cả ba số: đã nhận, đã ghi `CustomerReturn`, đã ghi `DamagedIn` |
| 8 | P3 | `sal-006` §8.3 #1 (dòng 753), TC-08 (ii) (dòng 969) | Còn từ vòng 11 #4: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 9 | P3 | `sal-006` BR-022 (dòng 117) | Còn từ vòng 11 #5: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 10 | P3 | `sal-003` cạnh 5 (dòng 245) | Còn từ vòng 11 #7, ngoài phần sửa: chưa nói đơn có khách bị chặn khi ghi sổ hỏng hoặc khác `VND`, chưa nói phải đi qua `OrderFulfillmentTransition` | Thêm một câu dẫn về BR-023 của `sal-006` |
| 11 | P3 | `sal-006` §7.1 (dòng 621), §36 (dòng 2907); arch §3.4 (dòng 153) | Còn từ vòng 11 #8: ba chỗ ghi `EventId` "trùng dòng `OrdReturnHistory`" không có ngoại lệ. Đợt nhận tiếp mà vẫn chưa đủ thì phát `OrderReturnReceivedEto` nhưng không có dòng lịch sử; chú thích trong `OrderReturnEtos.cs` ghi đúng | Thêm "khi lần đổi có dòng lịch sử; đợt nhận tiếp mà vẫn chưa đủ thì không có dòng" |
| 12 | P3 | `sal-006` §6.2 hàng `Sales:0010` thay `0004` (dòng 586), arch §5.5 bước 6 | Còn từ vòng 11 #10: chứng từ dài quá 128 ký tự ghi ra `Sales:0010` `409`. Gọi qua app service thì `[StringLength]` của `GhiNhanHoanTienInput` chặn trước bằng lỗi validation `400`; lý do chốt tiền dài quá 512 cũng vậy. Test của `W30-2g` viết theo bảng này sẽ đỏ | Ghi "qua API: lỗi validation `400`; `Sales:0010` là hàng rào thứ hai ở tầng miền" |
| 13 | P3 | `sal-006` §6.2 `Money:0001` (dòng 611); arch §3.6 (dòng 197), §5.5 bước 7c (dòng 324) | Còn từ vòng 11 #11, nay thêm đường qua cổng: phiếu và giao dịch khác tiền tệ ⇒ `Money:0001` cho **cả** hoàn tay lẫn qua cổng (`OrderReturnAppService.KiemTranGiaoDich` dùng chung). SRS chỉ ghi hoàn tay, arch chỉ ghi ca giao đơn | SRS: "hoàn tay (`W30-2e`) hoặc qua cổng (`W30-2f`)"; arch: thêm ca này vào hàng `Money:0001` và cột mã của bước 7c |
| 14 | P3 | `sal-006` §11, §36 (dòng 2859) | Còn từ vòng 11 #13: hai việc `ops` phải làm trước phát hành (đếm đơn có từ 2 giao dịch đã thu; liệt kê dòng `PayRefunds` chưa rõ) chỉ nằm ở §12 và §15.1. Câu "còn chờ" ở §36 thiếu việc đếm đơn khác `VND` và nợ `SAL-003-Q9` (`D-650`, chặn release) | Thêm hai hàng ở §11 theo khuôn hàng "Đơn khác `VND`"; bổ sung hai mục còn thiếu vào câu ở §36 |
| 15 | P3 | `sal-006` §3.3 #6 (dòng 250) | **Mới.** #3–#5 đã sửa theo `D-671`, #6 thì chưa: cột "guard sai" ghi `0009`, nhưng job chưa có kết quả thì bỏ qua, 0 ghi, không ném; và kết quả lấy từ `PayRefunds`, không lấy thẳng từ `querydr` | Đổi cột cuối thành "chưa có kết quả ⇒ job bỏ qua, 0 ghi"; guard ghi "đã có kết luận ở `PayRefunds`" như arch §5.4 |

## Không kiểm được

- Không đọc lại toàn văn (theo lời gọi là kiểm nhanh); kết luận các vòng trước cho phần ngoài hunk giữ nguyên.
- Không chạy `dotnet test`: chỉ xác nhận test có thật và đúng tên. Số "bộ đơn vị 6056 ca" ở §36 chưa có nguồn nào khác trong repo để đối chiếu; ORCH xác nhận bằng log build.
- HTTP `502`/`409` của hoàn qua cổng mới kiểm ở bản đồ mã của Host (TC-49 (i)); chưa đo qua route vì route thuộc `W30-2g`.
- Hành vi của VNPay thật (mã từ chối, mã hoàn, `querydr`): không có tài liệu NCC trong repo. Tài liệu ghi đúng là chưa xác minh và chặn bật cờ.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–11 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 11 (25/12/2026, đồng bộ `W30-2e` — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 14 P3)

| # vòng 11 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — TC-49 đã sửa; còn Q17 (nay là #5) | P3 |
| 2 | còn — nay là #6 | P3 |
| 3 | còn — nay là #7 | P3 |
| 4 | còn — nay là #8 | P3 |
| 5 | còn — nay là #9 | P3 |
| 6 | đã đóng — có test cờ tắt: `ReturnRefundReconcileJobTests.Co_worker_mac_dinh_tat__khong_dang_ky__log_Warning`; TC-51 dẫn lớp này | P3 |
| 7 | còn — nay là #10 | P3 |
| 8 | còn — nay là #11 | P3 |
| 9 | đã đóng — §7.1, §8.3 #8, §12 theo `D-668`, Q24 đã đóng | P3 |
| 10 | còn — nay là #12 | P3 |
| 11 | còn — nay là #13 | P3 |
| 12 | đã đóng — `D-667`: `Payment:0002` không còn ra tới client | P3 |
| 13 | còn — nay là #14 | P3 |
| 14 | còn — nay là #4 | P3 |

### Vòng 10 (25/12/2026, đồng bộ `W30-2d` — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 13 P3)

| # vòng 10 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — nay là #5 | P3 |
| 2 | còn — nay là #6 | P3 |
| 3 | còn — nay là #7 | P3 |
| 4 | còn — nay là #8 | P3 |
| 5 | đã đóng ở vòng 11 | P3 |
| 6 | còn — nay là #9 | P3 |
| 7 | đã đóng ở vòng 12 | P3 |
| 8–12 | đã đóng ở vòng 11 | P3 |
| 13 | còn — nay là #10 | P3 |

### Vòng 9 (25/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 8 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — nay là #5 | P3 |
| 2 | còn — nay là #6 | P3 |
| 3 | còn — nay là #7 | P3 |
| 4 | còn — nay là #8 | P3 |
| 5 | đã đóng ở vòng 10 | P3 |
| 6 | đã đóng ở vòng 11 | P3 |
| 7 | còn — nay là #9 | P3 |
| 8 | đã đóng ở vòng 12 | P3 |

### Vòng 8 (24/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 6 P3)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 9 | P2 |
| 2 | đã đóng ở vòng 9 | P2 |
| 3 | còn — nay là #8 | P3 |
| 4 | đã đóng ở vòng 11 | P3 |
| 5 | còn — nay là #9 | P3 |
| 6 | đã đóng ở vòng 9 | P3 |
| 7 | đã đóng ở vòng 10 (qua vòng 9 #5) | P3 |
| 8 | đã đóng ở vòng 12 | P3 |

### Vòng 7 (23/12/2026, v1.12 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 2 P3)

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 12 — ca kiểm cờ tắt đã có | P3 |
| 2 | đã đóng — §15.4 dòng 1 ghi rõ chỉ có tác dụng khi DB chưa có luật điểm | P3 |

### Vòng 6 (23/12/2026, v1.11 — kết luận lúc đó DOC-CHANGES, 0 P1 · 3 P2 · 5 P3)

| # vòng 6 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — E11, §6.2, §3.1 #6, §12 cấm đóng bất kể cấu hình; TC-21 (ii) | P2 |
| 2 | đã đóng — ADR-12, BR-016, §8.2, F13, TC-29 chỉ cấm lồng hai khoá của Sales; bảng khoá có `payments:refund:*` | P2 |
| 3 | đã đóng — hàng riêng ở §12, thông điệp mới ở §6.2, AQ12 ở §15.1; hết câu "luôn được" | P2 |
| 4 | đã đóng — §11 dẫn bốn điều kiện, AQ11 ở §15.1 | P3 |
| 5 | đã đóng — Q22, §11 không cho shop tắt cờ | P3 |
| 6 | đã đóng — §10 ba hàng | P3 |
| 7 | đã đóng — arch §10.1 dẫn §15.4 (còn sót hai dòng mới, ghi ở báo cáo của arch) | P3 |
| 8 | đã đóng — AQ11: phần giữ khoá chặn phát hành | P3 |

### Vòng 5 (23/12/2026, v1.9 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 6 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–7 | đã đóng ở vòng 6 | P2 |
| 8–13 | đã đóng ở vòng 6 | P3 |

### Vòng 4 (18/12/2026, v1.8 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 5 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–5 | đã đóng ở vòng 5 | P3 |

### Vòng 3 (21/11/2026, v1.7 — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 5 P3)

| # vòng 3 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–2 | đã đóng ở vòng 4 | P2 |
| 3–6 | đã đóng ở vòng 4 | P3 |
| 7 | đã đóng ở vòng 5 — `D-565` | P3 |

### Vòng 2 (21/11/2026, v1.6 — kết luận lúc đó DOC-CHANGES, 1 P1 · 3 P2 · 9 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 3 (`D-139`); phần đơn vị đếm đóng ở vòng 4 | P1 |
| 2 | đã đóng ở vòng 3 phần mã (`D-140`); phần HTTP đóng ở vòng 4 | P2 |
| 3 | đã đóng ở vòng 3 | P2 |
| 4 | đã đóng ở vòng 3 phần tài liệu; dòng đính chính đóng ở vòng 5 (`D-565`) | P2 |
| 5–13 | đã đóng ở vòng 3 (chỗ dẫn cũ của #6 đóng ở vòng 4) | P3 |

### Vòng 1 (v1.3 — trạng thái chốt ở vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–3 | đã đóng ở vòng 2 | P1 |
| 4 | đóng ở vòng 3 phần mã; phần HTTP đóng ở vòng 4 | P2 |
| 5–13 | đã đóng ở vòng 2 | P2 |
| 14–24 | đã đóng ở vòng 2 | P3 |

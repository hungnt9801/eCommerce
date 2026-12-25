# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 13: 0 P1 · 1 P2 · 18 P3)

> Phần thêm ở lát `W30-2g` (API) và `W30-2h` (vận đơn hoàn, job quá hạn) khớp code `953f6747`, `6d764d4f`, `8a5138f7` và khớp `D-651`, `D-656`, `D-674`. P2 duy nhất (#1): hai chỗ `D-675` yêu cầu sửa trong SRS chưa sửa. `D-673` thuộc `ADDR-003`, không đòi đổi gì ở `SAL-006`.
> `SAL-006-arch.md` có verdict riêng ở [SAL-006-arch-docreview.md](SAL-006-arch-docreview.md).

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (v1.12, bổ sung sau khi ký) · `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md` (diff chỉ có một dòng đổi: TC-32) |
| Ngày · vòng | 25/12/2026 · vòng 13 (chỉ phần đổi từ vòng 12: `git diff 270d45e7`, HEAD `8a5138f7` + cây làm việc) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của hai tệp (so theo từ). Đọc nguyên quanh hunk: `sal-006` 600–655, 685–754, 920–937, 1120–1151, 2908–3002. `decisions.md`: `D-672`…`D-675` |
| Máy | `check-feature-doc.ps1 -WP14`: đạt, 16/16 mục, 23/23 BR có test · `check:mermaid`: 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1`: đạt (1898 link + 4542 backtick, 0 chết) |

graph: `codegraph_explore "OrderShipmentReturnedHandler ReturnOverdueJob ReturnOverdueWorker OrderReturnService DanhDauQuaHanAsync OrderReturn"` → khoá guard, thứ tự xét, đường đi, ngữ cảnh host, nhịp 1 giờ, một lượt mỗi tenant mỗi ngày UTC: khớp §3.2, §7.2, §7.3, §12.
graph: `codegraph_explore "DeadLetterWriter DayVaoDlqAsync IdempotencyGuard ThucThiAsync DeadLetterReplay phat lai DLQ DeadLetterAppService"` → hết hạn 7 ngày thì guard khởi động lại với nội dung mới; mỗi dòng DLQ phát lại một lần, mỗi lần xung đột sinh dòng mới: khớp lưu ý vận hành ở §7.2.
graph: `codegraph_explore "OrderReturnsController OrderReturnAppService GetPagedAsync GetHistoryAsync OrderReturnListInput OrderReturnHistoryDto OrderRefundDto ChuyenDto"` → 12 route, quyền từng route, trường DTO, mặc định và trần phân trang: khớp §6.1, §6.2, §9.
graph: `gitnexus context OrderShipmentReturnedHandler` → không có trong chỉ mục; kết luận về handler dựa trên codegraph và đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So từng luật mới ở mọi nơi nhắc: khoá `SHP:…` (§7.2, §7.3, TC-57, §15.4, §36); `XungDotPayload` ⇒ DLQ (§7.2, §12, TC-57, §36); quyền xem (§6.1, §6.2, §9, §36); `404`/`400` không mã (§6.2, §10, §12). Không còn chỗ nào nói vận đơn khác đơn thì NÉM | 1 phát hiện (#2) |
| D2 chéo tài liệu / code / D-xx | Handler, job, guard, DLQ, controller, DTO, `docLoiApi`, `AbpClockOptions` (UTC). So từng khoản tài liệu của `D-674` (3), `D-675` (4) | 9 phát hiện (#1, #3, #4, #6, #9, #11, #12, #13, #16) |
| D3 cơ chế thực thi | Mỗi luật mới đều có test đỏ khi vi phạm; đã đọc thân TC-12, 46, 47, 55, 57 và khẳng định đúng như §14.1 ghi | 3 phát hiện (#5, #10, #17) |
| D4 SQL chạy được | Phần đổi không có khối `sql`, `bash`, `powershell` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mọi test dẫn đích danh ở TC-12, 39, 46, 47, 49, 55, 57 đều có thật, đúng lớp; 12 route có test đếm trên swagger | 1 phát hiện (#7) |
| D6 nhãn tin cậy | Nhãn ✅ của `2g`, `2h` đều có code và test đi kèm; TC-57 ghi đúng là Unit | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Cửa vào ngoài có chống trùng, khoá ghi tên đúng; bảng đối chiếu có `D-651`, `D-656`, `D-674` | 5 phát hiện (#8, #14, #15, #18, #19) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | Dòng 11 "Phiên bản / ngày"; §15.4 dòng 1257 mục (2); dòng 3002 và bảng đối chiếu | **Mới.** `D-675` (4) yêu cầu dòng 11 và §15.4 (2) trỏ `D-675`, chưa làm. Dòng 11 gán khoá chống trùng mang shop cho `D-674`, mà `D-674` không nói về khoá; §15.4 (2) không gán dòng nào. Người duyệt tra `D-674` sẽ không thấy chỗ khác chữ đã ký này | Dòng 11: tách "khoá chống trùng … (`D-675`)" khỏi `D-674`. §15.4 (2): thêm `D-675`, TẠM CHỐT. Bảng đối chiếu: thêm hàng `D-675` và thêm vào danh sách ở dòng 3002 |
| 2 | P3 | §6.2 dòng 618 và hàng `Sales:0010` thay `0004` (dòng 632) | **Mới.** Hàng `0004` nói thiếu `Disposition` ⇒ `409` có mã. `ReceiveOrderReturnLineInput.Disposition` là `string` không nullable, dự án bật `Nullable`, nên bỏ trống trường này qua API v1 thì `[ApiController]` chặn trước bằng `400` không mã (suy từ khai báo kiểu, **chưa đo**). Danh sách "Gồm" cũng thiếu độ dài tối đa của `reasonCode` 64, `reasonText` 512, `idempotencyKey` 256 | `qa` đo một `POST …/receipt` không có `disposition`. BA ghi: bỏ trống ⇒ `400` không mã; gửi `Unset` khi có số nhận ⇒ `Sales:0010`. Thêm ba giới hạn độ dài |
| 3 | P3 | `shp-002` §7.1 dòng 758, bảng đối chiếu dòng 1369 | **Mới.** TC-32 đã ghi vế Sales có code, nhưng dòng 758 vẫn ghi consumer của `ShipmentReturnedEto` là "⬜ kế hoạch — chủ BA `SAL-003`", dòng 1369 ghi "consumer Sales ⬜ kế hoạch" | Ghi `ShipmentReturnedEto` ✅ từ `SAL-006` `W30-2h`; `ShipmentDeliveredEto` và `ShipmentStatusChangedEto` giữ ⬜ |
| 4 | P3 | `XC-005` §5.1 (dòng 193) và bảng nơi phát (dòng 574) | **Mới.** `messaging_inbox_failed_total` nay có nơi phát thứ hai (`OrderShipmentReturnedHandler`, nhãn `module`, `reason`). Registry vẫn ghi nhãn `eventName` và chỉ một nơi phát. SRS §14.3 đòi `XC-005` §5.1 khớp | Sửa hàng này: nhãn `module`, `reason`; thêm nơi phát ở Sales |
| 5 | P3 | §36 "Chưa làm" (dòng 2993–2996) | **Mới.** `D-674` ⑥ giao `qa` `W30-4` một ca `InboxProcessor` thật trên PostgreSQL. Arch §11 có ghi, SRS không ghi ở TC-57 lẫn §36 | Thêm một gạch đầu dòng ở §36, hoặc thêm vế "Chưa có: `W30-4`" vào TC-57 |
| 6 | P3 | §36 "Chưa làm" | **Mới.** `D-674` (4) nói lớp bọc DLQ chung (`D-639` (2)) vẫn chặn release, vì lỗi chưa lường trước ở handler này vẫn NÉM và làm đứng inbox. SRS không nhắc nợ này ở đâu | Thêm một dòng dẫn `D-639` (2), ghi chặn release |
| 7 | P3 | §0 dòng 49; §8.5 dòng 844, 849; §14.3 dòng 1133, 1134 | Còn từ vòng 12 #4. Số dòng của `eCommerceMetrics.cs` đã lệch (nhãn, danh sách cho phép, danh sách cấm). Thêm: §14.3 ghi `[Authorize]` ở `:15` (nay `:25`) và `DbSet` ở `eCommerceDbContext.cs:217-225`, trong khi §11 ghi `:270-278` | Dẫn theo tên thay cho số dòng: `eCommerceMetricNames`, `eCommerceMetricTags.Allowed`/`Forbidden` |
| 8 | P3 | Dòng 11, dòng 3002 và bảng đối chiếu | Còn từ vòng 12 #3: `D-672` đã áp vào E10, §12, Q8, Q26 và §15.4 nhưng không có trong danh sách đối chiếu, trong bảng, hay ở dòng 11 | Đổi thành `D-661`…`D-672`, thêm một hàng `D-672` |
| 9 | P3 | §15.1 Q17 (dòng 1177) | Còn từ vòng 12 #5: CR-2 vẫn ghi "kế hoạch code `W30-2a`" trong khi đã có code | Đổi sang "✅ `W30-2a`" |
| 10 | P3 | §11 nhóm 4 (dòng 932) | Còn từ vòng 12 #7: 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`"; ca đổi từ `Restock` sang `Damaged` thì `OnHand` đã đủ, bù cả hai là thừa | Thêm một câu cho ca này; danh sách hiện cả ba số: đã nhận, `CustomerReturn`, `DamagedIn` |
| 11 | P3 | §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) | Còn từ vòng 12 #6: luật "dòng `0` + `Unset` hoặc không gửi vẫn là khớp" ghi nguồn `D-661`, nhưng `D-661` chỉ nói về form và controller | Ghi nguồn là "cách hiểu `D-137` (5) theo code" |
| 12 | P3 | §8.3 #1 (dòng 801), TC-08 (ii) | Còn từ vòng 12 #8: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 13 | P3 | §1 BR-022 (dòng 117) | Còn từ vòng 12 #9: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 14 | P3 | `sal-003` cạnh 5 | Còn từ vòng 12 #10, ngoài phần sửa: chưa nói đơn có khách bị chặn khi ghi sổ hỏng hoặc khác `VND`, chưa nói phải đi qua `OrderFulfillmentTransition` | Thêm một câu dẫn về BR-023 của `sal-006` |
| 15 | P3 | §7.1, §36 (dòng 2961) | Còn từ vòng 12 #11: `EventId` "trùng dòng `OrdReturnHistory`" thiếu ngoại lệ. Đợt nhận tiếp mà vẫn chưa đủ thì phát ETO nhưng không có dòng lịch sử | Thêm "khi lần đổi có dòng lịch sử" |
| 16 | P3 | §6.2 `Money:0001` (dòng 657) | Còn từ vòng 12 #13: phiếu và giao dịch khác tiền tệ ⇒ `Money:0001` cho **cả** hoàn tay lẫn qua cổng, SRS chỉ ghi hoàn tay | Ghi "hoàn tay (`W30-2e`) hoặc qua cổng (`W30-2f`)" |
| 17 | P3 | §11, §36 (dòng 2913) | Còn từ vòng 12 #14: hai việc `ops` trước phát hành (đếm đơn có từ 2 giao dịch đã thu; liệt kê dòng `PayRefunds` chưa rõ) chưa có hàng ở §11. Câu "còn chờ" ở §36 thiếu việc đếm đơn khác `VND` và nợ `SAL-003-Q9` | Thêm hai hàng ở §11; bổ sung hai mục vào câu ở §36 |
| 18 | P3 | §3.3 #6 (dòng 250) | Còn từ vòng 12 #15: cột "guard sai" ghi `0009`, nhưng job chưa có kết quả thì bỏ qua, 0 ghi, không ném | Đổi thành "chưa có kết quả ⇒ job bỏ qua, 0 ghi" |
| 19 | P3 | §11 hàng "Seed" (dòng 928) | **Mới.** Chỉ nói role `admin` được cấp tự động. Từ `W30-2g`, vai khác thiếu `Return.View` thì không mở được `/TraHang` (§9 có ghi), nhưng §11 không có việc cấp quyền trước phát hành | Thêm một câu dẫn R11 của arch, sau khi R11 được sửa (báo cáo arch #1) |

## Không kiểm được

- Không chạy được `dotnet test` (hook của vai này chỉ cho đọc): đã đọc thân test, chưa thấy exit code. ORCH xác nhận bằng log build.
- #2: thân lỗi khi bỏ trống `disposition` chưa đo qua HTTP.
- `InboxProcessor` thật trên PostgreSQL với sự kiện xung đột: chưa có test (`D-674` giao `W30-4`).
- Phần không đổi giữ kết luận của các vòng trước, không đọc lại toàn văn theo lời gọi.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–12 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 12 (25/12/2026, đồng bộ `W30-2f` — kết luận lúc đó DOC-OK, 0 P1 · 1 P2 · 14 P3)

| # vòng 12 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — arch §5.8 có câu mã tương quan mỗi lượt, §11 có hàng `D-666`; code và test đã có | P2 |
| 2 | đã đóng — DTO có `gatewayRefundAttemptsExhausted`, §6.1 và §10 dùng nó | P3 |
| 3 | còn — nay là #8 | P3 |
| 4 | còn — nay là #7 | P3 |
| 5 | còn — nay là #9 | P3 |
| 6 | còn — nay là #11 | P3 |
| 7 | còn — nay là #10 | P3 |
| 8 | còn — nay là #12 | P3 |
| 9 | còn — nay là #13 | P3 |
| 10 | còn — nay là #14 | P3 |
| 11 | còn — nay là #15 | P3 |
| 12 | đã đóng — §6.2 ghi `400` không mã cho chứng từ và lý do quá dài | P3 |
| 13 | còn — nay là #16 | P3 |
| 14 | còn — nay là #17 | P3 |
| 15 | còn — nay là #18 | P3 |

### Vòng 11 (25/12/2026, đồng bộ `W30-2e` — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 14 P3)

| # vòng 11 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — nay là #9 | P3 |
| 2 | còn — nay là #11 | P3 |
| 3 | còn — nay là #10 | P3 |
| 4 | còn — nay là #12 | P3 |
| 5 | còn — nay là #13 | P3 |
| 6 | đã đóng ở vòng 12 | P3 |
| 7 | còn — nay là #14 | P3 |
| 8 | còn — nay là #15 | P3 |
| 9 | đã đóng ở vòng 12 | P3 |
| 10 | đã đóng ở vòng 13 | P3 |
| 11 | còn — nay là #16 | P3 |
| 12 | đã đóng ở vòng 12 | P3 |
| 13 | còn — nay là #17 | P3 |
| 14 | còn — nay là #7 | P3 |

### Vòng 1–10

Mọi P1 và P2 của vòng 1–10 đã đóng. Các P3 còn mở của những vòng này đều nằm trong bảng vòng 11 ở trên.

| Vòng | Ngày, bản | Kết luận lúc đó |
|---|---|---|
| 10 | 25/12/2026, đồng bộ `W30-2d` | DOC-OK, 0 P1 · 0 P2 · 13 P3 |
| 9 | 25/12/2026, v1.12 làm rõ chữ | DOC-OK, 0 P1 · 0 P2 · 8 P3 |
| 8 | 24/12/2026, v1.12 làm rõ chữ | DOC-OK, 0 P1 · 2 P2 · 6 P3 |
| 7 | 23/12/2026, v1.12 | DOC-OK, 0 P1 · 0 P2 · 2 P3 |
| 6 | 23/12/2026, v1.11 | DOC-CHANGES, 0 P1 · 3 P2 · 5 P3 |
| 5 | 23/12/2026, v1.9 | DOC-CHANGES, 0 P1 · 7 P2 · 6 P3 |
| 4 | 18/12/2026, v1.8 | DOC-OK, 0 P1 · 0 P2 · 5 P3 |
| 3 | 21/11/2026, v1.7 | DOC-OK, 0 P1 · 2 P2 · 5 P3 |
| 2 | 21/11/2026, v1.6 | DOC-CHANGES, 1 P1 · 3 P2 · 9 P3 |
| 1 | v1.3 | có 3 P1, đã đóng ở vòng 2 |

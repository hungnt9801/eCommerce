# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 15: 0 P1 · 2 P2 · 25 P3)

> Luật mới của `D-681`, `D-682` viết đúng và khớp code `f460564e`: chỗ kiểm, thứ tự kiểm, mã lỗi, lối ra. Chỗ lệch là **nhãn hiện trạng**: thân tài liệu còn ghi "chưa có code" cho phần đã có (#1, #2). Nên sửa hai P2 này trước khi đóng `W30-4`; thêm một P2 nữa thì verdict thành DOC-CHANGES.
> `SAL-006-arch.md` có verdict riêng ở [SAL-006-arch-docreview.md](SAL-006-arch-docreview.md).

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (v1.12, bổ sung sau khi ký, N307) |
| Ngày · vòng | 26/12/2026 · vòng 15 (chỉ phần đổi: `git diff bd16d6c7..HEAD -- docs/features/sales/`, HEAD `453169d4`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk + dòng 1–14, 664–684, 915–932, 945–960, 1160–1166, 2946–2952, 3018–3078. `decisions.md`: `D-681`, `D-682` nguyên văn. Diff code và test của `bd16d6c7..HEAD` |
| Máy | `check-feature-doc.ps1 -WP14`: đạt, 16/16 mục, 23/23 BR có test · `check:mermaid`: 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1`: đạt (1920 link + 4525 backtick, 0 chết) |

graph: `codegraph_explore "KiemKhoNhanAsync DuyetAsync TaoPhieuAsync KiemHangTruocKhiHoan GhiNhanHoanTienAsync BatDauHoanQuaCongAsync callers"` → `KiemKhoNhanAsync` được `TaoPhieuAsync`, `DuyetAsync` của app service truyền vào và được `NhapAsync` gọi; `KiemHangTruocKhiHoan` xét `Requested` → `NotReturned` → chưa nhận đủ, cả hoàn tay lẫn qua cổng đều gọi: khớp §3.1, §3.3 #2, §7.4.
graph: `codegraph_explore "OrderReturn RefundThroughGatewayAsync OrderReturnService ReceiveAsync CustomerReturnGateway ICustomerReturnGateway warehouse active check"` → phép kiểm kho nay ở `CustomerReturnGateway.cs:38-45`, không còn ở `:95-99`.
graph: `codegraph_explore "ReturnOverdueJob TraHang_HanGuiHang_Ngay ReturnDeadlineDays DocSo AddDays TenChinhSach"` → `Orders.ReturnDeadlineDays` so bằng `decimal`/`double`, không ép sang `int`, nên không cần trần như hai setting ở §36.
graph: `gitnexus context KiemKhoNhanAsync` → không có trong chỉ mục (chỉ mục cũ); kết luận dựa trên codegraph và đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §3.1, §3.3, §6, §7.4, §10, §12, §14.1 với §36 và §15.3 #14; tìm mọi chỗ nhắc `W30-4` | 4 phát hiện (#1, #2, #5, #8) |
| D2 chéo tài liệu / code / D-xx | Từng khoản của `D-681` (1)–(4), `D-682` (1)–(6): đủ. Đọc `OrderReturn.cs`, `OrderReturnService.cs`, `CustomerReturnGateway.cs`, `TraHangController.cs`, `order-return-actions.ts`, `order-return-create.ts`, `vi.json`, `en.json` | 10 phát hiện (#7, #10, #13, #14, #17, #19, #20, #21, #23, #24) |
| D3 cơ chế thực thi | `D-681`: `TC58_*`. `D-682`: `TC59_*` trên PostgreSQL. Câu lỗi: vitest `TC-60`, `TC60_v_*`. Hai setting có trần: có ca riêng. Testplan ghi negative control của cả bốn nhóm, đỏ rồi xanh | 3 phát hiện (#15, #18, #25) |
| D4 SQL chạy được | Phần đổi không có khối `sql`, `bash`, `powershell` | 0 phát hiện |
| D5 test/probe/tệp có thật | Đối chiếu TC-39, TC-58, TC-59, TC-60 với test thật; mở các `file:dòng` trong phần đổi (`InventoryErrorCodes.cs:18`, `StockDocument.cs:52` đúng) | 3 phát hiện (#3, #4, #16) |
| D6 nhãn tin cậy | Nhãn ⬜ trong phần đổi so với code ở HEAD | 1 phát hiện (#6), cùng gốc với #1, #2 |
| D7 14 quy tắc + đối chiếu Nhanh | Guard sai thì làm gì, 0 ghi, gửi lại sau khi kho ngừng: đạt. Bảng đối chiếu thiếu dòng | 6 phát hiện (#9, #11, #12, #22, #26, #27) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §3.3 đoạn sau bảng (dòng 257); nhãn ⬜ `W30-4` ở dòng 207, 208, 246, 529, 530, 659, 679, 774, 918, 993, 994 | **Mới.** Thân nói điều kiện "đã duyệt" và phép kiểm kho **chưa có code**; dòng 257 còn khẳng định "hôm nay chỉ `RequireGoodsReceipt = true` chặn hộ". Cả hai đã có từ `f460564e` (`OrderReturn.cs:499`, `OrderReturnService.cs:206`, `:430`), và §36 dòng 3037–3038 ghi đã làm. Người đọc §3.3 sẽ tin luật chặn tiền chưa có | Đổi mọi nhãn sang "✅ từ `W30-4`"; ở dòng 257 bỏ câu "chưa có code" và "hôm nay…", giữ câu cấm tắt cờ trước khi trả nợ AQ8 |
| 2 | P2 | §36 dòng 3041; §10 hàng "Câu hiện cho lỗi nghiệp vụ" (dòng 929) | **Mới.** §36 ghi "Chưa có: câu lỗi của Web Admin", §10 ghi "hôm nay… hiện ra câu tiếng Anh chung của ABP". Câu lỗi đã có trong cùng commit `f460564e` (`orderChanged`, `warehouseApprove`, `warehouseReceive`, `warehouseUnavailable`), kèm vitest `TC-60`. §36 là nơi các mục khác dẫn tới để biết hiện trạng, nên sai ở đây kéo theo sai chỗ khác | §36: đổi tiêu đề thành "Đã làm — `W30-4`", bỏ dòng "Chưa có", thêm một dòng cho Web Admin. §10: đổi nhãn sang ✅, bỏ vế "hôm nay…" |
| 3 | P3 | §14.1 TC-58, TC-59, TC-60 (dòng 1097–1099) | **Mới.** Còn ghi "⬜ viết ở `W30-4`", chưa nêu tên test. Test đã có đủ mọi vế, thêm E2E `12-phieu-tra` cho kho ngừng dùng | Ghi "đã có": `OrderReturnHoanQuaCongTests.TC58_*`, `OrderReturnTienHoanTests.TC58_*`; `OrderReturnTaoPhieuTests.TC59_*`, `SalesOrderReturnHostTests.TC59_i`…`TC59_iv`; vitest "thân lỗi thật của Host (TC-60)", `WebTraHangRollbackTests.TC60_v_*` |
| 4 | P3 | §6.2 dòng 679; §7.4 dòng 773 | **Mới.** `CustomerReturnGateway.cs:95-99` không còn là phép kiểm kho (nay `:38-45`). Hàng §7.4 lệch cùng lý do: `ICustomerReturnGateway.cs:24-42` và `CustomerReturnGateway.cs:79-86` | Dẫn theo tên hàm: `CustomerReturnGateway.KiemKhoNhanAsync`, `NhapAsync` |
| 5 | P3 | §36 câu "Còn chờ" (dòng 2949) | **Mới.** Câu này liệt kê việc chặn phát hành, dẫn §15.3 #11, #12 nhưng thiếu #14 (mở lại kho), cũng là nợ trước release theo `D-682` (5) | Đổi thành "ba nợ §15.3 #11, #12, #14" |
| 6 | P3 | §36, `W30-3`, dòng "Test đã có" (dòng 3033) | **Mới.** Còn ghi "chưa có ca trình duyệt" và "ca vai không có quyền xem kho, `qa` làm ở `W30-4`". Testplan §8.2 đã có cả hai, xanh. Phần còn thiếu thật là ảnh chuẩn | Ghi: ca trình duyệt và ca `D-679` có từ `W30-4` (`12-phieu-tra.spec.ts`); còn thiếu so ảnh |
| 7 | P3 | §10 dòng 929, TC-60 (ii) | **Mới.** `Order:0002` có câu riêng, nhưng API phiếu trả không ném mã này khi hai người cùng sửa: `OrderReturnService.XungDot` đổi thành `Return:0002` cả lúc tạo lẫn lúc lưu. Ba nơi ném `Order:0002` đều ở đường đổi trạng thái đơn. Câu này là dự phòng, nhưng tài liệu viết như ca thường gặp | Thêm: "dự phòng; xung đột trên phiếu trả ra `Return:0002`" |
| 8 | P3 | §10 dòng 929, tên TC-60 | **Mới.** Câu mở đầu đòi "người dùng phải đọc được lý do thật". Luật Web Admin ngay sau đó cho `Sales:0010` và mã lạ chỉ hiện câu chung + mã, không hiện `lyDo`. Code làm theo vế sau; màn MVC thì hiện `lyDo` | Viết lại câu mở đầu: hiện câu của màn, kèm mã để tra; chỉ màn MVC hiện `lyDo`. Muốn Web Admin hiện `lyDo` thì phải là một quyết định mới |
| 9 | P3 | §11 hàng "Cấu hình cần thêm" (dòng 954) | **Mới.** Trần của `Orders.ReturnWindowDays` (36.500) và `Returns.MaxRefundAttempts` chỉ có ở §36. Người đặt cấu hình đọc §11 nên không thấy | Thêm "lớn hơn 36.500 thì dùng 36.500, ghi `Warning`" cho mục đầu, tương tự cho mục sau |
| 10 | P3 | Dòng 11 "Phiên bản / ngày"; mục đối chiếu Nhanh, dòng 3052, 3054 và bảng | Còn từ vòng 14 #1, nay rộng hơn: danh sách `D-xx` dừng ở `D-675`, thiếu `D-672`, `D-676`…`D-682`; tiêu đề ghi cập nhật 25/12; dòng 11 không nhắc các quyết định mới. §15.4 thì đủ | Thêm các dòng thiếu, đổi ngày thành 26/12/2026; dòng 11 thêm một vế dẫn §15.4 |
| 11 | P3 | Bảng đối chiếu, hàng `D-669` (dòng 3087) | Còn từ vòng 14 #2: ghi "Web Admin — kế hoạch `W30-3`" trong khi đã có code | Đổi sang "✅ code `W30-3`" |
| 12 | P3 | §6.1 (dòng 606); §10 | Còn từ vòng 14 #3: tên kho trên chi tiết phiếu đọc ở đâu và hiện gì khi đọc hỏng thì chỉ arch §7 ghi | Thêm ở §10: đọc từ `GET /api/app/warehouse`; đọc hỏng hoặc không thấy kho ⇒ 8 ký tự đầu của mã |
| 13 | P3 | §6.2 dòng 637 và hàng `Sales:0010` thay `0004` | Còn từ vòng 14 #4: bỏ trống `disposition` qua API v1 thì `[ApiController]` chặn trước bằng `400` không mã (**chưa đo**), hàng `0004` ghi `409` có mã. Danh sách "Gồm" thiếu độ dài tối đa của `reasonCode` 64, `reasonText` 512, `idempotencyKey` 256 | `qa` đo một `POST …/receipt` không có `disposition`. BA ghi rõ hai ca và thêm ba giới hạn độ dài |
| 14 | P3 | `XC-005` §5.1 và bảng nơi phát | Còn từ vòng 14 #5: `messaging_inbox_failed_total` có nơi phát thứ hai ở Sales với nhãn `module`, `reason`; registry vẫn ghi nhãn `eventName` và một nơi phát | Sửa nhãn, thêm nơi phát ở Sales |
| 15 | P3 | TC-57 (dòng 1096), §36 "Chưa làm" | Còn từ vòng 14 #6: ca `InboxProcessor` thật trên PostgreSQL (`D-674` ⑥) chỉ arch §11 ghi, SRS thì không | Thêm vế "Chưa có" vào TC-57 hoặc một gạch đầu dòng ở §36 |
| 16 | P3 | §0 dòng 49; §8.5 dòng 866, 871; §14.3 dòng 1163, 1164 | Còn từ vòng 14 #7: số dòng của `eCommerceMetrics.cs`, `[Authorize]` (`:15`) và `DbSet` (`:217-225`) đã lệch | Dẫn theo tên thay cho số dòng |
| 17 | P3 | §15.1 Q17 (dòng 1207) | Còn từ vòng 14 #8: CR-2 vẫn ghi "kế hoạch code `W30-2a`" | Đổi sang "✅ `W30-2a`" |
| 18 | P3 | §11 nhóm 4 (dòng 957) | Còn từ vòng 14 #9: 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`"; ca đổi từ `Restock` sang `Damaged` thì `OnHand` đã đủ, bù cả hai là thừa | Thêm một câu cho ca này; danh sách hiện cả ba số: đã nhận, `CustomerReturn`, `DamagedIn` |
| 19 | P3 | §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) | Còn từ vòng 14 #10: luật "dòng `0` + `Unset` hoặc không gửi vẫn là khớp" ghi nguồn `D-661`, nhưng `D-661` chỉ nói về form và controller | Ghi nguồn là "cách hiểu `D-137` (5) theo code" |
| 20 | P3 | §8.3 #1, TC-08 (ii) (dòng 1047) | Còn từ vòng 14 #11: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 21 | P3 | §1 BR-022 (dòng 117) | Còn từ vòng 14 #12: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 22 | P3 | `sal-003` cạnh 5 | Còn từ vòng 14 #13, ngoài phần sửa: chưa nói đơn có khách bị chặn khi ghi sổ hỏng hoặc khác `VND`, chưa nói phải đi qua `OrderFulfillmentTransition` | Thêm một câu dẫn về BR-023 của `sal-006` |
| 23 | P3 | §7.1 (dòng 688), §36 (dòng 2997) | Còn từ vòng 14 #14: `EventId` "trùng dòng `OrdReturnHistory`" thiếu ngoại lệ. Đợt nhận tiếp mà vẫn chưa đủ thì phát ETO nhưng không có dòng lịch sử | Thêm "khi lần đổi có dòng lịch sử" |
| 24 | P3 | §6.2 `Money:0001` (dòng 677) | Còn từ vòng 14 #15: phiếu và giao dịch khác tiền tệ ⇒ `Money:0001` cho **cả** hoàn tay lẫn qua cổng, SRS chỉ ghi hoàn tay | Ghi "hoàn tay (`W30-2e`) hoặc qua cổng (`W30-2f`)" |
| 25 | P3 | §11, §36 (dòng 2949) | Còn từ vòng 14 #16, nay rộng hơn: các việc `ops` đếm trước phát hành chưa có hàng ở §11: đơn có từ 2 giao dịch đã thu; dòng `PayRefunds` chưa rõ; phiếu trỏ vào kho đã ngừng (`D-682` (5), mới chỉ ở §15.3 #14). Câu "Còn chờ" thiếu việc đếm đơn khác `VND` và nợ `SAL-003-Q9` | Thêm ba hàng ở §11; bổ sung hai mục vào câu ở §36 |
| 26 | P3 | §3.3 #6 (dòng 250) | Còn từ vòng 14 #17: cột "guard sai" ghi `0009`, nhưng job chưa có kết quả thì bỏ qua, 0 ghi, không ném | Đổi thành "chưa có kết quả ⇒ job bỏ qua, 0 ghi" |
| 27 | P3 | §11 hàng "Seed" (dòng 953) | Còn từ vòng 14 #18: vai khác `admin` cần được cấp `Return.View` và tuỳ vai `Inventory.Default` trước phát hành. R11 của arch đã đủ, §11 chưa dẫn tới | Thêm một câu dẫn R11 của arch |

## Không kiểm được

- Không chạy được `dotnet test`, `pnpm test`, Playwright (hook của vai này chỉ cho đọc): đã đọc thân test và số đo trong testplan, chưa thấy exit code. ORCH xác nhận bằng log.
- #13: thân lỗi khi bỏ trống `disposition` chưa đo qua HTTP.
- Phần không đổi giữ kết luận của các vòng trước, không đọc lại toàn văn theo lời gọi. P3 cũ chỉ được xác nhận là phần đổi không chạm tới, không kiểm lại từng mục với code.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–14 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục. "Nay là #n" là số của vòng ngay sau đó.

### Vòng 14 (26/12/2026, đồng bộ `W30-3` — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 18 P3)

| # vòng 14 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn, rộng hơn — nay là #10 | P3 |
| 2 | còn — nay là #11 | P3 |
| 3 | còn — nay là #12 | P3 |
| 4 | còn — nay là #13 | P3 |
| 5 | còn — nay là #14 | P3 |
| 6 | còn — nay là #15 | P3 |
| 7 | còn — nay là #16 | P3 |
| 8 | còn — nay là #17 | P3 |
| 9 | còn — nay là #18 | P3 |
| 10 | còn — nay là #19 | P3 |
| 11 | còn — nay là #20 | P3 |
| 12 | còn — nay là #21 | P3 |
| 13 | còn — nay là #22 | P3 |
| 14 | còn — nay là #23 | P3 |
| 15 | còn — nay là #24 | P3 |
| 16 | còn, rộng hơn — nay là #25 | P3 |
| 17 | còn — nay là #26 | P3 |
| 18 | còn — nay là #27 | P3 |

### Vòng 13 (25/12/2026, đồng bộ `W30-2g`, `W30-2h` — kết luận lúc đó DOC-OK, 0 P1 · 1 P2 · 18 P3)

| # vòng 13 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — dòng 11, §15.4 và bảng đối chiếu đã trỏ `D-675` | P2 |
| 2 | còn — nay là #4 | P3 |
| 3 | đã đóng — `shp-002` dòng 758 và 1369 ghi consumer `ShipmentReturnedEto` đã có | P3 |
| 4 | còn — nay là #5 | P3 |
| 5 | còn — nay là #6 | P3 |
| 6 | đã đóng — §36 "Chưa làm" có lớp bọc DLQ chung (`D-639` (2)), ghi chặn release | P3 |
| 7 | còn — nay là #7 | P3 |
| 8 | còn — nay là #1 | P3 |
| 9 | còn — nay là #8 | P3 |
| 10 | còn — nay là #9 | P3 |
| 11 | còn — nay là #10 | P3 |
| 12 | còn — nay là #11 | P3 |
| 13 | còn — nay là #12 | P3 |
| 14 | còn — nay là #13 | P3 |
| 15 | còn — nay là #14 | P3 |
| 16 | còn — nay là #15 | P3 |
| 17 | còn — nay là #16 | P3 |
| 18 | còn — nay là #17 | P3 |
| 19 | còn — nay là #18 | P3 |

### Vòng 12 (25/12/2026, đồng bộ `W30-2f` — kết luận lúc đó DOC-OK, 0 P1 · 1 P2 · 14 P3)

Bảng này và bảng vòng 11 ghi số theo vòng 13.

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

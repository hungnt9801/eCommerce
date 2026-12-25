# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 11: 0 P1 · 0 P2 · 14 P3)

> Phần vừa sửa khớp code đã commit (`4c7ee1f2`, `4111962e`) và khớp `D-665`. Sáu P3 của vòng 10 đã đóng. Còn 14 P3: 7 mục cũ và 7 mục mới, không mục nào chặn commit tài liệu này. Luật mới duy nhất sau khi người ký ở lượt này là mã `Payment:0012`; tài liệu ghi rõ là TẠM CHỐT, chưa ký, và `AQ13` chặn phát hành.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2950 dòng, v1.12 bổ sung sau khi ký) · `docs/features/sales/SAL-006-arch.md` (681 dòng) · `docs/features/cross-cutting/XC-005-observability-log-metric.md` |
| Ngày · vòng | 25/12/2026 · vòng 11 (kiểm nhanh, chỉ phần sửa chưa commit: `git diff HEAD -- docs/features`, HEAD `c334fa9d`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của ba tệp (so theo từ). Đọc thêm quanh hunk: `sal-006` 9–13, 36–47, 240–258, 518–530, 579–645, 688–705, 744–768, 786–828, 846–920, 998–1014, 1118–1130, 2849–2905; arch 1–12, 46–56, 93, 108–200, 294–345, 388–412, 596–636, 664–690; `XC-005` 246–263. `decisions.md`: `D-662`…`D-665` |
| Máy | `check-feature-doc.ps1 -WP14`: `sal-006` exit 0 (23/23 BR có test) · `check:mermaid` 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` exit 0 (1887 link + 4540 backtick, 0 chết) |

graph: `codegraph_explore "PaymentRefundPort GetRefundableAsync RefundAsync PaymentRefundRecorder OrderReturnService GhiNhanHoanTienAsync ChotTienHoan OrderRefund OrderReturnEventPublisher"` → `GetRefundableAsync` ném `NhieuGiaoDichDaThu` khi có từ 2 giao dịch đã thu, đếm cả `Refunded`; port chỉ có 2 method; `HoanTienAsync` và port dùng chung `PaymentRefundRecorder`. Khớp §0, §6.2, §7.4, §12, arch §3.1.
graph: `codegraph_explore "OrderReturnService DongAsync ChotTienHoanAsync LaGuiLaiLanHoan KiemTienConMo LuuAsync OrderReturn.ChotTienHoan KiemHangTruocKhiHoan TinhSoHoan OrderReturnEtoBase OrderReturnAppService.GhiVaoGiaoDichAsync"` → thứ tự kiểm trong code đúng bảng arch §5.5 (2, 3, 4, 5, 6, 7a, 7b, 7c); chốt tiền không kiểm hàng đã về; hai thao tác tiền dùng `ReturnRefundManual`.
graph: `gitnexus context PaymentRefundPort` → không thấy ký hiệu (chỉ mục chưa có code mới); đã dùng codegraph và đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So luật "đơn có hơn một giao dịch đã thu" giữa §3.3 #2, §6.2, §7.4, §10, §12, TC-56, AQ13, §36, arch §3.1/§3.6/§5.5/§5.6/§10.3: cùng một luật, không chỗ nào gợi ý "chốt tiền hoàn". So luật thứ tự sự kiện giữa §7.1, §8.3 #8, §12, Q24 | 2 phát hiện (#1, #9) |
| D2 chéo tài liệu / code / D-xx | So từng câu mới với code: port, thứ tự kiểm, 6 ETO và trường, hai lớp lỗi ràng buộc, map Host (dòng 586–600), DTO, quyền, form MVC. `D-665` (1)–(4): khớp | 7 phát hiện (#2, #3, #4, #5, #7, #8, #10) |
| D3 cơ chế thực thi | `Payment:0012` có test đỏ khi sai mã và khi gỡ dòng map (`0012` ⇒ `409`, `0010` ⇒ `403`); ca HTTP ghi đúng là việc của `W30-2g`. Việc đếm trước phát hành chưa nằm đủ trong §11 | 2 phát hiện (#6, #13) |
| D4 SQL chạy được | Phần sửa không có khối `sql`, `bash`, `powershell` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mọi test dẫn đích danh ở TC-43, 50, 52, 54, 55, 56 và hàng `D-665` của arch §11 đều có thật, đúng lớp. Các số dòng mới dẫn (`OrderReturnService.cs`, `PaymentErrorCodes.cs`, `eCommerceMetrics.cs`, `SalesConsts.cs`, `ViPhamRangBuocDb.cs`, Host) đều đúng | 1 phát hiện (#14) |
| D6 nhãn tin cậy | Đếm lại: registry 67 tên, bảng `XC-005` 60 dòng, lát `2e` ~1.080 dòng thêm: khớp. Mọi nhãn ✅ mới có code và test đi kèm | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Bảng đối chiếu có hàng `D-665` và thân đã sửa đúng chỗ bảng ghi; bảng lỗi có cột "phải làm gì" cho mã mới | 2 phát hiện (#11, #12) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `sal-006` TC-49 (dòng 1007), Q17 (dòng 1119) | Còn từ vòng 10 #1, nay chỉ còn hai chỗ: TC-49 (i) và CR-2 vẫn ghi "kế hoạch `W30-2a`" trong khi đã có code và test (`TC49_i_ban_do_ma_loi_cua_Host`) | Đổi hai chỗ sang "✅ `W30-2a`" |
| 2 | P3 | `sal-006` §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) (dòng 999) | Còn từ vòng 10 #2: luật "dòng `0` + `Unset` hoặc không gửi vẫn là khớp khi gửi lại đợt" ghi nguồn `D-661`, nhưng `D-661` chỉ nói về form và controller | Ghi nguồn là "cách hiểu `D-137` (5) theo code" |
| 3 | P3 | `sal-006` §11 nhóm 4 (dòng 880) | Còn từ vòng 10 #3: 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`"; ca đổi cách xử lý từ `Restock` sang `Damaged` thì `OnHand` đã đủ, người đọc có thể bù thừa | Thêm một câu cho ca này; danh sách hiện cả ba số: đã nhận, đã ghi `CustomerReturn`, đã ghi `DamagedIn` |
| 4 | P3 | `sal-006` §8.3 #1 (dòng 751), TC-08 (ii) (dòng 966) | Còn từ vòng 10 #4: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 5 | P3 | `sal-006` BR-022 (dòng 117) | Còn từ vòng 10 #6: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 6 | P3 | `sal-006` TC-51 (dòng 1009) | Còn từ vòng 10 #7: chưa có ca kiểm "cờ `Sales:Workers:Enabled` tắt ⇒ không đăng ký worker, có log" | Thêm vế này vào TC-51 trước lát `W30-2f` |
| 7 | P3 | `sal-003` cạnh 5 (dòng 245) | Còn từ vòng 10 #13, ngoài phần sửa: chưa nói đơn có khách bị chặn khi ghi sổ hỏng hoặc khác `VND`, chưa nói phải đi qua `OrderFulfillmentTransition` | Thêm một câu dẫn về BR-023 của `sal-006` |
| 8 | P3 | `sal-006` §7.1 (dòng 620), §36 (dòng 2899); arch §3.4 | **Mới.** Ba chỗ ghi `EventId` "trùng dòng `OrdReturnHistory` của lần đổi đó", không có ngoại lệ. Đợt nhận thứ hai mà vẫn chưa đủ (`PartiallyReceived` → `PartiallyReceived`) phát `OrderReturnReceivedEto` nhưng không có dòng lịch sử (`GhiLichSuAsync` trả về sớm khi trạng thái không đổi). Chú thích trong `OrderReturnEtos.cs:12` ghi đúng. Bên nhận nối `EventId` với lịch sử sẽ không thấy đợt này | Thêm "khi lần đổi có dòng lịch sử; đợt nhận tiếp mà vẫn chưa đủ thì không có dòng" |
| 9 | P3 | `sal-006` §8.3 #8 (dòng 758), §12 "Sự kiện đến sai thứ tự" (dòng 920) | **Mới.** Hai hàng vẫn ra lệnh "`version > AppliedVersion + 1` ⇒ DLQ" mà không nhắc Q24; chỉ §7.1 và Q24 nói luật này đẩy nhầm sự kiện đúng vào DLQ. Người làm bên nhận chỉ đọc §8.3 sẽ làm sai. Hôm nay chưa có bên nhận nào nên chưa gây lỗi | Thêm "(ETO phiếu trả: chờ Q24, chưa áp vế DLQ)" vào cả hai hàng |
| 10 | P3 | `sal-006` §6.2 hàng `Sales:0010` (dòng 586), arch §5.5 bước 6 | **Mới.** Ghi chứng từ dài quá 128 ký tự ⇒ `Sales:0010` (`409`). Gọi qua app service thì `[StringLength]` của `GhiNhanHoanTienInput` (`OrderReturnDtos.cs:134`) chặn trước bằng lỗi validation `400`; `Sales:0010` chỉ ra khi gọi thẳng tầng miền. Lý do chốt tiền dài quá 512 cũng vậy. Test của `W30-2g` viết theo bảng này sẽ đỏ | Ghi "qua API: lỗi validation `400`; `Sales:0010` là hàng rào thứ hai ở tầng miền" |
| 11 | P3 | arch §3.6 hàng `Money:0001`, §5.5 bước 7c | **Mới.** Chỉ ghi ca giao đơn (`D-664`). Hoàn tay mà phiếu và giao dịch khác tiền tệ cũng ném mã này ngay ở bước 7c (`OrderReturnAppService.GhiVaoGiaoDichAsync`); `sal-006` §6.2 đã ghi đủ | Thêm ca hoàn tay vào hàng `Money:0001` và cột mã của bước 7c |
| 12 | P3 | `sal-006` §10, hàng "Khi nhận mã …" (dòng 853) | **Mới.** §6.2 ghi `Payment:0002` ra `403` khi hai lần hoàn chen nhau, nhưng danh sách mã mà màn hình phải đọc không có mã này ⇒ Web Admin sẽ báo "không có quyền", đúng kiểu lỗi mà `D-665` tránh cho `0012`. Tải lại là đủ vì chưa ghi gì | Thêm `Payment:0002` (`403`) vào hàng này với hướng dẫn "tải lại", hoặc hỏi `DEC` việc map `409` |
| 13 | P3 | `sal-006` §11, §36 (dòng 2851) | **Mới.** Hai việc `ops` phải làm trước phát hành chỉ nằm ở §12 và §15.1: đếm đơn có từ 2 giao dịch đã thu (`D-665` (4)) và liệt kê dòng `PayRefunds` chưa rõ (AQ12). Câu "còn chờ" ở §36 cũng thiếu việc đếm đơn khác `VND` (`D-664` (6)) và nợ `SAL-003-Q9` (`D-650`, chặn release) | Thêm hai hàng ở §11 theo khuôn hàng "Đơn khác `VND`"; bổ sung hai mục còn thiếu vào câu ở §36 |
| 14 | P3 | `sal-006` §12 (dòng 911) | **Mới.** Dẫn `PaymentAppService.cs:469-553` cho `querydr`; `W30-2e` tách lõi ghi tiền nên method này nay bắt đầu ở `:447`, còn `:540` đã là `PostDoiSoatLoatAsync` | Dẫn theo tên `PaymentAppService.PostTruyVanTrangThaiAsync` |

## Không kiểm được

- Không đọc lại toàn văn (theo lời gọi là kiểm nhanh); kết luận các vòng trước cho phần ngoài hunk giữ nguyên.
- Không chạy `dotnet test`: chỉ xác nhận test có thật và đúng tên, chưa xác nhận chúng xanh.
- Mã HTTP `400` ở #10 suy từ thuộc tính `[StringLength]` và cách ABP xử lý lỗi validation; chưa đo trên HTTP vì route thuộc `W30-2g`.
- Chưa có số đếm đơn từ 2 giao dịch đã thu trên dữ liệu thật; tài liệu ghi đúng là việc phải làm trước phát hành.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–10 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 10 (25/12/2026, đồng bộ `W30-2d` — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 13 P3)

| # vòng 10 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — §6.2, §12, TC-50 đã sửa; còn TC-49 (i) và Q17 (nay là #1) | P3 |
| 2 | còn — chép lên #2 | P3 |
| 3 | còn — chép lên #3 | P3 |
| 4 | còn — chép lên #4 | P3 |
| 5 | đã đóng — §6.2 `Return:0002` ghi cả đường `23505` ở `VersionAfter` và ba unique của `OrdRefunds` | P3 |
| 6 | còn — chép lên #5 | P3 |
| 7 | còn — chép lên #6 | P3 |
| 8 | đã đóng — arch §2 ghi giao đơn không lấy khoá `Redeem` | P3 |
| 9 | đã đóng — bốn chỗ dẫn theo tên hàm; chỗ lệch mới do `W30-2e` ghi riêng ở #14 | P3 |
| 10 | đã đóng — `LOY-001-arch` dòng 97 và 139 ghi "đã có từ WP-30 `W30-2d`" | P3 |
| 11 | đã đóng — `loy-001` dòng 492 dùng `GhiNhanDaoDiemTraHangBanLeAsync` | P3 |
| 12 | đã đóng — §11 có hàng "Đơn khác `VND`, có khách, chưa giao" | P3 |
| 13 | còn — chép lên #7 | P3 |

### Vòng 9 (25/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 8 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — nay là #1 | P3 |
| 2 | còn — nay là #2 | P3 |
| 3 | còn — nay là #3 | P3 |
| 4 | còn — nay là #4 | P3 |
| 5 | đã đóng ở vòng 10 | P3 |
| 6 | đã đóng ở vòng 11 | P3 |
| 7 | còn — nay là #5 | P3 |
| 8 | còn — nay là #6 | P3 |

### Vòng 8 (24/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 6 P3)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 9 | P2 |
| 2 | đã đóng ở vòng 9 | P2 |
| 3 | còn — nay là #4 | P3 |
| 4 | đã đóng ở vòng 11 | P3 |
| 5 | còn — nay là #5 | P3 |
| 6 | đã đóng ở vòng 9 | P3 |
| 7 | đã đóng ở vòng 10 (qua vòng 9 #5) | P3 |
| 8 | còn — nay là #6 | P3 |

### Vòng 7 (23/12/2026, v1.12 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 2 P3)

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — điều kiện thứ năm đã có ở §11 và arch §5.6; ca kiểm cờ tắt chưa có (nay là #6) | P3 |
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

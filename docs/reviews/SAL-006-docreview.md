# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-CHANGES** (vòng 6: 0 P1 · 3 P2 · 5 P3)

> 13 phát hiện vòng 5 đã đóng hết; `D-656`, `D-657` áp đúng vào thân và test. Ba P2 đều sửa bằng vài dòng chữ, không đổi thiết kế:
> điều kiện đóng phiếu nói hai kiểu (#1), luật "không lồng hai khoá" trái khoá mới của `D-657` (#2),
> và phiếu gặp `Payment:0011` không có lối ra mà SRS không ghi (#3).

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2851 dòng, v1.11) |
| Ngày · vòng | 23/12/2026 · vòng 6 (chỉ các hunk v1.9 → v1.11: `git diff -U0 74bae95a HEAD`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của diff trên + quanh hunk: dòng 92, 118, 200–263, 270–345, 576–616, 676–720, 735–766, 836–848, 862–916, 1172–1202; `SAL-006-arch.md` vòng 3: mọi hunk + dòng 55–125, 240–330, 360–400, 448–560; `decisions.md` `D-650`…`D-657` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 23/23 BR có test, mục đối chiếu dòng 2816) · `check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → 1848 link + 4523 backtick, 0 chết |

graph: `codegraph_explore "PaymentAppService HoanTienAsync RefundableAmount PaymentTransaction DangKyHoan PaymentRefund OrderReturn.Dong OrderReturn.Huy"` → trần hoàn so với `gd.ConHoanDuoc`, không trừ dòng chưa rõ (`PaymentAppService.cs:314`); khoá `payments:refund:*` nhả ở cuối method, trước khi UoW commit (`:297`); `Dong` chặn `Awaiting`/`PartiallyReceived` **không** xét cấu hình (`OrderReturn.cs:291`).
graph: `codegraph_explore "PostTruyVanTrangThaiAsync TrangThaiDongHoanTien ChoXacNhan GhiKetQua LuatGhiNhanHoanTien"` → `GhiKetQua` có đúng một nơi gọi, trong `HoanTienAsync` (`PaymentAppService.cs:382`); đường `querydr` (`:469-553`) không đụng `PayRefunds` ⇒ dòng `ChoXacNhan`/`KhongXacDinh` không bao giờ đổi trạng thái.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So từng cạnh §3.1–§3.3 mới với BR-009/010/015/016, E10–E12, §6.2, §8, §10, §12, TC-17, TC-19, TC-21, TC-50…TC-56. Đi hết các ca phiếu kẹt: `Failed` rồi huỷ (chốt tiền trước, được), `NotReturned` (huỷ được), phiếu cũ (chờ script, có ghi), `Unknown` (có ghi), giao dịch còn dòng chưa rõ (#3), tắt `RequireGoodsReceipt` (#5) | 2 phát hiện (#1, #2) |
| D2 chéo tài liệu / code / D-xx | `D-656` (1)–(4) và `D-657` (1)–(4) so từng vế với thân: đủ. `D-657` (5) chỉ có ở arch (#4). Arch vòng 3 §3.1, §3.6, §5.4–§5.7 so với §3.3, §6.2, §7.2, §12: khớp trừ #1, #2, #7. `Payment` mới tới `0010` (`PaymentErrorCodes.cs:80`): đúng | 3 phát hiện (#3, #4, #7) |
| D3 cơ chế thực thi | Mỗi luật mới có mã lỗi và ca: job bỏ qua phiếu đã có tiền ra (TC-55 (v)), `NotReturned` cấm hoàn (TC-55 (vi)), trần chỉ chặn đường qua cổng (TC-19 (iii)(iv)), lần chưa rõ trong phiếu (TC-17 (ii)) và ngoài phiếu (TC-56), phiếu cũ (TC-54). Đường hoàn hai lần còn lại: khe giữa nhả khoá và commit của `HoanTienAsync` (#8) | 1 phát hiện (#8) |
| D4 SQL chạy được | Không có khối `sql`. `CK_OrdReturnLines_Snapshot_HopLe` (tài liệu ghi "chưa chạy") đã chạy trên bảng tạm PostgreSQL 17 trong `BEGIN … ROLLBACK`: tạo được, nhận (2,0,3) và (1,2,3), chặn (2,2,3) | 0 phát hiện |
| D5 test/probe/tệp có thật | `Order.cs:651-677`, `:671`; `PaymentRefund.cs:23-37`; `PaymentAppService.cs:276-391`; `OrderReturn.cs:286-293`: đúng dòng. Số ca §14.1 đếm được 56, khớp §14.4 | 0 phát hiện |
| D6 nhãn tin cậy | Phần mới đều ghi "kế hoạch" + lát, hoặc "chờ người ký"; CHECK thứ năm ghi đúng "chưa chạy" lúc viết | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Mục đối chiếu có hàng `D-656`/`D-657`; mọi dòng "Có" ở §15.4 có `D-xx`, `AQ` hoặc nhãn chờ ký; so §10 với mã và guard mới | 2 phát hiện (#5, #6) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | E11 (dòng 116), §6.2 hàng `0011` (dòng 593), TC-21 (dòng 965) ↔ §3.1 #6 (dòng 212), BR-015, §12 (dòng 902), arch §5.5 | Điều kiện đóng phiếu nói hai kiểu. E11, §6.2 và TC-21 chỉ cấm đóng khi hàng chưa về **nếu** "chính sách yêu cầu nhận hàng"; §3.1 #6, BR-015, §12 và arch cấm **luôn** (code hôm nay cũng cấm luôn, `OrderReturn.cs:291`). Code theo E11 thì shop tắt `RequireGoodsReceipt`, hoàn xong rồi đóng được phiếu `Awaiting` ⇒ `B2` trừ doanh số và điểm của khách cho hàng chưa về, đúng hậu quả mà `D-656` loại phương án (b) | E11 và §6.2: tách hai vế, "**đóng** phiếu khi hàng chưa `Received`/`Waived` ⇒ `0011` **bất kể** cấu hình; **hoàn tiền** khi chưa nhận đủ ⇒ `0011` khi `RequireGoodsReceipt`". TC-21 thêm ca `RequireGoodsReceipt = false` ⇒ vẫn NÉM |
| 2 | P2 | BR-016 (dòng 117), ADR-12 (dòng 92), §8.2 (dòng 764–766) ↔ §6.2 `Payment:0011` (dòng 599), `D-657` (4), arch §5.2 (dòng 240) | BR-016 cấm lồng hai khoá, §8.2 ghi "thao tác sau **chỉ** giữ khoá theo phiếu". `D-657` (4) lại buộc hoàn tiền giành thêm `payments:refund:{paymentTransactionId}` **trong khi** đang giữ khoá phiếu. Arch đã giải thích (chỉ cấm hai khoá của Sales; khoá module khác lấy bên trong, thứ tự `sales → payments`), SRS thì chưa. Code theo đúng chữ BR-016 sẽ bỏ khoá giao dịch, và phép kiểm `Payment:0011` không còn chống được hai lời gọi song song | Sửa BR-016, ADR-12, §8.2: "không lồng hai khoá **của Sales**; khoá của module khác lấy bên trong, thứ tự cố định `sales → inventory / payments / loyalty`"; thêm dòng `payments:refund:*` vào bảng khoá §8.2; TC-29 ghi rõ chỉ quét `modules/Sales` |
| 3 | P2 | §6.2 `Payment:0011` (dòng 599), BR-010, §12 "Cổng báo lỗi xác định" (dòng 898) ↔ arch R10, `D-657` (4) | Phiếu kẹt không lối ra mà SRS không ghi. Thông điệp bảo "phải đối soát xong mới hoàn tiếp", nhưng hệ thống **không có** cách đối soát dòng đó: `querydr` không đụng `PayRefunds`. Xảy ra được **cả khi cờ tắt**: gọi thẳng `HoanTienAsync` qua VNPay một lần là để lại `ChoXacNhan`, từ đó mọi lần hoàn tay của phiếu đều NÉM. Lối còn lại là "chốt tiền hoàn", tức ghi sổ "không phải hoàn" khi chưa biết khách đã nhận tiền hay chưa. Arch ghi ở R10, còn SRS nói ngược: "hoàn tay **luôn** được" | §12 thêm một hàng cho `Payment:0011`: chưa có lối ra tự động, cần người đối chiếu với cổng, điều kiện (iii) của `AQ4`, `ops` liệt kê trước phát hành. Dòng 898: đổi "luôn được" thành "được, trừ khi giao dịch còn lần chưa rõ". Sửa thông điệp cho đúng việc người dùng làm được. Nêu ca này vào `AQ4` ở arch §10.1, vì câu "hoàn tay dùng được ở cả hai phương án" chưa đúng với nó |
| 4 | P3 | §11 hàng Setting (dòng 868), §12 (dòng 895) ↔ arch §5.6, §10.3 `AQ11`, R9 | Bốn điều kiện trước khi bật `GatewayRefundEnabled`, gồm đường hoàn hai lần qua `HoanTienAsync` gọi thẳng khi phiếu đang `Unknown` (`AQ11`), chỉ có ở arch. SRS không có chữ `AQ11` (grep = 0) | Một câu ở §11: "cấm bật ở production tới khi đủ bốn điều kiện ở SAL-006-arch §5.6, gồm `AQ11`"; thêm `AQ11` vào §15.1 |
| 5 | P3 | §3.2 #4 (dòng 230) và ghi chú dòng 239 ↔ arch `AQ8` | Khi `RequireGoodsReceipt = false`, đã hoàn tiền mà hàng không bao giờ về: job bỏ qua, nhưng phiếu **vẫn** kẹt (không đóng, không huỷ được). Câu ở #4 đọc như thể bỏ qua là hết kẹt. Arch `AQ8` có ghi ca này và cấm cho shop tắt cờ trước khi xử lý; SRS không ghi | Thêm ca này vào ghi chú dòng 239 (cùng nợ `AQ8`), và "không cho shop tắt trước khi trả nợ `AQ8`" vào §11 |
| 6 | P3 | §10 hàng "Hoàn tiền", "Hoàn tiền tay" và hàng mã `409` (dòng 840–845) | Chưa theo v1.11: thiếu `Payment:0011`; không nói ẩn hai nút hoàn khi `NotReturned` hoặc khi lần trước `Processing`/`Unknown`; nút qua cổng không ẩn khi hết lượt | Thêm `Payment:0011` vào hàng mã `409`; điều kiện hiện nút dẫn về guard §3.3 #2 |
| 7 | P3 | §15.4 bảng thay đổi ↔ arch §10.1 "Ba thay đổi không có phương án chọn" | §15.4 còn các dòng "Có — chờ người ký G2" không gắn `AQ`: 7, 8, 9 (đổi quyền đóng phiếu), 10, 11, 14, 28. Arch nói chỉ có **ba** thay đổi loại này. Người ký chỉ đọc §10.1 sẽ không thấy các dòng kia | Arch §10.1: ghi "ba thay đổi lớn nhất; các dòng còn lại xem SRS §15.4" và liệt kê số dòng |
| 8 | P3 | BR-010, TC-56 ↔ arch R9 | `HoanTienAsync` nhả khoá trước khi commit (`PaymentAppService.cs:297`), nên hoàn tay chen vào khe đó không thấy dòng chưa rõ vừa ghi ⇒ có thể trả hai lần, **kể cả khi cờ tắt**. Khe rất ngắn. Arch R9 có nêu khe này nhưng chỉ đòi đóng trước khi bật cờ | Arch R9: ghi khe này tồn tại cả khi cờ tắt, và hạn đóng `AQ11` phần giữ khoá là trước release |

## Không kiểm được

- Không đọc lại phần không đổi từ v1.9 (theo lời gọi); kết luận vòng 5 cho phần đó giữ nguyên.
- Năm CHECK mới chạy trên bảng tạm, chưa chạy trên bảng thật cùng backfill.
- Số dòng `PayRefunds` đang `ChoXacNhan`/`KhongXacDinh` và số lượng ba nhóm dữ liệu cũ `AQ7`: chưa đếm.
- Khe ở #8 suy từ mã nguồn và thứ tự interceptor UoW của ABP, chưa tái hiện bằng test.
- Không chạy `dotnet test` (phần đổi chỉ là tài liệu).

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–5 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 5 (23/12/2026, v1.9 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 6 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — BR-010 cho lần mới sau `Failed` hoặc `Succeeded` còn thiếu | P2 |
| 2 | đã đóng — `OrdRefunds.Method` theo thao tác (dòng 411, 416), TC-51 (v), TC-52 (i) | P2 |
| 3 | đã đóng — mã ở §3.3 #2, §6.2, §12; TC-50 (vii) | P2 |
| 4 | đã đóng — §15.4 dòng 22, 23 | P2 |
| 5 | đã đóng — "Phiếu cũ sai tiền" §3.1, §3.3 #2/#7/#11, §6.2, §12, TC-54 | P2 |
| 6 | đã đóng — ghi chú §3.2 viết lại, Q20 (`D-656`), TC-55 | P2 |
| 7 | đã đóng — §11 ghi đủ ba nhóm, nhóm 3 xử lý trước phát hành | P2 |
| 8 | đã đóng — A7, TC-48 (v) | P3 |
| 9 | đã đóng — "Thứ tự xét" §7.2, TC-47 (v) | P3 |
| 10 | đã đóng — ghi "toàn dấu cách", tầng ứng dụng chặn phần còn lại, TC-33 | P3 |
| 11 | đã đóng — hàng CHECK ở §5.1, TC-53 (v) | P3 |
| 12 | đã đóng — `Order.cs:651-677`, `:671` | P3 |
| 13 | đã đóng — TC-50 (iii) (a)–(f) | P3 |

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

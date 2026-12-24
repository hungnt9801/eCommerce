# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 10: 0 P1 · 0 P2 · 13 P3)

> Phần vừa sửa khớp code đã commit (`c01a94ba`, `f7b9042a`) và khớp `D-663`, `D-664`. P3 #5 của vòng 9 đã đóng. Còn 13 P3: 7 mục cũ và 6 mục mới, không mục nào chặn commit tài liệu này. Luật duy nhất đổi sau khi người ký là câu tiền tệ ở BR-023; tài liệu ghi rõ là chưa ký, người xác nhận khi duyệt lô.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2928 dòng, v1.12 bổ sung sau khi ký) · `docs/features/sales/SAL-006-arch.md` · `docs/features/loyalty/loy-001-diem-thuong.md` (v0.14) · `docs/features/loyalty/LOY-001-arch.md` |
| Ngày · vòng | 25/12/2026 · vòng 10 (kiểm nhanh, chỉ phần sửa chưa commit: `git diff -- docs/features/`, HEAD `f7b9042a`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của bốn tệp (so theo từ). Đọc thêm quanh hunk: `sal-006` 862–877, 957, 998–1000, 1110, 1140–1152, 2855–2888; arch 5–12, 78–96, 130–146, 160–192, 312–322, 383, 396, 428–433; `loy-001` 415–424, 488–492; `LOY-001-arch` 64–73, 80–99 và các dòng nhắc B1/B2. `decisions.md`: `D-658`…`D-664` |
| Máy | `check-feature-doc.ps1 -WP14`: `sal-006` exit 0 (23/23 BR có test), `loy-001` exit 0 (24/24) · `check:mermaid` 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` 1880 link + 4539 backtick, 0 chết |

graph: `codegraph_explore "OrderFulfillmentTransition.ChuyenAsync LoyaltyEarnGateway OrderReturnService.DongAsync OrderReturn.Dong SalesCustomerTurnoverReader …"` → `ChuyenAsync` kiểm VND sau `ChuyenThucHien`, trước khi lưu và gọi B1; `Dong` chỉ nhận `Received`/`Waived`; `DongAsync` chặn `SaiTienKieuCu` trước, cả hai ra `Sales:0010`. Khớp BR-023, E11, §3.1, §3.2.
graph: `codegraph_explore "GhiNhanDiemDonHangAsync GhiNhanDaoDiemTraHangAsync LoyaltyTelemetry SalesCustomerTurnoverReader.GetAsync GetDoiChieuSoDuAsync OrderReturnAppService.DongAsync"` → chữ ký B1/B2 khớp `loy-001` §1 và arch §3.3; đối chiếu số dư đúng bốn số hạng; đóng phiếu dùng `ReturnApprove`; metric có `channel = sales`.
graph: `codegraph_explore "LoyaltyUowLockHolder.GiuDenHetUowAsync LockKeys.Redeem LayHoacTaoAsync GhiNhanAsync XacNhanAsync ChangeFulfillmentStatusAsync"` → đường cộng điểm chỉ lấy khoá `Redeem` khi `diemSuDung > 0`; B1 luôn truyền `0` ⇒ giao đơn không lấy khoá này (phát hiện #8).
graph: `gitnexus context OrderFulfillmentTransition` → không thấy ký hiệu (chỉ mục chưa có code mới); đã dùng codegraph và đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Tìm `W30-2d`, `Orders.Manage`, `chưa gọi`, `CR chéo`, `nợ có chủ`, `kế hoạch` trên `sal-006`, `loy-001`, `SAL-006-arch`, `LOY-001-arch`, so với §36. Luật tiền tệ so giữa BR-023, §6.2, TC-38 (viii), §15.3 #6, §36, arch §3.3/§3.6/R1: cùng một luật | 3 phát hiện (#1, #10, #11) |
| D2 chéo tài liệu / code / D-xx | So từng câu mới với code: B1/B2, chỗ kiểm VND, guard đóng, quyền và nút `/TraHang`, đối chiếu số dư, tab "Công nợ", Web nạp Loyalty, `Money:0001` map `400`. `D-663` (1)–(4), `D-664` (1)–(6): khớp, trừ một chữ ở arch §2 | 5 phát hiện (#2, #3, #4, #8, #13) |
| D3 cơ chế thực thi | Luật tiền tệ, guard đóng, "một cửa" chuyển trục đều có test đỏ khi vi phạm. Việc đếm đơn khác VND trước release chưa nằm trong danh sách §11 | 2 phát hiện (#7, #12) |
| D4 SQL chạy được | Phần sửa không có khối `sql`, `bash`, `powershell` | 0 phát hiện |
| D5 test/probe/tệp có thật | Tìm 8 tên test được dẫn đích danh và ba nhóm `TC38_*`, `D664_*`, `B2_NEM__*`: đều có thật, đúng lớp. TC-14 lặp đúng 100 lần; TC-38 (viii) có đủ ba ca `USD` có khách, `USD` không khách, `vnd` | 1 phát hiện (#9) |
| D6 nhãn tin cậy | Mọi nhãn ✅ mới đều có code và test đi kèm; phần chưa có (`BR-022`, `2e`…`2h`) vẫn ghi là nợ hoặc kế hoạch | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Bảng đối chiếu có hàng `D-663`/`D-664` và thân đã sửa đúng chỗ bảng ghi; khác tiền tệ thì NÉM, không bỏ qua | 2 phát hiện (#5, #6, còn từ vòng trước) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `sal-006` TC-49 (dòng 998), TC-50 (dòng 999), Q17 (dòng 1110), §6.2 (dòng 579), §12 (dòng 896) | Còn từ vòng 9 #1: còn nhãn "kế hoạch" cho phần đã có code ở `W30-2a`; dòng 896 ghi `0013` "phải map khi khai" trong khi mã đã khai và Host đã map | Đổi nhãn: TC-49 (i), TC-50 phần `W30-2a`, CR-2 ở Q17 sang "✅ `W30-2a`"; dòng 579 và 896 ghi "mã đã khai và map ở `W30-2a`, chỗ NÉM `0013` ở `W30-2e`" |
| 2 | P3 | `sal-006` §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) (dòng 990) | Còn từ vòng 9 #2: luật "dòng `0` + `Unset` hoặc không gửi vẫn là khớp khi gửi lại đợt" ghi nguồn `D-661`, nhưng `D-661` chỉ nói về form và controller | Ghi nguồn là "cách hiểu `D-137` (5) theo code" |
| 3 | P3 | `sal-006` §11 nhóm 4 (dòng 873) | Còn từ vòng 9 #3: 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`"; ca đổi cách xử lý từ `Restock` sang `Damaged` thì `OnHand` đã đủ, người đọc có thể bù thừa | Thêm một câu cho ca này; danh sách hiện cả ba số: đã nhận, đã ghi `CustomerReturn`, đã ghi `DamagedIn` |
| 4 | P3 | `sal-006` §8.3 #1 (dòng 744), TC-08 (ii) (dòng 957) | Còn từ vòng 8 #3: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 5 | P3 | `sal-006` §6.2 (dòng 584), §12 | Còn từ vòng 8 #4: hàng `Return:0002` thiếu đường `23505` mà BR-022 đã ghi | Thêm "hoặc `23505` ở unique `VersionAfter`" |
| 6 | P3 | `sal-006` BR-022 (dòng 117) | Còn từ vòng 8 #5: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 7 | P3 | `sal-006` TC-51 (dòng 1000) | Còn từ vòng 7 #1: chưa có ca kiểm "cờ `Sales:Workers:Enabled` tắt ⇒ không đăng ký worker, có log" | Thêm vế này vào TC-51 trước lát `W30-2f` |
| 8 | P3 | `SAL-006-arch` §2, đoạn "Khoá ở Web" (dòng 92) | **Mới.** Câu "khoá `Redeem` của khách lấy khi đóng phiếu **hoặc giao đơn**" sai vế sau. B1 truyền `diemSuDung = 0` nên không lấy khoá `Redeem` (`LoyaltyEarnGateway.GhiNhanAsync` bước 0; chú thích `LoyaltyConsts.LockKeys`: "`Earn` không khoá"). `D-663` (3) cũng chỉ nói đóng phiếu. Kết luận của đoạn vẫn đúng: giao đơn dựa vào `ConcurrencyStamp` của `Customer` và unique bút toán | Bỏ "hoặc giao đơn"; thêm "giao đơn không lấy khoá này, ở Host cũng vậy" |
| 9 | P3 | `sal-006` dòng 115, 521, 524, 597 | **Mới.** `W30-2d` đẩy số dòng nên bốn chỗ dẫn trỏ sai. Dễ nhầm nhất là dòng 524: `OrderReturnAppService.cs:130` nay là quyền của `DongAsync`, không phải `GhiNhanHoanTienAsync` (`:145`). Dòng 521: `:92` nay là quyền của `HuyAsync`. Dòng 597: `:97-102`; dòng 115: `:281-286` của `TraHangAsync` | Dẫn theo tên hàm như dòng 47 đã làm |
| 10 | P3 | `LOY-001-arch` §1.3 (dòng 71), §2 (dòng 97), §3.1 (dòng 139), §8.2 #7 (dòng 405), dòng 452 | **Mới.** Còn ghi B1/B2 "chưa thêm vào interface", Sales → Loyalty là "SAU — WP-30". Dòng 83 vừa thêm lại nói Web đã nạp Loyalty từ `W30-2d`, nên hai dòng trong cùng §2 nói hai thời điểm khác nhau | Thêm "✅ đã có từ WP-30 `W30-2d`" ở dòng 97 và 139, hoặc một ghi chú đồng bộ ở đầu tệp như `SAL-006-arch` dòng 7 |
| 11 | P3 | `loy-001` §7.1 hàng `Pos` (dòng 492) | **Mới.** Ghi POS trả hàng gọi `GhiNhanDaoDiemTraHangAsync`. Từ `W30-2d` tên này là method B2 của Sales; POS gọi `GhiNhanDaoDiemTraHangBanLeAsync` (`RetailReturnAppService.cs:197`) | Sửa tên method ở hàng này |
| 12 | P3 | `sal-006` §11 | **Mới.** Việc `ops` đếm đơn khác `VND`, có khách, chưa giao **trước release** (`D-664` (6)) chỉ có ở §15.3 #6 và arch R1. Người làm theo danh sách kiểm dữ liệu ở §11 sẽ bỏ sót | Thêm một hàng ở §11 dẫn về §15.3 #6 |
| 13 | P3 | `sal-003` cạnh 5 (dòng 245) | **Mới, ngoài phần sửa.** Bảng cạnh `OutForDelivery → Delivered` chưa nói đơn có khách còn bị chặn khi ghi sổ hỏng hoặc khác `VND`, cũng chưa nói phải đi qua `OrderFulfillmentTransition`. Người thêm đường giao mới theo `sal-003` chỉ biết khi `Mot_cho_goi_duy_nhat` đỏ | Thêm một câu dẫn về BR-023 của `sal-006` |

## Không kiểm được

- Không đọc lại toàn văn bốn tệp (theo lời gọi là kiểm nhanh); kết luận các vòng trước cho phần ngoài hunk giữ nguyên.
- Không chạy `dotnet test`: chỉ xác nhận test có thật và đọc ca, chưa xác nhận chúng xanh.
- Câu "không nạp Loyalty thì `/TraHang`, `/DonHang` trả `500`" (§36, arch §2): thấy dòng nạp trong `eCommerceWebModule` và test dựng app service ở Web, không dựng Web để đo.
- Chưa có số đếm đơn khác `VND` và số đếm nhóm 4 trên dữ liệu thật; tài liệu ghi đúng là việc phải làm trước release.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–9 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 9 (25/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 8 P3)

| # vòng 9 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn — chép lên #1 | P3 |
| 2 | còn — chép lên #2 | P3 |
| 3 | còn — chép lên #3 | P3 |
| 4 | còn — chép lên #4 | P3 |
| 5 | đã đóng — commit `9aea206c` và phần sửa vòng này: các dòng 114–117, 207, 235, 364, 389, 390, 579–593, 891 của `sal-006` và §3.1 của `sal-003` không còn số dòng cũ của `OrderReturn.cs`, `OrderReturnService.cs`; dòng 235 và 593 mô tả đúng guard `OrderReturn.Dong`. Chỗ lệch mới do `W30-2d` ghi riêng ở #9 | P3 |
| 6 | còn — chép lên #5 | P3 |
| 7 | còn — chép lên #6 | P3 |
| 8 | còn — chép lên #7 | P3 |

### Vòng 8 (24/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 6 P3)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 9 | P2 |
| 2 | đã đóng ở vòng 9 | P2 |
| 3 | còn — nay là #4 | P3 |
| 4 | còn — nay là #5 | P3 |
| 5 | còn — nay là #6 | P3 |
| 6 | đã đóng ở vòng 9 | P3 |
| 7 | đã đóng ở vòng 10 (qua vòng 9 #5) | P3 |
| 8 | còn — nay là #7 | P3 |

### Vòng 7 (23/12/2026, v1.12 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 2 P3)

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — điều kiện thứ năm đã có ở §11 và arch §5.6; ca kiểm cờ tắt chưa có (nay là #7) | P3 |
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

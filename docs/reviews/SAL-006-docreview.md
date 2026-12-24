# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 9: 0 P1 · 0 P2 · 8 P3)

> Hai P2 của vòng 8 đã đóng. Phần vừa sửa khớp code đã commit (`fd148df8`, `72b92f33`) và khớp `D-661`, `D-662`; không đổi luật nghiệp vụ người đã ký ở `D-658`. Tám P3 còn lại là chữ và số dòng dẫn cũ, không chặn lát `W30-2d`.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2916 dòng, v1.12 làm rõ chữ) · `docs/features/sales/sal-003-state-machine-4-truc.md` · `docs/features/sales/SAL-006-arch.md` |
| Ngày · vòng | 25/12/2026 · vòng 9 (kiểm nhanh, chỉ phần sửa: `git diff 09fcb784 -- docs/features/sales/`, HEAD `72b92f33` + cây làm việc) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của ba tệp (so theo từ). Đọc trọn dòng: `sal-006` 11, 40–56, 114, 117 (BR-005/012/016/022), 210–239, 374, 391, 499, 521, 566, 579, 684, 696, 841, 873, 990–999, 1059, 1116, 1147–1151, 2835–2878; `sal-003` 276–290, 308–345, 1172–1205; arch 52, 96, 252–261, 400–404. `decisions.md`: `D-132`, `D-137`, `D-139`, `D-140`, `D-661`, `D-662`; biên bản 24/12/2026 |
| Máy | `check-feature-doc.ps1 -WP14`: `sal-006` exit 0 (23/23 BR có test), `sal-003` exit 0 (22/22) · `check:mermaid` 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` 1875 link + 4538 backtick, 0 chết |

graph: `codegraph_explore "KeHoachNhapHangTra OrderReturn.NhanHang OrderReturnLine.GhiNhanHang OrderReturnService.NhanHangAsync OrderReturnAppService.NhanHangAsync CustomerReturnGateway"` → `NhanHang` so đợt trước khi xét `Status`, trả phần tăng thêm (`OrderReturn.cs:348-412`); app service gọi cổng theo `KeHoachNhapHangTra.Lap` trong cùng method (`OrderReturnAppService.cs:93-124`).
graph: `codegraph_explore "OrderReturnLine.KhopSoDaNhan TinhPhanTang GanChungTuKho GanChungTuHangLoi KeHoachNhapHangTra.Lap TraHangController.NhanHang CustomerReturnGateway.NhapAsync …"` → `0` + `Unset` tính là khớp (`OrderReturn.cs:655`); số `-L` đã thuộc chứng từ thường ⇒ NÉM `Inventory:0024`; controller chặn số âm và danh sách lệch số phần tử (`TraHangController.cs:188-201`).
graph: `codegraph_explore "StockPostingService.GhiSoAsync TinhButToanChungTu DamagedIn StockDocumentType …"` → kiểm kê chỉ ghi phần lệch `OnHand`; bút toán `DamagedIn` chỉ sinh từ `ChoDongHangLoiKhachTra`. Khớp lý do của nhóm 4b.
graph: `gitnexus context NhapHangLoiKhachTraAsync` → không thấy ký hiệu (chỉ mục chưa có code mới); đã dùng codegraph và đọc thẳng tệp.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `chờ người ký`, `chờ ký`, `kế hoạch`, `code hiện`, `hôm nay`, `S14b`, `qa viết` trên hai tệp, so với §36. Luật nhận nhiều đợt so giữa §1 bước 9, BR-012, §3.2, §5.1, §7.3, §8.1, TC-41, §36: cùng một luật | 1 phát hiện (#1) |
| D2 chéo tài liệu / code / D-xx | So từng câu mới với code: số đợt, phần tăng thêm, số chứng từ, gộp SKU, quyền, map HTTP, cạnh trục 4, form `/TraHang`. `D-661` (1)–(4) và `D-662` (1)–(6): khớp. So code nhận hàng **cũ** (`git show 09fcb784:…`) với mô tả nhóm 4 | 3 phát hiện (#2, #3, #4) |
| D3 cơ chế thực thi | Luật nhận hàng có test cho từng nhánh NÉM. Truy vấn nhóm 4 chưa có và tài liệu ghi đúng là chưa có, giao `ops` + `qa`, chặn phát hành | 1 phát hiện (#8, còn từ vòng 7) |
| D4 SQL chạy được | Phần sửa không có khối `sql`, `bash`, `powershell`; truy vấn nhóm 4 mới mô tả bằng lời | 0 phát hiện |
| D5 test/probe/tệp có thật | Tìm 23 tên test/lớp test mới được dẫn: cả 23 có thật, đúng tệp. Mở dòng của các `tệp:dòng` mới thêm trong `Sales`, `Inventory`, Host, quyền, `DbContext`: đúng | 1 phát hiện (#5, dẫn dòng cũ) |
| D6 nhãn tin cậy | Mọi nhãn ✅ mới đều có code đi kèm; `Return.View`/`RefundManual` ghi 🔶 đúng vì chưa method nào dùng | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Bảng đối chiếu có `D-661`, `D-662` và thân đã sửa đúng chỗ bảng ghi; không so tiền bằng `==`, không thêm khoá mới | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | `sal-006` TC-49 (dòng 998), TC-50 (dòng 999), Q17 (dòng 1110), §6.2 (dòng 579), §12 (dòng 896) | Còn nhãn "kế hoạch" cho phần đã có code ở `W30-2a`. DoD (dòng 1059) ghi TC-49 (i) và TC-50 (ii) đã có test. Dòng 896 ghi `0013` "phải map khi khai", nhưng mã đã khai và Host đã map (`eCommerceHttpApiHostModule.cs:597`) | Đổi nhãn: TC-49 (i), TC-50 phần `W30-2a`, CR-2 ở Q17 sang "✅ `W30-2a`"; dòng 579 và 896 ghi "mã đã khai và map ở `W30-2a`, chỗ NÉM `0013` ở `W30-2e`" |
| 2 | P3 | `sal-006` §5.1 `LastReceiptRevision` (dòng 374), TC-41 (vii) | Luật "dòng `0` + `Unset` hoặc dòng không gửi vẫn là khớp khi gửi lại đợt" ghi nguồn `D-661`. Dòng `D-661` chỉ nói về form và controller, không nói về gửi lại đợt; `D-137` (5) chỉ ghi "số luỹ kế gửi lên == số đang lưu". Luật đúng với code (`OrderReturn.cs:359`, `:655`) và có test, chỉ nguồn sai | Ghi nguồn là "cách hiểu `D-137` (5) theo code" thay cho `D-661` |
| 3 | P3 | `sal-006` §11 nhóm 4 (dòng 873) | 4b ghi hàng lỗi "thiếu cả `OnHand` lẫn `Damaged`". Code cũ cho đổi cách xử lý giữa hai lần ghi: lần đầu `Restock` 2, lần sau `Damaged` 2 ⇒ `OnHand` đã đủ, chỉ thiếu `Damaged`. Truy vấn vẫn bắt được ca này (vế `DamagedIn`), nhưng người đọc mô tả có thể bù thừa `OnHand` | Thêm một câu cho ca đổi cách xử lý, và cho danh sách hiện cả ba số: đã nhận, đã ghi `CustomerReturn`, đã ghi `DamagedIn` |
| 4 | P3 | `sal-006` §8.3 #1 (dòng 744), TC-08 (ii) (dòng 957) | Còn từ vòng 8 #3: "đã nạp phiếu trước lúc bên thắng commit ⇒ `Return:0002`" chỉ đúng khi đơn cũng đã nạp; chỉ phiếu cũ thì ra `Order:0001` | Ghi "đã nạp phiếu **và đơn**"; thêm vế "chỉ phiếu cũ ⇒ `Order:0001`, 0 ghi" |
| 5 | P3 | `sal-006` dòng 114–117, 207, 235, 364, 389, 390, 579–593, 891; `sal-003` §3.1 (dòng 317, 318) | Còn từ vòng 8 #7, nay lệch thêm vì `W30-2c`: `OrderReturn.cs:291` (dòng 235) không còn là guard đóng phiếu, guard nay ở `OrderReturn.Dong` (`:421`). Tương tự với `:173`, `:286-293`, `:316`, `:339`, `:341` và `OrderReturnService.cs:95-98`, `:135`, `:176` | Ở lát `W30-2d` sửa dòng 235, 593 trước vì lát đó làm đúng guard này; dẫn theo tên hàm thay số dòng |
| 6 | P3 | `sal-006` §6.2 (dòng 584) | Còn từ vòng 8 #4: hàng `Return:0002` chỉ nêu "0 dòng, `ConcurrencyStamp` lệch", thiếu đường `23505` mà BR-022 đã ghi; §12 cũng vậy | Thêm "hoặc `23505` ở unique `VersionAfter`" |
| 7 | P3 | `sal-006` BR-022 | Còn từ vòng 8 #5: câu chỉ nói "thao tác trên phiếu", code áp cả cho bước tạo phiếu | Ghi "Khi tạo phiếu và trong mọi thao tác trên phiếu, …" |
| 8 | P3 | `sal-006` TC-51 (dòng 1000) | Còn từ vòng 7 #1: chưa có ca kiểm "cờ `Sales:Workers:Enabled` tắt ⇒ không đăng ký worker, có log" | Thêm vế này vào TC-51 trước lát `W30-2f` |

## Không kiểm được

- Không đọc lại phần ngoài hunk (theo lời gọi); kết luận các vòng trước cho phần đó giữ nguyên.
- Không chạy `dotnet test`: chỉ xác nhận test có thật và đọc tên, chưa xác nhận chúng xanh.
- Câu "đo trên HTTP thật thấy `PosStockGateway` đang có route" (§36, arch N6) là số đo trước khi sửa; chỉ kiểm được code và test hiện tại, không dựng lại.
- Chưa có số đếm nhóm 4 trên dữ liệu thật; tài liệu ghi đúng là chưa có.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–8 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 8 (24/12/2026, v1.12 làm rõ chữ — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 6 P3)

| # vòng 8 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — BR-016, ADR-12, F7, F18, F19, dòng 46/52/53/112/371, BR-005, TC-10 đều ghi "đã sửa ở `W30-2b`, xem §36"; ADR-12 còn cấm thêm khoá ở lớp gọi | P2 |
| 2 | đã đóng — `sal-003` §3.2 ghi đã ký `D-658`, a ở `W30-2a`, c ở `W30-2b`, cột đổi thành "Trước CR-3"; grep `chờ người`, `chờ ký` trong `sal-003` ra 0 dòng; TC-31…TC-37 dẫn đúng test có thật | P2 |
| 3 | còn — chép lên #4 | P3 |
| 4 | còn — chép lên #6 | P3 |
| 5 | còn — chép lên #7 | P3 |
| 6 | đã đóng — các dòng về `TraHangAsync` và hai API cũ dẫn `D-658`; header (dòng 11) và §15.4 nói rõ nhãn "chờ người ký G2" còn lại là chữ lúc trình | P3 |
| 7 | còn một phần — chép lên #5 | P3 |
| 8 | còn — chép lên #8 | P3 |

### Vòng 7 (23/12/2026, v1.12 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 2 P3)

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần — điều kiện thứ năm đã có ở §11 và arch §5.6; ca kiểm cờ tắt chưa có (chép lên #8) | P3 |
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

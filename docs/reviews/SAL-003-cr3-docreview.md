# Doc review — SAL-003 CR-2 (`D-609`) và CR-3 (`D-135`, `D-652`)

**VERDICT: DOC-OK** (vòng 2: 0 P1 · 0 P2 · 2 P3)

> Sáu phát hiện vòng 1 đã đóng hết. Phần sửa không đổi cạnh, mã lỗi hay TC. Còn hai P3 về chữ, không chặn trình ký.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-003-state-machine-4-truc.md` (1202 dòng) — chỉ phần đổi kể từ vòng 1 (`git diff -U0 30d2d877 HEAD`) |
| Ngày · vòng | 23/12/2026 · vòng 2 (nhánh `feat/gd3-wp30-rma`, `W30-1`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của diff trên + quanh hunk: dòng 280–291, 325–342, 655–662, 828–832, 883–888, 1125, 1140–1165; `sal-006` v1.11 §1 A7, §3.1, TC-48; `SAL-006-arch.md` vòng 3 §10.1 `AQ10`; `decisions.md` `D-652`, `D-653`, `D-654` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (22/22 BR có test, mục đối chiếu dòng 1190) · `check:mermaid` → 215 khối, 0 lỗi · link → 0 chết |

graph: `codegraph_explore "PaymentAppService HoanTienAsync … OrderReturn.Dong OrderReturn.Huy"` → `Huy` chặn khi đã nhận hàng (`OrderReturn.cs:215`), khớp hàng 34 (chưa nhận hàng, phần tiền dẫn sang `sal-006` §3.1 #5).
graph (vòng 1, còn hiệu lực vì code không đổi): `codegraph_explore "DonHangAppService.TraHangAsync DonHangController.TraHang OrderStatusAppService.RequestReturnAsync ApproveReturnAsync OrderReturn.GhiNhanHoanTien OrderReturn.Dong"` → `TraHangAsync` tự đi 3 cạnh, không qua `OrderReturnService` (`DonHangAppService.cs:411-440`), khớp ngoại lệ vừa thêm ở §3.2.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Ngoại lệ mới ở §3.2 so với hàng 25, 26, 28 và BR-016: cùng một nội dung. Ghi chú HTTP so với bảng §6.2 và §12 | 1 phát hiện (#2) |
| D2 chéo tài liệu / code / D-xx | Ngoại lệ khớp `D-653` (1)(2) và `sal-006` A7. Host chỉ map `Order:0013` (`eCommerceHttpApiHostModule.cs:591`); hai quyền trả hàng có ở `eCommerceConsts.cs:99-100`; `0001`, `0003` đo ra `403` ở §16.1: đều đúng. Hàng 34 dẫn sang `sal-006` §3.1 #5, không còn chép lệch | 0 phát hiện |
| D3 cơ chế thực thi | Câu cấm đặt guard "đã giao" vào máy trạng thái có ca đỏ là `TC-48` (iii) của `sal-006` | 1 phát hiện (#1) |
| D4 SQL chạy được | Phần đổi không có SQL hay lệnh | không có khối sql — 0 phát hiện |
| D5 test/probe/tệp có thật | `TC-48` có ở `sal-006` §14.1; các `file:dòng` mới mở đúng | 0 phát hiện |
| D6 nhãn tin cậy | ✅ "đã có" của hai quyền có code; phần chờ ký giữ ⬜ | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Lịch sử thay đổi có dòng "CR-3 (sửa DOCREV)"; hàng 32 bỏ Job, khớp hàng 28 | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §3.2 "Còn ngoài CR-3" (dòng 338) ↔ `sal-006` TC-48, §14.4 | Ngoại lệ đơn chưa giao dựa vào `TC-48` (iii), nhưng `sal-006` ghi `TC-48` **chỉ viết khi** ký `AQ10` (a). Ký (b) thì đường cũ vẫn chạy mà không ca nào giữ lối về kho này | Ghi "`TC-48` (iii) viết dù `AQ10` chọn (a) hay (b)", hoặc thêm một ca ở `sal-003` |
| 2 | P3 | §6.2 ghi chú "Cột HTTP là đích" (dòng 659) ↔ hàng `Order:0010` (dòng 656) | Hàng `0010` ghi `403` là số **hiện trạng**, trái câu "cột HTTP là đích" ngay dưới | Thêm "trừ hàng `0010`, `0013` ghi số đang chạy" |

## Không kiểm được

- Phần `sal-003` ngoài hunk: không đọc lại.
- §3 trục 1 còn 9 giá trị: nợ `Q11` (`D-655`), không tính vào CR.
- Bên gọi ngoài repo của `/api/app/order-status/request-return` và `approve-return`: chưa đo.
- HTTP `403` của `0006`, `0010` suy từ bảng `options.Map` của Host, chưa gọi API thật.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 1 (23/12/2026 — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 4 P3)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — ghi chú HTTP ở §6.2 (dòng 659) và §12 (dòng 885) | P2 |
| 2 | đã đóng — ngoại lệ ghi ở §3.2 (dòng 338), hàng 25, 26 | P2 |
| 3 | đã đóng — hàng "Setting" §16.1 có câu CR-3 | P3 |
| 4 | đã đóng — hàng 32 bỏ Job | P3 |
| 5 | đã đóng — §9 đổi nhãn "đã có" kèm dòng code | P3 |
| 6 | đã đóng — hàng 34 dẫn sang `sal-006` §3.1 #5 | P3 |

CR-1 ở `docs/reviews/SAL-003-cr1-docreview.md`.

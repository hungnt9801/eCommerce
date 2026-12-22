# Biên bản duyệt chuỗi gd3-3 — 5 mã đỏ cứng trước WP code

- Ngày: 22/12/2026 · Chuỗi `gd3-3` (`D-561`) · Hàng `T-n` · Căn cứ: `D-114` (M4, R3-3), `D-141`, `D-407`, `D-561`
- Đối chiếu: báo cáo DOCREV vòng cuối của từng mã (`DOC-OK`, 0 P1) và bản tóm tắt duyệt chuỗi `gd3-3` (Claude Doc, 22/12/2026)
- Mã **đỏ cứng**: người ký là chủ dự án, đồng thời là kế toán (`D-114` M4/R3-3).
- Ký ở đây cho phép **code**; mọi điều kiện ở cột "Điều kiện còn giữ" vẫn chặn **release**, gồm kế toán duyệt lô M4 các dòng `D-562`…`D-590` đang TẠM CHỐT.

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release) | Người ký | Ngày |
|---|---|---|---|---|---|
| SHP-003 | [shp-003](features/shipping/shp-003-cod-thu-ho-doi-cod.md) · [review](reviews/SHP-003-docreview.md) | Đã duyệt | Câu kế toán K1–K13 theo bảng dưới (K4 = (b) ⇒ BA sửa guard §3.2 #1 + BR-007 + 1 ca `TC-43` ở bước thiết kế WP-28); Q1–Q4, Q9 chờ nhà cung cấp (R3-1, R3-2, R3-4) — code fail-closed; API production cấm | NTH | 22/12/2026 |
| SAL-006 | [sal-006](features/sales/sal-006-tra-hang-rma-hoan-tien.md) · [review](reviews/SAL-006-docreview.md) | Đã duyệt | Q17 = (a): `SAL-003` thêm CR hẹp (miễn trục Reconciliation khỏi guard `Order.cs:612`, nhãn `Delivered` + `ReturnRejected` ⇒ "Thành công"), hàng 30 không đổi; `D-136`/`D-138`/`D-565` chờ kế toán duyệt M4 | NTH | 22/12/2026 |
| REP-002 | [rep-002](features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) · [review](reviews/REP-002-docreview.md) | Đã duyệt | **X1 = (a):** `SHP-002` (đã duyệt) phải được BA sửa (cột `ShpShipments.ProviderDeliveredAtUtc` + cổng đọc, `D-567` (5)), DOCREV và người ký lại **trước** khi code chuyển nguồn `DonHang` ở WP-32; P2 vòng 8 (khoá chốt kỳ) theo `D-572` (3); `D-566`…`D-571` chờ M4 | NTH | 22/12/2026 |
| REP-003 | [rep-003](features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) · [review](reviews/REP-003-docreview.md) | Đã duyệt | Q7 = giữ vô hạn (cùng `ACC-001` K5); P2 vòng 7 (`RepRunLog` "chạy tiếp") sửa ở bước thiết kế WP-33; phụ thuộc X1 của `REP-002`; `D-572`…`D-580` chờ M4 | NTH | 22/12/2026 |
| ACC-001 | [acc-001](features/accounting/acc-001-xuat-lieu-ke-toan-excel-csv.md) · [review](reviews/ACC-001-docreview.md) | Đã duyệt | K1–K9 theo bảng dưới; còn chờ dữ liệu: số hiệu tài khoản bảng Nợ/Có (K2), 1 file mẫu nhập của phần mềm kế toán (K3), biên bản nhập thử thật (K7); P2 vòng 3 sửa ở bước thiết kế WP-34; `D-581`…`D-589` chờ M4 | NTH | 22/12/2026 |

`REC-003` **chưa ký** ở biên bản này: chưa có file bảng kê COD thật (R3-4, `D-561` ①) nên WP-29 chuyển sang chuỗi sau; `Q10`, `Q18`, `Q20` và câu kế toán `Q3`, `Q7`, `Q8` trả lời khi mở lại.

## Câu trả lời của người / kế toán

| Câu | Trả lời |
|---|---|
| SHP-003 K1 | (a) chỉ dùng trần COD của hãng (GHN 5.000.000 đ, chưa đo sandbox) |
| SHP-003 K2 | (a) `Cod.ApprovalThresholdAmount` = 2.000.000 đ |
| SHP-003 K3 | (a) tăng và giảm COD dùng chung một ngưỡng |
| SHP-003 K4 | (b) đổi COD về 0 **luôn** chờ duyệt, bất kể ngưỡng |
| SHP-003 K5 | `Cod.MaxAdjustmentsPerShipmentPerDay` = 3 |
| SHP-003 K6 | (c) bật "người duyệt ≠ người yêu cầu" khi tenant có ≥ 2 người giữ quyền duyệt; chỉ 1 người ⇒ admin tenant duyệt |
| SHP-003 K7 | `Cod.OtpTtlSeconds` = 300 (chưa xác minh với hãng) |
| SHP-003 K8 | `Cod.OtpMaxAttempts` = 5 |
| SHP-003 K9 | `ShippingHub.Cod.StaleRequestMinutes` = 15 |
| SHP-003 K10 | `ShippingHub.Cod.ReconcilePeriodSeconds` = 900 |
| SHP-003 K11 | (b) SLA xử lý tay ≤ 1 ngày làm việc (quy trình vận hành, 0 sửa code) |
| SHP-003 K12 | Độ dài tối thiểu lý do = 10 ký tự |
| SHP-003 K13 | (a) `CodCollected` không dùng làm căn cứ ghi doanh thu/tiền đã về |
| SAL-006 Q17 | (a) |
| REP-002 X1 | (a) sửa + ký lại `SHP-002` trước khi code chuyển nguồn `DonHang` |
| ACC-001 K1 | (B) chế độ kế toán doanh nghiệp nhỏ và vừa (Thông tư 133/2016 của Bộ Tài chính) |
| ACC-001 K2 | (B) chỉ `SourceKind` dùng lúc go-live; số hiệu tài khoản điền sau |
| ACC-001 K3 | (A) gửi 1 file mẫu nhập thật + tên/phiên bản phần mềm kế toán (sau) |
| ACC-001 K4 | (A) đĩa máy chủ app + đưa `RootPath` vào backup |
| ACC-001 K5 / REP-003 Q7 | (A) giữ vô hạn cả file đã xuất lẫn chi tiết ngày (hai Setting = 0) |
| ACC-001 K6 | (A) tỉ lệ điểm→tiền có hiệu lực theo thời gian + chụp lúc tiêu; **không** bắt buộc trần % lúc go-live |
| ACC-001 K7 | (A) chủ dự án nhập thử 1 file mỗi scope vào phần mềm kế toán trên dữ liệu UAT, ghi biên bản |
| ACC-001 K8 | (A) chiết khấu cấp chứng từ **không** làm giảm giá tính thuế GTGT — giữ VAT tính trên dòng như POS |
| ACC-001 K9 | (A) ánh xạ Nợ/Có không chi tiết theo kênh/sàn |

Mỗi câu trả lời được `decider` ghi thành một dòng `D-xx` (người chốt) ở phiên nhận biên bản này.

Người duyệt: NTH — 22/12/2026

# Doc review — SHP-001 Adapter GHN tính phí & vận đơn (v0.5.9) + SHP-001-arch — kiểm nhanh sau D-518

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md` (v0.5.9) · `docs/features/shipping/SHP-001-arch.md` |
| Ngày · vòng | 13/12/2026 · kiểm nhanh `D-513` (1) sau `D-518` (commit `98b9bb94`), phiên N237 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | **Không** đọc toàn văn: kiểm nhanh theo `D-513` (1), chỉ phần vừa đổi + chỗ liên quan. SRS dòng 20–31, 101–120, 173–218, 366–403, 683–706, 862–873, 931–1027, 1084–1157, 1322, 1338, 1373–1394 · arch dòng 161–214, 351–354, 403–423, 441–463 · `decisions.md` dòng 546 (`D-518`) |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 27/27 BR có test, mục đối chiếu Nhanh ở dòng 1394; 0 lỗi) |

Đồ thị (bắt buộc với kết luận về code):

- graph: `codegraph_explore` "ShipmentFailureMapper Map IsModuleErrorCode Shipment CoTheHuy ApplyCancel ShipmentWeight Tinh" → `ShipmentFailureMapper.cs:27-31` (tập hằng dựng bằng reflection, `Ordinal`), `:39-40` `IsModuleErrorCode`, `:42-85` `Map` (Business/Configuration + mã hợp lệ ⇒ `KhongRoKetQua` = `TransientFailure` + `0103` + `EtoKind = Transient`, giữ mã; không mã ⇒ `Rejected`, mã `null`; default ⇒ `TransientFailure`); `Shipment.cs:217-219` `CoTheHuy()` = `Draft` hoặc (`Created` + `LastProviderEventAtUtc is null` + `PendingConfirmStatus is null`); `:227-241` `ApplyCancel` dùng lại vị từ, sai ⇒ `0105`. Khớp BR-026, §3.2 #4/#6/#8, arch §3.5, §5.2.
- graph: `codegraph_explore` "ShipmentWeight.Tinh ShipmentWeightLine ShippingHubErrorCodes Shipment.LastProviderEventAtUtc …" → `ShipmentWeight.cs:18-57`: âm ⇒ `0110` (dòng 20-21) trước nhánh `> 0`; `null`/`0` ⇒ `Σ`; SKU `null`/âm ⇒ `0110`; `count == 0 || total <= 0` ⇒ `0110`; `Quantity <= 0` ⇒ `ArgumentOutOfRangeException`; `Shipment.cs:104-105` NÉM khi `totalWeightGrams < 0`. Khớp BR-023, §5.2 `TotalWeightGrams`, arch §3.5.
- graph: `codegraph_explore` "OrderShippingDirectory GetAsync CarrierFeeRequest IOrderExistenceProbe" → `OrderShippingDirectory.cs:18-57` dùng `FindAsync` với filter mặc định (xoá mềm ⇒ `null`), `UnitWeightGram: null`, `Delivery: null`; `CarrierFeeRequest` có ở `Domain/Carriers/CarrierFeeRequest.cs:9`. Khớp arch §3.3 và §7 "trạng thái".
- `Grep` (văn bản): `ShippingHubErrorCodes.cs` có đúng 13 hằng `0101`–`0113`, **0** hằng `04xx`.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Với từng luật mới của `D-518` (Q1 tập hằng, Q2 biên cân, Q3 `CoTheHuy`, Q4 `Rejected` không mang mã): grep SRS tìm chỗ còn nói theo luật cũ — `null ⇒ Σ`, `WeightGram = null`, `0401`/`0402`, `đã lấy hàng` | 1 P2 (#1), 3 P3 (#3, #4, #5) |
| D2 chéo tài liệu / code / D-xx | Đối chiếu dòng gốc `D-518` ①–⑥ với §1 E3, BR-023, BR-026, §3.2 #4/#6/#8, §5.2, §6.3, §8.2 #6, §10, §12, TC-20/54/61/62, §15.4, arch §3.3/§3.5/§5.2/§7/§9.1 S18; code qua 3 truy vấn đồ thị ở trên; mọi `file:dòng` nguồn trong `D-518` ③ (`:206`, `:208`, `:374/:382/:399`, `:694`, `:1107`, `:1141`, `:1148`, `:1149`, `:1390`; arch `:207/:210`, `:353`, `:462`) trỏ đúng dòng hiện tại | 1 P2 (#2) |
| D3 cơ chế thực thi | BR-023 (biên cân) ⇒ `BR023_Q2_*` + `TC54_*` đỏ; BR-026 Q1/Q4 ⇒ `TC62_Q1_*` (gồm `0999`, `0401`), `TC61_Q4_*`, `Q4_BR026_duyet_MOI_to_hop_*`, `Q1_IsModuleErrorCode_*`; §3.2 #6 ⇒ `Q3_CoTheHuy_*`, `TC20_*`, `Q3_TC20_*`, `TC51_*`. Phần app service (kiểm vị từ trước lời gọi hãng, 0 lời gọi huỷ) chưa có code — đúng là kế hoạch `W20-2f` và TC-20 không gắn ✅ | 0 phát hiện |
| D4 SQL chạy được | Không có khối `sql` trong phần vừa đổi (các hunk của `98b9bb94` không chạm khối sql nào) | 0 phát hiện — không có khối sql trong phạm vi |
| D5 test/probe/tệp có thật | `Grep` tên method trong `test/eCommerce.Tests/ShippingHub/`: `ShipmentFailureMapperTests.cs` (`TC61_i_*` :134, `TC61_ii_iii_*` :150, `TC61_Q4_*` :162, `TC62_Q1_*` :182, `Q4_BR026_duyet_*` :224, `Q1_IsModuleErrorCode_*` :301/:322); `ShippingHubHamThuanTests.cs` (`TC54_a`…`TC54_e` :182–218, `BR023_Q2_*` :228/:234/:244, `BR023_*` :253/:264 — dải `:181-265` đúng); `ShipmentStateMachineTests.cs` (`Q3_CoTheHuy_*` :306/:317, `Cancel_*` :340/:351, `TC20_*` :362, `Q3_TC20_*` :373, `TC51_*` :391). Dải `:133-169` của TC-61 đúng (hết method `TC61_Q4_*`) | 0 phát hiện |
| D6 nhãn tin cậy | ✅ ở BR-023 (`ShipmentWeight.cs:18-57`), BR-026 (`ShipmentFailureMapper.cs:42-85`), §3.2 #6 (`Shipment.cs:217-241`), §5.2 (`Shipment.cs:104-105`), TC-54, TC-61 (mức hàm thuần; Pha 3/outbox/metric ghi đúng 🔶 `W20-2f`), arch §3.3 (`OrderShippingDirectory.cs:18-57`): đều mở đúng dòng qua đồ thị | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: §3.2 #6/#8 ghi `0105` + 0 lời gọi hãng; #11–#14 Mermaid: hunk không chạm khối `stateDiagram` (§3.1 dòng 177–189); #7 tiền/cân `decimal`: BR-023 giữ `decimal` + `Ceiling` một lần; mục đối chiếu Nhanh còn ở dòng 1394 (máy OK) | 1 P3 (#6) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §1 Pre-condition dòng 111 ("khi `null` ⇒ `Σ`"), §1 Basic Flow bước 1 dòng 113 ("`null` ⇒ `Σ Product.WeightGram × Quantity`"), §15.1 Q5 dòng 1322 | Ba chỗ vẫn nói chỉ `null` mới tính `Σ`, trái BR-023 / §5.2 dòng 382 / `D-518` (2): "`null` **hoặc** `0` ⇒ `Σ`; **âm** ⇒ NÉM `0110`". Đường gây lỗi: lát `W20-2g` (ước tính phí theo đơn) dựng theo Basic Flow bước 1; nếu người làm viết `orderWeight ?? Σ` thay vì gọi `ShipmentWeight.Tinh`, đơn có `WeightGram = 0` sẽ gửi hãng 0 g ⇒ sai phí ước tính, còn đơn có cân âm thì lọt qua | Sửa dòng 111 và 113 thành "`Order.WeightGram` > 0 ⇒ dùng nguyên; `null`/`0` ⇒ `Σ`; âm ⇒ `0110` — **một** hàm `ShipmentWeight.Tinh` (BR-023, `D-518` (2)) dùng cho cả ước tính lẫn tạo". Ở Q5 dòng 1322 thêm một câu "biên `0`/âm: `D-518` (2)" (không sửa phần đã chốt của `D-114`) |
| 2 | P2 | §12 dòng 992, cột "Phản hồi" | Còn ghi "HTTP theo §6.3 của mã đã ghi (`0101`/`0102`/`0401` ⇒ `400`, `0402` ⇒ `502`)". Theo `D-518` (1) và code (`ShippingHubErrorCodes` không có hằng `04xx`; `TC62_Q1_*` có biến thể `"eCommerce:Shipping:0401"` ⇒ `0103`), hôm nay `0401`/`0402` bị ghi thành `0103` và trả `400`, không ra `502`. Đường gây lỗi: QA/BE `W20-2f` dựng bảng map HTTP hoặc test theo dòng này sẽ mong `502` cho `0402` ⇒ test đỏ, hoặc thêm nhánh đặc biệt ngoài tập hằng, trái `D-518` (1) | Đổi thành "`0101`/`0102` ⇒ `400`; mã `04xx` chỉ giữ nguyên **sau khi** `SHP-004` khai hằng vào `ShippingHubErrorCodes` (`D-518` (1)), trước đó ⇒ `0103`/`400`". Bỏ cặp `0401 ⇒ 400`, `0402 ⇒ 502` khỏi phần mô tả hành vi hiện tại |
| 3 | P3 | §6.3 dòng 701 (`0110` "Khi nào") và §12 dòng 981 ("Đơn thiếu cân nặng") | Chỉ nêu "`Order.WeightGram = null` và thiếu cân ≥ 1 SKU (hoặc không có dòng)"; thiếu các ca `D-518` (2) cũng NÉM `0110`: `Order.WeightGram` âm, SKU cân âm, mọi SKU `0 g`/tổng ≤ 0. Hành vi do BR-023 + TC-54 quy định đúng, chỉ là bảng mã lỗi mô tả thiếu | Bổ sung các ca này vào hai dòng (trỏ BR-023) |
| 4 | P3 | TC-63 dòng 1150 ("một dòng mang `0402`"); §15.1 Q21 dòng 1338 ("`0102`/`0401`") | Theo `D-518` (1), attempt không thể mang `FailureCode` `0402`/`0401` khi chưa có hằng (mapper ghi `0103`). Fixture TC-63 chèn trực tiếp nên vẫn chạy được, nhưng khiến người đọc tưởng attempt có thể mang mã đó | TC-63 đổi sang một hằng thật (vd `0101`, như cách TC-61 (ii) đổi sang `0106`) kèm ghi chú "đổi về `0402` khi `SHP-004` khai hằng"; Q21 thêm "(`04xx` ⇒ `0103` tới khi có hằng — `D-518` (1))" |
| 5 | P3 | §1 A4 dòng 114 ("Sau khi hãng đã lấy hàng ⇒ NÉM"), §3.1 nhãn cạnh `Created --> Cancelled` dòng 185, §6.3 `0105` dòng 696, §12 dòng 1006 | Các chỗ này vẫn diễn đạt là "huỷ được trước khi lấy hàng", lỏng hơn `Shipment.CoTheHuy()` (`D-518` (3): có **bất kỳ** sự kiện hãng hoặc đang chờ đối soát là không huỷ được). Không mâu thuẫn về hành vi (§3.2 #6/#8 là nguồn), nhưng người làm FE/CSKH có thể hiểu là sự kiện trước lấy hàng (vd chờ lấy) vẫn huỷ được | Ở A4, §6.3 dòng `0105` và §12 dòng 1006 thay cụm "sau khi hãng đã lấy hàng" bằng "khi `Shipment.CoTheHuy()` sai (đã có sự kiện hãng hoặc đang chờ đối soát — §3.2 #6)"; nhãn §3.1 có thể giữ nhưng thêm «CoTheHuy» |
| 6 | P3 | BR-023 dòng 116, §12 | `D-518` (2) chốt "`Quantity ≤ 0` = lỗi lập trình (`ArgumentOutOfRange`)" và code đã làm thế (`ShipmentWeight.cs:31-32`, test `BR023_so_luong_dong_nho_hon_hoac_bang_0_*` :264), nhưng SRS không nêu. Ở Pha 0 ngoại lệ này lộ ra thành `500`, không phải mã nghiệp vụ | Thêm một vế vào BR-023: "dòng `Quantity ≤ 0` ⇒ `ArgumentOutOfRangeException` (lỗi lập trình/dữ liệu đơn hỏng, không phải mã nghiệp vụ)", và nếu muốn thì thêm một dòng ở §12 |

## Không kiểm được

- Kiểm nhanh theo `D-513` (1), không đọc toàn văn: các mục ngoài phần vừa đổi (§0, §2, §4, §6.1–§6.2, §6.4–§7, §9, §11, §13, §14.2–§14.4) không soát lại ở vòng này.
- D4: không có khối sql trong phạm vi nên không chạy psql.
- Không chạy `npm --prefix tools run check:mermaid` / `kiem-link-tai-lieu.ps1` (vai chỉ đọc; hunk không chạm Mermaid). ORCH chạy ở cổng.
- `addr-002` / `sal-002` (cũng đổi trong `98b9bb94`): ngoài phạm vi được giao.

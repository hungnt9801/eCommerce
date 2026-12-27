# Review code `REP-002` — lát A/3 (đường ghi backend) — 28/12/2026

- Phiên `N318` · WP-32 · hàng `W32-4` bước F5 · vai `rev` · vòng 1
- Nhánh: `feat/gd3-wp32-bao-cao-lai-gop` · base `2d064d97` · head `9649c977`
- Diff: 40 tệp, +2648/−355 dòng ở `modules/{ShippingHub,Pricing,Inventory}` và ba project `Reporting` (gồm cả phần đọc thuộc lát B), cộng hai migration (58 + 123 dòng, không tính `*.Designer.cs`)
- SRS: `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` §4.2, §8.1, §8.2, §12; `REP-002-arch.md` §5.4, §5.5, §5.6, §7.4, §10

## Phạm vi đã đọc

Đọc đủ: `TongHopBaoCaoService`, `BoNapDon`, `BaoDongNgay`, `XepNgayGhiNhan`, `KhoangTongHop`, `SoSanhO`, `TongHopDoanhThu`, `TinhLaiGop`, `AggDailySales` (gồm mốc), `CongKyChot`, `LuatKyChot`, `KhoangChot`, `SoDoiChieu`, `RepConsistencyCheck`, `BamKyChot`, `ReportingLockKeys`, `ReportingOptions`, Setting, `AnhXaNguonBanHang`, `NhatKyAggregate`, hai worker (tổng hợp, rebuild), phần chốt kỳ và đối chiếu của `ReportAdminAppService`, `DeliveredShipmentReader`, diff `Shipment`, `CostPriceLookupAdapter`, hai migration.

Chưa đọc: `ReportAppService`, Contracts, controller, quyền (lát B); FE và test (lát C, chỉ mở `BaoDongNgayTests.cs`); `ReportingApplicationModule`, `.csproj`; `eCommerceDbContextModelSnapshot.cs` và hai `*.Designer.cs`; phần `ApplyAsync` của `ShipmentReconciler` ngoài khối log mới. `TongHopLaiGop.cs` (gộp lúc đọc) chỉ đọc lướt, thuộc lát B. Không chạy build hay test: các kết luận dưới đây từ đọc code.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | Xếp ngày theo `D-683`/`D-707`, mốc theo `D-709`/`D-711`, chặn chốt kỳ `D-705`/`D-712` khớp code. Bao đóng S rộng hơn định nghĩa ở SRS §4.2: #1 |
| B. Tiền, dữ liệu | Giá vốn chụp `numeric(18,4)` nguyên giá, làm tròn một lần ở dòng (`D-566`); phí làm tròn một lần ở tổng ô (`D-691`); `NULL` không bị đổi thành `0`. Xoá lọc đủ ngày và nguồn, trong một giao dịch. Cặp giá vốn trả về được kiểm đúng thứ tự trước khi ghép |
| Khoá, đua | Lượt ghi: khoá kỳ chốt shared rồi khoá ghi đơn, giữ tới commit; chốt kỳ: exclusive rồi khoá đối chiếu. Không thấy thứ tự ngược gây deadlock. Kỳ đọc sau khi có khoá; hạn lệnh dài hơn hạn khoá; ngoài UoW transactional thì ném |
| C. Tenant | Worker đổi tenant trước mọi UoW; khoá theo tenant; chỗ tắt filter duy nhất chỉ lấy `TenantId`. Cổng vận đơn chạy dưới filter |
| Migration | Chỉ thêm cột/index/CHECK, có `Down`. `CostMissing` mặc định `true` nên dòng cũ và bản cũ còn chạy đều qua CHECK. `ProviderDeliveredAtUtc` trống ở dòng cũ, bên đọc rơi về `ConfirmedAtUtc`. Rủi ro khoá bảng: #3 |
| D-715 ⑥ | Đạt. `handover-n316.md` ghi rõ run `52163337618` đỏ ở bước 26, bước 27 chưa chạy, cổng cục bộ đỏ 24/25, "chưa có G6". Không có câu "G3 exit 0", "CI xanh", "G6 đạt". `-Evidence` ở `agents/state/phien-gd3-3.json:757` nói đúng như vậy. Commit cuối của `N316` (`e9a288b7`) chỉ chạm `docs/**`, `agents/state/**`. Số unit, integration trong bảng khớp chữ `D-715`; tôi không mở log CI |

graph: `codegraph_explore "BaoDongNgay TinhAsync XepDon BoNapDon NapUngVienAsync TinhVaGhiAsync ChanNeuQuaTran"` -> `TinhVaGhiAsync` (`TongHopBaoCaoService.cs:384`) → `TinhAsync` (`BaoDongNgay.cs:32`) → `ChanNeuQuaTran` (`:155`); một bên gọi duy nhất; `XepDon` gọi `CanTinh(ngày đích)` không điều kiện ở `:107`
graph: `codegraph_explore "Order OrderLine ... ShipmentReconcileWorker reconcile interval ApplyProviderEvent"` -> worker đối soát mặc định 900 s; `OrderLine` chỉ có đường thêm, không có đường xoá

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `modules/Reporting/eCommerce.Reporting.Domain/BaoCao/BaoDongNgay.cs:93-108` và `:124-127` | **Cờ bật: bao đóng S lan ngược qua mọi ngày mở, vượt 366 ngày thì job dừng hẳn, kể cả doanh thu quầy.** Mỗi ngày D trong S nạp cả đơn *được xác nhận* ở D. Đơn nào có ngày giao sớm hơn D thì ngày giao đó bị đưa vào S, dù đơn không có dòng nào ở ô D. Ngày mới lại nạp đơn xác nhận trong ngày của nó, và cứ thế lùi tiếp | Đơn A giao 23:50 ngày 10, đối soát 00:05 ngày 11 (worker chạy 15 phút một lần); đơn B giao tối ngày 9, xác nhận ngày 10; tương tự cho các ngày trước. Lượt tự động ngày 11: A kéo ngày 10, B kéo ngày 9, … dừng ở ngày đầu tiên không có đơn như vậy hoặc ở kỳ đã chốt. Hậu quả: (a) mỗi 5 phút đọc lại toàn bộ khoảng mở và giữ khoá suốt thời gian đó, nên chốt kỳ (chờ 2 s) dễ nhận `409`; rebuild N ngày đọc lại cỡ N² ngày; (b) hơn 366 ngày mở liền chuỗi ⇒ `Reports:0003` mỗi nhịp, rollback cả `BanLe`, và lời khuyên "chia khoảng nhỏ hơn" không gỡ được vì một ngày cũng lan như vậy. SRS §4.2 chỉ cho vào S ô chứa fact cũ và ô đích của dòng *đang có fact ở một ô thuộc S*, còn đơn khác thì "giữ dòng ra D". Số ghi ra vẫn đúng. Không ca nào trong `BaoDongNgayTests.cs` phủ chuỗi này | Trong vòng lặp `:124-127`, bỏ qua (không ghi vào `daXep`) đơn vừa có ngày đích khác `ngay` vừa không có `NgayCu` bằng `ngay`. Đơn mầm vẫn xếp như cũ nên không mất đơn. Thêm ca: ba đơn nối chuỗi giao D−1/xác nhận D, mỗi đơn đã có fact đúng ngày giao, mầm chỉ có đơn cuối ⇒ S chỉ gồm một ngày. Sửa câu "S hội tụ" ở `REP-002-arch` §5.4 cùng commit |
| 2 | P2 | `modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:546-552`; `ReportAdminAppService.cs:570-590` | **Giá vốn duyệt muộn quá 3 ngày không tự vào báo cáo, và kỳ vẫn chốt được khi còn thiếu.** SRS §5.2.2 ghi "giá vốn duyệt muộn vẫn vào được khi kỳ còn mở", nhưng code chỉ tra lại ở ô được tính lại, tức trong khoảng đọc lại hoặc khi rebuild. Đối chiếu chỉ so số dòng, số chứng từ, doanh thu | Giá vốn bình quân tháng 11 duyệt ngày 05/12 với hiệu lực từ 01/11. Fact 01–30/11 đã ghi `CostMissing = true`; job ngày 05/12 chỉ đọc 03–05/12 nên lãi gộp tháng 11 vẫn trống. Chốt tháng 11 qua cả đối chiếu; sau đó rebuild bị `0011`, phải mở lại kỳ. Áp cho cả `BanLe`, không phụ thuộc cờ. Có cờ thiếu giá vốn trên màn nên không sai số, chỉ thiếu số. Tôi không thấy bước này trong runbook §7.4 | Tối thiểu: thêm vào runbook §7.4 "duyệt giá vốn xong thì rebuild `DoanhThu` khoảng đó trước khi chốt kỳ", và sửa câu ở §5.2.2 cho đúng điều kiện. Nên có: log `Warning` hoặc trả số dòng thiếu giá vốn khi chốt kỳ. Chặn hẳn chốt kỳ là quyết định riêng (`decider`) |
| 3 | P3 | `src/eCommerce.EntityFrameworkCore/Migrations/20261226134601_Added_ShippingHub_ProviderDeliveredAt.cs:20-35`; `20261227025615_Wp32_BaoCao_LaiGop.cs:62-75` | Tạo index thường và thêm CHECK có kiểm ngay trên bảng đã có dữ liệu: chặn ghi `ShpShipments` và khoá `RptFactSalesLines` trong lúc quét | Bảng lớn thì webhook giao vận và job báo cáo phải chờ suốt migration. Hiện bảng vận đơn gần như trống (arch §10 K1) nên rủi ro thấp | Ghi vào tài liệu triển khai: chạy `DbMigrator` khi ít giao dịch, đo số dòng hai bảng trước. Không sửa migration |
| 4 | P3 | `TongHopBaoCaoService.cs:236-239`; `BaoCao/TongHopDoanhThu.cs` (hàm `TinhNgay`) | Chi phí cố định mỗi nhịp tăng: bốn lệnh lấy `TenantId` khác nhau trên toàn bảng hoá đơn, đơn, tồn kho; phép gộp một ngày duyệt mọi dòng cho mỗi chứng từ | Trước WP-32 một ngày chỉ tính một lần; nay 3 ngày mỗi 5 phút. Ngày có hàng nghìn chứng từ thì thời gian tăng theo bình phương | Gom dòng theo chứng từ bằng `ToLookup` trước khi duyệt; theo dõi `DurationMs` đã có trong log. Không chặn |

Đã xét và không coi là lỗi: `SnapshotHash` không gồm cột phí và giá vốn (`D-572` (4), arch §4.3 ghi không đổi); `0011` làm cả lượt lùi khi đơn có hai ngày đích đã chốt (`D-683`); hoá đơn commit sau lúc chốt kỳ (arch K8); phí trên đơn chưa có nguồn ghi (arch K7, `D-692`, `D-701`); mốc chậm hơn kỳ chốt (`D-713`).

## Kết luận

0 P1, 2 P2, 2 P3. Kết luận `CHANGES` vì #1: nó nằm trên đường ghi doanh thu, lệch định nghĩa bao đóng S trong SRS đã ký, và có thể dừng cả báo cáo bán lẻ. Lỗi chỉ xảy ra khi cờ `Reporting:DonHangTheoMocGiao` bật (mặc định của code; production được yêu cầu đặt `false`), nên không phải P1. Chuỗi càng dễ kéo dài khi nhiều đơn giao sát nửa đêm hoặc đối soát chậm. #2 xử lý được bằng tài liệu.

VERDICT: CHANGES

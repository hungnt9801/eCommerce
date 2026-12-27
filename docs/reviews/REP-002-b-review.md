# Review code `REP-002` — lát B/3 (API đọc backend) — 28/12/2026

VERDICT: CHANGES

- Phiên: N318, WP-32, W32-4 bước F5
- Diff: `2d064d97..HEAD`
- P1: 0 · P2: 1 · P3: 3
- Vì sao `CHANGES` khi không có P1: #1 là P2 chạm tiền (lãi gộp trả ra sai mà không có cờ).

## Phạm vi đã đọc

- `ReportAppService.cs`, `Application.Contracts`, `TongHopLaiGop.cs`, `TinhLaiGop.cs`, `ReportsController.cs`, khai quyền, map mã lỗi ở Host.
- Đối chiếu `rep-002` §6, §8, §9 và `D-568`…`D-571`, `D-714`.
- Không đọc: đường ghi (lát A), FE và test (lát C). `schema.d.ts` chưa đối chiếu từng trường. Không chạy build hay test.

## Đã kiểm, không thấy lỗi

| Mục | Kết quả |
|---|---|
| Công thức kỳ/điểm | `Revenue − giá vốn − phí sàn − phí ship`, không trừ VAT, không trừ chiết khấu lần hai (`TinhLaiGop.cs`, `TongHopLaiGop.cs:102-108`) |
| Làm tròn | Một lần ở dòng rồi nhân số dòng; nhóm DB cùng số lượng và đơn giá nên bằng cộng từng dòng |
| Thiếu giá vốn | `CostAmount`, lãi gộp, tỷ lệ và cầu nối là `null`; không có nhánh nào thay bằng `0` |
| Ô phí `NULL` | Tách đúng `FeesNotAggregated` và `ReadModelBeforeGrossMargin`; không bật `CostMissing`; `data-quality` cũng bỏ các ô này khỏi số đếm giá vốn |
| Lọc SKU | Chỉ thu hẹp `HangSku`, `TongSoSku`; lãi gộp và cầu nối trống; `0018` xét cả phạm vi (`D-714`) |
| Phân trang | Có `[Range]`, thứ tự ổn định, tổng và cầu nối tính trước khi cắt trang |
| Quyền | Cấp class `Reports` và cấp method `Reports.GrossMargin` ở cả app service lẫn action; hằng và định nghĩa đủ hai nơi; `DataQualityReportDto` chỉ có số đếm |
| Tenant | Mọi truy vấn qua `IRepository`, kể cả `DocKyDaChotAsync`; không có `IgnoreQueryFilters` trong phần đọc |
| Mã lỗi | `0018` và `0021` map `409`; `0002`, `0003` dùng lại luật khoảng của doanh thu |

graph: `codegraph_explore "CongKyChot DocKyDaChotAsync KhoangTongHop.XacDinh KhoangNgay CacNgay Money.TyLe ReportingSettingNames.DocStaleSeconds"` -> `DocKyDaChotAsync` (`CongKyChot.cs:62`) đọc không khoá qua repository; mức cô lập là `READ COMMITTED` (`CongKyChot.cs:17`); `TyLe` chỉ có một bên gọi là `TongHopLaiGop`

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đường tới lỗi | Đề nghị sửa |
|---|---|---|---|---|---|
| 1 | P2 | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:271-272` | **Doanh thu và giá vốn đọc bằng hai câu lệnh, không chung một ảnh dữ liệu.** Với `READ COMMITTED` mỗi câu lệnh có ảnh riêng (`GET` còn không mở transaction: Host đặt `TransactionBehavior.Auto`, `eCommerceHttpApiHostModule.cs:103`). Lượt tổng hợp commit xen giữa thì hai số thuộc hai phiên bản | Ô hôm nay có doanh thu 100.000, giá vốn 60.000, không phí. Câu 1 đọc ô cũ. Job commit thêm hoá đơn 50.000, giá vốn 30.000. Câu 2 đọc fact mới, giá vốn 90.000. API trả lãi gộp 10.000; đúng phải là 40.000 (trước) hoặc 60.000 (sau). Mọi cờ đều `false`; cầu nối lệch 50.000, trái BR-REP-002-003. Xác suất mỗi lần gọi thấp (chỉ khoảng giữa hai câu lệnh), tải lại là hết, không ghi sai DB. Nhưng job mặc định chạy 5 phút một lần, và người xem không có dấu hiệu nào để nghi số đó | Đọc ô, fact và kỳ chốt trong một UoW riêng, chỉ đọc, `RepeatableRead` (`Begin(requiresNew: true, isTransactional: true, isolationLevel: RepeatableRead)`). Lệnh cấm `REPEATABLE READ` ở `CongKyChot.cs:17` nhằm vào UoW có giữ khoá; `DocKyDaChotAsync` không khoá nên không vướng. Làm tương tự cho `GetDataQualityAsync`. Thêm ca integration: commit xen giữa hai câu đọc, cầu nối vẫn lệch 0 |
| 2 | P3 | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:281-287` | `Reports:0018` chưa có câu thông báo trong tệp ngôn ngữ (tìm mã trong `*.json` của `src`, `modules`, `apps` không có). Mã cũ `0011` cũng vậy, nên đây là nợ có sẵn | Gọi `BatBuocCoGiaVon=true` khi thiếu giá vốn: map đúng `409`, nhưng câu tiếng Việt chỉ nằm ở dữ liệu `lyDo` | Thêm câu cho `0018` và `0021`, gộp với nợ của các mã cũ |
| 3 | P3 | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:289-299` | Phân trang làm trong bộ nhớ. Mỗi lần đổi trang đều nạp lại mọi nhóm (ngày × nguồn × SKU × số lượng × đơn giá) của cả khoảng, tối đa 366 ngày | Shop nhiều SKU xem cả năm: mỗi lần sang trang lặp lại toàn bộ phép gộp. Chưa có số đo; ca đo độ trễ đọc TC-28 (p95 < 800 ms) còn để trống | Đo với dữ liệu một năm trước release. Chậm thì gộp hàng SKU ở DB hoặc nhớ đệm theo khoảng |
| 4 | P3 | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md:698-707`, `:727`, `:862` | Trạng thái trong tài liệu cũ hơn code: công thức lãi gộp, mã `0018` và quyền `Reports.GrossMargin` vẫn ghi "kế hoạch" | Người đọc §6.3, §6.4, §9 tưởng chưa làm, trong khi §6.1 ghi đã xong | `ba` đổi trạng thái ở các hàng đó khi đóng WP |

# Doc review — REP-002-arch Kiến trúc doanh thu theo mốc giao + lãi gộp

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/REP-002-arch.md` **v0.4** (745 dòng), tại `592c8f43`. Kèm phần đổi `git diff aa71b30c` của SRS `rep-002` v0.14 và `shp-002` v0.4.22 |
| Ngày · vòng | 26/12/2026 · vòng 1 |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | `REP-002-arch.md` dòng 1–745 (toàn văn). `rep-002` §4.2, §6.1–§6.3, §11, §14.1 và mọi dòng đổi; `shp-002` §7.4, §11 và mọi dòng đổi; `docs/inbox/REP-002-cho-nguoi-ky.md`; `D-683`…`D-694` nguyên văn, `D-578` phần (1)–(3) |
| Máy | `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` → 215 khối, 0 lỗi · `check-feature-doc.ps1 -WP14` trên hai SRS → ĐẠT (tệp `-arch` nằm ngoài mẫu 16 mục nên không chạy script này) |

Kết quả: **1 P1 · 4 P2 · 9 P3**. Phần lõi (mốc giao, bao đóng S, thứ tự khoá, năm cột phí, chia lát) khớp quyết định và code.
Lỗi nặng nhất: thiết kế dựa vào cổng `0014` để chặn chốt kỳ khi số còn lệch, nhưng cổng đó không bắt được lệch vừa phát hiện.
Nên sửa #1–#5 trước khi người ký, vì cả năm đổi chữ trong hai bản đem ký. Sửa gọn trong lát 2b và 2c2, không đổi kiến trúc.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Tìm chỗ trái với từng câu cấm (cấm xoá rồi không chèn, bỏ ô không bỏ đơn, chỉ chọn vận đơn ở `NapDon`, đường đọc không ném). So bảng lát §9.1 với câu thứ tự `:561` | #4, #8, #11 |
| D2 chéo tài liệu / code / D-xx | `D-683`, `D-686`, `D-688`, `D-689`, `D-691`, `D-692` so từng ý với §5–§7: khớp. §3.2 so `shp-002` §7.4; §6.4 so SRS §6.1. Code qua `codegraph` và đọc nguyên văn | #1, #2, #3, #5, #12 |
| D3 cơ chế thực thi | Mô phỏng tay: chốt kỳ ngay sau nửa đêm; lượt tự động chỉ một ngày có số đổi; S gồm hai ngày cách xa nhau; đối chiếu kỳ cũ của đơn không vận đơn; hai vận đơn đã giao ở hai ngày; huỷ đơn đã giao; rebuild chạy cùng job; gọi tay một ngày khi job dừng | #1, #2, #3, #4, #7 |
| D4 SQL chạy được | Tệp không có khối `sql`. Đã chạy trong `BEGIN … ROLLBACK` trên `ecommerce-postgres`, bảng tạm: CHECK năm cột phí, `CostMissing DEFAULT true` + CHECK, `EXCLUDE` ở §7.3, trình tự `SET LOCAL lock_timeout` + advisory lock | 0 phát hiện, chi tiết ở mục "Đồ thị và đo" |
| D5 test/probe/tệp có thật | Mở các dòng code và test mà §1, §3, §4, §6, §7, §8, §9.1 trích: đúng. Đếm lại 94 TC của SRS, 82 ca ⬜: mọi ca có lát hoặc chủ nhận | #10 |
| D6 nhãn tin cậy | §6.3 và §14 nói rõ phần nào chưa đo. "Chốt kỳ bị `0014`" viết như sự thật, trong khi `rep-003` `:732` ghi ngược lại | #1 |
| D7 14 quy tắc + đối chiếu Nhanh | Tên khoá, hạn chờ có số, tiền `decimal`, làm tròn tường minh, migration expand-only, đường lùi từng phần: đủ. Mục đối chiếu Nhanh nằm ở SRS | #7, #14 |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P1 | `REP-002-arch.md` §7.4 `:515`, §5.4 `:330` | **Cổng `0014` không chặn được lệch vừa phát hiện lúc chốt kỳ.** `ClosePeriodAsync` đối chiếu lại (`ReportAdminAppService.cs:245`), thêm dòng lệch bằng `_lech.InsertAsync` không `autoSave`, rồi đếm bằng truy vấn DB (`:249-252`). Cả module Reporting có 0 `SaveChangesAsync`, nên dòng mới chưa có trong DB và số đếm vẫn là 0 ⇒ kỳ vẫn `DaChot`. `rep-003` `:732` đã ghi lỗi này và hẹn sửa ở `WP-33`. Ca `TC19` hiện có chỉ thử dòng lệch **đã lưu sẵn**. Đường tới lỗi (a): hoá đơn 23:58 ngày 30/11, kế toán chốt tháng 11 lúc 00:01 trước lượt job kế ⇒ chốt được, sau đó đọc lại bỏ ô `DaChot` (§5.3) ⇒ doanh thu hoá đơn đó không vào kỳ nào. (b) Triển khai `WP-32`, chốt kỳ trước khi rebuild ⇒ fact theo ngày tạo, gồm đơn chưa giao, bị khoá vĩnh viễn bởi nhánh 1 của `D-683`. Tài liệu nói cả hai bị chặn | Đưa phần lưu trước khi đếm vào lát 2b, vì 2b đã sửa `ClosePeriodAsync`: sau `DoiChieuKhoangAsync`, gọi `SaveChangesAsync` trong cùng giao dịch rồi mới đếm. Thêm ca Integration: nguồn có hoá đơn chưa tổng hợp, chưa có dòng lệch nào trong DB, gọi chốt kỳ ⇒ `0014`, kỳ không `DaChot`; phải đỏ trên code hiện tại. Kéo việc từ `WP-33` sang ⇒ thêm một dòng `D-xx`. Nếu không kéo, sửa `:515` và `:330` thành "không có gì chặn" và nói rõ với người ký |
| 2 | P2 | `REP-002-arch.md` §7.4 `:515`, §5.4 `:330` | **Dòng lệch đã lưu thì rebuild không đóng được.** `DanhDauDaXuLy` không có bên gọi nào trong code chạy thật; `D-578` giao đường đóng cho `WP-33`. Sau khi triển khai, ai gọi `POST /reconciliation` trước lượt rebuild thì mọi ô `DonHang` cũ thành dòng lệch mở. Rebuild xong số đã khớp nhưng dòng vẫn mở ⇒ kỳ đó bị `0014` cho tới `WP-33`. Tài liệu hứa rebuild hoặc mở lại kỳ là xong | Chọn một: kéo cửa đóng của `D-578` (1) cho projection `BanHang` vào cùng chỗ sửa ở #1 (khuyến nghị, cùng lõi `DoiChieuMotNgayAsync`); hoặc ghi vào runbook §7.4 "không chạy đối chiếu trước khi rebuild xong" kèm cách xử lý nếu đã lỡ chạy |
| 3 | P2 | `REP-002-arch.md` §5.4 `:329` | **Chỉ định nghĩa lại `TuNgay`/`DenNgay`, không nói `SoNgay` và `Rong`.** Worker dùng `SoNgay` làm `WindowsTotal` rồi ghi từng ngày từ `TuNgay` tới `DenNgay` (`NhatKyAggregate.cs:35-38`, `ReportingAggregationWorker.cs:127-140`). Giữ `SoNgay` = 3 ngày đọc lại mà chỉ hôm nay có số đổi ⇒ `HoanTat` ném `0015` (`RepRunLog.cs:203-206`) trong cùng UoW ⇒ cả lượt rollback, lặp mỗi 5 phút. Đếm `SoNgay` theo số ô thật mà S gồm 30/11 và 05/12 ⇒ `GhiCuaSo` ném `0015`. Ngoài ra `e2e/tests/08-xuat-csv.spec.ts:31` đòi `soNgay = 1` theo khoảng gọi, kể cả khi gọi lại mà ô giống hệt | Giữ `TuNgay`, `DenNgay`, `SoNgay`, `Rong` theo khoảng của lượt để không đổi hợp đồng HTTP. Thêm vào kết quả nội bộ khoảng ô đã ghi, và cho `NhatKyAggregate` dùng nó với `WindowsTotal = ngày cuối − ngày đầu + 1`; 0 ô ghi ⇒ 0 dòng log. Thêm vào `2c2` hai ca chạy **qua worker**: chỉ một trong ba ngày đổi, và S có hai ngày cách nhau |
| 4 | P2 | `REP-002-arch.md` §5.4 `:303`, `:330`; §9.1 lát 2d2 `:548` | **Đơn không có vận đơn nằm trong kỳ đã chốt sẽ báo lệch giả.** `XepDon` dừng ở "không có vanDon" **trước** khi hỏi nhánh `GiuNguyen`, nên `TinhNgayNguonAsync` không tính đơn đó trong khi fact cũ của `WP-08` còn nguyên. Đây không phải ca hiếm: theo K1 chưa đơn thật nào có vận đơn (DB dev: 411 fact `DonHang` ở 12 ngày, 0 vận đơn). Lát 2d2 lại đòi "kỳ `DaChot` cũ đối chiếu ⇒ 0 lệch giả"; dữ liệu dựng có vận đơn giả (K5) sẽ che lỗi | Ở `:330` ghi rõ cho đường đối chiếu: đơn chưa huỷ có fact ở ngày `DaChot` ⇒ tính vào ngày đó, kể cả khi không có vận đơn. Ghi luôn cách xử lý đơn đã huỷ sau khi chốt (as-built: hiện thành lệch). Thêm ca 2d2: kỳ chốt có fact `WP-08`, đơn 0 vận đơn ⇒ 0 lệch |
| 5 | P2 | `rep-002` §11 `:886` | Cùng khẳng định sai như #1 trong SRS đem ký: "chưa chạy ⇒ đối chiếu báo lệch, chốt kỳ bị `Reports:0014`" | Sửa cùng lúc với #1, theo phương án được chọn |
| 6 | P3 | `REP-002-arch.md` §4.1 `:168-178`, §4.3 `:214` | Đường đối chiếu cần danh sách kỳ `DaChot` cho `XepNgayGhiNhan.Tinh`, nhưng `ICongKyChot` chỉ trả danh sách khi giành khoá ghi. `GiuDeChotAsync` không trả gì và `RunReconciliationAsync` không có khoá nào | Thêm method đọc không khoá (hoặc cho `GiuDeChotAsync` trả danh sách) và nói đường nào dùng cái nào |
| 7 | P3 | `REP-002-arch.md` §4.2 `:191`, `:197` | `ChoKhoaGhiGiay = 30` bằng đúng hạn lệnh mặc định 30 s của Npgsql; repo không đặt `CommandTimeout`. Chờ đủ 30 s thì client có thể huỷ lệnh trước ⇒ lỗi không mang `55P03` ⇒ `500` và dòng `Failed` thay cho `409` `Lock:0001`. Chưa đo bằng Npgsql | Đặt giá trị nhỏ hơn hẳn (vd 20), hoặc đặt hạn lệnh của câu khoá lớn hơn `lock_timeout`; ghi ràng buộc này cạnh option |
| 8 | P3 | `REP-002-arch.md` §9.1 `:544` ↔ `:561` | Lát 2b đòi resolve `IDeliveredShipmentReader`, kiểu này do 2a tạo. Câu thứ tự lại nói "2a và 2b độc lập" | Chuyển phần resolve đó sang 2a, hoặc ghi 2b sau 2a |
| 9 | P3 | `REP-002-arch.md` §9.1 lát 2g `:551`; §9.2 `:576` | 2g thêm `AsOfUtc`, `IsStale` vào DTO nhưng không có `pnpm gen:api` và `kiem-openapi-drift.ps1`; §9.2 nói kiểu do 2e sinh. Cổng cục bộ không bắt được lệch này, CI sẽ đỏ | Thêm hai lệnh vào 2g; `:576` ghi "do 2e và 2g sinh" |
| 10 | P3 | `REP-002-arch.md` §9.1 lát 2d2 `:548` | "Sửa test as-built theo `CreationTime`" không nhắc `tools/probe-bao-cao-wp08.ps1`. Probe này so doanh thu với tổng đơn theo `CreationTime` và đòi đơn 225.000 không vận đơn nằm trong báo cáo ⇒ báo sai ngay sau 2d2 | Thêm probe vào việc của 2d2 |
| 11 | P3 | `REP-002-arch.md` §5.4 `:305`; `rep-002` TC-89 `:1075` | TC-89 đòi đúng "1 log `Information`". Từ 2d2, đơn mầm `GiuNguyen` ghi thêm một log theo ô, mà 2d2 phải chạy lại TC-89 ⇒ đỏ hoặc phải đoán | TC-89 ghi "1 log bỏ ô"; log `GiuNguyen` không tính |
| 12 | P3 | `shp-002` §7.4 (hàng "Một đơn nhiều vận đơn đã giao") | Thiếu câu chỉ có ở arch `:151`: phải chọn trên kết quả `GetByOrderIdsAsync`, không chọn trên một trang `GetPageAsync`. `REP-003` chỉ đọc §7.4 có thể xếp một đơn vào hai ngày. Arch `:154` lại nói hai bảng khớp nhau | Chép câu đó vào `shp-002` §7.4 |
| 13 | P3 | `shp-002` §5.2 `:402`, hàng `D-552` của mục đối chiếu | Còn ghi `D-552` A1 là ⬜ kế hoạch, trong khi code đã có (`ShipmentWebhookPayloadMasker.cs:112`) và `SHP-002-arch` vòng 9 đã đổi ✅. Cùng loại với #56 cũ | Đổi sang ✅ |
| 14 | P3 | `REP-002-arch.md` §5.2 `:256` | Đếm đơn không có vận đơn "trong khoảng đọc lại" nhưng không nói theo mốc nào; `Order` không có cột ngày giao | Ghi rõ mốc, vd thời điểm chuyển `Delivered` trong `OrderStatusHistory` |

## Phát hiện của hai SRS — đã đóng chưa

<!-- Cột 2 KHÔNG phải "Mức". -->

| Phát hiện cũ | Trạng thái | Bằng chứng ở bản mới |
|---|---|---|
| `REP-002` vòng 9 #1 (bỏ ngày hay bỏ đơn) | **đã đóng** | §1 E8, §4.2, §12 hai hàng, TC-83 (b) chạy qua lượt tự động |
| #2 (mốc nhảy qua ngày chưa chạy) | **đã đóng** | §4.2, §5.2.3, TC-94 (b)(c). Luật "liền mốc" khớp arch §5.3 |
| #3, #4, #5 | **đã đóng** | §12 có ngoại lệ, TC-83 (d); TC-44 ③; §6.2 lấy hai dòng `BanLe`, `DonHang` |
| #6, #7 (bản hỏi người ký) | **đã đóng** | Có danh sách mục phải hoãn cùng lúc, TC-22 giữ phần DTO; câu 2 ghi "production và release" |
| #8 | **đã đóng** | BR-017 "năm cột phí", §14.4 |
| `SHP-002` vòng 8 #51 | **đã đóng**, còn thiếu một câu | §7.4 có hai hàng mới; phần thiếu là #12 ở trên |
| #52, #53, #54, #55 | **đã đóng** | §5.2 kẹp `nowUtc`; TC-58 (h)(i); TC-59 thêm ca; §11 |
| #56 | **đã đóng** cho `D-550`, `D-551` | Nhãn `D-552` còn sót: #13 ở trên |
| #57, #58 | **đã đóng** | §7.1 Sales ⬜ `SAL-003`; hàng `D-567`/`D-610` ở mục đối chiếu |

Chỗ viết mới ở hai SRS không gây lỗi mới. #5 là câu có từ trước v0.14, vòng 9 đã bỏ sót.

## Đồ thị và đo

- `graph: codegraph_explore "TongHopBaoCaoService ChayAsync ChayKhoangAsync TinhNgayNguonAsync KhoangTongHop RptWatermark GhiNhan ReportAdminAppService ClosePeriodAsync ReopenPeriodAsync"` → khớp mọi mô tả as-built ở §1.1, §4.3, §5.3.
- `graph: codegraph_explore "NhatKyAggregate QuyetDinh RepRunLog GhiCuaSo HoanTat …"` → `WindowsTotal = SoNgay`, vòng ghi từng ngày, hai chỗ ném `0015` (#3).
- `graph: codegraph_explore "ClosePeriodAsync DoiChieuKhoangAsync KiemConLechChuaXuLy InsertAsync autoSave …"` → thứ tự đối chiếu, đếm, băm (#1). `Grep` `SaveChangesAsync|autoSave: true` trong `modules/Reporting` → 0 kết quả.
- `graph: codegraph_explore "RepConsistencyCheck Resolve … SoDoiChieu KiemNgay"` + `Grep` `DanhDauDaXuLy` → chỉ test gọi trên `RepConsistencyCheck` (#2).
- `graph: codegraph_explore "LoyaltyJobGate LietKeTenantAsync … CodReconcileWorker"` → khuôn ở §5.7 đúng. `gitnexus impact TinhNgayNguonAsync` → không tìm thấy (chỉ mục cũ).
- PostgreSQL, bảng tạm: cả năm cột phí `NULL` hoặc đủ năm ⇒ nhận; bốn trên năm ⇒ CHECK từ chối. Dòng cũ nhận `CostMissing = true` rồi thêm CHECK được. `EXCLUDE` §7.3: kỳ liền kề và khác `CostingMethod` ⇒ nhận; chồng nhau với tenant trống ⇒ từ chối. Mức cô lập mặc định là `read committed`.

## Không kiểm được

- #1 suy từ code và cách EF Core truy vấn (không tự lưu trước khi đọc); chưa chạy test tái hiện trên Host. Ca test đề nghị ở #1 sẽ xác nhận.
- Hai phiên tranh khoá advisory: chỉ chạy lại được một phiên, số đo hai phiên là của ARCH.
- Resolve cổng trong Host, thời gian job, kế hoạch truy vấn: chưa có code, tài liệu đã ghi "chưa đo".
- Không chạy bộ test nào ở vòng này.

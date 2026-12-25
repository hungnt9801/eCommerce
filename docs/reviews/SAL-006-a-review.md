# Review code `SAL-006` lát a/3 (Domain, EF, migration, shared) — 26/12/2026

- Nhánh: `feat/gd3-wp30-rma` · gốc `origin/tich-hop/gd3-3` · head `bd16d6c7`
- Phạm vi: `modules/Sales/eCommerce.Sales.Domain`, `modules/Sales/eCommerce.Sales.EntityFrameworkCore`, `shared`, `eCommerceDbContext.cs`, migration `20261223233950_Added_Sales_ReturnRefunds`. 17 tệp, khoảng 2.210 dòng thêm và 130 dòng bớt (gồm 245 dòng migration, không tính `Designer`/snapshot).
- SRS: [sal-006](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) §1, §3, §5.1, §8, §9, §11, §15.3 · [SAL-006-arch](../features/sales/SAL-006-arch.md) §5.5, §5.6 · [testplan](../tests/SAL-006-testplan.md) · `D-656`, `D-658`, `D-676`
- Cách làm: đọc code và test. **Không** chạy build, test hay migration ở lượt này; số đo trong testplan là của `qa`.
- Ngoài lát này chỉ đọc `OrderReturnAppService.cs` và vài test để xác nhận phát hiện, chưa review chúng.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Hợp đồng & đúng đắn | Bảng cạnh `ReturnRefundStateMachine` khớp SRS §3.3; `Huy` chỉ dùng hai cạnh về `Open` và so chặt trạng thái đơn (`D-135`); `NotReturned` không hoàn, không đóng được (`D-656`). Lệch: #1 |
| B. Tiền | Công thức `TinhDong` luỹ kế đúng BR-005; `PhanBo` chia trên mọi dòng, sắp theo `Id`, tổng 0 không gọi allocator. Trần phiếu so bằng `Money` sau làm tròn; số so trần cũng là số ghi. Kết quả qua cổng chỉ cộng được một lần (`OrderRefund.GhiKetQuaCong` ném khi đã có kết luận). Sổ khách `V`/`vTruoc` = `RefundAmount − TaxRefundedAmount`, không gồm thuế |
| B. Nhận hàng | Số nhận luỹ kế, `rev = last + 1`, kiểm hết các dòng rồi mới ghi; đợt gửi lại trả danh sách rỗng nên 0 chứng từ; hai nhánh dùng hai số chứng từ khác nhau |
| B. Đồng thời | Khoá giành trước khi đọc, nhả sau commit hoặc sau khi UoW dispose. Màn MVC và Host **không** loại trừ nhau (Web dùng khoá trong tiến trình) nên đã xét riêng khi không có khoá: `ConcurrencyStamp` của phiếu và đơn, unique `AttemptNo`, `Open`, `VersionAfter` vẫn chặn hoàn hai lần, nhận hai lần, tạo hai phiếu |
| B. Migration | EF sinh, chỉ thêm; backfill chạy trước hai CHECK và khớp SRS §11; bốn unique mới đều có `Npgsql:NullsDistinct = false`; có `DbSet`. Lưu ý triển khai: #2 |
| C. Multi-tenant | `OrderRefund` là `IMultiTenant`; đọc qua repository, không bỏ tenant filter (`CapSoPhieuAsync` chỉ tắt `ISoftDelete`); phiếu tenant khác ra `404`; khoá phân tán và khoá chống trùng có tenant |
| D. Test | 23/23 BR có ca; negative control `4x-NC-1`…`10`, `13`, `14` và `NC-W30-4b`…`4e` đột biến đúng code của lát này, có dòng đỏ rồi xanh. Thiếu ca của #1 |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:480` (`KiemTienConMo`), `:494` (`KiemHangTruocKhiHoan`); gọi từ `OrderReturnService.cs:712-715`, `:788-791` | **Hoàn tiền được cho phiếu chưa duyệt khi `Returns.RequireGoodsReceipt = false`.** Không guard nào đòi phiếu đã `Approved`: `ConMo` nhận cả `Requested`, còn guard hàng chỉ xét `NotReturned` và "chưa về đủ" khi cờ bật. Hôm nay chỉ cờ mặc định `true` che lỗi này | **Kịch bản:** cờ `false`; CSKH tạo phiếu 200.000 đ (`Requested`, `Awaiting`, `Pending`); người có `Return.RefundManual` gọi hoàn tay lần 1, 200.000 đ, có chứng từ ⇒ ghi `OrdRefunds` `Succeeded`, phiếu vẫn `Requested`. Người duyệt muốn từ chối hoặc huỷ thì bị `Return:0012` (`OrderReturn.cs:323`), chỉ còn cách duyệt khoản đã chi. Hoàn qua cổng đi cùng đường khi cổng bật. **Test:** `Khong_doi_nhan_hang__hoan_som_duoc` chỉ dựng phiếu đã duyệt (`OrderReturnHoanTayTests.cs`, hàm dựng `Bo` gọi `P.Duyet`), không có ca `Requested`. **Mức:** chưa phải P1 vì `D-658` (5) đang cấm mọi shop tắt cờ, nhưng cấm bằng văn bản, code không chặn. SRS §3.3 #2 cũng không ghi điều kiện này | Trong `KiemHangTruocKhiHoan`, ném `Sales:0010` khi `Status == Requested`, bất kể cờ. Không đặt vào `KiemTienConMo` vì "chốt tiền hoàn" dùng chung hàm đó và luật §3.3 #11 đã ký không đòi duyệt. Thêm ca `Requested` + cờ `false` cho cả hoàn tay và qua cổng; bổ sung guard vào SRS §3.3 #2 và arch §5.5 cùng PR |
| 2 | P3 | `src/eCommerce.EntityFrameworkCore/Migrations/20261223233950_Added_Sales_ReturnRefunds.cs` (hai `AddCheckConstraint`) | Code cũ chạy trên schema mới sẽ không tạo và không đóng được phiếu trả | **Kịch bản:** đã chạy migration mà bản ứng dụng cũ còn chạy, hoặc phải lùi riêng ứng dụng. Bản cũ chèn dòng trả không có `OrderLineQuantitySnapshot` ⇒ mặc định `0` ⇒ vi phạm `CK_OrdReturnLines_Snapshot_HopLe`. Đóng phiếu đang mở lúc backfill (`RefundStatus = 1`) ⇒ vi phạm `CK_OrdReturns_Dong_TienDaXong`. Không sai dữ liệu, chỉ hỏng chức năng. `Down()` thì mất `OrdRefunds` | Không sửa migration. Ghi vào hướng dẫn triển khai (`ops`, `dong-wp`): dừng bản cũ trước khi chạy migration; lùi riêng ứng dụng thì chức năng trả hàng ngừng |
| 3 | P3 | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:146`, `:1122` | Số phiếu cấp bằng phép đếm và chỉ thử lại một lần, nên ba người tạo cùng lúc có thể có một người bị lỗi | **Kịch bản:** ba đơn khác nhau tạo phiếu cùng lúc, cả ba tính ra số `n+1`. Một thắng, hai người còn lại cùng thử `n+2`, một người trùng lần hai ⇒ nhận `Sales:0010` "Mã phiếu trả đã tồn tại" dù yêu cầu hợp lệ. Gửi lại thì được. Lần lỗi này không phải `BusinessException` nên cũng không vào `sales_return_requested_total{rejected}` | Tăng số lần thử (ví dụ 5), hoặc khoá cấp số theo tenant và ngày |
| 4 | P3 | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:243`, `:283`, `:299` | Setting số quá lớn làm chết API, trái chú thích ở `:286` "không làm chết API" | **Kịch bản:** đặt `Orders.ReturnWindowDays = 99999999999` để coi như không giới hạn. `DocSo` nhận là hợp lệ, `(int)Math.Floor(...)` ném `OverflowException` ⇒ mọi lần tạo phiếu ra `500`. `Returns.MaxRefundAttempts` như vậy thì hỏng cả danh sách phiếu, vì `ToDtoAsync` đọc nó qua `LayChinhSachHoanQuaCongAsync` | Kẹp về một trần hợp lý kèm log `Warning`, như nhánh giá trị sai định dạng |

`graph: codegraph_explore "OrderReturnService GhiNhanHoanTienAsync KiemTienConMo BatDauHoanQuaCongAsync ChotTienHoanAsync"` → `GhiNhanHoanTienAsync`, `BatDauHoanQuaCongAsync`, `ChotTienHoanAsync` đều chỉ qua `KiemTienConMo` (`OrderReturnService.cs:960` → `OrderReturn.cs:480`); trên đường này không có phép kiểm `Approved`. Đã đối chiếu `OrderReturnAppService.cs:234-251`: tầng ứng dụng cũng không kiểm.

Không nêu lại nợ đã ghi ở SRS §15.3 và `handover-n306` §5 (mã lý do ngoài danh mục, DTO thiếu `requireGoodsReceipt`, diff vượt trần PR). Mã hoàn trùng giữa hai lần của cùng giao dịch (`IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId`) đã là điều kiện (i) trước khi bật cổng ở arch §5.6.

## Kết luận

0 P1 · 1 P2 · 3 P3. Phải sửa #1: P2 chạm tiền và quyền duyệt. Nếu chưa sửa ngay thì phải gắn vào điều kiện của `AQ8` để không ai tắt cờ trước khi có guard. #2 đến #4 không chặn merge.

VERDICT: CHANGES

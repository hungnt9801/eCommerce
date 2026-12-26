# Review code `SAL-006` — tổng hợp vòng 2 — 26/12/2026

- Nhánh: `feat/gd3-wp30-rma` · gốc `origin/tich-hop/gd3-3` · head `79dd7ff2`
- Phạm vi vòng 2: `git diff bd16d6c7..HEAD -- modules src apps/admin-web packages/ui test` (29 tệp, 639 dòng thêm, 102 dòng bớt, 0 migration). Phần code sửa ở `f460564e`, test ở `f460564e` và `453169d4`. Bản sửa `Select` (`a6b91655`) nằm trước `bd16d6c7`, đã review ở lát c.
- Vòng 1: [lát a](SAL-006-a-review.md) (Domain, EF, migration) · [lát b](SAL-006-b-review.md) (Application, module khác) · [lát c](SAL-006-c-review.md) (API, Web Admin, MVC, `Select`, E2E)
- SRS: [sal-006](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) §3.1, §3.3, §10, §12, §14, §15.3 · [SAL-006-arch](../features/sales/SAL-006-arch.md) §3.2, §5.1, §5.2, §5.5 · `D-681`, `D-682` · [testplan](../tests/SAL-006-testplan.md)
- Cách làm: đọc diff, code quanh diff, test và log negative control. **Không** chạy build, test hay trình duyệt ở lượt này; số đo dưới đây là của `qa` trong testplan.

## Ba P2 của vòng 1 đã hết

| P2 | Kiểm lại |
|---|---|
| Lát a #1: hoàn tiền phiếu chưa duyệt | `KiemHangTruocKhiHoan` ném `Sales:0010` khi `Requested`, trước mọi phép kiểm hàng, bất kể cờ. Dịch vụ gọi ở cả hoàn tay (`OrderReturnService.cs:749`) lẫn qua cổng (`:825`), entity gọi lại khi ghi (`OrderReturn.cs:566`, `:581`), nên không còn đường hoàn nào bỏ qua. Ở đường cổng, phép kiểm chạy trước khi chuẩn bị dòng hoàn và trước khi gửi lệnh |
| Lát b #1: không kiểm kho khi tạo và duyệt | `KiemKhoNhanAsync` dùng chung phép kiểm với bước nhập kho. Delegate là tham số bắt buộc, `null` thì ném; hai nơi gọi duy nhất trong `modules` và `src` đều truyền phép kiểm thật. Phần (b), kho bị ngừng sau khi đã duyệt, là nợ trước release có chủ: SRS §15.3 #14, `D-682` (5) |
| Lát c #1: lỗi nghiệp vụ hiện câu chung tiếng Anh | Web Admin chỉ hiện câu của server cho lỗi trường (`invalid`); mã `eCommerce:*` luôn ra câu của màn kèm mã. `Inventory:0002` có câu riêng cho tạo, duyệt, nhận. Màn MVC đọc `Data["lyDo"]`, không còn hiện `ex.Message` |

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. Gửi lại yêu cầu cũ | Tạo phiếu: nhánh trả phiếu cũ đứng trước phép kiểm kho (`OrderReturnService.cs:167-180`, `:206`), nên gửi lại khi kho vừa ngừng vẫn ra phiếu cũ. Kho hỏng thì 0 ghi, khoá chống trùng chưa bị dùng, đổi kho rồi gửi lại cùng khoá vẫn tạo được. Hoàn tay: nhánh gửi lại đứng trước guard mới, dòng đã ghi vẫn trả kết quả cũ |
| A. Thứ tự kiểm | Tạo: khoá, phiếu cũ, trạng thái đơn, cửa sổ, trục trả, kho, rồi mới giữ chỗ dòng đơn. Duyệt: khoá, trạng thái phiếu, kho, rồi mới đổi phiếu và đơn; phiếu không còn `Requested` ra `Sales:0010` dù kho cũng hỏng. Từ chối và huỷ không kiểm kho. Khớp arch §5.1, §5.2 |
| A. Chốt tiền hoàn | Vẫn chạy được trên phiếu `Requested` (không chi tiền), đúng `D-681` (2) |
| B. Tiền, tồn | Trần hoàn, làm tròn, sổ kho và số chứng từ không đổi. Bước nhập kho vẫn kiểm kho sau nhánh chứng từ đã có |
| B. Kẹp setting | Giá trị âm hoặc sai định dạng vẫn về mặc định. Cửa sổ đổi trả kẹp 36.500 ngày, số lần hoàn kẹp `int.MaxValue`, có log `Warning`. Hai chỗ ép kiểu setting của dịch vụ đều đi qua hàm kẹp |
| C. Ranh giới, quyền | Sales Domain không tham chiếu `Inventory`; cổng kho vẫn `[RemoteService(IsEnabled = false)]`, không thêm route hay quyền. Kho đọc qua repository nên kho của shop khác bị coi là không có |
| C. Hai màn lỗi | Form tạo giữ nguyên dữ liệu khi kho hỏng; màn chi tiết đóng form và tải lại. Khoá câu lỗi `state` đã bỏ khỏi form tạo, không còn nơi dùng. Màn MVC ẩn form hoàn khi phiếu `Requested`, form chốt tiền không đổi; rollback vẫn chạy trước khi ghi thông báo |
| D. Test không bị làm yếu | `TC39` chỉ loại đúng `KiemKhoNhanAsync` theo tên và khoá chữ ký của nó. Các ca hoàn tiền dựng trên phiếu chưa duyệt nay duyệt trước, `Version` mong đợi tăng đúng 1. Ca `Return:0012` cho phiếu `Requested` được giữ bằng cách đặt thẳng số tiền, thêm một ca huỷ phiếu đã duyệt đã hoàn. Host test truyền phép kiểm kho thật. Không có ca nào bị bỏ hay skip |
| D. Ca mới và negative control | `TC58`, `TC59` (i)–(iv), `TC60` phủ đủ hai quyết định, gồm PostgreSQL thật và E2E trên thân lỗi Host trả. `NC-58`, `NC-59a`, `NC-59b`, `NC-kep`, `NC-60v`: tôi đọc log đỏ, 0 dòng `error CS`, trượt đúng ca. `NC-60-fe` chỉ đối chiếu dòng bằng chứng trong testplan |
| D. Số đo của `qa` | build 0 error, 7 warning; unit 6186/6186; Vitest 579/579; E2E 53/53; integration lọc `Sales` và `WebDungDuocAppService` 178/178. **Chưa chạy cả bộ integration** sau bản sửa |

## Phát hiện (gộp ba lát và vòng 2)

| # | Mức | Vị trí | Phát hiện | Trạng thái | Việc còn lại |
|---|---|---|---|---|---|
| a1 | P2 | `modules/Sales/eCommerce.Sales.Domain/OrderReturn.cs:497` | Hoàn tiền được cho phiếu chưa duyệt khi tắt `RequireGoodsReceipt` | **Đã sửa** `f460564e` (`D-681`) | Vẫn không cho shop tắt cờ trước khi xong `AQ8` |
| b1 | P2 | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:206`, `:428` | Tạo và duyệt phiếu không kiểm kho nhận | **Đã sửa** phần (a) `f460564e` (`D-682`) | Phần (b): nợ trước release, SRS §15.3 #14 |
| c1 | P2 | `apps/admin-web/lib/order-return-actions.ts:317`; `apps/admin-web/lib/order-return-create.ts:268`; `src/eCommerce.Web/Controllers/TraHangController.cs:370` | Lỗi nghiệp vụ hiện thành câu chung tiếng Anh | **Đã sửa** `f460564e`, E2E ở `453169d4` | Không |
| a2 | P3 | `src/eCommerce.EntityFrameworkCore/Migrations/20261223233950_Added_Sales_ReturnRefunds.cs` | Bản ứng dụng cũ chạy trên schema mới thì không tạo, không đóng được phiếu trả (vi phạm CHECK) | **Còn nợ** | Ghi vào hướng dẫn triển khai: dừng bản cũ trước khi chạy migration; lùi riêng ứng dụng thì chức năng trả hàng ngừng |
| a3 | P3 | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:153` | Trùng số phiếu chỉ thử lại một lần; ba người tạo cùng lúc thì có thể một người nhận lỗi dù yêu cầu hợp lệ | **Còn nợ** | Tăng số lần thử, hoặc khoá cấp số theo shop và ngày |
| a4 | P3 | `modules/Sales/eCommerce.Sales.Domain/OrderReturnService.cs:315` | Setting số quá lớn làm API ra `500` | **Đã sửa** `f460564e` | Không |
| b2 | P3 | `modules/Sales/eCommerce.Sales.Application/ReturnOverdueJob.cs:131-141` | Job quá hạn bị ngắt giữa chừng thì bỏ cả ngày mà không có log | **Còn nợ** | Đọc kết quả guard, log `Warning` như job đối soát |
| b3 | P3 | `modules/Sales/eCommerce.Sales.Application/OrderReturnAppService.cs:59-67` | Xem phiếu theo đơn vẫn tải mọi dòng trả và mọi lần hoàn của shop | **Còn nợ** | Lọc theo mã phiếu như `GetPagedAsync` |
| b4 | P3 | `modules/Sales/eCommerce.Sales.Application/SalesWorkersOptions.cs:8-12` | Cờ `Sales:Workers:Enabled` mặc định tắt, `docs/ops` chưa nhắc ⇒ triển khai xong hai worker không chạy | **Còn nợ** | Thêm mục bật cờ vào tài liệu triển khai trước release |
| c2 | P3 | `docs/tests/SAL-006-testplan.md` §8; `apps/admin-web/e2e/tests/12-phieu-tra.spec.ts` | Bằng chứng E2E và axe cũ hơn bản sửa `Select` | **Đã sửa** `453169d4`: chạy lại cả bộ 53/53, axe 28/28, chọn bằng chuột | Không |
| c3 | P3 | `apps/admin-web/components/order-return/ReturnActionForms.tsx:192`, `:223` | Ô tiền hoàn chỉ nhận số nguyên; phiếu khác `VND` có số lẻ thì hiện lệch, không gõ lại được | **Còn nợ** | Dùng ô có 2 số lẻ cho tiền tệ khác `VND`, hoặc ghi giới hạn vào SRS §10 |
| c4 | P3 | `apps/admin-web/e2e/support/tai-khoan-thu.ts:93-101` | E2E để lại dòng `AbpPermissionGrants` của tài khoản thử đã xoá | **Còn nợ** | Xoá theo `ProviderKey` trước khi xoá người dùng |
| c5 | P3 | `packages/ui/src/primitives/Select/Select.tsx:15-21` | Chú thích ghi sai lớp `z-index` | **Đã sửa** `f460564e` | Không |
| v2-1 | P3 | `apps/admin-web/messages/vi.json` (`warehouseApprove`), `apps/admin-web/messages/en.json`; SRS §10, §15.3 #14 | **Mới.** Câu lỗi khi duyệt khuyên huỷ rồi tạo phiếu mới, nhưng không nhắc hạn đổi trả. Kịch bản: khách yêu cầu trả ngày thứ 6, kho ngừng, quản lý bấm duyệt ngày thứ 8. Làm theo câu này: huỷ xong, tạo lại bị `Return:0005`, khách mất quyền trả. Nếu giữ phiếu `Requested` thì vẫn duyệt được khi kho mở lại. SRS §15.3 #14 mới nêu ca này cho phiếu đã duyệt | **Còn nợ** | Thêm vào câu: đơn còn trong hạn đổi trả mới tạo lại được, quá hạn thì báo quản lý kho, đừng huỷ. Ghi ca `Requested` vào §15.3 #14. Làm cùng nợ mở lại kho |

`graph: codegraph_explore "OrderReturnService DuyetAsync TaoTrongUowAsync KiemHangTruocKhiHoan KiemKhoNhanAsync GhiNhanHoanTienAsync BatDauHoanQuaCongAsync"` → `KiemKhoNhanAsync` được gọi từ `OrderReturnAppService.TaoPhieuAsync`, `DuyetAsync` và `CustomerReturnGateway.NhapAsync`; `DuyetAsync` của dịch vụ miền chỉ có một nơi gọi ngoài test.

`graph: codegraph_explore "OrderReturn KiemHangTruocKhiHoan GhiNhanHoanTien BatDauHoanQuaCong ChotTienHoan ChinhSach.DocSo Warehouse.YeuCauDangHoatDong"` → `GhiNhanHoanTien` và `BatDauHoanQuaCong` của entity đều gọi `KiemHangTruocKhiHoan`; `ChotTienHoan` chỉ gọi `KiemTienConMo`. Đối chiếu bằng `git grep`: không có đường hoàn nào khác trong `modules` và `src`.

Không nêu lại nợ đã ghi ở SRS §15.3 (#11 đến #14) và `handover-n306` §5, gồm diff cả hàng vượt trần PR 600 dòng.

## Kết luận

0 P1. Ba P2 đã sửa, 0 P2 còn mở. 11 P3: 3 đã sửa, 8 còn nợ, không cái nào chặn merge.

Cần làm trước khi đóng WP: ghi 8 P3 còn nợ vào handover (chưa có ở SRS §15.3), và chạy cả bộ integration hoặc lấy kết quả CI trên HEAD. Cần xong trước release: mở lại kho đã ngừng (`D-682` (5)), a2 và b4.

VERDICT: PASS

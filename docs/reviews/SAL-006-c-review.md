# Review code `SAL-006` lát c/3 (API v1, Web Admin, màn MVC, `Select`, E2E) — 26/12/2026

- Nhánh: `feat/gd3-wp30-rma` · gốc `origin/tich-hop/gd3-3` · head `bd16d6c7`
- Phạm vi: `src/**` trừ migration, `apps/admin-web/**` trừ ảnh, `packages/ui/src/primitives/Select/**`, `tools/kiem-e2e.ps1` (45 tệp, 4.387 dòng thêm, 118 dòng bớt, chưa tính `messages` và tệp sinh). `packages/api-client/**` chỉ đối chiếu; `messages/vi.json` đọc khối `orderReturns`.
- SRS: [sal-006](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) §6.2, §9, §10 · [SAL-006-arch](../features/sales/SAL-006-arch.md) §3.5, §7 · `D-676`…`D-680` · [testplan](../tests/SAL-006-testplan.md) §8 · [lát a](SAL-006-a-review.md) · [lát b](SAL-006-b-review.md)
- Cách làm: đọc code và test. **Không** chạy build, test hay trình duyệt ở lượt này; số đo trong testplan là của `qa`.

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| A. API v1 | Đủ 12 route, uỷ quyền 1:1, quyền từng route khớp SRS §6.2 và §9; app service tắt remote nên không có route thứ hai. 14 mã lỗi được map HTTP đúng bảng §6.2. Tạo phiếu và hoàn qua cổng giữ UoW ngoài không transaction |
| A. FE chỉ gọi route có thật | Mọi đường gọi phiếu trả (danh sách, chi tiết, lịch sử, tạo, 8 thao tác) có trong `schema.d.ts`; kiểu payload lấy từ schema |
| A. Quy tắc hiển thị §10 | 3 nhãn riêng, nhãn hoàn một phần so số đề nghị (`D-677`), nút chốt tiền (`D-676`), 5 lý do và `KHAC` bắt buộc mô tả (`D-678`), hai ca kho (`D-679`), cảnh báo chưa thu tiền (`D-680`) đều đúng. Lệch ở #1 |
| B. Chống bấm lặp và gửi lại | Cờ `useRef` chặn trước khi React vẽ lại, nút khoá khi đang gửi. `attemptNo` và `receiptRevision` tính từ phiếu đang hiện, không tự tăng; `409`, `502`, mất mạng đều đóng form và tải lại. Form tạo giữ khoá qua mọi lần gửi lại; sửa nội dung sau khi mất phản hồi ra `Messaging:0001` và được giải thích đúng. Dữ liệu cũ còn trên màn sau khi thành công cũng không ghi đôi vì server coi là gửi lại |
| B. Số tiền | Ô tiền trả về giá trị hợp lệ gần nhất khi gõ sai, nên số hiện và số gửi khớp nhau với `VND`; trần kiểm lại ở server. Lưu ý #3 |
| C. Quyền | `[Authorize]` cấp class và từng action; 3 quyền mới khai ở hằng và provider; menu đòi cả hai quyền; màn hình ẩn nút, server vẫn chặn. Ma trận `401/403/403/200` cho 12 route là test HTTP thật. Token không ra trình duyệt (BFF) |
| C. Màn MVC | Mọi form ghi có token chống giả mạo; lỗi bị bắt thì rollback tường minh trước khi chuyển trang; `receiptRevision`, `attemptNo` gửi kèm; form trả hàng cũ ẩn với đơn đã giao |
| D. 3 trạng thái màn | Danh sách, chi tiết, khối ở chi tiết đơn đều tách trống, lỗi, thiếu quyền, đang tải; lỗi đọc lịch sử khác "chưa có lịch sử" |
| D. `Select` | Bọc viewport đúng một lần, nút cuộn ở ngoài. Không nơi gọi nào tự thêm viewport hay đổi `position`. `z-index` bằng lớp Dialog và Drawer, đứng sau trong DOM nên nằm trên, vẫn dưới Toast. Hai chỗ nghe `mousedown` toàn trang (`PaymentPanel.tsx:101`, `ProductSearchPanel.tsx:120`) chỉ đóng danh sách gợi ý của mình nên portal không làm hỏng |
| D. E2E `12-phieu-tra` | Khẳng định thật: đếm lời gọi khi bấm dồn 3 lần, đọc lại phiếu qua API, tồn kho và số phiếu trong DB, so khoá giữa hai lần gửi. `kiem-e2e.ps1` thêm ca sổ kho và hoàn tay đọc từ DB, có dọn trước và sau |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `apps/admin-web/lib/order-return-actions.ts:282-325`; `apps/admin-web/lib/order-return-create.ts:246-276`; cùng loại ở `src/eCommerce.Web/Controllers/TraHangController.cs:370-375` | **Lỗi nghiệp vụ chưa có câu riêng hiện thành "lỗi hệ thống" bằng tiếng Anh, còn lý do thật của server không tới người dùng.** SRS §10 cấm hiện "lỗi hệ thống" cho lỗi nghiệp vụ. Server để lý do ở `Data["lyDo"]`, không đặt `Message`, và repo không có bản dịch cho mã `eCommerce:*`, nên `error.message` là câu chung của ABP. FE lại in nguyên câu đó khi khoá là `rejected` (cả hai màn) hoặc `state` (form tạo) | **Kịch bản A:** kho của phiếu đã ngừng dùng (P2 #1 lát b), nhân viên bấm "Ghi nhận đợt nhận" ⇒ `Inventory:0002`, không có trong `BY_CODE` ⇒ form đóng, mất số đã nhập, màn hiện "Hệ thống không cho phép thao tác này." rồi "An internal error occurred during your request!". Không có chữ nào nhắc tới kho. `Order:0002`, `Order:0004`, `Money:0001` cũng rơi vào nhánh này. **Kịch bản B:** đơn bị huỷ ở nơi khác khi form tạo đang mở ⇒ `Sales:0010` hiện cùng câu tiếng Anh. **Màn MVC:** `ex.Message` của `BusinessException` không có thông điệp là chuỗi mặc định của .NET ("Exception of type … was thrown"), không khớp câu mà dòng 371 so sánh, nên in ra nguyên chuỗi đó; `DonHangController` cùng diff thì đọc `lyDo` đúng. Test FE chỉ dùng thông điệp giả `"m"`. **Độ chắc:** suy từ code và cách ABP dựng lỗi (chú thích ở `DoiSoatThanhToanController.cs:109` ghi cùng câu mặc định), chưa gọi host thật | (a) Thêm câu riêng cho `Inventory:0002` (nêu kho đã ngừng dùng) và `Order:0002` (đơn vừa đổi). (b) Với `rejected` và `state`, không hiện `message` nữa, chỉ giữ câu của màn và mã lỗi. (c) `GhiLoiAsync` đọc `Data["lyDo"]` trước, như `DonHangController`. (d) Thêm ca test với thân lỗi thật của host |
| 2 | P3 | `docs/tests/SAL-006-testplan.md` §8.1, §8.2; `apps/admin-web/e2e/tests/12-phieu-tra.spec.ts:147-148` | Bằng chứng cũ hơn code: testplan còn ghi lỗi `Select` "chưa sửa", 1 ca đỏ và "chưa chạy lại cả bộ E2E `01`…`11`", trong khi `a6b91655` đã sửa `Select` cho toàn app. Chú thích của spec cũng còn nói danh sách mở ngoài khung nhìn | **Kịch bản:** đóng WP dựa vào testplan ⇒ không có số đo nào cho thấy bản sửa làm ca đỏ thành xanh, cũng không có số đo các màn khác dùng `Select` (khoảng 30 tệp) sau khi đổi sang portal | Chạy lại `12-phieu-tra`, cả bộ E2E và axe trên HEAD, ghi số đo vào §8; sửa chú thích. Nên cho một ca chọn hẳn bằng chuột, vì ca hiện tại chỉ đo danh sách nằm trong khung nhìn |
| 3 | P3 | `apps/admin-web/components/order-return/ReturnActionForms.tsx:192`, `:223` | Form hoàn tiền dùng `MoneyInput` chỉ nhận số nguyên, trong khi phiếu có thể ở tiền tệ có số lẻ và API nhận tới 0,01 | **Kịch bản:** phiếu `USD` còn 10,55 ⇒ ô hiện số đã làm tròn nhưng gửi `10.55` nếu không sửa; kế toán không gõ lại được 10,55. Số gửi đi vẫn đúng, chỉ hiển thị lệch. Phiếu `VND` không gặp | Tiền tệ khác `VND` thì dùng ô số thường có 2 số lẻ, hoặc ghi giới hạn này vào SRS §10 |
| 4 | P3 | `apps/admin-web/e2e/tests/12-phieu-tra.spec.ts:175`, `:427`; `apps/admin-web/e2e/support/tai-khoan-thu.ts:93-101` | `afterAll` không xoá 3 dòng `AbpPermissionGrants` đã gieo cho tài khoản thử; `xoaTaiKhoanThu` chỉ xoá token, uỷ quyền và người dùng | **Kịch bản:** mỗi lượt chạy để lại 3 dòng quyền trỏ tới người dùng đã xoá, trái với câu "xoá đúng dữ liệu của spec" ở đầu tệp. Không ai được thêm quyền vì `Id` người dùng là ngẫu nhiên | Xoá theo `ProviderKey` trước khi xoá người dùng, tốt nhất làm trong `xoaTaiKhoanThu` |
| 5 | P3 | `packages/ui/src/primitives/Select/Select.tsx:15-21` | Chú thích đầu tệp còn ghi danh sách ở `--z-dropdown`, CSS đã chuyển sang `--z-dialog` | **Kịch bản:** người sửa sau đọc chú thích rồi hạ lại `z-index` ⇒ danh sách chìm dưới Dialog; không test nào bắt | Sửa chú thích |

`graph: codegraph_explore "describeReturnFailure describeCreateFailure OrderReturnsController OrderReturnAppService KhoNgungHoatDong YeuCauDangHoatDong"` → `describeReturnFailure` được `ReturnActions.submit` gọi, `describeCreateFailure` được `CreateReturn.submit` gọi, cả hai qua `readReturnError`; `KhoNgungHoatDong` = `eCommerce:Inventory:0002`. Đối chiếu bằng đọc tệp và `grep`: `CustomerReturnGateway.cs:95-99` ném mã này kèm `lyDo`; không có `Inventory:0002` hay `Order:0002` trong `apps/admin-web/lib`; `src` và `modules` không có tệp JSON nào dịch mã `eCommerce:*`, không có bộ đổi lỗi riêng.

`graph: codegraph_explore "useNhipRefresh ShipmentActions SelectContent usages docLoiApi readReturnError"` → `SelectContent` có 68 nơi gọi, gồm `ImportWizard`, `CascadeSelect`, `Pagination`.

Không nêu lại nợ đã ghi ở `handover-n306` §5: server chưa kiểm danh mục lý do (#1), DTO thiếu `requireGoodsReceipt` và hạn đổi trả (#2), N+1 ở màn MVC (#10), diff vượt trần PR (#11), link "Trả hàng" không xét `Return.View` (#13). Route chi tiết phiếu chưa vào axe, ma trận và ảnh: testplan §8.3 đã ghi.

## Kết luận

0 P1 · 1 P2 · 4 P3. #1 không làm sai tiền, tồn, quyền hay chống trùng nên không chặn merge, nhưng nên sửa trong `W30-4`: phần sửa nhỏ, và đó là lời giải thích duy nhất người dùng có khi gặp ca kho ngừng dùng. #2 cần xong trước khi đóng WP. #3 đến #5 không gấp.

VERDICT: PASS

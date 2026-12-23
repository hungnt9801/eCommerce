# Doc review — SAL-006-arch Kiến trúc phần code còn lại (WP-30 / `W30-1`)

**VERDICT: DOC-CHANGES** (0 P1 · 7 P2 · 9 P3)

> Khung thiết kế đứng vững: ranh giới module không vòng, hợp đồng gọi được trong UoW và khoá như mô tả, migration và backfill chạy được trên PostgreSQL 17.
> Bảy P2 thuộc ba nhóm, sửa bằng chữ, không đổi thiết kế:
> thứ tự lát làm hỏng tạo và đóng phiếu giữa chừng (#1, #2, #3), hai chỗ thiếu luật (#4, #5), và §10.1 chưa nói hai thay đổi lớn cho người ký (#6, #7).

| | |
|---|---|
| Tài liệu | `docs/features/sales/SAL-006-arch.md` (587 dòng, vòng 3, gắn SRS v1.11) |
| Ngày · vòng | 23/12/2026 · vòng 1 của bản kiểm này |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | arch dòng 1–587 (toàn văn); SRS `sal-006` dòng 16–919, 939–1203; `sal-003` các dòng CR-2, CR-3, `TC-31`…`TC-37`; `LOY-001-arch` §3.1; `D-650`…`D-657`; biên bản 22/12/2026 |
| Máy | `check-feature-doc.ps1 -WP14` không áp dụng (`-arch` ngoài mẫu 16 mục) · `check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → 1848 link + 4523 backtick, 0 chết |

graph: `codegraph_explore "OrderReturnService TaoPhieuAsync NhanHangAsync HuyAsync OrderReturn Dong …"` → `Dong` không xét tiền (`OrderReturn.cs:284-300`), `TaoPhieuAsync` nhả khoá khi hàm trả về (`OrderReturnService.cs:77`): khớp §1.1, N3.
graph: `codegraph_explore "PaymentAppService HoanTienAsync LuatGhiNhanHoanTien PaymentRefund GhiKetQua …"` → gọi cổng trước khi ghi dòng, `GhiKetQua` một nơi gọi: khớp N4, N5; `PaymentRefund` bắt buộc có lý do và người thực hiện (`PaymentRefund.cs:138-148`).
graph: `codegraph_explore "LoyaltyEarnGateway … LoyaltyUowLockHolder … rule hiệu lực"` → không có rule thì NÉM (`LoyaltyProgramRule.cs:97-106`), khoá nhả sau commit và khi UoW hỏng (`LoyaltyUowLockHolder.cs:67-69`): khớp R1, khuôn N3.
graph: `codegraph_explore "CustomerReturnGateway … StockPostingService GhiSoAsync …"`, `"OrderPaymentStatusHandler DeadLetterWriter … OrderCodAdjustmentHandler"`, `"OrderStatusAppService … OrderStateMachine"`, `"DonHangAppService TraHangAsync …"` → khớp §3.2, §5.7, N1, N2.
graph: `gitnexus context ChuyenThucHien` → chỉ mục cũ 852 commit, không dùng để kết luận; hai nơi gọi lấy từ `codegraph_explore` (`OrderStatusAppService.cs:76`, `DonHangAppService.cs:198`).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Đếm chéo: 8 cột (3+4+1), 5 CHECK, 4 unique, 6 câu `AQ`, 3 quyền, 4 Setting: khớp. So §3.6 với §5.4–§5.6, §9 với §10.1, §8 với §10.1, §2 với §1.2. Đi từng cặp lát 2a → 2h hỏi "guard, cột, route này có ở lát nào" | 7 phát hiện (#1, #2, #6, #7, #9, #10, #15) |
| D2 chéo tài liệu / code / D-xx | Mọi `ProjectReference` của Sales, Loyalty, Customers, PaymentHub, Inventory, Pricing.Contracts: 2 tham chiếu mới **không** tạo vòng. `B1`/`B2` khớp `LOY-001-arch` §3.1; `V <= T` luôn đúng vì `Subtotal` = Σ `LineTotal` (`Order.cs:245`, `:879`) nên không ra `Loyalty:0015`. `D-650`…`D-657` áp đủ. Ba P2 của SRS vòng 6: arch không mắc hai cái đầu (§5.5, §5.2 đúng), cái thứ ba xem #9 | 3 phát hiện (#5, #11, #13) |
| D3 cơ chế thực thi | Mỗi guard mới hỏi "mã nào, ca nào đỏ"; đi các ca tiến trình chết giữa UoW 1, `ExecuteAsync`, UoW 2 | 3 phát hiện (#4, #12, #14) |
| D4 SQL chạy được | Arch không có khối `sql`, nhưng đã dựng §4 trên **bảng thật** của PostgreSQL 17.12 trong `BEGIN … ROLLBACK`: 8 cột, backfill, 5 CHECK, bảng `OrdRefunds`, 4 unique. Tất cả tạo được, đếm NND 143 → **147**, đúng §4. DB dev có 0 phiếu trả và 0 dòng `PayRefunds` nên backfill chỉ đo cú pháp. Hai CHECK đo thêm trên bảng tạm, kết quả ở #1, #2 | 0 phát hiện |
| D5 test/probe/tệp có thật | Mở `PostgreSqlSchemaTests.cs:261`, `kiem-e2e.ps1:1691` và mọi chỗ E2E chạm phiếu trả, `LoyaltyEarnGatewayKienTrucTests.cs`, `SalesModuleKienTrucTests.cs:92-122`, `DonHangController.cs:72-78`: đúng dòng | 3 phát hiện (#3, #8, #16) |
| D6 nhãn tin cậy | Cỡ diff ghi "ước đoán"; N6, R4 ghi "chưa đo"; số liệu §4 đo lại đúng | 0 phát hiện |
| D7 14 quy tắc | Guard sai làm gì, index chống trùng, tên khoá, tiền `decimal` qua `ToMinorUnits`, không hard-code endpoint: đạt. Mục đối chiếu Nhanh không áp dụng cho `-arch` | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §6 hàng 2b, 2d, 2e và "Thứ tự bắt buộc"; §4 `CK_OrdReturns_Dong_TienDaXong` | Từ 2b tới 2e **không đóng được phiếu nào có tiền**. 2a thêm CHECK, 2b cho phiếu mới `RefundStatus = Pending`, nhưng code đưa phiếu tới `Succeeded`/`NotRequired` và guard `0012` chỉ có ở 2e. Trong khoảng đó `DongAsync` va CHECK (đo: `Status` 4 → 5 với `RefundStatus = 1` ⇒ `violates check constraint`) và ra lỗi hệ thống, không ra mã nghiệp vụ. Phiếu cũ còn mở dính ngay từ 2a do backfill. 2d lại cần đóng phiếu để chạy `B2` (`TC-38`), mà thứ tự chỉ ghi "2d và 2e sau 2b" | Xếp 2d **sau** 2e, hoặc dời phần đóng phiếu + `B2` của 2d sang sau 2e. Ghi rõ nhánh giữa 2a và 2e không phát hành, và dời guard `0012` lên 2b để trả đúng mã |
| 2 | P2 | §6 hàng 2a, 2b; §4 `CK_OrdReturnLines_Snapshot_HopLe` | Từ 2a tới 2b **không tạo được phiếu trả nào**. Hai cột số lượng có `DEFAULT 0`, CHECK đòi `0 + Quantity <= OrderLineQuantitySnapshot`, còn code ghi hai cột này nằm ở F18, lát 2b. Đo: chèn dòng `Quantity = 2` không kèm snapshot ⇒ bị CHECK chặn. Unit test không bắt được vì không chạm DB | 2a ghi thêm: `OrderReturnLine` nhận và lưu `OrderLineQuantitySnapshot`, `ReturnedBeforeQuantity` ngay cùng migration; 2b chỉ còn công thức tiền và hai cột phân bổ |
| 3 | P2 | §6 hàng 2c; §4 đoạn test phải đổi | Lát 2c làm đỏ E2E mà tài liệu không nhắc. `S14-E11` và `S14-E22` (`kiem-e2e.ps1:1817-1824`, `:1865-1872`) gửi form nhận hàng **không** có `receiptRevision`, nên sẽ NÉM. Hai ca này cố ý chọn `Damaged` "để không chạm kho" (`:1808-1810`), trong khi 2c bắt `Damaged` ghi sổ kho: sẽ sinh chứng từ, tồn và sổ cái của kho probe mà phần dọn không xoá | Thêm vào 2c: sửa `S14-E11`/`E22` gửi `receiptRevision` 1 rồi 2, đổi lời giải thích, dọn chứng từ `TH-K97E2E-RT-001-*`, dòng, sổ cái và tồn của kho probe |
| 4 | P2 | §3.1 `QueryAsync`; §5.6 bước 4, 5 | Kết quả đã biết vẫn có thể kẹt "chưa rõ". `ExecuteAsync` ghi `PayRefunds` ở UoW riêng, rồi Sales mới ghi UoW 2. UoW 2 hỏng ⇒ dòng `PayRefunds` đã là `DaHoan` hoặc `TuChoi`, còn `OrdRefunds` là `Processing` rồi `Unknown`. `QueryAsync` chỉ mô tả "đọc kết quả từ **cổng**" và "hôm nay luôn trả `Unknown`" ⇒ phiếu kẹt, cả hai đường hoàn bị cấm, dù hệ thống đã có câu trả lời. Đúng tình huống `TC-51` (iv) | §3.1: `QueryAsync` đọc dòng `PayRefunds` trước; đã `DaHoan`/`TuChoi` thì trả ngay `Succeeded`/`Failed`, 0 lời gọi cổng; chỉ dòng chưa rõ mới hỏi cổng. `TC-51` (iv) thêm vế: chạy job ⇒ phiếu theo đúng kết quả đã ghi |
| 5 | P2 | §6 hàng 2h; §10.1 bảng ba thay đổi ("Hạn mặc định 14 ngày") | Không nói 14 ngày tính **từ mốc nào**. Phiếu không có cột giờ duyệt (`OrderReturn.cs:57-105`: chỉ có `ReceivedAtUtc`, `ClosedAtUtc`), SRS cũng không ghi. Code theo `CreationTime` thì phiếu duyệt muộn bị đánh dấu quá hạn gần như ngay; `NotReturned` là hấp thụ nên hàng khách gửi về không nhận vào phiếu được nữa | Chốt một mốc. Khuyến nghị: `OccurredAtUtc` của dòng `OrdReturnHistory` trục `Lifecycle` sang `Approved` (không cần cột mới); thiếu dòng đó ⇒ bỏ qua + log. Ghi vào 2h, §10.1, SRS §3.2 #4 và `TC-55` |
| 6 | P2 | §10.1 ↔ §9 S13, §10.2 `AQ5` | Phần "đọc riêng được" bỏ sót một thay đổi §9 ghi "**đổi hành vi — cần ký**": hàng hoàn do giao thất bại **không** tạo phiếu trả nữa, chỉ đưa đơn tới `ReturnConfirmed`, nhân viên phải tự đếm rồi chuyển tiếp; mất sự kiện thì đơn đứng yên (nợ chặn release). Bản ký 22/12 nói tạo phiếu. §1 #5 và §10.1 bảo người ký chỉ cần xem sáu câu và **ba** thay đổi | Thêm S13 thành thay đổi thứ tư ở bảng cuối §10.1, có hệ quả và chi phí lùi. Sửa "ba" ở §1 #5, khối đầu §10 và tiêu đề bảng. Câu dẫn ghi thêm: dòng "Có — chờ người ký" khác (S5, S9, S11…) xem SRS §15.4 |
| 7 | P2 | §10.1 ↔ §9 S1, §8 R1 | Người ký không được cho biết hệ quả vận hành nặng nhất: sau WP-30, đơn có khách **không giao thành công được** nếu shop chưa có luật tích điểm hoặc tài khoản điểm của khách bị khoá (`LoyaltyEarnGateway.cs:142-147`; Host trả `500` cho thiếu luật, `eCommerceHttpApiHostModule.cs:521`). v1.8 gọi thẳng sổ khách với điểm tích bằng 0 nên không có điều kiện này. §9 S1 chỉ ghi "theo `D-168`, `D-490`", không ghi đổi hành vi | Thêm một dòng ở §10.1: khách mua online bắt đầu được tích điểm; shop phải có luật điểm hiệu lực trước khi phát hành, thiếu thì đơn có khách không sang được "đã giao". Đổi "Loại" của S1 thành "đổi hành vi" |
| 8 | P3 | §4 "Câu `INSERT` phiếu trả của `kiem-e2e.ps1:1691`" | E2E có **hai** câu chèn `OrdReturnLines` thiếu snapshot: `:1691` và `:1967` (chuỗi huỷ phiếu `S14-E15`…`E20`) | Ghi cả hai dòng |
| 9 | P3 | §10.1 `AQ4` ↔ §8 R10 | "Hoàn tay … dùng được ở cả hai phương án" chưa đúng: một lần gọi thẳng `HoanTienAsync` qua VNPay để lại dòng chưa rõ thì mọi lần hoàn tay trên giao dịch đó NÉM `Payment:0011`, kể cả khi cờ tắt. R10 có ghi, phần cho người ký thì không | Thêm vào `AQ4`: "trừ giao dịch còn khoản hoàn chưa rõ, phải có người đối chiếu với cổng" |
| 10 | P3 | §2 B5 ↔ §1.2 N6 | B5 nói cổng **không** kế thừa `ApplicationService` và có test kiến trúc. `CustomerReturnGateway` đang kế thừa, và N6 chỉ gắn `[RemoteService(IsEnabled = false)]` ⇒ test viết theo B5 đỏ ngay | Chọn một: N6 đổi lớp sang `ITransientDependency`, hoặc B5 ghi ngoại lệ đích danh |
| 11 | P3 | §1.2 N7 | "Thử lại **cả UoW** một lần" chưa nói ai thử lại. Method chạy trong UoW của request, và `23505` làm hỏng transaction đó nên không thử lại bên trong được | Ghi khuôn: action và method `isTransactional: false`, mỗi lần thử một UoW `requiresNew`, khoá theo đơn giữ ngoài cả hai lần |
| 12 | P3 | §3.1 `PrepareAsync`, `ExecuteAsync` | Dòng "đã chuẩn bị, chưa gửi" và dòng "cổng đã nhận" cùng là `ChoXacNhan`, nên `ExecuteAsync` không tự biết đã gửi hay chưa. "Đúng một lần" chỉ dựa vào bên gọi | Ghi rõ đây là trách nhiệm của `HoanQuaCongAsync`, kèm test quét mã: đúng một nơi gọi `ExecuteAsync` |
| 13 | P3 | §3.1 | Không liệt kê trường của `ManualRefundRequest`, `GatewayRefundRequest`, trong khi §12 nói mỗi hợp đồng có chữ ký. `PaymentRefund` NÉM khi thiếu lý do hoặc người thực hiện (`PaymentRefund.cs:138-148`) | Liệt kê trường, gồm `Reason` và `PerformedBy` |
| 14 | P3 | §4 "Tắt không lùi schema", §5.6 bước 5 | `Sales:Workers:Enabled` là cờ **mới** (grep `modules`, `src`, `shared`: 0) nhưng không ghi vậy, không có giá trị mặc định, không nói có áp cho job quá hạn của 2h không | Ghi "cờ mới", mặc định, và danh sách job nằm sau cờ |
| 15 | P3 | §6 hàng 2a, §11 hàng `D-654` ↔ hàng 2g; §6 hàng 2b ↔ `AQ1` | `TC-49` (ii)(iii) gọi `POST /api/v1/order-returns` nhưng xếp ở 2a, trong khi route ra đời ở 2g. Ngoài ra N1 (`D-652`) thuộc CR-3 nên phụ thuộc `AQ1`, mà 2b không ghi điều kiện đó như đã ghi cho N2 | 2a chỉ nhận `TC-49` (i); (ii)(iii) sang 2g. Hàng 2b ghi "N1: khi `AQ1` = (a)" |
| 16 | P3 | §6 hàng 2d | Thêm `B1`/`B2` làm đỏ `LoyaltyEarnGatewayKienTrucTests.cs:84-94`, test khoá cổng **đúng 3** method | Ghi tên test vào 2d là thay đổi có chủ đích (3 → 5 method) |

## Không kiểm được

- Backfill chưa chạy trên dữ liệu thật: DB dev có 0 phiếu trả. `Down()` và migration do EF sinh chưa có để kiểm.
- #1, #2 suy từ thứ tự lát và đo CHECK bằng SQL; chưa chạy qua app service vì chưa có code.
- Route của `CustomerReturnGateway` (N6) và luật lệch của `REC-001` với hoàn tay (R4): arch ghi "chưa đo", tôi cũng không đo.
- Bên gọi ngoài repo của hai API cũ: chưa đo.

## Vòng trước

Không có: đây là lần kiểm đầu của `SAL-006-arch.md`.

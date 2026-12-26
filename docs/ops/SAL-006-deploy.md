# Triển khai `SAL-006` — phiếu trả đơn giao vận và hoàn tiền (`Sales`: 1 bảng mới + cột mới, 12 route, 2 worker sau cờ)

> Viết ở phiên `N310` (hàng `W30-5`, bước F6) · nhánh `feat/gd3-wp30-rma` → `tich-hop/gd3-3` · 26/12/2026.
> Thiết kế: [`SAL-006-arch`](../features/sales/SAL-006-arch.md) · hợp đồng: [`sal-006`](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) · review: [`SAL-006-review`](../reviews/SAL-006-review.md) · testplan: [`SAL-006-testplan`](../tests/SAL-006-testplan.md).

**Cấm bật `Returns.GatewayRefundEnabled` ở production** khi chưa đủ sáu điều kiện ở arch §5.6. **Phát hành** còn bị chặn bởi §2.

## 1. Phạm vi

- Head đo G6: **`288546dbc3cb`**; commit sau head này chỉ được là `docs/**` và `agents/state/**`.
- Số đo diff lấy ở `2db8ce00`, trước phiên `N310`: `origin/tich-hop/gd3-3` (`c097dfbf`) `...` `2db8ce00` là 84 commit, 224 tệp, +43284/−1119 (phần lớn là `.Designer.cs`, hợp đồng sinh, test). Phiên `N310` thêm sửa ba script `tools/` và tệp này (§8).
- Sản phẩm: `Sales`, `PaymentHub` (port hoàn tiền), `Inventory` (cổng nhận hàng trả), `Loyalty` (ghi sổ khi giao), `Customers` (đối chiếu số dư), `shared/eCommerce.Kernel`, `src/` (Host, Web MVC, quyền, Setting, migration), `apps/admin-web`, `packages/ui` (`DataTable`, `Checkbox`, `Select`), `packages/api-client`.
- Không đổi `.github/**`, compose, Dockerfile, `Directory.Packages.props`, `pnpm-lock.yaml`, `eCommerce.slnx`, `appsettings*.json`. Có đổi 4 `.csproj` (thêm tham chiếu dự án).

### 1.1. Hợp đồng API

`openapi.v1.json`: path 122 → 133, thao tác 139 → 151. 12 thao tác mới, 0 thao tác `v1` bị xoá hay đổi định nghĩa; DTO chỉ thêm trường (`OrderReturnDto`, `OrderReturnLineDto`, `ReceiveOrderReturnInput.receiptRevision`, `GhiNhanHoanTienInput.attemptNo`/`evidenceReference`, `DoiChieuSoDuDto`). Schema `PosStockLine` và một `ValueTuple` không còn trong tài liệu.

| Route (tiền tố `/api/v1/order-returns`) | Quyền (class luôn đòi thêm `eCommerce.Orders`) |
|---|---|
| `GET` · `GET {id}` · `GET {id}/history` | `Orders.Return.View` |
| `POST` · `POST {id}/cancel` | `Orders.Return.Request` |
| `POST {id}/approve` · `reject` · `close` | `Orders.Return.Approve` |
| `POST {id}/receipt` | `Orders.Return.Receive` |
| `POST {id}/refund/manual` · `refund/settle` | `Orders.Return.RefundManual` |
| `POST {id}/refund` (qua cổng) | `eCommerce.Payments.Refund` (hằng `Payments.Refund`) |

**Đổi hành vi phá vỡ (không thấy trong `openapi.v1.json`):**

- Đơn **đã giao** không trả được bằng đường cũ `TraHangAsync` nữa (`eCommerce:Order:0010`), phải qua phiếu trả (`D-653`). Phiếu trả giới hạn `Orders.ReturnWindowDays` (mặc định 7 ngày): shop nhận trả muộn hơn phải nâng số này trước.
- `OrderReturnAppService` và hai cổng kho (`CustomerReturnGateway`, `PosStockGateway`) đặt `[RemoteService(IsEnabled = false)]` ⇒ route `api/app/...` tự sinh của chúng mất. Ai đang gọi thẳng phải đổi trước.
- Đơn **có khách** chuyển `Delivered` nay ghi sổ khách và điểm trong cùng giao dịch: ghi không được thì **đơn không giao được** (§2 P1).
- Màn MVC `/TraHang` và API đọc phiếu đòi `Orders.Return.View` (trước: `Orders.Default`).

### 1.2. Migration `20261223233950_Added_Sales_ReturnRefunds` (một migration, EF sinh)

| Đối tượng | Nội dung |
|---|---|
| `OrdRefunds` (mới) | 4 unique `NULLS NOT DISTINCT`, 2 index thường, 3 CHECK, FK `Restrict` |
| `OrdReturns` | +`RefundStatus`, `TaxRefundedAmount`, `LastReceiptRevision` · +1 index · +CHECK `CK_OrdReturns_Dong_TienDaXong` |
| `OrdReturnLines` | +4 cột snapshot · +CHECK `CK_OrdReturnLines_Snapshot_HopLe` |
| `OrdOrders` | +`CustomerLedgerPostedAtUtc` (nullable) |
| Backfill trong `Up()` | `UPDATE` dòng trả cũ (snapshot số lượng) và `RefundStatus` của phiếu cũ |

- **Expand về schema** (không xoá, không đổi kiểu cột), **nhưng không tương thích ngược khi ghi**: hai CHECK mới trên bảng cũ làm bản ứng dụng cũ không tạo, không đóng được phiếu trả ⇒ dừng bản cũ trước khi áp.
- **DB dev:** [`handover-n298`](../nhanh/handover-n298.md) §3 ghi **đã áp** ngày 24/12 (`__EFMigrationsHistory` 74 → 75, dump `artifacts/pg-dump/N298-W30-2.dump`). Phiên `N310` không truy vấn lại DB dev. **Môi trường có dữ liệu thật: chưa áp.** Thời gian khoá: chưa đo (`CreateIndex` không `CONCURRENTLY` ⇒ áp trong cửa sổ bảo trì).
- Áp bằng `DbMigrator` binary mới, `pg_dump` trước; **cấm** `dotnet ef database update`.

## 2. Điều kiện chặn phát hành (ghi lại, `ops` không tự giải quyết)

| # | Điểm chặn | Chủ · mốc |
|---|---|---|
| P1 | Ghi sổ khách không được thì đơn không sang `Delivered` (arch R1): mỗi tenant phải có luật điểm hiệu lực (`Loyalty:SeedRule:*`); liệt kê tài khoản điểm không `Active`, khách bị chặn còn đơn đang giao. Đơn có khách khác `VND` không có lối ra (`D-664`) | `ops` + người · trước khi bật |
| P2 | `AQ13`: đơn có hai giao dịch đã thu **không có lối hoàn tiền** (`Payment:0012`) | người ký, kế toán |
| P3 | Dữ liệu trả cũ: bốn nhóm ở SRS §11 (`AQ7`, `D-662`). Nhóm 3 (hoàn thừa) và nhóm 4 (lệch kho) **không có gì chặn**. Truy vấn nhóm 1–4 **chưa viết** | `ops` + `qa`, người quyết |
| P4 | Chưa có API kích hoạt lại kho (`D-682` (b), SRS §15.3 #14) | `be` · trước release |
| P5 | Mất `ShipmentReturnedEto` thì đơn đứng im, chưa có đường bắt kịp (`D-651` (5)) | BA + `be` |
| P6 | Lỗi tất định của handler làm đứng inbox mọi shop; chưa có lớp bọc DLQ chung (`D-639` (2), `D-674` (4)) | ARCH + BA `XC-002` |
| P7 | Khoá theo đơn chưa có (`SAL-003-Q9`, `D-650`); `CorrelationId` rỗng ở `OrderStatusAppService`/`DonHangAppService` ([`handover-n302`](../nhanh/handover-n302.md) §5 #4) | `be` + BA `SAL-003` |
| P8 | Khe nhả khoá sớm của `HoanTienAsync` gọi thẳng (`AQ11`, arch R9): có thể trả hai lần **cả khi cờ tắt**; dòng `PayRefunds` chưa rõ chưa có lối ra (`AQ12`) | BA `PAY-001`, người |
| P9 | Kế toán duyệt `D-136`, `D-138`, `D-565` và thuế trong `OrderReturnedEto`; không cho shop tắt `Returns.RequireGoodsReceipt` trước khi xong `AQ8` | kế toán |
| P10 | Server chưa từ chối mã lý do ngoài danh mục; DTO thiếu `requireGoodsReceipt` (SRS §15.3 #11, #12) | `be` |
| P11 | Thân bảng ảo hoá có thể trắng khi mount thêm bảng ≥ 200 dòng ([`handover-n309`](../nhanh/handover-n309.md) §5 #1, lỗi có sẵn) | người |
| P12 | Nút tạo phiếu trên Web Admin phải phát hành **cùng** phần chặn đường trả cũ (arch R7) | `ops` |
| P13 | Quyết định `TẠM CHỐT` xem lại trước release; merge `main` chỉ khi có biên bản **người ký** | người |

## 3. Cấu hình

Không có biến môi trường bắt buộc mới, không secret mới.

### 3.1. Cờ `Sales:Workers:Enabled` (`Sales__Workers__Enabled`), mặc định `false`

Đặt ở **Host** (tiến trình Web tắt mọi background worker). Đọc lúc khởi động ⇒ đổi phải khởi động lại. **Production phải bật** (arch §4, R12): tắt thì phiếu quá hạn gửi hàng không bao giờ bị đánh dấu `NotReturned`, lần hoàn qua cổng chưa rõ không được đối soát; log `Warning` "worker Sales TẮT". Phiếu quá hạn chạy một lượt mỗi shop mỗi ngày UTC.
Đã khởi động Host thật trên máy dev (`Development`, DB nháp `ecommerce_n310_worker` vừa chạy `DbMigrator`, đã xoá) với `Sales__Workers__Enabled=true`: `/health-status` `200`, hai worker `return-expire` và `return-refund-reconcile` chạy nhịp đầu, không có "worker Sales TẮT", `GET /api/v1/order-returns` không token `401`. **Staging và production chưa đo.**
`OrderShipmentReturnedHandler` **không** nằm sau cờ: có trong bản phát hành là chạy.

### 3.2. ABP Setting (0 migration)

| Tên | Mặc định | Ghi chú |
|---|---|---|
| `Orders.ReturnWindowDays` | `7` | có sẵn, nay phiếu trả cưỡng chế |
| `Orders.ReturnDeadlineDays` | `14` | tính từ giờ duyệt |
| `Returns.RequireGoodsReceipt` | `true` | giữ `true` (P9) |
| `Returns.MaxRefundAttempts` | `3` | chỉ đếm lần cổng từ chối |
| `Returns.GatewayRefundEnabled` | `false` | giữ `false`; muốn bật thì cờ §3.1 phải bật trước |

Đường ghi theo tenant trong sản phẩm cho các khoá này: **chưa kiểm** (chỉ thấy nơi đọc). Không sửa tay `AbpSettings`.

### 3.3. Quyền: gán trước khi mở cho người dùng (arch R11)

Quyền mới: `eCommerce.Orders.Return.View`, `.Receive`, `.RefundManual`. `DbMigrator` chỉ cấp cho role `admin`; vai tự tạo mất việc đang làm nếu không gán:

- `Return.View` cho **mọi** vai đang xem phiếu bằng `Orders.Default` (gồm vai yêu cầu, duyệt, nhận, hoàn).
- `Return.Receive` cho vai nhận hàng; `Return.Approve` cho vai duyệt và đóng phiếu.
- `Return.RefundManual` cho kế toán. Không tự gán cho mọi vai đang có `Return.Approve`.
- Cân nhắc `Inventory.Default` cho vai tạo phiếu (`D-679`): thiếu thì chỉ chọn được kho của đơn. Quyền này còn mở xem tồn, chứng từ, và một thao tác **ghi** ở đối soát.

Kiểm: đăng nhập từng vai, mở `/TraHang`, màn phiếu trả và chi tiết đơn trên Web Admin.

## 4. Thứ tự triển khai

1. Chỉ lên môi trường có dữ liệu khách thật khi §2 đã có quyết định và có biên bản ký merge `main`.
2. Liệt kê vai trò và dữ liệu cũ (§7.1) bằng `SELECT`, người quyết.
3. **Dừng mọi instance Host và Web cũ.**
4. `pg_dump -Fc` ra tệp ngoài repo, ghi đường dẫn và kích thước; mật khẩu qua `PGPASSWORD`/`.pgpass`.
5. `dotnet build eCommerce.slnx --no-incremental`, rồi `dotnet run --project src/eCommerce.DbMigrator`.
6. Kiểm DB thật:

   ```sql
   SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%Added_Sales_ReturnRefunds';  -- 1 dòng
   SELECT c.relname, i.indisunique, i.indnullsnotdistinct FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
   WHERE i.indrelid = '"OrdRefunds"'::regclass AND i.indisunique AND NOT i.indisprimary;                     -- 4 dòng, đều t
   ```

7. Gán quyền (§3.3), đặt `Sales__Workers__Enabled=true` cho Host.
8. Khởi động Host và Web mới, **sau đó** mới triển khai `apps/admin-web`.
9. Kiểm sau triển khai (§6).

## 5. Đường lùi

| Sự cố | Cách lùi | Lưu ý |
|---|---|---|
| Hoàn qua cổng sai | `Returns.GatewayRefundEnabled = false` | mặc định; lần hoàn chưa rõ vẫn cần job hoặc người |
| Worker chạy sai | `Sales__Workers__Enabled=false`, khởi động lại Host | mất đánh dấu quá hạn và đối soát |
| Người dùng thao tác sai | thu quyền `Orders.Return.*` | 0 code |
| Lỗi Web Admin | lùi `apps/admin-web` **cùng** phần chặn đường trả cũ (arch R7) | lùi riêng FE thì đơn đã giao không trả được |
| Lỗi backend | sửa tiến (ưu tiên). Revert code thì **giữ** entity, mapping, `Migrations/**`, snapshot | bản cũ trên schema mới **không tạo, không đóng được phiếu trả** (CHECK): chức năng trả hàng ngừng |
| Lỗi migration, **chưa** có nghiệp vụ mới | `Down()` do người chạy, hoặc `pg_restore` dump ở §4 bước 4 | `Down` xoá `OrdRefunds` và cột mới; restore mất mọi ghi sau dump |
| Đã có dòng `OrdRefunds` thật | **không** `Down`/`DROP`; muốn bỏ thì `D-xx`, người duyệt, migration mới | |

Chưa diễn tập lượt revert hay restore nào.

**Phần không lùi được:** tiền đã hoàn (tay hoặc qua cổng); bút toán sổ kho và `Damaged` đã ghi (append-only, chỉ bù bằng chứng từ mới); điểm và doanh số khách đã cộng hoặc thu hồi; đơn đã chuyển `ReturnConfirmed`/`Returned`; sự kiện đã phát và đã được consumer xử lý. Khôi phục `pg_dump` sau khi cổng đã trả tiền làm sổ lệch im lặng: xuất `OrdRefunds` và `PayRefunds` trước.

## 6. Kiểm sau triển khai

| Kiểm | Kỳ vọng |
|---|---|
| `GET /health-status` (Host) · `GET /api/health` (BFF) | `200` |
| `GET /api/v1/order-returns` không token · thiếu `Return.View` · đủ quyền | `401` · `403` · `200` (chưa probe trên môi trường triển khai) |
| `POST /api/app/pos-stock-gateway/...` | không còn route (`404`) |
| Log Host khi khởi động | **không** có "worker Sales TẮT"; có dòng `JOB ... bắt đầu một nhịp` |
| Chuyển một đơn thử có khách sang `Delivered` | thành công, điểm ghi đúng |
| Một phiếu thử: tạo → duyệt → nhận → hoàn tay (có số chứng từ) → đóng | kho tăng đúng, `OrdRefunds` 1 dòng |
| `AbpEventInbox` chưa xử lý | không tăng dần |

## 7. Runbook

### 7.1. Đếm trước phát hành và khi có sự cố (chỉ đọc)

Cột đã đối chiếu với `test/eCommerce.IntegrationTests/Assets/schema.sql`; **các câu dưới chưa chạy trên DB nào**. Số trạng thái phiếu: `Rejected` 2, `Cancelled` 3, `Closed` 5; hàng: `Awaiting` 0, `PartiallyReceived` 1.

```sql
-- (a) Phiếu còn chờ nhận hàng mà kho nhận đã ngừng (nợ P4): duyệt/nhận sẽ ra Inventory:0002
SELECT r."TenantId", w."Code" AS kho, r."Status", count(*) AS so_phieu
FROM "OrdReturns" r JOIN "InvWarehouses" w ON w."Id" = r."WarehouseId"
WHERE w."IsActive" = false AND NOT r."IsDeleted" AND r."Status" NOT IN (2,3,5) AND r."GoodsStatus" IN (0,1)
GROUP BY 1,2,3 ORDER BY 1,2,3;

-- (b) TRƯỚC migration: dòng trả vượt số mua (CHECK mới sẽ làm migration hỏng). Kỳ vọng 0
SELECT count(*) FROM "OrdReturnLines" rl JOIN "OrdOrderLines" ol ON ol."Id" = rl."OrderLineId"
WHERE rl."Quantity" > ol."Quantity";

-- (c) TRƯỚC migration: phiếu còn mở; sau migration thành "phiếu cũ sai tiền", không hoàn/chốt/đóng được
SELECT "TenantId", count(*) FROM "OrdReturns" WHERE "Status" NOT IN (2,3,5) AND NOT "IsDeleted" GROUP BY 1;

-- (d) Đơn có từ 2 giao dịch đã thu (AQ13); PaidAtUtc là dấu xấp xỉ của "đã thu"
SELECT "TenantId", "OrderId", count(*) FROM "PayTransactions"
WHERE "PaidAtUtc" IS NOT NULL AND NOT "IsDeleted" GROUP BY 1,2 HAVING count(*) >= 2;

-- (e) Dòng hoàn chưa rõ, chặn hoàn tay trên giao dịch đó (arch R10): 0 ChoXacNhan, 3 KhongXacDinh
SELECT "TenantId", "PaymentTransactionId", "Status", "Amount", "CreationTime" FROM "PayRefunds"
WHERE "Status" IN (0,3) AND NOT "IsDeleted" ORDER BY "CreationTime";
```

Còn phải viết trước phát hành: đơn kẹt `ReturnRequested`/`ReturnApproved` không có phiếu mở (arch R5), đơn khác `VND` có khách chưa giao (`D-664`), đơn trả một phần bằng đường cũ và nhóm lệch kho (SRS §11).

### 7.2. Log, metric, ai gọi

- Metric: `sales_return_requested_total`, `sales_return_closed_total` (`result=blocked_*`), `sales_refunded_minor_units_total`, `sales_refund_unknown_total` (`unknown` = số khoản; `overdue` chỉ để cảnh báo). Hai loại sau bình thường là 0.
- Log: `[PAY-HOAN-KET-QUA]` (câu trả lời cổng khi không ghi được), `[SAL-006-HET-LUOT-CONG]`; tên job đi sau `JOB`.
- Phiếu hoàn `Unknown`: **không** hoàn lại lần nữa; đối chiếu cổng trước.
- Lỗi DI "Cannot resolve parameter `ICostFeedLookup`" của `CostEngineWorker` trong log Host, lúc khởi động và mỗi 30 phút: **không do `SAL-006`** (có từ `WP-17`, commit `54ab64be`, đã ở `main`). `Pricing:GiaVonDongCo` mặc định tắt. Ghi nợ ở handover `N310`.
- Cấu hình, restart, `DbMigrator`, `pg_dump`, gán quyền: **`ops`**. Phiếu, inbox, hoàn tiền: **`be`**. Màn hình: **`fe`**. Tiền lệch, khoản treo: **kế toán**. Secret, NCC, điểm chặn §2: **người**.

## 8. Cổng

| Lệnh / kiểm | Kết quả | Nguồn |
|---|---|---|
| **G6** (CI Linux) | **ĐẠT.** Run `51907669676`, attempt 1, head `288546dbc3cb`: ba job success · `Evidence.json` `Passed`, 27/27 bước · build 0 error, 7 warning · unit 6186/6186 · integration 1143/1143, 0 skip · DB 25/25 · test cổng 92/92 · E2E 173/173 | ORCH; `artifacts/agents/n310-ci/51907669676/` (không commit) |
| G6 · FE | Vitest `admin-web` 579/579 · Playwright 53 passed, `TC-23` hai lượt passed · so ảnh 94 passed | như trên |
| G6 · ngân sách bundle (script mới) | 10 route đạt; `order/returns` 166017 B < 204800 B (đo cục bộ Windows trước đó: 165804 B) | như trên |
| G6 · bước 16 | hai story đều 3/3; `templates-crud` max 22,1 / 21,9 / 19,3 ms | như trên |
| `pwsh -File tools/test-cong-kiem.ps1 -ChiKiemMoc` (Windows, sau khi sửa) | exit 1, 84/86. 2 ca đỏ do máy: `B2` (tệp baseline CRLF, khối tiêm chờ LF), `Y1` (launcher gitignored `ecommerce-*.ps1`). Ca mới `B4` xanh; gỡ `order/returns` thì `B4` đỏ. Nhóm `kiem-db` không chạy (không chạm DB dev) | phiên `N310` |
| `sinh-anh-linux.ps1 -CheDo ChuanBi` (container và DB nháp, đã xoá) | trước sửa: đỏ ở `tar -C /work`; sau sửa: exit 0 | phiên `N310` |
| **Chưa đo** | áp migration trên môi trường có dữ liệu thật · thời gian khoá · cờ worker bật trên staging/production · probe môi trường triển khai · SQL §7.1 | |

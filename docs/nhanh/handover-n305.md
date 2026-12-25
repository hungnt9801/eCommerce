# Handover N305 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2h` (vận đơn hoàn, job quá hạn)

> Phiên `N305` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 25/12/2026. Mã đo trên CI: `961e2de1`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `87e87c87`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6079/6079 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |

Sau lát `2h`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests` | 6154/6154 (+75) |
| `dotnet test test/eCommerce.IntegrationTests` lọc `SalesReturnShipmentHostTests` | 18/18 |
| `kiem-link-tai-lieu.ps1` · `check:mermaid` | PASS · 215 khối, 0 lỗi |
| `gh workflow run ci.yml` — run `51767063367`, SHA `961e2de1` | 3/3 job xanh · 27 bước đạt · unit 6154/6154 · integration 1134/1134 (3/3 shard, 0 skip) · DB 25/25 · cổng-kiểm-cổng 91/91 · E2E 173/173 |

Cổng cục bộ `kiem-tat-ca.ps1` không chạy (nợ DB dev, [`handover-n304`](handover-n304.md) §5 #8). Cổng đo trên CI.

Commit:

- `6d764d4f`: `OrderShipmentReturnedHandler` (đơn tới `ReturnConfirmed`, nhánh DLQ), `ReturnOverdueJob` + worker sau cờ `Sales:Workers:Enabled`.
- `8a5138f7`: cùng vận đơn khác đơn ⇒ một dòng DLQ thay vì NÉM (`D-674`).
- `2d8a11b8`: mục menu "Phiếu trả hàng" theo `Orders.Return.View` (lỗi do lát `2g`).
- `961e2de1`: đồng bộ `SAL-006`, `SAL-006-arch`, `shp-002`; docreview vòng 13 (SRS) và vòng 3 (arch), cả hai `DOC-OK`; `D-674`, `D-675`.

Mã sản phẩm của lát: +499/−11 ở `modules`, `src`, `shared`; 0 migration.

Negative control (`tools/agents/negative-control.ps1`, 10/10 đỏ → khôi phục xanh, log đỏ đều là ca kiểm trượt, 0 lỗi biên dịch). `W30-4` chép các dòng này vào testplan `SAL-006`.

| Id | Tệp | Đột biến | Ca bắt |
|---|---|---|---|
| 2h-NC-1 | `OrderShipmentReturnedHandler.cs` | điều kiện nhận `\|\|` thành `&&` | `TC12` |
| 2h-NC-2 | `OrderShipmentReturnedHandler.cs` | "đơn đã kết thúc" chỉ còn xét huỷ | `TC47_v` |
| 2h-NC-3 | `OrderShipmentReturnedHandler.cs` | bỏ bước `ReturnConfirmed` | `TC12` |
| 2h-NC-4 | `OrderShipmentReturnedHandler.cs` | DLQ bằng UoW riêng nuốt lỗi | `TC47_i` |
| 2h-NC-5 | `OrderShipmentReturnedHandler.cs` | khoá guard mất shop | `Hai_tenant_trung_ma_van_don`, `TC46` |
| 2h-NC-6 | `OrderReturnService.cs` | đúng mốc hạn cũng đánh dấu | `Han_la_so_ngay` |
| 2h-NC-7 | `OrderReturn.cs` | đã chi tiền vẫn đánh dấu | `TC55_v` |
| 2h-NC-8 | `ReturnOverdueJob.cs` | dùng lại mã tương quan cũ | `TC55_i`, `Moi_tenant_mot_luot_moi_ngay` |
| 2h-NC-9 | `OrderShipmentReturnedHandler.cs` | bỏ nhánh `XungDotPayload` | `TC57` (2 ca) |
| 2h-NC-10 | `MenuDieuHuong.cs` | menu trả hàng về `Orders.Default` | `Muc_TraHang_khai_quyen_XEM_PHIEU_TRA` |

## 2. Chưa xong / cắt giữa

`W30-2` xong `2a`…`2h`. Không có tệp sửa dở.

**Phát hành:** còn chặn bởi nút tạo phiếu của `W30-3` (arch R7), `AQ13`, đường bắt kịp khi mất `ShipmentReturnedEto` (`D-651` (5)), lớp bọc DLQ chung (`D-639` (2)) và các nợ ở §5. Bật cờ hoàn qua cổng còn chặn thêm bởi [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §5.6.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Nội dung |
|---|---|
| `D-674` (TẠM CHỐT, DEC) | Cùng vận đơn mà khác `OrderId` là lỗi tất định ⇒ một dòng DLQ `XungDotPayload`, không NÉM (NÉM làm đứng inbox của mọi shop) |
| `D-675` (TẠM CHỐT, DEC) | Giữ khoá `SHP:{tenantId\|host}:{providerCode}:{trackingCode}:Returned`, bỏ vế `(TenantId, EventId)` của bản ký vì sự kiện không có `EventId` |

Hai quyết định đều khác chữ bản người ký 24/12, ghi ở `SAL-006` §15.4 và hàng đợi xem lại.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Link "Trả hàng" ở `Views/DonHang/ChiTiet.cshtml` không xét `Return.View`; mục menu chỉ khai được quyền con, không xét quyền cha `Orders.Default` | `be` · cùng `W30-3` |
| 2 | Chưa có testplan `SAL-006`; ca `InboxProcessor` thật trên PostgreSQL cho `D-674` | `qa` · `W30-4` |
| 3 | SRS §6.2 ghi thiếu `Disposition` ⇒ `409`; nhiều khả năng API trả `400` không mã, chưa đo | `qa` · `W30-4` |
| 4 | Job quá hạn chạy một lượt mỗi shop mỗi ngày UTC (theo khoá SRS §7.3): phiếu quá hạn hoặc lỗi trong lượt chờ tới hôm sau | ghi nhận, `ops` |
| 5 | Chưa khởi động Host với `Sales:Workers:Enabled=true` (DI đã resolve trong host test) | `ops` · `dong-wp`; production phải bật cờ |
| 6 | Trước phát hành phải gán `Return.View`, `Return.Receive`, `Return.Approve`, `Return.RefundManual` theo arch §8 R11 | `ops` · deploy doc ở `dong-wp` |
| 7 | P3 còn lại của docreview `SAL-006` (SRS vòng 13, arch vòng 3: arch chưa dẫn `D-675`, §3.6 số dòng cũ) | `ba`/`arch` · `W30-4` |
| 8 | `XC-005` §5.1 ghi nhãn `messaging_inbox_failed_total` là `eventName`, code phát `module`, `reason` | `ba` XC-005 · trước release |
| 9 | `shp-002` dòng 772, 1318, 1386 và `TC-37` còn chữ "kế hoạch" cho consumer (chưa kiểm còn đúng không) | `ba` SHP-002 · `W30-4` |
| 10 | Nợ [`handover-n304`](handover-n304.md) §5: #1 (docrev) và #4 (arch §11) đã đóng; #2, #3, #5, #6, #8, #10 còn; #7 nhập vào #2; #9 đã ghi ở #6 | như đã ghi |

**Chờ người** (không câu nào chặn việc tiếp theo, giữ nguyên từ N303):

| Câu | Khuyến nghị |
|---|---|
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-30 / `W30-2` → mở hàng kế của chuỗi `gd3-3` (`W30-3`, FE).**

- Hàng kế lấy bằng `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 next`.
- `W30-3`: nút tạo phiếu (arch R7), xử lý ba dạng lỗi không có `error.code` (nợ `N304` #5), arch §7.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 3 | lát `2h`; `D-674`; quyền menu |
| `qa` | 3 | áp và bổ sung patch test; `TC57`; test menu |
| `ba` | 4 | đồng bộ SRS, `D-674`, đóng P2 |
| `arch` | 3 | đồng bộ arch, `D-674`, đóng P2 |
| `decider` | 2 | `D-674`, `D-675` |
| `docrev` | 1 | SRS và arch, cả hai `DOC-OK` |
| `rev` | 0 | |

Cảnh báo hàng rào trong phiên: 3. Một `qa` thiếu khoá `brTotal`. Hai "ghi ngoài vùng" (`arch`, `ba`) là báo động giả do ORCH gọi hai vai ghi tệp song song; đã đối chiếu `.claude/scopes.json`, mỗi tệp đúng vai, không khôi phục gì.

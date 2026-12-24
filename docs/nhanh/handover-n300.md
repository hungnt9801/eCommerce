# Handover N300 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2c` (nhận hàng nhiều đợt), còn `2d`…`2h`

> Phiên `N300` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 24–25/12/2026. Code đo trên CI: `72b92f33`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `a61ae66b`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5740/5740 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Sau lát `2c`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 5786/5786 (+46) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `gh workflow run ci.yml` — run `51634079282`, SHA `72b92f33` | 3/3 job xanh · 27 bước đạt · unit 5786/5786 · integration 1021/1021 (3/3 shard) · DB 25/25 · ca tự kiểm cổng 91/91 · `kiem-e2e` 171/171 |
| `check-agent-artifact.ps1 -Kind docreview` (`SAL-006`, vòng 9) | exit 0 · `DOC-OK`, P1 = 0, P2 = 0, P3 = 8 |

Cổng cục bộ `kiem-tat-ca.ps1` không chạy: bước `kiem-db` còn đỏ vì dữ liệu DB dev (§5 #1). Cổng đo trên CI.

Lát `2c` theo [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §6, chi tiết ở SRS §36:

- `fd148df8`: nhận nhiều đợt theo `ReceiptRevision`, nhập kho phần tăng (gộp SKU), hàng lỗi có chứng từ `-L` (`CustomerReturn` + `DamagedIn`), quyền `Return.Receive`, `LastReceiptRevision` vào DTO, `tools/kiem-e2e.ps1` thêm 3 ca (`S14-E23`…`E25`).
- Cùng commit: sửa lỗi SKU chưa có dòng tồn mà ghi hai bút toán một lần thì sinh hai dòng `InvItems`; tắt route không kiểm quyền của `CustomerReturnGateway` **và** `PosStockGateway` (`api/app/pos-stock-gateway`, phát hiện thêm trên HTTP thật).
- `5a624a44`: sinh lại `openapi.v1.json`, `schema.d.ts`.
- `72b92f33`: màn `/TraHang` ghi được phiếu nhiều dòng khi mới về một phần (`D-661`).
- `12f9fed5`, `cee7ef64`: trả 2 nợ P2 docreview vòng 8, đồng bộ `sal-006`, `sal-003`, `SAL-006-arch`.
- 0 migration, 0 enum mới.

Negative control (`tools/agents/negative-control.ps1`, 11/11 đỏ → khôi phục xanh; log đỏ là ca test hỏng thật, 0 `error CS`). `W30-4` chép vào testplan.

| Id | Tệp | Đột biến | Lớp/ca lọc |
|---|---|---|---|
| 2c-NC-1 | `OrderReturn.cs` | bỏ kiểm số đợt kế tiếp | `OrderReturnNhanHangTests` |
| 2c-NC-2 | `OrderReturn.cs` | bỏ kiểm số luỹ kế giảm | `OrderReturnNhanHangTests` |
| 2c-NC-3 | `OrderReturn.cs` | không dòng nào là hàng lỗi | `OrderReturnNhanHangTests` |
| 2c-NC-4 | `OrderReturnAppService.cs` | quyền nhận hàng về `Orders.Manage` | `OrderReturnNhanHangTests` |
| 2c-NC-5 | `CustomerReturnGateway.cs` | bỏ kiểm chứng từ `-L` thuộc nhánh hàng lỗi | `HangLoiKhachTraTests` |
| 2c-NC-6 | `PosStockGateway.cs` | mở lại route | `InventoryModuleKienTrucTests` |
| 2c-NC-7 | `StockPostingService.cs` | không nhớ dòng tồn vừa tạo | `SalesOrderReturnHostTests` (TC34) |
| 2c-NC-8 | `OrderReturn.cs` | `0` + `Unset` không còn là khớp khi gửi lại | `OrderReturnNhanHangTests` |
| 2c-NC-9 | `TraHangController.cs` | cho số âm đi qua | `OrderReturnNhanHangTests` |
| 2c-NC-10 | `Views/TraHang/Index.cshtml` | ô số mặc định bằng số trả đủ | `OrderReturnNhanHangTests` |
| 2c-NC-11 | `TraHangController.cs` | ép số nhận tối thiểu 1 | `OrderReturnNhanHangTests` |

## 2. Chưa xong / cắt giữa

`W30-2` còn 5 lát: `2d` → `2e` → `2f` → `2g` → `2h` (thứ tự bắt buộc, arch §6). Không có tệp sửa dở. Cắt ở điểm xanh sau `2c`.

**Không phát hành** trước khi hết `2e`. Commit N2 (`e6d839dd`) không vào `main` hay bản phát hành nào còn thiếu nút tạo phiếu của `W30-3` (arch R7).

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-661` | TẠM CHỐT (DEC) | Màn `/TraHang`: mặc định bằng số đã nhận, dòng chưa về chọn sẵn "Chưa về đợt này". Đã làm ở `72b92f33` |
| `D-662` | TẠM CHỐT (DEC) | Phiếu nhận hàng bằng code cũ có thể lệch tồn: thành nhóm dữ liệu cũ thứ tư ở `sal-006` §11, chỉ liệt kê, người quyết từng ca |

Không ghi dòng mới: gửi lại đúng đợt mà dòng gửi `0` + `Unset` hoặc thiếu dòng thì coi là phát lại, 0 ghi (`D-137` (5), `sal-006` §33.2).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | DB dev: `kiem-db` 24/25 do 2 khách `e2e_loy_*` xoá mềm (như [`handover-n299.md`](handover-n299.md) §5 #1) | người hoặc `ops` · trước lần cần cổng cục bộ xanh |
| 2 | `D-662`: chưa có truy vấn liệt kê nhóm 4 và chưa có test. Chặn phát hành | `ops` + `qa` · trước release |
| 3 | Vai trò chỉ có `Orders.Manage` không nhận hàng được nữa, phải cấp `Return.Receive` khi phát hành (`sal-006` §9) | `ops` · deploy doc `W30-5` |
| 4 | Test B5 chỉ quét `Inventory.Application` và `Loyalty.Application`, chỉ hậu tố `Gateway`: `IPaymentRefundPort` sẽ không được che | `be` · lát `2e` |
| 5 | [`LOY-001-deploy.md`](../ops/LOY-001-deploy.md) R2 còn ghi hai cổng kho đang mở route; đã đóng ở `fd148df8` | `ops` · khi tiện |
| 6 | `kiem-e2e.ps1` phần thanh toán không dọn `InvStockLedger` của `K97E2E-SKU-P1` (84 dòng trên DB dev, có từ trước) | `ops` · khi tiện |
| 7 | `S14-E23`…`E25` mới được thấy xanh, chưa đối chứng đỏ | `qa` · `W30-4` |
| 8 | Docreview vòng 9: 8 mục P3 ([`SAL-006-docreview`](../reviews/SAL-006-docreview.md)). Mục 5: sửa dẫn dòng guard đóng phiếu (nay ở `OrderReturn.Dong`) trước `2d` | `ba` · mục 5 trước `2d`, còn lại `W30-4` |
| 9 | Nợ còn lại của [`handover-n299.md`](handover-n299.md) §5 (#5, #6, #7, #8) | như đã ghi |

**Chờ người:** không có câu nào chặn việc tiếp theo.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2d`).**

- Trước `2d`: `ba` sửa dẫn dòng ở §5 #8 mục 5.
- Lát `2d` theo arch §6: `B1`/`B2`, cửa chuyển `Delivered`, `ISalesCustomerTurnoverReader`, đối chiếu số dư, guard đóng phiếu + quyền `Return.Approve`. Chạm cửa chuyển trạng thái của mọi đơn (arch R3) ⇒ chạy cả bộ test đơn hàng + E2E. Cổng Loyalty từ 3 lên 5 method (test `LoyaltyEarnGatewayKienTrucTests` đỏ có chủ đích).
- DTO/route đổi ⇒ `tools/kiem-openapi-drift.ps1` trước khi push.
- Vai `be` không ghi được `test/**`: `be` để patch nháp, `qa` chép vào bằng Edit/Write (hook chặn `git apply`).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`; mã đo trên CI là `72b92f33`, commit sau đó chỉ là tài liệu và trạng thái chuỗi). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 (1 lượt Opus theo `feature-pipeline` §5.5) | lát `2c`; `D-661` |
| `qa` | 2 | áp patch test; ca `D-661` |
| `ops` | 1 | `kiem-e2e.ps1` |
| `fe` | 1 | sinh lại hợp đồng OpenAPI |
| `ba` | 3 | nợ P2; đồng bộ; `D-662` |
| `arch` | 1 | N6, B5 |
| `docrev` | 1 | vòng 9 |
| `decider` | 2 | `D-661`, `D-662` |
| `rev` | 0 | |

`artifacts/agents/canh-bao.jsonl`: phiên này có 2 cảnh báo "ghi ngoài vùng", đều là báo giả do ORCH gọi `ba` và `arch` song song (mỗi vai bị tính tệp của vai kia); đã xem diff, giữ cả hai tệp. 0 tệp ghi ngoài vùng thật.

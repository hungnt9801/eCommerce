# Handover N302 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2e` (hoàn tay có chứng từ), còn `2f` → `2h`

> Phiên `N302` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 25/12/2026. Mã đo trên CI: `3d6d7b35`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `b6fc1557`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5836/5836 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |

Sau lát `2e`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 5932/5932 (+96) |
| `gh workflow run ci.yml -f lyDo=…` — run `51692319310`, SHA `3d6d7b35` | 3/3 job xanh · 27 bước đạt · unit 5932/5932 · integration 1062/1062 (633 + 409 + 20) · DB 25/25 · cổng-kiểm-cổng 91/91 · `kiem-e2e` 173/173 |
| `tools/kiem-openapi-drift.ps1` (vai `fe`) | exit 0 |
| `check-agent-artifact.ps1 -Kind docreview` (`SAL-006`, vòng 11) | exit 0 · `DOC-OK`, P1 = 0, P2 = 0, P3 = 14 |
| `check-agent-artifact.ps1 -Kind decision` | exit 0 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Cổng cục bộ `kiem-tat-ca.ps1` không chạy: `kiem-db` còn đỏ vì dữ liệu DB dev (§5 #1). Cổng đo trên CI.

Lát `2e` theo [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §6:

- `4c7ee1f2`: `IPaymentRefundPort` (`GetRefundableAsync`, `RecordManualAsync`), lõi `PaymentRefundRecorder` tách khỏi `PaymentAppService`, `Payment:0011`; hoàn tay đúng thứ tự §5.5 với `attemptNo` + số chứng từ + dòng `OrdRefunds`; `ChotTienHoanAsync`; quyền `Return.RefundManual`; form MVC; 6 ETO; 2 metric (registry 67); `openapi.v1.json`, `schema.d.ts`; `kiem-e2e` `S14-E4` đảo vế, thêm `S14-E26`, `E27`.
- `4111962e`: đơn có hai giao dịch đã thu ⇒ `eCommerce:Payment:0012`, HTTP `409` (`D-665`).
- `3d6d7b35`: đồng bộ `SAL-006`, `SAL-006-arch`, `XC-005`; docreview vòng 11.
- 0 migration, 0 enum DB mới.

Lát `2e` khoảng 1.080 dòng thêm, vượt trần 600. 6 ETO **không** tách lát riêng (arch §6 cho phép tách): tách sau khi code xong phải sửa lại `OrderReturnService`.

Negative control (`tools/agents/negative-control.ps1`, 11/11 đỏ → khôi phục xanh, 0 `error CS` trong log đỏ). `W30-4` chép vào testplan.

| Id | Tệp | Đột biến | Lớp lọc |
|---|---|---|---|
| 2e-NC-1 | `OrderReturnService.cs` | cho nhảy số lần hoàn | `OrderReturnHoanTayTests` |
| 2e-NC-2 | `OrderRefund.cs` | gửi lại khác chứng từ vẫn coi là trùng | `OrderReturnHoanTayTests` |
| 2e-NC-3 | `OrderReturnService.cs` | bỏ đòi nhận đủ hàng | `OrderReturnHoanTayTests` |
| 2e-NC-4 | `OrderReturnService.cs` | lọt phiếu cũ sai tiền một dòng | `OrderReturnHoanTayTests` |
| 2e-NC-5 | `OrderReturnService.cs` | lần hoàn `Unknown` không chặn | `OrderReturnHoanTayTests` |
| 2e-NC-6 | `OrderReturnAppService.cs` | trần giao dịch dùng số đã thu | `OrderReturnHoanTayTests` |
| 2e-NC-7 | `OrderReturn.cs` | trần phiếu quên số đã hoàn | `OrderReturnHoanTayTests` |
| 2e-NC-8 | `PaymentRefundPort.cs` | `0011` bỏ sót `KhongXacDinh` | `PaymentRefundPortTests` |
| 2e-NC-9 | `PaymentRefundPort.cs` | nhả khoá trước khi UoW kết thúc | `PaymentRefundPortTests` |
| 2e-NC-10 | `PaymentRefundRecorder.cs` | ghi sổ tiền khi cổng chưa xác nhận | `PaymentRefundPortTests` |
| 2e-NC-11 | `eCommerceHttpApiHostModule.cs` | gỡ dòng map `Payment:0012` | `SalesOrderReturnHostTests.TC49_i_ban_do_ma_loi_cua_Host` |

## 2. Chưa xong / cắt giữa

`W30-2` còn 3 lát: `2f` → `2g` → `2h` (thứ tự bắt buộc, arch §6). Không có tệp sửa dở. Cắt ở điểm xanh sau `2e`.

**Phát hành:** ràng buộc "không phát hành trước `2e`" đã hết. Còn chặn: nút tạo phiếu của `W30-3` (arch R7), `AQ13` và các nợ ở §5.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Tất cả TẠM CHỐT (DEC), xem lại trước release.

| Mã | Nội dung | Làm ở |
|---|---|---|
| `D-665` | Đơn có hai giao dịch đã thu ⇒ `Payment:0012`, `409` | xong (`4111962e`) |
| `D-666` | `CorrelationId` của phiếu trả và lịch sử phiếu, lịch sử đơn đang rỗng ⇒ điền, cắt 64 ký tự | đầu `2f` |
| `D-667` | `Payment:0002` từ `RecordManualAsync` ⇒ Sales đổi thành `Return:0007` `409` | đầu `2f` |
| `D-668` | `AggregateVersion` có khoảng trống: bỏ vế đẩy DLQ; `RefundIssuedEto`, `OrderReturnedEto` chỉ chống trùng theo khoá | tài liệu `2f`, ca khoá ở `W30-4` |
| `D-669` | Màn hoàn tay chỉ nhập số chứng từ, không tải tệp | tài liệu `2f`, màn `W30-3` |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | DB dev: `kiem-db` đỏ do 2 khách `e2e_loy_*` xoá mềm (như [`handover-n299.md`](handover-n299.md) §5 #1) | người hoặc `ops` · trước lần cần cổng cục bộ xanh |
| 2 | `AQ13`: đơn có hai giao dịch đã thu **không có lối hoàn tiền nào** qua phiếu trả. Chốt tiền hoàn không thay được vì ghi là không trả nữa | người ký · chặn phát hành; `ops` đếm đơn trước phát hành |
| 3 | `CorrelationId` rỗng và `Payment:0002` ra `403` (`D-666`, `D-667`) | `be` + `qa` · đầu `2f`, trước `2g` |
| 4 | `OrderStatusAppService.cs` và `DonHangAppService.cs` cũng truyền `CorrelationId` rỗng (ngoài WP-30, xem `D-666`) | `be` Sales + `ba` `SAL-003` · chặn phát hành |
| 5 | Docreview vòng 11: 14 P3 ([`SAL-006-docreview`](../reviews/SAL-006-docreview.md)). #10 (chứng từ quá 128 ký tự qua API ra lỗi validation, chưa đo) nên sửa trước `2g` | `ba` · `2f`/`2g` |
| 6 | Host và Web cùng hoàn một giao dịch: khoá ở Web chỉ trong tiến trình, bên thua có thể nhận `500`. `be` suy từ code, chưa tái hiện | `rev` (F5) |
| 7 | Quyền `Return.RefundManual`: môi trường khác phải chạy `DbMigrator` để cấp | `ops` · deploy doc `W30-5` |
| 8 | `TraHangController.Index` gán quyền/thiết lập vào `ViewBag` chưa có test riêng (app service vẫn cưỡng chế) | `qa` · `W30-4` |
| 9 | `S14-E4` kiểm "không có `soTien`" trên cả trang: DB dev có phiếu khác đang hoàn được thì đỏ, CI không bị | `ops` · khi gặp |
| 10 | Chốt tiền hoàn khi chưa trả đủ: `OrderReturnedEto.TaxRefundedAmount` vẫn là toàn bộ thuế đề nghị. Chưa có bên nhận | kế toán · trước `EINV-003`/`ACC-001` |
| 11 | Màn admin-web chưa gọi được: route phiếu trả còn ở `/api/app`, `/api/v1` làm ở `2g` | `be` · `2g` |
| 12 | Nợ còn lại của [`handover-n301.md`](handover-n301.md) §5: #2–#5, #7, #8, #10, #11. #6 (test cổng không che port) đã đóng ở `2e` | như đã ghi |

**Chờ người** (không câu nào chặn việc tiếp theo):

| Câu | Khuyến nghị |
|---|---|
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2f`).**

- Hai commit sửa trước: `D-666`, `D-667` (`be` rồi `qa`).
- Lát `2f` theo arch §6, §5.6: ba method còn lại của port (dùng `PaymentRefundRecorder` đã tách), `HoanQuaCongAsync`, cờ `Sales:Workers:Enabled`, job + worker đối soát, metric `sales_refund_unknown_total`. Cổng hoàn tiền **tắt** mặc định. Chạm tiền ⇒ `be` chạy Opus.
- `ba` ghi `D-668`, `D-669` vào tài liệu. DTO đổi thì `tools/kiem-openapi-drift.ps1` trước khi push.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`; mã đo trên CI là `3d6d7b35`, commit sau đó chỉ là tài liệu và trạng thái chuỗi). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | lát `2e` (Opus); `D-665` |
| `qa` | 2 | phản biện và áp test; ca `D-665` |
| `ops` | 1 | `kiem-e2e` |
| `fe` | 1 | hợp đồng OpenAPI |
| `arch` | 1 | đồng bộ arch |
| `ba` | 1 | đồng bộ SRS, `XC-005` |
| `docrev` | 1 | vòng 11 |
| `decider` | 2 | `D-665`; `D-666`…`D-669` |
| `rev` | 0 | |

`artifacts/agents/canh-bao.jsonl`: không có cảnh báo mới trong phiên. 0 tệp ghi ngoài vùng.

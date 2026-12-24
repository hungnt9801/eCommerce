# Handover N301 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2d` (sổ khách + guard đóng phiếu), còn `2e`…`2h`

> Phiên `N301` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 25/12/2026. Code đo trên CI: `f7b9042a`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `a1605fb5`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5786/5786 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Sau lát `2d`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 5836/5836 (+50) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `gh workflow run ci.yml -f lyDo=…` — run `51672037056`, SHA `f7b9042a` | 3/3 job xanh · 27 bước đạt · unit 5836/5836 · integration 1038/1038 (633 + 385 + 20) · DB 25/25 · `kiem-e2e` 171/171 |
| `check-agent-artifact.ps1 -Kind docreview` (`SAL-006`, vòng 10) | exit 0 · `DOC-OK`, P1 = 0, P2 = 0 |
| `check-agent-artifact.ps1 -Kind decision` | exit 0 |

Cổng cục bộ `kiem-tat-ca.ps1` không chạy: `kiem-db` còn đỏ vì dữ liệu DB dev (§5 #1). Cổng đo trên CI.

Lát `2d` theo [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §6:

- `c01a94ba`: `B1`/`B2` trên `ILoyaltyEarnGateway`; `OrderFulfillmentTransition` là cửa duy nhất chuyển `Delivered`; `ISalesCustomerTurnoverReader` + hai vế đơn Sales trong đối chiếu số dư; đóng phiếu cấm `NotReturned` và phiếu cũ sai tiền, quyền `Return.Approve`; Web nạp module Loyalty (`D-663`); đơn có khách khác `VND` thì NÉM khi giao (`D-664`).
- `0f80f542`: sinh lại `openapi.v1.json`, `schema.d.ts` (`tongDonHang`, `tongTraDonHang`).
- `f7b9042a`: tab Công nợ của khách hiện đủ bốn số hạng khi khách có đơn giao vận.
- `19dcad69`: đồng bộ `SAL-006`, `LOY-001` và hai tệp `-arch`; docreview vòng 10.
- 0 migration, 0 enum mới.

Negative control (`tools/agents/negative-control.ps1`, 11/11 đỏ → khôi phục xanh, 0 lỗi biên dịch trong log đỏ). `W30-4` chép vào testplan.

| Id | Tệp | Đột biến | Lớp lọc |
|---|---|---|---|
| 2d-NC-1 | `OrderFulfillmentTransition.cs` | bỏ kiểm dấu đã ghi sổ | `DonHangSoKhachTests` |
| 2d-NC-2 | `OrderFulfillmentTransition.cs` | `tienHang` lấy `GrandTotal` | `DonHangSoKhachTests` |
| 2d-NC-3 | `OrderReturnAppService.cs` | đóng phiếu không gọi `B2` | `DonHangSoKhachTests` |
| 2d-NC-4 | `OrderReturn.cs` | cho đóng phiếu `NotReturned` | `DonHangSoKhachTests` |
| 2d-NC-5 | `OrderReturn.cs` | nới dấu hiệu phiếu cũ sai tiền (`và` thay `hoặc`) | `DonHangSoKhachTests` |
| 2d-NC-6 | `OrderReturnService.cs` | tiền đảo gồm cả thuế | `DonHangSoKhachTests` |
| 2d-NC-7 | `LoyaltyEarnGateway.cs` | `B2` bỏ kiểm `vTruoc`/`V`/`T` | `LoyaltyEarnGatewayB1B2Tests` |
| 2d-NC-8 | `SalesCustomerTurnoverReader.cs` | tính cả đơn chưa có dấu | `DonHangSoKhachTests` |
| 2d-NC-9 | `OrderFulfillmentTransition.cs` | bỏ kiểm tiền tệ | `DonHangSoKhachTests` |
| 2d-NC-10 | `eCommerceWebModule.cs` | Web không nạp Loyalty | `PromotionsModuleKienTrucTests` |
| 2d-NC-11 | `OrderFulfillmentTransition.cs` | không lưu đơn trước khi ghi sổ | `DonHangSoKhachTests` |

## 2. Chưa xong / cắt giữa

`W30-2` còn 4 lát: `2e` → `2f` → `2g` → `2h` (thứ tự bắt buộc, arch §6). Không có tệp sửa dở. Cắt ở điểm xanh sau `2d`.

**Không phát hành** trước khi hết `2e`. Commit N2 (`e6d839dd`) không vào `main` hay bản phát hành nào còn thiếu nút tạo phiếu của `W30-3` (arch R7).

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Trạng thái | Nội dung |
|---|---|---|
| `D-663` | TẠM CHỐT (DEC) | `src/eCommerce.Web` tham chiếu và nạp `Loyalty.Application`; không thì `/TraHang`, `/DonHang` không dựng được controller |
| `D-664` | TẠM CHỐT (DEC) | Đơn có khách, tiền tệ khác `VND`: NÉM `eCommerce:Money:0001` khi chuyển `Delivered`. Câu này thêm vào BR-023 **sau khi người ký G2**, chờ xác nhận khi duyệt lô |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | DB dev: `kiem-db` 24/25 do 2 khách `e2e_loy_*` xoá mềm (như [`handover-n299.md`](handover-n299.md) §5 #1) | người hoặc `ops` · trước lần cần cổng cục bộ xanh |
| 2 | Hai phiếu cùng đơn đóng đồng thời: `vTruoc` thiếu phiếu kia, điểm thu hồi có thể thiếu phần làm tròn (khoảng 0,01 mỗi phiếu), tiền sổ khách vẫn đúng. `qa` đọc code, chưa tái hiện | `rev` (F5) rồi `be` · trước release |
| 3 | Đơn khác `VND` chưa bị chặn từ lúc tạo; chưa đếm đơn cũ khác `VND` có khách (`D-664`) | `ba` + `be` (chặn), `ops` (đếm) · trước release |
| 4 | Vai trò chỉ có `Orders.Manage` mất nút nhận và đóng phiếu, phải cấp `Return.Receive` và `Return.Approve` (arch R11) | `ops` · deploy doc `W30-5` |
| 5 | Đơn có khách không chuyển được `Delivered` khi tenant chưa có luật điểm, tài khoản điểm khoá, khách bị chặn hoặc đơn khác `VND` (arch R1) | `ops` kiểm trước khi bật |
| 6 | Test B5 chỉ quét `Inventory.Application` và `Loyalty.Application`, chỉ hậu tố `Gateway`: `IPaymentRefundPort` sẽ không được che | `be` · lát `2e` |
| 7 | `D-662`: chưa có truy vấn liệt kê nhóm 4 và chưa có test. Chặn phát hành | `ops` + `qa` · trước release |
| 8 | Nhánh mới của tab Công nợ khách chưa có test FE; `S14-E23`…`E25` chưa đối chứng đỏ | `qa` · `W30-4` |
| 9 | Docreview vòng 10 ([`SAL-006-docreview`](../reviews/SAL-006-docreview.md)): 13 P3. Đã sửa #8–#12 (chưa docrev lại), còn 8. Thêm `BR-LOY-001-009` còn ghi sai tên method POS trả hàng | `ba` · `W30-4` |
| 10 | `pnpm build` cục bộ đỏ `EPERM symlink` trên Windows (`D-335`, `D-621`); CI xanh | đã có chủ |
| 11 | Nợ còn lại của [`handover-n300.md`](handover-n300.md) §5 (#5, #6) và [`handover-n299.md`](handover-n299.md) §5 (#5–#8) | như đã ghi |

**Chờ người:** không có câu nào chặn việc tiếp theo.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2e`).**

- Lát `2e` theo arch §6, §3.1, §5.5: `IPaymentRefundPort` (2 method đầu) + `Payment:0011`, hoàn tay có chứng từ và `attemptNo`, `ChotTienHoanAsync`, quyền `Return.RefundManual`, form MVC, 6 ETO, metric. Cỡ sát trần 600 dòng: vượt thì tách 6 ETO thành lát riêng.
- Chạm tiền ⇒ `be` chạy Opus (`feature-pipeline` §5.5). `kiem-e2e.ps1` phải sửa cùng lát (arch §6 bảng thứ hai).
- DTO/route đổi ⇒ `tools/kiem-openapi-drift.ps1` trước khi push. Vai `be` không ghi được `test/**`: `be` để bản nháp ở `artifacts/`, `qa` phản biện rồi chép.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`; mã đo trên CI là `f7b9042a`, commit sau đó chỉ là tài liệu và trạng thái chuỗi). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 (Opus) | lát `2d`; `D-663`, `D-664` |
| `qa` | 1 | phản biện và chép test |
| `fe` | 2 | hợp đồng OpenAPI; tab Công nợ |
| `ba` | 3 | nợ P3 vòng 9; đồng bộ SRS; P3 vòng 10 |
| `arch` | 2 | đồng bộ arch; P3 vòng 10 |
| `docrev` | 1 | vòng 10 |
| `decider` | 1 | `D-663`, `D-664` |
| `rev` | 0 | |

`artifacts/agents/canh-bao.jsonl`: 1 cảnh báo, `qa` khai tệp testplan chưa tồn tại (theo đúng yêu cầu chưa lập). 0 tệp ghi ngoài vùng.

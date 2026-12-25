# Handover N304 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2g` (API `v1` phiếu trả), còn `2h`

> Phiên `N304` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 25/12/2026. Mã đo trên CI: `bf869a45`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `6eb5646b`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6056/6056 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |

Sau lát `2g`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 6079/6079 (+23) |
| `dotnet test test/eCommerce.IntegrationTests` lọc `SalesOrderReturnHostTests`, `SalesSoKhach`, `WebDungDuoc`, `ShardBaoPhu` | 144/144 |
| `dotnet test test/eCommerce.IntegrationTests` lọc `AddressNormalizationTests` | 101/101 |
| `tools/kiem-openapi-drift.ps1` | exit 0 (133 path) |
| `apps/admin-web`: `pnpm typecheck`, `pnpm lint` | exit 0 (`pnpm test`, `pnpm build` không chạy ở máy, đo trên CI) |
| `gh workflow run ci.yml` — run `51743363334`, SHA `bf869a45` | 3/3 job xanh · 27 bước đạt · unit 6079/6079 · integration 1116/1116 (3/3 shard, 0 skip) · DB 25/25 · cổng-kiểm-cổng 91/91 · E2E 173/173 |

Cổng cục bộ `kiem-tat-ca.ps1` không chạy (nợ DB dev, §5 #8). Cổng đo trên CI.

CI đỏ trước đó: run `51733696170` trên `953f6747`, **cả hai attempt** đỏ đúng một ca `AddressNormalizationTests.TC26_BR012(tuDong: True)` (module địa chỉ, ngoài WP-30; 1115/1116 còn lại xanh). Nguyên nhân: test đọc stdout của Host ngay sau phản hồi, dòng log chưa kịp tới. Đã tái hiện ở máy (trễ ghi log 2 giây ⇒ đỏ đúng thông điệp của CI) rồi sửa test theo `D-673`.

Commit:

- `953f6747`: `OrderReturnsController` `api/v1/order-returns` (12 route), `GetPagedAsync`, `GetHistoryAsync`, trường DTO cho FE, `openapi.v1.json` + `schema.d.ts`. +407/−27 ở `modules`/`src`/`shared`, 0 migration.
- `09c1d498`: đồng bộ `SAL-006`, `SAL-006-arch`.
- `833abc47`: `TC26_BR012` chờ dòng log của đúng ca rồi mới khẳng định (`D-673`).
- `bf869a45`: bằng chứng negative control vào [`ADDR-003-testplan`](../tests/ADDR-003-testplan.md).

Ba lỗi bắt được trước khi đóng lát, đã sửa trong `953f6747`: bộ lọc `status=Approved,Rejected` trả `200` và thành lọc `Cancelled`; `disposition` nhận số và danh sách phẩy trên đường nhập kho; thao tác ghi lên phiếu của tenant khác trả `409` thay vì `404`.

Đổi hành vi cần biết: xem danh sách phiếu (cả màn MVC `/TraHang`) giờ đòi quyền `Orders.Return.View`, đúng SRS §9.

Negative control (`tools/agents/negative-control.ps1`, 10/10 đỏ → khôi phục xanh, log đỏ đều là ca kiểm trượt). `W30-4` chép 8 dòng `2g` vào testplan `SAL-006`.

| Id | Tệp | Đột biến | Ca bắt |
|---|---|---|---|
| 2g-NC-1 | `OrderReturnsController.cs` | hạ quyền route nhận hàng | `TC32_ma_tran` |
| 2g-NC-2 | `OrderReturnAppService.cs` | lịch sử không kiểm phiếu thuộc tenant | `TC28` |
| 2g-NC-3 | `OrderReturnAppService.cs` | hoàn chen nhau không map | `D667` |
| 2g-NC-4 | `OrderReturnAppService.cs` | trả con trỏ nội bộ làm số chứng từ | `DTO_lan_hoan_qua_cong` |
| 2g-NC-5 | `OrderRefund.cs` | trần số lần qua cổng lệch một | `DTO_co_bat_tat` |
| 2g-NC-6 | `OrderReturnAppService.cs` | đảo bộ lọc trạng thái | `DanhSach_mac_dinh` |
| 2g-NC-7 | `OrderReturnService.cs` | phiếu không thấy ném lỗi nghiệp vụ thay `404` | `TC28_phieu_tenant_khac` |
| 2g-NC-8 | `OrderReturnAppService.cs` | đọc enum theo cách cũ | `OrderReturnNhanHangTests` |
| D673-NC-1, NC-2 | `AddressNormalizationTests.cs` | đổi thông điệp trigger; bỏ mã nguồn | `TC26_BR012` (2/2 đỏ) |

## 2. Chưa xong / cắt giữa

`W30-2` còn đúng lát `2h` (vận đơn hoàn ⇒ đơn tới `ReturnConfirmed`; job quá hạn — arch §5.7, §5.8, §6). Không có tệp sửa dở. Cắt sau `2g` vì thêm `2h` sẽ vượt trần ~600 dòng một phiên.

**Phát hành:** còn chặn bởi nút tạo phiếu của `W30-3` (arch R7), `AQ13` và các nợ ở §5. Bật cờ hoàn qua cổng còn chặn thêm bởi [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §5.6.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Mã | Nội dung |
|---|---|
| `D-673` (TẠM CHỐT, DEC) | `TC26_BR012` đỏ do đọc log quá sớm: chờ có hạn 30 giây tới dòng mang `source_id` của đúng ca, giữ mọi khẳng định; phải tái hiện được lỗi trước khi sửa |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `docrev` chưa chạy lại sau khi đồng bộ SRS và arch cho `2g` (`DOC-OK` vòng 12 là trên bản cũ) | `docrev` · sau `2h` |
| 2 | 6 trên 7 nhánh `catch EntityNotFoundException` của `TraHangController` chưa có test (mới phủ `Duyet`) | `qa` · `W30-4` |
| 3 | Bảng cạnh ở SRS §3 chưa đối chiếu từng cạnh với `OrderReturn.cs`, chưa lát nào nhận | `ba` · `W30-4` |
| 4 | Arch §11 hàng `D-665`, `D-667` còn ghi test HTTP như việc sẽ làm (test đã có) | `arch` · sau `2h` |
| 5 | Ba dạng lỗi không có `error.code` (model binding, bộ lọc lạ, `404`) — `W30-3` phải xử lý; hình dạng thân `400` chưa có ca HTTP | `qa` · `W30-4` |
| 6 | `TC36_BR017` (`AddressNormalizationTests.cs`) cũng đọc log ngay, nên khẳng định "không lọt địa chỉ" có thể xanh giả (`D-673`) | `qa` ADDR-003 · trước release |
| 7 | Chưa có testplan cho `SAL-006` | `qa` · `W30-4` |
| 8 | DB dev: `kiem-db` đỏ do khách `e2e_loy_*` xoá mềm; `admin` đang bị bắt đổi mật khẩu nên không lấy được token | người hoặc `ops` · trước lần cần cổng cục bộ |
| 9 | Vai trò chỉ có `Orders.Default` mất quyền mở `/TraHang`: cần gán `Orders.Return.View` khi triển khai | `ops` · ghi vào deploy doc ở `dong-wp` |
| 10 | Nợ [`handover-n303`](handover-n303.md) §5: #6, #8 đã đóng; #7 (`OperationCanceledException` khi ngắt request lúc gọi cổng) còn mở; #9 (P2 arch §5.8) chưa kiểm lại; #1…#5, #10, #11 như đã ghi | như đã ghi |

**Chờ người** (không câu nào chặn việc tiếp theo, giữ nguyên từ N303):

| Câu | Khuyến nghị |
|---|---|
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2h`).**

- Lát `2h` theo arch §5.7, §5.8, §6: thứ tự xét vận đơn hoàn, đơn tới `ReturnConfirmed`, nhánh DLQ, job quá hạn sau cờ `Sales:Workers:Enabled`. TC 11, 12, 46, 47, 55 và `shp-002` 32 (vế Sales).
- Xong `2h` thì `docrev` một vòng cho cả `2g` + `2h`, rồi mới `done` hàng `W30-2`.
- `negative-control.ps1` với test integration mất ~4 phút một đột biến: chạy ≤ 2 đột biến mỗi lệnh.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 3 | lát `2g`; bộ lọc + `404`; `disposition` |
| `qa` | 3 | test `2g`; ca bổ sung; `D-673` |
| `fe` | 1 | sinh lại schema |
| `ba` | 1 | đồng bộ SRS |
| `arch` | 1 | đồng bộ arch |
| `decider` | 1 | `D-673` |
| `rev`, `docrev` | 0 | |

`qa` và `fe` mỗi vai một lượt tra mã bằng `grep`/`git diff` thay vì đồ thị (vai tự khai).

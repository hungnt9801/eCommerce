# Handover N303 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2f` (hoàn qua cổng + job đối soát), còn `2g` → `2h`

> Phiên `N303` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 25/12/2026. Mã đo trên CI: `980fcf97` (commit sau đó chỉ là tài liệu và trạng thái chuỗi).

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `1cf6a76b`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5932/5932 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |

Sau lát `2f`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 6056/6056 (+124) |
| `dotnet test test/eCommerce.IntegrationTests --no-build --filter` (Sales, Payment, WebDungDuoc, ShardBaoPhu, PayRefunds) | 128/128 |
| `gh workflow run ci.yml` — run `51715202247`, SHA `980fcf97` | 3/3 job xanh · 27 bước đạt · unit 6056/6056 · integration 1083/1083 (3/3 shard) · DB 25/25 · cổng-kiểm-cổng 91/91 · E2E 173/173 · `openapi-drift` và `e2e-playwright` xanh |
| `check-agent-artifact.ps1 -Kind docreview` (`SAL-006`, vòng 12) | `DOC-OK`, P1 = 0, P2 = 1 (đã sửa sau đó, chưa kiểm lại), P3 = 14 |
| `check-agent-artifact.ps1 -Kind decision` (`D-670`, `D-671`, `D-672`) | đạt cả ba |
| `npm --prefix tools run check:mermaid` | 215 khối, 0 lỗi |

Cổng cục bộ `kiem-tat-ca.ps1` không chạy (nợ DB dev, §5 #1). Cổng đo trên CI.

Commit:

- `471c9457`: phiếu trả và lịch sử đơn mang `CorrelationId` (`D-666`).
- `28dfcc3a`: hai lần hoàn chen nhau vượt trần giao dịch trả `Return:0007` `409` (`D-667`).
- `980fcf97`: lát `2f` — `PrepareAsync`/`ExecuteAsync`/`QueryAsync` của port, `HoanQuaCongAsync`, `ReturnRefundReconcileJob` + worker sau cờ `Sales:Workers:Enabled` (mặc định tắt), metric `sales_refund_unknown_total` (registry 68), mã `Return:0016`. 0 migration, 0 enum DB mới.
- `270d45e7`: đồng bộ `SAL-006`, `SAL-006-arch`, `XC-005`; docreview vòng 12.

Cổng hoàn tiền **tắt** mặc định và chưa có route (lát `2g`).

`decider` và `qa` bắt được hai lỗi trước khi commit, đã sửa: cổng trả phản hồi không có mã bị coi là "từ chối" (hoàn lại lần nữa thì tiền có thể ra hai lần), và khoản treo quá 24 giờ không được đếm khi bước ghi hỏng.

Lát `2f` khoảng 1.020 dòng thêm ở `modules`/`src`/`shared`, vượt trần 600.

Negative control (`tools/agents/negative-control.ps1`, 11/11 đỏ → khôi phục xanh, log đỏ đều là ca kiểm trượt). `W30-4` chép vào testplan.

| Id | Tệp | Đột biến | Lớp lọc |
|---|---|---|---|
| 2f-NC-D666-1 | `OrderReturnService.cs` | lịch sử phiếu ghi chuỗi rỗng | `OrderReturnCorrelationTests` |
| 2f-NC-D666-2 | `OrderReturnService.cs` | bỏ lệnh cắt 64 ký tự | `OrderReturnCorrelationTests.D666_ii` |
| 2f-NC-D667-1 | `OrderReturnAppService.cs` | khối `catch` không bao giờ khớp | `OrderReturnHoanChenNhauTests.D667_i_` |
| 2f-NC-1 | `OrderReturnAppService.cs` | không commit UoW 1 trước khi gọi cổng | `OrderReturnHoanQuaCongTests` |
| 2f-NC-2 | `OrderReturnService.cs` | bỏ chặn gửi lại cùng `attemptNo` | `OrderReturnHoanQuaCongTests` |
| 2f-NC-3 | `PaymentRefundPort.cs` | từ chối không mã thành `Failed` | `PaymentRefundPortQuaCongTests` |
| 2f-NC-4 | `PaymentRefundPort.cs` | cổng ném thành `Failed` | `PaymentRefundPortQuaCongTests` |
| 2f-NC-5 | `OrderReturnService.cs` | trần số lần cổng từ chối không đếm | `OrderReturnHoanQuaCongTests` |
| 2f-NC-6 | `ReturnRefundReconcileJob.cs` | job suy "thất bại" từ lỗi hỏi | `ReturnRefundReconcileJobTests` |
| 2f-NC-7 | `OrderReturnAppService.cs` | hạ quyền hoàn qua cổng | `W302f_quyen_hoan_qua_cong` |
| 2f-NC-8 | `OrderReturnAppService.cs` | kết quả cổng bị huỷ theo request | `W302f_request_bi_huy_luc_goi_cong__app` |

## 2. Chưa xong / cắt giữa

`W30-2` còn 2 lát: `2g` → `2h` (thứ tự bắt buộc, arch §6). Không có tệp sửa dở. Cắt ở điểm xanh sau `2f`.

**Phát hành:** còn chặn bởi nút tạo phiếu của `W30-3` (arch R7), `AQ13` và các nợ ở §5. Bật cờ hoàn qua cổng còn chặn thêm bởi các điều kiện ở [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §5.6.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

Tất cả TẠM CHỐT (DEC), xem lại trước release.

| Mã | Nội dung |
|---|---|
| `D-670` | Hoàn qua cổng: trả về nghĩa là tiền đã ra. `AttemptNo` = lần cuối + 1, gửi lại thì NÉM. Cổng từ chối ⇒ ghi `Failed` rồi NÉM `Return:0016` `409`. Từ chối không có mã ⇒ "chưa rõ". Ghi kết quả hỏng ⇒ `Return:0009` |
| `D-671` | Job hỏi cổng trước rồi mới ghi, mỗi nhịp một lần. Thiếu mã hoàn thì bằng chứng là `PayRefunds:{id}`. Metric có nhãn `result` = `unknown`/`overdue` |
| `D-672` | Đóng `Q8` (nhịp 15 phút, quá 24 giờ cảnh báo và vẫn hỏi) và `Q26` (hết lượt qua cổng chỉ log `Warning`, không DLQ) |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | DB dev: `kiem-db` đỏ do 2 khách `e2e_loy_*` xoá mềm (như [`handover-n299.md`](handover-n299.md) §5 #1); phiên này không chạy lại | người hoặc `ops` · trước lần cần cổng cục bộ xanh |
| 2 | Phản hồi VNPay sai chữ ký hoặc thiếu `HashSecret` đang ra "từ chối", phải thành "chưa rõ" (`DocPhanHoi`, `D-670`) | BA `PAY-001` · trước khi bật cờ hoàn qua cổng |
| 3 | Chưa xác minh với tài liệu VNPay: mã nào chắc chắn chưa trả tiền; mã hoàn có trùng giữa hai lần hoàn một giao dịch không (trùng thì kẹt `Processing`) | người (tài liệu/sandbox) · trước khi bật cờ |
| 4 | Cổng đã trả lời mà port không ghi được `PayRefunds`: dòng giữ `ChoXacNhan`, job trả "chưa rõ" mãi, câu trả lời chỉ còn trong log | `rev` (F5) · trước khi bật cờ |
| 5 | Metric `overdue` không tăng khi cả nhịp của tenant hỏng hoặc bị bỏ vì khoá bận | `rev` (F5) |
| 6 | `OrderReturnDto` chưa có `GatewayRefundEnabled` và chưa có trường cho biết đã hết lượt qua cổng (docreview vòng 12 #2) | `be` · `2g` |
| 7 | Request bị huỷ lúc gọi cổng: dữ liệu ghi đủ nhưng vẫn ném `OperationCanceledException` sau đó, sẽ hiện trong log | `be` · để ý ở `2g` |
| 8 | Test còn thiếu: assert log `[SAL-006-HET-LUOT-CONG]` (`D-672`); `CorrelationId` 100 ký tự trên PostgreSQL thật | `qa` · `W30-4` |
| 9 | Docreview vòng 12: 14 P3 ([`SAL-006-docreview`](../reviews/SAL-006-docreview.md)). P2 (arch §5.8, `D-666`) đã sửa, chưa kiểm lại | `ba` · `2g` |
| 10 | `be` thấy log Host có lỗi DI của `CostEngineWorker` (Pricing) khi chạy tay; chưa đối chứng, ngoài WP-30. E2E trên CI vẫn xanh | `be` Pricing · khi gặp |
| 11 | Nợ còn lại của [`handover-n302.md`](handover-n302.md) §5: #2 (`AQ13`), #4, #6…#11. #3 (`D-666`, `D-667`) đã đóng; #5 thay bằng #9 ở trên | như đã ghi |

**Chờ người** (không câu nào chặn việc tiếp theo, giữ nguyên từ N302):

| Câu | Khuyến nghị |
|---|---|
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2g`).**

- Lát `2g` theo arch §6: controller `v1`, `GetPagedAsync`, `GetHistoryAsync`, ma trận `200/401/403`, `pnpm gen:api`. Action tạo phiếu và hoàn qua cổng phải có `[UnitOfWork(isTransactional: false)]`. Thêm trường DTO ở §5 #6.
- Ca kiểm để dành cho `2g`: `TC-49` (ii, iii), `D-665` (`409` + `Payment:0012`), `D-667` (hai `POST` chen nhau ⇒ `409`).
- DTO đổi thì chạy `tools/kiem-openapi-drift.ps1` trước khi push.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 3 | `D-666`/`D-667`; lát `2f` (Opus); `D-670`/`D-671` (Opus) |
| `qa` | 2 | ca `D-666`/`D-667`; ca lát `2f` |
| `ba` | 2 | đồng bộ SRS, `XC-005`; `D-672` |
| `arch` | 2 | đồng bộ arch; P2 docreview |
| `docrev` | 1 | vòng 12 |
| `decider` | 2 | `D-670`, `D-671`; `D-672` |
| `rev` | 0 | |

`artifacts/agents/canh-bao.jsonl`: 2 cảnh báo, không có tệp ghi ngoài vùng thật. (a) `qa` ghi kèm chú thích trong khoá `artifact` nên hook báo thiếu tệp. (b) `arch` bị báo ghi vào `SAL-006` vì ORCH gọi `ba` và `arch` song song; tệp đó do `ba` sửa trong vùng của `ba`.

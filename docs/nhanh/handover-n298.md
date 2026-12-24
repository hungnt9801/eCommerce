# Handover N298 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2a` (trục tiền hoàn + migration), còn `2b`…`2h`

> Phiên `N298` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 24/12/2026. Code: `764027ef`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `82d4cade`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5629/5629 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Sau lát `2a`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests --no-build` | 5680/5680 (+51) |
| `pwsh -File tools/kiem-e2e.ps1` (vai `ops`, cục bộ) | 168/168, exit 0 |
| `gh workflow run ci.yml --ref feat/gd3-wp30-rma` — run `51490766847`, SHA `764027ef` | 3/3 job xanh · unit 5680/5680 · integration 989/989 (3/3 shard) · DB 25/25 · 27 bước đạt · bước 16 đạt 2/2 story (2/6 lượt vượt 25 ms) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` · `npm --prefix tools run check:mermaid` | PASS · 215 khối, 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

**`kiem-tat-ca.ps1` cục bộ không đạt** (exit 1): unit xanh, rồi Docker Desktop của máy dev ngừng phản hồi ở bước integration (cả 3 shard, lỗi trong `Docker.DotNet`). Run CI ở trên thay cho phép đo này.

Lát `2a` — theo [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §6, trạng thái chi tiết ở SRS §36:

- Migration duy nhất của WP (§3).
- Trục tiền hoàn chạy với nút hoàn tay đang có; đóng phiếu khi tiền chưa ngã ngũ ném `Return:0012`.
- `SAL-003` CR-2 và CR-3; mã lỗi + map Host; 3 quyền và 4 Setting (mới khai, chưa nơi nào đọc). Không dời gì sang `2b`.
- Sửa hai lỗi có sẵn ở `HEAD` mà `qa` phát hiện: tạo phiếu qua app service luôn hỏng (`EntityNotFoundException`); phiếu thứ hai trong ngày trùng số (`23505`).
- Số tiền hoàn tay được làm tròn theo loại tiền trước khi so trần và ghi.
- Diff sản phẩm +458/−31 (không tính migration và test), dưới trần 600.

Negative control (`tools/agents/negative-control.ps1`, 6/6 đỏ → khôi phục xanh, log đỏ có `[FAIL]`, 0 `error CS`). `W30-4` chép vào testplan:

| Id | Tệp (`modules/Sales/eCommerce.Sales.Domain/`) | Đột biến | Số ca đỏ |
|---|---|---|---|
| NC-1 | `OrderReturn.cs` | bỏ guard đóng khi tiền chưa ngã ngũ | 5 |
| NC-2 | `OrderReturn.cs` | trần hoàn không cộng dồn | 3 |
| NC-4 | `OrderReturn.cs` | bỏ guard từ chối/huỷ khi đã có tiền ra | 2 |
| NC-3 | `OrderReturnService.cs` | huỷ phiếu không kiểm lệch trạng thái đơn | 2 |
| M1 | `OrderReturn.cs` | bỏ làm tròn tiền hoàn | 3 |
| M3 | `OrderReturnService.cs` | đánh số phiếu bỏ qua phiếu đã huỷ | 1 |

Lệnh test của cả sáu: `dotnet test test/eCommerce.Tests --filter 'FullyQualifiedName~OrderReturnTienHoanTests|FullyQualifiedName~OrderReturnTests'`.

## 2. Chưa xong / cắt giữa

`W30-2` còn 7 lát: `2b` → `2c` → `2d` → `2e` → `2f` → `2g` → `2h` (thứ tự bắt buộc, arch §6). Không có tệp sửa dở. Cắt ở điểm xanh sau `2a`.

**Không phát hành** trước khi hết `2e`: hoàn tay chưa đòi chứng từ và chưa sinh dòng `OrdRefunds`.

## 3. Migration đã áp

`20261223233950_Added_Sales_ReturnRefunds` — trên DB dev qua `DbMigrator`; `__EFMigrationsHistory` 74 → 75; 4 unique index của `OrdRefunds` có `indnullsnotdistinct = t`.

`pg_dump` trước khi áp: `artifacts/pg-dump/N298-W30-2.dump` (4.201.732 byte). DB dev lúc đó có 0 phiếu trả; backfill kiểm trên một DB nháp khôi phục từ dump (đã xoá).

## 4. Quyết định mới

Không có `D-xx` mới. Một lựa chọn kỹ thuật của `be`, ghi ở SRS §36: tiền hoàn tay có phần lẻ thì **làm tròn** (không ném), làm tròn ra 0 thì ném `Sales:0010`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Docker Desktop trên máy dev treo** từ trước 08:50 ngày 24/12 (`docker version` không trả lời). Cần khởi động lại bằng tay; sau đó xem `docker ps -a` và xoá container Testcontainers còn sót | người · trước phiên sau |
| 2 | DB dev: `kiem-db` mục ①c đỏ (`CusCustomers` có 2 dòng xoá mềm, 0 dòng mồ côi), đo trước lượt cổng. Chưa xác định nguồn; CI trên DB sạch đạt 25/25. Lát này không sửa mã khách hàng | ORCH · phiên sau, khi có Docker |
| 3 | Phiếu còn mở tạo trước migration mà đã hoàn đủ, hoặc Σ tiền hoàn = 0, được backfill thành `Pending` và không đóng được tới khi `2e` có "chốt tiền hoàn" | `ops` đếm trên dữ liệu thật cùng `AQ7` · trước release |
| 4 | Phiếu tạo trước `2b` có hai cột phân bổ `NULL` ⇒ guard của `2d`/`2e` sẽ coi là "phiếu cũ sai tiền" | `be` · `2b` |
| 5 | Hai đơn khác nhau tạo phiếu cùng lúc có thể giành một số phiếu (unique chặn, người dùng bấm lại) | `be` · `2b` (N7) |
| 6 | Ba bộ sinh số ở `Pos` cũng đua được giữa hai máy (chỉ ghi nhận, không sửa) | như nợ đã ghi trong code `RetailBill` |
| 7 | `tools/kiem-e2e.ps1` không có ca hoàn tiền rồi đóng phiếu; đường này phủ bằng integration (`SalesOrderReturnHostTests`) | `qa` · `W30-4` |
| 8 | Nợ còn lại của [`handover-n297.md`](handover-n297.md) §5 (#2–#6, #8) | như đã ghi |

**Chờ người:**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Khởi động lại Docker Desktop trên máy dev | **Khởi động lại rồi chạy tiếp chuỗi** | lấy bằng chứng integration trên CI Linux | khởi động lại rồi chạy `/chay-phien-code chuoi=gd3-3`; không cần trả lời |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2b`).**

- Lát `2b` theo arch §6: F18 (hàm thuần + hai cột phân bổ), F19, F7, khoá giữ tới hết UoW, `Return:0002`, N7, N8, 1 metric; N1 (`D-652`); N2 (`D-653`) **commit riêng**.
- `Dong_tra__tinh_tien_hoan…` đỏ có chủ đích ở `2b` (công thức tiền mới). `tools/kiem-e2e.ps1` không phải sửa.
- Vai `be` không ghi được `test/**` và `tools/*.ps1`: `be` để patch test nháp, `qa` áp; vai cũng bị hook chặn `git apply`, nên `qa` áp bằng công cụ sửa tệp.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đẩy lên `origin` cuối phiên (SHA: `git log -1`; mã đo trên CI là `764027ef`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 2 | lát `2a`; sửa hai lỗi tạo phiếu + làm tròn. Lượt đầu chạy `dotnet build-server shutdown` khi dọn bản sao tạm (tắt mọi build server của máy; tự bật lại ở lần build sau) |
| `qa` | 2 | phản biện + áp patch, thêm ca integration; thêm ca cho chỗ `be` sửa |
| `ops` | 1 | `tools/kiem-e2e.ps1` |
| `ba` · `arch` · `docrev` · `decider` · `fe` · `rev` | 0 | |

`artifacts/agents/canh-bao.jsonl` không có dòng mới ngày 24/12.

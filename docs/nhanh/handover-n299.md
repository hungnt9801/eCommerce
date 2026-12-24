# Handover N299 — chuỗi `gd3-3` / hàng `W30-2` — xong lát `2b` (tạo phiếu trả đúng), còn `2c`…`2h`

> Phiên `N299` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 24/12/2026. Code đo trên CI: `09fcb784`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `4d0efd09`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5680/5680 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Sau lát `2b`:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `pwsh -File tools/kiem-tat-ca.ps1` (cục bộ) | **exit 1** ở bước 14 `kiem-db` (24/25, xem §5 #1). Bước 1–13 đạt, unit 5740/5740. Bước 15 không chạy |
| `gh workflow run ci.yml` — run `51607637364`, SHA `09fcb784` | 3/3 job xanh · 27 bước đạt · unit 5740/5740 · integration 1005/1005 (3/3 shard) · DB 25/25 · ca tự kiểm cổng 91/91 · `kiem-e2e` 168/168 · so ảnh 92 passed |
| `dotnet build` riêng commit lõi `25bfc883` (worktree tạm) | exit 0 · 0 error, 7 warning |
| `check-agent-artifact.ps1 -Kind docreview` (`SAL-006`, vòng 8) | exit 0 · `DOC-OK`, P1 = 0, P2 = 2, P3 = 6 |

Run đầu (`51603888572`, `28e70ded`) đỏ riêng job `openapi-drift`: `openapi.v1.json` và `schema.d.ts` chưa sinh lại sau khi DTO thêm `alreadyExists`. Sửa ở `09fcb784` (chỉ thêm một trường tuỳ chọn). Cổng cục bộ không bắt được loại lệch này.

Lát `2b` theo [`SAL-006-arch`](../features/sales/SAL-006-arch.md) §6, chi tiết ở SRS §36:

- `25bfc883`: công thức tiền hoàn là hàm thuần (`ReturnRefundCalculator`, ghi hai cột phân bổ), kiểm "đã giao" và cửa sổ đổi trả, so nội dung khoá chống trùng, khoá theo đơn và theo phiếu giữ tới hết UoW, `Return:0002`, thử lại một lần khi trùng số phiếu, giữ người yêu cầu ban đầu, 1 metric, N1 (`D-652`).
- `25bfc883` cũng sửa một lỗi có sẵn: màn `/TraHang` bắt `BusinessException` mà không rollback nên phần ghi dở vẫn được commit.
- `e6d839dd`: N2 (`D-653`) — đơn đã giao phải trả qua phiếu trả. **Riêng một commit để lùi được.**
- `28e70ded`: đồng bộ `sal-006`, `sal-003`, `XC-005`.
- Diff sản phẩm: lõi +577/−185, N2 +69/−47.

Negative control (`tools/agents/negative-control.ps1`, 7/7 đỏ → khôi phục xanh; log đỏ là ca test hỏng thật, 0 `error CS`). `W30-4` chép vào testplan. Tiền tố tệp: `modules/Sales/eCommerce.Sales.Domain/` (M5: `…Sales.Application/`).

| Id | Tệp | Đột biến | Lớp/ca lọc | Số ca đỏ |
|---|---|---|---|---|
| M1 | `OrderReturnService.cs` | cửa sổ đổi trả nhân 9999 | `OrderReturnTaoPhieuTests.TC02_TC44`, `.Cua_so_theo_setting` | 3 |
| M2 | `OrderReturnService.cs` | bỏ so `PayloadHash` | `.TC10`, `.Phieu_bam_cong_thuc_cu` | 5 |
| M3 | `OrderReturnService.cs` | nhả khoá trước khi hết UoW | `.Duyet__khoa_giu_toi_het_UoW` | 2 |
| M4 | `OrderReturn.cs` | bỏ phân bổ giảm giá cấp đơn | `.TC40_vii_viii` | 1 |
| M5 | `DonHangAppService.cs` | bỏ chặn trả một phần (N2) | `DonHangTraHangCuHostTests.TC48_i_ii` | 2 |
| M7 | `OrderReturnService.cs` | bỏ khoá theo phiếu | `SalesOrderReturnHostTests.TC08_i_` | 1 |
| M8 | `OrderReturn.cs` | bỏ guard trạng thái của `Duyet` | `SalesOrderReturnHostTests.TC08_i_` | 1 |

## 2. Chưa xong / cắt giữa

`W30-2` còn 6 lát: `2c` → `2d` → `2e` → `2f` → `2g` → `2h` (thứ tự bắt buộc, arch §6). Không có tệp sửa dở. Cắt ở điểm xanh sau `2b`.

**Không phát hành** trước khi hết `2e`. Commit N2 (`e6d839dd`) không vào `main` hay bản phát hành nào còn thiếu nút tạo phiếu của `W30-3` (arch R7).

## 3. Migration đã áp

Không có. `2b` dùng cột của migration lát `2a`.

## 4. Quyết định mới

Không có `D-xx` mới.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | DB dev: `kiem-db` ①c đỏ do 2 khách `e2e_loy_45c051be*` xoá mềm, sinh bởi spec Playwright `10-diem-thuong` chạy trên DB dev ngày 23/12 (13:55 UTC). `D-506` cố ý chỉ xoá mềm, còn ①c đòi `xoaMem = 0`. Phiên này không xoá dòng nào. DB sạch trên CI đạt 25/25 | người (xoá 2 dòng) hoặc `ops` (E2E dùng DB riêng) · trước lần cần cổng cục bộ xanh |
| 2 | Docreview vòng 8, P2: BR-SAL-006-016, ADR-12 và F7 của `sal-006` còn ghi "không lấy khoá" (làm theo sẽ khoá lồng, ra `Lock:0001`); F18/F19 còn ghi là chưa sửa | `ba` · trước lát `2c` |
| 3 | Docreview vòng 8, P2: `sal-003` §3.2 và khoảng 9 dòng khác còn ghi CR-3 "chờ người ký, chưa có code" | `ba` · trước lát `2c` |
| 4 | Docreview vòng 8, 6 mục P3 (ở [`SAL-006-docreview`](../reviews/SAL-006-docreview.md)) | `ba` · `W30-4` |
| 5 | Khoá theo phiếu giữ tới hết UoW: hai thao tác trên cùng phiếu trong một UoW sẽ chờ 30 giây rồi ra `Lock:0001` | `be` · lưu ý khi làm `2c`–`2h` |
| 6 | Test chưa bắt được thứ tự "giành khoá rồi mới đọc"; ca TC-08 khác trục gọi hoàn tiền trên phiếu `Requested`, phải dựng lại khi `2e` thêm guard | `qa` · `2e`, `W30-4` |
| 7 | 5 container Testcontainers ở trạng thái `Created` còn sót (không chạy) | người · khi tiện |
| 8 | `pnpm build` cục bộ hỏng `EPERM` symlink ở `.next/standalone` (đã biết, `D-335`); CI Linux đạt | như đã ghi |
| 9 | Nợ còn lại của [`handover-n298.md`](handover-n298.md) §5 (#3, #6, #7, #8). #5 (trùng số phiếu) đã xử lý ở `2b`; #4 (phiếu tạo trước `2b` có cột phân bổ `NULL`) giữ cho `2d`/`2e` | như đã ghi |

**Chờ người:** không có câu nào chặn việc tiếp theo.

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-30 → mở lại WP-30 (`W30-2`, lát `2c`).**

- Trước `2c`: `ba` trả nợ §5 #2, #3.
- Lát `2c` theo arch §6: §3.2, §5.3, N6, quyền `Return.Receive`, `LastReceiptRevision` vào DTO, màn MVC gửi `receiptRevision`. `tools/kiem-e2e.ps1` **phải sửa** cùng lát (vai `ops`, arch §6 hàng `2c`).
- DTO đổi ⇒ build Host rồi chạy `tools/kiem-openapi-drift.ps1` trước khi push (vai `fe` giữ `packages/api-client`).
- Vai `be` không ghi được `test/**`: `be` để patch nháp, `qa` áp.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`; mã đo trên CI là `09fcb784`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `be` | 1 (Opus, theo `feature-pipeline` §5.5) | lát `2b` + N1 + N2 |
| `qa` | 2 | áp patch test; thêm TC-08 (i) |
| `ba` | 2 | đồng bộ 3 tài liệu |
| `docrev` | 1 | vòng 8 |
| `fe` | 1 | sinh lại hợp đồng OpenAPI |
| `arch` · `decider` · `rev` · `ops` | 0 | |

`artifacts/agents/canh-bao.jsonl` ngày 24/12: 1 dòng (`qa` lượt bổ sung thiếu khoá JSON `brCovered`, `brTotal`); 0 tệp ghi ngoài vùng.

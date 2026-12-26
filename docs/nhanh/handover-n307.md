# Handover N307 — chuỗi `gd3-3` / hàng `W30-4` — QA và review `SAL-006`

> Phiên `N307` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 26/12/2026. Mã đo trên CI: `39be444f`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `978357aa`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6162/6162 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |

Cuối phiên:

| Lệnh | Kết quả |
|---|---|
| `gh workflow run ci.yml` — run `51872943751`, SHA `39be444f` | 3/3 job xanh · unit 6186/6186 (+24) · integration 1143/1143 (3/3 shard, 0 skip) · mermaid 215/0 · Playwright 53 passed · visual 94 passed · E2E 173/173 |
| `check-agent-artifact.ps1 -Kind testplan` (G4) | exit 0, 23/23 `BR-` |
| `check-agent-artifact.ps1 -Kind review` (G5) | exit 0, `VERDICT: PASS`, P1 = 0 |
| `check-agent-artifact.ps1 -Kind decision` | exit 0 |
| hook · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | 49/49 · exit 0 |
| `pwsh -File tools/kiem-tat-ca.ps1` (cục bộ) | **exit 1** ở bước 4: integration 1142 đạt, 1 đỏ (`ShippingHubCodHostTests.TC51_p95`, ngưỡng thời gian). Chạy riêng ca đó: đạt. WP-30 không đổi `modules/ShippingHub`. Các bước sau bước 4 lấy từ CI |
| `pnpm build` (Windows) | exit 1 ở bước standalone, `EPERM symlink` (`D-335`) |

Việc làm:

- [`SAL-006-testplan`](../tests/SAL-006-testplan.md): 23 BR có test; negative control đỏ → khôi phục xanh (`4x-NC-1`…`15`, `NC-FE-1`, `NC-W30-4a`…`4e`, `NC-58`, `NC-59a`, `NC-59b`, `NC-kep`, `NC-60v`, `NC-60-fe`), chép bảng của N305 và N306.
- E2E mới `12-phieu-tra.spec.ts`: lần đầu bấm thử luồng phiếu trả trên trình duyệt với host thật. Route `/order/returns` vào axe và ma trận.
- Sửa `Select` dùng chung (`a6b91655`): danh sách mở ngoài khung nhìn, người dùng chuột không chọn được. Lỗi có từ `WP-44`, chạm mọi `Select` của Web Admin.
- Review 3 lát + vòng 2 ([`SAL-006-review`](../reviews/SAL-006-review.md)): 3 P2, sửa cả ba ở `f460564e` — chặn hoàn tiền phiếu chưa duyệt (`D-681`), kiểm kho nhận khi tạo và duyệt (`D-682`), màn hiện lỗi nghiệp vụ thay cho câu chung tiếng Anh.
- SRS và arch đồng bộ, docreview vòng 15 (SRS) và vòng 5 (arch) `DOC-OK`, 0 P1; các P2 về nhãn đã dọn ở `79dd7ff2`.

## 2. Chưa xong / cắt giữa

Hàng `W30-4` không còn việc dở. Không có tệp sửa dở, không stash.

## 3. Migration đã áp

Không có. `qa` dùng DB nháp `ecommerce_e2e_rt`, `ecommerce_e2e_rt4`, `ecommerce_e2e_rt5` (còn trong container, xoá được); DB dev `ecommerce` không đụng.

## 4. Quyết định mới

`TẠM CHỐT (DEC)`, `reviewBefore = release`:

| Mã | Nội dung |
|---|---|
| `D-681` | Không hoàn tiền (tay và qua cổng) cho phiếu còn `Requested`, bất kể `Returns.RequireGoodsReceipt`; chốt tiền hoàn không đổi |
| `D-682` | (a) Kiểm kho nhận lúc tạo và duyệt phiếu, `Inventory:0002`; (b) nợ trước release: API kích hoạt lại kho |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | API kích hoạt lại kho (`D-682` (b), SRS §15.3 #14); `ops` đếm phiếu trỏ kho đã ngừng | `be`, `ops` · trước release |
| 2 | Hướng dẫn triển khai: dừng bản ứng dụng cũ trước migration (review a2); cờ `Sales:Workers:Enabled` mặc định tắt (b4) | `ops` · `dong-wp` |
| 3 | P3 review còn lại: trùng số phiếu chỉ thử lại một lần (a3), job quá hạn không log (b2), `GetListAsync(orderId)` tải dư (b3) | `be` · khi tiện |
| 4 | P3 review còn lại: ô tiền hoàn chỉ số nguyên (c3), E2E để lại `AbpPermissionGrants` (c4), câu lỗi khi duyệt không nhắc hạn đổi trả (v2-1) | `fe`, `qa` · trước release (v2-1 cùng nợ #1) |
| 5 | Chưa có ảnh chuẩn cho `/order/returns`; route chi tiết phiếu chưa vào axe, ma trận, ảnh (cần fixture phiếu trả) | `qa` · trước release |
| 6 | `sinh-anh-linux.ps1` / image `u52` mất `WorkingDir`; `kiem-ngan-sach-bundle.ps1` chưa quét route phiếu trả | `ops` · `dong-wp` |
| 7 | Fixture visual `#17` tạo thêm hoá đơn mỗi lần worker khởi động lại | `qa` |
| 8 | `TC51_p95` (OTP của ShippingHub) đỏ khi chạy cả bộ integration trên máy dev, đạt khi chạy riêng và trên CI | theo dõi |
| 9 | `Popover.css` cũng dùng `--z-dropdown` qua portal, có thể nằm dưới hộp thoại (chưa đo); danh sách `Select` dài không có dấu hiệu còn mục | `ds` |
| 10 | Nợ [`handover-n306`](handover-n306.md) §5 còn lại: #1, #2 (server chưa từ chối mã lý do ngoài danh mục; DTO thiếu `requireGoodsReceipt`), #9 (gán `Return.*` khi triển khai), #10, P3 docreview | như đã ghi |
| 11 | Diff WP-30 vượt xa trần PR 600 dòng (khoảng 8.700 dòng mã sản phẩm), review chia 3 lát; chuỗi mở PR xếp chồng cuối chuỗi | người, khi review |

**Chờ người** (không câu nào chặn việc tiếp theo):

| Câu | Khuyến nghị |
|---|---|
| `D-681` thêm điều kiện vào bảng §3.3 đã ký ở `D-658` | xác nhận khi duyệt lô: giữ, vì chỉ siết thêm trước khi tiền ra |
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-30 / `W30-4` → mở hàng kế của chuỗi `gd3-3` (`W30-4b`).**

- Hàng kế lấy bằng `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 next`.
- `W30-4b`: hiệu năng bảng 1000 dòng cho bước 16 (`D-660`); sau đó `W30-5` đóng WP (nợ #2, #6 ở trên).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `qa` | 4 | .NET + testplan; FE + E2E; áp patch test; negative control + E2E |
| `rev` | 4 | lát a, b, c; vòng 2 |
| `fe` | 2 | `Select`; câu lỗi |
| `be` | 1 | `D-681`, `D-682`, màn MVC |
| `ba` | 2 | SRS |
| `arch` | 2 | arch |
| `docrev` | 1 | SRS và arch, cả hai `DOC-OK` |
| `decider` | 1 | `D-681`, `D-682` |

Cảnh báo ngoài vùng: 2, đều là báo giả vì ORCH gọi `ba` và `arch` song song (mỗi vai thấy tệp của vai kia). Đã đối chiếu diff, không `git restore`.

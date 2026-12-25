# Handover N306 — chuỗi `gd3-3` / hàng `W30-3` — màn phiếu trả trên Web Admin

> Phiên `N306` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 25–26/12/2026. Mã đo trên CI: `824b24a0`.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, trên `4647875f`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6154/6154 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |

Cuối phiên:

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning (0 warning mới) |
| `dotnet test test/eCommerce.Tests` | 6162/6162 (+8) |
| `dotnet test test/eCommerce.IntegrationTests` lọc `SalesOrderReturnHost` | 123/123 |
| `pnpm test` trong `apps/admin-web` | 567/567 |
| `pnpm lint` · `pnpm typecheck` · `pnpm check:i18n` | 0 (1 warning có sẵn ở spec e2e) · 0 · vi = en |
| `pnpm build` (Windows) | exit 1 ở bước standalone, `EPERM symlink` (`D-335`); đo trên CI Linux |
| Visual route trong container Linux, DB mới, sau E2E | 92 passed, 0 failed, 0 skipped |
| `kiem-link-tai-lieu.ps1` · hook | PASS · 49/49 |
| `gh workflow run ci.yml` — run `51831902888`, SHA `824b24a0` | 3/3 job xanh · 27/27 bước · unit 6162/6162 · integration 1134/1134 (3/3 shard, 0 skip) · mermaid 215/0 · DB 25/25 · cổng-kiểm-cổng 91/91 · E2E 173/173 · visual 92 passed |

Màn đã làm (arch §7):

- Danh sách `/{business}/order/returns`, chi tiết `/{business}/order/returns/[id]`, mục menu "Phiếu trả hàng" (`4672fdf3`).
- Duyệt, từ chối, huỷ, nhận hàng, đóng, hoàn tay, chốt tiền hoàn, hoàn qua cổng (`4e93b9af`).
- Khối "Phiếu trả" và nút tạo phiếu ở chi tiết đơn (`245e9e43`) — điều kiện phát hành ở arch R7.
- Số đơn, ngày tạo, tên kho, trạng thái thu tiền, danh mục lý do, chọn kho theo `D-678`…`D-680` (`2ace0bac`).

Sửa lỗi backend tìm thấy khi làm FE (`54bc6832`): phiếu đã bị job quá hạn đánh dấu `NotReturned` vẫn nhận được hàng và ghi kho, trái `SAL-006` §3.2 #5. Nay `NhanHang` NÉM `Sales:0010`.

Negative control (`tools/agents/negative-control.ps1`, 7/7 đỏ → khôi phục xanh, log đỏ là ca kiểm trượt). `W30-4` chép vào testplan `SAL-006`.

| Id | Tệp | Đột biến | Kết quả đỏ |
|---|---|---|---|
| 3x-NC-1 | `OrderReturn.cs` | bỏ guard hàng hấp thụ | 4/4 ca `Hang_hap_thu` |
| 3x-NC-2 | `OrderReturnAppService.cs` | bỏ gán số đơn vào DTO | 4/4 ca `OrderReturnSoDonNgayTao` |
| 3b-NC-1 | `lib/order-return-actions.ts` | `attemptNo` lệch một | 3 ca |
| 3b-NC-2 | `lib/order-return-actions.ts` | `receiptRevision` không tăng | 2 ca |
| 3b-NC-3 | `lib/order-return-actions.ts` | bỏ điều kiện hàng về của nút chốt tiền (`D-676`) | 7 ca |
| 3b-NC-4 | `lib/order-return-actions.ts` | mọi 2xx coi là xong | 1 ca |
| 3b-NC-5 | `lib/order-return-actions.ts` | bỏ điều kiện hết lượt qua cổng | 2 ca |

Tài liệu: SRS và arch `SAL-006` đồng bộ (`6fabfc16`), docreview vòng 14 (SRS) và vòng 4 (arch) đều `DOC-OK`, 0 P1, 0 P2.

## 2. Chưa xong / cắt giữa

Hàng `W30-3` không còn việc dở. Không có tệp sửa dở, không stash.

## 3. Migration đã áp

Không có. Phiên này tạo lại DB nháp `ecommerce_u52` để chụp ảnh chuẩn (N231); DB dev `ecommerce` không đụng.

## 4. Quyết định mới

Tất cả `TẠM CHỐT (DEC)`, `reviewBefore = release`:

| Mã | Nội dung |
|---|---|
| `D-676` | Nút "Chốt tiền hoàn" trên Web Admin chỉ hiện khi hàng `Received`/`Waived`, hẹp hơn API có chủ ý |
| `D-677` | "Đã hoàn một phần" so `refundedAmount` với `refundProposedAmount` |
| `D-678` | Danh mục 5 mã lý do trả; `KHAC` bắt buộc mô tả; mã của sàn giữ nguyên |
| `D-679` | Form tạo phiếu lấy kho từ `/api/app/warehouse`, không nới quyền |
| `D-680` | DTO thêm `OrderNumber`, `CreationTime`; màn cảnh báo đơn chưa ghi nhận đã thu |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Server chưa từ chối mã lý do ngoài danh mục và `KHAC` thiếu mô tả (SRS §15.3 #11) | `be` · trước release |
| 2 | DTO không có `requireGoodsReceipt` (SRS §15.3 #12); không báo sớm hạn đổi trả (#13) | `be` · #12 trước release, #13 sau |
| 3 | Chưa có test component: chống bấm lặp, giữ/đóng form, tải lại sau `409`/`502`/mất mạng; chưa có ca vai không có quyền xem kho (`D-679`) | `qa` · `W30-4` |
| 4 | Chưa bấm thử luồng phiếu trả trên trình duyệt với host thật; mới render ở trạng thái rỗng (ảnh `07-order-detail`); E2E chưa có ca phiếu trả | `qa` · `W30-4` |
| 5 | Route `/order/returns` chưa vào danh sách axe, ma trận, ảnh chuẩn; `kiem-ngan-sach-bundle.ps1` chưa quét | `qa`, `ops` · `W30-4` |
| 6 | Fixture visual `#17` tạo thêm hoá đơn mỗi lần worker khởi động lại sau một ca đỏ ⇒ ảnh đỏ giả | `qa` |
| 7 | Image `ecommerce-sinh-anh-linux:u52` mất `WorkingDir`, `sinh-anh-linux.ps1 -CheDo ChuanBi` đỏ ở bước giải nén (phiên này tạo `/work` bằng tay) | `ops` |
| 8 | Ảnh `07-order-detail` mới gồm cả tab "Vận đơn" (WP-20, `D-424`), trước đó lệch dưới ngưỡng `0.001` | ghi nhận |
| 9 | `ops` khi triển khai: gán `Return.*` (arch R11) và cân nhắc `Inventory.Default` cho vai tạo phiếu; quyền này còn cho một thao tác ghi ở đối soát | `ops` · `dong-wp` |
| 10 | `TraHangController` (màn MVC) còn đọc số đơn từng phiếu (N+1) | `be` · khi tiện |
| 11 | Diff sản phẩm của hàng khoảng 2.500 dòng, vượt trần PR 600; chuỗi mở PR xếp chồng cuối chuỗi | người, khi review |
| 12 | P3 còn lại của docreview (SRS 18, arch 2) | `ba`/`arch` · `W30-4` |
| 13 | Nợ [`handover-n305`](handover-n305.md) §5: #2, #3, #4, #5, #7, #8, #9 còn; #1 (link "Trả hàng" màn MVC không xét `Return.View`) chưa làm; #6 ghi ở #9 | như đã ghi |

**Chờ người** (không câu nào chặn việc tiếp theo, giữ nguyên từ N303):

| Câu | Khuyến nghị |
|---|---|
| `AQ13` — đơn có hai giao dịch đã thu thì hoàn vào giao dịch nào? | kế toán chọn giao dịch gốc, port kiểm giao dịch thuộc đơn |
| Thuế trong `OrderReturnedEto` khi chốt tiền hoàn thiếu (kế toán) | giữ nghĩa "thuế của hàng trả", ghi rõ cho bên nhận |
| Chỉ giữ số chứng từ, không lưu tệp (`D-669`, kế toán xác nhận) | đủ cho WP-30 |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-30 / `W30-3` → mở hàng kế của chuỗi `gd3-3` (`W30-4`, QA).**

- Hàng kế lấy bằng `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 next`.
- `W30-4`: testplan `SAL-006`, chép bảng negative control của N305 và N306, làm nợ #3, #4, #5 ở trên.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đã đẩy lên `origin` (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `fe` | 4 | lát 3a, 3b, 3c, `D-678`…`D-680` |
| `be` | 2 | guard `NotReturned`; hai trường DTO |
| `qa` | 3 | test guard; test DTO; 27 ảnh chuẩn |
| `decider` | 1 | `D-676`…`D-680` |
| `ba` | 1 | SRS |
| `arch` | 1 | arch §7, R7, R11 |
| `docrev` | 1 | SRS và arch, cả hai `DOC-OK` |
| `rev` | 0 | review cả WP ở `W30-4` |

Cảnh báo hàng rào trong phiên: 2. Một `qa` ghi chú thích vào khoá `artifact`. Một `be` sinh `openapi.v1.json` và `schema.d.ts` ngoài vùng ⇒ ORCH đã `git restore` hai tệp, `fe` sinh lại.

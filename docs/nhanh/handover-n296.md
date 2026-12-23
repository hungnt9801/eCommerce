# Handover N296 — chuỗi `gd3-3` / hàng `W30-1` — tài liệu WP-30 xong, chờ người ký G2

> Phiên `N296` · WP-30 (`SAL-006` RMA đơn giao vận) · hàng `W30-1` (loại `code`, F0–F2b) · nhánh `feat/gd3-wp30-rma` cắt từ
> `origin/tich-hop/gd3-3` (`c097dfbf`) · ngày 23/12/2026. 0 tệp `.cs`, 0 migration, 0 dòng code.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `c097dfbf`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 5629/5629 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |

Đo lại lúc đóng: hook 49/49 · `check:mermaid` 215 khối, 0 lỗi · `check-agent-artifact.ps1 -Kind decision` đạt ·
`probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` exit 0 · link đạt. Không đo lại build/test: 0 tệp `.cs` đổi.

| Việc | Kết quả |
|---|---|
| `SAL-003` CR-2 (theo `D-609`, Q17 = (a)) | miễn trục Reconciliation khỏi guard chéo trục; `Delivered` + `ReturnRejected` ⇒ "Thành công" |
| `SAL-003` CR-3 | hai cạnh về `Open` khi huỷ phiếu; hai API cũ ném `Order:0010` (`D-652`) |
| Nợ `SAL-003-Q8` (`D-633`) | đã trả: `check-feature-doc.ps1 -WP14` exit 0 |
| [`SAL-006-arch`](../features/sales/SAL-006-arch.md) vòng 4 | 8 lát `W30-2a`…`W30-2h`, migration duy nhất ở `2a`; DDL + backfill dựng thử trên PostgreSQL 17 trong `BEGIN…ROLLBACK` (DB dev có 0 phiếu trả) |
| [SRS `SAL-006`](../features/sales/sal-006-tra-hang-rma-hoan-tien.md) v1.8 → v1.12 | phần đổi ở §15.4; `check-feature-doc.ps1 -WP14` exit 0 |
| DOCREV | [SRS](../reviews/SAL-006-docreview.md) vòng 7, [arch](../reviews/SAL-006-arch-docreview.md) vòng 2, [CR `SAL-003`](../reviews/SAL-003-cr3-docreview.md) vòng 2: cả ba `DOC-OK`, 0 P1 0 P2. Sau DOCREV còn một commit sửa chữ (`19c24210`) chưa qua DOCREV |

## 2. Chưa xong / cắt giữa

`W30-1` để trạng thái **⛔ bị chặn**: F0–F2b đã xong, thiếu **G2** của người (`SAL-006` là mã đỏ cứng, DEC không tạm duyệt).
Hàng 👤 mới `W30-n` giữ việc ký; `W30-2` phụ thuộc cả `W30-1` và `W30-n`. Không lát `W30-2` nào được chạy.

Cổng `probe -CheDo Code -WP WP-30` **vẫn xanh** vì đọc dòng đồng bộ chữ ký ngày 22/12 (`D-623`). Chữ ký đó không phủ phần SRS đã đổi
ở phiên này, và cổng máy không phát hiện được việc này. Thứ chặn code là phụ thuộc `W30-n` trong bảng phiên.

## 3. Migration đã áp

Không có (WP phần này thuần tài liệu).

## 4. Quyết định mới

| `D-xx` | Nội dung | Trạng thái |
|---|---|---|
| `D-650` | khoá phân tán theo đơn (BR-SAL-003-019) không làm ở WP-30, ghi nợ `SAL-003-Q9` | TẠM CHỐT (DEC) |
| `D-651` | `ShipmentReturnedEto` đưa đơn tới `ReturnConfirmed`; không có đường ⇒ DLQ | TẠM CHỐT (DEC) |
| `D-652` | `RequestReturnAsync`/`ApproveReturnAsync` luôn ném `Order:0010` | TẠM CHỐT (DEC) |
| `D-653` | chặn đường trả hàng cũ cho đơn đã giao | chuyển người (`AQ10`) |
| `D-654` | `Sales:0010` ⇒ 409, `Sales:0011` ⇒ 400 | TẠM CHỐT (DEC) |
| `D-655` | §3 trục 1 của `SAL-003` lệch code (9 và 18 giá trị), ghi nợ `SAL-003-Q11` | TẠM CHỐT (DEC) |
| `D-656` | phiếu quá hạn gửi hàng chỉ huỷ được | TẠM CHỐT (DEC) |
| `D-657` | đủ 3 lần cổng từ chối vẫn hoàn tay được; còn khoản chưa rõ thì cấm cả hai | TẠM CHỐT (DEC) |

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `tools/kiem-e2e.ps1` phải sửa ở lát `2a`, `2c`, `2e` (arch §6). `be` không có vùng ghi tệp này ⇒ ORCH gọi `ops` cùng lát, nếu không cổng đỏ | ORCH · `W30-2` |
| 2 | `SAL-006-AQ13` (chưa ghi vào tài liệu): có đặt `Sales:Workers:Enabled = true` trong `appsettings.Development.json` theo `D-534` không; khuyến nghị có | `decider` · trước lát `2f` |
| 3 | `AQ11`: gọi thẳng `HoanTienAsync` có thể hoàn hai lần; phần giữ khoá tới hết UoW chặn phát hành, khe này có cả khi cờ cổng tắt | BA `PAY-001` + DEC · trước phát hành |
| 4 | `AQ12`: khoản hoàn `ChoXacNhan` chưa có lối ra, làm mọi lần hoàn tay trên giao dịch đó ném `Payment:0011` | người + BA `PAY-001` · trước phát hành |
| 5 | Đường bắt kịp khi mất `ShipmentReturnedEto` (`D-651`); khoá theo đơn `SAL-003-Q9` (`D-650`) | trước phát hành |
| 6 | Lệch tài liệu nhỏ ngoài phạm vi: `SAL-003` §16.3 L2 (cạnh đã xoá), §7.5 + `TC-28` (ghi "kế hoạch" dù đã có code), §9 (quyền ghi "đề xuất"); `docs/nhanh/03` §3.5 (nhãn "Thành công"); fixture `TC-17` của `SAL-006` | BA · gộp với `SAL-003-Q11`, trước phát hành |
| 7 | P3 còn lại của DOCREV `SAL-006` (SRS và arch) | BA/arch · cùng lát tương ứng |
| 8 | Nợ của [`handover-n295.md`](handover-n295.md) §5 (bước 16, `TC-23`, …) và 8 câu ở [`handover-n292.md`](handover-n292.md) §5 | như đã ghi |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | **Ký G2 `SAL-006`** gắn SHA `19c24210`: arch vòng 4 + SRS v1.12 (§15.4) + CR-2/CR-3 `SAL-003`. Đọc [arch §10.1](../features/sales/SAL-006-arch.md) là đủ để quyết | **Ký, chọn (a) cả sáu câu** ở dòng 2 | tài liệu đã `DOC-OK`; chưa code | tạo `docs/bien-ban-duyet-gd3-3-wp30-<ngày>.md` (khuôn `bien-ban-duyet-gd3-3-wp28-2026-12-22.md`), rồi dán lệnh ở cuối bảng |
| 2 | Sáu câu: `AQ1` huỷ phiếu đưa đơn về `Open` · `AQ3` đơn COD ai xác nhận tiền · `AQ4` hoàn qua cổng · `AQ7` dữ liệu trả hàng cũ sai · `AQ8` khách gửi thiếu hàng · `AQ10` bỏ đường trả hàng cũ cho đơn đã giao | `AQ1` duyệt CR-3 · `AQ3` kế toán xác nhận · `AQ4` làm đủ, để tắt · `AQ7` không tự sửa · `AQ8` ghi nợ · `AQ10` chặn đơn đã giao | viết theo (a), gắn nhãn "chờ người ký" | ghi trong biên bản |
| 3 | Sáu thay đổi không có phương án chọn. Nặng nhất: đơn có khách chỉ sang được "đã giao" khi ghi được điểm; giao dịch còn khoản hoàn chưa rõ thì không hoàn thêm được | đồng ý; **trước phát hành** mỗi shop phải có luật điểm | như trên | không đồng ý mục nào thì ghi vào biên bản |
| 4 | `AQ12`: thao tác kết luận khoản hoàn chưa rõ kết quả | làm thao tác trong `PaymentHub`, có chứng từ cổng | ghi nợ §5 #4 | cùng biên bản |
| 5 | Bước 16 còn đỏ được bất cứ lúc nào (handover N295) | tối ưu bảng, giữ ngưỡng | — | "bước 16: tối ưu bảng" |

Sau khi có biên bản: `/chay-phien-code chuoi=gd3-3 W30-1 W30-n đã duyệt, biên bản ở docs/bien-ban-duyet-gd3-3-wp30-<ngày>.md`

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-30` → chờ người ký G2 (`W30-n`), rồi mở lại `WP-30`.**

- Người chưa ký ⇒ chuỗi không còn hàng nào chạy được.
- Người đã ký ⇒ đánh dấu `W30-n`, `start` rồi `done` `W30-1` với biên bản làm bằng chứng, sau đó phiên kế chạy `W30-2` lát `2a`
  (`pg_dump` trước khi áp migration).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma` đã push `origin` (xem `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `ba` | 7 | `SAL-003` ×2, `SAL-006` ×5 (một lượt sửa cả hai) |
| `arch` | 5 | thiết kế + 4 lượt đồng bộ/sửa |
| `docrev` | 4 | |
| `decider` | 2 | `D-650`…`D-655`, rồi `D-656`, `D-657` |
| `be` · `fe` · `qa` · `rev` · `ops` | 0 | |

Cảnh báo hàng rào, cả ba là dương tính giả và không `git restore` gì: trường `doc` ghép hai đường dẫn (`ba`); khối JSON hai tài liệu khác
khuôn (`docrev`); "`arch` ghi ngoài vùng" tệp SRS do ORCH gọi `arch` và `ba` song song, diff SRS đúng hai dòng của `ba`.

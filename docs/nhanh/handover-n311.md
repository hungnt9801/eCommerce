# Handover N311 — chuỗi `gd3-3` / hàng `W32-1` — thiết kế `WP-32` (`REP-002`), sửa `SHP-002`

> Phiên `N311` · WP-32 · nhánh `feat/gd3-wp32-bao-cao-lai-gop` (cắt từ `tich-hop/gd3-3` `2d064d97`) · ngày 26/12/2026. Chỉ tài liệu, 0 tệp code.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (cục bộ, Windows, `2d064d97`):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6186/6186 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |

Tài liệu giao:

| Tài liệu | Bản | Kiểm |
|---|---|---|
| [`REP-002-arch`](../features/reporting/REP-002-arch.md) (mới) | v0.5 | [`DOC-OK`](../reviews/REP-002-arch-docreview.md) vòng 2 · P1 0 · P2 1 · P3 2 |
| [`SHP-002`](../features/shipping/shp-002-webhook-trang-thai-van-don.md) (+ [`SHP-002-arch`](../features/shipping/SHP-002-arch.md)) | v0.4.23 | [`DOC-OK`](../reviews/SHP-002-docreview.md) vòng 8 (trên v0.4.21); phần đổi sau đó kiểm trong docreview của `REP-002-arch` |
| [`REP-002`](../features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) | v0.15 | [`DOC-OK`](../reviews/REP-002-docreview.md) vòng 9 (trên v0.13); phần đổi sau đó kiểm trong docreview của `REP-002-arch` |
| [`REP-001`](../features/reporting/rep-001-read-model-job-tong-hop.md) | v0.7 | chỗ `D-695`/`D-696` kiểm ở vòng 2; bản sửa P2 cuối (`D-686`) **chưa** qua DOCREV lại |
| [Bản hỏi người ký](../inbox/REP-002-cho-nguoi-ky.md) | — | kiểm ở docreview `REP-002` vòng 9 |

Đo lại cuối phiên: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-32` exit 0 · `check-agent-artifact.ps1` (`docreview` ×3, `decision`) exit 0 · `check:mermaid` 215 khối, 0 lỗi · `hooks.test.mjs` 49/49. Build và test **không** chạy lại: phiên không đổi tệp code nào.

## 2. Chưa xong / cắt giữa

Không. `W32-1` dừng ở điểm xanh. `W32-2` chưa được bắt đầu (chờ chữ ký, §5).

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Loại | Dòng |
|---|---|
| `TẠM CHỐT (DEC)` | `D-683` xếp ngày theo SRS · `D-686` đưa `D-172` vào WP-32 · `D-688` sửa DI giá vốn ở lát 2b · `D-689` `BatBuocCoGiaVon` mặc định false, phân trang SKU · `D-691` làm tròn phí · `D-692` hai cột đếm thiếu phí · `D-695`, `D-696` sửa cổng chốt kỳ và đóng dòng lệch (lát mới `2b2`) |
| `ĐỀ XUẤT` — chờ người | `D-684`, `D-685`, `D-687`, `D-690`, `D-693`, `D-694` |

## 5. Nợ / rủi ro

### Chờ người (`W32-n`)

Ghi biên bản `docs/bien-ban-duyet-gd3-3-<ngày>.md`, cột `MÃ` · `Kết luận` · `Người ký`; nội dung đem ký là bản ở SHA `4f167ea8`. Hàng `W32-n` trong bảng chỉ ghi `SHP-002`, nhưng cần **đủ** các việc dưới đây.

| # | Việc / câu | Khuyến nghị | Đang chặn |
|---|---|---|---|
| 1 | Ký lại `SHP-002` v0.4.23 (`D-610`) | Ký | mọi lát `W32-2` |
| 2 | Ký G2 `REP-002-arch` v0.5 (`D-631`) | Ký | mọi lát `W32-2` |
| 3 | Ký `REP-002` v0.15 | Ký | mọi lát `W32-2` |
| 4 | Ký `REP-001` v0.7 (v0.5, v0.6 cũng chưa từng ký) | Ký | lát `2b2`, `2c2` |
| 5 | `D-684`: doanh thu đơn có đòi trạng thái đơn "đã giao" không? | Không đòi; chỉ vận đơn đã đối soát + đơn chưa huỷ | lát `2d1`, `2d2` |
| 6 | `D-690` + `D-694`: bật nguồn doanh thu mới ở production khi nào? | Có cờ, tắt tới khi một đơn thật đi hết tới `Delivered` đã đối soát; không chốt kỳ khi cờ tắt | lát `2d2` · bật production |
| 7 | `D-694`: mở WP nối đơn → vận đơn (địa chỉ giao, COD, cân nặng) ở GĐ3? | Mở | bật production |
| 8 | `D-687`: có dựng bảng `RptGrossMarginSnapshot` không? | Hoãn | lát `2f` |
| 9 | `D-685` (kế toán): đơn không có vận đơn ghi doanh thu thế nào? | WP-32 chưa ghi, chỉ đếm và cảnh báo | bật production, release |
| 10 | `D-693` (kế toán): hiện lãi gộp khi chưa đủ phí? | Hiện kèm cảnh báo | release |

### Lỗi có sẵn trên `main`, thấy trong phiên này

Đọc từ code, **chưa chạy tái hiện**. WP-32 sửa ba lỗi đầu.

| Lỗi | Cách tránh tạm | Sửa ở |
|---|---|---|
| Job báo cáo đặt mốc = hôm nay, nên chứng từ phát sinh sau lượt đầu của ngày không vào doanh thu | `POST /api/v1/reports/aggregate` cho **một khoảng liền** từ ngày thiếu cũ nhất tới hôm nay. Gọi riêng từng ngày làm mốc nhảy qua ngày chưa chạy | lát `2c2` |
| Chốt kỳ không đếm dòng lệch vừa phát hiện, nên kỳ vẫn chốt | Tổng hợp lại các ngày cuối kỳ trước khi chốt | lát `2b2` |
| Hai adapter giá vốn thiếu `[ExposeServices]` | `Pricing:GiaVonDongCo` giữ tắt | lát `2b` |
| Chưa code nào ghi địa chỉ giao, `CodAmount`, cân nặng, phí ship, phí sàn lên đơn, nên đơn thật không tạo được vận đơn | Không có | chưa WP nào nhận (`D-694`) |
| `POST /reconciliation` không ghi `projection` so cả tồn kho; dòng lệch tồn kho để qua ngày chặn chốt kỳ | Luôn gửi `projection` = `BanHang` | nợ `D-578` (5), trước release |

### Nợ khác

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `REP-002-arch` lát `2c2` chưa nhắc hai chỗ test cũ sẽ đỏ hoặc không biên dịch (`RepVanHanhAppServiceTests.cs:389-400`, `NhatKyAggregateTests.cs`); câu về lát cần chữ ký `REP-001` chỉ nêu `2b2`, nay cả `2c2` | `be`, `qa` · lát `2c2` |
| 2 | Lát `2a` sửa chú thích `ICodLedgerReader.cs:6` ("cửa đọc duy nhất") | `be` · `2a` |
| 3 | [`SHP-002-docreview`](../reviews/SHP-002-docreview.md) bị ghi đè, lịch sử vòng 1–7 rút gọn; bản đầy đủ: `git show 4de49a91:docs/reviews/SHP-002-docreview.md` | đã ghi |
| 4 | Câu còn treo ở [`handover-n310`](handover-n310.md) §5 (bảng ảo hoá trắng, `D-681`, `AQ13`, thuế `OrderReturnedEto`, `D-669`) và phát hành `SAL-006` còn chặn. Câu lỗi DI giá vốn ở đó nay do `D-688` xử lý | như đã ghi |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-32 → `W32-1` xong, chờ người ở `W32-n` rồi mới `W32-2`.**

- Người ký và trả lời theo bảng §5.
- `W32-2` bắt đầu từ lát `2a` ([`REP-002-arch`](../features/reporting/REP-002-arch.md) §9.1); trước khi code kiểm biên bản có **cả** `SHP-002` và G2 `REP-002-arch`.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp32-bao-cao-lai-gop`, đã đẩy lên `origin` (SHA: `git log -1`). Chưa đưa vào `tich-hop/gd3-3`. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `arch` | 7 | gồm hai lượt cơ học đóng một dòng |
| `ba` | 7 | |
| `decider` | 4 | |
| `docrev` | 4 | |

Ba cảnh báo: một báo giả "`arch` ghi ngoài vùng" do ORCH gọi `ba` và `arch` song song (tệp do `ba` sửa, không hoàn tác); hai lần khối JSON thiếu khoá hoặc khai hai đường dẫn (`decider`, `ba`).

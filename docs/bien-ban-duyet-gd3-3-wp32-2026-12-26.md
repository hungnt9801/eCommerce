# Biên bản duyệt chuỗi gd3-3 — WP-32 (`REP-002`): ký lại `SHP-002`, G2 `REP-002-arch`, SRS `REP-002` v0.15, `REP-001` v0.7

- Ngày: 26/12/2026 · Chuỗi `gd3-3` · Hàng `W32-n` (`D-610`, `D-631`) · Nhánh `feat/gd3-wp32-bao-cao-lai-gop`, nội dung ký ở commit `4f167ea8`
- Căn cứ: `D-114` (M4, R3-3), `D-561`, `D-610`, `D-631`; chữ ký trước: [biên bản 22/12](bien-ban-duyet-gd3-3-2026-12-22.md) dòng `REP-002`
- Đối chiếu: [bản hỏi người ký](inbox/REP-002-cho-nguoi-ky.md) · [DOCREV `REP-002`](reviews/REP-002-docreview.md) · [DOCREV `REP-002-arch`](reviews/REP-002-arch-docreview.md) · [DOCREV `SHP-002`](reviews/SHP-002-docreview.md) · [DOCREV `REP-001`](reviews/REP-001-docreview.md) — đều `DOC-OK`
- Ký ở đây cho phép **code** WP-32 (mọi lát `W32-2`); điều kiện ở cột "Điều kiện còn giữ" vẫn chặn **release** và việc **bật ở production**.

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release / bật production) | Người ký | Ngày |
|---|---|---|---|---|---|
| SHP-002 | [shp-002](features/shipping/shp-002-webhook-trang-thai-van-don.md) v0.4.23 (cột `ShpShipments.ProviderDeliveredAtUtc` + cổng đọc, `D-567` (5)) | Đã duyệt | Các điều kiện của biên bản gd3-2 (16/12/2026) giữ nguyên; P10 webhook ẩn danh vẫn hoãn | NTH | 26/12/2026 |
| REP-002 | [REP-002-arch](features/reporting/REP-002-arch.md) v0.5 (G2) · [rep-002](features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md) v0.15 | Đã duyệt | Câu 1–6 theo bảng dưới; BA chép đúng chữ "sẽ thay/sẽ thêm" của bản hỏi vào SRS, DOCREV kiểm phần đổi trước lát bị ảnh hưởng; **không chốt kỳ ở production khi cờ `Reporting:DonHangTheoMocGiao` tắt**; đường ghi phí ship trước khi nối hãng đầu tiên; lô M4 `D-683`…`D-696` | NTH | 26/12/2026 |
| REP-001 | [rep-001](features/reporting/rep-001-read-model-job-tong-hop.md) v0.7 (gồm v0.5, v0.6; BR-012 thêm `D-695`, `D-696`) | Đã duyệt | Nợ `D-578` (5) (`POST /reconciliation` không ghi `projection`) trước release | NTH | 26/12/2026 |

## Câu trả lời của người / kế toán

| Câu | Dòng | Trả lời |
|---|---|---|
| 1 | `D-684` | (a) Không đòi trạng thái giao hàng trên đơn là "đã giao"; đủ điều kiện = vận đơn `Delivered` đã đối soát + đơn chưa huỷ, log `Warning` số đơn lệch |
| 2 | `D-685` | (a) Đơn không có vận đơn: `WP-32` chưa ghi doanh thu, đếm và cảnh báo; kế toán chọn mốc ghi nhận trước khi bật nguồn mới ở production |
| 3 | `D-687` | (a) Hoãn bảng `RptGrossMarginSnapshot` khỏi `WP-32`; lãi gộp tính lúc đọc; `W33-1`/`W34-1` kiểm lại nhu cầu |
| 4 | `D-690`, `D-694` | (b) Có cờ `Reporting:DonHangTheoMocGiao`; production tắt tới khi một đơn thật do checkout tạo đi hết đường tới `Delivered` đã đối soát; không chốt kỳ khi cờ tắt; bật cờ kèm rebuild `DoanhThu` khoảng mở |
| 5 | `D-693` | (A) Phát hành lãi gộp kèm cảnh báo "chưa có số phí" |
| 6 | `D-694` | (a) Mở một WP nối "đơn → vận đơn" ở GĐ3 (chủ `SAL-002`/`SAL-003`, viết SRS trước); thứ tự trong chuỗi do người chọn sau |

Mỗi câu trả lời được `decider` ghi thành một dòng `D-xx` (người chốt) ở phiên nhận biên bản này.

Người duyệt: NTH — 26/12/2026

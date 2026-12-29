# Biên bản duyệt chuỗi gd3-3 — WP-33 (`REP-003`): phần đổi SRS v0.8→v0.13, G2 `REP-003-arch` v0.4, `REP-001` v0.11

- Ngày: 29/12/2026 · Chuỗi `gd3-3` · Hàng `W33-n` · Nhánh `feat/gd3-wp33-bao-cao-ton-kenh`, nội dung ký ở commit `04e17462`
- Căn cứ: `D-114` (M4, R3-3), `D-561`, `D-631`; chữ ký trước: [biên bản 22/12](bien-ban-duyet-gd3-3-2026-12-22.md) dòng `REP-003` · [biên bản WP-32](bien-ban-duyet-gd3-3-wp32-2026-12-26.md) dòng `REP-001`
- Đối chiếu: [handover N322](nhanh/handover-n322.md) §5 · [DOCREV `REP-003`](reviews/REP-003-docreview.md) · [DOCREV `REP-003-arch`](reviews/REP-003-arch-docreview.md) · [DOCREV `REP-001`](reviews/REP-001-docreview.md) — đều `DOC-OK`
- Ký ở đây cho phép **code** WP-33 (mọi lát `W33-2`, kể cả lát 9c tuổi tồn); điều kiện ở cột "Điều kiện còn giữ" vẫn chặn **release**.

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release) | Người ký | Ngày |
|---|---|---|---|---|---|
| REP-003 | [rep-003](features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.13 (phần đổi §15.4 nhóm A–D, **gồm** mục 12 tuổi tồn `D-725`) · [REP-003-arch](features/reporting/REP-003-arch.md) v0.4 (G2) | Đã duyệt | Tuổi tồn theo `D-725` (nhập trước xuất trước, chỉ số lượng, phần không phủ = "không rõ tuổi"); NFR-013 chốt kỳ ≤ 30 s phải đo ở lát 5, vượt thì gọi lại `decider`; chạy `tools/backfill-inventory.ps1` chỉ đọc trên DB thật ra 0 lệch (`D-721`); lô M4 các `D-xx` TẠM CHỐT của WP-33 | NTH | 29/12/2026 |
| REP-001 | [rep-001](features/reporting/rep-001-read-model-job-tong-hop.md) v0.11 (gồm v0.9–v0.11) | Đã duyệt | Nợ `D-578` (5) trước release | NTH | 29/12/2026 |

## Câu trả lời của người / kế toán

| Câu | Dòng | Trả lời |
|---|---|---|
| 1 | — | Ký phần đổi `rep-003`, G2 `REP-003-arch` v0.4, `rep-001` v0.10–v0.11 |
| 2 | `D-725` | Ký tuổi tồn (§15.4 mục 12); giữ API năm nhóm tuổi tồn |
| 3 | `D-727` | (a) Đường ghi kho xuất lên đơn (`Order.WarehouseId` lúc tạo đơn) đưa vào phạm vi WP nối "đơn → vận đơn" của `D-702`; không làm trong `WP-33`; đơn cũ trống kho không tự điền (sửa dữ liệu thật cần người duyệt riêng) |

Mỗi câu trả lời được `decider` ghi thành một dòng `D-xx` (người chốt) ở phiên nhận biên bản này.

Người duyệt: NTH — 29/12/2026

## Bổ sung 29/12/2026

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release) | Người ký | Ngày |
|---|---|---|---|---|---|
| REP-001 | [rep-001](features/reporting/rep-001-read-model-job-tong-hop.md) v0.8 (chốt kỳ bị từ chối khi cờ `Reporting:DonHangTheoMocGiao` tắt, `D-705`, mã `Reports:0021`) | Đã duyệt | Như dòng `REP-001` ở trên; `D-705` ra khỏi hàng đợi xem lại | NTH | 29/12/2026 |

| Câu | Dòng | Trả lời |
|---|---|---|
| 4 | `D-702`, `D-727` | WP nối "đơn → vận đơn" mang số **WP-55**, là WP đầu của chuỗi kế tiếp sau `gd3-3` (không thêm vào `gd3-3`); cần SRS + chữ ký trước khi code; production giữ cờ `Reporting:DonHangTheoMocGiao` tắt tới khi WP-55 xong |

# Biên bản duyệt chuỗi gd3-3 — WP-30 (`SAL-006`): thiết kế ARCH (G2) + SRS v1.8→v1.12 + CR-2/CR-3 `SAL-003`

- Ngày: 24/12/2026 · Chuỗi `gd3-3` · Hàng `W30-n` · Nhánh `feat/gd3-wp30-rma`, commit `19c24210`
- Căn cứ: `D-114` (M4, R3-3), `D-561`, `D-609`; chữ ký nghiệp vụ trước: [biên bản 22/12](bien-ban-duyet-gd3-3-2026-12-22.md) dòng `SAL-006`
- Đối chiếu: [DOCREV arch](reviews/SAL-006-arch-docreview.md) (`DOC-OK`, 0 P1 · 0 P2) · [DOCREV SRS](reviews/SAL-006-docreview.md) (`DOC-OK`, 0 P1 · 0 P2) · [CR-3 `SAL-003`](reviews/SAL-003-cr3-docreview.md)
- Ký ở đây cho phép **code** WP-30 (mọi lát `W30-2`); điều kiện ở cột "Điều kiện còn giữ" vẫn chặn **release**.

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release) | Người ký | Ngày |
|---|---|---|---|---|---|
| SAL-006 | [SAL-006-arch](features/sales/SAL-006-arch.md) vòng 4 (§10.1) · [sal-006](features/sales/sal-006-tra-hang-rma-hoan-tien.md) v1.12 (§15.4) | Đã duyệt | Chọn (a) cả 6 câu: `AQ1` duyệt CR-3 · `AQ3` kế toán xác nhận tiền hoàn đơn chưa thu · `AQ4` hoàn qua cổng làm đủ, để tắt tới khi đủ 5 điều kiện · `AQ7` không tự sửa dữ liệu cũ, nhóm 3 xử lý trước release · `AQ8` ghi nợ, làm trước release; không shop nào tắt `Returns.RequireGoodsReceipt` trước khi xong · `AQ10` chặn đường trả hàng cũ cho đơn đã giao (`D-653`), phát hành cùng nút tạo phiếu `W30-3`. Đồng ý 6 thay đổi bắt buộc §10.1 (điểm khi giao, `D-651`, không tự động, loại hoàn theo việc làm, `D-656`, `D-657`). `AQ12` làm thao tác kết luận khoản hoàn chưa rõ trong `PaymentHub` có chứng từ cổng — trước release. Bước 16: tối ưu bảng, giữ ngưỡng. Lô M4 `D-650`…`D-657`; mỗi shop có luật điểm trước release | NTH | 24/12/2026 |
| SAL-003 | [sal-003](features/sales/sal-003-state-machine-4-truc.md) CR-2 · CR-3 | Đã duyệt | Chỉ phần CR-2, CR-3; nợ tài liệu `D-633`, `D-655` trả trước release | NTH | 24/12/2026 |

Người duyệt: NTH — 24/12/2026

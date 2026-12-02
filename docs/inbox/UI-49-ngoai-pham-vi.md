# UI-49 — Việc ngoài phạm vi (ghi nhận, không làm ở `U49-1`..`U49-5`)

Nguồn: `docs/ui/09-chuyen-dot-2.md` §1.3/§1.5 (phiên N166, hàng `U49-1`).

| # | Việc | Vì sao ngoài phạm vi | Đề xuất xử lý |
|---|---|---|---|
| 1 | **QR chuyển khoản trên hoá đơn** cần dữ liệu ngân hàng (BIN/số TK/chủ TK) | `RetailBillDto` (`packages/api-client/src/schema.d.ts:5053-5108`) **không** có trường ngân hàng; thêm dữ liệu = đổi API/BE, cần `D-xx` | Hàng BE/contract riêng (thêm trường + `spec:snapshot`/`gen:api`) rồi FE; kèm `D-xx` chọn thư viện QR (Q1) |
| 2 | **In tem mã vạch sản phẩm** (Nhanh có `/product/barcode/export`, `01-khao-sat` §3) | App hiện **không** có route in tem; thêm route + dữ liệu + mẫu in ngoài 8 màn đợt 2 | Mở WP/hàng riêng sau khi có yêu cầu; cần `D-xx` chọn thư viện mã vạch |
| 3 | `docs/ui/07-shell-thi-diem.md` §7.1 ghi `/login` **0 ảnh** và §7.2 hàng 4 ghi `inventory/bill/print` **0 px** | `UI-49` **thay** hai bề mặt này (Đăng nhập + In thuộc đợt 2); sửa `07` trong `U49-1` sẽ làm diff rộng ngoài hàng | `ux` cập nhật `07` ở lượt rà soát tài liệu kế tiếp (hoặc trong PR đóng `WP-49`), ghi rõ `UI-49` thay thế |
| 4 | **Tách lỗi/rỗng ở dashboard** (`apiGetSafe` nuốt lỗi) | Phụ thuộc `UI-49-Q6`; nếu `decider` chọn (a) "giữ hiện trạng" thì BR-24/X3 của dashboard còn nợ | `decider` chốt `D-xx`; nếu (a), ghi nợ vào testplan `U49-4` và hàng vá sau |
| 5 | Gỡ `StackedBarChart.tsx`/`ExportCsvButton.tsx` sau khi thành adapter | `WP-49` chỉ đổi lớp trình bày; xoá tệp làm tăng rủi ro X4/E2E, không cần thiết | Dọn kỹ thuật ở `WP-51` khi rà soát mã chết (0 caller) |
| 6 | **`00b` §1.2** ghi `TreeView` "thay khung `TreeBuilder`" (đợt 1 đã bác bỏ, `D-371` Q2) | Ngoài `UI-49`; đã ghi ở đợt 1 | `ux` sửa `00b` cùng lượt rà soát tài liệu (nếu chưa sửa) |

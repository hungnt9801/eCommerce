# TẠM DUYỆT (DEC, uỷ quyền D-115) — chưa phải biên bản người; chặn release tới khi kế toán duyệt lô M4; không merge `main`

> **WP-28 (GĐ3) · hàng `W28-1`** · ngày 22/12/2026 · phiên `N285` · chuỗi `gd3-3` · nhánh `feat/gd3-wp28-cod`. Quyết định: [D-632](nhanh/decisions.md) (`TẠM CHỐT (DEC)`). Căn cứ: [hồ sơ uỷ quyền](agents/uy-quyen-chu-du-an.md) §2 M2 + §2.1, `D-115`, `D-626` (2).
>
> - Tài liệu đổi mà không qua DOCREV ⇒ tạm duyệt của dòng đó **tự mất hiệu lực**. Merge `main` vẫn cần biên bản **người ký**.
> - **`SHP-003` (G2 arch) KHÔNG nằm trong biên bản này** (đỏ cứng §2.1) — chờ người ký (`D-631`).

| # | MÃ | Tài liệu | DOCREV | Kết luận DEC | Lý do | Điều kiện (trước WP code / trước release) | Người review bắt buộc còn thiếu |
|---|---|---|---|---|---|---|---|
| 1 | SAL-003 | [sal-003 §7.5 CR-1](features/sales/sal-003-state-machine-4-truc.md) | [DOC-OK vòng 1 CR-1](reviews/SAL-003-cr1-docreview.md) · 0 P1 · 1 P2 (nợ có sẵn `SAL-003-Q8`, `D-633`) · 4 P3 | **Tạm duyệt có điều kiện** (chỉ CR-1 §7.5, bản `5f187de0`; [D-632](nhanh/decisions.md), 22/12/2026) | Ngoài danh sách đỏ §2.1; CR additive (hàm `Order.CapNhatCodTheoVanDon`, mã `Order:0013` cuối dải, 0 schema); nội dung chép `shp-003` §7.1 khối `D-117` người đã ký; phần `sal-003` còn lại giữ duyệt GĐ1 | Trước `W28-2f`: BA sửa P3 #2 (map Host `0013` ⇒ `409` + ca test, theo `D-626` (3)), #3, #4, #5 → DOCREV kiểm nhanh `DOC-OK`; `W28-2f` chỉ mở khi có thêm G2 người `SHP-003-arch` (`D-631`) và `W28-2c` xong. Trước release: lô M4 cùng `D-117`/`D-626`; nợ đường bắt kịp `D-626` (4) + N1 `D-626` (5); `SAL-003-Q8` trả ở `W30-1` (`D-633`) | Kiến trúc trưởng · **kế toán** (COD trên đơn) |

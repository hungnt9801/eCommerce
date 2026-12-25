# Doc review — SAL-006-arch Kiến trúc phần code còn lại (WP-30)

**VERDICT: DOC-OK** (vòng 4: 0 P1 · 0 P2 · 2 P3)

> §7, R7, R11 và ghi chú ở `AQ10` khớp code `4672fdf3`…`2ace0bac`, khớp `D-676`, `D-679`, `D-680`, và không mâu thuẫn với §10 của SRS. Phần đã ký (§3.3 của SRS, các phương án `AQ`) không bị đổi nghĩa: `AQ10` chỉ thêm câu ghi rõ là viết sau khi ký.

| | |
|---|---|
| Tài liệu | `docs/features/sales/SAL-006-arch.md` (754 dòng, đồng bộ N306) |
| Ngày · vòng | 26/12/2026 · vòng 4 của bản kiểm này (chỉ phần đổi chưa commit: `git diff -- docs/features/sales/`, HEAD `2ace0bac`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk (so theo từ) + dòng 1–20, 195–212, 405–425, 440–530, 610–750; `decisions.md`: `D-675`…`D-680` nguyên văn |
| Máy | `check-feature-doc.ps1 -WP14` không áp dụng (`-arch` ngoài mẫu 16 mục) · `check:mermaid`: 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1`: đạt (1903 link + 4541 backtick, 0 chết) |

graph: `codegraph_explore "OrderReturnAppService TaoPhieuAsync LaySoDonAsync ToDtoAsync OrderReturn NhanHang"` → `OrderNumber` nạp một truy vấn cho cả trang, `null` khi không đọc được đơn: khớp §7.
graph: `codegraph_explore "WarehouseAppService GetListAsync DoiSoatAppService DanhDauDaXuLy Inventory.Default Authorize"` → `WarehouseAppService.cs:30` và `DoiSoatAppService.cs:266-267` đúng dòng, đều chỉ đòi `Inventory.Default`: khớp §7, R11 (d).
graph: `codegraph_explore "CheckoutAppService TinhVaGiuChoAsync"` → lớp này cũng chỉ đòi `Inventory.Default`, nhưng bước giữ chỗ gọi `StockReservationAppService.GiuChoAsync` đòi `Inventory.Adjust`. Câu ở R11 (d) về phạm vi ghi của quyền này vì vậy không sai (suy từ khai báo quyền, **chưa đo**).

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So §7 với SRS §10 theo từng màn: lọc, ba nhãn, chốt tiền, cảnh báo thu tiền, nguồn kho, hai ca không mở form. So R7, R11, `AQ10` với §6, §7 | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | Từng khoản giao `arch`: `D-676` (3), `D-679` (3), `D-680` (4) đều đã làm. Commit `245e9e43`, `2ace0bac`, khoảng `4672fdf3`…`2ace0bac` có thật, đúng nội dung | 1 phát hiện (#2) |
| D3 cơ chế thực thi | Mỗi luật FE ở §7 có ca vitest; ca vai không có quyền kho còn thiếu | 1 phát hiện (#1) |
| D4 SQL chạy được | Phần đổi không có khối `sql` | 0 phát hiện |
| D5 test/probe/tệp có thật | Hai `file:dòng` mới (kho, đối soát) đúng dòng; ba đường dẫn màn có thật trong `apps/admin-web` | 0 phát hiện |
| D6 nhãn tin cậy | Ghi đúng "chưa phát hành", hai nợ có hạn và chủ | 0 phát hiện |
| D7 14 quy tắc | Đọc hỏng thì làm gì, khoá chống trùng khi mở form, không tự gửi lại: đạt | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §11, bảng "Luật · Lát · Ca phải có" (dòng 723–744) | **Mới.** `D-679` ⑥ giao `qa` `W30-4` ca vai không có quyền xem kho. SRS §36 có ghi, còn bảng này, nơi liệt kê việc `qa` viết ở `W30-4`, thì không có hàng nào cho `D-676`…`D-680` | Thêm một hàng: ca đã có (`order-return*.test.ts`, `OrderReturnSoDonNgayTaoTests`), ca chưa có (vai không có `Inventory.Default`) |
| 2 | P3 | §3.6 (đoạn "Phiếu không có hoặc thuộc tenant khác") | Còn từ vòng 3 #5: `OrderReturnService.cs:973` không còn là chỗ ném `404` | Bỏ số dòng, dẫn theo tên hàm `KhoaVaLayAsync` |

## Không kiểm được

- Không chạy được `dotnet test`, `pnpm test` (hook của vai này chỉ cho đọc): đã đọc test, chưa thấy exit code.
- Vai chỉ có `Inventory.Default` gọi checkout có bị chặn ở bước giữ chỗ hay không: chưa đo qua HTTP.
- Phần không đổi giữ kết luận của các vòng trước.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

### Vòng 3 (25/12/2026, đồng bộ N305 — kết luận lúc đó DOC-OK, 0 P1 · 1 P2 · 4 P3)

| # vòng 3 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — R11 có `Return.View` cho mọi vai đang xem phiếu và `Return.RefundManual` cho vai kế toán | P2 |
| 2 | đã đóng — §5.7 "Khoá guard" và phần đầu tệp dẫn `D-675` | P3 |
| 3 | đã đóng — §5.7 và R14 ghi nợ `D-639` (2), chặn release | P3 |
| 4 | đã đóng — §5.7 tách hai ca, có hướng xử lý và lệnh cấm bấm `Returned` | P3 |
| 5 | còn — nay là #2 | P3 |

### Vòng 2 (23/12/2026, arch vòng 4 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 6 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — dòng 4, §10 ghi v1.12; S25 ghi "đổi hành vi — cần ký" | P3 |
| 2 | đã đóng — §10.1 dòng "tích điểm" ghi rõ chỉ có tác dụng khi DB chưa có luật | P3 |
| 3 | đã đóng — §10.1 có dòng 31, 32 và vế cờ worker | P3 |
| 4 | đã đóng — §5.4 ghi từ chối/huỷ tăng `Version` một lần | P3 |
| 5 | đã đóng — §4 ghi log `Warning`; cờ worker là điều kiện (v) ở §5.6 | P3 |
| 6 | đã đóng — hàng 2h có (vii, viii), `TC-07` ở 2a | P3 |

### Vòng 1 (23/12/2026, arch vòng 3 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 9 P3)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–7 | đã đóng ở vòng 2 | P2 |
| 8–16 | đã đóng ở vòng 2 | P3 |

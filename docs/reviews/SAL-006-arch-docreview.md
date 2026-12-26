# Doc review — SAL-006-arch Kiến trúc phần code còn lại (WP-30)

**VERDICT: DOC-OK** (vòng 5: 0 P1 · 1 P2 · 4 P3)

> Thiết kế cho `D-681`, `D-682` khớp hai quyết định, khớp code `f460564e` và không mâu thuẫn với SRS. Chỗ lệch đáng sửa trước khi đóng `W30-4`: đầu tệp và các nhãn ⬜ còn ghi phần này chưa có trong code (#1).

| | |
|---|---|
| Tài liệu | `docs/features/sales/SAL-006-arch.md` (771 dòng, bổ sung N307) |
| Ngày · vòng | 26/12/2026 · vòng 5 của bản kiểm này (chỉ phần đổi: `git diff bd16d6c7..HEAD -- docs/features/sales/`, HEAD `453169d4`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk + dòng 1–75, 132–165, 460–534, 590–771; `decisions.md`: `D-681`, `D-682` nguyên văn; diff code và test của `bd16d6c7..HEAD` |
| Máy | `check-feature-doc.ps1 -WP14` không áp dụng (`-arch` ngoài mẫu 16 mục) · `check:mermaid`: 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1`: đạt (1920 link + 4525 backtick, 0 chết) |

graph: `codegraph_explore "KiemKhoNhanAsync DuyetAsync TaoPhieuAsync KiemHangTruocKhiHoan GhiNhanHoanTienAsync BatDauHoanQuaCongAsync callers"` → chữ ký `Task KiemKhoNhanAsync(Guid)`, delegate `Func<Guid, Task> kiemKhoNhan` không có mặc định, `KiemHangTruocKhiHoan` được dịch vụ gọi ở cả hai đường: khớp §3.2, §5.2, §5.5.
graph: `codegraph_explore "OrderReturn RefundThroughGatewayAsync OrderReturnService ReceiveAsync CustomerReturnGateway ICustomerReturnGateway warehouse active check"` → `NhapAsync` gọi `KiemKhoNhanAsync` sau nhánh trả chứng từ cũ theo `number`: khớp §3.2. Lớp vẫn `[RemoteService(IsEnabled = false)]`, 0 route.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So thứ tự kiểm ở §5.1, §5.2, §5.4, §5.5 với nhau, với bảng mã §3.6 và với SRS §3.1, §3.3, §12 | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | Từng khoản giao `arch` của `D-681` (4), `D-682` (6): đủ. So với `TaoTrongUowAsync`: khoá chống trùng → phép kiểm đơn → kho → giữ chỗ; `DuyetAsync`: khoá → trạng thái → kho → ghi | 2 phát hiện (#1, #3) |
| D3 cơ chế thực thi | `TC58_*`, `TC59_*` có thật; testplan ghi negative control `NC-58`, `NC-59a`, `NC-59b` đỏ rồi xanh; `TC39` loại đúng method mới theo tên và ghim chữ ký của nó | 1 phát hiện (#4) |
| D4 SQL chạy được | Phần đổi không có khối `sql` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mở từng `file:dòng` trong phần đổi; test được nhắc ở §11 có thật | 2 phát hiện (#2, #5) |
| D6 nhãn tin cậy | Nhãn ⬜ trong phần đổi so với code ở HEAD | gộp vào #1 |
| D7 14 quy tắc | Guard sai thì làm gì, 0 ghi, chi phí lùi, lối ra của phiếu có kho hỏng, nợ có chủ: đạt | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | Đầu tệp dòng 13; nhãn ⬜ `W30-4` ở §3.2 (146), §3.6 (205, 211), §5.1 (279), §5.2 (290, 291), §5.4 (308), §5.5 (342, 348), §11 (759, 760) | **Mới.** Dòng 13 ghi "phần mang nhãn ⬜ `W30-4` chưa có trong code", nhưng cả phần này đã có từ `f460564e`. §3.2 và §11 còn viết ở thì tương lai (`TC-39` "sẽ đỏ", ca entity "sẽ đỏ có chủ đích") trong khi test đã sửa | Đổi dòng 13 thành "đã code ở `f460564e`"; đổi các nhãn sang "đã làm ở `W30-4`"; §11 ghi "đã có" kèm tên test: `OrderReturnHoanQuaCongTests.TC58_*`, `OrderReturnTienHoanTests.TC58_*`, `OrderReturnTaoPhieuTests.TC59_*`, `SalesOrderReturnHostTests.TC59_i`…`TC59_iv` |
| 2 | P3 | §3.2 (149), §5.2 (291), §5.5 (348) | **Mới.** Số dòng vừa ghi đã lệch sau khi code: `CustomerReturnGateway.cs:95-99` nay `:38-45`; `OrderReturnService.cs:700` nay `:734`, `:715` nay `:749`, `:791` nay `:825`; `OrderReturn.cs:494` nay `:497`, `:558` nay `:566`, `:573` nay `:581` | Dẫn theo tên hàm, bỏ số dòng |
| 3 | P3 | §3.5, dòng Setting (187) | **Mới.** Chỉ nói chuỗi không đọc được thì dùng mặc định. Code nay còn kẹp số quá lớn: `Orders.ReturnWindowDays` ở 36.500, `Returns.MaxRefundAttempts` ở `int.MaxValue`, ghi `Warning` | Thêm một câu về hai trần này |
| 4 | P3 | §11, bảng "Luật · Lát · Ca phải có" | Còn từ vòng 4 #1: chưa có hàng nào cho `D-676`…`D-680`. Ca vai không có quyền xem kho (`D-679`) nay đã có trong E2E `12-phieu-tra` | Thêm một hàng: `order-return*.test.ts`, `OrderReturnSoDonNgayTaoTests`, `12-phieu-tra.spec.ts` |
| 5 | P3 | §3.6 (đoạn "Phiếu không có hoặc thuộc tenant khác", dòng 217) | Còn từ vòng 4 #2: `OrderReturnService.cs:973` không còn là chỗ ném `404` | Bỏ số dòng, dẫn theo tên hàm `KhoaVaLayAsync` |

## Không kiểm được

- Không chạy được `dotnet test`, `pnpm test` (hook của vai này chỉ cho đọc): đã đọc test và số đo trong testplan, chưa thấy exit code.
- Phần không đổi giữ kết luận của các vòng trước.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

"Nay là #n" là số của vòng ngay sau đó.

### Vòng 4 (26/12/2026, đồng bộ N306 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 2 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | còn một phần, ca `D-679` đã có — nay là #4 | P3 |
| 2 | còn — nay là #5 | P3 |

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

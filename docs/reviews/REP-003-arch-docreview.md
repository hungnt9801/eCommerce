# Doc review — REP-003-arch Kiến trúc liên module: tồn kho luân chuyển + hiệu suất kênh

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/REP-003-arch.md` **v0.3** (798 dòng), tại `3c10723a` |
| Ngày · vòng | 29/12/2026 · **vòng 2** (trọng tâm: đóng vòng 1, phần mới §5.5, §5.6, `D-728`…`D-731`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng 1–798 (toàn văn); `rep-003` v0.12 dòng 1–1193; dòng gốc `D-717`, `D-727`…`D-731` |
| Máy | `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết. `check-feature-doc.ps1` không áp cho tệp arch |

Kết quả: **0 P1 · 2 P2 · 6 P3**. Cả 2 P1, 4 P2 và 9 P3 của vòng 1 đã đóng. Hai P2 mới đều ở runbook giá vốn §7.3, nên sửa trước lượt ký.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So bảng năm ca `NgayDemSuKien` với phần (a)–(e), `Ghi`/`ChiSo`, §5.6, §9.1; so §7.3 với §1.2, §5.3 | #3, #4 |
| D2 chéo tài liệu / code / D-xx | So từng ý với `D-728`…`D-731`, `D-717`; đọc code chụp giá vốn, hoàn tiền, đối chiếu | #1, #2 |
| D3 cơ chế thực thi | Mô phỏng: chốt tháng rồi L3; hai kỳ liền nhau; mở lại K khi ngày dời thuộc K2; hoàn qua cổng vắt lúc chốt; duyệt và đổi giá vốn; Host nghỉ 5 ngày; 500 dòng lệch qua hai đêm | #1, #2, #5, #6, #7, #8 |
| D4 SQL chạy được | Câu đếm `InvStockLedger` (§5.3) chạy trong `BEGIN … ROLLBACK`: 977 dòng. Không có khối `sql` | 0 phát hiện |
| D5 test/probe/tệp có thật | `LoyaltyAccountResolver.cs:69-81`, `OrderRefund.cs:117-118`, `OrderReturnService.cs:868-874`, `SoDoiChieu.cs:99-113`; index `IX_OrdRefunds_TenantId_Status_OccurredAtUtc`: đúng như trích | 0 phát hiện |
| D6 nhãn tin cậy | §14 nêu đủ bốn chỗ suy luận; K5 ghi rõ phần chưa đo | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Khoá có tên, hạn chờ, cách xử lý theo pha; đường lùi có công tắc. Mục đối chiếu Nhanh nằm ở SRS | 0 phát hiện |

## Nguồn đồ thị đã dùng

| # | Truy vấn | Kết quả |
|---|---|---|
| G1 | `graph: codegraph_explore "OrderRefund GhiKetQuaCong … OrderReturnService GhiKetQuaHoanQuaCongAsync OrderReturnHistory VersionAfter KET_QUA_CONG"` | Dòng kết quả và lần hoàn ghi cùng UoW; `ToStatus` chỉ là `Succeeded` hoặc `Pending` khi cổng trả thành công ⇒ cách ghép thứ k đúng |
| G2 | `graph: codegraph_explore "ChupGiaVonAsync TraGiaVonAsync RptFactSalesLine CostMissing … TongHopBaoCaoService"` | Dòng đã có giá vốn **giữ giá cũ** khi rebuild (`TongHopBaoCaoService.cs:547-563`) |
| G3 | `graph: codegraph_explore "RepConsistencyCheck GhiNhan Delta RepRunLog RequestedBy … SoDoiChieu ChonDongDong"` | `Delta` để trống khi một vế trống (`RepConsistencyCheck.cs:109`); lượt đối chiếu có `RequestedBy` |
| G4 | `graph: codegraph_explore "CostPriceLookup GetApprovedCostManyAsync …"` | Nhận ngày riêng cho từng mục, thiếu thì trả `null` chứ không bỏ dòng |
| G5 | `graph: codegraph_explore "OrderReturnService GhiNhanHoanTienAsync OrderRefund.HoanTay …"` | Hoàn tay lấy `DateTime.UtcNow` lúc ghi nhận, đúng `D-729` (1) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §7.3 `:578` | **"Quên bước này thì chốt kỳ ném `0014`, không mất số" không đúng với bước rebuild `BanHang`.** Không bộ so nào kiểm giá vốn của dòng bán (`D-728` (6), `D-717`). Đường lỗi: duyệt giá vốn muộn, người dùng gặp `0014`, chỉ rebuild `TonKhoNgay` rồi `VongQuay` (đúng chuỗi của ca `D-728` ⑥ (i)) ⇒ chốt được, còn giá vốn hàng bán, lãi gộp và vòng quay của kỳ đó trống luôn | Sửa câu: chỉ quên `TonKhoNgay`, `VongQuay`, `HieuSuatKenh` mới gặp `0014`; quên `BanHang` thì **vẫn chốt được** với giá vốn trống. Trước khi chốt đọc `costMissingCount` ở `GET /api/v1/reports/data-quality` như `REP-002-arch` §7.4 |
| 2 | P2 | §7.3 hàng "Duyệt **hoặc đổi** giá vốn" `:574` | **Đổi giá vốn thì rebuild không đổi giá vốn hàng bán và lãi gộp.** `BanHang` chỉ điền dòng đang thiếu; dòng đã chụp giữ giá cũ (`TongHopBaoCaoService.cs:547-563`, `D-717` (1), TC-84). Đổi 100 thành 120 rồi chạy đủ chuỗi ⇒ giá trị tồn theo 120, giá vốn hàng bán vẫn 100, vòng quay chia hai số khác giá, `costMissingCount = 0` nên không có gì báo | Tách hai trường hợp: *duyệt lần đầu* (chuỗi hiện tại) và *đổi giá đã duyệt* (chỉ `TonKhoNgay` → `VongQuay`; nói rõ giá vốn hàng bán và lãi gộp giữ giá đã chụp lúc bán) |
| 3 | P3 | Dòng 4, 6; §12.2 `:751` | Đầu tệp còn ghi SRS v0.10 "chưa áp `D-728`, `D-729`"; §12.2 còn ghi "`ba` còn phải sửa". SRS đã là v0.12 và đã áp V26–V35. Quyết định nền thiếu `D-730`, `D-731` | Đổi sang v0.12, §12.2 ghi "đã áp", thêm hai mã |
| 4 | P3 | §9.1 lát 9b, 10; §9.2 F3 | Cột "Tiền đã hoàn trong ngày" (`D-731`, TC-59) chưa có trong lát nào. TC-58 (iii)(iv)(v) cũng chưa được gọi tên | 9b, F3: thêm cột và nhãn; 10: cột trong tệp xuất; ghi TC-59 và TC-58 (iii)(iv) vào 7b, (v) vào 5 |
| 5 | P3 | §6.3 `:492` | Lần hoàn và dòng lịch sử đọc bằng nhiều câu trong UoW READ COMMITTED. Kết quả của cổng commit giữa hai câu ⇒ hai bên lệch số lượng ⇒ `0005` giả: L2 mất một nhịp, chốt kỳ có thể hỏng một lần. Tự hết | Đọc bằng một câu nối bảng, hoặc lệch thì đọc lại phiếu đó một lần rồi mới trả mốc trống |
| 6 | P3 | §5.6 `:394` | L3 lập `ChiSo` "với cùng cửa sổ đọc", nhưng L2 đã đẩy `ReadThroughUtc` lên trước đó nên L3 chỉ còn nhìn `LookbackNgay`. L3 hỏng hoặc Host nghỉ quá 3 ngày thì sự kiện commit trễ sau lúc chốt không được so | Cửa sổ của L3 tính từ lượt `Reconcile` hệ thống `Succeeded` gần nhất của phép chiếu đó |
| 7 | P3 | §5.6 `:401` | Trần 200 là dòng **mới** mỗi lượt, nên ngày lệch 500 SKU có 200, 400 rồi 500 dòng mở qua ba đêm. "Thấy đúng 200 dòng" (SRS §12) chỉ đúng ở đêm đầu | Tính trần trên tổng dòng đang mở của loại đó, hoặc sửa câu ở SRS |
| 8 | P3 | §5.3 `:256`, §5.6, K2, K8 | Bộ so gọi cùng hàm tính nên sổ cái âm (`0006`) hoặc lần hoàn không ghép được (`0005`) cũng làm **chốt kỳ, đối chiếu tay và drift** trả lỗi. K2, K8 chỉ nói dừng làn | Thêm vào K2, K8: kỳ chứa ngày đó không chốt được tới khi sửa nguồn. Đây là hành vi đúng (fail-closed) |

## Không kiểm được

- Thời gian chốt kỳ 31 ngày (NFR-013, K5) và tốc độ ghi 50.000 dòng/ngày (K4): chưa có code để đo.
- Hành vi khi mất Redis thật: kết luận từ đọc code.
- Ghép tiền hoàn trên dữ liệu thật: DB dev có 0 dòng `OrdRefunds`, 0 dòng `OrdReturnHistory`.
- `check:mermaid`: hook của vai chặn `npm`; tệp này không có sơ đồ Mermaid.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

### Vòng 1 (28/12/2026, v0.2 — DOC-CHANGES: 2 P1, 4 P2, 9 P3)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (bộ so ra 0 đơn ở ngày đã chốt) | đã đóng — `NgayDem.ThuocAnhChot` §5.5, bộ so vẫn đếm; ca 1 của lát 7b | P1 |
| 2 (tiền hoàn qua cổng mất khỏi mọi ô) | đã đóng — `D-729`, §5.5, §6.3 | P1 |
| 3 ("chỉ ngày mở" làm mất ca `0011`) | đã đóng — ngày `DaChot` của phần (c) vẫn vào `Ghi`; ca 4 của lát 7b | P2 |
| 4 (giá vốn duyệt muộn không ai báo) | đã đóng — `D-728`, §5.6, §7.3. Hai chỗ mới của runbook: #1, #2 | P2 |
| 5 (L3 so hôm nay sinh lệch giả) | đã đóng — §5.6: không quá hôm qua | P2 |
| 6 (hai `POST /rebuild` cùng lúc) | đã đóng — §4.3 khuôn ghi UoW riêng; ca ở lát 1b | P2 |
| 7 (mã lỗi drift quá 31 ngày) | đã đóng — §6.4 | P3 |
| 8 (trần 200 dòng chưa báo SRS) | đã đóng — V31 | P3 |
| 9 (L3 không có mốc riêng) | đã đóng — §5.6 "Khi nào chạy" | P3 |
| 10 (tập ngày có khoảng trống) | đã đóng — §5.3 điểm 2; ca ở lát 4a | P3 |
| 11 (dọn hết hạn 3205 thì làm gì) | đã đóng — §4.1 | P3 |
| 12 (hạn chờ 3205 của chủ lượt) | đã đóng — §3.2 bảng theo pha | P3 |
| 13 (ghi sai bản SRS) | đã đóng cho v0.10; nay trôi tiếp, xem #3 | P3 |
| 14 (TC-58 (i) chưa giao lát) | đã đóng; phần (iii)–(v) xem #4 | P3 |
| 15 (ghi lại ô giống hệt; phí về muộn) | đã đóng — §5.5 "Bỏ ngày giống hệt"; §7.3 hàng phí | P3 |

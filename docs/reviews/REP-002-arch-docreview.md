# Doc review — REP-002-arch Kiến trúc doanh thu theo mốc giao + lãi gộp

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/REP-002-arch.md` **v0.5** (889 dòng), tại `e8aa9c4a`. Kèm phần đổi `git diff 862466b3` của `rep-002` v0.15, `rep-001` v0.7, `shp-002` v0.4.23, `SHP-002-arch`, bản hỏi người ký |
| Ngày · vòng | 26/12/2026 · vòng 2 (vòng 1 cùng ngày: `DOC-CHANGES`, 1 P1, 4 P2, 9 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Toàn bộ diff của năm tài liệu. `REP-002-arch.md` dòng 76–459 và 625–714 nguyên văn; phần còn lại theo diff (vòng 1 đã đọc toàn văn). `D-578`, `D-686`, `D-695`, `D-696` nguyên văn |
| Máy | `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` → 215 khối, 0 lỗi · `check-feature-doc.ps1 -WP14` trên `rep-001`, `rep-002`, `shp-002` → ĐẠT cả ba |

Kết quả: **0 P1 · 1 P2 · 2 P3**. Cả 14 phát hiện vòng 1 đã đóng.
Phần viết mới (§4.4, lát `2b2`, `KetQuaLuotTongHop`, bảng đối chiếu) đúng `D-695`, `D-696`, khớp code, không sinh mâu thuẫn trong tệp này.
Nên sửa #1 trước khi người ký, vì `rep-001` v0.7 đem ký cùng đợt còn ghi luật cũ mà `WP-32` sẽ đổi. #2 và #3 sửa được khi làm lát.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | So thứ tự khoá ở §4.3 với §4.4; bảng §5.1 với `XepDon` và bảng đối chiếu §5.4; bảng lát §9.1 với câu thứ tự và §14; đếm lại 96 TC (8 + 4 + 84) và mười lát | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | §4.4 so từng ý với `D-578` (1)–(3), `D-695` (1)–(4), `D-696` (1)–(7). `rep-001` v0.7 so với §5.3, §5.4 và `rep-002` §4.2. Code qua `codegraph` và đọc nguyên văn | #1, #3 |
| D3 cơ chế thực thi | Mô phỏng tay: chốt kỳ khi lệch vừa thấy; dòng lệch cũ đã khớp; tồn kho ngày cũ; hai lượt đối chiếu và chốt kỳ cùng lúc; ba lượt ghi `RepRunLog` (một ngày đổi, hai ngày cách xa, không ngày nào đổi); đối chiếu sáu loại đơn ở kỳ chốt và kỳ mở | 0 phát hiện |
| D4 SQL chạy được | Không có khối `sql` mới. Runbook gửi `"projection": 0`: đúng `RepProjection.BanHang = 0` | 0 phát hiện |
| D5 test/probe/tệp có thật | Mở `TC19` (`:234`), `HaTangBaoCao`, `AddressNormalizer.cs:618-630`, `probe-bao-cao-wp08.ps1:362-385`, `ShipmentWebhookPayloadMasker.cs:34-43`, index `IX_OrdStatusHistory_TenantId_Axis_OccurredAtUtc`: đúng như trích | #2 |
| D6 nhãn tin cậy | §14 liệt kê đủ phần chưa đo (EF không tự lưu, hạn lệnh Npgsql). Mọi chỗ của lát `2b2` ở hai SRS mang ⬜. Nhãn `D-552` A1, `D-553` đổi ✅ có dòng code thật | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Khoá mới có tên, hạn 2 s, mã lỗi; đường lùi từng lát; `rep-001`, `rep-002`, `shp-002` có hàng mới ở mục đối chiếu Nhanh | 0 phát hiện |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | `rep-001` §5.2.4 `:503`, §3.2 `:211`, §1 `:108` | **`rep-001` v0.7 đem ký còn ghi luật job cũ, trái với `D-686` và lát `2c2`.** `:503` ghi dòng `BanHang` có khi `SoDongSuKien > 0 \|\| SoDongTongHop > 0`, với `WindowsTotal = SoNgay`. Arch §5.4 và `rep-002` §4.2 `:320` nói chỉ ghi khi có ô thật sự đổi. Với đọc lại 3 ngày, làm theo `rep-001` thì mỗi nhịp 5 phút thêm một dòng `RepRunLog` và TC-89 đỏ. Tương tự, `:211` ghi `LastRunAtUtc = now` ở mọi lượt (arch §5.3: giữ nguyên khi backfill ngày cũ), `:108` chỉ lấy khoảng từ mốc. Trong tệp không có chữ `D-686` nào | Thêm vào `rep-001` v0.7 một câu ⬜ kế hoạch `WP-32` lát `2c2` (`D-686`) ở ba chỗ đó: khoảng đọc lại 3 ngày; dòng log chỉ ghi khi có ô đổi, khoảng là ngày ghi đầu tới ngày ghi cuối; mốc và `LastRunAtUtc` theo `rep-002` §4.2. Thêm `D-686` vào mục đối chiếu và dòng lịch sử v0.7 |
| 2 | P3 | `REP-002-arch.md` §9.1 lát `2c2` `:672` | Không nhắc test as-built sẽ đỏ. `BR011_ky_DaChot_KHONG_phu_ngay__ChayKhoangAsync_chay_duoc` (`RepVanHanhAppServiceTests.cs:389-400`) đòi đúng một lời gọi xoá fact và một lời gọi xoá ô khi nguồn rỗng; từ `2c2`, ô rỗng giống hệt nên không xoá. `NhatKyAggregateTests.cs` gọi `QuyetDinh(KetQuaTongHopDto, …)`, chữ ký này đổi. K5 chỉ nói về 2d2 | Thêm hai tệp test này vào việc của `2c2`, kèm cách sửa: ca `BR011` gieo một hoá đơn để ô khác bản lưu, giữ khẳng định "chạy được" |
| 3 | P3 | `rep-001` §13 `:970` | `reporting_projection_failed_total` được định nghĩa là "số cửa sổ **lỗi**", trong khi `2b2` cộng thêm `reason=resolved` khi đóng dòng lệch. Ai đặt cảnh báo theo tổng của counter sẽ nhận báo động giả | Ghi các giá trị `reason` (`mismatch`, `resolved`, lỗi lượt) và "cảnh báo phải loại `resolved`", khớp `rep-003` §13 `:778` |

## Vòng trước — đã đóng chưa

<!-- Cột 2 là trạng thái, KHÔNG phải "Mức". -->

| # vòng 1 | Trạng thái | Mức cũ và vấn đề | Bằng chứng ở bản mới |
|---|---|---|---|
| 1 | **đã đóng** | (P1) Cổng `0014` không đếm lệch vừa thấy lúc chốt kỳ | §4.4 lưu trước khi đếm, trong cùng giao dịch, không viết `?.`; TC-95 phải đỏ trên code hôm nay; `D-695` |
| 2 | **đã đóng** | (P2) Dòng lệch đã khớp không có đường đóng | §4.4 ba trạng thái và `ChonDongDong`; TC-96 (i)–(vi); runbook §7.4; `D-696` |
| 3 | **đã đóng** | (P2) `SoNgay` lệch số cửa sổ làm cả lượt lùi | §5.4 `KetQuaLuotTongHop`, `WindowsTotal` = ngày ghi cuối − ngày ghi đầu + 1. Mô phỏng qua vòng `GhiCuaSo` as-built: luôn khớp `HoanTat`. Ca qua worker ở `2c2` và 2d2 |
| 4 | **đã đóng** | (P2) Đơn không vận đơn ở kỳ chốt báo lệch giả | §5.1 dòng 1 xét fact trước khi hỏi vận đơn; bảng đối chiếu §5.4; ca 2d2 cấm dựng vận đơn giả |
| 5 | **đã đóng** | (P2) SRS §11 nói `0014` như đã có | `rep-002` §11 ghi điều kiện "chỉ đúng khi đã có lát `2b2`" |
| 6 | **đã đóng** | (P3) Đối chiếu lấy danh sách kỳ chốt ở đâu | `DocKyDaChotAsync`, đọc sau khi giữ khoá đối chiếu (§4.3) |
| 7 | **đã đóng** | (P3) Hạn khoá bằng hạn lệnh Npgsql | §4.2: lệnh khoá có `CommandTimeout` = hạn khoá + 10 giây; ca thử ở 2b |
| 8 | **đã đóng** | (P3) 2b phụ thuộc kiểu của 2a | Resolve `IDeliveredShipmentReader` chuyển sang 2a (§6.3, §9.1) |
| 9 | **đã đóng** | (P3) 2g thiếu `gen:api` | Có ở 2g và `2b2`; §9.2 ghi 2e và 2g |
| 10 | **đã đóng** | (P3) Probe `WP-08` sẽ báo sai | Việc của 2d2, kèm cách sửa |
| 11 | **đã đóng** | (P3) TC-89 "1 log" lẫn hai loại log | TC-89 và §5.3 chỉ đếm log bỏ ô |
| 12 | **đã đóng** | (P3) `shp-002` §7.4 thiếu câu chọn vận đơn | Đã chép, có thêm hệ quả "đơn sẽ rơi vào hai ngày" |
| 13 | **đã đóng** | (P3) Nhãn `D-552` A1 còn ⬜ | §5.2, Q15, mục đối chiếu đổi ✅; B1 vẫn ghi là nợ |
| 14 | **đã đóng** | (P3) Đếm nhóm `D-685` không nói mốc | §5.2: theo `OrderStatusHistory.OccurredAtUtc`, có index sẵn |

## Đồ thị và đo

- `graph: codegraph_explore "ReportAdminAppService ClosePeriodAsync RunReconciliationAsync DoiChieuKhoangAsync DoiChieuMotNgayAsync KiemConLechChuaXuLy RepConsistencyCheck DanhDauDaXuLy SoDoiChieu KiemNgay"` → đường gọi và dòng trích ở §4.4 đúng; `DanhDauDaXuLy` chỉ có test gọi. Hôm nay bộ so tồn kho luôn có đủ hai vế, nên hàng "`TonKho`, hôm nay" xác định thật.
- `graph: codegraph_explore "NhatKyAggregate QuyetDinh ReportingAggregationWorker RepRunLog GhiCuaSo HoanTat KetQuaTongHopDto ReportRebuildWorker ChayKhoangAsync"` → luật ghi log as-built, vòng `:134-139`, hai chỗ ném `0015` đúng như §5.4 (vòng 1 #3; #1 mới).
- `graph: codegraph_explore "ViPhamRangBuocDb LaViPhamDuyNhat BoLocViPhamRangBuocDb AddressNormalizer OrderStatusHistory Axis ToStatus OccurredAtUtc"` → khuôn đọc `SqlState` và trường lịch sử đơn có thật. `UX_RepConsistencyChecks_DangMo` chưa có ánh xạ riêng trong `ViPhamRangBuocDb`, đúng như §4.4 nói sẽ ra mã chung nếu không bắt.
- `Grep` `D-686`, `LookbackNgay` trong `rep-001` → 0 kết quả (#1).

## Không kiểm được

- Không chạy bộ test nào. "EF không tự lưu trước câu đếm" vẫn suy từ code; TC-95 là phép đo.
- Khoá đối chiếu và hạn lệnh Npgsql chưa có code; tài liệu đã ghi "chưa đo".

## Ghi chú cho ORCH (không tính là phát hiện)

- `docs/agents/bang-phien-gd3-3.md:62` (hàng `W32-n`) chỉ ghi ký lại `SHP-002`. Bản hỏi người ký nay có bốn tài liệu: `SHP-002`, `REP-002-arch`, `REP-002`, `REP-001`. Nên cập nhật để `W32-2` không mở khi mới ký một bản.

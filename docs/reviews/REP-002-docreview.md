# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (v0.11 — 19/12/2026, 1203 dòng) |
| Ngày · vòng | 19/12/2026 · **vòng 8** (kiểm nhanh phần đổi của v0.11; vòng 7 cùng ngày `DOC-CHANGES` trên v0.10: 1 P1 + 0 P2 + 3 P3) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng **1–1203** (toàn văn) + `docs/nhanh/decisions.md` dòng 595 (`D-567`, tìm vế (4) "chỉ môi trường dev") + code (mục "Nguồn đồ thị") |
| Máy | `check-feature-doc.ps1 -Path <tệp> -WP14` → exit 0, `KET QUA: DAT` (16/16 heading; 18/18 BR có test; mục đối chiếu Nhanh dòng 1118; §15 còn 0 câu `Open`) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đọc toàn văn; đối chiếu bao đóng S §4.2 (291-303) ↔ §7.2 "ba truy vấn" (708) ↔ BR-017 (755) ↔ §11 chuyển đổi `WP-08` (840) ↔ §12 (871-872, 879, 885) ↔ TC-42 ⑪ (978) ↔ dòng tổng (1017); grep `null` khi `CostMissing` / "cả ngày … không commit" / "UoW từng ngày" | 2 P3 (#4, #5) |
| D2 chéo tài liệu / code / D-xx | đồ thị + `Read`: UoW thật của 3 đường ghi, khoá của job / rebuild / chốt kỳ, cổng `0011`; `D-567` (4) | 1 P2 (#1), 1 P3 (#3) |
| D3 cơ chế thực thi | mô phỏng tay bao đóng S cho: ca A (fact `WP-08` ở 28/11, giao + đối soát 05/12, P chưa giao), ca B (L giao 30/11, fact ở 01/12, mở lại tháng 11 rồi rebuild 30/11; thêm L2 giao 29/11 xác nhận 01/12), dòng đổi sang ngày sớm hơn (ca B) và muộn hơn (ca A), dòng đã huỷ, tháng 12 `DaChot` trong ca B, fact `WP-08` có ô đích `DaChot`; thứ tự cổng → xoá → chèn; hội tụ | P1 vòng 7 **đóng**; mở 1 P3 (#2) |
| D4 SQL chạy được | tài liệu **không** có khối `sql`/`powershell`/`bash` (grep ```` ^```(sql\|powershell\|bash\|pwsh\|sh) ```` → 0) | 0 phát hiện |
| D5 test/probe/tệp có thật | đồ thị + `Read`: `ReportingAggregationWorker.cs:65-78`, `ReportRebuildWorker.cs:132-143`, `ReportAppService.cs:259`, `TongHopBaoCaoService.cs:165-177, 277-289, 464-478` — đúng như tài liệu dẫn | 0 phát hiện |
| D6 nhãn tin cậy | đếm lại 79 TC: ✅ 8 (01/03/05/06/09/14/15/33) · 🔶 4 (07/21/24/30) · ⬜ 67 — **khớp** dòng 1017; TC-42 ghi "11 ca" và có đủ ①–⑪ | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14 trên phần đổi; mục "Đối chiếu mô hình Nhanh" dòng 1118 có hàng v0.11 (1202) + dòng `graph:` v0.11 (1183); `check:mermaid` 0 lỗi | 0 phát hiện mới |

### Mô phỏng tay (D3) — tóm tắt

- **Ca A:** S₀ = {05/12} (O nhặt theo `ConfirmedAtUtc`). Nạp đủ 05/12 ⇒ O xếp 05/12; O có fact ở 28/11 (mở) ⇒ nhánh ii, S = {28/11, 05/12}. Fact ở 28/11: O → ô đích 05/12 ∈ S; P chưa giao ⇒ không ô đích ⇒ rời doanh thu. Nạp đủ 28/11 có thể kéo thêm ô `WP-08` khác (dòng giao 28/11, tạo ngày trước) ⇒ lan, nhưng chỉ qua tập ngày hữu hạn (ngày của fact hiện có ∪ ngày mốc giao/xác nhận) ⇒ **hội tụ**. Xoá {28/11, 05/12} rồi chèn ⇒ O một fact ở 05/12, **không** `23505`.
- **Ca B:** S₀ = {30/11}. Nạp đủ 30/11 ⇒ L (mốc giao 30/11, tháng 11 `DaMoLai`) xếp 30/11; fact cũ ở 01/12 (mở) ⇒ S += 01/12. Fact ở 01/12: L2 (giao 29/11) ⇒ ô đích 29/11 ⇒ S += 29/11. Xoá cả ba ô trước rồi chèn ⇒ không `23505` (dòng chuyển sang ngày **sớm hơn**). Tháng 12 `DaChot` ⇒ fact L ở 01/12 rơi nhánh i, giữ nguyên, 01/12 không vào S — đúng `D-114` P4.
- **Dòng đã huỷ** có fact ở ô thuộc S ⇒ không ô đích ⇒ rời doanh thu; ô ngoài S giữ nguyên tới khi backfill (BR-018) — nhất quán.
- **Cổng `0011` cho mọi ô S:** theo nhánh i và quy tắc xếp ngày, dòng nạp mới **không** bao giờ có ô đích `DaChot` (nạp qua mốc giao ∈ D mở ⇒ ô D; nạp qua `ConfirmedAtUtc` ∈ D với mốc giao `DaChot` ⇒ ô D). Cổng chỉ còn là hàng rào TOCTOU — **trừ** fact `WP-08` có ô đích `DaChot` (#2).
- **Rollback:** job một UoW cả lượt (`ReportingAggregationWorker.cs:65-78`) ⇒ lỗi ở ô cuối rollback cả S — khớp TC-42 ⑪ "tiêm lỗi".

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "ReportingAggregationWorker DoWorkAsync unit of work; ReportRebuildWorker window UoW report:tong-hop lock; ReportAppService ChayTongHopAsync"` → worker job: `Begin(requiresNew: true, isTransactional: true)` `:65`, `ChayAsync` `:73`, `CompleteAsync` `:78` (một UoW cả lượt); `ReportAppService.ChayTongHopAsync` `:254-260` gọi `ChayAsync` trong UoW request; rebuild giành `ReportingLockKeys.Rebuild(...)` `:102-103` — **không** giành `report:tong-hop`. Xác nhận bằng `Read` `ReportRebuildWorker.cs:127-143` (một UoW mỗi ngày).
- `graph: mcp__codegraph__codegraph_explore "TongHopBaoCaoService ChayKhoangAsync ChayAsync TryAcquireAsync TenKhoaPhanTan ChanNeuGiaoKyDaChotAsync DeleteDirectAsync InsertManyAsync"` → `ChayAsync` giành `report:tong-hop` `:119`; `ChayKhoangAsync` `:258-263` ghi chú "**KHÔNG GIÀNH KHOÁ** (rebuild gọi dưới `report:rebuild`)"; cổng `ChanNeuGiaoKyDaChotAsync` `:464-478` là **một lệnh đọc thường** (`FirstOrDefaultAsync`, không khoá dòng).
- `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService ClosePeriodAsync PeriodClose lock report:period-close Rebuild Running ChanNeuGiaoKyDaChotAsync SnapshotHash"` → `ClosePeriodAsync` `:190-263` chỉ giành `ReportingLockKeys.PeriodClose(tenant)` `:201-202`, đọc `RptAggDailySales`/fact để băm `TinhHashKyAsync` `:551-564`, rồi `Chot(hash…)` `:258-260` — **không** giành `report:tong-hop` hay `report:rebuild`, không kiểm lượt tổng hợp đang chạy.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | §4.2 dòng 290, 301; BR-017 dòng 755 ("không sửa số kỳ đã chốt"); §12 dòng 867; §8.2 | Cổng `0011` chống ghi vào kỳ chốt là một lệnh **đọc** ở đầu UoW (`TongHopBaoCaoService.cs:466-467`), còn chốt kỳ chỉ giữ `report:period-close` (`ReportAdminAppService.cs:201-202`) ⇒ job (`report:tong-hop`) / rebuild (`report:rebuild`) và chốt kỳ **không** tuần tự hoá. Đường tới lỗi: ngày 03/12 job (T1) qua cổng cho ô 29/11 (tháng 11 còn mở) — đúng ca thường của `D-567` (giao 29/11, đối soát 03/12) và bao đóng S; kế toán chốt tháng 11 (T2) băm `RptAggDailySales` đã commit rồi commit `DaChot`; T1 commit ô 29/11 sau đó ⇒ số tháng 11 đổi **sau** khi chốt, lệch `SnapshotHash`, không lỗi nào. As-built ít lộ vì job chỉ ghi `mốc + 1 → hôm nay`; thiết kế `D-567` + bao đóng S làm job **thường xuyên** ghi ô quá khứ, đúng lúc chốt cuối tháng. Không phải P1: cần hai giao dịch chồng nhau (cửa sổ giây–phút). | Ghi ở §4.2/§12 (hoặc nợ `REP-001` ở §15.1): ghi ô quá khứ phải tuần tự với chốt kỳ — vd `ClosePeriodAsync` giành thêm `report:tong-hop` và khoá rebuild của tenant, hoặc cổng `0011` đọc `RepPeriodCloses` với `FOR SHARE`/advisory lock giữ tới commit. Thêm TC: chốt kỳ chen giữa cổng và commit của lượt job ⇒ một bên chờ/đỏ, số kỳ chốt = số lúc băm. |
| 2 | P3 | §4.2 dòng 297-299; BR-017 dòng 755; §11 dòng 840 | Bao đóng S không nói gì khi "ô đích mới" của một fact đang ở ô thuộc S có mốc giao **và** ngày xác nhận cùng thuộc kỳ `DaChot`. Chỉ fact `WP-08` (theo `CreationTime`) gặp được ca này: ví dụ tháng 11 mở lại, tháng 12 vẫn `DaChot`, rebuild 28/11 có đơn tạo 28/11, giao 03/12, đối soát 05/12. Đọc theo quy tắc xếp ngày ⇒ `Reports:0011` ⇒ cửa sổ rebuild đó đỏ mỗi lần chạy cho tới khi mở tháng 12. Đọc theo "Ô `DaChot` không bao giờ vào S" ⇒ dòng bị xoá khỏi 28/11, không chèn đâu cả ⇒ **thiếu** doanh thu im lặng. Ghi P3 vì §11 nói dữ liệu `WP-08` chỉ ở dev (lưu ý: `D-567` (4) chỉ nói **dòng `Delivered` của `ShpShipments`** là dữ liệu dev, không nói fact `Rpt*`). | Ghi một câu chọn một: ô đích `DaChot` ⇒ `Reports:0011` + log, kèm bước runbook (§11) "rebuild khoảng `WP-08` trước khi chốt kỳ sau"; **cấm** xoá rồi không chèn. Thêm vế vào TC-42 ⑪. |
| 3 | P3 | §12 dòng 879 ("hàng rào cuối, **không** phải đường thường"); §4.2 dòng 300 | Rebuild (`report:rebuild`) và job (`report:tong-hop`) chạy **song song** được (`TongHopBaoCaoService.cs:258-263`). Từ v0.11, S(D) của rebuild gồm cả ô ngoài `[FromDate, ToDate]` (vd 01/12, ô job vừa ghi), S của job lan về ô cũ ⇒ hai giao dịch xoá–chèn cùng ô ⇒ `23505` / lỗi đồng thời của EF ⇒ một bên rollback (an toàn, không đếm đôi), rebuild dừng ở `MotPhan`. Tài liệu chưa nêu đường này. | Ghi ở §12/§8.2: rebuild ‖ job cùng ô ⇒ rollback một bên, chạy lại; hoặc rebuild `DoanhThu` giành thêm `report:tong-hop` khi S vượt khoảng. |
| 4 | P3 | §6.3 dòng 659 | Còn sót đúng chỗ của P3 #2 vòng 7: hàng "Lãi gộp dòng (`LineGrossMarginAmount`)" vẫn ghi "`null` khi `CostMissing`", trong khi §6.1 dòng 594 đã sửa thành "`null` khi `CostAmount` là `null` (`CostMissing` **hoặc** dòng thuộc ô phí `NULL`)". | Chép câu của §6.1 dòng 594 sang §6.3 dòng 659. |
| 5 | P3 | §12 dòng 866; §15.2 dòng 1093 | "ném `0005`/`0008`; cả ngày đó **không** commit" và "cả ngày không commit" trái với "Chiến lược transaction" mới ở §12 dòng 885: job nền **một** UoW cả lượt, `POST /aggregate` UoW request ⇒ lỗi làm **cả lượt** không commit; chỉ rebuild mới là "cả cửa sổ ngày". | Sửa thành "cả lượt (job, `POST /aggregate`) / cả cửa sổ ngày (rebuild) không commit". |

## Không kiểm được

- **D4:** tài liệu không có khối `sql`/`powershell`/`bash`; vòng này không chạy psql. Thứ tự "xoá hết rồi chèn" trong **một** `SaveChanges` phụ thuộc EF sắp lệnh theo UNIQUE index; chưa đo, TC-42 ⑪ (PostgreSQL thật) sẽ bắt.
- **#1:** suy ra từ code (ba khoá khác nhau, cổng là lệnh đọc thường, PostgreSQL `READ COMMITTED` mặc định), **chưa** dựng hai giao dịch chồng nhau để đo.
- Phần lãi gộp và việc chuyển nguồn `DonHang` chưa có code: chỉ kiểm được tính nhất quán nội tại + khớp `D-566`…`D-571`. Không chạy `dotnet test`. Không mở `SHP-002` (nợ `D-567` (5)).

## Vòng trước (vòng 7 — 1 P1 + 0 P2 + 3 P3)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

| # vòng 7 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (dòng `DonHang` đã có fact ở ô mở D′ ≠ D ⇒ `23505`; ca A dữ liệu `WP-08`, ca B mở lại kỳ + rebuild) | đã đóng — §4.2 dòng 292-303 (ba nhánh + bao đóng S, một UoW, cổng → xoá mọi ô → chèn, ngày tăng dần; không "xoá riêng dòng cũ ở D′"); §7.2 dòng 708 (truy vấn thứ ba theo `OrderId`); BR-017 dòng 755; §11 dòng 840 (chuyển đổi `WP-08`: tính lại trong lượt + một lượt rebuild runbook, hệ quả doanh thu ngày cũ đổi); §12 dòng 871-872, 885 (UoW as-built **đúng** code: job một UoW cả lượt, `POST /aggregate` UoW request, rebuild một UoW mỗi ngày); TC-42 ⑪ dòng 978 (ca A, ca B, Σ `Revenue` = Σ fact, tiêm lỗi ⇒ rollback cả S). Mô phỏng tay ca A/ca B/sớm hơn/muộn hơn/huỷ: không `23505`, không đếm đôi, hội tụ. Còn hai lỗ phụ ghi ở #2, #3 vòng 8 | P1 |
| 2 (`LineGrossMarginAmount` `null` chỉ khi `CostMissing`) | đã đóng ở §6.1 dòng 594 + TC-79 dòng 1015; **còn sót** ở §6.3 dòng 659 ⇒ chép lên #4 | P3 |
| 3 (`GetDataQualityAsync` đếm cả fact ô phí `NULL`) | đã đóng — §6.1 dòng 578, §12 dòng 874, TC-79 dòng 1015 ("đếm `CostMissing` = 1 (chỉ dòng của F)") | P3 |
| 4 (TC-71 không nêu kỳ) | đã đóng — TC-71 dòng 1007 "ở ngày thuộc kỳ **mở**/`DaMoLai` (ca kỳ `DaChot` ở TC-79)" | P3 |

> Ghi chú: P1 vòng 7 đóng thật (đọc từng chỗ sửa + mô phỏng, không dựa vào §15.3). #1 vòng 8 (P2) **mới với người kiểm**: có từ thiết kế `D-567` (v0.6), bao đóng S của v0.11 làm job ghi ô quá khứ nhiều hơn; vòng 5–7 bỏ sót. Số TC (79), đếm nhãn và "11 ca" của TC-42 khớp.

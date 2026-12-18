# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp»

**VERDICT: DOC-CHANGES**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (v0.9 — 19/12/2026, có phần chưa commit) |
| Ngày · vòng | 19/12/2026 · **vòng 6** (vòng 5 cùng ngày `DOC-CHANGES` trên v0.7: 1 P1 + 2 P2 + 10 P3; từ đó v0.8 sửa DOCREV vòng 5, v0.9 áp `D-570`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | dòng **1–1169** (toàn văn) + `docs/nhanh/decisions.md` dòng 595 (`D-567`, phần (2)(3)(6)) và 598 (`D-570`, toàn dòng) |
| Máy | `check-feature-doc.ps1 -Path <tệp> -WP14` → exit 0, `KET QUA: DAT` (16/16 heading; 18/18 BR có test; mục đối chiếu Nhanh dòng 1088; §15 còn 0 câu `Open`) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | đọc toàn văn; với từng ràng buộc cấm (cấm `0` thay cho không biết, cấm coi phí `NULL` là `0`, `GrossProfitAmount` không lưu, cấm phân bổ phí về SKU, đường đọc không chạm `OrdOrders`, `DaChot` không sửa) tìm chỗ yêu cầu điều bị cấm; đối chiếu chéo §4.2↔BR-017↔§12↔TC-42 ⑨, §5.1↔§5.2.1↔§5.2.4↔§11, §6.1↔§6.3↔BR-002/003↔TC-16/22/40/41/50/68–77; `Grep` `ChannelFeeSettledAmount`/`ô gộp`/`LG1`/`Currency.Decimals` | 5 P3 mới (#5–#9) |
| D2 chéo tài liệu / code / D-xx | đồ thị + `Read` các `file:dòng` mới của v0.8/v0.9; đối chiếu `D-570` (1)–(6) và `D-567` (2)(3) với thân tài liệu | 1 P3 (#4, `CostPrice.cs:86-87`); phần còn lại khớp (xem "Nguồn đồ thị") |
| D3 cơ chế thực thi | BR-002/006/017 + quy tắc vị trí tất định + 3 cột phí: cái gì đỏ khi vi phạm; mô phỏng tay luồng job `D-567` với 2 vận đơn cùng ngày mốc giao | 1 P2 (#2, tính lại "cả ô" từ cửa sổ `ConfirmedAtUtc`) |
| D4 SQL chạy được | tài liệu **không** có khối `sql`/`powershell`/`bash`. Đo hành vi migration §11 bằng PostgreSQL 17.12 của `docker compose` (`docker exec ecommerce-postgres psql … -c "BEGIN; …; ROLLBACK;"`, 2 lần) | 1 P1 (#1, migration cột `CostMissing` + CHECK đỏ trên bảng có dữ liệu) |
| D5 test/probe/tệp có thật | đồ thị + `Read`: `Order.cs:127,167` (`decimal?`), `AggDailySales.cs:19-44`, `ReportingDbContextModelCreatingExtensions.cs:172-177,189-192,218-219`, `CostEngineService.cs:373-381`, `Currency.cs:19,22`, `TongHopBaoCaoService.cs:44,75-76,119,159-166,341-345,361,391,464-478`; `CostPrice.cs:86-87` **sai** | 1 P3 (#4) |
| D6 nhãn tin cậy | ✅/🔶/⬜ ở §0, §11, §14.1, §14.3, §14.4; đếm lại 77 TC: ✅ 8 (TC-01/03/05/06/09/14/15/33) · 🔶 4 (TC-07/21/24/30) · ⬜ 65 — **khớp** dòng 990; NFR-001…010 mỗi cái có TC | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | `design-doc-guidelines.md` §5 #1–#14 (NFR có ngưỡng; guard sai §3.1; khoá `report:tong-hop`; tiền `decimal`/`Money`; UNIQUE NND trên bảng multi-tenant; Mermaid không `;`/`<...>`, `check:mermaid` 0 lỗi); mục "Đối chiếu mô hình Nhanh" dòng 1088 có hàng v0.8/v0.9 + dòng `graph:` | 0 phát hiện mới |

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "AggDailySales ConfigureReporting CK_RptAggDailySales_Tien_KhongAm Order ChannelFeeAmount ShippingFeeActual CostEngineService Currency.Vnd"` → `RptAggDailySales` (`AggDailySales.cs:19-44`) 10 thuộc tính, **0** cột phí — khớp nhãn ⬜ §5.1 dòng 419; `Currency.Vnd` `Currency.cs:19`, `Usd` `:22`; `Order`/`OrderLine` (`Order.cs:808-897`, `Quantity` `int` `:832`, `LineTotal` gồm `TaxAmount` `:840`). `Read` theo sau: `Order.cs:127` `decimal? ShippingFeeActual`, `:167` `decimal? ChannelFeeAmount` (nullable — khớp quy tắc "`NULL` không góp" §5.2.1); `CostEngineService.cs:373-381` ném khi tiền tệ khác VND — khớp §5.2.2; `ReportingDbContextModelCreatingExtensions.cs:83-88` (CHECK fact), `:172-177` (`CK_RptAggDailySales_Tien_KhongAm`), `:189-192` (UNIQUE ngày/nguồn), `:218-219` (NND viết tay) — khớp; `CostPrice.cs:86` = `DaDuyet`, "giá vốn `0` hợp lệ" ở `:103-112` ⇒ #4.
- `graph: mcp__codegraph__codegraph_explore "TongHopBaoCaoService TinhNgayAsync delete RptFactSalesLine RptAggDailySales BusinessDate Nguon"` → `ChayKhoangAsync` (`TongHopBaoCaoService.cs:266-323`): cổng `0011` `:270`, `DELETE` **theo cả ngày** `:277-278` rồi `INSERT` chỉ các dòng vừa tính `:280-290`; `TinhNgayAsync` `:334-413` chỉ nạp chứng từ của cửa sổ ngày `:341-345`; `FactSalesLine.TuSuKien` `:69-154` (cho `Quantity = 0`, `:106-108`). `Read` `:115-180`: `ChayAsync` cùng khuôn (`:159-161` cổng, `:165-166` `DELETE`, `:168-177` `INSERT`) ⇒ khuôn "xoá cả ô rồi chèn tập vừa nhặt" là cơ sở của #2.
- Vòng 5 (vẫn còn hiệu lực, không đo lại): `CostPriceContracts.cs:34,37` (`AmountValue` + `CurrencyCode`), `CostPriceLookupAdapter.cs:76-80,93-99`, `Shipment.cs:37-41,298,381-390`, `ReportsController.cs:21,37-39,64-67`, `eCommerceConsts.cs:340-361`.
- Đo PostgreSQL (D4, PostgreSQL 17.12): bảng tạm 2 dòng `cost NULL` → `ADD COLUMN cost_missing boolean NOT NULL DEFAULT false` → `ADD CONSTRAINT … CHECK (cost_missing = (cost IS NULL))` ⇒ `ERROR: check constraint "ck_pair" … is violated by some row`; cùng kịch bản với `DEFAULT true` ⇒ `ALTER TABLE` thành công; `SELECT count(*) FROM "RptFactSalesLines"` trên DB dev = **821** dòng. Cả hai khối trong `BEGIN … ROLLBACK`.

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P1 | §5.2.2 dòng 463/471-473; §11 dòng 813 | Migration `WP-32` thêm `CostMissing bool` + CHECK `CostMissing = (CostUnitAmount IS NULL)` vào `RptFactSalesLines` **đã có dữ liệu**, nhưng tài liệu không nói giá trị của dòng cũ (default/backfill). Đường tới lỗi: `be` khai `public bool CostMissing` ⇒ EF sinh `AddColumn<bool>(nullable: false, defaultValue: false)` + `AddCheckConstraint` ⇒ mọi dòng cũ có `CostUnitAmount NULL` + `CostMissing false` ⇒ PostgreSQL từ chối thêm CHECK (đo thật: `check constraint … is violated by some row`; DB dev có 821 dòng fact) ⇒ migration **không triển khai được** ở mọi môi trường đã chạy `WP-08`. Bộ integration dùng schema trên DB rỗng nên không bắt được. Lỗi ồn (DDL rollback), không sai số im lặng. | §11 + §5.2.2 ghi rõ: cột thêm `NOT NULL DEFAULT true` (dòng cũ = "chưa chụp giá vốn" ⇒ `CostMissing = true` đúng BR-002, không cần backfill SQL); hoặc nêu thứ tự khác cùng nghĩa. Thêm TC: áp migration lên bảng fact đã có dòng ⇒ thành công, dòng cũ `CostMissing = true` (đỏ nếu mặc định `false`). |
| 2 | P2 | §4.2 dòng 294; §7.2 dòng 687; BR-017 dòng 734; TC-42 ⑦ dòng 953 | Job "nhặt vận đơn theo `ConfirmedAtUtc`" (port lọc **chỉ** "`ConfirmedAtUtc` trong cửa sổ job", §7.2) và "xoá–chèn **cả ô**" mọi ô bị chạm. Làm đúng hai câu đó thì mất doanh thu: S1 có mốc giao 30/11 và xác nhận 30/11 ⇒ lượt 30/11 ghi S1 vào ô 30/11; S2 có mốc giao 30/11 và xác nhận 01/12 ⇒ lượt 01/12 nhặt S2, ô 30/11 bị chạm ⇒ xoá cả ô 30/11 (khuôn `TongHopBaoCaoService.cs:165-170`) rồi chèn tập vừa nhặt (chỉ S2) ⇒ **S1 biến khỏi doanh thu 30/11, không lỗi, không cảnh báo**. TC-42 ⑦ chỉ có một vận đơn nên không bắt được. (Có từ v0.6/`D-567` (3); vòng 5 bỏ sót. Xếp P2 vì "tính lại" có thể hiểu là tính lại toàn bộ và port do `arch` chốt, nhưng hợp đồng lọc ở §7.2 không đủ để tính lại cả ô.) | Ghi ở §4.2/BR-017: tính lại ô `(D, DonHang)` phải nạp **mọi** dòng có `BusinessDate = D` (port thêm truy vấn theo khoảng mốc giao `[D, D+1)` UTC+7, hoặc job chỉ xoá/chèn các dòng `SourceLineId` vừa nhặt rồi tính lại tổng ô từ fact). Sửa cột "Điều kiện lọc" §7.2 cho khớp. Thêm TC-42 ⑩: S1 + S2 như trên ⇒ ô 30/11 = S1 + S2 (đỏ nếu chỉ còn S2). |
| 3 | P2 | §5.2.1 dòng 442; §11 dòng 813; §12 (thiếu dòng); §10 dòng 802 | Dòng read-model có **trước** migration `WP-32` (ô phí `NULL`, fact `CostMissing`) chỉ sửa được bằng "tổng hợp lại khoảng này" (`POST /aggregate`). Với ngày thuộc kỳ `DaChot` (có từ `WP-26`), đường đó ném `Reports:0011` (`TongHopBaoCaoService.cs:159-161`) ⇒ lãi gộp mọi kỳ đã chốt trước `WP-32` là `null` vĩnh viễn, trong khi UI bảo người dùng làm việc bị chặn. Cờ `CostMissing` của dòng cũ còn hiện nhãn *"chưa có giá vốn — xem PRC-001"* (D5) dù giá vốn có thể đã duyệt ⇒ kế toán sửa ở Pricing mà số không đổi. Cách duy nhất là mở lại kỳ rồi rebuild, mà rebuild tính lại doanh thu từ nguồn **hiện tại** (huỷ muộn, D-567) ⇒ có thể đổi số kỳ đã chốt — tài liệu không nói. | Thêm một dòng §12 + quyết định (hỏi `decider` nếu cần): (a) chấp nhận "kỳ chốt trước `WP-32` không có lãi gộp" + nhãn riêng (vd `ReadModelBeforeGrossMargin`) thay cho "cần tổng hợp lại"/"xem PRC-001"; hoặc (b) quy trình mở lại kỳ + rebuild, nói rõ doanh thu kỳ có thể đổi. Thêm TC tương ứng. |
| 4 | P3 | §5.2.2 dòng 471 | Dẫn `CostPrice.cs:86-87` cho "giá vốn `0` hợp lệ"; dòng 86 là `DaDuyet`, chỗ đúng là `:103-112` (`if (amount.IsNegative)`, chú thích "giá vốn `0` là hợp lệ"). | Sửa thành `CostPrice.cs:103-112`. |
| 5 | P3 | §6.1 dòng 560; TC-50 dòng 961 | §6.1 nói tiền của `GrossMarginReportDto` "tính bằng **chỉ phép trừ** … ⇒ **không** làm tròn", TC-50 đòi "trả đúng `CostAmount` **đã ghi**"; nhưng với khoảng `[TuNgay, DenNgay]` tuỳ ý không có `CostAmount` nào đã ghi (fact chỉ có `CostUnitAmount`, snapshot theo kỳ cố định) ⇒ `CostAmount` của DTO phải tính lúc đọc `Σ IRoundingPolicy.Round(CostUnitAmount × Quantity)`, tức có làm tròn (lần đầu, không phải "lại"). Người làm theo câu "không làm tròn" có thể cộng tích chưa làm tròn (TC-48/49 sẽ bắt). | Ghi ở §6.1/§6.3: tiền giá vốn dòng tính ở hàm thuần lúc đọc, làm tròn **một lần** theo D9/`D-566` (3); "chỉ phép trừ" chỉ áp cho `GrossProfitAmount`. Sửa TC-50 thành "không làm tròn lại tổng đã cộng". |
| 6 | P3 | §6.1 dòng 575 | Điều kiện của `CauNoi` là "không lọc `Sku` và `CostMissing = false"`, thiếu `FeesNotAggregated = false`; khi có ô phí `NULL` thì `GrossProfitAmount = null` (dòng 568) nên đẳng thức cầu nối không thể thoả. | Thêm `FeesNotAggregated = false` vào điều kiện `CauNoi` (và TC-70). |
| 7 | P3 | TC-40 dòng 951; BR-002 dòng 719; §6.3 dòng 635 | TC-40 đòi kết quả mang `ChannelFeeSettledAmount = null`, BR-002 nói "`ChannelFeeSettledAmount` = `NULL` + cờ"; nhưng `GrossMarginReportDto` §6.1 **không** có trường này và §0.1 D13/§5.2.4 dòng 504 gọi nó là "ghi chú kế hoạch". QA viết TC-40 sẽ phải tự thêm trường. | Hoặc thêm `ChannelFeeSettledAmount` (luôn `null` ở v1) vào §6.1, hoặc bỏ vế đó khỏi TC-40/BR-002, chỉ giữ `SettlementPending = true`. |
| 8 | P3 | TC-41 dòng 952 | "Phí sàn có settlement ⇒ dùng **số thực** + `SettlementPending = false`" không dựng được ở v1: §5.2.1 dòng 438 định nghĩa `SettlementPendingCount` v1 = số đơn có `ChannelFeeAmount` khác `NULL`, `REC-002` chưa có code, không cột phí thực nào trong `REP-002` (`D-570` (3)). TC này mâu thuẫn với định nghĩa v1, không phải ca của `WP-32`. | Ghi TC-41 "chờ `REC-002` — ngoài `WP-32`" (hoặc chuyển sang `REP-003`/`REC-002`). |
| 9 | P3 | TC-22 dòng 933 | "dòng con `CostMissing` ⇒ **ô gộp** `CostMissing`" nhưng `RptAggDailySales` (§5.2.1) không có cột `CostMissing`; theo `D-570` cờ được tính lúc đọc (DTO) hoặc nằm ở `RptGrossMarginSnapshot`. | Đổi TC-22 thành "dòng fact `CostMissing` ⇒ snapshot kỳ `CostMissing = true` **và** DTO kỳ/điểm `CostMissing = true`", hoặc ghi là trùng TC-60/TC-73. |

## Không kiểm được

- **D4:** tài liệu không có khối `sql`/`powershell`/`bash`. Chỉ chạy 2 khối **của người kiểm** (đo P1 #1) trong `BEGIN … ROLLBACK`; chưa sinh migration EF thật (chưa có code `WP-32`), chuyện EF sinh `defaultValue: false` cho `bool` không null là hành vi chuẩn của EF Core, chưa đo trong repo.
- **Phần lãi gộp** (`RptGrossMarginSnapshot`, cột giá vốn/phí, `GetGrossMarginAsync`, `GrossMarginReportDto`, port mốc giao `ShippingHub`) **chưa có code**: chỉ kiểm được tính nhất quán nội tại + với `D-566`…`D-570`. Số học TC-68 (`100000 − 60000 − 5000 − 15000 = 20000`), TC-69 (`LineGrossMarginAmount A = 60000 − 30000 = 30000`), TC-70 (`(30000 + 10000) − 4000 − 5000 − 15000 = 16000`; và `RevenueNet = 100000 − 4000 = 96000`, `96000 − 60000 − 20000 = 16000`) đã tính tay — **khớp**.
- Không chạy lại `dotnet test`: nhãn ✅ "`Wp08BaoCaoTests` xanh" (§14.3) là số đo có sẵn của repo.
- Không mở `SHP-002` (nợ `D-567` (5) — tài liệu ghi rõ chưa sửa, đúng phạm vi).

## Vòng trước (vòng 5 — 1 P1 + 2 P2 + 10 P3)

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. -->

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (giá vốn bỏ mất loại tiền) | đã đóng — §5.2.2 dòng 463 guard `CurrencyCode` khác VND/`null` ⇒ `NULL` + `CostMissing` + `Warning`, không quy đổi, không ném; §6.3 dòng 631 `Money.Cua(…, Currency.Vnd)`; BR-002 dòng 719; §12 dòng 849; §13 dòng 899; TC-63 dòng 974 (USD, `null`, `"vnd"`) | P1 |
| 2 (vị trí fact phụ thuộc lúc chạy, `23505` khi rebuild sau chốt) | đã đóng — §4.2 dòng 291-293, BR-017 dòng 734 (dòng đã có fact ở ô `DaChot` giữ nguyên, không tính ô là bị chạm), §12 dòng 848, §13 dòng 900, TC-42 ⑨ dòng 953; đã mô phỏng tay cả chiều mở lại kỳ (`DaMoLai`): không ra `23505` | P2 |
| 3 (`RptGrossMarginSnapshot` thiếu cột/CHECK) | đã đóng — §5.2.4 dòng 489-492 (`CostAmount`, `CostMissing`, `GrossProfitAmount` không lưu), dòng 498-499 (2 CHECK, ca `Σ Quantity = 0` vẫn đạt), ERD dòng 408-410, §11, TC-64 | P2 |
| 4 (cạnh `EXT` trỏ hàm thuần) | đã đóng — §4.3 dòng 329 `EXT -.-> P1` | P3 |
| 5 (INDEX 2 cột không tồn tại) | đã đóng — §5.2.1 dòng 447 | P3 |
| 6 (số dòng `KeyPrefix`) | đã đóng — §8.2 dòng 762 `:249,264` | P3 |
| 7 (TC-35 phủ `NFR-007`) | đã đóng — TC-35 dòng 946 phủ `D-172`, §1 Trigger (c) | P3 |
| 8 (AC "CHECK chặn `0`") | đã đóng — §14.3 dòng 1005 | P3 |
| 9 (D4/BR-004 thiếu ngoại lệ `CostUnitAmount` kỳ) | đã đóng — §0.1 D4 dòng 74, BR-004 dòng 721 | P3 |
| 10 (UNIQUE thiếu `NULLS NOT DISTINCT`) | đã đóng — §5.2.4 dòng 497 + TC-65 dòng 976 | P3 |
| 11 ("phủ 10 NFR" không đúng) | đã đóng — TC-66 (NFR-003), TC-67 (NFR-009); dòng 990 liệt kê đủ 10 | P3 |
| 12 (`Currency.Decimals`) | đã đóng — `Grep` 0 kết quả; §6.3, BR-005, Q13 dùng `DecimalDigits` | P3 |
| 13 (`Shipment.cs:38-41`) | đã đóng — §4.2 dòng 297 `:37-41` | P3 |

> Ghi chú: cả 13 phát hiện vòng 5 đã đóng (đọc từng chỗ sửa, không dựa vào §15.3). P1 #1 và P2 #3 vòng này **mới**, đến từ phần migration của v0.8/v0.9 (cột `CostMissing` trên fact, 3 cột phí). P2 #2 có từ v0.6 (`D-567` (3)) nhưng vòng 5 bỏ sót. P3 #5–#9 đến từ `D-570` (v0.9) và các TC cũ không được sửa theo.

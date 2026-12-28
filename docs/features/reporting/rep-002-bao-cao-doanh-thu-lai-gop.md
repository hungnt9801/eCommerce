# `REP-002` — Báo cáo doanh thu và lãi gộp

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `REP-002` |
| **Module** | **Reporting** (`modules/Reporting/…`) — ✅ **đã có code** (`WP-08`): **doanh thu** đã chạy; **lãi gộp** có API và màn từ `WP-32` (cuối tệp, "Trạng thái triển khai") |
| **Giai đoạn** | **GĐ3 — Điều hành** — `docs/implementation-plan.md:437` |
| **Ưu tiên** | **Must have** — báo cáo số 1 mà kế toán trưởng/điều hành mở mỗi ngày |
| **Trạng thái** | 🟡 `Draft` — chờ review (**đỏ cứng** `D-114` §2.1: **không** code mới khi chưa duyệt) |
| **Người viết / người review** | *(điền)* / **Kế toán trưởng + Kiến trúc trưởng** |
| **Phiên bản / ngày** | `v0.24 — 28/12/2026`: chỉ đổi nhãn trạng thái theo code và test, không đổi nội dung chờ ký. `v0.23`: chép `D-717` (3), khớp code sửa sau review (`b5abffda`, `6a44893b`) và màn lãi gộp. `v0.22`: chép `D-714`, khớp code `D-711`…`D-713` và lát 2e. `v0.21`: chép `D-711`, `D-713`, sửa nợ DOCREV vòng 12. `v0.20`: khớp code lát 2d2b, 2g, chép `D-710`, thêm mục "Trạng thái triển khai" ở cuối tệp. `v0.19`: chép `D-707`, `D-708`, `D-709` và DOCREV vòng 11 #4. `v0.18`: chép `D-706` và làm rõ hai `Warning` của BR-017. `v0.17`: sửa theo DOCREV vòng 10 và `D-705`. `v0.16` chép câu trả lời của người (`D-697`…`D-702`, [biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md)) vào `v0.15`, bản đã ký cùng ngày. Thiết kế kỹ thuật: [`REP-002-arch.md`](./REP-002-arch.md). Từng bản đổi gì: §15.3 |
| **Tài liệu liên quan** | `REP-001` (read-model nền + vận hành `WP-26` — **đã có code**) · `REP-003` · `ACC-001` · `XC-001` · `XC-003` · `XC-005` · `XC-006` · `PRC-001`/`PRC-002` (giá vốn — **đã có** cửa ghi + duyệt + động cơ + port đọc `ICostPriceLookup`, `WP-17`) · `SAL-002`/`SAL-003`/`SAL-006` · `SHP-002` · `REC-002`/`REC-003` · `docs/implementation-plan.md` |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `REP-002` trả lời hai câu hỏi tiền bạc: **doanh thu thuần** và **lãi gộp** — theo **ngày/tháng × nguồn** (bán lẻ · đơn hàng)
và (lãi gộp, từ `WP-32`) theo **SKU** của kỳ. Số liệu **không** tính lúc người dùng mở báo cáo: đọc **read-model `Rpt*`** của `REP-001`.
Tài liệu chốt **công thức từng chỉ tiêu**, **cách xử lý chỗ chưa biết** (giá vốn **chỉ dòng đã duyệt** mới dùng được, động cơ giá vốn **mặc định tắt**; snapshot thuế suất **chưa có trên dòng đơn**),
và **cách từ chối trả số sai** (không bao giờ hiện `0` thay cho *chưa biết*).

**Vì sao phải có tài liệu riêng (không gộp vào `REP-001`):** `REP-001` chốt **hạ tầng** read-model;
`REP-002` chốt **ngữ nghĩa kế toán** của doanh thu và lãi gộp. Ngữ nghĩa này là nơi dễ sai nhất và **sai thì không ai phát hiện** —
ví dụ *lãi gộp = 0 vì chưa có giá vốn* trông y như *hoà vốn*.

**Hiện trạng thật của code** (đối chiếu `codegraph_explore` + `Read` ngày 24/11/2026, **cập nhật 19/12/2026** sau `WP-17`/`WP-26` — nguồn ở mục *Đối chiếu mô hình Nhanh* cuối tài liệu):

| Hạng mục | Hiện trạng | Bằng chứng (đường dẫn thật) |
|---|---|---|
| Module `Reporting` | ✅ 4 project, 2 worker (`ReportingAggregationWorker`, `ReportRebuildWorker` của `WP-26`) | `modules/Reporting/eCommerce.Reporting.Application/ReportingApplicationModule.cs:36,39` |
| Bảng read-model | ✅ **8 bảng `Rpt*`** (`WP-08`) + **3 bảng vận hành `Rep*`** (`RepRunLogs`, `RepConsistencyChecks`, `RepPeriodCloses` — `WP-26`, thuộc `REP-001`) | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:313-334` · `Migrations/20261104033300_Wp08_BaoCao_Reporting` · `Migrations/20261126181842_Wp26_VanHanh_BaoCao` |
| Chốt kỳ (`WP-26`) | ✅ `RepPeriodClose` (`Mo → DangChot → DaChot → DaMoLai`); job **ném `Reports:0011`** khi ngày giao kỳ `DaChot`, **trước** `DELETE` | `modules/Reporting/eCommerce.Reporting.Domain/VanHanh/RepPeriodClose.cs:51-140` · `TongHopBaoCaoService.cs:159-161,464-478` |
| API doanh thu | ✅ `GET /api/v1/reports/revenue` | `src/eCommerce.HttpApi/Controllers/ReportsController.cs:37-39` |
| DTO doanh thu | ✅ `BaoCaoDoanhThuDto` + `DiemDoanhThuDto` + `DinhNghiaTien` | `modules/Reporting/eCommerce.Reporting.Application.Contracts/ReportingDtos.cs:20-70` |
| Tiền / số lượng | ✅ `numeric(18,2)` / `numeric(18,3)` trên fact | `modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/ReportingDbContextModelCreatingExtensions.cs:102-107` |
| Nguồn doanh thu | ✅ POS `RetailBill` (`Status = Completed`) + `Order` (`!IsCancelled`) | `modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:341-345` |
| Công thức doanh thu | ✅ `Σ thành tiền dòng − chiết khấu chứng từ`, VAT tách riêng | `modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TongHopDoanhThu.cs:72-100` · `ReportingConsts.cs:13-15` |
| Job tổng hợp | ✅ thay thế theo ô `(ngày, nguồn)`, chạy lại không nhân đôi. Từ `WP-32`: nhịp **5 phút** theo Setting, lượt tự động đọc lại 3 ngày và luôn gồm ngày của mốc (`D-686`, `D-711`, §4.2), chạy host rồi từng tenant. Trước `WP-32`: nhịp 15 phút, chỉ chạy `mốc + 1 → hôm nay` nên sót chứng từ phát sinh sau lượt đầu của ngày | `TongHopBaoCaoService.cs:131-280` · `KhoangTongHop.cs:43-61` · `ReportingAggregationWorker.cs:50-166` |
| Khoá phân tán | ✅ `report:tong-hop` (module sinh, không tiền tố) + 3 khoá vận hành `WP-26` | `TongHopBaoCaoService.cs:44,119` · `ReportingLockKeys.cs:12-24` |
| **Giá vốn (nguồn)** | ✅ `Pricing` (`WP-17`): cửa ghi + duyệt `ICostPriceAdminAppService` (`CreateAsync` tạo dòng **chưa duyệt**, `ApproveAsync`), động cơ bình quân gia quyền di động (`CostEngineService` + hàm thuần `TinhBinhQuanGiaQuyenDiDong`, nhật ký `PrcCostEngineRuns`), cột `NguonTinh` (`CostPriceSource`), **port đọc `ICostPriceLookup`** chỉ trả dòng **đã duyệt** (Host resolve được từ `WP-32` lát 2b — §7.2, `D-688`). 🔶 Động cơ **mặc định tắt** (`Pricing:GiaVonDongCo = false`); `PRC-001` `Q4` (duyệt 2 bước) vẫn `Open` | `modules/Pricing/eCommerce.Pricing.Application.Contracts/CostPriceContracts.cs:108-141` · `eCommerce.Pricing.Application/CostPriceLookupAdapter.cs:15-84` · `eCommerce.Pricing.Domain/TinhBinhQuanGiaQuyenDiDong.cs:66-72` · `CostEngineRun.cs:35` · `PricingChinhSach.cs:28-41` · `Migrations/20261128052137_Added_Pricing_CostEngine` |
| **Lãi gộp** | ✅ API có từ `WP-32` lát 2e (`7d64970c`); màn Web Admin có từ `W32-3` (`bc322504`). Trước `WP-32`: không cột, không hàm tính lãi gộp | `ReportAppService.cs:268-352`, `TongHopLaiGop.cs`, `TinhLaiGop.cs` |
| Chiều **kênh / shop** | ❌ không có trong read-model (chỉ `Nguon` 3 giá trị) | `modules/Reporting/eCommerce.Reporting.Domain/BaoCao/DongBanHang.cs:13-27` |
| Snapshot **thuế suất** dòng đơn | 🔶 có `VatPercent`/`VatAmount` trên fact; `OrderLine` **không** có `TaxRate`/`TaxClassificationId` | `FactSalesLine.cs:56-58` · `AnhXaNguonBanHang.cs:87-103` |
| **Xuất file** | 🔶 CSV dựng ở **FE**; **không** endpoint/nhật ký server | `apps/admin-web/lib/report.ts:81,93` |
| Độ tươi dữ liệu | ✅ có `DaTongHop` + `NgayTongHopMoiNhat`; `AsOfUtc`/`IsStale` có từ `WP-32` lát 2g (`D-686`) | `ReportingDtos.cs:60-75` · `ReportAppService.cs:73,608` |
| Mã lỗi | ✅ `eCommerce:Reports:0001–0017` (`WP-26` thêm `0010–0017`); `WP-32` thêm `0018`, `0021` | `modules/Reporting/eCommerce.Reporting.Domain/ReportingErrorCodes.cs:14-74` |
| Quyền | ✅ `eCommerce.Reports` + `.Aggregate`; `WP-26` thêm `.Rebuild`/`.PeriodClose`/`.PeriodReopen`/`.Reconcile` (thuộc `REP-001`); `WP-32` thêm `.GrossMargin` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:344-368` |

⇒ 🔴 **Hệ quả thẳng:** **doanh thu** đã có code từ `WP-08` (2 nguồn, ngày/tháng — **chưa** có chiều SKU/kênh/shop);
**lãi gộp** đã có code từ `WP-32` và dùng nguồn giá vốn có sẵn: `REP-002` **tiêu thụ** giá vốn `PrcCostPrices` (chủ = `Pricing`, `D-186`) **chỉ** qua port **`ICostPriceLookup.GetApprovedCostManyAsync`** (dòng đã duyệt — `D-177` ④), **KHÔNG** đọc `IRepository<CostPrice>`, **KHÔNG** dựng nguồn giá vốn thứ hai; `RptGrossMarginSnapshot` chỉ là **read-model báo cáo**, không phải nguồn giá vốn. Snapshot thuế suất (`SAL-002` **đã có code** — `CheckoutAppService.cs:39,59`; phần **snapshot thuế suất trên `OrderLine`** (`TaxRate`/`TaxClassificationId`) **chưa có**) chỉ cần cho **chiều tách thuế suất** (A5), **KHÔNG** cho công thức lãi gộp (`Q4` đã đóng — `D-48` + `D-114` P3).
Tài liệu **không** che các khoảng trống: chúng là **cờ dữ liệu** + **lỗi từ chối** (§6, §12).

**Phạm vi:**
- ✅ **Chỉ tiêu doanh thu** (thành tiền dòng, chiết khấu chứng từ, doanh thu, VAT) — as-built, công thức một chỗ.
- ✅ **Read-model đang dùng**: `RptFactSalesLines` → `RptAggDailySales`; API đọc bảng gộp.
- ✅ **Job tổng hợp** thay thế theo `(ngày, nguồn)`, khoá phân tán, idempotent (thuộc `REP-001`).
- ✅ **Lãi gộp** (giá vốn, lãi gộp, biên lãi gộp) — có code từ `WP-32`: tiêu thụ giá vốn qua **`ICostPriceLookup`**, chụp snapshot theo **ngày bán** (kế toán đã chốt `D-114` P2/P3, `D-177` ③–⑤).
- 🔶 **Lãi gộp theo SKU**: ✅ hàng SKU của kỳ, tính lúc đọc từ `RptFactSalesLines` (`HangSku`, §6.1); ⬜ tầng ngày × SKU lưu sẵn và bảng `RptGrossMarginSnapshot` (**read-model báo cáo**, không phải nguồn giá vốn) chưa có, bảng này **hoãn khỏi `WP-32`** (`D-699`, §5.2.4).
- ⬜ **Xuất có nhật ký server** — **thuộc `ACC-001`**, **không** trong `REP-002`; as-built chỉ CSV ở FE.
- 🔶 **Chỗ chưa biết** (`CostMissing`, `TaxSnapshotMissing`, `SettlementPending`) ⇒ `null` + cờ + cảnh báo: ✅ `CostMissing`, `SettlementPending` ở lãi gộp (`WP-32`); thuế suất mới **đếm** dòng thiếu ở `data-quality`, chiều tách thuế suất ⬜ (A5); *chưa tổng hợp ≠ 0 đồng* (`DaTongHop`) ✅.

**Không nằm trong phạm vi:** hạ tầng read-model (`REP-001`); tồn kho/hiệu suất kênh (`REP-003`); định giá tồn kho (`PRC-001`);
settlement sàn (`REC-002`); đối soát COD (`REC-003`, `D-173`); báo cáo theo giờ/flash-sale (`D-174`, `D-156`); hoá đơn/Mẫu 01 (`EINV-001`/`ACC-001`);
ghi ngược module nguồn (**cấm**); dashboard BI ngoài (chỉ chốt hợp đồng dữ liệu).

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **D1** | Đường đọc doanh thu chỉ chạm `RptAggDailySales`; **cấm** query `PosRetailBills`/`OrdOrders` trong đường đọc doanh thu | (a) query nguồn khi mở báo cáo · (b) view · (c) read-model | (a) bị cấm bởi `docs/implementation-plan.md:213`; (b) `REFRESH` khoá bảng, không watermark; (c) as-built | Báo cáo có **độ trễ theo job** ⇒ phải hiện `DaTongHop`/`NgayTongHopMoiNhat` |
| **D2** | **Độ tươi do JOB quyết định** — đường đọc không kích hoạt tổng hợp | (a) làm mới khi mở · (b) job theo nhịp · (c) job + nút chạy tay | (a) request đầu tiên phải quét nguồn ⇒ p95 không đoán được, tranh tài nguyên bán hàng; (b)+(c) as-built | `AsOfUtc`/`IsStale` ✅ có từ `WP-32` lát 2g (`D-172`, `D-686`) — additive, nullable |
| **D3** | **Hai tầng**: `RptFactSalesLines` (dòng chứng từ) → `RptAggDailySales` (ngày × nguồn) | (a) một bảng, gộp lúc đọc · (b) chi tiết + gộp sẵn | (a) `GROUP BY` mỗi lần mở ⇒ nặng; (b) as-built | Ghi cả hai cùng UoW; test đẳng thức tổng báo cáo = Σ chứng từ |
| **D4** | **Chỉ lưu số CỘNG ĐƯỢC**; tỉ lệ (biên lãi, AOV) tính **lúc truy vấn** | (a) lưu sẵn tỉ lệ · (b) lưu tiền/SL rồi chia | Tỉ lệ **không cộng được** qua nhóm ⇒ tổng tháng lệch tổng ngày | Cấm thêm cột tỉ lệ vào fact. **Ngoại lệ tường minh** (`D-569`): `RptGrossMarginSnapshot.CostUnitAmount` (đơn giá bình quân của kỳ) là cột **chỉ hiển thị**, **cấm** làm đầu vào tính tiền/cộng gộp — không được xoá cột này nhân danh D4. Bảng này hoãn khỏi `WP-32` (`D-699`) |
| **D5** | Thiếu giá vốn ⇒ lãi gộp `NULL` + cờ `CostMissing`, **TUYỆT ĐỐI không ghi `0`** | (a) `0` · (b) chặn cả báo cáo · (c) `NULL` + cờ | `0` không phân biệt được với *hoà vốn thật* | ✅ `WP-32`; UI ẩn cột, hiện nhãn *chưa có giá vốn — xem PRC-001*. Ngoại lệ `D-571` (3): fact thuộc ô phí `NULL` (tổng hợp trước `WP-32`) **không** bật `CostMissing`/nhãn PRC-001 mà bật `FeesNotAggregated` (kỳ mở) hoặc `ReadModelBeforeGrossMargin` (kỳ `DaChot`) — §6.1 |
| **D6** | Xuất lãi gộp **TỪ CHỐI** khi thiếu giá vốn (`BatBuocCoGiaVon = true`) | (a) cột trống · (b) `0` · (c) từ chối + mã lỗi | File đã xuất được lưu/gửi/in/ký; cột `0` là sai vĩnh viễn | 🔶 phần CSV ở FE ✅ (`W32-3`), phần xuất server ⬜; `Q11` đã đóng: CSV ở FE **không** xuất cột lãi gộp khi `CostMissing`; xuất có audit thuộc `ACC-001`. Luật này chỉ cho đường **xuất**: đường **xem** mặc định `BatBuocCoGiaVon = false` (`D-689`, §6.1) |
| **D7** | Doanh thu tách khỏi thuế; **KHÔNG** tính lại thuế theo cấu hình hiện tại | (a) tính lại theo `TaxRateSchedule` · (b) dùng số đã chốt | (a) phá `XC-006` D3/BR-002: đổi cấu hình không làm đổi chứng từ cũ | Số VAT luôn khớp chứng từ |
| **D8** | Tiền `decimal`; cấm `==` trên tiền; cấm `double`/`float` | (a) `double` · (b) so `==` | Kế thừa `XC-001` BR-003/BR-008 | Reporting as-built dùng `decimal` + `Math.Round(..., 2, AwayFromZero)`; `eCommerce.Kernel.Money.Money` **đã có** (`shared/eCommerce.Kernel/Money/Money.cs:23`) — phần lãi gộp dùng (`TinhLaiGop.cs:19-54`) |
| **D9** | Không làm tròn lại ở tầng báo cáo — cộng số đã chốt | (a) làm tròn tổng kỳ · (b) `Σ` dòng đã làm tròn | Làm tròn lại ⇒ báo cáo khác chứng từ | Báo cáo và Mẫu 01 dùng cùng số. Giá vốn (`D-566`): đơn giá chụp **không** làm tròn; làm tròn **một lần** ở tiền giá vốn dòng qua `IRoundingPolicy`; kỳ = Σ dòng đã làm tròn |
| **D10** | Fact khoá `(TenantId, Nguon, SourceLineId)` (chống nhân đôi) + **thay thế** theo `(ngày, nguồn)` | (a) upsert có version · (b) xoá–chèn theo ngày | (b) as-built: chạy lại không nhân đôi | Mất lịch sử từng lần sửa trong ngày (nguồn sự thật ở chứng từ) |
| **D11** | Cách ly tenant ở tầng dữ liệu (`IMultiTenant` + query filter) | (a) lọc ở service · (b) `IMultiTenant` | (a) quên một `WHERE` ⇒ rò dữ liệu im lặng | Không có báo cáo toàn cục cho host |
| **D12** | Chiều phân tích là **tập đóng** — as-built `NguonBaoCao` (enum) + `TheoThang` | (a) chuỗi `groupBy` tự do · (b) enum có kiểu | (a) là đường SQL injection + ghép nhầm cột | Thêm chiều = sửa enum + migration |
| **D13** | Phí sàn và phí vận chuyển là **hai cột riêng**; cấn trừ **số dự kiến** khi chưa settlement (D-114 P3) | (a) cộng hết vào giá vốn · (b) cột riêng + cờ | `Order.ChannelFeeAmount` là **dự kiến** (`modules/Sales/eCommerce.Sales.Domain/Order.cs:173`), settlement thuộc `REC-002` | `REP-002` giữ **tổng phí dự kiến cấp ngày × nguồn** trên `RptAggDailySales` (`ChannelFeeAmount`, `ShippingFeeActualAmount`, `SettlementPendingCount` — §5.2.1, `D-570` (3)) kèm hai số đếm đơn chưa có số phí (`D-692`), ghi theo **cùng** mốc ghi nhận doanh thu (`D-567`); nghĩa này **không** trùng cột phí theo **kênh × shop** của `REP-003`. Cột phí **thực tế** (sau settlement) vẫn thuộc `REP-003`/`REC-002`; `ChannelFeeSettledAmount` chỉ là ghi chú kế hoạch ở đây |
| **D14** | Công thức chỉ tiêu nằm trong **hàm THUẦN**, test không cần DB | (a) rải trong app service · (b) trong SQL · (c) hàm thuần | Công thức hay đổi nhất mà khó test nhất | ✅ as-built: `TongHopDoanhThu` + `AnhXaNguonBanHang`, test trong `Wp08BaoCaoTests` |
| **D15** | CSV ở FE là **tiện ích màn hình**, không phải chứng từ | (a) coi CSV FE là bản chính thức · (b) endpoint server + nhật ký | (a) không có `ContentHash`/`RequestedBy`; (b) là việc mới | `Q11` đã đóng (`D-03`/`D-36`): CSV FE là tiện ích, file có audit thuộc `ACC-001` |

> 📌 **Phương án BỊ LOẠI:** *tính doanh thu/lãi gộp bằng một câu SQL `GROUP BY` trên `OrdOrders` khi mở báo cáo* — bị loại vì
> (1) **cấm** bởi `docs/implementation-plan.md:213`; (2) với 90 ngày × 50.000 SKU, đây đúng là truy vấn **làm chậm bán hàng**.
>
> ⚠️ **Nợ as-built đã biết:** `ReportAppService.GetTongQuanDonHangAsync` (`ReportAppService.cs:109-168`) **đọc `Order`/`OrderLine`** —
> báo cáo **tổng quan đơn** nằm ngoài `REP-002` nhưng cùng lớp app service ⇒ `BR-REP-002-001` phải **giới hạn đúng phạm vi**
> (đường doanh thu/lãi gộp) và đóng bằng `REP-002-Q12` (`Closed — D-175`: ngoại lệ **ngoài** phạm vi `REP-002`).

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `REP-002` |
| **Use Case Name** | Xem **doanh thu** (`WP-08`) và **lãi gộp** (`WP-32`) trên read-model `Rpt*`, nói rõ chỗ chưa biết |
| **Description** | *Là kế toán trưởng/người điều hành, tôi muốn biết kỳ này bán được bao nhiêu tiền thật và lãi bao nhiêu theo từng ngày/tháng/nguồn/SKU — với con số khớp dữ liệu gốc, nói rõ phần chưa biết (giá vốn, phí sàn), và từ chối hiển thị lãi gộp nếu chưa tính được — để tôi không ra quyết định trên số sai.* |
| **Actor(s)** | **Kế toán trưởng** (xem + xuất) · **Kế toán** (xem) · **Quản lý kinh doanh** (xem doanh thu) · **Admin tenant** (chạy tổng hợp/backfill) · **Hệ thống** (worker tổng hợp) |
| **Priority** | **Must have** |
| **Trigger** | (a) `GET /api/v1/reports/revenue`; (b) xuất CSV ở FE; (c) `ReportingAggregationWorker` theo nhịp (✅ **5** phút qua ABP Setting `Reporting.NhipJobPhut`; trước `WP-32` là **15** phút, appsettings toàn cục; nhận số nguyên **1–1440**, ngoài khoảng, trống hoặc sai ⇒ **5**, `WP-32` lát 2g — `D-172`, `D-686`); (d) `POST /api/v1/reports/aggregate` |
| **Pre-Condition(s)** | • **Tenant hiện tại** (`ICurrentTenant`); mọi entity `IMultiTenant`.<br>• **8 bảng `Rpt*`** (+ 3 bảng vận hành `Rep*` của `WP-26`) + `DbSet` đã khai (`eCommerceDbContext.cs:313-334`); thiếu `DbSet` ⇒ `IRepository<T>` không đăng ký.<br>• `ReportingAggregationWorker` đã đăng ký (`ReportingApplicationModule.cs:36`) — thiếu thì job không bao giờ chạy, không có lỗi biên dịch.<br>• Múi giờ **Asia/Ho_Chi_Minh** (`ReportingOptions.GioLechUtc = 7`).<br>• Redis cho khoá `report:tong-hop`; Redis chết vẫn không sai số nhờ UNIQUE index.<br>• ⚠️ **Giá vốn có thể chưa có** ⇒ doanh thu vẫn chạy; lãi gộp trả `null` + cờ. |
| **Post-Condition(s)** | • Số doanh thu chỉ đến từ `RptAggDailySales`; **0** truy vấn nguồn trong đường đọc doanh thu (BR-001).<br>• Mỗi ngày/tháng trong khoảng **đều có điểm**, kể cả 0 đồng (`TaoDiem`, `ReportAppService.cs:265-349`).<br>• Phản hồi mang `DaTongHop` + `NgayTongHopMoiNhat` + `DinhNghiaTien`; `DaTongHop = false` nghĩa là **chưa tổng hợp**, không phải **0 đồng** (BR-013).<br>• Chứng từ huỷ **tại thời điểm tổng hợp** không vào doanh thu: `RetailBill.Status = Completed`, `Order.IsCancelled = false`; huỷ **sau** khi ngày đã tổng hợp: còn trong khoảng đọc lại thì lượt kế tiếp tự sửa (✅ `D-686`), cũ hơn phải **backfill ngày đó** (BR-018/TC-44).<br>• Chạy lại cùng khoảng ⇒ số liệu không đổi (BR-006).<br>• ✅ Lãi gộp: `null` + cờ khi thiếu giá vốn (`WP-32`). |
| **Basic Flow** | 1. `GET /api/v1/reports/revenue?tuNgay=&denNgay=&nguon=&theoThang=` (`ReportsController.cs:37-39`).<br>2. `KhoangTongHop.XacDinh` xác định khoảng: `từ > đến` ⇒ `Reports:0002`; `> 366 ngày` ⇒ `Reports:0003`; ngày tương lai bị kẹp về hôm nay; khoảng rỗng ⇒ `Rong = true` (`KhoangTongHop.cs:37-73`).<br>3. `Rong` ⇒ trả `DaTongHop = false` + `NgayTongHopMoiNhat` (**không** ném lỗi).<br>4. Đọc `RptAggDailySales` trong `[Tu, Den]`; lọc `Nguon` ở bộ nhớ nếu có (`ReportAppService.cs:78-88`).<br>5. `TaoDiem` dựng điểm theo ngày (hoặc gộp tháng bằng cách cộng từng ngày, để không mất tháng 0 đồng).<br>6. Trả tổng + `DinhNghiaTien`.<br>**Nhánh lãi gộp (`WP-32`):** `GET /gross-margin` — đòi **thêm** quyền `eCommerce.Reports.GrossMargin` (`D-568`, §9) — đọc `RptFactSalesLines` (đã có `CostUnitAmount`/`CostMissing` do job chụp lúc tổng hợp) + tổng phí của ô trên `RptAggDailySales` (`D-570` (3)), tính lãi gộp lúc truy vấn **chỉ ở cấp kỳ/điểm** (cấp SKU ⇒ `null` + `OrderLevelFeesNotAllocated`, §6.1); **không** gọi `ICostPriceLookup`/đọc `PrcCostPrices` lúc truy vấn; thiếu giá vốn ⇒ `null` + cờ + từ chối xuất (D5/D6). |
| **Alternative Flow** | **A1: Redis chết** — job vẫn chạy; UNIQUE + thay thế theo ngày là hàng rào cuối; log `Error` + metric.<br>**A2: Khoảng rỗng** ⇒ `DaTongHop = false`, không phải lỗi (`KhoangTongHop.cs:66-72`).<br>**A3: Read-model rỗng lần đầu** ⇒ `TaoDiem` vẫn dựng đủ ngày với `0`; `DaTongHop = false`, `NgayTongHopMoiNhat = null`; UI hiện *chưa tổng hợp*, không hiện *0 đồng*.<br>**A4: Ngày tương lai** ⇒ kẹp về hôm nay (`Khoang_ngay_TUONG_LAI_bi_KEP_ve_hom_nay`).<br>**A5: Tách theo thuế suất** ⇒ **không** làm được: `OrderLine` chưa có `TaxRate`/`TaxClassificationId`; fact dòng chỉ có `VatPercent`/`VatAmount`.<br>**A6: Lãi gộp** (`WP-32`) — phí sàn **dự kiến** + cờ `SettlementPending`. |
| **Exception Flow** | **E1:** `từ > đến` ⇒ `eCommerce:Reports:0002`.<br>**E2:** khoảng > 366 ngày ⇒ `Reports:0003` — ném, không tự cắt.<br>**E3:** chiết khấu chứng từ > tổng tiền dòng ⇒ `Reports:0004` — không làm tròn về 0.<br>**E4:** dòng mồ côi / dòng nguồn trùng / chứng từ có chiết khấu mà không có dòng ⇒ `Reports:0005`/`0008`/`0009`.<br>**E5:** `POST /aggregate` khi lượt khác đang chạy ⇒ `409` `eCommerce:Lock:0001` (`ReportsController.cs:62-64`).<br>**E6:** nguồn `TonKho` cho sổ doanh thu ⇒ `Reports:0001`.<br>**E7:** thiếu giá vốn khi **xuất** (⬜ `ACC-001`), hoặc khi **xem** mà truyền `BatBuocCoGiaVon = true` (✅ `WP-32`) ⇒ `eCommerce:Reports:0018` (`409` — §6.4); xem mặc định ⇒ `200` + `null` + cờ (`D-689`).<br>**E8:** (as-built `WP-26`) tổng hợp/backfill ngày thuộc kỳ `DaChot` ⇒ `eCommerce:Reports:0011`, **không** xoá–chèn ngày đó (`TongHopBaoCaoService.cs:159-161`); ngày chỉ vào lượt nhờ đọc lại thì bỏ ô đó, không ném (✅ `D-686`; ngoại lệ của `DonHang`: §4.2). |
| **Business Rules** | Phát biểu đầy đủ ở §8.1: **`BR-REP-002-001`** chỉ đọc read-model · **`BR-REP-002-002`** thiếu dữ liệu ⇒ `null` + cờ, cấm `0` · **`BR-REP-002-003`** hai tầng khớp nhau · **`BR-REP-002-004`** chỉ lưu số cộng được · **`BR-REP-002-005`** tiền `numeric(18,2)`, SL `numeric(18,3)`, cấm `double`/`float` (tiền lãi gộp qua `Money`) · **`BR-REP-002-006`** idempotent theo `(ngày, nguồn)` · **`BR-REP-002-007`** mọi lượt tổng hợp dưới khoá `report:tong-hop` · **`BR-REP-002-008`** dữ liệu bất thường phải ném/lộ ra · **`BR-REP-002-009`** công thức trong hàm thuần · **`BR-REP-002-010`** cách ly tenant · **`BR-REP-002-011`** một chiều, cấm ghi ngược · **`BR-REP-002-012`** cấm SQL nối chuỗi · **`BR-REP-002-013`** phản hồi mang `DaTongHop`/`NgayTongHopMoiNhat` · **`BR-REP-002-014`** thuế dùng số đã chốt · **`BR-REP-002-015`** xuất chứng từ có nhật ký + hash (thuộc `ACC-001`) · **`BR-REP-002-016`** thiếu ngữ cảnh tenant ⇒ từ chối · **`BR-REP-002-017`** nguồn `DonHang` chỉ ghi doanh thu khi giao **đã đối soát** (D-114 P4) · **`BR-REP-002-018`** chứng từ huỷ không vào doanh thu. |
| **Non-Functional Requirement** | **001** hiệu năng API · **002** hiệu năng xuất · **003** hiệu năng job · **004** lệch số = 0 · **005** idempotent 1.000 lần · **006** cách ly tenant · **007** quan sát được · **008** không chặn bán hàng · **009** kích thước read-model · **010** không `double`/`float`. Đầy đủ ở §13. |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    KTT(("👤<br/>Kế toán<br/>trưởng"))
    KT(("👤<br/>Kế toán"))
    KD(("👤<br/>Quản lý<br/>kinh doanh"))
    ADM(("👤<br/>Admin<br/>tenant"))
    HT(("⚙️<br/>Hệ thống"))

    subgraph REP["📦 REP-002 — doanh thu và lãi gộp"]
        direction TB
        UC1(["«xem doanh thu theo ngày hoặc tháng, lọc nguồn»"])
        UC2(["«xem lãi gộp và biên lãi gộp»"])
        UC3(["«biết số liệu mới tới ngày nào»"])
        UC4(["«xuất CSV» — FE hiện tại; «xuất có audit» — kế hoạch"])
        UC5(["«chạy tổng hợp hoặc backfill theo khoảng»"])
        UC6(["«xem lãi gộp chi tiết theo SKU»"])
        class UC1,UC2,UC3,UC4,UC5,UC6 usecase;
    end

    N1["<b>Nguyên tắc:</b><br/>«lãi gộp chưa tính được thì KHÔNG hiện số»<br/>«chưa tổng hợp KHÔNG phải 0 đồng»"]
    N2["<b>Ràng buộc:</b><br/>«số doanh thu đọc từ bảng Rpt»<br/>«cấm query bảng giao dịch khi mở báo cáo doanh thu»"]
    class N1,N2 note;

    KTT --- UC2
    KTT --- UC4
    KT --- UC1
    KT --- UC4
    KD --- UC1
    ADM --- UC5
    HT --- UC5
    UC1 -. "«include»" .-> UC3
    UC2 -. "«include»" .-> UC3
    UC4 -. "«include»" .-> UC3
    UC2 -.- N1
    UC1 -.- N2
```

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor |
| 🟦 Bầu dục xanh dương | Use Case |
| 🟨 Khung vàng | Note |
| `───` | Liên kết Actor ↔ Use Case |
| `-.«include».->` | Quan hệ bao hàm |

---

## 3. Sơ đồ trạng thái (state machine)

`REP-002` có **hai** vòng đời: dòng fact là **as-built**; xuất file là **kế hoạch**. Mọi chuyển sai **phải ném lỗi**.

### 3.1 Vòng đời một ngày × nguồn (`RptFactSalesLines` + `RptAggDailySales`)

```mermaid
stateDiagram-v2
    [*] --> ChuaCo : «chua co dong cho ngay nguon»
    ChuaCo --> DaTongHop : «job tinh va ghi trong UoW»
    DaTongHop --> DaTongHop : «chay lai cung ngay nguon thi THAY THE»
    DaTongHop --> DaChot : «ky da chot RepPeriodCloses — WP-26»
    DaChot --> DaTongHop : «mo lai ky PeriodReopen — WP-26»
    DaChot --> [*]
```

| Từ | Sang | Guard | Hành động kèm theo | Nếu guard sai thì? |
|---|---|---|---|---|
| `ChuaCo` | `DaTongHop` | Giành khoá `report:tong-hop` (chờ 2 s); `XacDinh` cho ngày hợp lệ | Đọc `RetailBill` (`Completed`) + `Order` (`!IsCancelled`); từ `WP-32` khi cờ bật (Q10/BR-017): `DonHang` chỉ khi `Delivered` + đối soát xác nhận; `TinhNgay`; ghi fact + gộp + watermark **cùng UoW** | Không giành khoá ⇒ bỏ lượt (job) / `409 eCommerce:Lock:0001` (gọi tay); tham số sai ⇒ `Reports:0002`/`0003` |
| `DaTongHop` | `DaTongHop` | Chạy lại cùng `(ngày, nguồn)` | **Xoá rồi chèn lại** phần ngày/nguồn (`GopTongHopTheoNgay`, `TongHopDoanhThu.cs:229-242`) ⇒ không cộng dồn | Dòng nguồn trùng ⇒ `Reports:0008`; dòng mồ côi ⇒ `0005` |
| `DaTongHop` | `DaChot` | ✅ (`WP-26`) `BusinessDate` thuộc một `RepPeriodCloses` có `Status = DaChot` (chốt qua `POST /period-close`, quyền `Reports.PeriodClose`) | Không ghi nữa; báo cáo vẫn đọc được | Job/backfill cố ghi ⇒ ném `Reports:0011` **trước** `DELETE` (`TongHopBaoCaoService.cs:159-161,464-478`) |
| `DaChot` | `DaTongHop` | ✅ (`WP-26`) quyền `Reports.PeriodReopen` + lý do ≥ 20 ký tự ⇒ kỳ sang `DaMoLai` (`RepPeriodClose.cs:119-140`) | Giữ audit đóng kỳ; job được ghi lại khoảng | thiếu lý do ⇒ `Reports:0016`; sai trạng thái ⇒ `Reports:0015`; thiếu quyền ⇒ `403` |
| `DaChot` | `[*]` | — | Hấp thụ theo kỳ | Mọi chuyển khác ⇒ **`InvalidOperationException`** |

> ⚠️ **Khác v0.1:** dòng fact **không** có trạng thái `Lech`; từ `WP-26` có `RepRunLog`/`RepConsistencyCheck` (lượt rebuild + **đối chiếu theo yêu cầu** `POST /reconciliation`) — thuộc `REP-001`, **không** đổi vòng đời trên. Với **chứng từ nguồn 0 dòng**, job **bỏ qua + log `Warning`**
> (`TongHopBaoCaoService.cs:361,391`) — **không** làm chết cả ngày; `Reports:0009` chỉ là **hàng rào của hàm thuần** `TongHopDoanhThu` khi test gọi trực tiếp, **không** phải cơ chế phát hiện của job.
> Lỗi còn lại (`0004` doanh thu âm, `0005` dòng mồ côi, `0008` dòng trùng) **ném ngay lúc tổng hợp** — fail-closed, không ghi số nghi vấn. *Job đối chiếu độc lập* của v0.1 **chưa** có (xem `REP-002-Q8`).

### 3.2 Vòng đời một lần xuất có audit (`RptExportRunLog`) — ⬜ **không thực hiện trong `REP-002`** (thuộc `ACC-001`)

```mermaid
stateDiagram-v2
    [*] --> ChoXuat : «nguoi dung yeu cau xuat»
    ChoXuat --> DangXuat : «gianh duoc khoa va tao run»
    ChoXuat --> TrungYeuCau : «da co run cung khoa idempotency»
    DangXuat --> HoanTat : «ghi file va hash thanh cong»
    DangXuat --> ThieuGiaVon : «thieu gia von va BatBuocCoGiaVon»
    DangXuat --> ThatBai : «loi ghi file hoac loi DB»
    TrungYeuCau --> [*]
    HoanTat --> [*]
    ThieuGiaVon --> [*]
    ThatBai --> [*]
```

| Từ | Sang | Guard | Hành động kèm theo | Nếu guard sai thì? |
|---|---|---|---|---|
| `ChoXuat` | `DangXuat` | Giành khoá `report:export:{tenantId}` | Tạo `RptExportRunLog` `Running` + `RequestedBy` | Sang `TrungYeuCau` |
| `ChoXuat` | `TrungYeuCau` | Cùng khoá idempotency đã có run `Running`/`Completed` | Trả bản ghi cũ + `AlreadyRequested = true`; không tạo run mới | — (hành vi đúng) |
| `DangXuat` | `HoanTat` | Ghi file + `ContentHash` (SHA-256) thành công | `Completed`, `RowCount`, `RequestedBy` | — |
| `DangXuat` | `ThieuGiaVon` | `CostMissing` **và** `BatBuocCoGiaVon` | `RejectedCostMissing` + mã thiếu giá vốn (§6.4, dự kiến `Reports:0018`); **KHÔNG** tạo file | log `Warning`, không `Error` |
| `DangXuat` | `ThatBai` | Lỗi ghi file/DB | `Failed` + `LastErrorCode` + `CorrelationId`; xoá file dở dang | — |
| 3 trạng thái cuối | `[*]` | — | Hấp thụ | Mọi chuyển khác ⇒ **`InvalidOperationException`** |

> 📌 **As-built không có vòng đời này:** `apps/admin-web/lib/report.ts:81` dựng CSV ở trình duyệt; không endpoint, không nhật ký, không `ContentHash`.
> **Q11 đã đóng** (`D-03` + `D-36`): CSV ở FE là **tiện ích màn hình**, không phải chứng từ; `RptExportRunLog` **không** thực hiện trong `REP-002` —
> mọi file liệu kế toán có audit (`Excel`/`MISA`/`CSV`, `SHA-256`, `RequestedBy`, chỉ kỳ đã chốt) thuộc `ACC-001` (`AccExportRuns`/`AccExportArtifacts`).

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Một lần mở báo cáo doanh thu (as-built, chỉ đọc)

```mermaid
sequenceDiagram
    actor KT as Ke toan
    participant API as ReportAppService
    participant KHOANG as KhoangTongHop
    participant DB as RptAggDailySales
    participant MOC as RptWatermarks

    KT->>API: «GET /api/v1/reports/revenue»
    API->>API: «Authorize cap CLASS eCommerce.Reports»
    API->>KHOANG: «XacDinh null tuNgay denNgay homNay»
    alt «tu lon hon den hoac qua 366 ngay»
        KHOANG-->>API: «nem Reports 0002 hoac 0003»
        API-->>KT: «400 ma loi»
    else «khoang rong»
        API->>MOC: «LayNgayTongHopMoiNhat»
        API-->>KT: «200 daTongHop=false»
    else «khoang hop le»
        API->>DB: «doc BusinessDate trong Tu..Den»
        API->>API: «loc Nguon + TaoDiem»
        API-->>KT: «200 tong + Diem + daTongHop + DinhNghiaTien»
    end
```

> 📌 Đường đọc **không** kích hoạt tổng hợp, **không** giành khoá, **không** ném khi dữ liệu cũ (D2).

### 4.2 Job tổng hợp một ngày (as-built)

```mermaid
sequenceDiagram
    participant W as ReportingAggregationWorker
    participant S as TongHopBaoCaoService
    participant L as IAbpDistributedLock
    participant SRC as RetailBill + Order
    participant P as TongHopDoanhThu ham THUAN
    participant DB as RptFact + RptAgg + RptWatermarks

    W->>S: «ChayAsync null null ghiAnhTonKho»
    S->>L: «TryAcquire report:tong-hop trong 2 giay»
    alt «khong gianh duoc khoa»
        S-->>W: «bo luot khi job, 409 eCommerce:Lock:0001 khi goi tay»
    else «giu duoc khoa»
        S->>S: «XacDinh moc tu den homNay»
        loop «tung ngay»
            S->>SRC: «RetailBill Completed + Order !IsCancelled trong nua khoang»
            S->>P: «TinhNgay chungTu dong»
            P-->>S: «DongSuKienBanHang + DongTongHopNgay»
            S->>DB: «thay the theo ngay nguon trong cung UoW»
            S->>DB: «watermark chi tien»
        end
    end
```

> ⚠️ **Nguồn `DonHang` trước và từ `WP-32` (Q10 / D-114 P4 / `D-567`):** trước `WP-32` đọc `Order` (`!IsCancelled`) và lấy **`CreationTime`** làm mốc ngày.
> Từ `WP-32` (✅ `BoNapDon.cs`, `BaoDongNgay.cs`, `XepNgayGhiNhan.cs`): chỉ ghi doanh thu khi vận đơn của đơn đã `Delivered` và được đối soát xác nhận
> (`Source = Reconciliation`, `ConfirmedAtUtc <> null`), và đơn chưa huỷ. Mỗi lượt log một `Warning` ghi số đơn đã vào doanh thu mà trạng thái giao hàng trên đơn chưa là `Delivered`.
> Nguồn: `D-697`; đơn không có vận đơn: BR-017 (`D-698`). Cách này áp khi cờ `Reporting:DonHangTheoMocGiao` bật (§11, `D-700`); cờ tắt ⇒ đơn và ngày như trước `WP-32`. Ba nhánh, bao đóng S, khoá và xoá đúng nguồn dưới đây áp ở **cả hai** trạng thái cờ.
> Job, rebuild và đối chiếu đọc cờ ở **một** chỗ. `BusinessDate` = ngày UTC+7 của **mốc giao** = `min(ProviderOccurredAtUtc ?? ReceivedAtUtc, ReceivedAtUtc)`
> của lần áp `Delivered` qua đối soát (biến `mocSuKien`, `Shipment.cs:302`) — ⇒ mốc giao ≤ `ConfirmedAtUtc`. Rơi về **`ConfirmedAtUtc`** khi: không có mốc hãng,
> xác nhận qua `ConfirmFromReconciliation` (`Shipment.cs:385-394`), hoặc mốc < `Shipment.CreatedAtUtc` (+ log `Warning`). Ngày mốc giao thuộc kỳ `DaChot` ⇒
> ghi vào ngày UTC+7 của `ConfirmedAtUtc` (điều chỉnh kỳ sau, P4), `OccurredAtUtc` giữ mốc giao; ngày xác nhận **cũng** `DaChot` ⇒ ném `Reports:0011`, cả lượt không commit, fact cũ (nếu có, ở ô mở) **giữ nguyên** —
> **cấm** xoá fact cũ rồi không chèn, **cấm** bỏ qua đơn chỉ với một dòng log. Luật xếp ngày này là **một** hàm thuần dùng chung cho job, rebuild và đối chiếu (`D-683`; luật so mốc xác nhận với lúc chốt kỳ của `D-577` **không** áp cho `REP-002`).
> **Vị trí tất định (không phụ thuộc lúc chạy):** trước khi xếp một dòng `DonHang` vào ô D, job tra fact hiện có theo UNIQUE `(TenantId, Nguon, SourceLineId)`
> (`IX_RptFactSalesLines_TenantId_Nguon_DongNguon`, `ReportingDbContextModelCreatingExtensions.cs:110-112` — **không** có `BusinessDate` ⇒ một dòng nguồn có **một** fact trên mọi ngày). Ba nhánh:
> **(i)** fact ở ngày thuộc kỳ `DaChot` ⇒ **giữ nguyên**, không ghi lại sang ngày khác, ô đó **không** "bị chạm" (bỏ qua + một log `Information` gom theo ô) — số kỳ đã chốt không đổi (`D-114` P4);
> quy tắc "kỳ `DaChot` ⇒ ngày xác nhận" ở trên chỉ áp cho dòng **không** thuộc nhánh này (TC-42 ⑨).
> **(ii)** fact ở ô **mở** (kỳ mở/`DaMoLai`) D′ ≠ D ⇒ D′ **cũng bị chạm**, tính lại **cả** D′ trong **cùng** lượt và cùng UoW với D — ca A: fact `WP-08` theo `CreationTime`;
> ca B: fact ở ngày xác nhận vì ngày giao từng `DaChot`, rồi kỳ được mở lại + rebuild (TC-42 ⑪). **(iii)** chưa có fact ⇒ xếp theo quy tắc ngày ở trên.
> **Bao đóng ô bị chạm S (✅ `WP-32`, `BaoDongNgay.cs:32-164`):** S khởi đầu = ô nhặt theo `ConfirmedAtUtc` (job) hoặc ô D của cửa sổ rebuild; lặp tới khi S không đổi, thêm: ô mở D′ chứa fact cũ của dòng xếp vào một ô thuộc S (nhánh ii),
> và ô đích mới của mọi dòng đang có fact ở một ô thuộc S (tra vận đơn theo `DocumentId` = `OrderId` của fact; đơn chưa giao + đối soát hoặc đã huỷ ⇒ không có ô đích ⇒ dòng rời doanh thu, BR-017).
> **Ngoại lệ ở ngày được yêu cầu** (gọi có `tuNgay`/`denNgay`, hoặc rebuild; `BaoDongNgay.cs:113-154`, `REP-002-arch` §5.4): ngày này nhận **mọi** ứng viên của nó, nên một ứng viên chưa có fact ở đó mà ngày đích là ngày khác vẫn kéo ngày đích vào S.
> Chỉ kéo **một bước**: ngày do bao đóng kéo thêm chỉ nhận đơn đang có fact ở ngày đó, có ngày ghi nhận = ngày đó, hoặc bị kỳ chốt chặn (để ném `0011`). Vì vậy ô ngoài khoảng yêu cầu vẫn có thể bị ghi.
> Bỏ ngoại lệ này thì mất doanh thu: lượt gọi tay đẩy được mốc, đơn bị bỏ lại ở ngày được yêu cầu có thể không còn lượt nào nhặt. Test: `BaoDongNgayTests.cs:246-333`.
> Ô `DaChot` không bao giờ vào S (nhánh i). **Ghi:** mọi ô của S trong **một** UoW — job: UoW của cả lượt (as-built `ReportingAggregationWorker.cs:65-78`; `POST /aggregate`: UoW của request,
> `ReportAppService.cs:259`); rebuild: UoW của cửa sổ D (`ReportRebuildWorker.cs:132-143`) chứa **cả** S(D), kể cả ô ngoài `[FromDate, ToDate]` của lượt (log `Information` danh sách ô; `RowsWritten` đếm mọi fact đã ghi).
> Thứ tự trong UoW: khoá kỳ chốt + khoá ghi `DonHang` (§8.2, giữ tới commit) → lập S → cổng `0011` cho **mọi** ô của S theo ngày tăng dần (trước mọi `DELETE`) → xoá fact + ô gộp của mọi ô S theo ngày tăng dần → chèn theo ngày tăng dần. Xoá hết trước khi chèn ⇒ không `23505`
> dù dòng đổi sang ngày sớm hơn (ca B) hay muộn hơn (ca A); lỗi bất kỳ ⇒ rollback **cả** S ⇒ không có trạng thái nửa chừng (dòng ở cả D lẫn D′ = đếm đôi, hoặc ở không ô nào = thiếu — BR-003).
> **Không** chọn "xoá riêng dòng cũ ở D′ rồi cộng lại tổng D′ từ fact" — cùng lý do với bước nạp đủ dưới đây (phí cấp đơn không có trên fact).
> Job nhặt vận đơn có **`ConfirmedAtUtc`** trong khoảng đọc lại (dưới đây) **chỉ để tìm** các ô `(TenantId, BusinessDate, DonHang)` bị chạm, kể cả ngày trước hôm nay.
> Bước nhặt này **không** lọc đơn đã huỷ: đơn huỷ không có ô đích, nhưng ô mở đang chứa fact của nó vẫn vào S để dòng đó rời doanh thu (TC-44 ③).
> **Xoá đúng nguồn:** mọi `DELETE` lọc thêm `Nguon` của ô (✅ `WP-32`). Trước đó xoá **cả hai** nguồn của ngày; giữ nguyên thì tính lại ô `DonHang` làm mất doanh thu `BanLe` cùng ngày (TC-82).
> **Tính lại một ô D** (xoá–chèn cả ô, `D-47`, khuôn `TongHopBaoCaoService.cs:165-177`) phải nạp **mọi** dòng có `BusinessDate = D`, **không** chỉ tập vừa nhặt: port trả hợp hai tập —
> vận đơn có mốc giao trong `[D, D+1)` UTC+7 **và** vận đơn có `ConfirmedAtUtc` trong `[D, D+1)` UTC+7 (mốc giao ≤ `ConfirmedAtUtc` nên mọi dòng xếp vào D nằm trong hợp này) —
> rồi áp quy tắc xếp ngày ở trên, giữ dòng ra D, bỏ dòng đã có fact ở ô `DaChot` (nhánh i), đưa ô mở chứa fact cũ vào S (nhánh ii). **Chọn** cách này, **không** chọn "chỉ thay `SourceLineId` vừa nhặt rồi cộng lại ô từ fact":
> phí của ô là số cấp đơn không có trên fact, và cách này giữ bất biến `D-571` (3) — ô có phí khác `NULL` ⇒ **mọi** fact của ô được ghi ở lượt sau `WP-32`.
> Thiếu bước nạp đủ ⇒ S1 (giao + xác nhận 30/11) **biến** khỏi ô 30/11 khi lượt 01/12 nhặt S2 (giao 30/11, xác nhận 01/12) — TC-42 ⑩.
> Đọc mốc qua **port đọc** ở `eCommerce.ShippingHub.Application.Contracts` trả `ProviderDeliveredAtUtc ?? ConfirmedAtUtc` (cột `ShpShipments.ProviderDeliveredAtUtc`; cột và port ✅ từ lát 2a, `DeliveredShipmentReader.cs:11-71`; tài liệu: `SHP-002`, §15.1).
>
> **Khoảng của một lượt tự động (✅ `D-686`, `WP-32` lát `2c2`; phần ngày của mốc: `D-711`, **TẠM CHỐT (DEC)**, `KhoangTongHop.cs:43-61`):** từ `min(mốc, hôm nay − (LookbackNgay − 1))` tới hôm nay, cho **cả** `BanLe` và `DonHang`; `mốc` = mốc nhỏ nhất trong các nguồn đã có mốc; còn nguồn chưa có mốc thì lấy thêm `hôm nay − 29`. `LookbackNgay` = ABP Setting `Reporting.LookbackNgay`, mặc định **3**, trống/sai ⇒ mặc định.
> **Ngày của mốc luôn được đọc lại** (`D-711`): mốc = D chỉ nói job đã chạy *trong* ngày D. Job dừng lúc 10:00 ngày D, chạy lại từ D+3, mà khoảng bắt đầu ở D+1 thì chứng từ sau 10:00 ngày D mất khỏi báo cáo, không có lỗi — TC-88. Ngày bắt buộc vẫn tính từ `mốc + 1`.
> Trần 366 ngày tính cả ngày của mốc: mốc từ `hôm nay − 366` trở về trước ⇒ `Reports:0003`, gỡ theo `REP-002-arch` §7.4.
> Lý do: trước `WP-32`, mốc ghi = hôm nay nên lượt sau thấy `mốc + 1 > hôm nay` ⇒ khoảng rỗng ⇒ mỗi ngày chỉ có chứng từ phát sinh **trước** lượt đầu tiên của ngày — TC-88.
> Ngày `DaChot` **chỉ** vào khoảng nhờ đọc lại, kể cả ngày của mốc ⇒ bỏ **ô** `(BusinessDate, Nguon)` đó khỏi lượt + một log `Information`; ngày từ `mốc + 1` hoặc do người yêu cầu mà `DaChot` ⇒ `Reports:0011` như as-built (TC-89).
> Với `DonHang`, luật này chỉ bỏ ô, **không** bỏ đơn: mọi vận đơn có `ConfirmedAtUtc` trong khoảng đọc lại vẫn qua hàm xếp ngày (`D-683`), kể cả khi ngày xác nhận đã `DaChot`.
> Vì vậy đơn chưa có fact mà cả hai ngày đích đều `DaChot` làm lượt ném `0011`, không bị bỏ qua với một dòng log (TC-83 (b)).
> Ô tính ra **giống hệt** bản đang lưu ⇒ không xoá–chèn, không thêm `RepRunLog`, nhưng `RptWatermarks.LastRunAtUtc` vẫn cập nhật; ô phí `NULL` luôn coi là khác.
> **Mốc của `BanLe`/`DonHang` chỉ tiến khi khoảng của lượt liền với mốc:** ngày đầu ≤ `mốc`, tức khoảng phủ cả ngày của mốc (`D-711`, `AggDailySales.cs:182`); chưa có mốc thì ngày đầu ≤ `hôm nay − 29`, tức đầu khoảng của lượt tự động đầu tiên (`KhoangTongHop.cs:34-35`).
> Chưa có mốc thì ngày cuối còn phải ≥ `hôm nay − 30`; khoảng kết thúc sớm hơn vẫn được tính, nhưng mốc giữ trống (✅ lát 2g, `D-709`, **TẠM CHỐT (DEC)**) — TC-94 (d).
> Chưa có mốc mà trong 30 ngày gần nhất đã có kỳ `DaChot` ⇒ lượt tự động vẫn ném `Reports:0011`; gỡ theo thứ tự: mở lại kỳ, rebuild `DoanhThu` từ ngày đầu của kỳ đó tới hôm nay, chờ một lượt job thành công, chốt lại (`D-710`, `D-711` (5), **TẠM CHỐT (DEC)**).
> Cờ `Reporting:DonHangTheoMocGiao` tắt thì mở lại được nhưng chưa chốt lại được (`Reports:0021`, §11).
> Lượt có khoảng hở (vd gọi tay riêng một ngày khi job đã dừng nhiều ngày) vẫn tính lại ô của nó, nhưng giữ nguyên `LastAggregatedDate` và `LastRunAtUtc` ⇒ lượt tự động kế tiếp chạy đủ từ ngày của mốc.
> **Gọi tay chỉ gửi `denNgay`** (`D-713`, **TẠM CHỐT (DEC)**): khoảng bắt đầu từ `mốc + 1` (`KhoangTongHop.cs:95-97`), không gồm ngày của mốc nên là khoảng hở: ô vẫn ghi, trả `200`, nguồn có mốc nhỏ nhất giữ nguyên mốc, lượt tự động sau tính đủ. Muốn đẩy mốc thì gửi `tuNgay` ≤ ngày của mốc — TC-94 (e).
> Trước `WP-32`, mốc bị đẩy tới ngày cuối của **mọi** lượt ⇒ các ngày ở giữa không bao giờ được tổng hợp và hiện 0 đồng — TC-94.
> **Lượt liền mốc nhưng có ngày cuối < hôm nay** cũng **không** đổi `LastRunAtUtc`, chỉ ghi ngày mốc và số dòng; nếu đổi, báo cáo hôm nay trông như vừa tổng hợp. Trước `WP-32` luôn đổi — TC-94.
> **Lặp tenant (✅ lát 2g, `D-686`; `ReportingAggregationWorker.cs:54-152`):** trước `WP-32`, worker chạy một lượt ở ngữ cảnh host nên chỉ tổng hợp dữ liệu có `TenantId` trống. Từ `WP-32`: mỗi nhịp chạy host rồi lần lượt từng tenant có dữ liệu, mỗi tenant một UoW;
> một tenant lỗi ⇒ log `Error` + một dòng `RepRunLog` `Failed` của tenant đó, tenant kế tiếp vẫn chạy. Cách liệt kê tenant: `REP-002-arch` §5.7 — TC-93.
> `Nguồn BanLe` (POS) giữ as-built: chỉ hoá đơn `Completed`, ngày UTC+7 lúc tạo. `Shipment` có `StatusSource` + `ConfirmedAtUtc` + `LastProviderEventAtUtc`
> (`modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:37-41`) và, từ `WP-32`, cột mốc giao `ProviderDeliveredAtUtc`; job Reporting đọc qua `IDeliveredShipmentReader` (`TongHopBaoCaoService.cs:456-458`).

### 4.3 Luồng dữ liệu — doanh thu (`WP-08`) và lãi gộp (`WP-32`)

```mermaid
graph LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef process fill:#cce5ff,stroke:#004085,stroke-width:2px;
    classDef datastore fill:#e2e3e5,stroke:#383d41,stroke-width:2px;
    classDef warn fill:#fff3cd,stroke:#856404,stroke-width:2px;

    SRC[("<b>Chung tu nguon</b><br/>PosRetailBills · OrdOrders")]
    RM[("<b>Read-model</b><br/>RptFactSalesLines<br/>RptAggDailySales · RptWatermarks")]
    R2[("<b>HOAN khoi WP-32, D-699</b><br/>RptGrossMarginSnapshot")]
    OUT[("<b>Nguoi doc</b><br/>Ke toan truong · Quan ly")]
    KTT[("Ke toan truong")]
    EXT[("<b>Pricing PRC-001</b><br/>port ICostPriceLookup<br/>chi dong DA DUYET")]

    class KTT actor;
    class SRC,RM,R2,OUT,EXT datastore;

    subgraph R2G["Module Reporting"]
        P1["1. <b>Doc</b><br/>job theo ngay"]
        P2["2. <b>Tinh</b><br/>ham THUAN"]
        P3["3. <b>Thay the</b><br/>theo ngay nguon"]
        P4["4. <b>Doc + tinh ti le</b><br/>lai gop chi luc truy van"]
        class P1,P2,P3,P4 process;
        P1 --> P2 --> P3 --> P4
    end

    SRC -- "job doc theo cua so ngay" --> P1
    P3 -- "ghi cung UoW" --> RM
    EXT -. "gia von chup luc tong hop ngay ban - khi co" .-> P1
    P4 -- "daTongHop + ngayTongHopMoiNhat" --> OUT
    OUT --> KTT

    W["<b>CANH BAO</b><br/>«thieu gia von ma ghi 0»<br/>«thi bao cao noi HOA VON - sai khong ai biet»"]
    class W warn;
    P2 -.- W
```

---

## 5. Mô hình dữ liệu

> ⚠️ **Tiền tố bảng:** as-built dùng **`Rpt*`** cho 8 bảng **dữ liệu** (`REP-001`/`REP-003` cùng tiền tố); `D-47` (ĐÃ CHỐT) + `D-174` mô tả đúng.
> `Rep*` chỉ dùng cho **3 bảng vận hành** của `REP-001` (`RepRunLogs`/`RepConsistencyChecks`/`RepPeriodCloses`, `WP-26`). `REP-002` **không** dựng thêm bảng `Rep*`.

### 5.1 ERD (đã có + bảng hoãn `RptGrossMarginSnapshot`)

```mermaid
erDiagram
    RptDimDates {
        uuid Id PK
        uuid TenantId
        date BusinessDate
    }
    RptDimProducts {
        uuid Id PK
        uuid TenantId
        varchar Sku
        varchar ProductName
    }
    RptFactSalesLines {
        uuid Id PK
        uuid TenantId
        date BusinessDate
        int Nguon
        uuid SourceLineId
        varchar Sku
        decimal Quantity
        decimal UnitPrice
        decimal LineDiscount
        decimal LineAmount
        decimal VatPercent
        decimal VatAmount
        decimal CostUnitAmount
        bool CostMissing
    }
    RptAggDailySales {
        uuid Id PK
        uuid TenantId
        date BusinessDate
        int Nguon
        int DocumentCount
        int LineCount
        decimal Quantity
        decimal LineAmountTotal
        decimal DocumentDiscountTotal
        decimal Revenue
        decimal VatTotal
        decimal ChannelFeeAmount
        decimal ShippingFeeActualAmount
        int SettlementPendingCount
        int ShippingFeeMissingCount
        int ChannelFeeMissingCount
    }
    RptWatermarks {
        uuid Id PK
        uuid TenantId
        int Nguon
        date LastAggregatedDate
        timestamptz LastRunAtUtc
        bigint LastRowCount
    }
    RptGrossMarginSnapshot {
        uuid Id PK
        uuid TenantId
        date PeriodFrom
        date PeriodTo
        varchar Sku
        uuid WarehouseId
        int CostingMethod
        decimal CostAmount
        bool CostMissing
        decimal CostUnitAmount
    }
    RptFactSalesLines }o--|| RptAggDailySales : "cong don theo ngay nguon"
    RptGrossMarginSnapshot ||--o{ RptFactSalesLines : "read-model bao cao - HOAN khoi WP-32, D-699"
```

> 📌 **Không FK tới bảng giao dịch** (`REP-001` D14). `Sku`/`WarehouseId`/`StaffId`/`CustomerId` là tham chiếu mềm.
> `RptGrossMarginSnapshot` **hoãn khỏi `WP-32`** (`D-699`; chưa có bảng) — **read-model báo cáo**, **không** phải nguồn giá vốn; `RptFactInventorySnapshots`/`RptDimStores`/`RptDimStaffs` tồn tại nhưng **không** thuộc `REP-002`.
> ✅ `CostUnitAmount`/`CostMissing` trên `RptFactSalesLines` có từ `WP-32` (`FactSalesLine.cs:64,67`; migration `20261227025615_Wp32_BaoCao_LaiGop`).
> ✅ `ChannelFeeAmount`/`ShippingFeeActualAmount`/`SettlementPendingCount` (`D-570` (3)) và `ShippingFeeMissingCount`/`ChannelFeeMissingCount` (`D-692`) trên `RptAggDailySales` có từ cùng migration (`AggDailySales.cs:48-60`). **Không** bảng nào có cột `GrossProfitAmount` (`D-570` (1)).

### 5.2 Bảng & cột

#### 5.2.1 `RptAggDailySales` — *doanh thu theo ngày × nguồn (đường đọc chính)*

| Cột | Kiểu | Nguồn / ý nghĩa |
|---|---|---|
| `Id` / `TenantId` | `uuid` | `IGuidGenerator` / `IMultiTenant` |
| `BusinessDate` | `date` | ngày kinh doanh (UTC+7), từ `NgayKinhDoanh.TuUtc` |
| `Nguon` | `int` | `NguonBaoCao`: `BanLe = 0`, `DonHang = 1`; `TonKho = 2` **bị chặn** cho doanh thu |
| `DocumentCount` | `int` | số chứng từ có ít nhất một dòng |
| `LineCount` / `Quantity` | `int` / `numeric(18,3)` | số dòng / Σ số lượng |
| `LineAmountTotal` | `numeric(18,2)` | Σ thành tiền dòng (**chưa** VAT) |
| `DocumentDiscountTotal` | `numeric(18,2)` | Σ chiết khấu cấp chứng từ |
| `Revenue` | `numeric(18,2)` | `LineAmountTotal − DocumentDiscountTotal` — **cột đã ghi**, không tính lại khi đọc |
| `VatTotal` | `numeric(18,2)` | Σ VAT của các dòng |
| `ChannelFeeAmount` | `numeric(18,2)` NULL | ✅ `WP-32` (`D-570` (3)): Σ phí sàn **dự kiến** `Order.ChannelFeeAmount` (`Order.cs:173`) **đã biết** của các đơn trong ô — đơn có phí `NULL` **không** góp (không cấn trừ, `D-181` (4)); ô không có đơn mang phí ⇒ `0`; ô `BanLe` ⇒ `0`; làm tròn một lần ở tổng ô (`D-691`, ghi chú dưới bảng) |
| `ShippingFeeActualAmount` | `numeric(18,2)` NULL | ✅ `WP-32` (`D-570` (3)): Σ phí ship **thực trả HVC** `Order.ShippingFeeActual` (`Order.cs:133`) đã biết của các đơn trong ô; cùng quy tắc `NULL`/`0` và làm tròn như dòng trên |
| `SettlementPendingCount` | `int` NULL | ✅ `WP-32` (`D-570` (3)): số đơn trong ô mang phí sàn **dự kiến** chưa có settlement (`D-179`; `REC-002` chưa có code ⇒ v1 = số đơn có `Order.ChannelFeeAmount` khác `NULL`); `> 0` ⇒ cờ `SettlementPending` + nhãn *tạm tính* |
| `ShippingFeeMissingCount` | `int` NULL | ✅ `WP-32` (`D-692`): số đơn trong ô (cùng tập đơn với `DocumentCount`) có `Order.ShippingFeeActual` trống. Phí bằng `0` là **đã biết**, không đếm; ô `BanLe` ⇒ `0` |
| `ChannelFeeMissingCount` | `int` NULL | ✅ `WP-32` (`D-692`): số đơn trong ô (cùng tập đơn với `DocumentCount`) có `ChannelShopId` mà `Order.ChannelFeeAmount` trống. Đơn không phải đơn sàn không đếm; phí bằng `0` không đếm; ô `BanLe` ⇒ `0` |
| `AggregatedAtUtc` | `timestamptz` | lúc tổng hợp |

> ✅ **Làm tròn hai cột tiền phí (`D-691`; `TongHopDoanhThu.cs:207-208`):** mỗi cột = `Math.Round(Σ phí của các đơn, 2, MidpointRounding.AwayFromZero)`: cộng nguyên số `numeric(18,4)` trên đơn, rồi làm tròn **một lần** ở tổng ô, trong hàm thuần `TongHopDoanhThu`.
> Không làm tròn từng đơn, không để PostgreSQL tự ép kiểu, không dùng `IRoundingPolicy` hay setting làm tròn của tenant; tầng đọc không làm tròn lại. Số 2 là thang của cột, không phải số lẻ của VND. `SettlementPendingCount` đếm theo phí khác `NULL` ở đơn, không theo số sau làm tròn (TC-90).
> ✅ **Hai cột đếm (`D-692`)** để báo cáo nói rõ bao nhiêu đơn chưa có số phí: hôm nay chưa code sản xuất nào ghi hai trường phí trên đơn (`REP-002-arch` §10 K7), nên tổng phí bằng `0` và lãi gộp có thể cao hơn thật. Cả hai đếm trên **đúng** tập đơn của `DocumentCount`: đơn không có dòng nào thì không nằm trong số nào, nên số đếm không vượt mẫu số *m* của nhãn "n/m đơn". Hai số này **không** đổi `GrossProfitAmount`, `CauNoi`, `SettlementPending`, và không phải `CostMissing` (TC-91).
> ✅ **Năm cột phí** (`D-570` (3), `D-692`) ghi bởi **cùng** job, **cùng** UoW, **cùng** tập đơn và **cùng** `BusinessDate` với `Revenue` (mốc giao `D-567`, xoá–chèn theo ô `D-47`) ⇒ phí và doanh thu của một đơn **không** rơi hai ngày khác nhau (TC-74). Job đã được phép đọc `Order` (allow-list BR-001); đường đọc **không**.
> **Nghĩa `NULL`** (fail-closed): **chỉ** = "ô được tổng hợp **trước** khi có cột phí" (dòng cũ sau migration expand-only, §11). Phạm vi đọc chứa ô như vậy ⇒ `GrossProfitAmount = null`; cờ tách **hai nhánh** theo kỳ của ngày (`D-571` (2), rời nhau, có thể cùng `true` khi phạm vi vắt qua kỳ chốt):
> **kỳ mở/`DaMoLai`** (ngày **không** thuộc `RepPeriodCloses` `Status = DaChot`) ⇒ `FeesNotAggregated` + cảnh báo *"cần tổng hợp lại khoảng này"* (TC-71);
> **kỳ `DaChot`** ⇒ `ReadModelBeforeGrossMargin`, **không** gợi ý tổng hợp lại (`POST /aggregate` bị `Reports:0011`) — TC-79. Fact của ô phí `NULL` (`CostMissing = true` do `DEFAULT true` của migration, §5.2.2) **không** bật `CostMissing` (`D-571` (3)).
> **Cấm** coi `NULL` là phí `0`, cấm im lặng trả LG1 thay LG2. Sau migration, job **luôn** ghi số (kể cả `0`) và xoá–chèn cả ô (§4.2) ⇒ ô có phí khác `NULL` thì mọi fact của ô được ghi ở lượt sau `WP-32`.

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE** | `(TenantId, BusinessDate, Nguon)` | khoá thay thế theo ngày/nguồn |
| — | (không có INDEX riêng `(TenantId, BusinessDate)`) | truy vấn theo khoảng dùng **tiền tố** của UNIQUE trên (`ReportingDbContextModelCreatingExtensions.cs:189-192`) |
| CHECK | `Revenue >= 0`, `DocumentCount >= 0` | bất biến ở DB |
| CHECK ✅ `WP-32` | `CK_RptAggDailySales_Phi_CungCo`: năm cột phí cùng `NULL` hoặc cùng có giá trị | giữ một nghĩa duy nhất cho `NULL` (`D-692`, TC-92) |

> ⚠️ `BusinessDate` của nguồn `DonHang`: trước `WP-32` = ngày UTC+7 của **`Order.CreationTime`**; từ `WP-32` (✅ D-114 P4, `D-567`) = ngày UTC+7 của **mốc giao đã kẹp** của lần đối soát xác nhận `Delivered` (`Source = Reconciliation`, `ConfirmedAtUtc <> null`), thiếu mốc hãng ⇒ `ConfirmedAtUtc`; ngày giao thuộc kỳ `DaChot` ⇒ ngày của `ConfirmedAtUtc` — xem §4.2, BR-017. Cách này áp khi cờ `Reporting:DonHangTheoMocGiao` bật; cờ tắt ⇒ vẫn là ngày UTC+7 của `Order.CreationTime` (§11, `D-700`).

#### 5.2.2 `RptFactSalesLines` — *grain = một dòng chứng từ nguồn*

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `TenantId` / `BusinessDate` / `Nguon` | `uuid` / `date` / `int` | như §5.2.1 |
| `DocumentId` / `SourceLineId` / `DocumentNumber` | `uuid` / `uuid` / `varchar(64)` | chứng từ + dòng nguồn |
| `WarehouseId` / `StaffId` / `CustomerId` | `uuid?` | chiều phân tích **có sẵn ở dữ liệu**, **chưa** có API nhóm theo các chiều này |
| `Sku` / `ProductName` | `varchar(64)` / `varchar(256)` | `Sku` là khoá; **không** dùng `ProductVariantId` (D-07) |
| `Quantity` | `numeric(18,3)` | D-31 |
| `UnitPrice` / `LineDiscount` / `LineAmount` | `numeric(18,2)` | `LineAmount` **chưa** VAT |
| `VatPercent` / `VatAmount` | `numeric(18,2)?` / `numeric(18,2)` | snapshot thuế của dòng |
| `CostUnitAmount` / `CostMissing` | `numeric(18,4)?` (`HasPrecision(18, 4)`) / `boolean NOT NULL DEFAULT true` (mặc định chỉ để migration lên bảng đã có dữ liệu — xem ghi chú dưới bảng) | ✅ `WP-32` (D-114 P2, `D-177` ③–⑤, `D-566`): giá vốn đơn vị **chụp** lúc tổng hợp, theo `(Sku, BusinessDate)` qua `ICostPriceLookup.GetApprovedCostManyAsync` (`CostPriceContracts.cs:114`) — port trả **một** DTO cho mỗi đầu vào, `AmountValue = null` khi không có dòng **đã duyệt** ⇒ `null`/`true`; báo cáo đọc **số đã chụp**, **không** tra lại. Kiểu = kiểu nguồn `PrcCostPrices.AmountValue` `numeric(18,4)` (`PricingDbContextModelCreatingExtensions.cs:120`); job **chép nguyên** `AmountValue` — **không** gọi `IRoundingPolicy.Round`/`Math.Round` lúc chụp (`D-566`). **Guard loại tiền (fail-closed):** DTO mang cả `CurrencyCode` (`CostPriceContracts.cs:37`) nhưng fact **không** có cột tiền tệ ⇒ job chỉ chép khi `CurrencyCode` **bằng** loại tiền doanh thu = **VND** (v1: repo không có setting tiền tệ tenant, Pricing chỉ ra VND — `D-324` (3), `CostEngineService.cs:373-381`; so `string.Equals(…, Currency.Vnd.Code, OrdinalIgnoreCase)`). `CurrencyCode` khác VND **hoặc** `null` khi `AmountValue` có số ⇒ coi như **không tra được** (`D-177` (6)): `CostUnitAmount = NULL`, `CostMissing = true`, **không** quy đổi tỉ giá, **không** ném (một dòng giá vốn USD không được làm hỏng doanh thu cả ngày), log `Warning` + được đếm trong số dòng `CostMissing` của `GetDataQualityAsync` (TC-63). Lý do: đường ghi tay `CostPriceAdminAppService.CreateAsync` nhận mọi mã đã đăng ký (`Currency.cs:19-28` có `USD`) ⇒ chép `12.5` USD thành "12,5 đ" là lỗi im lặng (`CostPrice.cs:21-24`). Đa tiền tệ = `D-xx` mới (`D-324` (3)) |
| `OccurredAtUtc` | `timestamptz` | mốc phát sinh; đủ để `GROUP BY` theo giờ lúc đọc (`D-174`) |

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE** | `(TenantId, Nguon, SourceLineId)` | ⭐ hàng rào chống nhân đôi |
| INDEX | `(TenantId, BusinessDate, Nguon)` · `(TenantId, Sku)` | báo cáo theo ngày/nguồn/SKU |
| CHECK | tiền/SL **không âm**; `Nguon IN (0,1)` | tiền âm = ghi sai dấu |
| CHECK ✅ `WP-32` | `CostMissing = (CostUnitAmount IS NULL)` | chặn **cờ lệch**: không thể `CostMissing = false` khi `CostUnitAmount IS NULL`. **Không** chặn giá trị `0` (giá vốn `0` hợp lệ — `CostPrice.cs:103-112`); vế "cấm `0` thay cho không biết" do resolver (không tra được **hoặc** khác loại tiền ⇒ ghi `NULL` + cờ) + TC-16/TC-63, không do CHECK |

> ✅ Fact có hai cột giá vốn từ `WP-32` (`FactSalesLine.cs:64,67`, `ReportingDbContextModelCreatingExtensions.cs:91-115`), thêm **cùng migration** với năm cột phí.
> **Ghi lại ô không đổi giá đã chụp** (`REP-002-arch` §5.5; `ChupGiaVonAsync`, `TongHopBaoCaoService.cs:537`): fact cũ cùng `SourceLineId`, cùng `BusinessDate`, `CostMissing = false` ⇒ dùng lại `CostUnitAmount` cũ, **không** tra lại; fact cũ `CostMissing = true` ⇒ tra lại.
> **Giá vốn duyệt muộn chỉ vào khi ô của ngày đó được tính lại** (`D-717` (3), **TẠM CHỐT (DEC)**): ngày còn trong khoảng đọc lại (§4.2), hoặc có rebuild / gọi tay khoảng đó. Ngày cũ hơn **không** tự cập nhật, dù kỳ còn mở. Thiếu giá vốn không chặn chốt kỳ, nên trước khi chốt phải rebuild và xem `costMissingCount` theo `REP-002-arch` §7.4. Test: TC-84 ③ ④.
> Thiếu luật này thì mỗi lượt đọc lại thay giá đã chụp bằng giá mới ⇒ trái TC-25/TC-36 (TC-84).
> 🚨 **Migration lên bảng đã có dữ liệu** (DOCREV vòng 6 P1; DB dev có 821 dòng fact): cột `CostMissing` thêm `NOT NULL DEFAULT true` — dòng cũ = "chưa chụp giá vốn" ⇒ `CostMissing = true` + `CostUnitAmount = NULL`, thoả CHECK và BR-002, **không** backfill SQL; `AddColumn` đứng **trước** `AddCheckConstraint` trong cùng migration.
> EF Core mặc định sinh `AddColumn<bool>(nullable: false, defaultValue: false)` cho `bool` không null ⇒ CHECK bị PostgreSQL từ chối (`check constraint … is violated by some row`, DOCREV đo trên PG 17.12) ⇒ `be` **phải** sửa thành `defaultValue: true` trong migration sinh ra.
> **Không** dùng `HasDefaultValue(true)` trơn ở `ConfigureReporting`: EF coi `false` là giá trị CLR mặc định nên bỏ cột khi `INSERT` ⇒ DB điền `true` ⇒ dòng có giá vốn vi phạm CHECK (`23514`); nếu đặt ở model thì kèm `HasSentinel(true)` (hành vi chuẩn EF Core 8+, chưa đo trong repo) — TC-78.

#### 5.2.3 `RptWatermarks` — *mốc tổng hợp theo nguồn*

| Cột | Kiểu | Ý nghĩa |
|---|---|---|
| `Nguon` | `int` | `BanLe` / `DonHang` / `TonKho` |
| `LastAggregatedDate` | `date?` | ngày lớn nhất **đã** tổng hợp; **chỉ tiến** (`GhiNhan`, `AggDailySales.cs:158`); ✅ (`GhiNhanKhoang`, `:178`) `BanLe`/`DonHang` chỉ tiến khi khoảng của lượt liền với mốc (§4.2, TC-94) |
| `LastRunAtUtc` / `LastRowCount` | `timestamptz?` / `bigint` | phân biệt *chạy mà không có việc* với *không chạy*; ✅ lượt có khoảng hở hoặc có ngày cuối < hôm nay không đổi `LastRunAtUtc` (§4.2, TC-94) |

#### 5.2.4 `RptGrossMarginSnapshot` — ⬜ **kế hoạch** (read-model lãi gộp; **không** phải nguồn giá vốn)

> **Hoãn khỏi `WP-32`** tới khi có bên đọc; `W33-1` và `W34-1` kiểm lại nhu cầu. Lãi gộp tính lúc đọc từ `RptFactSalesLines`. (`D-699`)
> Làm rõ: giá vốn đọc từ `RptFactSalesLines`; doanh thu thuần và phí đọc từ `RptAggDailySales` (§6.1, §6.3).

| Cột | Kiểu | Ý nghĩa |
|---|---|---|
| `PeriodFrom` / `PeriodTo` | `date` | kỳ báo cáo lãi gộp đã tổng hợp |
| `Sku` / `WarehouseId?` | `varchar(64)` / `uuid?` | `NULL` = bình quân toàn tenant — **v1 luôn `NULL`**: giá vốn theo SKU toàn hệ thống (`D-318` (5); `Pricing:GiaVonTheoKho` v1 chỉ `false`, `PricingChinhSach.cs:34`) |
| `CostAmount` | `numeric(18,2)?` | giá vốn **của kỳ** = Σ tiền giá vốn **dòng đã làm tròn** qua `IRoundingPolicy` (§6.3, `D-566` (2)(3)); `NULL` ⇔ `CostMissing` (quy tắc (1) dưới); là **tử số** của quy tắc (3) (`D-569`) |
| `CostMissing` | `bool` | `true` khi **một** dòng fact của nhóm `CostMissing = true` (`D-569` (1), BR-002); cùng cặp CHECK với fact (`D-566` (1)) |
| `GrossProfitAmount` | — | **không lưu** — tính lúc đọc (`D-570` (1)): **không** là cột ở bảng này hay bất kỳ bảng `Rpt*` nào; hàm thuần ở `GetGrossMarginAsync` tính ở cấp kỳ/điểm ngày–tháng (§6.1, §6.3). Bảng kỳ theo SKU **không** có lãi gộp sau phí (phí cấp đơn không phân bổ về SKU, `D-570` (4)(5)); kiểu khi ra DTO = `decimal?` mang số `numeric(18,2)` (`D-566` (2)) — TC-75 |
| `CostUnitAmount` | `numeric(18,4)?` | giá vốn đơn vị **của kỳ** — dẫn xuất từ `RptFactSalesLines.CostUnitAmount`, **chỉ hiển thị**, **cấm** làm đầu vào tính tiền (lãi gộp, phân bổ, xuất kế toán — `D-566` (4)). Quy tắc dẫn xuất (`D-569`) trên nhóm dòng fact `(TenantId, kỳ, Sku)` mà snapshot gom: (1) có **một** dòng `CostMissing = true` ⇒ snapshot `CostMissing = true`, `CostAmount` + `CostUnitAmount` = `NULL` (BR-002; **không** bình quân phần còn lại); (2) mọi dòng `Quantity > 0` cùng **một** `CostUnitAmount` ⇒ **chép nguyên**, không chia, không làm tròn; (3) **> 1** đơn giá ⇒ `decimal.Round(CostAmount_kỳ / Σ Quantity, 4, MidpointRounding.AwayFromZero)`, `CostAmount_kỳ` = **đúng** số ở cột `CostAmount` của snapshot (Σ tiền giá vốn dòng đã làm tròn, §6.3) ⇒ chia hai số trên cùng hàng ra đúng số hiển thị; (4) tính ở **một hàm thuần** C# trong Reporting (cạnh hàm tính `CostAmount`), làm tròn tường minh scale 4 — **không** để PostgreSQL ép kiểu, **không** `IRoundingPolicy` (VND về 0 chữ số), **không** theo setting `eCommerce.Money.RoundingPolicy`; (5) không có dòng `Quantity > 0` (`Σ Quantity = 0`) ⇒ đơn giá của dòng muộn nhất theo `(OccurredAtUtc, SourceLineId)` + log `Warning`, **không** chia cho 0, **không** ném. Lên màn/xuất tệp ⇒ nhãn *"giá vốn đơn vị bình quân của kỳ (tham khảo)"* |
| `CostingMethod` | `int` | **ghi lại** phương pháp Pricing đã dùng: `Wavg = 0` (**bình quân gia quyền DI ĐỘNG**) / `Fifo = 1` thêm ở **cuối dải** (D-17); **không** có nhánh FIFO (D-114 P2). Reporting **không** có setting phương pháp riêng — setting là `Pricing:PhuongPhapGiaVon` của `Pricing` (v1 chỉ `BinhQuanGiaQuyenDiDong`, khác ⇒ động cơ ném `eCommerce:Pricing:0014` — `CostEngineService.cs:106-123`) |

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE … `NULLS NOT DISTINCT`** | `(TenantId, PeriodFrom, PeriodTo, Sku, WarehouseId, CostingMethod)` | chống 2 job ghi 2 bản cùng kỳ. `WarehouseId` v1 **luôn `NULL`** ⇒ thiếu `NULLS NOT DISTINCT` thì UNIQUE **không bao giờ** chặn (CLAUDE.md §7); EF không sinh được ⇒ **viết tay** trong migration như `WP-26` (`ReportingDbContextModelCreatingExtensions.cs:218-219`) — TC-65 |
| CHECK | `CostMissing = (CostUnitAmount IS NULL)` | cặp cờ ↔ đơn giá (`D-566` (1)); **không** chặn `0` (giá vốn `0` hợp lệ) — TC-64 |
| CHECK | `CostMissing = (CostAmount IS NULL)` | cặp cờ ↔ tiền giá vốn kỳ (BR-002); `D-569` (5) (`Σ Quantity = 0`) vẫn đạt: `CostAmount = 0`, `CostUnitAmount` = giá dòng muộn nhất, `CostMissing = false` — TC-64 |
| **EXCLUDE** | `(TenantId WITH =, Sku WITH =, daterange(PeriodFrom, PeriodTo, '[]') WITH &&)` | chặn khung chồng — kỹ thuật `btree_gist` **đã chạy thật** trên PG17 (`D-171`); **chưa** áp cho bảng này ⇒ 4 ca test trước `migrations add` |

> ⚠️ **Nguồn giá vốn là `PrcCostPrices`** (chủ + một cửa ghi = `Pricing`, `D-186`; entity `modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs`): `REP-002` **tiêu thụ** qua port `ICostPriceLookup`, **KHÔNG** dựng nguồn giá vốn thứ hai; bảng này chỉ là **read-model báo cáo** tổng hợp theo kỳ/SKU. Bảng này **không** được tạo trước khi kế toán **duyệt lô** (D-114 P2 — Wavg di động; setting ở `Pricing`).
> 📌 **Chỗ chụp giá vốn = `RptFactSalesLines.CostUnitAmount`** (kèm `CostMissing`), ghi lúc job tổng hợp ngày bán qua `ICostPriceLookup` — căn cứ `D-114` P2 ("chụp lúc bán") + công thức `Σ (Quantity × CostUnitAmount)` ở §6.3 + TC-25/TC-36 (sửa bảng giá vốn sau ngày bán **không** đổi lãi gộp kỳ cũ). Báo cáo đọc **số đã chụp trên fact**, **không** tra lại bảng kỳ rồi tính lại.
> 📌 **Phí KHÔNG ở bảng này:** tổng phí **dự kiến** cấp ngày × nguồn nằm ở `RptAggDailySales` (§5.2.1, `D-570` (3)); `ChannelFeeSettledAmount` chỉ là ghi chú kế hoạch §0.1 D13; cột phí **thực tế** theo kênh × shop thuộc read-model `REP-003` — `REP-002` **không** đọc phí từ `RptChannelDailyPerformance` (khác grain, khác job — `D-570` (3)).

#### 5.2.5 `RptExportRunLog` — ⬜ **không thực hiện trong `REP-002`** (thuộc `ACC-001`)

| Cột | Kiểu | Ý nghĩa |
|---|---|---|
| `JobName` / `Status` / `Format` | `varchar` / `int` / `int` | `revenue-margin-export`; trạng thái §3.2; `Csv = 0`/`Xlsx = 1` |
| `FromDate` / `ToDate` / `GroupBy` | `date` / `date` / `int` | bộ lọc; `GroupBy` là enum tập đóng |
| `IdempotencyKey` / `FilterHash` | `varchar(256)` / `char(64)` | khoá chống xuất trùng; SHA-256 bộ lọc |
| `RowCount` / `ContentHash` | `bigint` / `char(64)?` | số dòng / SHA-256 nội dung file |
| `RequestedBy` / `LastErrorCode` | `uuid?` / `varchar(64)?` | audit / mã lỗi |
| `StartedAtUtc` / `FinishedAtUtc` / `HostName` | `timestamptz` / `timestamptz?` / `varchar` | chẩn đoán |

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE** | `(TenantId, IdempotencyKey)` | gọi lại cùng bộ lọc ⇒ **1** lần xuất |
| **UNIQUE có filter** | `(TenantId, JobName) WHERE Status = 1` | chỉ một lần xuất hoạt động mỗi tenant |
| CHECK | `ToDate >= FromDate` · `FinishedAtUtc IS NULL OR FinishedAtUtc >= StartedAtUtc` | |

> 📌 **Q11 đã đóng** (`D-03` + `D-36`): bảng này **không** dựng trong `REP-002`. Mọi file liệu kế toán có audit (`Excel`/`MISA`/`CSV`, `SHA-256`, `RequestedBy`, chỉ kỳ đã chốt) thuộc `ACC-001` (`AccExportRuns`/`AccExportArtifacts`).

### 5.3 Ánh xạ chiều phân tích (tập đóng, D12)

| Chiều | As-built | Ghi chú |
|---|---|---|
| `Nguon` | ✅ `DoanhThuInput.Nguon` (`BanLe`/`DonHang`/null = cả hai) | lọc **ở bộ nhớ** để tránh LINQ dịch sai |
| `Ngày` / `Tháng` | ✅ `TheoThang` (bool) | gộp tháng bằng cộng từng ngày |
| `Sku` | 🔶 lãi gộp ✅ (`GrossMarginInput.Sku`, `HangSku`, `WP-32`); doanh thu ⬜ | `/gross-margin` đọc `RptFactSalesLines`; `/revenue` chưa nhóm theo `Sku` |
| `Kênh` / `Shop` | ❌ **không có** trong read-model | `NguonBaoCao` chỉ 3 giá trị; cần bảng/chiều mới + `D-xx` |
| `TaxRate` | ❌ **không chạy được** | `OrderLine` chưa có `TaxRate`/`TaxClassificationId` (`SAL-002`) |

---

## 6. Hợp đồng API

### 6.1 Application Service (as-built)

| Mục | Giá trị |
|---|---|
| Interface | `IReportAppService` — `modules/Reporting/eCommerce.Reporting.Application.Contracts/IReportAppService.cs:13-29` |
| Implementation | `ReportAppService` — `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:26-393` |
| Controller | `ReportsController` — `src/eCommerce.HttpApi/Controllers/ReportsController.cs:20-133` (từ `:69` là 10 route vận hành `WP-26` qua `IReportAdminAppService` — thuộc `REP-001`, **ngoài** `REP-002`) |
| Hàm thuần tính chỉ tiêu | `TongHopDoanhThu` + `AnhXaNguonBanHang` (Domain/Application) |
| `[Authorize]` | ✅ **cấp CLASS** `eCommerce.Reports`; `POST /aggregate` override `eCommerce.Reports.Aggregate`. ✅ `D-568` (`ReportAppService.cs:267`, `ReportsController.cs:63`): `GetGrossMarginAsync` + action lãi gộp gắn **thêm** `[Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]` ở **method** — ASP.NET/ABP **AND** với class ⇒ phải có **cả** `eCommerce.Reports` **và** `eCommerce.Reports.GrossMargin` |

| Method | Input | Output | Permission | Trạng thái |
|---|---|---|---|---|
| `GetDoanhThuAsync` | `DoanhThuInput { TuNgay?, DenNgay?, Nguon?, TheoThang }` | `BaoCaoDoanhThuDto` (có `AsOfUtc`, `IsStale` từ lát 2g, `D-686` — §6.2) | `eCommerce.Reports` | ✅ as-built |
| `ChayTongHopAsync` | `ChayTongHopInput { TuNgay?, DenNgay?, GhiAnhTonKho }` | `KetQuaTongHopDto` | `eCommerce.Reports.Aggregate` | ✅ as-built |
| `GetTongQuanDonHangAsync` | `TongQuanDonInput` | `TongQuanDonHangDto` | `eCommerce.Reports` | ✅ as-built — **ngoài** phạm vi `REP-002` (`Q12`) |
| `GetTongQuanTonKhoAsync` | `TongQuanTonKhoInput` | `TongQuanTonKhoDto` | `eCommerce.Reports` | ✅ as-built — **ngoài** phạm vi |
| `GetDashboardAsync` | — | `TongQuanDashboardDto` | `eCommerce.Reports` | ✅ as-built — **ngoài** phạm vi |
| `GetGrossMarginAsync` | `{ TuNgay?, DenNgay?, Nguon?, TheoThang, Sku?, BatBuocCoGiaVon = false, SkipCount = 0, MaxResultCount = 100 }` — luật khoảng như `GetDoanhThuAsync`. `BatBuocCoGiaVon = true` **và** `CostMissing` ⇒ `409` `Reports:0018`; chỉ có `FeesNotAggregated`/`ReadModelBeforeGrossMargin` ⇒ **không** ném `0018` (`D-689`, TC-86). `CostMissing` ở đây là của **cả phạm vi**: lọc SKU A mà SKU B thiếu giá vốn vẫn `0018` (`D-714` (2), TC-100 ①) | `GrossMarginReportDto` | `eCommerce.Reports` (class) **+** `eCommerce.Reports.GrossMargin` (method) — **mọi** dạng gọi, có/không lọc `Sku`, cả tổng kỳ (`D-568`) | ✅ (`ReportAppService.cs:268`) |
| `GetDataQualityAsync` | `{ TuNgay?, DenNgay? }` — luật khoảng như `GetDoanhThuAsync`; bỏ trống cả hai ⇒ 30 ngày gần nhất | **chỉ đếm** số dòng `CostMissing`/`TaxSnapshotMissing`/`SettlementPending`; `CostMissing` đếm **chỉ** trên fact thuộc ô phí khác `NULL` — fact thuộc ô phí `NULL` (`CostMissing = true` do `DEFAULT true`) **không** đếm (`D-571` (3); phạm vi đó đã có `FeesNotAggregated`/`ReadModelBeforeGrossMargin` ở `GetGrossMarginAsync`) — TC-79; kèm `ShippingFeeMissingCount`, `ChannelFeeMissingCount` = tổng hai cột đếm trên các ô phí khác `NULL` (`D-692`) | `eCommerce.Reports` — **với điều kiện** DTO **không** có trường `Cost*Amount`/`CostUnitAmount`/`GrossMargin*`; cần một trường như vậy ⇒ chuyển sang `Reports.GrossMargin` (`D-568` (3)) | ✅ (`ReportAppService.cs:322`) |
| `ExportAsync` | `{ TuNgay, DenNgay, Format, BatBuocCoGiaVon }` | `ExportResultDto` | `eCommerce.Reports.Aggregate` (đề xuất) | ⬜ **không** thực hiện trong `REP-002` — thuộc `ACC-001` (`Q11` = `D-03`/`D-36`) |

**`GrossMarginReportDto`** — ✅ `WP-32` lát 2e (`D-570`, `D-571`, `D-714`; tiền là `decimal?` mang số `numeric(18,2)`). Fact chỉ lưu đơn giá ⇒ tiền giá vốn **dòng** tính ở **hàm thuần lúc đọc** = `IRoundingPolicy.Round(Money.Cua(CostUnitAmount, Currency.Vnd) × Quantity)`, làm tròn **một lần** ở dòng (D9, `D-566` (3)); `CostAmount` = Σ các số đó, **không** làm tròn lại tổng. "**Chỉ phép trừ** qua `eCommerce.Kernel.Money.Money` ⇒ không làm tròn" chỉ áp cho `GrossProfitAmount` (BR-005). Phần chung và ba phần số:

> **Phạm vi khi lọc `Sku`** (`D-714`, **TẠM CHỐT (DEC)**): tổng kỳ, điểm và mọi cờ luôn tính trên cả phạm vi ngày × nguồn, **mọi** SKU, kể cả `CostAmount` và `CostMissing`. Chỉ `HangSku` và `TongSoSku` thu hẹp theo SKU; số của riêng SKU nằm ở hàng của nó.
> `GrossProfitAmount`, `GrossMarginPercent`, `CauNoi` trống, `OrderLevelFeesNotAllocated = true`. So `Sku` không phân biệt hoa thường, bỏ khoảng trắng hai đầu. Lý do: chiết khấu và phí không có theo SKU, nên trộn hai phạm vi trong một khối số thì người đọc trừ ra lãi sai (TC-100 ①).

| Phần | Trường | Nghĩa / quy tắc |
|---|---|---|
| **Chung** (`D-714` (6)) | `TuNgay` · `DenNgay` | khoảng đã đọc, sau khi áp luật khoảng |
| | `DaTongHop` (`bool`) | như `BaoCaoDoanhThuDto`: `false` ⇔ phạm vi không có ô `RptAggDailySales` nào, gồm cả khoảng đã chạy tổng hợp mà không có chứng từ ⇒ UI **không** hiện `0` (TC-100 ④). `NgayTongHopMoiNhat`, `AsOfUtc`, `IsStale`, `DinhNghiaTien` **không** lặp ở đây: lấy từ `/revenue` mà cùng trang đã gọi |
| **Tổng kỳ** + **điểm** ngày/tháng (`Diem[]`, cùng trường) | `RevenueNet` | Σ `Revenue` của các ô `RptAggDailySales` trong phạm vi (đã trừ chiết khấu chứng từ) |
| | `DocumentDiscountTotal` | Σ `DocumentDiscountTotal` của **cùng** các ô (số hạng của cầu nối) |
| | `CostAmount` (`decimal?`) | Σ tiền giá vốn dòng (tính lúc đọc, làm tròn một lần ở dòng) của **cùng** các dòng fact (`D-566` (3)); có **một** dòng `CostMissing` **hoặc** một dòng fact thuộc ô phí `NULL` (trước `WP-32`, `D-571` (4)) ⇒ `null` |
| | `ChannelFeeAmount` / `ShippingFeeActualAmount` (`decimal?`) | Σ cột phí của **cùng** các ô (§5.2.1); có ô phí `NULL` ⇒ `null` |
| | `ShippingFeeMissingCount` · `ChannelFeeMissingCount` (`int?`) · `OrderDocumentCount` (`int`) | `D-692`. Hai số đầu = Σ hai cột đếm của **cùng** các ô; có ô phí `NULL` ⇒ cả hai `null`. `OrderDocumentCount` = Σ `DocumentCount` của các ô `DonHang` trong phạm vi, làm mẫu số "n/m đơn". **Không** đổi `GrossProfitAmount`, `CauNoi` hay cờ nào (TC-91) |
| | `GrossProfitAmount` (`decimal?`) | `RevenueNet − CostAmount − ChannelFeeAmount − ShippingFeeActualAmount` (LG2, `D-181` (6)) — **chỉ** khi **không** lọc `Sku`, `CostMissing = false`, `FeesNotAggregated = false`, `ReadModelBeforeGrossMargin = false`; ngược lại `null` (`D-571` (4): fail-closed; `RevenueNet` vẫn trả như as-built) |
| | `GrossMarginPercent` (`decimal?`) | `GrossProfitAmount / RevenueNet` khi `GrossProfitAmount` có số **và** `RevenueNet <> 0`; ngược lại `null` |
| | `CostMissing` · `SettlementPending` · `FeesNotAggregated` · `ReadModelBeforeGrossMargin` · `OrderLevelFeesNotAllocated` (`bool`) | `CostMissing`: có dòng fact thiếu giá vốn **thuộc ô có phí khác `NULL`** (BR-002); fact thuộc ô phí `NULL` **không** tính (`D-571` (3)). `SettlementPending`: Σ `SettlementPendingCount > 0` ⇒ nhãn *tạm tính* (`D-179`). `FeesNotAggregated`: phạm vi có ô phí `NULL` ở ngày **không** thuộc kỳ `DaChot` ⇒ cảnh báo *"cần tổng hợp lại khoảng này"* (TC-71). `ReadModelBeforeGrossMargin` (`D-571` (2), tính lúc đọc, 0 cột/0 migration): `true` ⇔ phạm vi có ≥ 1 ô `RptAggDailySales` `ChannelFeeAmount IS NULL` có `BusinessDate` thuộc một `RepPeriodCloses` `Status = DaChot` ⇒ nhãn kỳ chốt §10 (TC-79). Hai cờ ô phí `NULL` **rời nhau**, có thể cùng `true`; tính trên các ô của phạm vi đọc, kể cả khi lọc `Sku`. `OrderLevelFeesNotAllocated`: `true` khi gọi có lọc `Sku` (phạm vi là SKU, không phải đơn) |
| **Hàng SKU** (`HangSku[]`, và mọi gọi có lọc `Sku`) | `Sku` · `Quantity` · `LineAmountTotal` | Σ `Quantity`/`LineAmount` các dòng fact của SKU trong kỳ |
| | phân trang + `TongSoSku` (`D-689`) | `SkipCount` ≥ 0, `MaxResultCount` 1..500 (mặc định 100), ngoài khoảng ⇒ `400`; thứ tự `LineAmountTotal` giảm dần rồi `Sku`; `TongSoSku` = tổng số SKU khớp bộ lọc `Sku`, không theo trang (`D-714`). Tổng kỳ, điểm, cờ và `CauNoi` tính trên **toàn bộ** SKU, không theo trang (TC-87) |
| | `CostAmount` (`decimal?`) · `CostMissing` | như tổng kỳ, trên các dòng của SKU (dòng thuộc ô phí `NULL` ⇒ `CostAmount = null`, **không** bật `CostMissing` — `D-571` (3)) |
| | `LineGrossMarginAmount` (`decimal?`) | `Σ LineAmount − CostAmount` của SKU; `null` khi `CostAmount` là `null` (`CostMissing` **hoặc** có dòng thuộc ô phí `NULL` — `D-571` (3)), **cấm** `CostAmount.Value` không kiểm (TC-79). Nhãn bắt buộc khi hiển thị/xuất: *"lãi gộp dòng — trước chiết khấu chứng từ, phí sàn, phí ship"*; tên **khác** `GrossProfitAmount`/`GrossMargin1Amount` (`D-181` T3) |
| | `GrossProfitAmount` | **luôn `null`** ở hàng SKU + `OrderLevelFeesNotAllocated = true` — phí sàn/phí ship **và** chiết khấu chứng từ là số cấp **đơn**, v1 **không** phân bổ (`D-570` (4)); **cấm** trừ nguyên phí đơn, chia phí theo doanh thu/số lượng/`CostUnitAmount` kỳ, hay trừ `0` phí (`D-570` (5), TC-69) |
| **Cầu nối** (`CauNoi`, chỉ khi không lọc `Sku`, `CostMissing = false`, `FeesNotAggregated = false` và `ReadModelBeforeGrossMargin = false`; ngược lại `CauNoi = null`) | `TongLineGrossMarginAmount` · `DocumentDiscountTotal` · `ChannelFeeAmount` · `ShippingFeeActualAmount` · `GrossProfitAmount` | `Σ LineGrossMarginAmount (SKU) − DocumentDiscountTotal − ChannelFeeAmount − ShippingFeeActualAmount = GrossProfitAmount (kỳ)`, lệch **0 đồng** (BR-003, TC-70) |

> 📌 `OrderLevelFeesNotAllocated` (**phí không chia theo SKU**) **khác** `CostMissing` (**không biết giá vốn**): một hàng SKU có thể `CostMissing = false` + `OrderLevelFeesNotAllocated = true`. Muốn LG2 theo SKU ⇒ câu mới cho kế toán (gốc phân bổ là chính sách kế toán) + `D-xx` mới (`D-570` (5)).

### 6.2 REST endpoint (as-built)

| Method | Route | Quyền | Mô tả |
|---|---|---|---|
| `GET` | `/api/v1/reports/revenue` | `eCommerce.Reports` | doanh thu theo ngày/tháng, lọc nguồn |
| `GET` | `/api/v1/reports/orders/summary` | `eCommerce.Reports` | tổng quan đơn (**ngoài** phạm vi `REP-002`) |
| `GET` | `/api/v1/reports/inventory/summary` | `eCommerce.Reports` | tổng quan tồn (**ngoài** phạm vi) |
| `GET` | `/api/v1/reports/dashboard` | `eCommerce.Reports` | 4 KPI (**ngoài** phạm vi) |
| `POST` | `/api/v1/reports/aggregate` | `eCommerce.Reports.Aggregate` | chạy tổng hợp/backfill |
| `GET` | `/api/v1/reports/gross-margin` (`WP-32` lát 2e) | `eCommerce.Reports` **+** `eCommerce.Reports.GrossMargin` (`D-568`) | lãi gộp kỳ/SKU; chỉ `Reports` ⇒ `403` |
| `GET` | `/api/v1/reports/data-quality` (`WP-32` lát 2e, `D-689`) | `eCommerce.Reports` | `GetDataQualityAsync` — chỉ số đếm |

> 📌 Mọi route **chỉ cần** `eCommerce.Reports` (doanh thu, tổng quan, dashboard, data-quality) **không** được trả trường `Cost*Amount`/`CostUnitAmount`/`GrossMargin*`/`GrossMarginRate` — chỉ **đếm** `CostMissing` (`D-568` (3), TC-54).
>
> Test khẳng định **đúng 17 route**, trong đó 11 `GET` (7 route trên + 10 route vận hành `WP-26` — `rebuild*`, `period-close*`, `reconciliation`, `consistency-checks`) và quyền đọc ở cấp class: `Wp08BaoCaoTests.cs:430-470` (tên test còn chữ "5 route" — lịch sử), `RepBatBienTests.cs:227`.

**Response mẫu `GET /api/v1/reports/revenue?tuNgay=2026-11-01&denNgay=2026-11-03`**

```json
{
  "tuNgay": "2026-11-01",
  "denNgay": "2026-11-03",
  "tongDoanhThu": 175600000,
  "doanhThuBanLe": 128400000,
  "doanhThuDonHang": 47200000,
  "tongTienVat": 14048000,
  "tongSoChungTu": 256,
  "daTongHop": true,
  "ngayTongHopMoiNhat": "2026-11-03",
  "dinhNghiaTien": "Doanh thu = Σ thành tiền dòng (CHƯA gồm VAT) − chiết khấu chứng từ. CHƯA trừ hàng trả lại; hoá đơn đã huỷ và đơn đã huỷ KHÔNG được tính.",
  "diem": [
    { "nhan": "2026-11-01", "tuNgay": "2026-11-01", "denNgay": "2026-11-01",
      "doanhThuBanLe": 42000000, "doanhThuDonHang": 15000000,
      "tongDoanhThu": 57000000, "tienVat": 4560000, "soChungTu": 88 }
  ]
}
```

> ⚠️ `daTongHop = false` là **chưa tổng hợp** — UI **không** được hiện `0 đồng`. `dinhNghiaTien` do **server** trả, FE in nguyên câu
> (`ReportingConsts.cs:5-15`: ba nơi hiển thị không được nói ba định nghĩa khác nhau). Mẫu trên là câu as-built; từ lát 2d2 nối thêm câu theo cờ, nguyên văn ở §11 (`D-706`, `D-708`).
>
> ✅ **`WP-32` lát 2g (`D-172`, `D-686`):** `BaoCaoDoanhThuDto` thêm hai trường **additive, nullable**: `asOfUtc` (`DateTime?`, UTC) = thời điểm lượt tổng hợp **THÀNH CÔNG** gần nhất = `RptWatermarks.LastRunAtUtc` **nhỏ nhất của hai dòng `BanLe` và `DonHang`**, không đọc dòng `TonKho` (dòng đó mỗi ngày chỉ cập nhật một lần, `TongHopBaoCaoService.cs:213-229`, nên `isStale` sẽ gần như luôn `true`); tiến cả khi số không đổi, **không** tiến khi backfill ngày cũ (§4.2)
> và `isStale` (`bool?`) = `now − asOfUtc` **>** ABP Setting `Reporting.StaleSeconds` (mặc định **900**, trống/sai ⇒ mặc định); một trong hai nguồn `BanLe`/`DonHang` chưa có lượt nào ⇒ cả `asOfUtc` và `isStale` `null`. **Server** tính `isStale`; FE **không** chép số 900.
> API trả hai trường này từ lát 2g (`ReportingDtos.cs:72,75`, `LayDoTuoiAsync` ở `ReportAppService.cs:608`); màn Web Admin hiện chúng từ `W32-3` (§10). Nhãn *"tạm tính"* là thuộc tính **suy ra** ở tầng đọc/FE cho điểm có ngày kinh doanh = hôm nay (UTC+7); **cấm** thêm bảng/DTO/endpoint/snapshot riêng cho "bản chính thức".

### 6.3 Công thức chỉ tiêu

| Chỉ tiêu | Công thức | Trạng thái |
|---|---|---|
| Thành tiền dòng (POS) | `RetailBillLine.Amount` = `SL × đơn giá − chiết khấu dòng` | ✅ as-built |
| Thành tiền dòng (đơn) | `UnitPrice × Quantity − DiscountAmount` (**trừ** `TaxAmount`, không dùng `LineTotal`) | ✅ as-built (`AnhXaNguonBanHang.cs:108-120`) |
| Doanh thu chứng từ | `Σ thành tiền dòng − chiết khấu chứng từ`, làm tròn 2 chữ số `AwayFromZero` | ✅ as-built (`TongHopDoanhThu.cs:72-100`) |
| Doanh thu báo cáo | `Σ Revenue` của `RptAggDailySales` trong khoảng | ✅ as-built |
| VAT | `Σ VatAmount` của dòng | ✅ as-built |
| Giá vốn (`CostAmount`) | Tiền giá vốn **dòng** = `IRoundingPolicy.Round(Money.Cua(CostUnitAmount, Currency.Vnd) × Quantity)` — **loại tiền = loại tiền doanh thu = VND** (v1, `D-324` (3)); fact chỉ chứa đơn giá đã qua guard loại tiền (§5.2.2 — khác VND ⇒ `CostMissing`, TC-63) nên **không** cần cột tiền tệ; làm tròn **một lần** theo `Currency.DecimalDigits` (VND = 0, `Currency.cs:34`) bằng `IRoundingPolicy` của Kernel (`shared/eCommerce.Kernel/Money/RoundingPolicy.cs:11`, mặc định `RoundHalfAwayFromZeroPolicy` `:25`, BR-XC-001-004), **không** "làm tròn 2 số"; `CostAmount` kỳ = **Σ tiền giá vốn dòng đã làm tròn** (BR-XC-001-005). Fact chỉ lưu đơn giá ⇒ tiền giá vốn dòng tính ở **hàm thuần lúc đọc** (hoặc lúc dựng snapshot kỳ — hoãn khỏi `WP-32`, `D-699`) — đó là lần làm tròn **duy nhất**; tầng đọc/API **không** làm tròn lại tổng đã cộng (D9). `CostUnitAmount` **chụp nguyên** (`numeric(18,4)`) lúc tổng hợp ngày bán qua **`ICostPriceLookup`** (dòng `PrcCostPrices` đã duyệt — D-114 P2, `D-177` ④); thiếu ⇒ `CostMissing = true`; **không** tra lại bảng kỳ để tính lại. Cột tiền tổng `CostAmount` = `numeric(18,2)`; `GrossProfitAmount` **không** là cột (`D-570` (1)) — ra DTO `decimal?` | ✅ (D-114 P2, `D-566`): chụp `TongHopBaoCaoService.cs:537-625`, tính `TinhLaiGop.cs:19-44` |
| Giá vốn đơn vị của kỳ (`RptGrossMarginSnapshot.CostUnitAmount`, **chỉ hiển thị**) | Một đơn giá chụp trong kỳ ⇒ chép nguyên; > 1 đơn giá ⇒ `decimal.Round(CostAmount_kỳ / Σ Quantity, 4, MidpointRounding.AwayFromZero)` với tử số = `CostAmount` đã ghi trên cùng hàng; có dòng `CostMissing` ⇒ `NULL` + cờ; `Σ Quantity = 0` ⇒ đơn giá dòng muộn nhất + `Warning` (chi tiết §5.2.4). Hàm thuần C#, **không** `IRoundingPolicy`; **cấm** làm đầu vào tính `CostAmount`/`GrossProfitAmount`/phân bổ/xuất kế toán | ⬜ **hoãn khỏi `WP-32`** cùng bảng (`D-699`); quy tắc: `D-569`, `D-566` (4) |
| `RevenueNet` (DT ròng) | `Revenue` của `RptAggDailySales` **hoặc** `LineAmount` (chưa VAT) của `RptFactSalesLines`; **cấm** `LineTotal`/`TotalPayment` (đã gồm VAT) | ✅ (D-48; `TongHopLaiGop.cs:72-128`) |
| `CostMissing` | `true` khi không có giá vốn **đã duyệt** hoặc giá vốn **khác loại tiền doanh thu** (§5.2.2) ⇒ `CostAmount`/`GrossProfitAmount` = `NULL`; **tuyệt đối không** ghi `0`, **không** quy đổi tỉ giá. Cờ đọc chỉ tính từ fact thuộc ô phí khác `NULL` (`D-571` (3), §6.1) | ✅ (BR-002, `D-177` (6), `D-324` (3); `TongHopBaoCaoService.cs:571-625`, `TongHopLaiGop.cs:72-128`) |
| Phí sàn (`ChannelFeeAmount`) | Job: Σ `Order.ChannelFeeAmount` (số **DỰ KIẾN**) đã biết của các đơn trong ô, `Math.Round(Σ, 2, AwayFromZero)` một lần ở tổng ô (`D-691`) → `RptAggDailySales.ChannelFeeAmount` (§5.2.1); đọc, không làm tròn lại: Σ cột đó của các ô trong phạm vi. Chưa settlement ⇒ `SettlementPendingCount > 0` ⇒ `SettlementPending = true` (số thực sau settlement **không** có trong DTO `REP-002` — thuộc `REC-002`/`REP-003`, §0.1 D13); đơn không phải sàn / `NULL` ⇒ **không** cấn trừ (không góp vào tổng), không bịa `0` | ✅ (D-114 P3 / Q7, `D-570` (3); `TongHopDoanhThu.cs:207`). Chưa đường nào ghi phí sàn lên đơn thật (`D-693`) |
| Phí ship (`ShippingFeeActualAmount`) | Job: Σ `Order.ShippingFeeActual` (**phí thực trả HVC**, `modules/Sales/eCommerce.Sales.Domain/Order.cs:133`) đã biết của các đơn trong ô, làm tròn như phí sàn (`D-691`) → `RptAggDailySales.ShippingFeeActualAmount`; **không** phải `ShippingFeeCustomer` (phí báo khách); đơn `NULL` ⇒ không cấn trừ | ✅ (D-114 P3, `D-570` (3); `TongHopDoanhThu.cs:208`). Chưa đường nào ghi phí ship lên đơn thật (`D-693`) |
| Đơn chưa có số phí (`ShippingFeeMissingCount`, `ChannelFeeMissingCount`) | Job đếm trong `TongHopDoanhThu`, cùng tập đơn với `DocumentCount` (chỉ đơn có ít nhất một dòng, cũng là tập của `Revenue`): đơn có `ShippingFeeActual` trống; đơn có `ChannelShopId` mà `ChannelFeeAmount` trống. Đọc: Σ của các ô trong phạm vi. Chỉ để cảnh báo, **không** vào công thức lãi gộp | ✅ (`D-692`; `TongHopDoanhThu.cs:210-211`) |
| Lãi gộp (`GrossProfitAmount`, LG2) | `RevenueNet − CostAmount − ChannelFeeAmount − ShippingFeeActualAmount` — **không** có số hạng `TaxAmount`/`VatAmount`. **Cấp tính** (`D-570` (2)): **chỉ** kỳ và điểm ngày/tháng khi **không** lọc `Sku`; bốn số hạng là Σ của **cùng** các ô/dòng fact trong phạm vi; **không lưu**, hàm thuần lúc đọc, chỉ phép trừ ⇒ không làm tròn (D9). `null` khi: có dòng `CostMissing` (BR-002) · có ô phí `NULL` (`FeesNotAggregated` kỳ mở / `ReadModelBeforeGrossMargin` kỳ `DaChot`, `D-571`) · gọi có lọc `Sku` (`OrderLevelFeesNotAllocated`). **Cầu nối:** `Σ LineGrossMarginAmount (SKU) − DocumentDiscountTotal − ChannelFeeAmount − ShippingFeeActualAmount = GrossProfitAmount (kỳ)` (BR-003) | ✅ (D-114 P3 / Q4, `D-570`; `TinhLaiGop.cs:49-54`, cầu nối `TongHopLaiGop.cs:165-189`) |
| Lãi gộp dòng (`LineGrossMarginAmount`, cấp SKU) | `Σ LineAmount − CostAmount` của SKU trong kỳ; `null` khi `CostAmount` là `null` (`CostMissing` **hoặc** có dòng thuộc ô phí `NULL` — `D-571` (3)). Nhãn *"lãi gộp dòng — trước chiết khấu chứng từ, phí sàn, phí ship"*; **không** phải LG2, **cấm** gọi/hiển thị là "lãi gộp" trơn | ✅ (`D-570` (4); `TongHopLaiGop.cs:131-158`) |
| Biên lãi gộp (`GrossMarginPercent`) | `GrossProfitAmount / RevenueNet` khi `GrossProfitAmount` có số **và** `RevenueNet <> 0`; ngược lại `NULL` + cờ (hàng SKU luôn `NULL`) | ✅ (`TongHopLaiGop.cs:72-128`) |

> 📌 **Ghi chú (`D-582`, 20/12/2026 — không đổi công thức):** `RevenueNet` **gộp** tiền điểm (as-built không trừ `PointsUsedAmount`); doanh thu kế toán của `ACC-001` = `RevenueNet − tiền điểm` (`D-166`, `D-582`).
> ✅ **Q4 đã đóng (`D-48` + `D-114` P3):** `RevenueNet` đã là *chưa VAT* nên **KHÔNG** trừ VAT lần nữa; `VatAmount`/`VatPercent` chỉ để hiển thị/tách thuế suất.
> ✅ **Q7 đã đóng (`D-114` P3):** phí sàn **dự kiến** (`Order.ChannelFeeAmount`, `Order.cs:173`) **có** cấn trừ, kèm cờ `SettlementPending`; số thực lấy khi `REC-002` có settlement, chênh lệch điều chỉnh kỳ sau.

### 6.4 Mã lỗi

| Mã | Hằng số | Khi nào | HTTP |
|---|---|---|---|
| `eCommerce:Reports:0001` | `NguonKhongHopLe` | nguồn `TonKho` cho sổ doanh thu | `400` 🔶 |
| `eCommerce:Reports:0002` | `KhoangKhongHopLe` | `từ > đến`; chốt kỳ chưa kết thúc (`D-712`, thuộc [`rep-001`](./rep-001-read-model-job-tong-hop.md) §3.3, TC-29 của tệp đó) | `400` 🔶 |
| `eCommerce:Reports:0003` | `KhoangQuaDai` | khoảng > 366 ngày | `400` 🔶 |
| `eCommerce:Reports:0004` | `DoanhThuAm` | chiết khấu > tổng tiền dòng | `409` 🔶 |
| `eCommerce:Reports:0005` | `DongMoCoi` | dòng không thuộc chứng từ đang xét | `409` 🔶 |
| `eCommerce:Reports:0006` | `TonKhoAm` | ảnh tồn có chiều âm | `409` 🔶 |
| `eCommerce:Reports:0007` | `ChuaTongHop` | chưa có lượt tổng hợp cho khoảng | `200` + `daTongHop=false` |
| `eCommerce:Reports:0008` | `DongTrung` | dòng nguồn trùng trong một lượt | `409` 🔶 |
| `eCommerce:Reports:0009` | `ChungTuKhongCoDong` | chứng từ có chiết khấu mà không có dòng | `409` 🔶 |
| `eCommerce:Reports:0010`–`0017` | `LanChayKhongTonTai` · `KyDaChot` · `KyChongLan` · `KhongHoTroRebuild` · `ConLechChuaXuLy` · `ChuyenTrangThaiKhongHopLe` · `ThieuLyDo` · `CheckpointKhongCo` | vận hành read-model `WP-26` (thuộc `REP-001`); `REP-002` gặp **`0011`** khi tổng hợp/backfill ngày thuộc kỳ đã chốt | `ReportingErrorCodes.cs:45-66` 🔶 |
| `eCommerce:Reports:0018` | `ThieuGiaVon` | thiếu giá vốn khi xem với `BatBuocCoGiaVon = true` (`D-689`; `ReportAppService.cs:284`); thiếu khi xuất: kế hoạch, thuộc `ACC-001` | `409` ✅ (`eCommerceHttpApiHostModule.cs:459`) |
| `eCommerce:Reports:0019` | *(kế hoạch)* `XuatThieuGiaVon` | lần xuất đã bị từ chối (thuộc `ACC-001`) | `409` |
| `eCommerce:Reports:0020` | *(kế hoạch)* `TaxSnapshotMissing` | tách theo thuế suất khi thiếu snapshot | `409` |
| `eCommerce:Reports:0021` | `ChotKyKhiCoMocGiaoTat` | chốt kỳ khi cờ `Reporting:DonHangTheoMocGiao` tắt (§11, `D-705`); thông báo nói đơn hàng đang tính theo ngày tạo, cần bật nguồn mới và rebuild trước | `409` ✅ (`eCommerceHttpApiHostModule.cs:460`) |

> ⚠️ **Đánh số lại mã kế hoạch (v0.5):** v0.4 đặt `0010`–`0012`, nhưng `WP-26` đã dùng `0010`–`0017` với nghĩa khác ⇒ mã kế hoạch dời sang `0018`–`0020`.
> `WP-32` đã cấp chính thức `0018` và `0021`; `0019`, `0020` vẫn giữ chỗ, chưa có đường ném (`ReportingErrorCodes.cs:69-74`). **Cấm** dùng lại số đã có nghĩa.
>
> 🔶 **HTTP status của các mã mang dấu 🔶 chưa đối chiếu từng mã** trong `AbpExceptionHttpStatusCodeOptions` ở Host — mã nào không map sẽ thành `403`
> (`ReportingErrorCodes.cs:8-9`). Việc map là điều kiện của WP code, **chưa** kiểm trong tài liệu này.

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

**Không áp dụng — as-built:** `REP-002` không phát ETO nào. Read-model **không phải nguồn sự thật**; **cấm** module khác
phụ thuộc vào nó để quyết định nghiệp vụ (kế thừa `XC-005` §7). Bản v0.1 đề xuất `RevenueFactRefreshedEto` — **không còn hiệu lực**.

### 7.2 Sự kiện **tiêu thụ** (nguồn dữ liệu)

**Không áp dụng — as-built:** job **đọc thẳng** repository của module nguồn theo cửa sổ ngày, **không** tiêu thụ ETO (`D-47` đã chốt hướng này):

| Nguồn | Bảng / entity | Điều kiện lọc | Module chủ | Hợp đồng |
|---|---|---|---|---|
| Bán lẻ | `RetailBill` + `RetailBillLine` | `Status = Completed` | `Pos` | project reference tới Domain (`ReportingApplicationModule.cs:12-14`) |
| Đơn hàng | `Order` + `OrderLine` | `!IsCancelled` | `Sales` | như trên |
| Tồn kho | `InventoryItem` | chỉ cho ảnh tồn (**ngoài** `REP-002`) | `Inventory` | như trên |
| Giá vốn (✅ `WP-32`) | `PrcCostPrices` — **không** đọc entity | dòng `DaDuyet` hiệu lực tại `BusinessDate` | `Pricing` | ✅ hợp đồng đã có: port `ICostPriceLookup.GetApprovedCostManyAsync(GetApprovedCostManyInput)` ở `eCommerce.Pricing.Application.Contracts` (`CostPriceContracts.cs:108-115`) — **không** `IApplicationService`, **không** `[Authorize]` ⇒ job nền gọi được. ✅ **Host resolve được port** từ lát 2b: tên lớp `CostPriceLookupAdapter` không kết thúc bằng `CostPriceLookup` nên ABP không tự gắn interface, phải có `[ExposeServices]` (`CostPriceLookupAdapter.cs:16`; `D-688`, TC-85). `WP-32` đã thêm tham chiếu `Pricing.Application.Contracts` (`eCommerce.Reporting.Application.csproj:19`) |
| Mốc giao `DonHang` (✅ `WP-32`, Q10, `D-567`) | `ShpShipments` — **không** đọc entity | `Delivered` + `StatusSource = Reconciliation`, ba truy vấn lọc ở server: (1) `ConfirmedAtUtc` trong cửa sổ job — **tìm** ô bị chạm; (2) mỗi ô D bị chạm: mốc giao (`ProviderDeliveredAtUtc ?? ConfirmedAtUtc`) **hoặc** `ConfirmedAtUtc` trong `[D, D+1)` UTC+7 — **nạp đủ** mọi dòng xếp vào D (§4.2, TC-42 ⑩); (3) theo tập `OrderId` của fact đang ở ô thuộc S — tìm ô đích mới khi tính bao đóng (§4.2, TC-42 ⑪) | `ShippingHub` | ✅ **port đọc** ở `eCommerce.ShippingHub.Application.Contracts` (khuôn `ICostPriceLookup`/`ICodLedgerReader` `D-563`: không `IApplicationService`, không `[Authorize]`) trả `ProviderDeliveredAtUtc ?? ConfirmedAtUtc`: `IDeliveredShipmentReader` (cài ở `DeliveredShipmentReader.cs:11-71`; `REP-002-arch` §3.2, `SHP-002` §7.4); **không** dùng `ShipmentDeliveredEto` (`DeliveredAtUtc` = `ConfirmedAtUtc`, `OccurredAtUtc` là mốc **thô** chưa kẹp) |

> 🚨 **Nợ kiến trúc đã biết:** đọc entity module khác (3 dòng đầu) qua **project reference tới Domain** — không qua `*.Application.Contracts`/ETO (`XC-002`/L9); giá vốn **không** được nối thêm vào nợ này (`D-177` ④).
> Đây là lựa chọn **có chủ ý** của `WP-08` (chú thích `ReportingApplicationModule.cs:12-14`): tránh kéo tầng Application của 3 module vào mọi test.
> `REP-002` **không** mở lại; `Q12` đã đóng (`Closed — D-175`, ngoại lệ ngoài phạm vi); nếu cần đổi, đó là quyết định kiến trúc mới.
>
> 📌 Hệ quả dữ liệu: `ChannelHub` **không** đẩy đơn trực tiếp vào read-model — đơn sàn phải thành `Order` của `Sales` trước, đúng `D-47`.
> Thuế của dòng đơn sàn đến từ `OrderLine.TaxAmount`; ETO sàn **không** mang trường thuế ⇒ đây là gốc của `TaxSnapshotMissing`.

### 7.3 Webhook / API ra ngoài

**Không áp dụng — lý do:** `REP-002` không nhận webhook NCC và không gọi NCC. Mọi biên vào từ ngoài đã được chống trùng ở module nguồn
(`XC-002` §7.2) **trước khi** ghi bảng nguồn; read-model thừa hưởng tính idempotent đó.

**Idempotency key:**

| Đối tượng | Cách sinh khoá | Lưu ý |
|---|---|---|
| Dòng fact | `(TenantId, Nguon, SourceLineId)` | ⭐ UNIQUE ở DB — hàng rào thật khi 2 lượt chồng nhau |
| Thay thế theo ngày | `(TenantId, BusinessDate, Nguon)` | xoá–chèn cả ô ⇒ chạy lại không nhân đôi |
| Lượt tổng hợp | khoá phân tán `report:tong-hop` | **không** thay cho UNIQUE; Redis chết vẫn đúng |
| Xuất file (⬜) | `Report:Export:revenue:{tenantId}:{from}:{to}:{hash(filter)}` | **cấm** dùng `DateTime.Now` làm khoá |

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến & Business Rules

| Mã | Bất biến / quy tắc (kiểm chứng được) | Cơ chế bảo vệ | Test |
|---|---|---|---|
| **BR-REP-002-001** | **Đường đọc** doanh thu/lãi gộp chỉ chạm `Rpt*`; **cấm** query `PosRetailBills`/`OrdOrders` **trong đường đọc**. BR **không áp** cho job tổng hợp — `TongHopBaoCaoService` và bộ nạp đơn `BoNapDon` của job **phải** đọc bảng nguồn. Ngoại lệ as-built **ngoài phạm vi** `REP-002`: **đúng một** method `GetTongQuanDonHangAsync` (D-175) | `ReportAppService.GetDoanhThuAsync` chỉ dùng `IRepository<RptAggDailySales>`; ✅ `GetGrossMarginAsync` lấy phí từ cột phí của `RptAggDailySales` (`D-570` (3)), **không** từ `Order.ChannelFeeAmount`/`ShippingFeeActual`; test quét mã nguồn allow-list **hai** mục: job (`TongHopBaoCaoService` + `BoNapDon`) và `GetTongQuanDonHangAsync` | **TC-02**, **TC-76** |
| **BR-REP-002-002** | Thiếu giá vốn ⇒ `CostAmount`/`GrossProfitAmount` = `NULL` + cờ `CostMissing`; phí sàn mới là số **dự kiến** (chưa settlement) ⇒ cờ `SettlementPending` (số thực thuộc `REC-002`/`REP-003`, §0.1 D13); đơn **chưa có** số phí ship/phí sàn ⇒ phải đếm và hiện số đơn cạnh lãi gộp, công thức giữ nguyên (`D-692`); phạm vi có ô phí `NULL` (tổng hợp trước khi có cột phí) ⇒ `GrossProfitAmount = NULL` + `FeesNotAggregated` (kỳ mở) hoặc `ReadModelBeforeGrossMargin` (kỳ `DaChot`, `D-571`), fact của ô đó ⇒ `CostAmount = NULL` nhưng **không** bật `CostMissing`; dòng fact có trước migration `WP-32` mang `CostMissing = true` (`DEFAULT true`, §5.2.2); hàng SKU / gọi lọc `Sku` ⇒ `GrossProfitAmount = NULL` + `OrderLevelFeesNotAllocated` (cờ **khác** `CostMissing`, `D-570` (4)); **cấm** `0` thay cho *không biết*, **cấm** trừ `0` phí hay phân bổ phí đơn về SKU | ✅ `WP-32`: hàm thuần lãi gộp (`TinhLaiGop.cs`, `TongHopLaiGop.cs`; `D-570`, §6.1/§6.3) + resolver = `ICostPriceLookup` (`AmountValue = null` ⇒ `CostMissing`, as-built `CostPriceLookupAdapter.cs:76-80`) + **guard loại tiền** (`CurrencyCode` khác VND/`null` ⇒ `CostMissing` + `Warning`, không quy đổi — §5.2.2, `D-324` (3)) + CHECK trên fact `CostMissing = (CostUnitAmount IS NULL)` + hai CHECK trên `RptGrossMarginSnapshot` (`CostMissing = (CostUnitAmount IS NULL)`, `CostMissing = (CostAmount IS NULL)`, §5.2.4 — hoãn khỏi `WP-32`, `D-699`). DTO chỉ mang **cờ**, FE dựng nhãn từ cờ (§10); **không** có trường `warnings[]` | **TC-16**, **TC-36**, **TC-40**, **TC-41**, **TC-45**, **TC-60**, **TC-63**, **TC-64**, **TC-69**, **TC-71**, **TC-72**, **TC-73**, **TC-78**, **TC-79**, **TC-84**, **TC-85**, **TC-86**, **TC-91**, **TC-92**, **TC-100** |
| **BR-REP-002-003** | Tổng báo cáo **=** `Σ` chứng từ nguồn (bán lẻ + đơn), sai lệch 0 đồng; ✅ lãi gộp: cầu nối `Σ LineGrossMarginAmount (SKU) − DocumentDiscountTotal − ChannelFeeAmount − ShippingFeeActualAmount = GrossProfitAmount (kỳ)` lệch 0 đồng (`D-570` (4)) | `TongHopDoanhThu` + test đẳng thức; ✅ khoảng đọc lại (`D-686`) và xoá đúng nguồn (§4.2) để đẳng thức còn đúng với ngày hôm nay và ngày có cả hai nguồn | **TC-03**, **TC-68**, **TC-70**, **TC-82**, **TC-87**, **TC-88**, **TC-100** |
| **BR-REP-002-004** | Bảng fact **chỉ** chứa số cộng được; **cấm** lưu tỉ lệ/trung bình. **Ngoại lệ tường minh** (`D-569`): `RptGrossMarginSnapshot.CostUnitAmount` (đơn giá bình quân của kỳ) — cột **chỉ hiển thị**, **cấm** làm đầu vào tính tiền/cộng gộp, **không** xoá nhân danh BR này; bảng hoãn khỏi `WP-32` (`D-699`). `GrossProfitAmount` **không** lưu ở bảng `Rpt*` nào (`D-570` (1) — lý do là phân bổ + độ cũ sau settlement, **không** phải BR này) | Review schema; test gộp tháng = Σ ngày; ✅ quét mô hình EF | **TC-04**, **TC-75** |
| **BR-REP-002-005** | Tiền `numeric(18,2)`, số lượng `numeric(18,3)`; **ngoại lệ** (`D-566`): **đơn giá vốn chụp** `CostUnitAmount` (fact + `RptGrossMarginSnapshot`, bảng sau hoãn khỏi `WP-32` — `D-699`) = `numeric(18,4)` theo nguồn, chép nguyên — tiền tổng `CostAmount` vẫn `numeric(18,2)`; `GrossProfitAmount` **không** lưu, là hiệu các số `numeric(18,2)` đã chốt (`D-570` (1)). Tiền giá vốn dòng làm tròn **một lần** qua `IRoundingPolicy` (theo `Currency.DecimalDigits`), kỳ = Σ dòng đã làm tròn, tầng đọc **không** làm tròn lại. Tổng phí của ô làm tròn **một lần** 2 chữ số `AwayFromZero` (`D-691`, §5.2.1). **Cấm** `double`/`float`; tiền lãi gộp **phải** qua `eCommerce.Kernel.Money.Money`. Vế "cấm so tiền bằng `==`" chỉ là **quy ước review** — **chưa** có test tự động (ghi rõ, không hứa máy kiểm) | `HasPrecision` trong `ConfigureReporting` (`(18, 4)` cho `CostUnitAmount`); test reflection `double`/`float` (TC-34); `Money` + `IRoundingPolicy` cho tiền lãi gộp (✅ `WP-32`) | **TC-34**, **TC-46**–**TC-50**, **TC-56**–**TC-59**, **TC-90**, **TC-100**, NFR-010 |
| **BR-REP-002-006** | Chạy lại cùng `(ngày, nguồn)` ⇒ số liệu **không đổi**, **0** dòng trùng | Thay thế theo ngày + UNIQUE `(TenantId, Nguon, SourceLineId)`; ⬜ bảng kỳ: UNIQUE `NULLS NOT DISTINCT` (§5.2.4 — hoãn khỏi `WP-32`, `D-699`); ✅ cột phí xoá–chèn cùng ô (§5.2.1); ✅ ô giống hệt ⇒ không ghi (§4.2) | **TC-06**, **TC-09**, **TC-65**, **TC-77**, **TC-81**, **TC-89**, **TC-94** |
| **BR-REP-002-007** | Mọi lượt tổng hợp chạy dưới khoá `report:tong-hop` (chờ 2 s) | `TongHopBaoCaoService.cs:119` | **TC-10**, **TC-11** |
| **BR-REP-002-008** | Dữ liệu nguồn bất thường **phải ném/lộ ra**: doanh thu âm, dòng mồ côi, dòng trùng, chứng từ rỗng | `ReportingErrorCodes` + `TongHopDoanhThu` | **TC-05** |
| **BR-REP-002-009** | Mọi công thức nằm trong **hàm THUẦN**, không DI/DB/đồng hồ | `TongHopDoanhThu`, `AnhXaNguonBanHang`, `KhoangTongHop`; ✅ hàm thuần lãi gộp (`D-570` (1)) | **TC-01**, **TC-21**, **TC-68** |
| **BR-REP-002-010** | Cách ly tenant 100 %: mọi entity `IMultiTenant`; **cấm** đọc xuyên tenant | query filter của ABP; ✅ job đổi ngữ cảnh từng tenant trước khi mở UoW (§4.2) | **TC-12**, **TC-93** |
| **BR-REP-002-011** | **Một chiều**: module nguồn **cấm** tham chiếu `eCommerce.Reporting.*` | test reflection quét assembly nguồn | **TC-32** |
| **BR-REP-002-012** | **Cấm** dựng SQL nối chuỗi; chiều phân tích là tập đóng (`NguonBaoCao`/enum) | LINQ + enum; test quét mã nguồn | **TC-13** |
| **BR-REP-002-013** | Mọi phản hồi doanh thu mang `DaTongHop` + `NgayTongHopMoiNhat` + `DinhNghiaTien`; `DaTongHop=false` **không** được hiện `0`. *Ngoại lệ (`D-714` (6)): phản hồi lãi gộp chỉ mang `DaTongHop`; hai trường còn lại lấy từ `/revenue` mà cùng trang đã gọi* | DTO + UI | **TC-15**, **TC-07**, **TC-94**, **TC-100** |
| **BR-REP-002-014** | Thuế dùng **số ĐÃ CHỐT** trên dòng; **cấm** tính lại theo cấu hình hiện tại; lãi gộp **độc lập VAT** (không trừ VAT lần nữa) | `AnhXaNguonBanHang` lấy `VatAmount`/`TaxAmount` sẵn có; hàm thuần lãi gộp không có số hạng `Tax`/`Vat` | **TC-23**, **TC-38**, **TC-39** |
| **BR-REP-002-015** | Mọi lần xuất **chứng từ** có nhật ký + `ContentHash` + `RequestedBy` — **thuộc `ACC-001`**, **không** thực hiện trong `REP-002`; CSV ở FE **không** tính | kế hoạch `ACC-001` (`AccExportRuns`/`AccExportArtifacts`); §3.2 | **TC-08** |
| **BR-REP-002-016** | Thiếu ngữ cảnh tenant / không có quyền ⇒ **từ chối**, không trả dữ liệu. Lãi gộp (lộ giá vốn) đòi **thêm** `eCommerce.Reports.GrossMargin` (con của `Reports.Default`, `D-568`); method chỉ cần `eCommerce.Reports` **không** trả trường giá vốn/lãi gộp | `[Authorize]` cấp class + query filter; ✅ `[Authorize(Reports.GrossMargin)]` ở method + action lãi gộp; quét DTO | **TC-31**, **TC-33**, **TC-51**–**TC-55** |
| **BR-REP-002-017** | *Cờ `Reporting:DonHangTheoMocGiao` **chỉ** đổi đơn nào được tính, vào ngày nào (gồm câu "Không dùng `Order.CreationTime`"), và hai `Warning`: các phần đó áp khi cờ bật, cờ tắt ⇒ theo hàng cờ ở §11 (`D-700`). Mọi phần khác áp ở **cả hai** trạng thái cờ: giữ nguyên fact ở kỳ `DaChot` (nhánh i), nhánh (ii), bao đóng S, khoá giao dịch, xoá đúng nguồn, năm cột phí. Thiếu chúng khi cờ tắt thì tắt cờ rồi rebuild gặp `23505` (TC-99 ⑤). Cờ tắt mà ngày tạo thuộc kỳ `DaChot`, fact đang ở ngày mở ⇒ giữ ở ngày fact, không ném `0011`: xem hàng `D-707` ở §12.* Nguồn `DonHang` chỉ ghi doanh thu khi vận đơn của đơn đã `Delivered` và được đối soát xác nhận (`Source = Reconciliation`, `ConfirmedAtUtc <> null`), và đơn chưa huỷ. Mỗi lượt log một `Warning` ghi số đơn đã vào doanh thu mà trạng thái giao hàng trên đơn chưa là `Delivered`. (`D-697`) Webhook `Delivered` đơn thuần (`PendingConfirmation`) **KHÔNG** sinh dòng fact. Đơn không có vận đơn: `WP-32` **không** ghi doanh thu. Mỗi lượt log một `Warning` ghi số đơn chưa huỷ, đã `Delivered`, không có vận đơn được xác nhận trong khoảng đọc lại. Mốc ghi nhận của nhóm này do kế toán chọn trước khi bật nguồn mới ở production. (`D-698`) *Làm rõ: khoảng đọc lại tính theo lúc đơn chuyển `Delivered`; cách đếm: `REP-002-arch` §5.2; câu log ghi "không có vận đơn được xác nhận". Số đếm của cả hai `Warning` gồm mọi đơn lượt đó đã tính, kể cả đơn ở ô giống hệt bản đang lưu nên không ghi lại. Số đếm bằng 0 vẫn log: cờ bật thì mỗi lượt log đủ hai `Warning`, số đơn là trường có cấu trúc (§13); cờ tắt thì không log cả hai (`D-697`, `D-698`).* **Mốc giao** (`D-567`) = `min(ProviderOccurredAtUtc ?? ReceivedAtUtc, ReceivedAtUtc)` của lần áp `Delivered` qua đối soát (≤ `ConfirmedAtUtc`); không có mốc hãng / `ConfirmFromReconciliation` / mốc < `CreatedAtUtc` (+ log `Warning`) ⇒ `ConfirmedAtUtc`. `OccurredAtUtc` = mốc giao; `BusinessDate` = ngày UTC+7 của mốc giao, **trừ khi** ngày đó thuộc kỳ `DaChot` ⇒ ngày UTC+7 của `ConfirmedAtUtc` (điều chỉnh kỳ sau, nhận ra bằng `date(OccurredAtUtc + 7h) ≠ BusinessDate`); ngày xác nhận cũng `DaChot` ⇒ `Reports:0011`, cả lượt không commit, fact cũ ở ô mở giữ nguyên (`D-683`). **Vị trí tất định** (ba nhánh theo fact hiện có của dòng, §4.2): (i) fact ở ngày thuộc kỳ `DaChot` ⇒ **giữ nguyên**, không ghi lại, ô đó không "bị chạm" (bỏ qua + log `Information`) — quy tắc "kỳ `DaChot` ⇒ ngày xác nhận" chỉ áp cho dòng không thuộc nhánh này; (ii) fact ở ô **mở** D′ ≠ D (dữ liệu `WP-08` theo `CreationTime`, hoặc kỳ mở lại rồi rebuild) ⇒ D′ cũng bị chạm, tính lại cả D′ trong **cùng** UoW với D; (iii) chưa có fact ⇒ quy tắc ngày. Nhờ vậy chạy lại/backfill/rebuild (kể cả sau mở lại kỳ, kể cả lượt đầu trên dữ liệu `WP-08`) cho cùng kết quả, không `23505`, không đếm đôi, không sửa số kỳ đã chốt (`D-114` P4). **Không** dùng `Order.CreationTime` (D-114 P4) | ✅ `WP-32`: job tra fact hiện có theo UNIQUE `(TenantId, Nguon, SourceLineId)` trước khi xếp ngày; nhặt vận đơn theo `ConfirmedAtUtc` để **tìm** ô bị chạm; mỗi ô D bị chạm nạp **mọi** vận đơn xếp vào D (hợp truy vấn mốc giao ∈ `[D, D+1)` và `ConfirmedAtUtc` ∈ `[D, D+1)` UTC+7, lọc bằng quy tắc xếp ngày, bỏ dòng đã có fact ở ô `DaChot`) rồi xoá–chèn cả ô (`D-47`, §4.2) — thiếu bước nạp đủ ⇒ mất doanh thu ô cũ (TC-42 ⑩); bao đóng ô bị chạm S ghi trong **một** UoW: cổng `0011` mọi ô → xoá mọi ô → chèn, ngày tăng dần (§4.2) — thiếu ⇒ `23505` hoặc đếm đôi (TC-42 ⑪); mốc đọc qua port `ShippingHub.Application.Contracts` (`ProviderDeliveredAtUtc ?? ConfirmedAtUtc`); ✅ năm cột phí ghi **cùng** ô ngày với doanh thu (`D-570` (3), `D-692`); ✅ khoá giao dịch kỳ chốt + ghi `DonHang` giữ tới commit (§8.2, `D-572` (3)) | **TC-42**, **TC-74**, **TC-80**, **TC-81**, **TC-83**, **TC-97**, **TC-98**, **TC-99** |
| **BR-REP-002-018** | **Chứng từ huỷ/không hoàn tất KHÔNG vào doanh thu** — **tại thời điểm tổng hợp**: chỉ `RetailBill.Status = Completed` và `Order.IsCancelled = false` sinh dòng fact. Huỷ **sau** khi ngày đó đã tổng hợp: chứng từ còn trong **khoảng đọc lại** (`Reporting.LookbackNgay`, mặc định 3 ngày — §4.2; bán lẻ tính theo ngày của hoá đơn, đơn giao vận tính theo `ConfirmedAtUtc`, khi cờ §11 tắt thì theo ngày tạo đơn) ⇒ lượt kế tiếp tự đưa ra khỏi `Rpt*` (✅ `D-686`, `WP-32`, `KhoangTongHop.cs:43-61`). **Cũ hơn** khoảng đó ⇒ **không** tự rời, phải **backfill ngày đó** bằng `POST /api/v1/reports/aggregate` hoặc điều chỉnh kỳ sau (ngày thuộc kỳ `DaChot` ⇒ backfill bị chặn `Reports:0011` — mở lại kỳ trước hoặc điều chỉnh kỳ sau) | Bộ lọc nguồn `TongHopBaoCaoService.cs:341-345` + ✅ khoảng đọc lại + backfill theo ngày | **TC-30**, **TC-44** |

> 📌 **Phạm vi BR-001:** chỉ áp **đường đọc** (`ReportAppService`) — job `TongHopBaoCaoService` **phải** đọc bảng nguồn nên **không** bị quét.
> `TC-02` quét `modules/Reporting/**` với allow-list **hai** mục: job, gồm `TongHopBaoCaoService.cs` (inject `IRepository<Order>`/`<OrderLine>`) và bộ nạp đơn `BoNapDon.cs:19-24` do job dựng; và method `GetTongQuanDonHangAsync`
> (báo cáo **tổng quan đơn**, `ReportAppService.cs:109-168`, đọc tại `:125-135`) — ngoại lệ as-built **NGOÀI** phạm vi `REP-002` (`Q12` = `Closed (D-175)`, thuộc `WP-08`). Mọi `IRepository<Order>`/`<OrderLine>` hay chuỗi `OrdOrders`/`OrdOrderLines` **khác hai mục trên** ⇒ **đỏ**.

### 8.2 Xử lý đồng thời

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | 2 instance cùng tổng hợp | Khoá `report:tong-hop` + UNIQUE fact |
| 2 | **Redis chết** | Job vẫn chạy; UNIQUE + thay thế theo ngày là hàng rào cuối (`XC-003` D2) |
| 3 | 2 lượt cùng ghi một ngày/nguồn | Xoá–chèn trong cùng UoW ⇒ kết quả là **một** phiên bản |
| 4 | Người đọc trong khi job đang ghi | Đọc bản **đã commit**; không khoá bảng (thay thế theo ô) |
| 5 | Job ghi fact nhưng gộp lỗi | **Cùng UoW** ⇒ rollback cả hai ⇒ hai tầng không lệch (BR-003) |
| 6 | Người dùng bấm chạy khi job đang chạy | `409 eCommerce:Lock:0001` — **không** im lặng bỏ qua |
| 7 | ⬜ 2 người cùng xuất | UNIQUE `(TenantId, IdempotencyKey)` khi có bảng |
| 8 | ✅ **Chốt kỳ chen giữa cổng `0011` và commit của lượt ghi** (`D-572` (3); `CongKyChot.cs:53-83`). Trước `WP-32` cổng là lệnh đọc thường, chốt kỳ chỉ giữ khoá Redis riêng ⇒ số kỳ có thể đổi **sau** khi băm | Lượt ghi giữ khoá kỳ chốt **shared** **trước** khi đọc `RepPeriodCloses`; chốt/mở kỳ giữ **exclusive** trước khi đọc kỳ, đối chiếu và băm. Chốt kỳ chờ lượt ghi commit; lượt ghi đến sau thấy `DaChot` ⇒ `0011` — TC-80 |
| 9 | ✅ **Rebuild song song với job / `POST /aggregate`** cùng tenant (hai khoá Redis khác nhau, S có thể trùng ô) | Khoá ghi `DonHang` exclusive theo tenant, giữ tới commit ⇒ bên sau chờ rồi đọc bản đã commit; không `23505` — TC-81 |

**Khoá phân tán (as-built):**

| Tên khoá | Phạm vi | Vì sao cần | Chờ / TTL |
|---|---|---|---|
| `report:tong-hop` (✅ lát 2g: host giữ tên này, tenant dùng `report:tong-hop:{tenantId}`) | toàn cụm, tách theo tenant | chỉ 1 lượt tổng hợp ghi cùng lúc; tách theo tenant để lượt của tenant này không chặn tenant khác (TC-93) | chờ **2 s** (`TongHopBaoCaoService.cs:44,119`; hằng `ReportingLockKeys.cs:12`) |
| `report:rebuild:{tenant}:{projection}` · `report:period-close:{tenant}` · `report:reconciliation:{tenant}` | theo tenant | ✅ vận hành `WP-26` (thuộc `REP-001`) — `REP-002` **không** giành các khoá này | `ReportingLockKeys.cs:15-24` |
| `report:export:{tenantId}` | theo tenant | ⬜ chỉ 1 lần xuất hoạt động | chờ **30 s** (kế hoạch) |

**Khoá giao dịch PostgreSQL (✅ lát 2b, 2b2, `CongKyChot.cs`; chi tiết `REP-002-arch` §4)** — tầng DB, tự nhả lúc commit/rollback, dùng chung với `REP-003`; ba hằng không gian đặt trong `ReportingLockKeys`, khoá con = băm `int` của `TenantId`:

| Khoá | Bên giữ | Chờ |
|---|---|---|
| kỳ chốt — **shared** (`pg_advisory_xact_lock_shared`) | job, `POST /aggregate`, rebuild, ảnh tồn kho | 30 s |
| kỳ chốt — **exclusive** (`pg_advisory_xact_lock`) | `ClosePeriodAsync`, `ReopenPeriodAsync` | 2 s |
| ghi `DonHang` — **exclusive** | job, `POST /aggregate`, rebuild `DoanhThu`; luôn xin **sau** khoá kỳ chốt | 30 s |
| đối chiếu — **exclusive** (lát `2b2`, `D-696` (4)) | `POST /reconciliation`, `ClosePeriodAsync` (xin **sau** khoá kỳ chốt) | 2 s |

> Hết hạn chờ ⇒ `eCommerce:Lock:0001` (`409`; job định kỳ bỏ lượt + log). Không có UoW transactional ⇒ **ném**, vì khoá giao dịch ngoài transaction nhả ngay và không bảo vệ gì.

> ⚠️ **Tên khoá KHÔNG chứa tiền tố** `ecommerce:` — tiền tố do `AbpDistributedLockOptions.KeyPrefix` ghép vào
> (`src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:249,264`). Viết đủ tiền tố ⇒ **tiền tố đôi**.

### 8.3 Bảng ánh xạ module → đoạn khoá

| Module / project | Đoạn `<module>` trong khoá | As-built |
|---|---|---|
| `modules/Reporting/*` | `report` | ✅ `report:tong-hop` + 3 khoá `WP-26`, gom một chỗ ở `ReportingLockKeys` |

---

## 9. Phân quyền

| Permission | Method được gán | Vai trò đề xuất | As-built |
|---|---|---|---|
| `eCommerce.Reports` | `GET` doanh thu / đơn / tồn / dashboard | Kế toán · Kế toán trưởng · Quản lý · Admin tenant | ✅ cấp **CLASS** (`ReportsController.cs:21`) |
| `eCommerce.Reports.Aggregate` | `POST /aggregate` | Admin tenant | ✅ override ở method (`ReportsController.cs:78`) |
| `eCommerce.Reports.Rebuild` / `.PeriodClose` / `.PeriodReopen` / `.Reconcile` | route vận hành `WP-26` | Admin tenant (`D-270`) | ✅ — thuộc `REP-001`, **ngoài** `REP-002` |
| `eCommerce.Reports.GrossMargin` (`D-568`) | `GetGrossMarginAsync` + action `GET /api/v1/reports/gross-margin` — **mọi** dạng gọi (có/không `Sku`, cả tổng kỳ) | **Mặc định chỉ** role `admin` tenant (cấp qua `DbMigrator`); *Kế toán trưởng* là vai **đề xuất** để admin tenant tự gán | ✅ lát 2e: hằng `eCommerceConsts.Permissions.Reports.GrossMargin` (`eCommerceConsts.cs:368`) + `reports.AddChild(...)` (`eCommercePermissionDefinitionProvider.cs:223`) cạnh 4 quyền `D-270`; `[Authorize]` ở `ReportAppService.cs:267` và `ReportsController.cs:63`; **con** của `Reports.Default` ⇒ AND với class (phải có **cả hai**). Lý do không dùng `eCommerce.Reports`: lãi gộp theo SKU + doanh thu SKU suy ngược ra giá vốn (`PRC-001` BR-013); không dùng `eCommerce.Pricing.CostPrice.View` (`PricingPermissions.cs:36`): cấp thừa toàn bảng giá vốn + Reporting phụ thuộc hằng của Pricing |
| `eCommerce.Reports.Export` | ⬜ `ExportAsync` (thuộc `ACC-001`) | Kế toán trưởng/Kế toán | ⬜ chưa có — **không** trong `REP-002` |

**Bắt buộc:** khai hằng ở `eCommerceConsts.cs:344-369` **và** định nghĩa trong `eCommercePermissionDefinitionProvider` — thiếu một nơi
⇒ ABP từ chối **mọi** người (`403`). Thêm permission **không** tự cấp cho role `admin` — phải chạy `DbMigrator`; `Reports.GrossMargin` **không** tự cấp cho role nào đang có `eCommerce.Reports`.
Method chỉ cần `eCommerce.Reports` (doanh thu, dashboard, tổng quan, data-quality) **không** được mang trường `Cost*Amount`/`CostUnitAmount`/`GrossMargin*`/`GrossMarginRate` — chỉ **đếm** dòng `CostMissing` (`D-568` (3)).
Đỏ khi vi phạm: TC-51 (hằng ↔ định nghĩa), TC-52 (reflection `[Authorize]` + quan hệ con), TC-53 (`403`/`200`/`401`), TC-54 (quét DTO), TC-55 (seed).

---

## 10. UI Mockup & mapping dữ liệu

**Có UI** (`apps/admin-web`, màn `/report/revenue`) — vùng doanh thu và vùng lãi gộp (`W32-3`):

| Vùng | Dữ liệu | Nguồn (DTO) | Quy tắc |
|---|---|---|---|
| Chọn kỳ + nguồn + gộp tháng | `tuNgay`, `denNgay`, `nguon`, `theoThang` | `DoanhThuInput` | mặc định 30 ngày (`lastDays`) |
| Số liệu tổng | `tongDoanhThu`, `doanhThuBanLe`, `doanhThuDonHang`, `tongTienVat`, `tongSoChungTu` | `BaoCaoDoanhThuDto` | tổng = Σ điểm hiển thị |
| Biểu đồ | từng `nhan`, `tongDoanhThu` | `DiemDoanhThuDto` | **đủ mọi ngày** trong kỳ, kể cả 0 đồng; `daTongHop = false` ⇒ biểu đồ rỗng (xem *Trạng thái rỗng*) |
| Banner độ tươi | *Số liệu mới tới «ngayTongHopMoiNhat»* + (khi có) `asOfUtc` quy UTC+7 `dd/MM/yyyy HH:mm` | `NgayTongHopMoiNhat`, `AsOfUtc`, `IsStale` | hai thông tin **độc lập** ("đang xem bản nào" vs "bản đó cũ bao lâu"); cảnh báo *số cũ* khi server trả `isStale = true` (`D-686`; FE không tự so ngưỡng); `daTongHop=false` ⇒ *chưa tổng hợp*, **không** hiện `0 đồng` (BR-013) |
| Nhãn *tạm tính* | điểm chứa ngày kinh doanh hôm nay (UTC+7), kể cả điểm tháng | suy ra ở FE (`chuaNgay`, `apps/admin-web/lib/report.ts:116`) | **thuộc tính suy ra**, không thêm bảng/DTO/endpoint; điểm ngày đã qua **không** mang nhãn |
| Chú thích công thức | `dinhNghiaTien` | `DinhNghiaTien` | in nguyên câu của server, FE **không** viết lại |
| Xuất CSV | `buildCsv` + `csvFileName` | FE | tiện ích màn hình, **không** phải chứng từ (D15/Q11); file có audit thuộc `ACC-001`; `daTongHop = false` ⇒ nút khoá |
| Vùng lãi gộp | `grossProfitAmount`, `grossMarginPercent`, phí sàn dự kiến + cờ `SettlementPending`; hàng SKU: `lineGrossMarginAmount` + `orderLevelFeesNotAllocated` | `GrossMarginReportDto` (§6.1) | hiện `—`/nhãn *"phí sàn dự kiến — chờ settlement (REC-002)"* khi thiếu giá vốn/chưa đối soát, *"cần tổng hợp lại khoảng này"* khi `feesNotAggregated`, **không** `0`; cạnh lãi gộp kỳ, khi số đếm > 0 (`D-692`): *"n/m đơn chưa có số phí ship"* (`shippingFeeMissingCount`/`orderDocumentCount`), *"n đơn sàn chưa có số phí sàn"* (`channelFeeMissingCount`), kèm *"lãi gộp đang cao hơn thật nếu các đơn này có phí"* (TC-91); `readModelBeforeGrossMargin` (`D-571` (5)) ⇒ ô lãi gộp `—` + nhãn *"Kỳ đã chốt trước khi có lãi gộp — không có số lãi gộp. Mở lại kỳ để tổng hợp lại sẽ tính lại cả doanh thu kỳ."*, ngày thuộc kỳ `DaChot` **không** có nút/gợi ý "tổng hợp lại" và **không** nhãn PRC-001 (TC-79); hàng SKU hiện `lineGrossMarginAmount` với nhãn *"lãi gộp dòng — trước chiết khấu chứng từ, phí sàn, phí ship"*, cột lãi gộp `—` (`D-570` (4)), kèm dòng *"đang hiện «số hàng trang» / «tongSoSku» SKU"* vì tổng kỳ tính trên mọi SKU chứ không phải trang đang xem (`D-689`); khi đang lọc SKU, tổng kỳ phải kèm nhãn *"tổng của mọi SKU trong kỳ, không riêng SKU đang lọc"* (`D-714`), vì "đang hiện 1 / 1 SKU" dễ làm người đọc tưởng tổng là của SKU đó; `daTongHop = false` ⇒ *chưa tổng hợp*, **không** hiện `0`; vùng lãi gộp **chỉ** hiện khi user có `eCommerce.Reports.GrossMargin` (`D-568`) — FE ẩn là tiện ích, chặn thật ở server (TC-53) |

**Trạng thái rỗng** (`daTongHop = false`; `apps/admin-web/app/[business]/report/revenue/page.tsx:92-222`):

- Vùng doanh thu: khối *"Chưa tổng hợp cho kỳ này"* nói rõ đây không phải "0 đồng"; bốn ô tổng hiện `—`; biểu đồ rỗng; **không** dựng bảng doanh thu; nút xuất CSV khoá; **không** hiện lỗi. Lý do: server vẫn trả đủ điểm `0` cho khoảng chưa tổng hợp, dựng chúng ra là hiện `0 đồng` (BR-013).
- Hướng dẫn trong khối đó hiện cho **mọi** người xem, không xét quyền: job chạy định kỳ, hoặc người có quyền `eCommerce.Reports.Aggregate` gọi `POST /api/v1/reports/aggregate`. Màn **không** có nút chạy tổng hợp; quyền được chặn ở server.
- Vùng lãi gộp (khi có quyền xem): chỉ hiện *"Chưa tổng hợp — chưa có số lãi gộp"*, không số, không bảng, không nút CSV (`GrossMarginView.tsx:61-69`).
- Bảng *Đơn hàng trong kỳ* lấy từ `/orders/summary`, không theo cờ này.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration as-built | ✅ `20261104033300_Wp08_BaoCao_Reporting` — 8 bảng `Rpt*` + index/CHECK · `20261126181842_Wp26_VanHanh_BaoCao` — 3 bảng `Rep*` (thuộc `REP-001`) · phía nguồn giá vốn: `20261128052137_Added_Pricing_CostEngine` (`PrcCostEngineRuns` + 4 cột nullable `PrcCostPrices`, `D-320`) |
| Migration `WP-32` | ✅ `20261227025615_Wp32_BaoCao_LaiGop`, trừ bảng `RptGrossMarginSnapshot` ⬜: 2 cột trên `RptFactSalesLines` (**đã có dữ liệu**): `CostUnitAmount numeric(18,4) NULL` (`D-566`) + `CostMissing boolean NOT NULL DEFAULT true` (dòng cũ = chưa chụp giá vốn ⇒ `true`, thoả CHECK + BR-002, **không** backfill SQL; EF mặc định sinh `defaultValue: false` ⇒ `be` sửa thành `true`, rồi mới `AddCheckConstraint` `CostMissing = (CostUnitAmount IS NULL)` — §5.2.2, TC-78) + `RptGrossMarginSnapshot` (bảng kỳ thêm `CostAmount numeric(18,2)?`, 2 CHECK cặp cờ, UNIQUE `NULLS NOT DISTINCT` **viết tay** — §5.2.4; **bảng này hoãn khỏi `WP-32`**, `D-699`) + **5 cột additive nullable** trên `RptAggDailySales` (`ChannelFeeAmount numeric(18,2) NULL`, `ShippingFeeActualAmount numeric(18,2) NULL`, `SettlementPendingCount int NULL` — `D-570` (3); `ShippingFeeMissingCount int NULL`, `ChannelFeeMissingCount int NULL` — `D-692`; CHECK `CK_RptAggDailySales_Phi_CungCo` cho cả năm; §5.2.1; **expand-only**, **không** backfill bằng SQL: dòng cũ giữ `NULL` = "tổng hợp trước khi có cột phí" ⇒ lãi gộp `null`, hai nhánh (`D-571`): **kỳ mở/`DaMoLai`** — `FeesNotAggregated` tới khi `POST /aggregate` khoảng đó; **kỳ `DaChot`** — vĩnh viễn, cờ `ReadModelBeforeGrossMargin`, `POST /aggregate` vẫn `Reports:0011`). **Không** cột `GrossProfitAmount` ở bảng nào (`D-570` (1)). Cửa ghi giá vốn **đã có** (`WP-17`); đã ký ([biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md)). ✅ Q10 (`D-567`): cột `ShpShipments.ProviderDeliveredAtUtc timestamptz NULL` thuộc migration **ShippingHub** `20261226134601_Added_ShippingHub_ProviderDeliveredAt` (expand-only, không backfill thật — dòng cũ `NULL` ⇒ rơi về `ConfirmedAtUtc`). `Reports.GrossMargin` **0 migration** (cấp quyền qua `DbMigrator`). `RptExportRunLog` **không** thuộc `REP-002` (→ `ACC-001`) |
| Đăng ký `DbSet` | ✅ 8 `DbSet` `Rpt*` + 3 `Rep*` (`eCommerceDbContext.cs:313-334`) — **thiếu `DbSet` thì `IRepository<T>` KHÔNG đăng ký** |
| Thứ tự | `REP-001` (read-model) **trước**; `REP-002` (margin/export) **sau** |
| Ràng buộc `EXCLUDE` | ⬜ **Hoãn khỏi `WP-32`** cùng bảng `RptGrossMarginSnapshot` (`D-699`). `btree_gist` **đã chạy thật** trên PG17 (`D-171`); trước `migrations add` phải có **4 ca** (constraint tồn tại, chồng ⇒ `23P01`, liền kề ⇒ nhận, ca đối chứng `Status`) |
| Seed | **Không** seed dữ liệu nghiệp vụ. Seed permission do ABP xử lý; read-model lãi gộp **rỗng**. Động cơ giá vốn **mặc định tắt** (`Pricing:GiaVonDongCo = false`, `PricingChinhSach.cs:39-40`) và port chỉ trả dòng **đã duyệt** ⇒ tenant mới: mọi dòng `CostMissing = true` tới khi kế toán nhập/duyệt giá vốn — đúng thực tế, **không** seed giá vốn giả |
| Backfill | ✅ as-built: `POST /aggregate` theo từng tháng; **cấm** backfill bằng script SQL rời (bỏ công thức + watermark) |
| 🔶 Chuyển đổi fact `DonHang` của `WP-08` (code ✅ `WP-32`; lượt rebuild của runbook ⬜, chạy khi bật cờ) | *Tính lại theo mốc giao và lượt rebuild của runbook ở hàng này chỉ áp khi cờ `Reporting:DonHangTheoMocGiao` bật (`D-700`).* Fact `DonHang` cũ nằm theo `CreationTime` (cả đơn chưa giao). **Chọn: tính lại tự động trong lượt** — ô cũ ở kỳ mở rơi vào bao đóng S (§4.2 nhánh ii) được tính lại theo mốc giao, **không** bắt buộc rebuild trước khi bật job. Lý do: bao đóng S vẫn cần cho ca mở lại kỳ (TC-42 ⑪ ca B) dù có rebuild hay không; không có bước vận hành phải xếp đúng thứ tự với lúc bật job; lùi = tắt cờ + rebuild `DoanhThu` khoảng mở (`D-700` ④, TC-99 ⑤) (công cụ `WP-26` có sẵn), read-model dựng lại được từ nguồn. **Hệ quả:** lượt đầu sau khi cờ bật (môi trường không cấu hình cờ: lúc triển khai `WP-32`) có thể đổi doanh thu các ngày `DonHang` cũ ở kỳ mở (dòng đổi ngày theo `D-567`, đơn chưa giao + đối soát rời doanh thu theo BR-017); kỳ `DaChot` không đổi (nhánh i). Ô cũ không rơi vào S giữ fact theo `CreationTime` tới khi được tính lại ⇒ runbook: sau khi cờ bật chạy **một** lượt rebuild `DoanhThu` cho khoảng mở có fact `DonHang` `WP-08`, **trước** khi chốt kỳ kế tiếp (chưa chạy ⇒ đối chiếu báo lệch, chốt kỳ bị `Reports:0014` — đúng từ lát `2b2` (✅), khi chốt kỳ đếm cả lệch vừa thấy lúc chốt, `D-695`, TC-95; chốt được mà fact `WP-08` có cả hai ngày đích `DaChot` ⇒ lượt sau `0011`, `D-683`). Đã lỡ đối chiếu **trước** khi rebuild ⇒ dòng lệch mở đóng lại ở lần đối chiếu sau rebuild, kể cả lần đối chiếu nằm trong chốt kỳ; rebuild **không** tự đóng (`D-696`, TC-96). Soi lệch bằng `POST /reconciliation` phải gửi `projection` = `BanHang`: bỏ trống thì so cả tồn kho hôm nay, và dòng lệch tồn kho để qua ngày sẽ chặn chốt kỳ (nợ `D-578` (5)). Thời điểm bật nguồn mới ở production: hàng dưới (`D-700`) |
| Cờ bật nguồn `DonHang` mới (✅ có code ở `WP-32`, `ReportingOptions.cs:39`; bật ở production ⬜; `D-700`) | Cờ triển khai `Reporting:DonHangTheoMocGiao`, cho toàn hệ thống, không theo tenant. Không cấu hình ⇒ **bật**. Production ghi rõ giá trị **tắt** cho tới khi một đơn do checkout tạo đi hết: tạo vận đơn → đối soát → `Delivered` → vào ô doanh thu đúng ngày giao, không nhập tay trường nào của đơn. Cờ tắt ⇒ câu `DinhNghiaTien` in trên báo cáo nói đơn hàng tính theo ngày tạo, gồm cả đơn chưa giao, và **không chốt kỳ**. Bật cờ kèm một lượt rebuild `DoanhThu` cho khoảng mở, sau khi câu 2 đã có trả lời. Gỡ cờ khi production chạy ổn định. *("Câu 2" = `D-698`: chỉ bật sau khi kế toán chọn mốc ghi nhận cho đơn không có vận đơn, `D-700` ②.)* Còn mở: `D-703`.<br>*Làm rõ "không chốt kỳ" (`D-705`, **TẠM CHỐT (DEC)**):* cờ tắt ⇒ `ClosePeriodAsync` ném `eCommerce:Reports:0021` (`409`). Chỉ xét giá trị cờ, không xét tên môi trường. Kiểm sau nhánh trả lại kỳ đã chốt (`AlreadyClosed`), trước khi tạo kỳ và đối chiếu; kỳ đã mở lại thì không chốt lại được khi cờ tắt. `ReopenPeriodAsync`, rebuild và đối chiếu **không** bị chặn. Không có đường vượt, không miễn cho kỳ chỉ có bán lẻ. Production phải ghi rõ giá trị tắt: thiếu cấu hình thì cờ bật và cổng này không chặn.<br>*Làm rõ `DinhNghiaTien`:* một hàm ở server chọn câu theo cờ, dùng ở cả ba chỗ đang trả câu này: doanh thu, doanh thu với khoảng rỗng, dashboard (`ReportAppService.cs:85,116,262`). Nguyên văn (`D-706`, hai câu theo cờ thay bằng `D-708`, đều **TẠM CHỐT (DEC)**) = phần chung + một dấu cách + câu theo cờ; FE in nguyên câu:<br>• Phần chung: "Doanh thu = Σ thành tiền dòng (CHƯA gồm VAT) − chiết khấu chứng từ. CHƯA trừ hàng trả lại; hoá đơn đã huỷ và đơn đã huỷ KHÔNG được tính."<br>• Cờ bật hoặc không cấu hình: "Đơn hàng tính theo ngày giao, chỉ gồm đơn có vận đơn đã được đối soát xác nhận giao thành công; ngày giao thuộc kỳ đã chốt thì tính vào ngày xác nhận. Kỳ đã chốt giữ nguyên số và cách tính lúc chốt."<br>• Cờ tắt: "Đơn hàng tính theo ngày tạo đơn, gồm cả đơn chưa giao. Kỳ đã chốt giữ nguyên số và cách tính lúc chốt; đơn tạo trong kỳ đã chốt mà đã tính vào kỳ sau thì giữ ở kỳ sau."<br>Test: TC-99 |
| Cấu hình nhịp job (lát 2g, `D-686`) | Biến môi trường `Reporting__NhipJobPhut` (khoá `Reporting:NhipJobPhut`) **không** còn được đọc. Đặt nhịp bằng Setting toàn hệ thống `Reporting.NhipJobPhut` hoặc cấu hình `Settings:Reporting.NhipJobPhut`; không đặt được theo tenant. Đổi Setting trong DB có hiệu lực từ nhịp sau, không cần khởi động lại; đặt cấu hình đó qua biến môi trường thì phải khởi động lại Host (`ReportingSettingDefinitionProvider.cs:15-42,59-71`, `ReportingAggregationWorker.cs:155-171`) |
| Rollback | Read-model xoá **không** mất dữ liệu nghiệp vụ. ⬜ Nếu có nhật ký xuất (thuộc `ACC-001`): **trước** rollback phải lưu nhật ký xuất |

**Phạm vi theo giai đoạn:**

| Giai đoạn | Việc | Trạng thái |
|---|---|---|
| GĐ3 | `REP-001` — read-model + job + watermark | ✅ **đã có code** |
| GĐ3 | `REP-002` — doanh thu (ngày/tháng/nguồn) | ✅ **đã có code** |
| GĐ3 | `REP-001` vận hành — rebuild/chốt kỳ/đối chiếu (`WP-26`) | ✅ **đã có code** |
| GĐ3 | `REP-002` — lãi gộp + SKU (`WP-32`) | ✅ **đã có code** (chi tiết: cuối tệp, "Trạng thái triển khai"); ký v0.15 ở [biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md), phần đổi chữ ở v0.21–v0.23 còn chờ ký |
| GĐ3 | **Q10 / D-114 P4 / `D-567`:** nguồn fact `DonHang` chuyển sang **sự kiện giao đã xác nhận** (`Delivered` + `Source = Reconciliation`); `BusinessDate` = ngày của **mốc giao đã kẹp** (thiếu ⇒ `ConfirmedAtUtc`; kỳ `DaChot` ⇒ ngày xác nhận); cửa sổ job **nhặt theo `ConfirmedAtUtc`**, tính lại mọi ô ngày bị chạm (bao đóng S, một UoW — §4.2) — **không** theo `CreationTime`, trừ khi cờ `Reporting:DonHangTheoMocGiao` tắt (`D-700`) | ✅ **đã có code** (lát 2a, 2d1, 2d2: `0a2663c7`, `9324e55e`, `a95052f1`, `a68a277e`); bật ở production ⬜ (`D-700`, `D-703`) |
| GĐ1–3 | `PRC-001` (giá vốn — **đã có** cửa ghi + duyệt + động cơ + `ICostPriceLookup`, `WP-17`), `SAL-002` (**đã có code**, thiếu **snapshot thuế suất trên `OrderLine`**), `REC-002` (settlement) | ✅ PRC-001 phần giá vốn (động cơ mặc định tắt); SAL-002 đã có code (`CheckoutAppService.cs:39,59`), phần snapshot thuế suất ⬜; REC-002 ⚠️ **chưa có code** |

---

## 12. Xử lý lỗi & trường hợp biên

| Tình huống | Hành vi hệ thống | Phản hồi |
|---|---|---|
| Read-model rỗng lần đầu | `TaoDiem` dựng đủ ngày `0`; `DaTongHop = false`, `NgayTongHopMoiNhat = null` | `200` — **không phải lỗi** |
| Khoảng rỗng (mốc đã ở cuối) | trả `DaTongHop = false` | `200` (`KhoangTongHop.cs:66-72`) |
| Ngày tương lai | kẹp về hôm nay | `200` |
| `từ > đến` | ném `Reports:0002` | `400` |
| Khoảng > 366 ngày | ném `Reports:0003` — **không** tự cắt | `400` |
| Chiết khấu > tổng tiền dòng | ném `Reports:0004` — **không** về 0 | `409` |
| Dòng mồ côi / dòng trùng | ném `0005`/`0008`; **cả lượt** (job, `POST /aggregate`) hoặc **cả cửa sổ ngày** (rebuild) **không** commit | `409`/`500` |
| Ngày thuộc kỳ **đã chốt** (`WP-26`) | job/backfill ném `Reports:0011` **trước** `DELETE` ⇒ số đã chốt không đổi | `409`/bỏ lượt (`TongHopBaoCaoService.cs:159-161`) |
| ✅ Ngày `DaChot` chỉ vào lượt tự động **nhờ đọc lại** (`D-686`) | bỏ ô `(BusinessDate, Nguon)` đó khỏi lượt, một log `Information`; các ô khác vẫn chạy. Với `DonHang`, vận đơn có `ConfirmedAtUtc` trong ngày đó **vẫn** qua hàm xếp ngày (`D-683`) | lượt thành công (TC-89), trừ đơn rơi vào hàng dưới |
| ✅ Đơn `DonHang` mà ngày giao **và** ngày xác nhận đều `DaChot`, và dòng **không** có fact ở ngày `DaChot` — chưa có fact, hoặc fact cũ đang ở ô mở (`D-683`). Có fact ở ngày `DaChot` ⇒ giữ nguyên, không ném (§4.2 nhánh i, TC-83 (d)) | (cờ bật; cờ tắt: xem hàng `D-707`) ném `Reports:0011`, cả lượt không commit, fact cũ giữ nguyên; lặp lại mỗi lượt đụng tới đơn đó cho tới khi mở lại một trong hai kỳ | `409`/lượt `Failed` (TC-83) |
| ✅ Cờ `Reporting:DonHangTheoMocGiao` **tắt**, ngày tạo đơn thuộc kỳ `DaChot`, fact đang ở ngày **mở** (`D-707`, **TẠM CHỐT (DEC)**) | giữ đơn ở ngày fact, ô đó tính lại bình thường, `BanLe` không bị ảnh hưởng; **không** ném `0011`; một `Warning` gồm số đơn và các ngày (§13). Đơn tạo trong kỳ đã chốt mà **chưa có** fact thì không vào ngày nào, tới khi mở lại kỳ đó rồi rebuild, hoặc bật lại cờ. Gọi đích danh một ngày `DaChot` vẫn ném `0011` | lượt thành công (TC-99 ⑫ ⑬ ⑭) |
| ✅ Chốt kỳ trong lúc có lượt ghi chưa commit, hoặc ngược lại (`D-572` (3)) | chờ khoá giao dịch (§8.2); hết hạn ⇒ `eCommerce:Lock:0001`, thử lại | `409` (TC-80) |
| ✅ Đơn `DonHang` có **mốc giao** thuộc kỳ `DaChot`, ngày xác nhận thuộc kỳ mở (`D-567`) | ghi fact vào ngày UTC+7 của `ConfirmedAtUtc` (điều chỉnh kỳ sau), `OccurredAtUtc` giữ mốc giao; **không** ném | `200`/lượt thành công (TC-42 ⑤) |
| ✅ Mốc hãng < `Shipment.CreatedAtUtc` (`D-567`) | dùng `ConfirmedAtUtc` + log `Warning` — **không** im lặng ghi ngày vô lý | `200` (TC-42 ④) |
| ✅ Backfill/rebuild ngày D sau khi kỳ trước đã chốt, dòng `DonHang` **đã có** fact ở ngày thuộc kỳ `DaChot` | **giữ nguyên** dòng ở ngày đã chốt, không ghi lại vào D, không `DELETE` ô đã chốt; log `Information` gom theo ô | `200`, **không** `23505` (TC-42 ⑨) |
| ✅ Dòng `DonHang` **đã có** fact ở ô **mở** D′ ≠ D (ca A: fact `WP-08` theo `CreationTime`; ca B: fact ở ngày xác nhận, rồi kỳ của ngày giao mở lại + rebuild) | D′ vào bao đóng S, tính lại cả D′ trong cùng UoW với D: cổng `0011` mọi ô → xoá mọi ô → chèn, ngày tăng dần (§4.2); lỗi ⇒ rollback cả S | `200`, **không** `23505`, không đếm đôi (TC-42 ⑪) |
| ✅ Lượt đầu sau khi cờ `Reporting:DonHangTheoMocGiao` bật, trên dữ liệu `WP-08` (môi trường không cấu hình cờ: lúc triển khai `WP-32`; `D-700`) | ô `DonHang` cũ ở kỳ mở rơi vào S được tính lại theo mốc giao ⇒ doanh thu các ngày đó **có thể đổi** (đơn chưa giao rời doanh thu); kỳ `DaChot` không đổi; ô còn lại chờ lượt rebuild của runbook (§11) | `200` |
| ✅ Ô tổng hợp **trước** `WP-32` thuộc kỳ `DaChot` (ô phí `NULL`, fact `CostMissing = true` do `DEFAULT true` — `D-571`) | **đọc:** `GrossProfitAmount`/`CostAmount`/`GrossMarginPercent` = `null` + `ReadModelBeforeGrossMargin = true` (không bật `CostMissing`/`FeesNotAggregated`), `RevenueNet` như as-built; **ghi:** `POST /aggregate`/rebuild ngày đó vẫn ném `Reports:0011` trước `DELETE`, **không** đường sửa trong `WP-32`. Hệ quả (không phải quy trình): người có `Reports.PeriodReopen` mở lại kỳ (lý do ≥ 20 ký tự, `D-274`, `RepPeriodClose.cs:119-140`) rồi tổng hợp ⇒ doanh thu tính lại từ nguồn **hiện tại** (huỷ muộn BR-018, mốc giao `D-567`) ⇒ có thể khác số đã chốt và `SnapshotHash` lúc đóng kỳ — quyết định kế toán thuộc `REP-001`, ngoài `WP-32` | đọc `200` + cờ · ghi `409` `Reports:0011` (TC-79) |
| ✅ Giá vốn đã duyệt nhưng `CurrencyCode` khác VND (hoặc `null`) | coi như **không tra được**: `CostUnitAmount = NULL`, `CostMissing = true`; **không** quy đổi, **không** ném; log `Warning`; đếm vào `CostMissing` ở `GetDataQualityAsync` (chỉ fact thuộc ô phí khác `NULL`, `D-571` (3)) | `200` + cờ `CostMissing` (TC-63) |
| Chứng từ nguồn **không có dòng** | job **bỏ qua + log `Warning`**, không làm chết cả ngày (`TongHopBaoCaoService.cs:361,391`); `Reports:0009` chỉ là **hàng rào của hàm thuần** `TongHopDoanhThu` khi gọi trực tiếp | `200` (lượt sau) |
| Không giành khoá `report:tong-hop` (job) | bỏ lượt + log + metric | — |
| Không giành khoá khi gọi tay | `409 eCommerce:Lock:0001` | `409` |
| Redis chết | job vẫn chạy; DB chặn trùng; log `Error` | `200` |
| Ghi fact vi phạm UNIQUE | `23505` — lượt đó rollback; **không** sinh dòng thứ hai. Hàng rào cuối, **không** phải đường thường: dòng đổi ô đã đi qua bao đóng S (§4.2) | `500` / bỏ lượt |
| Thiếu giá vốn khi xem | ✅ cột lãi gộp `null` + cờ; doanh thu **không** đổi; dòng `PrcCostPrices` **chưa duyệt** cũng tính là thiếu (port chỉ trả dòng đã duyệt). Người gọi truyền `BatBuocCoGiaVon = true` ⇒ từ chối (`D-689`) | `200` + cờ `CostMissing` · `409` `Reports:0018` khi `true` (TC-86) |
| Thiếu giá vốn khi xuất | ⬜ từ chối, không tạo file | `409` `Reports:0018` (dự kiến) |
| Thiếu snapshot thuế khi tách thuế suất | ⬜ từ chối | `409` `Reports:0020` (dự kiến) |
| Thiếu `DbSet` | 🚨 lỗi lúc chạy: `IRepository<T>` không đăng ký | `500` — phát hiện bằng **TC-24** |

**Chiến lược transaction (as-built):** job nền mở **một** UoW cho cả lượt (`ReportingAggregationWorker.cs:65-78`), `POST /aggregate` dùng UoW của request (`ReportAppService.cs:259`); rebuild mở UoW cho **từng** cửa sổ ngày (`ReportRebuildWorker.cs:132-143`), cửa sổ trước commit rồi mới sang cửa sổ sau. Dòng fact + dòng gộp + watermark/`GhiCuaSo` **cùng UoW**. ✅ `DonHang`: mọi ô của bao đóng S nằm trong UoW đó (§4.2).
Đường đọc **không** mở transaction ghi. ⬜ Xuất file: 1 UoW cho trạng thái, **đóng trước khi** ghi file (file hệ thống không rollback cùng DB).

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng | Trạng thái |
|---|---|---|---|---|
| **NFR-REP-002-001** | Độ trễ API doanh thu | p95 < **800 ms** cho **366 ngày × 2 nguồn** | integration test | 🔶 as-built đọc bảng gộp (rất nhỏ) — chưa đo |
| **NFR-REP-002-002** | Độ trễ xuất | 12 tháng × 20 kênh < **60 s**; 1 tháng × 50.000 SKU < **30 s** | integration test | ⬜ |
| **NFR-REP-002-003** | Hiệu năng job | **100.000** dòng fact < **60 s** (p95, máy dev) | integration test | ⬜ **chưa đo** |
| **NFR-REP-002-004** | Khớp dữ liệu gốc | lệch **0 đồng** trên mẫu **1.000** dòng; tổng báo cáo = Σ chứng từ | TC-03, so `Delta` | ✅ có test đẳng thức |
| **NFR-REP-002-005** | Idempotent | xử lý lại **1.000** lần ⇒ số liệu không đổi | TC-06/TC-09 | ✅ có test chạy lại |
| **NFR-REP-002-006** | Cách ly tenant | tenant A **0** dòng của B | integration 2 tenant | ✅ có test (TC-12, TC-93) |
| **NFR-REP-002-007** | Quan sát được | 100 % lượt tổng hợp có log + `CorrelationId`; lệch ≥ `Warning` | `XC-005` TC-04 | 🔶 |
| **NFR-REP-002-008** | Không chặn bán hàng | **0** truy vấn `OrdOrders` từ **đường đọc doanh thu** (allow-list trên đường đọc: đúng một `GetTongQuanDonHangAsync` ngoài phạm vi; job `TongHopBaoCaoService` **không** tính vì phải đọc nguồn) | TC-02 | 🔶 ngoại lệ allow-list ngoài đường đọc doanh thu (D-175) |
| **NFR-REP-002-009** | Kích thước read-model | ≤ **3×** số dòng nguồn cho cùng kỳ | `COUNT(*)` fact vs nguồn | ⬜ |
| **NFR-REP-002-010** | **0** `double`/`float` | **0** lần xuất hiện trong assembly Reporting | test reflection | 🔶 mới quét assembly Domain (TC-34) |

**Metric đề xuất (⬜ chưa có):**

| Metric | Loại | Nhãn | Ý nghĩa |
|---|---|---|---|
| `reporting_export_failed_total` | Counter | `reason` | xuất thất bại/bị từ chối |
| `reporting_gross_margin_missing_total` | Counter | `reason` | yêu cầu lãi gộp bị từ chối vì thiếu giá vốn |
| `reporting_revenue_refresh_seconds` | Histogram | — | độ trễ job tổng hợp |

> 📌 **Registry metric KHÔNG còn đếm cứng:** test cũ `Assert.Equal(12, …)` đã bị bỏ có chủ ý (`test/eCommerce.Tests/Observability/MetricsTests.cs:61-74`).
> Thêm metric = (1) hằng số + `All` trong `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:81`; (2) instrument trong constructor; (3) dòng trong bảng `XC-005` §5.1.
> **Cấm** nhãn cardinality cao (`sku`, `orderId`, `tenantId`); dùng `module`, `reason`, `kind`, `status`, `result`.

**Log (theo `XC-005`):**

| Sự kiện | Mức | Trường bắt buộc |
|---|---|---|
| Mở báo cáo (1 dòng/request) | `Information` | `TuNgay`, `DenNgay`, `Nguon`, `TheoThang`, `SoDiem`, `DaTongHop`, `DurationMs`, `CorrelationId` |
| Lượt tổng hợp | `Information` | `TuNgay`, `DenNgay`, `SoDongSuKien`, `SoDongTongHop`, `MocBanLe`, `MocDonHang`, `DurationMs`. Log của job ghi `TenantId`, `SoNgay` thay cho hai trường ngày (`ReportingAggregationWorker.cs:118-123`) |
| Chứng từ nguồn không có dòng | `Warning` | `Ngay`, `SoChungTu` (hoá đơn bán lẻ) hoặc `SoDon` (đơn hàng) |
| ✅ Giá vốn khác loại tiền doanh thu (§5.2.2) — **gom** theo lượt-ngày, không log từng dòng | `Warning` | `Ngay`, `SoDong`, `CurrencyCode`, `Sku` (tối đa 10), `CorrelationId` |
| ✅ Dòng `DonHang` giữ nguyên ở ô kỳ đã chốt (BR-017) — **gom** theo ô, một dòng mỗi lượt | `Information` | `SoDon`, `OGiuNguyen` (các ngày đã chốt), `CorrelationId` |
| ✅ Đơn đã vào doanh thu mà trạng thái giao hàng trên đơn chưa là `Delivered` (BR-017, `D-697`) — **một** dòng mỗi lượt khi cờ `Reporting:DonHangTheoMocGiao` bật, kể cả `SoDon = 0`; rebuild: mỗi ngày một dòng (`REP-002-arch` §5.2); cờ tắt ⇒ không log | `Warning` | `TuNgay`, `DenNgay`, `SoDon`, `CorrelationId` |
| ✅ Đơn chưa huỷ, đã `Delivered`, không có vận đơn được xác nhận (BR-017, `D-698`) — **một** dòng mỗi lượt khi cờ bật, kể cả `SoDon = 0`; rebuild: mỗi ngày một dòng (`REP-002-arch` §5.2); cờ tắt ⇒ không log | `Warning` | `TuNgay`, `DenNgay`, `SoDon`, `CorrelationId` |
| ✅ Cờ tắt, đơn tạo trong kỳ `DaChot` được giữ ở ngày mở đang chứa fact (§12, `D-707`) — **một** dòng mỗi lượt ghi, **chỉ khi** `SoDon > 0`; đối chiếu không log | `Warning` | `SoDon`, `NgayGiuOMo` (các ngày), `CorrelationId` |
| ✅ Ngày `DaChot` bị bỏ khỏi khoảng đọc lại (`D-686`, `D-711`) — **gom** theo lượt | `Information` | `NgayBoO` (các ngày), `CorrelationId` |
| Phát hiện dữ liệu bất thường | `Error` | `Ngay`, `Nguon`, `ErrorCode`, `CorrelationId` |
| 🔒 Cấm | — | payload thô, PII/token; log `Information` cho **từng dòng** dữ liệu |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Expected | Phủ | Trạng thái |
|---|---|---|---|---|---|
| **TC-01** | Công thức doanh thu chứng từ = Σ dòng − chiết khấu | Unit | `DoanhThu_chung_tu_bang_tien_dong_TRU_chiet_khau_chung_tu` xanh | **BR-009**, **BR-003**, D14 | ✅ có |
| **TC-02** | Đường đọc **doanh thu/lãi gộp** không query bảng nguồn | Unit (quét mã nguồn) | quét `modules/Reporting/**` allow-list **hai** mục: job (`TongHopBaoCaoService.cs` + `BoNapDon.cs`) và `GetTongQuanDonHangAsync` (ca `TC02_TC76_ca_module_chi_job_va_tong_quan_don_hang_duoc_dung_bang_don`); mọi `IRepository<Order>`/`<OrderLine>`/`OrdOrders`/`OrdOrderLines` khác ⇒ **đỏ** | **BR-001**, NFR-008 | ✅ có |
| **TC-03** | Tổng báo cáo = Σ chứng từ bán lẻ + đơn | Unit | `DoD_doanh_thu_bao_cao_BANG_tong_chung_tu_ban_le_va_don_hang` | **BR-003**, NFR-004 | ✅ có |
| **TC-04** | Gộp tháng = Σ ngày | Unit | `TaoDiem` tháng = cộng điểm ngày | **BR-004** | ✅ có |
| **TC-05** | Dữ liệu bất thường phải ném | Unit | `0004`/`0005`/`0008`/`0009` | **BR-008** | ✅ có |
| **TC-06** | Chạy lại không nhân đôi | Unit | `DoD_chay_lai_HAI_lan_KHONG_nhan_doi_du_lieu` | **BR-006**, NFR-005 | ✅ có |
| **TC-07** | Phản hồi đủ trường độ tươi + nhãn tạm tính | Unit | `daTongHop` + `ngayTongHopMoiNhat` + `dinhNghiaTien`; `asOfUtc` + `isStale` (nullable) + nhãn *tạm tính* chỉ cho điểm ngày hôm nay + cảnh báo *số cũ* khi `isStale = true`; `daTongHop=false` **không** hiện `0` | **BR-013** | ✅ có |
| **TC-08** | Nhật ký xuất có audit — **thuộc `ACC-001`**, không kiểm trong `REP-002` | Integration (`ACC-001`) | 1 dòng `Completed` + `ContentHash` 64 hex (khi `ACC-001` có) | **BR-015** | ⬜ |
| **TC-09** | Watermark **chỉ tiến** | Unit | `Moc_CHI_TIEN__backfill_khoang_cu_KHONG_ha_moc` | **BR-006** | ✅ có |
| **TC-10** | Job bận ⇒ bỏ lượt + log + metric | Unit | không ném; có `lock_skipped_total` | **BR-007** | ✅ có |
| **TC-11** | Gọi tay khi bận ⇒ 409 | Unit | `eCommerce:Lock:0001` | **BR-007** | ✅ có |
| **TC-12** | Cách ly tenant | Integration | 0 dòng của tenant B | **BR-010**, NFR-006 | ✅ có |
| **TC-13** | Không SQL nối chuỗi; chiều là enum | Unit (quét mã nguồn) | 0 `SELECT` ghép chuỗi; `NguonBaoCao` là enum | **BR-012** | ✅ có |
| **TC-14** | Khoảng sai / quá dài | Unit | `0002`/`0003` (`Khoang_tu_LON_HON_den_thi_NEM_Reports_0002`, `Khoang_qua_366_ngay…`) | E1/E2 | ✅ có |
| **TC-15** | Khoảng rỗng ⇒ `daTongHop=false` | Unit | `Khoang_da_o_cuoi_thi_RONG_va_KHONG_phai_loi` | **BR-013** | ✅ có |
| **TC-16** | Thiếu giá vốn ⇒ `NULL` + `CostMissing`, **không** `0` | Unit + Integration | fact `CostUnitAmount IS NULL`, `CostMissing = true`; DTO lãi gộp `GrossProfitAmount = null` (tính lúc đọc, `D-570`; khuôn kỳ ở TC-73); snapshot kỳ `CostAmount IS NULL`, `CostMissing = true` | **BR-002** | 🔶 phần fact và DTO có (`WP-32`); phần snapshot kỳ **hoãn** (`D-699`, `D-704`) |
| **TC-17** | Thiếu giá vốn ⇒ file **không** xuất cột lãi gộp (D6; xuất có audit thuộc `ACC-001`) | Integration (FE/`ACC-001`) | cột `grossProfit` vắng; không ghi `0` | E7, D6 | 🔶 phần CSV ở FE có; phần xuất phía server ⬜ (`ACC-001`) |
| **TC-18** | `BatBuocCoGiaVon=false` ⇒ không cột lãi gộp (thuộc `ACC-001` khi có xuất server) | Integration (`ACC-001`) | file không có `grossProfit` | D6 | ⬜ |
| **TC-19** | Đọc trong khi job ghi ⇒ thấy bản đã commit | Integration | không deadlock, không dòng dở | §8.2 | ⬜ |
| **TC-20** | Xuất trùng ⇒ 1 lần — **thuộc `ACC-001`**, không kiểm trong `REP-002` | Integration (`ACC-001`) | `AlreadyRequested = true` | **BR-006** | ⬜ |
| **TC-21** | Hàm thuần tất định | Unit | cùng input ⇒ cùng output 1.000 lần | **BR-009** | 🔶 |
| **TC-22** | Cờ thiếu giá vốn lan lên tầng gộp | Unit | dòng fact `CostMissing` (ô phí khác `NULL`) ⇒ snapshot kỳ `CostMissing = true` **và** DTO kỳ/điểm `CostMissing = true` (`RptAggDailySales` **không** có cột `CostMissing`) | **BR-003** | 🔶 phần DTO kỳ/điểm có (`WP-32`); phần snapshot kỳ **hoãn** (`D-699`) |
| **TC-23** | Đổi `TaxRateSchedule` không đổi báo cáo cũ | Integration | VAT không đổi | **BR-014** | ⬜ |
| **TC-24** | 8 entity có `DbSet` ⇒ resolve được `IRepository<T>` | Unit (DI) | 0 exception | §11 | ✅ có |
| **TC-25** | Giá vốn **chụp** tại thời điểm bán, bất biến | Unit | ngày 10/10 dùng **giá vốn đã chụp**; sửa/điều chỉnh bảng giá vốn **sau** ngày bán ⇒ lãi gộp kỳ cũ **không** đổi | §5.2.4, **BR-002** | ✅ có |
| **TC-26** | 2 instance ⇒ 0 dòng trùng | Integration | `COUNT(*) = COUNT(DISTINCT khoá)` | **BR-006** | ⬜ |
| **TC-27** | Redis chết ⇒ UNIQUE vẫn chặn | Integration | `23505`, 0 dòng thêm | **BR-006** | ⬜ |
| **TC-28** | NFR độ trễ đọc | Benchmark | p95 < 800 ms | **NFR-001** | ⬜ |
| **TC-29** | NFR độ trễ xuất | Integration | < 60 s | **NFR-002** | ⬜ |
| **TC-30** | Chứng từ huỷ không vào doanh thu | Unit/Integration | `RetailBill.Status=Completed`, `Order !IsCancelled` | **BR-018** | ✅ có |
| **TC-31** | Thiếu ngữ cảnh tenant ⇒ từ chối | Unit | không trả dữ liệu | **BR-016** | ⬜ |
| **TC-32** | Một chiều: module nguồn không tham chiếu Reporting | Unit (reflection) | 0 kiểu `eCommerce.Reporting.*` | **BR-011** | ✅ có |
| **TC-33** | `[Authorize]` cấp CLASS | Unit + Integration | `AppService_PHAI_co_Authorize_cap_CLASS_voi_quyen_DOC`, `Controller_bao_cao_PHAI_co_du_5_route…` (khẳng định đúng **17** route từ `WP-32`, trước đó **15**; §6.2) | §9, **BR-016** | ✅ có |
| **TC-34** | Không `double`/`float` | Unit (reflection) | 0 xuất hiện | **BR-005**, NFR-010 | 🔶 mới quét assembly Domain |
| **TC-35** | Nhịp job đọc từ Setting (5 phút) | Unit | `Reporting.NhipJobPhut` trống **hoặc sai** ⇒ 300 s (**đỏ** nếu 900 s như as-built); đổi giữa 2 lượt có hiệu lực, không cần khởi động lại; `Reporting.LookbackNgay` và `Reporting.StaleSeconds` trống/sai ⇒ 3 và 900 | `D-172`, `D-686`, §1 Trigger (c) | ✅ có |
| **TC-36** | Giá vốn **snapshot** tại thời điểm bán | Unit | sửa/điều chỉnh bảng giá vốn **sau** ngày bán ⇒ lãi gộp kỳ cũ **KHÔNG** đổi | **BR-002**, **BR-009** | ✅ có |
| **TC-37** | `CostingMethod` ghi đúng phương pháp của `Pricing` | Unit | Reporting **không** có setting phương pháp riêng (quét: 0 khoá `Reporting:PhuongPhap*`); dòng `RptGrossMarginSnapshot` ghi `Wavg = 0`; `Wavg = 0`/`Fifo = 1` ở **cuối dải**; **không** có nhánh FIFO. Setting `Pricing:PhuongPhapGiaVon` sai ⇒ động cơ ném `Pricing:0014` — test thuộc `PRC-001` | **BR-002** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-38** | Lãi gộp **độc lập VAT** | Unit | hai chứng từ cùng tiền trước VAT, `VatPercent` 0 vs 10 ⇒ **cùng** lãi gộp | **BR-014** | ✅ có |
| **TC-39** | Lãi gộp **không** trừ VAT lần nữa | Unit (quét mã nguồn) | `GrossProfitAmount = DT − giá vốn − phí` khi `VatAmount <> 0`; hàm thuần lãi gộp **không** chứa `TaxAmount`/`VatAmount` | **BR-009**, **BR-014** | ✅ có |
| **TC-40** | Phí sàn **dự kiến** chưa settlement | Unit | đơn sàn `ChannelFeeAmount = 20.000` không settlement ⇒ `LG2 = LG1 − 20.000`, `SettlementPending = true`; serializer/UI trả cờ + nhãn *"phí sàn dự kiến — chờ settlement (REC-002)"*, **không** trả `0` | **BR-002** | ✅ có |
| **TC-41** | Phí sàn có settlement | Unit (khi có `REC-002`) | dùng **số thực** + `SettlementPending = false`; chênh lệch dự kiến-vs-thực điều chỉnh **kỳ sau** — **không** dựng được ở v1 (`SettlementPendingCount` v1 = số đơn có phí dự kiến, §5.2.1) | **BR-002** | ⬜ chờ `REC-002` — ngoài `WP-32` |
| **TC-42** | Ghi nhận doanh thu chỉ khi giao **đã đối soát**, ngày = **mốc giao**, vị trí **tất định**, ô tính lại **đủ dòng**, dòng đổi ô không trùng (`D-567` ⑥ + ca ⑨ ⑩ ⑪, 11 ca) | Unit/Integration + Unit domain `ShippingHub` | ① mốc hãng `2026-11-30T16:30Z` (23:30 +07), đối soát `2026-12-01T02:00Z` ⇒ `BusinessDate = 2026-11-30` (đỏ nếu dùng `ConfirmedAtUtc`); ② mốc hãng `null` ⇒ ngày +07 của `ConfirmedAtUtc`; ③ mốc hãng **sau** `ReceivedAtUtc` ⇒ kẹp về `ConfirmedAtUtc` (đỏ nếu dùng mốc thô); ④ mốc < `CreatedAtUtc` ⇒ `ConfirmedAtUtc` + 1 log `Warning`; ⑤ 30/11 thuộc kỳ `DaChot` ⇒ fact ở 01/12, `OccurredAtUtc` = mốc giao, **không** `Reports:0011`; cả 01/12 `DaChot` ⇒ `Reports:0011`; ⑥ chỉ webhook `Delivered` (`PendingConfirmation`) ⇒ 0 fact; ⑦ job chạy lại hai lần ⇒ tổng ô 30/11 không đổi (`D-47`); ⑧ đối soát `Delivered` đặt `ProviderDeliveredAtUtc = mocSuKien` và `≤ ConfirmedAtUtc`, `Returned`/webhook không đặt; `ShipmentDeliveredEto.DeliveredAtUtc` vẫn `= ConfirmedAtUtc` (đỏ nếu đổi nghĩa ETO); ⑨ mốc giao 30/11, đối soát 01/12: tổng hợp khi tháng 11 **mở** ⇒ fact ở 30/11 → chốt tháng 11 → backfill/rebuild 01/12 ⇒ **không** `23505`, dòng vẫn **một** bản ở 30/11, tổng ô 30/11 + 01/12 **không đổi**, 1 log `Information` (đỏ nếu ghi lại sang 01/12 hoặc xoá dòng ở ô đã chốt); ⑩ S1 (mốc giao + xác nhận 30/11) và S2 (mốc giao 30/11, xác nhận 01/12), tháng 11 mở: lượt 30/11 ghi S1, lượt 01/12 nhặt S2 ⇒ ô 30/11 = S1 + S2 (doanh thu **và** hai cột phí), mọi fact của ô 30/11 ghi ở lượt 01/12 (**đỏ** nếu ô chỉ còn S2); ⑪ Integration (PostgreSQL thật, UNIQUE `IX_RptFactSalesLines_TenantId_Nguon_DongNguon`) — **ca A**: DB có sẵn fact `DonHang` dựng như `WP-08` (theo `CreationTime`) của đơn O và đơn P (chưa giao) ở ô 28/11, kỳ mở; O giao + đối soát 05/12 ⇒ lượt job **thành công**, O có đúng **một** fact ở 05/12, ô 28/11 tính lại (O và P rời); **ca B**: dòng L mốc giao 30/11, tháng 11 `DaChot` lúc tổng hợp ⇒ fact ở 01/12; mở lại tháng 11 (`DaMoLai`) → rebuild 30/11 ⇒ L đúng **một** fact ở 30/11, ô 01/12 tính lại không còn L, `Revenue`(30/11) + `Revenue`(01/12) không đổi; cả hai ca: Σ `Revenue` mọi ô = Σ doanh thu tính từ fact theo ô; tiêm lỗi ở bước chèn ô cuối của S ⇒ rollback cả S (mọi ô giữ số trước lượt). **Đỏ** nếu `23505`, doanh thu đếm đôi (dòng góp vào hai ô gộp) hoặc thiếu (dòng không ở ô nào) | **BR-017** | ✅ có |
| **TC-43** | `asOfUtc` + `isStale` + nhãn *tạm tính* suy ra | Unit + Integration | chưa có lượt nào, hoặc một trong hai nguồn `BanLe`/`DonHang` chưa có ⇒ cả hai `null`; tuổi 899 s và đúng 900 s ⇒ `isStale = false`, 901 s ⇒ `true`; đổi `Reporting.StaleSeconds` ⇒ ngưỡng đổi theo; FE hiện cảnh báo theo `isStale`, mã FE không chứa ngưỡng 900; điểm ngày hôm nay mang nhãn *tạm tính*, ngày đã qua **không** | **BR-013**, NFR-007 | ✅ có |
| **TC-44** | Huỷ chứng từ **sau khi ngày đã tổng hợp** | Unit/Integration | ① D **cũ hơn** khoảng đọc lại: huỷ đơn/hoá đơn của D ⇒ lượt job kế tiếp **không** sửa D; `POST /aggregate?tuNgay=denNgay=D` ⇒ D giảm đúng phần chứng từ huỷ; ② hoá đơn của D **trong** khoảng đọc lại (mặc định 3 ngày) ⇒ lượt kế tiếp tự giảm D, không cần gọi tay (`D-686`); ③ đơn giao 01/12, đối soát 05/12, có fact ở 01/12, huỷ 06/12 ⇒ lượt 06/12 tính lại ô `DonHang` 01/12 và đơn đó rời ô (**đỏ** nếu bước nhặt vận đơn lọc đơn huỷ nên ô 01/12 không được chạm); cả ba: **0** dòng của chứng từ huỷ còn trong `Rpt*` | **BR-018** | ✅ có |
| **TC-45** | Chỉ giá vốn **đã duyệt** được chụp | Unit (fake `ICostPriceLookup`) + Integration | SKU có dòng `PrcCostPrices` **chưa duyệt** (`ApprovedBy = null`) ⇒ port trả `AmountValue = null` ⇒ fact `CostUnitAmount = NULL`, `CostMissing = true`; SKU có giá vốn `0` **đã duyệt** ⇒ `CostUnitAmount = 0`, `CostMissing = false`; lô N đầu vào ⇒ đúng N kết quả (không mất SKU); job **không** tham chiếu `IRepository<CostPrice>` | **BR-002** | ✅ có |
| **TC-46** | Kiểu cột đơn giá vốn chụp (`D-566` ⑥ i) | Unit (mô hình EF) | `CostUnitAmount` của `RptFactSalesLines` **và** `RptGrossMarginSnapshot` có precision **18** / scale **4**; đỏ nếu ai đặt `(18, 2)` | **BR-005** | 🔶 phần `RptFactSalesLines` có (`WP-32`); phần `RptGrossMarginSnapshot` **hoãn** (`D-699`) |
| **TC-47** | Chụp **chép nguyên**, không làm tròn (`D-566` ⑥ ii) | Unit (fake `ICostPriceLookup`) | port trả `AmountValue = 12345.6789` ⇒ fact lưu đúng `12345.6789`; đỏ nếu làm tròn lúc chụp | **BR-005**, **BR-002** | ✅ có |
| **TC-48** | Làm tròn **một lần** ở tiền giá vốn dòng (`D-566` ⑥ iii) | Unit (hàm thuần) | VND, `Quantity = 1000`, `CostUnitAmount = 1000.125` ⇒ tiền giá vốn dòng = `1000125`, **không** `1000130` (= `1000.13 × 1000`, đỏ nếu làm tròn đơn giá trước khi nhân) | **BR-005**, **BR-009** | ✅ có |
| **TC-49** | Giá vốn kỳ = Σ dòng **đã làm tròn** (`D-566` ⑥ iii) | Unit (hàm thuần) | VND, ba dòng `Quantity = 1`, `CostUnitAmount = 0.4` ⇒ `CostAmount` kỳ = `0`, **không** `Round(1.2) = 1` (đỏ nếu làm tròn tổng thay cho từng dòng) | **BR-005**, **BR-009** | ✅ có |
| **TC-50** | Tầng đọc **không** làm tròn lại (`D-566` ⑥ iv, D9) | Unit/Integration | API lãi gộp trả `CostAmount` = Σ tiền giá vốn dòng (mỗi dòng làm tròn một lần lúc đọc, §6.1); **không** làm tròn lại tổng đã cộng; đỏ nếu làm tròn lại tổng ở tầng đọc | **BR-005** | ✅ có |
| **TC-51** | Hằng quyền ↔ định nghĩa **2 chiều** (`D-568` ⑥ i) | Unit | `BatBienPhanQuyenTests.TC02b` đỏ khi `Reports.GrossMargin` thiếu ở `eCommerceConsts` **hoặc** ở `eCommercePermissionDefinitionProvider` | **BR-016** | ✅ có |
| **TC-52** | `[Authorize]` lãi gộp đúng quyền hẹp (`D-568` ⑥ ii) | Unit (reflection) | `GetGrossMarginAsync` + action lãi gộp có `[Authorize]` đúng `eCommerce.Reports.GrossMargin`; quyền đó **là con** của `Reports.Default` | **BR-016** | ✅ có |
| **TC-53** | Endpoint lãi gộp từ chối đúng (`D-568` ⑥ iii) | Integration | user chỉ có `eCommerce.Reports` ⇒ `403`; `Reports` + `Reports.GrossMargin` ⇒ `200`; ẩn danh ⇒ `401` | **BR-016** | ✅ có |
| **TC-54** | Cửa `eCommerce.Reports` không lộ giá vốn (`D-568` ⑥ iv) | Unit (quét DTO) | kiểu trả về của mọi method chỉ cần `Reports` (doanh thu, dashboard, data-quality, tổng quan) **không** có property khớp `Cost.*Amount\|CostUnitAmount\|GrossMargin.*` | **BR-016**, **BR-002** | ✅ có |
| **TC-55** | Seed quyền mặc định (`D-568` ⑥ v) | Integration (`DbMigrator`) | role `admin` tenant có `Reports.GrossMargin`; role khác (kể cả role đang có `eCommerce.Reports`) **không** tự có | **BR-016** | ✅ có |
| **TC-56** | Đơn giá kỳ — **một** giá ⇒ chép nguyên (`D-569` ⑥ i) | Unit (hàm thuần, VND) | hai dòng `Quantity = 0.5`, `CostUnitAmount = 12345.6789` ⇒ snapshot `CostUnitAmount = 12345.6789`; đỏ nếu ra `12346` (= `CostAmount / Σ Quantity`) | **BR-005**, **BR-009** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-57** | Đơn giá kỳ — **nhiều** giá ⇒ chia, scale 4 (`D-569` ⑥ ii) | Unit (hàm thuần, VND) | `Quantity = 2` × `100` + `Quantity = 1` × `101` ⇒ `CostAmount = 301`, `CostUnitAmount = 100.3333`; đỏ nếu `NULL` (phương án b) hoặc `100` (làm tròn về `Currency.DecimalDigits`) | **BR-005**, **BR-009** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-58** | Đơn giá kỳ — tử số là `CostAmount` **đã làm tròn** (`D-569` ⑥ iii) | Unit (hàm thuần, VND) | ba dòng `Quantity = 1` × `0.4` + một dòng `Quantity = 1` × `0.6` ⇒ `CostAmount = 1`, `CostUnitAmount = 0.2500`; đỏ nếu `0.4500` (bình quân chưa làm tròn) | **BR-005** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-59** | Đơn giá kỳ — điểm giữa làm tròn `AwayFromZero` (`D-569` ⑥ iv) | Unit (hàm thuần, VND) | `Quantity = 31` × `0` + `Quantity = 1` × `1` ⇒ `1/32 = 0.03125` ⇒ `0.0313`; đỏ nếu `0.0312` (`ToEven`) | **BR-005**, **BR-009** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-60** | Đơn giá kỳ — có dòng thiếu giá vốn (`D-569` ⑥ v) | Unit (hàm thuần) | nhóm có một dòng `CostMissing = true` ⇒ snapshot `CostUnitAmount = NULL`, `CostAmount = NULL`, `CostMissing = true`; đỏ nếu bình quân phần còn lại | **BR-002** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-61** | Đơn giá kỳ — `Σ Quantity = 0` (`D-569` ⑥ vi) | Unit (hàm thuần + log giả) | mọi dòng `Quantity = 0`, hai đơn giá ⇒ đơn giá dòng muộn nhất theo `(OccurredAtUtc, SourceLineId)` + đúng **1** log `Warning` (lộ ra, không ném); đỏ nếu `DivideByZeroException` hoặc job ngày hỏng | **BR-008**, **BR-009** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-62** | Đơn giá kỳ — chạy lại tất định (`D-569` ⑥ vii) | Unit/Integration | tổng hợp kỳ hai lần ⇒ cùng `CostUnitAmount`/`CostAmount` (`D-47`) | **BR-006** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-63** | Giá vốn **khác loại tiền** doanh thu ⇒ `CostMissing` (guard §5.2.2) | Unit (fake `ICostPriceLookup`) | port trả `AmountValue = 12.5`, `CurrencyCode = "USD"` ⇒ fact `CostUnitAmount = NULL`, `CostMissing = true`, 1 log `Warning`, `GetDataQualityAsync` đếm dòng đó; `CurrencyCode = null` + `AmountValue = 100` ⇒ cùng kết quả; `"VND"`/`"vnd"` ⇒ chép nguyên; đỏ nếu fact lưu `12.5` hoặc job ném làm hỏng cả ngày | **BR-002** | ✅ có |
| **TC-64** | Hai CHECK cặp cờ của `RptGrossMarginSnapshot` (§5.2.4) | Integration (PostgreSQL thật) | chèn `CostMissing = false` + `CostAmount = NULL` ⇒ `23514`; `CostMissing = true` + `CostUnitAmount = 100` ⇒ `23514`; `CostMissing = false` + `CostAmount = 0` + `CostUnitAmount = 0` ⇒ nhận (giá vốn `0` hợp lệ) | **BR-002** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-65** | UNIQUE bảng kỳ `NULLS NOT DISTINCT` (§5.2.4) | Integration (PostgreSQL thật) | hai dòng cùng `(TenantId, PeriodFrom, PeriodTo, Sku, CostingMethod)`, `WarehouseId = NULL` ⇒ dòng thứ hai `23505`; đỏ nếu index thiếu `NULLS NOT DISTINCT` (chèn được hai bản) — đo riêng UNIQUE, không dựa vào `EXCLUDE` | **BR-006** | ⬜ **hoãn** — ngoài `WP-32` (`D-699`) |
| **TC-66** | NFR hiệu năng job | Benchmark/Integration | **100.000** dòng fact tổng hợp < **60 s** p95 (máy dev) | **NFR-003** | ⬜ |
| **TC-67** | NFR kích thước read-model | Integration | `COUNT(*)` `RptFactSalesLines` của kỳ ≤ **3×** số dòng chứng từ nguồn cùng kỳ | **NFR-009** | ⬜ |
| **TC-68** | LG2 cấp kỳ — một đơn (`D-570` ⑥ i, VND) | Unit (hàm thuần) | kỳ một đơn `DonHang`: `Revenue = 100000`, `CostAmount = 60000`, `ChannelFeeAmount = 5000`, `ShippingFeeActualAmount = 15000` ⇒ `GrossProfitAmount = 20000` đúng, không làm tròn | **BR-009**, **BR-003** | ✅ có |
| **TC-69** | LG2 cấp SKU khi phí cấp đơn **chưa phân bổ** (`D-570` ⑥ ii) | Unit (hàm thuần) | một đơn hai SKU — A `LineAmount = 60000`, giá vốn `30000`; B `LineAmount = 40000`, giá vốn `30000`; phí sàn `5000` + ship `15000`; gọi lọc `Sku = A` ⇒ `GrossProfitAmount = null`, `OrderLevelFeesNotAllocated = true`, `CostMissing = false`, `LineGrossMarginAmount = 30000`; **đỏ** nếu `GrossProfitAmount` = `30000` (trừ `0` phí = LG1 dán nhãn LG2), `10000` (trừ nguyên phí đơn), `18000` (phân bổ theo doanh thu 60 %) hoặc bất kỳ số khác `null` | **BR-002** | ✅ có |
| **TC-70** | Cầu nối SKU → kỳ (`D-570` ⑥ iii) | Unit (hàm thuần) | dữ liệu TC-69 + `DocumentDiscountTotal = 4000` ⇒ `Σ LineGrossMarginAmount (40000) − 4000 − 5000 − 15000 = 16000 = GrossProfitAmount` kỳ khi `CostMissing`, `FeesNotAggregated`, `ReadModelBeforeGrossMargin` đều `false`; đỏ nếu lệch 1 đồng; thêm một ô phí `NULL` vào phạm vi ⇒ `CauNoi = null` | **BR-003** | ✅ có |
| **TC-71** | Ô tổng hợp **trước** khi có cột phí (`D-570` ⑥ iv) | Unit/Integration | phạm vi có ô `ChannelFeeAmount IS NULL` ở ngày thuộc kỳ **mở**/`DaMoLai` (ca kỳ `DaChot` ở TC-79) ⇒ `GrossProfitAmount = null`, `FeesNotAggregated = true` + cảnh báo *"cần tổng hợp lại khoảng này"*; **đỏ** nếu trả `Revenue − CostAmount` (coi phí `NULL` là `0`) | **BR-002** | ✅ có |
| **TC-72** | Nghĩa `NULL`/`0` của cột phí + `SettlementPendingCount` (`D-570` ⑥ v) | Unit (job, nguồn giả) | đơn `ChannelFeeAmount = NULL`/`ShippingFeeActual = NULL` ⇒ tổng ô **không** gồm đơn đó; ô không có đơn mang phí ⇒ `0`; ô `BanLe` ⇒ `0`; đơn sàn chưa settlement ⇒ `SettlementPendingCount = 1` ⇒ `SettlementPending = true` + nhãn *tạm tính* (khuôn TC-40) | **BR-002** | ✅ có |
| **TC-73** | Một dòng `CostMissing` trong kỳ (`D-570` ⑥ vi) | Unit (hàm thuần) | kỳ có một dòng fact `CostMissing = true` ⇒ `GrossProfitAmount = null` + `CostMissing = true` (khuôn TC-16) | **BR-002** | ✅ có |
| **TC-74** | Phí và doanh thu **cùng ô ngày** (`D-570` ⑥ vii) | Unit/Integration | đơn tạo 28/11, giao (mốc `D-567`) 30/11 ⇒ `Revenue` **và** hai cột phí cùng ở ô 30/11; đỏ nếu phí rơi 28/11 | **BR-017** | ✅ có |
| **TC-75** | Không lưu `GrossProfitAmount` (`D-570` ⑥ viii) | Unit (mô hình EF) | quét mô hình EF: **0** property/cột tên khớp `GrossProfit.*` trên mọi entity `Rpt*`; đỏ nếu ai thêm cột mà không có `D-xx` mới | **BR-004** | ✅ có |
| **TC-76** | `TC-02` mở rộng cho lãi gộp (`D-570` ⑥ ix) | Unit (quét mã nguồn) | `GetGrossMarginAsync` **không** tham chiếu `IRepository<Order>`/`<OrderLine>` (phí đọc từ `RptAggDailySales`) | **BR-001** | ✅ có |
| **TC-77** | Chạy lại tổng hợp — phí + LG2 không đổi (`D-570` ⑥ x) | Unit/Integration | tổng hợp cùng khoảng hai lần ⇒ cùng tổng phí từng ô + cùng `GrossProfitAmount` (`D-47`) | **BR-006** | ✅ có |
| **TC-78** | Migration `WP-32` trên bảng fact **đã có dữ liệu** (DOCREV vòng 6 P1, §5.2.2) | Integration (PostgreSQL thật) | dựng schema **trước** `WP-32` → chèn ≥ 2 dòng `RptFactSalesLines` → áp migration `WP-32` ⇒ thành công, mọi dòng cũ `CostMissing = true` + `CostUnitAmount = NULL`, CHECK `CostMissing = (CostUnitAmount IS NULL)` tồn tại; sau đó chèn qua EF một dòng có giá vốn, `CostMissing = false` ⇒ lưu `false`. Ba ca chèn thẳng bằng SQL vào `RptFactSalesLines` sau migration (`D-704`): `CostMissing = false` + `CostUnitAmount = NULL` ⇒ `23514`; `CostMissing = true` + `CostUnitAmount = 100` ⇒ `23514`; `CostMissing = false` + `CostUnitAmount = 0` ⇒ nhận. **Đỏ** nếu mặc định `false` (`ALTER TABLE` lỗi `check constraint … is violated by some row`) hoặc model `HasDefaultValue(true)` thiếu sentinel (DB điền `true` ⇒ `23514`) | **BR-002** | ✅ có |
| **TC-79** | Ô tổng hợp trước `WP-32` thuộc kỳ `DaChot` (`D-571` ⑥) | Unit (hàm thuần đọc) + Integration + FE (`qa`) | fixture: ngày D thuộc kỳ `DaChot` có ô phí `NULL` + fact `CostMissing = true`; ngày E kỳ mở có ô phí `NULL`; ngày F sau `WP-32` có một fact thiếu giá vốn thật. Chỉ D ⇒ `ReadModelBeforeGrossMargin = true`, `FeesNotAggregated = false`, `CostMissing = false`, `GrossProfitAmount = null`, `CostAmount = null`, `RevenueNet` = Σ `Revenue` như as-built; D+E+F ⇒ cả ba cờ `true`; hàng SKU có dòng ở D ⇒ `CostAmount = null`, `LineGrossMarginAmount = null`, `CostMissing = false`, không ném; `GetDataQualityAsync` D+E+F ⇒ đếm `CostMissing` = 1 (chỉ dòng của F); `POST /aggregate` ngày D ⇒ `Reports:0011`, `RevenueNet` ngày D không đổi. **Đỏ** nếu D bật `CostMissing`/`FeesNotAggregated`, `GrossProfitAmount` tính với phí `0`, hàng SKU ném `InvalidOperationException`/tính với giá vốn `0`, `GetDataQualityAsync` đếm dòng của D, hoặc cổng `0011` bị nới. FE: nhãn kỳ chốt hiện, **không** nút "tổng hợp lại" cho D, không nhãn PRC-001 | **BR-002**, **BR-018** | ✅ có |
| **TC-80** | Chốt kỳ chen giữa cổng `0011` và commit của lượt ghi (`D-572` (3), DOCREV vòng 8 #1) | Integration (PostgreSQL thật, hai giao dịch) | lượt ghi đã qua cổng và còn mở ⇒ `ClosePeriodAsync` chờ rồi băm **sau** commit đó, hoặc hết 2 s ⇒ `409` `eCommerce:Lock:0001`; số kỳ chốt = số lúc băm. Chiều ngược: chốt kỳ commit trước ⇒ lượt ghi ném `Reports:0011`. Gọi ghi khi không có UoW transactional ⇒ ném. **Đỏ** nếu số của kỳ đổi sau khi có `SnapshotHash` | **BR-017** | ✅ có |
| **TC-81** | Rebuild song song với job trên cùng ô `DonHang` (DOCREV vòng 8 #3) | Integration (PostgreSQL thật) | bên sau chờ bên trước commit; cả hai thành công hoặc một bên `Lock:0001`; mỗi dòng nguồn đúng **một** fact, Σ `Revenue` = Σ fact. **Đỏ** nếu `23505` | **BR-006**, **BR-017** | ✅ có |
| **TC-82** | Xoá đúng nguồn khi tính lại một ô (§4.2) | Integration | ngày D có cả `BanLe` và `DonHang`; chỉ ô `DonHang` của D được tính lại ⇒ fact và dòng gộp `BanLe` của D không đổi. **Đỏ** nếu doanh thu `BanLe` của D về `0` | **BR-003** | ✅ có |
| **TC-83** | Xếp ngày khi ngày đích thuộc kỳ `DaChot` (`D-683`) | Unit (hàm thuần) + Integration | (a) đơn xác nhận **trước** lúc chốt kỳ của ngày giao, chưa có fact lúc chốt, ngày xác nhận mở ⇒ fact ở ngày xác nhận; (b) như (a) nhưng ngày xác nhận cũng `DaChot` ⇒ `Reports:0011`; chạy cả hàm thuần **và** một lượt tự động: tháng 11 chốt lúc 17:00 ngày 30/11, đơn giao và đối soát 20:00 cùng ngày, chưa có fact ⇒ lượt kế tiếp ném `0011`, không commit; (c) fact cũ ở ô **mở**, ngày giao và ngày xác nhận đều `DaChot` ⇒ `Reports:0011`, fact cũ còn nguyên; (d) đơn giao 29/11, đối soát 30/11, có fact ở 29/11, chốt tháng 11 ngày 01/12 ⇒ lượt đọc lại thành công, 0 `0011`, fact giữ nguyên. **Đỏ** nếu 0 fact mà lượt `Succeeded`, fact cũ mất, hoặc (d) ném `0011` | **BR-017** | ✅ có |
| **TC-84** | Ghi lại ô **giữ** giá vốn đã chụp (§5.2.2) | Unit (fake `ICostPriceLookup`) + Integration | ① fact đã chụp `100`, port nay trả `120`, ô bị tính lại cùng `BusinessDate` ⇒ vẫn `100`; ② fact `CostMissing = true`, giá vốn vừa được duyệt `120`, ô bị tính lại ⇒ `120`, `CostMissing = false`. **Đỏ** nếu lượt đọc lại thay `100` bằng `120`.<br>Giá vốn duyệt muộn (`D-717`; `ReportingCongKyChotHostTests.GiaVon.cs:189,203`), fact ở ngày lùi 10 đang thiếu giá vốn, duyệt giá vốn hiệu lực từ trước ngày đó: ③ lượt tự động kế tiếp ⇒ dòng ngày đó không đổi, `CostMissingCount` = 2, và vẫn chốt được kỳ chứa ngày đó. **Đỏ** nếu ai thêm chặn chốt kỳ; ④ không chốt, rebuild `DoanhThu` ngày đó ⇒ dòng có giá vốn, `CostMissingCount` = 0, doanh thu không đổi | **BR-002** | ✅ có |
| **TC-85** | Host resolve được cổng giá vốn (`D-688`) | Integration (container Host thật) | resolve được `ICostPriceLookup`, `ICostFeedLookup`, `TongHopBaoCaoService`; chạy **trước** khi thêm `[ExposeServices]` phải **đỏ**; bỏ từng attribute ⇒ đỏ | **BR-002**, §7.2 | ✅ có |
| **TC-86** | `BatBuocCoGiaVon` ở đường xem (`D-689`) | Integration | không truyền + thiếu giá vốn ⇒ `200`, số lãi gộp `null`, `CostMissing = true`; `true` + `CostMissing` ⇒ `409` `Reports:0018`; `true` + chỉ `ReadModelBeforeGrossMargin` hoặc chỉ `FeesNotAggregated` ⇒ `200` | **BR-002**, E7 | ✅ có |
| **TC-87** | Phân trang `HangSku` (`D-689`) | Unit + Integration | đổi trang ⇒ tổng kỳ, cờ, `CauNoi`, `TongSoSku` không đổi; ghép mọi trang = đủ SKU, không trùng, đúng thứ tự `LineAmountTotal` giảm dần rồi `Sku`; `MaxResultCount = 501` hoặc `0`, `SkipCount = -1` ⇒ `400` | **BR-003** | ✅ có |
| **TC-88** | Chứng từ phát sinh **sau** lượt đầu của ngày (`D-686`), hoặc sau lượt cuối trước khi job nghỉ dài (`D-711`) | Unit + Integration | (a) job 08:00 → bán hoá đơn 09:00 → job lại ⇒ hoá đơn vào ô hôm nay (**code as-built phải đỏ**). (b) Hoá đơn của D−1 phát sinh sau lượt cuối của D−1 ⇒ vào ô D−1. (c) Job chạy ở ngày D, bán thêm hoá đơn trong D, lượt tự động kế tiếp ở D+3 ⇒ hoá đơn vào ô D (**đỏ** trên `b27fcc39`); ca `TC88_job_nghi_3_ngay__hoa_don_ban_sau_luot_cuoi_cua_ngay_moc__vao_o_ngay_moc`. (d) Hàm khoảng, số ngày lùi so với hôm nay: mốc `(3, 3)`, lookback 3 ⇒ ngày đầu 3, bắt buộc từ 2; mốc `(1, 1)`, lookback 1 ⇒ ngày đầu 1, bắt buộc từ 0; mốc 365 ⇒ chạy được, mốc 366 ⇒ `Reports:0003` | **BR-003** | ✅ có |
| **TC-89** | Khoảng đọc lại chạm kỳ chốt, và ô không đổi (`D-686`) | Integration | mọi chứng từ của tháng đã có fact, chốt tháng rồi chạy ngày 02 ⇒ lượt thành công, 0 `Reports:0011`, đúng 1 log `Information` **bỏ ô** (log dòng giữ nguyên ở ô đã chốt, nếu có, không tính), ô đã chốt không đổi; ngày của mốc thuộc kỳ `DaChot`, job nghỉ ≥ 3 ngày ⇒ lượt thành công, đúng 1 log bỏ ô, 0 `0011`, ô đã chốt không đổi (`D-711`, **đỏ** ở số log trên `b27fcc39`; ca `TC89_ky_chot_chua_ngay_cua_moc__job_nghi_3_ngay__mot_log_bo_o__khong_0011`); ngày từ `mốc + 1` mà `DaChot` ⇒ vẫn `0011`; dữ liệu không đổi ⇒ 0 dòng `RepRunLog` mới, `asOfUtc` vẫn tiến | **BR-006**, **BR-013** | ✅ có |
| **TC-90** | Làm tròn hai cột phí ở tổng ô (`D-691` ⑥) | Unit trên hàm thuần `TongHopDoanhThu` (không chỉ qua DB: PostgreSQL tự làm tròn khi ghi và che lỗi) | ① ba đơn phí `0.0040` ⇒ ô `0.01`, **đỏ** nếu `0` (làm tròn từng đơn); ② một đơn `1234.5678` ⇒ `1234.57`, **đỏ** nếu `1235`; ③ một đơn `0.0050` ⇒ `0.01`, **đỏ** nếu `0.00` (`ToEven`); ④ một đơn phí sàn `0.0040` ⇒ ô `0.00` và `SettlementPendingCount = 1`. Ca ①–③ chạy cho cả `ChannelFeeAmount` và `ShippingFeeActualAmount` | **BR-005** | ✅ có |
| **TC-91** | Đếm đơn chưa có số phí (`D-692` ⑥) | Unit (hàm thuần job + hàm thuần đọc) + FE (`qa`) | ① ba đơn, một đơn có phí ship `15000` ⇒ `ShippingFeeMissingCount = 2`, `ShippingFeeActualAmount = 15000`; ② phí ship bằng `0` ⇒ không đếm; ③ đơn web không có phí sàn ⇒ `ChannelFeeMissingCount = 0`, đơn sàn chưa có phí ⇒ `1`; ④ ô `BanLe` ⇒ `0/0`; ⑤ thêm một đơn thiếu phí có doanh thu 0 ⇒ `GrossProfitAmount`, `SettlementPending`, `CostMissing` không đổi; ⑥ phạm vi có ô phí `NULL` ⇒ hai số của DTO lãi gộp là `null`; ⑦ FE: số đếm > 0 ⇒ hiện nhãn §10, bằng `0` hoặc `null` ⇒ không hiện; ⑧ mẫu số: phạm vi có hai hoá đơn `BanLe` và ba đơn `DonHang` ⇒ `OrderDocumentCount = 3` (**đỏ** nếu `5`), thêm ô `DonHang` phí `NULL` có hai đơn ⇒ `5`; thêm một đơn không có dòng ⇒ `DocumentCount` và hai số đếm của ô không đổi; ⑨ cùng phạm vi có ô phí `NULL`, `GetDataQualityAsync` chỉ cộng ô phí khác `NULL` nên hai số vẫn có giá trị (**đỏ** nếu `null` hoặc đếm cả ô phí `NULL`). **Đỏ** nếu đơn thiếu phí không được báo, hoặc làm lãi gộp thành `null` | **BR-002** | ✅ có |
| **TC-92** | CHECK năm cột phí cùng có hoặc cùng `NULL` (`D-692`) | Integration (PostgreSQL thật) | `INSERT` ô có bốn trên năm cột ⇒ `23514` `CK_RptAggDailySales_Phi_CungCo`; đủ năm cột, hoặc cả năm `NULL` ⇒ nhận; áp migration trên bảng đã có dòng ⇒ thành công, dòng cũ cả năm cột `NULL` | **BR-002** | ✅ có |
| **TC-93** | Job lặp từng tenant (`D-686`, §4.2) | Integration | host, tenant A, tenant B đều có chứng từ ⇒ sau một nhịp mỗi bên có đủ fact và chỉ của mình (**code as-built phải đỏ**: A, B có 0 fact); A ném lỗi ⇒ B vẫn `Succeeded`, dòng `RepRunLog` `Failed` mang `TenantId` của A; `Reporting.LookbackNgay` của A và B khác nhau ⇒ mỗi bên dùng số của mình; khoá của A đang bận ⇒ B vẫn chạy | **BR-010** | ✅ có |
| **TC-94** | Backfill ngày cũ không làm số liệu trông mới, mốc không nhảy qua ngày chưa chạy (§4.2) | Unit + Integration | (a) lượt tới hôm nay lúc T1; lúc T2 > T1 gọi `POST /aggregate` cho một ngày cũ ở kỳ mở ⇒ `LastRunAtUtc` và `asOfUtc` vẫn là T1, `LastAggregatedDate` không lùi, ô ngày cũ được tính lại; lượt tự động lúc T3 ⇒ cả hai thành T3. (b) Mốc 01/12, job dừng; ngày 10/12 gọi `POST /aggregate` riêng cho 10/12 ⇒ ô 10/12 có số, mốc vẫn 01/12, `LastRunAtUtc` không đổi; lượt tự động sau đó ⇒ mọi ngày 01–10/12 được tính, gồm chứng từ ngày 01/12 phát sinh sau lượt cuối của ngày đó, mốc = 10/12. Vẫn mốc 01/12 mà gọi tay 02–10/12 ⇒ không liền, giữ cả ba trường; gọi tay 01–10/12 ⇒ mốc = 10/12 (`D-711`). (c) Chưa có mốc, gọi tay riêng ngày hôm nay ⇒ mốc vẫn trống, lượt tự động sau đó chạy đủ 30 ngày. (d) Chưa có mốc, gọi `POST /aggregate` một khoảng kết thúc 400 ngày trước ⇒ `200`, ô được ghi, mốc vẫn trống; lượt tự động sau đó chạy đủ 30 ngày, không `Reports:0003` (`D-709`, lát 2g). (e) Mốc cả hai nguồn 01/12, có hoá đơn ngày 01/12 chưa tổng hợp; ngày 10/12 gọi `POST /aggregate` chỉ gửi `denNgay` = 10/12 ⇒ `200`, khoảng 02–10/12, ô có số, mốc vẫn 01/12; lượt tự động sau đó ⇒ hoá đơn vào ô 01/12, mốc = 10/12 (`D-713`; ca `TC94_e_goi_tay_chi_gui_denNgay__tu_moc_cong_1__moc_giu_nguyen__luot_tu_dong_bu_ngay_cua_moc`). **Đỏ:** (a)–(d) trên code as-built; phần ngày của mốc ở (b), và (e) ở mốc, trên `b27fcc39` | **BR-006**, **BR-013** | ✅ có |
| **TC-95** | Lệch chỉ thấy **trong** lần chốt kỳ vẫn chặn chốt (`D-695` ⑥) | Integration (PostgreSQL thật, `ReportAdminAppService` thật; bộ giả `BoVanHanh` đếm trong bộ nhớ nên không bắt được) | ngày đã qua, nguồn có một hoá đơn chưa tổng hợp, 0 dòng lệch trong DB, gọi chốt kỳ ⇒ `409` `Reports:0014`, 0 kỳ `DaChot`, 0 dòng lệch còn lại (giao dịch lùi); tổng hợp lại ngày đó rồi chốt ⇒ `DaChot`. Vế đầu phải **đỏ** trên code as-built; bỏ bước lưu trước khi đếm ⇒ **đỏ** lại | `rep-001` BR-REP-001-012, §11 | ✅ có |
| **TC-96** | Đối chiếu lại tự đóng dòng lệch đã khớp (`D-696` ⑥) | Integration (PostgreSQL thật), phép chiếu `BanHang` trừ (iv) | (i) đối chiếu ra lệch → tổng hợp lại → chốt kỳ ngay ⇒ `DaChot`, dòng có `ResolvedAtUtc`, `ResolvedBy` trống (**đỏ** trên code as-built: `0014`); (ii) tổng hợp lại xong, chưa đối chiếu ⇒ dòng vẫn mở (**đỏ** nếu rebuild tự đóng); sau đó `POST /reconciliation` ⇒ dòng đóng, kết quả trả đúng số dòng đã đóng; (iii) vẫn lệch ⇒ giữ mở, 0 dòng mới; (iv) dòng `TonKho` ngày cũ → đối chiếu lại ⇒ vẫn mở (**đỏ** nếu coi "không so được" là khớp); (v) đối chiếu khớp hai lần ⇒ `ResolvedAtUtc` không đổi; (vi) đối chiếu song song với chốt kỳ ⇒ không `500`, xung đột ra `eCommerce:Lock:0001`, không có hai dòng mở trùng. Negative control: bỏ lời gọi đóng ⇒ (i) đỏ; bỏ trạng thái "không so được" ⇒ (iv) đỏ | `rep-001` BR-REP-001-012, §11 | ✅ có |
| **TC-97** | Trạng thái giao hàng trên đơn không phải điều kiện ghi doanh thu (`D-697`, `D-684` ⑥) | Integration | ① vận đơn đã đối soát `Delivered`, đơn còn `OutForDelivery` ⇒ có fact và, chỉ lọc loại log "trạng thái giao hàng chưa là `Delivered`" (§13), đúng 1 `Warning` có `SoDon = 1`; chạy lượt thứ hai, dữ liệu không đổi ⇒ lượt đó cũng đúng 1 `Warning` loại này, `SoDon = 1`; ② vận đơn đã đối soát `Delivered`, đơn đã huỷ ⇒ 0 fact | **BR-017**, **BR-018** | ✅ có |
| **TC-98** | Đơn không có vận đơn: không ghi doanh thu nhưng phải đếm (`D-698`, `D-685` ⑥) | Integration | Số đếm = `SoDon` của loại log "không có vận đơn được xác nhận" (§13). ① đơn chuyển `Delivered` bằng tay, 0 vận đơn ⇒ 0 fact và số đếm trong `Warning` = 1; ② đơn chuyển `Delivered` trong khoảng đọc lại, vận đơn được xác nhận **trước** khoảng đó ⇒ vẫn có đúng 1 `Warning`, số đếm = 0 (**đỏ** nếu không có log); ③ đơn chuyển `Delivered` bằng tay, **có** vận đơn nhưng chưa đối soát (webhook `Delivered`, còn `PendingConfirmation`) ⇒ 0 fact, số đếm = 1 | **BR-017** | ✅ có |
| **TC-99** | Cờ `Reporting:DonHangTheoMocGiao` (`D-700`, `D-690` ⑥, `D-705` ⑥, `D-706` ⑥, `D-707` ⑥, `D-708` ⑥) | Integration + Unit (map mã lỗi) | ① cờ tắt ⇒ số bằng bản cũ (đơn hàng theo ngày tạo, gồm cả đơn chưa giao); `DinhNghiaTien` bằng **nguyên văn** câu cờ tắt ở §11 tại cả ba chỗ (doanh thu, khoảng rỗng, dashboard), có "theo ngày tạo đơn", không có "theo ngày giao"; 0 log của cả hai loại `Warning` ở BR-017; ② cờ bật, và thiếu cấu hình ⇒ chạy theo mốc giao; `DinhNghiaTien` bằng **nguyên văn** câu cờ bật ở §11 tại cả ba chỗ, có "theo ngày giao", không có "theo ngày tạo đơn"; ③ tắt → bật + rebuild `DoanhThu` khoảng mở ⇒ 0 `23505`, 0 đếm hai lần, đơn chưa giao rời doanh thu; ④ TC-42 chạy với cờ bật; ⑤ bật → tắt + rebuild `DoanhThu` khoảng mở (đơn tạo 28/11, giao 30/11, đang có fact ở 30/11) ⇒ 0 `23505`, lượt chạy hết khoảng, số bằng ①; ⑥ cờ tắt + chốt kỳ sạch lệch ⇒ `409` `Reports:0021`, 0 kỳ `DaChot`; ⑦ cờ tắt + kỳ chỉ có bán lẻ ⇒ `0021`; ⑧ cờ tắt + gọi lại kỳ đã `DaChot` ⇒ `AlreadyClosed`; ⑨ cờ tắt + mở lại kỳ ⇒ được; ⑩ thiếu cấu hình ⇒ chốt được; ⑪ `RepBatBienTests` thêm dòng `0021` ⇒ `Conflict`; ⑫ cờ bật, đơn tạo 28/11 giao 05/12 có fact ở 05/12, chốt tháng 11; 06/12 tắt cờ rồi chạy lượt tự động và rebuild `DoanhThu` khoảng mở ⇒ không `0011`, không `23505`, đơn vẫn ở 05/12 và chỉ tính một lần, ô `BanLe` cùng ngày được tính lại, tháng 11 không đổi, đúng một `Warning` loại `D-707` (§13) mỗi lượt có đơn đó; ⑬ tháng 10 và 11 chốt lúc cờ bật, tắt cờ, mở lại tháng 11, rebuild từ 01/11 ⇒ không `0011`, đơn tạo 28/10 giao 05/11 ở nguyên 05/11, đơn tạo 28/11 giao 05/12 về 28/11; ⑭ cờ tắt, đối chiếu ngày 05/12 của ⑫ ⇒ 0 lệch; đối chiếu kỳ `DaChot` có đơn tạo trong kỳ chưa có fact ⇒ có lệch, không ném. Negative control: bỏ điều kiện ném ⇒ ⑥ ⑦ đỏ; hàm chọn câu bỏ qua cờ ⇒ ① hoặc ② đỏ; bỏ nhánh `D-707` ⇒ ⑫ ⑬ đỏ; đối chiếu không dùng nhánh đó ⇒ ⑭ đỏ | **BR-017**, §11 | ✅ có |
| **TC-100** | Phạm vi khi lọc SKU, cầu nối với thành tiền lẻ, `DaTongHop` của lãi gộp (`D-714` ⑥) | ① ③ ④ Unit · ② Integration (PostgreSQL thật; trong bộ nhớ thì `Amount` còn 3 số lẻ nên đỏ giả) | ① SKU A đủ giá vốn, B thiếu, lọc `Sku = A` ⇒ `200`; `RevenueNet`, `DocumentDiscountTotal`, hai phí, `CostMissing = true` bằng lời gọi không lọc; `HangSku` một hàng A có `CostMissing = false` và `LineGrossMarginAmount` có số; `TongSoSku = 1`; thêm `BatBuocCoGiaVon = true` ⇒ `409` `Reports:0018`; **đỏ** nếu lọc dòng theo SKU trước khi tính phạm vi: `D714_i_loc_SKU_A_khi_B_thieu_gia_von__so_cua_ky_la_cua_moi_SKU__hang_A_du_so__bat_buoc_van_0018`. ② Ba hoá đơn cùng ngày, mỗi hoá đơn một dòng `0,333 × 10.001`, có giá vốn ⇒ `RevenueNet = 9.990,99` = Σ `LineAmountTotal`, cầu nối lệch 0; **đỏ** nếu `9.991,00`: `D714_ii_ba_hoa_don_0_333_x_10001__RevenueNet_9990_99_bang_tong_SKU__cau_noi_lech_0`. ③ Ba dòng số lượng `0,5`, đơn giá vốn `1.001` ⇒ `CostAmount = 1.503`; **đỏ** nếu `1.502`: `TC50_D714_ba_dong_0_5_nhan_1001__gia_von_1503__khong_lam_tron_o_tong`. ④ Khoảng không có ô nào ⇒ `DaTongHop = false`: `D714_iv_khoang_khong_co_o_nao__DaTongHop_false__du_khoang_khac_co_so` | **BR-002**, **BR-003**, **BR-005**, **BR-013** | ✅ có |

**Tổng: 100 test case (v0.12 thêm TC-80…TC-89, v0.13 thêm TC-90…TC-94, v0.14 thêm ca vào TC-44, TC-83, TC-91, TC-94, v0.15 thêm TC-95, TC-96, v0.16 thêm TC-97…TC-99, v0.19 thêm ca vào TC-94, TC-99, v0.21 thêm ca vào TC-88, TC-89, TC-94, v0.22 thêm TC-100, v0.23 thêm ca vào TC-84) · phủ 18 BR và 10 NFR** (NFR-001…010: TC-28, TC-29, TC-66, TC-03, TC-06, TC-12, TC-43, TC-02, TC-67, TC-34). Đếm theo cột Trạng thái (28/12/2026, v0.24): ✅ **71** · 🔶 **6** · ⬜ **23**. "✅ có" = đã có ca test trong repo; kết quả chạy xem [testplan](../../tests/REP-002-testplan.md) §4.
- 🔶: TC-16, TC-22, TC-46 (phần `RptGrossMarginSnapshot` hoãn, `D-699`) · TC-17 (phần server thuộc `ACC-001`) · TC-21 (ca 1.000 lần mới đo hàm gộp) · TC-34 (mới quét Domain).
- ⬜: TC-37, TC-56…TC-62, TC-64, TC-65 (hoãn cùng bảng, `D-699`) · TC-41 (chờ `REC-002`) · TC-08, TC-18, TC-20 (`ACC-001`) · TC-28, TC-29, TC-66, TC-67 (NFR chưa đo) · TC-19, TC-23, TC-26, TC-27, TC-31 (chưa viết).
- Ca có tên test không mang mã TC của tệp này: TC-13 = `TC21_module_Reporting_KHONG_co_SQL_noi_chuoi` và `TC21_tham_so_nhom_sap_xep_la_tap_DONG_enum_khong_phai_chuoi`; TC-32 = `TC15_module_nguon_KHONG_tham_chieu_assembly_Reporting`; TC-24 = `TC85_Host_that_resolve_duoc_cong` (`TongHopBaoCaoService` nhận đủ 8 `IRepository<Rpt*>`); TC-51 = `TC02b_chieu_NGUOC_lai_hang_so_va_dinh_nghia_phai_KHOP_NHAU`; TC-42 ③ ④ ⑧ ở `ShippingHubMocGiaoTests.cs:46-104`, log của ④ ở `ShippingHubW212dHostTests.cs:1614`.

Không được coi ⬜/🔶 là đã pass.

### 14.2 Fixture hiện có

- Unit (không cần DB): `test/eCommerce.Tests/Reporting/Wp08BaoCaoTests.cs` — khoảng ngày, công thức doanh thu, thay thế, watermark, ảnh tồn, quyền.
  Chạy: `dotnet test test/eCommerce.Tests --filter FullyQualifiedName~Wp08BaoCaoTests`.
- Integration (PostgreSQL thật): `test/eCommerce.IntegrationTests` với `PostgreSqlSchemaFixture` — dùng cho tenant cách ly, UNIQUE, `EXCLUDE` (khi có bảng).
- Test lãi gộp (`WP-32`): Unit ở `test/eCommerce.Tests/Reporting/` (`LaiGop*`, `ChupGiaVon*`, `DocLaiKhoang*`, `MocGiao*`, `BaoDongNgay*`, `XepNgayGhiNhan*`, `NhipDoTuoiTenant*`), dùng **fake port** của `ICostPriceLookup.GetApprovedCostManyAsync` (`CostPriceContracts.cs:8-40,108-115`); Integration ở `test/eCommerce.IntegrationTests/Reporting/` (`ReportingCongKyChotHostTests*`, `PostgreSqlWp32LaiGopSchemaTests`); FE ở `apps/admin-web/lib/report-gross-margin.test.ts`, `report-revenue-page.test.ts`.

### 14.3 Acceptance Criteria (Definition of Done)

- [x] ✅ Doanh thu: API + job + 8 bảng + quyền as-built chạy được; test `Wp08BaoCaoTests` xanh
- [x] ✅ Tổng báo cáo = Σ chứng từ (TC-03) và thay thế không nhân đôi (TC-06)
- [x] ✅ Khoảng sai/quá dài ném đúng mã (TC-14), khoảng rỗng không phải lỗi (TC-15)
- [x] ✅ **TC-02** xanh: đường đọc **doanh thu** không chạm bảng nguồn
- [x] ✅ Lãi gộp: resolver ghi `NULL` + cờ khi thiếu giá vốn hoặc khác loại tiền (TC-16, TC-45, TC-63); CHECK ở DB chặn **cờ lệch** (TC-78), **không** chặn `0` (giá vốn `0` hợp lệ)
- [ ] ⬜ Xuất lãi gộp thiếu giá vốn ⇒ từ chối mã thiếu giá vốn (dự kiến `Reports:0018`), 0 file
- [x] ✅ Lãi gộp `D-570`: LG2 kỳ đúng (TC-68), SKU `null` + `OrderLevelFeesNotAllocated` (TC-69), cầu nối lệch 0 (TC-70), ô phí `NULL` ⇒ `null` (TC-71), 0 cột `GrossProfit*` (TC-75)
- [x] ✅ Phí: làm tròn một lần ở tổng ô (TC-90), đếm và báo đơn chưa có số phí (TC-91, TC-92)
- [x] ✅ Job lặp từng tenant (TC-93); backfill ngày cũ không đổi `asOfUtc`, tổng hợp tay không làm mốc nhảy qua ngày chưa chạy (TC-94)
- [ ] 🔶 Cách ly tenant (TC-12) ✅, một chiều (TC-32) ✅, không `double` (TC-34) 🔶
- [x] ✅ Khoảng đọc lại 3 ngày cho cả hai nguồn (TC-88, TC-89) — `WP-32` lát `2c2` (`D-686`); khoảng luôn gồm ngày của mốc, mốc chỉ tiến khi khoảng phủ ngày đó (TC-88, TC-89, TC-94 (b) (e)) — trước lát 2e (`D-711`, `D-713`)
- [x] ✅ Nhịp job 5 phút + `asOfUtc`/`isStale` ngưỡng 900 s (TC-35, TC-43) — `WP-32` lát 2g (`D-172`, `D-686`)
- [x] ✅ Khoá kỳ chốt và khoá ghi `DonHang` (TC-80, TC-81); Host resolve được cổng giá vốn (TC-85) — `WP-32` lát 2b
- [x] ✅ Chốt kỳ đếm cả lệch vừa thấy (TC-95); đối chiếu lại tự đóng dòng đã khớp (TC-96) — `WP-32` lát `2b2` (`D-695`, `D-696`)
- [x] ✅ Nguồn `DonHang` theo mốc giao, hai số đếm trong `Warning`, cờ và cổng chốt kỳ `0021` (TC-42, TC-83, TC-97, TC-98, TC-99) — `WP-32` lát 2d1, 2d2 (`D-697`, `D-698`, `D-700`, `D-705`…`D-708`)
- [x] ✅ **Q2/Q4/Q7/Q10** đã chốt (`D-114` P2/P3/P4) — điều kiện "chốt trước khi code lãi gộp" đã thoả; code có ở `WP-32`
- [x] ✅ **Q9** (`D-114` + `D-172`), **Q11** (`D-03` + `D-36`), **Q12** (`D-175`) đã đóng
- [ ] ⬜ **Hoãn khỏi `WP-32`** (`D-699`), làm ở WP dựng bảng: ràng buộc `EXCLUDE` của `RptGrossMarginSnapshot` chạy thử PG17 + 4 ca (D-171) trước `migrations add`
- [ ] Tài liệu cập nhật khớp code sau mỗi WP

### 14.4 Definition of Ready (trước khi code phần lãi gộp)

- [x] ✅ Tài liệu được review + ký: v0.15, [biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md). Phần v0.16 đổi: DOCREV kiểm trước lát bị ảnh hưởng
- [x] ✅ Module + vị trí project đã chốt
- [x] ✅ Hiện trạng đã kiểm (19/12/2026): doanh thu **có**; chốt kỳ `WP-26` **có**; chiều kênh/SKU **chưa**
- [x] ✅ Có **nguồn ghi** giá vốn + hợp đồng và lớp cài của port đọc `ICostPriceLookup` (`WP-17`, đóng 28/11/2026)
- [x] ✅ Port `ICostPriceLookup` resolve được trong **Host** (§7.2) — sửa ở lát 2b (`D-688`, TC-85), trước khi job nhận port
- [ ] **Snapshot thuế suất trên `OrderLine`** (`SAL-002` **đã có code**; cột `TaxRate`/`TaxClassificationId` ⬜) — chỉ chặn chiều tách thuế suất (A5), **không** chặn lãi gộp
- [x] ✅ `Q13` (`D-566` — `numeric(18,4)`, làm tròn ở tiền dòng), `Q14` (`D-567` — mốc giao đã kẹp), `Q15` (`D-568` — `Reports.GrossMargin`) đã trả lời — **TẠM CHỐT (DEC)**, kế toán duyệt lô trước release (M4)
- [x] ✅ `Q16` (`D-569` — đơn giá kỳ: một giá chép nguyên, nhiều giá `CostAmount / Σ Quantity` scale 4 `AwayFromZero`, chỉ hiển thị) đã trả lời — **TẠM CHỐT (DEC)**, kế toán duyệt lô trước release (M4)
- [x] ✅ `Q17` (`D-570` — `GrossProfitAmount` **không lưu**, hàm thuần lúc đọc ở cấp kỳ/điểm; 3 cột phí trên `RptAggDailySales` (`D-692` nâng thành 5); cấp SKU `null` + `OrderLevelFeesNotAllocated`, không phân bổ) đã trả lời — **TẠM CHỐT (DEC)**, kế toán duyệt lô trước release (M4)
- [x] ✅ `SHP-002` v0.4.23 (cột `ProviderDeliveredAtUtc` + port đọc, `D-567` (5)) đã được người **ký lại** ([biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md), `D-610`)
- [x] ✅ **Q2** (Wavg di động, snapshot), **Q4** (không trừ VAT lần nữa), **Q7** (phí sàn dự kiến + cờ), **Q10** (giao đã đối soát) — đã chốt `D-114` P2/P3/P4
- [ ] Mã lỗi mới nối tiếp as-built `0017` (dự kiến `Reports:0018+`) được duyệt

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng nếu chưa trả lời |
|---|---|---|---|---|
| **REP-002-Q1** | Tiền tố bảng read-model là `Rep*` hay `Rpt*`? | Kiến trúc trưởng | **Đã chốt — as-built `Rpt*`** (8 bảng); `D-47`/`D-174` mô tả đúng | — |
| **REP-002-Q2** | Giá vốn theo **bình quân gia quyền kỳ** (`Wavg`) hay **giá vốn tại thời điểm bán** (`Fifo`)? | Kế toán trưởng | **Closed — `D-114` P2**: **bình quân gia quyền DI ĐỘNG** (không phải bình quân cuối kỳ, không FIFO); giá vốn đơn vị **chụp** tại thời điểm bán, bất biến; cấu hình theo tenant mặc định `Wavg` — setting thuộc `Pricing` (`Pricing:PhuongPhapGiaVon`, `D-186`, as-built `WP-17`); enum `Wavg = 0`/`Fifo = 1` ở **cuối dải**, **không** nhánh FIFO | — |
| **REP-002-Q3** | Namespace mã lỗi: `eCommerce:Reporting:*` hay `eCommerce:Reports:*`? | Kiến trúc trưởng | **Đã chốt — as-built `eCommerce:Reports:*`**; hôm nay `0001–0017` (`WP-26` thêm `0010–0017`) ⇒ mã mới của `REP-002` nối từ `0018` (§6.4) | — |
| **REP-002-Q4** | 🔴 **Công thức lãi gộp có trừ `TaxAmount` hai lần không?** Nếu doanh thu **đã** chưa thuế thì `Lãi gộp = Doanh thu − Giá vốn − Phí` | Kế toán trưởng | **Closed — `D-48` + `D-114` P3**: **KHÔNG** trừ VAT lần nữa; `GrossProfitAmount = RevenueNet − CostAmount − ChannelFeeAmount − ShippingFeeActual` (không có số hạng `Tax`/`Vat`); `RevenueNet` = `Revenue`/`LineAmount` (chưa VAT); **cấm** `LineTotal`/`TotalPayment` | — |
| **REP-002-Q5** | `EXCLUDE USING gist` có chạy trên PostgreSQL thật? | Kiến trúc trưởng | **Đã chốt — `D-171`**: `btree_gist` + `EXCLUDE` đã chạy 96/96 trên PG17; **chưa** áp cho `RptGrossMarginSnapshot` (read-model lãi gộp) ⇒ vẫn cần 4 ca trước migration | — |
| **REP-002-Q6** | Tổng số metric sau khi cộng `REP-001` + `REP-002` + `REP-003`? | Kiến trúc trưởng | **Đã chốt — as-built**: test **không** còn đếm cứng (`MetricsTests.cs:61-74`); thêm metric chỉ cần hằng + `All` + instrument + bảng `XC-005` | — |
| **REP-002-Q7** | Phí sàn **dự kiến** (`Order.ChannelFeeAmount`) có được cấn trừ vào lãi gộp khi chưa có settlement? | Kế toán trưởng | **Closed — `D-114` P3**: **CÓ** cấn trừ (`Order.ChannelFeeAmount`, `Order.cs:173`); kỳ chưa đối soát ⇒ `SettlementPending = true`, `ChannelFeeSettledAmount` = `NULL`; có settlement (`REC-002`) ⇒ dùng số thực + tắt cờ; đơn không phải sàn/`NULL` ⇒ không cấn trừ, không bịa `0` | Cột phí thật ở read-model `REP-003` (`ChannelFeeEstimatedAmount`/`ChannelFeeActualAmount`), không thêm cột trùng nghĩa |
| **REP-002-Q8** | Có cần **job đối chiếu độc lập** ngoài job tổng hợp (và khung 01:00–05:00)? | Kiến trúc trưởng | **Đã đóng theo as-built** — `REP-002` phát hiện sai bằng **ném lúc tổng hợp**; từ `WP-26`, `REP-001` có **đối chiếu theo yêu cầu** (`POST /api/v1/reports/reconciliation` → `RepConsistencyChecks`, `ReportAdminAppService.cs:333-352`), **không** có job đối chiếu định kỳ | — |
| **REP-002-Q9** | Có cần **bản tạm tính trong ngày** tách nhãn khỏi số chính thức? | Kế toán trưởng | **Closed — `D-114` + `D-172`**: **CÓ** nhãn *tạm tính* + `asOfUtc` (✅ có từ `WP-32` lát 2g, additive, nullable), **KHÔNG** tách bảng/bản riêng; nhãn là thuộc tính **suy ra** ở tầng đọc/FE cho điểm ngày hôm nay (UTC+7) | Cấm thêm bảng/DTO/endpoint/snapshot "bản chính thức"; mặc định đọc lại giữ **3** ngày (`D-172`, `D-686`) |
| **REP-002-Q10** | 🔴 **Ghi nhận doanh thu theo ngày nào:** ngày tạo chứng từ (as-built: `CreationTime`, bỏ huỷ) hay ngày giao thành công đã đối soát? | Kế toán trưởng | **Closed — `D-114` P4** (áp cho **mọi đơn giao vận**, không chỉ COD): chỉ ghi khi `Delivered` + đối soát xác nhận (`Source = Reconciliation`, `ConfirmedAtUtc <> null`); `BusinessDate` = ngày UTC+7 của ngày giao thành công (v0.4 ghi `Shipment.DeliveredAtUtc` — trường này **không** có as-built; ánh xạ chốt ở `Q14` = `D-567`); kỳ chốt không sửa, lệch điều chỉnh kỳ sau | — |
| **REP-002-Q11** | CSV ở FE đủ cho GĐ3, hay cần **endpoint xuất server có audit** (`RptExportRunLog`)? | Kiến trúc trưởng | **Closed — `D-03` + `D-36`**: giữ CSV dựng ở **FE** (một định nghĩa cột, BOM UTF-8) làm tiện ích màn hình; **KHÔNG** endpoint xuất, **KHÔNG** `RptExportRunLog` trong `REP-002`; file có audit thuộc `ACC-001` | — |
| **REP-002-Q12** | `GetTongQuanDonHangAsync` đọc `Order`/`OrderLine` — chấp nhận, hay chuyển sang read-model? | Kiến trúc trưởng | **Closed — `D-175`**: **CHẤP NHẬN** ngoại lệ, ghi rõ **ngoài phạm vi** `REP-002` (báo cáo tổng quan đơn thuộc `WP-08`); giữ code as-built; `TC-02` allow-list **hai** mục (job `TongHopBaoCaoService` + `GetTongQuanDonHangAsync`), BR-001 chỉ áp đường đọc | — |
| **REP-002-Q13** | Cột chụp `CostUnitAmount` giữ **`numeric(18,4)`** như nguồn `PrcCostPrices.AmountValue` (làm tròn 2 số chỉ ở `CostAmount` dòng) hay **`numeric(18,2)`** như v0.4 (làm tròn lúc chụp)? | Kế toán trưởng + Kiến trúc | **Closed — `D-566`** (TẠM CHỐT DEC): `numeric(18,4)` NULL, chép nguyên `AmountValue`; tiền giá vốn dòng = `IRoundingPolicy.Round(Money.Cua(CostUnitAmount, loại tiền) × Quantity)` theo `Currency.DecimalDigits` (**không** "làm tròn 2 số"; loại tiền = VND, giá vốn khác loại tiền ⇒ `CostMissing` — v0.8, `D-324` (3)); kỳ = Σ dòng đã làm tròn; tầng đọc không làm tròn lại; tiền tổng giữ `numeric(18,2)` — §5.2.2, §5.2.4, §6.3, BR-005, TC-46…TC-50 | — |
| **REP-002-Q14** | `BR-017`/`D-114` P4: "ngày giao thành công" lấy từ trường nào của `Shipment` as-built (không có `DeliveredAtUtc`): `ConfirmedAtUtc` (lúc đối soát xác nhận) hay thời điểm sự kiện `Delivered` của hãng? | Kế toán trưởng | **Closed — `D-567`** (TẠM CHỐT DEC): mốc sự kiện `Delivered` **đã kẹp** `min(ProviderOccurredAtUtc ?? ReceivedAtUtc, ReceivedAtUtc)` của lần đối soát xác nhận; thiếu mốc / `ConfirmFromReconciliation` / mốc < `CreatedAtUtc` ⇒ `ConfirmedAtUtc`; kỳ `DaChot` ⇒ ngày xác nhận; nơi lưu mặc định cột `ShpShipments.ProviderDeliveredAtUtc` + port đọc — §4.2, §5.2.1, §7.2, BR-017, §11, §12, TC-42 | Nợ tài liệu khác: `SHP-002` (xem dưới bảng) |
| **REP-002-Q15** | Xem lãi gộp (lộ giá vốn theo SKU) dùng quyền `eCommerce.Reports` (v0.4) hay đòi **thêm** `eCommerce.Pricing.CostPrice.View`/quyền hẹp mới? | Kế toán trưởng | **Closed — `D-568`** (TẠM CHỐT DEC): quyền hẹp mới `eCommerce.Reports.GrossMargin` (con của `Reports.Default`, AND với class), gắn ở `GetGrossMarginAsync` + action lãi gộp; method chỉ cần `eCommerce.Reports` không trả trường giá vốn/lãi gộp; mặc định chỉ `admin` tenant qua `DbMigrator` — §6.1, §6.2, §9, §10, BR-016, TC-51…TC-55 | — |
| **REP-002-Q16** | `RptGrossMarginSnapshot.CostUnitAmount` **của kỳ** khi kỳ có **nhiều** đơn giá chụp: (a) `Σ tiền giá vốn dòng đã làm tròn / Σ Quantity`, làm tròn 4 chữ số `AwayFromZero` **chỉ để hiển thị** · (b) `NULL` khi kỳ có > 1 đơn giá · (c) bỏ cột khỏi bảng kỳ? | DEC (kế toán duyệt lô) | **Closed — `D-569`** (TẠM CHỐT DEC): **(a)** — một giá ⇒ chép nguyên; > 1 giá ⇒ `decimal.Round(CostAmount_kỳ / Σ Quantity, 4, AwayFromZero)` ở hàm thuần C#, không `IRoundingPolicy`; có dòng `CostMissing` ⇒ `NULL` + cờ; `Σ Quantity = 0` ⇒ đơn giá dòng muộn nhất + `Warning`; cấm làm đầu vào tính tiền — §5.2.4, §6.3, TC-56…TC-62 | — |
| **REP-002-Q17** | `GrossProfitAmount` (`numeric(18,2)?`, `D-566` (2)) **giữ ở đâu**: (a) **không lưu** — hàm thuần ở `GetGrossMarginAsync` tính lúc đọc từ các cột cộng được đã lưu (`Revenue`/`LineAmount`, `CostAmount`, phí) ở mức có đủ phí (kỳ/đơn) · (b) cột trên `RptGrossMarginSnapshot` theo SKU — cần quy tắc **phân bổ** phí sàn/phí ship cấp đơn về SKU (chưa có) + CHECK `CostMissing = false OR GrossProfitAmount IS NULL` · (c) bảng/tầng khác? | DEC (kế toán duyệt lô) | **Closed — `D-570`** (TẠM CHỐT DEC): **(a)** — không lưu ở bảng `Rpt*` nào; hàm thuần ở `GetGrossMarginAsync` tính ở cấp kỳ/điểm ngày–tháng (không lọc `Sku`); phí lưu thành tổng cộng được trên `RptAggDailySales` (3 cột nullable, cùng job/ô với doanh thu, `NULL` = ô cũ ⇒ fail-closed); cấp SKU `GrossProfitAmount = null` + `OrderLevelFeesNotAllocated`, có `LineGrossMarginAmount` + cầu nối; cấm phân bổ/trừ `0` phí — §0.1 D13, §5.1, §5.2.1, §5.2.4, §6.1, §6.3, BR-001…004/006/009/017, §11, TC-68…TC-77 | — |
| **REP-002-Q18** | Ô read-model có **trước** migration `WP-32` thuộc kỳ `DaChot` (ô phí `NULL`, fact `CostMissing = true` mặc định) chỉ sửa được bằng `POST /aggregate` — bị `Reports:0011`: (a) chấp nhận "kỳ chốt trước `WP-32` không có lãi gộp" + cờ đọc riêng · (b) quy trình mở lại kỳ + rebuild? | DEC (kế toán duyệt lô) | **Closed — `D-571`** (TẠM CHỐT DEC): **(a)** — không đường sửa trong `WP-32`, giữ cổng `0011`; cờ đọc `ReadModelBeforeGrossMargin` (tính lúc đọc, 0 cột), thu hẹp `FeesNotAggregated` về kỳ mở, `CostMissing` chỉ từ fact ở ô phí khác `NULL`; mở lại kỳ + rebuild chỉ ghi là hệ quả (doanh thu kỳ có thể đổi) — §0.1 D5, §5.2.1, §6.1, §6.3, §10, §11, §12, BR-002, TC-79 | — |

> 📌 **Nợ / ảnh hưởng tài liệu khác (lô ký `D-561` A — người + kế toán ký một lần):** `D-567` (5) yêu cầu `docs/features/shipping/shp-002-webhook-trang-thai-van-don.md`
> (đã duyệt — `docs/bien-ban-duyet-gd3-2-2026-12-16.md`) thêm cột `ShpShipments.ProviderDeliveredAtUtc timestamptz NULL` ở §5.2 (ghi cùng cửa `XacNhanDoiSoat`, chỉ đích `Delivered`),
> port đọc ở §7 (trả `ProviderDeliveredAtUtc ?? ConfirmedAtUtc`) và bất biến **mốc giao ≤ `ConfirmedAtUtc`**; giữ nguyên nghĩa `ShipmentDeliveredEto.DeliveredAtUtc`.
> **Đã sửa** ở `SHP-002` v0.4.23 (26/12/2026, `W32-1`), **đã ký lại** ([biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md), `D-610`).
> `rep-001` v0.7 (BR-012, `D-695`, `D-696`) đã ký cùng biên bản.
>
> 📌 **Sáu câu đã chốt** ([biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md); câu hỏi gốc: [`docs/inbox/REP-002-cho-nguoi-ky.md`](../../inbox/REP-002-cho-nguoi-ky.md)):
> `D-684` ⇒ (a) `D-697` · `D-685` ⇒ (a) `D-698` · `D-687` ⇒ (a) `D-699` · `D-690` ⇒ (b) `D-700` · `D-693` ⇒ (A) phát hành lãi gộp kèm cảnh báo "chưa có số phí", `D-701` · `D-694` ⇒ (a) mở một WP nối "đơn → vận đơn" ở GĐ3, `D-702`.
> **Còn mở:** mốc ghi nhận doanh thu của đơn không có vận đơn, kế toán chọn trước khi bật cờ ở production (`D-698`); số và thứ tự của WP "đơn → vận đơn", người chọn (`D-702`); bước "vào ô doanh thu đúng ngày giao" trong điều kiện bật cờ kiểm ở môi trường nào, chờ người (`D-703`, chỉ chặn bật cờ ở production).

### 15.2 Giả định

| # | Giả định | Nếu SAI |
|---|---|---|
| 1 | `REP-001` có 8 bảng `Rpt*` + job + watermark (đã có code) | `REP-002` phải tự dựng hạ tầng ⇒ trùng lặp |
| 2 | Mỗi chứng từ nguồn có `Sku` trên dòng | Dòng fact không có SKU ⇒ `AnhXaNguonBanHang`/`TuSuKien` **ném** (`FactSalesLine.cs:93-97`) ⇒ cả lượt (job, `POST /aggregate`) hoặc cả cửa sổ ngày (rebuild) không commit |
| 3 | `VatAmount`/`TaxAmount` trên chứng từ là số đã chốt đúng | Báo cáo vẫn khớp chứng từ nhưng **cả hai** cùng sai ⇒ phải kiểm ở `SAL-002` |
| 4 | Giá vốn (khi có) tra được theo khoảng hiệu lực cho mọi SKU đã bán | Dòng không tra được ⇒ `NULL` + `CostMissing` ⇒ lãi gộp khuyết nhiều |
| 5 | UNIQUE index tồn tại ở DB | Redis chết ⇒ dòng trùng ⇒ **cộng đôi doanh thu** |
| 6 | `AbortOnConnectFail = false` đã đặt | Redis chết ⇒ app không start thay vì chỉ mất khoá |
| 7 | Múi giờ nghiệp vụ UTC+7 và `BusinessDate` đã quy đổi | Đơn 23:59 rơi sang ngày hôm sau ⇒ báo cáo ngày lệch |

### 15.3 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.1 | 15/10/2026 | *(điền)* | Bản nháp đầu — lập từ code thật; xác nhận **giá vốn** và **snapshot thuế suất** chưa có; chốt công thức chỉ tiêu + `NULL`+cờ (D5) + từ chối xuất (D6); 9 câu hỏi mở |
| v0.2 | 24/11/2026 | *(điền)* | **Đối chiếu mô hình Nhanh (WP-14)**: sửa toàn bộ theo as-built `WP-08` — 8 bảng `Rpt*`, route `/api/v1/reports/revenue`, DTO `BaoCaoDoanhThuDto`, `numeric(18,2)`/`numeric(18,3)`, mã lỗi `eCommerce:Reports:*`, quyền `eCommerce.Reports`; bỏ chiều kênh/shop (không có), bỏ `ProductVariantId` (D-07), bỏ job đối chiếu/sự kiện ETO (D-47); đóng Q1/Q3/Q5/Q6/Q8 theo as-built + `D-171`; thêm Q10 (thời điểm ghi nhận, `D-114` P4), Q11 (xuất có audit), Q12 (orders-summary đọc bảng nguồn) |
| v0.3 | 24/11/2026 | *(điền)* | **Áp kết quả decider N57** (`D-114` P2–P4, `D-48`, `D-03`/`D-36`, `D-172`, `D-175`): Q2 = Wavg **di động** + giá vốn **snapshot**; Q4 = **không** trừ VAT lần nữa; Q7 = phí sàn **dự kiến** có cấn trừ + `SettlementPending`; Q9 = nhãn *tạm tính* suy ra + `asOfUtc` (plan); Q10 = ghi nhận khi giao **đã đối soát** (mọi đơn giao vận), thêm BR-REP-002-017; Q11 = CSV FE, audit thuộc `ACC-001`; Q12 = chấp nhận ngoại lệ (D-175). Thêm TC-36…TC-43, cập nhật TC-02/07/08/16/17/18/20/25 |
| v0.4 | 24/11/2026 | *(điền)* | **Vòng sửa DOCREV vòng 2 (N58) — 5 P2**: §4.3 nhãn PRC "đã có bảng đọc"; BR-001/TC-02 allow-list **hai** mục (job `TongHopBaoCaoService` + `GetTongQuanDonHangAsync`); chốt **chỗ chụp giá vốn** = `RptFactSalesLines.CostUnitAmount`/`CostMissing` (căn cứ `D-114` P2); `SAL-002` **đã có code** (chỉ thiếu snapshot thuế suất trên `OrderLine`); BR-018 thu hẹp "**tại thời điểm tổng hợp**" + thêm TC-44 (huỷ muộn ⇒ backfill ngày đó) |
| v0.5 | 19/12/2026 | BA (N269, `T-32`) | **Đối chiếu as-built `WP-17` + `WP-26`**: giá vốn **đã có** cửa ghi + duyệt + động cơ (mặc định tắt) + port `ICostPriceLookup` (chỉ dòng đã duyệt) — sửa §0/§4.3/§5.2/§6.3/§7.2/§11/§14.4; chốt kỳ `RepPeriodClose` + cổng `0011` thành as-built ở §3.1/§12; mã kế hoạch dời `0010–0012` → `0018–0020` (va `WP-26`); cập nhật số dòng code; thêm TC-45, Q13–Q15. **Không** đổi công thức tiền/làm tròn |
| v0.6 | 19/12/2026 | BA (N269, `T-32`) | **Áp `D-566`/`D-567`/`D-568`** (DEC tạm chốt): Q13 Closed — `CostUnitAmount` `numeric(18,4)` chép nguyên, làm tròn một lần ở tiền giá vốn dòng qua `IRoundingPolicy` (§0.1 D9, §5.2.2, §5.2.4, §6.3, BR-005, §11); Q14 Closed — mốc giao đã kẹp, rơi về `ConfirmedAtUtc`, kỳ `DaChot` ⇒ ngày xác nhận, job nhặt theo `ConfirmedAtUtc` (§4.2, §5.2.1, §7.2, BR-017, §11, §12, TC-42 mở rộng 8 ca); Q15 Closed — quyền `eCommerce.Reports.GrossMargin` (§1, §6.1, §6.2, §9, §10, BR-016). Thêm TC-46…TC-55, Q16 (đơn giá kỳ khi nhiều giá), nợ `SHP-002` cho lô ký `D-561` A |
| v0.7 | 19/12/2026 | BA (N269, `T-32`) | **Áp `D-569`** (DEC tạm chốt): Q16 Closed — `RptGrossMarginSnapshot.CostUnitAmount` của kỳ: một giá chép nguyên, > 1 giá `decimal.Round(CostAmount_kỳ / Σ Quantity, 4, AwayFromZero)` ở hàm thuần, thiếu giá vốn ⇒ `NULL` + cờ, `Σ Quantity = 0` ⇒ dòng muộn nhất + `Warning`, chỉ hiển thị (§5.2.4, §6.3 thêm hàng, §14.4, §15.1). Thêm TC-56…TC-62; BR-002/BR-005 thêm TC vào cột Test. **Không** đổi phần `D-566`/`D-567`/`D-568`, **không** sửa `SHP-002` |
| v0.8 | 19/12/2026 | BA (N269, `T-32`) | **Sửa DOCREV vòng 5 (1 P1 + 2 P2 + 10 P3):** guard loại tiền khi chụp giá vốn — `CurrencyCode` khác VND/`null` ⇒ `NULL` + `CostMissing` + `Warning`, không quy đổi (`D-177` (6), `D-324` (3); §5.2.2, §6.3, §12, §13, BR-002, TC-63); vị trí fact `DonHang` tất định — dòng đã có fact ở ô `DaChot` giữ nguyên (§4.2, BR-017, §12, TC-42 ⑨); `RptGrossMarginSnapshot` thêm `CostAmount`/`CostMissing` + 2 CHECK + UNIQUE `NULLS NOT DISTINCT` (§5.1, §5.2.4, TC-64, TC-65), mở **Q17** (nơi giữ `GrossProfitAmount`); P3: cạnh `EXT` → `P1`, bỏ INDEX 2 cột, `KeyPrefix` `:249,264`, `Shipment.cs:37-41`, `Currency.DecimalDigits`, ngoại lệ D4/BR-004, AC §14.3, TC-35 phủ `D-172`, thêm TC-66/TC-67 (NFR-003/009). 67 TC |
| v0.9 | 19/12/2026 | BA (N269, `T-32`) | **Áp `D-570`** (DEC tạm chốt): Q17 Closed — `GrossProfitAmount` **không lưu**, hàm thuần lúc đọc ở cấp kỳ/điểm (§5.2.4, §6.3); 3 cột phí nullable trên `RptAggDailySales` + nghĩa `NULL`/`0` (§5.1, §5.2.1, §11 expand-only); §6.1 `GrossMarginReportDto` (kỳ/điểm/hàng SKU/cầu nối, cờ `OrderLevelFeesNotAllocated`, `FeesNotAggregated`, `LineGrossMarginAmount`); §0.1 D13 sửa chữ; BR-001…004/006/009/017; thêm TC-68…TC-77 (77 TC); §14.4 tick Q17. **Không** đổi phần `D-566`…`D-569`, **không** sửa `SHP-002` |
| v0.10 | 19/12/2026 | BA (N270, `T-32`) | **Sửa DOCREV vòng 6 (1 P1 + 2 P2 + 6 P3) + áp `D-571`:** P1 — `CostMissing` thêm `NOT NULL DEFAULT true` (dòng cũ = chưa chụp giá vốn, không backfill; `be` sửa `defaultValue: true`, không `HasDefaultValue(true)` thiếu sentinel) — §5.2.2, §11, TC-78; P2 — tính lại ô `(D, DonHang)` nạp mọi dòng xếp vào D (hợp truy vấn mốc giao/`ConfirmedAtUtc` ∈ `[D, D+1)`) — §4.2, §7.2, BR-017, TC-42 ⑩; P2 — `D-571` (Q18 Closed): cờ `ReadModelBeforeGrossMargin`, `FeesNotAggregated` thu hẹp về kỳ mở, `CostMissing` chỉ từ ô phí khác `NULL` — §0.1 D5, §5.2.1, §6.1, §6.3, §10, §11, §12, BR-002, TC-79; P3 — `CostPrice.cs:103-112`, làm tròn một lần lúc đọc (§6.1/§6.3, TC-50), điều kiện `CauNoi` (TC-70), bỏ `ChannelFeeSettledAmount` khỏi BR-002/§6.3/TC-40, TC-41 chờ `REC-002`, TC-22. 79 TC |
| v0.11 | 19/12/2026 | BA (N270, `T-32`) | **Sửa DOCREV vòng 7 (1 P1 + 3 P3):** P1 — dòng `DonHang` đã có fact ở ô **mở** D′ ≠ D (dữ liệu `WP-08` theo `CreationTime`; mở lại kỳ + rebuild) ⇒ D′ bị chạm, bao đóng ô S ghi trong **một** UoW (cổng `0011` → xoá → chèn, ngày tăng dần), không `23505`/đếm đôi — §4.2, §7.2 (truy vấn thứ ba theo `OrderId`), BR-017, §11 (chuyển đổi `WP-08`: tính lại tự động + một lượt rebuild runbook), §12 (2 dòng + chiến lược transaction as-built), TC-42 ⑪; P3 — `LineGrossMarginAmount` `null` khi `CostAmount` `null`, `GetDataQualityAsync` không đếm fact ô phí `NULL` (§6.1, §12, TC-79); TC-71 ghi kỳ mở/`DaMoLai`. 79 TC. **Bản người + kế toán ký 22/12/2026** |
| v0.12 | 26/12/2026 | BA (N311, WP-32 `W32-1`) | **Chờ người ký lại ở `W32-n`.** **(A) Đổi nội dung đã ký:** ① `D-686` — job đọc lại 3 ngày cho cả hai nguồn, nhịp 5 phút, `asOfUtc`/`isStale` chuyển từ WP `REP-001` vào `WP-32` (§0, §1, §4.2, §6.1, §6.2, §10, §12, §14.3, TC-07, TC-35, TC-43); BR-018/TC-44: huỷ trong khoảng đọc lại thì tự sửa. ② `D-689` — `BatBuocCoGiaVon` ở đường xem mặc định `true` → `false`; `HangSku` phân trang + `TongSoSku`; thêm route `data-quality` (§0.1 D6, §1 E7, §6.1, §6.2, §6.4, §12). ③ Bỏ `warnings[]` khỏi BR-002/§12, vì DTO chỉ mang cờ. **(B) Bổ sung chỗ thiếu, không đổi công thức tiền:** `D-683` — cả hai ngày đích `DaChot` ⇒ `0011`, giữ fact cũ (§4.2, BR-017, §12); `D-572` (3) — khoá giao dịch kỳ chốt và ghi `DonHang` (§4.2, §8.2, §12); xoá đúng nguồn (§4.2); ghi lại ô giữ giá vốn đã chụp (§5.2.2); `D-688` — port giá vốn chưa resolve được trong Host (§7.2, §14.4). **(C) Sửa chữ:** DOCREV vòng 8 P3 #4 (§6.3), #5 (§12, §15.2); số dòng code trích. Thêm TC-80…TC-89 (89 TC). **Chưa đổi**, chờ người: `D-684`, `D-685`, `D-687`, `D-690` |
| v0.13 | 26/12/2026 | BA (N311, WP-32 `W32-1`) | **Chờ người ký cùng v0.12 ở `W32-n`.** Chỉ bổ sung, không đổi công thức lãi gộp: `D-691` — hai cột phí làm tròn một lần ở tổng ô (§5.2.1, §6.3, BR-005, TC-90); `D-692` — thêm `ShippingFeeMissingCount`, `ChannelFeeMissingCount`, `OrderDocumentCount`, CHECK năm cột phí và nhãn cảnh báo (§0.1 D13, §5.1, §5.2.1, §6.1, §6.3, BR-002, §10, §11, TC-91, TC-92); `REP-002-arch` §12 V17 — job lặp tenant, khoá tổng hợp theo tenant, backfill ngày cũ không đổi `LastRunAtUtc` (§4.2, §5.2.3, §6.2, §8.1, §8.2, TC-93, TC-94). 94 TC. Câu chờ người thêm `D-693`, `D-694` |
| v0.14 | 26/12/2026 | BA (N311, WP-32 `W32-1`) | **Chờ người ký cùng v0.12, v0.13 ở `W32-n`.** Sửa DOCREV vòng 9, không đổi công thức tiền: #1 — ngày `DaChot` nhờ đọc lại chỉ bỏ ô, đơn `DonHang` vẫn qua hàm xếp ngày (§1 E8, §4.2, §12, TC-83 (b)); #2 — mốc chỉ tiến khi khoảng của lượt liền với mốc (§4.2, §5.2.3, BR-006, TC-94); #3 — §12 thêm ngoại lệ "đã có fact ở ngày `DaChot`", TC-83 (d); #4 — bước nhặt vận đơn không lọc đơn huỷ (§4.2, TC-44 ③); #5 — `asOfUtc` lấy từ hai dòng mốc `BanLe`, `DonHang` (§6.2); #8 — năm cột phí (BR-017, §14.4). Hai số đếm phí cùng tập đơn với `DocumentCount` (§5.2.1, §6.3), TC-91 ⑧ ⑨. 94 TC |
| v0.15 | 26/12/2026 | BA (N311, WP-32 `W32-1`) | **Chờ người ký cùng v0.12–v0.14 ở `W32-n`.** Không đổi công thức tiền. `D-695`, `D-696`: §11 nói rõ khi nào chốt kỳ bị `0014`, cách dòng lệch được đóng và cách gọi đối chiếu; §8.2 thêm khoá đối chiếu; thêm TC-95, TC-96; quy tắc nằm ở `rep-001` BR-012 (v0.7). TC-89: chỉ đếm log bỏ ô (docreview `REP-002-arch` #11). 96 TC |
| v0.16 | 26/12/2026 | BA (N312, WP-32 `W32-n`) | **Chép câu trả lời của người** (biên bản 26/12/2026) theo đúng chữ của bản hỏi. `D-697`: bỏ điều kiện trạng thái giao hàng trên đơn (§4.2, BR-017, TC-97). `D-698`: đơn không có vận đơn chưa ghi doanh thu, có đếm (BR-017, TC-98). `D-699`: hoãn `RptGrossMarginSnapshot` khỏi `WP-32` (§0, §0.1 D4, §4.3, §5.1, §5.2.4, §6.3, BR-002/004/005/006, §11, §14.1, §14.3). `D-700`: cờ `Reporting:DonHangTheoMocGiao` (§11, TC-99). `D-701`, `D-702`: chỉ đổi trạng thái câu hỏi (§15.1). **Làm rõ thêm, giữ nguyên chữ đã ký:** luật mốc giao, chuyển đổi fact và rebuild áp khi cờ bật (`D-700`; §5.2.1, BR-017, §11, §12); cách đếm đơn không có vận đơn (BR-017, TC-98 ②); `D-704`: TC-78 nhận phần kiểm CHECK trên fact, TC-16 hoãn phần snapshot kỳ (§14.1, §14.3); nguồn đọc của lãi gộp (§5.2.4); còn mở `D-703` (§11, §15.1). Cập nhật trạng thái ký (§11, §14.4, §15.1). Không đổi công thức tiền. 99 TC |
| v0.17 | 26/12/2026 | BA (N312, WP-32) | **Sửa DOCREV vòng 10 (2 P2 + 5 P3), giữ nguyên chữ đã ký.** #1 — `D-705` (TẠM CHỐT): cờ tắt thì chốt kỳ bị `0021` (§6.4, §11, TC-99 ⑥–⑪; `rep-001` v0.8). #2 — cờ chỉ đổi đơn nào được tính, ngày nào và hai `Warning`; nhánh (i), (ii), bao đóng S, khoá, xoá đúng nguồn, năm cột phí áp ở cả hai trạng thái; lùi = tắt cờ + rebuild (§4.2, BR-017, §11, TC-99 ⑤). #3 — §4.2, BR-018, §11 nhắc cờ. #4 — một hàm chọn `DinhNghiaTien` cho ba chỗ (§11, TC-99 ①②). #5 — số đếm gồm cả đơn ở ô không ghi lại (BR-017, TC-97 ①). #6 — TC-98 ③. #7 — thêm dòng DoD (§14.3). Không đổi công thức tiền. 99 TC |
| v0.18 | 27/12/2026 | BA (N314, WP-32) | **Chép quyết định trước lát 2d2, giữ nguyên chữ đã ký.** `D-706` (TẠM CHỐT): nguyên văn `DinhNghiaTien` theo cờ (§6.2, §11, TC-99 ① ②). `D-697`, `D-698`: làm rõ số đếm bằng 0 vẫn log, cờ tắt thì không log (BR-017, TC-97 ①, TC-98 ②, TC-99 ①); gợi ý "0 thì không log" của DOCREV vòng 10 #5 không áp dụng. Thêm hai `Warning` vào bảng log (§13). Không đổi công thức tiền. 99 TC |
| v0.19 | 27/12/2026 | BA (N314, WP-32) | **Chép ba quyết định TẠM CHỐT sau DOCREV vòng 11, giữ nguyên chữ đã ký.** `D-707`: cờ tắt, ngày tạo thuộc kỳ đã chốt, fact ở ngày mở thì giữ ở ngày fact, không `0011` (BR-017, §12, §13, TC-99 ⑫ ⑬ ⑭). `D-708`: thay hai câu `DinhNghiaTien` theo cờ (§6.2, §11, TC-99 ① ②). `D-709`: chưa có mốc thì khoảng kết thúc trước hôm nay − 30 không đặt mốc (§4.2, TC-94 (d)). Vòng 11 #4: rebuild log mỗi ngày một dòng (§13). Không đổi công thức tiền. 99 TC |
| v0.20 | 27/12/2026 | BA (N315, WP-32) | **Khớp code lát 2d2b, 2g, giữ nguyên chữ đã ký.** Một trong hai nguồn `BanLe`/`DonHang` chưa có lượt nào ⇒ `asOfUtc` và `isStale` `null` (§6.2). `Reporting.NhipJobPhut` nhận 1–1440, còn lại ⇒ 5 (§1); biến `Reporting__NhipJobPhut` không còn được đọc (§11). `D-710` (TẠM CHỐT): chưa có mốc mà kỳ gần đây đã chốt thì vẫn `0011`, kèm cách gỡ (§4.2). Thêm mục "Trạng thái triển khai" ở cuối tệp. Không đổi công thức tiền, không đổi ca test. 99 TC |
| v0.21 | 28/12/2026 | BA (N316, WP-32) | **Trước code. Có đổi chữ đã ký ở v0.15:** khoảng tự động và luật mốc (§4.2), TC-94 (b), theo `D-711` ⇒ chờ người xác nhận cùng gói `rep-001` v0.9 ở `W32-n`. `D-711` (TẠM CHỐT): lượt tự động luôn gồm ngày của mốc, mốc chỉ tiến khi khoảng phủ cả ngày đó (§4.2, §14.3, TC-88 (c) (d), TC-89, TC-94 (b)); mở lại kỳ thì phải rebuild `DoanhThu` từ ngày đầu của kỳ (§4.2). `D-713` (TẠM CHỐT): gọi tay chỉ gửi `denNgay` thì không đẩy mốc (§4.2, TC-94 (e)). `D-712`: §6.4 dẫn sang `rep-001`. DOCREV vòng 12: #2 (§4.2, `0021`), #5 (§11), #6 (TC-43), #8 (§13, tên trường log theo code). Không đổi công thức tiền. 99 TC |
| v0.22 | 28/12/2026 | BA (N316, WP-32) | **Có đổi chữ đã ký: BR-013 thêm ngoại lệ cho phản hồi lãi gộp, §6.1 sửa nghĩa `TongSoSku` ⇒ chờ người xác nhận cùng gói `rep-001` v0.9 ở `W32-n`.** `D-714` (TẠM CHỐT): lọc `Sku` chỉ thu hẹp bảng hàng, `0018` xét cả phạm vi, thêm `TuNgay`/`DenNgay`/`DaTongHop` (§6.1), nhãn khi lọc SKU (§10), thêm TC-100. TC-02, BR-001: allow-list gồm bộ nạp đơn `BoNapDon.cs` của job. Khớp code `1274be22`, `7d64970c`, `957f3d94` (§0, §4.2, §6.1, §6.2, §13, "Trạng thái triển khai"). Không đổi công thức tiền. 100 TC |
| v0.23 | 28/12/2026 | BA (N318, WP-32 `W32-4`) | **Sau review, khớp code đã commit. Có đổi chữ đã ký ⇒ chờ người xác nhận cùng gói v0.21, v0.22:** §5.2.2 (`D-717` (3), TẠM CHỐT): giá vốn duyệt muộn chỉ vào khi ô của ngày đó được tính lại; §4.2: ngoại lệ của bao đóng S ở ngày được yêu cầu, kéo đúng một bước (`b5abffda`); §10: khoảng chưa tổng hợp thì không dựng bảng doanh thu, biểu đồ rỗng, CSV khoá (`6a44893b`), câu hướng dẫn hiện cho mọi người thay cho "nếu có quyền". Bỏ nhãn "kế hoạch" ở phần lãi gộp đã có code (§0, §6.1–§6.4, §9, §10, "Trạng thái triển khai"). DOCREV vòng 14: #1, #2, #3. TC-84 thêm ca ③ ④ (`D-717`). Không đổi công thức tiền. 100 TC |
| v0.24 | 28/12/2026 | BA (N320, WP-32 `W32-5`) | **Chỉ đổi nhãn trạng thái và chữ tả tiến độ** (review `REP-002` vòng 2, P3 #4), đối chiếu với code và test đã commit tới `a482991e`: §0–§5, §7, §8, §11–§15.1, "Trạng thái triển khai". Đếm lại bảng TC (✅ 71 · 🔶 6 · ⬜ 23). **Không** đổi BR, công thức tiền, hợp đồng API, kỳ vọng của ca test; không thêm chữ cần ký. 100 TC |

---

## Đối chiếu mô hình Nhanh (24/11/2026 · bổ sung 19/12/2026, 26/12/2026)

Đối chiếu bằng **`mcp__codegraph__codegraph_explore`** + `Read` trên `modules/Reporting/**`, `src/eCommerce.HttpApi/Controllers/ReportsController.cs`,
`src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs`, `apps/admin-web/lib/report.ts`.

**Nguồn (truy vấn đồ thị, 24/11/2026):**

- `graph: mcp__codegraph__codegraph_explore "Reporting ReportAppService ReportsController ReportingOptions ReportingDtos DinhNghiaTien FactSalesLine revenue report Rpt"` → 42 ký hiệu / 7 tệp; `ReportAppService`, `IReportAppService`, `ReportingOptions`, `RptFactSalesLine`.
- `graph: mcp__codegraph__codegraph_explore "BaoCaoDoanhThuDto DiemDoanhThuDto DoanhThuInput DinhNghiaTien GetDoanhThuAsync TaoDiem ReportingDtos"` → `DinhNghiaTien` tại `ReportingDtos.cs:67`; `GetDoanhThuAsync` `ReportAppService.cs:56`; `TaoDiem` `:265`.
- `graph: mcp__codegraph__codegraph_explore "ReportingErrorCodes NguonBaoCao TongHopBaoCaoService KhoangTongHop RptWatermark RptFactSalesLine cost price GrossProfit"` → `GrossProfit` **không có** trong chỉ mục; `NguonBaoCao` 3 giá trị; `ReportingErrorCodes` 9 mã.
- `graph: mcp__codegraph__codegraph_explore "GetTongQuanDonHangAsync AnhXaNguonBanHang TuDonHang TuHoaDonBanLe TongHopDoanhThu TinhDoanhThuChungTu"` → `TongHopBaoCaoService.cs:255-259` lọc `Completed`/`!IsCancelled`; `AnhXaNguonBanHang.cs:108-120` thành tiền dòng.
- `graph: mcp__codegraph__codegraph_explore "ReportingDtos.cs BaoCaoDoanhThuDto DiemDoanhThuDto DoanhThuInput TongQuanDonHangDto"` → `BaoCaoDoanhThuDto` tại `ReportingDtos.cs:44-70` chỉ có `DaTongHop`/`NgayTongHopMoiNhat` (`DateOnly?`) — **không** có `asOfUtc`; xác nhận Q9 là kế hoạch.
- `graph: mcp__codegraph__codegraph_explore "Order ChannelFeeAmount ShippingCostAmount FulfillmentStatus DeliveredAtUtc Shipment Reconciliation ConfirmedAtUtc"` → `Order.ChannelFeeAmount` (`Order.cs:167`), `OrderLine.LineTotal` gồm `TaxAmount` (`Order.cs:840`); `ShippingCostAmount`/`DeliveredAtUtc` **chưa có** trong chỉ mục (kế hoạch GĐ3).
- `graph: mcp__codegraph__codegraph_explore "CostPrice CostPriceAppService PrcCostPrices PricingDbContextModelCreatingExtensions PricingApplicationModule eCommerce.Pricing.Domain"` → **có** `CostPrice` (`modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs:36`) map `PrcCostPrices`, `CostPriceAppService` (`CostPriceAppService.cs:24-82`), `CostPriceTests`; 4 project `eCommerce.slnx:71-75`.
- `graph: mcp__codegraph__codegraph_explore "Order ShippingFeeActual ShippingFeeCustomer ChannelFeeAmount LineTotal TaxAmount OrderLine"` → `ShippingFeeActual` (`Order.cs:127` — phí **thực trả HVC**), `ShippingFeeCustomer` (`Order.cs:124` — phí báo khách), `LineTotal` (`Order.cs:840`); `ShippingCostAmount` **không tồn tại**.
- `graph: mcp__codegraph__codegraph_explore "RptFactSalesLine FactSalesLine ConfigureReporting ReportingDbContextModelCreatingExtensions RptAggDailySales CostUnitAmount CostMissing"` → `RptFactSalesLine` (`FactSalesLine.cs:17-61`) **không** có `CostUnitAmount`/`CostMissing`; mapping fact `ReportingDbContextModelCreatingExtensions.cs:78-120`.
- `graph: mcp__codegraph__codegraph_explore "TinhNgayAsync TongHopBaoCaoService donHang dongDonHang Where IsCancelled Status Completed"` → job lọc `Completed`/`!IsCancelled` tại `TongHopBaoCaoService.cs:255-259`, inject `IRepository<Order>`/`<OrderLine>` tại `:70-71`; `KhoangTongHop.XacDinh:37` chạy **mốc + 1** (`:62-64`), lần đầu lùi **30** ngày (`:28,58-61`).
- `graph: mcp__codegraph__codegraph_explore "CheckoutAppService TinhVaGiuChoAsync CheckoutDtos TaxRate TaxClassificationId CheckoutApplication SAL-002"` → `CheckoutAppService.cs:39` (class), `TinhVaGiuChoAsync:59`; `DongCheckoutDto.TaxRate` (`CheckoutDtos.cs:18`); `OrderLine` chỉ có `TaxAmount` (`Order.cs:838`) — **chưa** có `TaxRate`.

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật / kế hoạch |
|---|---|---|---|
| — (code) | §0: module/bảng `Rep*` **chưa có**; viết mới hoàn toàn | §0/§5: module + **8 bảng `Rpt*`** + job + API **đã có** (`WP-08`); doanh thu ✅, lãi gộp ⬜ | `eCommerceDbContext.cs:260-274`; `20261104033300_Wp08_BaoCao_Reporting` |
| D-47 | §5: `RepSalesDailyFact` grain (ngày, kênh, SKU), upsert `AppliedVersion` | §5: `RptFactSalesLines` grain **dòng chứng từ**, **thay thế theo `(ngày, nguồn)`**; doanh thu = Σ dòng − chiết khấu; VAT tách | `TongHopDoanhThu.cs:72-100`; `TongHopBaoCaoService.cs:107-140,229-242` |
| D-47 | §7.2: tiêu thụ 8 ETO (`OrderPlaced`, `OrderStatusChanged`, …) | §7.2: **không tiêu thụ ETO**; job đọc thẳng `RetailBill`/`Order` theo cửa sổ ngày | `TongHopBaoCaoService.cs:248-327` |
| D-18/D-42 | §7.2: nguồn chỉ có `Order` | §7.2: POS `RetailBill` (`Completed`) là nguồn `BanLe` | `AnhXaNguonBanHang.cs:29-65` |
| D-07 | §5.1/§5.2.1: cột `ProductVariantId` | §5.2.2: khoá theo `Sku`; không dùng `ProductVariantId` | `FactSalesLine.cs:43`; `D-07` |
| D-27/D-31 | §5.2.1/§5.2.2: `Quantity` kiểu `int`; tồn "một số" | §5.2.1/§5.2.2: `numeric(18,3)`; tiền `numeric(18,2)` | `ReportingDbContextModelCreatingExtensions.cs:102-107` |
| D-08/D-48 | §5.2.1: fact theo kênh/shop, `OrderLine.LineTotal` gồm thuế | §5.3: chỉ chiều `Nguon`; thành tiền dòng **trừ** VAT, không dùng `LineTotal` | `AnhXaNguonBanHang.cs:108-120`; `DongBanHang.cs:13-27` |
| D-172 | §1/§4.1: làm mới khi mở + `IsStale` 900 s; nhịp 5 phút | §1/§4.1: as-built **chỉ đọc**, `DaTongHop`/`NgayTongHopMoiNhat`; nhịp code **15**, mục tiêu 5/900 s | `ReportingOptions.cs:17-18`; `ReportAppService.cs:56-106` |
| D-171 | §5.2.3: `EXCLUDE` "chưa chạy thử" | §5.2.4: kỹ thuật `btree_gist` **đã chạy thật** PG17 (96/96); **chưa** áp cho `RptGrossMarginSnapshot` ⇒ 4 ca trước migration | `D-171`; `PostgreSqlSchemaTests.cs:824-868` |
| D-173 | §0: "đối soát COD thuộc REC-003" (không nói read-model) | §0: read-model doanh thu **không** có cột COD; báo cáo COD dùng số đã đối soát + cờ | `D-173` |
| D-174 | (không có §) | §5.2.2: `OccurredAtUtc` đủ để gộp giờ lúc đọc; **không** bảng fact giờ | `FactSalesLine.cs:60-61` |
| D-03 | §0 từng thiết kế sổ cái kép/xuất kế toán | §0/§11: GĐ3 = doanh thu + file; xuất kế toán thuộc `ACC-001`; CSV FE không phải chứng từ | `D-03`; `apps/admin-web/lib/report.ts:81` |
| D-45 | — | **Không lệch**: `REP-002` không ghi điểm/công nợ; chỉ đọc read-model | `ReportAppService.cs` |
| — (Q) | §15 Q1/Q3/Q5/Q6/Q8 `mở` | Đóng Q1 (as-built `Rpt*`), Q3 (`eCommerce:Reports:*`), Q5 (`D-171`), Q6 (test không đếm cứng), Q8 (không job đối chiếu) | `MetricsTests.cs:61-74`; `ReportingErrorCodes.cs:11-38` |
| D-114 P2 | §15 Q2 `mở`; §5.2.4 `CostingMethod` **chưa chốt** | §15 Q2 Closed; §5.2.4/§6.3: Wavg **di động** + giá vốn **snapshot** tại lúc bán; enum cuối dải, không nhánh FIFO | kế hoạch `PRC-001`/`PRC-002` |
| D-48 / D-114 P3 | §6.3 cảnh báo *nguy cơ trừ VAT hai lần*; §15 Q4 `mở` | §6.3: `GrossProfitAmount = RevenueNet − CostAmount − ChannelFeeAmount − ShippingFeeActual` (không số hạng VAT); Q4 Closed | `AnhXaNguonBanHang.cs:108-120`; `ReportingDtos.cs:44-70` |
| D-114 P3 | §15 Q7 `mở`; §0.1 D13 ghi `ChannelFeeSettledAmount` | §15 Q7 Closed; phí sàn **dự kiến** cấn trừ + `SettlementPending`; cột thật ở `REP-003` | `Order.cs:167` |
| D-114 P4 | §15 Q10 `mở`; nguồn fact theo `CreationTime`; chú thích "(P4 cho COD)" | §15 Q10 Closed (**mọi** đơn giao vận); BR-017: fact chỉ khi `Delivered` + `Source = Reconciliation`; ngày = `Shipment.DeliveredAtUtc` | as-built `TongHopBaoCaoService.cs:255-259`; `Shipment` **chưa có** trong `eCommerce.slnx` |
| D-114 + D-172 | §15 Q9 `mở`; §0.1 D2 *chưa có AsOfUtc/IsStale* | §15 Q9 Closed; nhãn *tạm tính* suy ra + `asOfUtc` (plan, nullable); không tách bảng/bản | `ReportingDtos.cs:44-70`; `D-172` |
| D-03 / D-36 | §15 Q11 `mở`; §3.2/§5.2.5 `RptExportRunLog` kế hoạch | §15 Q11 Closed; CSV ở FE, không endpoint/`RptExportRunLog`; audit thuộc `ACC-001` | `apps/admin-web/lib/report.ts:81` |
| D-175 | §15 Q12 `mở`; NFR-008 nhãn *nợ* | §15 Q12 Closed; ngoại lệ allow-list **đúng một** `GetTongQuanDonHangAsync` **ngoài** phạm vi; NFR-008 bỏ *nợ* | `ReportAppService.cs:32,41-42,125-135` |
| — (as-built PRC) | §0/§5.2.4/§11/§14.4: PRC-001/PRC-002 "**chưa có code**", "0 ký hiệu" | §0/§5.2.4/§11/§14.4: PRC **đã có** bảng đọc `PrcCostPrices` (chưa có cửa ghi); `REP-002` **tiêu thụ**, không dựng nguồn thứ hai; `RptGrossMarginSnapshot` chỉ là read-model | `CostPrice.cs:36`; `CostPriceAppService.cs:24-82`; `eCommerce.slnx:71-75` |
| — (as-built 0009) | §3.1/§12: `Reports:0009` là cơ chế phát hiện của job | §3.1/§12: job **bỏ qua + `Warning`** chứng từ 0 dòng; `0009` chỉ là hàng rào hàm thuần | `TongHopBaoCaoService.cs:284-287,314-317` |
| — (Money) | §0.1 D8: `Money` **chưa có** | §0.1 D8: `eCommerce.Kernel.Money.Money` **đã có**, dùng cho lãi gộp | `shared/eCommerce.Kernel/Money/Money.cs:23` |
| — (phí ship) | §6.3: trừ `ShippingCostAmount` (không tồn tại) | §6.3/§15 Q4: trừ **`Order.ShippingFeeActual`** (phí thực trả HVC) | `Order.cs:127` |
| — (BR huỷ) | §14.1 TC-30 phủ nhầm **BR-016** | Thêm **BR-REP-002-018** (chứng từ huỷ không vào doanh thu); TC-30 phủ BR-018 | `TongHopBaoCaoService.cs:255-259` |
| — (SAL-002) | §0/§11/§14.4: `SAL-002` "**chưa có code**" | §0/§11/§14.4: `SAL-002` **đã có code**; chỉ **snapshot thuế suất trên `OrderLine`** là ⬜ | `CheckoutAppService.cs:39,59`; `CheckoutDtos.cs:18`; `Order.cs:838` |
| — (chỗ chụp giá vốn) | §5.1/§5.2.4: "chụp vào fact" nhưng fact **không** có cột; ERD đặt ở bảng kỳ | §5.1/§5.2.2/§5.2.4/§6.3: `RptFactSalesLines.CostUnitAmount` + `CostMissing` là chỗ chụp; bảng kỳ chỉ dẫn xuất | `FactSalesLine.cs:47-58`; `ReportingDbContextModelCreatingExtensions.cs:78-120` |
| — (allow-list TC-02) | §8.1/TC-02: allow-list "đúng một method" | §8.1/TC-02: allow-list **hai** mục (job `TongHopBaoCaoService` + `GetTongQuanDonHangAsync`); BR-001 chỉ áp đường đọc | `TongHopBaoCaoService.cs:70-71,258-259` |
| — (huỷ muộn) | §1/§8.1: chứng từ huỷ "không bao giờ xuất hiện trong `Rpt*`" | §1/§8.1/TC-44: đúng **tại thời điểm tổng hợp**; huỷ muộn ⇒ backfill ngày đó | `KhoangTongHop.cs:28,58-72` |

### Bổ sung 19/12/2026 — as-built `WP-17` (giá vốn) + `WP-26` (vận hành read-model)

**Nguồn (truy vấn đồ thị, 19/12/2026):**

- `graph: mcp__codegraph__codegraph_explore "TinhBinhQuanGiaQuyenDiDong CostPriceSource CostEngineRun ICostPriceLookup ICostPriceAdminAppService CostPrice"` → 36 ký hiệu / 5 tệp: `ICostPriceLookup` + `ICostPriceAdminAppService` + `ICostEngineAppService` (`CostPriceContracts.cs:108-141`), `CostPriceLookupAdapter` (chỉ dòng `DaDuyet`), `CostEngineRun`, `CostPriceSource { ThuCong, DongCo }`.
- `graph: mcp__codegraph__codegraph_explore "Reporting FactSalesLine CostUnitAmount CostMissing RepPeriodClose TongHopBaoCaoService IReportFactReader"` → `CostUnitAmount`/`IReportFactReader` **không có** trong chỉ mục; `RepPeriodClose` + cổng `ChanNeuGiaoKyDaChotAsync` (`TongHopBaoCaoService.cs:464`). Xác nhận bằng `Grep` `modules/Reporting/**`: 0 kết quả `Pricing`/`CostMissing`/`ICostPriceLookup`.
- `graph: mcp__codegraph__codegraph_explore "ReportingLockKeys TongHop Rebuild PeriodClose Reconciliation RepRunLog RepPeriodStatus ChanNeuGiaoKyDaChotAsync"` → `ReportingLockKeys.cs:9-28`, `RepRunLog`, `ReportAdminAppService` (rebuild/chốt kỳ/đối chiếu).
- `graph: mcp__codegraph__codegraph_explore "Shipment DeliveredAtUtc ConfirmedAtUtc Reconciliation Source ShipmentStatus"` → `Shipment` (`ShippingHub`) có `ConfirmedAtUtc`, **không** có `DeliveredAtUtc`. `graph: mcp__gitnexus__context "RptFactSalesLine"` → 18 thuộc tính, không cột giá vốn (chỉ mục trễ 754 commit — xác nhận lại bằng `Read`).
- v0.6 — `graph: mcp__codegraph__codegraph_explore "IRoundingPolicy RoundHalfAwayFromZeroPolicy Shipment.ApplyProviderEvent ConfirmFromReconciliation eCommercePermissionDefinitionProvider Reports"` → `IRoundingPolicy` `RoundingPolicy.cs:11`, `RoundHalfAwayFromZeroPolicy` `:25` (làm tròn theo `Currency.DecimalDigits`); `mocSuKien` kẹp tại `Shipment.cs:298`; `ConfirmFromReconciliation` `:381-390` không có mốc hãng.
- v0.7 — `graph: mcp__codegraph__codegraph_explore "RptGrossMarginSnapshot GrossMargin CostAmount Reporting"` → `RptGrossMarginSnapshot`/`GrossMargin`/`CostAmount` **không có** trong chỉ mục ⇒ `D-569` là thiết kế kế hoạch, không có code để đối chiếu.
- v0.8 — `graph: mcp__codegraph__codegraph_explore "CostPriceLookupDto CurrencyCode AmountValue CostPriceLookupAdapter ToDto Currency DecimalDigits"` → `ToDto` chép `AmountValue` **và** `CurrencyCode` (`CostPriceLookupAdapter.cs:93-99`), lô thiếu ⇒ cả hai `null` (`:79`); xác nhận bằng `Grep`: `CostPriceContracts.cs:34,37`, `Currency.cs:19,22,34` (`Vnd`, `Usd`, `DecimalDigits`), `CostEngineService.cs:373-381` (động cơ từ chối khác VND), `eCommerceHttpApiHostModule.cs:249,264` (`KeyPrefix`), `Shipment.cs:37-41`.
- v0.9 — `graph: mcp__codegraph__codegraph_explore "AggDailySales RptAggDailySales ChannelFeeAmount ShippingFeeActual ConfigureReporting"` → `RptAggDailySales` (`AggDailySales.cs:19-90`) 10 thuộc tính, **0** cột phí/`GrossProfit`; CHECK `CK_RptAggDailySales_Tien_KhongAm` tại `ReportingDbContextModelCreatingExtensions.cs:172-177` ⇒ `D-570` là kế hoạch, không có code để đối chiếu.
- v0.10 — `graph: mcp__codegraph__codegraph_explore "CostPrice constructor IsNegative giá vốn 0 hợp lệ; TongHopBaoCaoService ChayAsync TinhNgayAsync DELETE RptFactSalesLine BusinessDate"` → `CostPrice.cs:103-112` (giá vốn `0` hợp lệ; `:86` là `DaDuyet`); `ChayAsync` xoá theo cả ngày `TongHopBaoCaoService.cs:165-166` rồi chèn tập vừa tính `:168-177`, `TinhNgayAsync` lọc theo cửa sổ ngày `:341-345`.
- v0.11 — `graph: mcp__codegraph__codegraph_explore "TongHopBaoCaoService ChayKhoangAsync DELETE RptFactSalesLine InsertManyAsync unit of work per day"` → `ChayKhoangAsync` xoá theo `BusinessDate` `:277-278` rồi chèn `:280-289`, không xoá fact cùng `SourceLineId` ở ngày khác; xác nhận bằng `Read`: UoW cả lượt `ReportingAggregationWorker.cs:65-78`, UoW từng cửa sổ `ReportRebuildWorker.cs:132-143`, `POST /aggregate` `ReportAppService.cs:259`.

| D-xx | Tài liệu v0.4 nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| D-177 ④ / D-186 | §0/§4.3/§5.2/§11/§14.4: giá vốn "chỉ có bảng đọc, **chưa có cửa ghi**"; chụp "từ bảng đọc `PrcCostPrices`" | Cửa ghi + duyệt + động cơ **đã có**; chụp **qua port `ICostPriceLookup`** (chỉ dòng đã duyệt), không đọc `IRepository<CostPrice>` | `CostPriceContracts.cs:108-141`; `CostPriceLookupAdapter.cs:15-84`; `20261128052137_Added_Pricing_CostEngine` |
| D-186 / D-318 (5) | §5.2.4/TC-37: `CostingMethod` cấu hình theo tenant ở Reporting; `WarehouseId` tuỳ ý | Setting phương pháp thuộc `Pricing` (`Pricing:PhuongPhapGiaVon`); v1 giá vốn theo SKU toàn hệ thống ⇒ `WarehouseId` luôn `NULL` | `PricingChinhSach.cs:28-41`; `CostEngineService.cs:106-123` |
| — (as-built `WP-26`) | §3.1/§12: kỳ chốt "**chưa có** bảng `RepPeriodClose`" | Chốt/mở kỳ as-built; job ném `Reports:0011` trước `DELETE`; thêm E8 + dòng §12 | `RepPeriodClose.cs:51-140`; `TongHopBaoCaoService.cs:159-161,464-478` |
| — (mã lỗi) | §6.4/§12/§14.3: mã kế hoạch `Reports:0010–0012` | Dời `0018–0020` vì `WP-26` đã dùng `0010–0017` | `ReportingErrorCodes.cs:45-66` |
| D-47 | §5: "8 bảng `Rpt*`, không dựng `Rep*`"; §6.2: "đủ 5 route" | 8 `Rpt*` + 3 `Rep*` vận hành (`REP-001`); test khẳng định 15 route | `eCommerceDbContext.cs:313-334`; `Wp08BaoCaoTests.cs:430-469` |
| D-114 P4 | §4.2/§8.1/§11: `Shipment.DeliveredAtUtc`; "`modules/Shipping` chưa vào slnx" | `ShippingHub` đã vào slnx; trường mốc giao chưa có tên ⇒ `Q14` (v0.5) | `eCommerce.slnx:104-109`; `Shipment.cs:36-41` |
| D-566 (v0.6) | §5.2.2/§5.2.4: `CostUnitAmount` `numeric(18,2)?`, Q13 mở | `numeric(18,4)?` chép nguyên; làm tròn một lần ở tiền dòng qua `IRoundingPolicy`; BR-005 ngoại lệ; TC-46…TC-50 | kế hoạch `WP-32`; `RoundingPolicy.cs:11,25`; `PricingDbContextModelCreatingExtensions.cs:120` |
| D-567 (v0.6) | §4.2/BR-017/TC-42: mốc ngày `DonHang` = `Q14` mở | Mốc giao đã kẹp (rơi về `ConfirmedAtUtc`), kỳ `DaChot` ⇒ ngày xác nhận; port đọc `ShippingHub`; TC-42 8 ca | kế hoạch; `Shipment.cs:298,381-390`; nợ `SHP-002` (§15.1) |
| D-568 (v0.6) | §6/§9: `GetGrossMarginAsync` dùng `eCommerce.Reports`, Q15 mở | Quyền hẹp `eCommerce.Reports.GrossMargin` (AND với class), cửa `Reports` không lộ giá vốn; TC-51…TC-55 | kế hoạch `WP-32`; `eCommerceConsts.cs:344-366` |
| D-569 (v0.7) | §5.2.4: đơn giá kỳ khi nhiều giá "chưa chốt — hỏi lại DEC"; Q16 mở | §5.2.4 quy tắc (1)–(5) + §6.3 hàng "Giá vốn đơn vị của kỳ (chỉ hiển thị)"; Q16 Closed; TC-56…TC-62 | kế hoạch `WP-32`; `RptGrossMarginSnapshot` chưa có trong chỉ mục (đồ thị 19/12/2026) |
| D-177 (6) / D-324 (3) (v0.8) | §5.2.2/§6.3: chép `AmountValue`, bỏ `CurrencyCode`; "loại tiền" không rõ nguồn | Guard: khác VND/`null` ⇒ `NULL` + `CostMissing` + `Warning`, không quy đổi; loại tiền = VND; TC-63 | `CostPriceContracts.cs:34,37`; `CostEngineService.cs:373-381` |
| D-567 / D-114 P4 (v0.8) | §4.2/BR-017: kỳ `DaChot` "lúc tổng hợp" ⇒ vị trí fact phụ thuộc lúc chạy, rebuild sau chốt `23505` | Dòng đã có fact ở ô `DaChot` giữ nguyên, không ghi lại; TC-42 ⑨ | kế hoạch; `TongHopBaoCaoService.cs:165-166` (xoá theo ô) |
| D-566 (1) / D-569 (v0.8) | §5.2.4/§5.1: bảng kỳ thiếu `CostAmount`/`CostMissing` + CHECK; UNIQUE không NND | Thêm 2 cột + 2 CHECK + UNIQUE `NULLS NOT DISTINCT`; `GrossProfitAmount` ⇒ Q17; TC-64/TC-65 | kế hoạch; `ReportingDbContextModelCreatingExtensions.cs:218-219` (khuôn NND viết tay) |
| D-570 (v0.9) | §5.2.4: `GrossProfitAmount` "nơi giữ chưa chốt"; §0.1 D13: cột phí chỉ ở `REP-003`; Q17 mở | Không lưu, tính lúc đọc cấp kỳ/điểm; 3 cột phí trên `RptAggDailySales`; SKU `null` + `OrderLevelFeesNotAllocated` + cầu nối; TC-68…TC-77 | kế hoạch `WP-32`; `AggDailySales.cs:19-44` chưa có cột phí |
| D-571 / DOCREV vòng 6 (v0.10) | §5.2.2/§11: `CostMissing` không nói mặc định; §4.2/§7.2: tính lại ô từ tập vừa nhặt; ô trước `WP-32` ở kỳ `DaChot` chỉ có nhãn "cần tổng hợp lại"/PRC-001 | `DEFAULT true` + TC-78; nạp đủ dòng của ô + TC-42 ⑩; cờ `ReadModelBeforeGrossMargin` + §12 + TC-79 | kế hoạch; `TongHopBaoCaoService.cs:159-177`; `RepPeriodClose.cs:119-140` |
| D-567 (3) / DOCREV vòng 7 (v0.11) | §4.2/BR-017: chỉ có nhánh fact ở ô `DaChot`; dòng có fact ở ô mở khác ⇒ `23505`; §12: "job mở UoW từng ngày" | Ba nhánh + bao đóng ô S trong một UoW; chuyển đổi `WP-08` (§11); TC-42 ⑪; UoW as-built theo đường gọi | kế hoạch; `TongHopBaoCaoService.cs:277-289`; `ReportingAggregationWorker.cs:65-78`; `ReportRebuildWorker.cs:132-143` |
| — (số dòng) | `TongHopBaoCaoService.cs:255-259`, `:112`, `:284-287`; `ReportsController.cs:35-37,60,63` | Cập nhật theo code 19/12/2026 | `TongHopBaoCaoService.cs:119,341-345,361,391`; `ReportsController.cs:37-39,62-65` |

### Bổ sung 26/12/2026 — chuẩn bị code `WP-32` (v0.12 – v0.15, v0.21 – v0.23)

**Nguồn (truy vấn đồ thị, 26/12/2026; số dòng trong các dòng nguồn cũ ở trên là số tại ngày tra):**

- `graph: mcp__codegraph__codegraph_explore "TongHopBaoCaoService ChayAsync ChayKhoangAsync TinhNgayNguonAsync ChanNeuGiaoKyDaChotAsync KhoangTongHop XacDinh"` → `tu = mốc + 1 > den` ⇒ khoảng rỗng `KhoangTongHop.cs:62-72`; xoá cả ngày, không lọc nguồn `TongHopBaoCaoService.cs:165-166,277-278`; mốc ghi = `khoang.Den` `:238`.
- `graph: mcp__codegraph__codegraph_explore "OrderStatusAppService FulfillmentStatus Delivered OrderFulfillmentTransition ShipmentDeliveredEto handler CostPriceLookupAdapter CostFeedLookupAdapter ExposeServices"` → hai adapter giá vốn không có `[ExposeServices]` (`CostPriceLookupAdapter.cs:15`, `CostFeedLookupAdapter.cs:26`; `Grep` `modules/**`, `src/**`: không đăng ký tay); trục giao hàng của đơn đổi qua `OrderStatusAppService.cs:59-88`, bên nhận `ShipmentDeliveredEto` duy nhất là `ShipmentCodRecordHandlers.cs:69`.
- v0.14 — `graph: mcp__codegraph__codegraph_explore "KhoangTongHop XacDinh RptWatermark GhiNhan TongHopBaoCaoService ChayAsync LastRunAtUtc LastAggregatedDate"` → chưa có mốc ⇒ lùi 30 ngày `KhoangTongHop.cs:58-61`; `GhiNhan` đẩy mốc theo `denNgay` của mọi lượt `AggDailySales.cs:143-148`; mốc `TonKho` chỉ ghi khi chụp ảnh mới `TongHopBaoCaoService.cs:213-229`.
- v0.15 — `graph: mcp__codegraph__codegraph_explore "ReportAdminAppService ClosePeriodAsync RunReconciliationAsync DoiChieuKhoangAsync DoiChieuMotNgayAsync RepConsistencyCheck DanhDauDaXuLy"` → chốt kỳ đối chiếu `:245` rồi đếm bằng truy vấn DB `:247-252`, `InsertAsync` `:536` không lưu ngay; 0 lệch ⇒ trả về `:510-513`, không đóng dòng cũ.
- v0.21 — `graph: mcp__codegraph__codegraph_explore "KhoangTongHop XacDinhTuDong XacDinh BatBuocTu GhiNhanKhoang ClosePeriodAsync KhoangChot Kiem NgayKinhDoanh TuUtc ChonNgayDuocGhi"` → khoảng tự động bắt đầu ở `mốc + 1` `KhoangTongHop.cs:41-50`; luật liền `≤ mốc + 1` `AggDailySales.cs:181`; tên trường log `TongHopBaoCaoService.cs:328-330`, `:460-469`, `:476-483` (số dòng trước `1274be22`).
- v0.22 — `graph: mcp__codegraph__codegraph_explore "GetGrossMarginAsync GrossMarginReportDto GetDataQualityAsync BatBuocCoGiaVon TongSoSku DaTongHop LaiGop hàm thuần"` → phạm vi tính trên mọi SKU, `0018` xét `CostMissing` của phạm vi, lọc SKU sau khi gộp hàng `ReportAppService.cs:278-300`.
- v0.23 — `graph: mcp__codegraph__codegraph_explore "BaoCaoLaiGop AppService Controller permissions ReportingPermissions GrossProfit BaoDongNgay lai gop API CSV"` → ngày được yêu cầu nhận mọi ứng viên, ngày kéo thêm lọc bằng `ThuocO` `BaoDongNgay.cs:113-154`; hàm lãi gộp `TongHopLaiGop.cs:72-189`, `TinhLaiGop.cs:19-54`.

| D-xx | v0.11 nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| D-683 / D-577 | §4.2: không nói ca fact cũ ở ô mở mà cả hai ngày đích `DaChot` | `0011`, giữ fact cũ; một hàm thuần dùng chung; TC-83 | kế hoạch lát 2d1 |
| D-572 (3) | §4.2/§8.2: cổng `0011` không tuần tự với chốt kỳ | Hai khoá giao dịch PostgreSQL; TC-80, TC-81 | `TongHopBaoCaoService.cs:464-478`; `ReportAdminAppService.cs:201-202` |
| D-686 / D-172 | §1, §14.3: nhịp 5 phút "sửa ở WP `REP-001`"; BR-018: huỷ muộn luôn phải backfill | Vào `WP-32`: đọc lại 3 ngày (2c2), nhịp + `asOfUtc`/`isStale` (2g); TC-88, TC-89 | `KhoangTongHop.cs:62-72`; `ReportingAggregationWorker.cs:39-52` |
| D-688 | §7.2, §14.4: port giá vốn "đã có" | Hợp đồng đã có, Host chưa resolve được; TC-85 | `CostPriceLookupAdapter.cs:15` |
| D-689 | §6.1: `BatBuocCoGiaVon = true`; `HangSku` không phân trang; `GetDataQualityAsync` không có route | Mặc định `false`; phân trang 100/500; route `data-quality`; TC-86, TC-87 | kế hoạch lát 2e; `ReportsController.cs:37-130` (15 route) |
| D-691 | §5.2.1, §6.3 (v0.12): không nói cách làm tròn hai cột phí | Một lần ở tổng ô, 2 chữ số, `AwayFromZero`; TC-90 | kế hoạch lát 2c; khuôn `TongHopDoanhThu.cs:182-197` |
| D-692 | §5.2.1, §6.1 (v0.12): đơn chưa có phí bị bỏ qua không báo | Hai cột đếm, CHECK năm cột, nhãn §10; TC-91, TC-92 | kế hoạch lát 2c, 2e, `W32-3` |
| D-686 (lặp tenant) | §4.2 (v0.12): không nói job chạy cho tenant nào, backfill có đổi `asOfUtc` không | Lặp host + từng tenant; backfill ngày cũ không đổi; TC-93, TC-94 | `ReportingAggregationWorker.cs:54-111`; `AggDailySales.cs:134-150` |
| D-683 / D-686 (v0.14) | §4.2, §12 (v0.13): "ngày `DaChot` ⇒ bỏ khỏi lượt" đọc được là bỏ cả đơn; mốc nhảy theo ngày cuối của mọi lượt | Chỉ bỏ ô, đơn vẫn xếp ngày; mốc chỉ tiến khi khoảng liền với mốc; TC-83 (b)(d), TC-94 (b)(c) | `AggDailySales.cs:143-146`; `TongHopBaoCaoService.cs:232-241`; kế hoạch lát `2c2`, 2d2 |
| D-695 / D-696 (v0.15) | §11 (v0.14): "chưa rebuild ⇒ chốt kỳ bị `0014`" viết như đã có; không nói dòng lệch đóng thế nào | Ghi điều kiện lát `2b2` và đường đóng dòng; TC-95, TC-96 | `ReportAdminAppService.cs:245-252`, `:510-513`; kế hoạch lát `2b2` |
| D-711 / D-713 (v0.21, 28/12/2026) | §4.2, TC-94 (b) (v0.20): khoảng tự động và luật liền tính từ `mốc + 1`; không nói gọi tay chỉ gửi `denNgay` thì mốc ra sao | Tính từ ngày của mốc; lời gọi đó không đẩy mốc; TC-88 (c) (d), TC-89, TC-94 (b) (e) | `KhoangTongHop.cs:43-61`, `:95-97`; `AggDailySales.cs:182` (`1274be22`) |
| D-714 (v0.22, 28/12/2026) | §6.1, BR-013, §10 (v0.21): không nói tổng kỳ và `0018` tính trên SKU nào khi lọc `Sku`; lãi gộp thiếu `DaTongHop` | Tính trên mọi SKU; thêm ba trường, ngoại lệ BR-013, nhãn §10; TC-100 | `ReportAppService.cs:265-316`; `TongHopLaiGop.cs:72` |
| D-717 (v0.23, 28/12/2026) | §5.2.2 (v0.22): giá vốn duyệt muộn "vẫn vào được khi kỳ còn mở" | Chỉ vào khi ô của ngày đó được tính lại | `TongHopBaoCaoService.cs:537-567` |

## Trạng thái triển khai

Code của `WP-32` (`W32-2` BE, `W32-3` màn, sửa sau review ở `W32-4`), cập nhật 28/12/2026, phiên N320. Mục này chỉ ghi tiến độ, không đổi hợp đồng.
Từ v0.24, dấu ✅/🔶/⬜ ở §0–§14 ghi theo code và test hiện tại. Chữ "as-built" và số dòng code không nhắc `WP-32` là của ngày viết, có thể tả code trước `WP-32`; khác với bảng dưới thì theo bảng dưới. §15.3 và các bảng "Đối chiếu mô hình Nhanh" là lịch sử, giữ nguyên nhãn cũ.

| Lát | Nội dung | Trạng thái |
|---|---|---|
| 2a | Mốc giao ở `ShippingHub`, cổng đọc vận đơn đã giao | xong (`0a2663c7`) |
| 2b, 2b2 | Khoá kỳ chốt; đối chiếu và đếm lệch trước khi chốt kỳ | xong (`69dcaaf1`, `a089304a`, `c7424fb4`) |
| 2c, 2c2 | Cột giá vốn, cột phí; đọc lại 3 ngày, mốc theo khoảng liền | xong (`86b86578`, `6c8d56a8`) |
| 2d1, 2d2a | Hàm xếp ngày, bao đóng ô, nối vào các đường chạy | xong (`9324e55e`, `a95052f1`) |
| 2d2b | Nguồn đơn theo mốc giao, cờ `Reporting:DonHangTheoMocGiao`, hai `Warning`, cổng chốt kỳ `0021` | xong (`a68a277e`) |
| 2g | Nhịp job, độ tươi, lặp tenant, mốc trống (`D-709`); `openapi.v1.json` và `schema.d.ts` đã sinh lại | xong (`4218e79e`, `b27fcc39`) |
| `D-711`, `D-712`, `D-713` | Khoảng tự động gồm ngày của mốc; chặn chốt kỳ chưa kết thúc (`rep-001` §3.3); chú thích lời gọi tay chỉ gửi `denNgay` | xong, không migration (`1274be22`) |
| 2e | API lãi gộp, chất lượng dữ liệu, quyền `Reports.GrossMargin`, mã `0018`; trường log `CurrencyCode`, `DurationMs`; `openapi.v1.json` và `schema.d.ts` đã sinh lại | xong, không migration (`7d64970c`, `957f3d94`) |
| `W32-3` | Màn Web Admin: vùng lãi gộp, dòng độ tươi, cảnh báo số cũ, nhãn *tạm tính* | xong (`bc322504`) |
| `W32-4`, sửa sau review | Bao đóng S không lan ngược; lãi gộp và chất lượng dữ liệu đọc trên một ảnh dữ liệu; khoảng chưa tổng hợp không hiện `0` ở vùng doanh thu | xong (`b5abffda`, `6a44893b`) |

`rev` đã đọc `WP-32` theo ba lát, cả ba ra `CHANGES`, 0 P1 ([lát A](../../reviews/REP-002-a-review.md), [lát B](../../reviews/REP-002-b-review.md), [lát C](../../reviews/REP-002-c-review.md)). Các P2 đã xử lý ở hàng cuối bảng và `D-717`. Vòng 2 (28/12/2026): `PASS`, 0 P1, 0 P2, 13 P3 ([review](../../reviews/REP-002-review.md)).
Chưa làm: xuất lãi gộp phía server (`ACC-001`), `RptGrossMarginSnapshot` (`D-699`), cổng đầy đủ G6 (`W32-5`).

**Lát 2g:**

- Ba thay đổi của job: nhịp đọc từ Setting ở cuối mỗi lượt; chạy host rồi từng tenant có dữ liệu, mỗi tenant một UoW; khoá tổng hợp tách theo tenant.
- Tenant lấy từ mốc, hoá đơn bán lẻ, đơn hàng và tồn kho (`TongHopBaoCaoService.cs:227-245`). Lỗi của một tenant không chặn tenant sau.
- Không có migration. Cách đặt nhịp: §11, hàng "Cấu hình nhịp job".
- Chưa đo: thời gian của bốn câu liệt kê tenant, đo cùng TC-66.

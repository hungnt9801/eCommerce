# `REP-003` — Báo cáo tồn kho luân chuyển & hiệu suất kênh

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `REP-003` |
| **Module** | **Reporting** (`modules/Reporting/`) — 🔶 **có một phần trong code** (`WP-08`): `RptFactSalesLines`/`RptFactInventorySnapshot`/`RptWatermark` + `TongHopBaoCaoService` + `ReportingAggregationWorker`; **chưa có** `RptInventoryDailySnapshots`/`RptInventoryTurnover`/`RptChannelDailyPerformance` (D-176, D-183; xem §15.2 F1). Sổ lần chạy + lệch số dùng **as-built** `RepRunLog`/`RepConsistencyCheck` (`WP-26`), **không** dựng bảng riêng (`D-575`) |
| **Giai đoạn** | **GĐ3 — Điều hành** (`docs/implementation-plan.md:114`, `:436–438`) |
| **Ưu tiên** | **Should have** (nhưng là **điều kiện để vận hành có số** — không có nó thì mọi quyết định nhập hàng/đấu sàn là phỏng đoán) |
| **Trạng thái** | 🟡 `Draft` — chờ review |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + Kế toán trưởng + Vận hành** |
| **Phiên bản / ngày** | `v0.10 — 28/12/2026`: **phần chênh so với `v0.8` chưa ký, chờ người ký lại** (liệt kê ở đầu §15.4; thiết kế: [`REP-003-arch`](./REP-003-arch.md) v0.2). `v0.8 — 20/12/2026` là bản người đã ký ([biên bản 22/12/2026](../../bien-ban-duyet-gd3-3-2026-12-22.md)) |
| **Tài liệu liên quan** | `REP-001` (read-model & job tổng hợp — **tài liệu nền của nhóm này**) · `REP-002` (doanh thu & lãi gộp) · `ACC-001` (xuất liệu kế toán) · `XC-001` (Money/làm tròn) · `XC-003` (khoá phân tán) · `XC-005` (log/metric) · `XC-006` (thuế GTGT) · `INV-001`/`INV-003` · `SAL-003`/`SAL-005` · `REC-002`/`REC-003` · `SHP-002`/`SHP-003`/`SHP-004` · `CHN-004` |

---

## 0. Tóm tắt & quyết định thiết kế

**Câu hỏi nghiệp vụ mà feature này trả lời:**

1. **Tồn kho luân chuyển:** một SKU/kho **quay vòng bao nhiêu lần** trong kỳ, **bao nhiêu ngày tồn kho**, hàng nào **chậm/đã chết**, vốn đang **nằm chết** ở đâu?
2. **Hiệu suất kênh:** mỗi kênh (`web`, `shopee`, `lazada`…) đóng góp **bao nhiêu doanh thu ròng**, **bao nhiêu đơn**, **AOV**, **tỉ lệ huỷ/hoàn**, **phí sàn**, và **lãi gộp** sau khi trừ các loại phí?

**Tóm tắt thiết kế:** `REP-003` **không** tính số liệu lúc người dùng mở báo cáo. Nó dựng **read-model riêng** (bảng tiền tố `Rpt`) do **job tổng hợp** ghi, và **API báo cáo chỉ đọc read-model**. Đây chính là yêu cầu bắt buộc của GĐ3:

> `docs/implementation-plan.md:213` — *"**Không** báo cáo nào query trực tiếp trên bảng giao dịch; có test số liệu khớp với dữ liệu gốc"*

**Vì sao phải có tài liệu này — ba rủi ro thật đã nhìn thấy trong code hiện tại:**

| # | Rủi ro | Bằng chứng (đọc code) |
|---|---|---|
| 1 | **Read-model cho 2 báo cáo này chưa có** ⇒ nếu viết báo cáo theo cách thông thường, mọi truy vấn sẽ đổ lên `InvStockLedger` / `OrdOrders` | `modules/Reporting/**` chỉ có fact doanh thu/tồn (`RptFactSalesLine`/`RptFactInventorySnapshot`) + `TongHopBaoCaoService`; **0** bảng vòng quay/kênh (D-176, D-183) |
| 2 | **Không thể tách doanh thu theo thuế suất** vì `OrderLine` **chưa có** `TaxRate`/`TaxClassificationId` (dù `XC-006` D3 yêu cầu snapshot) | `modules/Sales/eCommerce.Sales.Domain/Order.cs:808–840` — `OrderLine` chỉ có `TaxAmount` (`:838`), không có cột thuế suất/phân loại |
| 3 | **Không tính được lãi gộp** vì **chưa có đường ghi/động cơ giá vốn** (bảng `PrcCostPrices` **đã có**, chỉ **đọc**) | `modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs:36,57–68` (`EffectiveFrom` `DateOnly`, `DaDuyet`, `CoHieuLucTai`); `modules/Pricing/eCommerce.Pricing.Application/CostPriceAppService.cs:24–27` **chỉ đọc** (D-177) |

**Phạm vi:**

- ✅ **Read-model** cho 2 nhóm báo cáo: luân chuyển tồn kho (snapshot ngày + vòng quay kỳ) và hiệu suất kênh (ngày × kênh × shop).
- ✅ **Job tổng hợp** (batch theo cửa sổ ngày) + **đối chiếu** read-model ↔ nguồn ghi **dòng lệch lộ ra** (`RepConsistencyCheck`) + **sổ lần chạy** `RepRunLog` — cả hai **as-built** `WP-26`, `REP-003` chỉ thêm giá trị `RepProjection` ở cuối (`D-575` (3)).
- ✅ **Hợp đồng đọc do module nguồn khai và cài** để Reporting **không** tham chiếu app hay entity nguồn (§0.1 D3).
- ✅ **Hai làn cập nhật**: batch hằng đêm (tồn kho) + làn **trong ngày** (hiệu suất kênh) bằng **đúng một job** `D-172` (5 phút) + **đối soát hằng đêm**; consumer ETO chỉ là tối ưu về sau (D-178).
- ✅ **Định nghĩa chỉ tiêu** (vòng quay, ngày tồn kho, doanh thu ròng, lãi gộp) — có công thức tường minh.
- ✅ **Metric/log/CorrelationId** theo `XC-005`; **khoá phân tán** theo `XC-003`; **tiền** theo `XC-001`.
- ✅ **Đường cấp SỐ cho `ACC-001`** qua hợp đồng **chỉ đọc** `IReportFactReader` khai trong `modules/Reporting/eCommerce.Reporting.Application.Contracts` (D-183). `ACC-001` tự sinh file CSV/XLSX + `SHA-256` + `AccExportRuns`/`AccExportArtifacts` append-only; `REP-003` **không** xuất artifact kế toán, **không** giữ hash.

**Không nằm trong phạm vi:**

- ❌ **Định giá tồn kho** — phương pháp đã chốt **bình quân gia quyền di động** (D-177), không FIFO. **Chủ = Pricing (`PRC-001`)** (**D-186**): sở hữu bảng `PrcCostPrices` + **đường ghi** + **động cơ bình quân gia quyền di động** + luồng duyệt (`CostPrice.Duyet`), **chỉ Pricing ghi** bảng này; động cơ đọc số lượng/đơn giá qua hợp đồng **chỉ đọc** ở `Inventory.Application.Contracts` (không tham chiếu `Inventory.Domain`/`InvStockLedger`, không ghi sổ cái). `INV-001` **chỉ cấp** đơn giá nhập để tra cứu (as-built `StockDocumentLine.UnitPrice`; ánh xạ *"`UnitCost` (tài liệu) ↔ `UnitPrice` (as-built)"*, **không** đổi tên — D-09). `ACC-001` chỉ **tiêu thụ** qua `IReportFactReader` (D-183) + **một** method hợp đồng mở rộng additive của `ICostPriceAppService` trả `(Amount, CurrencyCode | null)` theo `(Sku, ngày hiệu lực)`, **chỉ** dòng `DaDuyet = true`; không sở hữu bảng/động cơ, không ghi ngược. **Đường ghi + động cơ không thuộc `REP-003`**; thiếu giá vốn ⇒ mọi số giá vốn (§0.1 D9) = **NULL** + cờ (BR-009).
- ❌ **Bảng doanh thu & lãi gộp chi tiết theo sản phẩm/khách** — thuộc `REP-002`.
- ❌ **Settlement sàn thật** (phí sàn thực tế, tiền sàn phải trả) — thuộc `REC-002`.
- ❌ **Đối soát COD** (import file Excel theo "phiên") — thuộc `REC-003`.
- ❌ **Hạ tầng read-model dùng chung** (khung job, bảng `Rpt*` nền, registry) — thuộc **`REP-001`**; tài liệu này **giả định `REP-001` đã Approved và đã có khung**.
- ❌ **Dashboard/BI bên ngoài** (Metabase/Grafana) — chỉ nêu yêu cầu tối thiểu ở §15.
- ❌ **Dashboard thời gian thực** (sub-second) — `REP-003` là báo cáo **T+1 / gần thời gian thực 15 phút**, không phải monitoring.

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **D1** | **Reporting là module riêng** `modules/Reporting/` (Domain + EntityFrameworkCore + Application + Contracts) | (a) nhét vào `src/eCommerce.Application`; (b) module riêng | Yêu cầu GĐ3 là **read-model riêng**; nhét vào app ⇒ báo cáo và nghiệp vụ chung một tầng, không cưỡng chế được ranh giới "không query bảng giao dịch". Khuôn module đã có sẵn: `modules/Tax/` + `modules/ChannelHub/` (`docs/structure-and-techstack.md:64–99`) | Thêm 3–4 project; chi phí này **cố ý** để ranh giới kiểm được bằng test |
| **D2** | **API báo cáo CHỈ đọc bảng `Rpt*`** | (a) đọc trực tiếp bảng giao dịch; (b) read-model | Truy vấn nặng trên DB giao dịch làm chậm bán hàng; yêu cầu GĐ3 nói rõ (`docs/implementation-plan.md:213`) | Có **độ trễ dữ liệu** (T+1 cho tồn kho, < 15 phút cho kênh) — phải nói rõ trên UI (§10) |
| **D3** | **Hợp đồng đọc nằm ở module nguồn**: `Inventory`, `Sales`, `ChannelHub` **khai và cài** cổng đọc ở `*.Application.Contracts` của mình; Reporting chỉ gọi. Ngoại lệ một cổng: thuế (`IUnclassifiedTaxSkuLookup`) khai ở Reporting, app cài, vì module `Tax` chưa có dự án Contracts | (a) Reporting đọc entity của module khác; (b) Reporting khai interface, bên kia cài (bản v0.8); (c) module nguồn khai và cài | 🔒 Module gọi app **bị cấm**, và test `TC15` cấm module nguồn tham chiếu `eCommerce.Reporting.*` (`RepBatBienTests.cs:236`) nên (b) không làm được: `Inventory`, `Sales` đã là module. Khuôn đang chạy: `IDeliveredShipmentReader`, `ICostPriceLookup` | 4 cổng mới (§6.1); không FK, không transaction xuyên module |
| **D4** | **Hai làn cập nhật**: (1) batch hằng đêm cho tồn kho; (2) làn **trong ngày** cho hiệu suất kênh bằng **ĐÚNG MỘT job** định kỳ (`D-172`: 5 phút, lookback 3 ngày, ABP Setting); (3) **đối soát hằng đêm** | (a) chỉ batch; (b) consumer ETO bắt buộc; (c) job định kỳ | Tồn kho cần **số dư cuối ngày** ⇒ batch là tự nhiên. Hiệu suất kênh cần thấy **trong ngày**; consumer ETO (`StockMovementRecordedEto`/`OrderCreatedEto`) **chưa có** ở GĐ3 ⇒ **không** là điều kiện chặn (D-178) | L2 chạy trong worker của job `D-172`, ngay sau lượt `REP-002`, giữ khoá riêng (§8.2); số trong ngày là **tạm tính**, L3 đêm mới chốt; cờ L2 TẮT ⇒ báo cáo ghi T+1 trung thực |
| **D5** | **THAY THẾ THEO Ô** `(TenantId, BusinessDate)` của từng bảng: xoá rồi chèn **cả ô** trong **một** UoW (`D-47` ②, khuôn as-built `TongHopBaoCaoService.cs:165-177`); UNIQUE khoá nghiệp vụ là hàng rào DB | (a) upsert từng khoá (v0.2); (b) thay thế cả ô | Upsert **không** xoá được khoá đã rời ô (shop chỉ có một đơn, đơn bị huỷ/đổi ngày ⇒ dòng cũ ở lại = đếm thừa im lặng) và trái `D-47` ② ("không upsert từng dòng"). Xoá–chèn trong **một** transaction + một lượt tại một thời điểm (`D-47` ⑥) ⇒ lỗi giữa chừng rollback, dữ liệu cũ còn nguyên | Cần unique index đúng khoá; `ChannelShopId` là **`uuid` NULLABLE** + unique index **`NULLS NOT DISTINCT`** — **bỏ** sentinel `Guid.Empty` (D-180); đơn vị ghi + bao đóng ô xem §12 "Chiến lược transaction" |
| **D6** | **Sổ lần chạy = `RepRunLog` as-built** (`RepRunLog.cs:79`, máy trạng thái ném `0015`) + **lệch số lộ ra** ở `RepConsistencyCheck` (`RepConsistencyCheck.cs:17`); **không** dựng `RptAggregationRuns`/`RptReconciliations`, **không** vòng đời `Computed/Validated/Published/Superseded` (`D-575` (3)(4)) | (a) bảng run + vòng đời publish riêng (v0.3); (b) dùng sổ as-built `WP-26` | Tiền `REP-003` là **cùng số** `REP-002` qua một port (`D-573` (1), `D-574`); `REP-002` không có cổng publish ⇒ hai cơ chế công bố cho một con số sẽ trả lời khác nhau. Câu *"số này do lượt nào ghi"* vẫn trả lời được qua cột `RunId` (tham chiếu mềm `RepRunLogs.Id`) | Thêm giá trị `RepProjection` ở **cuối** dải cho từng bảng `REP-003` (`D-17`); lệch không chặn đọc mà **lộ ra** + chặn chốt kỳ `0014` + cờ đọc "ngày có lệch đang mở" |
| **D7** | **Tuần tự hoá ở tầng DB, không phải lock Redis** (`D-579`): mọi đường ghi ô `REP-003` giữ khoá giao dịch PostgreSQL **exclusive** theo `(tenant, projection, ngày)` ("giữ ô") sau khoá shared kỳ chốt (`D-572` (3)); **hàng rào cuối** = UNIQUE khoá nghiệp vụ `Rpt*` (`23505` ⇒ rollback = **lỗi thiết kế**, log `Error`). **Không** dựa vào `RepRunLogs`: index `UX_RepRunLogs_TenantId_Job_Projection_DangChay … WHERE Status IN (0, 1)` không chặn lượt `Aggregate`, vì lượt as-built chỉ được chèn ở cuối UoW sau khi đã `HoanTat` trong bộ nhớ (`ReportingAggregationWorker.cs:173-202`) | (a) tin vào lock Redis; (b) dựa vào `RepRunLogs`; (c) khoá ô tầng DB + UNIQUE | Kế thừa `XC-003` D2: Redis chết ⇒ lock vô hiệu nhưng app vẫn chạy; khoá Redis `report:aggregate:{t}:{p}` và `report:rebuild:{t}:{p}` là **hai** khoá khác nhau nên không tuần tự hoá rebuild với L2 | Khoá ô: 0 bảng, 0 cột; thứ tự khoá §12. Phần dọn lượt chết (`D-719`) thêm cột `RepRunLogs.AttemptNo`, mốc của làn thêm bảng `RptLaneMarks` (§5.2) |
| **D8** | **Tiền = `decimal` + `Money`**; so sánh bằng **minor units**, **cấm `==`** | (a) `double`; (b) so `decimal` bằng `==` | Kế thừa `XC-001` BR-003/BR-008 (bài học EShop vỡ với VND/payOS) | ✅ `Money` đã có (`shared/eCommerce.Kernel/Money/Money.cs`) ⇒ hết phụ thuộc chặn vào `XC-001` |
| **D9** | **Không được ghi và không được hiển thị `0` thay cho "không biết"** — thiếu giá vốn ⇒ `NULL` + `CostMissing` ở **cả bốn nhóm số** (8 trường): giá trị tồn (`InventoryValueAmount`), giá vốn hàng bán + luân chuyển (`CogsAmount`/`OpeningValueAmount`/`ClosingValueAmount`/`TurnoverRatio`/`DaysOfInventory`), lãi gộp kênh (`GrossMargin1Amount`/`GrossMargin2Amount`) | (a) thiếu giá vốn ⇒ lãi gộp = 0; (b) `NULL` + cờ lý do | Lãi gộp = 0 nghĩa là "hoà vốn", giá trị tồn 0 nghĩa là "kho rỗng" — **sai nghiêm trọng** và không ai phát hiện. Cùng luật với `REP-002` (BR-REP-002-002, `D-566` (1), `D-571` (4)) | Cặp CHECK `CostMissing = (<cột> IS NULL)` ở cả ba bảng (§5.2); DTO `decimal?`; UI/xuất tệp hiện **"—"** + nhãn, **không** `0` (BR-009) |
| **D10** | **Metric mới phải đăng ký ở HAI nơi** | (a) phát metric tự do; (b) registry `eCommerceMetricNames` + `XC-005` §5.1 | Đã có test chốt: `MetricsTests.TC06_khong_co_metric_phat_ra_ngoai_bang_dang_ky` (`test/eCommerce.Tests/Observability/MetricsTests.cs:50`) và test hậu tố tên (`:151–173`) ⇒ phát metric lạ là **CI đỏ** | v0.6: `REP-003` **dùng lại** 4 metric `reporting_*` as-built với nhãn `projection` mới — **0** tên mới (§13); nếu sau này cần tên mới thì **bắt buộc** sửa `eCommerceMetrics.cs` **và** `XC-005` §5.1 cùng PR |
| **D11** | **Retention phân tầng**: chi tiết ngày **mặc định KHÔNG xoá** (`DetailRetentionMonths = 0` = TẮT, giữ vô hạn tới khi kế toán chốt hạn lưu trữ), bảng tổng hợp tháng **giữ vô hạn** | (a) giữ tất cả chi tiết; (b) tổng hợp + xoá chi tiết ở 24 tháng | Chi tiết ngày tăng tuyến tính theo SKU × kho × ngày; nhưng **đối soát kế toán cần lịch sử dài** ⇒ giữ bản tổng hợp. `24` tháng chỉ là **đề xuất**, **không** phải kết luận pháp lý (D-182) | Job dọn fail-closed (chỉ xoá khi `> 0`, âm ⇒ NÉM) + **dry-run mặc định**; **cấm** chạm bảng tháng và tài liệu nguồn kế toán |
| **D12** | **Xuất file tách khỏi số liệu**: tính bằng **hàm thuần**, ghi định dạng bằng lớp riêng | (a) vừa tính vừa ghi; (b) tách | Khuôn đã có và đã chứng minh: `Mau01Part2Calculator` là **hàm thuần** *"dùng chung cho mọi định dạng xuất (bảng số liệu, HTKK, eTax)"* (`modules/Tax/eCommerce.Tax.Domain/Mau01/Mau01Part2Calculator.cs:50–57`) | Xuất Excel/CSV của `ACC-001` dùng lại đúng số liệu đã kiểm thử |
| **D13** | **Hai nhóm cột, hai mốc ngày** trong `RptChannelDailyPerformance` (`D-573`): **nhóm tiền** (doanh thu, chiết khấu, thuế, ship thu, phí sàn, phí ship thực, giá vốn, LG1/LG2, `UnitsSold`, AOV) theo **đúng tập đơn + đúng ngày** của nguồn `DonHang` `REP-002`, **đọc thẳng từ `RptFactSalesLines` đã commit**, `REP-003` không tự xếp ngày (`D-720`); **nhóm đếm** `GrossOrders` theo ngày tạo, `CancelledOrders`/`ReturnedOrders` theo ngày **sự kiện** huỷ/hoàn. **Doanh thu ròng** = `GrossRevenueAmount − DiscountAmount` (chưa VAT, **không** gồm ship thu) = **cùng số** `REP-002.RevenueNet` (`D-574`) | (a) mọi cột theo mốc giao; (b) mọi cột theo ngày tạo; (c) hai nhóm | (a) không định được ngày cho đơn không bao giờ giao; (b) lệch `REP-002` theo ngày và làm LG1 `NULL` hàng loạt; đếm huỷ theo "đợt ngày tạo" làm ô cũ đổi mãi sau chốt kỳ (`D-573` ②) | Một dòng có thể chỉ có nhóm tiền, chỉ nhóm đếm, hoặc cả hai; mẫu số AOV = `RevenueOrderCount`, **cấm** `GrossOrders`; nhãn UI "đơn tạo trong ngày" / "phát sinh trong ngày" / "chưa gồm phí ship thu khách" |

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `REP-003` |
| **Use Case Name** | Xem tồn kho luân chuyển và hiệu suất kênh **trên read-model đã đối soát** |
| **Description** | *"Là quản lý vận hành, tôi muốn biết SKU nào quay vòng chậm và kênh nào thực sự mang lại tiền — với con số khớp dữ liệu gốc và nói rõ chỗ nào chưa biết (giá vốn, phí sàn thực tế) — mà không làm chậm hệ thống bán hàng."* |
| **Actor(s)** | **Quản lý vận hành/kho** (xem luân chuyển) · **Quản lý kênh/kinh doanh** (xem hiệu suất) · **Kế toán trưởng** (xuất liệu cho `ACC-001`) · **Job tổng hợp** (hệ thống) · **Vận hành kỹ thuật** (chạy lại kỳ, xem đối soát) |
| **Priority** | **Should have** — nhưng là **điều kiện để vận hành có số**; nằm trong GĐ3 |
| **Trigger** | (a) người dùng mở màn hình báo cáo; (b) đến nhịp job tổng hợp (đêm); (c) có sự kiện đơn hàng mới/đổi trạng thái (làn incremental); (d) vận hành bấm **chạy lại** một kỳ vì nghi ngờ số liệu |
| **Pre-Condition(s)** | • **`TenantId`** lấy từ `ICurrentTenant`, bên gọi không truyền; `TenantId` rỗng ⇒ xử lý **cùng** cách đường đọc `REP-002` as-built, **không** mã riêng (`D-575` (1) E8) — host không xem dữ liệu nghiệp vụ của tenant (§12).<br>• **`ChannelCode`** chỉ tham gia với **báo cáo hiệu suất kênh**; báo cáo luân chuyển tồn kho **không** phân theo kênh (tồn kho là tài nguyên dùng chung — xem `Channel.HoldsInventory` ở `modules/ChannelHub/eCommerce.ChannelHub.Domain/Entities/ChannelEntities.cs:21–22`).<br>• Ngày của kỳ **đã được tổng hợp** (có ô `REP-003`); nếu chưa ⇒ **hiện trạng thái "chưa có dữ liệu kỳ này"** (không phải lỗi — BR-013); ngày thuộc kỳ `DaChot` **không** có ô ⇒ cờ đọc `ReadModelBeforeChannelReport` (§6.1, `D-572` (2)).<br>• Read-model có dữ liệu nguồn tối thiểu: `InvStockLedger` / `OrdOrders` / `OrdOrderLines` **đã được ánh xạ** trên DbContext hợp nhất ⇒ `IRepository<T>` được đăng ký (khối `DbSet` trong `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs`).<br>• `XC-001` (`Money`) đã xong (D8). |
| **Post-Condition(s)** | • Mọi số liệu trả ra **đến từ bảng `Rpt*`** (+ `Rep*` để tính cờ đọc); **0** truy vấn bảng giao dịch trong đường đọc.<br>• Mỗi dòng **truy được** về một lượt `RepRunLog` qua `RunId` (tham chiếu mềm); ngày có dòng lệch mở ở `RepConsistencyChecks` ⇒ cờ đọc `HasOpenMismatch` (`D-575` (4)).<br>• Chạy lại cùng kỳ ⇒ read-model **giống hệt** (idempotent) và **không nhân bản** dòng.<br>• Chỗ chưa biết (giá vốn, phí sàn thực tế) hiển thị **`NULL` + nhãn lý do**, **không** hiển thị `0`. |
| **Basic Flow** | 1. Job (hoặc rebuild `WP-26`) giành khoá Redis (`report:aggregate:{tenant}:{projection}` cho job, `report:rebuild:{tenant}:{projection}` cho rebuild — §8.2) **trước** khi mở UoW; lượt ghi `RepRunLog` theo phạm vi `D-271` (rebuild/reconcile luôn; aggregate chỉ khi có việc/lỗi). Lượt job L1/L2 có tập ngày đích **khác rỗng** đi **ba pha** theo khuôn rebuild (`ReportRebuildWorker.cs:115-189`), **không** theo khuôn aggregate as-built "tạo + `HoanTat` trong bộ nhớ rồi chèn cuối UoW" (`ReportingAggregationWorker.cs:173-202`). Khoá Redis giành **một lần trước pha 1** và giữ tới **sau pha 3**; đầu mỗi nhịp, trước khi nhận việc mới, dọn lượt `Running` không còn ai giữ khoá (`D-719`, §12). **Pha 1** chèn **một** dòng `Aggregate` `Running` ở UoW `requiresNew` riêng, `FromDate` = ngày đích nhỏ nhất, `ToDate` = lớn nhất, `WindowsTotal` = **số** ngày đích; **pha 2** mỗi ngày một UoW kèm `GhiCuaSo(D)` (bước 3); **pha 3** chuyển **chính** dòng đó sang trạng thái kết thúc ở UoW riêng (§12).<br>2. Gọi cổng đọc của module nguồn (`IOrderReportReader` / `IStockLedgerReportReader`, §6.1) theo **cửa sổ bị chặn** **chỉ để** xác định **tập ngày đích** (ô bị chạm, §12); số đọc ở bước này **không** được ghi.<br>3. Với **mỗi** ngày đích D (ngày tăng dần), **một** Unit of Work riêng (`requiresNew: true`, **cấm** lồng vào UoW ngoài) **thay thế cả ô** `(TenantId, D)` (xoá rồi chèn) của `RptInventoryDailySnapshots` / `RptChannelDailyPerformance` — mọi khoá kênh/kho của D — theo thứ tự: khoá dòng lượt + kiểm còn là chủ (`D-719`) → khoá shared kỳ chốt → khoá exclusive "giữ ô" của D → cổng `0011` cho D → đọc nguồn/tính số ô **sau** khi giữ khoá → `DELETE` → `INSERT` → `GhiCuaSo(D)` → commit (`D-572`, `D-579`, `D-580`); UNIQUE khoá nghiệp vụ là hàng rào cuối (BR-003, `D-47` ②, §12).<br>4. Đối chiếu (L3 hằng đêm / `POST /api/v1/reports/reconciliation`): cộng lại read-model và so với tổng tính từ nguồn (tiền: **0 đồng**; số lượng: **0 đơn vị**), so bằng `decimal.Compare`, cấm `==`.<br>5. Bộ so trả **ba trạng thái** `KhongSoDuoc` / `Khop` / `Lech` (`D-578`). `Lech` ⇒ **một dòng `RepConsistencyCheck` mở** (`Delta = Actual − Expected`) — **lộ ra**, không ném, không tự sửa (sửa số = rebuild có audit); ngày đó mang cờ đọc `HasOpenMismatch`; chốt kỳ còn lệch mở ⇒ `0014` (`D-575` (1)(4)). Kết quả **xác định** (`Khop`/`Lech`) ⇒ **cùng UoW**, đóng mọi dòng mở `(FactDate, Projection)` thuộc tập loại bộ so kiểm mà `(MismatchKind, FactKey)` không còn trong danh sách lệch (`ResolvedAtUtc` = lúc, `ResolvedBy = NULL` = hệ thống). `KhongSoDuoc` ⇒ **giữ mở** (fail-closed). Đường hết chặn: rebuild D ⇒ đối chiếu lại (L3, `POST reconciliation`, hoặc đối chiếu lại bên trong `ClosePeriodAsync`) ⇒ dòng đóng — rebuild **không** tự đóng. Trong `ClosePeriodAsync`, thay đổi của lõi đối chiếu (dòng mới chèn + dòng vừa đóng) phải được **lưu xuống DB** (`SaveChangesAsync` trong **cùng** giao dịch — **không** commit, vì commit nhả khoá exclusive kỳ chốt `D-572` (3)) **trước** lệnh đếm dòng mở — ✅ as-built từ `WP-32` (`D-695`; `ReportAdminAppService.cs:270-280`, `LuuDoiChieuAsync` `:523-536`), `REP-003` chỉ thêm bộ so của mình (BR-008, TC-08 (vii)). **Không có ngưỡng dung sai**: hai bên cộng cùng các dòng **đã làm tròn** (BR-007).<br>6. Người dùng mở báo cáo ⇒ app service **chỉ đọc `Rpt*`**, lọc theo kỳ/kho/kênh, trả DTO; UI hiển thị **nhãn độ trễ** và **nhãn chỗ chưa biết**.<br>7. Kế toán xuất liệu ⇒ `ACC-001` đọc read-model qua hợp đồng `IReportFactReader` rồi tự sinh file + `SHA-256` (D-183); xuất CSV màn hình là **client-side** (D-36), `REP-003` **không** sinh artifact kế toán. |
| **Alternative Flow** | **A1: Job định kỳ gặp khoá đang bận** — chế độ `SkipIfBusy`: **bỏ qua nhịp này**, ghi log `Warning` + metric `lock_skipped_total{module=reporting}` (as-built `ReportingAggregationWorker.cs:125-135`); **không** ném lỗi (khớp `XC-003` A1 và cách `ChannelTokenManager` đang làm: `modules/ChannelHub/eCommerce.ChannelHub.Application/Sync/ChannelTokenManager.cs:74–83`).<br>**A2: Chạy lại một khoảng** — rebuild `WP-26` (`POST /api/v1/reports/rebuild`, quyền `Reports.Rebuild`, lý do ≥ 10 ký tự): lượt `RepRunLog` **mới**, thay thế ô theo ngày; lượt cũ giữ nguyên (append-only); cùng khoảng + cùng lý do khi lượt cũ còn `Queued` ⇒ trả lượt đó (idempotent as-built); khoảng giao kỳ `DaChot` ⇒ `0011`.<br>**A3: Thiếu giá vốn** — vẫn chạy và ghi; 8 trường giá vốn (§0.1 D9) = `NULL`, cờ `CostMissing = true`; UI hiện *"chưa có giá vốn — xem PRC-001"* (BR-009, D-177, D-181). Riêng vòng quay: SKU có dòng bán chưa biết xuất từ kho nào cũng `NULL` + `CostMissing`, nhãn riêng *"chưa biết đơn xuất từ kho nào"* (`D-724`, §5.2). Ngoại lệ nhãn: ngày có fact **trước** `WP-32` (ô `RptAggDailySales` phí `NULL`) ⇒ số vẫn `NULL` nhưng nhãn theo cờ đọc `ReadModelBeforeGrossMargin`/`FeesNotAggregated` (`D-571` (2)(5), §6.1), **không** nhãn PRC-001.<br>**A4: Kỳ rỗng (không có đơn/biến động)** — ghi đúng **0 dòng** và trả **danh sách rỗng của kỳ**, kèm thông điệp hướng dẫn ở UI; **không** trả lỗi (BR-013).<br>**A5: Dữ liệu COD chưa đối soát** — báo cáo kênh hiện cột COD là **tạm tính** + cờ `CodUnreconciled = true` (⚠️ xem cảnh báo bảo mật/nguồn ở §7.2). |
| **Exception Flow** | Ánh xạ mã theo `D-575` (1) — **0** tiền tố `eCommerce:Reporting:*`:<br>**E1:** khoá bận ⇒ **`eCommerce:Lock:0001`** (`409`; job định kỳ ⇒ bỏ nhịp, A1); lượt trùng ⇒ trả lượt đang `Queued`, không chèn (idempotent as-built), **0** mã mới.<br>**E2:** lỗi ghi/đọc nguồn ở ngày D ⇒ **không** phải mã nghiệp vụ: UoW **của ngày D** rollback ô D (mọi projection của D), dữ liệu cũ của D **còn nguyên**; ô ngày `< D` đã commit **giữ nguyên** (mỗi ô là thay thế trọn, `D-47` ②), ngày `> D` **không** chạy, lượt **dừng** ở D (`D-580` (3)). Rebuild ⇒ `PartiallySucceeded` + `CheckpointDate` = ngày cuối đã commit, chạy tiếp được; job L1/L2/L3 ⇒ pha 3 chuyển **chính** dòng lượt `Running` của pha 1 (cùng `RunId` mà các ô đã commit mang) sang `PartiallySucceeded` (đã commit ≥ 1 ngày, `MotPhan`) hoặc `Failed` (0 ngày, `ThatBai`) + `LastErrorCode` ở UoW riêng (`D-275` (2)) — **không** chèn dòng `Failed` mới, **không** để `Running` kẹt; nhịp sau là lượt **mới** tính lại từ nguồn. **Lượt `Aggregate` không chạy tiếp được**, kể cả khi `PartiallySucceeded` có `CheckpointDate`: tập ngày đích có thể không liền, còn worker rebuild chạy từng ngày liền nhau. `resume` lượt có `JobName ≠ Rebuild` ⇒ **`0015`**, dòng không đổi (§12). Dòng `Failed` mới kiểu `GhiDongLoiAsync` (`ReportingAggregationWorker.cs:204-232`) **chỉ** cho lỗi **trước** pha 1; HTTP `500` của ABP.<br>**E3:** đối chiếu lệch khác `0` ⇒ **không ném**: dòng `RepConsistencyCheck` mở; chốt kỳ còn lệch mở ⇒ **`eCommerce:Reports:0014`** (`ConLechChuaXuLy`, `409`).<br>**E4–E7 (bỏ):** as-built không có `Published`/`Superseded`; chuyển trạng thái lượt sai ⇒ **`0015`**, lượt không tồn tại ⇒ **`0010`**, chạy tiếp không checkpoint ⇒ **`0017`**, lý do thiếu ⇒ **`0016`**, projection không hỗ trợ rebuild khoảng ⇒ **`0013`** (khuôn `D-272`).<br>**E8:** khoảng ngày sai/ngày tương lai ⇒ **`0002`** (`KhoangKhongHopLe`); quá dài ⇒ **`0003`**; tenant rỗng ⇒ như đường đọc `REP-002`.<br>**E9:** thiếu giá vốn + `BatBuocCoGiaVon = true` ⇒ **cùng hằng** `ThieuGiaVon` với `REP-002` (✅ `0018`, `ReportingErrorCodes.cs:69`) — "từ chối rõ ràng" tốt hơn trả số 0 sai.<br>**E10:** ghi ngày thuộc kỳ `DaChot` ⇒ **`0011`** (`D-572`; rollback ô ngày đó, lượt dừng — `D-580`); hết hạn chờ khoá kỳ chốt **hoặc** hết hạn chờ khoá ô (`D-579` (3)) ⇒ **`eCommerce:Lock:0001`**. |
| **Business Rules** | • **BR-REP-003-001**: Báo cáo **chỉ** đọc read-model `Rpt*`; **cấm** app service của Reporting truy vấn bảng giao dịch (`OrdOrders`, `OrdOrderLines`, `InvStockLedger`, `InvItems`, `Chn*`, `Pay*`, `Tax*`).<br>• **BR-REP-003-002**: Read-model `Rpt*` của `REP-003` **chỉ** được ghi bởi job tổng hợp / rebuild `WP-26` (qua port), **sau** cổng kỳ chốt (`D-572`); **cấm** đường ghi từ API đọc (API vận hành chỉ xếp hàng `RepRunLog`).<br>• **BR-REP-003-003**: Mỗi dòng read-model có **khoá nghiệp vụ duy nhất**; mọi ghi là **thay thế xác định cả ô** `(TenantId, BusinessDate)` trong một UoW (`D-47` ②) ⇒ chạy lại **không nhân bản**, khoá đã rời ô **không** còn dòng cũ (NFR-011, TC-41).<br>• **BR-REP-003-004**: Sổ lần chạy là `RepRunLog` as-built (**append-only** theo lượt, không sửa/xoá lượt đã kết thúc); mỗi dòng `Rpt*` của `REP-003` mang `RunId` = tham chiếu mềm tới `RepRunLogs.Id` (0 FK); **cấm** tạo bảng run thứ hai (`D-575` (3)).<br>• **BR-REP-003-005**: Mọi chuyển trạng thái lượt **sai** phải **NÉM** `eCommerce:Reports:0015` (máy trạng thái as-built `RepRunLog`) — **cấm** no-op im lặng.<br>• **BR-REP-003-006**: Tiền trong read-model là `decimal` + `Money`; **cấm** `double`/`float`; **cấm** so sánh tiền bằng `==` (so bằng `ToMinorUnits()`).<br>• **BR-REP-003-007**: Báo cáo **không làm tròn lại**; dùng số đã chốt trên dòng đơn; **tổng = tổng các dòng đã làm tròn** (kế thừa `XC-001` BR-005).<br>• **BR-REP-003-008**: Đối chiếu đạt ⇔ **lệch tiền = 0 đồng**, **lệch số lượng = 0 đơn vị** (NFR-004). Lệch khác `0` **không** bị nuốt: một dòng `RepConsistencyCheck` mở + cờ đọc `HasOpenMismatch` trên các ngày đó + chốt kỳ bị chặn `0014` (`D-575` (4)). **Một cửa đóng** (`D-578`): chỉ lõi `DoiChieuMotNgayAsync` (L3, `POST reconciliation`, đối chiếu lại trong `ClosePeriodAsync`) đóng dòng mở khi ngày × projection **đã so được** và `(MismatchKind, FactKey)` không còn lệch — cùng UoW, `ResolvedBy = NULL` = hệ thống; **không so được ⇒ giữ mở**; rebuild **không** đóng; **không** có đường đóng tay; **không** nới `0014`. Bộ so của mỗi projection `REP-003` phải **xác định cho mọi ngày ≤ hôm qua**; hôm nay thì `TonKhoNgay` và `VongQuay` là `KhongSoDuoc` vì ngày chưa hết, và kỳ cũng không chốt được tới hôm nay (`D-712`). `ClosePeriodAsync` đếm dòng mở **sau** khi thay đổi của lần đối chiếu lại đã **lưu xuống DB** trong cùng giao dịch (`SaveChangesAsync`, không commit) — nếu không, dòng vừa đóng vẫn bị đếm (`0014` sai) và dòng lệch **mới** chưa lưu không bị đếm (kỳ `DaChot` trong khi còn lệch — im lặng); đếm đúng ⇒ `0014` ⇒ cả giao dịch chốt rollback (không kỳ `DaChot`, dòng lệch vừa lưu cũng mất — `D-578` (3)), lệch hiện ở lần đối chiếu kế. ✅ Cửa đóng và "lưu trước khi đếm" đã có từ `WP-32` cho `BanHang`, `TonKho` (`D-695`, `D-696`; `ReportAdminAppService.cs:270-280`, `:613-660`; đo trên PostgreSQL thật: `ReportingCongKyChotHostTests.DoiChieu.cs`); `WP-33` chỉ còn bộ so và danh sách phép chiếu của `REP-003`. Đỏ khi vi phạm: TC-08 (gồm (vii) trên PostgreSQL thật).<br>• **BR-REP-003-009**: Thiếu giá vốn ⇒ `InventoryValueAmount`/`CogsAmount`/`OpeningValueAmount`/`ClosingValueAmount`/`TurnoverRatio`/`DaysOfInventory`/`GrossMargin1Amount`/`GrossMargin2Amount` = **`NULL`** + cờ `CostMissing = true`; **cấm** ghi `0` vào read-model **và cấm** hiển thị/xuất `0` (DTO `decimal?`, UI/CSV hiện **"—"** + nhãn); giá vốn `0` là **hợp lệ** (D-177, D-181). "Thiếu" = không có dòng `PrcCostPrices` đã duyệt **hoặc** khác loại tiền VND (khuôn `REP-002` §5.2.2, `D-324` (3)); riêng vòng quay: **hoặc** SKU có dòng bán trống kho trong kỳ (`D-724`). Đơn giá vốn đọc **số đã chụp** `RptFactSalesLines.CostUnitAmount` (`numeric(18,4)`, chép nguyên — `D-566` (1)); tiền giá vốn **dòng** làm tròn **một lần** qua `IRoundingPolicy`, tổng = Σ dòng đã làm tròn, tầng đọc **không** làm tròn lại (`D-566` (2)(3)). Đỏ khi vi phạm: cặp CHECK `CostMissing = (<cột> IS NULL)` ở cả ba bảng (§5.2) + TC-13/TC-38/TC-39.<br>• **BR-REP-003-010**: Phí sàn **dự kiến** (`Order.ChannelFeeAmount`) và **thực tế** (settlement) là **hai cột riêng**; chưa có settlement ⇒ cột thực tế `NULL` + cờ `SettlementPending` — cờ **chỉ** bật cho **kênh sàn** (`Channel.Type = 1`); kênh web/offline hai cột `NULL` + `SettlementPending = false`; **cấm** ghi `0` thay "chưa biết" và **cấm** lấy phí dự kiến làm số thực tế (D-179).<br>• **BR-REP-003-011**: Đơn huỷ/hoàn **không** vào nhóm tiền — thoả **bằng cấu tạo**: nhóm tiền chỉ gồm đơn có lần đối soát `Delivered` (tập đơn `REP-002`, `D-573` (1), đọc từ fact `D-720`); trả hàng **sau** giao đi `RefundAmount` theo ngày hoàn tiền thành công, **không** viết lại ô ngày giao. `GrossOrders` (đơn tạo trong ngày) và `CancelledOrders`/`ReturnedOrders` (sự kiện phát sinh trong ngày) **vẫn hiển thị** để đối chiếu.<br>• **BR-REP-003-012**: Cách ly tenant: báo cáo của tenant A **không** chứa dữ liệu tenant B, kể cả qua bộ lọc/sắp xếp/xuất file.<br>• **BR-REP-003-013**: UI **phải** ghi rõ: (a) **độ trễ dữ liệu** của kỳ; (b) **chênh lệch giữa số đếm và số dòng hiển thị** khi có lọc/phân trang; (c) kết quả **rỗng không phải lỗi**.<br>• **BR-REP-003-014**: Job **phải** log khởi động/dừng/lỗi + `CorrelationId`; **cấm** log `Information` mỗi vòng; metric mới **phải** nằm trong `eCommerceMetricNames` **và** `XC-005` §5.1; nhãn metric **chỉ** lấy từ `eCommerceMetricTags.Allowed`. |
| **Non-Functional Requirement** | • **NFR-REP-003-001**: Truy vấn báo cáo **p95 < 1 s** cho kỳ 30 ngày × 50.000 SKU (chỉ đọc read-model).<br>• **NFR-REP-003-002**: Job tổng hợp **1 ngày × 100.000 dòng ledger < 5 phút**.<br>• **NFR-REP-003-003**: Độ trễ read-model: tồn kho **T+1** (xong trước **05:00** giờ VN); hiệu suất kênh **< 15 phút** — L2 thực hiện bằng **một job** `D-172` (mặc định 5 phút, trần < 15 phút), **không** hạ về T+1 (D-178).<br>• **NFR-REP-003-004**: Đối soát: lệch tiền **0 đồng**, lệch số lượng **0 đơn vị**.<br>• **NFR-REP-003-005**: **0** truy vấn trên DB giao dịch kéo dài **> 30 s**; job **nặng** (L1/L3 batch) **chỉ** chạy trong cửa sổ **01:00–05:00** giờ VN — làn L2 (job 5 phút/lookback 3 ngày) **miễn trừ** cửa sổ này (D-178).<br>• **NFR-REP-003-006**: Xuất Excel **12 tháng × 20 kênh < 60 s**.<br>• **NFR-REP-003-007**: Retention chi tiết ngày **mặc định KHÔNG xoá** (Setting `0`; `24` tháng là **đề xuất** chờ kế toán — D-182); bảng tổng hợp tháng **giữ vô hạn**; read-model **≤ 20 %** dung lượng DB giao dịch.<br>• **NFR-REP-003-008**: Cách ly tenant **100 %** (test 2 tenant).<br>• **NFR-REP-003-009**: **0** `double`/`float` trong assembly read-model (test reflection).<br>• **NFR-REP-003-010**: Metric mới **nằm trong** bảng đăng ký ⇒ `TC-06`/`TC-07` hiện có (`test/eCommerce.Tests/Observability/MetricsTests.cs`) **vẫn xanh**.<br>• **NFR-REP-003-011**: Chạy lại 1 kỳ **10 lần** ⇒ hash read-model **không đổi**.<br>• **NFR-REP-003-012**: Khi hệ thống rỗi, log **< 10 dòng/phút** (kế thừa `XC-005` NFR-004).<br>• **NFR-REP-003-013**: `ClosePeriodAsync` một kỳ **31 ngày** giữ khoá exclusive kỳ chốt **< 30 s** (= hạn chờ mặc định của lượt ghi, `D-572` (3) — vượt thì L1/L2 hết hạn chờ và bỏ nhịp suốt lúc chốt); cách đo ở §13. |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    QL(("👤<br/>Quản lý<br/>vận hành kho"))
    KD(("👤<br/>Quản lý<br/>kênh"))
    KT(("👤<br/>Kế toán<br/>trưởng"))
    JOB(("⚙️<br/>Job tổng hợp"))

    subgraph REP["📦 Module Reporting — read-model Rpt"]
        direction TB
        UC1(["«xem vòng quay và ngày tồn kho»"])
        UC2(["«xem tồn kho theo kho và SKU»"])
        UC3(["«xem hiệu suất theo kênh»"])
        UC4(["«so sánh kênh và phí sàn»"])
        UC5(["«chạy lại kỳ tổng hợp»"])
        UC6(["«đối soát read-model với nguồn»"])
        UC7(["«xuất Excel cho kế toán»"])
        class UC1,UC2,UC3,UC4,UC5,UC6,UC7 usecase;
    end

    N1["<b>Nguyên tắc:</b><br/>«báo cáo CHỈ đọc read-model»<br/>«chỉ job tổng hợp mới đọc DB giao dịch»"]
    class N1 note;

    QL --- UC1
    QL --- UC2
    KD --- UC3
    KD --- UC4
    KT --- UC7
    JOB --- UC5
    JOB --- UC6
    UC1 -. "«include»" .-> UC6
    UC3 -. "«include»" .-> UC6
    UC5 -.- N1
```

---

## 3. Sơ đồ trạng thái (state machine) — một lượt chạy `RepRunLog` (as-built `WP-26`, dùng lại theo `D-575` (3))

`REP-003` **không** có máy trạng thái riêng: mọi lượt L1/L2 (`JobName = Aggregate`), L3 (`Reconcile`), chạy lại khoảng (`Rebuild`) đi qua máy as-built `RepRunLog` (`modules/Reporting/eCommerce.Reporting.Domain/VanHanh/RepRunLog.cs:18-263`, `RepRunStatus` `RepEnums.cs:22-30`). `REP-003` thêm giá trị `RepProjection` ở **cuối** dải (⬜ kế hoạch: `TonKhoNgay = 2`, `VongQuay = 3`, `HieuSuatKenh = 4`; as-built `BanHang = 0`, `TonKho = 1`, `RepEnums.cs:9-16`). **Thêm giá trị là chưa đủ:** as-built rẽ nhánh **nhị phân** theo projection ở các cửa vận hành được dùng lại ⇒ giá trị mới rơi vào nhánh `REP-002`/tồn kho **im lặng** (rebuild chạy `ChayKhoangAsync` của `REP-002`, đối chiếu ngày quá khứ ra "0 lệch" giả). **Mọi điểm rẽ nhánh phải đổi (⬜ kế hoạch WP-33, đã xác nhận ở `REP-003-arch` §5.1):**

| # | Điểm rẽ nhánh as-built | Hiện làm | Phải đổi thành |
|---|---|---|---|
| R1 | `RepProjectionExtensions.MaChuoi` / `LaDoanhThu` (`RepEnums.cs:59-68`) | `projection == BanHang ? … : "ton-kho"` | `switch` đủ mọi giá trị, **ném** khi giá trị lạ |
| R2 | `ReportRebuildWorker.cs:137-139` | `TonKho ? ChupTonKhoAsync : ChayKhoangAsync` | `switch`: projection `REP-003` ⇒ gọi dịch vụ ghi `REP-003` (thay thế ô của **đúng** bảng đích) |
| R3 | `ReportAdminAppService.SoMotNgayAsync` (`:568-611`) | ✅ Kết quả ba trạng thái và cửa đóng đã có (`WP-32`, `D-696`; `SoDoiChieu.cs:18-40`). `LaDoanhThu()` ⇒ so doanh thu; `TonKho` hôm nay ⇒ đếm ảnh tồn; còn lại ⇒ `KhongSoDuoc` | Thêm bộ so của từng projection `REP-003`, xác định cho mọi ngày ≤ hôm qua (BR-008); thiếu thì dòng lệch không bao giờ đóng |
| R4 | `DoiChieuKhoangAsync` danh sách mặc định (`:449-451`) — cũng là danh sách đối chiếu lại **trong** `ClosePeriodAsync` | `{ BanHang, TonKho }` | gồm **mọi** projection `REP-003` (thiếu ⇒ dòng lệch `REP-003` không được so lại lúc chốt ⇒ chặn vĩnh viễn, `D-578` (3)) |
| R5 | `KhoangChot.KiemRebuildTonKho` (`KhoangChot.cs:67-76`) | chỉ chặn `TonKho` ngày quá khứ | projection `REP-003` **không** bị chặn ở ngày quá khứ (dựng lại từ sổ cái); rebuild `TonKhoNgay`/`VongQuay` có `ToDate ≥ hôm nay` ⇒ `0002` (dùng lại `KhoangChot.KiemDaKetThuc`, `KhoangChot.cs:52-61`): ngày chưa hết thì chưa có số cuối ngày |
| R6 | `ReportAdminAppService.StartRebuildAsync` `soNgay` (`:126-128`) | `TonKho ? 1 : số ngày khoảng` | `switch`: projection `REP-003` ⇒ số **ngày** của khoảng, kể cả `VongQuay`: ngày D ghi các kỳ có `PeriodEnd = D`, ngày không phải cuối kỳ thì ghi 0 dòng. Muốn dựng lại một kỳ, khoảng rebuild phải chứa **ngày cuối** kỳ đó (`D-723` (2)) |
| R7 | CHECK `CK_RepRunLogs_Projection_HopLe` và `CK_RepConsistencyChecks_Projection_HopLe` = `Projection IN (0, 1)` (`ReportingDbContextModelCreatingExtensions.cs:246,277`) | chặn giá trị mới ⇒ `23514` ở lượt đầu | migration EF **nới** miền thành `IN (0, …, 4)` (additive); `MismatchKind` (`:278`) nới tới `6` vì thêm `SoLuong = 5`, `GiaTri = 6` |
| R8 | `ReportAdminAppService.ResumeRebuildAsync` (`:148-154`) và hàng đợi của `ReportRebuildWorker` (`:53`) | không kiểm `JobName`: mọi lượt `Queued` đều chạy như rebuild từng ngày liền nhau | cả hai chỉ nhận `JobName = Rebuild` (§12) |
| R9 | `ReportRebuildWorker.cs:191-200` đặt gauge độ trễ từ `RptWatermarks` | chạy cho **mọi** projection | projection `REP-003` bỏ nhánh này, nếu không một lượt rebuild ghi đè gauge của làn bằng mốc của `REP-002` (§13) |
| R10 | `ClosePeriodAsync` đếm dòng lệch mở (`ReportAdminAppService.cs:277-278`) | không lọc projection | khi tắt công tắc `Reporting:BaoCaoTonKhoKenh` (§9) thì chỉ đếm projection `< 2` |

Đỏ khi vi phạm: R1–R7, R9, R10 ở TC-46, R8 ở TC-07.

```mermaid
stateDiagram-v2
    [*] --> Queued : «rebuild xếp hàng hoặc job có việc»
    Queued --> Running : «BatDau — worker giành khoá»
    Running --> Running : «GhiCuaSo — một ngày đã commit»
    Running --> Succeeded : «HoanTat — đủ WindowsTotal»
    Running --> PartiallySucceeded : «MotPhan — đứt giữa khoảng»
    Running --> Failed : «ThatBai — ghi LastErrorCode»
    PartiallySucceeded --> Queued : «YeuCauChayLai — chỉ lượt Rebuild, có checkpoint»
    Failed --> Queued : «YeuCauChayLai — chỉ lượt Rebuild, có checkpoint»
    Succeeded --> [*]
```

**Bảng chuyển trạng thái & guard (as-built — mọi chuyển sai **ném** `eCommerce:Reports:0015`, không im lặng):**

| Từ | Sang | Guard | Nếu vi phạm |
|---|---|---|---|
| `[*]` | `Queued` | `JobName ∈ {Rebuild, Reconcile, Aggregate}`, `FromDate ≤ ToDate`, lý do ≥ 10 ký tự, `IdempotencyKey` có (`RepRunLog.cs:79-137`) | `0001` / `0002` / `0016` |
| `Queued` | `Running` | `BatDau` (`:140-150`) | `0015` |
| `Running` | `Running` | `GhiCuaSo(ngay)`: ngày trong khoảng, `ngay > CheckpointDate` (cửa sổ đầu = `FromDate`), `WindowsDone < WindowsTotal` (`:156-193`) — gọi **trong cùng** UoW với dữ liệu của ngày đó, **trước** `CompleteAsync` (khuôn as-built `ReportRebuildWorker.cs:141-143`), để dữ liệu và checkpoint cùng commit | `0015` |
| `Running` | `Succeeded` | `WindowsDone == WindowsTotal` (`:196-210`) | `0015` |
| `Running` | `PartiallySucceeded` / `Failed` | lỗi giữa khoảng / lỗi toàn lượt; ghi `LastErrorCode` (`:213-240`; `D-275` (2) dòng lỗi ở UoW riêng) | `0015` |
| `Running` | `Succeeded` / `PartiallySucceeded` / `Failed` | ⬜ `WP-33` (`D-719`): lượt chết — không còn ai giữ khoá của lượt — được nhịp sau kết thúc theo số ngày đã xong, `LastErrorCode = LuotMatChu` (§12) | khoá đang có người giữ ⇒ dòng không đổi |
| `PartiallySucceeded`/`Failed` | `Queued` | `JobName = Rebuild` (⬜ `WP-33`, as-built chưa kiểm) **và** có `CheckpointDate` (`:243-259`) **và** không có lượt `Rebuild` khác cùng projection đang `Queued`/`Running` | sai `JobName` ⇒ `0015`; không checkpoint ⇒ `0017`; có lượt khác ⇒ `eCommerce:Lock:0001` kèm `runId` của lượt đó (⬜ `WP-33`) |
| `Succeeded` | *(bất kỳ)* | kết thúc — chạy lại = lượt **mới** | `0015` |

> ⚠️ **Đối chiếu lệch KHÔNG phải một trạng thái của lượt:** lệch ≠ 0 tạo dòng `RepConsistencyCheck` mở (`RepConsistencyCheck.cs:58-114`, `Delta = Actual − Expected`) — **lộ ra**, không tự sửa; chốt kỳ còn lệch mở ⇒ `0014`; đường đọc trả cờ `HasOpenMismatch` cho ngày đó (§6.1). Dòng **đóng** ở đúng một cửa: lần đối chiếu kế tiếp so được và khớp (`D-578`, BR-008). Đây là thay thế của nhánh "từ chối công bố" v0.3 (`D-575` (4)): *"nếu bỏ đối chiếu đi, ai biết số sai?"* — trả lời: dòng lệch + cờ + chặn chốt kỳ.

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Job tổng hợp / rebuild — vòng lặp mỗi ngày đích, một UoW một ngày (§12, `D-579` (2), `D-580`)

```mermaid
sequenceDiagram
    participant W as Job L1 L2 hoac rebuild
    participant L as Redis lock
    participant P as Port doc du lieu nguon
    participant SDB as PostgreSQL
    participant RM as Bang Rpt va Rep
    participant API as Report App Service

    W->>L: «TryAcquire report:aggregate hoac report:rebuild MOT lan, giu tu truoc pha 1 toi sau pha 3»
    alt «khong gianh duoc khoa»
        W->>W: «bo nhip — log + metric lock_skipped_total»
    else «gianh duoc khoa»
        W->>RM: «ket thuc luot Running cu khong con ai giu khoa, neu co»
        W->>P: «doc moc he thong trong cua so — CHI de lap tap ngay dich»
        P-->>W: «tap ngay dich D1, D2, D3 tang dan — khong ghi so doc o buoc nay»
        loop «moi ngay dich D theo thu tu tang dan»
            W->>SDB: «mo UoW rieng requiresNew cho D — khong long vao UoW ngoai»
            W->>SDB: «khoa dong luot roi kiem con la chu — khong con thi nem 0015»
            W->>SDB: «pg_advisory_xact_lock_shared ky chot theo tenant»
            W->>SDB: «khoa exclusive giu o tenant, projection, D — projection tang dan»
            W->>RM: «cong 0011 cho D — DaChot thi nem, rollback o D, dung luot»
            W->>P: «doc fact cua D SAU khi giu khoa, batch theo con tro»
            P-->>W: «so o D tinh sau khoa»
            W->>RM: «DELETE o D roi INSERT»
            W->>RM: «RepRunLog GhiCuaSo D trong cung UoW»
            W->>SDB: «commit UoW D — khoa giao dich tu nha»
        end
        Note over W,RM: «loi o D — rollback o D, ngay truoc da commit giu nguyen, ngay sau khong chay, rebuild PartiallySucceeded voi CheckpointDate la ngay cuoi da commit»
        W->>RM: «doi chieu L3 — lech khac 0 thi ghi RepConsistencyCheck mo»
    end
    API->>RM: «chi doc Rpt va Rep — khong cham bang giao dich»
    RM-->>API: «so lieu kem RunId va co doc»
```

### 4.2 Luồng dữ liệu & hai làn cập nhật

| Làn | Nguồn | Nhịp | Bảng đích | Độ trễ | Ghi chú |
|---|---|---|---|---|---|
| **L1 — Batch tồn kho** | `InvStockLedger` (append-only); **không** đọc `InvItems` (`D-721`) | 1 lần/ngày, 01:00–05:00 giờ VN | `RptInventoryDailySnapshots`, rồi `RptInventoryTurnover` | **T+1** | Cần **số dư cuối ngày** ⇒ không thể event-driven thuần. Có bút toán ghi muộn thì tính lại mọi ngày mở từ ngày sớm nhất bị chạm tới hôm qua (`D-721` (4)) |
| **L2 — Làn trong ngày (kênh)** | Nhóm tiền: `RptFactSalesLines` nguồn `DonHang`, đọc **sau** khi lượt `REP-002` commit (`D-720` (2)); nhóm đếm: đơn và lịch sử đơn. **Đúng một job** `D-172` (lookback 3 ngày) | **5 phút** (cấu hình **host**, trần < 15 phút — §9) | `RptChannelDailyPerformance` (dòng ngày hiện tại) | **< 15 phút** | Số trong ngày là **tạm tính** (`provisional` + `RunId` + thời điểm); consumer ETO chỉ là **tối ưu về sau** (D-178) |
| **L3 — Đối chiếu** | Nguồn (đọc lại theo cửa sổ) | 1 lần/ngày (đêm) sau L1/L2 | `RepConsistencyChecks` (dòng lệch mở) + `RepRunLog` `Reconcile` | T+1 | Bắt buộc — L2 luôn có thể trôi; lệch **lộ ra** + cờ đọc + chặn chốt kỳ (BR-008) |

> 📌 **Vì sao phải có L3:** `XC-002` chốt rằng sự kiện đi qua outbox/inbox và **có thể đến trùng hoặc sai thứ tự**; consumer bỏ qua bản cũ **có ghi log + metric** (`XC-002` §1 A4). ⇒ Số liệu kênh dựng thuần từ sự kiện **không thể** là nguồn sự thật. L3 là lưới an toàn: lệch ⇒ dòng `RepConsistencyCheck` mở, ngày đó mang cờ `HasOpenMismatch`, kỳ chứa nó **không chốt được** (`0014`) tới khi **rebuild rồi đối chiếu lại** (L3 kế, `POST reconciliation`, hoặc đối chiếu lại bên trong `ClosePeriodAsync`) so được và khớp ⇒ lõi đối chiếu đóng dòng (BR-008, `D-575` (4), `D-578`); rebuild một mình **không** đóng. 📌 **L2 lookback và kỳ chốt (`D-577`) — vì sao L2 KHÔNG đỏ:**
> **(1) Lookback = cửa sổ ĐỌC LẠI theo mốc hệ thống**, không phải tập ô: mỗi nhịp L2 đọc lại mọi thay đổi có mốc hệ thống trong `[min(now − lookback, mốc nhịp thành công trước − 15 phút), now]` (lookback: `D-172`, Setting, mặc định 3 ngày; cửa sổ dài ra khi job nghỉ lâu, nếu không Host dừng 4 ngày là mất ngày đầu). Đọc lại idempotent vì ô được xoá–chèn nguyên từ nguồn (`D-47`). **Tập ngày đích** (chỉ ngày mở; một ngoại lệ: ngày **dời** của sự kiện đếm mà cũng `DaChot` thì vẫn vào tập để cổng ném `0011`, xem (4)) là hợp của năm phần: (a) ngày của ô `RptAggDailySales` nguồn `DonHang` vừa được `REP-002` ghi lại (`AggregatedAtUtc`); (b) ngày `REP-003` đang có tiền mà ô `DonHang` **không còn dòng nào** (đơn huỷ, `REP-002` xoá ô mà không để lại mốc — `D-720` (3)); (c) ngày của đơn mới tạo, huỷ, hoàn và của lần hoàn tiền; (d) ngày fact của đơn vừa đổi trạng thái đối soát (cờ `CodUnreconciled`, `D-726`); (e) kỳ vừa chốt hoặc mở lại: mọi ngày gốc và ngày dời của sự kiện đếm thuộc kỳ đó (`D-577` (6)). **Không** lấy mọi ngày của cửa sổ ⇒ ngày không có gì đổi không qua cổng ⇒ **không** `0011`.
> **(2) Cấm** cài L2 chỉ nhặt "`>` mốc đã lưu" **không chồng**: mọi mốc là giờ máy chủ gán **trước** commit (`AggregatedAtUtc` của `REP-002`; `CreationTime` lúc `SaveChanges`) ⇒ giao dịch mốc nhỏ có thể commit **sau** lượt đã đọc mốc lớn ⇒ bỏ sót **im lặng**; cửa sổ chồng (= lookback) mới đúng. **Không** dùng `RptWatermark.LastAggregatedDate` cho L2 (kiểu **ngày**, `KhoangTongHop.XacDinh` chạy từ `mốc + 1` — `KhoangTongHop.cs:37-96`); mỗi làn lưu mốc giờ riêng ở `RptLaneMarks` (§5.2), **bắt buộc**: dùng để kéo dài cửa sổ ở (1) và cho gauge §13, không thay cửa sổ chồng.
> **(3) Ngày của nhóm tiền và nhóm đếm:** **nhóm tiền** không có luật ngày riêng: tập đơn và `BusinessDate` là của `RptFactSalesLines` nguồn `DonHang` đã commit (`D-720` (1)); `REP-003` **cấm** gọi `XepNgayGhiNhan`, so `ClosedAtUtc` hay đọc cờ `Reporting:DonHangTheoMocGiao` cho nhóm này. **Nhóm đếm và hoàn tiền** (không có fact): sự kiện có ngày gốc `d` thuộc kỳ `K` đang `DaChot` ⇒ **chỉ** dời sang ngày UTC+7 của mốc hệ thống khi mốc `> K.ClosedAtUtc` (`RepPeriodClose.cs:39`, gán ở `Chot` `:100-116`); mốc `≤ K.ClosedAtUtc` ⇒ ngày đích = `d`. **Không** so với "trạng thái `DaChot` lúc tổng hợp" (đọc lại sau chốt sẽ ra ngày khác ⇒ đếm hai lần). Luật nằm trong **một** hàm thuần `NgayDemSuKien` (⬜), dùng **cả** lúc lập tập ngày **lẫn** lúc tính lại một ô — **cấm** hai cài đặt.
> **(4) Kỳ đã chốt.** *Nhóm tiền:* fact nằm trong kỳ chốt ⇒ ô ngày đó đứng yên; fact đã vào mà `REP-003` chưa kịp tính lúc chốt ⇒ đối chiếu trong `ClosePeriodAsync` thấy lệch ⇒ `0014`, không chốt được (`D-720` (4)). *Nhóm đếm:* **ngày đích `DaChot` với mốc `≤ ClosedAtUtc`** ⇒ bỏ khỏi tập ô (không ghi gì vào ngày đó), **không** `0011`, log `Information` gộp (số sự kiện, kỳ) — không phải nới cổng (`D-572` (4)): sự kiện đã thuộc ảnh chốt theo định nghĩa. Commit lệch **sau** lúc chốt mà mốc `≤ ClosedAtUtc` (hiếm) **không** im lặng: L3 so lại ngày `DaChot` (chỉ đọc số ô) ⇒ **ghi** dòng lệch mở; công cụ drift (TC-36) chỉ **hiển thị** lệch, **0** ghi `Rep*`; người có `Reports.PeriodReopen` xử lý (P4). Ngày dời (mốc `> ClosedAtUtc`) mà **cũng** `DaChot` ⇒ `0011` (`D-567` (2)).
> ⚠️ Code L2 **không** đưa mọi ngày của cửa sổ qua cổng. Job `WP-32` đã tránh lỗi này bằng cách bỏ ngày `DaChot` chỉ vào lượt nhờ đọc lại (`TongHopBaoCaoService.ChonNgayDuocGhi`, `:313-338`); L2 tránh bằng tập ngày đích ở (1). Nếu đưa cả cửa sổ qua cổng thì ngày `DaChot` trong cửa sổ ⇒ `0011` ⇒ lượt dừng ở ngày đó (`D-580`), các ngày sau không bao giờ được ghi, **mỗi nhịp**. TC-45. ⚠️ L2 **tắt** (chưa làm kịp / đo tải vượt trần) ⇒ báo cáo ghi **T+1 trung thực**, **cấm** hiện số "trong ngày" (D-178).

> ⚠️ **`Rpt*` KHÔNG phải nguồn sự thật.** Nguồn sự thật vẫn là `InvStockLedger` (sổ cái kho append-only — `modules/Inventory/eCommerce.Inventory.Domain/StockLedger.cs:239–243`) và `OrdOrders`/`OrdOrderLines`. Read-model **được phép xoá và dựng lại**; nếu read-model và nguồn lệch ⇒ **nguồn đúng** (trừ khi chứng minh ngược lại được, và khi đó phải sửa nguồn, không sửa read-model).

---

## 5. Mô hình dữ liệu

### 5.1 ERD

**Không áp dụng dạng sơ đồ — lý do:** giới hạn **tối đa 3 sơ đồ Mermaid** cho tài liệu này (§2, §3, §4.1 đã dùng hết). Thay ERD bằng **quan hệ tường minh** dưới đây + Data Dictionary ở §5.2:

| Quan hệ | Kiểu | Khoá | Ghi chú |
|---|---|---|---|
| `RptInventoryDailySnapshots` / `RptInventoryTurnover` / `RptChannelDailyPerformance` **N—1** `RepRunLogs` (as-built `WP-26`) | tham chiếu **mềm** | `RunId` → `RepRunLogs.Id` | **0** FK (khuôn `RepConsistencyCheck.DetectedByRunId`, `RepConsistencyCheck.cs:44-45`); read-model dựng lại được, sổ lượt append-only (`D-575` (3)) |
| `RepConsistencyChecks` (as-built) **N—1** ngày của bảng `REP-003` | luận lý | `(TenantId, FactDate, Projection, FactKey)` | Dòng lệch mở của các `RepProjection` mới; đường đọc dùng để tính cờ `HasOpenMismatch` (§6.1) |
| `RptChannelDailyPerformance` (nhóm tiền) **≡** `RptAggDailySales` nguồn `DonHang` (`REP-002`) | đẳng thức cùng ngày | `(TenantId, BusinessDate)` | Cùng tập đơn + ngày vì cùng đọc fact `DonHang` (`D-573` (1), `D-720`); `Σ NetRevenueAmount = Revenue`, lệch 0 đồng (`D-574`) |
| `Rpt*` **N—1** `InvItems` / `OrdOrders` | **luận lý** (không FK) | `TenantId + WarehouseId + Sku` / `TenantId + ChannelCode + ChannelShopId` | Không FK vì read-model được `TRUNCATE`/dựng lại độc lập (D5) |

### 5.2 Data Dictionary

**Bảng `RptInventoryDailySnapshots`** — số dư & biến động **theo ngày** cho mỗi `(WarehouseId, Sku)`. Kiểu số lượng: `numeric(18,3)` (`D-31`; `StockLedgerEntry.QuantityDelta`/`BalanceAfter` là `decimal` — `modules/Inventory/eCommerce.Inventory.Domain/StockLedger.cs:254,257`). Nguồn: đọc `StockLedger` **theo từng kho** trong khoảng nửa mở `[đầu ngày, cuối ngày)`.

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✗ | khoá chính | |
| `TenantId` | `uuid` | ✓ | tenant | `NULL` = chạy ở host, như mọi bảng `Rpt*` đang có (ca `TC20`, `RepBatBienTests.cs:352`); UNIQUE dùng `NULLS NOT DISTINCT`. Áp cho cả ba bảng dưới |
| `BusinessDate` | `date` | ✗ | ngày nghiệp vụ (giờ VN) | Lưu **ngày**, không lưu timestamp ⇒ tránh lệch múi giờ |
| `WarehouseId` | `uuid` | ✗ | kho | |
| `Sku` | `varchar(64)` | ✗ | SKU | Khớp `InvItems.Sku` (cấu hình trong `modules/Inventory/eCommerce.Inventory.EntityFrameworkCore/InventoryDbContextModelCreatingExtensions.cs`) |
| `OpeningQty` | `numeric(18,3)` | ✗ | tồn đầu ngày | = tổng sổ cái trước đầu ngày D (`D-722`); bằng `ClosingOnHand` ngày trước, **trừ** ngày mở đầu tiên sau kỳ chốt khi có bút toán ghi lùi vào kỳ đó: số ngày mở theo sổ cái, ô kỳ chốt đứng yên, chỗ hở là dòng lệch mở ở kỳ chốt (§12) |
| `ReceiptQty` | `numeric(18,3)` | ✗ | nhập kho | `StockMovementType.Receipt` |
| `SaleQty` | `numeric(18,3)` | ✗ | xuất bán/giao | `Sale` (3) + `RetailSaleOut` (19, POS) + `ShippingOut` (11, phiếu `Mode=Delivery`); đọc theo `(BusinessDate, WarehouseId, Sku)` nửa khoảng ngày giờ VN, **không** `ABS`, **không** trừ trả lại (D-185) |
| `ReturnQty` | `numeric(18,3)` | ✗ | khách trả lại | `StockMovementType.CustomerReturn` |
| `AdjustmentDelta` | `numeric(18,3)` | ✗ | điều chỉnh kiểm kê (**độ lớn dương**; `Adjustment` luôn **cộng** vào `OnHand`) | `StockMovementType.Adjustment` — nhánh `+=` ở `StockLedger.cs:107–111` |
| `TransferInQty` / `TransferOutQty` | `numeric(18,3)` | ✗ | chuyển kho vào/ra (**đếm riêng**, không net) | `StockMovementType.TransferIn` / `TransferOut`; **cấm** `Transfer` (=6, legacy) (`D-170`) |
| `ClosingOnHand` | `numeric(18,3)` | ✗ | tồn cuối ngày | `OpeningQty + Σ (dấu theo MovementType) × QuantityDelta` của **chính kho** — dấu đúng như `InventoryItem.ApplyMovement` (`StockLedger.cs:103–180`); `QuantityDelta` lưu **độ lớn dương** (`StockPostingService.cs:184,187`) |
| `ClosingReserved` | `numeric(18,3)` | ✗ | đang giữ chỗ | Cộng dồn sổ cái tới hết ngày D, cùng một cách cho lần đầu và lần chạy lại (`D-721`): `Σ Reservation − Σ ReservationRelease`, mốc `OccurredAtUtc`. **Cấm** lấy `InvItems.Reserved` (chỉ có số hiện tại) |
| `ClosingAvailable` | `numeric(18,3)` | ✗ | khả dụng | `OnHand − Reserved − Transferring − Holding − Damaged` (`InventoryItem.Available`, `StockLedger.cs:72`, `D-27`), các chiều cộng dồn từ sổ cái tới hết ngày D: `Holding = Σ Hold − Σ HoldRelease`, `Damaged = Σ DamagedIn − Σ DamagedOut`, `Transferring = 0` vì không bút toán nào đổi chiều này (`D-721` (1)). Có chiều âm hoặc số này âm ⇒ `0006`, lượt lỗi (§12), không kẹp về `0` |
| `InventoryValueAmount` | `numeric(18,4)` | ✓ | giá trị tồn | ⬜ kế hoạch: `IRoundingPolicy.Round(Money.Cua(đơn giá vốn, VND) × ClosingOnHand)` — đơn giá = dòng `PrcCostPrices` đã duyệt có hiệu lực tại `BusinessDate` qua port `ICostPriceLookup` (`D-177`, cùng port + guard VND như `REP-002` §5.2.2), làm tròn **một lần** (`D-566` (2)). ⚠️ **NULL** + `CostMissing = true` khi không tra được — **không** `0` |
| `Currency` | `char(3)` | ✗ | tiền tệ của dòng | Quy ước `XC-001` §5.2; mỗi dòng **một** tiền tệ |
| `CostMissing` | `bool` | ✗ | thiếu giá vốn | BR-009; CHECK `CostMissing = (InventoryValueAmount IS NULL)`. Bảng **mới** (0 dòng cũ) ⇒ `NOT NULL` **không** `DEFAULT` — job luôn gán tường minh (khác `REP-002` §5.2.2: cột thêm vào bảng **đã có** dữ liệu nên cần `DEFAULT true`) |
| `LastAggregatedAtUtc` | `timestamptz` | ✗ | thời điểm ghi | Mọi thời điểm trong DB là **UTC** (quy ước `eCommerceDomainModule.cs:47–61`) |
| `RunId` | `uuid` | ✗ | lần chạy đã sinh dòng | Tham chiếu mềm `RepRunLogs.Id` (0 FK, `D-575` (3)) |

> 🔒 **Chuyển kho là HAI bút toán (`D-170`):** mỗi dòng phiếu chuyển sinh `TransferOut` (kho nguồn) + `TransferIn` (kho đích), cùng độ lớn dương và cùng `ReferenceLineId` (unique index `(ReferenceLineId, MovementType)` — `D-132`), nên read-model đọc **theo từng kho** chỉ thấy vế của kho đó. **Không** dựng `ClosingQty` chỉ từ các cột phân rã (`Receipt + … + TransferIn − TransferOut`): chúng là **tập con** (thiếu `ShippingOut`, `SupplierReturnOut`, `StocktakeGain/Loss`, `Hold*`…). **Nhưng cũng KHÔNG cộng thô** `QuantityDelta`: phải áp **dấu theo `MovementType`** đúng bảng `ApplyMovement` — cột lưu **độ lớn dương**, chiều do loại bút toán quyết định (`StockPostingService.cs:184,187`; quy ước dấu ở `TinhButToanChungTu.cs:10–13`); cộng thô sẽ **cộng** cả phần bán/xuất vào tồn cuối.

**Bảng `RptInventoryTurnover`** — chỉ tiêu luân chuyển **theo kỳ** (tuần/tháng/quý) cho mỗi (kho, SKU).

| Cột | Kiểu | Null? | Ý nghĩa | Công thức |
|---|---|---|---|---|
| `Id` | `uuid` | ✗ | khoá chính | |
| `TenantId` | `uuid` | ✓ | tenant | |
| `PeriodStart` / `PeriodEnd` | `date` | ✗ | kỳ | Tuần (thứ Hai tới Chủ nhật), tháng, quý dương lịch. Chỉ ghi kỳ **đã kết thúc** (`PeriodEnd` ≤ hôm qua, `D-723` (4)). **Ô = mọi kỳ có cùng `PeriodEnd`**: khoá ô, `DELETE`, cổng `0011`, ngày rebuild đều theo `PeriodEnd`, **không** theo `PeriodStart` (`D-723` (2)): ô `01/10` gồm cả tháng 10 lẫn quý 4 nên ghi quý 4 sẽ xoá dòng tháng 10 đã chốt |
| `WarehouseId` / `Sku` | `uuid` / `varchar(64)` | ✗ | phạm vi | |
| `OpeningQty` / `ClosingQty` | `numeric(18,3)` | ✗ | tồn đầu/cuối kỳ | Chép từ snapshot cuối ngày `PeriodStart − 1` / `PeriodEnd`; thiếu snapshot `PeriodStart − 1` thì lấy `OpeningQty` của ngày đầu tiên có snapshot trong kỳ, giá trị đầu kỳ `NULL`. Số lượng và giá trị đầu kỳ luôn cùng một dòng, kể cả dòng đã chốt ⇒ tồn đầu kỳ ở đây **có thể khác** `OpeningQty` của bảng ngày khi có bút toán ghi lùi vào kỳ chốt (`D-722` (3)) |
| `AverageQty` | `numeric(18,3)` | ✗ | tồn bình quân **2 đầu kỳ** | `(OpeningQty + ClosingQty) / 2` — **không** dùng trung bình cộng các ngày (tránh lệch khi thiếu ngày; tái lập được) (D-176) |
| `CogsAmount` | `numeric(18,4)` | ✓ | giá vốn hàng bán | Σ **tiền giá vốn dòng đã làm tròn** = Σ `IRoundingPolicy.Round(Money.Cua(CostUnitAmount, VND) × Quantity)` trên các dòng `RptFactSalesLines` của `(WarehouseId, Sku)` trong kỳ — `CostUnitAmount` là số **đã chụp** theo ngày bán (`numeric(18,4)`, chép nguyên), **không** tra lại `PrcCostPrices` (`D-177`, `D-566` (1)–(3)); **NULL** + `CostMissing` nếu **một** dòng thiếu giá vốn (không cộng phần còn lại — `D-569` (1)), **hoặc** khi SKU có ít nhất một dòng fact trống `WarehouseId` trong kỳ: lúc đó **mọi** dòng kho của SKU đều `NULL` + `CostMissing`, vì không biết phần bán đó thuộc kho nào (`D-724`) |
| `OpeningValueAmount` / `ClosingValueAmount` | `numeric(18,4)` | ✓ | giá trị tồn đầu / cuối kỳ | **Chép nguyên** `InventoryValueAmount` của **đúng** dòng snapshot đã cấp `OpeningQty` (cuối ngày `PeriodStart − 1`) / `ClosingQty` (cuối ngày `PeriodEnd`); **không** tra lại `PrcCostPrices`, **không** định giá lại theo giá cuối kỳ (`D-576` (2), `D-177`). `Qty = 0` ⇒ `0` **xác định** (không phải "0 thay không biết"); `Qty ≠ 0` mà snapshot `NULL` ⇒ thiếu giá vốn. **Không** lưu cột giá trị bình quân (tránh làm tròn phép `/2`). Số suy được giá vốn ⇒ chỉ trả qua `Reports.GrossMargin` (§9) |
| `TurnoverRatio` | `numeric(18,6)` | ✓ | vòng quay (số vòng, tiền/tiền) | `2 × CogsAmount / (OpeningValueAmount + ClosingValueAmount)` = giá vốn ÷ giá trị tồn bình quân 2 đầu kỳ — **không** làm tròn bước trung gian, chỉ làm tròn **kết quả** về `numeric(18,6)`; **NULL** khi `CostMissing` hoặc `OpeningValueAmount + ClosingValueAmount = 0`; một hàm thuần `TinhVongQuay` (`D-576` (1), thay một phần `D-176`) |
| `DaysOfInventory` | `int` | ✓ | ngày tồn kho | `SốNgàyKỳ / TurnoverRatio` — mẫu là `SốNgàyKỳ`, **không** `CoveredDays` (BR-013, `D-176`); **NULL** khi `TurnoverRatio` NULL **hoặc = 0** (có tồn mà không bán — không chia 0, `D-576` (1)). Về `int`: `decimal.Round(SốNgàyKỳ / TurnoverRatio, 0, MidpointRounding.AwayFromZero)` trong hàm thuần `TinhVongQuay` — cùng chiều làm tròn mặc định `XC-001` D4 (`AwayFromZero`); **không** cắt (`(int)` cắt về 0) — TC-28 (vii) |
| `MovementClass` | `int` | ✗ | `0=Fast · 1=Moving · 2=Slow · 3=Dead · 4=Unclassified` (`4` thêm **cuối** dải, `D-17`) | Thứ tự (`D-576` (4)): (i) `ClosingQty > 0` và `Σ SaleQty` kỳ `= 0` (`D-185`) ⇒ `Dead` — **chỉ cần số lượng**, không đợi giá vốn; (ii) `DaysOfInventory` có số ⇒ ngưỡng `MovementClassThresholds` (Setting) như cũ; (iii) còn lại (thiếu giá vốn, thiếu kho, giá trị tồn 2 đầu = 0) ⇒ `Unclassified` — **không** đoán `Fast`/`Moving` |
| `CoveredDays` | `int` | ✗ | số ngày **có** snapshot trong kỳ | 🔒 BR-013: nếu `CoveredDays < SốNgàyKỳ` ⇒ UI **phải** hiện banner "thiếu dữ liệu n ngày", **không** nội suy, `DaysOfInventory` **không** tính lại theo số ngày thực có (D-176) |
| `CostMissing` / `Currency` | `bool` / `char(3)` | ✗ | cờ + tiền tệ | **Một cờ, tất cả hoặc không** (`D-576` (3)): `true` khi **một** trong ba thiếu — `CogsAmount`, giá trị đầu kỳ, giá trị cuối kỳ — hoặc SKU có fact trống kho (`D-724`; lý do đọc ở DTO `FactLinesWithoutWarehouse`, 0 cột) ⇒ `CogsAmount`, `OpeningValueAmount`, `ClosingValueAmount`, `TurnoverRatio`, `DaysOfInventory` **cùng NULL**; CHECK ở bảng index dưới; `NOT NULL` không `DEFAULT` (bảng mới) |
| `RunId` | `uuid` | ✗ | truy vết | tham chiếu mềm `RepRunLogs.Id` |

Tập dòng của một kỳ = mọi (kho, SKU) có ít nhất một snapshot trong `[PeriodStart, PeriodEnd]`; bộ ghi và bộ so dùng chung **một** hàm lập tập này, nếu không kỳ sẽ kẹt `0014`.

**Bảng `RptChannelDailyPerformance`** — hiệu suất **ngày × kênh × shop**.

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✗ | khoá chính | |
| `TenantId` | `uuid` | ✓ | tenant | |
| `BusinessDate` | `date` | ✗ | ngày nghiệp vụ (UTC+7) | **Hai nhóm, hai mốc** (`D-573`): **nhóm tiền** (mọi cột tiền, `UnitsSold`, `RevenueOrderCount`, `AovAmount`, `CostMissing`, `SettlementPending`, `UnclassifiedTaxSkuCount`) = các cặp `(DocumentId, BusinessDate)` có trong `RptFactSalesLines` nguồn `DonHang` đã commit (`D-720` (1)). Tiền hàng, thuế, số lượng, giá vốn cộng từ dòng fact; kênh, shop, chiết khấu chứng từ, phí tra từ đơn theo `DocumentId`. `REP-003` **không** tự tính ngày; đơn có fact mà `Sales` không trả ⇒ ném `0005`; **nhóm đếm**: xem `GrossOrders`/`CancelledOrders`/`ReturnedOrders`. Một dòng có thể chỉ có nhóm tiền, chỉ nhóm đếm, hoặc cả hai |
| `ChannelCode` | `varchar(32)` | ✗ | mã kênh | Khớp `Order.ChannelCode` (`Order.cs:19`) và `Channel.Code` |
| `ChannelShopId` | `uuid` | ✓ | shop trên sàn | Giữ nghĩa `Order.ChannelShopId` (`Guid?`, `Order.cs:22`); unique index **`NULLS NOT DISTINCT`** — **bỏ** sentinel `Guid.Empty`; đơn không có shop ⇒ dòng `NULL` của **đúng** `ChannelCode`; **không** thêm cột `ChannelShopName` (tra `ChannelShop` lúc hiển thị) (D-180) |
| `GrossOrders` | `int` | ✗ | **đơn tạo trong ngày** | Số đơn có `Order.CreationTime` rơi vào ngày UTC+7 `BusinessDate`, mọi trạng thái (`D-573` (2)); `CreationTime` là giờ máy chủ lúc ghi ⇒ không lùi về quá khứ, không mở lại ô cũ. Nhãn UI/xuất "đơn tạo trong ngày" |
| `CancelledOrders` / `ReturnedOrders` | `int` | ✗ | **đơn huỷ / hoàn phát sinh trong ngày** (số **sự kiện**) | Đơn có dòng `OrderStatusHistory` **đầu tiên** (theo `CreationTime`, rồi `Id`; dòng ghi sau mà mang giờ sớm hơn không đổi ngày đã đếm) vào trạng thái huỷ / hoàn với `OccurredAtUtc` (append-only, `OrderStatusHistory.cs:55`) rơi vào ngày UTC+7 `BusinessDate` (`D-573` (3)) — **không** theo "trạng thái hiện tại của đơn tạo ngày D". Ánh xạ (`D-08` 4 trục, theo `OrderStateMachine.TinhTrangThaiSuyRa`, `OrderStateMachine.cs:275-319`): **huỷ** = trục kết thúc vào `ReturnStatus.Cancelled` (5) hoặc trục thực hiện vào 14, 15, 16; **hoàn** = trục thực hiện vào `Returned` (8) hoặc trục kết thúc vào `ReturnStatus.Returned` (4); trả một phần **không** tính. Ngày sự kiện thuộc kỳ `DaChot` **và** `OrderStatusHistory.CreationTime > ClosedAtUtc` của kỳ đó ⇒ đếm vào ngày UTC+7 của `CreationTime`; ngày đó cũng `DaChot` ⇒ `0011` (`D-572`); `CreationTime ≤ ClosedAtUtc` ⇒ đã thuộc ảnh chốt ⇒ bỏ khỏi tập ô, không `0011` (`D-577` (3)(4), hàm `NgayDemSuKien`). Thiếu dòng lịch sử ⇒ **không** đếm + log `Warning` gộp + metric (không đoán ngày). Tỉ lệ huỷ/hoàn kỳ = Σ sự kiện / Σ `GrossOrders` — nhãn "không phải tỉ lệ theo đợt đơn tạo" |
| `UnitsSold` | `numeric(18,3)` | ✗ | số lượng bán (nhóm tiền) | Σ số lượng dòng của tập đơn ghi nhận doanh thu (đơn huỷ/hoàn trước giao **không** vào tập — BR-011); `D-31` — khai `decimal` dù nguồn `OrderLine.Quantity` là `int` (`Order.cs:832`) |
| `RevenueOrderCount` | `int` | ✗ | **số đơn tính doanh thu** | Số đơn của nhóm tiền trong ô (`D-573` (4)); mẫu số **duy nhất** của AOV — **cấm** chia `GrossOrders` (khác tập đơn). Bảng mới ⇒ `NOT NULL`, không `DEFAULT` |
| `GrossRevenueAmount` | `numeric(18,4)` | ✗ | doanh thu gộp **không gồm thuế** | Σ `ThanhTienDongDonHang` = `UnitPrice×Quantity − DiscountAmount` (`modules/Reporting/eCommerce.Reporting.Application/AnhXaNguonBanHang.cs:112–120`) = Σ (`LineTotal − TaxAmount`); **cấm** dùng thẳng `OrderLine.LineTotal` vì nó **cộng** `TaxAmount` (`Order.cs:840`) |
| `DiscountAmount` | `numeric(18,4)` | ✗ | giảm giá | Σ chiết khấu **cấp chứng từ** `Order.DiscountTotal` (`Order.cs:158`) — **không** trừ lại chiết khấu dòng (đã nằm trong thành tiền dòng) |
| `TaxAmount` | `numeric(18,4)` | ✗ | thuế GTGT | Σ `OrderLine.TaxAmount` (**đã chốt** tại thời điểm bán — `XC-006` D3) |
| `ShippingCollectedAmount` | `numeric(18,4)` | ✗ | phí vận chuyển thu khách — **cột thông tin** | Khớp `Order.ShippingTotal`; **không** là số hạng của `NetRevenueAmount`, LG1, LG2, AOV (`D-574` (2)); luôn hiện cạnh hai cột lãi gộp (§10) |
| `ChannelFeeEstimatedAmount` | `numeric(18,4)` | ✓ | **phí sàn dự kiến** | Từ `Order.ChannelFeeAmount` (**nullable** — `Order.cs:167`) |
| `ChannelFeeActualAmount` | `numeric(18,4)` | ✓ | **phí sàn thực tế** | ⚠️ **Luôn NULL ở GĐ3** — `REC-002` chưa có; cờ `SettlementPending` |
| `NetRevenueAmount` | `numeric(18,4)` | ✗ | doanh thu ròng (chưa VAT, **chưa** gồm ship thu) | `GrossRevenueAmount − DiscountAmount` — **cùng định nghĩa + cùng số** `REP-002.RevenueNet` (`Revenue` của `RptAggDailySales` nguồn `DonHang` cùng ngày; as-built `Revenue` = Σ `ThanhTienDongDonHang` − chiết khấu chứng từ, **0** số hạng `ShippingTotal`, `AnhXaNguonBanHang.cs:68-120`), tính từ cùng dòng fact (`D-574` (1), `D-720`); **cấm** cài đặt thứ hai. Nhãn UI/xuất: *"chưa VAT, chưa gồm phí ship thu khách"* |
| `RefundAmount` | `numeric(18,4)` | ✗ | đã hoàn tiền | Σ `OrdRefunds.Amount` của các lần hoàn **thành công** (`Succeeded`), ngày = ngày UTC+7 của `OccurredAtUtc` lần hoàn, cùng luật kỳ chốt của nhóm đếm với mốc `CreationTime` (§4.2 (3)(4)); lần hoàn qua cổng có kết quả muộn vẫn được nhặt lại. Không có ⇒ `0` |
| `AovAmount` | `numeric(18,4)` | ✓ | giá trị đơn bình quân | `NetRevenueAmount / RevenueOrderCount` (chưa VAT, chưa ship thu — `D-574` (3)); **NULL** nếu `RevenueOrderCount = 0`; tổng kênh/kỳ tính lại `Σ Net / Σ RevenueOrderCount`, **không** bình quân các AOV ngày |
| `GrossMargin1Amount` | `numeric(18,4)` | ✓ | **lãi gộp 1** (trước phí sàn/ship) | `NetRevenueAmount − CogsAmount_ô`; `CogsAmount_ô` = Σ tiền giá vốn dòng đã làm tròn (`D-566` (2)(3)) của các dòng `RptFactSalesLines` có `DocumentId` = `OrderId` của các đơn trong ô (fact chưa có cột kênh — §15.2 F2); đơn của ô **chưa** có fact hoặc có **một** dòng thiếu giá vốn ⇒ **NULL** + `CostMissing`; **không** trừ VAT lần hai (D-181) |
| `GrossMargin2Amount` | `numeric(18,4)` | ✓ | **lãi gộp 2** (sau phí) | `GrossMargin1Amount − ChannelFee − Order.ShippingFeeActual` (`Order.cs:127`, đọc qua `IOrderReportReader` §6.1); phí/ship `NULL` ⇒ **không** cấn trừ (cấm bịa `0`); `SettlementPending` ⇒ nhãn *"tạm tính"* (D-181). **Lưu** ở grain ngày × kênh × shop (`D-181` (3) ĐÃ CHỐT): mọi số hạng là số cấp đơn đã có trong cùng ô ⇒ **không** phân bổ; thay thế cùng ô khi chạy lại ⇒ không cũ đi — khác `REP-002.GrossProfitAmount` (không lưu, `D-570` (1)) vì `REP-002` có cấp SKU phải phân bổ. **Đẳng thức** (`D-574` (3)): cùng ngày, mọi kênh/shop, không lọc SKU, không cờ `CostMissing`/`FeesNotAggregated`/`ReadModelBeforeGrossMargin` ⇒ `Σ GrossMargin2Amount = REP-002.GrossProfitAmount`, lệch 0 đồng. Nhãn: *"sau phí sàn và phí ship trả hãng; doanh thu ròng chưa gồm phí ship thu khách (xem cột Phí ship thu)"* |
| `ShippingFeeMissingCount` / `ChannelFeeMissingCount` | `int` | ✗ | số đơn trong ô **chưa có số phí** ship / phí sàn | ⬜ `D-692` (7), cùng định nghĩa `REP-002` §5.2.1: đơn có `ShippingFeeActual` trống; đơn có `ChannelShopId` mà `ChannelFeeAmount` trống. Phí `0` là đã biết, không đếm. Đếm trên tập đơn của `RevenueOrderCount`; tổng mọi kênh/shop trong ngày = hai cột cùng tên của `RptAggDailySales` nguồn `DonHang`. Chỉ để cảnh báo: **không** đổi `GrossMargin2Amount`, `SettlementPending`, `CostMissing` |
| `CostMissing` | `bool` | ✗ | thiếu giá vốn | `true` ⇒ **cả hai** cột lãi gộp `NULL` (D-181); CHECK `CostMissing = (GrossMargin1Amount IS NULL)` + `(GrossMargin1Amount IS NULL) = (GrossMargin2Amount IS NULL)`; `NOT NULL` không `DEFAULT` (bảng mới) |
| `SettlementPending` | `bool` | ✗ | chưa có settlement | **Chỉ** `true` khi kênh sàn (`Channel.Type = 1`) chưa có settlement; web/offline **false** + hai cột phí `NULL`; DB CHECK `SettlementPending OR ChannelFeeActualAmount IS NULL` (D-179) |
| `CodUnreconciled` | `bool` | ✗ | COD chưa đối soát | `true` khi tập đơn nhóm tiền của ô có đơn với `CodAmount` khác `0` **hoặc trống** (trống = chưa biết), **và** `ReconciliationStatus` là `AwaitingReconcile` hoặc `Mismatched` (`D-726`). Là nhãn, không phải số: đối chiếu L3 **không** so cờ này, ô kỳ chốt giữ cờ như lúc chốt. Nguồn: §7.4 |
| `UnclassifiedTaxSkuCount` | `int` | ✗ | số SKU trong kỳ **chưa phân loại thuế** | Liên kết gauge `tax_unclassified_skus` (`XC-006`) — hiệu suất kênh **có thể sai thuế** nếu > 0 |
| `Currency` | `char(3)` | ✗ | tiền tệ | 1 dòng = 1 tiền tệ; GĐ3 chỉ **VND** |
| `RunId` / `LastAggregatedAtUtc` | `uuid` / `timestamptz` | ✗ | truy vết | |

**Sổ lần chạy và lệch số — dùng as-built, KHÔNG tạo bảng mới (`D-575` (3)):** `RepRunLogs` (`RepRunLog.cs:18-75`: `JobName ∈ {Rebuild, Reconcile, Aggregate}`, `Projection`, `Status`, `FromDate/ToDate`, `WindowsTotal/Done`, `CheckpointDate`, `RowsWritten`, `Reason`, `CorrelationId`, `LastErrorCode`, `IdempotencyKey`) và `RepConsistencyChecks` (`RepConsistencyCheck.cs:17-51`: `FactDate`, `Projection`, `MismatchKind`, `FactKey`, `ExpectedValue/ActualValue/Delta`, `DetectedByRunId`, `ResolvedAtUtc`/`ResolvedBy`; unique partial `UX_RepConsistencyChecks_DangMo` chống trùng dòng mở). ⬜ `REP-003` thêm: ba giá trị `RepProjection` (§3); `RepMismatchKind` `SoLuong = 5`, `GiaTri = 6` ở **cuối** dải (as-built `SoDong/DoanhThu/SoChungTu/AnhTonKho/SuKienTre`, `RepEnums.cs:47-56`); cột **`RepRunLogs.AttemptNo int NOT NULL DEFAULT 0`** — số lần chạy, `BatDau` cộng 1, để chủ cũ của một lượt đã bị kết thúc rồi `resume` không ghi tiếp được (`D-719`, §12); **nới** hai CHECK có thật `CK_RepRunLogs_Projection_HopLe` và `CK_RepConsistencyChecks_Projection_HopLe` (`Projection IN (0, 1)`, `ReportingDbContextModelCreatingExtensions.cs:246,277`) — thiếu ⇒ `23514` ở lượt đầu — và `MismatchKind IN (0..4)` (`:278`); **mọi** điểm rẽ nhánh theo projection ở §3 (R1–R10). Đóng dòng khớp: dùng `RepConsistencyCheck.DongDoDoiChieuKhop` đã có (`:132`, `WP-32`, `D-696`). **Không** dựa `RepRunLogs` để chặn hai lượt ghi song song (`D-579`, §0.1 D7).

**Bảng `RptLaneMarks`** (⬜, chủ `Reporting`) — mốc của mỗi làn, một dòng cho mỗi `(TenantId, Projection)`: `ReadThroughUtc` (giờ **bắt đầu** nhịp thành công gần nhất) và `LastSuccessAtUtc` (giờ **kết thúc** nhịp đó), cả hai `timestamptz NULL`. Nhịp rỗng cũng cập nhật. Dùng cho hai việc: kéo dài cửa sổ đọc lại khi job nghỉ lâu (§4.2 (1)) và gauge độ trễ sống qua khởi động lại Host (§13). **Không** dùng lại `RptWatermarks`: cột `Nguon` ở đó lộ ra bộ lọc doanh thu của `REP-002`. UNIQUE `(TenantId, Projection)` `NULLS NOT DISTINCT`; CHECK `Projection IN (2, 3, 4)`.

**Index & ràng buộc** (cả ba UNIQUE khoá nghiệp vụ đều `NULLS NOT DISTINCT`, vì `TenantId` có thể trống)

| Loại | Bảng | Cột | Mục đích |
|---|---|---|---|
| **UNIQUE** | `RptInventoryDailySnapshots` | `(TenantId, BusinessDate, WarehouseId, Sku)` | ⭐ Khoá nghiệp vụ ⇒ **idempotency** (BR-003) |
| **UNIQUE** | `RptInventoryTurnover` | `(TenantId, PeriodStart, PeriodEnd, WarehouseId, Sku)` | idempotency; giữ `PeriodStart` vì tuần, tháng, quý có thể cùng `PeriodEnd` |
| **UNIQUE** | `RptChannelDailyPerformance` | `(TenantId, BusinessDate, ChannelCode, ChannelShopId)` | idempotency; `ChannelShopId` **nullable** (bỏ sentinel `Guid.Empty` — D-180) |
| **INDEX** | `RptInventoryDailySnapshots` | `(TenantId, WarehouseId, Sku, BusinessDate)` | lịch sử theo SKU |
| **INDEX** | `RptChannelDailyPerformance` | `(TenantId, ChannelCode, BusinessDate)` | so sánh kênh |
| **INDEX** | `RptInventoryTurnover` | `(TenantId, PeriodEnd, MovementClass)` | báo cáo hàng chậm/chết; `DELETE` ô theo `PeriodEnd` |
| **INDEX** (bảng nguồn, chủ là module nguồn) | `InvStockLedger` · `OrdOrders` · `OrdStatusHistory` | `(TenantId, CreationTime)` cho cả ba; thêm `(TenantId, OccurredAtUtc)` cho `InvStockLedger` | nhặt thay đổi trong cửa sổ đọc lại; phát sinh của một ngày (NFR-005) |
| **CHECK** | `RptInventoryDailySnapshots` | `ClosingOnHand >= 0 AND ClosingReserved >= 0` | khớp `InventoryItem.ApplyMovement` (ném khi âm — `StockLedger.cs:185–224`) |
| **CHECK** | `RptInventoryDailySnapshots` | `ClosingAvailable >= 0 AND ClosingAvailable <= ClosingOnHand - ClosingReserved` | `D-27`: đẳng thức chỉ đúng khi `Transferring/Holding/Damaged = 0` |
| **CHECK** | `RptInventoryTurnover` | `CostMissing = (CogsAmount IS NULL) AND CostMissing = (OpeningValueAmount IS NULL) AND CostMissing = (ClosingValueAmount IS NULL)` | **tất cả hoặc không** (`D-576` (3), khuôn `D-566` (1)): chặn cả "biết mà `NULL`" lẫn "thiếu mà có số"; **không** chặn `0` (giá vốn `0` hợp lệ) — vế "cấm `0` thay không biết" do job + TC-13/TC-39 |
| **CHECK** | `RptInventoryTurnover` | `NOT CostMissing OR (TurnoverRatio IS NULL AND DaysOfInventory IS NULL)` | thiếu giá vốn ⇒ không có vòng quay/ngày tồn (`D-576` (3)) |
| **CHECK** | `RptInventoryTurnover` | `MovementClass BETWEEN 0 AND 4` | miền giá trị gồm `4 = Unclassified` (`D-576` (4)) |
| Ghi chú | — | — | **Bỏ** CHECK `Status <> Published OR drift = 0` + 2 UNIQUE của `RptAggregationRuns` (v0.3): bảng đó không tồn tại; "không giấu lệch" do `RepConsistencyCheck` + `0014` + cờ đọc (`D-575` (4)) |
| **CHECK** | `RptInventoryDailySnapshots` | `CostMissing = (InventoryValueAmount IS NULL)` | như trên cho giá trị tồn |
| **CHECK** | `RptChannelDailyPerformance` | `CostMissing = (GrossMargin1Amount IS NULL)` và `(GrossMargin1Amount IS NULL) = (GrossMargin2Amount IS NULL)` | `NetRevenueAmount` luôn có số ⇒ LG1 `NULL` ⇔ thiếu giá vốn; LG2 `NULL` ⇔ LG1 `NULL` (D-181) |
| **CHECK** | `RptChannelDailyPerformance` | `SettlementPending OR ChannelFeeActualAmount IS NULL` | 🚨 thiếu settlement ⇒ cột phí thực tế **phải** NULL (D-179); "pending chỉ cho kênh sàn" do job bảo đảm + test (cần join `Channel`) |
| Ghi chú | `RptChannelDailyPerformance` | — | **Không** đặt `CHECK (NetRevenueAmount >= 0)`: hoàn tiền/điều chỉnh có thể làm âm hợp lệ (kế thừa `XC-001` §5.2) |

**Quy ước tiền trong read-model (liên kết `XC-001` §5.2):**

| Trường hợp | Cách làm |
|---|---|
| Tiền **bắt buộc** trong entity nghiệp vụ | `ComplexProperty` ⇒ 2 cột `<Ten>Amount`, `<Ten>Currency` (`XC-001` D6) |
| Tiền trong **read-model** (`Rpt*`) | Vì mỗi dòng có **một** tiền tệ dùng chung cho mọi cột tiền, dùng **`numeric(18,4)` cho từng cột + 1 cột `Currency char(3)`** ở cấp dòng ⇒ tránh nhân đôi số cột (một dòng có tới 8 cột tiền) |
| So sánh/đối soát tiền | **Chỉ** qua `Money.ToMinorUnits()`; **cấm** `==` trên `decimal` (`XC-001` BR-003) |

---

## 6. Hợp đồng API

### 6.1 Application Service

```csharp
namespace eCommerce.Reporting.Inventory;
using eCommerce.Kernel.Monetary;   // ⚠️ XC-001 — CHƯA có trong code (xem §15.2 F5b)

[Authorize(eCommerceConsts.Permissions.Reports.Default)]   // cấp class (D-270)
public interface IInventoryTurnoverReportAppService : IApplicationService
{
    /// Vòng quay & ngày tồn kho theo kỳ. CHỈ đọc RptInventoryTurnover (BR-001).
    /// [Reports.InventoryTurnover] — DTO KHÔNG có trường giá vốn (D-575 (2)).
    Task<PagedResultDto<InventoryTurnoverDto>> GetTurnoverAsync(GetInventoryTurnoverInput input);

    /// Cùng hàng + CogsAmount/OpeningValueAmount/ClosingValueAmount/InventoryValueAmount.
    /// [Reports.InventoryTurnover] + [Reports.GrossMargin] (D-568, D-575 (2), D-576 (5)).
    /// Cả hai method: kỳ chưa kết thúc ⇒ danh sách rỗng (D-723 (4)); DTO có FactLinesWithoutWarehouse int =
    /// số dòng bán trống kho của SKU trong kỳ, đếm lúc đọc, 0 cột (D-724 (3)).
    Task<PagedResultDto<InventoryTurnoverCostDto>> GetTurnoverCostAsync(GetInventoryTurnoverInput input);

    /// Tồn kho theo ngày (số lượng). [Reports.InventoryTurnover]. CHỈ đọc RptInventoryDailySnapshots.
    /// Bắt buộc có Sku, hoặc khoảng đúng một ngày; thiếu cả hai ⇒ 0002.
    Task<PagedResultDto<InventoryDailySnapshotDto>> GetDailySnapshotsAsync(GetInventoryDailyInput input);

    /// Hàng chậm / hàng chết (Slow | Dead) + SỐ SKU Unclassified có tồn > 0 (D-576 (4)).
    /// [Reports.InventoryTurnover]; xếp theo giá trị tồn chỉ ở bản có [Reports.GrossMargin].
    Task<SlowMovingStockPageDto> GetSlowMovingAsync(GetSlowMovingInput input);

    /// Phân bố tuổi tồn: 0-30 · 31-60 · 61-90 · 91-180 · > 180 ngày · KHÔNG RÕ TUỔI (UnknownAgeQty).
    /// Định nghĩa MỚI, chờ người ký (D-725); không ký thì KHÔNG tạo method này. Công thức ở dưới.
    Task<InventoryAgingDto> GetAgingAsync(GetInventoryAgingInput input);

    Task<IRemoteStreamContent> ExportAsync(ExportInventoryTurnoverInput input); // [Reports.Export]; cột giá vốn chỉ khi có thêm [Reports.GrossMargin]
}

namespace eCommerce.Reporting.Channels;

[Authorize(eCommerceConsts.Permissions.Reports.Default)]
public interface IChannelPerformanceReportAppService : IApplicationService
{
    /// Hiệu suất theo ngày × kênh × shop. [Reports.ChannelPerformance] — DTO KHÔNG có LG1/LG2 (D-575 (2)).
    Task<PagedResultDto<ChannelPerformanceDto>> GetDailyAsync(GetChannelPerformanceInput input);

    /// Cùng hàng + GrossMargin1Amount/GrossMargin2Amount. [Reports.ChannelPerformance] + [Reports.GrossMargin].
    Task<PagedResultDto<ChannelPerformanceMarginDto>> GetDailyMarginAsync(GetChannelPerformanceInput input);

    /// Tổng hợp kỳ + so sánh kênh, xếp theo **doanh thu ròng**; sắp theo "lãi gộp" (LG2, D-181) chỉ ở bản có [Reports.GrossMargin].
    Task<ChannelPerformanceSummaryDto> GetSummaryAsync(GetChannelPerformanceInput input);

    /// Chuỗi thời gian (ngày/tuần/tháng); chuỗi LG2 chỉ khi có [Reports.GrossMargin].
    Task<IReadOnlyList<ChannelTrendPointDto>> GetTrendAsync(GetChannelTrendInput input);

    Task<IRemoteStreamContent> ExportAsync(ExportChannelPerformanceInput input); // [Reports.Export]; cột LG chỉ khi có thêm [Reports.GrossMargin]
}

// Vận hành (chạy lại, đối chiếu, chốt kỳ, xem lượt/lệch): KHÔNG có app service riêng của REP-003 —
// dùng IReportAdminAppService as-built (WP-26) với RepProjection mới (D-575 (3)), SAU KHI sửa mọi
// điểm rẽ nhánh R1–R10 ở §3 (nếu không, rebuild/đối chiếu projection REP-003 rẽ vào nhánh REP-002/tồn kho).
// Riêng drift chỉ đọc (D-184): thêm một method GET vào nhóm đó, [Reports.DriftInspect].
```

🆕 **Tuổi tồn (`D-725`) — định nghĩa MỚI, chưa từng được ký, người có thể bỏ riêng mục này.** Theo từng (kho, SKU): lấy `ClosingOnHand` của ngày xem, trừ dần từ ngày nhập **gần nhất** trở về trước bằng `ReceiptQty + TransferInQty + ReturnQty` của `RptInventoryDailySnapshots`; tuổi = ngày xem − ngày nhập (giả định hàng nhập trước xuất trước). Phần còn dư khi hết lịch sử vào nhóm **"không rõ tuổi"**, không dồn vào `> 180`; tổng sáu nhóm = `ClosingOnHand`. Chỉ số lượng, không có tiền, tính lúc đọc, 0 cột; không phải phương pháp giá vốn (`D-177` giữ nguyên). Tuổi là số ngày nằm ở **kho đó**: chuyển kho hoặc khách trả thì tính lại từ đầu. Không ký ⇒ bỏ endpoint `aging`, các phần khác không đổi. TC-56.

**Luật gộp `NULL` ở tổng kỳ / xu hướng / xếp hạng / Excel (khuôn `D-569` (1), BR-009):** mọi số gộp từ nhiều ô — tổng kỳ/kênh của `GetSummaryAsync`, điểm tuần/tháng của `GetTrendAsync`, ô tổng theo kho/danh mục của vòng quay/giá trị tồn, dòng tổng trong tệp xuất — có **một** ô `CostMissing` trong phạm vi ⇒ tổng LG1/LG2/giá vốn/giá trị tồn = **`NULL`** + `CostMissing = true` + `CostMissingCellCount` (số ô thiếu). **Cấm** `SUM()` của PostgreSQL/LINQ trên cột nullable (bỏ qua `NULL` ⇒ ra số **thiếu** không cờ); tính bằng hàm thuần đếm ô thiếu trước. Xếp theo LG2: dòng `NULL` xuống **cuối** + nhãn *"không xếp được — thiếu giá vốn"*, **không** coi là `0`. AOV tổng giữ `Σ Net / Σ RevenueOrderCount` (không phụ thuộc giá vốn). Đỏ khi vi phạm: TC-39 (v), TC-43 (vi).

**Cổng đọc dữ liệu nguồn (⬜ kế hoạch; D3 — module nguồn khai và cài, Reporting chỉ gọi).** Chữ ký đầy đủ: `REP-003-arch` §6.2, §6.3.

| Cổng | Module chủ | Trả gì | Dùng cho | Chặn quét rộng |
|---|---|---|---|---|
| `IStockLedgerReportReader` | Inventory (`Application.Contracts`) | Số dư từng chiều của mọi (kho, SKU) trước một mốc giờ; phát sinh theo loại bút toán; giờ nghiệp vụ sớm nhất của các bút toán mới ghi | `RptInventoryDailySnapshots`, đối chiếu, drift | Phát sinh ≤ 24 giờ; số dư quét **một lần cho cả lượt** |
| `IOrderReportReader` | Sales (`Application.Contracts`) | Đơn theo id (kênh, shop, chiết khấu, ship thu, phí sàn, phí ship trả, COD, đối soát); sự kiện tạo/huỷ/hoàn; lần hoàn tiền; đơn vừa đổi trạng thái đối soát | `RptChannelDailyPerformance`, đối chiếu, drift | ≤ 1000 id một lần; sự kiện đọc theo trang ≤ 5000 |
| `IChannelDirectory` | ChannelHub (`Application.Contracts`) | Loại kênh, tên shop; **không** token hay trạng thái kết nối | `SettlementPending`; hiển thị tên shop | danh mục nhỏ |
| `IUnclassifiedTaxSkuLookup` | Reporting khai, `src/eCommerce.Application` cài | SKU chưa phân loại thuế trong tập đưa vào | `UnclassifiedTaxSkuCount` | theo tập SKU |
| `ICostPriceLookup` (đã có) | Pricing | Giá vốn đã duyệt theo ngày | `InventoryValueAmount` | theo tập SKU |

- Cổng của module nguồn không nhận `TenantId` (lấy từ bộ lọc tenant), không `[Authorize]`, không phải `IApplicationService`; đầu vào vượt giới hạn ⇒ `ArgumentException` **trước** mọi truy vấn.
- Cổng `Sales` trả **mốc giờ thô**, không trả `BusinessDate`: ngày của nhóm tiền lấy từ fact (`D-720`), ngày của nhóm đếm và hoàn tiền do hàm `NgayDemSuKien` của Reporting tính (§4.2 (3)). Đơn thiếu lịch sử huỷ/hoàn ⇒ không có sự kiện, log `Warning` gộp + metric.
- Dấu của từng loại bút toán lên từng chiều tồn nằm ở **một** hàm thuần của `Inventory`, cạnh `ApplyMovement`; loại lạ ⇒ ném (`D-721` (2)). **Không** dùng `DoiSoatTonKho.Dau`: hàm đó chỉ có dấu của `OnHand`.
- Trả hàng **sau** giao **không** viết lại ô ngày giao (`D-573` (1)).

**DTO — luật số giá vốn (⬜ kế hoạch, khớp `REP-002` §6.1 `GrossMarginReportDto`):**

- **8 trường giá vốn** (`InventoryValueAmount`, `CogsAmount`, `OpeningValueAmount`, `ClosingValueAmount`, `TurnoverRatio`, `DaysOfInventory`, `GrossMargin1Amount`, `GrossMargin2Amount`) là `decimal?`/`int?` và **chép nguyên** `NULL` từ read-model — **cấm** `?? 0`, `.GetValueOrDefault()` hay `.Value` không kiểm; tầng đọc **không** làm tròn lại (`D-566` (3)).
- **Tách DTO theo quyền (`D-575` (2), `D-576` (5)):** trường **suy được đơn giá vốn** (`InventoryValueAmount`, `CogsAmount`, `OpeningValueAmount`, `ClosingValueAmount`, `GrossMargin1Amount`, `GrossMargin2Amount`) **chỉ** có ở DTO của method có thêm `[Authorize(Reports.GrossMargin)]` (`*CostDto`/`*MarginDto`). DTO của method chỉ cần `Reports.InventoryTurnover`/`Reports.ChannelPerformance` **không có** các thuộc tính đó — **vắng mặt**, **không** trả `NULL` (vì `NULL` đã mang nghĩa "chưa biết", D9). `TurnoverRatio`, `DaysOfInventory`, số lượng, doanh thu, phí sàn và hai số đếm đơn chưa có số phí (`D-692`; tổng = Σ các ô) **ở lại** quyền xem; `FactLinesWithoutWarehouse` (`D-724`) có ở cả hai DTO vòng quay.
- **Cờ đọc tính lúc đọc** (0 cột, 0 migration): `ReadModelBeforeGrossMargin` (ô `RptAggDailySales` phí `NULL` ở ngày thuộc kỳ `DaChot`) và `FeesNotAggregated` (ô phí `NULL` ở kỳ mở/`DaMoLai`) theo quy tắc `D-571` (2); **`ReadModelBeforeChannelReport`** (`D-572` (2), khuôn trên): `true` ⇔ phạm vi đọc có ngày thuộc kỳ `DaChot` mà **không** có ô `REP-003` (kỳ chốt trước `WP-33`) ⇒ số `NULL` (**cấm** `0`), không nút tổng hợp lại; **`HasOpenMismatch`** (`D-575` (4)): `true` ⇔ phạm vi có ngày với dòng `RepConsistencyCheck` `ResolvedAtUtc IS NULL` của `RepProjection` `REP-003`. Các cờ chỉ đổi **nhãn** (§10), **không** đổi số: dòng có fact trước `WP-32` vẫn `NULL` + `CostMissing = true` (`DEFAULT true`, `REP-002` §5.2.2) vì CHECK §5.2 cần cặp đó — khác `REP-002` (không bật `CostMissing`) vì `REP-003` **lưu** cờ trên dòng.

### 6.2 REST endpoint (⬜ kế hoạch — controller tường minh cạnh `ReportsController`, nhóm `api/v1/reports/*`, `D-13`/`D-575` (2))

Mọi route nằm dưới `[Authorize(eCommerceConsts.Permissions.Reports.Default)]` cấp class (as-built `ReportsController.cs:19-22`); cột "Quyền" là quyền hẹp **thêm** ở action (AND).

| Method | Route | Quyền hẹp (thêm) | Mô tả |
|---|---|---|---|
| `GET` | `/api/v1/reports/inventory-turnover` | `eCommerce.Reports.InventoryTurnover` | vòng quay + ngày tồn kho — **không** trường giá vốn; kỳ chưa kết thúc ⇒ `200`, rỗng |
| `GET` | `/api/v1/reports/inventory-turnover/cost` | `Reports.InventoryTurnover` **+** `Reports.GrossMargin` | cùng hàng + `CogsAmount`/`OpeningValueAmount`/`ClosingValueAmount`/`InventoryValueAmount` |
| `GET` | `/api/v1/reports/inventory-turnover/daily-snapshots` | `Reports.InventoryTurnover` | tồn kho theo ngày (số lượng); bắt buộc có `sku` hoặc khoảng đúng một ngày, thiếu cả hai ⇒ `0002` |
| `GET` | `/api/v1/reports/inventory-turnover/slow-moving` | `Reports.InventoryTurnover` | hàng chậm/chết + số SKU `Unclassified` |
| `GET` | `/api/v1/reports/inventory-turnover/aging` | `Reports.InventoryTurnover` | phân bố tuổi tồn, gồm nhóm "không rõ tuổi" — **chỉ có khi người ký `D-725`** (§6.1) |
| `POST` | `/api/v1/reports/inventory-turnover/export` | `Reports.Export` (cột giá vốn: + `Reports.GrossMargin`) | xuất Excel lớn phía máy chủ (NFR-006); CSV màn hình nhỏ là client-side (`D-36`). Ô số `NULL` trong XLSX ⇒ ô **chuỗi** `"—"` + cột ghi chú lý do (`CostMissing`/cờ đọc), **không** ô số rỗng, **không** `0` — `"—"` để người đọc **thấy** ô thiếu (ô rỗng trông như "không có gì"); `SUM` của Excel bỏ qua cả ô rỗng lẫn ô chuỗi nên công thức người dùng tự đặt vẫn ra tổng thiếu ⇒ dòng tổng của tệp do máy chủ tính theo **luật gộp `NULL`** §6.1 (tổng `NULL` + cờ khi có ô thiếu), không để người dùng tự cộng — TC-39 (iv)(v) |
| `GET` | `/api/v1/reports/channel-performance` | `eCommerce.Reports.ChannelPerformance` | ngày × kênh × shop — **không** LG1/LG2 |
| `GET` | `/api/v1/reports/channel-performance/margin` | `Reports.ChannelPerformance` **+** `Reports.GrossMargin` | cùng hàng + LG1/LG2 |
| `GET` | `/api/v1/reports/channel-performance/summary` | `Reports.ChannelPerformance` | tổng hợp kỳ + so sánh kênh |
| `GET` | `/api/v1/reports/channel-performance/trend` | `Reports.ChannelPerformance` | xu hướng |
| `POST` | `/api/v1/reports/channel-performance/export` | `Reports.Export` (cột LG: + `Reports.GrossMargin`) | xuất Excel |
| `GET` | `/api/v1/reports/drift?projection=&tuNgay=&denNgay=` | `eCommerce.Reports.DriftInspect` | 🔍 **so sánh read-model ↔ nguồn** chỉ đọc, dùng chung hàm kiểm lệch với L3, tối đa 31 ngày, **0** ghi `Rep*`/`Rpt*`/watermark; **không** tái dùng `Rebuild`/`Reconcile` (`D-184` giữ nội dung, `D-575` (2) đổi tên + route) |
| — | `POST rebuild` · `POST reconciliation` · `POST period-close` · `GET rebuilds` · `GET consistency-checks` | as-built `Reports.Rebuild` / `Reconcile` / `PeriodClose` | **dùng lại** route vận hành `WP-26` (`ReportsController.cs:74-132`) với `RepProjection` mới — `REP-003` **không** thêm route vận hành, nhưng **phải** sửa điểm rẽ nhánh R1–R10 (§3) phía sau các route này; route as-built chỉ "dùng lại được" sau khi sửa |

> 🔒 **`[Authorize]` ở CẤP CLASS** cho **mọi** app service + controller (bất biến dự án; `src/eCommerce.Application/Channels/ChannelAppService.cs:21–28`).

**Mã lỗi nghiệp vụ** — **một** nơi `ReportingErrorCodes.cs` (`eCommerce:Reports:xxxx`) + map HTTP ở Host; **0** tiền tố `eCommerce:Reporting:*` (`D-575` (1)):

| Mã | Hằng | HTTP | Khi nào (`REP-003`) |
|---|---|---|---|
| `eCommerce:Lock:0001` | `KhongGianhDuocKhoa` (as-built) | `409` | khoá Redis bận (API) · hết hạn chờ advisory lock kỳ chốt (`D-572` (3)) · hết hạn chờ khoá ô (`D-579` (3)) · `resume` khi đang có lượt `Rebuild` khác cùng projection (kèm `runId` lượt đó; as-built lọt `403 eCommerce:Db:0001`). Hai `POST /rebuild` cùng lúc thì **không** lỗi: bên sau nhận lượt kia, `alreadyRequested = true` |
| `eCommerce:Reports:0002` / `0003` | `KhoangKhongHopLe` / `KhoangQuaDai` | `400` | khoảng sai / ngày tương lai / rebuild `TonKhoNgay`, `VongQuay` tới hôm nay (§3 R5) / tồn theo ngày thiếu `sku` · quá 366 ngày (drift: quá 31 ngày) |
| `eCommerce:Reports:0001` / `0005` / `0006` | `NguonKhongHopLe` / `DongMoCoi` / `TonKhoAm` (as-built) | lượt lỗi, không phải phản hồi API | kênh của đơn không có trong danh mục · đơn có fact mà `Sales` không trả · sổ cái cộng ra số âm (`D-721` (4)) |
| `eCommerce:Reports:0010` | `LanChayKhongTonTai` | `404` | lượt không có |
| `eCommerce:Reports:0011` | `KyDaChot` (`ReportingErrorCodes.cs:48`) | `409` | **mọi** ghi `Rpt*` của `REP-003` vào ngày thuộc kỳ `DaChot`, kể cả ô chưa có (`D-572` (1)); dòng vòng quay xét **`PeriodEnd`**: ngày đầu hay giữa kỳ đã chốt thì vẫn ghi (`D-723` (1)) |
| `eCommerce:Reports:0013` | `KhongHoTroRebuild` | `400` | projection không hỗ trợ rebuild khoảng (khuôn `D-272`); hoặc công tắc `Reporting:BaoCaoTonKhoKenh` đang tắt (§9) |
| `eCommerce:Reports:0014` | `ConLechChuaXuLy` | `409` | chốt kỳ khi còn dòng lệch mở (gồm lệch của `REP-003`, và kỳ đã kết thúc mà thiếu dòng vòng quay — `D-723` (3)) |
| `eCommerce:Reports:0015`–`0017` | `ChuyenTrangThaiKhongHopLe` · `ThieuLyDo` · `CheckpointKhongCo` | `409`/`400`/`409` | máy trạng thái `RepRunLog`; `0015` gồm cả `resume` lượt có `JobName ≠ Rebuild` (⬜ `WP-33`, §12) |
| `eCommerce:Reports:0018` *(as-built `WP-32`, `ReportingErrorCodes.cs:69`)* | `ThieuGiaVon` | `409` | thiếu giá vốn + `BatBuocCoGiaVon = true` — **cùng một hằng** với `REP-002` |
| `eCommerce:Reports:0021` *(as-built `WP-32`, `D-705`)* | `ChotKyKhiCoMocGiaoTat` | `409` | chốt kỳ khi cờ `Reporting:DonHangTheoMocGiao` tắt; `REP-003` không thêm nhánh. `0019`–`0020` đã giữ chỗ (`ReportingErrorCodes.cs:71`) |

> 📌 Số cho nghĩa **mới** (nếu có) = số trống kế tiếp **lúc code** (feature nào code trước cấp trước, `REP-002` §6.4); **cấm** dùng lại số đã có nghĩa. 🔶 Map HTTP từng mã chưa đối chiếu `AbpExceptionHttpStatusCodeOptions` — mã không map thành `403` (`ReportingErrorCodes.cs:8-9`).

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện **nhận vào** (consumer ETO — **tuỳ chọn**, tối ưu làn L2 về sau; D-178)

| ETO | Trạng thái trong code | Ai phát | Reporting dùng để | Chống trùng |
|---|---|---|---|---|
| `ChannelOrderPulledEto` | ✅ **có** — `modules/ChannelHub/eCommerce.ChannelHub.Application.Contracts/Events/ChannelEvents.cs:17–30` | ChannelHub | khởi tạo dòng kênh cho đơn sàn | `(TenantId, ChannelCode, ExternalOrderId)` là khoá nghiệp vụ; consumer (tối ưu sau) **tính lại cả ô** như L2 (`D-47` ②, không upsert từng dòng) nên xử lý trùng là vô hại (BR-003) |
| `ChannelShopTokenRefreshedEto` | ✅ **có** — cùng file `:44–52` | ChannelHub | **không** dùng cho số liệu (chỉ vận hành) | — |
| `OrderPlacedEto` / `OrderStatusChangedEto` / `RefundIssuedEto` | ⬜ **chưa có trong code — kế hoạch GĐ1 (`SAL-002`/`SAL-003`/`SAL-006`)** | Sales | cập nhật doanh thu/đơn huỷ/hoàn | `AggregateVersion` theo `OrderId` (`XC-002` §1 A4) |
| `StockMovementRecordedEto` | ⬜ **chưa có trong code — kế hoạch GĐ1 (`INV-001`)** | Inventory | cập nhật tồn **trong ngày** | `(TenantId, WarehouseId, Sku, OccurredAtUtc)` + `IdempotencyKey` |
| `SettlementBatchImportedEto` | ⬜ **chưa có trong code — `REC-002` thuộc GĐ5** (`07` :704; `D-179`) | Reconciliation | cập nhật **phí sàn thực tế** | `(TenantId, BatchId)` |

> 🔒 **GĐ3 KHÔNG phụ thuộc ETO để có làn trong ngày (D-178):** L2 làm tươi dòng ngày hiện tại bằng **đúng một job** `D-172` (5 phút, lookback 3 ngày, ABP Setting) — không consumer ETO bắt buộc. Consumer ETO (khi GĐ1 có) là **tối ưu thay thế**, additive, 0 đổi bảng/DTO. Cờ L2 **TẮT** ⇒ báo cáo ghi **T+1**, **không** hiện "trong ngày" giả.

### 7.2 Sự kiện **phát ra**

| ETO | Phát khi | Ai tiêu thụ | Ghi chú |
|---|---|---|---|
**Không áp dụng ở v1 — lý do:** hai ETO của v0.3 (`ReportingRunPublishedEto` khi `Validated → Published`, `ReportingReconciliationFailedEto` khi `Computed → Failed`) gắn với vòng đời publish đã **bỏ** (`D-575` (4)); as-built `WP-26` không phát ETO cho lượt chạy/lệch. Lệch lộ ra qua `RepConsistencyChecks` + metric `reporting_projection_failed_total` (§13) + cờ đọc. Muốn thông báo đẩy (Notifications) ⇒ câu mới; khi có thì payload **chỉ tham chiếu** (`RunId`, projection, ngày, `CorrelationId`), phát qua outbox cùng UoW (`XC-002` BR-001). `ACC-001` **không** tiêu thụ ETO: đọc read-model qua hợp đồng (D-183).

### 7.3 Gọi API **ra ngoài**

**Không áp dụng — lý do:** `REP-003` là báo cáo nội bộ; **không** gọi NCC, **không** gửi dữ liệu ra dịch vụ ngoài. Việc xuất file là **xuất file cục bộ** rồi kế toán tự dùng (giống cách `XC-006` §7.3 chốt cho Mẫu 01: *"xuất file Excel cho kế toán nộp, không gọi API cơ quan thuế"*).

### 7.4 ⚠️ Cảnh báo bảo mật & độ tin cậy của **nguồn dữ liệu** (kế thừa `SHP-002`/`SHP-003`/`SHP-004`)

Đây **không** phải rủi ro của riêng `REP-003`, nhưng `REP-003` **trực tiếp tiêu thụ** dữ liệu sinh ra từ các luồng đó ⇒ **phải** ghi rõ để không báo cáo số liệu "chắc chắn đúng" khi nguồn chưa chắc:

| # | Cảnh báo đã biết | Nguồn | Hệ quả cho `REP-003` |
|---|---|---|---|
| 1 | 🔴 **GHTK KHÔNG có HMAC** trên webhook — chỉ có `hash` trên URL ⇒ **có thể bị giả mạo**; phải dùng **IP allowlist + đối soát chủ động** | `docs/implementation-plan.md:199`, `:425`; `XC-002` §7.2 bảng biên vào | Cột COD/trạng thái giao hàng từ GHTK là **nguồn không xác thực mật mã** ⇒ báo cáo **phải** đánh cờ `CodUnreconciled = true` cho tới khi `REC-003` đối soát bằng file Excel theo "phiên". **Cấm** dùng số COD GHTK để kết luận doanh thu đã thu |
| 2 | 🟠 **GHN đổi COD cần OTP** ⇒ có **bước thủ công**, không tự động hoá 100 % | `docs/implementation-plan.md:199`, `:426` | Số COD sau khi đổi là **kết quả thao tác người** ⇒ cùng cờ `CodUnreconciled`; báo cáo **không** được coi là số cuối cùng cho kế toán |
| 3 | 🟠 **Đối soát COD không có API** — bảng kê là **file Excel tải thủ công** theo "phiên" | `docs/implementation-plan.md:200`, `:429` | `REP-003` **không** tự lấy được phí/COD thực tế; phải chờ `REC-003` import ⇒ BR-010 |
| 4 | 🟠 **Sàn TMĐT trả phí sàn/khuyến mãi theo settlement**, không theo đơn | `docs/implementation-plan.md:200` | `ChannelFeeEstimatedAmount` ≠ thực tế; chênh lệch là **bình thường**, không phải bug ⇒ UI phải hiện **cả hai** cột |

> 🔒 **Nguyên tắc rút ra:** *"Số liệu có nguồn chưa xác thực **phải** mang cờ tin cậy, không được trộn lẫn với số liệu đã đối soát."* Đây là lý do read-model có 3 cờ `CostMissing`, `SettlementPending`, `CodUnreconciled` — và UI **bắt buộc** hiển thị chúng (BR-013).

### 7.5 Idempotency ở **mọi biên vào**

| Biên vào | Idempotency key | Hàng rào DB | Ghi chú |
|---|---|---|---|
| Job tổng hợp (định kỳ) | as-built `RepIdempotency.AggregateRun(tenant, projection, runId)` (`RepIdempotency.cs:27-28`) — khoá **theo lượt** | UNIQUE khoá nghiệp vụ của bảng `Rpt*` + thay thế cả ô (`D-47` ②) | `XC-002` BR-004: chạy lại cùng ngày ⇒ cùng số (TC-09) |
| API chạy lại khoảng (rebuild `WP-26`) | as-built `RepIdempotency.Rebuild(projection, tenant, from, to, reason)` (`:15-16`) | UNIQUE `IdempotencyKey` của `RepRunLogs` (as-built) | Cùng khoảng + cùng lý do khi lượt còn `Queued` ⇒ trả lượt đó, không chèn (`D-575` (1) E1) |
| Consumer ETO (tối ưu L2 sau — D-178) | `{EventType}:{AggregateId}:{AggregateVersion}` (kế thừa `XC-002` BR-007) | **UNIQUE khoá nghiệp vụ** của dòng `Rpt*` | Xử lý trùng ⇒ tính lại cùng ô ⇒ vô hại |
| Nhận sự kiện settlement (`REC-002`, chưa có) | `{BatchId}:{LineNo}` | UNIQUE khoá nghiệp vụ | ⬜ chưa có trong code |
| Webhook hãng vận chuyển / callback | **Không thuộc `REP-003`** — thuộc `SHP-002`/`PaymentHub` | — | ⚠️ `REP-003` **chỉ tiêu thụ** kết quả; nhưng **phải** giữ cờ tin cậy (§7.4) |
| Xuất cho `ACC-001` | **Không có** khoá xuất của `REP-003` | Ghi vết + `SHA-256` ở `ACC-001` (`AccExportRuns`/`AccExportArtifacts` append-only) | `ACC-001` đọc read-model qua hợp đồng **chỉ đọc** `IReportFactReader` (in-process, không endpoint/quyền mới); cùng `RunId` ⇒ file + hash giống hệt (D-183) |

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | Đường **đọc** báo cáo **không** chạm bảng giao dịch | Kiến trúc module + **test quét mã nguồn** `TC-02` — quét theo **(lớp, method)** allow-list, không theo thư mục `modules/Reporting/**` (D-184; công cụ drift ở tầng tổng hợp, **không** mở rộng allow-list `D-175`) |
| 2 | Mỗi dòng read-model có **đúng một** bản ghi cho một khoá nghiệp vụ | **UNIQUE index** `NULLS NOT DISTINCT` (3 bảng số liệu ở §5.2) |
| 3 | Chạy lại cùng kỳ ⇒ kết quả **giống hệt** | Thay thế xác định cả ô (`D-47` ②) + **test hash** `TC-09` (NFR-011) + `TC-41` |
| 4 | Lệch read-model ↔ nguồn **không bị giấu**, và **không chặn mãi** khi đã hết | Dòng `RepConsistencyCheck` mở + cờ đọc `HasOpenMismatch` + chốt kỳ bị chặn `0014` (`D-575` (4)); **một cửa đóng** ở lõi `DoiChieuMotNgayAsync` khi đã so được và khớp, không so được ⇒ giữ mở (`D-578`) — TC-08 |
| 5 | Sổ lượt `RepRunLog` append-only; số kỳ `DaChot` không đổi sau băm | Máy trạng thái ném `0015` (TC-07/TC-10); cổng `0011` + advisory lock shared/exclusive (`D-572`) — TC-42 |
| 6 | **Tối đa một** người ghi một ô `(tenant, projection, ngày)` tại một thời điểm | Khoá giao dịch PostgreSQL **exclusive** "giữ ô" (`D-579`, §12) + hàng rào cuối UNIQUE khoá nghiệp vụ `Rpt*` (`23505` = lỗi thiết kế ⇒ rollback + `Error` + lượt `Failed`, `D-275`); khoá Redis chỉ là tối ưu — **không** dựa vào `RepRunLogs` (§0.1 D7) — TC-21, TC-47 |
| 7 | Tiền **luôn** là `decimal`; **không** `double`/`float`; **không** so `==` | Test reflection `TC-11` (kế thừa `XC-001` TC-11) + review |
| 8 | Thiếu dữ liệu ⇒ **cờ + `NULL`**, không bao giờ `0` — ở read-model, DTO, UI và tệp xuất | `CostMissing` / `SettlementPending` / `CodUnreconciled` + cặp CHECK `CostMissing = (<cột> IS NULL)` (§5.2) + `TC-13`/`TC-39` |
| 9 | Cách ly tenant ở **mọi** đường đọc kể cả xuất file | `IMultiTenant` + filter của ABP + `TC-12` (2 tenant) |
| 10 | Metric phát ra **nằm trong** registry | `eCommerceMetricNames.All` + test `TC-06` hiện có (`test/eCommerce.Tests/Observability/MetricsTests.cs`) |

### 8.2 Xử lý đồng cấp (concurrency)

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | 2 instance cùng chạy job cho cùng kỳ | Khoá Redis `report:aggregate:{tenant}:{projection}` ⇒ instance thứ hai bỏ nhịp (`TC-06`). **Không** dùng chung `report:tong-hop` của `REP-002`: L1 có thể chạy hàng chục phút, dùng chung thì doanh thu và số kênh bỏ nhịp theo. Redis mất giữa lượt ⇒ khoá ô tầng DB (`D-579`) tuần tự hoá từng ngày; UNIQUE `Rpt*` là hàng rào cuối |
| 2 | Job chạy lâu hơn TTL khoá | TTL **1800 s** so với NFR-002 < 5 phút cho một ngày. L1 tính lại nhiều ngày (bút toán ghi lùi xa) có thể lâu hơn; mất khoá giữa lượt thì khoá ô và bước kiểm "còn là chủ" (§12) vẫn chặn ghi chồng. **Vẫn** có metric `lock_ttl_exceeded_total{module=reporting}` để phát hiện (`XC-003` NFR-007) |
| 3 | Rebuild chạy **song song** với job L1/L2 trên cùng ô | **Không** cùng cơ chế #1: rebuild giữ `report:rebuild:{tenant}:{projection}`, job giữ `report:aggregate:{tenant}:{projection}` — **hai** khoá Redis khác nhau, cố ý không chặn nhau. Tuần tự hoá cùng ô bằng **khoá ô tầng DB** (`D-579`; `WP-32` đã làm cho ô `DonHang` ở mức cả tenant — `GiuDeGhiDonHangAsync`, không gian `3202`; khoá theo ngày của `REP-003` là ⬜ mới): mọi đường ghi `REP-003` giữ exclusive `(tenant, projection, ngày)` — mỗi UoW khoá ô của **một** ngày, ngày tăng dần **giữa** các UoW (`D-580`); bên đến sau **chờ**, rồi tính lại số từ nguồn sau khi giữ khoá. Hết hạn chờ (30 s, `ReportingOptions`) ⇒ `eCommerce:Lock:0001`: job bỏ nhịp, log `Warning` (**không** `Error` mỗi nhịp) + metric; rebuild ⇒ ngày đó lỗi, lượt `PartiallySucceeded` có checkpoint, `resume` được (`ReportRebuildWorker.cs:148-181`). TC-47 |
| 4 | L2 (job `D-172`) chạy **đồng thời** với job batch (L1/L3) cho cùng ngày | L1 và L2 ghi **khác bảng**, mỗi projection một khoá `report:aggregate:…`; cùng ô thì khoá ô lo. L3 chỉ đọc số và ghi dòng lệch, giữ khoá giao dịch đối chiếu (#14). Consumer ETO (tối ưu sau, D-178) khi làm sẽ phải thêm khoá riêng |
| 5 | Sự kiện đến **sai thứ tự** / đến muộn | So `AggregateVersion`/`OccurredAtUtc`; bản cũ hơn ⇒ **bỏ qua có log + metric** (`XC-002` §1 A4); L3 sẽ sửa trôi trong đêm |
| 6 | Redis chết | Lỗi **lúc xin khoá** ⇒ bỏ nhịp + log `Error`, nhịp sau thử lại (suy từ code, chưa đo). Mất Redis **giữa lượt**: khoá giao dịch tầng DB (shared kỳ chốt `D-572` (3) + exclusive giữ ô `D-579`) vẫn tuần tự hoá; UNIQUE `Rpt*` là hàng rào cuối. Đọc báo cáo không cần Redis |
| 7 | 2 người cùng bấm **export** | Đọc-only ⇒ không tranh chấp; chỉ giới hạn tần suất ở tầng API (rate limit) nếu cần |
| 8 | Ghi ô của ngày thuộc kỳ **`DaChot`**, và **chốt kỳ chen giữa** cổng và commit của lượt `REP-003` | ✅ chốt `D-572`; cổng và khoá kỳ chốt **đã có** từ `WP-32`, `REP-003` gọi lại (⬜). (1) **mọi** đường ghi `Rpt*` của `REP-003` (L1/L2/L3, lookback, rebuild, chụp tồn ngày quá khứ, rollup vòng quay) gọi cổng cho **mọi** ngày bị ghi (kể cả bao đóng #9) — cổng cho ngày D nằm **trong UoW của D**, **trước** `DELETE` ô D (`D-580`); ngày `DaChot` ⇒ **`0011`**, kể cả ô **chưa** có; rollback ô D, lượt **dừng** ở D (ngày trước đã commit giữ nguyên, ngày sau không chạy); **vòng quay** (`D-723` (1)(2), thay câu về rollup của `D-572` (1)): một UoW cho mọi kỳ có cùng `PeriodEnd`, khoá ô `(tenant, projection, PeriodEnd)`, `0011` khi và chỉ khi **`PeriodEnd`** thuộc kỳ `DaChot`. Chốt kỳ chen **giữa** hai UoW ngày ⇒ không chờ (khoá shared đã nhả lúc commit ngày trước); ô ngày đã commit giữ nguyên, ngày sau thấy `DaChot` ⇒ `0011` (fail-closed). (3) Cổng dùng chung là `ICongKyChot` (`ICongKyChot.cs:15-36`, cài đặt `CongKyChot.cs`): đường ghi gọi `GiuDeGhiAsync` (**shared**, không gian `3201`) **trong** transaction của UoW ghi rồi mới đọc kỳ `DaChot`; `ClosePeriodAsync` gọi `GiuDeChotAsync` (**exclusive**) ngay sau khoá Redis, **trước** khi đối chiếu và băm (`ReportAdminAppService.cs:207-219`, `:269-283`). Khoá tự nhả lúc commit/rollback ⇒ chốt kỳ chờ lượt ghi đang mở; lượt đến sau chờ rồi thấy `DaChot` ⇒ `0011`. Hết hạn chờ ⇒ **`eCommerce:Lock:0001`** (chốt kỳ 2 s; lượt ghi 30 s — `ReportingOptions.cs:28-32`), giới hạn bằng `SET LOCAL lock_timeout` (`CongKyChot.cs:107-123`; đã đo có hiệu lực với advisory lock trên PostgreSQL thật: `ReportingCongKyChotHostTests.cs:411`, `:444`). Băm kỳ **không** mở rộng phủ bảng `REP-003` trong WP-33 (`D-572` (4)) |
| 9 | Đơn **rời** báo cáo / sự kiện mới chạm ô ngày cũ | Mốc mỗi nhóm cố định sau khi ghi (`D-573` (5)) ⇒ ca "đổi ngày D′ → D" **không** còn ở trạng thái ổn định; giữ ca "rời ô". **Tập ô bị chạm** của một lượt = năm phần (a)–(e) ở §4.2 (1), gồm cả ngày mà fact `DonHang` không còn dòng nào (`D-720` (3)); thay thế **cả** ô của từng ngày đích (một UoW mỗi ngày, §12), không đếm đôi; mỗi ô tính lại **cả hai nhóm** từ nguồn của từng nhóm (`D-47`). UNIQUE của bảng `REP-003` có `BusinessDate` ⇒ một đơn chuyển ô giữa hai ngày **không** gây `23505`; `23505` chỉ đến từ hai người ghi **song song** cùng ô (#3). TC-41 |
| 10 | Rebuild `REP-002` (`report:rebuild:{tenant}:{projection}`) ghi lại fact **trong khi** lượt `REP-003` đọc fact để tính `CogsAmount` | Hai khoá khác nhau ⇒ chạy song song được (`TongHopBaoCaoService.cs:255-280`: rebuild chỉ giữ khoá kỳ chốt shared và khoá ghi `DonHang`). `REP-003` đọc fact đã commit (READ COMMITTED) ⇒ ô có thể lệch fact mới tới lượt sau; L3 đối chiếu `CogsAmount` ↔ Σ fact **lệch ⇒ dòng `RepConsistencyCheck` mở + cờ `HasOpenMismatch` + chặn chốt kỳ `0014`** (BR-008) — không âm thầm |
| 11 | **Commit lệch thứ tự** của sự kiện nguồn (mốc gán trước commit) | Giao dịch A có mốc `t1` commit **sau** giao dịch B có `t2 > t1` ⇒ L2 phải đọc lại theo **cửa sổ chồng** `[now − lookback, now]`, **cấm** chỉ "`>` mốc đã lưu" (`D-577` (2)); A rơi vào ô ở nhịp sau. Nhóm tiền: L2 đọc fact **sau** khi lượt `REP-002` commit (`D-720` (2)). Nhóm đếm: A commit **sau** lúc chốt kỳ mà mốc `≤ ClosedAtUtc` ⇒ không ghi vào ngày chốt, L3 ghi dòng lệch mở (drift chỉ hiển thị) (`D-577` (4)). TC-45 (iv) |
| 12 | **Kỳ chốt phủ hôm nay** — từ `WP-32` không chốt mới được nữa: `ToDate ≥ hôm nay` ⇒ `0002` (`D-712`, `KhoangChot.cs:52-61`); chỉ còn kỳ đã lỡ chốt từ trước | Đơn mới xác nhận: lượt `REP-002` ném `0011`, không có fact nên nhóm tiền của `REP-003` không ghi gì. Sự kiện **đếm** mới có mốc `> ClosedAtUtc` mà ngày mốc vẫn trong kỳ ⇒ `REP-003` ném `0011` (`D-720` (7)) **mỗi nhịp** tới khi mở kỳ — fail-closed đúng `D-567` (2), **không** nới (`D-577` (5)). ⬜ Nhãn vận hành: *"kỳ đã chốt phủ hôm nay — job báo cáo đang bị chặn, mở kỳ hoặc chờ sang kỳ sau"*. TC-45 (v) |
| 13 | **Mở lại rồi chốt lại kỳ** | `ClosedAtUtc` đổi ⇒ ngày đích của sự kiện đếm đã dời có thể đổi; L2 tự đưa các ngày đó vào tập ngày đích (`D-577` (6), §4.2 (1)(e)), không cần liệt kê tay |
| 14 | **Đối chiếu song song cùng ngày**: L3 / `POST reconciliation` ‖ đối chiếu lại trong `ClosePeriodAsync` | ✅ as-built `WP-32` (`D-696` (4)): cả hai đường giữ khoá giao dịch **exclusive** `ICongKyChot.GiuDeDoiChieuAsync` (không gian `3203`; `ReportAdminAppService.cs:269`, `:383`) tới commit, hết hạn ⇒ `Lock:0001`; `23505` ngoài khoá cũng ra `Lock:0001` (`:523-536`). L3 của `REP-003` **phải** đi qua cùng khoá. Ca đo: `ReportingCongKyChotHostTests.DoiChieu.cs:214-273` |

**Khoá phân tán dùng trong feature (bảng đăng ký bổ sung cho `XC-003` §5 — ⚠️ phải sửa `XC-003` trước khi code):**

| Tên do hàm sinh (**không** tiền tố) | Khoá thật trong Redis = cột "Khoá (mẫu)" của `XC-003` §5 | Hàm sinh khoá | Dùng cho | TTL đề xuất | Timeout | Chế độ khi bận |
|---|---|---|---|---|---|---|
| `report:tong-hop` (host) · `report:tong-hop:{tenantId}` (tenant) | `ecommerce:report:tong-hop` · `ecommerce:report:tong-hop:{tenantId}` | ✅ as-built `ReportingLockKeys.TongHopTheoTenant` (`ReportingLockKeys.cs:20-21`, `WP-32`) | lượt `REP-002`, **không đổi**; `REP-003` **không** dùng | — | — | `REP-002` |
| `report:aggregate:{tenantId}:{projection}` | `ecommerce:report:aggregate:…` | ⬜ kế hoạch — thành viên **mới** `ReportingLockKeys.Aggregate` | L1, L2 giữ suốt ba pha (§12); drift (D-184) thử lấy | **1800 s** | 30 s (job) / 2 s (drift) | `SkipIfBusy` (job) · bận ⇒ `eCommerce:Lock:0001` (drift, 0 mã lỗi mới) |
| `report:export:{tenantId}:{reportKind}:{from}:{to}` | `ecommerce:report:export:…` | ⬜ kế hoạch — `ReportingLockKeys.Export` (chưa có) | chống xuất trùng file lớn | **600 s** | 10 s | `SkipIfBusy` + trả file đã tạo nếu còn |

> 📌 **Quy ước hai cột (đi theo dòng khi trích sang `XC-003` §5):** cột 2 là khoá **thật** (khớp kiểu các dòng `ecommerce:inventory:…` của `XC-003` §5 :206); cột 1 là chuỗi hàm sinh **trả về** — tiền tố `ecommerce:` do `AbpDistributedLockOptions.KeyPrefix` cấp (`XC-003` §5.4), **cấm** đưa vào hàm sinh (tiền tố đôi). Đã kiểm tĩnh 24/11/2026: `eCommerceConsts.LockKeys.InventorySku` (`eCommerceConsts.cs:816–817`), `InventoryLockKeys.TheoSku` (`InventoryLockKeys.cs:16–17`), `ChannelHubConsts.LockKeys.*` (`ChannelHubConsts.cs:22–31`) và `ReportingLockKeys.*` (chú thích `ReportingLockKeys.cs:6-7`) đều **không** tiền tố. `XC-003` §5 hiện **0** dòng `report:*` (grep 20/12/2026) ⇒ phải bổ sung trước khi code (`docs/design-doc-guidelines.md:102`); đoạn `<module>` = **`report`** (`XC-003` D5). Khoá as-built khác của miền: `report:rebuild:…`, `report:period-close:…`, `report:reconciliation:…` (`ReportingLockKeys.cs:24-33`, thuộc `REP-001`). Khoá giao dịch PostgreSQL (không nằm trong Redis, `:39-45`): `3201` kỳ chốt · `3202` ghi `DonHang` · `3203` đối chiếu; ⬜ `REP-003` thêm `3204` giữ ô `(tenant, projection, ngày)` và `3205` giữ dòng lượt (`D-719`).

---

## 9. Phân quyền

Áp dụng nguyên tắc đã kiểm chứng ở Phase 0: **`[Authorize]` ở cấp class** (`src/eCommerce.Application/Channels/ChannelAppService.cs:21–28`) và **mọi permission phải khai báo tập trung**, nếu không ABP **luôn từ chối** ⇒ API trả `403` dù user có role admin (`src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:5–12`).

Mọi quyền `REP-003` có dạng **`eCommerce.Reports.<Tên>`**, là **con** của `Reports.Default` (AND với `[Authorize(Reports.Default)]` cấp class — khuôn `D-270`), khai **hai nơi** (`eCommerceConsts` + `AddChild`), mặc định **chỉ** role `admin` tenant qua `DbMigrator` (`D-575` (2)). **Chỉ thu hẹp, không mở rộng.**

| Permission | Thay tên v0.3 | Ai (vai đề xuất — admin tenant gán) | Việc | Ghi chú |
|---|---|---|---|---|
| `eCommerce.Reports.InventoryTurnover` | `…Reporting.InventoryTurnover.View` | Quản lý kho, vận hành, kế toán | vòng quay/ngày tồn/aging/hàng chậm (số lượng, `TurnoverRatio`, `DaysOfInventory`) | DTO **không** có trường giá vốn |
| `eCommerce.Reports.ChannelPerformance` | `…Reporting.ChannelPerformance.View` | Quản lý kênh, kinh doanh | hiệu suất kênh (doanh thu, phí sàn, số đơn, AOV) | DTO **không** có LG1/LG2 |
| `eCommerce.Reports.GrossMargin` (**tái dùng** `D-568`) | — | Kế toán trưởng | **mọi** trường suy được đơn giá vốn: `InventoryValueAmount`, `CogsAmount`, `OpeningValueAmount`, `ClosingValueAmount`, `GrossMargin1Amount`, `GrossMargin2Amount` (`D-575` (2), `D-576` (5)) | **Không** tạo quyền giá vốn thứ hai; thiếu ⇒ `403` ở method `*Cost`/`*Margin` |
| `eCommerce.Reports.Rebuild` / `Reports.Reconcile` (as-built `eCommerceConsts.cs:352,361`) | `…Reporting.Aggregation.Manage` (tách theo hành động) | Vận hành kỹ thuật | chạy lại khoảng / đối chiếu có ghi dòng lệch | 🔒 ghi `Rpt*`/`Rep*` ⇒ audit ABP |
| `eCommerce.Reports.DriftInspect` | `…Reporting.Aggregation.Inspect` (`D-184`) | **Admin tenant mặc định** | xem **drift** read-model ↔ nguồn (chỉ đọc) | **Giữ nội dung** `D-184`: GET, 0 ghi, **không** tái dùng `Rebuild`/`Reconcile`; chỉ đổi tên + route (`D-575` (2)) |
| `eCommerce.Reports.Export` | `…Reporting.Export` | Kế toán trưởng + quản lý kênh | xuất Excel lớn phía máy chủ | Cột giá vốn/LG trong tệp chỉ khi có **thêm** `Reports.GrossMargin` |

**Khai báo bổ sung (bắt buộc, cùng PR với code):**

```csharp
// src/eCommerce.Domain.Shared/eCommerceConsts.cs — THÊM vào lớp Reports as-built (:340-361), KHÔNG tạo lớp Reporting
public const string InventoryTurnover  = Default + ".InventoryTurnover";
public const string ChannelPerformance = Default + ".ChannelPerformance";
public const string DriftInspect       = Default + ".DriftInspect";   // D-184 + D-575 (2)
public const string Export             = Default + ".Export";
// GrossMargin: hằng của D-568 (REP-002/WP-32) — dùng chung, không khai lần hai.
// + reports.AddChild(...) tương ứng trong eCommercePermissionDefinitionProvider (cạnh 4 quyền D-270)
```

> 📌 Tên cấu hình dùng tiền tố `Reporting:*` để không dùng lại nhóm `eCommerce.Reporting.*` đã bỏ (`D-575`); nghĩa `D-178`/`D-182` giữ nguyên. **As-built từ `WP-32`** (`ReportingSettingDefinitionProvider.cs:55-76`): ABP Setting `Reporting.LookbackNgay` (3, theo tenant), `Reporting.StaleSeconds` (900, theo tenant), `Reporting.NhipJobPhut` (5, chỉ toàn hệ thống; worker đọc lại ở cuối mỗi nhịp, `ReportingAggregationWorker.cs:155-171`); `GioLechUtc` và hạn chờ khoá vẫn ở `ReportingOptions`. Ba dòng đầu dưới là Setting **mới** (⬜), khai thêm vào provider này. Nhịp L2 dùng luôn `Reporting.NhipJobPhut`, **không** khai khoá thứ hai.

**Cấu hình (Setting theo tenant có audit khi đổi — kế thừa `XC-001` BR-004; công tắc cuối bảng là cấu hình host):**

| Setting | Kiểu | Mặc định | Ai đổi |
|---|---|---|---|
| `Reporting.MovementClassThresholds` | chuỗi ngưỡng ngày tồn (`30,90,180`) | `30,90,180` | Kế toán trưởng — sai định dạng ⇒ mặc định + log `Warning` |
| `Reporting.DetailRetentionMonths` | `int` | `0` = **TẮT** (giữ vô hạn; `24` là **đề xuất**, chờ kế toán — D-182) | Host admin — `<= 0` không xoá, âm/không parse ⇒ **NÉM**; job dọn hằng tháng **dry-run mặc định** |
| `Reporting.KenhTrongNgay` | `bool` | `true` | Vận hành — công tắc làn L2 (D-178). Tắt, **hoặc** nhịp job (`Reporting.NhipJobPhut`, cho phép tới 1440) ≥ 15 phút ⇒ số kênh chạy cùng L1, báo cáo ghi T+1 |
| `Reporting:BaoCaoTonKhoKenh` (**host**, `ReportingOptions`) | `bool` | `true` | Vận hành host — công tắc lùi của cả `REP-003` (§11): tắt ⇒ L1/L2/L3 của `REP-003` dừng, rebuild ba projection mới ⇒ `0013`, chốt kỳ trở lại như trước `WP-33` |
| `Reporting:PhuongPhapGiaVon` (của **Pricing**/`PRC-001`; Reporting **không** đọc) | `string` | `BinhQuanGiaQuyenDiDong` | Kế toán trưởng — v1 chỉ **một** giá trị hợp lệ; giá trị khác (`FIFO`…) ⇒ job **NÉM** khi khởi động (fail-closed, D-177) |

---

## 10. UI Mockup & mapping dữ liệu

**Menu Reporting** (thuộc `WEB-001` — ⚠️ **project `eCommerce.Web` chưa tồn tại trong `src/`**): 3 màn hình + 1 màn hình vận hành.

| Vùng UI | Thành phần | Dữ liệu | Nguồn | Quy tắc hiển thị |
|---|---|---|---|---|
| **Tồn kho luân chuyển** | bảng + bộ lọc (kỳ, kho, danh mục, phân loại vòng quay) | SKU, tồn đầu/cuối, tồn bình quân, **vòng quay**, **ngày tồn kho**, `MovementClass`, `CoveredDays`; **cột tiền** (giá vốn, giá trị tồn đầu/cuối) **chỉ** khi có `Reports.GrossMargin` (gọi `/cost`) | `RptInventoryTurnover` | Nhãn **độ trễ T+1**; `CostMissing` ⇒ cột giá vốn/giá trị/vòng quay/ngày tồn hiện **"— chưa có giá vốn"** (không hiện `0`, kể cả ô tổng, biểu đồ và CSV); `MovementClass = Unclassified` ⇒ nhãn *"chưa phân loại — thiếu giá vốn"* (`D-576` (4)); `FactLinesWithoutWarehouse > 0` ⇒ thay cả hai nhãn trên bằng ***"chưa biết đơn xuất từ kho nào"***, kể cả tệp xuất (`D-724`; nhãn cũ khiến người dùng đi nhập giá vốn mà không hết); chọn kỳ đang chạy ⇒ *"kỳ chưa kết thúc, có số từ ngày {PeriodEnd + 1}"*, không hiện `0` (`D-723` (4)); `ReadModelBeforeGrossMargin` ⇒ nhãn `D-571` (5) thay nhãn PRC-001, **không** nút "tổng hợp lại"; `FeesNotAggregated` ⇒ *"cần tổng hợp lại khoảng này"*; `ReadModelBeforeChannelReport` ⇒ *"kỳ đã chốt trước khi có báo cáo này"*, số **"—"**, **không** nút tổng hợp lại (`D-572` (2)); `HasOpenMismatch` ⇒ cảnh báo *"ngày có lệch với dữ liệu gốc đang mở — số có thể sai, xem Vận hành"* (`D-575` (4)); `CoveredDays < SốNgàyKỳ` ⇒ banner *"thiếu dữ liệu n ngày trong kỳ"*, **không** nội suy (D-176) |
| **Tồn kho theo ngày** | biểu đồ đường + bảng | `ClosingOnHand`, `ClosingReserved`, `ClosingAvailable` | `RptInventoryDailySnapshots` | Trục ngày theo **giờ VN**; tooltip ghi `LastAggregatedAtUtc` |
| **Hàng chậm / hàng chết** | bảng xếp hạng | SKU, `DaysOfInventory`, `MovementClass`; giá trị tồn chỉ khi có `Reports.GrossMargin` + **dòng tóm tắt số SKU `Unclassified` có tồn > 0** | `RptInventoryTurnover` | Có `Reports.GrossMargin` ⇒ sắp theo **giá trị tồn giảm dần**; không có ⇒ sắp theo `DaysOfInventory` giảm dần; **không** giấu SKU `Unclassified` (`D-576` (4)) |
| **Tuổi tồn** 🆕 (chỉ khi người ký `D-725`) | bảng/biểu đồ cột | số lượng theo sáu nhóm tuổi, gồm "không rõ tuổi" | `RptInventoryDailySnapshots` | Ghi câu *"tuổi tính theo từng kho; chuyển kho hoặc khách trả thì tính lại từ đầu"*; không có cột tiền |
| **Hiệu suất kênh** | bảng + so sánh | đơn tạo trong ngày / đơn huỷ–hoàn phát sinh trong ngày, SL bán, doanh thu gộp, giảm giá, thuế, **phí ship thu**, **phí sàn dự kiến**, **phí sàn thực tế**, doanh thu ròng, số đơn tính doanh thu, AOV; **lãi gộp 1/2** chỉ khi có `Reports.GrossMargin` | `RptChannelDailyPerformance` | Nhãn bắt buộc (`D-573`, `D-574` (4)): "Đơn tạo trong ngày" · "Đơn huỷ/hoàn phát sinh trong ngày" · "Doanh thu ròng — chưa VAT, chưa gồm phí ship thu khách" · "AOV — doanh thu ròng / số đơn tính doanh thu" · "Lãi gộp 2 — sau phí sàn và phí ship trả hãng; doanh thu ròng chưa gồm phí ship thu khách (xem cột Phí ship thu)"; cột **Phí ship thu** luôn hiện cạnh hai cột lãi gộp (cả Excel/CSV); tỉ lệ huỷ/hoàn ghi "không phải tỉ lệ theo đợt đơn tạo"; 2 cột phí sàn **luôn hiện cạnh nhau**; cột thực tế `NULL` ⇒ hiện **"—"** + nhãn *"chờ settlement (REC-002)"*, **không** ẩn cột, **không** hiện `0`; hai cột lãi gộp **luôn cạnh nhau** (nhãn *"Lãi gộp 1 (trước phí)"* / *"Lãi gộp 2 (sau phí)"*), `CostMissing` ⇒ cả hai **"—"** (không `0`, cùng nhãn nguyên nhân như dòng "Tồn kho luân chuyển"), `SettlementPending` ⇒ LG2 nhãn *"tạm tính"*; số đơn chưa có số phí > 0 ⇒ cạnh LG2 hiện **cùng nhãn** `REP-002` §10 (*"n/m đơn chưa có số phí ship"*, m = `RevenueOrderCount`; *"n đơn sàn chưa có số phí sàn"*; *"lãi gộp đang cao hơn thật nếu các đơn này có phí"* — `D-692` (7), TC-49), cả trong tệp xuất; `UnclassifiedTaxSkuCount > 0` ⇒ **cảnh báo vàng**; `CodUnreconciled` ⇒ nhãn *"COD chưa đối soát"* (D-179, D-181) |
| **Xu hướng kênh** | biểu đồ nhiều chuỗi | chuỗi doanh thu ròng / lãi gộp (LG2) theo ngày/tuần/tháng | `RptChannelDailyPerformance` | Ngày **trong ngày hiện tại** vẽ **nét đứt** = tạm tính (BR-013). L2 **TẮT** ⇒ ghi **T+1**, **không** vẽ nét đứt (D-178) |
| **Vận hành tổng hợp** | **dùng màn as-built** vận hành read-model (thuộc `WEB-*`, `D-276`) — `REP-003` **không** dựng màn riêng | lượt `RepRunLog` (`JobName`, `Projection`, `Status`, `CheckpointDate`, `RowsWritten`, `LastErrorCode`, `CorrelationId`) + dòng lệch `RepConsistencyCheck` (`Delta`) của `RepProjection` mới | `RepRunLogs` + `RepConsistencyChecks` | Nút chạy lại = rebuild `WP-26` (`Reports.Rebuild`, lý do ≥ 10 ký tự); nút "chạy tiếp" **chỉ** ở lượt `JobName = Rebuild` có checkpoint; **không** nút cho ngày `DaChot` (`0011`) |
| Mọi màn hình lỗi | `CorrelationId` | response header | `XC-005` §10 | hiện mã để người dùng gửi hỗ trợ |

**Ba điểm bắt buộc ghi rõ trên UI (BR-013 — kế thừa thói quen tốt của tài liệu gốc):**

1. **Độ trễ dữ liệu:** *"Số liệu tồn kho tính đến hết ngày {date}; số liệu kênh cập nhật đến {hh:mm}"*.
2. **Chênh lệch đếm ↔ số dòng:** khi có bộ lọc, hiện *"Hiển thị {n}/{total} dòng (đã lọc)"* — **không** để người dùng tưởng `total` là số sau lọc.
3. **Kết quả rỗng không phải lỗi:** kỳ chưa có dữ liệu ⇒ hiện **hướng dẫn** *"kỳ này chưa được tổng hợp — xem Vận hành tổng hợp"* + trạng thái run gần nhất; **không** hiện bảng trống, **không** trả `500`.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| **Migration** | ⬜ **chưa có trong code** — hai migration, EF sinh, chỉ thêm: (1) `Wp33_LuotChay_AttemptNo` (cột `RepRunLogs.AttemptNo`); (2) `Wp33_BaoCao_TonKho_Kenh` (bảng, CHECK, index). Chi tiết: `REP-003-arch` §7 |
| **Bảng tạo mới** | `RptInventoryDailySnapshots`, `RptInventoryTurnover`, `RptChannelDailyPerformance`, `RptLaneMarks` + index/CHECK ở §5.2, gồm bốn index trên bảng của `Inventory` và `Sales` (**không** `RptAggregationRuns`/`RptReconciliations` — `D-575` (3)). Thêm vào as-built: giá trị `RepProjection`, `RepMismatchKind` ở **cuối** dải; migration **nới** `CK_RepRunLogs_Projection_HopLe` + `CK_RepConsistencyChecks_Projection_HopLe` (`IN (0, 1)`, `ReportingDbContextModelCreatingExtensions.cs:246,277`) và `MismatchKind` (`:278`) — additive; sửa code mọi điểm rẽ nhánh R1–R10 (§3). **Không** index mới trên `RepRunLogs` (`D-579`: tuần tự hoá bằng khoá ô tầng DB) |
| **DbSet bắt buộc** | 🔒 **Phải** khai báo `DbSet` cho **cả 4 entity** trên DbContext hợp nhất `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs`, nếu không `IRepository<T>` **không được đăng ký** và runtime báo *"The requested service 'IRepository<…, Guid>' has not been registered."* (khuôn: khối `DbSet` của chính file đó) |
| **Mapping theo khuôn module** | `ReportingDbContextModelCreatingExtensions.ConfigureReporting(this ModelBuilder)` **ĐÃ CÓ** (`modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/ReportingDbContextModelCreatingExtensions.cs:22`) và **đã được gọi** tại `eCommerceDbContext.cs:448` ⇒ chỉ **bổ sung mapping** cho 4 bảng mới vào extension hiện có; **không** thêm lời gọi trùng trong `OnModelCreating` |
| **Partial unique index** | **Không áp dụng** — **không** index mới trên `RepRunLogs` (`D-579`: tuần tự hoá ghi ô bằng khoá ô tầng DB, xem dòng "Bảng tạo mới") |
| **Seed** | • **Không** seed số liệu (read-model sinh từ dữ liệu thật).<br>• Seed **Setting** mặc định (§9) — theo khuôn seed idempotent (`XC-006` §11).<br>• `DbMigrator` cấp 4 quyền mới (§9) **chỉ** cho role `admin` tenant (`D-575` (2)) |
| **Kỳ đã chốt trước `WP-33`** | **Không** backfill vào ngày `DaChot` (cổng `0011`, `D-572` (1)); đọc ⇒ `NULL` + `ReadModelBeforeChannelReport`. Mở lại kỳ (`Reports.PeriodReopen`) rồi tổng hợp là **hệ quả**, không phải quy trình (`D-572` (2)) |
| **Backfill** | Không có SQL backfill. Sau khi triển khai **mọi** phiên bản Host, rebuild `WP-26` cho **mọi khoảng còn mở**, đúng thứ tự: `BanHang` (nếu cần) → `TonKhoNgay` → `HieuSuatKenh` → `VongQuay` (`REP-002` trước, `REP-003` sau — `D-720` (2)). ⚠️ Chưa rebuild xong thì kỳ đó **không chốt được** (`0014`). Chạy ngoài giờ cao điểm |
| **Ảnh hưởng dữ liệu cũ** | **Không** sửa dữ liệu bảng giao dịch, chỉ thêm bốn index. Tạo index thường khoá ghi bảng suốt lúc tạo ⇒ đo số dòng trước, chạy lúc ít giao dịch; `InvStockLedger` hoặc `OrdOrders` trên 1 triệu dòng thì tạo `CONCURRENTLY` |
| **Rollback** | Đặt công tắc `Reporting:BaoCaoTonKhoKenh = false` (§9) và khởi động lại Host; bảng, cột, index để nguyên. **Không** chạy `Down` khi đã có dữ liệu: thu hẹp CHECK sẽ vỡ vì đã có dòng mang giá trị mới, và `DROP` bảng có dữ liệu là **vùng cấm** (người). Lùi hẳn về code trước `WP-33`: tắt công tắc trước, rồi kiểm không còn lượt `Queued`/`Running` và không còn dòng lệch mở nào của projection mới (`REP-003-arch` §10) — bản cũ sẽ rebuild nhầm doanh thu hoặc ném `0014` mãi. Migration chưa merge thì gỡ bằng `migrations remove` |
| **Job dọn dữ liệu** | Chỉ xoá chi tiết ngày **khi** `DetailRetentionMonths > 0` (**mặc định `0` = TẮT**, giữ vô hạn; `24` chỉ là **đề xuất** chờ kế toán — D-182); job hằng tháng **dry-run mặc định** (đếm + log + metric), `<= 0` không xoá, âm/không parse ⇒ **NÉM**, so sánh `<` mốc (đúng mốc ⇒ giữ); **cấm** `DELETE` bảng tổng hợp tháng và **không** áp lên tài liệu nguồn kế toán |

---

## 12. Xử lý lỗi & trường hợp biên

| Tình huống | Nguyên nhân | Hành vi | Phản hồi |
|---|---|---|---|
| `TenantId` **rỗng** (host) | thiếu ngữ cảnh tenant | **Cùng** cách đường đọc `REP-002` as-built, **không** mã riêng (`D-575` (1) E8) — **cấm** báo cáo xuyên tenant | như `REP-002` |
| Kỳ báo cáo **ở tương lai** / khoảng sai | người dùng chọn sai | **Ném** `eCommerce:Reports:0002` (quá 366 ngày ⇒ `0003`) — **cấm** tổng hợp ngày chưa xảy ra | `400` |
| Kỳ **chưa được tổng hợp** | chưa tổng hợp / kỳ quá mới | Trả **danh sách rỗng** + trạng thái lượt `RepRunLog` gần nhất; UI hiện hướng dẫn. **Không** phải lỗi | `200` |
| **Kỳ vòng quay đang chạy** (`D-723` (4)) | tuần/tháng/quý chưa hết | Không ghi dòng nào, không có số tạm tính; API trả rỗng, UI ghi *"kỳ chưa kết thúc, có số từ ngày …"*, không hiện `0` | `200` |
| **Kỳ đã kết thúc mà thiếu dòng vòng quay** (`D-723` (3)) | job đêm hỏng đúng hôm hết kỳ | Đối chiếu ra lệch `SoDong` khi có (kho, SKU) đã có snapshot trong kỳ mà không có dòng ⇒ chốt kỳ ném `0014`, thay vì mất dòng mãi mà không báo. Gỡ: rebuild `VongQuay` cho khoảng chứa `PeriodEnd` rồi chốt lại | `409` (`0014`) |
| **Bút toán kho ghi lùi ngày** (`D-721` (4), `D-722`) | bên gọi truyền giờ nghiệp vụ cũ | L1 nhặt theo `CreationTime`, tính lại **mọi ngày mở** từ ngày sớm nhất bị chạm tới hôm qua. Lùi vào kỳ `DaChot`: ô kỳ chốt **không đổi**, ngày mở đầu tiên có tồn đầu theo sổ cái, L3 ghi dòng lệch mở ở kỳ chốt. Dòng đó **không** chặn chốt kỳ sau (`ClosePeriodAsync` chỉ đếm `FactDate` trong khoảng đang chốt, `ReportAdminAppService.cs:277-278`) và chỉ hết khi mở lại kỳ, rebuild, chốt lại | không lỗi |
| **Sổ cái cộng ra số âm** (`D-721` (4)) | nhả giữ chỗ ghi lùi về trước lúc giữ | Ném `0006` trước khi ghi, lượt lỗi, log `Error` nêu kho, SKU, ngày. **Không** kẹp về `0`, **không** lấy số `InvItems`. Hệ quả: một SKU sai làm dừng ảnh tồn của cả tenant tới khi sửa sổ cái | lượt lỗi |
| **Đơn chưa biết kho xuất** (`D-724`) | `Order.WarehouseId` trống: `DatKhoVaNhanVien` (`Order.cs:379`) chưa có bên gọi | Trong kỳ, SKU có ít nhất một dòng bán trống kho ⇒ mọi dòng kho của SKU `CostMissing`, năm số tiền/vòng quay `NULL`, số lượng vẫn đủ, nhãn "chưa biết đơn xuất từ kho nào". **Hôm nay mọi đơn online đều trống kho** ⇒ SKU nào có bán online cũng không có vòng quay. Đơn có kho thì rebuild là có số (`D-727`, §15.1 Q23) | `200` + cờ |
| **Không có chuyển động kho** trong kỳ | SKU không phát sinh | Dòng có `ReceiptQty=…=0`, `ClosingQty = OpeningQty`; `MovementClass = Dead` nếu tồn > 0 (`D-576` (4)(i), không đợi giá vốn); `TurnoverRatio = 0` khi `CogsAmount = 0` ⇒ `DaysOfInventory` **NULL** (không chia 0). **Không** phải lỗi | `200` |
| **Thiếu giá vốn** | `PrcCostPrices` không có dòng `DaDuyet = true` có hiệu lực tại **ngày bán** / đầu kỳ / cuối kỳ (hoặc khác VND) | `CostMissing = true`; 8 trường giá vốn (§0.1 D9) = **NULL** ở read-model, DTO, UI ("—") và tệp xuất — **không** `0`; `MovementClass = Unclassified` trừ khi đạt `Dead` theo số lượng; UI hiện nhãn. `BatBuocCoGiaVon = true` ⇒ **`ThieuGiaVon`** (`0018`, dùng chung `REP-002`) (giá vốn `0` **hợp lệ**, không phải thiếu — D-177) | `200` / `409` |
| **Fact có trước `WP-32`** (ô `RptAggDailySales` phí `NULL`, fact `CostMissing = true` do `DEFAULT true`) | ngày chưa được `REP-002` tổng hợp lại sau migration | Số giá vốn/lãi gộp **NULL** + `CostMissing = true` (fail-closed, `D-571` (4)); nhãn theo cờ đọc: kỳ `DaChot` ⇒ `ReadModelBeforeGrossMargin` (nhãn `D-571` (5), không nút tổng hợp lại); kỳ mở ⇒ `FeesNotAggregated` (*"cần tổng hợp lại"*); **không** nhãn PRC-001 (TC-40) | `200` + cờ |
| **Ghi ngày thuộc kỳ `DaChot`** | lượt ghi hoặc rebuild chạm ngày đã chốt | **`eCommerce:Reports:0011`** cho **mọi** ngày bị ghi — trong UoW của ngày D, **trước** `DELETE` ô D, **kể cả ô chưa có**; rollback ô D, lượt dừng ở D (ngày trước đã commit giữ nguyên, ngày sau không chạy; rebuild `PartiallySucceeded` + checkpoint); dòng vòng quay chỉ xét `PeriodEnd` (`D-723` (1)): tháng 10, 11 đã chốt, 12 còn mở thì quý 4 vẫn ghi được; **không** nới gì khác (`D-572` (1) đọc theo `D-580`, TC-42, TC-45 (v), TC-54). Tập ngày đích ở §4.2 (1): ngày `DaChot` không có gì mới thì không vào tập; sự kiện đếm có ngày đích `DaChot` với mốc `≤ ClosedAtUtc` ⇒ bỏ khỏi tập + log `Information` gộp, **không** `0011` (`D-577` (4)) | `409` |
| **Mở lại rồi chốt lại kỳ** | kế toán mở kỳ `K` (`Reports.PeriodReopen`) rồi chốt lại | `ClosedAtUtc` đổi theo lần chốt mới (`RepPeriodClose.Chot` `:100-116`) ⇒ sự kiện đếm từng dời sang ngày `s` (kỳ mở) có thể quay về ngày gốc `d` (`D-577` (6)). L2 tự đưa mọi ngày gốc và ngày dời của kỳ vừa chốt/mở lại vào tập ngày đích (§4.2 (1)(e)), không cần liệt kê tay; chưa có nhịp L2 nào ở giữa thì chốt kỳ thấy lệch ⇒ `0014`. ⬜ kế hoạch, TC-58 | `200` |
| **Chốt kỳ chen giữa lượt ghi** | kế toán chốt cuối tháng khi L3/lookback đang ghi ngày quá khứ | Advisory lock giao dịch: ghi = **shared**, chốt kỳ = **exclusive** (cùng khoá theo tenant), giữ tới commit ⇒ một bên chờ; hết hạn ⇒ **`eCommerce:Lock:0001`** (`D-572` (3), TC-42) | `409` khi hết hạn |
| **Đọc kỳ chốt trước `WP-33`** | ngày `DaChot` không có ô `REP-003` | Số `NULL` (**cấm** `0`) + `ReadModelBeforeChannelReport = true`; **không** gợi ý tổng hợp lại (`D-572` (2)) | `200` + cờ |
| **Đơn thiếu dòng `OrderStatusHistory`** | dữ liệu cũ/lỗi ghi lịch sử | **Không** đếm vào `CancelledOrders`/`ReturnedOrders` + log `Warning` gộp + metric (không đoán ngày, `D-573` (3)) | không lỗi |
| **Thiếu phí sàn thực tế** | `REC-002` (GĐ5) chưa có | Kênh **sàn** (`Channel.Type = 1`): `ChannelFeeActualAmount = NULL`, `SettlementPending = true`; kênh **web/offline**: cả hai cột phí `NULL` + `SettlementPending = false`; hiện **hai** cột cạnh nhau (D-179) | `200` |
| **Cấu hình phương pháp giá vốn khác** | Setting `Reporting:PhuongPhapGiaVon` ≠ `BinhQuanGiaQuyenDiDong` (của Pricing) | Job giá vốn của Pricing **NÉM** khi khởi động (fail-closed), **không** rơi về mặc định (D-177) | job lỗi |
| **Làn L2 tắt** | chưa làm kịp / đo tải vượt trần < 15 phút | Báo cáo ghi **T+1 trung thực**, **0** nhãn "trong ngày" (D-178) | `200` |
| **COD chưa đối soát** | ⚠️ GHTK không có HMAC; GHN đổi COD cần OTP; `REC-003` chưa có | `CodUnreconciled = true` theo điều kiện §5.2 (`D-726`); báo cáo **không** dùng số COD để kết luận doanh thu. Hôm nay đơn mới mặc định `AwaitingReconcile` và chưa có đường ghi `CodAmount` lúc tạo đơn ⇒ gần như ô nào có doanh thu đơn hàng cũng bật cờ | `200` + cờ |
| **SKU chưa phân loại thuế** trong kỳ | `XC-006` Q2 đã chốt: vẫn **cho bán**, **chặn hoá đơn** | `UnclassifiedTaxSkuCount > 0` ⇒ cảnh báo **vàng**; gauge `tax_unclassified_skus` đã có sẵn (setter `SetTaxUnclassifiedSkus`, `eCommerceMetrics.cs:631`) và **phải** được cập nhật | `200` + cảnh báo |
| **Đối chiếu lệch** | lỗi tổng hợp / sự kiện trôi / nguồn đổi | **Không ném**: dòng `RepConsistencyCheck` mở (`Delta`), cờ đọc `HasOpenMismatch`, metric `reporting_projection_failed_total{reason=mismatch}`; chốt kỳ chứa ngày đó ⇒ `0014` tới khi **rebuild rồi đối chiếu lại** so được và khớp ⇒ lõi đối chiếu đóng dòng (`D-575` (4), `D-578`); rebuild **không** tự đóng; không so được (`KhongSoDuoc`) ⇒ giữ mở | `200` + cờ |
| **Chốt kỳ đếm dòng lệch mở** | `ClosePeriodAsync` đối chiếu lại rồi đếm bằng **truy vấn DB**; dòng chưa lưu thì không được đếm | ✅ as-built `WP-32` (`D-695`; `ReportAdminAppService.cs:269-280`). Lưu (`SaveChangesAsync`) thay đổi của lõi đối chiếu **trong cùng giao dịch** (không commit — giữ exclusive kỳ chốt `D-572` (3)) **trước** khi đếm ⇒ dòng vừa đóng không còn đếm, dòng lệch mới phát hiện lúc chốt **có** đếm ⇒ `0014` ⇒ cả giao dịch chốt rollback: **không** có kỳ `DaChot`, dòng kỳ vừa chèn, dòng lệch mới và dòng vừa đóng cùng mất (`D-578` (3)); lệch hiện thành dòng mở ở lần đối chiếu kế (L3 / `POST reconciliation`). Giữ dòng lệch phát hiện lúc chốt sau `0014` = câu DEC riêng, **không** tự đổi | `409` (`0014`) |
| **Gọi chạy tiếp một lượt không phải `Rebuild`** | lượt `Aggregate` `PartiallySucceeded` cũng có `CheckpointDate`; as-built `ResumeRebuildAsync` (`ReportAdminAppService.cs:148-154`) và `YeuCauChayLai` không kiểm `JobName`, worker nhận mọi lượt `Queued` (`ReportRebuildWorker.cs:53`) | ⬜ `WP-33`: **lượt `Aggregate` không chạy tiếp được.** `resume` kiểm `JobName = Rebuild`, sai ⇒ **`0015`**, dòng không đổi. Worker cũng chỉ xử lý lượt `Queued` có `JobName = Rebuild`; gặp loại khác ⇒ log `Error`, không chạy, không đổi dòng. Thiếu guard: worker chạy từng ngày **liền nhau** trên tập ngày **không liền** ⇒ hết `WindowsTotal` trước `ToDate` ⇒ `GhiCuaSo` ném `0015`, rồi `MotPhan` cũng ném `0015` ở pha 3 vì đã đủ cửa sổ (`RepRunLog.cs:185-188`, `:220-223`) ⇒ dòng kẹt `Running` ⇒ mọi nhịp L2 sau `23505`. Số của ngày lỗi không mất: nhịp L1/L2 kế tiếp tính lại từ nguồn. TC-07 (b)(c) | `409` (`0015`) |
| **Chạy tiếp khi có lượt `Rebuild` khác cùng projection** | as-built vướng `UX_RepRunLogs_…_DangChay`, lọt ra `403 eCommerce:Db:0001` | ⬜ `WP-33`: kiểm trước và bắt `23505` ⇒ **`eCommerce:Lock:0001`** kèm `runId` của lượt đang chạy; dòng không đổi. TC-07 (d) | `409` |
| **Dòng `Running` không còn ai chạy** (`D-719`) | Host dừng hoặc triển khai lại giữa lượt; hoặc pha 3 tự lỗi (DB hết hạn) nên không ghi được trạng thái cuối | ⬜ `WP-33`, **một cơ chế cho cả `Rebuild` lẫn `Aggregate`** (nợ có từ `WP-26`; hôm nay không API nào gỡ được). **Nhận biết:** đầu mỗi nhịp, trước khi nhận việc mới, tìm lượt `Running` của hai loại này ở mọi tenant; chỉ coi là chết khi giành được **đúng** khoá phân tán mà lượt đó phải giữ suốt ba pha, rồi **đọc lại** `Status` vẫn là `Running`. Không giành được khoá ⇒ để nguyên. **Cấm** chỉ dựa vào thời gian chạy: rebuild 366 ngày chạy lâu là bình thường. **Kết thúc** bằng máy trạng thái sẵn có: đủ cửa sổ ⇒ `Succeeded`; xong ≥ 1 ngày ⇒ `PartiallySucceeded`, giữ `CheckpointDate`; 0 ngày ⇒ `Failed`; hai ca sau ghi `LastErrorCode = LuotMatChu` (hằng, không phải mã lỗi nghiệp vụ, không map HTTP); log `Warning`. **Không** tự chạy tiếp: lượt `Rebuild` thì người gọi `resume`, hoặc `POST /rebuild` với `reason` **khác** (cùng khoảng, cùng lý do ⇒ trả lại lượt cũ, `ReportAdminAppService.cs:103-110`); L1/L2 tính lại ở nhịp đó. **Chủ cũ còn sống** (chỉ mất kết nối Redis): lần ghi sau của nó phải ném `0015` và lùi UoW, không ghi chồng — **kể cả** khi lượt đã được `resume` và đang `Running` với chủ mới: phân biệt bằng `AttemptNo` kiểm dưới khoá dòng lượt, vì chỉ kiểm `Status` thì một ngày có thể không bao giờ được tính lại mà không báo. Cơ chế: `REP-003-arch` §4. Chặn release. TC-48 | không lỗi |
| **Ghi read-model lỗi giữa chừng** | DB timeout / deadlock | UoW **rollback** ô của ngày đó; `RepRunLog` `Failed`/`PartiallySucceeded` + `LastErrorCode` (`D-275` (2)); dữ liệu cũ **còn nguyên** | `500` |
| **`23505` trên UNIQUE `Rpt*`** | hai người ghi cùng ô mà không qua khoá ô (lỗi thiết kế) | Rollback + log `Error` + lượt `Failed`/`LastErrorCode` (`D-275`); **không** nuốt, **không** thử lại im lặng (`D-579` (4)) | `500` |
| **Hết hạn chờ khoá ô** | lượt khác đang giữ ô quá 30 s | `eCommerce:Lock:0001`: job bỏ nhịp, log `Warning` (**không** `Error` mỗi nhịp) + metric; rebuild ⇒ ngày đó lỗi, `PartiallySucceeded` có checkpoint (`D-579` (3)) | không lỗi / `409` |
| **Redis chết** | hạ tầng | Lỗi **lúc xin khoá** ⇒ bỏ nhịp + log `Error`, nhịp sau thử lại (suy từ code, chưa đo). Mất **giữa lượt** ⇒ khoá giao dịch tầng DB vẫn tuần tự hoá, UNIQUE `Rpt*` là hàng rào cuối, lượt chạy tiếp | không lỗi |
| **Khoá đang bận (job định kỳ)** | instance khác đang chạy | Bỏ nhịp, log + metric `lock_skipped_total{module=reporting}` | không lỗi |
| **Khoá đang bận (API)** | người dùng bấm khi job đang chạy | **Ném** `eCommerce:Lock:0001` (rebuild thì xếp hàng `Queued`) | `409` |
| **Chuyển trạng thái lượt sai** | lập trình sai | **Ném** `eCommerce:Reports:0015` (máy `RepRunLog`) | `409` |
| **Sự kiện L2 đến muộn** | outbox trễ / retry | Nhóm tiền theo fact (`D-720`). Nhóm đếm: ngày đích do hàm `NgayDemSuKien` (`D-577` (3)): ngày gốc mở ⇒ tính lại ô đó; ngày gốc `DaChot` + mốc hệ thống `> ClosedAtUtc` ⇒ dời sang ngày mốc (ngày mốc cũng `DaChot` ⇒ `0011`); mốc `≤ ClosedAtUtc` ⇒ bỏ khỏi tập + log `Information` gộp, L3/drift bắt lệch nếu có; có log + metric | không lỗi / `409` |
| **Xuất file trong khi khoảng đang được rebuild** | đua giữa export và rebuild | Xuất đọc **một** snapshot nhất quán (một transaction đọc); tệp ghi `RunId` của các ô đã đọc; rebuild sau đó **không** sửa tệp đã xuất | `200` |

**Chiến lược transaction:**

- **Tập ô bị chạm** (ngày đích của sự kiện mới — §8.2 #9, `D-573` (5), `D-577` (1)) xác định **trước** khi khoá; **đơn vị commit = một UoW cho một ngày đích** (`D-580`): mỗi ngày D mở **một** UoW `requiresNew: true, isTransactional: true` (khuôn as-built `ReportRebuildWorker.cs:127-143`) chứa **mọi** ô của D mà lượt ghi (mọi projection/bảng `REP-003`, mọi khoá kênh/kho), đi theo **ngày tăng dần** — **không** một UoW cho cả tập, **không** một transaction cho cả kỳ nhiều ngày. ⚠️ **Cấm** lồng UoW ngày vào UoW ngoài có sẵn (vd UoW của `ReportingAggregationWorker.cs:102-145`): UoW ABP không `requiresNew` dùng chung transaction ngoài ⇒ khoá `pg_advisory_xact_lock*` giữ tới commit **ngoài** = quay lại "cả tập" (TC-42 (vi) đỏ). **Vòng quay** (`D-723` (2)): ngày D ghi **mọi** kỳ có `PeriodEnd = D` (nhiều nhất ba: tuần, tháng, quý) trong **một** UoW, một khoá ô `(tenant, projection, D)`, cổng xét D, `DELETE … WHERE PeriodEnd = D`.
- **Thứ tự trong UoW của một ngày D** (`D-572` (3), `D-579` (2), `D-580` (2), `D-719`): **(0)** khoá dòng lượt (không gian `3205`) rồi kiểm `Status = Running` và `AttemptNo` đúng số của mình, sai ⇒ `0015` → **(1)** `pg_advisory_xact_lock_shared` kỳ chốt theo tenant → **(2)** khoá **exclusive** "giữ ô" `(tenant, projection, D)` trong không gian khoá riêng, cho các projection của D theo giá trị `RepProjection` **tăng dần** → **(3)** cổng `0011` cho D → **(4)** đọc nguồn / tính số ô **sau** khi giữ khoá (cấm dùng số tính trước khoá — lượt vừa chờ phải tính lại; một ngoại lệ: **số dư đầu** của tồn kho quét một lần cho cả lượt, trước khi dùng phải hỏi lại **dưới khoá** xem có bút toán mới nào lùi về trước ngày D không, có thì quét lại) → **(5)** `DELETE` ô D → **(6)** `INSERT` → **(7)** `RepRunLog.GhiCuaSo(D)` trên dòng lượt `Running` của pha 1 (xem "Vòng đời dòng `RepRunLog`" dưới) **trong cùng UoW** (dữ liệu + checkpoint cùng commit, khuôn `ReportRebuildWorker.cs:141-143`) → commit (khoá giao dịch tự nhả). Lỗi/`0011`/`Lock:0001`/`23505` ở D ⇒ rollback ô D (mọi projection của D), dữ liệu cũ còn nguyên (D5); ô ngày `< D` đã commit giữ nguyên; lượt **dừng** ở D — rebuild `PartiallySucceeded` + `CheckpointDate` = ngày cuối đã commit, chạy tiếp từ checkpoint (`ReportRebuildWorker.cs:148-186`); job L1/L2/L3 ⇒ pha 3 (dưới) trên chính dòng lượt, nhịp sau là lượt mới tính lại từ nguồn (`D-580` (3)).
- **Vòng đời dòng `RepRunLog` của lượt job L1/L2** (một UoW/ngày, `D-580`; khuôn `ReportRebuildWorker.cs:115-189`): tập ngày đích rỗng ⇒ **0** dòng (`D-271`). Ngược lại **pha 1** — UoW `requiresNew` riêng chèn **một** dòng `Aggregate` rồi `BatDau` ⇒ `Running`, `FromDate` = ngày đích nhỏ nhất, `ToDate` = lớn nhất, `WindowsTotal` = **số** ngày đích (tập không liền vẫn qua guard `GhiCuaSo`: cửa sổ đầu = `FromDate`, mỗi ngày sau `> CheckpointDate`, `WindowsDone < WindowsTotal` — `RepRunLog.cs:156-193`); mọi dòng `Rpt*` của lượt mang `RunId` = `Id` dòng này. **Pha 2** — mỗi ngày một UoW, bước (1)–(7) trên. **Pha 3** — UoW `requiresNew` riêng, **chính** dòng đó: đủ ngày ⇒ `HoanTat` (`Succeeded`); dừng giữa chừng và `WindowsDone > 0` ⇒ `MotPhan` (`PartiallySucceeded`) + `LastErrorCode`; `WindowsDone = 0` ⇒ `ThatBai` (`Failed`) + `LastErrorCode`. **Cấm** chèn dòng `Failed` thứ hai cho lượt đã qua pha 1 (as-built `GhiDongLoiAsync` `ReportingAggregationWorker.cs:204-232` chỉ dùng khi lỗi **trước** pha 1) và **cấm** để dòng `Running` kẹt: nó chặn `UX_RepRunLogs_TenantId_Job_Projection_DangChay` (`Status IN (0, 1)`, §0.1 D7) ⇒ `23505` ở mọi nhịp sau, L2 chết. Pha 3 tự lỗi ⇒ log `Error` (không nuốt), nhả khoá; nhịp sau kết thúc dòng đó theo hàng "Dòng `Running` không còn ai chạy" ở trên (`D-719`). Lượt `Aggregate` không chạy tiếp được. TC-07, TC-48. Tiền kiểm lúc xếp hàng rebuild as-built (`ReportAdminAppService.ChanNeuGiaoKyDaChotAsync`, `:685`) giữ nguyên; worker/job **không** thêm "tiền kiểm cả tập" thay cổng trong UoW. **Outbox ghi cùng transaction** (`XC-002` BR-001). Mỗi giao dịch chỉ giữ khoá ô của **một** ngày theo thứ tự projection cố định và `ClosePeriodAsync` không lấy khoá ô (`D-579` (1)) ⇒ không có chu trình chờ; ngày tăng dần là thứ tự **giữa** các UoW (cũng là ràng buộc `GhiCuaSo`).
- **Ngoại lệ có chủ** (`D-580` (5)): `ClosePeriodAsync` vẫn đối chiếu lại + lưu + đếm + băm + `DaChot` trong **một** giao dịch giữ exclusive kỳ chốt — nó **không** ghi ô `Rpt*`; L3 ghi ô D rồi đối chiếu D có thể chung UoW ngày D.
- `23505` **không** đến từ việc một đơn đổi ngày (UNIQUE có `BusinessDate`); chỉ đến từ hai người ghi song song cùng ô — có khoá ô thì đó là **lỗi thiết kế** (log `Error`, lượt `Failed`, `D-579` (4)).
- **Đọc** nguồn theo trang và khoảng bị chặn (§6.1, chỉ đọc) — trang là đơn vị **đọc**, **không** phải đơn vị commit; một ô **không** được commit nửa chừng.
- **Khoá phân tán giành TRƯỚC khi mở UoW, nhả SAU commit** (`XC-003` §12). ⚠️ Lượt `WP-08` as-built giành `report:tong-hop` **bên trong** UoW của worker (`TongHopBaoCaoService.cs:141-142`) nên khoá Redis nhả trước commit; `WP-32` đã bịt bằng khoá giao dịch giữ tới commit (`:151-154`). `REP-003` **không** chép khuôn đó: khoá Redis của lượt phải bao cả ba pha, vì đó cũng là dấu hiệu lượt còn sống (`D-719`).

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| NFR-REP-003-001 | Độ trễ truy vấn báo cáo | **p95 < 1 s** (kỳ 30 ngày × 50.000 SKU) | benchmark trên dữ liệu seed lớn |
| NFR-REP-003-002 | Thời gian job tổng hợp | 1 ngày × 100.000 dòng ledger **< 5 phút** | integration test (Testcontainers.PostgreSql) |
| NFR-REP-003-003 | Độ trễ read-model | tồn kho **T+1** xong trước **05:00** giờ VN; kênh **< 15 phút** (L2 = một job `D-172`, mặc định 5 phút) | metric `reporting_watermark_lag_seconds{projection}` (as-built) + log |
| NFR-REP-003-004 | Đối chiếu | lệch tiền **0 đồng**; lệch số lượng **0 đơn vị** | `TC-08` + `RepConsistencyChecks` (0 dòng mở sau L3) |
| NFR-REP-003-005 | Không ảnh hưởng DB giao dịch | **0** truy vấn > 30 s; job **nặng (L1/L3)** chỉ chạy **01:00–05:00**; làn L2 (5 phút/lookback 3 ngày) **miễn trừ** cửa sổ (không nới ngưỡng đo — D-178) | log thời gian từng batch + cảnh báo |
| NFR-REP-003-006 | Xuất Excel | 12 tháng × 20 kênh **< 60 s** | benchmark |
| NFR-REP-003-007 | Retention & dung lượng | chi tiết ngày **mặc định KHÔNG xoá** (Setting `0`; `24` tháng là **đề xuất** chờ kế toán — D-182); read-model **≤ 20 %** DB giao dịch | job dọn + đo kích thước bảng |
| NFR-REP-003-008 | Cách ly tenant | **100 %** (A không thấy B, kể cả xuất file) | `TC-12` (2 tenant) |
| NFR-REP-003-009 | Không `double`/`float` | **0** trong assembly read-model | test reflection `TC-11` |
| NFR-REP-003-010 | Metric trong registry | **0** metric ngoài `eCommerceMetricNames.All`; **0** nhãn cardinality cao | test `TC-06`/`TC-07` hiện có **vẫn xanh** |
| NFR-REP-003-011 | Idempotent khi chạy lại | chạy lại 1 kỳ **10 lần** ⇒ hash read-model **không đổi** | `TC-09` |
| NFR-REP-003-012 | Log khi hệ thống rỗi | **< 10 dòng/phút** | kế thừa `XC-005` `TC-09` |
| NFR-REP-003-013 | Thời gian giữ khoá exclusive khi chốt kỳ | `ClosePeriodAsync` kỳ **31 ngày** (đối chiếu lại `BanHang` + `TonKho` + mọi projection `REP-003`, lưu, đếm, băm) **< 30 s** — ngưỡng = hạn chờ mặc định của lượt ghi (`D-572` (3)) | ⬜ chưa đo. **Không** nằm trong cổng CI: seed 31 ngày ở mức NFR-002 là 3,1 triệu dòng ledger. Đo hai chỗ: (1) code ghi log `Information` một dòng cuối `ClosePeriodAsync` với `DurationMs` tính từ lúc có khoá exclusive (as-built chưa ghi) ⇒ đọc được ở UAT/production; (2) trước release, `qa` chạy tay một lần trên PostgreSQL 17, sinh dữ liệu bằng `INSERT … SELECT generate_series` (31 ngày × 100.000 dòng ledger + đơn tương ứng), tổng hợp xong mới chốt, ghi `DurationMs` và cấu hình máy vào testplan. ≥ 30 s ⇒ không đạt. Vượt thì L1/L2 bỏ nhịp suốt lúc chốt (log `Warning` + `lock_timeout_total{module=reporting}`) |

**Metric — dùng lại as-built `WP-26`, 0 tên mới** (`eCommerceMetrics.cs:121-132`; chốt v0.6 theo DOCREV vòng 4 #6 — hai tên cho một nghĩa làm bảng cảnh báo lệch nhau):

| Tên metric (as-built) | Loại | Nhãn (từ `eCommerceMetricTags.Allowed`) | Dùng cho `REP-003` / ngưỡng |
|---|---|---|---|
| `reporting_watermark_lag_seconds` | Gauge | `projection` = giá trị mới của `REP-003` | Độ trễ read-model (NFR-003). **Ai đặt:** as-built chỉ `ReportRebuildWorker.XuLyMotLuotAsync` gọi `SetReportingWatermarkLagSeconds` (`ReportRebuildWorker.cs:191-200`, `now − max RptWatermark.LastRunAtUtc`) — L2 `REP-003` **không** dùng `RptWatermark` (§4.2 (2)) ⇒ ⬜ kế hoạch: job L1/L2 đặt gauge ở cuối **mọi** nhịp — thành công, rỗng, bỏ nhịp vì khoá bận **và nhịp lỗi** (đặt trong `finally`) — bằng `now − lúc kết thúc nhịp thành công gần nhất`. Chưa có nhịp thành công nào thì tính từ lúc tạo dòng mốc. Nhịp rỗng tính là thành công, nếu không thì đêm không có đơn cũng báo động. Chỉ đặt sau commit như v0.8 là sai: job lỗi liên tục thì gauge **đứng yên** ở số đẹp cuối cùng và cảnh báo không bao giờ nổ. Nhãn chỉ có `projection` ⇒ giá trị là độ trễ **lớn nhất** trong các tenant, để tenant lỗi không bị tenant chạy sau ghi đè. Mốc lưu ở `RptLaneMarks` (§5.2) nên sống qua khởi động lại Host. Rebuild projection `REP-003` **không** đụng gauge này (§3 R9). TC-22 (ii). Ngưỡng: kênh **> 900 s** (NFR-003 < 15 phút); tồn kho **> 100 800 s** (28 h: L1 một lần/đêm trong 01:00–05:00 ⇒ hai lần thành công liên tiếp cách nhau ≤ 28 h, NFR-003/005) ⇒ cảnh báo |
| `reporting_projection_failed_total` | Counter | `projection`, `reason` (`mismatch` · `resolved` · lỗi lượt) | Lượt lỗi / lệch mới (`reason=mismatch`, as-built `ReportAdminAppService.cs:653-656`) / dòng lệch đóng do đối chiếu khớp (`reason=resolved`, as-built `:552-565`; cảnh báo phải **loại** giá trị này); lỗi lượt hoặc lệch **> 0 ⇒ cảnh báo ngay** |
| `reporting_rows_written_total` | Counter | `projection` | Số dòng đã thay thế mỗi ngày |
| `reporting_replace_conflict_total` | Counter | `projection` | **Giữ nghĩa as-built**: +1 mỗi cửa sổ (ngày) ghi lại thành công (`ReportRebuildWorker.cs:146`, mô tả `eCommerceMetrics.cs:131-132`) — **không** dùng để cảnh báo va chạm. Hết hạn chờ khoá ô (`D-579` (3)) đếm bằng `lock_timeout_total{module=reporting}` (tên metric có sẵn; `Reporting` chưa phát, ⬜ `WP-33`); `23505` ⇒ log `Error` + `reporting_projection_failed_total{reason=error}` |

> 🔒 **Bỏ** ba tên đề xuất v0.3–v0.5: `reporting_readmodel_lag_seconds` (= `reporting_watermark_lag_seconds`), `reporting_aggregation_failed_total` (= `reporting_projection_failed_total`), `reporting_snapshot_rows_pending` ("dòng chưa qua đối soát" — khái niệm trạng thái từng dòng đã bỏ cùng vòng đời publish, `D-575` (4)). Số dòng lệch đang mở đọc từ `GET /api/v1/reports/consistency-checks` (as-built). Chỉ thêm **giá trị nhãn** `projection` mới qua `MaChuoi` (§3 R1) — **0** sửa `eCommerceMetricNames.All`. **Cấm** nhãn `sku`/`orderId`/`lockKey` (`eCommerceMetricTags.Forbidden`, `eCommerceMetrics.cs:483`; test `TC07` `MetricsTests.cs:108`); cần truy vết theo SKU ⇒ dùng **log**.
>
> 📌 **Số liệu khác đã có, dùng lại (không tạo mới):** `lock_skipped_total` + `lock_timeout_total` + `lock_ttl_exceeded_total` (nhãn `module=reporting` theo as-built `ReportingAggregationWorker.cs:133-134`; đoạn khoá Redis vẫn là `report`), `channel_sync_failed_total` (nhãn `channel`,`kind`), `tax_unclassified_skus` (gauge đã có setter `SetTaxUnclassifiedSkus` — `:631`), `http_request_duration_seconds`.

**Log bắt buộc (theo `XC-005` BR-011 — khởi động/dừng/lỗi, **không** log mỗi vòng):**

| Sự kiện | Mức | Trường |
|---|---|---|
| Job khởi động / dừng | `Information` | `RunId`, `JobName`, `Projection`, `TenantId`, `FromDate/ToDate`, `CorrelationId`, `DurationMs` |
| Bỏ qua nhịp do khoá bận (Redis hoặc hết hạn khoá ô) | `Warning` | `LockKey`, `CorrelationId`, `module=reporting` |
| Kết thúc lượt `Running` không còn ai chạy (`D-719`) | `Warning` | `RunId`, `JobName`, `Projection`, `TenantId`, `HostName` cũ, `WindowsDone/WindowsTotal`, `CheckpointDate`, trạng thái đích |
| Chốt kỳ xong (NFR-013) | `Information` | `FromDate/ToDate`, `DurationMs` giữ khoá exclusive |
| Câu quét số dư đầu từ sổ cái (NFR-005) | `Information`; quá **10 s** ⇒ `Warning` | `DurationMs`, số dòng nhóm. Đo 28/12/2026 trên 5 triệu dòng: 9,1 s; chạm 30 s ở khoảng 15 triệu dòng (suy tuyến tính) |
| Lượt `Failed` / lệch mới | `Error` | `RunId`, `LastErrorCode`, `Delta`, `MismatchKind`, `FactKey`, `CorrelationId` |
| Dòng lệch đóng do đối chiếu khớp (`D-578`) | `Information` | `Projection`, `FactDate`, số dòng đã đóng |
| Sự kiện L2 đến muộn bị bỏ qua | `Debug`/`Warning` | `EventName`, `AggregateId`, `AggregateVersion` |
| 🔒 **Cấm** | — | log token/bí mật; log **mỗi vòng** của L2; log payload thô |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | Báo cáo **chỉ** đọc read-model | Unit (quét mã nguồn) | quét **app service của `REP-003`** (`IInventoryTurnoverReportAppService`, `IChannelPerformanceReportAppService` + cài đặt) tìm `IRepository<Order>`/`IRepository<StockLedgerEntry>`/`OrdOrders`; dùng **cùng** allow-list (lớp, method) với TC-02 (`D-175`: `ReportAppService.GetTongQuanDonHangAsync` được phép — `RepBatBienTests.cs:57`) | **0** match ngoài allow-list | **BR-001**, NFR-005 |
| **TC-02** | Không có SQL/nguồn giao dịch trong đường đọc | Unit (quét) | tìm `FromSqlRaw`/tên bảng `OrdOrders`,`InvStockLedger` trong Reporting | **0** match | **BR-001** |
| **TC-03** | Read-model **chỉ** ghi từ job | Unit (quét) | tìm `InsertAsync`/`UpdateAsync` trên `Rpt*` trong app service báo cáo | chỉ có trong job/rebuild (sau cổng kỳ chốt); API đọc **0** ghi; **0** entity `RptAggregationRuns`/`RptReconciliations` trong mô hình EF (`D-575` (3)) | **BR-002** |
| **TC-04** | **Chạy lại** cùng kỳ ⇒ **không nhân bản** | **Integration** | chạy job 2 lần cho cùng ngày | số dòng **không đổi**; `RepRunLog.RowsWritten` lần 2 = lần 1 | **BR-003**, D5 |
| **TC-05** | **Thay thế ô** khi tồn kho đổi | **Integration** | chạy job → thêm 1 bút toán → chạy lại | dòng của khoá mang số mới, **không** thêm dòng | **BR-003** |
| **TC-06** | **Khoá đang bận** ⇒ job bỏ qua + log + metric | Unit | giả lập khoá `report:aggregate:{tenant}:{projection}` đã bị giữ; ca hai: `report:tong-hop` bị giữ | không ném; ca hai: L1/L2 **vẫn chạy** (khoá khác); có log **và** `lock_skipped_total` | **BR-014**, `XC-003` A1 |
| **TC-07** | Lượt `RepRunLog` của `REP-003` append-only + `RunId` truy được | **Integration** | lượt `Aggregate` `Succeeded`; gọi lại `BatDau`/`HoanTat`; chạy lại cùng khoảng; **lỗi giữa chừng** (PostgreSQL thật): lượt L2 tập `{D1, D3}` (không liền), tiêm lỗi ở UoW D3, rồi chạy nhịp kế. **Chạy tiếp lượt không phải `Rebuild`:** (b) `POST …/rebuild/{runId}/resume` với đúng lượt `{D1, D3}` vừa `PartiallySucceeded`; (c) chèn tay một dòng `Aggregate` `Queued` rồi chạy `ReportRebuildWorker`; (d) `resume` lượt `Rebuild` `PartiallySucceeded` khi lượt `Rebuild` khác cùng projection đang `Queued` | chuyển sai ⇒ `eCommerce:Reports:0015`; chạy lại = lượt **mới**, lượt cũ không đổi; mọi dòng `Rpt*` mới mang `RunId` = `Id` lượt mới (tham chiếu mềm, 0 FK). Lỗi giữa chừng: đúng **một** dòng `Aggregate` của lượt (`FromDate = D1`, `ToDate = D3`, `WindowsTotal = 2`), trạng thái `PartiallySucceeded` + `LastErrorCode`, `CheckpointDate = D1`, `WindowsDone = 1`; mọi dòng `Rpt*` của D1 có `RunId` = `Id` dòng đó (**đỏ** nếu không có dòng lượt mang `RunId` đó — khuôn "chèn cuối UoW"); **0** dòng `Running` còn lại, **0** dòng `Failed` thứ hai; nhịp kế chèn `Running` được, **không** `23505` trên `UX_RepRunLogs_TenantId_Job_Projection_DangChay` (`D-580`, §12 vòng đời). (b) `409` `eCommerce:Reports:0015`, dòng không đổi trường nào, nhịp L2 sau chạy được — **đỏ** nếu dòng sang `Queued`; (c) worker không chạy ngày nào, 1 log `Error`, dòng không đổi — **đỏ** nếu dòng sang `Running`; (d) `409` `eCommerce:Lock:0001` kèm `runId` lượt đang chờ, dòng không đổi — **đỏ** nếu `403`. `qa` negative control: bỏ **cả hai** guard ⇒ dòng kẹt `Running` và nhịp L2 sau `23505` | **BR-004**, **BR-005** |
| **TC-08** | ⬜ Lệch lộ ra, chặn chốt kỳ, và **một cửa đóng** (`D-578` ⑥) | **Integration** | ngày D (≤ hôm qua) projection `REP-003`; (i) nguồn lệch 1 đồng → đối chiếu; (ii) sửa nguồn/rebuild D → gọi **ngay** `ClosePeriodAsync` (không đối chiếu riêng); (iii) rebuild D rồi đọc D **trước** đối chiếu; sau đó `POST reconciliation` D; (iv) lệch vẫn còn (số khác) → đối chiếu lại; (v) dòng `TonKho` ngày quá khứ → đối chiếu lại; (vi) đối chiếu khớp hai lần; (vii) **PostgreSQL thật, EF thật** (không fake `BoVanHanh`): kỳ chưa có dòng mở, nguồn lệch 1 đồng chỉ phát hiện **trong** lần `ClosePeriodAsync`; và lặp lại (ii) trên PostgreSQL thật | (i) **1** dòng mở `Delta = 1` (`decimal.Compare`), `HasOpenMismatch = true`, chốt kỳ ⇒ `eCommerce:Reports:0014`; (ii) kỳ `DaChot`, dòng có `ResolvedAtUtc ≠ null`, `ResolvedBy = null` — **đỏ** nếu dòng còn mở / `0014`; (iii) `HasOpenMismatch` vẫn `true` — **đỏ** nếu rebuild tự đóng; sau đối chiếu ⇒ `false`; (iv) dòng giữ mở, **0** dòng mới; (v) vẫn mở (`KhongSoDuoc`) — **đỏ** nếu đóng; (vi) `ResolvedAtUtc` không đổi; (vii) `eCommerce:Reports:0014`; sau lời gọi **0** dòng `RepPeriodClose` `DaChot` của khoảng (rollback cả giao dịch, kể cả dòng kỳ vừa chèn); dòng lệch phát hiện lúc chốt **không** còn (rollback cùng — `D-578` (3)); sau đó `POST reconciliation` cùng ngày ⇒ **1** dòng mở — **đỏ** nếu kỳ `DaChot` (dòng lệch mới chưa lưu không được đếm); (ii) trên PostgreSQL thật xanh — **đỏ** nếu dòng vừa đóng vẫn bị đếm (đóng chưa lưu trước khi đếm). Phần `BanHang`/`TonKho` đã xanh từ `WP-32` (`REP-002` TC-95, TC-96); ca này đo projection `REP-003`. `qa` negative control: bỏ lời gọi đóng ⇒ (ii) đỏ; coi `KhongSoDuoc` là khớp ⇒ (v) đỏ; bỏ `SaveChangesAsync` trước lệnh đếm ⇒ (vii) đỏ | **BR-008**, NFR-004, `D-578` |
| **TC-09** | Chạy lại **10 lần** ⇒ hash không đổi | **Integration** | 10 lần cho cùng kỳ | hash read-model **giống hệt** | **BR-003**, NFR-011 |
| **TC-10** | Chuyển trạng thái **sai** ⇒ ném đúng mã | Unit | `Queued → HoanTat`, `Succeeded → BatDau`, `GhiCuaSo` lùi checkpoint, `YeuCauChayLai` không checkpoint | `0015` / `0015` / `0015` / `0017` (máy `RepRunLog` as-built, `D-575` (1)) | **BR-005** |
| **TC-11** | **0** `double`/`float` trong read-model | Unit (reflection) | duyệt assembly Reporting | **0** xuất hiện | **BR-006**, NFR-009 |
| **TC-12** | **Cách ly tenant** | **Integration** | tenant A và B cùng có dữ liệu | A **không** thấy dữ liệu B (kể cả export) | **BR-012**, NFR-008 |
| **TC-13** | **Thiếu giá vốn** ⇒ `NULL` + cờ, **không** `0` | Unit | SKU không có dòng `CostPrice` `DaDuyet = true`; ca thứ hai: giá vốn `USD`; ca thứ ba: chỉ thiếu giá trị **cuối kỳ** | **8** trường (`InventoryValueAmount`/`CogsAmount`/`OpeningValueAmount`/`ClosingValueAmount`/`TurnoverRatio`/`DaysOfInventory`/`GrossMargin1Amount`/`GrossMargin2Amount`) **đều `null`** **và** `CostMissing == true`; ca `USD` cũng vậy (không quy đổi); ca thứ ba ⇒ `CogsAmount` **cũng** `null` (tất cả hoặc không, `D-576` (3)); giá vốn `0` ⇒ số `0`, `CostMissing == false` | **BR-009**, D9 |
| **TC-14** | `BatBuocCoGiaVon = true` + thiếu giá vốn ⇒ **`ThieuGiaVon`** | Unit | tham số bắt buộc | `BusinessException` mang **cùng hằng** `ReportingErrorCodes.ThieuGiaVon` với `REP-002` (`eCommerce:Reports:0018`); **0** hằng thứ hai cùng nghĩa | **BR-009** |
| **TC-15** | **Hai cột phí sàn** | Unit | đơn **kênh sàn** (`Channel.Type = 1`) có `ChannelFeeAmount`, chưa có settlement | `ChannelFeeEstimatedAmount != null`; `ChannelFeeActualAmount == null`; `SettlementPending == true` | **BR-010** |
| **TC-16** | Huỷ/hoàn: ngoài nhóm tiền + đếm theo **ngày sự kiện** | Integration | 3 đơn tạo ngày D: A giao + đối soát D+1; B huỷ D+2; C hoàn về shop D+3 (không có `Delivered`); đơn E thiếu dòng `OrderStatusHistory`. Thêm: A được hoàn tiền thành công ở D+4 (một lần hoàn khác đang `Pending`); bảng ánh xạ huỷ/hoàn §5.2, mỗi giá trị một đơn, và đơn trả một phần; B có thêm dòng lịch sử huỷ thứ hai ghi sau nhưng `OccurredAtUtc` sớm hơn | ô D: `GrossOrders = 3`, nhóm tiền 0; ô D+1: `RevenueOrderCount = 1`, `NetRevenueAmount` = A; ô D+2: `CancelledOrders = 1`; ô D+3: `ReturnedOrders = 1`; E **không** đếm + 1 log `Warning` + metric; ô D+4: `RefundAmount` = đúng lần `Succeeded`, ô D+1 không đổi; trả một phần **không** đếm; B vẫn đếm ở D+2. **Đỏ** nếu B/C đếm ở ô D (theo đợt ngày tạo) hoặc vào nhóm tiền (`D-573` (2)(3)) | **BR-011** |
| **TC-17** | Tổng = **tổng các dòng đã chốt** (không làm tròn lại) | Unit | 3 dòng có `TaxAmount` lẻ | tổng = Σ dòng; **khác** `Round(Σ chưa làm tròn)` nếu có ca lẻ | **BR-007** |
| **TC-18** | Đối chiếu **thuế** với dữ liệu đã chốt | **Integration** | kỳ có hoá đơn đã phát hành | Σ `TaxAmount` read-model == Σ `OrderLine.TaxAmount` nguồn (**0 đồng**) | **BR-008** (`XC-006` BR-008) |
| **TC-19** | Kỳ **rỗng** ⇒ rỗng, **không** `500` | **Integration** | kỳ không có đơn/biến động | `200` + danh sách rỗng + `latestRunStatus` | **BR-013** |
| **TC-20** | Kỳ **tương lai** / khoảng sai / `TenantId` rỗng | Unit | `ToDate = hôm nay + 1`; `From > To`; khoảng 400 ngày; `TenantId = Guid.Empty` | `eCommerce:Reports:0002` / `0002` / `0003`; tenant rỗng ⇒ **cùng** hành vi đường đọc `REP-002` (không mã riêng, `D-575` (1) E8) | **BR-013**, §12 |
| **TC-21** | ⬜ **Hai lượt ghi thật** cùng ô — hàng rào cuối là UNIQUE `Rpt*` | **Integration** (PostgreSQL thật) | tắt khoá ô (chỉ trong test) + bỏ qua Redis; hai lượt ghi **thật** cùng ô `(tenant, projection, D)`, có **rào** `TaskCompletionSource` để `23505` chắc chắn: lượt 1 giữ giao dịch mở **sau** `INSERT`; lượt 2 chạy `DELETE` + `INSERT` (chặn ở UNIQUE chờ lượt 1); nhả rào ⇒ lượt 1 commit | đúng **một** commit; lượt kia `23505` ⇒ rollback, log `Error`, `RepRunLog` `Failed` + `LastErrorCode` (`D-275`); **0** dòng nhân đôi. (Chèn tay hai dòng `RepRunLog` `Running` **không** chứng minh job bị chặn — bỏ, `D-579`) | **D7**, bất biến 6 |
| **TC-22** | Metric dùng lại as-built, **0** tên mới; gauge độ trễ không đứng yên khi job lỗi | Unit | (i) duyệt `eCommerceMetricNames.All` trước/sau; giá trị nhãn `projection` của `REP-003` qua `MaChuoi`; (ii) đồng hồ giả, nhịp 5 phút: 1 nhịp thành công, 4 nhịp L2 lỗi; riêng: 4 nhịp rỗng; hai tenant, tenant đầu lỗi, tenant sau thành công; dựng lại Host sau 4 nhịp lỗi; chạy một lượt rebuild `REP-003` khi làn đang lỗi | (i) `All` **không** đổi số phần tử; `reporting_watermark_lag_seconds`/`reporting_projection_failed_total` phát với nhãn `projection` mới; `TC-06`/`TC-07` hiện có **vẫn xanh**; (ii) sau 4 nhịp lỗi gauge = `1200` (> 900 ⇒ cảnh báo) — **đỏ** nếu giữ `0`; 4 nhịp rỗng ⇒ `0`; hai tenant ⇒ gauge theo tenant lỗi; dựng lại Host ⇒ gauge vẫn ≥ `1200` (đọc `RptLaneMarks`); rebuild ⇒ gauge **không** đổi (R9) | **BR-014**, NFR-010 |
| **TC-23** | Nhãn metric **không** thuộc danh sách cấm | Unit | so nhãn dùng bởi `REP-003` với `eCommerceMetricTags.Forbidden` | **0** giao nhau | **BR-014**, NFR-010 |
| **TC-24** | Export đọc **một** snapshot nhất quán + ghi `RunId` | **Integration** | export → rebuild khoảng → export lại | tệp 1 không đổi sau rebuild; tệp 2 mang `RunId` mới; số liệu trong mỗi tệp khớp một thời điểm đọc | **BR-013**, D12 |
| **TC-25** | **`CoveredDays`** thiếu ngày ⇒ hiện rõ, không nội suy | Unit | kỳ 30 ngày nhưng chỉ có 20 snapshot | `CoveredDays = 20`; `DaysOfInventory` **không** được tính lại theo 30 | **BR-013** |
| **TC-26** | Cửa sổ đọc nguồn **bị chặn** | Unit | cổng kho: phát sinh khoảng 25 giờ; cổng đơn: 1001 id, trang 5001; API tồn theo ngày: 2 ngày không có `sku` | ba lời gọi cổng ném `ArgumentException` **trước** mọi truy vấn; API ⇒ `0002`; **không** có truy vấn toàn bảng | NFR-005, **BR-001** |
| **TC-27** | Chuyển kho: **hai bút toán**, đọc **theo từng kho** | **Integration** | một phiếu chuyển q=5 từ kho A sang B, cùng một SKU | kho A `TransferOutQty=5`, `ClosingOnHand` giảm 5; kho B `TransferInQty=5`, `ClosingOnHand` tăng 5; **không** có dòng net | `D-170`, **BR-001** |
| **TC-28** | ⬜ `TinhVongQuay` tiền/tiền + `MovementClass` | Unit (hàm thuần) | (i) `OpeningValue = 1.000.000`, `ClosingValue = 0`, `Cogs = 1.000.000`, kỳ 30 ngày; (ii) giá trị 2 đầu `= 0`; (iii) `Cogs = 0`, `ClosingQty > 0`; (iv) đầu kỳ `Qty = 0`; đầu kỳ `Qty ≠ 0` + snapshot `NULL`; (v) `CostMissing`; (vi) `Opening=100, Closing=0` (số lượng); (vii) làm tròn `DaysOfInventory`: kỳ 30 ngày, `TurnoverRatio = 7` (30/7 = 4,2857); kỳ 31 ngày, `TurnoverRatio = 2` (15,5) | (vii) `4` và `16` (`AwayFromZero`) — **đỏ** nếu cắt (`15`); (i) `TurnoverRatio = 2,000000`, `DaysOfInventory = 15` — **đỏ** nếu công thức `D-176` cũ (`20.000` đ/đv); (ii) `NULL`, không chia 0; (iii) `TurnoverRatio = 0`, `DaysOfInventory` `NULL`, `MovementClass = Dead`; (iv) `OpeningValueAmount = 0`, **không** `CostMissing`; snapshot `NULL` ⇒ `CostMissing` + 5 trường `NULL`; (v) `MovementClass = Unclassified (4)`, **không** `Fast`; (vi) `AverageQty = 50` (giữ hiển thị); chạy 2 lần ⇒ giống hệt | `D-576`, `D-176`, **BR-009** |
| **TC-29** | Cấu hình phương pháp giá vốn fail-closed + dòng chưa duyệt + giá vốn `0` | Unit | Setting `FIFO`/rác; `CostPrice.DaDuyet=false`; `Amount=0` | Job **NÉM** lúc khởi động (không rơi về mặc định); dòng chưa duyệt ⇒ `CostMissing = true` (không dùng giá trị đó); giá vốn `0` ⇒ **hợp lệ**, không `CostMissing` | `D-177`, **BR-009** |
| **TC-30** | Làn L2 = một job; Setting nhịp; cờ TẮT ⇒ T+1 | Integration | nhịp 1 phút; `Reporting.NhipJobPhut` = `0`/rác, `30`; `Reporting.KenhTrongNgay = false` | Dòng kênh hôm nay tươi ≤ 2 nhịp; `0`/rác ⇒ mặc định **5** (không 15); nhịp `30` hoặc cờ TẮT ⇒ báo cáo T+1, **0** nhãn "trong ngày" | `D-178`, **BR-013** |
| **TC-31** | Kênh web/offline: hai cột phí `NULL` + `pending=false`; cấm ghi `0` | Integration | đơn kênh `web`; quét đường ghi | Cả hai cột phí `NULL`, `SettlementPending = false`; **0** đường ghi `0` vào `ChannelFeeActualAmount`; CHECK `SettlementPending OR ChannelFeeActualAmount IS NULL` xanh | `D-179`, **BR-010** |
| **TC-32** | Grain **ngày × kênh × shop** + tổng theo kênh | Integration | 2 shop cùng kênh/ngày; đơn `ChannelShopId = null`; chạy lại | **2** dòng; chạy lại vẫn 2 dòng, số không đổi; đơn null ⇒ dòng `ChannelShopId IS NULL`, **0** dòng `Guid.Empty`; `SUM` theo `ChannelCode` = tổng các shop | `D-180`, **BR-003** |
| **TC-33** | Hàm thuần `TinhLaiGop` (LG1/LG2) | Unit | `Net=100, Cogs=60, phí=5, ship=10`; `VatAmount≠0`; phí `NULL`; ship `NULL` | `LG1=40`, `LG2=25`; VAT không đổi LG1/LG2 + quét hàm không chứa `Tax`/`Vat`; phí `NULL` ⇒ `LG2=LG1−ship`; ship `NULL` ⇒ `LG2=LG1−phí`; `CostMissing` ⇒ cả hai `NULL` | `D-181`, **BR-009** |
| **TC-34** | Retention fail-closed + dry-run | Unit | Setting `0`; âm/rác; `N>0`; dòng tháng cũ hơn `N` | `0` ⇒ xoá **0** dòng; âm/rác ⇒ **NÉM**, 0 dòng xoá; `N>0` ⇒ chỉ chi tiết cũ hơn mốc, **đúng mốc ⇒ giữ**; dòng tổng hợp tháng **vẫn còn**; dry-run mặc định ⇒ 0 dòng xoá | `D-182` |
| **TC-35** | Ranh giới `ACC-001` ↔ `Reporting` | Unit (quét mã nguồn) | quét `modules/AccountingHub/**` và `modules/Reporting/**` | `ACC-001`: **0** `IRepository<Rpt*`, **0** `Reporting.Domain`/`OrdOrders`/`InvStockLedger`; `Reporting`: **0** `Accounting*`/`AccExport*`; cùng `RunId` ⇒ file + `SHA-256` giống hệt | `D-183`, **BR-001** |
| **TC-36** | Công cụ drift chỉ đọc | Integration | nguồn lệch 1 đồng; đếm trước/sau; quyền | `GET /api/v1/reports/drift` trả lệch `= 1`; `RepRunLogs`/`RepConsistencyChecks`/`RptWatermarks`/`Rpt*` **không đổi**; thiếu `Reports.DriftInspect` (chỉ có `Reports.Reconcile`/`Rebuild`) ⇒ **403**; làn cùng projection đang chạy ⇒ `eCommerce:Lock:0001`; khoảng 32 ngày ⇒ `0003` | `D-184`, `D-575`, **BR-001** |
| **TC-37** | `SaleQty` = 3 loại xuất bán/giao | Unit | cùng ngày/kho/SKU: `Sale=3`, `RetailSaleOut=2`, `ShippingOut=2` + nhiều loại xuất khác | `SaleQty = 7`; loại khác (`TransferIn/Out`, `SupplierReturnOut`, `OtherOut`, `StocktakeLoss`, `DamagedOut`, `WarrantyHold`, `Hold`) **không** đổi `SaleQty`; đơn online `Confirmed` không sinh thêm `ShippingOut`; `ClosingOnHand` **không** đổi | `D-185`, **BR-001** |
| **TC-38** | ⬜ Giá vốn: chụp nguyên, làm tròn **một lần** ở dòng | Unit (hàm thuần) | (i) fact `CostUnitAmount = 12345.6789` ⇒ đọc đúng `12345.6789`; (ii) `Quantity = 1000`, `CostUnitAmount = 1000.125` (VND); (iii) ba dòng `Quantity = 1` × `0.4` | (ii) tiền dòng `1000125`, **đỏ** nếu `1000130`; (iii) `CogsAmount = 0` = Σ dòng đã làm tròn, **đỏ** nếu `1` (làm tròn tổng); API trả đúng số đã ghi (không làm tròn lại) | **BR-007**, **BR-009**, `D-566` |
| **TC-39** | ⬜ "—" thay `0` ở DTO/UI/xuất + cặp CHECK + luật gộp | Integration + FE | (i) dòng `CostMissing = true`; (ii) ba lệnh chèn tay: `CostMissing = false` với `CogsAmount NULL`; `CostMissing = true` với `InventoryValueAmount = 0`; `CostMissing = false` với `ClosingValueAmount NULL`; (iii) `PostgreSqlSchemaTests`; (iv) xuất XLSX phía máy chủ có ô `CostMissing`; (v) tổng kỳ 2 ngày cùng kênh, một ngày `CostMissing`; xếp kênh theo LG2 khi một kênh `CostMissing` | (i) DTO `null` (quét: **0** `?? 0`/`GetValueOrDefault` trên **8** trường); UI + CSV hiện "—", **đỏ** nếu `0`; (ii) **ba** lệnh ⇒ `23514`; (iii) `CostMissing` 3 bảng `NOT NULL`, **không** default; (iv) ô XLSX là chuỗi `"—"` + ghi chú lý do, **đỏ** nếu ô số rỗng hoặc `0`; (v) tổng LG1/LG2/giá vốn = `null`, `CostMissing = true`, `CostMissingCellCount = 1` — **đỏ** nếu ra số (`SUM` bỏ `NULL`); kênh thiếu đứng **cuối** + nhãn | **BR-009**, **BR-013** |
| **TC-40** | ⬜ Fact trước `WP-32` ⇒ nhãn đúng nguyên nhân | Integration | ngày D kỳ `DaChot` có ô `RptAggDailySales` phí `NULL` + fact `CostMissing = true`; ngày E kỳ mở tương tự; ngày F sau `WP-32` có một dòng thiếu giá vốn thật | D: số `null`, `ReadModelBeforeGrossMargin = true`, **không** nhãn PRC-001, **không** nút tổng hợp lại; E: `FeesNotAggregated = true`; F: nhãn PRC-001; **đỏ** nếu D/E hiện `0` hoặc nhãn PRC-001 (`D-571`) | **BR-009**, **BR-013** |
| **TC-41** | ⬜ Hai nhóm, hai mốc + khoá rời ô | Integration (PostgreSQL thật) | (i) đơn tạo D 23:30 +07, mốc giao D+2, đối soát D+3; (ii) cùng D+2 nhiều kênh/shop; (iii) đơn tạo D thuộc kỳ sẽ chốt, chốt kỳ, rồi huỷ ở D+5; (iv) shop S chỉ có một đơn ghi nhận ở D+2, nguồn đổi, rebuild `REP-002` **rồi** `REP-003` (`D-720` (2)); rebuild `REP-003` `{D1, D2, D3}` sau khi nguồn của cả ba ngày đổi và `REP-002` đã rebuild, **tiêm lỗi** khi ghi ô ngày thứ hai D2 | (i) ô D: `GrossOrders = 1`, nhóm tiền `0`, `RevenueOrderCount = 0`; ô D+2: `GrossOrders = 0`, `NetRevenueAmount = x`, `RevenueOrderCount = 1` — **đỏ** nếu ngày tạo; (ii) `Σ GrossRevenueAmount − Σ DiscountAmount` = `RptAggDailySales.Revenue` (`DonHang`, D+2) và `Σ ChannelFeeEstimatedAmount` = `RptAggDailySales.ChannelFeeAmount`, lệch 0 đồng — **đỏ** nếu `REP-003` tự xếp ngày thay vì đọc fact (`D-720`); (iii) lượt **không** ném `0011`, ô D giữ nguyên, ô D+5 `CancelledOrders = 1`; (iv) không còn số cũ của S; tiêm lỗi ở D2 ⇒ ô D1 = nguồn **mới** (đã commit), ô D2 **không** đổi, ô D3 không chạy (không đổi), rebuild `PartiallySucceeded` + `CheckpointDate = D1`; chạy tiếp ⇒ D2, D3 = nguồn mới, `Succeeded` — **đỏ** nếu cài "cả tập" (D1 không đổi) (`D-580` ⑥). `qa` negative control: đổi nguồn ngày nhóm tiền sang `CreationTime` ⇒ (i)(ii) đỏ | **BR-003**, **BR-011**, `D-573`, `D-580`, `D-720` |
| **TC-42** | ⬜ Cổng kỳ chốt + tuần tự với chốt kỳ (`D-572` ⑥) | Integration (PostgreSQL thật) | (i) ngày D `DaChot`, **chưa** có ô `REP-003`; (ii) có ô; (iii) lượt ghi giữ giao dịch mở sau cổng (rào `TaskCompletionSource`), gọi `ClosePeriodAsync` cùng khoảng; (iv) lượt ghi đến khi chốt kỳ đang giữ khoá; (v) đọc kỳ chốt không ô; (vi) lượt rebuild `{D1, D2}` (cùng kỳ K) giữ rào **giữa** hai UoW ngày (sau commit D1, trước UoW D2), gọi `ClosePeriodAsync` kỳ K. Mọi ca chốt kỳ: cờ `Reporting:DonHangTheoMocGiao` bật (`0021`) và `ToDate` < hôm nay (`D-712`) | (i) `eCommerce:Reports:0011`, **0** dòng chèn — **đỏ** nếu cho ghi lần đầu; (ii) `0011`, 0 dòng đổi; (iii) chốt kỳ chờ rồi băm sau commit **hoặc** `eCommerce:Lock:0001`; sau cùng số ô `REP-003` + `RptAggDailySales` của kỳ **bằng** số lúc băm, `SnapshotHash` khớp băm lại — **đỏ** nếu bỏ khoá shared/exclusive; (iv) chờ rồi `0011`; (v) số `null` + `ReadModelBeforeChannelReport = true` — **đỏ** nếu `0`; (vi) `ClosePeriodAsync` **không** chờ (khoá shared của D1 đã nhả lúc commit), kỳ `DaChot`, ô D1 của `REP-003` giữ số vừa commit, `SnapshotHash` = băm lại từ `RptAggDailySales` (băm **không** gồm bảng `REP-003`, `D-572` (4)); nhả rào ⇒ D2 `0011`, ô D2 không đổi, lượt `PartiallySucceeded` + `CheckpointDate = D1` — **đỏ** nếu chốt kỳ chờ/`Lock:0001` (UoW ngày lồng trong UoW ngoài, `D-580` ⑥). `qa` negative control: bỏ `pg_advisory_xact_lock_shared` ⇒ (iii) đỏ; bỏ `requiresNew` của UoW ngày ⇒ (vi) đỏ | **BR-002**, **BR-008**, `D-572`, `D-580` |
| **TC-43** | ⬜ Doanh thu ròng = `REP-002.RevenueNet`, không gồm ship thu (`D-574` ⑥) | Unit (hàm thuần) + Integration | đơn `DonHang`: dòng `UnitPrice = 100000`, `Quantity = 1`, chiết khấu chứng từ `10000`, `ShippingTotal = 30000`, giao + đối soát ngày D | ô D: `NetRevenueAmount = 90000`, `ShippingCollectedAmount = 30000`, `RptAggDailySales.Revenue` (`DonHang`, D) `= 90000` — **đỏ** nếu `120000`; `AovAmount = 90000 / 1`; `GrossMargin1Amount = NetRevenueAmount − CogsAmount_ô` (không cộng ship thu); nhiều kênh/shop ⇒ `Σ NetRevenueAmount = Revenue`, không cờ ⇒ `Σ GrossMargin2Amount = REP-002.GrossProfitAmount`, lệch 0 đồng; (vi) cùng phạm vi nhưng **một** ô `CostMissing` ⇒ `GetSummaryAsync` trả tổng LG2 `null` + `CostMissing = true` (**không** so đẳng thức với `REP-002`, cả hai cùng `null`) — **đỏ** nếu tổng ra số. `qa` negative control: cộng lại `ShippingCollectedAmount` ⇒ đỏ | **BR-007**, **BR-008**, `D-574` |
| **TC-44** | ⬜ Phân quyền giá vốn + quét chuỗi (`D-575` ⑥, `D-576` (5)) | Unit (reflection + quét) + Integration | user chỉ có `Reports` + `Reports.InventoryTurnover` / `Reports.ChannelPerformance`; thêm `Reports.GrossMargin`; quét `modules/**` + `src/**` | gọi `/inventory-turnover/cost`, `/channel-performance/margin` thiếu `GrossMargin` ⇒ **403**, đủ ⇒ `200`; reflection: DTO của method chỉ cần quyền xem **không có** thuộc tính khớp `InventoryValueAmount|CogsAmount|OpeningValueAmount|ClosingValueAmount|GrossMargin.*` (vắng mặt, không phải `null`); `BatBienPhanQuyenTests.TC02/TC02b` hai chiều cho 4 quyền mới; quét chuỗi **quyền/mã lỗi** — chỉ trong `**/Permissions/**`, `*PermissionDefinitionProvider*.cs`, `*ErrorCodes*.cs` và đối số `[Authorize(` — **loại trừ** `src/**/Migrations/**` (tên CLR `eCommerce.Reporting.Rpt*` do EF sinh, 163 dòng hôm nay): **0** `"eCommerce.Reporting.` / `eCommerce:Reporting:`; lưới an toàn: phép quét **thấy ≥ 1** hằng `"eCommerce.Reports.` (đỏ nếu phép quét không quét gì); mọi hằng `ReportingErrorCodes` **duy nhất**; seed `DbMigrator`: chỉ `admin` tenant có 4 quyền | **BR-001**, **BR-012** |
| **TC-45** | ⬜ L2 cửa sổ đọc lại + ngày đích tất định (`D-577` ⑥) | Integration (PostgreSQL thật) | (i) kỳ tháng 12 `DaChot` lúc 02/01, L2 chạy 03/01, cửa sổ phủ 31/12, **không** sự kiện mới cho 31/12; (ii) *nhóm đếm:* đơn huỷ có `OccurredAtUtc` 31/12, `CreationTime` 01/01 00:02, đếm vào ô 31/12 lúc 00:05, chốt tháng 12 ngày 02/01, nhịp 03/01 đọc lại; (iii) *nhóm đếm:* như (ii) nhưng dòng huỷ ghi 02/01 **sau** `ClosedAtUtc`; (iv) đơn huỷ A gán `CreationTime = t1` rồi giữ giao dịch mở (rào `TaskCompletionSource`), B có `t2 > t1` commit, L2 chạy, A commit, L2 chạy lại; (v) kỳ phủ hôm nay `DaChot` (chèn thẳng dòng kỳ — API không còn cho chốt, `D-712`): (v-a) đơn tạo từ trước, **xác nhận** hôm nay; (v-b) đơn **tạo** hôm nay sau lúc chốt. Ca của nhóm tiền quanh lúc chốt: TC-50 | (i) lượt `Succeeded`, **0** `Reports:0011`, ô 31/12 không đổi — **đỏ** nếu tập ô = cả cửa sổ; (ii) Σ `CancelledOrders` của ô 31/12 + 01/01 = **1**, ô 01/01 **không** đếm — **đỏ** nếu luật "đang `DaChot` lúc tổng hợp"; (iii) đếm vào ô 02/01, không `0011`; (iv) A **có** trong ô — **đỏ** nếu chỉ "`>` mốc" không chồng; (v-a) `0011` do lượt **`REP-002`** ném, không có fact ⇒ nhóm tiền của `REP-003` không ghi gì và `REP-003` **không** ném `0011` (`D-720` (7)); (v-b) `REP-003` ném `0011` từ nhóm đếm; cả hai: ô ngày `DaChot` **0** dòng đổi (ngày trước nó trong cùng lượt đã commit thì giữ, `D-580`) — **đỏ** nếu bỏ ngày `DaChot` có sự kiện đếm mới. `qa` negative control: thay so `ClosedAtUtc` bằng "đang `DaChot`" ⇒ (ii) đỏ | **BR-002**, **BR-003**, `D-577`, `D-720` |
| **TC-46** | ⬜ Projection `REP-003` **không** rẽ vào nhánh `REP-002`/tồn kho (§3 R1–R7, R10) | Integration | (i) `POST rebuild` projection `REP-003` khoảng D; (ii) `POST reconciliation` projection `REP-003` ngày quá khứ có lệch 1 đồng; (iii) `ClosePeriodAsync` không truyền projection; (iv) `MaChuoi`/`LaDoanhThu` với giá trị lạ (`(RepProjection)99`); (v) lượt đầu ghi `RepRunLog`/`RepConsistencyCheck` projection mới; (vi) `POST rebuild` projection `REP-003` (bảng ngày) khoảng **3 ngày quá khứ**; (vii) rebuild `TonKhoNgay`, `VongQuay` có `ToDate` = hôm nay; (viii) công tắc `Reporting:BaoCaoTonKhoKenh = false`, còn một dòng lệch mở của `HieuSuatKenh` trong kỳ: rebuild projection mới; chốt kỳ | (i) ô bảng `REP-003` ngày D được thay thế, `RptFactSalesLines`/`RptAggDailySales` **không** đổi — **đỏ** nếu chạy `ChayKhoangAsync`; (ii) **1** dòng lệch mở — **đỏ** nếu "0 lệch" (nhánh tồn kho hôm nay); (iii) danh sách đối chiếu lại gồm projection `REP-003`; (iv) **ném** — **đỏ** nếu trả `"ton-kho"`; (v) **không** `23514` (hai CHECK `Projection` đã nới); (vi) **không** `0013` — **đỏ** nếu R5 `KiemRebuildTonKho` chặn nhầm; `WindowsTotal = 3`, ba UoW ngày đều `GhiCuaSo` được, lượt `Succeeded`, `WindowsDone = 3` — **đỏ** nếu R6 `soNgay` = 1 (`GhiCuaSo` ngày thứ hai ném `0015`); (vii) `0002`; (viii) rebuild ⇒ `0013`, chốt kỳ **thành công** như trước `WP-33` | **BR-002**, **BR-008**, `D-575`, `D-578` |
| **TC-47** | ⬜ Khoá ô: rebuild ‖ L2 cùng ô (`D-579` ⑥) | Integration (PostgreSQL thật, bỏ Redis) | (i) rebuild `REP-003` ngày D giữ giao dịch mở **sau** khoá ô (rào `TaskCompletionSource`), L2 ghi D; (ii) giữ quá hạn 30 s; (iii) hai lượt có tập `{D1, D2}` / `{D2, D3}` chạy đồng thời — **mỗi UoW một ngày** (`D-580`), ca hồi quy thứ tự khoá; (iv) nguồn đổi + lượt A commit trong lúc B chờ; (v) TC-42 chạy cùng khoá ô | (i) L2 chờ; nhả rào ⇒ hai commit tuần tự, **0** `23505`, ô đúng một bộ dòng, số = nguồn lúc lượt sau tính — **đỏ** nếu bỏ khoá ô; (ii) L2 `eCommerce:Lock:0001`, log `Warning` không `Error`, ô không đổi; (iii) **không** `40P01`; (iv) ô cuối = nguồn mới — **đỏ** nếu B ghi số tính trước khi giữ khoá; (v) TC-42 vẫn xanh. `qa` negative control: bỏ lời gọi khoá ô ⇒ (i) đỏ | **BR-003**, bất biến 6, `D-579` |
| **TC-48** | ⬜ Dòng `Running` không còn ai chạy được nhịp sau kết thúc (`D-719` ⑥) | Integration (PostgreSQL thật; khoá phân tán có thật hoặc bộ giả giữ/nhả được) | dòng `Running` khoảng 3 ngày: (i) `Rebuild`, không ai giữ khoá, xong 1/3, chạy một nhịp rồi `resume`; (ii) như (i), xong 0/3, rồi `POST /rebuild` cùng khoảng với `reason` khác; (iii) như (i), xong 3/3; (iv) khoá của lượt đang có người giữ, `StartedAtUtc` lùi 5 giờ; (v) `Aggregate` L1/L2 kẹt, nguồn có đơn mới; (vi) pha 3 của lượt L2 ném lỗi DB một lần, rồi nhịp kế; (vii) chủ cũ dừng ở rào giữa hai ngày và mất khoá, nhịp khác kết thúc dòng, nhả rào; (vii-b) như (vii) nhưng lượt đã được `resume` và đang chạy với chủ mới trước khi nhả rào; (viii) dòng kẹt của tenant B, nhịp chạy ở host | (i) `PartiallySucceeded`, `CheckpointDate` giữ nguyên, `LastErrorCode = LuotMatChu`, 1 log `Warning`, **không** tự chạy tiếp; `resume` ⇒ `Succeeded`, ngày đã xong không chạy lại; (ii) `Failed`; lượt mới được nhận (`alreadyRequested = false`); (iii) `Succeeded`; (iv) dòng **không đổi** — **đỏ** nếu kết luận theo thời gian; (v) nhịp đó ghi được ô mới, **không** `23505`; (vi) như (v), **0** dòng `Running` còn lại; (vii) lần ghi sau của chủ cũ ném `0015`, UoW lùi, ô ngày đó không đổi; (vii-b) như (vii), chủ mới ghi đủ **mọi** ngày — **đỏ** nếu có ngày không được tính lại; (viii) dòng của B được kết thúc. `qa` negative control: bỏ `AttemptNo` ⇒ (vii-b) đỏ; bỏ bước dọn ⇒ (i)(ii)(iii)(v)(vi)(viii) đỏ; bỏ kiểm khoá ⇒ (iv) đỏ | **BR-004**, **BR-005**, `D-719` |
| **TC-49** | ⬜ Đếm đơn chưa có số phí theo kênh (`D-692` (7)) | Unit (hàm thuần) + Integration + FE | ngày D: ba đơn `web` (một đơn phí ship `15000`, một đơn phí ship `0`, một đơn trống); hai đơn sàn có `ChannelShopId` (một đơn trống `ChannelFeeAmount`), cả hai đã có phí ship | ô `web`: `ShippingFeeMissingCount = 1`, `ChannelFeeMissingCount = 0`; ô sàn: `0` và `1`; tổng mọi ô = hai cột cùng tên của `RptAggDailySales` (`DonHang`, D); `GrossMargin2Amount`, `SettlementPending`, `CostMissing` không đổi so với khi không đếm — **đỏ** nếu phí `0` bị đếm hoặc phí trống bị coi là `0`; FE và tệp xuất: số > 0 ⇒ hiện nhãn §10 cạnh LG2, `0` ⇒ không hiện | **BR-010**, **BR-013**, `D-692` |
| **TC-50** | ⬜ Nhóm tiền theo fact quanh lúc chốt kỳ, ngày hết fact, cờ tắt (`D-720` ⑥) | Integration (PostgreSQL thật) | (i) đơn xác nhận **trước** `ClosedAtUtc` mà chưa có fact lúc chốt; lượt `REP-002` rồi `REP-003` chạy sau chốt; (ii) ngày D mở chỉ có một đơn, đơn huỷ, `REP-002` xoá ô D, rồi một nhịp L2; (iii) tắt cờ `Reporting:DonHangTheoMocGiao`, rebuild `REP-002` rồi `REP-003` | (i) hai báo cáo ghi đơn vào **cùng** ngày, lệch 0 đồng — **đỏ** nếu đơn có ở `REP-002` mà mất ở `REP-003`; (ii) nhóm tiền ô D về `0`, `RevenueOrderCount = 0`; (iii) vẫn lệch 0 đồng. `qa` negative control: bỏ phần (b) của tập ngày đích (§4.2 (1)) ⇒ (ii) đỏ | **BR-003**, **BR-008**, `D-720` |
| **TC-51** | ⬜ Dấu của mọi loại bút toán lên mọi chiều tồn (`D-721` ⑥ (i)) | Unit | duyệt **mọi** giá trị `StockMovementType`: dựng tồn có sẵn số ở mọi chiều, gọi `ApplyMovement(type, 1)`; giá trị lạ `(StockMovementType)99` | độ lệch từng chiều bằng hàm thuần §6.1 — **đỏ** khi thêm loại mới mà quên; giá trị lạ ⇒ ném | **BR-003**, `D-721` |
| **TC-52** | ⬜ Giữ chỗ/khả dụng cuối ngày cộng từ sổ cái (`D-721` ⑥ (ii)–(v)) | Integration (PostgreSQL thật) | (ii) ngày D giữ 5, D+1 nhả 5, rebuild D ở D+2; (iii) chuỗi có giữ, chốt, tạm giữ, hàng lỗi; (iv) bút toán lùi về D, ghi ở D+3; (v) nhả ghi lùi về trước lúc giữ; (vi) lượt ba ngày, một bút toán lùi commit chen giữa hai ngày | (ii) `ClosingReserved = 5` — **đỏ** nếu `0`; (iii) cộng tới hiện tại = `InvItems` ở `Reserved` và `Available`; (iv) ô D…D+2 cùng đổi; (v) `0006`, lượt lỗi, log nêu kho và SKU, **không** có ô `0`; (vi) quét lại số dư, số ghi xuống đúng nguồn; không chen giữa thì số dư quét đúng **một** lần. `qa` negative control: đổi nguồn sang `InvItems` ⇒ (ii) đỏ | **BR-003**, **BR-008**, `D-721` |
| **TC-53** | ⬜ Bút toán lùi vào kỳ đã chốt (`D-722` ⑥) | Integration (PostgreSQL thật) | tháng M đã chốt; ghi nhập 10 lùi vào M; chạy L1, L3; chốt tháng M+1; tính vòng quay M+1 | ô của M không đổi; ngày mở đầu tiên có `OpeningQty` tăng 10, các ngày mở sau vẫn = tồn cuối ngày trước; L3 sinh dòng lệch mở ở ngày cuối M; chốt M+1 **thành công**; vòng quay M+1 lấy số lượng **và** giá trị đầu kỳ từ dòng đã chốt. `qa` negative control: lấy tồn đầu từ ô D−1 ⇒ đỏ | **BR-008**, `D-722` |
| **TC-54** | ⬜ Vòng quay theo `PeriodEnd` (`D-723` ⑥) | Integration (PostgreSQL thật) | (i) tháng 10, 11 chốt, 12 mở, tính quý 4; (ii) chốt tháng 12 rồi ghi lại; (iii) tháng 12 kết thúc mà chưa có dòng vòng quay, chốt kỳ; rebuild rồi chốt lại; (iv) kỳ đang chạy: chạy L1, gọi API, mở màn; (v) dòng tháng 12 và quý 4 cùng `PeriodEnd` cùng lệch | (i) dòng quý 4 được ghi, dòng tháng 10 và 11 giữ nguyên `Id`; (ii) `0011`; (iii) `0014`, sau rebuild chốt được; (iv) **0** dòng, API `200` rỗng, màn ghi "kỳ chưa kết thúc, có số từ ngày …"; (v) **hai** dòng lệch. `qa` negative control: xoá theo `PeriodStart` ⇒ (i) đỏ | **BR-002**, **BR-003**, **BR-008**, **BR-013**, `D-723` |
| **TC-55** | ⬜ Đơn trống kho ⇒ thiếu, không cộng một phần (`D-724` ⑥) | Integration + FE | SKU bán 3 ở quầy kho A, 5 online trống kho; kho B có tồn SKU đó; sau đó fact có kho rồi rebuild | dòng kho A **và** B đều `CostMissing = true`, năm số `NULL`, số lượng vẫn đủ — **đỏ** nếu `CogsAmount` = giá vốn của 3 hoặc `0`; `FactLinesWithoutWarehouse > 0`; màn và tệp xuất ghi "chưa biết đơn xuất từ kho nào", **không** ghi "chưa có giá vốn"; sau rebuild có số | **BR-009**, **BR-013**, `D-724` |
| **TC-56** | ⬜ Tuổi tồn (`D-725` ⑥) — **bỏ ca này nếu người không ký `D-725`** | Unit (hàm thuần) | tồn 10; nhập 4 cách 5 ngày, 3 cách 40 ngày, hết lịch sử | năm nhóm `4 / 3 / 0 / 0 / 0`, không rõ tuổi `3` — **đỏ** nếu 3 đó nằm ở `> 180`; tổng sáu nhóm luôn = `ClosingOnHand` | **BR-013**, `D-725` |
| **TC-57** | ⬜ Cờ COD chưa đối soát (`D-726` ⑥) | Unit + Integration | bảng ca `CodAmount` {trống, `0`, `100000`} × năm giá trị `ReconciliationStatus`; đơn thành `Matched` sau 10 ngày (ngày còn mở); đơn thành `Matched` **sau** khi chốt kỳ | cờ bật đúng khi `CodAmount` trống hoặc khác `0` **và** trạng thái `AwaitingReconcile`/`Mismatched` (4 ô), còn lại tắt; ngày mở: cờ ô cũ về `false` ở nhịp sau; kỳ chốt: ô giữ cờ, L3 **0** dòng lệch | **BR-010**, **BR-013**, `D-726` |
| **TC-58** | ⬜ Không mất thay đổi khi job nghỉ lâu; mở lại rồi chốt lại kỳ | Integration (PostgreSQL thật) | (i) Host nghỉ 5 ngày (lookback 3): có bút toán kho và đơn huỷ ở ngày nghỉ đầu tiên; (ii) sự kiện huỷ đã dời sang ngày `s`, mở lại kỳ, L2 chạy, chốt lại | (i) L1, L2 đều tính đủ ngày đó — **đỏ** nếu cửa sổ cố định 3 ngày; (ii) tổng số huỷ của mọi ngày vẫn = 1, không đếm đôi, không mất | **BR-003**, **BR-011**, `D-577` |

### 14.2 Fixture skeleton (xUnit)

```csharp
public class ReportingAggregationTests
{
    /// TC-04/TC-09 — chay lai PHAI idempotent (khoa nghiep vu + thay the ca o, D-47).
    [Fact]
    public async Task TC09_chay_lai_10_lan_thi_hash_readmodel_khong_doi()
    {
        var sut = TaoJobVoiNguonCoDinh();

        await sut.RunAsync(Ngay, default);
        var hash1 = await BamHashReadModelAsync(Ngay);
        var soDong1 = await DemDongReadModelAsync(Ngay);

        for (var i = 0; i < 9; i++)
        {
            await sut.RunAsync(Ngay, default);
        }

        Assert.Equal(hash1, await BamHashReadModelAsync(Ngay));
        Assert.Equal(soDong1, await DemDongReadModelAsync(Ngay));   // KHONG nhan ban
    }

    /// TC-08 — doi chieu lech thi LO RA (dong lech mo) va CHAN chot ky (BR-008, D-575 (4)).
    [Fact]
    public async Task TC08_doi_chieu_lech_thi_co_dong_lech_mo_va_chot_ky_nem_0014()
    {
        var sut = TaoJobVoiNguonLech(1m);       // lech dung 1 dong

        await sut.DoiChieuAsync(Ngay, default);

        var lech = Assert.Single(await DocLechMoAsync(Ngay));
        Assert.Equal(0, decimal.Compare(1m, lech.Delta!.Value));   // CAM ==
        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChotKyChuaNgayAsync(Ngay));
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, ex.Code); // eCommerce:Reports:0014
    }

    /// TC-08 (ii) — rebuild roi CHOT KY ngay: doi chieu lai trong ClosePeriodAsync DONG dong lech (D-578),
    /// thay doi phai LUU truoc khi dem (PostgreSQL that — fake BoVanHanh khong phu).
    [Fact]
    public async Task TC08_rebuild_roi_chot_ky_thi_dong_dong_lech_va_DaChot()
    {
        var sut = TaoJobVoiNguonLech(1m);
        await sut.DoiChieuAsync(Ngay, default);              // (i) 1 dong mo
        SuaNguonChoKhop(Ngay);
        await RebuildNgayAsync(Ngay);                         // rebuild KHONG tu dong

        var ky = await ChotKyChuaNgayAsync(Ngay);             // KHONG goi doi chieu rieng

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        var dong = Assert.Single(await DocLechAsync(Ngay));
        Assert.NotNull(dong.ResolvedAtUtc);
        Assert.Null(dong.ResolvedBy);                         // NULL = he thong dong
    }

    /// TC-10 — chuyen trang thai sai PHAI nem 0015 (may RepRunLog as-built, BR-005).
    [Fact]
    public void TC10_luot_da_Succeeded_goi_BatDau_thi_nem_0015()
    {
        var luot = TaoLuotDaHoanTat(RepProjectionMoiCuaRep003);

        var ex = Assert.Throws<BusinessException>(() => luot.BatDau(DateTime.UtcNow, "host"));

        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, ex.Code);
    }

    /// TC-13 — thieu gia von thi la NULL + co, KHONG duoc ghi 0 (BR-009).
    [Fact]
    public void TC13_thieu_gia_von_thi_lai_gop_la_NULL()
    {
        var dto = TaoDtoKhongCoGiaVon();

        Assert.Null(dto.GrossMargin1Amount);
        Assert.Null(dto.GrossMargin2Amount);
        Assert.True(dto.CostMissing);
        // 0 la gia tri SAI, khong phai "khong biet" (D-181)
    }
}

public class ReportingMetricRegistryTests
{
    /// TC-22 — REP-003 dung lai metric as-built (0 ten moi), chi them gia tri nhan projection.
    [Fact]
    public void TC22_rep003_dung_lai_metric_as_built()
    {
        string[] dungLai = [eCommerceMetricNames.ReportingWatermarkLagSeconds,
                            eCommerceMetricNames.ReportingProjectionFailedTotal];

        foreach (var ten in dungLai)
        {
            Assert.Contains(ten, eCommerceMetricNames.All);
        }

        Assert.DoesNotContain("reporting_readmodel_lag_seconds", eCommerceMetricNames.All);
        Assert.DoesNotContain("reporting_snapshot_rows_pending", eCommerceMetricNames.All);
    }

    /// TC-23 — cam nhan cardinality cao (BR-014).
    [Fact]
    public void TC23_nhan_metric_reporting_khong_cardinality_cao()
    {
        Assert.Empty(eCommerceMetricTags.Allowed
            .Intersect(eCommerceMetricTags.Forbidden, StringComparer.OrdinalIgnoreCase));
    }
}
```

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] **58 test case** ở §14.1 pass (57 nếu người không ký `D-725`), phủ **hết 14 BR** và **12 NFR** (TC-07/08/21/42/45/46/47/48/50/52/53/54/58 + negative control trên PostgreSQL thật); NFR-013 đo tay một lần trước release theo §13
- [ ] **TC-07 (b)(c) + TC-48 xanh** — lượt `Aggregate` không chạy tiếp được; không dòng `Running` nào kẹt sau khi Host dừng (`D-719`, chặn đóng `W33-2`)
- [ ] **TC-01/TC-02/TC-03 xanh** — chứng minh bằng **quét mã nguồn**: đường đọc báo cáo **không** chạm bảng giao dịch (đây là DoD của GĐ3: `docs/implementation-plan.md:213`)
- [ ] **TC-08 xanh** — lệch nguồn **lộ ra** (dòng `RepConsistencyCheck` mở + cờ đọc) và **chặn chốt kỳ** `0014` (`D-575` (4)); (vii) trên PostgreSQL thật: lưu trước khi đếm dòng mở
- [ ] **TC-41 (iv) + TC-42 (vi) xanh trên PostgreSQL thật** — một UoW mỗi ngày đích, lượt dừng ở ngày lỗi có checkpoint, chốt kỳ không chờ giữa hai ngày; bỏ `requiresNew` ⇒ đỏ (`D-580`)
- [ ] **TC-42 xanh trên PostgreSQL thật** — cổng `0011` kể cả ô chưa có + advisory lock shared/exclusive với `ClosePeriodAsync`; negative control bỏ khoá ⇒ đỏ (`D-572`)
- [ ] **TC-43/TC-44 xanh** — doanh thu ròng = `REP-002.RevenueNet`; phân quyền giá vốn + quét **0** chuỗi `eCommerce:Reporting:`/`"eCommerce.Reporting.` (`D-574`, `D-575`)
- [ ] **TC-21 + TC-47 xanh** trên PostgreSQL thật — khoá ô tuần tự hoá rebuild ‖ L2; bỏ khoá ô ⇒ hàng rào cuối UNIQUE `Rpt*` bắt `23505`, 0 dòng nhân đôi (`D-579`)
- [ ] **TC-08 + TC-46 xanh** — dòng lệch đóng ở một cửa khi đối chiếu khớp; projection `REP-003` không rẽ vào nhánh `REP-002`/tồn kho (`D-578`, §3 R1–R10)
- [ ] **TC-50…TC-55, TC-57, TC-58 xanh** — nguồn nhóm tiền, cộng dồn sổ cái, kỳ chốt, vòng quay theo `PeriodEnd`, thiếu kho, cờ COD (`D-720`…`D-724`, `D-726`)
- [ ] **TC-22/TC-23 xanh** và `MetricsTests` **hiện có vẫn xanh** (**0** metric mới — dùng lại 4 metric `reporting_*` as-built với nhãn `projection` mới)
- [ ] **Bảng đăng ký khoá của `XC-003` §5 đã bổ sung các khoá `report:*` đang dùng thật và `report:aggregate`, `report:export`** (§8.2; sửa `XC-003` **trước** khi code — quy tắc vàng)
- [ ] **§15.2 F3** (thiếu `TaxRate`/`TaxClassificationId` trên `OrderLine`) **đã được xử lý hoặc có quyết định bằng văn bản**; ✅ **F5** (tiền tố khoá) đã kiểm 24/11 — không còn vướng mắc
- [ ] UI: **độ trễ**, **chênh lệch đếm ↔ số dòng**, **kết quả rỗng**, **3 cờ tin cậy** + **4 cờ đọc** (`ReadModelBeforeGrossMargin`, `FeesNotAggregated`, `ReadModelBeforeChannelReport`, `HasOpenMismatch`) + nhãn `D-573`/`D-574` đều hiển thị đúng (BR-013, §10)
- [ ] Xuất file khớp số liệu (`ACC-001` đối chiếu lệch **0 đồng**)
- [ ] Retention: job dọn chạy thật **gated bởi kế toán duyệt hạn lưu trữ** (mặc định TẮT — D-182), đo dung lượng read-model (**≤ 20 %**)
- [ ] Tài liệu này cập nhật khớp code

### 14.4 Definition of Ready

- [x] ✅ Hiện trạng **đã kiểm bằng code thật**: `modules/Reporting/**` **đã có** fact doanh thu/tồn + `TongHopBaoCaoService` (D-176, D-183); **chưa có** `RptInventoryDailySnapshots`/`RptInventoryTurnover`/`RptChannelDailyPerformance`; sổ lượt/lệch dùng as-built `RepRunLog`/`RepConsistencyCheck` (`D-575`)
- [x] ✅ **`REP-001`** (read-model & job tổng hợp) — **phải Approved TRƯỚC**; tài liệu này **giả định khung `Rpt*` + job base đã có**
- [x] ✅ `XC-001` (`Money`) đã có trong code (`shared/eCommerce.Kernel/Money/Money.cs`)
- [x] ✅ **Chốt công thức** vòng quay / ngày tồn kho / lãi gộp (§15.1 Q1, Q6 — D-176, D-181)
- [ ] **Chốt ngưỡng** `MovementClassThresholds` (mặc định `30,90,180` ngày) theo ngành hàng
- [x] ✅ **Chốt** làn L2 (trong ngày) ở GĐ3 = **một job** `D-172`, không consumer ETO bắt buộc (D-178)
- [x] ✅ **Chốt** `ChannelShopId` **nullable** + unique **`NULLS NOT DISTINCT`** (bỏ sentinel `Guid.Empty` — D-180)
- [ ] **Đã bổ sung các khoá `report:*`** (§8.2) vào bảng đăng ký `XC-003` §5
- [x] ✅ **Đã chốt** chỗ đặt cổng đọc: module nguồn khai và cài (§0.1 D3, §6.1, `REP-003-arch` §2)
- [ ] Nguồn giá vốn đã có (`PrcCostPrices` **đọc** đã có; cần **đường ghi/động cơ** ở **Pricing** (`PRC-001`) — D-177/D-186) **hoặc** chấp nhận phát hành bản `REP-003` **không có lãi gộp** (cờ `CostMissing`)
- [x] ✅ `WP-32` (`REP-002`) đã thêm `RptFactSalesLines.CostUnitAmount`/`CostMissing` + **năm** cột phí `RptAggDailySales` (migration `20261227025615_Wp32_BaoCao_LaiGop`; `D-566`, `D-570` (3), `D-692`) — `CogsAmount`/LG1 của `REP-003` đọc các cột này
- [x] ✅ **Chốt** kỳ `DaChot` + tuần tự với chốt kỳ (`D-572`), mốc ngày hai nhóm (`D-573`), doanh thu ròng (`D-574`), đồng nhất bề mặt `WP-26` (`D-575`), đơn vị vòng quay (`D-576`) — **TẠM CHỐT (DEC)**, kế toán duyệt lô trước release (M4)
- [x] ✅ Đã có từ `WP-32`, `WP-33` dùng lại: cổng kỳ chốt và cách giới hạn hạn chờ (`ICongKyChot`, `CongKyChot.cs`, `D-572` (3)); kết quả đối chiếu ba trạng thái và cửa đóng (`KetQuaSoNgay`, `SoDoiChieu.ChonDongDong`, `DongDoDoiChieuKhop`, `D-696`); tuần tự hoá đối chiếu song song (`GiuDeDoiChieuAsync`, §8.2 #14); lưu trước khi đếm (`D-695`)
- [x] ✅ `arch` WP-33 đã trả lời ở `REP-003-arch` v0.2: cơ chế lượt chết và tên `LuotMatChu` (§4); nguồn ngày nhóm tiền (`D-720`); tên `RepProjection`/`RepMismatchKind`, R1–R10; ánh xạ huỷ/hoàn; không gian khoá `3204`, `3205`; nơi lưu mốc của làn; ngày nhận sự kiện dời khi mở lại kỳ. **Không** dựa hàng rào `RepRunLogs` để chặn lượt ghi (`D-579` thay vế này của `D-575` (5))
- [x] ✅ **Chốt** `REP-003-Q17` (`D-577`, TẠM CHỐT DEC): lookback = cửa sổ đọc lại theo mốc hệ thống; ngày đích tất định so `ClosedAtUtc` **chỉ còn** áp cho nhóm đếm và hoàn tiền, nhóm tiền theo `D-720`
- [ ] **Người ký phần chênh** (đầu §15.4) trước khi code `W33-2`; `D-725` (tuổi tồn) ký hoặc bỏ riêng
- [ ] Trước release: `tools/data-migration/backfill-inventory.ps1` chế độ mặc định (chỉ đọc) trên DB thật phải **0** lệch (`D-721` (5))
- [ ] **Nợ chuyển `REP-002` (phiên khác sửa, không chặn WP-33):** `WP-32` đã trả (i) cổng kỳ chốt dùng chung, (v) luật dời ngày — theo `D-683`, **không** theo `D-577`, (vi) race rebuild ‖ job (`GiuDeGhiDonHangAsync`). Còn lại: (ii) §6.3 đổi "`GrossProfitAmount` = LG2" thành đẳng thức có phạm vi (`D-574` (3)); (iii) **mở câu kế toán chung `REP-002` + `REP-003`**: *"phí ship thu khách có là doanh thu ròng không (khi LG2 đã trừ toàn bộ phí ship trả hãng)?"* — chủ = kế toán R3-3, xem lại trước release; đổi thì đổi **một** hàm dùng chung cho cả hai báo cáo (`D-574` (5))
- [ ] **Nợ chuyển `REP-001`/`WP-26` (không chặn WP-33, chặn release):** `WP-32` đã trả câu ở BR-012, race ghi `DonHang`, khoá giữ tới commit (F10) và "lưu trước khi đếm". Còn lại: dòng lệch `TonKho` của ngày đã qua (as-built chỉ so được hôm nay, `ReportAdminAppService.cs:592-610`) vẫn chặn chốt kỳ **vĩnh viễn** — `arch` + `ba REP-001` chọn (bộ so tồn kho quá khứ từ sổ cái, hoặc đóng tay có lý do + quyền riêng = câu DEC riêng) **trước release** (`D-578` (5), `D-696` (6))
- [x] ✅ `Q7` (`D-611`: giữ vô hạn), `Q21` (`D-720`), `Q22` (`D-721`) đã đóng. `Q23` (`D-727`) còn mở, **không** chặn lát nào

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng |
|---|---|---|---|---|
| **Q1** | **Công thức chốt** cho "tồn kho luân chuyển": vòng quay = `COGS / tồn bình quân` (bình quân 2 đầu kỳ) hay bình quân **theo ngày**? Ngày tồn kho = `SốNgàyKỳ / VòngQuay`? | **Kế toán trưởng + BA** | ✅ `Closed (D-176)` — tồn bình quân **2 đầu kỳ** `(OpeningQty+ClosingQty)/2`; `CoveredDays < SốNgàyKỳ` ⇒ banner, **không** nội suy | Sai công thức ⇒ **mọi kết luận nhập hàng sai**; và **không có cách phát hiện** vì cả hai cách đều "ra số" |
| **Q2** | **Giá vốn lấy từ đâu** và theo phương pháp nào (bình quân gia quyền di động / FIFO)? Giá vốn lấy **tại thời điểm bán** hay **giá vốn hiện tại**? | Kế toán trưởng | ✅ `Closed (D-177)` — **bình quân gia quyền di động**; giá vốn **tại ngày bán** (UTC+7) từ `PrcCostPrices` **`DaDuyet = true`** qua **một** method hợp đồng; thiếu ⇒ NULL + cờ; chủ động cơ = **Pricing** (`PRC-001`, **D-186**) | **Chặn** lãi gộp và vòng quay (BR-009 chỉ là giải pháp tạm) |
| **Q3** | Có cần làn **trong ngày** (< 15 phút) cho hiệu suất kênh ngay ở GĐ3, hay **T+1** là đủ? | BA + Vận hành | ✅ `Closed (D-178)` — giữ **< 15 phút**; L2 = **đúng một job** `D-172` (5 phút, lookback 3 ngày); cờ TẮT ⇒ T+1 trung thực | Ảnh hưởng khối lượng công việc; **không** còn phụ thuộc ETO GĐ1 |
| **Q4** | **Phí sàn thực tế** (settlement) lấy từ `REC-002`; GĐ3 đã có `REC-002` chưa? Nếu chưa, báo cáo chấp nhận chỉ có **dự kiến**? | Kiến trúc trưởng | ✅ `Closed (D-179)` — `REC-002` thuộc **GĐ5**; GĐ3 giữ phí dự kiến + cột thực tế **luôn NULL** + cờ `SettlementPending` (chỉ kênh sàn) | Ảnh hưởng cột lãi gộp kênh: LG2 mang nhãn *"tạm tính"*, không **âm giả** do bịa `0` |
| **Q5** | Báo cáo kênh cần chi tiết tới **từng `ChannelShop`** hay chỉ tới `ChannelCode`? | Quản lý kênh | ✅ `Closed (D-180)` — grain `(TenantId, BusinessDate, ChannelCode, ChannelShopId)`; `ChannelShopId` **nullable** + unique **`NULLS NOT DISTINCT`** (bỏ sentinel `Guid.Empty`); tổng kênh = `GROUP BY ChannelCode` + `SUM` | Ảnh hưởng unique index + số dòng |
| **Q6** | **Định nghĩa lãi gộp**: đã trừ **phí sàn**, **phí vận chuyển trả hãng**, **thuế** chưa? | **Kế toán trưởng** | ✅ `Closed (D-181)` — tách **2 chỉ tiêu** `GrossMargin1Amount`/`GrossMargin2Amount` (LG2 trừ phí sàn + `Order.ShippingFeeActual`); **không** trừ VAT lần hai; phí/ship `NULL` ⇒ không cấn trừ | **Cùng một từ "lãi gộp" nhưng hai con số khác nhau** ⇒ đây là loại mâu thuẫn hay gặp giữa kế toán và kinh doanh |
| **Q7** | **Retention**: chi tiết ngày 24 tháng có đủ cho giải trình thuế/kiểm toán, hay phải giữ **lâu hơn**? | Kế toán trưởng + Vận hành | ✅ `Closed (D-182)` về **thiết kế** — Setting `DetailRetentionMonths` mặc định **`0` = TẮT** (giữ vô hạn); `24` là **đề xuất**; tháng giữ vô hạn; job dọn fail-closed + dry-run. Người đã trả lời 22/12/2026: **giữ vô hạn** (`D-611`) | Ảnh hưởng dung lượng + nghĩa vụ lưu trữ |
| **Q8** | `ACC-001` **tự lấy** read-model hay `REP-003` **xuất file** cho `ACC-001`? | Kiến trúc trưởng + Kế toán | ✅ `Closed (D-183)` — `ACC-001` **tự đọc** qua hợp đồng chỉ đọc `IReportFactReader` (in-process); file + `SHA-256` + `AccExportRuns`/`AccExportArtifacts` append-only ở `ACC-001`; `REP-003` **không** xuất artifact kế toán | Ảnh hưởng ranh giới 2 module và trách nhiệm lưu vết |
| **Q9** | Có cần **API/CLI so sánh read-model với nguồn** để tự động phát hiện trôi (ngoài job đêm)? | Vận hành | ✅ `Closed (D-184)` — **có**: GET drift chỉ đọc + quyền riêng; dùng **chung** hàm kiểm lệch với job; **0 ghi** `Rpt*`/run/watermark. Tên + route thay một phần bởi `D-575` (2): `eCommerce.Reports.DriftInspect`, `GET /api/v1/reports/drift` | Thuộc `REP-001`/`XC-005` |
| **Q10** | `SaleQty` gồm những `StockMovementType` nào — chỉ `Sale` + `RetailSaleOut`, hay gồm cả `ShippingOut` (hàng rời kho để giao)? | BA + Vận hành | ✅ `Closed (D-185)` — `{Sale=3, RetailSaleOut=19, ShippingOut=11}`; **không** `ABS`, **không** trừ trả lại; `ClosingOnHand` vẫn là tồn thật (mọi `MovementType`, áp **dấu** theo `ApplyMovement`) | Thiếu `ShippingOut` ⇒ `SaleQty` **đếm thiếu** đơn giao vận trong khi `ClosingOnHand` vẫn đúng ⇒ lệch **im lặng** giữa cột và tồn |
| **Q11** | **Chủ động cơ giá vốn** (đường ghi + định giá): **Pricing** (`PRC-001`) hay **`ACC-001`**? | **Kiến trúc trưởng + Kế toán trưởng** | ✅ `Closed (D-186)` — chủ = **Pricing (`PRC-001`)**: sở hữu bảng `PrcCostPrices` + đường ghi + động cơ **bình quân gia quyền di động** + duyệt (`CostPrice.Duyet`), **chỉ Pricing ghi**; `INV-001` chỉ cấp đơn giá nhập (`StockDocumentLine.UnitPrice` ↔ `UnitCost`, không rename — D-09); `ACC-001` chỉ tiêu thụ qua `IReportFactReader` (D-183) + một method additive của `ICostPriceAppService` (chỉ `DaDuyet = true`), không sở hữu/ghi ngược; động cơ đọc Inventory qua hợp đồng chỉ đọc ở `Inventory.Application.Contracts` | Chốt chủ ⇒ hết mâu thuẫn `inv-001`/`prc-001`; đường ghi/động cơ = WP GĐ3 trước lãi gộp `REP-002`; `REP-003`/`ACC-001` vẫn **đỏ cứng** §2.1 tới khi có code |
| **Q12** | Ghi ô `REP-003` vào ngày thuộc kỳ **`DaChot`**: (a) cổng `Reports:0011` cho mọi ghi, kể cả lần đầu (kỳ chốt trước `WP-33` không có số `REP-003`, khuôn `D-571`), tuần tự với chốt kỳ theo cách `REP-002` chọn; (b) cho ghi lần đầu, cấm ghi đè; (c) `REP-003` không chịu khoá kỳ, nhãn "có thể khác `REP-002`" | DEC | ✅ `Closed — D-572` — (a): cổng `0011` cho **mọi** ngày của tập ô bị chạm, kể cả ô chưa có; cờ đọc `ReadModelBeforeChannelReport`; dịch vụ cổng dùng chung + advisory lock shared (ghi) / exclusive (chốt kỳ), hết hạn ⇒ `Lock:0001` | §8.2 #8, §12, TC-42 |
| **Q13** | Mốc `BusinessDate` của đơn trong `RptChannelDailyPerformance`: (a) mọi cột theo mốc giao `D-567`; (b) theo `Order.CreationTime` như `WP-08`; (c) doanh thu/giá vốn/phí/LG theo mốc `D-567`, cột đếm đơn theo ngày tạo, nhãn rõ | DEC | ✅ `Closed — D-573` — (c) sửa một điểm: nhóm tiền theo đúng tập đơn + ngày nguồn `DonHang` `REP-002` (đọc từ fact, `D-720`); `GrossOrders` theo ngày tạo; huỷ/hoàn theo **ngày sự kiện** `OrderStatusHistory.OccurredAtUtc`; thêm `RevenueOrderCount` | §5.2, §6.1, §8.2 #9, TC-16, TC-41 |
| **Q14** | `NetRevenueAmount` (gồm phí ship thu) vs `REP-002.RevenueNet` (không gồm) — nợ `D-181` (7)(ii) | Kế toán trưởng | ✅ `Closed — D-574` — `NetRevenueAmount = GrossRevenueAmount − DiscountAmount` = `REP-002.RevenueNet`; ship thu là cột thông tin; `Σ GrossMargin2Amount = REP-002.GrossProfitAmount`. Nợ: câu kế toán chung `REP-002` + `REP-003` về ship thu (§14.4) | §5.2, LG1/LG2, AOV, TC-43 |
| **Q15** | Đồng nhất `REP-003` với bề mặt as-built `WP-26`: mã lỗi `eCommerce:Reports:*`, quyền `eCommerce.Reports.*` + quyền hẹp cho số giá vốn (`D-270`, `D-568`), sổ lần chạy `RepRunLog`/`RepConsistencyCheck` thay `RptAggregationRuns`/`RptReconciliations` | DEC (+ ARCH) | ✅ `Closed — D-575` — (a): bảng ánh xạ E1–E9; quyền `Reports.{InventoryTurnover, ChannelPerformance, DriftInspect, Export}` + số giá vốn đòi `Reports.GrossMargin`; bỏ 2 bảng + vòng đời publish, thay bằng lệch lộ ra + `0014` + cờ đọc | §1, §3, §5, §6.2, §9, §10, TC-03/07/08/10/14/20/36/44 |
| **Q16** | Đơn vị `TurnoverRatio` (`D-176`: tiền / số lượng): (a) `CogsAmount / giá trị tồn bình quân`; (b) `SaleQty / AverageQty`; (c) giữ `D-176` | Kế toán trưởng | ✅ `Closed — D-576` — (a): `2 × CogsAmount / (OpeningValueAmount + ClosingValueAmount)`; 2 cột giá trị mới; tất cả hoặc không; `MovementClass` thêm `4 = Unclassified` | §5.2, TC-28, TC-13, TC-39 |
| **Q17** | Lookback 3 ngày của L2 (`D-172`) có phải là **tập ô bị chạm** của `D-572` (1) không? (a) **không** — lookback chỉ là cửa sổ **đọc lại**; tập ô = ngày của sự kiện mới theo `D-573` (5), nhặt bằng mốc nước tăng đơn điệu (`ConfirmedAtUtc`, `Order.CreationTime`, `OrderStatusHistory.CreationTime`) ⇒ ngày `DaChot` không có gì mới không vào tập, L2 không đỏ; (b) **có** — tính lại cả cửa sổ như as-built ⇒ ngày `DaChot` trong lookback ⇒ `0011` rollback cả lượt mỗi nhịp tới khi ngày rời cửa sổ; (c) tính lại cả cửa sổ nhưng **bỏ** ngày `DaChot` khỏi cửa sổ trước khi lập tập (log, không ném) | DEC | ✅ `Closed — D-577` — (a) sửa một điểm: lookback = cửa sổ **đọc lại chồng** theo mốc hệ thống (cấm chỉ "`>` mốc", không dùng `RptWatermark.LastAggregatedDate`); tập ô = ngày đích; ngày đích **tất định** — dời chỉ khi mốc `> ClosedAtUtc`, mốc `≤ ClosedAtUtc` ⇒ bỏ khỏi tập + log, không `0011`; kỳ phủ hôm nay ⇒ `0011`; mở lại + chốt lại ⇒ rebuild gồm ngày nhận sự kiện dời | §4.2, §8.2 #11–13, §12, TC-45 |
| **Q18** | (DOCREV vòng 4 #1) **Ai/khi nào đóng** dòng `RepConsistencyCheck` mở? (a) một cửa đóng tự động ở lõi đối chiếu khi đã so được và khớp; (b) rebuild đóng; (c) đóng tay | DEC | ✅ `Closed — D-578` — (a): lõi `DoiChieuMotNgayAsync` (L3, `POST reconciliation`, đối chiếu lại trong `ClosePeriodAsync`); ba trạng thái `KhongSoDuoc`/`Khop`/`Lech`; đóng khi xác định + `(MismatchKind, FactKey)` không còn; `ResolvedBy = NULL` = hệ thống; rebuild **không** đóng; không đường đóng tay; danh sách mặc định (`:449-451`) gồm projection `REP-003`; bộ so `REP-003` xác định cho mọi ngày ≤ hôm qua (BR-008) | BR-008, §1, §3, §4.2, §8.1 #4, §12, TC-08 |
| **Q19** | (DOCREV vòng 4 #3/#4) Rebuild và job L1/L2 ghi **cùng ô song song** (hai khoá Redis khác nhau) — tuần tự hoá thế nào? (a) khoá giao dịch exclusive `(tenant, projection, ngày)` qua dịch vụ cổng `D-572`; (b) chấp nhận `23505` làm hàng rào + phân loại lỗi | DEC | ✅ `Closed — D-579` — (a): "giữ ô" exclusive sau shared kỳ chốt, ngày tăng dần, trước cổng `0011` / đọc nguồn / `DELETE`; số ô tính **sau** khi giữ khoá; hết hạn ⇒ `Lock:0001` (job bỏ nhịp `Warning`, rebuild `PartiallySucceeded`); `23505` = lỗi thiết kế; hàng rào cuối UNIQUE `Rpt*`, **không** `RepRunLogs` | §0.1 D7, §8.1 #6, §8.2 #1/#3/#6, §12, TC-21, TC-47 |
| **Q20** | (DOCREV vòng 5 P2 #2) **Đơn vị commit** khi ghi/chạy lại nhiều ngày đích: một UoW cho cả tập, hay một UoW cho một ngày? | DEC | ✅ `Closed — D-580` — **một UoW / một ngày đích** (`requiresNew`, ngày tăng dần, checkpoint); lỗi ở D ⇒ rollback ô D, ngày trước giữ, lượt dừng; cấm lồng UoW ngày vào UoW ngoài; vòng quay: một UoW cho mọi kỳ cùng `PeriodEnd` (`D-723`); đọc lại chữ `D-572` (1)/⑥(ii), `D-579` (1)(2)/② theo "một ngày" | §1 Basic 3/E2/E10, §4.1, §8.2 #3/#8, §12, TC-41 (iv), TC-42 (vi), TC-45 (v), TC-47 (iii) |
| **Q21** | **Ngày của nhóm tiền kênh** lấy từ đâu? (a) từ `RptFactSalesLines` nguồn `DonHang` đã commit: tập đơn và `BusinessDate` = của fact; (b) tính riêng theo luật so `ClosedAtUtc` của `D-577` (3)(4) như bản đã ký | DEC → **người ký** | ✅ `Closed — D-720` (TẠM CHỐT, người ký lại) — **(a)**; ngày đích gồm cả ngày mà fact không còn dòng; (b) làm hai báo cáo lệch ở đơn xác nhận trước lúc chốt mà chưa có fact | §4.2 (1)(3)(4), §5.2 `BusinessDate`, §6.1, §8.2 #9 #11 #12, TC-41, TC-45, TC-50 |
| **Q22** | **`ClosingReserved`/`ClosingAvailable` khi chạy lại ngày cũ:** `InventoryItem` chỉ có số hiện tại. (a) cộng dồn sổ cái tới hết ngày D theo dấu của `ApplyMovement`; (b) giữ số đã chụp, chưa chụp thì `NULL` + cờ; (c) ghi số hôm nay | DEC | ✅ `Closed — D-721` (TẠM CHỐT, người ký lại) — **(a)**, cùng một cách tính cho lần đầu và lần chạy lại; (c) là lịch sử giả, cùng lỗi `D-272` đã cấm cho `TonKho` | §5.2 `ClosingReserved`/`ClosingAvailable`, §6.1, §12, TC-51, TC-52 |
| **Q23** | **Ghi kho xuất lên đơn lúc tạo đơn** (`Order.WarehouseId`) để hàng bán online có vòng quay: (a) thêm một dòng phạm vi vào WP nối "đơn → vận đơn" của `D-702`; (b) một lát riêng trước `W33-4`; (c) để sau GĐ3, phát hành kèm nhãn thiếu kho | **Người** (phạm vi WP) | ⏳ `Open` — `D-727` mới là **ĐỀ XUẤT**, khuyến nghị **(a)**. **Không chặn** lát nào của `WP-33`: trong lúc chờ làm theo `D-724`. Đơn cũ trống kho: điền lại là sửa dữ liệu thật, người duyệt riêng | §12 "Đơn chưa biết kho xuất"; mức dùng được của báo cáo vòng quay |

### 15.2 🚨 Phát hiện khi đọc code (làm cơ sở cho tài liệu này)

| # | Phát hiện | Bằng chứng | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | **Module Reporting có một phần** (`WP-08`): fact doanh thu/tồn + job tổng hợp; **chưa có** bảng vòng quay/kênh/run/đối soát | Liệt kê `modules/Reporting/**`; `RptFactSalesLine`/`RptFactInventorySnapshot`/`RptWatermark` + `TongHopBaoCaoService` | 🟡 Thông tin | ✅ Phần còn lại của `REP-003` là **kế hoạch GĐ3** (D-176, D-183) |
| **F2** | **Read-model 2 báo cáo này chưa có**: không có bảng turnover/kênh | `modules/Reporting/**` chỉ có `RptFactSalesLine`/`RptFactInventorySnapshot`; `grep` `ChannelCode` trong `modules/Reporting` = **0** | 🟠 Trung bình | ⬜ Chờ WP code GĐ3 (D-178) |
| **F3** | 🚨 **`OrderLine` thiếu `TaxRate` và `TaxClassificationId`** dù `XC-006` D3 yêu cầu **chốt (snapshot) thuế suất** vào dòng đơn. Hiện chỉ có `TaxAmount` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:808–840` (`OrderLine`; `TaxAmount` dòng `:838`, **không** có `TaxRate`/`TaxClassificationId`) vs `XC-006` §0.1 D3 (*"Thêm cột `TaxRate`, `TaxAmount`, `TaxClassificationId` trên dòng"*) | 🔴 **Cao** | ⬜ **Chặn BR-008**: không thể hiển thị "doanh thu theo từng mức thuế suất" từ read-model; đề xuất **thêm 2 cột** vào `OrderLine` ở GĐ1 (`SAL-002`) — cần sửa tài liệu `XC-006`/`SAL-002` **trước** |
| **F4** | 🚨 **Chưa có đường ghi/động cơ giá vốn** (bảng `PrcCostPrices` **đã có**, chỉ **đọc**) ⇒ **chưa thể** tính lãi gộp/vòng quay thật | `modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs:36,57–68`; `modules/Pricing/eCommerce.Pricing.Application/CostPriceAppService.cs:24–27` (chỉ đọc) | 🔴 **Cao** | ⬜ BR-009 là **giải pháp tạm** (NULL + cờ). Phương pháp = bình quân gia quyền di động; đường ghi/động cơ thuộc **Pricing** (`PRC-001`, `D-186`), xếp WP GĐ3 **trước** lãi gộp `REP-002` (D-177) |
| **F5** | ✅ **Tiền tố khoá phân tán — ĐÃ KIỂM 24/11/2026, KHÔNG còn vướng mắc**: cả 3 nơi trả tên khoá **KHÔNG** có tiền tố `ecommerce:` | `eCommerceConsts.LockKeys.InventorySku` → `inventory:{warehouseId}:{sku}` (`eCommerceConsts.cs:816–817`); `InventoryLockKeys.TheoSku` → `inventory:{tenantId}:{warehouseId}:{sku}` (`InventoryLockKeys.cs:16–17`); `ChannelHubConsts.LockKeys.*` → `channel:…` (`ChannelHubConsts.cs:22–31`); tiền tố do `AbpDistributedLockOptions.KeyPrefix` cấp (`XC-003` §5.4) | 🟡 Thông tin | ✅ Khoá `report:*` của `REP-003` viết **không** tiền tố, khớp `XC-003` §5.4 (kiểm tĩnh bằng đọc code; không cần `redis-cli`) |
| **F6** | ✅ **`OrderStatusHistory` ĐÃ CÓ** (append-only, có mốc nghiệp vụ) ⇒ báo cáo **xác định được** thời điểm đơn chuyển `Cancelled`/`Returned` | `modules/Sales/eCommerce.Sales.Domain/OrderStatusHistory.cs` (`OccurredAtUtc` `:55`, ctor `:59–86`); `Order.Chuyen` ghi lịch sử (`Order.cs:654–668`); `SetStatus` **đã xoá** (`Order.cs:360`) | 🟡 Thông tin | ✅ Báo cáo kênh **có thể** quy doanh thu huỷ/hoàn về **ngày nghiệp vụ** bằng join lịch sử; rủi ro còn lại chỉ là chi phí join + quy đổi UTC → giờ VN |
| **F7** | **Chưa có settlement/phí sàn thực tế**: không có entity `Settlement*` nào | `grep` `Settlement` = **0** | 🟠 Trung bình | BR-010 là giải pháp tạm (2 cột + cờ). `REC-002` thuộc **GĐ5** (D-179) |
| **F8** | ✅ **`Money` đã có** (bản v0.8 ghi "chưa có") | `shared/eCommerce.Kernel/Money/Money.cs`, `RoundingPolicy.cs` | 🟡 Thông tin | Hết chặn BR-006/BR-007 |
| **F10** | ✅ **Khoá `report:tong-hop` nhả trước commit — `WP-32` đã bịt** bằng khoá giao dịch giữ tới commit | `TongHopBaoCaoService.cs:141-154`; đo ở `ReportingCongKyChotHostTests.cs:237-351`; `REP-003` không dùng khoá này | 🟡 Thông tin | `REP-003` giành khoá Redis **ngoài** UoW, bao cả ba pha (§12) |
| **F11** | 🚨 **Lượt `Running` kẹt vĩnh viễn khi Host dừng giữa lượt** (rebuild có từ `WP-26`; job L1/L2 sẽ dính cùng lỗi) | `ReportRebuildWorker.cs:53` chỉ quét `Queued`; `ReportAdminAppService.cs:116-124` trả lại lượt kẹt; `RepRunLog.cs:243-248` không cho chạy tiếp từ `Running` | 🔴 **Cao** (chặn release) | ⬜ `D-719`, §12, TC-48. Kết luận tĩnh, chưa tái hiện |
| **F12** | **`resume` nhận cả lượt không phải `Rebuild`** | `ReportAdminAppService.cs:148-154`; `RepRunLog.cs:243-259`; `ReportRebuildWorker.cs:53`. Hôm nay chưa kích hoạt được: lượt `Aggregate` as-built không bao giờ có checkpoint mà chưa xong (`ReportingAggregationWorker.cs:187-225`) | 🟠 Trung bình | ⬜ guard ở `WP-33`, §12, TC-07 (b)(c) |
| **F9** | **Chỉ có 1 app service trong toàn bộ solution** (`ChannelAppService`) ⇒ toàn bộ tầng ứng dụng của Reporting là **mới hoàn toàn** | `grep` `class .*AppService` = 1 kết quả; `[Authorize]` cấp class chỉ ở `ChannelAppService.cs:27` | 🟡 Thông tin | Dùng `ChannelAppService` làm **khuôn tham chiếu** cho `[Authorize]` cấp class + map thủ công (không dùng AutoMapper: `docs/implementation-plan.md:83`) |

### 15.3 Giả định

| # | Giả định | Nếu SAI thì sao |
|---|---|---|
| 1 | ✅ `Inventory`, `Sales`, `ChannelHub` **đã là module** ⇒ khai và cài cổng đọc ở chính module đó (D3) | Module `Tax` chưa có dự án Contracts ⇒ cổng thuế vẫn do app cài; khi có thì chuyển về `Tax` |
| 2 | **Toàn hệ thống chỉ dùng VND** ở GĐ3 ⇒ mỗi dòng read-model có **một** tiền tệ | Bật đa tiền tệ ⇒ **không** được cộng các kênh khác tiền tệ vào một dòng; phải **tách dòng theo `Currency`** ⇒ đổi unique index (thêm `Currency`) |
| 3 | `BusinessDate` theo **giờ VN**, dữ liệu nguồn lưu **UTC** | Lệch múi giờ ⇒ đơn lúc 23:30 giờ VN rơi sang ngày hôm sau. Phải chốt `TimeZoneInfo`/`IClock` **một lần** ở `REP-001` |
| 4 | Dữ liệu nguồn **đủ tin cậy sau đối soát** (L3) | Nếu nguồn sai (webhook giả mạo — ⚠️ GHTK không có HMAC, §7.4) ⇒ báo cáo sai **dù read-model khớp nguồn**. Đối soát **không** phát hiện được loại sai này ⇒ **phải** có cờ tin cậy + đối soát với hãng/sàn bên ngoài (`REC-002`/`REC-003`) |
| 5 | Job **nặng** L1/L3 (01:00–05:00) **không** ảnh hưởng người dùng; làn L2 (5 phút) **miễn trừ** cửa sổ (D-178) | Nếu có đơn hàng lớn ban đêm ⇒ **phải** dời cửa sổ hoặc giới hạn tài nguyên (statement timeout, `max_parallel_workers`); nếu L2 đo tải vượt trần < 15 phút ⇒ **tắt cờ L2** (D-178) |
| 6 | `XC-005` metric phát qua `System.Diagnostics.Metrics` (**đã có** — `eCommerceMetrics.cs`) | Nếu chọn công cụ metric khác ⇒ chỉ đổi **tầng xuất**, không đổi **tên/nhãn** (`XC-005` Q1 đã chốt) |
| 7 | Số **lần chạy lại** một kỳ là **nhỏ** (vài lần/tháng) | Nếu vận hành chạy lại liên tục (do lỗi nguồn) ⇒ read-model bị **ghi đè nhiều** ⇒ cần **lịch sử giá trị** (thêm bảng version) — chi phí lớn, chỉ làm khi có yêu cầu thật |
| 8 | 5 bảng `Rpt*` **nằm cùng DB** với nghiệp vụ (modular monolith) | Khi tách service/DB ⇒ read-model phải **đồng bộ qua sự kiện** (`REP-001`); số liệu trở thành **eventually consistent** hoàn toàn ⇒ đổi §7.1 |

### 15.4 Lịch sử thay đổi

#### Phần đổi so với bản người ký 22/12/2026 (`v0.8`) — chờ người ký

Không đổi công thức hay cách làm tròn tiền nào đã ký. Thiếu giá vốn vẫn để trống + cờ `CostMissing`, không bao giờ ghi `0`. Các quyết định dưới đây đều là TẠM CHỐT tới khi người ký.

**A. Ký chung một lần**

| # | Đổi gì | Quyết định | Chỗ đọc |
|---|---|---|---|
| 1 | Doanh thu, giá vốn, lãi gộp theo kênh lấy **đúng đơn và đúng ngày mà báo cáo doanh thu (`REP-002`) đã ghi**, không tự tính ngày riêng. Hai báo cáo cùng số sau mỗi nhịp chạy; còn lệch thì đối chiếu báo và chặn chốt kỳ | `D-720` | §4.2, §5.2, TC-50 |
| 2 | Số giữ chỗ và khả dụng cuối ngày **cộng từ sổ cái kho**, không lấy số hiện tại. Sổ cái cộng ra số âm thì lượt chạy dừng và báo lỗi, không sửa thành `0` | `D-721` | §5.2, §12, TC-52 |
| 3 | Có phiếu kho ghi lùi vào kỳ đã chốt: **số kỳ đã chốt không đổi**, ngày mở đầu tiên theo sổ cái, chỗ chênh hiện thành dòng lệch. Chốt kỳ sau vẫn được | `D-722` | §5.2, §12, TC-53 |
| 4 | Vòng quay **chỉ có số khi tuần/tháng/quý đã hết**. Tháng đầu quý đã chốt thì vẫn ghi được quý. Kỳ đã hết mà thiếu dòng vòng quay thì **không chốt được kỳ** | `D-723` | §5.2, §12, TC-54 |
| 5 | Hàng có đơn chưa biết xuất từ kho nào: giá vốn, vòng quay, ngày tồn của mặt hàng đó **để trống ở mọi kho**, kèm nhãn "chưa biết đơn xuất từ kho nào" | `D-724` | §5.2, §10, TC-55 |
| 6 | Cờ "COD chưa đối soát" bật khi ô có đơn thu hộ (hoặc chưa biết có thu hộ không) mà chưa đối soát xong. Cờ không chặn chốt kỳ | `D-726` | §5.2, TC-57 |
| 7 | Đơn huỷ/hoàn: ghi rõ trạng thái nào được đếm, trả một phần không đếm. Tiền hoàn tính vào **ngày hoàn thành công** | `D-573` (3), `D-577` (3) | §5.2, TC-16 |
| 8 | Thêm số đơn chưa có phí ship/phí sàn, hiện cạnh lãi gộp 2 | `D-692` (7) | §5.2, §10, TC-49 |
| 9 | Lượt chạy bị đứt vì máy chủ dừng được tự kết thúc ở nhịp sau, dùng chung với rebuild. Chỉ lượt rebuild mới chạy tiếp được | `D-719` | §12, TC-07, TC-48 |

**B. Ký riêng, có thể bỏ**

| # | Nội dung | Quyết định | Không ký thì |
|---|---|---|---|
| 10 | **Tuổi tồn — định nghĩa MỚI, chưa từng được ký.** Coi hàng nhập trước xuất trước; tồn hiện tại chia cho các lần nhập gần nhất; phần không đủ lịch sử ghi "không rõ tuổi"; tính theo từng kho. Chỉ số lượng, không liên quan giá vốn. Tra web không thấy công thức công khai của phần mềm nào để đối chiếu | `D-725` (§6.1) | Bỏ màn và API tuổi tồn; phần khác không đổi |

**C. Cần biết trước khi ký**

- Hôm nay **mọi đơn online đều chưa ghi kho xuất**, nên mặt hàng nào có bán online thì chưa có vòng quay; danh sách hàng chậm gần như chỉ còn hàng chết (`D-724`). Đường ghi kho lên đơn là việc của WP khác: `D-727` mới là **đề xuất**, người chọn WP nào làm (§15.1 Q23). Câu này không chặn việc ký.
- Hôm nay gần như ô nào có doanh thu đơn hàng cũng bật cờ COD, vì chưa có đối soát tự động (`D-726`).
- Lần đầu lên bản mới, kỳ còn mở phải chạy lại số `REP-003` xong mới chốt được (§11).

**D. Kỹ thuật, không đổi số nào**

- Hợp đồng đọc đặt ở module kho, bán hàng, kênh thay vì ở Reporting; khoá Redis riêng cho mỗi phép chiếu (§0.1 D3, §6.1, §8.2).
- Thêm bảng `RptLaneMarks`, cột `RepRunLogs.AttemptNo`, bốn index ở kho và bán hàng; `TenantId` có thể trống như các bảng báo cáo khác (§5.2, §11).
- Lùi bằng công tắc, không xoá bảng (§9, §11). Redis lỗi lúc xin khoá thì bỏ nhịp (§12). Đo độ trễ ở mọi nhịp, kể cả nhịp lỗi; NFR-013 giữ ngưỡng 30 s, đổi cách đo (§13).
- Khớp chữ với phần `WP-32` đã làm (`D-683`, `D-695`, `D-696`, `D-705`, `D-712`), băm kỳ không gồm bảng `REP-003` (`D-572` (4)), `Q7` đóng (`D-611`).

#### Lịch sử

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| v0.10 | 28/12/2026 | BA (N322, `WP-33` `W33-1`) | Khớp `REP-003-arch` v0.2 (§12, V1–V25) và áp `D-720`…`D-726`; `Q21`, `Q22` đóng, thêm `Q23` (`D-727`, đề xuất, không chặn). Thêm TC-50…TC-58, sửa TC-06/07/08/16/22/26/30/36/41/45/46/48. Tổng **58** TC, 14 BR, 13 NFR. **Chưa ký**: xem bảng trên |
| v0.9 | 28/12/2026 | BA (N322, `WP-33` `W33-1`) | Áp `D-719`, `D-692` (7); khớp phần `WP-32` đã làm; mở `Q21`, `Q22`. 47 → 49 TC. Chưa ký, gộp vào bảng trên |
| v0.8 | 20/12/2026 | BA (`T-33`) | Sửa 2 P2 DOCREV vòng 6: TC-08 (vii) kết quả đúng với giao dịch chốt rollback khi `0014` (0 kỳ `DaChot`, dòng lệch rollback cùng `D-578` (3), `POST reconciliation` sau ⇒ 1 dòng mở) + đồng bộ BR-008, §12 dòng "Chốt kỳ đếm dòng lệch mở"; vòng đời ba pha dòng `RepRunLog` của lượt job L1/L2 dưới `D-580` (§1 Basic 1, E2, §12 bước (7) + mục mới), TC-07 thêm ca lỗi giữa chừng |
| v0.7 | 20/12/2026 | BA (`T-33`) | Sửa DOCREV vòng 5 (3 P2 + 10 P3): §4.1 vẽ lại thành vòng lặp mỗi ngày đích (khoá shared → khoá ô → cổng → tính số **sau** khoá → `DELETE`/`INSERT` → `GhiCuaSo` → commit); áp `D-580` (một UoW / một ngày đích, Q20) ở §1 Basic 3/E2/E10, §8.2 #3/#8, §12, TC-41 (iv), TC-42 (vi), TC-45 (v), TC-47 (iii); lưu trước khi `ClosePeriodAsync` đếm dòng lệch mở (BR-008, Basic 5, §12, TC-08 (vii), nợ `REP-001` (v)); P3: E10/§6.2 thêm hết hạn khoá ô, §11 bỏ dòng partial index, nghĩa as-built `reporting_replace_conflict_total`, ai đặt gauge độ trễ + ngưỡng tồn kho, TC-21 rào, TC-46 (vi), §8.2 #14 đối chiếu song song, lý do XLSX, fixture TC-08 (ii), NFR-013 |
| v0.6 | 20/12/2026 | BA (N271, `T-33`) | Sửa DOCREV vòng 4 (2 P1, 5 P2, P3 #8–#21): một cửa đóng dòng lệch (`D-578`, Q18); bảng điểm rẽ nhánh R1–R7 ở §3; khoá ô tầng DB + hàng rào UNIQUE `Rpt*`, bỏ dựa `RepRunLogs` (`D-579`, Q19); thu hẹp phép quét TC-44; metric dùng lại 4 tên as-built (0 tên mới); luật gộp `NULL` ở tổng/xu hướng/xếp hạng/XLSX; một UoW mỗi ngày đích + `GhiCuaSo` cùng UoW; làm tròn `DaysOfInventory`; bỏ `ProductVariantId`; nguồn cấu hình (host vs tenant). Sửa TC-01/04/08/21/22/28/39/43/44, thêm TC-46/TC-47; nợ `REP-001`/`REP-002` ở §14.4 |
| v0.5 | 20/12/2026 | BA (N271, `T-33`) | Áp `D-577` (Q17 `Closed`): §4.2 lookback = cửa sổ đọc lại chồng + ngày đích tất định (so `ClosedAtUtc`); đồng bộ luật dời ngày ở §5.2 (`BusinessDate`, `CancelledOrders`/`ReturnedOrders`), §6.1, §12; §8.2 thêm #11–13 (commit lệch, kỳ phủ hôm nay, mở lại + chốt lại); §12 thêm dòng mở lại kỳ; TC-45; nợ `REP-002` (v) ở §14.4 |
| v0.4 | 20/12/2026 | BA (N271, `T-33`) | Áp `D-572`…`D-576`: cổng kỳ chốt mọi ô + advisory lock shared/exclusive + cờ `ReadModelBeforeChannelReport`; hai nhóm/hai mốc ngày + `RevenueOrderCount`; doanh thu ròng = `REP-002.RevenueNet` (bỏ ship thu); đồng nhất `WP-26` (mã `eCommerce:Reports:*`, quyền `eCommerce.Reports.*` + `GrossMargin` cho số giá vốn, bỏ `RptAggregationRuns`/`RptReconciliations` + vòng đời publish ⇒ `RepRunLog`/`RepConsistencyCheck` + cờ `HasOpenMismatch` + `0014`, Setting đổi sang `Reporting:*`); vòng quay tiền/tiền + 2 cột giá trị + `Unclassified = 4`. Viết lại §3, §4.1, BR-002/004/005/008/011, TC-03/07/08/10/13/14/16/20/21/24/28/36/39/41/42 + TC-43/TC-44; Q12–Q16 `Closed`, thêm Q17 (Open); nợ `REP-002` ghi ở §14.4 |
| v0.3 | 20/12/2026 | BA (N271, `T-33`) | Đối chiếu `D-566`…`D-571` + `REP-002` v0.11: thiếu giá vốn ⇒ `NULL` + `CostMissing`, **cấm ghi và cấm hiển thị/xuất `0`** ở cả bốn nhóm số (D9, BR-009, cặp CHECK 3 bảng, DTO `decimal?`); `CogsAmount` = Σ tiền dòng làm tròn một lần (`D-566`); nhãn fact trước `WP-32` (`D-571`); D5 upsert → **thay thế cả ô** (`D-47` ②) + chiến lược transaction (khoá ngoài UoW, F10); `OrderFact.ShippingFeeActual`; sửa 3 P3 DOCREV (bảng khoá hai cột, nhãn ⬜, dòng D10/§13/`Order.cs:19`); thêm TC-38…TC-42, Q12–Q16 (Open) |
| v0.2 | 24/11/2026 | BA | Đối chiếu `D-176`–`D-185` (WP-14, N59): chốt công thức vòng quay 2 đầu kỳ; giá vốn bình quân di động theo ngày bán; L2 = **một job** (giữ < 15 phút); phí sàn thực tế NULL + `SettlementPending`; grain `ngày × kênh × shop` (nullable + NND); **tách LG1/LG2**; retention **mặc định TẮT**; `ACC-001` đọc qua `IReportFactReader`; công cụ drift chỉ đọc; `SaleQty` gồm `ShippingOut`. Q1–Q10 `Closed`, thêm **Q11** (chủ động cơ giá vốn) + **TC-27…TC-37** (11 TC) |
| v0.1 | 14/10/2026 | *(điền)* | Bản nháp đầu — chốt **read-model riêng + job tổng hợp + đối soát bắt buộc trước khi publish**; **14 BR · 12 NFR · 26 TC · 12 ADR**; phát hiện **F3** (`OrderLine` thiếu snapshot thuế suất), **F4** (không có giá vốn), **F5** (tiền tố khoá phân tán không nhất quán), **F8** (`Money`/`XC-001` chưa có trong code); ghi rõ **cảnh báo nguồn không xác thực** cho COD (GHTK không có HMAC · GHN cần OTP) và **3 cờ tin cậy** trên read-model |

## Đối chiếu mô hình Nhanh (24/11/2026 · bổ sung 20/12/2026 · 28/12/2026)

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| `D-170` | §5.2: `TransferInQty`/`TransferOutQty` lấy từ `StockMovementType.Transfer` | §5.2: đếm **riêng** `TransferIn`/`TransferOut` theo từng kho; `Transfer` (=6) chỉ còn là legacy cho dữ liệu cũ | `src/eCommerce.Domain.Shared/Enums.cs:47,63,66`; `modules/Inventory/eCommerce.Inventory.Domain/StockLedger.cs:243–254` |
| `D-170` | §5.2: `ClosingOnHand = OpeningQty + Σ QuantityDelta` (cộng thô mọi loại) | §5.2: `ClosingOnHand = OpeningQty + Σ (dấu theo MovementType) × QuantityDelta`; cột là **độ lớn dương**; cấm dựng chỉ từ cột phân rã | `StockLedger.cs:103–180,254,257`; `StockPostingService.cs:184,187`; `TinhButToanChungTu.cs:10–13` |
| `D-31` | §5.2/§6.1: số lượng `int` (kể cả `UnitsSold`/`OrderFact.UnitsSold`) | §5.2/§6.1: `numeric(18,3)` cho snapshot, turnover, drift, **`UnitsSold`**, DTO | `StockLedger.cs:254,257`; `RptFactSalesLine.Quantity` `HasPrecision(18,3)` (`ReportingDbContextModelCreatingExtensions.cs:102`) |
| `D-27` | §5.2: `ClosingAvailable = OnHand − Reserved` | §5.2: trừ thêm `Transferring/Holding/Damaged`; CHECK đổi thành bất đẳng thức | `modules/Inventory/eCommerce.Inventory.Domain/StockLedger.cs:72` |
| `D-42` | §5.2: `SaleQty` chỉ `Sale` | §5.2: `Sale` + `RetailSaleOut` (POS) | `src/eCommerce.Domain.Shared/Enums.cs:101` |
| `D-176` (thay một phần `D-576`) | §5.2: bình quân 2 đầu kỳ + `CoveredDays`; v0.3: `TurnoverRatio = CogsAmount / AverageQty` (tiền/số lượng) | §5.2: `TurnoverRatio = 2 × CogsAmount / (OpeningValueAmount + ClosingValueAmount)` (tiền/tiền); `DaysOfInventory` NULL khi `= 0`; 2 cột giá trị; `Unclassified = 4`; giữ `AverageQty`/`CoveredDays` | Chưa có `RptInventoryTurnover` — kế hoạch WP-33 |
| `D-177` | §0/§5.2: "định giá thuộc `INV-001`/`PRC-001`", chưa nói phương pháp/ngày | §0/§5.2/§9: **bình quân gia quyền di động**, giá vốn tại **ngày bán** từ `PrcCostPrices` `DaDuyet=true`; Setting; chủ = **Pricing** (`D-186`) | `modules/Pricing/.../CostPrice.cs:36,57–68`; `CostPriceAppService.cs:24–27` |
| `D-178` | §4.2: L2 = ETO; NFR-005: "job chỉ 01:00–05:00" | §4.2/§7.1/§13: L2 = **đúng một job** `D-172` (5 phút); NFR-005 chỉ ràng buộc job **nặng** | `ReportingSettingDefinitionProvider.cs:10-17` (5 phút, 3 ngày — từ `WP-32`); `ReportingAggregationWorker.cs:155-171` |
| `D-179` | §5.2/§12: `SettlementPending` dùng chung; `REC-002` GĐ2 | §5.2/§1/§13: phí thực tế **luôn NULL**, pending **chỉ** kênh sàn (`Channel.Type=1`); CHECK; `REC-002` = **GĐ5** | `Order.cs:167`; `ChannelEntities.cs:16–17` |
| `D-180` | §0 D5/§5.2: `ChannelShopId` NOT NULL + sentinel `Guid.Empty` | §5.2: **nullable** + unique **`NULLS NOT DISTINCT`**; tổng kênh = `GROUP BY ChannelCode` + `SUM` | `Order.cs:22`; `ChannelEntities.cs:38–48` |
| `D-181` | §5.2: một cột `GrossMarginAmount` | §5.2/§10: **hai** cột `GrossMargin1Amount`/`GrossMargin2Amount numeric(18,4)`; không trừ VAT lần hai | Chưa có code — kế hoạch GĐ3 |
| `D-182` | §0 D11/§9/§13: retention **24 tháng** | §0/§9/§11/§13: mặc định **`0` = TẮT** (24 là đề xuất); dry-run mặc định | Chưa có code — kế hoạch GĐ3 |
| `D-183` | §0/§7.5: `REP-003` xuất file + hash cho `ACC-001` | §0/§7.2/§7.5: `ACC-001` đọc qua `IReportFactReader`; file + `SHA-256` ở `ACC-001` | `modules/Reporting/**` có thật; **không** có `IReportFactReader` |
| `D-184` | §6.2/§9: không có công cụ so sánh ngoài job | §6.2/§8/§9: thêm GET drift chỉ đọc + quyền riêng (0 ghi); v0.4 đổi tên/route theo `D-575` (2): `Reports.DriftInspect`, `/api/v1/reports/drift` | `TongHopBaoCaoService.ChayAsync:108` (một cửa ghi) |
| `D-185` | §5.2: `SaleQty` = `Sale` + `RetailSaleOut` | §5.2: thêm `ShippingOut` (11); **không** `ABS`, **không** trừ trả lại | `src/eCommerce.Domain.Shared/Enums.cs:38,77,101` |
| `D-186` | §0/§15.1: chủ động cơ giá vốn còn mâu thuẫn (Pricing vs `ACC-001`) ⇒ Q11 chưa chốt | §0/§15.1: chủ = **Pricing** (`PrcCostPrices` + đường ghi + động cơ bình quân di động + duyệt); `INV-001` chỉ cấp đơn giá; `ACC-001` chỉ tiêu thụ; Q11 `Closed (D-186)` | `CostPrice.cs:36,121–140`; `CostPriceAppService.cs:24–27` (chỉ đọc); `StockDocumentLine.UnitPrice` (`StockDocument.cs:411,466`) |
| `D-47` ② | §0.1 D5/BR-003/§12: upsert từng khoá, commit theo batch (dòng cũ 24/11 ghi "không lệch" — sai) | §0.1 D5, §1, §8.1 #3, §8.2 #9, §12: thay thế **cả ô** trong một UoW + bao đóng ô | khuôn `TongHopBaoCaoService.cs:165-177`; bảng `REP-003` chưa có — kế hoạch `WP-33` |
| `D-566` | §5.2: `CogsAmount = Σ Quantity × CostUnitAmount` (không nói làm tròn) | §1 BR-009, §5.2: chụp nguyên `numeric(18,4)`, làm tròn một lần ở dòng qua `IRoundingPolicy`, tổng = Σ dòng; TC-38 | kế hoạch `WP-32`/`WP-33` |
| `D-567`/`D-570` (3) | §5.2: `BusinessDate` của đơn không định nghĩa | v0.3 nêu lệch mốc; v0.4 chốt theo `D-573` (dòng dưới) | `Order.cs:19,22,127,167` |
| `D-568`/`D-270` | §9: `eCommerce.Reporting.*`, số giá vốn mở cho quyền kho | v0.3 ghi lệch; v0.4 chốt theo `D-575` (dòng dưới) | `ReportingErrorCodes.cs:11,48`; `eCommerceConsts.cs:349-361` |
| `D-572` | §8.2/§12: không có kỳ chốt; v0.3 câu Q12 | §1 E10, §4.1, §6.1 cờ `ReadModelBeforeChannelReport`, §6.2 `0011`, §8.2 #8, §10, §11, §12, TC-42: cổng mọi ô (kể cả chưa có) + advisory lock shared/exclusive dùng chung `REP-002` | `ICongKyChot.cs:15-36`, `CongKyChot.cs`, `ReportAdminAppService.cs:196-292` (`WP-32`); đường ghi `REP-003` — kế hoạch |
| `D-573` | §5.2: một mốc ngày, `GrossOrders` "mọi trạng thái", huỷ/hoàn theo trạng thái hiện tại | §0.1 D13, §5.2, §6.1, §8.2 #9, §12, TC-16/TC-41: hai nhóm/hai mốc + `RevenueOrderCount` | `OrderStatusHistory.cs:55` — kế hoạch |
| `D-574` | §5.2: `NetRevenueAmount` gồm ship thu | §0.1 D13, §5.2, §6.1, §10, TC-43: `= GrossRevenueAmount − DiscountAmount` = `REP-002.RevenueNet`; ship thu là cột thông tin | `AnhXaNguonBanHang.cs:68-120` |
| `D-575` | §1/§3/§5/§6.2/§9: mã `eCommerce:Reporting:*`, quyền `eCommerce.Reporting.*`, `RptAggregationRuns`/`RptReconciliations` + vòng đời publish | toàn văn: mã `eCommerce:Reports:*`, quyền `eCommerce.Reports.*` + `GrossMargin`, `RepRunLog`/`RepConsistencyCheck` + `0014` + cờ `HasOpenMismatch`; TC-44. ⚠️ Lệch chữ có chủ: phép quét `D-575` ⑥ "0 chuỗi `"eCommerce.Reporting.` trong `modules/**`+`src/**`" đỏ trên as-built (163 dòng tên CLR EF trong `Migrations/**`) ⇒ TC-44 thu hẹp vào tệp quyền/mã lỗi/`[Authorize(` + lưới an toàn (DOCREV vòng 4 #5) | `RepRunLog.cs:18-263`; `RepConsistencyCheck.cs:17-127`; `ReportsController.cs:19-133` |
| `D-576` | §5.2: vòng quay tiền/số lượng (v0.3 câu Q16) | §5.2, §6.1, §9, §12, TC-13/TC-28/TC-39: tiền/tiền, 2 cột giá trị, CHECK tất cả hoặc không, `Unclassified = 4` | kế hoạch WP-33 |
| `D-577` | §4.2: lookback L2 chưa định vai; luật dời ngày "đang `DaChot` lúc tổng hợp" (v0.4 câu Q17) | §4.2, §5.2, §6.1, §8.2 #11–13, §12, TC-45: cửa sổ đọc lại chồng, ngày đích tất định so `ClosedAtUtc`; từ `D-720` chỉ còn áp cho nhóm đếm và hoàn tiền | `RepPeriodClose.cs:39,100-116`; `KhoangTongHop.cs:37-96`; `KhoangChot.cs:26-46` |
| `D-578` | §1/§4.2/§12/TC-08: "rebuild hết lệch ⇒ chốt được" nhưng as-built **không** đường nào đóng dòng lệch | BR-008, §1 Basic 5, §3, §4.2, §8.1 #4, §12, TC-08: một cửa đóng ở lõi đối chiếu, ba trạng thái, fail-closed | `RepConsistencyCheck.cs:132`; `ReportAdminAppService.cs:568-660` (`WP-32`); bộ so `REP-003` — kế hoạch |
| `D-579` + DOCREV #2 | §0.1 D7/§8: "`RepRunLogs` chặn hai lượt"; §8.2 #3 "rebuild cùng cơ chế job"; §3/§5.2: "chỉ thêm giá trị `RepProjection`" | §0.1 D7, §3 R1–R7, §8.1 #6, §8.2 #1/#3/#6, §11, §12, TC-21/TC-46/TC-47: khoá ô tầng DB + UNIQUE `Rpt*`; mọi điểm rẽ nhánh projection | `ReportRebuildWorker.cs:137-139`; `ReportAdminAppService.cs:120-122`; `ReportingDbContextModelCreatingExtensions.cs:227,258-259` |
| `D-580` (đọc lại `D-572` (1)/⑥(ii), `D-579` (1)(2)/②) | v0.6: §12 "một UoW/ngày" nhưng §1 Basic 3/E2, §8.2 #8, §12 dòng `DaChot`, TC-41 (iv) còn "một UoW cho tập, rollback cả tập"; §4.1 tính số trước khoá | §1, §4.1, §8.2 #3/#8, §12, TC-41/42/45/47: một UoW / một ngày, lượt dừng ở ngày lỗi + checkpoint. ⚠️ Lệch chữ có chủ: "cả tập"/"`DELETE` đầu tiên"/"0 dòng đổi" của `D-572`, "khoá từng ngày của tập" + lý do ② của `D-579` đọc theo "một ngày" — `D-580` (6) | `ReportRebuildWorker.cs:127-143,148-186`; `ReportingAggregationWorker.cs:65-78` — kế hoạch |
| `D-07` | §5.2/§6.1: cột/trường `ProductVariantId` trên bảng **mới** (dòng cũ ghi "không lệch") | §5.2, §6.1: **bỏ** — khoá tồn `(WarehouseId, Sku)` | `InventoryItem` khoá `(WarehouseId, Sku)` |
| `D-569` (1) | §5.2: không nói khi chỉ một dòng thiếu giá vốn | §5.2 `CogsAmount`/LG1: một dòng thiếu ⇒ cả ô `NULL` | kế hoạch |
| `D-570` | §5.2: LG2 lưu mà không nói khác `REP-002` | §5.2 `GrossMargin2Amount`: lưu ở grain kênh (`D-181` (3) ĐÃ CHỐT), lý do không phân bổ | kế hoạch |
| `D-571` | §1/§10/§12: fact trước `WP-32` sẽ hiện nhãn PRC-001 | §1 A3, §6.1, §10, §12: cờ đọc `ReadModelBeforeGrossMargin`/`FeesNotAggregated`, số vẫn `NULL`; TC-40 | `RepPeriodClose.cs:17` |
| DOCREV P3 | §8.2 một cột khoá; 3 tên lớp chưa có không nhãn; D10/§13/`Order.cs:18` trôi dòng | §8.2 hai cột (tên hàm sinh / khoá thật) + ⬜; dòng đã sửa | `ReportingLockKeys.cs:9-24`; `MetricsTests.cs:50,151`; `Order.cs:19` |
| `D-275` (2) | §1 E2, §12 (từ v0.8): không nói rõ là khác chữ quyết định | ⚠️ Lệch chữ có chủ: `D-275` (2) ghi lỗi bằng **một dòng `Failed` mới** ở UoW riêng, đúng cho lượt không có dòng `Running`. Lượt L1/L2 đã qua pha 1 thì chuyển **chính** dòng đó, vẫn ở UoW riêng, vẫn một dòng mỗi lượt; đã xong ≥ 1 ngày ⇒ `PartiallySucceeded` | `ReportingAggregationWorker.cs:204-232`; L1/L2 — kế hoạch |
| `D-683`, `D-707`, `D-720` | §4.2 (3), §5.2: `REP-002` và `REP-003` dùng một luật so `ClosedAtUtc` | §4.2, §5.2, §6.1, §8.2, TC-45, TC-50: nhóm tiền lấy tập đơn và ngày từ fact `DonHang` | `XepNgayGhiNhan.cs:34-67`; `BaoDongNgay.cs:24` |
| `D-721` | §5.2: `ClosingReserved` lấy từ tồn hiện tại | §5.2, §6.1, §12, TC-51, TC-52: cộng dồn sổ cái; số âm ⇒ `0006` | `StockLedger.cs:87-233` — kế hoạch |
| `D-722` | §5.2: `OpeningQty` = tồn cuối ngày trước | §5.2, §12, TC-53: theo sổ cái, ô kỳ chốt đứng yên | `ReportAdminAppService.cs:277-278` — kế hoạch |
| `D-723` | §8.2 #8, §12: rollup có ngày giao kỳ chốt ⇒ `0011`, khoá theo `periodStart` | §3 R6, §5.2, §8.2 #8, §12, TC-54: theo `PeriodEnd`, chỉ kỳ đã hết, thiếu dòng là lệch | kế hoạch |
| `D-724` (`D-727`: đề xuất) | §5.2, §10: chỉ có nguyên nhân thiếu giá vốn | §5.2, §6.1, §10, §12, TC-55: thêm nguyên nhân thiếu kho; Q23 | `Order.cs:379-384`, 0 bên gọi |
| `D-725` | §6.1: năm nhóm tuổi, không có công thức | §6.1, §10, TC-56: công thức + nhóm "không rõ tuổi"; người ký riêng | kế hoạch |
| `D-726` | §5.2: `CodUnreconciled` không có điều kiện bật | §5.2, §12, TC-57 | `Order.cs:69` — kế hoạch |
| `D-692` (7) | §5.2, §10: lãi gộp 2 không báo đơn chưa có số phí | §5.2 hai cột đếm, §6.1, §10 nhãn, TC-49 | mẫu `AggDailySales.cs:57-60` — kế hoạch |
| `D-695`, `D-696` | BR-008, §8.2 #14, §12, §14.4: việc của `WP-33` | as-built `WP-32`; `WP-33` còn bộ so và danh sách phép chiếu `REP-003` | `ReportAdminAppService.cs:269-280`, `:383-389`, `:523-536`, `:613-660` |
| `D-705`, `D-712` | §8.2 #12, TC-42, TC-45 (v): chốt được kỳ phủ hôm nay | cờ tắt ⇒ `0021`; `ToDate` ≥ hôm nay ⇒ `0002`; ca (v) chèn thẳng dòng kỳ | `ReportAdminAppService.cs:231-241` |
| `D-719` | §12: cấm dòng `Running` kẹt nhưng không nói ca Host dừng | §3, §4.1, §12, §13, TC-48 | `ReportRebuildWorker.cs:53` chỉ quét `Queued` — kế hoạch |
| `D-572` (4) | TC-42 (vi), §8.2 #8: băm kỳ gồm ô `REP-003` | băm không gồm bảng `REP-003` | `ReportAdminAppService.cs:666-679` |

Đã đối chiếu thêm (ngoài dòng `D-07` ở trên) `D-17`, `D-28`, `D-48` — không lệch trong phạm vi `REP-003`. graph (20/12/2026): `codegraph_explore "ReportingLockKeys Rebuild PeriodClose TenKhoaPhanTan ChanNeuGiaoKyDaChotAsync ReportingErrorCodes"` → `ReportingLockKeys.cs:9-27`, cổng `0011` `TongHopBaoCaoService.cs:464-478`; `"ReportingAggregationWorker DoWorkAsync … TongHopBaoCaoService.ChayAsync TryAcquireAsync"` → khoá trong UoW (F10); `"ReportingErrorCodes KyDaChot RepPeriodClose …"` → dải `Reports:0001-0017`; `"Order ChannelCode … ReportingOptions NhipJobPhut"` → `Order.cs:19`; v0.4: `"RepProjection RepRunStatus RepMismatchKind RepConsistencyCheck GhiNhan ReportsController"` → `RepConsistencyCheck.cs:17-127`, `ReportsController.cs:19-133`; `"RepEnums.cs RepRunLog BatDau …"` → `RepEnums.cs:9-68`, `RepRunLog.cs:18-263`; v0.7: `"ReportAdminAppService.ClosePeriodAsync DoiChieuMotNgayAsync DoiChieuKhoangAsync _lech.InsertAsync CountAsync ConLechChuaXuLy"` → đối chiếu lại `:245`, đếm DB `:247-252`, `InsertAsync` không `autoSave` `:536`; `"ReportRebuildWorker.XuLyMotLuotAsync SetReportingWatermarkLagSeconds"` → UoW ngày `:127-143`, gauge `:191-200`; v0.9 (28/12/2026): `"RepRunLog ReportRebuildWorker ResumeRebuildAsync ReportingAggregationWorker"` → `resume` và worker không kiểm `JobName` (`ReportAdminAppService.cs:148-154`, `ReportRebuildWorker.cs:53`); v0.10 (28/12/2026): `"OrderStateMachine TinhTrangThaiSuyRa ReturnStatus KhoangChot KiemDaKetThuc RepRunLog YeuCauChayLai"` → ánh xạ huỷ/hoàn `OrderStateMachine.cs:275-319`, `KhoangChot.cs:52-61`, `RepRunLog.cs:243-259`.
